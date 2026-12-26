using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 3, Shard Drift (RSG-T278): down a river of broken asteroid to what had made its home at the end of it. The River, in
    /// the last of the sun, shards by the thousand sliding under and over the lane; through a cleft to the Jam, where the great
    /// slabs have run aground on one another and bared the green in them; and by a hole that was not cut by any tool to the Nest,
    /// rock eaten through and through, and the longest skin it shed still wound about the lane.
    /// The stage's own rocks and half walls come down the lane itself: nothing of this stands nearer than 14.
    /// </summary>
    public sealed class ShardDrift : StagePlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<ShardDrift>(3);

        static readonly Color Green = new Color(0.42f, 0.9f, 0.4f), Bone = new Color(0.66f, 0.57f, 0.47f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The River", Build = River, Up = 0f,
                Look = t => { t.Rock = new Color(0.56f, 0.42f, 0.3f); t.Fog = new Color(0.15f, 0.092f, 0.052f); t.Background = new Color(0.044f, 0.026f, 0.02f); t.FogStart = 45f; t.FogEnd = 185f; },
                Air = new Surrounds.Place { Banks = 28, Thick = 0.22f, Size = 46f, Tint = 0.05f, Pale = 0.15f }
            },
            new District
            {
                Name = "The Jam", From = 0.3f, Gate = Cleft, Build = Jam, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.43f, 0.44f, 0.38f);
                    t.Fog = new Color(0.058f, 0.105f, 0.076f);
                    t.Background = new Color(0.016f, 0.03f, 0.024f);
                    t.FogStart = 30f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 28f, Tint = 0.1f }
            },
            new District
            {
                Name = "The Nest", From = 0.63f, Gate = Borehole, Build = Nest, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.43f, 0.35f, 0.38f);
                    t.Fog = new Color(0.1f, 0.066f, 0.092f);
                    t.Background = new Color(0.03f, 0.019f, 0.03f);
                    t.FogStart = 36f; t.FogEnd = 170f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 32f, Tint = 0.04f }
            }
        };

        Material Ground(float how, float tile) => Solid(t => t.Rock * how, 0.09f, Surface.Rock, tile);
        Material Fresh(float how, float tile) => Solid(t => Color.Lerp(t.Rock, new Color(0.78f, 0.7f, 0.56f), 0.35f) * how, 0.09f, Surface.Sand, tile);

        /// <summary>A splinter of rock, 1 from the middle to either end: a few long faces and two broken ends. thin is how slight it is.</summary>
        static Mesh Shard(int seed, float thin) => MeshKit.Keep($"shard{seed}/{thin}", () =>
        {
            const int sides = 7, levels = 5;
            var kit = new MeshKit();
            var p = new Vector3[levels, sides];
            for (int l = 0; l < levels; l++)
            {
                float y = l / (levels - 1f) * 2f - 1f, r = thin * (l == 0 || l == levels - 1 ? 0.34f : 1f - 0.24f * Hash(l, seed + 1)), lean = 0.35f * thin * (Hash(l, seed + 2) - 0.5f);
                for (int i = 0; i < sides; i++)
                {
                    float a = (i + 0.7f * Hash(i, seed + 3)) * Tunnel.TwoPi / sides, d = r * (0.72f + 0.42f * Hash(i, seed + 4));
                    p[l, i] = new Vector3(Mathf.Cos(a) * d + lean, y * (0.86f + 0.14f * Hash(i * 3 + l, seed + 5)), Mathf.Sin(a) * d * 0.72f - lean);
                }
            }
            for (int l = 0; l + 1 < levels; l++)
                for (int i = 0; i < sides; i++)
                {
                    int n = (i + 1) % sides;
                    kit.TriFrom(p[l, i], p[l, n], p[l + 1, n], Vector3.zero);
                    kit.TriFrom(p[l, i], p[l + 1, n], p[l + 1, i], Vector3.zero);
                }
            for (int i = 1; i + 1 < sides; i++) { kit.TriFrom(p[0, 0], p[0, i], p[0, i + 1], Vector3.zero); kit.TriFrom(p[levels - 1, 0], p[levels - 1, i], p[levels - 1, i + 1], Vector3.zero); }
            return kit.Build("shard");
        });

        // ---------------------------------------------------------------- the River

        async void River()
        {
            Material[] rock = { Ground(0.5f, 9f), Ground(0.66f, 7f), Fresh(0.72f, 6f) };
            // Rafts of it: a few dozen splinters going down together, all lying nearly along the stream. Four rafts, used over and over.
            const int kinds = 4;
            var raft = new MeshRenderer[kinds][];
            for (int k = 0; k < kinds; k++)
            {
                await Slices.Breath;
                Transform t = Node("Raft", Vector3.zero);
                for (int i = 0; i < 30; i++)
                {
                    float size = 0.5f + 3.4f * Mathf.Pow(Hash(i, k + 10), 2.6f);
                    Part(t, "Shard", Shard(i % 8, i % 3 == 0 ? 0.3f : 0.5f), rock[i % 3], new Vector3((Hash(i, k + 14) - 0.5f) * 44f, (Hash(i, k + 18) - 0.5f) * 11f, (Hash(i, k + 22) - 0.5f) * 15f),
                        new Vector3(90f + 50f * (Hash(i, k + 26) - 0.5f), 60f * (Hash(i, k + 30) - 0.5f), 360f * Hash(i, k + 34)), Vector3.one * size);
                }
                Weld(t);
                raft[k] = t.GetComponentsInChildren<MeshRenderer>();
                Stand(t, 0f, -26f, Back + (k + 0.5f) * Span / 18f);
            }
            await Slices.Breath;
            void Raft(int k, float x, float y, float z, float roll)
            {
                Transform t = Node("Raft", Vector3.zero), r = Joint(t, Vector3.zero);
                r.localRotation = Quaternion.Euler(0f, 0f, roll);
                foreach (MeshRenderer m in raft[k]) Part(r, "Raft", m.GetComponent<MeshFilter>().sharedMesh, m.sharedMaterial, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, x, y, z);
            }
            // The river runs under the lane in two channels, and a thinner arm of it goes over.
            await Slices.Breath;
            for (int i = 4; i < 18; i++) Raft(i % kinds, 7f * Mathf.Sin(i * 1.1f), -26f, Back + (i + 0.5f) * Span / 18f, i % 2 * 180f);
            await Slices.Breath;
            for (int i = 0; i < 14; i++) for (int s = -1; s <= 1; s += 2) Raft((i + s + 1) % kinds, s * (44f + 7f * Mathf.Sin(i * 0.9f + s)), -15f + 4f * Mathf.Sin(i * 1.7f), Back + (i + 0.3f) * Span / 14f, s * 24f + i % 2 * 180f);
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Raft((i * 3 + 1) % kinds, 20f * Mathf.Sin(i * 1.4f), 33f + 4f * Mathf.Sin(i * 2.1f), Back + (i + 0.6f) * Span / 9f, i % 2 * 180f);
            // The great ones ride in the midst of it, long side to the stream.
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, size = 9f + 10f * Hash(i, 40);
                Transform t = Node("Slab", Vector3.zero);
                Part(t, "Slab", Crag(i % 5 + 120, 3, 10, 2), rock[i % 2], Vector3.zero, new Vector3(0f, 50f * i, 0f), new Vector3(size, size * 0.5f, size));
                for (int k = 0; k < 3; k++) Part(t, "Splinter", Shard((i + k) % 8, 0.5f), rock[(i + k) % 3], new Vector3((k - 1f) * size * 0.6f, size * (0.36f + 0.1f * k), 0f), new Vector3(30f * k, 70f * i, 60f + 30f * k), Vector3.one * size * 0.36f);
                t.localRotation = Quaternion.Euler(16f * (Hash(i, 41) - 0.5f), 0f, s * 14f + 20f * (Hash(i, 42) - 0.5f));
                float y = i % 4 < 2 ? -33f - 6f * Hash(i, 43) : 8f + 22f * Hash(i, 44);
                Stream(t, new Vector3(s * (22f + size * 1.15f + 22f * Hash(i, 45)), y, Back + (i + 0.5f) * Span / 16f), new Vector3(0f, 1.2f * s, 0.8f));
            }
            for (int i = 0; i < 34; i++)
            {
                await Slices.Breath;
                float size = 0.4f + 1.5f * Hash(i, 46) * Hash(i, 47), a = Hash(i, 48) * Tunnel.TwoPi;
                Tumble("Chip", Shard(i % 8, 0.5f), rock[i % 3], Around(a, 15f + size + 12f * Hash(i, 49), Back + (i + 0.5f) * Span / 34f), Vector3.one * size, i, 22f);
            }
        }

        // ---------------------------------------------------------------- the cleft

        /// <summary>Two halves of a rock that met here, and the crack between them: splinters stand all round it, points outward.</summary>
        async void Cleft()
        {
            Transform g = Node("Cleft", Vector3.zero);
            Material[] rock = { Ground(0.36f, 13f), Ground(0.52f, 10f), Fresh(0.6f, 8f) };
            float Out(float a) => 66f + 11f * Mathf.Sin(a * 2f + 0.6f) + 7f * Mathf.Sin(a * 5f + 2f) + 6f * Hash(Mathf.RoundToInt(a * 9f), 70);
            // Taller than it is wide, leaning a little.
            float In(float a, float u) => 14.8f + 7f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a - 0.25f)), 3f) + 2.2f * Hash(Mathf.RoundToInt(a * 7f), 71 + (int)(u * 2.9f));
            await Slices.Breath;
            Mesh[] m = Bore(In, Out, 0f, 19f, 60, 6f, 3, (a, r, face) => face == 0 ? (Hash(Mathf.RoundToInt(a * 6f), 74) > 0.6f ? 2 : 1) : r < 24f ? 1 : Hash(Mathf.RoundToInt(a * 5f), (int)(r / 9f) + 75) > 0.55f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (m[i] != null) Part(g, "Cleft", m[i], rock[i], Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Edge", Builder.Rim(Out, -6f, 25f, 60), rock[0], Vector3.zero, Vector3.zero, Vector3.one);
            Transform teeth = Joint(g, Vector3.zero);
            for (int i = 0; i < 30; i++)
            {
                await Slices.Breath;
                float a = (i + 0.6f * Hash(i, 80)) * Tunnel.TwoPi / 30f, size = 6f + 8f * Hash(i, 81), r = 21f + 7f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a - 0.25f)), 3f) + size + 6f * Hash(i, 82);
                Part(teeth, "Tooth", Shard(i % 8, 0.5f), rock[i % 3], Around(a, r, -4f - 3f * Hash(i, 83)), new Vector3(26f * (Hash(i, 84) - 0.7f), 0f, a * Mathf.Rad2Deg - 90f + 24f * (Hash(i, 85) - 0.5f)), Vector3.one * size);
            }
            await Slices.Breath;
            Weld(teeth);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Jam

        async void Jam()
        {
            Material[] rock = { Ground(0.42f, 12f), Ground(0.56f, 9f), Fresh(0.5f, 8f) };
            Material gem = Solid(t => Color.Lerp(t.Rock, Green, 0.62f) * 0.62f, 0.34f, Surface.Ice, 4f);
            // Slabs stood up against each other on both hands, in two ranks; each has something wedged at its foot.
            const int ranks = 11;
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < ranks; i++)
                    {
                        int id = i + row * ranks + (s > 0 ? 40 : 0);
                        float wide = 9f + 5f * Hash(id, 90), high = 20f + 13f * Hash(id, 91) + row * 9f, x = s * (24f + wide * 0.5f + row * 21f + 5f * Hash(id, 92));
                        Transform t = Node("Stranded Slab", Vector3.zero);
                        Part(t, "Slab", Crag(id % 6 + 124, 3, 11, 1), rock[id % 3], new Vector3(0f, -6f + 12f * Hash(id, 93), 0f), new Vector3(16f * (Hash(id, 94) - 0.5f), 90f * (id % 4) + 20f * Hash(id, 95), s * (5f + 16f * Hash(id, 96))), new Vector3(wide, high, wide * 0.8f));
                        if (row == 0)
                        {
                            for (int k = 0; k < 3; k++) Part(t, "Wedge", Shard((id + k) % 8, 0.5f), rock[(id + k) % 3], new Vector3(-s * (wide * 0.2f), -20f + k * 15f, 9f - k * 4f), new Vector3(40f * k, 30f * id, s * (50f + 25f * k)), Vector3.one * (4f + 4f * Hash(id, k + 97)));
                            // Where they ground together the inside shows: green glass in the rock.
                            if (i % 2 == 0) Gems(t, new Vector3(-s * wide * 0.72f, -12f + 26f * Hash(id, 100), -2f), Quaternion.Euler(0f, 0f, s * 90f), 2.6f, gem, id);
                        }
                        Stand(t, x, 0f, Back + (i + 0.5f * row + 0.3f * (s + 1)) * Span / ranks);
                    }
            // Fallen across, high up; and the bed of it below.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float long_ = 30f + 12f * Hash(i, 101);
                Transform t = Node("Fallen Slab", Vector3.zero);
                Part(t, "Slab", Shard(i % 8, 0.3f), rock[i % 3], Vector3.zero, new Vector3(0f, 60f * i, 90f + 34f * (Hash(i, 102) - 0.5f)), new Vector3(long_, long_, long_));
                Stand(t, 14f * (Hash(i, 103) - 0.5f), 36f + 9f * Hash(i, 104), Back + (i + 0.5f) * Span / 9f);
            }
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float size = 6f + 9f * Hash(i, 105);
                Transform t = Node("Bed", Vector3.zero);
                Part(t, "Slab", i % 3 == 0 ? Crag(i % 6 + 124, 3, 11, 1) : Shard(i % 8, 0.5f), rock[i % 3], Vector3.zero, new Vector3(70f + 40f * Hash(i, 106), 50f * i, 30f * Hash(i, 107)), Vector3.one * size);
                if (i % 5 == 0) Gems(t, new Vector3(0f, size * 0.5f, 0f), Quaternion.identity, 2.2f, gem, i);
                Stand(t, 46f * (Hash(i, 108) - 0.5f), -18f - size - 5f * Hash(i, 109), Back + (i + 0.5f) * Span / 26f);
            }
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float size = 0.3f + 0.9f * Hash(i, 110);
                Tumble("Crumb", Shard(i % 8, 0.5f), rock[i % 3], Around(Hash(i, 111) * Tunnel.TwoPi, 14.6f + size + 4f * Hash(i, 112), Back + (i + 0.5f) * Span / 18f), Vector3.one * size, i, 30f);
            }
        }

        /// <summary>A spray of crystals out of the rock, up along lie's y.</summary>
        static void Gems(Transform on, Vector3 at, Quaternion lie, float size, Material m, int seed)
        {
            Mesh spray = MeshKit.Keep("drift gems" + seed % 3, () => new Sculpt().With(s =>
            {
                for (int i = 0; i < 11; i++)
                {
                    float a = i * 2.4f + seed % 3, lean = 0.75f * Mathf.Sqrt(i / 11f), high = 1.5f - 0.8f * i / 11f + 0.5f * Hash(i, seed % 3 + 113);
                    Vector3 way = new Vector3(Mathf.Cos(a) * lean, 1f, Mathf.Sin(a) * lean).normalized, foot = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.7f * lean);
                    float r = 0.14f + 0.14f * Hash(i, seed % 3 + 116);
                    s.Tube(new[] { foot - way * 0.3f, foot + way * high * 0.8f, foot + way * high }, new[] { r, r * 1.1f, 0f }, 6);
                }
            }).Done("drift gems"));
            Transform t = Part(on, "Gems", spray, m, at, Vector3.zero, Vector3.one * size);
            t.localRotation = lie;
        }

        // ---------------------------------------------------------------- the borehole

        /// <summary>A hole eaten through a rock: grooves run round it in a screw, the way the teeth went.</summary>
        async void Borehole()
        {
            Transform g = Node("Borehole", Vector3.zero);
            Material[] rock = { Ground(0.36f, 13f), Ground(0.5f, 9f), Fresh(0.44f, 6f) };
            float Out(float a) => 64f + 9f * Mathf.Sin(a * 3f + 1.1f) + 6f * Mathf.Sin(a * 4f) + 5f * Hash(Mathf.RoundToInt(a * 9f), 130);
            await Slices.Breath;
            Mesh[] m = Bore((a, u) => 16.6f + 1.2f * Mathf.Sin(a * 2f + 1f) + 4f * Mathf.Pow(2f * u - 1f, 4f), Out, 0f, 24f, 64, 4f, 3, (a, r, face) => face == 0 ? 2 : r < 25f ? 2 : Hash(Mathf.RoundToInt(a * 5f), (int)(r / 9f) + 131) > 0.5f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (m[i] != null) Part(g, "Bored Rock", m[i], rock[i], Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Edge", Builder.Rim(Out, -4f, 28f, 64), rock[0], Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Grooves", rock[1], s =>
            {
                for (int k = 0; k < 6; k++)
                {
                    const int bits = 22;
                    var p = new Vector3[bits];
                    var r = new float[bits];
                    for (int i = 0; i < bits; i++)
                    {
                        float u = i / (bits - 1f), a = k * Tunnel.TwoPi / 6f + u * 3.4f;
                        p[i] = Around(a, 16.9f + 1.2f * Mathf.Sin(a * 2f + 1f) + 4f * Mathf.Pow(2f * u - 1f, 4f), 24f * u);
                        r[i] = 0.35f + 0.75f * Mathf.Sin(u * Mathf.PI);
                    }
                    s.Tube(p, r, 6);
                }
                // The lip it gnawed at first, in bites.
                for (int i = 0; i < 26; i++) { float a = (i + 0.4f * Hash(i, 134)) * Tunnel.TwoPi / 26f; s.Lump(Around(a, 22.6f + 1.6f * Hash(i, 135), -0.8f), new Vector3(1.5f + Hash(i, 136), 2.4f, 1.7f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), 0.2f, 7, 5); }
            });
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Nest

        /// <summary>A length of shed skin along z, 1 across the half: hoops that overlap, split down the back, each a little off the last.</summary>
        static Mesh Husk(int seed, int hoops) => MeshKit.Keep($"drift husk{seed}/{hoops}", () => new Sculpt().With(s =>
        {
            const int sides = 14;
            for (int h = 0; h < hoops; h++)
            {
                float z = h * 0.62f, big = 1f - 0.09f * h * (1f + 0.3f * Hash(h, seed + 140)), gap = 0.5f + 0.5f * Hash(h, seed + 141);
                Vector3 off = new Vector3(0.16f * Mathf.Sin(h * 0.9f + seed), 0.12f * Mathf.Cos(h * 1.3f + seed), 0f);
                Vector3 P(int i, float r, float along) { float a = Mathf.PI * 0.5f + gap * 0.5f + (Tunnel.TwoPi - gap) * i / sides; return off + new Vector3(Mathf.Cos(a) * r * big, Mathf.Sin(a) * r * big * 0.9f, z + along); }
                for (int i = 0; i < sides; i++)
                {
                    if (Hash(i + h * 14, seed + 142) < 0.05f) continue;
                    s.Sheet(P(i, 0.86f, 0f), P(i + 1, 0.86f, 0f), P(i + 1, 1.02f, 0.42f), P(i, 1.02f, 0.42f)).Sheet(P(i, 1.02f, 0.42f), P(i + 1, 1.02f, 0.42f), P(i + 1, 0.92f, 0.74f), P(i, 0.92f, 0.74f));
                    if (i % 3 == 1) s.Beam(P(i, 0.88f, 0.02f), P(i, 1.05f, 0.44f), 0.07f);
                }
            }
        }).Done("husk"));

        /// <summary>The longest of its skins, whole: a loose coil round the lane, open at the head end, split down its back, drawn out thin at the tail.</summary>
        static Mesh GreatSkin() => MeshKit.Keep("drift great skin", () => new Sculpt().With(s =>
        {
            const int hoops = 92, sides = 14;
            Vector3 Spine(float u) { float a = 0.6f + u * 15f; return Around(a, 19.6f + 1.1f * Mathf.Sin(a * 1.7f), Mathf.Lerp(-26f, 26f, u)); }
            for (int h = 0; h < hoops; h++)
            {
                float gap = 0.35f + 0.4f * Hash(h, 180), slack = 1f + 0.08f * (Hash(h, 181) - 0.5f);
                Vector3 P(int i, float r, float along)
                {
                    float u = (h + along) / hoops, big = 4.7f * Mathf.Pow(Mathf.Max(0f, 1f - u), 0.55f) + 0.35f, b = gap * 0.5f + (Tunnel.TwoPi - gap) * i / sides;
                    Vector3 c = Spine(u), f = (Spine(u + 0.003f) - Spine(u - 0.003f)).normalized, o = new Vector3(c.x, c.y, 0f).normalized, y = Vector3.Cross(f, o).normalized;
                    return c + (o * Mathf.Cos(b) + y * Mathf.Sin(b)) * (big * r * slack);
                }
                for (int i = 0; i < sides; i++)
                {
                    if (Hash(i + h * 14, 182) < 0.03f) continue;
                    s.Sheet(P(i, 0.86f, 0f), P(i + 1, 0.86f, 0f), P(i + 1, 1.02f, 0.5f), P(i, 1.02f, 0.5f)).Sheet(P(i, 1.02f, 0.5f), P(i + 1, 1.02f, 0.5f), P(i + 1, 0.84f, 1.04f), P(i, 0.84f, 1.04f));
                    if (i % 3 == 1) s.Beam(P(i, 0.88f, 0.02f), P(i, 1.05f, 0.5f), 0.2f);
                }
            }
        }).Done("great skin"));

        async void Nest()
        {
            Material[] rock = { Ground(0.42f, 11f), Ground(0.56f, 8f), Fresh(0.46f, 6f) };
            Material dark = Solid(t => t.Background * 0.5f, 0f), skin = Solid(t => Color.Lerp(t.Rock, Bone, 0.6f) * 0.74f, 0.12f, Surface.Hide, 5f), egg = Solid(t => Color.Lerp(Bone, Green, 0.25f) * 0.46f, 0.22f, Surface.Hide, 2f);
            await Slices.Breath;
            Mesh lip = new Sculpt().With(s => s.Hoop(Vector3.zero, Vector3.right, Vector3.up, 1f, 0.2f, 20, 7).Hoop(new Vector3(0f, 0f, 0.14f), Vector3.right, Vector3.up, 0.8f, 0.12f, 18, 6)).Done("bore lip");
            await Slices.Breath;
            Mesh pit = new Sculpt().With(s => s.Lathe(new[] { new Vector2(0.96f, 0f), new Vector2(0.7f, 0.3f), new Vector2(0f, 0.42f) }, 18, Vector3.zero, Quaternion.Euler(90f, 0f, 0f))).Done("bore pit");
            // Boulders eaten through like cheese rind: holes on the sides you can see, with a rolled lip to each.
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, size = 8f + 9f * Hash(i, 150);
                Transform t = Node("Eaten Rock", Vector3.zero);
                Mesh crag = Crag(i % 5 + 140, 3, 3, 7);
                Quaternion lie = Quaternion.Euler(0f, 72f * i, 20f * (Hash(i, 151) - 0.5f));
                Transform r = Part(t, "Rock", crag, rock[i % 2], Vector3.zero, Vector3.zero, Vector3.one * size);
                r.localRotation = lie;
                Vector3[] skinAt = crag.vertices;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 way = new Vector3(-s * (0.9f - 0.5f * (k % 2)), 0.9f * (Hash(i, k + 152) - 0.5f) + (k - 1.5f) * 0.3f, -0.35f - 0.7f * (k % 2)).normalized, own = Quaternion.Inverse(lie) * way;
                    float reach = 0f, best = 0f;
                    for (int v = 0; v < skinAt.Length; v += 2) { float d = Vector3.Dot(skinAt[v], own); float near = d / skinAt[v].magnitude; if (near > best) { best = near; reach = d; } }
                    float wide = size * (0.13f + 0.13f * Hash(i, k + 156));
                    Transform h = Joint(t, way * (reach * size));
                    h.localRotation = Quaternion.LookRotation(-way);
                    h.localScale = Vector3.one * wide;
                    Part(h, "Lip", lip, rock[2], Vector3.zero, Vector3.zero, Vector3.one);
                    Part(h, "Pit", pit, dark, new Vector3(0f, 0f, -0.06f), Vector3.zero, Vector3.one);
                }
                Weld(t);
                float a = (i % 2 == 0 ? Mathf.PI : 0f) + 2.1f * (Hash(i, 160) - 0.5f);
                Stand(t, Mathf.Cos(a) * (23f + size + 16f * Hash(i, 161)), Mathf.Sin(a) * (24f + size), Back + (i + 0.5f) * Span / 20f);
            }
            // Under and over, ledges of the same rock with skins caught on them, and here and there a clutch.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float up = i % 3 == 2 ? 1f : -1f, size = 14f + 6f * Hash(i, 162);
                Transform t = Node("Ledge", Vector3.zero);
                Part(t, "Rock", Crag(i % 5 + 140, 3, 3, 7), rock[i % 2], Vector3.zero, new Vector3(0f, 64f * i, 0f), new Vector3(size, size * 0.42f, size));
                if (up < 0f && i % 2 == 0)
                    Put(t, "Clutch", egg, s =>
                    {
                        for (int k = 0; k < 9; k++) { float a = k * 2.4f, r = 1.35f * Mathf.Sqrt(k); s.Lump(new Vector3(Mathf.Cos(a) * r, size * 0.33f + 1.2f - 0.12f * r, Mathf.Sin(a) * r), new Vector3(0.95f, 1.5f, 0.95f), Quaternion.Euler(12f * Mathf.Sin(a), 0f, 12f * Mathf.Cos(a)), 0.05f, 9, 6); }
                    });
                else Part(t, "Skin", Husk(i % 3, 9), skin, new Vector3(-4f, -up * size * 0.5f, -6f), new Vector3(6f, 40f + 50f * i, 100f * Hash(i, 163)), Vector3.one * 2.9f);
                Stand(t, 40f * (Hash(i, 164) - 0.5f), up * (24f + size * 0.42f + 5f * Hash(i, 165)), Back + (i + 0.5f) * Span / 12f);
            }
            Transform great = Node("Great Skin", Vector3.zero);
            Part(great, "Skin", GreatSkin(), skin, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Stand(great, 0f, 0f, Back + 0.5f * Span);
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, size = 2f + 1.6f * Hash(i, 166);
                Transform t = Node("Shed Skin", Vector3.zero);
                Part(t, "Skin", Husk(i % 3, 9), skin, new Vector3(0f, 0f, -2.7f * size), Vector3.zero, Vector3.one * size);
                t.localRotation = Quaternion.Euler(50f * (Hash(i, 167) - 0.5f), 360f * Hash(i, 168), 360f * Hash(i, 169));
                float a = Hash(i, 170) * Tunnel.TwoPi;
                Stream(t, Around(a, 25f + 7f * Hash(i, 171), Back + (i + 0.5f) * Span / 8f), new Vector3(2f, 3f * s, 1f));
            }
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float size = 0.35f + 0.9f * Hash(i, 172);
                Tumble("Crumb", Crag(i % 5 + 140, 1), rock[i % 3], Around(Hash(i, 173) * Tunnel.TwoPi, 15f + size + 8f * Hash(i, 174), Back + (i + 0.5f) * Span / 22f), Vector3.one * size, i, 14f);
            }
        }
    }
}
