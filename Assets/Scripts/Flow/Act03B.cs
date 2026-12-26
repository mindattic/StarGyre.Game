using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 24 to 30, the second half of act 3, HIGH WATER (RSG-T129): Sunken Causeway, Whalefall and the Narrow
    /// Sea are built here, bosses included; 27 to 30 are still the hand-made ones in <see cref="Levels"/>.
    /// </summary>
    public static class Act03B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 23: return SunkenCauseway();
                case 25: return Whalefall();
                case 26: return NarrowSea();
                default: return null;       // 27 to 30 are in Levels; a case here would replace them
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Ironjaw>(23, "an assault carrier that drops its bow door and lets a load of crushed hulls tumble round the ring");
            BossCatalog.Add<Carrion>(25, "two bone claws that slide round the ring from the far side and meet where you are");
            BossCatalog.Add<CormorantRearmed>(26, "folds its vanes, dives on your slice and drags you half round the ring by the hull");
            BossCatalog.Add<OilTanker>(29, "lobbed drums that burst into burning slicks and hold their slice of the ring");
            BossCatalog.Add<Wrecker>(30, "seven arms with seven weapons on a slewing collar, and a claw that opens before it grabs");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);
        static SceneStep Show(Action<Game> begin, float wait = 0f) => new SceneStep(begin, wait);
        const float Far = Mathf.PI, Quarter = Mathf.PI * 0.5f;

        // ---------------------------------------------------------------- 24

        static LevelDef SunkenCauseway()
        {
            LevelDef l = StageKit.Open(23);
            l.Theme.Background = new Color(0.035f, 0.085f, 0.105f);
            l.Theme.Fog = new Color(0.075f, 0.19f, 0.225f);
            l.Theme.FogEnd = 170f;
            // Each span: seconds after the last, which way the open side lies from where you are now, and whether it is a
            // double deck, open only in the slot between its roads.
            Hazard Spans(Game g, params (float after, float open, bool twin)[] list) => CausewaySpans.Create(g, list);

            l.Add(Show(g => { Haze.Over(g, l.Theme.Fog, 38f, 170f, 0.6f); Silt.Create(g, new Color(0.45f, 0.7f, 0.72f), new Color(0.07f, 0.17f, 0.19f), 15f); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "SSQSSQSSQSSQ", Also = "BomberWing", Streams = 3, SpinTurns = 1.4f, EnterTime = 2.7f, DiveEvery = 2.4f, FireEvery = 3.2f, ShotSpeed = 15f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Causeway across the lane - green side is open", 2.3f));
            l.Add(Do(0.1f, g => Spans(g, (0f, 0f, false), (2.3f, Far, false), (2.3f, Quarter, false))));
            l.Add(new BannerStep("", "Double deck - take the slot with the green light", 2f));
            l.Add(Do(0.1f, g => Spans(g, (0f, 0.4f, true), (2f, 0.4f, false), (1.9f, -0.9f, true), (2.2f, Far, false), (1.9f, 1.4f, true))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "TSSTSSTSSTSS", Also = "Tether", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.7f, FormationSpin = 0.28f, DiveEvery = 2.3f, FireEvery = 2.9f, ShotSpeed = 15f, TimeLimit = 15f }));
            // The moment: down into the drowned tunnel, past everyone who was trying to leave.
            l.Add(new BannerStep("", "Transit tunnel ahead - no power inside", 1.8f));
            l.Add(Do(0.1f, g => TransitTunnel.Create(g)));
            StageKit.Breather(l, "Open water - free points", 1.7f);
            l.Add(new BannerStep("", "The interchange - watch every signal", 1.6f));
            l.Add(Do(0.1f, g => Spans(g, (0f, 0f, false), (1.55f, 2f, false), (1.5f, 0.6f, true), (1.6f, -1.6f, false), (1.5f, -2.6f, true), (1.6f, 0.4f, false), (1.4f, 1.9f, true), (1.6f, -1f, false), (1.5f, -2f, true))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GSQGSQGSQGSQGS", Also = "Carrier", Streams = 4, SpinTurns = 1.6f, TwoRings = true, EnterTime = 2.6f, FormationSpin = 0.34f, DiveEvery = 2f, FireEvery = 2.5f, ShotSpeed = 16f, TimeLimit = 17f }));
            StageKit.BossFight(l, 23, "Lock gate ahead - it is under its own power");
            return l;
        }

        // ---------------------------------------------------------------- 25

        static LevelDef Whalefall()
        {
            LevelDef l = StageKit.Open(25);
            l.Theme.Rock *= 0.42f;       // bone, by the light there is down here
            l.Theme.Background = new Color(0.025f, 0.065f, 0.095f);
            l.Theme.Fog = new Color(0.055f, 0.155f, 0.21f);
            l.Theme.FogEnd = 170f;
            Hazard Bars(Game g, params (float after, float open, int kind)[] list) => RibCage.Create(g, list);
            const int R = RibCage.Ribs, V = RibCage.Vertebra, C = RibCage.Choked;

            l.Add(Show(g => { Haze.Over(g, l.Theme.Fog, 38f, 170f, 0f); Silt.Create(g, new Color(0.5f, 0.85f, 0.95f), new Color(0.05f, 0.13f, 0.17f), 15f); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "LLLLLLLLLL", Also = "Burrower", Streams = 2, SpinTurns = 1.3f, EnterTime = 2.9f, DiveEvery = 2.4f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Ribs closing from both sides - stay clear of the bars", 2.3f));
            l.Add(Do(0.1f, g => Bars(g, (0f, 0f, R), (1.5f, 0.45f, R), (1.5f, 0.9f, R), (1.7f, 1.35f, R))));
            l.Add(new BannerStep("", "The spine - each gap has turned a little further", 2f));
            l.Add(Do(0.1f, g => Bars(g, (0f, 0f, V), (1.1f, 0.55f, V), (1.1f, 1.1f, V), (1.1f, 1.65f, V), (1.1f, 2.2f, V), (1.8f, 2.2f + Quarter, R), (1.5f, 2.6f + Quarter, R))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "ULLULLULLULL", Also = "Decoy", Streams = 3, SpinTurns = -1.4f, EnterTime = 2.8f, FormationSpin = 0.26f, DiveEvery = 2.2f, FireEvery = 3f, ShotSpeed = 14.5f, TimeLimit = 15f }));
            // The moment: the cage opens out into the skull, and the way on is through an eye.
            l.Add(new BannerStep("", "The ribs are opening out - that is the skull", 1.8f));
            l.Add(Show(g => SkullPassage.Create(g), 10.5f));
            StageKit.Breather(l, "Clear water - free points", -1.6f);
            l.Add(new BannerStep("", "Growths in some of the gaps - shoot them out or go round", 2f));
            l.Add(Do(0.1f, g => Bars(g, (0f, 0f, C), (1.35f, -0.5f, V), (1.05f, -1f, V), (1.25f, -1.5f, C), (1.5f, -1.5f, R), (1.3f, -1f, R), (1.5f, -0.4f, C), (1.1f, 0.2f, V), (1.05f, 0.8f, V), (1.05f, 1.4f, V), (1.3f, 1.4f, R))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "ULEULEULEULEUL", Also = "RepairTender Minelayer", Streams = 4, SpinTurns = 1.5f, TwoRings = true, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2f, FireEvery = 2.6f, ShotSpeed = 15.5f, TimeLimit = 17f }));
            StageKit.BossFight(l, 25, "Something is moving inside the bones");
            return l;
        }

        // ---------------------------------------------------------------- 26

        static LevelDef NarrowSea()
        {
            LevelDef l = StageKit.Open(26);
            l.Theme.Scenery = Scenery.None;     // the gorge is the stage's own: a sea below, a sea overhead, rock both sides
            l.Theme.StarSpeed = 0f;
            l.Theme.Tunnel = Color.black;
            l.Theme.Background = new Color(0.025f, 0.12f, 0.15f);
            l.Theme.Fog = new Color(0.06f, 0.23f, 0.28f);
            l.Theme.FogStart = 34f; l.Theme.FogEnd = 150f;
            Hazard Water(Game g, params (float after, int kind, float at, float swing, float phase)[] list) => Spouts.Create(g, list);
            const int One = Spouts.One, Two = Spouts.Two, Rock = Spouts.Fangs;

            l.Add(Show(g => { SeaGorge.Create(g); Silt.Create(g, new Color(0.7f, 0.95f, 0.95f), new Color(0.08f, 0.24f, 0.27f), 12f); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "AASAASAASAAS", Also = "WallCrawler", Streams = 3, SpinTurns = 1.5f, EnterTime = 2.5f, DiveEvery = 2.2f, FireEvery = 3f, ShotSpeed = 15.5f, TimeLimit = 13f }));
            l.Add(new BannerStep("", "Waterspouts, wandering - watch which way they lean", 2.2f));
            l.Add(Do(0.1f, g => Water(g, (0f, One, 0f, 5f, 0.6f), (1.8f, One, 4f, 4f, 2.2f), (1.8f, One, -4f, 4f, 3.6f))));
            l.Add(new BannerStep("", "Rock both sides - break through or go round", 1.8f));
            l.Add(Do(0.1f, g => Water(g, (0f, Rock, 0.3f, 0f, 0f), (1.6f, One, 0f, 5f, 1f), (1.5f, Rock, -1.2f, 0f, 0f), (1.7f, Two, 5.6f, 2f, 0f), (1.7f, Two, 4.4f, 3f, 2f))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "RASRASRASRAS", Also = "Charger", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = 0.3f, DiveEvery = 2.1f, FireEvery = 2.7f, ShotSpeed = 15.5f, TimeLimit = 14f }));
            // The moment: in the tightest of it, Dray's boarding clamp comes down on the hull and starts to cut.
            l.Add(new BannerStep("", "It gets tighter here", 1.4f));
            l.Add(new HazardStep().Add(0.1f, g => { SeaGorge.Tighten(13f); return HullClamp.Create(g); }).Add(1.6f, g => Water(g, (0f, One, 6.2f, 1.5f, 0f), (2.6f, One, -6.2f, 1.5f, 1f), (2.6f, One, 6.4f, 1.2f, 2f))));
            StageKit.Breather(l, "He has let go - free points", 1.8f);
            l.Add(new BannerStep("", "The race - spouts and rock together", 1.6f));
            l.Add(Do(0.1f, g => Water(g, (0f, Two, 5f, 2.6f, 1f), (1.3f, Rock, 1.4f, 0f, 0f), (1.3f, One, 0f, 6f, 2f), (1.2f, One, 3f, 5f, 4f), (1.3f, Rock, -1.9f, 0f, 0f), (1.4f, Two, 4.6f, 2.8f, 3f), (1.3f, One, -2f, 6f, 5f), (1.3f, Rock, 0.4f, 0f, 0f), (1.4f, Two, 5.6f, 2.2f, 0.5f))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "RARSRARSRARSRA", Also = "Carrier ShieldBearer", Streams = 4, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.4f, FormationSpin = 0.36f, DiveEvery = 1.9f, FireEvery = 2.3f, ShotSpeed = 16.5f, TimeLimit = 16f }));
            StageKit.BossFight(l, 26, "Drive flare astern - it is Dray");
            return l;
        }
    }

    // ================================================================ shared shapes

    /// <summary>What the three stages build with.</summary>
    static class Tide
    {
        public static readonly Color Concrete = new Color(0.27f, 0.3f, 0.3f), Asphalt = new Color(0.12f, 0.135f, 0.14f), Rust = new Color(0.33f, 0.145f, 0.085f), Iron = new Color(0.15f, 0.165f, 0.175f), Bone = new Color(0.4f, 0.375f, 0.315f), Go = new Color(0.08f, 1f, 0.35f), Stop = new Color(1f, 0.12f, 0.06f), Pale = new Color(0.35f, 0.85f, 1f);

        /// <summary>Where the lane lies at a depth: along the rail's bends, and dead level with the ring by the time it reaches it.</summary>
        public static Vector3 Lane(float z) => Railscape.I == null || z <= 0f ? Vector3.zero : (Railscape.I.Bend(Mathf.Min(z, 200f)) - Railscape.I.Bend(0f)) * Mathf.SmoothStep(0f, 1f, z / 14f);
        public static float Pace => Railscape.I == null ? 32f : Mathf.Max(14f, Railscape.I.CurrentTheme.RailSpeed * Railscape.I.SpeedScale);

        /// <summary>A bone bent round the lane between two angles, thick in the middle and knuckled along its length.</summary>
        public static Sculpt Arch(this Sculpt s, float from, float to, float inner, float outer, float deep, int seed, float tip = 0.55f)
        {
            int n = Mathf.Max(5, Mathf.CeilToInt((to - from) / 0.2f));
            var rings = new List<Vector3[]>();
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, a = Mathf.Lerp(from, to, u), body = Mathf.Lerp(tip, 1f, Mathf.Clamp01(Mathf.Min(u, 1f - u) * 7f)), knuckle = 1f + 0.12f * Mathf.Sin(u * n * 1.9f + seed);
                float mid = (inner + outer) * 0.5f, half = (outer - inner) * 0.5f;
                var ring = new Vector3[10];
                for (int k = 0; k < 10; k++)
                {
                    float b = k * Tunnel.TwoPi / 10f, c = Mathf.Cos(b), y = Mathf.Sin(b);
                    // The inner edge keeps its line, so that what you see is what you clear.
                    float r = mid + half * c * (c < 0f ? 1f : knuckle * body), z = y * deep * 0.5f * knuckle * body * (1f - 0.35f * Mathf.Max(0f, -c));
                    ring[k] = Yard.At(a, r, z);
                }
                rings.Add(ring);
            }
            return Forms.Loft(s, rings);
        }

        public const int Body = 0, Glass = 1, Tail = 2, Tyre = 3, BodyB = 4, BodyC = 5;

        /// <summary>Which part of the n-th vehicle to make when a weld wants one part of all of them: there are three paints.</summary>
        public static int PartOf(int part, int n) => part != Body && part < BodyB ? part : (part == Body ? 0 : part - Tyre) == n % 3 ? Body : -1;

        /// <summary>A car, van or bus as the water left it, one part of it at a time: nose along +z, standing on y 0.</summary>
        public static void Vehicle(Sculpt s, int part, Vector3 at, Quaternion q, int kind, float size = 1f)
        {
            float len = (kind == 2 ? 6.4f : kind == 1 ? 3.6f : 3.1f) * size, half = (kind == 2 ? 0.85f : 0.68f) * size, l = len * 0.5f;
            Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z);
            // One slice across it: straight sides, the top edge drawn in.
            Vector3[] Cut(float z, float w, float low, float high, float draw) => new[] { P(w * 0.94f, low * size, z), P(w, Mathf.Lerp(low, high, 0.6f) * size, z), P(w * draw, high * size, z), P(-w * draw, high * size, z), P(-w, Mathf.Lerp(low, high, 0.6f) * size, z), P(-w * 0.94f, low * size, z) };
            if (part == Body)
            {
                if (kind == 0)
                {
                    Forms.Loft(s, new[] { Cut(-l, half * 0.86f, 0.36f, 0.72f, 0.86f), Cut(-l * 0.88f, half, 0.24f, 0.82f, 0.88f), Cut(-l * 0.3f, half, 0.22f, 0.84f, 0.9f), Cut(l * 0.35f, half, 0.22f, 0.8f, 0.9f), Cut(l * 0.86f, half * 0.95f, 0.24f, 0.62f, 0.86f), Cut(l, half * 0.8f, 0.34f, 0.5f, 0.86f) });
                    Forms.Loft(s, new[] { Cut(-l * 0.42f, half * 0.68f, 1.19f, 1.23f, 0.9f), Cut(-l * 0.2f, half * 0.72f, 1.2f, 1.27f, 0.9f), Cut(l * 0.1f, half * 0.68f, 1.19f, 1.24f, 0.9f) });
                    for (int e = -1; e <= 1; e += 2) s.Beam(P(e * half * 0.88f, 0.82f * size, -l * 0.7f), P(e * half * 0.66f, 1.21f * size, -l * 0.42f), 0.07f * size).Beam(P(e * half * 0.88f, 0.8f * size, l * 0.4f), P(e * half * 0.66f, 1.21f * size, l * 0.1f), 0.07f * size).Beam(P(e * half * 0.92f, 0.82f * size, -l * 0.14f), P(e * half * 0.7f, 1.22f * size, -l * 0.16f), 0.07f * size);
                }
                else
                {
                    float top = kind == 2 ? 2.15f : 1.75f;
                    Forms.Loft(s, new[] { Cut(-l, half * 0.94f, 0.32f, top - 0.08f, 0.86f), Cut(-l * 0.92f, half, 0.24f, top, 0.88f), Cut(l * (kind == 2 ? 0.94f : 0.5f), half, 0.24f, top, 0.88f), Cut(l * (kind == 2 ? 1f : 0.74f), half * 0.95f, 0.26f, kind == 2 ? top - 0.12f : 1f, 0.88f), Cut(l * (kind == 2 ? 1.01f : 1f), half * 0.86f, 0.34f, kind == 2 ? 1f : 0.74f, 0.88f) });
                    for (int k = 0; k < 4; k++) s.Beam(P(-half * 0.8f, (top + 0.02f) * size, -l * 0.8f + l * 0.42f * k), P(half * 0.8f, (top + 0.02f) * size, -l * 0.8f + l * 0.42f * k), 0.06f * size);
                }
                for (int e = -1; e <= 1; e += 2) s.Box(P(0f, 0.36f * size, e * l * 1.01f), new Vector3(half * 1.7f, 0.14f * size, 0.12f * size), q);
            }
            if (part == Glass)
            {
                if (kind == 0) Forms.Loft(s, new[] { Cut(-l * 0.68f, half * 0.86f, 0.78f, 0.86f, 0.9f), Cut(-l * 0.42f, half * 0.86f, 0.78f, 1.19f, 0.76f), Cut(l * 0.1f, half * 0.86f, 0.78f, 1.19f, 0.76f), Cut(l * 0.4f, half * 0.86f, 0.76f, 0.84f, 0.9f) });
                else
                {
                    int n = kind == 2 ? 6 : 2;
                    for (int e = -1; e <= 1; e += 2) for (int k = 0; k < n; k++) s.Box(P(e * half * 0.985f, (kind == 2 ? 1.5f : 1.3f) * size, Mathf.Lerp(-l * 0.72f, l * (kind == 2 ? 0.76f : 0.34f), k / (n - 1f))), new Vector3(0.09f * size, 0.42f * size, len * 0.66f / n), q);
                    s.Box(P(0f, (kind == 2 ? 1.5f : 1.42f) * size, l * (kind == 2 ? 1f : 0.62f)), new Vector3(half * 1.6f, 0.5f * size, 0.1f * size), q * Quaternion.Euler(kind == 2 ? 0f : -24f, 0f, 0f)).Box(P(0f, 1.4f * size, -l), new Vector3(half * 1.4f, 0.4f * size, 0.08f * size), q);
                }
            }
            if (part == Tyre)
                for (int e = -1; e <= 1; e += 2) for (int k = -1; k <= 1; k += 2)
                    s.Lathe(new[] { new Vector2(0f, 0.11f), new Vector2(0.15f, 0.12f), new Vector2(0.29f, 0.1f), new Vector2(0.31f, 0f), new Vector2(0.29f, -0.1f), new Vector2(0.15f, -0.12f), new Vector2(0f, -0.11f) }.Select(v => v * size).ToArray(), 12, P(e * half * 0.93f, 0.3f * size, k * l * 0.62f), q * Quaternion.Euler(0f, 0f, 90f));
            if (part == Tail) for (int e = -1; e <= 1; e += 2) s.Box(P(e * half * 0.72f, (kind == 0 ? 0.62f : 0.72f) * size, -l * 1.005f), new Vector3(half * 0.34f, 0.11f * size, 0.07f), q);
        }
    }

    /// <summary>
    /// A line of solid things standing across the lane, fixed to the place: they come at the scenery's own pace, along its bends,
    /// and each is level with the ring for as long as it is deep. A part of one may be a growth or loose rock that shots break.
    /// </summary>
    public abstract class Reach : Hazard
    {
        protected sealed class Plug { public float At, Half; public int Hp; public Transform T; public Color Dust; }
        protected sealed class Row { public float S, At, Swing, Phase; public int N, Kind; public bool Free, Built, Done, Told; public Transform T; public readonly List<Plug> Plugs = new List<Plug>(); public readonly List<Transform> Moving = new List<Transform>(); }
        protected const float First = 150f;
        protected readonly List<Row> Rows = new List<Row>();
        protected float Flown, Speed = 32f;
        float hurt, scored, end = First;

        protected static T Begin<T>(Game g, string name) where T : Reach
        {
            var go = new GameObject(name);
            go.transform.SetParent(g.HazardRoot, false);
            var r = go.AddComponent<T>();
            r.Speed = Tide.Pace;
            return r;
        }

        protected Row Add(float after, int kind, float at)
        {
            end += after * Speed;
            var r = new Row { S = end, N = Rows.Count, Kind = kind, At = Tunnel.Wrap(at) };
            Rows.Add(r);
            return r;
        }

        protected virtual float Deep => 1.8f;
        protected abstract void Build(Row r);
        /// <summary>t: seconds until the row is level with the ring; below 0 it has gone by.</summary>
        protected virtual void Pose(Row r, float t, float dt) { }
        /// <summary>Does it touch a hull at p, in world units across the lane, with t seconds still to go?</summary>
        protected abstract bool Solid(Row r, Vector2 p, float hull, float t);

        protected static bool Within(float at, float half, Vector2 p, float hull) => Mathf.Abs(Tunnel.Delta(at, Mathf.Atan2(p.y, p.x))) < half + hull / Mathf.Max(1f, p.magnitude);
        static Plug Stopping(Row r, Vector2 p, float hull)
        {
            if (p.magnitude < 4.5f) return null;
            foreach (Plug q in r.Plugs) if (q.Hp > 0 && Within(q.At, q.Half, p, hull)) return q;
            return null;
        }
        bool Hits(Row r, Vector2 p, float hull, float t) => !r.Free && (Solid(r, p, hull, t) || Stopping(r, p, hull) != null);

        public override void Tick(float dt, Game game)
        {
            Speed = Tide.Pace;
            Flown += Speed * dt;
            hurt -= dt;
            PlayerShip ship = game.Player;
            bool any = false;
            foreach (Row r in Rows)
            {
                if (r.Done) continue;
                any = true;
                float z = r.S - Flown;
                if (z > 170f) break;
                if (!r.Built)
                {
                    r.Built = true;
                    r.T = Smith.Node(transform, "Row");
                    Build(r);
                }
                r.T.localPosition = Tide.Lane(z) + Vector3.forward * z;
                Pose(r, z / Speed, dt);
                if (z < -22f) { r.Done = true; Destroy(r.T.gameObject); continue; }
                if (hurt <= 0f && ship.Alive && Mathf.Abs(z - ship.Position.z) < Deep && Hits(r, ship.Position, HullHalf * 0.85f, z / Speed)) { hurt = 0.6f; game.PlayerCrash(); }
            }
            scored += dt;
            if (scored > 1f && ship.Alive && Rows[0].S < Flown) { scored = 0f; game.AddScore(100, ship.Position); }
            if (!any) Remove();
        }

        public override bool Threatens(float angle, float within)
        {
            Vector2 p = Yard.At(angle, Tunnel.RingRadius);
            float first = float.NaN;
            foreach (Row r in Rows)
            {
                float z = r.S - Flown;
                if (r.Done || r.Free || z < -Deep - 0.2f) continue;
                if (float.IsNaN(first)) first = z;
                if (z > Speed * within + Deep || z > first + Speed * 0.3f) return false;       // the nearest first
                if (Hits(r, p, HullHalf + 0.25f, Mathf.Max(0f, z / Speed) < 0.1f ? z / Speed : 0f)) return true;
            }
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (Row r in Rows)
            {
                float z = r.S - Flown;
                if (r.Done || r.Free || z < 2f || z < prevZ) continue;
                if (z > zz) return false;
                Vector2 p = b - Tide.Lane(z);
                Plug q = Stopping(r, p, 0.3f);
                if (q == null && !Solid(r, p, 0.05f, z / Speed)) continue;
                Effects.I.Sparks(b, q != null ? q.Dust : Yard.Gold, 2);
                if (q != null && (q.Hp -= damage) <= 0) Shatter(q, game);
                return true;
            }
            return false;
        }

        void Shatter(Plug q, Game game)
        {
            Vector3 at = q.T.TransformPoint(Yard.At(q.At, 8.5f));
            Breakup.I.Wreck(q.T, at, new Vector3(0f, 0f, -Speed * 0.55f), 1.3f, 1.3f, 0f, 22, 0.2f);
            q.T.gameObject.SetActive(false);
            Effects.I.Debris(at, q.Dust, 9, 1.3f);
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.7f);
            Juice.I.Shake(0.18f);
            game.AddScore(150, at);
        }
    }

    /// <summary>
    /// What hangs in the water of a stage: slow gas-like banks of silt standing off the lane, and bright flecks that stream by with
    /// the current. It touches nothing.
    /// </summary>
    public sealed class Silt : StageScene
    {
        const int Flecks = 46, Banks = 16;
        readonly Transform[] flecks = new Transform[Flecks];
        readonly MeshRenderer[] banks = new MeshRenderer[Banks];
        readonly Vector3[] at = new Vector3[Flecks + Banks];
        Color tint;
        float clear;

        public static void Create(Game g, Color fleck, Color bank, float clear)
        {
            var s = Begin<Silt>(g, "Silt");
            s.tint = bank; s.clear = clear;
            Material bright = Look.Glow(fleck, 0.85f), soft = Look.Cloud(bank, true);
            for (int i = 0; i < Flecks; i++)
            {
                s.flecks[i] = MeshKit.Child(s.transform, "Fleck", MeshKit.Octa(0.035f + 0.02f * (i % 3), 0.035f + 0.02f * (i % 3), 0.5f), bright, Vector3.zero, Vector3.zero).transform;
                s.at[i] = s.Place(3.5f + 9f * Random.value, Random.Range(-14f, 150f));
            }
            for (int i = 0; i < Banks; i++)
            {
                s.banks[i] = MeshKit.Child(s.transform, "Bank", Look.CloudCard(i), soft, Vector3.zero, new Vector3(0f, 0f, i * 67f)).GetComponent<MeshRenderer>();
                s.at[Flecks + i] = s.Place(clear + 9f * Random.value, i * 168f / Banks - 12f);
            }
            s.Step(0f);
        }

        Vector3 Place(float r, float z) { float a = Random.value * Tunnel.TwoPi; return Yard.At(a, r, z); }

        protected override void Step(float dt)
        {
            for (int i = 0; i < at.Length; i++)
            {
                at[i].z -= Rail * (i < Flecks ? 1.1f : 0.8f) * dt;
                if (at[i].z < -15f) at[i] = Place(i < Flecks ? 3.5f + 9f * Random.value : clear + 9f * Random.value, 156f);
                Vector3 p = at[i] + Tide.Lane(at[i].z) + new Vector3(0f, 0.25f * Mathf.Sin(Age + i), 0f);
                if (i < Flecks) { flecks[i].localPosition = p; continue; }
                MeshRenderer b = banks[i - Flecks];
                b.transform.localPosition = p;
                b.transform.localScale = Vector3.one * (9f + 4f * Forms.Hash(i));
                float seen = Mathf.Clamp01((at[i].z + 8f) / 22f) * Mathf.Clamp01((150f - at[i].z) / 50f);
                Color c = tint * (0.75f * seen); c.a = 0.75f * seen;
                Look.Fade(b, c, Color.black, 0.999f);
            }
        }

        protected override void OnDestroy() { }     // all it is made of is shared
    }

    // ================================================================ 23

    /// <summary>
    /// The drowned causeway, over and over across the way: a road on its embankment, wall to wall. One side of it stands and kills;
    /// the other is open water. Where two roads run one above the other there is only the slot between them, and one end of that
    /// is shut by a fallen section. Its signals still work: green over the open side, red along the solid one.
    /// </summary>
    public sealed class CausewaySpans : Reach
    {
        const int Single = 0, Twin = 1;
        const float Low = -1.7f, Slot = 3.5f, Side = 4.4f;

        public static CausewaySpans Create(Game g, (float after, float open, bool twin)[] list)
        {
            var c = Begin<CausewaySpans>(g, "Causeway Spans");
            float you = g.Player.Angle;
            foreach ((float after, float open, bool twin) in list) c.Add(after, twin ? Twin : Single, you + open);
            return c;
        }

        protected override float Deep => 3f;

        // In a single span's own frame the open side is up; in a double deck's it is to the right.
        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            Vector2 q = Forge.Turn(-(r.At * Mathf.Rad2Deg - (r.Kind == Twin ? 0f : 90f))) * p;
            return r.Kind == Single ? q.y < Low + hull : Mathf.Abs(q.y) > Slot - hull || q.x < -Side + hull;
        }

        protected override void Build(Row r)
        {
            int kind = r.N % 2;
            r.T.localRotation = Forge.Turn(r.At * Mathf.Rad2Deg - (r.Kind == Twin ? 0f : 90f));
            float top = r.Kind == Single ? Low : -Slot;
            Transform lower = Smith.Node(r.T, "Road", new Vector3(0f, top, 0f));
            Road(lower, kind);
            Lamps(lower, "span-red-" + kind, Tide.Stop, s => { for (int k = -4; k <= 4; k++) s.Box(new Vector3(k * 2.5f, -0.95f, -3.12f), new Vector3(0.62f, 0.3f, 0.12f)); });
            if (r.Kind == Single)
            {
                // Signal masts either side of the open water, green heads turned to you.
                Signals(r.T, "single", true, new Vector3(-13.6f, top, -1.5f), new Vector3(13.6f, top, -1.5f));
                return;
            }
            Transform upper = Smith.Node(r.T, "Upper Road", new Vector3(0f, Slot, 0f));
            upper.localRotation = Quaternion.Euler(0f, 0f, 180f);
            Road(upper, kind + 2);
            Lamps(upper, "span-red-" + kind, Tide.Stop, s => { });
            // The section that has come down across the far end of the slot, with its road still on it.
            Act01A.Weld(r.T, "span-fallen-" + kind, Skins.Grown(Surface.Stone, Tide.Concrete * 1.05f, 4.2f, 0.05f), s =>
            {
                for (int i = 0; i < 4; i++)
                {
                    float x = -Side - 1.3f - 2.9f * i;
                    s.Box(new Vector3(x, 0.25f * (i % 2 == 0 ? 1f : -1f), 0.7f * (Forms.Hash(i, kind) - 0.5f)), new Vector3(2.7f, Slot * 2f + 0.5f, 3.6f), Quaternion.Euler(4f * (Forms.Hash(i, 2) - 0.5f), 0f, 5f * (Forms.Hash(kind, i + 4) - 0.5f) * (i == 0 ? 0f : 1f)));
                }
            });
            Act01A.Weld(r.T, "span-bars-" + kind, Smith.Plate(Tide.Rust, 1.4f), s =>
            {
                for (int i = 0; i < 7; i++) { float y = (i - 3) * 0.95f; s.Rod(new Vector3(-Side - 0.3f, y, -1.2f), new Vector3(-Side + 0.35f + 0.2f * (i % 2), y - 0.25f, -1.7f), 0.07f, 5, 0f); }
                s.Beam(new Vector3(-Side - 0.2f, -3f, -2.05f), new Vector3(-11.5f, 2.9f, -2.05f), 0.34f).Beam(new Vector3(-Side - 0.2f, 3f, -2.05f), new Vector3(-11.5f, -2.9f, -2.05f), 0.34f);
            });
            Lamps(r.T, "span-cross", Tide.Stop, s => { for (int i = 0; i < 3; i++) s.Box(new Vector3(-Side - 1.1f, (i - 1) * 2.1f, -2.02f), new Vector3(0.7f, 0.7f, 0.14f), Forge.Turn(45f)); });
            Signals(r.T, "twin", false, new Vector3(12.4f, -Slot, -1.5f), new Vector3(12.4f, Slot, -1.5f));
        }

        static void Lamps(Transform on, string name, Color c, Action<Sculpt> cut) => Act01A.Weld(on, name, Look.Glow(c, 1.9f), cut);

        /// <summary>The road, its deck's upper face at y 0, on an embankment that goes down out of sight.</summary>
        static void Road(Transform on, int kind)
        {
            Act01A.Weld(on, "span-deck-" + kind, Skins.Grown(Surface.Stone, Tide.Concrete * 1.15f, 5f, 0.05f), s =>
            {
                // Laid in sections, no two quite level.
                for (int i = 0; i < 9; i++)
                {
                    float x = (i - 4) * 7f;
                    s.Box(new Vector3(x, -0.45f - 0.12f * Forms.Hash(i, kind), 0f), new Vector3(6.86f, 0.9f, 6f), Quaternion.Euler(0f, 0f, 0.7f * (Forms.Hash(kind, i) - 0.5f)));
                    s.Box(new Vector3(x, -1.05f, 0f), new Vector3(0.9f, 0.5f, 6.3f));
                }
                if (kind < 2) for (int i = -6; i <= 6; i++) if (Mathf.Abs(i) > 2) for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(i * 4.4f, 0.3f, e * 2.75f), new Vector3(3.9f, 0.62f, 0.3f), Quaternion.Euler(0f, 0f, 3f * (Forms.Hash(i + 9, kind + e) - 0.5f)));
            });
            Act01A.Weld(on, "span-bank-" + kind, Skins.Grown(Surface.Stone, Tide.Concrete * 0.72f, 6.5f, 0.05f), s =>
            {
                for (int i = 0; i < 12; i++)
                {
                    float x = (i - 5.5f) * 5f, h = 24f + 4f * Forms.Hash(i, kind);
                    s.Box(new Vector3(x, -1.2f - h * 0.5f, 0.25f), new Vector3(4.98f, h, 4.7f));
                    // A buttress on every joint, stepped out toward its foot.
                    for (int k = 0; k < 3; k++) s.Box(new Vector3(x - 2.5f, -3.4f - k * 5f - 3.6f, -2.2f - 0.28f * k), new Vector3(1.3f + 0.25f * k, k == 0 ? 5.2f : 7.2f, 0.9f));
                }
            });
            Act01A.Weld(on, "span-arches-" + kind, Look.Lit(new Color(0.02f, 0.045f, 0.055f)), s =>
            {
                // Blind culverts between the buttresses, grated and black.
                for (int i = 0; i < 11; i++)
                {
                    float x = (i - 5f) * 5f;
                    s.Box(new Vector3(x, -5.6f, -2.16f), new Vector3(2.5f, 3.6f, 0.1f)).Box(new Vector3(x, -3.65f, -2.16f), new Vector3(1.6f, 0.6f, 0.1f));
                }
            });
            Act01A.Weld(on, "span-iron-" + kind, Smith.Plate(Tide.Rust * 0.9f, 1.6f), s =>
            {
                for (int i = 0; i < 11; i++) { float x = (i - 5f) * 5f; for (int k = -2; k <= 2; k++) s.Beam(new Vector3(x + k * 0.5f, -3.4f, -2.28f), new Vector3(x + k * 0.5f, -7.4f, -2.28f), 0.11f); }
                s.Beam(new Vector3(-30f, -2.1f, -2.6f), new Vector3(30f, -2.1f, -2.6f), 0.36f).Beam(new Vector3(-30f, -2.7f, -2.5f), new Vector3(30f, -2.7f, -2.5f), 0.2f);
            });
            if (kind >= 2) return;
            // Whoever was still on it: well out to either side, off the way you fly.
            TransitTunnel.Vehicles(on, "span-cars-" + kind, 1f, (s, part) =>
            {
                for (int i = 0; i < 6; i++) Tide.Vehicle(s, Tide.PartOf(part, i), new Vector3((i < 3 ? -1f : 1f) * (14f + 4.6f * (i % 3)), 0f, i % 2 == 0 ? 1.2f : -1.2f), Quaternion.Euler(0f, 90f + 16f * (Forms.Hash(i, kind) - 0.5f), 0f), (i + kind) % 3, 1.05f);
            });
        }

        static void Signals(Transform on, string name, bool up, Vector3 left, Vector3 right)
        {
            Vector3 rise = up ? Vector3.up : Vector3.zero;
            Act01A.Weld(on, "signal-mast-" + name, Smith.Plate(Tide.Iron * 1.3f, 1.2f), s =>
            {
                foreach (Vector3 foot in new[] { left, right })
                {
                    float way = up ? 1f : -Mathf.Sign(foot.y);
                    Vector3 head = foot + new Vector3(0f, way * (up ? 8.4f : 2.4f), 0f);
                    s.Beam(foot, head + new Vector3(0f, way * 1.6f, 0f), 0.42f).Box(foot + new Vector3(0f, way * 0.3f, 0f), new Vector3(1.2f, 0.6f, 1.2f));
                    s.Box(head, new Vector3(1.5f, up ? 3.6f : 1.7f, 0.5f)).Box(head + new Vector3(0f, 0.95f, -0.45f), new Vector3(1.2f, 0.12f, 0.7f));
                    if (up) s.Beam(foot + new Vector3(0f, 5f, 0f), foot + new Vector3(0f, 0f, 1.6f), 0.18f);
                }
            });
            Act01A.Weld(on, "signal-green-" + name, Look.Glow(Tide.Go, 1.9f), s =>
            {
                foreach (Vector3 foot in new[] { left, right })
                {
                    Vector3 head = foot + new Vector3(0f, up ? 8.4f : -Mathf.Sign(foot.y) * 2.4f, -0.3f);
                    s.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.52f, 0f), new Vector2(0.45f, 0.14f), new Vector2(0f, 0.2f) }, 12, head + new Vector3(0f, up ? 0.9f : 0f, 0f), Quaternion.Euler(-90f, 0f, 0f));
                    if (up) s.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.52f, 0f), new Vector2(0.45f, 0.14f), new Vector2(0f, 0.2f) }, 12, head + new Vector3(0f, -0.7f, 0f), Quaternion.Euler(-90f, 0f, 0f));
                }
            });
            Material glare = Look.Halo(Tide.Go, 0.42f);
            foreach (Vector3 foot in new[] { left, right }) MeshKit.Child(on, "Signal Glare", Look.HaloCard, glare, foot + new Vector3(0f, up ? 8.6f : -Mathf.Sign(foot.y) * 2.4f, -0.8f), Vector3.zero, 6f);
        }
    }

    /// <summary>
    /// The stage's set piece: the transit tunnel under the causeway, flooded and without power. Nothing lights it but your own
    /// engines on the wall beside you, and the reflectors of the vehicles standing nose to tail along its floor. Where the queue
    /// has been swept into a heap it is solid.
    /// </summary>
    public sealed class TransitTunnel : Reach
    {
        const int Bore = 0, Heap = 1, Mouth = 2;
        const float Pitch = 8f, Wall = 13.4f, Floor = -11.6f, Half = 0.78f;
        static readonly Color Warm = new Color(1f, 0.6f, 0.3f);
        MeshRenderer glow, pool;

        public static TransitTunnel Create(Game g)
        {
            var t = Begin<TransitTunnel>(g, "Transit Tunnel");
            float you = g.Player.Angle, step = Pitch / t.Speed;
            // Which stretches the queue has piled up in, and where round the bore each heap lies.
            var heaps = new Dictionary<int, float> { [8] = you, [14] = you + 2.2f, [20] = you + 0.7f, [25] = you - 1.3f, [30] = you + 2.9f, [35] = you + 1.2f, [40] = you - 0.6f, [45] = you + 0.9f };
            for (int i = 0; i < 52; i++)
            {
                Row r = t.Add(i == 0 ? 0f : step, i == 0 || i == 51 ? Mouth : heaps.ContainsKey(i) ? Heap : Bore, heaps.TryGetValue(i, out float at) ? at : 0f);
                r.Free = r.Kind != Heap;
            }
            t.glow = MeshKit.Child(t.transform, "Engine Light", Look.HaloCard, Look.Halo(Warm, 0.3f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            t.pool = MeshKit.Child(t.transform, "Engine Light Ahead", Look.HaloCard, Look.Halo(Warm, 0.16f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            return t;
        }

        protected override float Deep => 2.6f;
        protected override bool Solid(Row r, Vector2 p, float hull, float t) => r.Kind == Heap && p.magnitude > 4.8f - hull && Within(r.At, Half, p, hull);

        protected override void Build(Row r)
        {
            int kind = r.N % 3;
            Act01A.Weld(r.T, "bore-wall-" + kind, Skins.Grown(Surface.Stone, new Color(0.13f, 0.16f, 0.165f), 5.5f, 0.05f), s =>
            {
                const int n = 14;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Tunnel.TwoPi / n, b = (i + 1) * Tunnel.TwoPi / n, o = Wall + 0.25f * Forms.Hash(i, kind);
                    s.Face(Yard.At(a, o), Yard.At(b, o), Yard.At(b, o, Pitch + 0.1f), Yard.At(a, o, Pitch + 0.1f), -Yard.At((a + b) * 0.5f, 1f));
                }
                s.Box(new Vector3(0f, Floor - 0.5f, Pitch * 0.5f), new Vector3(13.6f, 1f, Pitch + 0.06f));
            });
            Act01A.Weld(r.T, "bore-hoop-" + kind, Smith.Plate(Tide.Iron * (kind == 0 ? 1.2f : 0.9f), 2.2f), s =>
            {
                for (int i = 0; i < 14; i++) s.Beam(Yard.At(i * Tunnel.TwoPi / 14f, Wall - 0.25f), Yard.At((i + 1) * Tunnel.TwoPi / 14f, Wall - 0.25f), kind == 0 ? 0.75f : 0.4f);
                for (int e = -1; e <= 1; e += 2) s.Beam(Yard.At(Mathf.PI * 0.5f + e * 0.95f, Wall - 0.5f), Yard.At(Mathf.PI * 0.5f + e * 0.95f, Wall - 0.5f, Pitch), 0.3f).Box(new Vector3(e * 6.4f, Floor + 0.35f, Pitch * 0.5f), new Vector3(0.6f, 0.8f, Pitch));
                if (kind == 1) s.Box(Yard.At(Mathf.PI * 0.5f, Wall - 1.2f, 2f), new Vector3(3.4f, 0.5f, 2f)).Beam(Yard.At(1.2f, Wall - 0.6f, 5f), Yard.At(0.7f, Wall - 1.8f, 6f), 0.16f);
            });
            Vehicles(r.T, "bore-queue-" + kind, 1.3f, (s, part) => Queue(s, part, kind));
            if (r.Kind == Mouth) Portal(r.T);
            if (r.Kind != Heap) return;
            Transform heap = Smith.Node(r.T, "Heap");
            heap.localRotation = Forge.Turn(r.At * Mathf.Rad2Deg);
            Vehicles(heap, "bore-heap-" + r.N % 2, 1.5f, (s, part) => Pile(s, part, r.N % 2));
        }

        internal static void Vehicles(Transform on, string name, float glow, Action<Sculpt, int> cut)
        {
            Act01A.Weld(on, name + "-a", Smith.Plate(new Color(0.21f, 0.225f, 0.23f), 3.5f), s => cut(s, Tide.Body));
            Act01A.Weld(on, name + "-b", Smith.Plate(new Color(0.1f, 0.145f, 0.18f), 3.5f), s => cut(s, Tide.BodyB));
            Act01A.Weld(on, name + "-c", Smith.Plate(new Color(0.2f, 0.115f, 0.08f), 3.5f), s => cut(s, Tide.BodyC));
            Act01A.Weld(on, name + "-tyre", Look.Lit(new Color(0.035f, 0.035f, 0.04f)), s => cut(s, Tide.Tyre));
            Act01A.Weld(on, name + "-glass", Look.Lit(new Color(0.03f, 0.05f, 0.06f)), s => cut(s, Tide.Glass));
            Act01A.Weld(on, name + "-tail", Look.Glow(new Color(1f, 0.16f, 0.07f), glow), s => cut(s, Tide.Tail));
        }

        /// <summary>The queue on the floor, three lanes of it.</summary>
        static void Queue(Sculpt s, int part, int kind)
        {
            for (int i = 0; i < 6; i++) Tide.Vehicle(s, Tide.PartOf(part, i + kind), new Vector3((i % 3 - 1) * 3.6f, Floor, i < 3 ? 2f : 6f), Quaternion.Euler(0f, 14f * (Forms.Hash(i, kind) - 0.5f), 0f), 0);
        }

        /// <summary>What the water swept together, wedged in against the wall round angle 0.</summary>
        static void Pile(Sculpt s, int part, int kind)
        {
            for (int ring = 0, n = 0; ring < 4; ring++)
                for (int i = 0; i < 3 + ring; i++, n++)
                {
                    float d = 5.6f + 2f * ring, a = Mathf.Lerp(-Half * 0.84f, Half * 0.84f, i / (2f + ring)), j = Forms.Hash(n, kind) - 0.5f;
                    Tide.Vehicle(s, Tide.PartOf(part, n), Yard.At(a, d, j * 1.4f), Forge.Turn(a * Mathf.Rad2Deg - 90f + 60f * j) * Quaternion.Euler(24f * (Forms.Hash(n, 5) - 0.5f), 90f * (n % 2) + 30f * (Forms.Hash(n, 7) - 0.5f), 0f), n % 4 == 1 ? 1 : 0, 1.05f);
                }
        }

        /// <summary>The portal in its hillside of concrete, that the bore goes in by and comes out of.</summary>
        static void Portal(Transform on)
        {
            Act01A.Weld(on, "bore-portal", Skins.Grown(Surface.Stone, Tide.Concrete, 7f, 0.05f), s =>
            {
                const int n = 28;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Tunnel.TwoPi / n, b = (i + 1) * Tunnel.TwoPi / n;
                    s.Face(Yard.At(a, Wall, -0.6f), Yard.At(b, Wall, -0.6f), Yard.At(b, 46f, 2f + 3f * Forms.Hash(i + 1, 3)), Yard.At(a, 46f, 2f + 3f * Forms.Hash(i, 3)), Vector3.back);
                    if (i % 2 == 0) s.Beam(Yard.At(a, Wall + 1f, -0.9f), Yard.At(a, 30f, 0.4f), 1.5f);
                    s.Beam(Yard.At(a, Wall + 0.7f, -1.1f), Yard.At(b, Wall + 0.7f, -1.1f), 1.5f);
                }
            });
            Act01A.Weld(on, "bore-portal-light", Look.Glow(Tide.Stop, 1.5f), s => { for (int k = -3; k <= 3; k++) s.Box(Yard.At(Mathf.PI * 0.5f + k * 0.16f, Wall + 0.8f, -2f), new Vector3(0.9f, 0.34f, 0.2f), Forge.Turn(k * 9f)); });
        }

        public override void Tick(float dt, Game game)
        {
            base.Tick(dt, game);
            if (Dead) return;
            float into = Flown - First, left = Rows[Rows.Count - 1].S - Flown;
            bool inside = into > -34f && left > 0f;
            if (inside) Haze.Shift(new Color(0.012f, 0.03f, 0.036f), 16f, Mathf.Clamp(left + 40f, 60f, 105f), 1f, 0.4f, 3f);
            // Your engines on the wall beside you, running along it with you.
            float k = Mathf.Clamp01(into / 16f) * Mathf.Clamp01(left / 16f) * (0.9f + 0.1f * Mathf.Sin(Time.time * 37f)), a = game.Player.Angle;
            Look.Fade(glow, Warm * (0.34f * k), Color.black, 0.999f);
            Look.Fade(pool, Warm * (0.2f * k), Color.black, 0.999f);
            glow.transform.localPosition = Yard.At(a, Wall - 1f, 1.5f);
            glow.transform.localRotation = Forge.Turn(a * Mathf.Rad2Deg);
            glow.transform.localScale = new Vector3(6f, 15f, 1f);
            pool.transform.localPosition = Yard.At(a, Wall - 1.2f, 20f) + Tide.Lane(20f);
            pool.transform.localRotation = glow.transform.localRotation;
            pool.transform.localScale = new Vector3(9f, 24f, 1f);
        }
    }

    // ================================================================ 25

    /// <summary>
    /// Down the inside of the skeleton. Ribs swing shut from both sides like bars and leave the lane open only above and below
    /// them; vertebrae stand right across it, each with one gap in its arch, a little further round than the last. In some of them a
    /// pale growth has filled a second gap; shots clear it.
    /// </summary>
    public sealed class RibCage : Reach
    {
        public const int Ribs = 0, Vertebra = 1, Choked = 2;
        const float Bars = 4.5f, Tip = 2.6f, Gap = 0.62f, Inner = 4.8f;
        const float Swing = 10f;
        float creak;

        public static RibCage Create(Game g, (float after, float open, int kind)[] list)
        {
            var c = Begin<RibCage>(g, "Rib Cage");
            float you = g.Player.Angle;
            foreach ((float after, float open, int kind) in list) c.Add(after, kind, you + open);
            return c;
        }

        protected override float Deep => 1.9f;

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            if (r.Kind == Ribs)
            {
                Vector2 q = Forge.Turn(90f - r.At * Mathf.Rad2Deg) * p;       // its open ways are up and down
                return Mathf.Abs(q.y) < Bars + hull && Mathf.Abs(q.x) > Tip + Swing * Out(t) - hull;
            }
            if (p.magnitude < Inner - hull) return false;
            float way = Mathf.Abs(Tunnel.Delta(r.At, Mathf.Atan2(p.y, p.x))), edge = hull / Mathf.Max(1f, p.magnitude);
            return way > Gap - edge && (r.Kind == Vertebra || way < Mathf.PI - Gap + edge);
        }

        /// <summary>How far the ribs still stand open.</summary>
        static float Out(float t) => t > 0f ? Tunnel.EaseInOut((t - 0.5f) / 1.25f) : 0f;

        protected override void Build(Row r)
        {
            int seed = r.N % 3;
            Material bone = Skins.Grown(Surface.Rock, Tide.Bone * (0.8f - 0.08f * seed), 9f, 0.07f), old = Skins.Grown(Surface.Rock, Tide.Bone * 0.5f, 6f, 0.06f);
            r.T.localRotation = Forge.Turn(r.At * Mathf.Rad2Deg - (r.Kind == Ribs ? 90f : 0f));
            if (r.Kind == Ribs)
            {
                for (int e = -1; e <= 1; e += 2)
                    for (int k = 0; k < 4; k++)
                    {
                        Transform rib = Smith.Node(r.T, "Rib");
                        r.Moving.Add(rib);
                        float side = e, y = (k - 1.5f) * 2.4f;
                        Act01A.Weld(rib, $"cage-rib-{e}-{k}-{seed}", bone, s =>
                        {
                            // Out of the dark at the side, up over its own bow, and in to a worn point.
                            float bow = 2.4f + 1.2f * Forms.Hash(k, seed);
                            s.Tube(new[] { new Vector3(side * 34f, y * 1.9f, 10f), new Vector3(side * 25f, y * 1.55f + bow, 5f), new Vector3(side * 17f, y * 1.2f + bow * 0.7f, 1.6f), new Vector3(side * 11f, y * 1.04f + bow * 0.2f, 0.3f), new Vector3(side * 6.6f, y, 0f), new Vector3(side * 3.6f, y * 0.98f, -0.1f), new Vector3(side * Tip, y * 0.95f, -0.2f) }, new[] { 1.9f, 1.7f, 1.45f, 1.15f, 0.96f, 0.72f, 0.12f }, 9, 1f);
                        });
                        Act01A.Weld(rib, $"cage-rot-{e}-{k}-{seed}", old, s =>
                        {
                            for (int i = 0; i < 3; i++) { float x = 6f + 3.2f * i + Forms.Hash(k, i); s.Lump(new Vector3(side * x, y * (x > 10f ? 1.04f : 1f) + 0.3f, -0.72f), new Vector3(0.7f, 0.5f, 0.42f), Quaternion.Euler(0f, 0f, 40f * i), 0.19f, 7, 4); }
                        });
                    }
                return;
            }
            bool choked = r.Kind == Choked;
            Act01A.Weld(r.T, $"cage-arch-{seed}-{choked}", bone, s =>
            {
                if (choked) s.Arch(Gap, Mathf.PI - Gap, Inner, 12.6f, 3.4f, seed).Arch(Mathf.PI + Gap, Tunnel.TwoPi - Gap, Inner, 12.6f, 3.4f, seed + 1);
                else s.Arch(Gap, Tunnel.TwoPi - Gap, Inner, 12.6f, 3.4f, seed);
                // The wings and the fin, long enough to be lost in the dark on every side.
                for (int k = 0; k < 5; k++)
                {
                    float a = Gap + 0.45f + (Tunnel.TwoPi - Gap * 2f - 0.9f) * k / 4f;
                    if (choked && Mathf.Abs(Tunnel.Delta(a, Mathf.PI)) < Gap + 0.2f) continue;
                    float bend = 0.2f * (Forms.Hash(k, seed) - 0.5f);
                    s.Tube(new[] { Yard.At(a, 10.5f), Yard.At(a + bend * 0.3f, 15f, 0.8f), Yard.At(a + bend, 21f, 3f), Yard.At(a + bend * 1.8f, 29f + 4f * Forms.Hash(k, 7), 7f) }, new[] { 2.4f, 1.8f, 1.25f, 0.2f }, 9, 0.7f);
                }
            });
            Act01A.Weld(r.T, $"cage-pits-{seed}-{choked}", old, s =>
            {
                for (int i = 0; i < 9; i++)
                {
                    float a = Gap + 0.35f + (Tunnel.TwoPi - Gap * 2f - 0.7f) * i / 8f;
                    if (choked && Mathf.Abs(Tunnel.Delta(a, Mathf.PI)) < Gap + 0.25f) continue;
                    s.Lump(Yard.At(a, 9f + 1.4f * (Forms.Hash(i, seed) - 0.5f), -1.62f), new Vector3(1.1f + 0.4f * Forms.Hash(seed, i), 0.7f, 0.4f), Forge.Turn(a * Mathf.Rad2Deg + 90f), 0.16f, 8, 5);
                }
            });
            // Pale lights live along the lip of the gap you can use.
            Act01A.Weld(r.T, "cage-lights-" + seed, Look.Glow(Tide.Pale, 1.35f), s =>
            {
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 7; k++) { float q = 5.6f + 0.95f * k; s.Lump(Yard.At(e * (Gap + 0.05f + 0.03f * Forms.Hash(k, seed)), q, -1.35f - 0.25f * Forms.Hash(seed, k)), Vector3.one * (0.13f + 0.1f * Forms.Hash(k, seed + 4)), Quaternion.identity, 0f, 6, 4); }
            });
            if (!choked) return;
            Transform growth = Smith.Node(r.T, "Growth");
            r.Plugs.Add(new Plug { At = Tunnel.Wrap(r.At + Mathf.PI), Half = Gap, Hp = 9, T = growth, Dust = new Color(0.62f, 0.5f, 0.44f) });
            Act01A.Weld(growth, "cage-growth-" + seed, Skins.Grown(Surface.Hide, new Color(0.4f, 0.27f, 0.23f), 2.4f, 0.12f), s =>
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = Mathf.PI + Gap * 0.86f * (2f * ((i * 0.618f) % 1f) - 1f), q = 5.7f + 6.2f * i / 15f;
                    s.Lump(Yard.At(a, q, -0.5f * Forms.Hash(i, seed)), new Vector3(1.55f, 1.3f, 1.5f) * (0.85f + 0.4f * Forms.Hash(i, seed + 2)), Forge.Turn(i * 57f), 0.19f, 8, 5);
                }
            });
            Act01A.Weld(growth, "cage-spores-" + seed, Look.Glow(new Color(1f, 0.42f, 0.2f), 1.4f), s => { for (int i = 0; i < 12; i++) { float a = Mathf.PI + Gap * 0.8f * (2f * ((i * 0.618f + 0.3f) % 1f) - 1f); s.Lump(Yard.At(a, 5.6f + 0.5f * i, -2f - 0.4f * Forms.Hash(i, 2)), Vector3.one * 0.2f, Quaternion.identity, 0f, 6, 4); } });
        }

        protected override void Pose(Row r, float t, float dt)
        {
            if (r.Kind != Ribs) return;
            for (int i = 0; i < r.Moving.Count; i++)
            {
                float side = i < 4 ? -1f : 1f, own = Out(t - 0.1f * (i % 4));
                r.Moving[i].localPosition = new Vector3(side * Swing * own, 0f, 0f);
                r.Moving[i].localRotation = Quaternion.Euler(0f, side * 16f * own, 0f);
            }
            if (r.Told || t > 0.6f) return;
            r.Told = true;
            if (Time.time < creak) return;
            creak = Time.time + 0.4f;
            AudioHub.I.Play(Sfx.Boom, 0.35f, 0.45f);
            Juice.I.Shake(0.06f);
        }
    }

    /// <summary>
    /// The stage's set piece: the cage opens out and you are inside the skull. Its wall stands across the whole view with two eyes
    /// in it, the light outside coming in through them, and the way on is out through the near one.
    /// </summary>
    public sealed class SkullPassage : StageScene
    {
        const float Eye = 12f;
        static readonly Vector2 Other = new Vector2(-37f, 3f);
        Transform wall;
        readonly List<MeshRenderer> light = new List<MeshRenderer>();
        readonly List<float> strength = new List<float>();
        float z = 168f;
        bool out_;

        public static void Create(Game g)
        {
            var s = Begin<SkullPassage>(g, "Skull");
            Transform w = s.wall = Smith.Node(s.transform, "Wall");
            Material bone = Skins.Grown(Surface.Rock, Tide.Bone * 0.62f, 19f, 0.05f), dark = Skins.Grown(Surface.Rock, Tide.Bone * 0.4f, 11f, 0.05f);
            float Dish(Vector2 p) => -0.0085f * (p - new Vector2(-18f, 4f)).sqrMagnitude + 4.5f;      // it curves in toward you all round
            var face = new Sculpt();
            // The inside of the face: a sheet of plates from the rim of the near eye outward, left open at the far one.
            const int Round = 44, Rings = 12;
            Vector3 P(int i, int k)
            {
                float a = i * Tunnel.TwoPi / Round, r = Eye + 1.2f + 74f * Mathf.Pow(k / (float)Rings, 1.35f);
                Vector2 p = Yard.At(a, r);
                Vector2 off = p - Other;
                if (off.magnitude < Eye + 3f) p = Other + off.normalized * (Eye + 1.4f);
                return new Vector3(p.x, p.y, Dish(p) + 0.8f * (Forms.Hash(i % Round, k) - 0.5f) * (k == 0 ? 0f : 1f));
            }
            for (int k = 0; k < Rings; k++)
                for (int i = 0; i < Round; i++)
                {
                    Vector3 a = P(i, k), b = P(i + 1, k), c = P(i + 1, k + 1), d = P(i, k + 1), m = (a + b + c + d) * 0.25f;
                    if (((Vector2)m - Other).magnitude < Eye + 0.4f) continue;
                    face.Face(a, b, c, d, Vector3.back);
                }
            Forms.Put(w, "Face", face, bone);
            // Both sockets, with their brows, and the struts that run between them and out to the sides.
            var rims = new Sculpt();
            rims.Arch(0f, Tunnel.TwoPi, Eye - 0.4f, Eye + 4.2f, 5.5f, 2, 1f);
            Forms.Put(w, "Near Rim", rims, dark).localPosition = new Vector3(0f, 0f, Dish(new Vector2(Eye, 0f)));
            Forms.Put(w, "Far Rim", new Sculpt().Arch(0f, Tunnel.TwoPi, Eye - 1.4f, Eye + 3.4f, 5f, 5, 1f), dark).localPosition = new Vector3(Other.x, Other.y, Dish(Other + new Vector2(Eye, 0f)));
            var struts = new Sculpt();
            for (int i = 0; i < 9; i++)
            {
                float a = 0.35f + i * 0.7f, from = Eye + 3.4f, to = 50f;
                if (Mathf.Abs(Tunnel.Delta(a, Mathf.PI)) < 0.55f) continue;
                Vector2 u = Yard.At(a, from), v = Yard.At(a + 0.12f, 27f), x = Yard.At(a + 0.3f, to);
                struts.Tube(new[] { new Vector3(u.x, u.y, Dish(u) - 0.6f), new Vector3(v.x, v.y, Dish(v) - 1.6f), new Vector3(x.x, x.y, Dish(x) - 2f) }, new[] { 1.1f, 1.7f, 2.6f }, 8, 0.8f);
            }
            for (int i = 0; i < 6; i++) struts.Tube(new[] { new Vector3(-18.5f + 0.9f * (i % 2), 15f - i * 5.5f, 3f), new Vector3(-18.5f - 0.9f * (i % 2), 11f - i * 5.5f, 2.4f) }, new[] { 1.5f, 1.2f }, 7);      // the ridge of the nose, from behind
            Forms.Put(w, "Struts", struts, dark);
            // The upper teeth, below, seen from inside the mouth.
            var teeth = new Sculpt();
            for (int i = 0; i < 15; i++) { float x = -46f + i * 5f; teeth.Tube(new[] { new Vector3(x, -25f, -2f), new Vector3(x + 0.4f, -31f, -4f), new Vector3(x, -37f - 3f * Forms.Hash(i), -4.5f) }, new[] { 2.1f, 1.7f, 0f }, 7); }
            Forms.Put(w, "Teeth", teeth, bone);
            // Outside: the long muzzle runs on ahead, under you as you come out.
            var muzzle = new Sculpt();
            for (int e = -1; e <= 1; e += 2) muzzle.Tube(new[] { new Vector3(-18f + e * 14f, -22f, 4f), new Vector3(-18f + e * 11f, -23f, 34f), new Vector3(-18f + e * 6f, -26f, 66f), new Vector3(-18f + e * 1.5f, -31f, 90f) }, new[] { 6f, 5f, 3.6f, 0.6f }, 9, 0.8f);
            Forms.Put(w, "Muzzle", muzzle, bone);
            s.Shaft(Vector2.zero, 1f); s.Shaft(Other, 0.8f);
            s.Step(0f);
        }

        /// <summary>The light that stands in a socket and leans in through it.</summary>
        void Shaft(Vector2 at, float k)
        {
            for (int i = 0; i < 4; i++)
            {
                light.Add(MeshKit.Child(wall, "Light", Look.HaloCard, Look.Halo(Tide.Pale, 0.1f), new Vector3(at.x + 0.6f * i, at.y - 1.1f * i, 9f - 9f * i), new Vector3(0f, 0f, 24f), 24f + 5f * i).GetComponent<MeshRenderer>());
                strength.Add(k * (i == 0 ? 0.3f : 0.12f));
            }
        }

        protected override void Step(float dt)
        {
            // It fills the view for a while before it lets you go.
            z -= (z > 70f ? 24f : z > 8f ? 15f : 34f) * dt;
            wall.localPosition = Tide.Lane(z) + Vector3.forward * z;
            float near = Mathf.InverseLerp(125f, 60f, z), gone = Mathf.Clamp01((z + 6f) / 30f);
            for (int i = 0; i < light.Count; i++) Look.Fade(light[i], Tide.Pale * (strength[i] * near * gone), Color.black, 0.999f);
            if (z > 6f) Haze.Shift(new Color(0.02f, 0.055f, 0.075f), 24f, 160f, 0.9f, 0.4f, 1.2f);
            else if (!out_) { out_ = true; Haze.Shift(new Color(0.2f, 0.46f, 0.54f), 12f, 120f, 0.9f, 0.7f, 5f); AudioHub.I.Play(Sfx.WallPass, 1f, 0.5f); Juice.I.Shake(0.25f); Juice.I.Kick(4f); }
            if (z < -110f) Destroy(gameObject);
        }

        protected override void OnDestroy() => Wrecks.Release(gameObject);
    }

    // ================================================================ 26

    /// <summary>
    /// The gorge: a sea on its floor, another lying against its roof, and rock down both sides that comes in close where the way is
    /// tightest. Both seas run with the current and follow every bend.
    /// </summary>
    public sealed class SeaGorge : StageScene
    {
        /// <summary>One sea: a grid of facets whose rows run toward you along the rail.</summary>
        sealed class Sea
        {
            const int Nx = 17, Nz = 40;
            const float Wide = 64f, Step = 4.6f, Back = -15f;
            readonly Vector3[] v = new Vector3[(Nx - 1) * (Nz - 1) * 6];
            readonly Vector3[] grid = new Vector3[Nx * Nz];
            readonly Mesh mesh;
            readonly float y, up;
            readonly Water.Sheet wet;      // drawn as moving water in its place (RSG-T303)
            public Sea(SeaGorge gorge, Transform on, float y, float up, Material m)
            {
                this.y = y; this.up = up;
                var t = new int[v.Length];
                for (int i = 0; i < t.Length; i += 3) { t[i] = i; t[i + 1] = up > 0f ? i + 1 : i + 2; t[i + 2] = up > 0f ? i + 2 : i + 1; }
                mesh = new Mesh { name = up > 0f ? "Sea Below" : "Sea Above" };
                mesh.MarkDynamic();
                mesh.vertices = v; mesh.triangles = t;
                mesh.bounds = new Bounds(new Vector3(0f, 0f, 80f), new Vector3(400f, 200f, 400f));
                GameObject made = MeshKit.Child(on, mesh.name, mesh, m, Vector3.zero, Vector3.zero);
                wet = Water.Cover(gorge, mesh.name, made, new[] { new Vector3(-Wide * 0.5f, y, 0f), new Vector3(Wide * 0.5f, y, 0f) }, null);
            }
            public void Run(float flown, float time)
            {
                if (wet != null) wet.Ran = flown;
                float slip = Mathf.Repeat(flown, Step);
                int row = Mathf.FloorToInt(flown / Step);
                for (int k = 0; k < Nz; k++)
                {
                    float z = Back + k * Step - slip;
                    Vector3 lane = Tide.Lane(z);
                    for (int i = 0; i < Nx; i++)
                    {
                        float x = (i / (Nx - 1f) - 0.5f) * Wide, n = Forms.Hash(i, (row + k) % 97) - 0.5f;
                        float h = 0.85f * Mathf.Sin(x * 0.31f + (row + k) * 0.8f + time * 1.7f) + 0.6f * Mathf.Sin(x * 0.17f - (row + k) * 1.3f - time * 1.1f) + 1.1f * n;
                        grid[k * Nx + i] = new Vector3(x + 1.6f * n, y + up * h, z) + lane;
                    }
                }
                int o = 0;
                for (int k = 0; k + 1 < Nz; k++)
                    for (int i = 0; i + 1 < Nx; i++)
                    {
                        Vector3 a = grid[k * Nx + i], b = grid[k * Nx + i + 1], c = grid[(k + 1) * Nx + i], d = grid[(k + 1) * Nx + i + 1];
                        if ((i + k + row) % 2 == 0) { v[o++] = a; v[o++] = c; v[o++] = b; v[o++] = b; v[o++] = c; v[o++] = d; }
                        else { v[o++] = a; v[o++] = c; v[o++] = d; v[o++] = a; v[o++] = d; v[o++] = b; }
                    }
                mesh.vertices = v;
                mesh.RecalculateNormals();
            }
        }

        sealed class Crag { public Transform T; public float Z, Side, Off; }
        public const float Level = 15.5f;
        const float Pitch = 11f;
        const int PerSide = 17;
        static SeaGorge live;
        readonly List<Crag> crags = new List<Crag>();
        Sea below, above;
        float flown, close, wantClose, until;

        public static void Create(Game g)
        {
            var s = live = Begin<SeaGorge>(g, "Sea Gorge");
            s.below = new Sea(s, s.transform, -Level, 1f, Look.Lit(new Color(0.07f, 0.25f, 0.29f), 0.28f));
            s.above = new Sea(s, s.transform, Level, -1f, Look.Lit(new Color(0.09f, 0.3f, 0.34f), 0.34f));
            for (int i = 0; i < PerSide * 2; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Transform t = Smith.Node(s.transform, "Crag");
                int kind = i % 5;
                float way = side;
                Act01A.Weld(t, $"gorge-crag-{kind}-{side}", Skins.Grown(Surface.Rock, new Color(0.235f, 0.315f, 0.325f) * (1f - 0.09f * kind), 8f, 0.06f), m =>
                {
                    // Upright slabs, leaning and split, standing in both seas. The near face is at x 0; it goes away from the lane.
                    for (int k = 0; k < 3; k++)
                    {
                        float z = (k - 1) * Pitch / 3f, near = 3f * Forms.Hash(k, kind), lean = 2.4f * (Forms.Hash(kind, k + 4) - 0.5f), deep = Pitch * 0.42f;
                        Vector3[] Ring(float y, float inset, float grow) => new[] { new Vector3(way * (near + inset + 0.9f), y, z - deep * 0.6f * grow), new Vector3(way * (near + inset), y + lean * 0.3f, z), new Vector3(way * (near + inset + 0.7f), y, z + deep * 0.62f * grow), new Vector3(way * 15f, y, z + deep * 0.7f), new Vector3(way * 15f, y, z - deep * 0.7f) };
                        Forms.Loft(m, new[] { Ring(-Level - 5f, -0.6f, 1.35f), Ring(-8f, 0.9f + lean, 1.05f), Ring(1f, 2.1f, 0.95f), Ring(8.5f, 0.8f - lean, 1.05f), Ring(Level + 5f, -0.8f, 1.35f) });
                    }
                    if (kind == 2 || kind == 4) m.Lump(new Vector3(way * 2f, (kind - 3f) * 9.5f, 0f), new Vector3(3.6f, 2.4f, 4.4f), Quaternion.Euler(0f, 0f, way * 20f), 0.19f, 8, 5);
                });
                // Foam where the rock stands in the water, below and above.
                Act01A.Weld(t, $"gorge-foam-{kind}-{side}", Look.Lit(new Color(0.32f, 0.47f, 0.48f), 0.28f), m =>
                {
                    for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) m.Lump(new Vector3(way * (0.4f + 1.6f * Forms.Hash(k, kind + e)), e * (Level - 0.5f), (k - 1.5f) * 2.7f), new Vector3(2.2f, 0.38f, 2.1f), Quaternion.Euler(0f, 40f * k, 0f), 0.19f, 9, 4);
                });
                s.crags.Add(new Crag { T = t, Side = side, Z = -16f + (i / 2 + (side > 0f ? 0f : 0.5f)) * Pitch, Off = 2.6f * Forms.Hash(i, 5) });
            }
            s.Step(0f);
        }

        /// <summary>For a while the walls stand almost against the ring.</summary>
        public static void Tighten(float seconds) { if (live != null) live.until = live.Age + seconds; }

        protected override void Step(float dt)
        {
            if (G.InBonus) { Destroy(gameObject); return; }     // the bonus run has a place of its own
            float run = Rail * dt;
            flown += run;
            wantClose = Age < until ? 1f : 0f;
            close = Mathf.MoveTowards(close, wantClose, dt * 0.5f);
            foreach (Crag c in crags)
            {
                c.Z -= run;
                if (c.Z < -20f) c.Z += PerSide * Pitch;
                // The closing runs down the gorge from its far end; none of it slides beside you.
                float near = 14.2f + c.Off - 1.6f * close * Mathf.Clamp01(c.Z / 60f + close - 0.5f);
                c.T.localPosition = new Vector3(c.Side * near, 0f, c.Z) + Tide.Lane(c.Z);
            }
            below.Run(flown, Age);
            above.Run(flown, Age);
        }

        protected override void OnDestroy() { if (live == this) live = null; Wrecks.Release(gameObject); }
    }

    /// <summary>
    /// Waterspouts standing between the two seas, whole columns of water that lean and wander across the lane as they come, and the
    /// gorge's own rock where it closes: two spurs with a way between, and loose stone jammed in the other gap that shots bring down.
    /// </summary>
    public sealed class Spouts : Reach
    {
        public const int One = 0, Two = 1, Fangs = 2;
        const float Thick = 1.55f, Gap = 0.66f, Inner = 4.9f;
        static readonly Color Water = new Color(0.16f, 0.42f, 0.47f);
        float spray;

        public static Spouts Create(Game g, (float after, int kind, float at, float swing, float phase)[] list)
        {
            var c = Begin<Spouts>(g, "Waterspouts");
            float you = g.Player.Angle;
            foreach ((float after, int kind, float at, float swing, float phase) in list)
            {
                Row r = c.Add(after, kind, kind == Fangs ? you + at : 0f);
                r.Swing = swing; r.Phase = phase;
                if (kind != Fangs) r.At = at;       // across the lane, in world units
            }
            return c;
        }

        protected override float Deep => 1.6f;

        /// <summary>Where the i-th column of a row stands across the lane, t seconds before it is level.</summary>
        static float Across(Row r, int i, float t) => (i == 0 ? 1f : -1f) * r.At + r.Swing * Mathf.Sin(r.Phase + 1.5f * t + i * 2.1f);
        static float Lean(Row r, int i, float t) => 1.5f * r.Swing * Mathf.Cos(r.Phase + 1.5f * t + i * 2.1f) * -0.035f;

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            if (r.Kind == Fangs)
            {
                float way = Mathf.Abs(Tunnel.Delta(r.At, Mathf.Atan2(p.y, p.x))), edge = hull / Mathf.Max(1f, p.magnitude);
                return p.magnitude > Inner - hull && way > Gap - edge && way < Mathf.PI - Gap + edge;
            }
            for (int i = 0; i < (r.Kind == Two ? 2 : 1); i++) if (Mathf.Abs(p.x - Across(r, i, t) - p.y * Lean(r, i, t)) < Thick * 0.82f + hull) return true;
            return false;
        }

        protected override void Build(Row r)
        {
            if (r.Kind == Fangs) { Rocks(r); return; }
            for (int i = 0; i < (r.Kind == Two ? 2 : 1); i++)
            {
                Transform t = Smith.Node(r.T, "Spout"), spin = Smith.Node(t, "Column");
                r.Moving.Add(t);
                float Wide(float u) => Thick * (0.85f + 4.2f * Mathf.Pow(Mathf.Abs(u), 3.2f));
                Act01A.Weld(spin, "spout-column", Look.Lit(Water, 0.34f), s =>
                {
                    // Eight sides twisted round each other, hollowed between, so that it can be seen to turn.
                    var rings = new List<Vector3[]>();
                    for (int k = 0; k <= 34; k++)
                    {
                        float u = k / 17f - 1f, w = Wide(u);
                        var ring = new Vector3[20];
                        for (int e = 0; e < 20; e++) { float a = e * Tunnel.TwoPi / 20f + u * 5f, q = w * (0.97f + 0.1f * Mathf.Cos(5f * e * Tunnel.TwoPi / 20f)); ring[e] = new Vector3(Mathf.Cos(a) * q, u * (SeaGorge.Level + 0.8f), Mathf.Sin(a) * q); }
                        rings.Add(ring);
                    }
                    Forms.Loft(s, rings);
                });
                Act01A.Weld(spin, "spout-foam", Look.Lit(new Color(0.5f, 0.7f, 0.72f), 0.36f), s =>
                {
                    // Torn streaks of foam wound up it, none of them the whole way.
                    for (int e = 0; e < 26; e++)
                    {
                        var p = new Vector3[8]; var q = new float[8];
                        float from = -0.95f + 1.9f * Forms.Hash(e, 3) * 0.8f, reach = 0.18f + 0.3f * Forms.Hash(e, 5), start = e * 2.4f;
                        for (int k = 0; k < 8; k++) { float u = Mathf.Min(0.96f, from + reach * k / 7f), a = start + u * 6.2f; p[k] = new Vector3(Mathf.Cos(a) * Wide(u) * 1.05f, u * (SeaGorge.Level + 0.6f), Mathf.Sin(a) * Wide(u) * 1.05f); q[k] = (0.045f + 0.07f * Mathf.Abs(u)) * Mathf.Sin(k / 7f * Mathf.PI); }
                        s.Tube(p, q, 5);
                    }
                    for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 9; k++) { float a = k * Tunnel.TwoPi / 9f; s.Lump(new Vector3(Mathf.Cos(a) * 6.4f, e * (SeaGorge.Level - 0.4f), Mathf.Sin(a) * 6.4f), new Vector3(2.3f, 0.42f, 1.7f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), 0.19f, 9, 4); }
                });
                // Spray hanging round its two feet.
                Material mist = Look.Cloud(new Color(0.2f, 0.34f, 0.36f, 0.5f), true);
                for (int e = -1; e <= 1; e += 2) MeshKit.Child(t, "Spray", Look.CloudCard(e + 1 + i), mist, new Vector3(0f, e * (SeaGorge.Level - 2.5f), -2f), Vector3.zero, 6.5f);
            }
        }

        void Rocks(Row r)
        {
            int seed = r.N % 3;
            r.T.localRotation = Forge.Turn(r.At * Mathf.Rad2Deg);
            Act01A.Weld(r.T, "narrows-rock-" + seed, Skins.Grown(Surface.Rock, new Color(0.17f, 0.225f, 0.235f), 9f, 0.05f), s =>
            {
                for (int h = 0; h < 2; h++)
                {
                    float from = h * Mathf.PI + Gap, to = (h + 1) * Mathf.PI - Gap;
                    const int n = 5;
                    float Cut(int i) => Mathf.Lerp(from, to, (i + (i == 0 || i == n ? 0f : 0.5f * (Forms.Hash(seed + h, i) - 0.5f))) / n);
                    for (int i = 0; i < n; i++) Yard.Tooth(s, Cut(i), Cut(i + 1), Inner + 0.8f * Forms.Hash(seed, i + h * 7), 7f, 34f + 5f * Forms.Hash(i, seed), 4.6f + 1.6f * Forms.Hash(i, seed + 3), seed * 13 + i + h * 5);
                }
            });
            Act01A.Weld(r.T, "narrows-foam-" + seed, Look.Lit(new Color(0.55f, 0.75f, 0.76f), 0.36f), s =>
            {
                // Water running off its edges, brightest at the way through.
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 5; k++) { float q = 5.8f + 1.6f * k; s.Beam(Yard.At(e * (Gap + 0.02f), q, -2.1f), Yard.At(e * (Gap + 0.05f), q + 1.1f, -2.4f), 0.14f); }
            });
            Transform jam = Smith.Node(r.T, "Jammed Stone");
            r.Plugs.Add(new Plug { At = Tunnel.Wrap(r.At + Mathf.PI), Half = Gap, Hp = 9, T = jam, Dust = new Color(0.5f, 0.6f, 0.6f) });
            Act01A.Weld(jam, "narrows-jam-" + seed, Skins.Grown(Surface.Rock, new Color(0.255f, 0.225f, 0.18f), 3.4f, 0.06f), s =>
            {
                for (int i = 0; i < 24; i++)
                {
                    float a = Mathf.PI + Gap * 0.84f * (2f * ((i * 0.618f) % 1f) - 1f), q = 6f + 15f * i / 23f;
                    s.Lump(Yard.At(a, q, -0.3f * Forms.Hash(i, seed)), new Vector3(1.7f, 1.45f, 1.6f) * (0.8f + 0.4f * Forms.Hash(i, seed + 2) + 0.03f * i), Quaternion.Euler(30f * i, 0f, 57f * i), 0.19f, 7, 4);
                }
            });
        }

        protected override void Pose(Row r, float t, float dt)
        {
            for (int i = 0; i < r.Moving.Count; i++)
            {
                r.Moving[i].localPosition = new Vector3(Across(r, i, t), 0f, 0f);
                r.Moving[i].localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan(Lean(r, i, t)) * Mathf.Rad2Deg);
                r.Moving[i].GetChild(0).Rotate(0f, 260f * dt, 0f, Space.Self);
            }
            if (r.Moving.Count == 0) return;
            if (!r.Told && t < 0.35f) { r.Told = true; AudioHub.I.Play(Sfx.WallPass, 0.55f, 0.5f); }
            spray -= dt;
            if (spray > 0f || t < -0.1f || t > 2f) return;
            spray = 0.09f;
            Transform c = r.Moving[Random.Range(0, r.Moving.Count)];
            Effects.I.Sparks(c.TransformPoint(Random.insideUnitCircle * new Vector2(1.6f, 11f)), new Color(0.7f, 0.95f, 1f), 1);
        }
    }

    /// <summary>
    /// The stage's set piece: a boarding clamp off Dray's ship comes in from astern, shuts on your hull, leans you round the ring and
    /// starts to cut. A barrel roll tears its grip; two throw it off. Left alone, it cuts through.
    /// </summary>
    public sealed class HullClamp : Hazard
    {
        const float Latch = 1.5f, Through = 13f;
        readonly Transform[] claws = new Transform[4];
        Transform body, torch;
        MeshRenderer flame;
        float age, loose = -1f, spark, tell, way = 1f;
        int rolls = -1, grip = 2;
        Vector3 fling;

        public static HullClamp Create(Game g)
        {
            var go = new GameObject("Hull Clamp");
            go.transform.SetParent(g.HazardRoot, false);
            var c = go.AddComponent<HullClamp>();
            Transform b = c.body = Smith.Node(go.transform, "Clamp");
            Material steel = Smith.Plate(new Color(0.24f, 0.25f, 0.28f), 0.9f), rust = Smith.Plate(Tide.Rust, 0.8f);
            // Its own frame: +y away from the ship, -z toward the camera.
            var hull = new Sculpt();
            hull.Lathe(new[] { new Vector2(0f, 0.55f), new Vector2(0.62f, 0.6f), new Vector2(0.78f, 0.95f), new Vector2(0.55f, 1.35f), new Vector2(0f, 1.5f) }, 9, Vector3.zero, Quaternion.identity);
            hull.Box(new Vector3(0f, 1.1f, 0.7f), new Vector3(0.7f, 0.5f, 0.9f)).Box(new Vector3(0f, 1.55f, 0.2f), new Vector3(0.24f, 0.3f, 0.9f));
            Forms.Put(b, "Body", hull, steel);
            var kit = new Sculpt();
            for (int e = -1; e <= 1; e += 2) kit.Rod(new Vector3(e * 0.55f, 1.15f, -0.2f), new Vector3(e * 0.6f, 1.2f, 1.2f), 0.17f, 7);
            for (int i = 0; i < 7; i++) kit.Beam(new Vector3(0f, 1.3f + 0.05f * i, 1.1f + 1.5f * i), new Vector3(0f, 1.35f + 0.05f * i, 2.5f + 1.5f * i), 0.09f + 0.05f * (i % 2));       // what is left of its tether, trailing ahead of it
            Forms.Put(b, "Tanks", kit, rust);
            for (int i = 0; i < 4; i++)
            {
                Transform j = c.claws[i] = Smith.Node(b, "Claw", new Vector3(i % 2 == 0 ? 0.5f : -0.5f, 0.75f, i < 2 ? -0.35f : 0.45f));
                float e = i % 2 == 0 ? 1f : -1f;
                Act01A.Weld(j, "clamp-claw-" + e, rust, s => s.Tube(new[] { Vector3.zero, new Vector3(e * 0.55f, -0.1f, 0f), new Vector3(e * 0.72f, -0.7f, 0f), new Vector3(e * 0.35f, -1.15f, 0f) }, new[] { 0.15f, 0.14f, 0.11f, 0f }, 6));
            }
            c.torch = Smith.Node(b, "Torch", new Vector3(0f, 0.75f, -0.75f));
            Forms.Put(c.torch, "Arm", new Sculpt().Beam(new Vector3(0f, 0.3f, 0.3f), new Vector3(0f, 0.2f, -0.35f), 0.13f).Rod(new Vector3(0f, 0.2f, -0.3f), new Vector3(0f, -0.25f, -0.35f), 0.08f, 6), steel);
            Forms.Put(b, "Eye", new Sculpt().Lump(new Vector3(0f, 1.2f, -0.66f), Vector3.one * 0.17f, Quaternion.identity, 0f, 7, 5), Look.Glow(Tide.Stop, 1.9f));
            Forms.Put(c.torch, "Tip", new Sculpt().Rod(new Vector3(0f, -0.25f, -0.35f), new Vector3(0f, -0.55f, -0.36f), 0.06f, 6, 0f), Look.Glow(new Color(0.55f, 0.8f, 1f), 2f));
            c.flame = MeshKit.Child(c.torch, "Glare", Look.HaloCard, Look.Halo(new Color(0.6f, 0.8f, 1f), 0.8f), new Vector3(0f, -0.45f, -0.5f), Vector3.zero, 1.7f).GetComponent<MeshRenderer>();
            c.way = Random.value < 0.5f ? -1f : 1f;
            c.Tick(0f, g);
            return c;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            PlayerShip ship = game.Player;
            float out01 = Mathf.Clamp01(age / Latch);
            Quaternion stand = Forge.Turn(ship.Angle * Mathf.Rad2Deg + 90f);       // its feet toward the hull, its back to the middle
            if (loose >= 0f)
            {
                loose += dt;
                body.position += fling * dt;
                body.Rotate(220f * dt, 90f * dt, 340f * dt);
                if (loose > 1.6f) Remove();
                return;
            }
            if (!ship.Alive) { Let(ship); return; }
            bool on = out01 >= 1f;
            if (on && rolls < 0) { rolls = ship.RollCount; AudioHub.I.Play(Sfx.Hit, 1f, 0.5f); AudioHub.I.Play(Sfx.Boom, 0.7f, 0.6f); Juice.I.Shake(0.5f); Effects.I.Sparks(ship.Position, Yard.Gold, 14); }
            Vector3 from = Yard.At(ship.Angle, 5f, -20f);
            body.position = Vector3.Lerp(from, ship.Position, Tunnel.EaseOut(out01));
            body.rotation = ship.Rolling ? ship.transform.rotation : stand;
            for (int i = 0; i < 4; i++) claws[i].localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * (Mathf.Lerp(62f, 0f, Mathf.InverseLerp(0.82f, 1f, out01)) + (grip < 2 && i > 1 ? 48f : 0f)));
            flame.enabled = on && Random.value < 0.85f;
            flame.transform.localScale = Vector3.one * Random.Range(1f, 1.9f);
            torch.localRotation = Quaternion.Euler(0f, 0f, on ? 24f * Mathf.Sin(age * 1.9f) : 0f);
            if (!on) return;
            if (ship.Controllable) ship.Drift(way * (grip == 2 ? 0.8f : 0.45f), dt);
            spark -= dt;
            if (spark <= 0f) { spark = 0.05f; Effects.I.Sparks(torch.TransformPoint(new Vector3(0f, -0.5f, -0.4f)), new Color(1f, 0.8f, 0.45f), 2); }
            tell -= dt;
            if (tell <= 0f) { tell = Mathf.Lerp(0.9f, 0.3f, age / Through); AudioHub.I.Play(Sfx.Flick, 0.5f, 1.5f); }
            if (ship.RollCount > rolls)
            {
                rolls = ship.RollCount;
                if (--grip <= 0) { game.AddScore(500, ship.Position); Let(ship); return; }
                way = -way;
                AudioHub.I.Play(Sfx.Hit, 0.9f, 0.7f);
                Effects.I.Sparks(ship.Position, Yard.Gold, 10);
            }
            if (age > Through) { game.PlayerCrash(); Let(ship); }
        }

        void Let(PlayerShip ship)
        {
            loose = 0f;
            flame.enabled = false;
            fling = -Yard.At(ship.Angle, 7f) + new Vector3(0f, 4f, 26f);
            Effects.I.Debris(body.position, new Color(0.5f, 0.3f, 0.2f), 8, 0.8f);
            AudioHub.I.Play(Sfx.Boom, 0.8f, 0.8f);
            Juice.I.Shake(0.4f);
        }

        /// <summary>Wherever you are, it is there too: only a roll answers it.</summary>
        public override bool Threatens(float angle, float within) => loose < 0f && age > Latch + 1.6f && Game.I.Player.RollReady01 >= 1f && Mathf.Abs(Tunnel.Delta(Game.I.Player.Angle, angle)) < 1.7f;
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        void OnDestroy() => Wrecks.Release(gameObject);
    }
}
