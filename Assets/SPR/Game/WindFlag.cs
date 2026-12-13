using UnityEngine;

namespace SPR.Game
{
    /// <summary>Range flag that streams with the wind: the main way to read wind in the prototype.</summary>
    public class WindFlag : MonoBehaviour
    {
        Transform _pivot;
        float _seed;

        public static WindFlag Create(Transform parent, Vector3 position, float poleHeight = 3.5f)
        {
            var root = new GameObject("Wind flag");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            var f = root.AddComponent<WindFlag>();
            Prim.TubeY("Pole", root.transform, new Vector3(0, poleHeight * 0.5f, 0), 0.05f, poleHeight, new Color(0.7f, 0.7f, 0.7f));
            f._pivot = new GameObject("Pivot").transform;
            f._pivot.SetParent(root.transform, false);
            f._pivot.localPosition = new Vector3(0, poleHeight - 0.05f, 0);
            Prim.Box("Flag", f._pivot, new Vector3(0.6f, -0.25f, 0), new Vector3(1.2f, 0.5f, 0.01f), new Color(0.9f, 0.25f, 0.1f));
            f._seed = Random.value * 100f;
            return f;
        }

        void Update()
        {
            var wind = WindModel.Instance;
            if (wind == null) return;
            Vector3 v = wind.Velocity;
            Vector3 flat = new Vector3(v.x, 0, v.z);
            float speed = flat.magnitude;
            Quaternion yaw = speed > 0.05f ? Quaternion.LookRotation(flat.normalized) * Quaternion.Euler(0, -90f, 0) : _pivot.rotation;
            // Limp at 0 mph, about horizontal around 15 mph (6.7 m/s), with flutter.
            float droop = 80f * (1f - Mathf.Clamp01(speed / 6.7f));
            float flutter = Mathf.Sin(Time.time * (4f + speed) + _seed) * (2f + speed);
            _pivot.rotation = yaw * Quaternion.Euler(flutter * 0.3f, flutter, -droop);
        }
    }
}
