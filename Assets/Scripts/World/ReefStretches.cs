using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 22, Reef Run (RSG-T269). The Crest, a shallow garden of table coral as big as trees under the shining surface; through a cut
    /// in it and over the edge to the Drop, one sheer wall hung with fans and ledges and nothing at all on the other hand; and in under
    /// the wall to the Brood Hall, a broad low cavern of brain coral where the spawn settles, which Spineback guards.
    /// </summary>
    public sealed class ReefStretches : SeaPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<ReefStretches>(22);

        static readonly Color Rose = new Color(1f, 0.42f, 0.52f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Crest", Build = Crest, Mark = OldHead, Up = 1f,
                Look = t => { t.Fog = new Color(0.1f, 0.36f, 0.4f); t.Background = new Color(0.05f, 0.2f, 0.25f); t.Accent = new Color(1f, 0.86f, 0.56f); t.FogStart = 26f; t.FogEnd = 152f; },
                Air = new Surrounds.Place { Banks = 14, Thick = 0.14f, Size = 34f, Pale = 0.3f, From = 190f, To = 350f }
            },
            new District
            {
                Name = "The Drop", From = 0.36f, Gate = Cut, Build = Drop, Mark = Wedged, Up = 2f,
                Look = t => { t.Rock = new Color(0.36f, 0.34f, 0.44f); t.Accent = new Color(0.5f, 0.82f, 1f); t.Fog = new Color(0.024f, 0.1f, 0.21f); t.Background = new Color(0.008f, 0.032f, 0.09f); t.FogStart = 28f; t.FogEnd = 176f; },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.2f, Size = 52f, Tint = 0.1f, From = 230f, To = 400f }
            },
            new District
            {
                Name = "The Brood Hall", From = 0.57f, Gate = Undershelf, Build = BroodHall, Mark = Mound, Closed = true,
                Look = t => { t.Rock = new Color(0.42f, 0.32f, 0.36f); t.Accent = new Color(1f, 0.56f, 0.6f); t.Fog = new Color(0.115f, 0.052f, 0.088f); t.Background = new Color(0.035f, 0.014f, 0.03f); t.FogStart = 20f; t.FogEnd = 142f; },
                Air = new Surrounds.Place { Banks = 14, Thick = 0.16f, Size = 18f, Tint = 0.35f, From = 205f, To = 335f }
            }
        };

        // What a colony is painted with: its bed, five corals, and its lights (Reef.Colony).
        Material[] Paints(Color[] hues, float bright, float glow)
        {
            var m = new Material[7];
            m[0] = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.4f) * 0.9f, 0.12f, Surface.Sand, 11f);
            for (int i = 0; i < 5; i++) { Color c = hues[i] * bright; m[i + 1] = Solid(t => Color.Lerp(c, t.Fog, 0.12f), glow); }
            m[6] = Solid(t => Color.Lerp(t.Accent, t.Fog, 0.45f), 0.35f);
            return m;
        }

        // ---------------------------------------------------------------- the Crest

        const float Flat = -20f;
        static readonly Color[] Shallow = { new Color(0.34f, 0.19f, 0.15f), new Color(0.34f, 0.26f, 0.14f), new Color(0.24f, 0.17f, 0.25f), new Color(0.36f, 0.32f, 0.2f), new Color(0.15f, 0.27f, 0.26f) };

        /// <summary>The reef flat: spurs and channels that run the way you go, and the bed rising far out on both sides.</summary>
        static float Spur(float x, float z)
        {
            float u = Round(z), far = Mathf.Max(0f, Mathf.Abs(x) - 30f) / 60f;
            return Flat + 2.4f * Mathf.Abs(Mathf.Sin(x * 0.13f + 0.5f * Mathf.Sin(u) + 0.25f * Mathf.Sin(u * 3f))) - 1.2f + 0.5f * Mathf.Sin(u * 5f + x * 0.3f) + 17f * Mathf.Pow(far, 1.4f);
        }

        async void Crest()
        {
            Material[] sand = Run(4, 0.62f, 1.05f, Surface.Sand, 13f, t => Color.Lerp(t.Rock, new Color(0.62f, 0.6f, 0.48f), 0.7f), 0.14f), paint = Paints(Shallow, 0.92f, 0.3f);
            int[] bed = new int[30];
            await Slices.Breath;
            for (int i = 0; i < 30; i++) bed[i] = Mathf.Clamp((int)(Hash(i / 2, 11) * 4f), 0, 3);
            Sweep("Reef Flat", Half, 26, z => { var p = new Vector2[31]; for (int i = 0; i < 31; i++) { float x = (i - 15) * 6.1f; p[i] = new Vector2(x, Spur(x, z)); } return p; }, sand, (r, e) => bed[e], 1f);

            // The surface, a long way up, running over with light.
            Glinting("Surface", t => Color.Lerp(t.Fog, new Color(0.8f, 1f, 0.94f), 0.5f), 22, 8.4f, 26, (i, u) => 31f + 1.1f * Mathf.Sin(u * 3f + i * 0.9f) + 0.7f * Mathf.Sin(u * 7f - i * 1.7f), -1f, 7f, 38f, 3f, new Vector2(0.011f, 0f));

            var garden = new Mesh[5][];
            for (int k = 0; k < garden.Length; k++)
            {
                await Slices.Breath;
                var c = new Reef.Colony();
                // One great table on its trunk, a second lower beside it, and thickets about their feet.
                float x = 21f + 3f * Hash(k, 1), z = 0f;
                Reef.Tables(c, new Vector3(x + 4f, Spur(x + 4f, 0f) - 1f, z), new Vector3(0.1f * (k - 2), 1f, 0.1f).normalized, 16f + 6f * Hash(k, 2), k % 2 == 0 ? 1 : 3);
                Reef.Tables(c, new Vector3(x + 17f, Spur(x + 17f, 0f) - 1f, z + 5f), Vector3.up, 21f + 6f * Hash(k, 3), k % 2 == 0 ? 0 : 2);
                for (int i = 0; i < 5; i++)
                {
                    float at = 7f + 6.4f * i + 3f * Hash(i, k + 5);
                    Reef.Plant(c, i * 3 + k, new Vector3(at, Spur(at, 0f) - 0.5f, 8f * (Hash(i, k + 9) - 0.5f)), (Vector3.up + 0.3f * Random.insideUnitSphere).normalized, Mathf.Lerp(3.5f, 9f, i / 4f));
                }
                for (int i = 0; i < 16; i++)
                {
                    float at = 34f * Hash(i, k + 14) + 3f, w = 0.6f + 1.7f * Hash(i, k + 15);
                    c.Hue[(i * 3 + k) % 5].Lump(new Vector3(at, Spur(at, 0f), 13f * (Hash(i, k + 16) - 0.5f)), new Vector3(w, w * 0.72f, w), Quaternion.identity, 0.14f, 9, 5);
                }
                garden[k] = c.Done("coral garden", true);
            }
            await Slices.Breath;
            for (int i = 0; i < 24; i++) Set("Coral Garden", garden[i * 3 % 5], paint, (i + 0.35f * Hash(i, 20)) * Span / 24f, 0f, i % 2 == 0);

            // Old heads of brain coral, house high, farther out.
            Mesh[] head = { Brain(1, 3), Brain(2, 3) };
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float big = 7f + 7f * Hash(i, 30), side = i % 2 * 2f - 1f, x = side * (38f + big + 24f * Hash(i, 31));
                Transform t = Node("Old Head", Vector3.zero);
                Part(t, "Old Head", head[i % 2], paint[1 + (i * 2) % 5], Vector3.zero, new Vector3(0f, i * 70f, 0f), new Vector3(big, big * 0.9f, big));
                Stand(t, x, Spur(x, 0f) + big * 0.35f, Back + (i + 0.5f) * Span / 12f);
            }
            Fishes(5, new Vector3(22f, 8f, 0f), new Vector3(7f, 5f, 8f), 30, 0.75f, t => Color.Lerp(t.Accent, new Color(1f, 0.62f, 0.2f), 0.5f) * 0.8f);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float side = i % 2 * 2f - 1f; Card(true, i, new Vector3(side * (17f + 26f * Hash(i, 40)), 9f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, side * -4f - 13f), new Vector2(7f + 8f * Hash(i, 41), 62f), 0.17f, t => new Color(0.72f, 1f, 0.86f), 0.6f + 0.4f * Hash(i, 42)); }
        }

        void Fishes(int schools, Vector3 about, Vector3 spread, int count, float size, System.Func<Theme, Color> mix)
        {
            Material scale = Solid(mix, 0.35f);
            var made = new Mesh[2][];
            for (int k = 0; k < 2; k++) { var s = new Sculpt(); School(s, 50 + k, about + new Vector3(4f * k, -9f * k, 0f), spread, count, size); made[k] = Cast("school", false, s); }
            for (int i = 0; i < schools; i++) Set("School", made[i % 2], new[] { scale }, (i + 0.7f) * Span / schools, 0f, false).Mul = 1.12f;
        }

        /// <summary>The landmark: the oldest head of the reef, as big as a hill, split down the middle, table coral growing on its crown.</summary>
        Transform OldHead()
        {
            Transform end = Node("The Old Head", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(new Color(0.9f, 0.62f, 0.44f), t.Accent, 0.4f), 0.8f);
            Vector3 sun = new Vector3(-0.35f, 0.9f, -0.45f);
            for (int s = -1; s <= 1; s += 2)
            {
                // Two halves leaning away from one another.
                Mesh m = Object.Instantiate(Brain(3 + s, 4));
                Vector3[] v = m.vertices;
                Quaternion q = Quaternion.Euler(0f, 0f, s * -9f);
                for (int i = 0; i < v.Length; i++) { Vector3 p = v[i]; if (p.x * s < -0.12f) p.x = -s * (0.12f + 0.05f * Mathf.Sin(p.y * 9f)); v[i] = q * Vector3.Scale(p, new Vector3(27f, 27f, 9f)) + new Vector3(s * 9f, -17f, 0f); }
                m.vertices = v;
                Relief(end, m, tone, sun, s < 0 ? 0f : 0.09f);
            }
            var crown = new Sculpt();
            for (int i = 0; i < 9; i++)
            {
                float x = -31f + 7.6f * i, foot = -17f + 25f * Mathf.Sqrt(Mathf.Max(0.02f, 1f - Mathf.Pow((Mathf.Abs(x) - 9f) / 28f, 2f))), h = 4f + 6f * Hash(i, 60), w = 3f + 4f * Hash(i, 61);
                crown.Tube(new[] { new Vector3(x, foot - 2f, -2f), new Vector3(x + 0.6f, foot + h, -2f) }, new[] { 0.8f, 1.2f }, 7);
                crown.Lathe(new[] { new Vector2(0f, -1.4f), new Vector2(w * 0.7f, -0.2f), new Vector2(w, 0.5f), new Vector2(0f, 0.7f) }, 14, new Vector3(x + 0.6f, foot + h, -2f), Quaternion.Euler(4f, 0f, 9f * (Hash(i, 62) - 0.5f)));
            }
            Relief(end, crown.Done("crown"), tone, sun, 0.1f);
            var bed = new Sculpt();
            for (int i = 0; i < 26; i++) { float x = (i - 12.5f) * 8f, w = 6f + 6f * Hash(i, 63); bed.Lump(new Vector3(x, -30f + 4f * Hash(i, 64), -4f), new Vector3(w, w * 0.75f, 4f), Quaternion.identity, 0.12f, 9, 6); }
            Relief(end, bed.Done("reef bed"), tone, sun, 0.22f);
            Veil v0 = Before(end);
            v0.Glow(new Vector3(-6f, 24f, 9f), new Vector3(120f, 70f, 1f), t => new Color(0.5f, 0.95f, 0.8f) * 0.4f);
            v0.Glow(new Vector3(0f, -4f, 6f), new Vector3(10f, 46f, 1f), t => t.Accent * 0.5f);
            return end;
        }

        // ---------------------------------------------------------------- the way over the edge

        async void Cut()
        {
            Material[] rock = Run(4, 0.42f, 0.95f, Surface.Rock, 11f, t => Color.Lerp(t.Rock, new Color(0.46f, 0.38f, 0.34f), 0.5f));
            Transform g = Hole("The Cut", rock, (a, u) => 14.8f + 3.2f * Mathf.Abs(Mathf.Sin(a * 2f + 0.5f + u)) + 1.2f * Mathf.Abs(Mathf.Sin(a * 7f + u * 3f)), a => 84f, -13f, 15f, 4f, (a, r, face) => face == 0 ? 1 : r < 21f ? 2 : r < 36f ? 3 : 2);
            // Everything that needs light crowds round the mouth of it.
            var c = new Reef.Colony();
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float a = i * Tunnel.TwoPi / 26f, r = 19.5f + 9f * Hash(i, 70);
                Vector3 outward = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Reef.Plant(c, i, outward * r + Vector3.back * 14f, (Vector3.back + outward * 0.5f + Vector3.up * 0.4f).normalized, 4f + 3.5f * Hash(i, 71));
            }
            await Slices.Breath;
            Mesh[] m = c.Done("cut growth", true);
            Material[] paint = Paints(Shallow, 0.7f, 0.24f);
            await Slices.Breath;
            for (int i = 0; i < m.Length; i++) if (m[i].vertexCount > 0) MeshKit.Child(g, "Growth", Press(m[i], 14.2f), paint[i], Vector3.zero, Vector3.zero);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Drop

        static readonly Color[] Deep = { new Color(0.33f, 0.1f, 0.12f), new Color(0.27f, 0.17f, 0.11f), new Color(0.2f, 0.11f, 0.24f), new Color(0.3f, 0.25f, 0.16f), new Color(0.1f, 0.19f, 0.23f) };

        /// <summary>How far to the left the wall stands at this height: bulge over bulge, every one undercut.</summary>
        static float Face(float y, float z)
        {
            float u = Round(z), saw = Mathf.Repeat(y * 0.062f + 0.18f * Mathf.Sin(u + 1f), 1f);
            return -(16.4f + 6.2f * Mathf.Pow(1f - saw, 1.6f) + 1.5f * (1f + Mathf.Sin(u * 2f + y * 0.09f)) + 0.6f * (1f + Mathf.Sin(u * 7f + y * 0.4f)) + 0.0032f * Mathf.Max(0f, y) * y);
        }

        async void Drop()
        {
            Material[] rock = Run(5, 0.34f, 1f, Surface.Rock, 13f, t => t.Rock), paint = Paints(Deep, 1f, 0.26f);
            const int n = 34;
            Sweep("Wall", Half, 26, z => { var p = new Vector2[n]; for (int i = 0; i < n; i++) { float y = -84f + 4.4f * i; p[i] = new Vector2(Face(y, z), y); } return p; }, rock,
                (r, e) => { float y = -84f + 4.4f * e; return Mathf.Clamp((int)(1f + 3.6f * Mathf.InverseLerp(-70f, 50f, y) + 1.4f * (Hash(e, 80) - 0.5f)), 0, 4); }, -1f);

            var grown = new Mesh[4][];
            for (int k = 0; k < grown.Length; k++)
            {
                await Slices.Breath;
                var c = new Reef.Colony();
                for (int i = 0; i < 12; i++)
                {
                    float y = Mathf.Lerp(-44f, 46f, (i + Hash(i, k + 90)) / 12f), z = 15f * (Hash(i, k + 91) - 0.5f);
                    Vector3 at = new Vector3(Face(y, 0f) - 0.6f, y, z);
                    float free = new Vector2(at.x, at.y).magnitude - Room;
                    if (Mathf.Abs(y) > 13f) Reef.Fan(c, at, new Vector3(1f, y > 0f ? 0.35f : -0.15f, -0.2f).normalized, Mathf.Clamp(free + 5f, 6f, 15f), i % 3 == 0 ? 2 : 0);
                    else Reef.Tubes(c, at, new Vector3(0.7f, 0.8f, 0f).normalized, Mathf.Clamp(free + 1f, 2.6f, 6f), i % 2 == 0 ? 3 : 4);
                }
                // Shelves one above another where the light still reaches, each a plate grown out from the rock.
                for (int i = 0; i < 5; i++)
                {
                    float y = 17f + 5.4f * i + 2f * Hash(i, k + 94), w = 7f + 4f * Hash(i, k + 95), z = 9f * (Hash(i, k + 96) - 0.5f);
                    c.Hue[1 + i % 2].Lathe(new[] { new Vector2(0f, -1.9f), new Vector2(w * 0.55f, -1f), new Vector2(w, 0.2f), new Vector2(w * 0.95f, 0.65f), new Vector2(w * 0.5f, 0.2f), new Vector2(0f, 0f) }, 15, new Vector3(Face(y, 0f) + w * 0.42f, y, z), Quaternion.Euler(8f * (Hash(i, k + 97) - 0.5f), 40f * i, -9f));
                }
                // Whips let down over the deep, curling at the ends.
                for (int i = 0; i < 7; i++)
                {
                    float y = -17f - 5f * i * Hash(i, k + 98) - i, z = 14f * (Hash(i, k + 99) - 0.5f), len = 9f + 9f * Hash(i, k + 100);
                    var p = new Vector3[7];
                    var r = new float[7];
                    for (int q = 0; q < 7; q++) { float u = q / 6f; p[q] = new Vector3(Face(y, 0f) + len * u, y - 5f * Mathf.Sin(u * 2.4f) + 3.4f * u * u * u, z + 1.6f * Mathf.Sin(u * 5f + i)); r[q] = 0.24f * (1f - u); }
                    c.Hue[3].Tube(p, r, 5);
                }
                grown[k] = c.Done("wall growth", true);
            }
            await Slices.Breath;
            for (int i = 0; i < 13; i++) Set("Wall Growth", grown[i * 3 % 4], paint, (i + 0.4f) * Span / 13f);

            // Cargo off the ship above, lodged where the wall caught it.
            Material[] box = { Solid(t => new Color(0.4f, 0.2f, 0.14f), 0.08f, Surface.Plate, 5f), Solid(t => new Color(0.2f, 0.3f, 0.34f), 0.08f, Surface.Plate, 5f) };
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                var s = new Sculpt();
                Quaternion q = Quaternion.Euler(-24f + 14f * i, 30f + 50f * i, 12f * (i - 1.5f));
                Vector3 at = new Vector3(-15.5f - i % 2, -14.5f - 3f * (i % 3), 0f);
                s.Box(at, new Vector3(3f, 3.2f, 9f), q);
                for (int k = 0; k < 8; k++) s.Box(at + q * new Vector3(0f, 0f, -3.9f + 1.11f * k), new Vector3(3.24f, 3.44f, 0.3f), q);
                for (int k = -1; k <= 1; k += 2) s.Box(at + q * new Vector3(k * 0.8f, 0f, -4.6f), new Vector3(1.3f, 2.8f, 0.24f), q);
                Set("Cargo", Cast("cargo", false, s), new[] { box[i % 2] }, (i + 0.8f) * Span / 4f);
            }

            // Out in the blue on the other hand: the feet of other reefs, one behind another.
            Material[] far = Run(3, 0.3f, 0.62f, Surface.Rock, 20f, t => Color.Lerp(t.Rock, t.Fog, 0.4f));
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                const int rings = 11;
                var p = new Vector3[rings];
                var r = new float[rings];
                float top = 6f + 34f * Hash(i, 110), wide = 8f + 7f * Hash(i, 111);
                for (int k = 0; k < rings; k++) { float u = k / (rings - 1f); p[k] = new Vector3(4f * Mathf.Sin(u * 5f + i), Mathf.Lerp(-95f, top, u), 0f); r[k] = wide * (1.5f - 0.8f * u) * (0.86f + 0.3f * Hash(k, i + 112)) * (k == rings - 1 ? 0.5f : 1f); }
                Transform t = Node("Buttress", Vector3.zero);
                Mesh m = new Sculpt().Tube(p, r, 11).Done("buttress");
                Smooth(m);
                Part(t, "Buttress", m, far[i % 3], Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 58f + 44f * Hash(i, 113), 0f, Back + (i + 0.5f) * Span / 9f);
            }
            Fishes(4, new Vector3(30f, 6f, 0f), new Vector3(11f, 9f, 12f), 54, 0.9f, t => Color.Lerp(t.Accent, Color.white, 0.2f) * 0.55f);
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Card(true, i, new Vector3(6f + 40f * Hash(i, 120), 22f, (i + 0.5f) * Span / 9f), new Vector3(0f, 0f, -24f), new Vector2(8f + 9f * Hash(i, 121), 80f), 0.1f, t => t.Accent, 0.4f);
        }

        /// <summary>The landmark: the ship that dropped the cargo, bow down in the face of the wall.</summary>
        Transform Wedged()
        {
            Transform end = Node("Wedged Ship", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Accent, new Color(0.5f, 0.42f, 0.4f), 0.4f), 0.7f);
            Material port = Distant(t => new Color(1f, 0.72f, 0.4f) * 0.9f);
            Vector3 sun = new Vector3(0.6f, 0.75f, -0.4f);
            // The cliff, in the courses it broke along.
            var cliff = new Sculpt();
            for (int i = 0; i < 42; i++) { float y = -58f + 3f * i, x = -36f - 9f * Mathf.Abs(Mathf.Sin(y * 0.09f)) + 7f * (Hash(i, 130) - 0.5f) - 0.004f * y * y; cliff.Lump(new Vector3(x - 14f, y, 2f), new Vector3(24f + 5f * Hash(i, 131), 4.4f, 7f), Quaternion.Euler(0f, 0f, 7f * (Hash(i, 132) - 0.5f)), 0.12f, 12, 6); }
            Relief(end, cliff.Done("cliff"), tone, sun, 0.24f);
            Quaternion q = Quaternion.LookRotation(new Vector3(-0.74f, -0.62f, 0.26f), new Vector3(-0.45f, 0.62f, -0.65f));
            Sculpt[] ship = Freighter(false);
            for (int i = 0; i < 3; i++)
            {
                Mesh m = Moved(ship[i].Done("wedged"), new Vector3(-8f, 4f, -3f), q, 0.86f);
                if (i < 2) Relief(end, m, tone, sun, i == 0 ? 0.04f : 0.1f); else MeshKit.Child(end, "Ports", m, port, Vector3.zero, Vector3.zero);
            }
            Before(end).Glow(new Vector3(26f, 40f, 9f), new Vector3(130f, 120f, 1f), t => t.Accent * 0.22f);
            return end;
        }

        // ---------------------------------------------------------------- in under the wall

        async void Undershelf()
        {
            Material[] rock = Run(4, 0.3f, 0.8f, Surface.Rock, 12f, t => Color.Lerp(t.Rock, new Color(0.3f, 0.3f, 0.4f), 0.4f));
            // Wide and low: a long crack at the foot of the wall.
            Transform g = Hole("The Undershelf", rock, (a, u) => 14.5f + 9f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 3f) + 1.3f * Mathf.Abs(Mathf.Sin(a * 6f + u * 2f)), a => 88f, -14f, 14f, 5f, (a, r, face) => face == 0 ? 0 : r < 24f ? 1 : r < 44f ? 2 : 3);
            // Roots of the reef over the lip of it like a fringe.
            var fringe = new Sculpt();
            for (int i = 0; i < 34; i++)
            {
                await Slices.Breath;
                float x = (i - 16.5f) * 1.5f, top = Mathf.Sqrt(Mathf.Max(0f, 22f * 22f - x * x * 0.55f)), low = Mathf.Max(Mathf.Sqrt(Mathf.Max(0f, 15f * 15f - x * x)), top - 2f - 5f * Hash(i, 140));
                fringe.Tube(new[] { new Vector3(x, top + 1f, -14.5f), new Vector3(x + 0.3f, (top + low) * 0.5f, -16.4f), new Vector3(x, low, -15.6f) }, new[] { 0.6f, 0.36f, 0f }, 5);
            }
            On(g, rock[2], fringe);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Brood Hall

        async void BroodHall()
        {
            Material[] rock = Run(5, 0.34f, 1f, Surface.Rock, 12f, t => t.Rock);
            const int n = 33;
            bool Open(int e, float z) { float a = (e + 0.5f) / (n - 1f) * 360f; return z > Half * 0.2f && z < Half * 0.36f && a > 24f && a < 58f || z > Half * 0.66f && z < Half * 0.84f && a > 118f && a < 152f; }
            Sweep("Hall", Half, 30, z =>
            {
                float u = Round(z);
                var p = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    float a = i % (n - 1) * Tunnel.TwoPi / (n - 1), c = Mathf.Cos(a), s = Mathf.Sin(a);
                    // Bubble by bubble, as the coral grew and the water ate it: broad, low, with a floor nearly flat.
                    float cell = 2.8f * Mathf.Abs(Mathf.Sin(a * 3f + Mathf.Sin(u * 2f)) * Mathf.Sin(u * 4f + a * 2f));
                    p[i] = new Vector2(c * (31f + 3f * Mathf.Sin(u * 2f + 1f) + cell), s * (s > 0f ? 18f + 2f * Mathf.Sin(u) + cell : 19.4f + 0.4f * cell));
                    if (p[i].magnitude < 14.6f) p[i] = p[i].normalized * 14.6f;
                }
                return p;
            }, rock, (r, e) => { float up = Mathf.Sin((e + 0.5f) / (n - 1f) * Tunnel.TwoPi); return Open(e, (r + 0.5f) * Half / 30f) ? -1 : Mathf.Clamp(Mathf.RoundToInt(2.2f - 1.4f * up + 1.5f * (Hash(e, 150) - 0.5f)), 0, 4); }, 1f);
            // What is seen through the holes in its sides: water with the last of the day in it.
            var water = new Material[12];
            for (int i = 0; i < water.Length; i++) { Color c = Color.Lerp(new Color(0.02f, 0.085f, 0.15f), new Color(0.2f, 0.5f, 0.6f), Mathf.Pow(i / (water.Length - 1f), 1.6f)); water[i] = Shine(t => c); }
            await Slices.Breath;
            Loft("Outside", Half, 12, r =>
            {
                var p = new Vector2[49];
                for (int i = 0; i < 49; i++) { float a = Mathf.Lerp(6f, 174f, i / 48f) * Mathf.Deg2Rad; p[i] = new Vector2(Mathf.Cos(a) * 47f, Mathf.Sin(a) * 40f); }
                return p;
            }, water, (r, e) => Mathf.Clamp((int)(Mathf.Sin(Mathf.Lerp(6f, 174f, (e + 0.5f) / 48f) * Mathf.Deg2Rad) * 13f - 1.5f), 0, 11), 1f);
            await Slices.Breath;
            // Broken shelf all round each hole, so that it was torn open and not cut.
            Transform rim = Node("Torn Rim", Vector3.zero);
            for (int h = 0; h < 2; h++)
                for (int i = 0; i < 22; i++)
                {
                    float q = i / 22f * 4f, along = q < 1f ? q : q < 2f ? 1f : q < 3f ? 3f - q : 0f, over = q < 1f ? 0f : q < 2f ? q - 1f : q < 3f ? 1f : 4f - q;
                    float ang = (h == 0 ? Mathf.Lerp(24f, 58f, over) : Mathf.Lerp(118f, 152f, over)) * Mathf.Deg2Rad, z = Half * (h == 0 ? Mathf.Lerp(0.2f, 0.36f, along) : Mathf.Lerp(0.66f, 0.84f, along)), size = 2.1f + 1.7f * Hash(i, 620 + h);
                    Part(rim, "Torn Rock", StarGyre.Stones.Mesh(1f, 1, 0.3f, i + 7 * h), rock[1 + i % 3], new Vector3(Mathf.Cos(ang) * 33.5f, Mathf.Sin(ang) * 20.5f, z), new Vector3(50f * i, 80f * i, 30f * i), new Vector3(size, size, size * 1.4f));
                }
            Strew(rim, Half);
            await Slices.Breath;
            for (int c = 0; c < 2; c++) for (int k = 0; k < 2; k++)
                {
                    float side = k == 0 ? 1f : -1f, z = (c + (k == 0 ? 0.28f : 0.75f)) * Half;
                    Card(true, k, new Vector3(side * 19f, 5f, z), new Vector3(0f, 0f, side * -52f), new Vector2(15f, 46f), 0.3f, t => new Color(0.3f, 0.72f, 0.95f), 0.4f);
                }

            // Brain coral grown together in heaps, rooted in the walls and the floor, eggs lying in every fold.
            Material[] skin = { Solid(t => new Color(0.23f, 0.14f, 0.15f), 0.12f, Surface.Hide, 5f), Solid(t => new Color(0.17f, 0.15f, 0.18f), 0.12f, Surface.Hide, 5f), Solid(t => new Color(0.24f, 0.18f, 0.13f), 0.12f, Surface.Hide, 5f) };
            Material egg = Shine(t => t.Accent * 1.35f), pearl = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.85f, 0.6f), 0.7f) * 0.9f);
            Mesh[] ball = { Brain(5, 3), Brain(6, 3), Brain(7, 3) };
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Brain Coral", Vector3.zero);
                Sculpt a = new Sculpt(), b = new Sculpt();
                for (int k = 0; k < 4; k++)
                {
                    float big = (k == 0 ? 5.6f : 3f) + 2.2f * Hash(i, k + 160), ang = (k == 0 ? -34f : k == 1 ? -8f : k == 2 ? -58f : -20f) + 12f * Hash(i, k + 164);
                    Vector3 d = new Vector3(side * Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0f), at = d * Mathf.Max(Room + 0.5f + big, 1f / new Vector2(d.x / 31f, d.y / 19.6f).magnitude - big * 0.45f) + Vector3.forward * (3.4f * (k - 1.5f));
                    Part(t, "Brain Coral", ball[(i + k) % 3], skin[(i * 2 + k) % 3], at, new Vector3(20f * k, 80f * i + 50f * k, 0f), new Vector3(big * 1.15f, big, big * 1.3f));
                    // A clutch on the side turned to the light, thickest in the middle.
                    Vector3 up = (Vector3.up - d * 0.4f + Vector3.back * 0.6f).normalized, x = Vector3.Cross(up, Vector3.right).normalized, y = Vector3.Cross(up, x);
                    for (int e = 0; e < 22; e++)
                    {
                        float q = e * 2.399f, r = 0.055f * Mathf.Sqrt(e + 0.3f) * (1f + 0.8f * Hash(e, i + k));
                        (e % 3 == 0 ? b : a).Lump(at + (up + (x * Mathf.Cos(q) + y * Mathf.Sin(q)) * r).normalized * big * 0.86f, Vector3.one * (0.2f - 0.005f * e), Quaternion.identity, 0f, 6, 4);
                    }
                }
                Mesh[] eggs = Cast("eggs", false, a, b);
                Part(t, "Eggs", eggs[0], egg, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Eggs", eggs[1], pearl, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + (i + 0.4f * Hash(i, 170)) * Span / 18f);
            }

            // Strings of spawn hanging from the roof, each bead on a thread; the floor thick with bleached staghorn.
            var hung = new Mesh[3][];
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                Sculpt thread = new Sculpt(), bead = new Sculpt();
                for (int i = 0; i < 11; i++)
                {
                    float x = 38f * (Hash(i, k + 180) - 0.5f), low = Mathf.Max(Mathf.Sqrt(Mathf.Max(0f, 14.6f * 14.6f - x * x)), 2f + 9f * Hash(i, k + 181)), z = 12f * (Hash(i, k + 182) - 0.5f);
                    if (low > 16.5f) continue;
                    thread.Tube(new[] { new Vector3(x, 21f, z), new Vector3(x + 0.3f, (21f + low) * 0.5f, z), new Vector3(x, low, z) }, new[] { 0.09f, 0.07f, 0.05f }, 4);
                    for (float y = low; y < 19f; y += 0.85f) bead.Lump(new Vector3(x + 0.24f * Mathf.Sin(y), y, z), Vector3.one * (0.13f + 0.1f * Hash(i, (int)(y * 9f))), Quaternion.identity, 0f, 5, 3);
                }
                hung[k] = Cast("spawn strings", false, thread, bead);
            }
            Material pale = Solid(t => new Color(0.46f, 0.42f, 0.44f), 0.22f);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Set("Spawn Strings", hung[i % 3], new[] { pale, pearl }, (i + 0.6f) * Span / 12f, 0f, i % 2 == 0);
            var bone = new Mesh[3][];
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                var c = new Reef.Colony();
                for (int i = 0; i < 5; i++) { float x = -11f + 5.5f * i; Reef.Staghorn(c, new Vector3(x, -20f, 7f * (Hash(i, k + 190) - 0.5f)), Vector3.up, 4.5f + 2.5f * Hash(i, k + 191), 0); }
                bone[k] = c.Done("bleached coral", true);
            }
            Material[] dead = { pale, pale, pale, pale, pale, pale, pearl };
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Set("Bleached Coral", bone[i % 3], dead, (i + 0.1f) * Span / 12f, 0f, i % 2 == 1);
        }

        /// <summary>The landmark: the mound everything here came from, brain on brain, its clutches alight under a hole in the roof.</summary>
        Transform Mound()
        {
            Transform end = Node("Brood Mound", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Rock, new Color(0.45f, 0.62f, 0.8f), 0.5f) * 0.75f, 0.7f);
            Material egg = Distant(t => Rose * 1.25f), pearl = Distant(t => new Color(1f, 0.74f, 0.5f));
            Vector3 light = new Vector3(0.1f, 1f, -0.5f);
            // The wall of the hall behind it, cell on cell, darker away from the light.
            var wall = new Sculpt();
            for (int i = 0; i < 90; i++) { float a = i * 2.399f, r = 26f + 5.4f * Mathf.Sqrt(i); wall.Lump(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 7f - 0.05f * r), new Vector3(7.5f, 6.5f, 4f), Quaternion.Euler(0f, 0f, i * 31f), 0.14f, 9, 6); }
            Relief(end, wall.Done("hall end"), tone, light, 0.42f);
            Sculpt clutch = new Sculpt(), clutch2 = new Sculpt();
            for (int i = 0; i < 17; i++)
            {
                int row = i < 7 ? 0 : i < 12 ? 1 : i < 15 ? 2 : 3, n = row == 0 ? 7 : row == 1 ? 5 : row == 2 ? 3 : 2, k = i - (row == 0 ? 0 : row == 1 ? 7 : row == 2 ? 12 : 15);
                float big = 6.4f - 0.7f * row + 5f * Hash(i, 200) * Hash(i, 203);
                Vector3 at = new Vector3((k - (n - 1) * 0.5f) * 9.4f + 5f * (Hash(i, 201) - 0.5f), -25f + 7.4f * row + 3f * Hash(i, 202), -3f + 1.4f * row);
                Mesh m = Object.Instantiate(Brain(i % 4 + 1, 3));
                Vector3[] v = m.vertices;
                Quaternion q = Quaternion.Euler(30f * i, 77f * i, 0f);
                for (int j = 0; j < v.Length; j++) v[j] = at + q * v[j] * big;
                m.vertices = v;
                Relief(end, m, tone, light, 0.3f - 0.06f * row);
                for (int e = 0; e < 34; e++) { float a = e * 2.399f, r = 0.075f * Mathf.Sqrt(e); (e % 4 == 0 ? clutch2 : clutch).Lump(at + new Vector3(0.7f * (Hash(i, 204) - 0.5f) + Mathf.Cos(a) * r * 1.7f, 0.55f + Mathf.Sin(a) * r * 0.5f, -0.86f + 0.3f * r) * big, Vector3.one * (0.3f - 0.006f * e), Quaternion.identity, 0f, 5, 3); }
            }
            MeshKit.Child(end, "Clutches", clutch.Done("clutches"), egg, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Clutches", clutch2.Done("clutches"), pearl, Vector3.zero, Vector3.zero);
            Veil v0 = Before(end);
            v0.Glow(new Vector3(2f, 22f, -8f), new Vector3(30f, 84f, 1f), t => new Color(0.55f, 0.8f, 1f) * 0.34f);
            v0.Glow(new Vector3(0f, -10f, -10f), new Vector3(74f, 40f, 1f), t => t.Accent * 0.13f);
            return end;
        }
    }
}
