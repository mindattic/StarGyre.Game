using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>What a wall is made of (RSG-T184).</summary>
    public enum Kin { Rock, Stone, Ice, Crystal, Flesh, Hull, Plate, Truss, Tower }

    /// <summary>The materials of one thing built by <see cref="Works"/>, one for each of its slots.</summary>
    public sealed class Stuff
    {
        public Kin Kin;
        public readonly Material[] Of = new Material[Works.Slots];
    }

    /// <summary>
    /// What the scenery round the rail is made of, and how far off it is (RSG-T184): a wall takes both from here, so that
    /// it is of one piece with the place it stands in. Distances are in ring radii.
    /// </summary>
    public static class Place
    {
        static Theme T => Railscape.I != null ? Railscape.I.CurrentTheme : new Theme();
        static Biome B => Railscape.I != null ? Biomes.Of(Railscape.I.CurrentTheme) : null;

        /// <summary>What lies about here by itself: what falls, drifts and piles up.</summary>
        public static Kin Natural
        {
            get
            {
                if (B != null) return B.Natural;
                switch (T.Scenery)
                {
                    case Scenery.None: case Scenery.Battle: case Scenery.Graveyard: case Scenery.BlackHole: case Scenery.Storm: case Scenery.Antennas: return Kin.Hull;
                    case Scenery.Ice: return Kin.Ice;
                    case Scenery.Prisms: case Scenery.Amber: return Kin.Crystal;
                    case Scenery.Gut: return Kin.Flesh;
                    case Scenery.Bridges: case Scenery.Cathedral: return Kin.Stone;
                    case Scenery.Facility: case Scenery.Labyrinth: case Scenery.Clockwork: case Scenery.Spindle: case Scenery.Tollway: return Kin.Plate;
                    case Scenery.City: return Kin.Tower;
                    default: return Kin.Rock;
                }
            }
        }

        /// <summary>What was built here.</summary>
        public static Kin Beams
        {
            get
            {
                if (B != null) return B.Beams;
                switch (T.Scenery)
                {
                    case Scenery.City: return Kin.Tower;
                    case Scenery.Prisms: case Scenery.Amber: return Kin.Crystal;
                    case Scenery.None: case Scenery.Battle: case Scenery.Graveyard: case Scenery.BlackHole: return Kin.Hull;
                    default: return Kin.Truss;
                }
            }
        }

        /// <summary>Nothing stands near the rail: a wall is a drifting mass there, not a spur of something larger.</summary>
        public static bool Open
        {
            get
            {
                if (B != null) return B.Open;
                Scenery s = T.Scenery;
                return s == Scenery.None || s == Scenery.Battle || s == Scenery.Graveyard || s == Scenery.BlackHole || s == Scenery.Asteroids || s == Scenery.RingPlane
                    || s == Scenery.Antennas || s == Scenery.Storm || s == Scenery.Nebula || s == Scenery.Prisms;
            }
        }

        /// <summary>Open water below and nothing at the sides: what stands here stands in the sea.</summary>
        public static bool Afloat => T.Scenery == Scenery.Rig;

        /// <summary>How far out a wall has to run to be lost in what surrounds it.</summary>
        public static float Reach => Open ? 2.1f : T.Scenery == Scenery.Rig ? 1.9f : 2.7f;      // the rig's platforms begin at 2

        /// <summary>How far out what holds a beam or a track stands.</summary>
        public static float Far => Mathf.Min(2.6f, Reach);

        static readonly Color Amber = new Color(1f, 0.55f, 0.12f), Red = new Color(1f, 0.16f, 0.1f);

        /// <summary>The place's own colour for this kind of thing.</summary>
        public static Color Tint(Kin k)
        {
            Theme t = T;
            switch (k)
            {
                case Kin.Ice: return new Color(0.34f, 0.46f, 0.62f);
                case Kin.Flesh: return new Color(0.62f, 0.4f, 0.26f);
                case Kin.Crystal: return Color.Lerp(t.Accent, new Color(0.35f, 0.3f, 0.55f), 0.55f) * 0.7f;
                case Kin.Rock: case Kin.Stone: return t.Scenery == Scenery.Lava ? new Color(0.21f, 0.15f, 0.13f) : t.Rock * (Mathf.Clamp(0.24f / Mathf.Max(0.05f, t.Rock.maxColorComponent), 0.55f, 1.3f));
                case Kin.Tower: return new Color(0.11f, 0.09f, 0.18f);
                default:
                    if (t.Scenery == Scenery.Clockwork) return new Color(0.42f, 0.29f, 0.13f);
                    if (t.Scenery == Scenery.Labyrinth) return new Color(0.22f, 0.23f, 0.26f);
                    if (t.Scenery == Scenery.Facility) return new Color(0.34f, 0.38f, 0.45f);
                    return Color.Lerp(new Color(0.27f, 0.28f, 0.32f), t.Rock * 0.7f, 0.3f);
            }
        }

        static readonly Dictionary<string, Stuff> kept = new Dictionary<string, Stuff>();

        /// <summary>The materials for this kind of thing; body overrides the place's own colour, trim its lights and paint.</summary>
        public static Stuff Stuff(Kin k, Color? body = null, Color? trim = null)
        {
            Theme t = T;
            Color c = body ?? Tint(k), a = trim ?? t.Accent;
            c.a = a.a = 1f;
            string key = $"{k} {c} {a} {t.Scenery}";
            if (kept.TryGetValue(key, out Stuff s) && s.Of[0] != null) return s;
            s = new Stuff { Kin = k };
            Material[] m = s.Of;
            m[Works.Lamp] = Look.Glow(Red, 2.6f);
            m[Works.Hot] = Look.Glow(Color.Lerp(a, Amber, 0.35f), 1.5f);
            switch (k)
            {
                case Kin.Rock:
                    if (t.Scenery == Scenery.Lava) for (int i = 0; i < 3; i++) m[i] = Skins.Grown(i == 1 ? Surface.Rock : Surface.Molten, c * (1f + 0.25f * i), 1.3f, 0.1f, new Color(1.8f, 0.6f, 0.12f));
                    else for (int i = 0; i < 3; i++) m[i] = Skins.Grown(Surface.Rock, c * (i == 0 ? 1f : i == 1 ? 0.68f : 1.3f), 1.5f, 0.1f);
                    if (t.Scenery == Scenery.Lava) m[Works.Hot] = Look.Glow(new Color(1f, 0.42f, 0.08f), 2.4f);
                    break;
                case Kin.Stone:
                    for (int i = 0; i < 3; i++) m[i] = Skins.Grown(Surface.Stone, c * (i == 0 ? 1f : i == 1 ? 0.7f : 1.25f), 1.1f, 0.1f);
                    break;
                case Kin.Ice:
                    for (int i = 0; i < 3; i++) m[i] = Skins.Grown(Surface.Ice, c * (i == 0 ? 0.9f : i == 1 ? 0.62f : 1.15f), 1.3f, 0.1f, new Color(0.2f, 0.55f, 0.65f) * 0.6f);
                    m[Works.Hot] = Look.Glow(new Color(0.35f, 0.95f, 1f), 1.6f);
                    break;
                case Kin.Crystal:
                    for (int i = 0; i < 3; i++) m[i] = Skins.Grown(Surface.Ice, c * (i == 0 ? 1f : i == 1 ? 0.6f : 1.4f), 1.2f, 0.25f, a * 0.45f);
                    break;
                case Kin.Flesh:
                    m[0] = Skins.Grown(Surface.Hide, c, 0.9f, 0.12f);
                    m[1] = Skins.Grown(Surface.Hide, new Color(0.42f, 0.07f, 0.12f), 0.9f, 0.12f);
                    m[2] = Skins.Grown(Surface.Hide, Color.Lerp(c, new Color(0.5f, 0.12f, 0.14f), 0.5f), 0.7f, 0.12f);
                    m[Works.Hot] = m[Works.Lamp] = Look.Glow(new Color(1f, 0.3f, 0.12f), 2f);
                    break;
                case Kin.Tower:
                    for (int i = 0; i < 3; i++) m[i] = Skins.Grown(i == 1 ? Surface.Plate : Surface.Windows, c * (i == 1 ? 0.9f : 1f), 1.4f, 0.05f, i == 0 ? new Color(1.5f, 1f, 0.5f) : new Color(0.55f, 1.1f, 1.5f));
                    m[Works.Hot] = Look.Glow(new Color(1f, 0.2f, 0.65f), 1.8f);
                    break;
                case Kin.Hull:
                    m[0] = Skins.Grown(Surface.Plate, c * 0.85f, 0.9f, 0.05f, a * 0.5f);
                    m[1] = Skins.Grown(Surface.Plate, new Color(0.2f, 0.085f, 0.08f), 0.9f, 0.05f);
                    m[2] = Skins.Grown(Surface.Plate, new Color(0.085f, 0.125f, 0.2f), 0.9f, 0.05f, new Color(0.4f, 0.7f, 1f) * 0.5f);
                    m[Works.Hot] = Look.Glow(new Color(1f, 0.42f, 0.1f), 2f);
                    break;
                default:
                    m[0] = Skins.Grown(Surface.Plate, c, 1.1f, 0.05f, a * 0.8f);
                    m[1] = Skins.Grown(Surface.Plate, c * 0.5f, 0.8f, 0.03f);
                    m[2] = k == Kin.Truss ? Look.Lit(new Color(0.5f, 0.34f, 0.06f), 0.08f) : Skins.Grown(Surface.Hazard, new Color(0.42f, 0.36f, 0.16f), 0.34f, 0.12f);
                    m[Works.Hot] = Look.Glow(Red, 2f);
                    break;
            }
            kept[key] = s;
            return s;
        }
    }

    /// <summary>
    /// Puts one thing together out of many simple shapes and leaves it as one mesh a material (RSG-T184), made once when the
    /// wall is. Places are across the tunnel in ring radii, z towards the far end. Whatever would stick out past the edge
    /// that kills is cut off flush with it, so ragged rock still ends where it looks as if it ends.
    /// </summary>
    public sealed class Works
    {
        public const int Body = 0, Dark = 1, Trim = 2, Hot = 3, Lamp = 4, Slots = 5;
        /// <summary>Up to here belongs to the wall, beyond it to its surroundings, which never reach further in.</summary>
        public const float Rim = 1.36f;

        readonly List<Vector3>[] v = new List<Vector3>[Slots];
        static readonly Dictionary<Mesh, Vector3[]> cuts = new Dictionary<Mesh, Vector3[]>();
        readonly Stuff stuff;
        readonly float seed = Random.value * 50f;
        Func<Vector3, Vector3> keep;
        float lay;      // how far inside the cut this piece ends: no two share a face, so none flicker
        /// <summary>How thick it is, front to back, against the usual.</summary>
        public float Deep = 1f;
        /// <summary>Radians its holder is turned by, for what has to stay upright all the same.</summary>
        public float Turned;

        public Works(Stuff stuff) { this.stuff = stuff; }

        // ---------------------------------------------------------------- shapes

        public Works Put(int slot, Mesh m, Vector3 at, Quaternion q, Vector3 size)
        {
            if (!cuts.TryGetValue(m, out Vector3[] src)) cuts[m] = src = Loose(m);
            lay = keep != null ? Random.value * 0.024f : 0f;
            List<Vector3> to = v[slot] ?? (v[slot] = new List<Vector3>(1024));
            foreach (Vector3 p in src)
            {
                Vector3 r = at + q * Vector3.Scale(p, size);
                r.z *= Deep;
                to.Add(keep != null ? keep(r) : r);
            }
            return this;
        }

        /// <summary>A mesh's triangles, three corners each: rocks share theirs.</summary>
        static Vector3[] Loose(Mesh m)
        {
            Vector3[] v = m.vertices;
            int[] t = m.triangles;
            var all = new Vector3[t.Length];
            for (int i = 0; i < t.Length; i++) all[i] = v[t[i]];
            return all;
        }

        public Works Box(int slot, Vector3 at, float deg, Vector3 size) => Put(slot, MeshKit.Box(Vector3.one), at, Quaternion.Euler(0f, 0f, deg), size);

        /// <summary>A bar from a to b: w wide, d deep.</summary>
        public Works Strut(int slot, Vector3 a, Vector3 b, float w, float d)
        {
            Vector3 along = b - a;
            float len = along.magnitude;
            if (len < 0.001f) return this;
            return Put(slot, MeshKit.Box(Vector3.one), (a + b) * 0.5f, Quaternion.LookRotation(Vector3.Cross(along, Mathf.Abs(along.z) > len * 0.9f ? Vector3.up : Vector3.back).normalized, along), new Vector3(d, len, w));
        }

        /// <summary>A block of a ring between two angles, two radii and two depths.</summary>
        public Works Wedge(int slot, float a0, float a1, float r0, float r1, float z0, float z1)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / 0.22f));
            Mesh box = MeshKit.Box(Vector3.one);
            Func<Vector3, Vector3> was = keep;
            for (int i = 0; i < n; i++)
            {
                float b0 = Mathf.Lerp(a0, a1, (float)i / n), b1 = Mathf.Lerp(a0, a1, (i + 1f) / n);
                keep = p =>
                {
                    float a = Mathf.Lerp(b0, b1, p.x + 0.5f), r = Mathf.Lerp(r0, r1, p.y + 0.5f);
                    return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Mathf.Lerp(z0, z1, p.z / Deep + 0.5f) * Deep);
                };
                Put(slot, box, Vector3.zero, Quaternion.identity, Vector3.one);
            }
            keep = was;
            return this;
        }

        static Vector3 Polar(float a, float r, float z = 0f) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        /// <summary>One lump, slab or shard of whatever this is, s across; out is the way it leans, in degrees.</summary>
        void Chunk(Vector3 at, float s, float out_)
        {
            float roll = Random.value;
            int slot = roll < 0.55f ? Body : roll < 0.82f ? Dark : Trim;
            switch (stuff.Kin)
            {
                case Kin.Ice:
                    if (roll < 0.6f) Put(slot, MeshKit.Prism(5, 1f, 2f, 0.3f), at, Quaternion.Euler(Random.Range(60f, 120f), Random.Range(-30f, 30f), Random.Range(0f, 360f)), new Vector3(s * 0.8f, s * 0.8f, s * Random.Range(0.8f, 1.2f)));
                    else Put(slot, MeshKit.Pyramid(5, 0.55f, 1f), at - Quaternion.Euler(0f, 0f, out_ + 90f) * Vector3.up * -s * 0.5f, Quaternion.Euler(0f, 0f, out_ + 90f + Random.Range(-30f, 30f)), new Vector3(s, s * 2f, s));
                    break;
                case Kin.Crystal:
                    Put(slot, MeshKit.Octa(0.5f, 1.35f, 0.5f), at, Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(-30f, 30f), out_ - 90f + Random.Range(-38f, 38f)), Vector3.one * s);
                    break;
                case Kin.Stone:
                    Put(slot, MeshKit.Box(Vector3.one), at, Quaternion.Euler(Random.Range(-14f, 14f), Random.Range(-14f, 14f), out_ + Random.Range(-16f, 16f)), new Vector3(s * 1.9f, s * 1.3f, s * 1.3f));
                    break;
                case Kin.Hull:
                case Kin.Plate:
                case Kin.Truss:
                case Kin.Tower:
                    // Torn plate, a deck edge-on behind it, now and then a snapped rib.
                    var tilt = Quaternion.Euler(Random.Range(-32f, 32f), Random.Range(-32f, 32f), out_ + Random.Range(-28f, 28f));
                    Put(slot, roll < 0.3f ? MeshKit.Prism(5, 0.62f, 1f) : MeshKit.Box(Vector3.one), at, tilt, new Vector3(s * Random.Range(1.8f, 2.6f), s * Random.Range(1.2f, 1.9f), s * 0.22f));
                    if (roll > 0.45f) Put(Dark, MeshKit.Box(Vector3.one), at + new Vector3(0f, 0f, s * 0.45f), tilt * Quaternion.Euler(8f, 0f, 4f), new Vector3(s * 1.7f, s * 1.5f, s * 0.12f));
                    if (roll > 0.72f) Put(Body, MeshKit.Box(Vector3.one), at - new Vector3(0f, 0f, s * 0.3f), Quaternion.Euler(0f, 0f, out_ + Random.Range(-50f, 50f)), new Vector3(s * 3f, s * 0.16f, s * 0.16f));
                    break;
                default:
                    Put(slot, stuff.Kin == Kin.Flesh ? MeshKit.Ico(1f, 1, 0.16f, Random.Range(0, 7)) : Stones.Mesh(1f, 1, 0.3f, Random.Range(0, 7)), at, Random.rotation, new Vector3(s * Random.Range(0.95f, 1.35f), s, s * Random.Range(0.8f, 1.15f)));
                    break;
            }
        }

        // ---------------------------------------------------------------- walls

        bool Pile => stuff.Kin <= Kin.Hull;

        /// <summary>
        /// A mass over the ring from inner outwards, half radians each side of mid, running on out to reach and spreading as it
        /// goes: a rock spur, an ice shelf, a jam of wreck. Machines get a door leaf instead, which its <see cref="Frame"/> holds.
        /// </summary>
        public Works Mass(float mid, float half, float inner, float outer, float reach, bool loose = false)
        {
            if (!Pile) return Leaf(mid, half, inner, Mathf.Max(outer, Rim - 0.02f));
            bool whole = half >= Mathf.PI - 0.01f;
            Func<Vector3, Vector3> cut = p =>
            {
                float r = Mathf.Sqrt(p.x * p.x + p.y * p.y);
                if (r > Rim) return p;
                p.z = Mathf.Clamp(p.z, lay * 1.6f - 0.26f, 0.26f - lay * 1.6f);
                float a = Mathf.Atan2(p.y, p.x), off = Tunnel.Delta(mid, a), rag = 0.028f * Mathf.PerlinNoise(r * 7f + seed, off > 0f ? 3.7f : 9.1f) + lay;
                float lim = half - rag / Mathf.Max(0.3f, r);
                if (!whole && Mathf.Abs(off) > lim)
                {
                    if (r > 1.15f && Mathf.Abs(off) - lim > 0.14f) r = Rim;
                    else a = mid + Mathf.Sign(off) * lim;
                }
                r = Mathf.Max(r, inner + lay);
                return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, p.z);
            };
            float s = 0.15f;
            for (float r = inner + 0.07f; r < reach; r += s * 1.15f)
            {
                s = r < Rim ? 0.13f + 0.08f * r : 0.24f + 0.3f * (r - Rim);
                float beyond = Mathf.Max(0f, r - Rim), lim = whole ? Mathf.PI : Mathf.Min(Mathf.PI, loose ? half - beyond * 0.22f : half + beyond * 0.42f);
                if (lim <= 0.05f) break;
                int n = Mathf.Max(1, Mathf.CeilToInt(2f * lim * r / (s * 1.45f)));
                float shift = Random.value;
                for (int i = 0; i < n; i++)
                {
                    // What drifts free thins out at its rim; what grows from the wall only gets thicker.
                    if (loose && r > 1.5f && Random.value < (r - 1.5f) * 1.1f) continue;
                    float a = mid - lim + (i + (whole ? shift : 0.5f) + Random.Range(-0.18f, 0.18f)) / n * 2f * lim, size = s * Random.Range(0.85f, 1.2f);
                    keep = r - size * 1.6f < Rim ? cut : null;
                    Chunk(Polar(a, r + Random.Range(-0.04f, 0.04f), Random.Range(-0.07f, 0.07f) * (r > Rim ? 3f : 1f)), size, a * Mathf.Rad2Deg);
                }
            }
            keep = null;
            if (!whole) for (int e = -1; e <= 1; e += 2) Beacons(mid + e * half, -e);
            return this;
        }

        /// <summary>Marker lamps some salvage crew left along an edge, just on the solid side of it.</summary>
        void Beacons(float edge, int inside)
        {
            for (int i = 0; i < 2; i++)
            {
                float r = 0.72f + 0.42f * i, a = edge + inside * 0.075f / r;
                if (stuff.Kin == Kin.Flesh) { Put(Hot, MeshKit.Ico(1f, 1, 0.2f, i), Polar(a, r, -0.22f), Quaternion.identity, new Vector3(0.05f, 0.05f, 0.05f)); continue; }
                Box(Dark, Polar(a, r, -0.235f), a * Mathf.Rad2Deg, new Vector3(0.085f, 0.055f, 0.09f));
                Put(Lamp, MeshKit.Octa(0.026f, 0.026f, 0.026f), Polar(a, r, -0.3f), Quaternion.identity, Vector3.one);
            }
        }

        /// <summary>One leaf of a round blast door: plating on ribs, its closing edges striped, with a thin lit seal.</summary>
        public Works Leaf(float mid, float half, float inner, float outer, bool edges = true)
        {
            bool whole = half >= Mathf.PI - 0.01f;
            Wedge(Dark, mid - half, mid + half, inner, outer, -0.05f, 0.07f);
            int n = Mathf.Max(1, Mathf.RoundToInt(half * 2f / 0.36f));
            float[] tier = { inner + 0.02f, Mathf.Lerp(inner, outer, 0.36f), Mathf.Lerp(inner, outer, 0.7f), outer - 0.01f };
            for (int i = 0; i < n; i++)
            {
                float a0 = mid - half + 2f * half * i / n, a1 = a0 + 2f * half / n;
                for (int k = 0; k < 3; k++)
                {
                    float pad = 0.016f / tier[k + 1], front = -0.085f - 0.03f * ((i + k) % 2);
                    Wedge((i * 2 + k) % 5 == 0 ? Dark : Body, a0 + pad, a1 - pad, tier[k] + 0.012f, tier[k + 1] - 0.012f, front, -0.04f);
                }
                if (i > 0 || whole) Strut(Dark, Polar(a0, inner + 0.02f, -0.12f), Polar(a0, outer, -0.12f), 0.045f, 0.09f);
                // A locking dog where the leaf runs in its track.
                Box(Body, Polar((a0 + a1) * 0.5f, outer - 0.05f, -0.13f), (a0 + a1) * 0.5f * Mathf.Rad2Deg, new Vector3(0.09f, 0.15f, 0.1f));
            }
            if (whole || !edges) return this;
            for (int s = -1; s <= 1; s += 2)
            {
                float a = mid + s * half;
                Vector3 side = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f) * -s;
                Strut(Trim, Polar(a, inner, -0.09f) + side * 0.05f, Polar(a, outer, -0.09f) + side * 0.05f, 0.08f, 0.17f);
                Strut(Hot, Polar(a, inner, -0.1f) + side * 0.004f, Polar(a, outer, -0.1f) + side * 0.004f, 0.009f, 0.16f);
            }
            return this;
        }

        /// <summary>
        /// The bulkhead a round door sits in: a thick ring of track with dogs and lamps, then ribbed plating out to reach, where
        /// it is lost in the rock or the station; out in the open it ends torn, with its girders standing out of it.
        /// </summary>
        public Works Frame(float reach, bool open)
        {
            Wedge(Dark, 0f, Tunnel.TwoPi, Rim, 1.5f, -0.2f, 0.2f);
            bool gear = Railscape.I != null && Railscape.I.CurrentTheme.Scenery == Scenery.Clockwork;
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / n, d = a * Mathf.Rad2Deg, a0 = a - Mathf.PI / n, a1 = a + Mathf.PI / n;
                Box(i % 4 == 0 ? Trim : Body, Polar(a, 1.45f, -0.04f), d, new Vector3(0.16f, 0.22f, 0.44f));
                if (i % 4 == 2) Put(Lamp, MeshKit.Octa(0.035f, 0.035f, 0.04f), Polar(a, 1.45f, -0.29f), Quaternion.identity, Vector3.one);
                if (gear) { Box(Body, Polar(a0, 1.55f), a0 * Mathf.Rad2Deg, new Vector3(0.2f, 0.16f, 0.3f)); if (i % 4 != 0) continue; }
                float end = open ? Random.Range(1.62f, reach) : reach * Random.Range(0.96f, 1.08f), back = 0.05f * (i % 3);
                if (gear) { Strut(Body, Polar(a, 1.5f), Polar(a, reach + 0.6f, 0.1f), 0.2f, 0.2f); Put(Body, MeshKit.Prism(12, 0.34f, 0.3f), Polar(a, reach + 0.2f, 0.05f), Quaternion.identity, Vector3.one); continue; }
                Wedge(i % 3 == 1 ? Dark : Body, a0 + 0.006f, a1 - 0.006f, 1.5f, Mathf.Lerp(1.5f, end, 0.5f), -0.06f + back, 0.14f);
                Wedge(i % 3 == 2 ? Dark : Body, a0 + 0.006f, a1 - 0.006f, Mathf.Lerp(1.5f, end, 0.52f), end, -0.02f + back, 0.14f);
                Strut(Dark, Polar(a0, 1.48f, -0.08f), Polar(a0, open ? end + Random.Range(0f, 0.7f) : end, -0.04f), 0.07f, 0.2f);
                if (i % 4 == 1)
                {
                    // Hydraulic rams that work the door.
                    Strut(Body, Polar(a0 + 0.06f, 1.52f, -0.2f), Polar(a1 + 0.12f, Mathf.Lerp(1.5f, end, 0.6f), -0.16f), 0.09f, 0.09f);
                    Strut(Trim, Polar(a1 + 0.12f, Mathf.Lerp(1.5f, end, 0.6f), -0.16f), Polar(a1 + 0.2f, Mathf.Lerp(1.5f, end, 0.95f), -0.1f), 0.15f, 0.15f);
                }
            }
            return this;
        }

        /// <summary>
        /// A long thing across the ring from a to b, half thick each side: a fallen mast, a girder, a rock limb, a shaft of
        /// crystal, a skyway. An end that is out past the ring and rooted runs on into what holds it, out to reach.
        /// </summary>
        public Works Beam(Vector2 a, Vector2 b, float half, bool rooted, float reach)
        {
            Vector2 dir = (b - a).normalized, side = new Vector2(-dir.y, dir.x);
            bool rootA = rooted && a.magnitude > 1.2f, rootB = rooted && b.magnitude > 1.2f;
            Vector2 a2 = rootA ? a - dir * Mathf.Max(0.1f, reach - a.magnitude) : a, b2 = rootB ? b + dir * Mathf.Max(0.1f, reach - b.magnitude) : b;
            float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, len = (b - a).magnitude, off = Vector2.Dot(a, side);
            if (Pile && (stuff.Kin != Kin.Hull || half > 0.2f))
            {
                float s0 = Vector2.Dot(a, dir), s1 = Vector2.Dot(b, dir), sg = Mathf.Sign(off), more = rooted && half > 0.3f && Mathf.Abs(off) > 0.3f ? 1.1f : 0f;
                Func<Vector3, Vector3> cut = p =>
                {
                    float x = p.x * dir.x + p.y * dir.y, y = p.x * side.x + p.y * side.y - off;
                    if (x * x + (y + off) * (y + off) > Rim * Rim) return p;
                    float rag = Mathf.Min(half * 0.4f, 0.018f * Mathf.PerlinNoise(x * 7f + seed, y > 0f ? 2.3f : 8.9f) + lay * 0.7f);
                    y = more > 0f ? sg * Mathf.Max(y * sg, rag - half) : Mathf.Clamp(y, rag - half, half - rag);
                    x = Mathf.Clamp(x, rootA ? -9f : s0 + lay, rootB ? 9f : s1 - lay);
                    p.z = Mathf.Clamp(p.z, lay * 1.6f - 0.26f, 0.26f - lay * 1.6f);
                    Vector2 q = dir * x + side * (y + off);
                    return new Vector3(q.x, q.y, p.z);
                };
                float s = Mathf.Clamp(half * 1.15f, 0.07f, 0.2f), from = Vector2.Dot(a2, dir), to = Vector2.Dot(b2, dir), step;
                for (float x = from; x <= to; x += step)
                {
                    float beyond = Mathf.Max(0f, new Vector2(x, off).magnitude - Rim), size = s + beyond * 0.24f, wide = half + beyond * 0.55f;
                    step = size * 1.15f;
                    if (more > 0f) { beyond = 0f; size = s; wide = half; step = size * 1.3f; }
                    int rows = Mathf.Max(1, Mathf.CeilToInt((wide * 1.7f + more) / (size * 1.5f)));
                    for (int i = 0; i < rows; i++)
                    {
                        float y = rows == 1 ? 0f : more > 0f ? sg * Mathf.Lerp(-half, half + more, (i + 0.5f) / rows) : Mathf.Lerp(-wide, wide, (i + 0.5f) / rows);
                        if (more > 0f && y * sg > half * 0.6f && Random.value < 0.3f) continue;
                        Vector2 at = dir * (x + Random.Range(-0.2f, 0.2f) * size) + side * (off + y);
                        keep = at.magnitude - size * 2f < Rim ? cut : null;
                        Chunk(new Vector3(at.x, at.y, Random.Range(-0.05f, 0.05f) * (1f + beyond * 3f)), size * Random.Range(0.95f, 1.3f), deg);
                    }
                }
                keep = null;
                return this;
            }
            if (half > 0.3f) return Slab(a, b, half, rooted);
            Vector3 A = a2, B = b2, S = side * half, Z = Vector3.forward * Mathf.Min(half, 0.16f);
            float all = (B - A).magnitude;
            if (stuff.Kin == Kin.Truss && half < 0.3f)
            {
                Strut(Dark, A, B, half * 0.7f, half * 0.5f);
                for (int s = -1; s <= 1; s += 2)
                    for (int z = -1; z <= 1; z += 2) Strut(Body, A + S * (0.84f * s) + Z * z, B + S * (0.84f * s) + Z * z, half * 0.32f, half * 0.32f);
                int n = Mathf.Max(2, Mathf.RoundToInt(all / (half * 2.2f)));
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = Vector3.Lerp(A, B, (float)i / n), q = Vector3.Lerp(A, B, (i + 1f) / n);
                    float up = i % 2 == 0 ? 0.8f : -0.8f;
                    Vector3 fore = Vector3.back * half * 0.03f;
                    Strut(i % 6 == 0 ? Trim : Body, p - S * up - Z + fore, q + S * up - Z + fore, half * 0.2f, half * 0.2f);
                    Strut(Dark, p + S * up + Z, q - S * up + Z, half * 0.2f, half * 0.2f);
                    Strut(Body, p - S * 0.8f - Z, p + S * 0.8f - Z, half * 0.2f, half * 0.2f);
                }
            }
            else
            {
                // A tube or a box beam in lengths, collared where they join, with conduit along it.
                int n = Mathf.Max(1, Mathf.RoundToInt(all / 0.42f));
                bool tower = stuff.Kin == Kin.Tower;
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = Vector3.Lerp(A, B, (float)i / n), q = Vector3.Lerp(A, B, (i + 1f) / n);
                    Strut(!tower && i % 4 == 1 ? Trim : Body, p, q, half * (tower ? 1.8f : 1.7f), Z.z * 1.7f);
                    Strut(Dark, p - (Vector3)(dir * 0.03f), p + (Vector3)(dir * 0.03f), half * 2f, Z.z * 2.1f);
                }
                for (int s = -1; s <= 1; s += 2) Strut(Dark, A + S * (0.9f * s) - Z * 0.6f, B + S * (0.9f * s) - Z * 0.6f, half * 0.2f, Z.z * 1.1f);
                if (tower) Strut(Hot, A - S * 0.96f - Z, B - S * 0.96f - Z, 0.012f, 0.03f);
            }
            for (int e = 0; e < 2; e++) if (e == 0 ? rootA : rootB) Root(e == 0 ? -dir : dir, side * off, half, reach, deg);
            return this;
        }

        /// <summary>A flat door: plating in panels on a backing, striped along the face that closes, pushed by rams from behind.</summary>
        Works Slab(Vector2 a, Vector2 b, float half, bool rooted)
        {
            Vector2 dir = (b - a).normalized, side = new Vector2(-dir.y, dir.x), mid = (a + b) * 0.5f;
            float len = (b - a).magnitude, deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, off = Vector2.Dot(mid, side), sg = off < 0f ? -1f : 1f;
            Box(Dark, new Vector3(mid.x, mid.y, 0.01f), deg, new Vector3(len, half * 2f, 0.12f));
            int nx = Mathf.Max(2, Mathf.RoundToInt(len / 0.4f)), ny = Mathf.Max(1, Mathf.RoundToInt(half * 2f / 0.4f));
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    Vector2 p = mid + dir * (((i + 0.5f) / nx - 0.5f) * len) + side * (((j + 0.5f) / ny - 0.5f) * half * 2f);
                    Box((i * 2 + j) % 5 == 0 ? Dark : Body, new Vector3(p.x, p.y, -0.075f - 0.025f * ((i + j) % 2)), deg, new Vector3(len / nx - 0.025f, half * 2f / ny - 0.025f, 0.07f));
                }
            Vector2 face = mid - side * sg * (half - 0.045f), lip = mid - side * sg * (half - 0.005f);
            Box(Trim, new Vector3(face.x, face.y, -0.06f), deg, new Vector3(len, 0.09f, 0.2f)).Box(Hot, new Vector3(lip.x, lip.y, -0.06f), deg, new Vector3(len, 0.01f, 0.21f));
            if (!rooted) return this;
            for (int k = -1; k <= 1; k++)
            {
                Vector3 p = mid + side * sg * (half - 0.1f) + dir * (k * len * 0.3f), w = side * sg;
                Strut(Body, p, p + w * 1.3f, 0.12f, 0.12f).Strut(Dark, p + w * 0.6f, p + w * 2.2f, 0.2f, 0.2f).Strut(Trim, p + w * 0.56f, p + w * 0.62f, 0.24f, 0.24f);
            }
            return this;
        }

        /// <summary>The pair of guides a door slides in, along side, on legs that run out into the surroundings.</summary>
        public Works Guides(float angle, float reach)
        {
            Vector3 d = Polar(angle, 1f), n = Polar(angle + Mathf.PI * 0.5f, 1f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 on = d * (s * 1.47f);
                Strut(Dark, on - n * 2.3f, on + n * 2.3f, 0.16f, 0.34f).Strut(Body, on - n * 2.3f + d * (s * 0.12f), on + n * 2.3f + d * (s * 0.12f), 0.08f, 0.42f);
                for (int k = -2; k <= 2; k++)
                {
                    Vector3 p = on + n * (k * 0.95f);
                    Strut(k % 2 == 0 ? Body : Trim, p, p + d * (s * (reach - 1.2f)), 0.14f, 0.2f);
                    if (k < 2) Strut(Dark, p, p + n * 0.95f + d * (s * (reach - 1.2f)), 0.06f, 0.08f);
                    if (k == 0) Put(Lamp, MeshKit.Octa(0.04f, 0.04f, 0.04f), p + new Vector3(0f, 0f, -0.24f), Quaternion.identity, Vector3.one);
                }
            }
            return this;
        }

        /// <summary>What the end of a built beam is fixed to.</summary>
        void Root(Vector2 way, Vector2 off, float half, float reach, float deg)
        {
            float t = Mathf.Sqrt(Mathf.Max(0f, 1.6f * 1.6f - off.sqrMagnitude));      // where the beam leaves the ring
            Vector3 at = off + way * t, on = off + way * reach, w = way, n = new Vector3(-way.y, way.x, 0f);
            if (Place.Afloat && stuff.Kin == Kin.Truss) { Stand(at); return; }
            switch (stuff.Kin)
            {
                case Kin.Tower:
                    Box(Body, on + w * 0.15f, deg, new Vector3(0.9f, 1.5f, 0.8f)).Box(Trim, on + w * 0.9f + new Vector3(0f, 0f, 0.5f), deg, new Vector3(0.8f, 2.4f, 0.7f));
                    Box(Dark, on - w * 0.32f, deg, new Vector3(0.08f, 1.6f, 0.86f)).Box(Hot, on - w * 0.37f + new Vector3(0f, 0f, -0.36f), deg, new Vector3(0.03f, 1.4f, 0.03f));
                    break;
                case Kin.Hull:
                    // The mast's own ship: a broken length of hull with its decks open.
                    for (int i = 0; i < 9; i++) Chunk(at + w * (0.15f + 0.1f * i) + n * Random.Range(-0.12f, 0.12f) * i + new Vector3(0f, 0f, Random.Range(-0.12f, 0.2f)), 0.13f + 0.035f * i, deg);
                    for (int k = -1; k <= 1; k++) Strut(k == 0 ? Body : Dark, at + n * k * 0.16f, on + w * 0.5f + n * k * 0.4f, 0.09f, 0.16f);
                    break;
                default:
                    // A gantry's tower: a flange, a latticed leg, and stays back to the beam.
                    Box(Body, at + w * 0.02f, deg, new Vector3(0.1f, half * 3.4f, 0.4f)).Box(Trim, at + w * 0.1f, deg, new Vector3(0.05f, half * 3f, 0.34f));
                    Box(Body, on - w * 0.1f, deg, new Vector3(0.3f, half * 5f + 0.5f, 0.5f)).Box(Dark, on + w * 0.35f, deg, new Vector3(0.7f, half * 4f + 0.3f, 0.36f));
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Strut(Dark, at + n * k * half, on + n * k * (half * 2.4f + 0.22f), 0.06f, 0.06f);
                        Strut(Body, on + n * k * (half * 2.4f + 0.2f), on + w * 0.9f + n * k * (half * 2.4f + 0.7f), 0.1f, 0.12f);
                    }
                    Put(Lamp, MeshKit.Octa(0.04f, 0.04f, 0.04f), at + new Vector3(0f, 0f, -0.25f), Quaternion.identity, Vector3.one);
                    break;
            }
        }

        /// <summary>The ring a turning thing runs round in: two rails on ties, held out from the surroundings by legs.</summary>
        public Works Track(float reach, float lean = 0.4f)
        {
            Wedge(Body, 0f, Tunnel.TwoPi, 1.38f, 1.42f, -0.13f, 0.13f).Wedge(Dark, 0f, Tunnel.TwoPi, 1.54f, 1.58f, -0.1f, 0.1f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Tunnel.TwoPi / 24f, b = a + Tunnel.TwoPi / 24f;
                Strut(Dark, Polar(a, 1.4f), Polar(i % 2 == 0 ? b : a, 1.56f), 0.03f, 0.05f);
                if (i % 6 == 3) Put(Lamp, MeshKit.Octa(0.035f, 0.035f, 0.035f), Polar(a, 1.48f, -0.14f), Quaternion.identity, Vector3.one);
            }
            if (Place.Afloat) { for (int s = -1; s <= 1; s += 2) Stand(new Vector2(1.56f * s, 0.2f)); return this; }
            for (int i = 0; i < 4; i++)
            {
                float a = lean + i * Mathf.PI * 0.5f;
                for (int k = -1; k <= 1; k += 2) Strut(Body, Polar(a + k * 0.13f, 1.55f), Polar(a + k * 0.07f, reach + 0.3f, 0.1f), 0.06f, 0.09f);
                for (int j = 0; j < 4; j++)
                {
                    float r = Mathf.Lerp(1.6f, reach, j / 4f), r2 = Mathf.Lerp(1.6f, reach, (j + 1) / 4f), k = j % 2 == 0 ? 0.11f : -0.11f;
                    Strut(Trim, Polar(a - k, r), Polar(a + k * 0.8f, r2, 0.05f), 0.035f, 0.05f);
                }
                if (stuff.Kin == Kin.Tower) Box(Body, Polar(a, reach + 0.5f), a * Mathf.Rad2Deg, new Vector3(1f, 1.3f, 0.8f));
                else Box(Dark, Polar(a, reach + 0.25f), a * Mathf.Rad2Deg, new Vector3(0.5f, 0.62f, 0.5f)).Box(Body, Polar(a, reach + 0.02f), a * Mathf.Rad2Deg, new Vector3(0.1f, 0.74f, 0.6f));
            }
            return this;
        }

        /// <summary>What holds something at this place up out of the sea: a latticed column beside the ring with an arm to it, or,
        /// when it is right down at the water, a pair of caissons it is slung between.</summary>
        void Stand(Vector2 at)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, Turned * Mathf.Rad2Deg), back = Quaternion.Inverse(turn);
            Func<Vector3, Vector3> was = keep;
            keep = p => back * p;
            Legs(turn * at);
            keep = was;
        }

        void Legs(Vector2 at)
        {
            if (at.y < -1.1f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(Body, new Vector3(s * 1.34f, -1.38f), 0f, new Vector3(0.5f, 1.04f, 0.8f)).Box(Trim, new Vector3(s * 1.36f, -0.95f), 0f, new Vector3(0.52f, 0.14f, 0.84f));
                    Box(Dark, new Vector3(s * 1.42f, -0.76f, 0.1f), 0f, new Vector3(0.24f, 0.24f, 0.4f)).Strut(Body, new Vector3(s * 1.5f, -0.9f, 0.2f), new Vector3(s * 1.5f, -0.2f, 0.2f), 0.05f, 0.05f);
                    Put(Lamp, MeshKit.Octa(0.04f, 0.04f, 0.04f), new Vector3(s * 1.5f, -0.16f, 0.2f), Quaternion.identity, Vector3.one);
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Strut(Body, new Vector3(s * 1.15f, -1.1f, z * 0.18f), new Vector3(at.x, at.y, z * 0.1f), 0.1f, 0.1f);
                        Strut(Dark, new Vector3(s * 1.15f, -1.34f, z * 0.18f), new Vector3(at.x, at.y - 0.08f, z * 0.1f), 0.07f, 0.07f);
                    }
                }
                return;
            }
            float side = at.x < 0f ? -1f : 1f, x = side * Random.Range(1.82f, 1.9f), foot = -1.7f, top = at.y + 0.16f;
            float wide = Random.Range(0.12f, 0.15f);
            int n = Mathf.Max(2, Mathf.RoundToInt((top - foot) / 0.32f));
            for (int z = -1; z <= 1; z += 2)
            {
                float deep = z * wide;
                for (int k = -1; k <= 1; k += 2)
                {
                    Strut(Body, new Vector3(x + k * 0.11f, foot, deep), new Vector3(x + k * 0.11f, top, deep), 0.05f, 0.05f);
                    Strut(k > 0 ? Body : Dark, new Vector3(at.x, at.y + k * 0.04f, deep * 0.6f), new Vector3(x, at.y + k * 0.12f, deep), 0.06f, 0.06f);
                }
                for (int i = 0; i < n; i++)
                {
                    float y0 = Mathf.Lerp(foot, top, (float)i / n), y1 = Mathf.Lerp(foot, top, (i + 1f) / n), lean = i % 2 == 0 ? 0.11f : -0.11f;
                    Strut(i % 3 == 0 ? Trim : Dark, new Vector3(x - lean, y0, deep), new Vector3(x + lean, y1, deep), 0.035f, 0.035f);
                }
            }
            Box(Body, new Vector3(x, -1.28f), 0f, new Vector3(0.42f, 0.12f, 0.6f)).Box(Trim, new Vector3(x, -1.2f), 0f, new Vector3(0.44f, 0.05f, 0.62f)).Box(Dark, new Vector3(x, top + 0.05f), 0f, new Vector3(0.32f, 0.12f, 0.4f));
            Put(Lamp, MeshKit.Octa(0.045f, 0.045f, 0.045f), new Vector3(x, top + 0.16f), Quaternion.identity, Vector3.one);
        }

        /// <summary>A shoulder of the surroundings at this angle, all of it outside the ring: something hangs from it.</summary>
        public Works Shoulder(float a, float half, float reach)
        {
            if (Pile) return Mass(a, half, Rim + 0.02f, Rim, reach);
            if (Place.Afloat) { Stand(Polar(a, 1.45f)); return this; }
            Root(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), Vector2.zero, half * 0.6f, reach, a * Mathf.Rad2Deg);
            return this;
        }

        /// <summary>Loose pieces adrift round it, none of them inside the ring.</summary>
        public Works Strays(int count, float from = 1.6f, float to = 3.4f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Tunnel.TwoPi, r = Mathf.Lerp(from, to, Random.value), s = Random.Range(0.025f, 0.09f) * r;
                Chunk(Polar(a, r, Random.Range(-1f, 1f)), Mathf.Min(s, (r - Rim) * 0.5f), Random.value * 360f);
            }
            return this;
        }

        // ---------------------------------------------------------------- the finished thing

        /// <summary>Hang it on a transform: one mesh a material. Its lamps blink and its glow eases as it goes by, unless the caller sees to that.</summary>
        public GameObject Done(string name, Transform on, bool glimmer = true)
        {
            var root = new GameObject(name);
            root.transform.SetParent(on, false);
            var own = root.AddComponent<Forged>();
            for (int i = 0; i < Slots; i++)
            {
                if (v[i] == null || v[i].Count == 0) continue;
                var tris = new int[v[i].Count];
                for (int k = 0; k < tris.Length; k++) tris[k] = k;
                var m = new Mesh { name = name };
                if (tris.Length > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v[i]);
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                m.UploadMeshData(false);      // shots are stopped by these very triangles, so they stay readable
                own.Meshes.Add(m);
                MeshRenderer r = MeshKit.Make(name, m, stuff.Of[i], root.transform).GetComponent<MeshRenderer>();
                if (glimmer && i == Lamp) own.Lamps = r;
                if (glimmer && i == Hot) own.Glow = r;
            }
            return root;
        }
    }

    /// <summary>Owns the meshes of a thing <see cref="Works"/> made, and looks after its lamps (RSG-T184).</summary>
    public sealed class Forged : MonoBehaviour
    {
        /// <summary>All there are, for whatever has to know what stands in the way.</summary>
        public static readonly List<Forged> All = new List<Forged>();
        public readonly List<Mesh> Meshes = new List<Mesh>();
        public MeshRenderer Lamps, Glow;
        /// <summary>Degrees a second it turns by: a loose field drifting.</summary>
        public float Drift;
        float shown = 1f, phase;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Awake() { phase = Random.value; }
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            if (Drift != 0f) transform.Rotate(0f, 0f, Drift * Time.deltaTime, Space.Self);
            float dim = Mathf.Lerp(0.2f, 1f, Mathf.Clamp01((transform.position.z + 4f) / 8f));
            if (Lamps != null) Lamps.enabled = Mathf.Repeat(Time.time * 1.6f + phase, 1f) < 0.6f;
            if (Mathf.Abs(dim - shown) < 0.01f) return;
            shown = dim;
            Ease(Lamps, dim);
            Ease(Glow, dim);
        }

        static void Ease(MeshRenderer r, float dim)
        {
            if (r != null) Look.Fade(r, r.sharedMaterial.GetColor(BaseColor) * dim, Color.black, 0.999f);
        }

        void OnDestroy() { foreach (Mesh m in Meshes) Destroy(m); }
    }
}
