using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The further stretches of stage 47 (RSG-T253). You fall out of the Shaft into the Bell, a bubble the size of a town blown in
    /// the glass, dark and cold, its walls grown inward with columns like a geode and the lava falling free through the middle of
    /// it in ropes. Its floor has broken in. Under that is the Crucible, where the walls themselves are running and the melt
    /// fills the view.
    /// </summary>
    public sealed partial class Basalt
    {
        District[] DownTheShaft() => Settle(
            new District { Name = "The Shaft", From = 0f, Build = Shaft, Mark = () => Melt(11f, 19f), Closed = true },
            new District
            {
                Name = "The Bell", From = 0.3f, Gate = Lip, Build = Bell, Mark = BrokenFloor, Closed = true,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.3f, 0.34f, 0.46f), 0.75f);
                    t.Fog = new Color(0.03f, 0.032f, 0.058f);
                    t.Background = new Color(0.014f, 0.014f, 0.028f);
                    t.FogStart = 24f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.2f, Size = 26f, Tint = 0.1f }
            },
            new District
            {
                Name = "The Crucible", From = 0.62f, Gate = FloorHole, Build = Crucible, Mark = () => Melt(30f, 48f), Closed = true,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.4f, 0.16f, 0.1f), 0.7f);
                    t.Fog = Color.Lerp(t.Fog, new Color(0.24f, 0.062f, 0.018f), 0.85f);
                    t.Background = new Color(0.11f, 0.026f, 0.01f);
                    t.FogStart = 28f; t.FogEnd = 165f;
                },
                Air = new Surrounds.Place { Banks = 22, Thick = 0.2f, Size = 26f, Tint = 0.6f }
            });

        /// <summary>Down is ahead: tops of columns face you.</summary>
        static Vector3 Facing(Vector3 p) => new Vector3(p.x, p.z, -p.y);

        /// <summary>The last ledge of the shaft: a floor of columns in broken rings with the way through it, the streams running in over its edge.</summary>
        async void Lip()
        {
            Material[] glass = Glass();
            const float size = 1.9f;
            float Top(int q, int r)
            {
                Vector2 c = Columns.At(size, q, r);
                float far = c.magnitude, a = Mathf.Atan2(c.y, c.x);
                if (far < 17f + 1.2f * Mathf.Sin(a * 4f + 1f)) return float.NaN;
                if (far > 41f) return Closed;
                float h = 1.6f * Mathf.Floor((far - 15f) / 3.6f);
                return FromChannel(a) * far < 2.6f ? h - 0.8f : h + 2.2f * Hash(q * 3, r * 5) + (Hash(q, r * 7) < 0.1f ? 3f : 0f);
            }
            var k = new Columns(6, size, 2.8f, -11f, 160, Facing);
            k.Fill(-15, 15, -21, 21, Top, (q, r) =>
            {
                Vector2 c = Columns.At(size, q, r);
                if (FromChannel(Mathf.Atan2(c.y, c.x)) * c.magnitude < 2.6f) return new Vector2Int(4, 4);
                return new Vector2Int(Hash(q * 5, r * 3) < 0.7f ? 0 : 1, Hash(q * 5, r * 3) < 0.8f ? 2 : 1);
            });
            await Slices.Breath;
            Portal(Dressed("The Lip", Done(k.Kits, "shaft-lip"), glass));
        }

        // ---------------------------------------------------------------- the Bell

        const int Round = 44, Ropes = 4;                                        // columns to a ring of the bell's wall
        static float RopeAt(int n) => Channels[n] + 0.25f;
        readonly List<Length> strands = new List<Length>();
        readonly List<(Item It, MeshRenderer R)> washes = new List<(Item, MeshRenderer)>();
        readonly List<(Item It, MeshRenderer R, float Late)> flares = new List<(Item, MeshRenderer, float)>();

        async void Bell()
        {
            Material[] glass = Glass();
            Mesh[][] made = { Geode(0), Geode(1), Geode(2) };
            for (int i = 0; i < Tiers; i++)
            {
                await Slices.Breath;
                Item it = Aim(Stream(Dressed("Bell Wall", made[i % 3], glass), new Vector3(0f, 0f, Back + (i + 0.5f) * Tier)));
                it.Restless = true;
                tiers.Add(it);
            }
            // The streams fall free here, in ropes that swell and thin.
            Material[] hot = { glass[4], glass[5] };
            for (int n = 0; n < Ropes; n++)
            {
                await Slices.Breath;
                int s = n;
                float at = RopeAt(n);
                strands.AddRange(Loft("Falling Lava", Span * 0.5f, 44, r =>
                {
                    float u = r / 44f * Tunnel.TwoPi, far = 18.6f + 0.9f * Mathf.Sin(u + s * 2f), a = at + 0.05f * Mathf.Sin(u * 2f + s), w = 0.55f + 0.25f * Mathf.Sin(u * 5f + s) + 0.18f * Mathf.Sin(u * 9f + s * 3f);
                    var o = new Vector2[9];
                    for (int k = 0; k < 9; k++) { float b = k % 8 * Tunnel.TwoPi / 8f + 0.4f * Mathf.Sin(u * 2f); o[k] = new Vector2(Mathf.Cos(a) * far + Mathf.Cos(b) * w, Mathf.Sin(a) * far + Mathf.Sin(b) * w); }
                    return o;
                }, hot, (r, e) => e == (s * 3 + 1) % 8 ? 1 : 0, -1f));
                for (int k = 0; k < 6; k++)
                {
                    Item it = Stream("Wash", Look.HaloCard, glowing, new Vector3(Mathf.Cos(at) * 20f, Mathf.Sin(at) * 20f, Back + (k + n * 0.25f) * Span / 6f), Vector3.zero, new Vector3(17f, 17f, 1f));
                    washes.Add((it, it.T.GetComponent<MeshRenderer>()));
                }
            }
            // Glass broken off the walls, going down not much slower than you.
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float a = Hash(i, 170) * Tunnel.TwoPi, w = 0.4f + 0.9f * Hash(i, 171);
                Stream("Falling Glass", MeshKit.Octa(0.45f, 1.5f, 0.2f), glass[i % 2], Around(a, 15.5f + 2.5f * Hash(i, 172), Back + (i + 0.5f) * Span / 26f), new Vector3(i * 30f, i * 50f, 0f), Vector3.one * w, new Vector3(25f, 14f, 9f), 0.45f);
            }
            Embers(30);
        }

        /// <summary>A stretch of the bell's wall: columns grown in toward the middle from all round it, in banks and hollows.</summary>
        static Mesh[] Geode(int kind)
        {
            const int rows = 5;
            float size = Tier / (rows * Root3), wall = Round * 1.5f * size / Tunnel.TwoPi;
            float Top(int q, int r)
            {
                // Round the wall and back to where it started: the same column, though the slant of the rows counts it differently.
                if (q < 0) return Top(q + Round, r - Round / 2);
                if (q >= Round) return Top(q - Round, r + Round / 2);
                Vector2 c = Columns.At(size, q, r);
                if (Mathf.Abs(c.y) > Half + 0.01f) return Top(q, r - (int)Mathf.Sign(c.y) * rows) - 2.5f;
                float a = c.x / wall, along = Mathf.Cos(c.y / Tier * Mathf.PI), bank = Mathf.Max(0f, Mathf.Sin(a * 3f + kind * 2.1f)) * along + 0.5f * Mathf.Max(0f, Mathf.Sin(a * 7f + kind));
                float h = 0.6f + 6f * bank + 2.6f * Hash(q * 3 + kind, r * 5) + (Hash(q + kind, r * 7) < 0.08f ? 3f : 0f);
                bool behind = false;
                for (int n = 0; n < Ropes; n++) behind |= Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, RopeAt(n) * Mathf.Rad2Deg)) < 9f;
                return Mathf.Min(h, behind ? 4.5f : wall - 15.6f);
            }
            var k = new Columns(6, size, 3f, -3f, kind + 170, p =>
            {
                float a = p.x / wall, far = wall - p.y;
                return new Vector3(Mathf.Cos(a) * far, Mathf.Sin(a) * far, p.z);
            });
            k.Fill(0, Round - 1, -26, 4, Top, (q, r) =>
            {
                float z = Columns.At(size, q, r).y, h = Hash(q * 5 + kind, r * 3);
                return z < -Half - 0.01f || z >= Half - 0.01f ? Skip : new Vector2Int(h < 0.6f ? 0 : 1, h < 0.75f ? 2 : 1);
            });
            return Done(k.Kits, "bell-wall");
        }

        static float Apart(float a, float b) => Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg)) * Mathf.Deg2Rad;

        /// <summary>The landmark of the Bell: its floor coming up at you, paved, cracked right across, and fallen in at the middle on the fire below.</summary>
        Transform BrokenFloor()
        {
            Transform end = Node("The Broken Floor", Vector3.zero);
            end.localScale = Vector3.one * 0.85f;
            const int tones = 8;
            var stone = new Material[tones];
            for (int i = 0; i < tones; i++)
            {
                float u = i / (tones - 1f);
                stone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Rock, 0.2f), Color.Lerp(t.Rock, t.Accent, 0.62f) * 0.9f, u * u));
            }
            Material[] heat =
            {
                Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.94f, 0.8f), 0.7f) * 1.5f), Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.8f, 0.4f), 0.45f) * 1.1f),
                Distant(t => t.Accent * 0.8f), Distant(t => Color.Lerp(t.Accent, new Color(0.3f, 0.02f, 0f), 0.65f) * 0.6f), Distant(t => Color.Lerp(t.Background, new Color(0.3f, 0.03f, 0.01f), 0.3f))
            };
            MeshKit[] top = Kits(tones), fire = Kits(heat.Length);
            // Under the paving: white at the hole, out to nothing.
            float[] ring = { 0f, 5f, 10f, 17f, 27f, 70f };
            for (int k = 0; k + 1 < ring.Length; k++)
                for (int i = 0; i < 40; i++)
                {
                    Vector3 P(int n, float r) { float a = n * Tunnel.TwoPi / 40f, w = r * (1f + 0.12f * Mathf.Sin(a * 3f + k) + 0.06f * Mathf.Sin(a * 7f)); return new Vector3(Mathf.Cos(a) * w, Mathf.Sin(a) * w, 3f + 0.15f * k); }
                    fire[k].Quad(P(i, ring[k] * 0.8f), P(i + 1, ring[k] * 0.8f), P(i + 1, ring[k + 1]), P(i, ring[k + 1]), Vector3.back);
                }
            const float size = 2.7f;
            for (int q = -15; q <= 15; q++)
                for (int r = -22; r <= 22; r++)
                {
                    Vector2 c = Columns.At(size, q, r);
                    float far = c.magnitude, a = Mathf.Atan2(c.y, c.x);
                    float edge = far - 10.5f - 3f * Mathf.Sin(a * 3f + 1f) - 3.5f * Hash(q * 3, r * 5 + 180);
                    if (far > 62f || edge < 0f) continue;
                    // Two cracks run out from the hole; the slabs beside them have dropped and tilted.
                    float crack = Mathf.Min(Mathf.Abs(Mathf.Sin(a - 0.7f - 0.012f * far)), Mathf.Abs(Mathf.Sin(a + 0.95f + 0.01f * far))) * far;
                    bool split = crack < 1.7f && far < 46f;
                    if (split && Hash(q, r + 181) < 0.45f) continue;
                    float wet = 99f;
                    for (int n = 0; n < Ropes; n++) wet = Mathf.Min(wet, Apart(a, RopeAt(n)) * far);
                    bool runs = wet < 2.4f && far < 23f;
                    float lit = 0.75f * Mathf.Exp(-edge / 7f) + (split ? 0.25f : 0f) + 0.2f * Hash(q * 5, r * 3 + 182) + 0.03f, w = size * (split ? 0.8f : 0.93f), tilt = split ? 0.5f : 0.12f;
                    var mid = new Vector3(c.x, c.y, -0.4f * Hash(q, r));
                    for (int k = 0; k < 6; k++)
                    {
                        float a0 = k * Tunnel.TwoPi / 6f, a1 = (k + 1) * Tunnel.TwoPi / 6f, way = (a0 + a1) * 0.5f;
                        Vector3 p0 = mid + new Vector3(Mathf.Cos(a0) * w, Mathf.Sin(a0) * w, 0f), p1 = mid + new Vector3(Mathf.Cos(a1) * w, Mathf.Sin(a1) * w, 0f);
                        // Each lies a little out of true, so the light from the hole finds one side of it.
                        float turned = lit * (1f + tilt * Mathf.Cos(way - a + 4f * Hash(q * 7, r + 183)));
                        (runs ? fire[far < 16f ? 1 : 2] : top[Mathf.Clamp((int)(turned * tones), 0, tones - 1)]).Tri(mid, p0, p1, Vector3.back);
                        // The side of the slab that looks into the hole.
                        Vector3 down = new Vector3(-Mathf.Cos(a) * 1.1f, -Mathf.Sin(a) * 1.1f, 1.5f);
                        if (edge < 3.4f && Mathf.Cos(way - a) < -0.4f) fire[2].Quad(p0, p1, p1 + down, p0 + down, Vector3.back);
                    }
                }
            Hang(end, "Fire Below", fire, heat);
            Hang(end, "Bell Floor", top, stone);
            var light = new Veil(Making, end);
            veils.Add(light);
            light.Glow(new Vector3(0f, 0f, -3f), new Vector3(62f, 62f, 1f), t => t.Accent * (0.34f + 0.03f * Mathf.Sin(Clock * 1.9f)));
            return end;
        }

        // ---------------------------------------------------------------- the way through the floor

        /// <summary>The bell's floor as you go through it: slabs as broad as houses, fire in the joints, a ragged hole.</summary>
        async void FloorHole()
        {
            Material[] glass = Glass();
            const float size = 4.3f;
            float Top(int q, int r)
            {
                Vector2 c = Columns.At(size, q, r);
                float far = c.magnitude;
                if (far < 19f + 2.4f * Hash(q * 3, r * 5 + 190)) return float.NaN;
                if (far > 62f) return Closed;
                return (far < 28f ? -1.6f : 0.5f) * Hash(q, r + 191) + 0.3f;
            }
            var k = new Columns(6, size, 3.4f, -7f, 190, Facing);
            k.Fill(-10, 10, -14, 14, Top, (q, r) => new Vector2Int(Hash(q, r + 192) < 0.5f ? 0 : 1, Hash(q, r + 193) < 0.6f ? 2 : 1));
            for (int i = 0; i < 48; i++)
            {
                await Slices.Breath;
                // The fire they lie on, between them and round the hole.
                Vector3 P(int n, float r) { float a = n * Tunnel.TwoPi / 48f; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 3.2f); }
                k.Kits[4].Quad(P(i, 17.2f + 1.2f * Hash(i, 194)), P(i + 1, 17.2f + 1.2f * Hash((i + 1) % 48, 194)), P(i + 1, 66f), P(i, 66f), Vector3.back);
            }
            await Slices.Breath;
            Transform g = Dressed("The Floor", Done(k.Kits, "bell-floor"), glass);
            var slab = new Sculpt();
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                // Some hang in the hole's edge, tipped over it.
                float a = i * 0.9f + 0.3f * Hash(i, 195);
                slab.Lump(new Vector3(Mathf.Cos(a) * 22f, Mathf.Sin(a) * 22f, 1f + 3f * Hash(i, 196)), new Vector3(3.6f, 3.2f, 1.1f), Quaternion.Euler(-Mathf.Sin(a) * 42f, Mathf.Cos(a) * 42f, i * 40f), 0.06f, 6, 4);
            }
            await Slices.Breath;
            Part(g, "Tipped Slabs", slab.Done("tipped-slabs"), glass[1], Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Crucible

        /// <summary>Where the stone itself gives way: columns slumped into one another like candles, fire in every joint between them.</summary>
        async void Crucible()
        {
            Material[] glass = Glass();
            const int flutes = 15, fine = 6, around = flutes * fine, rows = 44;
            await Slices.Breath;
            Length[] wall = Loft("Melting Wall", Span * 0.5f, rows, r =>
            {
                float u = r / (float)rows * Tunnel.TwoPi;
                var o = new Vector2[around + 1];
                for (int i = 0; i <= around; i++)
                {
                    float a0 = i % around * Tunnel.TwoPi / around, a = a0 + 0.07f * Mathf.Sin(u * 2f + a0 * 2f), flute = Mathf.Abs(Mathf.Sin(a0 * flutes * 0.5f)), one = Hash(i % around / fine, 200);
                    // Rounded in, sharp at the joint; sagging in folds one under another.
                    float sag = Mathf.Sin(u * (3f + (int)(one * 3f)) + one * 6f), far = 22.4f + 1.5f * Mathf.Sin(a0 * 2f + u) - (3f + 2.4f * one) * flute * (0.85f + 0.3f * sag) - 0.4f * Mathf.Sin(u * 13f + one * 9f) * flute;
                    far = Mathf.Max(far, 14.4f);
                    o[i] = new Vector2(Mathf.Cos(a) * far, Mathf.Sin(a) * far);
                }
                return o;
            }, glass, (r, e) =>
            {
                int at = e % fine, one = e / fine;
                if (at == 0 || at == fine - 1) return one % 4 == 0 ? 5 : 4;
                return at == 1 || at == fine - 2 ? 3 : Hash(one, 201) < 0.6f ? 1 : 0;
            }, 1f);
            await Slices.Breath;
            Smooth(wall);
            for (int i = 0; i < 30; i++)
            {
                await Slices.Breath;
                // Tongues of it hanging off the walls the way everything falls, still hot at the tip.
                float a = i * 2.399f, one = Hash(i, 202), reach = 3.4f + 2f * one;
                Transform t = Node("Hanging Glass", Vector3.zero);
                Sculpt body = new Sculpt(), tip = new Sculpt();
                const int n = 9;
                var p = new Vector3[n];
                var w = new float[n];
                for (int k = 0; k < n; k++)
                {
                    float u = k / (n - 1f), far = 21.5f - reach * Mathf.Sin(u * 1.9f);
                    p[k] = new Vector3(Mathf.Cos(a) * far, Mathf.Sin(a) * far, (6f + 7f * one) * u * u);
                    w[k] = Mathf.Lerp(2.3f, 0.35f, Mathf.Sqrt(u)) + (k == n - 2 ? 0.3f : 0f);
                }
                body.Tube(p, w, 9);
                tip.Lump(p[n - 1], new Vector3(0.62f, 0.62f, 1.1f), Quaternion.identity, 0.05f, 9, 6);
                Mesh m = body.Done("hanging-glass");
                Modelling.Smooth(m);
                Part(t, "Hanging Glass", m, glass[i % 3 == 0 ? 3 : 1], Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Hot Tip", tip.Done("hanging-tip"), glass[5], Vector3.zero, Vector3.zero, Vector3.one);
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 30f)));
            }
            Material gas = Look.Cloud(Color.white, true);
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float a = i * 1.7f + Hash(i, 205);
                Item it = Stream("Burning Gas", Look.CloudCard(i), gas, Around(a, 18.5f + 2.5f * Hash(i, 206), Back + (i + 0.5f) * Span / 18f), new Vector3(0f, 0f, i * 60f), Vector3.one * 5f, default, 1.35f);
                flares.Add((it, it.T.GetComponent<MeshRenderer>(), Hash(i, 207)));
            }
            Embers(120);
        }

        void Falling(float speed)
        {
            foreach (Length l in strands) l.Drift = -speed * 0.35f;         // it falls faster than you do
            Color thrown = pit[1].Seen.Accent;
            foreach (var w in washes) Look.Fade(w.R, thrown * (0.14f * (1f - Ease(70f, 130f, w.It.Pos.z)) * Ease(-10f, 10f, w.It.Pos.z)), Color.black, 0.999f);
            foreach (var f in flares)
            {
                // Gas out of the walls catches, swells and is gone.
                float u = Mathf.Repeat(Clock * 0.5f + f.Late, 1f);
                f.It.T.localScale = Vector3.one * (3f + 6f * Mathf.Sqrt(u));
                Color c = f.It.Home.Seen.Accent * 0.5f;
                c.a = Ease(0f, 0.12f, u) * (1f - Ease(0.3f, 1f, u)) * (1f - Ease(70f, 130f, f.It.Pos.z)) * Ease(-6f, 12f, f.It.Pos.z);
                Look.Fade(f.R, c, Color.black, 0.999f);
            }
        }
    }
}
