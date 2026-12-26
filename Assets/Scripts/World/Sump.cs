using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The coolant sump under the whole machine (RSG-T254, stage 74): a still black pool that gives back everything above it. The
    /// Cistern is a hall of iron columns standing in it, each with the tide marks of old levels, down to an outfall as wide as the
    /// hall with coolant coming over its lip. The Beds are lower, silted, where what the machine has lost lies half sunk, and a
    /// wheel stands drowned at the end. The Stacks are the exchangers, banks of cold fins in the pool, before the strainer that
    /// lets the light through in bars. The pool is not water drawn on: every thing in it is modelled again, upside down and dim.
    /// </summary>
    public sealed class Sump : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<Sump>(Scenery.Sump, new Biome
        {
            FogStart = 30f, FogEnd = 156f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 12f,
            Round = new Surrounds.Place { Banks = 10, Thick = 0.14f, Size = 22f, Tint = 0.12f, From = 200f, To = 340f }
        });

        const float Pool = -17f, Period = Span * 0.5f;

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant { Name = "The Cistern", Rows = Cistern, Air = CisternAir, Landmark = Outfall, Moves = Pour, Closed = true },
            new Variant { Name = "The Beds", Rows = Beds, Air = BedsAir, Landmark = DrownedWheel, Moves = Drips, Closed = true, Gate = Bulkhead, Look = t => { t.Fog = t.Fog * 1.5f + t.Accent * 0.035f; t.FogEnd += 14f; } },
            new Variant { Name = "The Stacks", Rows = Stacks, Air = StacksAir, Landmark = Strainer, Moves = Steam, Closed = true, Gate = Bulkhead }
        };

        Material iron, plate, rust, tide, sludge, silt, scum, lamp, lampBelow, liquid, black;
        Material[] below, clearer, tones, core;

        protected override void Mix()
        {
            iron = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.4f) * 0.5f, 0.07f, Surface.Plate, 7f);
            plate = Solid(t => Color.Lerp(t.Rock, Color.gray, 0.25f) * 0.56f, 0.08f, Surface.Plate, 5f);
            rust = Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.17f, 0.06f), 0.55f) * 0.55f, 0.08f, Surface.Rock, 6f);
            tide = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.22f) * 0.4f, 0.16f, Surface.Hide, 5f);
            sludge = Solid(t => Color.Lerp(t.Rock * 0.35f, t.Accent, 0.05f), 0.08f, Surface.Hide, 12f);
            silt = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.1f) * 0.5f, 0.12f);
            silt.SetFloat("_Smoothness", 0.74f);         // wet
            scum = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.32f) * 0.42f, 0.16f);
            scum.SetFloat("_Smoothness", 0.5f);
            lamp = Shine(t => Color.Lerp(t.Accent, Color.white, 0.3f) * 1.4f);
            lampBelow = Shine(t => Color.Lerp(t.Accent, Color.white, 0.2f) * 0.5f);
            liquid = Shine(t => t.Accent * 1.1f);
            black = Shine(t => Color.Lerp(t.Background, t.Fog, 0.12f) * 0.7f);
            below = Tones(3, (t, u) => Color.Lerp(t.Background * 0.7f, Color.Lerp(t.Rock, t.Accent, 0.12f) * 0.34f, u * u), false);
            clearer = Tones(4, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f), Color.Lerp(t.Rock, t.Accent, 0.22f) * 0.72f, u), false);
            tones = Tones(7, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.45f), Color.Lerp(t.Rock, t.Accent, 0.35f + 0.3f * u), u * (0.35f + 0.6f * u)));
            core = Tones(4, (t, u) => Color.Lerp(Color.Lerp(t.Rock, t.Accent, 0.6f) * 0.7f, Color.Lerp(t.Accent, Color.white, 0.4f) * 1.3f, u));
        }

        // ---------------------------------------------------------------- the pool

        static readonly Vector3 Light = new Vector3(-0.35f, 0.8f, -0.5f), Under = new Vector3(-0.35f, -0.8f, -0.5f);

        /// <summary>The thing as it stands in the pool: cut off at the surface, with its reflection hanging under it.</summary>
        Made Standing(Made m, bool clear = false)
        {
            int n = m.Parts.Count;
            for (int i = 0; i < n; i++)
            {
                Mesh mesh = m.Parts[i].Value;
                Cut(mesh);
                Mesh down = Mirrored(mesh, Pool);
                if (m.Parts[i].Key == lamp) m.Parts.Add(new KeyValuePair<Material, Mesh>(lampBelow, down));
                else m.Parts.AddRange(Shaded(down, clear ? clearer : below, Under, clear ? 0.04f : 0.12f));
            }
            return m;
        }
        static void Cut(Mesh mesh)
        {
            Vector3[] v = mesh.vertices;
            for (int k = 0; k < v.Length; k++) if (v[k].y < Pool) v[k].y = Pool;
            mesh.vertices = v;
        }
        /// <summary>The same for a landmark.</summary>
        void Reflected(Transform end, Mesh mesh, Material[] with, Vector3 sun, float dim)
        {
            Cut(mesh);
            Relief(end, mesh, with, sun, dim);
            Relief(end, Mirrored(mesh, Pool), tones, new Vector3(sun.x, -sun.y, sun.z), dim + 0.34f);
        }

        /// <summary>Walls or a roof along the lane, and the same again in the pool.</summary>
        void Shell(string name, int rows, System.Func<int, Vector2[]> outline, Material[] mats, System.Func<int, int, int> shade, float side)
        {
            Loft(name, Period, rows, outline, mats, shade, side);
            Loft(name + " Below", Period, rows, r => { Vector2[] p = outline(r); for (int i = 0; i < p.Length; i++) p[i].y = 2f * Pool - p[i].y; return p; }, new[] { black, below[1] }, (r, e) => shade(r, e) < 0 ? -1 : (r + e) % 3 == 0 ? 1 : 0, -side);
        }

        sealed class Drop { public Item It; public Transform Bead; public Transform[] Rings; public MeshRenderer[] R; public float From, Seed; }
        readonly List<Drop> drops = new List<Drop>();

        /// <summary>A drip that falls from the roof every few seconds, and the rings it makes.</summary>
        void Leak(Vector3 at, float from, float seed)
        {
            Transform t = Node("Drip", Vector3.zero);
            var d = new Drop { From = from, Seed = seed, Rings = new Transform[3], R = new MeshRenderer[3] };
            d.Bead = Part(t, "Bead", MeshKit.Octa(1f, 1f, 1f), liquid, Vector3.zero, Vector3.zero, new Vector3(0.09f, 0.5f, 0.09f));
            for (int i = 0; i < 3; i++)
            {
                d.Rings[i] = Part(t, "Ripple", Ripple, black, new Vector3(0f, Pool + 0.05f, 0f), new Vector3(90f, 0f, 0f), Vector3.one);
                d.R[i] = d.Rings[i].GetComponent<MeshRenderer>();
            }
            d.It = Stream(t, new Vector3(at.x, 0f, Back + Mathf.Repeat(at.z, Span)));
            drops.Add(d);
        }
        static Mesh Ripple => MeshKit.Keep("sump ripple", () => MeshKit.Arc(0.93f, 1f, 0f, Tunnel.TwoPi, 28, 0.02f));

        void Drips(float dt, float speed)
        {
            Color dark = Color.Lerp(Shown.Background, Shown.Fog, 0.12f) * 0.7f, lit = Color.Lerp(Shown.Rock, Shown.Accent, 0.6f) * 0.75f;
            foreach (Drop d in drops)
            {
                if (!d.It.T.gameObject.activeSelf) continue;
                const float every = 4.4f, gravity = 24f;
                float t = Mathf.Repeat(Clock + d.Seed * every, every), y = d.From - 0.5f * gravity * t * t, fall = Mathf.Sqrt(2f * (d.From - Pool) / gravity);
                d.Bead.localPosition = new Vector3(0f, Mathf.Max(y, Pool - 2f), 0f);
                d.Bead.localScale = y > Pool ? new Vector3(0.09f, 0.16f + 0.5f * t, 0.09f) : Vector3.zero;
                for (int i = 0; i < 3; i++)
                {
                    float since = t - fall - i * 0.22f, u = since / 1.9f;
                    bool on = since > 0f && u < 1f;
                    d.Rings[i].localScale = on ? new Vector3(0.4f + 5.4f * u, 0.4f + 5.4f * u, 1f) : Vector3.zero;
                    if (on) { Color c = Color.Lerp(lit, dark, Mathf.Sqrt(u)); c.a = 1f; Look.Fade(d.R[i], c, Color.black, 0.999f); }
                }
            }
        }

        /// <summary>Rafts of scum on the surface, thin and torn, the only thing that shows where the pool is.</summary>
        void Rafts(int n, float wide)
        {
            var kinds = new Made[3];
            for (int k = 0; k < 3; k++)
            {
                var c = new Cast();
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 2.4f, off = 1.5f * Mathf.Sqrt(i), r = 0.8f + 1.3f * Hash(i, k + 10);
                    c[scum].Lump(new Vector3(Mathf.Cos(a) * off * 1.2f, Pool + 0.02f, Mathf.Sin(a) * off * 2f), new Vector3(r, 0.1f, r * 1.6f), Quaternion.Euler(0f, 30f * i, 0f), 0.19f, 9, 4);
                }
                kinds[k] = c.Done("scum");
            }
            for (int i = 0; i < n; i++) Stand(kinds[i % 3], new Vector3(wide * (Hash(i, 13) * 2f - 1f), 0f, (i + Hash(i, 14)) * Span / n));
        }

        void Gleam(int n)
        {
            for (int i = 0; i < n; i++)
                Wisp(true, i, new Vector3(-13f + 26f * Hash(i, 15), Pool + 0.1f, i * Span / n), new Vector3(90f, 0f, 0f), new Vector2(5f + 4f * Hash(i, 16), 24f), 0.1f, t => Color.Lerp(t.Rock, t.Accent, 0.6f));
        }

        /// <summary>A pipe with flanges, through the points given.</summary>
        void Pipe(Cast c, Material m, float r, params Vector3[] p)
        {
            var w = new float[p.Length];
            for (int i = 0; i < w.Length; i++) w[i] = r;
            c[m].Tube(p, w, 10);
            for (int i = 0; i + 1 < p.Length; i++)
            {
                Vector3 mid = (p[i] + p[i + 1]) * 0.5f, d = (p[i + 1] - p[i]).normalized;
                if (Vector3.Distance(p[i], p[i + 1]) > r * 4f) c[iron].Tube(new[] { mid - d * 0.18f, mid + d * 0.18f }, new[] { r * 1.3f, r * 1.3f }, 10);
            }
        }

        // ---------------------------------------------------------------- the cistern

        /// <summary>An iron column on its footing: plated drum, straps with their bolts, tide marks, rungs, and brackets under the ribs.</summary>
        Made Column(int kind, float r, float top)
        {
            var c = new Cast();
            const int sides = 14;
            c[rust].Lathe(new[] { new Vector2(r * 1.5f, Pool), new Vector2(r * 1.46f, Pool + 1f), new Vector2(r * 1.12f, Pool + 2f), new Vector2(r, Pool + 2.2f) }, sides, Vector3.zero, Quaternion.identity);
            float y = Pool + 2f;
            for (int i = 0; y < top; i++)
            {
                float next = Mathf.Min(top, y + 3.6f + 1.4f * Hash(i, kind + 20));
                // The lower courses keep a skin of whatever stood there.
                c[y < Pool + 6f + 3f * kind ? tide : i % 3 == 2 ? rust : iron].Lathe(new[] { new Vector2(r, y), new Vector2(r, next) }, sides, Vector3.zero, Quaternion.identity);
                c[plate].Lathe(new[] { new Vector2(r, next - 0.3f), new Vector2(r + 0.24f, next - 0.24f), new Vector2(r + 0.24f, next + 0.16f), new Vector2(r, next + 0.2f) }, sides, Vector3.zero, Quaternion.identity);
                for (int k = 0; k < sides; k += 2) { float a = k * Tunnel.TwoPi / sides; c[plate].Box(new Vector3(Mathf.Cos(a) * (r + 0.28f), next - 0.04f, Mathf.Sin(a) * (r + 0.28f)), Vector3.one * 0.18f, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)); }
                y = next;
            }
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f;
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                c[iron].Beam(o * r + Vector3.up * (top - 5f), o * (r + 3.4f) + Vector3.up * top, 0.7f);
                Pipe(c, k % 2 == 0 ? plate : rust, 0.24f, o * (r + 0.36f) + Vector3.up * (Pool + 2.4f), o * (r + 0.36f) + Vector3.up * (top - 5.5f));
            }
            for (int i = 0; i < 26; i++) c[plate].Beam(new Vector3(-0.4f, Pool + 2.8f + i * 1.05f, -r - 0.36f), new Vector3(0.4f, Pool + 2.8f + i * 1.05f, -r - 0.36f), 0.1f);
            // Its number stands on a plate no one has read for a long time; the lamp over it still burns on some.
            c[plate].Box(new Vector3(0f, Pool + 8.4f, -r - 0.5f), new Vector3(2f, 1.3f, 0.14f));
            if (kind != 1)
            {
                c[iron].Beam(new Vector3(0f, Pool + 10.2f, -r), new Vector3(0f, Pool + 10.4f, -r - 1.2f), 0.2f).Box(new Vector3(0f, Pool + 10.3f, -r - 1.3f), new Vector3(0.8f, 0.16f, 0.6f));
                c[lamp].Box(new Vector3(0f, Pool + 10.1f, -r - 1.3f), new Vector3(0.6f, 0.24f, 0.4f));
            }
            return Standing(c.Done("sump column", iron, tide, rust));
        }

        async void Cistern()
        {
            const int bays = 10;
            Made[] near = { Column(0, 2.3f, 13f), Column(1, 2.3f, 13f), Column(2, 2.3f, 13f) }, far = { Column(0, 3.2f, 17f), Column(1, 3.2f, 17f) };
            Made rib = Rib(), side = Aisle();
            for (int i = 0; i < bays; i++)
            {
                await Slices.Breath;
                float z = (i + 0.5f) * Span / bays;
                for (int s = -1; s <= 1; s += 2)
                {
                    Stand(near[(i + (s > 0 ? 1 : 0)) % 3], new Vector3(s * 18.6f, 0f, z));
                    Stand(far[i % 2], new Vector3(s * 37f, 0f, z + Span / bays * 0.5f));
                    Stand(side, new Vector3(0f, 0f, z), s > 0 ? 0f : 180f);
                }
                Stand(rib, new Vector3(0f, 0f, z));
            }
            Shell("Cistern Vault", 10, r =>
            {
                float d = r % 5 == 0 ? 0.8f : 0f;
                return new[] { new Vector2(58f, Pool), new Vector2(58f - d, 6f), new Vector2(52f - d, 18f - d), new Vector2(38f, 24f - d), new Vector2(18.6f, 20f - d), new Vector2(11f, 27f - d), new Vector2(0f, 30f - d), new Vector2(-11f, 27f - d), new Vector2(-18.6f, 20f - d), new Vector2(-38f, 24f - d), new Vector2(-52f + d, 18f - d), new Vector2(-58f + d, 6f), new Vector2(-58f, Pool) };
            }, new[] { iron, rust }, (r, e) => (r / 2 + e) % 4 == 0 ? 1 : 0, 1f);
            Rafts(18, 26f);
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Leak(new Vector3((i % 2 * 2 - 1) * (14f + 12f * Hash(i, 30)), 0f, (i + Hash(i, 31)) * Span / 16f), 16f, Hash(i, 32));
        }

        /// <summary>The rib over the lane between two columns: a riveted arch, its tie rods, and the mains slung through it.</summary>
        Made Rib()
        {
            var c = new Cast();
            Vector3 On(float u, float r) { float a = u * Mathf.PI; return new Vector3(-Mathf.Cos(a) * (18.6f + r), 12f + Mathf.Sin(a) * (13f + r), 0f); }
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n, v = (i + 1f) / n;
                Vector3 mid = (On(u, 0f) + On(v, 0f)) * 0.5f, d = On(v, 0f) - On(u, 0f);
                Quaternion q = Quaternion.LookRotation(d, Vector3.forward);
                c[iron].Box(mid, new Vector3(1.5f, 0.5f, d.magnitude + 0.1f), q);
                c[plate].Beam(On(u, -0.75f), On(v, -0.75f), 0.34f).Beam(On(u, 0.75f), On(v, 0.75f), 0.34f);
                if (i % 2 == 0) c[plate].Box(mid, new Vector3(1.7f, 0.9f, 0.3f), q);
            }
            for (int s = -1; s <= 1; s += 2) c[plate].Beam(On(0.25f, 0f), new Vector3(s * 3f, 23.5f, 0f), 0.16f).Beam(On(0.75f, 0f), new Vector3(s * 3f, 23.5f, 0f), 0.16f);
            return Standing(c.Done("sump rib"));
        }

        /// <summary>The right-hand mains of a bay: a great pipe along the columns, a cross-over with its valve, and one weeping joint.</summary>
        Made Aisle()
        {
            var c = new Cast();
            const float half = Span / 20f;
            Pipe(c, rust, 1.3f, new Vector3(24.4f, 13f, -half), new Vector3(24.4f, 13f, half));
            Pipe(c, plate, 0.7f, new Vector3(22.6f, 10.4f, -half), new Vector3(22.6f, 10.4f, half));
            Pipe(c, iron, 0.9f, new Vector3(24.4f, 12.4f, 2f), new Vector3(27.5f, 9f, 2f), new Vector3(30f, -2f, 2f), new Vector3(30f, Pool, 2f));
            c[plate].Lathe(new[] { new Vector2(1.5f, -0.2f), new Vector2(1.7f, 0f), new Vector2(1.5f, 0.2f) }, 14, new Vector3(28.4f, -3f, 2f), Quaternion.Euler(0f, 0f, 90f));
            c[iron].Beam(new Vector3(28.4f, -3f, 2f), new Vector3(30f, -3f, 2f), 0.4f);
            for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f; c[plate].Beam(new Vector3(28.4f, -3f, 2f), new Vector3(28.4f, -3f + 1.5f * Mathf.Sin(a), 2f + 1.5f * Mathf.Cos(a)), 0.14f); }
            c[plate].Beam(new Vector3(20f, 9f, 0f), new Vector3(26f, 9.4f, 0f), 0.4f).Beam(new Vector3(26f, 9.4f, 0f), new Vector3(26f, 20f, 0f), 0.3f);
            return Standing(c.Done("sump mains", rust));
        }

        async void CisternAir()
        {
            Gleam(14);
            await Slices.Breath;
            for (int i = 0; i < 10; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 18f, -6.4f, (i + 0.5f) * Span / 10f - 4f), default, new Vector2(10f, 10f), 0.26f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 14; i++)
                Wisp(false, i, new Vector3(-20f + 40f * Hash(i, 33), Pool + 1.4f, i * Span / 14f), default, new Vector2(15f, 2f), 0.2f, t => Color.Lerp(t.Fog, t.Accent, 0.1f));
        }

        readonly List<Transform> streaks = new List<Transform>();
        MeshRenderer glare, glareBelow;

        void Pour(float dt, float speed)
        {
            Drips(dt, speed);
            for (int i = 0; i < streaks.Count; i++)
            {
                // Threads in the fall, stretching as they drop.
                float u = Mathf.Repeat(Clock * 0.55f + Hash(i, 40), 1f), y = Mathf.Lerp(-3.5f, Pool, u * u);
                streaks[i].localPosition = new Vector3(streaks[i].localPosition.x, y, -4.2f);
                streaks[i].localScale = new Vector3(0.24f, 0.7f + 1.6f * u, 0.1f);
            }
            Lit(glare, Shown.Accent, 0.4f);
            Lit(glareBelow, Shown.Accent, 0.2f);
        }

        /// <summary>The Outfall: a round iron mouth in the end wall, a lit throat behind it, and a sheet of coolant over its lip into the pool.</summary>
        Transform Outfall()
        {
            Transform end = Node("The Outfall", Vector3.zero);
            var sun = new Vector3(0.2f, 0.4f, -0.8f);
            var mid = new Vector3(0f, 6f, 0f);
            // The wall, in courses of plate, darker away from the mouth.
            var wall = new MeshKit[tones.Length];
            for (int i = 0; i < wall.Length; i++) wall[i] = new MeshKit();
            for (int i = 0; i < 28; i++)
                for (int j = 0; j < 9; j++)
                {
                    float x = -84f + i * 6f, y = Pool + j * 6f, d = Mathf.Max(0f, new Vector2(x + 3f, y + 3f - mid.y).magnitude - 13f), lit = 0.5f * Mathf.Exp(-d / 14f) + 0.1f * Hash(i, j + 41);
                    MeshKit k = wall[Mathf.Clamp((int)(lit * wall.Length), 0, wall.Length - 1)];
                    k.Quad(new Vector3(x, y, 3f), new Vector3(x + 5.7f, y, 3f), new Vector3(x + 5.7f, y + 5.7f, 3f), new Vector3(x, y + 5.7f, 3f), Vector3.back);
                }
            var back = new MeshKit();
            back.Quad(new Vector3(-90f, Pool, 3.4f), new Vector3(90f, Pool, 3.4f), new Vector3(90f, 44f, 3.4f), new Vector3(-90f, 44f, 3.4f), Vector3.back);
            Reflected(end, back.Build("end wall seams"), tones, Vector3.forward, 0f);
            for (int i = 0; i < wall.Length; i++) { Mesh m = wall[i].Build("end wall"); MeshKit.Child(end, "End Wall", m, tones[i], Vector3.zero, Vector3.zero); MeshKit.Child(end, "End Wall", Mirrored(m, Pool), tones[Mathf.Max(0, i - 2)], Vector3.zero, Vector3.zero); }
            // The mouth: flange on flange, struts, bolts.
            var ring = new Sculpt();
            Quaternion q = Quaternion.Euler(90f, 0f, 0f);
            ring.Lathe(new[] { new Vector2(11.4f, 5f), new Vector2(11.4f, -3f), new Vector2(12f, -4f), new Vector2(13.6f, -4f), new Vector2(14f, -3f), new Vector2(14f, -1f), new Vector2(16f, -0.6f), new Vector2(16.6f, 0.6f), new Vector2(16.6f, 3f) }, 40, mid, q);
            for (int k = 0; k < 20; k++)
            {
                float a = k * Tunnel.TwoPi / 20f;
                var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                ring.Box(mid + o * 15.2f + Vector3.back * 1.2f, new Vector3(2.8f, 0.8f, 3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)).Lump(mid + o * 12.8f + Vector3.back * 4.2f, Vector3.one * 0.5f, Quaternion.identity, 0f, 6, 4);
            }
            // A walk across under it on brackets, and mains going up beside.
            for (int s = -1; s <= 1; s += 2)
            {
                ring.Tube(new[] { new Vector3(s * 24f, Pool, 0f), new Vector3(s * 24f, 40f, 0f) }, new[] { 2.2f, 2.2f }, 10).Tube(new[] { new Vector3(s * 30f, Pool, 0f), new Vector3(s * 30f, 40f, 0f) }, new[] { 1.4f, 1.4f }, 8);
                for (int i = 0; i < 6; i++) ring.Tube(new[] { new Vector3(s * 24f, Pool + 3f + i * 9f, 0f), new Vector3(s * 24f, Pool + 3.8f + i * 9f, 0f) }, new[] { 2.8f, 2.8f }, 10);
                ring.Box(new Vector3(s * 34f, -8f, -2f), new Vector3(38f, 0.5f, 3f));
                for (int i = 0; i < 9; i++) ring.Beam(new Vector3(s * (16f + i * 4.6f), -8f, -3.4f), new Vector3(s * (16f + i * 4.6f), -5.4f, -3.4f), 0.24f);
                ring.Beam(new Vector3(s * 15f, -5.4f, -3.4f), new Vector3(s * 53f, -5.4f, -3.4f), 0.26f);
            }
            Reflected(end, ring.Done("outfall"), tones, sun, 0.02f);
            // The throat, ring behind ring to the light.
            for (int i = 0; i < 5; i++)
                Relief(end, MeshKit.Arc(9.6f - i * 1.7f, 11.6f - i * 1.7f, 0f, Tunnel.TwoPi, 40, 0.1f), new[] { i < 2 ? tones[3 + i] : core[i - 2] }, Vector3.back);
            foreach (Transform t in end) if (t.name == "arc") t.localPosition = mid + Vector3.forward * 1.5f;
            Part(end, "Light", MeshKit.Prism(30, 1f, 0.02f), core[3], mid + Vector3.forward * 1.6f, Vector3.zero, new Vector3(3.2f, 3.2f, 1f));
            // The fall itself.
            var sheet = new Sculpt();
            const int cols = 14;
            for (int k = 0; k < cols; k++)
            {
                float x0 = -7f + 14f * k / cols, x1 = -7f + 14f * (k + 1) / cols;
                Vector3 P(float x, int j) { float u = j / 6f; return new Vector3(x * (1f - 0.12f * u), Mathf.Lerp(mid.y - Mathf.Sqrt(Mathf.Max(0f, 130f - x * x)) + 0.6f, Pool, u * u * 0.5f + u * 0.5f), -3.2f - 1.4f * Mathf.Sqrt(u) + 0.25f * Mathf.Sin(x * 2.3f)); }
                for (int j = 0; j < 6; j++) sheet.Face(P(x0, j), P(x1, j), P(x1, j + 1), P(x0, j + 1), Vector3.back);
            }
            Reflected(end, sheet.Done("fall"), core, new Vector3(0.7f, 0.2f, -0.6f), 0.36f);
            streaks.Clear();
            for (int i = 0; i < 16; i++) streaks.Add(Part(end, "Thread", MeshKit.Octa(1f, 1f, 1f), core[2 + i % 2], new Vector3(-6f + 12f * i / 15f, -8f, -4.2f), Vector3.zero, Vector3.one));
            glare = Flare(end, mid + Vector3.back * 7f, new Vector3(56f, 56f, 1f));
            glareBelow = Flare(end, new Vector3(0f, 2f * Pool - mid.y + 6f, -7f), new Vector3(36f, 50f, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the beds

        /// <summary>A cast wheel: toothed rim, spokes that thicken into it, and a hub.</summary>
        static void Cog(Sculpt s, Vector3 at, Quaternion q, float r, int teeth, float thick, int spokes)
        {
            float h = thick * 0.5f;
            Quaternion lie = q * Quaternion.Euler(90f, 0f, 0f);
            s.Lathe(new[] { new Vector2(r * 0.76f, -h), new Vector2(r * 0.76f, h), new Vector2(r * 0.92f, h), new Vector2(r * 0.92f, -h), new Vector2(r * 0.76f, -h) }, Mathf.Max(16, teeth), at, lie);
            s.Lathe(new[] { new Vector2(0f, h * 1.8f), new Vector2(r * 0.12f, h * 1.8f), new Vector2(r * 0.2f, h * 1.1f), new Vector2(r * 0.2f, -h * 1.1f), new Vector2(r * 0.12f, -h * 1.8f), new Vector2(0f, -h * 1.8f) }, 14, at, lie);
            for (int i = 0; i < teeth; i++)
            {
                float a = i * Tunnel.TwoPi / teeth;
                s.Box(at + q * new Vector3(Mathf.Cos(a) * r * 0.96f, Mathf.Sin(a) * r * 0.96f, 0f), new Vector3(r * 0.13f, r * 3f / teeth, thick * 0.92f), q * Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
            }
            for (int i = 0; i < spokes; i++)
            {
                float a = i * Tunnel.TwoPi / spokes + 0.2f;
                var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                s.Box(at + q * (o * r * 0.48f), new Vector3(r * 0.62f, r * 0.1f, thick * 0.7f), q * Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)).Box(at + q * (o * r * 0.7f), new Vector3(r * 0.16f, r * 0.2f, thick * 0.76f), q * Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
            }
        }

        static float Silt(float x, float u) => Pool - 1f + 4.6f * Ease(12.5f, 25f, Mathf.Abs(x)) + 1.5f * Mathf.Sin(u * 2f + x * 0.2f) * Ease(12f, 18f, Mathf.Abs(x)) + 0.6f * Mathf.Sin(u * 5f - x * 0.4f);

        async void Beds()
        {
            const int rows = 24;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Vector2[] Bank(int r)
                {
                    var p = new Vector2[13];
                    for (int i = 0; i < 13; i++) { float x = 12.5f + i * 3f + 0.12f * i * i; p[i] = new Vector2(side * x, Mathf.Max(Pool - 0.1f, Silt(side * x, r * Tunnel.TwoPi / rows))); }
                    return p;
                }
                Smooth(Loft("Silt", Period, rows, Bank, new[] { silt }, (r, e) => 0, side));
                Loft("Silt Below", Period, rows, r => { Vector2[] p = Bank(r); for (int i = 0; i < p.Length; i++) p[i].y = 2f * Pool - p[i].y; return p; }, new[] { clearer[1], clearer[2] }, (r, e) => e < 5 ? 1 : 0, -side);
            }
            Shell("Low Deck", 10, r =>
            {
                float d = r % 5 == 0 ? 1f : 0f;
                return new[] { new Vector2(50f, Pool), new Vector2(50f - d, 12f), new Vector2(44f, 17.6f - d), new Vector2(16f, 18.6f - d), new Vector2(-16f, 18.6f - d), new Vector2(-44f, 17.6f - d), new Vector2(-50f + d, 12f), new Vector2(-50f, Pool) };
            }, new[] { iron, rust }, (r, e) => (r + e * 2) % 5 == 0 ? 1 : 0, 1f);
            // Girders under the deck, close and low: this is a cellar, not a hall.
            Made joist = Joist();
            await Slices.Breath;
            for (int i = 0; i < 20; i++) Stand(joist, new Vector3(0f, 0f, i * Span / 20f), i % 2 * 180f);
            var heaps = new[] { Heap(0), Heap(1), Heap(2), Heap(3) };
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Stand(heaps[(i / 2 + i) % 4], new Vector3(side * (22.5f + 3f * Hash(i, 60)), 0f, (i + 0.5f * Hash(i, 61)) * Span / 20f), side > 0f ? 0f : 180f);
            }
            Made walk = Walk();
            await Slices.Breath;
            for (int i = 0; i < 9; i++) if (i != 3 && i != 7) Stand(walk, new Vector3(-17.4f, 0f, (i + 0.5f) * Span / 9f));
            Rafts(22, 14f);
            await Slices.Breath;
            for (int i = 0; i < 18; i++) Leak(new Vector3((i % 2 * 2 - 1) * (14f + 4f * Hash(i, 62)), 0f, (i + Hash(i, 63)) * Span / 18f), 15f, Hash(i, 64));
        }

        Made Joist()
        {
            var c = new Cast();
            c[iron].Box(new Vector3(0f, 16.8f, 0f), new Vector3(92f, 1.6f, 0.2f)).Box(new Vector3(0f, 16.05f, 0f), new Vector3(92f, 0.2f, 1.1f)).Box(new Vector3(0f, 17.6f, 0f), new Vector3(92f, 0.2f, 1.1f));
            for (int i = 0; i < 16; i++) c[plate].Box(new Vector3(-41f + i * 5.5f, 16.8f, 0f), new Vector3(0.18f, 1.6f, 0.9f));
            for (int s = -1; s <= 1; s += 2) { c[iron].Tube(new[] { new Vector3(s * 33f, Pool, 0f), new Vector3(s * 33f, 16.4f, 0f) }, new[] { 0.9f, 0.7f }, 10); c[plate].Beam(new Vector3(s * 33f, 10f, 0f), new Vector3(s * 26f, 16f, 0f), 0.4f); }
            // Stalactites of old coolant along the flange.
            for (int i = 0; i < 24; i++)
            {
                float x = -30f + 60f * (i + Hash(i, 65)) / 24f, h = Hash(i, 66);
                c[tide].Tube(new[] { new Vector3(x, 16.1f, 0.2f), new Vector3(x + 0.1f, 15.6f - 0.7f * h, 0.2f), new Vector3(x, 15.4f - 2f * h * h, 0.2f) }, new[] { 0.3f, 0.14f, 0f }, 5);
            }
            Pipe(c, rust, 0.6f, new Vector3(-21f, 15.2f, -5.5f), new Vector3(-21f, 15.2f, 5.5f));
            c[iron].Box(new Vector3(17f, 15.6f, 0f), new Vector3(3.4f, 0.4f, 1f));
            c[lamp].Box(new Vector3(17f, 15.35f, 0f), new Vector3(2.8f, 0.14f, 0.5f));
            return Standing(c.Done("low girder"), true);
        }

        /// <summary>What was lost: shafts, valves and pipe sunk in the silt at whatever angle they came to rest.</summary>
        Made Heap(int kind)
        {
            var c = new Cast();
            Quaternion lean = Quaternion.Euler(20f + 14f * kind, 50f * kind - 60f, 12f);
            // A length of main pipe with its flanges, standing where it was dropped.
            void Flange(Material m, Vector3 at, Quaternion q, float r, float thick) => c[m].Lathe(new[] { new Vector2(r * 0.55f, -thick), new Vector2(r, -thick), new Vector2(r, thick), new Vector2(r * 0.55f, thick), new Vector2(r * 0.55f, -thick) }, 18, at, q);
            if (kind == 0)
            {
                Vector3 mid = new Vector3(1f, Pool + 2.2f, 0f), d = lean * Vector3.up * 5f;
                Pipe(c, rust, 2.1f, mid - d, mid + d);
                for (int e = -1; e <= 1; e++) Flange(plate, mid + d * e * 0.96f, lean, 2.9f, 0.4f);
            }
            else if (kind == 1)
            {
                // A shaft with its couplings, one end in the silt.
                var a = new Vector3(-4.5f, Pool - 1f, -6f);
                var b = new Vector3(5f, Pool + 8f, 5f);
                c[plate].Tube(new[] { a, b }, new[] { 0.9f, 0.9f }, 12);
                for (int i = 1; i < 5; i++) { Vector3 m = Vector3.Lerp(a, b, i / 5f), d = (b - a).normalized; c[rust].Tube(new[] { m - d * 0.5f, m + d * 0.5f }, new[] { 1.7f, 1.7f }, 12); }
                Flange(rust, b, Quaternion.FromToRotation(Vector3.up, b - a), 2.6f, 0.5f);
            }
            else if (kind == 2)
            {
                Quaternion low = Quaternion.Euler(82f, 24f, 0f), high = Quaternion.Euler(58f, -50f, 0f);
                foreach (var (at, q, r, m) in new[] { (new Vector3(-1f, Pool + 1.4f, -2f), low, 1.6f, plate), (new Vector3(2.6f, Pool + 3f, 2.4f), high, 1.3f, rust) })
                {
                    Vector3 d = q * Vector3.up * 5.4f;
                    Pipe(c, m, r, at - d, at + d);
                    for (int e = -1; e <= 1; e += 2) Flange(iron, at + d * e * 0.95f, q, r * 1.45f, 0.35f);
                }
            }
            else
            {
                Pipe(c, rust, 1.5f, new Vector3(-3f, Pool - 1f, -6f), new Vector3(0.5f, Pool + 2f, -1f), new Vector3(4f, Pool + 2.4f, 6f));
                c[iron].Lathe(new[] { new Vector2(1.5f, 0f), new Vector2(2.4f, 0f), new Vector2(2.4f, 0.5f), new Vector2(1.5f, 0.5f) }, 14, new Vector3(-3f, Pool - 0.6f, -6f), Quaternion.Euler(50f, 30f, 0f));
                c[plate].Lathe(new[] { new Vector2(2f, -0.2f), new Vector2(2.3f, 0f), new Vector2(2f, 0.2f) }, 16, new Vector3(1f, Pool + 5f, 0f), Quaternion.Euler(16f, 0f, 24f));
                c[iron].Tube(new[] { new Vector3(0.5f, Pool + 2f, -1f), new Vector3(1f, Pool + 5f, 0f) }, new[] { 0.7f, 0.4f }, 8);
                for (int k = 0; k < 3; k++) { float a = k * Tunnel.TwoPi / 6f; Vector3 o = Quaternion.Euler(16f, 0f, 24f) * new Vector3(Mathf.Cos(a) * 2.1f, 0f, Mathf.Sin(a) * 2.1f); c[plate].Beam(new Vector3(1f, Pool + 5f, 0f) - o, new Vector3(1f, Pool + 5f, 0f) + o, 0.2f); }
            }
            // Small stuff, and the silt heaped against it.
            for (int i = 0; i < 7; i++)
            {
                var at = new Vector3(-4f + 9f * Hash(i, kind + 70), Pool + 0.7f + 1.4f * Hash(i, kind + 74), 12f * (Hash(i, kind + 78) - 0.5f));
                Quaternion q = Quaternion.Euler(80f * Hash(i, kind + 82), 360f * Hash(i, kind + 86), 60f * Hash(i, kind + 90));
                if (i % 3 == 0) Flange(plate, at, q, 1.1f + 0.8f * Hash(i, kind + 94), 0.2f);
                else c[i % 2 == 0 ? iron : rust].Box(at, new Vector3(0.3f, 2.6f + 2f * Hash(i, kind + 98), 1.1f), q).Box(at, new Vector3(1.2f, 2.6f, 0.25f), q);
            }
            for (int i = 0; i < 4; i++) c[silt].Lump(new Vector3(-3f + 2.6f * i, Pool + 0.6f, 5f * (Hash(i, kind + 102) - 0.5f)), new Vector3(3.6f, 1.5f, 4.2f), Quaternion.identity, 0.12f, 10, 6);
            return Standing(c.Done("lost parts", silt), true);
        }

        /// <summary>The inspection walk on its stilts, with a rail, grating and a lamp; two lengths of it have gone.</summary>
        Made Walk()
        {
            var c = new Cast();
            const float half = Span / 18f, y = Pool + 4.4f;
            c[plate].Box(new Vector3(0f, y, 0f), new Vector3(2.2f, 0.16f, half * 2f)).Box(new Vector3(1.1f, y - 0.1f, 0f), new Vector3(0.16f, 0.4f, half * 2f)).Box(new Vector3(-1.1f, y - 0.1f, 0f), new Vector3(0.16f, 0.4f, half * 2f));
            for (int i = 0; i < 5; i++)
            {
                float z = -half + (i + 0.5f) * half * 0.4f;
                for (int s = -1; s <= 1; s += 2) { c[iron].Beam(new Vector3(s * 1.05f, Pool, z), new Vector3(s * 1.05f, y + 1.5f, z), 0.16f); }
                c[iron].Beam(new Vector3(-1.05f, Pool + 0.4f, z), new Vector3(1.05f, y - 0.4f, z), 0.1f);
            }
            for (int s = -1; s <= 1; s += 2) c[plate].Beam(new Vector3(s * 1.05f, y + 1.5f, -half), new Vector3(s * 1.05f, y + 1.5f, half), 0.12f).Beam(new Vector3(s * 1.05f, y + 0.8f, -half), new Vector3(s * 1.05f, y + 0.8f, half), 0.08f);
            c[lamp].Box(new Vector3(-1.05f, y + 1.9f, 0f), new Vector3(0.3f, 0.5f, 0.3f));
            return Standing(c.Done("inspection walk"), true);
        }

        async void BedsAir()
        {
            Gleam(12);
            await Slices.Breath;
            for (int i = 0; i < 22; i++)
                Wisp(false, i, new Vector3((i % 2 * 2 - 1) * (14f + 16f * Hash(i, 110)), Pool + 2.2f, i * Span / 22f), default, new Vector2(13f, 3f), 0.3f, t => Color.Lerp(t.Fog, t.Accent, 0.16f));
            await Slices.Breath;
            for (int i = 0; i < 10; i++)
                Wisp(true, i, new Vector3(17f * (i % 2 * 2 - 1), 13.6f, i * Span / 10f), default, new Vector2(18f, 13f), 0.34f, t => t.Accent);
        }

        /// <summary>The Drowned Wheel: a gear as wide as the hall, sunk past its axle, dark against the glow of the far beds.</summary>
        Transform DrownedWheel()
        {
            Transform end = Node("The Drowned Wheel", Vector3.zero);
            var haze = new MeshKit[core.Length + 2];
            for (int i = 0; i < haze.Length; i++) haze[i] = new MeshKit();
            for (int i = 0; i < 30; i++)
                for (int j = 0; j < 8; j++)
                {
                    float x = -75f + i * 5f, y = Pool + j * 5f, u = Mathf.Exp(-(x + 1.5f) * (x + 1.5f) / 1500f - (y + 3f) * (y + 3f) / 520f) + 0.03f * Hash(i, j + 120);
                    haze[Mathf.Clamp((int)(u * haze.Length), 0, haze.Length - 1)].Quad(new Vector3(x, y, 12f), new Vector3(x + 5f, y, 12f), new Vector3(x + 5f, y + 5f, 12f), new Vector3(x, y + 5f, 12f), Vector3.back);
                }
            for (int i = 0; i < haze.Length; i++)
            {
                Mesh m = haze[i].Build("far beds");
                Material with = i < 2 ? tones[1 + i] : i < 5 ? core[i - 2] : core[3];
                MeshKit.Child(end, "Far Beds", m, with, Vector3.zero, Vector3.zero);
                MeshKit.Child(end, "Far Beds", Mirrored(m, Pool), i < 2 ? tones[i] : i < 5 ? tones[i] : core[0], Vector3.zero, Vector3.zero);
            }
            var wheel = new Sculpt();
            Cog(wheel, new Vector3(-1f, -13.5f, 0f), Quaternion.Euler(6f, 24f, 0f), 26f, 44, 5f, 7);
            // Its pillow blocks, and the broken shaft.
            wheel.Tube(new[] { new Vector3(-14f, -13f, -14f), new Vector3(-1f, -13.5f, 0f), new Vector3(9f, -14f, 10f) }, new[] { 2.4f, 2.4f, 2.4f }, 12);
            for (int i = 0; i < 12; i++) wheel.Lump(new Vector3(-36f + 6.6f * i, Pool, -3f - 3f * Hash(i, 121)), new Vector3(5f, 2.4f + 2f * Hash(i, 122), 3f), Quaternion.identity, 0.14f, 9, 6);
            Cog(wheel, new Vector3(27f, -12f, -5f), Quaternion.Euler(20f, -30f, 0f), 9f, 24, 2.4f, 5);
            Reflected(end, wheel.Done("drowned wheel"), tones, new Vector3(0.5f, 0.6f, 0.4f), 0.34f);
            // Light caught along its worn edges: the rim, the hub and the near side of every spoke.
            var edge = new Sculpt();
            Quaternion lies = Quaternion.Euler(6f, 24f, 0f);
            var axle = new Vector3(-1f, -13.5f, 0f);
            foreach (float r in new[] { 0.765f, 0.915f, 0.2f })
                for (int i = 0; i < 48; i++)
                {
                    float a = i * Tunnel.TwoPi / 48f, b = (i + 1) * Tunnel.TwoPi / 48f;
                    edge.Beam(axle + lies * new Vector3(Mathf.Cos(a) * r * 26f, Mathf.Sin(a) * r * 26f, -2.6f), axle + lies * new Vector3(Mathf.Cos(b) * r * 26f, Mathf.Sin(b) * r * 26f, -2.6f), 0.3f);
                }
            for (int i = 0; i < 7; i++)
            {
                float a = i * Tunnel.TwoPi / 7f + 0.2f;
                Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 26f, across = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f) * 1.3f;
                edge.Beam(axle + lies * (o * 0.2f + across + Vector3.back * 1.9f), axle + lies * (o * 0.76f + across + Vector3.back * 1.9f), 0.22f);
            }
            Mesh worn = edge.Done("worn edges");
            Cut(worn);
            Relief(end, worn, new[] { core[1] }, Vector3.up);
            Relief(end, Mirrored(worn, Pool), new[] { tones[4] }, Vector3.up);
            return end;
        }

        /// <summary>
        /// The way from one part to the next: a riveted bulkhead across the whole sump, its round door run back into the wall on a
        /// rack, dogs standing open round the frame, and a lamp over it. The pool goes through under it.
        /// </summary>
        async void Bulkhead()
        {
            Transform g = Node("Bulkhead", Vector3.zero);
            var mats = new[] { iron, plate, rust, tide };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.7f + 0.7f * Mathf.Abs(u * 2f - 1f), a => 95f, -5f, 5f, 48, 0f, mats.Length, (a, r, face) =>
                face == 0 ? 1 : r * Mathf.Sin(a) < Pool + 3f ? 3 : Hash((int)(a * 6f), (int)(r * 0.2f) + 240) > 0.8f ? 2 : 0);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Wall", made[i], mats[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            for (int end = -1; end <= 1; end += 2)
            {
                await Slices.Breath;
                // The frame: two collars, rivets, and the dogs that would hold the door.
                Quaternion q = Quaternion.Euler(end * 90f, 0f, 0f);
                var at = new Vector3(0f, 0f, end * 5f);
                c[plate].Lathe(new[] { new Vector2(15.4f, 0f), new Vector2(15.4f, 1.4f), new Vector2(17.6f, 1.4f), new Vector2(18f, 0f) }, 48, at, q);
                c[iron].Lathe(new[] { new Vector2(20f, 0f), new Vector2(20f, 0.8f), new Vector2(21.6f, 0.8f), new Vector2(21.6f, 0f) }, 48, at, q);
                for (int i = 0; i < 48; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 48f; c[plate].Box(new Vector3(Mathf.Cos(a) * 20.8f, Mathf.Sin(a) * 20.8f, end * 5.95f), Vector3.one * 0.42f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                for (int i = 0; i < 12; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / 12f;
                    Quaternion z = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    Vector3 o = z * Vector3.right;
                    c[iron].Box(o * 18.9f + Vector3.forward * end * 6.4f, new Vector3(3.6f, 1.5f, 1f), z).Tube(new[] { o * 19.6f + Vector3.forward * end * 5f, o * 19.6f + Vector3.forward * end * 7.6f }, new[] { 0.62f, 0.62f }, 8);
                    c[rust].Box(o * 17.2f + Vector3.forward * end * 7.1f, new Vector3(1.6f, 1f, 0.7f), z * Quaternion.Euler(0f, 0f, 24f));
                }
                // Stiffeners up the wall either side, and mains going through it.
                foreach (float x in new[] { -46f, -36f, -27f, 27f, 36f, 46f })
                {
                    c[iron].Box(new Vector3(x, 8f, end * 6.4f), new Vector3(0.5f, 60f, 2.8f)).Box(new Vector3(x, 8f, end * 7.8f), new Vector3(2.2f, 60f, 0.4f));
                    for (int k = 0; k < 12; k++) c[plate].Box(new Vector3(x + 0.8f, -16f + k * 4.6f, end * 8.05f), Vector3.one * 0.3f).Box(new Vector3(x - 0.8f, -16f + k * 4.6f, end * 8.05f), Vector3.one * 0.3f);
                }
                for (int k = 0; k < 4; k++) c[iron].Box(new Vector3(0f, 21.6f + k * 5f, end * 6f), new Vector3(110f, 0.5f, 2f));
                c[lamp].Box(new Vector3(0f, 19.6f, end * 7f), new Vector3(3.4f, 0.4f, 0.3f)).Box(new Vector3(-23.6f, 0f, end * 5.4f), new Vector3(0.4f, 5f, 0.3f)).Box(new Vector3(23.6f, 0f, end * 5.4f), new Vector3(0.4f, 5f, 0.3f));
            }
            // The door itself, rolled aside on its rack: a ribbed disc half behind the stiffeners.
            var disc = new Vector3(33f, 0f, -10.4f);
            c[rust].Lathe(new[] { new Vector2(0f, 1.6f), new Vector2(4f, 1.5f), new Vector2(4.4f, 0.8f), new Vector2(14.6f, 0.4f), new Vector2(15.4f, 0.9f), new Vector2(16.4f, 0.9f), new Vector2(16.4f, -0.8f), new Vector2(0f, -0.8f) }, 36, disc, Quaternion.Euler(-90f, 0f, 0f));
            await Slices.Breath;
            for (int i = 0; i < 8; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 8f; c[iron].Box(disc + new Vector3(Mathf.Cos(a) * 9.4f, Mathf.Sin(a) * 9.4f, -1.2f), new Vector3(10.6f, 1f, 1.2f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            c[plate].Box(new Vector3(26f, -16.6f, -10.4f), new Vector3(46f, 0.7f, 2.4f));
            await Slices.Breath;
            for (int i = 0; i < 30; i++) c[plate].Box(new Vector3(4f + i * 1.5f, -16f, -10.4f), new Vector3(0.7f, 0.7f, 2f));
            await Slices.Breath;
            Raised(c.Done("bulkhead"), g);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the stacks

        /// <summary>A heat exchanger standing in the pool: a frame full of thin cold fins, the coil's return bends down its face, headers top and foot.</summary>
        Made Exchanger(int kind)
        {
            var c = new Cast();
            const float half = 8.6f, deep = 2.6f, top = 15.5f;
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2) c[iron].Beam(new Vector3(x * deep, Pool, z * half), new Vector3(x * deep, top, z * half), 0.7f);
            for (int i = 0; i < 34; i++)
            {
                float y = Pool + 3.2f + i * 0.86f;
                bool bent = Hash(i, kind + 130) > 0.92f;
                c[i % 8 == 7 ? iron : plate].Box(new Vector3(0f, y, 0f), new Vector3(deep * 2f + 0.5f, 0.1f, half * 2f - 0.8f), Quaternion.Euler(0f, 0f, bent ? 5f : 0f));
            }
            for (int k = 0; k < 9; k++)
            {
                float z = -half + 1.2f + k * 1.9f;
                for (int i = 0; i < 8; i++)
                {
                    // Bends stand out of the fins toward the lane.
                    float y = Pool + 4.4f + i * 3.5f;
                    c[k % 4 == kind ? rust : iron].Tube(new[] { new Vector3(-deep, y, z), new Vector3(-deep - 0.8f, y + 0.25f, z), new Vector3(-deep - 0.8f, y + 1.5f, z), new Vector3(-deep, y + 1.75f, z) }, new[] { 0.26f, 0.26f, 0.26f, 0.26f }, 6);
                }
            }
            Pipe(c, rust, 0.9f, new Vector3(-1f, top + 0.4f, -half - 2f), new Vector3(-1f, top + 0.4f, half + 2f));
            Pipe(c, iron, 0.8f, new Vector3(-deep - 0.4f, Pool + 2f, -half - 1f), new Vector3(-deep - 0.4f, Pool + 2f, half + 1f));
            c[tide].Box(new Vector3(0f, Pool + 1f, 0f), new Vector3(deep * 2f + 1.4f, 2f, half * 2f + 1.4f));
            // Rime of dried coolant where it has leaked down over the fins.
            for (int i = 0; i < 5; i++) c[tide].Lump(new Vector3(-deep - 0.2f, Pool + 5f + 21f * Hash(i, kind + 133), half * (1.6f * Hash(i, kind + 136) - 0.8f)), new Vector3(0.34f, 2.4f + 2f * Hash(i, kind + 139), 0.8f), Quaternion.identity, 0.19f, 7, 6);
            c[lamp].Box(new Vector3(-deep - 0.4f, Pool + 15f, -half), new Vector3(0.2f, 3.4f, 0.2f));
            return Standing(c.Done("heat exchanger", tide));
        }

        async void Stacks()
        {
            const int bays = 9;
            Made[] banks = { Exchanger(0), Exchanger(1), Exchanger(2) };
            Made over = Manifold();
            for (int i = 0; i < bays; i++)
            {
                await Slices.Breath;
                float z = (i + 0.5f) * Span / bays;
                for (int s = -1; s <= 1; s += 2)
                {
                    float yaw = s > 0 ? 0f : 180f;
                    Stand(banks[(i + (s > 0 ? 0 : 1)) % 3], new Vector3(s * 18.9f, 0f, z), yaw);
                    Stand(banks[(i + 2) % 3], new Vector3(s * 32f, 0f, z + 5f), yaw);
                }
                Stand(over, new Vector3(0f, 0f, z + Span / bays * 0.5f), i % 2 * 180f);
            }
            Shell("Stack Hall", 9, r =>
            {
                float d = r % 3 == 0 ? 0.9f : 0f;
                return new[] { new Vector2(44f, Pool), new Vector2(44f - d, 24f), new Vector2(34f, 33f - d), new Vector2(0f, 36f - d), new Vector2(-34f, 33f - d), new Vector2(-44f + d, 24f), new Vector2(-44f, Pool) };
            }, new[] { iron, rust }, (r, e) => (r + e) % 4 == 0 ? 1 : 0, 1f);
            Rafts(10, 12f);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Leak(new Vector3((i % 2 * 2 - 1) * (13.8f + 1.2f * Hash(i, 140)), 0f, (i + Hash(i, 141)) * Span / 12f), 20f, Hash(i, 142));
        }

        /// <summary>The mains that join the two sides overhead, high above the lane, with their valves and expansion bends.</summary>
        Made Manifold()
        {
            var c = new Cast();
            for (int k = 0; k < 3; k++)
            {
                float z = -3f + k * 3f, y = 21.4f + k * 1.8f;
                Pipe(c, k == 1 ? rust : plate, 1.1f - 0.2f * k, new Vector3(-20f, 15.5f, z), new Vector3(-17.6f, y, z), new Vector3(-6f, y, z), new Vector3(-4f, y + 3f, z), new Vector3(4f, y + 3f, z), new Vector3(6f, y, z), new Vector3(17.6f, y, z), new Vector3(20f, 15.5f, z));
                c[iron].Lathe(new[] { new Vector2(0f, -1.5f), new Vector2(1.6f, -1.2f), new Vector2(1.6f, 1.2f), new Vector2(0f, 1.5f) }, 12, new Vector3(12f, y, z), Quaternion.Euler(0f, 0f, 90f));
                c[plate].Lathe(new[] { new Vector2(1.1f, -0.12f), new Vector2(1.3f, 0f), new Vector2(1.1f, 0.12f) }, 12, new Vector3(12f, y + 2.6f, z), Quaternion.identity);
                c[iron].Beam(new Vector3(12f, y, z), new Vector3(12f, y + 2.6f, z), 0.3f);
            }
            for (int s = -1; s <= 1; s += 2) c[iron].Beam(new Vector3(s * 9f, 20f, -4.6f), new Vector3(s * 9f, 20f, 4.6f), 0.5f).Beam(new Vector3(s * 9f, 20f, -4.4f), new Vector3(s * 10f, 34f, -4.4f), 0.3f).Beam(new Vector3(s * 9f, 20f, 4.4f), new Vector3(s * 10f, 34f, 4.4f), 0.3f);
            return Standing(c.Done("manifold", rust));
        }

        async void StacksAir()
        {
            Gleam(16);
            // Cold air pouring down off the fins and lying out over the pool.
            await Slices.Breath;
            for (int i = 0; i < 26; i++)
                Wisp(false, i, new Vector3((i % 2 * 2 - 1) * (15.4f - 2f * Hash(i, 150)), Pool + (i % 3 == 0 ? 6f : 1.8f), i * Span / 26f), new Vector3(0f, 0f, i % 3 == 0 ? 90f : 0f), i % 3 == 0 ? new Vector2(7f, 2.4f) : new Vector2(12f, 2f), 0.26f, t => Color.Lerp(t.Fog, Color.Lerp(t.Accent, Color.white, 0.5f), 0.22f));
        }

        MeshRenderer bars, barsBelow;
        void Steam(float dt, float speed)
        {
            Drips(dt, speed);
            Lit(bars, Shown.Accent, 0.34f);
            Lit(barsBelow, Shown.Accent, 0.18f);
        }

        /// <summary>The Strainer: a grating the height of the hall between two gate towers, lit from behind, its bars laid down again in the pool.</summary>
        Transform Strainer()
        {
            Transform end = Node("The Strainer", Vector3.zero);
            const float wide = 13.5f, top = 31f;
            var behind = new MeshKit[core.Length];
            for (int i = 0; i < behind.Length; i++) behind[i] = new MeshKit();
            for (int j = 0; j < 16; j++)
            {
                float y0 = Mathf.Lerp(Pool, top, j / 16f), y1 = Mathf.Lerp(Pool, top, (j + 1f) / 16f), u = Mathf.Exp(-Mathf.Pow((y0 - 2f) / 15f, 2f));
                behind[Mathf.Clamp((int)(u * behind.Length), 0, behind.Length - 1)].Quad(new Vector3(-wide, y0, 6f), new Vector3(wide, y0, 6f), new Vector3(wide, y1, 6f), new Vector3(-wide, y1, 6f), Vector3.back);
            }
            for (int i = 0; i < behind.Length; i++)
            {
                Mesh m = behind[i].Build("strainer light");
                MeshKit.Child(end, "Light", m, core[i], Vector3.zero, Vector3.zero);
                MeshKit.Child(end, "Light", Mirrored(m, Pool), i == 0 ? tones[2] : core[i - 1], Vector3.zero, Vector3.zero);
            }
            var iron = new Sculpt();
            for (int i = 0; i <= 18; i++)
            {
                float x = -wide + i * wide / 9f;
                // One stretch has been pushed in by something that came down the pipe.
                float bow = 2.6f * Mathf.Exp(-(x - 4f) * (x - 4f) / 9f);
                iron.Tube(new[] { new Vector3(x, Pool, 0f), new Vector3(x + bow * 0.2f, -8f, -bow), new Vector3(x, 4f, 0f), new Vector3(x, top, 0f) }, new[] { 0.42f, 0.42f, 0.42f, 0.42f }, 6);
            }
            for (int j = 0; j < 5; j++) iron.Box(new Vector3(0f, -3f + j * 8f, 0.6f), new Vector3(wide * 2f, 1f, 1.2f));
            for (int s = -1; s <= 1; s += 2)
            {
                iron.Box(new Vector3(s * (wide + 3.4f), 8f, -1f), new Vector3(6.8f, 50f, 7f)).Box(new Vector3(s * (wide + 0.8f), 8f, -5f), new Vector3(1.6f, 50f, 1.6f)).Box(new Vector3(s * (wide + 6f), 8f, -5f), new Vector3(1.6f, 50f, 1.6f));
                for (int j = 0; j < 9; j++) iron.Box(new Vector3(s * (wide + 3.4f), Pool + 3f + j * 5.4f, -4.8f), new Vector3(5f, 0.8f, 1f));
                iron.Box(new Vector3(s * 52f, 8f, 3f), new Vector3(64f, 50f, 2f));
                for (int k = 0; k < 7; k++) iron.Box(new Vector3(s * (26f + k * 8f), 8f, 1f), new Vector3(1.4f, 50f, 2f));
            }
            // The hoist beam over it, and its drums.
            iron.Box(new Vector3(0f, top + 1f, -2f), new Vector3(wide * 2f + 14f, 3f, 5f));
            for (int s = -1; s <= 1; s += 2) iron.Tube(new[] { new Vector3(s * 9f - 3f, top - 2.4f, -5f), new Vector3(s * 9f + 3f, top - 2.4f, -5f) }, new[] { 1.8f, 1.8f }, 14);
            Reflected(end, iron.Done("strainer"), tones, new Vector3(0.4f, 0.3f, -0.4f), 0.26f);
            bars = Flare(end, new Vector3(0f, 2f, -7f), new Vector3(54f, 62f, 1f));
            barsBelow = Flare(end, new Vector3(0f, 2f * Pool - 2f, -7f), new Vector3(34f, 56f, 1f));
            return end;
        }
    }
}
