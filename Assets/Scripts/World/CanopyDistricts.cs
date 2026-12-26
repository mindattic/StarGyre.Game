using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 49's three districts (RSG-T253). The Leaf Sea is the roof of the jungle. A hollow bough takes the way down through it
    /// into the Understory, where no sun comes: trees standing on their roots over black water, everything that grows there
    /// giving its own cold light, and the Heart, the open bole of the oldest of them. Beyond the torn hull lodged at its edge is
    /// the Burn, the swathe a falling warship cut: charred trunks, embers under ash, her frames standing among them, and the
    /// wreck itself broken across the trees, still alight inside.
    /// </summary>
    public sealed partial class Canopy
    {
        District[] Course() => Settle(
            new District
            {
                Name = "The Leaf Sea", From = 0f,
                Build = LeafSea, Mark = FirstTree
            },
            new District
            {
                Name = "The Understory", From = 0.3f, Up = -1f,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.24f, 0.27f, 0.33f), 0.65f); t.Accent = new Color(0.32f, 1f, 0.82f);
                    t.Fog = new Color(0.022f, 0.072f, 0.082f); t.Background = new Color(0.008f, 0.024f, 0.034f);
                    t.FogStart = 28f; t.FogEnd = 148f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.26f, Size = 24f, Tint = 0.22f, From = 195f, To = 345f },
                Gate = HollowBough, Build = Understory, Mark = Heart
            },
            new District
            {
                Name = "The Burn", From = 0.62f, Up = -3f,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.3f, 0.26f, 0.25f), 0.8f); t.Accent = new Color(1f, 0.46f, 0.16f);
                    t.Fog = new Color(0.17f, 0.082f, 0.055f); t.Background = new Color(0.075f, 0.04f, 0.042f);
                    t.FogStart = 32f; t.FogEnd = 158f;
                },
                Air = new Surrounds.Place { Banks = 42, Thick = 0.32f, Size = 38f, Tint = 0.16f, Pale = 0.08f },
                Gate = TornHull, Build = Burn, Mark = FallenShip
            });

        /// <summary>A cloud of specks that drifts: up when Rate is above nought, sinking below it.</summary>
        sealed class Motes { public Item It; public Transform T; public MeshRenderer R; public float Rate, Seed, Strength; }
        readonly List<Motes> motes = new List<Motes>();
        MeshRenderer heartLight, heartMist, wreckFire, wreckSky;
        readonly MeshRenderer[] smoke = new MeshRenderer[9];
        const float MoteTall = 40f;

        Item Stand(Transform t, float z) => Aim(Stream(t, new Vector3(0f, 0f, Back + z)));
        MeshRenderer Glow(Transform on, Vector3 at, Vector2 size, Vector3 euler = default) => Part(on, "Light", Look.HaloCard, ray, at, euler, new Vector3(size.x, size.y, 1f)).GetComponent<MeshRenderer>();
        void Lit(Item it, MeshRenderer r, float strength) => soft.Add(new Soft { It = it, R = r, Strength = strength, Own = true });
        static void Put(Transform on, string name, Sculpt s, Material m) => MeshKit.Child(on, name, s.Done("canopy " + name), m, Vector3.zero, Vector3.zero);

        void Drift()
        {
            foreach (Motes m in motes)
            {
                m.T.localPosition = new Vector3(1.6f * Mathf.Sin(Clock * 0.5f + m.Seed), Mathf.Repeat(Clock * m.Rate + m.Seed * 7f, MoteTall), 0f);
                Look.Fade(m.R, m.It.Home.Seen.Accent * (m.Strength * Share(m.It.Home) * Seen(m.It.Pos.z)), Color.black, 0.999f);
            }
        }

        void Beyond()
        {
            float heart = Sight(run[1]), wreck = Sight(run[2]);
            Color cold = run[1].Seen.Accent, fire = run[2].Seen.Accent;
            Look.Fade(heartLight, cold * ((0.42f + 0.06f * Mathf.Sin(Clock * 0.9f)) * heart), Color.black, 0.999f);
            Look.Fade(heartMist, cold * (0.16f * heart), Color.black, 0.999f);
            float flicker = 0.8f + 0.12f * Mathf.Sin(Clock * 7.3f) + 0.08f * Mathf.Sin(Clock * 12.1f + 1f);
            Look.Fade(wreckFire, fire * (0.5f * flicker * wreck), Color.black, 0.999f);
            Look.Fade(wreckSky, fire * (0.2f * wreck), Color.black, 0.999f);
            for (int i = 0; i < smoke.Length; i++)
            {
                // Rolling up from her back and leaning off with the wind.
                float u = Mathf.Repeat(Clock * 0.035f + i / (float)smoke.Length, 1f);
                Transform t = smoke[i].transform;
                t.localPosition = new Vector3(6f + 50f * u * u + 3f * Mathf.Sin(i * 2f), 6f + 62f * u, -6f - 0.2f * i);
                t.localScale = new Vector3(20f + 34f * u, 16f + 24f * u, 1f);
                Color c = Color.Lerp(fire * 0.42f, run[2].Seen.Background * 0.8f, Ease(0f, 0.35f, u));
                c.a = 0.62f * wreck * Mathf.Sin(u * Mathf.PI);
                Look.Fade(smoke[i], c, Color.black, 0.999f);
            }
        }

        /// <summary>A block of specks filling the way, looped over its own height.</summary>
        void Specks(int i, int of, float size, float rate, float strength)
        {
            Transform t = Node("Motes", Vector3.zero), d = Joint(t, Vector3.zero);
            const int half = 60;
            Mesh all = Modelled.Cards("motes", half * 3, k =>
            {
                int j = k % half;
                float x = 64f * (Hash(j, 200 + i) - 0.5f), y = MoteTall * (Hash(j, 210 + i) + k / half) - 62f, z = Span / of * (Hash(j, 220 + i) - 0.5f);
                return Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.identity, Vector3.one * size * (0.6f + 0.8f * Hash(j, 230 + i)));
            });
            MeshRenderer r = Part(d, "Motes", all, ray, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>();
            motes.Add(new Motes { It = Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / of)), T = d, R = r, Rate = rate, Seed = i * 1.7f, Strength = strength });
        }

        // ---------------------------------------------------------------- the hollow bough

        async void HollowBough()
        {
            Transform g = Node("Hollow Bough", Vector3.zero);
            // Bark in deep folds outside, dead wood inside, the hole worn uneven.
            await Slices.Breath;
            Mesh[] m = Bore((a, u) => 14.5f + 1.5f * Mathf.Abs(Mathf.Sin(a * 4.5f + 2f * u)) + 1.4f * (0.5f + 0.5f * Mathf.Sin(a * 2f + 1f)), a => 95f, -15f, 13f, 56, 4.5f, 3,
                (a, r, face) => face == 0 ? 1 : r < 20f ? 2 : (int)(a * 5.4f + 1.6f * Mathf.Sin(r * 0.15f)) % 2);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (m[i] != null) MeshKit.Child(g, "Bole", m[i], bark[i], Vector3.zero, Vector3.zero);
            // Its rim, swollen where the tree tried to close the wound, and roots gone over it.
            Faces f = Bark();
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                var p = new Vector3[33];
                var r = new float[33];
                for (int i = 0; i < 33; i++)
                {
                    float a = i * Tunnel.TwoPi / 32f, thick = (2.1f - 0.4f * k) * (1f + 0.25f * Mathf.Sin(a * 3f + k * 2f)), way = 17.4f + 3.6f * k + thick + 1.2f * Mathf.Sin(a * 2f + k);
                    p[i] = new Vector3(Mathf.Cos(a) * way, Mathf.Sin(a) * way, -17f + 1.6f * k + 0.8f * Mathf.Sin(a * 5f + k)); r[i] = thick;
                }
                f.Limb(p, r, 10, 0.1f);
            }
            for (int k = 0; k < 13; k++)
            {
                await Slices.Breath;
                float a = k * Tunnel.TwoPi / 13f + 0.3f * Hash(k, 240), thick = 1.1f + 1.3f * Hash(k, 241);
                Vector3 P(float r, float turn, float z) => new Vector3(Mathf.Cos(a + turn) * r, Mathf.Sin(a + turn) * r, z);
                f.Limb(new[] { P(19.6f, 0f, -20f), P(26f, 0.12f, -21.5f), P(36f, 0.05f, -20.5f), P(50f, 0.22f, -21f), P(68f, 0.16f, -18f) }, new[] { thick * 0.5f, thick, thick * 1.3f, thick * 1.7f, thick * 2.2f }, 9, 0.12f);
            }
            f.On(g, "Healed Rim", bark);
            var caps = new Sculpt();
            var edge = new Sculpt();
            await Slices.Breath;
            for (int k = 0; k < 24; k++) { float a = k * 2.399f, r = 20f + 9f * Hash(k, 242), s = 0.8f + 1.4f * Hash(k, 243); Shelf(caps, edge, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -18.6f), Quaternion.LookRotation(Vector3.back), s * 1.5f, k); }
            Put(g, "Shelf Fungus", caps, bracket); Put(g, "Living Edge", edge, glowing);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Understory

        Material glowing, bracket, thread, blackWater, ash, ember, hullSkin, hullFrame;

        static float Bed(float x, float z)
        {
            float u = z / Period * Tunnel.TwoPi, far = Mathf.Max(0f, Mathf.Abs(x) - 17f);
            return -18.2f + 1.5f * Mathf.Sin(x * 0.21f + u * 2f) + 0.9f * Mathf.Sin(x * 0.47f - u * 3f) + 0.16f * far + 0.004f * far * far;
        }

        void Ground(string name, Material[] mats, System.Func<float, float, int> tone)
        {
            float step = Period / Rows;
            const int n = 39;
            Vector2 P(int r, int i) { float x = (i - (n - 1) * 0.5f) * 3.9f; return new Vector2(x + 0.8f * (Hash(i, r + 250) - 0.5f), Bed(x, r * step)); }
            Length[] made = Loft(name, Period, Rows, r => { var p = new Vector2[n]; for (int i = 0; i < n; i++) p[i] = P(r, i); return p; }, mats, (r, e) => tone((P(r, e).y + P((r + 1) % Rows, e + 1).y) * 0.5f, P(r, e).x), 1f);
            Modelled.Smooth(System.Array.ConvertAll(made, l => l.Mesh));
        }

        async void Understory()
        {
            Palette();
            glowing = Shine(t => Color.Lerp(t.Accent, Color.white, 0.12f) * 1.15f);
            bracket = Solid(t => Color.Lerp(t.Rock, new Color(0.34f, 0.27f, 0.2f), 0.55f) * 0.55f, 0.06f, Surface.Sand, 2.6f);
            thread = Shine(t => t.Accent * 0.75f);
            blackWater = Solid(t => Color.Lerp(t.Background, t.Accent, 0.09f), 0.3f);
            Ground("Forest Floor", new[] { bark[3] }, (y, x) => 0);
            await Slices.Breath;
            Loft("Still Water", Period, Rows, r => new[] { new Vector2(-60f, -17.7f), new Vector2(-20f, -17.7f), new Vector2(20f, -17.7f), new Vector2(60f, -17.7f) }, new[] { blackWater }, (r, e) => 0, 1f);
            // The underside of the roof, a long way up and quite black, a little day lost in it.
            float step = Period / Rows;
            const int n = 23;
            await Slices.Breath;
            Loft("Under The Leaves", Period, Rows, r =>
            {
                var p = new Vector2[n];
                for (int i = 0; i < n; i++) { float x = (i - 11f) * 7f; p[i] = new Vector2(x, 42f + 4f * Mathf.Sin(x * 0.17f + r * step / Period * Tunnel.TwoPi * 2f) + 6f * Hash(i, r + 260) - 0.004f * x * x); }
                return p;
            }, new[] { leaf[0], leaf[1] }, (r, e) => Hash(e, r + 270) > 0.75f ? 1 : 0, -1f);
            await Slices.Breath;
            for (int i = 0; i < 13; i++) Stilts(i);
            await Slices.Breath;
            for (int i = 0; i < 7; i++) RootArch(i);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Logs(i);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Threads(i);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Specks(i, 8, 0.34f, 1.1f, 0.8f);
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float x = (Hash(i, 282) * 2f - 1f) * 44f;
                Transform m = Part(transform, "Mist", Look.CloudCard(i), cloud, Vector3.zero, Vector3.zero, new Vector3(15f + 8f * Hash(i, 283), 3.4f + 2f * Hash(i, 284), 1f));
                soft.Add(new Soft { It = Stream(m, new Vector3(x, -16.4f + 2f * Hash(i, 285), Back + (i + 0.5f) * Span / 18f), default, 0.95f), R = m.GetComponent<MeshRenderer>(), Strength = 0.24f, Gas = true });
            }
        }

        /// <summary>A tree standing clear of the ground on its own roots, fungus burning cold up the side you see.</summary>
        void Stilts(int i)
        {
            float side = i % 2 * 2f - 1f, thick = 3.6f + 1.9f * Hash(i, 290), x = side * (31f + 18f * Hash(i, 291)), knee = 2f + 8f * Hash(i, 292);
            float inward = side > 0f ? Mathf.PI : 0f;
            Transform t = Node("Stilt Tree", Vector3.zero);
            Faces f = Bark();
            Vector3 At(float y) => new Vector3(x + 1.2f * Mathf.Sin(y * 0.08f + i) + side * 0.06f * y, y, 1.2f * Mathf.Sin(y * 0.06f + i * 2f));
            var p = new Vector3[9];
            var r = new float[9];
            for (int k = 0; k < 9; k++) { float y = knee - 3f + k * 6.4f; p[k] = At(y); r[k] = thick * (k == 0 ? 0.7f : 1.12f - 0.045f * k); }
            f.Limb(p, r, 16, 0.14f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Tunnel.TwoPi / 8f + 0.5f * Hash(i * 8 + k, 293), reach = thick * (2.3f + 0.7f * Hash(i * 8 + k, 294)), slim = 0.75f + 0.5f * Hash(i * 8 + k, 295);
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 c = At(knee);
                f.Limb(new[] { c + way * thick * 0.45f + Vector3.up * 5f, c + way * thick * 1f + Vector3.up * 1f, c + way * reach * 0.72f + Vector3.down * (knee + 8f) * 0.34f, new Vector3(c.x, -13f, c.z) + way * reach * 0.94f, new Vector3(c.x, -21f, c.z) + way * reach * 1.1f }, new[] { slim * 0.6f, slim * 1.25f, slim, slim * 0.9f, slim * 1.5f }, 8, 0.1f);
            }
            f.On(t, "Bark", bark);
            var top = new Sculpt();
            var gill = new Sculpt();
            var lines = new Sculpt();
            var at = new List<Vector3>();
            float Girth(float y) => thick * (1.12f - 0.045f * (y - knee + 3f) / 6.4f);
            Vector3 Skin(float y, float a, float proud) => At(y) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (Girth(y) * proud);
            float front = inward + (side > 0f ? 1f : -1f) * 0.7f;
            for (int k = 0; k < 6; k++)
            {
                // Brackets in tiers, a few close over one another and then bare bark.
                float y0 = knee + 1f + k * 5f + 2f * Hash(i * 9 + k, 296), a0 = front + 1.5f * (Hash(i * 9 + k, 297) - 0.5f);
                int tier = 2 + (int)(2.99f * Hash(i * 9 + k, 298));
                for (int j = 0; j < tier; j++)
                {
                    float y = y0 + j * (0.75f + 0.3f * Hash(k, i + j)), a = a0 + 0.34f * (Hash(k * 5 + j, i + 340) - 0.5f), s = (1.1f + 1.3f * Hash(i * 9 + k, 341)) * (1f - 0.16f * j);
                    Shelf(top, gill, Skin(y, a, 0.93f), Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f), s, i * 31 + k * 5 + j);
                }
                at.Add(Skin(y0 + 0.4f, a0, 1.2f) + new Vector3(0f, -0.3f, -0.6f));
            }
            // Threads of it running in the bark between them, dividing as they climb.
            for (int k = 0; k < 7; k++) Creep(lines, y => a => Skin(y, a, 1.12f), knee - 2f, knee + 12f + 16f * Hash(i * 7 + k, 342), front + (k - 3f) * 0.36f, i * 7 + k);
            Put(t, "Shelf Fungus", top, bracket); Put(t, "Living Edge", gill, glowing); Put(t, "Threads", lines, thread);
            Item it = Stand(t, (i + 0.2f + 0.5f * Hash(i, 299)) * Span / 13f);
            Lit(it, Part(t, "Cold Light", Cards(at, 6.5f), ray, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>(), 0.18f);
        }

        /// <summary>A bracket of fungus growing out of what stands behind it, way forward from its root: a thick half round, ribbed as it grew, only its newest edge alight.</summary>
        static void Shelf(Sculpt body, Sculpt edge, Vector3 root, Quaternion way, float size, int seed)
        {
            const int fan = 11;
            float[] out01 = { 0f, 0.42f, 0.47f, 0.76f, 0.81f, 1f }, high = { 0.34f, 0.27f, 0.21f, 0.15f, 0.09f, 0f };
            Vector3 P(int k, float r, float y)
            {
                float a = Mathf.Lerp(-1.65f, 1.65f, k / (float)fan), wave = 1f + 0.1f * Mathf.Sin(k * 1.9f + seed) + 0.07f * (Hash(k, seed + 350) - 0.5f);
                return root + way * (new Vector3(Mathf.Sin(a) * 1.15f * r * wave, y - 0.1f * r * r + 0.05f * r * Mathf.Sin(k * 2.3f + seed), Mathf.Cos(a) * 0.9f * r * wave) * size);
            }
            for (int k = 0; k < fan; k++)
            {
                for (int j = 0; j + 1 < out01.Length; j++) body.Sheet(P(k, out01[j], high[j]), P(k + 1, out01[j], high[j]), P(k + 1, out01[j + 1], high[j + 1]), P(k, out01[j + 1], high[j + 1]));
                body.Sheet(P(k, 0f, -0.22f), P(k + 1, 0f, -0.22f), P(k + 1, 0.9f, -0.09f), P(k, 0.9f, -0.09f));
                edge.Sheet(P(k, 0.9f, -0.09f), P(k + 1, 0.9f, -0.09f), P(k + 1, 1.005f, 0f), P(k, 1.005f, 0f));
            }
        }

        /// <summary>One glowing thread from low to high over a trunk's skin, with a branch or two.</summary>
        static void Creep(Sculpt s, System.Func<float, System.Func<float, Vector3>> skin, float low, float high, float angle, int seed)
        {
            const int n = 14;
            for (int branch = 0; branch < 3; branch++)
            {
                float from = branch == 0 ? 0f : 0.25f + 0.4f * Hash(seed, 360 + branch), lean = branch == 0 ? 0f : (branch == 1 ? 0.5f : -0.5f) * (0.6f + 0.6f * Hash(seed, 362 + branch));
                var p = new Vector3[n];
                var r = new float[n];
                for (int k = 0; k < n; k++)
                {
                    float u = Mathf.Lerp(from, branch == 0 ? 1f : from + 0.35f, k / (n - 1f)), a = angle + 0.16f * Mathf.Sin(u * 11f + seed) + 0.07f * Mathf.Sin(u * 29f + seed * 2f) + lean * (u - from);
                    p[k] = skin(Mathf.Lerp(low, high, u))(a);
                    r[k] = (branch == 0 ? 0.085f : 0.055f) * (1f - 0.8f * k / (n - 1f));
                }
                s.Tube(p, r, 4);
            }
        }

        /// <summary>A root as thick as a road that goes up out of the water, right over the way and down again, others wound about it.</summary>
        void RootArch(int i)
        {
            Transform t = Node("Root Arch", Vector3.zero);
            Faces f = Bark();
            float slant = 26f * (Hash(i, 300) - 0.5f), wide = 24f + 7f * Hash(i, 301), high = 21f + 8f * Hash(i, 302), big = 1.7f + 0.9f * Hash(i, 303);
            const int n = 23;
            Vector3 At(float u) { float a = Mathf.Lerp(218f, -38f, u) * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * wide, Mathf.Sin(a) * (Mathf.Sin(a) > 0f ? high : 34f), Mathf.Cos(a) * slant + 1.4f * Mathf.Sin(u * 13f + i)); }
            for (int strand = 0; strand < 3; strand++)
            {
                var p = new Vector3[n];
                var r = new float[n];
                for (int k = 0; k < n; k++)
                {
                    float u = k / (n - 1f), a = u * 9f + strand * 2.1f + i, off = strand == 0 ? 0f : big * 1.05f;
                    Vector3 c = At(u), o = ((Vector2)c).normalized;
                    p[k] = c + (o * Mathf.Cos(a) + Vector3.forward * Mathf.Sin(a)) * off + o * big * 0.6f;
                    r[k] = big * (strand == 0 ? 1f : 0.34f) * (1f + 0.7f * Mathf.Pow(Mathf.Abs(2f * u - 1f), 3f));
                }
                f.Limb(p, r, strand == 0 ? 12 : 7, 0.12f);
            }
            f.On(t, "Bark", bark);
            // Root hairs and moss hanging off the crown of it, never more than a man's height or two.
            var hang = new Sculpt();
            var beads = new Sculpt();
            for (int k = 0; k < 40; k++)
            {
                float u = 0.24f + 0.52f * Hash(i * 40 + k, 304), l = 0.7f + 2f * Hash(i * 40 + k, 305);
                Vector3 a = At(u) + new Vector3(0f, -big * 0.2f, (Hash(i * 40 + k, 306) - 0.5f) * big * 1.4f), b = a + Vector3.down * l;
                if (((Vector2)b).magnitude < 14.4f) continue;
                hang.Tube(new[] { a, b }, new[] { 0.12f, 0.02f }, 4);
                if (k % 4 == 0) beads.Lump(b, Vector3.one * 0.16f, Quaternion.identity, 0f, 6, 4);
            }
            Put(t, "Root Hair", hang, bark[3]); Put(t, "Dew", beads, glowing);
            Stand(t, (i + 0.5f) * Span / 7f);
        }

        /// <summary>A rotten log half sunk at the water's edge: brackets along its back, and their threads run out of it over the ground.</summary>
        void Logs(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * (20f + 7f * Hash(i, 310)), length = 11f + 7f * Hash(i, 311), thick = 1.3f + 0.7f * Hash(i, 312), yaw = 30f * (Hash(i, 313) - 0.5f), home = (i + 0.5f) * Span / 12f;
            Transform t = Node("Rotten Log", Vector3.zero);
            Vector3 At(float u)
            {
                Vector3 c = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, (u - 0.5f) * length);
                return new Vector3(x + c.x, Bed(x + c.x, home + c.z) + thick * 0.35f + 0.9f * u, c.z);
            }
            Faces f = Bark();
            var p = new Vector3[7];
            var r = new float[7];
            for (int k = 0; k < 7; k++) { float u = k / 6f; p[k] = At(u); r[k] = thick * (1.15f - 0.35f * u); }
            f.Limb(p, r, 12, 0.16f);
            // Snapped limbs still on it.
            for (int k = 0; k < 3; k++) { Vector3 c = At(0.25f + 0.25f * k); f.Limb(new[] { c, c + new Vector3(side * (1f + k * 0.4f), thick + 1.4f + Hash(i, 314 + k), 0.6f), c + new Vector3(side * (1.6f + k * 0.5f), thick + 2.6f + 1.6f * Hash(i, 314 + k), 1.5f) }, new[] { 0.5f, 0.34f, 0.16f }, 6, 0.14f); }
            f.On(t, "Bark", bark);
            var top = new Sculpt();
            var gill = new Sculpt();
            var lines = new Sculpt();
            var at = new List<Vector3>();
            for (int k = 0; k < 9; k++)
            {
                float u = 0.06f + 0.1f * k + 0.04f * Hash(i * 9 + k, 317), s = 0.8f + 0.9f * Hash(i * 9 + k, 318);
                Vector3 c = At(u);
                // Out of the flank that looks on the lane.
                Shelf(top, gill, c + new Vector3(-side * thick * (0.92f - 0.3f * u), 0.2f + 0.7f * Hash(i * 9 + k, 319), 0f), Quaternion.Euler(0f, -side * 90f + 30f * (Hash(k, i) - 0.5f), 0f), s, i * 17 + k);
                if (k % 3 == 1) at.Add(c + new Vector3(-side * (thick + 0.6f), 0.2f, -0.5f));
            }
            for (int k = 0; k < 11; k++)
            {
                Vector3 c = At(0.05f + 0.085f * k);
                float reach = 3f + 4.5f * Hash(i * 11 + k, 324), turn = (Hash(i * 11 + k, 325) - 0.5f) * 1.6f;
                for (int branch = 0; branch < 2; branch++)
                {
                    const int n = 10;
                    var q = new Vector3[n];
                    var w = new float[n];
                    for (int j = 0; j < n; j++)
                    {
                        float u = j / (n - 1f), go = reach * u, gx = c.x - side * go * Mathf.Cos(turn), gz = c.z + go * Mathf.Sin(turn) + 0.5f * Mathf.Sin(u * 9f + k) + branch * 1.6f * u * u;
                        // It stops where the water begins.
                        q[j] = new Vector3(gx, Mathf.Max(Bed(gx, home + gz) + 0.16f, -17.62f), gz); w[j] = (branch == 0 ? 0.09f : 0.06f) * (1f - 0.75f * u);
                    }
                    lines.Tube(q, w, 4);
                }
            }
            Put(t, "Shelf Fungus", top, bracket); Put(t, "Living Edge", gill, glowing); Put(t, "Threads", lines, thread);
            Item it = Stand(t, home);
            Lit(it, Part(t, "Cold Light", Cards(at, 5f), ray, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>(), 0.2f);
            Lit(it, Glow(t, new Vector3(x - side * 4f, -17.3f, 0f), new Vector2(9f, length), new Vector3(90f, 0f, 0f)), 0.2f);
        }

        /// <summary>Climbers let down from the roof to the water, well out from the way, beaded with light.</summary>
        void Threads(int i)
        {
            Transform t = Node("Climbers", Vector3.zero);
            var line = new Sculpt();
            var beads = new Sculpt();
            for (int k = 0; k < 7; k++)
            {
                float x = (k % 2 * 2f - 1f) * (16f + 22f * Hash(i * 7 + k, 320)), z = 18f * (Hash(i * 7 + k, 321) - 0.5f), end = -15f + 26f * Hash(i * 7 + k, 322), sag = 1.5f * (Hash(i * 7 + k, 323) - 0.5f);
                line.Tube(new[] { new Vector3(x, 46f, z), new Vector3(x + sag, 24f, z), new Vector3(x - sag, 8f + end * 0.3f, z), new Vector3(x, end, z) }, new[] { 0.24f, 0.18f, 0.15f, 0.05f }, 5);
                for (int j = 0; j < 4; j++) beads.Lump(new Vector3(x, end + j * 1.9f, z), new Vector3(0.14f, 0.3f, 0.14f), Quaternion.identity, 0f, 6, 4);
            }
            Put(t, "Climbers", line, bark[0]); Put(t, "Beads", beads, glowing);
            Stand(t, (i + 0.1f) * Span / 10f);
        }

        /// <summary>The Heart: the oldest bole, open from the root to the height of a tower and shining inside, its roots walking out over the water.</summary>
        Transform Heart()
        {
            Transform end = Node("The Heart", Vector3.zero);
            var tones = new Material[FarTones];
            for (int i = 0; i < FarTones; i++) { float u = i / (FarTones - 1f); tones[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.35f + 0.5f * u), Color.Lerp(t.Rock, t.Accent, 0.6f), u * u * 0.8f)); }
            // The opening: arch within arch, brightest at the bottom of the hollow.
            const int side = 26;
            Vector3 Rim(float size, int i, float z)
            {
                float u = i / (float)side * 2f - 1f, x = Mathf.Sign(u) * Mathf.Sin(Mathf.Abs(u) * Mathf.PI * 0.5f), fold = 1f + 0.05f * Mathf.Sin(i * 1.7f);
                return new Vector3(x * 21f * size * fold * (1f - 0.25f * (1f - Mathf.Abs(u))), -24f + 62f * size * (1f - Mathf.Pow(Mathf.Abs(u), 2.4f)) * fold, z);
            }
            float[] sizes = { 1f, 0.84f, 0.68f, 0.52f, 0.36f, 0.2f };
            for (int s = 0; s < sizes.Length; s++)
            {
                float u = s / (sizes.Length - 1f);
                Material m = Distant(t => Color.Lerp(Color.Lerp(t.Fog, t.Accent, 0.16f), Color.Lerp(t.Accent, Color.white, 0.35f) * 1.2f, u * u));
                var k = new MeshKit();
                for (int i = 0; i < side; i++) k.Tri(new Vector3(0f, -24f, 6f - s * 0.4f), Rim(sizes[s], i, 6f - s * 0.4f), Rim(sizes[s], i + 1, 6f - s * 0.4f), Vector3.back);
                MeshKit.Child(end, "Hollow", k.Build("hollow"), m, Vector3.zero, Vector3.zero);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // Each half is lit along the edge that looks into the hollow.
                float way = s;
                var f = new Faces(FarTones, n => Mathf.Clamp((int)((0.16f + 0.75f * Mathf.Max(0f, -way * n.x * 0.85f - n.z * 0.25f)) * FarTones), 0, FarTones - 1));
                for (int k = 0; k < 7; k++)
                {
                    // Trunk in columns of bark, each running down into a root.
                    float x = 19f + k * 5.2f, z = -1f - 7f * Mathf.Sin(k / 6f * Mathf.PI * 0.6f) + k * 1.4f, thick = 4.4f + 0.7f * Hash(k, 330), reach = x + 12f + k * 7f;
                    f.Limb(new[] { new Vector3(s * reach, -27f, z - 16f), new Vector3(s * (x + 6f + k * 3f), -19f + k, z - 9f), new Vector3(s * (x + 1f), -6f + 2f * k, z - 3f), new Vector3(s * (x - 1f), 14f, z), new Vector3(s * (x - 4f - 0.9f * k), 34f, z), new Vector3(s * (x * 0.42f + k * 3f), 52f, z + 2f), new Vector3(s * (x * 0.5f + k * 3f), 96f, z + 6f) }, new[] { thick * 0.5f, thick * 0.75f, thick, thick * 1.05f, thick * 1.05f, thick * 1.2f, thick * 1.5f }, 11, 0.13f);
                }
                for (int k = 0; k < 6; k++)
                {
                    float x = 44f + k * 13f, h = 6f + 14f * Hash(k, 331 + s);
                    const int bends = 13;
                    var p = new Vector3[bends];
                    var r = new float[bends];
                    for (int j = 0; j < bends; j++) { float u = j / (bends - 1f), up = Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)); p[j] = new Vector3(s * (x - 16f + 40f * u), -28f + (h + 28f) * Mathf.Pow(up, 0.8f), -22f + k + 14f * u); r[j] = 1.7f + 0.9f * up; }
                    f.Limb(p, r, 10, 0.1f);
                }
                f.On(end, "Bole", tones);
            }
            var shelf = new Sculpt();
            for (int k = 0; k < 34; k++)
            {
                float y = -16f + k * 1.7f, s = k % 2 * 2f - 1f, x = 21f * Mathf.Pow(Mathf.Clamp01(1f - (y + 24f) / 62f), 0.42f), size = 1.6f + 2.2f * Hash(k, 332);
                shelf.Lump(new Vector3(s * x, y, 0f), new Vector3(size * 1.3f, size * 0.22f, 2f), Quaternion.identity, 0.08f, 12, 4);
            }
            Put(end, "Far Shelves", shelf, Distant(t => Color.Lerp(t.Accent, Color.white, 0.3f) * 1.3f));
            var water = new MeshKit();
            for (int k = 0; k < 9; k++) { float y = -25f - k * 1.3f, w = 15f - k * 0.7f + 4f * Hash(k, 333); water.Quad(new Vector3(-w, y, -20f), new Vector3(w, y, -20f), new Vector3(w * 0.96f, y + 0.6f, -20f), new Vector3(-w * 0.96f, y + 0.6f, -20f), Vector3.back); }
            MeshKit.Child(end, "Light On The Water", water.Build("glints"), Distant(t => t.Accent * 0.8f), Vector3.zero, Vector3.zero);
            heartLight = Glow(end, new Vector3(0f, 0f, -12f), new Vector2(92f, 104f));
            heartMist = Glow(end, new Vector3(0f, -24f, -24f), new Vector2(220f, 40f));
            return end;
        }

        // ---------------------------------------------------------------- the torn hull

        async void TornHull()
        {
            Transform g = Node("Torn Hull", Vector3.zero);
            // Earth and charred roots thrown up round a drum of her hull, open at both ends.
            await Slices.Breath;
            Mesh[] m = Bore((a, u) => 16.4f, a => 95f, -9f, 13f, 48, 6f, 3, (a, r, face) => face == 0 ? 2 : r < 24f ? 1 : 0);
            Material[] with = { bark[0], bark[1], hullSkin };
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (m[i] != null) MeshKit.Child(g, "Wreckage", m[i], with[i], Vector3.zero, Vector3.zero);
            var skin = new Sculpt();
            var frame = new Sculpt();
            var hot = new Sculpt();
            const int parts = 26;
            Vector3 P(float r, float a, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            for (int k = 0; k < parts; k++)
            {
                await Slices.Breath;
                float a0 = k * Tunnel.TwoPi / parts, a1 = (k + 0.94f) * Tunnel.TwoPi / parts, torn = -17f - 9f * Hash(k, 340), flare = 1.5f + 7f * Hash(k, 341) * Hash(k, 342), mid = (a0 + a1) * 0.5f;
                // Plating run on past the last frame, each strake torn off at its own length and curled back.
                Vector3 a = P(17f, a0, -8f), b = P(17f, a1, -8f), c = P(17.4f + flare * 0.4f, a1, torn * 0.6f - 4f), d = P(17.4f + flare * 0.4f, a0, torn * 0.6f - 4f), e = P(18f + flare, a1 - 0.03f, torn), f = P(18.6f + flare * 1.2f, a0 + 0.05f, torn + 2.5f);
                skin.Sheet(a, b, c, d).Sheet(d, c, e, f);
                hot.Beam(e, f, 0.16f);
                frame.Beam(P(16.2f, mid, -10f), P(16.2f, mid, 13f), 0.6f);
            }
            await Slices.Breath;
            for (int k = 0; k < 4; k++)
                for (int j = 0; j < 40; j++) { float a = j * Tunnel.TwoPi / 40f, b = (j + 1.02f) * Tunnel.TwoPi / 40f, z = -9f + k * 7f; frame.Face(P(14.9f, a, z), P(14.9f, b, z), P(16.6f, b, z), P(16.6f, a, z), Vector3.back).Face(P(14.9f, a, z), P(14.9f, b, z), P(14.9f, b, z + 0.8f), P(14.9f, a, z + 0.8f), -P(1f, (a + b) * 0.5f, 0f)); }
            await Slices.Breath;
            for (int k = 0; k < 9; k++) { float a = k * 0.72f + 0.2f; frame.Tube(new[] { P(16f, a, -9f), P(15.6f, a + 0.06f, -15f), P(17f, a + 0.16f, -20f - 3f * Hash(k, 343)) }, new[] { 0.3f, 0.3f, 0.22f }, 7); }
            Put(g, "Strakes", skin, hullSkin); Put(g, "Frames", frame, hullFrame); Put(g, "Hot Edges", hot, ember);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Burn

        async void Burn()
        {
            Palette();
            await Slices.Breath;
            for (int i = 0; i < 4; i++) { float dark = 0.12f + 0.07f * i; bark[i] = Solid(t => Color.Lerp(t.Background, t.Rock, 0.5f + 0.16f * dark) * (0.4f + dark), 0.08f, Surface.Rock, 7f); }
            ash = Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.39f, 0.38f), 0.5f) * 0.46f, 0.08f, Surface.Rock, 13f);
            ember = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.3f, 0.06f), 0.5f) * 1.5f);
            hullSkin = Solid(t => Color.Lerp(t.Rock, new Color(0.33f, 0.36f, 0.4f), 0.5f) * 0.5f, 0.1f, Surface.Plate, 7f);
            hullFrame = Solid(t => Color.Lerp(t.Background, t.Rock, 0.5f) * 0.55f, 0.08f, Surface.Plate, 3f);
            Ground("Ash", new[] { ash, bark[1] }, (y, x) => y < -18.2f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Snag(i);
            await Slices.Breath;
            for (int i = 0; i < 9; i++) HullFrame(i);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Windfall(i);
            await Slices.Breath;
            for (int i = 0; i < 20; i++) Embers(i);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Specks(i, 8, 0.26f, 4.6f, 1.2f);
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                // Smoke lying among the trunks.
                float side = i % 2 * 2f - 1f;
                Transform m = Part(transform, "Smoke", Look.CloudCard(i), cloud, Vector3.zero, Vector3.zero, new Vector3(16f + 10f * Hash(i, 350), 9f + 6f * Hash(i, 351), 1f));
                soft.Add(new Soft { It = Stream(m, new Vector3(side * (24f + 22f * Hash(i, 352)), -10f + 24f * Hash(i, 353), Back + (i + 0.5f) * Span / 16f), default, 0.92f), R = m.GetComponent<MeshRenderer>(), Strength = 0.3f, Gas = true });
            }
        }

        /// <summary>What is left of a tree: a black stem broken off short, cracks in it still burning, a few stubs of limbs.</summary>
        void Snag(int i)
        {
            float side = i % 2 * 2f - 1f, thick = 2.4f + 2.2f * Hash(i, 360), x = side * (23f + 26f * Hash(i, 361)), top = 4f + 40f * Hash(i, 362), lean = side * (0.02f + 0.16f * Hash(i, 363));
            Transform t = Node("Snag", Vector3.zero);
            Faces f = Bark(false);
            Vector3 At(float y) => new Vector3(x + lean * (y + 20f) + 0.7f * Mathf.Sin(y * 0.11f + i), y, 1f * Mathf.Sin(y * 0.09f + i * 2f));
            const int n = 9;
            var p = new Vector3[n];
            var r = new float[n];
            for (int k = 0; k < n; k++) { float y = Mathf.Lerp(-23f, top, k / (n - 1f)); p[k] = At(y); r[k] = thick * (1f + 0.7f * Mathf.Exp(-(y + 21f) / 5f)) * (1f - 0.35f * k / (n - 1f)); }
            f.Limb(p, r, 13, 0.2f);
            float end = thick * 0.65f;
            for (int k = 0; k < 9; k++)
            {
                float a = k * Tunnel.TwoPi / 9f, l = 1.5f + 5f * Hash(i * 9 + k, 364);
                Vector3 o = At(top) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * end * 0.7f;
                f.Limb(new[] { o + Vector3.down * 1.5f, o + Vector3.up * l * 0.5f, o * 1f + Vector3.up * l + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.4f }, new[] { end * 0.4f, end * 0.28f, 0.04f }, 5, 0.1f);
            }
            for (int k = 0; k < 4 && top > 10f; k++)
            {
                float y = Mathf.Lerp(0f, top - 3f, (k + Hash(i * 4 + k, 365)) / 4f), a = (side > 0f ? 0f : Mathf.PI) + 2.2f * (Hash(i * 4 + k, 366) - 0.5f), l = 4f + 9f * Hash(i * 4 + k, 367);
                Vector3 b = At(y), w = new Vector3(Mathf.Cos(a), 0.4f, Mathf.Sin(a));
                f.Limb(new[] { b, b + w * l * 0.5f, b + w * l + Vector3.up * l * 0.12f }, new[] { thick * 0.3f, thick * 0.19f, 0.05f }, 7, 0.16f);
            }
            f.On(t, "Charred Bark", bark);
            // Fire that went inside: thin seams up the grain, on the side you see.
            var seam = new Sculpt();
            float inward = side > 0f ? Mathf.PI : 0f;
            for (int k = 0; k < 5; k++)
            {
                float a = inward + (side > 0f ? 1f : -1f) * (0.1f + 1.3f * Hash(i * 5 + k, 368)), y = -17f + (Mathf.Min(top, 18f) + 14f) * Hash(i * 5 + k, 369) * 0.8f;
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var q = new Vector3[5];
                for (int j = 0; j < 5; j++) { float up = y + j * 1.1f; q[j] = At(up) + o * (thick * (1f + 0.7f * Mathf.Exp(-(up + 21f) / 5f)) * (1f - 0.35f * (up + 23f) / (top + 23f)) * 1.06f) + new Vector3(0.24f * Mathf.Sin(j * 2.3f + k), 0f, 0.24f * Mathf.Cos(j * 1.7f)); }
                seam.Tube(q, new[] { 0f, 0.09f, 0.14f, 0.08f, 0f }, 4);
            }
            Put(t, "Burning Seams", seam, ember);
            Item it = Stand(t, (i + 0.15f + 0.6f * Hash(i, 370)) * Span / 16f);
            Lit(it, Glow(t, At(-14f) + new Vector3(-side * thick * 1.2f, 0f, -thick), new Vector2(15f, 14f)), 0.26f);
        }

        /// <summary>One of her frames standing out of the ash where the hull was dragged through, a strake or two still on it.</summary>
        void HullFrame(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * (20f + 5f * Hash(i, 380)), tall = 16f + 14f * Hash(i, 381);
            Transform t = Node("Hull Frame", Vector3.zero), d = Joint(t, new Vector3(x, -20f, 0f));
            d.localRotation = Quaternion.Euler(16f * (Hash(i, 382) - 0.5f), side * (8f + 14f * Hash(i, 383)), -side * 7f * Hash(i, 384));
            var rib = new Sculpt();
            var plate = new Sculpt();
            const int n = 9;
            // It curves out from the lane and leans back in only at the head.
            Vector3 At(float u, float z) => new Vector3(side * (9f * Mathf.Sin(u * 2.5f)), tall * u, z);
            for (int k = 0; k < 4; k++)
            {
                float z = k * 3.4f - 5f, cut = k == 0 ? 1f : 0.45f + 0.5f * Hash(i * 4 + k, 385);
                for (int j = 0; j < n; j++)
                {
                    float u = j / (float)n * cut, v = (j + 1f) / n * cut;
                    rib.Beam(At(u, z), At(v, z), 0.75f).Beam(At(u, z) + Vector3.right * side * 1.5f, At(v, z) + Vector3.right * side * 1.5f, 0.5f);
                    if (j % 2 == 0) rib.Beam(At(u, z), At(v, z) + Vector3.right * side * 1.5f, 0.3f);
                    if (k < 3 && Hash(i * 40 + k * 9 + j, 386) > 0.42f) plate.Sheet(At(u, z) + Vector3.right * side * 1.8f, At(v, z) + Vector3.right * side * 1.8f, At(v, z + 3.3f) + Vector3.right * side * 1.8f, At(u, z + 3.3f) + Vector3.right * side * (1.8f + 1.6f * Hash(j, k + 387)));
                }
            }
            for (int j = 1; j < 4; j++) rib.Tube(new[] { At(j * 0.13f, -6f) + Vector3.right * side * 0.9f, At(j * 0.13f, 6f) + Vector3.right * side * 0.9f, At(j * 0.13f, 8.5f) + new Vector3(side * 0.4f, -1.6f, 0f) }, new[] { 0.22f, 0.22f, 0.12f }, 7);
            Put(d, "Ribs", rib, hullFrame); Put(d, "Strakes", plate, hullSkin);
            Stand(t, (i + 0.5f) * Span / 9f);
        }

        /// <summary>A burnt trunk that came down and lodged across two others, high over the way.</summary>
        void Windfall(int i)
        {
            float slope = (i % 2 * 2f - 1f) * (0.12f + 0.24f * Hash(i, 390)), y = 24f + 9f * Hash(i, 391), slant = 0.7f * (Hash(i, 392) - 0.5f), big = 2f + 1.1f * Hash(i, 393);
            Transform t = Node("Windfall", Vector3.zero);
            Faces f = Bark(false);
            const int n = 13;
            var p = new Vector3[n];
            var r = new float[n];
            for (int k = 0; k < n; k++) { float x = Mathf.Lerp(-52f, 52f, k / (n - 1f)); p[k] = new Vector3(x, y + slope * x + 0.5f * Mathf.Sin(k * 1.3f + i), slant * x); r[k] = big * (1.25f - 0.6f * k / (n - 1f)); }
            f.Limb(p, r, 12, 0.18f);
            for (int k = 0; k < 9; k++)
            {
                Vector3 b = Vector3.Lerp(p[1], p[n - 2], (k + Hash(k, i + 394)) / 9f), w = new Vector3(Hash(k, i + 395) - 0.5f, 0.7f, (k % 2 * 2f - 1f) * 0.8f);
                f.Limb(new[] { b, b + w * 3f, b + w * (5f + 3f * Hash(k, i + 396)) }, new[] { 0.55f, 0.32f, 0.04f }, 6, 0.1f);
            }
            f.On(t, "Charred Log", bark);
            Stand(t, (i + 0.7f) * Span / 5f);
        }

        /// <summary>A bed of embers in the ash: lumps black outside and red between, and their light on the smoke.</summary>
        void Embers(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * (15f + 20f * Hash(i, 400)), y = Bed(x, (i + 0.5f) * Span / 20f) - 0.4f;
            Transform t = Node("Embers", Vector3.zero);
            var coal = new Sculpt();
            var hot = new Sculpt();
            for (int k = 0; k < 18; k++)
            {
                float a = k * 2.399f, r = 0.75f * Mathf.Sqrt(k), s = 0.3f + 0.7f * Hash(i * 18 + k, 401);
                var c = new Vector3(x + Mathf.Cos(a) * r, y + 0.3f, Mathf.Sin(a) * r * 1.6f);
                coal.Lump(c, new Vector3(s, s * 0.6f, s * 1.2f), Quaternion.Euler(0f, 360f * Hash(k, 402), 0f), 0.24f, 7, 5);
                if (k % 3 == 0) hot.Lump(c + new Vector3(0.4f, -0.1f, -0.3f), new Vector3(s * 0.7f, s * 0.36f, s * 0.7f), Quaternion.identity, 0.24f, 7, 4);
            }
            Put(t, "Coals", coal, bark[0]); Put(t, "Embers", hot, ember);
            Item it = Stand(t, (i + 0.5f) * Span / 20f);
            Lit(it, Glow(t, new Vector3(x, y + 1.6f, -1.5f), new Vector2(14f, 7f)), 0.34f);
            Lit(it, Glow(t, new Vector3(x, y + 0.9f, 0f), new Vector2(13f, 16f), new Vector3(90f, 0f, 0f)), 0.3f);
        }

        /// <summary>The wreck: a warship down across the trees with her back broken, frames bare amidships and the fire showing through them.</summary>
        Transform FallenShip()
        {
            Transform end = Node("The Fallen Ship", Vector3.zero);
            var tones = new Material[FarTones];
            for (int i = 0; i < FarTones; i++) { float u = i / (FarTones - 1f); tones[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.4f + 0.3f * u), Color.Lerp(t.Rock, t.Accent, 0.65f), u * u * 0.85f)); }
            Material fire = Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.7f, 0.3f), 0.4f) * 1.35f), dull = Distant(t => t.Accent * 0.62f), black = Distant(t => t.Background * 0.8f);
            // Her two halves, each a hull with a keel, a turtle deck, and stepped works along the back.
            void Half(Transform on, float length, float s, bool bow)
            {
                var hull = new Sculpt();
                var at = new Vector3[8];
                var r = new float[8];
                for (int k = 0; k < 8; k++) { float u = k / 7f; at[k] = new Vector3(s * length * u, bow ? 3f * u * u : 0f, 0f); r[k] = 13f * (bow ? Mathf.Sqrt(Mathf.Max(0.004f, 1f - u * u)) : 1f - 0.18f * u); }
                hull.Tube(at, r, 14, 0.72f);
                for (int k = 0; k < 6; k++) { float u = 0.1f + k * 0.13f, h = 11f - 1.5f * k; hull.Box(new Vector3(s * length * u, h * 0.5f + 5f, -2f), new Vector3(length * 0.12f, h, 9f - k)).Box(new Vector3(s * length * u, h + 6f, -2f), new Vector3(length * 0.07f, 3f, 5f)); }
                for (int k = 0; k < 5; k++) hull.Beam(new Vector3(s * length * (0.14f + 0.12f * k), 12f, -2f), new Vector3(s * length * (0.17f + 0.12f * k), 21f + 7f * Hash(k, 410), -2f), 0.7f);
                for (int k = 0; k < 9; k++) hull.Box(new Vector3(s * length * (k + 0.5f) / 9.5f, -1f, -9.4f * (bow ? Mathf.Sqrt(Mathf.Max(0.05f, 1f - k * k / 90f)) : 1f)), new Vector3(length * 0.085f, 5f, 1f));
                if (!bow) for (int k = 0; k < 3; k++) hull.Lathe(new[] { new Vector2(3f, -2f), new Vector2(3.6f, 2f), new Vector2(4.6f, 7f), new Vector2(3.8f, 7f), new Vector2(2.4f, 3f) }, 14, new Vector3(s * length, 5.6f - k * 5.4f, -3f), Quaternion.Euler(0f, 0f, -s * 90f));
                Modelled.Relief(on, "Hull", hull.Done("wreck"), tones, new Vector3(-s * 0.5f, 0.35f, -0.35f), 0.12f);
                var ports = new Sculpt();
                for (int k = 0; k < 26; k++) if (Hash(k, 411 + (bow ? 1 : 0)) > 0.45f) ports.Box(new Vector3(s * length * (0.04f + 0.03f * k), 3.4f - 3.6f * (k % 2), -10.6f), new Vector3(1.4f, 0.6f, 0.4f));
                Put(on, "Fire Behind Ports", ports, dull);
            }
            Transform stern = Joint(end, new Vector3(-13f, 4f, 0f)), prow = Joint(end, new Vector3(15f, 1f, -4f));
            stern.localRotation = Quaternion.Euler(6f, 0f, -17f);
            prow.localRotation = Quaternion.Euler(-5f, 0f, -21f);
            Half(stern, 60f, -1f, false);
            Half(prow, 54f, 1f, true);
            // Between them the bare frames, and the fire they stand in front of.
            var core = new MeshKit();
            for (int k = 0; k < 4; k++) { float w = 15f - 3.2f * k, h = 11.5f - 2.4f * k; for (int j = 0; j < 18; j++) { float a = j * Tunnel.TwoPi / 18f, b = (j + 1f) * Tunnel.TwoPi / 18f, ra = 1f + 0.22f * Mathf.Sin(j * 2.7f + k), rb = 1f + 0.22f * Mathf.Sin((j + 1f) % 18f * 2.7f + k); if (k == 0) core.Tri(new Vector3(0f, 1f, 2f), new Vector3(Mathf.Cos(a) * w * ra, 1f + Mathf.Sin(a) * h * ra, 2f), new Vector3(Mathf.Cos(b) * w * rb, 1f + Mathf.Sin(b) * h * rb, 2f), Vector3.back); } }
            MeshKit.Child(end, "Fire Within", core.Build("fire within"), dull, Vector3.zero, Vector3.zero);
            var heart = new Sculpt();
            for (int k = 0; k < 16; k++) heart.Lump(new Vector3(15f * (Hash(k, 412) - 0.5f), -5f + 9f * Hash(k, 413), 1f - 0.05f * k), new Vector3(1f + 1.8f * Hash(k, 414), 0.7f + 1.1f * Hash(k, 415), 0.3f), Quaternion.Euler(0f, 0f, 60f * Hash(k, 416)), 0.3f, 8, 5);
            Put(end, "Fire Within", heart, fire);
            var bones = new Sculpt();
            for (int k = -4; k <= 4; k++)
            {
                float x = k * 4.2f, tilt = 0.24f * k;
                for (int j = 0; j < 14; j++)
                {
                    float a = (20f + j * 21f) * Mathf.Deg2Rad, b = (20f + (j + 1f) * 21f) * Mathf.Deg2Rad;
                    if (k % 3 == 0 && j < 4) continue;      // some are gone at the head
                    bones.Beam(new Vector3(x + tilt * Mathf.Sin(a) * 6f, 1f + Mathf.Sin(a + 1.2f) * 12.4f, -1f - 2f * Mathf.Cos(a + 1.2f)), new Vector3(x + tilt * Mathf.Sin(b) * 6f, 1f + Mathf.Sin(b + 1.2f) * 12.4f, -1f - 2f * Mathf.Cos(b + 1.2f)), 0.8f);
                }
            }
            for (int k = 0; k < 4; k++) bones.Beam(new Vector3(-18f, -7f + 5.4f * k, -3.4f), new Vector3(18f, -9f + 5.4f * k + 2f * Hash(k, 417), -3.4f), 0.5f);
            // Trunks standing before her and behind, and the rise she lies on.
            for (int k = 0; k < 26; k++)
            {
                float x = (k - 12.5f) * 9f + 5f * Hash(k, 418), h = 10f + 44f * Hash(k, 419) * Hash(k, 420), w = 1.2f + 1.6f * Hash(k, 421), lean = 5f * (Hash(k, 422) - 0.5f);
                if (Mathf.Abs(x) < 17f) h *= 0.3f;
                bones.Tube(new[] { new Vector3(x, -34f, -20f), new Vector3(x + lean * 0.4f, -20f + h * 0.4f, -20f), new Vector3(x + lean, -20f + h, -20f), new Vector3(x + lean * 1.1f, -17f + h, -20f) }, new[] { w * 1.5f, w, w * 0.7f, 0f }, 6);
                bones.Beam(new Vector3(x + lean * 0.6f, -20f + h * 0.6f, -20f), new Vector3(x + lean * 0.6f + (k % 2 * 2f - 1f) * 5f, -16f + h * 0.7f, -20f), 0.7f);
            }
            bones.Lump(new Vector3(-10f, -36f, -14f), new Vector3(120f, 19f, 8f), Quaternion.identity, 0.12f, 30, 9);
            Put(end, "Bones And Trunks", bones, black);
            for (int i = 0; i < smoke.Length; i++) smoke[i] = Part(end, "Smoke", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, i * 40f), Vector3.one).GetComponent<MeshRenderer>();
            wreckFire = Glow(end, new Vector3(0f, 0f, -13f), new Vector2(78f, 60f));
            wreckSky = Glow(end, new Vector3(0f, 2f, 14f), new Vector2(260f, 120f));
            return end;
        }
    }
}
