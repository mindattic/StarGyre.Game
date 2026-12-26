using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 68, Kill Zone (RSG-T271): nine miles built so that nothing comes through twice. The Baffles, armour fins as tall as
    /// ships set on the slant from either hand, so that every one covers the back of the next. A partition with its hatch run back
    /// lets out into the Bowl, terrace over terrace of casemates round a floor where the four hundred and twelve still lie, under
    /// drifting flares. A turning lock lets into the Comb, a bore lined with nothing but firing cells.
    /// </summary>
    public sealed class KillZone : CordonWorks
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<KillZone>(68);

        static readonly Color Aimed = new Color(0.62f, 1f, 0.69f), Muzzle = new Color(1f, 0.62f, 0.28f);

        sealed class Flare { public Item It; public MeshRenderer Glow; public float Seed, Y; }
        readonly List<Flare> flares = new List<Flare>();
        Transform iris, drum;
        District bowl, comb;

        protected override District[] Course() => new[]
        {
            new District
            {
                Name = "The Baffles",
                Look = t =>
                {
                    t.Rock = new Color(0.5f, 0.56f, 0.6f); t.Accent = Aimed;
                    t.Fog = new Color(0.15f, 0.195f, 0.215f); t.Background = new Color(0.055f, 0.072f, 0.085f); t.FogStart = 32f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.22f, Size = 26f, From = 225f, To = 315f },
                Build = Baffles, Mark = Eyes
            },
            bowl = new District
            {
                Name = "The Bowl", From = 0.32f,
                Look = t =>
                {
                    t.Rock = new Color(0.56f, 0.57f, 0.47f); t.Accent = new Color(1f, 0.95f, 0.72f);
                    t.Fog = new Color(0.29f, 0.3f, 0.225f); t.Background = new Color(0.125f, 0.135f, 0.11f); t.FogStart = 36f; t.FogEnd = 184f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.32f, Size = 36f, Pale = 0.2f, From = 190f, To = 350f },
                Gate = Partition, Build = Bowl, Mark = Bastion
            },
            comb = new District
            {
                Name = "The Comb", From = 0.64f,
                Look = t =>
                {
                    t.Rock = new Color(0.42f, 0.47f, 0.46f); t.Accent = Muzzle;
                    t.Fog = new Color(0.075f, 0.125f, 0.115f); t.Background = new Color(0.025f, 0.045f, 0.042f); t.FogStart = 30f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 8, Thick = 0.14f, Size = 18f },
                Gate = Lock, Build = Comb, Mark = Iris, Closed = true
            }
        };

        protected override void Live(float dt, float speed)
        {
            foreach (Flare f in flares)
            {
                // They sink on their parachutes, burning unevenly, and are up again by the time they come round.
                f.It.Pos.y = f.Y - 9f * Mathf.InverseLerp(Front, Back, f.It.Pos.z) + 0.8f * Mathf.Sin(Clock * 0.7f + f.Seed);
                Look.Fade(f.Glow, new Color(1f, 0.97f, 0.8f) * (0.85f + 0.1f * Mathf.Sin(Clock * 13f + f.Seed) + 0.08f * Mathf.Sin(Clock * 31f + f.Seed * 3f)), Color.black, 0.999f);
            }
            if (Marked == comb) iris.localRotation = Quaternion.Euler(0f, 0f, 30f * (Mathf.Floor(Clock / 3f) + Ease(0.7f, 1f, Mathf.Repeat(Clock / 3f, 1f))));
            if (Marked == bowl) drum.localRotation = Quaternion.Euler(0f, 14f * Mathf.Sin(Clock * 0.22f), 0f);
        }

        // ---------------------------------------------------------------- the dead ships

        /// <summary>One of the ships that died here, or what is left of her: the same class, built from the same lengths, as the hulk the Grid lives on
        /// (RSG-T348). Her torn end is toward -z and you see into it.</summary>
        Transform[] Hulks()
        {
            Material skin = Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.44f, 0.33f), 0.65f) * 0.85f, 0.09f, Surface.Plate, 8f), soot = Solid(t => t.Rock * 0.1f, 0.03f), frame = Solid(t => t.Rock * 0.62f, 0.08f, Surface.Plate, 6f);
            var made = new Transform[3];
            for (int kind = 0; kind < made.Length; kind++)
            {
                int n = kind == 0 ? 5 : kind == 1 ? 3 : 4;
                Mesh Of(System.Action<Sculpt> with) { var s = new Sculpt(); with(s); return s.Done("dead hull"); }
                Matrix4x4 At(int i, float roll = 0f) => Matrix4x4.TRS(new Vector3(0f, 0f, (i - (n - 1) * 0.5f) * DeadHull.Long), Quaternion.Euler(0f, 0f, roll), Vector3.one);
                const float girth = 2.9f;
                var plates = new List<(Mesh, Matrix4x4)>();
                var black = new List<(Mesh, Matrix4x4)> { (Of(s => DeadHull.Tongues(s, girth)), At(0)), (Of(s => DeadHull.Backs(s, 3)), At(0, 13f)), (Of(s => DeadHull.Backs(s, 2)), At(0, 13f)) };
                for (int i = 0; i < n; i++)
                {
                    int length = i == 0 ? 0 : i + kind;
                    plates.Add((Of(s => DeadHull.Plating(s, length, girth)), At(i)));
                    if (i > 1) black.Add((Of(s => DeadHull.Drum(s, girth)), At(i)));
                }
                if (kind != 1) plates.Add((Of(s => DeadHull.Stumps(s, girth)), At(n - 1)));
                Transform t = Node("Dead Ship", Vector3.zero);
                MeshKit.Child(t, "Plating", Foundry.Merge("dead ship plating" + kind, plates.ToArray()), skin, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Inside", Foundry.Merge("dead ship inside" + kind, black.ToArray()), soot, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Frames", Foundry.Merge("dead ship frames" + kind, (Of(s => DeadHull.Bones(s, girth)), At(0)), (Of(s => DeadHull.Decks(s)), At(0, 13f)), (Of(s => DeadHull.Backs(s, 0)), At(0, 13f)), (Of(s => DeadHull.Backs(s, 1)), At(0, 13f)), (Of(s => DeadHull.Fittings(s)), At(0, 13f))), frame, Vector3.zero, Vector3.zero);
                made[kind] = t;
            }
            return made;
        }

        /// <summary>Lying on a floor, however she came down.</summary>
        void Aground(Transform[] hulks, int count, float near, float far, float floor, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Transform t = Pick(hulks, i);
                t.localRotation = Quaternion.Euler(-5f + 10f * Hash(i, seed), side * (20f + 50f * Hash(i, seed + 1)), 360f * Hash(i, seed + 2));
                Stream(t, new Vector3(side * Mathf.Lerp(near, far, Hash(i, seed + 3)), floor + 2.3f, Back + (i + 0.5f) * Span / count));
            }
        }

        // ---------------------------------------------------------------- the Baffles

        async void Baffles()
        {
            Material face = Solid(t => t.Rock * 0.72f, 0.09f, Surface.Plate, 11f), dark = Solid(t => t.Rock * 0.34f, 0.07f, Surface.Plate, 7f), edge = Solid(t => t.Rock * 1.0f, 0.1f, Surface.Plate, 6f), hollow = Solid(t => t.Background * 0.5f, 0.02f);
            Material sight = Shine(t => t.Accent * 1.2f), lamp = Shine(t => new Color(0.85f, 0.95f, 1f) * 1.05f);
            const float Period = Span / 8f;
            // The bed: plates laid in arrowheads that all point the way you came.
            await Slices.Breath;
            Loft("Bed", Period / 2f, 4, r => new[] { new Vector2(-60f, -15f), new Vector2(-30f, -19f), new Vector2(-16f, -21f - 0.5f * (r % 2)), new Vector2(0f, -22.6f), new Vector2(16f, -21f - 0.5f * (r % 2)), new Vector2(30f, -19f), new Vector2(60f, -15f) }, new[] { dark, face }, (r, e) => r == 3 ? 1 : 0, 1f);
            Sides("Back Wall", Period, 6, r => new[] { new Vector2(47f, -30f), new Vector2(47f, 4f), new Vector2(r % 3 == 0 ? 49.6f : 47f, 6f), new Vector2(r % 3 == 0 ? 49.6f : 47f, 26f), new Vector2(60f, 33f) }, new[] { dark, face }, (r, e) => e == 2 && r % 3 != 0 ? 1 : 0);

            var fins = new Transform[3];
            for (int n = 0; n < fins.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                fins[n] = Model("Baffle", of =>
                {
                    // It leans in and slants toward you: near edge at the lane, root in the back wall. Everything on it is laid in its own plane.
                    Quaternion q = Quaternion.Euler(0f, 34f, 0f);
                    float top = kind == 0 ? 25f : kind == 1 ? 33f : 19f;
                    Vector3 On(float u, float y, float off) => new Vector3(0f, 0f, -10f) + q * new Vector3(2f + u, y, off);
                    // Three leaves, one over another, each cut back from the one below.
                    for (int k = 0; k < 3; k++)
                    {
                        float y0 = -24f + (top + 24f) * k / 3f, y1 = -24f + (top + 24f) * (k + 1f) / 3f, from = k == 1 ? 0f : k == 0 ? 1.6f : 3.4f;
                        Slab(of(face), On((from + 34f) * 0.5f, (y0 + y1) * 0.5f, 0f), new Vector3(34f - from, y1 - y0 - 0.5f, 3f), 0.8f, q);
                        Slab(of(edge), On(from + 0.5f, (y0 + y1) * 0.5f, 0f), new Vector3(1.8f, y1 - y0 - 2.4f, 4.2f), 0.7f, q);
                        of(dark).Box(On(18f, y1, 0f), new Vector3(32f, 1f, 2.2f), q);
                        // The slit, its shutter half up, the gun behind it and the lamp that lays it.
                        float at = y0 + (y1 - y0) * 0.52f;
                        Slab(of(dark), On(11f, at, -1.9f), new Vector3(15f, 4.4f, 1.6f), 0.5f, q); of(hollow).Box(On(11f, at - 0.2f, -2.74f), new Vector3(12f, 1.5f, 0.2f), q);
                        of(sight).Box(On(11f, at - 1.5f, -2.8f), new Vector3(9f, 0.18f, 0.2f), q);
                        for (int g = 0; g < 2; g++) if (Hash(g + k * 2, kind + 6800) > 0.3f) of(dark).Tube(new[] { On(8f + 6f * g, at - 0.2f, -2.4f), On(8f + 6f * g, at - 0.3f, -4.8f), On(8f + 6f * g, at - 0.3f, -5.4f) }, new[] { 0.4f, 0.3f, 0.42f }, 7);
                        for (int e = 0; e < 3; e++) Slab(of(edge), On(21.6f + 4f * e, at, -1.9f), new Vector3(1.1f, y1 - y0 - 3f, 1f), 0.3f, q);
                    }
                    // A prop behind it, and a light on the wall it hides.
                    of(dark).Beam(On(8f, -8f, 1.4f), new Vector3(27f, -20f, 7f), 1.4f).Beam(On(8f, 8f, 1.4f), new Vector3(27f, 8f, 7f), 1f);
                    of(lamp).Box(On(14f, 3f, 1.7f), new Vector3(0.6f, 15f, 0.2f), q);
                });
            }
            // One each way by turns, so the way through is never straight to look at.
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Beside(Pick(fins, i), i % 2 == 0 ? 1f : -1f, 0f, 14.6f + (i % 3 == 1 ? 2.2f : 0f), (i * 0.5f + 0.25f) * Period);
            // Range marks hung over the lane.
            Transform[] mark =
            {
                Model("Range Bar", of =>
                {
                    Slab(of(dark), new Vector3(0f, 23f, 0f), new Vector3(78f, 1.8f, 1.8f), 0.5f); of(dark).Beam(new Vector3(-20f, 23f, 0f), new Vector3(-27f, 34f, 0f), 0.5f).Beam(new Vector3(20f, 23f, 0f), new Vector3(27f, 34f, 0f), 0.5f);
                    for (int i = -4; i <= 4; i++) { Slab(of(edge), new Vector3(i * 3.4f, 21.4f - (i == 0 ? 1.4f : 0f), 0f), new Vector3(0.5f, i == 0 ? 4.4f : i % 2 == 0 ? 2.6f : 1.6f, 0.5f), 0.12f); }
                    of(sight).Box(new Vector3(0f, 22.2f, -1f), new Vector3(9f, 0.24f, 0.2f));
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Astride(Pick(mark, i), (i + 0.4f) * Span / 4f);
            await Slices.Breath;
            Transform[] hulks = Hulks();
            await Slices.Breath;
            Aground(hulks, 8, 13f, 19f, -21.2f, 6895);
            Specks(40, Shine(t => Color.Lerp(t.Fog, Color.white, 0.35f)), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 26f, 1f, 6810);
        }

        /// <summary>The landmark of the Baffles: a wall across the end of them with nothing on it but slits, and a light in each.</summary>
        Transform Eyes()
        {
            Transform end = Node("The Wall of Slits", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Fog, t.Rock, 0.6f));
            Material slit = Distant(t => t.Background * 0.3f), eye = Distant(t => t.Accent * 0.95f), dull = Distant(t => t.Accent * 0.4f);
            Shape(end, "slit wall", tones, s =>
            {
                for (int row = 0; row < 7; row++)
                    for (int i = -5; i <= 5; i++)
                    {
                        // Hooded blocks in courses, half a block over from one to the next, swelling toward the middle.
                        float x = (i + 0.5f * (row % 2)) * 14f, y = -30f + row * 11f, d = 0.006f * x * x;
                        Slab(s, new Vector3(x, y, d + 3f), new Vector3(13.4f, 10.4f, 9f), 1.4f);
                        Slab(s, new Vector3(x, y + 2.6f, d - 2.6f), new Vector3(11f, 1.6f, 4f), 0.5f, Quaternion.Euler(-16f, 0f, 0f));
                    }
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 3; k++) Slab(s, new Vector3(e * (31f + 13f * k), 6f, -3f - 3f * k), new Vector3(5f, 92f - 12f * k, 7f), 1.6f);
            }, 0.14f);
            Dressed(end, "Slit Lights", of =>
            {
                for (int row = 0; row < 7; row++)
                    for (int i = -5; i <= 5; i++)
                    {
                        float x = (i + 0.5f * (row % 2)) * 14f, y = -30f + row * 11f, d = 0.006f * x * x, h = Hash(i + 9, row + 6820);
                        of(slit).Box(new Vector3(x, y, d - 1.7f), new Vector3(8.6f, 1.5f, 0.4f));
                        if (h > 0.25f) of(h > 0.62f ? eye : dull).Box(new Vector3(x + (h - 0.6f) * 6f, y, d - 2f), new Vector3(h > 0.62f ? 1.3f : 2.2f, 0.5f, 0.2f));
                    }
            });
            return end;
        }

        // ---------------------------------------------------------------- the Bowl

        async void Partition()
        {
            Material[] mats = { Solid(t => t.Rock * 0.28f, 0.07f, Surface.Plate, 5f), Solid(t => t.Rock * 0.5f, 0.08f, Surface.Plate, 9f), Solid(t => t.Rock * 0.74f, 0.09f, Surface.Plate, 13f), Solid(t => new Color(0.5f, 0.44f, 0.16f), 0.1f, Surface.Hazard, 3f) };
            Material open = Shine(t => new Color(0.62f, 1f, 0.69f) * 1.5f);
            Transform g = Node("Partition", Vector3.zero);
            Mass(g, mats, (a, u) => Square(a, 16.4f, 15f, 8f), -5f, 7f, 84f, 62f, 58f, 0f, (a, r, face) => face == 0 ? 0 : r < 18.4f ? 3 : r < 31f ? 1 : 2, 72);
            Dressed(g, "Hatch", of =>
            {
                // The hatch, run back along its rack to the right, as thick as it is wide enough.
                for (int k = 0; k < 4; k++) Slab(of(mats[k % 2 + 1]), new Vector3(26f + 8.2f * k, 0f, -8.4f), new Vector3(8f, 36f - 2f * k, 4.4f), 1.4f);
                for (int e = -1; e <= 1; e += 2)
                {
                    Slab(of(mats[0]), new Vector3(16f, e * 20.6f, -8.4f), new Vector3(92f, 3f, 6f), 0.8f);
                    for (int i = 0; i < 26; i++) of(mats[1]).Box(new Vector3(-28f + i * 3.4f, e * 18.6f, -9.6f), new Vector3(1.6f, 1.2f, 1.8f));
                    of(mats[0]).Tube(new[] { new Vector3(-24f, e * 14f, -7.4f), new Vector3(-24f, e * 14f, -12f) }, new[] { 4.4f, 4.4f }, 18).Tube(new[] { new Vector3(-24f, e * 14f, -12f), new Vector3(-24f, e * 14f, -13f) }, new[] { 1.6f, 1.6f }, 12);
                    for (int k = 0; k < 8; k++) { float a = k * Tunnel.TwoPi / 8f; Slab(of(mats[2]), new Vector3(-24f + Mathf.Cos(a) * 3f, e * 14f + Mathf.Sin(a) * 3f, -12.2f), new Vector3(2.4f, 0.8f, 0.8f), 0.2f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                    of(open).Box(new Vector3(0f, e * 22.8f, -8f), new Vector3(20f, 0.7f, 0.4f));
                }
                for (int k = 0; k < 5; k++) of(mats[0]).Box(new Vector3(34f, -13f + 6.5f * k, -10.9f), new Vector3(22f, 1.4f, 0.8f));
            });
            await Slices.Breath;
            Portal(g);
        }

        async void Bowl()
        {
            Material cast = Finish.On(Solid(t => t.Rock * 0.66f, 0.09f, Surface.Sand, 16f), Finish.Kind.Concrete, 0.1f, 0.8f), shade = Solid(t => t.Rock * 0.4f, 0.07f, Surface.Plate, 9f), tread = Solid(t => t.Rock * 0.86f, 0.09f, Surface.Plate, 12f), iron = Solid(t => t.Rock * 0.26f, 0.06f, Surface.Plate, 5f), hollow = Solid(t => t.Background * 0.35f, 0.02f), burnt = Solid(t => new Color(0.16f, 0.13f, 0.115f), 0.05f, Surface.Plate, 6f);
            Material[] hull = { Solid(t => new Color(0.38f, 0.24f, 0.18f), 0.07f, Surface.Plate, 7f), Solid(t => new Color(0.4f, 0.41f, 0.4f), 0.07f, Surface.Plate, 7f), Solid(t => new Color(0.25f, 0.31f, 0.34f), 0.07f, Surface.Plate, 7f) };
            Material warm = Shine(t => Muzzle * 1.2f), white = Shine(t => t.Accent * 1.6f);
            const float Period = Span / 4f;
            // Terraces, curved like the seats of a theatre: a tread, a battered riser, a lip.
            Sides("Terraces", Period, 16, r =>
            {
                float bay = 1.3f * Mathf.Sin(r * Tunnel.TwoPi / 16f);
                var p = new List<Vector2> { new Vector2(0f, -25f), new Vector2(24f, -24.4f), new Vector2(29f + bay, -23f) };
                for (int k = 0; k < 6; k++)
                {
                    float x = 29f + bay + 7.6f * k, y = -23f + 1.35f * k * k + 7f * k;
                    p.Add(new Vector2(x + 1.6f, y + 6.6f + 2.4f * k * 0.5f)); p.Add(new Vector2(x + 1f, y + 7f + 2.4f * k * 0.5f)); p.Add(new Vector2(x + 7.6f, y + 8.35f + 2.7f * k));
                }
                return p.ToArray();
            }, new[] { cast, shade, tread }, (r, e) => e == 0 ? 1 : e == 1 ? 0 : (e - 2) % 3 == 0 ? (r % 8 == 0 ? 1 : 0) : (e - 2) % 3 == 1 ? 2 : 2);

            // Casemates let into the risers: a hood, a dark mouth, a pair of barrels looking down at the floor.
            var mates = new Transform[2];
            for (int n = 0; n < 2; n++)
            {
                await Slices.Breath;
                int kind = n;
                mates[n] = Model("Casemate", of =>
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float x = 7.6f * k, y = 1.35f * k * k + 7f * k + 3.6f;
                        for (int i = 0; i < 3; i++)
                        {
                            float z = (i - 1) * 8.4f + (k % 2) * 3f;
                            Slab(of(cast), new Vector3(x + 1.4f, y, z), new Vector3(4.4f, 5.6f, 6.4f), 1f); Slab(of(tread), new Vector3(x + 0.6f, y + 2.9f, z), new Vector3(5.6f, 1.1f, 7.4f), 0.4f);
                            of(hollow).Box(new Vector3(x - 0.84f, y + 0.4f, z), new Vector3(0.2f, 1.7f, 4.4f));
                            if (Hash(i + 3 * k, kind + 6830) > 0.22f) for (int e = -1; e <= 1; e += 2) of(iron).Tube(new[] { new Vector3(x + 0.6f, y + 0.4f, z + e * 0.8f), new Vector3(x - 3f, y - 0.3f, z + e * 0.8f - 1f), new Vector3(x - 3.5f, y - 0.4f, z + e * 0.8f - 1.15f) }, new[] { 0.36f, 0.26f, 0.4f }, 7);
                            else of(warm).Box(new Vector3(x - 0.96f, y + 0.4f, z), new Vector3(0.1f, 0.9f, 2.4f));
                        }
                    }
                });
            }
            Ranks(mates, 8, 27.4f, -23f, 0.5f);

            // The four hundred and twelve: broken-backed, burnt, half sunk in what they burned.
            var dead = new Transform[4];
            for (int k = 0; k < 4; k++)
            {
                await Slices.Breath;
                dead[k] = k < 3 ? Taken(k, hull[k], burnt, iron, burnt, true) : Model("Wreck", of =>
                {
                    Wreck(of(hull[1]), of(burnt), of(iron), of(burnt), new Vector3(0f, 0f, -14f), Quaternion.identity, 4.6f, 4f, 30f, 0.8f, 6840);
                    Topside(of(hull[1]), of(burnt), new Vector3(0f, 0f, -14f), Quaternion.identity, 4.6f, 4f, 30f);
                });
            }
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? 1f : -1f, x = side * (24.6f + 4f * Hash(i, 6841));
                Transform t = Pick(dead, i);
                t.localRotation = Quaternion.Euler(10f * (Hash(i, 6842) - 0.5f), side * (180f * (i % 3 == 0 ? 1f : 0f) + 16f * (Hash(i, 6843) - 0.5f)), side * (14f + 34f * Hash(i, 6844)));
                t.localScale = Vector3.one * 0.8f;
                Stream(t, new Vector3(x, -22.2f, Back + (i + 0.3f) * Span / 14f));
            }
            await Slices.Breath;
            Transform[] hulks = Hulks();
            await Slices.Breath;
            Aground(hulks, 10, 15f, 21f, -24.4f, 6899);
            // Splinters of them, trodden into the floor.
            Transform[] scrap =
            {
                Model("Splinters", of =>
                {
                    for (int i = 0; i < 16; i++)
                    {
                        var at = new Vector3(24f * (Hash(i, 6850) - 0.5f), 0.4f * Hash(i, 6851), 26f * (Hash(i, 6852) - 0.5f));
                        Quaternion q = Quaternion.Euler(50f * (Hash(i, 6853) - 0.5f), 360f * Hash(i, 6854), 60f * (Hash(i, 6855) - 0.5f));
                        if (i % 3 == 0) of(burnt).Beam(at - q * Vector3.forward * 2.6f, at + q * Vector3.forward * 2.6f, 0.4f); else of(i % 3 == 1 ? burnt : hull[i % 2]).Sheet(at + q * new Vector3(-1.6f, 0f, -1f), at + q * new Vector3(1.2f, 0.2f, -1.4f), at + q * new Vector3(1.8f, 0.5f, 1f), at + q * new Vector3(-0.8f, -0.2f, 1.7f));
                    }
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Aim(Stream(Pick(scrap, i), new Vector3(0f, -24.6f, Back + (i + 0.5f) * Span / 8f)));

            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? 1f : -1f;
                Transform t = Node("Flare", Vector3.zero);
                MeshKit.Child(t, "Candle", new Sculpt().Tube(new[] { new Vector3(0f, 0.7f, 0f), new Vector3(0f, -0.7f, 0f) }, new[] { 0.3f, 0.3f }, 8).Done("flare candle"), white, Vector3.zero, Vector3.zero);
                var canopy = new Sculpt();
                canopy.Lathe(new[] { new Vector2(0f, 7.4f), new Vector2(1.6f, 7f), new Vector2(2.5f, 6f), new Vector2(2.7f, 5.2f) }, 12, Vector3.zero, Quaternion.identity);
                for (int k = 0; k < 6; k++) { float a = k * Tunnel.TwoPi / 6f; canopy.Beam(new Vector3(0f, 0.7f, 0f), new Vector3(Mathf.Cos(a) * 2.7f, 5.2f, Mathf.Sin(a) * 2.7f), 0.06f); }
                MeshKit.Child(t, "Canopy", canopy.Done("flare canopy"), cast, Vector3.zero, Vector3.zero);
                MeshRenderer glow = Lit(t, new Vector3(0f, 0f, -0.6f), 24f, 24f, Color.white, 1f);
                float y = 26f + 7f * Hash(i, 6861);
                flares.Add(new Flare { It = Stream(t, new Vector3(side * (21f + 15f * Hash(i, 6860)), y, Back + (i + 0.6f) * Span / 6f)), Glow = glow, Seed = i * 1.9f, Y = y });
            }
            Specks(60, Solid(t => t.Rock * 0.3f, 0.05f), new Vector3(0.12f, 0.02f, 0.1f), new Vector3(60f, 40f, 0f), 30f, 1f, 6870);
        }

        /// <summary>The landmark of the Bowl: the bastion the whole of it looks to, a drum of guns in three storeys that turns to follow you.</summary>
        Transform Bastion()
        {
            Transform end = Node("The Bastion", Vector3.zero);
            Material[] tones = Tones(7, t => t.Background * 0.8f, t => Color.Lerp(t.Fog, t.Rock, 0.75f) * 1.1f);
            Material hollow = Distant(t => t.Background * 0.35f), warm = Distant(t => Muzzle * 1.05f);
            Shape(end, "bowl rim", tones, s =>
            {
                for (int i = -7; i <= 7; i++) for (int k = 0; k < 4; k++) { float x = i * 13f, y = -24f + 8.6f * k + 0.0032f * x * x; Slab(s, new Vector3(x, y, 16f + 4f * k - 0.002f * x * x), new Vector3(12.4f, 8f, 8f), 1.2f); Slab(s, new Vector3(x, y + 4.4f, 14f + 4f * k - 0.002f * x * x), new Vector3(13f, 1.2f, 9f), 0.4f); }
            }, 0.24f);
            drum = Node("Drum", Vector3.zero);
            drum.SetParent(end, false);
            Shape(drum, "drum", tones, s =>
            {
                float[] wide = { 25f, 20f, 14f }, foot = { -30f, -9f, 10f }, tall = { 21f, 19f, 16f };
                for (int k = 0; k < 3; k++)
                {
                    s.Tube(new[] { new Vector3(0f, foot[k], 0f), new Vector3(0f, foot[k] + tall[k] - 3f, 0f) }, new[] { wide[k], wide[k] * 0.93f }, 28).Tube(new[] { new Vector3(0f, foot[k] + tall[k] - 3f, 0f), new Vector3(0f, foot[k] + tall[k], 0f) }, new[] { wide[k] * 1.06f, wide[k] * 1.03f }, 28);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (180f + 180f * (i + 0.5f) / 7f) * Mathf.Deg2Rad;
                        var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Vector3 at = dir * wide[k] * 0.97f + Vector3.up * (foot[k] + tall[k] * 0.45f);
                        Slab(s, at, new Vector3(4.6f, 7f, 3f), 1f, Quaternion.LookRotation(dir));
                        s.Tube(new[] { at + dir * 1f, at + dir * (11f - 2f * k) + Vector3.up * (1.5f + k) }, new[] { 1.1f, 0.7f }, 8);
                    }
                }
                Slab(s, new Vector3(0f, 31f, 0f), new Vector3(11f, 10f, 11f), 2.4f); s.Beam(new Vector3(0f, 35f, 0f), new Vector3(0f, 50f, 0f), 0.8f); Slab(s, new Vector3(0f, 40f, 0f), new Vector3(10f, 1f, 1f), 0.3f);
            }, 0.08f);
            Dressed(drum, "Drum Lights", of => { for (int k = 0; k < 3; k++) for (int i = 0; i < 12; i++) if (Hash(i, k + 6880) > 0.4f) { float a = (188f + 15f * i) * Mathf.Deg2Rad, w = (k == 0 ? 25f : k == 1 ? 20f : 14f) * 0.965f; of(i % 5 == 0 ? hollow : warm).Box(new Vector3(Mathf.Cos(a) * w, -14f + 20f * k, Mathf.Sin(a) * w), new Vector3(1.3f, 0.6f, 0.6f), Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)))); } });
            return end;
        }

        // ---------------------------------------------------------------- the Comb

        async void Lock()
        {
            Material[] mats = { Solid(t => t.Rock * 0.34f, 0.08f, Surface.Plate, 5f), Solid(t => t.Rock * 0.56f, 0.09f, Surface.Plate, 9f), Solid(t => t.Rock * 0.84f, 0.1f, Surface.Plate, 12f), Solid(t => new Color(0.34f, 0.35f, 0.29f), 0.08f, Surface.Sand, 14f) };
            Material lamp = Shine(t => Aimed * 1.4f);
            Transform g = Node("Turning Lock", Vector3.zero);
            float Hex(float a, float r) { float m = Mathf.Repeat(a, Tunnel.TwoPi / 6f) - Tunnel.TwoPi / 12f; return r / Mathf.Cos(m); }
            Mass(g, mats, (a, u) => Hex(a + u * 0.7f, 14.8f), -7f, 9f, 84f, 62f, 58f, 0f, (a, r, face) => face == 0 ? (int)(Mathf.Repeat(a + 0.2f, Tunnel.TwoPi) * 3f / Mathf.PI) % 2 : r < 21f ? 2 : 3, 72);
            Dressed(g, "Lock Rings", of =>
            {
                // Two rings of locking blocks set a little round from one another, and the teeth that turn them.
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i < 12; i++)
                    {
                        float a = (i + 0.35f * k) * Tunnel.TwoPi / 12f, r = 22.4f + 6.8f * k;
                        Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                        Slab(of(mats[(i + k) % 2 + 1]), Around(a, r, -8.6f + 1.2f * k), new Vector3(6f, 10.4f + 3.2f * k, 4.4f), 1.2f, q); Slab(of(mats[0]), Around(a, r - 0.4f, -11.2f + 1.2f * k), new Vector3(2.2f, 5f, 1.4f), 0.5f, q);
                        if (k == 1) of(mats[0]).Box(Around(a, 34.6f, -8f), new Vector3(3f, 6f, 4f), q); else if (i % 2 == 0) of(lamp).Box(Around(a, 19.9f, -10.9f), new Vector3(0.5f, 3f, 0.3f), q);
                    }
            });
            await Slices.Breath;
            Portal(g);
        }

        async void Comb()
        {
            Material rim = Solid(t => t.Rock * 0.95f, 0.13f, Surface.Plate, 5f), wall = Solid(t => t.Rock * 0.4f, 0.09f, Surface.Plate, 6f), back = Solid(t => t.Rock * 0.22f, 0.06f, Surface.Plate, 4f), gun = Solid(t => t.Rock * 0.5f, 0.08f, Surface.Plate, 3f), shutter = Solid(t => t.Rock * 0.66f, 0.1f, Surface.Plate, 4f);
            Material warm = Shine(t => t.Accent * 1.15f), dim = Shine(t => t.Accent * 0.42f), sight = Shine(t => Aimed * 0.9f);
            const int Round = 12, Rows = 28;
            const float Lip = 17.4f, Pitch = Span / Rows;
            var bays = new Transform[4];
            for (int n = 0; n < bays.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                bays[n] = Model("Firing Cells", of =>
                {
                    for (int row = 0; row < 2; row++)
                        for (int i = 0; i < Round; i++)
                        {
                            float mid = (i + 0.5f * row) * Tunnel.TwoPi / Round, z = (row - 0.5f) * Pitch;
                            // A point of the cell: its corner, how near the middle of it, and how deep.
                            Vector3 On(int c, float s, float r) { float b = c * Tunnel.TwoPi / 6f; return Around(mid + Mathf.Sin(b) * s * (Tunnel.TwoPi / Round) / 1.7321f, r, z + Mathf.Cos(b) * s * Pitch * 0.6667f); }
                            Vector3 o = Around(mid, 1f, 0f), centre = Around(mid, 20f, z);
                            float h = Hash(i + 12 * row, kind + 6890), deep = h > 0.72f ? 19f : 23.5f;
                            for (int c = 0; c < 6; c++)
                            {
                                of(rim).Face(On(c, 1f, Lip + 0.5f), On(c + 1, 1f, Lip + 0.5f), On(c + 1, 0.9f, Lip), On(c, 0.9f, Lip), -o); of(rim).Face(On(c, 0.9f, Lip), On(c + 1, 0.9f, Lip), On(c + 1, 0.8f, Lip + 0.7f), On(c, 0.8f, Lip + 0.7f), -o);
                                Vector3 a = On(c, 0.8f, Lip + 0.7f), e = On(c + 1, 0.8f, Lip + 0.7f), f = On(c + 1, 0.72f, deep), g = On(c, 0.72f, deep);
                                of(wall).Face(a, e, f, g, centre - (a + e + f + g) * 0.25f);
                                Vector3 k0 = On(c, 0.72f, deep), k1 = On(c + 1, 0.72f, deep), k2 = Around(mid, deep, z); of(h > 0.72f ? shutter : back).Face(k0, k1, k2, k2, -o);
                            }
                            Quaternion q = Quaternion.LookRotation(-o, Vector3.forward), side = Quaternion.Euler(0f, 0f, mid * Mathf.Rad2Deg - 90f);
                            if (h > 0.72f) { Slab(of(rim), Around(mid, deep - 0.3f, z), new Vector3(0.7f, 5.2f, 0.7f), 0.2f, q); of(sight).Box(Around(mid, deep - 0.75f, z), new Vector3(1.6f, 0.24f, 0.2f), q); }
                            else if (h > 0.2f)
                            {
                                // The gun on its cradle, its muzzle well back from the lane, laid on where you are about to be.
                                Slab(of(gun), Around(mid, 21.6f, z), new Vector3(2.6f, 2.6f, 2.6f), 0.7f, q); of(gun).Tube(new[] { Around(mid, 21f, z), Around(mid, 18.4f, z - 0.9f), Around(mid, 17.7f, z - 1.1f) }, new[] { 0.6f, 0.42f, 0.62f }, 8);
                                of(h > 0.5f ? warm : dim).Box(Around(mid, 20.4f, z + 3.1f), new Vector3(1.8f, 0.28f, 0.3f), side);
                            }
                            else of(warm).Box(Around(mid, 20.4f, z + 3.1f), new Vector3(0.9f, 2f, 0.3f), side);     // the crew's door, open
                        }
                });
            }
            for (int i = 0; i < Rows / 2; i++)
            {
                await Slices.Breath;
                // Turned by whole cells, so that the comb runs on and no two stretches show the same ones lit.
                Transform t = Pick(bays, i);
                t.localRotation = Quaternion.Euler(0f, 0f, 30f * (i * 5 % 12));
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Pitch * 2f)));
            }
            await Slices.Breath;
            // The ships that came this far, each where she ran into the wall: her back end is deep in the cells she stove in, her torn one stands out of them.
            Transform[] hulks = Hulks();
            const int ships = 13;
            for (int i = 0; i < ships; i++)
            {
                await Slices.Breath;
                float a = (i * 137.5f + 40f * Hash(i, 6903)) * Mathf.Deg2Rad;
                Vector3 o = Around(a, 1f, 0f), into = Vector3.forward + o * (0.42f + 0.16f * Hash(i, 6904)) + Vector3.Cross(Vector3.forward, o) * (0.5f * (Hash(i, 6905) - 0.5f));
                Transform t = Pick(hulks, i);
                t.localRotation = Quaternion.LookRotation(into, o) * Quaternion.Euler(0f, 0f, 360f * Hash(i, 6906));
                Aim(Stream(t, Around(a, 18.9f, Back + (i + 0.5f) * Span / ships)));
            }
            Specks(50, Shine(t => t.Accent * 0.9f), new Vector3(0.04f, 0.04f, 0.04f), Vector3.zero, 16f, 0.95f, 6895);
        }

        /// <summary>The landmark of the Comb: the shutter at the end of the bore, blade on blade, clicking round and never opening.</summary>
        Transform Iris()
        {
            Transform end = Node("The Shutter", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.9f, t => Color.Lerp(t.Fog, t.Rock, 0.45f));
            Material[] light = { Distant(t => Aimed * 0.16f), Distant(t => Aimed * 0.3f), Distant(t => Aimed * 0.55f) };
            Shape(end, "shutter frame", tones, s =>
            {
                for (int k = 0; k < 3; k++) for (int i = 0; i < 24; i++) { float a = (i + 0.5f * (k % 2)) * Tunnel.TwoPi / 24f, r = 27f + 8f * k; Slab(s, Around(a, r, 2f - 4f * k), new Vector3(7.4f, r * 0.255f, 6f), 1.2f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            }, 0.16f);
            Dressed(end, "Shutter Light", of => { for (int k = 0; k < 3; k++) of(light[k]).Tube(new[] { new Vector3(0f, 0f, 9f - k), new Vector3(0f, 0f, 8.6f - k) }, new[] { 22f - 7f * k, 22f - 7f * k }, 36); });
            iris = Node("Blades", Vector3.zero);
            iris.SetParent(end, false);
            Shape(iris, "shutter blades", tones, s =>
            {
                for (int i = 0; i < 12; i++)
                {
                    // Each lies over the next; between them they leave a twelve-sided hole.
                    float a = i * Tunnel.TwoPi / 12f, z = 3f;
                    Vector3 p0 = Around(a, 24f, z), p1 = Around(a + 0.62f, 24f, z + 2.4f), p2 = Around(a + 1.5f, 6.4f, z + 2.4f), p3 = Around(a + 0.98f, 6.4f, z);
                    s.Face(p0, p1, p2, p3, Vector3.back); s.Beam(p0 + Vector3.back * 0.4f, p3 + Vector3.back * 0.4f, 0.7f); Slab(s, Around(a + 0.12f, 22f, z - 1f), new Vector3(2.4f, 2.4f, 1.6f), 0.6f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                }
            }, 0.24f);
            return end;
        }
    }
}
