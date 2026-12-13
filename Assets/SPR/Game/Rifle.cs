using System.Collections.Generic;
using SPR.Ballistics;
using UnityEngine;

namespace SPR.Game
{
    /// <summary>
    /// A rifle resting on a bipod. The transform origin is the bipod pivot; +Z is downrange.
    /// Owns the scope state (turrets, parallax, magnification), sway, recoil, the bolt, and the
    /// rounds in flight (flown with the SPR.Ballistics solver, then traced through the world).
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class Rifle : MonoBehaviour
    {
        // ---------------------------------------------------------------- geometry (metres, rifle space)
        public const float BoreHeight = 0.04f;
        public const float SightHeight = 0.0508f;                 // 2.0 in, matches the presets
        public static readonly Vector3 OcularLocal = new Vector3(0f, BoreHeight + SightHeight, -0.32f);
        public static readonly Vector3 MuzzleLocal = new Vector3(0f, BoreHeight, 0.40f);

        // ---------------------------------------------------------------- scope (ATACR 7-35x56 class, FFP mil)
        public float MinMag = 7f, MaxMag = 35f;
        public float ObjectiveMm = 56f;
        public float EyeReliefM = 0.09f;
        public float FovAt1xDeg = 17.6f;          // true FOV ≈ FovAt1xDeg / magnification
        public float ClickMil = 0.1f;
        public float MaxElevationMil = 30f, MaxWindageMil = 10f;

        public float Magnification = 10f;
        public float ParallaxM = 300f;
        /// <summary>Raw turret positions, mil from the factory zero. What the bore actually sees.</summary>
        public float ElevRawMil, WindRawMil;
        /// <summary>Where the turret caps were re-indexed to "0" (zeroing). Readout = raw - index.</summary>
        public float ElevIndexMil, WindIndexMil;
        public float ElevReadout => ElevRawMil - ElevIndexMil;
        public float WindReadout => WindRawMil - WindIndexMil;
        public float TrueFovDeg => FovAt1xDeg / Magnification;

        // ---------------------------------------------------------------- aim, sway, recoil
        public float BaseYaw, BasePitch;
        public bool BreathHold, LoadedIntoBipod;
        /// <summary>Sway multiplier from the current support (bipod 1.0 ... tripod standing ~1.9).</summary>
        public float SupportSway = 1f;
        /// <summary>Extra sway from exertion (climbing between decks); decays back to 0.</summary>
        public float Exertion;
        public ShootingPosition Position { get; private set; }
        GameObject[] _bipodLegs;
        Transform _supportVisual;
        float _swayT, _breathHeld, _breathFactor = 1f;
        float _recoilPitch, _recoilYaw, _recoilVel;

        // ---------------------------------------------------------------- ballistics
        public List<Preset> PresetList { get; private set; }
        public int PresetIndex { get; private set; }
        public Preset Current => PresetList[PresetIndex];
        public bool BoltReady { get; private set; } = true;
        public bool DrawTracers = true;
        double _zeroAngleRad;
        readonly Solver _solver = new Solver { TimeStepS = 0.001 };
        ShotRng _rng;
        int _shotCount;

        public Transform ScopeAxis { get; private set; }   // ocular lens centre, +Z along the optical axis
        public Transform Muzzle { get; private set; }

        public System.Action<ShotReport> OnShotResolved;

        class Round
        {
            public Vector3[] Pos;
            public float[] Time;
            public float[] Energy;
            public int Next = 1;
            public float Age;
            public ShotReport Report;
            public Vector3 AimOrigin, AimF, AimU, AimR;
            public LineRenderer Tracer;
            public float TracerFade = -1f;
        }

        readonly List<Round> _rounds = new List<Round>();

        public struct ShotReport
        {
            public int Number;
            public bool Impacted, HitSteel;
            public float RangeM, UpMil, RightMil, TimeOfFlight, ImpactVelocity;
            public string TargetName;
            public float DialElev, DialWind;
        }

        // ---------------------------------------------------------------- setup
        void Awake()
        {
            PresetList = Presets.All();
            _rng = new ShotRng((ulong)System.Environment.TickCount);
            BuildModel();
            SelectPreset(0);
        }

        public void SelectPreset(int index)
        {
            PresetIndex = Mathf.Clamp(index, 0, PresetList.Count - 1);
            var p = Current;
            var spec = p.Rifle.Clone();
            spec.SightHeightIn = SightHeight / 0.0254;
            _zeroAngleRad = _solver.SolveZeroAngle(p.Load, spec, Atmosphere.Standard());
            BoltReady = true;
        }

        void BuildModel()
        {
            Color black = new Color(0.04f, 0.04f, 0.045f);
            Color fde = new Color(0.45f, 0.38f, 0.28f);
            Color steel = new Color(0.25f, 0.25f, 0.27f);
            Transform t = transform;

            // Chassis and barrel (HIT Pro-like silhouette).
            Prim.Box("Stock", t, new Vector3(0, 0.0f, -0.57f), new Vector3(0.045f, 0.13f, 0.36f), fde);
            Prim.Box("Butt pad", t, new Vector3(0, 0.0f, -0.755f), new Vector3(0.05f, 0.15f, 0.02f), black);
            Prim.Box("Cheek riser", t, new Vector3(0, 0.075f, -0.55f), new Vector3(0.04f, 0.025f, 0.2f), black);
            Prim.Box("Grip", t, new Vector3(0, -0.06f, -0.36f), new Vector3(0.03f, 0.1f, 0.04f), black, Quaternion.Euler(-15f, 0, 0));
            Prim.Box("Action", t, new Vector3(0, BoreHeight, -0.29f), new Vector3(0.035f, 0.035f, 0.16f), steel);
            Prim.Box("Magazine", t, new Vector3(0, -0.04f, -0.27f), new Vector3(0.025f, 0.09f, 0.07f), black);
            Prim.Box("Forend", t, new Vector3(0, 0.025f, -0.06f), new Vector3(0.05f, 0.05f, 0.38f), fde);
            Prim.Box("Arca rail", t, new Vector3(0, -0.005f, -0.06f), new Vector3(0.038f, 0.01f, 0.38f), black);
            Prim.TubeZ("Barrel", t, new Vector3(0, BoreHeight, 0.095f), 0.022f, 0.61f, steel);
            Prim.Box("Bolt handle", t, new Vector3(0.03f, BoreHeight, -0.25f), new Vector3(0.04f, 0.01f, 0.01f), steel);

            // Bipod: pivot is the rifle origin, legs to the ground 0.2 m below.
            _bipodLegs = new[]
            {
                Prim.Box("Bipod leg L", t, new Vector3(-0.05f, -0.1f, 0.02f), new Vector3(0.015f, 0.21f, 0.015f), black, Quaternion.Euler(10f, 0, -14f)),
                Prim.Box("Bipod leg R", t, new Vector3(0.05f, -0.1f, 0.02f), new Vector3(0.015f, 0.21f, 0.015f), black, Quaternion.Euler(10f, 0, 14f)),
            };

            // Scope: 34 mm tube, 56 mm objective, turrets.
            float axisY = BoreHeight + SightHeight;
            Prim.TubeZ("Scope tube", t, new Vector3(0, axisY, -0.12f), 0.034f, 0.40f, black);
            Prim.TubeZ("Objective bell", t, new Vector3(0, axisY, 0.06f), 0.062f, 0.07f, black);
            Prim.TubeZ("Ocular bell", t, new Vector3(0, axisY, -0.295f), 0.045f, 0.05f, black);
            Prim.Box("Ring front", t, new Vector3(0, BoreHeight + 0.025f, -0.03f), new Vector3(0.03f, 0.04f, 0.02f), black);
            Prim.Box("Ring rear", t, new Vector3(0, BoreHeight + 0.025f, -0.21f), new Vector3(0.03f, 0.04f, 0.02f), black);
            AddDial(Prim.TubeZ("Magnification ring", t, new Vector3(0, axisY, -0.255f), 0.05f, 0.025f, steel, true), DialKind.Magnification);
            AddDial(Prim.TubeY("Elevation turret", t, new Vector3(0, axisY + 0.036f, -0.12f), 0.036f, 0.04f, steel, true), DialKind.Elevation);
            AddDial(Prim.TubeX("Windage turret", t, new Vector3(0.036f, axisY, -0.12f), 0.034f, 0.035f, steel, true), DialKind.Windage);
            AddDial(Prim.TubeX("Parallax knob", t, new Vector3(-0.038f, axisY, -0.12f), 0.042f, 0.03f, steel, true), DialKind.Parallax);
            Prim.Box("Elevation index mark", t, new Vector3(0, axisY + 0.057f, -0.103f), new Vector3(0.003f, 0.002f, 0.004f), Color.white);

            ScopeAxis = new GameObject("Scope axis").transform;
            ScopeAxis.SetParent(t, false);
            ScopeAxis.localPosition = OcularLocal;
            Muzzle = new GameObject("Muzzle").transform;
            Muzzle.SetParent(t, false);
            Muzzle.localPosition = MuzzleLocal;
        }

        void AddDial(GameObject go, DialKind kind)
        {
            go.layer = 2;  // Ignore Raycast: bullets and the rangefinder pass through; the dial ray targets it explicitly
            var d = go.AddComponent<Dial>();
            d.Kind = kind;
            d.Rifle = this;
        }

        // ---------------------------------------------------------------- positions
        /// <summary>Set the rifle up at a shooting position, pointed downrange at roughly 300 m.</summary>
        public void SetPosition(ShootingPosition p, float exertion)
        {
            Position = p;
            transform.position = p.Pivot;
            BaseYaw = 0f;
            BasePitch = Mathf.Atan2(0.8f - p.Pivot.y, 300f) * Mathf.Rad2Deg;
            SupportSway = p.Sway;
            Exertion = Mathf.Max(Exertion, exertion);
            _recoilPitch = _recoilVel = _recoilYaw = 0f;

            bool bipod = p.Support == SupportType.BipodGround || p.Support == SupportType.BipodTable;
            foreach (var leg in _bipodLegs) leg.SetActive(bipod);
            if (_supportVisual) Destroy(_supportVisual.gameObject);
            _supportVisual = new GameObject("Support").transform;
            _supportVisual.position = p.Pivot;
            if (p.Support == SupportType.Tripod)
            {
                // Head and three legs down to the floor; the tripod stays put while the rifle pans on it.
                Color c = new Color(0.1f, 0.1f, 0.1f);
                Prim.Box("Tripod head", _supportVisual, new Vector3(0, -0.04f, 0), new Vector3(0.07f, 0.06f, 0.09f), c);
                float h = p.Pivot.y - p.FloorY - 0.07f;
                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120f + 60f) * Mathf.Deg2Rad;
                    Vector3 foot = new Vector3(Mathf.Sin(a) * h * 0.38f, -0.07f - h, Mathf.Cos(a) * h * 0.38f);
                    Vector3 top = new Vector3(0, -0.07f, 0);
                    Vector3 mid = (foot + top) * 0.5f;
                    var leg = Prim.Box("Tripod leg", _supportVisual, mid, new Vector3(0.025f, (foot - top).magnitude, 0.025f), c);
                    leg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, top - foot);
                }
            }
        }

        // ---------------------------------------------------------------- controls
        public void Drag(float yawDeg, float pitchDeg)
        {
            BaseYaw = Mathf.Clamp(BaseYaw + yawDeg, -40f, 40f);
            BasePitch = Mathf.Clamp(BasePitch + pitchDeg, -15f, 12f);
        }

        public void Adjust(DialKind kind, int notches)
        {
            switch (kind)
            {
                case DialKind.Elevation:
                    // Zero stop: the readout cannot go below 0.
                    ElevRawMil = Mathf.Clamp(ElevRawMil + notches * ClickMil, ElevIndexMil, ElevIndexMil + MaxElevationMil);
                    ElevRawMil = Mathf.Round(ElevRawMil * 100f) / 100f;
                    break;
                case DialKind.Windage:
                    WindRawMil = Mathf.Clamp(WindRawMil + notches * ClickMil, WindIndexMil - MaxWindageMil, WindIndexMil + MaxWindageMil);
                    WindRawMil = Mathf.Round(WindRawMil * 100f) / 100f;
                    break;
                case DialKind.Parallax:
                    ParallaxM = Mathf.Clamp(ParallaxM * Mathf.Pow(1.12f, notches), 25f, 2000f);
                    break;
                case DialKind.Magnification:
                    Magnification = Mathf.Clamp(Magnification + notches, MinMag, MaxMag);
                    break;
            }
        }

        /// <summary>Re-index a turret cap so the current position reads 0 (done after zeroing).</summary>
        public void Reindex(DialKind kind)
        {
            if (kind == DialKind.Elevation) ElevIndexMil = ElevRawMil;
            if (kind == DialKind.Windage) WindIndexMil = WindRawMil;
        }

        public void CycleBolt() => BoltReady = true;

        public string DialLabel(DialKind kind)
        {
            switch (kind)
            {
                case DialKind.Elevation: return $"ELEVATION  {ElevReadout:F1} mil  ({Mathf.RoundToInt(ElevReadout / ClickMil)} clicks up)";
                case DialKind.Windage:
                    float w = WindReadout;
                    return $"WINDAGE  {Mathf.Abs(w):F1} mil {(w > 0 ? "R" : w < 0 ? "L" : "")}  ({Mathf.RoundToInt(Mathf.Abs(w) / ClickMil)} clicks)";
                case DialKind.Parallax: return ParallaxM >= 1999f ? "PARALLAX  ∞" : $"PARALLAX  {ParallaxM:F0} m";
                default: return $"MAGNIFICATION  {Magnification:F0}x";
            }
        }

        // ---------------------------------------------------------------- update
        void Update()
        {
            float dt = Time.deltaTime;

            // Breathing sway on a bipod. A respiratory pause steadies it for ~5 s, then it gets worse.
            if (BreathHold) _breathHeld += dt; else _breathHeld = Mathf.Max(0f, _breathHeld - dt * 2f);
            float target = !BreathHold ? 1f : _breathHeld < 5f ? 0.15f : Mathf.Lerp(0.15f, 1.8f, (_breathHeld - 5f) / 4f);
            _breathFactor = Mathf.Lerp(_breathFactor, target, 1f - Mathf.Exp(-3f * dt));
            _swayT += dt;
            Exertion = Mathf.MoveTowards(Exertion, 0f, dt / 12f);  // heart rate settles over ~12 s
            float swayMul = _breathFactor * SupportSway * (1f + 2f * Exertion);
            float swayPitch = swayMul * (0.022f * Mathf.Sin(_swayT * 2f * Mathf.PI / 4.2f) + 0.006f * Mathf.Sin(_swayT * 7.1f));
            float swayYaw = swayMul * (0.010f * Mathf.Sin(_swayT * 2f * Mathf.PI / 5.3f + 1f) + 0.004f * Mathf.Sin(_swayT * 5.3f));

            // Recoil: a kick that springs back to the natural point of aim.
            _recoilVel += (-90f * _recoilPitch - 14f * _recoilVel) * dt;
            _recoilPitch += _recoilVel * dt;
            _recoilYaw = Mathf.Lerp(_recoilYaw, 0f, 1f - Mathf.Exp(-6f * dt));

            float pitch = BasePitch + swayPitch + _recoilPitch;
            float yaw = BaseYaw + swayYaw + _recoilYaw;
            transform.localRotation = Quaternion.Euler(-pitch, yaw, 0f);

            UpdateRounds(dt);
        }

        // ---------------------------------------------------------------- firing
        public bool CanFire => BoltReady;

        public void Fire(Vector3 windWorldMps)
        {
            if (!BoltReady) return;
            var p = Current;

            // Bore direction = scope axis + factory zero angle + dialed correction (in scope space).
            float elevDeg = (float)((_zeroAngleRad + ElevRawMil / 1000.0) * Mathf.Rad2Deg);
            float windDeg = WindRawMil / 1000f * Mathf.Rad2Deg;
            Quaternion boreQ = ScopeAxis.rotation * Quaternion.Euler(-elevDeg, windDeg, 0f);
            Vector3 F = boreQ * Vector3.forward;
            Vector3 R = Vector3.Cross(Vector3.up, F).normalized;
            Vector3 U = Vector3.Cross(F, R);

            var cond = new ShotConditions
            {
                Atmosphere = Atmosphere.Standard(),
                LookAngleDeg = Mathf.Asin(Mathf.Clamp(F.y, -1f, 1f)) * Mathf.Rad2Deg,
                Wind = SPR.Ballistics.Wind.Constant(new DVec3(Vector3.Dot(windWorldMps, F), Vector3.Dot(windWorldMps, U), Vector3.Dot(windWorldMps, R))),
            };
            var spec = p.Rifle.Clone();
            spec.SightHeightIn = 0;  // fly in the bore's own frame: x along the bore
            var ranges = new List<double>();
            for (double r = 5; r <= 1600; r += 5) ranges.Add(r);
            var pts = _solver.Fly(p.Load, spec, cond, 0, 0, ranges, _rng.Sample(p.Load));

            Vector3 muzzle = Muzzle.position;
            var round = new Round
            {
                Pos = new Vector3[pts.Count + 1],
                Time = new float[pts.Count + 1],
                Energy = new float[pts.Count + 1],
                AimOrigin = ScopeAxis.position,
                AimF = ScopeAxis.forward,
                AimU = ScopeAxis.up,
                AimR = ScopeAxis.right,
            };
            round.Pos[0] = muzzle;
            for (int i = 0; i < pts.Count; i++)
            {
                var tp = pts[i];
                round.Pos[i + 1] = muzzle + F * (float)tp.RangeM + U * (float)tp.DropM + R * (float)tp.WindageM;
                round.Time[i + 1] = (float)tp.TimeS;
                round.Energy[i + 1] = (float)tp.EnergyJ;
            }
            _shotCount++;
            round.Report = new ShotReport { Number = _shotCount, DialElev = ElevReadout, DialWind = WindReadout };
            if (DrawTracers) round.Tracer = MakeTracer(muzzle);
            _rounds.Add(round);

            if (SoundSystem.Instance) SoundSystem.Instance.Emit(SoundSystem.Kind.MuzzleReport, muzzle, 1f, p.RecoilDeg < 0.5f ? 1.25f : 1f);
            float kick = p.RecoilDeg * (LoadedIntoBipod ? 0.5f : 1f);
            _recoilVel += kick * 14f;
            _recoilYaw += Random.Range(-0.25f, 0.25f) * kick;
            if (p.BoltAction) BoltReady = false;
        }

        LineRenderer MakeTracer(Vector3 start)
        {
            var go = new GameObject("Trace");
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Prim.Unlit(new Color(0.75f, 0.8f, 0.85f));
            lr.widthMultiplier = 0.03f;
            lr.positionCount = 1;
            lr.SetPosition(0, start);
            lr.numCapVertices = 2;
            return lr;
        }

        void UpdateRounds(float dt)
        {
            for (int i = _rounds.Count - 1; i >= 0; i--)
            {
                var r = _rounds[i];
                if (r.TracerFade >= 0f)
                {
                    r.TracerFade -= dt;
                    if (r.TracerFade < 0f) { if (r.Tracer) Destroy(r.Tracer.gameObject); _rounds.RemoveAt(i); }
                    continue;
                }

                r.Age += dt;
                bool done = false;
                while (!done && r.Next < r.Pos.Length && r.Time[r.Next] <= r.Age)
                {
                    Vector3 a = r.Pos[r.Next - 1], b = r.Pos[r.Next];
                    Vector3 seg = b - a;
                    if (Physics.Raycast(a, seg.normalized, out RaycastHit hit, seg.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        Resolve(r, hit, seg.normalized, r.Energy[r.Next]);
                        if (r.Tracer) { r.Tracer.positionCount++; r.Tracer.SetPosition(r.Tracer.positionCount - 1, hit.point); }
                        done = true;
                        break;
                    }
                    if (r.Tracer && (r.Next % 4 == 0 || r.Next == r.Pos.Length - 1))
                    {
                        r.Tracer.positionCount++;
                        r.Tracer.SetPosition(r.Tracer.positionCount - 1, b);
                    }
                    r.Next++;
                }
                if (!done && r.Next >= r.Pos.Length)
                {
                    r.Report.Impacted = false;
                    OnShotResolved?.Invoke(r.Report);
                    done = true;
                }
                if (done) r.TracerFade = r.Tracer ? 1.5f : 0f;
            }
        }

        void Resolve(Round r, RaycastHit hit, Vector3 dir, float energy)
        {
            var steel = hit.collider.GetComponentInParent<SteelTarget>();
            ImpactPuff.Spawn(hit.point, steel != null);
            if (steel != null) steel.Strike(dir, energy);
            var snd = SoundSystem.Instance;
            if (snd)
            {
                // The ring (or thud) leaves the target now and reaches the shooter at the speed of sound.
                snd.Emit(steel != null ? SoundSystem.Kind.SteelRing : SoundSystem.Kind.DirtImpact, hit.point, steel != null ? 1f : 0.5f,
                         steel != null ? Random.Range(0.9f, 1.1f) : 1f);
                // The bullet's crack arrives at things near the target before the report does (listeners only).
                snd.Emit(SoundSystem.Kind.SupersonicCrack, hit.point, 0.6f, 1f, playerHears: false);
            }

            // Where the round landed relative to where the reticle was pointing when the shot broke.
            Vector3 d = hit.point - r.AimOrigin;
            float x = Vector3.Dot(d, r.AimF);
            r.Report.Impacted = true;
            r.Report.HitSteel = steel != null;
            r.Report.TargetName = steel != null ? steel.name : null;
            r.Report.RangeM = x;
            r.Report.UpMil = Mathf.Atan2(Vector3.Dot(d, r.AimU), x) * 1000f;
            r.Report.RightMil = Mathf.Atan2(Vector3.Dot(d, r.AimR), x) * 1000f;
            r.Report.TimeOfFlight = r.Age;
            OnShotResolved?.Invoke(r.Report);
        }
    }
}
