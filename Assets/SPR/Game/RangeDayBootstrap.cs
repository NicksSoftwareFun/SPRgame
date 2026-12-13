using UnityEngine;

namespace SPR.Game
{
    /// <summary>
    /// Builds the Range Day map at runtime: a three-deck shipping-container tower with selectable shooting
    /// positions, and steel downrange in the open, in and on vehicles, and in a container shed, out to 1,100 yd.
    /// Put it in an HDRP scene that already has a sun, sky and exposure (for example the "Basic Outdoors (HDRP)"
    /// new-scene template) and press Play. Downrange is +Z; the tower's front face is at z = 0.
    /// </summary>
    public class RangeDayBootstrap : MonoBehaviour
    {
        public bool HideTemplateGround = true;

        static float Yd(float yards) => yards * 0.9144f;

        void Awake()
        {
            if (HideTemplateGround) HideExistingGround();
            var world = new GameObject("Range").transform;

            gameObject.AddComponent<WindModel>();
            var sound = gameObject.AddComponent<SoundSystem>();

            // Ground, berm, distance boards.
            float far = Yd(1100f);
            var ground = Prim.Make(PrimitiveType.Plane, "Range ground", world, new Vector3(0, 0, far * 0.5f + 20f),
                                   new Vector3(70f, 1f, (far + 120f) / 10f), new Color(0.24f, 0.24f, 0.15f), null, true);
            ground.GetComponent<Renderer>().sharedMaterial = Prim.Lit(new Color(0.24f, 0.24f, 0.15f), 0.05f);
            Prim.Box("Berm", world, new Vector3(0, 8f, far + 40f), new Vector3(400f, 16f, 30f), new Color(0.36f, 0.3f, 0.22f), null, true);
            for (int yd = 100; yd <= 1100; yd += 100)
                Prim.Box($"Board {yd} yd", world, new Vector3(-26f, 0.6f, Yd(yd)), new Vector3(0.6f, 1.2f, 0.05f), Color.white, null, true);

            // Shooting tower and positions.
            var positions = ContainerTower.Build(world);

            BuildSteel(world);

            foreach (float yd in new[] { 25f, 200f, 400f, 600f, 800f, 1000f })
                WindFlag.Create(world, new Vector3(-20f, 0f, Yd(yd)));

            // Rifle (placed at the first position by the shooter).
            var rifleGo = new GameObject("Rifle");
            var rifle = rifleGo.AddComponent<Rifle>();

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            sound.PlayerEar = cam.transform;

            var shooterGo = new GameObject("Shooter");
            var shooter = shooterGo.AddComponent<ShooterController>();
            shooter.Rifle = rifle;
            shooter.Cam = cam;
            shooter.Positions = positions;
            var overlay = shooterGo.AddComponent<ScopeOverlay>();
            overlay.Shooter = shooter;
            overlay.Rifle = rifle;
        }

        static void BuildSteel(Transform world)
        {
            var steel = new GameObject("Steel").transform;
            steel.SetParent(world, false);
            void Open(float yd, float x, string label, SteelShape shape, float w, float h, SteelMount mount) =>
                SteelTarget.Create(steel, new Vector3(x, 0f, Yd(yd)), $"{label} {yd:F0} yd", shape, new Vector2(w, h), mount);

            // ---- in the open
            Open(100, -6.0f, "8in circle A", SteelShape.Circle, 0.2f, 0.2f, SteelMount.Stand);
            Open(100, -4.6f, "8in circle B", SteelShape.Circle, 0.2f, 0.2f, SteelMount.Stand);
            Open(100, -3.2f, "8in circle C", SteelShape.Circle, 0.2f, 0.2f, SteelMount.Stand);
            Open(100, 5.0f, "IPSC", SteelShape.Ipsc, 0.45f, 0.75f, SteelMount.Stand);
            Open(150, 9.0f, "12x18 plate", SteelShape.Rect, 0.3f, 0.45f, SteelMount.Hanging);
            Open(200, -10f, "IPSC", SteelShape.Ipsc, 0.45f, 0.75f, SteelMount.Stand);
            float[] kyl = { 0.3f, 0.25f, 0.2f, 0.15f, 0.1f };   // know-your-limits rack
            for (int i = 0; i < kyl.Length; i++)
                Open(300, 2f + i * 1.0f, $"KYL {kyl[i] * 100f:F0}cm", SteelShape.Circle, kyl[i], kyl[i], SteelMount.Stand);
            Open(400, -14f, "18x24 plate", SteelShape.Rect, 0.45f, 0.6f, SteelMount.Hanging);
            Open(400, 12f, "IPSC", SteelShape.Ipsc, 0.45f, 0.75f, SteelMount.Stand);
            Open(500, 4f, "20in circle", SteelShape.Circle, 0.5f, 0.5f, SteelMount.Stand);
            Open(600, -6f, "18x24 plate", SteelShape.Rect, 0.45f, 0.6f, SteelMount.Hanging);
            Open(600, 16f, "IPSC", SteelShape.Ipsc, 0.45f, 0.75f, SteelMount.Stand);
            Open(700, 10f, "24x36 plate", SteelShape.Rect, 0.6f, 0.9f, SteelMount.Hanging);
            Open(800, -12f, "24in circle", SteelShape.Circle, 0.6f, 0.6f, SteelMount.Hanging);
            Open(900, 3f, "24x36 plate", SteelShape.Rect, 0.6f, 0.9f, SteelMount.Hanging);
            Open(1000, -8f, "Full IPSC", SteelShape.Ipsc, 0.6f, 1.0f, SteelMount.Stand);
            Open(1100, 6f, "30x40 plate", SteelShape.Rect, 0.75f, 1.0f, SteelMount.Hanging);

            // ---- vehicles
            Color blue = new Color(0.15f, 0.22f, 0.35f), white = new Color(0.75f, 0.75f, 0.72f), green = new Color(0.2f, 0.28f, 0.2f), tan = new Color(0.55f, 0.48f, 0.36f);

            // Sedan facing you at 175 yd: steel in the driver's seat, seen through the windshield.
            var sedan1 = Vehicles.Build(steel, Vehicles.Type.Sedan, new Vector3(-16f, 0, Yd(175)), 180f, blue);
            SteelTarget.Create(sedan1, Vehicles.DriverSeatTarget(Vehicles.Type.Sedan), "Sedan driver 175 yd", SteelShape.Ipsc, new Vector2(0.3f, 0.45f), SteelMount.Fixed);

            // Sedan side-on at 325 yd: plate on the hood, plate behind the front seats through the side window.
            var sedan2 = Vehicles.Build(steel, Vehicles.Type.Sedan, new Vector3(14f, 0, Yd(325)), 90f, white);
            SteelTarget.Create(sedan2, Vehicles.HoodTop(Vehicles.Type.Sedan) + new Vector3(0, 0.12f, 0), "Sedan hood 325 yd", SteelShape.Circle, new Vector2(0.2f, 0.2f), SteelMount.Fixed, 90f);
            SteelTarget.Create(sedan2, new Vector3(0f, 1.35f, -0.6f), "Sedan rear window 325 yd", SteelShape.Ipsc, new Vector2(0.3f, 0.45f), SteelMount.Fixed, 90f);

            // Pickup side-on at 480 yd: plate standing in the bed and a circle on the driver's door.
            var pickup = Vehicles.Build(steel, Vehicles.Type.Pickup, new Vector3(-8f, 0, Yd(480)), -90f, green);
            SteelTarget.Create(pickup, new Vector3(0f, 1.35f, -1.7f), "Pickup bed 480 yd", SteelShape.Rect, new Vector2(0.45f, 0.6f), SteelMount.Fixed, 90f);
            SteelTarget.Create(pickup, new Vector3(-0.93f, 0.75f, 0.5f), "Pickup door 480 yd", SteelShape.Circle, new Vector2(0.3f, 0.3f), SteelMount.Fixed, 90f);

            // Van side-on at 650 yd: steel in two side windows.
            var van = Vehicles.Build(steel, Vehicles.Type.Van, new Vector3(12f, 0, Yd(650)), 90f, white);
            SteelTarget.Create(van, new Vector3(0f, 1.75f, -0.45f), "Van window front 650 yd", SteelShape.Ipsc, new Vector2(0.3f, 0.45f), SteelMount.Fixed, 90f);
            SteelTarget.Create(van, new Vector3(0f, 1.75f, -1.75f), "Van window rear 650 yd", SteelShape.Ipsc, new Vector2(0.3f, 0.45f), SteelMount.Fixed, 90f);

            // Burned-out wreck at 850 yd with a plate on the roof.
            var wreck = Vehicles.Build(steel, Vehicles.Type.Wreck, new Vector3(-14f, 0, Yd(850)), 30f, tan);
            SteelTarget.Create(wreck, Vehicles.RoofTop(Vehicles.Type.Sedan) + new Vector3(0, 0.2f, 0), "Wreck roof 850 yd", SteelShape.Rect, new Vector2(0.45f, 0.45f), SteelMount.Fixed, -30f);

            // Pickup facing you at 950 yd: plate on the hood.
            var pickup2 = Vehicles.Build(steel, Vehicles.Type.Pickup, new Vector3(15f, 0, Yd(950)), 180f, tan);
            SteelTarget.Create(pickup2, Vehicles.HoodTop(Vehicles.Type.Pickup) + new Vector3(0, 0.22f, 0), "Pickup hood 950 yd", SteelShape.Rect, new Vector2(0.45f, 0.45f), SteelMount.Fixed);

            // ---- container shed at 420 yd: steel back in the shadows.
            ContainerTower.Shed(steel, new Vector3(22f, 0, Yd(420)));
            SteelTarget.Create(steel, new Vector3(22f, 0.15f, Yd(420) + 3.0f), "Shed IPSC 420 yd", SteelShape.Ipsc, new Vector2(0.45f, 0.75f), SteelMount.Stand);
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
