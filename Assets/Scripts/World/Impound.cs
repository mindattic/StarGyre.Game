using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 62, Impound (RSG-T271): what becomes of a ship the Cordon has taken, in the order it happens to her. The Lines, where
    /// they stand on their sterns in gantries, rank behind rank to the edge of sight. The Breaking Hall, inside one of the great ones
    /// with her plates coming off and the torches at work in her ribs. Then the Tally, a gorge between cliffs of what was in them, sorted
    /// and stacked: bells, barrels, and everything else pressed into bales.
    /// </summary>
    public sealed class Impound : CordonWorks
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<Impound>(62);

        static readonly Color Lime = new Color(0.72f, 1f, 0.36f), Torch = new Color(0.75f, 0.9f, 1f), Hot = new Color(1f, 0.5f, 0.16f);

        sealed class Work { public MeshRenderer Glow; public float Seed; }
        readonly List<Work> torches = new List<Work>();
        MeshRenderer furnace;
        Transform fan, slung;
        District lines, hall, tally;

        protected override District[] Course() => new[]
        {
            lines = new District
            {
                Name = "The Lines",
                Look = t =>
                {
                    t.Rock = new Color(0.52f, 0.54f, 0.44f); t.Accent = Lime;
                    t.Fog = new Color(0.27f, 0.31f, 0.2f); t.Background = new Color(0.12f, 0.145f, 0.105f); t.FogStart = 34f; t.FogEnd = 180f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 34f, Pale = 0.2f, From = 195f, To = 345f },
                Build = Lines, Mark = County, Up = 2f
            },
            hall = new District
            {
                Name = "The Breaking Hall", From = 0.32f,
                Look = t =>
                {
                    t.Rock = new Color(0.52f, 0.44f, 0.38f); t.Accent = Hot;
                    t.Fog = new Color(0.2f, 0.128f, 0.085f); t.Background = new Color(0.07f, 0.042f, 0.032f); t.FogStart = 30f; t.FogEnd = 156f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.28f, Size = 24f, Tint = 0.1f },
                Gate = OpenStern, Build = Breaking, Mark = Furnace, Closed = true
            },
            tally = new District
            {
                Name = "The Tally", From = 0.64f,
                Look = t =>
                {
                    t.Rock = new Color(0.54f, 0.6f, 0.61f); t.Accent = Lime;
                    t.Fog = new Color(0.185f, 0.255f, 0.265f); t.Background = new Color(0.07f, 0.1f, 0.115f); t.FogStart = 34f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 28, Thick = 0.28f, Size = 30f, Pale = 0.25f, From = 215f, To = 325f },
                Gate = BalingPress, Build = Tally, Mark = Assay, Up = 2f
            }
        };

        protected override void Live(float dt, float speed)
        {
            foreach (Work w in torches)
            {
                // A torch burns for a while, then the man moves along.
                float on = Mathf.Repeat(Clock * 0.23f + w.Seed, 1f) < 0.72f ? 1f : 0f, k = on * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Clock * 37f + w.Seed * 9f) * Mathf.Sin(Clock * 23f + w.Seed * 5f)));
                w.Glow.enabled = k > 0f;
                Look.Fade(w.Glow, Torch * (1.1f * k), Color.black, 0.999f);
            }
            if (Marked == lines) slung.localRotation = Quaternion.Euler(0f, 12f * Mathf.Sin(Clock * 0.21f), 2.4f * Mathf.Sin(Clock * 0.5f));
            if (Marked == hall) Look.Fade(furnace, Hot * ((0.75f + 0.08f * Mathf.Sin(Clock * 1.9f) + 0.04f * Mathf.Sin(Clock * 11f)) * Sight(hall)), Color.black, 0.999f);
            if (Marked == tally) fan.localRotation = Quaternion.Euler(0f, 0f, 58f * Mathf.Sin(Clock * 0.37f));
        }

        // ---------------------------------------------------------------- the Lines

        async void Lines()
        {
            Material ground = Finish.On(Solid(t => t.Rock * 0.4f, 0.08f, Surface.Sand, 16f), Finish.Kind.Concrete, 0.1f, 0.8f), worn = Solid(t => t.Rock * 0.58f, 0.08f, Surface.Plate, 12f), iron = Solid(t => t.Rock * 0.32f, 0.07f, Surface.Plate, 5f), pale = Solid(t => t.Rock * 0.84f, 0.09f, Surface.Plate, 7f), yellow = Solid(t => new Color(0.55f, 0.44f, 0.14f), 0.1f, Surface.Plate, 5f);
            Material lamp = Shine(t => Lime * 1.4f), white = Shine(t => new Color(1f, 0.98f, 0.86f) * 1.3f), riding = Shine(t => new Color(1f, 0.35f, 0.2f) * 1.3f);
            Material[] hulls = { Solid(t => new Color(0.5f, 0.3f, 0.2f), 0.09f, Surface.Plate, 8f), Solid(t => new Color(0.6f, 0.6f, 0.54f), 0.1f, Surface.Plate, 8f), Solid(t => new Color(0.27f, 0.38f, 0.36f), 0.09f, Surface.Plate, 8f), Solid(t => new Color(0.52f, 0.46f, 0.24f), 0.09f, Surface.Plate, 8f) };
            const float Period = Span / 5f;
            await Slices.Breath;
            Length[] yard = Loft("Yard", Period, 10, r =>
            {
                float rut = r % 5 == 0 ? 0.7f : 0f;
                return new[] { new Vector2(-110f, -20f), new Vector2(-52f, -23f), new Vector2(-38f, -24.4f), new Vector2(-19f, -24.4f + rut), new Vector2(-17.6f, -23f), new Vector2(-13f, -23f), new Vector2(-11.6f, -25f), new Vector2(11.6f, -25f), new Vector2(13f, -23f), new Vector2(17.6f, -23f), new Vector2(19f, -24.4f + rut), new Vector2(38f, -24.4f), new Vector2(52f, -23f), new Vector2(110f, -20f) };
            }, new[] { ground, worn, iron }, (r, e) => e == 4 || e == 8 ? 1 : e == 6 ? 2 : 0, 1f);
            await Slices.Breath;
            foreach (Length l in yard) Smooth(l.Mesh);
            Transform rails = Node("Yard Rails", Vector3.zero);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) { for (int k = -1; k <= 1; k += 2) Block(rails, pale, new Vector3(s * 15.3f + k * 1.3f, -22.7f, Period * 0.5f), new Vector3(0.4f, 0.6f, Period)); for (int k = 0; k < 8; k++) Block(rails, iron, new Vector3(s * 15.3f, -22.9f, (k + 0.5f) * Period / 8f), new Vector3(4f, 0.3f, 1f)); }
            await Slices.Breath;
            for (int k = 0; k < 4; k++) Block(rails, lamp, new Vector3(0f, -24.9f, (k + 0.5f) * Period / 4f), new Vector3(0.7f, 0.14f, 4f));
            await Slices.Breath;
            Strew(rails, Period);

            // Ships stood on their sterns, each in the arms of a gantry, a clamp at her waist and one under her bow.
            var berths = new Transform[4];
            for (int n = 0; n < 4; n++)
            {
                await Slices.Breath;
                int kind = n;
                Transform t = Model("Berth", of =>
                {
                    for (int e = -1; e <= 1; e += 2) Lattice(of(iron), new Vector3(8.6f, -25f, e * 7.4f), new Vector3(8.6f, 24f, e * 7.4f), 2.2f, 0.4f, 11);
                    foreach (float y in new[] { -8f, 7f, 22f }) { Slab(of(yellow), new Vector3(8.6f, y, 0f), new Vector3(3f, 1.8f, 17f), 0.5f); for (int e = -1; e <= 1; e += 2) { Slab(of(yellow), new Vector3(4.6f, y, e * 6.1f), new Vector3(8f, 1.5f, 1.5f), 0.4f); of(iron).Beam(new Vector3(8f, y + 4f, e * 7f), new Vector3(1.4f, y + 0.7f, e * 6.1f), 0.36f); } }
                    Slab(of(worn), new Vector3(4f, -22.6f, 0f), new Vector3(12f, 3.4f, 12f), 1f); for (int e = -1; e <= 1; e += 2) of(white).Box(new Vector3(7f, 24.8f, e * 7.4f), new Vector3(2f, 0.7f, 1.4f));
                    of(lamp).Box(new Vector3(7f, 8.4f, -8.6f), new Vector3(0.6f, 0.6f, 0.3f)).Box(new Vector3(7f, -6.6f, -8.6f), new Vector3(0.6f, 0.6f, 0.3f));
                });
                Transform ship = Taken(kind, hulls[kind], iron, pale, kind % 2 == 0 ? riding : white, kind == 3);
                ship.SetParent(t, false);
                // Bow up, her deck to the lane.
                ship.localPosition = new Vector3(3.6f, kind == 3 ? -3f : -1.5f, 0f);
                ship.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.left);
                ship.localScale = Vector3.one * 1.02f;
                Weld(t);
                berths[n] = t;
            }
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Beside(Pick(berths, i), i % 2 == 0 ? 1f : -1f, 0f, 17.4f + 2f * (i % 3), (i * 0.5f + 0.25f) * Span / 8f);
            await Slices.Breath;
            for (int i = 16; i < 30; i++) Beside(Pick(berths, i), i % 2 == 0 ? 1f : -1f, 5f, 44f + 7f * Hash(i, 6200), (i * 0.5f + 0.1f) * Span / 7f, 1.25f);

            // The travelling crane, its legs on the rails, going up and down the lines all day.
            Transform[] crane =
            {
                Model("Travelling Crane", of =>
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int e = -1; e <= 1; e += 2) { Lattice(of(yellow), new Vector3(s * 16.4f, -21f, e * 5f), new Vector3(s * 16.8f, 27f, e * 1.8f), 1.5f, 0.32f, 11); Slab(of(iron), new Vector3(s * 16.2f, -21.6f, e * 5f), new Vector3(2.4f, 2f, 4f), 0.5f); }
                        Slab(of(iron), new Vector3(s * 16.2f, -19f, 0f), new Vector3(1.4f, 1.2f, 12f), 0.3f); Lattice(of(yellow), new Vector3(s * 17f, 28.4f, -1f), new Vector3(s * 52f, 28.4f, -1f), 2.4f, 0.4f, 9);
                    }
                    Lattice(of(yellow), new Vector3(-17f, 28.4f, -1f), new Vector3(17f, 28.4f, -1f), 2.4f, 0.4f, 9);
                    Slab(of(pale), new Vector3(9f, 25.6f, -1f), new Vector3(5f, 3.4f, 4.4f), 0.9f); of(white).Box(new Vector3(9f, 25.4f, -3.3f), new Vector3(3.4f, 1.2f, 0.2f)); of(lamp).Box(new Vector3(0f, 26.6f, -2.6f), new Vector3(12f, 0.4f, 0.2f));
                    of(iron).Beam(new Vector3(-27f, 27f, -1f), new Vector3(-27f, 12f, -1f), 0.2f).Beam(new Vector3(-30f, 27f, -1f), new Vector3(-30f, 12f, -1f), 0.2f); Slab(of(iron), new Vector3(-28.5f, 11f, -1f), new Vector3(5.4f, 2f, 3f), 0.6f);
                    of(pale).Lathe(new[] { new Vector2(0.8f, 9.6f), new Vector2(2f, 8.4f), new Vector2(2.2f, 6f), new Vector2(3.2f, 2.6f) }, 14, new Vector3(-28.5f, 0f, -1f), Quaternion.identity);
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 2; i++) Astride(Pick(crane, i), (i + 0.3f) * Span / 2f).Mul = i == 0 ? 1.06f : 0.94f;
            Specks(60, Shine(t => Color.Lerp(t.Fog, Color.white, 0.35f)), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 30f, 1f, 6210);
        }

        /// <summary>The landmark of the Lines: more of them, to the horizon, and one going up on the great crane.</summary>
        Transform County()
        {
            Transform end = Node("The County", Vector3.zero);
            Material[] near = Tones(6, t => t.Background * 0.85f, t => Color.Lerp(t.Fog, t.Rock, 0.75f)), far = Tones(4, t => Color.Lerp(t.Background, t.Fog, 0.45f), t => t.Fog * 1.16f);
            Material lamp = Distant(t => Lime * 0.95f), red = Distant(t => new Color(1f, 0.35f, 0.2f));
            void Upright(Sculpt s, Vector3 foot, float tall, float w, int seed)
            {
                s.Tube(new[] { foot, foot + Vector3.up * tall * 0.12f, foot + Vector3.up * tall * 0.62f, foot + Vector3.up * tall * 0.86f, foot + Vector3.up * tall }, new[] { w * 0.7f, w, w * 0.94f, w * 0.56f, 0f }, 7);
                Slab(s, foot + new Vector3(w * 0.5f, tall * (0.3f + 0.3f * Hash(seed, 6221)), -w * 0.7f), new Vector3(w * 0.9f, tall * 0.2f, w * 0.7f), w * 0.2f);
                for (int e = -1; e <= 1; e += 2) s.Beam(foot + new Vector3(e * w * 1.5f, 0f, 0f), foot + new Vector3(e * w * 1.5f, tall * 0.8f, 0f), w * 0.2f);
                for (int k = 1; k < 4; k++) s.Beam(foot + new Vector3(-w * 1.6f, tall * 0.2f * k, 0f), foot + new Vector3(w * 1.6f, tall * 0.2f * k, 0f), w * 0.2f);
            }
            Shape(end, "far lines", far, s => { for (int i = 0; i < 34; i++) { float x = (i - 16.5f) * 6.2f; Upright(s, new Vector3(x, -21f + 0.0012f * x * x, 20f), 13f + 5f * Hash(i, 6222), 1.2f, i); } });
            Shape(end, "near lines", near, s =>
            {
                for (int i = 0; i < 17; i++) { float x = (i - 8f) * 13f + 3f * Hash(i, 6223); Upright(s, new Vector3(x, -25f + 0.0014f * x * x, 6f), 24f + 9f * Hash(i, 6224), 2.6f, i + 40); }
                for (int i = 0; i < 15; i++) s.Lump(new Vector3((i - 7f) * 15f, -33f, 8f), new Vector3(12f, 9f, 8f), Quaternion.identity, 0.1f);
                // The great crane.
                for (int e = -1; e <= 1; e += 2) { Lattice(s, new Vector3(e * 34f, -26f, 0f), new Vector3(e * 27f, 47f, 0f), 4f, 0.8f, 11); Slab(s, new Vector3(e * 27f, 48f, 0f), new Vector3(8f, 6f, 6f), 1.4f); }
                Lattice(s, new Vector3(-54f, 52f, 0f), new Vector3(54f, 52f, 0f), 5f, 0.9f, 20); Slab(s, new Vector3(4f, 48f, 0f), new Vector3(9f, 4f, 6f), 1f);
            });
            slung = Node("Slung Ship", new Vector3(4f, 47f, -2f));
            slung.SetParent(end, false);
            Shape(slung, "slung ship", near, s =>
            {
                for (int e = -1; e <= 1; e += 2) s.Beam(Vector3.zero, new Vector3(e * 11f, -21f, 0f), 0.4f);
                s.Tube(new[] { new Vector3(-20f, -25f, 0f), new Vector3(-16f, -25f, 0f), new Vector3(8f, -25f, 0f), new Vector3(17f, -24f, 0f), new Vector3(23f, -22.6f, 0f) }, new[] { 3f, 4.4f, 4.4f, 2.8f, 0f }, 9, 0.9f); Slab(s, new Vector3(-9f, -19.6f, 0f), new Vector3(9f, 5f, 4f), 1.2f); s.Beam(new Vector3(-9f, -17f, 0f), new Vector3(-10f, -11f, 0f), 0.5f);
            });
            Dressed(end, "County Lights", of => { for (int i = 0; i < 17; i++) { float x = (i - 8f) * 13f + 3f * Hash(i, 6223); of(i % 4 == 1 ? red : lamp).Box(new Vector3(x + 3.9f, -4f + 6f * Hash(i, 6225), 4f), new Vector3(0.8f, 0.8f, 0.4f)); } for (int e = -1; e <= 1; e += 2) of(red).Box(new Vector3(e * 27f, 52.6f, -3f), new Vector3(1.4f, 1.4f, 0.4f)); });
            return end;
        }

        // ---------------------------------------------------------------- the Breaking Hall

        async void OpenStern()
        {
            Material[] mats = { Solid(t => t.Rock * 0.22f, 0.06f, Surface.Plate, 5f), Solid(t => t.Rock * 0.4f, 0.08f, Surface.Plate, 7f), Solid(t => new Color(0.42f, 0.29f, 0.21f), 0.09f, Surface.Plate, 9f), Solid(t => t.Rock * 0.7f, 0.09f, Surface.Plate, 8f) };
            Material hot = Shine(t => Hot * 1.3f), lamp = Shine(t => new Color(1f, 0.86f, 0.6f) * 1.3f);
            Transform g = Node("Open Stern", Vector3.zero);
            // What her stern plate was cut away from: the cut is not a clean one, and the edge of it is still hot in places.
            Mass(g, mats, (a, u) => Torn(a, 14.6f + 2.4f * Mathf.Abs(u - 0.3f), 2.2f, 6230), -5f, 6f, 40f, 34f, 34f, 0f, (a, r, face) => face == 0 ? 0 : (int)(Hash((int)(Mathf.Repeat(a, Tunnel.TwoPi) * 5f), (int)(r * 0.22f) + 6231) * 1.99f) + 1, 72);
            Dressed(g, "Stern Works", of =>
            {
                for (int i = 0; i < 44; i++) if (Hash(i / 3, 6232) > 0.45f) { float a = i * Tunnel.TwoPi / 44f, b = (i + 1f) * Tunnel.TwoPi / 44f; of(hot).Beam(Around(a, Torn(a, 15.3f, 2.2f, 6230) + 0.4f, -5.2f), Around(b, Torn(b, 15.3f, 2.2f, 6230) + 0.4f, -5.2f), 0.26f); }
                // Four dead engines round the hole, each a cave of its own, and her rudder posts.
                for (int e = 0; e < 4; e++)
                {
                    Vector3 c = Around(Mathf.PI * (0.25f + 0.5f * e), 33f, -5f);
                    of(mats[3]).Lathe(new[] { new Vector2(6.4f, 0f), new Vector2(7f, 4f), new Vector2(8.6f, 9f), new Vector2(8f, 9.2f), new Vector2(6f, 4.4f), new Vector2(5f, 1f), new Vector2(0f, 0.6f) }, 20, c, Quaternion.Euler(-90f, 0f, 0f)); of(mats[0]).Lathe(new[] { new Vector2(2.4f, 0.4f), new Vector2(1.6f, 4f), new Vector2(0f, 5f) }, 12, c, Quaternion.Euler(-90f, 0f, 0f));
                }
                for (int s = -1; s <= 1; s += 2) { Slab(of(mats[2]), new Vector3(s * 41f, 0f, -4f), new Vector3(4f, 74f, 14f), 1.4f); Lattice(of(mats[0]), new Vector3(s * 23.6f, -34f, -9f), new Vector3(s * 23.6f, 34f, -9f), 2.6f, 0.4f, 14); for (int k = 0; k < 4; k++) of(lamp).Box(new Vector3(s * 23.6f, -21f + 14f * k, -10.6f), new Vector3(1.8f, 0.9f, 0.3f)); }
            });
            await Slices.Breath;
            Portal(g);
        }

        async void Breaking()
        {
            Material plate = Solid(t => new Color(0.42f, 0.29f, 0.21f), 0.1f, Surface.Plate, 7f), inner = Solid(t => t.Rock * 0.46f, 0.09f, Surface.Plate, 6f), bone = Solid(t => t.Rock * 0.72f, 0.1f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.24f, 0.07f, Surface.Plate, 5f), shed = Solid(t => t.Rock * 0.32f, 0.08f, Surface.Plate, 14f), yellow = Solid(t => new Color(0.58f, 0.43f, 0.13f), 0.1f, Surface.Plate, 4f);
            Material hot = Shine(t => Hot * 1.35f), lamp = Shine(t => new Color(1f, 0.86f, 0.6f) * 1.25f), core = Shine(t => Torch * 2f);
            const int Bays = 12;
            const float Bay = Span / Bays;
            // The shed about her: battered walls with tall lights, seen where the plate has gone.
            Sides("Shed", Bay * 2f, 8, r => new[] { new Vector2(0f, -34f), new Vector2(38f, -34f), new Vector2(42f, -30f), new Vector2(r % 4 == 0 ? 41f : 44f, 26f), new Vector2(26f, 38f), new Vector2(0f, 41f) }, new[] { shed, dark, lamp }, (r, e) => e == 2 && r % 8 == 2 ? 2 : e == 0 ? 1 : 0);

            // A bay of the hull: her frame, the stringers from it to the next, the decks' stubs, and what plate she has left.
            var ribs = new Transform[4];
            for (int n = 0; n < ribs.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                ribs[n] = Model("Ribs", of =>
                {
                    const int around = 20;
                    // Fuller below than above, with a flat of floor and a keel under it.
                    Vector3 On(int i, float grow, float z) { float a = (i + 0.5f) * Tunnel.TwoPi / around, s = Mathf.Sin(a); return new Vector3(Mathf.Cos(a) * (19.4f + 1.4f * Mathf.Max(0f, -s) + grow), s * (s < 0f ? 18.4f : 20f) + s * grow, z); }
                    for (int i = 0; i < around; i++)
                    {
                        bool gone = Hash(i / 3 + kind * 7, 6240) > 0.86f;
                        if (!gone) { of(bone).Beam(On(i, 0f, 0f), On(i + 1, 0f, 0f), 0.9f); of(dark).Beam(On(i, 1.7f, 0f), On(i + 1, 1.7f, 0f), 0.7f); of(bone).Beam(On(i, 0f, 0f), On(i, 1.7f, 0f), 0.5f); }
                        if (i % 2 == 0) of(inner).Beam(On(i, 1f, -Bay * 0.5f), On(i, 1f, Bay * 0.5f), 0.6f);
                        // The plate goes in strakes; where it is being cut, the edge glows.
                        float h = Hash(i / 2 + kind * 13, 6241);
                        if (h > 0.46f)
                        {
                            float cut = h > 0.9f ? 0.1f : 0.5f;
                            Vector3 a = On(i, 2.4f, -Bay * 0.5f), b = On(i + 1, 2.4f, -Bay * 0.5f), c = On(i + 1, 2.4f, Bay * cut), d = On(i, 2.4f, Bay * cut);
                            of(i % 4 < 2 ? plate : inner).Sheet(a, b, c, d);
                            if (cut < 0.5f) of(hot).Beam(d, c, 0.3f);
                        }
                    }
                    Slab(of(dark), new Vector3(0f, -22f, 0f), new Vector3(3.6f, 5f, Bay + 0.1f), 0.8f);
                    for (int s = -1; s <= 1; s += 2)
                        for (int k = 0; k < 2; k++)
                        {
                            // Deck stubs, with her pipes torn off short on them.
                            float y = -6.4f + 13f * k, wide = 1.6f + 1.4f * Hash(k + 2 * kind, 6242 + s), x = s * (20.6f - wide * 0.5f);
                            if (Hash(k + 2 * kind, 6244 + s) > 0.8f) continue;
                            Slab(of(inner), new Vector3(x, y, 0f), new Vector3(wide, 0.7f, Bay * 0.9f), 0.2f); of(bone).Tube(new[] { new Vector3(s * 19.2f, y + 1.4f, -Bay * 0.45f), new Vector3(s * 19.2f, y + 1.4f, Bay * (0.1f + 0.3f * Hash(k, kind + 6246))) }, new[] { 0.4f, 0.4f }, 7);
                        }
                    if (kind == 1 || kind == 3)
                    {
                        // A stage slung in her for the cutters: planks, rails, bottles.
                        float s = kind == 1 ? 1f : -1f;
                        Slab(of(yellow), new Vector3(s * 17.6f, -11.2f, 2f), new Vector3(3.4f, 0.5f, 11f), 0.15f); for (int k = 0; k < 4; k++) of(yellow).Beam(new Vector3(s * 16.2f, -11f, -3f + 3.4f * k), new Vector3(s * 16.2f, -8.6f, -3f + 3.4f * k), 0.16f); of(yellow).Beam(new Vector3(s * 16.2f, -8.6f, -3f), new Vector3(s * 16.2f, -8.6f, 7.2f), 0.18f);
                        for (int k = 0; k < 3; k++) of(k == 1 ? hot : inner).Tube(new[] { new Vector3(s * 18.4f, -11.1f, 4f + 0.9f * k), new Vector3(s * 18.4f, k == 1 ? -10.4f : -8.4f, 4f + 0.9f * k) }, new[] { 0.36f, 0.36f }, 7);
                    }
                });
            }
            for (int i = 0; i < Bays; i++)
            {
                await Slices.Breath;
                Item it = Astride(Pick(ribs, i), (i + 0.5f) * Bay);
                if (i % 4 == 1 && i > 2) it.T.localScale = new Vector3(-1f, 1f, 1f);
                if (i % 2 != 0) continue;
                float a = (0.18f + 0.41f * i) * Mathf.PI;
                Transform w = Joint(it.T, new Vector3(Mathf.Cos(a) * 20.4f, Mathf.Sin(a) * 19.4f, -0.8f));
                MeshKit.Child(w, "Torch", MeshKit.Octa(0.34f, 0.34f, 0.34f), core, Vector3.zero, Vector3.zero);
                torches.Add(new Work { Glow = Lit(w, new Vector3(0f, 0f, -0.8f), 9f, 9f, Color.white, 1f), Seed = i * 0.37f });
            }
            // Slabs of her going out on chains, over the lane's shoulder.
            Transform[] cut =
            {
                Model("Cut Plate", of =>
                {
                    for (int k = 0; k < 4; k++) of(k % 2 == 0 ? plate : inner).Sheet(new Vector3(3f + 0.4f * k, -4f + 2.3f * k, -4f), new Vector3(3.4f + 0.4f * k, -1.7f + 2.3f * k, -4.4f), new Vector3(3.4f + 0.4f * k, -1.7f + 2.3f * k, 4f), new Vector3(3f + 0.4f * k, -4f + 2.3f * k, 3.4f));
                    for (int k = -1; k <= 1; k++) of(bone).Beam(new Vector3(2.7f, -4f, k * 2.8f), new Vector3(4.3f, 5.2f, k * 2.8f), 0.5f); for (int e = -1; e <= 1; e += 2) of(dark).Beam(new Vector3(4.4f, 5.4f, e * 2.8f), new Vector3(4.4f, 16f, 0f), 0.2f); of(hot).Beam(new Vector3(3f, -4.1f, -4f), new Vector3(3f, -4.1f, 3.4f), 0.24f);
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 4; i++) { Item it = Beside(Pick(cut, i), i % 2 == 0 ? 1f : -1f, 29f, 25f, (i + 0.6f) * Span / 4f); it.Mul = 1.08f; }
            Specks(110, Shine(t => new Color(1f, 0.66f, 0.3f) * 1.5f), new Vector3(0.05f, 0.05f, 0.3f), new Vector3(30f, 20f, 0f), 19f, 1.1f, 6250);
        }

        /// <summary>The landmark of the Breaking Hall: the furnace mouth she is fed to, the shears standing open before it.</summary>
        Transform Furnace()
        {
            Transform end = Node("The Furnace", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Rock, Hot, 0.25f) * 0.7f);
            Material[] fire = { Distant(t => new Color(0.4f, 0.1f, 0.03f)), Distant(t => new Color(0.7f, 0.22f, 0.06f)), Distant(t => new Color(0.95f, 0.45f, 0.13f)), Distant(t => new Color(1.1f, 0.78f, 0.4f)) };
            Dressed(end, "Fire", of =>
            {
                for (int k = 0; k < 4; k++)
                {
                    // Heaped at the foot, ragged along the top.
                    float w = 26f - 5f * k, top = 15f - 8f * k;
                    for (int i = 0; i < 12; i++) { float x0 = Mathf.Lerp(-w, w, i / 12f), x1 = Mathf.Lerp(-w, w, (i + 1f) / 12f), y0 = top - 0.02f * x0 * x0 + 4f * Hash(i, 6260 + k), y1 = top - 0.02f * x1 * x1 + 4f * Hash(i + 1, 6260 + k); of(fire[k]).Face(new Vector3(x0, -26f, 12f - k), new Vector3(x1, -26f, 12f - k), new Vector3(x1, y1, 12f - k), new Vector3(x0, y0, 12f - k), Vector3.back); }
                }
            });
            Shape(end, "furnace mouth", tones, s =>
            {
                for (int i = 0; i < 13; i++) { float a = Mathf.Lerp(-0.42f, Mathf.PI + 0.42f, i / 12f); Slab(s, new Vector3(Mathf.Cos(a) * 32f, Mathf.Sin(a) * 27f - 2f, 6f), new Vector3(12f, 9.6f, 10f), 1.8f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 3; k++) { Slab(s, new Vector3(e * (46f + 12f * k), 0f, 8f), new Vector3(10f, 110f, 8f), 1.6f); s.Tube(new[] { new Vector3(e * (41f + 12f * k), -40f, 2f), new Vector3(e * (41f + 12f * k), 52f, 2f) }, new[] { 1.6f, 1.6f }, 9); }
                Slab(s, new Vector3(0f, 41f, 7f), new Vector3(86f, 22f, 10f), 2f); Slab(s, new Vector3(0f, -36f, 4f), new Vector3(100f, 22f, 12f), 2f);
                // The shears: two blades on one pin, notched with use.
                for (int e = -1; e <= 1; e += 2)
                {
                    Quaternion q = Quaternion.Euler(0f, 0f, e * 24f);
                    Vector3 P(float x, float y) => new Vector3(0f, -23f, -2f + e) + q * new Vector3(x * e, y, 0f);
                    for (int k = 0; k < 6; k++) { float y0 = 4f + 6.6f * k, y1 = y0 + 6.6f, n = 0.7f * Hash(k, 6264 + e); s.Face(P(-1f + n, y0), P(6.4f - 0.7f * k, y0), P(5.7f - 0.7f * k, y1), P(-1f, y1), Vector3.back); }
                    Slab(s, P(3f, -4f), new Vector3(9f, 18f, 3f), 1.4f, q);
                }
                s.Tube(new[] { new Vector3(0f, -21f, -4f), new Vector3(0f, -21f, -6f) }, new[] { 4f, 4f }, 16);
            }, 0.12f);
            furnace = Lit(end, new Vector3(0f, -9f, 0f), 84f, 66f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- the Tally

        async void BalingPress()
        {
            Material[] mats = { Solid(t => t.Rock * 0.24f, 0.06f, Surface.Plate, 5f), Solid(t => t.Rock * 0.46f, 0.08f, Surface.Plate, 9f), Solid(t => t.Rock * 0.72f, 0.09f, Surface.Plate, 10f), Solid(t => new Color(0.5f, 0.42f, 0.13f), 0.1f, Surface.Hazard, 3.2f) };
            Material lamp = Shine(t => Lime * 1.5f);
            Transform g = Node("Baling Press", Vector3.zero);
            Mass(g, mats, (a, u) => Square(a, 15.6f, 17f, 5f), -7f, 8f, 84f, 66f, 58f, 0f, (a, r, face) => face == 0 ? 0 : r < 20f ? 3 : r < 33f ? 2 : 1, 72);
            Dressed(g, "Press Works", of =>
            {
                // The platen, up; the four columns it comes down; the rams that push it.
                Slab(of(mats[2]), new Vector3(0f, 25f, -10f), new Vector3(33f, 9f, 7f), 1.6f); for (int i = 0; i < 7; i++) Slab(of(mats[0]), new Vector3((i - 3f) * 4.5f, 19.9f, -10f), new Vector3(3f, 2f, 6f), 0.8f);
                Slab(of(mats[1]), new Vector3(0f, 47f, -10f), new Vector3(64f, 12f, 9f), 2.4f);
                for (int i = -1; i <= 1; i++) of(mats[0]).Tube(new[] { new Vector3(i * 10f, 29f, -10f), new Vector3(i * 10f, 42f, -10f) }, new[] { 2.4f, 2.4f }, 14);
                for (int s = -1; s <= 1; s += 2)
                {
                    of(mats[2]).Tube(new[] { new Vector3(s * 23.4f, -40f, -10f), new Vector3(s * 23.4f, 44f, -10f) }, new[] { 2.7f, 2.7f }, 16);
                    for (int k = 0; k < 6; k++) of(mats[0]).Tube(new[] { new Vector3(s * 23.4f, -28f + 13f * k, -10f), new Vector3(s * 23.4f, -25.6f + 13f * k, -10f) }, new[] { 3.7f, 3.7f }, 8);
                    Slab(of(mats[1]), new Vector3(s * 23.4f, -22f, -10f), new Vector3(12f, 9f, 9f), 2f); of(lamp).Box(new Vector3(s * 18f, 25f, -13.7f), new Vector3(1.4f, 4f, 0.3f));
                }
                of(lamp).Box(new Vector3(0f, 25f, -13.7f), new Vector3(20f, 0.7f, 0.3f));
            });
            await Slices.Breath;
            Portal(g);
        }

        async void Tally()
        {
            Material iron = Solid(t => t.Rock * 0.32f, 0.07f, Surface.Plate, 5f), pale = Solid(t => t.Rock * 0.86f, 0.1f, Surface.Plate, 6f), mid = Solid(t => t.Rock * 0.56f, 0.09f, Surface.Plate, 7f), hollow = Solid(t => t.Background * 0.5f, 0.02f), floor = Solid(t => t.Rock * 0.36f, 0.08f, Surface.Sand, 14f), copper = Solid(t => new Color(0.36f, 0.42f, 0.34f), 0.09f, Surface.Plate, 5f);
            Material[] bale = { Solid(t => new Color(0.4f, 0.27f, 0.21f), 0.08f, Surface.Plate, 2.2f), Solid(t => new Color(0.42f, 0.45f, 0.45f), 0.08f, Surface.Plate, 2.2f), Solid(t => new Color(0.24f, 0.33f, 0.38f), 0.08f, Surface.Plate, 2.2f) };
            Material lamp = Shine(t => Lime * 1.4f), white = Shine(t => new Color(0.9f, 0.97f, 1f) * 1.2f);
            const float Period = Span / 4f;
            await Slices.Breath;
            Length[] bed = Loft("Tally Floor", Period, 14, r =>
            {
                var p = new Vector2[17];
                for (int i = 0; i < 17; i++) { float x = (i - 8f) * 7.5f; p[i] = new Vector2(x, -24.4f + 0.006f * x * x + 0.9f * Mathf.Sin(r * Tunnel.TwoPi / 14f * 2f + i * 1.3f) * (Mathf.Abs(x) > 10f ? 1f : 0.3f)); }
                return p;
            }, new[] { floor }, (r, e) => 0, 1f);
            await Slices.Breath;
            foreach (Length l in bed) Smooth(l.Mesh);

            // A bale: a ship's worth of plate pressed square, every face of it crumpled its own way, strapped twice.
            void Bale(Func<Material, Sculpt> of, Vector3 c, Vector3 size, int salt)
            {
                const int cells = 3;
                Quaternion q = Quaternion.Euler(4f * (Hash(salt, 1) - 0.5f), 9f * (Hash(salt, 2) - 0.5f), 4f * (Hash(salt, 3) - 0.5f));
                Sculpt s = of(bale[(int)(Hash(salt, 4) * 2.99f)]);
                Vector3 P(int face, int i, int k)
                {
                    float u = i * 2f / cells - 1f, v = k * 2f / cells - 1f;
                    Vector3 p = face == 0 ? new Vector3(-1f, u, v) : face == 1 ? new Vector3(u, 1f, v) : new Vector3(u, v, -1f);
                    // The same corner has to come to the same place from every face it is in.
                    int key = Mathf.RoundToInt((p.x + 1f) * 10f) * 47 + Mathf.RoundToInt((p.y + 1f) * 10f) * 13 + Mathf.RoundToInt((p.z + 1f) * 10f);
                    p += new Vector3(Hash(key, salt + 5) - 0.5f, Hash(key, salt + 6) - 0.5f, Hash(key, salt + 7) - 0.5f) * 0.3f;
                    return c + q * Vector3.Scale(p, size * 0.5f);
                }
                for (int face = 0; face < 3; face++) for (int i = 0; i < cells; i++) for (int k = 0; k < cells; k++) s.Face(P(face, i, k), P(face, i + 1, k), P(face, i + 1, k + 1), P(face, i, k + 1), q * (face == 0 ? Vector3.left : face == 1 ? Vector3.up : Vector3.back));
                for (int e = -1; e <= 1; e += 2) of(iron).Box(c + q * new Vector3(-size.x * 0.56f, 0f, e * size.z * 0.24f), new Vector3(0.12f, size.y * 1.02f, 0.4f), q);
            }
            void Bell(Func<Material, Sculpt> of, Vector3 c, float r, Material m)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(8f * (Hash((int)(c.y * 7f + c.z * 3f), 6270) - 0.5f), 0f, 0f);
                of(m).Lathe(new[] { new Vector2(0.42f * r, -1.4f * r), new Vector2(0.5f * r, -0.7f * r), new Vector2(0.8f * r, 0.2f * r), new Vector2(r, 0.9f * r), new Vector2(0.9f * r, 0.94f * r), new Vector2(0.66f * r, 0.1f * r), new Vector2(0.3f * r, -0.6f * r) }, 14, c, q); of(hollow).Lathe(new[] { new Vector2(0.5f * r, -0.3f * r), new Vector2(0f, -0.4f * r) }, 12, c, q);
            }
            // Four faces of the gorge: bales, engine bells mouth out, gun barrels end on, and a slip where a stack has come down.
            var cliffs = new Transform[4];
            for (int n = 0; n < cliffs.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                cliffs[n] = Model("Stacks", of =>
                {
                    if (kind == 0 || kind == 3)
                    {
                        for (int row = 0; row < 7; row++)
                            for (int i = 0; i < 4; i++)
                            {
                                if (row > (kind == 3 ? 2 : 4) + (int)(2.4f * Hash(i, 6271 + kind))) continue;
                                Bale(of, new Vector3(5.4f + 1.5f * row + 1.4f * Hash(i + 4 * row, 6272), -21f + 7.4f * row, (i - 1.5f + 0.3f * (row % 2)) * 6.9f), new Vector3(8f, 7.2f, 6.6f), 6280 + i + 9 * row + 80 * kind);
                            }
                        if (kind == 3) for (int i = 0; i < 9; i++) Bale(of, new Vector3(2f + 9f * Hash(i, 6273), -23f + 10f * Hash(i, 6274) * Hash(i, 6276), (i - 4f) * 3f), new Vector3(4.4f, 3.6f, 4f), 6400 + 9 * i);
                    }
                    else if (kind == 1)
                    {
                        for (int row = 0; row < 6; row++)
                            for (int i = 0; i < 4 - row % 2; i++) Bell(of, new Vector3(5f + 1.1f * row, -20.4f + 7f * row, (i - 1.5f + 0.5f * (row % 2)) * 7f), 3.3f, row % 3 == 1 ? copper : i % 2 == 0 ? mid : pale);
                        for (int e = -1; e <= 1; e += 2) Slab(of(iron), new Vector3(9.4f, -4f, e * 14.6f), new Vector3(8f, 42f, 1f), 0.3f);
                    }
                    else
                    {
                        // Barrels, laid like logs, with their muzzles to the lane.
                        for (int row = 0; row < 11; row++)
                            for (int i = 0; i < 8 - row % 2; i++)
                            {
                                float h = Hash(i + 9 * row, 6275), r = 1.45f, y = -22.6f + 3.7f * row, z = (i - 3.5f + 0.5f * (row % 2)) * 3.3f, x = 1.4f + 0.7f * row + 2.4f * h;
                                of(h > 0.6f ? mid : iron).Tube(new[] { new Vector3(13f, y, z), new Vector3(x + 1.6f, y, z), new Vector3(x + 1.5f, y, z), new Vector3(x, y, z) }, new[] { r, r * 0.92f, r * 1.12f, r * 1.12f }, 9); of(hollow).Tube(new[] { new Vector3(x - 0.02f, y, z), new Vector3(x - 0.08f, y, z) }, new[] { r * 0.62f, r * 0.62f }, 9);
                            }
                        for (int e = -1; e <= 1; e += 2) Slab(of(iron), new Vector3(8f, -4f, e * 14f), new Vector3(9f, 42f, 1f), 0.3f);
                    }
                    // The tally board that says what it is and how much, and its lamp.
                    of(iron).Beam(new Vector3(0.6f, -25f, -12.86f), new Vector3(0.6f, -9f, -12.86f), 0.5f); Slab(of(pale), new Vector3(0.8f, -8f, -13f), new Vector3(3f, 4f, 0.5f), 0.14f); for (int k = 0; k < 4; k++) of(hollow).Box(new Vector3(0.6f - 0.3f * Hash(k, kind), -6.8f - 0.8f * k, -13.38f), new Vector3(1.8f - 0.6f * Hash(k, kind + 3), 0.3f, 0.1f)); of(lamp).Box(new Vector3(0.8f, -5.6f, -13.3f), new Vector3(2f, 0.3f, 0.5f));
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Beside(Pick(cliffs, i), i % 2 == 0 ? 1f : -1f, 0f, 18.6f + 2.6f * Hash(i, 6500), (i / 2 + (i % 2 == 0 ? 0.25f : 0.62f)) * Span / 7f);
            await Slices.Breath;
            for (int i = 14; i < 22; i++) Beside(Pick(cliffs, i), i % 2 == 0 ? 1f : -1f, 15f, 40f, (i / 2 + 0.4f * (i % 2)) * Span / 4f, 1.3f);

            // A cableway over it, carrying more.
            Transform[] tower =
            {
                Model("Cableway", of =>
                {
                    for (int s = -1; s <= 1; s += 2) { Lattice(of(iron), new Vector3(s * 31f, -26f, 0f), new Vector3(s * 25f, 31f, 0f), 2.6f, 0.44f, 11); Slab(of(mid), new Vector3(s * 25f, 32f, 0f), new Vector3(5f, 3f, 5f), 0.8f); of(white).Box(new Vector3(s * 25f, 30f, -2.8f), new Vector3(2.4f, 0.9f, 0.3f)); }
                    Lattice(of(iron), new Vector3(-25f, 32f, 0f), new Vector3(25f, 32f, 0f), 2.2f, 0.36f, 11);
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 4; i++) { Item it = Astride(Pick(tower, i), (i + 0.5f) * Period); Lit(it.T, new Vector3(25f, 30f, -4f), 12f, 12f, new Color(0.85f, 0.95f, 1f), 0.5f); Lit(it.T, new Vector3(-25f, 30f, -4f), 12f, 12f, new Color(0.85f, 0.95f, 1f), 0.5f); }
            Transform cables = Node("Cables", Vector3.zero);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) { var c = new Sculpt(); Slung(c, new Vector3(s * 14f, 30.6f, 0f), new Vector3(s * 14f, 30.6f, Period), 2.4f, 0.16f, 8); MeshKit.Child(cables, "Cable", c.Done("cableway"), iron, new Vector3(0f, 0f, Period * 0.5f), Vector3.zero); MeshKit.Child(cables, "Cable", c.Done("cableway"), iron, new Vector3(0f, 0f, -Period * 0.5f), Vector3.zero); }
            await Slices.Breath;
            Strew(cables, Period);
            Transform[] skip =
            {
                Model("Skip", of => { of(iron).Beam(new Vector3(0f, 3.6f, -2f), new Vector3(0f, 9f, 0f), 0.26f).Beam(new Vector3(0f, 3.6f, 2f), new Vector3(0f, 9f, 0f), 0.26f); Slab(of(mid), new Vector3(0f, 2f, 0f), new Vector3(3.6f, 3.6f, 5.4f), 0.9f); Bale(of, new Vector3(0f, 4.2f, 0f), new Vector3(2.8f, 2f, 4f), 6600); of(lamp).Box(new Vector3(0f, 2f, -2.8f), new Vector3(1.4f, 0.4f, 0.2f)); })
            };
            await Slices.Breath;
            for (int i = 0; i < 6; i++) { Item it = Aim(Stream(Pick(skip, i), new Vector3(i % 2 == 0 ? 14f : -14f, 20.6f, Back + (i + 0.4f) * Span / 6f))); it.Mul = i % 2 == 0 ? 1.2f : 0.8f; }
            Specks(120, Shine(t => Color.Lerp(t.Fog, Color.white, 0.4f)), new Vector3(0.03f, 0.34f, 0.03f), Vector3.zero, 26f, 1.05f, 6510);
        }

        /// <summary>The landmark of the Tally: the assay tower, thin as a blade, sweeping its light over the heaps.</summary>
        Transform Assay()
        {
            Transform end = Node("The Assay Tower", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Fog, t.Rock, 0.8f) * 1.1f);
            Material lamp = Distant(t => Lime), ray = Distant(t => Color.Lerp(t.Fog, Lime, 0.05f)), black = Distant(t => t.Background * 0.4f);
            Shape(end, "heaps", tones, s =>
            {
                for (int i = 0; i < 46; i++) { float x = (i - 22.5f) * 4.6f, h = 8f + 0.011f * x * x + 7f * Hash(i, 6520); for (int k = 0; k * 6f < h; k++) Slab(s, new Vector3(x + 2f * (Hash(i + 50 * k, 6521) - 0.5f), -27f + 6f * k, 4f + 5f * Hash(i, 6522)), new Vector3(6f, 5.8f, 6f), 0.8f, Quaternion.Euler(0f, 0f, 9f * (Hash(i + 50 * k, 6523) - 0.5f))); }
            }, 0.2f);
            Shape(end, "assay tower", tones, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Face(new Vector3(0f, -28f, -5f), new Vector3(e * 7f, -28f, 5f), new Vector3(e * 3.4f, 44f, 3f), new Vector3(0f, 44f, -3f), new Vector3(e, 0.1f, -1f));
                    for (int k = 0; k < 5; k++) Slab(s, new Vector3(e * (6.4f - 0.7f * k), -16f + 12f * k, -1f), new Vector3(3f, 4.4f, 3f), 0.8f);
                    s.Beam(new Vector3(e * 22f, -28f, 2f), new Vector3(e * 3f, 18f, 1f), 1.2f);
                }
                Slab(s, new Vector3(0f, 46f, 0f), new Vector3(19f, 6f, 7f), 2f); Slab(s, new Vector3(0f, 51f, 0f), new Vector3(9f, 5f, 5f), 1.4f); s.Beam(new Vector3(0f, 53f, 0f), new Vector3(0f, 68f, 0f), 0.7f);
            });
            Dressed(end, "Tower Lights", of => { of(black).Box(new Vector3(0f, 46f, -3.8f), new Vector3(14f, 2.4f, 0.3f)); of(lamp).Box(new Vector3(0f, 46f, -4.1f), new Vector3(8f, 1f, 0.3f)); for (int k = 0; k < 6; k++) of(lamp).Box(new Vector3(0f, -14f + 9f * k, -4.7f), new Vector3(0.8f, 2.4f, 0.4f)); });
            fan = Part(end, "Sweep", new Sculpt().Face(new Vector3(-0.6f, 0f, 0f), new Vector3(0.6f, 0f, 0f), new Vector3(9f, -96f, 0f), new Vector3(-9f, -96f, 0f), Vector3.back).Done("assay sweep"), ray, new Vector3(0f, 46f, 12f), Vector3.zero, Vector3.one);
            return end;
        }
    }
}
