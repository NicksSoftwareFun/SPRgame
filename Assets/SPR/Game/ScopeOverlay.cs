using UnityEngine;

namespace SPR.Game
{
    /// <summary>
    /// Draws the scope picture (eye-box mask, scope shadow, FFP mil reticle) and the prototype's text.
    /// Uses IMGUI so the prototype needs no UI assets. The magnified world itself comes from the main camera,
    /// which ShooterController narrows to the scope's true field of view while you are on the glass.
    /// </summary>
    public class ScopeOverlay : MonoBehaviour
    {
        public ShooterController Shooter;
        public Rifle Rifle;
        GUIStyle _text, _small, _center;

        void OnGUI()
        {
            if (Shooter == null || Rifle == null) return;
            if (_text == null)
            {
                _text = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true, wordWrap = true };
                _text.normal.textColor = Color.white;
                _small = new GUIStyle(_text) { fontSize = 13 };
                _center = new GUIStyle(_text) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
            }

            float w = Screen.width, h = Screen.height;
            if (Event.current.type == EventType.Repaint)
            {
                if (Shooter.OnGlass) DrawScope(w, h);
                else DrawRect(w * 0.5f - 1.5f, h * 0.5f - 1.5f, 3f, 3f, new Color(1f, 1f, 1f, 0.6f));
            }

            if (Shooter.Moving)
            {
                float k = Shooter.MoveProgress;
                float alpha = Mathf.Clamp01(Mathf.Min(k, 1f - k) * 6f);
                if (Event.current.type == EventType.Repaint) DrawRect(0, 0, w, h, new Color(0, 0, 0, alpha));
                var target = Shooter.Positions[Shooter.MoveTarget];
                Shadowed(new Rect(w * 0.5f - 400f, h * 0.5f - 20f, 800f, 40f), $"Moving to {target.Name} (deck {target.Level})...", _center);
                return;
            }

            if (Shooter.MenuOpen)
            {
                if (Event.current.type == EventType.Repaint) DrawRect(w * 0.5f - 330f, h * 0.5f - 200f, 660f, 400f, new Color(0, 0, 0, 0.75f));
                var sb = new System.Text.StringBuilder("<b>SHOOTING POSITIONS</b>   (number key to move, M or Esc to close)\n\n");
                for (int i = 0; i < Shooter.Positions.Count && i < 10; i++)
                {
                    var p = Shooter.Positions[i];
                    string here = i == Shooter.PositionIndex ? "  <b>(you are here)</b>" : "";
                    sb.Append($"<b>{(i + 1) % 10}</b>   Deck {p.Level}   {p.Name}  - {p.SupportLabel()}{here}\n");
                }
                Shadowed(new Rect(w * 0.5f - 310f, h * 0.5f - 185f, 620f, 380f), sb.ToString(), _small);
                return;
            }

            if (!Shooter.OnGlass && Shooter.LookedDial != null)
                Shadowed(new Rect(w * 0.5f - 300f, h * 0.5f + 20f, 600f, 30f), Rifle.DialLabel(Shooter.LookedDial.Kind) +
                         (Shooter.LookedDial.Kind == DialKind.Elevation || Shooter.LookedDial.Kind == DialKind.Windage ? "   [Z = set zero]" : ""), _center);

            if (Shooter.Message != null && Time.time < Shooter.MessageTime)
                Shadowed(new Rect(w * 0.5f - 400f, h - 120f, 800f, 30f), Shooter.Message, _center);
            if (Shooter.LastShot != null)
                Shadowed(new Rect(w * 0.5f - 450f, h - 85f, 900f, 50f), Shooter.LastShot, new GUIStyle(_small) { alignment = TextAnchor.UpperCenter });

            if (Shooter.ShowHelp)
            {
                string help =
                    "<b>RANGE DAY</b>  " + Rifle.Current.Name + (Rifle.Position != null ? "   |   " + Rifle.Position.Name : "") + "\n" +
                    "Mouse: look    <b>Hold RMB</b>: move the rifle (bring the scope to your eye)\n" +
                    "<b>W</b> look over the scope   <b>A/D</b> lean left/right   <b>S</b> come off the rifle\n" +
                    "Look at a turret / parallax knob / magnification ring and <b>scroll</b> to adjust. <b>Z</b> on a turret = set zero\n" +
                    "<b>LMB</b> fire   <b>F</b> cycle bolt   <b>Space</b> breath hold   <b>Q</b> load the bipod   <b>Shift</b> fine aim\n" +
                    "<b>M</b> shooting positions   <b>B</b> laser rangefinder   <b>T</b> bullet trace   <b>1-4</b> rifle/ammo   <b>G</b> debug   <b>H</b> hide help   <b>Esc</b> free cursor";
                Shadowed(new Rect(16f, 12f, 900f, 140f), help, _small);
            }

            if (Shooter.ShowDebug)
            {
                var wind = WindModel.Instance;
                string dbg = $"Mag {Rifle.Magnification:F0}x  Elev {Rifle.ElevReadout:F1}  Wind {Rifle.WindReadout:F1}  Parallax {Rifle.ParallaxM:F0} m\n" +
                             (wind ? $"True wind {wind.SpeedMph:F1} mph from {wind.CurrentFromClock():F1} o'clock\n" : "") +
                             $"On glass {Shooter.OnGlass}  shadow {Shooter.ShadowOffset}  parallax err {Shooter.ReticleParallaxMil.x:F2},{Shooter.ReticleParallaxMil.y:F2} mil";
                Shadowed(new Rect(16f, h - 200f, 700f, 80f), dbg, _small);
            }
        }

        void Shadowed(Rect r, string text, GUIStyle style)
        {
            var c = style.normal.textColor;
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), text, style);
            style.normal.textColor = c;
            GUI.Label(r, text, style);
        }

        static void DrawRect(float x, float y, float rw, float rh, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, rw, rh), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void DrawScope(float w, float h)
        {
            float radius = h * Shooter.ScopeImageFraction * 0.5f;
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);

            // ---- reticle (FFP: it scales with magnification, so a mil is always a mil on target)
            float trueFovMil = Rifle.TrueFovDeg * Mathf.Deg2Rad * 1000f;
            float ppm = 2f * radius / trueFovMil;  // pixels per mil
            Vector2 rc = c + new Vector2(Shooter.ReticleParallaxMil.x, -Shooter.ReticleParallaxMil.y) * ppm;
            DrawReticle(rc, ppm, radius);

            // ---- image mask: visible = (eye-box circle) ∩ (circle shifted by eye offset) -> scope shadow
            float ra = radius * Shooter.TunnelScale;
            Vector2 cb = c + Shooter.ShadowOffset * radius;
            float rb = radius;
            Color black = Color.black;
            const float band = 2f;
            for (float y = 0f; y < h; y += band)
            {
                float yc = y + band * 0.5f;
                if (!Span(c, ra, yc, out float a0, out float a1) || !Span(cb, rb, yc, out float b0, out float b1))
                {
                    DrawRect(0f, y, w, band, black);
                    continue;
                }
                float x0 = Mathf.Max(a0, b0), x1 = Mathf.Min(a1, b1);
                if (x1 <= x0) { DrawRect(0f, y, w, band, black); continue; }
                DrawRect(0f, y, x0, band, black);
                DrawRect(x1, y, w - x1, band, black);
            }
        }

        static bool Span(Vector2 center, float r, float y, out float x0, out float x1)
        {
            float dy = y - center.y;
            float d = r * r - dy * dy;
            if (d <= 0f) { x0 = x1 = 0f; return false; }
            float s = Mathf.Sqrt(d);
            x0 = center.x - s;
            x1 = center.x + s;
            return true;
        }

        /// <summary>Mil-XT-style tree reticle (an original drawing, not a copy of any trademarked reticle).</summary>
        static void DrawReticle(Vector2 c, float ppm, float radius)
        {
            Color ink = new Color(0f, 0f, 0f, 0.95f);
            float thin = Mathf.Max(1f, ppm * 0.03f);
            float thick = Mathf.Max(3f, ppm * 0.12f);

            // Fine crosshair to 10 mil, heavy posts beyond.
            DrawRect(c.x - 10f * ppm, c.y - thin * 0.5f, 20f * ppm, thin, ink);
            DrawRect(c.x - thin * 0.5f, c.y - 6f * ppm, thin, 16f * ppm, ink);
            DrawRect(c.x - radius * 2f, c.y - thick * 0.5f, radius * 2f - 10f * ppm, thick, ink);
            DrawRect(c.x + 10f * ppm, c.y - thick * 0.5f, radius * 2f, thick, ink);
            DrawRect(c.x - thick * 0.5f, c.y + 10f * ppm, thick, radius * 2f, ink);

            // Hash marks every 0.5 mil (long on whole mils).
            for (int i = -20; i <= 20; i++)
            {
                if (i == 0) continue;
                float m = i * 0.5f;
                float len = (i % 2 == 0 ? 0.3f : 0.15f) * ppm;
                DrawRect(c.x + m * ppm - thin * 0.5f, c.y - len, thin, len * 2f, ink);  // windage scale
                if (m >= -6f) DrawRect(c.x - len, c.y + m * ppm - thin * 0.5f, len * 2f, thin, ink);  // elevation scale
            }

            // Christmas tree: wind dots every 1 mil on each whole-mil row below centre.
            float dot = Mathf.Max(2f, ppm * 0.08f);
            for (int row = 1; row <= 10; row++)
                for (int col = 1; col <= Mathf.Min(1 + row / 2, 5); col++)
                {
                    DrawRect(c.x - col * ppm - dot * 0.5f, c.y + row * ppm - dot * 0.5f, dot, dot, ink);
                    DrawRect(c.x + col * ppm - dot * 0.5f, c.y + row * ppm - dot * 0.5f, dot, dot, ink);
                }

            // Floating centre dot.
            float cd = Mathf.Max(2f, ppm * 0.1f);
            DrawRect(c.x - cd * 0.5f, c.y - cd * 0.5f, cd, cd, new Color(0.9f, 0.1f, 0.05f, 1f));
        }
    }
}
