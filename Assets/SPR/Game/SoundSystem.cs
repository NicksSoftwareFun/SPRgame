using System.Collections.Generic;
using UnityEngine;

namespace SPR.Game
{
    /// <summary>Something in the world that reacts to sound arriving (future NPCs, spotters, crowds).</summary>
    public interface ISoundListener
    {
        Vector3 ListenPosition { get; }
        void OnSoundArrived(SoundSystem.SoundEvent e, float distance);
    }

    /// <summary>
    /// Sound that travels at the speed of sound. Every sound is emitted at a point; the player hears it after
    /// distance / c, and every registered listener (NPCs later) gets it after its own distance / c. So a steel hit
    /// at 1,000 m rings about 3 s after impact, and a target downrange hears the bullet's crack before the shot's report.
    /// Clips are synthesised at startup so the prototype needs no audio assets.
    /// </summary>
    public class SoundSystem : MonoBehaviour
    {
        public enum Kind { MuzzleReport, SuppressedReport, SupersonicCrack, SteelRing, DirtImpact }

        public struct SoundEvent
        {
            public Kind Kind;
            public Vector3 Position;
            public float EmitTime;
            public float Loudness;   // 0..1
            public float Pitch;
        }

        public static SoundSystem Instance { get; private set; }

        /// <summary>Speed of sound, m/s. Set from the range atmosphere (~340 m/s at 15 °C).</summary>
        public float SpeedOfSound = 340.3f;
        public Transform PlayerEar;

        readonly List<ISoundListener> _listeners = new List<ISoundListener>();
        readonly List<(float at, SoundEvent e)> _forPlayer = new List<(float, SoundEvent)>();
        readonly List<(float at, SoundEvent e, ISoundListener l, float d)> _forListeners = new List<(float, SoundEvent, ISoundListener, float)>();
        readonly Dictionary<Kind, AudioClip> _clips = new Dictionary<Kind, AudioClip>();

        void Awake()
        {
            Instance = this;
            _clips[Kind.MuzzleReport] = Synth.Report("report", 0.9f, 900f);
            _clips[Kind.SuppressedReport] = Synth.Report("suppressed", 0.35f, 350f);
            _clips[Kind.SupersonicCrack] = Synth.Crack();
            _clips[Kind.SteelRing] = Synth.Ring();
            _clips[Kind.DirtImpact] = Synth.Thud();
        }

        public void Register(ISoundListener l) { if (!_listeners.Contains(l)) _listeners.Add(l); }
        public void Unregister(ISoundListener l) => _listeners.Remove(l);

        /// <summary>Emit a sound now at a world position. It reaches each listener after distance / c.</summary>
        public void Emit(Kind kind, Vector3 position, float loudness = 1f, float pitch = 1f, bool playerHears = true)
        {
            var e = new SoundEvent { Kind = kind, Position = position, EmitTime = Time.time, Loudness = loudness, Pitch = pitch };
            Vector3 ear = PlayerEar ? PlayerEar.position : position;
            if (playerHears) _forPlayer.Add((Time.time + Vector3.Distance(ear, position) / SpeedOfSound, e));
            foreach (var l in _listeners)
            {
                float d = Vector3.Distance(l.ListenPosition, position);
                _forListeners.Add((Time.time + d / SpeedOfSound, e, l, d));
            }
        }

        void Update()
        {
            float now = Time.time;
            for (int i = _forPlayer.Count - 1; i >= 0; i--)
            {
                if (_forPlayer[i].at > now) continue;
                Play(_forPlayer[i].e);
                _forPlayer.RemoveAt(i);
            }
            for (int i = _forListeners.Count - 1; i >= 0; i--)
            {
                var item = _forListeners[i];
                if (item.at > now) continue;
                item.l.OnSoundArrived(item.e, item.d);
                _forListeners.RemoveAt(i);
            }
        }

        void Play(SoundEvent e)
        {
            // Unity has no propagation delay of its own; we delay, then play a 3D one-shot at the source.
            var go = new GameObject("Sound " + e.Kind);
            go.transform.position = e.Position;
            var src = go.AddComponent<AudioSource>();
            src.clip = _clips[e.Kind];
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = e.Kind == Kind.SteelRing ? 40f : e.Kind == Kind.MuzzleReport ? 5f : 3f;
            src.maxDistance = 3000f;
            src.dopplerLevel = 0f;
            src.volume = Mathf.Clamp01(e.Loudness);
            src.pitch = e.Pitch;
            src.Play();
            Destroy(go, src.clip.length / Mathf.Max(0.1f, e.Pitch) + 0.2f);
        }

        /// <summary>Procedural placeholder sounds.</summary>
        static class Synth
        {
            const int Rate = 44100;
            static System.Random _r = new System.Random(17);
            static float Noise() => (float)(_r.NextDouble() * 2.0 - 1.0);

            static AudioClip Make(string name, float[] data)
            {
                var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
                clip.SetData(data, 0);
                return clip;
            }

            public static AudioClip Report(string name, float gain, float lowpassHz)
            {
                int n = (int)(Rate * 1.2f);
                var d = new float[n];
                float lp = 0f, a = Mathf.Clamp01(2f * Mathf.PI * lowpassHz / Rate), echo = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float env = Mathf.Exp(-t * 9f) + 0.15f * Mathf.Exp(-t * 2.2f);  // blast + rolling tail
                    lp += a * (Noise() - lp);
                    float s = lp * env * 3f;
                    if (i > Rate / 6) echo = d[i - Rate / 6] * 0.25f;                // one slap echo
                    d[i] = Mathf.Clamp((s + echo) * gain, -1f, 1f);
                }
                return Make(name, d);
            }

            public static AudioClip Crack()
            {
                int n = (int)(Rate * 0.08f);
                var d = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float nwave = t < 0.0006f ? 1f - 2f * t / 0.0006f : 0f;          // N-wave
                    d[i] = Mathf.Clamp(nwave * 0.9f + Noise() * Mathf.Exp(-t * 80f) * 0.4f, -1f, 1f);
                }
                return Make("crack", d);
            }

            public static AudioClip Ring()
            {
                int n = (int)(Rate * 1.4f);
                var d = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float s = 0.6f * Mathf.Sin(2f * Mathf.PI * 820f * t) * Mathf.Exp(-t * 3.5f)
                            + 0.3f * Mathf.Sin(2f * Mathf.PI * 1913f * t) * Mathf.Exp(-t * 6f)
                            + 0.15f * Mathf.Sin(2f * Mathf.PI * 3170f * t) * Mathf.Exp(-t * 9f)
                            + 0.5f * Noise() * Mathf.Exp(-t * 120f);                // the "whack"
                    d[i] = Mathf.Clamp(s, -1f, 1f);
                }
                return Make("steel", d);
            }

            public static AudioClip Thud()
            {
                int n = (int)(Rate * 0.3f);
                var d = new float[n];
                float lp = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    lp += 0.05f * (Noise() - lp);
                    d[i] = Mathf.Clamp(lp * 6f * Mathf.Exp(-t * 18f), -1f, 1f);
                }
                return Make("thud", d);
            }
        }
    }
}
