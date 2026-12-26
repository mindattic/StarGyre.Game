using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// An open sea of cloud with no ground under it (RSG-T231). Stage 50 is where four storms meet: the sea heaves, thunderheads
    /// stand up out of it lit from within, and broken pieces of four worlds go by, each still carrying its own weather. Ahead
    /// the Weather Mast rises through the cloud with the four worlds close behind it, and draws the lightning; the ice and the
    /// fire that lie past it are in StormSeaDistricts.cs. Stage 89 is the
    /// dead calm inside one storm: a bright, rippled floor, slabs of street and roof and stair hanging where they were left, the
    /// eyewall standing round it all like a stadium, turning, and one shaft of light with a whole city block hung in it.
    /// </summary>
    public sealed partial class StormSea : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<StormSea>(Scenery.StormSea, new Biome
        {
            FogStart = 50f, FogEnd = 215f, Natural = Kin.Rock, Beams = Kin.Truss, Open = true, Room = 34f,
            Round = new Surrounds.Place { Banks = 18, Thick = 0.24f, Size = 44f, Tint = 0.2f, From = 195f, To = 345f }
        }, (89, new Biome
        {
            FogStart = 70f, FogEnd = 300f, Natural = Kin.Tower, Beams = Kin.Truss, Open = true, Room = 34f,
            Round = new Surrounds.Place { Banks = 6, Thick = 0.1f, Size = 40f, Pale = 0.5f, From = 220f, To = 320f }
        }));

        const float Period = Span * 0.5f;

        enum World { Ice, Sand, Fire, Green }

        sealed class Head { public Item It; public District In; public MeshRenderer Deep, Lit, Near; public float Flash, Next; }
        sealed class Soft { public Item It; public District In; public MeshRenderer R; public float Strength, Gain = 1f; public int Hue; }
        sealed class Weather { public World Of; public Transform[] Bits; public int Seed; public float Wide; }
        sealed class Set
        {
            public bool Calm;
            public District[] Run;
            public readonly List<GameObject> All = new List<GameObject>();
            public readonly List<Soft> Cards = new List<Soft>();
            public readonly List<Head> Heads = new List<Head>();
            public readonly List<Weather> Weathers = new List<Weather>();
            public readonly List<Transform> Bolts = new List<Transform>();
            public readonly List<KeyValuePair<MeshRenderer, float>> Shafts = new List<KeyValuePair<MeshRenderer, float>>();
            public readonly List<MeshRenderer> Banks = new List<MeshRenderer>();
            public Length Sea;
            public Vector3[] Still;
            public Transform End, Wall;
            public MeshRenderer Glow;
        }
        readonly Dictionary<bool, Set> sets = new Dictionary<bool, Set>();
        Set now;
        Material cloud, glow, disc, ray, sea, head, rock, dark, iron, trim, lamp;
        readonly Material[] land = new Material[4], bit = new Material[4];
        Material road, walk, wall, glassy, paint, line, pale;
        readonly Color[] hue = new Color[5];
        Color bright, shade;
        float strike, next, flash;
        int bolt;

        // ---------------------------------------------------------------- colours

        /// <summary>Each world's own colour, drawn toward the stage's stone so that the four of them share one light.</summary>
        static Color Of(World w, Theme t)
        {
            Color c = w == World.Ice ? new Color(0.62f, 0.78f, 0.92f) : w == World.Sand ? new Color(0.86f, 0.64f, 0.34f) : w == World.Fire ? new Color(0.9f, 0.32f, 0.14f) : new Color(0.36f, 0.62f, 0.3f);
            return Color.Lerp(c, t.Rock, 0.3f);
        }

        protected override void Raise()
        {
            cloud = Look.Cloud(Color.white, false);
            glow = Look.Cloud(Color.white, true);
            disc = Look.Cloud(Color.white, false);
            disc.SetTexture("_BaseMap", Texture2D.whiteTexture);
            ray = Look.Halo(Color.white, 1f);
        }

        protected override void Dress(Theme t)
        {
            bool calm = t.Stage == 89;
            if (!sets.TryGetValue(calm, out now))
            {
                sets[calm] = now = new Set { Calm = calm };
                int first = transform.childCount;
                if (calm) Eye(); else now.Run = Course();
                Then(() => { for (int i = first; i < transform.childCount; i++) now.All.Add(transform.GetChild(i).gameObject); });
            }
            foreach (Set s in sets.Values) foreach (GameObject g in s.All) g.SetActive(s == now);
            Take(now.Run, t);
            base.Dress(t);
            for (int i = 0; i < 4; i++) hue[i] = Of((World)i, t) * 0.85f;
            hue[4] = calm ? Color.Lerp(t.Rock, Color.white, 0.55f) : Color.Lerp(t.Fog, t.Rock, 0.45f);
            bright = Color.Lerp(t.Accent, Color.white, 0.3f);
            shade = Color.Lerp(t.Fog, t.Rock, 0.7f) * 2.1f;
            strike = 9f; next = 2.5f; flash = 0f;
        }

        // ---------------------------------------------------------------- cloud

        /// <summary>A sheet of points, smooth all over, seen from the side given.</summary>
        static Mesh Sheet(int across, int along, Func<int, int, Vector3> at, Vector3 toward)
        {
            var v = new Vector3[(across + 1) * (along + 1)];
            var t = new int[across * along * 6];
            for (int r = 0; r <= along; r++) for (int c = 0; c <= across; c++) v[r * (across + 1) + c] = at(c, r);
            bool turn = Vector3.Dot(Vector3.Cross(v[1] - v[0], v[across + 1] - v[0]), toward) < 0f;
            int n = 0;
            for (int r = 0; r < along; r++)
                for (int c = 0; c < across; c++)
                {
                    int a = r * (across + 1) + c, b = a + 1, d = a + across + 1, e = d + 1;
                    t[n++] = a; t[n++] = turn ? d : b; t[n++] = turn ? b : d;
                    t[n++] = b; t[n++] = turn ? d : e; t[n++] = turn ? e : d;
                }
            var m = new Mesh { name = "cloud sheet", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, triangles = t };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Rounded heads of cloud, packed together: sharp in the creases and smooth on the swells. 0 to 1.</summary>
        static float Billow(float x, float z, int turns)
        {
            float u = z / Period * Tunnel.TwoPi;
            float a = Mathf.Abs(Mathf.Sin(x * 0.075f + 1.3f * Mathf.Sin(u * 2f) + u * turns)), b = Mathf.Abs(Mathf.Sin(x * 0.17f - u * 5f + 1.1f * Mathf.Sin(x * 0.06f + u * 3f))), c = Mathf.Abs(Mathf.Sin(x * 0.38f + u * 9f + 2f * Mathf.Sin(u * 4f)));
            // Rounded off in the creases, which would otherwise catch the light in thin lines.
            float Soft(float v) => (Mathf.Sqrt(v * v + 0.09f) - 0.3f) * 1.345f;
            return 0.6f * Soft(a) + 0.32f * Soft(b) + 0.08f * Soft(c);
        }

        void Floor(float half, int across, int rows, Material m, float drift, Func<float, float, float> high)
        {
            float step = Period / rows;
            Mesh mesh = Sheet(across, Mathf.CeilToInt((Span + Period) / step), (c, r) =>
            {
                // Close together under the lane and wide apart at the edges.
                float k = c * 2f / across - 1f, x = half * Mathf.Sign(k) * (0.45f * Mathf.Abs(k) + 0.55f * k * k);
                return new Vector3(x, high(x, r % rows * step), Back + r * step);
            }, Vector3.up);
            now.Sea = Lay("Cloud Sea", mesh, m, Period, drift);
            now.Still = (Vector3[])now.Sea.Rest.Clone();
            // It is always far below the ring, so nothing need look for the ship in it.
            mesh.bounds = new Bounds(new Vector3(0f, -364f, 80f), new Vector3(900f, 700f, 700f));
        }

        /// <summary>
        /// Soft cards of cloud joined into one mesh and drawn in the order they are put in. Each is dark underneath and bright
        /// on top toward the light, which comes from the right as it does on the worlds.
        /// </summary>
        sealed class Puffs
        {
            static readonly Color Under = new Color(0.1f, 0.085f, 0.14f), Over = new Color(1f, 0.96f, 0.92f);
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Vector4> on = new List<Vector4>();       // each corner's place on its own card, without which it is drawn as a plain square
            readonly List<Vector4> its = new List<Vector4>();
            readonly List<Color> tint = new List<Color>();
            readonly List<int> tris = new List<int>();

            /// <summary>dark and light: how bright its foot and its crown are, 0 to 1. The full clouds are picks 1 and 2.</summary>
            public void Add(float x, float y, float wide, float high, float roll, int pick, float dark, float light, float alpha)
            {
                Mesh card = Look.CloudCard(pick);
                Quaternion turn = Quaternion.Euler(0f, 0f, roll);
                int first = v.Count;
                foreach (Vector3 c in card.vertices)
                {
                    Vector3 o = turn * new Vector3(c.x * wide, c.y * high, 0f);
                    v.Add(new Vector3(x, y, 0f) + o);
                    Color t = Color.Lerp(Under, Over, Mathf.LerpUnclamped(dark, light, 0.42f + 0.7f * o.y / high + 0.2f * o.x / wide));
                    t.a = alpha;
                    tint.Add(t);
                }
                uv.AddRange(card.uv);
                card.GetUVs(1, its);
                foreach (Vector4 c in its) on.Add(new Vector4(c.x, c.y, c.z + first * 0.61f, 1f));
                foreach (int i in card.triangles) tris.Add(first + i);
            }

            public MeshRenderer On(Transform parent, string name, Material m, float z)
            {
                var mesh = new Mesh { name = "cloud" };
                mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, on); mesh.SetColors(tint); mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                return MeshKit.Child(parent, name, mesh, m, new Vector3(0f, 0f, z), Vector3.zero).GetComponent<MeshRenderer>();
            }
        }

        void Card(Item on, Transform t, float strength, int tint) => now.Cards.Add(new Soft { It = on, In = Making, R = t.GetComponent<MeshRenderer>(), Strength = strength, Hue = tint });

        // ---------------------------------------------------------------- broken ground

        /// <summary>
        /// A piece torn out of a world: a flat top and a ragged root under it, cut to the same broken edge. No part of it is
        /// farther out from its middle than wide. square 1 makes it a slab of street rather than a round of earth.
        /// </summary>
        static void Torn(Sculpt root, Sculpt top, float wide, float deep, int seed, int sides = 12, float square = 0f)
        {
            float[] down = { 0f, 0.16f, 0.42f, 0.72f, 1f }, size = { 1f, 0.94f, 0.68f, 0.4f, 0.1f };
            Vector3 P(int r, int k)
            {
                k %= sides;
                float a = (k + 0.4f * Hash(k, seed)) * Tunnel.TwoPi / sides, box = Mathf.Lerp(1f, 0.72f / Mathf.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a))), square);
                float w = wide * Mathf.Min(1f, box) * size[r] * (0.78f + 0.22f * Hash(k * 7 + r, seed + 1));
                return new Vector3(Mathf.Cos(a) * w, -deep * down[r] * (0.75f + 0.25f * Hash(k * 3 + r, seed + 2)), Mathf.Sin(a) * w);
            }
            for (int k = 0; k < sides; k++)
            {
                for (int r = 0; r + 1 < down.Length; r++)
                {
                    Vector3 mid = (P(r, k) + P(r + 1, k + 1)) * 0.5f;
                    root.Face(P(r, k), P(r, k + 1), P(r + 1, k + 1), P(r + 1, k), new Vector3(mid.x, -1.5f, mid.z));
                }
                Vector3 a = P(0, k), b = P(0, k + 1);
                top.Face(a * 0.02f, a, b, b * 0.02f, Vector3.up);
            }
        }

        void Paints()
        {
            rock = Solid(t => t.Rock * 0.42f, 0.07f, Surface.Rock, 9f);
            dark = Solid(t => Color.Lerp(t.Rock * 0.25f, t.Background, 0.4f), 0.05f, Surface.Rock, 9f);
            iron = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.32f, 0.36f), 0.6f) * 0.4f, 0.05f, Surface.Plate, 5f);
        }

        // ---------------------------------------------------------------- stage 50: four storms meeting

        async void Meeting()
        {
            Paints();
            sea = Solid(t => Color.Lerp(t.Fog, t.Rock, 0.62f) * 0.9f, 0.3f);
            sea.SetFloat("_Smoothness", 0f);
            trim = Solid(t => Color.Lerp(t.Rock, new Color(0.7f, 0.62f, 0.5f), 0.5f) * 0.5f, 0.07f, Surface.Stone, 6f);
            land[0] = Solid(t => Of(World.Ice, t) * 0.42f, 0.12f, Surface.Ice, 8f);
            land[1] = Solid(t => Of(World.Sand, t) * 0.5f, 0.1f, Surface.Sand, 8f);
            land[2] = Solid(t => Of(World.Fire, t) * 0.24f, 0.08f, Surface.Rock, 6f);
            land[3] = Solid(t => Of(World.Green, t) * 0.42f, 0.09f, Surface.Hide, 6f);
            bit[0] = Shine(t => Color.Lerp(Of(World.Ice, t), Color.white, 0.5f));
            bit[1] = Shine(t => Of(World.Sand, t) * 0.8f);
            bit[2] = Shine(t => Color.Lerp(Of(World.Fire, t), new Color(1f, 0.6f, 0.2f), 0.5f) * 2f);
            bit[3] = Shine(t => Color.Lerp(Of(World.Green, t), new Color(0.6f, 0.9f, 0.6f), 0.4f) * 0.8f);
            Floor(150f, 72, 52, sea, 1.5f, (x, z) =>
            {
                // Low under the lane, and heaped higher the farther out you look.
                float far = Mathf.Clamp01((Mathf.Abs(x) - 14f) / 90f);
                return -25f + 5.4f * Billow(x, z, 1) + 26f * far * Billow(x + 40f, z, 2);
            });
            await Slices.Breath;
            for (int i = 0; i < Towers; i++) Passing(i);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Fragment(i);
            Scud(24);
            Wind();
        }

        const int Towers = 5;

        /// <summary>
        /// A thunderhead: a dark heart, heads boiling up round it, and the anvil it spreads into, all blown one way. It is in
        /// two halves with its lightning between them, so that it is lit from inside.
        /// </summary>
        Head Thunderhead(Transform t, int i, float high)
        {
            float lean = 0.2f * (Hash(i, 30) - 0.5f);
            float Mid(float y) => lean * y + 3f * Mathf.Sin(y * 0.11f + i * 2f);
            Puffs deep = new Puffs(), lit = new Puffs(), near = new Puffs();
            for (int k = 0; k < 6; k++)
            {
                float u = k / 5f;
                deep.Add(Mid(high * u), 6f + high * 0.8f * u, 19f - 6f * u, 17f - 3f * u, 90f * k + 40f * i, 1, 0f, 0.3f, 1f);
            }
            for (int k = 0; k < 7; k++)
            {
                float far = k * 3 % 7 - 2.2f, off = Mathf.Abs(far);
                deep.Add(Mid(high) + 9.5f * far, high - 1f + 0.54f * far - 0.7f * off + 2f * Hash(i, k + 20), 17f - 1.6f * off, 8.5f - 1.2f * off, 10f * (Hash(i, k + 25) - 0.5f), k % 2 == 0 ? 1 : 2, 0.1f, 1f - 0.06f * off, 0.9f);
            }
            // From the top down, so that each head stands in front of the dark foot of the one above.
            const int heads = 20;
            for (int k = 0; k < heads; k++)
            {
                float u = 1f - k / (heads - 1f), y = 1f + high * 0.92f * u, swing = Mathf.Sin(k * 2.4f + i), r = (11.5f - 4f * u) * (0.7f + 0.6f * Hash(i * 9 + k, 11));
                (k % 5 < 2 ? deep : near).Add(Mid(y) + (15f - 8f * u + 3.5f * Mathf.Sin(u * 9f + i)) * swing, y, r * 1.25f, r * 1.1f, 50f * (Hash(i * 9 + k, 12) - 0.5f), k % 3 == 0 ? 2 : 1, 0f, (0.4f + 0.6f * u) * (0.78f + 0.22f * swing), 0.95f);
            }
            for (int k = 0; k < 3; k++) near.Add(-17f + 17f * k, 1f, 22f, 9f, 6f * (Hash(i, k + 40) - 0.5f), 2 - k, 0f, 0.3f, 0.9f);
            for (int k = 0; k < 4; k++) lit.Add(Mid(high * 0.45f) + 7f * Mathf.Sin(k * 2f + i), high * (0.2f + 0.17f * k), 15f, 13f, 70f * k, k % 2, 1f, 1f, 0.8f);
            // Far enough apart in depth that they are always drawn back to front.
            var one = new Head { In = Making, Deep = deep.On(t, "Far Side", cloud, 6f), Lit = lit.On(t, "Lightning", glow, 0f), Near = near.On(t, "Near Side", cloud, -6f), Next = 1f + 5f * Hash(i, 31) };
            now.Heads.Add(one);
            return one;
        }

        /// <summary>One you fly past.</summary>
        void Passing(int i)
        {
            Transform t = Node("Thunderhead", Vector3.zero);
            Head one = Thunderhead(t, i, 46f + 20f * Hash(i, 2));
            one.It = Stream(t, new Vector3((i % 2 * 2f - 1f) * (44f + 22f * Hash(i, 1)), -24f, Back + (i + 0.5f) * Span / Towers));
        }

        /// <summary>One that stands on the horizon with the mast, always in sight.</summary>
        void Standing(Transform end, int i, Vector3 foot, float high, float size)
        {
            Transform t = Joint(end, foot);
            t.name = "Standing Thunderhead";
            t.localScale = new Vector3(size, size, 1f);
            Thunderhead(t, i, high).Next = 0.8f + 1.3f * (i % 3);
        }

        /// <summary>A piece of one of the four worlds, with what lived on it and the weather it brought.</summary>
        void Fragment(int i)
        {
            var of = (World)(i % 4);
            int w = (int)of;
            float wide = 4.2f + 2.6f * Hash(i, 40), deep = wide * (1.1f + 0.4f * Hash(i, 41));
            float a = new[] { 0.25f, 2.75f, -0.45f, 3.6f, 0.75f, 2.35f, -0.15f, 3.25f, -0.7f, 3.85f, 0.5f, 2.6f }[i];
            Transform t = Node("Ground", Vector3.zero);
            Sculpt root = new Sculpt(), top = new Sculpt(), on = new Sculpt(), lit = new Sculpt();
            Torn(root, top, wide, deep, i * 11 + 50);
            for (int k = 0; k < 7; k++)
            {
                float b = 6.28f * Hash(i * 7 + k, 42), r = wide * 0.62f * Hash(i * 7 + k, 43), s = 0.6f + Hash(i * 7 + k, 44);
                var round = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                Vector3 at = round * r;
                if (of == World.Ice)
                {
                    // Blades of ice above, icicles off the broken edge.
                    var lean = new Vector3(at.x * 0.25f, 2.2f * s + 0.8f, at.z * 0.25f);
                    on.Tube(new[] { at - Vector3.up * 0.3f, at + lean * 0.7f, at + lean }, new[] { 0.55f * s, 0.42f * s, 0f }, 6);
                    Vector3 edge = round * (wide * 0.72f) + Vector3.down * (deep * 0.15f);
                    on.Tube(new[] { edge, edge + Vector3.down * (0.8f + 2f * s) }, new[] { 0.28f, 0f }, 5);
                }
                else if (of == World.Sand)
                {
                    // Dunes, and the stumps of a colonnade standing out of them.
                    if (k < 3) { on.Lump(at + Vector3.up * 0.1f, new Vector3(1.9f, 0.7f * s, 1.3f), Quaternion.Euler(0f, 40f, 0f), 0.04f, 10, 5); continue; }
                    float up = 0.8f + 1.7f * s;
                    lit.Tube(new[] { at, at + Vector3.up * up }, new[] { 0.42f, 0.36f }, 9).Box(at + Vector3.up * 0.1f, new Vector3(1.15f, 0.3f, 1.15f));
                    if (k % 2 == 0) lit.Box(at + Vector3.up * (up + 0.14f), new Vector3(1.1f, 0.28f, 1.1f));
                }
                else if (of == World.Fire)
                {
                    // Slag heaps, and the melt showing in cracks over the top and down the root.
                    if (k < 3) on.Tube(new[] { at - Vector3.up * 0.2f, at + Vector3.up * 0.9f * s, at + Vector3.up * 1.5f * s }, new[] { 1.4f * s, 0.7f * s, 0.34f * s }, 8);
                    Vector3 lift = Vector3.up * 0.04f, rim = round * (wide * 0.82f), elbow = rim * 0.6f + new Vector3(0.4f * s, 0f, -0.3f * s), low = rim * 0.92f + Vector3.down * (deep * 0.3f);
                    lit.Beam(at * 0.3f + lift, elbow + lift, 0.14f).Beam(elbow + lift, rim + lift, 0.18f).Beam(rim, low, 0.24f).Beam(low, rim * 0.55f + Vector3.down * (deep * 0.62f), 0.2f);
                }
                else
                {
                    // Broad-leaved trees, and creepers let down off the edge.
                    if (k < 4)
                    {
                        Vector3 crown = at + new Vector3(0.3f * s, 1.6f + 1.4f * s, 0f);
                        lit.Tube(new[] { at, at + Vector3.up * s, crown }, new[] { 0.24f, 0.17f, 0.1f }, 6);
                        for (int l = 0; l < 6; l++)
                        {
                            float f = l * 1.047f + k;
                            var o = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
                            Vector3 x = new Vector3(-o.z, 0f, o.x) * 0.36f, arch = Vector3.up * 0.3f;
                            on.Sheet(crown, crown + o * 0.9f + x + arch, crown + o * 1.9f - Vector3.up * 0.5f, crown + o * 0.9f - x + arch);
                        }
                    }
                    Vector3 lip = round * (wide * 0.8f);
                    on.Tube(new[] { lip * 0.92f, lip + Vector3.down * 0.6f, lip * 0.98f + Vector3.down * (1.6f + s), lip * 1.02f + Vector3.down * (2.6f + 2.4f * s) }, new[] { 0.12f, 0.13f, 0.1f, 0f }, 4);
                }
            }
            MeshKit.Child(t, "Root", root.Done("torn root"), of == World.Fire ? dark : of == World.Ice ? land[0] : rock, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Top", top.Done("torn top"), land[w], Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Growth", on.Done("growth"), of == World.Fire ? dark : land[w], Vector3.zero, Vector3.zero);
            if (of != World.Ice) MeshKit.Child(t, "Trim", lit.Done("trim"), of == World.Sand ? trim : of == World.Fire ? bit[2] : rock, Vector3.zero, Vector3.zero);
            t.localRotation = Quaternion.Euler(24f * (Hash(i, 45) - 0.5f), 360f * Hash(i, 46), 24f * (Hash(i, 47) - 0.5f));
            Transform frame = Node(of + " Fragment", Vector3.zero);
            t.SetParent(frame, false);
            // One above the lane hangs its root down toward it, so they all keep that much farther out.
            Item it = Stream(frame, Around(a, 15.5f + wide * 1.7f + 9f * Hash(i, 48), Back + (i + 0.5f) * Span / 12f));
            // Its own storm, streaming off it down the wind.
            var one = new Weather { Of = of, Bits = new Transform[9], Seed = i, Wide = wide };
            for (int k = 0; k < one.Bits.Length; k++) one.Bits[k] = Part(frame, "Weather", MeshKit.Octa(0.5f, 0.5f, 0.5f), bit[w], Vector3.zero, Vector3.zero, Vector3.zero);
            now.Weathers.Add(one);
            Card(it, Part(frame, "Trail", Look.CloudCard(i), cloud, new Vector3(1.2f, of == World.Fire ? 3f : -deep * 0.7f, wide), new Vector3(0f, 0f, -30f), new Vector3(wide * 1.3f, wide * 0.8f, 1f)), 0.42f, w);
        }

        /// <summary>Rags of cloud: over the crests, out at the sides, and never across the way.</summary>
        void Scud(int count)
        {
            for (int i = 0; i < count; i++)
            {
                bool low = i % 3 != 0;
                float size = low ? 9f + 6f * Hash(i, 60) : 7f + 4f * Hash(i, 60), x = low ? Mathf.Lerp(-52f, 52f, Hash(i, 61)) : (i % 2 * 2f - 1f) * (26f + 14f * Hash(i, 61)), y = low ? -19f - size * 0.18f + 0.12f * Mathf.Abs(x) : Mathf.Lerp(-6f, 20f, Hash(i, 62));
                Transform t = Part(transform, "Scud", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, (now.Calm ? 4f : 24f) * (Hash(i, 63) - 0.5f)), new Vector3(size, size * (now.Calm ? 0.16f : 0.36f), 1f));
                Item it = Stream(t, new Vector3(x, y, Back + (i + 0.5f) * Span / count), default, now.Calm || low ? 1f : 1.15f + 0.3f * Hash(i, 64));
                Card(it, t, now.Calm ? 0.28f : low ? 0.42f : 0.26f, i % 5 == 0 && !now.Calm ? i / 5 % 4 : 4);
            }
        }

        void Wind()
        {
            Mesh streak = MeshKit.Octa(0.5f, 0.5f, 0.5f);
            for (int i = 0; i < 44; i++)
                Stream("Wind", streak, bit[i % 4 == 2 ? 1 : i % 4], Around(6.283f * Hash(i, 70), 13f + 12f * Hash(i, 71), Back + (i + Hash(i, 72)) * Span / 44f), new Vector3(12f, 24f, 0f), new Vector3(0.05f, 0.05f, 2.4f + 2.5f * Hash(i, 73)), default, 1.7f + 0.8f * Hash(i, 74));
        }

        /// <summary>The Weather Mast: three guyed stages of lattice standing up out of the cloud, before the four worlds it was built to keep.</summary>
        void Mast()
        {
            Transform end = now.End = Node("Weather Mast", Vector3.zero);
            Material black = Distant(t => Color.Lerp(t.Background, t.Fog, 0.18f) * 0.75f), steel = Distant(t => Color.Lerp(t.Background, t.Rock, 0.6f) * 0.75f), edge = Distant(t => Color.Lerp(t.Rock, t.Accent, 0.55f) * 0.95f);
            Material hot = Distant(t => Color.Lerp(t.Accent, Color.white, 0.6f) * 2.2f), small = Distant(t => t.Accent * 1.5f);
            Sculpt s = new Sculpt(), lit = new Sculpt(), solid = new Sculpt(), lamps = new Sculpt();
            float[] foot = { -30f, 8f, 40f }, tip = { 8f, 40f, 68f }, wide = { 6.4f, 4.4f, 2.7f }, thin = { 4.4f, 2.7f, 1f };
            for (int g = 0; g < 3; g++)
            {
                const int cells = 7;
                int stage = g;
                float bar = 0.55f - 0.12f * g;
                Vector3 Leg(int cell, int c)
                {
                    float u = cell / (float)cells, a = c * Mathf.PI * 0.5f + 0.5f, r = Mathf.Lerp(wide[stage], thin[stage], u);
                    return new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(foot[stage], tip[stage], u), Mathf.Sin(a) * r);
                }
                for (int k = 0; k < cells; k++)
                    for (int c = 0; c < 4; c++)
                    {
                        (c == 0 ? lit : s).Beam(Leg(k, c), Leg(k + 1, c), bar * 1.5f);
                        s.Beam(Leg(k, c), Leg(k + 1, c + 1), bar * 0.6f).Beam(Leg(k, c + 1), Leg(k + 1, c), bar * 0.6f).Beam(Leg(k + 1, c), Leg(k + 1, c + 1), bar * 0.7f);
                    }
                // The gallery at each stage: decks, instrument housings, dishes, and guys running down into the cloud.
                float at = tip[g], w = thin[g] + 5.4f - 1.5f * g, arm = w + 7f - 1.4f * g;
                solid.Lathe(new[] { new Vector2(thin[g], -2.4f), new Vector2(w * 0.7f, -1.4f), new Vector2(w, 0f), new Vector2(w, 0.8f), new Vector2(w * 0.8f, 0.9f), new Vector2(w * 0.72f, 3.4f), new Vector2(w * 0.4f, 4.2f), new Vector2(0f, 4.4f) }, 12, new Vector3(0f, at, 0f), Quaternion.identity);
                lit.Lathe(new[] { new Vector2(w + 0.1f, 0.9f), new Vector2(w + 0.1f, 1.3f) }, 12, new Vector3(0f, at, 0f), Quaternion.identity);
                for (int k = 0; k < 8; k++) lamps.Box(new Vector3(w * (-0.6f + 0.17f * k), at + 2.3f, -w * 0.8f), new Vector3(0.45f, 0.5f, 0.2f));
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Beam(new Vector3(e * w * 0.9f, at, 0f), new Vector3(e * (38f + 9f * g), -34f, 2f), 0.22f).Beam(new Vector3(e * w * 0.7f, at, -2f), new Vector3(e * (20f + 7f * g), -34f, -12f), 0.2f);
                    solid.Beam(new Vector3(e * w * 0.8f, at + 2f, 0f), new Vector3(e * arm, at + 4.6f, 0f), 0.6f);
                    solid.Lathe(new[] { new Vector2(0f, 0f), new Vector2(1.6f, 0.4f), new Vector2(2.7f, 1.5f) }, 12, new Vector3(e * arm, at + 4.8f, 0f), Quaternion.Euler(-50f, 0f, -e * 40f));
                    lamps.Box(new Vector3(e * arm, at + 4f, -0.8f), Vector3.one * 0.7f);
                }
            }
            s.Beam(new Vector3(0f, 70f, 0f), new Vector3(0f, 86f, 0f), 0.6f);
            for (int k = 0; k < 3; k++) s.Beam(new Vector3(-3f + 0.7f * k, 74f + 3.4f * k, 0f), new Vector3(3f - 0.7f * k, 74f + 3.4f * k, 0f), 0.3f);
            MeshKit.Child(end, "Lattice", s.Done("mast"), black, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Lit Edge", lit.Done("mast edge"), edge, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Galleries", solid.Done("mast galleries"), steel, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Lamps", lamps.Done("mast lamps"), small, Vector3.zero, Vector3.zero);

            // The worlds, far off in the haze behind it: one so big that the cloud hides half of it, one hardly more than a moon.
            Planet(end, World.Sand, new Vector3(70f, 32f, 46f), 54f, 0.95f);
            Planet(end, World.Green, new Vector3(-92f, 2f, 42f), 32f, 0.75f);
            Planet(end, World.Ice, new Vector3(-36f, 57f, 38f), 14f, 0.95f);
            Planet(end, World.Fire, new Vector3(-24f, 25f, 32f), 7.5f, 0.75f);
            // Under each the weather it is losing, leaning in toward the mast.
            for (int w = 0; w < 4; w++)
            {
                float x = new[] { -38f, 40f, -21f, -58f }[w], top = new[] { 46f, 20f, 16f, 4f }[w];
                for (int k = 0; k < 3; k++)
                    Card(null, Part(end, "Weather Column", Look.CloudCard(w + k), cloud, new Vector3(x + (x < 0f ? 3f : -3f) * k, Mathf.Lerp(top, -22f, (k + 0.5f) / 3f), 14f - k), new Vector3(0f, 0f, x < 0f ? 24f : -24f), new Vector3(8f + 2f * k, 15f, 1f)), 0.3f, w);
            }
            // Cloud between the worlds and the mast: great banks over their feet, and streamers drawn across their faces.
            Puffs banks = new Puffs(), feet = new Puffs();
            foreach (Vector4 c in new[] { new Vector4(96f, 38f, 34f, 5f), new Vector4(46f, 14f, 30f, 3.6f), new Vector4(-88f, 14f, 32f, 4.4f), new Vector4(-44f, 55f, 20f, 2.4f), new Vector4(-20f, 21f, 12f, 1.8f) })
                banks.Add(c.x, c.y, c.z, c.w, 5f * Mathf.Sin(c.x), 2, 0.15f, 0.8f, 0.7f);
            for (int k = 0; k < 16; k++)
            {
                float x = -120f + 16f * (k * 7 % 16), far = Mathf.Abs(x) / 120f, big = 15f + 9f * Hash(k, 87);
                banks.Add(x, -17f + 24f * far * Hash(k, 88) + 4f * Hash(k, 89), big * 1.4f, big * 0.8f, 30f * (Hash(k, 90) - 0.5f), k % 3 == 0 ? 2 : 1, 0f, 0.45f + 0.5f * Hash(k, 91), 0.95f);
            }
            for (int k = 0; k < 14; k++)
                feet.Add(-104f + 16f * (k * 5 % 14), -27f + 5f * Hash(k, 80), 19f, 9f + 3f * Hash(k, 81), 16f * (Hash(k, 82) - 0.5f), k % 3 == 0 ? 2 : 1, 0f, 0.6f, 0.95f);
            now.Banks.Add(banks.On(end, "Banks", cloud, 24f));
            Standing(end, 21, new Vector3(-54f, -24f, 12f), 62f, 1.15f);
            Standing(end, 22, new Vector3(37f, -24f, 10f), 44f, 1f);
            Standing(end, 24, new Vector3(108f, -24f, 14f), 66f, 1.3f);
            now.Banks.Add(feet.On(end, "Foot", cloud, -9f));
            // The strikes it takes.
            for (int b = 0; b < 4; b++)
            {
                var z = new Sculpt();
                Vector3 from = new Vector3(0f, b == 3 ? 41f : 86f, -1f), to = new Vector3(new[] { -34f, 28f, 8f, 46f }[b], 112f, 6f), p = from;
                for (int k = 1; k <= 9; k++)
                {
                    int id = b * 10 + k;
                    Vector3 q = Vector3.Lerp(from, to, k / 9f);
                    if (k < 9) q += new Vector3(6f * (Hash(id, 83) - 0.5f), 4f * (Hash(id, 84) - 0.5f), 0f);
                    z.Beam(p, q, 0.55f);
                    if (k % 3 == 1) { Vector3 f = q + new Vector3(18f * (Hash(id, 85) - 0.5f), -7f, 0f); z.Beam(q, f, 0.28f).Beam(f, f + new Vector3(2f * (Hash(id, 86) - 0.5f), -5f, 0f), 0.16f); }
                    p = q;
                }
                now.Bolts.Add(MeshKit.Child(end, "Bolt", z.Done("bolt"), hot, Vector3.zero, Vector3.zero).transform);
            }
            now.Glow = Part(end, "Struck", Look.HaloCard, ray, new Vector3(0f, 74f, -6f), Vector3.zero, new Vector3(70f, 70f, 1f)).GetComponent<MeshRenderer>();
            Shaft("Break In The Cloud", new Vector3(4f, 6f, 34f), new Vector3(210f, 90f, 1f), 0.24f);
        }

        void Shaft(string name, Vector3 at, Vector3 size, float strength, float roll = 0f)
            => now.Shafts.Add(new KeyValuePair<MeshRenderer, float>(Part(now.End, name, Look.HaloCard, ray, at, new Vector3(0f, 0f, roll), size).GetComponent<MeshRenderer>(), strength));

        /// <summary>One of the four worlds, a long way off: lit from the right, its dark side and its foot lost in the haze.</summary>
        void Planet(Transform on, World w, Vector3 at, float r, float clear)
        {
            const int across = 96, down = 72;
            Quaternion tip = Quaternion.Euler(0f, 0f, 24f * (int)w - 30f);
            Vector3 sun = new Vector3(0.62f, 0.3f, -0.72f).normalized;
            var tint = new List<Color>();
            Mesh face = Sheet(across, down, (k, i) =>
            {
                float a = (i + 0.1f) * Mathf.PI / (down + 0.2f), b = Mathf.PI + k * Mathf.PI / across;
                Vector3 n = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)), o = tip * n;
                // Bands on the sand world, broken plains on the others, and the melt in the seams of the burning one.
                float plain = w == World.Sand ? 0.5f + 0.3f * Mathf.Sin(n.y * 17f + 1.4f * Mathf.Sin(n.x * 4f)) + 0.2f * Mathf.Sin(n.y * 41f + 2f * Mathf.Sin(n.x * 3f + 1f))
                    : 0.5f + 0.35f * Mathf.Sin(n.x * 6f + 2f * Mathf.Sin(n.y * 5f + (int)w)) * Mathf.Cos(n.y * 7f + 1.7f * Mathf.Sin(n.x * 7f)) + 0.15f * Mathf.Sin(n.x * 19f + 3f * Mathf.Sin(n.y * 13f));
                float day = Mathf.Clamp01(Vector3.Dot(o, sun) * 1.1f + 0.1f), lit = day * (0.45f + 0.4f * plain);
                if (w == World.Fire) lit = 0.55f * lit + 0.6f * Mathf.Exp(-(plain - 0.5f) * (plain - 0.5f) * 260f);
                tint.Add(new Color(lit, lit, lit, Mathf.SmoothStep(0f, 1f, -o.z * 4f) * Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0f, 1f, day * 2f)) * Ease(-0.95f, 0.1f, o.y)));
                return o;
            }, tip * Vector3.up);
            face.SetColors(tint);
            face.SetUVs(0, new Vector2[tint.Count]);
            Card(null, Part(on, w + " World", face, disc, at, Vector3.zero, new Vector3(r, r, r * 0.15f)), clear, (int)w);
            now.Cards[now.Cards.Count - 1].Gain = 1.75f;       // the haze takes half of it
        }

        // ---------------------------------------------------------------- stage 89: the calm inside

        void Eye()
        {
            Paints();
            // Drawn after the veil, so the floor runs bright all the way to the wall that stands on it.
            sea = SkyDome.Keep(Solid(t => Color.Lerp(t.Rock, t.Accent, 0.5f) * 0.7f, 0.2f));
            head = SkyDome.Keep(Solid(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.72f, 0.22f));
            road = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.3f, 0.33f), 0.7f) * 0.45f, 0.06f, Surface.Stone, 14f);
            walk = Solid(t => Color.Lerp(t.Rock, Color.white, 0.15f) * 0.5f, 0.07f, Surface.Stone, 5f);
            wall = Solid(t => Color.Lerp(t.Rock, new Color(0.55f, 0.5f, 0.46f), 0.4f) * 0.52f, 0.07f, Surface.Stone, 8f);
            glassy = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.4f) * 0.55f, 0.08f, Surface.Windows, 9f);
            paint = Solid(t => Color.Lerp(t.Rock, new Color(0.7f, 0.25f, 0.2f), 0.5f) * 0.5f, 0.07f, Surface.Plate, 6f);
            line = Solid(t => Color.Lerp(t.Rock, Color.white, 0.6f) * 0.62f, 0.12f);
            pale = Solid(t => Color.Lerp(t.Accent, t.Rock, 0.3f) * 0.8f, 0.3f);
            lamp = Shine(t => Color.Lerp(t.Accent, t.Rock, 0.2f) * 1.1f);
            Floor(240f, 60, 44, sea, 0f, (x, z) =>
            {
                float u = z / Period * Tunnel.TwoPi;
                // Ripples run out in long curved lines, and only that.
                return -22f + 0.5f * Mathf.Sin(u * 11f + 0.0022f * x * x) + 0.8f * Mathf.Sin(x * 0.09f + 1.2f * Mathf.Sin(u)) + 0.4f * Mathf.Sin(u * 3f + x * 0.05f);
            });
            for (int i = 0; i < 14; i++) Slab(i);
            for (int i = 0; i < 40; i++) Dropped(i);
            Scud(16);
            Eyewall();
            Column();
        }

        /// <summary>One hung thing's parts, a mesh for each material.</summary>
        sealed class Pile
        {
            readonly Dictionary<Material, Sculpt> by = new Dictionary<Material, Sculpt>();
            public Sculpt this[Material m] => by.TryGetValue(m, out Sculpt s) ? s : by[m] = new Sculpt();
            public void On(Transform t) { foreach (var kv in by) MeshKit.Child(t, t.name, kv.Value.Done("hung slab"), kv.Key, Vector3.zero, Vector3.zero); }
        }

        /// <summary>A slab of the city where the storm let go of it: a crossing, a roof, a flight of stairs, a corner of a building.</summary>
        void Slab(int i)
        {
            float a = Mathf.Lerp(-0.75f, 0.95f, Hash(i, 101));
            if (i % 2 == 0) a = Mathf.PI - a;
            Transform t = Node(new[] { "Street", "Roof", "Stair", "Corner" }[i % 4], Vector3.zero);
            var p = new Pile();
            float wide = 5.4f + 1.6f * Hash(i, 100);
            switch (i % 4)
            {
                case 0: Street(p, wide, i); break;
                case 1: Roof(p, wide * 0.6f, i); break;
                case 2: Stair(p); break;
                default: Corner(p, i); break;
            }
            p.On(t);
            t.localRotation = Quaternion.Euler(46f * (Hash(i, 140) - 0.5f), 360f * Hash(i, 141), 46f * (Hash(i, 142) - 0.5f));
            // Far enough out that no corner of it comes near the ring, whichever way it lies.
            Stream(t, Around(a, 21.5f + 16f * Hash(i, 143) * Hash(i, 144), Back + (i + 0.5f) * Span / 14f), new Vector3(0f, i % 2 == 0 ? 0.5f : -0.5f, 0f));
        }

        void Street(Pile p, float wide, int seed)
        {
            Torn(p[rock], p[road], wide, 2.8f, seed * 9 + 200, 14, 0.8f);
            float h = wide * 0.6f;
            for (int e = -1; e <= 1; e += 2)
            {
                p[walk].Box(new Vector3(e * h * 0.8f, 0.12f, 0f), new Vector3(h * 0.4f, 0.3f, h * 1.6f));
                // Lamp standards, one bent over.
                Vector3 foot = new Vector3(e * h * 0.7f, 0.2f, e * h * 0.45f), top = foot + new Vector3(e < 0 ? 0f : 0.8f, 3.6f, 0f), arm = top + new Vector3(-e * 1.1f, 0.25f, 0f);
                p[iron].Tube(new[] { foot, top, arm }, new[] { 0.12f, 0.08f, 0.06f }, 6).Box(foot + Vector3.up * 0.2f, new Vector3(0.4f, 0.5f, 0.4f));
                p[lamp].Box(arm + Vector3.down * 0.08f, new Vector3(0.5f, 0.1f, 0.24f));
            }
            for (int k = -2; k <= 2; k++) p[line].Box(new Vector3(0f, 0.05f, k * h * 0.36f), new Vector3(0.16f, 0.03f, h * 0.2f));
            Car(p, new Vector3(h * 0.3f, 0.08f, -h * 0.25f), 4f);
            // Broken mains hanging from under it.
            for (int k = 0; k < 3; k++)
            {
                var at = new Vector3(h * (-0.7f + 0.6f * k), -0.9f, -h * 0.75f);
                p[iron].Tube(new[] { at, at + new Vector3(0f, -0.1f, -h * 0.25f), at + new Vector3(0.1f, -0.9f - 0.5f * k, -h * 0.32f) }, new[] { 0.2f, 0.2f, 0.17f }, 7);
            }
        }

        void Car(Pile p, Vector3 at, float yaw)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            p[paint].Box(at + new Vector3(0f, 0.42f, 0f), new Vector3(1.4f, 0.42f, 3.1f), q).Box(at + new Vector3(0f, 0.7f, -0.1f), new Vector3(1.24f, 0.2f, 2f), q).Box(at + new Vector3(0f, 1.02f, -0.15f), new Vector3(1.1f, 0.1f, 1.3f), q);
            p[glassy].Box(at + new Vector3(0f, 0.88f, -0.15f), new Vector3(1.12f, 0.24f, 1.5f), q);
            for (int e = -1; e <= 1; e += 2)
                for (int f = -1; f <= 1; f += 2) p[iron].Tube(new[] { at + new Vector3(e * 0.56f, 0.24f, f * 0.95f), at + new Vector3(e * 0.74f, 0.24f, f * 0.95f) }, new[] { 0.26f, 0.26f }, 9);
        }

        /// <summary>A roof with a storey still under it.</summary>
        void Roof(Pile p, float h, int seed)
        {
            p[glassy].Box(new Vector3(0f, -1.6f, 0f), new Vector3(h * 1.8f, 3f, h * 1.6f));
            p[walk].Box(Vector3.zero, new Vector3(h * 1.96f, 0.4f, h * 1.76f));
            for (int k = 0; k < 9; k++) p[rock].Lump(new Vector3((Hash(seed, k + 102) - 0.5f) * h * 1.5f, -3.2f, (Hash(seed, k + 112) - 0.5f) * h * 1.3f), new Vector3(1.1f, 0.5f + 0.6f * Hash(seed, k + 122), 1f), Quaternion.Euler(0f, 40f * k, 0f), 0.25f, 7, 4);
            for (int e = -1; e <= 1; e += 2) p[wall].Box(new Vector3(e * h * 0.94f, 0.5f, 0f), new Vector3(0.24f, 0.7f, h * 1.76f)).Box(new Vector3(0f, 0.5f, e * h * 0.84f), new Vector3(h * 1.9f, 0.7f, 0.24f));
            // Tank on its legs, the stair head, ducts and a mast.
            var tank = new Vector3(-h * 0.45f, 1.5f, h * 0.25f);
            p[paint].Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.95f, 0f), new Vector2(0.95f, 1.6f), new Vector2(0f, 2.2f) }, 12, tank, Quaternion.identity);
            for (int k = 0; k < 4; k++) { float b = k * Mathf.PI / 2f + 0.78f; var o = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)); p[iron].Beam(tank + o + Vector3.down * 1.4f, tank + o * 0.7f, 0.12f); }
            var stair = new Vector3(h * 0.45f, 1.1f, h * 0.35f);
            p[wall].Box(stair, new Vector3(1.8f, 1.9f, 1.7f)).Box(stair + Vector3.up, new Vector3(2.1f, 0.18f, 2f));
            var duct = new Vector3(h * 0.1f, 0.5f, -h * 0.4f);
            p[iron].Box(stair + new Vector3(0f, -0.2f, -0.88f), new Vector3(0.8f, 1.4f, 0.08f)).Box(duct, new Vector3(2.4f, 0.6f, 0.7f)).Box(duct + new Vector3(-1f, 0.4f, 0f), new Vector3(0.6f, 0.9f, 0.6f)).Beam(new Vector3(h * 0.7f, 0.2f, -h * 0.5f), new Vector3(h * 0.74f, 3.8f, -h * 0.5f), 0.08f);
        }

        /// <summary>A flight between two landings, its rails still on it.</summary>
        void Stair(Pile p)
        {
            for (int k = 0; k < 12; k++) p[walk].Box(new Vector3(0f, -2.4f + 0.42f * k, -3.3f + 0.55f * k), new Vector3(3f, 0.42f, 0.62f));
            p[wall].Box(new Vector3(0f, -0.55f, 0.1f), new Vector3(2.7f, 0.5f, 7.6f), Quaternion.Euler(-37.4f, 0f, 0f));
            p[walk].Box(new Vector3(0f, -2.7f, -4.6f), new Vector3(3.6f, 0.5f, 2.2f)).Box(new Vector3(0f, 2.5f, 4.2f), new Vector3(3.6f, 0.5f, 2.2f));
            for (int e = -1; e <= 1; e += 2)
            {
                float x = e * 1.42f;
                p[iron].Beam(new Vector3(x, -1f, -3.6f), new Vector3(x, 3.8f, 3.3f), 0.1f).Beam(new Vector3(x, 3.8f, 3.3f), new Vector3(x, 3.8f, 5.1f), 0.1f);
                for (int k = 0; k < 7; k++) p[iron].Beam(new Vector3(x, -2.2f + 0.74f * k, -3.4f + 1.05f * k), new Vector3(x, -0.9f + 0.74f * k, -3.4f + 1.05f * k), 0.06f);
                p[rock].Lump(new Vector3(e * 0.8f, -3.1f, -5f), new Vector3(1.1f, 0.6f, 0.9f), Quaternion.Euler(0f, 50f * e, 0f), 0.25f, 7, 4).Lump(new Vector3(e * 0.7f, 2.1f, 5f), new Vector3(1f, 0.5f, 0.8f), Quaternion.Euler(0f, 30f * e, 0f), 0.25f, 7, 4);
            }
        }

        /// <summary>Three floors of a corner, open at the back where the rest tore away.</summary>
        void Corner(Pile p, int seed)
        {
            for (int f = 0; f < 4; f++)
            {
                float y = -3.6f + 2.6f * f, cut = 0.5f * f * Hash(seed, 130);
                p[walk].Box(new Vector3(cut * 0.3f, y, 0f), new Vector3(6.4f - cut, 0.32f, 6f - cut));
                if (f == 3) break;
                for (int k = 0; k < 4; k++)
                {
                    float at = 1.7f * k;
                    p[wall].Box(new Vector3(-2.6f + at, y + 1.3f, -2.8f), new Vector3(0.6f, 2.4f, 0.34f)).Box(new Vector3(-2.95f, y + 1.3f, -2.4f + at), new Vector3(0.34f, 2.4f, 0.6f));
                    if (k < 3) p[glassy].Box(new Vector3(-1.75f + at, y + 1.4f, -2.74f), new Vector3(1.1f, 1.7f, 0.1f)).Box(new Vector3(-2.9f, y + 1.4f, -1.55f + at), new Vector3(0.1f, 1.7f, 1.1f));
                }
                p[wall].Box(new Vector3(0f, y + 0.4f, -2.8f), new Vector3(6f, 0.6f, 0.3f)).Box(new Vector3(-2.95f, y + 0.4f, 0f), new Vector3(0.3f, 0.6f, 5.8f));
                for (int k = 0; k < 3; k++) p[iron].Beam(new Vector3(2.8f - cut, y + 0.1f, -1.8f + 1.7f * k), new Vector3(3.5f + 0.5f * Hash(k, f), y - 0.2f + 0.5f * Hash(f, k), -1.8f + 1.7f * k), 0.08f);
                p[paint].Box(new Vector3(0.6f, y + 0.6f, 0.4f), new Vector3(1.6f, 0.7f, 0.8f));
            }
            p[wall].Box(new Vector3(-0.2f, 4.7f, -2.8f), new Vector3(6.2f, 0.9f, 0.4f)).Box(new Vector3(-2.95f, 4.7f, 0f), new Vector3(0.4f, 0.9f, 5.9f));
        }

        /// <summary>Small things that were let go of and have not landed: panes, a glass, bricks, sheets of paper.</summary>
        void Dropped(int i)
        {
            var s = new Sculpt();
            int kind = i % 4;
            if (kind == 0) s.Box(Vector3.zero, new Vector3(0.7f, 0.05f, 0.95f)).Sheet(new Vector3(0.5f, 0.1f, 0f), new Vector3(0.95f, 0.16f, 0.2f), new Vector3(0.8f, 0.1f, 0.6f), new Vector3(0.5f, 0.1f, 0.5f));
            else if (kind == 1) s.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.17f, 0f), new Vector2(0.25f, 0.6f) }, 9, Vector3.zero, Quaternion.identity);
            else if (kind == 2) s.Box(Vector3.zero, new Vector3(0.5f, 0.25f, 0.28f)).Box(new Vector3(0.6f, 0.3f, 0.2f), new Vector3(0.45f, 0.24f, 0.26f), Quaternion.Euler(20f, 40f, 10f)).Box(new Vector3(-0.3f, 0.5f, -0.4f), new Vector3(0.3f, 0.2f, 0.26f), Quaternion.Euler(50f, 10f, 30f));
            else s.Sheet(new Vector3(-0.3f, 0f, -0.4f), new Vector3(0.3f, 0.08f, -0.4f), new Vector3(0.3f, 0f, 0.4f), new Vector3(-0.3f, 0.12f, 0.4f)).Sheet(new Vector3(0.4f, 0.5f, 0f), new Vector3(0.9f, 0.62f, 0.1f), new Vector3(0.8f, 0.5f, 0.8f), new Vector3(0.3f, 0.6f, 0.7f));
            Transform t = MeshKit.Make("Dropped", s.Done("dropped"), kind == 2 ? wall : pale).transform;
            t.localRotation = Quaternion.Euler(360f * Hash(i, 151), 360f * Hash(i, 152), 0f);
            Stream(t, Around(6.283f * Hash(i, 150), 14f + 7f * Hash(i, 153), Back + (i + 0.5f) * Span / 40f), new Vector3(1.5f, 2f, 0f));
        }

        /// <summary>The storm outside, seen from within: a stadium of cloud that leans away in tiers and turns slowly round you.</summary>
        void Eyewall()
        {
            const int across = 150, up = 26;
            Mesh m = Sheet(across, up, (c, r) =>
            {
                float a = c % across * Tunnel.TwoPi / across, u = r / (float)up;
                // Tiers wound a little like a thread, each bulging over the one below.
                float tier = Mathf.Abs(Mathf.Sin(u * 13f + a * 2f + 0.5f * Mathf.Sin(a * 5f))), puff = 0.6f * Mathf.Abs(Mathf.Sin(a * 17f + 2f * Mathf.Sin(u * 9f + a * 3f))) + 0.4f * Mathf.Abs(Mathf.Sin(a * 31f + u * 14f));
                float far = 158f + 34f * u * u - 7f * tier - 8f * puff;
                return new Vector3(Mathf.Sin(a) * far, -34f + 150f * u + 3f * Mathf.Sin(a * 4f), Mathf.Cos(a) * far);
            }, Vector3.back);
            // Where the sheet closes on itself its two edges are lit as one.
            Vector3[] n = m.normals;
            for (int r = 0; r <= up; r++) { int a = r * (across + 1), b = a + across; n[a] = n[b] = (n[a] + n[b]).normalized; }
            m.normals = n;
            now.Wall = Node("Eyewall", new Vector3(0f, 0f, Tunnel.CameraZ));
            MeshKit.Child(now.Wall, "Eyewall", m, head, Vector3.zero, Vector3.zero);
        }

        /// <summary>The Column: one shaft of light down the middle of the eye, and a city block hanging whole in it.</summary>
        void Column()
        {
            Transform end = now.End = Node("Column", Vector3.zero);
            Transform block = Joint(end, new Vector3(0f, 2f, 0f));
            block.localRotation = Quaternion.Euler(-9f, 34f, 5f);
            Material Kept(Func<Theme, Color> mix, Surface s, float tile) => SkyDome.Keep(Solid(mix, 0.1f, s, tile));
            Material stone = Kept(t => Color.Lerp(t.Rock, new Color(0.5f, 0.45f, 0.42f), 0.3f) * 0.5f, Surface.Stone, 12f), under = Kept(t => Color.Lerp(t.Rock, t.Fog, 0.5f) * 0.36f, Surface.Rock, 14f), street = Kept(t => t.Rock * 0.5f, Surface.Stone, 9f);
            Material[] front = { Kept(t => Color.Lerp(t.Rock, t.Fog, 0.3f) * 0.6f, Surface.Windows, 12f), Kept(t => Color.Lerp(t.Rock, new Color(0.62f, 0.5f, 0.42f), 0.5f) * 0.55f, Surface.Windows, 9f) };
            Sculpt root = new Sculpt(), top = new Sculpt(), trims = new Sculpt(), bits = new Sculpt();
            var tower = new[] { new Sculpt(), new Sculpt() };
            Torn(root, top, 30f, 22f, 300, 18, 0.7f);
            for (int id = 0; id < 9; id++)
            {
                float w = 7.4f + 1.4f * Hash(id, 301), d = 7.2f + 1.4f * Hash(id, 302), h = id == 4 ? 46f : 11f + 21f * Hash(id, 303), y = 0f;
                var at = new Vector3((id / 3 - 1) * 11.4f, 0f, (id % 3 - 1) * 11.4f);
                // Each steps in as it goes up, with a cornice at every step.
                for (int k = 0; k < 3; k++)
                {
                    float part = h * new[] { 0.55f, 0.3f, 0.15f }[k], step = 1f - 0.22f * k;
                    tower[id % 2].Box(at + new Vector3(0f, y + part * 0.5f, 0f), new Vector3(w * step, part, d * step));
                    y += part;
                    trims.Box(at + new Vector3(0f, y, 0f), new Vector3(w * step + 0.7f, 0.7f, d * step + 0.7f));
                }
                trims.Box(at + new Vector3(0f, 0.9f, 0f), new Vector3(w + 0.8f, 1.6f, d + 0.8f)).Box(at + new Vector3(w * 0.1f, y + 1f, 0f), new Vector3(1.8f, 2f, 1.8f));
                if (id % 3 == 1) trims.Beam(at + new Vector3(0f, y, 0f), at + new Vector3(0f, y + 7f, 0f), 0.4f);
            }
            for (int i = 0; i < 26; i++)
            {
                // What broke off, still hanging below and beside it.
                float a = 6.283f * Hash(i, 304), r = 14f + 20f * Hash(i, 305), size = 0.6f + 1.9f * Hash(i, 306);
                bits.Lump(new Vector3(Mathf.Cos(a) * r, -8f - 24f * Hash(i, 307), Mathf.Sin(a) * r), new Vector3(size, size * 0.6f, size), Quaternion.Euler(50f * Hash(i, 308), 90f * i, 0f), 0.3f, 7, 5);
            }
            MeshKit.Child(block, "Root", root.Done("block root"), under, Vector3.zero, Vector3.zero);
            MeshKit.Child(block, "Street", top.Done("block street"), street, Vector3.zero, Vector3.zero);
            for (int k = 0; k < 2; k++) MeshKit.Child(block, "Towers", tower[k].Done("block towers"), front[k], Vector3.zero, Vector3.zero);
            MeshKit.Child(block, "Cornices", trims.Done("block trim"), stone, Vector3.zero, Vector3.zero);
            MeshKit.Child(block, "Broken", bits.Done("block bits"), under, Vector3.zero, Vector3.zero);
            Shaft("Light", new Vector3(0f, 44f, 26f), new Vector3(120f, 240f, 1f), 0.4f);
            Shaft("Light", new Vector3(2f, 44f, 25f), new Vector3(58f, 260f, 1f), 0.5f);
            Shaft("Light", new Vector3(-9f, 40f, -30f), new Vector3(20f, 230f, 1f), 0.16f, -2f);
            Shaft("Light", new Vector3(12f, 40f, -30f), new Vector3(13f, 230f, 1f), 0.14f, 2f);
            Shaft("Pool", new Vector3(0f, -19f, -32f), new Vector3(120f, 14f, 1f), 0.4f);
        }

        // ---------------------------------------------------------------- motion

        /// <summary>Soft things can't be hidden by distance: they come up out of nothing, and thin away as you reach them.</summary>
        static float Seen(float z) => Ease(116f, 70f, z) * Ease(-12f, 10f, z);

        protected override void Live(float dt, float speed)
        {
            foreach (Soft s in now.Cards)
            {
                Color c = (s.Hue == 4 && s.In != null ? Color.Lerp(s.In.Seen.Fog, s.In.Seen.Rock, 0.45f) : hue[s.Hue]) * s.Gain;
                c.a = s.Strength * (s.It == null ? Sight(s.In) : Seen(s.It.Pos.z));
                Look.Fade(s.R, c, Color.black, 0.999f);
            }
            foreach (var kv in now.Shafts) Look.Fade(kv.Key, bright * (kv.Value * First), Color.black, 0.999f);
            if (now.Run == null) Horizon(now.End, FarOff);
            if (now.Calm) { now.Wall.localRotation = Quaternion.Euler(0f, -1.6f * Clock, 0f); return; }
            if (Reaches(now.Run[0], out _, out _)) Swell();
            foreach (Weather w in now.Weathers) Blow(w);
            foreach (Head h in now.Heads)
            {
                h.Next -= dt;
                if (h.Next < 0f) { h.Next = 2.5f + 6f * UnityEngine.Random.value; h.Flash = 0.6f + 0.4f * UnityEngine.Random.value; }
                h.Flash = Mathf.Max(0f, h.Flash - 1.9f * dt);
                // It lights from inside, twice in quick succession, and dies away.
                float f = h.Flash * (0.6f + 0.4f * Mathf.Sin(h.Flash * 26f));
                float seen = h.It == null ? Sight(h.In) : Ease(165f, 112f, h.It.Pos.z) * Ease(-12f, 10f, h.It.Pos.z);
                // A little light always at work in it, and then the strike.
                f = Mathf.Max(f, 0.16f + 0.1f * Mathf.Sin(Clock * 1.7f + h.Next * 0.2f) * Mathf.Sin(Clock * 0.9f));
                Color shade = Color.Lerp(h.In.Seen.Fog, h.In.Seen.Rock, 0.7f) * 2.1f, bright = Color.Lerp(h.In.Seen.Accent, Color.white, 0.3f);
                Color far = Color.Lerp(shade, bright * 1.3f, 0.4f * f), near = Color.Lerp(shade, bright * 1.3f, 0.12f * f), inside = bright * f;
                far.a = near.a = seen;
                inside.a = 0.8f * seen;
                Look.Fade(h.Deep, far, Color.black, 0.999f);
                Look.Fade(h.Near, near, Color.black, 0.999f);
                Look.Fade(h.Lit, inside, Color.black, 0.999f);
                h.Lit.enabled = f > 0.01f;
            }
            Strike(dt);
            Elsewhere(dt);
        }

        /// <summary>A long swell goes through the cloud, slower than you fly.</summary>
        void Swell()
        {
            Vector3[] still = now.Still, rest = now.Sea.Rest;
            float last = float.NaN, up = 0f;
            for (int i = 0; i < still.Length; i++)
            {
                Vector3 v = still[i];
                if (v.z != last) { last = v.z; up = 1.1f * Mathf.Sin((v.z - Back) / Period * Tunnel.TwoPi * 3f + Clock * 0.7f); }
                rest[i] = new Vector3(v.x, v.y + up * (1f + 0.02f * Mathf.Abs(v.x)), v.z);
            }
        }

        void Blow(Weather w)
        {
            for (int k = 0; k < w.Bits.Length; k++)
            {
                float t = Mathf.Repeat(Clock * (w.Of == World.Green ? 0.9f : 0.42f) + Hash(k, w.Seed + 160), 1f), a = 6.283f * Hash(k, w.Seed + 161), r = w.Wide * (0.3f + 0.6f * Hash(k, w.Seed + 162));
                Vector3 at = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), size;
                switch (w.Of)
                {
                    case World.Ice: at += new Vector3(0.8f * Mathf.Sin(t * 7f + k), 2f - 7f * t, 5f * t); size = Vector3.one * 0.16f; break;
                    case World.Sand: at += new Vector3(0f, -0.5f - 8f * t * t, 5f * t); size = new Vector3(0.1f, 0.9f, 0.1f); break;
                    case World.Fire: at += new Vector3(0.6f * Mathf.Sin(t * 9f + k * 2f), 0.5f + 7f * t, 3f * t); size = Vector3.one * 0.17f; break;
                    default: at += new Vector3(0f, 3f - 12f * t, 2f * t); size = new Vector3(0.05f, 1.3f, 0.05f); break;
                }
                w.Bits[k].localPosition = at;
                w.Bits[k].localScale = size * (Ease(0f, 0.12f, t) * Ease(1f, 0.75f, t));
            }
        }

        /// <summary>The mast draws a strike every few seconds; the whole sky shows for a moment.</summary>
        void Strike(float dt)
        {
            float first = First;
            if (first > 0f) next -= dt;
            strike += dt;
            if (next <= 0f)
            {
                next = 3.2f + 3.5f * UnityEngine.Random.value;
                strike = 0f;
                flash = 1f;
                bolt = (bolt + UnityEngine.Random.Range(1, now.Bolts.Count)) % now.Bolts.Count;
                if (AudioHub.I != null) AudioHub.I.Play(Sfx.Thunder, 0.35f * first, 0.8f);
            }
            flash = Mathf.Max(0f, flash - 2.4f * dt);
            for (int i = 0; i < now.Bolts.Count; i++)
            {
                bool on = i == bolt && (strike < 0.09f || strike > 0.15f && strike < 0.3f);
                if (now.Bolts[i].gameObject.activeSelf != on) now.Bolts[i].gameObject.SetActive(on);
            }
            Look.Fade(now.Glow, bright * (0.8f * flash * first), Color.black, 0.999f);
            // Every bank round the mast shows its shape in the same moment.
            Color lit = Color.Lerp(shade * 0.85f, bright, 0.35f * flash);
            lit.a = 0.9f * first;
            foreach (MeshRenderer r in now.Banks) Look.Fade(r, lit, Color.black, 0.999f);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, bright * 0.6f, 0.16f * flash * Share(now.Run[0]));
        }
    }
}
