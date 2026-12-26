using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 11 to 15, the first half of act 2, THE GLASS FRONT (RSG-T120, RSG-T126). Everything about them is
    /// wired from here, bosses included, so building one edits no shared file. Each is one place in a forty-year war that is
    /// still going on while both fleets fall: a trench with guns down both walls, a bridge under shellfire, chained prison
    /// ships, and a belt of flak that nobody mans.
    /// </summary>
    public static class Act02A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 11  GLASS FRONT, boss GLASS MARSHAL (hand-made already, in Levels; a case here would replace it)
                case 11: return NoMansCanyon();
                case 13: return BrokenArch();
                case 15: return PrisonHulks();
                case 14: return FlakCorridor();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<GlassMarshal>(12, "throws its eight mirror plates end-on through the ring, four and then four, and calls them back round behind it");
            BossCatalog.Add<Bristle>(11, "a warship in a mine-laying disc that mines both sides of you and rolls round the rim, then doubles back");
            BossCatalog.Add<Sapper>(13, "demolition charges laid on every third of the ring that go off in the order they were laid");
            BossCatalog.Add<Gaoler>(15, "a cage of barrier pylons shut round your ship and marched past the coupling that opens it");
            BossCatalog.Add<SiegeBattery>(14, "six loading strikes, then one shell that fills half the tunnel");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);
        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        // ---------------------------------------------------------------- 12

        static LevelDef NoMansCanyon()
        {
            LevelDef l = StageKit.Open(11);
            l.Theme.Background = new Color(0.07f, 0.06f, 0.12f);
            l.Theme.Fog = new Color(0.2f, 0.17f, 0.27f);
            l.Theme.Rock = new Color(0.5f, 0.46f, 0.6f);
            l.Theme.FogEnd = 175f;
            ObstacleLook stone = ObstacleLook.Of(11, Skin.Stone);
            stone.Body = new Color(0.3f, 0.27f, 0.36f);
            // Which wall fires, volley by volley: Left, Right, both of them High, both of them Low; - is a breath.
            Hazard Fire(Game g, string volleys, float beat, float lead = 3.4f) => Broadside.Create(g, volleys, beat, lead);
            Hazard Mines(Game g, float speed, params float[] round) => TrenchMines(g.HazardRoot, speed, Array.ConvertAll(round, a => g.Player.Angle + a));

            l.Add(Do(0f, g => { Gunports.Of(g); WarLine.Send(g, (0, -5f, 34f, 74f, 190f), (1, 7f, 41f, 88f, 330f), (0, 3f, 37f, 66f, 470f)); return null; }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DDGDDGDDGDDG", Streams = 2, SpinTurns = 1.3f, DiveEvery = 2.4f, FireEvery = 3.2f, ShotSpeed = 15f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Red ports are loading - cross to the quiet wall", 2.4f));
            l.Add(Do(0.1f, g => Fire(g, "LRLR", 2.5f, 3f)));
            l.Add(new TogetherStep(
                Do(0.4f, g => Fire(g, "RLRLRL", 2.1f)),
                new WaveStep(new WaveSpec { Pattern = "GDWGDWGDWGDW", Also = "Lancer", Streams = 3, SpinTurns = -1.4f, FormationSpin = 0.3f, DiveEvery = 2.5f, FireEvery = 3f, ShotSpeed = 15f, TimeLimit = 17f })));
            l.Add(new BannerStep("", "Mines adrift in the trench", 1.6f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Mines(g, 30f, 0f, 1.25f, -1.25f, 2.6f))
                .Add(1.9f, g => Mines(g, 31f, 0f, 0.8f, -0.8f, 1.9f, -2.2f))
                .Add(1.9f, g => Mines(g, 32f, 0f, 1f, 2.2f, -1.5f, -2.5f)));
            l.Add(new BannerStep("", "Both walls - high guns, then low", 1.6f));
            l.Add(new TogetherStep(
                Do(0.1f, g => Fire(g, "HOHLRO", 1.95f, 3f)),
                new HazardStep().Add(14f, g => Obstacles.Block(g.HazardRoot, stone, 36f, g.Player.Angle, 80f))));
            // The moment: both walls stop, for exactly as long as it takes one hospital ship to go through.
            l.Add(new BannerStep("", "Both walls have ceased fire", 1.5f));
            l.Add(Do(0.1f, g => { Gunports.Of(g).Truce = true; return HospitalShip.Create(g.HazardRoot, 15f); }));
            l.Add(Do(0f, g => { Gunports.Of(g).Truce = false; return null; }));
            l.Add(new BannerStep("", "She is clear - the guns are loading", 1.5f));
            l.Add(Do(0.1f, g => Fire(g, "LRLRHOLR", 1.7f, 2.4f)));
            StageKit.Breather(l, "Between the batteries - free points", 1.7f);
            l.Add(new BannerStep("", "Every battery on both fronts", 1.7f));
            l.Add(new TogetherStep(
                Do(0.1f, g => Fire(g, "LRLRHORLHLRO", 1.62f, 3f)),
                new WaveStep(new WaveSpec { Pattern = "GDGWGDGWGDGWGDGW", Also = "ShieldBearer Lancer", Streams = 4, SpinTurns = 1.5f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 16f, TimeLimit = 21f })));
            StageKit.BossFight(l, 11, "Minelayer on the rim - roll across it");
            return l;
        }

        /// <summary>Contact mines cut loose from the front, one on each of these angles: only between them is clear.</summary>
        static Obstacle TrenchMines(Transform parent, float speed, float[] angles)
        {
            ObstacleLook look = ObstacleLook.Of(11, Skin.Slab);
            look.Body = new Color(0.26f, 0.25f, 0.31f); look.Trim = new Color(1f, 0.25f, 0.16f); look.Calm = look.Alarm;
            Obstacle o = Obstacle.Create(parent, "Trench Mines", look, speed, 0.4f, 300);
            for (int i = 0; i < angles.Length; i++)
            {
                float phase = i * 1.9f;
                o.Ball(Dir(angles[i]) * 0.94f, 0.24f, t => new Obstacle.Pose { Turn = 0.05f * Mathf.Sin(t * 1.3f + phase), Warn = Mathf.Clamp01(1.8f - t) });
            }
            return o.Dress((on, i) => { Bare(on); MineShape(on, 0.24f, "trench"); on.gameObject.AddComponent<Tumble>().Rate = new Vector3(20f + 7f * i, 31f - 9f * i, 14f); }, true);
        }

        /// <summary>Without the plain edge an obstacle comes with: what it is dressed in says it better.</summary>
        internal static void Bare(Transform on) { foreach (Transform c in on) if (c.name == "Edge" || c.name == "End" || c.name == "Seam" || c.name.StartsWith("Lamp")) c.localScale = Vector3.zero; }

        /// <summary>A naval mine about its own middle: a plated ball, a belt of bolts, and contact horns all over it.</summary>
        internal static void MineShape(Transform on, float r, string key)
        {
            bool unit = r < 0.6f;
            Material hull = unit ? Skins.Grown(Surface.Plate, new Color(0.3f, 0.29f, 0.36f), 0.3f, 0.1f) : Skins.Of(Surface.Plate, new Color(0.3f, 0.29f, 0.36f), 1.6f, 0.1f);
            Act01A.Weld(on, "mine-hull-" + key, hull, s =>
            {
                s.Lump(Vector3.zero, Vector3.one * r, Quaternion.identity, 0.02f, 12, 8);
                for (int k = 0; k < 14; k++) { float a = k * Tunnel.TwoPi / 14f; s.Box(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r, new Vector3(r * 0.16f, r * 0.24f, r * 0.34f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)); }
            });
            Act01A.Weld(on, "mine-horns-" + key, Look.Lit(new Color(0.6f, 0.58f, 0.64f), 0.12f), s => Horns(r, (d, k) => s.Rod(d * r * 0.9f, d * r * 1.3f, r * 0.11f, 5, r * 0.055f)));
            Act01A.Weld(on, "mine-tips-" + key, Look.Glow(new Color(1f, 0.16f, 0.08f), 2.2f), s => Horns(r, (d, k) => s.Lump(d * r * 1.32f, Vector3.one * r * 0.1f, Quaternion.identity, 0f, 5, 4)));
        }
        static void Horns(float r, Action<Vector3, int> at)
        {
            const int n = 16;
            for (int k = 0; k < n; k++) { float y = 1f - (k + 0.5f) * 2f / n, a = k * 2.4f, q = Mathf.Sqrt(1f - y * y); at(new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q), k); }
        }

        // ---------------------------------------------------------------- 13

        static LevelDef BrokenArch()
        {
            LevelDef l = StageKit.Open(13);
            l.Theme.Background = new Color(0.12f, 0.075f, 0.12f);
            l.Theme.Fog = new Color(0.3f, 0.19f, 0.25f);
            l.Theme.Rock = new Color(0.58f, 0.46f, 0.5f);
            l.Theme.FogEnd = 175f;
            ObstacleLook deck = ObstacleLook.Of(13, Skin.Slab);
            deck.Body = new Color(0.36f, 0.3f, 0.32f); deck.Trim = new Color(0.5f, 0.24f, 0.12f);
            ObstacleLook iron = ObstacleLook.Of(13);
            iron.Body = new Color(0.34f, 0.29f, 0.31f);
            // Three bays to a bridge, left to right: x is cracked and falls, . holds. 1 and 2 fall one after the other.
            Hazard Bridge(Game g, string bays, float speed) => FallingBridge(g.HazardRoot, deck, bays, speed);
            // The bay the ship is under, cracked, and perhaps another.
            string Over(Game g, bool two) { int b = Bay(g); char[] c = { '.', '.', '.' }; c[b] = 'x'; if (two) c[b == 1 ? (Random.value < 0.5f ? 0 : 2) : 1] = 'x'; return new string(c); }

            l.Add(Do(0f, g => { WarLine.Send(g, (0, -47f, 8f, 92f, 170f), (1, 49f, 13f, 98f, 215f), (0, -52f, -9f, 80f, 330f), (1, 46f, -6f, 84f, 370f), (0, -44f, 20f, 88f, 500f), (1, 54f, 21f, 96f, 530f)); return null; }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "2D22D22D22", Also = "Mortar", Streams = 2, SpinTurns = 1.2f, EnterTime = 2.9f, DiveEvery = 2.5f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Light along a span - it is about to fall", 2.1f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Bridge(g, "...", 30f))
                .Add(1.6f, g => Bridge(g, Over(g, false), 30f))
                .Add(2.4f, g => Bridge(g, Over(g, false), 31f))
                .Add(2.3f, g => Bridge(g, Over(g, true), 31f)));
            l.Add(new TogetherStep(
                new HazardStep().Add(1.4f, g => Bridge(g, Over(g, true), 32f)).Add(3.4f, g => Bridge(g, Over(g, true), 32f)).Add(3.4f, g => Bridge(g, "x.x", 32f)).Add(3.2f, g => Bridge(g, Over(g, true), 32f)),
                new WaveStep(new WaveSpec { Pattern = "2D22D22D22D2", Also = "Minelayer", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.8f, FormationSpin = 0.3f, DiveEvery = 2.3f, FireEvery = 3f, ShotSpeed = 15f, TimeLimit = 17f })));
            l.Add(new BannerStep("", "They are walking the shells along the deck", 1.8f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Bridge(g, "12.", 34f))
                .Add(1.9f, g => Bridge(g, ".21", 34f))
                .Add(1.9f, g => Obstacles.Span(g.HazardRoot, iron, 34f, 0f, -0.62f, 0.12f))
                .Add(1.6f, g => Bridge(g, "x.x", 34f))
                .Add(1.9f, g => Bridge(g, "1.2", 35f))
                .Add(1.9f, g => Bridge(g, Over(g, true), 35f)));
            // The moment: the central arch falls in one piece, and its opening is the only way past.
            l.Add(new BannerStep("", "The central arch is coming down - get under it", 1.9f));
            l.Add(new HazardStep()
                .Add(0.1f, g => GreatArch(g.HazardRoot, deck, 17f))
                .Add(1.2f, g => { Shelled(3f); return null; }).Add(1.1f, g => { Shelled(2f); return null; }).Add(0.9f, g => { Shelled(4f); return null; }));
            l.Add(new BannerStep("", "It won't stand much longer - watch the posts", 1.6f));
            l.Add(new GiveWayStep("LBR", 2.7f));      // RSG-T301
            StageKit.Breather(l, "Dray's cargo, cut loose - free points", -1.6f);
            l.Add(new BannerStep("", "The whole length is failing", 1.8f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Bridge(g, Over(g, true), 36f))
                .Add(1.7f, g => Bridge(g, ".12", 36f))
                .Add(1.7f, g => Bridge(g, "x.x", 36f))
                .Add(1.6f, g => Obstacles.Crossed(g.HazardRoot, iron, 36f, 0f, 0.8f, 0.07f, 0.3f))
                .Add(1.6f, g => Bridge(g, "21.", 37f))
                .Add(1.7f, g => Bridge(g, Over(g, true), 37f))
                .Add(1.7f, g => Bridge(g, Over(g, true), 37f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "B22D22B22D22B2", Streams = 4, SpinTurns = 1.6f, TwoRings = true, EnterTime = 2.7f, FormationSpin = 0.32f, DiveEvery = 2.1f, FireEvery = 2.5f, ShotSpeed = 16f, TimeLimit = 20f }));
            StageKit.BossFight(l, 13, "Siege machine under the span - watch the charges");
            return l;
        }

        /// <summary>Which third of a bridge the ship would pass under: 0 left, 1 the middle, 2 right.</summary>
        static int Bay(Game g) { float x = Mathf.Cos(g.Player.Angle); return x < -0.45f ? 0 : x > 0.45f ? 2 : 1; }

        /// <summary>A shell bursts somewhere on the bridges ahead: only light and noise.</summary>
        static void Shelled(float seed)
        {
            var at = new Vector3(Mathf.Sin(seed * 7.1f) * 11f, 9f + 3f * Mathf.Sin(seed * 3.3f), 48f + 6f * seed);
            Vfx.I.Fireball(at, 2.6f, new Color(1f, 0.6f, 0.25f));
            Effects.I.Debris(at, new Color(0.45f, 0.36f, 0.36f), 9, 1.8f);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.55f);
            Juice.I.Shake(0.2f);
        }

        static readonly Color CrackLight = new Color(1f, 0.46f, 0.09f), Work = new Color(1f, 0.72f, 0.36f);

        /// <summary>
        /// A bridge of three bays carried over the tunnel. A bay with light in its cracks drops as you reach it, deck, arch and
        /// all, and stops up that third of the tunnel from top to bottom; the others hold.
        /// </summary>
        static Obstacle FallingBridge(Transform parent, ObstacleLook look, string bays, float speed)
        {
            const float Up = 2.28f, Fall = 0.4f;
            Obstacle o = Obstacle.Create(parent, "Falling Bridge", look, speed, 0.4f, 300);
            var cracked = new List<bool>();
            for (int i = 0; i < 3; i++)
            {
                char c = bays[i];
                float x = (i - 1) * 0.93f, lands = c == '1' ? 0.95f : c == '2' ? 0.55f : 0.62f;
                bool falls = c != '.';
                cracked.Add(falls);
                o.Bar(new Vector2(x, 1.12f), new Vector2(x, -1.12f), i == 1 ? 0.43f : 0.46f, t =>
                {
                    if (!falls) return new Obstacle.Pose { Shift = new Vector2(0f, Up) };
                    float k = Mathf.Clamp01((lands + Fall - t) / Fall), shake = t > lands + Fall && t < lands + Fall + 0.7f ? 0.012f * Mathf.Sin(t * 90f) : 0f;
                    return new Obstacle.Pose { Shift = new Vector2(shake, Up * (1f - k * k)), Swing = 0.05f * k * (x < 0f ? 1f : -1f), Warn = Mathf.Clamp01(0.45f + (lands + Fall + 0.7f - t)) };
                });
                if (falls)
                {
                    float hit = Hazard.FlightOf(speed) - lands - Fall;
                    Cue.In(o.gameObject, hit - Incoming.Flight, () => Incoming.At(o.transform, new Vector3(x, 1.75f, -0.3f), x < 0f ? 1f : -1f));
                    Cue.In(o.gameObject, hit, () => Struck(o.transform, x));
                }
            }
            for (int s = -1; s <= 1; s += 2) o.Bar(new Vector2(s * 1.6f, 3.4f), new Vector2(s * 1.6f, -2.4f), 0.17f);
            Material pale = Skins.Grown(Surface.Stone, new Color(0.42f, 0.36f, 0.38f), 0.7f, 0.12f), body = Skins.Grown(Surface.Plate, look.Body, 0.9f, 0.12f), dark = Look.Lit(new Color(0.09f, 0.075f, 0.09f), 0.05f), rust = Look.Lit(new Color(0.42f, 0.22f, 0.15f), 0.1f);
            return o.Dress((on, i) =>
            {
                bool pier = i > 2, falls = !pier && cracked[i];
                // The red edge is a promise that it kills: only what is coming down gives it.
                if (!falls) foreach (Transform c in on) if (c.name == "Edge" || c.name == "End") c.localScale = Vector3.zero;
                if (pier)
                {
                    Act01A.Weld(on, "pier-courses", pale, s => { for (int k = 0; k < 7; k++) s.Box(new Vector3(-2.5f + k * 0.85f, 0f, 0f), new Vector3(0.14f, 0.44f, 0.52f)); });
                    Act01A.Weld(on, "pier-braces", rust, s => { for (int k = 0; k < 6; k++) s.Beam(new Vector3(-2.5f + k * 0.85f, (k % 2 - 0.5f) * 0.3f, -0.23f), new Vector3(-1.65f + k * 0.85f, (0.5f - k % 2) * 0.3f, -0.23f), 0.05f); });
                    return;
                }
                // Along x the bay runs down: roadway and blast shields at the top of it, ribbed armour, and the arch at its foot.
                float w = i == 1 ? 0.86f : 0.92f;
                string kind = i == 1 ? "-mid" : "-side";
                Act01A.Weld(on, "bay-hollow", dark, s => { for (int k = 0; k < 9; k++) { float a = Mathf.PI * 0.5f + (k + 0.5f) * Mathf.PI / 9f; s.Beam(new Vector3(1.12f, 0f, -0.21f), new Vector3(1.12f + Mathf.Cos(a) * 0.28f, Mathf.Sin(a) * 0.28f, -0.21f), 0.1f); } });
                Act01A.Weld(on, "bay-ribs" + kind, pale, s =>
                {
                    for (int k = 0; k < 11; k++) { float a = Mathf.PI * 0.5f + (k + 0.5f) * Mathf.PI / 11f; s.Box(new Vector3(1.12f + Mathf.Cos(a) * 0.34f, Mathf.Sin(a) * 0.34f, -0.23f), new Vector3(0.1f, 0.092f, 0.1f), Forge.Turn(a * Mathf.Rad2Deg)); }
                    for (int k = 0; k < 4; k++) s.Box(new Vector3(-1.02f + k * 0.42f, 0f, -0.215f), new Vector3(0.07f, w, 0.07f));
                    for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(-0.1f, e * w * 0.47f, -0.22f), new Vector3(2f, 0.06f, 0.08f));
                });
                Act01A.Weld(on, "bay-shields" + kind, body, s =>
                {
                    for (int k = -1; k <= 1; k++) s.Box(new Vector3(-1.2f, k * 0.29f, -0.12f), new Vector3(0.2f, 0.24f, 0.1f), Quaternion.Euler(0f, 24f, 0f)).Box(new Vector3(-0.8f + 0.42f * (k + 1), k * 0.16f, -0.23f), new Vector3(0.24f, 0.26f, 0.06f), Forge.Turn(k * 7f));
                });
                Act01A.Weld(on, "bay-rods" + kind, rust, s =>
                {
                    for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 6; k++) { float y = e * (w * 0.5f - 0.05f - 0.03f * (k % 3)), x = -0.9f + k * 0.34f; s.Rod(new Vector3(x, y, -0.2f), new Vector3(x + 0.1f - 0.05f * (k % 4), y - e * 0.1f, -0.36f - 0.03f * (k % 2)), 0.012f, 4, 0f); }
                });
                if (!falls) { Act01A.Weld(on, "bay-slits", Look.Lit(new Color(0.3f, 0.5f, 0.62f), 0.7f), s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 2; k++) s.Box(new Vector3(0.45f - k * 0.84f, e * 0.24f, -0.225f), new Vector3(0.035f, 0.16f, 0.03f)); }); return; }
                // The crack of light: it runs up from the arch, forking, along the whole span.
                Act01A.Weld(on, "bay-crack-" + i, Look.Glow(CrackLight, 2.3f), s =>
                {
                    float Jag(int k) => Mathf.Repeat(Mathf.Sin((k + i * 17f) * 12.9898f) * 43758.5f, 1f) - 0.5f;
                    var from = new Vector3(0.84f, 0f, -0.262f);
                    float drift = 0f;
                    for (int k = 0; k < 24; k++)
                    {
                        drift = Mathf.Clamp(drift + Jag(k) * 0.17f, -0.3f, 0.3f);
                        var to = new Vector3(from.x - 0.045f - 0.05f * (Jag(k + 50) + 0.5f), drift, -0.262f);
                        s.Beam(from, to, 0.024f * (1f - k / 30f));
                        if (k % 4 == 2)
                        {
                            // A hairline off it, two kinks long.
                            Vector3 mid = to + new Vector3(-0.05f, Jag(k + 9) * 0.22f, 0f), end = mid + new Vector3(-0.08f, Jag(k + 9) * 0.3f, 0f);
                            s.Beam(to, mid, 0.011f).Rod(mid, end, 0.006f, 4, 0f);
                        }
                        from = to;
                    }
                });
            });
        }

        static void Struck(Transform bridge, float x)
        {
            Vector3 at = bridge.position + new Vector3(x, 1.6f, -0.3f) * bridge.localScale.x;
            Vfx.I.Fireball(at, 1.5f, new Color(1f, 0.6f, 0.25f));
            Effects.I.Debris(at, new Color(0.5f, 0.42f, 0.42f), 8, 1.3f);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.7f);
            Juice.I.Shake(0.16f);
        }

        /// <summary>The middle of the longest bridge of the war, coming down whole, slowly, turning a little, still burning.
        /// Its opening will be low in the ring as it goes by.</summary>
        static Obstacle GreatArch(Transform parent, ObstacleLook look, float speed)
        {
            float flight = Hazard.FlightOf(speed);
            Obstacle.Motion fall = t =>
            {
                float k = Mathf.Clamp01(1f - t / flight);
                return new Obstacle.Pose { Shift = new Vector2(0f, t > 0f ? 2.3f * (1f - k * k) : t * 0.6f), Swing = 0.05f * t, Warn = Mathf.Clamp01(1.6f - t) };
            };
            Obstacle o = Obstacle.Create(parent, "Great Arch", look, speed, 0.5f, 1500);
            o.Bar(new Vector2(-1.9f, 1.12f), new Vector2(1.9f, 1.12f), 1.17f, fall);                 // over the opening
            for (int s = -1; s <= 1; s += 2) o.Bar(new Vector2(s * 1.28f, -1.9f), new Vector2(s * 1.28f, -0.05f), 0.62f, fall);
            o.Bar(new Vector2(-1.9f, -1.6f), new Vector2(1.9f, -1.6f), 0.3f, fall);                  // its sill
            Cue.In(o.gameObject, flight - 3.4f, () => { AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.4f); Juice.I.Shake(0.5f); });
            Cue.In(o.gameObject, flight - 0.1f, () => { AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.5f); Juice.I.Shake(0.4f); });
            Material pale = Skins.Grown(Surface.Stone, new Color(0.42f, 0.36f, 0.38f), 0.7f, 0.12f), body = Skins.Grown(Surface.Plate, look.Body, 0.9f, 0.12f), rust = Look.Lit(new Color(0.42f, 0.22f, 0.15f), 0.1f);
            return o.Dress((on, i) =>
            {
                // Only the four edges of the opening itself stay hot.
                foreach (Transform c in on)
                    if (c.name == "End" || (c.name == "Edge" && ((i == 0 && c.localPosition.y > 0f) || (i == 3 && c.localPosition.y < 0f) || ((i == 1 || i == 2) && c.localPosition.y * (i == 1 ? 1f : -1f) < 0f)))) c.localScale = Vector3.zero;
                if (i != 0)
                {
                    Act01A.Weld(on, i == 3 ? "arch-sill" : "arch-leg", pale, s => { for (int k = -2; k <= 2; k++) s.Box(new Vector3(k * (i == 3 ? 0.7f : 0.4f), 0f, -0.27f), new Vector3(0.09f, i == 3 ? 0.5f : 1.1f, 0.08f)); });
                    if (i != 3) Act01A.Weld(on, "arch-leg-braces", rust, s => { for (int k = -2; k < 2; k++) s.Beam(new Vector3(k * 0.4f, -0.5f, -0.27f), new Vector3(k * 0.4f + 0.4f, 0.5f, -0.27f), 0.05f).Beam(new Vector3(k * 0.4f, 0.5f, -0.26f), new Vector3(k * 0.4f + 0.4f, -0.5f, -0.26f), 0.05f); });
                    return;
                }
                // Rib segments in a great bow over the opening; blast shields, floodlights and a dead gun along the top.
                Act01A.Weld(on, "arch-bow", pale, s =>
                {
                    for (int k = -6; k <= 6; k++)
                    {
                        float a = Mathf.PI * 0.5f - k * 0.225f;
                        for (int row = 0; row < 2; row++) { float r = 1.02f + 0.3f * row; s.Box(new Vector3(Mathf.Cos(a) * r, -1.42f + Mathf.Sin(a) * r * 0.86f, -0.29f + 0.03f * row), new Vector3(row == 0 ? 0.2f : 0.13f, 0.21f + 0.07f * row, 0.12f), Forge.Turn(a * Mathf.Rad2Deg)); }
                    }
                    for (int k = -3; k <= 3; k++) s.Box(new Vector3(k * 0.56f, 0.86f, -0.27f), new Vector3(0.1f, 0.62f, 0.09f));
                });
                Act01A.Weld(on, "arch-shields", body, s =>
                {
                    for (int k = -4; k <= 4; k++) s.Box(new Vector3(k * 0.42f, 1.26f, -0.2f), new Vector3(0.36f, 0.3f, 0.1f), Quaternion.Euler(-22f, 0f, k * 2f));
                    s.Box(new Vector3(0.75f, 1.5f, 0f), new Vector3(0.6f, 0.3f, 0.5f)).Rod(new Vector3(0.72f, 1.54f, -0.2f), new Vector3(0.1f, 1.86f, -0.5f), 0.055f, 7);
                    for (int k = 0; k < 7; k++) s.Box(new Vector3(-1.5f + 0.5f * k, 0.32f + 0.07f * Mathf.Sin(k * 5f), -0.28f), new Vector3(0.34f, 0.24f, 0.08f), Forge.Turn(6f * Mathf.Sin(k * 3f)));
                });
                Act01A.Weld(on, "arch-torn", rust, s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 11; k++) s.Rod(new Vector3(e * 1.85f, -1.05f + k * 0.21f, -0.1f), new Vector3(e * (2.1f + 0.16f * ((k * 3) % 4)), -1.12f + k * 0.21f - 0.05f * (k % 3), -0.15f + 0.05f * (k % 3)), 0.03f, 4, 0f); });
                Act01A.Weld(on, "arch-lamps", Look.Glow(Work, 2f), s => { for (int k = -4; k <= 4; k++) if (k % 3 != 1) s.Box(new Vector3(k * 0.42f, 0.56f, -0.3f), new Vector3(0.18f, 0.03f, 0.03f)); });
                for (int k = 0; k < 4; k++) Burning.On(on, new Vector3(-1.5f + k * 0.95f, 1.3f - 0.5f * (k % 2), -0.35f), 2.2f, 105f);
            });
        }

        // ---------------------------------------------------------------- 14

        static LevelDef PrisonHulks()
        {
            LevelDef l = StageKit.Open(15);
            l.Theme.Background = new Color(0.035f, 0.055f, 0.085f);
            l.Theme.Fog = new Color(0.11f, 0.17f, 0.23f);
            l.Theme.Rock = new Color(0.48f, 0.55f, 0.64f);
            l.Theme.FogEnd = 185f;
            // Where the slack one hangs, from where you are; the tight ones are spread round from there.
            Hazard Chains(Game g, float slack, int tight = 1, float drift = 0f, float quick = 1f) => Mooring.Create(g.HazardRoot, g.Player.Angle + slack, tight, drift, quick);
            Hazard Anchor(Game g, float speed, float phase, float way) => DraggedAnchor(g.HazardRoot, speed, g.Player.Angle, phase, way);
            var lamp = new Color(0.4f, 0.47f, 0.36f);

            l.Add(Do(0f, g => { HulkLine.Of(g); return null; }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "TQTQTQTQTQ", Streams = 2, SpinTurns = 1.1f, EnterTime = 3f, DiveEvery = 2.7f, FireEvery = 3.4f, ShotSpeed = 14f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "The tight chain will part - stay by the slack one", 2.4f));
            l.Add(new HazardStep().Add(0.1f, g => Chains(g, 0.7f)).Add(3.8f, g => Chains(g, 1.9f)).Add(3.6f, g => Chains(g, -2.4f)));
            l.Add(new TogetherStep(
                new HazardStep().Add(1.2f, g => Chains(g, 1.8f)).Add(4.2f, g => Chains(g, -1.9f)).Add(4.2f, g => Chains(g, 2.2f, 2)),
                new WaveStep(new WaveSpec { Pattern = "SQSSQSSQSSQS", Also = "Ambusher Ambusher", Streams = 3, SpinTurns = -1.2f, EnterTime = 2.9f, FormationSpin = 0.24f, DiveEvery = 2.5f, FireEvery = 3f, ShotSpeed = 14.5f, TimeLimit = 17f })));
            l.Add(new BannerStep("", "Anchors dragging", 1.4f));
            l.Add(new HazardStep().Add(0.1f, g => Anchor(g, 29f, 0f, 1f)).Add(2.3f, g => Anchor(g, 30f, 0f, -1f)).Add(2.3f, g => Anchor(g, 31f, 0.06f, 1f)));
            // The moment: two prison hulks lie alongside, and the ports light one by one as the people in them see you.
            l.Add(new BannerStep("", "Power in the cell decks. Someone is alive", 1.8f));
            l.Add(new TogetherStep(
                Do(0.1f, g => CellDecks.Create(g.HazardRoot)),
                new HazardStep()
                    .Add(6.2f, g => LightFan.Create(g.HazardRoot, 62f, new[] { g.Player.Angle + 2.4f }, 0.3f, -0.85f, 1.4f, 3.4f, lamp))
                    .Add(5.4f, g => LightFan.Create(g.HazardRoot, 62f, new[] { g.Player.Angle - 2.4f }, 0.3f, 0.95f, 1.4f, 3.2f, lamp))));
            StageKit.Breather(l, "Between the hulks - free points", 1.4f, 14);
            l.Add(new BannerStep("", "The whole line is breaking its moorings", 1.7f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Chains(g, 1.7f, 2, 0f, 0.85f))
                .Add(3.2f, g => Chains(g, -1.6f, 1, 0.8f, 0.85f))
                .Add(3.6f, g => Chains(g, 2.3f, 2, -0.8f, 0.85f))
                .Add(3.4f, g => Anchor(g, 32f, 0f, 1f))
                .Add(1.7f, g => Chains(g, 1.9f, 3, 0f, 0.8f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "TSQSTSQSTSQSTS", Also = "Tether", Streams = 4, SpinTurns = 1.4f, TwoRings = true, EnterTime = 2.8f, FormationSpin = 0.28f, DiveEvery = 2.1f, FireEvery = 2.6f, ShotSpeed = 15.5f, TimeLimit = 20f }));
            StageKit.BossFight(l, 15, "Warden ship ahead, towing cell blocks");
            return l;
        }

        /// <summary>A warship's anchor torn off the bottom of a hulk, swinging across the tunnel on its cable: shank, stock and
        /// two flukes, each as solid as it looks. It comes through the place you were in.</summary>
        static Obstacle DraggedAnchor(Transform parent, float speed, float angle, float phase, float way)
        {
            ObstacleLook iron = ObstacleLook.Of(15, Skin.Slab);
            iron.Body = new Color(0.33f, 0.36f, 0.4f); iron.Trim = new Color(0.5f, 0.3f, 0.2f);
            const float period = 2.6f, swing = 0.5f;
            Obstacle o = Obstacle.Create(parent, "Dragged Anchor", iron, speed, 0.26f, 300);
            Vector2 d = Dir(angle), n = new Vector2(-d.y, d.x), hinge = d * 2.1f, crown = -d * 0.62f;
            Obstacle.Motion move = t => new Obstacle.Pose { Swing = way * swing * Mathf.Sin((phase - t / period) * Tunnel.TwoPi), Warn = Mathf.Clamp01(1.6f - t) };
            o.Bar(hinge, d * 0.75f, 0.05f, move, hinge);                                  // cable
            o.Bar(d * 0.75f, crown, 0.09f, move, hinge);                                  // shank
            o.Bar(d * 0.55f - n * 0.36f, d * 0.55f + n * 0.36f, 0.06f, move, hinge);     // stock
            for (int s = -1; s <= 1; s += 2) o.Bar(crown, crown + n * s * 0.62f + d * 0.42f, 0.1f, move, hinge);
            Material plate = Skins.Grown(Surface.Plate, iron.Body, 0.6f, 0.12f), link = Look.Lit(new Color(0.55f, 0.6f, 0.68f), 0.12f), rust = Look.Lit(new Color(0.44f, 0.27f, 0.19f), 0.08f);
            return o.Dress((on, i) =>
            {
                foreach (Transform c in on) if (c.name == "Edge") c.localScale = new Vector3(c.localScale.x, c.localScale.y * 0.4f, c.localScale.z * 0.6f);
                if (i == 0) { Act01A.Weld(on, "anchor-cable", link, s => { for (int k = 0; k < 12; k++) s.Box(new Vector3(-0.64f + k * 0.116f, 0f, -0.08f), new Vector3(0.11f, k % 2 == 0 ? 0.13f : 0.05f, k % 2 == 0 ? 0.05f : 0.13f)); }); return; }
                if (i == 1) { Act01A.Weld(on, "anchor-shank", plate, s => s.Tube(new[] { new Vector3(-0.68f, 0f, -0.06f), new Vector3(0f, 0f, -0.1f), new Vector3(0.7f, 0f, -0.06f) }, new[] { 0.08f, 0.1f, 0.15f }, 6)); Act01A.Weld(on, "anchor-collar", rust, s => { for (int k = -1; k <= 1; k++) s.Box(new Vector3(k * 0.42f, 0f, -0.1f), new Vector3(0.08f, 0.24f, 0.24f)); }); return; }
                if (i == 2) { Act01A.Weld(on, "anchor-stock", plate, s => s.Tube(new[] { new Vector3(-0.37f, 0f, -0.08f), new Vector3(0f, 0f, -0.1f), new Vector3(0.37f, 0f, -0.08f) }, new[] { 0.05f, 0.075f, 0.05f }, 6)); return; }
                Act01A.Weld(on, "anchor-fluke", plate, s => s.Tube(new[] { new Vector3(-0.38f, 0f, -0.04f), new Vector3(0f, 0f, -0.1f), new Vector3(0.22f, 0f, -0.1f), new Vector3(0.4f, 0f, -0.02f) }, new[] { 0.12f, 0.12f, 0.17f, 0f }, 5, 0.7f));
            });
        }

        // ---------------------------------------------------------------- 15

        static LevelDef FlakCorridor()
        {
            LevelDef l = StageKit.Open(14);
            l.Theme.Background = new Color(0.075f, 0.035f, 0.11f);
            l.Theme.Fog = new Color(0.21f, 0.1f, 0.26f);
            l.Theme.Rock = new Color(0.5f, 0.4f, 0.6f);
            l.Theme.FogEnd = 180f;
            // One shell over the whole tunnel with a fragment on you; or a salvo of small ones, set round from where you are.
            Hazard Shell(Game g, int fragments, float speed, float spin = 0f) => Flak.Burst(g.HazardRoot, fragments, g.Player.Angle, speed, spin);
            Hazard Salvo(Game g, float speed, params float[] round) => Flak.Salvo(g.HazardRoot, speed, Array.ConvertAll(round, a => g.Player.Angle + a));

            l.Add(Do(0f, g => { FlakBelt.Of(g); return null; }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJJJJJJJJJJJ", Also = "Strafer", Streams = 3, SpinTurns = 1.7f, EnterTime = 2.4f, SpawnGap = 0.12f, DiveEvery = 2.1f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Shells burst ahead of you - fly between the fragments", 2.4f));
            l.Add(new HazardStep().Add(0.1f, g => Shell(g, 3, 30f)).Add(2.6f, g => Shell(g, 4, 31f)).Add(2.6f, g => Shell(g, 5, 32f)));
            l.Add(new TogetherStep(
                new HazardStep().Add(1.4f, g => Salvo(g, 32f, 0f, 1.6f, -1.6f)).Add(2.6f, g => Shell(g, 4, 33f, 0.35f)).Add(3f, g => Salvo(g, 33f, 0f, 0.9f, 2.2f, 3.1f, -1.5f)).Add(2.8f, g => Shell(g, 5, 34f, -0.35f)),
                new WaveStep(new WaveSpec { Pattern = "JGJJGJJGJJGJ", Also = "Flanker", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = 0.35f, DiveEvery = 2.2f, FireEvery = 2.8f, ShotSpeed = 16f, TimeLimit = 16f })));
            l.Add(new BannerStep("", "They have our range", 1.4f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Shell(g, 6, 36f)).Add(1.6f, g => Salvo(g, 36f, 0f, 1.1f, -1.1f, 2.4f, -2.4f)).Add(1.6f, g => Shell(g, 4, 37f, 0.5f)).Add(1.7f, g => Shell(g, 5, 37f, -0.5f)).Add(1.6f, g => Salvo(g, 37f, 0f, 0.95f, 1.9f, 2.85f, -1.4f)));
            // The moment: the whole barrage stops, and somewhere ahead one gun begins to load.
            l.Add(Do(0f, g => { FlakBelt.Of(g).Silent = true; return null; }));
            l.Add(new BannerStep("", "The barrage has stopped", 1.8f));
            l.Add(Do(0.6f, g => CityGun.Create(g.HazardRoot)));
            l.Add(Do(0f, g => { FlakBelt.Of(g).Silent = false; return null; }));
            StageKit.Breather(l, "The belt is reloading - free points", 1.8f, 14);
            l.Add(new BannerStep("", "Full barrage", 1.6f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Shell(g, 5, 38f, 0.4f)).Add(1.45f, g => Shell(g, 5, 38f, -0.4f)).Add(1.5f, g => Salvo(g, 38f, 0f, 1f, -1f, 2.1f, -2.1f)).Add(1.45f, g => Shell(g, 6, 39f, 0.3f))
                .Add(1.5f, g => Shell(g, 3, 39f, 0.9f)).Add(1.6f, g => Salvo(g, 39f, 0f, 0.9f, 1.8f, -0.9f, -2.2f)).Add(1.45f, g => Shell(g, 6, 39f, -0.5f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "JBJGJBJGJBJGJBJG", Also = "Flanker Homer", Streams = 4, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.38f, DiveEvery = 1.9f, FireEvery = 2.3f, ShotSpeed = 17f, TimeLimit = 20f }));
            StageKit.BossFight(l, 14, "Gun fortress - count six strikes, then move");
            return l;
        }
    }

    // ================================================================ what only these stages have

    /// <summary>Does something once, so many seconds from now, if what it is on is still there.</summary>
    public sealed class Cue : MonoBehaviour
    {
        float left;
        Action act;
        public static void In(GameObject on, float seconds, Action act) { var c = on.AddComponent<Cue>(); c.left = seconds; c.act = act; }
        void Update() { if ((left -= Time.deltaTime) > 0f) return; enabled = false; act(); }
    }

    /// <summary>Turns over slowly as it drifts.</summary>
    public sealed class Tumble : MonoBehaviour
    {
        public Vector3 Rate;
        void Update() => transform.Rotate(Rate * Time.deltaTime);
    }

    /// <summary>A place on something that is on fire, once it is near enough to see.</summary>
    public sealed class Burning : MonoBehaviour
    {
        float size, from, next;
        public static void On(Transform on, Vector3 at, float size, float from)
        {
            var b = new GameObject("Fire").AddComponent<Burning>();
            b.transform.SetParent(on, false);
            b.transform.localPosition = at;
            b.size = size; b.from = from;
        }
        void Update()
        {
            float z = transform.position.z;
            if ((next -= Time.deltaTime) > 0f || z > from || z < 1f) return;
            next = Random.Range(0.05f, 0.09f);
            Vfx.I.Burn(transform.position, size, Random.Range(0.1f, 0.7f));
        }
    }

    /// <summary>A shell on its way down to a place on something: a streak, running out behind to a point.</summary>
    public sealed class Incoming : MonoBehaviour
    {
        public const float Flight = 0.42f;
        Vector3 to, from;
        float age;
        public static void At(Transform on, Vector3 to, float side)
        {
            if (on == null) return;
            Vector3 way = new Vector3(side * 0.75f, 1f, 0.35f).normalized;
            Transform t = MeshKit.Child(on, "Incoming", MeshKit.Pyramid(5, 0.05f, 1.5f), Look.Glow(new Color(1f, 0.55f, 0.2f), 2.2f), to + way * 4.5f, Vector3.zero).transform;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, way);
            var i = t.gameObject.AddComponent<Incoming>();
            i.to = to; i.from = to + way * 4.5f;
        }
        void Update()
        {
            age += Time.deltaTime / Flight;
            transform.localPosition = Vector3.Lerp(from, to, age);
            if (age >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>Scenery that is on the hazard list so it lives and goes with the stage: it never touches anything.</summary>
    public abstract class Bystander : Hazard
    {
        protected static Vector3 Bend(float z) => Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, z)) : Vector3.zero;
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        public override bool Threatens(float angle, float within) => false;
    }

    /// <summary>
    /// The two fleets, passing along the course and shelling each other across it: real warships where the fleet is
    /// installed, polygon ones where it isn't. Side 0 is Hask, red; side 1 is Concord, blue.
    /// </summary>
    public sealed class WarLine : Bystander
    {
        const float Speed = 13f, Far = 560f, Shell = 120f;
        sealed class Ship { public Transform T; public int Side; public Vector2 At; public float Z, Length, Reload; }
        sealed class Round { public Transform T; public Vector3 Way; public float Left; public Ship To; }
        readonly List<Ship> ships = new List<Ship>();
        readonly Round[] rounds = new Round[14];
        float hush;

        public static void Send(Game g, params (int side, float x, float y, float length, float z)[] line)
        {
            var go = new GameObject("War Line");
            go.transform.SetParent(g.HazardRoot, false);
            var w = go.AddComponent<WarLine>();
            for (int i = 0; i < line.Length; i++)
            {
                (int side, float x, float y, float length, float z) = line[i];
                w.ships.Add(new Ship { T = Make(go.transform, side, i * 5 + side, length), Side = side, At = new Vector2(x, y), Z = z, Length = length, Reload = Random.Range(0.4f, 2f) });
            }
            for (int i = 0; i < w.rounds.Length; i++)
            {
                // Built pointing along +z, its tail behind it running out to nothing.
                Transform t = new GameObject("Round").transform;
                t.SetParent(go.transform, false);
                Color c = i % 2 == 0 ? new Color(1f, 0.32f, 0.16f) : new Color(0.25f, 0.6f, 1f);
                Blaze.Shot(t, "Streak", c, 0.4f, 9f, 0.4f);
                t.gameObject.SetActive(false);
                w.rounds[i] = new Round { T = t };
            }
            g.AddHazard(w);
        }

        /// <summary>A capital ship, bow along +z.</summary>
        static Transform Make(Transform on, int side, int pick, float length)
        {
            Transform t = Fleet.Make(on, side == 0 ? "VoidWhale" : "GalacticLeopard", pick, side == 0 ? Livery.Red : Livery.Blue, length, 2.2f);
            if (t == null)
            {
                t = new GameObject("Warship").transform;
                t.SetParent(on, false);
                Transform body = new GameObject("Body").transform;
                body.SetParent(t, false);
                body.localScale = Vector3.one * length;
                Color paint = side == 0 ? new Color(0.4f, 0.15f, 0.16f) : new Color(0.17f, 0.24f, 0.42f);
                Act01A.Weld(body, "warship-hull", Skins.Of(Surface.Plate, paint, 9f, 0.1f), s =>
                {
                    s.Tube(new[] { new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, -0.3f), new Vector3(0f, 0f, 0.2f), new Vector3(0f, -0.01f, 0.5f) }, new[] { 0.07f, 0.1f, 0.075f, 0.012f }, 6, 0.6f);
                    s.Box(new Vector3(0f, 0.07f, -0.2f), new Vector3(0.05f, 0.07f, 0.16f)).Box(new Vector3(0f, 0.12f, -0.24f), new Vector3(0.07f, 0.03f, 0.06f));
                    for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 0.12f, 0f, -0.33f), new Vector3(0.07f, 0.05f, 0.26f)).Box(new Vector3(e * 0.05f, 0.06f, 0.08f), new Vector3(0.03f, 0.025f, 0.06f));
                });
                Act01A.Weld(body, "warship-lights" + side, Look.Glow(side == 0 ? new Color(1f, 0.4f, 0.2f) : new Color(0.4f, 0.75f, 1f), 1.8f), s =>
                {
                    for (int e = -1; e <= 1; e += 2) { s.Box(new Vector3(e * 0.12f, 0f, -0.47f), new Vector3(0.05f, 0.03f, 0.02f)); for (int k = 0; k < 7; k++) s.Box(new Vector3(e * 0.093f, 0f, -0.18f + k * 0.05f), new Vector3(0.008f, 0.006f, 0.022f)); }
                });
            }
            return t;
        }

        public override void Tick(float dt, Game game)
        {
            bool closing = game.Boss != null, any = false;
            foreach (Ship s in ships)
            {
                s.Z -= Speed * dt;
                if (s.Z < -s.Length) { if (closing) continue; s.Z += Far; }
                any = true;
                Vector3 at = Bend(s.Z), way = Bend(s.Z + 12f) - Bend(Mathf.Max(0f, s.Z - 12f));
                s.T.localPosition = new Vector3(s.At.x + at.x, s.At.y + at.y + 0.8f * Mathf.Sin(Time.time * 0.4f + s.Length), s.Z);
                s.T.localRotation = Quaternion.LookRotation(new Vector3(way.x, way.y, -24f), Vector3.up);
                s.Reload -= dt;
                if (s.Reload > 0f || s.Z > 118f + s.Length * 0.4f || s.Z < 14f) continue;
                s.Reload = Random.Range(0.5f, 1.5f);
                Fire(s);
            }
            foreach (Round r in rounds)
            {
                if (r.Left <= 0f) continue;
                r.Left -= dt;
                r.T.position += r.Way * dt;
                if (r.Left > 0f) continue;
                r.T.gameObject.SetActive(false);
                if (r.To != null) { Vfx.I.Fireball(r.T.position, Random.Range(1.4f, 2.6f), new Color(1f, 0.6f, 0.3f)); Boom(0.3f); }
            }
            hush -= dt;
            if (closing && !any) Remove();
        }

        void Fire(Ship s)
        {
            Round r = null;
            foreach (Round x in rounds) if (x.Left <= 0f && (x.T.GetSiblingIndex() + s.Side) % 2 == 0) { r = x; break; }
            if (r == null) return;
            Ship to = null;
            foreach (Ship x in ships) if (x.Side != s.Side && x.Z > 0f && x.Z < 150f && (to == null || Mathf.Abs(x.Z - s.Z) < Mathf.Abs(to.Z - s.Z))) to = x;
            Vector3 from = s.T.position + s.T.forward * s.Length * Random.Range(-0.1f, 0.35f);
            Vector3 aim = to != null ? to.T.position + to.T.forward * to.Length * Random.Range(-0.35f, 0.35f) : from + new Vector3(-Mathf.Sign(s.At.x) * 60f, Random.Range(6f, 30f), Random.Range(-10f, 40f));
            // Over or under the course, never through the lane you fly.
            Vector3 mid = (from + aim) * 0.5f;
            if (to != null && Mathf.Abs(mid.y) < 13f && Mathf.Abs(mid.x) < 14f) aim.y += mid.y < 0f ? -26f : 26f;
            r.Way = (aim - from).normalized * Shell;
            r.Left = (aim - from).magnitude / Shell;
            r.To = to != null && Mathf.Abs(aim.y - to.T.position.y) < 10f ? to : null;
            r.T.position = from;
            r.T.rotation = Quaternion.LookRotation(r.Way);
            r.T.gameObject.SetActive(true);
            Effects.I.Burst(from, s.Side == 0 ? new Color(1f, 0.5f, 0.25f) : new Color(0.45f, 0.75f, 1f), 2.4f, 6, false);
            Boom(0.18f);
        }

        void Boom(float loud) { if (hush > 0f) return; hush = 0.16f; AudioHub.I.Play(Sfx.Boom, loud, Random.Range(0.35f, 0.6f)); }
    }

    /// <summary>The two fronts' gun casemates, down both sides of the trench for as long as the stage lasts. Their ports are
    /// amber at rest, red while they load, and white while a truce holds. They only stand there: <see cref="Broadside"/> fires them.</summary>
    public sealed class Gunports : Bystander
    {
        const int PerSide = 8;
        const float Gap = 22f, Speed = 34f, Wall = 14.5f;
        sealed class Port { public Transform T; public float Kick; }
        sealed class Battery { public Transform T; public int Side; public float Z; public readonly List<Port> Ports = new List<Port>(); public MeshRenderer Lit, Alarm; }
        static Gunports now;
        readonly List<Battery> all = new List<Battery>();
        readonly float[] alarm = new float[2];      // left, right
        float white;
        public bool Truce;

        public static Gunports Of(Game g)
        {
            if (now != null && !now.Dead) return now;
            var go = new GameObject("Gunports");
            go.transform.SetParent(g.HazardRoot, false);
            now = go.AddComponent<Gunports>();
            for (int i = 0; i < PerSide * 2; i++) now.all.Add(now.Make(i % 2, 146f + (i / 2) * Gap + (i % 2) * Gap * 0.5f, i));
            g.AddHazard(now);
            return now;
        }

        Battery Make(int side, float z, int seed)
        {
            float s = side == 0 ? -1f : 1f;
            var b = new Battery { Side = side, Z = z, T = new GameObject("Battery").transform };
            b.T.SetParent(transform, false);
            // Set at a slant, so the ports look at you as you come. Built for the right wall; the left one is its mirror.
            Transform face = new GameObject("Face").transform;
            face.SetParent(b.T, false);
            face.localPosition = new Vector3(s * 3.4f, 0f, 3f);
            face.localRotation = Quaternion.Euler(0f, s * 32f, 0f);
            Color paint = side == 0 ? new Color(0.36f, 0.22f, 0.25f) : new Color(0.21f, 0.25f, 0.36f), slot = side == 0 ? new Color(1f, 0.42f, 0.2f) : new Color(0.4f, 0.7f, 1f);
            Material armour = Skins.Of(Surface.Plate, paint, 4.5f, 0.08f, slot * 0.8f), iron = Look.Lit(new Color(0.12f, 0.12f, 0.15f), 0.05f), block = Skins.Of(Surface.Plate, paint * 0.5f, 6f, 0.05f, new Color(1f, 0.6f, 0.3f) * 0.35f);
            int kind = seed / 2 % 3;
            Act01A.Weld(face, "casemate-" + kind, armour, c =>
            {
                // Tiers stepping back, with a rake to each; shoulders, buttresses, a roof slab hung out over the ports.
                for (int k = 0; k < 3; k++) c.Box(new Vector3(0f, 5f - 4.7f * k, 0.5f - 0.5f * k), new Vector3(8.4f + 0.7f * k, 4.5f, 9f), Quaternion.Euler(-9f, 0f, 0f));
                for (int e = -1; e <= 1; e += 2) c.Box(new Vector3(e * 4.7f, -0.6f, 0.2f), new Vector3(1.1f, 16f, 8f), Quaternion.Euler(-6f, 0f, e * 3f)).Box(new Vector3(e * 4.7f, -6.5f, -4.2f), new Vector3(1.6f, 4.5f, 2.2f), Quaternion.Euler(-18f, 0f, 0f));
                c.Box(new Vector3(0f, 8f, 0f), new Vector3(10.8f, 0.9f, 11.5f), Quaternion.Euler(6f, 0f, 0f)).Box(new Vector3(0f, 8.8f, 1.6f), new Vector3(7f, 1f, 7f));
                if (kind == 0) c.Tube(new[] { new Vector3(-1f, 9.2f, 1f), new Vector3(-1f, 11.4f, 1f) }, new[] { 2.6f, 2f }, 8);
                if (kind == 2) for (int k = 0; k < 4; k++) c.Box(new Vector3(-3f + 2f * k, 10.4f, 2f), new Vector3(0.9f, 3.2f + (k % 2) * 1.4f, 0.9f));
            });
            Act01A.Weld(face, "casemate-iron-" + kind, iron, c =>
            {
                for (int k = 0; k < 3; k++) c.Box(new Vector3(0f, 4.6f - 4.6f * k, -4.4f - 0.6f * k), new Vector3(6.6f, 3f, 0.8f));       // the dark behind the guns
                if (kind == 0) for (int e = -1; e <= 1; e += 2) c.Rod(new Vector3(-1f + e * 0.7f, 10.6f, 0f), new Vector3(-1f + e * 0.7f, 12f, -6f), 0.3f, 7);
                if (kind == 1) { c.Truss(new Vector2(1.5f, 9f), new Vector2(1.5f, 17f), 1.5f, 1.4f, 1.4f, 0.16f, 6); c.Box(new Vector3(1.5f, 16f, 1.2f), new Vector3(5f, 0.4f, 0.3f)).Box(new Vector3(1.5f, 14.4f, 1.2f), new Vector3(3.4f, 0.3f, 0.3f)); }
            });
            Act01A.Weld(face, "casemate-keep-" + kind, block, c =>
            {
                // The barracks behind it: low, stepped, and only here and there a light.
                c.Box(new Vector3(2.4f, 9f, 6f), new Vector3(6f, 7f + 2f * kind, 5f)).Box(new Vector3(-2.8f, 8f, 7f), new Vector3(4.6f, 6f, 5f)).Box(new Vector3(3f, 11.5f + kind, 7f), new Vector3(3f, 6f, 3.4f));
            });
            for (int k = 0; k < 6; k++)
            {
                Transform p = new GameObject("Port").transform;
                p.SetParent(face, false);
                p.localPosition = new Vector3(-1.7f + 3.4f * (k % 2), 4.6f - 4.6f * (k / 2), -4.6f - 0.6f * (k / 2));
                Act01A.Weld(p, "port-gun", Skins.Of(Surface.Plate, new Color(0.3f, 0.29f, 0.33f), 2f, 0.08f), c => { c.Rod(new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -1.7f), 0.66f, 8).Rod(new Vector3(0f, 0f, -1.6f), new Vector3(0f, 0f, -2.4f), 0.84f, 8); c.Box(new Vector3(0f, 0f, 0.2f), new Vector3(1.9f, 1.5f, 1f)); });
                b.Ports.Add(new Port { T = p });
            }
            b.Lit = Act01A.Weld(face, "port-mouths", Look.Glow(Color.white, 1f), c =>
            {
                for (int k = 0; k < 6; k++) c.Rod(new Vector3(-1.7f + 3.4f * (k % 2), 4.6f - 4.6f * (k / 2), -6.9f - 0.6f * (k / 2)), new Vector3(-1.7f + 3.4f * (k % 2), 4.6f - 4.6f * (k / 2), -7.05f - 0.6f * (k / 2)), 0.6f, 8);
            }).GetComponent<MeshRenderer>();
            b.Alarm = Act01A.Weld(face, "port-strips", Look.Glow(Color.white, 1f), c => { for (int k = 0; k < 3; k++) c.Box(new Vector3(0f, 6.7f - 4.7f * k, -4.7f - 0.55f * k), new Vector3(7.4f, 0.2f, 0.2f)); }).GetComponent<MeshRenderer>();
            return b;
        }

        /// <summary>This side is loading: its ports redden toward 1.</summary>
        public void Alarm(int side, float how) => alarm[side] = Mathf.Max(alarm[side], how);

        /// <summary>A port to fire from: k counts through the battery now nearest the firing distance on that side.</summary>
        public Vector3 PortAt(int side, int k, float depth)
        {
            Battery best = null;
            foreach (Battery b in all) if (b.Side == side && (best == null || Mathf.Abs(b.Z - depth) < Mathf.Abs(best.Z - depth))) best = b;
            Port p = best.Ports[k % best.Ports.Count];
            p.Kick = 1f;
            Vector3 at = p.T.position - p.T.forward * 2.6f;
            at.z = Mathf.Max(at.z, 34f);
            return at;
        }

        public override void Tick(float dt, Game game)
        {
            bool closing = game.Boss != null, any = false;
            white = Mathf.MoveTowards(white, Truce ? 1f : 0f, dt * 1.6f);
            foreach (Battery b in all)
            {
                b.Z -= Speed * dt;
                if (b.Z < -34f && !closing) b.Z += PerSide * Gap;
                if (b.Z > -34f) any = true;
                b.T.localPosition = new Vector3((b.Side == 0 ? -1f : 1f) * Wall, 0f, b.Z) + Bend(b.Z);
                float hot = alarm[b.Side], near = Mathf.Clamp01((130f - b.Z) / 30f), flash = 0.7f + 0.3f * Mathf.Sin(Time.time * 24f);
                Color c = Color.Lerp(new Color(0.13f, 0.05f, 0.015f), new Color(3f, 0.32f, 0.1f) * flash, hot);
                Look.Fade(b.Lit, Color.Lerp(c, new Color(0.9f, 1f, 1.05f), white) * near, Color.black, 0.999f);
                Look.Fade(b.Alarm, Color.Lerp(Color.Lerp(new Color(0.16f, 0.07f, 0.03f), new Color(2.4f, 0.2f, 0.08f) * flash, hot), new Color(0.7f, 0.95f, 0.85f), white) * near, Color.black, 0.999f);
                foreach (Port p in b.Ports)
                {
                    if (p.Kick <= 0f) continue;
                    p.Kick = Mathf.Max(0f, p.Kick - dt * 1.8f);
                    Vector3 at = p.T.localPosition;
                    int row = Mathf.RoundToInt((4.6f - at.y) / 4.6f);
                    at.z = -4.6f - 0.6f * row + 1.5f * p.Kick * p.Kick;
                    p.T.localPosition = at;
                }
            }
            alarm[0] = Mathf.Max(0f, alarm[0] - dt * 3f); alarm[1] = Mathf.Max(0f, alarm[1] - dt * 3f);
            if (closing && !any) Remove();
        }

        void OnDestroy() { if (now == this) now = null; }
    }

    /// <summary>
    /// The canyon's hazard: volley after volley from one wall or the other. The ports on that side redden, then nine heavy
    /// rounds come out of them and cross the ring together, filling its half and a little more; by then the other side is
    /// loading. H fires over the top half from both walls, O under the bottom half.
    /// </summary>
    public sealed class Broadside : Hazard
    {
        const float Fly = 1.05f, Load = 0.95f, Shot = 1.28f, Arc = 1.75f;
        const int Balls = 9;
        static readonly Color Hot = new Color(1f, 0.32f, 0.08f);
        sealed class Volley { public float Centre, At; public char Side; public bool Loading, Fired; public Transform[] Ball; public Vector3[] From, To; }
        readonly List<Volley> all = new List<Volley>();
        float age;

        public static Broadside Create(Game g, string volleys, float beat, float lead)
        {
            var go = new GameObject("Broadside");
            go.transform.SetParent(g.HazardRoot, false);
            var b = go.AddComponent<Broadside>();
            for (int i = 0; i < volleys.Length; i++)
            {
                char c = volleys[i];
                if (c == '-') continue;
                b.all.Add(new Volley { Side = c, At = lead + i * beat, Centre = c == 'L' ? Mathf.PI : c == 'R' ? 0f : c == 'H' ? Mathf.PI * 0.5f : -Mathf.PI * 0.5f });
            }
            return b;
        }

        public override void Tick(float dt, Game g)
        {
            age += dt;
            Gunports guns = Gunports.Of(g);
            bool any = false;
            foreach (Volley v in all)
            {
                float left = v.At - age;
                if (left < -0.45f) { if (v.Ball != null) { foreach (Transform t in v.Ball) Destroy(t.gameObject); v.Ball = null; } continue; }
                any = true;
                if (left < Fly + Load && left > Fly - 0.15f)
                {
                    float how = Mathf.Clamp01((Fly + Load - left) / 0.5f);
                    if (v.Side != 'R') guns.Alarm(0, how);
                    if (v.Side != 'L') guns.Alarm(1, how);
                    if (!v.Loading) { v.Loading = true; AudioHub.I.Play(Sfx.Warning, 0.4f, v.Side == 'L' ? 0.8f : v.Side == 'R' ? 1.05f : 1.3f); }
                }
                if (left < Fly && !v.Fired) { v.Fired = true; Fire(v, guns); }
                if (v.Ball == null) continue;
                for (int i = 0; i < Balls; i++)
                {
                    float k = 1f - left / Fly;
                    v.Ball[i].position = Vector3.LerpUnclamped(v.From[i], v.To[i], k);
                    v.Ball[i].localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(k * 1.6f));
                }
                if (left < 0.09f && left > -0.09f && g.Player.Alive)
                    foreach (Transform t in v.Ball)
                        if (Vector2.Distance(t.position, g.Player.Position) < Shot + HullHalf && Mathf.Abs(t.position.z - g.Player.Position.z) < Shot + 1.5f) { g.PlayerCrash(); break; }
            }
            if (!any) Remove();
        }

        void Fire(Volley v, Gunports guns)
        {
            v.Ball = new Transform[Balls]; v.From = new Vector3[Balls]; v.To = new Vector3[Balls];
            for (int i = 0; i < Balls; i++)
            {
                float a = v.Centre + Mathf.Lerp(-Arc, Arc, i / (Balls - 1f));
                v.To[i] = Tunnel.Ring(a);
                int side = v.Side == 'L' ? 0 : v.Side == 'R' ? 1 : v.To[i].x < 0f ? 0 : 1;
                v.From[i] = guns.PortAt(side, i, 58f);
                Transform t = new GameObject("Shot").transform;
                t.SetParent(transform, false);
                t.position = v.From[i];
                Blaze.Shot(t, "Shell", Hot, Shot * 0.62f, 5f, 2f);
                v.Ball[i] = t;
                if (i % 2 == 0) Vfx.I.Fireball(v.From[i], 1.1f, new Color(1f, 0.62f, 0.25f));
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, v.Side == 'L' ? 0.8f : 0.95f);
            Juice.I.Shake(0.22f);
        }

        public override bool Threatens(float angle, float within)
        {
            foreach (Volley v in all)
            {
                float left = v.At - age;
                if (left < within && left > -0.12f && Mathf.Abs(Tunnel.Delta(v.Centre, angle)) < Arc + 0.24f) return true;
            }
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game g)
        {
            // Heavy shell stops yours.
            foreach (Volley v in all)
            {
                if (v.Ball == null) continue;
                foreach (Transform t in v.Ball)
                    if (t.position.z > prevZ && t.position.z <= z && Vector3.Distance(Tunnel.Point(angle, t.position.z), t.position) < Shot) { Effects.I.Sparks(t.position, Hot, 2); return true; }
            }
            return false;
        }
    }

    /// <summary>
    /// The one ship neither side will fire on. She comes down the upper half of the trench at a walking pace, every deck lit,
    /// a green cross on her bow and keel, her floodlights on the walls. Her hull is as solid as any: stay low until she is by.
    /// </summary>
    public sealed class HospitalShip : Hazard
    {
        const float Length = 52f, High = 6.6f, Flat = 0.52f;
        // Half her beam from stern to bow, evenly spaced: what is drawn and what is hit are both made from this.
        static readonly float[] Beam = { 4.6f, 5.8f, 6.3f, 6.3f, 6.2f, 5.9f, 5.2f, 3.6f, 0.9f };
        Transform model;
        float z = 140f + Length * 0.5f, speed;

        public static HospitalShip Create(Transform parent, float speed)
        {
            var go = new GameObject("Hospital Ship");
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<HospitalShip>();
            h.speed = speed;
            h.model = go.transform;
            h.Build();
            h.Place();
            return h;
        }

        // The model points down the tunnel at you: its bow is at -z.
        static float ZOf(int i) => Length * (0.5f - i / (Beam.Length - 1f));

        static float BeamAt(float z)
        {
            float u = (0.5f - z / Length) * (Beam.Length - 1f);
            if (u < 0f || u > Beam.Length - 1f) return -99f;
            int i = Mathf.Min((int)u, Beam.Length - 2);
            return Mathf.Lerp(Beam[i], Beam[i + 1], u - i);
        }

        void Build()
        {
            Color white = new Color(0.5f, 0.53f, 0.56f), green = new Color(0.12f, 1f, 0.42f);
            Material hull = Skins.Of(Surface.Plate, white, 5f, 0.12f, new Color(0.5f, 0.8f, 0.7f)), decks = Skins.Of(Surface.Windows, white * 0.72f, 4.2f, 0.08f, new Color(1f, 0.86f, 0.62f) * 1.5f);
            Act01A.Weld(model, "hospital-hull", hull, s =>
            {
                var p = new Vector3[Beam.Length]; var r = new float[Beam.Length];
                for (int i = 0; i < p.Length; i++) { p[i] = new Vector3(0f, 0f, ZOf(i)); r[i] = Beam[i]; }
                s.Tube(p, r, 10, Flat);
                // Upperworks: bridge, funnels for the drives, landing decks, masts.
                s.Box(new Vector3(0f, 6.6f, -9f), new Vector3(4.4f, 1.4f, 4f)).Box(new Vector3(0f, 7.6f, -8f), new Vector3(7.4f, 0.7f, 2.4f));
                for (int e = -1; e <= 1; e += 2) { s.Rod(new Vector3(e * 5.6f, 0.6f, 24f), new Vector3(e * 5.4f, 0.6f, 6f), 1.5f, 8, 1.1f); s.Box(new Vector3(e * 3.6f, 3.4f, -14.5f), new Vector3(2.4f, 0.8f, 5f)); s.Rod(new Vector3(e * 1.4f, 7.8f, -7f), new Vector3(e * 1.9f, 11.4f, -6f), 0.12f, 5, 0f); }
            });
            Act01A.Weld(model, "hospital-decks", decks, s =>
            {
                s.Box(new Vector3(0f, 3.6f, 4f), new Vector3(8f, 2.6f, 32f)).Box(new Vector3(0f, 5.2f, 2f), new Vector3(5.4f, 1.8f, 24f));
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 5.7f, 0f, -1f), new Vector3(0.9f, 1.5f, 26f), Quaternion.identity);
            });
            Act01A.Weld(model, "hospital-cross", Look.Glow(green, 1.7f), s =>
            {
                // On her bow, where you see it first, and along her keel, which you fly under.
                Vector3 bow = new Vector3(0f, -1.6f, -22.4f);
                Quaternion q = Quaternion.Euler(-38f, 0f, 0f);
                s.Box(bow, new Vector3(3.2f, 0.95f, 0.3f), q).Box(bow, new Vector3(0.95f, 3.2f, 0.3f), q);
                for (int k = 0; k < 2; k++) s.Box(new Vector3(0f, -3.32f, -9f + 15f * k), new Vector3(4.6f, 0.2f, 1.5f)).Box(new Vector3(0f, -3.32f, -9f + 15f * k), new Vector3(1.5f, 0.2f, 4.6f));
            });
            Act01A.Weld(model, "hospital-lamps", Look.Glow(new Color(0.85f, 0.95f, 1f), 1.9f), s =>
            {
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 6; k++) s.Box(new Vector3(e * 4.6f, -2.35f, 18f - k * 6.4f), new Vector3(0.5f, 0.3f, 0.9f), Quaternion.Euler(0f, 0f, e * 35f));
                s.Box(new Vector3(0f, 7.6f, -9.25f), new Vector3(6.4f, 0.28f, 0.1f));
            });
            for (int e = -1; e <= 1; e += 2) MeshKit.Child(model, "Beacon", Look.HaloCard, Look.Halo(green, 0.9f), new Vector3(e * 3.4f, 3.4f, -17.5f), Vector3.zero, 3.4f);
            AudioHub.I.Play(Sfx.PowerUp, 0.4f, 0.45f);
        }

        void Place()
        {
            // True to the lane by the time she is on you, so the way past stays where you see it.
            float sway = Mathf.Clamp01((z - Length * 0.5f - 6f) / 60f);
            Vector3 b = Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, z)) * sway : Vector3.zero;
            model.localPosition = new Vector3(b.x, High + b.y + 0.18f * Mathf.Sin(z * 0.09f), z);
            model.localRotation = Quaternion.Euler(0f, 0f, 1.5f * Mathf.Sin(z * 0.05f));
        }

        /// <summary>Is a hull this wide, here, inside hers?</summary>
        bool Hits(Vector3 at, float hull)
        {
            Vector3 p = model.InverseTransformPoint(at);
            float w = BeamAt(p.z);
            if (w < 0f) return false;
            float x = p.x / (w + hull), y = p.y / (w * Flat + hull);
            return x * x + y * y < 1f || (p.y > 0f && Mathf.Abs(p.x) < 4f + hull && p.y < 6f && w > 4f);
        }

        public override void Tick(float dt, Game game)
        {
            z -= speed * dt;
            Place();
            if (game.Player.Alive && Hits(game.Player.Position, HullHalf)) game.PlayerCrash();
            if (z < -Length * 0.5f - 18f) Remove();
        }

        public override bool Threatens(float angle, float within)
        {
            float bow = z - Length * 0.5f;
            if (bow > speed * within + 1f || z + Length * 0.5f < -1f) return false;
            Vector3 p = Tunnel.Ring(angle);
            float x = p.x / (6.3f + HullHalf + 0.3f), y = (p.y - High) / (6.3f * Flat + HullHalf + 0.4f);
            return x * x + y * y < 1f || (p.y > High && Mathf.Abs(p.x) < 5f);
        }

        public override bool ShotHits(float angle, float prevZ, float to, Vector3 a, Vector3 b, int damage, Game game)
        {
            Vector3 at = Tunnel.Point(angle, to);
            if (!Hits(at, 0.1f)) return false;
            Effects.I.Sparks(at, Color.white, 2);
            return true;
        }
    }
    /// <summary>
    /// Mooring chains from one dead ship to the next, meeting at a collar in the middle of the tunnel. One hangs slack; the
    /// others are tight, shaking and red. A tight one parts and its two ends whip round the ring both ways, as far as the slack
    /// one and no farther. With a drift the slack chain then swings, and you with it.
    /// </summary>
    public sealed class Mooring : Standing
    {
        const float Arrive = 124f, Snap = 0.5f, Whip = 0.5f, Safe = 0.66f, Half = 0.045f, Reach = 1.38f;
        const int Links = 11;
        static readonly Color Taut = new Color(1f, 0.2f, 0.1f), Calm = new Color(0.55f, 1f, 0.4f), Iron = new Color(0.62f, 0.68f, 0.76f);
        sealed class Chain { public Transform T; public Transform[] Link; public MeshRenderer[] Hot; public float From, Way, Span; public bool Slack; }
        readonly List<Chain> all = new List<Chain>();
        Transform model;
        float slack, drift;
        bool parted;

        public static Mooring Create(Transform parent, float slack, int tight, float drift, float quick)
        {
            Mooring m = New<Mooring>(parent, "Mooring", 3.1f * quick, Snap + Whip + (drift != 0f ? 1.5f : 0.45f), true);
            m.slack = Tunnel.Wrap(slack); m.drift = drift;
            m.model = new GameObject("Model").transform;
            m.model.SetParent(m.transform, false);
            m.all.Add(m.Make(m.slack, 0f, 0f, true));
            for (int i = 1; i <= tight; i++)
            {
                float off = i * Tunnel.TwoPi / (tight + 1);
                // Two ends to each: they lie together until it parts.
                m.all.Add(m.Make(m.slack + off, 1f, Tunnel.TwoPi - off - Safe, false));
                m.all.Add(m.Make(m.slack + off, -1f, off - Safe, false));
            }
            Act01A.Weld(m.model, "mooring-collar", Skins.Grown(Surface.Plate, new Color(0.2f, 0.22f, 0.25f), 0.3f, 0.08f), s =>
            {
                for (int i = 0; i < 8; i++) { float a = i * Tunnel.TwoPi / 8f; s.Box(new Vector3(Mathf.Cos(a) * 0.1f, Mathf.Sin(a) * 0.1f, 0f), new Vector3(0.07f, 0.09f, 0.2f), Forge.Turn(a * Mathf.Rad2Deg)); }
                s.Rod(new Vector3(0f, 0f, -0.06f), new Vector3(0f, 0f, 0.1f), 0.08f, 8);
            });
            MeshKit.Child(m.model, "Collar Lamp", MeshKit.Octa(0.035f, 0.035f, 0.05f), Look.Glow(Calm, 1.8f), new Vector3(0f, 0f, -0.11f), Vector3.zero);
            m.Draw(0f);
            return m;
        }

        Mesh link;      // each pair its own: it is destroyed with them
        Chain Make(float from, float way, float span, bool slackOne)
        {
            var c = new Chain { From = from, Way = way, Span = span, Slack = slackOne, T = new GameObject(slackOne ? "Slack" : "Tight").transform, Link = new Transform[Links], Hot = new MeshRenderer[Links] };
            c.T.SetParent(model, false);
            if (link == null) link = MeshKit.Arc(0.04f, 0.074f, 0f, Tunnel.TwoPi, 10, 0.045f);
            for (int i = 0; i < Links; i++)
            {
                c.Link[i] = new GameObject("Link").transform;
                c.Link[i].SetParent(c.T, false);
                Transform l = MeshKit.Child(c.Link[i], "Iron", link, Look.Lit(slackOne ? Iron : Color.Lerp(Iron, Taut, 0.35f), slackOne ? 0.12f : 0.3f), Vector3.zero, new Vector3(i % 2 == 0 ? 0f : 62f, 0f, 0f)).transform;
                l.localScale = new Vector3(1.2f, 0.85f, 1f);
                c.Hot[i] = MeshKit.Child(c.Link[i], "Heart", MeshKit.Octa(0.075f, 0.02f, 0.03f), Look.Glow(slackOne ? Calm : Taut, slackOne ? 1f : 2.4f), new Vector3(0f, 0f, -0.05f), Vector3.zero).GetComponent<MeshRenderer>();
            }
            // Made fast to a dead ship's bow: raked plate, a stem, and the bitts the chain is turned round.
            if (way < 0f) return c;     // one bow to a chain
            Transform bow = new GameObject("Bow").transform;
            bow.SetParent(c.T, false);
            bow.localPosition = new Vector3(Reach + 0.2f, 0f, 0f);
            Act01A.Weld(bow, "mooring-bow", Skins.Grown(Surface.Plate, new Color(0.26f, 0.29f, 0.34f), 0.5f, 0.1f, new Color(0.5f, 0.6f, 0.4f)), s =>
            {
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(0.34f, e * 0.16f, 0.16f), new Vector3(0.66f, 0.05f, 0.7f), Quaternion.Euler(0f, e * 8f, e * 24f)).Box(new Vector3(0.5f, e * 0.3f, 0.3f), new Vector3(0.6f, 0.05f, 0.6f), Quaternion.Euler(0f, 0f, e * 14f));
                s.Tube(new[] { new Vector3(-0.02f, 0f, -0.12f), new Vector3(0.24f, 0f, -0.02f), new Vector3(0.7f, 0f, 0.1f) }, new[] { 0f, 0.13f, 0.2f }, 6);
            });
            Act01A.Weld(bow, "mooring-bitts", Look.Lit(Iron * 0.8f, 0.12f), s => { for (int e = -1; e <= 1; e += 2) s.Rod(new Vector3(-0.08f, e * 0.05f, -0.2f), new Vector3(-0.08f, e * 0.05f, 0.12f), 0.045f, 7); s.Rod(new Vector3(-0.08f, -0.12f, -0.12f), new Vector3(-0.08f, 0.12f, -0.12f), 0.025f, 5); });
            return c;
        }

        float SweptAt(float at) => Tunnel.EaseInOut((at - WarnTime - Snap) / Whip);
        float SlackAt(float at) => slack + drift * Mathf.Max(0f, at - WarnTime - Snap - Whip - 0.15f);
        float AngleOf(Chain c, float at) => c.Slack ? SlackAt(at) : c.From + c.Way * c.Span * SweptAt(at) + SlackAt(at) - slack;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x);
            if (r > Reach + hull) return false;
            if (r < 0.13f + hull) return true;
            float wide = Half + Mathf.Atan(hull / r);
            foreach (Chain c in all) if (Mathf.Abs(Tunnel.Delta(AngleOf(c, at), a)) < wide) return true;
            return false;
        }

        public override bool Threatens(float angle, float within)
        {
            if (base.Threatens(angle, within)) return true;
            // The whip is quicker than the steps the question is asked in: all it will sweep counts.
            float from = WarnTime + Snap;
            return Age + within > from && Age < from + Whip + 0.05f && Mathf.Abs(Tunnel.Delta(slack, angle)) > Safe - 0.12f;
        }

        protected override void OnDestroy() { Borrowed.Return(gameObject); base.OnDestroy(); }

        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - 0.9f || Age >= LiveTo) return float.NaN;
            float s = SlackAt(Age + 0.1f);
            return s + (Tunnel.Delta(s, angle) < 0f ? -0.36f : 0.36f);
        }

        protected override void Draw(float dt)
        {
            float k = Mathf.Clamp01(1f - Age / WarnTime), z = Left01 > 0f ? -16f * Left01 * Left01 : Arrive * Mathf.Pow(k, 1.5f);
            model.localPosition = new Vector3(0f, 0f, z);
            model.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(z));
            float swept = SweptAt(Age), near = Mathf.Clamp01((Age - WarnTime + 1.4f) / 1.4f + 0.35f);
            bool moving = swept > 0.01f && swept < 0.99f;
            foreach (Chain c in all)
            {
                c.T.localRotation = Quaternion.Euler(0f, 0f, AngleOf(c, Age) * Mathf.Rad2Deg);
                bool twin = !c.Slack && c.Way < 0f && Age < WarnTime + Snap;
                for (int i = 0; i < Links; i++)
                {
                    float u = (i + 0.7f) / Links, y;
                    if (c.Slack) y = 0.075f * Mathf.Sin(u * Mathf.PI * 2f + Age * 1.6f) * Mathf.Sin(u * Mathf.PI);
                    else y = moving ? -c.Way * 0.16f * u * u : swept <= 0.01f ? 0.012f * Mathf.Sin(Age * 95f + u * 9f) * near : -c.Way * 0.05f * Mathf.Sin(u * 5f + Age * 9f);
                    c.Link[i].localPosition = new Vector3(u * Reach, y, twin ? 0.03f : 0f);
                    float pulse = c.Slack ? 1f : (0.55f + 0.45f * Mathf.Sin(Age * 26f)) * (0.5f + 0.9f * near);
                    Look.Fade(c.Hot[i], (c.Slack ? Calm : Taut) * (c.Slack ? 0.9f : 2.6f) * pulse * PassDim(z), Color.black, 0.999f);
                }
            }
            if (parted || Age < WarnTime + Snap) return;
            parted = true;
            AudioHub.I.Play(Sfx.Hit, 1f, 0.5f);
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 1.1f);
            Juice.I.Shake(0.45f);
            foreach (Chain c in all)
                if (!c.Slack && c.Way > 0f)
                    for (int i = 0; i < 3; i++) Effects.I.Sparks(Tunnel.Ring(c.From) * (0.5f + 0.3f * i), new Color(1f, 0.75f, 0.4f), 7);
        }
    }

    /// <summary>
    /// The prison line itself: dead warships moored end to end down both sides, masts cut to stumps, cell blocks built over
    /// their decks, a lit port here and there. The chains between them hang across the dark for as long as the stage lasts.
    /// </summary>
    public sealed class HulkLine : Bystander
    {
        const int Count = 10;
        const float Speed = 17f, Gap = 27f;
        sealed class Hulk { public Transform T; public MeshRenderer Lamps; public float Z, Phase; public Vector2 At; }
        static HulkLine now;
        readonly List<Hulk> all = new List<Hulk>();

        public static HulkLine Of(Game g)
        {
            if (now != null && !now.Dead) return now;
            var go = new GameObject("Hulk Line");
            go.transform.SetParent(g.HazardRoot, false);
            now = go.AddComponent<HulkLine>();
            for (int i = 0; i < Count; i++) now.all.Add(now.Make(i));
            g.AddHazard(now);
            return now;
        }

        Hulk Make(int i)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            var h = new Hulk { Z = 198f + i * Gap, Phase = i * 1.3f, At = new Vector2(side * (29f + 4f * (i * 3 % 4)), -9f + 7f * (i * 5 % 4)), T = new GameObject("Hulk").transform };
            h.T.SetParent(transform, false);
            h.T.localRotation = Quaternion.Euler(0f, side * 5f, side * (6f + 5f * (i % 3)));
            int kind = i % 3;
            Color steel = new Color(0.3f, 0.35f, 0.42f), rust = new Color(0.36f, 0.26f, 0.22f);
            Act01A.Weld(h.T, "hulk-hull-" + kind, Skins.Of(Surface.Plate, kind == 1 ? Color.Lerp(steel, rust, 0.6f) : steel, 7f, 0.12f), s =>
            {
                s.Tube(new[] { new Vector3(0f, 0f, -24f), new Vector3(0f, -0.6f, -15f), new Vector3(0f, -1f, 8f), new Vector3(0f, -0.4f, 20f), new Vector3(0f, 0.4f, 23f) }, new[] { 0.6f, 5f, 6.4f, 5.4f, 3.4f }, 9, 0.85f);
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 5.4f, 1.6f, 0f), new Vector3(1.4f, 3.6f, 32f), Forge.Turn(e * -16f)).Box(new Vector3(e * 4.6f, -4f, 2f), new Vector3(1.2f, 3f, 26f), Forge.Turn(e * 30f));
                for (int k = 0; k < 3; k++) s.Tube(new[] { new Vector3(0f, 6f, -10f + 11f * k), new Vector3(0.2f * k, 11f + 2f * (k % 2), -10.4f + 11f * k) }, new[] { 0.7f, 0.5f }, 7);      // masts, cut short
                s.Box(new Vector3(0f, -6.6f, 4f), new Vector3(1.2f, 3f, 20f)).Rod(new Vector3(-2.4f, 0.4f, 22f), new Vector3(-2.4f, 0.4f, 25.5f), 1.6f, 9).Rod(new Vector3(2.4f, 0.4f, 22f), new Vector3(2.4f, 0.4f, 25.5f), 1.6f, 9);
            });
            Act01A.Weld(h.T, "hulk-cells-" + kind, Skins.Of(Surface.Windows, steel * 0.7f, 8f, 0.07f, new Color(1f, 0.62f, 0.28f) * 0.9f), s =>
            {
                for (int k = 0; k < 4; k++) s.Box(new Vector3(0f, 6.2f + 0.7f * ((k + kind) % 3), -11f + 8f * k), new Vector3(7.6f - 0.8f * (k % 2), 5f + 1.6f * ((k + kind) % 3), 6.6f));
            });
            // The chain that makes it fast to the next one down the line.
            Act01A.Weld(h.T, "hulk-chain", Look.Lit(new Color(0.3f, 0.33f, 0.38f), 0.12f), s =>
            {
                for (int k = 0; k < 16; k++)
                {
                    float u = (k + 0.5f) / 16f, dip = -7f * Mathf.Sin(u * Mathf.PI);
                    s.Box(new Vector3(0f, -1f + dip, -24f - u * 30f), k % 2 == 0 ? new Vector3(1.1f, 0.35f, 2.2f) : new Vector3(0.35f, 1.1f, 2.2f), Quaternion.Euler(-40f * Mathf.Cos(u * Mathf.PI) * 0.8f, 0f, 0f));
                }
            });
            h.Lamps = Act01A.Weld(h.T, "hulk-lamps", Look.Glow(Color.white, 1f), s => { for (int k = 0; k < 3; k++) s.Lump(new Vector3(0.2f * k, 11.6f + 2f * (k % 2), -10.4f + 11f * k), Vector3.one * 0.5f, Quaternion.identity, 0f, 6, 4); s.Lump(new Vector3(0f, 0.4f, -24f), Vector3.one * 0.6f, Quaternion.identity, 0f, 6, 4); }).GetComponent<MeshRenderer>();
            return h;
        }

        public override void Tick(float dt, Game game)
        {
            bool closing = game.Boss != null, any = false;
            foreach (Hulk h in all)
            {
                h.Z -= Speed * dt;
                if (h.Z < -46f && !closing) h.Z += Count * Gap;
                if (h.Z > -46f) any = true;
                h.T.localPosition = new Vector3(h.At.x, h.At.y + 0.6f * Mathf.Sin(Time.time * 0.4f + h.Phase), h.Z) + Bend(h.Z);
                float on = Mathf.Repeat(Time.time * 0.6f + h.Phase, 1f) < 0.5f ? 1f : 0.25f;
                Look.Fade(h.Lamps, new Color(1.6f, 0.3f, 0.15f) * on * Mathf.Clamp01((130f - h.Z) / 30f), Color.black, 0.999f);
            }
            if (closing && !any) Remove();
        }

        void OnDestroy() { if (now == this) now = null; }
    }

    /// <summary>
    /// Two prison hulks lying alongside, one down each side of you, dead and dark. As you draw level the ports light one after
    /// another, all the way down, and behind the bars of each there is somebody standing, looking out at the ship going by.
    /// </summary>
    public sealed class CellDecks : Bystander
    {
        const int PerSide = 26;
        const float Step = 6.4f, Speed = 21f, Wall = 13.2f;
        static readonly Color Warm = new Color(1f, 0.64f, 0.26f), Cold = new Color(0.72f, 0.9f, 1f);
        sealed class Plate { public Transform T, Who; public MeshRenderer Glass, Glow; public float Z, Side, On, Phase; public bool Lit; }
        readonly List<Plate> all = new List<Plate>();
        float age;
        int woken;

        public static CellDecks Create(Transform parent)
        {
            var go = new GameObject("Cell Decks");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<CellDecks>();
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < PerSide; i++) r.all.Add(r.Make(s == 0 ? -1f : 1f, 144f + i * Step + s * (24f + Step * 0.5f), i));
            return r;
        }

        Plate Make(float side, float z, int i)
        {
            var p = new Plate { Side = side, Z = z, Phase = i * 1.7f + side, T = new GameObject("Plate").transform };
            p.T.SetParent(transform, false);
            Color steel = new Color(0.24f, 0.28f, 0.33f), rust = new Color(0.33f, 0.24f, 0.2f);
            int kind = i % 4;
            // One length of hull: slab side, a bilge that turns under, a deck edge that leans out, frames, and what is left on it.
            Transform hull = new GameObject("Hull").transform;
            hull.SetParent(p.T, false);
            hull.localScale = new Vector3(side, 1f, 1f);
            Act01A.Weld(hull, "cell-hull-" + kind, Skins.Of(Surface.Plate, kind == 1 ? Color.Lerp(steel, rust, 0.6f) : steel, 5f, 0.09f), s =>
            {
                float w = Step + 0.2f;
                s.Box(new Vector3(4.4f, 0.6f, 0f), new Vector3(5f, 12f, w)).Box(new Vector3(5.6f, -7.6f, 0f), new Vector3(5f, 6f, w), Forge.Turn(38f)).Box(new Vector3(3.9f, 7.6f, 0f), new Vector3(5.4f, 1.1f, w));
                s.Box(new Vector3(1.8f, -3.6f, 0f), new Vector3(0.7f, 0.6f, w)).Box(new Vector3(1.75f, 5.2f, 0f), new Vector3(0.5f, 0.4f, w));
                s.Box(new Vector3(1.75f, 0.8f, -Step * 0.5f), new Vector3(0.6f, 11f, 0.5f));
                if (kind == 1) s.Box(new Vector3(1.75f, -1.6f, 1.2f), new Vector3(0.4f, 2.6f, 2.8f), Quaternion.Euler(9f, 0f, 0f));        // a patch welded over a hole
                if (kind == 2) s.Tube(new[] { new Vector3(5f, 8f, 0f), new Vector3(5.2f, 13f, 0.6f) }, new[] { 1.8f, 1.5f }, 9);
                if (kind == 3) s.Box(new Vector3(4.6f, 10f, 0f), new Vector3(3f, 4f, 4f)).Rod(new Vector3(4.6f, 11f, -1f), new Vector3(2.4f, 12f, -6f), 0.3f, 7);
            });
            Act01A.Weld(hull, "cell-iron-" + kind, Look.Lit(new Color(0.12f, 0.14f, 0.17f), 0.06f), s =>
            {
                for (int k = 0; k < 3; k++) s.Rod(new Vector3(2.4f, 8.2f, (k - 1) * 2.4f), new Vector3(2.2f, 9.6f, (k - 1) * 2.4f), 0.09f, 5);
                s.Rod(new Vector3(2.2f, 9.6f, -Step * 0.52f), new Vector3(2.2f, 9.6f, Step * 0.52f), 0.07f, 5).Rod(new Vector3(2.3f, 8.9f, -Step * 0.52f), new Vector3(2.3f, 8.9f, Step * 0.52f), 0.06f, 5);
                for (int k = 0; k < 5; k++) s.Box(new Vector3(1.85f, -2.8f + k * 1.7f, 2.7f - 0.2f * (k % 2)), new Vector3(0.14f, 0.7f + 0.3f * (k % 3), 0.2f));      // runs of rust and pipe
            });
            // The port: a heavy frame set at a slant, so you see in as you come up on it, with bars across it.
            Transform hood = new GameObject("Hood").transform;
            hood.SetParent(p.T, false);
            hood.localPosition = new Vector3(side * 1.3f, i % 2 == 0 ? 2.6f : -0.9f, 0f);
            hood.localRotation = Quaternion.Euler(0f, side * 38f, 0f);
            Act01A.Weld(hood, "cell-frame", Skins.Of(Surface.Plate, steel * 1.25f, 2f, 0.12f), s =>
            {
                s.Rod(new Vector3(0f, 0f, 0.1f), new Vector3(0f, 0f, 1.4f), 2.05f, 12);
                for (int k = 0; k < 12; k++) { float a = k * Tunnel.TwoPi / 12f; s.Box(Forge.Polar(a, 1.86f, -0.02f), new Vector3(0.5f, 1.02f, 0.4f), Forge.Turn(a * Mathf.Rad2Deg)); }
            });
            p.Glass = MeshKit.Child(hood, "Glass", MeshKit.Prism(12, 1.65f, 0.1f), Look.Glow(Color.white, 1f), new Vector3(0f, 0f, 0.02f), Vector3.zero).GetComponent<MeshRenderer>();
            p.Glow = MeshKit.Child(hood, "Glow", Look.HaloCard, Look.Halo(Warm, 0.6f), new Vector3(0f, 0f, -0.6f), Vector3.zero, 6f).GetComponent<MeshRenderer>();
            // Whoever is in there: head and shoulders against the light, a hand up on the bars.
            p.Who = Act01A.Weld(hood, "cell-figure-" + (i % 3), Look.Lit(new Color(0.035f, 0.03f, 0.035f)), s =>
            {
                float lean = 0.12f * (i % 3 - 1);
                s.Lump(new Vector3(lean, 0.22f, 0f), new Vector3(0.3f, 0.38f, 0.1f), Quaternion.identity, 0.02f, 9, 6);
                s.Tube(new[] { new Vector3(lean, -0.05f, 0f), new Vector3(lean * 0.5f, -0.45f, 0f), new Vector3(0f, -1.3f, 0f) }, new[] { 0.14f, 0.5f, 0.62f }, 9, 0.22f);
                if (i % 3 != 1) s.Tube(new[] { new Vector3(0.46f, -0.55f, 0f), new Vector3(0.8f, -0.75f, -0.05f), new Vector3(0.62f, -0.1f, -0.1f) }, new[] { 0.14f, 0.11f, 0.09f }, 6);
            }).transform;
            p.Who.localPosition = new Vector3(0f, -0.1f, -0.12f);
            Act01A.Weld(hood, "cell-bars", Look.Lit(new Color(0.1f, 0.11f, 0.13f), 0.05f), s => { for (int k = -1; k <= 1; k++) s.Rod(new Vector3(k * 0.72f, -1.6f, -0.3f), new Vector3(k * 0.72f, 1.6f, -0.3f), 0.075f, 6); s.Rod(new Vector3(-1.6f, 0.75f, -0.28f), new Vector3(1.6f, 0.75f, -0.28f), 0.06f, 6); });
            return p;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            bool any = false;
            foreach (Plate p in all)
            {
                p.Z -= Speed * dt;
                bool here = p.Z > -36f;
                if (p.T.gameObject.activeSelf != here) p.T.gameObject.SetActive(here);
                if (!here) continue;
                any = true;
                p.T.localPosition = new Vector3(p.Side * Wall, 0f, p.Z) + Bend(p.Z);
                if (!p.Lit && p.Z < 54f)
                {
                    p.Lit = true;
                    if (woken++ % 2 == 0) AudioHub.I.Play(Sfx.Flick, 0.5f, 0.5f + 0.004f * woken);
                }
                p.On = Mathf.MoveTowards(p.On, p.Lit ? 1f : 0f, dt * 3.5f);
                // The tubes catch, fail, and catch.
                float flick = p.On <= 0f ? 0f : p.On < 1f ? (Mathf.PerlinNoise(age * 16f, p.Phase) > 0.45f ? p.On : p.On * 0.2f) : 0.93f + 0.07f * Mathf.Sin(age * 3f + p.Phase);
                Color c = Mathf.Repeat(p.Phase * 0.37f, 1f) < 0.25f ? Cold * 0.8f : Warm;
                Look.Fade(p.Glass, Color.Lerp(new Color(0.02f, 0.028f, 0.038f), c * 1.5f, flick), Color.black, 0.999f);
                Look.Fade(p.Glow, c * 0.42f * flick * Mathf.Clamp01(p.Z / 14f), Color.black, 0.999f);
                bool seen = p.On > 0.5f;
                if (p.Who.gameObject.activeSelf != seen) p.Who.gameObject.SetActive(seen);
            }
            if (!any) Remove();
        }
    }

    /// <summary>
    /// Flak. A shell comes up the tunnel whole; a second and a half before it reaches you it bursts, and its casing opens into a
    /// widening ring of splinters that would close every way between them. You reach it while there is still room.
    /// </summary>
    public static class Flak
    {
        static readonly Color Steel = new Color(0.4f, 0.36f, 0.42f), Heat = new Color(1f, 0.4f, 0.1f), Rose = new Color(1f, 0.36f, 0.6f);
        const float Opens = 1.5f;       // seconds before it arrives

        /// <summary>0 whole, about three quarters open as it reaches the ring, 1 full a moment after.</summary>
        static float Open(float t) => Mathf.Clamp01((Opens - t) / (Opens * 1.35f));

        static ObstacleLook Casing()
        {
            ObstacleLook k = ObstacleLook.Of(14, Skin.Slab);
            k.Body = Steel; k.Trim = Rose; k.Edge = new Color(1f, 0.2f, 0.12f);
            return k;
        }

        /// <summary>One shell over the whole tunnel, a fragment on this angle.</summary>
        public static Obstacle Burst(Transform parent, int count, float on, float speed, float spin)
        {
            Obstacle o = Obstacle.Create(parent, "Flak Burst", Casing(), speed, 0.14f, 300);
            float pitch = Tunnel.TwoPi / count, lane = 0.25f, there = pitch * 0.5f - lane, half = there * 0.52f, apart = there * 0.48f / Open(0f);
            for (int i = 0; i < count; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float side = s;
                    o.Slice(on + i * pitch, half, t => new Obstacle.Pose { Turn = side * apart * Open(t) - spin * t, Grow = Mathf.Lerp(-0.88f, 0f, Tunnel.EaseOut(Open(t) * 1.7f)), Warn = Open(t) }, 0.17f, 1.2f);
                }
            o.Ball(Vector2.zero, 0.15f, t => new Obstacle.Pose { Warn = 1f });
            Cue.In(o.gameObject, Hazard.FlightOf(speed) - Opens, () => Pop(o.transform, 2.2f));
            string key = Mathf.RoundToInt(half * 100f).ToString();
            Material plate = Skins.Grown(Surface.Plate, Steel, 0.5f, 0.16f, Heat), dark = Skins.Grown(Surface.Plate, Steel * 0.5f, 0.5f, 0.12f, Heat);
            return o.Dress((at, i) =>
            {
                if (i == count * 2) { Core(at, 0.15f); return; }
                // The hot edge belongs on the outer side of each half, where the way through is.
                foreach (Transform c in at) if (c.name == "End") c.localScale = Vector3.zero;
                Act01A.Weld(at, "flak-splinters-" + key + "-" + i % 2, i % 2 == 0 ? plate : dark, s => Splinters(s, half));
                Act01A.Weld(at, "flak-seams-" + key, Look.Glow(Heat, 1.7f), s => { int n = Count(half); for (int k = 1; k < n; k++) { float a = Mathf.Lerp(-half, half, k / (float)n); s.Tube(new[] { Forge.Polar(a, 0.24f, -0.05f), Forge.Polar(a, 0.6f, -0.1f), Forge.Polar(a, 1f, -0.09f) }, new[] { 0.028f, 0.018f, 0f }, 4); } });
            }, true);
        }

        static int Count(float half) => Mathf.Clamp(Mathf.RoundToInt(half * 2f / 0.15f), 2, 6);

        /// <summary>Long torn splinters of casing side by side across a slice, each to its own length and with its own twist.</summary>
        static void Splinters(Sculpt s, float half)
        {
            int n = Count(half);
            for (int k = 0; k < n; k++)
            {
                float a = Mathf.Lerp(-half, half, (k + 0.5f) / n), wide = half / n, reach = 1.12f + 0.14f * ((k * 2 + 1) % 3) * 0.5f, z = -0.05f - 0.05f * (k % 2);
                Vector3 P(float r, float off, float dz) { float b = a + off; return new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, z + dz); }
                Vector3 root = P(0.15f, 0f, 0.02f), tip = P(reach, 0.3f * wide * (k % 2 == 0 ? 1f : -1f), -0.12f), ridge = P(0.72f, 0.1f * wide, -0.13f);
                Vector3 l0 = P(0.5f, wide * 1.1f, 0.03f), l1 = P(0.98f, wide * 0.98f, 0f), r0 = P(0.46f, -wide * 1.1f, 0.03f), r1 = P(1.02f, -wide * 0.98f, 0f);
                foreach ((Vector3 x, Vector3 y) in new[] { (root, l0), (l0, l1), (l1, tip), (tip, r1), (r1, r0), (r0, root) }) s.Face(x, y, ridge, ridge, Vector3.back);
            }
        }

        static void Core(Transform on, float r)
        {
            MeshKit.Child(on, "Heart", MeshKit.Ico(r * 0.75f, 1), Look.Glow(new Color(1f, 0.42f, 0.1f), 1.8f), Vector3.zero, Vector3.zero);
            Act01A.Weld(on, "flak-base", Skins.Grown(Surface.Plate, Steel * 0.8f, 0.3f, 0.15f, Heat), s => { for (int k = 0; k < 9; k++) { float a = k * Tunnel.TwoPi / 9f; s.Tube(new[] { Forge.Polar(a, 0.05f, 0.02f), Forge.Polar(a, 0.13f, -0.06f), Forge.Polar(a + 0.2f, 0.2f, -0.15f) }, new[] { 0.03f, 0.035f, 0f }, 4); } });
        }

        /// <summary>A salvo of small bursts, one at each angle: no way through any of them, only between.</summary>
        public static Obstacle Salvo(Transform parent, float speed, float[] angles, float size = 0.4f)
        {
            Obstacle o = Obstacle.Create(parent, "Flak Salvo", Casing(), speed, 0.14f, 300);
            const int Each = 6;
            foreach (float a in angles)
            {
                var at = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                for (int i = 0; i < Each; i++)
                {
                    float d = a + i * Tunnel.TwoPi / Each;
                    var way = new Vector2(Mathf.Cos(d), Mathf.Sin(d));
                    // Each splinter slides out of the shell it was part of.
                    o.Bar(at + way * size * 0.12f, at + way * size, size * 0.24f, t => new Obstacle.Pose { Shift = -way * size * 0.75f * (1f - Tunnel.EaseOut(Open(t) * 1.4f)), Warn = Open(t) });
                }
                Cue.In(o.gameObject, Hazard.FlightOf(speed) - Opens + 0.05f * (a % 0.7f), () => { if (o != null) Vfx.I.Fireball(o.transform.TransformPoint(new Vector3(at.x, at.y, 0f)), 0.8f, Rose); });
            }
            Cue.In(o.gameObject, Hazard.FlightOf(speed) - Opens, () => { AudioHub.I.Play(Sfx.Boom, 0.5f, 1.15f); });
            Material plate = Skins.Grown(Surface.Plate, Steel, 0.4f, 0.16f, Heat), dark = Skins.Grown(Surface.Plate, Steel * 0.55f, 0.4f, 0.12f, Heat);
            return o.Dress((on, i) =>
            {
                Act02A.Bare(on);
                float reach = size * 0.88f;
                Act01A.Weld(on, "salvo-splinter-" + i % 2, i % 2 == 0 ? plate : dark, s =>
                {
                    // Three torn blades to a splinter, the middle one longest.
                    for (int k = -1; k <= 1; k++)
                    {
                        float y = k * size * 0.15f, end = reach * (k == 0 ? 0.6f : 0.4f + 0.06f * k), w = size * 0.1f;
                        Vector3 root = new Vector3(-reach * 0.5f, y * 0.4f, 0f), tip = new Vector3(end, y * 1.5f, -0.06f), ridge = new Vector3(end * 0.2f, y, -0.11f), a = new Vector3(-reach * 0.05f, y + w, 0.02f), b = new Vector3(-reach * 0.05f, y - w, 0.02f);
                        foreach ((Vector3 x, Vector3 q) in new[] { (root, a), (a, tip), (tip, b), (b, root) }) s.Face(x, q, ridge, ridge, Vector3.back);
                    }
                });
                Act01A.Weld(on, "salvo-heat", Look.Glow(Heat, 1.8f), s => s.Tube(new[] { new Vector3(-reach * 0.5f, 0f, -0.05f), new Vector3(-reach * 0.25f, 0f, -0.1f), new Vector3(reach * 0.3f, 0f, -0.12f) }, new[] { 0.012f, 0.011f, 0f }, 4));
            }, true);
        }

        static void Pop(Transform at, float size)
        {
            if (at == null) return;
            Vfx.I.Fireball(at.position, size * 0.8f, Rose);
            Effects.I.Sparks(at.position, new Color(1f, 0.75f, 0.4f), 10);
            AudioHub.I.Play(Sfx.Boom, 0.55f, 0.95f);
        }
    }

    /// <summary>
    /// The belt itself: gun platforms on their own rocks, all round the course, barrels tracking, muzzles flashing, and the
    /// bursts of the shells that were not meant for you hanging in the distance. Told to be silent, every gun stops at once.
    /// </summary>
    public sealed class FlakBelt : Bystander
    {
        const int Count = 18;
        const float Speed = 36f, Gap = 11.5f;
        sealed class Tower { public Transform T, Head; public MeshRenderer Lamp; public float Z, Reload, Kick; public Vector2 At; }
        static FlakBelt now;
        readonly List<Tower> all = new List<Tower>();
        float puff, hush, dim;
        public bool Silent;

        public static FlakBelt Of(Game g)
        {
            if (now != null && !now.Dead) return now;
            var go = new GameObject("Flak Belt");
            go.transform.SetParent(g.HazardRoot, false);
            now = go.AddComponent<FlakBelt>();
            for (int i = 0; i < Count; i++) now.all.Add(now.Make(i));
            g.AddHazard(now);
            return now;
        }

        Tower Make(int i)
        {
            float a = i * 2.4f + 0.4f, r = 19f + 5.5f * (i * 5 % 4);
            var t = new Tower { Z = 148f + i * Gap, At = new Vector2(Mathf.Cos(a) * r * 1.2f, Mathf.Sin(a) * r), Reload = Random.Range(0.2f, 1.6f), T = new GameObject("Tower").transform };
            t.T.SetParent(transform, false);
            float up = Mathf.Atan2(-t.At.y, -t.At.x) * Mathf.Rad2Deg - 90f;     // its deck looks at the course
            t.T.localRotation = Quaternion.Euler(0f, 0f, up);
            t.T.localScale = Vector3.one * (0.85f + 0.2f * (i % 3));
            MeshKit.Child(t.T, "Rock", MeshKit.Ico(5.4f, 2, 0.2f, i % 5), Skins.Of(Surface.Rock, new Color(0.26f, 0.2f, 0.32f), 6f, 0.1f), new Vector3(0f, -5.6f, 0f), new Vector3(0f, i * 47f, 0f)).transform.localScale = new Vector3(1.25f, 0.9f, 1.2f);
            Act01A.Weld(t.T, "flak-tower", Skins.Of(Surface.Plate, new Color(0.3f, 0.26f, 0.36f), 3f, 0.1f, new Color(1f, 0.5f, 0.7f)), s =>
            {
                s.Tube(new[] { new Vector3(0f, -2.4f, 0f), new Vector3(0f, -0.4f, 0f), new Vector3(0f, 1.2f, 0f) }, new[] { 4.2f, 3.4f, 2.4f }, 8);
                for (int k = 0; k < 4; k++) s.Box(Quaternion.Euler(0f, k * 90f + 45f, 0f) * new Vector3(3.8f, -0.8f, 0f), new Vector3(2.4f, 1.8f, 1.6f), Quaternion.Euler(0f, k * 90f + 45f, -24f));
                s.Rod(new Vector3(2f, 1f, 1.8f), new Vector3(2.4f, 6.4f, 2.2f), 0.12f, 5, 0f).Box(new Vector3(2.2f, 3.6f, 2f), new Vector3(1.6f, 0.9f, 0.14f), Quaternion.Euler(0f, 30f, 0f));
            });
            t.Head = new GameObject("Head").transform;
            t.Head.SetParent(t.T, false);
            t.Head.localPosition = new Vector3(0f, 2.2f, 0f);
            Act01A.Weld(t.Head, "flak-mount", Skins.Of(Surface.Plate, new Color(0.36f, 0.31f, 0.42f), 2f, 0.1f), s =>
            {
                s.Lump(Vector3.zero, new Vector3(1.9f, 1.3f, 1.9f), Quaternion.identity, 0.03f, 10, 6).Box(new Vector3(0f, 0.3f, 1.1f), new Vector3(2.4f, 1.1f, 1.2f));
                for (int k = 0; k < 4; k++) s.Rod(new Vector3((k % 2 - 0.5f) * 1.5f, (k / 2) * 0.62f, 0.6f), new Vector3((k % 2 - 0.5f) * 1.5f, (k / 2) * 0.62f, 6.4f), 0.2f, 6).Rod(new Vector3((k % 2 - 0.5f) * 1.5f, (k / 2) * 0.62f, 5.8f), new Vector3((k % 2 - 0.5f) * 1.5f, (k / 2) * 0.62f, 6.7f), 0.3f, 6);
            });
            t.Lamp = Act01A.Weld(t.T, "flak-lamps", Look.Glow(Color.white, 1f), s => { for (int k = 0; k < 8; k++) { float q = k * Tunnel.TwoPi / 8f; s.Box(new Vector3(Mathf.Cos(q) * 3.1f, 0.35f, Mathf.Sin(q) * 3.1f), Vector3.one * 0.3f); } }).GetComponent<MeshRenderer>();
            return t;
        }

        public override void Tick(float dt, Game game)
        {
            bool closing = game.Boss != null, any = false;
            dim = Mathf.MoveTowards(dim, Silent ? 1f : 0f, dt * 0.9f);
            hush -= dt;
            foreach (Tower t in all)
            {
                t.Z -= Speed * dt;
                if (t.Z < -30f) { if (closing) { t.T.gameObject.SetActive(false); continue; } t.Z += Count * Gap; }
                any = true;
                t.T.localPosition = new Vector3(t.At.x, t.At.y, t.Z) + Bend(t.Z);
                // Barrels up and ahead of you, or laid level when the order comes.
                float lead = 24f * Mathf.Sin(Time.time * 0.7f + t.At.x);
                t.Head.localRotation = Quaternion.Slerp(t.Head.localRotation, Silent ? Quaternion.Euler(8f, 180f, 0f) : Quaternion.Euler(-38f + lead * 0.5f, lead, 0f), 1f - Mathf.Exp(-dt * 3f));
                t.Kick = Mathf.MoveTowards(t.Kick, 0f, dt * 4f);
                t.Head.localPosition = new Vector3(0f, 2.2f, 0f) - t.Head.localRotation * Vector3.forward * 0.7f * t.Kick;
                Look.Fade(t.Lamp, Color.Lerp(new Color(2f, 0.5f, 0.9f), new Color(0.2f, 0.05f, 0.03f), dim) * Mathf.Clamp01((130f - t.Z) / 30f), Color.black, 0.999f);
                if (Silent || (t.Reload -= dt) > 0f || t.Z > 100f || t.Z < 6f) continue;
                t.Reload = Random.Range(0.35f, 1.3f);
                t.Kick = 1f;
                Vector3 muzzle = t.Head.TransformPoint(new Vector3((Random.value < 0.5f ? -1f : 1f) * 0.75f, 0.3f, 7f));
                Effects.I.Muzzle(muzzle, new Color(1f, 0.62f, 0.3f), 3f);
                Effects.I.Burst(muzzle, new Color(1f, 0.55f, 0.35f), 1.6f, 5, false);
                if (hush <= 0f) { hush = 0.13f; AudioHub.I.Play(Sfx.Boom, 0.14f, Random.Range(1.2f, 1.7f)); }
            }
            if (!Silent && !closing && (puff -= dt) <= 0f)
            {
                puff = Random.Range(0.14f, 0.4f);
                float a = Random.value * Tunnel.TwoPi, z = Random.Range(55f, 100f), r = Random.Range(17f, 40f);
                Vector3 at = new Vector3(Mathf.Cos(a) * r * 1.3f, Mathf.Sin(a) * r, z) + Bend(z);
                Vfx.I.Fireball(at, Random.Range(1.1f, 2.4f), new Color(1f, 0.5f, 0.6f));
            }
            if (closing && !any) Remove();
        }

        void OnDestroy() { if (now == this) now = null; }
    }

    /// <summary>
    /// A shell so big that it fills half the tunnel: aimed at one angle, solid from there a quarter of the way round either
    /// side. Fired from a depth, it reaches the ring at the end of its warning. Be in the other half.
    /// </summary>
    public sealed class HalfShell : Standing
    {
        const float Off = 0.86f, Wide = 1.26f;
        Transform model;
        MeshRenderer mark;
        float angle, fromZ, wait, spun;

        public static HalfShell Create(Transform parent, float angle, float fromZ, float seconds, float wait = 0f)
        {
            HalfShell h = New<HalfShell>(parent, "Half Shell", wait + seconds, 0.3f, true);
            h.angle = angle; h.fromZ = fromZ; h.wait = wait;
            h.model = new GameObject("Shell").transform;
            h.model.SetParent(h.transform, false);
            Color steel = new Color(0.36f, 0.31f, 0.4f), brass = new Color(0.62f, 0.4f, 0.2f), hot = new Color(1f, 0.24f, 0.1f);
            // Nose on: rings of plate climbing to the fuse, a driving band, and a hot rim that says how wide it is.
            for (int i = 0; i < 6; i++) MeshKit.Child(h.model, "Plate", MeshKit.Prism(26, Wide * (1f - 0.16f * i), 0.34f), Skins.Grown(Surface.Plate, i % 2 == 0 ? steel : steel * 0.8f, 2.4f, 0.12f, hot), new Vector3(0f, 0f, 0.15f - 0.25f * i), new Vector3(0f, 0f, i * 11f));
            Act01A.Weld(h.model, "half-shell-bands", Look.Lit(brass, 0.25f), s =>
            {
                for (int i = 1; i < 6; i++) for (int k = 0; k < 24; k++) { float a = k * Tunnel.TwoPi / 24f, r = Wide * (1f - 0.16f * i); s.Box(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.02f - 0.25f * i), new Vector3(0.04f, r * 0.2f, 0.07f), Forge.Turn(a * Mathf.Rad2Deg)); }
                for (int k = 0; k < 12; k++) { float a = k * Tunnel.TwoPi / 12f; s.Box(new Vector3(Mathf.Cos(a) * Wide * 0.91f, Mathf.Sin(a) * Wide * 0.91f, -0.04f), new Vector3(0.09f, 0.09f, 0.1f), Forge.Turn(a * Mathf.Rad2Deg)); }
            });
            Act01A.Weld(h.model, "half-shell-scars", Look.Glow(hot, 2f), s => { for (int k = 0; k < 9; k++) { float a = k * 2.4f, r = Wide * (0.22f + 0.075f * k); s.Box(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -1.25f + r * 1.02f), new Vector3(0.18f, 0.018f, 0.05f), Forge.Turn(a * 140f)); } });
            MeshKit.Child(h.model, "Rim", MeshKit.Arc(Wide - 0.035f, Wide, 0f, Tunnel.TwoPi, 36, 0.34f), Look.Glow(hot, 2.2f), new Vector3(0f, 0f, 0.13f), Vector3.zero);
            MeshKit.Child(h.model, "Fuse", MeshKit.Pyramid(6, 0.14f, 0.34f), Look.Glow(new Color(1f, 0.5f, 0.15f), 1.8f), new Vector3(0f, 0f, -1.28f), new Vector3(-90f, 0f, 0f));
            Exhaust.Make(h.model, Wide * 0.55f, 5f, hot, new Vector3(0f, 0f, 0.35f), Quaternion.Euler(0f, 180f, 0f));
            h.mark = Mark(h.transform, angle, 1.45f);
            h.Draw(0f);
            return h;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
            => (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Off).magnitude < Wide + hull;

        /// <summary>It is as long as it is wide, so its nose is among you well before its widest part.</summary>
        public override bool Threatens(float angle, float within) => base.Threatens(angle, within + Mathf.Min(1.2f, 10f * (WarnTime - wait) / fromZ));

        protected override void Draw(float dt)
        {
            bool flying = Age >= wait;
            model.gameObject.SetActive(flying);
            mark.enabled = Age < WarnTime && Blink;
            if (!flying) return;
            float k = (Age - wait) / Mathf.Max(0.1f, WarnTime - wait), z = Mathf.Max(fromZ * (1f - k), -1.2f);
            float s = Mathf.Max(0.3f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            var d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            // It leaves the muzzle in the middle, no wider than the gun, and swells across to its own side.
            float e = Mathf.Clamp01(k * 1.5f);
            // Once it has struck it goes on outward, clear of the view, and it is blunt: a long nose would reach the camera.
            model.localPosition = d * (Off * s * e + 26f * Left01 * Left01) + new Vector3(0f, 0f, z);
            model.localScale = new Vector3(1f, 1f, 0.45f) * (s * Mathf.Lerp(0.3f, 1f, e));
            model.localRotation = Quaternion.Euler(0f, 0f, spun += 150f * dt);
        }

        protected override void OnDestroy() { Borrowed.Return(gameObject); base.OnDestroy(); }
        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.45f); Juice.I.Shake(0.8f); Juice.I.Kick(4f); }
    }

    /// <summary>
    /// The barrage stops, and in the quiet a gun the size of a city comes up out of the murk, bore first, a fortress of lit
    /// windows built round it. Six strikes of the rammer: a lamp for each comes on round its mouth. On the sixth it fires at
    /// where you are, and the shell fills half the tunnel.
    /// </summary>
    public sealed class CityGun : Bystander
    {
        const float Far = 150f, First = 3.2f, Every = 0.92f, Flight = 1.5f;
        const int Strikes = 6;
        static readonly Color Fire = new Color(1f, 0.45f, 0.14f), Lamp = new Color(1f, 0.36f, 0.6f);
        readonly List<(MeshRenderer r, Color c, Color glow)> hull = new List<(MeshRenderer, Color, Color)>();
        readonly List<MeshRenderer> lamps = new List<MeshRenderer>();
        readonly Transform[] rams = new Transform[Strikes];
        Transform barrel;
        MeshRenderer bore;
        float age, turn;
        int strikes;
        bool fired;
        float fogFrom, fogTo;

        public static CityGun Create(Transform parent)
        {
            var go = new GameObject("City Gun");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<CityGun>();
            t.Build();
            t.fogFrom = RenderSettings.fogStartDistance; t.fogTo = RenderSettings.fogEndDistance;
            SkyDome.Landmark(go.transform);
            t.Show(0f);
            AudioHub.I.DuckMusic(true);
            return t;
        }

        void Put(Transform on, string name, Surface what, Color c, float tile, Color light, Action<Sculpt> cut)
        {
            MeshRenderer r = Act01A.Weld(on, "city-gun-" + name, Skins.Of(what, c, tile, 0.2f, light), cut).GetComponent<MeshRenderer>();
            hull.Add((r, c, c * 0.2f));
        }

        void Build()
        {
            Color stone = new Color(0.17f, 0.13f, 0.21f), steel = new Color(0.26f, 0.21f, 0.3f), window = new Color(1f, 0.68f, 0.36f) * 1.6f;
            // The fortress it stands in: blocks and towers up both sides of the mouth, every window lit, though nobody is left in it.
            Put(transform, "towers", Surface.Windows, stone, 11f, window, s =>
            {
                for (int i = 0; i < 26; i++)
                {
                    float x = -72f + i * 5.8f, h = Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.5f, 1f), tall = 26f + 24f * Mathf.Cos(x * 0.024f) + 22f * h, wide = 4.6f + 3.4f * Mathf.Repeat(h * 7f, 1f);
                    s.Box(new Vector3(x, -62f + tall * 0.5f, 6f + 6f * h), new Vector3(wide, tall, 6f));
                    if (i % 3 == 0) s.Box(new Vector3(x + 0.6f, -62f + tall * 1.12f, 7f + 6f * h), new Vector3(wide * 0.55f, tall * 0.3f, 4f));
                }
            });
            // It is dug into a rock of its own, broad as the city and hanging below it.
            for (int i = 0; i < 5; i++)
            {
                Color rock = new Color(0.16f, 0.12f, 0.2f);
                MeshRenderer r = MeshKit.Child(transform, "Rock", MeshKit.Ico(24f, 2, 0.2f, i), Skins.Of(Surface.Rock, rock, 14f, 0.15f), new Vector3((i - 2) * 33f, -66f - 6f * (2 - Mathf.Abs(i - 2)), 6f), new Vector3(0f, 0f, i * 40f)).GetComponent<MeshRenderer>();
                r.transform.localScale = new Vector3(1.15f, 1f + 0.2f * (i % 2), 0.7f);
                hull.Add((r, rock, rock * 0.15f));
            }
            Put(transform, "works", Surface.Plate, stone * 0.8f, 9f, Lamp, s =>
            {
                for (int i = 0; i < 9; i++) { float x = -70f + i * 17.5f; s.Box(new Vector3(x, -55f, -2f), new Vector3(16f, 20f, 12f), Quaternion.Euler(12f, 0f, 0f)).Rod(new Vector3(x + 4f, -46f, 0f), new Vector3(x + 4f, -20f - 8f * (i % 3), 0f), 0.6f, 5, 0f); }
                for (int e = -1; e <= 1; e += 2) s.Beam(new Vector3(e * 66f, -48f, 4f), new Vector3(e * 24f, 6f, 8f), 4f).Beam(new Vector3(e * 48f, -52f, 0f), new Vector3(e * 22f, -14f, 4f), 5f);
            });
            Put(transform, "cradle", Surface.Plate, steel * 0.7f, 8f, Lamp, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Box(new Vector3(e * 26f, -28f, 1f), new Vector3(10f, 50f, 8f), Forge.Turn(e * 12f)).Box(new Vector3(e * 32f, -36f, 3f), new Vector3(9f, 34f, 9f), Forge.Turn(e * 22f));
                    s.Rod(new Vector3(e * 19f, -3f, 2f), new Vector3(e * 31f, -3f, 2f), 6.5f, 14).Box(new Vector3(e * 27f, 5f, 0f), new Vector3(8f, 9f, 6f), Forge.Turn(e * -20f));
                }
            });
            barrel = new GameObject("Barrel").transform;
            barrel.SetParent(transform, false);
            for (int i = 0; i < 4; i++)
            {
                MeshRenderer r = MeshKit.Child(barrel, "Tube", MeshKit.Arc(12.5f - i * 0.4f, 21f - i * 1.8f, 0f, Tunnel.TwoPi, 32, 3f), Skins.Of(Surface.Plate, i % 2 == 0 ? steel : steel * 0.6f, 6f, 0.2f, Lamp), new Vector3(0f, 0f, 3f - i * 3f), Vector3.zero).GetComponent<MeshRenderer>();
                hull.Add((r, i % 2 == 0 ? steel : steel * 0.6f, steel * 0.2f));
            }
            Put(barrel, "rifling", Surface.Plate, steel * 0.45f, 3f, Color.black, s => { for (int i = 0; i < 24; i++) { float a = i * Tunnel.TwoPi / 24f; s.Box(Forge.Polar(a, 11.6f), new Vector3(1.4f, 0.7f, 8f), Forge.Turn(a * Mathf.Rad2Deg)); } for (int i = 0; i < 8; i++) { float a = i * Tunnel.TwoPi / 8f; s.Box(Forge.Polar(a, 19.4f, 0f), new Vector3(3.4f, 4.4f, 9f), Forge.Turn(a * Mathf.Rad2Deg)); } });
            bore = MeshKit.Child(transform, "Bore", MeshKit.Prism(32, 11.5f, 0.3f), Look.Glow(Color.white, 1f), new Vector3(0f, 0f, 4f), Vector3.zero).GetComponent<MeshRenderer>();
            for (int i = 0; i < Strikes; i++)
            {
                float a = Mathf.PI * 0.5f - (i - 2.5f) * 0.42f;
                rams[i] = new GameObject("Ram").transform;
                rams[i].SetParent(transform, false);
                rams[i].localRotation = Forge.Turn(a * Mathf.Rad2Deg);
                Put(rams[i], "ram", Surface.Plate, steel * 0.75f, 4f, Lamp, s => s.Rod(new Vector3(22f, 0f, -1f), new Vector3(33f, 0f, 1f), 2.7f, 9).Box(new Vector3(34f, 0f, 1f), new Vector3(4f, 7f, 6f)));
                lamps.Add(MeshKit.Child(rams[i], "Lamp", MeshKit.Ico(1.8f, 1), Look.Glow(Color.white, 1f), new Vector3(26f, 0f, -4.5f), Vector3.zero).GetComponent<MeshRenderer>());
            }
        }

        /// <summary>It comes out of the colour of the sky, and goes back into it.</summary>
        void Show(float k)
        {
            Theme t = Railscape.I != null ? Railscape.I.CurrentTheme : null;
            Color sky = t != null ? Color.Lerp(t.Background, t.Fog, 0.4f) * 0.6f : Color.black;
            float f = Mathf.Clamp(k, 0.04f, 0.999f);        // what the lit windows are dimmed by
            foreach ((MeshRenderer r, Color c, Color glow) in hull) Look.Fade(r, Color.Lerp(sky, c, k) / f, Color.Lerp(sky, glow, k) / f, f);
            float heat = fired ? Mathf.Clamp01(1f - (age - First - Every * (Strikes - 1)) / 1.6f) : 0.05f * strikes;
            Look.Fade(bore, Color.Lerp(sky * 0.6f, Fire * 2.2f, heat * k), Color.black, 0.999f);
            for (int i = 0; i < Strikes; i++) Look.Fade(lamps[i], Color.Lerp(sky, i < strikes ? (i == Strikes - 1 ? Fire : Lamp) * 2.2f : new Color(0.12f, 0.06f, 0.1f), k), Color.black, 0.999f);
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            float end = First + Every * (Strikes - 1) + Flight + 0.4f;
            float k = Tunnel.EaseInOut(age / 2.6f) * (1f - Tunnel.EaseInOut((age - end) / 1.8f));
            float kick = fired ? 9f * Mathf.Exp(-(age - First - Every * (Strikes - 1)) * 2.2f) : 0f;
            Vector3 bend = Bend(Far) * 0.5f;
            transform.position = new Vector3(bend.x, bend.y + 4f, Far - 7f * Mathf.Sin(Mathf.Clamp01(age / 9f)) + kick);
            turn = Mathf.MoveTowards(turn, strikes * 60f, dt * 260f);
            barrel.localRotation = Quaternion.Euler(0f, 0f, turn);
            for (int i = 0; i < Strikes; i++)
            {
                float since = age - First - i * Every;
                rams[i].GetChild(0).localPosition = new Vector3(since < 0f ? 3.5f * Tunnel.EaseInOut((since + 0.6f) / 0.5f) : Mathf.Lerp(-4f, 0f, since * 2f), 0f, 0f);
            }
            while (strikes < Strikes && age >= First + strikes * Every)
            {
                strikes++;
                AudioHub.I.Play(Sfx.Hit, 1f, 0.32f + 0.02f * strikes);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.4f);
                Juice.I.Shake(0.22f);
                if (strikes < Strikes) continue;
                fired = true;
                AudioHub.I.Play(Sfx.BigBoom, 1f, 0.35f);
                Juice.I.Flash(Fire, 0.3f);
                Juice.I.Shake(0.7f);
                game.AddHazard(HalfShell.Create(transform.parent, game.Player.Angle, 100f, Flight));
            }
            // The smoke draws back off it, or the haze would have it all.
            RenderSettings.fogStartDistance = Mathf.Lerp(fogFrom, 130f, k); RenderSettings.fogEndDistance = Mathf.Lerp(fogTo, 420f, k);
            Show(k);
            if (age > end + 1.9f) Remove();
        }

        void OnDestroy() { if (AudioHub.I != null) AudioHub.I.DuckMusic(false); if (Juice.I != null && Juice.I.Theme != null) { RenderSettings.fogStartDistance = Juice.I.Theme.FogStart; RenderSettings.fogEndDistance = Juice.I.Theme.FogEnd; } Borrowed.Return(gameObject); MeshKit.ReleaseOwned(gameObject); }
    }
}
