using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The skeleton of something longer than a city (RSG-T150): the lane runs down inside its ribs while its spine
    /// corkscrews round the way. The ribs open and close in a slow wave that runs along the cage, small lights live on
    /// the bone and brighten in turn, other skeletons lie farther out among ribs like mountains, and a skull with its
    /// jaw hanging open waits at the end. The stage's Rock colours the bone, its Accent the life on it.
    /// </summary>
    public sealed class Bones : Wayside
    {
        const int Joints = 36, Turns = 2, Glows = 6, Fish = 42;
        const float SpineRadius = 21f, Widest = 27f;    // how far a rib swings open, in degrees
        const float Ahead = 98f;                        // the skull: near enough that the fog leaves it a face

        struct Pair { public Item At; public Transform Left, Right; public float Late; }
        readonly List<Pair> cage = new List<Pair>();
        readonly Material[] bone = new Material[3], life = new Material[Glows];
        readonly Item[] fish = new Item[Fish];
        readonly Vector3[] swim = new Vector3[Fish];    // angle, radius, how fast round
        Material crust, marrow, ember;
        Transform skull, jaw;
        Color glow, eyes;

        protected override void Raise()
        {
            for (int i = 0; i < bone.Length; i++)
            {
                float k = 0.95f + i * 0.17f;
                bone[i] = Paint(t => t.Rock * k, 0.3f, Surface.Rock, 10f);
            }
            for (int i = 0; i < Glows; i++) life[i] = Shine(t => t.Accent);
            crust = Paint(t => Color.Lerp(t.Rock * 0.6f, Shift(t.Accent, 0.06f, 0.8f, 0.4f), 0.45f), 0.15f, Surface.Hide, 6f);
            marrow = Paint(t => Color.Lerp(t.Rock * 0.3f, t.Accent, 0.4f) * 0.8f, 0.4f);
            Cage();
            Ranges();
            Others();
            Litter();
            Shoal();
            Skull();
        }

        // ---------------------------------------------------------------- the cage

        void Cage()
        {
            float step = Span / Joints, turn = 360f * Turns / Joints;
            float across = 2f * SpineRadius * Mathf.Sin(turn * 0.5f * Mathf.Deg2Rad), chord = Mathf.Sqrt(across * across + step * step);
            Quaternion along = Quaternion.LookRotation(new Vector3(-across, 0f, step));   // the spine climbs round as it goes
            Mesh[] joint = new Mesh[2];
            for (int i = 0; i < joint.Length; i++) joint[i] = Vertebra(chord, i == 0);
            Mesh disc = new Sculpt().Lathe(new[] { new Vector2(0f, -0.9f), new Vector2(2.1f, -0.7f), new Vector2(2.5f, 0f), new Vector2(2.1f, 0.7f), new Vector2(0f, 0.9f) }, 12, new Vector3(0f, 0f, chord * 0.5f), Quaternion.Euler(90f, 0f, 0f)).Done("disc");
            // Whole ribs, short ones and snapped ones, each made for both sides.
            const int kinds = 4;
            var rib = new Mesh[kinds, 2];
            var lights = new Mesh[kinds, 2];
            var shells = new Mesh[kinds, 2];
            for (int k = 0; k < kinds; k++)
                for (int s = 0; s < 2; s++) rib[k, s] = Rib(k, s == 0 ? -1 : 1, out lights[k, s], out shells[k, s]);

            for (int i = 0; i < Joints; i++)
            {
                Transform n = Node("Joint", Vector3.zero);
                Material b = bone[i % 3], l = life[i % Glows];
                Transform v = Part(n, "Vertebra", joint[i % 5 == 2 ? 1 : 0], b, new Vector3(0f, SpineRadius, 0f), Vector3.zero, Vector3.one);
                v.localRotation = along;
                Part(v, "Disc", disc, marrow, Vector3.zero, Vector3.zero, Vector3.one);
                Transform[] pair = new Transform[2];
                for (int s = 0; s < 2; s++)
                {
                    int roll = (i * 7 + s * 5) % 12, kind = roll < 6 ? 0 : roll < 9 ? 1 : roll < 11 ? 2 : 3;
                    Transform r = new GameObject("Rib").transform;
                    r.SetParent(n, false);
                    r.localPosition = Hinge(s == 0 ? -1 : 1);
                    Part(r, "Bone", rib[kind, s], b, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(r, "Life", lights[kind, s], l, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(r, "Shells", shells[kind, s], crust, Vector3.zero, Vector3.zero, Vector3.one);
                    pair[s] = r;
                }
                float z = Back + (i + 0.5f) * step;
                Item it = Lay(n, new Vector3(0f, 0f, z), Quaternion.Euler(0f, 0f, i * turn));
                cage.Add(new Pair { At = it, Left = pair[0], Right = pair[1], Late = Random.Range(-0.25f, 0.25f) });
            }
        }

        internal static Vector3 Hinge(int side) => new Vector3(side * 2f, SpineRadius - 1.2f, 0f);

        /// <summary>One vertebra, its hole along z and its fin outward along y: a waisted drum, two wings and a raked fin.</summary>
        internal static Mesh Vertebra(float len, bool whole)
        {
            var s = new Sculpt();
            float h = len * 0.41f;
            Quaternion q = Quaternion.Euler(90f, 0f, 0f);
            s.Lathe(new[] { new Vector2(0f, -h), new Vector2(2.3f, -h), new Vector2(2.75f, -h * 0.86f), new Vector2(2.2f, -h * 0.55f), new Vector2(1.75f, 0f), new Vector2(2.2f, h * 0.55f), new Vector2(2.75f, h * 0.86f), new Vector2(2.3f, h), new Vector2(0f, h) }, 12, Vector3.zero, q);
            // The fin, thin and leaning back, snapped off on some.
            var p = new List<Vector3>();
            var r = new List<float>();
            int n = whole ? 8 : 5;
            for (int i = 0; i < n; i++)
            {
                float u = i / 7f;
                p.Add(new Vector3(0f, 1.2f + u * 10.5f, u * u * 5.5f - 0.6f));
                r.Add(whole ? 1.5f * Mathf.Pow(1f - u, 0.7f) : 1.5f - u * 0.7f);
            }
            s.Tube(p, r, 7, 0.45f);
            for (int k = -1; k <= 1; k += 2)
            {
                s.Tube(new[] { new Vector3(k * 1.2f, 0.6f, 0f), new Vector3(k * 3.4f, 1.6f, 0.6f), new Vector3(k * 5.6f, 3.2f, 1.7f), new Vector3(k * 7.2f, 5.4f, 3.2f) }, new[] { 1.1f, 0.9f, 0.62f, 0f }, 7, 0.6f);
                // The knuckle the rib turns on, and the horns that lock into the next one.
                s.Lump(new Vector3(k * 2.3f, -0.9f, 0f), new Vector3(1.35f, 1.35f, 1.6f), Quaternion.identity, 0.03f, 12, 8);
                s.Tube(new[] { new Vector3(k * 1.2f, 1.8f, h * 0.3f), new Vector3(k * 1.5f, 2.9f, h * 0.9f), new Vector3(k * 1.3f, 3.2f, h * 1.5f) }, new[] { 0.7f, 0.5f, 0f }, 6);
            }
            return s.Done("vertebra");
        }

        /// <summary>The middle line of a rib, measured from its hinge; u runs from the spine to where a whole one would end.</summary>
        static Vector3 Line(float u, int side)
        {
            float a = Mathf.Lerp(84f, -83f, u) * Mathf.Deg2Rad;
            float r = Mathf.Lerp(SpineRadius - 1.2f, 16.6f, Mathf.SmoothStep(0f, 1f, u * 1.5f)) + 1.1f * Mathf.Sin(u * Mathf.PI);
            return new Vector3(side * Mathf.Cos(a) * r, Mathf.Sin(a) * r, -5f * Mathf.Sin(u * 2.4f) * u) - Hinge(side);
        }

        internal static Mesh Rib(int kind, int side, out Mesh lights, out Mesh shells)
        {
            float end = kind == 0 ? 1f : kind == 1 ? 0.8f : kind == 2 ? 0.52f : 0.3f;
            bool snapped = kind >= 2;
            int n = Mathf.Max(8, Mathf.RoundToInt(22 * end));
            var p = new Vector3[n];
            var r = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f);
                p[i] = i == 0 ? Vector3.zero : Line(u * end, side);
                r[i] = snapped ? Mathf.Lerp(1.45f, 1f, u) : 1.45f * Mathf.Pow(1f - u, 0.55f) * (0.86f + 0.14f * Mathf.Cos(u * 9f));
            }
            var s = new Sculpt().Tube(p, r, 9, 0.72f);
            if (snapped)    // splinters where it broke
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Tunnel.TwoPi / 5f;
                    Vector3 on = (p[n - 1] - p[n - 2]).normalized, off = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.5f;
                    off = Vector3.ProjectOnPlane(off + Vector3.forward * Mathf.Sin(a) * 0.4f, on);
                    s.Tube(new[] { p[n - 1] + off - on * 0.8f, p[n - 1] + off * 1.1f + on * 0.7f, p[n - 1] + off * 1.2f + on * (1.6f + i % 3 * 0.9f) }, new[] { 0.42f, 0.28f, 0f }, 5);
                }

            // A creeping thread with buds along the inside of the bone, and tufts reaching off it.
            var g = new Sculpt();
            var c = new Sculpt();
            int m = Mathf.RoundToInt(26 * end);
            var vine = new List<Vector3>();
            var thin = new List<float>();
            float from = kind == 0 ? side > 0 ? 0.1f : 0.36f : 0.2f;
            for (int i = 1; i < m - 1; i++)
            {
                float u = i / (m - 1f), wide = Mathf.Lerp(r[(int)(u * (n - 1))], r[Mathf.Min((int)(u * (n - 1)) + 1, n - 1)], 0.5f);
                Vector3 at = Line(u * end, side), inward = -(at + Hinge(side));
                inward.z = 0f;
                inward.Normalize();
                Vector3 face = at + inward * wide * 0.86f + Vector3.back * wide * (0.35f + 0.3f * Mathf.Sin(i * 1.3f));
                // The thread comes and goes, so that it never reads as a hoop drawn round the way.
                if (u > from && u < from + 0.34f) { vine.Add(face); thin.Add(vine.Count == 1 ? 0f : 0.11f); }
                if (i % 3 == 0) g.Lump(face, Vector3.one * Random.Range(0.24f, 0.46f) * Mathf.Lerp(1f, 0.6f, u), Quaternion.identity, 0f, 6, 4);
                if (i % 4 == 1)
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 way = (Vector3.back * 1.2f + inward * Random.Range(-0.2f, 0.5f) + new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * 0.8f).normalized;
                        float len = Random.Range(0.9f, 2f);
                        c.Tube(new[] { face, face + way * len * 0.6f, face + way * len + Vector3.down * 0.15f }, new[] { 0.12f, 0.08f, 0f }, 4);
                        g.Lump(face + way * len, Vector3.one * 0.15f, Quaternion.identity, 0f, 5, 3);
                    }
                if (i % 2 == 0 && u < 0.7f)
                    for (int k = 0; k < 2; k++)
                        c.Lump(at + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0f) - inward * wide * 0.2f + Vector3.back * wide * 0.66f, Vector3.one * Random.Range(0.22f, 0.55f), Quaternion.Euler(k * 40f, i * 30f, 0f), 0.2f, 6, 4);
            }
            if (vine.Count > 2) { thin[thin.Count - 1] = 0f; g.Tube(vine, thin, 4); }
            lights = g.Done("rib-life");
            shells = c.Done("rib-shells");
            return s.Done("rib");
        }

        // ---------------------------------------------------------------- farther out

        /// <summary>Ribs as long as mountains, standing up out of the dark on both sides.</summary>
        void Ranges()
        {
            Material far = Paint(t => Color.Lerp(t.Rock * 0.62f, t.Fog, 0.35f), 0.16f);
            var kinds = new Mesh[3];
            for (int k = 0; k < kinds.Length; k++)
            {
                var p = new List<Vector3>();
                var r = new List<float>();
                float tall = 166f + k * 14f, lean = 20f + k * 7f;
                for (int i = 0; i <= 20; i++)
                {
                    float u = i / 20f;
                    p.Add(new Vector3(Mathf.Sin(u * 2.5f) * 16f - u * u * lean, -132f + u * tall, Mathf.Sin(u * 2f) * 7f));
                    r.Add(4.8f * Mathf.Pow(1f - u, 0.6f) * Mathf.Clamp01(u * 5f));
                }
                kinds[k] = new Sculpt().Tube(p, r, 9, 0.6f).Done("great-rib");
            }
            const int n = 22;
            for (int i = 0; i < n; i++)
            {
                int s = i % 2 == 0 ? 1 : -1;
                float out_ = 44f + (i / 2 % 3) * 12f;
                Lay("Great Rib", kinds[i % 3], far, new Vector3(s * out_, Random.Range(-8f, 4f), Back + (i + 0.5f) * Span / n), Quaternion.Euler(0f, s > 0 ? Random.Range(-14f, 14f) : 180f + Random.Range(-14f, 14f), 0f), Vector3.one);
            }
        }

        /// <summary>The others that fell here: whole small skeletons drifting at every angle.</summary>
        void Others()
        {
            Mesh a = Beast(0, out Mesh al), b = Beast(1, out Mesh bl);
            float[] angle = { 0.35f, 2.5f, 3.9f, 5.4f, 1.35f, 3.1f, 4.7f };
            for (int i = 0; i < angle.Length; i++)
            {
                Transform t = Node("Beast", Vector3.zero);
                Part(t, "Bone", i % 2 == 0 ? a : b, bone[i % 2], Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Life", i % 2 == 0 ? al : bl, life[i % Glows], Vector3.zero, Vector3.zero, Vector3.one);
                t.localScale = Vector3.one * (0.8f + i % 3 * 0.2f);
                Lay(t, Around(angle[i], 42f + i % 3 * 7f, Back + (i + 0.5f) * Span / angle.Length), Quaternion.Euler(i * 23f % 40f - 20f, 180f + (i * 61f) % 70f - 35f, i * 67f % 90f - 45f));
            }
        }

        static Mesh Beast(int kind, out Mesh lights)
        {
            var s = new Sculpt();
            var g = new Sculpt();
            const int n = 34;
            float len = kind == 0 ? 58f : 66f, sway = kind == 0 ? 3f : 7f;
            Vector3 At(float u) => new Vector3(Mathf.Sin(u * 5f) * sway * 0.6f, Mathf.Sin(u * 4f + 0.6f) * sway, (0.42f - u) * len);
            var p = new Vector3[n];
            var r = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f);
                p[i] = At(u);
                r[i] = 0.95f * Mathf.Pow(1f - u, 0.6f) * (i % 2 == 0 ? 1f : 0.6f);
                if (i > 0 && i < n - 4) s.Tube(new[] { p[i], p[i] + new Vector3(0f, 2.6f * (1f - u) + 0.5f, -1f) }, new[] { 0.45f * (1f - u) + 0.1f, 0f }, 4);
                if (i % 3 == 1) g.Lump(p[i] + Vector3.down * (r[i] + 0.1f), Vector3.one * 0.42f, Quaternion.identity, 0f, 5, 3);
            }
            s.Tube(p, r, 6);
            int ribs = kind == 0 ? 13 : 19;
            for (int i = 0; i < ribs; i++)
            {
                float v = i / (ribs - 1f), size = (kind == 0 ? 6.4f : 4.4f) * (0.45f + 0.55f * Mathf.Sin((v * 0.8f + 0.2f) * Mathf.PI));
                Vector3 c = At(0.08f + v * (kind == 0 ? 0.42f : 0.62f));
                for (int k = -1; k <= 1; k += 2)
                {
                    var q = new Vector3[8];
                    var w = new float[8];
                    for (int j = 0; j < 8; j++)
                    {
                        float a = Mathf.Lerp(80f, -70f, j / 7f) * Mathf.Deg2Rad;
                        q[j] = c + new Vector3(k * Mathf.Cos(a) * size, (Mathf.Sin(a) - 1f) * size * 1.15f, -j * 0.45f);
                        w[j] = 0.36f * Mathf.Pow(1f - j / 7f, 0.5f);
                    }
                    s.Tube(q, w, 5);
                }
            }
            // The head: a long low skull, two jaw bones and a dark-lit eye; then a flipper's fingers either side.
            Vector3 h = At(0f) + new Vector3(0f, 0.2f, 3f);
            s.Lump(h, new Vector3(3f, 2.4f, 4f), Quaternion.identity, 0.1f, 9, 6);
            s.Tube(new[] { h + new Vector3(0f, 0.2f, 1f), h + new Vector3(0f, -0.1f, 6f), h + new Vector3(0f, -1.2f, 12f) }, new[] { 2f, 1.3f, 0f }, 7, 0.6f);
            for (int k = -1; k <= 1; k += 2)
            {
                s.Tube(new[] { h + new Vector3(k * 2.5f, -1f, -1f), h + new Vector3(k * 2.8f, -4f, 3f), h + new Vector3(k * 1.6f, -5f, 7.5f), h + new Vector3(0f, -4.8f, 10.5f) }, new[] { 0.7f, 0.65f, 0.5f, 0f }, 6);
                g.Lump(h + new Vector3(k * 2.55f, 0.4f, 1.5f), new Vector3(0.55f, 0.6f, 0.6f), Quaternion.identity, 0f, 6, 4);
                Vector3 f = At(0.14f) + new Vector3(k * 4f, -5f, 0f);
                for (int j = 0; j < 4; j++)
                    s.Tube(new[] { f, f + new Vector3(k * (4f + j), -2f - j * 0.4f, -1f - j * 1.6f), f + new Vector3(k * (7f + j * 0.6f), -4.6f, -4f - j * 2.6f) }, new[] { 0.5f, 0.36f, 0f }, 5);
            }
            lights = g.Done("beast-life");
            return s.Done("beast");
        }

        /// <summary>Loose bones turning over slowly between the cage and the rest.</summary>
        void Litter()
        {
            Mesh joint = Vertebra(8f, false);
            Mesh limb = new Sculpt().Tube(new[] { Vector3.left * 6f, Vector3.left * 4.4f, Vector3.zero, Vector3.right * 4.4f, Vector3.right * 6f }, new[] { 1.2f, 0.8f, 0.6f, 0.85f, 1.3f }, 8)
                .Lump(new Vector3(-6.2f, 0.7f, 0f), Vector3.one * 1.25f, Quaternion.identity, 0.05f).Lump(new Vector3(-6.2f, -0.7f, 0f), Vector3.one * 1.15f, Quaternion.identity, 0.05f)
                .Lump(new Vector3(6.2f, 0f, 0f), Vector3.one * 1.6f, Quaternion.identity, 0.05f).Done("limb");
            for (int i = 0; i < 26; i++)
            {
                Vector3 spin = new Vector3(Random.Range(-9f, 9f), Random.Range(-9f, 9f), Random.Range(-9f, 9f));
                Stream("Loose Bone", i % 2 == 0 ? joint : limb, bone[i % 3], Around(i * 2.4f, Random.Range(37f, 50f), Back + (i + 0.5f) * Span / 26f), new Vector3(i * 50f, i * 80f, i * 30f), Vector3.one * Random.Range(0.35f, 0.75f), spin);
            }
        }

        /// <summary>Slips of light that swim round the way, in and out between the ribs.</summary>
        void Shoal()
        {
            Mesh body = new Sculpt().Tube(new[] { new Vector3(0f, 0f, -1.7f), new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, 1f) }, new[] { 0f, 0.13f, 0.2f, 0f }, 5, 0.6f).Done("lantern-fish");
            for (int i = 0; i < Fish; i++)
            {
                int school = i / 7;
                swim[i] = new Vector3(school * 2.1f + Random.Range(-0.3f, 0.3f), 14.6f + school % 3 * 3.6f + Random.Range(-0.8f, 0.8f), school % 2 == 0 ? 0.22f : -0.17f);
                fish[i] = Lay("Lantern Fish", body, life[school % Glows], new Vector3(0f, 0f, Back + (school + 0.5f) * Span / 6f + Random.Range(-9f, 9f)), Quaternion.identity, Vector3.one * Random.Range(0.8f, 1.4f));
                fish[i].Mul = 0.86f;
            }
        }

        // ---------------------------------------------------------------- the skull

        void Skull()
        {
            Material pale = Far(Paint(t => Color.Lerp(t.Fog, t.Rock, 0.8f), 0.75f));
            Material dark = Far(Paint(t => Color.Lerp(t.Background, t.Fog, 0.35f) * 0.7f, 0f));
            ember = Far(Shine(t => t.Accent * 1.6f));
            skull = Node("Skull", Vector3.zero);
            skull.localScale = Vector3.one * 0.87f;
            jaw = new GameObject("Jaw").transform;
            jaw.SetParent(skull, false);
            jaw.localPosition = new Vector3(0f, 6f, 10f);

            Transform head = new GameObject("Head").transform;    // lifted clear of the way, which runs in under the teeth
            head.SetParent(skull, false);
            head.localPosition = new Vector3(0f, 14f, 0f);
            head.localScale = Vector3.one * 0.84f;

            Part(head, "Face", Face(), pale, Vector3.zero, Vector3.zero, Vector3.one);
            var s = new Sculpt();
            var d = new Sculpt();
            var e = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                // Deep eyes with an ember at the back, slit nostrils, swept horns of bone and arched cheeks.
                d.Lump(new Vector3(k * 14.5f, 31f, -9f), new Vector3(7.2f, 6f, 5f), Quaternion.Euler(0f, 0f, k * 16f), 0.04f, 12, 8);
                e.Lump(new Vector3(k * 13.6f, 30.4f, -14f), new Vector3(1.5f, 1.5f, 0.8f), Quaternion.identity, 0f, 9, 6);
                d.Lump(new Vector3(k * 3f, 18.5f, -20f), new Vector3(1.5f, 3.8f, 2.4f), Quaternion.Euler(0f, 0f, k * -14f), 0.04f, 9, 6);
                s.Tube(new[] { new Vector3(k * 3.5f, 35f, -17.5f), new Vector3(k * 11f, 39f, -16f), new Vector3(k * 20f, 38f, -12f), new Vector3(k * 27f, 33f, -5f) }, new[] { 1.6f, 2.5f, 2.4f, 0f }, 8);
                s.Tube(new[] { new Vector3(k * 18f, 47f, -4f), new Vector3(k * 29f, 53f, 0f), new Vector3(k * 40f, 52f, 5f), new Vector3(k * 50f, 43f, 9f), new Vector3(k * 55f, 30f, 10f) }, new[] { 4.6f, 3.8f, 2.8f, 1.6f, 0f }, 9);
                s.Tube(new[] { new Vector3(k * 15f, 22f, -13f), new Vector3(k * 24f, 20f, -8f), new Vector3(k * 30f, 14f, 1f), new Vector3(k * 31f, 3f, 8f), new Vector3(k * 32f, -9f, 12f) }, new[] { 1.8f, 2.6f, 2.8f, 2.6f, 2.2f }, 8);
                for (int i = 0; i < 7; i++)
                {
                    float x = 1.8f + i * 2.5f, len = i == 2 ? 11f : 6.5f - i * 0.45f;
                    Vector3 root = new Vector3(k * x, 13.2f + x * x * 0.008f, -19f + x * x * 0.045f);
                    s.Tube(new[] { root, root + new Vector3(0f, -len * 0.5f, -0.9f), root + new Vector3(k * -0.3f, -len, 0.6f) }, new[] { 1.15f, 0.85f, 0f }, 6);
                }
            }
            for (int i = 0; i < 6; i++) s.Tube(new[] { new Vector3(0f, 44f + i * 3.4f, -13f + i * i * 0.65f), new Vector3(0f, 50f + i * 3.9f, -12.5f + i * i * 0.9f) }, new[] { 1.7f, 0f }, 5);   // a crest
            Part(head, "Ridges", s.Done("skull-ridges"), pale, Vector3.zero, Vector3.zero, Vector3.one);
            Part(head, "Hollows", d.Done("skull-hollows"), dark, Vector3.zero, Vector3.zero, Vector3.one);
            Part(head, "Embers", e.Done("skull-embers"), ember, Vector3.zero, Vector3.zero, Vector3.one);

            var j = new Sculpt();
            var arc = new List<Vector3>();
            var fat = new List<float>();
            for (int i = 0; i <= 20; i++)
            {
                float a = Mathf.Lerp(0f, Mathf.PI, i / 20f), deep = Mathf.Max(0f, Mathf.Sin(a));
                arc.Add(new Vector3(Mathf.Cos(a) * Mathf.Lerp(27f, 21f, deep), -34f * Mathf.Pow(deep, 0.7f), -27f * deep));
                fat.Add(2.4f + deep * 1.5f);
                if (i < 3 || i > 17) continue;
                Vector3 root = arc[i] + new Vector3(0f, fat[i] * 0.7f, 0f);
                float len = i == 7 || i == 13 ? 9.5f : 5f;
                j.Tube(new[] { root, root + new Vector3(0f, len * 0.5f, -0.6f), root + new Vector3(0f, len, 0.8f) }, new[] { 1.1f, 0.8f, 0f }, 6);
            }
            j.Tube(arc, fat, 9);
            Part(jaw, "Mandible", j.Done("mandible"), pale, Vector3.zero, Vector3.zero, Vector3.one);
        }

        /// <summary>The front of the skull carved out of one curved sheet: domed crown, sunk eyes, long muzzle.</summary>
        static Mesh Face()
        {
            const int nx = 34, ny = 30;
            var s = new Sculpt();
            Vector3 P(int i, int k)
            {
                float u = i / (float)nx * 2f - 1f, v = k / (float)ny;
                float y = Mathf.Lerp(12.5f, 60f, v);
                // Half width: a blunt muzzle, wide at the cheeks and brow, closing over the crown.
                float w = v < 0.45f ? Mathf.Lerp(15f, 26f, Mathf.SmoothStep(0f, 1f, v / 0.45f)) : 26f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((v - 0.45f) / 0.55f, 2.4f)));
                float x = Mathf.Sin(u * Mathf.PI * 0.5f) * w, side = Mathf.Cos(u * Mathf.PI * 0.5f);
                float z = 9f - side * Mathf.Lerp(27f, 21f, v) * (1f - 0.55f * v * v * v);
                float Dent(float cx, float cy, float rx, float ry, float deep) { float q = (x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry); return deep * Mathf.Exp(-q * q); }
                z += Dent(14.5f, 31f, 8.6f, 7.2f, 11f) + Dent(-14.5f, 31f, 8.6f, 7.2f, 11f) + Dent(0f, 18.5f, 5.4f, 5f, 3.4f) + Dent(20f, 45f, 5f, 8f, 3f) + Dent(-20f, 45f, 5f, 8f, 3f);
                z -= Dent(0f, 27f, 4.2f, 9f, 2.6f);
                return new Vector3(x, y, z);
            }
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < ny; k++) s.Face(P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1), new Vector3(P(i, k).x * 0.3f, 0f, -20f));
            return s.Done("skull-face");
        }

        /// <summary>Marked as standing far off while still being the material the palette paints.</summary>
        static Material Far(Material m) { m.renderQueue = SkyDome.Landmark(m).renderQueue; return m; }

        // ---------------------------------------------------------------- motion

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            glow = Color.Lerp(t.Accent, Color.white, 0.12f);
            eyes = t.Accent * 1.6f;
        }

        protected override void Live(float dt, float speed)
        {
            foreach (Pair p in cage)
            {
                // A slow swell runs down the cage towards you, each rib a little after the one ahead of it.
                float w = 0.5f + 0.5f * Mathf.Sin(Clock * 0.95f + p.At.Pos.z * 0.055f + p.Late), open = Widest * w * w * (3f - 2f * w);
                p.Left.localRotation = Quaternion.Euler(0f, 0f, -open);
                p.Right.localRotation = Quaternion.Euler(0f, 0f, open);
            }
            for (int i = 0; i < Glows; i++)
            {
                float b = 0.5f + 0.5f * Mathf.Sin(Clock * 1.9f + i * Tunnel.TwoPi / Glows);
                Set(life[i], glow * (0.55f + 0.75f * b * b));
            }
            for (int i = 0; i < Fish; i++)
            {
                Vector3 s = swim[i];
                float a = s.x + Clock * s.z, r = s.y + Mathf.Sin(Clock * 1.1f + i) * 0.7f;
                Vector3 at = Around(a, r, fish[i].Pos.z);
                fish[i].Pos = at;
                Vector3 way = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f) * (s.z * r) + Vector3.forward * 4f;
                Rest(fish[i], Quaternion.LookRotation(way) * Quaternion.Euler(0f, Mathf.Sin(Clock * 9f + i * 1.7f) * 13f, 0f));
            }
            Horizon(skull, Ahead);
            skull.localPosition = Rail.Bend(Ahead) + Vector3.forward * Ahead;     // right on the way, so that you make for its mouth
            skull.localRotation = Heading(Ahead) * Quaternion.Euler(Mathf.Sin(Clock * 0.31f) * 2f, Mathf.Sin(Clock * 0.23f) * 5f, Mathf.Sin(Clock * 0.27f) * 3f);
            jaw.localRotation = Quaternion.Euler(-4f + Mathf.Sin(Clock * 0.5f) * 5f, 0f, 0f);
            Set(ember, eyes * (0.8f + 0.3f * Mathf.Sin(Clock * 1.4f)));
        }
    }
}
