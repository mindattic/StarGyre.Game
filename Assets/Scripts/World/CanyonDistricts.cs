using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 2's canyon in three stretches (RSG-T253), all inside one moonlet that the current has pulled in two. First the crack
    /// itself, whose two walls still match, with the lost survey's lamps bolted along it. Then the moonlet's heart, a heap of
    /// boulders bigger than ships with old ice between them and one shaft of daylight. Last the berth the blockade cut square
    /// into the far end to moor a warship across the way. The other stages here keep the plain gorge.
    /// </summary>
    public sealed partial class Canyon
    {
        const int Split = 2;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<Canyon>(Scenery.Canyon, new Biome
        {
            FogStart = 32f, FogEnd = 155f, Natural = Kin.Rock, Beams = Kin.Truss, Room = 12f,
            Round = new Surrounds.Place { Ground = Surface.Rock, Y = -31f, Rough = 5f, Rise = 52f, Reach = 30f, Banks = 44, Thick = 0.34f, Size = 30f, From = 195f, To = 345f }
        }, (Split, new Biome
        {
            FogStart = 32f, FogEnd = 155f, Natural = Kin.Rock, Beams = Kin.Truss, Room = 12f,
            Round = new Surrounds.Place { Banks = 30, Thick = 0.3f, Size = 26f, From = 205f, To = 335f }
        }));

        const float Period = Span * 0.5f;
        const int Cuts = 48;
        District gorge;
        District[] split;
        Material marker, beacon;
        MeshRenderer ring, haloed, shaft, pool;

        protected override void Dress(Theme t)
        {
            if (t.Stage == Split)
            {
                split ??= Found(
                    new District { Name = "The Fracture", Build = Fracture, Mark = Slit },
                    new District
                    {
                        Name = "The Heart", From = 0.3f, Closed = true, Build = Heart, Mark = Daylight, Gate = Jammed,
                        Look = l =>
                        {
                            l.Rock = Color.Lerp(l.Rock, new Color(0.3f, 0.36f, 0.46f), 0.72f);
                            l.Accent = Color.Lerp(l.Accent, new Color(0.62f, 0.82f, 1f), 0.6f);
                            l.Fog = new Color(0.035f, 0.06f, 0.085f); l.Background = new Color(0.012f, 0.02f, 0.032f);
                            l.FogStart = 26f; l.FogEnd = 150f;
                        },
                        Air = new Surrounds.Place { Banks = 22, Thick = 0.26f, Size = 20f, Tint = 0.3f, From = 215f, To = 325f }
                    },
                    new District
                    {
                        Name = "The Berth", From = 0.62f, Build = Berth, Mark = Out, Gate = Collar,
                        Look = l =>
                        {
                            l.Rock = Color.Lerp(l.Rock, new Color(0.42f, 0.37f, 0.36f), 0.5f);
                            l.Accent = new Color(1f, 0.42f, 0.2f);
                            l.Fog = new Color(0.15f, 0.12f, 0.17f); l.Background = new Color(0.06f, 0.045f, 0.09f);
                            l.FogEnd = 185f;
                        },
                        Air = new Surrounds.Place { Banks = 16, Thick = 0.18f, Size = 24f, Tint = 0.2f, From = 60f, To = 120f }
                    });
                Fly(t, split);
            }
            else
            {
                gorge ??= Found(new District { Name = "The Gorge", Build = Gorge })[0];
                Fly(t, gorge);
            }
            base.Dress(t);
        }

        Material[] Rocks(int n, float dark, float light, float tile) => MakeAll(n, u => Paint(t => Color.Lerp(t.Rock * Mathf.Lerp(dark, light, u), t.Fog, 0.12f * (1f - u)), 0.1f, Surface.Rock, tile));
        static Material[] MakeAll(int n, Func<float, Material> make) { var m = new Material[n]; for (int i = 0; i < n; i++) m[i] = make(i / (n - 1f)); return m; }

        // ---------------------------------------------------------------- the fracture

        // Beds of rock 2.6 to 6 deep, dipping as they go; the two sides were one, so a bed goes on across the gap.
        const int Beds = 23;
        static readonly float[] bed = Depths();
        static float[] Depths()
        {
            var y = new float[Beds + 1];
            y[0] = -58f;
            for (int i = 0; i < Beds; i++) y[i + 1] = y[i] + 3.2f + 3.6f * Hash(i, 31);
            return y;
        }

        /// <summary>One wall of the crack at a cut along it: a ledge and a face for every bed, and in some of the faces a seam of old ice, sunk in.</summary>
        static Vector2[] Torn(int r, int side)
        {
            var p = new List<Vector2>();
            float a = r * Tunnel.TwoPi / Cuts, dip = 5f * Mathf.Sin(a) + 2f * Mathf.Sin(2f * a + 1f);
            for (int b = 0; b < Beds; b++)
            {
                // What broke away on one side is left standing on the other.
                int block = r / (2 + b % 3) % (Cuts / (2 + b % 3));
                float out01 = 0.62f * Hash(b, 5) + 0.38f * Hash(block, b + 50), low = bed[b] + dip, high = bed[b + 1] + dip, mid = (low + high) * 0.5f;
                float x = 14.4f + 4.4f * (side > 0 ? out01 : 1f - out01) + 0.06f * Mathf.Max(0f, mid) + 0.0035f * Mathf.Max(0f, mid) * Mathf.Max(0f, mid);
                // Far below, the crack comes to its end.
                x = Mathf.Lerp(x, 2.5f, Ease(-24f, -52f, mid));
                p.Add(new Vector2(side * x, low));
                if (Iced(b))
                {
                    // It swells and pinches, and never fills the bed.
                    float half = (0.1f + 0.15f * (0.5f + 0.5f * Mathf.Sin(2f * a + b)) + 0.05f * Mathf.Sin(5f * a + b * 2f)) * (high - low), at = mid + 0.12f * (high - low) * Mathf.Sin(3f * a + b);
                    foreach (Vector2 q in Seam) p.Add(new Vector2(side * (x + 0.18f + q.x), at + q.y * half));
                }
                p.Add(new Vector2(side * (x + 0.35f), high));
            }
            return p.ToArray();
        }
        static bool Iced(int b) => b % 7 == 3;
        /// <summary>A seam's section, foot to head: a dark lip, then ice that goes back in and comes out again. How deep, and how far up from its middle.</summary>
        static readonly Vector2[] Seam = { new Vector2(0f, -1f), new Vector2(0.75f, -0.82f), new Vector2(1.5f, -0.4f), new Vector2(1.15f, 0.12f), new Vector2(1.7f, 0.5f), new Vector2(0.8f, 0.86f), new Vector2(0f, 1f) };
        /// <summary>For each edge of the wall's outline its bed, and what part of it: -2 a ledge, -1 rock, or how far up a seam.</summary>
        static readonly List<(int bed, int part)> parts = Parts();
        static List<(int, int)> Parts()
        {
            var all = new List<(int, int)>();
            for (int b = 0; b < Beds; b++)
            {
                all.Add((b, -1));
                if (Iced(b)) { for (int k = 0; k + 1 < Seam.Length; k++) all.Add((b, k)); all.Add((b, -1)); }
                all.Add((b, -2));
            }
            return all;
        }

        async void Fracture()
        {
            Material[] rock = Rocks(4, 0.42f, 0.92f, 13f);
            var all = new Material[8];
            rock.CopyTo(all, 0);
            all[4] = Paint(t => Color.Lerp(t.Rock, Color.white, 0.25f) * 0.8f, 0.12f, Surface.Sand, 9f);       // dust lying on the ledges
            // Old ice: nearly black where it meets the rock, dull blue further in, cracked through, and only a little light in the heart of it.
            all[5] = Paint(t => Color.Lerp(t.Rock * 0.3f, t.Accent, 0.12f) * 0.42f, 0.06f, Surface.Ice, 4f);
            all[6] = Paint(t => Color.Lerp(t.Accent, new Color(0.16f, 0.3f, 0.42f), 0.72f) * 0.42f, 0.14f, Surface.Ice, 4.5f);
            all[7] = Paint(t => Color.Lerp(t.Accent, new Color(0.3f, 0.52f, 0.66f), 0.6f) * 0.46f, 0.26f, Surface.Ice, 4.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                await Slices.Breath;
                int s = side;
                Loft("Torn Wall", Period, Cuts, r => Torn(r, s), all, (r, e) =>
                {
                    int b = parts[e].bed, part = parts[e].part;
                    if (part >= 0) return part == 0 || part == Seam.Length - 2 ? 5 : part == 2 || part == 3 ? 7 : 6;
                    return part == -2 ? 4 : (int)(3.99f * Mathf.Clamp01(0.7f * Hash(b, 8) + 0.3f * Hash(r / 3, b * 2)));
                }, side);
            }

            // Pieces of it that fell and wedged between the walls, well overhead.
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                var s = new Sculpt();
                var d = new Sculpt();
                float w = 15f + 4f * Hash(i, 60);
                s.Lump(Vector3.zero, new Vector3(w, 6.5f, 8f + 3f * Hash(i, 61)), Quaternion.Euler(0f, 30f * i, 9f - 18f * Hash(i, 62)), 0.2f, 11, 7);
                s.Lump(new Vector3(w * 0.7f, 4f, 3f), new Vector3(8f, 6f, 6f), Quaternion.Euler(20f, 40f, 30f), 0.2f, 9, 6);
                d.Lump(new Vector3(-w * 0.6f, 4.5f, -1f), new Vector3(7.5f, 4.5f, 7f), Quaternion.Euler(0f, 10f, -24f), 0.2f, 9, 6);
                Stand(new Vector3(1.5f - 3f * Hash(i, 63), 29f + 7f * Hash(i, 64), (i + 0.3f) * Span / 5f), Quaternion.Euler(0f, i * 71f, 0f), (s.Done("Jammed Rock"), rock[2]), (d.Done("Jammed Rock Side"), rock[1]));
            }

            // The survey: a lamp on a pin driven into the rock every so often, one side and then the other, and its line slung between.
            Material steel = Paint(t => new Color(0.36f, 0.4f, 0.46f), 0.12f, Surface.Plate, 3f);
            marker = Shine(t => t.Accent * 1.8f);
            Transform survey = Node("Survey", Vector3.zero);
            var pins = new Sculpt();
            var lamps = new Sculpt();
            for (int side = -1; side <= 1; side += 2)
            {
                await Slices.Breath;
                const int posts = 5;
                Vector3 Post(int i) => new Vector3(side * 13.9f, 3.4f * Mathf.Sin(i % posts * 2.4f + side), (i + (side > 0 ? 0.25f : 0.75f)) * Period / posts);
                for (int i = 0; i < posts; i++)
                {
                    Vector3 p = Post(i);
                    pins.Beam(p + new Vector3(side * 7f, -0.7f, 0f), p, 0.22f).Beam(p + new Vector3(side * 6f, -2.6f, 0f), p + new Vector3(side * 1.4f, -0.1f, 0f), 0.14f);
                    pins.Lathe(new[] { new Vector2(0f, -0.55f), new Vector2(0.34f, -0.5f), new Vector2(0.34f, -0.3f), new Vector2(0.2f, -0.24f) }, 8, p, Quaternion.identity);
                    pins.Lathe(new[] { new Vector2(0.2f, 0.3f), new Vector2(0.4f, 0.36f), new Vector2(0f, 0.7f) }, 8, p, Quaternion.identity);
                    for (int k = 0; k < 3; k++) { Vector3 o = Quaternion.Euler(0f, k * 120f, 0f) * new Vector3(0.3f, 0f, 0f); pins.Beam(p + o + Vector3.down * 0.3f, p + o + Vector3.up * 0.36f, 0.05f); }
                    lamps.Lathe(new[] { new Vector2(0f, -0.26f), new Vector2(0.2f, -0.2f), new Vector2(0.2f, 0.24f), new Vector2(0f, 0.3f) }, 8, p, Quaternion.identity);
                    Slung(pins, p + new Vector3(side * 0.8f, -0.2f, 0f), Post(i + 1) + new Vector3(side * 0.8f, -0.2f, 0f), 1.6f, 0.06f, 8);
                }
            }
            await Slices.Breath;
            Part(survey, "Survey", pins.Done("survey-pins"), steel, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(survey, "Survey", lamps.Done("survey-lamps"), marker, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Strew(survey, Period);

            // Cold light out of the ice at the bottom, and dust still sifting off the ledges.
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Wisp(true, 0, new Vector3((i % 3 - 1) * 5f, -27f - 4f * (i % 2), (i + 0.5f) * Span / 9f), new Vector3(0f, 0f, i * 40f), new Vector2(34f, 20f), 0.17f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Wisp(false, i, new Vector3((i % 2 == 0 ? 1f : -1f) * 16f, 8f + 9f * Hash(i, 71), (i + 0.2f) * Span / 10f), new Vector3(0f, 0f, 80f + 20f * Hash(i, 72)), new Vector2(26f, 7f), 0.24f, t => Color.Lerp(t.Fog, t.Rock, 0.5f) * 1.3f);
        }

        /// <summary>The far end of the crack: a jagged strip of sky with the rim of the spiral across it.</summary>
        Transform Slit()
        {
            Transform n = Node("The Slit", Vector3.zero);
            Material[] dark = Tones(3, (t, u) => Color.Lerp(t.Background * 0.7f, Color.Lerp(t.Fog, t.Rock, 0.4f), 0.2f + 0.5f * u));
            for (int layer = 0; layer < 3; layer++)
            {
                var k = new MeshKit();
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 26; i++)
                    {
                        float y = -62f + i * 5.6f, x = 7f + layer * 7f + 6f * Hash(i, 80 + layer) + 0.09f * Mathf.Max(0f, y) + 8f * Ease(-20f, -60f, y) * -0.8f, z = 6f - layer * 3f, x1 = x + 2f * Hash(i, 90 + layer);
                        k.Quad(new Vector3(side * x, y, z), new Vector3(side * 130f, y, z), new Vector3(side * 130f, y + 5.6f, z), new Vector3(side * x1, y + 5.6f, z), Vector3.back);
                    }
                Part(n, "Wall", k.Build("slit-wall"), dark[2 - layer], Vector3.zero, Vector3.zero, Vector3.one);
            }
            Rim(n, new Vector3(-46f, 26f, 14f), 62f, out ring);
            Stars(n, 60, 40f, 70f, 15f, 81);
            return n;
        }

        /// <summary>The spiral, a whirl of pale threads seen from within its reach.</summary>
        void Rim(Transform on, Vector3 at, float radius, out MeshRenderer glow)
        {
            Material[] light = Tones(4, (t, u) => Color.Lerp(t.Background, Color.Lerp(new Color(0.6f, 0.8f, 1f), t.Accent, 0.25f), 0.14f + 0.62f * u * u));
            for (int tone = 0; tone < 4; tone++)
            {
                var k = new MeshKit();
                for (int arm = 0; arm < 16; arm++)
                {
                    if ((int)(Hash(arm, 95) * 3.99f) != tone) continue;
                    float from = arm * 0.393f, wide = 0.25f + 1.1f * Hash(arm, 96), sweep = 1.1f + 1.4f * Hash(arm, 97), r0 = radius * (0.84f + 0.4f * Hash(arm, 98));
                    Vector3 P(float u, float off)
                    {
                        float a = from + sweep * u, r = r0 * (1f - 0.2f * u) + off * Mathf.Sin(u * Mathf.PI);
                        return at + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.62f, arm * 0.05f);
                    }
                    for (int i = 0; i < 24; i++) k.Quad(P(i / 24f, -wide), P(i / 24f, wide), P((i + 1) / 24f, wide), P((i + 1) / 24f, -wide), Vector3.back);
                }
                Part(on, "Spiral", k.Build("spiral-threads"), light[tone], Vector3.zero, Vector3.zero, Vector3.one);
            }
            glow = Flare(on, at + new Vector3(0f, 0f, 1f), new Vector3(radius * 3.2f, radius * 2f, 1f));
        }

        void Stars(Transform on, int count, float wide, float tall, float z, int seed)
        {
            Material white = Distant(t => Color.Lerp(t.Background, new Color(0.9f, 0.94f, 1f), 0.75f));
            var s = new Sculpt();
            for (int i = 0; i < count; i++)
            {
                float d = 0.07f + 0.16f * Mathf.Pow(Hash(i, seed + 2), 4f);
                Vector3 p = new Vector3((Hash(i, seed) - 0.5f) * 2f * wide, -12f + Hash(i, seed + 1) * tall, z);
                s.Face(p + Vector3.left * d, p + Vector3.up * d, p + Vector3.right * d, p + Vector3.down * d, Vector3.back);
            }
            Part(on, "Stars", s.Done("far-stars"), white, Vector3.zero, Vector3.zero, Vector3.one);
        }

        /// <summary>The way in to the heart: the crack ends in fallen rock, with one hole through it.</summary>
        async void Jammed()
        {
            Material[] rock = Rocks(4, 0.4f, 0.95f, 11f);
            await Slices.Breath;
            Transform g = Through("Jammed Way", rock, (a, u) => 14.4f + 3.4f * Mathf.Abs(Mathf.Sin(a * 2.5f + 0.7f)) + 1.4f * Hash(Mathf.RoundToInt(a * 8f), 101) + 5f * (u - 0.45f) * (u - 0.45f) * 4f, a => 95f, 14f, 54, 5f);
            var s = new Sculpt();
            for (int i = 0; i < 15; i++)
            {
                await Slices.Breath;
                float a = i * Tunnel.TwoPi / 15f, size = 4f + 4.5f * Hash(i, 102);
                s.Lump(Around(a, 18f + size * 1.25f, -15f - 3f * Hash(i, 103)), new Vector3(size, size * 0.8f, size), Quaternion.Euler(i * 40f, i * 70f, 0f), 0.2f, 10, 6);
            }
            await Slices.Breath;
            Mesh m = s.Done("jammed-boulders");
            await Slices.Breath;
            Modelled.Smooth(m);
            Part(g, "Boulders", m, rock[2], Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the heart

        async void Heart()
        {
            Material[] rock = Rocks(5, 0.42f, 0.95f, 15f);
            Material seam = Paint(t => Color.Lerp(t.Accent, new Color(0.26f, 0.46f, 0.6f), 0.65f) * 0.44f, 0.22f, Surface.Ice, 4.5f);
            // The dark between the boulders: more of them, close behind.
            const int round = 26;
            Vector2[] Shell(int r)
            {
                var p = new Vector2[round + 1];
                for (int i = 0; i <= round; i++)
                {
                    float a = i % round * Tunnel.TwoPi / round, swell = 5f * Mathf.Abs(Mathf.Sin(a * 3f + 1.5f * Mathf.Sin(r * Tunnel.TwoPi / Cuts))) * Mathf.Abs(Mathf.Sin(r * Mathf.PI * 4f / Cuts));
                    p[i] = Around(a, 38f + swell + 2f * Hash(i % round, r % Cuts + 110), 0f);
                }
                return p;
            }
            await Slices.Breath;
            Loft("Boulder Dark", Period, Cuts, Shell, new[] { rock[0], rock[1] }, (r, e) => Hash(r / 4, e / 2 + 7) > 0.6f ? 1 : 0, 1f);

            var ball = new Mesh[6];
            await Slices.Breath;
            for (int i = 0; i < ball.Length; i++) ball[i] = StarGyre.Stones.Mesh(1.15f, 2, 0.2f, i + 5);
            var ice = new Mesh[3];
            await Slices.Breath;
            for (int i = 0; i < ice.Length; i++) ice[i] = StarGyre.Stones.Mesh(1.1f, 1, 0.24f, i + 40);
            // Heaped up each side of the lane, over it and under it, each touching the next.
            const int along = 11;
            await Slices.Breath;
            for (int i = 0; i < along; i++)
                for (int k = 0; k < 7; k++)
                {
                    float a = (k + 0.5f * (i % 2)) * Tunnel.TwoPi / 7f, size = 9.5f + 4.5f * Hash(i, 120 + k), from = 14.3f + (Mathf.Sin(a) < -0.5f ? 7f : Mathf.Sin(a) > 0.5f ? 4f : 0f) + 1.8f * Hash(i, 130 + k);
                    // A boulder is up to 1.055 of its size, and longest along the lane.
                    Vector3 full = new Vector3(size, size * (0.82f + 0.16f * Hash(i, 140 + k)), size * 1.12f), at = Around(a, from + size * 1.13f, (i + 0.5f * (k % 2)) * Span / along);
                    Stand(at, Quaternion.Euler(40f * Hash(i, 150 + k), 360f * Hash(i, 160 + k), 40f * Hash(i, 170 + k)), (ball[(i * 3 + k) % 6], rock[1 + (i + k * 2) % 4])).T.GetChild(0).localScale = full;
                    if ((i + k) % 2 != 0) continue;
                    // Ice that ran down between two of them and froze: lit from inside by what daylight gets in.
                    float b = a + Mathf.PI / 7f;
                    Stand(Around(b, from + size * 0.95f + 2f, (i + 0.5f * (k % 2) + 0.3f) * Span / along), Quaternion.Euler(0f, 0f, b * Mathf.Rad2Deg), (ice[(i + k) % 3], seam)).T.GetChild(0).localScale = new Vector3(5.5f, 2.6f, 5f);
                }
            await Slices.Breath;
            for (int i = 0; i < 7; i++) Wisp(true, 0, new Vector3((i % 2 == 0 ? 1f : -1f) * (7f + 5f * Hash(i, 181)), 15f, (i + 0.5f) * Span / 7f), new Vector3(0f, 0f, 62f + 20f * Hash(i, 182)), new Vector2(64f, 5f + 4f * Hash(i, 183)), 0.2f, t => new Color(0.8f, 0.9f, 1f));
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Wisp(false, i, new Vector3((i % 3 - 1) * 13f, -19f, (i + 0.5f) * Span / 8f), new Vector3(0f, 0f, i * 50f), new Vector2(38f, 15f), 0.4f, t => Color.Lerp(t.Fog, t.Accent, 0.12f) * 1.5f);
            await Slices.Breath;
            foreach (Item it in Items) if (it.Home == Making) it.Restless = true;
        }

        /// <summary>Boulders right across the far end, one poised over the rest where a hole lets the day in on it.</summary>
        Transform Daylight()
        {
            Transform n = Node("The Poised Stone", Vector3.zero);
            Material[] tone = Tones(6, (t, u) => Color.Lerp(t.Background * 1.1f, Color.Lerp(t.Rock, new Color(0.75f, 0.85f, 1f), 0.35f), 0.05f + 0.62f * u * u));
            Material[] far = Tones(4, (t, u) => Color.Lerp(t.Background, Color.Lerp(t.Fog, t.Rock, 0.4f), 0.1f + 0.4f * u));
            var back = new MeshKit();
            back.Quad(new Vector3(-150f, -110f, 34f), new Vector3(150f, -110f, 34f), new Vector3(150f, 110f, 34f), new Vector3(-150f, 110f, 34f), Vector3.back);
            Part(n, "Dark", back.Build("heart-dark"), far[0], Vector3.zero, Vector3.zero, Vector3.one);
            Vector3 day = new Vector3(0.35f, 1f, -0.45f);
            Mesh Heap(int count, int seed, Func<int, Vector4> place)
            {
                var s = new Sculpt();
                for (int i = 0; i < count; i++)
                {
                    Vector4 p = place(i);
                    s.Lump(new Vector3(p.x, p.y, p.z), new Vector3(p.w * 1.1f, p.w * 0.9f, p.w * 0.7f), Quaternion.Euler(0f, 0f, 50f * Hash(i, seed)), 0.2f, 18, 12);
                }
                return s.Done("heap");
            }
            Modelled.Relief(n, "Far Heap", Heap(34, 200, i => { float a = i * 0.618f * Tunnel.TwoPi, r = 34f + 62f * Hash(i, 201); return new Vector4(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.85f, 16f, 11f + 8f * Hash(i, 202)); }), far, day);
            Modelled.Relief(n, "Heap", Heap(9, 203, i => new Vector4((i - 4f) * 13f, -31f - 5f * Hash(i, 204) + Mathf.Abs(i - 4f) * 2f, 4f + 3f * (i % 2), 11f + 4f * Hash(i, 205))), tone, day, 0.16f);
            Modelled.Relief(n, "Poised Stone", Heap(1, 206, i => new Vector4(3f, -5f, 0f, 16f)), tone, day);
            shaft = Flare(n, new Vector3(12f, 24f, -3f), new Vector3(92f, 26f, 1f), 71f);
            pool = Flare(n, new Vector3(4f, 8f, -13f), new Vector3(38f, 20f, 1f), 12f);
            return n;
        }

        // ---------------------------------------------------------------- the berth

        /// <summary>The blockade's collar round the way in: a cut face with the stumps of the first barrier still in it.</summary>
        async void Collar()
        {
            Material[] rock = Rocks(3, 0.45f, 0.8f, 8f);
            Material steel = Paint(t => Color.Lerp(t.Rock, new Color(0.3f, 0.32f, 0.36f), 0.7f) * 0.8f, 0.1f, Surface.Plate, 6f), warn = Paint(t => new Color(0.62f, 0.4f, 0.14f), 0.16f, Surface.Hazard, 5f), lit = Shine(t => t.Accent * 2f);
            await Slices.Breath;
            Transform g = Through("Berth Collar", rock, (a, u) => 17.2f, a => 95f, 11f, 48, 1.2f);
            var s = new Sculpt();
            var w = new Sculpt();
            var l = new Sculpt();
            await Slices.Breath;
            for (int k = -1; k <= 1; k += 2) s.Lathe(new[] { new Vector2(17.4f, -1.3f), new Vector2(15f, -1.3f), new Vector2(14.6f, -0.9f), new Vector2(14.6f, 0.9f), new Vector2(15f, 1.3f), new Vector2(17.4f, 1.3f) }, 40, new Vector3(0f, 0f, k * 9f), Quaternion.Euler(90f, 0f, 0f));
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                float a = (i + 0.5f) * Tunnel.TwoPi / 20f;
                Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                s.Box(Around(a, 16f, 0f), new Vector3(1.8f, 1f, 17f), q);
                // The barrier's bars, sheared off by something that came through from the other side.
                if (i % 2 == 0) s.Beam(Around(a, 17f, -3f), Around(a, 14.6f + 0.6f * Hash(i, 210), -3f - 2.4f * Hash(i, 211)), 1.1f);
                w.Box(Around(a, 20.5f, -12.6f), new Vector3(3.6f, 4.4f, 0.8f), q);
                if (i % 4 == 1) l.Box(Around(a, 24f, -13f), new Vector3(1f, 1.8f, 0.8f), q);
            }
            await Slices.Breath;
            Part(g, "Collar", s.Done("collar-steel"), steel, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Warning", w.Done("collar-warning"), warn, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Lamps", l.Done("collar-lamps"), lit, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g);
        }

        async void Berth()
        {
            Material[] mats =
            {
                Paint(t => t.Rock * 0.62f, 0.1f, Surface.Rock, 7f), Paint(t => t.Rock * 0.84f, 0.1f, Surface.Rock, 7f),
                Finish.On(Solid(t => Color.Lerp(t.Rock, new Color(0.36f, 0.36f, 0.38f), 0.6f) * 0.8f, 0.1f, Surface.Sand, 9f), Finish.Kind.Concrete, 0.12f, 0.8f),
                Paint(t => Color.Lerp(t.Rock, new Color(0.28f, 0.3f, 0.36f), 0.75f) * 0.85f, 0.1f, Surface.Plate, 8f)
            };
            // Bored in rows and split out square: the drill grooves are still in the walls. Overhead it is open where the roof was taken off.
            const int up = 8;
            Vector2[] Square(int r)
            {
                var p = new List<Vector2>();
                float groove = r % 2 * 0.55f, step = r / 12 % 2 == 0 ? 0f : 1.3f;
                for (int i = 0; i <= 6; i++) p.Add(new Vector2(-16f + i * 32f / 6f, -17.6f - (i == 3 ? 1.6f : 0f)));
                for (int i = 0; i <= up; i++) p.Add(new Vector2(16.3f + groove + (i > 4 ? step : 0f), -17f + i * 34f / up));
                for (int i = 0; i <= 6; i++) p.Add(new Vector2(16.6f - i * 33.2f / 6f, 18.4f + step + (i == 3 ? 0.8f : 0f)));
                for (int i = 0; i <= up; i++) p.Add(new Vector2(-16.3f - groove - (up - i > 4 ? step : 0f), 17f - i * 34f / up));
                p.Add(p[0]);
                return p.ToArray();
            }
            await Slices.Breath;
            Loft("Berth", Period, Cuts, Square, mats, (r, e) =>
            {
                if (e < 6) return 2;
                int roof = e - 7 - up;
                if (roof >= 0 && roof < 7) return roof > 1 && roof < 6 && r % 24 > 9 ? -1 : 0;
                int wall = roof < 0 ? e - 7 : e - 15 - up;
                return wall >= 2 && wall <= 4 && r / 6 % 4 == (roof < 0 ? 1 : 3) ? 3 : (r / 2 + wall) % 5 == 0 ? 0 : 1;
            }, 1f);
            // Over the open roof the crack goes on up to the sky.
            for (int side = -1; side <= 1; side += 2)
            {
                await Slices.Breath;
                int s = side;
                Vector2[] High(int r) { var p = new Vector2[7]; for (int i = 0; i < 7; i++) p[i] = new Vector2(s * (16.5f + 1.8f * i + 3f * Hash(r / 2, i + (s > 0 ? 220 : 230))), 19f + i * 6f); return p; }
                Loft("Berth Sides", Period, Cuts, High, new[] { mats[0], mats[1] }, (r, e) => (r / 2 + e) % 3 == 0 ? 0 : 1, side);
            }

            Material steel = Paint(t => new Color(0.2f, 0.215f, 0.25f), 0.1f, Surface.Plate, 6f), iron = Paint(t => new Color(0.19f, 0.14f, 0.12f), 0.1f, Surface.Plate, 3f), warn = Paint(t => new Color(0.6f, 0.38f, 0.13f), 0.14f, Surface.Hazard, 4f);
            beacon = Shine(t => t.Accent * 2f);
            // Frames to keep the walls from closing, one every so often.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                var s = new Sculpt();
                var w = new Sculpt();
                var l = new Sculpt();
                for (int side = -1; side <= 1; side += 2)
                {
                    s.Box(new Vector3(side * 15.5f, 0f, 0f), new Vector3(1.4f, 34f, 1.8f)).Box(new Vector3(side * 14.95f, 0f, 0f), new Vector3(0.35f, 34f, 2.6f));
                    s.Beam(new Vector3(side * 15.2f, 11.5f, 0f), new Vector3(side * 10.2f, 16.8f, 0f), 0.9f);
                    for (int k = -3; k <= 3; k++) s.Box(new Vector3(side * 15.2f, k * 4.6f, 0f), new Vector3(1.1f, 0.4f, 2.5f));
                    w.Box(new Vector3(side * 14.7f, -13f, 0f), new Vector3(0.2f, 5f, 2.7f));
                    l.Box(new Vector3(side * 14.75f, 6.5f, -1.45f), new Vector3(0.5f, 1.3f, 0.35f));
                }
                Truss(s, new Vector3(-16f, 17.6f, 0f), new Vector3(16f, 17.6f, 0f), 2f, 2f, 10, 0.36f);
                Stand(new Vector3(0f, 0f, (i + 0.5f) * Span / 9f), Quaternion.identity, (s.Done("Berth Frame"), steel), (w.Done("Berth Warning"), warn), (l.Done("Berth Beacon"), beacon));
            }
            // The mooring chains, paid out along the floor and hung down the walls from the hawse rings.
            Transform chains = Node("Mooring Chain", Vector3.zero);
            var c = new Sculpt();
            const int links = 32;
            await Slices.Breath;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < links; i++)
                {
                    float z = (i + 0.5f) * Period / links, a = i * Tunnel.TwoPi / links;
                    Link(c, new Vector3(side * (9.4f + 1.4f * Mathf.Sin(a)), -16.4f, z), 5.1f, 2.5f, 0.46f, i % 2 == 0);
                    Link(c, new Vector3(side * 15.1f, 9.6f + 3.2f * Mathf.Cos(a * 2f), z), 4.4f, 1.5f, 0.27f, i % 2 == 1);
                }
            await Slices.Breath;
            Part(chains, "Mooring Chain", c.Done("mooring-chain"), iron, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Strew(chains, Period);
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                // A bitt each side of the floor, scored bright where the hawsers ran.
                var s = new Sculpt();
                for (int k = -1; k <= 1; k += 2) s.Lathe(new[] { new Vector2(1.5f, 0f), new Vector2(1.1f, 0.5f), new Vector2(1f, 2.6f), new Vector2(1.45f, 3f), new Vector2(1.45f, 3.4f), new Vector2(0f, 3.6f) }, 14, new Vector3(0f, 0f, k * 2f), Quaternion.identity);
                s.Box(new Vector3(0f, 0.2f, 0f), new Vector3(3.8f, 0.6f, 8f));
                Stand(new Vector3((i % 2 == 0 ? 1f : -1f) * 13.2f, -17.5f, (i + 0.2f) * Span / 6f), Quaternion.identity, (s.Done("Bitt"), steel));
            }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Wisp(true, 0, new Vector3((i % 2 == 0 ? 1f : -1f) * 12f, 6.5f, (i + 0.42f) * Span / 9f), Vector3.zero, new Vector2(13f, 13f), 0.34f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Wisp(true, 0, new Vector3(4f, 16f, (i + 0.5f) * Span / 5f), new Vector3(0f, 0f, 74f), new Vector2(46f, 15f), 0.12f, t => new Color(0.7f, 0.8f, 1f));
        }

        /// <summary>Where the berth comes out: open space, the spiral, and the other half of the moonlet turning away from this one.</summary>
        Transform Out()
        {
            Transform n = Node("The Far Half", Vector3.zero);
            Material[] tone = Tones(6, (t, u) => Color.Lerp(t.Background, Color.Lerp(new Color(0.75f, 0.6f, 0.52f), t.Rock, 0.4f), 0.06f + 0.6f * u));
            Material[] dark = Tones(2, (t, u) => Color.Lerp(t.Background, Color.Lerp(t.Fog, t.Rock, 0.35f), 0.25f + 0.35f * u));
            var s = new Sculpt();
            s.Lump(Vector3.zero, new Vector3(27f, 23f, 20f), Quaternion.Euler(10f, 0f, 16f), 0.2f, 26, 16);
            for (int i = 0; i < 12; i++) s.Lump(Around(i * 0.52f, 24f + 6f * Hash(i, 240), -12f) + new Vector3(-6f, 0f, 0f), Vector3.one * (0.8f + 1.8f * Hash(i, 241)), Quaternion.Euler(i * 50f, i * 30f, 0f), 0.22f, 7, 5);
            Mesh half = s.Done("far-half");
            // The side that broke is one flat ragged face.
            Vector3[] v = half.vertices;
            for (int i = 0; i < v.Length; i++) { float cut = 7f + 2.2f * Mathf.Sin(v[i].y * 0.55f) + 1.2f * Mathf.Sin(v[i].z * 0.9f + v[i].y); if (v[i].x > cut) v[i].x = cut + (v[i].x - cut) * 0.06f; }
            half.vertices = v;
            Transform h = Node("Half", new Vector3(17f, 15f, 6f));
            h.SetParent(n, false);
            Modelled.Relief(h, "Far Half", half, tone, new Vector3(-0.75f, 0.45f, -0.5f));
            Rim(n, new Vector3(-20f, 10f, 34f), 50f, out haloed);
            Stars(n, 90, 95f, 80f, 40f, 250);
            var k = new MeshKit();
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 14; i++)
                {
                    float y = -60f + i * 9f, x = 34f + 7f * Hash(i, 260 + side) + 0.12f * Mathf.Max(0f, y);
                    k.Quad(new Vector3(side * x, y, -4f), new Vector3(side * 140f, y, -4f), new Vector3(side * 140f, y + 9f, -4f), new Vector3(side * (x + 3f * Hash(i, 264)), y + 9f, -4f), Vector3.back);
                }
            k.Quad(new Vector3(-60f, -90f, -4f), new Vector3(60f, -90f, -4f), new Vector3(60f, -24f, -4f), new Vector3(-60f, -26f, -4f), Vector3.back);
            Part(n, "Mouth", k.Build("berth-mouth"), dark[1], Vector3.zero, Vector3.zero, Vector3.one);
            return n;
        }

        protected override void Move(float dt, float speed)
        {
            if (split == null || Marked == gorge) return;
            // Still running after eleven years: two short, one long.
            float beat = Mathf.Repeat(Clock, 3.2f), on = beat < 0.16f || (beat > 0.42f && beat < 0.58f) || (beat > 0.9f && beat < 1.7f) ? 1f : 0.12f;
            Set(marker, split[0].Seen.Accent * (2.6f * on));
            Set(beacon, split[2].Seen.Accent * (0.5f + 2.2f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Clock * 2.6f), 3f)));
            Light(ring, new Color(0.45f, 0.68f, 1f), 0.24f * Sight(split[0]));
            Light(shaft, new Color(0.72f, 0.85f, 1f), (0.5f + 0.04f * Mathf.Sin(Clock * 0.7f)) * Sight(split[1]));
            Light(pool, new Color(0.8f, 0.9f, 1f), 0.4f * Sight(split[1]));
            Light(haloed, new Color(0.5f, 0.6f, 1f), 0.3f * Sight(split[2]));
        }
    }
}
