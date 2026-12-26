using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Inside something huge that is turning (RSG-T230). Stage 77 is the wheel itself: its plated rim runs at you overhead faster
    /// than the way goes by and slides past beneath slower, so the whole wheel turns round you; at the sides stand its webs,
    /// cut with round holes that show the next wheels turning behind them; ahead is the Hub, a calm bright bearing with every
    /// spoke meeting at it. Stage 73 is the governor's hall: a barrel of iron hoops with one long screw-cut spindle running below the
    /// lane, rods and rockers keeping time along its walls, and at the end the Masses, two iron globes on hinged arms that
    /// circle a standing spindle and ride higher the faster you fly. Nothing that turns here passes through the way. Stage 77 goes on from the wheel into the Engine House
    /// and the Tailrace (RSG-T253).
    /// </summary>
    public sealed partial class Flywheel : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<Flywheel>(Scenery.Flywheel, new Biome
        {
            FogStart = 34f, FogEnd = 155f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 14f,
            Round = new Surrounds.Place { Banks = 22, Thick = 0.18f, Size = 24f, Tint = 0.2f }
        }, (73, new Biome
        {
            FogStart = 34f, FogEnd = 158f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 14f,
            Round = new Surrounds.Place { Banks = 14, Thick = 0.14f, Size = 24f, Tint = 0.3f }
        }));

        const float Period = Span * 0.5f, Cell = Span / 10f;
        const int Rows = 40, FarTones = 6, Heats = 6;
        const float OverRuns = 30f, UnderLags = -16f;       // how much faster and slower than the way the rim goes by
        const float Shaft = -19.6f, Stroke = 2.2f, Beat = 1.7f, Pitch = 9f, ThreadRuns = 5.5f;

        sealed class Soft { public Item It; public MeshRenderer R; public float Strength; public bool Fire, Own; }
        sealed class Turning { public Transform T; public Vector3 Axis; public float Rate; public Quaternion Rest; }
        sealed class Rocker { public Transform Arm, Coupling; public float Side, Phase, Reach; public Vector3 Home; }
        sealed class Set
        {
            public bool Hall;
            public readonly List<GameObject> All = new List<GameObject>();
            public readonly List<Soft> Lights = new List<Soft>();
            public readonly List<Turning> Turns = new List<Turning>();
            public readonly List<Rocker> Rockers = new List<Rocker>();
            public District[] Run;
            public Transform End, Wheel, Balls, Orbit, Collar;
            public readonly Transform[] Arms = new Transform[2], Links = new Transform[2], Globes = new Transform[2];
            public MeshRenderer Shine, Wash;
        }
        readonly Dictionary<bool, Set> sets = new Dictionary<bool, Set>();
        Set now;
        Material iron, dark, worn, brass, rust, hazard, lamp, ray;
        readonly Material[] heat = new Material[Heats];
        Color gold, blaze;
        readonly Color[] heatNow = new Color[Heats];
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        float orbit, height = 0.4f;

        protected override void Raise()
        {
            Palette();
            for (int i = 0; i < Heats; i++) { int tone = i; heat[i] = Shine(t => Heat(t, tone)); }
            ray = Look.Halo(Color.white, 1f);
        }

        /// <summary>The metals everything is made of. Made anew for each district, in its colours.</summary>
        void Palette()
        {
            iron = Solid(t => t.Rock * 0.4f, 0.07f, Surface.Plate, 9f);
            dark = Solid(t => Color.Lerp(t.Rock, t.Background, 0.6f) * 0.45f, 0.06f, Surface.Plate, 5f);
            worn = Solid(t => Color.Lerp(t.Rock, new Color(0.7f, 0.68f, 0.64f), 0.5f) * 0.55f, 0.14f, Surface.Plate, 14f);
            brass = Solid(t => Color.Lerp(t.Accent, new Color(0.7f, 0.42f, 0.16f), 0.65f) * 0.5f, 0.14f, Surface.Plate, 4f);
            rust = Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.18f, 0.08f), 0.55f) * 0.5f, 0.08f, Surface.Plate, 6f);
            hazard = Solid(t => Color.Lerp(t.Accent, Color.white, 0.1f) * 0.4f, 0.1f, Surface.Hazard, 2.4f);
            lamp = Shine(t => Gold(t) * 1.6f);
        }

        /// <summary>A furnace's own light, from soot at the lip to the white of its bed.</summary>
        static Color Heat(Theme t, int i)
        {
            Color fire = Color.Lerp(t.Accent, new Color(1f, 0.36f, 0.07f), 0.65f);
            float u = i / (Heats - 1f);
            return Color.Lerp(Color.Lerp(t.Background, fire, 0.12f) * 0.8f, Color.Lerp(fire, new Color(1f, 0.8f, 0.42f), u * u) * (0.35f + 1.05f * u), Mathf.Pow(u, 0.8f));
        }
        static Color Gold(Theme t) => Color.Lerp(t.Accent, new Color(1f, 0.66f, 0.3f), 0.4f);

        protected override void Dress(Theme t)
        {
            bool hall = t.Stage == 73;
            if (!sets.TryGetValue(hall, out now))
            {
                sets[hall] = now = new Set { Hall = hall };
                int first = transform.childCount;
                if (hall) Governor(); else now.Run = Course();
                Then(() => { for (int i = first; i < transform.childCount; i++) now.All.Add(transform.GetChild(i).gameObject); });
            }
            foreach (Set s in sets.Values) foreach (GameObject g in s.All) g.SetActive(s == now);
            Take(now.Run, t);
            base.Dress(t);
            gold = Gold(t);
            blaze = Heat(t, 3);
            for (int i = 0; i < Heats; i++) heatNow[i] = Heat(t, i);
        }

        // ---------------------------------------------------------------- parts

        static void Put(Transform on, string name, Sculpt s, Material m) => MeshKit.Child(on, name, s.Done("wheel " + name), m, Vector3.zero, Vector3.zero);
        Item Stand(Transform t, float z) => Aim(Stream(t, new Vector3(0f, 0f, Back + z)));
        MeshRenderer Halo(Transform on, Vector3 at, Vector2 size, float roll = 0f) => Part(on, "Light", Look.HaloCard, ray, at, new Vector3(0f, 0f, roll), new Vector3(size.x, size.y, 1f)).GetComponent<MeshRenderer>();
        void Light(Item it, MeshRenderer r, float strength) => now.Lights.Add(new Soft { It = it, R = r, Strength = strength });
        void Turn(Transform t, Vector3 axis, float rate) => now.Turns.Add(new Turning { T = t, Axis = axis, Rate = rate, Rest = t.localRotation });
        static readonly Quaternion Along = Quaternion.Euler(90f, 0f, 0f), Aside = Quaternion.Euler(0f, 0f, 90f);

        /// <summary>A cast wheel, its axle along x: toothed rim, web cut with holes between its arms, and a boss.</summary>
        Transform Cog(Transform on, Vector3 at, float r, int teeth, Material body, Material trim)
        {
            Transform g = Joint(on, at);
            var rim = new Sculpt();
            var arms = new Sculpt();
            rim.Lathe(new[] { new Vector2(r * 0.84f, -1.3f), new Vector2(r * 0.96f, -1.3f), new Vector2(r * 0.96f, 1.3f), new Vector2(r * 0.84f, 1.3f), new Vector2(r * 0.84f, -1.3f) }, 40, Vector3.zero, Aside);
            for (int i = 0; i < teeth; i++)
            {
                float a = i * Tunnel.TwoPi / teeth;
                var o = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                rim.Box(o * r, new Vector3(2.3f, r * 0.1f, r * 2.7f / teeth), Quaternion.LookRotation(Vector3.Cross(Vector3.right, o), o));
            }
            const int spokes = 6;
            for (int i = 0; i < spokes; i++)
            {
                float a = i * Tunnel.TwoPi / spokes;
                var o = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                Quaternion q = Quaternion.LookRotation(Vector3.Cross(Vector3.right, o), o);
                arms.Box(o * r * 0.54f, new Vector3(0.7f, r * 0.66f, r * 0.17f), q).Box(o * r * 0.54f, new Vector3(1.7f, r * 0.66f, r * 0.05f), q).Box(o * r * 0.8f, new Vector3(1.2f, r * 0.12f, r * 0.34f), q);
            }
            arms.Lathe(new[] { new Vector2(0f, -2.2f), new Vector2(r * 0.12f, -2.2f), new Vector2(r * 0.14f, -1.6f), new Vector2(r * 0.25f, -1.4f), new Vector2(r * 0.25f, 1.4f), new Vector2(r * 0.14f, 1.6f), new Vector2(r * 0.12f, 2.2f), new Vector2(0f, 2.2f) }, 18, Vector3.zero, Aside);
            Put(g, "Rim", rim, body);
            Put(g, "Arms", arms, trim);
            Weld(g);
            return g;
        }

        /// <summary>A second wheel in mesh with one of n1 teeth at at, that way round from it (degrees from up toward the front), and turned by it (RSG-T344).</summary>
        void Driven(Transform on, Vector3 at, float r, int n1, int n2, float way, float rate, Material body, Material trim)
        {
            float a = way * Mathf.Deg2Rad, r2 = r * n2 / n1;
            Transform g = Cog(on, at + new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a)) * (r + r2) * 1.01f, r2, n2, body, trim);
            g.localRotation = Quaternion.Euler(Wheelwork.Meshed(0f, n1, n2, way), 0f, 0f);
            Turn(g, Vector3.right, -rate * n1 / n2);
        }

        // ================================================================ 77: the wheel

        static readonly Vector2[] HalfRim = { new Vector2(0f, 23f), new Vector2(5.4f, 23f), new Vector2(5.8f, 22.2f), new Vector2(8.2f, 22.2f), new Vector2(8.6f, 23f), new Vector2(11.6f, 23f), new Vector2(12f, 21.7f), new Vector2(20.4f, 21.7f), new Vector2(20.8f, 23.2f), new Vector2(26f, 23.2f), new Vector2(26.4f, 20f), new Vector2(30f, 20f), new Vector2(30.4f, 24f), new Vector2(42f, 26f) };

        async void Wheel()
        {
            Palette();
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                // Overhead and beneath: the same rim, going two ways.
                float up = s, drift = s > 0 ? OverRuns : UnderLags;
                int n = HalfRim.Length;
                Loft(s > 0 ? "Rim Above" : "Rim Below", Period, Rows, r =>
                {
                    var p = new Vector2[n * 2 - 1];
                    float sunk = r % 8 == 0 ? 0.5f : 0f;
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 v = HalfRim[i];
                        if (i < 6 || i == 8 || i == 9) v.y += sunk;
                        p[n - 1 + i] = new Vector2(v.x, v.y * up);
                        p[n - 1 - i] = new Vector2(-v.x, v.y * up);
                    }
                    return p;
                }, new[] { iron, dark, worn, rust }, (r, e) =>
                {
                    int k = e >= n - 1 ? e - n + 1 : n - 2 - e;
                    return k == 6 || k == 2 ? 2 : r % 8 == 0 ? 1 : k == 10 ? 3 : (r / 8 + k) % 3 == 0 ? 1 : 0;
                }, -up, drift);
                RimDress(up, drift);
            }
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) Web(s);
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                // The wheels behind, seen through the holes, turning against this one.
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Wheel Behind", Vector3.zero);
                var at = new Vector3(side * (39f + 5f * (i / 2 % 2)), 9f * (Hash(i, 1) - 0.5f), 0f);
                float r = 15f + 4f * Hash(i, 2), rate = (i / 2 % 2 * 2 - 1) * (34f + 16f * Hash(i, 3));
                Turn(Cog(t, at, r, 30, i % 4 < 2 ? dark : rust, iron), Vector3.right, rate);
                Driven(t, at, r, 30, 16, 70f + 40f * Hash(i, 4), rate, iron, dark);
                MeshRenderer back = Halo(t, new Vector3(side * 52f, 0f, 6f), new Vector2(46f, 40f));
                Light(Stand(t, (i + 0.5f) * Span / 12f), back, 0.3f);
            }
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                // Daylight chopped by the spokes: bars of it that keep pace with the rim overhead.
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Spoke Light", Vector3.zero);
                MeshRenderer r = Halo(t, new Vector3(side * 17f, 5f, 0f), new Vector2(5f, 58f), side * 24f);
                Light(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 16f), default, 1.65f), r, 0.15f);
            }
        }

        /// <summary>What is bolted to the rim: joint straps, rivets, balance weights, sockets for the spokes, lamps.</summary>
        void RimDress(float up, float drift)
        {
            Transform d = Node("Rim Dress", Vector3.zero);
            var strap = new Sculpt();
            var bolt = new Sculpt();
            var weight = new Sculpt();
            var socket = new Sculpt();
            var band = new Sculpt();
            var lights = new Sculpt();
            for (int j = 0; j < 5; j++)
            {
                float z = j * Cell + 1.4f;
                for (int s = -1; s <= 1; s += 2)
                {
                    strap.Box(new Vector3(s * 23.4f, up * 22.9f, z), new Vector3(4.6f, 0.7f, 2.4f)).Box(new Vector3(s * 28.2f, up * 19.8f, z), new Vector3(4.2f, 0.6f, 3.4f)).Box(new Vector3(s * 10.1f, up * 22.7f, z), new Vector3(2.6f, 0.7f, 2.4f));
                    for (int b = 0; b < 3; b++) for (int w = -1; w <= 1; w += 2) bolt.Box(new Vector3(s * (21.9f + b * 1.5f), up * 22.4f, z + w * 0.75f), new Vector3(0.5f, 0.4f, 0.5f), Quaternion.Euler(0f, 45f, 0f));
                    for (int b = 0; b < 5; b++) bolt.Box(new Vector3(s * 28.2f, up * 19.6f, z + 4f + b * 3.2f), new Vector3(0.8f, 0.5f, 0.8f), Quaternion.Euler(0f, 45f, 0f));
                    lights.Box(new Vector3(s * 24.8f, up * 22.8f, z + 9f), new Vector3(0.5f, 0.3f, 2.4f)).Box(new Vector3(s * 24.8f, up * 22.8f, z + 14f), new Vector3(0.5f, 0.3f, 2.4f));
                }
                strap.Box(new Vector3(0f, up * 22.8f, z), new Vector3(10.4f, 0.8f, 2.4f));
                if (j % 2 == 0)
                    // Where a spoke is let into the rim: a flared housing, bolted through.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var at = new Vector3(s * 24f, up * 23.4f, z + 11f);
                        socket.Lathe(new[] { new Vector2(4.6f, 0f), new Vector2(4.4f, 1f), new Vector2(3.2f, 1.7f), new Vector2(2.7f, 3.6f), new Vector2(3f, 4.1f), new Vector2(2.2f, 4.3f), new Vector2(2f, 2f) }, 8, at, up > 0f ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.identity);
                        band.Lathe(new[] { new Vector2(2.95f, 2.6f), new Vector2(3.1f, 2.8f), new Vector2(3.1f, 3.4f), new Vector2(2.95f, 3.6f) }, 8, at, up > 0f ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.identity);
                    }
                else
                    // A balance weight: leaves of plate, clamped, each a little short of the last.
                    for (int k = 0; k < 4; k++) weight.Box(new Vector3(0f, up * (22.6f - k * 0.55f), z + 11f), new Vector3(7.6f - k * 0.9f, 0.5f, 6.4f - k * 0.7f));
            }
            Put(d, "Straps", strap, dark);
            Put(d, "Bolts", bolt, worn);
            Put(d, "Balance Weights", weight, brass);
            Put(d, "Spoke Sockets", socket, iron);
            Put(d, "Socket Bands", band, hazard);
            Put(d, "Rim Lamps", lights, lamp);
            Strew(d, Period, drift);
        }

        /// <summary>The wheel's side: a plate with a round hole in every bay, flanged, and stiffeners between.</summary>
        void Web(float side)
        {
            Transform d = Node("Web", Vector3.zero);
            var sheet = new MeshKit();
            var lip = new MeshKit();
            var rib = new Sculpt();
            var lights = new Sculpt();
            const float x = 30.6f, top = 24f, hole = 8f;
            const int around = 28;
            var inward = new Vector3(-side, 0f, 0f);
            for (int c = 0; c < 5; c++)
            {
                float mid = (c + 0.5f) * Cell, y = c % 2 == 0 ? 1.5f : -1.5f;
                Vector3 Edge(float a)
                {
                    // Where a ray from the hole's middle meets the edge of the bay.
                    float cz = Mathf.Cos(a), sy = Mathf.Sin(a), k = Mathf.Min(Cell * 0.5f / Mathf.Max(0.001f, Mathf.Abs(cz)), (sy > 0f ? top - y : top + y) / Mathf.Max(0.001f, Mathf.Abs(sy)));
                    return new Vector3(side * x, y + sy * k, mid + cz * k);
                }
                Vector3 Ring(float a, float r, float inset) => new Vector3(side * (x - inset), y + Mathf.Sin(a) * r, mid + Mathf.Cos(a) * r);
                var stops = new List<float>();
                for (int k = 0; k < around; k++) stops.Add(k * Tunnel.TwoPi / around);
                // The corners too, so the plate has no gaps at them.
                foreach (float h in new[] { top - y, -(top + y) }) for (int w = -1; w <= 1; w += 2) stops.Add(Mathf.Repeat(Mathf.Atan2(h, w * Cell * 0.5f), Tunnel.TwoPi));
                stops.Sort();
                for (int k = 0; k < stops.Count; k++)
                {
                    float a = stops[k], b = k + 1 < stops.Count ? stops[k + 1] : stops[0] + Tunnel.TwoPi, m = (a + b) * 0.5f;
                    if (b - a < 0.001f) continue;
                    var off = new Vector3(0f, Mathf.Sin(m), Mathf.Cos(m));
                    sheet.Quad(Ring(a, hole, 0f), Ring(b, hole, 0f), Edge(b), Edge(a), inward);
                    lip.Quad(Ring(a, hole * 1.12f, 0f), Ring(b, hole * 1.12f, 0f), Ring(b, hole * 1.08f, 1.5f), Ring(a, hole * 1.08f, 1.5f), off);
                    lip.Quad(Ring(a, hole * 1.08f, 1.5f), Ring(b, hole * 1.08f, 1.5f), Ring(b, hole * 0.96f, 1.5f), Ring(a, hole * 0.96f, 1.5f), inward);
                    lip.Quad(Ring(a, hole * 0.96f, 1.5f), Ring(b, hole * 0.96f, 1.5f), Ring(b, hole * 0.96f, -2.4f), Ring(a, hole * 0.96f, -2.4f), -off);
                }
                float edge = c * Cell;
                rib.Box(new Vector3(side * (x - 0.9f), 0f, edge), new Vector3(1.8f, top * 2f, 0.7f)).Box(new Vector3(side * (x - 1.9f), 0f, edge), new Vector3(0.5f, top * 2f, 2f));
                for (int k = 0; k < 4; k++) rib.Box(new Vector3(side * (x - 0.5f), -16.5f + k * 11f, edge + 3.2f), new Vector3(1f, 0.6f, 5f)).Box(new Vector3(side * (x - 0.5f), -16.5f + k * 11f, edge - 3.2f), new Vector3(1f, 0.6f, 5f));
                for (int k = 0; k < 14; k++) { float a = (k + 0.5f) * Tunnel.TwoPi / 14f; rib.Box(Ring(a, hole * 1.26f, 0.2f), new Vector3(0.5f, 0.6f, 0.6f)); }
                for (int w = -1; w <= 1; w += 2) lights.Box(new Vector3(side * (x - 2.25f), w * 14f, edge), new Vector3(0.2f, 1.6f, 0.5f));
            }
            MeshKit.Child(d, "Web Plate", sheet.Build("wheel web"), iron, Vector3.zero, Vector3.zero);
            MeshKit.Child(d, "Hole Flange", lip.Build("wheel flange"), worn, Vector3.zero, Vector3.zero);
            Put(d, "Stiffeners", rib, dark);
            Put(d, "Web Lamps", lights, lamp);
            Strew(d, Period);
        }

        // ---------------------------------------------------------------- landmarks

        /// <summary>A landmark made to the size of what can be seen of it down the length of the place.</summary>
        Transform Fitted(string name, float size) { Transform t = Node(name, Vector3.zero); t.localScale = Vector3.one * size; return t; }

        Material[] Tones(System.Func<Theme, Color> low, System.Func<Theme, Color> high)
        {
            var m = new Material[FarTones];
            for (int i = 0; i < m.Length; i++) { float u = i / (FarTones - 1f); m[i] = Distant(t => Color.Lerp(low(t), high(t), u * (0.4f + 0.6f * u))); }
            return m;
        }
        static MeshKit[] Kits() { var k = new MeshKit[FarTones]; for (int i = 0; i < k.Length; i++) k[i] = new MeshKit(); return k; }
        static MeshKit In(MeshKit[] k, float lit) => k[Mathf.Clamp((int)(lit * FarTones), 0, FarTones - 1)];
        static void Put(Transform on, string name, MeshKit[] k, Material[] m) { for (int i = 0; i < k.Length; i++) MeshKit.Child(on, name, k[i].Build("wheel " + name), m[i], Vector3.zero, Vector3.zero); }
        static Vector3 Pole(float r, float a, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        /// <summary>A turned ring of metal seen from the front: light lies on it in two broad glints, as on a lathe's work.</summary>
        static void Band(MeshKit[] k, float r0, float r1, float z0, float z1, float bright, int sides = 72)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = i * Tunnel.TwoPi / sides, b = (i + 1f) * Tunnel.TwoPi / sides, m = (a + b) * 0.5f;
                float glint = Mathf.Pow(Mathf.Abs(Mathf.Cos(m - 2.2f)), 10f) + 0.5f * Mathf.Pow(Mathf.Abs(Mathf.Cos(m - 0.5f)), 16f);
                In(k, bright * (0.42f + 0.7f * glint)).Quad(Pole(r0, a, z0), Pole(r0, b, z0), Pole(r1, b, z1), Pole(r1, a, z1), Vector3.back);
            }
        }

        /// <summary>The Hub: the one still thing. Rings within rings, balls in their race, and all the spokes going round it.</summary>
        Transform Hub()
        {
            Transform end = Fitted("The Hub", 0.5f), face = Joint(end, new Vector3(0f, 3f, 0f));
            face.localRotation = Quaternion.Euler(0f, 14f, 0f);
            Material[] steel = Tones(t => Color.Lerp(t.Background, t.Fog, 0.4f), t => Color.Lerp(t.Rock, Gold(t), 0.65f) * 1.05f), bright = Tones(t => Color.Lerp(t.Rock, t.Background, 0.4f), t => Color.Lerp(Gold(t), Color.white, 0.45f) * 1.25f);
            Material glow = Distant(t => Color.Lerp(Gold(t), Color.white, 0.55f) * 1.35f), night = Distant(t => t.Background * 0.7f);

            Transform wheel = now.Wheel = Joint(face, Vector3.zero);
            var k = Kits();
            const int spokes = 12;
            for (int i = 0; i < spokes; i++)
            {
                // A tapered box girder: lit flange, dark flange, and a web between with holes in it.
                float a = i * Tunnel.TwoPi / spokes;
                Vector3 o = Pole(1f, a, 0f), w = new Vector3(-o.y, o.x, 0f);
                Vector3 P(float r, float side, float z) => o * r + w * side * Mathf.Lerp(3.7f, 6.4f, r / 100f) + Vector3.forward * z;
                const int bays = 9;
                for (int b = 0; b < bays; b++)
                {
                    float r0 = Mathf.Lerp(19f, 104f, b / (float)bays), r1 = Mathf.Lerp(19f, 104f, (b + 1f) / bays), g = Mathf.Lerp(0.62f, 0.26f, b / (float)bays);
                    In(k, g + 0.25f).Quad(P(r0, 1f, -2f), P(r1, 1f, -2f), P(r1, 0.72f, -2.4f), P(r0, 0.72f, -2.4f), Vector3.back);
                    In(k, g * 0.75f).Quad(P(r0, -1f, -2f), P(r1, -1f, -2f), P(r1, -0.72f, -2.4f), P(r0, -0.72f, -2.4f), Vector3.back);
                    In(k, g * 0.45f).Quad(P(r0, 0.72f, 0f), P(r1, 0.72f, 0f), P(r1, -0.72f, 0f), P(r0, -0.72f, 0f), Vector3.back);
                    In(k, g * 0.9f).Quad(P(r1 - 1.3f, 0.72f, -1f), P(r1, 0.72f, -1f), P(r1, -0.72f, -1f), P(r1 - 1.3f, -0.72f, -1f), Vector3.back);
                    In(k, g * 0.72f).Quad(P(r0, 0.72f, -0.6f), P(r0 + 1.2f, 0.72f, -0.6f), P(r1 - 1.3f, -0.72f, -0.6f), P(r1 - 2.5f, -0.72f, -0.6f), Vector3.back);
                }
            }
            Band(k, 60f, 63f, 0.6f, 0.4f, 0.42f, 96);
            Band(k, 104f, 112f, -3f, -5f, 0.5f, 120);
            Band(k, 112f, 124f, -5f, -5f, 0.3f, 120);
            for (int i = 0; i < 60; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 60f; In(k, 0.62f).Quad(Pole(106.5f, a - 0.006f, -5.4f), Pole(106.5f, a + 0.006f, -5.4f), Pole(109.5f, a + 0.006f, -5.4f), Pole(109.5f, a - 0.006f, -5.4f), Vector3.back); }
            Put(wheel, "Spokes", k, steel);

            // The outer collar goes round with them; inside it is the race, and inside that nothing moves.
            var collar = Kits();
            Band(collar, 25f, 23.6f, -3f, -5f, 0.6f);
            Band(collar, 23.6f, 20f, -5f, -5.4f, 0.75f);
            Band(collar, 20f, 18.6f, -5.4f, -4f, 0.35f);
            for (int i = 0; i < 24; i++) { float a = i * Tunnel.TwoPi / 24f; for (int e = 0; e < 6; e++) { float p = e * Tunnel.TwoPi / 6f, q = (e + 1f) * Tunnel.TwoPi / 6f; In(collar, 0.3f + 0.6f * (e < 3 ? 1f : 0f)).Tri(Pole(21.8f, a, -6f), Pole(21.8f, a, -5.8f) + Pole(0.75f, p, 0f), Pole(21.8f, a, -5.8f) + Pole(0.75f, q, 0f), Vector3.back); } }
            Put(wheel, "Collar", collar, steel);

            Transform balls = now.Balls = Joint(face, Vector3.zero);
            var ball = Kits();
            const int count = 18;
            for (int i = 0; i < count; i++) { float a = i * Tunnel.TwoPi / count; for (int r = 0; r < 4; r++) for (int e = 0; e < 14; e++) { float p = e * Tunnel.TwoPi / 14f, q = (e + 1f) * Tunnel.TwoPi / 14f, r0 = 2.2f * r / 4f, r1 = 2.2f * (r + 1f) / 4f; In(ball, 1f - 0.24f * r + (r == 3 ? 0.12f : 0f)).Quad(Pole(16.2f, a, -4.6f) + Pole(r0, p, 0f), Pole(16.2f, a, -4.6f) + Pole(r0, q, 0f), Pole(16.2f, a, -4.6f) + Pole(r1, q, 0f), Pole(16.2f, a, -4.6f) + Pole(r1, p, 0f), Vector3.back); } }
            Put(balls, "Balls", ball, bright);

            var still = Kits();
            Band(still, 13.8f, 12.6f, -4f, -6f, 0.6f);
            Band(still, 12.6f, 9.4f, -6f, -6.6f, 0.85f);
            Band(still, 9.4f, 8.4f, -6.6f, -5.4f, 0.4f);
            Band(still, 6.4f, 5.9f, -5.8f, -6.4f, 0.75f);
            Put(face, "Inner Race", still, bright);
            var disc = new MeshKit();
            var shade = new MeshKit();
            for (int i = 0; i < 48; i++) { float a = i * Tunnel.TwoPi / 48f, b = (i + 1f) * Tunnel.TwoPi / 48f; disc.Quad(Pole(6.4f, a, -5.2f), Pole(6.4f, b, -5.2f), Pole(8.5f, b, -5.3f), Pole(8.5f, a, -5.3f), Vector3.back); disc.Tri(new Vector3(0f, 0f, -5.2f), Pole(5.9f, a, -5.2f), Pole(5.9f, b, -5.2f), Vector3.back); shade.Quad(Pole(13.6f, a, -3.6f), Pole(13.6f, b, -3.6f), Pole(18.8f, b, -3.6f), Pole(18.8f, a, -3.6f), Vector3.back); }
            MeshKit.Child(face, "Calm Light", disc.Build("hub light"), glow, Vector3.zero, Vector3.zero);
            MeshKit.Child(face, "Race Shadow", shade.Build("hub shade"), night, Vector3.zero, Vector3.zero);
            now.Shine = Halo(end, new Vector3(0f, 3f, -13f), new Vector2(66f, 66f));
            now.Wash = Halo(end, new Vector3(0f, 3f, -14f), new Vector2(190f, 150f));
            return end;
        }

        // ================================================================ 73: the governor's hall

        const float HallY = 1.5f, HallR = 31f;
        const int HallSides = 28;
        /// <summary>Three furnace mouths low down in every bay of the wall.</summary>
        static bool FurnaceAt(int edge) => edge == 17 || edge == 21 || edge == 25;

        void Governor()
        {
            const int sides = HallSides;
            Loft("Hall", Period, Rows, r =>
            {
                // Hoops every bay stand in from the wall, and between them it is coffered.
                int k = r % 8;
                float radius = k == 0 ? HallR - 2.2f : k == 1 || k == 7 ? HallR - 1.2f : HallR + 0.6f;
                var p = new Vector2[sides + 1];
                for (int i = 0; i <= sides; i++) { float a = i % sides * Tunnel.TwoPi / sides, w = radius + (k > 1 && k < 7 && i % 4 == 0 ? -0.9f : 0f); p[i] = new Vector2(Mathf.Cos(a) * w, HallY + Mathf.Sin(a) * w); }
                return p;
            }, new[] { iron, dark, rust }, (r, e) =>
            {
                int k = r % 8;
                return k == 0 || k == 7 ? 0 : k == 1 || k == 6 ? 1 : FurnaceAt(e) && (k == 3 || k == 4) ? -1 : (e / 4 + r / 8) % 3 == 0 ? 2 : 1;
            }, 1f);

            // The spindle: a dark shaft with a thread cut on it, and the thread runs, so you see it turn.
            Loft("Spindle", Period, 20, r =>
            {
                var p = new Vector2[17];
                for (int i = 0; i <= 16; i++) { float a = i % 16 * Tunnel.TwoPi / 16f; p[i] = new Vector2(Mathf.Cos(a) * 3.1f, Shaft + Mathf.Sin(a) * 3.1f); }
                return p;
            }, new[] { worn, dark }, (r, e) => r % 5 == 0 ? 1 : 0, -1f);
            const float pitch = Pitch;
            for (int k = 0; k < 2; k++)
            {
                Mesh thread = Coil(new[] { new Vector2(3f, -0.7f), new Vector2(3.65f, -0.45f), new Vector2(3.65f, 0.45f), new Vector2(3f, 0.7f) }, pitch, 1f, 20, Span + pitch * 2f);
                Vector3[] v = thread.vertices;
                for (int i = 0; i < v.Length; i++) { v[i].y += Shaft; v[i].z += k * pitch * 0.5f; }
                thread.vertices = v;
                Lay("Thread", thread, k == 0 ? brass : iron, pitch, ThreadRuns);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                // Galleries along both walls, and under them the rods.
                foreach (float y in new[] { -7f, 12.5f })
                {
                    float wall = Mathf.Sqrt(HallR * HallR - (y - HallY) * (y - HallY)), inner = wall - 5.2f;
                    Loft("Gallery", Period, Rows / 2, r => System.Array.ConvertAll(new[] { new Vector2(wall + 1f, y - 1.6f), new Vector2(inner + 0.8f, y - 0.8f), new Vector2(inner, y - 0.7f), new Vector2(inner, y + 0.3f), new Vector2(wall + 1f, y + 0.3f) }, p => new Vector2(p.x * side, p.y)), new[] { dark, iron, brass }, (r, e) => e == 2 ? 2 : e == 3 ? 1 : 0, side);
                    Transform d = Node("Gallery Rail", Vector3.zero);
                    var rail = new Sculpt();
                    var lights = new Sculpt();
                    for (int i = 0; i < 40; i++)
                    {
                        float z = i * Period / 40f;
                        rail.Beam(new Vector3(side * (inner + 0.2f), y + 0.3f, z), new Vector3(side * (inner + 0.2f), y + 1.7f, z), 0.13f);
                        if (i % 5 == 2) lights.Box(new Vector3(side * (inner + 0.2f), y + 2f, z), new Vector3(0.36f, 0.5f, 0.36f));
                    }
                    for (int h = 1; h <= 2; h++) for (int i = 0; i < 20; i++) rail.Beam(new Vector3(side * (inner + 0.2f), y + 0.3f + h * 0.68f, i * Period / 20f), new Vector3(side * (inner + 0.2f), y + 0.3f + h * 0.68f, (i + 1f) * Period / 20f), 0.1f);
                    Put(d, "Rail", rail, brass);
                    Put(d, "Gallery Lamps", lights, lamp);
                    Strew(d, Period);

                    float rodX = inner + 0.6f, rodY = y + (y > 0f ? 3.4f : -3.4f), fat = 0.55f;
                    Loft("Rod", Period, 20, r =>
                    {
                        var p = new Vector2[9];
                        for (int i = 0; i <= 8; i++) { float a = i % 8 * Tunnel.TwoPi / 8f; p[i] = new Vector2(side * (rodX + Mathf.Cos(a) * fat), rodY + Mathf.Sin(a) * fat); }
                        return p;
                    }, new[] { worn }, (r, e) => 0, -side);
                    for (int i = 0; i < 5; i++) Rock(i, side, new Vector2(rodX, rodY), y > 0f ? 0f : Mathf.PI);
                }
            }
            for (int i = 0; i < 10; i++) Bearing(i);
            for (int i = 0; i < 6; i++)
            {
                // Trains of gears let into the walls between the galleries.
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Gear Train", Vector3.zero);
                var at = new Vector3(side * 29.6f, 3f, 0f);
                Turn(Cog(t, at, 6.4f, 24, brass, dark), Vector3.right, side * 22f);
                Driven(t, at, 6.4f, 24, 11, 84f, side * 22f, iron, dark);
                Stand(t, (i + 0.35f) * Span / 6f);
            }
            Furnaces();
            for (int i = 0; i < 10; i++) FurnaceLight(i);
            Masses();
        }

        /// <summary>A point of the wall by edge, how far along it, how deep behind it and how far down the hall.</summary>
        static Vector3 Wall(int edge, float u, float deep, float z)
        {
            const float w = HallR + 0.6f;
            float a = edge * Tunnel.TwoPi / HallSides, b = (edge + 1f) * Tunnel.TwoPi / HallSides, mid = (a + b) * 0.5f;
            Vector2 p = Vector2.LerpUnclamped(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * w, new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * w, u) + new Vector2(Mathf.Cos(mid), Mathf.Sin(mid)) * deep;
            return new Vector3(p.x, HallY + p.y, z);
        }

        /// <summary>The furnaces: each a deep mouth let into the wall, sooted at the lip and hotter all the way down to a bed of coals, behind a cast grate.</summary>
        void Furnaces()
        {
            const float step = Period / Rows, run = step * 2f;
            float[] down = { 0f, 0.35f, 0.9f, 1.7f, 2.7f, 3.8f };
            Transform d = Node("Furnace", Vector3.zero);
            var k = new MeshKit[Heats];
            for (int i = 0; i < Heats; i++) k[i] = new MeshKit();
            var grate = new Sculpt();
            var frame = new Sculpt();
            for (int bay = 0; bay < Rows / 8; bay++)
                for (int e = 0; e < HallSides; e++)
                {
                    if (!FurnaceAt(e)) continue;
                    float z = (bay * 8 + 3) * step;
                    int seed = bay * HallSides + e;
                    Vector3 P(float u, float v, float deep) => Wall(e, u, deep, z + v * run);
                    Vector3 middle = P(0.5f, 0.5f, 2f), into = (P(0.5f, 0.5f, 1f) - P(0.5f, 0.5f, 0f)).normalized;
                    // The flue narrows as it goes in, each course of it hotter than the last.
                    for (int c = 0; c + 1 < down.Length; c++)
                    {
                        float a = 0.05f * c, b = 0.05f * (c + 1);
                        Vector3[] near = { P(a, a, down[c]), P(1f - a, a, down[c]), P(1f - a, 1f - a, down[c]), P(a, 1f - a, down[c]) }, far = { P(b, b, down[c + 1]), P(1f - b, b, down[c + 1]), P(1f - b, 1f - b, down[c + 1]), P(b, 1f - b, down[c + 1]) };
                        for (int s = 0; s < 4; s++) { int n = (s + 1) % 4; k[c].Quad(near[s], near[n], far[n], far[s], middle - (near[s] + far[n]) * 0.5f); }
                    }
                    // The coals: heaped, the cracks between them hottest.
                    const int across = 7, along = 6;
                    Vector3 Coal(int i, int j) => P(Mathf.Lerp(0.25f, 0.75f, i / (float)across), Mathf.Lerp(0.25f, 0.75f, j / (float)along), 3.8f - (i > 0 && i < across && j > 0 && j < along ? 0.9f * Hash(seed * 11 + i, j + 70) : 0f));
                    for (int i = 0; i < across; i++)
                        for (int j = 0; j < along; j++)
                        {
                            float how = Hash(seed * 7 + i, j + 71);
                            k[how > 0.72f ? 5 : how > 0.3f ? 4 : 3].Tri(Coal(i, j), Coal(i + 1, j), Coal(i + 1, j + 1), -into);
                            k[how > 0.55f ? 5 : 4].Tri(Coal(i, j), Coal(i + 1, j + 1), Coal(i, j + 1), -into);
                        }
                    // Bars bowed a little into the hall, two rails holding them, and a heavy bolted frame.
                    for (int i = 1; i <= 8; i++)
                    {
                        float u = i / 9f;
                        grate.Beam(P(u, -0.02f, 0.3f), P(u, 0.5f, -0.05f), 0.24f).Beam(P(u, 0.5f, -0.05f), P(u, 1.02f, 0.3f), 0.24f);
                    }
                    for (int i = 1; i <= 2; i++) grate.Beam(P(-0.01f, i / 3f, 0.16f), P(1.01f, i / 3f, 0.16f), 0.34f);
                    Vector3[] lip = { P(-0.03f, -0.04f, -0.12f), P(1.03f, -0.04f, -0.12f), P(1.03f, 1.04f, -0.12f), P(-0.03f, 1.04f, -0.12f) };
                    for (int s = 0; s < 4; s++)
                    {
                        Vector3 a = lip[s], b = lip[(s + 1) % 4];
                        frame.Beam(a, b, 0.7f);
                        for (int q = 0; q < 4; q++) frame.Box(Vector3.Lerp(a, b, (q + 0.5f) / 4f) - into * 0.4f, Vector3.one * 0.26f, Quaternion.LookRotation(into));
                    }
                }
            for (int i = 0; i < Heats; i++) MeshKit.Child(d, "Heat", k[i].Build("furnace heat"), heat[i], Vector3.zero, Vector3.zero);
            Put(d, "Grates", grate, dark);
            Put(d, "Furnace Frames", frame, iron);
            Strew(d, Period);
        }

        /// <summary>What the furnaces of one bay throw out: a glow in each mouth, light up the sides of the hoops before and after it, and warmth in the air.</summary>
        void FurnaceLight(int i)
        {
            Transform t = Node("Furnace Light", Vector3.zero);
            const float step = Period / Rows, bay = step * 8f;
            var mouths = new List<CombineInstance>();
            var spills = new List<CombineInstance>();
            for (int e = 0; e < HallSides; e++)
            {
                if (!FurnaceAt(e)) continue;
                Vector3 into = (Wall(e, 0.5f, 1f, 0f) - Wall(e, 0.5f, 0f, 0f)).normalized;
                CombineInstance Lying(float deep, float z, float wide, float along) => new CombineInstance { mesh = Look.HaloCard, transform = Matrix4x4.TRS(Wall(e, 0.5f, deep, z), Quaternion.LookRotation(into, Vector3.forward), new Vector3(wide, along, 1f)) };
                mouths.Add(Lying(-0.8f, 0f, 12f, 10f));
                // On the wall either side of the mouth, and then on the hoops that stand in from it.
                foreach (int s in new[] { -1, 1 }) { spills.Add(Lying(-2.2f, s * step * 2.5f, 12f, 7f)); spills.Add(Lying(-3.4f, s * bay * 0.5f, 11f, 7f)); }
            }
            MeshRenderer Joined(string name, List<CombineInstance> all)
            {
                var m = new Mesh { name = name };
                m.CombineMeshes(all.ToArray(), true, true);
                return MeshKit.Child(t, name, m, ray, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            }
            MeshRenderer mouth = Joined("Furnace Mouths", mouths), spill = Joined("Furnace Spill", spills), air = Halo(t, new Vector3((i % 2 * 2 - 1) * 14f, -26f, 0f), new Vector2(46f, 24f));
            Item it = Stand(t, i * bay + step * 4f);
            now.Lights.Add(new Soft { It = it, R = mouth, Strength = 0.5f, Fire = true });
            now.Lights.Add(new Soft { It = it, R = spill, Strength = 0.42f, Fire = true });
            Light(it, air, 0.24f);
        }

        /// <summary>A rocker on the wall with its hand on the rod, and the coupling it pulls by.</summary>
        void Rock(int i, float side, Vector2 rod, float phase)
        {
            Transform t = Node("Rocker", Vector3.zero);
            const float reach = 5f;
            var home = new Vector3(side * rod.x, rod.y, 0f);
            Transform arm = Joint(t, home + new Vector3(side * reach, 0f, 0f)), grip = Joint(t, home);
            var lever = new Sculpt();
            var pin = new Sculpt();
            // The lever reaches in from its pivot; its tail carries a counterweight.
            lever.Tube(new[] { new Vector3(side * 0.8f, 0f, 0f), new Vector3(-side * 2f, 0.1f, 0f), new Vector3(-side * reach, 0f, 0f) }, new[] { 1f, 0.62f, 0.42f }, 8, 0.7f).Lathe(new[] { new Vector2(0f, -1.3f), new Vector2(1.1f, -1.2f), new Vector2(1.1f, 1.2f), new Vector2(0f, 1.3f) }, 12, Vector3.zero, Quaternion.identity);
            pin.Lathe(new[] { new Vector2(0.55f, -1.5f), new Vector2(1.05f, -1.3f), new Vector2(1.05f, -0.5f), new Vector2(0.8f, -0.4f), new Vector2(0.8f, 0.4f), new Vector2(1.05f, 0.5f), new Vector2(1.05f, 1.3f), new Vector2(0.55f, 1.5f) }, 10, Vector3.zero, Along).Lathe(new[] { new Vector2(0f, -1.15f), new Vector2(0.4f, -1.1f), new Vector2(0.4f, 1.1f), new Vector2(0f, 1.15f) }, 8, Vector3.zero, Quaternion.identity);
            Put(arm, "Lever", lever, iron);
            Put(grip, "Coupling", pin, brass);
            now.Rockers.Add(new Rocker { Arm = arm, Coupling = grip, Side = side, Phase = phase, Reach = reach, Home = home });
            Stand(t, (i + 0.5f) * Span / 5f);
        }

        /// <summary>What carries the spindle: a pedestal and split cap, a drip lamp, and a bolted collar turning beside it.</summary>
        void Bearing(int i)
        {
            Transform t = Node("Bearing", Vector3.zero);
            var stand = new Sculpt();
            var cap = new Sculpt();
            var lights = new Sculpt();
            stand.Box(new Vector3(0f, -27f, 0f), new Vector3(15f, 1.4f, 6f)).Box(new Vector3(0f, -25.4f, 0f), new Vector3(11f, 2.2f, 4.6f));
            for (int s = -1; s <= 1; s += 2) stand.Beam(new Vector3(s * 5.4f, -25f, 0f), new Vector3(s * 3.6f, Shaft - 1.2f, 0f), 1.8f).Box(new Vector3(s * 4.9f, Shaft, 0f), new Vector3(2.4f, 1.5f, 3.4f));
            cap.Lathe(new[] { new Vector2(3.8f, -1.7f), new Vector2(4.5f, -1.5f), new Vector2(4.8f, -0.7f), new Vector2(4.8f, 0.7f), new Vector2(4.5f, 1.5f), new Vector2(3.8f, 1.7f) }, 20, new Vector3(0f, Shaft, 0f), Along);
            for (int s = -1; s <= 1; s += 2) for (int w = -1; w <= 1; w += 2) cap.Box(new Vector3(s * 5.1f, Shaft + 1.1f, w * 1f), new Vector3(0.8f, 0.9f, 0.8f), Quaternion.Euler(0f, 45f, 0f));
            stand.Tube(new[] { new Vector3(6.4f, -26f, -1.4f), new Vector3(6.6f, Shaft + 2f, -1.4f), new Vector3(4.6f, Shaft + 4.6f, -0.8f), new Vector3(1.4f, Shaft + 4.9f, 0f) }, new[] { 0.24f, 0.22f, 0.2f, 0.16f }, 6);
            lights.Box(new Vector3(6.6f, Shaft + 2.6f, -1.7f), new Vector3(0.6f, 0.5f, 0.3f));
            Put(t, "Pedestal", stand, dark);
            Put(t, "Cap", cap, brass);
            Put(t, "Drip Lamp", lights, lamp);
            Transform c = Joint(t, new Vector3(0f, Shaft, Cell * 0.5f));
            var ring = new Sculpt();
            var bolts = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
            {
                ring.Lathe(new[] { new Vector2(3.2f, -0.6f), new Vector2(4.7f, -0.55f), new Vector2(4.85f, 0f), new Vector2(4.7f, 0.5f), new Vector2(3.2f, 0.6f) }, 24, new Vector3(0f, 0f, e * 0.75f), Along);
                for (int k = 0; k < 10; k++) bolts.Box(Pole(4.1f, k * Tunnel.TwoPi / 10f, e * 1.5f), new Vector3(0.6f, 0.6f, 0.6f), Quaternion.Euler(0f, 0f, k * 36f));
            }
            ring.Box(new Vector3(4.1f, 0f, 0f), new Vector3(1.7f, 1.4f, 2.5f));
            Put(c, "Collar", ring, i % 2 == 0 ? iron : rust);
            Put(c, "Collar Bolts", bolts, worn);
            Weld(c);
            Turn(c, Vector3.forward, 360f * ThreadRuns / Pitch);
            Stand(t, i * Cell);
        }

        const float Pivot = 33f, ArmLong = 34f;

        /// <summary>The Masses, circling their spindle under the dome; the arms open as you fly faster and close as you slow.</summary>
        void Masses()
        {
            Transform end = now.End = Fitted("The Masses", 0.62f);
            Material[] wall = Tones(t => Color.Lerp(t.Background, t.Fog, 0.3f), t => Color.Lerp(t.Fog, t.Accent, 0.5f)), metal = Tones(t => Color.Lerp(t.Background, t.Rock, 0.08f), t => Color.Lerp(t.Rock, Gold(t), 0.6f) * 1.2f);
            Material hot = Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.5f, 0.15f), 0.5f) * 1.6f), black = Distant(t => t.Background * 0.7f);
            // The dome: ribs closing on the crown, courses of plate between them, ring galleries with their lamps.
            var w = Kits();
            var lights = new Sculpt();
            var ribs = new Sculpt();
            const int cuts = 32, rows = 13;
            Vector3 Dome(float c, float r) { float a = Mathf.PI * (c / cuts * 2f - 1f) * 0.5f, up = r / rows; float wide = up < 0.5f ? 92f : 92f * Mathf.Cos((up - 0.5f) * Mathf.PI * 0.97f), y = up < 0.5f ? Mathf.Lerp(-46f, 24f, up * 2f) : 24f + 44f * Mathf.Sin((up - 0.5f) * Mathf.PI * 0.97f); return new Vector3(Mathf.Sin(a) * wide, y, 26f - 6f * (1f - Mathf.Cos(a))); }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cuts; c++)
                {
                    float lit = 0.5f - 0.055f * r + 0.18f * (Hash(r, c) - 0.5f) + 0.2f * Mathf.Exp(-Mathf.Abs(c - cuts * 0.5f) * 0.3f) - (c % 4 == 0 ? 0.12f : 0f);
                    In(w, lit).Quad(Dome(c, r), Dome(c + 1, r), Dome(c + 1, r + 1), Dome(c, r + 1), Vector3.back);
                    if (r > 0 && r % 2 == 0 && r < 8) { ribs.Beam(Dome(c, r) + Vector3.back * 2f, Dome(c + 1, r) + Vector3.back * 2f, 1.1f); if (c % 2 == 0) lights.Box(Dome(c + 0.5f, r) + new Vector3(0f, 1.5f, -3f), new Vector3(0.5f, 0.7f, 0.1f)); }
                    if (c % 4 == 0) ribs.Beam(Dome(c, r) + Vector3.back * 1.5f, Dome(c, r + 1) + Vector3.back * 1.5f, 1.7f);
                }
            Put(end, "Dome", w, wall);
            Put(end, "Dome Ribs", ribs, wall[1]);
            Put(end, "Dome Lamps", lights, hot);

            // The standing spindle, turned in steps, with the fire at its foot.
            var pole = Kits();
            void Turned(MeshKit[] k, Transform _, Vector2[] line)
            {
                const int around = 16;
                for (int i = 0; i + 1 < line.Length; i++)
                    for (int e = 0; e < around; e++)
                    {
                        float a = Mathf.PI * (1f + e / (float)around), b = Mathf.PI * (1f + (e + 1f) / around), m = (a + b) * 0.5f;
                        Vector3 P(Vector2 l, float t) => new Vector3(Mathf.Cos(t) * l.x, l.y, Mathf.Sin(t) * l.x * 0.6f);
                        float up = Mathf.Clamp01((line[i].x - line[i + 1].x) * 0.2f + 0.2f);
                        In(k, 0.12f + 0.75f * Mathf.Pow(Mathf.Abs(Mathf.Cos(m - 3.9f)), 7f) + 0.35f * Mathf.Pow(Mathf.Abs(Mathf.Cos(m - 5.6f)), 14f) + 0.15f * up).Quad(P(line[i], a), P(line[i], b), P(line[i + 1], b), P(line[i + 1], a), Vector3.back);
                    }
            }
            Turned(pole, end, new[] { new Vector2(17f, -46f), new Vector2(17f, -36f), new Vector2(12f, -33f), new Vector2(12f, -29f), new Vector2(7f, -26f), new Vector2(3.4f, -23f), new Vector2(2.6f, -20f), new Vector2(2.6f, 27f), new Vector2(5f, 28f), new Vector2(5.6f, 30f), new Vector2(5.6f, 35f), new Vector2(4f, 37f), new Vector2(2f, 39f), new Vector2(2f, 48f), new Vector2(0.2f, 56f) });
            Put(end, "Spindle", pole, metal);
            var grate = new Sculpt();
            for (int i = -5; i <= 5; i++) grate.Box(new Vector3(i * 2.6f, -39.5f + 0.02f * i * i, -11f), new Vector3(1.6f, 5f, 0.2f));
            Put(end, "Furnace", grate, hot);

            Transform o = now.Orbit = Joint(end, new Vector3(0f, Pivot, 0f));
            Transform slide = now.Collar = Joint(end, Vector3.zero);
            var sleeve = Kits();
            Turned(sleeve, slide, new[] { new Vector2(4.4f, -3f), new Vector2(5.8f, -2.4f), new Vector2(5.8f, -0.8f), new Vector2(4.6f, -0.4f), new Vector2(4.6f, 1.4f), new Vector2(5.8f, 1.8f), new Vector2(5.8f, 3f), new Vector2(3f, 3.4f) });
            Put(slide, "Sliding Collar", sleeve, metal);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2f - 1f;
                Transform arm = now.Arms[i] = Joint(o, new Vector3(s * 4.4f, 0f, 0f));
                var bar = new Sculpt();
                for (int e = -1; e <= 1; e += 2) bar.Beam(new Vector3(0f, 0f, e * 1.1f), new Vector3(0f, -ArmLong, e * 0.5f), 0.85f);
                for (int k = 1; k < 7; k++) bar.Box(new Vector3(0f, -k * 4.4f, 0f), new Vector3(0.6f, 0.6f, 2.2f - 0.15f * k));
                bar.Lathe(new[] { new Vector2(0f, -1.7f), new Vector2(1.7f, -1.6f), new Vector2(1.7f, 1.6f), new Vector2(0f, 1.7f) }, 12, Vector3.zero, Along).Lathe(new[] { new Vector2(0f, -1.3f), new Vector2(1.2f, -1.2f), new Vector2(1.2f, 1.2f), new Vector2(0f, 1.3f) }, 10, new Vector3(0f, -ArmLong * 0.5f, 0f), Along);
                Put(arm, "Arm", bar, metal[2]);
                Transform link = now.Links[i] = Joint(end, Vector3.zero);
                Part(link, "Link", MeshKit.Box(Vector3.one), metal[1], new Vector3(0f, 0f, 0.5f), Vector3.zero, new Vector3(1.1f, 0.9f, 1f));

                // The globe: iron, banded, lit from the fire below and a lamp above.
                Transform globe = now.Globes[i] = Joint(end, Vector3.zero);
                var g = Kits();
                const float big = 9.5f;
                const int around = 28, down = 18;
                for (int r = 0; r < down; r++)
                    for (int e = 0; e < around; e++)
                    {
                        float a0 = r * Mathf.PI / down, a1 = (r + 1f) * Mathf.PI / down, b0 = Mathf.PI * (1f + e / (float)around), b1 = Mathf.PI * (1f + (e + 1f) / around);
                        bool band = r == down / 2 || r == down / 2 - 1, groove = r == down / 2 + 1 || r == down / 2 - 2;
                        float size = band ? big * 1.035f : big;
                        Vector3 P(float a, float b) => new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                        Vector3 n = P((a0 + a1) * 0.5f, (b0 + b1) * 0.5f);
                        float lit = 0.06f + 0.55f * Mathf.Pow(Mathf.Max(0f, -n.y * 0.85f - n.z * 0.35f), 1.6f) + 0.95f * Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, new Vector3(-0.5f, 0.6f, -0.62f))), 14f) + (band ? 0.16f : 0f) - (groove ? 0.2f : 0f) + 0.06f * (Hash(r, e) - 0.5f);
                        In(g, lit).Quad(P(a0, b0) * size, P(a0, b1) * size, P(a1, b1) * size, P(a1, b0) * size, Vector3.back);
                    }
                Put(globe, "Mass", g, metal);
                var cap = new Sculpt().Lathe(new[] { new Vector2(0f, big + 2.4f), new Vector2(1.6f, big + 2f), new Vector2(1.8f, big + 0.4f), new Vector2(3.4f, big - 0.7f) }, 12, Vector3.zero, Quaternion.identity);
                Put(globe, "Mass Cap", cap, black);
            }
            now.Shine = Halo(end, new Vector3(0f, -38f, -14f), new Vector2(76f, 34f));
            now.Wash = Halo(end, new Vector3(0f, -30f, 20f), new Vector2(210f, 90f));
        }

        // ---------------------------------------------------------------- motion

        static float Seen(float z) => Ease(114f, 72f, z) * Ease(-13f, 6f, z);

        protected override void Live(float dt, float speed)
        {
            float flicker = 1f + 0.09f * Mathf.Sin(Clock * 6.1f) * Mathf.Sin(Clock * 2.3f) + 0.05f * Mathf.Sin(Clock * 13.7f);
            foreach (Soft s in now.Lights) Look.Fade(s.R, s.Fire ? blaze * (s.Strength * flicker * Seen(s.It.Pos.z)) : (s.It.Home == null ? gold : s.Own ? s.It.Home.Seen.Accent : Gold(s.It.Home.Seen)) * (s.Strength * Seen(s.It.Pos.z)), Color.black, 0.999f);
            // The beds of the furnaces breathe, each heat in its own time.
            if (now.Hall) for (int i = 2; i < Heats; i++) { Color c = heatNow[i] * (1f + 0.12f * Mathf.Sin(Clock * (1.1f + 0.4f * i) + i * 2f)); c.a = 1f; heat[i].SetColor(BaseColor, c); }
            foreach (Turning t in now.Turns) t.T.localRotation = Quaternion.AngleAxis(Mathf.Repeat(t.Rate * Clock, 360f), t.Axis) * t.Rest;
            if (!now.Hall)
            {
                Engines();
                Beyond();
                float sight = Sight(now.Run[0]);
                now.Wheel.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(Clock * 9f, 360f));
                now.Balls.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(Clock * 4.2f, 360f));
                Look.Fade(now.Shine, gold * (0.55f * sight), Color.black, 0.999f);
                Look.Fade(now.Wash, gold * (0.16f * sight), Color.black, 0.999f);
                return;
            }
            Horizon(now.End, FarOff);
            foreach (Rocker r in now.Rockers)
            {
                float along = Stroke * Mathf.Sin(Clock * Beat + r.Phase);
                r.Coupling.localPosition = r.Home + new Vector3(0f, 0f, along);
                r.Arm.localRotation = Quaternion.Euler(0f, r.Side * Mathf.Asin(along / r.Reach) * Mathf.Rad2Deg, 0f);
            }
            // The heavier the pace, the wider they swing. They are iron: they take their time about it.
            float pace = speed / Mathf.Max(1f, Rail.CurrentTheme.RailSpeed), want = Mathf.Clamp01(0.42f + 0.75f * (pace - 1f) + 0.06f * Mathf.Sin(Clock * 0.6f));
            height = Mathf.Lerp(height, want, 1f - Mathf.Exp(-0.9f * dt));
            orbit = Mathf.Repeat(orbit + Mathf.Lerp(38f, 96f, height) * dt, 360f);
            now.Orbit.localRotation = Quaternion.Euler(0f, orbit, 0f);
            float open = Mathf.Lerp(24f, 74f, height) * Mathf.Deg2Rad, drop = Mathf.Cos(open), wide = Mathf.Sin(open), collar = Pivot - ArmLong * drop;
            now.Collar.localPosition = new Vector3(0f, collar, 0f);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2f - 1f;
                now.Arms[i].localRotation = Quaternion.Euler(0f, 0f, s * open * Mathf.Rad2Deg);
                Vector3 On(float x, float y) => new Vector3(0f, y, 0f) + now.Orbit.localRotation * new Vector3(s * x, 0f, 0f);
                now.Globes[i].localPosition = On(4.4f + ArmLong * wide, Pivot - ArmLong * drop - 1f);
                Vector3 from = On(4.4f, collar), to = On(4.4f + ArmLong * 0.5f * wide, Pivot - ArmLong * 0.5f * drop);
                now.Links[i].localPosition = from;
                now.Links[i].localRotation = Quaternion.LookRotation(to - from);
                now.Links[i].localScale = new Vector3(1f, 1f, Vector3.Distance(from, to));
            }
            Look.Fade(now.Shine, gold * (0.6f + 0.06f * Mathf.Sin(Clock * 5.3f) * Mathf.Sin(Clock * 2.1f)), Color.black, 0.999f);
            Look.Fade(now.Wash, gold * 0.22f, Color.black, 0.999f);
        }
    }
}
