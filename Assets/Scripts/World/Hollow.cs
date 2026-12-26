using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What the places under the ground and under the leaves share (RSG-T270): walls and floors lofted from a line, limbs that keep
    /// out of the lane by themselves, drifting mist and motes, and a far wall with a hole in it for a landmark to stand in.
    /// Everything on a node is given in the rail's own measure, so its distance from the lane is plain.
    /// </summary>
    public abstract class Hollow : StagePlace
    {
        protected const float Period = Span * 0.5f;
        const float Least = 14f, MoteTall = 60f;

        sealed class Soft { public Item It; public MeshRenderer R; public Func<Theme, Color> Mix; public float Strength, Rate, Seed; public bool Gas; public Transform Rises; }
        readonly List<Soft> softs = new List<Soft>();
        Material ray, cloud;
        Material Ray => ray != null ? ray : ray = Look.Halo(Color.white, 1f);
        Material Mist => cloud != null ? cloud : cloud = Look.Cloud(Color.white, false);

        // ---------------------------------------------------------------- colour

        /// <summary>One stuff in several tones, dark to light.</summary>
        protected Material[] Tones(Func<Theme, Color> mix, float dark, float light, Surface surface, float tile, int count = 4, float emission = 0.1f)
        {
            var m = new Material[count];
            for (int i = 0; i < count; i++) { float k = Mathf.Lerp(dark, light, i / (count - 1f)); m[i] = Solid(t => mix(t) * k, emission, surface, tile); }
            return m;
        }

        static Texture mottle;

        /// <summary>
        /// Something grown: mottled like a mushroom, with the hide's cells only as a faint fine relief and no shine. The hide itself is
        /// drawn in pale cells with a gloss on every one, which over a whole floor or trunk outshines whatever stands before it.
        /// </summary>
        protected Material Felt(Func<Theme, Color> mix, float emission, float tile, float relief = 0.35f)
        {
            if (mottle == null) mottle = Skins.Of(Surface.Rock, Color.gray, 1f).GetTexture("_Pattern");
            Material m = Solid(mix, emission, Surface.Hide, tile);
            m.SetTexture("_Pattern", mottle);
            m.SetFloat("_Relief", relief);
            m.SetFloat("_Gloss", 0.04f);
            m.SetFloat("_Calm", 3f);
            return m;
        }

        protected Material[] Felts(Func<Theme, Color> mix, float dark, float light, float tile, int count = 4)
        {
            var m = new Material[count];
            for (int i = 0; i < count; i++) { float k = Mathf.Lerp(dark, light, i / (count - 1f)); m[i] = Felt(t => mix(t) * k, 0.1f, tile); }
            return m;
        }

        /// <summary>A landmark's tones, from the haze it stands in to its own colour in the light.</summary>
        protected Material[] FarTones(Func<Theme, Color> lit, int count = 6, float haze = 0.6f)
        {
            var m = new Material[count];
            for (int i = 0; i < count; i++) { float u = i / (count - 1f); m[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, haze), lit(t), u * u)); }
            return m;
        }

        // ---------------------------------------------------------------- long pieces

        /// <summary>The walls of a hollow, from one angle clockwise to another. at gives a point for an angle and a place along, 0 to a whole turn.</summary>
        protected void Shell(string name, int points, int rows, float from, float to, Func<float, float, Vector2> at, Material[] mats, Func<int, float, int> tone)
        {
            float A(int i) => Mathf.Lerp(from, to, i / (points - 1f)) * Mathf.Deg2Rad;
            Long(name, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows;
                var p = new Vector2[points];
                for (int i = 0; i < points; i++) p[i] = Kept(at(A(i) + (i == 0 || i == points - 1 ? 0f : 0.035f * Mathf.Sin(u * 2f + i * 1.7f)), u));
                return p;
            }, mats, e => tone(e, A(e)), -1f);
        }

        /// <summary>Ground from side to side; one stuff all over, so that only the light draws its shape.</summary>
        protected void Ground(string name, float half, int points, int rows, Func<float, float, float> height, Material mat)
        {
            float gap = half * 2f / (points - 1f);
            Long(name, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows;
                var p = new Vector2[points];
                for (int i = 0; i < points; i++)
                {
                    float x = i * gap - half + (i == 0 || i == points - 1 ? 0f : gap * (0.24f * Mathf.Sin(u * 2f + i * 1.3f) + 0.14f * Mathf.Sin(u * 5f - i)));
                    p[i] = new Vector2(x, height(x, u));
                }
                return p;
            }, new[] { mat }, e => 0, 1f);
        }

        /// <summary>The beds in a wall, broad and near one another in tone: which of four, for an angle round the hollow.</summary>
        protected static int Bed(float a) => 1 + (Mathf.Sin(a * 4f + 1.3f) > 0.15f ? 1 : 0);

        protected void Long(string name, int rows, Func<int, Vector2[]> line, Material[] mats, Func<int, int> tone, float side)
            => Smooth(Array.ConvertAll(Loft(name, Period, rows, line, mats, (r, e) => tone(e), side), l => l.Mesh));

        static Vector2 Kept(Vector2 p) { float r = p.magnitude; return r >= Least ? p : r < 0.01f ? Vector2.down * Least : p * (Least / r); }

        /// <summary>How far along a long piece, 0 to a whole turn, a streamed thing's place is.</summary>
        protected static float Turn(float z) => (z - Back) / Period * Tunnel.TwoPi;

        // ---------------------------------------------------------------- solids

        /// <summary>A point moved straight out until something this thick round it leaves the lane free.</summary>
        protected static Vector3 Out(Vector3 p, float thick)
        {
            float r = ((Vector2)p).magnitude, least = Least + thick;
            if (r >= least) return p;
            Vector2 way = r < 0.01f ? Vector2.down : (Vector2)p / r;
            return new Vector3(way.x * least, way.y * least, p.z);
        }

        /// <summary>A root, a strand, a trunk or a tooth of stone: it wanders from a to b and stays out of the lane.</summary>
        protected static void Limb(Sculpt s, Vector3 a, Vector3 b, float thick, float thin, int seed, float wander = 0.6f, int bits = 7, int sides = 7, Vector3 sag = default)
        {
            var p = new Vector3[bits + 1];
            var r = new float[bits + 1];
            for (int i = 0; i <= bits; i++)
            {
                float u = i / (float)bits, free = Mathf.Sin(u * Mathf.PI);
                r[i] = Mathf.Lerp(thick, thin, u) * (0.92f + 0.16f * Hash(i, seed + 7));
                p[i] = Vector3.Lerp(a, b, u) + sag * (4f * u * (1f - u)) + new Vector3(Mathf.Sin(u * 7f + seed), Mathf.Sin(u * 5f + seed * 2.3f), Mathf.Sin(u * 6f + seed * 1.7f)) * (wander * free);
                p[i] = Out(p[i], r[i]);
            }
            s.Tube(p, r, sides);
        }

        protected static void Boulder(Sculpt s, Vector3 at, Vector3 size, int seed, float rough = 0.13f, int around = 10, int down = 6)
            => s.Lump(Out(at, Mathf.Max(size.x, size.y, size.z) * (1f + (rough = rough >= 0.1f ? Mathf.Max(rough, 0.2f) : rough))), size, Quaternion.Euler(40f * (Hash(seed, 11) - 0.5f), 360f * Hash(seed, 12), 40f * (Hash(seed, 13) - 0.5f)), rough, around, down);

        /// <summary>A six-sided crystal growing out along a way, cut to a point.</summary>
        protected static void Crystal(Sculpt s, Vector3 foot, Vector3 way, float thick, float tall)
            => s.Tube(new[] { foot, foot + way * (tall * 0.72f), foot + way * tall }, new[] { thick * 0.86f, thick, 0f }, 6);

        /// <summary>A leaf, folded down its middle and hanging at its end.</summary>
        protected static void Leaf(Sculpt s, Vector3 foot, Vector3 way, float tall, float wide, float droop)
        {
            Vector3 side = Vector3.Cross(way, Vector3.up).normalized * (wide * 0.5f), last = foot, lastSide = side * 0.15f;
            if (side.sqrMagnitude < 1e-6f) side = Vector3.right * (wide * 0.5f);
            for (int i = 1; i <= 2; i++)
            {
                float u = i * 0.5f;
                Vector3 mid = foot + way * (tall * u) + Vector3.down * (droop * u * u), across = side * (i == 1 ? 1f : 0.05f), fold = Vector3.up * (wide * 0.13f * (i == 2 ? 0f : 1f));
                s.Sheet(last, last + lastSide + (i == 1 ? Vector3.zero : fold), mid + across + fold, mid);
                s.Sheet(last - lastSide + (i == 1 ? Vector3.zero : fold), last, mid, mid - across + fold);
                last = mid; lastSide = across;
            }
        }

        /// <summary>A mass of leaves over a round shape, those on top standing and those below hanging.</summary>
        protected static void Leafage(Sculpt s, Vector3 c, Vector3 size, int leaves, float tall, int seed)
        {
            for (int i = 0; i < leaves; i++)
            {
                float y = 1f - 1.7f * (i + 0.5f) / leaves, a = i * 2.399f + seed, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), l = tall * (0.7f + 0.6f * Hash(i, seed + 3));
                var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Vector3 foot = Out(c + Vector3.Scale(d, size), l);
                Leaf(s, foot, (d + Vector3.up * 0.25f).normalized, l, l * 0.42f, l * 0.35f);
            }
        }

        protected static void Bored(Transform on, string name, Mesh[] made, Material[] mats)
        {
            var some = new List<Mesh>();
            foreach (Mesh m in made) if (m != null) some.Add(m);
            Smooth(some.ToArray());
            for (int i = 0; i < made.Length; i++) if (made[i] != null) Part(on, name, made[i], mats[i], Vector3.zero, Vector3.zero, Vector3.one);
        }

        protected Item Set(Transform t, int i, int of, float late = 0.5f) => Stand(t, 0f, 0f, Back + (i + late) * Span / of);

        // ---------------------------------------------------------------- light and air

        void Fades(Item it, Transform t, Func<Theme, Color> mix, float strength, bool gas) => softs.Add(new Soft { It = it, R = t.GetComponent<MeshRenderer>(), Mix = mix, Strength = strength, Gas = gas });

        /// <summary>A soft light on something that streams. Where size is long one way it is a beam or a sheen.</summary>
        protected void Glow(Item it, Vector3 at, Vector2 size, Func<Theme, Color> mix, float strength, Vector3 euler = default)
            => Fades(it, Part(it.T, "Light", Look.HaloCard, Ray, at, euler, new Vector3(size.x, size.y, 1f)), mix, strength, false);

        /// <summary>Many small soft lights drawn as one.</summary>
        protected void Glows(Item it, List<Vector3> at, float size, Func<Theme, Color> mix, float strength)
        {
            if (at.Count > 0) Fades(it, Part(it.T, "Lights", Modelled.Cards("lights", at.Count, i => Matrix4x4.TRS(at[i], Quaternion.identity, Vector3.one * size)), Ray, Vector3.zero, Vector3.zero, Vector3.one), mix, strength, false);
        }

        /// <summary>Mist lying low on both sides, or anywhere between two heights.</summary>
        protected void Lying(int count, float low, float high, float wide, Vector2 size, float strength, Func<Theme, Color> mix)
        {
            for (int i = 0; i < count; i++)
            {
                float big = 0.75f + 0.5f * Hash(i, 21), x = (Hash(i, 22) * 2f - 1f) * wide;
                Vector3 at = Out(new Vector3(x, Mathf.Lerp(low, high, Hash(i, 23)), 0f), size.y * big * 0.8f);
                Transform t = Part(transform, "Mist", Look.CloudCard(i), Mist, Vector3.zero, Vector3.zero, new Vector3(size.x * big, size.y * big, 1f));
                Fades(Stream(t, new Vector3(at.x, at.y, Back + (i + 0.5f) * Span / count), default, 0.93f + 0.1f * Hash(i, 24)), t, mix, strength, true);
            }
        }

        /// <summary>Specks in the air either side of the lane, rising, or falling for a rate under nothing. long above 1 draws them out into drops.</summary>
        protected void Motes(int blocks, int each, float size, float rate, float drawn, float strength, Func<Theme, Color> mix, int seed)
        {
            for (int i = 0; i < blocks; i++)
            {
                Transform n = Node("Motes", Vector3.zero);
                Item it = Set(n, i, blocks);
                Mesh all = Modelled.Cards("motes", each * 2, k =>
                {
                    int j = k % each;
                    float x = (j % 2 * 2f - 1f) * (14f + 26f * Hash(j, seed + i)), y = MoteTall * (Hash(j, seed + i + 31) + k / each) - 82f, z = Span / blocks * (Hash(j, seed + i + 61) - 0.5f), s = size * (0.6f + 0.8f * Hash(j, seed + 91));
                    return Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.identity, new Vector3(s, s * drawn, s));
                });
                Transform t = Part(n, "Motes", all, Ray, Vector3.zero, Vector3.zero, Vector3.one);
                softs.Add(new Soft { It = it, R = t.GetComponent<MeshRenderer>(), Mix = mix, Strength = strength, Rate = rate, Seed = i * 7.3f, Rises = t });
            }
        }

        static float Seen(float z) => Ease(114f, 70f, z) * Ease(-14f, 6f, z);

        protected override void Moving(float dt)
        {
            foreach (Soft s in softs)
            {
                if (!s.It.T.gameObject.activeSelf) continue;
                float a = s.Strength * Seen(s.It.Pos.z);
                Color c = s.Mix(s.It.Home.Seen);
                if (s.Gas) c.a = a; else c *= a;
                Look.Fade(s.R, c, Color.black, 0.999f);
                if (s.Rises != null) s.Rises.localPosition = new Vector3(0f, Mathf.Repeat(Clock * s.Rate + s.Seed, MoteTall), 0f);
            }
        }

        // ---------------------------------------------------------------- the far end

        /// <summary>
        /// The far wall with a ragged hole in it. hole gives its edge for an angle; lit how much light falls on a place, 0 to 1. What
        /// shows through is a sheet behind it in the material given.
        /// </summary>
        protected static void FarWall(Transform on, Vector2 mid, Func<float, float> hole, Material[] tones, Func<Vector2, float> lit, Material beyond, int seed, int around = 48)
        {
            const int rings = 9;
            var rock = new MeshKit[tones.Length];
            var sky = new MeshKit();
            Vector3 On(int i, int j)
            {
                i %= around;
                float a = i * Tunnel.TwoPi / around, r = hole(a) * (1f + 0.12f * (Hash(i, seed) - 0.5f)) + Mathf.Pow(j / (float)rings, 1.6f) * 95f;
                return new Vector3(mid.x + Mathf.Cos(a) * r + 1.5f * j * (Hash(i * 3 + j, seed + 1) - 0.5f), mid.y + Mathf.Sin(a) * r + 1.5f * j * (Hash(i * 3 + j, seed + 2) - 0.5f), -0.35f * j);
            }
            for (int i = 0; i < around; i++)
            {
                sky.Tri(new Vector3(mid.x, mid.y, 9f), On(i, 1) + Vector3.forward * 9f, On(i + 1, 1) + Vector3.forward * 9f, Vector3.back);
                for (int j = 0; j < rings; j++)
                {
                    Vector3 m = (On(i, j) + On(i + 1, j + 1)) * 0.5f;
                    int k = Mathf.Clamp((int)((lit(m) + 0.05f * Mathf.Sin(i * 1.3f + j * 2f)) * tones.Length), 0, tones.Length - 1);
                    (rock[k] ??= new MeshKit()).Quad(On(i, j), On(i + 1, j), On(i + 1, j + 1), On(i, j + 1), Vector3.back);
                }
            }
            for (int k = 0; k < tones.Length; k++) if (rock[k] != null) MeshKit.Child(on, "Far Wall", rock[k].Build("far wall"), tones[k], Vector3.zero, Vector3.zero);
            MeshKit.Child(on, "Beyond", sky.Build("beyond"), beyond, Vector3.zero, Vector3.zero);
        }
    }
}
