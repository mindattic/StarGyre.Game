using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The rocks (RSG-T350): real shapes, broken along their faces, generated for this game and cut down by tools/make_rocks.py. Every loose
    /// stone, crag, bit of rubble and block of ice is one of these, of the kind that belongs to the stage and drawn in its skin. Unit rocks: no part more than 1 from the middle.
    /// </summary>
    internal static class Stones
    {
        internal struct Rock { public Vector3[] V; public int[] T; }

        static Rock[][] all;        // by kind, then by weight: 0 the fullest
        static readonly Dictionary<string, List<int>> sorts = new Dictionary<string, List<int>>();
        static readonly HashSet<int> round = new HashSet<int>();        // whole all round already
        static readonly Dictionary<int, Rock> bodies = new Dictionary<int, Rock>();
        static readonly List<int> here = new List<int>();
        static int place = -1;

        /// <summary>A file of shapes written by tools/make_rocks.py.</summary>
        internal static IEnumerable<(string kind, Rock[] shapes)> Shapes(string name)
        {
            var file = Resources.Load<TextAsset>(name);
            if (file == null) { Debug.LogError("[StarGyre] no " + name + ": run tools/make_rocks.py"); yield break; }
            using var r = new System.IO.BinaryReader(new System.IO.MemoryStream(file.bytes));
            int n = r.ReadInt32();
            for (int k = 0; k < n; k++)
            {
                string kind = System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
                var one = new Rock[r.ReadInt32()];
                for (int w = 0; w < one.Length; w++)
                {
                    var v = new Vector3[r.ReadInt32()];
                    var t = new int[r.ReadInt32()];
                    for (int i = 0; i < v.Length; i++) v[i] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 32767f;
                    for (int i = 0; i < t.Length; i++) t[i] = r.ReadUInt16();
                    one[w] = new Rock { V = v, T = t };
                }
                yield return (kind, one);
            }
        }

        static void Read()
        {
            var l = new List<Rock[]>();
            foreach (var (kind, shapes) in Shapes("Rocks/rocks"))
            {
                if (!sorts.TryGetValue(kind, out List<int> of)) sorts[kind] = of = new List<int>();
                if (kind == "asteroid" || kind == "lava") round.Add(l.Count);
                of.Add(l.Count);
                l.Add(shapes);
            }
            all = l.ToArray();
        }

        // What the stone of a stage is like, by the kind of place it is (PropsKind), and by itself where it is something else.
        static string SortsOf(int stage)
        {
            switch (stage)
            {
                case 2: case 8: case 11: case 92: return "canyon slate";
                case 9: return "asteroid ice";
                case 15: case 54: return "ice";
                case 26: return "wet basalt";
                case 36: case 39: case 50: return "basalt canyon";
                case 44: case 46: case 47: case 67: return "basalt lava canyon";
                case 97: return "wet slate";
            }
            switch (stage > 0 ? PropsKind.Of(stage, out _)?.Name : null)
            {
                case "Moon": case "Signal": case "Wreck": return "asteroid canyon";
                case "Mine": case "Cave": case "Crystal": return "slate canyon";
                case "Ice": return "ice";
                case "Basalt": return "basalt canyon";
                case "Ruin": case "Crypt": case "Bones": return "slate canyon";
                case "Drowned": case "Reef": case "Jungle": case "Fungus": return "wet canyon";
                case "Trench": case "City": case "Under": case "Yard": return "ruin slate";
                default: return "asteroid canyon slate";
            }
        }

        /// <summary>From here on, rocks are those of this stage.</summary>
        internal static void For(int stage)
        {
            if (all == null) Read();
            if (stage == place) return;
            place = stage;
            here.Clear();
            foreach (string s in SortsOf(stage).Split(' ')) if (sorts.TryGetValue(s, out List<int> of)) here.AddRange(of);
        }

        /// <summary>A whole rock, round about its middle. weight: 0 to fill the view, 1 a boulder, 2 a small stone. False when there are none.</summary>
        internal static bool Of(int seed, int weight, out Rock rock)
        {
            rock = default;
            if (here.Count == 0) For(0);
            if (here.Count == 0) return false;
            seed &= 0xffff;
            int kind = here[seed % here.Count], bent = seed / here.Count % 3, key = (kind * 3 + bent) * 4 + weight;
            if (!bodies.TryGetValue(key, out rock)) bodies[key] = rock = Whole(all[kind][Mathf.Min(weight, all[kind].Length - 1)], bent, round.Contains(kind));
            return true;
        }

        // They were made to stand on a floor. The same rock again hangs under it, shallower, so there is no cut side to see from any way
        // round; then the whole is bent out of true, a different way each time, and neither half is a likeness of the other.
        static Rock Whole(Rock top, int bent, bool whole)
        {
            int n = top.V.Length, m = 0;
            float low = float.MaxValue;
            foreach (Vector3 p in top.V) low = Mathf.Min(low, p.y);
            var t = new List<int>(top.T.Length * 2);
            for (int i = 0; i < top.T.Length; i += 3)
            {
                int a = top.T[i], b = top.T[i + 1], c = top.T[i + 2];
                if (!whole && Mathf.Max(top.V[a].y, Mathf.Max(top.V[b].y, top.V[c].y)) < low + 0.02f) continue;       // the floor of it
                t.Add(a); t.Add(b); t.Add(c);
                m++;
            }
            if (!whole) for (int i = 0; i < m * 3; i += 3) { t.Add(t[i] + n); t.Add(t[i + 2] + n); t.Add(t[i + 1] + n); }
            var v = new Vector3[whole ? n : n * 2];
            float far = 0f, volume = 0f;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = top.V[i % n];
                p.y = (p.y - low) * (whole ? 1f : i < n ? 0.72f : -0.5f);
                float s = bent * 2.1f + 0.7f;
                p += 0.16f * new Vector3(Mathf.Sin(2.3f * p.y + s), Mathf.Sin(2.6f * p.x + 1.7f * p.z + s * 1.3f), Mathf.Sin(2.1f * p.y + 1.4f * p.x + s * 2f));
                v[i] = p;
            }
            Vector3 lo = v[0], hi = v[0];
            foreach (Vector3 p in v) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            for (int i = 0; i < v.Length; i++) { v[i] -= (lo + hi) * 0.5f; far = Mathf.Max(far, v[i].magnitude); }
            for (int i = 0; i < v.Length; i++) v[i] /= far;
            for (int i = 0; i < t.Count; i += 3) volume += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]]));
            if (volume < 0f) for (int i = 0; i < t.Count; i += 3) { int q = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = q; }
            return new Rock { V = v, T = t.ToArray() };
        }

        /// <summary>One as a mesh of its own, no part of it further than radius (1 + rough) from its middle. fine: 0 small, 1 a boulder, 2 and on big.
        /// The same call as <see cref="MeshKit.Ico"/>, whose jittered balls these took the place of.</summary>
        internal static Mesh Mesh(float radius, int fine, float rough, int seed) => MeshKit.Keep($"stone{place}/{radius}/{fine}/{rough}/{seed}", () =>
        {
            if (!Of(Mix(seed, fine), fine <= 0 ? 2 : fine == 1 ? 1 : 0, out Rock k)) return MeshKit.Ico(radius, Mathf.Min(fine, 2), rough, seed);
            var v = new Vector3[k.V.Length];
            for (int i = 0; i < v.Length; i++) v[i] = k.V[i] * (radius * (1f + rough));
            var m = new Mesh { name = "stone", vertices = v, triangles = k.T };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        });

        internal static int Mix(int a, int b) => (a * 7919 + b * 104729 + 12345) & 0xffff;
        /// <summary>Which rock a thing at this place is: the same one every time.</summary>
        internal static int At(Vector3 p) => Mix(Mathf.RoundToInt(p.x * 13f) + Mathf.RoundToInt(p.y * 29f), Mathf.RoundToInt(p.z * 17f));
    }
}
