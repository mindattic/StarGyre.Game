using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 16 to 20, the second half of act 2, THE GLASS FRONT (RSG-T120, RSG-T127): how the forty-year war ends.
    /// A moon broken in two, a supply line that still runs with nobody alive on it, a canyon that grows toward gunfire, the hour
    /// of the truce, and the two flagships driven into each other. Everything about them is wired from here, bosses included.
    /// </summary>
    public static class Act02B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 16: return ShatteredMoon();
                case 17: return SupplyLine();
                case 18: return CrystalNarrows();
                case 19: return Ceasefire();
                case 20: return TheArmistice();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Redoubt>(16, "two halves of a war moon that shut round the ring and drive bastions in everywhere but down their turning trenches");
            BossCatalog.Add<Ironclad>(17, "eight linked hulls that lap the ring while you live in the gaps between them");
            BossCatalog.Add<Glassheart>(18, "a crystal beast that drives eight arms out to box you in, until you break a wall of your cell and fire down the breach");
            BossCatalog.Add<Holdout>(19, "hammers that strike shock rings in strict time, passed only by a roll on the beat");
            BossCatalog.Add<TwinDreadnoughts>(20, "two flagships trading broadsides across the ring, each holed only by the other's shells");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);
        static SceneStep Show(Action<Game> begin, float wait = 0f) => new SceneStep(begin, wait);

        // ---------------------------------------------------------------- 16

        static LevelDef ShatteredMoon()
        {
            LevelDef l = StageKit.Open(16);
            l.Theme.Scenery = Scenery.None;     // the moon itself is the place: its two faces, and open sky between them
            l.Theme.Tunnel = Color.black;
            l.Theme.Background = new Color(0.05f, 0.05f, 0.075f);
            l.Theme.Fog = new Color(0.15f, 0.15f, 0.2f);
            l.Theme.Rock = new Color(0.46f, 0.44f, 0.49f);
            l.Theme.FogEnd = 180f;
            // Each groove: where it starts and where it has wound to by its end, round from where you are now, and how many teeth long.
            Hazard Jaws(Game g, float speed, params (float from, float to, int rows)[] grooves) => MoonJaws.Create(g, speed, grooves);
            const float Far = Mathf.PI;

            l.Add(Show(g => MoonHalves.Create(g)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "TNNTNNTNNTNN", Streams = 3, SpinTurns = 1.4f, EnterTime = 2.7f, DiveEvery = 2.5f, FireEvery = 3.4f, ShotSpeed = 15f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "The halves are closing - get in the lit groove", 2.3f));
            l.Add(Do(0.1f, g => Jaws(g, 31f, (0f, 0f, 9), (0.8f, 0.8f, 9))));
            l.Add(new BannerStep("", "When a groove ends, roll to the next", 1.8f));
            l.Add(Do(0.1f, g => Jaws(g, 33f, (0f, 0.5f, 12), (Far, Far + 0.4f, 12))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "NTXNNTXNNTXN", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.7f, FormationSpin = 0.28f, DiveEvery = 2.3f, FireEvery = 2.9f, ShotSpeed = 15f, TimeLimit = 16f }));
            // The moment: the halves meet and the light goes out. Wait for it, count two, roll.
            l.Add(new BannerStep("", "They are closing right over us", 1.6f));
            l.Add(Show(g => MoonEclipse.Create(g), 13f));
            StageKit.Breather(l, "Open sky - free points", 1.8f);
            l.Add(new BannerStep("", "Both faces are turning", 1.5f));
            l.Add(Do(0.1f, g => Jaws(g, 36f, (0f, 0.9f, 15), (Far + 0.9f, Far + 0.1f, 15), (0.1f, -0.7f, 14), (-0.7f + Far, Far, 14))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BNTNBNTNBNTNBN", Streams = 4, SpinTurns = 1.6f, TwoRings = true, EnterTime = 2.6f, FormationSpin = 0.33f, DiveEvery = 2.1f, FireEvery = 2.5f, ShotSpeed = 16f, TimeLimit = 18f }));
            StageKit.BossFight(l, 16, "The two halves of a war moon, still turning");
            return l;
        }

        // ---------------------------------------------------------------- 17

        static LevelDef SupplyLine()
        {
            LevelDef l = StageKit.Open(17);
            l.Theme.Background = new Color(0.065f, 0.055f, 0.13f);
            l.Theme.Fog = new Color(0.19f, 0.155f, 0.29f);
            l.Theme.Rock = new Color(0.17f, 0.15f, 0.22f);      // the viaducts stand back, so that what runs on the line stands out
            l.Theme.FogEnd = 175f;

            l.Add(new WaveStep(new WaveSpec { Pattern = "QQKQQKQQKQQK", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.4f, FireEvery = 3.2f, ShotSpeed = 15f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Live track both sides - keep between the lines", 2.2f));
            l.Add(Do(0.1f, g => TwinRails.Create(g, 34f, new[] { (2.4f, 0.35f), (2.4f, -0.55f), (2f, 0.6f) }, 4.8f)));
            l.Add(new BannerStep("", "Red light - a train is crossing your side. Roll to the other", 2.2f));
            l.Add(Do(0.1f, g => TwinRails.Create(g, 36f, new[] { (3f, 0.5f), (3f, -0.7f), (3.4f, 0.6f) }, 2.6f, 6.2f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "RQKRQKRQKRQK", Streams = 3, SpinTurns = -1.5f, FormationSpin = 0.3f, DiveEvery = 2.3f, FireEvery = 2.8f, ShotSpeed = 15f, TimeLimit = 15f }));
            // The moment: alongside the convoy, hull after hull, and the open deck.
            l.Add(new BannerStep("", "Convoy alongside - no transponder, no heat", 1.8f));
            l.Add(Show(g => DeadTrain.Create(g), 13.5f));
            StageKit.Breather(l, "Track clear - free points", -1.7f, 14);
            l.Add(new BannerStep("", "The whole line is running to schedule", 1.6f));
            l.Add(Do(0.1f, g => TwinRails.Create(g, 41f, new[] { (2.6f, 0.8f), (3f, -1f), (3f, 0.9f), (2.6f, -1.05f), (3f, 0.7f) }, 2f, 5.2f, 8.4f, 11.6f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "KQBQKQBQKQBQKQ", Streams = 4, SpinTurns = 1.6f, TwoRings = true, FormationSpin = 0.36f, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 16f, TimeLimit = 18f }));
            StageKit.BossFight(l, 17, "Armoured convoy on your track");
            return l;
        }

        // ---------------------------------------------------------------- 18

        static LevelDef CrystalNarrows()
        {
            LevelDef l = StageKit.Open(18);
            l.Theme.Background = new Color(0.05f, 0.03f, 0.12f);
            l.Theme.Fog = new Color(0.15f, 0.085f, 0.3f);
            l.Theme.Rock = new Color(0.17f, 0.165f, 0.27f);       // dull stone, so that the crystal is the only thing with colour in it
            l.Theme.FogEnd = 175f;
            // Eight places round the ring in each reef: x stands already, . is a bud that your fire wakes.
            Hazard Reef(Game g, float every, params string[] rows) => CrystalReef.Create(g, l.Theme.RailSpeed, every, rows);

            l.Add(Show(g => { Shards.Ready(); Roadside.Create(g.HazardRoot, 18, 10, 24f, Shards.Grove); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "7777777777", Streams = 2, SpinTurns = 1.3f, EnterTime = 2.9f, DiveEvery = 2.6f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "It grows toward your fire - shoot, then move", 2.4f));
            l.Add(Do(0.1f, g => Reef(g, 1.5f, "........", "........", "..x...x.", "........", ".x...x..")));
            l.Add(new TogetherStep(
                Do(1.2f, g => Reef(g, 1.35f, "x...x...", "........", ".x..x..x", "...x...x", "x..x....", "..xx..x.", "........", "x...xx..")),
                new WaveStep(new WaveSpec { Pattern = "757757757757", Streams = 3, SpinTurns = -1.3f, EnterTime = 2.9f, FormationSpin = 0.24f, DiveEvery = 2.6f, FireEvery = 3f, ShotSpeed = 14.5f, TimeLimit = 16f })));
            // The moment: hold your fire, and the canyon gives back the note of your engine.
            l.Add(new BannerStep("", "Hold your fire. Listen", 2f));
            l.Add(Show(g => Resonance.Create(g), 13f));
            StageKit.Breather(l, "Still air - free points", 1.5f);
            l.Add(new BannerStep("", "The Narrows - every shot closes the lane", 1.8f));
            l.Add(Do(0.1f, g => Reef(g, 1.12f, "x.x...x.", ".xx..x..", "x...xx.x", ".x.xx...", "xx...x.x", "..xx..xx", "x..xx...", "xxx..x..", ".x..xx.x", "x...xxx.", "..xxx..x")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "8757587575875", Streams = 4, SpinTurns = 1.5f, TwoRings = true, EnterTime = 2.8f, FormationSpin = 0.3f, DiveEvery = 2.2f, FireEvery = 2.5f, ShotSpeed = 15.5f, TimeLimit = 18f }));
            StageKit.BossFight(l, 18, "The source of the note is ahead");
            return l;
        }

        // ---------------------------------------------------------------- 19

        static LevelDef Ceasefire()
        {
            LevelDef l = StageKit.Open(19);
            // Both fleets are this stage's own, so that when they stop, everything stops.
            l.Theme.Scenery = Scenery.None;
            l.Theme.Background = new Color(0.075f, 0.065f, 0.11f);
            l.Theme.Fog = new Color(0.2f, 0.18f, 0.26f);
            l.Theme.Rock = new Color(0.42f, 0.4f, 0.48f);
            l.Theme.Tunnel = Color.black;
            l.Theme.FogEnd = 185f;
            // One broadside: r red or b blue, over the quarters set by turn, and how much it is still turning.
            Hazard Fire(Game g, bool red, float turn, float speed, float spin = 0f) { FleetLine.Salute(red ? 0 : 1); return Broadsides.Volley(g.HazardRoot, red, turn, speed, spin); }
            // A string of them, red and blue by turns, each pair set further round than the last.
            HazardStep Exchange(int pairs, float beat, float speed, float step, float spin = 0f)
            {
                var s = new HazardStep();
                for (int i = 0; i < pairs; i++)
                {
                    float turn = 0.4f + i * step, way = i % 2 == 0 ? spin : -spin;
                    s.Add(i == 0 ? 0.1f : beat * 1.12f, g => Fire(g, true, turn, speed, way));
                    s.Add(beat, g => Fire(g, false, turn, speed, way));
                }
                return s;
            }

            l.Add(Show(g => FleetLine.Create(g)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DDGGDDGGDDGG", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.3f, FireEvery = 3f, ShotSpeed = 15f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Red fires, then blue - go where the last one has been", 2.4f));
            l.Add(Exchange(2, 1.35f, 32f, 0f));
            l.Add(Exchange(3, 1.15f, 34f, 0.4f));
            l.Add(new TogetherStep(Exchange(4, 1.1f, 35f, 0.5f, 0.25f),
                new WaveStep(new WaveSpec { Pattern = "GDWGDWGDWGDW", Streams = 3, SpinTurns = -1.6f, FormationSpin = 0.34f, DiveEvery = 2.3f, FireEvery = 3f, ShotSpeed = 15f, TimeLimit = 16f })));
            l.Add(new BannerStep("", "The last broadsides of the war", 1.6f));
            l.Add(Exchange(6, 0.95f, 39f, 0.55f, 0.35f));
            // The moment: one gun stops, then another, and the silence travels down the line.
            l.Add(Show(g => FleetLine.Hush(), 1.5f));
            l.Add(new BannerStep("", "All ships, cease fire", 2.4f));
            l.Add(Show(g => { }, 8.5f));
            StageKit.Breather(l, "Nobody is shooting - free points", 1.5f, 14);
            StageKit.BossFight(l, 19, "One machine never received the order");
            return l;
        }

        // ---------------------------------------------------------------- 20

        static LevelDef TheArmistice()
        {
            LevelDef l = StageKit.Open(20);
            l.Theme.Scenery = Scenery.None;
            l.Theme.Background = new Color(0.06f, 0.035f, 0.1f);
            l.Theme.Fog = new Color(0.19f, 0.11f, 0.26f);
            l.Theme.Rock = new Color(0.4f, 0.35f, 0.56f);
            l.Theme.Tunnel = Color.black;
            l.Theme.FogEnd = 185f;
            // All of it slides the same way, down and to the right. off: how far across that line it lies as it reaches you.
            Hazard Keel(Game g, float off, float speed) => Fallen.Keel(g.HazardRoot, off, speed);
            Hazard Bow(Game g, float off, float speed) => Fallen.Bow(g.HazardRoot, off, speed);
            Hazard Drives(Game g, float off, float speed) => Fallen.Drives(g.HazardRoot, off, speed);
            // How far off the line of the fall the ship is, so that a piece can be sent straight at it.
            float You(Game g) => Fallen.Across(g.Player.Angle);

            l.Add(new WaveStep(new WaveSpec { Pattern = "GWWGWWGWWGWW", Streams = 3, SpinTurns = 1.7f, EnterTime = 2.4f, DiveEvery = 2.1f, FireEvery = 3f, ShotSpeed = 15.5f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Wreckage of both fleets - all falling one way", 2.2f));
            l.Add(new HazardStep().Add(0.1f, g => Bow(g, You(g), 30f)).Add(1.9f, g => Keel(g, You(g), 31f)).Add(1.8f, g => Drives(g, You(g), 32f)).Add(1.7f, g => Keel(g, You(g), 32f)));
            l.Add(new TogetherStep(
                new HazardStep().Add(1f, g => Bow(g, 0.55f, 33f)).Add(0f, g => Bow(g, -0.62f, 33f)).Add(2.1f, g => Keel(g, You(g), 34f)).Add(2f, g => Drives(g, You(g), 34f)).Add(1.9f, g => Bow(g, You(g), 34f)).Add(2f, g => Keel(g, 0f, 35f)),
                new WaveStep(new WaveSpec { Pattern = "SGWSGWSGWSGW", Streams = 3, SpinTurns = -1.7f, EnterTime = 2.4f, FormationSpin = 0.36f, DiveEvery = 2.1f, FireEvery = 2.7f, ShotSpeed = 16f, TimeLimit = 15f })));
            // The moment: two enemy crews cutting each other free, under guns that go on without them.
            l.Add(new BannerStep("", "Survivors on the hull - from both sides", 1.8f));
            l.Add(Show(g => CrewsCutting.Create(g), 12.5f));
            StageKit.Breather(l, "Clear air - free points", 1.9f, 14);
            l.Add(new BannerStep("", "Straight through the wreck - follow the work lights", 1.9f));
            l.Add(Do(0.1f, g => HullRun.Create(g, 40f, (0f, 1f, 13), (1f + 1.9f, 1.6f, 14), (1.6f - 2.2f, 0.6f, 14), (0.6f + Mathf.PI, Mathf.PI - 0.6f, 14))));
            l.Add(new HazardStep().Add(0.1f, g => Keel(g, You(g), 38f)).Add(1.35f, g => Bow(g, You(g), 38f)).Add(1.35f, g => Drives(g, You(g), 39f)).Add(1.3f, g => Keel(g, You(g), 39f)).Add(1.3f, g => Bow(g, 0.5f, 40f)).Add(0f, g => Bow(g, -0.6f, 40f)).Add(1.5f, g => Keel(g, You(g), 40f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BGWWBGWWBGWWBGWW", Streams = 4, SpinTurns = 1.8f, TwoRings = true, EnterTime = 2.4f, FormationSpin = 0.4f, DiveEvery = 1.8f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 20f }));
            StageKit.BossFight(l, 20, "Both flagships, and every gun still firing");
            return l;
        }
    }

    // ================================================================ shared shapes

    /// <summary>What the five stages build with.</summary>
    static class Yard
    {
        public static readonly Color Hot = new Color(1f, 0.26f, 0.08f), Gold = new Color(1f, 0.72f, 0.24f), Iron = new Color(0.2f, 0.2f, 0.235f), Dark = new Color(0.11f, 0.11f, 0.135f), RedPaint = new Color(0.31f, 0.085f, 0.07f), BluePaint = new Color(0.085f, 0.14f, 0.27f);

        public static Vector3 At(float a, float r, float z = 0f) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
        /// <summary>Its own x along this and its own y along that; its front, at -z, then faces the camera when x runs anticlockwise.</summary>
        public static Quaternion Axes(Vector3 x, Vector3 y) => Quaternion.LookRotation(Vector3.Cross(x, y), y);
        public static Material Plate(Color c, float tile = 3f) => Skins.Of(Surface.Plate, c, tile * 1.9f, 0.06f);
        /// <summary>For the bosses: broad panels, so that a hull reads as one piece of steel.</summary>
        public static Material Armour(Color c, float tile = 2f, Color? light = null) => Skins.Of(Surface.Plate, c, tile * 2.3f, 0.06f, light);
        
        /// <summary>A capital ship under way, bow along +z: side 0 Hask, red; side 1 Concord, blue.</summary>
        public static Transform Warship(Transform on, int side, int pick, float length)
        {
            Transform t = Fleet.Make(on, side == 0 ? "VoidWhale" : "GalacticLeopard", pick, side == 0 ? Livery.Red : Livery.Blue, length, 2.2f);
            if (t != null) return t;
            t = new GameObject("Warship").transform;
            t.SetParent(on, false);
            float h = length * 0.5f, w = length * 0.075f;
            Sculpt hull = new Sculpt(), top = new Sculpt(), lit = new Sculpt();
            hull.Tube(new[] { new Vector3(0f, 0f, -h), new Vector3(0f, 0f, -h * 0.6f), new Vector3(0f, 0f, h * 0.3f), new Vector3(0f, -w * 0.2f, h) }, new[] { w * 0.8f, w * 1.15f, w * 0.9f, w * 0.1f }, 6, 0.75f);
            for (int e = -1; e <= 1; e += 2)
            {
                top.Box(new Vector3(e * w * 1.3f, 0f, -h * 0.6f), new Vector3(w * 0.8f, w * 0.7f, h * 0.6f)).Box(new Vector3(e * w * 0.45f, w * 0.7f, h * 0.1f), new Vector3(w * 0.3f, w * 0.3f, h * 0.14f));
                lit.Box(new Vector3(e * w * 1.3f, 0f, -h * 0.91f), new Vector3(w * 0.6f, w * 0.45f, 0.3f));
                for (int k = 0; k < 9; k++) lit.Box(new Vector3(e * w * 1.02f, w * 0.05f, h * (-0.24f + k * 0.07f)), new Vector3(w * 0.12f, w * 0.1f, h * 0.03f));
            }
            top.Box(new Vector3(0f, w * 0.95f, -h * 0.3f), new Vector3(w * 0.7f, w * 0.9f, h * 0.24f)).Box(new Vector3(0f, w * 1.5f, -h * 0.34f), new Vector3(w * 1.1f, w * 0.35f, h * 0.1f));
            Forms.Put(t, "Hull", hull, Plate(side == 0 ? RedPaint : BluePaint, 5f));
            Forms.Put(t, "Superstructure", top, Plate((side == 0 ? RedPaint : BluePaint) * 0.8f, 4f));
            Forms.Put(t, "Ports", lit, Look.Glow(side == 0 ? new Color(1f, 0.4f, 0.2f) : new Color(0.4f, 0.75f, 1f), 1.8f));
            return t;
        }

        /// <summary>How far a model reaches each way from its own node, in the node's axes, before anything has turned it.</summary>
        public static Bounds Size(Transform t)
        {
            Bounds all = default;
            bool first = true;
            foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>())
            {
                Bounds b = r.bounds;
                b.center -= t.position;
                if (first) { all = b; first = false; } else all.Encapsulate(b);
            }
            return all;
        }

        /// <summary>A broken tooth of rock from the wall in toward the middle, between two angles: a blunt tip, a body that fills
        /// its slot, and a root. Sizes are world units.</summary>
        public static void Tooth(Sculpt s, float a, float b, float tip, float full, float root, float deep, int seed)
        {
            Vector3[] Ring(float r, float wide, float d, int n)
            {
                float m = (a + b) * 0.5f, h = (b - a) * 0.5f * wide, j = (Forms.Hash(seed, n) - 0.5f) * deep * 0.3f, k = (Forms.Hash(seed, n + 9) - 0.5f) * h * 0.5f;
                return new[] { At(m - h, r, d * 0.5f), At(m - h, r, -d * 0.34f + j), At(m + k, r, -d * 0.46f + j * 1.6f), At(m + h, r, -d * 0.34f - j), At(m + h, r, d * 0.5f), At(m, r, d * 0.6f) };
            }
            Forms.Loft(s, new[] { Ring(tip, 0.42f, deep * 0.45f, 1), Ring(Mathf.Lerp(tip, full, 0.5f), 0.86f, deep * 0.85f, 2), Ring(full, 1.03f, deep, 3), Ring((full + root) * 0.55f, 1.03f, deep * 1.15f, 4), Ring(root, 1.03f, deep * 0.9f, 5) });
        }
    }

    // ================================================================ a long way through something

    /// <summary>
    /// A passage flown for seconds at a time, row after row of something solid with one groove through them all. The groove may
    /// wind as it goes; where it ends there is a stretch with nothing in it, and then another somewhere else, to roll or slide to.
    /// The middle is open, so that you can see what is coming. Sizes are world units; a row is solid from Inner outward.
    /// </summary>
    public abstract class Passage : Hazard
    {
        protected sealed class Row { public float S, Groove, Shut = 1f; public int N, Leg; public bool Built, Free, Done, Told; public Transform T; }
        protected const float Pitch = 6.2f, First = 150f;
        protected readonly List<Row> Rows = new List<Row>();
        protected float Speed, Flown;
        protected virtual float Inner => 4.5f;
        protected virtual float Half => 0.34f;
        float hurt, scored;

        protected static T Lay<T>(Game g, string name, float speed, (float from, float to, int rows)[] grooves, float rest = 1.12f, int every = 1) where T : Passage
        {
            var go = new GameObject(name);
            go.transform.SetParent(g.HazardRoot, false);
            var p = go.AddComponent<T>();
            p.Speed = speed;
            float s = First, you = g.Player.Angle;
            int n = 0, leg = 0;
            foreach ((float from, float to, int rows) in grooves)
            {
                leg++;
                for (int i = 0; i < rows; i++, s += Pitch)
                    p.Rows.Add(new Row { S = s, N = n++, Leg = leg, Groove = Tunnel.Wrap(you + Mathf.Lerp(from, to, Tunnel.EaseInOut(rows < 2 ? 0f : i / (rows - 1f)))), Free = i % every != 0 });
                s += speed * rest;
            }
            return p;
        }

        protected abstract void Build(Row r);
        /// <summary>t: seconds until the row is level with the ring; below 0 it has gone by.</summary>
        protected virtual void Pose(Row r, float t) { }

        bool Hits(Row r, Vector2 p, float hull)
        {
            float d = p.magnitude;
            return !r.Free && d > Inner - hull && Mathf.Abs(Tunnel.Delta(r.Groove, Mathf.Atan2(p.y, p.x))) > Half - hull / Mathf.Max(1f, d);
        }

        public override void Tick(float dt, Game game)
        {
            Flown += Speed * dt;
            hurt -= dt;
            PlayerShip ship = game.Player;
            bool any = false;
            foreach (Row r in Rows)
            {
                if (r.Done) continue;
                any = true;
                float z = r.S - Flown;
                if (z > 162f) break;
                if (!r.Built)
                {
                    r.Built = true;
                    r.T = new GameObject("Row").transform;
                    r.T.SetParent(transform, false);
                    Build(r);
                }
                r.T.localPosition = new Vector3(0f, 0f, z);
                Pose(r, z / Speed);
                if (z < -15f) { r.Done = true; Destroy(r.T.gameObject); continue; }
                if (hurt <= 0f && ship.Alive && Mathf.Abs(z - ship.Position.z) < 1.7f && Hits(r, ship.Position, HullHalf)) { hurt = 0.6f; game.PlayerCrash(); }
            }
            scored += dt;
            if (scored > 1f && ship.Alive && Rows[0].S - Flown < 0f) { scored = 0f; game.AddScore(100, ship.Position); }
            if (!any) Remove();
        }

        public override bool Threatens(float angle, float within)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Tunnel.RingRadius;
            int leg = 0;
            foreach (Row r in Rows)
            {
                float z = r.S - Flown;
                if (r.Done || z < -1.8f) continue;
                if (leg == 0) leg = r.Leg;
                if (z > Speed * within + 1.7f || r.Leg != leg) return false;       // one groove at a time
                if (Hits(r, p, HullHalf + 0.1f)) return true;
            }
            return false;
        }

        public override float LaneAt(float angle)
        {
            foreach (Row r in Rows)
            {
                float z = r.S - Flown;
                if (r.Done || z < Speed * 0.08f && z < Pitch * 0.4f) continue;
                return z < Speed * 0.36f ? r.Groove : float.NaN;
            }
            return float.NaN;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (Row r in Rows)
            {
                float z = r.S - Flown;
                if (r.Done || z < 2f || z < prevZ) continue;
                if (z > zz) return false;
                if (r.Shut < 0.5f || !Hits(r, b, 0.05f)) continue;
                Effects.I.Sparks(b, Yard.Gold, 2);
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// The two broken faces of the moon, grinding shut ahead of you tooth by tooth: rock from above and rock from below that
    /// stand well apart in the distance and have met by the time you reach them. A groove worn through the teeth, its edges lit
    /// by the fortress's old guide lamps, is the way through.
    /// </summary>
    public sealed class MoonJaws : Passage
    {
        const float Open = 11f, Back = 10.6f;
        static readonly Color Stone = new Color(0.29f, 0.28f, 0.315f);
        readonly Dictionary<Row, Transform[]> halves = new Dictionary<Row, Transform[]>();
        float grind;

        public static MoonJaws Create(Game g, float speed, params (float from, float to, int rows)[] grooves) => Lay<MoonJaws>(g, "Moon Jaws", speed, grooves);

        protected override void Build(Row r)
        {
            // The faces part along the groove they start with, whichever way up that is: straight up, or straight down.
            float lean = Mathf.PI * 0.5f * (Mathf.Sin(r.Groove) >= 0f ? 1f : -1f), g = Tunnel.Wrap(Mathf.Clamp(Tunnel.Delta(lean, r.Groove), -1.1f, 1.1f) + Mathf.PI * 0.5f);
            float own = r.Groove - g;       // what the row's node is turned by, so that the groove is always in its upper half
            r.T.localRotation = Forge.Turn(own * Mathf.Rad2Deg);
            var two = new Transform[2];
            for (int h = 0; h < 2; h++)
            {
                two[h] = Smith.Node(r.T, h == 0 ? "Upper" : "Lower");
                int at = h == 0 ? Mathf.RoundToInt(g * 20f) : -99, kind = r.N % 3, half = h;
                float gap = at / 20f;
                Act01A.Weld(two[h], $"moon-jaw-{at}-{kind}", Skins.Of(Surface.Rock, Stone * (kind == 0 ? 1f : kind == 1 ? 0.82f : 0.68f), 9f, 0.05f), s =>
                {
                    void Fill(float from, float to, float tip, float full, int seed)
                    {
                        // Slabs of every width, broken off at every length and standing at every depth.
                        int n = Mathf.Max(1, Mathf.RoundToInt((to - from) / 0.42f));
                        float Cut(int i) => Mathf.Lerp(from, to, (i + (i == 0 || i == n ? 0f : 0.62f * (Forms.Hash(seed, i + 50) - 0.5f))) / n);
                        for (int i = 0; i < n; i++)
                        {
                            // Each runs back into the moon's own face, however far round that is, with broken ground on its front.
                            float mid = (Cut(i) + Cut(i + 1)) * 0.5f, h = Forms.Hash(i, seed), root = Mathf.Clamp(25f / Mathf.Max(0.1f, Mathf.Abs(Mathf.Sin(mid))), 21f, 40f) + 7f * h;
                            Yard.Tooth(s, Cut(i), Cut(i + 1), tip + 1.5f * Forms.Hash(seed, i), full, root, Pitch * (0.7f + 0.55f * Forms.Hash(i + 3, seed)), seed * 7 + i);
                            for (int k = 0; k < 2; k++)
                            {
                                float q = Mathf.Lerp(14f, root - 2f, (k + Forms.Hash(seed + k, i + 21)) * 0.5f), big = q * (0.1f + 0.08f * Forms.Hash(i + k, seed + 33));
                                s.Lump(Yard.At(mid + 0.16f * (Forms.Hash(k, i + seed) - 0.5f), q, -Pitch * 0.42f), new Vector3(big * 1.3f, big, 1.1f + 0.9f * h), Quaternion.Euler(0f, 0f, 360f * Forms.Hash(i + 9, k + seed)), 0.24f, 7, 5);
                            }
                        }
                    }
                    if (half == 1) { Fill(Mathf.PI, Tunnel.TwoPi, 4.5f, 6.4f, kind + 3); return; }
                    Fill(0f, gap - Half, 4.5f, 6.4f, kind);
                    Fill(gap - Half, gap + Half, Back, Back + 1f, kind + 6);
                    Fill(gap + Half, Mathf.PI, 4.5f, 6.4f, kind + 11);
                });
                if (h == 1) continue;
                // The guide lamps down both sides of the groove and over the end of it.
                Act01A.Weld(two[h], $"moon-lamps-{at}", Look.Glow(Yard.Gold, 1.5f), s =>
                {
                    for (int e = -1; e <= 1; e += 2) s.Beam(Yard.At(gap + e * (Half + 0.012f), 6.2f, -2.5f), Yard.At(gap + e * (Half + 0.004f), Back - 0.3f, -2.5f), 0.17f);
                    s.Beam(Yard.At(gap - Half * 0.8f, Back + 0.1f, -2.5f), Yard.At(gap + Half * 0.8f, Back + 0.1f, -2.5f), 0.17f);
                });
            }
            // Where stone rubs on stone it glows.
            Act01A.Weld(two[1], "moon-heat-" + r.N % 3, Look.Glow(Yard.Hot, 1.4f), s =>
            {
                for (int i = 0; i < 5; i++) { float a = Mathf.PI * (1.12f + 0.19f * i), q = 5.6f + 1.1f * Forms.Hash(i, r.N % 3); s.Beam(Yard.At(a, q, -2.9f), Yard.At(a + 0.05f, q + 1.3f, -3.3f), 0.13f); }
            });
            halves[r] = two;
        }

        protected override void Pose(Row r, float t)
        {
            float late = 0.18f * Forms.Hash(r.N, 4), o = t > 0f ? Tunnel.EaseInOut((t - 0.62f - late) / 1.15f) : Tunnel.EaseInOut((-t - 0.1f) / 0.3f);
            r.Shut = 1f - o;
            Transform[] two = halves[r];
            two[0].localPosition = new Vector3(0f, Open * o, 0f);
            two[1].localPosition = new Vector3(0f, -Open * o, 0f);
            if (r.Told || t > 0.66f + late) return;
            r.Told = true;
            if (Time.time < grind) return;
            grind = Time.time + 0.3f;
            AudioHub.I.Play(Sfx.Boom, 0.4f, Random.Range(0.35f, 0.5f));
            Juice.I.Shake(0.07f);
            Vector3 at = r.T.position;
            for (int e = -1; e <= 1; e += 2) Effects.I.Debris(at + r.T.right * (e * 7f), Stone * 1.6f, 3, 1.2f);
        }
    }

    /// <summary>The inside of a dead flagship, bow to stern: frame after frame with bulkheads between them, each torn open somewhere,
    /// and the rescue crews' work lights hung round the holes.</summary>
    public sealed class HullRun : Passage
    {
        protected override float Half => 0.78f;
        static readonly Color[] Paint = { new Color(0.26f, 0.225f, 0.33f), new Color(0.27f, 0.275f, 0.3f) };

        public static HullRun Create(Game g, float speed, params (float from, float to, int rows)[] holes) => Lay<HullRun>(g, "Hull Run", speed, holes, 1.0f, 2);

        protected override void Build(Row r)
        {
            int kind = r.N % 4;
            Color paint = Paint[r.N / 14 % 2];
            // The frame: an eight-sided hoop outside the way you fly, with what is left of the plating beyond it.
            Transform frame = Smith.Node(r.T, "Frame");
            frame.localRotation = Forge.Turn(r.N * 7f);
            Act01A.Weld(frame, "run-frame-" + kind, Yard.Plate(Yard.Iron * 0.9f, 2.6f), s =>
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Tunnel.TwoPi / 8f, b = (i + 1) * Tunnel.TwoPi / 8f;
                    s.Beam(Yard.At(a, 12.4f), Yard.At(b, 12.4f), 0.9f).Beam(Yard.At(a, 13.6f, 1f), Yard.At(b, 13.6f, 1f), 0.5f);
                    s.Beam(Yard.At(a, 12.2f), Yard.At(a, 14f, 0.6f), 0.5f).Beam(Yard.At(a, 12.6f, 0f), Yard.At(a, 12.6f, Pitch), 0.55f);
                }
            });
            Act01A.Weld(frame, "run-skin-" + kind + r.N / 14 % 2, Yard.Plate(paint, 4f), s =>
            {
                for (int i = 0; i < 8; i++)
                {
                    if (Forms.Hash(i, kind) < 0.36f) continue;      // shot away: you can see out
                    float a = (i + 0.5f) * Tunnel.TwoPi / 8f;
                    s.Box(Yard.At(a, 13f + Forms.Hash(i, kind + 5), Pitch * 0.5f), new Vector3(0.5f, 9.6f, Pitch * 0.94f), Forge.Turn(a * Mathf.Rad2Deg + 5f * (Forms.Hash(kind, i) - 0.5f)));
                }
            });
            if (r.Free) return;
            Transform wall = Smith.Node(r.T, "Bulkhead");
            wall.localRotation = Forge.Turn(r.Groove * Mathf.Rad2Deg);
            // In its own frame the hole is at 0, to the right.
            Act01A.Weld(wall, "run-wall-" + kind % 2 + r.N / 14 % 2, Yard.Plate(paint * 0.85f, 3f), s =>
            {
                const int n = 15;
                float from = Half, span = (Tunnel.TwoPi - Half * 2f) / n;
                for (int i = 0; i < n; i++)
                {
                    float a = from + i * span, b = a + span, tip = 4.5f + 1.3f * Forms.Hash(i, kind % 2 + 2), z = 0.25f * (i % 2);
                    Vector3 p = Yard.At(a, tip, z - 0.4f), q = Yard.At(b, tip + 0.5f * (Forms.Hash(i, 3) - 0.5f), z - 0.4f), u = Yard.At(b, 12.4f, z - 0.4f), v = Yard.At(a, 12.4f, z - 0.4f), d = Vector3.forward * 0.8f;
                    s.Face(p, q, u, v, Vector3.back).Face(p + d, q + d, u + d, v + d, Vector3.forward).Face(p, q, q + d, p + d, -p.normalized);
                    if (i == 0) s.Face(p, v, v + d, p + d, Yard.At(0f, 1f));
                    if (i == n - 1) s.Face(q, u, u + d, q + d, Yard.At(0f, 1f));
                }
            });
            Act01A.Weld(wall, "run-ribs-" + kind % 2, Yard.Plate(Yard.Dark * 1.2f, 2f), s =>
            {
                for (int i = 0; i < 9; i++) { float a = Half + 0.2f + i * 0.54f; s.Beam(Yard.At(a, 6.2f, -0.6f), Yard.At(a, 12.4f, -0.6f), 0.4f); }
                for (int i = 0; i < 8; i++) { float a = Half + 0.2f + i * 0.54f; s.Beam(Yard.At(a, 9.4f, -0.55f), Yard.At(a + 0.54f, 9.4f, -0.55f), 0.3f); }
                for (int i = 0; i < 5; i++) { float a = Half + 0.5f + i * 0.86f; s.Rod(Yard.At(a, 5.2f + i % 2, -0.7f), Yard.At(a + 0.1f, 4.1f, -1.6f), 0.13f, 5, 0f); }
            });
            // Its cut edge still glows, and the way through is hung with lamps.
            Act01A.Weld(wall, "run-cut", Look.Glow(Yard.Hot, 1.7f), s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 5; k++) { float a = 5f + 1.45f * k; s.Beam(Yard.At(e * (Half + 0.02f * (k % 2)), a, -0.45f), Yard.At(e * (Half + 0.02f * ((k + 1) % 2)), a + 1.45f, -0.45f), 0.2f); } });
            Act01A.Weld(wall, "run-lamps", Look.Glow(new Color(0.75f, 0.92f, 1f), 1.8f), s => { for (int k = -2; k <= 2; k++) s.Box(Yard.At(k * 0.3f, 11.2f, -0.6f), new Vector3(0.28f, 0.9f, 0.28f), Forge.Turn(k * 17f)); });
        }
    }

    // ================================================================ 16

    /// <summary>
    /// The moon the stage is named for: its two broken faces above and below the lane all the way down it, each carrying a slice
    /// of the fortress that was dug into it, deck over deck with a few lights still burning. They stand off and close in.
    /// </summary>
    public sealed class MoonHalves : StageScene
    {
        const int Count = 9;
        const float Long = 25f, Gone = -30f;
        static MoonHalves live;
        readonly Transform[] parts = new Transform[Count * 2];
        readonly float[] at = new float[Count * 2];
        float near, wantNear, ease = 0.3f;

        public static void Create(Game g) { live = Begin<MoonHalves>(g, "Moon Halves"); live.Raise(); }
        /// <summary>0: where they always are. 1: nearly touching. Below 0: thrown wide apart.</summary>
        public static void Close(float how, float quick) { if (live != null) { live.wantNear = how; live.ease = quick; } }

        void Raise()
        {
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = Smith.Node(transform, "Face");
                at[i] = Gone + (i / 2 + 0.5f) * Long + 150f;
                Slice(parts[i], i / 2 % 3, i % 2);
            }
            Step(0f);
        }

        static void Slice(Transform on, int kind, int side)
        {
            float H(int a) => Forms.Hash(a, kind * 5 + side * 31);
            // Built the right way up for the lower face: the broken surface is at y 0 and up is toward the lane.
            Act01A.Weld(on, $"moon-face-{kind}{side}", Skins.Of(Surface.Rock, new Color(0.33f, 0.32f, 0.36f), 11f, 0.05f), s =>
            {
                for (int i = 0; i < 9; i++) s.Lump(new Vector3((i - 4) * 12f + 4f * (H(i) - 0.5f), -7f - 0.035f * (i - 4) * (i - 4) * 4f + 3f * H(i + 20), Long * (H(i + 40) - 0.5f) * 0.4f), new Vector3(9.5f, 6f + 3f * H(i + 60), Long * 0.62f), Quaternion.Euler(9f * (H(i) - 0.5f), 50f * H(i + 7), 0f), 0.2f, 9, 6);
                for (int i = 0; i < 7; i++) { float x = (i - 3) * 14f + 5f * H(i + 80); s.Tube(new[] { new Vector3(x, -4f, 9f * (H(i + 3) - 0.5f)), new Vector3(x + 1f, 1.5f + 3f * H(i + 9), 5f * (H(i) - 0.5f)), new Vector3(x + 2.4f * (H(i + 1) - 0.5f), 4f + 6f * H(i + 5), 0f) }, new[] { 2.6f, 1.7f, 0f }, 5); }
            });
            // The fortress: decks cut through, most of it dark.
            Act01A.Weld(on, $"moon-decks-{kind}{side}", Skins.Of(Surface.Windows, new Color(0.13f, 0.13f, 0.155f), 8f, 0.05f, new Color(1f, 0.68f, 0.32f) * 0.55f), s =>
            {
                for (int i = 0; i < 4; i++) { float e = i % 2 == 0 ? -1f : 1f, x = e * (13f + 9f * (i / 2) + 4f * H(i + 11)), y = 2f + 3.4f * H(i + 13); s.Box(new Vector3(x, y - 3f, 7f * (H(i + 15) - 0.5f)), new Vector3(7f + 3f * H(i), y * 2f + 6f, 9f + 5f * H(i + 4))); }
            });
            Act01A.Weld(on, $"moon-steel-{kind}{side}", Yard.Plate(new Color(0.23f, 0.21f, 0.22f), 4f), s =>
            {
                for (int i = 0; i < 4; i++) { float e = i % 2 == 0 ? -1f : 1f, x = e * (13f + 9f * (i / 2) + 4f * H(i + 11)), y = 2f + 3.4f * H(i + 13); s.Box(new Vector3(x, y * 2f + 0.3f, 7f * (H(i + 15) - 0.5f)), new Vector3(8.4f + 3f * H(i), 0.8f, 10.4f + 5f * H(i + 4))).Beam(new Vector3(x - e * 3f, y * 2f, 0f), new Vector3(x - e * 7f, 0.5f + y, 2f), 0.6f); }
                // Broken mains and a dead gun, hanging out over the drop.
                for (int i = 0; i < 5; i++) { float x = (i - 2) * 11f + 3f * H(i + 33); s.Tube(new[] { new Vector3(x, -2f, 6f), new Vector3(x + 0.6f, 3f, 5f), new Vector3(x + 2f, 4.4f + 2f * H(i + 35), 1f) }, new[] { 0.6f, 0.6f, 0.5f }, 6); }
                if (kind == 1) s.Lump(new Vector3(-9f, 3.6f, -4f), new Vector3(2.6f, 1.8f, 2.6f), Quaternion.identity, 0.03f, 8, 5).Rod(new Vector3(-9.6f, 4.2f, -5f), new Vector3(-11.5f, 6.4f, -12f), 0.42f, 7).Rod(new Vector3(-8.4f, 4.2f, -5f), new Vector3(-10.3f, 6.4f, -12f), 0.42f, 7);
            });
            Act01A.Weld(on, "moon-beacons-" + kind, Look.Glow(new Color(1f, 0.22f, 0.12f), 1.8f), s => { for (int i = 0; i < 3; i++) s.Box(new Vector3((i - 1) * 21f + 4f * H(i), 6f + 2f * H(i + 2), 2f), Vector3.one * 0.5f); });
        }

        protected override void Step(float dt)
        {
            near = Mathf.MoveTowards(near, wantNear, dt * ease);
            for (int i = 0; i < parts.Length; i++)
            {
                at[i] -= Rail * dt;
                if (at[i] < Gone) at[i] += Count * Long;
                float up = i % 2 == 0 ? 1f : -1f, breath = 2.2f * Mathf.Sin(Age * 0.5f + at[i] * 0.03f), far = near >= 0f ? Mathf.Lerp(25f, 14f, near) : Mathf.Lerp(25f, 72f, -near);
                parts[i].localPosition = Bend(at[i]) + new Vector3(0f, up * (far + breath * (1f - Mathf.Abs(near))), at[i]);
                parts[i].localRotation = Quaternion.Euler(0f, 0f, up > 0f ? 180f : 0f);
            }
        }

        protected override void OnDestroy() { if (live == this) live = null; }
    }

    /// <summary>
    /// The stage's set piece. The halves come together and the light goes out. Out of the dark a light flares, and two seconds
    /// after it a wall of rock comes through on your side; then once more; and then they part on a blaze of open sky.
    /// </summary>
    public sealed class MoonEclipse : StageScene
    {
        const float Lit = 4.4f, Again = 7.5f, Part = 10.4f, Pace = 46f;
        MeshRenderer sun, core;
        int step;

        public static void Create(Game g)
        {
            var m = Begin<MoonEclipse>(g, "Moon Eclipse");
            m.sun = MeshKit.Child(m.transform, "Light", Look.HaloCard, Look.Halo(new Color(1f, 0.78f, 0.4f), 1f), Vector3.zero, Vector3.zero, 1f).GetComponent<MeshRenderer>();
            m.core = MeshKit.Child(m.transform, "Heart", Look.HaloCard, Look.Halo(new Color(1f, 0.95f, 0.85f), 1f), Vector3.zero, Vector3.zero, 1f).GetComponent<MeshRenderer>();
            Haze.Over(g, new Color(0.15f, 0.15f, 0.2f), 45f, 180f, 0f);
            m.Step(0f);
        }

        void Dark(float seconds) => Haze.Shift(new Color(0.012f, 0.012f, 0.02f), 2f, 34f, 1f, seconds, 1.5f);
        void Wall()
        {
            ObstacleLook rock = ObstacleLook.Of(16, Skin.Stone);
            Obstacle o = Obstacles.Block(G.HazardRoot, rock, Pace, G.Player.Angle, 80f);
            o.Dress((on, i) => Act01A.Weld(on, "eclipse-wall", Skins.Grown(Surface.Rock, new Color(0.4f, 0.38f, 0.42f), 0.8f, 0.1f), s =>
            {
                // x runs out along the middle of the half it fills.
                const int n = 9;
                float half = 80f * Mathf.Deg2Rad;
                for (int k = 0; k < n; k++) Yard.Tooth(s, Mathf.Lerp(-half, half, k / (float)n), Mathf.Lerp(-half, half, (k + 1f) / n), 0.3f + 0.12f * Forms.Hash(k, 2), 0.75f, 1.9f, 0.6f, k + 60);
            }), true);
            G.AddHazard(o);
        }

        protected override void Step(float dt)
        {
            void At(int n, float when, Action act) { if (step == n && Age >= when) { step++; act(); } }
            At(0, 0f, () => { MoonHalves.Close(1f, 0.28f); AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.35f); });
            At(1, 1.2f, () => Dark(3.1f));
            At(2, Lit - 0.35f, Wall);
            At(3, Lit, Flare);
            At(4, Lit + 1f, () => AudioHub.I.Play(Sfx.Ping, 0.7f, 0.6f));
            At(5, Lit + 1.05f, () => Dark(2f));
            At(6, Lit + 1.8f, () => AudioHub.I.Play(Sfx.Ping, 0.8f, 0.6f));
            At(7, Again - 0.35f, Wall);
            At(8, Again, Flare);
            At(9, Again + 1f, () => AudioHub.I.Play(Sfx.Ping, 0.7f, 0.6f));
            At(10, Again + 1.05f, () => Dark(1.8f));
            At(11, Again + 1.8f, () => AudioHub.I.Play(Sfx.Ping, 0.8f, 0.6f));
            At(12, Part, () =>
            {
                MoonHalves.Close(-1f, 0.7f);
                Haze.Shift(new Color(0.62f, 0.45f, 0.2f), 40f, 210f, 0.7f, 1.6f, 4f);
                Juice.I.Flash(new Color(1f, 0.85f, 0.55f), 0.45f);
                Juice.I.Shake(0.4f);
                AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.5f);
            });
            At(13, Part + 5f, () => MoonHalves.Close(0f, 0.2f));
            float Beat(float when) => Age < when ? 0f : Mathf.Clamp01((Age - when) * 5f) * Mathf.Exp(-Mathf.Max(0f, Age - when - 0.5f) * 1.6f);
            float flare = Mathf.Max(Beat(Lit), Beat(Again)), blaze = Age < Part ? 0f : Mathf.Clamp01((Age - Part) * 2f) * (1f - Tunnel.EaseInOut((Age - Part - 2.5f) / 4f)), k = Mathf.Max(flare, blaze);
            float z = 112f;
            sun.transform.localPosition = core.transform.localPosition = Bend(z) * 0.4f + new Vector3(0f, 0f, z);
            sun.transform.localScale = new Vector3(260f, 60f + 160f * blaze, 1f) * (0.6f + 0.4f * k);
            core.transform.localScale = Vector3.one * (26f + 40f * k);
            sun.enabled = core.enabled = k > 0.01f;
            Look.Fade(sun, new Color(1f, 0.74f, 0.36f) * (0.75f * k), Color.black, 0.999f);
            Look.Fade(core, new Color(1f, 0.93f, 0.8f) * (0.9f * k), Color.black, 0.999f);
            if (Age > Part + 8f) Destroy(gameObject);
        }

        void Flare()
        {
            Haze.Shift(new Color(0.3f, 0.23f, 0.14f), 12f, 125f, 0.95f, 0.8f, 7f);
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.6f);
        }
    }

    // ================================================================ 17

    /// <summary>
    /// The supply line itself: two armoured tracks wound round the lane like a screw, with freight standing on them. You fly in
    /// one of the two channels between them and the screw turns you as it goes. At a crossing the lamps are green until a train
    /// is routed over your channel; then they go red, and its hulls run across from track to track with the other channel clear.
    /// </summary>
    public sealed class TwinRails : Hazard
    {
        const float First = 150f, Len = 4.2f, HalfWide = 0.4f, Low = 5.7f, Lead = 1.1f, Tail = 0.7f, Seen = 2.25f, Across = 0.62f;
        static readonly Color Bed = new Color(0.27f, 0.25f, 0.31f), Freight = new Color(0.4f, 0.36f, 0.42f), Signal = new Color(0.25f, 1f, 0.45f), Stop = new Color(1f, 0.12f, 0.06f);
        sealed class Crossing { public float S; public int Side; public Transform T, Train; public readonly List<Transform> Cars = new List<Transform>(); public readonly List<MeshRenderer> Lamps = new List<MeshRenderer>(); public bool Gone; }
        readonly List<Crossing> crossings = new List<Crossing>();
        readonly List<(Transform T, float S)> chunks = new List<(Transform, float)>();
        readonly List<(Transform T, float S, int Strand)> cars = new List<(Transform, float, int)>();
        float[] phi;
        float speed, flown, end, built, hurt, scored;

        /// <summary>legs: how many seconds each part of the screw lasts and how fast it turns. trains: when each crossing arrives.</summary>
        public static TwinRails Create(Game g, float speed, (float seconds, float turn)[] legs, params float[] trains)
        {
            var go = new GameObject("Twin Rails");
            go.transform.SetParent(g.HazardRoot, false);
            var r = go.AddComponent<TwinRails>();
            r.speed = speed;
            var all = new List<float>();
            float a = g.Player.Angle + Mathf.PI * 0.5f, rate = 0f, total = Lead;
            void Lay(float seconds, float turn) { int n = Mathf.RoundToInt(seconds * speed); for (int i = 0; i < n; i++) { rate = Mathf.MoveTowards(rate, turn, 2.2f / speed); all.Add(a += rate / speed); } }
            Lay(Lead, 0f);
            foreach ((float seconds, float turn) in legs) { Lay(seconds, turn); total += seconds; }
            Lay(Tail, 0f);
            r.phi = all.ToArray();
            r.end = all.Count;
            foreach (float t in trains) r.crossings.Add(new Crossing { S = (Lead + t) * speed });
            for (int i = 0; i < 2; i++) for (float s = 7f; s < r.end - 12f; s += 13.5f) r.cars.Add((r.Car(go.transform, i + (int)s), s + i * 5f, i));
            r.Draw();
            return r;
        }

        float Phi(float s) => phi[Mathf.Clamp(Mathf.RoundToInt(s), 0, phi.Length - 1)];

        Transform Chunk(Transform on, int n)
        {
            Transform t = Smith.Node(on, "Track");
            for (int e = 0; e < 2; e++)
            {
                Transform side = Smith.Node(t, "Strand");
                side.localRotation = Forge.Turn(e * 180f);
                Act01A.Weld(side, "rail-bed", Yard.Plate(Bed, 2.4f), s =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float a = Mathf.Lerp(-HalfWide, HalfWide, (i + 0.5f) / 4f);
                        s.Box(Yard.At(a, 8.3f, 0f), new Vector3(0.9f, 1.72f, Len * 1.02f), Forge.Turn(a * Mathf.Rad2Deg));
                        s.Box(Yard.At(a, 7.55f, -Len * 0.25f), new Vector3(0.4f, 1.6f, 0.7f), Forge.Turn(a * Mathf.Rad2Deg)).Box(Yard.At(a, 7.55f, Len * 0.25f), new Vector3(0.4f, 1.6f, 0.7f), Forge.Turn(a * Mathf.Rad2Deg));
                    }
                });
                Act01A.Weld(side, "rail-steel", Yard.Plate(new Color(0.36f, 0.35f, 0.42f), 1.6f), s =>
                {
                    foreach (float a in new[] { -0.31f, -0.12f, 0.12f, 0.31f }) s.Beam(Yard.At(a, 7.2f, -Len * 0.51f), Yard.At(a, 7.2f, Len * 0.51f), 0.24f);
                    for (int k = -1; k <= 1; k += 2) s.Box(Yard.At(k * HalfWide, 7.9f, 0f), new Vector3(1.9f, 0.3f, Len * 0.96f), Forge.Turn(k * HalfWide * Mathf.Rad2Deg));
                });
                // A warning strip down both edges: this is where it kills.
                Act01A.Weld(side, "rail-edge", Look.Glow(Yard.Hot, 1.35f), s => { for (int k = -1; k <= 1; k += 2) s.Beam(Yard.At(k * HalfWide * 1.03f, 7f, -Len * 0.36f), Yard.At(k * HalfWide * 1.03f, 7f, Len * 0.3f), 0.13f); });
                if (n % 4 == 0) Act01A.Weld(side, "rail-pier", Yard.Plate(Yard.Iron, 2.4f), s =>
                {
                    for (int k = -1; k <= 1; k += 2) s.Beam(Yard.At(k * 0.32f, 8.6f), Yard.At(k * 0.16f, 21f), 0.7f);
                    for (int k = 0; k < 3; k++) s.Beam(Yard.At((k % 2 == 0 ? 0.3f : -0.3f) * 0.8f, 10f + 3.4f * k), Yard.At((k % 2 == 0 ? -0.3f : 0.3f) * 0.6f, 13.4f + 3.4f * k), 0.4f);
                    s.Beam(Yard.At(-0.36f, 9f), Yard.At(0.36f, 9f), 0.8f);
                });
            }
            return t;
        }

        /// <summary>One armoured freight hull, standing on the inner side of its track; its length lies along the lane.</summary>
        Transform Car(Transform on, int n)
        {
            Transform t = Smith.Node(on, "Freight Hull");
            Freighter(t, n % 3, 9.4f);
            return t;
        }

        public static void Freighter(Transform t, int kind, float length)
        {
            float h = length * 0.5f;
            Vector3[] Frame(float z, float k) => new[] { new Vector3(7f, -2.1f * k, z), new Vector3(7f, 2.1f * k, z), new Vector3(6.3f, 2.1f * k, z), new Vector3(5.75f + (1f - k), 1.3f * k, z), new Vector3(5.75f + (1f - k), -1.3f * k, z), new Vector3(6.3f, -2.1f * k, z) };
            Act01A.Weld(t, "freight-hull-" + kind + length, Yard.Plate(Freight * (1f - 0.17f * kind), 2.6f), s =>
            {
                Forms.Loft(s, new[] { Frame(-h, 0.72f), Frame(-h + 0.9f, 1f), Frame(h - 0.9f, 1f), Frame(h, 0.72f) });
                for (int i = 0; i < 4; i++) { float z = Mathf.Lerp(-h + 1.5f, h - 1.5f, i / 3f); s.Box(new Vector3(6.2f, 0f, z), new Vector3(1.15f, 4.4f, 0.35f)); }
            });
            Act01A.Weld(t, "freight-iron-" + kind + length, Yard.Plate(Yard.Dark, 1.8f), s =>
            {
                if (kind == 0) s.Box(new Vector3(5.8f, 0f, 0f), new Vector3(0.4f, 1.5f, h * 1.1f));
                if (kind == 1) for (int i = -1; i <= 1; i++) s.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.75f, 0f), new Vector2(0.62f, 0.5f), new Vector2(0f, 0.6f) }, 8, new Vector3(5.8f, 0f, i * h * 0.55f), Quaternion.Euler(0f, 0f, 90f));
                if (kind == 2) for (int i = -1; i <= 1; i += 2) s.Rod(new Vector3(6f, i * 0.9f, -h * 0.8f), new Vector3(6f, i * 0.9f, h * 0.8f), 0.34f, 7);
                s.Rod(new Vector3(6.6f, 0f, -h - 1.2f), new Vector3(6.6f, 0f, -h + 0.2f), 0.3f, 6);
                for (int i = -1; i <= 1; i += 2) for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(7.05f, i * 1.55f, k * h * 0.62f), new Vector3(0.4f, 0.5f, 2.2f));
            });
            Act01A.Weld(t, "freight-lamps" + length, Look.Glow(Yard.Gold, 1.5f), s => { for (int i = -1; i <= 1; i += 2) s.Box(new Vector3(6.3f, i * 1.25f, -h - 0.02f), new Vector3(0.3f, 0.3f, 0.12f)); });
        }

        void Raise(Crossing c)
        {
            c.T = Smith.Node(transform, "Crossing");
            // The bridge the train runs on lies outside your lane; the hulls hang inward from it, across it.
            Act01A.Weld(c.T, "crossing-bridge", Yard.Plate(Bed * 1.2f, 2.4f), s =>
            {
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Tunnel.TwoPi / 24f, b = (i + 1) * Tunnel.TwoPi / 24f;
                    if (Mathf.Abs(Tunnel.Delta(a, 0f)) < 0.3f || Mathf.Abs(Tunnel.Delta(a, Mathf.PI)) < 0.3f) continue;
                    foreach (float z in new[] { -1.4f, 1.4f }) s.Beam(Yard.At(a, 10.6f, z), Yard.At(b, 10.6f, z), 0.4f).Beam(Yard.At(a, 11.7f, z), Yard.At(b, 11.7f, z), 0.3f);
                    s.Beam(Yard.At(a, 10.6f, -1.4f), Yard.At(b, 11.7f, -1.4f), 0.22f).Beam(Yard.At(a, 10.7f, -1.4f), Yard.At(a, 10.7f, 1.4f), 0.32f);
                }
            });
            for (int i = 0; i < 4; i++)
            {
                float a = (i < 2 ? 1f : -1f) * Mathf.PI * 0.5f + (i % 2 == 0 ? 1f : -1f) * 0.98f;
                Act01A.Weld(c.T, "signal-post-" + i, Yard.Plate(Yard.Dark, 1.4f), s => s.Beam(Yard.At(a, 10.6f, -2f), Yard.At(a, 6.9f, -2f), 0.3f).Box(Yard.At(a, 6.8f, -2f), new Vector3(1.5f, 0.9f, 0.4f), Forge.Turn(a * Mathf.Rad2Deg)));
                c.Lamps.Add(MeshKit.Child(c.T, "Signal", MeshKit.Octa(0.3f, 0.3f, 0.2f), Look.Glow(Signal, 2f), Yard.At(a, 6.8f, -2.3f), Vector3.zero).GetComponent<MeshRenderer>());
            }
            c.Train = Smith.Node(c.T, "Train");
        }

        void Couple(Crossing c)
        {
            for (int i = 0; i < 5; i++)
            {
                Transform car = Smith.Node(c.Train, "Hull"), across = Smith.Node(car, "Across");
                across.localPosition = new Vector3(1.5f, 0f, 0f);
                Act01A.Weld(car, "crossing-hanger", Yard.Plate(Yard.Iron, 1.6f), s => s.Box(new Vector3(9.6f, 0f, 0f), new Vector3(2.4f, 2.4f, 1.6f)));
                across.localRotation = Quaternion.Euler(-90f, 0f, 0f);      // its length lies along the ring here
                Freighter(across, i % 3, 5.6f);
                Act01A.Weld(car, "crossing-heat", Look.Glow(Yard.Hot, 1.5f), s => s.Beam(new Vector3(7.5f, -2.3f, -2.2f), new Vector3(7.5f, 2.3f, -2.2f), 0.16f));
                c.Cars.Add(car);
            }
        }

        void Draw()
        {
            while (built < end && First + built - flown < 162f) { Transform t = Chunk(transform, chunks.Count); chunks.Add((t, built)); built += Len; }
            foreach (var c in chunks)
            {
                if (c.T == null) continue;
                float z = First + c.S - flown;
                if (z < -18f) { Destroy(c.T.gameObject); continue; }
                c.T.localPosition = new Vector3(0f, 0f, z);
                c.T.localRotation = Forge.Turn(Phi(c.S) * Mathf.Rad2Deg);
            }
            foreach (var c in cars)
            {
                if (c.T == null) continue;
                float s = c.S + flown * 0.05f, z = First + s - flown;
                bool show = z < 170f && z > -20f && s < end;
                if (c.T.gameObject.activeSelf != show) c.T.gameObject.SetActive(show);
                if (!show) continue;
                float a = Phi(s) + c.Strand * Mathf.PI;
                c.T.localPosition = new Vector3(0f, 0f, z);
                c.T.localRotation = Forge.Turn(a * Mathf.Rad2Deg);
            }
        }

        public override void Tick(float dt, Game game)
        {
            flown += speed * dt;
            hurt -= dt;
            Draw();
            PlayerShip ship = game.Player;
            foreach (Crossing c in crossings)
            {
                float z = First + c.S - flown, t = z / speed;
                if (c.Gone || z > 162f) continue;
                if (c.T == null) Raise(c);
                c.T.localPosition = new Vector3(0f, 0f, z);
                float a = Phi(c.S);
                c.T.localRotation = Forge.Turn(a * Mathf.Rad2Deg);
                if (c.Side == 0 && t < Seen)
                {
                    c.Side = Tunnel.Delta(a, ship.Angle) >= 0f ? 1 : -1;
                    Couple(c);
                    foreach (MeshRenderer l in c.Lamps) if (Mathf.Sign(l.transform.localPosition.y) == c.Side) l.sharedMaterial = Look.Glow(Stop, 2.4f);
                    AudioHub.I.Play(Sfx.Warning, 0.8f, 0.8f);
                }
                if (c.Side != 0)
                {
                    // In from behind the one track, over the channel, and on: it never stops.
                    float head = Mathf.Lerp(0.2f, Mathf.PI + 0.5f, Mathf.InverseLerp(Seen, 0.75f, t)) + Mathf.Max(0f, 0.75f - t) * 0.35f;
                    for (int i = 0; i < c.Cars.Count; i++)
                    {
                        float at = head - 0.4f - i * 0.79f;
                        bool show = at > -0.1f && at < Mathf.PI + 0.1f;
                        if (c.Cars[i].gameObject.activeSelf != show) c.Cars[i].gameObject.SetActive(show);
                        c.Cars[i].localRotation = Forge.Turn(c.Side * at * Mathf.Rad2Deg);
                    }
                    if (t < 0.85f && t > -0.3f) Juice.I.Shake(0.02f);
                }
                if (z < -18f) { c.Gone = true; Destroy(c.T.gameObject); }
            }
            float here = flown - First + ship.Position.z;
            if (ship.Alive && hurt <= 0f && Hit(new Vector2(ship.Position.x, ship.Position.y), here, HullHalf, true)) { hurt = 0.6f; game.PlayerCrash(); }
            if (here > 0f && (scored += dt) > 1f) { scored = 0f; if (ship.Alive) game.AddScore(100, ship.Position); }
            if (First + end - flown < -20f) Remove();
        }

        bool Hit(Vector2 p, float s, float hull, bool trains)
        {
            float d = p.magnitude;
            if (d < Low - hull || s < 0f || s > built) return false;
            float a = Mathf.Atan2(p.y, p.x), w = hull / Mathf.Max(1f, d), off = Tunnel.Delta(Phi(s), a);
            if (Mathf.Min(Mathf.Abs(off), Mathf.PI - Mathf.Abs(off)) < HalfWide + 0.02f + w) return true;
            if (trains && d > 7.1f - hull) foreach (Crossing c in crossings) if (c.Side != 0 && Mathf.Abs(c.S - s) < 2.2f + hull && Mathf.Sign(off) == c.Side) return true;
            return false;
        }

        public override bool Threatens(float angle, float within)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Tunnel.RingRadius;
            float here = flown - First;
            for (float t = 0f; t <= Mathf.Min(within, 0.4f); t += 0.1f) if (Hit(p, here + t * speed, HullHalf + 0.1f, false)) return true;
            foreach (Crossing c in crossings)
                if (c.Side != 0 && c.S > here - 3f && c.S < here + within * speed + 3f && Mathf.Sign(Tunnel.Delta(Phi(c.S), angle)) == c.Side) return true;
            return false;
        }

        public override float LaneAt(float angle)
        {
            float here = flown - First;
            if (here < -speed * 0.8f || here > end) return float.NaN;
            float a = Phi(here + speed * 0.12f), side = Tunnel.Delta(a, angle) >= 0f ? 1f : -1f;
            foreach (Crossing c in crossings) if (c.Side == (int)side && c.S > here - 3f && c.S < here + speed * 1.7f) return float.NaN;
            return Tunnel.Wrap(a + side * Mathf.PI * 0.5f);
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Hit(b, flown - First + zz, 0f, true)) return false;
            Effects.I.Sparks(b, Yard.Gold, 1);
            return true;
        }
    }

    /// <summary>People, very simply: a suit, a pack and a dark visor. Feet at the origin, facing +z, about 2.2 tall standing.</summary>
    static class Crew
    {
        public static void Seated(Sculpt suit, Sculpt visor, Vector3 at, Quaternion q, float lean)
        {
            Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z);
            Quaternion t = q * Quaternion.Euler(lean, 0f, lean * 0.4f);
            suit.Box(P(0f, 1.05f, -0.1f), new Vector3(0.62f, 0.8f, 0.4f), t).Box(P(0f, 0.62f, 0.22f), new Vector3(0.56f, 0.24f, 0.75f), q);
            for (int s = -1; s <= 1; s += 2) suit.Beam(P(s * 0.19f, 0.6f, 0.58f), P(s * 0.19f, 0f, 0.62f), 0.2f).Beam(P(s * 0.38f, 1.3f, -0.05f), P(s * 0.24f, 0.8f, 0.45f), 0.17f);
            suit.Lump(P(0f, 1.66f, -0.04f + lean * 0.008f), new Vector3(0.27f, 0.29f, 0.28f), t, 0f, 8, 5);
            visor.Box(P(0f, 1.66f, 0.2f + lean * 0.01f), new Vector3(0.34f, 0.2f, 0.12f), t);
        }

        public static void Kneeling(Sculpt suit, Sculpt visor, Vector3 at, Quaternion q, float bend)
        {
            Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z);
            Quaternion t = q * Quaternion.Euler(bend, 0f, 0f);
            suit.Box(P(0f, 0.98f, 0.12f), new Vector3(0.66f, 0.85f, 0.42f), t).Box(P(0f, 1.1f, -0.24f), new Vector3(0.5f, 0.66f, 0.26f), t);
            suit.Beam(P(-0.2f, 0.62f, 0f), P(-0.22f, 0.12f, 0.12f), 0.26f).Beam(P(-0.22f, 0.12f, 0.12f), P(-0.22f, 0.08f, -0.55f), 0.22f);
            suit.Beam(P(0.2f, 0.62f, 0f), P(0.24f, 0.6f, 0.6f), 0.26f).Beam(P(0.24f, 0.6f, 0.6f), P(0.24f, 0f, 0.6f), 0.22f);
            for (int s = -1; s <= 1; s += 2) suit.Beam(P(s * 0.38f, 1.3f, 0.2f), P(s * 0.3f, 0.85f, 0.62f), 0.19f).Beam(P(s * 0.3f, 0.85f, 0.62f), P(s * 0.06f, 0.5f, 1.05f), 0.16f);
            suit.Lump(P(0f, 1.6f, 0.34f), new Vector3(0.29f, 0.3f, 0.3f), t, 0f, 8, 5);
            visor.Box(P(0f, 1.58f, 0.58f), new Vector3(0.36f, 0.22f, 0.14f), t);
        }
    }

    /// <summary>
    /// The stage's set piece: the convoy you have been dodging draws level. Hull after sealed hull goes by, and then one with its
    /// side armour gone: a troop deck, three rows of it, every seat taken, frost on all of them, nobody moving.
    /// </summary>
    public sealed class DeadTrain : StageScene
    {
        const float Car = 21f, X = -14.6f;
        const int Deck = 3, Count = 7;
        Transform train, deck;
        MeshRenderer lamp;
        float head = 150f;

        public static void Create(Game g)
        {
            var d = Begin<DeadTrain>(g, "Dead Train");
            d.train = Smith.Node(d.transform, "Convoy");
            for (int i = 0; i < Count; i++)
            {
                Transform t = Smith.Node(d.train, "Hull", new Vector3(0f, 0f, i * Car));
                if (i == Deck) d.TroopDeck(t); else Sealed(t, i);
                Undercarriage(t);
            }
            d.Step(0f);
        }

        static void Undercarriage(Transform t)
        {
            Act01A.Weld(t, "convoy-under", Yard.Plate(Yard.Dark, 2f), s =>
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Beam(new Vector3(k * 3f, -5.4f, -Car * 0.5f), new Vector3(k * 3f, -5.4f, Car * 0.5f), 0.7f);
                    for (int i = -1; i <= 1; i += 2) s.Box(new Vector3(k * 3f, -4.7f, i * Car * 0.3f), new Vector3(1.1f, 1.2f, 5f));
                }
                for (int i = 0; i < 7; i++) s.Box(new Vector3(0f, -5.9f, (i - 3) * 3f), new Vector3(9f, 0.4f, 0.8f));
                s.Rod(new Vector3(0f, -3.4f, -Car * 0.5f - 0.2f), new Vector3(0f, -3.4f, -Car * 0.5f + 2f), 0.5f, 6);
            });
            Act01A.Weld(t, "convoy-tail", Look.Glow(new Color(1f, 0.16f, 0.08f), 1.5f), s => { for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * 3.4f, 2.6f, -Car * 0.5f + 0.9f), new Vector3(0.5f, 0.5f, 0.2f)); });
        }

        static Vector3[] Frame(float z, float k) => new[] { new Vector3(-4.4f * k, -4f * k, z), new Vector3(4.4f * k, -4f * k, z), new Vector3(4.9f * k, 0f, z), new Vector3(3.6f * k, 4.2f * k, z), new Vector3(-3.6f * k, 4.2f * k, z), new Vector3(-4.9f * k, 0f, z) };

        static void Sealed(Transform t, int n)
        {
            int kind = n % 3;
            Act01A.Weld(t, "convoy-hull-" + kind, Yard.Plate(new Color(0.23f, 0.2f, 0.29f) * (1f - 0.14f * kind), 4f), s =>
            {
                Forms.Loft(s, new[] { Frame(-9.4f, 0.82f), Frame(-8.6f, 1f), Frame(8.6f, 1f), Frame(9.4f, 0.82f) });
                for (int i = 0; i < 5; i++) s.Box(new Vector3(4.3f, 2f, (i - 2) * 3.5f), new Vector3(0.7f, 4.4f, 3f), Quaternion.Euler(0f, 0f, 17f)).Box(new Vector3(4.7f, -2.1f, (i - 2) * 3.5f), new Vector3(0.6f, 3.8f, 3.1f), Quaternion.Euler(0f, 0f, -7f));
            });
            Act01A.Weld(t, "convoy-iron-" + kind, Yard.Plate(Yard.Iron, 2.6f), s =>
            {
                if (kind == 0) { s.Lathe(new[] { new Vector2(0f, 0f), new Vector2(2.2f, 0f), new Vector2(1.9f, 1.2f), new Vector2(0f, 1.6f) }, 10, new Vector3(0f, 4.2f, 2f), Quaternion.identity); for (int k = -1; k <= 1; k += 2) s.Rod(new Vector3(k * 0.6f, 5f, 1f), new Vector3(k * 0.6f, 5.8f, -5.5f), 0.26f, 7); }
                if (kind == 1) for (int i = -1; i <= 1; i++) s.Lump(new Vector3(0f, 4.2f, i * 5f), new Vector3(2.4f, 1.2f, 2.1f), Quaternion.identity, 0.02f, 9, 5);
                if (kind == 2) s.Box(new Vector3(0f, 4.7f, 0f), new Vector3(3f, 1.1f, 14f)).Rod(new Vector3(2.6f, 3.9f, -8f), new Vector3(2.6f, 3.9f, 8f), 0.35f, 7);
            });
            Act01A.Weld(t, "convoy-mark", Skins.Of(Surface.Hazard, new Color(0.42f, 0.32f, 0.1f), 2.2f, 0.06f), s => s.Box(new Vector3(5.15f, -0.1f, 0f), new Vector3(0.2f, 0.5f, 16f)));
        }

        void TroopDeck(Transform t)
        {
            deck = t;
            var steel = new Sculpt(); var seats = new Sculpt(); var suits = new Sculpt(); var visors = new Sculpt(); var lights = new Sculpt(); var frost = new Sculpt();
            // The shell: floor, roof and far wall; its near side shot away, the stumps of the frames still standing.
            Vector3[] a = Frame(-9.4f, 1f), b = Frame(9.4f, 1f);
            steel.Face(a[0], a[1], b[1], b[0], Vector3.down).Face(a[3], a[4], b[4], b[3], Vector3.up).Face(a[4], a[5], b[5], b[4], Vector3.left).Face(a[5], a[0], b[0], b[5], Vector3.left);
            steel.Box(new Vector3(0f, -3.9f, 0f), new Vector3(8.6f, 0.4f, 18.6f)).Box(new Vector3(0f, 4.2f, 0f), new Vector3(7.4f, 0.5f, 18.6f)).Box(new Vector3(-4.2f, 0f, 0f), new Vector3(0.4f, 8f, 18.6f)).Box(new Vector3(0f, 0f, 9.3f), new Vector3(8.4f, 8f, 0.4f));
            for (int i = 0; i < 7; i++)
            {
                float z = (i - 3) * 3f, top = 1.2f + 1.6f * Forms.Hash(i, 3);
                steel.Beam(new Vector3(4.5f, -3.8f, z), new Vector3(4.9f, -3.8f + 0.9f * Forms.Hash(i, 1), z), 0.35f).Beam(new Vector3(3.7f, 4.1f, z), new Vector3(4.4f, 4.1f - top, z), 0.32f);
            }
            Forms.Put(t, "Shell", steel, Yard.Plate(new Color(0.2f, 0.185f, 0.25f), 3.4f));
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 9; i++)
                {
                    Vector3 at = new Vector3(2.5f - row * 2.3f, -3.6f + row * 1.35f, (i - 4) * 1.95f);
                    Quaternion q = Quaternion.Euler(0f, 90f, 0f);
                    seats.Box(at + new Vector3(-0.42f, 1.05f, 0f), new Vector3(0.22f, 1.9f, 1.1f)).Box(at + new Vector3(0.12f, 0.42f, 0f), new Vector3(1f, 0.2f, 1.1f));
                    if (i == 0) seats.Box(new Vector3(at.x - 0.2f, at.y - 0.6f, 0f), new Vector3(2.2f, 1.2f, 17.8f));
                    Crew.Seated(suits, visors, at, q, 4f + 20f * Forms.Hash(row * 9 + i, 5) * (Forms.Hash(i, row) > 0.7f ? 1f : 0.3f));
                    if (Forms.Hash(i, row + 7) > 0.35f) frost.Lump(at + new Vector3(0.2f, 1.42f, 0.05f), new Vector3(0.36f, 0.1f, 0.42f), Quaternion.identity, 0.19f, 6, 4).Lump(at + new Vector3(0.55f, 0.76f, 0f), new Vector3(0.42f, 0.07f, 0.36f), Quaternion.identity, 0.19f, 6, 4);
                }
            for (int i = 0; i < 6; i++) frost.Thorn(new Vector3(3.4f - Forms.Hash(i), 3.9f, (i - 2.5f) * 3f), new Vector3(0f, -0.9f - Forms.Hash(i, 2), 0f), Vector3.zero, 0.14f);
            for (int i = 0; i < 3; i++) lights.Box(new Vector3(0.6f, 3.86f, (i - 1) * 5.6f), new Vector3(0.7f, 0.14f, 3.4f));
            Forms.Put(t, "Seats", seats, Yard.Plate(Yard.Dark * 1.3f, 1.4f));
            Forms.Put(t, "Suits", suits, Look.Lit(new Color(0.5f, 0.53f, 0.6f), 0.22f));
            Forms.Put(t, "Visors", visors, Look.Lit(new Color(0.03f, 0.035f, 0.05f), 0f));
            Forms.Put(t, "Frost", frost, Look.Lit(new Color(0.66f, 0.76f, 0.86f), 0.16f));
            lamp = Forms.Put(t, "Strip Lights", lights, Look.Glow(new Color(0.62f, 0.85f, 1f), 1.7f)).GetComponent<MeshRenderer>();
            Backing(t);
        }

        /// <summary>The cold light on the wall behind them, so that they stand out against it.</summary>
        static void Backing(Transform t) => Forms.Put(t, "Lit Wall", new Sculpt().Box(new Vector3(-3.9f, 1f, 0f), new Vector3(0.1f, 5.4f, 17.6f)), Look.Lit(new Color(0.26f, 0.4f, 0.52f), 0.75f));

        protected override void Step(float dt)
        {
            // Fast out of the dark, slow while the open deck goes by, then away.
            float z = head + Deck * Car, pace = z > 38f ? Mathf.Lerp(5.5f, 66f, Mathf.InverseLerp(38f, 80f, z)) : z > 12f ? 5.5f : Mathf.Lerp(5.5f, 72f, Mathf.InverseLerp(12f, -22f, z));
            head -= pace * dt;
            train.localPosition = new Vector3(X + 0.4f * Mathf.Sin(Age * 0.7f), -0.6f, head);
            for (int i = 0; i < train.childCount; i++) { Transform t = train.GetChild(i); float at = head + i * Car; Vector3 bend = Bend(Mathf.Max(0f, at)) * 0.35f; t.localPosition = new Vector3(bend.x, bend.y, i * Car); }
            train.localRotation = Quaternion.Euler(0f, 0f, -4f);
            deck.localRotation = Quaternion.identity;
            bool dim = Mathf.PerlinNoise(Age * 3.1f, 0.5f) < 0.3f;
            Look.Fade(lamp, new Color(0.62f, 0.85f, 1f) * (dim ? 0.6f : 1.7f), Color.black, 0.999f);
            if (head + Count * Car < -40f) Destroy(gameObject);
        }

        protected override void OnDestroy() => Wrecks.Release(gameObject);
    }

    // ================================================================ 18

    /// <summary>The crystal everything in the Narrows is made of, in clusters.</summary>
    static class Shards
    {
        public static readonly Color Violet = new Color(0.3f, 0.17f, 0.56f), Deep = new Color(0.15f, 0.09f, 0.32f), Cyan = new Color(0.32f, 0.9f, 1f);

        public static void Ready() { }

        /// <summary>One six-sided crystal from a to its point at b, a little skewed, with a chisel tip.</summary>
        public static Sculpt Spar(this Sculpt s, Vector3 a, Vector3 b, float r, int seed)
        {
            Vector3 u = (b - a).normalized, x = Vector3.Cross(u, Mathf.Abs(u.z) < 0.9f ? Vector3.forward : Vector3.up).normalized, y = Vector3.Cross(u, x);
            float turn = seed * 1.3f;
            Vector3[] Ring(float t, float k)
            {
                var p = new Vector3[6];
                for (int i = 0; i < 6; i++) { float q = turn + i * Mathf.PI / 3f, w = r * k * (0.82f + 0.3f * Forms.Hash(seed, i)); p[i] = Vector3.LerpUnclamped(a, b, t) + (x * Mathf.Cos(q) + y * Mathf.Sin(q)) * w; }
                return p;
            }
            float len = (b - a).magnitude, tip = Mathf.Clamp01(1f - r * 1.7f / len);
            Vector3[] end = Ring(1f, 0f);
            for (int i = 0; i < 6; i++) end[i] = b + (x * Mathf.Cos(turn) + y * Mathf.Sin(turn)) * (r * 0.16f * (i < 3 ? 1f : -1f));
            return Forms.Loft(s, new[] { Ring(0f, 0.86f), Ring(0.3f, 1f), Ring(tip, 0.84f), end });
        }

        /// <summary>By the way: groves of it on the canyon walls, taller than a ship, each lit from the root.</summary>
        public static Vector2 Grove(Transform on, int n, float side)
        {
            Sculpt big = new Sculpt(), dark = new Sculpt(), root = new Sculpt();
            for (int i = 0; i < 9; i++)
            {
                float h = Forms.Hash(n, i), k = Forms.Hash(i, n + 3), len = 7f + 13f * h;
                Vector3 at = new Vector3(side * (3f + 4f * k), (i - 4) * 1.9f, 8f * (k - 0.5f)), to = at + new Vector3(-side * len, (i - 4) * 1.5f + 6f * (h - 0.5f), 6f * (k - 0.5f));
                (i % 3 == 0 ? dark : big).Spar(at, to, 0.9f + 1.2f * k, n * 9 + i);
                if (i % 2 == 0) root.Spar(at + new Vector3(-side * 1.4f, 1f, -1f), Vector3.Lerp(at, to, 0.42f) + new Vector3(0f, 1.2f, -1.2f), 0.35f, i + n);
            }
            Forms.Put(on, "Crystals", big, Skins.Of(Surface.Ice, Violet, 5f, 0.12f));
            Forms.Put(on, "Dark Crystals", dark, Skins.Of(Surface.Ice, Deep, 5f, 0.1f));
            Forms.Put(on, "Lit Roots", root, Look.Glow(new Color(0.42f, 0.16f, 1f), 1.2f));
            on.gameObject.AddComponent<OnTheWall>();
            return new Vector2(side * (24f + 4f * Forms.Hash(n, 40)), 6f * Mathf.Sin(n * 2.1f));
        }
    }

    /// <summary>Grows on the canyon, so it goes when the canyon goes: the bonus run after the stage is open space.</summary>
    public sealed class OnTheWall : MonoBehaviour
    {
        void LateUpdate() => transform.localScale = Railscape.I != null && Railscape.I.Active ? Vector3.one : Vector3.zero;
    }

    /// <summary>
    /// Living crystal on ledges of the canyon wall, true to size and on the rail's path like the rock it grows from. In each row,
    /// eight places round the ring: some already grown across, the rest only a bud. A shot that goes by a bud wakes it, and it is
    /// across the ring before the row arrives. So whatever lane you fire down is the lane that closes. Two places in every row
    /// never close, whatever you do.
    /// </summary>
    public sealed class CrystalReef : Hazard
    {
        const float First = 156f, Tip = 0.6f, GrowTime = 0.42f, Latest = 1.0f, Earliest = 2.1f, Depth = 1.3f;
        static readonly Color Rock = new Color(0.1f, 0.1f, 0.17f);
        sealed class Row { public float S, Turn; public string Plan; public Transform T; public readonly float[] Grown = new float[8]; public readonly bool[] Woken = new bool[8]; public readonly Transform[] Spur = new Transform[8], Bud = new Transform[8]; public bool Done, Passed; }
        readonly List<Row> rows = new List<Row>();
        float speed, flown, hurt;
        int note;

        static Vector3 Bend(float z) => Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, z)) : Vector3.zero;

        /// <summary>speed: the canyon's own, for the rows stand in it. every: seconds from row to row.</summary>
        public static CrystalReef Create(Game g, float speed, float every, string[] plan)
        {
            var go = new GameObject("Crystal Reef");
            go.transform.SetParent(g.HazardRoot, false);
            var r = go.AddComponent<CrystalReef>();
            r.speed = speed;
            for (int i = 0; i < plan.Length; i++) r.rows.Add(new Row { S = First + i * every * speed, Plan = plan[i], Turn = g.Player.Angle + (i % 3 - 1) * 0.16f });
            return r;
        }

        void Build(Row r, int n)
        {
            r.T = Smith.Node(transform, "Row");
            for (int i = 0; i < 8; i++)
            {
                Transform at = Smith.Node(r.T, "Place");
                at.localRotation = Forge.Turn((r.Turn + i * Mathf.PI / 4f) * Mathf.Rad2Deg);
                int kind = (i * 3 + n) % 3;
                // The ledge of canyon rock it is rooted in, running back into the wall.
                Transform ledge = Smith.Node(at, "Ledge");
                ledge.localScale = new Vector3(1f + 0.22f * Forms.Hash(n, i + 11), 1f, 1f + 0.8f * Forms.Hash(i, n + 5));
                Act01A.Weld(ledge, "reef-ledge-" + kind, Skins.Grown(Surface.Rock, Rock, 1.7f, 0.04f), s =>
                {
                    for (int k = -1; k <= 1; k++)
                    {
                        float a = k * 0.3f, h = Forms.Hash(k + 1, kind + 20), j = Forms.Hash(kind + 30, k + 1) - 0.5f;
                        Yard.Tooth(s, a - 0.2f, a + 0.2f, 1.58f + 0.14f * h, 2.2f + 0.3f * h, 4.6f + 0.8f * h, 0.9f + 0.6f * h, k + 5 + kind * 7);
                        s.Spar(Yard.At(a + 0.1f * j, 4.2f, 0.9f * j), Yard.At(a * 1.1f, 1.62f + 0.3f * h, 0.45f + 0.4f * j), 0.3f, k + kind * 3 + 50);
                    }
                });
                // The spur grows from its root on the wall, so it is built from there inward.
                Transform spur = r.Spur[i] = Smith.Node(at, "Spur", new Vector3(1.75f, 0f, 0f));
                Act01A.Weld(spur, "reef-spur-" + kind, Skins.Grown(Surface.Ice, Shards.Violet * 1.15f, 0.7f, 0.16f), s =>
                {
                    for (int k = -2; k <= 2; k++)
                    {
                        float a = k * 0.155f, h = Forms.Hash(k + 2, kind), tip = 0.5f + 0.32f * h * (k == 0 ? 0.3f : 1f), z = 0.5f * (Forms.Hash(kind, k + 8) - 0.5f);
                        s.Spar(Yard.At(a * 1.2f, 1.75f, z) - Vector3.right * 1.75f, Yard.At(a * 0.9f + 0.16f * (Forms.Hash(kind, k + 5) - 0.5f), tip, -0.05f - z * 0.4f) - Vector3.right * 1.75f, 0.075f + 0.075f * Forms.Hash(k + 3, kind), k + kind * 5 + 9);
                    }
                });
                Act01A.Weld(spur, "reef-dark-" + kind, Skins.Grown(Surface.Ice, Shards.Deep * 1.2f, 0.6f, 0.12f), s => { for (int k = -1; k <= 2; k++) { float a = (k - 0.5f) * 0.17f; s.Spar(Yard.At(a, 1.75f, 0.14f) - Vector3.right * 1.75f, Yard.At(a * 1.2f, 0.86f + 0.16f * Forms.Hash(k + 6, kind), 0.12f) - Vector3.right * 1.75f, 0.12f, k + 30); } });
                // Hot along the ridges that kill, not one to a crystal.
                Act01A.Weld(spur, "reef-tips-" + kind, Look.Glow(new Color(0.8f, 0.18f, 0.95f), 1.5f), s => { for (int k = -1; k <= 1; k++) { float a = k * 0.26f, h = Forms.Hash(k + 4, kind); s.Spar(Yard.At(a, 1.1f + 0.2f * h, -0.14f) - Vector3.right * 1.75f, Yard.At(a * 0.8f, 0.6f + 0.18f * h, -0.17f) - Vector3.right * 1.75f, 0.026f, k + 3); } });
                Transform bud = r.Bud[i] = Smith.Node(at, "Bud", new Vector3(0.24f * Forms.Hash(n + 7, i), 0f, 0f));
                Act01A.Weld(bud, "reef-bud", Skins.Grown(Surface.Ice, Shards.Violet, 0.5f, 0.2f), s => { for (int k = -2; k <= 2; k++) s.Spar(Yard.At(k * 0.13f, 1.72f), Yard.At(k * 0.1f, 1.3f + 0.1f * Mathf.Abs(k)), 0.07f, k + 14); });
                Act01A.Weld(bud, "reef-bud-light", Look.Glow(Shards.Cyan, 1.5f), s => { for (int k = -1; k <= 1; k++) s.Spar(Yard.At(k * 0.07f, 1.44f, -0.1f), Yard.At(k * 0.05f, 1.26f + 0.05f * Mathf.Abs(k), -0.1f), 0.026f, k + 4); });
                r.Woken[i] = r.Plan[i] == 'x';
                r.Grown[i] = r.Woken[i] ? 1f : 0f;
            }
        }

        static int Place(Row r, float angle) => (int)Mathf.Repeat(Mathf.Round(Tunnel.Delta(r.Turn, angle) / (Mathf.PI / 4f)), 8f);
        static bool Solid(Row r, float angle, float hull)
        {
            for (int e = -1; e <= 1; e++) if (r.Grown[Place(r, angle + e * hull)] > 0.45f) return true;
            return false;
        }

        public override void Tick(float dt, Game game)
        {
            flown += speed * dt;
            hurt -= dt;
            PlayerShip ship = game.Player;
            bool any = false;
            for (int n = 0; n < rows.Count; n++)
            {
                Row r = rows[n];
                if (r.Done) continue;
                any = true;
                float z = r.S - flown;
                if (z > First) break;
                if (r.T == null) Build(r, n);
                // On the rail's path, and square on the ring by the time it is there.
                Vector3 side = (Bend(z) - Bend(0f)) * Mathf.SmoothStep(0f, 1f, z / 14f), way = Bend(z + 4f) - Bend(z);
                r.T.localPosition = new Vector3(side.x, side.y, z);
                r.T.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.LookRotation(new Vector3(way.x, way.y, 4f)), Mathf.Clamp01((z - 6f) / 30f));
                r.T.localScale = Vector3.one * Tunnel.RingRadius;
                for (int i = 0; i < 8; i++)
                {
                    if (r.Woken[i]) r.Grown[i] = Mathf.MoveTowards(r.Grown[i], 1f, dt / GrowTime);
                    float g = Tunnel.EaseOut(r.Grown[i]);
                    if (r.Spur[i].gameObject.activeSelf != g > 0f) r.Spur[i].gameObject.SetActive(g > 0f);
                    r.Spur[i].localScale = new Vector3(Mathf.Max(0.02f, g), Mathf.Lerp(0.3f, 1f, g), Mathf.Lerp(0.3f, 1f, g));
                    r.Bud[i].localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(flown * 0.3f + i));
                }
                if (ship.Alive && hurt <= 0f && Mathf.Abs(z - ship.Position.z) < Depth)
                {
                    float d = ((Vector2)ship.Position).magnitude;
                    if (d > Tunnel.RingRadius * Tip - HullHalf && Solid(r, Tunnel.AngleOf(ship.Position), HullHalf / Mathf.Max(1f, d))) { hurt = 0.6f; game.PlayerCrash(); }
                }
                if (!r.Passed && z < -1f) { r.Passed = true; AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.25f); if (ship.Alive) game.AddScore(200, ship.Position); }
                if (z < -13f) { r.Done = true; Destroy(r.T.gameObject); }
            }
            if (!any) Remove();
        }

        public override bool Threatens(float angle, float within)
        {
            foreach (Row r in rows)
            {
                float z = r.S - flown;
                if (r.Done || z < -Depth) continue;
                return z < speed * within + Depth && r.T != null && Solid(r, angle, HullHalf / Tunnel.RingRadius + 0.03f);
            }
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (Row r in rows)
            {
                float z = r.S - flown, t = z / speed;
                if (r.Done || r.T == null || z < prevZ || z > zz + 0.5f) continue;
                int i = Place(r, angle);
                // Inside the points of the crystal a shot goes through.
                if (r.Grown[i] > 0.45f && Tunnel.ConeRadius(z) > Tunnel.RingRadius * Tip) { Effects.I.Sparks(Tunnel.Point(angle, z), Shards.Cyan, 2); return true; }
                if (r.Woken[i] || t < Latest || t > Earliest) continue;
                int open = 0;
                foreach (bool w in r.Woken) if (!w) open++;
                if (open <= 2) continue;
                r.Woken[i] = true;
                Effects.I.Sparkle(r.Bud[i].TransformPoint(new Vector3(1.4f, 0f, 0f)), Shards.Cyan, 10, 2.2f);
                AudioHub.I.Play(Sfx.Ping, 0.6f, 0.8f + 0.12f * (note++ % 5));
            }
            return false;
        }
    }

    /// <summary>
    /// The stage's set piece. Hold your fire and the walls go still; then the canyon gives back the note of your engine: light
    /// runs down the great crystals either side toward you, column by column. Fire, and it falters.
    /// </summary>
    public sealed class Resonance : StageScene
    {
        const int Count = 16;
        const float Apart = 11f, Span = Count * Apart, Lasts = 12.5f;
        readonly Transform[] columns = new Transform[Count * 2];
        readonly MeshRenderer[] hearts = new MeshRenderer[Count * 2], glows = new MeshRenderer[Count * 2];
        readonly float[] at = new float[Count * 2];
        float still, beat;
        int tone;
        static readonly float[] Notes = { 0.5f, 0.75f, 0.67f, 1f, 0.75f, 0.89f };

        public static void Create(Game g)
        {
            var r = Begin<Resonance>(g, "Resonance");
            for (int i = 0; i < r.columns.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                int n = i / 2;
                r.at[i] = 145f + n * Apart;
                Transform t = r.columns[i] = Smith.Node(r.transform, "Column");
                Forms.Put(t, "Crystal", new Sculpt().Spar(new Vector3(0f, -22f, 0f), new Vector3(-side * 2.5f, 15f + 5f * Forms.Hash(n, i), 0f), 2.1f + 0.7f * Forms.Hash(i, 3), i).Spar(new Vector3(side * 3f, -20f, 2f), new Vector3(side * 1f, 6f + 6f * Forms.Hash(i, 5), 1f), 1.5f, i + 40).Spar(new Vector3(-side * 1.6f, -22f, -1f), new Vector3(-side * 4.6f, -7f, -1f), 1f, i + 70), Skins.Of(Surface.Ice, i % 4 < 2 ? Shards.Violet : Shards.Deep * 1.5f, 6f, 0.12f));
                r.hearts[i] = Forms.Put(t, "Heart", new Sculpt().Spar(new Vector3(-side * 0.6f, -15f, -2.6f), new Vector3(-side * 2.2f, 11f, -2.3f), 0.32f, i + 9).Spar(new Vector3(side * 1.5f, -12f, -1.2f), new Vector3(side * 0.6f, 3f, -1.2f), 0.2f, i + 19), Look.Glow(Shards.Cyan, 1f)).GetComponent<MeshRenderer>();
                r.glows[i] = MeshKit.Child(t, "Glow", Look.HaloCard, Look.Halo(new Color(0.45f, 0.55f, 1f), 1f), new Vector3(-side * 1.4f, -1f, -3.2f), Vector3.zero, 1f).GetComponent<MeshRenderer>();
                r.glows[i].transform.localScale = new Vector3(15f, 44f, 1f);
            }
            r.Step(0f);
        }

        protected override void Step(float dt)
        {
            still = G.Shots.PlayerShotCount > 0 ? Mathf.Max(0f, still - dt * 1.6f) : Mathf.Min(1f, still + dt * 0.8f);
            float heard = Mathf.Lerp(0.35f, 1f, still) * Mathf.Clamp01(Age * 0.5f) * Mathf.Clamp01((Lasts + 2f - Age) * 0.6f);
            beat -= dt;
            if (beat <= 0f && Age > 1.4f && Age < Lasts)
            {
                beat = 0.62f;
                AudioHub.I.Play(Sfx.Ping, 0.35f + 0.5f * still, Notes[tone % Notes.Length] * 0.7f);
                if (tone % 2 == 0) AudioHub.I.Play(Sfx.Ping, 0.3f * still, Notes[(tone + 2) % Notes.Length] * 0.35f);
                tone++;
            }
            for (int i = 0; i < columns.Length; i++)
            {
                at[i] -= Rail * 0.72f * dt;
                if (at[i] < -26f && Age < Lasts - 5f) at[i] += Span;
                float side = i % 2 == 0 ? -1f : 1f, z = at[i];
                columns[i].localPosition = Bend(Mathf.Max(0f, z)) + new Vector3(side * 15.5f, 0f, z);
                float wave = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(z * 0.085f + Age * 5.1f), 4f), near = Mathf.Clamp01((112f - z) / 40f) * Mathf.Clamp01((z + 14f) / 12f), k = heard * near;
                Look.Fade(hearts[i], Color.Lerp(new Color(0.2f, 0.12f, 0.5f), Shards.Cyan * 2f, wave * heard), Color.black, 0.999f);
                glows[i].enabled = k * wave > 0.01f;
                Look.Fade(glows[i], Color.Lerp(new Color(0.35f, 0.2f, 0.9f), new Color(0.3f, 0.75f, 0.95f), wave) * (0.42f * wave * k), Color.black, 0.999f);
            }
            if (Age > Lasts + 8f) Destroy(gameObject);
        }
    }

    // ================================================================ 19

    /// <summary>
    /// The two lines of battle this stage is flown between: Hask red to the left, Concord blue to the right, near enough to see
    /// the gun decks. They fire over and under you without a pause, until the order comes; then ship after ship falls silent
    /// from the far end of the line to the near one, and their running lights go white.
    /// </summary>
    public sealed class FleetLine : StageScene
    {
        const int Each = 5, Bolts = 26;
        const float Apart = 40f, Gone = -46f;
        static FleetLine live;
        sealed class Ship { public Transform T; public int Side; public float Z, X, Y, Next; public bool Quiet; public MeshRenderer White; }
        sealed class Tracer { public Transform T; public Vector3 At, Vel; public float Left; }
        readonly List<Ship> ships = new List<Ship>();
        readonly List<Tracer> tracers = new List<Tracer>();
        float hushed = -1f;

        public static void Create(Game g)
        {
            live = Begin<FleetLine>(g, "Fleet Line");
            for (int i = 0; i < Each * 2; i++)
            {
                int side = i % 2;
                float len = 44f + 7f * Forms.Hash(i, 2);
                var s = new Ship { Side = side, X = 27f + 5f * Forms.Hash(i, 4), Y = -5f + 10f * Forms.Hash(i, 6), Z = 165f + (i / 2 + side * 0.5f) * Apart, Next = Random.value };
                s.T = Smith.Node(live.transform, "Ship of the Line");
                Transform hull = Yard.Warship(s.T, side, i / 2 + 2, len);
                hull.localRotation = Quaternion.Euler(0f, 180f, side == 0 ? 14f : -14f) * hull.localRotation;
                s.White = MeshKit.Child(s.T, "Truce Light", Look.HaloCard, Look.Halo(Color.white, 1f), new Vector3(side == 0 ? 5f : -5f, 5f, -9f), Vector3.zero, 5f).GetComponent<MeshRenderer>();
                s.White.enabled = false;
                live.ships.Add(s);
            }
            for (int i = 0; i < Bolts; i++)
            {
                bool red = i % 2 == 0;
                // Drawn out to a point behind.
                Transform t = Blaze.Shot(live.transform, "Tracer", red ? new Color(1f, 0.24f, 0.1f) : new Color(0.22f, 0.6f, 1f), 0.26f, 9f, 0.3f);
                t.gameObject.SetActive(false);
                live.tracers.Add(new Tracer { T = t });
            }
            live.Step(0f);
        }

        /// <summary>The nearest ships of one side let go together: this is the salvo that is coming for you.</summary>
        public static void Salute(int side)
        {
            if (live == null) return;
            foreach (Ship s in live.ships) if (s.Side == side && s.Z > 20f && s.Z < 135f) for (int i = 0; i < 3; i++) live.Muzzle(s, 5f);
            AudioHub.I.Play(Sfx.Boom, 0.55f, side == 0 ? 0.55f : 0.75f);
        }

        public static void Hush() { if (live != null) live.hushed = live.Age; }

        void Muzzle(Ship s, float size)
        {
            Vector3 at = s.T.position + new Vector3(s.Side == 0 ? 5f : -5f, Random.Range(-1f, 3f), Random.Range(-14f, 14f));
            if (at.z < 4f || at.z > 118f) return;
            Vfx.I.Wake(at, s.Side == 0 ? new Color(1f, 0.4f, 0.16f) : new Color(0.35f, 0.7f, 1f), size);
        }

        protected override void Step(float dt)
        {
            foreach (Ship s in ships)
            {
                s.Z -= Rail * (Age < 3.5f ? 1.3f : 0.42f) * dt;
                if (s.Z < Gone) s.Z += Each * Apart;
                s.T.localPosition = Bend(Mathf.Max(0f, s.Z)) * 0.8f + new Vector3((s.Side == 0 ? -1f : 1f) * s.X, s.Y + 0.8f * Mathf.Sin(Age * 0.4f + s.X), s.Z);
                // The order runs down the line from the far end.
                if (!s.Quiet && hushed >= 0f && Age > hushed + Mathf.InverseLerp(150f, 0f, s.Z) * 3.6f)
                {
                    s.Quiet = true;
                    if (s.Z > 0f && s.Z < 130f) AudioHub.I.Play(Sfx.Ping, 0.45f, 0.42f);
                }
                if (s.Quiet)
                {
                    float k = Mathf.Clamp01((112f - s.Z) / 35f) * (0.7f + 0.3f * Mathf.Sin(Age * 1.6f + s.X));
                    s.White.enabled = k > 0.01f;
                    Look.Fade(s.White, new Color(0.85f, 0.9f, 1f) * (0.75f * Mathf.Max(0f, k)), Color.black, 0.999f);
                    continue;
                }
                s.Next -= dt;
                if (s.Next > 0f || s.Z < 2f || s.Z > 126f) continue;
                s.Next = Random.Range(0.16f, 0.5f);
                Muzzle(s, 2.6f);
                Tracer b = tracers.Find(x => x.Left <= 0f && (tracers.IndexOf(x) % 2 == 0) == (s.Side == 0));
                if (b == null) continue;
                // Over your head or under your feet, never through the lane.
                float over = Random.value < 0.5f ? 1f : -1f;
                b.At = s.T.position + new Vector3(s.Side == 0 ? 5f : -5f, 2f, Random.Range(-12f, 12f));
                Vector3 to = new Vector3(-b.At.x, over * Random.Range(14f, 21f), b.At.z + Random.Range(-14f, 14f)) , mid = new Vector3(0f, to.y, b.At.z);
                b.At.y = Mathf.Lerp(b.At.y, mid.y, 0.6f);
                b.Vel = (to - b.At).normalized * 62f;
                b.Left = (to - b.At).magnitude / 62f;
                b.T.gameObject.SetActive(true);
            }
            foreach (Tracer b in tracers)
            {
                if (b.Left <= 0f) continue;
                b.Left -= dt;
                b.At += b.Vel * dt + Vector3.back * (Rail * 0.42f * dt);
                b.T.position = b.At;
                b.T.rotation = Quaternion.LookRotation(b.Vel);
                if (b.Left > 0f && b.At.z < 115f) continue;
                if (b.At.z > 5f && b.At.z < 110f) Vfx.I.Wake(b.At, new Color(1f, 0.7f, 0.35f), 2.2f);
                b.T.gameObject.SetActive(false);
                b.Left = 0f;
            }
        }

        protected override void OnDestroy() { if (live == this) live = null; Wrecks.Release(gameObject); }
    }

    /// <summary>One broadside, red or blue: heavy shells abreast, filling two opposite quarters of the tunnel and leaving the
    /// other two, which are the ones the other colour fills. So the way through is always where the last one went by.</summary>
    static class Broadsides
    {
        static readonly Color[] Fire = { new Color(1f, 0.2f, 0.07f), new Color(0.16f, 0.5f, 1f) };
        static readonly Color[] Case = { new Color(0.32f, 0.13f, 0.11f), new Color(0.13f, 0.2f, 0.36f) };

        public static Obstacle Volley(Transform parent, bool red, float turn, float speed, float spin)
        {
            int c = red ? 0 : 1;
            ObstacleLook look = ObstacleLook.Of(19, Skin.Girder).Lit(Fire[c]);
            look.Body = Case[c];
            look.Calm = look.Alarm = Fire[c];
            Obstacle o = Obstacle.Create(parent, red ? "Red Broadside" : "Blue Broadside", look, speed, 0.36f, 150);
            Obstacle.Motion way = Obstacles.Turning(spin);
            float at = turn + (red ? 0f : Mathf.PI * 0.5f);
            for (int side = 0; side < 2; side++)
                for (int k = 0; k < 7; k++)
                {
                    // Four on the ring, three behind them in the gaps.
                    float a = at + side * Mathf.PI + (k < 4 ? (k - 1.5f) * 0.385f : (k - 5f) * 0.46f), r = k < 4 ? 1f : 0.63f;
                    o.Ball(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, k < 4 ? 0.15f : 0.13f, way);
                }
            o.Dress((on, i) =>
            {
                foreach (Transform t in on) if (t.name == "Edge" || t.name == "End") t.localScale = Vector3.zero;
                float size = i % 7 < 4 ? 1f : 0.86f;
                Shell(on, c).localScale = Vector3.one * size;
            }, true);
            return o;
        }

        /// <summary>One shell, nose along -z, at the scale of the ring: red 0, blue 1.</summary>
        public static Transform Shell(Transform on, int c)
        {
            Transform shell = Smith.Node(on, "Shell");
            Act01A.Weld(shell, "shell-case-" + c, Skins.Grown(Surface.Plate, Case[c] * 1.2f, 0.63f, 0.1f), s => s.Lathe(new[] { new Vector2(0f, 0.36f), new Vector2(0.06f, 0.27f), new Vector2(0.115f, 0.13f), new Vector2(0.14f, -0.02f), new Vector2(0.14f, -0.2f), new Vector2(0.1f, -0.27f), new Vector2(0f, -0.27f) }, 9, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f)));
            // Four hot seams from the nose to the shoulder, the fuse, and fins: from ahead a cross with a dark body, never a ring.
            Act01A.Weld(shell, "shell-seams-" + c, Look.Glow(Fire[c], 1.8f), s =>
            {
                for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f + 0.78f; s.Beam(Yard.At(a, 0.03f, -0.345f), Yard.At(a, 0.085f, -0.24f), 0.018f).Beam(Yard.At(a, 0.085f, -0.24f), Yard.At(a, 0.142f, -0.02f), 0.018f).Beam(Yard.At(a, 0.142f, -0.02f), Yard.At(a, 0.144f, 0.2f), 0.02f); }
                s.Rod(new Vector3(0f, 0f, -0.32f), new Vector3(0f, 0f, -0.4f), 0.026f, 6, 0f);
            });
            Act01A.Weld(shell, "shell-fins", Skins.Grown(Surface.Plate, Yard.Dark * 1.4f, 0.7f, 0.06f), s => { for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f; s.Box(Yard.At(a, 0.15f, 0.24f), new Vector3(0.1f, 0.02f, 0.16f), Forge.Turn(a * Mathf.Rad2Deg)); } });
            Blaze.Shot(shell, "Fire", Fire[c], 0.1f, 5f).localPosition = new Vector3(0f, 0f, 0.3f);
            return shell;
        }
    }

    // ================================================================ 20

    /// <summary>The wreckage of both fleets by the way: all of it leaning and burning along one line, the way it is all falling.</summary>
    public sealed class FallenFleet : StageScene
    {
        const int Count = 13;
        const float Span = 230f, Gone = -40f;
        readonly Transform[] hulks = new Transform[Count];
        readonly Vector3[] at = new Vector3[Count];

        public static void Create(Game g)
        {
            var f = Begin<FallenFleet>(g, "Fallen Fleet");
            for (int i = 0; i < Count; i++)
            {
                Transform t = f.hulks[i] = Smith.Node(f.transform, "Falling Ship");
                float len = 20f + 22f * Forms.Hash(i, 8);
                bool alight = i % 3 != 2;
                Transform ship = i % 3 == 0 ? Yard.Warship(t, i % 2, i, len) : Wrecks.Hull(t, i, len);
                // Every one of them points down the same slope.
                ship.localRotation = Quaternion.LookRotation(new Vector3(Fallen.Way.x, Fallen.Way.y, -0.45f + 0.5f * Forms.Hash(i, 3)), Quaternion.Euler(0f, 0f, 60f * (Forms.Hash(i, 5) - 0.5f)) * Vector3.up) * ship.localRotation;
                if (alight) WreckFire.On(t, new Vector3(-Fallen.Way.x * len * 0.16f, -Fallen.Way.y * len * 0.16f, -3f), 11f);
                float side = i % 2 == 0 ? 1f : -1f;
                f.at[i] = new Vector3((22f + 15f * Forms.Hash(i, 1)) * side, 20f * (Forms.Hash(i, 2) - 0.5f), 160f + i * Span / Count);
            }
            f.Step(0f);
        }

        protected override void Step(float dt)
        {
            for (int i = 0; i < Count; i++)
            {
                at[i].z -= Rail * (Age < 3f ? 1.5f : 0.7f) * dt;
                if (at[i].z < Gone) at[i].z += Span;
                float slide = (at[i].z - 55f) * -0.1f;       // sliding all the time, and level with the lane when it is abreast of you
                hulks[i].localPosition = at[i] + (Vector3)(Fallen.Way * slide) + Bend(Mathf.Max(0f, at[i].z)) * 0.7f;
            }
        }

        protected override void OnDestroy() => Wrecks.Release(gameObject);
    }

    /// <summary>The pieces that fall through the lane itself, all along one line and at one speed. Hot torn edges mark what kills.</summary>
    static class Fallen
    {
        /// <summary>The way everything is falling, across the view.</summary>
        public static readonly Vector2 Way = new Vector2(Mathf.Cos(-0.92f), Mathf.Sin(-0.92f));
        static readonly Vector2 Side = new Vector2(-Way.y, Way.x);
        const float Pace = 0.62f;
        static int count;

        public static float Across(float angle) => Mathf.Clamp(Vector2.Dot(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), Side), -0.8f, 0.8f);

        static Obstacle.Pose Slide(float t) => new Obstacle.Pose { Shift = -Way * (Pace * Mathf.Clamp(t, -1f, 4f)), Warn = Mathf.Clamp01(1.4f - t) };

        static Obstacle Piece(Transform parent, string name, float off, float speed, float half, float length, Action<Transform, int, float, float> hang)
        {
            ObstacleLook look = ObstacleLook.Of(20, Skin.Slab).Lit(Yard.Hot);
            Obstacle o = Obstacle.Create(parent, name, look, speed, 0.4f, 200);
            int seed = count++ % 2;
            o.Bar(Side * off - Way * length * 0.5f, Side * off + Way * length * 0.5f, half, Slide);
            o.Dress((on, i) => { foreach (Transform t in on) if (t.name == "Edge" || t.name == "End") t.localScale = Vector3.zero; hang(on, seed, half, length * 0.5f); Torn(on, name, half, length * 0.5f); }, true);
            return o;
        }

        /// <summary>Where its plate tore it is still hot: ragged, along both flanks and across the ends. Up to there it kills.</summary>
        static void Torn(Transform on, string name, float w, float h) => Act01A.Weld(on, name + " torn edge", Look.Glow(Yard.Hot, 1.5f), s =>
        {
            const int n = 15;
            for (int e = -1; e <= 1; e += 2)
                for (int k = 0; k < n; k++)
                {
                    float a = Forms.Hash(k, e + 3), b = Forms.Hash(k + 1, e + 3), x = Mathf.Lerp(-h, h, (float)k / n), y = Mathf.Lerp(-h, h, (k + 1f) / n);
                    if (a < 0.22f) continue;
                    s.Beam(new Vector3(x, e * w * (0.88f + 0.12f * a), -0.05f), new Vector3(y, e * w * (0.88f + 0.12f * b), -0.05f), 0.012f + 0.014f * a);
                }
        });

        static Material Paint(int seed, float mul = 1f) => Skins.Grown(Surface.Plate, (seed == 0 ? Yard.RedPaint : Yard.BluePaint) * (1.25f * mul), 0.88f, 0.09f);

        static Vector3[] Ring(float x, float w, float d) => new[] { new Vector3(x, w, 0.4f * d), new Vector3(x, w, -0.4f * d), new Vector3(x, w * 0.5f, -d), new Vector3(x, -w * 0.5f, -d), new Vector3(x, -w, -0.4f * d), new Vector3(x, -w, 0.4f * d), new Vector3(x, 0f, 0.8f * d) };

        /// <summary>A keel with its frames still on it.</summary>
        public static Obstacle Keel(Transform parent, float off, float speed) => Piece(parent, "Falling Keel", off, speed, 0.17f, 3.3f, (on, n, w, h) =>
        {
            Act01A.Weld(on, "fall-keel", Skins.Grown(Surface.Plate, Yard.Iron * 1.1f, 0.84f, 0.08f), s =>
            {
                Forms.Loft(s, new[] { Ring(-h, w * 0.2f, 0.05f), Ring(-h * 0.8f, w * 0.72f, 0.13f), Ring(h * 0.7f, w * 0.78f, 0.14f), Ring(h, w * 0.3f, 0.06f) });
                for (int i = 0; i < 11; i++) { float x = Mathf.Lerp(-h * 0.86f, h * 0.86f, i / 10f), tall = w * (0.95f + 0.1f * (i % 2)); s.Beam(new Vector3(x, 0f, 0.02f), new Vector3(x + 0.03f, tall, 0.2f), 0.055f).Beam(new Vector3(x, 0f, 0.02f), new Vector3(x + 0.03f, -tall, 0.2f), 0.055f); }
            });
            Act01A.Weld(on, "fall-keel-plate-" + n, Paint(n), s => { for (int i = 0; i < 6; i++) { float x = Mathf.Lerp(-h * 0.8f, h * 0.74f, i / 5f), e = i % 2 == 0 ? 1f : -1f; s.Box(new Vector3(x, e * w * 0.62f, -0.1f), new Vector3(0.4f, w * 0.72f, 0.05f), Quaternion.Euler(12f * e, 0f, 6f * (Forms.Hash(i, n) - 0.5f))); } });
            Act01A.Weld(on, "fall-keel-fire", Look.Glow(new Color(1f, 0.42f, 0.1f), 1.6f), s => { for (int i = 0; i < 5; i++) s.Box(new Vector3((i - 2) * h * 0.36f, 0.03f * (i % 3 - 1), -0.15f), new Vector3(0.16f, 0.03f, 0.03f), Forge.Turn(i * 31f)); });
        });

        /// <summary>The front third of a warship, broken off behind the bridge.</summary>
        public static Obstacle Bow(Transform parent, float off, float speed) => Piece(parent, "Falling Bow", off, speed, 0.32f, 2.9f, (on, n, w, h) =>
        {
            Act01A.Weld(on, "fall-bow-" + n, Paint(n), s => Forms.Loft(s, new[] { Ring(-h, w * 0.86f, 0.24f), Ring(-h * 0.4f, w, 0.28f), Ring(h * 0.35f, w * 0.86f, 0.25f), Ring(h * 0.92f, w * 0.34f, 0.12f), Ring(h * 1.04f, w * 0.05f, 0.03f) }));
            Act01A.Weld(on, "fall-bow-armour-" + n, Paint(n, 0.68f), s =>
            {
                for (int i = 0; i < 5; i++) for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(Mathf.Lerp(-h * 0.8f, h * 0.6f, i / 4f), e * w * (0.6f - 0.04f * i), -0.23f + 0.012f * i), new Vector3(0.36f, w * 0.5f, 0.05f), Quaternion.Euler(-e * 22f, 0f, 0f));
                s.Box(new Vector3(-h * 0.52f, 0f, -0.34f), new Vector3(0.42f, 0.26f, 0.16f)).Box(new Vector3(-h * 0.48f, 0f, -0.44f), new Vector3(0.2f, 0.36f, 0.06f));
            });
            Act01A.Weld(on, "fall-bow-torn", Skins.Grown(Surface.Plate, Yard.Dark * 1.2f, 0.84f, 0.06f), s => { for (int i = 0; i < 7; i++) { float y = (i - 3) * w * 0.28f; s.Thorn(new Vector3(-h * 0.96f, y, -0.1f + 0.05f * (i % 3)), new Vector3(-0.16f - 0.16f * Forms.Hash(i, 2), 0f, 0f), new Vector3(0f, 0.05f, -0.08f), 0.045f); } });
            Act01A.Weld(on, "fall-bow-fire", Look.Glow(new Color(1f, 0.42f, 0.1f), 1.7f), s => { for (int i = 0; i < 6; i++) s.Box(new Vector3(-h * 1.005f, (i - 2.5f) * w * 0.3f, -0.05f + 0.07f * (i % 2)), new Vector3(0.05f, 0.09f, 0.1f), Forge.Turn(i * 40f)); for (int i = 0; i < 4; i++) s.Box(new Vector3(h * (0.1f + 0.14f * i), w * (0.93f - 0.1f * i), -0.12f), new Vector3(0.08f, 0.02f, 0.03f)); });
        });

        /// <summary>A stern, its three drives still hot.</summary>
        public static Obstacle Drives(Transform parent, float off, float speed) => Piece(parent, "Falling Drives", off, speed, 0.29f, 2.7f, (on, n, w, h) =>
        {
            Act01A.Weld(on, "fall-stern-" + n, Paint(n, 0.85f), s =>
            {
                Forms.Loft(s, new[] { Ring(-h * 0.98f, w * 0.4f, 0.12f), Ring(-h * 0.55f, w * 0.92f, 0.22f), Ring(h * 0.3f, w * 0.86f, 0.22f), Ring(h * 0.62f, w * 0.7f, 0.18f) });
                for (int i = 0; i < 4; i++) s.Box(new Vector3(-h * 0.5f + 0.34f * i, 0f, -0.25f), new Vector3(0.24f, w * 1.3f, 0.07f), Quaternion.Euler(0f, 9f, 0f));
            });
            Act01A.Weld(on, "fall-nozzles", Skins.Grown(Surface.Plate, Yard.Dark * 1.5f, 0.63f, 0.08f), s => { for (int i = -1; i <= 1; i++) s.Lathe(new[] { new Vector2(0.05f, 0f), new Vector2(0.075f, 0.02f), new Vector2(0.115f, 0.44f), new Vector2(0.09f, 0.46f), new Vector2(0.05f, 0.2f) }, 10, new Vector3(h * 0.6f, i * w * 0.6f, -0.05f * (i == 0 ? 2 : 0)), Quaternion.Euler(0f, 0f, -90f)); });
            Act01A.Weld(on, "fall-drive-fire", Look.Glow(new Color(1f, 0.5f, 0.16f), 1.8f), s => { for (int i = -1; i <= 1; i++) s.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.066f, 0.02f), new Vector2(0f, 0.32f) }, 8, new Vector3(h * 0.74f, i * w * 0.6f, -0.05f * (i == 0 ? 2 : 0)), Quaternion.Euler(0f, 0f, -90f)); });
        });
    }

    /// <summary>
    /// The stage's set piece: two enemy warships jammed hull to hull, and on the plates between them their two crews, red suits
    /// and blue, cutting each other's people out by torchlight. Over their heads the turrets are still firing, on their own.
    /// </summary>
    public sealed class CrewsCutting : StageScene
    {
        const float X = -11.5f;
        Transform pair;
        readonly Transform[] turrets = new Transform[2], arms = new Transform[4];
        readonly Transform[,] beams = new Transform[2, 2];
        readonly float[] fire = { 0.5f, 1.1f }, shot = new float[2];
        float z = 150f;

        public static void Create(Game g)
        {
            var c = Begin<CrewsCutting>(g, "Crews Cutting");
            c.Raise();
            c.Step(0f);
        }

        void Raise()
        {
            Transform p = pair = Smith.Node(transform, "Locked Ships");
            p.localScale = Vector3.one * 1.3f;
            // Far hull red, near hull blue, crushed together along the seam the crews are working on.
            for (int e = 0; e < 2; e++)
            {
                Transform t = Smith.Node(p, e == 0 ? "Hask Hull" : "Concord Hull");
                t.localRotation = Quaternion.Euler(e == 0 ? 7f : -5f, e == 0 ? 6f : -9f, 0f);
                // Set by its size, so that whichever ship it is the crews' deck lies on its back.
                Transform hull = Yard.Warship(t, e, e == 0 ? 3 : 1, e == 0 ? 52f : 46f);
                hull.localRotation = Quaternion.Euler(0f, e == 0 ? 8f : 172f, e == 0 ? -8f : 6f) * hull.localRotation;
                Bounds size = Yard.Size(hull);
                hull.localPosition += e == 0 ? new Vector3(-5.5f - size.center.x - size.extents.x * 0.35f, 0.5f - size.max.y, 9f - size.center.z) : new Vector3(1.5f - size.center.x, -4.4f - size.max.y, -2f - size.center.z);
                // Its turret, above the work.
                Transform g = turrets[e] = Smith.Node(p, "Turret", new Vector3(e == 0 ? -8.6f : -5.4f, e == 0 ? 1.2f : -2.6f, e == 0 ? 9f : -11.5f));
                Forms.Put(p, "Barbette", new Sculpt().Lathe(new[] { new Vector2(2.3f, -4f), new Vector2(2.1f, 0f), new Vector2(0f, 0.1f) }, 10, g.localPosition, Quaternion.identity), Yard.Plate(Yard.Iron, 2.2f));
                Forms.Put(g, "Gunhouse", new Sculpt().Box(new Vector3(0f, 0.8f, 0f), new Vector3(3.4f, 1.5f, 3.4f)).Box(new Vector3(0f, 1.2f, 1.4f), new Vector3(2.8f, 0.9f, 1.4f), Quaternion.Euler(24f, 0f, 0f)).Rod(new Vector3(-0.7f, 0.9f, 1.4f), new Vector3(-0.7f, 0.9f, 6.4f), 0.26f).Rod(new Vector3(0.7f, 0.9f, 1.4f), new Vector3(0.7f, 0.9f, 6.4f), 0.26f), Yard.Plate((e == 0 ? Yard.RedPaint : Yard.BluePaint) * 0.9f, 2f));
                for (int b = 0; b < 2; b++)
                {
                    Transform l = beams[e, b] = Blaze.Beam(g, "Fire", e == 0 ? new Color(1f, 0.45f, 0.2f) : new Color(0.4f, 0.75f, 1f));
                    l.localPosition = new Vector3(b * 1.4f - 0.7f, 0.9f, 6.4f);
                    l.localScale = new Vector3(0.22f, 0.22f, 54f);
                    l.gameObject.SetActive(false);
                }
            }
            // The wreckage they are cut out of: sprung frames and a slab of armour along the seam, lamps clamped to it.
            var scrap = new Sculpt(); var lamps = new Sculpt();
            for (int i = 0; i < 9; i++) scrap.Beam(new Vector3(-3.6f + 1.4f * Forms.Hash(i, 1), -4.8f, (i - 4) * 2.3f), new Vector3(-2f + 2.6f * Forms.Hash(i, 2), -2.6f + 2.4f * Forms.Hash(i, 3), (i - 4) * 2.3f + 1.2f), 0.34f);
            scrap.Box(new Vector3(-3.4f, -3.1f, 0.4f), new Vector3(0.4f, 3f, 6.4f), Quaternion.Euler(8f, 0f, -22f)).Box(new Vector3(1.6f, -4.7f, 0f), new Vector3(5f, 0.4f, 13f), Quaternion.Euler(0f, 0f, 4f));
            for (int i = -1; i <= 1; i += 2) { scrap.Rod(new Vector3(-1.6f, -4.6f, i * 6f), new Vector3(-1.6f, 0.4f, i * 6f), 0.12f, 6); lamps.Box(new Vector3(-1.4f, 0.4f, i * 5.8f), new Vector3(0.5f, 0.5f, 1.1f)); }
            Forms.Put(p, "Sprung Frames", scrap, Yard.Plate(Yard.Iron * 1.1f, 1.6f));
            Forms.Put(p, "Work Lamps", lamps, Look.Glow(new Color(1f, 0.92f, 0.75f), 2f));
            // The crews: red and blue by turns, in pairs over the same cut, and one of each hauling on one line.
            Sculpt[] suit = { new Sculpt(), new Sculpt() };
            var visor = new Sculpt(); var kit = new Sculpt();
            Vector3[] posts = { new Vector3(-0.9f, -4.4f, -3.4f), new Vector3(1.7f, -4.35f, -3.1f), new Vector3(-0.8f, -4.4f, 1.6f), new Vector3(1.8f, -4.35f, 2f), new Vector3(0.6f, -4.35f, 4.9f), new Vector3(0.9f, -4.35f, -6f) };
            float[] face = { 90f, -90f, 80f, -96f, 180f, 10f };
            for (int i = 0; i < posts.Length; i++) Crew.Kneeling(suit[i % 2], visor, posts[i], Quaternion.Euler(0f, face[i], 0f), 22f + 12f * Forms.Hash(i, 4));
            kit.Rod(new Vector3(-0.2f, -3.6f, -6.8f), new Vector3(0.6f, -3.7f, 5.4f), 0.07f, 5).Box(new Vector3(3.1f, -4f, 0f), new Vector3(0.8f, 0.8f, 1.2f)).Box(new Vector3(3.2f, -3.95f, 4.6f), new Vector3(0.9f, 0.7f, 0.9f), Quaternion.Euler(0f, 30f, 0f));
            Forms.Put(p, "Hask Crew", suit[0], Look.Lit(new Color(0.62f, 0.17f, 0.12f), 0.2f));
            Forms.Put(p, "Concord Crew", suit[1], Look.Lit(new Color(0.2f, 0.36f, 0.68f), 0.2f));
            Forms.Put(p, "Visors", visor, Look.Glow(new Color(1f, 0.8f, 0.45f), 1.1f));
            Forms.Put(p, "Line and Kit", kit, Look.Lit(new Color(0.5f, 0.45f, 0.3f), 0.12f));
            CuttingTorch.On(p, new Vector3(0.45f, -3.9f, -3.3f));
            CuttingTorch.On(p, new Vector3(0.5f, -3.9f, 1.8f));
            WreckFire.On(p, new Vector3(-7f, -1f, 17f), 12f);
        }

        protected override void Step(float dt)
        {
            float pace = z > 40f ? Mathf.Lerp(3.4f, 52f, Mathf.InverseLerp(40f, 84f, z)) : z > 14f ? 3.4f : Mathf.Lerp(3.4f, 60f, Mathf.InverseLerp(14f, -22f, z));
            z -= pace * dt;
            pair.localPosition = new Vector3(X + 0.3f * Mathf.Sin(Age * 0.5f), 2.5f, z) + Bend(Mathf.Max(0f, z)) * 0.4f;
            pair.localRotation = Quaternion.Euler(0f, 0f, 5f + 1.2f * Mathf.Sin(Age * 0.43f));
            for (int e = 0; e < 2; e++)
            {
                // Each keeps finding the other's fleet out beyond the lane.
                Quaternion to = Quaternion.Euler(-13f + 4f * Mathf.Sin(Age * 0.7f + e), (e == 0 ? 62f : 118f) + 14f * Mathf.Sin(Age * 0.55f + e * 2f), 0f);
                turrets[e].localRotation = Quaternion.Slerp(turrets[e].localRotation, to, 1f - Mathf.Exp(-dt * 3f));
                fire[e] -= dt; shot[e] -= dt;
                if (fire[e] <= 0f)
                {
                    fire[e] = 1.15f + 0.4f * e; shot[e] = 0.14f;
                    if (z < 90f && z > -10f) { AudioHub.I.Play(Sfx.Boom, 0.4f, 0.7f + 0.2f * e); Vfx.I.Wake(turrets[e].TransformPoint(new Vector3(0f, 0.9f, 7f)), e == 0 ? new Color(1f, 0.45f, 0.2f) : new Color(0.4f, 0.75f, 1f), 3f); }
                }
                for (int b = 0; b < 2; b++) beams[e, b].gameObject.SetActive(shot[e] > 0f);
            }
            if (z < -45f) Destroy(gameObject);
        }

        protected override void OnDestroy() => Wrecks.Release(gameObject);
    }
}
