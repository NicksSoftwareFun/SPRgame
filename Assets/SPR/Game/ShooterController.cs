using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SPR.Game
{
    /// <summary>
    /// The decoupled head / rifle control scheme from docs/GDD.md section 3.
    ///  - Mouse: free look (head turns, rifle stays put).
    ///  - Hold right mouse: mouse moves the rifle; the view stays where you were looking. Once the scope lines up
    ///    with your eye, your cheek "welds" to the stock and head and rifle move together until you let go.
    ///  - W / A / D: lean over / left / right of the scope. S: come off the rifle for a wide view.
    ///  - Look at a turret, knob or the magnification ring and scroll to adjust it.
    /// The eye position is checked against the scope's eye box every frame; inside it you see the scope picture.
    /// </summary>
    [DefaultExecutionOrder(0)]
    public class ShooterController : MonoBehaviour
    {
        public Rifle Rifle;
        public Camera Cam;
        public List<ShootingPosition> Positions = new List<ShootingPosition>();

        [Header("Feel")]
        public float LookSensitivity = 0.08f;   // degrees per mouse count
        public float RifleSensitivity = 0.03f;
        public float FreeLookFov = 60f;          // vertical
        public float ScopeImageFraction = 0.92f; // scope image diameter as a fraction of screen height

        // Head model: the neck rides with the stock (your shoulder is in it); the eye sits on an arm in front of
        // and above the neck, so turning the head moves the eye.
        static readonly Vector3 EyeArm = new Vector3(0f, 0.08f, 0.08f);
        Vector3 _neckLocal;
        float _headYaw, _headPitch;
        Vector3 _lean, _leanTarget;
        bool _rmb, _welded, _detached;
        Quaternion _headRelative = Quaternion.identity;

        // ---- state read by ScopeOverlay
        public bool OnGlass { get; private set; }
        public float TunnelScale { get; private set; } = 1f;     // 1 = full image, smaller = eye too near / far
        public Vector2 ShadowOffset { get; private set; }        // in image radii, GUI space (y down)
        public Vector2 ReticleParallaxMil { get; private set; }  // reticle shift against the image, mil (x right, y up)
        public Dial LookedDial { get; private set; }
        public bool ShowHelp { get; private set; } = true;
        public bool ShowDebug { get; private set; }
        public string Message { get; private set; }
        public float MessageTime { get; private set; }
        public string LastShot { get; private set; }
        public Vector3 EyeWorld { get; private set; }
        public bool MenuOpen { get; private set; }
        public bool Moving => _moveTarget >= 0;
        public float MoveProgress => Moving ? 1f - Mathf.Clamp01((_moveUntil - Time.time) / _moveDuration) : 0f;
        public int PositionIndex { get; private set; }
        public int MoveTarget => _moveTarget;
        int _moveTarget = -1;
        float _moveUntil, _moveDuration = 1f;

        void Start()
        {
            Vector3 idealEye = SPR.Game.Rifle.OcularLocal - new Vector3(0, 0, Rifle.EyeReliefM);
            _neckLocal = idealEye - EyeArm;
            _headYaw = Rifle.BaseYaw;
            _headPitch = Rifle.BasePitch;
            Rifle.OnShotResolved += OnShot;
            if (Positions.Count > 0) ArriveAt(0, 0f);
            Cam.nearClipPlane = 0.01f;
            Cam.farClipPlane = 5000f;
            LockCursor(true);
            Say("Range Day. Press H to hide help.", 6f);
        }

        void Say(string text, float seconds = 4f)
        {
            Message = text;
            MessageTime = Time.time + seconds;
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;
            float dt = Time.deltaTime;

            // ---- moving between positions: screen fades, controls are locked
            if (Moving)
            {
                if (Time.time >= _moveUntil)
                {
                    var from = Positions[PositionIndex];
                    int to = _moveTarget;
                    _moveTarget = -1;
                    ArriveAt(to, 0.15f + 0.3f * Mathf.Abs(Positions[to].Level - from.Level));
                }
                UpdateView(dt);
                return;
            }

            // ---- position menu
            if (kb.mKey.wasPressedThisFrame) MenuOpen = !MenuOpen;
            if (MenuOpen)
            {
                if (kb.escapeKey.wasPressedThisFrame) MenuOpen = false;
                for (int i = 0; i < Mathf.Min(10, Positions.Count); i++)
                {
                    var key = kb[i == 9 ? Key.Digit0 : Key.Digit1 + i];
                    if (key.wasPressedThisFrame) { StartMove(i); break; }
                }
                UpdateView(dt);
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame) LockCursor(false);
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (mouse.leftButton.wasPressedThisFrame) LockCursor(true);
                UpdateView(dt);
                return;
            }

            // ---- leans
            _detached = kb.sKey.isPressed;
            _leanTarget = Vector3.zero;
            if (kb.wKey.isPressed) _leanTarget += new Vector3(0f, 0.075f, 0.01f);
            if (kb.aKey.isPressed) _leanTarget += new Vector3(-0.13f, 0.02f, 0f);
            if (kb.dKey.isPressed) _leanTarget += new Vector3(0.13f, 0.02f, 0f);
            if (_detached) _leanTarget = new Vector3(0f, 0.30f, -0.45f);
            _lean = Vector3.Lerp(_lean, _leanTarget, 1f - Mathf.Exp(-9f * dt));

            // ---- mouse: free look or rifle drag
            Vector2 d = mouse.delta.ReadValue();
            bool fine = kb.leftShiftKey.isPressed;
            float glassScale = OnGlass ? Mathf.Clamp(4f / Rifle.Magnification, 0.1f, 1f) : 1f;

            if (mouse.rightButton.wasPressedThisFrame)
            {
                _rmb = true;
                _welded = OnGlass;
                CaptureHeadRelative();
            }
            if (mouse.rightButton.wasReleasedThisFrame) { _rmb = false; _welded = false; }

            if (_rmb)
            {
                float s = RifleSensitivity * (fine ? 0.25f : 1f) * glassScale;
                Rifle.Drag(d.x * s, d.y * s);
                if (!_welded && OnGlass) { _welded = true; CaptureHeadRelative(); }
            }
            else
            {
                float s = LookSensitivity * (fine ? 0.25f : 1f) * (OnGlass ? glassScale * 0.5f : 1f);
                _headYaw += d.x * s;
                _headPitch = Mathf.Clamp(_headPitch + d.y * s, -80f, 80f);
            }

            // ---- buttons
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (_detached) Say("You're off the rifle (let go of S).");
                else if (!Rifle.CanFire) Say("Cycle the bolt (F).");
                else Rifle.Fire(WindModel.Instance ? WindModel.Instance.Velocity : Vector3.zero);
            }
            if (kb.fKey.wasPressedThisFrame && !Rifle.BoltReady) { Rifle.CycleBolt(); Say("Bolt cycled.", 1.5f); }
            Rifle.BreathHold = kb.spaceKey.isPressed;
            Rifle.LoadedIntoBipod = kb.qKey.isPressed;
            if (kb.tKey.wasPressedThisFrame) { Rifle.DrawTracers = !Rifle.DrawTracers; Say("Bullet trace " + (Rifle.DrawTracers ? "on" : "off")); }
            if (kb.hKey.wasPressedThisFrame) ShowHelp = !ShowHelp;
            if (kb.gKey.wasPressedThisFrame) ShowDebug = !ShowDebug;
            if (kb.bKey.wasPressedThisFrame) Rangefind();
            if (kb.digit1Key.wasPressedThisFrame) SwitchPreset(0);
            if (kb.digit2Key.wasPressedThisFrame) SwitchPreset(1);
            if (kb.digit3Key.wasPressedThisFrame) SwitchPreset(2);
            if (kb.digit4Key.wasPressedThisFrame) SwitchPreset(3);

            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f && LookedDial != null)
            {
                int notches = Mathf.Abs(scroll) >= 60f ? Mathf.RoundToInt(scroll / 120f) : (int)Mathf.Sign(scroll);
                Rifle.Adjust(LookedDial.Kind, notches);
            }
            if (kb.zKey.wasPressedThisFrame && LookedDial != null &&
                (LookedDial.Kind == DialKind.Elevation || LookedDial.Kind == DialKind.Windage))
            {
                Rifle.Reindex(LookedDial.Kind);
                Say(LookedDial.Kind + " turret re-indexed to 0 (zero set).");
            }

            UpdateView(dt);
        }

        void StartMove(int i)
        {
            MenuOpen = false;
            if (i == PositionIndex) return;
            int levels = Mathf.Abs(Positions[i].Level - Positions[PositionIndex].Level);
            _moveDuration = 2f + 3f * levels;   // packing up, climbing, setting up again
            _moveUntil = Time.time + _moveDuration;
            _moveTarget = i;
            _rmb = _welded = false;
        }

        void ArriveAt(int i, float exertion)
        {
            PositionIndex = i;
            var p = Positions[i];
            Rifle.SetPosition(p, exertion);
            _headYaw = Rifle.BaseYaw;
            _headPitch = Rifle.BasePitch;
            _lean = Vector3.zero;
            _rmb = _welded = false;
            Say($"{p.Name}: {p.SupportLabel()}." + (exertion > 0.2f ? " Breathing hard from the climb." : ""), 5f);
        }

        void CaptureHeadRelative()
        {
            _headRelative = Quaternion.Inverse(Rifle.transform.rotation) * HeadRotation();
        }

        Quaternion HeadRotation() => Quaternion.Euler(-_headPitch, _headYaw, 0f);

        void SwitchPreset(int i)
        {
            Rifle.SelectPreset(i);
            Say("Loaded " + Rifle.Current.Name + " (zeroed at 100 m).", 4f);
        }

        void UpdateView(float dt)
        {
            Transform rt = Rifle.transform;

            // While welded the head follows the rifle exactly (cheek on the stock).
            if (_welded)
            {
                Vector3 e = (rt.rotation * _headRelative).eulerAngles;
                _headYaw = e.y;
                _headPitch = -Mathf.DeltaAngle(0f, e.x);
            }
            // Keep the head within a natural range of the rifle direction.
            float relYaw = Mathf.Clamp(Mathf.DeltaAngle(rt.eulerAngles.y, _headYaw), -80f, 80f);
            _headYaw = rt.eulerAngles.y + relYaw;

            Quaternion head = HeadRotation();
            Vector3 neck = rt.TransformPoint(_neckLocal);
            Vector3 eye = neck + head * EyeArm + Quaternion.Euler(0f, rt.eulerAngles.y, 0f) * _lean;
            EyeWorld = eye;

            // ---- eye box
            Transform ax = Rifle.ScopeAxis;
            Vector3 local = ax.InverseTransformPoint(eye);  // z negative = behind the ocular
            float mag = Rifle.Magnification;
            float exitPupil = Rifle.ObjectiveMm / 1000f / mag;
            float radialTol = exitPupil * 0.5f + 0.0025f;
            float depthTol = 0.025f * Mathf.Sqrt(10f / mag);
            float axialErr = -local.z - Rifle.EyeReliefM;
            float radial = new Vector2(local.x, local.y).magnitude;
            float headAngle = Quaternion.Angle(head, ax.rotation);
            OnGlass = !_detached && Mathf.Abs(axialErr) < 3f * depthTol && radial < 2f * radialTol && headAngle < 12f;

            if (OnGlass)
            {
                TunnelScale = Mathf.Clamp(1f - 0.25f * (axialErr / depthTol) * (axialErr / depthTol), 0.15f, 1f);
                // Eye off to the right -> dark crescent on the right: the visible image shifts away from the eye.
                ShadowOffset = new Vector2(-local.x, local.y) / radialTol * 0.5f;

                float target = 1000f;
                if (Physics.Raycast(ax.position, ax.forward, out RaycastHit hit, 2500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    target = Mathf.Max(hit.distance, 1f);
                float k = mag * (1f / target - 1f / Rifle.ParallaxM) * 1000f;  // mil per metre of eye offset
                ReticleParallaxMil = new Vector2(local.x, local.y) * k;

                Cam.transform.SetPositionAndRotation(ax.position + ax.forward * 0.5f, ax.rotation);
                Cam.fieldOfView = Rifle.TrueFovDeg / ScopeImageFraction;
                LookedDial = null;
            }
            else
            {
                TunnelScale = 1f;
                ShadowOffset = Vector2.zero;
                ReticleParallaxMil = Vector2.zero;
                Cam.transform.SetPositionAndRotation(eye, head);
                Cam.fieldOfView = FreeLookFov;

                LookedDial = null;
                if (Physics.Raycast(eye, head * Vector3.forward, out RaycastHit hit, 0.8f, 1 << 2, QueryTriggerInteraction.Collide))
                    LookedDial = hit.collider.GetComponent<Dial>();
            }
        }

        void Rangefind()
        {
            Vector3 origin = Cam.transform.position, dir = Cam.transform.forward;
            if (Physics.Raycast(origin, dir, out RaycastHit hit, 2500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                float m = hit.distance + Random.Range(-0.5f, 0.5f);
                Say($"LRF: {m / 0.9144f:F0} yd  ({m:F0} m)", 5f);
            }
            else Say("LRF: ---- (no return)", 3f);
        }

        void OnShot(SPR.Game.Rifle.ShotReport r)
        {
            if (!r.Impacted)
            {
                LastShot = $"Shot {r.Number}: no impact seen.";
                return;
            }
            string v = Mathf.Abs(r.UpMil) < 0.05f ? "on elevation" : $"{Mathf.Abs(r.UpMil):F1} mil {(r.UpMil > 0 ? "high" : "low")}";
            string h = Mathf.Abs(r.RightMil) < 0.05f ? "on windage" : $"{Mathf.Abs(r.RightMil):F1} mil {(r.RightMil > 0 ? "right" : "left")}";
            string what = r.HitSteel ? $"HIT {r.TargetName}" : "miss";
            LastShot = $"Shot {r.Number}: {what}. {r.RangeM / 0.9144f:F0} yd, impact {v}, {h} of where the reticle was. " +
                       $"Dialed {r.DialElev:F1} up / {r.DialWind:F1} wind. TOF {r.TimeOfFlight:F2} s.";
        }
    }
}
