using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The things that lie, stand and grow about the places (RSG-T351): crystals, dripstone, girders, wreck, roots, bones, machines, cargo.
    /// Generated for this game (tools/meshy/jobs.json) and cut down by tools/make_rocks.py. Each stands on its own foot at 0, its longest side 1.
    /// </summary>
    internal static class Pieces
    {
        static Dictionary<string, List<Stones.Rock[]>> all;

        static void Read()
        {
            all = new Dictionary<string, List<Stones.Rock[]>>();
            foreach (var (kind, shapes) in Stones.Shapes("Rocks/pieces"))
            {
                if (!all.TryGetValue(kind, out var l)) all[kind] = l = new List<Stones.Rock[]>();
                l.Add(shapes);
            }
        }

        internal static int Count(string kind) { if (all == null) Read(); return all.TryGetValue(kind, out var l) ? l.Count : 0; }

        static bool Get(string kind, int which, int weight, out Stones.Rock r)
        {
            r = default;
            int n = Count(kind);
            if (n == 0) return false;
            Stones.Rock[] s = all[kind][(which % n + n) % n];
            r = s[Mathf.Min(weight, s.Length - 1)];
            return true;
        }

        /// <summary>How low its lowest point comes, put so.</summary>
        internal static float Low(string kind, int which, int weight, in Matrix4x4 at)
        {
            if (!Get(kind, which, weight, out Stones.Rock r)) return 0f;
            float low = float.MaxValue;
            foreach (Vector3 p in r.V) low = Mathf.Min(low, at.MultiplyPoint3x4(p).y);
            return low;
        }

        /// <summary>One of a kind, put where at says. weight: 0 to fill the view, 1 as large as the ship, 2 small.</summary>
        internal static Sculpt Piece(this Sculpt s, string kind, int which, int weight, in Matrix4x4 at)
        {
            if (!Get(kind, which, weight, out Stones.Rock r)) return s;
            var p = new Vector3[r.V.Length];
            for (int i = 0; i < p.Length; i++) p[i] = at.MultiplyPoint3x4(r.V[i]);
            var c = new List<Vector3>(r.T.Length);
            bool turned = at.determinant < 0f;
            for (int i = 0; i < r.T.Length; i += 3)
            {
                c.Add(p[r.T[i]]); c.Add(p[r.T[i + (turned ? 2 : 1)]]); c.Add(p[r.T[i + (turned ? 1 : 2)]]);
            }
            return s.Raw(c);
        }

        /// <summary>Standing at foot, so many metres along its longest side, turned about its own height.</summary>
        internal static Sculpt Piece(this Sculpt s, string kind, int which, int weight, Vector3 foot, float size, float turn = 0f)
            => s.Piece(kind, which, weight, Matrix4x4.TRS(foot, Quaternion.Euler(0f, turn, 0f), Vector3.one * size));

        /// <summary>Its foot at one place and its head at another, wide times as broad as it would be. Those that taper toward the foot
        /// are turned over, so the thick end is always the one that is rooted.</summary>
        internal static Sculpt Reach(this Sculpt s, string kind, int which, int weight, Vector3 foot, Vector3 head, float wide = 1f, float turn = 0f)
        {
            if (!Get(kind, which, weight, out Stones.Rock r)) return s;
            float high = 0.01f, low = 0f, up = 0f; int nl = 0, nu = 0;
            foreach (Vector3 p in r.V) high = Mathf.Max(high, p.y);
            foreach (Vector3 p in r.V)
            {
                float o = new Vector2(p.x, p.z).magnitude;
                if (p.y < high * 0.3f) { low += o; nl++; } else if (p.y > high * 0.7f) { up += o; nu++; }
            }
            bool over = nl > 0 && nu > 0 && low / nl < 0.75f * up / nu;
            Vector3 way = head - foot;
            float k = way.magnitude / high;
            Quaternion q = Quaternion.FromToRotation(Vector3.up, way) * Quaternion.Euler(0f, turn, 0f);
            Matrix4x4 m = Matrix4x4.TRS(foot, q, new Vector3(k * wide, k, k * wide));
            if (over) m *= Matrix4x4.TRS(new Vector3(0f, high, 0f), Quaternion.Euler(180f, 0f, 0f), Vector3.one);
            return s.Piece(kind, which, weight, m);
        }
    }
}
