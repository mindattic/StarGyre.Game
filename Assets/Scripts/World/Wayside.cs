using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Rockway scenery whose pieces lie along the rail (RSG-T122): each one turns and tips with the bend it stands in,
    /// so ribs, decks and rows of masts twist with the way instead of only sliding sideways. Big shapes are modelled
    /// into single meshes with <see cref="Sculpt"/>, to be rich up close and cheap to draw.
    /// </summary>
    public abstract class Wayside : Rockway
    {
        readonly List<Item> laid = new List<Item>();
        readonly List<Quaternion> rest = new List<Quaternion>();
        readonly List<KeyValuePair<Material, System.Func<Theme, Color>>> paints = new List<KeyValuePair<Material, System.Func<Theme, Color>>>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        /// <summary>A streaming piece that lies along the rail. Its place is measured from the rail's middle.</summary>
        protected Item Lay(Transform t, Vector3 pos, Quaternion turn, float mul = 1f)
        {
            Item it = Stream(t, pos, default, mul);
            laid.Add(it);
            rest.Add(turn);
            return it;
        }

        protected Item Lay(string name, Mesh mesh, Material mat, Vector3 pos, Quaternion turn, Vector3 scale)
        {
            Transform t = Part(transform, name, mesh, mat, pos, Vector3.zero, scale);
            return Lay(t, pos, turn);
        }

        /// <summary>Which way the rail runs at depth z.</summary>
        protected Quaternion Heading(float z)
        {
            z = Mathf.Min(z, 190f);
            Vector3 d = Rail.Bend(z + 5f) - Rail.Bend(z - 5f);
            d.z = 10f;
            return Quaternion.LookRotation(d);
        }

        /// <summary>Turn a laid piece about its own place, on top of how it lies.</summary>
        protected void Rest(Item it, Quaternion turn) { int i = laid.IndexOf(it); if (i >= 0) rest[i] = turn; }

        protected sealed override void Frame(float dt, float speed)
        {
            Live(dt, speed);
            for (int i = 0; i < laid.Count; i++) laid[i].T.localRotation = Heading(laid[i].Pos.z) * rest[i];
        }

        /// <summary>What moves here besides the scrolling. Runs each frame before the laid pieces are turned.</summary>
        protected virtual void Live(float dt, float speed) { }

        /// <summary>A lit material of this scenery's own, mixed from whichever stage's palette is showing.</summary>
        protected Material Paint(System.Func<Theme, Color> mix, float glow = 0.1f, Surface? surface = null, float tile = 9f)
        {
            var m = new Material(surface.HasValue ? Skins.Of(surface.Value, Color.gray, tile, 0.08f) : Look.Lit(new Color(0.4f, 0.4f, 0.4f), 0.08f)) { name = "wayside" };
            paints.Add(new KeyValuePair<Material, System.Func<Theme, Color>>(m, t => { Color c = mix(t); m.SetColor(EmissionColor, c * glow); return c; }));
            return m;
        }

        /// <summary>The same, unlit and glowing.</summary>
        protected Material Shine(System.Func<Theme, Color> mix)
        {
            var m = new Material(Look.Glow(Color.white, 1.2f)) { name = "wayside-glow" };
            paints.Add(new KeyValuePair<Material, System.Func<Theme, Color>>(m, mix));
            return m;
        }

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            foreach (var p in paints) Set(p.Key, p.Value(t));
        }

        protected internal override void Mine(List<Object> all) { base.Mine(all); foreach (var p in paints) all.Add(p.Key); }

        protected static void Set(Material m, Color c) { c.a = 1f; m.SetColor(BaseColor, c); }

        /// <summary>The colour turned round the wheel and made richer or paler: one palette, several kinds of thing.</summary>
        protected static Color Shift(Color c, float hue, float sat = 1f, float value = 1f)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            return Color.HSVToRGB(Mathf.Repeat(h + hue, 1f), Mathf.Clamp01(s * sat), Mathf.Clamp01(v * value));
        }

        /// <summary>A sine that goes round a whole number of times in one Span, so the pattern joins up when pieces wrap.</summary>
        protected static float Wave(float z, int turns, float phase = 0f) => Mathf.Sin((z - Back) / Span * Tunnel.TwoPi * turns + phase);
    }

    /// <summary>Many simple solids modelled into one mesh.</summary>
    public sealed class Sculpt
    {
        readonly MeshKit kit = new MeshKit();
        public Mesh Done(string name) => kit.Build(name);
        /// <summary>Triangles of a shape made elsewhere, three corners each, as they are wound.</summary>
        public Sculpt Raw(List<Vector3> corners)
        {
            var t = new int[corners.Count];
            for (int i = 0; i < t.Length; i++) t[i] = i;
            kit.Append(corners.ToArray(), t);
            return this;
        }

        public Sculpt Box(Vector3 c, Vector3 size, Quaternion q)
        {
            Vector3 x = q * new Vector3(size.x * 0.5f, 0f, 0f), y = q * new Vector3(0f, size.y * 0.5f, 0f), z = q * new Vector3(0f, 0f, size.z * 0.5f);
            Side(c + x, y, z, x); Side(c - x, y, z, -x);
            Side(c + y, x, z, y); Side(c - y, x, z, -y);
            Side(c + z, x, y, z); Side(c - z, x, y, -z);
            return this;
        }
        public Sculpt Box(Vector3 c, Vector3 size) => Box(c, size, Quaternion.identity);
        void Side(Vector3 c, Vector3 a, Vector3 b, Vector3 o) => kit.Quad(c - a - b, c + a - b, c + a + b, c - a + b, o);

        /// <summary>A square beam from a to b.</summary>
        public Sculpt Beam(Vector3 a, Vector3 b, float thick)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-6f) return this;
            return Box((a + b) * 0.5f, new Vector3(thick, thick, d.magnitude), Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.right : Vector3.up));
        }

        /// <summary>A round limb through the points; a radius of nothing at an end runs it out to a sharp point.</summary>
        public Sculpt Tube(IList<Vector3> p, IList<float> r, int sides, float flat = 1f)
        {
            int n = p.Count;
            var ring = new Vector3[n, sides];
            Vector3 side = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                Vector3 along = (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                if (i == 0) side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up);
                side = Vector3.ProjectOnPlane(side, along).normalized;
                Vector3 up = Vector3.Cross(along, side) * flat;
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Tunnel.TwoPi / sides;
                    ring[i, k] = p[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r[i];
                }
            }
            for (int i = 0; i + 1 < n; i++)
            {
                Vector3 inside = (p[i] + p[i + 1]) * 0.5f;
                for (int k = 0; k < sides; k++)
                {
                    int m = (k + 1) % sides;
                    if (r[i] > 0f) kit.TriFrom(ring[i, k], ring[i, m], ring[i + 1, k], inside);
                    if (r[i + 1] > 0f) kit.TriFrom(ring[i, m], ring[i + 1, m], ring[i + 1, k], inside);
                }
            }
            for (int k = 0; k < sides; k++)
            {
                if (r[0] > 0f) kit.TriFrom(ring[0, k], ring[0, (k + 1) % sides], p[0], p[1]);
                if (r[n - 1] > 0f) kit.TriFrom(ring[n - 1, k], ring[n - 1, (k + 1) % sides], p[n - 1], p[n - 2]);
            }
            return this;
        }

        /// <summary>A rounded lump, a little rough. From 0.2 on it is a rock, one of <see cref="Stones"/>, in the same space (RSG-T350).</summary>
        public Sculpt Lump(Vector3 c, Vector3 size, Quaternion q, float rough = 0.12f, int around = 8, int down = 5)
        {
            float most = Mathf.Max(size.x, size.y, size.z);
            if (rough >= 0.2f && Stones.Of(Stones.At(c), most < 0.8f ? 2 : most < 7f ? 1 : 0, out Stones.Rock stone))
            {
                // As many draws as the lump took, so that what is made after it stays as it was.
                for (int i = (down - 1) * around; i > 0; i--) Random.Range(-rough, rough);
                var at = new Vector3[stone.V.Length];
                for (int i = 0; i < at.Length; i++) at[i] = c + q * Vector3.Scale(stone.V[i], size * (1f + rough));
                kit.Append(at, stone.T);
                return this;
            }
            var v = new Vector3[down + 1, around];
            for (int i = 0; i <= down; i++)
                for (int k = 0; k < around; k++)
                {
                    float a = i * Mathf.PI / down, b = (k + (i % 2) * 0.5f) * Tunnel.TwoPi / around, j = i == 0 || i == down ? 1f : 1f + Random.Range(-rough, rough);
                    v[i, k] = c + q * Vector3.Scale(new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)) * j, size);
                }
            for (int i = 0; i < down; i++)
                for (int k = 0; k < around; k++)
                {
                    int m = (k + 1) % around;
                    int l = i % 2 == 0 ? k : m;     // odd rows are half a step round
                    if (i > 0) kit.TriFrom(v[i, k], v[i, m], v[i + 1, l], c);
                    if (i < down - 1) kit.TriFrom(v[i + 1, k], v[i + 1, m], v[i, i % 2 == 0 ? m : k], c);
                }
            return this;
        }

        /// <summary>A surface of turning: rings of (radius, height) about y, moved and turned. Seen from both sides.</summary>
        public Sculpt Lathe(Vector2[] line, int sides, Vector3 c, Quaternion q)
        {
            for (int i = 0; i + 1 < line.Length; i++)
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Tunnel.TwoPi / sides, b = (k + 1) * Tunnel.TwoPi / sides;
                    Vector3 P(Vector2 l, float t) => c + q * new Vector3(Mathf.Cos(t) * l.x, l.y, Mathf.Sin(t) * l.x);
                    Sheet(P(line[i], a), P(line[i], b), P(line[i + 1], b), P(line[i + 1], a));
                }
            return this;
        }

        /// <summary>A flat four-sided sheet with two faces.</summary>
        public Sculpt Sheet(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = Vector3.Cross(c - a, d - b);
            kit.Quad(a, b, c, d, n);
            kit.Quad(a, b, c, d, -n);
            return this;
        }
        public Sculpt Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward) { kit.Quad(a, b, c, d, outward); return this; }
    }
}
