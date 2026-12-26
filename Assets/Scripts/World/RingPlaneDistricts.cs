using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 7's way through the rings in three stretches (RSG-T253). First the marked gap between the two sheets of ice. Then
    /// the shepherd moon's wake, where its pull has thrown the ring up into standing breakers and worn the ice under the lane
    /// thin, and out from under the moon itself, hung low over the lane. Last, on the planet's night side, the wreckers' yard: hulls hauled in to the ice and
    /// cut down to their frames. The other stages here keep the gap alone. The planet is one and the same in all of them.
    /// </summary>
    public sealed partial class RingPlane
    {
        const int Wreckers = 7, Cuts = 44;
        const float Period = Span * 0.5f;
        District gap;
        District[] stripped;
        readonly Material[] torch = new Material[3];
        Material work;
        Color airTone;

        void Choose(Theme t)
        {
            gap ??= Found(new District { Name = "The Clear Gap", Build = Gap })[0];
            airTone = Color.Lerp(t.Accent, Color.Lerp(t.Fog, Color.white, 0.5f), 0.5f) * 1.6f;
            weather.SetColor(BaseColor, Color.white);
            if (t.Stage != Wreckers) { Fly(t, gap); return; }
            stripped ??= Found(
                new District
                {
                    Name = "The Shepherd's Wake", From = 0.3f, Build = Wake, Gate = Arch,
                    Look = l =>
                    {
                        l.Rock = new Color(0.34f, 0.38f, 0.44f); l.Accent = new Color(0.7f, 0.9f, 1f);
                        l.Fog = new Color(0.17f, 0.25f, 0.37f); l.Background = new Color(0.05f, 0.085f, 0.15f);
                    },
                    Air = new Surrounds.Place { Banks = 26, Thick = 0.24f, Size = 30f, Pale = 0.4f, From = 0f, To = 180f }
                },
                new District
                {
                    // It has the towed wrecks and the salvage ship: the stage's own second half.
                    Name = "The Breakers' Yard", From = 0.62f, Build = Yard, Gate = Section,
                    Look = l =>
                    {
                        l.Rock = new Color(0.215f, 0.19f, 0.18f); l.Accent = new Color(1f, 0.6f, 0.25f);
                        l.Fog = new Color(0.085f, 0.08f, 0.105f); l.Background = new Color(0.024f, 0.025f, 0.045f);
                        l.FogEnd = 180f;
                    },
                    Air = new Surrounds.Place { Banks = 30, Thick = 0.3f, Size = 26f, Tint = 0.3f, From = 190f, To = 350f }
                });
            Fly(t, gap, stripped[0], stripped[1]);
        }

        /// <summary>What moves outside the gap, and the light on the planet.</summary>
        void Beyond(float dt)
        {
            if (stripped == null || Stretches.Count == 1) return;
            // The yard is on the night side: the planet goes dark as it comes up.
            float night = Share(stripped[1]);
            weather.SetColor(BaseColor, Color.Lerp(Color.white, new Color(0.09f, 0.1f, 0.15f), night));
            airGlow.SetColor(BaseColor, Color.Lerp(airTone, airTone * new Color(0.3f, 0.34f, 0.55f), night));
            for (int i = 0; i < torch.Length; i++)
            {
                // A cutter works for a while and then is moved along.
                float busy = Mathf.PerlinNoise(Clock * 0.35f, i * 5.3f) > 0.42f ? 1f : 0f, arc = 0.5f + 0.5f * Mathf.PerlinNoise(Clock * 23f, i * 3.1f);
                Set(torch[i], Color.Lerp(new Color(1f, 0.42f, 0.12f) * 0.4f, new Color(1f, 0.88f, 0.7f) * 3f * arc, busy));
            }
            Set(work, new Color(1f, 0.8f, 0.52f) * 1.7f);
        }

        Material[] Ices(int n, float dark, float light, float tile, float dull = 0.12f, float clear = 0.62f)
        {
            var m = new Material[n];
            for (int i = 0; i < n; i++) { float u = i / (n - 1f); m[i] = Paint(t => Color.Lerp(Color.Lerp(t.Rock, t.Fog, 0.3f), new Color(0.72f, 0.86f, 0.98f), Mathf.Lerp(dull, clear, u)) * Mathf.Lerp(dark, light, u), 0.12f + 0.08f * u, Surface.Ice, tile); }
            return m;
        }

        // ---------------------------------------------------------------- the wake

        /// <summary>A standing breaker of ring ice, from its foot by the lane up its hollow face, over the curl and down behind: bed upon bed, with a dark seam worn in between.</summary>
        static Vector2[] Breaker(int r, int side)
        {
            float a = r * Tunnel.TwoPi / Cuts, high = 25f + 9f * Mathf.Sin(a * 2f + side) + 5f * Mathf.Sin(a * 3f + 2f), lean = 6f + 4f * Mathf.Sin(a * 2f + side + 0.7f);
            var line = new[]
            {
                new Vector2(20f, -25f), new Vector2(16.9f, -18f), new Vector2(18f, -14.8f), new Vector2(24f, -13f), new Vector2(31f, -9f), new Vector2(36.5f, -2f), new Vector2(39f, 0.32f * high),
                new Vector2(38.5f, 0.62f * high), new Vector2(35.5f, 0.85f * high), new Vector2(38.5f - lean, high), new Vector2(39f, high * 1.03f), new Vector2(47f, 0.75f * high), new Vector2(56f, 0.25f * high), new Vector2(70f, -7f), new Vector2(104f, -13f)
            };
            // Each bed swells and thins by itself along the way, slowly, so no two cuts of it step.
            for (int i = 0; i < line.Length; i++)
            {
                float rough = i < 4 ? 0.3f : 1f;
                line[i] += rough * new Vector2(0.6f + 0.6f * Mathf.Sin(a * (3 + i % 3) + i * 1.9f + side), 0.8f * Mathf.Sin(a * (2 + i % 4) + i * 2.7f));
            }
            var p = new List<Vector2>();
            for (int i = 0; i < line.Length; i++)
            {
                if (!Seamed(i)) { p.Add(line[i]); continue; }
                Vector2 on = (line[i + 1] - line[i - 1]).normalized;
                p.Add(line[i] + (line[i - 1] - line[i]).normalized * 0.45f);
                p.Add(line[i] + new Vector2(on.y, -on.x) * 0.8f);
                p.Add(line[i] + (line[i + 1] - line[i]).normalized * 0.45f);
            }
            for (int i = 0; i < p.Count; i++) p[i] = new Vector2(side * p[i].x, p[i].y);
            return p.ToArray();
        }
        static bool Seamed(int i) => i == 3 || i == 4 || i == 5 || i == 6 || i == 7 || i == 11 || i == 12;
        /// <summary>For each edge of a breaker's outline the bed it is on, or -1 in a seam.</summary>
        static readonly int[] beds = Beds();
        static int[] Beds()
        {
            var all = new List<int>();
            for (int i = 0; i < 15; i++) { if (Seamed(i)) { all.Add(-1); all.Add(-1); } if (i < 14) all.Add(i); }
            return all.ToArray();
        }

        async void Wake()
        {
            Material[] frost = Ices(4, 0.54f, 0.74f, 9f, 0.26f, 0.5f);
            Material glass = Paint(t => Color.Lerp(t.Accent, new Color(0.35f, 0.65f, 0.95f), 0.6f) * 0.48f, 0.34f, Surface.Ice, 7f), seam = Paint(t => Color.Lerp(t.Rock, t.Fog, 0.5f) * 0.3f, 0.08f, Surface.Ice, 9f);
            for (int side = -1; side <= 1; side += 2)
            {
                await Slices.Breath;
                int s = side;
                // Light comes through the thin of the curl; the hollow under it is in shade.
                Length[] wave = Loft("Ice Breaker", Period, Cuts, r => Breaker(r, s), new[] { frost[0], frost[1], frost[2], frost[3], glass, seam },
                    (r, e) => { int b = beds[e]; return b < 0 ? 5 : b == 8 ? 4 : b < 3 ? 2 : b < 8 ? b % 2 : 2 + b % 2; }, side);
                Modelled.Smooth(System.Array.ConvertAll(wave, l => l.Mesh));
            }
            // Blocks thrown off the crests, hanging where they were thrown.
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? -1f : 1f, big = 1.2f + 3.2f * Mathf.Pow(Hash(i, 690), 2f);
                var s = new Sculpt();
                for (int k = 0; k < 4; k++) s.Lump(new Vector3(big * 1.3f * (Hash(i, 691 + k) - 0.5f), big * (Hash(i, 695 + k) - 0.5f), big * 1.6f * (Hash(i, 700 + k) - 0.5f)), new Vector3(big, big * 0.6f, big * 1.2f) * (0.5f + 0.4f * Hash(i, 705 + k)), Quaternion.Euler(k * 50f, i * 40f, k * 25f), 0.24f, 7, 5);
                Transform t = Part(transform, "Thrown Ice", s.Done("Thrown Ice"), frost[1 + i % 3], Vector3.zero, Vector3.zero, Vector3.one);
                Stream(t, new Vector3(side * (22f + 14f * Hash(i, 711)), 15f + 24f * Hash(i, 712), Back + (i + 0.5f) * Span / 26f), new Vector3(4f, 7f, 3f) * (Hash(i, 713) - 0.5f));
            }
            // The floor is only drift ice here. The set piece takes it away by its name, to show the planet.
            var floes = new[] { Floe(16), Floe(18), Floe(22) };
            for (int i = 0; i < Rows; i++)
            {
                await Slices.Breath;
                Transform row = Node("Thin Ice", Vector3.zero);
                for (int l = -3; l <= 3; l++)
                {
                    if (Hash(i, l + 720) < 0.14f) continue;
                    Part(row, "Floe", floes[(i + l + 6) % 3], frost[(i * 2 + l + 9) % 4], new Vector3(l * 4.9f, -15.6f - 0.5f * Hash(i, l + 730), 0f), Vector3.zero, new Vector3(1.05f, -1f, 1f));
                }
                Lay(row, new Vector3(0f, 0f, Back + (i + 0.5f) * Deep), Quaternion.identity);
            }
            // Snow blown off the crests and across the lane, and the planet's light coming up through the ice.
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Wisp(false, i, new Vector3((i % 2 == 0 ? -1f : 1f) * (20f + 8f * Hash(i, 740)), 20f + 9f * Hash(i, 741), (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, (i % 2 == 0 ? -1f : 1f) * 24f), new Vector2(36f, 8f), 0.4f, t => Color.Lerp(t.Fog, Color.white, 0.45f), 1.15f);
            await Slices.Breath;
            for (int i = 0; i < 7; i++) Wisp(true, 0, new Vector3((i % 3 - 1) * 9f, -18f, (i + 0.5f) * Span / 7f), Vector3.zero, new Vector2(46f, 14f), 0.2f, t => new Color(1f, 0.86f, 0.62f));
        }

        async void Arch()
        {
            Material[] frost = Ices(4, 0.56f, 0.68f, 9f, 0.32f, 0.44f);
            Material glass = Paint(t => Color.Lerp(t.Accent, new Color(0.35f, 0.65f, 0.95f), 0.6f) * 0.48f, 0.34f, Surface.Ice, 7f);
            await Slices.Breath;
            Transform g = Through("Ice Arch", frost, (a, u) => 14.5f + 2.6f * Mathf.Abs(Mathf.Sin(a * 2f + 0.5f + u)) + 1.1f * Hash(Mathf.RoundToInt(a * 8f), 750) + 5f * (u - 0.5f) * (u - 0.5f) * 4f, a =>
            {
                float s = Mathf.Sin(a), up = s > 0f ? 33f + 11f * Hash(Mathf.RoundToInt(a * 8f), 751) : 27f;
                return Mathf.Min(95f / Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(a))), up / Mathf.Max(0.02f, Mathf.Abs(s)));
            }, 15f, 54, 5.5f);
            // Meltwater ran down in it and froze again: hangers all round the near lip.
            var s2 = new Sculpt();
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float a = 0.15f + i * (Mathf.PI - 0.3f) / 25f, r = 22f + 1.5f * Hash(i, 752), z = -15f - 3f * Hash(i, 753);
                Vector3 top = Around(a, r, z);
                float drop = Mathf.Min(1.5f + 5f * Hash(i, 754), Mathf.Max(0.5f, top.y - Mathf.Sqrt(Mathf.Max(0f, 15.4f * 15.4f - top.x * top.x))));
                s2.Tube(new[] { top + Vector3.up * 1.5f, top + Vector3.down * drop * 0.5f, top + Vector3.down * drop }, new[] { 0.9f, 0.45f, 0f }, 6);
            }
            await Slices.Breath;
            Part(g, "Icicles", s2.Done("arch-icicles"), glass, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the yard

        /// <summary>A hull laid along the way and cut down to its frames: hoops, stringers and what plate is left. side is where the lane is.</summary>
        static void Carcass(float radius, float length, int seed, Sculpt frame, Sculpt plate, Sculpt hot)
        {
            const int around = 18;
            int hoops = Mathf.RoundToInt(length / 3.2f);
            float Girth(int h) { float u = h / (float)hoops; return radius * (0.62f + 0.38f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(0.12f + 0.8f * u))); }
            Vector3 P(int h, int k, float r) { float a = k * Tunnel.TwoPi / around - Mathf.PI * 0.5f; return new Vector3(Mathf.Cos(a) * Girth(h) * r, Mathf.Sin(a) * Girth(h) * r * 0.92f, (h / (float)hoops - 0.5f) * length); }
            // How far up each side each frame still goes: cut lower toward the end they are working from.
            int Left(int h, int s) => Mathf.Clamp(3 + (int)(8f * (0.35f + 0.65f * h / hoops) * (0.7f + 0.5f * Hash(h / 2, seed + (s > 0 ? 1 : 2)))), 3, around / 2);
            for (int h = 0; h <= hoops; h++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int top = Left(h, s);
                    for (int k = 0; k < top; k++)
                    {
                        frame.Beam(P(h, s * k, 1f), P(h, s * (k + 1), 1f), 0.55f);
                        if (h == hoops) continue;
                        if (k < Left(h + 1, s) && k % 2 == 1) frame.Beam(P(h, s * k, 0.97f), P(h + 1, s * k, 0.97f), 0.3f);
                        if (k < Left(h + 1, s) - 1 && Hash(h * 20 + k, seed + s) > 0.38f + 0.03f * k)
                            plate.Sheet(P(h, s * k, 1.03f), P(h, s * (k + 1), 1.03f), P(h + 1, s * (k + 1), 1.03f), P(h + 1, s * k, 1.03f));
                    }
                    if (Hash(h, seed + s * 7) > 0.72f) hot.Beam(P(h, s * top, 1f), Vector3.Lerp(P(h, s * top, 1f), P(h, s * (top - 1), 1f), 0.35f), 0.62f);
                    // Two decks, while they last.
                    if (h % 2 == 0) for (int d = 0; d < 2; d++) if (top > 4 + d * 3) frame.Beam(P(h, s * (4 + d * 2), 0.98f), new Vector3(0f, P(h, 4 + d * 2, 1f).y, P(h, 0, 1f).z), 0.36f);
                }
            frame.Beam(P(0, 0, 1.04f), P(hoops / 2, 0, 1.04f), 1f).Beam(P(hoops / 2, 0, 1.04f), P(hoops, 0, 1.04f), 1f);
        }

        async void Yard()
        {
            Material[] pan = Ices(2, 0.48f, 0.52f, 11f, 0.2f, 0.28f);
            Material crack = Paint(t => Color.Lerp(t.Rock, t.Fog, 0.5f) * 0.3f, 0.06f, Surface.Ice, 6f);
            Material steel = Paint(t => new Color(0.23f, 0.24f, 0.28f), 0.1f, Surface.Plate, 5f), rust = Paint(t => new Color(0.32f, 0.19f, 0.14f), 0.1f, Surface.Plate, 5f), crane = Paint(t => new Color(0.42f, 0.29f, 0.12f), 0.1f, Surface.Plate, 5f);
            Material[] coat = { Paint(t => new Color(0.33f, 0.35f, 0.38f), 0.1f, Surface.Plate, 7f), Paint(t => new Color(0.36f, 0.22f, 0.17f), 0.1f, Surface.Plate, 7f), Paint(t => new Color(0.2f, 0.27f, 0.32f), 0.1f, Surface.Plate, 7f) };
            await Slices.Breath;
            for (int i = 0; i < torch.Length; i++) torch[i] = Shine(t => t.Accent);
            work = Shine(t => t.Accent * 1.7f);
            // The ring packed hard underfoot, trodden and scored, with a trough down the lane.
            // It lies in long floes frozen edge to edge, one tone to a floe, and the cracks between them wander along the way.
            const int across = 28;
            bool Cracked(int i) => i == 3 || i == 7 || i == 10 || i == 13 || i == 17 || i == 20 || i == 24;
            var floe = new List<int>();
            await Slices.Breath;
            for (int i = 0, k = 0; i < across; i++) { floe.Add(k); if (!Cracked(i)) continue; for (int c = 0; c < 3; c++) floe.Add(-1); floe.Add(++k); }
            await Slices.Breath;
            Length[] ground = Loft("Yard Ice", Period, Cuts, r =>
            {
                var p = new List<Vector2>();
                float a = r * Tunnel.TwoPi / Cuts;
                float Wide(float i) { float e = i * 2f / across - 1f; return e * (52f + 52f * Mathf.Abs(e)); }
                float Level(float x)
                {
                    float far = Mathf.Clamp01((Mathf.Abs(x) - 16f) / 80f);
                    return -18.6f + 1.6f * Ease(12f, 17f, Mathf.Abs(x)) + 15f * far * far + (0.18f + 1.1f * far) * (Mathf.Sin(a * 3f + x * 0.31f) + Mathf.Sin(a * 5f - x * 0.17f + 1f));
                }
                for (int i = 0; i <= across; i++)
                {
                    float x = Wide(i);
                    p.Add(new Vector2(x, Level(x)));
                    if (!Cracked(i)) continue;
                    float cut = Wide(i + 0.5f + 0.22f * Mathf.Sin(a * 2f + i) + 0.09f * Mathf.Sin(a * 7f + i * 3f)), half = 0.32f + 0.16f * Mathf.Sin(a * 4f + i);
                    // One floe rides a little up over the other.
                    p.Add(new Vector2(cut - half, Level(cut) + 0.3f));
                    p.Add(new Vector2(cut - half * 0.4f, Level(cut) - 0.8f));
                    p.Add(new Vector2(cut + half * 0.4f, Level(cut) - 0.8f));
                    p.Add(new Vector2(cut + half, Level(cut)));
                }
                return p.ToArray();
            }, new[] { pan[0], pan[1], crack }, (r, e) => floe[e] < 0 ? 2 : floe[e] % 2, 1f);
            await Slices.Breath;
            Modelled.Smooth(System.Array.ConvertAll(ground, l => l.Mesh));

            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? -1f : 1f, radius = 9f + 4f * Hash(i, 840), length = 34f + 9f * Hash(i, 841);
                var f = new Sculpt();
                var p = new Sculpt();
                var h = new Sculpt();
                Carcass(radius, length, 850 + i * 17, f, p, h);
                // Cradles under it, and tackle to the ice.
                for (int k = -1; k <= 1; k++)
                {
                    float z = k * length * 0.3f;
                    f.Beam(new Vector3(-radius * 0.9f, -radius * 1.05f, z), new Vector3(radius * 0.9f, -radius * 1.05f, z), 1.3f);
                    for (int s = -1; s <= 1; s += 2) f.Beam(new Vector3(s * radius * 0.95f, -radius * 1.05f, z), new Vector3(s * radius * 0.9f, -radius * 0.3f, z), 0.8f);
                }
                Stand(new Vector3(side * (18f + radius * 1.05f), -17f + radius * 1.05f, (i + 0.5f) * Span / 8f), Quaternion.Euler(0f, i % 4 < 2 ? 0f : 180f, 0f), (f.Done("Stripped Hull"), i % 3 == 0 ? rust : steel), (p.Done("Hull Plate"), coat[i % 3]), (h.Done("Cut Edge"), torch[i % 3]));
            }

            // Cranes on the far side of the hulls, their jibs out over the lane, high up.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? 1f : -1f;
                var s = new Sculpt();
                var w = new Sculpt();
                var load = new Sculpt();
                Truss(s, Vector3.zero, new Vector3(0f, 44f, 0f), 4.2f, 3f, 12, 0.5f);
                Vector3 pivot = new Vector3(0f, 41f, 0f), tip = new Vector3(-side * 34f, 45f, 6f), tail = new Vector3(side * 13f, 41f, -2f);
                Truss(s, pivot, tip, 3f, 1.2f, 11, 0.36f);
                Truss(s, pivot, tail, 3f, 2.4f, 4, 0.4f);
                s.Beam(new Vector3(0f, 44f, 0f), new Vector3(0f, 51f, 0f), 0.7f);
                Slung(s, new Vector3(0f, 51f, 0f), tip, 0.4f, 0.14f, 4, 4);
                Slung(s, new Vector3(0f, 51f, 0f), tail, 0.2f, 0.14f, 4, 4);
                s.Box(tail + new Vector3(0f, -2.4f, 0f), new Vector3(4.4f, 4f, 3.6f)).Box(new Vector3(-side * 2.6f, 38.4f, -1.4f), new Vector3(2.8f, 2.8f, 3f));
                w.Box(new Vector3(-side * 3f, 38.8f, -3f), new Vector3(1.7f, 0.9f, 0.2f)).Lump(tip + Vector3.down * 1f, new Vector3(0.5f, 0.4f, 0.5f), Quaternion.identity, 0f);
                // A curved plate on the hook, over the hulls and clear of the lane.
                Vector3 hook = Vector3.Lerp(pivot, tip, 0.42f);
                Slung(s, hook, hook + Vector3.down * 12f, 0f, 0.13f, 2, 4);
                for (int k = 0; k < 5; k++)
                {
                    float a0 = (k - 2.5f) * 0.3f, a1 = a0 + 0.3f;
                    Vector3 A(float a, float z) => hook + new Vector3(Mathf.Sin(a) * 6f, -19f + Mathf.Cos(a) * 6f, z);
                    load.Sheet(A(a0, -3.5f), A(a1, -3.5f), A(a1, 3.5f), A(a0, 3.5f));
                }
                Stand(new Vector3(side * 50f, -16f, (i + 0.8f) * Span / 6f), Quaternion.identity, (s.Done("Yard Crane"), crane), (w.Done("Crane Lamps"), work), (load.Done("Lifted Plate"), coat[i % 3]));
            }

            // What has been cut off, sorted: plate in stacks, pipe in bundles, drums of cable; and lamps on poles to do it by.
            for (int i = 0; i < 24; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? -1f : 1f, z = (i + 0.4f) * Span / 24f;
                var s = new Sculpt();
                int kind = i / 2 % 3;
                if (kind == 0) for (int k = 0; k < 7; k++) s.Box(new Vector3(0.4f * (Hash(i, 860 + k) - 0.5f), 0.2f + k * 0.34f, 0.8f * (Hash(i, 870 + k) - 0.5f)), new Vector3(3f, 0.16f, 5.4f), Quaternion.Euler(0f, 14f * (Hash(i, 880 + k) - 0.5f), 0f));
                else if (kind == 1) for (int k = 0; k < 9; k++) { Vector3 p = new Vector3((k < 4 ? k - 1.5f : k < 7 ? k - 5f : k - 7.5f) * 0.86f, 0.4f + (k < 4 ? 0f : k < 7 ? 0.74f : 1.48f), 0f); s.Tube(new[] { p + Vector3.back * (3f + Hash(i, 890 + k)), p + Vector3.forward * (3f + Hash(i, 900 + k)) }, new[] { 0.42f, 0.42f }, 9); }
                else s.Lathe(new[] { new Vector2(0.4f, -1.4f), new Vector2(1.7f, -1.4f), new Vector2(1.7f, -1.15f), new Vector2(1.25f, -1.1f), new Vector2(1.25f, 1.1f), new Vector2(1.7f, 1.15f), new Vector2(1.7f, 1.4f), new Vector2(0.4f, 1.4f) }, 16, new Vector3(0f, 1.7f, 0f), Quaternion.Euler(0f, 0f, 90f));
                Stand(new Vector3(side * (15.6f + Hash(i, 910)), -17.2f, z), Quaternion.Euler(0f, 20f * (Hash(i, 911) - 0.5f), 0f), (s.Done("Sorted Scrap"), kind == 0 ? coat[i % 3] : kind == 1 ? rust : steel));
                if (i % 3 != 0) continue;
                var pole = new Sculpt();
                var lamp = new Sculpt();
                pole.Beam(Vector3.zero, new Vector3(0f, 10f, 0f), 0.3f).Beam(new Vector3(-1.5f, 0f, 0f), new Vector3(0f, 3f, 0f), 0.2f).Beam(new Vector3(1.5f, 0f, 0f), new Vector3(0f, 3f, 0f), 0.2f).Box(new Vector3(0f, 10.2f, 0f), new Vector3(2.4f, 0.8f, 0.6f));
                for (int k = -1; k <= 1; k++) lamp.Box(new Vector3(k * 0.75f, 10.2f, -0.36f), new Vector3(0.58f, 0.5f, 0.12f));
                Stand(new Vector3(side * 17.6f, -17f, z + 5f), Quaternion.Euler(0f, side * 24f, 0f), (pole.Done("Lamp Pole"), steel), (lamp.Done("Lamp Pole Light"), work));
                Wisp(true, 0, new Vector3(side * 17.4f, -7f, z + 4.4f), Vector3.zero, new Vector2(11f, 11f), 0.42f, t => new Color(1f, 0.78f, 0.5f));
            }
            // Hawsers across from post to post, over the lane, to haul the hulls in by.
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                var s = new Sculpt();
                Vector3 a = new Vector3(-46f, 24f + 5f * Hash(i, 920), 0f), b = new Vector3(46f, 24f + 5f * Hash(i, 921), 8f);
                for (int k = 0; k < 2; k++) Slung(s, a, b + Vector3.down * (2f * k), 4.5f - k * 2f, 0.2f, 12, 5);
                foreach (Vector3 top in new[] { a, b }) Truss(s, new Vector3(top.x, -16f, top.z), top + Vector3.up, 2.4f, 1.2f, 9, 0.34f);
                Stand(new Vector3(0f, 0f, (i + 0.25f) * Span / 7f), Quaternion.identity, (s.Done("Hawser"), steel));
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Wisp(false, i, new Vector3((i % 3 - 1) * 15f, -16f, (i + 0.5f) * Span / 10f), Vector3.zero, new Vector2(44f, 9f), 0.4f, t => Color.Lerp(t.Fog, t.Accent, 0.2f) * 1.5f);
        }

        /// <summary>The shepherd itself, hung low over the lane: a battered moon, bowls with their rims thrown up all over it, and the ice it draws up off the crests on either hand.</summary>
        void Shepherd()
        {
            Transform n = Node("The Shepherd", Vector3.zero), m = Joint(n, new Vector3(-13f, 57f, 0f));
            m.localRotation = Quaternion.Euler(20f, 40f, 14f);
            m.localScale = new Vector3(21f, 19f, 20f);
            Material ground = Paint(t => new Color(0.42f, 0.42f, 0.43f), 0.1f), ice = Paint(t => new Color(0.34f, 0.42f, 0.5f), 0.14f, Surface.Ice, 7f);
            const int around = 120, up = 64;
            var pit = new Vector3[54];
            var wide = new float[pit.Length];
            for (int i = 0; i < pit.Length; i++)
            {
                float a = Hash(i, 761) * Tunnel.TwoPi, y = 2f * Hash(i, 760) - 1f, r = Mathf.Sqrt(1f - y * y);
                pit[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                wide[i] = 0.09f + 0.24f * Mathf.Pow(Hash(i, 762), 4f);
            }
            pit[0] = new Vector3(0.3f, -0.72f, -0.62f).normalized;      // the great one, on the side you see
            wide[0] = 0.5f;
            Mesh ball = Modelling.Sheet("Shepherd", around, up, (i, j) =>
            {
                float a = i % around * Tunnel.TwoPi / around, b = Mathf.PI * (j + 0.02f) / (up + 0.04f), lift;
                var d = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                lift = 0.05f * Modelling.Noise(d * 1.9f, 27f) + 0.018f * Modelling.Noise(d * 6f, 35f);
                for (int k = 0; k < pit.Length; k++)
                {
                    float u = Vector3.Distance(d, pit[k]) / wide[k];
                    if (u < 1f) lift += wide[k] * 0.2f * (u * u - 0.75f); else if (u < 1.8f) lift += wide[k] * 0.0625f * (1.8f - u);
                }
                return d * (1f + lift);
            }, Vector3.back);
            // A sheet turns every face of itself to the viewer; a ball's go outward.
            Vector3[] v = ball.vertices;
            int[] faces = ball.triangles;
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 p = v[faces[i]], q = v[faces[i + 1]], w = v[faces[i + 2]];
                if (Vector3.Dot(Vector3.Cross(q - p, w - p), p + q + w) < 0f) (faces[i + 1], faces[i + 2]) = (faces[i + 2], faces[i + 1]);
            }
            ball.triangles = faces;
            ball.RecalculateNormals();
            Part(m, "Ground", OuterRelay.Closed(ball, around), ground, Vector3.zero, Vector3.zero, Vector3.one);
            var drag = new Sculpt();
            for (int i = 0; i < 70; i++)
            {
                float side = i % 2 * 2f - 1f, u = Hash(i, 780), size = 0.3f + 1.5f * Mathf.Pow(Hash(i, 782), 3f) * (1.2f - u);
                Vector3 p = Vector3.Lerp(new Vector3(side * 36f, 37f, 0f), new Vector3(-13f + side * 21f, 52f, 0f), u) + new Vector3(3f * (Hash(i, 783) - 0.5f), 4f * u * (1f - u) + 3f * (Hash(i, 784) - 0.5f), 34f * (Hash(i, 781) - 0.5f) * (1.1f - u));
                drag.Lump(p, new Vector3(size * 1.5f, size, size), Quaternion.Euler(0f, 40f * i, i * 31f), 0.19f, 7, 5);
            }
            Part(n, "Drawn Ice", drag.Done("drawn-ice"), ice, Vector3.zero, Vector3.zero, Vector3.one);
            Portal(n, -62f);
        }

        /// <summary>The way into the yard: a slice of a great hull, sawn off at both ends and frozen in where it was dropped.</summary>
        async void Section()
        {
            Material[] plate = { Paint(t => new Color(0.13f, 0.14f, 0.17f), 0.1f, Surface.Plate, 8f), Paint(t => new Color(0.2f, 0.21f, 0.25f), 0.1f, Surface.Plate, 8f), Paint(t => new Color(0.28f, 0.2f, 0.17f), 0.1f, Surface.Plate, 8f) };
            Material skin = Paint(t => new Color(0.34f, 0.37f, 0.42f), 0.1f, Surface.Plate, 9f), steel = Paint(t => new Color(0.22f, 0.23f, 0.27f), 0.1f, Surface.Plate, 5f), hot = Shine(t => t.Accent * 1.5f), lit = Shine(t => new Color(1f, 0.8f, 0.52f) * 1.6f);
            Material[] ice = Ices(3, 0.4f, 0.62f, 11f);
            const float hull = 34f;
            await Slices.Breath;
            Transform g = Through("Hull Section", plate, (a, u) => 15.4f, a => hull, 11f, 48, 0.5f);
            var s = new Sculpt();
            var o = new Sculpt();
            var h = new Sculpt();
            var l = new Sculpt();
            o.Lathe(new[] { new Vector2(hull, -13f), new Vector2(hull + 0.8f, -12.6f), new Vector2(hull + 0.8f, 12.6f), new Vector2(hull, 13f) }, 48, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            await Slices.Breath;
            for (int k = -2; k <= 2; k++) s.Lathe(new[] { new Vector2(15.6f, -0.4f), new Vector2(14.7f, -0.3f), new Vector2(14.7f, 0.3f), new Vector2(15.6f, 0.4f) }, 40, new Vector3(0f, 0f, k * 4.6f), Quaternion.Euler(90f, 0f, 0f));
            for (int face = -1; face <= 1; face += 2)
            {
                await Slices.Breath;
                // Its decks and frames, seen in the cut.
                for (int d = -5; d <= 5; d++)
                {
                    float y = d * 5.6f, x1 = Mathf.Sqrt(hull * hull - y * y), x0 = Mathf.Abs(y) < 16.4f ? Mathf.Sqrt(16.4f * 16.4f - y * y) : 0f;
                    for (int e = -1; e <= 1; e += 2) s.Beam(new Vector3(e * x0, y, face * 12.4f), new Vector3(e * x1, y, face * 12.4f), 0.8f);
                    for (int w = 0; w < 6; w++) { float x = Mathf.Lerp(x0, x1, (w + 0.5f) / 6f) * (w % 2 == 0 ? 1f : -1f); if (Hash(d + 9, w + 940 + face) > 0.8f) l.Box(new Vector3(x, y + 2.4f, face * 12f), new Vector3(1.3f, 0.7f, 0.3f)); }
                }
                for (int i = 0; i < 24; i++) { float a = i * Tunnel.TwoPi / 24f; s.Beam(Around(a, 16.2f, face * 12.6f), Around(a, hull, face * 12.6f), 0.55f); }
                for (int i = 0; i < 40; i++) if (Hash(i, 950 + face) > 0.6f) h.Beam(Around(i * Tunnel.TwoPi / 40f, hull + 0.4f, face * 13f), Around((i + 0.8f) * Tunnel.TwoPi / 40f, hull + 0.4f, face * 13f), 0.4f);
            }
            await Slices.Breath;
            Part(g, "Outer Skin", o.Done("section-skin"), skin, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Decks", s.Done("section-decks"), steel, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Cut Edge", h.Done("section-cut"), hot, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Lights", l.Done("section-lights"), lit, Vector3.zero, Vector3.zero, Vector3.one);
            // Ice heaped against it on either side, up to the breakers it stands between.
            await Slices.Breath;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 7; i++)
                {
                    float size = 11f + 7f * Hash(i, 960 + side);
                    Part(g, "Heaped Ice", new Sculpt().Lump(Vector3.zero, new Vector3(size, size * 0.9f, size * 0.7f), Quaternion.Euler(0f, i * 50f, 20f), 0.2f, 10, 7).Done("heaped-ice"), ice[i % 3], new Vector3(side * (42f + 8f * i), -14f + 3.4f * (i % 3) + (i > 2 ? 9f : 0f), 6f * (Hash(i, 962) - 0.5f)), Vector3.zero, Vector3.one);
                }
            await Slices.Breath;
            Portal(g);
            Shepherd();
        }
    }
}
