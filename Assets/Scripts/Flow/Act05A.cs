using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 41 to 45, the first half of act 5, FOUR WEATHERS (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act05A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 41  FROSTFALL, boss RIMECLAW (hand-made already, in Levels; a case here would replace it)
                case 42: return TheCrevasse();
                case 43: return Avalanche();
                case 45: return TheGlassDesert();
                case 44: return RiverOfStone();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Rimeclaw>(41, "glazes over white and shrugs off everything, then breathes out a ring of frost whose one gap is where it lifts a claw aside");
            BossCatalog.Add<Icebreaker>(42, "rams through the ring and leaves ridges of split ice on both sides of you, then rams the part you are shut in: only a roll gets out");
            BossCatalog.Add<Whiteout>(43, "vanishes white against white, and only its shadow sliding round the ring shows where it will stoop");
            BossCatalog.Add<SandLeviathan>(45, "runs under the sand as a ridge, and where the ridge stops it breaches the length of the tunnel and hangs across it");
            BossCatalog.Add<Deluge>(44, "opens its six gates in an order, and a solid column of lava comes down each; the bridge is behind the last");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);
        static SceneStep Show(Action<Game> begin, float wait = 0f) => new SceneStep(begin, wait);

        // ---------------------------------------------------------------- 42

        static LevelDef TheCrevasse()
        {
            LevelDef l = StageKit.Open(42);
            // A bridge to a row: W stands; C breaks in the middle and both halves swing down; L and R, only that half does; F, its whole middle
            // comes down end over end, to be so far across, so high and turned so far when you meet it. The first number is how high it hangs.
            Hazard Bridges(Game g, float every, params string[] rows) => IceBridges.Create(g, every, rows);

            l.Add(new WaveStep(new WaveSpec { Pattern = "FFIFFIFFI", Streams = 3, SpinTurns = 1.3f, EnterTime = 2.7f, DiveEvery = 2.3f, FireEvery = 2.7f, ShotSpeed = 16f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "The ice bridges are giving way - watch which half falls", 2.3f));
            l.Add(Do(0.1f, g => Bridges(g, 2.8f, "W,0", "C,5", "L,2")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "FIFFIFFIFF", Also = "Ambusher Ambusher", Streams = 2, SpinTurns = -1.5f, EnterTime = 2.6f, FormationSpin = 0.3f, DiveEvery = 2f, FireEvery = 2.5f, ShotSpeed = 16.5f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Whole spans coming down, end over end", 2f));
            l.Add(new TogetherStep(
                Do(0.4f, g => Bridges(g, 2.5f, "F,12,0,0,28", "R,-1", "F,12,-4,-3,-52", "C,1", "F,12,3,4,130", "L,-4")),
                new WaveStep(new WaveSpec { Pattern = "FFFFIFFFF", Streams = 3, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = 0.28f, DiveEvery = 2.7f, FireEvery = 2.9f, ShotSpeed = 16f, TimeLimit = 15f })));
            // The moment: something larger than a cruiser, caught in the ice in the middle of a step.
            l.Add(Show(g => FrozenGiant.Create(g), 12.5f));
            l.Add(new BannerStep("", "It won't stand much longer - watch the posts", 1.6f));
            l.Add(new GiveWayStep("BLR", 2.6f));      // RSG-T301
            // Broken ice has jammed between the walls (RSG-T309).
            l.Add(new BannerStep("", "Ice jammed in the crack - cut through it", 1.8f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Digs.IceJam(g, 33f, Digs.Ways(Digs.Weak(g.Player.Angle - 1.5f)), Digs.Crystals(g.Player.Angle + 0.8f)))
                .Add(3.2f, g => Digs.IceJam(g, 33f, null, Digs.Capsule(g.Player.Angle - 1f))));
            StageKit.Breather(l, "Clear shaft - free points", 1.6f);
            l.Add(new BannerStep("", "The whole crack is moving", 1.8f));
            l.Add(Do(0.1f, g => Bridges(g, 2.2f, "C,4", "F,12,0,-1,-70", "L,0", "R,3", "F,12,4,-3,48", "W,-5", "C,-1", "F,12,-1,1,8")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "IFFIFFIFFIFFIFF", Also = "Splitter Sniper", Streams = 3, SpinTurns = -1.7f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.38f, DiveEvery = 1.8f, FireEvery = 2.1f, ShotSpeed = 17f, TimeLimit = 20f }));
            StageKit.BossFight(l, 42, "Something is drilling up through the wall");
            return l;
        }

        // ---------------------------------------------------------------- 43

        static LevelDef Avalanche()
        {
            LevelDef l = StageKit.Open(43);
            // A volley to a row: the hours of the clock each boulder comes past on. Whatever isn't named is open.
            Hazard Ice(Game g, float every, params string[] rows) => SlideBoulders.Create(g, every, rows);

            l.Add(Show(g => SlideFront.Create(g)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "SSFSSFSSF", Streams = 3, SpinTurns = 1.6f, EnterTime = 2.4f, DiveEvery = 2.1f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Ice coming past from behind - keep off the marked lanes", 2.3f));
            l.Add(Do(0.1f, g => Ice(g, 1.9f, "6", "5 7", "9 3 12", "4 5 6 7 8")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "FSSFSSFSSF", Also = "Strafer", Streams = 2, SpinTurns = -1.7f, EnterTime = 2.4f, FormationSpin = 0.34f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "The slide is gaining", 1.8f));
            l.Add(new TogetherStep(
                Do(0.4f, g => Ice(g, 1.7f, "6 7", "12 1 11", "2 3 4", "8 9 10", "5 6 7 12", "1 2 3 4 5", "7 8 9 10 11")),
                new WaveStep(new WaveSpec { Pattern = "SSSSSSSS", Streams = 2, SpinTurns = 1.5f, EnterTime = 2.6f, FormationSpin = 0.3f, DiveEvery = 2.6f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 14f })));
            // The moment: the last crawlers down the mountain, flat out, and their lamps as you go by.
            l.Add(Show(g => CrawlerConvoy.Create(g), 11f));
            // Snow the last slide left lying across the slope (RSG-T309).
            const float Six = -Mathf.PI * 0.5f;
            Color snow = new Color(0.46f, 0.51f, 0.58f);
            l.Add(new BannerStep("", "Banks of fallen snow - over, or straight through", 1.8f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Digs.Drift(g, 40f, snow, -20.5f, 3f, Digs.Crystals(Six)))
                .Add(2.4f, g => Digs.Drift(g, 40f, snow, -20.5f, 6f, Digs.Capsule(Six + 0.7f)))
                .Add(2.4f, g => Digs.Drift(g, 40f, snow, -20.5f, 9f, Digs.Crystals(Six - 0.8f))));
            StageKit.Breather(l, "Ahead of it, for now - free points", -1.8f);
            l.Add(new BannerStep("", "Here is the rest of the mountain", 1.8f));
            l.Add(Do(0.1f, g => Ice(g, 1.45f, "5 6 7", "3 4 9 10", "11 12 1 6", "1 2 3 4 5 6", "8 9 10", "4 5 6 7 8", "12 2 4 6 8 10", "6 7 8 9 10 11", "3 5 12")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "FSFSFSFSFSFSFS", Also = "BomberWing Charger", Streams = 4, SpinTurns = 1.8f, TwoRings = true, EnterTime = 2.4f, FormationSpin = 0.42f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 43, "Nothing on the scope - only a shadow");
            return l;
        }

        // ---------------------------------------------------------------- 44

        static LevelDef TheGlassDesert()
        {
            LevelDef l = StageKit.Open(45);
            // What stands in the way together: D a dust devil, so far across when you meet it and walking that way at so much a second;
            // G a wave of glass, up out of the ground to this height and leaning so many degrees.
            Hazard Desert(Game g, float every, params string[] rows) => DustDevils.Create(g, every, rows);

            l.Add(new WaveStep(new WaveSpec { Pattern = "UUSUUSUUS", Streams = 3, SpinTurns = 1.4f, EnterTime = 2.6f, DiveEvery = 2.3f, FireEvery = 2.7f, ShotSpeed = 16.5f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Tornadoes walking - and the glass comes up from below", 2.3f));
            l.Add(Do(0.1f, g => Desert(g, 2.7f, "D,-6,3", "G,-3,6", "D,5,-4 G,-5,-8", "D,-7,2 D,1,2")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "USUUSUUSUU", Also = "Burrower Burrower", Streams = 2, SpinTurns = -1.5f, EnterTime = 2.6f, FormationSpin = 0.32f, DiveEvery = 2f, FireEvery = 2.5f, ShotSpeed = 17f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "The waves are getting higher", 1.8f));
            l.Add(new TogetherStep(
                Do(0.4f, g => Desert(g, 2.5f, "G,0,14", "D,0,-5", "D,-6,4 G,-2,-6", "G,1,-10", "D,7,-3 D,-7,3", "D,3,5 G,-4,0")),
                new WaveStep(new WaveSpec { Pattern = "SSUSSUSS", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = 0.28f, DiveEvery = 2.7f, FireEvery = 2.9f, ShotSpeed = 16.5f, TimeLimit = 15f })));
            // The moment: the wind takes the sand off a street of towers, all the way down it, and puts it back.
            l.Add(Show(g => StrippedAvenue.Create(g), 12f));
            // Drifts across the avenue, higher each time (RSG-T309).
            const float Six = -Mathf.PI * 0.5f;
            Color sand = new Color(0.4f, 0.27f, 0.15f);
            l.Add(new BannerStep("", "Drifts across the way - the sand is soft", 1.8f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Digs.Drift(g, 36f, sand, -23.5f, 2f, Digs.Capsule(Six)))
                .Add(2.8f, g => Digs.Drift(g, 36f, sand, -23.5f, 7f, Digs.Crystals(Six + 0.9f), Digs.Crystals(Six - 0.9f)))
                .Add(2.8f, g => Digs.Drift(g, 36f, sand, -23.5f, 11.5f, Digs.Crystals(Six - 0.5f))));
            StageKit.Breather(l, "The wind has dropped - free points", 1.7f);
            l.Add(new BannerStep("", "All of it at once - keep high", 1.8f));
            l.Add(Do(0.1f, g => Desert(g, 2.2f, "D,-6,4 G,-1,8", "D,6,-4 G,-3,-8", "G,1,0", "D,-7,-2 D,0,-2", "D,7,4 G,-2,12", "D,-4,6", "G,1,-14", "D,-8,2 D,8,-2 G,-3,0")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "USUSUSUSUSUSUS", Also = "Minelayer Swarm", Streams = 4, SpinTurns = -1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.4f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 17.5f, TimeLimit = 20f }));
            StageKit.BossFight(l, 45, "The sand is moving, and there is no wind");
            return l;
        }

        // ---------------------------------------------------------------- 45

        static LevelDef RiverOfStone()
        {
            LevelDef l = StageKit.Open(44);
            // A an arch at this height, tilted so many degrees; B a boulder riding the hot air, so far across and so high when you meet it.
            Hazard Canyon(Game g, float every, params string[] rows) => LavaArches.Create(g, every, rows);

            l.Add(new WaveStep(new WaveSpec { Pattern = "MMVMMVMMV", Streams = 3, SpinTurns = -1.4f, EnterTime = 2.6f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Arches low, then high - and rock on the updraft", 2.3f));
            l.Add(Do(0.1f, g => Canyon(g, 2.1f, "A,-4,4", "A,4,-6", "B,0,-7", "A,-1,8", "B,-6,4 B,6,-4")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "VMMVMMVMMV", Also = "Mortar", Streams = 2, SpinTurns = 1.6f, EnterTime = 2.5f, FormationSpin = 0.32f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Low, high, low - find the beat of it", 1.8f));
            l.Add(new TogetherStep(
                Do(0.4f, g => Canyon(g, 1.9f, "A,-5,0", "A,5,0", "A,-3,12 B,3,7", "B,7,2 B,-3,-7", "A,3,-10 B,-4,-7", "A,0,24", "A,5,6 B,0,-8")),
                new WaveStep(new WaveSpec { Pattern = "MMMMVMMMM", Streams = 3, SpinTurns = -1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.6f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 15f })));
            // The moment: the people on the arches, hauling their lines out of your way.
            l.Add(Show(g => RefugeeArches.Create(g), 11f));
            StageKit.Breather(l, "They have cleared the way - free points", -1.7f);
            l.Add(new BannerStep("", "The last bends, and the river rising", 1.8f));
            l.Add(Do(0.1f, g => Canyon(g, 1.65f, "A,-5,-4", "A,4,8", "B,-7,3 B,0,8 B,7,3", "A,-2,-14", "A,5,0 A,-6,0", "B,5,-6 B,-5,6", "A,0,40", "A,0,-40", "A,-4,0 B,2,7", "A,5,10 B,-5,-5")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "VMVMVMVMVMVMVM", Also = "Lancer ShieldBearer", Streams = 4, SpinTurns = 1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.4f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 44, "It stands across the whole river");
            return l;
        }
    }

    // ================================================================ shared

    /// <summary>Ice and snow as things that move are made of it: broken on every face, never a smooth bar.</summary>
    static class Floe
    {
        public static Material Blue => Skins.Of(Surface.Ice, new Color(0.2f, 0.34f, 0.5f), 9f, 0.13f);
        public static Material Dark => Skins.Of(Surface.Ice, new Color(0.08f, 0.17f, 0.3f), 7f, 0.1f);
        public static Material Snow => Skins.Of(Surface.Sand, new Color(0.5f, 0.58f, 0.68f), 15f, 0.12f);
        public static readonly Color Powder = new Color(0.72f, 0.84f, 0.96f);

        /// <summary>A length of split ice along x, thick by half each way, its ends snapped off in blades.</summary>
        public static Mesh Beam(string key, float from, float to, float half, int seed)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt((to - from) / 1.5f)) + 1;
            var ribs = new Foundry.Rib[n];
            for (int i = 0; i < n; i++)
            {
                float h = Forms.Hash(seed, i), g = Forms.Hash(seed + 7, i), end = i == 0 || i == n - 1 ? 0.62f : 1f;
                ribs[i] = new Foundry.Rib(Mathf.Lerp(from, to, (i + (i > 0 && i < n - 1 ? 0.5f * (h - 0.5f) : 0f)) / (n - 1f)), (3.2f + 1.3f * g) * end, half * (1.72f + 0.5f * h) * end, 0.35f + 0.3f * g, half * 0.12f * (g - 0.5f));
            }
            return Foundry.Hull("floe beam " + key, ribs);
        }

        /// <summary>One boulder of glacier ice, a unit across its half: flat broken faces, blue where it is deep, with old snow packed in one side.</summary>
        public static Transform Boulder(Transform on, int kind)
        {
            Transform t = Smith.Node(on, "Boulder");
            MeshKit.Child(t, "Ice", Stones.Mesh(0.94f, 1, 0.26f, kind), Skins.Of(Surface.Ice, new Color(0.26f, 0.4f, 0.55f), 2.4f, 0.14f), Vector3.zero, Vector3.zero);
            for (int k = 0; k < 6; k++)
            {
                Vector3 way = Quaternion.Euler(k * 67f + kind * 31f, k * 113f, 0f) * Vector3.forward;
                MeshKit.Child(t, k % 2 == 0 ? "Block" : "Snow", Stones.Mesh(0.42f, 1, 0.34f, k + kind), k % 2 == 0 ? Dark : Snow, way * 0.6f, new Vector3(k * 40f, k * 70f, 0f));
            }
            Kitbash.Join(t);
            return t;
        }
    }

    // ================================================================ 42: the crevasse

    /// <summary>
    /// The bridges over the crack. Each hangs whole until you are nearly at it; then dust jumps out of it, it cracks through, and what was
    /// above you comes down: half of it swinging from the wall, or the whole middle tumbling. Where every piece will be when it meets the
    /// ring is fixed, so a gap is always the same gap.
    /// </summary>
    public sealed class IceBridges : Works9
    {
        sealed class Slab { public string Part; public bool Flip; public Vector2 From, To; public float Turn, X0, X1; public bool Falls; public Transform T; }

        const float Wall = 15f, Arm = 13.2f, Mid = 8.4f, Thick = 1.05f, Fall = 1.75f, Groan = 0.55f;
        protected override float Deep => 2f;

        public static IceBridges Create(Game g, float every, string[] rows)
        {
            var d = Begin<IceBridges>(g, "Ice Bridges");
            d.Lay(every, rows.Length, i => Parse(rows[i]));
            foreach (string s in new[] { "A0", "A1", "M0", "M1", "K", "R" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        static List<Slab> Parse(string row)
        {
            string[] w = row.Split(',');
            float N(int i) => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture);
            float y = N(1);
            var l = new List<Slab>();
            for (int s = -1; s <= 1; s += 2) l.Add(new Slab { Part = "R", Flip = s < 0, From = new Vector2(s * Wall, y), To = new Vector2(s * Wall, y), X0 = s < 0 ? -8f : 0f, X1 = s < 0 ? 0f : 8f });
            if (w[0] == "F")
            {
                for (int s = -1; s <= 1; s += 2) l.Add(new Slab { Part = "S", Flip = s < 0, From = new Vector2(s * Wall, y), To = new Vector2(s * Wall, y), X0 = s < 0 ? 0f : Mid - Wall, X1 = s < 0 ? Wall - Mid : 0f });
                l.Add(new Slab { Part = "M", From = new Vector2(0f, y), To = new Vector2(N(2), N(3)), Turn = N(4) * Mathf.Deg2Rad, X0 = -Mid, X1 = Mid, Falls = true });
                return l;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                bool falls = w[0] == "C" || w[0] == (s < 0 ? "L" : "R");
                l.Add(new Slab { Part = "A", Flip = s < 0, From = new Vector2(s * Wall, y), To = new Vector2(s * Wall, y), Turn = falls ? s * 56f * Mathf.Deg2Rad : 0f, X0 = s < 0 ? 0f : -Arm, X1 = s < 0 ? Arm : 0f, Falls = falls });
            }
            // What joined them drops straight out, and is far below by the time you are there.
            l.Add(new Slab { Part = "K", From = new Vector2(0f, y), To = w[0] == "W" ? new Vector2(0f, y) : new Vector2(0f, y - 26f), Turn = w[0] == "W" ? 0f : 3.6f, X0 = -2.1f, X1 = 2.1f, Falls = w[0] != "W" });
            return l;
        }

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            int v = key.Length > 1 ? key[1] - '0' : 0;
            float a = key[0] == 'A' ? -Arm : key[0] == 'S' ? Mid - Wall : key[0] == 'M' ? -Mid : key[0] == 'K' ? -2.1f : 0f, b = key[0] == 'M' ? Mid : key[0] == 'K' ? 2.1f : key[0] == 'R' ? 9f : 0f;
            int seed = key[0] * 5 + v * 3;
            MeshKit.Child(t, "Ice", Floe.Beam(key, a, b, Thick, seed), Floe.Blue, Vector3.zero, new Vector3(0f, 90f, 0f));
            // Trodden snow along the top of it, thinner than the ice and never quite as wide.
            var top = new Sculpt();
            for (float x = a + 0.7f; x < b - 0.3f; x += 1.25f) { float h = Forms.Hash(seed, Mathf.RoundToInt(x * 7f)); top.Lump(new Vector3(x, Thick * 0.72f, 0.5f * (h - 0.5f)), new Vector3(1.05f, 0.34f + 0.16f * h, 1.7f), Quaternion.Euler(0f, 0f, 8f * (h - 0.5f)), 0.14f, 8, 4); }
            MeshKit.Child(t, "Snow", top.Done("bridge snow"), Floe.Snow, Vector3.zero, Vector3.zero);
            var hung = new Sculpt();
            for (float x = a + 0.5f; x < b - 0.2f; x += 0.62f)
            {
                float h = Forms.Hash(seed + 3, Mathf.RoundToInt(x * 9f)), z = 1.9f * (Forms.Hash(seed + 5, Mathf.RoundToInt(x * 11f)) - 0.5f);
                hung.Tube(new[] { new Vector3(x, -Thick * 0.6f, z), new Vector3(x + 0.03f, -Thick - 0.15f - 0.3f * h, z), new Vector3(x, -Thick - 0.2f - 0.6f * h * h, z) }, new[] { 0.15f, 0.08f, 0f }, 5);
            }
            // Where it breaks, the ice comes to blades.
            for (int e = 0; e < 2; e++)
            {
                float x = e == 0 ? a : b;
                if (Mathf.Abs(x) < 0.01f || key[0] == 'R') continue;
                for (int k = 0; k < 6; k++) { float h = Forms.Hash(seed + e, k), y = -0.7f + 0.28f * k, z = 1.5f * (Forms.Hash(k, seed + e) - 0.5f); hung.Tube(new[] { new Vector3(x - Mathf.Sign(x) * 0.7f, y, z), new Vector3(x + Mathf.Sign(x) * (0.15f + 0.6f * h), y + 0.2f * (h - 0.5f), z) }, new[] { 0.42f, 0f }, 4); }
            }
            MeshKit.Child(t, "Icicles", hung.Done("bridge icicles"), Floe.Dark, Vector3.zero, Vector3.zero);
            if (key[0] != 'R') return;
            for (int k = 0; k < 5; k++) MeshKit.Child(t, "Shoulder", Stones.Mesh(1.7f, 1, 0.3f, k), k % 2 == 0 ? Floe.Blue : Floe.Snow, new Vector3(1.4f + k * 1.3f, -1.4f + 0.9f * (k % 3), 0.8f * (k % 2)), new Vector3(k * 50f, k * 80f, 0f));
        });

        protected override void Build(Row r)
        {
            foreach (Slab s in (List<Slab>)r.Own)
            {
                s.T = Smith.Node(r.T, "Slab");
                Transform body = Part(s.Part == "A" || s.Part == "M" ? s.Part + r.N % 2 : s.Part, s.T);
                if (s.Flip) body.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        static void At(Slab s, float t, out Vector2 at, out float turn)
        {
            if (!s.Falls) { at = s.From; turn = 0f; return; }
            float u = Mathf.Max(0f, (Fall - t) / Fall);
            // Hung from the wall it gathers speed and is caught by what still holds it; loose, it only gathers speed.
            float swing = s.Part == "A" ? Tunnel.EaseInOut(Mathf.Clamp01(u)) : Mathf.Pow(u, 1.25f);
            at = s.From + (s.To - s.From) * u * u;
            turn = s.Turn * swing;
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            var slabs = (List<Slab>)r.Own;
            bool breaks = false;
            foreach (Slab s in slabs)
            {
                At(s, t, out Vector2 at, out float turn);
                breaks |= s.Falls;
                if (s.Falls && t > Fall && t < Fall + Groan)
                {
                    float shake = (1f - (t - Fall) / Groan) * 0.12f;
                    at += new Vector2(Mathf.Sin(Clock * 61f), Mathf.Sin(Clock * 47f)) * shake;
                }
                s.T.localPosition = at;
                s.T.localRotation = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg);
            }
            if (!breaks) return;
            if (r.Way == 0 && t < Fall + Groan) { r.Way = 1; AudioHub.I.Play(Sfx.Warning, 0.35f, 0.7f); }
            if (r.Way == 1 && t < Fall + Groan && t > Fall && Random.value < dt * 22f) Effects.I.Sparkle(r.T.TransformPoint(new Vector3(Random.Range(-9f, 9f), slabs[0].From.y - 1f, -1f)), Floe.Powder, 3, 1.6f);
            if (r.Way == 1 && t <= Fall)
            {
                r.Way = 2;
                AudioHub.I.Play(Sfx.Ice, 0.7f, 0.6f);
                foreach (Slab s in slabs)
                {
                    if (!s.Falls) continue;
                    foreach (float x in new[] { s.X0, s.X1 }) { Vector3 at = s.T.TransformPoint(new Vector3(x, 0f, -1f)); Effects.I.Debris(at, Floe.Powder, 7, 1.8f); Effects.I.Sparkle(at, Floe.Powder, 12, 3f); }
                }
                Juice.I.Shake(0.12f);
            }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            foreach (Slab s in (List<Slab>)r.Own)
            {
                if (s.Part == "R") continue;
                At(s, r.Rise - later, out Vector2 at, out float turn);
                if (Lastlight.InBox(Lastlight.Turned(p - at, -turn), s.X0, s.X1, -Thick - 0.3f, Thick + 0.15f, hull)) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// The animal in the wall: a walking thing seventy metres at the shoulder, caught in the middle of a step when the ice closed. One pair of
    /// legs forward and one behind, a foot planted on either side of the way; the belly goes over, and the head hangs beyond it, turned aside.
    /// </summary>
    public sealed class FrozenGiant : StageScene
    {
        float z = 185f;

        public static void Create(Game g)
        {
            var f = Begin<FrozenGiant>(g, "Frozen Giant");
            Material hide = Skins.Of(Surface.Hide, new Color(0.25f, 0.23f, 0.25f), 6f, 0.07f), deep = Skins.Of(Surface.Hide, new Color(0.13f, 0.13f, 0.16f), 5f, 0.05f), horn = Skins.Of(Surface.Sand, new Color(0.42f, 0.4f, 0.38f), 7f, 0.07f);
            Transform t = Smith.Node(f.transform, "Animal");
            f.Leg(t, -1f, -4f, -11f, 0, hide, deep, horn);
            f.Leg(t, 1f, 12f, 9f, 1, hide, deep, horn);
            f.Leg(t, -1f, 74f, 12f, 2, hide, deep, horn);
            f.Leg(t, 1f, 60f, -10f, 3, hide, deep, horn);

            // The trunk, over the way: slung between shoulder and haunch, its ribs showing through a hide gone slack.
            var trunk = new Sculpt();
            trunk.Tube(new[] { P(0f, 33f, -16f), P(0f, 35f, -6f), P(0f, 36f, 8f), P(0f, 34f, 26f), P(0f, 33.5f, 46f), P(0f, 35f, 64f), P(0f, 34f, 80f), P(0f, 31f, 92f) }, new[] { 6f, 11f, 13.4f, 12.8f, 12.2f, 12.8f, 10.5f, 4f }, 18, 1.15f);
            Forms.Put(t, "Trunk", trunk, hide);
            var ribs = new Sculpt();
            for (int k = 0; k < 11; k++)
            {
                float at = 6f + k * 4.6f, r = 12.9f - 0.5f * Mathf.Abs(k - 5) * 0.3f;
                for (int s = -1; s <= 1; s += 2)
                {
                    var p = new Vector3[7]; var w = new float[7];
                    for (int i = 0; i < 7; i++) { float a = Mathf.Lerp(0.25f, -1.32f, i / 6f); p[i] = P(s * Mathf.Cos(a) * r * 1.12f, 34f + Mathf.Sin(a) * r * 1.02f, at + i * 0.7f); w[i] = 0.95f - 0.1f * i; }
                    ribs.Tube(p, w, 6);
                }
            }
            for (int k = 0; k < 9; k++) ribs.Lump(P(0f, 47.5f + 1.4f * Mathf.Sin(k * 0.7f), k * 8.2f), P(1.5f, 3.4f - 0.2f * k, 2.4f), Quaternion.Euler(-14f, 0f, 0f), 0.1f, 8, 5);
            Forms.Put(t, "Ribs", ribs, deep);

            // The neck comes down and out to one side, the long head with it, its jaw hanging and its tusks frozen into the wall.
            var neck = new Sculpt();
            neck.Tube(new[] { P(0f, 35f, 84f), P(3f, 33f, 98f), P(10f, 26f, 110f), P(18f, 17f, 117f) }, new[] { 10f, 7.6f, 6f, 5.2f }, 14);
            for (int k = 0; k < 6; k++) neck.Lump(Vector3.Lerp(P(2f, 38f, 90f), P(17f, 23f, 114f), k / 5f), P(1.1f, 2.6f, 1.6f), Quaternion.Euler(20f, 0f, -20f), 0.1f, 7, 4);
            Forms.Put(t, "Neck", neck, hide);
            Transform head = Smith.Node(t, "Head", P(20f, 13.5f, 118f));
            head.localRotation = Quaternion.LookRotation(P(0.32f, -0.55f, -0.75f), P(0.1f, 1f, -0.3f));
            MeshKit.Child(head, "Skull", Foundry.Hull("giant skull", Rib(-4f, 7f, 7.4f, 2.4f), Rib(0f, 9f, 8.6f, 2.6f), Rib(4f, 7.4f, 6f, 1.9f), Rib(9f, 5f, 4f, 1.3f, -0.6f), Rib(13f, 3.6f, 2.6f, 0.9f, -1.2f), Rib(14f, 1.6f, 1f, 0.3f, -1.5f)), hide, Vector3.zero, Vector3.zero);
            MeshKit.Child(head, "Jaw", Foundry.Hull("giant jaw", Rib(-2f, 5.6f, 2f, 0.7f), Rib(4f, 4.8f, 1.8f, 0.6f), Rib(10f, 2.8f, 1.2f, 0.4f), Rib(11.4f, 1f, 0.5f, 0.1f)), deep, P(0f, -4.4f, 0f), P(17f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                MeshKit.Child(head, "Tusk", Foundry.Rod("giant tusk" + s, 9, 1f, 0f, P(s * 2.4f, -1.4f, 9.4f), P(s * 4.6f, -5f, 12f), P(s * 6.4f, -8f, 16f), P(s * 6.2f, -8.4f, 21f), P(s * 4.4f, -6.4f, 25f)), horn, Vector3.zero, Vector3.zero);
                MeshKit.Child(head, "Horn", Foundry.Rod("giant horn" + s, 9, 1.5f, 0.1f, P(s * 3f, 3f, -1f), P(s * 7.4f, 5.6f, -3f), P(s * 10f, 4f, -7f), P(s * 9.4f, 0.6f, -9f)), horn, Vector3.zero, Vector3.zero);
                MeshKit.Child(head, "Socket", MeshKit.Ico(1.5f, 2, 0.12f, 2), Look.Lit(new Color(0.03f, 0.035f, 0.05f)), P(s * 3.7f, 1.6f, 3.4f), Vector3.zero, 1f);
                MeshKit.Child(head, "Brow", Foundry.Rod("giant brow" + s, 6, 0.8f, 0.3f, P(s * 2.4f, 3.6f, 1.2f), P(s * 4.4f, 3.3f, 3.6f), P(s * 3.6f, 1.6f, 6.2f)), deep, Vector3.zero, Vector3.zero);
            }
            // The ice that has it: sheets against its flanks, and long hangers from everything it has let drip.
            var hung = new Sculpt();
            for (int k = 0; k < 34; k++)
            {
                float h = Forms.Hash(k, 3), a = Mathf.Lerp(-2.2f, -0.94f, Forms.Hash(k, 5)), at = -8f + 90f * Forms.Hash(k, 7), len = 1.4f + 4f * h * h;
                Vector3 p = P(Mathf.Cos(a) * 14.2f, 34f + Mathf.Sin(a) * 12.4f, at);
                hung.Tube(new[] { p + P(0f, 1f, 0f), p + P(0.1f, -len * 0.5f, 0f), p + P(0f, -len, 0f) }, new[] { 0.55f, 0.28f, 0f }, 5);
            }
            Forms.Put(t, "Hangers", hung, Floe.Blue);
            Kitbash.Join(t);
            f.Step(0f);
        }

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);

        /// <summary>One leg from the hip, past the knee, to a foot with four blunt toes: at is where along the way its foot is, stride how far
        /// the hip is in front of that. Its inner face stays clear of the ring; the outer half of it is in the wall.</summary>
        void Leg(Transform on, float s, float at, float stride, int n, Material hide, Material deep, Material horn)
        {
            float knee = n < 2 ? -1f : 1f;
            Vector3 hip = P(s * 12.5f, 32f, at + stride), k = P(s * 18.4f, 8f, at + stride * 0.4f + knee * -4f), ankle = P(s * 18f, -13f, at + knee * 1.5f), foot = P(s * 17.4f, -20f, at);
            var leg = new Sculpt();
            leg.Tube(new[] { hip, Vector3.Lerp(hip, k, 0.35f) + P(s * 1.6f, 0f, 0f), Vector3.Lerp(hip, k, 0.75f) + P(s * 0.8f, 0f, 0f), k, Vector3.Lerp(k, ankle, 0.3f), Vector3.Lerp(k, ankle, 0.7f), ankle, foot }, new[] { 6.4f, 6f, 4.6f, 4.3f, 3.9f, 3.2f, 3.3f, 4.1f }, 14);
            Forms.Put(on, "Leg", leg, hide);
            var fold = new Sculpt();
            fold.Lump(k + P(-s * 0.8f, 0.4f, -3.1f), P(2.7f, 3.4f, 1.7f), Quaternion.identity, 0.12f, 9, 6);       // the cap of the knee
            for (int i = 0; i < 5; i++)
            {
                float u = 0.16f + 0.17f * i;
                Vector3 c = Vector3.Lerp(k, ankle, u);
                float r = Mathf.Lerp(4.2f, 3.3f, u);
                var p = new Vector3[7]; var w = new float[7];
                for (int j = 0; j < 7; j++) { float a = -Mathf.PI * 0.5f + (j - 3f) * 0.5f; p[j] = c + P(Mathf.Cos(a) * r, 0.35f * Mathf.Abs(j - 3f), Mathf.Sin(a) * r); w[j] = 0.42f - 0.09f * Mathf.Abs(j - 3f); }
                fold.Tube(p, w, 5);
            }
            // Cords down the back of the thigh.
            for (int i = -1; i <= 1; i++) fold.Tube(new[] { hip + P(i * 2.2f, -5f, -4.6f), Vector3.Lerp(hip, k, 0.6f) + P(s * 0.8f + i * 1.6f, 0f, -4.4f), k + P(i * 0.8f, 2.6f, -3.4f) }, new[] { 0.9f, 1.1f, 0.3f }, 6);
            Forms.Put(on, "Folds", fold, deep);
            var toes = new Sculpt();
            for (int i = 0; i < 4; i++) { float a = -Mathf.PI * 0.5f + (i - 1.5f) * 0.62f; toes.Lump(foot + P(Mathf.Cos(a) * 4f, -0.8f, Mathf.Sin(a) * 4.2f), P(1.5f, 1.7f, 1.9f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg - 90f, 0f), 0.06f, 9, 5); }
            Forms.Put(on, "Toes", toes, horn);
            // Slabs of the wall still holding it, on the outside, and snow heaped on the foot.
            for (int i = 0; i < 5; i++) MeshKit.Child(on, "Slab", Stones.Mesh(4.4f, 1, 0.34f, i + n), i % 2 == 0 ? Floe.Blue : Floe.Dark, P(s * (22.6f + i % 2), 24f - i * 10.5f, at + stride * (0.7f - 0.2f * i) + 3f * Mathf.Sin(i * 2f)), P(i * 47f, i * 71f, 0f));
            MeshKit.Child(on, "Drift", MeshKit.Ico(4.8f, 1, 0.16f, n), Floe.Snow, foot + P(s * 2.4f, -2.6f, 1f), Vector3.zero);
        }

        protected override void Step(float dt)
        {
            if (dt > 0f && z > 150f && z - Rail * dt <= 150f) AudioHub.I.Play(Sfx.BigBoom, 0.3f, 0.35f);
            z -= Rail * dt;
            float slow = Mathf.Clamp01((70f - z) / 40f) * Mathf.Clamp01((z + 96f) / 26f);
            if (Railscape.I != null) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.62f, slow);
            transform.localPosition = Vector3.Lerp(Bend(Mathf.Max(0f, z)), Bend(Mathf.Clamp(z + 40f, 0f, 200f)), 0.4f) + new Vector3(0f, 0f, z);
            if (z < -150f || Ending) Destroy(gameObject);
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; Brine.Release(gameObject); }
    }

    // ================================================================ 43: the avalanche

    /// <summary>
    /// Boulders of ice that overtake you: a mark lies on the ring where each will come by, then it goes past the camera, down through the ring
    /// at your side and on up the tunnel, thrown snow behind it, until the haze has it. Ahead of you they can be shot to pieces.
    /// </summary>
    public sealed class SlideBoulders : Hazard
    {
        sealed class One { public float At, Angle, Size, Out; public int Hp = 7; public bool Told, Gone, Passed; public Transform T, Spin; public MeshRenderer Mark; }

        const float Pace = 19f, Warned = 1.25f, Start = -30f, End = 132f, Radius = 1.75f;
        readonly List<One> all = new List<One>();
        readonly Transform[] kinds = new Transform[4];
        float clock;

        public static SlideBoulders Create(Game g, float every, string[] rows)
        {
            var go = new GameObject("Slide Boulders");
            go.transform.SetParent(g.HazardRoot, false);
            var s = go.AddComponent<SlideBoulders>();
            for (int i = 0; i < rows.Length; i++)
                foreach (string hour in rows[i].Split(' '))
                    s.all.Add(new One { At = 2.2f + i * every + 0.07f * (int.Parse(hour) % 3), Angle = (3f - int.Parse(hour)) * Mathf.PI / 6f, Size = Radius * (0.9f + 0.1f * Forms.Hash(i, hour.Length + hour[0])) });
            Transform shop = Smith.Node(go.transform, "Shop");
            shop.gameObject.SetActive(false);
            for (int k = 0; k < 4; k++) s.kinds[k] = Floe.Boulder(shop, k);
            return s;
        }

        /// <summary>How far on it is, so long after (or before) it is level with you: faster as the slope takes it.</summary>
        static float ZAt(float t) => t < 0f ? Pace * t : Pace * t + 2.4f * t * t;
        /// <summary>It comes down off the slope above into the lane, runs along it, and bears away outward up ahead.</summary>
        static float OutAt(float z) => z < 0f ? 8f + 0.014f * z * z : 8f + 7f * Tunnel.EaseInOut((z - 9f) / 60f);

        public override void Tick(float dt, Game game)
        {
            clock += dt;
            bool any = false;
            PlayerShip ship = game.Player;
            foreach (One b in all)
            {
                if (b.Gone) continue;
                any = true;
                float t = clock - b.At;
                if (t < -Warned) continue;
                if (!b.Told)
                {
                    b.Told = true;
                    AudioHub.I.Play(Sfx.Warning, 0.22f, 0.75f);
                    b.Mark = MeshKit.Child(transform, "Mark", MeshKit.Arc(0.95f, 1.05f, -0.2f, 0.4f, 6, 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, b.Angle * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>();
                }
                if (b.Mark != null) { if (t > -0.1f) { Destroy(b.Mark.gameObject); b.Mark = null; } else b.Mark.enabled = Mathf.Repeat(clock * 7f, 1f) < 0.62f; }
                float z = ZAt(t);
                if (z < Start) continue;
                if (b.T == null)
                {
                    b.T = Smith.Node(transform, "Boulder");
                    b.Spin = Instantiate(kinds[all.IndexOf(b) % 4], b.T, false);
                    b.Spin.localScale = Vector3.one * b.Size;
                }
                float r = OutAt(z);
                Vector3 at = Brine.At(b.Angle, r, z) + Brine.Bend(z) * Tunnel.EaseInOut(z / 24f);
                b.T.localPosition = at;
                b.T.localRotation = Quaternion.Euler(0f, 0f, b.Angle * Mathf.Rad2Deg + 90f);
                b.Spin.localRotation = Quaternion.Euler(t * 330f, 20f * Mathf.Sin(b.At * 9f), 0f);
                if (z > -14f && z < 75f && Random.value < dt * 26f) Effects.I.Sparkle(b.T.position + b.T.up * -b.Size * 0.8f + Vector3.back * b.Size, Floe.Powder, 2, 1.7f);
                if (!b.Passed && z > -b.Size) { b.Passed = true; AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.5f); Juice.I.Shake(0.16f); }
                if (ship.Alive && Mathf.Abs(z - ship.Position.z) < b.Size + 0.6f && Vector2.Distance(ship.Position, at) < b.Size * 0.95f + HullHalf) game.PlayerCrash();
                if (z > End) { b.Gone = true; Destroy(b.T.gameObject); if (ship.Alive) game.AddScore(40, ship.Position); }
            }
            if (!any) Remove();
        }

        public override bool Threatens(float angle, float within)
        {
            foreach (One b in all)
            {
                float t = b.At - clock;       // until it is level with you
                if (b.Gone || t < -0.16f || t > within + 0.16f) continue;
                if (Mathf.Abs(Tunnel.Delta(b.Angle, angle)) < (b.Size + 1.35f) / Tunnel.RingRadius) return true;
            }
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (One o in all)
            {
                if (o.Gone || o.T == null) continue;
                Vector3 at = o.T.localPosition;
                if (at.z < 3f || at.z < prevZ - 0.8f || at.z > zz + 0.8f || Vector2.Distance(at, b) > o.Size) continue;
                if ((o.Hp -= damage) > 0) { Vfx.I.Impact(b, false); return true; }
                o.Gone = true;
                Effects.I.Debris(at, Floe.Powder, 14, 2.2f);
                Effects.I.Sparkle(at, Floe.Powder, 22, 4f);
                AudioHub.I.Play(Sfx.Ice, 0.6f, 1.1f);
                game.AddScore(150, at);
                Destroy(o.T.gameObject);
                return true;
            }
            return false;
        }

        void OnDestroy() => Brine.Release(gameObject);
    }

    /// <summary>The slide itself, for as long as the stage lasts: ice of every size bounding down the slope outside the way and past you, over a run of blown snow.</summary>
    public sealed class SlideFront : StageScene
    {
        const int Count = 22;
        sealed class Lump { public Transform T; public float X, Z, Size, Pace, Beat; }
        readonly Lump[] lumps = new Lump[Count];
        Specks powder;

        public static void Create(Game g)
        {
            var s = Begin<SlideFront>(g, "Slide");
            s.powder = new Specks(s.transform, 260, new[] { new Color(0.8f, 0.88f, 1f), new Color(1f, 0.82f, 0.7f) }, 9f, 26f, 0.07f, 0.24f, 0.42f);
            var kinds = new Transform[4];
            for (int k = 0; k < 4; k++) kinds[k] = Floe.Boulder(s.transform, k);
            for (int i = 0; i < Count; i++)
            {
                var l = s.lumps[i] = new Lump { T = i < 4 ? kinds[i] : Instantiate(kinds[i % 4], s.transform, false) };
                s.Send(l, i);
                l.Z = -30f + i * 160f / Count;
            }
        }

        void Send(Lump l, int i)
        {
            l.X = (Random.value < 0.6f ? -1f : 1f) * Random.Range(17f, 44f);
            l.Z = -32f; l.Size = Random.Range(0.9f, 3.4f); l.Pace = Random.Range(17f, 34f); l.Beat = Random.Range(0f, 6f);
            l.T.localScale = Vector3.one * l.Size;
        }

        /// <summary>The slope's own lie (see the place), so that what bounds down it lands on it.</summary>
        internal static float Lie(float x) => -20.5f + (x < 0f ? 0.0075f * x * x / (1f - 0.006f * x) : -0.004f * x * x);

        protected override void Step(float dt)
        {
            powder.Tick(dt, Ending ? Rail * 0.5f : Rail * 0.75f, Age, 1f, null);
            for (int i = 0; i < Count; i++)
            {
                Lump l = lumps[i];
                l.Z += l.Pace * dt;
                if (l.Z > 146f) { if (Ending) { l.T.gameObject.SetActive(false); continue; } Send(l, i); }
                float hop = Mathf.Abs(Mathf.Sin(Age * (4.4f - 0.7f * l.Size) + l.Beat)), y = Lie(l.X) + l.Size * 0.7f + hop * (4.2f - 0.6f * l.Size);
                l.T.localPosition = Bend(Mathf.Max(0f, l.Z)) + new Vector3(l.X, y, l.Z);
                l.T.localRotation = Quaternion.Euler(Age * 60f * l.Pace / (3f * l.Size), l.Beat * 40f, 0f);
                if (hop < 0.12f && l.Z > -10f && l.Z < 90f && Random.value < dt * 14f) Effects.I.Sparkle(l.T.position, Floe.Powder, 4, l.Size);
            }
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }

    /// <summary>
    /// Six evacuation crawlers in line down the route markers, flat out on their tracks with the slide behind them. You come up on them from
    /// astern; as you go over, each flashes its lamps at you, one after another down the line.
    /// </summary>
    public sealed class CrawlerConvoy : StageScene
    {
        const int Count = 6;
        const float Pace = 17f;        // how much faster than they are you go
        sealed class Crawler { public Transform T, Cab, Box; public readonly List<Transform> Lamps = new List<Transform>(); public float X, Z, Beat; }
        readonly Crawler[] line = new Crawler[Count];

        public static void Create(Game g)
        {
            var c = Begin<CrawlerConvoy>(g, "Convoy");
            for (int i = 0; i < Count; i++) c.line[i] = c.Build(i);
            c.Step(0f);
        }

        Crawler Build(int i)
        {
            var c = new Crawler { X = -13.4f - 1.5f * (i % 2) + 0.6f * Mathf.Sin(i * 2f), Z = 152f + i * 13f, Beat = i * 1.7f };
            Transform t = c.T = Smith.Node(transform, "Crawler");
            Color coat = i % 3 == 1 ? new Color(0.95f, 0.45f, 0.16f) : i % 3 == 2 ? new Color(0.72f, 0.74f, 0.76f) : new Color(0.9f, 0.62f, 0.2f), dark = new Color(0.34f, 0.35f, 0.38f);
            Material rubber = Skins.Of(Surface.Plate, new Color(0.08f, 0.085f, 0.1f), 1.2f, 0.03f), rooms = Skins.Of(Surface.Windows, new Color(0.3f, 0.22f, 0.16f), 3.2f, 0.08f, new Color(1.5f, 1f, 0.5f));
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            Kitbash.Job Of(string part, Color tint) => Kitbash.Of(part).Paint(Livery.Grey, tint, 0f);
            // Four track units under a long chassis.
            for (int s = -1; s <= 1; s += 2)
                for (int k = -1; k <= 1; k += 2)
                {
                    Of("HyperFalcon_Tracks", dark).Fill(1.1f, 1.5f, 3.2f).Put(t, V(s * 1.7f, 0.75f, k * 2.6f));
                    for (int w = 0; w < 3; w++) MeshKit.Child(t, "Wheel", Foundry.Lathe("crawler wheel", 10, new Vector2(-0.16f, 0f), new Vector2(-0.16f, 0.42f), new Vector2(0f, 0.5f), new Vector2(0.16f, 0.42f), new Vector2(0.16f, 0f)), rubber, V(s * 2.3f, 0.55f, k * 2.6f + (w - 1)), V(0f, 90f, 0f));
                }
            Of("GalacticLeopard_Parts_Fender", dark).Fill(2.6f, 0.7f, 8.6f).Put(t, V(0f, 1.4f, 0f));
            c.Cab = Smith.Node(t, "Cab", V(0f, 1.8f, 2.7f));
            Of("GalacticLeopard_Parts_Cockpit", coat).Fill(3f, 2.1f, 2.6f).Put(c.Cab, V(0f, 1f, 0.3f), V(0f, 180f, 0f));
            MeshKit.Child(c.Cab, "Windows", MeshKit.Box(V(2.7f, 0.5f, 0.1f)), Look.Glow(new Color(1f, 0.75f, 0.4f), 0.9f), V(0f, 1.35f, -1.05f), Vector3.zero);
            MeshKit.Child(c.Cab, "Beacon", MeshKit.Octa(0.16f, 0.24f, 0.16f), Look.Glow(new Color(1f, 0.5f, 0.1f), 2.4f), V(0.7f, 2.3f, 0f), Vector3.zero);
            c.Box = Smith.Node(t, "Cabin", V(0f, 1.8f, -1.8f));
            Of("GalacticLeopard_Parts_Cargo", coat).Fill(3.2f, 2.6f, 5.2f).Put(c.Box, V(0f, 1.35f, 0f));
            MeshKit.Child(c.Box, "Rooms", MeshKit.Box(V(3.3f, 0.7f, 4.2f)), rooms, V(0f, 1.7f, 0f), Vector3.zero);
            for (int k = 0; k < 4; k++) Of(k % 2 == 0 ? "Hangars_Corner" : "Storage_Tank", dark).Fit(1.3f).Put(c.Box, V(-0.9f + 0.6f * k, 2.9f, -1.6f + k), V(0f, k * 40f, 0f));
            for (int s = -1; s <= 1; s += 2) MeshKit.Child(c.Box, "Tail Lamp", MeshKit.Box(V(0.34f, 0.2f, 0.1f)), Look.Glow(new Color(1f, 0.12f, 0.06f), 2.2f), V(s * 1.3f, 0.5f, -2.66f), Vector3.zero);
            Kitbash.Join(c.Cab); Kitbash.Join(c.Box); Kitbash.Join(t, c.Cab, c.Box);
            // Headlamps: a soft glare at each, and the light lying on the snow in front.
            for (int s = -1; s <= 1; s += 2)
            {
                Transform l = Lastlight.Glow(c.Cab, V(s * 1.1f, 0.4f, 1.9f), new Color(1f, 0.93f, 0.78f), 3.4f, 1.3f);
                c.Lamps.Add(l);
            }
            Transform pool = Lastlight.Glow(t, V(0f, 0.3f, 9f), new Color(1f, 0.9f, 0.7f), 12f, 0.4f);
            pool.localRotation = Quaternion.Euler(78f, 0f, 0f);
            c.Lamps.Add(pool);
            t.localScale = Vector3.one * 1.45f;
            return c;
        }

        protected override void Step(float dt)
        {
            bool any = false;
            foreach (Crawler c in line)
            {
                c.Z -= Pace * dt * (c.Z > 60f ? 1.7f : 1f);
                if (c.Z < -34f) { if (c.T.gameObject.activeSelf) c.T.gameObject.SetActive(false); continue; }
                any = true;
                float t = Age + c.Beat, bump = Mathf.Abs(Mathf.Sin(t * 5.3f)) * 0.16f + 0.1f * Mathf.Sin(t * 3.1f);
                Vector3 here = Bend(Mathf.Max(0f, c.Z)), next = Bend(Mathf.Max(0f, c.Z) + 8f);
                float weave = 0.7f * Mathf.Sin(t * 0.8f);
                c.T.localPosition = here + new Vector3(c.X + weave, SlideFront.Lie(c.X) + 0.7f + bump, c.Z);
                c.T.localRotation = Quaternion.LookRotation(next - here + new Vector3(0.45f * Mathf.Cos(t * 0.8f), 0f, 8f)) * Quaternion.Euler(2.4f * Mathf.Sin(t * 5.3f), 0f, 2f * Mathf.Sin(t * 3.7f));
                c.Cab.localRotation = Quaternion.Euler(1.8f * Mathf.Sin(t * 6.1f + 1f), 0f, 0f);
                c.Box.localRotation = Quaternion.Euler(1.4f * Mathf.Sin(t * 5.3f - 0.8f), 0f, 1.6f * Mathf.Sin(t * 3.7f - 0.7f));
                // Two quick flashes and a long one as you come level.
                float near = 26f - c.Z;
                bool on = near < 0f || near > 26f || !(near % 6f < 2.2f);
                float bright = near > 0f && near < 26f && on ? 1.7f : 1f;
                foreach (Transform l in c.Lamps) { if (l.gameObject.activeSelf != on) l.gameObject.SetActive(on); }
                for (int k = 0; k < 2; k++) c.Lamps[k].localScale = Vector3.one * 3.4f * bright;
                if (c.Z < 100f && Random.value < dt * 20f) Effects.I.Sparkle(c.T.TransformPoint(new Vector3(Random.value < 0.5f ? -1.7f : 1.7f, 0.2f, -4.4f)), Floe.Powder, 3, 2f);
            }
            if (!any || (Ending && Age > 6f)) Destroy(gameObject);
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }

    // ================================================================ 45: the glass desert

    /// <summary>
    /// Dust devils and glass. A devil stands from the ground to the top of the sky and walks across the way at its own pace, a funnel of whirling
    /// sand and splinters; a wave of glass comes up out of the desert over the lower half, stands, and goes down again behind you.
    /// </summary>
    public sealed class DustDevils : Works9
    {
        sealed class Thing { public bool Devil; public float At, Way, Turn; public Transform T, Torn; public Tornado Wind; }
        const float Rising = 2.1f, Low = -21f;
        protected override float Deep => 2.2f;

        public static DustDevils Create(Game g, float every, string[] rows)
        {
            var d = Begin<DustDevils>(g, "Dust Devils");
            d.Lay(every, rows.Length, i => Array.ConvertAll(rows[i].Split(' '), one =>
            {
                string[] w = one.Split(',');
                return w[0] == "D" ? new Thing { Devil = true, At = int.Parse(w[1]), Way = int.Parse(w[2]) } : new Thing { At = int.Parse(w[1]), Turn = int.Parse(w[2]) * Mathf.Deg2Rad };
            }));
            foreach (string s in new[] { "V0", "G0", "G1" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        static Material SandSkin(float k) => Skins.Of(Surface.Sand, new Color(0.62f, 0.43f, 0.26f) * k, 5f, 0.1f);
        static Material GlassSkin(bool deep) => Skins.Of(Surface.Ice, deep ? new Color(0.09f, 0.24f, 0.27f) : new Color(0.2f, 0.46f, 0.5f), 7f, 0.16f);

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            int v = key[1] - '0';
            if (key[0] == 'V')
            {
                // What it has picked up, going round in it.
                for (int k = 0; k < 26; k++)
                {
                    float h = Forms.Hash(k, v + 81), y = Mathf.Lerp(-17f, 20f, Forms.Hash(k, v + 85)), a = k * 2.4f, r = Tornado.Wide(y) * (0.8f + 0.25f * h);
                    MeshKit.Child(t, "Splinter", k % 3 == 0 ? Stones.Mesh(0.2f, 1, 0.3f, k % 5) : MeshKit.Octa(0.07f, 0.32f, 0.1f), k % 3 == 0 ? SandSkin(0.5f) : GlassSkin(k % 2 == 0), new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector3(h * 180f, a * 50f, 40f));
                }
                return;
            }
            // A wave of glass, its lip at y = 0 and all the rest of it below: a face that hollows toward you, layered, breaking up along its lip.
            for (int face = 0; face < 2; face++)
                MeshKit.Child(t, "Wave", Foundry.Sheet($"desert wave{v}{face}", 40, 9, (u, w) =>
                {
                    float x = Mathf.Lerp(-27f, 27f, u), lip = -0.24f - 0.22f * Mathf.Sin(u * 31f + v * 2f) - 0.2f * Mathf.Sin(u * 67f + v), y = Mathf.Lerp(lip, -24f, w * w);
                    float hollow = Mathf.Sin(Mathf.Clamp01(w * 1.2f) * Mathf.PI) * 1.8f;
                    return new Vector3(x, y, face == 0 ? -1.3f + hollow + w * -1.4f + 0.3f * Mathf.Sin(u * 24f + w * 4f) : 0.2f + 6f * w + 0.4f * Mathf.Sin(u * 19f));
                }, (u, w) => 0.28f), GlassSkin(face == 1), Vector3.zero, Vector3.zero);
            for (int k = 0; k < 34; k++)
            {
                float h = Forms.Hash(k, v + 91), x = -25f + 50f * (k + h) / 34f;
                MeshKit.Child(t, "Shard", Foundry.Hull("wave shard" + k % 4, new Foundry.Rib(0f, 0.9f, 0.5f, 0.14f), new Foundry.Rib(1f + 0.2f * (k % 4), 0.5f, 0.3f, 0.08f), new Foundry.Rib(1.7f + 0.3f * (k % 4), 0.05f, 0.04f, 0.01f)), GlassSkin(k % 3 == 0), new Vector3(x, -2.9f - 0.3f * (k % 4), -1f + 0.8f * h), new Vector3(-90f + 16f * (h - 0.5f), 0f, 24f * (h - 0.5f)));
            }
            for (int k = 0; k < 12; k++) MeshKit.Child(t, "Sand", MeshKit.Ico(1.6f, 1, 0.2f, k % 5), SandSkin(0.7f), new Vector3(-24f + 4.4f * k, -11f - 2f * Forms.Hash(k, 95), -3f), Vector3.zero);
        });

        protected override void Build(Row r)
        {
            foreach (Thing s in (Thing[])r.Own)
            {
                Transform hub = Smith.Node(r.T, "Hub");
                if (!s.Devil) hub.localRotation = Quaternion.Euler(0f, 0f, s.Turn * Mathf.Rad2Deg);
                s.T = Smith.Node(hub, "At");
                if (!s.Devil) { Part("G" + r.N % 2, s.T); continue; }
                s.Wind = Tornado.Create(s.T, new Color(0.78f, 0.56f, 0.34f), new Color(0.13f, 0.085f, 0.06f), r.N * 2.3f + s.At);
                s.Torn = Part("V0", s.T);
            }
        }

        static float Height(Thing s, float t) => t > Rising ? -20f : Mathf.Lerp(s.At, -20f, Mathf.Pow(Mathf.Clamp01(t / Rising), 1.6f)) - (t < 0f ? t * t * 9f : 0f);

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            foreach (Thing s in (Thing[])r.Own)
            {
                if (!s.Devil)
                {
                    s.T.localPosition = new Vector3(0f, Height(s, t), 0f);
                    if (t > 0.2f && t < Rising && Random.value < dt * 26f) Effects.I.Sparkle(s.T.TransformPoint(new Vector3(Random.Range(-13f, 13f), -0.6f, -1.6f)), new Color(0.75f, 0.95f, 1f), 2, 1.2f);
                    if (r.Way == 0 && t < Rising) { r.Way = 1; AudioHub.I.Play(Sfx.Ice, 0.45f, 0.5f); }
                    continue;
                }
                s.T.localPosition = new Vector3(s.At - s.Way * Mathf.Clamp(t, -1f, 4.4f), 0f, 0f);
                // It leans back from where it is going, its head trailing after its foot.
                s.T.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan(s.Way * 0.02f) * Mathf.Rad2Deg);
                s.Wind.Tick(dt, Mathf.Clamp01((132f - z) / 40f), z);         // nothing hides it far off, so it gathers as it comes
                s.Torn.localRotation = Quaternion.Euler(0f, Clock * 430f, 0f);
                if (z > 2f && z < 95f && Random.value < dt * 22f) Effects.I.Sparkle(s.T.TransformPoint(new Vector3(Random.Range(-2f, 2f), Random.Range(-18f, -12f), -1f)), new Color(0.85f, 0.65f, 0.42f), 3, 2.4f);
            }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            float t = r.Rise - later;
            foreach (Thing s in (Thing[])r.Own)
            {
                if (!s.Devil) { if (Lastlight.Turned(p, -s.Turn).y < Height(s, t) + hull) return true; continue; }
                Vector2 q = Lastlight.Turned(p - new Vector2(s.At - s.Way * Mathf.Clamp(t, -1f, 4.4f), 0f), -Mathf.Atan(s.Way * 0.02f));
                if (Mathf.Abs(q.x - s.Wind.Sway(q.y, later)) < Tornado.Wide(q.y) * 0.95f + hull) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// The avenue (stage 45): a street of dead towers under a street of dunes. The wind gets in at the near end and the sand runs off them one
    /// pair after another, away from you to the far end; and before you are through it is coming back.
    /// </summary>
    public sealed class StrippedAvenue : StageScene
    {
        const int Pairs = 15;
        const float Every = 15f;
        readonly Transform[] cover = new Transform[Pairs * 2];
        readonly float[] deep = new float[Pairs * 2];
        float z = 150f;

        public static void Create(Game g)
        {
            var a = Begin<StrippedAvenue>(g, "Stripped Avenue");
            Material sand = Skins.Of(Surface.Sand, new Color(0.5f, 0.36f, 0.24f), 9f, 0.1f), wall = Skins.Of(Surface.Sand, new Color(0.34f, 0.27f, 0.23f), 6f, 0.06f), dark = Skins.Of(Surface.Windows, new Color(0.24f, 0.19f, 0.17f), 7f, 0.04f, new Color(0.03f, 0.04f, 0.06f)), iron = Skins.Of(Surface.Plate, new Color(0.16f, 0.13f, 0.12f), 2f, 0.04f);
            Foundry.Rib Rib(float y, float w, float d) => new Foundry.Rib(y, w, d, 0.5f);
            for (int i = 0; i < Pairs * 2; i++)
            {
                int row = i / 2, v = i % 5;
                float s = i % 2 * 2 - 1, h = Forms.Hash(i, 101), tall = 30f + 16f * h, wide = 9f + 3f * Forms.Hash(i, 103);
                Transform t = Smith.Node(a.transform, "Tower", new Vector3(s * (21.5f + 5f * h), -23f, row * Every + 4f * h));
                t.localRotation = Quaternion.Euler(3f * (h - 0.5f), 8f * (h - 0.5f), s * -4f * h);
                // Stepped back twice on the way up, and broken off at the top.
                MeshKit.Child(t, "Shaft", Foundry.Hull($"avenue shaft{i}", Rib(0f, wide, wide), Rib(tall * 0.52f, wide, wide), Rib(tall * 0.525f, wide * 0.8f, wide * 0.84f), Rib(tall * 0.8f, wide * 0.8f, wide * 0.84f), Rib(tall * 0.805f, wide * 0.55f, wide * 0.6f), Rib(tall, wide * 0.5f, wide * 0.55f)), dark, Vector3.zero, new Vector3(-90f, 0f, 0f));
                for (int k = 0; k < 3; k++) MeshKit.Child(t, "Cornice", MeshKit.Box(new Vector3(1f, 0.05f, 1f)), wall, new Vector3(0f, tall * new[] { 0.52f, 0.8f, 0.26f }[k], 0f), Vector3.zero).transform.localScale = new Vector3(wide * (k == 1 ? 0.9f : 1.1f), 16f, wide * (k == 1 ? 0.94f : 1.1f));
                for (int c = 0; c < 4; c++) MeshKit.Child(t, "Pier", MeshKit.Box(new Vector3(0.9f, 1f, 0.9f)), wall, new Vector3((c % 2 * 2 - 1) * wide * 0.5f, tall * 0.26f, (c / 2 * 2 - 1) * wide * 0.5f), Vector3.zero).transform.localScale = new Vector3(1f, tall * 0.52f, 1f);
                for (int k = 0; k < 5; k++) MeshKit.Child(t, "Bar", Foundry.Rod("avenue bar" + k, 4, 0.16f, 0.05f, Vector3.zero, new Vector3(0.2f, 1.6f, 0f), new Vector3(0.7f * (k % 2 * 2 - 1), 2.7f, 0.3f)), iron, new Vector3((k - 2) * wide * 0.1f, tall - 0.3f, (k % 3 - 1) * wide * 0.18f), Vector3.zero);
                if (v == 1) MeshKit.Child(t, "Bridge", Lastlight.Lattice(10f, 1.6f, 0.24f, 6), iron, new Vector3(s * -wide * 0.5f, tall * 0.44f, 0f), new Vector3(0f, s > 0f ? 180f : 0f, -14f));
                Kitbash.Join(t);
                Transform d = a.cover[i] = Smith.Node(a.transform, "Cover", new Vector3(s * (27f + 5f * h), 0f, row * Every + 4f * h));
                a.deep[i] = tall;
                MeshKit.Child(d, "Dune", MeshKit.Ico(1f, 3, 0.05f, v), sand, Vector3.zero, new Vector3(0f, 40f * v, 0f)).transform.localScale = new Vector3(wide * 1.15f, tall * 1.35f, wide * 1.3f);
                MeshKit.Child(d, "Flank", MeshKit.Ico(1f, 3, 0.05f, v + 1), sand, new Vector3(s * -1.5f, -tall * 0.1f, 6f), Vector3.zero).transform.localScale = new Vector3(wide * 1.05f, tall * 0.72f, wide * 1.2f);
            }
            a.Step(0f);
        }

        protected override void Step(float dt)
        {
            z -= Rail * dt;
            float slow = Mathf.Clamp01((90f - z) / 40f) * Mathf.Clamp01((z + 170f) / 40f);
            if (Railscape.I != null) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.66f, slow);
            transform.localPosition = Bend(Mathf.Max(0f, z)) + new Vector3(0f, 0f, z);
            // The wind's edge goes down the street faster than you do, and later comes back up it.
            float open = -60f + 58f * Mathf.Max(0f, Age - 1.6f), shut = 330f - 62f * Mathf.Max(0f, Age - 5.4f);
            for (int i = 0; i < cover.Length; i++)
            {
                Vector3 at = cover[i].localPosition;
                float bare = Mathf.Clamp01((open - at.z) / 46f) * Mathf.Clamp01((shut - at.z) / 60f), e = Tunnel.EaseInOut(bare);
                cover[i].localPosition = new Vector3(at.x, -23f - e * deep[i] * 1.32f, at.z);
                float far = z + at.z;
                if (bare > 0.02f && bare < 0.98f && far > 4f && far < 110f && Random.value < dt * 16f)
                    Effects.I.Sparkle(transform.TransformPoint(new Vector3(at.x - Mathf.Sign(at.x) * 9f, -23f + (1f - e) * deep[i] * 0.8f, at.z - 5f)), new Color(0.9f, 0.68f, 0.42f), 6, 4f);
            }
            if (z < -Pairs * Every - 30f || Ending) Destroy(gameObject);
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; Brine.Release(gameObject); }
    }

    // ================================================================ 44: the river of stone

    /// <summary>
    /// Arches the river left standing, wall to wall, some low and some high; and between them the boulders the hot air carries, coming up out of the
    /// canyon past you, slowly turning, burning underneath. A boulder can be shot to pieces; an arch can't.
    /// </summary>
    public sealed class LavaArches : Works9
    {
        sealed class Thing { public bool Boulder; public float X, Y, Turn, Size; public int Hp = 12; public Transform T; }
        const float Lift = 7f, Thick = 1.25f;
        static readonly Color Fire = new Color(1f, 0.42f, 0.1f);
        protected override float Deep => 2.1f;

        public static LavaArches Create(Game g, float every, string[] rows)
        {
            var d = Begin<LavaArches>(g, "Lava Arches");
            d.Lay(every, rows.Length, i => Array.ConvertAll(rows[i].Split(' '), one =>
            {
                string[] w = one.Split(',');
                int a = int.Parse(w[1]), b = int.Parse(w[2]);
                return w[0] == "B" ? new Thing { Boulder = true, X = a, Y = b, Size = 1.75f + 0.25f * Forms.Hash(i, a + 20) } : new Thing { Y = a, Turn = b * Mathf.Deg2Rad };
            }));
            foreach (string s in new[] { "A0", "A1", "A2", "B0", "B1", "B2" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        static Material Rock(int k) => Skins.Of(Surface.Rock, k == 0 ? new Color(0.4f, 0.2f, 0.15f) : k == 1 ? new Color(0.27f, 0.14f, 0.12f) : new Color(0.5f, 0.28f, 0.19f), 7f, 0.07f);
        static Material Ember => Skins.Of(Surface.Molten, new Color(0.2f, 0.07f, 0.045f), 3f, 0.3f, new Color(1.6f, 0.5f, 0.1f));

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            int v = key[1] - '0';
            if (key[0] == 'B')
            {
                MeshKit.Child(t, "Rock", Stones.Mesh(0.95f, 1, 0.24f, v), Rock(1), Vector3.zero, Vector3.zero);
                for (int k = 0; k < 6; k++) { Vector3 way = Quaternion.Euler(k * 71f + v * 20f, k * 109f, 0f) * Vector3.forward; MeshKit.Child(t, "Lump", Stones.Mesh(0.44f, 1, 0.3f, k), k % 3 == 0 ? Ember : Rock(k % 2 * 2), way * 0.6f, new Vector3(k * 40f, k * 60f, 0f)); }
                return;
            }
            // The span is worn thin in the middle and grows as it goes back into the walls, in beds of red and brown.
            const int n = 23;
            for (int bed = 0; bed < 3; bed++)
            {
                var ribs = new Foundry.Rib[n];
                for (int i = 0; i < n; i++)
                {
                    float x = -23f + 46f * i / (n - 1f), far = Mathf.Max(0f, Mathf.Abs(x) - 9f), h = Forms.Hash(i + v * 30, bed + 111), high = 0.78f + far * 0.42f;
                    ribs[i] = new Foundry.Rib(x, (bed == 1 ? 3f : 3.5f) + 0.9f * h + far * 0.28f, high * (1.02f + 0.12f * h), 0.24f + 0.1f * h, (bed - 1) * high * 0.86f - far * far * 0.045f);
                }
                MeshKit.Child(t, "Bed", Foundry.Hull($"river arch{v}{bed}", ribs), Rock(bed), Vector3.zero, new Vector3(0f, 90f, 0f));
            }
            for (int k = 0; k < 9; k++) { float x = -9f + 2.2f * k, h = Forms.Hash(k, v + 121); MeshKit.Child(t, "Loose", Stones.Mesh(0.42f + 0.2f * h, 1, 0.3f, k % 5), Rock(k % 3), new Vector3(x, 0.86f, 0.9f * (h - 0.5f)), new Vector3(k * 40f, k * 70f, 0f)); }
            for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 5; k++) MeshKit.Child(t, "Buttress", Stones.Mesh(2.4f + 0.4f * k, 1, 0.26f, k + v), Rock((k + v) % 3), new Vector3(e * (15.5f + 1.7f * k), -4f - 3.4f * k, 0.6f * (k % 2)), new Vector3(k * 30f, k * 50f, 0f));
        });

        protected override void Build(Row r)
        {
            foreach (Thing s in (Thing[])r.Own)
            {
                Transform hub = Smith.Node(r.T, "Hub");
                hub.localRotation = Quaternion.Euler(0f, 0f, s.Turn * Mathf.Rad2Deg);
                s.T = Smith.Node(hub, "At", new Vector3(0f, s.Y, 0f));
                Transform body = Part((s.Boulder ? "B" : "A") + r.N % 3, s.T);
                if (!s.Boulder) continue;
                body.localScale = Vector3.one * s.Size;
                Lastlight.Glow(hub, new Vector3(s.X, s.Y - 1f, 0.4f), Fire, 7f, 0.35f).SetParent(s.T, true);
            }
        }

        static float Up(Thing s, float t) => s.Y - Lift * Mathf.Clamp(t, -1.2f, 3f);

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            foreach (Thing s in (Thing[])r.Own)
            {
                if (!s.Boulder || s.Hp <= 0) continue;
                s.T.localPosition = new Vector3(s.X, Up(s, t), 0f);
                s.T.GetChild(0).localRotation = Quaternion.Euler(Clock * 50f + s.X * 20f, Clock * 34f, 0f);
                if (z > 2f && z < 95f && Random.value < dt * 16f) Effects.I.Sparks(s.T.position + new Vector3(Random.Range(-1f, 1f), -s.Size, 0f), Fire, 2);
            }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            foreach (Thing s in (Thing[])r.Own)
                if (s.Boulder ? s.Hp > 0 && Vector2.Distance(p, new Vector2(s.X, Up(s, r.Rise - later))) < s.Size + hull : Mathf.Abs(Lastlight.Turned(p, -s.Turn).y - s.Y) < Thick + hull) return true;
            return false;
        }

        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game)
        {
            foreach (Thing s in (Thing[])r.Own)
            {
                if (!s.Boulder || s.Hp <= 0 || Vector2.Distance(p, new Vector2(s.X, Up(s, t))) > s.Size) continue;
                if ((s.Hp -= damage) > 0) { Vfx.I.Impact(at, false); return true; }
                s.T.gameObject.SetActive(false);
                Vfx.I.Fireball(s.T.position, 1.8f, Fire);
                Effects.I.Debris(s.T.position, new Color(0.45f, 0.25f, 0.18f), 14, 2.2f);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 0.8f);
                game.AddScore(150, at);
                return true;
            }
            return Hits(r, p, 0.05f, 0f);
        }
    }

    /// <summary>
    /// The camps on the arches (stage 44): five spans, tents and bundles and lamps along the tops of them, and people. Their lines are strung across the
    /// canyon with everything they own drying on them; as you come they let one end go and haul the line in against the wall, all together, a pull at a time.
    /// </summary>
    public sealed class RefugeeArches : StageScene
    {
        const int Spans = 5, Lines = 4;
        const float Every = 46f;
        sealed class Line { public Transform T; public float Z, Side, Beat; public readonly List<Transform> Hung = new List<Transform>(); }
        readonly List<Line> lines = new List<Line>();
        readonly List<Transform> haulers = new List<Transform>();
        float z = 152f;

        public static void Create(Game g)
        {
            var a = Begin<RefugeeArches>(g, "Refugee Arches");
            Material[] rock = { Skins.Of(Surface.Rock, new Color(0.4f, 0.2f, 0.15f), 8f, 0.07f), Skins.Of(Surface.Rock, new Color(0.26f, 0.14f, 0.12f), 8f, 0.06f) };
            Color[] dyes = { new Color(0.62f, 0.5f, 0.36f), new Color(0.42f, 0.2f, 0.16f), new Color(0.24f, 0.33f, 0.4f), new Color(0.55f, 0.42f, 0.18f) };
            Material Cloth(int k) => Skins.Of(Surface.Sand, dyes[k % 4], 3f, 0.09f);
            Material rope = Look.Lit(new Color(0.3f, 0.25f, 0.18f), 0.12f), lamp = Look.Glow(new Color(1f, 0.72f, 0.34f), 1.8f);
            Mesh body = MeshKit.Keep("camp figure", () => new Sculpt().Lathe(new[] { new Vector2(0.3f, 0f), new Vector2(0.26f, 0.5f), new Vector2(0.21f, 0.95f), new Vector2(0.27f, 1.32f), new Vector2(0.16f, 1.5f), new Vector2(0.06f, 1.54f) }, 9, Vector3.zero, Quaternion.identity).Lump(new Vector3(0f, 1.72f, 0f), new Vector3(0.15f, 0.19f, 0.16f), Quaternion.identity, 0f, 8, 5).Done("camp figure"));
            Mesh arms = MeshKit.Keep("camp arms", () => new Sculpt().Tube(new[] { new Vector3(-0.26f, 1.34f, 0f), new Vector3(-0.3f, 1.4f, -0.3f), new Vector3(-0.08f, 1.62f, -0.55f) }, new[] { 0.085f, 0.075f, 0.055f }, 6).Tube(new[] { new Vector3(0.26f, 1.34f, 0f), new Vector3(0.3f, 1.3f, -0.32f), new Vector3(0.08f, 1.36f, -0.6f) }, new[] { 0.085f, 0.075f, 0.055f }, 6).Done("camp arms"));
            Transform Figure(Transform on, Vector3 at, float turn, int k)
            {
                Transform f = Smith.Node(on, "Figure", at);
                f.localRotation = Quaternion.Euler(0f, turn, 0f);
                f.localScale = Vector3.one * (k % 4 == 3 ? 0.95f : 1.45f);
                MeshKit.Child(f, "Body", body, Cloth(k), Vector3.zero, Vector3.zero);
                MeshKit.Child(f, "Arms", arms, Cloth(k), Vector3.zero, Vector3.zero);
                return f;
            }
            for (int i = 0; i < Spans; i++)
            {
                // By turns under you and over you, so that both the tops of them and the lamps under them are seen.
                float y = i % 2 == 0 ? -14.6f : 15.4f;
                Transform t = Smith.Node(a.transform, "Span", new Vector3(0f, y, i * Every));
                t.localRotation = Quaternion.Euler(0f, 9f * Mathf.Sin(i * 2.3f), 0f);
                for (int bed = 0; bed < 2; bed++)
                {
                    var ribs = new Foundry.Rib[17];
                    for (int k = 0; k < 17; k++) { float x = -32f + 4f * k, far = Mathf.Max(0f, Mathf.Abs(x) - 8f), h = Forms.Hash(k, i * 2 + bed); ribs[k] = new Foundry.Rib(x, 6.5f + h + far * 0.2f, 1.5f + 0.3f * h + far * 0.3f, 0.4f, -0.8f - bed * (1.3f + far * 0.25f) - far * far * 0.012f); }
                    MeshKit.Child(t, "Bed", Foundry.Hull($"camp span{i}{bed}", ribs), rock[bed], Vector3.zero, new Vector3(0f, 90f, 0f));
                }
                for (int k = 0; k < 7; k++)
                {
                    float x = -15f + 5f * k, h = Forms.Hash(k, i + 131);
                    if (k % 2 == 0)          // a tent: cloth over a ridge pole, open at one end, with a lamp in it
                    {
                        Transform tent = Smith.Node(t, "Tent", new Vector3(x, 0f, 0.7f));
                        tent.localRotation = Quaternion.Euler(0f, 60f * (h - 0.5f), 0f);
                        for (int s = -1; s <= 1; s += 2) MeshKit.Child(tent, "Cloth", Foundry.Sheet("camp tent" + s, 4, 5, (u, w) => new Vector3(s * (1.5f * w + 0.16f * Mathf.Sin(w * Mathf.PI)), 1.95f * (1f - w) + 0.02f - 0.2f * Mathf.Sin(u * Mathf.PI) * (1f - w), (u - 0.5f) * 3.2f), (u, w) => 0.05f), Cloth(k + i), Vector3.zero, Vector3.zero);
                        MeshKit.Child(tent, "Pole", Foundry.Rod("camp pole", 5, 0.05f, 0.05f, new Vector3(0f, 1.95f, -1.9f), new Vector3(0f, 1.98f, 1.9f)), rope, Vector3.zero, Vector3.zero);
                        MeshKit.Child(tent, "Lamp", MeshKit.Octa(0.13f, 0.18f, 0.13f), lamp, new Vector3(0f, 1.1f, -1.3f), Vector3.zero);
                        Lastlight.Glow(tent, new Vector3(0f, 1.1f, -1.4f), new Color(1f, 0.6f, 0.25f), 3f, 0.5f);
                    }
                    else for (int b = 0; b < 5; b++) MeshKit.Child(t, "Bundle", b % 2 == 0 ? MeshKit.Box(new Vector3(0.9f, 0.6f, 0.7f)) : MeshKit.Ico(0.42f, 1, 0.14f, b), Cloth(b + k), new Vector3(x + 0.8f * (b % 3 - 1), 0.3f + 0.5f * (b / 3), 0.6f * (b % 2)), new Vector3(0f, b * 40f, 0f));
                    Figure(t, new Vector3(x + 1.9f, 0f, -1.3f + h), 160f + 50f * h, k + i);
                    if (k % 2 == 1) Figure(t, new Vector3(x + 2.8f, 0f, -0.7f), 220f, k + i + 3);
                }
                if (y > 0f) for (int k = 0; k < 5; k++)
                {
                    float x = -10f + 5f * k;
                    MeshKit.Child(t, "Cord", Foundry.Rod("camp cord", 4, 0.03f, 0.03f, Vector3.zero, new Vector3(0f, -1.6f, 0f)), rope, new Vector3(x, -1.9f, -2f), Vector3.zero);
                    MeshKit.Child(t, "Lamp", MeshKit.Octa(0.16f, 0.24f, 0.16f), lamp, new Vector3(x, -3.6f, -2f), Vector3.zero);
                    Lastlight.Glow(t, new Vector3(x, -3.6f, -2.2f), new Color(1f, 0.6f, 0.25f), 3.4f, 0.45f);
                }
                if (i == Spans - 1) continue;
                for (int k = 0; k < Lines; k++)
                {
                    var l = new Line { Side = (k + i) % 2 * 2 - 1, Z = i * Every + 10f + k * 8f, Beat = k * 1.3f + i };
                    float high = new[] { 5f, -3f, 1.5f, -6f }[k];
                    // The rope's fixed end is on the wall; the rest lies along the node's own x, across the canyon.
                    l.T = Smith.Node(a.transform, "Line", new Vector3(l.Side * 15f, high, l.Z));
                    MeshKit.Child(l.T, "Rope", Foundry.Rod("camp rope", 4, 0.055f, 0.055f, Vector3.zero, new Vector3(-7f, -0.9f, 0f), new Vector3(-15f, -1.3f, 0f), new Vector3(-23f, -0.9f, 0f), new Vector3(-30f, 0f, 0f)), rope, Vector3.zero, Vector3.zero);
                    for (int c = 0; c < 9; c++)
                    {
                        float x = -4f - 2.7f * c, sag = -1.3f * (1f - Mathf.Pow((x + 15f) / 15f, 2f));
                        Transform h = Smith.Node(l.T, "Hung", new Vector3(x, sag, 0f));
                        if (c % 4 == 3) { MeshKit.Child(h, "Lamp", MeshKit.Octa(0.16f, 0.24f, 0.16f), lamp, new Vector3(0f, -0.4f, 0f), Vector3.zero); Lastlight.Glow(h, new Vector3(0f, -0.4f, -0.2f), new Color(1f, 0.6f, 0.25f), 2.6f, 0.5f); }
                        else MeshKit.Child(h, "Cloth", Foundry.Sheet("camp washing" + c % 3, 3, 5, (u, w) => new Vector3((u - 0.5f) * (1.4f + 0.3f * (c % 3)), -w * (1.5f + 0.4f * (c % 3)), 0.14f * Mathf.Sin(u * 6f + w * 3f) * w), (u, w) => 0.04f), Cloth(c + k), Vector3.zero, Vector3.zero);
                        l.Hung.Add(h);
                    }
                    a.lines.Add(l);
                    // Two at the fixed end, hauling.
                    Transform ledge = Smith.Node(a.transform, "Ledge", new Vector3(l.Side * 17.4f, high - 2f, l.Z));
                    MeshKit.Child(ledge, "Rock", Stones.Mesh(2.6f, 1, 0.24f, k), rock[k % 2], new Vector3(l.Side * 1.2f, -2.2f, 0f), Vector3.zero);
                    for (int f = 0; f < 2; f++) a.haulers.Add(Figure(ledge, new Vector3(l.Side * (0.1f + 1.3f * f), 0.1f, 0.3f * f), l.Side * 90f, k + f));
                }
            }
            a.Step(0f);
        }

        protected override void Step(float dt)
        {
            z -= Rail * dt;
            float slow = Mathf.Clamp01((100f - z) / 40f) * Mathf.Clamp01((z + 190f) / 40f);
            if (Railscape.I != null) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.62f, slow);
            transform.localPosition = Bend(Mathf.Max(0f, z)) + new Vector3(0f, 0f, z);
            foreach (Line l in lines)
            {
                // Clear of the ring long before you reach it: the far end let go, and the line let down along its own wall in five hauls, a rest between each.
                float far = z + l.Z, u = Mathf.Clamp01((88f - far) / 46f) * 5f, pull = (Mathf.Floor(u) + Tunnel.EaseInOut(Mathf.Clamp01(Mathf.Repeat(u, 1f) * 1.6f))) / 5f;
                if (u >= 5f) pull = 1f;
                l.T.localRotation = Quaternion.Euler(0f, l.Side > 0f ? 0f : 180f, 98f * pull + 1.5f * Mathf.Sin(Age * 1.1f + l.Beat) * (1f - pull));
                foreach (Transform h in l.Hung) h.rotation = Quaternion.Euler(14f * Mathf.Sin(Age * 2.1f + h.localPosition.x), 0f, 9f * Mathf.Sin(Age * 1.7f + h.localPosition.x * 0.6f));
            }
            for (int i = 0; i < haulers.Count; i++)
            {
                Transform f = haulers[i];
                float far = z + f.parent.localPosition.z, u = Mathf.Clamp01((88f - far) / 46f), lean = u > 0f && u < 1f ? 20f * Mathf.Clamp01(Mathf.Repeat(u * 5f, 1f) * 2f) : 0f;
                Vector3 e = f.localEulerAngles;
                f.localRotation = Quaternion.Euler(Mathf.MoveTowardsAngle(e.x, -lean, dt * 90f), e.y, 0f);
            }
            if (z < -Spans * Every - 20f || Ending) Destroy(gameObject);
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; Brine.Release(gameObject); }
    }
}
