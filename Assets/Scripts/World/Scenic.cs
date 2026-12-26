using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The base for the scenery of stages 80, 82, 88, 93 and 100 (RSG-T91): things streaming past along the rail, wrapping round at
    /// whichever end they leave, plus landmarks that hold still far ahead. Scenery never collides, so all of it stays
    /// well outside the ring and is kept dim beside the red-edged things that do.
    /// </summary>
    public abstract partial class Scenic : MonoBehaviour
    {
        protected internal const float Back = Tunnel.CameraZ - 14f, Front = 190f, Span = Front - Back;

        protected internal sealed class Item
        {
            public Transform T;
            public Vector3 Pos, Spin;
            public float Mul = 1f;
            /// <summary>For its far shape (RSG-T216): since when it has been where it is, and whether it comes back somewhere else.</summary>
            public float Born = -9f;
            public bool Restless;
            /// <summary>The district it belongs to, or null (RSG-T252).</summary>
            internal District Home;
            internal FarShapes.Piece[] Pieces;
            /// <summary>Put away by a crossing until it comes round again (RSG-T295).</summary>
            internal bool Away;
        }

        protected Railscape Rail;
        protected readonly List<Item> Items = new List<Item>();
        protected float Clock;
        internal IReadOnlyList<Item> Streamed => Items;

        public void Init(Railscape rail)
        {
            Rail = rail;
            BuildSteady();
        }

        protected abstract void Build();
        /// <summary>Anything beyond scrolling: landmarks, lights, weather. Runs after the fog is set.</summary>
        protected virtual void Frame(float dt, float speed) { }
        /// <summary>Take the sector's colours, for scenery several sectors share (RSG-T103). Runs each time it is shown.</summary>
        protected virtual void Dress(Theme t)
        {
            float fog = Mathf.Clamp(Mathf.InverseLerp(t.FogStart, t.FogEnd, LandmarkZ - Tunnel.CameraZ), 0f, 0.93f);
            foreach (var kv in distant)
            {
                Color c = kv.Value;
                for (int i = 0; i < 3; i++) c[i] = Mathf.Max(0f, (c[i] - t.Fog[i] * fog) / (1f - fog));
                c.a = 1f;
                kv.Key.SetColor("_BaseColor", c);
            }
        }
        protected const float LandmarkZ = 112f;
        readonly List<KeyValuePair<Material, Color>> distant = new List<KeyValuePair<Material, Color>>();
        /// <summary>A colour for a landmark at LandmarkZ, seen through the haze as it is given: the fog's share is made up beforehand.</summary>
        protected Material Hazed(Color c)
        {
            Material m = SkyDome.Keep(new Material(Look.Glow(Color.white, 1f)));
            distant.Add(new KeyValuePair<Material, Color>(m, c));
            return m;
        }
        /// <summary>Does the place turn this piece to lie along the rail, and how it rests on top of that (RSG-T330)?</summary>
        internal virtual bool Laid(Item it, out Quaternion rest) { rest = Quaternion.identity; return false; }
        /// <summary>A streaming thing has just gone round to the far end again.</summary>
        protected virtual void Wrapped(Item it) { }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (on) { Clock = 0f; Dress(Rail.CurrentTheme); StandIn(); FarShapes.Showing(this); }
        }

        public void Tick(float dt, float speed)
        {
            Clock += dt;
            if (run != null) Travel(dt, speed);
            Theme t = Air(Rail.CurrentTheme);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = t.Fog;
            RenderSettings.fogStartDistance = t.FogStart;
            RenderSettings.fogEndDistance = t.FogEnd;
            if (Juice.I != null) Juice.I.Cam.backgroundColor = t.Background;
            foreach (Item it in Items)
            {
                it.Pos.z -= speed * it.Mul * dt;
                if (it.Pos.z < Back) { it.Pos.z += Span; if (it.Restless) it.Born = Time.time; Round(it); }
                else if (it.Pos.z > Front) { it.Pos.z -= Span; Round(it); }
                it.T.localPosition = it.Pos + Rail.Bend(Mathf.Min(it.Pos.z, 200f));
                if (it.Spin != Vector3.zero) it.T.Rotate(it.Spin * dt, Space.Self);
            }
            Frame(dt, speed);
            Smatter.Watch(this, dt);
            Mender.Watch(this, dt);
        }

        void Round(Item it)
        {
            if (it.Home != null || it.Away || (IsTorn && it.T.gameObject.activeSelf))
            {
                bool on = Shows(it.Home, it.Pos.z);
                it.T.gameObject.SetActive(on);
                it.Away = !on && it.Home == null;
            }
            Wrapped(it);
        }

        protected Item Stream(Transform t, Vector3 pos, Vector3 spin = default, float mul = 1f)
        {
            t.SetParent(transform, false);
            var it = new Item { T = t, Pos = pos, Spin = spin, Mul = mul, Home = making };
            Items.Add(it);
            return it;
        }

        protected Item Stream(string name, Mesh mesh, Material mat, Vector3 pos, Vector3 euler, Vector3 scale, Vector3 spin = default, float mul = 1f)
        {
            Transform t = Part(transform, name, mesh, mat, pos, euler, scale);
            return Stream(t, pos, spin, mul);
        }

        protected static Transform Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 euler, Vector3 scale)
        {
            Transform t = MeshKit.Child(parent, name, mesh, mat, pos, euler).transform;
            t.localScale = scale;
            return t;
        }

        protected Transform Node(string name, Vector3 pos)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(transform, false);
            t.localPosition = pos;
            return t;
        }

        /// <summary>A landmark pinned to the rail's horizon. It is never shown: the ship can't reach it (the owner's rule).</summary>
        protected void Horizon(Transform t, float z)
        {
            if (t.gameObject.activeSelf) t.gameObject.SetActive(false);
        }

        protected static Vector3 Around(float angle, float radius, float z) => new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);
        protected static float AnyZ => Back + Random.value * Span;
        protected static float AnyAngle => Random.value * Tunnel.TwoPi;

        /// <summary>A gear wheel in XY.</summary>
        protected static Mesh Gear(int teeth, float depth)
        {
            return MeshKit.Keep($"cog{teeth}{depth}", () =>
            {
                var s = new Sculpt();
                float h = depth * 0.5f, mid = -h * 0.4f, web = -h * 0.15f, rear = h * 0.5f;
                Vector3 At(float angle, float r, float z) => new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, z);
                for (int i = 0; i < teeth * 4; i++)
                {
                    int k = i % 4, j = (i + 1) % 4;
                    float a = (i / 4 + (k == 0 ? 0f : k == 1 ? 0.18f : k == 2 ? 0.45f : 0.63f)) * Tunnel.TwoPi / teeth;
                    float b = ((i + 1) / 4 + (j == 0 ? 0f : j == 1 ? 0.18f : j == 2 ? 0.45f : 0.63f)) * Tunnel.TwoPi / teeth;
                    float ra = k == 1 || k == 2 ? 1f : 0.82f, rb = j == 1 || j == 2 ? 1f : 0.82f;
                    Vector3 out_ = At((a + b) * 0.5f, 1f, 0f);
                    s.Face(At(a, ra, mid), At(b, rb, mid), At(b, rb, h), At(a, ra, h), out_);                                  // flank
                    s.Face(At(a, ra, mid), At(b, rb, mid), At(b, rb * 0.95f, -h), At(a, ra * 0.95f, -h), out_ + Vector3.back);  // bevel
                    s.Face(At(a, ra * 0.95f, -h), At(b, rb * 0.95f, -h), At(b, 0.66f, -h), At(a, 0.66f, -h), Vector3.back);     // rim
                    s.Face(At(a, 0.66f, -h), At(b, 0.66f, -h), At(b, 0.62f, web), At(a, 0.62f, web), Vector3.back - out_);
                    s.Face(At(a, 0.62f, web), At(b, 0.62f, web), At(b, 0.62f, h), At(a, 0.62f, h), -out_);
                    s.Face(At(a, ra, h), At(b, rb, h), At(b, 0.62f, h), At(a, 0.62f, h), Vector3.forward);
                }
                const int Around = 36;     // six spokes, two segments wide, with a window between each
                for (int i = 0; i < Around; i++)
                {
                    float a = i * Tunnel.TwoPi / Around, b = (i + 1) * Tunnel.TwoPi / Around;
                    Vector3 out_ = At((a + b) * 0.5f, 1f, 0f), side = At((a + b) * 0.5f + Mathf.PI * 0.5f, 1f, 0f);
                    void Plate(float r0, float r1)
                    {
                        s.Face(At(a, r0, web), At(b, r0, web), At(b, r1, web), At(a, r1, web), Vector3.back);
                        s.Face(At(a, r0, rear), At(b, r0, rear), At(b, r1, rear), At(a, r1, rear), Vector3.forward);
                    }
                    Plate(0f, 0.3f);
                    if (i % 6 < 2)
                    {
                        Plate(0.3f, 0.64f);
                        if (i % 6 == 0) s.Face(At(a, 0.3f, web), At(a, 0.64f, web), At(a, 0.64f, rear), At(a, 0.3f, rear), -side);
                        else s.Face(At(b, 0.3f, web), At(b, 0.64f, web), At(b, 0.64f, rear), At(b, 0.3f, rear), side);
                    }
                    else s.Face(At(a, 0.3f, web), At(b, 0.3f, web), At(b, 0.3f, rear), At(a, 0.3f, rear), out_);
                }
                return s.Done("cog");
            });
        }
    }

    /// <summary>The Cogworks (stage 80): inside a timekeeping engine the size of a moon, its master wheel turning at the far end.</summary>
    public sealed class Clockwork : Scenic
    {
        static readonly Color Brass = new Color(0.5f, 0.34f, 0.13f), DarkBrass = new Color(0.24f, 0.16f, 0.09f), Glow = new Color(1f, 0.75f, 0.35f);
        Transform face, slow, quick;

        protected override void Build()
        {
            Mesh[] gears = { Gear(12, 0.16f), Gear(18, 0.12f), Gear(26, 0.1f) };
            Material[] metal = { Skins.Of(Surface.Plate, new Color(0.5f, 0.39f, 0.23f), 13f, 0.07f), Skins.Of(Surface.Plate, DarkBrass * 1.4f, 9f, 0.06f), Skins.Of(Surface.Plate, new Color(0.38f, 0.25f, 0.18f), 16f, 0.06f) };
            for (int i = 0; i < 26; i++)
            {
                // Meshed in pairs: neighbours turn opposite ways.
                float r = Random.Range(5f, 13f), a = i * 2.4f, dir = i % 2 == 0 ? 1f : -1f;
                Transform g = Node("Gear", Vector3.zero);
                Part(g, "Wheel", gears[i % 3], metal[i % 3], Vector3.zero, Vector3.zero, new Vector3(r, r, r * 0.7f));
                Part(g, "Boss", MeshKit.Prism(8, 0.3f, 0.3f), metal[1], new Vector3(0f, 0f, -r * 0.08f), Vector3.zero, new Vector3(r, r, r * 0.6f));
                Part(g, "Pin", MeshKit.Octa(0.5f, 0.5f, 0.3f), Look.Glow(Glow, 1.1f), new Vector3(0f, 0f, -r * 0.2f), Vector3.zero, Vector3.one * (r * 0.14f));
                Stream(g, Around(a, 14.5f + r, Back + (i + 0.5f) * Span / 26f), new Vector3(0f, 0f, dir * 160f / r));
            }
            for (int i = 0; i < 10; i++)
                Stream("Shaft", MeshKit.Prism(8, 1f, 1f), metal[1], Around(i * Tunnel.TwoPi / 10f + 0.3f, 17f, AnyZ), Vector3.zero, new Vector3(1.1f, 1.1f, Random.Range(24f, 40f)));

            // The master wheel: a dark plated drum, twelve driven pistons round it, a furnace at the hub, and two armatures.
            face = Node("Master Wheel", Vector3.zero);
            Material iron = Hazed(new Color(0.055f, 0.038f, 0.028f)), worn = Hazed(new Color(0.34f, 0.23f, 0.12f)), hot = Hazed(new Color(1.2f, 0.48f, 0.15f));
            Part(face, "Drum", MeshKit.Prism(24, 1f, 0.02f), Hazed(new Color(0.19f, 0.13f, 0.08f)), Vector3.zero, Vector3.zero, Vector3.one * 30f);
            Part(face, "Teeth", gears[2], worn, new Vector3(0f, 0f, 1.5f), Vector3.zero, new Vector3(34f, 34f, 8f));
            Part(face, "Inner Wheel", gears[1], worn, new Vector3(0f, 0f, -1.6f), Vector3.zero, new Vector3(12f, 12f, 9f));
            Part(face, "Hub", MeshKit.Prism(8, 1f, 1f), iron, new Vector3(0f, 0f, -3.4f), Vector3.zero, new Vector3(5.4f, 5.4f, 3f));
            Part(face, "Furnace", MeshKit.Prism(8, 1f, 1f), hot, new Vector3(0f, 0f, -5f), Vector3.zero, new Vector3(2.4f, 2.4f, 0.4f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tunnel.TwoPi / 12f, turn = a * Mathf.Rad2Deg;
                bool main = i % 3 == 0;
                Part(face, "Cylinder", MeshKit.Box(Vector3.one), iron, Around(a, 25f, -2f), new Vector3(0f, 0f, turn), new Vector3(main ? 9f : 7f, main ? 4.4f : 2.8f, 3f));
                Part(face, "Rod", MeshKit.Box(Vector3.one), worn, Around(a, 18.5f, -2f), new Vector3(0f, 0f, turn), new Vector3(7f, 1f, 1f));
                if (main) Part(face, "Vent", MeshKit.Box(Vector3.one), hot, Around(a, 26f, -3.7f), new Vector3(0f, 0f, turn), new Vector3(4.4f, 0.7f, 0.2f));
            }
            face.localScale = Vector3.one * 0.85f;
            slow = Armature(15f, 3.4f);
            quick = Armature(22f, 2.2f);

            Transform Armature(float length, float width)
            {
                // A tapering girder with a cutter head at one end and its counterweight at the other.
                Transform h = new GameObject("Armature").transform;
                h.SetParent(face, false);
                h.localPosition = new Vector3(0f, 0f, -6f);
                var s = new Sculpt();
                for (int k = -1; k <= 1; k += 2) s.Beam(new Vector3(k * width * 0.5f, -length * 0.3f, 0f), new Vector3(k * width * 0.22f, length, 0f), width * 0.3f);
                for (int k = 0; k < 6; k++)
                {
                    float y = length * (0.12f + 0.15f * k), w = Mathf.Lerp(width * 0.5f, width * 0.22f, 0.3f + 0.12f * k);
                    s.Beam(new Vector3(-w * (k % 2 * 2 - 1), y, 0f), new Vector3(w * (k % 2 * 2 - 1), y + length * 0.13f, 0f), width * 0.16f);
                }
                s.Box(new Vector3(0f, -length * 0.38f, 0f), new Vector3(width * 2.2f, length * 0.22f, 2f)).Box(new Vector3(0f, length, 0f), new Vector3(width * 1.1f, width * 1.5f, 1.6f), Quaternion.Euler(0f, 0f, 45f));
                Part(h, "Girder", s.Done("armature"), iron, Vector3.zero, Vector3.zero, Vector3.one);
                return h;
            }
        }

        protected override void Frame(float dt, float speed)
        {
            Horizon(face, LandmarkZ);
            // The long armature steps with a small overshoot, like a real escapement.
            float step = Mathf.Floor(Clock), k = Mathf.Clamp01((Clock - step) * 7f);
            float over = k < 1f ? Mathf.Sin(k * Mathf.PI) * 0.25f : 0f;
            quick.localRotation = Quaternion.Euler(0f, 0f, -(step + k + over) * 6f);
            slow.localRotation = Quaternion.Euler(0f, 0f, -Clock * 0.5f + 40f);
        }
    }

    /// <summary>The Neon Mile (stage 82): between the towers of a night city, toward a swollen, dying star.</summary>
    public sealed class City : Scenic
    {
        static readonly Color[] Neon = { new Color(1f, 0.15f, 0.6f), new Color(0.2f, 0.9f, 1f), new Color(0.6f, 0.3f, 1f), new Color(1f, 0.6f, 0.15f) };
        Transform sun;

        protected override void Build()
        {
            Mesh box = MeshKit.Box(Vector3.one);
            // Real windows by the hundred (RSG-T173): warm offices, cold ones, and a pink block now and then.
            Material[] wall =
            {
                Skins.Of(Surface.Windows, new Color(0.1f, 0.09f, 0.17f), 12f, 0.05f, new Color(1.5f, 1f, 0.5f)),
                Skins.Of(Surface.Windows, new Color(0.07f, 0.1f, 0.17f), 14f, 0.05f, new Color(0.55f, 1.1f, 1.5f)),
                Skins.Of(Surface.Windows, new Color(0.13f, 0.08f, 0.16f), 10f, 0.05f, new Color(1.4f, 0.7f, 0.9f))
            };
            Material car = Skins.Of(Surface.Plate, new Color(0.12f, 0.12f, 0.18f), 3f);
            for (int i = 0; i < 44; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                bool back = i % 4 >= 2;
                float w = Random.Range(7f, 12f), h = Random.Range(26f, 60f), d = Random.Range(7f, 13f);
                Transform b = Node("Tower", Vector3.zero);
                Part(b, "Block", box, wall[i % 3], Vector3.zero, Vector3.zero, new Vector3(w, h, d));
                Color c = Neon[Random.Range(0, Neon.Length)];
                // Lit floors on the face toward you and the face over the street.
                for (int k = 0; k < 2; k++)
                {
                    float y = Random.Range(-h * 0.45f, h * 0.45f);
                    Part(b, "Floor", box, Look.Glow(k == 0 ? c : Color.Lerp(new Color(1f, 0.8f, 0.5f), c, 0.3f), k == 0 ? 1.3f : 0.55f), new Vector3(0f, y, 0f), Vector3.zero, new Vector3(w * 1.01f, k == 0 ? 0.7f : 0.28f, d * 1.01f));
                }
                if (i % 3 == 0) Part(b, "Sign", box, Look.Glow(c, 1.5f), new Vector3(-side * (w * 0.5f + 0.5f), Random.Range(-6f, 8f), -d * 0.5f), Vector3.zero, new Vector3(0.3f, 7f, 1.6f));
                Stream(b, new Vector3(side * ((back ? 32f : 18.5f) + w * 0.5f), h * 0.5f - 24f + (back ? 6f : 0f), Back + (i + 0.5f) * Span / 44f));
            }
            Material road = Look.Glow(Neon[1], 0.8f), dash = Look.Glow(Color.white, 0.8f);
            for (int i = 0; i < 14; i++)
            {
                float z = Back + i * Span / 14f;
                Stream("Dash", box, dash, new Vector3(0f, -17f, z), Vector3.zero, new Vector3(0.5f, 0.05f, 5f));
                Stream("Kerb", box, road, new Vector3(-13f, -17f, z), Vector3.zero, new Vector3(0.22f, 0.12f, 9f));
                Stream("Kerb", box, road, new Vector3(13f, -17f, z), Vector3.zero, new Vector3(0.22f, 0.12f, 9f));
            }
            // Traffic above and below: some you overtake, some that comes the other way.
            for (int i = 0; i < 30; i++)
            {
                bool toward = i % 2 == 0;
                Transform flier = Node("Car", Vector3.zero);
                Part(flier, "Body", box, car, Vector3.zero, Vector3.zero, new Vector3(1.3f, 0.5f, 2.8f));
                Part(flier, "Lights", box, Look.Glow(toward ? new Color(0.9f, 0.95f, 1f) : new Color(1f, 0.15f, 0.2f), 1.6f), new Vector3(0f, 0f, -1.45f), Vector3.zero, new Vector3(1.1f, 0.18f, 0.1f));
                float x = (toward ? -1f : 1f) * Random.Range(3f, 11f), y = i % 3 == 0 ? Random.Range(15f, 19f) : Random.Range(-16.5f, -14.5f);
                Stream(flier, new Vector3(x, y, AnyZ), default, toward ? Random.Range(1.5f, 1.9f) : Random.Range(0.35f, 0.6f));
            }
            sun = Node("Sun", Vector3.zero);
            // The star: solid, banded and darker toward the limb and the foot, half lost in the city's haze.
            const int bands = 36;
            const float r = 16.5f;     // it has to stand clear between the towers, or the ones lost in the haze would cut its edge
            Material[] heat = new Material[6];
            for (int i = 0; i < heat.Length; i++) heat[i] = Hazed(Color.Lerp(new Color(0.42f, 0.06f, 0.1f), new Color(1.05f, 0.4f, 0.16f), i / 5f));
            for (int layer = 0; layer < 3; layer++)
            {
                float size = r * (1f - layer * 0.13f);
                var k = new MeshKit[heat.Length];
                for (int i = 0; i < bands; i++)
                {
                    float y0 = Mathf.Lerp(-size, size, i / (float)bands), y1 = Mathf.Lerp(-size, size, (i + 1f) / bands), x0 = Mathf.Sqrt(Mathf.Max(0f, size * size - y0 * y0)), x1 = Mathf.Sqrt(Mathf.Max(0f, size * size - y1 * y1));
                    int h = Mathf.Clamp((int)(Mathf.InverseLerp(-r, r, y0) * 3.6f + 0.4f * Mathf.Sin(i * 1.9f) + layer), 0, heat.Length - 1);
                    (k[h] ?? (k[h] = new MeshKit())).Quad(new Vector3(-x0, y0, 0f), new Vector3(x0, y0, 0f), new Vector3(x1, y1, 0f), new Vector3(-x1, y1, 0f), Vector3.back);
                }
                for (int h = 0; h < k.Length; h++) if (k[h] != null) Part(sun, "Star", k[h].Build("star"), heat[h], new Vector3(0f, 0f, -layer * 0.5f), Vector3.zero, Vector3.one);
            }
        }

        protected override void Frame(float dt, float speed)
        {
            Horizon(sun, LandmarkZ);
            sun.localPosition += new Vector3(0f, 10f, 0f);
        }
    }

    /// <summary>The Stormwall (stage 88): down the throat of a hurricane, the clouds lit from inside.</summary>
    public sealed class Storm : Scenic
    {
        static Color Tone(float r, float g, float b) => new Color(r, g, b, 0.8f);
        readonly List<Item> rain = new List<Item>();
        Transform eye;
        float flash, next = 1.5f;

        protected override void Build()
        {
            Material[] mats = { Look.Cloud(Tone(0.28f, 0.33f, 0.48f), false), Look.Cloud(Tone(0.16f, 0.2f, 0.32f), false), Look.Cloud(Tone(0.44f, 0.49f, 0.68f), false) };
            for (int i = 0; i < 92; i++)
            {
                float a = i * 2.399f, size = Random.Range(3.5f, 8f), r = 13.5f + size + Random.Range(0f, 9f);
                Stream("Cloud", Look.CloudCard(i), mats[i % 3], Around(a, r, Back + (i + 0.5f) * Span / 92f), new Vector3(0f, 0f, Random.Range(0f, 360f)),
                    new Vector3(size * 1.9f, size * 1.6f, 1f), new Vector3(0f, 0f, Random.Range(-9f, 9f)), Random.Range(0.9f, 1.1f));
            }
            Material drop = Look.Glow(new Color(0.55f, 0.75f, 1f), 0.55f);
            for (int i = 0; i < 70; i++)
                rain.Add(Stream("Rain", MeshKit.Box(Vector3.one), drop, Around(AnyAngle, Random.Range(10f, 15f), AnyZ), Vector3.zero, new Vector3(0.05f, 0.05f, Random.Range(3f, 6f)), default, Random.Range(2.2f, 3f)));
            eye = Node("Eye", Vector3.zero);
            // The eye is cloud (RSG-T248): three long arms winding in on a pale light, each card drawn out along its arm.
            Material pale = Look.Cloud(new Color(0.18f, 0.28f, 0.46f, 0.55f), true), dim = Look.Cloud(new Color(0.08f, 0.13f, 0.26f, 0.6f), true);
            for (int arm = 0; arm < 3; arm++)
                for (int k = 0; k < 20; k++)
                {
                    float a = arm * Tunnel.TwoPi / 3f + k * 0.27f, r = 5f + k * 1.75f, size = 3.2f + k * 0.5f;
                    Part(eye, "Swirl", Look.CloudCard(arm + k), k < 8 ? pale : dim, Around(a, r, k * 0.15f), new Vector3(0f, 0f, a * Mathf.Rad2Deg + 68f), new Vector3(size * 2f, size * 0.95f, 1f));
                }
            for (int k = 0; k < 3; k++) Part(eye, "Heart", Look.CloudCard(k), pale, new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, k * 120f), Vector3.one * (6f + k * 2f));
        }

        protected override void Frame(float dt, float speed)
        {
            Horizon(eye, 125f);
            eye.Rotate(0f, 0f, 9f * dt, Space.Self);
            next -= dt;
            if (next <= 0f)
            {
                next = Random.Range(1.2f, 4f);
                flash = Random.Range(0.6f, 1f);
                AudioHub.I.Play(Sfx.BigBoom, 0.14f, 0.55f);
            }
            flash = Mathf.Max(0f, flash - dt * 2.6f);
            float f = flash * (0.6f + 0.4f * Mathf.Sin(Clock * 60f));
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.5f, 0.65f, 0.95f), f * 0.55f);
            if (Juice.I != null) Juice.I.Cam.backgroundColor = Color.Lerp(Juice.I.Cam.backgroundColor, new Color(0.3f, 0.4f, 0.65f), f * 0.5f);
        }
    }

    /// <summary>The Prism Halls (stage 93): light folded back on itself. Everything repeats six times round, and turns.</summary>
    public sealed class Prisms : Scenic
    {
        const int Fold = 6;
        readonly List<MeshRenderer> glass = new List<MeshRenderer>();
        readonly List<float> hue = new List<float>();

        protected override void Build()
        {
            for (int s = 0; s < 22; s++)
            {
                Transform ring = Node("Pattern", Vector3.zero);
                float r = Random.Range(15f, 21f), size = Random.Range(2f, 4.2f), lean = Random.Range(-40f, 40f), h = s / 22f;
                Mesh mesh = Crystal(s % 3);
                for (int i = 0; i < Fold; i++)
                    for (int m = -1; m <= 1; m += 2)     // each sixth is mirrored down its middle
                    {
                        float a = i * Tunnel.TwoPi / Fold + m * (0.12f + 0.05f * (s % 4));
                        Transform p = Part(ring, "Glass", mesh, Gem(), Around(a, r, 0f), new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f + m * lean), Vector3.one * size);
                        glass.Add(p.GetComponent<MeshRenderer>());
                        hue.Add(h);
                    }
                Stream(ring, new Vector3(0f, 0f, Back + (s + 0.5f) * Span / 22f), new Vector3(0f, 0f, s % 2 == 0 ? 16f : -16f));
            }
            for (int i = 0; i < glass.Count; i++) Tint(i, 0.7f);
            Mesh frame = MeshKit.Arc(0.97f, 1f, 0f, Tunnel.TwoPi, Fold, 0.03f);
            for (int i = 0; i < 7; i++)
                Stream("Frame", frame, Look.Glow(Jewel(i / 7f), 0.3f), new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 7f), Vector3.zero, Vector3.one * 24f, new Vector3(0f, 0f, i % 2 == 0 ? 22f : -22f));
        }

        /// <summary>Six-sided crystals with straight sides and a short slanted point, one or two smaller ones off the same foot.</summary>
        static Mesh Crystal(int kind) => MeshKit.Keep("prism-crystal" + kind, () =>
        {
            var k = new MeshKit();
            var tone = new List<Vector2>();
            // A facet takes one texel of the ramp: 0 to 5 the faces, 6 the bright edges, 7 the foot.
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, int shade)
            {
                k.TriFrom(a, b, c, inside);
                for (int n = 0; n < 3; n++) tone.Add(new Vector2((shade + 0.5f) / 8f, 0.5f));
            }
            void Point(float r, float length, float x, float lean, float foot)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, lean);
                Vector3 root = new Vector3(x, foot, lean * 0.004f);
                Vector3 At(Vector3 p) => root + q * p;
                float tip = r * 1.3f, shoulder = length - tip;
                var ring = new Vector3[12];     // a hexagon with its corners cut: the narrow cuts are the edges that catch light
                for (int i = 0; i < 12; i++)
                {
                    int c = i / 2;
                    float a = c * Tunnel.TwoPi / 6f, b = (c + (i % 2 == 0 ? -1 : 1)) * Tunnel.TwoPi / 6f;
                    ring[i] = Vector3.Lerp(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)), 0.09f) * r;
                }
                Vector3 apex = At(new Vector3(r * 0.22f, length, -r * 0.15f)), core = At(new Vector3(0f, length * 0.5f, 0f));
                for (int i = 0; i < 12; i++)
                {
                    int j = (i + 1) % 12, c = i / 2;
                    bool edge = i % 2 == 0;
                    Vector3 a0 = At(ring[i]), b0 = At(ring[j]);
                    Vector3 a1 = At(ring[i] + Vector3.up * shoulder), b1 = At(ring[j] + Vector3.up * shoulder);
                    Vector3 a2 = At(ring[i] * 0.92f + Vector3.up * (shoulder + r * 0.14f)), b2 = At(ring[j] * 0.92f + Vector3.up * (shoulder + r * 0.14f));
                    int side = edge ? 6 : c * 5 % 6;
                    Face(a0, b0, b1, core, side); Face(a0, b1, a1, core, side);
                    Face(a1, b1, b2, core, 6); Face(a1, b2, a2, core, 6);
                    Face(a2, b2, apex, core, edge ? 6 : (c * 5 + 3) % 6);
                    Face(At(Vector3.zero), a0, b0, core, 7);
                }
            }
            float w = kind == 0 ? 0.3f : kind == 1 ? 0.25f : 0.35f;
            Point(w, 2.8f, 0f, 0f, -1.4f);
            if (kind != 2) Point(w * 0.62f, kind == 0 ? 1.8f : 2.05f, w * 0.95f, -11f, -1.37f);
            if (kind != 0) Point(w * 0.48f, kind == 1 ? 1.15f : 1.6f, -w * 0.95f, kind == 1 ? 17f : 9f, -1.34f);
            Mesh mesh = k.Build("crystal");
            mesh.SetUVs(0, tone);
            return mesh;
        });

        static Material gem;

        /// <summary>Unlit glass whose ramp gives each facet its own tone; the colour comes from the renderer.</summary>
        static Material Gem()
        {
            if (gem != null) return gem;
            float[] tones = { 0.2f, 0.46f, 0.3f, 0.6f, 0.25f, 0.38f, 1f, 0.14f };
            var ramp = new Texture2D(tones.Length, 1, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < tones.Length; i++) ramp.SetPixel(i, 0, new Color(tones[i], tones[i], tones[i], 1f));
            ramp.Apply();
            gem = new Material(Look.Glow(Color.white, 1f)) { name = "prism-gem" };
            gem.SetTexture("_BaseMap", ramp);
            return gem;
        }

        // Cold blue, violet, smoky rose, pale teal.
        static readonly Color[] Jewels = { new Color(0.42f, 0.66f, 1f), new Color(0.66f, 0.48f, 1f), new Color(0.86f, 0.56f, 0.68f), new Color(0.54f, 0.9f, 0.9f) };

        static Color Jewel(float at)
        {
            float f = Mathf.Repeat(at, 1f) * Jewels.Length;
            int i = (int)f % Jewels.Length;
            return Color.Lerp(Jewels[i], Jewels[(i + 1) % Jewels.Length], f - (int)f);
        }

        void Tint(int i, float value)
        {
            Color c = Jewel(hue[i] + Clock * 0.06f) * value;
            c.a = 1f;
            Look.Fade(glass[i], c, c * 0.45f, 0.999f);
        }

        int turn;
        protected override void Frame(float dt, float speed)
        {
            // The colours wheel round: a slice of the glass each frame, so the cost stays flat.
            // It fades back while the Kaleidoscope is up, which is made of the same glass and has to stand out.
            float value = Game.I != null && Game.I.Boss != null ? 0.26f : 0.7f;
            for (int k = 0; k < 40; k++)
            {
                turn = (turn + 1) % glass.Count;
                Tint(turn, value);
            }
        }
    }

    /// <summary>The Event Horizon (stage 100): falling toward a black hole that grows for as long as you fly.</summary>
    public sealed class BlackHole : Scenic
    {
        Transform hole, disc, halo;

        protected override void Build()
        {
            for (int i = 0; i < 46; i++)
            {
                float size = Random.Range(0.8f, 3.6f);
                Stream("Wreckage", i % 3 == 0 ? MeshKit.Box(new Vector3(1.6f, 0.4f, 0.9f)) : Stones.Mesh(1f, 2, 0.24f, i % 6), i % 3 == 0 ? Skins.Of(Surface.Plate, new Color(0.34f, 0.33f, 0.4f), 3f, 0.08f) : Skins.Of(Surface.Rock, new Color(0.46f, 0.37f, 0.46f), 3.5f, 0.08f),
                    Around(AnyAngle, Random.Range(15f, 34f), AnyZ), Random.insideUnitSphere * 180f, Vector3.one * size, Random.insideUnitSphere * 70f, Random.Range(0.8f, 1.3f));
            }
            Mesh box = MeshKit.Box(Vector3.one);
            for (int i = 0; i < 90; i++)
                Stream("Light", box, Look.Glow(Color.Lerp(new Color(1f, 0.6f, 0.25f), new Color(0.65f, 0.5f, 1f), Random.value), 0.8f), Around(AnyAngle, Random.Range(11f, 40f), AnyZ), Vector3.zero, new Vector3(0.06f, 0.06f, Random.Range(3f, 9f)), default, Random.Range(1.4f, 2.4f));

            hole = Node("Black Hole", Vector3.zero);
            Part(hole, "Shadow", MeshKit.Ico(1f, 2), Look.Glow(new Color(0f, 0f, 0f, 1f), 1f), Vector3.zero, Vector3.zero, Vector3.one);
            halo = Part(hole, "Light Ring", MeshKit.Arc(1.02f, 1.1f, 0f, Tunnel.TwoPi, 64, 0.02f), Look.Glow(new Color(1f, 0.85f, 0.6f), 2f), new Vector3(0f, 0f, -0.2f), Vector3.zero, Vector3.one);
            disc = new GameObject("Disc").transform;
            disc.SetParent(hole, false);
            disc.localRotation = Quaternion.Euler(76f, 0f, 18f);
            for (int i = 0; i < 9; i++)
            {
                float r = 1.3f + i * 0.17f;
                Color c = Color.Lerp(new Color(1f, 0.9f, 0.7f), new Color(0.9f, 0.2f, 0.12f), i / 8f);
                Part(disc, "Band", MeshKit.Arc(r, r + 0.12f, i * 1.3f, Tunnel.TwoPi * 0.86f, 48, 0.02f), Look.Glow(c, 1.7f - i * 0.13f), Vector3.zero, Vector3.zero, Vector3.one);
            }
        }

        protected override void Frame(float dt, float speed)
        {
            Horizon(hole, 126f);
            float size = 11f + 14f * Mathf.Clamp01(Clock / 220f);
            hole.localScale = Vector3.one * size;
            for (int i = 0; i < disc.childCount; i++) disc.GetChild(i).Rotate(0f, 0f, (95f - i * 8f) * dt, Space.Self);
            halo.localScale = Vector3.one * (1f + 0.012f * Mathf.Sin(Clock * 7f));
        }
    }
}
