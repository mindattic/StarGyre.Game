using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 21, The Spill (RSG-T269): the ocean of Merrow after it was taken off its bed. The Pipe, wound tight, one turn of its thread
    /// open to a white sun; through a wall of water to the Drowned Quarter, a street of a harbour city carried along whole with the sea
    /// hung over its roofs, where the flotilla passes; and through the city's flood barrier to the Two Seas, one below and one overhead
    /// with waterspouts standing between them and the lost ships on both. The Fathom hunts there.
    /// The sea overhead is where the flotilla (Act03A.Flotilla) sails, upside down, 20.5 out.
    /// </summary>
    public sealed class SpillStretches : SeaPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<SpillStretches>(21);

        static readonly Color Foam = new Color(0.66f, 0.86f, 0.88f), Lamplight = new Color(1f, 0.7f, 0.36f), Buoy = new Color(1f, 0.24f, 0.12f), Starboard = new Color(0.3f, 1f, 0.5f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Pipe", Build = Pipe, Mark = Bore1,
                Look = t => { t.FogStart = 34f; t.FogEnd = 178f; },
                Air = new Surrounds.Place { Banks = 10, Thick = 0.12f, Size = 24f, Pale = 0.4f }
            },
            new District
            {
                Name = "The Drowned Quarter", From = 0.36f, Gate = WallOfWater, Build = Quarter, Mark = Wave, Up = 1f,
                Look = t => { t.Rock = new Color(0.36f, 0.36f, 0.35f); t.Accent = new Color(0.55f, 0.86f, 0.84f); t.Fog = new Color(0.115f, 0.2f, 0.215f); t.Background = new Color(0.05f, 0.1f, 0.115f); t.FogStart = 24f; t.FogEnd = 150f; },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.28f, Size = 22f, Pale = 0.3f, From = 200f, To = 340f }
            },
            new District
            {
                Name = "The Two Seas", From = 0.67f, Gate = Barrier, Build = TwoSeas, Mark = GreatSpout,
                Look = t => { t.Rock = new Color(0.28f, 0.3f, 0.3f); t.Accent = new Color(0.5f, 1f, 0.72f); t.Fog = new Color(0.05f, 0.092f, 0.085f); t.Background = new Color(0.026f, 0.05f, 0.048f); t.FogStart = 34f; t.FogEnd = 186f; },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 48f, Pale = 0.16f, From = -20f, To = 200f }
            }
        };

        Material[] Water(float bright) => new[]
        {
            Solid(t => Color.Lerp(new Color(0.03f, 0.15f, 0.21f), t.Fog, 0.25f) * bright, 0.3f), Solid(t => Color.Lerp(new Color(0.05f, 0.25f, 0.31f), t.Fog, 0.25f) * bright, 0.28f),
            Solid(t => Color.Lerp(new Color(0.1f, 0.42f, 0.46f), t.Fog, 0.25f) * bright, 0.28f), Solid(t => Color.Lerp(Foam, t.Fog, 0.3f) * (0.8f * bright), 0.25f)
        };

        /// <summary>Draws pieces laid in the four tones of Water as one moving skin: ripples, light through the crests, foam (RSG-T303).</summary>
        static void Wet(System.Collections.Generic.List<(Mesh m, MeshRenderer on, int tone)> of)
        {
            Material skin = Weave.Water(Brine.Deep, Brine.Mid * 1.4f, Brine.Foam * 0.8f);
            var kinds = new[] { new Vector2(0.06f, 0f), new Vector2(0.16f, 0.4f), new Vector2(0.36f, 0.85f), new Vector2(0.66f, 1f) };
            Weave.Wet(of.ConvertAll(p => p.m).ToArray(), of.ConvertAll(p => kinds[p.tone]).ToArray());
            foreach ((Mesh _, MeshRenderer on, int _) in of) on.sharedMaterial = skin;
        }

        // ---------------------------------------------------------------- the Pipe

        const int Threads = 40, Gap = 5;      // columns of the thread, and how many of them stand open
        const float Wind = Tunnel.TwoPi / Span;

        /// <summary>How far out the water stands at this column of the thread. Three swells go round with it, each breaking at its crest.</summary>
        static float Swell(int i, float z)
        {
            float a = i * Tunnel.TwoPi / Threads, c = 0.5f + 0.5f * Mathf.Cos(3f * a + 0.6f * Mathf.Sin(z / Span * Tunnel.TwoPi * 3f));
            return 23.4f - 4.6f * c * c * c - 0.6f * Mathf.Sin(z / Span * Tunnel.TwoPi * 11f + a * 5f) - 0.4f * Mathf.Sin(z / Span * Tunnel.TwoPi * 6f - a * 9f);
        }

        async void Pipe()
        {
            Material[] water = Water(1f);
            Vector2[] Cut(float z, float add) { var p = new Vector2[Threads + 1]; for (int i = 0; i <= Threads; i++) { float a = i * Tunnel.TwoPi / Threads + z * Wind; p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Swell(i % Threads, z) + add); } return p; }
            Length[] sea = Sweep("Water", Span, 92, z => Cut(z, 0f), water, (r, e) =>
            {
                if (e < Gap) return -1;
                if (e == Gap || e == Threads - 1) return 3;
                float c = 0.5f + 0.5f * Mathf.Cos(3f * (e + 0.5f) * Tunnel.TwoPi / Threads);
                return c > 0.97f ? 3 : c > 0.62f ? 2 : c > 0.22f ? 1 : 0;
            }, 1f);
            // The lips of the opening, thick, so that the water is seen to have a depth; beyond them the empty system.
            Length[] lips = Sweep("Lip", Span, 92, z =>
            {
                float a = z * Wind, b = a + Gap * Tunnel.TwoPi / Threads, r0 = Swell(0, z), r1 = Swell(Gap, z);
                Vector2 P(float at, float r) => new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * r;
                return new[] { P(a, r0), P(a - 0.02f, r0 + 5f), P(a - 0.05f, r0 + 11f), P(b + 0.05f, r1 + 11f), P(b + 0.02f, r1 + 5f), P(b, r1) };
            }, new[] { water[2], water[1] }, (r, e) => e == 2 ? -1 : e == 0 || e == 4 ? 0 : 1, -1f);
            var wet = new System.Collections.Generic.List<(Mesh, MeshRenderer, int)>();
            for (int k = 0; k < sea.Length; k++) wet.Add((sea[k].Mesh, sea[k].On.GetComponent<MeshRenderer>(), k));
            for (int k = 0; k < lips.Length; k++) wet.Add((lips[k].Mesh, lips[k].On.GetComponent<MeshRenderer>(), 2 - k));
            Wet(wet);

            // What stood on the coasts, still in it: thrust in through the water toward the middle.
            Material stone = Solid(t => new Color(0.34f, 0.36f, 0.35f), 0.08f, Surface.Rock, 6f), house = Solid(t => new Color(0.3f, 0.32f, 0.31f), 0.06f, Surface.Windows, 5f), iron = Solid(t => new Color(0.34f, 0.22f, 0.15f), 0.07f, Surface.Plate, 5f);
            Material lamp = Shine(t => Lamplight * 1.4f);
            var sunk = new Mesh[4][];
            await Slices.Breath;
            for (int k = 0; k < 4; k++) sunk[k] = Sunk(k);
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                // Never where the water is open.
                float z = (i + 0.5f) * Span / 14f, phase = Mathf.Lerp(Gap + 3f, Threads - 3f, Hash(i * 5 % 14, 210)) * Tunnel.TwoPi / Threads;
                Set("Sunk Coast", sunk[i % 4], new[] { stone, house, iron, lamp }, z, (phase + z * Wind) * Mathf.Rad2Deg + 90f);
            }
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float z = (i + 0.5f) * Span / 10f, a = z * Wind + Gap * 0.5f * Tunnel.TwoPi / Threads;
                Card(true, i, new Vector3(Mathf.Cos(a) * 19f, Mathf.Sin(a) * 19f, z), new Vector3(0f, 0f, a * Mathf.Rad2Deg), new Vector2(44f, 11f), 0.3f, t => new Color(0.85f, 1f, 0.95f), 0.3f);
            }
        }

        /// <summary>A piece of the coast on the pipe's floor, 24 out, standing up toward the middle: stone, houses, iron, lights.</summary>
        static Mesh[] Sunk(int kind)
        {
            Sculpt stone = new Sculpt(), house = new Sculpt(), iron = new Sculpt(), lit = new Sculpt();
            const float low = -25f;
            if (kind == 0)
            {
                // A lighthouse on its rock, leaning.
                Vector3 up = new Vector3(0.24f, 1f, -0.1f).normalized, foot = new Vector3(-3f, low + 1f, 0f);
                stone.Lump(foot, new Vector3(6f, 3.4f, 5f), Quaternion.identity, 0.2f, 11, 6).Tube(new[] { foot, foot + up * 4f, foot + up * 8.4f }, new[] { 2f, 1.5f, 1.15f }, 12);
                iron.Rod(foot + up * 8.4f, foot + up * 8.8f, 1.7f, 12).Rod(foot + up * 10.1f, foot + up * 11f, 1.25f, 12, 0.2f);
                for (int i = 0; i < 6; i++) { float a = i * Tunnel.TwoPi / 6f; Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1f; iron.Beam(foot + up * 8.8f + o, foot + up * 10.2f + o, 0.14f); }
                lit.Rod(foot + up * 8.9f, foot + up * 10f, 0.62f, 8);
            }
            else if (kind == 1)
                for (int i = 0; i < 7; i++)
                {
                    // A few houses of a hill town, still on their terraces.
                    float x = (i - 3f) * 3.1f, h = 3f + 2.6f * Hash(i, 220), y = low + 1.6f + 0.6f * (i % 3), z = 3.4f * (Hash(i, 221) - 0.5f);
                    Quaternion q = Quaternion.Euler(9f * (Hash(i, 222) - 0.5f), 24f * (Hash(i, 223) - 0.5f), 13f * (Hash(i, 224) - 0.5f));
                    Roofed(house, stone, new Vector3(x, y, z), new Vector3(2.7f, h, 3.4f), q, 1.5f);
                    stone.Lump(new Vector3(x, low, z), new Vector3(2.6f, 2.4f, 3f), q, 0.2f, 8, 5);
                    if (i % 3 == 0) lit.Box(new Vector3(x, y + h * 0.6f, z) + q * new Vector3(0f, 0f, -1.74f), new Vector3(0.6f, 0.8f, 0.1f), q);
                }
            else if (kind == 2)
            {
                // A harbour crane: a braced tower, its jib out over nothing with the hook still on it.
                Vector3 foot = new Vector3(2f, low, 0f), head = new Vector3(1f, -16.4f, 0f), tip = new Vector3(-13f, -14.4f, -2f);
                Lattice(iron, foot, head, 2.4f, 2.4f, 0.3f, 5);
                Lattice(iron, head, tip, 1.1f, 1.3f, 0.2f, 9);
                iron.Box(head + new Vector3(2f, 0.4f, 0.2f), new Vector3(3.4f, 2f, 2.4f)).Beam(head + Vector3.up * 1.8f, tip, 0.14f).Beam(head, head + Vector3.up * 2f, 0.4f);
                Cable(iron, tip, tip + new Vector3(0.4f, -4.4f, 0f), 0f, 0.12f, 2);
                iron.Hoop(tip + new Vector3(0.4f, -5f, 0f), Vector3.right, Vector3.up, 0.6f, 0.2f, 9, 4);
                stone.Lump(foot, new Vector3(4.4f, 2f, 3.4f), Quaternion.identity, 0.12f, 9, 5);
                lit.Lump(head + new Vector3(2f, 1.7f, 0f), Vector3.one * 0.35f, Quaternion.identity, 0f, 6, 4);
            }
            else
            {
                // A ferry on her side, half under: hull for iron, her upperworks for stone.
                Sculpt[] ship = Freighter(false);
                Mesh Laid(int i) => Press(Moved(ship[i].Done("ferry"), new Vector3(0f, low + 2.6f, 0f), Quaternion.Euler(6f, 24f, 62f), 0.36f));
                return new[] { Laid(1), null, Laid(0), Laid(2) };
            }
            return Cast("sunk coast", false, stone, house, iron, lit);
        }

        /// <summary>A house: its walls, and a hipped roof over them with eaves, a chimney at one end.</summary>
        internal static void Roofed(Sculpt walls, Sculpt roof, Vector3 foot, Vector3 size, Quaternion q, float pitch)
        {
            Vector3 P(float x, float y, float z) => foot + q * new Vector3(x, y, z);
            walls.Box(P(0f, size.y * 0.5f, 0f), size, q);
            float w = size.x * 0.58f, d = size.z * 0.56f, y0 = size.y, ridge = Mathf.Max(0f, d - w * 0.8f);
            roof.Box(P(0f, y0, 0f), new Vector3(w * 2f, 0.3f, d * 2f), q);
            for (int s = -1; s <= 1; s += 2)
            {
                roof.Face(P(s * w, y0 + 0.15f, -d), P(s * w, y0 + 0.15f, d), P(0f, y0 + pitch, ridge), P(0f, y0 + pitch, -ridge), q * new Vector3(s, 1f, 0f));
                roof.Face(P(-w, y0 + 0.15f, s * d), P(w, y0 + 0.15f, s * d), P(0f, y0 + pitch, s * ridge), P(0f, y0 + pitch, s * ridge), q * new Vector3(0f, 1f, s));
            }
            roof.Box(P(w * 0.4f, y0 + pitch, ridge * 0.6f), new Vector3(0.7f, 1.5f, 0.7f), q);
        }

        /// <summary>The landmark: down the bore of the pipe, turn within turn of water, to a sun as small and hard as a coin.</summary>
        Transform Bore1()
        {
            Transform end = Node("Down The Bore", Vector3.zero);
            var tone = new Material[6];
            for (int i = 0; i < 6; i++) { float u = i / 5f; tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, new Color(0.05f, 0.3f, 0.36f), Mathf.Min(1f, u * 1.6f)), new Color(0.7f, 0.96f, 0.92f), Mathf.Pow(u, 2.4f))); }
            var kit = new MeshKit[6];
            for (int i = 0; i < 6; i++) kit[i] = new MeshKit();
            const int around = 72, rings = 17;
            Vector3 On(int i, int j) { float a = i * Tunnel.TwoPi / around + j * 0.24f, r = 5.4f * Mathf.Pow(1.2f, j) * (1f + 0.05f * Mathf.Sin(3f * i * Tunnel.TwoPi / around)); return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.35f * j); }
            for (int i = 0; i < around; i++)
                for (int j = 0; j < rings; j++)
                {
                    // Three arms winding in, brightest down their leading edges and toward the middle.
                    float turn = Mathf.Repeat(3f * (i / (float)around), 1f), lit = 0.95f * Mathf.Exp(-j * 0.2f) + 0.42f * Mathf.Pow(turn, 5f) + 0.12f * turn;
                    kit[Mathf.Clamp((int)(lit * 6f), 0, 5)].Quad(On(i, j), On(i + 1, j), On(i + 1, j + 1), On(i, j + 1), Vector3.back);
                }
            for (int i = 0; i < 6; i++) MeshKit.Child(end, "Bore", kit[i].Build("bore end"), tone[i], Vector3.zero, Vector3.zero);
            var sun = new Sculpt();
            for (int i = 0; i < 48; i++) sun.Face(Vector3.zero, Around(i * Tunnel.TwoPi / 48f, 5.8f, 0f), Around((i + 1) * Tunnel.TwoPi / 48f, 5.8f, 0f), Vector3.zero, Vector3.back);
            MeshKit.Child(end, "Sun", sun.Done("sun"), Distant(t => new Color(1.25f, 1.3f, 1.15f)), new Vector3(0f, 0f, 1f), Vector3.zero);
            Before(end).Glow(new Vector3(0f, 0f, -8f), new Vector3(46f, 46f, 1f), t => new Color(0.75f, 1f, 0.92f) * 0.5f);
            return end;
        }

        // ---------------------------------------------------------------- through the water

        async void WallOfWater()
        {
            Material[] water = Water(0.95f);
            Transform g = Hole("Wall Of Water", water, (a, u) => 15.2f + 1.6f * Mathf.Sin(a * 4f + u * 5f) * Mathf.Sin(a * 3f + 1f) + 4f * Mathf.Abs(u - 0.4f), a => 90f, -10f, 10f, 3.4f,
                (a, r, face) => face == 0 ? 2 : r < 19.5f ? 3 : r < 27f ? 2 : r < 48f ? 1 : 0);
            // Its edge tears off in tongues.
            Sculpt spray = new Sculpt(), drops = new Sculpt();
            for (int i = 0; i < 40; i++)
            {
                await Slices.Breath;
                float a = i * Tunnel.TwoPi / 40f, r = 18.6f + 1.6f * Hash(i, 230), turn = 0.16f + 0.1f * Hash(i, 231), z = i % 2 == 0 ? -10f : 9.6f, way = Mathf.Sign(z);
                Vector3 P(float at, float far, float deep) => new Vector3(Mathf.Cos(at) * far, Mathf.Sin(at) * far, deep);
                spray.Tube(new[] { P(a, r + 1f, z), P(a + turn * 0.5f, r - 1.6f, z + way * 1.8f), P(a + turn, r - 2.6f, z + way * 3.6f) }, new[] { 1f, 0.6f, 0f }, 6);
                drops.Lump(P(a + turn * 1.3f, r - 2.4f + 2f * Hash(i, 232), z + way * (4.5f + 3f * Hash(i, 233))), Vector3.one * (0.18f + 0.3f * Hash(i, 234)), Quaternion.identity, 0.1f, 6, 4);
            }
            Material foam = Solid(t => Foam * 0.7f, 0.3f);
            On(g, foam, spray); On(g, foam, drops);
            var wet = new System.Collections.Generic.List<(Mesh, MeshRenderer, int)>();
            foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>())
            {
                MeshRenderer on = f.GetComponent<MeshRenderer>();
                int tone = on.sharedMaterial == foam ? 3 : System.Array.IndexOf(water, on.sharedMaterial);
                if (tone >= 0) wet.Add((f.sharedMesh, on, tone));
            }
            Wet(wet);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Drowned Quarter

        /// <summary>How high the sea hangs over the street.</summary>
        static float Hung(float x, float z) => 21.6f - 0.0115f * x * x + 0.45f * Mathf.Sin(Round(z) * 4f + x * 0.3f) + 0.35f * Mathf.Sin(Round(z) * 7f - x * 0.5f);

        async void Quarter()
        {
            Material[] water = Water(0.95f);
            Sweep("Hung Sea", Half, 28, z => { var p = new Vector2[27]; for (int i = 0; i < 27; i++) { float x = (i - 13) * 4.4f; p[i] = new Vector2(x, Hung(x, z)); } return p; }, water, (r, e) => (e * 7 + 3) % 11 == 0 ? 2 : (e * 5) % 3 == 0 ? 1 : 0, -1f, 5f);
            Sweep("Street Water", Half, 28, z => { float u = Round(z); var p = new Vector2[19]; for (int i = 0; i < 19; i++) { float x = (i - 9) * 6f; p[i] = new Vector2(x, -17.6f + 0.4f * Mathf.Sin(u * 5f + i * 1.3f) + 0.3f * Mathf.Sin(u * 9f - i * 0.8f)); } return p; }, water, (r, e) => (e * 3) % 5 == 0 ? 2 : e % 2, 1f, 3f);

            Material[] plaster = { Solid(t => new Color(0.36f, 0.35f, 0.32f), 0.05f, Surface.Windows, 9f), Solid(t => new Color(0.29f, 0.33f, 0.34f), 0.05f, Surface.Windows, 9f), Solid(t => new Color(0.38f, 0.3f, 0.26f), 0.05f, Surface.Windows, 9f) };
            Material brick = Solid(t => t.Rock * 0.72f, 0.07f, Surface.Stone, 7f), trim = Solid(t => t.Rock * 0.98f, 0.08f), slate = Solid(t => new Color(0.17f, 0.2f, 0.23f), 0.08f), iron = Solid(t => new Color(0.2f, 0.21f, 0.22f), 0.08f, Surface.Plate, 5f), lamp = Shine(t => Lamplight * 1.5f);
            var block = new Mesh[5][];
            await Slices.Breath;
            for (int k = 0; k < 5; k++) block[k] = Terrace(k);
            // Five towers go by in a round of the street: one has a clock still faintly lit, one a dead one, the rest none.
            Material pale = Shine(t => Color.Lerp(t.Fog, new Color(0.62f, 0.66f, 0.58f), 0.42f)), dead = Solid(t => new Color(0.2f, 0.23f, 0.23f), 0.04f), hollow = Solid(t => new Color(0.05f, 0.06f, 0.07f), 0f);
            Mesh[] going = TowerClock(false), stopped = TowerClock(true);
            const int along = 11, Faint = 6, Dead = 17;
            for (int i = 0; i < along * 2; i++)
            {
                await Slices.Breath;
                bool about = i % 2 == 0;
                int k = (i * 3 + i / 5) % 5;
                Set("Terrace", block[k], new[] { k == 1 || k == 3 ? brick : plaster[i % 3], trim, slate, iron, lamp }, (i / 2 + (about ? 0.5f : 0f)) * Span / along, 0f, about);
                if (i == Faint || i == Dead) Set("Clock", i == Dead ? stopped : going, new[] { hollow, i == Dead ? dead : pale, trim, iron }, (i / 2 + (about ? 0.5f : 0f)) * Span / along, 0f, about);
            }
            // Tram wires from wall to wall with weed on them, and the lamps that hung there.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Sculpt wire = new Sculpt(), weed = new Sculpt(), light = new Sculpt();
                Vector3 a = new Vector3(-17f, 17.6f, -1.5f), b = new Vector3(17f, 17.2f, 2f);
                Cable(wire, a, b, 2f, 0.14f, 14);
                for (int j = 0; j < 9; j++) { float u = (j + 0.3f + 0.5f * Hash(i, j + 240)) / 9f; Vector3 p = Vector3.Lerp(a, b, u) + Vector3.down * 8f * u * (1f - u); if (Mathf.Abs(p.x) > 7f) Leaf(weed, p, Vector3.down + 0.3f * Vector3.right * (Hash(i, j + 250) - 0.5f), Vector3.back, 1.6f + 1.6f * Hash(i, j + 260), 0.5f); }
                for (int s = -1; s <= 1; s += 2) { wire.Rod(new Vector3(s * 9.5f, 15.6f, s), new Vector3(s * 9.5f, 14.7f, s), 0.12f, 6, 0.6f); light.Lump(new Vector3(s * 9.5f, 14.4f, s), Vector3.one * 0.3f, Quaternion.identity, 0f, 7, 5); }
                Set("Tram Wire", Cast("tram wire", false, wire, weed, light), new[] { iron, Solid(t => new Color(0.16f, 0.24f, 0.12f), 0.1f), lamp }, (i + 0.35f) * Span / 6f);
            }
            // What floats down the street.
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                Sculpt a = new Sculpt(), b = new Sculpt();
                float x = 11f * (Hash(i, 270) - 0.5f);
                Quaternion q = Quaternion.Euler(14f * (Hash(i, 271) - 0.5f), 360f * Hash(i, 272), 30f * (Hash(i, 273) - 0.5f));
                if (i % 2 == 0)
                {
                    // A skiff, swamped.
                    for (int s = -1; s <= 1; s += 2) { Vector3 P(float px, float y, float z) => new Vector3(x, -17.5f, 0f) + q * new Vector3(px * s, y, z); a.Sheet(P(0f, -0.7f, -2.4f), P(1.1f, 0.3f, -2.4f), P(1.3f, 0.3f, 0.6f), P(0f, -0.8f, 0.6f)).Sheet(P(0f, -0.8f, 0.6f), P(1.3f, 0.3f, 0.6f), P(0f, 0.6f, 3.4f), P(0f, -0.2f, 3f)); }
                    b.Box(new Vector3(x, -17.5f, 0f) + q * new Vector3(0f, 0f, -0.8f), new Vector3(2f, 0.14f, 0.5f), q);
                }
                else for (int k = 0; k < 6; k++) { a.Beam(new Vector3(x, -17.4f, 0f) + q * new Vector3((k - 2.5f) * 0.6f, 0.1f * k, -2.6f - 0.4f * k), new Vector3(x, -17.4f, 0f) + q * new Vector3((k - 2.5f) * 0.9f, 0f, 2.2f + 0.7f * (k % 3)), 0.3f); }
                Set("Flotsam", Cast("flotsam", false, a, b), new[] { Solid(t => new Color(0.3f, 0.24f, 0.18f), 0.08f, Surface.Hide, 4f), iron }, (i + 0.65f) * Span / 8f).Mul = 1f + 3f / 32f;
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) { float side = i % 2 * 2f - 1f; Card(true, i, new Vector3(side * (15f + 5f * Hash(i, 280)), 5f, (i + 0.5f) * Span / 10f), new Vector3(0f, 0f, side * 9f), new Vector2(9f, 44f), 0.16f, t => t.Accent, 0.7f); }
        }

        /// <summary>
        /// A length of the quay's right-hand side, about 19 along: 0 a row of tall houses, 1 a warehouse with its hoists, 2 the customs
        /// house with its dome, 3 a block with its front fallen into the water, 4 houses with a clock tower over them. Walls, dressings, roofs, iron, lamps.
        /// </summary>
        static Mesh[] Terrace(int kind)
        {
            Sculpt wall = new Sculpt(), trim = new Sculpt(), roof = new Sculpt(), iron = new Sculpt(), lit = new Sculpt();
            const float low = -21f, front = 16f;
            void Bands(float x, float z, float wide, float top, int floors) { for (int f = 1; f <= floors; f++) trim.Box(new Vector3(x - 0.1f, Mathf.Lerp(low, top, f / (float)floors), z), new Vector3(0.7f, f == floors ? 0.8f : 0.28f, wide + 0.3f)); }
            if (kind == 0 || kind == 4)
                for (int i = 0; i < 3; i++)
                {
                    float z = (i - 1) * 6.2f, h = 13f + 9f * Hash(i, kind + 290), deep = 9f, x = front + 1.2f * Hash(i, kind + 291);
                    Roofed(wall, roof, new Vector3(x + deep * 0.5f, low, z), new Vector3(deep, h, 5.9f), Quaternion.Euler(0f, 0f, 2.4f * (Hash(i, kind + 292) - 0.5f)), 2.4f);
                    Bands(x, z, 5.9f, low + h, 4);
                    // Balconies with their railings, and shutters at some of the windows.
                    for (int f = 1; f < 4; f++)
                    {
                        float y = low + h * f / 4f;
                        if (y < -16f || Hash(i * 4 + f, kind + 293) < 0.35f) continue;
                        trim.Box(new Vector3(x - 0.7f, y, z), new Vector3(1.4f, 0.24f, 3f));
                        iron.Beam(new Vector3(x - 1.3f, y + 1f, z - 1.5f), new Vector3(x - 1.3f, y + 1f, z + 1.5f), 0.12f);
                        for (int b = 0; b < 6; b++) iron.Beam(new Vector3(x - 1.3f, y, z - 1.5f + 0.6f * b), new Vector3(x - 1.3f, y + 1f, z - 1.5f + 0.6f * b), 0.08f);
                    }
                }
            if (kind == 4)
            {
                const float x = 27f;
                wall.Box(new Vector3(x, -4f, 2f), new Vector3(5.4f, 34f, 5.4f));
                for (int f = 0; f < 3; f++) trim.Box(new Vector3(x, -2f + 5.6f * f, 2f), new Vector3(6.2f, 0.7f, 6.2f));
                roof.Tube(new[] { new Vector3(x, 12.8f, 2f), new Vector3(x, 13.6f, 2f) }, new[] { 3.6f, 2.4f }, 8);
                // The belfry's louvres; a clock is put on afterwards, on the few towers that have one.
                foreach (Vector3 o in new[] { Vector3.left, Vector3.back })
                {
                    Quaternion q = Quaternion.LookRotation(o);
                    roof.Box(new Vector3(x, 11.1f, 2f) + o * 2.74f, new Vector3(3.2f, 2.5f, 0.16f), q);
                    for (int f = 0; f < 5; f++) trim.Box(new Vector3(x, 10.1f + 0.5f * f, 2f) + o * 2.98f, new Vector3(3.3f, 0.1f, 0.42f), q * Quaternion.Euler(32f, 0f, 0f));
                }
            }
            else if (kind == 1)
            {
                for (int i = 0; i < 2; i++)
                {
                    float z = (i - 0.5f) * 9.2f, h = 20f + 3f * i;
                    wall.Box(new Vector3(front + 6.5f, low + h * 0.5f, z), new Vector3(13f, h, 9f));
                    // Gable to the water, its beam and tackle, and the loading doors one over another.
                    for (int e = -1; e <= 1; e += 2) roof.Face(new Vector3(front - 0.6f, low + h, z + e * 5f), new Vector3(front + 13f, low + h, z + e * 5f), new Vector3(front + 13f, low + h + 5f, z), new Vector3(front - 0.6f, low + h + 5f, z), new Vector3(0f, 1f, e));
                    wall.Face(new Vector3(front, low + h, z - 4.5f), new Vector3(front, low + h, z + 4.5f), new Vector3(front, low + h + 4.5f, z), new Vector3(front, low + h + 4.5f, z), Vector3.left);
                    iron.Beam(new Vector3(front + 1f, low + h + 2.4f, z), new Vector3(front - 2.6f, low + h + 2.4f, z), 0.45f);
                    Cable(iron, new Vector3(front - 2.3f, low + h + 2.2f, z), new Vector3(front - 2.3f, low + 9f + 4f * i, z + 0.3f), 0f, 0.1f, 3);
                    iron.Lump(new Vector3(front - 2.3f, low + 8.7f + 4f * i, z + 0.3f), new Vector3(0.4f, 0.55f, 0.4f), Quaternion.identity, 0f, 7, 5);
                    for (int f = 1; f < 5; f++) { trim.Box(new Vector3(front - 0.05f, low + 1f + 4f * f, z), new Vector3(0.24f, 2.8f, 2.2f)); trim.Box(new Vector3(front - 0.4f, low - 0.6f + 4f * f, z), new Vector3(0.9f, 0.24f, 3f)); }
                    for (int e = -1; e <= 1; e += 2) trim.Box(new Vector3(front - 0.15f, low + h * 0.5f, z + e * 4.1f), new Vector3(0.8f, h, 0.8f));
                }
            }
            else if (kind == 2)
            {
                float x = front + 7.6f;
                wall.Box(new Vector3(x, low + 8f, 0f), new Vector3(13f, 16f, 17f));
                Bands(front + 1.1f, 0f, 17f, low + 16f, 2);
                trim.Box(new Vector3(front - 0.1f, low + 14.6f, 0f), new Vector3(3f, 1.2f, 15f));
                for (int i = 0; i < 6; i++) { float z = (i - 2.5f) * 2.7f; trim.Rod(new Vector3(front - 0.6f, low, z), new Vector3(front - 0.6f, low + 14f, z), 0.66f, 10, 0.54f).Box(new Vector3(front - 0.6f, low + 13.7f, z), new Vector3(1.6f, 0.5f, 1.6f)); }
                trim.Rod(new Vector3(x, low + 16f, 0f), new Vector3(x, low + 20f, 0f), 5f, 16);
                roof.Lathe(new[] { new Vector2(5.4f, 0f), new Vector2(5.2f, 1.6f), new Vector2(4.2f, 3.6f), new Vector2(2.4f, 5f), new Vector2(0.7f, 5.6f), new Vector2(0.7f, 7f), new Vector2(0f, 7.6f) }, 18, new Vector3(x, low + 20f, 0f), Quaternion.identity);
                for (int i = 0; i < 8; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 8f; if (Hash(i, 300) < 0.6f) lit.Box(new Vector3(x + Mathf.Cos(a) * 4.96f, low + 18f, Mathf.Sin(a) * 4.96f), new Vector3(1f, 2f, 0.2f), Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f)); }
            }
            else if (kind == 3)
            {
                // Floors and party walls bare, what was the front a slope of brick in the water.
                for (int f = 0; f < 5; f++)
                {
                    float y = low + 4.2f * f, back = 1.4f * f + 1.6f * Hash(f, 310);
                    trim.Box(new Vector3(front + 6.4f + back * 0.5f, y, 0f), new Vector3(12f - back, 0.5f, 17f - 1.4f * f), Quaternion.Euler(0f, 0f, -3f * Hash(f, 311)));
                    for (int i = 0; i < 4; i++) if (f < 4 && Hash(i, f + 312) < 0.8f) wall.Box(new Vector3(front + 8f + back * 0.5f, y + 2.1f, (i - 1.5f) * 5f), new Vector3(8.6f - back, 4f, 0.6f));
                    for (int i = 0; i < 5; i++) iron.Beam(new Vector3(front + back + 1f, y, (i - 2f) * 3.2f), new Vector3(front + back - 0.6f - Hash(i, f + 316), y - 0.8f * Hash(i, f + 320), (i - 2f) * 3.3f), 0.14f);
                }
                wall.Box(new Vector3(front + 12.6f, low + 9f, 0f), new Vector3(1f, 18f, 17f));
                for (int i = 0; i < 26; i++) { float x = front - 3f + 8f * Hash(i, 325); wall.Box(new Vector3(x, low + 1f + 0.55f * (x - front + 3f), 15f * (Hash(i, 326) - 0.5f)), new Vector3(1f + Hash(i, 327), 0.7f, 1.6f), Quaternion.Euler(50f * Hash(i, 328), 180f * Hash(i, 329), 40f * Hash(i, 330))); }
            }
            // The quay under them, its steps and mooring rings, and a lamp leaning at the edge.
            trim.Box(new Vector3(front + 5f, low + 1.6f, 0f), new Vector3(13f, 3f, 19.2f));
            iron.Tube(new[] { new Vector3(front - 1f, low + 3f, 8.6f), new Vector3(front - 1.2f, -11.4f, 8.7f), new Vector3(front - 1.6f, -10.2f, 8.6f), new Vector3(front - 2.4f, -10f, 8.5f) }, new[] { 0.26f, 0.17f, 0.15f, 0.12f }, 7);
            lit.Lump(new Vector3(front - 2.5f, -10.5f, 8.5f), new Vector3(0.34f, 0.44f, 0.34f), Quaternion.identity, 0f, 8, 5);
            return Cast("terrace", false, wall, trim, roof, iron, lit);
        }

        /// <summary>
        /// The clock on a tower of kind 4, one dial, on the side over the street: its back, the dial, the stone round it, the ironwork.
        /// It stopped when the sea came. A broken one has lost pieces of its glass and its long hand.
        /// </summary>
        static Mesh[] TowerClock(bool broken)
        {
            Sculpt back = new Sculpt(), dial = new Sculpt(), rim = new Sculpt(), iron = new Sculpt();
            // Seen from the lane: hour 12 up, 3 to the right; off is how far it stands out from the wall.
            Vector3 P(float hour, float r, float off) { float a = hour * Tunnel.TwoPi / 12f; return new Vector3(24.3f - off, 6.4f + Mathf.Cos(a) * r, 2f - Mathf.Sin(a) * r); }
            for (int h = 0; h < 12; h++)
            {
                back.Face(P(0f, 0f, 0.08f), P(h, 1.9f, 0.08f), P(h + 1, 1.9f, 0.08f), P(0f, 0f, 0.08f), Vector3.left);
                if (!broken || h != 1 && h != 2 && h != 5 && h != 9) dial.Face(P(0f, 0f, 0.26f), P(h, 1.8f, 0.26f), P(h + 1, 1.8f, 0.26f), P(0f, 0f, 0.26f), Vector3.left);
                iron.Beam(P(h, h % 3 == 0 ? 1.1f : 1.3f, 0.38f), P(h, 1.56f, 0.38f), h % 3 == 0 ? 0.13f : 0.08f);
            }
            rim.Hoop(P(0f, 0f, 0.2f), Vector3.back, Vector3.up, 1.96f, 0.2f, 28, 6);
            iron.Hoop(P(0f, 0f, 0.38f), Vector3.back, Vector3.up, 1.62f, 0.045f, 28, 4);
            iron.Beam(P(10.3f, -0.24f, 0.54f), P(10.3f, 0.92f, 0.54f), 0.11f);
            if (!broken) iron.Beam(P(4f, -0.32f, 0.7f), P(4f, 1.44f, 0.7f), 0.07f);
            iron.Rod(P(0f, 0f, 0.3f), P(0f, 0f, 0.8f), 0.12f, 8);
            return Cast("clock", false, back, dial, rim, iron);
        }

        /// <summary>The landmark: the wave that took the city, standing still over its roofs.</summary>
        Transform Wave()
        {
            Transform end = Node("The Standing Wave", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Accent, new Color(0.2f, 0.6f, 0.66f), 0.45f), 0.8f), town = Hazes(t => t.Rock * 1.1f, 0.6f);
            Material foam = Distant(t => Color.Lerp(t.Fog, Foam, 0.8f)), lit = Distant(t => Lamplight * 0.9f);
            var kit = new MeshKit[6];
            for (int i = 0; i < 6; i++) kit[i] = new MeshKit();
            Sculpt lip = new Sculpt();
            // Its hollow face, drawn up from the left and curling over to the right; the lip breaks in fingers.
            const int across = 40, up = 13;
            Vector3 On(int i, int j)
            {
                float x = (i - across * 0.5f) * 5f, v = j / (float)up, high = 34f + 20f * Mathf.Exp(-Mathf.Pow((x + 26f) / 40f, 2f)) + 1.6f * Mathf.Sin(i * 0.9f);
                float over = Mathf.Pow(v, 2.3f) * 17f;
                return new Vector3(x + over + 3f * Mathf.Sin(i * 0.5f + v * 3f), -30f + (high + 30f) * Mathf.Sin(v * 1.75f) / Mathf.Sin(1.75f) * (v < 0.9f ? 1f : 1f - 0.3f * (v - 0.9f)), 6f - 14f * Mathf.Pow(v, 3f));
            }
            for (int i = 0; i < across; i++)
            {
                for (int j = 0; j < up; j++)
                {
                    float v = (j + 0.5f) / up, light = 0.2f + 0.55f * Mathf.Pow(v, 1.6f) + 0.16f * Mathf.Sin(i * 1.1f + v * 5f) * v;
                    kit[Mathf.Clamp((int)(light * 6f), 0, 5)].Quad(On(i, j), On(i + 1, j), On(i + 1, j + 1), On(i, j + 1), Vector3.back);
                }
                Vector3 p = On(i, up);
                lip.Lump(p, new Vector3(3.6f, 1.7f + Hash(i, 340), 2f), Quaternion.identity, 0.2f, 8, 5);
                lip.Tube(new[] { p, p + new Vector3(2f, -2.6f - 3f * Hash(i, 341), -1f), p + new Vector3(3f + 2f * Hash(i, 342), -6f - 7f * Hash(i, 343), -1.4f) }, new[] { 1.3f, 0.7f, 0f }, 6);
            }
            for (int i = 0; i < 6; i++) MeshKit.Child(end, "Wave", kit[i].Build("standing wave"), tone[i], Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Lip", lip.Done("wave lip"), foam, Vector3.zero, Vector3.zero);
            Sculpt houses = new Sculpt(), windows = new Sculpt();
            for (int i = 0; i < 30; i++)
            {
                float x = (i - 14.5f) * 5.4f, h = 9f + 13f * Hash(i, 350) + (i % 9 == 4 ? 10f : 0f);
                Roofed(houses, houses, new Vector3(x, -30f, -12f), new Vector3(5f, h, 4f), Quaternion.identity, i % 9 == 4 ? 9f : 2.6f);
                for (int k = 0; k < 6; k++) if (Hash(i, k + 351) < 0.2f) windows.Box(new Vector3(x - 1.5f + k % 3 * 1.5f, -31f + h - 3f * (k / 3), -14.2f), new Vector3(0.7f, 1f, 0.1f));
            }
            Relief(end, houses.Done("roofs"), town, new Vector3(-0.5f, 0.8f, -0.4f), 0.14f);
            MeshKit.Child(end, "Windows", windows.Done("windows"), lit, Vector3.zero, Vector3.zero);
            Before(end).Glow(new Vector3(-30f, 26f, 8f), new Vector3(90f, 60f, 1f), t => t.Accent * 0.3f);
            return end;
        }

        // ---------------------------------------------------------------- the flood barrier

        async void Barrier()
        {
            Material[] stone = Run(4, 0.55f, 1f, Surface.Stone, 9f, t => Color.Lerp(t.Rock, new Color(0.36f, 0.37f, 0.36f), 0.6f), 0.08f);
            // Dressed stone: a square way with its corners cut, in deep courses.
            Transform g = Hole("Flood Barrier", stone, (a, u) => Mathf.Min(16.2f / Mathf.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a))), 19.6f) + (u > 0.3f && u < 0.7f ? 1.1f : 0f), a => 88f, -11f, 11f, 0f, (a, r, face) => face == 0 ? 1 : (int)(r * 0.3f) % 2 + 1);
            Material iron = Solid(t => new Color(0.24f, 0.3f, 0.29f), 0.08f, Surface.Plate, 7f), rust = Solid(t => new Color(0.36f, 0.22f, 0.14f), 0.08f, Surface.Plate, 5f), lamp = Shine(t => Buoy * 1.7f), green = Shine(t => Starboard * 1.5f);
            Sculpt leaf = new Sculpt(), arm = new Sculpt(), red = new Sculpt(), go = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                // The gate's two leaves swung back flat to the piers, ribbed, with the rams that hold them.
                for (int i = 0; i < 9; i++) leaf.Box(new Vector3(s * (18.6f + 1.4f * Mathf.Sin(i * 0.39f)), -14.4f + 3.6f * i, -17f), new Vector3(1f, 3.3f, 11f), Quaternion.Euler(0f, s * 12f, 0f));
                for (int i = 0; i < 5; i++) arm.Box(new Vector3(s * 18.2f, -12f + 6f * i, -17f), new Vector3(1.6f, 0.7f, 11.6f), Quaternion.Euler(0f, s * 12f, 0f));
                for (int i = 0; i < 2; i++) arm.Rod(new Vector3(s * 28f, -8f + 15f * i, -11f), new Vector3(s * 21f, -8f + 15f * i, -16f), 1f, 10).Rod(new Vector3(s * 23f, -8f + 15f * i, -14.6f), new Vector3(s * 19f, -8f + 15f * i, -17.4f), 0.6f, 10);
                (s < 0 ? red : go).Lump(new Vector3(s * 15.6f, 13f, -12.4f), Vector3.one * 0.7f, Quaternion.identity, 0f, 9, 6);
                arm.Box(new Vector3(s * 16.2f, 13f, -11.7f), new Vector3(2.2f, 2.2f, 1f));
            }
            // The machinery deck across the top.
            Lattice(arm, new Vector3(-34f, 21f, -13f), new Vector3(34f, 21f, -13f), 4f, 4.4f, 0.55f, 17);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) leaf.Box(new Vector3((i - 2) * 11f, 24.6f, -13f), new Vector3(6f, 3f, 4.4f)).Box(new Vector3((i - 2) * 11f, 26.3f, -13f), new Vector3(6.6f, 0.4f, 5f));
            On(g, iron, leaf); On(g, rust, arm); On(g, lamp, red); On(g, green, go);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Two Seas

        /// <summary>The swell of the lower sea, 18 down; the one overhead is its like, running another way.</summary>
        static float Sea(float x, float z, float turn)
        {
            float u = Round(z);
            return 18.6f - 1.3f * Mathf.Sin(u * 3f + x * 0.09f + turn) - 0.9f * Mathf.Sin(u * 5f - x * 0.16f + turn * 2f) - 0.4f * Mathf.Sin(u * 9f + x * 0.4f) + 0.0012f * x * x;
        }

        readonly System.Collections.Generic.List<Transform> spouts = new System.Collections.Generic.List<Transform>();

        async void TwoSeas()
        {
            Material[] water = { Solid(t => new Color(0.03f, 0.085f, 0.09f), 0.25f), Solid(t => new Color(0.05f, 0.13f, 0.13f), 0.24f), Solid(t => new Color(0.09f, 0.21f, 0.2f), 0.24f), Solid(t => Foam * 0.5f, 0.2f) };
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Sweep(s < 0 ? "Lower Sea" : "Upper Sea", Half, 34, z => { var p = new Vector2[35]; for (int i = 0; i < 35; i++) { float x = (i - 17) * 5.6f; p[i] = new Vector2(x, side * Sea(x, z, side)); } return p; }, water,
                    (r, e) => Hash(e, 360 + (int)side) < 0.08f ? 3 : Hash(e, 361) < 0.34f ? 2 : Hash(e, 362) < 0.5f ? 1 : 0, -s, s < 0 ? 4f : 11f);
            }

            // Waterspouts from the one to the other, turning.
            Material[] cone = { Solid(t => new Color(0.1f, 0.2f, 0.2f), 0.24f), Solid(t => new Color(0.17f, 0.3f, 0.29f), 0.24f), Solid(t => Foam * 0.55f, 0.22f) };
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, wide = 1.7f + 1.9f * Hash(i, 370), x = side * (27f + (i % 3) * 13f + 6f * Hash(i, 371));
                Transform t = Node("Waterspout", Vector3.zero);
                Mesh[] m = Spout(i, wide);
                for (int k = 0; k < 3; k++) Part(t, "Waterspout", m[k], cone[k], Vector3.zero, Vector3.zero, Vector3.one);
                Stream(t, new Vector3(x, 0f, Back + (i + 0.5f) * Span / 9f));
                spouts.Add(t);
                Card(false, i, new Vector3(x, -17.6f, (i + 0.5f) * Span / 9f - 3f), Vector3.zero, new Vector2(24f, 9f), 0.5f, t0 => Color.Lerp(t0.Fog, Foam, 0.32f), 0.8f);
            }

            // The lost ships: some still afloat below, some keel up to you on the sea overhead.
            Material hull = Solid(t => new Color(0.26f, 0.19f, 0.16f), 0.07f, Surface.Plate, 8f), hull2 = Solid(t => new Color(0.16f, 0.2f, 0.21f), 0.07f, Surface.Plate, 8f), upper = Solid(t => new Color(0.32f, 0.33f, 0.3f), 0.07f, Surface.Plate, 6f), port = Shine(t => Lamplight * 1.2f);
            var ships = new Mesh[2][];
            await Slices.Breath;
            for (int k = 0; k < 2; k++) { Sculpt[] s = Freighter(k == 1); ships[k] = new[] { s[0].Done("lost ship"), s[1].Done("lost ship"), s[2].Done("lost ship") }; }
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                bool over = i % 3 == 1;
                float side = i % 2 * 2f - 1f, x = side * (31f + 21f * Hash(i, 380));
                Transform t = Node("Lost Ship", Vector3.zero);
                for (int k = 0; k < 3; k++) if (k < 2 || i % 3 != 2) Part(t, "Lost Ship", ships[i % 4 == 3 ? 1 : 0][k], k == 0 ? (i % 2 == 0 ? hull : hull2) : k == 1 ? upper : port, Vector3.zero, Vector3.zero, Vector3.one);
                t.localRotation = Quaternion.Euler(over ? 4f : -5f, 60f * (Hash(i, 381) - 0.5f) + (i % 4 < 2 ? 0f : 180f), (over ? 180f : 0f) + 26f * (Hash(i, 382) - 0.5f));
                t.localScale = Vector3.one * (0.62f + 0.2f * Hash(i, 383));
                Stand(t, x, over ? 18f : -18f, Back + (i + 0.2f) * Span / 9f);
            }
            // The channel's own buoys, lit, red to one hand and green to the other, heeled over by the current.
            Material can = Solid(t => new Color(0.42f, 0.14f, 0.1f), 0.1f, Surface.Plate, 3f), can2 = Solid(t => new Color(0.12f, 0.3f, 0.2f), 0.1f, Surface.Plate, 3f), cage = Solid(t => new Color(0.2f, 0.21f, 0.2f), 0.08f);
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Buoy", Vector3.zero);
                Put(t, "Buoy", side < 0f ? can : can2, s => s.Lathe(new[] { new Vector2(0f, -1.4f), new Vector2(1.5f, -1f), new Vector2(1.7f, 0.3f), new Vector2(1.2f, 0.9f), new Vector2(0f, 1f) }, 12, Vector3.zero, Quaternion.identity));
                Put(t, "Buoy", cage, s => { for (int k = 0; k < 4; k++) { float a = (k + 0.5f) * Tunnel.TwoPi / 4f; Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); s.Beam(o * 1f + Vector3.up * 0.8f, o * 0.35f + Vector3.up * 3.6f, 0.15f); } s.Rod(Vector3.up * 3.5f, Vector3.up * 3.8f, 0.5f, 8).Hoop(Vector3.up * 2.1f, Vector3.right, Vector3.forward, 0.75f, 0.12f, 12, 4); });
                Light(t, Vector3.up * 4.3f, 0.7f, side < 0f ? Buoy : Starboard, i * 0.17f, 0.4f);
                t.localRotation = Quaternion.Euler(10f * (Hash(i, 390) - 0.5f), 90f * i, side * 13f);
                Stand(t, side * 17.5f, -18f, Back + (i + 0.5f) * Span / 10f);
            }
            // Rain off the upper sea.
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (24f + 30f * Hash(i, 395)), 6f, (i + 0.3f) * Span / 12f), new Vector3(0f, 0f, 80f), new Vector2(38f, 16f), 0.2f, t => Color.Lerp(t.Fog, Foam, 0.2f), 0.5f, 1.1f);
        }

        /// <summary>One waterspout, 40 high about its own middle: dark water, paler ribs wound up it, and its collar of foam at both ends.</summary>
        static Mesh[] Spout(int seed, float waist)
        {
            var kit = new[] { new MeshKit(), new MeshKit() };
            const int around = 18, up = 16;
            Vector3 On(int i, int j)
            {
                float v = j / (float)up * 2f - 1f, a = i * Tunnel.TwoPi / around + v * 2.6f, r = waist + (4f + waist) * Mathf.Pow(Mathf.Abs(v), 3.4f) + 0.28f * waist * Mathf.Sin(3f * i * Tunnel.TwoPi / around);
                return new Vector3(Mathf.Cos(a) * r + 1.4f * Mathf.Sin(v * 3f + seed), v * 20f, Mathf.Sin(a) * r);
            }
            for (int i = 0; i < around; i++) for (int j = 0; j < up; j++) { Vector3 p = On(i, j), q = On(i + 1, j + 1); kit[i % 6 < 2 ? 1 : 0].Quad(p, On(i + 1, j), q, On(i, j + 1), new Vector3(p.x + q.x, 0f, p.z + q.z)); }
            var foam = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
                for (int i = 0; i < 16; i++) { float a = i * Tunnel.TwoPi / 16f, r = waist + 4.4f + 1.8f * Hash(i, seed + 400), k = 0.9f + Hash(i, seed + 401); foam.Lump(new Vector3(Mathf.Cos(a) * r, e * (17.4f - 0.7f * k), Mathf.Sin(a) * r), new Vector3(k * 1.4f, k, k * 1.4f), Quaternion.identity, 0.24f, 7, 5); }
            Mesh m0 = kit[0].Build("spout"), m1 = kit[1].Build("spout");
            Smooth(m0, m1);
            return new[] { m0, m1, foam.Done("spout foam") };
        }

        protected override void Stir(float dt)
        {
            for (int i = 0; i < spouts.Count; i++) spouts[i].localRotation = Quaternion.Euler(0f, Clock * (70f + 9f * i), 0f);
            // Far lightning between the two seas: the haze itself lights, twice, and is dark again.
            float beat = Mathf.Repeat(Clock, 9.7f), flash = Share(Stretches[2]) * Mathf.Max(Mathf.Exp(-beat * 9f), beat > 0.22f ? 0.7f * Mathf.Exp(-(beat - 0.22f) * 6f) : 0f);
            if (flash > 0.01f) RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.3f, 0.46f, 0.42f), 0.4f * flash);
        }

        /// <summary>The landmark: the spout that all the rest came from, as thick as a mountain, with green light inside it.</summary>
        Transform GreatSpout()
        {
            Transform end = Node("The Great Spout", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Accent, Foam, 0.35f), 0.62f);
            Material foam = Distant(t => Color.Lerp(t.Fog, Foam, 0.55f)), far = Distant(t => t.Fog * 1.3f);
            var kit = new MeshKit[6];
            for (int i = 0; i < 6; i++) kit[i] = new MeshKit();
            const int around = 80, up = 30;
            Vector3 On(int i, int j)
            {
                float v = j / (float)up * 2f - 1f, a = i * Tunnel.TwoPi / around - v * 1.9f, r = 11f + 34f * Mathf.Pow(Mathf.Abs(v), 2.8f) + 1.3f * Mathf.Sin(i * Tunnel.TwoPi * 5f / around);
                return new Vector3(Mathf.Cos(a) * r + 5f * Mathf.Sin(v * 2.4f), v * 36f, Mathf.Sin(a) * r * 0.4f);
            }
            for (int i = 0; i < around; i++)
                for (int j = 0; j < up; j++)
                {
                    Vector3 p = On(i, j), q = On(i + 1, j + 1);
                    if (p.z + q.z > 0f) continue;       // the side turned away
                    float v = (j + 0.5f) / up * 2f - 1f, wind = Mathf.Repeat((i + 0.5f) * 5f / around, 1f), lit = 0.1f + 0.3f * (1f - Mathf.Abs(v)) + 0.55f * Mathf.Pow(wind, 2.4f);
                    kit[Mathf.Clamp((int)(lit * 6f), 0, 5)].Quad(On(i, j), On(i + 1, j), On(i + 1, j + 1), On(i, j + 1), Vector3.back);
                }
            for (int i = 0; i < 6; i++) MeshKit.Child(end, "Spout", kit[i].Build("great spout"), tone[i], Vector3.zero, Vector3.zero);
            Sculpt collar = new Sculpt(), lesser = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
                for (int i = 0; i < 34; i++) { float x = (i - 16.5f) * 3.4f, k = 3f + 3.4f * Hash(i, 410 + e); collar.Lump(new Vector3(x, e * (31f + 0.014f * x * x * (0.3f + Hash(i, 412))), -20f + 0.012f * x * x), new Vector3(k * 1.5f, k, k), Quaternion.identity, 0.2f, 8, 5); }
            foreach (float x in new[] { -62f, -41f, 47f, 78f }) lesser.Tube(new[] { new Vector3(x + 2f, -42f, 6f), new Vector3(x, -20f, 6f), new Vector3(x - 1.4f, 2f, 6f), new Vector3(x + 1f, 22f, 6f), new Vector3(x + 3f, 42f, 6f) }, new[] { 13f, 4f, 2.2f, 3.6f, 14f }, 10);
            MeshKit.Child(end, "Collar", collar.Done("collar"), foam, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Lesser Spouts", lesser.Done("lesser spouts"), far, Vector3.zero, Vector3.zero);
            Veil v0 = Before(end);
            v0.Glow(new Vector3(5f, -2f, -20f), new Vector3(26f, 66f, 1f), t => t.Accent * 0.36f);
            v0.Glow(new Vector3(0f, 0f, 10f), new Vector3(170f, 40f, 1f), t => t.Accent * 0.2f);
            return end;
        }
    }
}
