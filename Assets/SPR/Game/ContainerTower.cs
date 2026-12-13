using System.Collections.Generic;
using UnityEngine;

namespace SPR.Game
{
    public enum SupportType { BipodGround, BipodTable, BarricadeBag, Tripod, WindowSillBag }

    /// <summary>A place on the range where the rifle can be set up.</summary>
    public class ShootingPosition
    {
        public string Name;
        public int Level;            // 1 = ground, 2 = second deck, 3 = top deck / roof
        public Vector3 Pivot;        // where the rifle's support point sits (world)
        public float FloorY;         // floor height under the shooter (for tripod legs)
        public SupportType Support;
        public float Sway = 1f;      // multiplier on breathing sway

        public static float SwayFor(SupportType s)
        {
            switch (s)
            {
                case SupportType.BipodTable: return 1.15f;
                case SupportType.WindowSillBag: return 1.3f;
                case SupportType.BarricadeBag: return 1.6f;
                case SupportType.Tripod: return 1.9f;
                default: return 1f;
            }
        }

        public string SupportLabel()
        {
            switch (Support)
            {
                case SupportType.BipodTable: return "bipod on a table";
                case SupportType.BarricadeBag: return "bag on a barricade";
                case SupportType.Tripod: return "tripod, standing";
                case SupportType.WindowSillBag: return "bag on a window sill";
                default: return "bipod, prone";
            }
        }
    }

    /// <summary>
    /// Three-level shipping-container shooting tower (greybox), modelled on the classic range build:
    /// two 40 ft containers on the ground with open ends, a 40 ft container bridged across them with an open front
    /// (three bays behind a rope line), and a 20 ft container on top with a firing port and a roof deck.
    /// Downrange is +Z. The tower's front face is at z = 0.
    /// </summary>
    public static class ContainerTower
    {
        const float L40 = 12.19f, L20 = 6.06f, W = 2.44f, H = 2.9f, Wall = 0.05f, Floor = 0.15f;
        static readonly Color Rust = new Color(0.55f, 0.2f, 0.12f);
        static readonly Color Rust2 = new Color(0.62f, 0.27f, 0.15f);
        static readonly Color Inside = new Color(0.78f, 0.78f, 0.76f);
        static readonly Color Ply = new Color(0.62f, 0.5f, 0.33f);
        static readonly Color Dark = new Color(0.08f, 0.08f, 0.08f);

        public static List<ShootingPosition> Build(Transform parent)
        {
            var root = new GameObject("Container tower").transform;
            root.SetParent(parent, false);
            var positions = new List<ShootingPosition>();

            // ---------------- level 1: two 40 ft containers, long axis downrange, open ends
            float frontZ = 0f;
            float gzc = frontZ - L40 * 0.5f;      // centre z of ground containers
            float gx = 5.5f;
            ContainerAlongZ(root, "Ground container L", new Vector3(-gx, 0, gzc), L40, Rust);
            ContainerAlongZ(root, "Ground container R", new Vector3(gx, 0, gzc), L40, Rust2);

            // ---------------- level 2: 40 ft across the top, open front with three bays
            float y2 = H;
            float z2 = frontZ - W * 0.5f;
            var c2 = ContainerAlongX(root, "Deck 2 container", new Vector3(0, y2, z2), L40, Rust, openFront: true,
                                     bayPillarsX: new[] { -1.95f, 1.95f });
            // Rope line across the open front.
            foreach (float ry in new[] { 0.55f, 1.05f })
                Prim.Box("Rope", c2, new Vector3(0, Floor + ry, W * 0.5f - 0.04f), new Vector3(L40 - 0.2f, 0.012f, 0.012f), new Color(0.85f, 0.85f, 0.8f));
            Prim.Box("Back window L", c2, new Vector3(-3.6f, Floor + 1.4f, -W * 0.5f + 0.03f), new Vector3(1.4f, 0.9f, 0.02f), Dark);
            Prim.Box("Back window R", c2, new Vector3(3.6f, Floor + 1.4f, -W * 0.5f + 0.03f), new Vector3(1.4f, 0.9f, 0.02f), Dark);

            // ---------------- level 3: 20 ft on top, firing port in the front wall, roof deck with railing
            float y3 = 2f * H;
            var c3 = ContainerAlongX(root, "Deck 3 container", new Vector3(0, y3, z2), L20, Rust2, openFront: false,
                                     bayPillarsX: null, portX: -1.5f, portWidth: 1.3f, portBottom: 0.9f, portTop: 1.6f);
            float roofY = y3 + H;
            foreach (float x in new[] { -L20 * 0.5f + 0.05f, L20 * 0.5f - 0.05f })
                Prim.Box("Rail side", root, new Vector3(x, roofY + 0.5f, z2), new Vector3(0.04f, 0.04f, W), Color.gray);
            Prim.Box("Rail back", root, new Vector3(0, roofY + 0.5f, z2 - W * 0.5f + 0.03f), new Vector3(L20, 0.04f, 0.04f), Color.gray);
            for (int i = 0; i < 4; i++)
                Prim.Box("Rail post", root, new Vector3(-L20 * 0.5f + 0.05f + i * (L20 - 0.1f) / 3f, roofY + 0.25f, z2 - W * 0.5f + 0.03f), new Vector3(0.04f, 0.5f, 0.04f), Color.gray);

            // Ladders (visual) on the right end.
            Ladder(root, new Vector3(gx + W * 0.5f + 0.35f, 0, z2), 2f * H);
            Ladder(root, new Vector3(L20 * 0.5f + 0.25f, 2f * H, z2), H);

            // ---------------- props and positions
            const float g = 0f;
            // L1: prone on a mat in the centre lane, in front of the tower.
            Prim.Box("Shooting mat", root, new Vector3(0, 0.01f, frontZ + 0.2f), new Vector3(0.9f, 0.02f, 2.0f), new Color(0.12f, 0.13f, 0.1f), null, true);
            positions.Add(Pos("Prone, centre lane", 1, new Vector3(0, g + 0.20f, frontZ + 1.0f), g, SupportType.BipodGround));

            // L1: stepped plywood barricade (the "pyramid").
            Vector3 b = new Vector3(-2.3f, 0, frontZ + 1.6f);
            for (int i = 0; i < 4; i++)
                Prim.Box("Barricade step", root, b + new Vector3(0, 0.15f + i * 0.3f, -i * 0.2f), new Vector3(1.0f - i * 0.15f, 0.3f, 0.8f - i * 0.2f), Ply, null, true);
            Prim.Box("Barricade bag", root, b + new Vector3(0, 1.26f, -0.6f), new Vector3(0.22f, 0.12f, 0.16f), new Color(0.25f, 0.3f, 0.2f));
            positions.Add(Pos("Stepped barricade, top step", 1, b + new Vector3(0, 1.34f, -0.62f), g, SupportType.BarricadeBag));

            // L1: table between sawhorses.
            Vector3 tb = new Vector3(2.4f, 0, frontZ + 1.4f);
            Table(root, tb, 0.75f);
            positions.Add(Pos("Table, kneeling", 1, tb + new Vector3(0, 0.95f, 0.1f), g, SupportType.BipodTable));

            // L1: prone inside the left container's open end.
            positions.Add(Pos("Inside left container, prone", 1, new Vector3(-gx, Floor + 0.20f, frontZ - 0.45f), Floor, SupportType.BipodGround));

            // L2 bays.
            float f2 = y2 + Floor;
            float bayZ = frontZ - 0.35f;
            Table(root, new Vector3(-3.9f, f2, bayZ), 0.75f);
            positions.Add(Pos("Deck 2, left bay, table", 2, new Vector3(-3.9f, f2 + 0.95f, bayZ + 0.1f), f2, SupportType.BipodTable));
            positions.Add(Pos("Deck 2, centre bay, tripod", 2, new Vector3(0f, f2 + 1.45f, bayZ), f2, SupportType.Tripod));
            Vector3 lb = new Vector3(3.9f, f2, bayZ + 0.1f);
            for (int i = 0; i < 2; i++)
                Prim.Box("Ladder barricade rail", root, lb + new Vector3((i - 0.5f) * 0.6f, 0.9f, 0), new Vector3(0.06f, 1.8f, 0.06f), Ply, null, true);
            for (int i = 0; i < 5; i++)
                Prim.Box("Ladder barricade rung", root, lb + new Vector3(0, 0.35f + i * 0.35f, 0), new Vector3(0.66f, 0.05f, 0.05f), Ply, null, true);
            Prim.Box("Rung bag", root, lb + new Vector3(0, 1.1f, 0), new Vector3(0.22f, 0.1f, 0.16f), new Color(0.25f, 0.3f, 0.2f));
            positions.Add(Pos("Deck 2, right bay, ladder barricade", 2, lb + new Vector3(0, 1.19f, -0.05f), f2, SupportType.BarricadeBag));
            positions.Add(Pos("Deck 2, prone at the edge", 2, new Vector3(-1.0f, f2 + 0.20f, bayZ + 0.05f), f2, SupportType.BipodGround));

            // L3: firing port and roof.
            float f3 = y3 + Floor;
            Prim.Box("Port bag", root, new Vector3(-1.5f, f3 + 0.95f, frontZ - 0.1f), new Vector3(0.24f, 0.1f, 0.18f), new Color(0.25f, 0.3f, 0.2f));
            positions.Add(Pos("Deck 3, firing port, seated", 3, new Vector3(-1.5f, f3 + 1.03f, frontZ - 0.3f), f3, SupportType.WindowSillBag));
            positions.Add(Pos("Roof, prone", 3, new Vector3(1.0f, roofY + 0.20f, frontZ - 0.55f), roofY, SupportType.BipodGround));

            return positions;
        }

        /// <summary>A lone 20 ft container with its open doors facing the shooter (for steel in the shadows).</summary>
        public static Transform Shed(Transform parent, Vector3 frontCentre)
        {
            var t = ContainerAlongZ(parent, "Container shed", frontCentre + new Vector3(0, 0, L20 * 0.5f), L20, Rust2);
            // Doors face -Z here (toward the shooter): flip so the swung doors sit at the near end, then close the far end.
            t.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Prim.Box("End wall", t, new Vector3(0, H * 0.5f, -L20 * 0.5f + Wall * 0.5f), new Vector3(W, H, Wall), Rust2, null, true);
            return t;
        }

        static ShootingPosition Pos(string name, int level, Vector3 pivot, float floorY, SupportType s) =>
            new ShootingPosition { Name = name, Level = level, Pivot = pivot, FloorY = floorY, Support = s, Sway = ShootingPosition.SwayFor(s) };

        // Container with its long axis along Z, floor at basePos.y, both ends open.
        static Transform ContainerAlongZ(Transform parent, string name, Vector3 basePos, float length, Color paint)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = basePos;
            Prim.Box("Floor", t, new Vector3(0, Floor * 0.5f, 0), new Vector3(W, Floor, length), Ply, null, true);
            Prim.Box("Roof", t, new Vector3(0, H - Wall * 0.5f, 0), new Vector3(W, Wall, length), paint, null, true);
            Prim.Box("Wall L", t, new Vector3(-W * 0.5f + Wall * 0.5f, H * 0.5f, 0), new Vector3(Wall, H, length), paint, null, true);
            Prim.Box("Wall R", t, new Vector3(W * 0.5f - Wall * 0.5f, H * 0.5f, 0), new Vector3(Wall, H, length), paint, null, true);
            Ribs(t, true, length, paint);
            // Swung-open doors at the front end.
            Prim.Box("Door L", t, new Vector3(-W * 0.5f - 0.55f, H * 0.5f, length * 0.5f), new Vector3(1.15f, H - 0.1f, 0.05f), paint, Quaternion.Euler(0, -80f, 0), true);
            Prim.Box("Door R", t, new Vector3(W * 0.5f + 0.55f, H * 0.5f, length * 0.5f), new Vector3(1.15f, H - 0.1f, 0.05f), paint, Quaternion.Euler(0, 80f, 0), true);
            return t;
        }

        // Container with its long axis along X (across the range). Front (+Z) wall can be open with bay pillars,
        // or closed with one rectangular firing port.
        static Transform ContainerAlongX(Transform parent, string name, Vector3 basePos, float length, Color paint,
                                         bool openFront, float[] bayPillarsX, float portX = 0f, float portWidth = 0f,
                                         float portBottom = 0f, float portTop = 0f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = basePos;
            Prim.Box("Floor", t, new Vector3(0, Floor * 0.5f, 0), new Vector3(length, Floor, W), Ply, null, true);
            Prim.Box("Roof", t, new Vector3(0, H - Wall * 0.5f, 0), new Vector3(length, Wall, W), paint, null, true);
            Prim.Box("Back wall", t, new Vector3(0, H * 0.5f, -W * 0.5f + Wall * 0.5f), new Vector3(length, H, Wall), Inside, null, true);
            Prim.Box("End wall L", t, new Vector3(-length * 0.5f + Wall * 0.5f, H * 0.5f, 0), new Vector3(Wall, H, W), paint, null, true);
            Prim.Box("End wall R", t, new Vector3(length * 0.5f - Wall * 0.5f, H * 0.5f, 0), new Vector3(Wall, H, W), paint, null, true);
            float fz = W * 0.5f - Wall * 0.5f;
            if (openFront)
            {
                Prim.Box("Front header", t, new Vector3(0, H - 0.15f, fz), new Vector3(length, 0.3f, Wall), paint, null, true);
                Prim.Box("Front sill", t, new Vector3(0, Floor + 0.05f, fz), new Vector3(length, 0.1f, Wall), paint, null, true);
                if (bayPillarsX != null)
                    foreach (float x in bayPillarsX)
                        Prim.Box("Bay pillar", t, new Vector3(x, H * 0.5f, fz), new Vector3(0.25f, H, 0.12f), paint, null, true);
                foreach (float x in new[] { -length * 0.5f + 0.15f, length * 0.5f - 0.15f })
                    Prim.Box("Corner post", t, new Vector3(x, H * 0.5f, fz), new Vector3(0.3f, H, 0.15f), paint, null, true);
            }
            else
            {
                // Front wall with a port: left of port, right of port, below, above.
                float x0 = portX - portWidth * 0.5f, x1 = portX + portWidth * 0.5f;
                float left = -length * 0.5f, right = length * 0.5f;
                Prim.Box("Front wall L", t, new Vector3((left + x0) * 0.5f, H * 0.5f, fz), new Vector3(x0 - left, H, Wall), paint, null, true);
                Prim.Box("Front wall R", t, new Vector3((x1 + right) * 0.5f, H * 0.5f, fz), new Vector3(right - x1, H, Wall), paint, null, true);
                float yb = Floor + portBottom, yt = Floor + portTop;
                Prim.Box("Front wall below port", t, new Vector3(portX, yb * 0.5f, fz), new Vector3(portWidth, yb, Wall), paint, null, true);
                Prim.Box("Front wall above port", t, new Vector3(portX, (yt + H) * 0.5f, fz), new Vector3(portWidth, H - yt, Wall), paint, null, true);
            }
            return t;
        }

        static void Ribs(Transform t, bool alongZ, float length, Color paint)
        {
            int n = Mathf.FloorToInt(length / 0.6f);
            Color rib = paint * 0.85f;
            rib.a = 1f;
            for (int i = 0; i < n; i++)
            {
                float z = -length * 0.5f + 0.3f + i * 0.6f;
                Prim.Box("Rib", t, new Vector3(-W * 0.5f - 0.02f, H * 0.5f, z), new Vector3(0.04f, H - 0.1f, 0.12f), rib);
                Prim.Box("Rib", t, new Vector3(W * 0.5f + 0.02f, H * 0.5f, z), new Vector3(0.04f, H - 0.1f, 0.12f), rib);
            }
        }

        static void Table(Transform parent, Vector3 floorPos, float height)
        {
            Prim.Box("Table top", parent, floorPos + new Vector3(0, height - 0.025f, 0), new Vector3(1.2f, 0.05f, 0.7f), Ply, null, true);
            foreach (float x in new[] { -0.5f, 0.5f })
            {
                Prim.Box("Sawhorse", parent, floorPos + new Vector3(x, (height - 0.05f) * 0.5f, 0), new Vector3(0.06f, height - 0.05f, 0.6f), Ply, null, true);
            }
        }

        static void Ladder(Transform parent, Vector3 basePos, float height)
        {
            Color c = new Color(0.4f, 0.4f, 0.42f);
            Prim.Box("Ladder rail", parent, basePos + new Vector3(0, height * 0.5f, -0.22f), new Vector3(0.05f, height, 0.05f), c);
            Prim.Box("Ladder rail", parent, basePos + new Vector3(0, height * 0.5f, 0.22f), new Vector3(0.05f, height, 0.05f), c);
            for (float y = 0.3f; y < height; y += 0.3f)
                Prim.Box("Ladder rung", parent, basePos + new Vector3(0, y, 0), new Vector3(0.04f, 0.04f, 0.44f), c);
        }
    }
}
