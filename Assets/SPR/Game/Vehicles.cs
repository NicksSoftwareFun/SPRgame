using UnityEngine;

namespace SPR.Game
{
    /// <summary>Greybox vehicles used as target props. Bodies have colliders, so steel behind sheet metal or
    /// pillars can be partly covered, and steel inside the cab is seen through open window frames.</summary>
    public static class Vehicles
    {
        public enum Type { Sedan, Pickup, Van, Wreck }

        static readonly Color Glass = new Color(0.12f, 0.14f, 0.16f);
        static readonly Color Tyre = new Color(0.05f, 0.05f, 0.05f);
        static readonly Color Seat = new Color(0.15f, 0.13f, 0.12f);

        /// <param name="yawDeg">0 = nose pointing downrange (+Z), 180 = nose toward the shooter, 90 = side-on.</param>
        public static Transform Build(Transform parent, Type type, Vector3 position, float yawDeg, Color paint)
        {
            var root = new GameObject(type.ToString()).transform;
            root.SetParent(parent, false);
            root.localPosition = position;
            root.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            float length = type == Type.Van ? 5.2f : type == Type.Pickup ? 5.4f : 4.6f;
            float width = type == Type.Van ? 2.0f : 1.8f;
            float bodyH = type == Type.Van ? 0.9f : 0.65f;
            float floorY = 0.35f;
            if (type == Type.Wreck) paint = new Color(0.22f, 0.12f, 0.07f);

            // Lower body and wheels.
            Prim.Box("Body", root, new Vector3(0, floorY + bodyH * 0.5f, 0), new Vector3(width, bodyH, length), paint, null, true);
            float wx = width * 0.5f - 0.1f, wz = length * 0.5f - 0.85f;
            if (type != Type.Wreck)
                foreach (var p in new[] { new Vector3(-wx, 0.33f, wz), new Vector3(wx, 0.33f, wz), new Vector3(-wx, 0.33f, -wz), new Vector3(wx, 0.33f, -wz) })
                    Prim.TubeX("Wheel", root, p, 0.66f, 0.22f, Tyre, true);

            // Cab: roof on four pillars with open windows so you can see (and shoot) inside.
            float beltY = floorY + bodyH;
            float cabH = type == Type.Van ? 1.0f : 0.75f;
            float cabFront, cabBack;
            switch (type)
            {
                case Type.Pickup: cabFront = 1.2f; cabBack = -0.4f; break;
                case Type.Van: cabFront = 1.6f; cabBack = -2.4f; break;
                default: cabFront = 1.0f; cabBack = -1.1f; break;
            }
            float cabLen = cabFront - cabBack, cabMid = (cabFront + cabBack) * 0.5f;
            Prim.Box("Roof", root, new Vector3(0, beltY + cabH, cabMid), new Vector3(width - 0.1f, 0.06f, cabLen), paint, null, true);
            foreach (float z in new[] { cabFront, cabBack })
                foreach (float x in new[] { -width * 0.5f + 0.07f, width * 0.5f - 0.07f })
                    Prim.Box("Pillar", root, new Vector3(x, beltY + cabH * 0.5f, z), new Vector3(0.08f, cabH, 0.1f), paint, null, true);
            if (type == Type.Van)  // B and C pillars split the side windows
                foreach (float z in new[] { 0.2f, -1.1f })
                    foreach (float x in new[] { -width * 0.5f + 0.07f, width * 0.5f - 0.07f })
                        Prim.Box("Pillar", root, new Vector3(x, beltY + cabH * 0.5f, z), new Vector3(0.08f, cabH, 0.16f), paint, null, true);

            // Seats (soft cover).
            Prim.Box("Seat L", root, new Vector3(-0.4f, beltY - 0.05f, cabFront - 0.9f), new Vector3(0.5f, 0.6f, 0.15f), Seat, null, true);
            Prim.Box("Seat R", root, new Vector3(0.4f, beltY - 0.05f, cabFront - 0.9f), new Vector3(0.5f, 0.6f, 0.15f), Seat, null, true);
            Prim.Box("Dash", root, new Vector3(0, beltY - 0.05f, cabFront - 0.15f), new Vector3(width - 0.2f, 0.2f, 0.3f), Glass, null, true);

            if (type == Type.Pickup)
            {
                // Bed walls.
                float bedFront = cabBack - 0.05f, bedBack = -length * 0.5f;
                float bedLen = bedFront - bedBack, bedMid = (bedFront + bedBack) * 0.5f;
                Prim.Box("Bed side L", root, new Vector3(-width * 0.5f + 0.04f, beltY + 0.2f, bedMid), new Vector3(0.06f, 0.4f, bedLen), paint, null, true);
                Prim.Box("Bed side R", root, new Vector3(width * 0.5f - 0.04f, beltY + 0.2f, bedMid), new Vector3(0.06f, 0.4f, bedLen), paint, null, true);
                Prim.Box("Tailgate", root, new Vector3(0, beltY + 0.2f, bedBack + 0.03f), new Vector3(width, 0.4f, 0.06f), paint, null, true);
            }
            return root;
        }

        // Handy local positions on a built vehicle (vehicle space; +Z toward the nose).
        public static Vector3 DriverSeatTarget(Type t) => new Vector3(-0.4f, (t == Type.Van ? 1.25f : 1.0f) + 0.32f, (t == Type.Van ? 1.6f : t == Type.Pickup ? 1.2f : 1.0f) - 0.8f);
        public static Vector3 HoodTop(Type t) => new Vector3(0f, 0.35f + (t == Type.Van ? 0.9f : 0.65f) + 0.18f, (t == Type.Van ? 2.1f : 1.7f));
        public static Vector3 RoofTop(Type t) => new Vector3(0f, 0.35f + (t == Type.Van ? 0.9f : 0.65f) + (t == Type.Van ? 1.0f : 0.75f) + 0.25f, 0f);
    }
}
