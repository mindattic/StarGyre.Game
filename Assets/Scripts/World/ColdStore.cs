using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The cryogenic vault under the laboratory (RSG-T228, stage 54): a frozen mausoleum of machinery. Tier on tier of
    /// containment cells stand in their frames down both sides, every door open and grown over with frost; aisles of more go
    /// off into blue dark. Stalled carriers hang on the transfer rails, burst pipes have frozen as they ran, cold vapour pours
    /// off each tier and lies on the floor, and the work lights fail a bank at a time and stutter back. The way to Cell Nine
    /// is through the hall that flooded and froze (RSG-T253, ColdStoreDistricts.cs).
    /// </summary>
    public sealed partial class ColdStore : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<ColdStore>(Scenery.ColdStore, new Biome
        {
            FogStart = 28f, FogEnd = 150f, Natural = Kin.Ice, Beams = Kin.Plate, Room = 12f,
            Round = new Surrounds.Place { Ground = Surface.Plate, Y = Floor, Rough = 0f, Rise = 0f, Reach = 110f, Tile = 16f, Tone = 0.42f, Banks = 36, Thick = 0.32f, Size = 24f, Tint = 0.06f, Pale = 0.3f, From = 205f, To = 335f }
        });

        const int Bays = 11, Tiers = 5, Cells = 4, Falls = 34, Lying = 16, Glints = 70;
        const float Ends = 150f, Long = Span / Bays, Floor = -20f, Low = -18f, Tier = 7.6f, Lip = 15.6f, Middle = 18.4f, Back2 = 22f;

        Material steel, dark, rime, plate, spark;
        Material[] frame, lamp, wash;
        readonly List<(Material[] Frame, Material[] Lamp, Material[] Wash, District Of)> banks = new List<(Material[], Material[], Material[], District)>();
        District[] run;
        readonly List<Item> bays = new List<Item>(), falls = new List<Item>(), lying = new List<Item>(), glints = new List<Item>();
        readonly List<Vector3> fallFrom = new List<Vector3>();
        readonly List<float> glintSize = new List<float>();
        readonly float[] outAt = new float[Bays], backAt = new float[Bays];
        Color vapour;
        float nextOut;
        MaterialPropertyBlock block;
        static readonly int BaseId = Shader.PropertyToID("_BaseColor"), EmissionId = Shader.PropertyToID("_EmissionColor");

        // ---------------------------------------------------------------- one bay, sorted by what it is made of

        sealed class Bay
        {
            public readonly Sculpt Frame = new Sculpt(), Steel = new Sculpt(), Dark = new Sculpt(), Rime = new Sculpt(), Plate = new Sculpt(), Lamp = new Sculpt(), Spark = new Sculpt();
            public Mesh[] Done(string name) => new[] { Frame.Done(name), Steel.Done(name), Dark.Done(name), Rime.Done(name), Plate.Done(name), Lamp.Done(name), Spark.Done(name) };
        }

        Transform Dressed(string name, Mesh[] m, int bank)
        {
            Transform t = Node(name, Vector3.zero);
            Material[] with = { frame[bank], steel, dark, rime, plate, lamp[bank], spark };
            for (int i = 0; i < m.Length; i++) if (m[i].vertexCount > 0) Part(t, name, m[i], with[i], Vector3.zero, Vector3.zero, Vector3.one);
            return t;
        }

        protected override void Raise()
        {
            run = Course();
            Then(() => { foreach (Item it in Items) it.Restless = true; });          // nothing of a hall lies beyond its end
        }

        /// <summary>Everything the store is made of, in the colours of whichever district is being made, and its own banks of lights.</summary>
        void Stock()
        {
            steel = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.12f) * 0.4f, 0.1f, Surface.Plate, 5f);
            dark = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.6f) * 0.3f, 0.08f, Surface.Plate, 4f);
            rime = Solid(t => Color.Lerp(t.Rock, Color.white, 0.3f) * 0.46f, 0.2f, Surface.Ice, 4f);
            plate = Shine(t => Color.Lerp(t.Rock, Color.white, 0.25f) * 0.7f);
            spark = Shine(t => t.Accent * 1.5f);
            frame = new Material[Bays]; lamp = new Material[Bays]; wash = new Material[Bays];
            banks.Add((frame, lamp, wash, Making));
            for (int i = 0; i < Bays; i++)
            {
                frame[i] = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.35f) * 0.36f, 0.2f, Surface.Plate, 6f);
                lamp[i] = Shine(t => Color.white);
                wash[i] = Look.Halo(Color.white, 0.2f);
            }
        }

        async void Racks()
        {
            Stock();
            var rack = new Mesh[3][];
            await Slices.Breath;
            for (int i = 0; i < rack.Length; i++) rack[i] = Rack(i);
            Mesh[] aisle = Aisle();
            Mesh[][] rail = { Transfer(false), Transfer(true) }, floor = { Under(0), Under(1), Under(2) }, pipe = { Pipe(false), Pipe(true) };
            Mesh curtain = Curtain();
            for (int i = 0; i < Bays; i++)
            {
                await Slices.Breath;
                float z = Back + (i + 0.5f) * Long;
                for (int s = 0; s < 2; s++)
                {
                    float hand = s == 0 ? 1f : -1f;
                    bool gap = (i + s * 2) % 4 == 2;
                    Transform b = Dressed(gap ? "Cross Aisle" : "Cell Rack", gap ? aisle : rack[(i + s) % 3], i);
                    b.localRotation = Quaternion.Euler(0f, s * 180f, 0f);
                    Item it = Aim(Stream(b, new Vector3(0f, 0f, z)));
                    if (s == 0) bays.Add(it);
                    // The work lights' wash down the face of the rack.
                    Transform w = Node("Wash", Vector3.zero);
                    for (int k = 0; k < 2; k++) Part(w, "Wash", curtain, wash[i], new Vector3(hand * 15f, 18.6f, k * 10f - 5f), Vector3.zero, new Vector3(hand, 36f, 1f));
                    Aim(Stream(w, new Vector3(0f, 0f, z)));
                    Number(i * 2 + s + 1, new Vector3(hand * 14.9f, 0.6f, z - Long * 0.5f + 0.35f), i);
                    Transform p = Dressed("Main", pipe[(i * 3 + s * 2) % 5 == 0 ? 1 : 0], i);
                    p.localRotation = Quaternion.Euler(0f, s * 180f, 0f);
                    Aim(Stream(p, new Vector3(0f, 0f, z)));
                }
                Aim(Stream(Dressed("Transfer Rail", rail[i % 3 == 1 ? 1 : 0], i), new Vector3(0f, 0f, z)));
                Aim(Stream(Dressed("Vault Floor", floor[i % 3], i), new Vector3(0f, 0f, z)));
            }
            Vault();
            Carriers();
            Gantries();
            Cold();
        }

        // ---------------------------------------------------------------- the cells

        static float TierY(int i) => Low + i * Tier;

        /// <summary>A bay of the right-hand rack: five decks in a frame, four cells to each, its front at Lip and its back walled in.</summary>
        static Mesh[] Rack(int kind)
        {
            var b = new Bay();
            const float half = Long * 0.5f;
            float top = TierY(Tiers) + 0.6f;
            // Posts of rolled steel, two to a bay, front and back.
            for (int p = 0; p < 2; p++)
                foreach (float x in new[] { Lip + 0.3f, Back2 - 0.3f })
                {
                    float z = -half + p * half;
                    float mid = (Floor + top) * 0.5f, tall = top - Floor;
                    b.Frame.Box(new Vector3(x, mid, z), new Vector3(0.14f, tall, 0.5f)).Box(new Vector3(x - 0.26f, mid, z), new Vector3(0.12f, tall, 0.62f)).Box(new Vector3(x + 0.26f, mid, z), new Vector3(0.12f, tall, 0.62f));
                    b.Frame.Box(new Vector3(x, Floor + 0.25f, z), new Vector3(1.1f, 0.5f, 1.2f));
                    if (x < Middle) Crust(b, new Vector3(x - 0.2f, Floor + 0.5f, z), 1f, 3);
                }
            // Behind: panelled wall, ribbed.
            b.Dark.Face(new Vector3(Back2, Floor, -half), new Vector3(Back2, Floor, half), new Vector3(Back2, top, half), new Vector3(Back2, top, -half), Vector3.left);
            for (int i = 0; i < 8; i++) b.Dark.Box(new Vector3(Back2 - 0.15f, (Floor + top) * 0.5f, -half + (i + 0.5f) * Long / 8f), new Vector3(0.3f, top - Floor, 0.3f));
            for (int t = 0; t <= Tiers; t++)
            {
                float y = TierY(t);
                // The deck, its channel-section edge, a toe board and the cable tray slung under it.
                b.Frame.Box(new Vector3((Lip + Back2) * 0.5f, y - 0.12f, 0f), new Vector3(Back2 - Lip, 0.16f, Long));
                b.Frame.Box(new Vector3(Lip, y - 0.35f, 0f), new Vector3(0.12f, 0.7f, Long)).Box(new Vector3(Lip + 0.2f, y - 0.66f, 0f), new Vector3(0.4f, 0.1f, Long)).Box(new Vector3(Lip + 0.12f, y + 0.06f, 0f), new Vector3(0.34f, 0.1f, Long));
                for (int i = 0; i < 5; i++) b.Frame.Box(new Vector3((Lip + Back2) * 0.5f, y - 0.36f, -half + (i + 0.5f) * Long / 5f), new Vector3(Back2 - Lip - 0.4f, 0.34f, 0.16f));
                b.Dark.Tube(new[] { new Vector3(Lip + 0.75f, y - 0.62f, -half), new Vector3(Lip + 0.75f, y - 0.8f, 0f), new Vector3(Lip + 0.75f, y - 0.62f, half) }, new[] { 0.13f, 0.13f, 0.13f }, 5);
                if (t > 0)
                {
                    Icicles(b, new Vector3(Lip + 0.02f, y - 0.68f, -half), new Vector3(Lip + 0.02f, y - 0.68f, half), 17, 2.3f, kind * 7 + t);
                    for (int i = 0; i < 2; i++)
                    {
                        float z = -half + (i + 0.5f) * half;
                        b.Dark.Box(new Vector3(Lip + 1.25f, y - 0.62f, z), new Vector3(0.5f, 0.24f, 4f));
                        b.Lamp.Box(new Vector3(Lip + 1.2f, y - 0.77f, z), new Vector3(0.3f, 0.08f, 3.7f));
                    }
                }
                if (t == Tiers) break;
                // Rime drifted along the edge, thick here and bare there.
                for (int i = 0; i < 6; i++)
                    if (Hash(i + kind * 9, t) > 0.3f) b.Rime.Lump(new Vector3(Lip + 0.45f, y + 0.05f, -half + (i + 0.5f) * Long / 6f), new Vector3(0.55f, 0.28f + 0.3f * Hash(i, t + kind), 2.1f), Quaternion.identity, 0.19f, 7, 4);
                for (int c = 0; c < Cells; c++) Cell(b, new Vector3(Middle, y, -half + (c + 0.5f) * Long / Cells), kind * 5 + t * Cells + c);
                // A brace across one end of the bay.
                if ((t + kind) % 2 == 0) b.Frame.Beam(new Vector3(Back2 - 0.5f, y, -half), new Vector3(Back2 - 0.5f, y + Tier - 0.4f, 0f), 0.22f);
            }
            return b.Done("cell-rack");
        }

        /// <summary>An upright containment cell facing the hall: plinth, ribbed shell, cap and pipes, and its door swung out on frosted hinges.</summary>
        static void Cell(Bay b, Vector3 at, int n)
        {
            const float r = 1.5f, tall = 4.7f, open = 125f * Mathf.Deg2Rad;
            float foot = 0.95f;
            Vector3 On(float a, float far, float y) => at + new Vector3(Mathf.Cos(a) * far, y, Mathf.Sin(a) * far);
            Vector3 Up(float y) => at + Vector3.up * y;
            b.Dark.Tube(new[] { Up(0f), Up(0.3f), Up(0.72f), Up(foot) }, new[] { 1.95f, 1.95f, 1.6f, 1.6f }, 10);
            b.Steel.Tube(new[] { Up(foot + tall), Up(foot + tall + 0.35f), Up(foot + tall + 0.8f), Up(foot + tall + 1.05f) }, new[] { 1.78f, 1.78f, 1.25f, 0.45f }, 10);
            const int parts = 8;
            for (int i = 0; i < parts; i++)
            {
                float a = Mathf.Lerp(-open, open, i / (float)parts), c = Mathf.Lerp(-open, open, (i + 1f) / parts), m = (a + c) * 0.5f;
                var o = new Vector3(Mathf.Cos(m), 0f, Mathf.Sin(m));
                if (m < -1f || m > 1f) b.Steel.Face(On(a, r, foot), On(c, r, foot), On(c, r, foot + tall), On(a, r, foot + tall), o);     // its back is never seen
                b.Dark.Face(On(a, r - 0.14f, foot), On(c, r - 0.14f, foot), On(c, r - 0.14f, foot + tall), On(a, r - 0.14f, foot + tall), -o);
            }
            for (int s = -1; s <= 1; s += 2) b.Steel.Beam(On(s * open, r - 0.05f, foot), On(s * open, r - 0.05f, foot + tall), 0.26f);
            // Pipes to the deck above, and a feed down the side.
            b.Dark.Tube(new[] { Up(foot + tall + 0.9f), Up(Tier - 0.4f) }, new[] { 0.26f, 0.26f }, 6);
            Vector3 side = new Vector3(-0.35f, 0f, 1.95f);
            b.Dark.Tube(new[] { at + side, at + side + Vector3.up * 5.9f, Up(6.5f) + side * 0.4f }, new[] { 0.12f, 0.12f, 0.12f }, 5);

            // The door: the piece missing from the shell, hung on one jamb.
            float hand = Hash(n, 1) < 0.5f ? 1f : -1f, swing = Hash(n, 2) < 0.16f ? 0.6f : 1.5f + 0.9f * Hash(n, 3);
            Vector3 hinge = On(hand * open, r, 0f) - at;
            Quaternion turned = Quaternion.AngleAxis(hand * swing * Mathf.Rad2Deg, Vector3.up);
            Vector3 Leaf(float u, float far, float y)
            {
                float a = hand * Mathf.Lerp(open, Tunnel.TwoPi - open, u);
                return at + hinge + turned * (new Vector3(Mathf.Cos(a) * far, 0f, Mathf.Sin(a) * far) - hinge) + Vector3.up * y;
            }
            float y0 = foot + 0.1f, y1 = foot + tall - 0.1f;
            Vector3 heart = at + hinge + turned * -hinge;
            for (int i = 0; i < 5; i++)
            {
                float u = i / 5f, w = (i + 1f) / 5f;
                Vector3 o = Leaf((u + w) * 0.5f, r, 0f) - heart;
                b.Steel.Face(Leaf(u, r + 0.08f, y0), Leaf(w, r + 0.08f, y0), Leaf(w, r + 0.08f, y1), Leaf(u, r + 0.08f, y1), o);
                b.Dark.Face(Leaf(u, r - 0.1f, y0), Leaf(w, r - 0.1f, y0), Leaf(w, r - 0.1f, y1), Leaf(u, r - 0.1f, y1), -o);
                b.Steel.Face(Leaf(u, r - 0.1f, y1), Leaf(w, r - 0.1f, y1), Leaf(w, r + 0.08f, y1), Leaf(u, r + 0.08f, y1), Vector3.up);
                if (i == 0 || i == 4) continue;
                foreach (float y in new[] { y0 + 0.5f, y1 - 0.6f }) b.Dark.Beam(Leaf(u, r + 0.14f, y), Leaf(w, r + 0.14f, y), 0.2f);
            }
            b.Steel.Beam(Leaf(1f, r, y0), Leaf(1f, r, y1), 0.2f).Beam(Leaf(0f, r, y0), Leaf(0f, r, y1), 0.24f);
            b.Dark.Beam(Leaf(0.4f, r + 0.3f, 3.1f), Leaf(0.6f, r + 0.3f, 3.7f), 0.12f).Beam(Leaf(0.4f, r + 0.3f, 3.7f), Leaf(0.6f, r + 0.3f, 3.1f), 0.12f);       // the hand wheel
            // Frost: over the hinges, down the leaf, along the sill.
            foreach (float y in new[] { y0 + 0.7f, y1 - 0.7f }) b.Rime.Lump(at + hinge + Vector3.up * y, new Vector3(0.36f, 0.6f, 0.36f), Quaternion.identity, 0.19f, 6, 4);
            b.Rime.Lump(Leaf(0.55f, r + 0.02f, y0 + 0.2f), new Vector3(0.5f, 0.5f, 0.5f), Quaternion.identity, 0.19f, 6, 4);
            b.Rime.Lump(On(Mathf.PI, r + 0.1f, foot), new Vector3(0.35f, 0.16f, 0.9f), Quaternion.identity, 0.19f, 6, 4);

            // Inside: the frame that held it. A few still have their light on, and a few have filled with ice.
            float inside = Hash(n, 4);
            b.Steel.Beam(On(0f, 1.15f, foot), On(0f, 1.15f, foot + tall), 0.3f);
            for (int s = -1; s <= 1; s += 2) b.Steel.Beam(at + new Vector3(1.1f, 3.9f, 0f), at + new Vector3(0.1f, 3.4f, s * 0.8f), 0.14f).Beam(at + new Vector3(1.1f, 2.2f, 0f), at + new Vector3(0.2f, 1.9f, s * 0.6f), 0.14f);
            if (inside < 0.16f) for (int s = -1; s <= 1; s += 2) b.Spark.Box(at + new Vector3(0.9f, foot + tall * 0.5f, s * 0.55f), new Vector3(0.1f, tall * 0.8f, 0.14f));
            else if (inside < 0.36f)
            {
                b.Rime.Lump(Up(foot + 1.3f), new Vector3(1.1f, 1.9f, 1.05f), Quaternion.Euler(0f, n * 50f, 6f), 0.19f, 7, 6);
                b.Rime.Lump(Up(foot + 0.3f) + Vector3.left * 0.9f, new Vector3(0.8f, 0.5f, 0.9f), Quaternion.identity, 0.19f, 7, 4);
            }

            // Its number, on the plinth.
            Vector3 face = at + new Vector3(-1.93f, 0.52f, 0f);
            b.Dark.Box(face, new Vector3(0.12f, 0.86f, 1.6f));
            Digits(b.Plate, n % 12 + 1, face + Vector3.left * 0.08f, Vector3.back, Vector3.up, 0.6f);
        }

        // The seven strokes of a stencilled figure: top, upper right, lower right, bottom, lower left, upper left, middle.
        static readonly int[] Strokes = { 0b0111111, 0b0000110, 0b1011011, 0b1001111, 0b1100110, 0b1101101, 0b1111101, 0b0000111, 0b1111111, 0b1101111 };
        static readonly Vector4[] Stroke =
        {
            new Vector4(-1f, 2f, 1f, 2f), new Vector4(1f, 2f, 1f, 0f), new Vector4(1f, 0f, 1f, -2f), new Vector4(-1f, -2f, 1f, -2f),
            new Vector4(-1f, 0f, -1f, -2f), new Vector4(-1f, 2f, -1f, 0f), new Vector4(-1f, 0f, 1f, 0f)
        };

        /// <summary>A two-figure number painted on a plate: right and up as the reader sees them.</summary>
        static void Digits(Sculpt on, int number, Vector3 at, Vector3 right, Vector3 up, float tall)
        {
            float u = tall * 0.25f, thick = tall * 0.045f;
            Vector3 toward = Vector3.Cross(right, up);
            if (Mathf.Abs(toward.x) > 0.5f) toward = Vector3.left; else toward = Vector3.back;
            for (int d = 0; d < 2; d++)
            {
                int figure = d == 0 ? number / 10 % 10 : number % 10;
                Vector3 mid = at + right * ((d - 0.5f) * tall * 0.78f);
                for (int s = 0; s < 7; s++)
                {
                    if ((Strokes[figure] >> s & 1) == 0) continue;
                    Vector3 a = mid + right * (Stroke[s].x * u * 0.9f) + up * (Stroke[s].y * u), b = mid + right * (Stroke[s].z * u * 0.9f) + up * (Stroke[s].w * u);
                    Vector3 along = (b - a).normalized, wide = Vector3.Cross(along, toward) * thick;
                    a += along * thick * 0.7f; b -= along * thick * 0.7f;       // a stencil's bridges
                    on.Face(a - wide, a + wide, b + wide, b - wide, toward);
                }
            }
        }

        static void Icicles(Bay b, Vector3 from, Vector3 to, int n, float longest, int seed)
        {
            for (int i = 0; i < n; i++)
            {
                float h = Hash(i * 3 + seed, seed * 5), size = longest * (0.12f + 0.88f * h * h * h), thick = 0.05f + size * 0.07f;
                Vector3 p = Vector3.Lerp(from, to, (i + 0.15f + 0.7f * Hash(i, seed + 9)) / n);
                b.Rime.Tube(new[] { p + Vector3.up * 0.12f, p + Vector3.down * size * 0.4f + Vector3.right * thick * 0.4f, p + Vector3.down * size }, new[] { thick * 1.5f, thick * 0.8f, 0f }, 5);
            }
        }

        /// <summary>Rime grown up round the foot of something.</summary>
        static void Crust(Bay b, Vector3 at, float size, int lumps)
        {
            for (int i = 0; i < lumps; i++)
            {
                float a = i * 2.4f + at.z;
                b.Rime.Lump(at + new Vector3(Mathf.Cos(a) * 0.5f, -0.1f, Mathf.Sin(a) * 0.6f) * size, new Vector3(0.7f, 0.45f + 0.3f * Hash(i, (int)at.z), 0.8f) * size, Quaternion.Euler(0f, i * 50f, 0f), 0.19f, 7, 4);
            }
        }

        /// <summary>A gap in the right-hand rack: an aisle between two more racks, running straight out from the hall into the dark.</summary>
        static Mesh[] Aisle()
        {
            var b = new Bay();
            const float half = Long * 0.5f, wide = 5.6f, to = 100f;
            float top = TierY(Tiers) + 0.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                float face = s * wide, back = s * half;
                for (int t = 0; t <= Tiers; t++)
                {
                    float y = TierY(t);
                    b.Frame.Box(new Vector3((Lip + to) * 0.5f, y - 0.2f, (face + back) * 0.5f), new Vector3(to - Lip, 0.18f, half - wide)).Box(new Vector3((Lip + to) * 0.5f, y - 0.35f, face), new Vector3(to - Lip, 0.7f, 0.14f));
                    b.Frame.Box(new Vector3(Lip, y - 0.35f, (face + back) * 0.5f), new Vector3(0.14f, 0.7f, half - wide));
                    if (t > 0) Icicles(b, new Vector3(Lip, y - 0.68f, face - s * 0.05f), new Vector3(Lip + 24f, y - 0.68f, face - s * 0.05f), 14, 2.2f, t * 3 + s);
                    if (t == Tiers) break;
                    for (int c = 0; c < 15; c++)
                    {
                        // Plainer cells: seen down the aisle, never close.
                        Vector3 at = new Vector3(Lip + 3f + c * 5.4f, y, face + s * 2.1f);
                        Vector3 Up(float h) => at + Vector3.up * h;
                        bool ajar = Hash(c + s, t) < 0.75f;
                        b.Dark.Tube(new[] { Up(0f), Up(0.9f), Up(1f), Up(5.6f) }, new[] { 1.9f, 1.7f, 1.36f, 1.36f }, 8);
                        b.Steel.Tube(new[] { Up(5.6f), Up(6f), Up(6.7f) }, new[] { 1.75f, 1.75f, 0.6f }, 8);
                        for (int e = -1; e <= 1; e += 2) b.Steel.Beam(at + new Vector3(e * 1.2f, 0.9f, -s * 1f), at + new Vector3(e * 1.2f, 5.6f, -s * 1f), 0.3f);
                        if (ajar) b.Steel.Box(at + new Vector3(1.75f, 3.3f, -s * 1.9f), new Vector3(0.16f, 4.4f, 2.1f), Quaternion.Euler(0f, s * 28f, 0f));
                        b.Rime.Lump(at + new Vector3(0f, 0.95f, -s * 1.4f), new Vector3(1.2f, 0.28f, 0.5f), Quaternion.identity, 0.19f, 6, 4);
                        if (Hash(c * 3, t + s * 2) < 0.12f) b.Spark.Box(at + new Vector3(0f, 3.3f, -s * 1.42f), new Vector3(0.24f, 3.2f, 0.08f));
                    }
                }
                for (int p = 0; p < 8; p++)
                {
                    float x = Lip + 0.3f + p * 11f;
                    b.Frame.Box(new Vector3(x, (Floor + top) * 0.5f, face), new Vector3(0.5f, top - Floor, 0.24f)).Box(new Vector3(x, (Floor + top) * 0.5f, face + s * 0.26f), new Vector3(0.16f, top - Floor, 0.5f));
                }
                b.Dark.Face(new Vector3(Lip + 0.2f, Floor, back), new Vector3(to, Floor, back), new Vector3(to, top, back), new Vector3(Lip + 0.2f, top, back), Vector3.back * s);
                b.Rime.Lump(new Vector3(Lip + 0.6f, Floor + 0.2f, face), new Vector3(1.5f, 0.9f, 1.2f), Quaternion.identity, 0.19f, 8, 5);
            }
            // Its own roof, ducts and lamps, one after another into the dark.
            b.Dark.Box(new Vector3((Lip + to) * 0.5f, top + 0.4f, 0f), new Vector3(to - Lip, 0.4f, Long));
            b.Steel.Tube(new[] { new Vector3(Lip, top - 1.2f, -2f), new Vector3(to, top - 1.2f, -2f) }, new[] { 0.8f, 0.8f }, 8);
            for (int i = 0; i < 9; i++)
            {
                float x = Lip + 4f + i * 9f;
                b.Dark.Box(new Vector3(x, top - 0.9f, 1.6f), new Vector3(3.4f, 0.5f, 0.9f));
                b.Lamp.Box(new Vector3(x, top - 1.2f, 1.6f), new Vector3(3f, 0.12f, 0.5f));
                b.Steel.Beam(new Vector3(x, top - 1.2f, -5.5f), new Vector3(x, top - 1.2f, 5.5f), 0.3f);
            }
            return b.Done("cross-aisle");
        }

        /// <summary>The bay's number on a board at its first post, turned to whoever comes down the hall.</summary>
        void Number(int n, Vector3 at, int bank)
        {
            var b = new Bay();
            b.Dark.Box(Vector3.zero, new Vector3(2f, 2f, 0.18f));
            b.Frame.Box(new Vector3(0f, 1.05f, 0f), new Vector3(2.2f, 0.16f, 0.34f)).Box(new Vector3(0f, -1.05f, 0f), new Vector3(2.2f, 0.16f, 0.34f));
            b.Rime.Lump(new Vector3(0.3f, 1.12f, 0f), new Vector3(0.7f, 0.18f, 0.3f), Quaternion.identity, 0.19f, 6, 4);
            Icicles(b, new Vector3(-0.9f, -1.1f, 0f), new Vector3(0.9f, -1.1f, 0f), 5, 0.9f, n);
            Digits(b.Plate, n, new Vector3(0f, 0f, -0.1f), Vector3.right, Vector3.up, 1.35f);
            Aim(Stream(Dressed("Bay Number", b.Done("bay-number"), bank), at));
        }

        // ---------------------------------------------------------------- overhead and underfoot

        /// <summary>The vault itself: the wall above the racks and a ribbed roof, in one piece down the whole hall.</summary>
        void Vault()
        {
            const int rows = 8;
            Vector2[] Outline(int r)
            {
                float d = r == 0 || r == 1 ? 0.9f : 0f;     // a rib to each bay
                return new[]
                {
                    new Vector2(Back2 + 1.5f - d, TierY(Tiers)), new Vector2(Back2 + 1.5f - d, 24f - d * 0.5f), new Vector2(16.5f - d * 0.5f, 30f - d), new Vector2(6f, 32f - d),
                    new Vector2(-6f, 32f - d), new Vector2(-16.5f + d * 0.5f, 30f - d), new Vector2(-Back2 - 1.5f + d, 24f - d * 0.5f), new Vector2(-Back2 - 1.5f + d, TierY(Tiers))
                };
            }
            Loft("Vault Roof", Long, rows, Outline, new[] { dark, steel }, (r, e) => r <= 1 ? 1 : 0, 1f);
        }

        /// <summary>A bay of the transfer rails that carriers run on: two rolled beams hung from the roof on rods, tied and iced.</summary>
        static Mesh[] Transfer(bool broken)
        {
            var b = new Bay();
            const float half = Long * 0.5f, y = 21.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 4.2f;
                b.Frame.Box(new Vector3(x, y, 0f), new Vector3(0.2f, 1f, Long)).Box(new Vector3(x, y + 0.5f, 0f), new Vector3(0.8f, 0.14f, Long)).Box(new Vector3(x, y - 0.5f, 0f), new Vector3(0.9f, 0.16f, Long));
                b.Dark.Tube(new[] { new Vector3(x + s * 0.8f, y + 0.2f, -half), new Vector3(x + s * 0.8f, y - 0.15f, 0f), new Vector3(x + s * 0.8f, y + 0.2f, half) }, new[] { 0.14f, 0.14f, 0.14f }, 5);
                for (int i = 0; i < 2; i++) b.Dark.Beam(new Vector3(x, y + 0.5f, -5f + i * 10f), new Vector3(x + s * 1.4f, 31f, -5f + i * 10f), 0.2f);
                Icicles(b, new Vector3(x, y - 0.55f, -half), new Vector3(x, y - 0.55f, half), 15, 2.6f, s + (broken ? 31 : 17));
            }
            for (int i = 0; i < 4; i++)
            {
                float z = -half + (i + 0.5f) * Long / 4f;
                b.Frame.Box(new Vector3(0f, y + 0.72f, z), new Vector3(9.4f, 0.3f, 0.34f));
                b.Dark.Beam(new Vector3(-4.2f, y + 0.72f, z), new Vector3(4.2f, y + 0.72f, z + (i % 2 == 0 ? 5f : -5f)), 0.16f);
            }
            // Ducts to either side of the rails, one of them come away from its hangers.
            for (int s = -1; s <= 1; s += 2)
            {
                float drop = broken && s > 0 ? 3.2f : 0f;
                b.Steel.Tube(new[] { new Vector3(s * 11f, 26f, -half), new Vector3(s * 11f, 26f - drop, -half * 0.2f), new Vector3(s * 11f, 26f - drop * 0.6f, half * 0.4f), new Vector3(s * 11f, 26f, half) }, new[] { 1.3f, 1.3f, 1.3f, 1.3f }, 10);
                for (int i = 0; i < 3; i++) b.Frame.Beam(new Vector3(s * 9.4f, 26.4f, -7f + i * 7f), new Vector3(s * 12.6f, 26.4f, -7f + i * 7f), 0.26f);
            }
            return b.Done("transfer-rail");
        }

        /// <summary>The coolant main along the top of a rack; where it has burst the water froze as it fell.</summary>
        static Mesh[] Pipe(bool burst)
        {
            var b = new Bay();
            const float half = Long * 0.5f, x = 13.2f, y = 17.2f;
            void Length(float from, float to)
            {
                b.Steel.Tube(new[] { new Vector3(x, y, from), new Vector3(x, y, to) }, new[] { 0.85f, 0.85f }, 10);
                for (float z = Mathf.Ceil((from + half) / 5f) * 5f - half; z < to; z += 5f) b.Dark.Tube(new[] { new Vector3(x, y, z - 0.18f), new Vector3(x, y, z + 0.18f) }, new[] { 1.1f, 1.1f }, 10);
            }
            for (int i = 0; i < 2; i++) b.Frame.Beam(new Vector3(Lip + 0.4f, y - 1.6f, -7f + i * 12f), new Vector3(x - 0.6f, y - 1f, -7f + i * 12f), 0.24f).Beam(new Vector3(Lip + 0.4f, y + 1.2f, -7f + i * 12f), new Vector3(x - 0.4f, y + 0.95f, -7f + i * 12f), 0.2f);
            if (!burst)
            {
                Length(-half, half);
                Icicles(b, new Vector3(x, y - 0.8f, -half), new Vector3(x, y - 0.8f, half), 18, 1.9f, 5);
                return b.Done("main");
            }
            Length(-half, -1.6f);
            Length(1.9f, half);
            for (int e = 0; e < 2; e++)
                for (int i = 0; i < 9; i++)
                {
                    // Torn lips, peeled back.
                    float a = i * Tunnel.TwoPi / 9f, c = (i + 0.8f) * Tunnel.TwoPi / 9f, z = e == 0 ? -1.6f : 1.9f, dir = e == 0 ? 1f : -1f, long01 = 0.8f + 0.9f * Hash(i, e + 3);
                    Vector3 P(float t, float far, float along) => new Vector3(x + Mathf.Cos(t) * far, y + Mathf.Sin(t) * far, z + dir * along);
                    b.Steel.Sheet(P(a, 0.85f, -0.1f), P(c, 0.85f, -0.1f), P(c, 1.25f, long01 * 0.7f), P((a + c) * 0.5f, 1.7f, long01));
                }
            for (int i = 0; i < 26; i++)
            {
                // A frozen gush: thick in the middle, all of it hanging out toward the rack.
                float u = Hash(i, 41) * 2f - 1f, size = 7.5f * (1f - u * u * 0.8f) * (0.5f + 0.5f * Hash(i, 43)), thick = 0.16f + size * 0.055f;
                var p = new Vector3(x + 1.1f * Hash(i, 47) - 0.2f, y - 0.5f, 0.15f + u * 3f);
                b.Rime.Tube(new[] { p + Vector3.up * 0.5f, p + new Vector3(0.3f, -size * 0.3f, 0f), p + new Vector3(0.6f, -size * 0.65f, 0f), p + new Vector3(0.7f, -size, 0f) }, new[] { thick * 1.3f, thick * 1.1f, thick * 0.6f, 0f }, 6);
            }
            for (int i = 0; i < 5; i++) b.Rime.Lump(new Vector3(x + 0.2f, y - 0.3f - 0.4f * (i % 2), -1.6f + i * 0.9f), new Vector3(1.05f, 0.95f, 0.8f), Quaternion.Euler(0f, i * 40f, 0f), 0.19f, 8, 5);
            return b.Done("burst-main");
        }

        /// <summary>The floor of the vault: a drained channel with pipes in it, treads either side, and ice where the melt lay.</summary>
        static Mesh[] Under(int kind)
        {
            var b = new Bay();
            const float half = Long * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Frame.Box(new Vector3(s * 9f, Floor + 0.9f, 0f), new Vector3(6f, 0.2f, Long)).Box(new Vector3(s * 6f, Floor + 0.6f, 0f), new Vector3(0.2f, 1.2f, Long)).Box(new Vector3(s * 12f, Floor + 0.6f, 0f), new Vector3(0.2f, 1.2f, Long));
                for (int i = 0; i < 8; i++) b.Dark.Box(new Vector3(s * 9f, Floor + 1.03f, -half + (i + 0.5f) * Long / 8f), new Vector3(5.6f, 0.08f, 0.3f));
                b.Steel.Tube(new[] { new Vector3(s * 3.4f, Floor + 0.8f, -half), new Vector3(s * 3.4f, Floor + 0.8f, half) }, new[] { 0.7f, 0.7f }, 9);
                b.Dark.Tube(new[] { new Vector3(s * 1.7f, Floor + 0.5f, -half), new Vector3(s * 1.9f, Floor + 0.4f, 0f), new Vector3(s * 1.7f, Floor + 0.5f, half) }, new[] { 0.3f, 0.3f, 0.3f }, 6);
                for (int i = 0; i < 3; i++) b.Dark.Tube(new[] { new Vector3(s * 3.4f, Floor + 0.8f, -7f + i * 7f), new Vector3(s * 3.4f, Floor + 0.8f, -6.4f + i * 7f) }, new[] { 0.95f, 0.95f }, 9);
            }
            for (int i = 0; i < 4; i++) b.Frame.Box(new Vector3(0f, Floor + 1.2f, -half + (i + 0.5f) * Long / 4f), new Vector3(12f, 0.24f, 0.5f));
            for (int i = 0; i < 9; i++)
            {
                float x = Mathf.Lerp(-12f, 12f, Hash(i, kind * 3 + 1)), z = Mathf.Lerp(-half, half, Hash(i + 4, kind * 5)), w = 1.2f + 2.6f * Hash(i, kind + 50);
                b.Rime.Lump(new Vector3(x, Floor + 1f, z), new Vector3(w, 0.22f + 0.5f * Hash(i, kind + 60), w * 1.3f), Quaternion.Euler(0f, i * 40f, 0f), 0.19f, 9, 4);
            }
            return b.Done("vault-floor");
        }

        /// <summary>Carriers stopped on the rails where the power failed, each with a cell in its clamp; one still creeps on.</summary>
        void Carriers()
        {
            for (int i = 0; i < 4; i++)
            {
                Transform t = Node("Carrier", Vector3.zero);
                var b = new Bay();
                const float y = 20.4f;
                b.Steel.Box(new Vector3(0f, y, 0f), new Vector3(9.6f, 0.8f, 1.4f)).Box(new Vector3(0f, y, 2.8f), new Vector3(9.6f, 0.8f, 1.4f)).Box(new Vector3(0f, y + 0.1f, 1.4f), new Vector3(4.6f, 1.1f, 4.6f));
                for (int s = -1; s <= 1; s += 2)
                    for (int e = 0; e < 2; e++) b.Dark.Tube(new[] { new Vector3(s * 4.5f, y + 0.85f, e * 2.8f - 0.55f), new Vector3(s * 4.5f, y + 0.85f, e * 2.8f + 0.55f) }, new[] { 0.55f, 0.55f }, 8).Beam(new Vector3(s * 1.5f, y - 0.4f, e * 2.8f), new Vector3(s * 1.9f, 17.6f, e * 2.8f), 0.34f);
                b.Dark.Tube(new[] { new Vector3(0f, y, 1.4f), new Vector3(0f, 18.6f, 1.4f), new Vector3(0f, 18.2f, 1.4f) }, new[] { 0.6f, 0.6f, 1.3f }, 8);
                b.Lamp.Box(new Vector3(-1.2f, y + 0.1f, -0.95f), new Vector3(0.9f, 0.3f, 0.1f)).Box(new Vector3(1.2f, y + 0.1f, -0.95f), new Vector3(0.9f, 0.3f, 0.1f));
                Icicles(b, new Vector3(-4.4f, y - 0.4f, -0.6f), new Vector3(4.4f, y - 0.4f, -0.6f), 12, 1.7f, i * 7 + 3);
                for (int k = 0; k < 4; k++) b.Rime.Lump(new Vector3(k * 1.1f - 1.7f, 18f, -1f + k), new Vector3(0.9f, 0.4f, 1.2f), Quaternion.identity, 0.19f, 7, 4);
                Transform rig = Dressed("Rig", b.Done("carrier"), i);
                rig.SetParent(t, false);
                Kitbash.Of(i % 2 == 0 ? "Storage_Capsule" : "Storage_Tank").Deep(i % 2 == 0 ? 7f : 6.4f).Coat(steel).Put(t, new Vector3(0f, 16.4f, 1.4f));
                Weld(t);
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.55f) * Span / 4f), default, i == 2 ? 0.86f : 1f));
            }
        }

        /// <summary>Walkways thrown across the hall below you, sheathed in ice, and trussed frames that hold the racks apart above.</summary>
        void Gantries()
        {
            for (int i = 0; i < 3; i++)
            {
                Transform t = Node("Gantry", Vector3.zero);
                var b = new Bay();
                b.Frame.Box(new Vector3(0f, -17f, 0f), new Vector3(31f, 0.22f, 2.6f));
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Frame.Box(new Vector3(0f, -17.2f, s * 1.3f), new Vector3(31f, 0.6f, 0.16f));
                    b.Steel.Beam(new Vector3(-15.5f, -15.2f, s * 1.3f), new Vector3(15.5f, -15.2f, s * 1.3f), 0.12f).Beam(new Vector3(-15.5f, -16f, s * 1.3f), new Vector3(15.5f, -16f, s * 1.3f), 0.09f);
                    for (int k = 0; k <= 10; k++) b.Steel.Beam(new Vector3(-15.5f + k * 3.1f, -17f, s * 1.3f), new Vector3(-15.5f + k * 3.1f, -15.2f, s * 1.3f), 0.12f);
                    Icicles(b, new Vector3(-15f, -17.5f, s * 1.3f), new Vector3(15f, -17.5f, s * 1.3f), 26, 2f, i * 5 + s);
                }
                for (int k = 0; k < 7; k++) b.Rime.Lump(new Vector3(-13f + k * 4.2f, -16.9f, 0.8f * Mathf.Sin(k * 2f)), new Vector3(1.8f, 0.3f, 0.9f), Quaternion.identity, 0.19f, 8, 4);
                Dressed("Walk", b.Done("gantry"), i).SetParent(t, false);
                Weld(t);
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.3f) * Span / 3f)));
            }
            for (int i = 0; i < 6; i++)
            {
                Transform t = Node("Frame", Vector3.zero);
                var beam = Kitbash.Of("Hangars_BeamTall").Tall(26f).Coat(steel);
                beam.Put(t, new Vector3(0f, 23.9f, 0f), new Vector3(0f, 0f, 90f));
                for (int s = -1; s <= 1; s += 2) Kitbash.Of("Hangars_BeamShort").Tall(10f).Coat(steel).Put(t, new Vector3(s * 16f, 21.5f, 0f), new Vector3(0f, 0f, s * 42f));
                Weld(t);
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.25f) * Span / 6f)));
            }
        }

        // ---------------------------------------------------------------- air

        /// <summary>A sheet of light a metre high, bright at the top and gone at the foot.</summary>
        static Mesh Curtain() => new Mesh
        {
            name = "wash",
            vertices = new[] { new Vector3(-0.7f, 0f), new Vector3(0.7f, 0f), new Vector3(2f, -0.45f), new Vector3(-1.2f, -0.45f), new Vector3(2.8f, -1f), new Vector3(-1.7f, -1f) },
            uv = new[] { new Vector2(0.3f, 0.5f), new Vector2(0.7f, 0.5f), new Vector2(0.85f, 0.5f), new Vector2(0.15f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f) },
            colors = new[] { Color.white, Color.white, new Color(0.4f, 0.4f, 0.4f, 0.4f), new Color(0.4f, 0.4f, 0.4f, 0.4f), Color.clear, Color.clear },
            triangles = new[] { 0, 1, 2, 0, 2, 3, 3, 2, 4, 3, 4, 5, 0, 2, 1, 0, 3, 2, 3, 4, 2, 3, 5, 4 },
        };

        void Cold()
        {
            Material cloud = Look.Cloud(Color.white, false);
            for (int i = 0; i < Falls; i++)
            {
                int tier = 1 + i % (Tiers - 1);
                float size = Random.Range(1.6f, 2.8f);
                var from = new Vector3((i % 2 == 0 ? 1f : -1f) * (14.6f + size * 0.5f), TierY(tier) + 0.3f, size);
                falls.Add(Stream("Vapour", Look.CloudCard(i), cloud, new Vector3(from.x, from.y, Back + (i + 0.5f) * Span / Falls), Vector3.zero, Vector3.one * size));
                fallFrom.Add(from);
            }
            for (int i = 0; i < Lying; i++)
                lying.Add(Stream("Lying Vapour", Look.CloudCard(i + 1), cloud, new Vector3(14f * Mathf.Sin(i * 2.4f), Floor + 2.2f, Back + (i + 0.5f) * Span / Lying), Vector3.zero, new Vector3(Random.Range(9f, 14f), Random.Range(2f, 3f), 1f)));
            Material glint = Shine(t => Color.Lerp(t.Rock, Color.white, 0.6f) * 1.3f);
            for (int i = 0; i < Glints; i++)
            {
                glints.Add(Stream("Frost", MeshKit.Octa(0.05f, 0.09f, 0.05f), glint, Around(AnyAngle, Random.Range(12.6f, 17f), AnyZ), Vector3.zero, Vector3.one, new Vector3(40f, 90f, 0f), Random.Range(0.94f, 1.04f)));
                glintSize.Add(Random.Range(0.5f, 1.4f));
            }
        }

        // ---------------------------------------------------------------- Cell Nine

        // ---------------------------------------------------------------- each frame

        protected override void Dress(Theme t)
        {
            Take(run, t);
            base.Dress(t);
            vapour = Color.Lerp(t.Fog * 1.6f, t.Rock, 0.5f);
            nextOut = 2f;
            for (int i = 0; i < Bays; i++) outAt[i] = backAt[i] = -99f;
        }

        /// <summary>How brightly a bank of lights burns: it stutters as it fails, and again as it comes back.</summary>
        float Burning(int i)
        {
            float gone = Clock - outAt[i], back = Clock - backAt[i];
            bool flutter = Hash((int)(Clock * 17f), i * 7) < 0.45f;
            if (gone < 0f || back > 0.9f) return 1f;
            if (back >= 0f) return back < 0.5f && flutter ? 0.1f : Ease(-0.2f, 0.9f, back);
            return gone < 0.45f && flutter ? 0.9f : 0.05f;
        }

        protected override void Live(float dt, float speed)
        {
            nextOut -= dt;
            if (nextOut <= 0f)
            {
                // The one that goes is far ahead, and the next beyond it soon after.
                nextOut = Random.Range(1.6f, 3.4f);
                int i = Random.Range(0, Bays);
                float z = bays[i].Pos.z;
                if (z > 45f && z < 125f && Clock > backAt[i] + 2f)
                {
                    outAt[i] = Clock; backAt[i] = Clock + Random.Range(1.2f, 2.6f);
                    int n = (i + 1) % Bays;
                    if (Clock > backAt[n] + 2f) { outAt[n] = Clock + 0.35f; backAt[n] = backAt[i] + 0.5f; }
                }
            }
            for (int i = 0; i < Bays; i++)
            {
                float on = Burning(i);
                foreach (var b in banks)
                {
                    Theme t = b.Of.Seen;
                    Color light = Color.Lerp(t.Rock, Color.white, 0.5f), c = light * (1.7f * on + 0.05f), w = light * (0.13f * on * (1f - Ease(85f, 140f, bays[i].Pos.z))), e = Color.Lerp(t.Rock, t.Fog, 0.35f) * (0.36f * (0.06f + 0.4f * on));
                    c.a = w.a = e.a = 1f;
                    b.Lamp[i].SetColor(BaseId, c);
                    b.Wash[i].SetColor(BaseId, w);
                    b.Frame[i].SetColor(EmissionId, e);
                }
            }

            block ??= new MaterialPropertyBlock();
            for (int i = 0; i < falls.Count; i++)
            {
                // Over the edge, slowly, then faster, thinning as it goes.
                float u = Mathf.Repeat(Clock * 0.16f + i * 0.37f, 1f), size = fallFrom[i].z * (0.7f + 0.9f * u);
                Item it = falls[i];
                it.Pos.x = fallFrom[i].x + Mathf.Sign(fallFrom[i].x) * 0.5f * u * fallFrom[i].z;
                it.Pos.y = fallFrom[i].y - 7f * u * (0.35f + 0.65f * u);
                it.T.localScale = new Vector3(size, size * 1.25f, 1f);
                Fume(it, 0.75f * Mathf.Sin(u * Mathf.PI));
            }
            for (int i = 0; i < lying.Count; i++) Fume(lying[i], 0.55f + 0.12f * Mathf.Sin(Clock * 0.4f + i * 2f));
            for (int i = 0; i < glints.Count; i++) glints[i].T.localScale = Vector3.one * (glintSize[i] * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Clock * (2f + i % 5 * 0.6f) + i * 1.7f), 3f));

            foreach (Item it in Items)
            {
                // A bay's shape gathers a little way into the haze, and never far beyond.
                bool here = it.Pos.z < Ends && Shows(it.Home, it.Pos.z);
                if (it.T.gameObject.activeSelf == here) continue;
                it.T.gameObject.SetActive(here);
                it.Born = Time.time;
            }
            Deeper(speed);
        }

        // Fades the far end in and the near end out, so no card is seen to come or go.
        void Fume(Item it, float how)
        {
            Color c = vapour;
            c.a = how * (1f - Ease(95f, 150f, it.Pos.z)) * Ease(-14f, 4f, it.Pos.z);
            block.Clear();
            block.SetColor(BaseId, c);
            it.T.GetComponent<MeshRenderer>().SetPropertyBlock(block);
        }
    }
}
