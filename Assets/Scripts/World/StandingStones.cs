using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 32 (RSG-T281): stones the size of hills that somebody cut, in three districts, going back through what was done with them.
    /// In the Quarry they still stand in the rock they were cut from, in rows, some not yet free of it, and a circle of them has been set up. Through a doorway of three
    /// stones is the Lintelled Way, uprights two and two with a beam across every pair, and lines cut in them that hold a little light.
    /// A door like a millstone lets into the Barrow, where the oldest of them lean and have fallen, earth and moss on their backs,
    /// round a mound laid open where something lay. The hills that turn beside the lane are the stage's own (StoneField).
    /// </summary>
    public sealed class StandingStones : Theatre
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<StandingStones>(32);

        static readonly Color Mint = new Color(0.5f, 1f, 0.82f);
        District quarry, way, barrow;

        protected override District[] Course() => new[]
        {
            quarry = new District
            {
                Name = "The Quarry",
                Look = t =>
                {
                    t.Rock = new Color(0.56f, 0.48f, 0.46f); t.Accent = new Color(1f, 0.76f, 0.52f);
                    t.Fog = new Color(0.22f, 0.15f, 0.2f); t.Background = new Color(0.075f, 0.045f, 0.085f); t.FogStart = 40f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 38, Thick = 0.32f, Size = 40f, Tint = 0.12f, Pale = 0.15f },
                Build = Quarry
            },
            way = new District
            {
                Name = "The Lintelled Way", From = 0.3f,
                Look = t =>
                {
                    t.Rock = new Color(0.47f, 0.46f, 0.55f); t.Accent = new Color(0.62f, 1f, 0.86f);
                    t.Fog = new Color(0.125f, 0.125f, 0.21f); t.Background = new Color(0.04f, 0.038f, 0.08f); t.FogStart = 36f; t.FogEnd = 162f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.28f, Size = 32f, Tint = 0.08f, From = 195f, To = 345f },
                Build = LintelledWay, Gate = Doorway
            },
            barrow = new District
            {
                Name = "The Barrow", From = 0.64f,
                Look = t =>
                {
                    t.Rock = new Color(0.45f, 0.42f, 0.47f); t.Accent = new Color(0.72f, 0.6f, 0.86f);
                    t.Fog = new Color(0.12f, 0.085f, 0.13f); t.Background = new Color(0.036f, 0.023f, 0.045f); t.FogStart = 40f; t.FogEnd = 166f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.32f, Size = 36f, Tint = 0.05f, Pale = 0.25f, From = 180f, To = 360f },
                Build = Barrow, Gate = Millstone
            }
        };

        // ---------------------------------------------------------------- cutting stone

        /// <summary>
        /// One dressed stone, its foot at foot and its length along q's y: four broad faces with the arrises taken off, a little narrower
        /// at the top, the top cut on a slant, and no face quite true.
        /// </summary>
        static void Dressed(Sculpt s, Vector3 foot, Quaternion q, float wide, float tall, float deep, int seed, float taper = 0.16f)
        {
            const int levels = 7;
            Vector3 P(int l, int k)
            {
                float u = l / (float)levels, w = wide * 0.5f * (1f - taper * u), d = deep * 0.5f * (1f - taper * u), c = Mathf.Min(w, d) * 0.24f;
                float x = 0f, z = 0f;
                switch (k % 8)
                {
                    case 0: x = w; z = d - c; break;
                    case 1: x = w - c; z = d; break;
                    case 2: x = -w + c; z = d; break;
                    case 3: x = -w; z = d - c; break;
                    case 4: x = -w; z = -d + c; break;
                    case 5: x = -w + c; z = -d; break;
                    case 6: x = w - c; z = -d; break;
                    default: x = w; z = -d + c; break;
                }
                float rough = l == 0 ? 0f : 0.05f * Mathf.Min(wide, deep);
                float y = u * tall + (l == levels ? tall * 0.05f * (x / wide) * (Hash(seed, 1900) > 0.5f ? 2f : -2f) : 0f);
                return foot + q * new Vector3(x + rough * (Hash(l * 8 + k % 8, seed) - 0.5f), y, z + rough * (Hash(l * 8 + k % 8, seed + 1) - 0.5f));
            }
            Vector3 up = q * Vector3.up;
            for (int l = 0; l < levels; l++)
            {
                Vector3 mid = foot + up * ((l + 0.5f) / levels * tall);
                for (int k = 0; k < 8; k++) { Vector3 a = P(l, k), c = P(l + 1, k + 1); s.Face(a, P(l, k + 1), c, P(l + 1, k), (a + c) * 0.5f - mid); }
            }
            Vector3 top = Vector3.zero, low = Vector3.zero;
            for (int k = 0; k < 8; k++) { top += P(levels, k) / 8f; low += P(0, k) / 8f; }
            for (int k = 0; k < 8; k++) { s.Face(P(levels, k), P(levels, k + 1), top, top, up); s.Face(P(0, k), P(0, k + 1), low, low, -up); }
        }

        /// <summary>What was cut in them: a line wound in on itself, and one leading away from it. at is on the face, out is the way the face looks.</summary>
        static void Spiral(Sculpt s, Vector3 at, Vector3 outward, Vector3 up, float r, float turns, float thick)
        {
            Vector3 side = Vector3.Cross(up, outward).normalized;
            up = Vector3.Cross(outward, side).normalized;
            int n = Mathf.RoundToInt(turns * 13f);
            Vector3 P(int i) { float u = i / (float)n, a = u * turns * Tunnel.TwoPi; return at + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * (r * (0.12f + 0.88f * u)); }
            for (int i = 0; i < n; i++) s.Beam(P(i), P(i + 1), thick);
            Vector3 end = P(n);
            s.Beam(end, end - up * r * 1.2f, thick).Beam(end - up * r * 1.2f, end - up * r * 1.9f - side * r * 0.5f, thick);
        }

        Material[] Hewn(float dim = 1f) => new[] { Solid(t => t.Rock * (0.5f * dim), 0.06f, Surface.Rock, 12f), Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.46f, 0.38f), 0.4f) * (0.42f * dim), 0.05f, Surface.Rock, 9f) };
        Material Raw() => Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.26f, 0.24f), 0.5f) * 0.4f, 0.05f, Surface.Rock, 15f);

        // ---------------------------------------------------------------- the Quarry

        async void Quarry()
        {
            Material raw = Raw(), dark = Solid(t => t.Rock * 0.16f, 0.04f, Surface.Rock, 6f);
            Material[] hewn = Hewn();
            var beds = new Transform[4];
            for (int n = 0; n < beds.Length; n++)
            {
                await Slices.Breath;
                int salt = 1905 + n * 9, kind = n;
                Transform bed = beds[n] = Model("Quarried Rock", of =>
                {
                    // Stones cut out of its near side: a row of them still standing in the bench, with the slots sawn between, and steps where others were.
                    for (int i = 0; i < 7; i++)
                    {
                        float z = -13f + 4.3f * i, tall = 8f + 5f * Hash(i, salt);
                        bool gone = Hash(i, salt + 1) < 0.3f;
                        if (gone) { of(hewn[1]).Box(new Vector3(8f, -1f, z), new Vector3(2.4f, 2.2f + 2f * Hash(i, salt + 2), 3.6f)); continue; }
                        Dressed(of(hewn[i % 3 == 0 ? 1 : 0]), new Vector3(9f, 0f, z), Quaternion.Euler(0f, 90f, 90f + 5f * (Hash(i, salt + 3) - 0.5f)), 3.4f, tall * 0.8f, 5.6f, salt + i);
                        of(dark).Box(new Vector3(8.6f, 0f, z + 2.15f), new Vector3(3f, 6f, 0.5f));
                    }
                    for (int k = 0; k < 4; k++) of(raw).Box(new Vector3(10f + 1.7f * k, (kind % 2 == 0 ? 1f : -1f) * (4.6f + 1.6f * k), 1.5f * k - 2f), new Vector3(3.4f, 3.4f, 27f - 3f * k), Quaternion.Euler(0f, 2f * k, 0f));
                    // Wedge holes along the next line to be split.
                    for (int i = 0; i < 16; i++) of(dark).Box(new Vector3(8.2f + 0.02f * i, (kind % 2 == 0 ? 3.2f : -3.2f), -13f + 1.7f * i), new Vector3(0.5f, 0.5f, 0.7f));
                });
                Mesh rock = StagePlace.Crag(60 + n, 4, 7, 4);
                Part(bed, "Mother Rock", rock, raw, new Vector3(17f, 0f, 0f), new Vector3(40f * n, 0f, 25f * n), new Vector3(11f, 13f, 19f));
            }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Flank(Pick(beds, i), i * 2.4f + 0.7f, 15f + 8f * Hash(i, 1945), (i + 0.5f) * Span / 9f, 0.85f + 0.5f * Hash(i, 1946));

            StoneCircle();

            // Finished ones, lying where they were let go, and the chips.
            var loose = new Transform[3];
            await Slices.Breath;
            for (int n = 0; n < loose.Length; n++) { int seed = 1950 + n * 3; loose[n] = Model("Cut Stone", of => Dressed(of(hewn[seed % 2]), new Vector3(0f, -7f, 0f), Quaternion.identity, 4.6f, 14f, 1.9f, seed)); }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Adrift(Pick(loose, i), i * 2.4f + 1.9f, 14f + 9f * Hash(i, 1960), (i + 0.2f) * Span / 9f, 0.8f + 0.5f * Hash(i, 1961), new Vector3(Hash(i, 1962), Hash(i, 1963), Hash(i, 1964)) * 360f, new Vector3(3f, 5f, 2f) * (Hash(i, 1965) - 0.5f));
            await Slices.Breath;
            for (int i = 0; i < 40; i++)
                Stream("Chip", StagePlace.Crag(70 + i % 5, 2, 9, 0), i % 3 == 0 ? hewn[1] : raw, Around(i * 2.4f, 14.5f + 16f * Hash(i, 1966) * Hash(i, 1967), Back + (i + Hash(i, 1968)) * Span / 40f), new Vector3(Hash(i, 1969), Hash(i, 1970), 0f) * 360f, Vector3.one * (0.4f + 1f * Hash(i, 1971)), new Vector3(10f, 14f, 6f) * (Hash(i, 1972) - 0.5f));
            Specks(60, Shine(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.7f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 26f, 1f, 1974);
        }

        /// <summary>A circle of them set up on a hill of its own, lintels on some. The lane goes by over the edge of it.</summary>
        void StoneCircle()
        {
            Material[] hewn = Hewn();
            Transform hill = Model("Stone Circle", of =>
            {
                const int n = 22;
                Vector3 On(float i, float r, float y) { float a = i * Tunnel.TwoPi / n; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * 0.8f); }
                for (int i = 0; i < n; i++)
                {
                    float a = i * Tunnel.TwoPi / n, tall = 21f + 3f * Hash(i, 1980);
                    if (i == 4 || i == 13) { Dressed(of(hewn[0]), On(i, 44f, -10f), Quaternion.Euler(76f, -a * Mathf.Rad2Deg + 60f, 0f), 7f, tall, 4f, 1981 + i); continue; }
                    Dressed(of(hewn[0]), On(i, 41f, -11f), Quaternion.Euler(3f * (Hash(i, 1982) - 0.5f), 90f - a * Mathf.Rad2Deg, 5f * (Hash(i, 1983) - 0.5f)), 7.4f, tall, 4f, 1981 + i);
                    if (Hash(i, 1984) > 0.42f && i != 3 && i != 12)
                    {
                        Vector3 p = On(i, 41f, 11f), q = On(i + 1f, 41f, 11f), d = q - p;
                        Dressed(of(hewn[0]), p - d * 0.14f, Quaternion.LookRotation(Vector3.Cross(d, Vector3.up), d), 3.6f, d.magnitude * 1.28f, 4.4f, 2010 + i, 0f);
                    }
                }
                // Five greater ones within, in pairs.
                for (int i = 0; i < 5; i++)
                {
                    float at = 2.75f + i * 4.4f + 0.6f;
                    for (int e = -1; e <= 1; e += 2) Dressed(of(hewn[0]), On(at + e * 0.75f, 23f, -11f), Quaternion.Euler(0f, 90f - at * 360f / n, 0f), 5.4f, 28f, 3.6f, 2040 + i * 2 + e);
                    Vector3 p = On(at - 1.2f, 23f, 17f), d = On(at + 1.2f, 23f, 17f) - p;
                    Dressed(of(hewn[0]), p, Quaternion.LookRotation(Vector3.Cross(d, Vector3.up), d), 3.8f, d.magnitude, 4.2f, 2060 + i, 0f);
                }
            });
            Part(hill, "Hill", StagePlace.Crag(90, 5, 3, 6), Raw(), new Vector3(0f, -29f, 0f), Vector3.zero, new Vector3(62f, 20f, 48f));
            Set(hill, new Vector2(-23f, -40f), Span / 9f, new Vector3(-8f, 0f, -9f), 0.56f);
        }

        // ---------------------------------------------------------------- the doorway and the Lintelled Way

        /// <summary>The way in: two uprights and the stone across them, filling the view, and a wall of others to either side.</summary>
        async void Doorway()
        {
            Material[] hewn = Hewn(0.95f);
            Material glyph = Shine(t => Color.Lerp(t.Rock, t.Accent, 0.8f) * 0.95f);
            await Slices.Breath;
            Portal(Model("Doorway", of =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    Dressed(of(hewn[0]), new Vector3(e * 20.5f, -34f, 0f), Quaternion.Euler(0f, 0f, e * -1.2f), 12f, 51f, 8f, 2070 + e, 0.1f);
                    Spiral(of(glyph), new Vector3(e * 20.6f, 4f, -4.1f), Vector3.back, Vector3.up, 3.4f, 3.4f, 0.24f);
                    Spiral(of(glyph), new Vector3(e * 20.6f, -11f, -4.15f), Vector3.back, Vector3.up, 2.3f, 2.6f, 0.2f);
                    for (int i = 0; i < 4; i++) Dressed(of(hewn[(i + 1) % 2]), new Vector3(e * (32f + 9.6f * i), -34f, 1.5f + i), Quaternion.Euler(2f * i, 0f, -e * 2f * Hash(i, 2075)), 9f, 47f - 7f * i, 6.5f, 2080 + i * 2 + e);
                }
                Dressed(of(hewn[1]), new Vector3(-30f, 20.6f, 0f), Quaternion.Euler(0f, 0f, -90f), 10f, 60f, 9.4f, 2095, 0f);
                Dressed(of(hewn[0]), new Vector3(-24f, -20.5f, 0f), Quaternion.Euler(0f, 0f, -90f), 9f, 48f, 10f, 2096, 0f);
                for (int i = -2; i <= 2; i++) if (i != 0) Spiral(of(glyph), new Vector3(i * 6.4f, 21.2f, -4.85f), Vector3.back, i % 2 == 0 ? Vector3.up : Vector3.down, 2f, 2.4f, 0.2f);
            }));
        }

        async void LintelledWay()
        {
            Material[] hewn = Hewn();
            Material raw = Raw(), glyph = Shine(t => Color.Lerp(t.Rock, t.Accent, 0.8f) * 0.8f);
            // The way itself: paving of great slabs below, sunk and tilted, with grit washed between.
            const float period = Span * 0.5f;
            Transform floor = Node("Paving", Vector3.zero);
            Sculpt a0 = new Sculpt(), b0 = new Sculpt();
            const int rows = 13;
            await Slices.Breath;
            for (int r = 0; r < rows; r++)
                for (int c = -3; c <= 3; c++)
                {
                    int k = r * 7 + c + 3;
                    if (Hash(k, 2100) < 0.1f) continue;
                    float z = (r + 0.5f * (Mathf.Abs(c) % 2)) * period / rows, y = -20.6f - 1.4f * Hash(k, 2101) - 0.03f * c * c * c * c * 0.6f;
                    (Hash(k, 2102) > 0.7f ? b0 : a0).Box(new Vector3(c * 7.6f + 0.8f * (Hash(k, 2103) - 0.5f), y, z), new Vector3(7f, 1.8f, period / rows * 0.92f), Quaternion.Euler(5f * (Hash(k, 2104) - 0.5f), 4f * (Hash(k, 2105) - 0.5f), 5f * (Hash(k, 2106) - 0.5f)));
                }
            await Slices.Breath;
            Part(floor, "Paving", a0.Done("paving"), hewn[0], Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(floor, "Paving", b0.Done("paving"), hewn[1], Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Strew(floor, period);

            // Uprights two and two, a beam across every pair. The lines are cut on the sides one sees coming.
            var gates = new Transform[4];
            for (int n = 0; n < gates.Length; n++)
            {
                await Slices.Breath;
                int salt = 2110 + n * 7, kind = n;
                gates[n] = Model("Three Stones", of =>
                {
                    for (int e = -1; e <= 1; e += 2)
                    {
                        Dressed(of(hewn[(kind + (e + 1) / 2) % 2]), new Vector3(e * 17.6f, -24f, 0f), Quaternion.Euler(0f, 2f * (Hash(e + 2, salt) - 0.5f), e * -0.9f), 5.6f, 40f, 4.4f, salt + e, 0.08f);
                        float y = 5f - 9f * Hash(e + 4, salt);
                        Spiral(of(glyph), new Vector3(e * 17.7f, y, -2.3f), Vector3.back, Vector3.up, 1.7f, 2.7f, 0.15f);
                        for (int i = 0; i < 5; i++) of(glyph).Box(new Vector3(e * 17.7f, y - 4.6f - 0.8f * i, -2.26f), new Vector3(2.4f - 0.36f * i, 0.14f, 0.14f));
                    }
                    // One of them has lost its beam, or half of it.
                    if (kind != 3) Dressed(of(hewn[kind % 2]), new Vector3(-22.5f, 18f, 0f), Quaternion.Euler(0f, 0f, -90f - 1.5f * (Hash(1, salt) - 0.5f)), 5f, 45f, 5.4f, salt + 5, 0f);
                    else Dressed(of(hewn[0]), new Vector3(-22.5f, 18f, 0f), Quaternion.Euler(0f, 4f, -86f), 5f, 17f, 5.4f, salt + 5, 0f);
                });
            }
            const int many = 10;
            for (int i = 0; i < many; i++)
            {
                await Slices.Breath;
                Transform t = Pick(gates, i);
                t.localScale = new Vector3(i % 8 < 4 ? 1f : -1f, 1f, 1f);
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / many)));
            }
            // Beyond them on both sides, outliers and fallen ones, and lamps of cupped stone nobody has lit.
            var outer = new Transform[3];
            for (int n = 0; n < outer.Length; n++)
            {
                await Slices.Breath;
                int seed = 2140 + n * 4;
                outer[n] = Model("Outlier", of =>
                {
                    Dressed(of(hewn[seed / 4 % 2]), new Vector3(6f, -16f, 0f), Quaternion.Euler(4f, 20f * (Hash(seed, 1) - 0.5f), -5f), 7f, 30f, 4f, seed);
                    Spiral(of(glyph), new Vector3(5.6f, 4f, -2.3f), Vector3.back, Vector3.up, 1.8f, 2.6f, 0.17f);
                    of(raw).Lump(new Vector3(6f, -18f, 0f), new Vector3(8f, 5f, 7f), Quaternion.identity, 0.2f, 10, 7);
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Beside(Pick(outer, i), i % 2 * 2f - 1f, 6f * (Hash(i, 2155) - 0.5f), 46f + 12f * Hash(i, 2156), (i + 0.3f) * Span / 8f, 1.1f + 0.4f * Hash(i, 2157));
            Specks(70, Shine(t => t.Accent * 0.8f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 24f, 0.96f, 2160);
        }

        // ---------------------------------------------------------------- the millstone and the Barrow

        /// <summary>The way in: the stone that closed it, round as a millstone, bands and spirals cut all over its face, and its middle bored through.</summary>
        async void Millstone()
        {
            Material[] face = { Solid(t => new Color(0.24f, 0.22f, 0.235f), 0.06f, Surface.Rock, 11f), Solid(t => new Color(0.17f, 0.155f, 0.165f), 0.05f, Surface.Rock, 9f), Solid(t => new Color(0.1f, 0.09f, 0.1f), 0.04f, Surface.Rock, 6f) };
            Material glyph = Shine(t => Mint * 0.6f), moss = Solid(t => new Color(0.115f, 0.12f, 0.092f), 0.03f, Surface.Rock, 4f), earth = Solid(t => new Color(0.17f, 0.13f, 0.11f), 0.04f, Surface.Rock, 10f);
            Transform g = Node("Millstone", Vector3.zero);
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 15f + 1.4f * Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 3f) + 0.25f * Mathf.Sin(a * 13f), a => 41f, -5f, 5f, 72, 0.12f, 3, (a, r, f) => f == 0 ? 2 : r > 30f || r < 19f ? 0 : 1);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Stone", made[i], face[i], Vector3.zero, Vector3.zero);
            Sculpt band = new Sculpt(), lines = new Sculpt(), green = new Sculpt(), soil = new Sculpt();
            const int n = 72;
            for (int i = 0; i < n; i++)
            {
                await Slices.Breath;
                float a = i * Tunnel.TwoPi / n, b = (i + 1) * Tunnel.TwoPi / n;
                band.Face(Around(a, 41f, -5f), Around(b, 41f, -5f), Around(b, 41f, 5f), Around(a, 41f, 5f), Around(a, 1f, 0f));
                foreach (float r in new[] { 19.4f, 29.8f, 38.6f }) band.Beam(Around(a, r, -5.2f), Around(b, r, -5.2f), 0.8f);
                if (Hash(i, 2250) > 0.18f) lines.Beam(Around(a, 18.2f, -5.3f), Around(b, 18.2f, -5.3f), 0.18f);
                if (i % 3 == 0 && Hash(i, 2251) > 0.2f) lines.Beam(Around(a, 31.4f, -5.25f), Around(a, 37f, -5.25f), 0.22f);
                // Moss on every upward face of it.
                if (Mathf.Sin(a) > 0.2f && i % 2 == 0) green.Lump(Around(a, 41f, -2f + 4f * Hash(i, 2252)), new Vector3(2.4f, 1f, 4f + 2f * Hash(i, 2253)), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f), 0.19f, 9, 6);
            }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) { float a = i * Tunnel.TwoPi / 9f + 0.2f; Spiral(lines, Around(a, 24.6f, -5.3f), Vector3.back, Around(a, 1f, 0f), 3.4f, 3f, 0.22f); }
            await Slices.Breath;
            for (int i = 0; i < 26; i++) { float a = Mathf.PI * (1.08f + 0.84f * i / 25f); soil.Lump(Around(a, 47f + 5f * Hash(i, 2254), 3f * Hash(i, 2255)), new Vector3(9f, 8f, 9f), Quaternion.Euler(0f, 0f, 90f * Hash(i, 2256)), 0.2f, 9, 6); }
            await Slices.Breath;
            MeshKit.Child(g, "Bands", band.Done("bands"), face[0], Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Lines", lines.Done("cut lines"), glyph, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Moss", green.Done("moss"), moss, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Earth", soil.Done("earth"), earth, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            Portal(g);
        }

        async void Barrow()
        {
            Material[] hewn = Hewn(0.86f);
            Material earth = Solid(t => Color.Lerp(t.Rock, new Color(0.34f, 0.25f, 0.2f), 0.75f) * 0.42f, 0.04f, Surface.Rock, 14f), moss = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.31f, 0.23f), 0.75f) * 0.32f, 0.03f, Surface.Rock, 4f), root = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.22f, 0.17f), 0.7f) * 0.4f, 0.05f);
            // Leaning stones, deep in earth that came with them, moss on their backs.
            var old = new Transform[5];
            for (int n = 0; n < old.Length; n++)
            {
                await Slices.Breath;
                int salt = 2260 + n * 8, kind = n;
                old[n] = Model("Old Stone", of =>
                {
                    for (int k = 0; k < 2 + kind % 2; k++)
                    {
                        Quaternion q = Quaternion.Euler(24f * (Hash(k, salt) - 0.5f), 90f + 50f * (Hash(k, salt + 1) - 0.5f), 62f + 44f * Hash(k, salt + 2));
                        var foot = new Vector3(13f, 3f * (k - 0.5f), 7f * (k - 0.8f));
                        float wide = 5f + 2f * Hash(k, salt + 3), tall = 13f + 5f * Hash(k, salt + 4), deep = 2.6f + Hash(k, salt + 5);
                        Dressed(of(hewn[(k + kind) % 2]), foot, q, wide, tall, deep, salt + k);
                        for (int i = 0; i < 6; i++) of(moss).Lump(foot + q * new Vector3(wide * 0.34f * (Hash(i, salt + 6) * 2f - 1f), tall * (0.12f + 0.15f * i), deep * 0.46f), new Vector3(1.5f + Hash(i, salt + 7), 1.9f + Hash(i, salt + 1), 0.45f), q, 0.19f, 9, 6);
                    }
                    for (int i = 0; i < 6; i++) of(i % 3 == 2 ? moss : earth).Lump(new Vector3(15f + 2f * Hash(i, salt + 2), 7f * (Hash(i, salt + 3) - 0.5f), 4f * (i - 2.5f)), new Vector3(5f, 6f, 4.6f), Quaternion.Euler(0f, 0f, 60f * Hash(i, salt)), 0.2f, 10, 7);
                    // Roots through the soil, let go at the ends.
                    for (int i = 0; i < 7; i++)
                    {
                        var p = new Vector3[6]; var r = new float[6];
                        float z = 4f * (i - 3f), y = 5f * (Hash(i, salt + 4) - 0.5f);
                        for (int k = 0; k < 6; k++) { p[k] = new Vector3(14f - 1.5f * k, y + 0.8f * Mathf.Sin(k * 1.4f + i), z + 0.7f * Mathf.Cos(k * 1.1f + i * 2f)); r[k] = 0.42f * (1f - k / 5.5f); }
                        of(root).Tube(p, r, 6);
                    }
                }, moss, earth);
            }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Flank(Pick(old, i), i * 2.4f + 0.5f, 14.5f + 10f * Hash(i, 2310), (i + 0.5f) * Span / 12f, 0.9f + 0.45f * Hash(i, 2311));
            EmptyBed(earth, hewn[0]);
            var clods = new Transform[3];
            await Slices.Breath;
            for (int n = 0; n < clods.Length; n++) { int salt = 2314 + n * 3; clods[n] = Model("Clod", of => { for (int k = 0; k < 4; k++) of(k == 1 ? moss : earth).Lump(1.1f * new Vector3(Hash(k, salt) - 0.5f, Hash(k, salt + 1) - 0.5f, Hash(k, salt + 2) - 0.5f), new Vector3(1.1f, 0.8f, 1f), Quaternion.Euler(0f, 90f * k, 40f * k), 0.25f, 8, 6); }, moss, earth); }
            await Slices.Breath;
            for (int i = 0; i < 26; i++) Adrift(Pick(clods, i), i * 2.4f + 1f, 13.6f + 14f * Hash(i, 2330) * Hash(i, 2331), (i + Hash(i, 2332)) * Span / 26f, 0.4f + 0.6f * Hash(i, 2333), new Vector3(Hash(i, 2334), Hash(i, 2335), 0f) * 360f, new Vector3(6f, 9f, 4f) * (Hash(i, 2336) - 0.5f));
            Specks(80, Shine(t => Color.Lerp(t.Rock, Color.white, 0.2f) * 0.55f), new Vector3(0.05f, 0.04f, 0.05f), new Vector3(30f, 20f, 0f), 26f, 0.97f, 2338);
        }

        /// <summary>The mound laid open under the lane: a ring of raised earth, stones round the edge of it fallen outward, and nothing in the bed.</summary>
        void EmptyBed(Material earth, Material hewn)
        {
            const int around = 72, across = 14;
            float High(float a, float u) => u < 0.42f ? -17f * (1f - Mathf.Pow(u / 0.42f, 2.4f)) : 8f * Mathf.Sin((u - 0.42f) / 0.58f * Mathf.PI * 0.86f + 0.2f) - 14f * Mathf.Pow(Mathf.Max(0f, u - 0.6f) / 0.4f, 1.6f);
            Mesh mound = Modelling.Sheet("mound", around, across, (i, j) =>
            {
                float a = i % around * Tunnel.TwoPi / around, u = 0.05f + 0.95f * j / across, r = 68f * u * (1f + 0.07f * Mathf.Sin(a * 3f + 1f));
                float rough = 2.4f * Modelling.Noise(new Vector3(Mathf.Cos(a) * u * 5f, 0f, Mathf.Sin(a) * u * 5f), 9f);
                return new Vector3(Mathf.Cos(a) * r, High(a, u) + rough, Mathf.Sin(a) * r * 0.78f);
            }, Vector3.up);
            Transform bed = Model("Empty Bed", of =>
            {
                for (int i = 0; i < 19; i++)
                {
                    float a = (i + 0.4f * Hash(i, 2340)) * Tunnel.TwoPi / 19f, far = 41f + 4f * Hash(i, 2341), fall = i % 5 == 2 ? 78f : 12f + 26f * Hash(i, 2342);
                    Dressed(of(hewn), new Vector3(Mathf.Cos(a) * far, 3f, Mathf.Sin(a) * far * 0.78f), Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f) * Quaternion.Euler(fall, 0f, 8f * (Hash(i, 2343) - 0.5f)), 6f, 17f + 6f * Hash(i, 2344), 3.4f, 2345 + i);
                }
                // The ground it came away from, broken off all round under the edge.
                for (int i = 0; i < 26; i++)
                {
                    float a = i * Tunnel.TwoPi / 26f, r = 60f + 4f * Hash(i, 2370);
                    of(earth).Lump(new Vector3(Mathf.Cos(a) * r, -15f - 3f * Hash(i, 2371), Mathf.Sin(a) * r * 0.78f), new Vector3(11f, 9f, 11f), Quaternion.Euler(0f, 70f * i, 20f * Hash(i, 2372)), 0.22f, 10, 7);
                }
            }, earth);
            Part(bed, "Mound", mound, earth, Vector3.zero, Vector3.zero, Vector3.one);
            Set(bed, new Vector2(12f, -40f), Span * 0.5f, new Vector3(-7f, 0f, 6f), 0.56f);
        }
    }
}
