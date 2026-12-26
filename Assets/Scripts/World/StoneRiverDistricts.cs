using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The three stretches of stage 44 (RSG-T253). The Camps are the red gorge. The Pipe is the tunnel the river made for itself:
    /// it froze at the edges, roofed itself over and ran on underneath, and every level it stood at has left a shelf of black
    /// glass along the walls, with the roof still dripping. The Caldera is where it breaks out: a plain of ropy black crust with
    /// bright rivers plaited through it, a forest of lava trees, black dykes, fountains of fire along a crack, ash coming down,
    /// and the mountain itself alight at the end.
    /// </summary>
    public sealed partial class StoneRiver
    {
        static readonly Color Pitch = new Color(0.17f, 0.14f, 0.18f), Ash = new Color(0.34f, 0.31f, 0.36f);

        District[] Course() => Settle(
            new District { Name = "The Camps", From = 0f, Build = Gorge, Mark = HeadFall },
            new District
            {
                Name = "The Pipe", From = 0.3f, Gate = Swallowed, Build = Pipe, Mark = Fork, Closed = true,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, Pitch, 0.62f);
                    t.Fog = new Color(0.115f, 0.032f, 0.014f);
                    t.Background = new Color(0.05f, 0.014f, 0.008f);
                    t.FogStart = 26f; t.FogEnd = 142f;
                },
                Air = new Surrounds.Place { Banks = 10, Thick = 0.14f, Size = 16f, From = 215f, To = 325f, Tint = 0.4f }
            },
            new District
            {
                Name = "The Caldera", From = 0.62f, Gate = Breakout, Build = Caldera, Mark = Mountain,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, Ash, 0.78f);
                    t.Fog = new Color(0.12f, 0.088f, 0.1f);
                    t.Background = new Color(0.045f, 0.032f, 0.045f);
                    t.FogStart = 42f; t.FogEnd = 182f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.36f, Size = 32f, From = 200f, To = 340f, Tint = 0.2f }
            });

        void Rounded(Transform on, string name, Sculpt s, Material m)
        {
            Mesh made = s.Done(name);
            Modelling.Smooth(made);
            Part(on, name, made, m, Vector3.zero, Vector3.zero, Vector3.one);
        }

        void Hung(Transform on, string name, Mesh[] m)
        {
            for (int i = 0; i < m.Length; i++) if (m[i] != null && m[i].vertexCount > 0) Part(on, name, m[i], rock[i], Vector3.zero, Vector3.zero, Vector3.one);
        }

        // ---------------------------------------------------------------- the way under

        /// <summary>The cliff the river goes in beneath: a low wide mouth it melted for itself, hung with what ran down and froze.</summary>
        async void Swallowed()
        {
            Transform g = Node("The Swallow", Vector3.zero);
            float Mouth(float a) => 15f + 1.6f * Mathf.Abs(Mathf.Sin(a * 3.5f + 0.4f)) + 11f * Ease(0.1f, -0.75f, Mathf.Sin(a)) + 2f * Mathf.Abs(Mathf.Cos(a));
            await Slices.Breath;
            Hung(g, "Cliff", Bore((a, u) => Mouth(a) + 5f * Mathf.Abs(u - 0.45f), a => 96f, -15f, 13f, 54, 5f, 6, (a, r, face) =>
            {
                float y = Mathf.Sin(a) * r;
                if (face == 0) return y > 3f ? Lit : y < -14f ? Hot : Tide;
                if (r < 21f && y > -12f) return Lit;                                            // the brow, with the fire under it
                return y < -19f ? Hot : Mathf.Sin(y * 0.55f + 1.3f * Mathf.Sin(a * 3f)) > 0f ? Red : Brown;
            }));
            Sculpt hang = new Sculpt(), tip = new Sculpt(), heap = new Sculpt();
            for (int i = 0; i < 17; i++)
            {
                await Slices.Breath;
                // Curtains of drip along the brow, the longest at the sides where there is room.
                float a = Mathf.Lerp(18f, 162f, (i + 0.6f * Hash(i, 700)) / 17f) * Mathf.Deg2Rad, r = Mouth(a) + 2.6f, side = Mathf.Abs(Mathf.Cos(a));
                float drop = 2f + 7f * side * side * Hash(i, 701), z = -16f - 2f * Hash(i, 702);
                var top = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r + 2.5f, z);
                Drip(hang, tip, top, drop, 0.7f + 0.5f * Hash(i, 703), i);
            }
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, big = 2.4f + 3f * Hash(i, 705);
                heap.Lump(new Vector3(s * (24f + big + 9f * Hash(i, 706)), -22f + 6f * Hash(i, 707), -20f - 8f * Hash(i, 708)), new Vector3(big * 1.2f, big * 0.85f, big), Quaternion.Euler(40f * Hash(i, 709), 90f * Hash(i, 710), 20f), 0.2f, 10, 7);
            }
            Rounded(g, "Hanging Rock", hang, rock[Brown]);
            Rounded(g, "Hot Tips", tip, rock[Lit]);
            Rounded(g, "Fallen Rock", heap, rock[Red]);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>Lava that dripped and froze: a tooth of it with beads on, never down into the ring's own space.</summary>
        static void Drip(Sculpt body, Sculpt tip, Vector3 top, float drop, float wide, int seed)
        {
            float low = Mathf.Abs(top.x) < 13.6f ? Mathf.Sqrt(13.6f * 13.6f - top.x * top.x) : -99f;
            drop = Mathf.Min(drop, top.y - 0.5f - low);
            if (drop < 0.8f) return;
            const int n = 7;
            var p = new Vector3[n];
            var r = new float[n];
            for (int k = 0; k < n; k++)
            {
                float u = k / (n - 1f);
                p[k] = top + new Vector3(0.12f * Mathf.Sin(k * 2f + seed), 0.8f - (drop + 0.8f) * u, 0.12f * Mathf.Cos(k * 1.7f + seed));
                r[k] = wide * (1.15f - u) * (k % 2 == 0 ? 1f : 0.78f) + 0.07f;
            }
            body.Tube(new ArraySegment<Vector3>(p, 0, n - 1), new ArraySegment<float>(r, 0, n - 1), 8);
            tip.Lump(p[n - 1] + Vector3.up * drop * 0.09f, new Vector3(r[n - 2] * 1.15f, 0.1f + drop * 0.13f, r[n - 2] * 1.15f), Quaternion.identity, 0.05f, 8, 5);
        }

        // ---------------------------------------------------------------- the Pipe

        // The wall from the river to the crown: a shelf at each level the river stood at, a glazed roof over all.
        static readonly Vector2[] Shell =
        {
            new Vector2(23.5f, -27f), new Vector2(24.5f, -23f), new Vector2(23.6f, -19.6f), new Vector2(19.4f, -18.2f), new Vector2(18.2f, -17f), new Vector2(18.6f, -15.6f), new Vector2(23f, -14.4f),
            new Vector2(24.2f, -11f), new Vector2(22.4f, -8.8f), new Vector2(18.4f, -7.8f), new Vector2(17.4f, -6.6f), new Vector2(17.9f, -5.2f), new Vector2(21.6f, -4f), new Vector2(22.8f, 0.5f), new Vector2(22.3f, 5.5f),
            new Vector2(20.4f, 10.4f), new Vector2(17.2f, 14.6f), new Vector2(12.6f, 18f), new Vector2(6.8f, 20.2f)
        };
        static readonly int[] ShellTone = { Hot, Lit, Lit, Hot, Tide, Top, Tide, Red, Lit, Lit, Tide, Top, Tide, Brown, Red, Brown, Red, Lit, Brown };
        const float PipePeriod = Span * 0.5f;
        readonly List<(Item It, Vector3 From, float Late)> drops = new List<(Item, Vector3, float)>();

        async void Pipe()
        {
            Quarry();
            const int rows = 44;
            int half = Shell.Length, n = half * 2 + 1;
            await Slices.Breath;
            Length[] shell = Loft("Lava Pipe", PipePeriod, rows, r =>
            {
                float u = r / (float)rows * Tunnel.TwoPi;
                var o = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    if (i == half) { o[i] = new Vector2(0.8f * Mathf.Sin(u * 2f), 21f + 1.6f * Mathf.Sin(u * 3f)); continue; }
                    int k = i < half ? i : n - 1 - i;
                    float s = i < half ? -1f : 1f, up = Mathf.InverseLerp(-6f, 20f, Shell[k].y);
                    // It swells and narrows as a pipe does; the shelves run out, come back, and sag with their own weight.
                    float belly = 1f + 0.07f * Mathf.Sin(u * 2f + s * 0.8f) + 0.05f * Mathf.Sin(u * 5f + s), shelf = k >= 3 && k <= 5 || k >= 9 && k <= 11 ? 2.6f * Mathf.Max(0f, Mathf.Sin(u * 3f + s * 1.4f + k * 0.2f)) : 0f;
                    var v = new Vector2(s * (Shell[k].x * belly + shelf + 0.35f * Mathf.Sin(u * 11f + k * 1.3f)), Shell[k].y * (1f + 0.08f * up * Mathf.Sin(u * 3f + s)) + 0.45f * Mathf.Sin(u * 4f + k * 0.4f + s));
                    float m = v.magnitude;
                    o[i] = m < Keep ? v * (Keep / m) : v;
                }
                return o;
            }, rock, (r, e) => ShellTone[Mathf.Clamp(e < half ? e : n - 2 - e, 0, ShellTone.Length - 1)], -1f);
            var skins = new Mesh[shell.Length];
            await Slices.Breath;
            for (int i = 0; i < skins.Length; i++) skins[i] = shell[i].Mesh;
            await Slices.Breath;
            Modelling.Smooth(skins);

            await Slices.Breath;
            LayRiver(25f, 0.55f);
            Crusts(12, 9f);
            Sparks(46);

            // Hoops of thicker rock, where the roof froze in a surge: they show the bends ahead.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                const int m = 23;
                var p = new Vector3[m];
                var w = new float[m];
                for (int k = 0; k < m; k++)
                {
                    float a = Mathf.Lerp(-42f, 222f, k / (m - 1f)) * Mathf.Deg2Rad, side = Mathf.Abs(Mathf.Cos(a));
                    p[k] = new Vector3(Mathf.Cos(a) * 24f, Mathf.Sin(a) * (Mathf.Sin(a) > 0f ? 21.4f : 26f), 1.4f * Mathf.Sin(a * 3f + i));
                    w[k] = 2.2f + 1.6f * side * side + 0.8f * Hash(k, i + 720);
                }
                var k0 = new Strata();
                k0.Limb(p, w, 9, 0.14f, i * 5 + 3);
                Aim(Stream(Dressed("Frozen Surge", k0.Done("frozen-surge")), new Vector3(0f, 0f, Back + (i + 0.5f + 0.3f * Hash(i, 721)) * Span / 9f)));
            }
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Teeth(i);
            await Slices.Breath;
            for (int i = 0; i < 7; i++) Post(i);
        }

        /// <summary>A row of drip along the edge of the roof, one of them still running.</summary>
        void Teeth(int i)
        {
            float s = i % 2 * 2f - 1f, z = Back + (i + 0.5f) * Span / 16f;
            Transform t = Node("Drip Rock", Vector3.zero);
            Sculpt body = new Sculpt(), tip = new Sculpt();
            for (int k = 0; k < 7; k++)
            {
                float a = Mathf.Lerp(28f, 74f, Hash(i * 3 + k, 730)) * Mathf.Deg2Rad;
                var top = new Vector3(s * Mathf.Cos(a) * 22.6f, Mathf.Sin(a) * 20.8f, (k - 3f) * 1.5f);
                Drip(body, tip, top, 1.5f + 6f * Hash(i, k + 731) * Mathf.Cos(a), 0.45f + 0.5f * Hash(i, k + 740), i + k);
            }
            // Under the shelf's lip as well, a fringe of it.
            for (int k = 0; k < 6; k++) Drip(body, tip, new Vector3(s * (20.4f + 0.8f * Hash(i, k + 750)), -8.2f, (k - 2.5f) * 1.7f), 1.2f + 3.6f * Hash(i, k + 751), 0.3f + 0.3f * Hash(i, k + 752), k);
            var from = new Vector3(s * 18.2f, 6.5f, 0.3f);
            Drip(body, tip, new Vector3(s * 18.2f, 13.5f, 0f), 7f, 0.8f, i);
            Rounded(t, "Drip Rock", body, rock[i % 3 == 0 ? Tide : Brown]);
            Rounded(t, "Hot Tips", tip, rock[Lit]);
            Aim(Stream(t, new Vector3(0f, 0f, z)));
            for (int k = 0; k < 2; k++)
            {
                Item d = Stream("Falling Drop", MeshKit.Octa(0.16f, 0.42f, 0.16f), dropHeat ??= Shine(q => Color.Lerp(Fire, q.Accent, 0.4f) * 1.5f), new Vector3(from.x, from.y, z), Vector3.zero, Vector3.zero);
                drops.Add((d, from, i * 0.37f + k * 1.4f));
            }
        }
        Material dropHeat;

        /// <summary>A post of lava that ran down from roof to shelf and set, flowing out in folds at its foot.</summary>
        void Post(int i)
        {
            float s = i % 2 * 2f - 1f, x = 20.6f + 1.4f * Hash(i, 760);
            Transform t = Node("Lava Post", Vector3.zero);
            var body = new Sculpt();
            const int n = 14;
            var p = new Vector3[n];
            var r = new float[n];
            for (int k = 0; k < n; k++)
            {
                float u = k / (n - 1f), y = Mathf.Lerp(-6f, 17f, u), end = Mathf.Abs(u * 2f - 1f);
                p[k] = new Vector3(s * (x - 1.6f * u * u + 0.4f * Mathf.Sin(k + i)), y, 0.4f * Mathf.Cos(k * 1.3f + i));
                r[k] = 0.9f + 1.9f * end * end * end + (k % 2 == 0 ? 0.18f : 0f);
            }
            body.Tube(p, r, 11);
            for (int k = 0; k < 7; k++) body.Lump(new Vector3(s * (x - 0.5f + 1.6f * Hash(i, k + 761)), -6.3f, (k - 3f) * 0.9f), new Vector3(1.9f, 0.7f, 1.3f), Quaternion.Euler(0f, 60f * Hash(i, k + 768), 0f), 0.12f, 9, 5);
            Rounded(t, "Lava Post", body, rock[i % 2 == 0 ? Red : Brown]);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.35f) * Span / 7f)));
        }

        /// <summary>The landmark of the Pipe: a prow of rock that parts the river, and white heat down both the ways beyond it.</summary>
        Transform Fork()
        {
            Transform end = Node("The Fork", Vector3.zero);
            end.localScale = Vector3.one * 0.64f;       // both ways have to show inside the end of the pipe
            const int tones = 9;
            var tone = new Material[tones];
            for (int i = 0; i < tones; i++)
            {
                float u = i / (tones - 1f);
                tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Rock, 0.14f), Color.Lerp(t.Rock, Fire, 0.72f) * 0.95f, u * u * 0.9f + 0.1f * u));
            }
            Material[] heat =
            {
                Distant(t => Color.Lerp(Fire, new Color(0.4f, 0.04f, 0.01f), 0.5f) * 0.9f), Distant(t => Fire * 1.1f),
                Distant(t => Color.Lerp(Fire, t.Accent, 0.45f) * 1.3f), Distant(t => Color.Lerp(Fire, t.Accent, 0.85f) * 1.6f)
            };
            var wall = new MeshKit[tones];
            for (int i = 0; i < tones; i++) wall[i] = new MeshKit();
            var fire = new[] { new MeshKit(), new MeshKit(), new MeshKit(), new MeshKit() };

            // The two ways on. How far a point lies outside the nearer of them, 1 at its edge.
            Vector2 Mid(int s) => s < 0 ? new Vector2(-16f, -3f) : new Vector2(15f, -7f);
            Vector2 Wide(int s) => s < 0 ? new Vector2(11f, 19f) : new Vector2(9.5f, 14.5f);
            float Off(Vector2 p)
            {
                float least = 99f;
                for (int s = -1; s <= 1; s += 2) { Vector2 d = p - Mid(s), w = Wide(s); least = Mathf.Min(least, new Vector2(d.x / w.x, d.y / w.y).magnitude); }
                return least;
            }
            const int across = 46, high = 30;
            Vector3 On(int i, int j) => new Vector3((i - across * 0.5f) * 4f + 1.7f * (Hash(i, j + 770) - 0.5f), -34f + j * 3.4f + 1.5f * (Hash(i, j + 801) - 0.5f), -5f * Hash(i * 3, j + 832));
            for (int i = 0; i < across; i++)
                for (int j = 0; j < high; j++)
                {
                    Vector3 a = On(i, j), b = On(i + 1, j), c = On(i + 1, j + 1), d = On(i, j + 1), m = (a + b + c + d) * 0.25f;
                    float off = Off(m);
                    if (off < 0.98f) continue;
                    // Lit from the mouths and from the river; whatever looks down takes the most of it.
                    float lit = 0.95f * Mathf.Exp(-(off - 1f) * 2.1f) + 0.35f * Ease(-14f, -30f, m.y) + 0.2f * (Hash(i, j + 863) - 0.5f);
                    wall[Mathf.Clamp((int)(lit * tones), 0, tones - 1)].Tri(a, b, c, Vector3.back);
                    wall[Mathf.Clamp((int)((lit - 0.12f) * tones), 0, tones - 1)].Tri(a, c, d, Vector3.back);
                }
            const int around = 40;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 mid = Mid(s), w = Wide(s);
                Vector3 Ring(int i, float r, float deep)
                {
                    float a = i % around * Tunnel.TwoPi / around, rough = 1f + 0.09f * (Hash(i % around, 890 + s + (int)(r * 10f)) - 0.5f) + 0.05f * Mathf.Sin(a * 5f + s);
                    return new Vector3(mid.x + s * deep * 0.5f + Mathf.Cos(a) * w.x * r * rough, mid.y + deep * 0.2f + Mathf.Sin(a) * w.y * r * rough, deep - 6f);
                }
                // The lip, then the pipe going away behind it, hotter at every bend.
                float[] size = { 1.24f, 1f, 0.8f, 0.62f, 0.45f, 0.3f };
                for (int k = 0; k + 1 < size.Length; k++)
                    for (int i = 0; i < around; i++)
                    {
                        Vector3 a = Ring(i, size[k], k * 3f), b = Ring(i + 1, size[k], k * 3f), c = Ring(i + 1, size[k + 1], k * 3f + 3f), d = Ring(i, size[k + 1], k * 3f + 3f);
                        float over = Mathf.Sin((i + 0.5f) * Tunnel.TwoPi / around);
                        if (k == 0) wall[Mathf.Clamp(5 + (int)(2.6f * over + 1.4f * Hash(i, 895 + s)), 0, tones - 1)].Quad(a, b, c, d, Vector3.back);
                        else fire[Mathf.Clamp(k - 2 + (Hash(i, k + 900 + s) > 0.6f ? 1 : 0), 0, 3)].Quad(a, b, c, d, Vector3.back);
                    }
                for (int i = 0; i < around; i++) fire[3].Tri(new Vector3(mid.x + s * 8f, mid.y + 3f, 10f), Ring(i, size[5], 15f), Ring(i + 1, size[5], 15f), Vector3.back);
                // The river out of each, down to meet the other's.
                for (int l = 0; l < 7; l++)
                    for (int c = 0; c < 7; c++)
                    {
                        Vector3 R(float v, float u) => new Vector3(Mathf.Lerp(mid.x, s * 3f, Ease(0f, 1f, v)) + (u - 0.5f) * Mathf.Lerp(w.x * 1.1f, 24f, v), Mathf.Lerp(mid.y - w.y * 0.62f, -35f, v), -7f - 2f * v);
                        fire[Mathf.Clamp(3 - (int)(Mathf.Abs(l - 3f) * 0.8f + 1.3f * Hash(l * 3, c + 910 + s)), 0, 3)].Quad(R(c / 7f, l / 7f), R(c / 7f, (l + 1) / 7f), R((c + 1) / 7f, (l + 1) / 7f), R((c + 1) / 7f, l / 7f), Vector3.back);
                    }
            }
            for (int i = 0; i < tones; i++) MeshKit.Child(end, "Fork", wall[i].Build("fork"), tone[i], Vector3.zero, Vector3.zero);
            for (int i = 0; i < 4; i++) MeshKit.Child(end, "Fire", fire[i].Build("fork fire"), heat[i], Vector3.zero, Vector3.zero);
            // The prow between them, sharp, its two sides each lit from their own way.
            var prow = new Sculpt();
            prow.Tube(new[] { new Vector3(0.5f, -34f, -8f), new Vector3(-0.6f, -22f, -8.5f), new Vector3(0.4f, -10f, -8f), new Vector3(-0.3f, 2f, -7f), new Vector3(0.3f, 14f, -5f), new Vector3(0f, 26f, -2f) }, new[] { 7.5f, 4.6f, 3.4f, 3.6f, 5f, 8f }, 10);
            Modelling.Relief(end, prow.Done("prow"), new[] { tone[1], tone[2], tone[3], tone[5], tone[7] }, new Vector3(-0.9f, -0.35f, 0.2f));
            var glare = new Veil(Making, end);
            veils.Add(glare);
            for (int s = -1; s <= 1; s += 2) glare.Glow(new Vector3(Mid(s).x, Mid(s).y, -9f), new Vector3(Wide(s).x * 4.6f, Wide(s).y * 3.6f, 1f), t => Color.Lerp(Fire, t.Accent, 0.3f) * 0.3f);
            return end;
        }

        // ---------------------------------------------------------------- the way out

        /// <summary>Where the roof fell in: the pipe's shell broken off in slabs, and the ash sky beyond.</summary>
        async void Breakout()
        {
            Transform g = Node("The Breakout", Vector3.zero);
            float Broken(float a) => 14.8f + 4.5f * Hash(Mathf.RoundToInt(a * 3.1f), 920) + 10f * Ease(0f, -0.75f, Mathf.Sin(a));
            await Slices.Breath;
            Hung(g, "Broken Shell", Bore((a, u) => Broken(a) + 5f * u * u, a => 90f, -12f, 12f, 50, 6f, 6, (a, r, face) =>
                face == 0 ? (Mathf.Sin(a) > 0.2f ? Lit : Tide) : Mathf.Sin(a) * r < -18f ? Hot : Hash((int)(a * 8f), (int)(r * 0.22f) + 921) < 0.55f ? Brown : Red));
            var slab = new[] { new Sculpt(), new Sculpt() };
            for (int i = 0; i < 13; i++)
            {
                await Slices.Breath;
                // Pieces of roof as they came down, still curved, on edge and leaning on one another.
                float s = i % 2 * 2f - 1f, big = 4f + 4.5f * Hash(i, 925);
                Quaternion q = Quaternion.Euler(24f * (Hash(i, 926) - 0.5f), 50f * (Hash(i, 927) - 0.5f), s * (38f * Hash(i, 928) - 8f));
                var at = new Vector3(s * (18.5f + big * 0.75f + 10f * Hash(i, 929)), -20f + big * 0.55f + 7f * Hash(i, 930), 13f + 14f * Hash(i, 931));
                for (int k = 0; k < 3; k++) slab[i % 2].Lump(at + q * new Vector3(0.5f * (k - 1) * (k - 1), (k - 1) * big * 0.55f, 0f), new Vector3(1.25f, big * 0.42f, big * 0.7f), q * Quaternion.Euler(0f, 0f, (k - 1) * 12f), 0.09f, 9, 6);
            }
            Rounded(g, "Roof Slabs", slab[0], rock[Brown]);
            Rounded(g, "Roof Slabs", slab[1], rock[Red]);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Caldera

        readonly List<(Item It, float Side, float Late, Vector2 Throw)> gouts = new List<(Item, float, float, Vector2)>();
        readonly List<(Item It, MeshRenderer R, float Strength)> fires = new List<(Item, MeshRenderer, float)>();
        readonly List<(Item It, MeshRenderer R)> smokes = new List<(Item, MeshRenderer)>();
        readonly List<Item> ashes = new List<Item>();
        const float Vent = -19f, Heave = 13f;

        async void Caldera()
        {
            Quarry();
            Plain();
            await Slices.Breath;
            for (int i = 0; i < 13; i++) LavaTrees(i);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Dyke(i);
            Spatter(6, 24f, -21.6f);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Fountain(i);
            Material flake = Shine(t => Color.Lerp(t.Rock, t.Fog, 0.25f) * 0.75f), smoke = Look.Cloud(Color.white, false);
            for (int i = 0; i < 110; i++)
            {
                await Slices.Breath;
                float a = Hash(i, 940) * Tunnel.TwoPi, r = 13f + 24f * Hash(i, 941), w = 0.5f + 0.9f * Hash(i, 942);
                ashes.Add(Stream("Ash", MeshKit.Octa(0.11f, 0.03f, 0.08f), flake, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Back + (i + 0.5f) * Span / 110f), new Vector3(0f, i * 40f, 30f), Vector3.one * w, new Vector3(20f, 50f, 0f)));
            }
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Item it = Stream("Smoke", Look.CloudCard(i), smoke, new Vector3(s * (25f + 26f * Hash(i, 945)), -16f + 34f * Hash(i, 946), Back + (i + 0.5f) * Span / 18f), Vector3.zero, new Vector3(9f + 6f * Hash(i, 947), 11f, 1f));
                smokes.Add((it, it.T.GetComponent<MeshRenderer>()));
            }
        }

        /// <summary>The floor of it: black crust in long ropes, and three rivers that wander across it between banks they built themselves.</summary>
        void Plain()
        {
            const float period = Span * 0.5f;
            const int rows = 44;
            Material crown = Burning(t => Color.Lerp(t.Rock, Fire, 0.85f) * 0.8f, 0.9f, 9f, 1.7f), margin = Burning(t => Color.Lerp(t.Rock, Fire, 0.5f) * 0.5f, 0.5f, 6f, 1.35f);
            Material[] mats = { crust, rock[Red], rock[Hot], margin, crown, rock[Top] };
            float Mid(int c, float u) => c == 0 ? -40f + 5f * Mathf.Sin(u + 1f) + 2f * Mathf.Sin(u * 3f) : c == 1 ? 7f * Mathf.Sin(u) + 2.5f * Mathf.Sin(u * 2f + 0.8f) : 42f + 5f * Mathf.Sin(u * 2f + 2f) + 2f * Mathf.Sin(u * 3f + 1f);
            float[] wide = { 2.6f, 4.2f, 3f };
            var tone = new List<int>();
            Vector2[] Cut(int r)
            {
                float u = r % rows / (float)rows * Tunnel.TwoPi;
                var o = new List<Vector2>();
                tone.Clear();
                void To(float x, float y, int t) { if (o.Count > 0) tone.Add(t); o.Add(new Vector2(x, y + 0.3f * Mathf.Sin(u * 9f + x * 0.4f))); }
                To(-96f, -9f, 0);
                To(-74f, -15f + 2f * Mathf.Sin(u * 2f), 5);
                To(-58f, -19.5f + Mathf.Sin(u * 3f), 1);
                for (int c = 0; c < 3; c++)
                {
                    float m = Mid(c, u), w = wide[c] * (1f + 0.35f * Mathf.Sin(u * 4f + c * 2f));
                    To(m - w - 5f, -22.2f, c == 1 ? 1 : 0);
                    To(m - w - 1.2f, -20.9f, 2);                                                // a bank it built
                    To(m - w, -22.9f, 2);
                    To(m - w * 0.45f, -23f, 3);
                    To(m + w * 0.45f, -23f, 4);
                    To(m + w, -22.9f, 3);
                    To(m + w + 1.2f, -20.9f, 2);
                    To(m + w + 5f, -22.2f, 2);
                    if (c < 2)
                    {
                        // The crust between two rivers, wrinkled up in the middle.
                        float n = Mid(c + 1, u) - wide[c + 1] * 1.35f - 5f, p = m + w + 5f;
                        To(Mathf.Lerp(p, n, 0.3f), -21.6f + 0.6f * Mathf.Sin(u * 7f + c), 1);
                        To(Mathf.Lerp(p, n, 0.55f), -22.6f, 0);
                        To(Mathf.Lerp(p, n, 0.8f), -21.8f + 0.6f * Mathf.Sin(u * 6f + c * 2f), 5);
                    }
                }
                To(62f, -19f + Mathf.Sin(u * 3f + 1f), 1);
                To(74f, -14f + 2f * Mathf.Sin(u * 2f + 2f), 0);
                To(96f, -8f, 5);
                return o.ToArray();
            }
            Cut(0);
            int[] as_ = tone.ToArray();
            river.AddRange(Loft("Caldera Floor", period, rows, Cut, mats, (r, e) => as_[e], 1f));
        }

        /// <summary>Lava trees: a flood stood this deep round a wood, set against the trunks and drained away, and the trunks burned out of them.</summary>
        void LavaTrees(int i)
        {
            float s = i % 2 * 2f - 1f;
            Transform t = Node("Lava Trees", Vector3.zero);
            Sculpt body = new Sculpt(), fold = new Sculpt(), inside = new Sculpt();
            for (int one = 0; one < 3; one++)
            {
                float h = Hash(i, one + 950), top = one == 0 ? Mathf.Lerp(-1f, 13f, h) : Mathf.Lerp(-15f, 1f, h), wide = 1f + 0.8f * Hash(i, one + 953), lean = s * (0.04f + 0.1f * Hash(i, one + 956));
                float x = s * (15.6f + wide * 1.7f + one * 4.6f + 3f * Hash(i, one + 959)), z = one * 4f - 4f;
                const int n = 11;
                var p = new Vector3[n];
                var r = new float[n];
                for (int k = 0; k < n; k++)
                {
                    float u = k / (n - 1f), y = Mathf.Lerp(-23f, top, u);
                    p[k] = new Vector3(x + lean * (y + 23f) + 0.25f * Mathf.Sin(k * 1.7f + i), y, z);
                    // Heavy at the foot, a collar at the flood's old level, ragged above it.
                    r[k] = wide * (0.72f + 1.3f * Mathf.Pow(1f - u, 4f) + 0.42f * Mathf.Exp(-(u - 0.78f) * (u - 0.78f) * 90f)) * (0.93f + 0.14f * Hash(k, i + one));
                }
                body.Tube(p, r, 10);
                Vector3 at = p[n - 1];
                float rim = r[n - 1];
                for (int k = 0; k < 6; k++)
                {
                    // The shell runs on above, broken: it was only ever a coat.
                    float a = k * Tunnel.TwoPi / 6f + h * 3f, tall = 0.5f + 2f * Hash(i * 7 + one, k + 962);
                    Vector3 way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rim * 0.8f;
                    body.Tube(new[] { at + way - Vector3.up * 0.4f, at + way * 1.05f + Vector3.up * tall }, new[] { rim * 0.5f, 0.08f }, 5);
                }
                if (one == 0) inside.Lump(at + Vector3.up * 0.12f, new Vector3(rim * 0.62f, 0.22f, rim * 0.62f), Quaternion.identity, 0.05f, 9, 4);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 1.4f + i, u = 0.3f + 0.12f * k;
                    Vector3 on = Vector3.Lerp(p[0], at, u);
                    fold.Lump(on + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * wide * 0.75f, new Vector3(0.6f, 1.5f, 0.6f) * wide * 0.7f, Quaternion.identity, 0.12f, 7, 5);
                }
            }
            Rounded(t, "Lava Trees", body, rock[i % 3 == 0 ? Red : Brown]);
            Rounded(t, "Folds", fold, rock[Top]);
            Part(t, "Embers Inside", inside.Done("lava-tree"), rock[Hot], Vector3.zero, Vector3.zero, Vector3.one);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f * Hash(i, 968)) * Span / 13f)));
        }

        /// <summary>A dyke: rock forced up a crack, left standing as a wall when the ash round it blew away.</summary>
        void Dyke(int i)
        {
            float s = i % 2 * 2f - 1f;
            var k = new Strata();
            const int along = 15, up = 9;
            const float step = 2.1f, tall = 4.6f;
            float Crest(int a) => up * (0.34f + 0.5f * Mathf.Sin(Mathf.PI * (a + 0.5f) / along)) * (0.72f + 0.5f * Hash(a / 2, i + 970));
            bool In(int a, int b) => a >= 0 && a < along && b < Crest(a);
            Vector3 P(int a, int b, float face)
            {
                float x = 1.7f * Mathf.Sin(a * 0.42f + i) + face * (1.3f + 0.05f * (up - b)) + 0.5f * (Hash(a * 5 + b, i + 971) - 0.5f);
                return new Vector3(x, -23.5f + b * tall + 1.1f * (Hash(a, b + i * 3 + 972) - 0.5f), (a - along * 0.5f) * step + 0.7f * (Hash(b, a + i * 3) - 0.5f));
            }
            for (int a = 0; a < along; a++)
                for (int b = 0; b < up; b++)
                {
                    if (!In(a, b)) continue;
                    for (int f = -1; f <= 1; f += 2)
                    {
                        k.Quad(P(a, b, f), P(a + 1, b, f), P(a + 1, b + 1, f), P(a, b + 1, f), new Vector3(f, 0f, 0f));
                        int next = a + (f + 1) / 2;
                        if (!In(a + f, b)) k.Quad(P(next, b, -1f), P(next, b, 1f), P(next, b + 1, 1f), P(next, b + 1, -1f), new Vector3(0f, 0f, f));
                    }
                    if (!In(a, b + 1)) k.Quad(P(a, b + 1, -1f), P(a, b + 1, 1f), P(a + 1, b + 1, 1f), P(a + 1, b + 1, -1f), Vector3.up);
                }
            Transform t = Dressed("Dyke", k.Done("dyke"));
            // Aslant to the way, each side opening toward you, its near end always clear of the ring.
            t.localRotation = Quaternion.Euler(0f, s * (12f + 20f * Hash(i, 975)), 0f);
            Stream(t, new Vector3(s * (31f + 13f * Hash(i, 976)), 0f, Back + (i + 0.6f) * Span / 8f));
        }

        /// <summary>A vent off to one side throwing fire: gobbets of it, up and over and down.</summary>
        void Fountain(int i)
        {
            float s = i % 2 * 2f - 1f, x = s * (34f + 10f * Hash(i, 980)), z = Back + (i + 0.25f) * Span / 6f;
            Transform t = Node("Vent", Vector3.zero);
            Sculpt cone = new Sculpt(), mouth = new Sculpt();
            for (int k = 0; k < 40; k++)
            {
                float u = k / 40f, a = k * 2.4f, r = Mathf.Lerp(6.5f, 2f, Mathf.Pow(u, 0.6f));
                cone.Lump(new Vector3(Mathf.Cos(a) * r, -23f + u * 4.6f, Mathf.Sin(a) * r), new Vector3(1.9f, 1.1f, 1.9f), Quaternion.Euler(a * 20f, a * 57f, 0f), 0.2f, 7, 5);
            }
            mouth.Lump(new Vector3(0f, Vent, 0f), new Vector3(2f, 0.6f, 2f), Quaternion.identity, 0.1f, 10, 4);
            Rounded(t, "Vent", cone, rock[Hot]);
            Part(t, "Mouth", mouth.Done("vent-mouth"), ventHeat ??= Skins.Of(Surface.Molten, new Color(0.5f, 0.16f, 0.05f), 0.9f, 0.9f, new Color(2.4f, 0.9f, 0.2f)), Vector3.zero, Vector3.zero, Vector3.one);
            Stream(t, new Vector3(x, 0f, z));
            Item glow = Stream("Fire Light", Look.HaloCard, fireLight ??= Look.Halo(Color.white, 1f), new Vector3(x, Vent + 7f, z), Vector3.zero, new Vector3(26f, 34f, 1f));
            fires.Add((glow, glow.T.GetComponent<MeshRenderer>(), 0.26f));
            for (int k = 0; k < 20; k++)
            {
                float a = Hash(i * 20 + k, 981) * Tunnel.TwoPi, w = 0.3f + 0.7f * Hash(k, i + 982);
                Item it = Stream("Gobbet", StarGyre.Stones.Mesh(1f, 1, 0.3f, k % 5), ventHeat, new Vector3(x, Vent, z), new Vector3(k * 50f, k * 80f, 0f), Vector3.one * w, new Vector3(90f, 130f, 0f));
                gouts.Add((it, x, Hash(k * 3, i + 983), new Vector2(Mathf.Cos(a) * (0.6f + 2.2f * Hash(k, 984)), 0.72f + 0.38f * Hash(k * 7, i + 985))));
            }
        }
        Material ventHeat, fireLight;

        /// <summary>The landmark of the Caldera: the mountain, its side running with fire and its smoke lit from beneath.</summary>
        Transform Mountain()
        {
            Transform end = Node("The Mountain", Vector3.zero);
            var tone = new Material[7];
            for (int i = 0; i < tone.Length; i++)
            {
                float u = i / (tone.Length - 1f);
                tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Rock, 0.12f), Color.Lerp(Color.Lerp(t.Rock, t.Fog, 0.35f), Fire, 0.22f) * 0.85f, u));
            }
            Material flank = Ramp(t => Color.Lerp(t.Background, t.Rock, 0.05f), t => Color.Lerp(t.Background, t.Rock, 0.24f), t => Color.Lerp(t.Fog, t.Rock, 0.48f) * 0.9f, t => Color.Lerp(t.Rock, Fire, 0.12f) * 0.72f, t => Color.Lerp(t.Rock, Fire, 0.5f) * 0.85f);
            Material heat = Ramp(t => Color.Lerp(t.Background, t.Rock, 0.16f), t => new Color(0.2f, 0.04f, 0.02f), t => new Color(0.62f, 0.13f, 0.03f), t => Fire * 1.05f, t => Color.Lerp(Fire, t.Accent, 0.55f) * 1.35f);
            const int around = 168, high = 58;
            const float foot = -26f, rim = 33f, mouth = 4.62f;
            // How far the ground stands out at an angle and a height: long ridges that fork as they come down, and gullies between.
            float Ridge(float a, float u)
            {
                float warp = a + 0.09f * Mathf.Sin(u * 6f + a * 3f) + 0.05f * Mathf.Sin(u * 13f);
                float main = 1f - Mathf.Abs(Mathf.PerlinNoise(warp * 3.1f + 4f, u * 0.7f + 2f) * 2f - 1f) * 1.9f, less = 1f - Mathf.Abs(Mathf.PerlinNoise(warp * 8.3f + 11f, u * 1.6f + 7f) * 2f - 1f) * 1.8f;
                return (5.6f * main + 3f * less * (1f - 0.5f * u)) * (1.1f - 0.75f * u) + 0.9f * (Mathf.PerlinNoise(a * 26f, u * 15f) - 0.5f);
            }
            // Slack at the foot and steep at the head, with a shoulder on one side where an older mouth was; the lip stands in teeth, broken down before you.
            Vector3 Bare(float a, float u)
            {
                float old = 13f * Mathf.Exp(-(a - 5.75f) * (a - 5.75f) * 5f - (u - 0.52f) * (u - 0.52f) * 16f), r = Mathf.Lerp(82f, 9.5f, Mathf.Pow(u, 0.46f)) + Ridge(a, u) + old;
                float low = 9f * Mathf.Exp(-(a - mouth) * (a - mouth) * 9f), teeth = 5.5f * (Mathf.PerlinNoise(a * 3.7f, 5f) - 0.4f) + 1.7f * (Mathf.PerlinNoise(a * 11f, 8f) - 0.5f), top = Mathf.Pow(u, 5f);
                return new Vector3(Mathf.Cos(a) * r - 5f * u, Mathf.Lerp(foot, rim, u) + (teeth - low) * top, Mathf.Sin(a) * r);
            }
            Vector3 Flat(Vector3 p) { p.z *= 0.16f; return p; }
            Mesh side = Modelling.Sheet("mountain", around, high, (i, j) => Bare(Mathf.PI * (0.97f + 1.06f * i / around), j / (float)high), Vector3.back);

            // The flows go down where the ground is lowest, slow and wide on the flats, and part round what stands in the way.
            var beds = new List<(float A, float U, float Wide)[]>();
            void Run(float a, float from, float to, float wide, int seed)
            {
                const int steps = 80;
                var bed = new (float, float, float)[steps + 1];
                float go = 0f;
                for (int n = 0; n <= steps; n++)
                {
                    float v = n / (float)steps, u = Mathf.Lerp(from, to, v), fall = Ridge(a - 0.035f, u) - Ridge(a + 0.035f, u);
                    go = Mathf.Lerp(go, Mathf.Clamp(fall * 0.011f, -0.022f, 0.022f) + 0.006f * Mathf.Sin(n * 0.31f + seed), 0.3f);
                    a += go;
                    float swell = Mathf.PerlinNoise(n * 0.13f, seed * 3.3f), pinch = Mathf.PerlinNoise(n * 0.22f, seed * 7.7f);
                    bed[n] = (a, u, wide * (0.45f + 0.9f * v) * (0.35f + 1.3f * swell) * (0.75f + 0.5f * pinch) * Mathf.InverseLerp(1.01f, 0.88f, v));
                }
                beds.Add(bed);
            }
            Run(mouth, 0.985f, 0.03f, 3f, 1);
            Run(mouth + 0.05f, 0.8f, 0.12f, 2f, 2);
            Run(mouth - 0.09f, 0.66f, 0.3f, 1.5f, 3);
            Run(mouth + 0.42f, 0.55f, 0.2f, 1.7f, 4);
            Run(5.7f, 0.5f, 0.02f, 1.5f, 5);
            Mesh worn = Modelling.Shade(end, side, flank, (p, n) =>
            {
                float a = Mathf.Repeat(Mathf.Atan2(p.z, p.x) - 1f, Tunnel.TwoPi) + 1f, u = Mathf.InverseLerp(foot, rim, p.y), lit = Mathf.Max(0f, Vector3.Dot(n, new Vector3(0.72f, 0.42f, -0.55f)));
                float ground = 0.05f + 0.95f * Mathf.Pow(lit, 1.3f) * (0.75f + 0.6f * (Mathf.PerlinNoise(a * 19f, u * 24f) - 0.5f)) + 0.018f * Ridge(a, u);
                // The rock beside a flow takes its light.
                float fire = 0f;
                foreach (var bed in beds)
                {
                    float at = Mathf.InverseLerp(bed[0].U, bed[80].U, u) * 80f;
                    var b = bed[Mathf.RoundToInt(at)];
                    float d = Mathf.Abs(Mathf.Cos(b.A) - Mathf.Cos(a)) * new Vector2(p.x, p.z).magnitude;
                    float past = Mathf.Max(0f, Mathf.Max(u - bed[0].U, bed[80].U - u)) * 59f;
                    fire = Mathf.Max(fire, Mathf.Exp(-(d * d + past * past) / 34f) * Mathf.Clamp01(b.Wide));
                }
                return ground + 0.34f * fire + 0.2f * Mathf.Pow(u, 9f);
            });
            Vector3[] skin = side.vertices;
            UnityEngine.Object.Destroy(side);
            // Squashed toward flat once it is shaded, so that all of it stays at the landmark's distance.
            for (int i = 0; i < skin.Length; i++) skin[i] = Flat(skin[i]);
            worn.vertices = skin;
            worn.RecalculateBounds();
            for (int b = 0; b < beds.Count; b++)
            {
                var bed = beds[b];
                int seed = b;
                Mesh flow = Modelling.Sheet("flow", 8, 80, (i, j) =>
                {
                    float across = i / 4f - 1f, r = new Vector2(Bare(bed[j].A, bed[j].U).x, Bare(bed[j].A, bed[j].U).z).magnitude, ragged = 0.7f + 0.7f * Mathf.PerlinNoise(j * 0.25f, seed * 9f + (i < 4 ? 3.5f : 6.5f));
                    Vector3 p = Flat(Bare(bed[j].A + across * bed[j].Wide * ragged / r, bed[j].U));
                    p.z -= 1.1f + 0.3f * seed;
                    return p;
                }, Vector3.back);
                int corner = 0;
                Modelling.Shade(end, flow, heat, (p, n) =>
                {
                    int i = corner % 9, j = corner++ / 9;
                    float across = i / 4f - 1f, v = j / 80f, raft = Mathf.PerlinNoise(p.x * 0.55f + 40f, p.y * 0.32f + seed * 5f + 40f);
                    // Brightest down the middle and near the mouth; lower down crust rafts over it until only the seams show.
                    float hot = (1f - across * across) * (1.05f - 0.42f * v), crust = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f - 0.24f * v, 0.72f - 0.16f * v, raft));
                    return Mathf.Abs(across) > 0.9f ? 0.04f : hot * (1f - 0.8f * crust);
                });
            }
            // The far wall of the crater, lit from below, seen over the broken part of the lip.
            Mesh far = Modelling.Sheet("crater wall", 40, 8, (i, j) =>
            {
                float x = i / 20f - 1f, y = j / 8f;
                return new Vector3(-5f + 9f * x, rim - 10f + y * (9f + 3f * Mathf.PerlinNoise(i * 0.23f, 3f) + 2f * Mathf.PerlinNoise(i * 0.8f, 9f)), 3f - 2f * x * x);
            }, Vector3.back);
            Modelling.Shade(end, far, heat, (p, n) => { float y = Mathf.InverseLerp(rim - 10f, rim + 2f, p.y); return Mathf.Clamp01(0.95f - 0.85f * y) + 0.3f * (Mathf.PerlinNoise(p.x * 0.9f + 20f, p.y * 0.35f + 60f) - 0.5f); });
            // Lower hills before it, dark.
            var hills = new Sculpt();
            for (int i = 0; i < 11; i++) hills.Lump(new Vector3((i - 5f) * 17f + 8f * Hash(i, 1000), -29f, -14f), new Vector3(15f + 8f * Hash(i, 1001), 7f + 7f * Hash(i, 1002), 3f), Quaternion.identity, 0.1f, 12, 8);
            Modelling.Relief(end, hills.Done("hills"), new[] { tone[0], tone[1], tone[2] }, new Vector3(0.2f, 1f, 0f), 0.15f);

            var plume = new Veil(Making, end);
            veils.Add(plume);
            for (int i = 0; i < 15; i++)
            {
                // Standing straight up at first, then bent over and spread by the wind.
                float u = i / 14f, size = 9f + 21f * u;
                float under = 1f - u;
                plume.Cloud(Look.CloudCard(i), false, new Vector3(-5f + 44f * u * u + 5f * Mathf.Sin(i * 2.2f), 38f + 46f * Mathf.Sqrt(u) + 4f * Mathf.Sin(i * 1.3f), 3f - 0.2f * i), new Vector3(size, size * 0.8f, 1f), t =>
                {
                    Color c = Color.Lerp(Color.Lerp(t.Fog, t.Rock, 0.2f) * 0.9f, Fire, 0.42f * under * under);
                    c.a = 0.8f - 0.25f * u;
                    return c;
                });
            }
            plume.Glow(new Vector3(-5f, 37f, -3f), new Vector3(58f, 46f, 1f), t => Color.Lerp(Fire, t.Accent, 0.25f) * (0.42f + 0.05f * Mathf.Sin(Clock * 1.7f)));
            return end;
        }

        // ---------------------------------------------------------------- each frame

        void Below(float dt)
        {
            foreach (var d in drops)
            {
                // Gathers at the tip, lets go, and is gone into the river.
                float u = Mathf.Repeat(Clock * 0.36f + d.Late, 1f), fall = Mathf.Max(0f, u - 0.45f) * 2.8f;
                d.It.Pos.y = Mathf.Max(d.From.y - 11f * fall * fall, River);
                d.It.T.localScale = Vector3.one * (d.It.Pos.y <= River ? 0f : Ease(0f, 0.4f, u) * 1.3f);
            }
            foreach (var g in gouts)
            {
                float u = Mathf.Repeat(Clock * 0.38f + g.Late, 1f), v = u * 2f - 1f, h = Heave * g.Throw.y;
                g.It.Pos.x = g.Side + g.Throw.x * 2.1f * u;
                g.It.Pos.y = Vent + h * (1f - v * v);
                g.It.T.localScale = Vector3.one * (0.35f + 0.5f * Hash((int)(g.Late * 97f), 1010)) * Ease(0f, 0.06f, u) * (1f - Ease(0.9f, 1f, u));
            }
            foreach (var f in fires)
            {
                Theme t = f.It.Home.Seen;
                Look.Fade(f.R, Color.Lerp(Fire, t.Accent, 0.3f) * (f.Strength * (0.9f + 0.1f * Mathf.Sin(Clock * 2.3f + f.It.Pos.x)) * (1f - Ease(80f, 135f, f.It.Pos.z)) * Ease(-8f, 12f, f.It.Pos.z)), Color.black, 0.999f);
            }
            foreach (var s in smokes)
            {
                s.It.Pos.y += 2.4f * dt;
                if (s.It.Pos.y > 22f) s.It.Pos.y -= 40f;
                Color c = Color.Lerp(s.It.Home.Seen.Fog, s.It.Home.Seen.Rock, 0.3f) * 0.8f;
                c.a = 0.42f * Mathf.Sin(Mathf.InverseLerp(-18f, 22f, s.It.Pos.y) * Mathf.PI) * (1f - Ease(80f, 135f, s.It.Pos.z)) * Ease(-4f, 18f, s.It.Pos.z);
                Look.Fade(s.R, c, Color.black, 0.999f);
            }
            foreach (Item a in ashes)
            {
                a.Pos.y -= 2.2f * dt;
                a.Pos.x += 0.9f * dt;
                // Round again above; it never crosses the ring's own space.
                if (a.Pos.y < -23f) a.Pos.y += 46f;
                if (a.Pos.x > 38f) a.Pos.x -= 76f;
                bool clear = a.Pos.x * a.Pos.x + a.Pos.y * a.Pos.y > 12.8f * 12.8f;
                if (a.T.gameObject.activeSelf && !clear) a.T.localScale = Vector3.zero; else if (clear && a.T.localScale.x == 0f) a.T.localScale = Vector3.one;
            }
        }
    }
}
