using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The three halls of stage 54 (RSG-T253). The Racks run in order to a round lock. Past it is the
    /// Drowned Hall, where the reservoir burst and froze as it came: swells of ice have rolled over the racks and pushed them
    /// off their feet, cells lie in it where they floated, and the emergency beacons still turn over along its edge. The way
    /// on is a bulkhead torn open from the other side, and beyond it the Drum of Cell Nine: rings of frames with their restraint
    /// arms hanging open, its glass standing in the walls, and power still running down the great conduits toward it.
    /// </summary>
    public sealed partial class ColdStore
    {
        District[] Course() => Settle(
            new District { Name = "The Racks", From = 0f, Build = Racks, Closed = true, Look = t => t.Background = t.Fog * 0.92f },
            new District
            {
                Name = "The Drowned Hall", From = 0.3f, Gate = Lock, Build = Drowned, Closed = true,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.5f, 0.78f, 0.84f), 0.6f);
                    t.Accent = new Color(1f, 0.5f, 0.14f);
                    t.Fog = new Color(0.03f, 0.088f, 0.105f);
                    t.Background = t.Fog * 0.92f;
                    t.FogStart = 24f; t.FogEnd = 140f;
                },
                Air = new Surrounds.Place { Banks = 24, Thick = 0.24f, Size = 20f, From = 205f, To = 335f, Tint = 0f, Pale = 0.35f }
            },
            new District
            {
                Name = "The Drum", From = 0.62f, Gate = Breach, Build = Drum, Closed = true,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.42f, 0.4f, 0.52f), 0.7f);
                    t.Fog = Color.Lerp(t.Fog, new Color(0.055f, 0.026f, 0.085f), 0.85f);
                    t.Background = t.Fog * 0.92f;
                    t.FogStart = 26f; t.FogEnd = 152f;
                },
                Air = new Surrounds.Place { Banks = 14, Thick = 0.18f, Size = 20f, From = 205f, To = 335f, Tint = 0.3f }
            });

        Material[] Stuff(int bank) => new[] { frame[bank], steel, dark, rime };

        void Bored(Transform on, string name, Mesh[] m)
        {
            Material[] with = Stuff(0);
            for (int i = 0; i < m.Length; i++) if (m[i] != null) Part(on, name, m[i], with[i], Vector3.zero, Vector3.zero, Vector3.one);
        }

        static void Smooth(Length[] pieces)
        {
            var made = new Mesh[pieces.Length];
            for (int i = 0; i < made.Length; i++) made[i] = pieces[i].Mesh;
            Modelling.Smooth(made);
        }

        static Vector3 Ring(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        // ---------------------------------------------------------------- the vault door, far off and then close to

        /// <summary>The lock behind the door: a ring of steel as thick as a house, its bolt holes round it, frost over its works.</summary>
        async void Lock()
        {
            Transform g = Node("The Lock", Vector3.zero);
            // Stepped as the leaf is, so the hole narrows by ledges.
            await Slices.Breath;
            Bored(g, "Lock Ring", Bore((a, u) => u < 0.2f ? 19.5f : u < 0.45f ? 17.4f : 15.2f, a => 92f, -11f, 13f, 48, 0f, 4, (a, r, face) =>
                face == 0 ? 1 : r < 24f ? 1 : ((int)(a * 7.64f) % 6 == 0 ? 0 : r > 40f && (int)(r * 0.12f) % 2 == 0 ? 0 : 2)));
            var b = new Bay();
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float a = (i + 0.5f) * Tunnel.TwoPi / 14f;
                Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                b.Frame.Box(Ring(a, 24.5f, -12f), new Vector3(5f, 3.4f, 2.6f), q);
                b.Dark.Box(Ring(a, 21.6f, -12.2f), new Vector3(1.4f, 1.9f, 2.4f), q);
                b.Steel.Tube(new[] { Ring(a, 28f, -12.6f), Ring(a, 35f, -12.6f) }, new[] { 0.8f, 0.8f }, 8);
                b.Rime.Lump(Ring(a + 0.12f, 20.4f, -11.2f), new Vector3(1.8f, 0.8f, 0.7f), q * Quaternion.Euler(0f, 0f, 90f), 0.19f, 8, 4);
                if (i % 2 == 0) b.Lamp.Box(Ring(a + 0.22f, 21.4f, -11.6f), new Vector3(0.5f, 1.8f, 0.4f), q);
            }
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                // Ice has come through the seal from the far side and hangs in the ring.
                float a = Mathf.Lerp(20f, 160f, i / 8f) * Mathf.Deg2Rad, size = 1.4f + 2.8f * Mathf.Abs(Mathf.Cos(a));
                Vector3 p = Ring(a, 20.2f, -10f);
                b.Rime.Tube(new[] { p + Vector3.up * 0.5f, p + Vector3.down * size * 0.5f, p + Vector3.down * size }, new[] { 0.55f, 0.3f, 0f }, 7);
            }
            await Slices.Breath;
            Dressed("Lock Works", b.Done("lock"), 0).SetParent(g, false);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Drowned Hall

        const float Swell = Span * 0.5f;
        static readonly float[] Bared = { 17f, 53f, 92f };       // where the ice stands back and a rack shows
        static float Bare(float z, float side)
        {
            float most = 0f;
            foreach (float at in Bared)
            {
                float d = Mathf.Repeat(z - at - (side > 0f ? 0f : 18f) + Swell * 0.5f, Swell) - Swell * 0.5f;
                most = Mathf.Max(most, Mathf.Exp(-d * d / 90f));
            }
            return most;
        }
        readonly List<(Item It, MeshRenderer R, float Late)> beacons = new List<(Item, MeshRenderer, float)>();

        async void Drowned()
        {
            Stock();
            Material floor = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.42f) * 0.4f, 0.3f, Surface.Ice, 60f), blue = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.3f) * 0.42f, 0.3f, Surface.Ice, 60f), pale = Solid(t => Color.Lerp(t.Rock, Color.white, 0.25f) * 0.42f, 0.3f, Surface.Ice, 60f);
            Material[] ice = { floor, blue };
            const int rows = 60, n = 17;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // One wave on another as it came down the hall and set: thick at the foot, curling at each crest, thin toward the roof.
                var cut = new Vector2[rows][];
                for (int r = 0; r < rows; r++)
                {
                    float z = r * Swell / rows, u = z / Swell * Tunnel.TwoPi, bare = Bare(z, side);
                    var o = new Vector2[n];
                    for (int i = 0; i < n; i++)
                    {
                        float v = i / (n - 1f), y = Mathf.Lerp(-20.4f, 27f, Mathf.Max(0f, (v - 0.22f) / 0.78f));
                        float x = v < 0.22f ? Mathf.Lerp(0f, 15.5f, v / 0.22f) : 16.6f + 4.6f * v * v + 1.9f * Mathf.Sin(y * 0.42f + 1.5f * Mathf.Sin(u + side) + side) - 1.3f * Mathf.Abs(Mathf.Sin(u * 7f + 1.6f * Mathf.Sin(y * 0.16f) + side * 2f)) + 9.5f * bare * Ease(-19f, -9f, y);
                        if (v < 0.22f) y = -18.9f + 0.55f * Mathf.Sin(u * 5f + i * 1.6f) + 0.35f * Mathf.Sin(u * 11f - i);
                        var p = new Vector2(x, y);
                        float m = p.magnitude;
                        if (m < 14.6f) p *= 14.6f / m;
                        o[i] = new Vector2(side * p.x, p.y);
                    }
                    cut[r] = o;
                }
                // The floor is one sheet of ice and the wall another. What breaks them up is where they have cracked.
                Smooth(Loft("Frozen Flood", Swell, rows, r => cut[r], ice, (r, e) => e < 4 ? 0 : 1, side));
                Cracks(cut, s);
            }
            Vault();
            var rack = new[] { Rack(3), Rack(4) };
            await Slices.Breath;
            for (int c = 0; c < 2; c++)
                for (int k = 0; k < Bared.Length; k++)
                    for (int s = 0; s < 2; s++)
                    {
                        // A rack the flood shouldered off its feet: farther back at the bottom, leaning over the hall.
                        Transform t = Node("Leaning Rack", Vector3.zero), b = Dressed("Leaning Rack", rack[(k + s) % 2], k * 2 + s);
                        b.SetParent(t, false);
                        b.localPosition = new Vector3(8.5f, 1f, 0f);
                        b.localRotation = Quaternion.Euler(3f * (k - 1), 0f, 7f);
                        t.localRotation = Quaternion.Euler(0f, s * 180f, 0f);
                        Aim(Stream(t, new Vector3(0f, 0f, Back + c * Swell + Bared[k] + s * 18f)));
                    }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) FrozenPost(i, pale, blue);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Afloat(i, blue);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) HungIce(i, pale);
            Material beam = Look.Halo(Color.white, 1f), lens = Shine(t => t.Accent * 1.5f);
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                // Beacons of the drowned walkways, still turning over along the foot of the ice.
                float s = i % 2 * 2f - 1f;
                var at = new Vector3(s * (15.4f + 1.5f * Hash(i, 60)), -17.6f, Back + (i + 0.5f) * Span / 10f);
                Transform t = Node("Beacon", Vector3.zero);
                var post = new Sculpt();
                post.Tube(new[] { new Vector3(0f, -3f, 0f), new Vector3(0f, -0.5f, 0f) }, new[] { 0.4f, 0.3f }, 7).Tube(new[] { new Vector3(0f, 0.5f, 0f), new Vector3(0f, 0.9f, 0f) }, new[] { 0.55f, 0.3f }, 9);
                Part(t, "Beacon", post.Done("beacon"), dark, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Lens", new Sculpt().Tube(new[] { Vector3.down * 0.5f, Vector3.up * 0.5f }, new[] { 0.42f, 0.42f }, 9).Done("beacon-lens"), lens, Vector3.zero, Vector3.zero, Vector3.one);
                Stream(t, at);
                Item glow = Stream("Beacon Light", Look.HaloCard, beam, at, Vector3.zero, new Vector3(15f, 11f, 1f));
                beacons.Add((glow, glow.T.GetComponent<MeshRenderer>(), Hash(i, 61)));
            }
            Material cloud = Look.Cloud(Color.white, false);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) lying.Add(Stream("Lying Vapour", Look.CloudCard(i), cloud, new Vector3(13f * Mathf.Sin(i * 2.1f), Floor + 2.6f, Back + (i + 0.5f) * Span / 12f), Vector3.zero, new Vector3(10f + 4f * Hash(i, 62), 2.4f, 1f)));
        }

        /// <summary>
        /// The cracks in one side of the flood: down into the dark at the middle, a pale broken edge along one lip. Each wanders up from
        /// the foot of the wall or over the floor, forking as it goes. cut is the ice's own outline, row by row.
        /// </summary>
        void Cracks(Vector2[][] cut, int side)
        {
            Material hollow = Solid(t => Color.Lerp(t.Fog * 0.35f, t.Fog, 0.45f), 0.12f), edge = Solid(t => Color.Lerp(t.Rock, Color.white, 0.35f) * 0.5f, 0.28f);
            MeshKit gap = new MeshKit(), lip = new MeshKit();
            int rows = cut.Length, last = cut[0].Length - 1, salt = 800 + 40 * (side + 1);
            float step = Swell / rows;
            Vector3 On(Vector2 at)
            {
                // at is (row, how far up the outline); the rows go round.
                int r = Mathf.FloorToInt(at.x), i = Mathf.Clamp((int)at.y, 0, last - 1);
                Vector2[] a = cut[(r % rows + rows) % rows], b = cut[((r + 1) % rows + rows) % rows];
                Vector2 p = Vector2.Lerp(Vector2.Lerp(a[i], a[i + 1], at.y - i), Vector2.Lerp(b[i], b[i + 1], at.y - i), at.x - r);
                return new Vector3(p.x, p.y, at.x * step);
            }
            Vector3 Out(Vector2 at)
            {
                Vector3 p = On(at), n = Vector3.Cross(On(at + new Vector2(0.4f, 0f)) - p, On(at + new Vector2(0f, at.y > 1f ? -0.4f : 0.4f)) - p).normalized;
                return Vector3.Dot(n, new Vector3(p.x, p.y, 0f)) > 0f ? -n : n;
            }
            void Split(Vector2 from, Vector2 to, float w0, float w1)
            {
                int bits = Mathf.Max(1, Mathf.CeilToInt((to - from).magnitude * 4f));
                for (int k = 0; k < bits; k++)
                {
                    Vector2 a = Vector2.Lerp(from, to, k / (float)bits), b = Vector2.Lerp(from, to, (k + 1f) / bits);
                    Vector3 p = On(a), q = On(b), n = Out((a + b) * 0.5f), across = Vector3.Cross(q - p, n).normalized;
                    float wa = Mathf.Lerp(w0, w1, k / (float)bits), wb = Mathf.Lerp(w0, w1, (k + 1f) / bits);
                    // The light comes from above and lies along the lower lip.
                    if (across.y > 0f) across = -across;
                    p += n * 0.14f; q += n * 0.14f;
                    gap.Quad(p - across * wa, p + across * wa, q + across * wb, q - across * wb, n);
                    p += n * 0.03f; q += n * 0.03f;
                    lip.Quad(p + across * wa * 0.8f, p + across * (wa * 1.25f + 0.05f), q + across * (wb * 1.25f + 0.05f), q + across * wb * 0.8f, n);
                }
            }
            void Run(Vector2 at, Vector2 way, float wide, int many, int seed, bool forks)
            {
                for (int k = 0; k < many; k++)
                {
                    // It holds its line and then breaks away from it.
                    Vector2 to = at + way + new Vector2((Hash(seed + k, 801) - 0.5f) * 3.4f, (Hash(seed + k, 802) - 0.5f) * 0.7f);
                    to.y = Mathf.Clamp(to.y, 0f, last - 0.2f);
                    float a = Mathf.Lerp(wide, 0.02f, k / (float)many), b = Mathf.Lerp(wide, 0.02f, (k + 1f) / many);
                    Split(at, to, a, b);
                    if (forks && Hash(seed + k, 803) > 0.45f) Run(to, new Vector2((Hash(seed + k, 804) > 0.5f ? 1f : -1f) * 1.7f, way.y * 0.55f), b * 0.7f, 4, seed + 31 * k + 7, false);
                    if (to.y <= 0f || to.y >= last - 0.3f) return;
                    at = to;
                }
            }
            for (int i = 0; i < 9; i++)
            {
                float r = (i + 0.7f * Hash(i, salt)) * rows / 9f;
                Run(new Vector2(r, 4f), new Vector2((Hash(i, salt + 1) - 0.5f) * 2f, 0.95f), 0.2f + 0.2f * Hash(i, salt + 2), 9 + (int)(5f * Hash(i, salt + 3)), salt + 50 * i, true);
                Run(new Vector2(r + 2.5f, 4f), new Vector2((Hash(i, salt + 4) - 0.5f) * 3f, -0.8f), 0.16f + 0.14f * Hash(i, salt + 5), 6, salt + 50 * i + 25, i % 2 == 0);
            }
            // Along the foot, where the wall's ice has drawn away from the floor's.
            for (int r = 0; r < rows; r++) Split(new Vector2(r, Foot(r)), new Vector2(r + 1f, Foot(r + 1)), Gape(r), Gape(r + 1));
            float Foot(int r) => 3.95f + 0.16f * Mathf.Sin(r * Tunnel.TwoPi / rows * 5f) + 0.1f * Mathf.Sin(r * Tunnel.TwoPi / rows * 13f + side);
            float Gape(int r) => 0.24f + 0.15f * Mathf.Sin(r * Tunnel.TwoPi / rows * 4f + side) + 0.07f * Mathf.Sin(r * Tunnel.TwoPi / rows * 11f);
            Transform on = Node("Ice Cracks", Vector3.zero);
            MeshKit.Child(on, "Crack", gap.Build("ice cracks"), hollow, Vector3.zero, Vector3.zero);
            MeshKit.Child(on, "Lip", lip.Build("ice lips"), edge, Vector3.zero, Vector3.zero);
            Strew(on, Swell);
        }

        /// <summary>Water that was still coming down when it set: a post of ice from roof to floor, in lobes.</summary>
        void FrozenPost(int i, Material pale, Material blue)
        {
            float s = i % 2 * 2f - 1f, x = 18.6f + 2f * Hash(i, 65);
            Transform t = Node("Frozen Fall", Vector3.zero);
            for (int k = 0; k < 4; k++)
            {
                const int cuts = 13;
                var p = new Vector3[cuts];
                var r = new float[cuts];
                float top = k == 0 ? 29f : 12f - 7f * k + 6f * Hash(i, k + 66);
                for (int c = 0; c < cuts; c++)
                {
                    float u = c / (cuts - 1f), y = Mathf.Lerp(top, -21f, u);
                    p[c] = new Vector3(s * (x + 0.9f * Mathf.Cos(k * 2.1f)) + 0.3f * Mathf.Sin(c * 1.4f + k), y, 1.8f * Mathf.Sin(k * 2.1f) + 0.3f * Mathf.Cos(c * 1.1f + i));
                    r[c] = (k == 0 ? 1.1f : 0.5f) * (0.75f + 1.1f * u * u) * (c % 2 == 0 ? 1.12f : 0.92f) * (c == 0 && k > 0 ? 0.2f : 1f);
                }
                Mesh m = new Sculpt().Tube(p, r, 9).Done("frozen-fall");
                Modelling.Smooth(m);
                Part(t, "Frozen Fall", m, k % 2 == 0 ? pale : blue, Vector3.zero, Vector3.zero, Vector3.one);
            }
            Weld(t);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f * Hash(i, 70)) * Span / 9f)));
        }

        /// <summary>A cell that floated off and was caught, tipped, half in and half out.</summary>
        void Afloat(int i, Material blue)
        {
            float s = i % 2 * 2f - 1f;
            var b = new Bay();
            Cell(b, Vector3.zero, i * 7 + 2);
            for (int k = 0; k < 6; k++) { float a = k * 1.05f; b.Rime.Lump(new Vector3(Mathf.Cos(a) * 1.7f, 2.2f + 0.5f * Hash(i, k + 71), Mathf.Sin(a) * 1.7f), new Vector3(1f, 0.6f, 1f), Quaternion.identity, 0.19f, 7, 4); }
            Transform t = Node("Cell Adrift", Vector3.zero), cell = Dressed("Cell Adrift", b.Done("cell-adrift"), i % Bays);
            cell.SetParent(t, false);
            cell.localRotation = Quaternion.Euler(0f, 360f * Hash(i, 78), 0f) * Quaternion.Euler(48f + 34f * Hash(i, 79), 0f, 0f);
            cell.localPosition = new Vector3(0f, -1.6f, 0f);
            var skirt = new Sculpt();
            for (int k = 0; k < 7; k++) { float a = k * 0.9f; skirt.Lump(new Vector3(Mathf.Cos(a) * 2.6f, -1.9f, Mathf.Sin(a) * 2.6f), new Vector3(2.2f, 1f + 0.8f * Hash(i, k + 80), 2.2f), Quaternion.Euler(0f, k * 40f, 0f), 0.12f, 9, 6); }
            Mesh m = skirt.Done("ice-skirt");
            Modelling.Smooth(m);
            Part(t, "Ice", m, blue, Vector3.zero, Vector3.zero, Vector3.one);
            // On the shelf the ice makes at the foot of each wall, out of the lane.
            Stream(t, new Vector3(s * (17.5f + 2f * Hash(i, 88)), -17f, Back + (i + 0.3f) * Span / 12f));
        }

        /// <summary>The roof's own ice: blades as long as a man is tall ten times over, shortest over the lane.</summary>
        void HungIce(int i, Material pale)
        {
            var s = new Sculpt();
            for (int k = 0; k < 15; k++)
            {
                float x = Mathf.Lerp(-15f, 15f, (k + 0.6f * Hash(i, k + 90)) / 14f), low = Mathf.Sqrt(Mathf.Max(0f, 15.4f * 15.4f - x * x)), top = 31.5f - 0.1f * Mathf.Abs(x), size = Mathf.Min(top - low, 3f + 13f * Hash(i * 5, k + 91));
                float thick = 0.25f + size * 0.05f;
                var p = new Vector3(x, top, 3f * Mathf.Sin(k * 2.2f));
                s.Tube(new[] { p, p + Vector3.down * size * 0.3f, p + Vector3.down * size * 0.7f, p + Vector3.down * size }, new[] { thick * 1.5f, thick, thick * 0.5f, 0f }, 7);
            }
            Mesh m = s.Done("hung-ice");
            Modelling.Smooth(m);
            Transform t = Node("Hung Ice", Vector3.zero);
            Part(t, "Hung Ice", m, pale, Vector3.zero, Vector3.zero, Vector3.one);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f)));
        }

        // ---------------------------------------------------------------- the breach

        /// <summary>A bulkhead opened from the other side by something that did not use the door: its plates peeled this way, ice run through and set.</summary>
        async void Breach()
        {
            Transform g = Node("The Breach", Vector3.zero);
            const int around = 40;
            float Torn(int i) => 14.9f + 4.4f * Hash((i % around + around) % around, 110);
            await Slices.Breath;
            Bored(g, "Bulkhead", Bore((a, u) => Torn(Mathf.RoundToInt(a * around / Tunnel.TwoPi)) + 1.2f * u, a => 92f, -9f, 9f, around, 0f, 4, (a, r, face) =>
                face == 0 ? 2 : (int)(r / 7.5f) % 2 == 0 ? (Hash((int)(a * 5f), (int)(r / 7.5f) + 111) < 0.6f ? 2 : 0) : 0));
            var b = new Bay();
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                // Petals of plate, in two bends, each wide at the root and torn to a point.
                float a = (i + 0.4f * Hash(i, 112)) * Tunnel.TwoPi / 22f, r = 18.2f + 1.6f * Hash(i, 113), half = 0.11f + 0.05f * Hash(i, 114), size = 4f + 6f * Hash(i, 115);
                Vector3 p = Ring(a - half, r, -9f), q = Ring(a + half, r, -9f), m0 = Ring(a - half * 0.8f, r + 0.8f, -9f - size * 0.6f), m1 = Ring(a + half * 0.8f, r + 0.8f, -9f - size * 0.6f), tip = Ring(a + half * (Hash(i, 116) - 0.5f), r + 2.6f + 2f * Hash(i, 117), -9f - size);
                (i % 3 == 0 ? b.Frame : b.Steel).Sheet(p, q, m1, m0).Sheet(m0, m1, tip, tip);
                b.Dark.Beam(Ring(a, r + 0.5f, -9f), Vector3.Lerp(m0, m1, 0.5f) + Ring(a, 0.4f, 0f), 0.34f);
            }
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                // The flood got this far and stopped here.
                float a = Mathf.Lerp(200f, 340f, Hash(i, 118)) * Mathf.Deg2Rad, w = 1.6f + 2.2f * Hash(i, 119);
                b.Rime.Lump(Ring(a, 19f + w + 3f * Hash(i, 120), -11f - 5f * Hash(i, 121)), new Vector3(w * 1.2f, w * 0.7f, w), Quaternion.Euler(0f, i * 40f, 0f), 0.16f, 9, 6);
            }
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float a = i * Tunnel.TwoPi / 8f + 0.2f;
                b.Frame.Beam(Ring(a, 24f, -10.5f), Ring(a, 70f, -10.5f), 2.4f);
                if (i % 2 == 0) b.Dark.Tube(new[] { Ring(a + 0.2f, 40f, -10f), Ring(a + 0.24f, 24f, -11f), Ring(a + 0.3f, 18.6f, -14f), Ring(a + 0.42f, 18f, -18f) }, new[] { 0.6f, 0.6f, 0.5f, 0.35f }, 7);
            }
            await Slices.Breath;
            Dressed("Torn Plate", b.Done("breach"), 0).SetParent(g, false);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Drum

        const int Conduits = 7;
        readonly List<(Item It, MeshRenderer R, float Late)> pulses = new List<(Item, MeshRenderer, float)>();
        static float ConduitAt(int i) => (i + 0.5f) * Tunnel.TwoPi / Conduits - 0.25f;

        async void Drum()
        {
            Stock();
            Material glass = Solid(t => Color.Lerp(t.Rock, Color.white, 0.4f) * 0.5f, 0.4f, Surface.Ice, 14f), hurt = Shine(t => t.Accent * 1.1f);
            const int sides = 28;
            // The drum's wall: panels in courses, a rib between, sunk deep at each eighth.
            await Slices.Breath;
            Loft("Drum Wall", Long * 0.5f, 6, r =>
            {
                var o = new Vector2[sides + 1];
                float rib = r == 0 || r == 1 ? 1.1f : 0f;
                for (int i = 0; i <= sides; i++) { float a = i * Tunnel.TwoPi / sides, far = 26f - rib - (i % 4 == 0 ? 0.9f : 0f); o[i] = new Vector2(Mathf.Cos(a) * far, Mathf.Sin(a) * far); }
                return o;
            }, new[] { dark, frame[0], steel }, (r, e) => r <= 1 ? 1 : e % 4 == 0 || e % 4 == 3 ? 0 : (r + e / 4) % 3 == 0 ? 2 : 0, -1f);
            for (int n = 0; n < Conduits; n++)
            {
                await Slices.Breath;
                float at = ConduitAt(n);
                // Conduits as thick as a man is tall, clamped every few metres.
                Loft("Conduit", Long * 0.5f, 8, r =>
                {
                    float w = r == 0 || r == 1 ? 1.85f : 1.45f;
                    var o = new Vector2[11];
                    for (int k = 0; k < 11; k++) { float b = k % 10 * Tunnel.TwoPi / 10f; o[k] = new Vector2(Mathf.Cos(at) * 21.6f + Mathf.Cos(b) * w, Mathf.Sin(at) * 21.6f + Mathf.Sin(b) * w); }
                    return o;
                }, new[] { steel, frame[1] }, (r, e) => r <= 1 ? 1 : 0, -1f);
                for (int k = 0; k < 4; k++)
                {
                    Item it = Stream("Pulse", Look.HaloCard, wash[0], Ring(at, 19.8f, Back + (k + n * 0.37f % 1f) * Span / 4f), Vector3.zero, new Vector3(9f, 9f, 1f), default, -0.8f);
                    pulses.Add((it, it.T.GetComponent<MeshRenderer>(), Hash(n, k + 125)));
                }
            }
            Mesh[][] ring = { Hoop(0), Hoop(1) };
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                Transform t = Dressed("Restraint Ring", ring[i % 2], i);
                t.localRotation = Quaternion.Euler(0f, 0f, i * 360f / Conduits);
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 10f)));
            }
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                // Its glass, thrown the length of the drum, standing in the walls with the points toward you.
                float a = i * 2.399f + 0.4f;
                var s = new Sculpt();
                for (int k = 0; k < 5; k++)
                {
                    float b = a + 0.26f * (Hash(i, k + 130) - 0.5f), size = 4f + 6.5f * Hash(i, k + 135), w = 0.45f + 0.8f * Hash(i, k + 140), z = 4f * (Hash(i, k + 145) - 0.5f);
                    Vector3 root = Ring(b, 25.5f, z), tip = Ring(b + 0.03f, Mathf.Max(15.2f, 25.5f - size), z - size * 0.7f), side = Ring(b + Mathf.PI * 0.5f, w, 0f), mid = Vector3.Lerp(root, tip, 0.35f);
                    // A blade with a ridge down it.
                    Vector3 ridge = mid + Vector3.back * 0.3f;
                    s.Sheet(root - side * 0.6f, mid - side, tip, ridge).Sheet(root + side * 0.6f, mid + side, tip, ridge);
                }
                Transform t = Node("Glass", Vector3.zero);
                Part(t, "Glass", s.Done("blown-glass"), glass, Vector3.zero, Vector3.zero, Vector3.one);
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 16f)));
            }
            await Slices.Breath;
            for (int i = 0; i < 7; i++) Rent(i, hurt);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) lying.Add(Stream("Lying Vapour", Look.CloudCard(i + 2), sunk ??= Look.Cloud(Color.white, false), new Vector3(12f * Mathf.Sin(i * 2.4f), Floor + 1.4f, Back + (i + 0.5f) * Span / 10f), Vector3.zero, new Vector3(11f, 2.4f, 1f)));
        }
        Material sunk;

        /// <summary>A ring of the drum with its restraint arms: shoulder, elbow and open cuff, dead or torn off at the joint.</summary>
        static Mesh[] Hoop(int kind)
        {
            var b = new Bay();
            const int sides = 28;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Tunnel.TwoPi / sides, c = (i + 1) * Tunnel.TwoPi / sides;
                foreach (float z in new[] { -1.5f, 1.5f }) b.Frame.Beam(Ring(a, 24f, z), Ring(c, 24f, z), 0.8f);
                b.Dark.Beam(Ring(a, 24f, -1.5f), Ring(c, 24f, 1.5f), 0.3f);
            }
            for (int i = 0; i < Conduits; i++)
            {
                // Between one conduit and the next.
                float a = ConduitAt(i) + Mathf.PI / Conduits, bend = (Hash(i, kind + 150) - 0.5f) * 0.5f;
                Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                b.Steel.Box(Ring(a, 23.4f, 0f), new Vector3(2f, 3.6f, 4.4f), q);
                b.Dark.Tube(new[] { Ring(a, 22.4f, -2f), Ring(a, 22.4f, 2f) }, new[] { 1.1f, 1.1f }, 10);
                b.Spark.Box(Ring(a, 22.2f, -2.3f), new Vector3(0.3f, 1.6f, 0.2f), q);
                bool torn = Hash(i * 3, kind + 151) < 0.4f;
                Vector3 elbow = Ring(a + bend * 0.5f, 19.2f, -3.4f), wrist = Ring(a + bend, 16.6f, 0.8f + 2f * Hash(i, kind + 152));
                b.Steel.Beam(Ring(a, 22.4f, 0f), elbow, 0.95f).Beam(Ring(a, 22.4f, 0.8f), elbow + Vector3.forward * 0.8f, 0.4f);
                b.Dark.Tube(new[] { elbow - Ring(a + Mathf.PI * 0.5f, 0.8f, 0f), elbow + Ring(a + Mathf.PI * 0.5f, 0.8f, 0f) }, new[] { 0.72f, 0.72f }, 9);
                if (torn)
                {
                    for (int k = 0; k < 4; k++) b.Dark.Tube(new[] { elbow, elbow + Ring(a + 0.5f * k, 0.7f, -0.8f), elbow + new Vector3(0.3f * k - 0.5f, -1.8f - 0.4f * k, -0.9f) }, new[] { 0.13f, 0.11f, 0.07f }, 5);
                    continue;
                }
                b.Steel.Beam(elbow, wrist, 0.62f);
                for (int s = -1; s <= 1; s += 2)
                {
                    // The cuff, sprung open.
                    Vector3 side = Ring(a + Mathf.PI * 0.5f, s * 1f, 0f), knuckle = wrist + side * 1.3f - Ring(a, 0.3f, 0f);
                    b.Steel.Beam(wrist, knuckle, 0.44f).Beam(knuckle, wrist + side * 1.7f - Ring(a, 1.5f, 0f), 0.34f);
                }
                b.Rime.Lump(wrist, new Vector3(0.6f, 0.45f, 0.6f), Quaternion.identity, 0.19f, 7, 4);
            }
            return b.Done("restraint-ring");
        }

        /// <summary>Long tears in the wall, three abreast, the wiring behind them still alight.</summary>
        void Rent(int i, Material hurt)
        {
            float a = ConduitAt(i % Conduits) + Mathf.PI / Conduits;
            var b = new Bay();
            var fire = new Sculpt();
            for (int k = 0; k < 3; k++)
            {
                float across = (k - 1) * 0.1f, size = 5f + 3f * Hash(i, k + 160);
                for (int c = 0; c < 6; c++)
                {
                    float u = c / 6f, v = (c + 1f) / 6f;
                    float W(float t) => 0.034f * Mathf.Sin(t * Mathf.PI);
                    Vector3 P(float t, float s, float far) => Ring(a + across + 0.1f * t + s * W(t), far, (t - 0.5f) * size * 2f);
                    fire.Face(P(u, -1f, 25.2f), P(v, -1f, 25.2f), P(v, 1f, 25.2f), P(u, 1f, 25.2f), Ring(a, -1f, 0f));
                    for (int s = -1; s <= 1; s += 2) b.Steel.Sheet(P(u, s, 25.1f), P(v, s, 25.1f), P(v, s * 1.7f, 23.9f - 0.8f * Hash(c, k + i)), P(u, s * 1.7f, 23.9f - 0.8f * Hash(c + 1, k + i)));
                }
            }
            Transform t0 = Node("Rent", Vector3.zero);
            Dressed("Rent", b.Done("rent"), i).SetParent(t0, false);
            Part(t0, "Live Wiring", fire.Done("rent-light"), hurt, Vector3.zero, Vector3.zero, Vector3.one);
            Aim(Stream(t0, new Vector3(0f, 0f, Back + (i + 0.25f) * Span / 7f)));
        }

        void Deeper(float speed)
        {
            foreach (var b in beacons)
            {
                // A lamp turning over: a slow swell with one sharp sweep in it.
                float u = Mathf.Repeat(Clock * 0.42f + b.Late, 1f), sweep = Mathf.Exp(-(u - 0.5f) * (u - 0.5f) * 90f);
                Look.Fade(b.R, b.It.Home.Seen.Accent * ((0.1f + 0.4f * sweep) * (1f - Ease(75f, 130f, b.It.Pos.z)) * Ease(-8f, 8f, b.It.Pos.z)), Color.black, 0.999f);
            }
            foreach (var p in pulses)
            {
                float z = p.It.Pos.z;
                Look.Fade(p.R, p.It.Home.Seen.Accent * (0.42f * (1f - Ease(80f, 135f, z)) * Ease(-8f, 12f, z)), Color.black, 0.999f);
            }
        }
    }
}
