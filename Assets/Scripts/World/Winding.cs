using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A Rockway whose long pieces really bend (RSG-T123): walls, roads and coils are single meshes running the length of
    /// the view, every point of them laid along the rail each frame, so they snake with it instead of stepping. A long
    /// piece repeats every period and slides by the distance flown; it starts beyond the veil, so nothing arrives in sight.
    /// Colours are given as recipes and mixed again for every stage that shows the place.
    /// </summary>
    public abstract class Winding : Rockway
    {
        protected const float FarOff = 112f;     // where the landmark stands

        protected sealed class Length
        {
            // While it is still being cut finer by another thread, whoever asks for its points waits for them (RSG-T295).
            Mesh mesh;
            Vector3[] rest, now;
            public Mesh Mesh { get { Finish(); return mesh; } set => mesh = value; }
            public Vector3[] Rest { get { Finish(); return rest; } set => rest = value; }
            public Vector3[] Now { get { Finish(); return now; } set => now = value; }
            internal System.Threading.Tasks.Task<Refine.Cut> Finer;
            internal bool Ready => Finer == null || Finer.IsCompleted;
            internal void Finish()
            {
                if (Finer == null) return;
                Refine.Cut k = Finer.GetAwaiter().GetResult();
                Finer = null;
                if (!k.Changed) return;
                k.Put(mesh);
                mesh.bounds = Everywhere;
                rest = k.Points;
                now = new Vector3[rest.Length];
            }
            internal static readonly Bounds Everywhere = new Bounds(new Vector3(0f, 0f, 80f), Vector3.one * 700f);

            public float Period, Drift, Off;
            internal District Home;
            internal bool Cut, Hid;      // laid by a crossing's edge, and put away by it (RSG-T295)
            internal GameObject On;
            internal float[] Lo, Hi;     // how near and how far the face each point belongs to reaches
            internal Water.Sheet Wet;    // drawn as moving water in its place (RSG-T303)
        }

        readonly List<Length> lengths = new List<Length>();

        /// <summary>The pieces that run the length of the rail, for what is set down on them (RSG-T310): their unbent points, how far
        /// they have slid, and between which depths they are there now.</summary>
        internal int LongPieces => lengths.Count;
        /// <summary>A long piece as it lies along the rail just now; false for one that is put away.</summary>
        internal bool Standing(int i, out Vector3[] now, out Mesh mesh)
        {
            Length l = lengths[i];
            now = l.Now; mesh = l.Mesh;
            return !l.Hid && l.On != null && l.On.activeInHierarchy;
        }
        internal GameObject LongPiece(int i, out Vector3[] rest, out Mesh mesh, out float off, out float drift, out float from, out float to)
        {
            Length l = lengths[i];
            rest = l.Rest; mesh = l.Mesh; off = l.Off; drift = l.Drift;
            from = Back; to = Front;
            if (l.Home != null) Reaches(l.Home, out from, out to);
            return l.On;
        }
        readonly List<KeyValuePair<Item, Quaternion>> aimed = new List<KeyValuePair<Item, Quaternion>>();

        // ---------------------------------------------------------------- colour

        sealed class Recipe { public Material M; public Func<Theme, Color> Mix; public float Emission = -1f; public bool Far; public District Home, For; public float Shown; public Func<Theme, Color>[] Stops; public Texture2D Band; }
        readonly List<Recipe> recipes = new List<Recipe>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        /// <summary>An unlit colour; above 1 it blooms.</summary>
        protected Material Shine(Func<Theme, Color> mix) => Add(new Recipe { M = new Material(Look.Glow(Color.white, 1f)), Mix = mix });
        /// <summary>A lit colour with some light of its own.</summary>
        protected Material Solid(Func<Theme, Color> mix, float emission, Surface? surface = null, float tile = 9f)
            => Add(new Recipe { M = ShipMirror.In(this, surface, new Material(surface.HasValue ? Skins.Of(surface.Value, Color.gray, tile, 0.1f) : Look.Lit(Color.gray, 0.1f))), Mix = mix, Emission = emission });
        /// <summary>A colour for the landmark, seen through the haze as it is given.</summary>
        protected Material Distant(Func<Theme, Color> mix) => Add(new Recipe { M = SkyDome.Landmark(new Material(Look.Glow(Color.white, 1f))), Mix = mix, Far = true });

        /// <summary>
        /// A run of colours for the landmark, dark to light, each seen through the haze as it is given. A mesh takes its place in the
        /// run from its uv.x, so shading made with Modelling.Shade goes smoothly from one to the next.
        /// </summary>
        protected Material Ramp(params Func<Theme, Color>[] stops)
        {
            var r = new Recipe { M = SkyDome.Landmark(new Material(Look.Glow(Color.white, 1f))), Stops = stops, Far = true };
            r.Band = new Texture2D(Steps, 1, TextureFormat.RGBAHalf, false, true) { name = "ramp", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            r.M.SetTexture(BaseMap, r.Band);
            r.M.SetColor(BaseColor, Color.white);
            return Add(r);
        }
        const int Steps = 64;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly Color[] band = new Color[Steps];

        static void Lay(Recipe r, Theme t, Color lost, float how)
        {
            var at = new Color[r.Stops.Length];
            for (int i = 0; i < at.Length; i++) at[i] = Color.Lerp(lost, Mixed(r.Stops[i], true, t), how);
            for (int i = 0; i < Steps; i++)
            {
                float u = i / (Steps - 1f) * (at.Length - 1);
                int k = Mathf.Min((int)u, at.Length - 2);
                band[i] = Color.Lerp(at[k], at[k + 1], u - k);
                band[i].a = 1f;
            }
            r.Band.SetPixels(band);
            r.Band.Apply(false);
        }

        Material Add(Recipe r) { r.Home = Making; recipes.Add(r); return r.M; }
        protected internal override void Mine(List<UnityEngine.Object> all)
        {
            base.Mine(all);
            foreach (Recipe r in recipes) { all.Add(r.M); if (r.Band != null) all.Add(r.Band); }
        }

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            foreach (Recipe r in recipes)
            {
                r.Shown = -1f;
                if (r.Stops != null) { Lay(r, r.Home?.Seen ?? t, Color.black, 1f); continue; }
                Color c = Mixed(r.Mix, r.Far, r.Home?.Seen ?? t);
                r.M.SetColor(BaseColor, c);
                if (r.Emission >= 0f) r.M.SetColor(EmissionColor, c * r.Emission);
            }
        }

        static Color Mixed(Func<Theme, Color> mix, bool distant, Theme t)
        {
            Color c = mix(t);
            float fog = Mathf.Clamp(Mathf.InverseLerp(t.FogStart, t.FogEnd, FarOff - Tunnel.CameraZ), 0f, 0.93f);
            // The fog will take its share of a far thing, so give it that much more to start with.
            if (distant) for (int i = 0; i < 3; i++) c[i] = Mathf.Max(0f, (c[i] - t.Fog[i] * fog) / (1f - fog));
            c.a = 1f;
            return c;
        }

        /// <summary>
        /// An unlit mesh with its shading painted in: each face takes a tone by how it is turned to the sun. For landmarks, which
        /// stand beyond the reach of the light, and for reflections, which must not be solid.
        /// </summary>
        public static void Relief(Transform on, Mesh from, Material[] tones, Vector3 sun, float dim = 0f)
        {
            foreach (var p in Shaded(from, tones, sun, dim)) MeshKit.Child(on, from.name, p.Value, p.Key, Vector3.zero, Vector3.zero);
        }

        public static List<KeyValuePair<Material, Mesh>> Shaded(Mesh from, Material[] tones, Vector3 sun, float dim = 0f)
        {
            Vector3[] v = from.vertices;
            int[] t = from.triangles;
            var kits = new MeshKit[tones.Length];
            sun = sun.normalized;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) continue;
                float lit = 0.5f + 0.5f * Vector3.Dot(n.normalized, sun) - dim;
                int k = Mathf.Clamp((int)(lit * tones.Length), 0, tones.Length - 1);
                (kits[k] ?? (kits[k] = new MeshKit())).Tri(a, b, c, n);
            }
            var parts = new List<KeyValuePair<Material, Mesh>>();
            for (int k = 0; k < kits.Length; k++) if (kits[k] != null) parts.Add(new KeyValuePair<Material, Mesh>(tones[k], kits[k].Build(from.name)));
            return parts;
        }

        /// <summary>Round off a surface: every corner shared by several faces is lit as one, but a sharp edge stays sharp, and so do
        /// the two sides of a sheet.</summary>
        public static void Smooth(params Mesh[] meshes) => Smooth(0.3f, meshes);
        /// <summary>crease: how nearly two faces must face the same way to be rounded together, as the cosine between them. -2 rounds off everything.</summary>
        public static void Smooth(float crease, params Mesh[] meshes)
        {
            int count = 0;
            foreach (Mesh m in meshes) count += m.vertexCount;
            // The corners that meet at a place are strung together: last holds the latest of them, before the one ahead of each.
            var last = new Dictionary<long, int>(count / 3 + 1);
            var before = new int[count];
            var place = new long[count];
            var normal = new Vector3[count];
            int at = 0;
            foreach (Mesh m in meshes)
            {
                Vector3[] v = m.vertices, n = m.normals;
                Array.Copy(n, 0, normal, at, n.Length);
                for (int i = 0; i < v.Length; i++, at++)
                {
                    long k = ((long)Mathf.RoundToInt(v[i].x * 40f) & 0x1fffff) << 42 | ((long)Mathf.RoundToInt(v[i].y * 40f) & 0x1fffff) << 21 | (long)Mathf.RoundToInt(v[i].z * 40f) & 0x1fffff;
                    place[at] = k;
                    before[at] = last.TryGetValue(k, out int j) ? j : -1;
                    last[k] = at;
                }
            }
            at = 0;
            foreach (Mesh m in meshes)
            {
                var n = new Vector3[m.vertexCount];
                for (int i = 0; i < n.Length; i++, at++)
                {
                    Vector3 sum = Vector3.zero, own = normal[at];
                    for (int j = last[place[at]]; j >= 0; j = before[j]) if (Vector3.Dot(normal[j], own) > crease) sum += normal[j];
                    n[i] = sum != Vector3.zero ? sum.normalized : own;
                }
                m.normals = n;
            }
        }

        /// <summary>The same for one surface's points and normals, on any thread.</summary>
        internal static Vector3[] Rounded(Vector3[] v, Vector3[] normal, float crease)
        {
            var last = new Dictionary<long, int>(v.Length / 3 + 1);
            var before = new int[v.Length];
            var place = new long[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                long k = ((long)Mathf.RoundToInt(v[i].x * 40f) & 0x1fffff) << 42 | ((long)Mathf.RoundToInt(v[i].y * 40f) & 0x1fffff) << 21 | (long)Mathf.RoundToInt(v[i].z * 40f) & 0x1fffff;
                place[i] = k;
                before[i] = last.TryGetValue(k, out int j) ? j : -1;
                last[k] = i;
            }
            var n = new Vector3[v.Length];
            for (int i = 0; i < n.Length; i++)
            {
                Vector3 sum = Vector3.zero, own = normal[i];
                for (int j = last[place[i]]; j >= 0; j = before[j]) if (Vector3.Dot(normal[j], own) > crease) sum += normal[j];
                n[i] = sum != Vector3.zero ? sum.normalized : own;
            }
            return n;
        }

        private protected override bool Baking => bakes.Count > 0;
        /// <summary>One piece that has come back from the other thread is put in its place.</summary>
        private protected override void Bake()
        {
            if (!bakes.Peek().Ready) { Slices.Share(0f); return; }      // nothing more this frame: the other thread has it
            Length l = bakes.Dequeue();
            l.Finish();
            if (l.Home != null && l.Lo == null) Faces(l, l.Mesh.triangles);
        }
        readonly Queue<Length> bakes = new Queue<Length>();

        // ---------------------------------------------------------------- long pieces

        /// <summary>Lay a mesh along the rail. It must reach from Back to Front plus one period, and repeat every period.</summary>
        protected Length Lay(string name, Mesh mesh, Material mat, float period, float drift = 0f)
        {
            Refine.Cut finer = Refine.Wants(mat) && !Water.Covers(this, name) ? Refine.Take(mesh, mat, period) : null;
            mesh.MarkDynamic();
            Vector3[] rest = mesh.vertices;
            var l = new Length { Mesh = mesh, Rest = rest, Now = new Vector3[rest.Length], Period = period, Drift = drift };
            mesh.bounds = Length.Everywhere;
            if (finer != null)
            {
                l.Finer = System.Threading.Tasks.Task.Run(() => { Refine.Shape(finer); return finer; });
                if (Slices.Cutting) { bakes.Enqueue(l); Slices.Owe(l.Finer); } else l.Finish();
            }
            l.On = MeshKit.Make(name, mesh, mat, transform);
            l.Home = Making;
            if (l.Home != null && l.Finer == null) Faces(l, mesh.triangles);
            Skins.Ride(l.On);
            l.Wet = Water.Cover(this, name, l.On, rest, l.Home);
            lengths.Add(l);
            return l;
        }

        /// <summary>
        /// Sweep an outline along the rail. outline(row) gives it at one of the rows of a period; shade(row, edge) picks each
        /// face's material. Faces look to the left of the outline's direction for side +1, to the right for -1.
        /// </summary>
        protected Length[] Loft(string name, float period, int rows, Func<int, Vector2[]> outline, Material[] mats, Func<int, int, int> shade, float side, float drift = 0f)
        {
            var kits = new MeshKit[mats.Length];
            var cuts = new Vector2[rows][];
            for (int r = 0; r < rows; r++) cuts[r] = outline(r);
            float step = period / rows;
            int count = Mathf.CeilToInt((Span + period) / step);
            for (int r = 0; r < count; r++)
            {
                Vector2[] a = cuts[r % rows], b = cuts[(r + 1) % rows];
                float z = Back + r * step;
                for (int e = 0; e + 1 < a.Length; e++)
                {
                    int m = shade(r % rows, e);
                    if (m < 0) continue;
                    Vector2 d = a[e + 1] - a[e] + b[e + 1] - b[e];
                    (kits[m] ?? (kits[m] = new MeshKit())).Quad(new Vector3(a[e].x, a[e].y, z), new Vector3(a[e + 1].x, a[e + 1].y, z),
                        new Vector3(b[e + 1].x, b[e + 1].y, z + step), new Vector3(b[e].x, b[e].y, z + step), new Vector3(-d.y, d.x, 0f) * side);
                }
            }
            var made = new List<Length>();
            for (int m = 0; m < mats.Length; m++) if (kits[m] != null) made.Add(Lay(name, kits[m].Build(name), mats[m], period, drift));
            return made.ToArray();
        }

        /// <summary>Lay everything under a node along the rail, repeated every period. The node holds one period of it, from z = 0.</summary>
        protected void Strew(Transform node, float period, float drift = 0f)
        {
            node.localPosition = Vector3.zero;
            var by = Sorted(node);
            int copies = Mathf.CeilToInt(Span / period) + 1;
            foreach (var kv in by)
            {
                var all = new List<CombineInstance>();
                for (int c = 0; c < copies; c++)
                    foreach (CombineInstance one in kv.Value)
                        all.Add(new CombineInstance { mesh = one.mesh, transform = Matrix4x4.Translate(new Vector3(0f, 0f, Back + c * period)) * one.transform });
                Lay(node.name, Combined(node.name, all), kv.Key, period, drift);
            }
            DestroyImmediate(node.gameObject);
        }

        /// <summary>Join everything under a node into one mesh for each material: many small parts at the cost of a few.</summary>
        protected static void Weld(Transform node)
        {
            var by = Sorted(node);
            for (int i = node.childCount - 1; i >= 0; i--) DestroyImmediate(node.GetChild(i).gameObject);
            foreach (var kv in by) MeshKit.Child(node, node.name, Combined(node.name, kv.Value), kv.Key, Vector3.zero, Vector3.zero);
        }

        static Dictionary<Material, List<CombineInstance>> Sorted(Transform node)
        {
            var by = new Dictionary<Material, List<CombineInstance>>();
            Matrix4x4 home = node.worldToLocalMatrix;
            foreach (MeshFilter f in node.GetComponentsInChildren<MeshFilter>())
            {
                Material m = f.GetComponent<MeshRenderer>().sharedMaterial;
                if (!by.TryGetValue(m, out var list)) by[m] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = f.sharedMesh, transform = home * f.transform.localToWorldMatrix });
            }
            return by;
        }

        static Mesh Combined(string name, List<CombineInstance> parts)
        {
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.CombineMeshes(parts.ToArray(), true, true);
            return m;
        }

        /// <summary>
        /// A band wound round the rail. section is its outline as (radius, along), counter-clockwise; hand is +1 or -1.
        /// </summary>
        protected static Mesh Coil(Vector2[] section, float pitch, float hand, int perTurn, float length)
        {
            var k = new MeshKit();
            int n = Mathf.CeilToInt(length / pitch * perTurn);
            for (int i = 0; i < n; i++)
            {
                float t0 = (float)i / perTurn, t1 = (i + 1f) / perTurn, mid = (t0 + t1) * 0.5f * Tunnel.TwoPi * hand;
                for (int e = 0; e < section.Length; e++)
                {
                    Vector2 p = section[e], q = section[(e + 1) % section.Length], d = q - p;
                    var face = new Vector3(Mathf.Cos(mid) * d.y, Mathf.Sin(mid) * d.y, -d.x);
                    k.Quad(On(p, t0), On(q, t0), On(q, t1), On(p, t1), face);
                }
            }
            return k.Build("coil");
            Vector3 On(Vector2 p, float turn)
            {
                float a = turn * Tunnel.TwoPi * hand;
                return new Vector3(Mathf.Cos(a) * p.x, Mathf.Sin(a) * p.x, Back + turn * pitch + p.y);
            }
        }

        /// <summary>
        /// A mass standing right across the way with one hole through it, for a district's gate (RSG-T252). inner(angle, u) is the
        /// hole's radius, u 0 at its near mouth and 1 at its far one: never under 13.9. outer(angle) is how far its two faces run.
        /// tone(angle, radius, face) picks each part's material, face -1 near, 0 the hole, 1 far. A mesh for each material.
        /// </summary>
        protected static Mesh[] Bore(Func<float, float, float> inner, Func<float, float> outer, float near, float far, int around, float rough, int tones, Func<float, float, int, int> tone)
        {
            const int along = 6, rings = 8;
            var kits = new MeshKit[tones];
            Vector3 In(int i, int k)
            {
                float a = i % around * Tunnel.TwoPi / around, u = k / (float)along, r = inner(a, u);
                return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Mathf.Lerp(near, far, u));
            }
            Vector3 On(int i, int j, int face)
            {
                float a = i % around * Tunnel.TwoPi / around, r = Mathf.Lerp(inner(a, face < 0 ? 0f : 1f), outer(a), Mathf.Pow(j / (float)rings, 1.5f));
                float out01 = j == 0 ? 0f : Hash(i % around * 7 + j, 400 + face);
                return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, (face < 0 ? near : far) + face * rough * out01);
            }
            void Quad(int t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 way) => (kits[Mathf.Clamp(t, 0, tones - 1)] ??= new MeshKit()).Quad(a, b, c, d, way);
            for (int i = 0; i < around; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / around;
                var way = new Vector3(-Mathf.Cos(a), -Mathf.Sin(a), 0f);
                for (int k = 0; k < along; k++) Quad(tone(a, 14f, 0), In(i, k), In(i + 1, k), In(i + 1, k + 1), In(i, k + 1), way);
                for (int face = -1; face <= 1; face += 2)
                    for (int j = 0; j < rings; j++)
                    {
                        Vector3 p = On(i, j, face), q = On(i + 1, j + 1, face);
                        Quad(tone(a, ((Vector2)(p + q)).magnitude * 0.5f, face), p, On(i + 1, j, face), q, On(i, j + 1, face), new Vector3(0f, 0f, face));
                    }
            }
            var made = new Mesh[tones];
            for (int t = 0; t < tones; t++) if (kits[t] != null) made[t] = kits[t].Build("bore");
            return made;
        }

        /// <summary>Keep a thing square to the rail as the rail turns.</summary>
        internal override Quaternion Aim0(Item it) => Aimed(it, out _) ? Quaternion.LookRotation(Heading(it.Pos.z)) : Quaternion.identity;
        internal override Quaternion Rests(Item it) => Aimed(it, out Quaternion rest) ? Quaternion.LookRotation(Heading(it.Pos.z)) * rest : base.Rests(it);
        bool Aimed(Item it, out Quaternion rest)
        {
            foreach (var kv in aimed) if (kv.Key == it) { rest = kv.Value; return true; }
            rest = Quaternion.identity;
            return false;
        }
        protected Item Aim(Item it) { aimed.Add(new KeyValuePair<Item, Quaternion>(it, it.T.localRotation)); return it; }

        /// <summary>The way the rail points at depth z.</summary>
        protected Vector3 Heading(float z) => Rail.Bend(z + 3f) - Rail.Bend(z - 3f) + new Vector3(0f, 0f, 6f);

        static void Faces(Length l, int[] corners)
        {
            int n = l.Rest.Length;
            l.Lo = new float[n]; l.Hi = new float[n];
            for (int i = 0; i < n; i++) l.Lo[i] = l.Hi[i] = l.Rest[i].z;
            // Twice, so that the two halves of a four-sided face that share corners agree.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < corners.Length; i += 3)
                {
                    int a = corners[i], b = corners[i + 1], c = corners[i + 2];
                    l.Lo[a] = l.Lo[b] = l.Lo[c] = Mathf.Min(l.Lo[a], Mathf.Min(l.Lo[b], l.Lo[c]));
                    l.Hi[a] = l.Hi[b] = l.Hi[c] = Mathf.Max(l.Hi[a], Mathf.Max(l.Hi[b], l.Hi[c]));
                }
        }

        /// <summary>A long piece of one district, cut off where the district ends (RSG-T252).</summary>
        void LayCut(Length l)
        {
            if (l.Home == null && !l.On.activeSelf && !l.Hid) return;        // put away by its own place
            if (l.Lo == null) Faces(l, l.Mesh.triangles);
            bool on = Reaches(l.Home, out float from, out float to) && from < Front + l.Period && to > Back, torn = IsTorn;
            l.Cut = torn;
            if (l.On.activeSelf != on) { l.On.SetActive(on); l.Hid = !on; }
            if (!on) return;
            l.Wet?.Reach(from, to);
            float last = float.NaN, at = 0f;
            Vector3 bend = Vector3.zero, away = new Vector3(0f, -200f, Mathf.Clamp(0f, from, to));
            Vector3[] rest = l.Rest, now = l.Now;
            for (int i = 0; i < rest.Length; i++)
            {
                if (l.Lo[i] - l.Off >= to || l.Hi[i] - l.Off <= from) { now[i] = away; continue; }
                Vector3 v = rest[i];
                if (v.z != last) { last = v.z; at = Mathf.Clamp(v.z - l.Off, from, to); bend = Rail.Bend(at); }
                now[i] = new Vector3(v.x + bend.x, v.y + bend.y, at);
                if (torn) now[i] = Broken(v, now[i]);
            }
            l.Mesh.SetVertices(now, 0, now.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            // Never shorter than what counts as a long piece (FarShapes).
            float near = Mathf.Max(from, Back - l.Period), far = Mathf.Min(to, Front + l.Period);
            if (from > near - 1f) far = Mathf.Max(far, near + 130f); else near = Mathf.Min(near, far - 130f);
            l.Mesh.bounds = new Bounds(new Vector3(0f, 0f, (near + far) * 0.5f), new Vector3(700f, 700f, far - near));
        }

        /// <summary>The landmarks of districts, sunk in the haze or out of it again.</summary>
        void Fade()
        {
            float fog = Mathf.Clamp(Mathf.InverseLerp(RenderSettings.fogStartDistance, RenderSettings.fogEndDistance, FarOff - Tunnel.CameraZ), 0f, 0.93f);
            Color lost = RenderSettings.fogColor * (1f + 0.2f / (1f - fog));
            foreach (Recipe r in recipes)
            {
                if (!r.Far) continue;
                // One that no district owns serves whichever landmark is up.
                District on = r.Home ?? Marked;
                if (on == null || on.Seen == null) continue;
                float how = Sight(on);
                if (how == r.Shown && on == r.For) continue;
                r.Shown = how;
                r.For = on;
                if (r.Stops != null) { Lay(r, on.Seen, lost, how); continue; }
                Color c = Color.Lerp(lost, Mixed(r.Mix, true, on.Seen), how);
                c.a = 1f;
                r.M.SetColor(BaseColor, c);
            }
        }

        /// <summary>What to multiply a light on the landmark by, so that the haze before it leaves what was asked for: haze thins what
        /// is added to the picture just as it hides what is solid.</summary>
        protected static float Thinned => 1f / (1f - Mathf.Clamp(Mathf.InverseLerp(RenderSettings.fogStartDistance, RenderSettings.fogEndDistance, FarOff - Tunnel.CameraZ), 0f, 0.85f));

        protected sealed override void Frame(float dt, float speed)
        {
            if (Stretches != null) Fade();
            foreach (Length l in lengths)
            {
                l.Off = Mathf.Repeat(l.Off + (speed + l.Drift) * dt, l.Period);
                if (l.Wet != null) l.Wet.Drift = l.Drift;
                if (l.Home != null || IsTorn) { LayCut(l); continue; }
                if (l.Cut)
                {
                    l.Cut = false;
                    l.Wet?.Reach(-1e6f, 1e6f);
                    if (l.Hid) { l.Hid = false; l.On.SetActive(true); }
                }
                float last = float.NaN;
                Vector3 bend = Vector3.zero;
                Vector3[] rest = l.Rest, now = l.Now;
                for (int i = 0; i < rest.Length; i++)
                {
                    Vector3 v = rest[i];
                    if (v.z != last) { last = v.z; bend = Rail.Bend(v.z - l.Off); }
                    now[i] = new Vector3(v.x + bend.x, v.y + bend.y, v.z - l.Off);
                }
                l.Mesh.SetVertices(now, 0, now.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            }
            foreach (var kv in aimed) kv.Key.T.localRotation = Quaternion.LookRotation(Heading(kv.Key.Pos.z)) * kv.Value;
            Live(dt, speed);
        }

        /// <summary>Whatever moves by itself.</summary>
        protected virtual void Live(float dt, float speed) { }

        // ---------------------------------------------------------------- parts

        protected static Transform Block(Transform parent, Material mat, Vector3 pos, Vector3 size, Vector3 euler = default)
            => Part(parent, "Block", MeshKit.Box(Vector3.one), mat, pos, euler, size);
        protected static Transform Lump(Transform parent, Material mat, Vector3 pos, Vector3 size, int seed = 0, float rough = 0f, int fine = 1)
            => Part(parent, "Lump", MeshKit.Ico(1f, fine, rough, seed), mat, pos, Vector3.zero, size);
        /// <summary>A cone or spire from its base, tapering to a point.</summary>
        protected static Transform Spire(Transform parent, Material mat, Vector3 foot, Vector3 size, Vector3 euler = default, int sides = 6)
            => Part(parent, "Spire", MeshKit.Pyramid(sides, 1f, 1f), mat, foot, euler, size);
        /// <summary>A beam from one point to another.</summary>
        protected static Transform Beam(Transform parent, Material mat, Vector3 a, Vector3 b, float wide, float deep)
        {
            Transform t = Block(parent, mat, (a + b) * 0.5f, new Vector3(wide, deep, Vector3.Distance(a, b)));
            Vector3 d = b - a;
            t.localRotation = Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.forward : Vector3.up);
            return t;
        }
        protected static Transform Joint(Transform parent, Vector3 pos)
        {
            Transform t = new GameObject("Joint").transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }
        protected static float Ease(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));
        /// <summary>A steady pseudo-random 0..1 for a pair of whole numbers.</summary>
        protected static float Hash(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f, 1f);
    }
}
