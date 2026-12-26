using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Builds the low-poly, flat-shaded meshes in code (RSG-T29). Every triangle gets its own three vertices, so
    /// normals come out faceted. Triangles are wound to face away from a given inside point (or along a given
    /// outward direction), so the shapes don't depend on hand-checked winding.
    /// </summary>
    public sealed class MeshKit
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<int> tris = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, outward) < 0f) { Vector3 t = b; b = c; c = t; }
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        /// <summary>A triangle facing away from an inside point.</summary>
        public void TriFrom(Vector3 a, Vector3 b, Vector3 c, Vector3 inside) => Tri(a, b, c, (a + b + c) / 3f - inside);

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Tri(a, b, c, outward);
            Tri(a, c, d, outward);
        }

        /// <summary>A shape made elsewhere, its corners shared as they are.</summary>
        public void Append(Vector3[] v, int[] t)
        {
            int at = verts.Count;
            verts.AddRange(v);
            foreach (int i in t) tris.Add(at + i);
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65535) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ---------------------------------------------------------------- shapes

        static readonly Dictionary<string, Mesh> shared = new Dictionary<string, Mesh>();
        // Which of them only one place has ever asked for, so that they can go with it (RSG-T295).
        static readonly HashSet<Mesh> kept = new HashSet<Mesh>();
        static readonly Dictionary<Mesh, (Scenic by, string key)> owned = new Dictionary<Mesh, (Scenic, string)>();
        /// <summary>The place being built just now, if one is.</summary>
        internal static Scenic Maker;
        internal static bool IsKept(Mesh m) => kept.Contains(m);
        /// <summary>A shape that came with the game, not made by it: never thrown away with a place that used it.</summary>
        internal static void Keep(Mesh m) => kept.Add(m);

        /// <summary>Take off the shelf what was made for this place and never asked for by anything else.</summary>
        internal static List<Mesh> Release(Scenic by)
        {
            var all = new List<Mesh>();
            foreach (var kv in owned) if (kv.Value.by == by) all.Add(kv.Key);
            foreach (Mesh m in all) { shared.Remove(owned[m].key); owned.Remove(m); kept.Remove(m); }
            return all;
        }

        /// <summary>Destroy the meshes under root that were built for it alone (not shared from the cache).</summary>
        public static void ReleaseOwned(GameObject root)
        {
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = f.sharedMesh;
                if (m != null && !kept.Contains(m)) Object.Destroy(m);
            }
        }

        /// <summary>A mesh made elsewhere, made once and shared from then on under this key.</summary>
        public static Mesh Keep(string key, System.Func<Mesh> make) => Cached(key, make);

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (shared.TryGetValue(key, out Mesh m) && m != null)
            {
                if (owned.TryGetValue(m, out var o) && o.by != Maker) owned.Remove(m);
                return m;
            }
            m = make();
            shared[key] = m;
            kept.Add(m);
            if (Maker != null) owned[m] = (Maker, key);
            return m;
        }

        /// <summary>A closed polygon (counter-clockwise in XY) extruded along Z by depth, centred on z = 0.</summary>
        public static Mesh Extrude(string name, IList<Vector2> poly, float depth, float bevelTop = 1f)
        {
            var k = new MeshKit();
            float h = depth * 0.5f;
            Vector2 c = Vector2.zero;
            foreach (Vector2 p in poly) c += p;
            c /= poly.Count;
            Vector3 cf = new Vector3(c.x, c.y, -h * bevelTop - h * 0.4f), cb = new Vector3(c.x, c.y, h);
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 p = poly[i], q = poly[(i + 1) % poly.Count];
                Vector3 pf = new Vector3(p.x, p.y, -h), qf = new Vector3(q.x, q.y, -h);
                Vector3 pb = new Vector3(p.x, p.y, h), qb = new Vector3(q.x, q.y, h);
                Vector2 e = q - p;
                Vector3 outward = new Vector3(e.y, -e.x, 0f);
                k.Quad(pf, qf, qb, pb, outward);
                k.Tri(cf, pf, qf, Vector3.back);   // a shallow pyramid on the face toward the camera: facets catch light
                k.Tri(cb, qb, pb, Vector3.forward);
            }
            return k.Build(name);
        }

        /// <summary>The player's fighter in one piece (RSG-T178).</summary>
        public static Mesh Ship() => Cached("ship", ShipModel.Whole);

        public static Mesh Octa(float rx, float ry, float rz) => Cached($"octa{rx}{ry}{rz}", () =>
        {
            var k = new MeshKit();
            Vector3[] eq = { new Vector3(rx, 0, 0), new Vector3(0, ry, 0), new Vector3(-rx, 0, 0), new Vector3(0, -ry, 0) };
            Vector3 f = new Vector3(0, 0, -rz), b = new Vector3(0, 0, rz);
            for (int i = 0; i < 4; i++)
            {
                k.TriFrom(eq[i], eq[(i + 1) % 4], f, Vector3.zero);
                k.TriFrom(eq[i], eq[(i + 1) % 4], b, Vector3.zero);
            }
            return k.Build("octa");
        });

        public static Mesh Star(int points, float outer, float inner, float depth) => Cached($"star{points}{outer}{inner}{depth}", () =>
        {
            var poly = new List<Vector2>();
            for (int i = 0; i < points * 2; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / points;
                float r = (i % 2 == 0) ? outer : inner;
                poly.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
            }
            return Extrude("star", poly, depth);
        });

        public static Mesh Prism(int sides, float radius, float depth, float twist = 0f) => Cached($"prism{sides}{radius}{depth}{twist}", () =>
        {
            var poly = new List<Vector2>();
            for (int i = 0; i < sides; i++)
            {
                float a = twist + i * Tunnel.TwoPi / sides;
                poly.Add(new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius));
            }
            return Extrude("prism", poly, depth);
        });

        public static Mesh Pyramid(int sides, float radius, float height) => Cached($"pyr{sides}{radius}{height}", () =>
        {
            var k = new MeshKit();
            Vector3 apex = new Vector3(0, height, 0), basec = Vector3.zero;
            Vector3 inside = new Vector3(0, height * 0.3f, 0);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Tunnel.TwoPi / sides, a1 = (i + 1) * Tunnel.TwoPi / sides;
                Vector3 p = new Vector3(Mathf.Cos(a0) * radius, 0, Mathf.Sin(a0) * radius);
                Vector3 q = new Vector3(Mathf.Cos(a1) * radius, 0, Mathf.Sin(a1) * radius);
                k.TriFrom(p, q, apex, inside);
                k.TriFrom(p, q, basec, inside);
            }
            return k.Build("pyramid");
        });

        public static Mesh Box(Vector3 size) => Cached($"box{size}", () =>
        {
            var k = new MeshKit();
            Vector3 h = size * 0.5f;
            Vector3[] c =
            {
                new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(-h.x, h.y, -h.z),
                new Vector3(-h.x, -h.y, h.z), new Vector3(h.x, -h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z)
            };
            int[,] faces = { { 0, 1, 2, 3 }, { 5, 4, 7, 6 }, { 4, 0, 3, 7 }, { 1, 5, 6, 2 }, { 3, 2, 6, 7 }, { 4, 5, 1, 0 } };
            for (int f = 0; f < 6; f++)
            {
                Vector3 a = c[faces[f, 0]], b = c[faces[f, 1]], cc = c[faces[f, 2]], d = c[faces[f, 3]];
                k.Quad(a, b, cc, d, (a + b + cc + d) * 0.25f);
            }
            return k.Build("box");
        });

        /// <summary>A low-poly sphere (icosahedron, optionally subdivided once), optionally lumpy.</summary>
        public static Mesh Ico(float radius, int subdiv, float jitter = 0f, int seed = 0) => Cached($"ico{radius}{subdiv}{jitter}{seed}", () =>
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            var f = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            for (int s = 0; s < subdiv; s++)
            {
                var mid = new Dictionary<long, int>();
                var nf = new List<int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int idx)) return idx;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized);
                    mid[key] = v.Count - 1;
                    return v.Count - 1;
                }
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            var rng = new System.Random(seed);
            for (int i = 0; i < v.Count; i++)
            {
                float j = 1f + (jitter > 0f ? ((float)rng.NextDouble() * 2f - 1f) * jitter : 0f);
                v[i] = v[i] * radius * j;
            }
            var k = new MeshKit();
            for (int i = 0; i < f.Count; i += 3) k.TriFrom(v[f[i]], v[f[i + 1]], v[f[i + 2]], Vector3.zero);
            return k.Build("ico");
        });

        /// <summary>A ring segment in XY (angles in radians from +X, counter-clockwise), thickness along Z.</summary>
        public static Mesh Arc(float inner, float outer, float start, float sweep, int segments, float depth)
        {
            var k = new MeshKit();
            float h = depth * 0.5f;
            for (int i = 0; i < segments; i++)
            {
                float a0 = start + sweep * i / segments, a1 = start + sweep * (i + 1) / segments;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f), d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                Vector3 i0f = d0 * inner + Vector3.back * h, i1f = d1 * inner + Vector3.back * h;
                Vector3 o0f = d0 * outer + Vector3.back * h, o1f = d1 * outer + Vector3.back * h;
                Vector3 i0b = d0 * inner + Vector3.forward * h, i1b = d1 * inner + Vector3.forward * h;
                Vector3 o0b = d0 * outer + Vector3.forward * h, o1b = d1 * outer + Vector3.forward * h;
                k.Quad(i0f, o0f, o1f, i1f, Vector3.back);
                k.Quad(i0b, o0b, o1b, i1b, Vector3.forward);
                Vector3 mid = (d0 + d1).normalized;
                k.Quad(o0f, o1f, o1b, o0b, mid);
                k.Quad(i0f, i1f, i1b, i0b, -mid);
                if (i == 0) k.Quad(i0f, o0f, o0b, i0b, new Vector3(Mathf.Sin(a0), -Mathf.Cos(a0), 0f));
                if (i == segments - 1) k.Quad(i1f, o1f, o1b, i1b, new Vector3(-Mathf.Sin(a1), Mathf.Cos(a1), 0f));
            }
            return k.Build("arc");
        }

        /// <summary>Circle outlines as line segments (unlit, for tunnel rings and guides).</summary>
        public static Mesh Circle(float radius, int segments) => Cached($"circle{radius}{segments}", () =>
        {
            var m = new Mesh { name = "circle" };
            var v = new Vector3[segments];
            var idx = new int[segments * 2];
            for (int i = 0; i < segments; i++)
            {
                float a = i * Tunnel.TwoPi / segments;
                v[i] = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                idx[i * 2] = i;
                idx[i * 2 + 1] = (i + 1) % segments;
            }
            m.vertices = v;
            m.SetIndices(idx, MeshTopology.Lines, 0);
            m.RecalculateBounds();
            return m;
        });

        // ---------------------------------------------------------------- objects

        public static GameObject Make(string name, Mesh mesh, Material mat, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            bool solid = Lighting.Casts(mat);       // RSG-T323
            r.shadowCastingMode = solid ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = solid;
            return go;
        }

        public static GameObject Child(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 localEuler, float scale = 1f)
        {
            GameObject go = Make(name, mesh, mat, parent);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = Vector3.one * scale;
            return go;
        }
    }
}
