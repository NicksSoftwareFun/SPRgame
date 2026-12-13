using UnityEngine;

namespace SPR.Game
{
    /// <summary>Hanging steel plate. Flashes and swings when hit.</summary>
    public class SteelTarget : MonoBehaviour
    {
        public float DistanceM;
        public Transform Plate;
        Renderer _renderer;
        Color _paint = new Color(0.85f, 0.85f, 0.8f);
        float _swingVel, _swingAngle, _flash;

        public static SteelTarget Create(Transform parent, Vector3 position, float distanceM, Vector2 plateSize)
        {
            var root = new GameObject($"Steel {distanceM:F0} m");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            var t = root.AddComponent<SteelTarget>();
            t.DistanceM = distanceM;
            float postH = 1.4f;
            Prim.Box("Post L", root.transform, new Vector3(-plateSize.x * 0.5f - 0.15f, postH * 0.5f, 0), new Vector3(0.08f, postH, 0.08f), new Color(0.25f, 0.2f, 0.15f));
            Prim.Box("Post R", root.transform, new Vector3(plateSize.x * 0.5f + 0.15f, postH * 0.5f, 0), new Vector3(0.08f, postH, 0.08f), new Color(0.25f, 0.2f, 0.15f));
            Prim.Box("Crossbar", root.transform, new Vector3(0, postH, 0), new Vector3(plateSize.x + 0.4f, 0.06f, 0.06f), new Color(0.25f, 0.2f, 0.15f));
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = new Vector3(0, postH - 0.05f, 0);
            var plate = Prim.Box("Plate", hinge, new Vector3(0, -0.15f - plateSize.y * 0.5f, 0), new Vector3(plateSize.x, plateSize.y, 0.012f), t._paint, null, true);
            t.Plate = hinge;
            t._renderer = plate.GetComponent<Renderer>();
            return t;
        }

        public void Strike(Vector3 bulletDir, float energyJ)
        {
            _flash = 0.35f;
            _swingVel += Mathf.Clamp(energyJ / 40f, 10f, 120f) * Mathf.Sign(Vector3.Dot(bulletDir, transform.forward) + 1e-3f);
        }

        void Update()
        {
            // Damped pendulum.
            float dt = Time.deltaTime;
            _swingVel += (-40f * _swingAngle - 2.5f * _swingVel) * dt;
            _swingAngle += _swingVel * dt;
            Plate.localRotation = Quaternion.Euler(_swingAngle, 0f, 0f);
            if (_flash > 0f)
            {
                _flash -= dt;
                Prim.SetColor(_renderer, _flash > 0f ? new Color(1f, 0.45f, 0.1f) : _paint);
            }
        }
    }
}
