using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// A red gorge cut by a river of lava (RSG-T226, stage 44). The walls overhang, wide at the bottom where the river ate them
    /// and close where you fly, so it can be seen winding far ahead; a black tide mark shows where it stood higher, and the rock
    /// still burns at the foot. Natural arches stand over the bends. The people who fled here are camped on the ledges with
    /// everything they own, their lamps lit and lines strung over the gorge. Crust rides the river, tips and drowns; embers
    /// and loose stones hang on the hot air. At the head of it all the river comes over the rim of the world.
    /// Past the camps the river goes in under the rock, down the pipe it made for itself, and comes out in the caldera (RSG-T253,
    /// StoneRiverDistricts.cs).
    /// </summary>
    public sealed partial class StoneRiver : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<StoneRiver>(Scenery.StoneRiver, new Biome
        {
            FogStart = 34f, FogEnd = 160f, Natural = Kin.Rock, Beams = Kin.Rock, Room = 12f,
            Round = new Surrounds.Place { Ground = Surface.Rock, Y = -33f, Rough = 5f, Rise = 66f, Reach = 34f, Banks = 34, Thick = 0.3f, Size = 28f, Tint = 0.34f, From = 200f, To = 340f }
        });

        const int Sections = 11, Arches = 5, Plates = 26, Embers = 90, Stones = 22, CampCount = 6, Cones = 7;
        const float Long = Span / Sections, Keep = 14.2f, River = -24f, Flow = 0.22f;
        static readonly Color Fire = new Color(1f, 0.36f, 0.07f);

        // The materials, in the order the pieces are sorted: stone, darker stone, tops, undersides lit by the river, the tide mark, burning rock.
        const int Red = 0, Brown = 1, Top = 2, Lit = 3, Tide = 4, Hot = 5;
        Material[] rock;
        Material canvas, wood, rope, lantern, crust;
        readonly List<Item> plates = new List<Item>(), embers = new List<Item>(), stones = new List<Item>();
        readonly List<Vector3> stoneAt = new List<Vector3>();
        readonly List<float> emberSize = new List<float>();
        readonly List<Length> river = new List<Length>();
        readonly List<Veil> veils = new List<Veil>();
        District[] run;
        readonly Transform[] sheets = new Transform[3];
        static readonly int LightId = Shader.PropertyToID("_LightColor");

        protected override void Raise() => run = Course();

        // Whatever has fire under its skin: how bright its cracks are, and whose colours it takes.
        readonly List<(Material Skin, float Gain, District Home)> molten = new List<(Material, float, District)>();
        Material Burning(Func<Theme, Color> mix, float emission, float tile, float gain)
        {
            Material m = Solid(mix, emission, Surface.Molten, tile);
            molten.Add((m, gain, Making));
            return m;
        }

        /// <summary>The rock and the river's crust in the colours of whichever district is being made.</summary>
        void Quarry()
        {
            rock = new[]
            {
                Solid(t => t.Rock * 0.42f, 0.08f, Surface.Rock, 13f),
                Solid(t => Color.Lerp(t.Rock, t.Fog, 0.45f) * 0.42f, 0.08f, Surface.Rock, 10f),
                Solid(t => Color.Lerp(t.Rock, t.Fog, 0.7f) * 0.34f, 0.04f, Surface.Rock, 11f),
                Solid(t => Color.Lerp(t.Rock, Fire, 0.45f) * 0.46f, 0.55f, Surface.Rock, 11f),
                Solid(t => Color.Lerp(t.Rock, Color.black, 0.8f) * 0.4f, 0.1f, Surface.Rock, 8f),
                Burning(t => Color.Lerp(t.Rock, Color.black, 0.6f) * 0.4f, 0.1f, 10f, 1f),
            };
            crust = Burning(t => Color.Lerp(t.Rock, Color.black, 0.75f) * 0.36f, 0.12f, 7f, 1f);
        }

        async void Gorge()
        {
            Quarry();
            canvas = Solid(t => Color.Lerp(t.Rock, new Color(0.85f, 0.78f, 0.62f), 0.65f) * 0.42f, 0.2f, Surface.Sand, 5f);
            wood = Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.3f, 0.2f), 0.6f) * 0.5f, 0.1f, Surface.Stone, 3f);
            rope = Solid(t => Color.Lerp(t.Rock, new Color(0.7f, 0.6f, 0.45f), 0.6f) * 0.5f, 0.15f);
            lantern = Shine(t => t.Accent * 1.7f);

            await Slices.Breath;
            for (int i = 0; i < Sections; i++)
                for (int s = -1; s <= 1; s += 2)
                    Aim(Stream(Dressed("Gorge Wall", Wall(i, s)), new Vector3(0f, 0f, Back + (i + 0.5f) * Long)));
            await Slices.Breath;
            LayRiver(33f, 1f);
            Mesh[][] arch = { Arch(0), Arch(1), Arch(2) };
            for (int i = 0; i < Arches; i++)
            {
                await Slices.Breath;
                Transform t = Dressed("Stone Arch", arch[i % 3]);
                t.localRotation = Quaternion.Euler(0f, i * 29f % 44f - 22f, 0f);
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.55f) * Span / Arches)));
            }
            Camps();
            Crusts(Plates, 15f);
            Spatter(Cones, 19f, River - 0.3f);
            Sparks(Embers);
            LiftedStones();
        }

        Transform Dressed(string name, Mesh[] m)
        {
            Transform t = Node(name, Vector3.zero);
            for (int i = 0; i < m.Length; i++) if (m[i].vertexCount > 0) Part(t, name, m[i], rock[i], Vector3.zero, Vector3.zero, Vector3.one);
            return t;
        }

        /// <summary>Faces of rock, sorted by which way they look and how high they stand: the light here comes from below.</summary>
        sealed class Strata
        {
            readonly MeshKit[] kits = { new MeshKit(), new MeshKit(), new MeshKit(), new MeshKit(), new MeshKit(), new MeshKit() };
            public Mesh[] Done(string name) { var m = new Mesh[kits.Length]; for (int i = 0; i < m.Length; i++) m[i] = kits[i].Build(name); return m; }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, int as_ = -1)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(n, outward) < 0f) n = -n;
                float y = (a.y + b.y + c.y) / 3f;
                int m = as_ >= 0 ? as_ : y < -20.5f ? Hot : y < -13.5f + 1.2f * Mathf.Sin(a.z * 0.4f) ? Tide : n.y < -0.28f ? Lit : n.y > 0.5f ? Top : Mathf.Sin(y * 1.15f + 0.7f * Mathf.Sin(a.z * 0.2f)) > 0.15f ? Red : Brown;
                kits[m].Tri(a, b, c, outward);
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, int as_ = -1) { Tri(a, b, c, outward, as_); Tri(a, c, d, outward, as_); }

            /// <summary>A rough limb of rock along a path.</summary>
            public void Limb(Vector3[] p, float[] r, int sides, float rough, int seed)
            {
                Vector3[] last = null;
                for (int i = 0; i < p.Length; i++)
                {
                    Vector3 along = (p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]).normalized, side = Vector3.Cross(along, Vector3.forward).normalized, up = Vector3.Cross(side, along);
                    var ring = new Vector3[sides];
                    for (int k = 0; k < sides; k++)
                    {
                        float a = k * Tunnel.TwoPi / sides, w = r[i] * (1f + rough * (2f * Hash(i * 3 + seed, k * 5) - 1f));
                        ring[k] = p[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a) * 1.25f) * w;
                    }
                    if (last != null)
                        for (int k = 0; k < sides; k++)
                        {
                            int m = (k + 1) % sides;
                            Vector3 o = (ring[k] + ring[m] + last[k] + last[m]) * 0.25f - (p[i] + p[i - 1]) * 0.5f;
                            Quad(last[k], last[m], ring[m], ring[k], o);
                        }
                    last = ring;
                }
            }
        }

        // ---------------------------------------------------------------- the gorge

        // The wall from under the river up to the plain: undercut at the foot, closest where you fly, with a ledge and a stepped rim.
        static readonly Vector2[] Rise =
        {
            new Vector2(25f, -28f), new Vector2(26f, -24.4f), new Vector2(29f, -22.6f), new Vector2(32f, -19f), new Vector2(31.5f, -15.5f), new Vector2(26.5f, -11.5f), new Vector2(20.5f, -8f), new Vector2(17f, -4f),
            new Vector2(15.8f, 0.5f), new Vector2(16.2f, 4.5f), new Vector2(16.8f, 8.4f), new Vector2(21.6f, 9f), new Vector2(20.8f, 12.5f), new Vector2(21.2f, 17f), new Vector2(26f, 18.4f), new Vector2(26f, 24f),
            new Vector2(31f, 26.5f), new Vector2(32f, 31f), new Vector2(44f, 33f), new Vector2(66f, 35f)
        };

        static float Wave(float z, int turns, float phase) => Mathf.Sin((z - Back) / Span * Tunnel.TwoPi * turns + phase);

        static float Bay(float z, int side, float y) => 1.5f * (1f + Wave(z, 3, side * 1.7f)) + 1.1f * (1f + Wave(z, 7, side * 3.4f + y * 0.05f));

        /// <summary>The wall's face at row e of twice Rise's points, at a depth of the whole way; it closes on itself after one Span.</summary>
        static Vector3 Face(int e, float z, int side)
        {
            float u = e * 0.5f;
            int i = Mathf.Min((int)u, Rise.Length - 2);
            Vector2 p = Vector2.Lerp(Rise[i], Rise[i + 1], u - i);
            float s = side * 1.7f, high = Mathf.InverseLerp(6f, 30f, p.y);
            // Spurs and bays, deepest at the foot and the rim, and a beaded edge to every band of rock.
            float bay = Bay(z, side, p.y) + high * 5f * (1f + Wave(z, 4, s * 3f));
            int row = Mathf.RoundToInt((z - Back) * 0.6f) % 132;
            float x = p.x + bay + 0.9f * Hash(e * 7 + side, row) + (e % 2 == 1 ? 0.55f : 0f), y = p.y + 0.7f * Wave(z, 5, s + e) + 0.7f * (Hash(row, e * 3 + side) - 0.5f);
            float r = Mathf.Sqrt(x * x + y * y);
            if (r < Keep) { x *= Keep / r; y *= Keep / r; }
            return new Vector3(side * x, y, z);
        }

        static Mesh[] Wall(int n, int side)
        {
            const int along = 12;
            var k = new Strata();
            float z0 = Back + n * Long, mid = z0 + Long * 0.5f;
            int rows = Rise.Length * 2 - 2;
            for (int j = 0; j < along; j++)
            {
                float a = z0 + j * Long / along, b = z0 + (j + 1) * Long / along;
                for (int e = 0; e < rows; e++)
                {
                    Vector3 p = Face(e, a, side), q = Face(e + 1, a, side), r = Face(e + 1, b, side), s = Face(e, b, side), d = q - p + r - s;
                    var o = new Vector3(-d.y * side, d.x * side, 0f);
                    Vector3 home = Vector3.back * mid;
                    p += home; q += home; r += home; s += home;
                    // A little past its own ends, so that no seam opens on the outside of a bend.
                    if (j == 0) { p.z -= 0.5f; q.z -= 0.5f; }
                    if (j == along - 1) { r.z += 0.5f; s.z += 0.5f; }
                    if ((j + e) % 2 == 0) { k.Tri(p, q, r, o); k.Tri(p, r, s, o); } else { k.Tri(p, q, s, o); k.Tri(q, r, s, o); }
                }
            }
            return k.Done("gorge-wall");
        }

        /// <summary>A natural arch: two worn legs coming out of the walls and meeting overhead, thinnest at the crown.</summary>
        static Mesh[] Arch(int kind)
        {
            var k = new Strata();
            const int n = 17;
            var p = new Vector3[n];
            var r = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f) * 2f - 1f, crown = (kind == 1 ? 25f : 20.5f) + 0.6f * Mathf.Sin(i * 1.9f + kind);
                r[i] = 2.1f + 3.1f * u * u + 0.4f * Mathf.Sin(i * 2.7f);
                p[i] = new Vector3(u * 33f, crown - 25f * Mathf.Pow(Mathf.Abs(u), 2.6f) + (kind == 2 ? u * 4f : 0f), 2.2f * Mathf.Sin(u * 3f + kind));
            }
            k.Limb(p, r, 10, 0.16f, kind * 9);
            if (kind == 1)
            {
                // A second, slighter one under it: what the river left the time before.
                for (int i = 0; i < n; i++) { float u = i / (n - 1f) * 2f - 1f; r[i] = 1.2f + 2f * u * u; p[i] = new Vector3(u * 31f, 18.3f - 20f * Mathf.Pow(Mathf.Abs(u), 3f), 5f + 1.5f * Mathf.Sin(i)); }
                k.Limb(p, r, 8, 0.15f, 44);
            }
            return k.Done("stone-arch");
        }

        // ---------------------------------------------------------------- the river

        static float Middle(float z) => 5.5f * Mathf.Sin(z / 55f * Tunnel.TwoPi);

        void LayRiver(float wide, float sway)
        {
            // Hottest down the middle of the stream; the margins skin over and darken.
            Material[] heat =
            {
                Burning(t => Color.Lerp(t.Rock, Color.black, 0.55f) * 0.5f, 0.3f, 9f, 1f), Burning(t => Color.Lerp(t.Rock, Fire, 0.5f) * 0.5f, 0.5f, 6f, 1.35f),
                Burning(t => Color.Lerp(Fire, t.Accent, 0.15f) * 0.6f, 0.75f, 4.5f, 1.7f), Shine(t => Color.Lerp(Fire, t.Accent, 0.45f) * 1.15f), crust
            };
            const int rows = 44, lanes = 15;
            const float period = 110f;
            river.AddRange(Loft("River of Lava", period, rows, r =>
            {
                float z = r * period / rows;
                var o = new Vector2[lanes + 1];
                for (int i = 0; i <= lanes; i++)
                {
                    // Lanes crowd toward the main stream, which swings from bank to bank.
                    float u = i / (float)lanes * 2f - 1f, swing = sway * Middle(z) * (1f - u * u);
                    o[i] = new Vector2(u * wide * (0.45f + 0.55f * Mathf.Abs(u)) + swing + 0.5f * Mathf.Sin(z * 0.57f + i * 2f), River + 0.35f * Mathf.Sin(r * Tunnel.TwoPi * 6f / rows + i * 1.1f) + 0.5f * Mathf.Abs(u));
                }
                return o;
            }, heat, (r, e) =>
            {
                float off = Mathf.Abs(e - (lanes - 1) * 0.5f) / (lanes * 0.5f), h = Hash(e * 5, r / 2) + 0.35f * Hash(e, r);
                if (off > 0.72f && h < 0.6f) return 4;
                float hot = 3.6f - off * 3.4f - h * 1.5f;
                return Mathf.Clamp((int)hot, 0, 3);
            }, 1f));
        }

        /// <summary>Plates of crust: broken-edged, their rims turned up, still glowing where they cracked.</summary>
        void Crusts(int count, float half)
        {
            var made = new Mesh[3];
            for (int m = 0; m < made.Length; m++)
            {
                var k = new MeshKit();
                int n = 7 + m;
                Vector3 P(int i, float u, float y) { i %= n; float a = i * Tunnel.TwoPi / n, w = 0.72f + 0.34f * Hash(i, m + 3); return new Vector3(Mathf.Cos(a) * w * u, y + 0.05f * Hash(i, m + 9), Mathf.Sin(a) * w * u * 1.3f); }
                for (int i = 0; i < n; i++)
                {
                    k.Tri(new Vector3(0f, 0.02f, 0f), P(i, 0.74f, 0.05f), P(i + 1, 0.74f, 0.05f), Vector3.up);
                    k.Quad(P(i, 0.74f, 0.05f), P(i + 1, 0.74f, 0.05f), P(i + 1, 1f, 0.2f), P(i, 1f, 0.2f), Vector3.up);
                    Vector3 o = P(i, 1f, 0f) + P(i + 1, 1f, 0f);
                    k.Quad(P(i, 1f, 0.2f), P(i + 1, 1f, 0.2f), P(i + 1, 0.9f, -0.14f), P(i, 0.9f, -0.14f), o);
                }
                made[m] = k.Build("crust-plate");
            }
            for (int i = 0; i < count; i++)
            {
                float size = Random.Range(2.2f, 5.6f);
                Item it = Stream("Crust", made[i % 3], crust, new Vector3(Random.Range(-half, half), River + 0.4f, Back + (i + 0.5f) * Span / count), new Vector3(0f, i * 51f, 0f), new Vector3(size, size * 0.8f, size), default, 1f + Flow);
                plates.Add(it);
            }
        }

        /// <summary>Spatter cones along the margins, built up a gobbet at a time, open and white inside.</summary>
        void Spatter(int count, float x0, float y)
        {
            var body = new Sculpt();
            var mouth = new Sculpt();
            for (int c = 0; c < 3; c++)
            {
                float x = c * 3.6f - 3f, z = 2f * Mathf.Sin(c * 2f), w = 1f - c * 0.22f;
                for (int i = 0; i < 26; i++)
                {
                    float u = i / 26f, a = i * 2.4f, r = Mathf.Lerp(3f, 0.95f, Mathf.Pow(u, 0.7f)) * w;
                    body.Lump(new Vector3(x + Mathf.Cos(a) * r, u * 5.4f * w, z + Mathf.Sin(a) * r), new Vector3(1.15f, 0.8f, 1.15f) * w, Quaternion.Euler(a * 20f, a * 57f, 0f), 0.25f, 6, 4);
                }
                mouth.Lathe(new[] { new Vector2(0.95f * w, 5.2f * w), new Vector2(0f, 4.9f * w) }, 8, new Vector3(x, 0f, z), Quaternion.identity);
                mouth.Tube(new[] { new Vector3(x - 0.6f * w, 5.6f * w, z - 0.7f * w), new Vector3(x - 1.2f * w, 3f * w, z - 1.9f * w), new Vector3(x - 1.6f * w, 0f, z - 3f * w) }, new[] { 0.35f * w, 0.25f * w, 0.5f * w }, 5);
            }
            Mesh cone = body.Done("spatter-cones"), glow = mouth.Done("spatter-mouths");
            Material white = Shine(t => Color.Lerp(Fire, t.Accent, 0.6f) * 1.6f);
            for (int i = 0; i < count; i++)
            {
                Transform t = Node("Spatter Cones", Vector3.zero);
                Part(t, "Cones", cone, rock[Hot], Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Mouths", glow, white, Vector3.zero, Vector3.zero, Vector3.one);
                t.localRotation = Quaternion.Euler(0f, i * 70f % 80f - 40f, 0f);
                Stream(t, new Vector3((i % 2 == 0 ? 1f : -1f) * (x0 + 3f * Hash(i, 5)), y, Back + (i + 0.4f) * Span / count));
            }
        }

        /// <summary>What the heat carries: embers going up by the walls.</summary>
        void Sparks(int count)
        {
            Material ember = Shine(t => Color.Lerp(Fire, t.Accent, 0.4f) * 1.6f);
            Mesh spark = MeshKit.Octa(0.05f, 0.16f, 0.05f);
            for (int i = 0; i < count; i++)
            {
                embers.Add(Stream("Ember", spark, ember, new Vector3((i % 2 == 0 ? 1f : -1f) * Random.Range(12.8f, 20f), Random.Range(-23f, 24f), AnyZ), Vector3.zero, Vector3.zero));
                emberSize.Add(Random.Range(0.6f, 1.6f));
            }
        }

        /// <summary>Stones that hang on the updraft by the walls and turn over.</summary>
        void LiftedStones()
        {
            for (int i = 0; i < Stones; i++)
            {
                float size = 0.35f + 0.9f * Hash(i, 71), a = (i % 2 == 0 ? 0f : Mathf.PI) + (Hash(i, 72) - 0.5f) * 1.1f;
                var at = new Vector3(Mathf.Cos(a) * 16.6f, Mathf.Sin(a) * 16.6f - 1f, Back + (i + 0.5f) * Span / Stones);
                stoneAt.Add(at);
                stones.Add(Stream("Lifted Stone", StarGyre.Stones.Mesh(1f, 1, 0.3f, i % 7), rock[i % 3 == 0 ? Lit : Brown], at, new Vector3(i * 40f, i * 70f, 0f), new Vector3(size, size * 0.75f, size * 1.1f), new Vector3(7f, 11f * (i % 2 * 2 - 1), 4f)));
            }
        }

        // ---------------------------------------------------------------- the camps

        /// <summary>Those who fled the settlements, on ledges out of the river's reach: canvas on poles, stacked crates, lamps, and lines over the gorge.</summary>
        void Camps()
        {
            for (int i = 0; i < CampCount; i++)
            {
                int s = i % 2 == 0 ? 1 : -1;
                Transform t = Node("Camp", Vector3.zero);
                // The ledge they found: a spur of the wall with a flat top.
                var k = new Strata();
                const int n = 9;
                var p = new Vector3[n];
                var r = new float[n];
                for (int j = 0; j < n; j++) { float u = j / (n - 1f) * 2f - 1f; p[j] = new Vector3(21.5f + 2.5f * u * u, 6.6f - 1.4f * u * u, u * 10f); r[j] = 3.4f - 2f * u * u; }
                SpurAlong(k, p, r, i);
                Mesh[] ledge = k.Done("camp-ledge");
                for (int m = 0; m < ledge.Length; m++) if (ledge[m].vertexCount > 0) Part(t, "Ledge", ledge[m], rock[m], Vector3.zero, Vector3.zero, Vector3.one);
                const float floor = 8.3f;
                Sculpt cloth = new Sculpt(), poles = new Sculpt(), box = new Sculpt(), lamps = new Sculpt(), lines = new Sculpt();
                for (int j = 0; j < 3; j++) Tent(cloth, poles, lines, new Vector3(20.8f + 0.9f * Hash(j, i), floor, -6f + j * 5.6f), 1.5f + 0.5f * Hash(j, i + 4), Hash(j, i + 6) * 40f - 20f);
                for (int j = 0; j < 9; j++)
                {
                    float w = 0.6f + 0.5f * Hash(j, i + 8);
                    Crate(box, lines, new Vector3(18.9f + 1.1f * Hash(j, i + 9), floor + w * 0.5f + (j % 3 == 2 ? 0.8f : 0f), -8f + (j - j % 3) * 2.2f + j % 3 % 2 * 1.1f), w, Hash(j, i + 10) * 60f);
                }
                for (int j = 0; j < 5; j++)
                {
                    var at = new Vector3(18.6f, floor + 1.9f, -7.5f + j * 3.8f);
                    poles.Beam(new Vector3(at.x + 0.3f, floor - 0.6f, at.z), new Vector3(at.x + 0.3f, floor + 2.3f, at.z), 0.11f).Beam(new Vector3(at.x + 0.3f, floor + 2.2f, at.z), new Vector3(at.x - 0.15f, floor + 2.2f, at.z), 0.08f);
                    lamps.Lathe(new[] { new Vector2(0.06f, 0.22f), new Vector2(0.2f, 0.1f), new Vector2(0.2f, -0.16f), new Vector2(0f, -0.24f) }, 6, at, Quaternion.identity);
                    if (j > 0) Slack(lines, new Vector3(at.x + 0.3f, floor + 2.2f, at.z - 3.8f), new Vector3(at.x + 0.3f, floor + 2.2f, at.z), 0.5f, 0.035f);
                }
                // Washing and blankets on a line, and the long rope over to the other wall, high enough to pass under.
                for (int j = 0; j < 5; j++)
                {
                    float z = -3f + j * 1.3f, drop = 0.9f + 0.7f * Hash(j, i + 20);
                    cloth.Sheet(new Vector3(19.6f, floor + 2.5f, z), new Vector3(19.6f, floor + 2.5f, z + 1f), new Vector3(19.5f, floor + 2.5f - drop, z + 0.95f), new Vector3(19.7f, floor + 2.5f - drop, z + 0.05f));
                }
                Slack(lines, new Vector3(19.6f, floor + 2.6f, -4f), new Vector3(19.6f, floor + 2.6f, 4.5f), 0.12f, 0.035f);
                poles.Beam(new Vector3(20.6f, floor - 0.5f, 6.5f), new Vector3(20.2f, 19.6f, 6.5f), 0.26f).Beam(new Vector3(22f, floor, 6.5f), new Vector3(20.3f, 16f, 6.5f), 0.16f);
                Slack(lines, new Vector3(20.2f, 19.4f, 6.5f), new Vector3(-23f, 23f, 9f), 2.2f, 0.07f);
                for (int j = 0; j < 4; j++)
                {
                    // Bundles sent across on it.
                    float u = 0.2f + j * 0.2f;
                    Vector3 on = Vector3.Lerp(new Vector3(20.2f, 19.4f, 6.5f), new Vector3(-23f, 23f, 9f), u) + Vector3.down * (2.2f * 4f * u * (1f - u));
                    if (j % 2 == 0) box.Lump(on + Vector3.down * 0.55f, new Vector3(0.42f, 0.5f, 0.42f), Quaternion.identity, 0.12f, 7, 5);
                    else lamps.Lathe(new[] { new Vector2(0.05f, 0f), new Vector2(0.16f, -0.12f), new Vector2(0.16f, -0.4f), new Vector2(0f, -0.48f) }, 6, on, Quaternion.identity);
                }
                Part(t, "Canvas", cloth.Done("camp-canvas"), canvas, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Poles", poles.Done("camp-poles"), wood, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Crates", box.Done("camp-crates"), wood, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Lines", lines.Done("camp-lines"), rope, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Lamps", lamps.Done("camp-lamps"), lantern, Vector3.zero, Vector3.zero, Vector3.one);
                t.localRotation = Quaternion.Euler(0f, s > 0 ? 0f : 180f, 0f);
                // In the deepest bay near by, where there is room on the ledge.
                float mid = Back + (i + 0.4f) * Span / CampCount, best = mid;
                for (float at = mid - 13f; at <= mid + 13f; at += 1f) if (Bay(at, s, 10f) > Bay(best, s, 10f)) best = at;
                Aim(Stream(t, new Vector3(0f, 0f, best)));
            }
        }

        /// <summary>A spur along the wall, flat on top where it is stood on.</summary>
        static void SpurAlong(Strata k, Vector3[] p, float[] r, int seed)
        {
            const int sides = 10;
            Vector3 At(int i, int j)
            {
                float a = j % sides * Tunnel.TwoPi / sides, w = r[i] * (1f + 0.2f * (Hash(i + seed * 3, j % sides) - 0.5f));
                return p[i] + new Vector3(Mathf.Cos(a) * w * 1.15f, Mathf.Min(Mathf.Sin(a) * w * 1.3f, 8.3f - p[i].y), 0f);
            }
            for (int i = 0; i + 1 < p.Length; i++)
                for (int j = 0; j < sides; j++)
                {
                    Vector3 a = At(i, j), b = At(i, j + 1), c = At(i + 1, j + 1), d = At(i + 1, j);
                    k.Quad(a, b, c, d, (a + b + c + d) * 0.25f - (p[i] + p[i + 1]) * 0.5f);
                }
        }

        /// <summary>A ridge tent, its canvas sagging between the poles, one flap thrown back.</summary>
        static void Tent(Sculpt cloth, Sculpt poles, Sculpt lines, Vector3 at, float size, float turn)
        {
            Quaternion q = Quaternion.Euler(0f, turn, 0f);
            Vector3 P(float x, float y, float z) => at + q * (new Vector3(x, y, z) * size);
            const int n = 4;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < n; i++)
                {
                    float z0 = i * 0.65f - 1.3f, z1 = z0 + 0.65f, d0 = 0.12f * Mathf.Sin(i / (float)n * Mathf.PI), d1 = 0.12f * Mathf.Sin((i + 1f) / n * Mathf.PI);
                    cloth.Sheet(P(0f, 1.35f - d0, z0), P(0f, 1.35f - d1, z1), P(s * 0.5f, 0.6f - d1, z1), P(s * 0.5f, 0.6f - d0, z0));
                    cloth.Sheet(P(s * 0.5f, 0.6f - d0, z0), P(s * 0.5f, 0.6f - d1, z1), P(s * 1.05f, 0f, z1), P(s * 1.05f, 0f, z0));
                }
            cloth.Sheet(P(0f, 1.35f, 1.3f), P(0.5f, 0.6f, 1.3f), P(1.05f, 0f, 1.3f), P(-1.05f, 0f, 1.3f));
            cloth.Sheet(P(0f, 1.35f, -1.3f), P(0.5f, 0.6f, -1.3f), P(1.05f, 0f, -1.3f), P(0.45f, 0f, -1.5f));
            poles.Beam(P(0f, 0f, -1.32f), P(0f, 1.5f, -1.32f), 0.09f * size).Beam(P(0f, 1.38f, -1.45f), P(0f, 1.38f, 1.4f), 0.07f * size);
            for (int s = -1; s <= 1; s += 2) lines.Beam(P(0f, 1.4f, s * 1.35f), P(0f, 0f, s * 2.1f), 0.04f);
        }

        static void Crate(Sculpt box, Sculpt lines, Vector3 at, float w, float turn)
        {
            Quaternion q = Quaternion.Euler(0f, turn, 0f);
            box.Box(at, new Vector3(w, w * 0.8f, w * 1.2f) * 0.92f, q);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2) box.Box(at + q * new Vector3(x * w * 0.46f, 0f, z * w * 0.56f), new Vector3(w * 0.13f, w * 0.84f, w * 0.13f), q);
            for (int y = -1; y <= 1; y += 2) box.Box(at + Vector3.up * (y * w * 0.36f), new Vector3(w * 1.02f, w * 0.1f, w * 1.2f), q);
            lines.Box(at, new Vector3(w * 0.12f, w * 0.88f, w * 1.24f), q);
        }

        /// <summary>A line hanging from one point to another.</summary>
        static void Slack(Sculpt on, Vector3 a, Vector3 b, float sag, float thick)
        {
            const int n = 10;
            var p = new Vector3[n + 1];
            var r = new float[n + 1];
            for (int i = 0; i <= n; i++) { float u = i / (float)n; p[i] = Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4f * u * (1f - u)); r[i] = thick; }
            on.Tube(p, r, 4);
        }

        // ---------------------------------------------------------------- the Head Fall

        const float Repeats = 24f;

        /// <summary>
        /// The river coming over the rim of the world: strands of it, three sheets deep and each falling at its own pace, between
        /// two broken buttresses black against it, with a cloud of fire standing at the foot.
        /// </summary>
        Transform HeadFall()
        {
            Transform head = Node("Head Fall", Vector3.zero);
            Material[] heat =
            {
                Distant(t => Color.Lerp(Fire, new Color(0.4f, 0.04f, 0.01f), 0.55f) * 0.9f), Distant(t => Fire * 1.05f),
                Distant(t => Color.Lerp(Fire, t.Accent, 0.45f) * 1.25f), Distant(t => Color.Lerp(Fire, t.Accent, 0.85f) * 1.5f)
            };
            // Behind it all, one dull sheet, so that no gap shows sky.
            Transform still = new GameObject("Backing").transform;
            still.SetParent(head, false);
            var back = new MeshKit();
            back.Quad(new Vector3(-15f, -50f, 3f), new Vector3(15f, -50f, 3f), new Vector3(11f, 100f, 3f), new Vector3(-11f, 100f, 3f), Vector3.back);
            Part(still, "Backing", back.Build("head-fall"), heat[0], Vector3.zero, Vector3.zero, Vector3.one);
            for (int layer = 0; layer < 3; layer++)
            {
                sheets[layer] = new GameObject("Sheet").transform;
                sheets[layer].SetParent(head, false);
                var kit = new[] { new MeshKit(), new MeshKit(), new MeshKit(), new MeshKit() };
                int strands = 11 - layer * 2;
                for (int s = 0; s < strands; s++)
                {
                    float u = (s + 0.5f) / strands * 2f - 1f, x = u * (12.5f - layer * 2f), wide = 12.5f / strands * (0.75f + 0.6f * Hash(s, layer));
                    const int cuts = 6;
                    for (int c = -2; c < 5; c++)
                        for (int i = 0; i < cuts; i++)
                        {
                            // Every strand swells and thins on its way down, and the pattern comes round again each Repeats.
                            float W(int j) => wide * (0.55f + 0.6f * Hash(s * 5 + layer, (j + cuts) % cuts));
                            float X(int j) => x + 0.9f * Mathf.Sin((j % cuts) / (float)cuts * Tunnel.TwoPi + s * 1.7f);
                            float y0 = (c + i / (float)cuts) * Repeats, y1 = (c + (i + 1f) / cuts) * Repeats, z = -layer * 1.1f - 0.4f * Hash(s, 3);
                            int h = Mathf.Clamp((int)(layer + 1.6f - Mathf.Abs(u) * 1.4f + 1.6f * Hash(s * 3 + layer, i)), 0, 3);
                            Vector3 a0 = new Vector3(X(i) - W(i), y0, z), b0 = new Vector3(X(i) + W(i), y0, z), a1 = new Vector3(X(i + 1) - W(i + 1), y1, z), b1 = new Vector3(X(i + 1) + W(i + 1), y1, z);
                            Vector3 m0 = (a0 + b0) * 0.5f + Vector3.back * 0.5f, m1 = (a1 + b1) * 0.5f + Vector3.back * 0.5f;
                            kit[Mathf.Max(0, h - 1)].Quad(a0, m0, m1, a1, Vector3.back);
                            kit[h].Quad(m0, b0, b1, m1, Vector3.back);
                        }
                }
                for (int h = 0; h < 4; h++) Part(sheets[layer], "Strands", kit[h].Build("head-fall"), heat[h], Vector3.zero, Vector3.zero, Vector3.one);
            }

            // The rim it breaks through: blocks of cliff either side, dark, burning along the edges that face the fall.
            Material dark = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.1f) * 0.42f), dull = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.3f) * 0.6f), edge = Distant(t => Color.Lerp(t.Rock, Fire, 0.7f) * 1.05f);
            MeshKit shadow = new MeshKit(), stone = new MeshKit(), burning = new MeshKit();
            for (int s = -1; s <= 1; s += 2)
                for (int c = 0; c < 15; c++)
                {
                    float y = -48f + c * 8f, h = 8.8f, x = 10.5f + 3f * Hash(c, s + 3) + Mathf.Max(0f, -y) * 0.07f, z = -3f;
                    for (int i = 0; i < 7; i++)
                    {
                        float wide = 5f + 6f * Hash(i, c * 3 + s), step = 1.5f * Hash(i * 3, c + s), crest = 34f + 17f * Hash(i, s + 8) + 12f * Mathf.Sin(i * 1.3f + s);
                        if (y > crest + 14f - i * 2f) { x += wide; continue; }
                        Vector3 P(float a, float b, float d) => new Vector3(s * (x + a * wide), y + b * h + 1.3f * Hash(i + (int)(a * 2f), c + (int)(b * 2f)), z - step + d);
                        (Hash(i * 5, c * 7 + s) < 0.5f ? shadow : stone).Quad(P(0.12f, 0f, 0f), P(1f, 0f, 0.6f), P(1f, 1f, 0.6f), P(0.12f, 1f, 0f), Vector3.back);
                        (i < 2 ? burning : stone).Quad(P(0f, 0f, 1.6f), P(0.12f, 0f, 0f), P(0.12f, 1f, 0f), P(0f, 1f, 1.6f), Vector3.back);
                        if (i > 0) shadow.Quad(P(0f, 0f, 1.6f), P(1f, 0f, 1.6f), P(1f, 0.12f, 0f), P(0f, 0.12f, 0f), Vector3.back);
                        x += wide;
                    }
                }
            Part(head, "Buttress", shadow.Build("head-rim"), dark, Vector3.zero, Vector3.zero, Vector3.one);
            Part(head, "Buttress", stone.Build("head-rim"), dull, Vector3.zero, Vector3.zero, Vector3.one);
            Part(head, "Burning Edge", burning.Build("head-rim"), edge, Vector3.zero, Vector3.zero, Vector3.one);

            var foot = new Veil(Making, head);
            veils.Add(foot);
            for (int i = 0; i < 7; i++)
                foot.Cloud(Look.CloudCard(i), true, new Vector3((i - 3) * 6f, -17f + 4f * Mathf.Sin(i * 2f), -5f - i * 0.2f), new Vector3(13f, 9f, 1f), t => { Color c = Color.Lerp(Fire, t.Accent, 0.35f) * 0.3f; c.a = 0.5f; return c; });
            foot.Glow(new Vector3(0f, 14f, -7f), new Vector3(64f, 118f, 1f), t => Color.Lerp(Fire, t.Accent, 0.4f) * 0.2f);
            return head;
        }

        // ---------------------------------------------------------------- each frame

        protected override void Dress(Theme t)
        {
            Take(run, t);
            base.Dress(t);
            foreach (var m in molten)
            {
                Color veins = Color.Lerp(Fire, m.Home.Seen.Accent, 0.3f) * (1.5f * m.Gain);
                veins.a = 1f;
                m.Skin.SetColor(LightId, veins);
            }
        }

        protected override void Live(float dt, float speed)
        {
            foreach (Length l in river) l.Drift = speed * Flow;        // down toward you from the Head Fall
            for (int i = 0; i < plates.Count; i++)
            {
                // Rides level, tips up on one edge, goes under, and another has formed by the time that place is empty.
                Item it = plates[i];
                float u = Mathf.Repeat(Clock * 0.07f + i * 0.39f, 1f), tip = Ease(0.62f, 0.8f, u) * (1f - Ease(0.93f, 0.99f, u)), under = Ease(0.74f, 0.9f, u) * (1f - Ease(0.94f, 1f, u));
                it.Pos.y = River + 0.45f + 0.12f * Mathf.Sin(Clock * 0.8f + i) - 4.5f * under;
                it.T.localRotation = Quaternion.Euler(38f * tip, 0f, (i % 2 == 0 ? 26f : -26f) * tip) * Quaternion.Euler(0f, i * 51f, 0f);
            }
            for (int i = 0; i < embers.Count; i++)
            {
                Item it = embers[i];
                it.Pos.y += (3f + 4f * Hash(i, 2)) * dt;
                if (it.Pos.y > 24f) it.Pos.y -= 47f;
                it.T.localScale = Vector3.one * (emberSize[i] * Mathf.Sin(Mathf.InverseLerp(-23f, 24f, it.Pos.y) * Mathf.PI));
            }
            for (int i = 0; i < stones.Count; i++) stones[i].Pos.y = stoneAt[i].y + 0.7f * Mathf.Sin(Clock * 0.7f + i * 1.9f);

            foreach (Veil v in veils) v.Show(Marked == v.Of, Sight(v.Of));
            Below(dt);
            for (int i = 0; i < sheets.Length; i++) sheets[i].localPosition = new Vector3(0f, -Mathf.Repeat(Clock * (9f + 4f * i), Repeats), 0f);
        }
    }
}
