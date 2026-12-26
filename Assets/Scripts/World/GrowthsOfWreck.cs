using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A ship that flew into the wall and burnt out there (RSG-T353): a real hull, half of it buried, the rest standing out across the lane with
    /// its frames bare where it broke. It still smoulders. Shot through, the near half goes up and the stump burns on.
    /// </summary>
    internal sealed class DerelictGrowth : Growth
    {
        protected override Sfx Voice => Sfx.Metal;
        const float Tear = 10.7f;       // where it breaks: outside the ring
        static readonly (string family, int pick)[] Ships = { ("GalacticLeopard", 2), ("StarSparrow", 5), ("StriderOx", 3) };

        public override string Name => "Derelict";
        public override float Heat => 1f;
        protected override float Crease => 2f;          // the hulls come with their own edges

        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(Lift(Place.Tint(Kin.Hull), 0.3f), new Color(0.36f, 0.27f, 0.22f), 0.55f);
            Chip = new Color(0.2f, 0.17f, 0.16f);
            return new[]
            {
                Skins.Of(Surface.Plate, c, 3f, 0.07f), Skins.Of(Surface.Plate, new Color(0.15f, 0.135f, 0.13f), 2.4f, 0.05f),
                Skins.Of(Surface.Molten, new Color(0.3f, 0.1f, 0.04f), 1.1f, 0.6f, new Color(1.7f, 0.55f, 0.12f)), Ground(),
            };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            // The ground it ploughed up in going in.
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, w = 1.3f + 1.5f * H(v, i + 5);
                c.On(3).Lump(V(14.4f + 0.5f * i, Mathf.Cos(a) * 2.6f, Mathf.Sin(a) * 2.4f), new Vector3(w * 1.3f, w, w), Quaternion.Euler(70f * S(v, i), 80f * S(v, i + 9), 0f), 0.22f, 8, 6);
            }
            bool nose = v % 2 == 0;     // which end is out in the lane
            var near = new List<Vector3>(); var far = new List<Vector3>();
            float wide = 1.1f, deep = 0.8f;
            Hull(v, nose, near, far, ref wide, ref deep);
            Sculpt stump = c.On(0);
            if (far.Count > 0) stump.Raw(far);
            // What burns yet, down inside the break, and the frames round it.
            c.On(2).Lump(V(Tear + 0.7f, 0f, 0f), new Vector3(0.7f, wide * 0.55f, deep * 0.5f), Quaternion.identity, 0.14f, 10, 6);
            Frames(c.On(1), v, Tear + 0.4f, Tear + 2.4f, wide, deep, 0);
            c.Part("Hull", root, 9, true);
            if (near.Count > 0) c.On(0).Raw(near);
            else Shell(c.On(0), v, 5.2f, Tear, wide, deep);
            Frames(c.On(1), v, Tear - 1.6f, Tear + 0.5f, wide, deep, 30);
            for (int i = 0; i < 4; i++)
            {
                // Cable and pipe hanging out of the break.
                float a = i * 1.7f + v, y = Mathf.Cos(a) * wide * 0.7f, z = Mathf.Sin(a) * deep * 0.7f;
                c.On(1).Tube(new[] { V(Tear + 1.4f, y, z), V(Tear - 0.2f, y * 1.25f, z * 1.3f), V(Tear - 0.9f, y * 1.5f + 0.3f * S(v, i + 60), z * 1.6f - 0.5f) }, new[] { 0.1f, 0.09f, 0.05f }, 6);
            }
            if (near.Count == 0) Shell(stump, v, Tear, 17f, wide, deep);
        }

        /// <summary>The ship's own hull, nose or tail in, cut across at the tear with a ragged edge.</summary>
        static void Hull(int v, bool nose, List<Vector3> near, List<Vector3> far, ref float wide, ref float deep)
        {
            (string family, int pick) = Ships[v % Ships.Length];
            Transform t = Fleet.Make(null, family, pick, Livery.Grey, 14.5f, 0f);
            if (t == null) return;
            var turn = Matrix4x4.TRS(V(12.2f, 0f), Quaternion.Euler((28f + 34f * H(v, 70)) * (v % 4 < 2 ? 1f : -1f), 0f, 9f * S(v, 71)) * Quaternion.LookRotation(nose ? Vector3.left : Vector3.right, Vector3.back), Vector3.one);
            foreach (MeshFilter f in t.GetComponentsInChildren<MeshFilter>())
            {
                Matrix4x4 m = turn * f.transform.localToWorldMatrix;
                Vector3[] p = f.sharedMesh.vertices;
                int[] k = f.sharedMesh.triangles;
                for (int i = 0; i < p.Length; i++) p[i] = m.MultiplyPoint3x4(p[i]);
                for (int i = 0; i < k.Length; i += 3)
                {
                    Vector3 a = p[k[i]], b = p[k[i + 1]], q = p[k[i + 2]], mid = (a + b + q) / 3f;
                    List<Vector3> on = mid.x + 0.5f * Mathf.Sin(mid.y * 5f + mid.z * 7f + v) < Tear ? near : far;
                    on.Add(a); on.Add(b); on.Add(q);
                }
            }
            Object.DestroyImmediate(t.gameObject);
            float y = 0f, z = 0f; int n = 0;
            foreach (List<Vector3> l in new[] { near, far })
                foreach (Vector3 p in l) if (Mathf.Abs(p.x - Tear) < 1.2f) { y += Mathf.Abs(p.y); z += Mathf.Abs(p.z); n++; }
            if (n > 0) { wide = Mathf.Clamp(y / n * 1.3f, 0.5f, 1.8f); deep = Mathf.Clamp(z / n * 1.3f, 0.35f, 1.4f); }
        }

        /// <summary>Where the ships' pack isn't here: a plated hull of our own.</summary>
        static void Shell(Sculpt s, int v, float x0, float x1, float wide, float deep)
        {
            const int n = 8;
            for (int i = 0; i < 5; i++)
                for (int k = 0; k < n; k++)
                {
                    float a = Mathf.Lerp(x0, x1, i / 5f), b = Mathf.Lerp(x0, x1, (i + 1) / 5f), p = k * Tunnel.TwoPi / n, q = (k + 1) * Tunnel.TwoPi / n;
                    float ra = Mathf.Clamp01((a - 4f) / 5f), rb = Mathf.Clamp01((b - 4f) / 5f);
                    if (H(v, i * 9 + k) > 0.86f) continue;
                    s.Sheet(V(a, Mathf.Cos(p) * wide * ra, Mathf.Sin(p) * deep * ra), V(b, Mathf.Cos(p) * wide * rb, Mathf.Sin(p) * deep * rb), V(b, Mathf.Cos(q) * wide * rb, Mathf.Sin(q) * deep * rb), V(a, Mathf.Cos(q) * wide * ra, Mathf.Sin(q) * deep * ra));
                }
        }

        /// <summary>Bent ribs round the break, no two torn off at the same length.</summary>
        static void Frames(Sculpt s, int v, float x0, float x1, float wide, float deep, int seed)
        {
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float a = i * Tunnel.TwoPi / n, b = (i + 1) * Tunnel.TwoPi / n, end = Mathf.Lerp(x0, x1, 0.35f + 0.65f * H(v, seed + i));
                Vector3 o = V(0f, Mathf.Cos(a) * wide, Mathf.Sin(a) * deep) * 0.86f, u = V(0f, Mathf.Cos(b) * wide, Mathf.Sin(b) * deep) * 0.86f;
                s.Beam(V(x0, 0f) + o, V(end, 0f) + o * (1f + 0.25f * S(v, seed + i + 20)), 0.13f);
                if (H(v, seed + i + 40) > 0.25f) s.Beam(V(x0 + 0.5f, 0f) + o, V(x0 + 0.5f, 0f) + u, 0.12f);
            }
        }

        public override void Risen(Outcrop o, Outcrop.Limb l)
        {
            Transform on = l.Parts[0].T;
            Smoulder.On(on, V(Tear + 0.4f, 0f, 0f), 1.5f, o);
            if (l.I % 2 == 0) Smoulder.On(l.Parts[1].T, V(8.6f, 0.2f, -0.5f), 0.8f, o);
        }

        public override void Chips(Outcrop o, Vector3 at, int n) => Metal(o, at, n);
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Shatter(q, 1.6f, 12, 1f, 0.3f);
            Vfx.I.Fireball(Mid(p), 1.7f, new Color(1f, 0.55f, 0.2f));
            Vfx.I.Fireball(at, 1f, new Color(1f, 0.6f, 0.25f));
            Crack(p, 0.7f, 0.22f);
        }
    }

    /// <summary>A burnt thing that has not gone out: low flame, embers blown off it and black smoke, all of it carried with what it comes from.</summary>
    internal sealed class Smoulder : MonoBehaviour
    {
        Outcrop of;
        Vector3 at;
        float size, due, spark;

        internal static void On(Transform on, Vector3 at, float size, Outcrop of)
        {
            var s = on.gameObject.AddComponent<Smoulder>();
            s.of = of; s.at = at; s.size = size;
        }

        void Update()
        {
            if (of == null || Time.deltaTime <= 0f) return;
            Vector3 p = transform.TransformPoint(at);
            if (p.z < -12f || p.z > 150f) return;
            due -= Time.deltaTime;
            spark -= Time.deltaTime;
            if (due <= 0f)
            {
                due = 0.045f;
                DigDust.Flame(p, size, of.Speed);
            }
            if (spark <= 0f)
            {
                spark = Random.Range(0.05f, 0.2f);
                DigDust.Ember(p + Random.insideUnitSphere * size * 0.6f, of.Speed);
            }
        }
    }
}
