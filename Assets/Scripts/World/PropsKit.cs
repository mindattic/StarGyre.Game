using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The small things themselves (RSG-T310): each is modelled once into a single mesh that carries the colours of its parts, its
    /// lamps, and how it sways or runs, so that every one of its kind in view is a single draw. Its foot is at 0 and it grows
    /// along +y: up from a floor, down from a roof, or out of a wall, whose upward way is then +z. Creatures look along +z.
    /// </summary>
    sealed class PropDef
    {
        public string Name;
        public Surface Skin = Surface.Plate;
        public float Tile = 2.4f;
        /// <summary>In metres at size 1: half its width at the foot, how far it stands out, and how deep its foot is set in.</summary>
        public float Foot = 0.5f, High = 1f, Sink = 0.04f;
        public float Min = 0.9f, Max = 1.15f;
        /// <summary>Of the same stuff as what it stands on, so it takes that colour.</summary>
        public bool Native;
        /// <summary>It is square and was set down by somebody: the ones of a group stand nearly in line.</summary>
        public bool Square;
        /// <summary>It grows, or lies as it fell: it follows a slope that a thing set down would slide off.</summary>
        public bool Grows;
        /// <summary>How far a paint may be taken from: one of these, a little lighter or darker.</summary>
        public Color[] Paints;
        public float Rate, Swing;
        public Func<PropKit, PropKit> Model;

        /// <summary>A wheel that turns in it: where, how it lies, how far round it starts and how fast it goes, in degrees.</summary>
        public sealed class Wheel
        {
            public string Name;
            public PropDef Def;
            public Vector3 At;
            public Quaternion Lie;
            public float First, Rate;
            // Seen along y these angles run the other way.
            public Matrix4x4 Now(float t) => Matrix4x4.TRS(At, Lie * Quaternion.Euler(0f, -(First + Rate * t), 0f), Vector3.one);
        }
        public Wheel[] Wheels;
        /// <summary>Others of its kind: whichever comes up stands in its place, so a row of them is not one thing over and over.</summary>
        public List<PropDef> Also;

        // What is to be drawn this frame.
        public const int Most = 250;
        public Mesh Mesh;
        public Material M;
        public readonly Matrix4x4[] At = new Matrix4x4[Most];
        public readonly Vector4[] Tints = new Vector4[Most], Ways = new Vector4[Most];
        public int Count;
        /// <summary>How far its farthest part is from the line it stands on.</summary>
        public float Reach;

        public void Draw(in Matrix4x4 at, in Vector4 tint, float round, float swing, float place)
        {
            if (Count >= Most) return;
            At[Count] = at;
            Tints[Count] = tint;
            Ways[Count++] = new Vector4(round, swing, place, 0f);
        }
    }

    /// <summary>Joins modelled parts into one mesh with their colours, light and motion.</summary>
    sealed class PropKit
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<Vector4> m = new List<Vector4>();
        readonly List<int> t = new List<int>();
        static readonly List<Vector3> pv = new List<Vector3>(), pn = new List<Vector3>();

        /// <summary>One part. lit is how brightly it shines, move where each of its points swings to (and how late, in radians);
        /// grime darkens it toward its foot, crease as in Winding.Smooth.</summary>
        public PropKit Add(Color colour, Action<Sculpt> make, float lit = 0f, Func<Vector3, Vector4> move = null, float grime = 0.4f, float crease = 0.35f)
        {
            var s = new Sculpt();
            make(s);
            Mesh one = s.Done("prop part");
            Winding.Smooth(crease, one);
            one.GetVertices(pv);
            one.GetNormals(pn);
            int from = v.Count;
            for (int i = 0; i < pv.Count; i++)
            {
                Vector3 p = pv[i];
                float dirt = lit > 0f ? 1f : (1f - grime * (1f - Mathf.SmoothStep(0f, 1f, p.y / 0.7f))) * (1f + 0.22f * Modelling.Noise(p * 1.7f, 11f));
                Color k = colour * dirt;
                k.a = lit;
                v.Add(p); n.Add(pn[i]); c.Add(k);
                m.Add(move != null ? move(p) : Vector4.zero);
            }
            foreach (int i in one.triangles) t.Add(from + i);        // rocks share their corners
            UnityEngine.Object.Destroy(one);
            return this;
        }

        public Mesh Done(string name)
        {
            var mesh = new Mesh { name = "prop " + name };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, m); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    static class PropShapes
    {
        static readonly Dictionary<string, PropDef> all = new Dictionary<string, PropDef>();
        static Material source;
        static bool looked;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Color C(float r, float g, float b) => new Color(r, g, b);
        static float H(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f, 1f);
        static Vector3 Polar(float a, float r, float y) => new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);

        // Painted steel, bare iron, rust, timber, rope, bone, and the lamps.
        static readonly Color Paint = C(0.95f, 0.95f, 0.95f), Iron = C(0.2f, 0.21f, 0.23f), Dark = C(0.09f, 0.09f, 0.1f), Rust = C(0.36f, 0.19f, 0.11f), Wood = C(0.36f, 0.26f, 0.17f), Rope = C(0.42f, 0.36f, 0.26f), Bone = C(0.62f, 0.57f, 0.47f);
        static readonly Color Warm = C(1f, 0.72f, 0.36f), White = C(0.85f, 0.94f, 1f), Green = C(0.35f, 1f, 0.55f), Amber = C(1f, 0.55f, 0.12f);
        static readonly Color[] Drums = { C(0.34f, 0.14f, 0.09f), C(0.13f, 0.21f, 0.3f), C(0.4f, 0.3f, 0.11f), C(0.24f, 0.25f, 0.24f), C(0.16f, 0.25f, 0.18f) };
        static readonly Color[] Boxes = { C(0.26f, 0.28f, 0.29f), C(0.31f, 0.27f, 0.18f), C(0.17f, 0.24f, 0.25f), C(0.33f, 0.19f, 0.12f) };
        static readonly Color[] Machines = { C(0.42f, 0.34f, 0.14f), C(0.25f, 0.29f, 0.31f), C(0.21f, 0.28f, 0.24f) };
        static readonly Color[] Brasses = { C(0.42f, 0.31f, 0.14f), C(0.3f, 0.3f, 0.3f), C(0.36f, 0.22f, 0.12f) };
        static readonly Color[] Plain = { C(1f, 1f, 1f) };
        static readonly Color[] Leaves = { C(1f, 1f, 1f), C(0.8f, 0.95f, 0.7f), C(1.1f, 0.95f, 0.6f) };
        static readonly Color[] Corals = { C(0.55f, 0.26f, 0.22f), C(0.5f, 0.38f, 0.2f), C(0.36f, 0.24f, 0.42f), C(0.24f, 0.4f, 0.38f) };

        /// <summary>Known by name; its mesh and material are there after <see cref="Ready"/>.</summary>
        public static PropDef Of(string name)
        {
            if (all.Count == 0) Fill();
            if (all.TryGetValue(name, out PropDef d)) return d;
            Debug.LogError("[StarGyre] no prop called " + name);
            return all["rubble"];
        }

        /// <summary>Whether this machine can draw them at all.</summary>
        public static bool Able()
        {
            if (!looked)
            {
                looked = true;
                source = Resources.Load<Material>("Materials/prop-00");
                if (source != null && (source.shader == null || !source.shader.isSupported || !SystemInfo.supportsInstancing)) source = null;
                if (source == null) Debug.LogWarning("[StarGyre] no props on this device");
            }
            return source != null;
        }

        static readonly Dictionary<(Surface, float), Material> skins = new Dictionary<(Surface, float), Material>();

        public static bool Ready(PropDef d)
        {
            if (d.Mesh != null && d.M != null) return true;
            if (!Able()) return false;
            // Sculpt's lumps throw dice; the game's own must fall as they would have.
            UnityEngine.Random.State was = UnityEngine.Random.state;
            int seed = 17;
            foreach (char k in d.Name) seed = seed * 31 + k;
            UnityEngine.Random.InitState(seed);
            d.Mesh = d.Model(new PropKit()).Done(d.Name);
            UnityEngine.Random.state = was;
            Bounds b = d.Mesh.bounds;
            d.Reach = Mathf.Max(Mathf.Max(-b.min.x, b.max.x), Mathf.Max(-b.min.z, b.max.z));
            if (!skins.TryGetValue((d.Skin, d.Tile), out d.M) || d.M == null)
            {
                Material like = Skins.Of(d.Skin, Color.gray, d.Tile);
                d.M = new Material(source) { name = "prop-" + d.Skin, enableInstancing = true };
                if (like.HasProperty("_Pattern"))
                {
                    d.M.SetTexture("_Pattern", like.GetTexture("_Pattern"));
                    d.M.SetTexture("_Bumps", like.GetTexture("_Bumps"));
                    d.M.SetFloat("_Gloss", like.GetFloat("_Gloss"));
                }
                d.M.SetFloat("_Tile", d.Tile);
                skins[(d.Skin, d.Tile)] = d.M;
            }
            return true;
        }

        /// <summary>
        /// Wheels in mesh, lying in the plane that turn sets square to y, off along their axles. Each is given by its teeth, the wheel it is
        /// driven by, and the way from that one's middle to its own; the first, driven by none (-1), by its place.
        /// </summary>
        static PropDef.Wheel[] Train(Quaternion turn, float off, params (int teeth, int by, float x, float z)[] all)
        {
            var made = new PropDef.Wheel[all.Length];
            var at = new Vector2[all.Length];
            var first = new float[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                var (n, by, x, z) = all[i];
                float rate = 26f;
                if (by < 0) at[i] = new Vector2(x, z);
                else
                {
                    Vector2 way = new Vector2(x, z).normalized;
                    int m = all[by].teeth;
                    at[i] = at[by] + way * ((n + m) * 0.05f);
                    first[i] = Wheelwork.Meshed(first[by], m, n, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                    rate = made[by].Rate * -m / n;
                }
                made[i] = new PropDef.Wheel { Name = "wheel" + n, At = turn * V(at[i].x, 0f, at[i].y) + (turn * Vector3.up) * off, Lie = turn, Rate = rate, First = first[i] };
            }
            return made;
        }

        // ---------------------------------------------------------------- shapes used again and again

        /// <summary>A thing turned on a lathe, standing on y: (height, radius) from the foot up.</summary>
        static Sculpt Turned(this Sculpt s, Vector3 foot, int sides, params (float y, float r)[] line)
        {
            var p = new Vector3[line.Length];
            var r = new float[line.Length];
            for (int i = 0; i < p.Length; i++) { p[i] = foot + Vector3.up * line[i].y; r[i] = line[i].r; }
            return s.Tube(p, r, sides);
        }

        /// <summary>A blade or leaf with two faces, from its root over to its tip, wide in the middle.</summary>
        static Sculpt Leaf(this Sculpt s, Vector3 root, Vector3 mid, Vector3 tip, float wide)
        {
            Vector3 side = Vector3.Cross(tip - root, Vector3.up).normalized * (wide * 0.5f), low = Vector3.Lerp(root, mid, 0.5f) + Vector3.up * wide * 0.1f;
            s.Sheet(root - side * 0.25f, root + side * 0.25f, low + side * 0.8f, low - side * 0.8f);
            s.Sheet(low - side * 0.8f, low + side * 0.8f, mid + side, mid - side);
            return s.Sheet(mid - side, mid + side, tip + side * 0.04f, tip - side * 0.04f);
        }

        /// <summary>A stone point: a fat foot, a waist, an uneven run to its tip. y goes whichever way it hangs.</summary>
        static Sculpt Spike(this Sculpt s, Vector3 foot, float high, float wide, Vector2 lean, int seed)
        {
            const int n = 6;
            var p = new Vector3[n + 1];
            var r = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                p[i] = foot + V(lean.x * u * u + 0.06f * wide * (H(seed, i) - 0.5f), high * u - 0.3f * (1f - u), lean.y * u * u);
                r[i] = i == n ? 0f : wide * (Mathf.Pow(1f - u, 0.75f) * 0.62f + 0.38f * Mathf.Pow(1f - u, 6f)) * (0.88f + 0.3f * H(seed, i + 9));
            }
            return s.Tube(p, r, 9);
        }

        /// <summary>A hung or standing strand through the points given by u, 0 at its foot.</summary>
        static Sculpt Strand(this Sculpt s, int steps, int sides, Func<float, Vector3> at, Func<float, float> thick)
        {
            var p = new Vector3[steps + 1];
            var r = new float[steps + 1];
            for (int i = 0; i <= steps; i++) { float u = i / (float)steps; p[i] = at(u); r[i] = Mathf.Max(0f, thick(u)); }
            return s.Tube(p, r, sides);
        }

        static Sculpt Crate(this Sculpt s, Vector3 c, Vector3 size, float turn) => s.Box(c + Vector3.up * size.y * 0.5f, size, Quaternion.Euler(0f, turn, 0f));

        /// <summary>The angle iron round a crate's edges, and its lid's battens.</summary>
        static Sculpt Bound(this Sculpt s, Vector3 foot, Vector3 size, float turn, float thick)
        {
            Quaternion q = Quaternion.Euler(0f, turn, 0f);
            Vector3 P(float x, float y, float z) => foot + q * new Vector3(x * size.x * 0.5f, y * size.y, z * size.z * 0.5f);
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    s.Beam(P(a, 0f, b), P(a, 1f, b), thick);
                    s.Beam(P(-1f, a > 0 ? 1f : 0.04f, b), P(1f, a > 0 ? 1f : 0.04f, b), thick);
                    s.Beam(P(b, a > 0 ? 1f : 0.04f, -1f), P(b, a > 0 ? 1f : 0.04f, 1f), thick);
                }
            for (int a = -1; a <= 1; a += 2) s.Beam(P(a * 0.35f, 1.02f, -1f), P(a * 0.35f, 1.02f, 1f), thick * 1.2f);
            return s;
        }

        /// <summary>Swaying as grass does: nothing at the foot, all of it at the top.</summary>
        static Func<Vector3, Vector4> Sways(float much, float high) => p => { float u = Mathf.Clamp01(p.y / high); return new Vector4(much * u * u, 0f, much * 0.4f * u * u, p.x * 1.3f + p.z); };

        static Func<Vector3, Vector4> Steps(float late, float much, float from) => p => { float u = Mathf.Clamp01((from - p.y) / Mathf.Max(0.01f, from)); return new Vector4(0f, much * 0.6f * u, much * u, late); };

        /// <summary>A shape modelled elsewhere, known by its name from then on.</summary>
        public static void Add(PropDef d, Func<PropKit, PropKit> model) { if (all.Count == 0) Fill(); Def(d, model); }

        static void Def(PropDef d, Func<PropKit, PropKit> model) { d.Model = model; all[d.Name] = d; }

        static void Fill()
        {
            Industry();
            Towns();
            Rocks();
            Growing();
            Sea();
            Old();
            Space();
            Creatures();
            Generated();
        }

        // ---------------------------------------------------------------- the generated pieces (RSG-T351)

        /// <summary>
        /// A prop out of <see cref="Pieces"/>, one for each of those named; they take the name of an older shape and its place. size is its
        /// longest side, foot half its width at size 1; lie tips it over, in degrees, and it is let down till it rests.
        /// </summary>
        static void Gen(string name, string kind, int[] which, float size, float foot, Color[] paints, Surface skin = Surface.Plate, float tile = 2.4f, float shade = 1f, bool native = false, bool grows = false, bool square = false, float sink = 0.06f, float min = 0.8f, float max = 1.4f, float lie = 0f, bool hangs = false, float grime = 0.4f)
        {
            if (Pieces.Count(kind) == 0) return;        // the older shape will do
            PropDef first = null;
            foreach (int w in which)
            {
                var d = new PropDef { Name = first == null ? name : name + "_" + (char)('a' + w), Foot = foot, High = Mathf.Lerp(size, foot * 1.2f, Mathf.Abs(Mathf.Sin(lie * Mathf.Deg2Rad))), Sink = sink, Skin = skin, Tile = tile, Paints = paints, Native = native, Grows = grows, Square = square, Min = min, Max = max };
                Def(d, k => k.Add(C(shade, shade, shade), s =>
                {
                    if (hangs) { s.Reach(kind, w, 1, V(0f, -0.1f, 0f), V(0f, size, 0f)); return; }
                    var m = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(lie, w * 77f, 0f), Vector3.one * size);
                    float low = Pieces.Low(kind, w, 1, m);
                    s.Piece(kind, w, 1, Matrix4x4.Translate(Vector3.down * low) * m);
                }, crease: 0.7f, grime: grime));
                if (first == null) { first = d; first.Also = new List<PropDef>(); }
                else first.Also.Add(d);
            }
        }

        static void Generated()
        {
            Color[] steel = { C(0.36f, 0.37f, 0.38f), C(0.3f, 0.24f, 0.18f), C(0.24f, 0.28f, 0.28f) }, rust = { C(0.34f, 0.2f, 0.13f), C(0.27f, 0.21f, 0.17f), C(0.22f, 0.23f, 0.24f) };
            Color[] burnt = { C(0.2f, 0.19f, 0.19f), C(0.26f, 0.2f, 0.17f), C(0.17f, 0.19f, 0.22f) }, bark = { C(0.24f, 0.18f, 0.12f), C(0.2f, 0.17f, 0.13f) }, hoods = { C(0.44f, 0.34f, 0.3f), C(0.4f, 0.38f, 0.32f), C(0.32f, 0.3f, 0.38f) };
            Color[] pale = { Bone, Bone * 0.8f }, cars = { C(0.3f, 0.14f, 0.1f), C(0.16f, 0.22f, 0.28f), C(0.32f, 0.3f, 0.25f), C(0.2f, 0.2f, 0.21f) }, iced = { C(0.4f, 0.46f, 0.5f), C(0.32f, 0.36f, 0.38f) };
            // Stone, crystal and what grows.
            Gen("stalagmite", "dripstone", new[] { 3, 5, 6, 9 }, 3f, 0.75f, null, Surface.Rock, 3f, 1.08f, true, true, max: 1.7f, min: 0.6f, sink: 0.12f);
            Gen("stalactite", "dripstone", new[] { 7, 8, 0, 1 }, 3.2f, 0.75f, null, Surface.Rock, 3f, 1.08f, true, true, max: 1.7f, min: 0.6f, sink: 0.12f, hangs: true);
            Gen("crystal", "crystal_cluster", new[] { 0, 2, 3, 5, 6, 8 }, 2.3f, 0.75f, null, Surface.Ice, 3f, 1.25f, true, true, max: 1.8f, min: 0.6f, sink: 0.14f, grime: 0.2f);
            Gen("staghorn", "coral", new[] { 0, 2 }, 1.8f, 0.6f, Corals, Surface.Sand, 1.6f, 1f, false, true, max: 1.7f, min: 0.7f, sink: 0.1f);
            Gen("tubes", "coral", new[] { 6, 7 }, 1.7f, 0.5f, Corals, Surface.Sand, 1.6f, 1f, false, true, max: 1.7f, min: 0.7f, sink: 0.1f);
            Gen("plates", "coral", new[] { 4, 5 }, 1.8f, 0.8f, Corals, Surface.Sand, 1.6f, 1f, false, true, max: 1.8f, min: 0.7f, sink: 0.1f);
            Gen("caps", "fungus", new[] { 5, 7, 2, 3 }, 1.6f, 0.55f, hoods, Surface.Hide, 2f, 1f, false, true, max: 1.8f, min: 0.5f, sink: 0.08f);
            Gen("pods", "fungus", new[] { 6, 8, 9 }, 1.5f, 0.45f, hoods, Surface.Hide, 2f, 1f, false, true, max: 1.6f, min: 0.6f, sink: 0.08f);
            Gen("stump", "roots", new[] { 3 }, 1.7f, 0.75f, bark, Surface.Hide, 2f, 1f, false, true, max: 1.6f, sink: 0.14f);
            Gen("rootball", "roots", new[] { 0, 1 }, 1.8f, 0.85f, bark, Surface.Hide, 2f, 1f, false, true, max: 1.6f, sink: 0.14f);
            Gen("snag", "roots", new[] { 2, 7, 6 }, 4.4f, 0.55f, bark, Surface.Hide, 2f, 1f, false, true, max: 1.5f, sink: 0.14f);
            Gen("log", "roots", new[] { 4, 5, 8 }, 3f, 1.2f, bark, Surface.Hide, 2f, 1f, false, true, max: 1.5f, sink: 0.16f, lie: 90f);
            Gen("bones", "bones", new[] { 0, 2, 3, 4, 7 }, 1.4f, 0.65f, pale, Surface.Sand, 3f, 1f, false, true, max: 1.9f, sink: 0.12f);
            Gen("ribs", "bones", new[] { 6, 9, 8 }, 3f, 0.6f, pale, Surface.Sand, 3f, 1f, false, true, max: 1.7f, sink: 0.2f);
            // Works and yards.
            Gen("genset", "machines", new[] { 0, 5 }, 2f, 0.95f, Machines, square: true);
            Gen("engine", "machines", new[] { 3, 6, 2 }, 2f, 0.95f, Machines, square: true, max: 1.6f);
            Gen("pumpset", "machines", new[] { 4 }, 2.1f, 1f, Machines, square: true);
            Gen("valvetree", "machines", new[] { 7, 8 }, 2.4f, 0.65f, steel, square: true, max: 1.5f);
            Gen("transformer", "machines", new[] { 1 }, 2.1f, 0.85f, steel, square: true, max: 1.6f);
            Gen("gas", "cargo", new[] { 0, 2 }, 1.9f, 0.65f, steel, square: true);
            Gen("reel", "cargo", new[] { 1 }, 1.9f, 0.9f, Plain, shade: 0.34f, square: true);
            Gen("crate", "cargo", new[] { 3, 4, 6 }, 1.6f, 0.8f, Boxes, square: true);
            Gen("canister", "cargo", new[] { 7, 8, 9 }, 1.5f, 0.45f, Drums, square: true);
            Gen("orecart", "mine_gear", new[] { 0 }, 2f, 1f, rust, square: true);
            Gen("minegear", "mine_gear", new[] { 4, 6, 7 }, 1.6f, 0.75f, rust, max: 1.5f);
            Gen("girderfall", "girders", new[] { 0, 2, 3, 5, 6, 9 }, 5f, 1.6f, rust, grows: true, sink: 0.12f, lie: 82f, max: 1.5f);
            Gen("torn", "wreck_parts", new[] { 1, 3, 4, 7, 0, 8 }, 2.4f, 1f, burnt, grows: true, sink: 0.16f, max: 1.9f);
            // The sea's, the ice's, the city's and the laboratory's.
            Gen("chain", "sea_salvage", new[] { 0 }, 2f, 0.95f, rust, grows: true);
            Gen("buoy", "sea_salvage", new[] { 1 }, 3f, 0.75f, new[] { C(0.4f, 0.17f, 0.1f), C(0.38f, 0.32f, 0.14f) }, max: 1.5f);
            Gen("capstan", "sea_salvage", new[] { 2, 4 }, 1.3f, 0.55f, rust);
            Gen("anchor", "sea_salvage", new[] { 3 }, 3f, 0.9f, rust, grows: true, sink: 0.2f, lie: 62f, max: 1.7f);
            Gen("propeller", "sea_salvage", new[] { 5 }, 2.6f, 1.1f, rust, grows: true, sink: 0.25f, lie: 24f, max: 1.7f);
            Gen("relic", "frozen_relics", new[] { 0, 1 }, 2.8f, 1.3f, iced, grows: true, sink: 0.2f);
            Gen("weathermast", "frozen_relics", new[] { 2, 4 }, 4f, 0.7f, iced, sink: 0.12f);
            Gen("icedcrates", "frozen_relics", new[] { 3 }, 1.9f, 0.95f, iced, sink: 0.14f);
            Gen("carwreck", "city_street", new[] { 0, 3 }, 3.4f, 1.5f, cars, grows: true, sink: 0.08f, min: 0.95f, max: 1.15f);
            Gen("barrier", "city_street", new[] { 1 }, 2.4f, 1.1f, steel, square: true);
            Gen("streetrubble", "city_street", new[] { 4, 8 }, 2.6f, 1.2f, new[] { C(0.3f, 0.29f, 0.28f), C(0.24f, 0.24f, 0.25f) }, Surface.Stone, 3f, grows: true, sink: 0.12f);
            Gen("cooler", "city_street", new[] { 5 }, 1.8f, 0.85f, steel, square: true);
            Gen("bins", "city_street", new[] { 7 }, 2f, 0.95f, new[] { C(0.17f, 0.24f, 0.21f), C(0.24f, 0.25f, 0.28f) }, square: true);
            Gen("labarm", "lab_gear", new[] { 0 }, 2.2f, 0.75f, new[] { C(0.42f, 0.42f, 0.4f), C(0.42f, 0.3f, 0.12f) }, square: true, tile: 4f);
            Gen("centrifuge", "lab_gear", new[] { 1, 5 }, 1.6f, 0.65f, steel, square: true, tile: 4f, shade: 1.2f);
            Gen("labrack", "lab_gear", new[] { 2 }, 2.3f, 0.6f, steel, square: true, tile: 4f, shade: 1.2f);
            Gen("trolley", "lab_gear", new[] { 4 }, 1.4f, 0.65f, steel, square: true, tile: 4f, shade: 1.3f);
        }

        // ---------------------------------------------------------------- works, yards, trenches

        static PropKit Drum(PropKit k) => k
            .Add(Paint, s => s.Turned(Vector3.zero, 14, (0f, 0.42f), (0.04f, 0.45f), (0.42f, 0.45f), (0.45f, 0.485f), (0.49f, 0.485f), (0.52f, 0.45f), (0.88f, 0.45f), (0.91f, 0.485f), (0.95f, 0.485f), (0.98f, 0.45f), (1.3f, 0.45f), (1.34f, 0.47f), (1.36f, 0.43f), (1.31f, 0.41f)))
            .Add(Iron * 1.6f, s => s.Rod(V(0.24f, 1.3f, 0f), V(0.24f, 1.36f, 0f), 0.06f, 7).Rod(V(-0.2f, 1.3f, 0.14f), V(-0.2f, 1.35f, 0.14f), 0.035f, 6))
            .Add(Paint * 0.5f, s => s.Turned(V(0f, 0.58f, 0f), 14, (0f, 0.456f), (0.24f, 0.456f)));

        static void Industry()
        {
            Def(new PropDef { Name = "drum", Foot = 0.48f, High = 1.4f, Paints = Drums, Tile = 1.8f }, Drum);
            Def(new PropDef { Name = "drumdown", Foot = 0.5f, High = 0.95f, Sink = 0.05f, Paints = Drums, Tile = 1.8f }, k => k
                .Add(Paint, s => s.Tube(new[] { V(-0.68f, 0.45f, 0f), V(-0.64f, 0.45f, 0f), V(-0.24f, 0.45f, 0f), V(-0.2f, 0.45f, 0f), V(-0.16f, 0.45f, 0f), V(0.2f, 0.45f, 0f), V(0.24f, 0.45f, 0f), V(0.28f, 0.45f, 0f), V(0.64f, 0.45f, 0f), V(0.68f, 0.45f, 0f) }, new[] { 0.42f, 0.45f, 0.45f, 0.485f, 0.45f, 0.45f, 0.485f, 0.45f, 0.45f, 0.42f }, 14))
                .Add(Iron * 1.5f, s => s.Rod(V(0.67f, 0.62f, 0.1f), V(0.72f, 0.62f, 0.1f), 0.06f, 7)));
            Def(new PropDef { Name = "crate", Foot = 0.72f, High = 1.3f, Paints = Boxes, Square = true }, k => k
                .Add(Paint, s => s.Crate(Vector3.zero, V(1.6f, 1.2f, 1.3f), 0f))
                .Add(Paint * 0.55f, s => s.Bound(Vector3.zero, V(1.6f, 1.2f, 1.3f), 0f, 0.11f))
                .Add(Iron, s => s.Box(V(0f, 0.72f, -0.68f), V(0.3f, 0.2f, 0.08f)).Box(V(0f, 0.72f, 0.68f), V(0.3f, 0.2f, 0.08f))));
            Def(new PropDef { Name = "stack", Foot = 1.05f, High = 2.6f, Paints = Boxes, Square = true, Min = 0.85f }, k => k
                .Add(Paint, s => s.Crate(V(-0.5f, 0.12f, 0f), V(1.15f, 1.1f, 1.4f), 2f).Crate(V(0.66f, 0.12f, 0.05f), V(1f, 0.95f, 1.35f), -3f))
                .Add(Paint * 0.7f, s => s.Crate(V(-0.25f, 1.24f, 0f), V(1.3f, 0.9f, 1.15f), 9f))
                .Add(Paint * 0.45f, s => s.Bound(V(-0.5f, 0.12f, 0f), V(1.15f, 1.1f, 1.4f), 2f, 0.09f).Bound(V(0.66f, 0.12f, 0.05f), V(1f, 0.95f, 1.35f), -3f, 0.09f).Bound(V(-0.25f, 1.24f, 0f), V(1.3f, 0.9f, 1.15f), 9f, 0.09f))
                .Add(Wood, s => { for (int i = -1; i <= 1; i++) s.Box(V(0.05f, 0.06f, i * 0.55f), V(2.3f, 0.12f, 0.16f)); }));
            Def(new PropDef { Name = "gas", Foot = 0.7f, High = 1.9f, Paints = new[] { C(0.36f, 0.16f, 0.11f), C(0.2f, 0.27f, 0.3f), C(0.36f, 0.35f, 0.32f) }, Square = true }, k => k
                .Add(Paint, s => { for (int i = 0; i < 4; i++) s.Turned(V((i % 2 - 0.5f) * 0.52f, 0.08f, (i / 2 - 0.5f) * 0.52f), 10, (0f, 0.2f), (0.05f, 0.23f), (1.3f, 0.23f), (1.44f, 0.17f), (1.5f, 0.07f), (1.58f, 0.07f)); })
                .Add(Iron * 1.4f, s =>
                {
                    s.Box(V(0f, 0.05f, 0f), V(1.24f, 0.1f, 1.2f));
                    for (int i = 0; i < 4; i++) { s.Beam(V((i % 2 * 2 - 1) * 0.6f, 0f, (i / 2 * 2 - 1) * 0.58f), V((i % 2 * 2 - 1) * 0.6f, 1.2f, (i / 2 * 2 - 1) * 0.58f), 0.07f); s.Rod(V((i % 2 - 0.5f) * 0.52f - 0.09f, 1.68f, (i / 2 - 0.5f) * 0.52f), V((i % 2 - 0.5f) * 0.52f + 0.09f, 1.68f, (i / 2 - 0.5f) * 0.52f), 0.06f, 6); }
                    for (int y = 0; y < 2; y++) for (int e = -1; e <= 1; e += 2) s.Beam(V(-0.6f, 0.55f + y * 0.6f, e * 0.58f), V(0.6f, 0.55f + y * 0.6f, e * 0.58f), 0.06f).Beam(V(e * 0.6f, 0.55f + y * 0.6f, -0.58f), V(e * 0.6f, 0.55f + y * 0.6f, 0.58f), 0.06f);
                }));
            Def(new PropDef { Name = "reel", Foot = 0.85f, High = 1.9f, Paints = Plain, Sink = 0.07f }, k => k
                .Add(Wood, s => { for (int e = -1; e <= 1; e += 2) s.Rod(V(e * 0.55f, 0.95f, 0f), V(e * 0.66f, 0.95f, 0f), 0.95f, 18); })
                .Add(Wood * 0.6f, s => { for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 3; i++) { Quaternion q = Quaternion.Euler(i * 60f, 0f, 0f); s.Box(V(e * 0.68f, 0.95f, 0f), V(0.05f, 0.16f, 1.76f), q); } })
                .Add(C(0.13f, 0.12f, 0.12f), s => { for (int i = 0; i < 7; i++) s.Hoop(V(-0.45f + i * 0.15f, 0.95f, 0f), Vector3.up, Vector3.forward, 0.66f, 0.085f, 16, 5); s.Strand(6, 5, u => V(0.4f, 0.24f * (1f - u) + 0.05f, 0.62f + 0.9f * u), u => 0.07f); }, grime: 0.1f)
                .Add(Iron, s => s.Rod(V(-0.76f, 0.95f, 0f), V(0.76f, 0.95f, 0f), 0.13f, 8)));
            Def(new PropDef { Name = "pipes", Foot = 1.55f, High = 1.35f, Paints = new[] { C(0.3f, 0.2f, 0.14f), C(0.27f, 0.28f, 0.29f) }, Square = true }, k => k
                .Add(Paint, s => { int left = 0; for (int row = 0; row < 3; row++) for (int i = 0; i < 4 - row; i++, left++) { float x = (i - (3 - row) * 0.5f) * 0.45f, y = 0.33f + row * 0.39f, z = 0.18f * (H(left, 3) - 0.5f); s.Tube(new[] { V(x, y, -1.7f + z), V(x, y, 1.7f + z) }, new[] { 0.215f, 0.215f }, 10); } })
                .Add(Dark, s => { for (int row = 0; row < 3; row++) for (int i = 0; i < 4 - row; i++) { float x = (i - (3 - row) * 0.5f) * 0.45f, y = 0.33f + row * 0.39f; s.Rod(V(x, y, -1.82f), V(x, y, 1.82f), 0.165f, 10); } }, grime: 0f)
                .Add(Wood, s => { for (int e = -1; e <= 1; e += 2) { s.Box(V(0f, 0.06f, e * 1f), V(2.1f, 0.12f, 0.2f)); s.Beam(V(-0.95f, 0.1f, e * 1f), V(-0.95f, 0.55f, e * 1f), 0.12f).Beam(V(0.95f, 0.1f, e * 1f), V(0.95f, 0.55f, e * 1f), 0.12f); } }));
            Def(new PropDef { Name = "genset", Foot = 1f, High = 1.7f, Paints = Machines, Square = true }, k => k
                .Add(Paint, s => s.Box(V(0f, 0.75f, 0f), V(1.3f, 1.1f, 2.1f)).Box(V(0f, 1.36f, -0.3f), V(1f, 0.14f, 1.2f)))
                .Add(Dark, s => { for (int i = 0; i < 7; i++) for (int e = -1; e <= 1; e += 2) s.Box(V(e * 0.66f, 0.45f + i * 0.11f, -0.35f), V(0.06f, 0.05f, 0.95f), Quaternion.Euler(0f, 0f, e * 28f)); s.Box(V(0f, 0.75f, 1.07f), V(0.9f, 0.7f, 0.05f)); })
                .Add(Iron, s => { for (int e = -1; e <= 1; e += 2) s.Box(V(e * 0.5f, 0.1f, 0f), V(0.18f, 0.2f, 2.5f)); s.Tube(new[] { V(0.35f, 1.4f, -0.6f), V(0.35f, 1.75f, -0.6f), V(0.35f, 1.86f, -0.78f), V(0.35f, 1.86f, -1f) }, new[] { 0.09f, 0.09f, 0.1f, 0.11f }, 8); s.Rod(V(-0.3f, 1.45f, 0.5f), V(-0.3f, 1.54f, 0.5f), 0.12f, 8); })
                .Add(Green, s => s.Box(V(0.67f, 0.95f, 0.72f), V(0.04f, 0.09f, 0.09f)).Box(V(-0.67f, 0.95f, 0.72f), V(0.04f, 0.09f, 0.09f)), 0.5f)
                .Add(Iron * 1.7f, s => s.Box(V(0.67f, 0.8f, 0.72f), V(0.05f, 0.45f, 0.4f)).Box(V(-0.67f, 0.8f, 0.72f), V(0.05f, 0.45f, 0.4f))));
            Def(new PropDef { Name = "worklamp", Foot = 0.6f, High = 2.6f, Paints = Machines }, k => k
                .Add(Iron * 1.5f, s => { for (int i = 0; i < 3; i++) s.Beam(Polar(i * 2.094f, 0.6f, 0.02f), V(0f, 1.05f, 0f), 0.06f); s.Rod(V(0f, 0.6f, 0f), V(0f, 2.2f, 0f), 0.045f, 6).Beam(V(-0.55f, 2.2f, 0f), V(0.55f, 2.2f, 0f), 0.07f); })
                .Add(Paint, s => { for (int e = -1; e <= 1; e += 2) s.Box(V(e * 0.38f, 2.36f, 0f), V(0.6f, 0.36f, 0.22f), Quaternion.Euler(18f, 0f, 0f)); })
                .Add(Warm, s => { for (int e = -1; e <= 1; e += 2) s.Box(V(e * 0.38f, 2.32f, 0.115f), V(0.48f, 0.24f, 0.04f), Quaternion.Euler(18f, 0f, 0f)); }, 0.55f));
            Def(new PropDef { Name = "scrap", Foot = 1f, High = 0.9f, Sink = 0.1f, Grows = true, Paints = Drums, Max = 1.5f }, k => k
                .Add(Paint, s => { for (int i = 0; i < 6; i++) s.Box(Polar(i * 1.1f, 0.5f * H(i, 1), 0.16f + 0.1f * i), V(0.6f + 0.6f * H(i, 2), 0.06f, 0.5f + 0.5f * H(i, 3)), Quaternion.Euler(-28f + 56f * H(i, 4), 360f * H(i, 5), -24f + 48f * H(i, 6))); })
                .Add(Rust, s => { for (int i = 0; i < 4; i++) { Vector3 a = Polar(i * 1.7f, 0.85f, 0.06f), b = Polar(i * 1.7f + 2.6f, 0.6f, 0.45f + 0.35f * H(i, 7)); s.Beam(a, b, 0.11f); } s.Hoop(V(0.3f, 0.42f, 0.35f), Vector3.right, V(0f, 0.6f, 0.8f), 0.36f, 0.06f, 12, 5); })
                .Add(Dark, s => s.Strand(8, 5, u => V(-0.7f + 1.4f * u, 0.35f + 0.25f * Mathf.Sin(u * 7f), 0.5f * Mathf.Cos(u * 5f)), u => 0.045f)));
            Def(new PropDef { Name = "ingots", Foot = 0.85f, High = 0.95f, Paints = new[] { C(0.36f, 0.35f, 0.34f), C(0.42f, 0.32f, 0.2f) }, Square = true }, k => k
                .Add(Paint, s => { for (int y = 0; y < 4; y++) for (int i = 0; i < 4 - y / 2; i++) { float o = (i - (3 - y / 2) * 0.5f) * 0.42f; bool a = y % 2 == 0; s.Box(V(a ? o : 0f, 0.12f + y * 0.21f, a ? 0f : o), a ? V(0.34f, 0.19f, 1.5f) : V(1.5f, 0.19f, 0.34f)); } }));
            Def(new PropDef { Name = "shells", Foot = 0.75f, High = 1.45f, Paints = new[] { C(0.32f, 0.3f, 0.18f), C(0.28f, 0.29f, 0.3f) }, Square = true }, k => k
                .Add(Paint, s => { for (int i = 0; i < 6; i++) s.Turned(V((i % 3 - 1) * 0.42f, 0.08f, (i / 3 - 0.5f) * 0.44f), 9, (0f, 0.17f), (0.06f, 0.18f), (0.8f, 0.18f), (1.05f, 0.14f), (1.25f, 0.07f), (1.32f, 0f)); })
                .Add(C(0.5f, 0.36f, 0.16f), s => { for (int i = 0; i < 6; i++) s.Turned(V((i % 3 - 1) * 0.42f, 0.24f, (i / 3 - 0.5f) * 0.44f), 9, (0f, 0.187f), (0.09f, 0.187f)); })
                .Add(Wood, s => { s.Box(V(0f, 0.05f, 0f), V(1.4f, 0.1f, 1f)); for (int e = -1; e <= 1; e += 2) s.Beam(V(-0.7f, 0.5f, e * 0.46f), V(0.7f, 0.5f, e * 0.46f), 0.07f).Beam(V(e * 0.68f, 0.05f, 0.46f), V(e * 0.68f, 0.55f, 0.46f), 0.07f).Beam(V(e * 0.68f, 0.05f, -0.46f), V(e * 0.68f, 0.55f, -0.46f), 0.07f); }));
            Def(new PropDef { Name = "hedgehog", Foot = 0.85f, High = 1.6f, Sink = 0.12f, Paints = new[] { C(0.3f, 0.2f, 0.14f), C(0.24f, 0.25f, 0.26f) }, Max = 1.4f }, k => k
                .Add(Paint, s =>
                {
                    Vector3[] d = { V(0.75f, 0.72f, 0.45f), V(-0.75f, 0.72f, 0.45f), V(0f, 0.72f, -0.88f) };
                    foreach (Vector3 a in d) { Vector3 m = V(0f, 0.78f, 0f); s.Beam(m - a, m + a, 0.12f); Vector3 o = Vector3.Cross(a, Vector3.up).normalized * 0.1f; s.Beam(m - a + o, m + a + o, 0.07f).Beam(m - a - o, m + a - o, 0.07f); }
                    s.Box(V(0f, 0.78f, 0f), V(0.42f, 0.42f, 0.1f), Quaternion.Euler(20f, 30f, 0f));
                }));
            Def(new PropDef { Name = "sacks", Foot = 1.15f, High = 0.95f, Paints = new[] { C(0.3f, 0.28f, 0.2f), C(0.27f, 0.27f, 0.25f) }, Skin = Surface.Sand, Tile = 1.4f, Square = true }, k => k
                .Add(Paint, s => { for (int y = 0; y < 4; y++) for (int i = 0; i < 4 - y % 2; i++) s.Lump(V((i - (3 - y % 2) * 0.5f) * 0.66f, 0.13f + y * 0.21f, 0.05f * (H(i, y) - 0.5f)), V(0.37f, 0.14f, 0.27f), Quaternion.Euler(0f, 8f * (H(i, y + 4) - 0.5f), 0f), 0.06f, 9, 6); }));
            // On a wall: out along +y, up along +z.
            Def(new PropDef { Name = "junction", Foot = 0.5f, High = 0.4f, Sink = 0.06f, Paints = Machines, Max = 1.6f }, k => k
                .Add(Paint, s => s.Box(V(0f, 0.17f, 0f), V(0.8f, 0.34f, 1.05f)).Box(V(0f, 0.36f, 0f), V(0.66f, 0.05f, 0.9f)), grime: 0.2f)
                .Add(Iron, s => { for (int i = 0; i < 3; i++) { float x = (i - 1) * 0.24f; s.Strand(5, 6, u => V(x * (1f + u), 0.12f, 0.5f + 1.5f * u), u => 0.05f); } s.Strand(4, 6, u => V(0.1f, 0.12f, -0.5f - 1.3f * u), u => 0.07f); for (int e = -1; e <= 1; e += 2) s.Box(V(0f, 0.06f, e * 1.1f), V(0.9f, 0.12f, 0.08f)); }, grime: 0f)
                .Add(Green, s => s.Box(V(0.2f, 0.4f, 0.3f), V(0.09f, 0.04f, 0.09f)), 0.5f)
                .Add(Amber, s => s.Box(V(0.02f, 0.4f, 0.3f), V(0.09f, 0.04f, 0.09f)), 0.35f));
            Def(new PropDef { Name = "valves", Foot = 0.6f, High = 0.95f, Sink = 0.08f, Paints = new[] { C(0.3f, 0.21f, 0.15f), C(0.24f, 0.28f, 0.29f) }, Max = 1.5f }, k => k
                .Add(Paint, s => s.Rod(V(0f, 0.34f, -1.5f), V(0f, 0.34f, 1.5f), 0.19f, 11).Rod(V(0.42f, 0.26f, -1.5f), V(0.42f, 0.26f, 1.5f), 0.1f, 8), grime: 0.2f)
                .Add(Iron * 1.4f, s =>
                {
                    for (int i = -1; i <= 1; i++) s.Rod(V(0f, 0.34f, i * 0.75f - 0.05f), V(0f, 0.34f, i * 0.75f + 0.05f), 0.28f, 11);
                    for (int e = -1; e <= 1; e += 2) s.Box(V(0.15f, 0.08f, e * 1.2f), V(0.95f, 0.16f, 0.12f));
                    s.Rod(V(0f, 0.4f, 0.32f), V(0f, 0.82f, 0.32f), 0.05f, 6);
                }, grime: 0f)
                .Add(C(0.6f, 0.2f, 0.12f), s => { s.Hoop(V(0f, 0.82f, 0.32f), Vector3.right, Vector3.forward, 0.27f, 0.035f, 14, 5); for (int i = 0; i < 3; i++) { Vector3 d = Polar(i * 1.047f, 0.26f, 0f); s.Beam(V(0f, 0.82f, 0.32f) - d, V(0f, 0.82f, 0.32f) + d, 0.035f); } }, grime: 0f));
            Def(new PropDef { Name = "vent", Foot = 0.75f, High = 0.55f, Sink = 0.06f, Paints = Boxes, Square = true, Max = 1.6f }, k => k
                .Add(Paint, s => { for (int e = -1; e <= 1; e += 2) s.Box(V(e * 0.7f, 0.22f, 0f), V(0.12f, 0.46f, 1.3f)).Box(V(0f, 0.22f, e * 0.62f), V(1.5f, 0.46f, 0.12f)); s.Box(V(0f, 0.42f, 0.72f), V(1.6f, 0.3f, 0.08f), Quaternion.Euler(38f, 0f, 0f)); }, grime: 0.2f)
                .Add(Dark, s => s.Box(V(0f, 0.06f, 0f), V(1.3f, 0.06f, 1.2f)))
                .Add(Paint * 0.7f, s => { for (int i = 0; i < 6; i++) s.Box(V(0f, 0.26f, -0.46f + i * 0.18f), V(1.3f, 0.03f, 0.2f), Quaternion.Euler(42f, 0f, 0f)); }, grime: 0.2f));
            // Hung: down along +y.
            Func<Vector3, Vector4> hangs = p => new Vector4(0.012f * p.y * p.y, 0f, 0.008f * p.y * p.y, 0f);
            Def(new PropDef { Name = "hook", Foot = 0.3f, High = 3.4f, Sink = 0.12f, Paints = Machines, Rate = 0.9f, Swing = 1f }, k => k
                .Add(Iron * 1.3f, s => { s.Box(V(0f, 0.1f, 0f), V(0.6f, 0.3f, 0.6f)); for (int i = 0; i < 13; i++) { float y = 0.3f + i * 0.17f; Vector3 x = i % 2 == 0 ? Vector3.right : Vector3.forward; s.Hoop(V(0f, y, 0f), x * 0.62f, Vector3.up, 0.115f, 0.03f, 8, 4); } }, move: hangs, grime: 0f)
                .Add(Paint, s => s.Box(V(0f, 2.65f, 0f), V(0.42f, 0.55f, 0.24f)).Rod(V(0f, 2.62f, -0.16f), V(0f, 2.62f, 0.16f), 0.17f, 10), move: hangs)
                .Add(Iron * 1.6f, s => s.Tube(new[] { V(0f, 2.9f, 0f), V(0f, 3.02f, 0f), V(0.17f, 3.16f, 0f), V(0.13f, 3.36f, 0f), V(-0.05f, 3.4f, 0f), V(-0.17f, 3.28f, 0f) }, new[] { 0.055f, 0.06f, 0.07f, 0.07f, 0.055f, 0f }, 7), move: hangs, grime: 0f));
            Def(new PropDef { Name = "cables", Foot = 0.9f, High = 1.9f, Sink = 0.1f, Paints = Plain, Max = 1.6f, Rate = 0.8f, Swing = 1f }, k => k
                .Add(C(0.12f, 0.11f, 0.11f), s => { for (int i = 0; i < 4; i++) { float dip = 0.8f + 0.35f * i, z = (i - 1.5f) * 0.12f; s.Strand(12, 5, u => V((u * 2f - 1f) * (1f + 0.05f * i), dip * 4f * u * (1f - u) * (1f + 0.2f * (u - 0.5f)), z), u => 0.045f + 0.012f * (i % 2)); } }, move: hangs, grime: 0f)
                .Add(Iron * 1.4f, s => { for (int e = -1; e <= 1; e += 2) s.Box(V(e * 1.05f, 0.08f, 0f), V(0.2f, 0.24f, 0.62f)); }, grime: 0f)
                .Add(Rust, s => s.Strand(5, 5, u => V(0.35f + 0.1f * u, 0.7f + 1.15f * u, 0.1f), u => 0.03f), move: hangs, grime: 0f));
            Def(new PropDef { Name = "pendant", Foot = 0.35f, High = 2.1f, Sink = 0.08f, Paints = Machines, Max = 1.4f, Rate = 1f, Swing = 0.7f }, k => k
                .Add(Dark, s => s.Box(V(0f, 0.06f, 0f), V(0.4f, 0.14f, 0.4f)).Rod(Vector3.zero, V(0f, 1.45f, 0f), 0.025f, 5), move: hangs, grime: 0f)
                .Add(Paint, s => s.Turned(V(0f, 1.4f, 0f), 12, (0f, 0.07f), (0.1f, 0.12f), (0.2f, 0.32f), (0.42f, 0.5f), (0.46f, 0.5f), (0.4f, 0.4f)), move: hangs, grime: 0f)
                .Add(Warm, s => s.Turned(V(0f, 1.8f, 0f), 9, (0f, 0.14f), (0.12f, 0.15f), (0.2f, 0.08f)), 0.8f, hangs));
        }

        // ---------------------------------------------------------------- streets, quays, laboratories

        static void Towns()
        {
            Def(new PropDef { Name = "cooler", Foot = 0.95f, High = 1.25f, Paints = new[] { C(0.36f, 0.37f, 0.36f), C(0.27f, 0.3f, 0.31f) }, Square = true, Max = 1.4f }, k => k
                .Add(Paint, s => s.Box(V(0f, 0.62f, 0f), V(1.7f, 0.95f, 1.3f)))
                .Add(Dark, s => { for (int i = 0; i < 6; i++) for (int e = -1; e <= 1; e += 2) s.Box(V(0f, 0.3f + i * 0.13f, e * 0.66f), V(1.5f, 0.05f, 0.05f)); for (int e = -1; e <= 1; e += 2) s.Turned(V(e * 0.42f, 1.08f, 0f), 12, (0f, 0.36f), (0.03f, 0.33f)); })
                .Add(Iron * 1.7f, s => { for (int e = -1; e <= 1; e += 2) { s.Hoop(V(e * 0.42f, 1.13f, 0f), Vector3.right, Vector3.forward, 0.38f, 0.04f, 14, 4); for (int i = 0; i < 4; i++) { Vector3 d = Polar(i * 0.785f, 0.37f, 0f); s.Beam(V(e * 0.42f, 1.16f, 0f) - d, V(e * 0.42f, 1.16f, 0f) + d, 0.025f); } s.Box(V(e * 0.7f, 0.08f, 0f), V(0.16f, 0.16f, 1.3f)); } }));
            Def(new PropDef { Name = "bins", Foot = 0.85f, High = 1.25f, Paints = new[] { C(0.17f, 0.24f, 0.21f), C(0.24f, 0.25f, 0.28f) }, Square = true }, k => k
                .Add(Paint, s => { for (int i = 0; i < 2; i++) { float x = (i - 0.5f) * 0.9f; s.Pier(V(x, 0.1f, 0f), new[] { V(0f, 0.32f, 0.36f), V(0.9f, 0.4f, 0.44f) }, 0.07f, Quaternion.Euler(0f, i * 7f, 0f)); s.Box(V(x, 1.05f, -0.03f), V(0.88f, 0.09f, 0.95f), Quaternion.Euler(i == 0 ? -5f : 0f, i * 7f, 0f)); } })
                .Add(C(0.13f, 0.12f, 0.13f), s => { s.Lump(V(0.15f, 0.26f, 0.72f), V(0.36f, 0.32f, 0.3f), Quaternion.identity, 0.14f, 9, 6).Lump(V(-0.42f, 0.2f, 0.74f), V(0.3f, 0.26f, 0.27f), Quaternion.identity, 0.16f, 9, 6); for (int i = 0; i < 2; i++) s.Rod(V((i - 0.5f) * 0.9f - 0.3f, 0.11f, -0.36f), V((i - 0.5f) * 0.9f + 0.3f, 0.11f, -0.36f), 0.11f, 8); }));
            Def(new PropDef { Name = "bollard", Foot = 0.4f, High = 1f, Paints = new[] { C(0.21f, 0.22f, 0.23f), C(0.34f, 0.27f, 0.1f) } }, k => k
                .Add(Paint, s => s.Turned(Vector3.zero, 12, (0f, 0.42f), (0.1f, 0.42f), (0.14f, 0.27f), (0.62f, 0.24f), (0.7f, 0.34f), (0.86f, 0.36f), (0.95f, 0.26f), (0.97f, 0f)))
                .Add(Rope, s => { for (int i = 0; i < 4; i++) s.Hoop(V(0f, 0.22f + i * 0.09f, 0f), Vector3.right, Vector3.forward, 0.3f, 0.05f, 14, 5); s.Strand(10, 5, u => Polar(u * 5.5f, 0.45f + 0.4f * u, 0.05f), u => 0.05f); }));
            Def(new PropDef { Name = "lamppost", Foot = 0.35f, High = 3.6f, Paints = new[] { C(0.18f, 0.2f, 0.23f) }, Min = 0.85f }, k => k
                .Add(Paint, s => s.Turned(Vector3.zero, 8, (0f, 0.24f), (0.3f, 0.22f), (0.36f, 0.1f), (3.1f, 0.07f)).Tube(new[] { V(0f, 3.05f, 0f), V(0f, 3.35f, 0.08f), V(0f, 3.48f, 0.35f), V(0f, 3.46f, 0.75f) }, new[] { 0.07f, 0.065f, 0.06f, 0.05f }, 7).Box(V(0f, 3.44f, 0.95f), V(0.34f, 0.12f, 0.62f)))
                .Add(Warm, s => s.Box(V(0f, 3.36f, 0.95f), V(0.24f, 0.05f, 0.48f)), 0.8f));
            Def(new PropDef { Name = "stall", Foot = 1.4f, High = 2.5f, Paints = new[] { C(0.42f, 0.2f, 0.14f), C(0.18f, 0.3f, 0.34f), C(0.42f, 0.34f, 0.16f) }, Square = true, Min = 0.85f, Max = 1.05f }, k => k
                .Add(Paint, s => { for (int i = 0; i < 5; i++) { float a = -1.2f + i * 0.6f; s.Face(V(-1.4f, 2.45f - 0.12f * i, a), V(1.4f, 2.45f - 0.12f * i, a), V(1.4f, 2.36f - 0.12f * i, a + 0.6f), V(-1.4f, 2.36f - 0.12f * i, a + 0.6f), Vector3.up).Face(V(-1.4f, 2.44f - 0.12f * i, a), V(1.4f, 2.44f - 0.12f * i, a), V(1.4f, 2.35f - 0.12f * i, a + 0.6f), V(-1.4f, 2.35f - 0.12f * i, a + 0.6f), Vector3.down); } }, grime: 0f)
                .Add(Wood, s => { s.Box(V(0f, 0.92f, 0.5f), V(2.5f, 0.1f, 1f)).Box(V(0f, 0.45f, 0.95f), V(2.4f, 0.85f, 0.08f)); for (int i = 0; i < 4; i++) s.Beam(V((i % 2 * 2 - 1) * 1.25f, 0f, (i / 2 * 2 - 1) * 1.1f), V((i % 2 * 2 - 1) * 1.25f, i < 2 ? 2.4f : 1.95f, (i / 2 * 2 - 1) * 1.1f), 0.09f); })
                .Add(Bone * 0.8f, s => { for (int i = 0; i < 6; i++) s.Box(V(-1f + i * 0.4f, 1.05f + 0.05f * (i % 3), 0.45f), V(0.3f, 0.2f + 0.1f * (i % 3), 0.5f)); })
                .Add(Warm, s => s.Lump(V(-0.6f, 1.95f, 0.3f), Vector3.one * 0.1f, Quaternion.identity, 0f, 7, 5).Lump(V(0.6f, 1.95f, 0.3f), Vector3.one * 0.1f, Quaternion.identity, 0f, 7, 5), 0.8f));
            Def(new PropDef { Name = "mast", Foot = 0.6f, High = 4.2f, Paints = Boxes, Min = 0.8f, Max = 1.3f }, k => k
                .Add(Paint * 0.8f, s => { for (int i = 0; i < 3; i++) { float a = i * 2.094f; s.Beam(Polar(a, 0.42f, 0f), Polar(a, 0.09f, 3.2f), 0.06f); for (int y = 0; y < 5; y++) { float h = y * 0.6f, w = Mathf.Lerp(0.42f, 0.09f, h / 3.2f), w2 = Mathf.Lerp(0.42f, 0.09f, (h + 0.6f) / 3.2f); s.Beam(Polar(a, w, h), Polar(a + 2.094f, w2, h + 0.6f), 0.035f); } } s.Rod(V(0f, 3.1f, 0f), V(0f, 4.2f, 0f), 0.03f, 5, 0.012f); for (int i = 0; i < 4; i++) s.Beam(V(-0.4f + 0.05f * i, 3.35f + i * 0.17f, 0f), V(0.4f - 0.05f * i, 3.35f + i * 0.17f, 0f), 0.025f); })
                .Add(Paint, s => s.Lathe(new[] { new Vector2(0.03f, 0f), new Vector2(0.24f, 0.05f), new Vector2(0.42f, 0.17f) }, 12, V(0.15f, 2.2f, 0.2f), Quaternion.Euler(70f, 25f, 0f)))
                .Add(C(1f, 0.2f, 0.14f), s => s.Lump(V(0f, 3.24f, 0f), Vector3.one * 0.07f, Quaternion.identity, 0f, 6, 4), 0.7f));
            Def(new PropDef { Name = "dish", Foot = 0.8f, High = 2.5f, Paints = new[] { C(0.44f, 0.45f, 0.46f), C(0.33f, 0.35f, 0.37f) }, Max = 1.4f }, k => k
                .Add(Paint, s => s.Lathe(new[] { new Vector2(0.05f, 0f), new Vector2(0.45f, 0.06f), new Vector2(0.85f, 0.23f), new Vector2(1.15f, 0.48f), new Vector2(1.19f, 0.5f) }, 18, V(0f, 1.5f, 0.1f), Quaternion.Euler(48f, 0f, 0f)))
                .Add(Iron * 1.5f, s => { s.Turned(Vector3.zero, 10, (0f, 0.5f), (0.12f, 0.5f), (0.16f, 0.2f), (1.2f, 0.16f)).Box(V(0f, 1.32f, 0f), V(0.5f, 0.42f, 0.42f)); Quaternion q = Quaternion.Euler(48f, 0f, 0f); Vector3 tip = V(0f, 1.5f, 0.1f) + q * V(0f, 1.05f, 0f); for (int i = 0; i < 3; i++) s.Beam(V(0f, 1.5f, 0.1f) + q * Polar(i * 2.094f, 0.95f, 0.32f), tip, 0.035f); s.Lump(tip, Vector3.one * 0.12f, q, 0f, 7, 5); }));
            Def(new PropDef { Name = "hut", Foot = 1.4f, High = 2.3f, Paints = new[] { C(0.36f, 0.37f, 0.36f), C(0.33f, 0.29f, 0.2f), C(0.24f, 0.29f, 0.31f) }, Square = true, Min = 0.95f, Max = 1.3f }, k => k
                .Add(Paint, s => s.Pier(V(0f, 0.2f, 0f), new[] { V(0f, 1.35f, 1f), V(1.7f, 1.35f, 1f), V(1.95f, 1.1f, 0.8f) }, 0.18f, Quaternion.identity))
                .Add(Iron * 1.4f, s => { for (int i = 0; i < 4; i++) s.Box(V((i % 2 * 2 - 1) * 1.05f, 0.1f, (i / 2 * 2 - 1) * 0.75f), V(0.35f, 0.24f, 0.35f)); s.Box(V(0.5f, 0.95f, 1.02f), V(0.72f, 1.4f, 0.08f)).Box(V(-0.5f, 2.2f, 0f), V(0.7f, 0.3f, 0.7f)).Rod(V(0.7f, 2.1f, -0.3f), V(0.7f, 3.1f, -0.3f), 0.03f, 5); })
                .Add(Warm, s => s.Box(V(-0.55f, 1.3f, 1.02f), V(0.75f, 0.3f, 0.05f)), 0.45f)
                .Add(White, s => s.Box(V(0.5f, 1.78f, 1.08f), V(0.3f, 0.07f, 0.1f)), 0.7f));
            Def(new PropDef { Name = "boxfan", Foot = 0.6f, High = 0.75f, Sink = 0.05f, Paints = new[] { C(0.36f, 0.37f, 0.35f), C(0.28f, 0.28f, 0.26f) }, Square = true, Max = 1.5f }, k => k
                .Add(Paint, s => s.Box(V(0f, 0.4f, 0f), V(1.15f, 0.6f, 0.85f)), grime: 0.2f)
                .Add(Dark, s => s.Turned(V(-0.16f, 0.69f, 0f), 12, (0f, 0.33f), (0.02f, 0.3f)), grime: 0f)
                .Add(Iron * 1.7f, s => { s.Hoop(V(-0.16f, 0.72f, 0f), Vector3.right, Vector3.forward, 0.33f, 0.03f, 14, 4); for (int i = 0; i < 4; i++) { Vector3 d = Polar(i * 0.785f, 0.32f, 0f); s.Beam(V(-0.16f, 0.74f, 0f) - d, V(-0.16f, 0.74f, 0f) + d, 0.02f); } for (int e = -1; e <= 1; e += 2) s.Beam(V(e * 0.4f, 0f, -0.75f), V(e * 0.4f, 0.65f, -0.45f), 0.06f); s.Strand(5, 5, u => V(0.45f, 0.12f, -0.4f - 1.2f * u), u => 0.04f); }, grime: 0f)
                .Add(Rust, s => s.Box(V(0.1f, 0.02f, -0.8f), V(0.5f, 0.05f, 0.9f)), grime: 0f));
            Def(new PropDef { Name = "wallamp", Foot = 0.3f, High = 0.65f, Sink = 0.04f, Paints = Machines, Max = 1.6f }, k => k
                .Add(Paint, s => s.Box(V(0f, 0.05f, 0f), V(0.4f, 0.1f, 0.6f)).Tube(new[] { V(0f, 0.05f, 0.1f), V(0f, 0.3f, 0.24f), V(0f, 0.5f, 0.16f) }, new[] { 0.05f, 0.05f, 0.05f }, 6).Turned(V(0f, 0.5f, 0f), 9, (0f, 0f), (0.001f, 0.01f)), grime: 0f)
                .Add(Paint * 0.7f, s => s.Tube(new[] { V(0f, 0.5f, 0.2f), V(0f, 0.5f, 0.08f), V(0f, 0.5f, -0.02f) }, new[] { 0.06f, 0.14f, 0.24f }, 10), grime: 0f)
                .Add(Warm, s => s.Tube(new[] { V(0f, 0.5f, 0f), V(0f, 0.5f, -0.09f) }, new[] { 0.16f, 0.1f }, 9), 0.8f));
            Def(new PropDef { Name = "cabinet", Foot = 0.75f, High = 2.1f, Paints = new[] { C(0.45f, 0.47f, 0.48f), C(0.38f, 0.42f, 0.44f) }, Square = true, Tile = 4f }, k => k
                .Add(Paint, s => s.Box(V(0f, 1.05f, 0f), V(1.3f, 1.9f, 0.8f)), grime: 0.2f)
                .Add(Dark, s => { s.Box(V(0f, 1.05f, 0.41f), V(0.03f, 1.7f, 0.03f)).Box(V(0f, 0.06f, 0f), V(1.2f, 0.12f, 0.7f)); for (int i = 0; i < 4; i++) s.Box(V(0.32f, 0.35f + i * 0.07f, 0.41f), V(0.4f, 0.025f, 0.03f)); })
                .Add(White, s => s.Box(V(-0.32f, 1.5f, 0.41f), V(0.36f, 0.2f, 0.03f)), 0.4f)
                .Add(Green, s => { for (int i = 0; i < 3; i++) s.Box(V(0.2f + i * 0.12f, 1.55f, 0.41f), V(0.05f, 0.05f, 0.03f)); }, 0.5f));
            Def(new PropDef { Name = "trolley", Foot = 0.7f, High = 1.15f, Paints = new[] { C(0.42f, 0.44f, 0.45f) }, Square = true, Tile = 4f }, k => k
                .Add(Paint, s => { for (int y = 0; y < 2; y++) s.Box(V(0f, 0.32f + y * 0.62f, 0f), V(1.4f, 0.06f, 0.75f)); for (int i = 0; i < 4; i++) s.Rod(V((i % 2 * 2 - 1) * 0.65f, 0.14f, (i / 2 * 2 - 1) * 0.33f), V((i % 2 * 2 - 1) * 0.65f, 1.12f, (i / 2 * 2 - 1) * 0.33f), 0.03f, 6); s.Rod(V(-0.65f, 1.12f, -0.33f), V(-0.65f, 1.12f, 0.33f), 0.03f, 6); })
                .Add(Dark, s => { for (int i = 0; i < 4; i++) s.Rod(V((i % 2 * 2 - 1) * 0.65f, 0.09f, (i / 2 * 2 - 1) * 0.33f - 0.04f), V((i % 2 * 2 - 1) * 0.65f, 0.09f, (i / 2 * 2 - 1) * 0.33f + 0.04f), 0.09f, 9); s.Box(V(0.2f, 0.47f, 0f), V(0.6f, 0.24f, 0.5f)); })
                .Add(C(0.2f, 0.36f, 0.42f), s => { for (int i = 0; i < 4; i++) s.Turned(V(-0.42f + i * 0.24f, 0.97f, 0.12f * (i % 2)), 8, (0f, 0.09f), (0.2f, 0.09f), (0.26f, 0.04f), (0.33f, 0.04f)); }));
            Def(new PropDef { Name = "striplight", Foot = 0.9f, High = 0.6f, Sink = 0.03f, Paints = new[] { C(0.4f, 0.42f, 0.44f) }, Square = true, Max = 1.6f }, k => k
                .Add(Paint, s => s.Box(V(0f, 0.36f, 0f), V(2f, 0.12f, 0.34f)).Rod(V(-0.7f, 0f, 0f), V(-0.7f, 0.34f, 0f), 0.025f, 5).Rod(V(0.7f, 0f, 0f), V(0.7f, 0.34f, 0f), 0.025f, 5), grime: 0f)
                .Add(White, s => s.Rod(V(-0.92f, 0.46f, 0.08f), V(0.92f, 0.46f, 0.08f), 0.045f, 6).Rod(V(-0.92f, 0.46f, -0.08f), V(0.92f, 0.46f, -0.08f), 0.045f, 6), 0.7f));
            // Wheels never stand alone (RSG-T344): these are only ever drawn as part of a train that turns.
            foreach (int teeth in new[] { 24, 18, 12 })
            {
                int n = teeth;
                float root = n * 0.05f - 0.12f, tip = n * 0.05f + 0.09f;
                Def(new PropDef { Name = "wheel" + n, Foot = tip, High = 0.3f, Paints = Plain }, k => k
                    .Add(Paint, s =>
                    {
                        s.Lathe(new[] { new Vector2(root * 0.78f, 0f), new Vector2(root, 0f), new Vector2(root, 0.22f), new Vector2(root * 0.78f, 0.22f), new Vector2(root * 0.78f, 0f) }, n * 2, Vector3.zero, Quaternion.identity);
                        for (int i = 0; i < n; i++) { float a = i * Tunnel.TwoPi / n; s.Box(Polar(a, (root + tip) * 0.5f, 0.11f), V(tip - root + 0.03f, 0.2f, 0.14f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)); }
                        for (int i = 0; i < 5; i++) { float a = i * Tunnel.TwoPi / 5f; s.Box(Polar(a, root * 0.45f, 0.11f), V(root * 0.8f, 0.12f, 0.13f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)); }
                    }, grime: 0f)
                    .Add(Iron * 1.8f, s => s.Turned(V(0f, -0.05f, 0f), 12, (0f, 0f), (0.001f, 0.17f), (0.3f, 0.17f), (0.34f, 0.12f), (0.341f, 0f)), grime: 0f));
            }
            // On a wall: a bed plate with three wheels in mesh, a strap across their shafts, and the motor that drives them.
            Def(new PropDef { Name = "geartrain", Foot = 1.9f, High = 0.8f, Sink = 0.05f, Paints = Brasses, Square = true, Max = 1.4f,
                Wheels = Train(Quaternion.identity, 0.3f, (24, -1, -0.45f, -0.45f), (18, 0, 0.82f, 0.57f), (12, 0, -0.5f, 0.866f)) }, k => k
                .Add(Iron, s =>
                {
                    s.Box(V(0.05f, 0.06f, 0.2f), V(3.7f, 0.14f, 3.7f));
                    for (int e = -1; e <= 1; e += 2) s.Box(V(0.05f + e * 1.82f, 0.13f, 0.2f), V(0.12f, 0.26f, 3.76f)).Box(V(0.05f, 0.13f, 0.2f + e * 1.82f), V(3.76f, 0.26f, 0.12f));
                }, grime: 0f)
                .Add(Iron * 1.7f, s =>
                {
                    Vector3 a = V(-0.45f, 0f, -0.45f), b = a + V(1.722f, 0f, 1.197f), c = a + V(-0.9f, 0f, 1.559f), up = V(0f, 0.68f, 0f);
                    foreach (Vector3 p in new[] { a, b, c }) s.Rod(p, p + up, 0.085f, 8).Turned(p + V(0f, 0.08f, 0f), 12, (0f, 0.26f), (0.14f, 0.2f), (0.141f, 0f)).Turned(p + V(0f, 0.62f, 0f), 12, (0f, 0f), (0.001f, 0.2f), (0.12f, 0.17f), (0.121f, 0f));
                    s.Beam(a + up, b + up, 0.13f).Beam(a + up, c + up, 0.13f);
                    for (int i = 0; i < 4; i++) s.Rod(V(0.05f + (i % 2 * 2 - 1) * 1.6f, 0.1f, 0.2f + (i / 2 * 2 - 1) * 1.6f), V(0.05f + (i % 2 * 2 - 1) * 1.6f, 0.2f, 0.2f + (i / 2 * 2 - 1) * 1.6f), 0.09f, 6);
                }, grime: 0f)
                .Add(Paint * 0.6f, s => s.Box(V(1.35f, 0.3f, -1.05f), V(0.8f, 0.46f, 0.7f)).Rod(V(1.35f, 0.3f, -1.4f), V(1.35f, 0.3f, -1.72f), 0.12f, 8), grime: 0f)
                .Add(Amber, s => s.Box(V(1.35f, 0.54f, -0.85f), V(0.12f, 0.05f, 0.12f)), 0.7f));
            // On a floor: two wheels in mesh between their bearing frames, on a bed with the motor under them.
            Def(new PropDef { Name = "geardrive", Foot = 1.9f, High = 3.3f, Paints = Brasses, Square = true, Max = 1.2f,
                Wheels = Train(Quaternion.Euler(90f, 0f, 0f), -0.11f, (24, -1, -0.95f, -1.55f), (18, 0, 0.94f, -0.342f)) }, k => k
                .Add(Iron, s => s.Box(V(0f, 0.1f, 0f), V(4f, 0.24f, 1.5f)).Box(V(0f, 0.26f, 0.62f), V(4f, 0.12f, 0.16f)).Box(V(0f, 0.26f, -0.62f), V(4f, 0.12f, 0.16f)))
                .Add(Iron * 1.6f, s =>
                {
                    Vector3 a = V(-0.95f, 1.55f, 0f), b = a + V(1.974f, 0.718f, 0f);
                    foreach (Vector3 p in new[] { a, b })
                    {
                        for (int e = -1; e <= 1; e += 2)
                        {
                            Vector3 z = V(0f, 0f, 0.5f * e);
                            for (int l = -1; l <= 1; l += 2) s.Beam(V(p.x + l * 0.55f, 0.2f, 0f) + z, p + z, 0.13f);
                            s.Beam(V(p.x - 0.36f, p.y * 0.42f, 0f) + z, V(p.x + 0.36f, p.y * 0.42f, 0f) + z, 0.09f).Rod(p + z * 0.8f, p + z * 1.25f, 0.2f, 10);
                        }
                        s.Rod(p - V(0f, 0f, 0.55f), p + V(0f, 0f, 0.55f), 0.08f, 8);
                    }
                })
                .Add(Paint * 0.6f, s => s.Rod(V(1.05f, 0.62f, -0.34f), V(1.05f, 0.62f, 0.34f), 0.34f, 12).Box(V(1.05f, 0.3f, 0f), V(0.6f, 0.2f, 0.6f)))
                .Add(Amber, s => s.Box(V(1.05f, 0.62f, 0.36f), V(0.12f, 0.12f, 0.04f)), 0.7f));
            Def(new PropDef { Name = "shafts", Foot = 1.3f, High = 1.3f, Paints = new[] { C(0.4f, 0.4f, 0.41f), C(0.4f, 0.32f, 0.17f) }, Square = true }, k => k
                .Add(Paint, s => { for (int i = 0; i < 6; i++) { float y = 0.36f + (i / 2) * 0.38f, x = (i % 2 - 0.5f) * 0.55f; s.Tube(new[] { V(x, y, -1.5f), V(x, y, -1.1f), V(x, y, -1.08f), V(x, y, 0.7f), V(x, y, 0.72f), V(x, y, 1.5f) }, new[] { 0.08f, 0.08f, 0.13f, 0.13f, 0.09f, 0.09f }, 9); } })
                .Add(Iron, s => { for (int e = -1; e <= 1; e += 2) { for (int a = -1; a <= 1; a += 2) s.Beam(V(a * 0.62f, 0f, e * 0.9f), V(a * 0.62f, 1.3f, e * 0.9f), 0.1f); for (int y = 0; y < 3; y++) s.Beam(V(-0.62f, 0.24f + y * 0.38f, e * 0.9f), V(0.62f, 0.24f + y * 0.38f, e * 0.9f), 0.08f); } }));
            Def(new PropDef { Name = "balls", Foot = 0.95f, High = 0.8f, Paints = new[] { C(0.4f, 0.41f, 0.43f) }, Square = true, Tile = 5f }, k => k
                .Add(Paint, s => { for (int i = 0; i < 9; i++) s.Lump(V((i % 3 - 1) * 0.54f, 0.36f, (i / 3 - 1) * 0.54f), Vector3.one * 0.26f, Quaternion.identity, 0f, 12, 8); for (int i = 0; i < 4; i++) s.Lump(V((i % 2 - 0.5f) * 0.54f, 0.74f, (i / 2 - 0.5f) * 0.54f), Vector3.one * 0.26f, Quaternion.identity, 0f, 12, 8); }, grime: 0.2f)
                .Add(Iron, s => { s.Box(V(0f, 0.06f, 0f), V(1.8f, 0.12f, 1.8f)); for (int e = -1; e <= 1; e += 2) s.Box(V(e * 0.86f, 0.24f, 0f), V(0.08f, 0.32f, 1.8f)).Box(V(0f, 0.24f, e * 0.86f), V(1.8f, 0.32f, 0.08f)); }));
            Def(new PropDef { Name = "oiler", Foot = 0.5f, High = 1.1f, Paints = new[] { C(0.42f, 0.3f, 0.12f), C(0.3f, 0.32f, 0.33f) } }, k => k
                .Add(Paint, s => s.Turned(Vector3.zero, 12, (0f, 0.42f), (0.06f, 0.46f), (0.42f, 0.46f), (0.62f, 0.3f), (0.74f, 0.11f), (0.82f, 0.13f)).Tube(new[] { V(0.4f, 0.32f, 0f), V(0.72f, 0.62f, 0f), V(0.82f, 0.98f, 0f), V(1f, 1.1f, 0f) }, new[] { 0.08f, 0.05f, 0.035f, 0.02f }, 7).Tube(new[] { V(-0.42f, 0.42f, 0f), V(-0.68f, 0.62f, 0f), V(-0.55f, 0.84f, 0f), V(-0.12f, 0.78f, 0f) }, new[] { 0.04f, 0.04f, 0.04f, 0.04f }, 6)));
        }

        // ---------------------------------------------------------------- rock, caves, ice, deserts

        static readonly Color Bare = C(1f, 1f, 1f);

        static void Rocks()
        {
            Def(new PropDef { Name = "boulder", Foot = 0.85f, High = 1.2f, Sink = 0.22f, Skin = Surface.Rock, Tile = 4f, Native = true, Grows = true, Min = 0.6f, Max = 2.2f }, k => k
                .Add(Bare, s => s.Lump(V(0f, 0.45f, 0f), V(1.05f, 0.72f, 0.85f), Quaternion.Euler(0f, 0f, 8f), 0.24f, 10, 7).Lump(V(0.75f, 0.18f, 0.5f), V(0.42f, 0.32f, 0.36f), Quaternion.Euler(0f, 40f, 12f), 0.24f, 8, 5), grime: 0.5f, crease: 0.75f));
            Def(new PropDef { Name = "rubble", Foot = 0.95f, High = 0.55f, Sink = 0.1f, Skin = Surface.Rock, Tile = 3f, Native = true, Grows = true, Min = 0.7f, Max = 1.8f }, k => k
                .Add(Bare, s => { for (int i = 0; i < 11; i++) { float z = 0.12f + 0.24f * H(i, 1); s.Lump(Polar(i * 2.4f, 0.95f * Mathf.Sqrt((i + 0.5f) / 11f), z * 0.55f), V(z, z * 0.75f, z * 0.85f), Quaternion.Euler(40f * H(i, 2), 360f * H(i, 3), 30f * H(i, 4)), 0.26f, 6, 4); } }, grime: 0.5f, crease: 0.85f));
            Def(new PropDef { Name = "stalagmite", Foot = 0.9f, High = 3.1f, Sink = 0.1f, Skin = Surface.Rock, Tile = 3f, Native = true, Grows = true, Min = 0.6f, Max = 1.7f }, k => k
                .Add(C(1.1f, 1.08f, 1.02f), s => s.Spike(Vector3.zero, 3.1f, 0.62f, new Vector2(0.12f, 0f), 1).Spike(V(0.72f, 0f, 0.2f), 1.7f, 0.42f, new Vector2(0.1f, 0.1f), 2).Spike(V(-0.42f, 0f, 0.6f), 1.15f, 0.36f, new Vector2(-0.08f, 0.1f), 3).Spike(V(-0.55f, 0f, -0.42f), 0.6f, 0.3f, new Vector2(-0.05f, -0.05f), 4), grime: 0.55f, crease: 0.2f));
            Def(new PropDef { Name = "stalactite", Foot = 0.85f, High = 3.4f, Sink = 0.12f, Skin = Surface.Rock, Tile = 3f, Native = true, Grows = true, Min = 0.6f, Max = 1.7f }, k => k
                .Add(C(1.1f, 1.08f, 1.02f), s => { for (int i = 0; i < 7; i++) { float a = i * 2.4f, r = i == 0 ? 0f : 0.3f + 0.1f * i; s.Spike(Polar(a, r, 0f), 3.4f * (i == 0 ? 1f : 0.25f + 0.5f * H(i, 5)), i == 0 ? 0.42f : 0.2f + 0.14f * H(i, 6), Vector2.zero, 20 + i); } }, grime: 0.45f, crease: 0.2f));
            Def(new PropDef { Name = "icicles", Foot = 0.95f, High = 2.6f, Sink = 0.1f, Skin = Surface.Ice, Tile = 3f, Grows = true, Min = 0.7f, Max = 1.6f, Paints = new[] { C(0.36f, 0.46f, 0.54f), C(0.42f, 0.5f, 0.56f) } }, k => k
                .Add(Bare, s => { for (int i = 0; i < 12; i++) s.Spike(V(-0.95f + i * 0.17f, 0f, 0.18f * (H(i, 1) - 0.5f)), 2.6f * (0.2f + 0.8f * H(i, 2) * H(i, 2)), 0.1f + 0.09f * H(i, 3), Vector2.zero, 40 + i); }, grime: 0f, crease: 0f));
            Def(new PropDef { Name = "icespikes", Foot = 0.9f, High = 2.4f, Sink = 0.15f, Skin = Surface.Ice, Tile = 4f, Grows = true, Min = 0.6f, Max = 1.6f, Paints = new[] { C(0.32f, 0.43f, 0.53f), C(0.38f, 0.48f, 0.56f) } }, k => k
                .Add(Bare, s => { for (int i = 0; i < 6; i++) { float a = i * 2.4f, r = 0.16f * i, h = 2.4f * (i == 0 ? 1f : 0.3f + 0.4f * H(i, 2)); Vector3 f = Polar(a, r, -0.1f), t = f + V(Mathf.Cos(a) * 0.1f * i, h, Mathf.Sin(a) * 0.1f * i); s.Tube(new[] { f, Vector3.Lerp(f, t, 0.72f), t }, new[] { 0.3f - 0.02f * i, 0.24f - 0.02f * i, 0f }, 5); } }, crease: 2f));
            Def(new PropDef { Name = "drift", Foot = 1.4f, High = 0.8f, Sink = 0.16f, Skin = Surface.Sand, Tile = 5f, Grows = true, Min = 0.8f, Max = 1.9f, Paints = new[] { C(0.46f, 0.51f, 0.56f) } }, k => k
                .Add(Bare, s => s.Lump(V(0f, 0.05f, 0f), V(1.7f, 0.6f, 1.05f), Quaternion.identity, 0.05f, 16, 9).Lump(V(0.9f, 0.02f, 0.35f), V(1.1f, 0.38f, 0.8f), Quaternion.Euler(0f, 25f, 0f), 0.05f, 13, 8), grime: 0.1f, crease: 0f)
                .Add(C(0.42f, 0.42f, 0.42f), s => s.Lump(V(-0.7f, 0.4f, -0.2f), V(0.5f, 0.42f, 0.42f), Quaternion.Euler(10f, 20f, 12f), 0.24f, 8, 5), crease: 0.8f));
            Def(new PropDef { Name = "crystal", Foot = 0.75f, High = 2.2f, Sink = 0.12f, Skin = Surface.Ice, Tile = 3f, Native = true, Grows = true, Min = 0.6f, Max = 1.7f }, k => k
                .Add(C(1.25f, 1.25f, 1.25f), s => { for (int i = 0; i < 8; i++) { float a = i * 2.4f, lean = 0.12f * i, h = 2.2f * (i == 0 ? 1f : 0.35f + 0.4f * H(i, 2)); Vector3 f = Polar(a, 0.09f * i, -0.1f), d = V(Mathf.Cos(a) * lean, 1f, Mathf.Sin(a) * lean).normalized; float w = 0.11f + 0.09f * H(i, 3); s.Tube(new[] { f, f + d * h * 0.82f, f + d * h }, new[] { w, w * 1.05f, 0f }, 6); } }, crease: 2f));
            Def(new PropDef { Name = "ore", Foot = 1.1f, High = 0.95f, Sink = 0.12f, Skin = Surface.Rock, Tile = 2.5f, Native = true, Grows = true, Max = 1.6f }, k => k
                .Add(C(0.8f, 0.76f, 0.72f), s => { for (int i = 0; i < 20; i++) { float u = i / 20f, r = 1.1f * Mathf.Sqrt(1f - u), z = 0.2f + 0.14f * H(i, 1); s.Lump(Polar(i * 2.4f, r * 0.85f, 0.08f + u * 0.7f), V(z, z * 0.8f, z), Quaternion.Euler(60f * H(i, 2), 360f * H(i, 3), 0f), 0.24f, 6, 4); } }, crease: 0.85f));
            Def(new PropDef { Name = "orecart", Foot = 1f, High = 1.55f, Paints = new[] { C(0.34f, 0.2f, 0.13f), C(0.28f, 0.27f, 0.25f) }, Square = true }, k => k
                .Add(Paint, s => { Vector3 P(float x, float y, float z, float o) => V(x * (0.5f + o + 0.18f * y), 0.42f + y * 0.85f, z * (0.8f + o + 0.14f * y)); for (int e = -1; e <= 1; e += 2) { s.Face(P(e, 0f, -1f, 0f), P(e, 0f, 1f, 0f), P(e, 1f, 1f, 0f), P(e, 1f, -1f, 0f), V(e, 0f, 0f)).Face(P(e, 0f, -1f, -0.05f), P(e, 0f, 1f, -0.05f), P(e, 1f, 1f, -0.05f), P(e, 1f, -1f, -0.05f), V(-e, 0f, 0f)); s.Face(P(-1f, 0f, e, 0f), P(1f, 0f, e, 0f), P(1f, 1f, e, 0f), P(-1f, 1f, e, 0f), V(0f, 0f, e)).Face(P(-1f, 0f, e, -0.05f), P(1f, 0f, e, -0.05f), P(1f, 1f, e, -0.05f), P(-1f, 1f, e, -0.05f), V(0f, 0f, -e)); s.Beam(P(e, 1f, -1f, 0f), P(e, 1f, 1f, 0f), 0.09f).Beam(P(-1f, 1f, e, 0f), P(1f, 1f, e, 0f), 0.09f); } })
                .Add(Iron, s => { s.Box(V(0f, 0.36f, 0f), V(0.85f, 0.12f, 1.9f)); for (int i = 0; i < 4; i++) { float x = (i % 2 * 2 - 1) * 0.5f, z = (i / 2 * 2 - 1) * 0.5f; s.Rod(V(x - 0.05f, 0.26f, z), V(x + 0.05f, 0.26f, z), 0.24f, 11); } for (int e = -1; e <= 1; e += 2) s.Box(V(e * 0.5f, 0.03f, 0f), V(0.08f, 0.1f, 3f)); })
                .Add(Wood * 0.7f, s => { for (int i = 0; i < 4; i++) s.Box(V(0f, 0f, -1.2f + i * 0.8f), V(1.5f, 0.09f, 0.2f)); })
                .Add(C(0.33f, 0.31f, 0.3f), s => { for (int i = 0; i < 9; i++) s.Lump(V((i % 3 - 1) * 0.32f, 1.22f + 0.16f * H(i, 1), (i / 3 - 1) * 0.5f), V(0.27f, 0.2f, 0.29f), Quaternion.Euler(0f, 360f * H(i, 2), 0f), 0.24f, 6, 4); }, crease: 0.85f));
            Def(new PropDef { Name = "timber", Foot = 1.4f, High = 0.8f, Sink = 0.05f, Paints = Plain, Skin = Surface.Hide, Tile = 2f, Square = true }, k => k
                .Add(Wood, s => { for (int y = 0; y < 3; y++) for (int i = 0; i < 4 - y; i++) s.Box(V((i - (3 - y) * 0.5f) * 0.36f + 0.05f * H(i, y), 0.13f + y * 0.25f, 0.2f * (H(i, y + 3) - 0.5f)), V(0.3f, 0.23f, 3f)); })
                .Add(Rust, s => s.Box(V(0.42f, 0.8f, 0.4f), V(0.5f, 0.05f, 0.08f)).Beam(V(-0.9f, 0f, 0.8f), V(-0.72f, 1.2f, 0.6f), 0.05f)));
            Def(new PropDef { Name = "bones", Foot = 1.35f, High = 1.7f, Sink = 0.16f, Paints = Plain, Skin = Surface.Sand, Tile = 3f, Grows = true, Max = 1.6f }, k => k
                .Add(Bone, s =>
                {
                    for (int i = 0; i < 6; i++) { float z = -1f + i * 0.4f, h = 1.6f * (0.6f + 0.4f * Mathf.Sin((i + 1) * 0.5f)); for (int e = -1; e <= 1; e += 2) if (H(i, e + 5) > 0.2f) s.Tube(new[] { V(0.05f * e, 0.05f, z), V(0.62f * e, 0.35f * h, z), V(0.72f * e, 0.75f * h, z + 0.05f), V(0.35f * e, h, z + 0.1f) }, new[] { 0.09f, 0.085f, 0.065f, 0f }, 6); }
                    for (int i = 0; i < 10; i++) s.Lump(V(0f, 0.06f, -1.5f + i * 0.32f), V(0.16f, 0.15f, 0.12f), Quaternion.identity, 0.1f, 7, 5);
                }, grime: 0.5f, crease: 0f));
            Def(new PropDef { Name = "cairn", Foot = 0.6f, High = 1.6f, Skin = Surface.Rock, Tile = 3f, Native = true, Max = 1.4f }, k => k
                .Add(C(1.1f, 1.08f, 1.05f), s => { float y = 0f; for (int i = 0; i < 6; i++) { float w = 0.62f - i * 0.085f, h = 0.17f - 0.012f * i; s.Lump(V(0.07f * (H(i, 1) - 0.5f), y + h * 0.82f, 0.07f * (H(i, 2) - 0.5f)), V(w, h, w * 0.85f), Quaternion.Euler(5f * (H(i, 3) - 0.5f), 360f * H(i, 4), 5f * (H(i, 5) - 0.5f)), 0.1f, 10, 6); y += h * 1.62f; } }, crease: 0.3f));
            Def(new PropDef { Name = "clinker", Foot = 1f, High = 0.9f, Sink = 0.12f, Skin = Surface.Rock, Tile = 2f, Paints = new[] { C(0.16f, 0.15f, 0.15f) }, Grows = true, Min = 0.7f, Max = 1.8f }, k => k
                .Add(Bare, s => { for (int i = 0; i < 13; i++) { float u = i / 13f; s.Box(Polar(i * 2.4f, 0.9f * Mathf.Sqrt(1f - u), 0.1f + u * 0.55f), V(0.4f, 0.12f + 0.12f * H(i, 1), 0.34f), Quaternion.Euler(70f * (H(i, 2) - 0.5f), 360f * H(i, 3), 70f * (H(i, 4) - 0.5f))); } }, crease: 2f)
                .Add(C(1f, 0.24f, 0.05f), s => { for (int i = 0; i < 4; i++) s.Lump(Polar(i * 1.9f, 0.42f, 0.16f), V(0.22f, 0.07f, 0.09f), Quaternion.Euler(0f, 80f * i, 0f), 0.19f, 6, 4); }, 0.3f));
            Def(new PropDef { Name = "columns", Foot = 0.95f, High = 1.7f, Sink = 0.2f, Skin = Surface.Rock, Tile = 4f, Native = true, Grows = true, Min = 0.7f, Max = 1.5f }, k => k
                .Add(C(1.05f, 1.05f, 1.05f), s => { for (int i = 0; i < 7; i++) { Vector3 f = i == 0 ? Vector3.zero : Polar((i - 1) * Mathf.PI / 3f + 0.52f, 0.62f, 0f); float h = 0.35f + 1.35f * (i == 0 ? 1f : H(i, 8)); s.Tube(new[] { f + Vector3.down * 0.2f, f + Vector3.up * (h - 0.04f), f + Vector3.up * h }, new[] { 0.35f, 0.35f, 0.3f }, 6); } }, grime: 0.5f, crease: 2f));
        }

        // ---------------------------------------------------------------- what grows

        static void Growing()
        {
            Color leaf = C(0.18f, 0.29f, 0.11f), pale = C(0.3f, 0.38f, 0.16f), dry = C(0.42f, 0.35f, 0.2f);
            Sculpt Blades(Sculpt s, int n, float wide, float high, float spread, int seed)
            {
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2.4f, r = spread * Mathf.Sqrt((i + 0.4f) / n), h = high * (0.55f + 0.45f * H(i, seed)), o = 0.18f + 0.4f * H(i, seed + 1);
                    Vector3 f = Polar(a, r * 0.6f, -0.04f), d = Polar(a + 0.7f * (H(i, seed + 2) - 0.5f), 1f, 0f);
                    s.Leaf(f, f + d * o * 0.4f * h + Vector3.up * h * 0.66f, f + d * o * h + Vector3.up * h, wide);
                }
                return s;
            }
            Def(new PropDef { Name = "grass", Foot = 0.55f, High = 1.3f, Skin = Surface.Hide, Tile = 2f, Paints = Leaves, Grows = true, Min = 0.7f, Max = 1.5f, Rate = 1.7f, Swing = 1f }, k => k
                .Add(leaf, s => Blades(s, 16, 0.085f, 1.05f, 0.5f, 3), move: Sways(0.16f, 1.2f), grime: 0.65f)
                .Add(pale, s => Blades(s, 9, 0.07f, 1.3f, 0.42f, 9), move: Sways(0.2f, 1.2f), grime: 0.65f));
            Def(new PropDef { Name = "drygrass", Foot = 0.5f, High = 1f, Skin = Surface.Hide, Tile = 2f, Paints = Plain, Grows = true, Min = 0.7f, Max = 1.4f, Rate = 2.1f, Swing = 1f }, k => k
                .Add(dry, s => Blades(s, 18, 0.055f, 0.95f, 0.42f, 5), move: Sways(0.16f, 1f), grime: 0.6f)
                .Add(dry * 0.65f, s => { for (int i = 0; i < 5; i++) s.Thorn(Polar(i * 1.3f, 0.12f, 0f), Polar(i * 1.3f, 0.3f, 0.6f), Polar(i * 1.3f + 1f, 0.2f, 0.05f), 0.035f); }));
            Def(new PropDef { Name = "fern", Foot = 0.55f, High = 1.25f, Skin = Surface.Hide, Tile = 2f, Paints = Leaves, Grows = true, Min = 0.8f, Max = 1.7f, Rate = 1.2f, Swing = 1f }, k => k
                .Add(leaf, s =>
                {
                    for (int f = 0; f < 8; f++)
                    {
                        float a = f * 0.785f + 0.3f * H(f, 1), high = 0.9f + 0.4f * H(f, 2);
                        Vector3 On(float u) => Polar(a, 1.35f * u, high * Mathf.Sin(u * 2.3f));
                        Vector3 side = Polar(a + Mathf.PI * 0.5f, 1f, 0f);
                        for (int i = 1; i < 8; i++) { float u = i / 8f, w = 0.42f * Mathf.Sin(u * 2.9f) * (1f - 0.3f * u); Vector3 p = On(u), q = On(u + 0.07f); for (int e = -1; e <= 1; e += 2) s.Sheet(p, q, q + side * e * w + Vector3.down * w * 0.3f, p + side * e * w * 0.9f + Vector3.down * w * 0.25f); }
                    }
                }, move: Sways(0.1f, 1.2f), grime: 0.6f, crease: 2f));
            Def(new PropDef { Name = "bigleaf", Foot = 0.6f, High = 2.1f, Skin = Surface.Hide, Tile = 2.4f, Paints = Leaves, Grows = true, Min = 0.7f, Max = 1.5f, Rate = 0.9f, Swing = 1f }, k => k
                .Add(leaf * 0.7f, s => { for (int i = 0; i < 6; i++) { float a = i * 1.05f; s.Tube(new[] { Polar(a, 0.08f, 0f), Polar(a, 0.3f, 0.9f), Polar(a, 0.6f, 1.45f + 0.35f * H(i, 1)) }, new[] { 0.05f, 0.04f, 0.03f }, 5); } }, move: Sways(0.09f, 2f))
                .Add(leaf * 1.15f, s => { for (int i = 0; i < 6; i++) { float a = i * 1.05f, y = 1.45f + 0.35f * H(i, 1); s.Leaf(Polar(a, 0.55f, y), Polar(a, 1f, y + 0.12f), Polar(a, 1.6f, y - 0.5f), 0.75f); } }, move: Sways(0.12f, 2f), grime: 0f, crease: 0.6f));
            Def(new PropDef { Name = "bulbs", Foot = 0.5f, High = 1.7f, Skin = Surface.Hide, Tile = 2f, Paints = new[] { C(1f, 1f, 1f), C(0.85f, 0.9f, 1.15f) }, Grows = true, Min = 0.7f, Max = 1.4f, Rate = 1.1f, Swing = 1f }, k => k
                .Add(leaf, s => { Blades(s, 7, 0.14f, 0.7f, 0.4f, 12); for (int i = 0; i < 4; i++) s.Strand(6, 5, u => Polar(i * 1.7f, 0.1f + 0.35f * u * u, (0.9f + 0.6f * H(i, 1)) * u), u => 0.035f); }, move: Sways(0.12f, 1.5f))
                .Add(C(0.45f, 0.2f, 0.26f), s => { for (int i = 0; i < 4; i++) { Vector3 p = Polar(i * 1.7f, 0.45f, 0.9f + 0.6f * H(i, 1)); s.Turned(p, 8, (-0.1f, 0.04f), (0f, 0.13f), (0.16f, 0.16f), (0.32f, 0.08f), (0.4f, 0f)); } }, move: Sways(0.12f, 1.5f), grime: 0f));
            Def(new PropDef { Name = "log", Foot = 1.35f, High = 0.85f, Sink = 0.14f, Skin = Surface.Hide, Tile = 2f, Paints = Plain, Grows = true, Max = 1.6f }, k => k
                .Add(C(0.24f, 0.18f, 0.12f), s => s.Tube(new[] { V(-1.7f, 0.4f, 0f), V(-0.8f, 0.42f, 0.08f), V(0.3f, 0.36f, 0.04f), V(1.6f, 0.3f, -0.14f) }, new[] { 0.42f, 0.38f, 0.35f, 0.29f }, 10).Tube(new[] { V(0.2f, 0.5f, 0f), V(0.5f, 0.95f, 0.2f), V(0.6f, 1.15f, 0.3f) }, new[] { 0.13f, 0.09f, 0.04f }, 6))
                .Add(C(0.22f, 0.3f, 0.13f), s => { for (int i = 0; i < 5; i++) s.Lump(V(-1.3f + i * 0.6f, 0.68f, 0.05f), V(0.36f, 0.1f, 0.26f), Quaternion.identity, 0.19f, 8, 4); })
                .Add(C(0.55f, 0.42f, 0.26f), s => { for (int i = 0; i < 5; i++) s.Lump(V(-1.1f + i * 0.33f, 0.45f + 0.1f * (i % 2), 0.42f), V(0.17f, 0.045f, 0.15f), Quaternion.Euler(12f, 0f, 0f), 0.06f, 9, 4); }, grime: 0f));
            Def(new PropDef { Name = "vines", Foot = 0.7f, High = 3.8f, Sink = 0.15f, Skin = Surface.Hide, Tile = 2f, Paints = Leaves, Grows = true, Min = 0.7f, Max = 1.6f, Rate = 0.8f, Swing = 1f }, k => k
                .Add(C(0.17f, 0.17f, 0.09f), s => { for (int i = 0; i < 6; i++) { float len = 3.8f * (0.4f + 0.6f * H(i, 1)); s.Strand(8, 5, u => V((i - 2.5f) * 0.24f + 0.12f * Mathf.Sin(u * 5f + i), len * u - 0.1f, 0.12f * Mathf.Cos(u * 4f + i * 2f)), u => 0.045f * (1f - 0.6f * u)); } }, move: Sways(0.2f, 3.8f), grime: 0f)
                .Add(leaf * 1.1f, s => { for (int i = 0; i < 6; i++) { float len = 3.8f * (0.4f + 0.6f * H(i, 1)); for (int j = 2; j < 9; j++) { float u = j / 9f, a = j * 2.2f + i; Vector3 p = V((i - 2.5f) * 0.24f + 0.12f * Mathf.Sin(u * 5f + i), len * u, 0.12f * Mathf.Cos(u * 4f + i * 2f)); s.Sheet(p, p + Polar(a - 0.5f, 0.13f, 0.1f), p + Polar(a, 0.28f, 0.2f), p + Polar(a + 0.5f, 0.13f, 0.1f)); } } }, move: Sways(0.2f, 3.8f), grime: 0f, crease: 2f));
            Def(new PropDef { Name = "wallfern", Foot = 0.5f, High = 0.9f, Sink = 0.08f, Skin = Surface.Hide, Tile = 2f, Paints = Leaves, Grows = true, Min = 0.8f, Max = 1.7f, Rate = 1.3f, Swing = 1f }, k => k
                .Add(leaf, s => { for (int i = 0; i < 13; i++) { float a = i * 2.4f, h = 0.6f + 0.35f * H(i, 1); Vector3 f = Polar(a, 0.14f * H(i, 2), -0.05f), d = Polar(a, 1f, 0f); s.Leaf(f, f + d * 0.4f + Vector3.up * h * 0.8f, f + d * 0.9f + Vector3.up * h * 0.6f + Vector3.back * 0.25f, 0.2f); } }, move: Sways(0.08f, 0.9f), grime: 0.5f)
                .Add(C(0.2f, 0.27f, 0.12f), s => s.Lump(Vector3.zero, V(0.5f, 0.14f, 0.6f), Quaternion.identity, 0.19f, 10, 5)));
            Def(new PropDef { Name = "caps", Foot = 0.6f, High = 1.5f, Sink = 0.08f, Skin = Surface.Hide, Tile = 2f, Paints = new[] { C(1f, 1f, 1f), C(0.9f, 1.05f, 1.1f) }, Grows = true, Min = 0.6f, Max = 1.7f }, k => k
                .Add(C(0.42f, 0.4f, 0.35f), s => { for (int i = 0; i < 6; i++) { float h = i == 0 ? 1.3f : 0.4f + 0.6f * H(i, 1); Vector3 f = Polar(i * 2.4f, i == 0 ? 0f : 0.25f + 0.07f * i, -0.05f); s.Tube(new[] { f, f + V(0.03f, h * 0.6f, 0f), f + V(0.05f, h, 0f) }, new[] { 0.1f, 0.06f, 0.065f }, 7); } })
                .Add(C(0.44f, 0.34f, 0.3f), s => { for (int i = 0; i < 6; i++) { float h = i == 0 ? 1.3f : 0.4f + 0.6f * H(i, 1), w = i == 0 ? 0.55f : 0.22f + 0.14f * H(i, 2); Vector3 f = Polar(i * 2.4f, i == 0 ? 0f : 0.25f + 0.07f * i, -0.05f) + V(0.05f, h, 0f); s.Turned(f, 11, (-0.05f, w * 0.85f), (0f, w), (w * 0.3f, w * 0.78f), (w * 0.48f, w * 0.35f), (w * 0.52f, 0f)); } }, grime: 0f, crease: 0f)
                .Add(C(0.4f, 0.85f, 0.8f), s => { for (int i = 0; i < 6; i++) { float h = i == 0 ? 1.3f : 0.4f + 0.6f * H(i, 1), w = i == 0 ? 0.55f : 0.22f + 0.14f * H(i, 2); Vector3 f = Polar(i * 2.4f, i == 0 ? 0f : 0.25f + 0.07f * i, -0.05f) + V(0.05f, h - 0.07f, 0f); s.Turned(f, 9, (0f, w * 0.3f), (0.02f, w * 0.8f)); } }, 0.16f));
            Def(new PropDef { Name = "shelf", Foot = 0.55f, High = 0.8f, Sink = 0.1f, Skin = Surface.Hide, Tile = 2f, Paints = new[] { C(1f, 1f, 1f), C(0.85f, 0.95f, 1.05f) }, Grows = true, Min = 0.8f, Max = 1.9f }, k => k
                .Add(C(0.42f, 0.35f, 0.28f), s => { for (int i = 0; i < 6; i++) s.Lump(V(0.35f * (H(i, 1) - 0.5f), 0.1f, -0.75f + i * 0.3f), V(0.5f - 0.05f * i, 0.62f - 0.06f * i, 0.07f), Quaternion.Euler(-8f, 0f, 0f), 0.05f, 12, 6); }, grime: 0.3f, crease: 0.1f));
            Def(new PropDef { Name = "threads", Foot = 0.8f, High = 3.2f, Sink = 0.12f, Skin = Surface.Hide, Tile = 2f, Paints = new[] { C(1f, 1f, 1f) }, Grows = true, Min = 0.7f, Max = 1.5f, Rate = 0.6f, Swing = 1f }, k => k
                .Add(C(0.3f, 0.3f, 0.3f), s => { for (int i = 0; i < 9; i++) { float len = 3.2f * (0.35f + 0.65f * H(i, 1)); Vector3 f = Polar(i * 2.4f, 0.8f * Mathf.Sqrt(i / 9f), -0.1f); s.Strand(6, 4, u => f + V(0.05f * Mathf.Sin(u * 6f + i), len * u, 0f), u => 0.022f); } }, move: Sways(0.16f, 3.2f), grime: 0f)
                .Add(C(0.35f, 0.75f, 1f), s => { for (int i = 0; i < 9; i++) { float len = 3.2f * (0.35f + 0.65f * H(i, 1)); Vector3 f = Polar(i * 2.4f, 0.8f * Mathf.Sqrt(i / 9f), -0.1f); s.Lump(f + V(0.05f * Mathf.Sin(6f + i), len, 0f), V(0.05f, 0.1f, 0.05f), Quaternion.identity, 0f, 6, 4); } }, 0.35f, Sways(0.16f, 3.2f)));
            // Flesh. The walls it stands on breathe, so its roots go deep.
            Def(new PropDef { Name = "villi", Foot = 0.8f, High = 1.7f, Sink = 0.3f, Skin = Surface.Hide, Tile = 2f, Native = true, Grows = true, Min = 0.8f, Max = 1.8f, Rate = 1.5f, Swing = 1f }, k => k
                .Add(C(1.15f, 1f, 0.95f), s => { for (int i = 0; i < 13; i++) { float h = 0.8f + 0.9f * H(i, 1); Vector3 f = Polar(i * 2.4f, 0.8f * Mathf.Sqrt(i / 13f), 0f); s.Strand(5, 7, u => f + V(0.12f * u * u * Mathf.Cos(i), h * u - 1.6f * (1f - Mathf.Min(1f, u * 5f)), 0.12f * u * u * Mathf.Sin(i)), u => u >= 1f ? 0.05f : 0.13f - 0.05f * u + (u > 0.7f ? 0.03f : 0f)); } }, move: Sways(0.2f, 1.6f), grime: 0.5f, crease: 0f));
            Def(new PropDef { Name = "polyps", Foot = 0.7f, High = 0.9f, Sink = 0.25f, Skin = Surface.Hide, Tile = 2f, Native = true, Grows = true, Min = 0.8f, Max = 1.9f }, k => k
                .Add(C(1.2f, 0.95f, 0.85f), s => { for (int i = 0; i < 8; i++) { float w = 0.16f + 0.16f * H(i, 1); Vector3 f = Polar(i * 2.4f, 0.68f * Mathf.Sqrt(i / 8f), 0f); s.Turned(f, 9, (-1.4f, w * 0.7f), (0f, w * 0.7f), (w * 1.1f, w), (w * 2f, w * 0.72f), (w * 2.3f, w * 0.3f), (w * 2.1f, 0f)); } }, crease: 0f)
                .Add(C(1f, 0.6f, 0.3f), s => { for (int i = 0; i < 8; i++) { float w = 0.16f + 0.16f * H(i, 1); s.Lump(Polar(i * 2.4f, 0.68f * Mathf.Sqrt(i / 8f), w * 2.16f), V(w * 0.3f, w * 0.16f, w * 0.3f), Quaternion.identity, 0f, 7, 4); } }, 0.2f));
            Def(new PropDef { Name = "sinew", Foot = 0.6f, High = 3f, Sink = 0.3f, Skin = Surface.Hide, Tile = 2f, Native = true, Grows = true, Min = 0.7f, Max = 1.5f, Rate = 0.8f, Swing = 1f }, k => k
                .Add(C(1.1f, 0.9f, 0.82f), s => { for (int i = 0; i < 5; i++) { float len = 3f * (0.4f + 0.6f * H(i, 1)); Vector3 f = Polar(i * 2.4f, 0.4f * Mathf.Sqrt(i / 5f), 0f); s.Strand(9, 6, u => f + V(0.1f * Mathf.Sin(u * 4f + i), len * u - 1.4f * (1f - Mathf.Min(1f, u * 9f)), 0f), u => u >= 1f ? 0f : 0.11f * Mathf.Pow(1f - u, 1.6f) + 0.03f + (u > 0.8f ? 0.04f : 0f)); } }, move: Sways(0.2f, 3f), grime: 0f, crease: 0f));
        }

        // ---------------------------------------------------------------- the sea bed

        static void Sea()
        {
            Def(new PropDef { Name = "staghorn", Foot = 0.55f, High = 1.7f, Sink = 0.1f, Skin = Surface.Sand, Tile = 1.6f, Paints = Corals, Grows = true, Min = 0.7f, Max = 1.7f }, k => k
                .Add(Paint, s =>
                {
                    void Branch(Vector3 at, Vector3 way, float len, float w, int deep, int seed)
                    {
                        Vector3 end = at + way * len;
                        s.Tube(new[] { at, (at + end) * 0.5f + Polar(seed, 0.04f, 0f), end }, new[] { w, w * 0.85f, deep == 0 ? w * 0.4f : w * 0.72f }, 6);
                        for (int i = 0; deep > 0 && i < 3; i++) { float a = seed * 1.3f + i * 2.1f; Branch(end, (way + Polar(a, 0.75f, 0.25f)).normalized, len * 0.68f, w * 0.7f, deep - 1, seed * 3 + i + 1); }
                    }
                    for (int i = 0; i < 4; i++) Branch(Polar(i * 1.57f, 0.12f, -0.1f), Polar(i * 1.57f, 0.55f, 1f).normalized, 0.62f, 0.12f, 2, i + 1);
                }, grime: 0.55f, crease: 0f));
            Def(new PropDef { Name = "fan", Foot = 0.35f, High = 1.9f, Sink = 0.1f, Skin = Surface.Sand, Tile = 1.6f, Paints = Corals, Grows = true, Min = 0.7f, Max = 1.6f, Rate = 0.9f, Swing = 1f }, k => k
                .Add(Paint, s =>
                {
                    for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(-1.05f, 1.05f, i / 8f), r = 1.9f - 0.4f * Mathf.Abs(a); s.Strand(6, 4, u => V(Mathf.Sin(a * u) * r * u, Mathf.Cos(a * u) * r * u - 0.05f, 0.04f * Mathf.Sin(i)), u => 0.055f * (1f - 0.7f * u)); }
                    for (int j = 1; j < 7; j++) { float r = 0.3f + j * 0.23f; for (int i = 0; i < 8; i++) { float w = 0.62f + 0.05f * j, a = Mathf.Lerp(-w, w, i / 8f), b = Mathf.Lerp(-w, w, (i + 1) / 8f); s.Beam(V(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0f), V(Mathf.Sin(b) * r, Mathf.Cos(b) * r, 0f), 0.025f); } }
                }, move: p => new Vector4(0f, 0f, 0.09f * p.y * p.y, p.x), grime: 0.4f));
            Def(new PropDef { Name = "brain", Foot = 0.8f, High = 0.95f, Sink = 0.2f, Skin = Surface.Hide, Tile = 1.1f, Paints = Corals, Grows = true, Min = 0.7f, Max = 1.8f }, k => k
                .Add(Paint * 1.1f, s => s.Lump(V(0f, 0.25f, 0f), V(0.85f, 0.72f, 0.8f), Quaternion.identity, 0.04f, 16, 10).Lump(V(0.8f, 0.05f, 0.4f), V(0.42f, 0.34f, 0.42f), Quaternion.identity, 0.05f, 12, 7), grime: 0.5f, crease: 0f));
            Def(new PropDef { Name = "tubes", Foot = 0.6f, High = 1.6f, Sink = 0.1f, Skin = Surface.Sand, Tile = 1.6f, Paints = Corals, Grows = true, Min = 0.7f, Max = 1.6f }, k => k
                .Add(Paint, s => { for (int i = 0; i < 8; i++) { float h = 0.6f + 1f * H(i, 1), w = 0.12f + 0.06f * H(i, 2); Vector3 f = Polar(i * 2.4f, 0.17f * Mathf.Sqrt(i), -0.1f); Vector3 d = Polar(i * 2.4f, 0.12f, 1f).normalized; s.Tube(new[] { f, f + d * h * 0.5f, f + d * h * 0.94f, f + d * h, f + d * h * 0.8f }, new[] { w * 0.7f, w * 0.85f, w * 1.15f, w, w * 0.7f }, 9); } }, crease: 0.1f)
                .Add(Dark, s => { for (int i = 0; i < 8; i++) { float h = 0.6f + 1f * H(i, 1), w = 0.12f + 0.06f * H(i, 2); Vector3 f = Polar(i * 2.4f, 0.17f * Mathf.Sqrt(i), -0.1f); Vector3 d = Polar(i * 2.4f, 0.12f, 1f).normalized; s.Rod(f + d * h * 0.9f, f + d * (h + 0.005f), w * 0.72f, 8); } }, grime: 0f));
            Def(new PropDef { Name = "weed", Foot = 0.45f, High = 3f, Sink = 0.05f, Skin = Surface.Hide, Tile = 2f, Paints = new[] { C(1f, 1f, 1f), C(1.15f, 0.85f, 0.6f) }, Grows = true, Min = 0.6f, Max = 1.6f, Rate = 0.9f, Swing = 1f }, k => k
                .Add(C(0.19f, 0.27f, 0.13f), s =>
                {
                    for (int i = 0; i < 8; i++)
                    {
                        float h = 3f * (0.45f + 0.55f * H(i, 1)), a = i * 2.4f; Vector3 f = Polar(a, 0.35f * Mathf.Sqrt(i / 8f), 0f), side = Polar(a + 1.57f, 0.11f, 0f);
                        Vector3 On(float u) => f + V(0.16f * Mathf.Sin(u * 5f + i), h * u, 0.16f * Mathf.Cos(u * 4f + i));
                        for (int j = 0; j < 7; j++) { float u = j / 7f, q = (j + 1) / 7f; s.Sheet(On(u) - side * (1f - u * 0.6f), On(u) + side * (1f - u * 0.6f), On(q) + side * (1f - q * 0.6f), On(q) - side * (1f - q * 0.6f)); }
                    }
                }, move: p => new Vector4(0.13f * p.y, 0f, 0.07f * p.y, p.y * 1.1f), grime: 0.5f, crease: 0.5f));
            Def(new PropDef { Name = "anemone", Foot = 0.5f, High = 0.85f, Sink = 0.08f, Skin = Surface.Hide, Tile = 1.6f, Paints = Corals, Grows = true, Min = 0.7f, Max = 1.6f, Rate = 1.6f, Swing = 1f }, k => k
                .Add(Paint * 0.8f, s => s.Turned(Vector3.zero, 11, (-0.1f, 0.42f), (0.1f, 0.34f), (0.36f, 0.36f), (0.42f, 0.2f)))
                .Add(Paint * 1.4f, s => { for (int i = 0; i < 22; i++) { float a = i * 2.4f, r = 0.32f * Mathf.Sqrt(i / 22f); Vector3 f = Polar(a, r, 0.38f), d = Polar(a, 0.3f + r, 0.5f - r * 0.5f); s.Tube(new[] { f, f + d * 0.6f, f + d }, new[] { 0.04f, 0.035f, 0.02f }, 5); } }, move: p => new Vector4(0.07f * Mathf.Clamp01((p.y - 0.36f) * 2.5f), 0f, 0.07f * Mathf.Clamp01((p.y - 0.36f) * 2.5f), p.x * 4f + p.z * 3f), grime: 0f));
            Def(new PropDef { Name = "barnacles", Foot = 0.6f, High = 0.35f, Sink = 0.05f, Skin = Surface.Sand, Tile = 1.2f, Paints = new[] { C(0.4f, 0.39f, 0.35f), C(0.35f, 0.36f, 0.36f) }, Grows = true, Min = 0.8f, Max = 1.9f }, k => k
                .Add(Paint, s => { for (int i = 0; i < 17; i++) { float w = 0.08f + 0.1f * H(i, 1); s.Turned(Polar(i * 2.4f, 0.62f * Mathf.Sqrt(i / 17f), -0.05f), 7, (0f, w * 1.2f), (w * 1.5f, w * 0.62f), (w * 1.2f, w * 0.4f)); } }, crease: 0.6f));
            Def(new PropDef { Name = "jars", Foot = 0.7f, High = 1.2f, Sink = 0.12f, Skin = Surface.Sand, Tile = 2f, Paints = new[] { C(0.4f, 0.26f, 0.17f), C(0.36f, 0.32f, 0.24f) }, Grows = true, Max = 1.4f }, k => k
                .Add(Paint, s =>
                {
                    s.Turned(Vector3.zero, 12, (0f, 0.12f), (0.25f, 0.3f), (0.65f, 0.38f), (0.95f, 0.22f), (1.08f, 0.13f), (1.2f, 0.18f), (1.1f, 0.1f));
                    s.Tube(new[] { V(0.35f, 0.24f, 0.5f), V(0.6f, 0.28f, 0.62f), V(0.95f, 0.3f, 0.75f), V(1.2f, 0.27f, 0.86f), V(1.32f, 0.26f, 0.9f), V(1.42f, 0.26f, 0.94f) }, new[] { 0.1f, 0.27f, 0.32f, 0.2f, 0.12f, 0.16f }, 12);
                    for (int i = 0; i < 5; i++) s.Box(Polar(i * 1.3f + 2f, 0.6f + 0.1f * i, 0.05f), V(0.26f, 0.05f, 0.2f), Quaternion.Euler(14f, 70f * i, 9f));
                }, crease: 0.1f));
            Def(new PropDef { Name = "pots", Foot = 0.75f, High = 1.1f, Paints = Plain }, k => k
                .Add(Rope, s => { for (int l = 0; l < 2; l++) { float y = l * 0.52f; for (int i = 0; i < 4; i++) s.Hoop(V(0f, y + 0.06f + i * 0.14f, 0f), Vector3.right, Vector3.forward, 0.62f - 0.03f * l - (i == 3 ? 0.12f : 0f), 0.03f, 16, 4); for (int i = 0; i < 10; i++) s.Beam(Polar(i * 0.628f, 0.62f - 0.03f * l, y), Polar(i * 0.628f + 0.2f, 0.5f, y + 0.5f), 0.03f); } })
                .Add(C(0.5f, 0.2f, 0.1f), s => s.Lump(V(0.85f, 0.18f, 0.2f), Vector3.one * 0.2f, Quaternion.identity, 0f, 10, 7).Lump(V(0.7f, 0.18f, -0.35f), Vector3.one * 0.19f, Quaternion.identity, 0f, 10, 7)));
            Def(new PropDef { Name = "raft", Foot = 0.65f, High = 1.3f, Paints = new[] { C(0.48f, 0.47f, 0.44f), C(0.5f, 0.26f, 0.1f) }, Square = true, Tile = 4f }, k => k
                .Add(Paint, s => s.Tube(new[] { V(-0.85f, 0.75f, 0f), V(-0.8f, 0.75f, 0f), V(0.8f, 0.75f, 0f), V(0.85f, 0.75f, 0f) }, new[] { 0.4f, 0.48f, 0.48f, 0.4f }, 14))
                .Add(Dark, s => { for (int e = -1; e <= 1; e += 2) s.Hoop(V(e * 0.4f, 0.75f, 0f), Vector3.up, Vector3.forward, 0.49f, 0.03f, 16, 4); s.Hoop(V(0f, 0.75f, 0f), Vector3.up, Vector3.forward, 0.49f, 0.04f, 16, 4); })
                .Add(Iron * 1.4f, s => { for (int e = -1; e <= 1; e += 2) s.Beam(V(e * 0.55f, 0f, 0.4f), V(e * 0.55f, 0.55f, 0.28f), 0.08f).Beam(V(e * 0.55f, 0f, -0.4f), V(e * 0.55f, 0.55f, -0.28f), 0.08f).Beam(V(e * 0.55f, 0.05f, -0.45f), V(e * 0.55f, 0.05f, 0.45f), 0.08f); }));
        }

        // ---------------------------------------------------------------- what people left behind

        static void Old()
        {
            Def(new PropDef { Name = "drumstone", Foot = 0.85f, High = 1.1f, Sink = 0.08f, Skin = Surface.Sand, Tile = 3f, Native = true, Max = 1.6f }, k => k
                .Add(C(1.15f, 1.12f, 1.05f), s =>
                {
                    void Fluted(Vector3 c, Quaternion q, float r, float h) { for (int i = 0; i < 16; i++) { float a = i * 0.3927f, b = a + 0.196f, d = a + 0.3927f; Vector3 P(float t, float w, float y) => c + q * V(Mathf.Cos(t) * w, y, Mathf.Sin(t) * w); s.Face(P(a, r, 0f), P(b, r * 0.9f, 0f), P(b, r * 0.9f, h), P(a, r, h), q * Polar(a, 1f, 0f)).Face(P(b, r * 0.9f, 0f), P(d, r, 0f), P(d, r, h), P(b, r * 0.9f, h), q * Polar(d, 1f, 0f)); s.Face(c + q * V(0f, h, 0f), P(a, r, h), P(b, r * 0.9f, h), P(d, r, h), q * Vector3.up).Face(c, P(a, r, 0f), P(b, r * 0.9f, 0f), P(d, r, 0f), q * Vector3.down); } }
                    Fluted(Vector3.zero, Quaternion.Euler(0f, 0f, 3f), 0.78f, 1.05f);
                }, grime: 0.5f));
            Def(new PropDef { Name = "fallencolumn", Foot = 1.6f, High = 1.1f, Sink = 0.14f, Skin = Surface.Sand, Tile = 3f, Native = true, Grows = true, Max = 1.5f }, k => k
                .Add(C(1.12f, 1.08f, 1f), s =>
                {
                    for (int i = 0; i < 3; i++) { Quaternion q = Quaternion.Euler(0f, 6f * (H(i, 1) - 0.5f), 90f); Vector3 a = V(-1.5f + i * 1.12f, 0.52f - 0.03f * i, 0.1f * (H(i, 2) - 0.5f)); Vector3 b = a + q * Vector3.down * 0.98f; s.Tube(new[] { a, Vector3.Lerp(a, b, 0.04f), Vector3.Lerp(a, b, 0.96f), b }, new[] { 0.5f, 0.55f, 0.55f, 0.5f }, 14); }
                    s.Pier(V(2f, 0.02f, 0.3f), new[] { V(0f, 0.55f, 0.5f), V(0.25f, 0.6f, 0.55f), V(0.3f, 0.45f, 0.42f), V(0.6f, 0.4f, 0.36f) }, 0.05f, Quaternion.Euler(0f, 28f, 12f));
                }));
            Def(new PropDef { Name = "slab", Foot = 0.95f, High = 0.75f, Sink = 0.1f, Skin = Surface.Sand, Tile = 3f, Native = true, Grows = true, Max = 1.7f }, k => k
                .Add(C(1.12f, 1.08f, 1.02f), s => s.Box(V(0f, 0.2f, 0f), V(1.9f, 0.32f, 1.2f), Quaternion.Euler(6f, 0f, 9f)).Box(V(0.55f, 0.5f, 0.2f), V(1.1f, 0.26f, 0.9f), Quaternion.Euler(-9f, 35f, -14f)).Box(V(-0.9f, 0.12f, 0.75f), V(0.55f, 0.28f, 0.4f), Quaternion.Euler(0f, 60f, 7f))));
            Def(new PropDef { Name = "urns", Foot = 0.7f, High = 1.5f, Skin = Surface.Sand, Tile = 2.5f, Paints = new[] { C(0.32f, 0.3f, 0.27f), C(0.36f, 0.27f, 0.17f) }, Max = 1.3f }, k => k
                .Add(Paint, s => s.Turned(Vector3.zero, 13, (0f, 0.3f), (0.08f, 0.3f), (0.16f, 0.16f), (0.42f, 0.36f), (0.85f, 0.46f), (1.12f, 0.3f), (1.22f, 0.24f), (1.32f, 0.33f), (1.36f, 0.3f), (1.48f, 0.12f), (1.54f, 0f)).Turned(V(0.7f, 0f, 0.35f), 11, (0f, 0.2f), (0.05f, 0.2f), (0.12f, 0.1f), (0.3f, 0.24f), (0.58f, 0.3f), (0.78f, 0.17f), (0.86f, 0.22f), (0.8f, 0.14f)), crease: 0.3f));
            Def(new PropDef { Name = "candles", Foot = 0.55f, High = 0.95f, Sink = 0.02f, Skin = Surface.Sand, Tile = 2f, Paints = Plain, Max = 1.3f }, k => k
                .Add(C(0.5f, 0.45f, 0.35f), s => { for (int i = 0; i < 11; i++) { float h = 0.2f + 0.6f * H(i, 1), w = 0.055f + 0.04f * H(i, 2); s.Turned(Polar(i * 2.4f, 0.5f * Mathf.Sqrt(i / 11f), 0f), 7, (0f, w * 1.6f), (0.05f, w * 1.1f), (h - 0.03f, w), (h, w * 0.7f)); } })
                .Add(C(1f, 0.62f, 0.24f), s => { for (int i = 0; i < 11; i++) if (H(i, 3) > 0.25f) { float h = 0.2f + 0.6f * H(i, 1); s.Turned(Polar(i * 2.4f, 0.5f * Mathf.Sqrt(i / 11f), h), 5, (0f, 0.01f), (0.05f, 0.03f), (0.14f, 0f)); } }, 0.9f, p => new Vector4(0.02f, 0f, 0.015f, p.x * 9f)));
            Def(new PropDef { Name = "censer", Foot = 0.3f, High = 2.8f, Sink = 0.05f, Paints = new[] { C(0.42f, 0.31f, 0.15f), C(0.28f, 0.27f, 0.26f) }, Rate = 0.7f, Swing = 1f, Max = 1.4f }, k => k
                .Add(Iron * 1.4f, s => { s.Box(V(0f, 0.05f, 0f), V(0.3f, 0.12f, 0.3f)); for (int i = 0; i < 3; i++) s.Beam(V(0f, 1.6f, 0f), Polar(i * 2.094f, 0.38f, 2.35f), 0.03f); s.Rod(Vector3.zero, V(0f, 1.6f, 0f), 0.03f, 5); }, move: p => new Vector4(0.02f * p.y * p.y, 0f, 0f, 0f), grime: 0f)
                .Add(Paint, s => s.Turned(V(0f, 2.3f, 0f), 12, (0f, 0.42f), (0.06f, 0.44f), (0.22f, 0.38f), (0.4f, 0.16f), (0.5f, 0.05f), (0.56f, 0f)), move: p => new Vector4(0.02f * p.y * p.y, 0f, 0f, 0f), grime: 0f)
                .Add(C(1f, 0.5f, 0.16f), s => s.Turned(V(0f, 2.24f, 0f), 9, (0f, 0.2f), (0.06f, 0.34f)), 0.7f, p => new Vector4(0.02f * p.y * p.y, 0f, 0f, 0f)));
            Def(new PropDef { Name = "boneheap", Foot = 0.95f, High = 0.8f, Sink = 0.1f, Skin = Surface.Sand, Tile = 2f, Paints = Plain, Grows = true, Max = 1.5f }, k => k
                .Add(Bone * 0.85f, s => { for (int i = 0; i < 17; i++) { float u = i / 17f, a = i * 2.4f; Vector3 m = Polar(a, 0.8f * Mathf.Sqrt(1f - u) * 0.7f, 0.08f + u * 0.6f), d = Polar(a * 1.7f, 0.42f + 0.12f * H(i, 1), 0.22f * (H(i, 2) - 0.5f)); s.Rod(m - d, m + d, 0.05f, 6); s.Lump(m - d, V(0.09f, 0.08f, 0.09f), Quaternion.identity, 0.1f, 6, 4).Lump(m + d, V(0.1f, 0.08f, 0.09f), Quaternion.identity, 0.1f, 6, 4); } }, grime: 0.5f));
            Def(new PropDef { Name = "ivy", Foot = 0.8f, High = 0.35f, Sink = 0.06f, Skin = Surface.Hide, Tile = 2f, Paints = Leaves, Grows = true, Min = 0.8f, Max = 1.9f }, k => k
                .Add(C(0.16f, 0.21f, 0.1f), s => { for (int i = 0; i < 46; i++) { Vector3 p = V(1.1f * (H(i, 1) - 0.5f), 0.08f + 0.16f * H(i, 3), 1.9f * (H(i, 2) - 0.5f)); float a = 360f * H(i, 4); Quaternion q = Quaternion.Euler(-24f, a, 0f); s.Sheet(p + q * V(0f, 0f, -0.13f), p + q * V(0.12f, 0.03f, 0f), p + q * V(0f, 0f, 0.15f), p + q * V(-0.12f, 0.03f, 0f)); } }, grime: 0.4f, crease: 2f)
                .Add(Wood * 0.6f, s => { for (int i = 0; i < 4; i++) s.Strand(6, 4, u => V((i - 1.5f) * 0.2f + 0.15f * Mathf.Sin(u * 5f + i), 0.04f, -1f + 2f * u), u => 0.035f); }));
        }

        // ---------------------------------------------------------------- open rock and dead hulls

        static void Space()
        {
            Def(new PropDef { Name = "dome", Foot = 1.5f, High = 1.7f, Sink = 0.12f, Paints = new[] { C(0.42f, 0.43f, 0.43f), C(0.4f, 0.34f, 0.24f) }, Min = 0.8f, Max = 1.7f, Tile = 3.5f }, k => k
                .Add(Paint, s => s.Turned(Vector3.zero, 18, (-0.2f, 1.45f), (0.35f, 1.45f), (0.75f, 1.28f), (1.15f, 0.95f), (1.4f, 0.52f), (1.48f, 0.3f), (1.62f, 0.28f), (1.66f, 0f)))
                .Add(Iron * 1.5f, s => { s.Hoop(V(0f, 0.32f, 0f), Vector3.right, Vector3.forward, 1.47f, 0.07f, 20, 4); s.Tube(new[] { V(1.2f, 0.42f, 0f), V(1.95f, 0.42f, 0f) }, new[] { 0.42f, 0.42f }, 11); s.Box(V(1.98f, 0.42f, 0f), V(0.1f, 0.75f, 0.75f)); s.Rod(V(-0.4f, 1.3f, 0.3f), V(-0.4f, 2.5f, 0.3f), 0.025f, 5); })
                .Add(Warm, s => { for (int i = 0; i < 6; i++) { float a = 0.6f + i * 0.85f; s.Box(Polar(a, 1.4f, 0.56f), V(0.05f, 0.14f, 0.34f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 14f)); } }, 0.5f));
            Def(new PropDef { Name = "beacon", Foot = 0.5f, High = 2.9f, Sink = 0.1f, Paints = Machines, Max = 1.5f }, k => k
                .Add(Paint * 0.8f, s => { for (int i = 0; i < 3; i++) s.Beam(Polar(i * 2.094f, 0.5f, 0f), V(0f, 1f, 0f), 0.07f); s.Rod(V(0f, 0.7f, 0f), V(0f, 2.6f, 0f), 0.06f, 7).Box(V(0f, 1.15f, 0f), V(0.42f, 0.5f, 0.32f)); })
                .Add(Iron, s => s.Sheet(V(-0.5f, 1.75f, 0.1f), V(0.5f, 1.75f, 0.1f), V(0.5f, 2.2f, -0.2f), V(-0.5f, 2.2f, -0.2f)))
                .Add(Amber, s => s.Turned(V(0f, 2.6f, 0f), 8, (0f, 0.1f), (0.2f, 0.1f), (0.26f, 0.04f)), 0.8f));
            Def(new PropDef { Name = "drill", Foot = 1.05f, High = 3.3f, Sink = 0.12f, Paints = Machines, Min = 0.8f, Max = 1.4f }, k => k
                .Add(Paint, s => { for (int i = 0; i < 4; i++) { float x = i % 2 * 2 - 1, z = i / 2 * 2 - 1; s.Beam(V(x, 0f, z), V(x * 0.22f, 3.1f, z * 0.22f), 0.11f); s.Beam(V(x * 0.7f, 1.15f, z * 0.7f), V(-x * 0.7f, 1.15f, z * 0.7f), 0.06f).Beam(V(x * 0.7f, 1.15f, z * 0.7f), V(x * 0.7f, 1.15f, -z * 0.7f), 0.06f); s.Box(V(x, 0.05f, z), V(0.4f, 0.14f, 0.4f)); } s.Box(V(0f, 3.12f, 0f), V(0.65f, 0.2f, 0.65f)); })
                .Add(Iron * 1.6f, s => { s.Rod(V(0f, 0f, 0f), V(0f, 3.3f, 0f), 0.09f, 8); for (int i = 0; i < 10; i++) s.Box(V(0f, 0.1f + i * 0.1f, 0f), V(0.4f, 0.03f, 0.1f), Quaternion.Euler(0f, i * 48f, 0f)); s.Box(V(0f, 1.9f, 0f), V(0.55f, 0.7f, 0.5f)); })
                .Add(White, s => s.Box(V(0f, 2.98f, 0.36f), V(0.3f, 0.1f, 0.06f)), 0.7f));
            Def(new PropDef { Name = "panels", Foot = 1.3f, High = 1.5f, Sink = 0.08f, Paints = Boxes, Square = true, Min = 0.9f, Max = 1.4f }, k => k
                .Add(C(0.1f, 0.14f, 0.28f), s => { for (int i = 0; i < 3; i++) s.Box(V((i - 1) * 1.05f, 0.95f, 0f), V(0.98f, 0.06f, 1.7f), Quaternion.Euler(-34f, 0f, 0f)); }, grime: 0f)
                .Add(Iron * 1.8f, s => { Quaternion q = Quaternion.Euler(-34f, 0f, 0f); for (int i = 0; i < 4; i++) s.Box(V((i - 1.5f) * 1.05f, 0.96f, 0f), V(0.06f, 0.1f, 1.75f), q); for (int e = -1; e <= 1; e++) s.Box(V(0f, 0.95f, 0f) + q * V(0f, 0.02f, e * 0.85f), V(3.15f, 0.09f, 0.05f), q); for (int e = -1; e <= 1; e += 2) s.Beam(V(e * 1.1f, 0f, -0.4f), V(e * 1.1f, 0.7f, -0.35f), 0.08f).Beam(V(e * 1.1f, 0f, 0.6f), V(e * 1.1f, 1.3f, 0.5f), 0.08f); }));
            Def(new PropDef { Name = "tank", Foot = 0.9f, High = 1.9f, Sink = 0.1f, Paints = new[] { C(0.4f, 0.41f, 0.41f), C(0.38f, 0.3f, 0.16f) }, Max = 1.6f }, k => k
                .Add(Paint, s => s.Lump(V(0f, 1.05f, 0f), Vector3.one * 0.85f, Quaternion.identity, 0f, 16, 10), crease: 0f)
                .Add(Iron * 1.5f, s => { for (int i = 0; i < 4; i++) s.Beam(Polar(i * 1.571f, 0.95f, 0f), Polar(i * 1.571f, 0.8f, 1f), 0.09f); s.Hoop(V(0f, 1.05f, 0f), Vector3.right, Vector3.forward, 0.87f, 0.06f, 18, 4); s.Rod(V(0f, 1.85f, 0f), V(0f, 2.02f, 0f), 0.16f, 8); s.Strand(6, 6, u => V(0.7f + 1f * u, 0.45f * (1f - u) * (1f - u), 0.3f), u => 0.06f); }));
            Def(new PropDef { Name = "torn", Foot = 1f, High = 1.6f, Sink = 0.14f, Paints = new[] { C(0.22f, 0.22f, 0.24f), C(0.27f, 0.18f, 0.15f), C(0.17f, 0.21f, 0.27f) }, Grows = true, Max = 1.8f }, k => k
                .Add(Paint, s => { for (int i = 0; i < 5; i++) { Quaternion q = Quaternion.Euler(-14f + 50f * H(i, 1), 72f * i, 30f * (H(i, 2) - 0.5f)); Vector3 f = Polar(i * 1.257f, 0.35f, -0.05f); float h = 0.7f + 0.9f * H(i, 3), w = 0.3f + 0.2f * H(i, 4); s.Sheet(f + q * V(-w, 0f, 0f), f + q * V(w, 0f, 0f), f + q * V(w * 0.7f, h * 0.7f, 0.1f), f + q * V(-w * 0.8f, h * 0.55f, 0.1f)); s.Sheet(f + q * V(-w * 0.8f, h * 0.55f, 0.1f), f + q * V(w * 0.7f, h * 0.7f, 0.1f), f + q * V(w * 0.3f, h, 0.3f), f + q * V(-w * 0.1f, h * 0.85f, 0.26f)); } }, crease: 0.7f)
                .Add(Iron, s => { for (int i = 0; i < 4; i++) s.Strand(5, 5, u => Polar(i * 1.6f + 0.6f, 0.1f + 0.75f * u, 0.9f * Mathf.Sin(u * 2.3f)), u => 0.045f); }));
        }

        // ---------------------------------------------------------------- creatures and machines that go about

        static void Creatures()
        {
            Def(new PropDef { Name = "crab", Skin = Surface.Hide, Tile = 1f, Paints = new[] { C(0.5f, 0.22f, 0.13f), C(0.36f, 0.28f, 0.2f), C(0.26f, 0.3f, 0.36f) }, Min = 0.8f, Max = 1.4f }, k =>
            {
                k.Add(Paint, s => { s.Lump(V(0f, 0.3f, 0f), V(0.46f, 0.17f, 0.32f), Quaternion.identity, 0.05f, 12, 7); for (int e = -1; e <= 1; e += 2) s.Limb(new[] { V(e * 0.34f, 0.28f, 0.2f), V(e * 0.6f, 0.34f, 0.4f), V(e * 0.42f, 0.32f, 0.64f) }, new[] { 0.06f, 0.07f, 0.09f }, 6, 2).Lump(V(e * 0.36f, 0.32f, 0.72f), V(0.1f, 0.08f, 0.17f), Quaternion.Euler(0f, -e * 25f, 0f), 0.05f, 8, 5); }, grime: 0.1f, crease: 0f);
                k.Add(Dark, s => { for (int e = -1; e <= 1; e += 2) s.Rod(V(e * 0.1f, 0.36f, 0.28f), V(e * 0.12f, 0.5f, 0.33f), 0.025f, 5); }, grime: 0f);
                for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 4; i++) { float z = 0.16f - i * 0.13f; int side = e; k.Add(Paint * 0.75f, s => s.Tube(new[] { V(side * 0.36f, 0.27f, z), V(side * 0.66f, 0.42f, z * 1.6f), V(side * 0.86f, 0f, z * 2.1f) }, new[] { 0.05f, 0.04f, 0.012f }, 5), move: Steps((i + (e > 0 ? 1 : 0)) * Mathf.PI, 0.13f, 0.4f), grime: 0f); }
                return k;
            });
            Def(new PropDef { Name = "beetle", Skin = Surface.Plate, Tile = 2f, Paints = new[] { C(0.12f, 0.14f, 0.16f), C(0.2f, 0.13f, 0.08f), C(0.1f, 0.18f, 0.15f) }, Min = 0.8f, Max = 1.4f }, k =>
            {
                k.Add(Paint, s => s.Lump(V(0f, 0.27f, -0.12f), V(0.28f, 0.21f, 0.4f), Quaternion.identity, 0f, 12, 8).Lump(V(0f, 0.24f, 0.32f), V(0.22f, 0.15f, 0.17f), Quaternion.identity, 0f, 10, 6).Lump(V(0f, 0.2f, 0.53f), V(0.13f, 0.1f, 0.12f), Quaternion.identity, 0f, 8, 5), grime: 0f, crease: 0f);
                k.Add(Dark, s => { s.Box(V(0f, 0.475f, -0.14f), V(0.015f, 0.02f, 0.6f)); for (int e = -1; e <= 1; e += 2) s.Tube(new[] { V(e * 0.06f, 0.22f, 0.62f), V(e * 0.2f, 0.34f, 0.8f), V(e * 0.34f, 0.32f, 0.92f) }, new[] { 0.018f, 0.014f, 0.006f }, 4); }, grime: 0f);
                for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 3; i++) { float z = 0.3f - i * 0.27f; int side = e, n = i; k.Add(Dark * 1.5f, s => s.Tube(new[] { V(side * 0.18f, 0.2f, z), V(side * 0.4f, 0.3f, z + (1 - n) * 0.08f), V(side * 0.56f, 0f, z + (1 - n) * 0.2f) }, new[] { 0.035f, 0.028f, 0.01f }, 5), move: Steps((i + (e > 0 ? 1 : 0)) * Mathf.PI, 0.12f, 0.3f), grime: 0f); }
                return k;
            });
            Def(new PropDef { Name = "rat", Skin = Surface.Hide, Tile = 1.2f, Paints = new[] { C(0.2f, 0.17f, 0.15f), C(0.15f, 0.14f, 0.14f), C(0.27f, 0.22f, 0.18f) }, Min = 0.8f, Max = 1.25f }, k =>
            {
                Func<Vector3, Vector4> tail = p => { float u = Mathf.Clamp01((-p.z - 0.4f) / 0.8f); return new Vector4(0.12f * u, 0f, 0f, u * 3f); };
                k.Add(Paint, s => { s.Limb(new[] { V(0f, 0.2f, -0.45f), V(0f, 0.26f, -0.2f), V(0f, 0.24f, 0.15f), V(0f, 0.24f, 0.4f), V(0f, 0.19f, 0.62f) }, new[] { 0.09f, 0.2f, 0.16f, 0.12f, 0.03f }, 10, 3); for (int e = -1; e <= 1; e += 2) s.Lump(V(e * 0.1f, 0.35f, 0.36f), V(0.05f, 0.07f, 0.02f), Quaternion.Euler(0f, e * 30f, 0f), 0f, 7, 4); }, grime: 0f, crease: 0f);
                k.Add(C(0.6f, 0.42f, 0.38f), s => s.Strand(8, 5, u => V(0.08f * Mathf.Sin(u * 4f), 0.16f * (1f - u) + 0.04f, -0.42f - 0.8f * u), u => 0.035f * (1f - 0.8f * u)), move: tail, grime: 0f);
                for (int i = 0; i < 4; i++) { int e = i % 2 * 2 - 1, f = i / 2; k.Add(Paint * 0.8f, s => s.Tube(new[] { V(e * 0.12f, 0.18f, f == 0 ? 0.24f : -0.26f), V(e * 0.15f, 0.09f, f == 0 ? 0.28f : -0.2f), V(e * 0.15f, 0f, f == 0 ? 0.32f : -0.22f) }, new[] { 0.06f, 0.035f, 0.03f }, 6), move: Steps((i % 2 + f) * Mathf.PI, 0.13f, 0.18f), grime: 0f); }
                return k;
            });
            Def(new PropDef { Name = "lizard", Skin = Surface.Hide, Tile = 0.9f, Paints = new[] { C(0.34f, 0.28f, 0.17f), C(0.2f, 0.27f, 0.18f), C(0.36f, 0.2f, 0.13f) }, Min = 0.8f, Max = 1.4f }, k =>
            {
                Func<Vector3, Vector4> bends = p => new Vector4(0.09f * Mathf.Clamp01((0.1f - p.z) / 1f + 0.1f), 0f, 0f, p.z * 3f);
                k.Add(Paint, s => s.Limb(new[] { V(0f, 0.05f, -1.15f), V(0f, 0.09f, -0.75f), V(0f, 0.14f, -0.32f), V(0f, 0.16f, 0f), V(0f, 0.16f, 0.32f), V(0f, 0.19f, 0.52f), V(0f, 0.17f, 0.76f) }, new[] { 0.008f, 0.05f, 0.1f, 0.15f, 0.11f, 0.11f, 0.035f }, 9, 3, 0.75f), move: bends, grime: 0f, crease: 0f);
                k.Add(Paint * 0.55f, s => { for (int i = 0; i < 9; i++) s.Tube(new[] { V(0f, 0.2f, 0.36f - i * 0.12f), V(0f, 0.32f - 0.012f * i, 0.3f - i * 0.12f) }, new[] { 0.028f, 0f }, 4); }, move: bends, grime: 0f);
                for (int i = 0; i < 4; i++) { int e = i % 2 * 2 - 1, f = i / 2; k.Add(Paint * 0.85f, s => s.Tube(new[] { V(e * 0.09f, 0.14f, f == 0 ? 0.26f : -0.2f), V(e * 0.3f, 0.17f, f == 0 ? 0.3f : -0.26f), V(e * 0.36f, 0f, f == 0 ? 0.42f : -0.16f) }, new[] { 0.05f, 0.04f, 0.03f }, 6), move: Steps((i % 2 + f) * Mathf.PI, 0.15f, 0.16f), grime: 0f); }
                return k;
            });
            // Wings beat about their roots: the farther out, the farther up and down.
            Func<Vector3, Vector4> beats = p => { float x = Mathf.Max(0f, Mathf.Abs(p.x) - 0.08f); return new Vector4(-Mathf.Sign(p.x) * 0.12f * x, 0.62f * x, 0f, -x * 0.7f); };
            void Winged(string name, Color[] paints, float span, float chord, bool bat)
            {
                Def(new PropDef { Name = name, Skin = Surface.Hide, Tile = 1.6f, Paints = paints, Min = 0.85f, Max = 1.3f }, k => k
                    .Add(Paint, s => { s.Limb(new[] { V(0f, 0f, -0.42f), V(0f, 0f, -0.12f), V(0f, 0.02f, 0.18f), V(0f, 0.05f, 0.36f), V(0f, 0.03f, 0.56f) }, new[] { 0.03f, 0.11f, 0.12f, 0.075f, 0.01f }, 8, 2); if (!bat) s.Sheet(V(-0.03f, 0f, -0.35f), V(0.03f, 0f, -0.35f), V(0.14f, 0f, -0.75f), V(-0.14f, 0f, -0.75f)); else for (int e = -1; e <= 1; e += 2) s.Tube(new[] { V(e * 0.05f, 0.08f, 0.36f), V(e * 0.09f, 0.22f, 0.36f) }, new[] { 0.04f, 0f }, 5); }, grime: 0f, crease: 0f)
                    .Add(Paint * (bat ? 0.7f : 0.85f), s =>
                    {
                        for (int e = -1; e <= 1; e += 2)
                        {
                            Vector3 P(float u, float back) { float lead = 0.2f + 0.16f * Mathf.Sin(u * 2.2f) - 0.42f * u * u, trail = lead - chord * (1f - 0.75f * u * u) * (bat ? 1f + 0.16f * Mathf.Cos(u * 15f) : 1f); return V(e * (0.07f + span * u), 0.05f * Mathf.Sin(u * 3f), Mathf.Lerp(lead, trail, back)); }
                            for (int i = 0; i < 6; i++) s.Sheet(P(i / 6f, 0f), P((i + 1) / 6f, 0f), P((i + 1) / 6f, 1f), P(i / 6f, 1f));
                        }
                    }, move: beats, grime: 0f)
                    .Add(Paint * 0.45f, s => { for (int e = -1; e <= 1; e += 2) { if (bat) for (int i = 1; i < 4; i++) s.Beam(V(e * (0.07f + span * 0.33f), 0.05f, 0.24f), V(e * (0.07f + span * i / 3.1f), 0.03f, -0.28f + 0.1f * i), 0.02f); else s.Sheet(V(e * (0.07f + span * 0.8f), 0.05f, 0.02f), V(e * (0.07f + span), 0.03f, -0.2f), V(e * (0.07f + span * 1.03f), 0.03f, -0.34f), V(e * (0.07f + span * 0.8f), 0.05f, -0.22f)); } }, move: beats, grime: 0f));
            }
            Winged("bird", new[] { C(0.3f, 0.3f, 0.31f), C(0.18f, 0.17f, 0.17f), C(0.42f, 0.41f, 0.38f) }, 0.95f, 0.36f, false);
            Winged("bat", new[] { C(0.17f, 0.13f, 0.12f), C(0.13f, 0.12f, 0.14f) }, 0.8f, 0.46f, true);
            Def(new PropDef { Name = "perched", Skin = Surface.Hide, Tile = 1.6f, Paints = new[] { C(0.3f, 0.3f, 0.31f), C(0.18f, 0.17f, 0.17f), C(0.42f, 0.41f, 0.38f) } }, k => k
                .Add(Paint, s => s.Limb(new[] { V(0f, 0.12f, -0.4f), V(0f, 0.22f, -0.15f), V(0f, 0.32f, 0.08f), V(0f, 0.47f, 0.18f), V(0f, 0.5f, 0.28f) }, new[] { 0.03f, 0.13f, 0.13f, 0.075f, 0.055f }, 8, 2), grime: 0f, crease: 0f)
                .Add(Paint * 0.7f, s => { for (int e = -1; e <= 1; e += 2) s.Lump(V(e * 0.11f, 0.25f, -0.09f), V(0.035f, 0.075f, 0.26f), Quaternion.Euler(-24f, 0f, 0f), 0f, 8, 5); }, grime: 0f, crease: 0f)
                .Add(C(0.5f, 0.38f, 0.16f) * 1.2f, s => { s.Tube(new[] { V(0f, 0.49f, 0.3f), V(0f, 0.46f, 0.42f) }, new[] { 0.03f, 0f }, 5); for (int e = -1; e <= 1; e += 2) s.Rod(V(e * 0.05f, 0f, 0.02f), V(e * 0.05f, 0.2f, 0f), 0.013f, 4); }, grime: 0f));
            Def(new PropDef { Name = "moth", Skin = Surface.Hide, Tile = 1.2f, Paints = new[] { C(0.42f, 0.38f, 0.3f), C(0.32f, 0.33f, 0.36f), C(0.36f, 0.26f, 0.18f) }, Min = 0.5f, Max = 0.9f }, k => k
                .Add(Paint * 0.7f, s => s.Limb(new[] { V(0f, 0f, -0.34f), V(0f, 0.01f, -0.05f), V(0f, 0.02f, 0.14f), V(0f, 0.02f, 0.26f) }, new[] { 0.02f, 0.08f, 0.075f, 0.03f }, 7, 2), grime: 0f, crease: 0f)
                .Add(Paint, s => { for (int e = -1; e <= 1; e += 2) s.Sheet(V(e * 0.05f, 0.03f, 0.16f), V(e * 0.5f, 0.04f, 0.36f), V(e * 0.56f, 0.03f, 0.08f), V(e * 0.05f, 0.02f, -0.06f)).Sheet(V(e * 0.05f, 0.02f, -0.02f), V(e * 0.46f, 0.02f, 0.02f), V(e * 0.34f, 0.01f, -0.36f), V(e * 0.05f, 0.01f, -0.18f)); }, move: beats, grime: 0f)
                .Add(Paint * 0.4f, s => { for (int e = -1; e <= 1; e += 2) s.Sheet(V(e * 0.3f, 0.045f, 0.2f), V(e * 0.4f, 0.047f, 0.2f), V(e * 0.4f, 0.046f, 0.1f), V(e * 0.3f, 0.044f, 0.1f)); }, move: beats, grime: 0f));
            Func<Vector3, Vector4> swims = p => { float u = Mathf.Clamp01((0.35f - p.z) / 0.9f); return new Vector4(0.2f * u * u, 0f, 0f, -p.z * 3.4f); };
            Def(new PropDef { Name = "fish", Skin = Surface.Hide, Tile = 0.9f, Paints = new[] { C(0.45f, 0.48f, 0.5f), C(0.5f, 0.36f, 0.14f), C(0.2f, 0.36f, 0.42f) }, Min = 0.6f, Max = 1.1f }, k => k
                .Add(Paint, s =>
                {
                    float[] z = { 0.5f, 0.4f, 0.22f, 0f, -0.2f, -0.38f }, h = { 0.02f, 0.11f, 0.2f, 0.22f, 0.13f, 0.045f };
                    for (int i = 0; i < 5; i++) for (int j = 0; j < 8; j++) { float a = j * 0.785f, b = a + 0.785f; Vector3 P(int n, float t) => V(Mathf.Cos(t) * h[n] * 0.45f, Mathf.Sin(t) * h[n], z[n]); Vector3 m = V(Mathf.Cos(a + 0.39f), Mathf.Sin(a + 0.39f), 0f); s.Face(P(i, a), P(i, b), P(i + 1, b), P(i + 1, a), m); }
                }, move: swims, grime: 0f, crease: 0f)
                .Add(Paint * 0.65f, s => { s.Sheet(V(0f, 0.03f, -0.36f), V(0f, -0.03f, -0.36f), V(0f, -0.22f, -0.62f), V(0f, 0f, -0.5f)).Sheet(V(0f, 0.03f, -0.36f), V(0f, -0.03f, -0.36f), V(0f, 0f, -0.5f), V(0f, 0.22f, -0.62f)).Sheet(V(0f, 0.18f, 0.16f), V(0f, 0.17f, -0.12f), V(0f, 0.24f, -0.24f), V(0f, 0.33f, -0.06f)); for (int e = -1; e <= 1; e += 2) s.Sheet(V(e * 0.08f, -0.03f, 0.18f), V(e * 0.08f, -0.07f, 0.1f), V(e * 0.22f, -0.13f, -0.02f), V(e * 0.2f, -0.06f, 0.04f)); }, move: swims, grime: 0f, crease: 0.9f));
            Def(new PropDef { Name = "drone", Paints = new[] { C(0.42f, 0.34f, 0.15f), C(0.3f, 0.32f, 0.33f) }, Min = 0.8f, Max = 1.2f }, k => k
                .Add(Paint, s => s.Lump(Vector3.zero, V(0.34f, 0.2f, 0.46f), Quaternion.identity, 0f, 12, 7).Box(V(0f, 0.2f, -0.08f), V(0.34f, 0.12f, 0.42f)), grime: 0f, crease: 0.5f)
                .Add(Iron * 1.5f, s => { for (int i = 0; i < 4; i++) { float x = (i % 2 * 2 - 1) * 0.62f, z = (i / 2 * 2 - 1) * 0.5f; s.Beam(V(x * 0.3f, 0.03f, z * 0.5f), V(x, 0.05f, z), 0.055f).Hoop(V(x, 0.05f, z), Vector3.right, Vector3.forward, 0.25f, 0.035f, 14, 4).Rod(V(x, -0.05f, z), V(x, 0.12f, z), 0.06f, 7); } s.Tube(new[] { V(0.1f, -0.12f, 0.25f), V(0.14f, -0.42f, 0.36f), V(0.05f, -0.52f, 0.6f) }, new[] { 0.045f, 0.035f, 0.025f }, 5).Tube(new[] { V(-0.1f, -0.12f, 0.25f), V(-0.14f, -0.42f, 0.36f), V(-0.05f, -0.52f, 0.6f) }, new[] { 0.045f, 0.035f, 0.025f }, 5); }, grime: 0f)
                .Add(Dark, s => { for (int i = 0; i < 4; i++) { float x = (i % 2 * 2 - 1) * 0.62f, z = (i / 2 * 2 - 1) * 0.5f; s.Box(V(x, 0.07f, z), V(0.44f, 0.012f, 0.05f), Quaternion.Euler(0f, i * 37f, 0f)); } }, grime: 0f)
                .Add(White, s => s.Box(V(0f, 0.02f, 0.46f), V(0.2f, 0.05f, 0.05f)), 0.6f));
        }
    }
}
