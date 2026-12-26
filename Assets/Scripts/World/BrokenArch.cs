using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 13, Broken Arch (RSG-T268): the longest military bridge there is, from its road down to its roots and out where it
    /// stops. The Twin Roads, two decked lattice bridges running alongside, the great arch whole ahead; through the block its
    /// cables are anchored in to the Footings, among piers mended so often that nothing in them is old; and through a dropped
    /// roadway to the Gap, where what is left of the deck hangs twisted from its cables.
    /// The fleets (WarLine) pass at 32 to 60 either side, 20 below the lane to 30 above it: only gates and landmarks stand there.
    /// Spans fall from 27 up, so nothing crosses overhead under 29.
    /// </summary>
    public sealed class BrokenArch : StagePlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<BrokenArch>(13);

        static readonly Color Flood = new Color(1f, 0.76f, 0.42f), Ember = new Color(1f, 0.4f, 0.13f), Red = new Color(1f, 0.16f, 0.08f), Rusty = new Color(0.46f, 0.2f, 0.12f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Twin Roads", Build = Roads, Mark = WholeArch, Up = 2f,
                Air = new Surrounds.Place { Banks = 40, Thick = 0.36f, Size = 40f, From = 205f, To = 335f, Tint = 0.12f }
            },
            new District
            {
                Name = "The Footings", From = 0.3f, Gate = Anchorage, Build = Footings, Mark = LeaningPier, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.45f, 0.35f, 0.31f);
                    t.Accent = Ember;
                    t.Fog = new Color(0.2f, 0.098f, 0.066f);
                    t.Background = new Color(0.066f, 0.034f, 0.034f);
                    t.FogStart = 20f; t.FogEnd = 146f;
                },
                Air = new Surrounds.Place { Banks = 50, Thick = 0.44f, Size = 26f, Tint = 0.26f }
            },
            new District
            {
                Name = "The Gap", From = 0.63f, Gate = DroppedRoad, Build = Gap, Mark = Stumps, Up = 2f,
                Look = t =>
                {
                    t.Rock = new Color(0.44f, 0.47f, 0.53f);
                    t.Accent = new Color(0.92f, 0.93f, 1f);
                    t.Fog = new Color(0.25f, 0.28f, 0.345f);
                    t.Background = new Color(0.13f, 0.155f, 0.21f);
                    t.FogStart = 44f; t.FogEnd = 190f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.32f, Size = 46f, From = 195f, To = 345f, Pale = 0.3f, Tint = 0.05f }
            }
        };

        Material Steel(float how, float rust = 0f) => Solid(t => Color.Lerp(Color.Lerp(t.Rock, new Color(0.38f, 0.39f, 0.44f), 0.45f), Rusty, rust) * how, 0.08f, Surface.Plate, 6f);
        Material Cut(float how) => Solid(t => t.Rock * how, 0.09f, Surface.Stone, 9f);

        /// <summary>A long box laid along the rail; gone says in which of the rows of half a Span it is missing.</summary>
        void Run(string name, Material m, float x0, float x1, float y0, float y1, Func<int, bool> gone = null) =>
            Loft(name, Span * 0.5f, 20, r => new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1), new Vector2(x0, y0) }, new[] { m }, (r, e) => gone != null && gone(r) ? -1 : 0, -1f);

        // ---------------------------------------------------------------- the Twin Roads

        const float Inner = 15.8f, Outer = 28.4f, Low = -9.4f, High = 7.2f;
        const int Bays = 10;

        async void Roads()
        {
            Material steel = Steel(0.62f), dark = Steel(0.36f), rust = Steel(0.6f, 0.6f), road = Finish.On(Solid(t => t.Rock * 0.3f, 0.08f, Surface.Sand, 8f), Finish.Kind.Asphalt, 0.1f, 0.8f), stone = Cut(0.55f), lamp = Shine(t => Flood * 1.9f), shield = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.33f, 0.27f), 0.6f) * 0.7f, 0.08f, Surface.Plate, 5f);
            // Four rows of the twenty make a bay. The upper road is shot through in the second bay on the right, the fourth on the left.
            for (int k = -1; k <= 1; k += 2)
            {
                await Slices.Breath;
                int hole = k > 0 ? 5 : 13;
                float a = k > 0 ? Inner : -Outer, b = k > 0 ? Outer : -Inner;
                Run("Lower Road", road, a, b, Low - 0.7f, Low);
                Run("Upper Road", road, a, b, High, High + 0.7f, r => r == hole || r == hole + 1);
                foreach (float x in new[] { a, b - 0.9f })
                {
                    Run("Chord", steel, x, x + 0.9f, Low - 2.3f, Low - 0.75f);
                    Run("Chord", steel, x, x + 0.9f, High - 1.3f, High - 0.05f, r => r == hole && x * k < 20f);
                }
            }
            Mesh frame = null, brace = null;
            await Slices.Breath;
            {
                Sculpt s = new Sculpt(), d = new Sculpt();
                const float bay = Span / Bays;
                foreach (float x in new[] { Inner + 0.45f, Outer - 0.45f })
                    for (int i = 0; i < 4; i++)
                    {
                        float z0 = (i - 2f) * bay / 4f, z1 = z0 + bay / 4f;
                        s.Beam(new Vector3(x, Low, z0), new Vector3(x, High - 1.3f, z0), i % 2 == 0 ? 0.8f : 0.5f);
                        s.Beam(new Vector3(x, i % 2 == 0 ? Low : High - 1.4f, z0), new Vector3(x, i % 2 == 0 ? High - 1.4f : Low, z1), 0.55f);
                        // Gussets where they meet.
                        s.Box(new Vector3(x, i % 2 == 0 ? Low + 0.7f : High - 2f, z0), new Vector3(1.02f, 1.5f, 1.9f));
                    }
                for (int i = 0; i < 4; i++)
                {
                    float z = (i - 1.5f) * bay / 4f;
                    d.Beam(new Vector3(Inner + 1f, Low - 1.4f, z), new Vector3(Outer - 1f, Low - 1.4f, z), 0.8f).Beam(new Vector3(Inner + 1f, High - 0.6f, z), new Vector3(Outer - 1f, High - 0.6f, z), 0.7f);
                }
                frame = s.Done("road frame"); brace = d.Done("floor beams");
            }
            // What it stands on: a stepped pier under each second bay, with a splayed pair of struts.
            await Slices.Breath;
            Mesh pier = new Sculpt().Pier(new Vector3(22f, 0f, 0f), new[] { new Vector3(-60f, 9f, 6f), new Vector3(-38f, 7.6f, 4.8f), new Vector3(-38f, 6.6f, 4f), new Vector3(-21f, 5.4f, 3.2f), new Vector3(-21f, 6.2f, 3.9f), new Vector3(-19.4f, 6.2f, 3.9f), new Vector3(-19.4f, 5f, 3f), new Vector3(-15f, 4.8f, 2.8f) }, 1.2f, Quaternion.identity).Done("road pier");
            Mesh struts = Struts();
            Mesh wall = Shields(), guns = Gun(), truck = Truck(out Mesh cover), lights = Floods();
            await Slices.Breath;
            for (int i = 0; i < Bays; i++)
                for (int k = 0; k < 2; k++)
                {
                    int at = i % 5;
                    bool shot = at == (k == 0 ? 1 : 3);
                    Transform n = Node("Road Bay", Vector3.zero), t = Joint(n, Vector3.zero);
                    t.localRotation = Quaternion.Euler(0f, k * 180f, 0f);
                    Part(t, "Frame", frame, (i + k) % 3 == 1 ? rust : steel, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(t, "Floor Beams", brace, dark, Vector3.zero, Vector3.zero, Vector3.one);
                    if (i % 2 == k) { Part(t, "Pier", pier, stone, Vector3.zero, Vector3.zero, Vector3.one); Part(t, "Struts", struts, dark, Vector3.zero, Vector3.zero, Vector3.one); }
                    Part(t, "Floods", lights, lamp, Vector3.zero, Vector3.zero, Vector3.one);
                    if (!shot) Part(t, "Shields", wall, shield, Vector3.zero, Vector3.zero, Vector3.one);
                    else Put(t, "Torn Road", rust, s =>
                    {
                        // The road let down through the hole, still held along one side by its bars.
                        s.Box(new Vector3(21.5f, 2.6f, 3.4f), new Vector3(8f, 0.6f, 9f), Quaternion.Euler(50f, 6f, 0f));
                        for (int b = 0; b < 9; b++) { float x = Inner + 1.4f + b * 1.25f; s.Tube(new[] { new Vector3(x, High + 0.3f, 6.2f), new Vector3(x + 0.2f, High - 0.6f, 4.6f), new Vector3(x + 0.5f * Hash(b, 3), High - 2.8f - Hash(b, 4), 4f - Hash(b, 5)) }, new[] { 0.13f, 0.12f, 0.04f }, 4); }
                    });
                    if (at == 0) Part(t, "Gun", guns, dark, new Vector3(23.4f, High + 0.7f, 0f), new Vector3(0f, k * 24f, 0f), Vector3.one);
                    // A column stopped nose to tail on the lower road, and nobody in it.
                    for (int c = 0; c < 2; c++)
                    {
                        if (Hash(i * 2 + c, k + 11) < 0.3f) continue;
                        Transform car = Joint(t, new Vector3(20.2f + 3.9f * Hash(i, c + k * 2), Low, (c - 0.5f) * 10f));
                        car.localRotation = Quaternion.Euler(0f, 9f * (Hash(i, c + 20) - 0.5f), 0f);
                        Part(car, "Truck", truck, dark, Vector3.zero, Vector3.zero, Vector3.one);
                        Part(car, "Cover", cover, shield, Vector3.zero, Vector3.zero, Vector3.one);
                    }
                    if (at == 2) Light(t, new Vector3(Inner + 0.4f, High + 5.2f, 0f), 0.7f, Red, 0.2f * i, 0.45f);
                    Stand(n, 0f, 0f, Back + (i + 0.5f) * Span / Bays);
                }
            // The two are tied together high up, by a girder on a mast of each.
            await Slices.Breath;
            Mesh tie = new Sculpt().With(s =>
            {
                Lattice(s, new Vector3(-22f, 32f, 0f), new Vector3(22f, 32f, 0f), 3.4f, 3.4f, 0.55f, 12);
                for (int k = -1; k <= 1; k += 2)
                {
                    Lattice(s, new Vector3(k * 22f, High + 0.7f, 0f), new Vector3(k * 22f, 37f, 0f), 3f, 3f, 0.6f, 8);
                    s.Beam(new Vector3(k * 22f, 24f, 0f), new Vector3(k * 14f, 30.6f, 0f), 0.7f);
                }
            }).Done("road tie");
            for (int i = 0; i < 3; i++)
            {
                await Slices.Breath;
                Transform t = Node("Road Tie", Vector3.zero);
                Part(t, "Tie", tie, i == 1 ? rust : steel, Vector3.zero, Vector3.zero, Vector3.one);
                for (int k = -1; k <= 1; k += 2) Light(t, new Vector3(k * 22f, 38.4f, 0f), 0.8f, Red, 0.3f * i, 0.45f);
                Stand(t, 0f, 0f, Back + (i + 0.45f) * Span / 3f);
            }
        }

        static Mesh Struts() => new Sculpt().With(s =>
        {
            for (int e = -1; e <= 1; e += 2) for (int f = -1; f <= 1; f += 2) s.Beam(new Vector3(22f + e * 3.6f, -18.6f, f * 2f), new Vector3(22f + e * 5.4f, Low - 2.2f, f * 9.5f), 0.9f);
            s.Box(new Vector3(22f, -13.6f, 0f), new Vector3(9f, 2.6f, 4.4f));
        }).Done("pier struts");

        /// <summary>Blast shields bolted along the inner kerb, leaning, some patched and one gone.</summary>
        static Mesh Shields() => new Sculpt().With(s =>
        {
            for (int i = 0; i < 6; i++)
            {
                if (i == 4) continue;
                float z = (i - 2.5f) * 3.55f, high = 2.5f + 0.7f * Hash(i, 30);
                s.Box(new Vector3(Inner + 1.1f, High + 0.7f + high * 0.5f, z), new Vector3(0.34f, high, 3.2f), Quaternion.Euler(0f, 0f, -14f));
                s.Beam(new Vector3(Inner + 3.4f, High + 0.8f, z), new Vector3(Inner + 1.5f, High + high, z), 0.26f);
                if (i % 2 == 0) s.Box(new Vector3(Inner + 0.75f, High + 1.6f, z + 0.5f), new Vector3(0.24f, 1.3f, 1.5f), Quaternion.Euler(0f, 0f, -14f));
            }
        }).Done("road shields");

        static Mesh Gun() => new Sculpt().With(s =>
        {
            s.Lathe(new[] { new Vector2(3.2f, 0f), new Vector2(3f, 0.9f), new Vector2(2.2f, 1.2f), new Vector2(2f, 2.4f), new Vector2(1.2f, 3f), new Vector2(0f, 3f) }, 14, Vector3.zero, Quaternion.identity);
            s.Box(new Vector3(0f, 2.3f, -1.6f), new Vector3(2.6f, 1.5f, 2.4f)).Box(new Vector3(0f, 2.5f, 1.4f), new Vector3(2.9f, 1.7f, 0.5f), Quaternion.Euler(-28f, 0f, 0f));
            for (int e = -1; e <= 1; e += 2) s.Rod(new Vector3(e * 0.6f, 2.5f, 1f), new Vector3(e * 0.6f, 6.4f, 7.4f), 0.24f, 8).Rod(new Vector3(e * 0.6f, 6.1f, 6.9f), new Vector3(e * 0.6f, 6.7f, 7.9f), 0.36f, 8);
            for (int i = 0; i < 10; i++) { float a = Mathf.PI * (0.1f + 0.2f * i); s.Lump(new Vector3(Mathf.Cos(a) * 4.1f, 0.5f, Mathf.Sin(a) * 4.1f), new Vector3(0.85f, 0.55f, 0.85f), Quaternion.Euler(0f, i * 36f, 0f), 0.12f, 7, 4); }
        }).Done("road gun");

        static Mesh Truck(out Mesh cover)
        {
            Sculpt s = new Sculpt(), c = new Sculpt();
            s.Box(new Vector3(0f, 1f, 0f), new Vector3(1.8f, 0.4f, 7.4f)).Box(new Vector3(0f, 1.9f, 2.7f), new Vector3(2.3f, 1.6f, 1.6f)).Box(new Vector3(0f, 1.6f, 3.9f), new Vector3(1.8f, 0.9f, 1.1f)).Box(new Vector3(0f, 2.5f, 3.45f), new Vector3(2.1f, 0.8f, 0.14f), Quaternion.Euler(-24f, 0f, 0f));
            for (int e = -1; e <= 1; e += 2) foreach (float z in new[] { -2.7f, -1.2f, 3.4f }) s.Rod(new Vector3(e * 0.85f, 0.65f, z), new Vector3(e * 1.25f, 0.65f, z), 0.65f, 11);
            c.Tube(new[] { new Vector3(0f, 2.3f, -3.6f), new Vector3(0f, 2.3f, -3.3f), new Vector3(0f, 2.2f, -1.7f), new Vector3(0f, 2.35f, 0f), new Vector3(0f, 2.3f, 1.6f) }, new[] { 1.1f, 1.38f, 1.3f, 1.38f, 1.3f }, 10, 0.95f);
            cover = c.Done("truck cover");
            return s.Done("truck");
        }

        static Mesh Floods() => new Sculpt().With(s =>
        {
            for (int i = 0; i < 3; i++) s.Box(new Vector3(Inner + 0.2f, Low - 2.6f, (i - 1f) * 7f), new Vector3(0.7f, 0.3f, 1.5f), Quaternion.Euler(0f, 0f, 24f));
            for (int i = 0; i < 2; i++) s.Box(new Vector3(Outer - 1.4f, High - 1.8f, (i - 0.5f) * 9f), new Vector3(1.4f, 0.24f, 0.5f));
        }).Done("road floods");

        Material[] Tones(Func<Theme, Color> lit) => new[]
        {
            Distant(t => Color.Lerp(t.Background, t.Fog, 0.5f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.14f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.32f)),
            Distant(t => Color.Lerp(t.Fog, lit(t), 0.54f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.82f))
        };

        // ---------------------------------------------------------------- the arch, before and after

        const float ArchHalf = 62f, ArchHigh = 52f, ArchFoot = -30f, ArchRoad = 6f;

        /// <summary>The great arch: two ribs in section, posts up and hangers down to its road, a tower at each haunch. gap is how much of
        /// the middle is gone, 0 to 1.</summary>
        Transform Arch(string name, float gap, Material[] tone, Vector3 sun, out Veil air)
        {
            Transform end = Node(name, Vector3.zero);
            Sculpt s = new Sculpt(), m = new Sculpt(), l = new Sculpt();
            Vector3 On(float u, float off) => new Vector3(u * (ArchHalf + off * 0.35f), ArchFoot + (ArchHigh - ArchFoot + off) * (1f - Mathf.Pow(Mathf.Abs(u), 2.2f)) - off * 0.2f * Mathf.Abs(u), 0f);
            const int n = 34;
            for (int i = 0; i < n; i++)
            {
                float u = i * 2f / n - 1f, v = (i + 1f) * 2f / n - 1f, mid = Mathf.Abs(u + v) * 0.5f;
                if (mid < gap) continue;
                for (int d = 0; d < 2; d++)
                {
                    Vector3 z = Vector3.forward * (d * 7f);
                    s.Beam(On(u, 0f) + z, On(v, 0f) + z, 2.1f).Beam(On(u, 8f) + z, On(v, 8f) + z, 1.7f);
                    s.Beam(On(u, 0f) + z, On(u, 8f) + z, 0.8f).Beam(On(i % 2 == 0 ? u : v, 0f) + z, On(i % 2 == 0 ? v : u, 8f) + z, 0.8f);
                }
                Vector3 p = On(u, 0f);
                if (i % 2 == 0 && Mathf.Abs(p.y - ArchRoad) > 4f) s.Beam(p, new Vector3(p.x, ArchRoad, 0f), p.y > ArchRoad ? 0.5f : 1.3f);
                // Plates over old wounds, no two alike.
                if (Hash(i, 60) < 0.35f) m.Box(On((u + v) * 0.5f, 4f) + Vector3.back * 1.8f, new Vector3(4f + 3f * Hash(i, 61), 5f + 3f * Hash(i, 62), 0.6f), Quaternion.Euler(0f, 0f, u * -60f + 30f * Hash(i, 63)));
            }
            for (int k = -1; k <= 1; k += 2)
            {
                float from = Mathf.Max(0f, gap * ArchHalf * 1.25f), droop = gap > 0f ? 5f : 0f;
                Lattice(s, new Vector3(k * from, ArchRoad - droop, 3f), new Vector3(k * 52f, ArchRoad, 3f), 9f, 4f, 1f, 12);
                Lattice(s, new Vector3(k * 52f, ArchRoad, 3f), new Vector3(k * 135f, ArchRoad + 1f, 3f), 9f, 4f, 1f, 18);
                m.Pier(new Vector3(k * ArchHalf, 0f, 3f), new[] { new Vector3(-80f, 13f, 9f), new Vector3(-34f, 10f, 7f), new Vector3(-34f, 8f, 6f), new Vector3(2f, 7f, 5f), new Vector3(14f, 6.4f, 5f), new Vector3(14f, 7.6f, 6f), new Vector3(18f, 7.6f, 6f), new Vector3(18f, 5f, 4f), new Vector3(gap > 0f && k > 0 ? 23f : 31f, 4.4f, 3.4f) }, 1.4f, Quaternion.identity);
                for (int i = 0; i < 2; i++) m.Pier(new Vector3(k * (92f + 29f * i), 0f, 3f), new[] { new Vector3(-80f, 7f, 6f), new Vector3(-2f, 4.6f, 4f) }, 1f, Quaternion.identity);
                for (int i = 0; i < 9; i++) if (gap <= 0f || i % 3 == 1) l.Box(new Vector3(k * (from + 6f + i * 6.4f), ArchRoad + 3.4f, -2f), new Vector3(1.3f, 0.6f, 0.4f));
                if (gap <= 0f) continue;
                // Bars and plates run out ragged at the break, and the road's end hangs.
                for (int i = 0; i < 9; i++)
                {
                    Vector3 a = On(k * (gap + 0.03f), 8f * i / 8f) + Vector3.forward * (i % 2 * 5f);
                    s.Tube(new[] { a, a + new Vector3(-k * (3f + 4f * Hash(i, k + 70)), -1f - 3f * Hash(i, 71), 0f), a + new Vector3(-k * (4f + 5f * Hash(i, k + 70)), -6f - 8f * Hash(i, 72), 0f) }, new[] { 0.6f, 0.45f, 0.1f }, 5);
                }
                s.Box(new Vector3(k * (from - 3f), ArchRoad - 11f, 3f), new Vector3(1.6f, 13f, 6f), Quaternion.Euler(0f, 0f, k * -16f));
            }
            Relief(end, s.Done("arch steel"), tone, sun);
            Relief(end, m.Done("arch masonry"), tone, sun);
            MeshKit.Child(end, "Lamps", l.Done("arch lamps"), Distant(t => t.Accent * 1.6f), Vector3.zero, Vector3.zero);
            air = Before(end);
            return end;
        }

        Transform WholeArch()
        {
            Transform end = Arch("The Great Arch", 0f, Tones(t => Color.Lerp(t.Rock, t.Accent, 0.35f)), new Vector3(-0.5f, 0.7f, -0.6f), out Veil air);
            // Searchlights standing up from its towers, and gun light on the smoke under it.
            for (int i = 0; i < 4; i++)
            {
                float k = i % 2 * 2f - 1f, lean = (i < 2 ? 13f : -21f) * k;
                Transform b = air.Glow(new Vector3(k * ArchHalf - Mathf.Sin(lean * Mathf.Deg2Rad) * 62f, 31f + Mathf.Cos(lean * Mathf.Deg2Rad) * 56f, 9f + i), new Vector3(5f, 124f, 1f), t => new Color(0.75f, 0.8f, 1f) * 0.2f);
                b.localRotation = Quaternion.Euler(0f, 0f, lean);
            }
            air.Glow(new Vector3(0f, -34f, -10f), new Vector3(190f, 40f, 1f), t => t.Accent * 0.16f);
            return end;
        }

        Transform Stumps()
        {
            Transform end = Arch("The Stumps", 0.42f, Tones(t => Color.Lerp(t.Rock * 0.55f, t.Background, 0.2f)), new Vector3(0.3f, 0.8f, -0.4f), out Veil air);
            // Day behind it, low, and smoke standing where the middle went down.
            air.Glow(new Vector3(0f, 2f, 14f), new Vector3(120f, 78f, 1f), t => t.Accent * 0.42f);
            air.Glow(new Vector3(6f, -4f, 13f), new Vector3(34f, 30f, 1f), t => t.Accent * 0.5f);
            for (int i = 0; i < 6; i++) air.Cloud(Look.CloudCard(i), false, new Vector3(5f * Mathf.Sin(i * 1.9f) + i * 1.4f, -44f + 15f * i, 8f - i * 1.5f), new Vector3(20f + i * 3.6f, 14f + i * 1.6f, 1f), t => { Color c = Color.Lerp(t.Fog, t.Background, 0.5f); c.a = 0.62f - 0.07f * i; return c; });
            return end;
        }

        // ---------------------------------------------------------------- the anchorage

        const float BlockHalf = 31.5f, BlockTop = 40f, BlockFoot = 62f;

        /// <summary>The block of masonry that holds the ends of the cables: both roads run into it, and there is one tunnel through.</summary>
        async void Anchorage()
        {
            Transform g = Node("Anchorage", Vector3.zero);
            Material[] stone = { Cut(0.5f), Cut(0.36f), Solid(t => t.Rock * 0.2f, 0.06f, Surface.Rock, 6f) };
            float Rim(float a) => Builder.Edge(a, BlockHalf, BlockTop, BlockFoot);
            await Slices.Breath;
            Mesh[] m = Bore((a, u) => 15.7f + 0.25f * Mathf.Sin(a * 6f), Rim, 0f, 20f, 64, 0f, 3, (a, r, face) => face == 0 ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (m[i] != null) Part(g, "Block", m[i], stone[i], Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Block Sides", Builder.Rim(Rim, 0f, 20f, 64), stone[1], Vector3.zero, Vector3.zero, Vector3.one);
            // Ring stones in two orders, corner towers, string courses, and buttresses down to the valley.
            Put(g, "Dressings", stone[0], s =>
            {
                for (int i = 0; i < 30; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / 30f;
                    s.Box(Around(a, 17.2f + 0.2f * (i % 2), -0.8f - 0.3f * (i % 2)), new Vector3(3f, 3.4f, 3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                }
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Pier(new Vector3(k * 31f, 0f, 10f), new[] { new Vector3(-62f, 9f, 17f), new Vector3(-30f, 6f, 14f), new Vector3(-30f, 5f, 13f), new Vector3(24f, 4.2f, 12f), new Vector3(24f, 5.2f, 13.2f), new Vector3(27f, 5.2f, 13.2f), new Vector3(27f, 3.6f, 11f), new Vector3(44f, 3f, 10.4f), new Vector3(44f, 4f, 11.5f), new Vector3(47f, 4f, 11.5f) }, 1.4f, Quaternion.identity);
                    s.Pier(new Vector3(k * 9f, 0f, -1f), new[] { new Vector3(-62f, 4f, 6f), new Vector3(-24f, 2.4f, 2.4f), new Vector3(-22f, 0.6f, 0.9f) }, 0.6f, Quaternion.identity);
                }
                foreach (float y in new[] { 22.5f, 31f, 40.6f }) s.Box(new Vector3(0f, y, -0.6f), new Vector3(52f, y > 40f ? 2.4f : 1.4f, 2.2f));
            });
            // Where shells have hit: raw holes, patched with plate.
            Put(g, "Wounds", stone[2], s => { for (int i = 0; i < 9; i++) { Vector3 p = Around(i * 2.4f + 0.6f, 21f + 1.1f * i, -0.2f); s.Lump(new Vector3(Mathf.Clamp(p.x, -24f, 24f), Mathf.Clamp(p.y, -44f, 36f), -0.1f), new Vector3(2.2f + 1.6f * Hash(i, 80), 1.7f + 1.4f * Hash(i, 81), 0.7f), Quaternion.Euler(0f, 0f, i * 40f), 0.25f, 9, 6); } });
            Put(g, "Straps", Steel(0.5f, 0.4f), s =>
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    // The cables come down over saddles, and spread into their sockets.
                    for (int c = 0; c < 5; c++) s.Rod(new Vector3(k * (15f + c * 1.9f), 34.5f, -1.4f), new Vector3(k * 21f, 47f, -26f), 0.42f, 7).Rod(new Vector3(k * (15f + c * 1.9f), 34.9f, -1.6f), new Vector3(k * (15f + c * 1.9f), 34f, -0.2f), 0.85f, 9);
                    s.Rod(new Vector3(k * 21f, 47f, -26f), new Vector3(k * 21f, 72f, -84f), 1.2f, 10).Rod(new Vector3(k * 21f, 46.6f, -25.2f), new Vector3(k * 21f, 47.6f, -27.6f), 1.7f, 10);
                    for (int i = 0; i < 3; i++) s.Box(new Vector3(k * (21.4f - i * 1.2f), -15.5f - 7.5f * i, -0.7f), new Vector3(5.6f, 4.4f, 0.8f), Quaternion.Euler(0f, 0f, 7f * (i - 1)));
                }
            });
            Put(g, "Lamps", Shine(t => Flood * 1.9f), s => { for (int i = 0; i < 10; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 10f; s.Box(Around(a, 19.6f, -1.5f), new Vector3(0.7f, 1.8f, 0.5f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); s.Box(Around(a + 0.3f, 15.3f, 12f), new Vector3(0.4f, 0.6f, 2.4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 17f)); } });
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Footings

        async void Footings()
        {
            Material[] stone = { Cut(0.46f), Cut(0.6f), Cut(0.34f) }, rock = { Solid(t => t.Rock * 0.3f, 0.1f, Surface.Rock, 12f), Solid(t => t.Rock * 0.42f, 0.1f, Surface.Rock, 9f) };
            Material steel = Steel(0.42f), rust = Steel(0.6f, 0.75f), lamp = Shine(t => Flood * 1.8f), coal = Shine(t => Ember * 0.85f), under = Steel(0.26f, 0.2f);
            const int stations = 6;
            const float apart = Span / stations;
            Mesh[] pier = new Mesh[3], mend = new Mesh[3], prop = new Mesh[3], hole = new Mesh[3];
            await Slices.Breath;
            for (int i = 0; i < 3; i++) pier[i] = Mended(i, out mend[i], out prop[i], out hole[i]);
            Mesh rib = Rib(out Mesh drops);
            for (int i = 0; i < stations; i++)
            {
                await Slices.Breath;
                Transform n = Node("Footing", Vector3.zero);
                for (int k = 0; k < 2; k++)
                {
                    int kind = (i + k * 2) % 3;
                    Transform t = Joint(n, new Vector3(0f, 0f, k * 5f));
                    // The left-hand one is the same built the other way about.
                    t.localScale = new Vector3(k == 0 ? 1f : -1f, 1f, 1f);
                    Part(t, "Pier", pier[kind], stone[(i + k) % 3], Vector3.zero, Vector3.zero, Vector3.one);
                    Part(t, "Mending", mend[kind], rust, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(t, "Shoring", prop[kind], steel, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(t, "Burning", hole[kind], coal, Vector3.zero, Vector3.zero, Vector3.one);
                    if (kind != 1) Part(t, "Fire Light", Look.HaloCard, Look.Halo(Ember, 0.4f), new Vector3(23f, kind == 0 ? 12f : -6f, -8.6f), Vector3.zero, Vector3.one * 17f);
                    if (kind == 0) WreckFire.On(t, new Vector3(22.6f, 12.6f, -7.4f), 3.2f);
                    Part(t, "Lamp", MeshKit.Box(Vector3.one), lamp, new Vector3(18f, -12.4f, -8.2f), Vector3.zero, new Vector3(1.4f, 0.4f, 0.6f));
                }
                Part(n, "Rib", rib, steel, Vector3.zero, Vector3.zero, Vector3.one);
                Part(n, "Loose Cables", drops, rust, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(n, 0f, 0f, Back + (i + 0.5f) * apart);
            }
            // The road overhead, seen from under it: girders, and holes with the sky's fire coming through.
            await Slices.Breath;
            for (int k = -1; k <= 1; k++) Run("Main Girder", under, k * 13f - 1.2f, k * 13f + 1.2f, 39f, 43f);
            Run("Roadway", under, -27f, 27f, 43.2f, 45f, r => r == 6 || r == 7 || r == 15);
            // Two hundred years of dropped bridge underneath, in a bed that has silted up.
            const int rows = 24;
            await Slices.Breath;
            Length[] bed = Loft("Rubble Bed", Span * 0.5f, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows;
                var o = new Vector2[17];
                for (int i = 0; i < 17; i++)
                {
                    float x = (i - 8f) * 5.4f, far = Mathf.Abs(x);
                    o[i] = new Vector2(x + 1.1f * Mathf.Sin(u * 2f + i), -23.4f + 3.6f * Ease(9f, 16f, far) - 9f * Ease(26f, 40f, far) + 0.8f * Mathf.Sin(u * 3f + i * 1.3f) + 0.6f * Mathf.Sin(u * 5f - i));
                }
                return o;
            }, rock, (r, e) => e % 3 == 1 ? 1 : 0, 1f);
            await Slices.Breath;
            Smooth(Array.ConvertAll(bed, l => l.Mesh));
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Dropped Stone", Vector3.zero);
                Put(t, "Blocks", stone[i % 3], s =>
                {
                    for (int k = 0; k < 6; k++)
                    {
                        float r = 1f + 1.5f * Hash(i, k + 90);
                        s.Pier(new Vector3(side * (4f + 9f * Hash(i, k + 91)), -20.8f - 0.5f * r, 9f * (Hash(i, k + 92) - 0.5f)), new[] { new Vector3(-r * 0.6f, r, r * 0.7f), new Vector3(r * 0.5f, r * 0.94f, r * 0.62f) }, 0.22f, Quaternion.Euler(50f * (Hash(i, k + 93) - 0.5f), 360f * Hash(i, k + 94), 50f * (Hash(i, k + 95) - 0.5f)));
                    }
                });
                if (i % 3 == 0) Put(t, "Girder", rust, s => Lattice(s, new Vector3(side * 5f, -22.5f, -6f), new Vector3(side * 13.6f, -16.8f, 7f), 1.8f, 1.8f, 0.36f, 6));
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 18f);
            }
        }

        /// <summary>
        /// One pier on the right-hand side, its near corner 15.6 from the middle: courses of three wars, straps and plates where it
        /// was hit, a scaffold up its face, shores against it, and what still burns inside.
        /// </summary>
        static Mesh Mended(int kind, out Mesh mend, out Mesh prop, out Mesh hole)
        {
            Sculpt s = new Sculpt(), m = new Sculpt(), p = new Sculpt(), h = new Sculpt();
            var foot = new Vector3(22.6f, 0f, 0f);
            s.Pier(foot, new[]
            {
                new Vector3(-62f, 13f, 12f), new Vector3(-31f, 10f, 9.4f), new Vector3(-31f, 8.8f, 8.4f), new Vector3(-17.4f, 7f, 7.2f), new Vector3(-17.4f, 7.6f, 7.8f), new Vector3(-15.8f, 7.4f, 7.6f), new Vector3(-15.8f, 6.4f, 6.6f),
                new Vector3(-1f, 6f, 6f), new Vector3(-1f, 6.6f, 6.7f), new Vector3(0.6f, 6.6f, 6.7f), new Vector3(0.6f, 5.8f, 5.8f), new Vector3(17f, 5.4f, 5.2f), new Vector3(17f, 6.4f, 6.2f), new Vector3(19f, 7f, 6.8f), new Vector3(19f, 5f, 4.8f), new Vector3(39f, 4.6f, 4.4f)
            }, 1.5f, Quaternion.identity);
            // Pilasters on the face that comes toward you.
            for (int e = -1; e <= 1; e += 2) s.Box(foot + new Vector3(e * 3.2f, 8.6f, -5.7f), new Vector3(1.4f, 15.4f, 1.3f)).Box(foot + new Vector3(e * 3.4f, -8.4f, -6.5f), new Vector3(1.6f, 14f, 1.3f));
            // A shell went in here: a raw mouth, what burns in it, and iron bent round it.
            float hy = kind == 0 ? 11f : kind == 1 ? -8f : -7f;
            Vector3 at = foot + new Vector3(kind == 1 ? 1.6f : 0f, hy, -6.6f);
            for (int i = 0; i < 11; i++) { float a = i * Tunnel.TwoPi / 11f, r = 2.4f + 0.7f * Hash(i, kind); m.Rod(at + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.6f), at + new Vector3(Mathf.Cos(a) * (r + 0.3f), Mathf.Sin(a) * (r + 0.4f), -1f - Hash(i, kind + 4)), 0.12f, 5, 0.03f); }
            if (kind != 1) h.Lump(at + Vector3.forward * 1f, new Vector3(1.9f, 2.2f, 0.7f), Quaternion.identity, 0.3f, 9, 6);
            for (int i = 0; i < 9; i++) { float a = i * Tunnel.TwoPi / 9f + 0.2f; s.Box(at + new Vector3(Mathf.Cos(a) * 2.7f, Mathf.Sin(a) * 2.8f, 0.3f), new Vector3(1.5f, 1.2f, 1.3f), Quaternion.Euler(20f * Hash(i, 5), 0f, a * Mathf.Rad2Deg + 30f * Hash(i, 6))); }
            // Bands of plate round it, drawn up with bolts.
            foreach (float y in kind == 0 ? new[] { -11f, -4f, 23f } : kind == 1 ? new[] { 4f, 13f, 29f } : new[] { 6f, 10f, 14f })
            {
                float x = y > 19f ? 5.1f : y > 0f ? 5.85f : 6.45f;
                for (int e = -1; e <= 1; e += 2) m.Box(foot + new Vector3(0f, y, e * (x + 0.1f)), new Vector3(x * 1.72f, 1.2f, 0.5f)).Box(foot + new Vector3(e * (x + 0.05f), y, 0f), new Vector3(0.5f, 1.2f, x * 1.72f));
                m.Box(foot + new Vector3(x * 0.4f, y, -x - 0.6f), new Vector3(1.1f, 1.9f, 0.6f));
            }
            // Scaffolding on the near face, boards on every other lift.
            float x0 = kind == 1 ? -4.6f : 0.6f, top = kind == 2 ? 21f : 14f;
            for (float y = -17f; y < top; y += 3.9f)
            {
                for (int c = 0; c < 3; c++) p.Beam(foot + new Vector3(x0 + c * 2.2f, y, -8.3f), foot + new Vector3(x0 + c * 2.2f, y + 3.9f, -8.3f), 0.18f).Beam(foot + new Vector3(x0 + c * 2.2f, y, -8.3f), foot + new Vector3(x0 + c * 2.2f, y, -6.7f), 0.16f);
                p.Beam(foot + new Vector3(x0, y, -8.4f), foot + new Vector3(x0 + 4.4f, y + 3.9f, -8.4f), 0.14f).Box(foot + new Vector3(x0 + 2.2f, y, -7.6f), new Vector3(5f, 0.16f, 1.2f));
            }
            // Raking shores from the bed to its outer side.
            for (int i = 0; i < 3; i++) p.Beam(new Vector3(38f, -31f, -5f + 5f * i), foot + new Vector3(5.6f, 2f, -4f + 4f * i), 1f);
            p.Beam(new Vector3(33.6f, -17.4f, -5f), new Vector3(33.6f, -17.4f, 5f), 0.7f);
            mend = m.Done("mending"); prop = p.Done("shoring"); hole = h.Done("burning");
            return s.Done("mended pier");
        }

        /// <summary>A braced arch from pier to pier, 30 up, that carries the road; and what hangs loose from it.</summary>
        static Mesh Rib(out Mesh drops)
        {
            Sculpt s = new Sculpt(), d = new Sculpt();
            Vector3 On(float u, float off) => new Vector3(u * (18.6f + off * 0.2f), 20f + (13f + off) * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)), 1f);
            for (int i = 0; i < 14; i++)
            {
                float u = i / 7f - 1f, v = (i + 1) / 7f - 1f;
                for (int e = 0; e < 2; e++) { Vector3 z = Vector3.forward * (e * 3f); s.Beam(On(u, 0f) + z, On(v, 0f) + z, 0.8f).Beam(On(u, 4f) + z, On(v, 4f) + z, 0.7f).Beam(On(i % 2 == 0 ? u : v, 0f) + z, On(i % 2 == 0 ? v : u, 4f) + z, 0.4f); }
                if (i > 0) s.Beam(On(u, 4f) + Vector3.forward * 1.5f, new Vector3(On(u, 4f).x, 39f, 2.5f), 0.6f);
            }
            // Their ends stop well above the ring, against the piers.
            for (int i = 0; i < 7; i++)
            {
                float k = i % 2 * 2f - 1f, x = k * (14.8f + 1.1f * (i / 2)), low = 9f + 7f * Hash(i, 100);
                d.Tube(new[] { new Vector3(k * 11f, 33f, -1f - i * 0.6f), new Vector3(x, 27f, -1f - i * 0.6f), new Vector3(x + k * 0.4f, low + 5f, -1.4f - i * 0.6f), new Vector3(x + k * 0.9f, low, -1f - i * 0.6f) }, new[] { 0.16f, 0.16f, 0.15f, 0.1f }, 5);
            }
            drops = d.Done("loose cables");
            return s.Done("road rib");
        }

        /// <summary>One pier of the row has gone over: it leans on the next with the road broken across its head, the front alight behind.</summary>
        Transform LeaningPier()
        {
            Transform end = Node("The Leaning Pier", Vector3.zero);
            Material[] tone = Tones(t => Color.Lerp(t.Rock, Ember, 0.35f));
            var sun = new Vector3(0.5f, -0.1f, -0.5f);
            Sculpt s = new Sculpt(), d = new Sculpt();
            var row = new[] { new Vector3(-80f, 7f, 6f), new Vector3(-46f, 8f, 7f), new Vector3(-20f, 6f, 5f), new Vector3(-20f, 7f, 6f), new Vector3(-17f, 7f, 6f), new Vector3(-17f, 5.4f, 5f), new Vector3(30f, 4.4f, 4f), new Vector3(30f, 6f, 5f), new Vector3(34f, 6.6f, 5f) };
            foreach (float x in new[] { -78f, -44f, 41f, 75f }) s.Pier(new Vector3(x, 0f, 4f), row, 1.2f, Quaternion.identity);
            // The one that went: snapped at the second course, its upper length thrown over to the right.
            s.Pier(new Vector3(-9f, 0f, 2f), new[] { new Vector3(-80f, 9f, 6f), new Vector3(-20f, 6.4f, 5f), new Vector3(-20f, 7.4f, 6f), new Vector3(-17f, 7.4f, 6f), new Vector3(-17f, 5.6f, 5f), new Vector3(-8f, 5.4f, 5f) }, 1.2f, Quaternion.identity);
            s.Pier(new Vector3(-7f, -6f, 0f), new[] { new Vector3(0f, 5.3f, 5f), new Vector3(36f, 4.4f, 4f), new Vector3(36f, 6f, 5f), new Vector3(40f, 6.6f, 5f) }, 1.2f, Quaternion.Euler(0f, 0f, -37f));
            for (int i = 0; i < 12; i++) s.Lump(new Vector3(-9f + 9f * (Hash(i, 110) - 0.5f), -8f + 3f * Hash(i, 111), -1f), Vector3.one * (1.4f + 1.8f * Hash(i, 112)), Quaternion.Euler(0f, 0f, i * 40f), 0.25f, 7, 4);
            foreach (float k in new[] { -1f, 1f })
            {
                Lattice(d, new Vector3(k * 130f, 37f, 4f), new Vector3(k * 44f, 37f, 4f), 9f, 6f, 1.1f, 16);
                for (int i = 0; i < 2; i++) for (int a = 0; a < 8; a++)
                {
                    // The arches that carry the road between those that stand.
                    float cx = k * (61f + (i == 1 ? 34f : 0f)), h0 = Mathf.PI * a / 8f, h1 = Mathf.PI * (a + 1) / 8f;
                    d.Beam(new Vector3(cx + Mathf.Cos(h0) * 13f, 14f + Mathf.Sin(h0) * 19f, 4f), new Vector3(cx + Mathf.Cos(h1) * 13f, 14f + Mathf.Sin(h1) * 19f, 4f), 2f);
                }
            }
            // Two lengths of road let go into the gap, still joined at their far ends.
            Lattice(d, new Vector3(-44f, 36f, 3f), new Vector3(-17f, 5f, 3f), 9f, 5f, 1f, 7);
            Lattice(d, new Vector3(41f, 36f, 3f), new Vector3(24f, 25f, 3f), 9f, 5f, 1f, 4);
            Lattice(d, new Vector3(27f, 20f, -4f), new Vector3(34f, -34f, -4f), 9f, 5f, 1f, 9);
            Relief(end, s.Done("far piers"), tone, sun);
            Relief(end, d.Done("far road"), tone, sun);
            Veil air = Before(end);
            air.Glow(new Vector3(16f, -30f, 16f), new Vector3(170f, 74f, 1f), t => Ember * 0.42f);
            air.Glow(new Vector3(20f, -34f, 15f), new Vector3(66f, 44f, 1f), t => new Color(1f, 0.62f, 0.3f) * 0.4f);
            for (int i = 0; i < 6; i++) air.Cloud(Look.CloudCard(i + 3), false, new Vector3(-52f + 21f * i, 24f + 9f * Mathf.Sin(i * 2f), 9f + i), new Vector3(34f, 17f, 1f), t => { Color c = t.Background * 0.9f; c.a = 0.55f; return c; });
            return end;
        }

        // ---------------------------------------------------------------- the dropped roadway

        /// <summary>A whole width of road standing on its edge across the way, let down by its cables, with a shell hole through it.</summary>
        async void DroppedRoad()
        {
            Transform g = Node("Dropped Road", Vector3.zero);
            float Out(float a) => Builder.Edge(a, 30f, 43f, 60f) - 2.6f * Hash(Mathf.RoundToInt(a * 9f), 120);
            float In(float a, float u) => 15.1f + 2.2f * Hash(Mathf.RoundToInt(a * 6.5f), 121) + 1.1f * Mathf.Abs(u - 0.35f);
            Material[] m = { Finish.On(Solid(t => t.Rock * 0.42f, 0.08f, Surface.Sand, 9f), Finish.Kind.Asphalt, 0.1f, 0.8f), Steel(0.4f), Solid(t => t.Rock * 0.62f, 0.08f, Surface.Rock, 6f) };
            await Slices.Breath;
            Mesh[] slab = Bore(In, Out, 0f, 8.4f, 56, 0f, 3, (a, r, face) => face == 0 ? 2 : r < 19f ? 2 : face < 0 ? 0 : 1);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (slab[i] != null) Part(g, "Road", slab[i], m[i], Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Road Edge", Builder.Rim(Out, 0f, 8.4f, 56), m[2], Vector3.zero, Vector3.zero, Vector3.one);
            // The lines of its lanes run up it, worn, stopping at the hole; kerbs and what is left of a parapet.
            Put(g, "Lane Lines", Solid(t => new Color(0.62f, 0.6f, 0.5f), 0.12f), s =>
            {
                for (int i = 0; i < 22; i++) for (int k = -1; k <= 1; k++)
                {
                    var p = new Vector3(k * 9.5f, -56f + i * 4.6f, -0.12f);
                    if (((Vector2)p).magnitude > 21.5f && p.y < 38f && Hash(i, k + 122) > 0.2f) s.Box(p, new Vector3(0.6f, 2.8f * (0.6f + 0.4f * Hash(i, k + 5)), 0.16f));
                }
            });
            Put(g, "Kerbs", m[1], s =>
            {
                for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 9; i++) if (Hash(i, k + 130) > 0.25f) s.Box(new Vector3(k * 26f, -52f + i * 10.2f, -1.2f), new Vector3(1.4f, 9.4f, 2.4f)).Beam(new Vector3(k * 26f, -56f + i * 10.2f, -2.2f), new Vector3(k * 26f, -56f + i * 10.2f, -5f), 0.5f);
                // On its other side, the beams it lay on.
                for (int i = 0; i < 12; i++) { float y = -54f + i * 8.2f; if (Mathf.Abs(y) > 20f) s.Box(new Vector3(0f, y, 9.7f), new Vector3(50f, 1.2f, 2.8f)); else for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * 23.8f, y, 9.7f), new Vector3(8f, 1.2f, 2.8f)); }
            });
            Put(g, "Bars", Steel(0.55f, 0.8f), s =>
            {
                for (int i = 0; i < 40; i++)
                {
                    float a = i * Tunnel.TwoPi / 40f, z = i % 2 == 0 ? 1.4f : 6.8f, w = i % 2 == 0 ? -1f : 1f;
                    s.Tube(new[] { Around(a, 17.6f, z), Around(a, 14.9f, z + w * 0.6f), Around(a + 0.03f, 14.5f + 0.7f * Hash(i, 131), z + w * (3f + 2.4f * Hash(i, 132))) }, new[] { 0.17f, 0.16f, 0.05f }, 4);
                }
                // The cables that let it down.
                for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 2; i++) s.Rod(new Vector3(k * (12f + 11f * i), 38f, 4f), new Vector3(k * (17f + 9f * i), 120f, 10f), 0.7f, 7).Box(new Vector3(k * (12f + 11f * i), 38f, 4f), new Vector3(3f, 4f, 10f));
            });
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Gap

        const float Hang = Span / 4f;

        async void Gap()
        {
            Material steel = Steel(0.6f), dark = Steel(0.34f), rust = Steel(0.62f, 0.5f), road = Finish.On(Solid(t => t.Rock * 0.42f, 0.08f, Surface.Sand, 8f), Finish.Kind.Asphalt, 0.1f, 0.8f), stone = Cut(0.62f), rock = Solid(t => t.Rock * 0.5f, 0.1f, Surface.Rock, 14f);
            // Each cable sags from tower to tower, and under it a road that has turned over on its hangers.
            for (int k = -1; k <= 1; k += 2)
            {
                await Slices.Breath;
                float side = k;
                Loft("Main Cable", Span * 0.5f, 24, r =>
                {
                    Vector2 c = Slung(side, r * Span * 0.5f / 24f);
                    var o = new Vector2[8];
                    for (int i = 0; i < 8; i++) { float a = i * Tunnel.TwoPi / 7f; o[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.75f; }
                    return o;
                }, new[] { steel }, (r, e) => 0, -1f);
                Loft("Hanging Road", Span * 0.5f, 40, r =>
                {
                    float z = r * Span * 0.5f / 40f;
                    Vector2 c = Road(side, z, out float turn), x = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)), y = new Vector2(-x.y, x.x);
                    return new[] { c - x * 5f - y * 0.5f, c - y * 1.5f, c + x * 5f - y * 0.5f, c + x * 5f + y * 0.5f, c - x * 5f + y * 0.5f, c - x * 5f - y * 0.5f };
                }, new[] { road, dark }, (r, e) => side > 0f ? (r >= 27 && r <= 32 ? -1 : e < 2 ? 1 : 0) : (r >= 7 && r <= 13 ? -1 : e < 2 ? 1 : 0), -1f);
            }
            // Hangers, some of them let go; and floor beams that stick out where the road has come off them.
            for (int i = 0; i < 40; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, z = (i / 2 + 0.5f) * Span / 20f;
                Vector2 c = Slung(side, z), at = Road(side, z, out float turn), x = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                Transform t = Node("Hanger", Vector3.zero);
                bool off = Hash(i % 20, 140) < 0.28f;
                Put(t, "Wires", off ? rust : steel, s =>
                {
                    if (off) s.Tube(new[] { (Vector3)c, new Vector3(c.x + side * 0.6f, c.y - 7f, 0.4f), new Vector3(c.x + side * 1.7f, c.y - 13f - 5f * Hash(i % 20, 141), 1.4f) }, new[] { 0.17f, 0.15f, 0.06f }, 4);
                    else for (int e = -1; e <= 1; e += 2) s.Beam(c, at + x * (e * 4.9f), 0.2f);
                    s.Beam(at - x * 6f, at + x * 6f, 0.7f).Rod(new Vector3(c.x, c.y, -0.7f), new Vector3(c.x, c.y, 0.7f), 1.05f, 8);
                });
                Stand(t, 0f, 0f, Back + z);
            }
            // The towers they hang from, one in the row leaning out.
            await Slices.Breath;
            Mesh tower = new Sculpt().With(s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Pier(new Vector3(26f, 0f, e * 3.2f), new[] { new Vector3(-62f, 3.4f, 2.2f), new Vector3(-20f, 2.5f, 1.8f), new Vector3(-20f, 3f, 2.2f), new Vector3(-18f, 3f, 2.2f), new Vector3(-18f, 2.2f, 1.6f), new Vector3(33f, 1.6f, 1.3f), new Vector3(33f, 2.2f, 1.7f), new Vector3(35f, 2.2f, 1.7f) }, 0.5f, Quaternion.identity);
                    for (int i = 0; i < 6; i++) s.Beam(new Vector3(26f, -16f + i * 8f, -3f), new Vector3(26f, -8f + i * 8f, 3f), 0.6f).Beam(new Vector3(26f, -16f + i * 8f, 3f), new Vector3(26f, -8f + i * 8f, -3f), 0.6f);
                }
                s.Box(new Vector3(24f, 35.6f, 0f), new Vector3(9f, 1.6f, 9f));
            }).Done("cable tower");
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                Transform n = Node("Cable Tower", Vector3.zero), t = Joint(n, Vector3.zero);
                t.localRotation = Quaternion.Euler(0f, i % 2 * 180f, 0f);
                Part(t, "Tower", tower, i % 3 == 0 ? rust : dark, Vector3.zero, Vector3.zero, Vector3.one);
                Light(t, new Vector3(24f, 37.4f, 0f), 0.8f, Red, i * 0.21f, 0.4f);
                Stand(n, 0f, 0f, Back + (i / 2) * Hang);
            }
            // What fell stands up out of the smoke: lengths of the great arch on their ends, and its stones.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, x = 4f + 12f * Hash(i, 150);
                Transform t = Node("Fallen Rib", Vector3.zero);
                Put(t, "Rib", i % 3 == 0 ? rust : dark, s =>
                {
                    float lean = 24f + 34f * Hash(i, 151), top = -17.5f - 6f * Hash(i, 152);
                    var foot = new Vector3(side * (x + 11f), -60f, 0f);
                    Vector3 head = new Vector3(side * x, top, 7f * (Hash(i, 153) - 0.5f)), bow = Vector3.Lerp(foot, head, 0.5f) + new Vector3(side * lean * 0.25f, 4f, 0f);
                    Lattice(s, foot, bow, 4.4f, 4.4f, 1f, 5);
                    Lattice(s, bow, head, 4.4f, 4.4f, 0.9f, 5);
                    for (int b = 0; b < 5; b++) s.Rod(head + new Vector3((b - 2f) * 0.9f, 0f, 0f), head + new Vector3((b - 2f) * 1.1f, 0.5f + 1f * Hash(i, b + 154), 1.6f * (Hash(b, i) - 0.5f)), 0.22f, 5, 0.05f);
                });
                if (i % 2 == 0) Put(t, "Stones", stone, s => { for (int b = 0; b < 5; b++) { float r = 2f + 2.6f * Hash(i, b + 160); s.Pier(new Vector3(side * -(6f + 6f * b), -37f - 2f * Hash(b, i), 12f * (Hash(i, b + 161) - 0.5f)), new[] { new Vector3(-r, r * 1.3f, r), new Vector3(r, r * 1.2f, r * 0.9f) }, 0.5f, Quaternion.Euler(60f * (Hash(i, b + 162) - 0.5f), 200f * Hash(i, b), 50f * (Hash(i, b + 163) - 0.5f))); } });
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 12f);
            }
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, r = 9f + 7f * Hash(i, 170);
                Stream("Crag", Crag(i % 5 + 20, 3), rock, new Vector3(s * (r + 20f + 16f * Hash(i, 171)), -50f + 9f * Hash(i, 172), Back + (i + 0.5f) * Span / 10f), new Vector3(0f, i * 67f, 0f), new Vector3(r, r * 1.2f, r));
            }
        }

        /// <summary>Where a cable hangs, z along from a tower. Both repeat in half a Span.</summary>
        static Vector2 Slung(float side, float z) { float u = Mathf.Repeat(z / Hang, 1f); return new Vector2(side * 21.6f, 34f - 4f * 17f * u * (1f - u)); }

        /// <summary>The middle of the road that hangs there, and how far it has turned over: its nearer edge stays 16.5 from the middle.</summary>
        static Vector2 Road(float side, float z, out float turn)
        {
            float u = z / (Span * 0.5f) * Tunnel.TwoPi;
            turn = side * (0.12f + 0.6f * Mathf.Sin(u + side) + 0.16f * Mathf.Sin(u * 3f));
            return new Vector2(side * (22.4f + 0.8f * Mathf.Sin(u * 2f)), -9f + 2.6f * Mathf.Sin(u + 2f * side));
        }
    }
}
