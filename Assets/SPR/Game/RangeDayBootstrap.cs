using UnityEngine;

namespace SPR.Game
{
    /// <summary>
    /// Builds the Range Day prototype at runtime: ground, berm, steel from 100 to 1,000 m, wind flags, the rifle on
    /// a bipod, and the shooter. Put it in an HDRP scene that already has a sun, sky and exposure (for example the
    /// "Basic Outdoors (HDRP)" new-scene template) and press Play. Downrange is +Z.
    /// </summary>
    public class RangeDayBootstrap : MonoBehaviour
    {
        public float[] TargetDistances = { 100, 200, 300, 400, 500, 600, 700, 800, 900, 1000 };
        public bool HideTemplateGround = true;

        void Awake()
        {
            if (HideTemplateGround) HideExistingGround();
            var world = new GameObject("Range").transform;

            gameObject.AddComponent<WindModel>();

            // Ground and backstop.
            var ground = Prim.Make(PrimitiveType.Plane, "Range ground", world, new Vector3(0, 0, 700f),
                                   new Vector3(60f, 1f, 160f), new Color(0.23f, 0.25f, 0.14f), null, true);
            ground.GetComponent<Renderer>().sharedMaterial = Prim.Lit(new Color(0.23f, 0.25f, 0.14f), 0.05f);
            Prim.Box("Berm", world, new Vector3(0, 7f, 1120f), new Vector3(400f, 14f, 30f), new Color(0.35f, 0.3f, 0.22f), null, true);
            Prim.Box("Firing line mat", world, new Vector3(0, 0.01f, -0.4f), new Vector3(1.0f, 0.02f, 2.0f), new Color(0.12f, 0.13f, 0.1f), null, true);
            for (int i = 1; i <= 10; i++)  // distance boards every 100 m along the left side
                Prim.Box($"Marker {i * 100} m", world, new Vector3(-30f, 0.6f, i * 100f), new Vector3(0.6f, 1.2f, 0.05f), Color.white, null, true);

            // Steel, staggered left and right so several plates fit in one scope picture.
            for (int i = 0; i < TargetDistances.Length; i++)
            {
                float d = TargetDistances[i];
                float x = Mathf.Sin(i * 1.7f) * Mathf.Min(20f, d * 0.03f);
                Vector2 size = d <= 300 ? new Vector2(0.3f, 0.45f) : d <= 700 ? new Vector2(0.45f, 0.6f) : new Vector2(0.6f, 0.9f);
                SteelTarget.Create(world, new Vector3(x, 0f, d), d, size);
            }

            // Wind flags along the range.
            foreach (float d in new[] { 25f, 150f, 350f, 550f, 800f })
                WindFlag.Create(world, new Vector3(-14f + (d % 3f), 0f, d));

            // Rifle on its bipod at the firing line.
            var rifleGo = new GameObject("Rifle");
            rifleGo.transform.position = new Vector3(0f, 0.20f, 0f);
            var rifle = rifleGo.AddComponent<Rifle>();

            // Shooter: use the scene's main camera if there is one.
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            var shooterGo = new GameObject("Shooter");
            var shooter = shooterGo.AddComponent<ShooterController>();
            shooter.Rifle = rifle;
            shooter.Cam = cam;
            var overlay = shooterGo.AddComponent<ScopeOverlay>();
            overlay.Shooter = shooter;
            overlay.Rifle = rifle;
        }

        static void HideExistingGround()
        {
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r.transform.parent != null) continue;
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("plane") || n.Contains("ground") || n.Contains("floor") || n.Contains("cube"))
                    r.gameObject.SetActive(false);
            }
        }
    }
}
