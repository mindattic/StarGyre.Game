using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 5, Tether Field (RSG-T253): what a mining colony does to the rocks round it, in the order it does it. The Tailings,
    /// cold and blue, where worked-out rocks and their spoil drift past a mountain held in a net; through a clamp with four rocks in
    /// its jaws to the Cable Loom, where the colony's hauling lines run the length of the sky with buckets going along them; and
    /// through a hole bored in a cracking rock to the Broken Ground, split open, its insides still hot. The great rock itself and
    /// the colony on it are the stage's own (Anchorage), and may lie over any side of this.
    /// </summary>
    public sealed class TetherField : StagePlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<TetherField>(5);

        static readonly Color Green = new Color(0.4f, 1f, 0.66f), Red = new Color(1f, 0.2f, 0.1f), Ember = new Color(1f, 0.42f, 0.16f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Tailings", Build = Tailings, Mark = NettedRock, Up = 6f,
                Look = t => { t.Rock = Color.Lerp(t.Rock, new Color(0.42f, 0.47f, 0.58f), 0.55f); },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 44f, Tint = 0.12f }
            },
            new District
            {
                Name = "The Cable Loom", From = 0.3f, Gate = Clamp, Build = Loom, Mark = HeadWheel, Up = 4f,
                Look = t =>
                {
                    t.Rock = new Color(0.6f, 0.52f, 0.42f);
                    t.Fog = new Color(0.15f, 0.165f, 0.155f);
                    t.Background = new Color(0.052f, 0.066f, 0.07f);
                    t.FogStart = 50f; t.FogEnd = 200f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.2f, Size = 38f, Tint = 0.06f, Pale = 0.3f }
            },
            new District
            {
                Name = "The Broken Ground", From = 0.62f, Gate = BoredRock, Build = Broken, Mark = CrackedRock, Up = 3f,
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.34f, 0.31f);
                    t.Accent = Ember;
                    t.Fog = new Color(0.15f, 0.078f, 0.072f);
                    t.Background = new Color(0.05f, 0.026f, 0.036f);
                    t.FogStart = 34f; t.FogEnd = 170f;
                },
                Air = new Surrounds.Place { Banks = 44, Thick = 0.36f, Size = 34f, Tint = 0.3f }
            }
        };

        Material Steel(float how) => Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.47f, 0.55f), 0.7f) * how, 0.08f, Surface.Plate, 5f);
        Material Ground(float how, float tile) => Solid(t => t.Rock * how, 0.1f, Surface.Rock, tile);

        // ---------------------------------------------------------------- the Tailings

        async void Tailings()
        {
            Material[] rock = { Ground(0.4f, 15f), Ground(0.52f, 11f), Ground(0.68f, 8f) };
            Material steel = Steel(0.6f), lamp = Shine(t => t.Accent * 1.5f);
            // Worked-out rocks, a derrick still standing on the side that looks away, a lamp nobody has turned off.
            var mast = new Sculpt();
            Derrick(mast, 1f);
            await Slices.Breath;
            Mesh derrick = mast.Done("Derrick");
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float r = 17f + 4f * (i * 3 % 5), a = i * 2.4f + 0.5f, off = r * 1.02f + 14.5f + 5f * Hash(i, 1);
                Transform g = Node("Worked Rock", Vector3.zero);
                Part(g, "Rock", Crag(i, 4, 6, 7), rock[i % 2], Vector3.zero, new Vector3(i * 70f, i * 40f, 0f), Vector3.one * r);
                Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f + (i % 2 == 0 ? 50f : -50f));
                Transform works = Joint(g, Vector3.zero);
                works.localRotation = q;
                Part(works, "Derrick", derrick, steel, Vector3.zero, Vector3.zero, Vector3.one * r);
                Light(g, q * new Vector3(0f, r * 1.42f, 0f), 0.8f, Red, i * 0.3f, 0.4f);
                for (int k = 0; k < 3; k++) Part(works, "Work Lamp", MeshKit.Box(Vector3.one), lamp, new Vector3((k - 1) * r * 0.16f, r * 1.05f, -r * 0.12f), Vector3.zero, new Vector3(1.2f, 0.4f, 0.5f));
                Stream(g, Around(a, off, Back + (i + 0.5f) * Span / 6f), new Vector3(0f, 0f, 0f));
            }
            for (int i = 0; i < 38; i++)
            {
                await Slices.Breath;
                float size = 1.4f + 4.6f * Hash(i, 3) * Hash(i, 4), a = Hash(i, 5) * Tunnel.TwoPi;
                Tumble("Rock", Crag(i % 7, 2), rock[i % 3], Around(a, 13.6f + size + 24f * Hash(i, 6), Back + (i + 0.5f) * Span / 38f), Vector3.one * size, i, 16f);
            }
            // Spoil: tipped out in long belts that have kept together, one above and one below and across one another.
            const int loads = 5;
            var spoil = new MeshRenderer[loads][];
            await Slices.Breath;
            for (int kind = 0; kind < 2; kind++)
                for (int i = 0; i < 12; i++)
                {
                    int load = (i + kind * 2) % loads;
                    float z = Back + (i + 0.5f * kind + 0.25f) * Span / 12f, a = kind * Mathf.PI + 0.9f + 1.1f * Mathf.Sin(i * Tunnel.TwoPi / 12f + kind);
                    Transform b = Node("Spoil", Vector3.zero);
                    if (spoil[load] != null) foreach (MeshRenderer was in spoil[load]) Part(b, "Spoil", was.GetComponent<MeshFilter>().sharedMesh, was.sharedMaterial, Vector3.zero, Vector3.zero, Vector3.one);
                    else
                    {
                        for (int k = 0; k < 15; k++)
                        {
                            float size = 0.3f + 1.1f * Hash(k + load * 15, 8) * Hash(k, load + 9);
                            Vector3 at = new Vector3((Hash(k, load + 10) - 0.5f) * 15f, 0f, (Hash(k + 3, load + 12) - 0.5f) * 17f);
                            at.y = (Hash(k, load + 11) - 0.5f) * 3.4f + 0.02f * at.x * at.x;
                            Part(b, "Stone", Crag(k % 7, 1), rock[(k + load) % 3], at, new Vector3(Hash(k, 13), Hash(k, 14), Hash(k, 15)) * 360f, new Vector3(size, size * 0.8f, size * 1.2f));
                        }
                        Weld(b);
                        spoil[load] = b.GetComponentsInChildren<MeshRenderer>();
                    }
                    b.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                    Stand(b, Mathf.Cos(a) * 20f, Mathf.Sin(a) * 20f, z);
                }
        }

        /// <summary>A drilling mast from the middle of a rock of radius r out past its top, stayed, with its block and its pipe.</summary>
        static void Derrick(Sculpt s, float r)
        {
            for (int k = -1; k <= 1; k += 2) Lattice(s, new Vector3(k * r * 0.2f, r * 0.5f, 0f), new Vector3(k * r * 0.03f, r * 1.4f, 0f), r * 0.05f, r * 0.05f, r * 0.016f, 9);
            for (int i = 0; i < 4; i++) { float u = 0.3f + 0.2f * i, w = Mathf.Lerp(0.2f, 0.03f, u) * r, y = Mathf.Lerp(0.5f, 1.4f, u) * r; s.Beam(new Vector3(-w, y, 0f), new Vector3(w, y, 0f), r * 0.02f); }
            s.Beam(new Vector3(0f, r * 0.5f, 0f), new Vector3(0f, r * 1.36f, 0f), r * 0.025f).Box(new Vector3(0f, r * 1.13f, 0f), new Vector3(r * 0.09f, r * 0.12f, r * 0.09f)).Box(new Vector3(0f, r * 1.4f, 0f), new Vector3(r * 0.12f, r * 0.03f, r * 0.1f));
            s.Box(new Vector3(0f, r * 0.9f, r * 0.02f), new Vector3(r * 0.62f, r * 0.24f, r * 0.34f)).Box(new Vector3(r * 0.2f, r * 1.05f, 0f), new Vector3(r * 0.16f, r * 0.12f, r * 0.2f));
            for (int k = 0; k < 4; k++) s.Beam(new Vector3(0f, r * 1.36f, 0f), new Vector3((k % 2 * 2 - 1) * r * 0.55f, r * 0.6f, (k / 2 * 2 - 1) * r * 0.45f), r * 0.012f);
        }

        /// <summary>A mountain of rock caught in a net of cables, made fast to smaller rocks on either hand; some of it lived in.</summary>
        Transform NettedRock()
        {
            Transform end = Node("The Netted Rock", Vector3.zero);
            Material[] tone = Tones(t => Color.Lerp(t.Rock, new Color(0.6f, 0.68f, 0.8f), 0.3f));
            var sun = new Vector3(-0.75f, 0.45f, -0.45f);
            const float r = 43f;
            Vector3 mid = new Vector3(8f, 4f, 12f);
            Mesh body = Crag(30, 4, 7, 8);
            Transform b = Joint(end, mid);
            b.localScale = Vector3.one * r;
            Material stone = Stony(t => Color.Lerp(t.Rock, new Color(0.6f, 0.68f, 0.8f), 0.3f));
            Rocky(b, body, stone, sun);
            Vector3[] skin = body.vertices;
            Vector3 On(Vector3 way) { float most = -1f; Vector3 at = way; foreach (Vector3 v in skin) { float d = Vector3.Dot(v.normalized, way); if (d > most) { most = d; at = v; } } return at; }
            Sculpt net = new Sculpt(), knots = new Sculpt(), l = new Sculpt();
            // The net: lines round it from knot to knot, seven ways, standing across the hollows as a tight line does.
            for (int line = 0; line < 8; line++)
            {
                Quaternion q = Quaternion.Euler(line < 4 ? 70f : 10f, line * 45f + (line < 4 ? 10f : 30f), 0f);
                Vector3 last = Vector3.zero;
                for (int i = 0; i <= 14; i++)
                {
                    float a = i * Tunnel.TwoPi / 14f;
                    Vector3 p = mid + On(q * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))) * (r * 1.025f);
                    if (i > 0) net.Beam(last, p, 0.75f);
                    if (i % 2 == 0) knots.Box(p, Vector3.one * 2f, q);
                    last = p;
                }
            }
            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 * 2f - 1f;
                Vector3 far = new Vector3(s * (74f + 9f * Hash(i, 20)), -34f + 34f * (i / 2) + 8f * Hash(i, 21), -4f), from = mid + On(new Vector3(s, (i / 2 - 1) * 0.7f, -0.3f).normalized) * r;
                net.Beam(from, far, 0.9f);
                Transform k = Joint(end, far);
                k.localScale = Vector3.one * (6f + 5f * Hash(i, 22));
                Rocky(k, Crag(i + 40, 3), stone, sun);
            }
            // Where they live: rows of windows let into the dark side of it.
            for (int i = 0; i < 60; i++)
            {
                Vector3 p = On(new Vector3(0.25f + 0.55f * Hash(i / 6, 23) + 0.02f * (i % 6), -0.5f + 0.8f * Hash(i / 6, 24), -0.75f).normalized);
                l.Box(mid + p * (r * 1.01f) + new Vector3((i % 6 - 2.5f) * 1.9f, 0f, -0.6f), new Vector3(1.1f, 0.6f, 0.4f));
            }
            Relief(end, net.Done("net"), new[] { tone[0], tone[2] }, sun);
            Relief(end, knots.Done("knots"), tone, sun);
            MeshKit.Child(end, "Windows", l.Done("netted windows"), Distant(t => new Color(1f, 0.78f, 0.46f) * 1.3f), Vector3.zero, Vector3.zero);
            Veil v0 = Before(end);
            v0.Glow(mid + new Vector3(-28f, 20f, -50f), new Vector3(110f, 90f, 1f), t => Color.Lerp(t.Fog, new Color(0.5f, 0.65f, 0.9f), 0.4f) * 0.28f);
            return end;
        }

        /// <summary>Bare rock from its night side to the full light.</summary>
        Material Stony(System.Func<Theme, Color> lit) => Ramp(t => Color.Lerp(t.Background, t.Fog, 0.4f) * 0.75f, t => Color.Lerp(t.Fog, lit(t), 0.1f), t => Color.Lerp(t.Fog, lit(t), 0.3f), t => Color.Lerp(t.Fog, lit(t), 0.56f), t => Color.Lerp(t.Fog, lit(t), 0.9f));

        Material[] Tones(System.Func<Theme, Color> lit) => new[]
        {
            Distant(t => Color.Lerp(t.Background, t.Fog, 0.45f) * 0.85f), Distant(t => Color.Lerp(t.Fog, lit(t), 0.13f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.32f)),
            Distant(t => Color.Lerp(t.Fog, lit(t), 0.55f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.85f))
        };

        // ---------------------------------------------------------------- the clamp

        /// <summary>An eight-sided clamp of girders, four rocks held in its jaws round the outside of it, and the first of the lines made fast there.</summary>
        async void Clamp()
        {
            Transform g = Node("Clamp", Vector3.zero);
            Material steel = Steel(0.72f), dark = Steel(0.42f), rock = Ground(0.5f, 10f);
            const float corner = 17.6f;
            Vector3 At(int i, float z) => Around((i + 0.5f) * Tunnel.TwoPi / 8f, corner, z);
            Put(g, "Frame", steel, s =>
            {
                for (int i = 0; i < 8; i++)
                {
                    Lattice(s, At(i, -3f), At(i + 1, -3f), 2f, 2f, 0.5f, 5);
                    Lattice(s, At(i, 5f), At(i + 1, 5f), 2f, 2f, 0.5f, 5);
                    s.Beam(At(i, -3f), At(i, 5f), 1.6f).Beam(At(i, -3f), At(i + 1, 5f), 0.5f);
                }
            });
            Put(g, "Jaws", dark, s =>
            {
                for (int i = 0; i < 4; i++)
                {
                    // An arm out, and two bent fingers shut on the rock.
                    Quaternion q = Quaternion.Euler(0f, 0f, i * 90f + 45f);
                    Lattice(s, q * new Vector3(17.6f, 0f, 1f), q * new Vector3(27f, 0f, 1f), 3.4f, 3.4f, 0.8f, 3);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        s.Beam(q * new Vector3(25f, e * 1f, 1f), q * new Vector3(26f, e * 10.5f, 1f), 2.4f).Beam(q * new Vector3(26f, e * 10.5f, 1f), q * new Vector3(36f, e * 13.6f, 1f), 2f).Beam(q * new Vector3(36f, e * 13.6f, 1f), q * new Vector3(41f, e * 10f, 1f), 1.4f);
                        s.Rod(q * new Vector3(20f, e * 2f, 1f), q * new Vector3(26f, e * 8f, 1f), 0.8f, 8);
                    }
                }
            });
            Put(g, "Lines", dark, s => { for (int i = 0; i < 4; i++) { Quaternion q = Quaternion.Euler(0f, 0f, i * 90f); for (int k = -1; k <= 1; k++) s.Beam(q * new Vector3(17f, k * 2.4f, 2f), q * new Vector3(95f, k * 9f, 14f), 0.45f); } });
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                Part(g, "Held Rock", Crag(i + 3, 3), rock, Around(i * Mathf.PI * 0.5f + Mathf.PI * 0.25f, 37.5f, 2f), new Vector3(i * 60f, i * 90f, 0f), Vector3.one * 12.5f);
                Light(g, Around(i * Mathf.PI * 0.5f + Mathf.PI / 8f, corner, -5f), 0.8f, Green, 0.25f * i, 0.7f);
                Light(g, Around(i * Mathf.PI * 0.5f - Mathf.PI / 8f, corner, -5f), 0.8f, Green, 0.25f * i, 0.7f);
            }
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Cable Loom

        const int Lines = 8, Posts = 8;
        const float Apart = Span / Posts;
        static readonly float[] LineAt = { 12f, 27f, 42f, 151f, 168f, 185f, 262f, 280f }, LineOut = { 21f, 18.5f, 21f, 21f, 18f, 20f, 17.5f, 19f };
        readonly List<(Item It, int Line, float Pace)> buckets = new List<(Item, int, float)>();
        Item post;

        /// <summary>Where a line hangs a way along from one of its posts, 0 to 1 to the next.</summary>
        static Vector2 Hung(int line, float u)
        {
            float a = LineAt[line] * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * LineOut[line] + Vector2.down * (1.8f * 4f * u * (1f - u));
        }

        async void Loom()
        {
            Material steel = Steel(0.72f), dark = Steel(0.45f), bright = Solid(t => new Color(0.5f, 0.52f, 0.52f), 0.1f), oily = Solid(t => new Color(0.2f, 0.21f, 0.22f), 0.08f);
            Material[] rock = { Ground(0.42f, 14f), Ground(0.56f, 10f) };
            Material yellow = Solid(t => new Color(0.5f, 0.36f, 0.12f), 0.08f, Surface.Plate, 5f), window = Shine(t => new Color(1f, 0.78f, 0.46f) * 1.5f);
            for (int i = 0; i < Lines; i++)
            {
                await Slices.Breath;
                int line = i;
                float thick = i % 3 == 1 ? 0.75f : 0.5f;
                Loft("Hauling Line", Span * 0.5f, 32, r =>
                {
                    var o = new Vector2[6];
                    Vector2 c = Hung(line, Mathf.Repeat(r / 8f, 1f));
                    for (int k = 0; k < 6; k++) { float a = -k * Tunnel.TwoPi / 5f; o[k] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * thick; }
                    return o;
                }, new[] { bright, oily }, (r, e) => (r + e) % 5 < 2 ? 1 : 0, 1f);
            }
            // The posts: a comb for each lay of lines, reaching out to a rock that is bolted down to be an anchor.
            const int kinds = 4;
            var made = new Mesh[kinds][];
            for (int p = 0; p < Posts; p++)
            {
                await Slices.Breath;
                int kind = p % kinds;
                Transform t = Node("Line Post", Vector3.zero);
                Sculpt s = new Sculpt(), d = new Sculpt(), w = new Sculpt();
                for (int lay = 0; lay < 3; lay++)
                {
                    int first = lay * 3, last = Mathf.Min(first + 2, Lines - 1);
                    float a = (LineAt[first] + LineAt[last]) * 0.5f * Mathf.Deg2Rad, reach = 36f + 5f * Hash(kind, lay + 30);
                    Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), x = new Vector3(-o.y, o.x, 0f), root = o * 25f;
                    float size = 9f + 6f * Hash(p, lay + 33);
                    Part(t, "Anchor Rock", Crag((p + lay * 3) % 9, 3), rock[(p + lay) % 2], o * (reach + size * 0.72f), new Vector3(p * 80f, lay * 120f, p * 33f), Vector3.one * size);
                    Light(t, root + o * 1.6f + Vector3.back * 1.6f, 0.7f, Green, p / (float)Posts, 0.6f);
                    if (made[kind] != null) continue;
                    Lattice(s, root - x * 8f, root + x * 8f, 1.8f, 1.8f, 0.42f, 6);
                    for (int i = first; i <= last; i++)
                    {
                        Vector3 at = Hung(i, 0f), foot = root + x * Vector3.Dot(at - root, x);
                        // A saddle and its grooved wheel, on the outer side of the line.
                        s.Beam(foot, Vector3.Lerp(foot, at, 0.75f), 0.7f);
                        Vector3 hub = at + (foot - at).normalized * 1.7f;
                        d.Rod(hub - x * 0.35f, hub + x * 0.35f, 1.15f, 12).Rod(hub - x * 0.6f, hub + x * 0.6f, 0.4f, 7);
                    }
                    Lattice(s, root, o * reach, 3.4f, 3.4f, 0.6f, 4);
                    s.Beam(root - x * 7.5f, o * (reach + 3f), 0.55f).Beam(root + x * 7.5f, o * (reach + 3f), 0.55f);
                    if ((kind + lay) % 3 == 0)
                    {
                        // A winch house on the root of it, a drum in the open end, somebody at the window.
                        Vector3 h = root + o * 5f + x * 5.4f + Vector3.back * 3f;
                        d.Box(h, new Vector3(4.6f, 4.6f, 7f), Quaternion.LookRotation(Vector3.forward, o)).Rod(h - x * 2.6f + Vector3.back * 4.6f, h + x * 2.6f + Vector3.back * 4.6f, 1.5f, 12);
                        for (int k = 0; k < 3; k++) w.Box(h + Vector3.back * 3.55f + x * (k - 1) * 1.3f + o * 1.4f, new Vector3(0.9f, 0.8f, 0.1f), Quaternion.LookRotation(Vector3.forward, o));
                    }
                }
                if (made[kind] == null) made[kind] = new[] { s.Done("line post"), d.Done("line sheaves"), w.Done("winch windows") };
                Part(t, "Steel", made[kind][0], steel, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Sheaves", made[kind][1], dark, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Windows", made[kind][2], window, Vector3.zero, Vector3.zero, Vector3.one);
                Item it = Stand(t, 0f, 0f, Back + p * Apart);
                if (p == 0) post = it;
            }
            // The buckets, going to the crushers full and coming back empty.
            Sculpt pail = new Sculpt(), arm = new Sculpt(), load = new Sculpt();
            pail.Lathe(new[] { new Vector2(1.1f, -5.4f), new Vector2(1.9f, -4.6f), new Vector2(2.3f, -2.6f), new Vector2(2.5f, -2.5f) }, 10, Vector3.zero, Quaternion.identity).Lathe(new[] { new Vector2(0f, -5.4f), new Vector2(1.1f, -5.4f) }, 10, Vector3.zero, Quaternion.identity);
            await Slices.Breath;
            for (int k = -1; k <= 1; k += 2) arm.Beam(new Vector3(k * 2.5f, -3f, 0f), new Vector3(k * 1.6f, -0.6f, 0f), 0.3f).Beam(new Vector3(k * 1.6f, -0.6f, 0f), new Vector3(0f, 0.2f, 0f), 0.3f).Rod(new Vector3(-0.3f, 0.7f, k * 1.1f), new Vector3(0.3f, 0.7f, k * 1.1f), 0.6f, 9);
            arm.Box(new Vector3(0f, 0.4f, 0f), new Vector3(0.5f, 0.5f, 3.4f));
            await Slices.Breath;
            for (int k = 0; k < 7; k++) load.Lump(new Vector3((Hash(k, 40) - 0.5f) * 2.6f, -2.6f + 0.6f * Hash(k, 41), (Hash(k, 42) - 0.5f) * 2.6f), Vector3.one * 0.9f, Quaternion.Euler(k * 50f, k * 20f, 0f), 0.19f, 7, 4);
            await Slices.Breath;
            Mesh pm = pail.Done("bucket"), am = arm.Done("bucket-arm"), lm = load.Done("bucket-ore");
            // Only on lines with room below them.
            int[] on = { 0, 5, 4, 1, 0, 5, 4, 1 };
            for (int i = 0; i < on.Length; i++)
            {
                await Slices.Breath;
                Transform t = Node("Bucket", Vector3.zero);
                bool full = i % 2 == 0;
                Part(t, "Pail", pm, yellow, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Arm", am, dark, Vector3.zero, Vector3.zero, Vector3.one);
                if (full) Part(t, "Ore", lm, rock[0], Vector3.zero, Vector3.zero, Vector3.one);
                buckets.Add((Stream(t, new Vector3(0f, 0f, Back + (i + 0.4f) * Span / on.Length), default, full ? 0.8f : 1.2f), on[i], full ? 0.8f : 1.2f));
            }
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float size = 1.2f + 4.5f * Hash(i, 44) * Hash(i, 45);
                Tumble("Rock", Crag(i % 7, 2), rock[i % 2], Around(Hash(i, 46) * Tunnel.TwoPi, 30f + size + 26f * Hash(i, 47), Back + (i + 0.5f) * Span / 22f), Vector3.one * size, i + 50, 12f);
            }
        }

        float turned;
        Transform wheel;

        protected override void Moving(float dt)
        {
            foreach (var b in buckets)
            {
                Vector2 at = Hung(b.Line, Mathf.Repeat((b.It.Pos.z - post.Pos.z) / Apart, 1f));
                b.It.Pos.x = at.x;
                b.It.Pos.y = at.y + 0.2f;
            }
            turned += dt * 5f;
            if (wheel != null && wheel.gameObject.activeInHierarchy) wheel.localRotation = Quaternion.Euler(0f, 0f, turned);
        }

        /// <summary>The head wheel all the lines run to: a winding wheel the height of a tower block, turning between two leaning frames on a rock.</summary>
        Transform HeadWheel()
        {
            Transform end = Node("The Head Wheel", Vector3.zero);
            Material[] tone = Tones(t => Color.Lerp(t.Rock, new Color(0.8f, 0.8f, 0.72f), 0.55f));
            var sun = new Vector3(0.6f, 0.6f, -0.55f);
            Vector3 hub = new Vector3(0f, 10f, 0f);
            var s = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                Lattice(s, new Vector3(k * 34f, -36f, -7f), hub + new Vector3(k * 1.5f, 1f, -7f), 4.4f, 4.4f, 1.1f, 12);
                Lattice(s, new Vector3(k * 27f, -36f, 9f), hub + new Vector3(k * 1.5f, 1f, 9f), 4.4f, 4.4f, 1.1f, 12);
                for (int i = 1; i < 4; i++) { float u = i / 4f, x = Mathf.Lerp(34f, 1.5f, u) * k, y = Mathf.Lerp(-36f, 11f, u); s.Beam(new Vector3(x, y, -7f), new Vector3(x * 0.8f, y, 9f), 1f); }
                // The lines off the rim, away over both shoulders of the sky.
                for (int i = 0; i < 5; i++)
                {
                    float a = 1.25f - i * 0.16f;
                    Vector3 rim = hub + new Vector3(k * Mathf.Cos(a), Mathf.Sin(a), 0f) * 31f;
                    Cable(s, rim, new Vector3(k * 128f, 22f - i * 11f, -20f + i * 3f), 5f, 0.7f, 12);
                }
                s.Box(new Vector3(k * 40f, -34f, 0f), new Vector3(15f, 9f, 13f)).Box(new Vector3(k * 43f, -27f, 0f), new Vector3(8f, 6f, 10f));
            }
            s.Rod(hub + Vector3.back * 10f, hub + Vector3.forward * 10f, 3.6f, 14).Box(hub + new Vector3(0f, 5f, -7f), new Vector3(9f, 5f, 5f));
            Relief(end, s.Done("head frame"), new[] { tone[0], tone[1], tone[2], tone[2], tone[3] }, sun);
            Transform r = Joint(end, new Vector3(0f, -66f, 16f));
            r.localScale = new Vector3(92f, 40f, 34f);
            // The works stand in a hollow of their own shadow, and wear a pale track to either side of it.
            float Under(Vector3 p)
            {
                float house = 0f;
                for (int k = -1; k <= 1; k += 2) { float x = (p.x - k * 41f) / 14f, y = (p.y + 42f) / 9f; house = Mathf.Max(house, Mathf.Exp(-x * x - y * y)); }
                return -0.34f * house - 0.2f * Mathf.Exp(-p.x * p.x / 260f) * Mathf.InverseLerp(-60f, -38f, p.y) + 0.1f * Mathf.Exp(-(p.y + 47f + 0.1f * p.x) * (p.y + 47f + 0.1f * p.x) / 5f);
            }
            Mesh ground = Crag(33, 5, 5, 13);
            Rocky(r, ground, Stony(t => Color.Lerp(t.Rock, new Color(0.62f, 0.56f, 0.46f), 0.4f) * 0.85f), new Vector3(0.85f, 0.55f, -0.35f), Under);
            // The wheel: a grooved rim on spokes that cross, lightened with holes. It is lit from the front, so its shading may turn with it.
            wheel = Joint(end, hub);
            var w = new Sculpt();
            for (int e = -1; e <= 1; e += 2) w.Hoop(new Vector3(0f, 0f, e * 2.2f), Vector3.right, Vector3.up, 31f, 1.7f, 56, 5);
            w.Hoop(Vector3.zero, Vector3.right, Vector3.up, 27.4f, 1.2f, 48, 4).Hoop(Vector3.zero, Vector3.right, Vector3.up, 11f, 1.1f, 28, 4);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tunnel.TwoPi / 12f;
                w.Beam(Around(a, 5f, -1.5f), Around(a + 0.32f, 29.5f, -1.5f), 1.3f).Beam(Around(a, 5f, 1.5f), Around(a - 0.32f, 29.5f, 1.5f), 1.3f);
                w.Box(Around(a, 5.6f, -2f), new Vector3(2f, 2f, 2f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
            }
            Relief(wheel, w.Done("head wheel"), new[] { tone[1], tone[2], tone[3] }, new Vector3(0f, 0f, -1f), 0.1f);
            var l = new Sculpt();
            for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 12; i++) if (Hash(i, k + 50) < 0.6f) l.Box(new Vector3(k * 40f + (i % 6 - 2.5f) * 2.2f, -35.5f + i / 6 * 3f, -7f), new Vector3(1.3f, 1f, 0.3f));
            // People live down the face of it: galleries of windows let into the rock, a string of lamps on the road between them.
            const int wide = 48, tall = 16;
            var front = new float[wide, tall];
            foreach (Vector3 p in ground.vertices)
            {
                Vector3 q = Vector3.Scale(p, r.localScale) + r.localPosition;
                int i = Mathf.FloorToInt((q.x + 96f) / 4f), j = Mathf.FloorToInt((q.y + 100f) / 4f);
                if (i >= 0 && j >= 0 && i < wide && j < tall) front[i, j] = Mathf.Min(front[i, j], q.z - 40f);
            }
            void Lamp(float x, float y, float across, float up)
            {
                float z = front[Mathf.Clamp((int)((x + 96f) / 4f), 0, wide - 1), Mathf.Clamp((int)((y + 100f) / 4f), 0, tall - 1)];
                // Nothing where there is no rock to hold it.
                if (z < 0f) l.Box(new Vector3(x, y, z + 39f), new Vector3(across, up, 0.5f));
            }
            for (int g = 0; g < 7; g++)
            {
                float x = -62f + 20f * g + 6f * Hash(g, 52), y = -49f - 9f * Hash(g, 53);
                for (int i = 0; i < 9; i++) if (Hash(i, g + 54) < 0.62f) Lamp(x + (i % 5 - 2f) * 2f, y - i / 5 * 2.1f, 1.1f, 0.7f);
            }
            for (int i = 0; i < 24; i++) Lamp(-70f + 6f * i, -46f - 2.4f * Mathf.Sin(i * 0.5f), 0.5f, 0.5f);
            MeshKit.Child(end, "Windows", l.Done("wheel windows"), Distant(t => new Color(1f, 0.8f, 0.5f) * 1.3f), Vector3.zero, Vector3.zero);
            Veil day = Before(end);
            day.Glow(new Vector3(26f, 34f, -30f), new Vector3(150f, 120f, 1f), t => new Color(0.75f, 0.72f, 0.58f) * 0.16f);
            for (int g = 0; g < 4; g++) day.Glow(new Vector3(-56f + 37f * g, -52f, -33f), new Vector3(30f, 17f, 1f), t => new Color(1f, 0.74f, 0.42f) * 0.12f);
            for (int k = -1; k <= 1; k += 2) day.Glow(hub + new Vector3(k * 3f, 9f, -14f), new Vector3(8f, 8f, 1f), t => Green * 0.6f);
            return end;
        }

        // ---------------------------------------------------------------- the Broken Ground

        static Material Hot() => Skins.Of(Surface.Molten, new Color(0.1f, 0.05f, 0.045f), 7f, 0.08f, new Color(1.5f, 0.46f, 0.14f));

        /// <summary>A rock that fills the sky, with a hole bored through it big enough for the way; it has cracked along the bore, and glows there.</summary>
        async void BoredRock()
        {
            Transform g = Node("Bored Rock", Vector3.zero);
            Material[] mats = { Ground(0.42f, 17f), Ground(0.56f, 12f), Hot() };
            // Heat shows in the bore and in a few cracks running out from it.
            int Tone(float a, float r, int face)
            {
                if (face == 0) return Uneven(a * 2f, 9f) > 0.25f ? 2 : 0;
                float crack = Mathf.Abs(Mathf.Repeat(a * 5f / Tunnel.TwoPi + 0.12f * Mathf.Sin(r * 0.2f), 1f) - 0.5f);
                return crack < 0.055f && r < 46f ? 2 : Hash((int)(a * 7f), (int)(r * 0.35f)) < 0.35f ? 1 : 0;
            }
            await Slices.Breath;
            Mesh[] m = Bore((a, u) => 15.6f + 0.5f * Mathf.Sin(a * 9f + u * 5f) + 0.7f * Uneven(a, u * 2f), a => 96f, 0f, 20f, 60, 7f, 3, Tone);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (m[i] != null) Part(g, "Rock", m[i], mats[i], Vector3.zero, Vector3.zero, Vector3.one);
            // The rig that bored it, left at the mouth: a collar on three legs, its lamps red.
            Put(g, "Rig", Steel(0.5f), s =>
            {
                for (int i = 0; i < 12; i++) s.Beam(Around(i * Tunnel.TwoPi / 12f, 18.6f, -10f), Around((i + 1) * Tunnel.TwoPi / 12f, 18.6f, -10f), 2.2f);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Tunnel.TwoPi / 3f + 0.5f;
                    Lattice(s, Around(a, 18.6f, -10f), Around(a, 38f, -2f), 3.4f, 3.4f, 0.7f, 5);
                    s.Rod(Around(a - 0.3f, 18.6f, -10f), Around(a - 0.2f, 31f, 0f), 0.9f, 8).Box(Around(a, 23f, -12f), new Vector3(6f, 5f, 4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                }
            });
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Light(g, Around(i * Tunnel.TwoPi / 6f + 0.2f, 18.8f, -11.8f), 0.7f, Red, i / 6f, 0.8f);
            await Slices.Breath;
            Portal(g);
        }

        async void Broken()
        {
            Material[] rock = { Ground(0.36f, 14f), Ground(0.5f, 10f), Ground(0.62f, 8f) };
            Material hot = Hot(), steel = Steel(0.45f);
            var shell = new Mesh[4];
            var face = new Mesh[4];
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Split(i + 5, 3, out shell[i], out face[i]);
            // Rocks broken in two and drawing apart, turned so that you look into the break as you come up on them.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float r = 9f + 9f * Hash(i, 60), a = i * 2.4f + 0.3f, apart = 3f + 5f * Hash(i, 61);
                Transform t = Node("Split Rock", Vector3.zero);
                for (int e = 0; e < 2; e++)
                {
                    Transform h = Joint(t, new Vector3((e == 0 ? 0.5f : -0.5f) * apart, 0f, e * r * 0.2f));
                    h.localRotation = (e == 0 ? Quaternion.Euler(0f, -24f, 0f) : Quaternion.Euler(0f, 30f, 180f)) * Quaternion.Euler(i * 90f, 0f, 0f);
                    h.localScale = Vector3.one * r;
                    Part(h, "Shell", shell[(i + e) % 4], rock[i % 3], Vector3.zero, Vector3.zero, Vector3.one);
                    Part(h, "Break", face[(i + e) % 4], hot, Vector3.zero, Vector3.zero, Vector3.one);
                }
                Part(t, "Heat", Look.HaloCard, Look.Halo(Ember, 0.24f), new Vector3(0f, 0f, -r * 0.35f), Vector3.zero, new Vector3(r * 1.6f, r * 2.2f, 1f));
                t.localRotation = Quaternion.Euler(0f, 0f, i * 67f);
                float off = r * 1.05f + apart * 0.5f + 14.5f + 8f * Hash(i, 62);
                Stand(t, Mathf.Cos(a) * off, Mathf.Sin(a) * off, Back + (i + 0.5f) * Span / 9f);
            }
            // Splinters, all thrown the one way out from the breaking.
            for (int i = 0; i < 44; i++)
            {
                await Slices.Breath;
                float size = 0.7f + 3.4f * Hash(i, 63) * Hash(i, 64), a = Hash(i, 65) * Tunnel.TwoPi;
                Tumble("Splinter", Crag(i % 7, 1, 8, 0), i % 9 == 0 ? hot : rock[i % 3], Around(a, 13.8f + size * 1.7f + 22f * Hash(i, 66), Back + (i + 0.5f) * Span / 44f), new Vector3(size * 0.6f, size * 0.5f, size * 1.7f), i + 90, 20f);
            }
            // The machines that did it, dead at their work: a mast with its bit still in the rock, the chain gone slack.
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                float a = i * 2.51f + 1.2f, r = 8f + 3f * (i % 3);
                Transform t = Node("Dead Rig", Vector3.zero);
                Part(t, "Rock", Crag(i + 2, 3), rock[i % 2], new Vector3(0f, r * 1.2f, 0f), new Vector3(i * 50f, 0f, i * 30f), Vector3.one * r);
                Put(t, "Rig", steel, s =>
                {
                    // It stands off the near side of the rock, along the lane, leaning in.
                    Vector3 foot = new Vector3(0f, r * 1.1f, -r * 0.7f), top = new Vector3(0f, r * 1.7f, -r * 2f);
                    Lattice(s, foot, top, 2f, 2f, 0.4f, 7);
                    s.Rod(foot + (foot - top).normalized * -3f, foot + (foot - top).normalized * 3f, 1.5f, 8, 0.2f);
                    s.Box(top, new Vector3(4.6f, 3.4f, 4.6f), Quaternion.Euler(24f, 0f, 0f)).Box(top + new Vector3(0f, 2.4f, 1f), new Vector3(2f, 2f, 2.6f));
                    for (int e = -1; e <= 1; e += 2) s.Beam(top + new Vector3(e * 2f, -1f, 0f), new Vector3(e * r * 0.7f, r * 0.8f, -r * 0.55f), 0.6f).Beam(top, new Vector3(e * r * 0.75f, r * 1.9f, -r * 0.4f), 0.5f);
                    Chain(s, top + new Vector3(1f, 1f, 0f), new Vector3(3f, r * 2f, r * 0.8f), 0.5f, 1.4f);
                });
                Light(t, new Vector3(0f, r * 1.7f + 4f, -r * 2f), 0.7f, Red, i * 0.2f, i % 2 == 0 ? 0.35f : 0.9f);
                t.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                Stand(t, Mathf.Cos(a) * 15.5f, Mathf.Sin(a) * 15.5f, Back + (i + 0.3f) * Span / 5f);
            }
        }

        /// <summary>A small world broken in half, the two halves leaning away from one another and the heat of the middle of it open to space.</summary>
        Transform CrackedRock()
        {
            Transform end = Node("The Cracked Rock", Vector3.zero);
            Material[] tone = Tones(t => Color.Lerp(t.Rock, new Color(0.9f, 0.6f, 0.5f), 0.35f)), ember = { tone[0], Distant(t => new Color(0.5f, 0.13f, 0.06f)), Distant(t => new Color(0.95f, 0.34f, 0.12f)) };
            Material stone = Stony(t => Color.Lerp(t.Rock, new Color(0.8f, 0.5f, 0.42f), 0.35f) * 0.8f);
            Material heat = Ramp(t => new Color(0.05f, 0.022f, 0.022f), t => new Color(0.2f, 0.05f, 0.03f), t => new Color(0.52f, 0.13f, 0.05f), t => new Color(0.98f, 0.34f, 0.1f), t => new Color(1.25f, 0.62f, 0.26f));
            for (int e = 0; e < 2; e++)
            {
                Split(e + 31, 4, out Mesh shell, out Mesh face);
                float s = e == 0 ? 1f : -1f, r = e == 0 ? 47f : 43f;
                Transform h = Joint(end, new Vector3(s * 7.5f, e * -4f, 12f));
                Quaternion lie = Quaternion.Euler(0f, 0f, s * -13f) * (e == 0 ? Quaternion.Euler(0f, -34f, 0f) : Quaternion.Euler(0f, 34f, 180f));
                h.localRotation = lie;
                h.localScale = Vector3.one * r;
                Rocky(h, shell, stone, new Vector3(-0.35f, 0.75f, -0.5f));
                // The break: a dark crust that has begun to form on it, hot in the seams, and hotter toward the middle.
                float half = e * 7f;
                Modelling.Shade(h, face, heat, (p, n) =>
                {
                    var at = new Vector3(half, p.y, p.z);
                    float out01 = new Vector2(p.y, p.z).magnitude, seam = 1f - Mathf.Clamp01(Mathf.Abs(Modelling.Noise(at * 3.4f, 21f)) * 5f), fine = 1f - Mathf.Clamp01(Mathf.Abs(Modelling.Noise(at * 8f, 44f)) * 4f);
                    return Mathf.Clamp01(0.62f - 0.72f * out01 + 0.4f * Modelling.Noise(at * 2f, 67f)) + (0.42f * seam + 0.16f * fine) * Mathf.Clamp01(1.25f - out01 * 1.2f);
                });
            }
            // What flew out, thickest over the crack.
            for (int i = 0; i < 26; i++)
            {
                float a = Hash(i, 70) * Tunnel.TwoPi, out01 = 0.35f + 0.8f * Hash(i, 71);
                Transform b = Joint(end, new Vector3(Mathf.Cos(a) * 34f * out01 * (0.4f + Mathf.Abs(Mathf.Sin(a))), Mathf.Sin(a) * 62f * out01, -24f));
                b.localScale = Vector3.one * (0.8f + 3.4f * Hash(i, 72) * Hash(i, 73));
                b.localRotation = Quaternion.Euler(i * 40f, i * 70f, 0f);
                Relief(b, Crag(i % 7, 1, 8, 0), i % 5 == 0 ? ember : tone, new Vector3(-0.3f, 0.5f, -0.6f));
            }
            Veil v0 = Before(end);
            v0.Glow(new Vector3(0f, 0f, -34f), new Vector3(70f, 130f, 1f), t => Ember * 0.26f);
            v0.Glow(new Vector3(0f, -2f, -35f), new Vector3(24f, 74f, 1f), t => Ember * 0.34f);
            for (int i = 0; i < 4; i++) v0.Cloud(Look.CloudCard(i), true, new Vector3((i % 2 * 2 - 1) * 9f, -42f + 28f * i, -36f), new Vector3(26f, 19f, 1f), t => Ember * 0.1f);
            return end;
        }
    }
}
