using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Where there is something to stand on (RSG-T310). It feels for the place's own drawn surfaces, out by the far haze, so that a prop
    /// stands on the very floor, wall or roof you see and rides with it. All of it is reckoned "flat": along the rail as if it ran
    /// straight, with the ring round x 0, y 0, which is how things will lie when they pass the ship.
    /// </summary>
    sealed class PropsGround
    {
        const int PerChunk = 24, MostTris = 1400;
        const float Bucket = 8f;

        /// <summary>One drawn mesh of the place.</summary>
        public sealed class Source
        {
            public MeshRenderer R;
            public Mesh Mesh;
            public Transform T;
            public Scenic.Item It;          // null for what runs the length of the rail
            public int Long = -1;           // which of the Winding's long pieces
            public bool Land;               // the ground outside the course, bent by its shader
            public bool Holds;              // dry, still and cool enough to put a thing on
            public float Drift;
            internal float Reach;
            /// <summary>This part goes its own way within its piece; and if so, whether what stands on it would stay upright (RSG-T346).</summary>
            public bool Moves, Upright = true;
            internal Vector3 Was, WasIn;
            internal Quaternion Turned, TurnedIn, Way;
            internal Vector3[] V;
            internal int[] Tris;
            internal Bounds[] Chunks;
            internal int[] First, Listed;   // a long piece's triangles by how far along they are
            internal float From;
        }

        struct Near { public Source S; public Matrix4x4 In, Out; public bool Still; public float Off, Lo, Hi; }
        struct Tri { public Vector3 A, E, F, Mid; public float Size; public Source S; }

        readonly List<Source> all = new List<Source>();
        readonly List<Near> near = new List<Near>();
        readonly Tri[] soup = new Tri[MostTris];
        readonly int[] few = new int[MostTris];
        readonly Dictionary<Mesh, Source> learnt = new Dictionary<Mesh, Source>();
        readonly List<MeshRenderer> found = new List<MeshRenderer>();
        int tris, fews, next;
        Railscape rail;
        Scenic scenic;
        Winding winding;

        public bool Any => all.Count > 0;

        // ---------------------------------------------------------------- what there is

        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Base = Shader.PropertyToID("_BaseColor"), Pattern = Shader.PropertyToID("_Pattern");
        static readonly string[] Wet = { "water", "sea", "river", "pool", "lava", "brine", "flood", "oil", "swell", "metal", "melt", "ocean", "falls", "tide", "spill", "acid", "coolant", "slag" };

        static bool Dry(string name)
        {
            foreach (string w in Wet) if (name.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0) return false;
            return true;
        }

        static bool Firm(Material m)
        {
            if (!Solid.IsSolid(m)) return false;
            if (m.HasProperty(Emission) && m.GetColor(Emission).maxColorComponent > 0.4f) return false;        // it glows with heat
            if (m.HasProperty(Pattern)) { Texture t = m.GetTexture(Pattern); if (t != null && t.name == "molten") return false; }
            return true;
        }

        /// <summary>The colour of what it stands on.</summary>
        public static Color ColourOf(Source s)
        {
            Material m = s.R != null ? s.R.sharedMaterial : null;
            Color c = m != null && m.HasProperty(Base) ? m.GetColor(Base) : Color.gray;
            if (m != null && !m.HasProperty(Pattern)) c *= 0.8f;       // skins come out brighter than plain colours
            c.a = 1f;
            return c;
        }

        /// <summary>Take note of all there is in the place now shown.</summary>
        public void List(Railscape on, Scenic view)
        {
            rail = on;
            scenic = view;
            winding = view as Winding;
            all.Clear();
            learnt.Clear();
            near.Clear();
            tris = next = 0;
            if (view == null || !on.Active) return;
            if (winding != null)
                for (int i = 0; i < winding.LongPieces; i++)
                {
                    GameObject g = winding.LongPiece(i, out Vector3[] rest, out Mesh mesh, out _, out float drift, out _, out _);
                    var r = g.GetComponent<MeshRenderer>();
                    all.Add(new Source { R = r, T = g.transform, Mesh = mesh, V = rest, Long = i, Drift = drift, Holds = Firm(r.sharedMaterial) && Dry(g.name) && Dry(mesh.name) });
                }
            foreach (Scenic.Item it in view.Streamed)
            {
                if (it.T == null) continue;
                it.T.GetComponentsInChildren(true, found);
                bool rides = Mathf.Abs(it.Mul - 1f) < 0.001f && it.Spin == Vector3.zero;
                foreach (MeshRenderer r in found)
                {
                    Material m = r.sharedMaterial;
                    if (m == null || m.renderQueue >= 2500 || Solid.IsBent(m)) continue;
                    var f = r.GetComponent<MeshFilter>();
                    Mesh mesh = f != null ? f.sharedMesh : null;
                    if (mesh == null || !mesh.isReadable || mesh.GetTopology(0) != MeshTopology.Triangles) continue;
                    Transform t = r.transform;
                    Vector3 s = t.lossyScale;
                    float big = Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
                    Bounds b = mesh.bounds;
                    if (b.extents.magnitude * big < 0.5f) continue;     // bolts and lamps: too small to be in the way
                    all.Add(new Source
                    {
                        R = r, T = t, Mesh = mesh, It = it, Holds = rides && Firm(m) && Dry(t.name),
                        Reach = Vector3.Distance(t.TransformPoint(b.center), it.T.position) + b.extents.magnitude * big + 0.5f,
                        Was = it.Pos, WasIn = it.T.InverseTransformPoint(t.position), Turned = it.T.localRotation, TurnedIn = Quaternion.Inverse(it.T.rotation) * t.rotation, Way = Way(it.Pos.z)
                    });
                }
            }
            // The land outside the course.
            Transform round = on.transform.Find("Surrounds");
            if (round != null)
            {
                round.GetComponentsInChildren(false, found);
                foreach (MeshRenderer r in found)
                {
                    var f = r.GetComponent<MeshFilter>();
                    if (f != null && f.sharedMesh != null && f.sharedMesh.isReadable && Solid.IsBent(r.sharedMaterial))
                        all.Add(new Source { R = r, T = r.transform, Mesh = f.sharedMesh, Land = true, Holds = Firm(r.sharedMaterial) });
                }
            }
        }

        Quaternion Way(float z)
        {
            z = Mathf.Min(z, 190f);
            return Quaternion.LookRotation(rail.Bend(z + 3f) - rail.Bend(z - 3f) + new Vector3(0f, 0f, 6f));
        }

        /// <summary>How far one turn is from another, in radians; Quaternion.Angle calls small ones nothing.</summary>
        static float Apart(Quaternion a, Quaternion b)
        {
            float k = Quaternion.Dot(a, b) < 0f ? -1f : 1f, x = a.x - k * b.x, y = a.y - k * b.y, z = a.z - k * b.z, w = a.w - k * b.w;
            return 2f * Mathf.Sqrt(x * x + y * y + z * z + w * w);
        }

        /// <summary>Make ready one mesh that has not been yet; false when all of them are.</summary>
        public bool Prepare()
        {
            for (; next < all.Count; next++) if (!Known(all[next]) && InReach(all[next])) { Learn(all[next++]); return true; }
            return false;
        }

        static bool InReach(Source s) => s.It == null || Mathf.Sqrt(s.It.Pos.x * s.It.Pos.x + s.It.Pos.y * s.It.Pos.y) < s.Reach + 60f;
        static bool Known(Source s) => s.Long >= 0 ? s.First != null : s.Chunks != null;

        void Learn(Source s)
        {
            if (Known(s) || s.Mesh == null) return;
            if (s.Long < 0) { if (learnt.TryGetValue(s.Mesh, out Source o)) { s.V = o.V; s.Tris = o.Tris; s.Chunks = o.Chunks; return; } learnt[s.Mesh] = s; }
            s.Tris = s.Mesh.triangles;
            int n = s.Tris.Length / 3;
            if (s.Long >= 0)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (Vector3 v in s.V) { if (v.z < lo) lo = v.z; if (v.z > hi) hi = v.z; }
                s.From = lo;
                int m = Mathf.Max(1, Mathf.CeilToInt((hi - lo) / Bucket) + 1);
                s.First = new int[m + 1];
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < n; i++)
                    {
                        float a = s.V[s.Tris[i * 3]].z, b = s.V[s.Tris[i * 3 + 1]].z, c = s.V[s.Tris[i * 3 + 2]].z;
                        int from = (int)((Mathf.Min(a, Mathf.Min(b, c)) - lo) / Bucket), to = (int)((Mathf.Max(a, Mathf.Max(b, c)) - lo) / Bucket);
                        for (int k = from; k <= to; k++) if (pass == 0) s.First[k + 1]++; else s.Listed[s.First[k]++] = i;
                    }
                    if (pass == 0) { for (int k = 0; k < m; k++) s.First[k + 1] += s.First[k]; s.Listed = new int[s.First[m]]; }
                    else { for (int k = m; k > 0; k--) s.First[k] = s.First[k - 1]; s.First[0] = 0; }
                }
                return;
            }
            s.V = s.Mesh.vertices;
            s.Chunks = new Bounds[(n + PerChunk - 1) / PerChunk];
            for (int c = 0; c < s.Chunks.Length; c++)
            {
                int from = c * PerChunk * 3, to = Mathf.Min(from + PerChunk * 3, s.Tris.Length);
                Vector3 lo = s.V[s.Tris[from]], hi = lo;
                for (int i = from + 1; i < to; i++) { Vector3 v = s.V[s.Tris[i]]; lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
                s.Chunks[c].SetMinMax(lo, hi);
            }
        }

        // ---------------------------------------------------------------- feeling about

        /// <summary>Find what stands about depth z. False while a mesh there still had to be made ready: ask again next frame.</summary>
        public bool Come(float z, float reach, bool patient)
        {
            near.Clear();
            bool ready = true;
            foreach (Source s in all)
            {
                if (s.It != null && (Mathf.Abs(s.It.Pos.z - z) > s.Reach + reach || Mathf.Sqrt(s.It.Pos.x * s.It.Pos.x + s.It.Pos.y * s.It.Pos.y) > s.Reach + 60f)) continue;
                if (s.R == null || s.T == null) continue;
                bool wetLong = s.Long >= 0 && !s.Holds;        // moving water may be drawn by something else in its place, and is still there
                if ((!s.R.enabled && !wetLong) || !s.T.gameObject.activeInHierarchy) continue;
                var n = new Near { S = s, Still = s.Holds, Lo = float.MinValue, Hi = float.MaxValue };
                if (s.Land)
                {
                    float at = s.T.localPosition.z;
                    if (at > z + reach || at + 48f < z - reach) continue;
                    n.In = s.T.localToWorldMatrix;
                }
                else if (s.Long >= 0) winding.LongPiece(s.Long, out _, out _, out n.Off, out _, out n.Lo, out n.Hi);
                else if (!Place(s, ref n)) continue;
                if (!Known(s))
                {
                    if (patient && !ready) continue;
                    Learn(s);
                    ready = !patient;
                }
                if (s.Long < 0) n.Out = n.In.inverse;
                near.Add(n);
            }
            return ready;
        }

        /// <summary>How a streaming piece will lie when it passes. Some turn with the rail, some only slide, and which can be told by how
        /// it has moved since it was first seen; what moved some other way is driven, and nothing is put on it.</summary>
        bool Place(Source s, ref Near n)
        {
            Transform t = s.It.T;
            Quaternion now = t.localRotation, way = Way(s.It.Pos.z);
            float slid = Apart(now, s.Turned), led = Apart(Quaternion.Inverse(way) * now, Quaternion.Inverse(s.Way) * s.Turned);
            bool aimed = led < slid;
            float dx = s.It.Pos.x - s.Was.x, dy = s.It.Pos.y - s.Was.y;
            if (Mathf.Min(led, slid) > 0.015f || dx * dx + dy * dy > 0.02f) n.Still = false;
            if (s.T != t)
            {
                // Measured from the piece itself, for what turns it may be any joint between.
                Quaternion lies = Quaternion.Inverse(t.rotation) * s.T.rotation;
                if (Apart(lies, s.TurnedIn) > 0.002f)
                {
                    Quaternion d = lies * Quaternion.Inverse(s.TurnedIn);
                    s.Moves = true;
                    if (Mathf.Abs((t.localRotation * new Vector3(d.x, d.y, d.z).normalized).y) < 0.97f) s.Upright = false;
                }
                if ((t.InverseTransformPoint(s.T.position) - s.WasIn).sqrMagnitude > 0.0004f) { s.Moves = true; s.Upright = false; }
                if (!s.Upright) n.Still = false;
            }
            n.In = Matrix4x4.Translate(s.It.Pos) * Matrix4x4.Rotate(aimed ? Quaternion.Inverse(way) : Quaternion.identity) * Matrix4x4.Translate(-t.position) * s.T.localToWorldMatrix;
            return true;
        }

        /// <summary>From the flat reckoning to the very part's own, so that a thing stays where it was set on it, wherever that goes and however it turns.</summary>
        public Matrix4x4 Onto(Source s)
        {
            foreach (Near n in near) if (n.S == s) return n.Out;
            return Matrix4x4.identity;
        }

        /// <summary>The first thing seen from a point, looking a way: any surface at all.</summary>
        public bool Look(Vector3 o, Vector3 d, float far, out Vector3 at, out Vector3 normal, out Source on, out bool holds)
        {
            float best = far;
            at = normal = Vector3.zero;
            on = null;
            holds = false;
            foreach (Near n in near)
            {
                Source s = n.S;
                if (s.Long >= 0)
                {
                    if (o.z < n.Lo || o.z > n.Hi) continue;
                    var a = new Vector3(o.x, o.y, o.z + n.Off);
                    int k = (int)((a.z - s.From) / Bucket);
                    if (k < 0 || k + 1 >= s.First.Length) continue;
                    for (int i = s.First[k]; i < s.First[k + 1]; i++)
                    {
                        int t = s.Listed[i] * 3;
                        Vector3 v = s.V[s.Tris[t]];
                        if (Meets(a, d, v, s.V[s.Tris[t + 1]] - v, s.V[s.Tris[t + 2]] - v, ref best, out Vector3 face)) { normal = face; on = s; holds = n.Still; }
                    }
                    continue;
                }
                Vector3 lo = n.Out.MultiplyPoint3x4(o), ld = n.Out.MultiplyVector(d);
                for (int c = 0; c < s.Chunks.Length; c++)
                {
                    if (!Crosses(s.Chunks[c], lo, ld, best)) continue;
                    int from = c * PerChunk * 3, to = Mathf.Min(from + PerChunk * 3, s.Tris.Length);
                    for (int i = from; i < to; i += 3)
                    {
                        Vector3 v = s.V[s.Tris[i]];
                        if (Meets(lo, ld, v, s.V[s.Tris[i + 1]] - v, s.V[s.Tris[i + 2]] - v, ref best, out Vector3 face)) { normal = n.Out.transpose.MultiplyVector(face); on = s; holds = n.Still; }
                    }
                }
            }
            if (on == null) return false;
            at = o + d * best;
            normal = normal.normalized;
            if (Vector3.Dot(normal, d) > 0f) normal = -normal;
            return true;
        }

        static bool Crosses(Bounds b, Vector3 o, Vector3 d, float far)
        {
            Vector3 lo = b.min, hi = b.max;
            float enter = 0f, exit = far;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-9f) { if (o[i] < lo[i] - 1e-4f || o[i] > hi[i] + 1e-4f) return false; continue; }
                float p = (lo[i] - o[i]) / d[i], q = (hi[i] - o[i]) / d[i];
                if (p > q) { float s = p; p = q; q = s; }
                if (p > enter) enter = p;
                if (q < exit) exit = q;
                if (enter > exit + 1e-4f) return false;
            }
            return true;
        }

        static bool Meets(Vector3 o, Vector3 d, Vector3 v, Vector3 e, Vector3 f, ref float best, out Vector3 face)
        {
            face = default;
            float hx = d.y * f.z - d.z * f.y, hy = d.z * f.x - d.x * f.z, hz = d.x * f.y - d.y * f.x, det = e.x * hx + e.y * hy + e.z * hz;
            if (det > -1e-9f && det < 1e-9f) return false;
            float inv = 1f / det, wx = o.x - v.x, wy = o.y - v.y, wz = o.z - v.z, u = (wx * hx + wy * hy + wz * hz) * inv;
            if (u < 0f || u > 1f) return false;
            float qx = wy * e.z - wz * e.y, qy = wz * e.x - wx * e.z, qz = wx * e.y - wy * e.x, r = (d.x * qx + d.y * qy + d.z * qz) * inv;
            if (r < 0f || u + r > 1f) return false;
            float k = (f.x * qx + f.y * qy + f.z * qz) * inv;
            if (k < 0f || k >= best) return false;
            best = k;
            face = Vector3.Cross(e, f);
            return true;
        }

        /// <summary>Gather every face within reach of a spot, for the many small questions that come next.</summary>
        public void Gather(Vector3 mid, float reach)
        {
            tris = 0;
            foreach (Near n in near)
            {
                Source s = n.S;
                if (s.Long >= 0)
                {
                    int from = Mathf.Max(0, (int)((mid.z - reach + n.Off - s.From) / Bucket)), to = Mathf.Min(s.First.Length - 2, (int)((mid.z + reach + n.Off - s.From) / Bucket));
                    for (int k = from; k <= to; k++)
                        for (int i = s.First[k]; i < s.First[k + 1]; i++)
                        {
                            int t = s.Listed[i] * 3;
                            Vector3 a = s.V[s.Tris[t]], b = s.V[s.Tris[t + 1]], c = s.V[s.Tris[t + 2]];
                            a.z -= n.Off; b.z -= n.Off; c.z -= n.Off;
                            float lowest = Mathf.Min(a.z, Mathf.Min(b.z, c.z));
                            if (k > from && lowest + n.Off - s.From < k * Bucket) continue;     // already had from the stretch before
                            if (lowest < n.Lo || Mathf.Max(a.z, Mathf.Max(b.z, c.z)) > n.Hi) continue;
                            Add(a, b, c, mid, reach, n);
                        }
                    continue;
                }
                Vector3 lm = n.Out.MultiplyPoint3x4(mid);
                float shrink = Mathf.Max(n.Out.GetColumn(0).magnitude, Mathf.Max(n.Out.GetColumn(1).magnitude, n.Out.GetColumn(2).magnitude)), far = reach * shrink;
                for (int c = 0; c < s.Chunks.Length; c++)
                {
                    if (s.Chunks[c].SqrDistance(lm) > far * far) continue;
                    int from = c * PerChunk * 3, to = Mathf.Min(from + PerChunk * 3, s.Tris.Length);
                    for (int i = from; i < to; i += 3) Add(n.In.MultiplyPoint3x4(s.V[s.Tris[i]]), n.In.MultiplyPoint3x4(s.V[s.Tris[i + 1]]), n.In.MultiplyPoint3x4(s.V[s.Tris[i + 2]]), mid, reach, n);
                }
            }
        }

        void Add(Vector3 a, Vector3 b, Vector3 c, Vector3 mid, float reach, in Near n)
        {
            if (tris >= MostTris) return;
            Vector3 m = (a + b + c) / 3f;
            float size = Mathf.Sqrt(Mathf.Max((a - m).sqrMagnitude, Mathf.Max((b - m).sqrMagnitude, (c - m).sqrMagnitude)));
            if ((m - mid).sqrMagnitude > (reach + size) * (reach + size)) return;
            soup[tris++] = new Tri { A = a, E = b - a, F = c - a, Mid = m, Size = size, S = n.Still ? n.S : null };
        }

        /// <summary>Of those, only the faces about one prop.</summary>
        public void Narrow(Vector3 mid, float reach)
        {
            fews = 0;
            for (int i = 0; i < tris; i++)
            {
                float dx = soup[i].Mid.x - mid.x, dy = soup[i].Mid.y - mid.y, dz = soup[i].Mid.z - mid.z, r = reach + soup[i].Size;
                if (dx * dx + dy * dy + dz * dz <= r * r) few[fews++] = i;
            }
        }

        /// <summary>The first face met from o; on is null when nothing may stand on it.</summary>
        public bool Feel(Vector3 o, Vector3 d, float far, out float depth, out Vector3 normal, out Source on)
        {
            depth = far;
            normal = Vector3.zero;
            on = null;
            int hit = -1;
            for (int i = 0; i < fews; i++)
            {
                ref Tri t = ref soup[few[i]];
                if (Meets(o, d, t.A, t.E, t.F, ref depth, out Vector3 face)) { hit = few[i]; normal = face; }
            }
            if (hit < 0) return false;
            on = soup[hit].S;
            normal = normal.normalized;
            if (Vector3.Dot(normal, d) > 0f) normal = -normal;
            return true;
        }

        /// <summary>Whether two surfaces go along together, so that one group may stand on both.</summary>
        public static bool Together(Source a, Source b) => a != null && b != null && (a == b || (a.It != null ? a.It == b.It && !a.Moves && !b.Moves : b.It == null && a.Drift == b.Drift));
    }
}
