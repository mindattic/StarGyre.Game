using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 24, The Kelp Shaft (RSG-T269), straight up through green water. The Stand, giant kelp running the way you go, its canopy
    /// spread toward a light that something passes in front of (Act03A.Passing, which calls Dim); through the knotted holdfasts to the
    /// Chimney, a narrow shaft of cold limestone, ledge over ledge, weed hanging off every one; and out over its rim to the Barrens,
    /// where all the kelp has been eaten to the stump and urchins lie on bare boulders under a violet dusk. The Mantle hunts there.
    /// </summary>
    public sealed class KelpStretches : SeaPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<KelpStretches>(24);

        /// <summary>0 as it always is; 1 with something between you and the light.</summary>
        public static float Dim;
        float dim;

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Stand", Build = Wood, Mark = Canopy,
                Look = t => { t.Accent = new Color(0.78f, 1f, 0.5f); t.FogStart = 24f; t.FogEnd = 154f; },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.2f, Size = 26f, Tint = 0.2f }
            },
            new District
            {
                Name = "The Chimney", From = 0.46f, Gate = Holdfasts, Build = Chimney, Mark = Eye,
                Look = t => { t.Rock = new Color(0.42f, 0.44f, 0.42f); t.Accent = new Color(0.62f, 0.94f, 1f); t.Fog = new Color(0.042f, 0.105f, 0.13f); t.Background = new Color(0.012f, 0.036f, 0.05f); t.FogStart = 26f; t.FogEnd = 162f; },
                Air = new Surrounds.Place { Banks = 12, Thick = 0.16f, Size = 18f }
            },
            new District
            {
                Name = "The Barrens", From = 0.69f, Gate = Rim, Build = Barrens, Mark = LastStand,
                Look = t => { t.Rock = new Color(0.36f, 0.33f, 0.4f); t.Accent = new Color(0.56f, 0.6f, 1f); t.Fog = new Color(0.15f, 0.125f, 0.225f); t.Background = new Color(0.062f, 0.052f, 0.112f); t.FogStart = 34f; t.FogEnd = 182f; },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.34f, Size = 40f, Tint = 0.22f, Pale = 0.2f, From = 180f, To = 360f }
            }
        };

        protected override void Stir(float dt)
        {
            dim = Mathf.MoveTowards(dim, Dim, dt * 0.9f);
            if (dim <= 0f) return;
            float k = 1f - 0.62f * dim;
            RenderSettings.fogColor *= k;
            if (Juice.I != null) Juice.I.Cam.backgroundColor *= k;
        }

        static Vector3 About(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        // ---------------------------------------------------------------- the Stand

        const int Bays = 9;

        async void Wood()
        {
            Material stem = Weed(t => new Color(0.27f, 0.28f, 0.1f), 0.09f, 3f), leaf = Weed(t => new Color(0.17f, 0.35f, 0.13f), 0.14f, 2f), young = Weed(t => new Color(0.42f, 0.54f, 0.16f), 0.18f, 3f);
            Material[] weed = { stem, leaf, young }, rock = Run(4, 0.3f, 0.62f, Surface.Rock, 11f, t => t.Rock);
            const float Long = Span / Bays;
            var bay = new Mesh[3][];
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt();
                for (int i = 0; i < 15; i++)
                {
                    // Both ends of a stalk stand where its neighbours' do, so that the stalks go on from bay to bay; they swing between.
                    float at = (i + 0.5f * (Hash(i, 700) - 0.5f)) * Tunnel.TwoPi / 15f, r = 16.4f + (i % 3) * 4.2f + 1.6f * Hash(i, 701);
                    var p = new Vector3[8];
                    for (int j = 0; j < 8; j++) { float u = j / 7f, bow = Mathf.Sin(u * Mathf.PI); p[j] = About(at + 0.13f * bow * (Hash(i, k + 702) - 0.5f), r + 2f * bow * (Hash(i, k + 705) - 0.3f), Long * u); }
                    Kelp(a, b, c, i + 40 * k, p, 0.42f, i % 3 == 2 ? 11 : 17, 8.5f);
                }
                bay[k] = Cast("stand", false, a, b, c);
            }
            await Slices.Breath;
            for (int i = 0; i < Bays; i++) Set("Stand", bay[i * 2 % 3], weed, i * Long);

            // Trunks: old stalks grown together in cables as thick as a mast, each with its crown let out sideways.
            var trunk = new Mesh[3][];
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt();
                for (int q = 0; q < 5; q++)
                {
                    var p = new Vector3[9];
                    for (int j = 0; j < 9; j++) { float u = j / 8f, turn = q * Tunnel.TwoPi / 5f + u * 5f, spread = 1.1f + 4.5f * Mathf.Pow(Mathf.Abs(u * 2f - 1f), 4f); p[j] = new Vector3(22.5f + Mathf.Cos(turn) * spread, Mathf.Sin(turn) * spread, 46f * (u - 0.5f)); }
                    Kelp(a, b, c, q + 300 + 9 * k, p, 0.95f, 9, 10f, true);
                }
                trunk[k] = Cast("trunk", false, a, b, c);
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Set("Trunk", trunk[i % 3], weed, (i + 0.5f) * Span / 10f, i * 137.5f);

            // The rock it stands in shows only behind it, far out, in broken buttresses.
            Sweep("Shaft", Half, 22, z =>
            {
                float u = Round(z);
                var p = new Vector2[27];
                for (int i = 0; i < 27; i++) { float a = i % 26 * Tunnel.TwoPi / 26f, r = 38f + 6f * Mathf.Abs(Mathf.Sin(a * 4f + 0.7f * Mathf.Sin(u))) + 2.4f * Mathf.Sin(u * 3f + a * 5f); p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
                return p;
            }, rock, (r, e) => (int)(Hash(e, 710) * 3.9f), 1f);
            var fish = new Sculpt();
            School(fish, 60, new Vector3(18f, 4f, 0f), new Vector3(3.4f, 5f, 9f), 34, 0.7f);
            Mesh[] school = Cast("school", false, fish);
            Material scale = Solid(t => Color.Lerp(t.Accent, Color.white, 0.3f) * 0.5f, 0.3f);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Set("School", school, new[] { scale }, (i + 0.4f) * Span / 5f, i * 100f).Mul = 1.15f;
            await Slices.Breath;
            for (int i = 0; i < 14; i++) { float a = Mathf.Lerp(0.2f, 2.9f, Hash(i, 715)); Card(true, i, new Vector3(Mathf.Cos(a) * 20f, Mathf.Sin(a) * 20f, (i + 0.5f) * Span / 14f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f), new Vector2(6f + 6f * Hash(i, 716), 38f), 0.2f, t => t.Accent, 0.5f + 0.3f * Hash(i, 717)); }
        }

        /// <summary>The landmark: the canopy from under it, leaf over leaf all pointing in at one ragged hole full of day.</summary>
        Transform Canopy()
        {
            Transform end = Node("The Canopy", Vector3.zero);
            Material[] tone = new Material[6];
            for (int i = 0; i < 6; i++) { float u = i / 5f; tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.45f), Color.Lerp(new Color(0.2f, 0.46f, 0.12f), t.Accent, u * 0.8f), Mathf.Pow(u, 1.2f))); }
            var kit = new MeshKit[6];
            for (int i = 0; i < 6; i++) kit[i] = new MeshKit();
            // Daylight and the rings the swell makes in it.
            for (int j = 0; j < 7; j++)
                for (int i = 0; i < 40; i++)
                {
                    Vector3 P(int a, int r) { float g = a * Tunnel.TwoPi / 40f, far = 3.4f * r * (1f + 0.1f * Mathf.Sin(g * 5f + r)); return new Vector3(Mathf.Cos(g) * far, Mathf.Sin(g) * far, 5f); }
                    kit[j < 3 ? 5 : j < 5 ? 5 - (i + j) % 2 : 4].Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), Vector3.back);
                }
            // The leaves: broad ribbons in seven courses, those nearer the light the paler, each split by its rib.
            for (int course = 0; course < 7; course++)
            {
                int n = 22 + 5 * course;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.7f * Hash(i, course + 720)) * Tunnel.TwoPi / n, from = 11f + 9f * course + 5f * Hash(i, course + 727), len = 17f + 9f * Hash(i, course + 734), wide = 2.1f + 0.5f * course, lean = 0.5f * (Hash(i, course + 741) - 0.5f);
                    Vector3 tip = About(a + lean * 0.5f, from, 4f - 1.1f * course), mid = About(a, from + len * 0.45f, 3.6f - 1.1f * course), root = About(a - lean * 0.2f, from + len * 1.4f, 3f - 1.1f * course), side = About(a + Mathf.PI * 0.5f, wide, 0f);
                    float lit = Mathf.Exp(-(from - 9f) / 24f) * 4.6f + Hash(i, course + 748);
                    int k = Mathf.Clamp((int)lit, 0, 4);
                    kit[k].Quad(tip, mid + side, root + side * 0.6f, root, Vector3.back);
                    kit[Mathf.Max(0, k - 1)].Quad(tip, root, root - side * 0.6f, mid - side, Vector3.back);
                }
            }
            for (int i = 0; i < 6; i++) MeshKit.Child(end, "Canopy", kit[i].Build("canopy"), tone[i], Vector3.zero, Vector3.zero);
            Veil v0 = Before(end);
            v0.Glow(new Vector3(0f, 0f, -10f), new Vector3(96f, 96f, 1f), t => t.Accent * 0.14f);
            v0.Glow(new Vector3(0f, 0f, -12f), new Vector3(40f, 40f, 1f), t => new Color(0.95f, 1f, 0.8f) * 0.18f);
            return end;
        }

        // ---------------------------------------------------------------- through the holdfasts

        async void Holdfasts()
        {
            Material[] rock = Run(4, 0.34f, 0.8f, Surface.Rock, 10f, t => Color.Lerp(t.Rock, new Color(0.26f, 0.3f, 0.2f), 0.4f));
            Transform g = Hole("Holdfasts", rock, (a, u) => 16.6f + 2.4f * Mathf.Abs(Mathf.Sin(a * 3f + 1f + u)), a => 84f, -10f, 12f, 4.4f, (a, r, face) => face == 0 ? 0 : r < 26f ? 1 : r < 46f ? 2 : 1);
            // The kelp's grip on it: thick fingers down over the lip, forking, into every crack.
            Sculpt grip = new Sculpt(), fine = new Sculpt();
            for (int i = 0; i < 34; i++)
            {
                await Slices.Breath;
                float a = i * Tunnel.TwoPi / 34f + 0.08f * Hash(i, 750), turn = 0.5f * (Hash(i, 751) - 0.5f), r = 24f + 7f * Hash(i, 752), thick = 0.9f + 0.7f * Hash(i, 753);
                Vector3 p0 = About(a, r + 6f, -21f - 4f * Hash(i, 754)), p1 = About(a + turn * 0.4f, r, -15f), p2 = About(a + turn * 0.7f, 18.2f + 1.4f * Hash(i, 755), -11.6f), p3 = About(a + turn, 15.9f + 0.8f * Hash(i, 756), -4f), p4 = About(a + turn * 1.3f, 16.6f, 5f);
                grip.Tube(new[] { p0, p1, p2, p3, p4 }, new[] { thick * 1.5f, thick * 1.2f, thick, thick * 0.7f, 0.1f }, 8);
                for (int k = -1; k <= 1; k += 2) fine.Tube(new[] { p2, (p2 + p3) * 0.5f + About(a + k * 1.5f, 1.4f, 0f), About(a + turn + k * 0.16f, 16.4f, 1f) }, new[] { thick * 0.55f, thick * 0.4f, 0f }, 6);
            }
            Material stem = Weed(t => new Color(0.19f, 0.15f, 0.08f), 0.09f, 4f), pale = Weed(t => new Color(0.27f, 0.22f, 0.13f), 0.1f, 4f);
            On(g, stem, grip); On(g, pale, fine);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Chimney

        async void Chimney()
        {
            Material[] rock = Calmed(Run(5, 0.27f, 0.72f, Surface.Rock, 16f, t => t.Rock), 0.62f);
            const int around = 32, rows = 40, beds = 5;
            // Up a shaft the beds lie across the way: each a ledge that stands in, then an undercut going back, rows of eight to a bed.
            Sweep("Beds", Half, rows, z =>
            {
                float s = Mathf.Repeat(z / Half * beds, 1f);
                int bed = Mathf.FloorToInt(z / Half * beds + 0.001f) % beds;
                float ledge = s < 0.26f ? 1f : s < 0.38f ? 1f - (s - 0.26f) / 0.12f : Mathf.Pow((s - 0.38f) / 0.62f, 2.2f) * 0.8f;
                var p = new Vector2[around + 1];
                for (int i = 0; i <= around; i++)
                {
                    float a = i % around * Tunnel.TwoPi / around, bite = 0.5f + 0.5f * Mathf.Sin(a * 2f + bed * 2.1f), r = 25.5f + 2.4f * Mathf.Sin(a * 3f + bed) + 1.2f * Mathf.Sin(a * 7f - bed * 3f) - ledge * (4.4f + 5f * bite);
                    p[i] = About(a, Mathf.Max(15f, r), 0f);
                }
                return p;
            }, rock, (r, e) => { int bed = r * beds / rows, on = r % (rows / beds); return Mathf.Clamp((on < 2 ? 4 : on == 2 ? 0 : 2) - (int)(1.7f * Hash(bed, 760)) + (Hash(e / 3, bed + 761) < 0.3f ? -1 : 0), 0, 4); }, 1f);

            // Weed off the ledges, all hanging back the way you came; whip and ribbon, not the giant kind.
            Material brown = Weed(t => new Color(0.26f, 0.17f, 0.1f), 0.1f, 3f), dark = Weed(t => new Color(0.12f, 0.2f, 0.15f), 0.12f, 2f), red = Weed(t => new Color(0.2f, 0.08f, 0.09f), 0.12f, 2f);
            var hang = new Mesh[4][];
            for (int k = 0; k < 4; k++)
            {
                await Slices.Breath;
                Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt();
                for (int i = 0; i < 54; i++)
                {
                    float at = (i + Hash(i, k + 770)) * Tunnel.TwoPi / 54f, r = 17.4f + 2.4f * Hash(i, k + 771), len = 8f + 11f * Hash(i, k + 772);
                    var p = new Vector3[5];
                    for (int j = 0; j < 5; j++) { float u = j / 4f; p[j] = About(at + 0.07f * Mathf.Sin(u * 5f + i), r - 1.8f * Mathf.Sin(u * 2f) + 1f, -len * u); }
                    if (i % 9 == 0) Kelp(a, b, c, i + 60 * k, p, 0.24f, 9, 4.4f);
                    else for (int j = 0; j < 4; j++) { Vector3 side = About(at + Mathf.PI * 0.5f, 0.55f * (1f - 0.18f * j), 0f), next = About(at + Mathf.PI * 0.5f, 0.55f * (0.82f - 0.18f * j) * (j == 3 ? 0f : 1f), 0f); (i % 3 == 1 ? b : c).Sheet(p[j] - side, p[j] + side, p[j + 1] + next, p[j + 1] - next); }
                }
                hang[k] = Cast("hanging weed", false, a, b, c);
            }
            const int curtains = beds * 2;
            await Slices.Breath;
            for (int i = 0; i < curtains; i++) Set("Hanging Weed", hang[i % 4], new[] { brown, dark, red }, (i + 0.1f) * Span / curtains, i * 53f);

            // What fell in from above and stuck: boulders jammed across a side of it, a ship's anchor chain down one wall.
            Material iron = Solid(t => new Color(0.3f, 0.2f, 0.14f), 0.08f, Surface.Plate, 4f);
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                Sculpt s = new Sculpt(), chain = new Sculpt();
                float a = i * 2.2f;
                for (int k = 0; k < 4; k++) { float big = 2.4f + 2.6f * Hash(i, k + 780); s.Lump(About(a + 0.24f * (k - 1.5f), Room + 0.4f + big * 1.1f, 3.4f * (Hash(i, k + 784) - 0.5f)), new Vector3(big, big * 0.8f, big * 0.9f), Quaternion.Euler(50f * k, 40f * i, 30f * k), 0.13f, 11, 7); }
                if (i % 2 == 0) Chain(chain, About(a + 1.7f, 18.4f, -12f), About(a + 1.9f, 17.4f, 13f), 0f, 1.9f);
                Set("Jammed Rock", Cast("jammed rock", true, s, chain), new[] { rock[1 + i % 3], iron }, (i + 0.55f) * Span / 7f);
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) { float a = i * 2.399f; Card(true, i, new Vector3(Mathf.Cos(a) * 16.4f, Mathf.Sin(a) * 16.4f, (i + 0.5f) * Span / 10f), new Vector3(90f, 0f, 0f), new Vector2(9f, 60f), 0.14f, t => t.Accent, 0.4f); }
        }

        /// <summary>The landmark: the top of the shaft, one small cold eye of sky, ledge within ledge round it.</summary>
        Transform Eye()
        {
            Transform end = Node("The Eye", Vector3.zero);
            Material[] tone = new Material[6];
            for (int i = 0; i < 6; i++) { float u = i / 5f; tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f), Color.Lerp(t.Rock, t.Accent, 0.6f), Mathf.Pow(u, 1.5f) * 0.9f)); }
            Material day = Distant(t => Color.Lerp(t.Accent, Color.white, 0.5f) * 1.2f);
            var kit = new MeshKit[6];
            for (int i = 0; i < 6; i++) kit[i] = new MeshKit();
            var sky = new MeshKit();
            const int around = 56, rings = 11;
            // Every ledge is off the round in its own way and hides a part of the one above it.
            Vector3 On(int i, int j, bool under)
            {
                float a = i * Tunnel.TwoPi / around, r = 8f * Mathf.Pow(1.26f, j) * (1f + 0.12f * Mathf.Sin(a * 2f + j * 0.6f) + 0.05f * Mathf.Sin(a * 5f - j * 0.9f) + 0.03f * (Hash(i % around, j + 790) - 0.5f));
                return About(a, under ? r * 1.12f : r, -0.8f * j + (under ? -0.1f : 0f)) + new Vector3(3f - 0.5f * j, 5f - 0.8f * j, 0f);
            }
            for (int i = 0; i < around; i++)
            {
                sky.Quad(new Vector3(3f, 5f, 2f), On(i, 0, false) + Vector3.forward * 2f, On(i + 1, 0, false) + Vector3.forward * 2f, new Vector3(3f, 5f, 2f), Vector3.back);
                for (int j = 0; j < rings; j++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / around, lit = Mathf.Exp(-j * 0.3f) * (0.72f - 0.3f * Mathf.Sin(a));
                    kit[Mathf.Clamp((int)(lit * 5.4f + 0.7f), 0, 5)].Quad(On(i, j, false), On(i + 1, j, false), On(i + 1, j, true), On(i, j, true), Vector3.back);
                    kit[Mathf.Clamp((int)(lit * 3.4f), 0, 5)].Quad(On(i, j, true), On(i + 1, j, true), On(i + 1, j + 1, false), On(i, j + 1, false), Vector3.back);
                }
            }
            for (int i = 0; i < 6; i++) MeshKit.Child(end, "Ledges", kit[i].Build("eye ledges"), tone[i], Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Sky", sky.Build("eye sky"), day, Vector3.zero, Vector3.zero);
            Before(end).Glow(new Vector3(2f, 3f, -12f), new Vector3(56f, 56f, 1f), t => t.Accent * 0.24f);
            return end;
        }

        // ---------------------------------------------------------------- over the rim

        async void Rim()
        {
            Material[] rock = Calmed(Run(4, 0.32f, 0.74f, Surface.Rock, 13f, t => t.Rock), 0.68f);
            Transform g = Hole("The Rim", rock, (a, u) => 14.8f + 1.8f * Mathf.Abs(Mathf.Sin(a * 4f + u)) + 9f * u * u * (0.6f + Mathf.Max(0f, Mathf.Sin(a))), a => 86f, -12f, 14f, 5f, (a, r, face) => face == 0 ? 1 : r < 24f ? 3 : r < 42f ? 2 : 1);
            var s = new Sculpt();
            await Slices.Breath;
            for (int i = 0; i < 24; i++) { float a = i * Tunnel.TwoPi / 24f, big = 2.2f + 3.6f * Hash(i, 800); s.Lump(About(a, 17.5f + big + 5f * Hash(i, 801), i % 2 == 0 ? -14f : 16f), new Vector3(big, big * 0.75f, big), Quaternion.Euler(40f * i, 70f * i, 0f), 0.13f, 11, 7); }
            On(g, rock[2], s);
            Urchins(g, 26, i => About(i * 2.399f, 18.6f + 7f * Hash(i, 802), -14.5f - 2f * Hash(i, 803)), 1f);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Barrens

        static float Ground(float x, float z)
        {
            float u = Round(z), far = Mathf.Max(0f, Mathf.Abs(x) - 26f) / 60f;
            return -20.4f + 1.2f * Mathf.Sin(u * 3f + x * 0.12f) + 0.8f * Mathf.Sin(u * 7f - x * 0.2f) + 0.6f * Mathf.Sin(x * 0.42f) + 11f * Mathf.Pow(far, 1.3f);
        }

        Material quill, shell;

        /// <summary>Sea urchins, black, their spines out every way: where each one sits, and how big.</summary>
        void Urchins(Transform on, int count, System.Func<int, Vector3> at, float size)
        {
            Sculpt body = new Sculpt(), quills = new Sculpt();
            for (int i = 0; i < count; i++)
            {
                Vector3 p = at(i);
                float k = size * (0.55f + 0.5f * Hash(i, 810));
                body.Lump(p, new Vector3(k, k * 0.75f, k), Quaternion.identity, 0.05f, 8, 5);
                for (int q = 0; q < 22; q++)
                {
                    float y = 1f - 1.5f * (q + 0.5f) / 22f, a = q * 2.399f + i, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                    Vector3 d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                    quills.Tube(new[] { p + d * k * 0.7f, p + d * k * (2f + 0.7f * Hash(q, i + 811)) }, new[] { 0.055f * size, 0f }, 3);
                }
            }
            On(on, shell, body); On(on, quill, quills);
        }

        async void Barrens()
        {
            Material[] rock = Run(5, 0.42f, 1.05f, Surface.Rock, 12f, t => t.Rock);
            shell = Solid(t => new Color(0.05f, 0.04f, 0.08f), 0.1f); quill = Solid(t => new Color(0.11f, 0.08f, 0.17f), 0.16f);
            Material stalk = Weed(t => new Color(0.3f, 0.26f, 0.2f), 0.08f, 4f), cut = Solid(t => new Color(0.5f, 0.46f, 0.36f), 0.12f), pink = Solid(t => new Color(0.32f, 0.2f, 0.27f), 0.1f);
            Sweep("Barrens", Half, 26, z => { var p = new Vector2[37]; for (int i = 0; i < 37; i++) { float x = (i - 18) * 5.2f; p[i] = new Vector2(x + 1.2f * Mathf.Sin(Round(z) * 3f + i * 1.7f), Ground(x, z)); } return p; }, rock, (r, e) => (int)(Hash(e / 2, 820) * 3.9f), 1f);
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                // Boulders rolled together, crusted pink, urchins on their backs.
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Boulders", Vector3.zero);
                Sculpt a = new Sculpt(), b = new Sculpt(), crust = new Sculpt();
                var top = new System.Collections.Generic.List<Vector3>();
                for (int k = 0; k < 5; k++)
                {
                    float big = (k == 0 ? 3.6f : 1.4f) + 3f * Hash(i, k + 830) * (k < 2 ? 1f : 0.5f), x = side * (7f + 6f * k + 8f * Hash(i, k + 836)), z = 9f * (Hash(i, k + 842) - 0.5f);
                    if (Mathf.Abs(x) < 15f) big = Mathf.Min(big, 2f);
                    Vector3 p = new Vector3(x, Ground(x, 0f) + big * 0.45f, z);
                    (k % 2 == 0 ? a : b).Lump(p, new Vector3(big * 1.15f, big * 0.85f, big), Quaternion.Euler(24f * Hash(i, k + 848), 360f * Hash(i, k + 854), 20f * (Hash(i, k + 860) - 0.5f)), 0.12f, 12, 8);
                    for (int q = 0; q < 4; q++) { float w = big * (0.2f + 0.2f * Hash(q, i + k)); Vector3 d = new Vector3(Hash(q, i + 866) - 0.5f, 0.8f, Hash(q, i + 867) - 0.9f).normalized; crust.Lump(p + Vector3.Scale(d, new Vector3(big * 1.1f, big * 0.83f, big * 0.96f)), new Vector3(w, w * 0.34f, w), Quaternion.FromToRotation(Vector3.up, d), 0.19f, 8, 4); }
                    top.Add(p + Vector3.up * big * 0.95f);
                }
                Mesh[] m = Cast("boulders", true, a, b, crust);
                Part(t, "Boulders", m[0], rock[i % 4], Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Boulders", m[1], rock[1 + i % 4], Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Crust", m[2], pink, Vector3.zero, Vector3.zero, Vector3.one);
                int n = i;
                Urchins(t, 9, q => q < 5 ? top[q] + new Vector3(0.6f * (Hash(q, n + 870) - 0.5f), 0f, -0.4f) : new Vector3(side * (4f + 22f * Hash(q, n + 871)), Ground(side * (4f + 22f * Hash(q, n + 871)), 0f) + 0.3f, 9f * (Hash(q, n + 872) - 0.5f)), 1f);
                Stand(t, 0f, 0f, Back + (i + 0.4f * Hash(i, 873)) * Span / 22f);
            }
            // Close by on either hand, clear of the way: rock piled as high as you fly, great urchins on it, dead stalks standing out of it.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, x = side * (24f + 7f * Hash(i, 910)), high = 9f + 9f * Hash(i, 911), foot = Ground(x, 0f);
                Transform t = Node("Outcrop", Vector3.zero);
                Sculpt a = new Sculpt(), b = new Sculpt(), s = new Sculpt(), c = new Sculpt();
                var top = new Vector3[7];
                for (int k = 0; k < 7; k++)
                {
                    float u = k / 6f, big = Mathf.Lerp(7.5f, 2.8f, u) * (0.8f + 0.4f * Hash(i, k + 912));
                    Vector3 p = new Vector3(x + (1f - u) * 9f * (Hash(i, k + 920) - 0.5f), foot + high * u, (1f - 0.5f * u) * 15f * (Hash(i, k + 928) - 0.5f));
                    (k % 2 == 0 ? a : b).Lump(p, new Vector3(big, big * 0.8f, big * 1.1f), Quaternion.Euler(30f * (Hash(i, k + 936) - 0.5f), 360f * Hash(i, k + 944), 30f * (Hash(i, k + 952) - 0.5f)), 0.15f, 14, 9);
                    top[k] = p + new Vector3(-side * big * 0.55f, big * 0.62f, -big * 0.45f);
                }
                for (int k = 0; k < 3; k++)
                {
                    float up = k == 0 ? 15f + 12f * Hash(i, 960) : 2f + 4f * Hash(i, k + 960);
                    Vector3 root = new Vector3(x + side * (2f + 3.5f * k), foot + high * (0.8f - 0.2f * k), 5f * (k - 1)), mid = root + new Vector3(side * 0.6f, up * 0.5f, 0.5f), tip = root + new Vector3(side * 0.13f * up, up, 0.16f * up);
                    s.Tube(new[] { root, mid, tip }, new[] { 0.7f, 0.5f, 0.32f }, 8);
                    c.Tube(new[] { tip, tip + (tip - mid).normalized * 0.4f }, new[] { 0.34f, 0.08f }, 8);
                    if (up > 8f) for (int f = 0; f < 7; f++) { Vector3 p = Vector3.Lerp(mid, tip, f / 7f); float way = f % 2 * 2f - 1f; s.Tube(new[] { p, p + new Vector3(way * (0.9f + Hash(f, i)), 0.8f, 0.4f), p + new Vector3(way * (1.9f + Hash(f, i + 1)), 0.3f, 1f) }, new[] { 0.17f, 0.11f, 0f }, 5); }
                }
                Mesh[] m = Cast("outcrop", true, a, b, s, c);
                Material[] of = { rock[1 + i % 3], rock[2 + i % 3], stalk, cut };
                for (int k = 0; k < 4; k++) Part(t, "Outcrop", m[k], of[k], Vector3.zero, Vector3.zero, Vector3.one);
                Urchins(t, 7, q => top[q], 1.7f);
                Stand(t, 0f, 0f, Back + (i + 0.3f * Hash(i, 970)) * Span / 12f);
            }
            // What is left of the kelp: grips on bare rock with a stump in each, gnawed through, and here and there a stalk still up and bare.
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                Sculpt s = new Sculpt(), c = new Sculpt();
                for (int k = 0; k < 3; k++)
                {
                    float side = (i + k) % 2 * 2f - 1f, x = side * (10f + 24f * Hash(i, k + 880)), z = 4.5f * (k - 1), high = k == 0 && i % 2 == 0 && Mathf.Abs(x) > 17f ? 18f + 20f * Hash(i, 884) : 1.2f + 1.8f * Hash(i, k + 885), foot = Ground(x, 0f);
                    for (int f = 0; f < 7; f++) { float a = f * Tunnel.TwoPi / 7f + Hash(f, i); s.Tube(new[] { new Vector3(x, foot + 1.3f, z), new Vector3(x + Mathf.Cos(a) * 1.1f, foot + 0.8f, z + Mathf.Sin(a) * 1.1f), new Vector3(x + Mathf.Cos(a) * 2.1f, foot - 0.5f, z + Mathf.Sin(a) * 2.1f) }, new[] { 0.5f, 0.34f, 0.12f }, 6); }
                    Vector3 top = new Vector3(x + side * 0.1f * high, foot + 1f + high, z + 0.12f * high), mid = new Vector3(x - side * 0.03f * high, foot + 1f + high * 0.5f, z);
                    s.Tube(new[] { new Vector3(x, foot + 0.8f, z), mid, top }, new[] { 0.52f, 0.44f, 0.36f }, 8);
                    c.Tube(new[] { top, top + (top - mid).normalized * 0.5f }, new[] { 0.4f, 0.1f }, 8);
                    if (high > 8f) for (int f = 0; f < 5; f++) { Vector3 p = Vector3.Lerp(mid, top, f / 5f); s.Tube(new[] { p, p + new Vector3(side * (0.8f + Hash(f, i)), 0.5f, 0.4f), p + new Vector3(side * (1.6f + Hash(f, i + 1)), 0.2f, 0.9f) }, new[] { 0.14f, 0.1f, 0f }, 5); }
                }
                Set("Stumps", Cast("stumps", true, s, c), new[] { stalk, cut }, (i + 0.5f) * Span / 16f);
            }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) { float side = i % 2 * 2f - 1f; Card(true, i, new Vector3(side * (22f + 24f * Hash(i, 890)), 12f, (i + 0.5f) * Span / 8f), new Vector3(0f, 0f, side * 12f), new Vector2(14f, 66f), 0.09f, t => t.Accent, 0.35f); }
        }

        /// <summary>The landmark: the last of the forest, one dark stand of it on a hill, the dusk behind.</summary>
        Transform LastStand()
        {
            Transform end = Node("The Last Stand", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Rock, t.Accent, 0.35f), 0.7f);
            Vector3 light = new Vector3(-0.5f, 0.75f, -0.45f);
            Sculpt land = new Sculpt(), weed = new Sculpt(), leaf = new Sculpt();
            float Hill(float x) => -25f + 13f * Mathf.Exp(-Mathf.Pow((x - 12f) / 26f, 2f)) + 5f * Mathf.Exp(-Mathf.Pow((x + 52f) / 22f, 2f));
            for (int i = 0; i < 60; i++) { float x = (i % 30 - 14.5f) * 6.4f, big = 5f + 5f * Hash(i, 900), y = Hill(x) - big * 0.7f - (i > 29 ? 7f : 0f); land.Lump(new Vector3(x, y, i > 29 ? -7f : -2f), new Vector3(big * 1.2f, big, 3.4f), Quaternion.Euler(0f, 0f, 30f * (Hash(i, 901) - 0.5f)), 0.12f, 11, 7); }
            for (int i = 0; i < 14; i++)
            {
                float x = 12f + 34f * (Hash(i, 902) + Hash(i, 903) - 1f), foot = Hill(x), high = 30f + 26f * Hash(i, 904), lean = 5f + 7f * Hash(i, 905);
                var p = new Vector3[8];
                for (int k = 0; k < 8; k++) { float u = k / 7f; p[k] = new Vector3(x + lean * u * u + 1.4f * Mathf.Sin(u * 6f + i), foot + high * u, 2f + 0.3f * i); }
                Kelp(weed, leaf, leaf, i + 900, p, 0.6f, 16, 7f);
            }
            // Ridge behind ridge to the edge of sight, each nearer the colour of the light along the horizon.
            for (int k = 0; k < 3; k++)
            {
                float pale = 0.3f + 0.3f * k, foot = -20f + 5f * k, late = 40f * k;
                Material ridge = Ramp(t => Color.Lerp(t.Background, t.Fog, pale), t => Color.Lerp(t.Fog * 1.1f, t.Accent, 0.06f + 0.05f * k));
                Mesh m = Modelling.Sheet("ridge", 110, 5, (i, j) =>
                {
                    float x = (i / 55f - 1f) * 230f, high = foot + 9f * Mathf.PerlinNoise(x * 0.022f + late, 3f) + 5f * Mathf.PerlinNoise(x * 0.07f + late, 9f) + 1.8f * Mathf.PerlinNoise(x * 0.23f + late, 15f);
                    return new Vector3(x, Mathf.Lerp(-64f, high, j / 5f), 8f + 7f * k);
                }, Vector3.back);
                Modelling.Shade(end, m, ridge, (p, n) => Mathf.Clamp01((p.y + 34f) / 40f) * 0.8f + 0.12f);
            }
            Relief(end, land.Done("last hill"), tone, light, 0.2f);
            Relief(end, weed.Done("last stalks"), tone, light, 0.42f);
            Relief(end, leaf.Done("last leaves"), tone, light, 0.36f);
            Veil dusk = Before(end);
            dusk.Glow(new Vector3(0f, -4f, 32f), new Vector3(460f, 78f, 1f), t => Color.Lerp(t.Accent, new Color(1f, 0.62f, 0.6f), 0.35f) * 0.3f);
            dusk.Glow(new Vector3(16f, 10f, 31f), new Vector3(150f, 90f, 1f), t => t.Accent * 0.3f);
            return end;
        }
    }
}
