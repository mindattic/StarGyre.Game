using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What the enemy's fire and its warnings look like (RSG-T266): shots are burning light and never a lump of glowing
    /// solid, and a mark on the ring is running hazard stripes you see through.</summary>
    public static class Signals
    {
        static Material bolt, marking;
        static Mesh boltMesh;

        public static Material Bolt => bolt != null ? bolt : bolt = Of("EnemyBolt", Look.EnemyShot, 2.6f);
        public static Material Marking => marking != null ? marking : marking = Of("Marking", Look.Danger, 1.7f);

        static Material Of(string shader, Color c, float bright)
        {
            Shader s = Resources.Load<Shader>("Shaders/" + shader);
            if (s == null) return Look.Glow(c, bright);
            var m = new Material(s) { name = shader };
            Color hdr = c * bright;
            hdr.a = 1f;
            m.SetColor("_BaseColor", hdr);
            return m;
        }

        /// <summary>Two cards, a head and a tail, that the shader stands up and turns to the camera. Forward is where the shot flies.</summary>
        public static Mesh BoltMesh
        {
            get
            {
                if (boltMesh != null) return boltMesh;
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var part = new List<Vector2>();
                var t = new List<int>();
                for (int k = 1; k >= 0; k--)        // the tail first, so the head lies over it
                {
                    int n = v.Count;
                    for (int i = 0; i < 4; i++)
                    {
                        float x = i == 1 || i == 2 ? 1f : -1f, y = i >= 2 ? 1f : k == 1 ? 0f : -1f;
                        // Where the corners roughly are, for anything that draws this mesh without the shader.
                        v.Add(k == 1 ? new Vector3(x * 0.1f, 0f, -2f * y) : new Vector3(x * 0.3f, y * 0.3f, 0f));
                        uv.Add(new Vector2(x, y));
                        part.Add(new Vector2(k, 0f));
                    }
                    t.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
                }
                boltMesh = new Mesh { name = "enemy-bolt" };
                boltMesh.SetVertices(v);
                boltMesh.SetUVs(0, uv);
                boltMesh.SetUVs(1, part);
                boltMesh.SetTriangles(t, 0);
                boltMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 6f);
                return boltMesh;
            }
        }

        // ---------------------------------------------------------------- soft light, for everything that burns, arcs or glows (RSG-T218)

        static Material soft;
        static readonly Dictionary<(Color, float), Material> bolts = new Dictionary<(Color, float), Material>();
        static readonly Dictionary<Material, Material> ghosts = new Dictionary<Material, Material>();

        /// <summary>One additive, soft-edged material for every card and strip of light, seen from both sides; each is coloured by <see cref="Tint"/>.</summary>
        public static Material Soft { get { if (soft == null) { soft = Look.Particle(1f); soft.SetFloat("_Cull", 0f); } return soft; } }

        /// <summary>The burning shot in another colour, shared by all of that colour.</summary>
        public static Material BoltOf(Color c, float bright = 2.6f)
        {
            if (!bolts.TryGetValue((c, bright), out Material m) || m == null) bolts[(c, bright)] = m = Of("EnemyBolt", c, bright);
            return m;
        }

        /// <summary>The same material, drawn the same, but nothing <see cref="Solid"/> stops at: for a munition that a roll goes through,
        /// whose own reach decides what it hits.</summary>
        public static Material Ghost(Material m)
        {
            if (!ghosts.TryGetValue(m, out Material g) || g == null) ghosts[m] = g = new Material(m) { name = m.name + " ghost", renderQueue = 2500 };
            return g;
        }

        public static Vector3 Eye => Juice.I != null && Juice.I.Cam != null ? Juice.I.Cam.transform.position : new Vector3(0f, 0f, Tunnel.CameraZ);

        /// <summary>A strip or card of light. No mesh of its own: it is shared, so it must not be released.</summary>
        public static MeshRenderer Light(Transform on, string name, Mesh mesh, Vector3 at = default, float size = 1f)
            => MeshKit.Child(on, name, mesh, Soft, at, Vector3.zero, size).GetComponent<MeshRenderer>();

        public static void Tint(MeshRenderer r, Color c) { c.a = 1f; Look.Fade(r, c, Color.black, 0.999f); }

        /// <summary>A metre along +z and a metre wide, soft across; it comes up out of nothing at its start and fades again past where it lands.</summary>
        public static Mesh Ribbon => MeshKit.Keep("soft ribbon", () => Strip("soft ribbon", 0f, 1f, u => 0.5f, u => Mathf.Clamp01(u * 25f) * Mathf.Clamp01((1f - u) * 5f), u => 1f));
        /// <summary>A soft lozenge about its middle.</summary>
        public static Mesh Bead => MeshKit.Keep("soft bead", () => Strip("soft bead", -0.5f, 0.5f, u => u, u => 1f, u => 1f));
        /// <summary>From its bright end at the origin it narrows and dies away along +z.</summary>
        public static Mesh Tail => MeshKit.Keep("soft tail", () => Strip("soft tail", 0f, 1f, u => 0.5f, u => (1f - u) * (1f - u), u => 1f - 0.6f * u));
        /// <summary>A ribbon that opens from a quarter of its width to the whole of it.</summary>
        public static Mesh Flare => MeshKit.Keep("soft flare", () => Strip("soft flare", 0f, 1f, u => 0.5f, u => Mathf.Clamp01(u * 20f) * Mathf.Clamp01((1f - u) * 12f), u => 0.25f + 0.75f * u));

        /// <summary>Tongues of fire thrown out all round from the middle, no two alike, a metre long at most, soft at their edges and tips.</summary>
        public static Mesh Tongues => MeshKit.Keep("soft tongues", () =>
        {
            const int n = 13, steps = 6;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f * Mathf.Sin(i * 4.1f)) * Tunnel.TwoPi / n, far = 0.72f + 0.28f * Mathf.Sin(i * 2.3f + 1f), wide = 0.3f + 0.12f * Mathf.Sin(i * 3.7f), bend = 0.25f * Mathf.Sin(i * 5.3f);
                for (int k = 0; k <= steps; k++)
                {
                    float u = k / (float)steps, at = a + bend * u * u;
                    Vector3 d = new Vector3(Mathf.Cos(at), Mathf.Sin(at), 0f), side = new Vector3(-d.y, d.x, 0f) * (wide * 0.5f * (0.5f + 1.1f * u * (1f - 0.75f * u)));
                    int m = v.Count;
                    v.Add(d * far * u - side); v.Add(d * far * u + side);
                    uv.Add(new Vector2(0f, 0.5f)); uv.Add(new Vector2(1f, 0.5f));
                    var fade = new Color(1f, 1f, 1f, Mathf.Clamp01(u * 5f) * Mathf.Pow(1f - u, 1.3f));
                    c.Add(fade); c.Add(fade);
                    if (k < steps) t.AddRange(new[] { m, m + 1, m + 2, m + 1, m + 3, m + 2 });
                }
            }
            var mesh = new Mesh { name = "soft tongues" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        });

        internal static Mesh Strip(string name, float from, float to, System.Func<float, float> along, System.Func<float, float> bright, System.Func<float, float> width)
        {
            const int n = 30;
            var v = new Vector3[(n + 1) * 2]; var uv = new Vector2[v.Length]; var c = new Color[v.Length]; var idx = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                for (int k = 0; k < 2; k++) { int m = i * 2 + k; v[m] = new Vector3((k - 0.5f) * width(u), 0f, Mathf.Lerp(from, to, u)); uv[m] = new Vector2(k, along(u)); c[m] = new Color(1f, 1f, 1f, bright(u)); }
                if (i == n) break;
                int q = i * 2, f = i * 6;
                idx[f] = q; idx[f + 1] = q + 1; idx[f + 2] = q + 2; idx[f + 3] = q + 1; idx[f + 4] = q + 3; idx[f + 5] = q + 2;
            }
            var mesh = new Mesh { name = name, vertices = v, uv = uv, colors = c, triangles = idx };
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(new Vector3(0f, 0f, (from + to) * 0.5f), Vector3.one * 1.3f);
            return mesh;
        }
    }

    /// <summary>
    /// A line of light through any points (RSG-T218): a hot core in a soft glow, turned to the camera. An arc of lightning, or a trail that
    /// dies away along its length. It is laid in the world, and laying it makes no garbage. Drop it with whatever drew it.
    /// </summary>
    public sealed class SoftLine
    {
        readonly Vector3[] v;
        readonly Mesh mesh;
        readonly MeshRenderer r;
        readonly int most;

        public SoftLine(Transform on, string name, Color c, int most, bool dies)
        {
            this.most = most;
            v = new Vector3[most * 4];
            c /= Mathf.Max(0.01f, c.maxColorComponent);
            Color hot = Color.Lerp(c, Color.white, 0.8f);
            var uv = new Vector2[v.Length]; var tint = new Color[v.Length]; var t = new int[(most - 1) * 12];
            for (int i = 0; i < most; i++)
            {
                float fade = dies ? Mathf.Pow(1f - i / (most - 1f), 1.4f) : 1f;
                for (int k = 0; k < 4; k++)
                {
                    uv[i * 4 + k] = new Vector2(k % 2, 0.5f);
                    Color at = k < 2 ? c : hot;
                    at.a = fade * (k < 2 ? 0.5f : 1f);
                    tint[i * 4 + k] = at;
                }
                if (i == most - 1) break;
                for (int k = 0; k < 2; k++)         // all of the glow first, and the core over it
                {
                    int q = i * 4 + k * 2, f = (k * (most - 1) + i) * 6;
                    t[f] = q; t[f + 1] = q + 1; t[f + 2] = q + 4; t[f + 3] = q + 1; t[f + 4] = q + 5; t[f + 5] = q + 4;
                }
            }
            mesh = new Mesh { name = "soft line" };
            mesh.MarkDynamic();
            mesh.vertices = v; mesh.uv = uv; mesh.colors = tint; mesh.triangles = t;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            r = MeshKit.Child(on, name, mesh, Signals.Soft, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
        }

        /// <summary>Through the first count points. glow and core are how wide each is; tapered, both run out to nothing at the last point.</summary>
        public void Lay(Vector3[] p, int count, float glow, float core, bool tapered, float bright)
        {
            r.enabled = bright > 0.01f && count > 1;
            if (!r.enabled) return;
            r.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Vector3 eye = Signals.Eye;
            for (int i = 0; i < most; i++)
            {
                int at = Mathf.Min(i, count - 1), n = i * 4;
                Vector3 side = Vector3.zero;
                if (i < count)
                {
                    side = Vector3.Cross(p[Mathf.Max(0, at - 1)] - p[Mathf.Min(count - 1, at + 1)], p[at] - eye).normalized * 0.5f;
                    if (tapered) side *= 1f - at / (count - 1f);
                }
                v[n] = p[at] - side * glow; v[n + 1] = p[at] + side * glow;
                v[n + 2] = p[at] - side * core; v[n + 3] = p[at] + side * core;
            }
            mesh.SetVertices(v);
            Signals.Tint(r, Color.white * bright);
        }

        public void Drop() => Object.Destroy(mesh);
    }

    /// <summary>
    /// A beam of light with no edges to it (RSG-T203): a thin white-hot core in a coloured sheath in a wide faint haze, each a soft card turned
    /// about the beam to face you and flickering on its own; bright pulses with tails running along it; a glare at the muzzle and another where
    /// it lands. It only draws: what the beam hits is its owner's affair.
    /// </summary>
    sealed class SoftBeam
    {
        // Width as a share of the beam's (a soft card looks about two thirds of its width), brightness, and how white.
        static readonly Vector3[] Shape = { new Vector3(5.6f, 0.16f, 0f), new Vector3(2.9f, 0.75f, 0f), new Vector3(1.5f, 0.9f, 0.3f), new Vector3(0.55f, 2.6f, 0.92f) };
        readonly Transform root;
        readonly Color color;
        readonly Transform[] layers = new Transform[Shape.Length], heads, tails;
        readonly Transform muzzle, spark, landing, splash, rush;
        readonly float seed = Random.value * 80f;

        public SoftBeam(Transform on, Color c, int pulses)
        {
            color = c;
            root = new GameObject("Beam").transform;
            root.SetParent(on, false);
            Transform Card(string name, Mesh mesh, Transform parent) => MeshKit.Child(parent, name, mesh, Signals.Soft, Vector3.zero, Vector3.zero).transform;
            for (int i = 0; i < layers.Length; i++) layers[i] = Card("Layer", Signals.Ribbon, root);
            heads = new Transform[pulses]; tails = new Transform[pulses];
            for (int i = 0; i < pulses; i++) { heads[i] = Card("Pulse", Signals.Bead, root); tails[i] = Card("Pulse tail", Signals.Tail, root); }
            if (pulses > 0) rush = Blaze.Rush(root, c);
            muzzle = Card("Muzzle glow", Look.HaloCard, on); spark = Card("Muzzle core", Look.HaloCard, on);
            landing = Card("Landing glow", Look.HaloCard, on); splash = Card("Landing core", Look.HaloCard, on);
        }

        /// <summary>wide is the beam's radius; power 0 leaves only its core as a thread; charge is the glow at the gun; way is which way the pulses run.</summary>
        public void Show(Vector3 from, Vector3 end, Vector3 lands, float wide, float power, float charge, float way)
        {
            Camera cam = Juice.I != null ? Juice.I.Cam : null;
            float t = Time.time + seed, length = (end - from).magnitude;
            root.position = from;
            root.rotation = Quaternion.LookRotation(end - from);
            Vector3 eye = cam != null ? root.InverseTransformPoint(cam.transform.position) : Vector3.up;
            Quaternion face = Quaternion.Euler(0f, 0f, Mathf.Atan2(eye.y, eye.x) * Mathf.Rad2Deg - 90f);
            for (int i = 0; i < layers.Length; i++)
            {
                Vector3 s = Shape[i];
                bool core = i == layers.Length - 1;
                float fast = Mathf.PerlinNoise(t * 17f, i * 9.1f), slow = Mathf.PerlinNoise(t * 4f, 30f + i * 6f), on = core ? Mathf.Lerp(0.55f, 1f, power) : power;
                layers[i].gameObject.SetActive(on > 0.01f);
                layers[i].localRotation = face;
                layers[i].localScale = new Vector3(wide * s.x * (core && power <= 0f ? 5f : 0.92f + 0.16f * slow), 1f, length);
                Tint(layers[i], Color.Lerp(color, Color.white, core ? Mathf.Lerp(0.35f, s.z, power) : s.z) * (s.y * on * (0.8f + 0.4f * fast)));
            }
            for (int i = 0; i < heads.Length; i++)
            {
                // Uneven, so that they don't march.
                float k = Mathf.Repeat(t * 1.5f + (i + 0.35f * Mathf.Sin(i * 2.4f)) / heads.Length, 1f), big = 0.8f + 0.4f * Mathf.Repeat(i * 0.62f, 1f);
                if (way < 0f) k = 1f - k;
                float shown = power * Mathf.Clamp01(k * 9f) * Mathf.Clamp01((1f - k) * 9f);
                heads[i].gameObject.SetActive(shown > 0.01f); tails[i].gameObject.SetActive(shown > 0.01f);
                heads[i].localPosition = tails[i].localPosition = new Vector3(0f, 0f, k * length);
                heads[i].localRotation = face;
                tails[i].localRotation = face;
                heads[i].localScale = new Vector3(wide * 2.7f * big, 1f, 1.5f * big);
                tails[i].localScale = new Vector3(wide * 2f * big, 1f, -way * Mathf.Min(3.6f * big, (way < 0f ? 1f - k : k) * length));
                Tint(heads[i], Color.Lerp(color, Color.white, 0.7f) * (1.9f * shown));
                Tint(tails[i], Color.Lerp(color, Color.white, 0.35f) * (1.2f * shown));
            }
            if (rush != null)
            {
                rush.localPosition = way < 0f ? new Vector3(0f, 0f, length) : Vector3.zero;
                rush.localRotation = way < 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                rush.localScale = new Vector3(wide * power, wide * power, length);
            }
            float beat = 0.85f + 0.3f * Mathf.PerlinNoise(t * 14f, 60f), other = 0.85f + 0.3f * Mathf.PerlinNoise(t * 11f, 75f);
            Flare(muzzle, cam, from, (0.8f + 2.4f * charge) * beat, Color.Lerp(color, Color.white, 0.1f) * (1.1f * charge));
            Flare(spark, cam, from, (0.3f + 0.9f * charge) * other, Color.Lerp(color, Color.white, 0.85f) * (1.8f * charge));
            Flare(landing, cam, lands, wide * 7f * other, color * (0.95f * power));
            Flare(splash, cam, lands, wide * 2.8f * beat, Color.Lerp(color, Color.white, 0.8f) * (1.5f * power));
        }

        static void Flare(Transform t, Camera cam, Vector3 at, float size, Color c)
        {
            t.position = at;
            if (cam != null) t.rotation = cam.transform.rotation;
            t.localScale = Vector3.one * size;
            Tint(t, c);
        }

        static void Tint(Transform t, Color c) { c.a = 1f; Look.Fade(t.GetComponent<MeshRenderer>(), c, Color.black, 0.999f); }
    }
}
