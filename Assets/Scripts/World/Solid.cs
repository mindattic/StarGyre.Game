using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What the scenery is made of, for shots (RSG-T185). The scenery has no colliders: each lit surface's own triangles are
    /// tested, near the line of fire only, so a shot stops where the rock, column or hull you see begins. It leaves sparks
    /// and a burn that rides away with the surface. Glows, fog and dust are not solid. What holds a wall up counts too; the
    /// wall itself, inside the ring, answers for its own hits. The ship is held to the same surfaces, and to those of every
    /// obstacle, and of a boss while it fights: whatever you see it touch, it has hit (RSG-T212).
    /// </summary>
    public sealed class Solid : MonoBehaviour
    {
        const int PerChunk = 24, RebuildEvery = 3;
        const float Margin = 3.2f;          // how far scenery can come between two rebuilds
        const float MostAhead = 0.05f;      // seconds: the longest frame the hull reaches ahead by

        sealed class Shape
        {
            public Mesh Mesh;
            public readonly List<Vector3> V = new List<Vector3>();
            public int[] T;
            public Bounds[] Chunks;
            public int Looks;
            public bool Moving, Box;
        }
        struct Body { public MeshRenderer R; public Transform T; public Shape S; public bool Bent, HullOnly; public Boss Of; public Transform Wall; }
        struct Near { public Bounds B; public Body Body; }

        static Solid me;
        static readonly List<Body> bodies = new List<Body>();
        static readonly List<Near> near = new List<Near>();
        static readonly Dictionary<Mesh, Shape> shapes = new Dictionary<Mesh, Shape>();
        static readonly List<MeshRenderer> found = new List<MeshRenderer>();
        static readonly List<Mesh> gone = new List<Mesh>();
        static readonly List<Vector3> look = new List<Vector3>();
        static readonly int BentId = Shader.PropertyToID("_Bent");
        static int builtAt = -99;
        static float listAt = -9f;
        static Theme listed;
        /// <summary>Something shows another mesh than it did (RSG-T299): look at everything afresh now.</summary>
        internal static void Again() { listAt = -9f; builtAt = -99; }

        internal static bool IsBent(Material m) => m.HasProperty(BentId) && m.GetFloat(BentId) > 0.5f;
        internal static bool IsSolid(Material m) => m != null && m.renderQueue < 2500 && (m.shader.name.EndsWith("/Lit") || m.shader.name == "StarGyre/Skin");

        static Shape ShapeOf(Mesh mesh)
        {
            if (shapes.TryGetValue(mesh, out Shape s)) return s;
            shapes[mesh] = s = new Shape { Mesh = mesh, Box = !mesh.isReadable };
            if (!s.Box) { mesh.GetVertices(s.V); s.T = mesh.GetTopology(0) == MeshTopology.Triangles ? mesh.triangles : new int[0]; Chunk(s); }
            return s;
        }

        /// <summary>Read a mesh ahead of time: a place's all at once are a long frame (RSG-T295).</summary>
        internal static void Learn(Mesh m) => ShapeOf(m);

        static void Chunk(Shape s)
        {
            int n = (s.T.Length / 3 + PerChunk - 1) / PerChunk;
            if (s.Chunks == null || s.Chunks.Length != n) s.Chunks = new Bounds[n];
            for (int c = 0; c < n; c++)
            {
                int from = c * PerChunk * 3, to = Mathf.Min(from + PerChunk * 3, s.T.Length);
                Vector3 lo = s.V[s.T[from]], hi = lo;
                for (int i = from + 1; i < to; i++) { Vector3 v = s.V[s.T[i]]; lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
                s.Chunks[c].SetMinMax(lo, hi);
            }
        }

        /// <summary>Water, lava and walls that breathe rewrite their mesh as they go: found out by looking twice, then kept up with.</summary>
        static void KeepUp(Shape s)
        {
            if (s.Box || (!s.Moving && s.Looks > 40)) return;
            s.Looks++;
            if (!s.Moving && s.Looks % 10 != 1) return;
            s.Mesh.GetVertices(look);
            if (look.Count != s.V.Count || look.Count == 0) { if (look.Count == 0) return; s.T = s.Mesh.triangles; }
            else if (!s.Moving && look[0] == s.V[0] && look[look.Count / 2] == s.V[look.Count / 2]) return;
            s.Moving = true;
            s.V.Clear();
            s.V.AddRange(look);
            Chunk(s);
        }

        /// <summary>
        /// This mesh has just been drawn afresh, all of it, from these corners and faces (RSG-T309): what is dug is open to shots and ships in
        /// the same frame. Whoever says so says it every time, so the mesh is not looked over for changes as well.
        /// </summary>
        public static void Changed(Mesh mesh, Vector3[] v, int corners, int[] t, int places)
        {
            if (!shapes.TryGetValue(mesh, out Shape s)) shapes[mesh] = s = new Shape { Mesh = mesh };
            s.Looks = 1000;
            s.V.Clear();
            for (int i = 0; i < corners; i++) s.V.Add(v[i]);
            // What is left of the array is faces of no size: they hit nothing, and it need not be made again for every change.
            if (s.T == null || s.T.Length < places || s.T.Length == 0) s.T = new int[Mathf.Max(PerChunk * 3, (places + places / 3) / (PerChunk * 3) * (PerChunk * 3) + PerChunk * 3)];
            System.Array.Copy(t, s.T, places);
            System.Array.Clear(s.T, places, s.T.Length - places);
            if (corners == 0) s.V.Add(Vector3.zero);
            Chunk(s);
        }

        static void List(Component under, Transform wall, bool hullOnly = false, Boss boss = null)
        {
            under.GetComponentsInChildren(false, found);
            foreach (MeshRenderer r in found)
            {
                Material m = r.sharedMaterial;
                if (!r.enabled || !IsSolid(m)) continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                bodies.Add(new Body { R = r, T = r.transform, S = ShapeOf(f.sharedMesh), Bent = m.HasProperty(BentId) && m.GetFloat(BentId) > 0.5f, Wall = wall, HullOnly = hullOnly, Of = boss });
            }
        }

        static void Rebuild()
        {
            Railscape rail = Railscape.I;
            builtAt = Time.frameCount;
            near.Clear();
            if (rail == null) return;
            if (rail.CurrentTheme != listed || Time.time - listAt > 0.7f || Time.time < listAt)
            {
                if (rail.CurrentTheme != listed && !rail.Between) shapes.Clear();      // a crossing has just learned them all (RSG-T295)
                listed = rail.CurrentTheme;
                listAt = Time.time;
                bodies.Clear();
                gone.Clear();
                foreach (Mesh m in shapes.Keys) if (m == null) gone.Add(m);
                foreach (Mesh m in gone) shapes.Remove(m);
                List(rail, null);
                foreach (Forged f in Forged.All)
                {
                    Hazard wall = f.GetComponentInParent<Hazard>();
                    if (wall != null) List(f, wall.transform);
                }
                Game g = Game.I;
                foreach (Hazard h in g.HazardsView)
                    if (h != null && !h.Dead && !(h is PowerUp) && h.GetComponentInChildren<Forged>() == null) List(h, null);      // shots too (RSG-T185)
                if (g.Boss != null) List(g.Boss, null, true, g.Boss);
            }
            const float reach = Tunnel.RingRadius + 2.5f;
            foreach (Body b in bodies)
            {
                if (b.R == null || !b.R.enabled || !b.R.gameObject.activeInHierarchy) continue;
                Bounds box = b.R.bounds;
                box.Expand(Margin * 2f);
                Vector3 lo = box.min, hi = box.max;
                if (hi.z < -6f || lo.z > Tunnel.FarZ) continue;
                if (!b.Bent)
                {
                    float x = Mathf.Clamp(0f, lo.x, hi.x), y = Mathf.Clamp(0f, lo.y, hi.y);
                    if (x * x + y * y > reach * reach) continue;
                }
                KeepUp(b.S);
                near.Add(new Near { B = box, Body = b });
            }
        }

        /// <summary>Does the line from a to b run into the scenery? The nearest place it does, and which way that surface faces.</summary>
        public static bool Hit(Vector3 a, Vector3 b, out Vector3 at, out Vector3 normal, out Transform on) => Hit(a, b, false, out at, out normal, out on);

        // The lines of the hull, between ShipModel.Outline's points: across the wings, nose to tail, round the edge, and over the fins.
        static readonly int[] Lines = { 2, 3, 0, 1, 0, 2, 0, 3, 1, 2, 1, 3, 4, 5, 1, 4, 1, 5 };
        static readonly Vector3[] hullAt = new Vector3[6];

        /// <summary>
        /// Is the ship in something solid (RSG-T212)? The whole of it as it is drawn, wing tips, nose, tail and fins, however it is
        /// banked or rolled, against every surface near it. The scenery comes on past a ship that keeps its depth, so its nose and
        /// wing tips reach on by what one frame brings.
        /// </summary>
        public static bool Touches(ShipModel ship, float dt)
        {
            Touched = null;
            ship.Outline(hullAt);
            Transform on = null;
            bool hit = false;
            for (int i = 0; i < Lines.Length && !hit; i += 2) hit = Hit(hullAt[Lines[i]], hullAt[Lines[i + 1]], true, out _, out _, out on);
            // A boss flies with the ship, not at it like the scenery, so this reach is not for it: a stutter would stretch it right across
            // the gap between them (RSG-T264). Nor does a stutter make the scenery reach further than it is drawn a few frames on.
            Vector3 comes = Vector3.forward * (Fixture.WorldPace * Mathf.Min(dt, MostAhead));
            for (int i = 0; i < 4 && !hit; i++) if (i != 1) hit = Hit(hullAt[i], hullAt[i] + comes, true, true, null, out _, out _, out on, false);
            if (!hit) return false;
            Hazard h = on.GetComponentInParent<Hazard>();
            Touched = $"{(h != null ? h.GetType().Name + "/" : "")}{(on.parent != null ? on.parent.name + "/" : "")}{on.name}";
            if (SelfTest.Active && (on.name != said || Time.time > saidUntil)) Debug.Log("[StarGyre] touches " + Touched);
            said = on.name;
            saidUntil = Time.time + 0.4f;
            return true;
        }
        /// <summary>What the ship was in at the last look, or null.</summary>
        public static string Touched { get; private set; }
        static string said;
        static float saidUntil;

        /// <summary>The same for a shot nothing else answers for (RSG-T185): an enemy's or a missile. A wall is solid to it
        /// inside the ring too; self is what is flying, which does not stop at its own skin.</summary>
        public static bool Stops(Vector3 a, Vector3 b, Transform self, out Vector3 at, out Vector3 normal, out Transform on) => Hit(a, b, false, true, self, out at, out normal, out on);

        /// <summary>Sparks and a burn where such a shot ended on the scenery.</summary>
        public static void Struck(Vector3 at, Vector3 normal, Transform on, Color sparks, float size)
        {
            Effects.I.Sparks(at + normal * 0.2f, sparks, 3);
            Scorch(at, normal, on, size);
        }

        static bool Hit(Vector3 a, Vector3 b, bool hull, out Vector3 at, out Vector3 normal, out Transform on) => Hit(a, b, hull, hull, null, out at, out normal, out on);

        static bool Hit(Vector3 a, Vector3 b, bool hull, bool walls, Transform self, out Vector3 at, out Vector3 normal, out Transform on, bool bosses = true)
        {
            at = normal = Vector3.zero;
            on = null;
            if (Time.frameCount - builtAt >= RebuildEvery || Time.frameCount < builtAt) Rebuild();
            float best = 2f;
            Vector3 mid = (a + b) * 0.5f, half = (b - a) * 0.5f;
            half = new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z));
            Railscape rail = Railscape.I;
            foreach (Near n in near)
            {
                if (n.Body.T == null || (n.Body.HullOnly && !hull) || (n.Body.Of != null && !(bosses && n.Body.Of.SolidBody))) continue;
                Vector3 p = a, q = b;
                if (n.Body.Bent) { p -= rail.Bend(a.z); q -= rail.Bend(b.z); }      // the shader moves it aside; move the shot back instead
                Vector3 d = n.B.center - (n.Body.Bent ? (p + q) * 0.5f : mid), e = n.B.extents + half;
                if (Mathf.Abs(d.x) > e.x || Mathf.Abs(d.y) > e.y || Mathf.Abs(d.z) > e.z) continue;
                if (!n.Body.R.enabled || !n.Body.T.gameObject.activeInHierarchy) continue;     // put away since the list was made
                Transform t = n.Body.T;
                if (self != null && t.IsChildOf(self)) continue;
                Vector3 lp = t.InverseTransformPoint(p), lq = t.InverseTransformPoint(q);
                float k = best;
                if (!Cast(n.Body.S, lp, lq - lp, hull ? 0.8f : 0.62f, ref k, out Vector3 face)) continue;
                Vector3 there = Vector3.Lerp(a, b, k);
                if (!walls && n.Body.Wall != null && ((Vector2)n.Body.Wall.InverseTransformPoint(there)).sqrMagnitude < Works.Rim * Works.Rim) continue;
                best = k;
                at = there;
                normal = t.localToWorldMatrix.inverse.transpose.MultiplyVector(face).normalized;
                on = t;
            }
            if (on == null) return false;
            if (Vector3.Dot(normal, b - a) > 0f) normal = -normal;
            return true;
        }

        /// <summary>The first of a boss's own surfaces on the way from a to b (RSG-T333).</summary>
        internal static bool Skin(Boss boss, Vector3 a, Vector3 b, out Vector3 at, out Vector3 normal, out Transform on)
        {
            at = normal = Vector3.zero;
            on = null;
            float best = 1f;
            Vector3 mid = (a + b) * 0.5f, half = (b - a) * 0.5f;
            half = new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z));
            foreach (Body n in bodies)
            {
                if (n.Of != boss || n.R == null || !n.R.enabled || !n.R.gameObject.activeInHierarchy) continue;
                Bounds box = n.R.bounds;
                Vector3 d = box.center - mid, e = box.extents + half;
                if (Mathf.Abs(d.x) > e.x || Mathf.Abs(d.y) > e.y || Mathf.Abs(d.z) > e.z) continue;
                Vector3 p = n.T.InverseTransformPoint(a), q = n.T.InverseTransformPoint(b);
                if (!Cast(n.S, p, q - p, 0.8f, ref best, out Vector3 face)) continue;
                normal = n.T.localToWorldMatrix.inverse.transpose.MultiplyVector(face).normalized;
                on = n.T;
            }
            if (on == null) return false;
            at = Vector3.Lerp(a, b, best);
            if (Vector3.Dot(normal, b - a) > 0f) normal = -normal;
            return true;
        }

        /// <summary>
        /// Does the scenery stand between a place and the light (RSG-T323)? way points to the light. Only faces turned to it count, as only
        /// they throw a shadow: a tube drawn from the inside alone does not.
        /// </summary>
        internal static bool Shades(Vector3 from, Vector3 way, float far)
        {
            Railscape rail = Railscape.I;
            if (rail == null) return false;
            Vector3 a = from + way * far, mid = (a + from) * 0.5f, half = (a - from) * 0.5f;
            half = new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z));
            foreach (Body b in bodies)
            {
                if (b.R == null || b.Wall != null || b.Of != null || !b.R.enabled || !b.R.gameObject.activeInHierarchy) continue;
                Vector3 p = a, q = from;
                if (b.Bent) { p -= rail.Bend(p.z); q -= rail.Bend(q.z); }
                Bounds box = b.R.bounds;
                Vector3 d = box.center - (b.Bent ? (p + q) * 0.5f : mid), e = box.extents + half;
                if (Mathf.Abs(d.x) > e.x || Mathf.Abs(d.y) > e.y || Mathf.Abs(d.z) > e.z) continue;
                Vector3 lp = b.T.InverseTransformPoint(p), lq = b.T.InverseTransformPoint(q);
                float k = 1f;
                if (Cast(b.S, lp, lq - lp, 0.8f, ref k, out Vector3 face) && Vector3.Dot(b.T.localToWorldMatrix.inverse.transpose.MultiplyVector(face), way) > 0f) return true;
            }
            return false;
        }

        static bool Cast(Shape s, Vector3 o, Vector3 d, float boxed, ref float best, out Vector3 face, List<int> only = null)
        {
            face = Vector3.zero;
            bool any = false;
            if (s.Box)
            {
                // A ship whose mesh can't be read: a box a little inside its outline.
                Bounds b = s.Mesh.bounds;
                b.extents *= boxed;
                if (Slab(b, o, d, out float k, out Vector3 n) && k < best) { best = k; face = n; any = true; }
                return any;
            }
            int many = only != null ? only.Count : s.Chunks.Length;
            for (int e = 0; e < many; e++)
            {
                int c = only != null ? only[e] : e;
                if (!Slab(s.Chunks[c], o, d, out _, out _)) continue;
                int from = c * PerChunk * 3, to = Mathf.Min(from + PerChunk * 3, s.T.Length);
                for (int i = from; i < to; i += 3)
                {
                    Vector3 v = s.V[s.T[i]], e1 = s.V[s.T[i + 1]] - v, e2 = s.V[s.T[i + 2]] - v;
                    Vector3 h = Vector3.Cross(d, e2);
                    float det = Vector3.Dot(e1, h);
                    if (det > -1e-9f && det < 1e-9f) continue;
                    float inv = 1f / det;
                    Vector3 w = o - v;
                    float u = Vector3.Dot(w, h) * inv;
                    if (u < 0f || u > 1f) continue;
                    Vector3 q = Vector3.Cross(w, e1);
                    float r = Vector3.Dot(d, q) * inv;
                    if (r < 0f || u + r > 1f) continue;
                    float k = Vector3.Dot(e2, q) * inv;
                    if (k < 0f || k > 1f || k >= best) continue;
                    best = k;
                    face = Vector3.Cross(e1, e2);
                    any = true;
                }
            }
            return any;
        }

        /// <summary>
        /// Every piece of the boss that cuts through a piece of the scenery just now (RSG-T329): the edges of each against the faces of the
        /// other. Told with both, how much of a space the places they cross take up, and one of them.
        /// </summary>
        internal static void Meet(Boss boss, System.Action<Transform, Transform, float, Vector3> tell)
        {
            Railscape rail = Railscape.I;
            if (rail == null || boss == null) return;
            var mine = new List<Body>();
            var theirs = new List<Body>();
            var was = new List<Body>(bodies);
            bodies.Clear(); List(boss, null, true, boss); mine.AddRange(bodies);
            bodies.Clear(); List(rail, null); theirs.AddRange(bodies);
            bodies.Clear(); bodies.AddRange(was);
            // Where every patch of either lies, once for each look; of the scenery only what comes near the boss at all.
            if (mine.Count == 0) return;
            Bounds whole = Lies(mine[0], rail);
            foreach (Body a in mine) whole.Encapsulate(Lies(a, rail));
            var parts = new List<(Body Of, Bounds Box, List<Patch> On)>();
            var places = new List<(Body Of, Bounds Box, List<Patch> On)>();
            foreach (Body a in mine) { List<Patch> on = Patches(a, whole, rail, out Bounds box); if (on == null || on.Count > 0) parts.Add((a, box, on)); }
            foreach (Body b in theirs)
            {
                if (!b.R.gameObject.activeInHierarchy) continue;
                Bounds lies = Lies(b, rail);
                if (!whole.Intersects(lies)) continue;
                KeepUp(b.S);
                List<Patch> on = Patches(b, whole, rail, out Bounds box);
                if (on == null || on.Count > 0) places.Add((b, box, on));
            }
            foreach (var a in parts)
                foreach (var b in places)
                {
                    if (!a.Box.Intersects(b.Box)) continue;
                    bool any = false;
                    Bounds cut = default;
                    Edges(a.Of, a.On, a.Box, b.Of, b.On, b.Box, rail, ref any, ref cut);
                    Edges(b.Of, b.On, b.Box, a.Of, a.On, a.Box, rail, ref any, ref cut);
                    if (any) tell(a.Of.T, b.Of.T, cut.size.magnitude, cut.center);
                }
        }

        /// <summary>A run of a body's faces: which, where its middle is in the world, and how far it reaches from there.</summary>
        struct Patch { public int C; public Vector3 At; public float Big; }

        /// <summary>The box a body lies in as it is drawn, on the bending rail or off it.</summary>
        static Bounds Lies(Body b, Railscape rail)
        {
            Bounds k = b.R.bounds;
            if (!b.Bent) return k;
            // The bend is worst at one end or the other, or at the ship, where there is none.
            Vector3 p = rail.Bend(k.min.z), q = rail.Bend(k.max.z), lo = Vector3.Min(Vector3.Min(p, q), Vector3.zero), hi = Vector3.Max(Vector3.Max(p, q), Vector3.zero);
            k.SetMinMax(k.min + lo, k.max + hi);
            return k;
        }

        /// <summary>The patches of a body that come near a box, and the box they fill; none to list for what is only known by its outline.</summary>
        static List<Patch> Patches(Body b, Bounds near, Railscape rail, out Bounds box)
        {
            box = Lies(b, rail);
            if (b.S.Box) return null;
            var on = new List<Patch>();
            Matrix4x4 m = b.T.localToWorldMatrix;
            for (int c = 0; c < b.S.Chunks.Length; c++)
            {
                Bounds k = b.S.Chunks[c];
                Vector3 w = m.MultiplyPoint3x4(k.center), x = k.extents;
                if (b.Bent) w += rail.Bend(w.z);
                float big = (m.GetColumn(0) * x.x).magnitude + (m.GetColumn(1) * x.y).magnitude + (m.GetColumn(2) * x.z).magnitude + 0.05f;
                if (near.SqrDistance(w) > big * big) continue;
                var own = new Bounds(w, Vector3.one * (2f * big));
                if (on.Count == 0) box = own; else box.Encapsulate(own);
                on.Add(new Patch { C = c, At = w, Big = big });
            }
            return on;
        }

        static readonly List<int> beside = new List<int>();

        static void Edges(Body from, List<Patch> of, Bounds here, Body onto, List<Patch> others, Bounds there, Railscape rail, ref bool any, ref Bounds cut)
        {
            if (of == null) return;
            List<int> only = null;
            if (others != null)
            {
                only = beside;
                only.Clear();
                foreach (Patch p in others) if (here.SqrDistance(p.At) <= p.Big * p.Big) only.Add(p.C);
                if (only.Count == 0) return;
            }
            Transform o = onto.T;
            int skip = Mathf.Max(1, from.S.T.Length / 3 / 6000);
            foreach (Patch patch in of)
            {
                if (there.SqrDistance(patch.At) > patch.Big * patch.Big) continue;
                int start = patch.C * PerChunk * 3, to = Mathf.Min(start + PerChunk * 3, from.S.T.Length);
                for (int i = start; i < to; i += 3 * skip)
                {
                    Vector3 p0 = Across(from, onto, rail, from.S.V[from.S.T[i]]), p1 = Across(from, onto, rail, from.S.V[from.S.T[i + 1]]), p2 = Across(from, onto, rail, from.S.V[from.S.T[i + 2]]);
                    if ((p0 - p1).sqrMagnitude < 1e-10f && (p0 - p2).sqrMagnitude < 1e-10f) continue;
                    for (int j = 0; j < 2; j++)
                    {
                        Vector3 a = j == 0 ? p0 : p1, b = j == 0 ? p1 : p2;
                        float t = 1f;
                        if (!Cast(onto.S, a, b - a, 0.62f, ref t, out _, only)) continue;
                        Vector3 w = o.TransformPoint(Vector3.Lerp(a, b, t));
                        if (onto.Bent) w += rail.Bend(w.z);
                        if (!any) { cut = new Bounds(w, Vector3.zero); any = true; } else cut.Encapsulate(w);
                    }
                }
            }
        }

        /// <summary>A point of one body in the other's own space, as both are drawn.</summary>
        static Vector3 Across(Body from, Body onto, Railscape rail, Vector3 v)
        {
            Vector3 w = from.T.TransformPoint(v);
            if (from.Bent) w += rail.Bend(w.z);
            if (onto.Bent) w -= rail.Bend(w.z);
            return onto.T.InverseTransformPoint(w);
        }

        static bool Slab(Bounds b, Vector3 o, Vector3 d, out float enter, out Vector3 normal)
        {
            enter = 0f;
            normal = -d;
            float exit = 1f;
            Vector3 lo = b.min, hi = b.max;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-9f) { if (o[i] < lo[i] - 1e-4f || o[i] > hi[i] + 1e-4f) return false; continue; }
                float p = (lo[i] - o[i]) / d[i], q = (hi[i] - o[i]) / d[i];
                if (p > q) { float s = p; p = q; q = s; }
                if (p > enter) { enter = p; normal = Vector3.zero; normal[i] = -Mathf.Sign(d[i]); }
                if (q < exit) exit = q;
                if (enter > exit + 1e-5f) return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- burns

        const int Burns = 56;
        const float BurnTime = 5f, EmberTime = 0.9f;
        sealed class Burn { public Transform Soot, Ember, On; public MeshRenderer SootR, EmberR; public Vector3 At, Way, Last; public float Age, Size; public bool Bent; }
        readonly Burn[] burns = new Burn[Burns];
        int next;
        static MaterialPropertyBlock block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            me = this;
            block = new MaterialPropertyBlock();
            Material soot = Look.Particle(1f), ember = Look.Halo(new Color(1f, 0.42f, 0.12f), 2.2f);
            soot.SetFloat("_Blend", 0f);
            soot.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            soot.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            soot.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 40;      // on the surface, under every fog and fire
            for (int i = 0; i < Burns; i++)
            {
                var b = burns[i] = new Burn { Age = BurnTime };
                b.Soot = MeshKit.Make("Burn", Look.HaloCard, soot, transform).transform;
                b.Ember = MeshKit.Child(b.Soot, "Ember", Look.HaloCard, ember, new Vector3(0f, 0f, -0.02f), Vector3.zero, 0.62f).transform;
                b.SootR = b.Soot.GetComponent<MeshRenderer>();
                b.EmberR = b.Ember.GetComponent<MeshRenderer>();
                b.Soot.gameObject.SetActive(false);
            }
        }

        /// <summary>A burn where something hot struck the scenery: it glows, cools to soot and stays on that surface.</summary>
        public static void Scorch(Vector3 at, Vector3 normal, Transform on, float size)
        {
            if (me == null || on == null) return;
            MeshFilter f = on.GetComponent<MeshFilter>();
            if (f != null && f.sharedMesh != null && shapes.TryGetValue(f.sharedMesh, out Shape s) && s.Moving) { Water.Disturb(at, 0.8f + 0.5f * size, 0.35f * size); return; }      // nothing stays on water; it splashes (RSG-T303)
            Burn b = me.burns[me.next = (me.next + 1) % Burns];
            Railscape rail = Railscape.I;
            var r = on.GetComponent<MeshRenderer>();
            Material m = r != null ? r.sharedMaterial : null;
            b.Bent = m != null && m.HasProperty(BentId) && m.GetFloat(BentId) > 0.5f;
            b.On = on;
            b.At = on.InverseTransformPoint(at - (b.Bent ? rail.Bend(at.z) : Vector3.zero));
            b.Way = on.InverseTransformDirection(normal);
            b.Last = at;
            b.Age = 0f;
            b.Size = size * Random.Range(0.8f, 1.25f);
            b.Soot.gameObject.SetActive(true);
            b.Ember.gameObject.SetActive(true);
            b.Soot.localScale = Vector3.one * b.Size;
            me.Lay(b);
        }

        void Lay(Burn b)
        {
            Vector3 p = b.On.TransformPoint(b.At), n = b.On.TransformDirection(b.Way);
            if (b.Bent) p += Railscape.I.Bend(p.z);
            if (p.z < Tunnel.CameraZ || (p - b.Last).sqrMagnitude > 400f || !b.On.gameObject.activeInHierarchy) { Drop(b); return; }   // passed, or gone round to the far end
            b.Last = p;
            b.Soot.SetPositionAndRotation(p + n * 0.06f, Quaternion.LookRotation(-n, Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up));
            float fade = Mathf.Clamp01((BurnTime - b.Age) / 1.2f);
            block.SetColor(BaseColor, new Color(0.012f, 0.01f, 0.01f, 0.9f * fade));
            b.SootR.SetPropertyBlock(block);
            float hot = Mathf.Clamp01(1f - b.Age / EmberTime);
            if (hot <= 0f) { if (b.Ember.gameObject.activeSelf) b.Ember.gameObject.SetActive(false); return; }
            block.SetColor(BaseColor, new Color(2.6f * hot, 1.15f * hot * hot, 0.35f * hot * hot * hot, 1f));
            b.EmberR.SetPropertyBlock(block);
        }

        static void Drop(Burn b) { b.On = null; b.Age = BurnTime; b.Soot.gameObject.SetActive(false); }

        void LateUpdate()
        {
            foreach (Burn b in burns)
            {
                if (b.Age >= BurnTime) continue;
                b.Age += Time.deltaTime;
                if (b.On == null || b.Age >= BurnTime) Drop(b);
                else Lay(b);
            }
        }
    }
}
