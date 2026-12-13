using UnityEngine;

namespace SPR.Game
{
    public enum SteelShape { Rect, Circle, Ipsc }

    public enum SteelMount
    {
        Hanging,  // chains from a frame, swings freely
        Stand,    // on a post from the ground, rocks back when hit
        Fixed,    // bolted to something (vehicle, wall): flashes, small shake
    }

    /// <summary>AR500-style steel. Flashes orange and swings when hit; the ring is emitted as sound at the plate,
    /// so it reaches the shooter after distance / speed of sound.</summary>
    public class SteelTarget : MonoBehaviour, ISoundListener
    {
        public Transform Hinge;
        public SteelMount Mount;
        public float LastHeardShotTime = -1f;   // for debugging sound travel; NPCs will use the same hook
        Renderer[] _renderers;
        static readonly Color Paint = new Color(0.86f, 0.86f, 0.82f);
        float _swingVel, _swingAngle, _flash;

        public Vector3 ListenPosition => transform.position;

        public void OnSoundArrived(SoundSystem.SoundEvent e, float distance)
        {
            if (e.Kind == SoundSystem.Kind.MuzzleReport || e.Kind == SoundSystem.Kind.SuppressedReport) LastHeardShotTime = Time.time;
        }

        /// <param name="localPos">Hanging/Stand: ground point under the target. Fixed: plate centre.</param>
        public static SteelTarget Create(Transform parent, Vector3 localPos, string label, SteelShape shape, Vector2 size,
                                         SteelMount mount, float yawDeg = 0f)
        {
            var root = new GameObject(label);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            var t = root.AddComponent<SteelTarget>();
            t.Mount = mount;
            Color wood = new Color(0.3f, 0.24f, 0.17f);
            Color iron = new Color(0.2f, 0.2f, 0.2f);
            Transform r = root.transform;

            t.Hinge = new GameObject("Hinge").transform;
            t.Hinge.SetParent(r, false);
            float plateTopOffset;  // hinge to plate centre
            switch (mount)
            {
                case SteelMount.Hanging:
                {
                    float frameH = size.y + 0.9f;
                    float half = Mathf.Max(size.x, 0.3f) * 0.5f + 0.15f;
                    Prim.Box("Post L", r, new Vector3(-half, frameH * 0.5f, 0), new Vector3(0.08f, frameH, 0.08f), wood);
                    Prim.Box("Post R", r, new Vector3(half, frameH * 0.5f, 0), new Vector3(0.08f, frameH, 0.08f), wood);
                    Prim.Box("Crossbar", r, new Vector3(0, frameH, 0), new Vector3(half * 2f + 0.1f, 0.06f, 0.06f), wood);
                    t.Hinge.localPosition = new Vector3(0, frameH - 0.05f, 0);
                    Prim.Box("Chain L", t.Hinge, new Vector3(-size.x * 0.3f, -0.08f, 0), new Vector3(0.01f, 0.16f, 0.01f), iron);
                    Prim.Box("Chain R", t.Hinge, new Vector3(size.x * 0.3f, -0.08f, 0), new Vector3(0.01f, 0.16f, 0.01f), iron);
                    plateTopOffset = -0.16f - size.y * 0.5f;
                    break;
                }
                case SteelMount.Stand:
                {
                    float baseH = 0.5f;
                    Prim.Box("Stand post", r, new Vector3(0, baseH * 0.5f, 0.03f), new Vector3(0.05f, baseH, 0.05f), iron);
                    Prim.Box("Stand base", r, new Vector3(0, 0.03f, 0.03f), new Vector3(0.5f, 0.06f, 0.3f), iron);
                    t.Hinge.localPosition = new Vector3(0, baseH, 0);
                    plateTopOffset = size.y * 0.5f;
                    break;
                }
                default:
                    t.Hinge.localPosition = Vector3.zero;
                    plateTopOffset = 0f;
                    break;
            }

            Vector3 c = new Vector3(0, plateTopOffset, 0);
            switch (shape)
            {
                case SteelShape.Circle:
                    Prim.TubeZ("Plate", t.Hinge, c, size.x, 0.012f, Paint, true);
                    break;
                case SteelShape.Ipsc:
                    // Torso plus head, sized from the overall height.
                    float torsoH = size.y * 0.72f;
                    Prim.Box("Plate torso", t.Hinge, c + new Vector3(0, -size.y * 0.14f, 0), new Vector3(size.x, torsoH, 0.012f), Paint, null, true);
                    Prim.Box("Plate head", t.Hinge, c + new Vector3(0, size.y * 0.36f, 0), new Vector3(size.x * 0.4f, size.y * 0.26f, 0.012f), Paint, null, true);
                    break;
                default:
                    Prim.Box("Plate", t.Hinge, c, new Vector3(size.x, size.y, 0.012f), Paint, null, true);
                    break;
            }
            t._renderers = t.Hinge.GetComponentsInChildren<Renderer>();
            if (SoundSystem.Instance) SoundSystem.Instance.Register(t);
            return t;
        }

        void OnDestroy()
        {
            if (SoundSystem.Instance) SoundSystem.Instance.Unregister(this);
        }

        public void Strike(Vector3 bulletDir, float energyJ)
        {
            _flash = 0.35f;
            float push = Mathf.Clamp(energyJ / 40f, 10f, 120f);
            if (Mount == SteelMount.Stand) push *= 0.5f;
            if (Mount == SteelMount.Fixed) push *= 0.08f;
            _swingVel += push * Mathf.Sign(Vector3.Dot(bulletDir, transform.forward) + 1e-3f);
            foreach (var r in _renderers) Prim.SetColor(r, new Color(1f, 0.45f, 0.1f));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float k = Mount == SteelMount.Hanging ? 40f : 160f;
            _swingVel += (-k * _swingAngle - 3f * _swingVel) * dt;
            _swingAngle += _swingVel * dt;
            Hinge.localRotation = Quaternion.Euler(Mount == SteelMount.Stand ? -_swingAngle : _swingAngle, 0f, 0f);
            if (_flash > 0f)
            {
                _flash -= dt;
                if (_flash <= 0f) foreach (var r in _renderers) Prim.SetColor(r, Paint);
            }
        }
    }
}
