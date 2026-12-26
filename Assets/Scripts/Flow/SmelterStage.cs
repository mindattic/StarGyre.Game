using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 67, THE SMELTER (RSG-T137): the Cordon's foundry, where captured ships go in whole. Forge presses slam across half the lane, left die and
    /// right die in turn, on one steady beat; white-hot billets cross between them; and the warship DAUNTLESS goes whole into the pour. THE CRUCIBLE runs it.
    /// </summary>
    public static class SmelterStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(67);
            // The line: seconds after the last; what comes down on you (L the left die, R the right, V both with a slot between them, H a hot billet in
            // its tongs across the middle); how far the whole press leans, in degrees.
            HazardStep Line(params (float after, char kind, float lean)[] list) => new HazardStep().Add(0.1f, g => ForgeLine.Create(g, list));

            l.Add(new WaveStep(new WaveSpec { Pattern = "MM2MM2MM2MM2", Streams = 2, SpinTurns = 1.3f, EnterTime = 2.8f, FormationSpin = 0.26f, DiveEvery = 2.1f, FireEvery = 2.5f, ShotSpeed = 16f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Forge presses ahead - left, right, left, right", 2.2f));
            l.Add(Line((0f, 'L', 0f), (2f, 'R', 0f), (2f, 'L', 0f), (2f, 'R', 0f), (2f, 'H', 90f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "2V2V2V2V2V2V", Also = "RepairTender Splitter", Streams = 3, SpinTurns = -1.4f, EnterTime = 2.6f, FormationSpin = 0.3f, DiveEvery = 1.9f, FireEvery = 2.3f, ShotSpeed = 16.5f, TimeLimit = 17f }));
            // The moment: a captured warship breaks loose, comes over you, and goes down whole in the river of metal ahead.
            l.Add(new SceneStep(Dauntless.Create, 11.5f));
            l.Add(new BannerStep("", "Billets on the line - go over or under them", 2f));
            l.Add(Line((0f, 'H', 0f), (2f, 'R', 20f), (2f, 'V', 0f), (2f, 'L', -20f), (2f, 'H', 60f)));
            l.Add(new BannerStep("", "It won't stand much longer - watch the posts", 1.6f));
            l.Add(new GiveWayStep("BRL", 2.5f));      // RSG-T301
            StageKit.Breather(l, "Cooling run - free points", 1.6f);
            l.Add(new BannerStep("", "Full shift - every press on the line", 1.9f));
            l.Add(Line((0.3f, 'L', 0f), (1.7f, 'R', 0f), (1.7f, 'V', 30f), (1.7f, 'H', -45f), (1.7f, 'L', 15f), (1.7f, 'R', -15f), (1.7f, 'V', 90f), (1.7f, 'H', 20f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "V6MV6MV6MV6MV6M", Also = "Charger Mortar", Streams = 4, SpinTurns = 1.6f, TwoRings = true, EnterTime = 2.6f, FormationSpin = 0.34f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 17f, TimeLimit = 20f }));
            StageKit.BossFight(l, 67, "The heavy arm fires - climb away from it");
            return l;
        }
    }

    /// <summary>
    /// The forging line across the lane. Each press stands open as you come, its dies drawn well back and its lamps lit on the side that is about to
    /// close, and slams just ahead of you. What it will shut is told from the first moment you can see it.
    /// </summary>
    public sealed class ForgeLine : Reach
    {
        const float Edge = 1.3f, Slot = 4.5f, Open = 9.6f, High = 10.2f, Billet = 1.25f, Long = 12.5f, Half = 1.7f;
        // Seconds before you are level with it: when the die starts to drop, and when it is home.
        const float Starts = 0.72f, Home = 0.4f;
        static readonly Color Iron = new Color(0.16f, 0.15f, 0.145f), Worn = new Color(0.4f, 0.36f, 0.32f), Hot = new Color(1f, 0.42f, 0.1f), White = new Color(1f, 0.82f, 0.46f), Amber = new Color(1f, 0.62f, 0.14f);

        sealed class Die { public Transform T; public float Side, Rest; }
        readonly Dictionary<Row, List<Die>> dies = new Dictionary<Row, List<Die>>();
        readonly HashSet<Row> struck = new HashSet<Row>();

        public static ForgeLine Create(Game g, (float after, char kind, float lean)[] list)
        {
            var c = Begin<ForgeLine>(g, "Forge Line");
            foreach ((float after, char kind, float lean) in list) c.Add(after, kind, lean * Mathf.Deg2Rad);
            return c;
        }

        protected override float Deep => Half;

        /// <summary>How far in the die is, 0 drawn back and 1 home, with so many seconds to go.</summary>
        static float In(float t) => t > Starts ? 0f : t > Home ? Mathf.Pow((Starts - t) / (Starts - Home), 3f) : t > -0.25f ? 1f : Mathf.Clamp01(1f + (t + 0.25f) * 1.4f);

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            // Asked where to fly, it allows for the whole wing.
            if (hull > 0.6f) hull += 0.6f;
            Vector2 q = Forge.Turn(-r.At * Mathf.Rad2Deg) * p;
            if (r.Kind == 'H') return Mathf.Abs(q.y) < Billet + hull && Mathf.Abs(q.x) < Long + hull;
            float x = r.Kind == 'L' ? -q.x : r.Kind == 'R' ? q.x : Mathf.Abs(q.x);
            return x > Mathf.Lerp(Open, r.Kind == 'V' ? Slot : Edge, In(t)) - hull && Mathf.Abs(q.y) < High + hull;
        }

        protected override void Build(Row r)
        {
            r.T.localRotation = Forge.Turn(r.At * Mathf.Rad2Deg);
            if (r.Kind == 'H') { BuildBillet(r.T); return; }
            Frame(r.T);
            var made = dies[r] = new List<Die>();
            for (int e = -1; e <= 1; e += 2)
            {
                bool works = r.Kind == 'V' || (r.Kind == 'R') == (e > 0);
                Transform side = Smith.Node(r.T, "Side");
                side.localScale = new Vector3(e, 1f, 1f);
                Lamps(side, works);
                if (works) made.Add(new Die { T = Block(side), Side = e, Rest = r.Kind == 'V' ? Slot : Edge });
            }
            Pose(r, 9f, 0f);
        }

        protected override void Pose(Row r, float t, float dt)
        {
            if (!dies.TryGetValue(r, out List<Die> made)) return;
            foreach (Die d in made) d.T.localPosition = new Vector3(Mathf.Lerp(Open, d.Rest, In(t)), 0f, 0f);
            if (t > Home || !struck.Add(r)) return;
            // Home: the hall jumps, and scale flies off the face of it.
            AudioHub.I.Play(Sfx.BigBoom, 0.55f, 1.15f);
            Juice.I.Shake(0.2f);
            foreach (Die d in made) for (int k = -1; k <= 1; k++) Effects.I.Sparks(r.T.TransformPoint(new Vector3(d.Side * d.Rest, k * 5f, -1f)), White, 4);
        }

        static Material Plate(Color c, float tile) => Skins.Of(Surface.Plate, c, tile, 0.07f);

        /// <summary>The press's own frame, clear of the lane all round: two columns, a crown and a bed, tied by rods.</summary>
        static void Frame(Transform t)
        {
            Act01A.Weld(t, "smelter press frame", Plate(Iron, 8f), s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    for (int k = 0; k < 6; k++) s.Box(new Vector3(e * 21f, (k - 2.5f) * 5f, 0f), new Vector3(3.4f, 4.8f, 4.4f - 0.3f * (k % 2)));
                    s.Box(new Vector3(0f, e * 14.6f, 0f), new Vector3(45f, 3.2f, 4.6f)).Box(new Vector3(0f, e * 12.8f, 0f), new Vector3(36f, 0.7f, 3.4f));
                    for (int k = 0; k < 4; k++) s.Box(new Vector3(e * (6f + 0.1f * k), 14.6f * (k < 2 ? 1f : -1f), k % 2 == 0 ? -2.5f : 2.5f), new Vector3(5f, 2f, 0.5f));
                }
            });
            Act01A.Weld(t, "smelter press rods", Plate(Worn, 5f), s =>
            {
                for (int e = -1; e <= 1; e += 2)
                    for (int k = -1; k <= 1; k += 2)
                    {
                        s.Rod(new Vector3(e * 18.4f, -13f, k * 1.7f), new Vector3(e * 18.4f, 13f, k * 1.7f), 0.36f, 10);
                        for (int n = -1; n <= 1; n += 2) s.Lathe(new[] { new Vector2(0f, -0.5f), new Vector2(0.8f, -0.5f), new Vector2(0.8f, 0.5f), new Vector2(0f, 0.5f) }, 6, new Vector3(e * 18.4f, n * 12.2f, k * 1.7f), Quaternion.identity);
                    }
            });
        }

        /// <summary>The lamps down one side of the frame: amber where a die is about to come from, and dark where none is.</summary>
        static void Lamps(Transform side, bool lit)
        {
            Act01A.Weld(side, "smelter press lamps", lit ? Look.Glow(Amber, 2f) : Look.Lit(new Color(0.12f, 0.1f, 0.08f), 0.05f), s => { for (int k = 0; k < 7; k++) s.Box(new Vector3(19.1f, (k - 3f) * 3.4f, -2.3f), new Vector3(0.5f, 1.5f, 0.2f)); });
        }

        /// <summary>A die, its face at x 0 and the rest of it outward: tool steel, a hot impression in the face, a striped edge, and the rams behind.</summary>
        static Transform Block(Transform side)
        {
            Transform t = Smith.Node(side, "Die");
            Act01A.Weld(t, "smelter die", Plate(Iron * 1.5f, 7f), s =>
            {
                // Made of courses, set back a little one from another, all behind the face line.
                for (int k = 0; k < 5; k++) s.Box(new Vector3(2.5f + 0.06f * (k % 2), (k - 2f) * 4f, 0f), new Vector3(4.8f, 3.9f, Half * 2f - 0.2f * (k % 2)));
                s.Box(new Vector3(6f, 0f, 0f), new Vector3(2.6f, 17f, 2.6f));
            });
            Act01A.Weld(t, "smelter die works", Plate(Worn, 5f), s =>
            {
                for (int k = -1; k <= 1; k++) s.Rod(new Vector3(7f, k * 5.4f, 0f), new Vector3(24f, k * 5.4f, 0f), 0.85f, 14).Rod(new Vector3(6.8f, k * 5.4f, 0f), new Vector3(8f, k * 5.4f, 0f), 1.25f, 14);
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(2.4f, e * (High - 0.12f), 0f), new Vector3(4.4f, 0.24f, 2.6f));
                for (int k = 0; k < 10; k++) s.Lathe(new[] { new Vector2(0f, 0.12f), new Vector2(0.2f, 0.1f), new Vector2(0.24f, 0f) }, 8, new Vector3(3.4f, (k - 4.5f) * 2f, -Half - 0.01f), Quaternion.Euler(-90f, 0f, 0f));
            });
            Act01A.Weld(t, "smelter die stripe", Skins.Of(Surface.Hazard, new Color(0.62f, 0.42f, 0.08f), 1.6f, 0.14f), s => { for (int k = 0; k < 5; k++) s.Box(new Vector3(1f, (k - 2f) * 4f, -Half - 0.03f), new Vector3(1.5f, 3.5f, 0.06f)); });
            Act01A.Weld(t, "smelter die heat", Look.Glow(Hot, 1.7f), s =>
            {
                for (int k = 0; k < 4; k++) s.Box(new Vector3(0.12f, (k - 1.5f) * 4f, 0f), new Vector3(0.1f, 0.16f, Half * 1.8f));
                s.Box(new Vector3(0.11f, 0f, -0.9f), new Vector3(0.1f, 17f, 0.14f)).Box(new Vector3(0.11f, 0f, 0.9f), new Vector3(0.1f, 17f, 0.14f));
            });
            return t;
        }

        /// <summary>A billet straight from the furnace, crossing the lane in the tongs of its carriers, end to end.</summary>
        static void BuildBillet(Transform t)
        {
            Act01A.Weld(t, "smelter billet", Skins.Of(Surface.Molten, new Color(0.7f, 0.3f, 0.12f), 4f, 0.75f, new Color(2.2f, 1.1f, 0.35f)), s =>
            {
                for (int k = 0; k < 5; k++) s.Box(new Vector3((k - 2f) * 4f, 0f, 0f), new Vector3(3.96f, Billet * 1.8f - 0.12f * (k % 2), 2.6f));
            });
            Act01A.Weld(t, "smelter billet seams", Look.Glow(White, 1.8f), s => { for (int k = 0; k < 4; k++) s.Box(new Vector3((k - 1.5f) * 4f, 0f, 0f), new Vector3(0.12f, Billet * 1.7f, 2.66f)); for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(0f, e * Billet * 0.88f, -1.28f), new Vector3(19.6f, 0.1f, 0.1f)); });
            Act01A.Weld(t, "smelter tongs", Plate(Worn * 0.8f, 5f), s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    for (int v = -1; v <= 1; v += 2) s.Beam(new Vector3(e * 9f, v * (Billet - 0.14f), 0f), new Vector3(e * 12f, v * (Billet - 0.14f), 0f), 0.28f).Beam(new Vector3(e * 12f, v * (Billet - 0.14f), 0f), new Vector3(e * 15f, 0f, 0f), 0.4f);
                    s.Box(new Vector3(e * 16.4f, 0f, 0f), new Vector3(3.4f, 2.4f, 2.8f)).Rod(new Vector3(e * 18f, 0f, 0f), new Vector3(e * 26f, 0f, 0f), 0.6f, 12);
                }
            });
        }
    }

    /// <summary>
    /// The stage's set piece (RSG-T337): the warship Dauntless makes a run for it. She comes over you from behind, burning, under the roof of the hall, and
    /// can't hold herself up: she comes down in the river of metal ahead of you, ploughs along it on her keel with a wave of it going up on either hand,
    /// loses way, and founders beneath you. What she throws up is light only, and you fly through it.
    /// </summary>
    public sealed class Dauntless : StageScene
    {
        const float River = -21f, Wide = 21f, Falls = 1.9f, Strikes = 3f, Slows = 5.6f, Lasts = 11f;
        const int Drops = 46;
        sealed class Drop { public Transform T; public Vector3 Go; public float At, Life; }
        readonly List<Drop> drops = new List<Drop>();
        Transform hull;
        MeshRenderer glare;
        float high, flareIn, z = -48f, pace = 52f;
        bool struck;

        public static void Create(Game g)
        {
            var p = Begin<Dauntless>(g, "Dauntless");
            p.Build();
            p.Step(0f);
        }

        void Build()
        {
            hull = Smith.Node(transform, "Hull");
            Transform ship = Fleet.Make(hull, "GalacticLeopard", 3, Livery.Grey, 40f, 1.6f);
            if (ship == null) ship = Yard.Warship(hull, 1, 2, 40f);
            Bounds size = Yard.Size(hull);
            float fit = Mathf.Min(1.75f, Wide * 0.5f / Mathf.Max(0.1f, size.extents.x));
            ship.localPosition -= size.center;
            hull.localScale = Vector3.one * fit;
            high = size.extents.y * fit;
            Vector3 e = size.extents;
            WreckFire.On(hull, new Vector3(-e.x * 0.35f, e.y * 0.6f, e.z * 0.1f), 22f);
            WreckFire.On(hull, new Vector3(e.x * 0.3f, e.y * 0.6f, e.z * 0.55f), 16f);
            WreckFire.On(hull, new Vector3(0f, e.y * 0.8f, -e.z * 0.4f), 26f);
            foreach (float x in new[] { -0.5f, 0.5f }) WreckFire.On(hull, new Vector3(e.x * x, 0f, -e.z * 0.96f), 18f);
            glare = Signals.Light(transform, "Glare", Look.HaloCard, Vector3.zero, 60f);
            for (int i = 0; i < Drops; i++) drops.Add(new Drop { T = Blaze.Shot(transform, "Spray", new Color(1f, 0.5f, 0.14f), 0.5f, 5f, 0.7f), Life = 0f });
        }

        protected override void Step(float dt)
        {
            // Over you and away ahead; held there while she ploughs; then the hall's own pace, as she stops in it.
            float want = Age < Strikes ? Mathf.Lerp(52f, 6f, Mathf.Clamp01((z - 20f) / 45f)) : Age < Slows ? -2f : -Fixture.WorldPace;
            pace = Mathf.MoveTowards(pace, want, dt * (Age < Slows ? 90f : 26f));
            z += pace * dt;
            float fall = Mathf.Clamp01((Age - Falls) / (Strikes - Falls)), after = Mathf.Max(0f, Age - Strikes), sink = Mathf.Max(0f, Age - Slows + 0.4f);
            float afloat = River + high * 0.45f;
            float y = Mathf.Lerp(Mathf.Max(20.5f, high + 13.5f), afloat, fall * fall) + 2.6f * Mathf.Abs(Mathf.Sin(after * 3.4f)) * Mathf.Exp(-after * 1.5f) - 1.5f * sink * sink;
            float nose = Mathf.Lerp(3f, 15f, fall) * Mathf.Exp(-after * 2.6f) - 5f * Mathf.Sin(after * 3.4f) * Mathf.Exp(-after * 1.5f) - Mathf.Min(16f, 4f * sink * sink);
            float list = 7f * Mathf.Sin(Age * 1.3f) * Mathf.Exp(-after * 0.7f) + 6f * Mathf.Min(1f, sink);
            Vector3 way = Bend(z + 8f) - Bend(z - 8f) + new Vector3(0f, 0f, 16f);
            hull.localPosition = Bend(z) + new Vector3(0f, y, z);
            hull.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(nose, 0f, list);
            bool ploughs = Age > Strikes && y > River - high && z > -30f;
            hull.gameObject.SetActive(y > River - high - 6f && z > -70f);

            Vector3 foot = Bend(z) + new Vector3(0f, River, z);
            float speed = Mathf.Clamp01((Fixture.WorldPace + pace) / Mathf.Max(1f, Fixture.WorldPace)), throws = ploughs ? Mathf.Max(0.35f, speed) : 0f;
            glare.transform.localPosition = foot + new Vector3(0f, 3f, -4f);
            glare.enabled = ploughs && z > 6f;
            Signals.Tint(glare, new Color(1f, 0.52f, 0.2f) * (0.9f * throws));
            // She burns from end to end, and once she is down blasts run along her where the metal meets her.
            flareIn -= dt;
            if (flareIn <= 0f && z > -8f && hull.gameObject.activeSelf)
            {
                flareIn = Age > Strikes ? 0.16f : 0.3f;
                float side = UnityEngine.Random.value < 0.5f ? -1f : 1f, along = UnityEngine.Random.Range(-28f, 28f);
                Vector3 at = ploughs ? foot + new Vector3(side * Wide * 0.45f, 0.8f, along) : hull.TransformPoint(new Vector3(side * 2f, 0f, along / hull.localScale.x));
                Vfx.I.Fireball(at, UnityEngine.Random.Range(1.4f, 2.6f) * (ploughs ? 1.7f : 1f), new Color(1f, 0.55f, 0.18f));
            }
            if (!struck && Age > Strikes)
            {
                struck = true;
                AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.5f);
                Juice.I.Shake(0.5f);
                Juice.I.Flash(new Color(1f, 0.7f, 0.35f), 0.16f);
            }
            bool pours = ploughs;
            for (int i = 0; i < drops.Count; i++)
            {
                Drop d = drops[i];
                d.At += dt;
                if (d.At >= d.Life)
                {
                    d.T.gameObject.SetActive(pours);
                    if (!pours) continue;
                    d.At = 0f;
                    d.Life = Mathf.Lerp(0.9f, 1.7f, Forms.Hash(i, 71));
                    float side = i % 2 == 0 ? 1f : -1f, along = Mathf.Lerp(28f, -24f, Mathf.Pow(Forms.Hash(i, (int)(Age * 10f)), 1.5f));
                    d.T.localPosition = foot + new Vector3(side * Wide * 0.42f, 0.4f, along);
                    // Out and up from her shoulders, a wave on either hand, and back toward you as she leaves it behind.
                    d.Go = new Vector3(side * (6f + 9f * Forms.Hash(i, 74)), (13f + 8f * Forms.Hash(i, 75)) * throws, -10f - 26f * speed * Forms.Hash(i, 76));
                }
                d.Go += Vector3.down * (13f * dt);
                d.T.localPosition += d.Go * dt;
                d.T.localScale = Vector3.one * (d.T.localPosition.y < River ? 0f : (0.6f + 0.9f * Forms.Hash(i, 77)) * Mathf.Sqrt(Mathf.Max(0f, 1f - d.At / d.Life)));
            }
            if (Age > Lasts) Destroy(gameObject);
        }
    }
}
