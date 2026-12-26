using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 50's three districts (RSG-T253): the storms it flies through one after another. The Meeting is where all four pull
    /// at the mast. Through a wall of ice is the winter's own front, a shelf that breaks off into the cloud in the hail, under a
    /// wave that froze as it broke. Past burning rock is the last of them: a sea of ash alight from under, and whirls of fire.
    /// </summary>
    public sealed partial class StormSea
    {
        District[] Course() => Settle(
            new District
            {
                Name = "The Meeting", From = 0f,
                Build = Meeting, Mark = () => { Mast(); return now.End; }
            },
            new District
            {
                Name = "The Ice Shelf", From = 0.3f,
                Look = t =>
                {
                    t.Rock = new Color(0.5f, 0.62f, 0.72f); t.Accent = new Color(0.74f, 0.93f, 1f);
                    t.Fog = new Color(0.24f, 0.34f, 0.44f); t.Background = new Color(0.085f, 0.13f, 0.21f);
                    t.FogStart = 42f; t.FogEnd = 190f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.26f, Size = 44f, Tint = 0.15f, Pale = 0.3f, From = 190f, To = 345f },
                Gate = IceWall, Build = Shelf, Mark = FrozenWave
            },
            new District
            {
                Name = "The Burning Front", From = 0.62f,
                Look = t =>
                {
                    t.Rock = new Color(0.38f, 0.29f, 0.29f); t.Accent = new Color(1f, 0.46f, 0.14f);
                    t.Fog = new Color(0.22f, 0.075f, 0.06f); t.Background = new Color(0.055f, 0.022f, 0.035f);
                    t.FogStart = 44f; t.FogEnd = 200f;
                },
                Air = new Surrounds.Place { Banks = 28, Thick = 0.3f, Size = 46f, Tint = 0.35f, From = 190f, To = 350f },
                Gate = BurningRock, Build = Fires, Mark = GreatWhirl
            });

        /// <summary>A tower of ice off the shelf's edge: it goes as you come up to it, straight down through the cloud.</summary>
        sealed class Calf { public Item It; public Transform T; public Vector3 At; public float Gone = -1f, Seed; public MeshRenderer[] Burst; }
        /// <summary>Fire turning on itself: soft clouds of it carried up and round a funnel, and what it has picked up going round outside.</summary>
        sealed class Whirl { public Item It; public Swarm Fire, Ash; public MeshRenderer Foot; public float High, Thin, Wide, Rate, Seed; }
        /// <summary>Many soft cards in one mesh, set out afresh each frame.</summary>
        sealed class Swarm { public Mesh Mesh; public MeshRenderer R; public Vector3[] Card, V; public Color[] C; public int Count, First; }
        /// <summary>Hail or cinders, going up or down past the sides of the lane and never across it.</summary>
        sealed class Fall { public Item It; public float Rate, Seed; }

        readonly List<Calf> calves = new List<Calf>();
        readonly List<Whirl> whirls = new List<Whirl>();
        readonly List<Fall> falls = new List<Fall>();
        Material deepIce, midIce, paleIce, snow, basalt, ash, melt;
        MeshRenderer cold, furnace, underlight;

        float First => now.Run == null ? 1f : Sight(now.Run[0]);

        // ---------------------------------------------------------------- shared by the two

        MeshRenderer Gleam(Transform on, string name, Vector3 at, float wide, float high)
            => Part(on, name, Look.HaloCard, ray, at, Vector3.zero, new Vector3(wide, high, 1f)).GetComponent<MeshRenderer>();

        /// <summary>A solid model for the horizon, its faces sorted into tones by how they stand to the light.</summary>
        static void Shaded(Transform on, string name, Mesh m, Material[] tone, Vector3 light, float add = 0f)
        {
            Vector3[] v = m.vertices;
            int[] t = m.triangles;
            var kit = new MeshKit[tone.Length];
            light.Normalize();
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], n = Vector3.Cross(b - a, c - a).normalized;
                if (n.z > 0.25f) continue;       // it looks away
                int at = Mathf.Clamp((int)((0.38f + 0.62f * Vector3.Dot(n, light) + add) * tone.Length), 0, tone.Length - 1);
                (kit[at] ??= new MeshKit()).Tri(a, b, c, n);
            }
            for (int i = 0; i < kit.Length; i++) if (kit[i] != null) MeshKit.Child(on, name, kit[i].Build(name), tone[i], Vector3.zero, Vector3.zero);
        }

        /// <summary>Another district's sea of cloud. It lies still: only the first one swells.</summary>
        void Lower(Material m, float drift, System.Func<float, float, float> high)
        {
            Length sea = now.Sea;
            Vector3[] still = now.Still;
            Floor(150f, 56, 40, m, drift, high);
            now.Sea = sea;
            now.Still = still;
        }

        /// <summary>Cloud heaped over a landmark's feet, so that it stands in the weather and not on an edge.</summary>
        void Feet(Transform on, int seed, float y, float z, float light)
        {
            var feet = new Puffs();
            for (int k = 0; k < 15; k++)
                feet.Add(-110f + 16f * (k * 7 % 15), y + 5f * Hash(k, seed), 20f, 9f + 4f * Hash(k, seed + 1), 16f * (Hash(k, seed + 2) - 0.5f), k % 3 == 0 ? 2 : 1, 0f, light, 0.95f);
            Card(null, feet.On(on, "Foot", cloud, z).transform, 0.95f, 4);
            now.Cards[now.Cards.Count - 1].Gain = 1.9f;
        }

        void Elsewhere(float dt)
        {
            Theme winter = now.Run[1].Seen, fire = now.Run[2].Seen;
            foreach (Calf c in calves)
            {
                float z = c.It.Pos.z;
                if (z > 116f) c.Gone = -1f;
                else if (c.Gone < 0f && z < 66f - 22f * c.Seed) c.Gone = 0f;
                if (c.Gone >= 0f) c.Gone += dt;
                float t = Mathf.Max(0f, c.Gone), drop = t < 0.5f ? 0f : 4.6f * (t - 0.5f) * (t - 0.5f);
                // A shudder, and then it goes down as if the sea had let go of it.
                c.T.localPosition = c.At + new Vector3(0f, -Mathf.Min(60f, drop), 0f);
                c.T.localRotation = Quaternion.Euler(Mathf.Min(16f, 2.2f * drop) + (c.Gone > 0f && t < 0.5f ? 0.7f * Mathf.Sin(t * 60f) : 0f), 0f, 0f);
                for (int k = 0; k < c.Burst.Length; k++)
                {
                    float age = Mathf.Clamp01((c.Gone - 0.7f - 0.35f * k) / 2.6f);
                    Color puff = Color.Lerp(winter.Fog, Color.white, 0.4f);
                    puff.a = 0.6f * Ease(0f, 0.1f, age) * Ease(1f, 0.35f, age) * Seen(z);
                    Transform b = c.Burst[k].transform;
                    b.localPosition = new Vector3(c.At.x + 2f * k * Mathf.Sign(c.At.x), -21f + 13f * age, -3f + 5f * k);
                    b.localScale = new Vector3(9f + 10f * age, 7f + 9f * age, 1f);
                    Look.Fade(c.Burst[k], puff, Color.black, 0.999f);
                }
            }
            foreach (Fall f in falls) f.It.T.localPosition += new Vector3(0f, 22f - Mathf.Repeat(Clock * f.Rate + f.Seed * 44f, 44f), 0f);
            foreach (Whirl w in whirls)
            {
                float seen = w.It == null ? Sight(now.Run[2]) : Ease(150f, 100f, w.It.Pos.z) * Ease(-12f, 10f, w.It.Pos.z), beat = 0.86f + 0.14f * Mathf.Sin(Clock * 5.3f + w.Seed) * Mathf.Sin(Clock * 3.1f);
                if (seen <= 0f) { w.Fire.R.enabled = w.Ash.R.enabled = w.Foot.enabled = false; continue; }
                w.Fire.R.enabled = w.Ash.R.enabled = w.Foot.enabled = true;
                Carry(w, w.Fire, true);
                Carry(w, w.Ash, false);
                Color hot = Color.white * (1.05f * beat), dim = Color.Lerp(fire.Fog, fire.Rock, 0.45f) * 1.5f;
                hot.a = seen;
                dim.a = seen;
                Look.Fade(w.Fire.R, hot, Color.black, 0.999f);
                Look.Fade(w.Ash.R, dim, Color.black, 0.999f);
                Look.Fade(w.Foot, fire.Accent * ((w.It == null ? 0.14f : 0.36f) * beat * seen), Color.black, 0.999f);
            }
            Look.Fade(cold, winter.Accent * (0.26f * Sight(now.Run[1])), Color.black, 0.999f);
            float last = Sight(now.Run[2]);
            Look.Fade(furnace, fire.Accent * ((0.34f + 0.05f * Mathf.Sin(Clock * 1.1f)) * last), Color.black, 0.999f);
            Look.Fade(underlight, Color.Lerp(fire.Accent, Color.red, 0.3f) * (0.24f * last), Color.black, 0.999f);
        }

        // ---------------------------------------------------------------- the way into the winter: a wall of ice

        async void IceWall()
        {
            Transform g = Node("Ice Wall", Vector3.zero);
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.6f + 2.2f * Mathf.Abs(Mathf.Sin(a * 2.5f + 2.4f * u)) + 2f * Mathf.Abs(u - 0.5f), a => 84f + 5f * Mathf.Sin(a * 3f), -14f, 14f, 52, 3.6f, 3, (a, r, face) => face == 0 ? 0 : r < 25f ? 1 : 2);
            var mats = new[] { deepIce, midIce, paleIce };
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (made[i] != null) MeshKit.Child(g, "Ice", made[i], mats[i], Vector3.zero, Vector3.zero);
            Sculpt blades = new Sculpt(), hang = new Sculpt();
            // Pressure has squeezed blades of it out of both faces, all leaning away from the hole.
            for (int i = 0; i < 52; i++)
            {
                await Slices.Breath;
                float a = i * 2.399f, r = 19.5f + 30f * Hash(i, 800), big = 1.6f + 2.4f * Hash(i, 801), way = i % 2 == 0 ? -1f : 1f, far = 6f + 9f * Hash(i, 802);
                Vector3 foot = Around(a, r, way * 13f), tip = Around(a + 0.1f, r + far * 0.7f, way * (15f + far * 0.55f));
                blades.Tube(new[] { foot, Vector3.Lerp(foot, tip, 0.62f), tip }, new[] { big, big * 0.7f, 0f }, 5);
            }
            // And under every ledge above it, icicles.
            for (int i = 0; i < 30; i++)
            {
                await Slices.Breath;
                float x = -24f + 1.66f * i, y = 21f + 9f * Hash(i, 803) + 0.004f * x * x, big = 0.45f + 0.4f * Hash(i, 804), way = i % 2 == 0 ? -1f : 1f;
                hang.Tube(new[] { new Vector3(x, y + 2f, way * 16f), new Vector3(x, y, way * 16f), new Vector3(x, y - 2f - 3.5f * Hash(i, 805), way * 16f) }, new[] { big, big * 0.8f, 0f }, 5);
            }
            await Slices.Breath;
            MeshKit.Child(g, "Blades", blades.Done("ice blades"), paleIce, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Icicles", hang.Done("icicles"), snow, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Ice Shelf

        async void Shelf()
        {
            deepIce = Solid(t => Color.Lerp(t.Rock * 0.35f, new Color(0.05f, 0.2f, 0.36f), 0.65f), 0.16f, Surface.Ice, 11f);
            midIce = Solid(t => Color.Lerp(t.Rock, new Color(0.16f, 0.42f, 0.58f), 0.6f) * 0.46f, 0.14f, Surface.Ice, 12f);
            paleIce = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.44f, 0.12f, Surface.Ice, 13f);
            snow = Solid(t => Color.Lerp(t.Rock, Color.white, 0.4f) * 0.56f, 0.12f, Surface.Sand, 20f);
            Material low = Solid(t => Color.Lerp(t.Fog, t.Rock, 0.45f) * 0.85f, 0.3f), stone = Shine(t => Color.Lerp(t.Accent, Color.white, 0.5f) * 0.9f);
            low.SetFloat("_Smoothness", 0f);
            Lower(low, 1.2f, (x, z) => -27f + 3.6f * Billow(x, z, 1) + 13f * Mathf.Clamp01((Mathf.Abs(x) - 26f) / 100f) * Billow(x + 70f, z, 2));

            // The front of the shelf, all down the left: undercut at the foot, split by crevasses, and snow lying level on top.
            const int rows = 48;
            float[] out_ = { 26f, 21.5f, 19.8f, 20.6f, 22.4f, 25f, 33f, 62f, 150f }, up = { -34f, -23f, -15f, -4f, 5f, 9.4f, 11.4f, 13f, 19f };
            await Slices.Breath;
            Loft("Ice Shelf", Period, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows, split = r % 12 == 5 ? 1f : r % 12 == 4 || r % 12 == 6 ? 0.35f : 0f;
                var p = new Vector2[out_.Length];
                for (int k = 0; k < p.Length; k++)
                {
                    float free = k < 6 ? 1f : 0.4f, face = 2.6f * (1f + Mathf.Sin(u * 2f + 0.5f)) + 1.1f * (1f + Mathf.Sin(u * 7f + k)) + 1.5f * Hash(r, k + 810);
                    p[k] = new Vector2(-(out_[k] + free * face + (k < 7 ? 9f * split : 0f)), up[k] + (k > 2 ? 2f * Mathf.Sin(u * 3f) + 1.2f * Hash(r, k + 820) : 0f));
                }
                return p;
            }, new[] { deepIce, midIce, paleIce, snow }, (r, e) => e < 2 ? 0 : e == 2 ? 1 : e < 5 ? 2 : 3, -1f);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Serac(i);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Berg(i);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) Span_(i);
            for (int i = 0; i < 2; i++)
            {
                await Slices.Breath;
                Transform t = Node("Hail Cloud", Vector3.zero);
                Thunderhead(t, i + 50, 44f + 12f * i).It = Stream(t, new Vector3(62f + 8f * i, -26f, Back + (i + 0.5f) * Span / 2f));
            }
            // Snow going over the edge in the wind, and hail in curtains out over the sea.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                Transform t = Part(transform, "Spindrift", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, -14f), new Vector3(12f + 5f * Hash(i, 830), 3.2f, 1f));
                Card(Stream(t, new Vector3(-23f + 4f * Hash(i, 831), 10f + 3f * Hash(i, 832), Back + (i + 0.5f) * Span / 12f), default, 1.1f), t, 0.5f, 4);
                now.Cards[now.Cards.Count - 1].Gain = 1.7f;
            }
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Transform t = Part(transform, "Hail Curtain", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 74f), new Vector3(44f, 11f, 1f));
                Card(Stream(t, new Vector3(40f + 18f * Hash(i, 833), 8f, Back + (i + 0.5f) * Span / 6f)), t, 0.36f, 4);
            }
            Mesh grain = MeshKit.Octa(0.5f, 0.5f, 0.5f);
            for (int i = 0; i < 64; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Item it = Stream("Hail", grain, stone, new Vector3(side * (14f + 20f * Hash(i, 834) * Hash(i, 835)), 0f, Back + (i + 0.5f) * Span / 64f), new Vector3(-24f, 0f, 0f), new Vector3(0.13f, 1.5f, 0.13f), default, 1.4f);
                falls.Add(new Fall { It = it, Rate = 38f + 10f * Hash(i, 836), Seed = Hash(i, 837) });
            }
        }

        /// <summary>A tower standing off the edge of the shelf, ready to go.</summary>
        void Serac(int i)
        {
            float wide = 3f + 1.2f * Hash(i, 840), high = 30f + 9f * Hash(i, 841), x = -(17.5f + wide);
            Transform t = Node("Serac", Vector3.zero);
            Transform tower = Joint(t, new Vector3(x, -30f, 0f));
            tower.name = "Tower";
            Sculpt s = new Sculpt(), cap = new Sculpt();
            const int sides = 7, tall = 7;
            Vector3 P(int k, int j)
            {
                float a = (j % sides + 0.5f * Hash(j % sides, i + 842)) * Tunnel.TwoPi / sides, u = k / (float)tall, w = wide * (1.02f - 0.3f * u) * (0.78f + 0.22f * Hash(k * 7 + j % sides, i + 843));
                return new Vector3(Mathf.Cos(a) * w - 1.4f * u, high * u + 2f * u * Hash(j % sides, i + 844), Mathf.Sin(a) * w * 1.3f);
            }
            for (int k = 0; k < tall; k++)
                for (int j = 0; j < sides; j++)
                {
                    Vector3 mid = (P(k, j) + P(k + 1, j + 1)) * 0.5f;
                    s.Face(P(k, j), P(k, j + 1), P(k + 1, j + 1), P(k + 1, j), new Vector3(mid.x, 0f, mid.z));
                }
            Vector3 top = new Vector3(-1.4f, high + 1.6f, 0f);
            for (int j = 0; j < sides; j++) cap.Face(top, P(tall, j), P(tall, j + 1), top, Vector3.up);
            MeshKit.Child(tower, "Ice", s.Done("serac"), i % 2 == 0 ? midIce : paleIce, Vector3.zero, Vector3.zero);
            MeshKit.Child(tower, "Snow", cap.Done("serac cap"), snow, Vector3.zero, Vector3.zero);
            var one = new Calf { T = tower, At = tower.localPosition, Seed = Hash(i, 845), Burst = new MeshRenderer[3] };
            for (int k = 0; k < 3; k++) one.Burst[k] = Part(t, "Burst", Look.CloudCard(k + 1), cloud, Vector3.zero, new Vector3(0f, 0f, 80f * k), Vector3.one).GetComponent<MeshRenderer>();
            one.It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 6f)));
            calves.Add(one);
        }

        /// <summary>What the shelf has already let go: flat-topped islands, some worn to a peak, blue where the cloud has cut them.</summary>
        void Berg(int i)
        {
            float wide = 9f + 6f * Hash(i, 850), high = i % 3 == 1 ? 26f + 8f * Hash(i, 851) : 8f + 7f * Hash(i, 851), x = 16f + wide * 1.15f + (i % 2) * (14f + 10f * Hash(i, 852));
            bool peak = i % 3 == 1;
            Transform t = Node("Iceberg", Vector3.zero);
            const int sides = 13;
            float[] at = peak ? new[] { -0.7f, -0.12f, 0.02f, 0.2f, 0.5f, 0.78f, 1f } : new[] { -0.9f, -0.2f, 0.02f, 0.3f, 0.7f, 0.94f, 1f };
            float[] size = peak ? new[] { 0.8f, 1.05f, 0.9f, 0.8f, 0.5f, 0.24f, 0.05f } : new[] { 0.8f, 1.06f, 0.92f, 0.98f, 0.95f, 0.9f, 0.82f };
            Vector3 P(int k, int j)
            {
                j %= sides;
                float a = (j + 0.5f * Hash(j, i + 853)) * Tunnel.TwoPi / sides, w = wide * size[k] * (0.76f + 0.24f * Hash(peak ? j * 3 + k : j, i + 854));
                if (peak)
                {
                    // Worn into ridges and gullies, and leaning the way the wind has cut it.
                    w = wide * size[k] * ((j % 3 == 0 ? 1.08f : j % 3 == 1 ? 0.7f : 0.84f) + 0.3f * (Hash(j, i + 854) - 0.5f) + 0.22f * (Hash(j * 3 + k, i + 856) - 0.5f));
                    float up = Mathf.Max(0f, at[k]), lean = wide * 0.45f * (Hash(i, 857) - 0.3f) * up * up;
                    return new Vector3(x + lean + Mathf.Cos(a) * w, -25f + high * (at[k] + (k > 1 && k < 6 ? 0.13f * (Hash(j, i * 7 + k + 858) - 0.5f) : 0f)), Mathf.Sin(a) * w * 1.25f);
                }
                return new Vector3(x + Mathf.Cos(a) * w, -25f + high * at[k] + (k > 3 ? 1.4f * Hash(j, i + 855) : 0f), Mathf.Sin(a) * w);
            }
            var part = new[] { new Sculpt(), new Sculpt(), new Sculpt(), new Sculpt() };
            for (int k = 0; k + 1 < at.Length; k++)
                for (int j = 0; j < sides; j++)
                {
                    Vector3 mid = (P(k, j) + P(k + 1, j + 1)) * 0.5f;
                    part[k < 2 ? 0 : k == 2 ? 1 : k < 5 || peak ? 2 : 3].Face(P(k, j), P(k, j + 1), P(k + 1, j + 1), P(k + 1, j), new Vector3(mid.x - x, k > 4 ? wide * 0.6f : 0f, mid.z));
                }
            var top = new Vector3(x + (peak ? wide * 0.45f * (Hash(i, 857) - 0.3f) : 0f), -25f + high + 1f, 0f);
            for (int j = 0; j < sides; j++) part[3].Face(top, P(at.Length - 1, j), P(at.Length - 1, j + 1), top, Vector3.up);
            var mats = new[] { deepIce, midIce, paleIce, snow };
            for (int k = 0; k < 4; k++) MeshKit.Child(t, "Berg", part[k].Done("iceberg"), mats[k], Vector3.zero, Vector3.zero);
            Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f)));
            Card(it, Part(t, "Mist", Look.CloudCard(i), cloud, new Vector3(x, -21f, -wide * 1.1f), Vector3.zero, new Vector3(wide * 1.5f, 3.4f, 1f)), 0.5f, 4);
        }

        /// <summary>A bridge of ice left standing over the way when what was under it went out.</summary>
        void Span_(int i)
        {
            Transform t = Node("Ice Span", Vector3.zero);
            const int over = 18, down = 3, along = over + 2 * down, sides = 8;
            float foot = 29f + 3f * Hash(i, 860), rise = 33f + 3f * Hash(i, 861);
            Vector3 P(int k, int j)
            {
                // Both feet go down past the snow and spread as they go.
                int under = k < down ? down - k : k > over + down ? k - over - down : 0;
                float a = Mathf.PI * (1f - Mathf.Clamp01((k - down) / (float)over)), b = (j % sides) * Tunnel.TwoPi / sides, thick = (2.5f + 3.2f * Mathf.Abs(Mathf.Cos(a)) + 1.1f * under) * (0.76f + 0.24f * Hash(k * 9 + j % sides, i + 862));
                var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                return new Vector3(Mathf.Cos(a) * foot, -9f + Mathf.Sin(a) * rise - 8.4f * under, 0f) + way * (Mathf.Cos(b) * thick) + new Vector3(0f, 0f, Mathf.Sin(b) * thick * 1.7f);
            }
            Sculpt s = new Sculpt(), hang = new Sculpt();
            for (int k = 0; k < along; k++)
            {
                Vector3 mid = Vector3.zero;
                for (int j = 0; j < sides; j++) mid += (P(k, j) + P(k + 1, j)) / (2f * sides);
                for (int j = 0; j < sides; j++) s.Face(P(k, j), P(k, j + 1), P(k + 1, j + 1), P(k + 1, j), (P(k, j) + P(k + 1, j + 1)) * 0.5f - mid);
                if (k < 3 + down || k > along - down - 4) continue;
                for (int e = 0; e < 2; e++)
                {
                    if (Hash(k * 2 + e, i + 864) > 0.4f) continue;
                    Vector3 root = P(k, 4) + new Vector3(e, 0.6f, 2f * e - 1f);
                    float len = Mathf.Min(1.5f + 3.5f * Hash(k * 2 + e, i + 863), root.magnitude - 17f);
                    if (len > 0.8f) hang.Tube(new[] { root, root + Vector3.down * len }, new[] { 0.5f, 0f }, 5);
                }
            }
            MeshKit.Child(t, "Ice", s.Done("ice span"), paleIce, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Icicles", hang.Done("span icicles"), midIce, Vector3.zero, Vector3.zero);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.35f) * Span / 3f)));
        }

        /// <summary>The landmark of the shelf: a breaker as high as a mountain that froze going over, with the ice world behind it.</summary>
        Transform FrozenWave()
        {
            Transform on = Node("Frozen Wave", Vector3.zero);
            var tone = new Material[9];
            for (int i = 0; i < tone.Length; i++)
            {
                float u = i / (tone.Length - 1f);
                tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, new Color(0.06f, 0.24f, 0.4f), 0.6f), Color.Lerp(t.Rock, t.Accent, 0.6f), 0.04f + 0.86f * u * u));
            }
            Material rim = Distant(t => Color.Lerp(t.Accent, Color.white, 0.35f) * 0.85f), far = Distant(t => Color.Lerp(t.Background, t.Fog, 0.62f));
            var line = new[] { new Vector2(82f, -44f), new Vector2(70f, -26f), new Vector2(61f, 0f), new Vector2(51f, 24f), new Vector2(34f, 43f), new Vector2(10f, 53f), new Vector2(-14f, 50f), new Vector2(-31f, 38f), new Vector2(-38f, 24f), new Vector2(-39f, 8f) };
            Vector2 Curve(float s)
            {
                float at = s * (line.Length - 3) + 1f;
                int k = Mathf.Min((int)at, line.Length - 3);
                float f = at - k;
                Vector2 a = line[k - 1], b = line[k], c = line[k + 1], d = line[k + 2];
                return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * (f * f) + (3f * b - a - 3f * c + d) * (f * f * f));
            }
            var eye = new Vector2(12f, 4f);
            const int along = 46, deep = 18;
            // Its lip has torn away unevenly all along.
            float Lip(float d) => 0.97f - 0.1f * Mathf.Abs(Mathf.Sin(d * 7.3f + 0.6f)) - 0.07f * Mathf.Abs(Mathf.Sin(d * 19f + 1f));
            // The barrel narrows as it goes back, so you look into it: flutes run the way the water did.
            Vector3 In(int k, int w)
            {
                float d = w / (float)deep, s = k / (float)along * Lip(d), flute = 1f + 0.05f * Mathf.Sin(d * 31f + 1.5f * Mathf.Sin(s * 5f)) + 0.03f * Mathf.Sin(d * 70f + s * 9f) + 0.02f * Hash(k * 23 + w, 870);
                Vector2 p = eye + (Curve(s) - eye) * ((1.08f - 0.5f * d) * flute);
                return new Vector3(p.x, p.y, -5f + 26f * d);
            }
            Vector3 Out(int k)
            {
                float s = k / (float)along * Lip(0f);
                Vector2 p = Curve(s), q = Curve(Mathf.Min(1f, s + 0.01f)) - Curve(Mathf.Max(0f, s - 0.01f)), n = new Vector2(q.y, -q.x).normalized;
                p = eye + (p - eye) * 1.08f + n * (Mathf.Lerp(17f, 2.2f, Mathf.Pow(s, 0.7f)) * (0.95f + 0.14f * Mathf.Sin(s * 9f + 0.5f) + 0.1f * Mathf.Sin(s * 23f)));
                return new Vector3(p.x, p.y, -2.5f);
            }
            Sculpt barrel = new Sculpt(), back = new Sculpt();
            var torn = new[] { new Sculpt(), new Sculpt(), new Sculpt() };
            for (int k = 0; k < along; k++)
            {
                for (int w = 0; w < deep; w++)
                {
                    Vector3 a = In(k, w), c = In(k + 1, w + 1);
                    barrel.Face(a, In(k + 1, w), c, In(k, w + 1), new Vector3(eye.x - a.x, eye.y - a.y, -30f));
                }
                back.Face(In(k, 0), In(k + 1, 0), Out(k + 1), Out(k), Vector3.back);
            }
            // What was tearing off it when it stopped: broad sheets of water going to rags, bent over by the wind of its own fall.
            // They leave the crest in bunches, each lying partly over the last, and lengthen toward the lip.
            void Rag(Vector2 root, Vector2 way, float bend, float len, float wide, float z, int seed)
            {
                const int steps = 9;
                Vector2 p = root;
                float a = Mathf.Atan2(way.y, way.x);
                Vector3 l0 = default, r0 = default, m0 = default;
                for (int k = 0; k <= steps; k++)
                {
                    float u = k / (float)steps, w = wide * Mathf.Pow(1f - u, 0.75f) * (0.72f + 0.5f * Hash(k, seed));
                    var n = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
                    Vector3 l = p + n * w, r = p - n * w * (0.6f + 0.6f * Hash(k, seed + 1)), m = p + n * (w * 0.25f);
                    l.z = z + 0.5f; r.z = z + 0.7f; m.z = z - 0.9f * (1f - u);
                    if (k > 0)
                    {
                        torn[Hash(seed, k / 3) > 0.45f ? 1 : 0].Face(l0, m0, m, l, Vector3.back);
                        torn[Hash(seed, k / 3 + 5) > 0.7f ? 2 : 1].Face(m0, r0, r, m, Vector3.back);
                    }
                    l0 = l; r0 = r; m0 = m;
                    a += bend / steps * (0.5f + u);
                    p += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (len / steps);
                }
            }
            for (int k = 0; k < 44; k++)
            {
                // Bunched, not spaced out: five gatherings of them along the crest.
                float s = Mathf.Lerp(0.4f, 1f, Mathf.Clamp01((k % 5 + 0.75f * (Hash(k, 872) - 0.2f)) / 4.6f)) * Lip(0f), late = Ease(0.45f, 1f, s), big = 0.5f + Hash(k, 873);
                Vector2 on2 = eye + (Curve(s) - eye) * 1.08f, go = (Curve(Mathf.Min(1f, s + 0.02f)) - Curve(s - 0.02f)).normalized, outward = new Vector2(go.y, -go.x);
                bool under = k % 3 == 0;
                if (under) Rag(on2 - outward * 0.5f, (go - outward * 0.5f).normalized, 1.1f + 0.7f * Hash(k, 874), (5f + 15f * late) * big, (1.6f + 2.4f * late) * big, -6f - 0.03f * k, k * 7 + 880);
                else Rag(on2 + outward * (Mathf.Lerp(9f, 1.5f, late) * Hash(k, 875)), (go + outward * (0.1f + 0.35f * Hash(k, 876))).normalized, 0.8f + 0.9f * Hash(k, 877), (8f + 13f * late) * big, (2.4f + 2.2f * late) * big, -4f - 0.03f * k, k * 7 + 881);
            }
            // The finest of it hangs in the air yet, streaming back over the shoulder.
            var spray = new Puffs();
            for (int k = 0; k < 22; k++)
            {
                float s = Mathf.Lerp(0.36f, 0.98f, Hash(k, 882));
                Vector2 on2 = eye + (Curve(s) - eye) * 1.14f, go = (Curve(Mathf.Min(1f, s + 0.02f)) - Curve(s - 0.02f)).normalized;
                spray.Add(on2.x + 3f + 7f * Hash(k, 883), on2.y + 2f + 5f * Hash(k, 884), 9f + 7f * Hash(k, 885), 3.4f + 2.4f * Hash(k, 886), Mathf.Atan2(go.y, go.x) * Mathf.Rad2Deg, k % 2 + 1, 0.7f, 1f, 0.5f);
            }
            Card(null, spray.On(on, "Spray", cloud, -8.5f).transform, 0.6f, 4);
            now.Cards[now.Cards.Count - 1].Gain = 2.2f;
            var light = new Vector3(-0.35f, 0.55f, -0.7f);
            Shaded(on, "Barrel", barrel.Done("frozen barrel"), tone, light, -0.02f);
            Shaded(on, "Shoulder", back.Done("frozen shoulder"), tone, light, 0.12f);
            for (int k = 0; k < 3; k++) MeshKit.Child(on, "Torn Crest", torn[k].Done("torn crest"), k == 2 ? rim : tone[4 + 2 * k], Vector3.zero, Vector3.zero);
            // The shelf running away on the left, and peaks of the ice pack on the right.
            var pack = new Sculpt();
            for (int k = 0; k < 16; k++)
            {
                float x = -128f + 17f * k, h = (Mathf.Abs(x) > 60f ? 20f : 9f) + 13f * Hash(k, 875);
                pack.Face(new Vector3(x - 13f, -34f, 27f), new Vector3(x - 5f * Hash(k, 876), -26f + h, 27f), new Vector3(x + 4f * Hash(k, 877), -27f + h * 0.94f, 27f), new Vector3(x + 14f, -34f, 27f), Vector3.back);
            }
            MeshKit.Child(on, "Ice Pack", pack.Done("ice pack"), far, Vector3.zero, Vector3.zero);
            Planet(on, World.Ice, new Vector3(-46f, 34f, 46f), 42f, 0.95f);
            cold = Gleam(on, "Cold Light", new Vector3(8f, 6f, 25f), 120f, 80f);
            Feet(on, 880, -27f, -10f, 0.7f);
            return on;
        }

        // ---------------------------------------------------------------- the way out: burning rock

        async void BurningRock()
        {
            Transform g = Node("Burning Rock", Vector3.zero);
            // Cracks run the length of the hole, and out across both faces from it.
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.6f + 1.6f * Mathf.Abs(Mathf.Sin(a * 4f + 1.4f * u)) + 2f * Mathf.Abs(u - 0.5f), a => 86f, -13f, 13f, 56, 2.4f, 2, (a, r, face) => Mathf.Abs(Mathf.Sin(a * 3.5f + 0.03f * r)) < 0.13f ? 1 : 0);
            if (made[0] != null) MeshKit.Child(g, "Rock", made[0], ash, Vector3.zero, Vector3.zero);
            if (made[1] != null) MeshKit.Child(g, "Cracks", made[1], melt, Vector3.zero, Vector3.zero);
            // It was poured, and split as it cooled into columns: they stand up both faces of it, broken off round the hole.
            var s = new Sculpt();
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2)
                for (int i = 0; i < 30; i++)
                {
                    float x = -61f + 4.2f * i + 1.2f * Hash(i, e + 900), z = e * (13.4f + 2f * Hash(i, e + 902)), big = 2.3f + 0.6f * Hash(i, e + 904);
                    if (Mathf.Abs(x) < 20f)
                    {
                        float clear = Mathf.Sqrt(400f - x * x) + 1f;
                        Column(s, new Vector3(x, clear + 4f * Hash(i, e + 906), z), 34f, big);
                        Column(s, new Vector3(x, -60f, z), 60f - clear - 4f * Hash(i, e + 908), big);
                    }
                    else if (i % 5 != 2) Column(s, new Vector3(x, -60f, z), 74f + 28f * Hash(i, e + 910), big);
                }
            await Slices.Breath;
            MeshKit.Child(g, "Columns", s.Done("basalt columns"), basalt, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            Portal(g);
        }

        static void Column(Sculpt s, Vector3 foot, float high, float big)
        {
            Vector3 top = foot + Vector3.up * high;
            s.Tube(new[] { foot, foot + Vector3.up * 0.01f, top - Vector3.up * 0.4f, top }, new[] { 0f, big, big, big * 0.8f }, 6);
            for (int j = 0; j < 6; j += 2)
            {
                float a = j * Mathf.PI / 3f, b = a + Mathf.PI / 3f, c = b + Mathf.PI / 3f;
                Vector3 P(float at) => top + new Vector3(Mathf.Cos(at), 0f, Mathf.Sin(at)) * (big * 0.8f);
                s.Face(top, P(a), P(b), P(c), Vector3.up);
            }
        }

        // ---------------------------------------------------------------- the Burning Front

        async void Fires()
        {
            basalt = Solid(t => Color.Lerp(t.Rock * 0.34f, new Color(0.1f, 0.09f, 0.12f), 0.4f), 0.05f, Surface.Rock, 6f);
            ash = Solid(t => Color.Lerp(t.Rock * 0.24f, t.Background, 0.3f), 0.05f, Surface.Rock, 9f);
            melt = Solid(t => t.Accent * 0.4f, 0.4f, Surface.Molten, 7f);
            melt.SetColor(Glows, new Color(1f, 0.42f, 0.12f) * 1.3f);
            Material sea3 = Solid(t => Color.Lerp(t.Rock * 0.4f, t.Fog, 0.45f) * 0.8f, 0.2f, Surface.Molten, 46f), ember = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.7f, 0.3f), 0.3f) * 1.7f), cinder = Shine(t => t.Rock * 0.5f);
            sea3.SetColor(Glows, new Color(1f, 0.3f, 0.08f) * 0.55f);
            sea3.SetFloat("_Smoothness", 0f);
            // Heaped ash cloud, taller than the first sea and lying in ridges across the wind.
            Lower(sea3, 2.2f, (x, z) =>
            {
                float u = z / Period * Tunnel.TwoPi;
                return -28f + 6.5f * Billow(x * 1.2f, z, 2) + 30f * Mathf.Clamp01((Mathf.Abs(x) - 24f) / 90f) * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(u * 2f + x * 0.03f))) * Billow(x + 20f, z, 3);
            });
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Causeway(i);
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Fire Whirl", Vector3.zero);
                Turning(t, new Vector3(side * (33f + 9f * Hash(i, 920)), -24f, 0f), 46f + 14f * Hash(i, 921), 2f, 9f, i).It = Stream(t, new Vector3(0f, 0f, Back + (i + 0.3f) * Span / 5f));
            }
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                Transform t = Node("Ash Column", Vector3.zero);
                Thunderhead(t, i + 60, 52f + 18f * Hash(i, 922)).It = Stream(t, new Vector3((i % 2 * 2f - 1f) * (64f + 14f * Hash(i, 923)), -26f, Back + (i + 0.7f) * Span / 4f));
            }
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float size = 9f + 6f * Hash(i, 924);
                Transform t = Part(transform, "Ash", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 40f * (Hash(i, 925) - 0.5f)), new Vector3(size, size * 0.42f, 1f));
                Card(Stream(t, new Vector3((i % 2 * 2f - 1f) * (15f + 28f * Hash(i, 926)), i % 3 == 0 ? 14f + 9f * Hash(i, 927) : -20f + 3f * Hash(i, 927), Back + (i + 0.5f) * Span / 18f), default, 1.15f), t, 0.42f, 4);
            }
            Mesh grain = MeshKit.Octa(0.5f, 0.5f, 0.5f);
            for (int i = 0; i < 60; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                bool lit = i % 3 != 0;
                Item it = Stream("Cinder", grain, lit ? ember : cinder, new Vector3(side * (14f + 18f * Hash(i, 928)), 0f, Back + (i + 0.5f) * Span / 60f), new Vector3(20f, 0f, 0f), lit ? new Vector3(0.12f, 0.55f, 0.12f) : new Vector3(0.24f, 0.08f, 0.24f), lit ? default : new Vector3(90f, 60f, 0f), 1.2f + 0.3f * Hash(i, 929));
                falls.Add(new Fall { It = it, Rate = lit ? -9f - 6f * Hash(i, 930) : 5f, Seed = Hash(i, 931) });
            }
        }
        static readonly int Glows = Shader.PropertyToID("_LightColor");

        /// <summary>A block of a lava field torn up whole: columns of basalt at all heights, broken off underneath, and the melt still coming out of it.</summary>
        void Causeway(int i)
        {
            float side = i % 2 * 2f - 1f, big = 2f + 0.5f * Hash(i, 940);
            int across = 2 + i % 2;
            float reach = across * big * 1.75f + big, x = side * (16.5f + reach + 11f * Hash(i, 941)), y = -13f + 24f * Hash(i, 942);
            Transform t = Node("Causeway", Vector3.zero);
            Sculpt s = new Sculpt(), run = new Sculpt();
            for (int a = -across; a <= across; a++)
                for (int b = -across; b <= across; b++)
                {
                    if (Mathf.Abs(a + b) > across) continue;
                    int id = (a + 5) * 11 + b + 5;
                    float from = Mathf.Max(Mathf.Abs(a), Mathf.Max(Mathf.Abs(b), Mathf.Abs(a + b))) / (across + 1f);
                    float top = 5.5f * (1f - from) * Hash(id, i + 943) + 2f * Hash(id, i + 944), low = -(17f - 11f * from) * (0.6f + 0.5f * Hash(id, i + 945));
                    var foot = new Vector3(x + big * 1.75f * (a + b * 0.5f), y + low, big * 1.52f * b);
                    Column(s, foot, top - low, big * 0.98f);
                    if (from < 0.55f || id % 3 != 0) continue;
                    // Over the edge and down, thinning to a thread.
                    Vector3 lip = foot + new Vector3(0f, top - low + 0.2f, 0f), way = new Vector3(a + b * 0.5f, 0f, b * 0.87f).normalized;
                    if (way.x * side < -0.2f) way.x = 0f;       // never out toward the lane
                    lip += way * (big * 0.9f);
                    run.Tube(new[] { lip - way * big, lip, lip + way * 0.5f + Vector3.down * 3f, lip + way * 0.8f + Vector3.down * 10f, lip + way + Vector3.down * 19f }, new[] { 0.5f, 0.85f, 0.75f, 0.5f, 0f }, 6);
                }
            MeshKit.Child(t, "Columns", s.Done("causeway"), i % 3 == 0 ? ash : basalt, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Melt", run.Done("melt"), melt, Vector3.zero, Vector3.zero);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 9f)));
        }

        /// <summary>One whirl, standing on its foot. All of it is soft, so it can stand near the lane.</summary>
        Whirl Turning(Transform on, Vector3 foot, float high, float thin, float wide, int seed)
        {
            Transform stand = Joint(on, foot);
            stand.name = "Whirl";
            var one = new Whirl { High = high, Thin = thin, Wide = wide, Rate = 2.6f / Mathf.Sqrt(wide / 9f), Seed = seed * 1.7f };
            one.Ash = Many(stand, "Ash", cloud, 34, 1f);
            one.Fire = Many(stand, "Fire", glow, 58, 0f);
            one.Foot = Gleam(on, "Foot", foot + new Vector3(0f, high * 0.16f, 1f), wide * 5f, high * 0.8f);
            whirls.Add(one);
            return one;

            Swarm Many(Transform t, string name, Material m, int count, float z)
            {
                // The two full clouds of the four, turn about.
                Mesh a = Look.CloudCard(1), b = Look.CloudCard(2);
                Vector3[] card = a.vertices;
                Vector2[] ua = a.uv, ub = b.uv;
                int[] ta = a.triangles;
                int n = card.Length;
                var uv = new Vector2[n * count];
                var tris = new int[ta.Length * count];
                for (int i = 0; i < count; i++)
                {
                    for (int k = 0; k < n; k++) uv[i * n + k] = i % 2 == 0 ? ua[k] : ub[k];
                    for (int k = 0; k < ta.Length; k++) tris[i * ta.Length + k] = i * n + ta[k];
                }
                var s = new Swarm { Card = card, V = new Vector3[n * count], C = new Color[n * count], Count = count, First = seed * 100 + count, Mesh = new Mesh { name = "whirl" } };
                s.Mesh.MarkDynamic();
                s.Mesh.vertices = s.V;
                s.Mesh.uv = uv;
                s.Mesh.colors = s.C;
                s.Mesh.triangles = tris;
                s.Mesh.bounds = new Bounds(new Vector3(0f, high * 0.5f, 0f), new Vector3(wide * 4f, high * 1.5f, wide * 2f));
                s.R = MeshKit.Child(t, name, s.Mesh, m, new Vector3(0f, 0f, z), Vector3.zero).GetComponent<MeshRenderer>();
                return s;
            }
        }

        void Carry(Whirl w, Swarm s, bool hot)
        {
            int n = s.Card.Length;
            for (int i = 0; i < s.Count; i++)
            {
                float own = Hash(i, s.First), u = Mathf.Repeat((i + own) / s.Count + Clock * (hot ? 0.1f : 0.06f), 1f);
                // Tight and quick at the foot, wide and slow at the top; the whole of it leans about as it goes.
                float a = i * 2.399f + w.Seed - w.Rate * Clock * (hot ? 1f : 0.7f), r = Mathf.Lerp(w.Thin, w.Wide, Mathf.Pow(u, 1.6f)) * (hot ? 0.35f + 0.5f * own : 0.95f + 0.35f * own);
                a += 5f * u;
                float round = Mathf.Cos(a), front = -Mathf.Sin(a), sway = w.Wide * 0.32f * u * Mathf.Sin(u * 4.4f - Clock * 0.8f + w.Seed);
                float big = (hot ? 0.62f : 0.72f) * Mathf.Lerp(w.Thin * 1.3f, w.Wide, Mathf.Pow(u, 1.2f)) * (0.75f + 0.5f * own) + 0.03f * w.High;
                // Drawn out along the way it is going, and rising: up to one side in front, to the other behind.
                float tilt = 0.42f * front, c = Mathf.Cos(tilt), d = Mathf.Sin(tilt), wide = big * (1f + 0.55f * Mathf.Abs(front)), tall = big * (hot ? 0.8f : 0.55f);
                var at = new Vector3(round * r + sway, w.High * u, -front * r * 0.4f);
                Color tint;
                if (hot)
                {
                    tint = Color.Lerp(new Color(1f, 0.62f, 0.24f), new Color(0.85f, 0.2f, 0.06f), Mathf.Pow(u, 0.45f)) * (0.75f + 0.25f * front);
                    tint = Color.Lerp(tint, new Color(0.3f, 0.05f, 0.03f), Ease(0.45f, 1f, u));
                    tint.a = 0.3f * Ease(0f, 0.05f, u) * Ease(1f, 0.62f, u);
                }
                else
                {
                    float lit = 0.35f + 0.4f * (1f - u) * (0.5f - 0.5f * front);
                    tint = new Color(lit * 1.25f, lit * 0.95f, lit * 0.9f, (front > 0f ? 0.34f : 0.5f) * Ease(0f, 0.12f, u) * Ease(1f, 0.7f, u));
                }
                for (int k = 0; k < n; k++)
                {
                    Vector3 p = s.Card[k];
                    float x = p.x * wide, y = p.y * tall;
                    s.V[i * n + k] = at + new Vector3(x * c - y * d, x * d + y * c, 0f);
                    s.C[i * n + k] = tint;
                }
            }
            s.Mesh.SetVertices(s.V, 0, s.V.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            s.Mesh.SetColors(s.C);
        }

        /// <summary>The landmark of the fires: the whirl the others are thrown off by, over the crater that feeds it.</summary>
        Transform GreatWhirl()
        {
            Transform on = Node("Great Whirl", Vector3.zero);
            var tone = new Material[7];
            for (int i = 0; i < tone.Length; i++) { float u = i / (tone.Length - 1f); tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.25f), Color.Lerp(t.Rock, t.Accent, 0.5f), 0.03f + 0.75f * u * u)); }
            Planet(on, World.Fire, new Vector3(-66f, 38f, 47f), 34f, 0.9f);
            // The crater: a broken ring of crags, lit from inside it.
            Sculpt crags = new Sculpt(), teeth = new Sculpt();
            const int round = 34, up = 6;
            Vector3 P(int k, int h)
            {
                float a = Mathf.PI * (1f + k / (float)round), u = h / (float)up, r = Mathf.Lerp(76f, 25f, Mathf.Pow(u, 0.75f)) * (0.9f + 0.2f * Hash(k * 7 + h, 970));
                float top = 16f + 13f * Hash(k, 971) * Hash(k, 972) + 5f * Mathf.Sin(k * 0.9f);
                return new Vector3(Mathf.Cos(a) * r, -34f + top * u + 2f * u * Hash(k * 5 + h, 973), Mathf.Sin(a) * r * 0.16f + 6f);
            }
            for (int k = 0; k < round; k++)
            {
                for (int h = 0; h < up; h++) crags.Face(P(k, h), P(k + 1, h), P(k + 1, h + 1), P(k, h + 1), new Vector3(P(k, h).x * 0.01f, 0.5f, -1f));
            }
            Shaded(on, "Crater", crags.Done("crater"), tone, new Vector3(0f, 0.85f, -0.35f));
            // Pieces of the ground it has lifted, hanging round it.
            for (int k = 0; k < 9; k++)
            {
                float a = k * 2.4f, r = 30f + 26f * Hash(k, 974);
                teeth.Lump(new Vector3(Mathf.Cos(a) * r, 2f + 6f * k, -3f + 6f * Mathf.Sin(a)), new Vector3(2.5f + 4f * Hash(k, 975), 1.6f + 2f * Hash(k, 976), 1.6f), Quaternion.Euler(0f, 0f, 60f * Hash(k, 977) - 30f), 0.3f, 7, 4);
            }
            Shaded(on, "Lifted Ground", teeth.Done("lifted ground"), tone, new Vector3(0f, -0.7f, -0.6f));
            furnace = Gleam(on, "Furnace", new Vector3(0f, 16f, 24f), 150f, 130f);
            underlight = Gleam(on, "Underlight", new Vector3(0f, -22f, 22f), 260f, 46f);
            // The roof of ash it has spread over everything, going up in tiers.
            var roof = new Puffs();
            for (int k = 0; k < 26; k++)
            {
                float x = -120f + 16f * (k * 7 % 16), far = Mathf.Abs(x) / 120f, big = 17f + 8f * Hash(k, 978);
                roof.Add(x, 74f - 24f * far * far + 9f * Hash(k, 979) - (k > 15 ? 8f : 0f), big * 1.4f, big * 0.8f, 30f * (Hash(k, 980) - 0.5f), k % 3 == 0 ? 2 : 1, 0.55f - 0.4f * far, 0.12f, 0.95f);
            }
            Card(null, roof.On(on, "Roof Of Ash", cloud, 18f).transform, 0.95f, 4);
            now.Cards[now.Cards.Count - 1].Gain = 2f;
            Turning(on, new Vector3(0f, -20f, 4f), 98f, 7f, 34f, 9);
            Turning(on, new Vector3(-57f, -24f, 12f), 62f, 2.5f, 12f, 11);
            Turning(on, new Vector3(66f, -24f, 14f), 70f, 2.5f, 14f, 12);
            Feet(on, 985, -30f, -12f, 0.35f);
            return on;
        }
    }
}
