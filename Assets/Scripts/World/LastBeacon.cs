using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 9, Last Beacon (RSG-T268): the end of the charted lane, and what lies round the light past the end of it. The Marked
    /// Shoal, flat broken rock above and below with the pilots' buoys still moored to it; through a curtain of ice to the Rime,
    /// where all that the wrecks lost has frozen again round them, every one of them on the same heading; and through a breach in
    /// the crust to the Hollow, a small world eaten out from inside, where something long and black has been standing.
    /// The stage's own things have the middle of the view: the beacon with its rock (17 either side, down to 38, seen before and
    /// behind the landmarks), wrecks that drift at 18 to 42 on both sides within 15 of the lane's height, and in the second
    /// district dead ships at 16 to 36 all round. Nothing large of this stands in any of those.
    /// </summary>
    public sealed class LastBeacon : StagePlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<LastBeacon>(9);

        static readonly Color Lamp9 = new Color(1f, 0.95f, 0.69f), Ice = new Color(0.62f, 0.8f, 0.86f), Slate = new Color(0.1f, 0.11f, 0.14f), Rusty = new Color(0.4f, 0.16f, 0.1f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Marked Shoal", Build = Shoal, Mark = PilotStation, Up = 0f,
                Air = new Surrounds.Place { Banks = 24, Thick = 0.22f, Size = 44f, Tint = 0.06f }
            },
            new District
            {
                Name = "The Rime", From = 0.3f, Gate = IceCurtain, Build = Rime, Mark = Bows, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.5f, 0.6f, 0.64f);
                    t.Accent = Ice;
                    t.Fog = new Color(0.115f, 0.178f, 0.198f);
                    t.Background = new Color(0.04f, 0.07f, 0.084f);
                    t.FogStart = 20f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 54, Thick = 0.4f, Size = 34f, Pale = 0.36f, Tint = 0.1f }
            },
            new District
            {
                Name = "The Hollow", From = 0.63f, Gate = Breach, Build = Hollow, Mark = Mouth, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.35f, 0.33f);
                    t.Accent = Lamp9;
                    t.Fog = new Color(0.066f, 0.054f, 0.052f);
                    t.Background = new Color(0.012f, 0.011f, 0.017f);
                    t.FogStart = 38f; t.FogEnd = 180f;
                },
                Air = new Surrounds.Place { Banks = 16, Thick = 0.16f, Size = 38f, Tint = 0.12f }
            }
        };

        Material Ground(float how, float tile) => Solid(t => t.Rock * how, 0.09f, Surface.Rock, tile);
        Material Steel(float how, float rust = 0f) => Solid(t => Color.Lerp(Color.Lerp(t.Rock, new Color(0.42f, 0.46f, 0.52f), 0.6f), Rusty, rust) * how, 0.08f, Surface.Plate, 5f);
        Material Frost(float how, float tile) => Solid(t => Color.Lerp(t.Rock, Ice, 0.6f) * how, 0.16f, Surface.Ice, tile);

        // ---------------------------------------------------------------- the Marked Shoal

        async void Shoal()
        {
            Material[] rock = { Ground(0.44f, 14f), Ground(0.56f, 11f), Ground(0.7f, 8f) };
            Material steel = Steel(0.6f), rust = Steel(0.72f, 0.65f), pale = Solid(t => new Color(0.6f, 0.6f, 0.56f), 0.08f, Surface.Plate, 5f), dark = Steel(0.3f);
            // The shoal lies in beds, over and under: slabs that split along one grain and never drifted far apart.
            for (int i = 0; i < 30; i++)
            {
                await Slices.Breath;
                float up = i % 2 * 2f - 1f, high = 2.2f + 2.6f * Hash(i, 1), wide = 9f + 12f * Hash(i, 2), deep = i / 2 % 3 * 10f;
                Vector3 at = new Vector3(88f * (Hash(i, 3) - 0.5f), up * (18.6f + high * 1.5f + deep + 3f * Hash(i, 4)), Back + (i + 0.5f) * Span / 30f);
                // Nothing in the middle where the beacon's own rock hangs.
                if (up < 0f && Mathf.Abs(at.x) < 20f + wide) at.y -= 24f;
                Transform n = Node("Slab", Vector3.zero);
                Part(n, "Slab", Crag(i % 8 + 60, 3, 9, 2), rock[i % 3], Vector3.zero, Vector3.zero, new Vector3(wide, high, wide * (0.75f + 0.5f * Hash(i, 5))));
                // A thinner leaf come away from it, and rubble in the split.
                Part(n, "Leaf", Crag(i % 5 + 70, 2, 9, 0), rock[(i + 1) % 3], new Vector3(wide * 0.3f, up * (high * 1.45f + 0.8f), 1.5f), new Vector3(0f, 40f * i, 4f), new Vector3(wide * 0.7f, high * 0.3f, wide * 0.6f));
                n.localRotation = Quaternion.Euler(7f * (Hash(i, 6) - 0.5f), 360f * Hash(i, 7), 0f) ;
                Stream(n, at);
            }
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, r = 9f + 9f * Hash(i, 10);
                Stream("Rock", Crag(i % 8 + 60, 3, 9, 3), rock[i % 3], new Vector3(s * (47f + r + 14f * Hash(i, 11)), 62f * (Hash(i, 12) - 0.5f), Back + (i + 0.5f) * Span / 14f), new Vector3(0f, 80f * i, 6f), new Vector3(r, r * 0.55f, r * 1.15f));
            }
            for (int i = 0; i < 44; i++)
            {
                await Slices.Breath;
                float size = 0.35f + 1.8f * Hash(i, 13) * Hash(i, 14), a = (i % 2 == 0 ? 90f : 270f) + 96f * (Hash(i, 15) - 0.5f);
                Tumble("Chip", Crag(i % 6 + 60, 1, 8, 0), rock[i % 3], Around(a * Mathf.Deg2Rad, 14f + size + 10f * Hash(i, 16), Back + (i + 0.5f) * Span / 44f), new Vector3(size, size * 0.5f, size * 1.2f), i, 14f);
            }
            // The pilots' buoys, on chains to the beds; most of them out.
            Mesh can = Buoy(out Mesh cage, out Mesh mark);
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float up = i % 2 * 2f - 1f, x = (i / 2 % 2 * 2f - 1f) * ((up > 0f ? 3f : 20f) + 8f * Hash(i, 20));
                Transform n = Node("Buoy", Vector3.zero), b = Joint(n, new Vector3(x, up * 22.6f, 0f));
                // Its head toward the lane, leaning on its chain.
                b.localRotation = Quaternion.Euler(14f * (Hash(i, 21) - 0.5f), 70f * i, (up > 0f ? 180f : 0f) + 16f * (Hash(i, 22) - 0.5f));
                Part(b, "Can", can, i % 3 == 0 ? pale : rust, Vector3.zero, Vector3.zero, Vector3.one);
                Part(b, "Cage", cage, steel, Vector3.zero, Vector3.zero, Vector3.one);
                Part(b, "Mark", mark, i % 3 == 0 ? rust : pale, Vector3.zero, Vector3.zero, Vector3.one);
                Put(n, "Mooring", dark, s => Chain(s, new Vector3(x, up * 24.4f, 0f), new Vector3(x * 1.8f, up * 42f, 9f), up * -2f, 1.1f));
                if (i % 5 < 2) Light(b, new Vector3(0f, 5.2f, 0f), 0.6f, new Color(0.7f, 0.85f, 1f), i * 0.23f, 0.3f);
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 10f));
            }
            // Leading marks: boards on tall masts, well out to the side, built on rocks of their own.
            await Slices.Breath;
            Mesh mast = new Sculpt().With(s =>
            {
                Lattice(s, new Vector3(0f, -20f, 0f), new Vector3(0f, 17f, 0f), 3f, 3f, 0.5f, 10);
                for (int k = 0; k < 4; k++) s.Beam(new Vector3(0f, 8f, 0f), new Vector3((k % 2 * 2 - 1) * 9f, -19f, (k / 2 * 2 - 1) * 9f), 0.2f);
                for (int k = 0; k < 6; k++) s.Beam(new Vector3(-5.4f, 11f + k * 2f, 0.5f), new Vector3(5.4f, 11f + k * 2f, 0.5f), 0.3f);
                s.Box(new Vector3(0f, -17f, -3f), new Vector3(5f, 4f, 4f)).Box(new Vector3(0f, -14.8f, -3f), new Vector3(5.8f, 0.5f, 5f));
            }).Done("leading mast"), boards = new Sculpt().With(s =>
            {
                // Slats in a diamond, some gone.
                for (int k = 0; k < 12; k++) if (k != 4 && k != 9) { float w = 6.2f - Mathf.Abs(k - 5.5f); s.Box(new Vector3(k == 7 ? 0.8f : 0f, 10.6f + k * 1.02f, 0f), new Vector3(w * 1.9f, 0.84f, 0.24f), Quaternion.Euler(0f, 0f, k == 7 ? 9f : 0f)); }
            }).Done("leading boards");
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform n = Node("Leading Mark", Vector3.zero);
                Part(n, "Mast", mast, steel, Vector3.zero, Vector3.zero, Vector3.one);
                Part(n, "Boards", boards, i % 4 < 2 ? pale : rust, Vector3.zero, Vector3.zero, Vector3.one);
                Part(n, "Foot", Crag(i + 60, 3, 9, 3), rock[1], new Vector3(0f, -26f, 0f), new Vector3(0f, 70f * i, 0f), new Vector3(15f, 8f, 13f));
                n.localRotation = Quaternion.Euler(0f, 0f, 9f * (Hash(i, 24) - 0.5f));
                Stream(n, new Vector3(s * 53f, 4f + 6f * Hash(i, 25), Back + (i + 0.2f) * Span / 6f));
            }
        }

        /// <summary>A pilots' buoy, its head up at 5: a drum with its ring and tail, a cage over it, two cones for a topmark.</summary>
        static Mesh Buoy(out Mesh cage, out Mesh mark)
        {
            Sculpt s = new Sculpt(), c = new Sculpt(), m = new Sculpt();
            s.Tube(new[] { new Vector3(0f, -1.8f, 0f), new Vector3(0f, -1.3f, 0f), new Vector3(0f, 0.9f, 0f), new Vector3(0f, 1.3f, 0f) }, new[] { 0.9f, 1.9f, 1.9f, 1.4f }, 14);
            c.Hoop(new Vector3(0f, 0f, 0f), Vector3.right, Vector3.forward, 2f, 0.16f, 18, 5).Rod(new Vector3(0f, -1.8f, 0f), new Vector3(0f, -3.4f, 0f), 0.24f, 7).Lump(new Vector3(0f, -3.4f, 0f), new Vector3(0.7f, 0.5f, 0.7f), Quaternion.identity, 0.1f, 8, 5);
            for (int i = 0; i < 4; i++) { Quaternion q = Quaternion.Euler(0f, i * 90f, 0f); c.Beam(q * new Vector3(1.2f, 1.2f, 0f), q * new Vector3(0.36f, 4.8f, 0f), 0.15f).Beam(q * new Vector3(0.9f, 2.5f, 0f), q * new Vector3(0f, 3.4f, 0.6f), 0.1f); }
            c.Hoop(new Vector3(0f, 3f, 0f), Vector3.right, Vector3.forward, 0.8f, 0.09f, 12, 4).Box(new Vector3(0f, 4.8f, 0f), new Vector3(0.9f, 0.14f, 0.9f));
            m.Lathe(new[] { new Vector2(0.95f, 1.75f), new Vector2(0f, 3.05f) }, 10, Vector3.zero, Quaternion.identity).Lathe(new[] { new Vector2(0f, 3.1f), new Vector2(0.72f, 4.4f) }, 10, Vector3.zero, Quaternion.identity);
            cage = c.Done("buoy cage"); mark = m.Done("buoy mark");
            return s.Done("buoy");
        }

        Material[] Tones(Func<Theme, Color> lit) => new[]
        {
            Distant(t => Color.Lerp(t.Background, t.Fog, 0.45f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.12f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.3f)),
            Distant(t => Color.Lerp(t.Fog, lit(t), 0.55f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.85f))
        };

        /// <summary>The last pilots' station, on two rocks with a chain across the lane between them. A window or two is still lit.</summary>
        Transform PilotStation()
        {
            Transform end = Node("The Pilot Station", Vector3.zero);
            Material[] tone = Tones(t => Color.Lerp(t.Rock, new Color(0.62f, 0.72f, 0.88f), 0.35f));
            var sun = new Vector3(-0.6f, 0.65f, -0.45f);
            void Rock(int seed, Vector3 at, Vector3 size, float lean)
            {
                Transform r = Joint(end, at);
                r.localRotation = Quaternion.Euler(0f, 0f, lean);
                r.localScale = size;
                Relief(r, Crag(seed, 4, 10, 4), tone, Quaternion.Inverse(r.localRotation) * sun);
            }
            Rock(80, new Vector3(-72f, -16f, 10f), new Vector3(46f, 27f, 30f), -6f);
            Rock(81, new Vector3(76f, 8f, 14f), new Vector3(40f, 22f, 28f), 9f);
            Rock(82, new Vector3(58f, -39f, 4f), new Vector3(19f, 7f, 16f), -4f);
            Rock(83, new Vector3(-48f, 44f, 12f), new Vector3(23f, 6f, 16f), 7f);
            Sculpt s = new Sculpt(), l = new Sculpt();
            // The station: a light tower that has been dark for years, houses on stilts down the slope, a mast, a landing stage.
            s.Pier(new Vector3(-60f, 0f, -6f), new[] { new Vector3(0f, 6f, 5f), new Vector3(6f, 5.4f, 4.6f), new Vector3(6f, 4f, 3.6f), new Vector3(35f, 2.6f, 2.4f), new Vector3(36.5f, 4.8f, 4.4f), new Vector3(37.6f, 4.8f, 4.4f), new Vector3(37.6f, 2.6f, 2.4f), new Vector3(43f, 2.6f, 2.4f), new Vector3(43f, 3.6f, 3.4f), new Vector3(46f, 0.8f, 0.8f) }, 1.4f, Quaternion.identity);
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3(-52f + 6.6f * i, 7f - 4.1f * i, -17f);
                s.Box(at, new Vector3(5.6f, 4.4f, 5f)).Box(at + new Vector3(0f, 2.6f, 0f), new Vector3(6.4f, 0.7f, 5.8f)).Beam(at + new Vector3(-2f, -2f, 0f), at + new Vector3(-4f, -14f, 3f), 0.6f).Beam(at + new Vector3(2f, -2f, 0f), at + new Vector3(-1f, -14f, 3f), 0.6f);
                if (i > 0) s.Beam(at + new Vector3(-3f, 0f, -1f), at + new Vector3(-6.4f, 3.4f, -1f), 1f);
                if (i == 1 || i == 3) l.Box(at + new Vector3(0.9f, 0.4f, -2.7f), new Vector3(1.6f, 1.1f, 0.3f));
            }
            Lattice(s, new Vector3(-84f, 4f, -8f), new Vector3(-84f, 52f, -8f), 3.4f, 3f, 0.7f, 12);
            for (int k = 0; k < 4; k++) s.Beam(new Vector3(-84f, 50f - 9f * k, -8f), new Vector3(-84f + (k % 2 * 2 - 1) * 25f, 0f, -8f), 0.28f);
            s.Beam(new Vector3(-90f, 44f, -8f), new Vector3(-78f, 44f, -8f), 0.7f).Beam(new Vector3(-88f, 36f, -8f), new Vector3(-80f, 36f, -8f), 0.7f);
            Lattice(s, new Vector3(-30f, -13f, -14f), new Vector3(-23.5f, -11f, -14f), 3f, 2f, 0.6f, 2);
            // The leading board on the other rock, and the boom chain high across.
            Lattice(s, new Vector3(64f, 22f, -6f), new Vector3(66f, 58f, -6f), 4f, 3f, 0.8f, 9);
            for (int k = 0; k < 9; k++) if (k != 5) s.Box(new Vector3(66f, 41f + k * 2.5f, -8.4f), new Vector3(2f + 3.4f * (4.6f - Mathf.Abs(k - 4f)), 2f, 0.5f));
            Chain(s, new Vector3(-57.5f, 34f, -6f), new Vector3(62f, 40f, -6f), 9f, 4.2f);
            Relief(end, s.Done("station"), tone, sun);
            MeshKit.Child(end, "Windows", l.Done("station windows"), Distant(t => new Color(1f, 0.78f, 0.46f) * 1.5f), Vector3.zero, Vector3.zero);
            Veil air = Before(end);
            air.Glow(new Vector3(-90f, 46f, 40f), new Vector3(150f, 110f, 1f), t => Color.Lerp(t.Fog, new Color(0.45f, 0.62f, 0.95f), 0.35f) * 0.3f);
            return end;
        }

        // ---------------------------------------------------------------- the curtain

        /// <summary>A wall of frozen vapour that has grown across the lane, fluted, a ship standing out of it, hung with ice round the one hole.</summary>
        async void IceCurtain()
        {
            Transform g = Node("Ice Curtain", Vector3.zero);
            Material[] ice = { Frost(0.3f, 12f), Frost(0.46f, 9f), Frost(0.68f, 7f) };
            float Out(float a) => 62f + 9f * Mathf.Sin(a * 3f + 0.8f) + 6f * Mathf.Abs(Mathf.Sin(a * 7f)) + 5f * Hash(Mathf.RoundToInt(a * 13f), 30);
            float In(float a, float u) => 15.2f + 1.5f * Mathf.Abs(Mathf.Sin(a * 6.5f + u * 1.4f)) + 3.4f * (u - 0.5f) * (u - 0.5f);
            await Slices.Breath;
            Mesh[] m = Bore(In, Out, 0f, 15f, 80, 5f, 3, (a, r, face) => face == 0 ? (Mathf.Sin(a * 13f) > 0.2f ? 2 : 1) : r < 20f ? 2 : Mathf.Sin(a * 9f + 0.06f * r) > 0.35f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (m[i] != null) Part(g, "Curtain", m[i], ice[i], Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Curtain Edge", Builder.Rim(Out, -5f, 20f, 80), ice[1], Vector3.zero, Vector3.zero, Vector3.one);
            // Flutes: ridges of clear ice running out from the hole, thick and thin.
            Put(g, "Flutes", ice[1], s =>
            {
                for (int i = 0; i < 26; i++)
                {
                    float a = (i + 0.7f * Hash(i, 31)) * Tunnel.TwoPi / 26f, r = 17.4f + 2f * Hash(i, 32), thick = 0.8f + 1.5f * Hash(i, 33), to = 34f + 26f * Hash(i, 34);
                    s.Tube(new[] { Around(a, r, -1.4f), Around(a + 0.03f, r + 5f, -2.8f), Around(a - 0.02f, Mathf.Lerp(r, to, 0.6f), -4.4f), Around(a + 0.05f, to, -4f) }, new[] { thick * 0.6f, thick, thick * 1.5f, 0.2f }, 7);
                }
            });
            // What hangs off the lip reaches back along the lane and not across it.
            Put(g, "Icicles", ice[2], s =>
            {
                for (int i = 0; i < 44; i++)
                {
                    float a = (i + 0.6f * Hash(i, 35)) * Tunnel.TwoPi / 44f, r = 17.2f + 1.4f * Hash(i, 36), far = 3f + 9f * Hash(i, 37) * Hash(i, 38);
                    s.Tube(new[] { Around(a, r + 0.4f, 1.4f), Around(a, r, -far * 0.4f), Around(a, r + 0.3f, -far) }, new[] { 0.9f, 0.5f, 0f }, 6);
                }
            });
            foreach ((float a, float r, float roll) in new[] { (0.55f, 36f, 40f), (3.6f, 41f, 200f) })
            {
                await Slices.Breath;
                Transform d = Joint(g, Around(a, r, -1f));
                d.localRotation = Quaternion.Euler(-10f, 16f, roll);
                Derelict(d, (int)r, 0.75f);
            }
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Rime

        Mesh[] hulls;
        Material hullPaint, hullDark, hullFrost;
        District paintedFor;

        /// <summary>A ship that iced over: 38 long, bow toward +z, rime grown thick on whatever faced the way she came.</summary>
        void Derelict(Transform on, int seed, float size)
        {
            if (hulls == null)
            {
                hulls = new Mesh[6];
                for (int k = 0; k < 2; k++) { hulls[k * 3] = Ship(k, out hulls[k * 3 + 1], out hulls[k * 3 + 2]); }
            }
            // Its colours belong to whichever district it is made in.
            if (paintedFor != Making) { hullPaint = Steel(0.44f, 0.3f); hullDark = Steel(0.24f); hullFrost = Frost(0.8f, 5f); paintedFor = Making; }
            int kind = seed % 2 * 3;
            Transform t = Joint(on, Vector3.zero);
            t.localScale = Vector3.one * size;
            Part(t, "Hull", hulls[kind], hullPaint, Vector3.zero, Vector3.zero, Vector3.one);
            Part(t, "Works", hulls[kind + 1], hullDark, Vector3.zero, Vector3.zero, Vector3.one);
            Part(t, "Rime", hulls[kind + 2], hullFrost, Vector3.zero, Vector3.zero, Vector3.one);
        }

        static Mesh Ship(int kind, out Mesh works, out Mesh rime)
        {
            Sculpt h = new Sculpt(), w = new Sculpt(), r = new Sculpt();
            // Stations of the hull: along, half beam, keel, deck.
            Vector4[] at = kind == 0
                ? new[] { new Vector4(-18f, 2.6f, -1.8f, 2.6f), new Vector4(-15f, 3.5f, -2.8f, 3f), new Vector4(-3f, 3.7f, -3.2f, 2.8f), new Vector4(8f, 3.3f, -3f, 2.8f), new Vector4(15f, 1.9f, -1.8f, 3.2f), new Vector4(20f, 0.25f, 0.6f, 3.6f) }
                : new[] { new Vector4(-19f, 3.4f, -2.4f, 1.6f), new Vector4(-12f, 4.4f, -3f, 2f), new Vector4(-1f, 3.1f, -2.2f, 2f), new Vector4(9f, 3f, -2.4f, 2.4f), new Vector4(17f, 2.2f, -1.6f, 2f), new Vector4(20f, 1.2f, -0.6f, 1.2f) };
            Vector3 P(int i, int k) { Vector4 s = at[i]; float mid = (s.z + s.w) * 0.5f; return (k % 6) switch { 0 => new Vector3(s.y * 0.45f, s.z, s.x), 1 => new Vector3(s.y, mid - 0.2f, s.x), 2 => new Vector3(s.y * 0.86f, s.w, s.x), 3 => new Vector3(-s.y * 0.86f, s.w, s.x), 4 => new Vector3(-s.y, mid - 0.2f, s.x), _ => new Vector3(-s.y * 0.45f, s.z, s.x) }; }
            for (int i = 0; i + 1 < at.Length; i++)
            {
                var mid = new Vector3(0f, (at[i].z + at[i].w) * 0.5f, (at[i].x + at[i + 1].x) * 0.5f);
                for (int k = 0; k < 6; k++) h.Face(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), (P(i, k) + P(i + 1, k + 1)) * 0.5f - mid);
            }
            for (int e = 0; e < at.Length; e += at.Length - 1) h.Face(P(e, 0), P(e, 1), P(e, 4), P(e, 5), e == 0 ? Vector3.back : Vector3.forward).Face(P(e, 1), P(e, 2), P(e, 3), P(e, 4), e == 0 ? Vector3.back : Vector3.forward);
            // Decks aft, a mast, holds or guns forward, drives.
            w.Box(new Vector3(0f, 4.2f, -9f), new Vector3(4.6f, 3f, 8f)).Box(new Vector3(0f, 6.6f, -8f), new Vector3(3.4f, 2f, 4.6f)).Box(new Vector3(0f, 7.2f, -5.8f), new Vector3(5.6f, 0.6f, 1.6f));
            w.Beam(new Vector3(0f, 7f, -9f), new Vector3(0f, 13f, -9.6f), 0.4f).Beam(new Vector3(-2f, 11f, -9.4f), new Vector3(2f, 11f, -9.4f), 0.24f);
            for (int i = 0; i < 3; i++)
            {
                float z = 1f + 4.6f * i;
                if (kind == 0) w.Box(new Vector3(0f, 3.2f, z), new Vector3(3.8f, 0.9f, 3.4f)).Beam(new Vector3(2.2f, 3f, z + 2.2f), new Vector3(-1.4f, 7.4f, z + 1f), 0.24f);
                else w.Box(new Vector3(0f, 2.9f, z), new Vector3(2.2f, 1.2f, 2.6f)).Rod(new Vector3(-0.4f, 3.1f, z + 1f), new Vector3(-0.4f, 3.6f, z + 4f), 0.16f, 6).Rod(new Vector3(0.4f, 3.1f, z + 1f), new Vector3(0.4f, 3.6f, z + 4f), 0.16f, 6);
            }
            for (int e = -1; e <= 1; e += 2) w.Rod(new Vector3(e * 1.4f, -0.2f, at[0].x - 1.8f), new Vector3(e * 1.4f, -0.2f, at[0].x + 0.4f), 1.1f, 11).Beam(new Vector3(e * at[1].y, -0.4f, -14f), new Vector3(e * at[3].y * 1.04f, -0.1f, 8f), 0.5f);
            // Rime: a crust on the back of everything, drawn out into feathers astern.
            for (int i = 0; i < 26; i++)
            {
                float z = Mathf.Lerp(-18f, 12f, Hash(i, kind + 40)), a = Hash(i, 41) * Tunnel.TwoPi, big = 0.6f + 1.2f * Hash(i, 42);
                Vector3 p = new Vector3(Mathf.Cos(a) * 3.2f, 0.2f + Mathf.Sin(a) * 2.7f + (z < -5f && Mathf.Sin(a) > 0.2f ? 3.4f : 0f), z);
                r.Lump(p, new Vector3(big * 1.2f, big * 0.8f, big * 1.7f), Quaternion.identity, 0.2f, 8, 5);
                if (i % 2 == 0) { Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); r.Tube(new[] { p, p + o * 1.2f + Vector3.back * (2f + 2f * big), p + o * 1.8f + Vector3.back * (4f + 5f * big) }, new[] { big * 0.7f, big * 0.4f, 0f }, 6); }
            }
            works = w.Done("derelict works"); rime = r.Done("derelict rime");
            return h.Done("derelict");
        }

        async void Rime()
        {
            Material[] ice = { Frost(0.34f, 16f), Frost(0.48f, 12f), Frost(0.66f, 8f) };
            Material bright = Frost(0.9f, 4f);
            // A frozen cloud lies all along over the lane and under it, scooped and hung with ridges, open to the dark on both sides.
            const int rows = 22;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float up = s;
                Length[] bank = Loft(up > 0f ? "Frozen Cloud Above" : "Frozen Cloud Below", Span * 0.5f, rows, r =>
                {
                    float u = r * Tunnel.TwoPi / rows;
                    var o = new Vector2[17];
                    for (int i = 0; i < 17; i++)
                    {
                        float x = (i - 8f) * 8.4f, crest = Mathf.Abs(Mathf.Sin(u * 1.5f + i * 0.9f)) * 7f;
                        o[i] = new Vector2(x + 2f * Mathf.Sin(u * 2f + i * 1.7f), up * (43f + crest + 4f * Mathf.Sin(u + i * 0.5f + up) + 0.0035f * x * x + 2f * Hash(r, i + 50)));
                    }
                    return o;
                }, ice, (r, e) => e % 5 == 2 ? 2 : e % 2, -up);
                Smooth(Array.ConvertAll(bank, l => l.Mesh));
            }
            // Bergs with ships in them. All the bows lie one way.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float a = (i % 2 == 0 ? 0f : Mathf.PI) + 0.95f * (Hash(i, 51) - 0.5f), r = 11f + 6f * Hash(i, 52);
                Transform n = Node("Berg", Vector3.zero);
                Part(n, "Ice", Crag(i % 6 + 90, 3, 8, 0), ice[i % 3], new Vector3(0f, -2f, -9f), new Vector3(20f * i, 77f * i, 0f), new Vector3(r, r * 0.8f, r * 1.15f));
                Transform d = Joint(n, new Vector3(2f * Hash(i, 53), 2.5f, 5f));
                d.localRotation = Quaternion.Euler(14f * (Hash(i, 54) - 0.5f), 0f, 360f * Hash(i, 55));
                Derelict(d, i, 1f + 0.25f * Hash(i, 56));
                Put(n, "Plume", bright, s => Plume(s, new Vector3(0f, 0f, -14f), i, 11, 26f));
                Stream(n, Around(a, 47f + r + 9f * Hash(i, 57), Back + (i + 0.5f) * Span / 12f));
            }
            // Vapour that froze as it left them: sheaves of long curved blades, swept back, over and under the lane.
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float up = i % 2 * 2f - 1f;
                Transform n = Node("Frozen Plume", Vector3.zero);
                Put(n, "Plume", i % 3 == 0 ? bright : ice[2], s => Plume(s, Vector3.zero, i + 20, 9, 20f + 10f * Hash(i, 58)));
                n.localRotation = Quaternion.Euler(up * 14f, 16f * (Hash(i, 59) - 0.5f), 90f * i);
                Stream(n, new Vector3(64f * (Hash(i, 60) - 0.5f), up * 43.5f, Back + (i + 0.5f) * Span / 14f));
            }
            // Crystals adrift, small enough to be no more than glitter.
            await Slices.Breath;
            Mesh spark = new Sculpt().With(s => { foreach (Vector3 v in new[] { Vector3.up, Vector3.right, new Vector3(0.5f, 0.6f, 0.62f) }) s.Tube(new[] { v * -1f, Vector3.zero, v }, new[] { 0f, 0.15f, 0f }, 6); }).Done("rime crystal");
            await Slices.Breath;
            for (int i = 0; i < 60; i++) Tumble("Crystal", spark, bright, Around(Hash(i, 61) * Tunnel.TwoPi, 13.8f + 22f * Hash(i, 62), Back + (i + 0.5f) * Span / 60f), Vector3.one * (0.3f + 0.6f * Hash(i, 63)), i, 30f);
        }

        /// <summary>A sheaf of blades from one root, bending over and running out astern.</summary>
        static void Plume(Sculpt s, Vector3 root, int seed, int blades, float length)
        {
            for (int k = 0; k < blades; k++)
            {
                float a = (k + Hash(k, seed + 64)) * Tunnel.TwoPi / blades, l = length * (0.45f + 0.55f * Hash(k, seed + 65)), wide = l * (0.12f + 0.12f * Hash(k, seed + 66)), thick = 0.5f + 0.9f * Hash(k, seed + 67);
                Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                s.Tube(new[] { root, root + o * wide * 0.55f + Vector3.back * l * 0.25f, root + o * wide * 0.95f + Vector3.back * l * 0.6f, root + o * wide * 0.9f + Vector3.back * l }, new[] { thick * 1.3f, thick, thick * 0.55f, 0f }, 6, 0.45f);
            }
        }

        /// <summary>A ring of dead ships, iced together, every bow to the middle; the light that brought them stands where they point.</summary>
        Transform Bows()
        {
            Transform end = Node("The Bows", Vector3.zero);
            Material[] tone = Tones(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.8f), ice = Tones(t => Color.Lerp(t.Accent, Color.white, 0.25f));
            Mesh[] ship = new Mesh[2], works = new Mesh[2], rime = new Mesh[2];
            for (int k = 0; k < 2; k++) ship[k] = Ship(k, out works[k], out rime[k]);
            for (int i = 0; i < 13; i++)
            {
                float a = (i + 0.35f * Hash(i, 70)) * Tunnel.TwoPi / 13f + 0.2f, size = 1.15f + 0.6f * Hash(i, 71), down = Mathf.Max(0f, -Mathf.Sin(a)), r = 30f + 15f * down + 20f * size + 7f * Hash(i, 72);
                Transform d = Joint(end, Around(a, r, 3f + 7f * Hash(i, 73)));
                // Bow inward and a little toward us.
                Quaternion lie = Quaternion.LookRotation(Around(a, -1f, -0.28f), Around(a + 1.57f, 1f, 0f)) * Quaternion.Euler(0f, 0f, 200f * Hash(i, 74));
                d.localRotation = lie;
                d.localScale = Vector3.one * size;
                // Lit from the middle.
                Vector3 sun = Quaternion.Inverse(lie) * Around(a, -0.8f, -0.6f);
                Relief(d, ship[i % 2], tone, sun); Relief(d, works[i % 2], tone, sun); Relief(d, rime[i % 2], ice, sun);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = (i + 0.5f * Hash(i, 75)) * Tunnel.TwoPi / 16f, size = 11f + 11f * Hash(i, 76), r = 62f + 12f * Mathf.Max(0f, -Mathf.Sin(a)) + size * 0.6f + 9f * Hash(i, 77);
                Transform b = Joint(end, Around(a, r, 13f));
                b.localScale = new Vector3(size * 1.2f, size, size * 0.6f);
                Relief(b, Crag(i % 5 + 90, 2, 8, 0), ice, Around(a, -0.7f, -0.6f), 0.18f);
            }
            Veil air = Before(end);
            air.Glow(new Vector3(0f, 0f, 24f), new Vector3(130f, 130f, 1f), t => Color.Lerp(t.Accent, Lamp9, 0.4f) * 0.34f);
            for (int i = 0; i < 8; i++) { float a = i * Tunnel.TwoPi / 8f + 0.3f; air.Cloud(Look.CloudCard(i), false, Around(a, 62f, -26f - i), new Vector3(34f, 20f, 1f), t => { Color c = t.Fog * 1.2f; c.a = 0.5f; return c; }); }
            return end;
        }

        // ---------------------------------------------------------------- the breach

        /// <summary>The way in through the crust: broken rock, and round the hole a set of long black limbs that hold it open.</summary>
        async void Breach()
        {
            Transform g = Node("Breach", Vector3.zero);
            Material[] rock = { Ground(0.34f, 17f), Ground(0.46f, 12f), Ground(0.62f, 8f) };
            await Slices.Breath;
            Mesh[] m = Bore((a, u) => 16.4f + 1.4f * Uneven(a, u * 2f) + 6f * (u - 0.4f) * (u - 0.4f), a => 96f, 0f, 19f, 60, 7f, 3, (a, r, face) => face == 0 ? 0 : r < 21f ? 2 : Uneven(a * 1f, r * 0.05f + 3f) > 0.1f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (m[i] != null) Part(g, "Crust", m[i], rock[i], Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Broken Crust", rock[1], s =>
            {
                for (int i = 0; i < 22; i++)
                {
                    float a = i * 2.399f, size = 2f + 3.6f * Hash(i, 80), r = 18f + size + 13f * Hash(i, 81);
                    s.Lump(Around(a, r, -2f - 2f * Hash(i, 82)), new Vector3(size, size * 0.7f, size * 0.8f), Quaternion.Euler(50f * i, 30f * i, 70f * i), 0.24f, 8, 5);
                }
            });
            Sculpt black = new Sculpt(), edge = new Sculpt();
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                // Each comes out of the rock far off, bends at its knuckles, and sets its point on the lip.
                float a = (i + 0.3f) * Tunnel.TwoPi / 7f;
                Limb(black, edge, new[] { Around(a + 0.5f, 52f, 3f), Around(a + 0.36f, 41f, -9f), Around(a + 0.16f, 28f, -11f), Around(a, 18.6f, -6f), Around(a - 0.03f, 17.6f, 0.6f) }, 2.3f);
            }
            await Slices.Breath;
            Part(g, "Limbs", black.Done("breach limbs"), Black(), Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Limb Edges", edge.Done("breach limb edges"), Worn(), Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g);
        }

        Material Black() => Solid(t => Slate * 1.15f, 0.1f, Surface.Plate, 4f);
        Material Worn() => Solid(t => new Color(0.36f, 0.12f, 0.07f), 0.1f);

        /// <summary>A long black limb, made as the beacon's own legs are: plated shins, narrow at both ends, with a drum at each knuckle.</summary>
        static void Limb(Sculpt s, Sculpt edge, Vector3[] at, float thick)
        {
            for (int i = 0; i + 1 < at.Length; i++)
            {
                float k = thick * Mathf.Lerp(1f, 0.42f, i / (at.Length - 1.5f));
                Vector3 a = at[i], b = at[i + 1], d = (b - a).normalized, side = Vector3.Cross(d, Vector3.forward).normalized;
                bool last = i + 2 == at.Length;
                s.Tube(new[] { a, Vector3.Lerp(a, b, 0.22f), Vector3.Lerp(a, b, 0.7f), b }, new[] { k * 0.5f, k, k * 0.72f, last ? 0.04f : k * 0.4f }, 6, 0.7f);
                if (last) continue;
                s.Rod(b - Vector3.Cross(d, side) * k * 0.95f, b + Vector3.Cross(d, side) * k * 0.95f, k * 0.72f, 10);
                edge.Rod(b - Vector3.Cross(d, side) * k * 1.02f, b + Vector3.Cross(d, side) * k * 1.02f, k * 0.34f, 8);
                // A second bone beside the first, and a blade along the back.
                s.Beam(Vector3.Lerp(a, b, 0.1f) + side * k * 1.25f, Vector3.Lerp(a, b, 0.92f) + side * k * 0.7f, k * 0.3f);
                edge.Tube(new[] { Vector3.Lerp(a, b, 0.2f) - side * k * 0.95f, Vector3.Lerp(a, b, 0.5f) - side * k * 1.25f, Vector3.Lerp(a, b, 0.86f) - side * k * 0.6f }, new[] { 0f, k * 0.16f, 0f }, 4);
            }
        }

        // ---------------------------------------------------------------- the Hollow

        async void Hollow()
        {
            Material[] rock = { Ground(0.3f, 18f), Ground(0.4f, 14f), Ground(0.52f, 11f), Ground(0.66f, 8f) };
            // The shell from inside: bowls eaten into it one beside another, and through the thinnest the stars.
            const int rows = 24, round = 34;
            float Wall(int r, int i)
            {
                float u = r * Tunnel.TwoPi / rows, a = i % round * Tunnel.TwoPi / round;
                float bowl = Mathf.Abs(Mathf.Sin(a * 4f + 0.7f * Mathf.Sin(u * 2f))) * Mathf.Abs(Mathf.Sin(u * 1.5f + 0.8f * Mathf.Sin(a * 3f)));
                return 47f + 13f * bowl + 3f * Mathf.Sin(a * 3f + u) + 2f * Hash(r, i % round + 90);
            }
            await Slices.Breath;
            Length[] shell = Loft("Shell", Span * 0.5f, rows, r =>
            {
                var o = new Vector2[round + 1];
                for (int i = 0; i <= round; i++) { float a = i * Tunnel.TwoPi / round + 0.05f * Mathf.Sin(r * Tunnel.TwoPi / rows * 2f + i); if (i == round) a = Tunnel.TwoPi + 0.05f * Mathf.Sin(r * Tunnel.TwoPi / rows * 2f); float w = Wall(r, i); o[i] = new Vector2(Mathf.Cos(a) * w * 1.08f, Mathf.Sin(a) * w * 0.94f); }
                return o;
            }, rock, (r, e) => (Wall(r, e) + Wall((r + 1) % rows, e + 1)) * 0.5f > 60.2f ? -1 : 1 + (e % 4 == 2 ? 1 : 0) - (e % 7 == 3 ? 1 : 0), 1f);
            await Slices.Breath;
            Smooth(Array.ConvertAll(shell, l => l.Mesh));
            // Partitions that were left standing, eaten through.
            var part = new Mesh[2][];
            await Slices.Breath;
            for (int k = 0; k < 2; k++)
                part[k] = Bore((a, u) => 42f + 6f * Mathf.Sin(a * 2f + 2f * k) + 3.4f * Mathf.Sin(a * 5f + k) + 7f * (u - 0.5f) * (u - 0.5f), a => 68f, -2.4f, 2.8f, 56, 1.2f, 4, (a, r, face) => face == 0 ? 3 : r < 50f ? 2 : 1);
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Transform n = Node("Partition", Vector3.zero);
                for (int k = 0; k < 4; k++) if (part[i % 2][k] != null) Part(n, "Partition", part[i % 2][k], rock[k], Vector3.zero, Vector3.zero, Vector3.one);
                n.localRotation = Quaternion.Euler(9f * (Hash(i, 91) - 0.5f), 9f * (Hash(i, 92) - 0.5f), 180f * (i / 2 % 2));
                Stand(n, 0f, 0f, Back + (i + 0.3f) * Span / 6f);
            }
            // The limbs: where it stood, or others of it did. They come down from the roof and up from the floor, and stop short.
            Material black = Black(), worn = Worn(), dead = Solid(t => Lamp9 * 0.28f, 0.5f);
            var bone = new Mesh[3]; var trim = new Mesh[3];
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                Sculpt s = new Sculpt(), e = new Sculpt();
                float lean = 7f - 6f * k;
                Limb(s, e, new[] { new Vector3(lean * 2.4f, 57f, 6f), new Vector3(lean * 2.9f, 44f, 2f), new Vector3(lean * 1.2f, 33f, -5f), new Vector3(lean * 0.9f, 23f + 2f * k, -2f), new Vector3(lean * 0.4f, 17.6f + 2f * k, -7f) }, 2.6f);
                bone[k] = s.Done("standing limb"); trim[k] = e.Done("limb edges");
            }
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                Transform n = Node("Limb", Vector3.zero);
                n.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 76f * (Hash(i, 93) - 0.5f) : 180f + (i / 2 % 2 * 2f - 1f) * (30f + 18f * Hash(i, 93)));
                Part(n, "Limb", bone[i % 3], black, Vector3.zero, Vector3.zero, Vector3.one);
                Part(n, "Edges", trim[i % 3], worn, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(n, 0f, 0f, Back + (i + 0.5f) * Span / 12f);
            }
            // Cast shells of its head on the floor of the place: a hood, and a lens with no light in it.
            await Slices.Breath;
            Mesh hood = new Sculpt().With(s =>
            {
                s.Lathe(new[] { new Vector2(3.4f, 0f), new Vector2(4f, 1.4f), new Vector2(3.6f, 3.6f), new Vector2(2f, 5.4f), new Vector2(0.6f, 6f) }, 12, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f));
                for (int i = 0; i < 9; i++) { float a = Mathf.PI * (i / 8f) ; Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); s.Tube(new[] { o * 3.6f, o * 5f + Vector3.forward * 1.6f, o * 6.6f + Vector3.forward * 5f }, new[] { 0.9f, 0.7f, 0f }, 5, 0.35f); }
            }).Done("cast hood"), lens = new Sculpt().Lump(new Vector3(0f, 0f, -0.3f), new Vector3(2.9f, 2.9f, 0.7f), Quaternion.identity, 0f, 16, 6).Done("dead lens");
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                Transform n = Node("Cast Shell", Vector3.zero);
                Part(n, "Rest", Crag(i + 60, 3, 8, 2), rock[2], new Vector3(0f, -9f, 3f), new Vector3(0f, 60f * i, 0f), new Vector3(9f, 6.5f, 9f));
                Transform h = Joint(n, Vector3.zero);
                h.localRotation = Quaternion.Euler(18f, 60f * (Hash(i, 94) - 0.5f), 40f * (Hash(i, 95) - 0.5f));
                Part(h, "Hood", hood, black, Vector3.zero, Vector3.zero, Vector3.one);
                Part(h, "Lens", lens, dead, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(n, (i % 2 * 2f - 1f) * (27f + 7f * Hash(i, 96)), -26f, Back + (i + 0.7f) * Span / 5f);
            }
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float size = 0.5f + 2.4f * Hash(i, 97) * Hash(i, 98), a = (i % 2 == 0 ? 90f : 270f) + 86f * (Hash(i, 99) - 0.5f);
                Tumble("Crumb", Crag(i % 6 + 60, 1, 6, 0), rock[1 + i % 3], Around(a * Mathf.Deg2Rad, 16f + size + 14f * Hash(i, 100), Back + (i + 0.5f) * Span / 26f), Vector3.one * size, i + 60, 10f);
            }
        }

        /// <summary>The far side of the shell broken out. Beyond it there is nothing on any chart: only light bent round something that gives none.</summary>
        Transform Mouth()
        {
            Transform end = Node("The Mouth", Vector3.zero);
            Material[] tone = Tones(t => Color.Lerp(t.Rock, t.Accent, 0.35f));
            const int round = 64, rings = 8;
            for (int layer = 0; layer < 2; layer++)
            {
                var kits = new MeshKit[tone.Length];
                float near = layer == 0 ? 43f : 51f;
                Vector3 P(int i, int j)
                {
                    int c = i % round;
                    float a = c * Tunnel.TwoPi / round, jag = 6f * Mathf.Sin(a * 3f + layer * 2f) + 4f * Mathf.Sin(a * 7f + 1f) + 6f * (Hash(c, layer + 110) - 0.5f), r = near + jag + Mathf.Pow(j / (float)rings, 1.4f) * 90f;
                    return new Vector3(Mathf.Cos(a) * r * 1.2f, Mathf.Sin(a) * r * 0.95f - 1f, (layer == 0 ? 0f : 26f) - 5f * j + (j == 0 ? 0f : 3f * Hash(c * 9 + j, layer + 111)));
                }
                for (int i = 0; i < round; i++) for (int j = 0; j < rings; j++)
                {
                    // Bright along the break, and darker the farther from it; bowls show as patches a tone down.
                    float a = (i + 0.5f) * Tunnel.TwoPi / round, how = (j == 0 ? 0.95f : 0.62f * Mathf.Exp(-j * 0.42f)) * (0.72f + 0.35f * Mathf.Sin(a + 0.9f)) - 0.14f * Mathf.Abs(Mathf.Sin(a * 5f + j * 1.3f)) + 0.1f * Hash(i * 7 + j, 112) - 0.16f * layer;
                    int k = Mathf.Clamp((int)(how * tone.Length), 0, tone.Length - 1);
                    (kits[k] ??= new MeshKit()).Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), Vector3.back);
                }
                for (int k = 0; k < kits.Length; k++) if (kits[k] != null) MeshKit.Child(end, "Broken Shell", kits[k].Build("broken shell"), tone[k], Vector3.zero, Vector3.zero);
            }
            // Three thin arcs, none of them whole.
            Sculpt arc = new Sculpt(), faint = new Sculpt();
            foreach ((float r, float from, float to, float thick) in new[] { (29f, 0.5f, 2.9f, 0.42f), (31.4f, 3.7f, 5.3f, 0.26f), (34.5f, 1.2f, 2.3f, 0.2f) })
            {
                const int n = 30;
                var p = new Vector3[n + 1]; var w = new float[n + 1];
                for (int i = 0; i <= n; i++) { float u = i / (float)n; p[i] = Around(Mathf.Lerp(from, to, u), r, 34f); w[i] = thick * Mathf.Sin(Mathf.PI * u); }
                w[0] = w[n] = 0f;
                (r < 30f ? arc : faint).Tube(p, w, 5);
            }
            MeshKit.Child(end, "Bent Light", arc.Done("bent light"), Distant(t => new Color(0.75f, 0.86f, 1f) * 1.3f), Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Bent Light", faint.Done("faint light"), Distant(t => new Color(0.4f, 0.5f, 0.75f)), Vector3.zero, Vector3.zero);
            // Limbs of it on the edge, against the sky.
            Sculpt s0 = new Sculpt(), e0 = new Sculpt();
            foreach ((float a, float k) in new[] { (0.35f, 1f), (2.5f, -1f), (4.1f, 1f), (5.4f, -1f) })
                Limb(s0, e0, new[] { Around(a, 72f, -20f), Around(a + 0.12f * k, 60f, -26f), Around(a + 0.3f * k, 50f, -24f), Around(a + 0.42f * k, 39f, -20f), Around(a + 0.4f * k, 31f, -18f) }, 3.4f);
            Relief(end, s0.Done("far limbs"), new[] { tone[0], Distant(t => Slate * 0.7f), Distant(t => Color.Lerp(Slate, t.Accent, 0.12f)) }, new Vector3(-0.2f, 0.4f, 0.6f));
            Relief(end, e0.Done("far limb edges"), new[] { tone[0], Distant(t => new Color(0.3f, 0.1f, 0.06f)) }, new Vector3(-0.2f, 0.4f, -0.6f));
            Veil air = Before(end);
            air.Glow(Around(1.7f, 29f, 36f), new Vector3(56f, 16f, 1f), t => new Color(0.5f, 0.65f, 1f) * 0.22f);
            return end;
        }
    }
}
