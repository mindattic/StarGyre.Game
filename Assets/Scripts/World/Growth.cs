using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// What an <see cref="Outcrop"/> is made of (RSG-T186): the shapes of its limbs, their coats in the colours of the place, and what happens
    /// when one is broken. A limb is drawn lying along x, x being how far out from the middle of the ring it is: its root is past 10.6, its neck
    /// crosses the ring, its tips end inside. y goes round the ring, z along the way. Each kind draws a few limbs, once; every outcrop of
    /// it shares those meshes, turned and mirrored.
    /// </summary>
    internal abstract class Growth
    {
        internal sealed class PartShape
        {
            public string Name;
            public int Parent = -1, Hp;
            public bool Neck, Holds;            // it crosses the ring; it never breaks
            public Vector3 Pivot, Middle;
            public readonly List<(Mesh M, int Coat)> Bits = new List<(Mesh, int)>();
            public readonly List<Vector2> Prints = new List<Vector2>();     // where it stands, seen along the way, near the ring
        }
        internal sealed class Model { public readonly List<PartShape> Parts = new List<PartShape>(); public float Wide = 0.25f; }

        /// <summary>Takes down a limb, part by part.</summary>
        internal sealed class Cut
        {
            internal readonly List<(PartShape part, List<(Sculpt s, int coat)> bits)> All = new List<(PartShape, List<(Sculpt, int)>)>();

            /// <summary>The next part. With a pivot its shapes are drawn about that place.</summary>
            public int Part(string name, int parent, int hp, bool neck = false, bool holds = false, Vector3 pivot = default)
            {
                All.Add((new PartShape { Name = name, Parent = parent, Hp = hp, Neck = neck, Holds = holds, Pivot = pivot }, new List<(Sculpt, int)>()));
                return All.Count - 1;
            }
            public int Root() => Part("Root", -1, 99, false, true);
            public Sculpt On(int coat)
            {
                var bits = All[All.Count - 1].bits;
                foreach (var b in bits) if (b.coat == coat) return b.s;
                var s = new Sculpt();
                bits.Add((s, coat));
                return s;
            }
        }

        // ---------------------------------------------------------------- what a kind says of itself

        public abstract string Name { get; }
        public virtual int Shapes => 4;
        protected abstract void Shape(Cut c, int v);
        protected abstract Material[] Dress(Theme t);
        /// <summary>The colour of its dust and chips.</summary>
        public Color Chip { get; protected set; } = Color.grey;
        /// <summary>It hangs and stands straight rather than pointing at the middle.</summary>
        public virtual bool Upright => false;
        /// <summary>It has a front, and is not turned over for a change.</summary>
        public virtual bool Faced => false;
        /// <summary>How nearly two faces must agree to be rounded together; over 1 leaves every edge sharp.</summary>
        protected virtual float Crease => 0.35f;
        public virtual float Sway => 0f;        // degrees
        public virtual float Beat => 1.1f;
        public virtual float Weight => 1f;
        public virtual float Heat => 0f;

        public virtual void Risen(Outcrop o, Outcrop.Limb l) { }
        public virtual void Live(Outcrop o, Outcrop.Limb l, float dt, Game g) { }
        public virtual void Hurt(Outcrop o, Outcrop.Part p, Vector3 at) { }
        public abstract void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at);

        public virtual void Chips(Outcrop o, Vector3 at, int n)
        {
            DigDust.Puff(at, Chip, 0.55f, n, o.Speed);
            AudioHub.I.Play(Sfx.Hit, 0.2f, 0.7f);
        }

        // ---------------------------------------------------------------- made once, a slice at a time

        static readonly Dictionary<string, Model[]> stock = new Dictionary<string, Model[]>();
        static readonly List<Mesh> meshes = new List<Mesh>();
        static int stockFor, clearings;
        static bool old;

        Material[] coats;
        internal Material[] Coats => coats ??= Dress(Railscape.I != null ? Railscape.I.CurrentTheme : new Theme());
        internal Model Get(int v) => stock[Name][v];
        internal bool Made => stock.TryGetValue(Name, out Model[] all) && Array.TrueForAll(all, m => m != null);

        /// <summary>The shapes of another stage go as soon as none of them is in sight.</summary>
        internal static void ForStage(int stage)
        {
            if (stage == stockFor) return;
            stockFor = stage;
            old = true;
            Swept();
        }

        internal static void Swept()
        {
            if (!old || Outcrop.Any) return;
            old = false;
            clearings++;
            foreach (Mesh m in meshes) if (m != null) Object.Destroy(m);
            meshes.Clear();
            foreach (Mesh m in stems.Values) if (m != null) Object.Destroy(m);
            stems.Clear();
            stock.Clear();
        }

        /// <summary>Makes what is missing of it, a mesh or so at every step.</summary>
        internal IEnumerator<bool> Ready()
        {
            _ = Coats;
            int from = clearings;
            yield return true;
            if (from != clearings) yield break;
            for (int v = 0; v < Shapes; v++)
            {
                if (!stock.TryGetValue(Name, out Model[] all)) stock[Name] = all = new Model[Shapes];
                if (all[v] != null) continue;
                var was = Random.state;
                Random.InitState(186 + v * 31 + Name.Length * 7);
                var c = new Cut();
                Shape(c, v);
                Random.state = was;
                yield return true;
                if (from != clearings) yield break;        // the shelf was cleared meanwhile: it is asked for again
                var m = new Model();
                foreach (var (part, bits) in c.All)
                {
                    var cells = new HashSet<int>();
                    foreach (var (s, coat) in bits)
                    {
                        Mesh mesh = s.Done(Name + " " + part.Name);
                        meshes.Add(mesh);
                        if (Crease < 1f) Winding.Smooth(Crease, mesh);
                        yield return true;
                        if (from != clearings) yield break;
                        StarGyre.Solid.Learn(mesh);
                        Print(mesh, part, cells);
                        part.Bits.Add((mesh, coat));
                        yield return true;
                        if (from != clearings) yield break;
                    }
                    if (part.Bits.Count == 0) continue;
                    part.Middle = part.Bits[0].M.bounds.center;
                    m.Parts.Add(part);
                }
                m.Wide = Wide(m);
                all[v] = m;
            }
        }

        const float Cell = 0.3f;

        /// <summary>The cells its triangles cover, seen along the way, as far as they can come near the ring.</summary>
        static void Print(Mesh mesh, PartShape part, HashSet<int> cells)
        {
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            Vector2 off = part.Pivot;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector2 a = (Vector2)v[t[i]] + off, b = (Vector2)v[t[i + 1]] + off, c = (Vector2)v[t[i + 2]] + off;
                if (Mathf.Min(a.x, Mathf.Min(b.x, c.x)) > 15f) continue;
                float side = Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude));
                int n = Mathf.Clamp(Mathf.CeilToInt(side / Cell), 1, 40);
                for (int p = 0; p <= n; p++)
                    for (int q = 0; q <= n - p; q++)
                    {
                        Vector2 at = a + (b - a) * (p / (float)n) + (c - a) * (q / (float)n);
                        int key = Mathf.RoundToInt(at.x / Cell) * 4096 + Mathf.RoundToInt(at.y / Cell) + 2048;
                        if (cells.Add(key)) part.Prints.Add(at);
                    }
            }
        }

        static float Wide(Model m)
        {
            float half = 0.08f;
            foreach (PartShape p in m.Parts)
                foreach (Vector2 q in p.Prints)
                {
                    float r = q.magnitude;
                    if (r > Outcrop.BandIn && r < Outcrop.BandOut) half = Mathf.Max(half, Mathf.Abs(Mathf.Atan2(q.y, q.x)));
                }
            return half * 2f;
        }

        // ---------------------------------------------------------------- what they stand on

        // Out from where a limb's own foot is to the wall it comes out of, however far off that is: rock, or torn structure (RSG-T353).
        static readonly Dictionary<int, Mesh> stems = new Dictionary<int, Mesh>();
        static readonly float[] Lengths = { 8f, 15f, 27f };
        internal const float StemFrom = 13f;
        Material stemCoat;
        bool stemBuilt;

        /// <summary>A stem so long; stretch is what to set its own length to.</summary>
        internal Mesh Stem(float length, int v, out Material coat, out float stretch)
        {
            if (stemCoat == null) stemCoat = Ground(out stemBuilt);
            coat = stemCoat;
            int k = length < 11f ? 0 : length < 20f ? 1 : 2, key = k * 8 + (v & 3) * 2 + (stemBuilt ? 1 : 0);
            stretch = length / Lengths[k];
            if (stems.TryGetValue(key, out Mesh m) && m != null) return m;
            var s = new Sculpt();
            float l = Lengths[k];
            for (int i = 0; i < 3; i++)
            {
                // One right through and two beside it that stop short, so it widens toward the wall.
                Vector3 foot = V(l * 1.04f, (i == 0 ? 0f : 1.3f + 0.05f * l) * (i == 1 ? 1f : -1f), 1.6f * S(v, i + 3)), head = V(i == 0 ? -1f : l * (0.2f + 0.3f * H(v, i)), 0.5f * S(v, i + 5), 0.6f * S(v, i + 7));
                float wide = (i == 0 ? 1.9f : 1.6f) * Mathf.Lerp(1.5f, 0.75f, k * 0.5f);
                if (Pieces.Count("cliff") == 0) s.Lump((foot + head) * 0.5f, new Vector3((foot - head).magnitude * 0.55f, 2.2f, 2.2f), Quaternion.identity, 0.24f, 10, 8);
                else if (stemBuilt) s.Reach("girders", v * 3 + i, i == 0 ? 0 : 1, foot, head, wide, 120f * i);
                else s.Reach("cliff", v * 3 + i, i == 0 ? 0 : 1, foot, head, wide, 120f * i);
            }
            m = s.Done("Stem");
            Winding.Smooth(0.6f, m);
            stems[key] = m;
            return m;
        }

        // ---------------------------------------------------------------- what they are drawn with

        protected static float H(int a, int b = 0) => Forms.Hash(a + 11, b + 3);
        protected static float S(int a, int b = 0) => H(a, b) * 2f - 1f;
        protected static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);

        /// <summary>The middle line of a limb: it winds a little, and crosses the ring where it is meant to.</summary>
        protected static Vector3 Line(int v, float x, float wind = 0.7f)
        {
            float a = 0.36f + 0.08f * (v % 3), p = v * 2.1f;
            return new Vector3(x, wind * (Mathf.Sin(a * x + p) - Mathf.Sin(a * 8f + p)), (x - 8f) * 0.16f * S(v, 40) + 0.5f * wind * Mathf.Sin(a * 1.3f * x + p * 2f));
        }

        /// <summary>A round length along a limb from x0 to x1; off is how it lies beside the middle line, and it may turn about that.</summary>
        protected static Sculpt Run(Sculpt s, int v, float x0, float x1, float r0, float r1, int sides, int steps, Vector2 off = default, float twist = 0f, float rough = 0f, float flat = 1f, float wind = 0.7f)
        {
            var at = new Vector3[steps + 1];
            var r = new float[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps, x = Mathf.Lerp(x0, x1, u), a = twist * x, c = Mathf.Cos(a), n = Mathf.Sin(a);
                at[i] = Line(v, x, wind) + V(0f, off.x * c - off.y * n, off.x * n + off.y * c);
                r[i] = Mathf.Lerp(r0, r1, u) * (1f + rough * S(v * 7 + i, Mathf.RoundToInt(off.x * 9f) + 5));
            }
            return s.Tube(at, r, sides, flat);
        }

        /// <summary>A many-sided spear, running to a cut point.</summary>
        protected static Sculpt Spear(Sculpt s, Vector3 a, Vector3 b, float r, float point = 0.78f)
            => s.Tube(new[] { a, Vector3.Lerp(a, b, point), Vector3.Lerp(a, b, point + (1f - point) * 0.6f), b }, new[] { r, r * 0.9f, r * 0.5f, 0f }, 6);

        /// <summary>What a limb grows from, 13 out and on: the ground or wall of the place, or a drifting mass of it where there is neither.</summary>
        protected void Bed(Cut c, int coat, int v, bool built = false)
        {
            Sculpt s = c.On(coat);
            v += Name[0] * 5 + Name.Length;             // no two kinds have the same one
            if (built) { Torn(s, v); return; }
            for (int i = 0; i < 6; i++)
            {
                float x = 14.6f + 1.75f * i, w = 1.7f + 0.33f * i;
                s.Lump(V(x, 1.5f * S(v, i), 1.4f * S(v, i + 9)), new Vector3(w * 1.1f, w * (0.95f + 0.3f * H(v, i + 20)), w * 1.25f), Quaternion.Euler(50f * S(v, i + 30), 60f * S(v, i + 40), 0f), 0.2f, 8, 6);
            }
        }

        // A piece torn out of something built: an eight-sided trunk of it stepped from frame to frame, plated over, with its ribs and
        // conduits bare where it came away.
        static void Torn(Sculpt s, int v)
        {
            float[] x = { 13.9f, 14.5f, 14.7f, 17.1f, 17.3f, 17.9f, 18.1f, 21f, 21.2f, 24.8f }, r = { 1.05f, 1.35f, 1.7f, 1.95f, 1.6f, 1.65f, 2.35f, 2.7f, 2.3f, 2f };
            var rings = new List<Vector3[]>();
            for (int i = 0; i < x.Length; i++)
            {
                var ring = new Vector3[8];
                float shift = 0.5f * S(v, i / 2), deep = 0.3f * i * (0.7f + 0.3f * H(v, 9));
                for (int k = 0; k < 8; k++)
                {
                    float a = (k + 0.5f) * Tunnel.TwoPi / 8f;
                    ring[k] = V(x[i] + (i == 0 ? 0.7f * S(v, k + 10) : 0f), shift + Mathf.Cos(a) * r[i] * 1.08f, deep * 0.35f + Mathf.Sin(a) * r[i] * (1.1f + 0.1f * H(v, i)));
                }
                rings.Add(ring);
            }
            Forms.Loft(s, rings);
            // Plating laid on in sheets of many sizes, some of it lifting.
            for (int i = 0; i < 16; i++)
            {
                float at = 15f + 9f * H(v, i + 20), a = (int)(H(v, i + 40) * 7.99f) * Tunnel.TwoPi / 8f;
                int n = 1;
                while (n + 2 < x.Length && x[n + 1] < at) n++;
                Vector3 o = V(0f, Mathf.Cos(a), Mathf.Sin(a)), mid = (rings[n][0] + rings[n][4] + rings[n + 1][0] + rings[n + 1][4]) * 0.25f;
                float face = Mathf.Min(r[n], r[n + 1]) * 0.94f;
                s.Box(V(at, mid.y, mid.z) + o * (face - 0.05f), new Vector3(0.7f + 1.6f * H(v, i + 80), 0.5f + 0.9f * H(v, i + 100), 0.4f + 0.3f * H(v, i + 120)), Quaternion.LookRotation(o, Vector3.right) * Forge.Turn(90f) * Quaternion.Euler(4f * S(v, i + 140), 5f * S(v, i + 160), 0f));
            }
            // Ribs and conduits out of the torn end, bent as they broke.
            for (int i = 0; i < 9; i++)
            {
                float a = i * Tunnel.TwoPi / 9f + v, len = 0.8f + 1.1f * H(v, i + 180);
                Vector3 from = V(14.6f, Mathf.Cos(a) * 1.15f, Mathf.Sin(a) * 1.2f), mid = from + V(-len * 0.6f, 0.15f * S(v, i + 200), 0.15f * S(v, i + 210)), to = mid + V(-len * 0.4f, 0.4f * S(v, i + 220), 0.4f * S(v, i + 230));
                if (i % 3 == 0) s.Limb(new[] { from, mid, to }, new[] { 0.13f, 0.12f, 0.1f }, 7, 3);
                else s.Beam(from, mid, 0.2f).Beam(mid, to, 0.17f);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = 3.6f + 0.75f * i + 0.3f * S(v, i + 240);
                Vector3 o = V(0f, Mathf.Cos(a), Mathf.Sin(a));
                s.Limb(new[] { V(14.8f, 0f) + o * 1.8f, V(17.6f, 0f) + o * 2.2f, V(20f, 0f, 0.6f) + o * 2.75f, V(24f, 0f, 1f) + o * 2.4f }, new[] { 0.16f, 0.2f, 0.2f, 0.18f }, 7, 4);
            }
        }

        protected static Color Lift(Color c, float least) { float m = Mathf.Max(0.01f, c.maxColorComponent); Color d = m < least ? c * (least / m) : c; d.a = 1f; return d; }
        /// <summary>The ground, wall or wreck this place is made of.</summary>
        protected static Material Ground(out bool built)
        {
            Kin k = Place.Natural;
            Color c = Lift(Place.Tint(k), 0.2f);
            built = k == Kin.Hull || k == Kin.Plate || k == Kin.Truss || k == Kin.Tower;
            Surface s = built ? Surface.Plate : k == Kin.Ice || k == Kin.Crystal ? Surface.Ice : k == Kin.Flesh ? Surface.Hide : k == Kin.Stone ? Surface.Stone : Surface.Rock;
            return Skins.Of(s, c, built ? 4f : 5f, 0.05f);
        }
        protected static Material Ground() => Ground(out _);

        // ---------------------------------------------------------------- how they go

        protected static void Ring(float volume, float pitch) => AudioHub.I.Play(Sfx.Ping, volume, pitch);
        /// <summary>What it sounds like when it goes.</summary>
        protected virtual Sfx Voice => Sfx.Rock;
        protected void Crack(Outcrop.Part p, float pitch, float shake = 0.1f)
        {
            AudioHub.I.Play(Voice, p.Shape.Neck ? 0.5f : 0.25f, pitch);
            if (p.Shape.Neck) Juice.I.Shake(shake);
        }
        protected static void Metal(Outcrop o, Vector3 at, int n)
        {
            Effects.I.Sparks(at, new Color(1f, 0.72f, 0.36f), Mathf.Min(5, n));
            AudioHub.I.Play(Sfx.Hit, 0.22f, 1.15f);
        }
        protected static Vector3 Mid(Outcrop.Part p) => p.T.TransformPoint(p.Shape.Middle);
        /// <summary>The way round the ring at a limb, in the outcrop's own terms.</summary>
        protected static Vector3 Round(Outcrop.Limb l, int side) => new Vector3(-Mathf.Sin(l.Turn), Mathf.Cos(l.Turn), 0f) * side;
        protected static Vector3 Out(Outcrop.Limb l) => new Vector3(Mathf.Cos(l.Turn), Mathf.Sin(l.Turn), 0f);
    }
}
