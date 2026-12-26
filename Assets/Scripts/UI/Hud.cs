using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What is on screen in flight (RSG-T27, RSG-T182): score, the boss's health, the ships left when one is lost,
    /// banners, score pop-ups and the hints on touch screens. Kept to hairlines and small type at the edges, so the
    /// tunnel is what you look at. Every other screen is <see cref="Menu"/>'s.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        const float Edge = 32f;

        public static string Num(long n) => Words.Number(n);

        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || g.State != Game.Mode.Playing || g.Paused || g.Docked) return;
            Ui.Begin(0);
            float w = Ui.Width, h = Ui.Height;
            Play(g, w, h);
            Banner(g, w, h);
        }

        void Play(Game g, float w, float h)
        {
            PlayerShip p = g.Player;
            Ui.Text(new Rect(Edge, 20, 400, 38), Num(g.Score), 28, Ui.White, TextAnchor.UpperLeft, FontStyle.Normal);
            if (g.Level != null)
                Ui.Text(new Rect(Edge, 56, 460, 20), g.InBonus ? Words.Of("BONUS RUN") : (g.LevelIndex + 1) + "   " + Words.Of(g.Level.Name), 13, Ui.Dim, TextAnchor.UpperLeft);

            Ships(g.Lives, w);
            Shards(w);
            if (Route.Offer != null) Split(w, h);

            Boss b = g.Boss;
            if (b != null && b.State != Boss.St.Done)
            {
                float bw = Mathf.Min(460f, w * 0.42f), bx = (w - bw) * 0.5f;
                Color c = b.CoreOpen ? Look.Danger : Ui.White;
                Ui.Spaced(w * 0.5f, 20f, Words.Of(b.Title), 14, c, 2.5f, 0.5f, w * 0.5f);
                Ui.Bar(new Rect(bx, 46f, bw, 3f), b.Health01, c);
                if (b.CoreOpen) Ui.Text(new Rect(bx, 52f, bw, 18f), Words.Of("CORE EXPOSED"), 11, c);
            }

            Camera cam = Juice.I.Cam;
            foreach (var pop in g.Popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(pop.pos);
                if (sp.z <= 0f) continue;
                Vector2 on = Ui.FromScreen(sp);
                float y = on.y - (0.8f - pop.life) * 40f;
                Ui.Text(new Rect(on.x - 60, y - 14, 120, 28), Words.Of(pop.text), 13, new Color(1f, 0.96f, 0.82f, Mathf.Clamp01(pop.life * 2f) * 0.85f));
            }

            if (GameInput.I.TouchUi) TouchControls(p, w, h);
        }

        const float ShipsTime = 3.2f;
        int ships = -1;
        float shipsLeft;

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.State != Game.Mode.Playing) { ships = shards = -1; shipsLeft = shardsLeft = 0f; return; }
            if (ships >= 0 && g.Lives < ships) shipsLeft = ShipsTime;
            ships = g.Lives;
            if (!g.Paused) shipsLeft -= Time.unscaledDeltaTime;
            int held = Loadout.Live ? Save.Own.shards : -1;
            if (shards >= 0 && held > shards) shardsLeft = ShardsTime;
            shards = held;
            if (!g.Paused) shardsLeft -= Time.unscaledDeltaTime;
        }

        const float ShardsTime = 2.4f;
        int shards = -1;
        float shardsLeft;

        /// <summary>The salvage held, shown only for a moment when some is picked up, under where the ships are counted (RSG-T193).</summary>
        void Shards(float w)
        {
            if (shardsLeft <= 0f) return;
            float a = Mathf.Clamp01(shardsLeft * 2f) * Mathf.Clamp01((ShardsTime - shardsLeft) * 8f + 0.4f);
            Color c = Color.Lerp(Ui.White, Look.Gold, Mathf.Clamp01((shardsLeft - ShardsTime + 0.5f) * 2f));
            c.a = a;
            float x = w - Edge - 12f;
            Ui.Text(new Rect(x - 118f, 48f, 100f, 28f), Num(shards), 20, c, TextAnchor.MiddleRight, FontStyle.Normal);
            // A torn plate: a slanted block with a corner gone.
            for (int i = 0; i < 9; i++) Ui.Fill(new Rect(x - 6f + i * 0.7f, 54f + i * 2f, i < 4 ? 7f + i * 2f : 14f - (i - 4), 2f), c);
        }

        /// <summary>The ships left, always there (RSG-T340): they flash when one has just been lost, and the last is red. Past four, one and a count.</summary>
        void Ships(int left, float w)
        {
            if (left <= 0) return;
            float hurt = Mathf.Clamp01(shipsLeft * 2f), flash = Mathf.Lerp(1f, 0.5f + 0.5f * Mathf.Cos((ShipsTime - shipsLeft) * 11f), hurt);
            Color c = Color.Lerp(Look.Danger, left == 1 ? Color.Lerp(Look.Danger, Ui.White, 0.25f) : Ui.White, flash);
            c.a = 0.35f + 0.65f * flash;
            bool many = left > 4;
            float x = w - Edge - 12f;
            if (many)
            {
                Ui.Text(new Rect(x - 48f, 20f, 60f, 32f), "x" + left, 22, c, TextAnchor.MiddleRight, FontStyle.Normal);
                x -= 56f;
            }
            for (int i = 0; i < (many ? 1 : left); i++)
            {
                Dart(new Vector2(x - i * 32f + 1.5f, 37.5f), new Color(0f, 0f, 0f, 0.55f * c.a));      // so that it stands off a bright sky
                Dart(new Vector2(x - i * 32f, 36f), c);
            }
        }

        /// <summary>Where the lane splits: what lies on either side, and how nearly the ship has settled on one (RSG-T193).</summary>
        void Split(float w, float h)
        {
            Route.Fork f = Route.Offer;
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0, on = Route.Leaning == (left ? Route.Main : Route.Other);
                float a = Route.Shown, wide = Mathf.Min(300f, w * 0.27f), y = h * 0.5f - 40f;
                var r = new Rect(left ? Edge : w - Edge - wide, y, wide, 30f);
                // Rock and hull go by behind it: it has a dark ground of its own, and the side you are on is lit.
                Color c = on ? Ui.Accent : Ui.White, name = on ? Ui.White : Ui.Dim;
                Ui.Shade(new Rect(left ? 0f : w - Edge * 2f - wide, y - 16f, wide + Edge * 2f, 92f), new Color(0f, 0f, 0f, 0.8f * a), !left);
                c.a *= a; name.a *= a;
                TextAnchor side = left ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
                Ui.Text(r, Words.Of(left ? f.Main : f.Other), 24, c, side, FontStyle.Normal);
                Campaign.Stage st = Campaign.StageAt(left ? f.OnMain : f.OnOther);
                if (st != null) Ui.Text(new Rect(r.x, y + 32f, wide, 20f), Words.Of(st.title), 14, name, side, FontStyle.Normal);
                float line = 160f, full = line * (on ? Route.Settled : 0f);
                Color rule = Ui.Line, lit = Ui.Accent;
                rule.a *= a; lit.a *= a;
                float x = left ? r.x : r.xMax - line;
                Ui.Fill(new Rect(x, y + 58f, line, 3f), rule);
                if (full > 0f) Ui.Fill(new Rect(left ? x : x + line - full, y + 58f, full, 3f), lit);
            }
        }

        static void Dart(Vector2 at, Color c)
        {
            // A stack of widening lines: a swept wing seen from above.
            for (int i = 0; i < 10; i++) Ui.Fill(new Rect(at.x - (i + 1) * 1.1f, at.y - 10f + i * 2f, (i + 1) * 2.2f, 2f), c);
        }

        void TouchControls(PlayerShip p, float w, float h)
        {
            // The halves steer, a swipe across rolls, the gun fires itself (RSG-T53).
            Ui.Text(new Rect(Edge, h - 44, w * 0.3f, 30), Words.Of("Hold to orbit"), 13, Ui.Faint, TextAnchor.MiddleLeft, FontStyle.Normal);
            Ui.Text(new Rect(w * 0.7f - Edge, h - 44, w * 0.3f, 30), Words.Of("Hold to orbit"), 13, Ui.Faint, TextAnchor.MiddleRight, FontStyle.Normal);
            if (!p.Rolling && p.RollReady01 >= 1f) Ui.Text(new Rect(0, h - 88, w, 22), Words.Of("Swipe across to roll"), 13, Ui.Faint, TextAnchor.MiddleCenter, FontStyle.Normal);
            if (Ui.Button(new Rect(w * 0.5f - 26, h - 60, 52, 44), "II", 18)) Game.I.SetPaused(true);
        }

        void Banner(Game g, float w, float h)
        {
            if (g.BannerLeft <= 0f) return;
            float t = g.BannerLength >= 900f ? 1f : Mathf.Clamp01(Mathf.Min(g.BannerLeft, g.BannerLength - g.BannerLeft) * 4f);
            bool titled = !string.IsNullOrEmpty(g.BannerTitle), warning = g.BannerTitle == "WARNING";
            float y = h * 0.3f;
            if (titled)
            {
                Color c = warning ? new Color(1f, 0.32f, 0.28f, t * (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)))) : new Color(1f, 1f, 1f, t);
                float half = Ui.Spaced(w * 0.5f, y, Words.Of(g.BannerTitle), warning ? 26 : 42, c, warning ? 12f : 9f, 0.5f, w - (warning ? 280f : 120f)) * 0.5f + 24f;
                if (warning)
                    for (int s = -1; s <= 1; s += 2) Ui.Fill(new Rect(w * 0.5f + s * half - (s < 0 ? 90f * t : 0f), y + 18f, 90f * t, 1f), new Color(c.r, c.g, c.b, c.a * 0.7f));
                y += warning ? 40f : 62f;
            }
            if (!string.IsNullOrEmpty(g.BannerSub))
                Ui.Text(new Rect(60, y, w - 120, 36), Controls.Told(Words.Of(g.BannerSub)), titled ? 20 : 19, new Color(0.96f, 0.98f, 1f, t * 0.95f), TextAnchor.UpperCenter, FontStyle.Normal);
        }
    }
}
