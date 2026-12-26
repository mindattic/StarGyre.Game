using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 80, The Cogworks (RSG-T282): a timekeeping engine the size of a moon, old iron where the Escapement is watchmaker's work. The
    /// Train is a mill on a giant's scale, wheels in mesh lying flat above and below you on shafts as thick as towers, with lit galleries for a
    /// crew that never came. The Strike is where it says the hour: bells in their frames down both sides, green with age, and the hammers
    /// that go along them. The Hours is the face it has cut every one into, terraces of tablets scored in twelves, under a cold light,
    /// and the Reckoner is what counts them.
    /// </summary>
    public sealed class CogworksDistricts : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<CogworksDistricts>(80);

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant
            {
                Name = "The Train", Rows = Train, Air = TrainAir, Moves = Turn, Closed = true,
                Look = t => { t.Rock = new Color(0.52f, 0.38f, 0.22f); t.Accent = new Color(1f, 0.7f, 0.3f); t.Fog = new Color(0.125f, 0.075f, 0.036f); t.Background = t.Fog * 0.92f; t.FogStart = 34f; t.FogEnd = 158f; }
            },
            new Variant
            {
                Name = "The Strike", Rows = Strike, Air = StrikeAir, Moves = Turn, Closed = true, Gate = RingGear,
                Look = t => { t.Rock = new Color(0.36f, 0.42f, 0.36f); t.Accent = new Color(1f, 0.82f, 0.5f); t.Fog = new Color(0.06f, 0.088f, 0.078f); t.Background = t.Fog * 0.92f; t.FogStart = 32f; t.FogEnd = 170f; }
            },
            new Variant
            {
                Name = "The Hours", Rows = Hours, Air = HoursAir, Moves = Turn, Closed = true, Gate = RingGear,
                Look = t => { t.Rock = new Color(0.4f, 0.46f, 0.56f); t.Accent = new Color(0.72f, 0.86f, 1f); t.Fog = new Color(0.07f, 0.092f, 0.132f); t.Background = t.Fog * 0.92f; t.FogStart = 36f; t.FogEnd = 178f; }
            }
        };

        Material iron, worn, black, bronze, stone, cut, lamp, pane;

        protected override void Mix()
        {
            iron = Solid(t => Color.Lerp(t.Rock, new Color(0.34f, 0.32f, 0.31f), 0.45f) * 0.5f, 0.07f, Surface.Plate, 17f);
            iron.SetFloat("_Relief", 0.5f);
            worn = Solid(t => Color.Lerp(t.Rock, new Color(0.7f, 0.55f, 0.35f), 0.45f) * 0.48f, 0.08f);
            worn.SetFloat("_Smoothness", 0.7f);
            black = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.7f) * 0.32f, 0.05f);
            bronze = Solid(t => Color.Lerp(new Color(0.3f, 0.4f, 0.31f), t.Rock, 0.35f) * 0.62f, 0.09f, Surface.Plate, 9f);
            bronze.SetFloat("_Gloss", 0.7f);
            bronze.SetFloat("_Relief", 0.4f);
            stone = Finish.On(Solid(t => Color.Lerp(t.Rock, Color.gray, 0.2f) * 0.46f, 0.08f, Surface.Sand, 28f), Finish.Kind.Concrete, 0.1f, 0.8f);
            stone.SetFloat("_Relief", 0.4f);
            cut = Solid(t => Color.Lerp(t.Fog * 0.3f, t.Rock, 0.12f) * 0.7f, 0.04f);
            lamp = Shine(t => t.Accent * 1.2f);
            pane = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.62f, 0.24f), 0.6f) * 0.8f);
        }

        // ---------------------------------------------------------------- what moves

        sealed class Rotor { public Transform T; public Vector3 About; public float Rate, Start; }
        sealed class Hammer { public Transform T; public float Late; }
        readonly List<Rotor> rotors = new List<Rotor>();
        readonly List<Hammer> hammers = new List<Hammer>();

        /// <summary>Down hard at the start of its time, back slowly.</summary>
        static float Blow(float u) => u < 0.06f ? u / 0.06f : u < 0.7f ? 1f - Mathf.SmoothStep(0f, 1f, (u - 0.1f) / 0.6f) : 0f;

        void Turn(float dt, float speed)
        {
            foreach (Rotor r in rotors) if (r.T.gameObject.activeInHierarchy) r.T.localRotation = Quaternion.AngleAxis(r.Start + r.Rate * Clock, r.About);
            foreach (Hammer h in hammers) if (h.T.gameObject.activeInHierarchy) h.T.localRotation = Quaternion.Euler(0f, 0f, -18f * (1f - Blow(Mathf.Repeat(Clock / 4.8f - h.Late, 1f))));
        }

        static Vector2 Way(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

        /// <summary>A wheel that turns on a piece, about its own z.</summary>
        Transform On(Transform on, Made m, Vector3 at, Quaternion lie, float rate, float start)
        {
            Transform set = Joint(on, at), t = Joint(set, Vector3.zero);
            set.localRotation = lie;
            Raised(m, t);
            rotors.Add(new Rotor { T = t, About = Vector3.forward, Rate = rate, Start = start });
            return t;
        }

        // ---------------------------------------------------------------- the train

        /// <summary>A mill wheel, r where its teeth meet another's: cast rim and arms, castings bolted up, and lamps.</summary>
        Made Millwheel(float r, int teeth, int arms, int kind)
        {
            var c = new Cast();
            float tooth = 2.2f * r / teeth;
            Wheelwork.Wheel(c[iron], c[worn], r + tooth * 0.95f, teeth, 3.6f, arms, tooth * 2f, 0f, 0.2f);
            r -= tooth;
            // Bolts where the rim's castings meet, a second ring half way out, and struts between the arms.
            for (int k = 0; k < arms; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, (k + 0.5f) * 360f / arms), n = Quaternion.Euler(0f, 0f, 360f * k / arms), m = Quaternion.Euler(0f, 0f, 360f * (k + 1) / arms);
                for (int s = -1; s <= 1; s += 2)
                {
                    c[worn].Box(q * new Vector3(r * 0.83f, 0f, 0f) + Vector3.forward * s * 1.9f, new Vector3(r * 0.13f, r * 0.12f, 0.6f), q);
                    for (int b = 0; b < 4; b++) c[black].Box(q * new Vector3(r * (0.8f + 0.06f * (b % 2)), r * (b / 2 - 0.5f) * 0.07f, 0f) + Vector3.forward * s * 2.3f, Vector3.one * 0.7f, q);
                }
                c[iron].Beam(n * new Vector3(r * 0.45f, 0f, 0f), m * new Vector3(r * 0.45f, 0f, 0f), 1.5f);
                if (k % 2 == kind % 2) c[lamp].Box(n * new Vector3(r * 0.6f, 0f, 0f) + Vector3.forward * 2.2f, new Vector3(1.2f, 0.5f, 0.4f), n).Box(n * new Vector3(r * 0.6f, 0f, 0f) + Vector3.back * 2.2f, new Vector3(1.2f, 0.5f, 0.4f), n);
            }
            return c.Done("mill wheel");
        }

        /// <summary>A shaft standing right up through the works: drum on drum, a lantern pinion, collars, and a gallery of lit rooms round it.</summary>
        Made Shaft(int kind)
        {
            var c = new Cast();
            c[iron].Lathe(new[] { new Vector2(3.2f, -44f), new Vector2(3.2f, -16f), new Vector2(4.6f, -15f), new Vector2(4.6f, -13f), new Vector2(3f, -12f), new Vector2(3f, 11f), new Vector2(4.4f, 12f), new Vector2(4.4f, 14f), new Vector2(3.2f, 15f), new Vector2(3.2f, 44f) }, 20, Vector3.zero, Quaternion.identity);
            float y = kind == 0 ? 2f : -3f;
            // The gallery: floor, windows, roof, and stays under it.
            c[worn].Lathe(new[] { new Vector2(3f, y - 2.6f), new Vector2(6.4f, y - 2.2f), new Vector2(6.4f, y - 1.8f), new Vector2(5.4f, y - 1.8f) }, 20, Vector3.zero, Quaternion.identity).Lathe(new[] { new Vector2(5.4f, y + 1.6f), new Vector2(6.8f, y + 1.7f), new Vector2(3f, y + 3.4f) }, 20, Vector3.zero, Quaternion.identity);
            for (int k = 0; k < 20; k++)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / 20f;
                Quaternion q = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                Vector3 o = q * Vector3.right;
                c[Hash(k, kind + 5) > 0.4f ? pane : cut].Box(o * 5.1f + Vector3.up * (y - 0.1f), new Vector3(0.3f, 2.5f, 1.1f), q);
                c[iron].Box(o * 5.3f + Vector3.up * (y - 0.1f) + q * Vector3.forward * 0.8f, new Vector3(0.6f, 3.4f, 0.4f), q);
                c[black].Beam(o * 6.3f + Vector3.up * (y - 1.8f), o * 6.3f + Vector3.up * (y - 0.8f), 0.14f);
                // The lantern pinion that drives it, above or below.
                if (k % 2 == 0) c[worn].Tube(new[] { o * 5.2f + Vector3.up * (y - 13f), o * 5.2f + Vector3.up * (y - 6f) }, new[] { 0.55f, 0.55f }, 7);
            }
            foreach (float at in new[] { y - 13.4f, y - 5.6f }) Collar(c[iron], at, 6.2f);
            return c.Done("great shaft");
        }

        static void Collar(Sculpt s, float y, float r) => s.Lathe(new[] { new Vector2(2.9f, y - 0.6f), new Vector2(r, y - 0.6f), new Vector2(r, y + 0.6f), new Vector2(2.9f, y + 0.6f) }, 20, Vector3.zero, Quaternion.identity);

        async void Train()
        {
            // Every wheel is in mesh with another (RSG-T344): the two great ones of a level meet under the lane or over it, 44 teeth on 36, and
            // each level hangs on the same two shafts, so that all of them keep the same time.
            const float X = 26f, M = 0.65f;
            const int n1 = 44, n2 = 36, bays = 3;
            Made big = Millwheel(n1 * M, n1, 8, 0), less = Millwheel(n2 * M, n2, 6, 1);
            Made[] shafts = { Shaft(0), Shaft(1) };
            Quaternion flat = Quaternion.Euler(90f, 0f, 0f);
            await Slices.Breath;
            for (int i = 0; i < bays; i++)
            {
                int s = i % 2 * 2 - 1;
                Item it = Stand(new Made { Name = "Mill" }, new Vector3(0f, 0f, (i + 0.5f) * Span / bays));
                foreach (float y in new[] { -21.5f, 22.5f, -34f })
                {
                    float way = s > 0 ? 180f : 0f, first = 11f * i + y;
                    On(it.T, big, new Vector3(s * X, y, 0f), flat, 3.4f, first);
                    On(it.T, less, new Vector3(-s * X, y, 0f), flat, -3.4f * n1 / n2, Wheelwork.Meshed(first, n1, n2, way));
                }
                for (int e = -1; e <= 1; e += 2) Raised(shafts[(i + (e > 0 ? 1 : 0)) % 2], Joint(it.T, new Vector3(e * X, 0f, 0f)));
                await Slices.Breath;
            }
            // On the walls between them, trains of three on a bed plate that carry the motion from floor to floor.
            Made one = Millwheel(20 * M, 20, 6, 3), two = Millwheel(14 * M, 14, 5, 2), three = Millwheel(10 * M, 10, 4, 3);
            var bed = new Cast();
            const float lower = -152f, upper = 28f;
            Vector2 low = Way(lower) * (34 * M), high = Way(upper) * (30 * M);
            foreach (Vector2 p in new[] { Vector2.zero, low, high })
            {
                bed[iron].Lathe(new[] { new Vector2(1.5f, -3f), new Vector2(1.5f, 7f), new Vector2(3f, 7.4f), new Vector2(3f, 10f) }, 16, new Vector3(p.x, p.y, 0f), Quaternion.Euler(90f, 0f, 0f));
                bed[worn].Box(new Vector3(p.x, p.y, 8.6f), new Vector3(8f, 8f, 1.4f));
            }
            bed[black].Beam(new Vector3(low.x, low.y, 9f), new Vector3(0f, 0f, 9f), 5f).Beam(new Vector3(high.x, high.y, 9f), new Vector3(0f, 0f, 9f), 5f);
            Made plate = bed.Done("wall bed");
            await Slices.Breath;
            for (int i = 0; i < bays * 2; i++)
            {
                int s = i % 2 * 2 - 1;
                Item it = Stand(new Made { Name = "Wall Train" }, new Vector3(0f, 0f, (i / 2 + 1f) * Span / bays));
                // Its own z runs into the wall.
                Transform wall = Joint(it.T, new Vector3(s * 47f, 1f, 0f));
                wall.localRotation = Quaternion.Euler(0f, 90f * s, 0f);
                Raised(plate, wall);
                On(wall, one, Vector3.zero, Quaternion.identity, 7f, 9f * i);
                float a = Wheelwork.Meshed(9f * i, 20, 14, lower), b = Wheelwork.Meshed(9f * i, 20, 10, upper);
                On(wall, two, low, Quaternion.identity, -7f * 20 / 14f, a);
                On(wall, three, high, Quaternion.identity, -14f, b);
            }
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                Loft("Mill Wall", Span / 10f, 4, r => { float d = r == 0 ? 2.4f : 0f; return new[] { new Vector2(s * (56f - d), -40f), new Vector2(s * (56f - d), -14f), new Vector2(s * (52f - d), -12f), new Vector2(s * (52f - d), -9f), new Vector2(s * (56f - d), -8f), new Vector2(s * (56f - d), 40f) }; }, new[] { iron, worn }, (r, e) => e == 2 ? 1 : 0, s);
            // Trusses between the shafts, high up, with chains let down from them.
            var over = new Cast();
            Lattice(over[black], over[black], new Vector3(-52f, 36f, 0f), new Vector3(52f, 36f, 0f), 4f, 4f, 4, 14, 0.6f);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) { Hang(over[worn], new Vector3(s * 14f, 34f, 0f), new Vector3(s * 40f, 34f, 0f), 13f, 0.5f, 10, 5); over[lamp].Box(new Vector3(s * 21f, 33f, 0f), new Vector3(6f, 0.3f, 0.6f)); }
            await Slices.Breath;
            Made truss = over.Done("mill truss");
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Stand(truss, new Vector3(0f, 0f, (i + 0.5f) * Span / 8f));
        }

        async void TrainAir()
        {
            for (int i = 0; i < 20; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 24f, i % 4 < 2 ? 1f : -4f, (i / 2 + (i % 2) * 0.5f) * Span / 10f), default, new Vector2(18f, 13f), 0.2f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, new Vector3(-30f + 60f * Hash(i, 6), -27f, i * Span / 12f), default, new Vector2(34f, 6f), 0.24f, t => Color.Lerp(t.Fog, t.Accent, 0.08f));
        }

        // ---------------------------------------------------------------- the strike

        static readonly Vector2[] Profile =
        {
            new Vector2(0f, 1.02f), new Vector2(0.3f, 1f), new Vector2(0.47f, 0.92f), new Vector2(0.53f, 0.78f), new Vector2(0.57f, 0.55f), new Vector2(0.64f, 0.33f), new Vector2(0.77f, 0.13f), new Vector2(0.96f, 0f),
            new Vector2(1f, -0.05f), new Vector2(0.95f, -0.07f), new Vector2(0.72f, 0.1f), new Vector2(0.55f, 0.36f), new Vector2(0.46f, 0.76f), new Vector2(0f, 0.86f)
        };

        /// <summary>A bell with its mouth on y 0, r across the half: raised courses round it, the crown it hangs by.</summary>
        static void Bell(Sculpt metal, Sculpt trim, Vector3 at, float r, float tall, int around)
        {
            var line = new Vector2[Profile.Length];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(Profile[i].x * r, Profile[i].y * tall);
            metal.Lathe(line, around, at, Quaternion.identity);
            foreach (float y in new[] { 0.17f, 0.24f, 0.7f, 0.76f })
            {
                float w = y < 0.4f ? 0.73f - 0.3f * (y - 0.17f) / 0.3f : 0.555f;
                trim.Lathe(new[] { new Vector2(w * r * 0.98f, (y - 0.015f) * tall), new Vector2(w * r + 0.02f * r, y * tall), new Vector2(w * r * 0.98f, (y + 0.015f) * tall) }, around, at, Quaternion.identity);
            }
            for (int k = 0; k < 4; k++) { Quaternion q = Quaternion.Euler(0f, 90f * k, 0f); trim.Tube(new[] { at + q * new Vector3(0.26f * r, tall, 0f), at + q * new Vector3(0.32f * r, tall * 1.1f, 0f), at + q * new Vector3(0.16f * r, tall * 1.18f, 0f), at + Vector3.up * tall * 1.18f }, new[] { 0.07f * r, 0.07f * r, 0.07f * r, 0.07f * r }, 6); }
        }

        async void Strike()
        {
            const int bays = 8;
            // Four sizes, the deepest first; each bay has one hung low and a lighter one over it.
            var low = new Made[4];
            var high = new Made[4];
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                Cast a = new Cast(), b = new Cast();
                Bell(a[bronze], a[worn], Vector3.zero, 7.6f - 0.7f * i, 12.4f - i, 30);
                Bell(b[bronze], b[worn], Vector3.zero, 4.6f - 0.4f * i, 7.4f - 0.6f * i, 24);
                low[i] = a.Done("bell", bronze);
                high[i] = b.Done("bell", bronze);
            }
            var frame = new Cast();
            // The bell frame, on the right: raking posts, a headstock to each bell, cross-braces, ladders and a walk.
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                float z = e * 10.6f;
                frame[iron].Beam(new Vector3(17.6f, -34f, z), new Vector3(21f, 28f, z), 1.7f).Beam(new Vector3(37f, -34f, z), new Vector3(32f, 28f, z), 1.7f).Beam(new Vector3(18f, -20f, z), new Vector3(36f, 4f, z), 0.8f).Beam(new Vector3(36f, -20f, z), new Vector3(19.4f, 4f, z), 0.8f).Beam(new Vector3(20f, 6f, z), new Vector3(33.6f, 26f, z), 0.7f).Beam(new Vector3(33.6f, 6f, z), new Vector3(20.6f, 26f, z), 0.7f);
                foreach (float y in new[] { 5f, 26f, -19.4f }) frame[iron].Beam(new Vector3(17.6f, y, z), new Vector3(37f, y, z), 1.5f);
            }
            await Slices.Breath;
            foreach (float y in new[] { 5f, 26f }) { frame[iron].Beam(new Vector3(27f, y, -10.6f), new Vector3(27f, y, 10.6f), 2.2f); frame[worn].Box(new Vector3(27f, y - 1.3f, 0f), new Vector3(3f, 1.2f, 4.4f)); }
            frame[black].Box(new Vector3(18.6f, -19f, 0f), new Vector3(3.4f, 0.3f, 25f));
            await Slices.Breath;
            for (int k = 0; k < 9; k++) frame[black].Beam(new Vector3(17f, -19f, -12f + 3f * k), new Vector3(17f, -16.6f, -12f + 3f * k), 0.18f);
            frame[black].Beam(new Vector3(17f, -16.6f, -12.4f), new Vector3(17f, -16.6f, 12.4f), 0.2f);
            await Slices.Breath;
            for (int k = 0; k < 14; k++) frame[black].Beam(new Vector3(34.4f, -18f + 1.7f * k, 10f), new Vector3(35.6f, -18f + 1.7f * k, 10f), 0.2f);
            frame[lamp].Box(new Vector3(18f, 3.6f, 10.6f), new Vector3(0.5f, 1.1f, 0.5f)).Box(new Vector3(18.6f, -18.6f, 0f), new Vector3(0.3f, 0.16f, 8f));
            await Slices.Breath;
            Made frames = frame.Done("bell frame");
            var arm = new Cast();
            // A hammer that comes down on the bell's lip from the lane's side of it.
            arm[iron].Beam(new Vector3(0f, 0f, 0f), new Vector3(1.2f, -9.4f, 0f), 0.7f).Box(new Vector3(-0.5f, 1.4f, 0f), new Vector3(1.6f, 3f, 1.4f));
            arm[worn].Box(new Vector3(1.4f, -9.8f, 0f), new Vector3(3f, 2f, 2f));
            await Slices.Breath;
            Made hammer = arm.Done("hammer");
            await Slices.Breath;
            for (int i = 0; i < bays; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = (i + (s > 0 ? 0.5f : 0f)) * Span / bays;
                    Item it = Stand(frames, new Vector3(0f, 0f, z), s > 0 ? 0f : 180f);
                    int k = (i + (s > 0 ? 0 : 2)) % 4;
                    Raised(low[k], Joint(it.T, new Vector3(27f, 3.4f - (12.4f - k) * 1.18f, 0f)));
                    Raised(high[k], Joint(it.T, new Vector3(27f, 24.4f - (7.4f - 0.6f * k) * 1.18f, 0f)));
                    Transform h = Joint(it.T, new Vector3(18.4f + 0.7f * k, 2f, 3f));
                    Raised(hammer, h);
                    hammers.Add(new Hammer { T = h, Late = (i * 2 + (s > 0 ? 1 : 0)) / 16f });
                }
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                Loft("Tower Wall", Span / 8f, 6, r => { float d = r == 0 ? 3f : 0f; return new[] { new Vector2(s * (44f - d), -42f), new Vector2(s * (44f - d), 20f), new Vector2(s * (36f - d), 36f), new Vector2(0f, 44f - d) }; }, new[] { stone, iron }, (r, e) => r == 0 ? 1 : 0, s);
            // Ropes and the weights on them, hung where nothing passes.
            var rope = new Cast();
            await Slices.Breath;
            for (int k = 0; k < 3; k++) { float x = -4f + 4f * k; rope[black].Beam(new Vector3(x, 42f, 0f), new Vector3(x, 24f + 3f * k, 0f), 0.22f); Wheelwork.Drum(rope[worn], new[] { new Vector2(0f, 0.1f), new Vector2(1.1f, 0f), new Vector2(1.1f, -0.1f), new Vector2(0f, -0.2f) }, 8, new Vector3(x, 24f + 3f * k, 0f)); rope[iron].Lathe(new[] { new Vector2(0.3f, 1f), new Vector2(1.4f, 0.4f), new Vector2(1.4f, -3.4f), new Vector2(0f, -4f) }, 12, new Vector3(x, 23f + 3f * k, 0f), Quaternion.identity); }
            await Slices.Breath;
            Made weights = rope.Done("weights");
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Stand(weights, new Vector3(0f, 0f, (i + 0.4f) * Span / 6f));
        }

        async void StrikeAir()
        {
            for (int i = 0; i < 16; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 18f, 3.6f, (i / 2 + (i % 2) * 0.5f) * Span / 8f - 10f), default, new Vector2(15f, 15f), 0.26f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 10; i++)
                // Day, from louvres a long way up.
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 12f, 22f, (i + 0.5f) * Span / 10f), new Vector3(0f, 0f, i % 2 == 0 ? -28f : 28f), new Vector2(6f, 46f), 0.14f, t => Color.Lerp(t.Rock, new Color(0.8f, 0.95f, 0.9f), 0.5f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, new Vector3(-22f + 44f * Hash(i, 8), -29f, i * Span / 12f), default, new Vector2(36f, 9f), 0.34f, t => t.Fog * 1.3f);
        }

        // ---------------------------------------------------------------- the hours

        /// <summary>
        /// A tablet of the record, its face to the lane along -x: a slab in a frame, scored in rows of twelve, eleven strokes and one long,
        /// with the count of the day over them. The last few cut still hold some light.
        /// </summary>
        Made Tablet(int seed, float wide, float tall)
        {
            var c = new Cast();
            c[stone].Box(new Vector3(1.4f, tall * 0.5f, 0f), new Vector3(2.8f, tall, wide));
            c[iron].Box(new Vector3(0.9f, 0.7f, 0f), new Vector3(3.4f, 1.4f, wide + 0.6f)).Box(new Vector3(1f, tall + 0.5f, 0f), new Vector3(3.6f, 1.2f, wide + 0.9f));
            int rows = Mathf.FloorToInt((tall - 6f) / 2.6f);
            float step = (wide - 2.6f) / 12f;
            for (int j = 0; j < rows; j++)
            {
                float y = 3f + j * 2.6f;
                for (int k = 0; k < 12; k++)
                {
                    // A few rows were never finished: whoever's hour it was.
                    if (Hash(j, seed + 20) < 0.14f && k > 3 + (int)(8f * Hash(j, seed + 21))) break;
                    bool struck = k == 11, live = Hash(j * 12 + k, seed + 22) > 0.965f || (j == rows - 1 && seed % 3 == 0 && k < 5);
                    c[live ? pane : cut].Box(new Vector3(-0.02f, y + (struck ? 0.1f : 0f), -wide * 0.5f + 1.3f + (k + 0.5f) * step), new Vector3(0.12f, struck ? 2.1f : 1.5f, struck ? step * 0.42f : step * 0.26f));
                }
            }
            for (int k = 0; k < 5; k++) if (Hash(k, seed + 23) > 0.3f) c[cut].Box(new Vector3(-0.02f, tall - 1.8f, -wide * 0.22f + k * wide * 0.11f), new Vector3(0.12f, 0.9f, wide * 0.06f));
            return c.Done("tablet");
        }

        async void Hours()
        {
            Made[] kinds = { Tablet(0, 15f, 24f), Tablet(1, 15f, 27f), Tablet(2, 15f, 21f), Tablet(3, 15f, 25f), Tablet(4, 15f, 23f) };
            // Three terraces of them on either hand, each set back and higher than the last, all leaning away a little.
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int row = 0; row < 3; row++)
                {
                    const int n = 12;
                    for (int i = 0; i < n; i++)
                    {
                        Item it = Stand(new Made { Name = "Tablet" }, new Vector3(0f, 0f, (i + 0.5f * (row % 2)) * Span / n), s > 0 ? 0f : 180f);
                        Transform t = Joint(it.T, new Vector3(20f + 13f * row, -19f + 13f * row + 0.4f * Hash(i, row + 24), 0f));
                        t.localRotation = Quaternion.Euler(0f, 0f, -7f - 2f * row);
                        Raised(kinds[(i * 2 + row * 3 + (s > 0 ? 1 : 0)) % 5], t);
                    }
                }
            // The floor: dished iron with the minute track down it, a lamp to every fifth.
            await Slices.Breath;
            Loft("Terraces", Span / 24f, 3, r =>
            {
                float d = r == 0 ? 0.35f : 0f;
                return new[] { new Vector2(-62f, 10f), new Vector2(-46f, 6f), new Vector2(-45.6f, -6.4f), new Vector2(-33f, -7f), new Vector2(-32.6f, -19f), new Vector2(-19f, -20f), new Vector2(-9f, -21f - d), new Vector2(-8.6f, -21.8f - d), new Vector2(8.6f, -21.8f - d), new Vector2(9f, -21f - d), new Vector2(19f, -20f), new Vector2(32.6f, -19f), new Vector2(33f, -7f), new Vector2(45.6f, -6.4f), new Vector2(46f, 6f), new Vector2(62f, 10f) };
            }, new[] { iron, worn, stone }, (r, e) => e == 7 ? 0 : e == 6 || e == 8 ? 1 : 2, 1f);
            const float period = Span / 12f;
            Transform track = Node("Minutes", Vector3.zero);
            var c = new Cast();
            await Slices.Breath;
            for (int k = 0; k < 5; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    c[k == 0 ? worn : black].Box(new Vector3(s * 5.4f, -21.6f, (k + 0.5f) * period / 5f), new Vector3(k == 0 ? 5f : 3f, 0.4f, k == 0 ? 1f : 0.5f));
                    if (k == 0) c[lamp].Box(new Vector3(s * 9.8f, -20.8f, period * 0.1f), new Vector3(0.4f, 0.3f, 1f));
                }
            await Slices.Breath;
            Raised(c.Done("minutes"), track);
            await Slices.Breath;
            Strew(track, period);
            await Slices.Breath;
            Loft("Vault", Span / 6f, 6, r => { float d = r == 0 ? 3f : 0f; var p = new Vector2[17]; for (int i = 0; i < 17; i++) { float a = Mathf.PI * i / 16f; p[i] = new Vector2(Mathf.Cos(a) * (66f - d), 8f + Mathf.Sin(a) * (44f - d)); } return p; }, new[] { stone, iron }, (r, e) => r == 0 || r == 5 ? 1 : 0, 1f);
        }

        async void HoursAir()
        {
            for (int i = 0; i < 14; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 14f, 20f, (i + 0.5f) * Span / 14f), new Vector3(0f, 0f, i % 2 == 0 ? -36f : 36f), new Vector2(8f, 50f), 0.13f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 14; i++)
                Wisp(false, i, new Vector3(-24f + 48f * Hash(i, 26), -17f, i * Span / 14f), default, new Vector2(30f, 5f), 0.2f, t => t.Fog * 1.4f);
        }

        // ---------------------------------------------------------------- the way between

        /// <summary>Through the middle of a ring gear, set in an iron bulkhead with the two pinions that turn it.</summary>
        async void RingGear()
        {
            Transform g = Node("Ring Gear", Vector3.zero);
            var mats = new[] { iron, black, worn };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 17.4f, a => 95f, -4f, 4f, 60, 0f, mats.Length, (a, r, face) => face == 0 ? 2 : r < 21f ? 2 : 0);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Bulkhead", made[i], mats[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            // The ring is toothed on its outside, and a pinion on either hand drives it.
            const int n1 = 46, n2 = 14;
            for (int s = -1; s <= 1; s += 2)
            {
                var face = new Sculpt();
                Wheelwork.Wheel(face, face, 24.05f, n1, 2.2f, 0, 2.1f, 0f, 0.18f, true);
                Mesh rim = face.Done("ring gear");
                Transform t = Joint(g, new Vector3(0f, 0f, s * 7.6f));
                MeshKit.Child(t, "Ring", rim, worn, Vector3.zero, Vector3.zero);
                rotors.Add(new Rotor { T = t, About = Vector3.forward, Rate = 5f, Start = 0f });
                await Slices.Breath;
                for (int e = -1; e <= 1; e += 2)
                {
                    float way = e > 0 ? 25f : 155f;
                    Vector2 at = Way(way) * 30f;
                    var pin = new Sculpt();
                    Wheelwork.Wheel(pin, pin, 8.05f, n2, 2.6f, 5, 2.1f, 0f, 0.2f);
                    Transform p = Joint(g, new Vector3(at.x, at.y, s * 7.6f));
                    MeshKit.Child(p, "Pinion", pin.Done("pinion"), iron, Vector3.zero, Vector3.zero);
                    rotors.Add(new Rotor { T = p, About = Vector3.forward, Rate = -5f * n1 / n2, Start = Wheelwork.Meshed(0f, n1, n2, way) });
                }
                await Slices.Breath;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                Quaternion q = Quaternion.Euler(s * 90f, 0f, 0f);
                c[iron].Lathe(new[] { new Vector2(18f, 0f), new Vector2(18f, 2.4f), new Vector2(20.6f, 2.4f), new Vector2(21f, 0f) }, 48, new Vector3(0f, 0f, s * 4f), q);
                for (int e = -1; e <= 1; e += 2)
                {
                    Wheelwork.Turned(c[iron], 26, new Vector3(e * 27.19f, 12.68f, s * 5f), 4.4f, 1.2f, 0.2f);
                    Wheelwork.Turned(c[worn], 20, new Vector3(e * 27.19f, 12.68f, s * 7.6f), 1.2f, 2.2f, 0.3f);
                    c[iron].Box(new Vector3(e * 30f, -12f, s * 5f), new Vector3(3f, 44f, 2.4f)).Box(new Vector3(e * 40f, 0f, s * 5f), new Vector3(3f, 90f, 2.4f));
                    c[lamp].Box(new Vector3(e * 26f, -3f, s * 4.6f), new Vector3(0.6f, 4f, 0.5f));
                }
                for (int k = 0; k < 3; k++) c[iron].Box(new Vector3(0f, 27f + 6f * k, s * 5f), new Vector3(110f, 1f, 2f)).Box(new Vector3(0f, -27f - 6f * k, s * 5f), new Vector3(110f, 1f, 2f));
            }
            await Slices.Breath;
            Raised(c.Done("ring gear"), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
