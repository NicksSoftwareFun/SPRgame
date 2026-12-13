using UnityEngine;

namespace SPR.Game
{
    /// <summary>Range wind: a prevailing wind with slow gusts and direction swings. World velocity in m/s.
    /// Prototype simplification: one uniform wind over the whole range at any instant.</summary>
    public class WindModel : MonoBehaviour
    {
        public static WindModel Instance { get; private set; }

        [Tooltip("Average wind speed, m/s (4.5 m/s is about 10 mph).")]
        public float BaseSpeed = 3.5f;
        [Tooltip("Clock direction the wind comes FROM, relative to shooting downrange (+Z). 9 = from the left.")]
        public float FromClock = 9f;
        [Range(0f, 1f)] public float GustStrength = 0.35f;
        public float DirectionSwingDeg = 20f;

        public Vector3 Velocity { get; private set; }
        public float SpeedMph => Velocity.magnitude / 0.44704f;

        void Awake() { Instance = this; Sample(); }
        void Update() => Sample();

        void Sample()
        {
            float t = Time.time;
            float gust = 1f + GustStrength * (Mathf.PerlinNoise(t * 0.12f, 0.3f) * 2f - 1f) * 1.4f;
            float swing = DirectionSwingDeg * (Mathf.PerlinNoise(0.7f, t * 0.05f) * 2f - 1f);
            float fromDeg = FromClock * 30f + swing;              // 0 = from 12 o'clock (downrange)
            Vector3 from = Quaternion.Euler(0f, fromDeg, 0f) * Vector3.forward;
            Velocity = -from * Mathf.Max(0f, BaseSpeed * gust);   // air moves away from where it comes from
        }

        /// <summary>Clock direction the wind currently comes from, for the debug readout.</summary>
        public float CurrentFromClock()
        {
            Vector3 v = Velocity;
            if (v.sqrMagnitude < 1e-6f) return 0f;
            float deg = Mathf.Atan2(-v.x, -v.z) * Mathf.Rad2Deg;
            if (deg < 0) deg += 360f;
            return deg / 30f;
        }
    }
}
