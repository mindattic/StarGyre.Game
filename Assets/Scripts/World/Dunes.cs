using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Glass Desert (RSG-T154): sand struck by so much lightning that its dunes have set as breaking waves. As you
    /// come, a breaker rears up on one side and curls over the lane, then one on the other; between them the wind lifts the
    /// sand off one avenue of a dead city and lays it back. Lightning walks the dunes and leaves a branching
    /// fulgurite, white hot, wherever it lands, and a low sun melts on the horizon.
    /// </summary>
    public sealed class Dunes : Winding
    {
        // One map of the desert to the span, so the waves, the street and the strikes keep their places for good.
        const int Rows = 55;
        const float Step = Span / Rows, Floor = -24f, Street = -20.5f, StreetAt = 172f, StreetHalf = 38f, Keep = 14.5f;

        sealed class Wave
        {
            public Length L;
            public int[] Row, Knot;            // which row and which point of the outline each corner is
            public Vector2[] Off;              // and how far from it, once the wave is up
            public float Side, Middle, Half;
        }
        sealed class House { public Item It; public Transform Falls, Drift; public float Deep, Turn; }
        sealed class Strike { public Item It; public Renderer[] Skin; public bool Fresh; public float Age; }

        readonly List<Wave> waves = new List<Wave>();
        readonly List<House> houses = new List<House>();
        readonly List<Strike> strikes = new List<Strike>();
        readonly Transform[] bolts = new Transform[3];
        readonly List<Transform> slices = new List<Transform>();
        Strike hit;
        Transform bolt, sun;
        MaterialPropertyBlock heat;
        Material deep, mid, thin, lip, pale, window, dust;
        float next = 1.2f, flash;

        protected override void Raise()
        {
            deep = Glass(t => Color.Lerp(t.Rock * 0.35f, t.Accent * 0.4f, 0.85f), 0.8f);
            mid = Glass(t => Color.Lerp(t.Rock * 0.5f, t.Accent * 0.68f, 0.9f), 0.9f);
            thin = Glass(t => Color.Lerp(t.Rock, t.Accent, 0.92f) * 0.95f, 0.95f);
            lip = Shine(t => Color.Lerp(t.Accent, Color.white, 0.25f) * 1.2f);
            pale = Solid(t => Color.Lerp(t.Rock, Color.white, 0.3f), 0.22f);
            window = Shine(t => Color.Lerp(t.Rock, new Color(1f, 0.85f, 0.5f), 0.6f) * 1.25f);
            dust = Shine(t => Color.Lerp(t.Rock, Color.white, 0.3f) * 0.8f);
            heat = new MaterialPropertyBlock();

            Sand();
            Breaker(-1f, 38f, 46f);
            Breaker(1f, 96f, 46f);
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 6; i++) Home(s, i);
            for (int i = 0; i < 9; i++) Paving(i);
            for (int i = 0; i < 16; i++) Fulgurite(i);
            for (int i = 0; i < bolts.Length; i++) bolts[i] = Bolt(i);
            for (int i = 0; i < 60; i++)
            {
                float y = Random.Range(-21f, -15.5f);
                Stream("Blown Sand", MeshKit.Octa(1f, 1f, 1f), dust, new Vector3(Random.Range(-48f, 48f), y, Back + (i + 0.5f) * Span / 60f), new Vector3(Random.Range(-3f, 3f), Random.Range(-6f, 6f), 0f), new Vector3(0.07f, 0.05f, Random.Range(1.5f, 4f)), default, Random.Range(1.3f, 1.9f));
            }
            Sundown();
        }

        Material Glass(System.Func<Theme, Color> mix, float emission)
        {
            Material m = Solid(mix, emission);
            m.SetFloat("_Smoothness", 0.55f);
            return m;
        }

        // ---------------------------------------------------------------- the sand

        /// <summary>How near the crest of a dune this is, 0 to 1. Whole turns to the span, so the map repeats.</summary>
        static float Crest(float x, float u)
        {
            float t = u / Span * Tunnel.TwoPi, a = x * 0.052f + Mathf.Sin(t + x * 0.02f) * 0.9f + t * (x < 0f ? 1.5f : -1.5f);
            return 1f - Mathf.Abs(Mathf.Sin(a));
        }

        /// <summary>The height of the sand at x, u units along the map: nearly flat under the lane, dunes as high as hills beyond.</summary>
        static float Ground(float x, float u)
        {
            float far = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(38f, 95f, Mathf.Abs(x)));
            float ripple = Mathf.Sin(u / Span * Tunnel.TwoPi * 11f + x * 0.16f) * 0.7f;
            return Floor + ripple + Mathf.Pow(Crest(x, u), 1.35f) * (1.6f + 32f * far);
        }

        void Sand()
        {
            float[] xs = { -170f, -150f, -132f, -118f, -106f, -96f, -87f, -79f, -71f, -64f, -57f, -50f, -44f, -38f, -32f, -26f, -20f, -14f, -8f, -3f, 3f, 8f, 14f, 20f, 26f, 32f, 38f, 44f, 50f, 57f, 64f, 71f, 79f, 87f, 96f, 106f, 118f, 132f, 150f, 170f };
            Loft("Sand", Span, Rows, r =>
            {
                var p = new Vector2[xs.Length];
                for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xs[i], Ground(xs[i], r * Step));
                return p;
            }, new[] { Stone[1], Stone[2], Stone[3], mid, thin }, (r, e) =>
            {
                float x = (xs[e] + xs[e + 1]) * 0.5f, c = Crest(x, (r + 0.5f) * Step);
                bool hill = Mathf.Abs(x) > 42f;
                // The tops of the dunes are fused; so are puddles here and there where something struck.
                if (hill && c > 0.8f) return 4;
                if (hill && c > 0.6f || Hash(r * 7, e) > 0.965f) return 3;
                return c > 0.4f ? 2 : (r + e) % 3 == 0 ? 0 : 1;
            }, 1f);
        }

        // ---------------------------------------------------------------- the waves

        // The outline of a wave on the right, from far out, up its back, over the lip and down its face to its foot: lying
        // as a dune, rearing, and broken.
        static readonly Vector2[] Lain = { new Vector2(80f, -25f), new Vector2(68f, -23f), new Vector2(58f, -21f), new Vector2(50f, -19.5f), new Vector2(44f, -18.8f), new Vector2(40f, -18.6f), new Vector2(37f, -18.8f), new Vector2(35f, -19.2f), new Vector2(34f, -19.5f), new Vector2(33f, -19.8f), new Vector2(32f, -20.2f), new Vector2(31f, -20.8f), new Vector2(29f, -21.6f), new Vector2(27f, -22.6f), new Vector2(24f, -23.8f), new Vector2(20f, -25f) };
        static readonly Vector2[] Reared = { new Vector2(80f, -25f), new Vector2(68f, -18f), new Vector2(58f, -9f), new Vector2(49f, 2f), new Vector2(42f, 12f), new Vector2(37f, 20f), new Vector2(33f, 25f), new Vector2(30f, 27f), new Vector2(28f, 27f), new Vector2(29f, 24f), new Vector2(31f, 18f), new Vector2(32f, 9f), new Vector2(31f, -2f), new Vector2(28.5f, -12f), new Vector2(24f, -20f), new Vector2(17f, -25f) };
        static readonly Vector2[] Broken = { new Vector2(80f, -25f), new Vector2(69f, -17f), new Vector2(60f, -6f), new Vector2(52f, 7f), new Vector2(44f, 19f), new Vector2(35f, 27f), new Vector2(25f, 31f), new Vector2(14f, 29f), new Vector2(4f, 21f), new Vector2(14f, 26f), new Vector2(23f, 25f), new Vector2(30f, 18f), new Vector2(33f, 7f), new Vector2(31.5f, -6f), new Vector2(26f, -17f), new Vector2(16f, -25f) };
        const int Tip = 8;

        Vector2 Swell(int knot, float q, float side)
        {
            float a = (1f - q) * (1f - q), b = 2f * q * (1f - q), c = q * q;
            Vector2 p = Lain[knot] * a + Reared[knot] * b + Broken[knot] * c;
            return new Vector2(p.x * side, p.y);
        }

        void Breaker(float side, float middle, float half)
        {
            Material[] mats = { Stone[2], deep, mid, thin, lip };
            var kits = new MeshKit[mats.Length];
            var row = new List<int>[mats.Length];
            var knot = new List<int>[mats.Length];
            var off = new List<Vector2>[mats.Length];
            for (int m = 0; m < mats.Length; m++) { kits[m] = new MeshKit(); row[m] = new List<int>(); knot[m] = new List<int>(); off[m] = new List<Vector2>(); }
            // Corners are laid out broken, which is where their light is taken from, and told apart by their own marks.
            for (int r = 0; r < Rows * 2; r++)
            {
                int at = r % Rows;
                if (Mathf.Abs((at + 0.5f) * Step - middle) > half) continue;
                for (int e = 0; e + 1 < Broken.Length; e++)
                {
                    // Drawn up into streaks, as the face of a wave is.
                    float streak = Hash(at, 3) + (Hash(at, e) - 0.5f) * 0.6f;
                    int m = e < 3 ? 0 : e == Tip ? (streak > 0.82f ? 4 : 3) : e < 6 ? (streak > 0.6f ? 3 : 2) : e < 10 ? 3 : e < 12 ? (streak > 0.5f ? 3 : 2) : streak > 0.75f ? 2 : 1;
                    Vector2 d = Broken[e + 1] - Broken[e];
                    var outward = new Vector3(d.y * side, -d.x, 0f);
                    Corner(m, r, e, r, e + 1, r + 1, e + 1, outward);
                    Corner(m, r, e, r + 1, e + 1, r + 1, e, outward);
                }
                // Spray, set solid as it flew off the lip.
                for (int k = 0; k < 3; k++)
                {
                    float a = Hash(at, 20 + k) * Tunnel.TwoPi, size = 0.35f + 1.1f * Hash(at, 30 + k) * Hash(at, 34 + k);
                    var c = new Vector2((-1.5f - 7f * Hash(at, 40 + k)) * side, -4f + 8f * Hash(at, 50 + k));
                    int m = k == 0 ? 4 : 3;
                    Vector2 one = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size * 1.8f, two = c + new Vector2(Mathf.Cos(a + 2.3f), Mathf.Sin(a + 2.3f)) * size, three = c + new Vector2(Mathf.Cos(a - 2.1f), Mathf.Sin(a - 2.1f)) * size;
                    Put(m, r, Tip, one, r, Tip, two, r, Tip, three, Vector3.back);
                }
            }
            for (int m = 0; m < mats.Length; m++)
            {
                if (row[m].Count == 0) continue;
                waves.Add(new Wave
                {
                    L = Lay("Breaker", kits[m].Build("breaker"), mats[m], Span),
                    Row = row[m].ToArray(), Knot = knot[m].ToArray(), Off = off[m].ToArray(), Side = side, Middle = middle, Half = half
                });
            }

            void Corner(int m, int r0, int e0, int r1, int e1, int r2, int e2, Vector3 outward) => Put(m, r0, e0, Vector2.zero, r1, e1, Vector2.zero, r2, e2, Vector2.zero, outward);
            void Put(int m, int r0, int e0, Vector2 o0, int r1, int e1, Vector2 o1, int r2, int e2, Vector2 o2, Vector3 outward)
            {
                Vector3 a = P(r0, e0, o0), b = P(r1, e1, o1), c = P(r2, e2, o2);
                // MeshKit turns a face about by swapping its last two corners; do the same with the marks.
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f)
                {
                    (b, c) = (c, b); (r1, r2) = (r2, r1); (e1, e2) = (e2, e1); (o1, o2) = (o2, o1);
                }
                kits[m].Tri(a, b, c, Vector3.Cross(b - a, c - a));
                row[m].Add(r0); row[m].Add(r1); row[m].Add(r2);
                knot[m].Add(e0); knot[m].Add(e1); knot[m].Add(e2);
                off[m].Add(o0); off[m].Add(o1); off[m].Add(o2);
            }
            Vector3 P(int r, int e, Vector2 o)
            {
                Vector2 p = Swell(e, 1f, side) + o + Rough(r, e);
                return new Vector3(p.x, p.y, Back + r * Step);
            }
        }

        static Vector2 Rough(int r, int e) => e == 0 || e == Broken.Length - 1 ? Vector2.zero : new Vector2(Hash(r % Rows, e + 60) - 0.5f, Hash(r % Rows, e + 80) - 0.5f) * 1.5f;

        /// <summary>Raise each wave as it nears: a dune far off, rearing at the middle distance, broken over the lane as you pass.</summary>
        void Heave(Wave w)
        {
            Vector3[] rest = w.L.Rest;
            int row = -1;
            float q = 0f;
            for (int i = 0; i < rest.Length; i++)
            {
                if (w.Row[i] != row)
                {
                    row = w.Row[i];
                    float along = Mathf.Clamp01(1f - Mathf.Abs((row % Rows) * Step - w.Middle) / w.Half), z = Back + row * Step - w.L.Off;
                    q = Mathf.SmoothStep(0f, 1f, along * 1.35f) * Mathf.Lerp(0.25f, 1f, Ease(112f, 40f, z));
                }
                Vector2 p = Swell(w.Knot[i], q, w.Side) + (w.Off[i] + Rough(row, w.Knot[i])) * q;
                float near = p.magnitude;
                if (near < Keep) p *= Keep / Mathf.Max(near, 0.01f);
                rest[i].x = p.x;
                rest[i].y = p.y;
            }
        }

        // ---------------------------------------------------------------- the street

        /// <summary>One tower of the buried avenue: armoured concrete, stepped back and broken at the top, its slit windows nearly all dark.</summary>
        void Home(int side, int i)
        {
            Transform h = Node("Tower Block", Vector3.zero);
            int kind = (i * 2 + (side > 0 ? 1 : 0)) % 5;
            float wide = 11f + 3f * Hash(i, side + 4), tall = kind == 2 ? 22f : 24f + 9f * Hash(i, side + 8), depth = 9.6f, u = StreetAt - StreetHalf + (i + 0.5f) * StreetHalf / 3f;
            float x = side * wide * 0.5f, face = -depth * 0.5f;
            Material wall = Stone[1 + (i + (side > 0 ? 1 : 0)) % 3];
            Block(h, wall, new Vector3(x, tall * 0.5f - 6f, 0f), new Vector3(wide, tall + 12f, depth));
            // Buttresses up the corners, a heavy belt at the foot, and a slab knocked askew on top.
            for (int k = -1; k <= 1; k += 2) Block(h, Stone[0], new Vector3(x + k * wide * 0.5f, tall * 0.42f - 4f, face), new Vector3(1.5f, tall * 0.84f + 8f, 1.6f));
            Block(h, Stone[3], new Vector3(x, 6f, 0f), new Vector3(wide + 1f, 1.5f, depth + 1f));
            Block(h, Stone[0], new Vector3(x + side * wide * 0.12f, tall + 1.4f, 0.5f), new Vector3(wide * 0.7f, 4.6f, depth * 0.7f), new Vector3(0f, 0f, (Hash(i, side + 12) - 0.5f) * 13f));
            // Slits on the front that faces you and on the one that faces the avenue. A few emergency lights are still burning.
            for (int f = 0; 8.6f + f * 4.6f < tall - 2f; f++)
            {
                float y = 9.8f + f * 4.6f;
                for (int k = 0; k < 4; k++)
                {
                    Pane(new Vector3(x + (k - 1.5f) * wide * 0.21f, y, face - 0.05f), new Vector3(0.7f, 3.2f, 0.3f), Hash(f * 3 + k, i * 2 + side) > 0.88f ? window : deep);
                    if (k < 3) Pane(new Vector3(-side * 0.05f, y, (k - 1f) * 2.9f), new Vector3(0.3f, 3.2f, 0.7f), Hash(f * 5 + k, i + side) > 0.88f ? window : deep);
                }
            }
            // A blast door at street level, under a canopy of slab.
            Block(h, deep, new Vector3(-side * 0.05f, 2.2f, 0f), new Vector3(0.4f, 4.4f, 3.6f));
            Block(h, Stone[3], new Vector3(-side * 0.7f, 4.9f, 0f), new Vector3(1.8f, 0.7f, 5.4f));
            if (kind == 2)
            {
                // A pressure tank and a mast, bent over by the storms.
                Part(h, "Tank", MeshKit.Prism(10, 1f, 1f), Stone[3], new Vector3(x, tall + 4.4f, 0f), new Vector3(90f, 0f, 0f), new Vector3(3.6f, 3.6f, 3.4f));
                Beam(h, Girder, new Vector3(x + side * 2f, tall + 3f, 0f), new Vector3(x + side * 3f, tall + 10f, 0f), 0.5f, 0.5f);
                Beam(h, Girder, new Vector3(x + side * 3f, tall + 10f, 0f), new Vector3(x + side * 6.4f, tall + 13.4f, 0f), 0.35f, 0.35f);
            }
            else if (kind == 4)
            {
                float top = tall + 11f, at = x + side * wide * 0.2f;
                // A taller shaft beside it, its top torn open to the frame.
                Block(h, Stone[1], new Vector3(at, tall * 0.5f + 3f, 0f), new Vector3(4.4f, tall + 8f, 4.4f));
                Block(h, Stone[3], new Vector3(at, tall + 2.6f, 0f), new Vector3(5.2f, 1.1f, 5.2f));
                for (int k = 0; k < 4; k++)
                {
                    var post = new Vector3(at + (k % 2 * 2 - 1) * 1.8f, tall + 6f, (k / 2 * 2 - 1) * 1.8f);
                    Beam(h, Girder, post, post + new Vector3((Hash(k, i) - 0.5f) * 2f, 2f + (top - tall) * 0.7f * Hash(k, i + 5), 0f), 0.5f, 0.5f);
                }
            }
            else
                // Sand still lying on the roof.
                Lump(h, Stone[2], new Vector3(x, tall + 0.6f, 0f), new Vector3(wide * 0.44f, 1.9f, depth * 0.42f), i, 0.15f);
            Weld(h);

            // Sand pouring off the parapet while it moves, and heaped where it breaks the ground.
            Transform falls = Joint(h, new Vector3(0f, tall, 0f));
            for (int k = 0; k < 22; k++)
            {
                // A curtain of threads, each running out to nothing.
                float len = 6f + 17f * Hash(k, i + 30), thick = 0.1f + 0.2f * Hash(k, i + 40), along = Hash(k, i + 50) - 0.5f;
                Spire(falls, k % 3 == 0 ? pale : dust, k < 13 ? new Vector3(x + along * wide, 0f, face - 0.8f) : new Vector3(-side * 0.8f, 0f, along * depth), new Vector3(thick, len, thick), new Vector3(180f, 0f, 0f), 4);
            }
            Weld(falls);
            Transform drift = Joint(h, Vector3.zero);
            for (int k = 0; k < 5; k++) Lump(drift, Stone[2 + k % 2], new Vector3(x + (k - 2f) * wide * 0.24f, 0f, face - 0.6f - Hash(k, i)), new Vector3(3f, 2.3f + Hash(k, i + 9), 2.4f), k, 0.2f);
            Weld(drift);
            houses.Add(new House { It = Stream(h, new Vector3(side * 17.5f, Street, Back + u)), Falls = falls, Drift = drift, Deep = tall + (kind == 4 ? 22f : kind == 2 ? 14f : 7f), Turn = i * 0.3f + Hash(i, side + 70) * 5f });

            void Pane(Vector3 at, Vector3 size, Material pane) => Block(h, pane, at, size);
        }

        /// <summary>A length of the avenue between the towers, with its kerbs, a sunken drain and a pair of dead light masts.</summary>
        void Paving(int i)
        {
            Transform p = Node("Paving", Vector3.zero);
            const float len = StreetHalf * 2f / 9f;
            Block(p, Stone[0], new Vector3(0f, -0.6f, 0f), new Vector3(26f, 1.2f, len + 0.05f));
            Block(p, deep, new Vector3(0f, 0.03f, 0f), new Vector3(1.8f, 0.1f, len * 0.86f));
            for (int s = -1; s <= 1; s += 2)
            {
                Block(p, pale, new Vector3(s * 14.8f, -0.4f, 0f), new Vector3(4.6f, 1.5f, len - 0.25f));
                if (i % 2 != 0) continue;
                Block(p, Girder, new Vector3(s * 13.4f, 3.6f, 0f), new Vector3(0.35f, 7.4f, 0.35f), new Vector3(0f, 0f, (Hash(i, s + 80) - 0.5f) * 24f));
            }
            Weld(p);
            houses.Add(new House { It = Stream(p, new Vector3(0f, Street, Back + StreetAt - StreetHalf + (i + 0.5f) * len)), Deep = 11f });
        }

        void Lift(House h)
        {
            float z = h.It.Pos.z, up = Ease(112f - h.Turn, 62f - h.Turn, z), down = Ease(26f - h.Turn, -14f, z);
            float y = Street - h.Deep * (1f - up * (1f - down));
            h.It.Pos.y = y;
            h.It.T.localPosition = new Vector3(h.It.Pos.x, y, z) + Rail.Bend(z);
            h.It.T.localRotation = Quaternion.LookRotation(Heading(z));
            if (h.Falls == null) return;
            // How hard it is moving, by where it is in its climb: most in the middle of it.
            float stir = Mathf.Max(4f * up * (1f - up), 4f * down * (1f - down));
            h.Falls.localScale = new Vector3(1f, Mathf.Max(0.01f, stir * (1f + 0.1f * Mathf.Sin(Clock * 23f + h.Turn))), 1f);
            h.Drift.localPosition = new Vector3(0f, Floor - y - 0.6f, 0f);
            h.Drift.localScale = new Vector3(1f, 0.5f + stir, 1f);
        }

        // ---------------------------------------------------------------- the lightning

        /// <summary>Glass drawn up out of the sand where a bolt went in. Most wait for their bolt.</summary>
        void Fulgurite(int i)
        {
            Transform f = Node("Fulgurite", Vector3.zero);
            float tall = 7f + 6f * Hash(i, 91);
            Branch(Vector3.down, Quaternion.Euler(0f, Hash(i, 1) * 360f, 0f), tall, 0.75f, 3, i * 17);
            Part(f, "Splash", MeshKit.Star(9, 1f, 0.45f, 0.1f), mid, new Vector3(0f, 0.4f, 0f), new Vector3(90f, Hash(i, 5) * 360f, 0f), new Vector3(4.6f, 4.6f, 3f));
            Weld(f);
            float side = i % 4 < 2 ? -1f : 1f, u = (i + 0.5f) * Span / 16f, x = side * (Mathf.Abs(u - StreetAt) < StreetHalf + 8f ? 40f + 14f * Hash(i, 33) : 28f + 14f * Hash(i, 33));
            // Clear of the wave on its own side: across the way from it instead.
            if (Mathf.Abs(u - 38f) < 46f && side < 0f || Mathf.Abs(u - 96f) < 46f && side > 0f) x = -x;
            if (Mathf.Abs(u - 38f) < 46f && x < 0f || Mathf.Abs(u - 96f) < 46f && x > 0f) x = Mathf.Sign(x) * 15f;
            // A bolt needs room to fork without crossing the lane; what stands nearer was struck long ago.
            bool fresh = Mathf.Abs(x) > 26f && i % 5 != 0;
            Item it = Stream(f, new Vector3(x, Ground(x, u), Back + u));
            strikes.Add(new Strike { It = it, Skin = f.GetComponentsInChildren<Renderer>(), Fresh = fresh, Age = fresh ? -1f : 99f });

            void Branch(Vector3 foot, Quaternion turn, float length, float thick, int left, int seed)
            {
                Vector3 up = turn * Vector3.up;
                Part(f, "Tube", MeshKit.Pyramid(5, 1f, 1f), left == 3 ? thin : mid, foot, turn.eulerAngles, new Vector3(thick, length, thick));
                if (left == 0) return;
                for (int k = 0; k < 3; k++)
                    Branch(foot + up * length * (0.25f + 0.2f * k), turn * Quaternion.Euler(0f, k * 125f + Hash(seed, k) * 60f, 0f) * Quaternion.Euler(32f + 24f * Hash(seed, k + 5), 0f, 0f), length * (0.52f - 0.08f * k), thick * 0.6f, left - 1, seed * 3 + k + 1);
            }
        }

        protected override void Wrapped(Item it)
        {
            foreach (Strike s in strikes) if (s.It == it && s.Fresh) s.Age = -1f;
        }

        /// <summary>A bolt from the top of the sky to a point at the ground, with side branches that also end in points.</summary>
        Transform Bolt(int n)
        {
            Material white = Shine(t => Color.Lerp(t.Accent, Color.white, 0.7f) * 2.4f);
            var k = new MeshKit();
            Fork(new Vector3(0f, 0f, 0f), 95f, 0.95f, 17, n * 31 + 2, 0f, 1f);
            Transform b = Node("Bolt", Vector3.zero);
            MeshKit.Make("Bolt", k.Build("bolt"), white, b);
            b.gameObject.SetActive(false);
            return b;

            // Drawn from its foot up for the trunk; a branch goes from the trunk down to its own point.
            void Fork(Vector3 from, float length, float wide, int steps, int seed, float lean, float way)
            {
                Vector3 p = from;
                for (int i = 0; i < steps; i++)
                {
                    float u0 = i / (float)steps, u1 = (i + 1f) / steps;
                    Vector3 q = p + new Vector3((Hash(seed, i) - 0.5f) * length / steps * 1.7f + lean * length / steps, way * length / steps, 0f);
                    if (way > 0f) q.x = Mathf.Clamp(q.x, -3.5f, 3.5f);
                    float w0 = wide * (way > 0f ? Mathf.Min(1f, u0 * 6f) : 1f - u0), w1 = wide * (way > 0f ? Mathf.Min(1f, u1 * 6f) : 1f - u1);
                    Vector3 a = Vector3.right * w0 * 0.5f, c = Vector3.right * w1 * 0.5f;
                    k.Quad(p - a, p + a, q + c, q - c, Vector3.back);
                    if (way > 0f && i > 3 && i % 3 == 0) Fork(q, length * (0.1f + 0.1f * Hash(seed, i + 50)), wide * 0.55f, 6, seed * 5 + i, Hash(seed, i + 70) > 0.5f ? 0.45f : -0.45f, -1f);
                    p = q;
                }
            }
        }

        void Lightning(float dt)
        {
            next -= dt;
            if (next <= 0f)
            {
                next = 0.25f;                 // nothing in reach yet: look again shortly
                foreach (Strike s in strikes)
                    if (s.Age < 0f && s.It.Pos.z > 48f && s.It.Pos.z < 96f)
                    {
                        s.Age = 0f;
                        hit = s;
                        next = Random.Range(0.8f, 1.8f);
                        flash = 1f;
                        if (bolt != null) bolt.gameObject.SetActive(false);
                        bolt = bolts[Random.Range(0, bolts.Length)];
                        bolt.gameObject.SetActive(true);
                        bolt.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sign(s.It.Pos.x) * Random.Range(0f, 9f));
                        if (AudioHub.I != null) AudioHub.I.Play(Sfx.Thunder, 0.3f, 1f);
                        break;
                    }
            }
            flash = Mathf.Max(0f, flash - dt * 1.8f);
            if (bolt != null)
            {
                bolt.localPosition = hit.It.T.localPosition;
                // It thins away to nothing, with one second stroke.
                float w = flash > 0.55f ? 1f : flash > 0.45f ? 0.25f : flash * 2f;
                bolt.localScale = new Vector3(Mathf.Max(0.001f, w), 1f, 1f);
                if (flash <= 0f) { bolt.gameObject.SetActive(false); bolt = null; }
            }
            Theme t = Rail.CurrentTheme;
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, Color.Lerp(t.Fog, t.Accent, 0.5f), flash * flash * 0.3f);

            foreach (Strike s in strikes)
            {
                float grown = s.Age < 0f ? 0f : Mathf.Clamp01(s.Age * 3.5f);
                bool on = grown > 0f;
                if (s.It.T.gameObject.activeSelf != on) s.It.T.gameObject.SetActive(on);
                if (s.Age < 0f || s.Age > 90f) continue;
                s.Age += dt;
                s.It.T.localScale = new Vector3(0.6f + 0.4f * grown, Mathf.Max(0.02f, grown * (2f - grown)), 0.6f + 0.4f * grown);
                // White hot, then gold, then the colour of the glass.
                float hot = Mathf.Exp(-s.Age * 1.3f);
                Color c = Color.Lerp(Color.Lerp(t.Rock, t.Accent, 0.7f) * 0.8f, new Color(1f, 0.8f, 0.45f) * 1.6f, Mathf.Clamp01(hot * 2f)) + Color.white * hot * hot * 1.4f;
                c.a = 1f;
                heat.SetColor("_BaseColor", c);
                heat.SetColor("_EmissionColor", c * (0.5f + hot));
                foreach (Renderer r in s.Skin) r.SetPropertyBlock(heat);
            }
        }

        // ---------------------------------------------------------------- the sun

        void Sundown()
        {
            Material disc = Distant(t => Color.Lerp(t.Rock, new Color(1f, 0.9f, 0.7f), 0.5f) * 1.15f), ring = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.45f));
            Material far = Distant(t => Color.Lerp(t.Fog, t.Background, 0.25f)), close = Distant(t => Color.Lerp(t.Fog, t.Background, 0.6f)), edge = Distant(t => Color.Lerp(t.Fog, t.Accent, 0.55f));
            sun = Node("Sun", Vector3.zero);
            const float r = 21f;
            Part(sun, "Glow", MeshKit.Prism(48, 1f, 0.1f), ring, new Vector3(0f, 8f, 2f), Vector3.zero, new Vector3(r * 1.22f, r * 1.22f, 1f));
            // The disc in slices, so its lower part can swim in the heat.
            const int n = 22;
            for (int i = 0; i < n; i++)
            {
                float y0 = Mathf.Lerp(-r, r, i / (float)n), y1 = Mathf.Lerp(-r, r, (i + 1f) / n), x0 = Mathf.Sqrt(Mathf.Max(0f, r * r - y0 * y0)), x1 = Mathf.Sqrt(Mathf.Max(0f, r * r - y1 * y1));
                var k = new MeshKit();
                k.Quad(new Vector3(-x0, y0, 0f), new Vector3(x0, y0, 0f), new Vector3(x1, y1 + 0.02f, 0f), new Vector3(-x1, y1 + 0.02f, 0f), Vector3.back);
                Transform s = MeshKit.Make("Slice", k.Build("sun slice"), disc, sun).transform;
                s.localPosition = new Vector3(0f, 8f, 0f);
                slices.Add(s);
            }
            Ridge(far, null, -2f, -3f, 6f, 3);
            Ridge(close, edge, -4f, -8f, 6f, 8);

            // A skyline of dunes with one steep side each.
            void Ridge(Material body, Material rim, float z, float y, float high, int seed)
            {
                var k = new MeshKit();
                var e = new MeshKit();
                float x = -230f;
                Vector2 was = new Vector2(x, y);
                for (int i = 0; x < 230f; i++)
                {
                    bool up = i % 2 == 0;
                    x += up ? 18f + 20f * Hash(i, seed) : 7f + 7f * Hash(i, seed);
                    var now = new Vector2(x, y + (up ? high * (0.35f + 0.65f * Hash(i, seed + 1)) : -1f + 2f * Hash(i, seed + 2)));
                    const int cut = 5;
                    Vector2 a = was;
                    for (int c = 1; c <= cut; c++)
                    {
                        float u = c / (float)cut;
                        var b = new Vector2(Mathf.Lerp(was.x, now.x, u), Mathf.Lerp(was.y, now.y, up ? u * u : u * (2f - u)));
                        k.Quad(new Vector3(a.x, -60f, z), new Vector3(b.x, -60f, z), new Vector3(b.x, b.y, z), new Vector3(a.x, a.y, z), Vector3.back);
                        if (rim != null && up) e.Quad(new Vector3(a.x, a.y - 0.45f * (u - 0.2f), z - 0.2f), new Vector3(b.x, b.y - 0.45f * u, z - 0.2f), new Vector3(b.x, b.y, z - 0.2f), new Vector3(a.x, a.y, z - 0.2f), Vector3.back);
                        a = b;
                    }
                    was = now;
                }
                MeshKit.Make("Ridge", k.Build("ridge"), body, sun);
                if (rim != null) MeshKit.Make("Ridge Edge", e.Build("ridge edge"), rim, sun);
            }
        }

        // ---------------------------------------------------------------- motion

        protected override void Live(float dt, float speed)
        {
            foreach (Wave w in waves) Heave(w);
            foreach (House h in houses) Lift(h);
            Lightning(dt);
            Horizon(sun, FarOff);
            for (int i = 0; i < slices.Count; i++)
            {
                float low = Mathf.Clamp01(1f - i / 13f);
                slices[i].localPosition = new Vector3(Mathf.Sin(Clock * 2.6f + i * 1.7f) * 1.1f * low, 8f, 0f);
                slices[i].localScale = new Vector3(1f + (0.05f * Mathf.Sin(Clock * 3.7f + i * 2.3f) + 0.05f) * low, 1f, 1f);
            }
        }
    }
}
