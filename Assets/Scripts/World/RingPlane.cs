using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The gap in a planet's rings (RSG-T149): a sheet of banded ice above and another below, both slowly tilting like
    /// one tabletop and twisted along the way, with lamp buoys marking the lane between them. Underneath, close enough
    /// to see its weather, the planet's lit face turns by.
    /// The planet draws over the distance veil, so ice hidden by the veil would show as sky-coloured holes in it. The ice
    /// therefore draws over the veil too, and each floe grows in from nothing instead.
    /// </summary>
    public sealed partial class RingPlane : Planted
    {
        const int Rows = 15, Shades = 4, OverVeil = 2950;
        const float Deep = Span / Rows, Inner = 14.6f;      // the lowest ice of a sheet still stands Clear of the lane
        const float Born = 146f, Grown = 34f;               // where ice begins to grow, and over how much way
        static readonly float[] Lanes = { 5f, 5f, 6f, 7f, 9f, 11f, 14f, 18f, 22f };     // widths, middle to edge

        /// <summary>Something that grows as it nears.</summary>
        sealed class Sprout { public Transform T; public Item On; public Vector3 Full; public float Late, Size = -1f; }
        readonly List<Sprout> sprouts = new List<Sprout>();
        readonly Item[] rows = new Item[Rows];
        readonly Transform[] lamps = new Transform[Rows * 2];
        readonly Material[] ice = new Material[Shades];
        Transform planet;

        void Gap()
        {
            Color Ice(Theme t, float light, float tint) => Color.Lerp(Color.Lerp(t.Rock, new Color(0.8f, 0.92f, 1f), 0.5f), t.Accent, tint) * light;
            ice[0] = Over(Paint(t => Color.Lerp(t.Rock, t.Fog, 0.45f) * 0.6f, 0.12f, Surface.Ice, 8f));
            ice[1] = Over(Paint(t => Ice(t, 0.62f, 0f), 0.16f, Surface.Ice, 8f));
            ice[2] = Over(Paint(t => Ice(t, 0.98f, 0f), 0.2f, Surface.Ice, 6f));
            ice[3] = Over(Paint(t => Ice(t, 0.95f, 0.45f), 0.18f));
            Sheets();
            Bergs();
        }

        static Material Over(Material m) { m.renderQueue = OverVeil; return m; }

        void Grow(Transform t, Item on, Vector3 full, float late) => sprouts.Add(new Sprout { T = t, On = on, Full = full, Late = late });

        // ---------------------------------------------------------------- the ice

        void Sheets()
        {
            var floes = new Mesh[3, 3];
            for (int d = 0; d < 3; d++) for (int k = 0; k < 3; k++) floes[d, k] = Floe(d == 0 ? 9 : d == 1 ? 18 : 30);
            Mesh can = Buoy(true, out Mesh canTrim), cone = Buoy(false, out Mesh coneTrim), bulb = new Sculpt().Lathe(new[] { new Vector2(0f, 3.84f), new Vector2(0.18f, 3.86f), new Vector2(0.18f, 4.16f), new Vector2(0f, 4.18f) }, 10, Vector3.zero, Quaternion.identity).Done("buoy-lantern");
            Material steel = Over(Paint(t => Color.Lerp(t.Rock, new Color(0.3f, 0.33f, 0.4f), 0.6f) * 0.7f, 0.1f, Surface.Plate, 6f)), lit = Over(Shine(t => t.Accent * 2.2f));
            var halo = Look.Particle(1f);
            glow = halo;
            for (int i = 0; i < Rows; i++)
            {
                Transform row = Node("Ring", Vector3.zero);
                rows[i] = Lay(row, new Vector3(0f, 0f, Back + (i + 0.5f) * Deep), Quaternion.identity);
                for (int s = -1; s <= 1; s += 2)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = 0f;
                        for (int l = 0; l < Lanes.Length; l++)
                        {
                            float w = Lanes[l], mid = side * (x + w * 0.5f);
                            x += w;
                            // The same lane is the same band all the way along; the two sheets are banded differently.
                            int band = Band(s, side, l, out int shade);
                            if (band < 0) continue;
                            float thick = Mathf.Sqrt(w / 5f);
                            Transform f = Part(row, "Floe", floes[band, (i + l) % 3], ice[shade], new Vector3(mid, s * (Inner + (l % 3) * 0.5f), 0f), Vector3.zero, Vector3.one);
                            Grow(f, rows[i], new Vector3(w / 5f * 1.08f, s * thick, 1f), Random.Range(0f, 22f));
                        }
                    }
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform b = Part(row, "Buoy", side < 0 ? can : cone, steel, new Vector3(side * 15.6f, side * (i % 2 == 0 ? 1.4f : -1.4f), 0f), new Vector3(0f, 0f, side * -8f), Vector3.one);
                    Part(b, "Trim", side < 0 ? canTrim : coneTrim, ice[3], Vector3.zero, Vector3.zero, Vector3.one);
                    Part(b, "Bulb", bulb, lit, Vector3.zero, Vector3.zero, Vector3.one);
                    lamps[i * 2 + (side + 1) / 2] = Part(b, "Halo", Look.HaloCard, halo, new Vector3(0f, 4f, 0f), Vector3.zero, Vector3.one);
                    Grow(b, rows[i], Vector3.one, 0f);
                }
            }
        }
        Material glow;

        /// <summary>How thick with ice a lane is (-1 for a clear division) and its colour.</summary>
        static int Band(int sheet, int side, int lane, out int shade)
        {
            // Read across from one edge of the rings to the other, so the bands do not mirror about the ship.
            int n = side * (lane + (side > 0 ? 1 : 0)) + (sheet > 0 ? 40 : 45);
            string dense = "2210x1220x12210x0122x", tone = "2310023120132023103";
            shade = tone[n % tone.Length] - '0';
            char c = dense[n % dense.Length];
            return c == 'x' ? -1 : c - '0';
        }

        /// <summary>A stretch of one band: broken ice of every size strung out along the way, and long slivers of dust. The sheet grows away from the lane.</summary>
        static Mesh Floe(int count)
        {
            var s = new Sculpt();
            for (int i = 0; i < count; i++)
            {
                float u = Random.value, big = 0.3f + 1.05f * u * u * u;
                // Kept on a few strands, so the bands have finer bands in them.
                float x = (Random.Range(0, 4) - 1.5f) * 1.25f + Random.Range(-0.3f, 0.3f), z = ((i + Random.value) / count - 0.5f) * Deep;
                float lift = big * 0.75f + Random.value * Random.value * 2.4f;
                s.Lump(new Vector3(x, lift, z), new Vector3(big, big * 0.6f, big * Random.Range(1f, 1.7f)), Quaternion.Euler(Random.Range(-14f, 14f), Random.Range(0f, 360f), Random.Range(-14f, 14f)), 0.25f, 5, 3);
            }
            for (int i = 0; i < 2 + count / 8; i++)
            {
                float x = Random.Range(-2.4f, 2.4f), y = Random.Range(0.3f, 1.6f), z = Random.Range(-2f, 2f), half = Deep * Random.Range(0.35f, 0.55f), w = Random.Range(0.08f, 0.24f);
                s.Sheet(new Vector3(x, y, z - half), new Vector3(x + w, y, z), new Vector3(x, y, z + half), new Vector3(x - w, y, z));
            }
            return s.Done("floe");
        }

        /// <summary>A channel buoy: a drum of a float on a ballast stem, over it a lattice tower with a radar reflector, a small lantern and a topmark. can: the mark for one side of the lane, or else the cone for the other.</summary>
        static Mesh Buoy(bool can, out Mesh trim)
        {
            var s = new Sculpt();
            var g = new Sculpt();
            s.Lathe(new[] { new Vector2(0f, -0.95f), new Vector2(1.15f, -0.9f), new Vector2(1.45f, -0.6f), new Vector2(1.45f, -0.16f) }, 18, Vector3.zero, Quaternion.identity);
            s.Lathe(new[] { new Vector2(1.45f, 0.2f), new Vector2(1.45f, 0.42f), new Vector2(1.2f, 0.6f), new Vector2(0f, 0.66f) }, 18, Vector3.zero, Quaternion.identity);
            g.Lathe(new[] { new Vector2(1.45f, -0.16f), new Vector2(1.47f, -0.12f), new Vector2(1.47f, 0.16f), new Vector2(1.45f, 0.2f) }, 18, Vector3.zero, Quaternion.identity);
            s.Lathe(new[] { new Vector2(0.24f, -0.9f), new Vector2(0.2f, -3.2f), new Vector2(0.55f, -3.3f), new Vector2(0.6f, -4.1f), new Vector2(0f, -4.3f) }, 12, Vector3.zero, Quaternion.identity);
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, k * 90f + 45f, 0f), n = Quaternion.Euler(0f, k * 90f + 135f, 0f);
                Vector3 Leg(Quaternion at, float y) => at * new Vector3(Mathf.Lerp(0.95f, 0.34f, (y - 0.6f) / 3f), y, 0f);
                s.Beam(Leg(q, 0.6f), Leg(q, 3.6f), 0.1f);
                for (int b = 0; b < 3; b++) s.Beam(Leg(q, 0.6f + b), Leg(n, 1.6f + b), 0.05f).Beam(Leg(q, 1.6f + b), Leg(n, 1.6f + b), 0.06f);
                // Eyes to lift it by, and a cell panel on every face of the tower.
                s.Lathe(new[] { new Vector2(0.12f, -0.04f), new Vector2(0.2f, 0f), new Vector2(0.12f, 0.04f) }, 8, q * new Vector3(1.25f, 0.7f, 0f), q * Quaternion.Euler(90f, 0f, 0f));
                Quaternion f = Quaternion.Euler(0f, k * 90f, 0f);
                g.Box(f * new Vector3(0.72f, 1.25f, 0f), new Vector3(0.05f, 0.8f, 0.7f), f * Quaternion.Euler(0f, 0f, 12f));
            }
            // The reflector: three plates crossed square to one another.
            s.Box(new Vector3(0f, 2.75f, 0f), new Vector3(0.62f, 0.62f, 0.03f), Quaternion.Euler(0f, 45f, 45f)).Box(new Vector3(0f, 2.75f, 0f), new Vector3(0.03f, 0.62f, 0.62f), Quaternion.Euler(45f, 0f, 45f)).Box(new Vector3(0f, 2.75f, 0f), new Vector3(0.62f, 0.03f, 0.62f), Quaternion.Euler(45f, 45f, 0f));
            s.Lathe(new[] { new Vector2(0f, 3.58f), new Vector2(0.48f, 3.6f), new Vector2(0.48f, 3.68f), new Vector2(0.2f, 3.72f), new Vector2(0.2f, 3.84f) }, 12, Vector3.zero, Quaternion.identity);
            s.Lathe(new[] { new Vector2(0.24f, 4.18f), new Vector2(0.24f, 4.26f), new Vector2(0.05f, 4.32f), new Vector2(0.05f, 4.7f) }, 10, Vector3.zero, Quaternion.identity);
            if (can) g.Lathe(new[] { new Vector2(0f, 4.6f), new Vector2(0.36f, 4.6f), new Vector2(0.36f, 5.3f), new Vector2(0f, 5.3f) }, 12, Vector3.zero, Quaternion.identity);
            else g.Lathe(new[] { new Vector2(0f, 4.6f), new Vector2(0.44f, 4.6f), new Vector2(0f, 5.4f) }, 12, Vector3.zero, Quaternion.identity);
            trim = g.Done("buoy-trim");
            return s.Done("buoy");
        }

        /// <summary>Great loose bergs, well over and under the sheets, turning as they go by.</summary>
        void Bergs()
        {
            for (int i = 0; i < 26; i++)
            {
                float size = Random.Range(1.6f, 3.4f) * (i % 5 == 0 ? 2f : 1f), y = (i % 2 == 0 ? 1f : -1f) * Random.Range(25f, 38f), x = Random.Range(-62f, 62f);
                Vector3 full = new Vector3(size, size * 0.7f, size * 1.25f);
                Transform t = Part(transform, "Berg", Stones.Mesh(1f, 1, 0.34f, i % 6), ice[i % Shades], Vector3.zero, Random.insideUnitSphere * 180f, full);
                Grow(t, Stream(t, new Vector3(x, y, Back + (i + 0.5f) * Span / 26f), Random.insideUnitSphere * 22f), full, Random.Range(0f, 15f));
            }
        }

        // ---------------------------------------------------------------- far off

        const float Radius = 150f, Cap = 51f;
        const int Around0 = 112, Out = 56, TexW = 1024, TexH = 512;
        static readonly Vector3 Centre = new Vector3(18f, -181f, 112f), Eye = new Vector3(0f, 0f, Tunnel.CameraZ);
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BaseColor = Shader.PropertyToID("_BaseColor");
        Mesh face, air;
        Vector3[] normals;
        Material weather;
        Texture2D map;
        byte[] tone;
        float turned;

        void Planet()
        {
            planet = Node("Planet", Vector3.zero);
            // Only the cap that can be seen, facing the camera; the weather slides over it, so its light stays put.
            Vector3 to = (Eye - Centre).normalized, axis = new Vector3(0.93f, 0.2f, 0.3f).normalized;
            Vector3 across = Vector3.Cross(axis, to).normalized, front = Vector3.Cross(across, axis);
            Quaternion q = Quaternion.FromToRotation(Vector3.up, to);
            int n = (Around0 + 1) * (Out + 1);
            var v = new Vector3[n];
            var uv = new Vector2[n];
            normals = new Vector3[n];
            var idx = new int[Around0 * Out * 6];
            for (int r = 0, i = 0, k = 0; r <= Out; r++)
                for (int a = 0; a <= Around0; a++, i++)
                {
                    float t = Mathf.Pow(r / (float)Out, 0.8f) * Cap * Mathf.Deg2Rad, b = a * Tunnel.TwoPi / Around0;
                    Vector3 d = q * new Vector3(Mathf.Sin(t) * Mathf.Cos(b), Mathf.Cos(t), Mathf.Sin(t) * Mathf.Sin(b));
                    normals[i] = d;
                    v[i] = d * Radius;
                    uv[i] = new Vector2(Mathf.Atan2(Vector3.Dot(d, across), Vector3.Dot(d, front)) / Mathf.PI, Mathf.Asin(Vector3.Dot(d, axis)) / (Mathf.PI * 0.75f) + 0.5f);
                    if (r == Out || a == Around0) continue;
                    int m = i + Around0 + 1;
                    idx[k++] = i; idx[k++] = m; idx[k++] = i + 1;
                    idx[k++] = i + 1; idx[k++] = m; idx[k++] = m + 1;
                }
            face = new Mesh { name = "planet", vertices = v, uv = uv, triangles = idx };
            weather = Vertexed("Materials/sky-vertex-00", OverVeil);
            map = new Texture2D(TexW, TexH, TextureFormat.RGBA32, true) { name = "weather", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            weather.SetTexture(BaseMap, map);
            Weather();
            MeshKit.Make("Face", face, weather, planet);

            // Its air: a glow standing off the edge of the disc, brightest where the sun is.
            float dist = (Eye - Centre).magnitude, limb = Mathf.Acos(Radius / dist);
            var av = new Vector3[(Around0 + 1) * 3];
            var ac = new Color[av.Length];
            var auv = new Vector2[av.Length];
            var ai = new int[Around0 * 12];
            for (int a = 0, k = 0; a <= Around0; a++)
            {
                float b = a * Tunnel.TwoPi / Around0;
                Vector3 d = q * new Vector3(Mathf.Sin(limb) * Mathf.Cos(b), Mathf.Cos(limb), Mathf.Sin(limb) * Mathf.Sin(b));
                float lit = Mathf.Clamp01(Vector3.Dot(d, Sun) + 0.35f);
                for (int r = 0; r < 3; r++)
                {
                    int i = a * 3 + r;
                    av[i] = d * (Radius * (r == 0 ? 0.985f : r == 1 ? 1.006f : 1.05f));
                    float s = r == 0 ? 0f : r == 1 ? lit : 0f;
                    ac[i] = new Color(1f, 1f, 1f, s);
                    auv[i] = Vector2.one * 0.5f;
                    if (r == 2 || a == Around0) continue;
                    ai[k++] = i; ai[k++] = i + 1; ai[k++] = i + 3;
                    ai[k++] = i + 1; ai[k++] = i + 4; ai[k++] = i + 3;
                }
            }
            air = new Mesh { name = "air", vertices = av, colors = ac, uv = auv, triangles = ai };
            airGlow = Look.Particle(1f);
            airGlow.SetFloat("_Cull", 0f);
            airGlow.renderQueue = OverVeil + 5;
            MeshKit.Make("Air", air, airGlow, planet);
        }
        Material airGlow;
        static readonly Vector3 Sun = new Vector3(-0.72f, 0.6f, -0.34f).normalized;

        static Material Vertexed(string source, int queue)
        {
            Material from = Resources.Load<Material>(source);
            var m = new Material(from != null ? from : Look.Glow(Color.white, 1f)) { name = "planet", renderQueue = queue };
            m.SetColor(BaseColor, Color.white);
            return m;
        }

        /// <summary>The cloud bands as one number a point, 0 the deepest cloud and 1 the highest; Dress gives them colours. It repeats along u.</summary>
        void Weather()
        {
            tone = new byte[TexW * TexH];
            var spots = new Vector4[9];      // u, v, size, turn
            for (int i = 0; i < spots.Length; i++) spots[i] = new Vector4((i * 0.381f + 0.1f) % 1f, 0.2f + 0.6f * ((i * 0.618f + 0.5f) % 1f), i == 0 ? 0.085f : Random.Range(0.018f, 0.04f), i % 2 == 0 ? 5.5f : -5f);
            for (int y = 0, at = 0; y < TexH; y++)
                for (int x = 0; x < TexW; x++, at++)
                {
                    float u = x / (float)TexW, v = y / (float)TexH, white = 0f;
                    foreach (Vector4 s in spots)
                    {
                        float du = Mathf.Repeat(u - s.x + 0.5f, 1f) - 0.5f, dv = (v - s.y) * 0.75f, r = Mathf.Sqrt(du * du * 0.4f + dv * dv) / s.z;
                        if (r >= 1f) continue;
                        // Wound up toward the middle.
                        float k = 1f - r, w = k * k * s.w, c = Mathf.Cos(w), n = Mathf.Sin(w), p = du * 0.63f;
                        float pu = p * c - dv * n, pv = p * n + dv * c;
                        u = s.x + pu / 0.63f;
                        v = s.y + pv / 0.75f;
                        white = Mathf.SmoothStep(0f, 1f, k * 1.6f) * (0.55f + 0.45f * Mathf.Sin(r * 16f + Mathf.Atan2(pv, pu)));
                        break;
                    }
                    float curl = Noise(u, v * 14f, 10, 1) + 0.5f * Noise(u, v * 30f, 26, 2) + 0.25f * Noise(u, v * 64f, 60, 3) - 0.875f;
                    float b = v + curl * 0.028f;
                    float t = 0.62f * Noise(0f, b * 19f, 1, 4) + 0.38f * Noise(0f, b * 47f, 1, 5);
                    t = Mathf.Lerp(t, Noise(u, b * 90f, 7, 6), 0.32f);
                    t += (Noise(u, b * 40f, 90, 7) - 0.5f) * 0.2f;
                    t = Mathf.Lerp((t - 0.5f) * 1.95f + 0.5f, 0.98f, white * 0.8f);
                    tone[at] = (byte)(Mathf.Clamp01(t) * 255f);
                }
        }

        /// <summary>Smooth noise that repeats every 1 of u, with cells across.</summary>
        static float Noise(float u, float y, int cells, int seed)
        {
            float x = u * cells;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int a = ((xi % cells) + cells) % cells, b = (a + 1) % cells;
            return Mathf.Lerp(Mathf.Lerp(Hash(a, yi, seed), Hash(b, yi, seed), fx), Mathf.Lerp(Hash(a, yi + 1, seed), Hash(b, yi + 1, seed), fx), fy);
        }

        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        // ---------------------------------------------------------------- colour and motion

        protected override void Dress(Theme t)
        {
            if (planet == null) Planet();
            Choose(t);
            base.Dress(t);
            Color deep = Color.Lerp(t.Rock * 0.22f, t.Fog, 0.5f), low = Color.Lerp(t.Rock * 0.5f, Shift(t.Accent, -0.04f, 1.1f, 0.4f), 0.5f);
            Color mid = Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.8f, high = Color.Lerp(t.Rock, t.Accent, 0.65f), top = Color.Lerp(t.Accent, Color.white, 0.6f);
            var ramp = new Color32[256];
            for (int i = 0; i < 256; i++)
            {
                float k = i / 255f * 4f;
                Color c = k < 1f ? Color.Lerp(deep, low, k) : k < 2f ? Color.Lerp(low, mid, k - 1f) : k < 3f ? Color.Lerp(mid, high, k - 2f) : Color.Lerp(high, top, k - 3f);
                c.a = 1f;
                ramp[i] = c;
            }
            var px = new Color32[tone.Length];
            for (int i = 0; i < px.Length; i++) px[i] = ramp[tone[i]];
            map.SetPixels32(px);
            map.Apply(true);

            var shade = new Color[normals.Length];
            for (int i = 0; i < shade.Length; i++)
            {
                Vector3 n = normals[i], p = Centre + n * Radius;
                float day = Mathf.Clamp01((Vector3.Dot(n, Sun) + 0.12f) / 1.12f), rim = 1f - Mathf.Clamp01(Vector3.Dot(n, (Eye - p).normalized));
                Color c = Color.Lerp(Color.Lerp(Color.white, t.Accent, 0.6f), Color.white, day * 2f) * (0.03f + 0.85f * day) * (1f - 0.35f * rim);
                // The fog takes its share by distance, up to all of it: give the far side that much more to start with.
                float left = Mathf.Clamp(1f - Mathf.InverseLerp(t.FogStart, t.FogEnd, p.z - Eye.z), 0.1f, 1f);
                c /= left;
                c.a = 1f;
                shade[i] = c;
            }
            face.colors = shade;
            airGlow.SetColor(BaseColor, Color.Lerp(t.Accent, Color.Lerp(t.Fog, Color.white, 0.5f), 0.5f) * 1.6f);
            glow.SetColor(BaseColor, t.Accent * 0.9f);
        }

        protected override void Move(float dt, float speed)
        {
            // Both sheets tip as one about the lane, a little farther round with every row, so they twist away ahead.
            float table = 13f * Mathf.Sin(Clock * 0.33f);
            for (int i = 0; i < Rows; i++)
            {
                Rest(rows[i], Quaternion.Euler(0f, 0f, table + 15f * Mathf.Sin(i * Tunnel.TwoPi / Rows + Clock * 0.21f)));
                for (int k = 0; k < 2; k++)
                {
                    // The lamps flash in turn, running away up the lane: this way.
                    float beat = Mathf.Repeat(Clock * 0.9f - i / 5f, 1f);
                    lamps[i * 2 + k].localScale = Vector3.one * (0.9f + 2.6f * Mathf.Exp(-beat * 6f));
                }
            }
            foreach (Sprout s in sprouts)
            {
                if (!Shows(s.On.Home, s.On.Pos.z)) continue;
                float g = Mathf.Clamp01((Born - s.Late - s.On.Pos.z) / Grown);
                g = g * g * (3f - 2f * g);
                if (g == s.Size) continue;
                if ((g > 0f) != (s.Size > 0f) || s.Size < 0f) s.T.gameObject.SetActive(g > 0f);
                s.Size = g;
                s.T.localScale = s.Full * g;
            }
            Beyond(dt);
            planet.localPosition = Centre + Rail.Bend(Centre.z) * 0.8f;
            turned = Mathf.Repeat(turned + dt * (0.004f + speed * 0.00022f), 1f);
            weather.SetTextureOffset(BaseMap, new Vector2(turned, 0f));
        }

        void OnDestroy()
        {
            Destroy(face); Destroy(air); Destroy(map); Destroy(weather); Destroy(airGlow); Destroy(glow);
        }
    }
}
