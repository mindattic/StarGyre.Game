using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 87, The Drowned Quarter (RSG-T282): the low end of Lastlight with a stolen sea in its streets. The Roofs is what stands out
    /// of the water, blocks sunk to their top floors, people on them with lamps and boats tied at the parapets, at a rose dusk. The
    /// Market is an iron hall flooded to the first gallery, its shops still lit. Out through its broken end is The Fall, where the sea it all
    /// came from still hangs overhead and pours down between the towers, green-black and cold; the Hydra comes up there.
    /// The water lies where the stage's own surges and its boss have it (Quarter.Water).
    /// </summary>
    public sealed class DrownedDistricts : CityPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<DrownedDistricts>(87);

        const float Sea = -11.2f, Hung = 38f;
        static readonly Color Dusk = new Color(1f, 0.56f, 0.6f), Oil = new Color(1f, 0.68f, 0.34f), Cold87 = new Color(0.5f, 0.95f, 0.95f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Roofs", Build = Roofs,
                Look = t => { t.Rock = new Color(0.38f, 0.4f, 0.5f); t.Accent = Dusk; t.Fog = new Color(0.17f, 0.115f, 0.185f); t.Background = new Color(0.062f, 0.046f, 0.092f); t.FogStart = 38f; t.FogEnd = 182f; },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.22f, Size = 40f, Tint = 0.2f, From = -10f, To = 190f }
            },
            new District
            {
                Name = "The Market", From = 0.24f, Gate = MarketFront, Build = Market, Closed = true,
                Look = t => { t.Rock = new Color(0.4f, 0.37f, 0.34f); t.Accent = Oil; t.Fog = new Color(0.115f, 0.082f, 0.062f); t.Background = t.Fog * 0.92f; t.FogStart = 34f; t.FogEnd = 170f; },
                Air = new Surrounds.Place { Banks = 10, Thick = 0.14f, Size = 22f, Tint = 0.1f, From = 10f, To = 170f }
            },
            new District
            {
                Name = "The Fall", From = 0.52f, Gate = Breach, Build = Fall,
                Look = t => { t.Rock = new Color(0.27f, 0.38f, 0.42f); t.Accent = Cold87; t.Fog = new Color(0.045f, 0.105f, 0.125f); t.Background = new Color(0.014f, 0.036f, 0.048f); t.FogStart = 32f; t.FogEnd = 176f; },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 38f, Pale = 0.2f, From = -10f, To = 190f }
            }
        };

        // ---------------------------------------------------------------- soft light

        sealed class Soft { public Item It; public MeshRenderer R; public District Of; public Func<Theme, Color> Mix; public float Strength, Pace, Late; public bool Adds; }
        readonly List<Soft> softs = new List<Soft>();
        Material adds, hides;

        /// <summary>A soft card beside the lane: light that adds, or spray that hides.</summary>
        void Card(bool light, int card, Vector3 at, Vector3 euler, Vector2 size, float strength, Func<Theme, Color> mix, float pace = 0.6f)
        {
            if (adds == null) { adds = Look.Halo(Color.white, 1f); hides = Look.Cloud(Color.white, false); }
            Transform t = Part(transform, "Soft", light ? Look.HaloCard : Look.CloudCard(card), light ? adds : hides, Vector3.zero, euler, new Vector3(size.x, size.y, 1f));
            softs.Add(new Soft { It = Stream(t, new Vector3(at.x, at.y, Back + Mathf.Repeat(at.z, Span))), R = t.GetComponent<MeshRenderer>(), Of = Making, Mix = mix, Strength = strength, Pace = pace, Late = 7f * Hash(softs.Count, 3), Adds = light });
        }

        sealed class Rider { public Transform T; public float Late, Up; public Vector3 At; }
        readonly List<Rider> riders = new List<Rider>();

        protected override void Moving(float dt)
        {
            foreach (Soft s in softs)
            {
                if (!s.It.T.gameObject.activeSelf || s.Of.Seen == null) continue;
                float z = s.It.Pos.z, a = s.Strength * Ease(118f, 70f, z) * Ease(-12f, 10f, z) * (1f + 0.15f * Mathf.Sin(Clock * s.Pace + s.Late));
                Color c = s.Mix(s.Of.Seen);
                if (s.Adds) c *= a;
                c.a = s.Adds ? 1f : a;
                Look.Fade(s.R, c, Color.black, 0.999f);
            }
            foreach (Rider r in riders)
            {
                // What is afloat lifts and leans with the swell.
                if (!r.T.gameObject.activeInHierarchy) continue;
                r.T.localPosition = r.At + Vector3.up * (r.Up * Mathf.Sin(Clock * 0.9f + r.Late));
                r.T.localRotation = Quaternion.Euler(2.4f * Mathf.Sin(Clock * 0.7f + r.Late * 2f), 0f, 3f * Mathf.Sin(Clock * 0.8f + r.Late * 3f));
            }
        }

        Transform Afloat(Transform on, Vector3 at, float late, float up)
        {
            Transform t = Joint(on, at);
            riders.Add(new Rider { T = t, At = at, Late = late, Up = up });
            return t;
        }

        // ---------------------------------------------------------------- what all three are made of

        /// <summary>The sea in the streets: dark, and glossy enough to hold the light over it.</summary>
        void Flood(Func<Theme, Color> mix)
        {
            Material m = Solid(mix, 0.12f);
            m.SetFloat("_Smoothness", 0.93f);
            Water(Sea, m, 0.55f);
        }

        /// <summary>Where the water breaks along a wall: ragged low ridges of it, never a clean line.</summary>
        static void Lap(Sculpt s, Vector3 a, Vector3 b, int seed)
        {
            Vector3 d = b - a, o = Vector3.Cross(Vector3.up, d.normalized);
            int n = Mathf.Max(3, (int)(d.magnitude / 1.5f));
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.7f * Hash(i, seed)) / n, l = 0.7f + 1.1f * Hash(i, seed + 1);
                s.Lump(a + d * u + o * (0.5f * Hash(i, seed + 2)), new Vector3(0.24f, 0.16f + 0.1f * Hash(i, seed + 3), l), Quaternion.LookRotation(d.normalized), 0.19f, 6, 3);
            }
        }

        /// <summary>A piece made once and set down wherever it is wanted again.</summary>
        static void Again(Transform on, string key, Material m, Action<Sculpt> make) =>
            Part(on, key, MeshKit.Keep("drowned " + key, () => { var s = new Sculpt(); make(s); return s.Done("drowned " + key); }), m, Vector3.zero, Vector3.zero, Vector3.one);

        void Boat(Transform on, int kind, Material hull, Material works, Material lamp)
        {
            Again(on, "hull", hull, k => Rows(k, new[] { new Vector4(-4.4f, 0.7f, 0.2f, 1.1f), new Vector4(-3.4f, 1.15f, -0.3f, 0.95f), new Vector4(1.6f, 1.2f, -0.35f, 0.95f), new Vector4(4.8f, 0.14f, 0.3f, 1.5f) }));
            Again(on, "works " + kind % 2, works, k =>
            {
                k.Box(new Vector3(0f, 1f, -0.4f), new Vector3(2.5f, 0.1f, 6f)).Beam(new Vector3(0f, 1f, 1.2f), new Vector3(0f, 5.4f, 1f), 0.14f);
                if (kind % 2 == 0) k.Box(new Vector3(0f, 1.8f, -2f), new Vector3(1.7f, 1.6f, 2f)).Box(new Vector3(0f, 2.7f, -2f), new Vector3(2f, 0.14f, 2.4f));
                else for (int i = 0; i < 4; i++) k.Lump(new Vector3(0.4f * (i % 2 * 2 - 1), 1.3f, -2.4f + i * 0.9f), new Vector3(0.6f, 0.44f, 0.55f), Quaternion.Euler(0f, 40f * i, 0f), 0.12f, 7, 5);
                k.Beam(new Vector3(0f, 5.3f, 1f), new Vector3(0f, 1.6f, 4.5f), 0.05f).Beam(new Vector3(0f, 5.3f, 1f), new Vector3(0f, 1.2f, -4f), 0.05f);
            });
            Again(on, "boat lamp " + kind % 2, lamp, k => { k.Lump(new Vector3(0f, 5.7f, 1f), new Vector3(0.17f, 0.24f, 0.17f), Quaternion.identity, 0f, 6, 4); if (kind % 2 == 0) for (int e = -1; e <= 1; e += 2) k.Box(new Vector3(e * 0.86f, 1.9f, -2f), new Vector3(0.05f, 0.5f, 0.9f)); });
        }

        // ---------------------------------------------------------------- the roofs

        /// <summary>Where an awning stands on its roof, x and z.</summary>
        static Vector2 Tent(int e, int kind) => new Vector2(-1f + 4.4f * e + 0.7f * (kind - 1), -3.4f + 5.4f * e - 0.6f * (kind - 1) * (e * 2 - 1));

        async void Roofs()
        {
            Material[] wall =
            {
                Rooms(t => Color.Lerp(t.Rock, new Color(0.42f, 0.33f, 0.36f), 0.5f) * 0.6f, new Color(1.25f, 0.72f, 0.36f), 9f), Rooms(t => t.Rock * 0.52f, new Color(1.1f, 0.6f, 0.4f), 11f),
                Rooms(t => Color.Lerp(t.Rock, new Color(0.24f, 0.3f, 0.42f), 0.5f) * 0.6f, new Color(0.9f, 0.62f, 0.5f), 8f)
            };
            Material stone = Concrete(0.62f), iron = Iron(0.42f), lamp = Shine(t => new Color(1.3f, 0.8f, 0.42f)), foam = Solid(t => Color.Lerp(t.Fog, new Color(0.7f, 0.7f, 0.78f), 0.4f), 0.16f), cloth = Solid(t => new Color(0.42f, 0.16f, 0.14f), 0.12f), coat = Solid(t => t.Rock * 0.4f, 0.07f),
                hull = Solid(t => new Color(0.2f, 0.26f, 0.3f), 0.09f, Surface.Plate, 5f), red = Solid(t => new Color(0.36f, 0.12f, 0.1f), 0.09f, Surface.Plate, 5f), tar = Solid(t => t.Rock * 0.3f, 0.06f, Surface.Sand, 9f);
            Flood(t => Color.Lerp(t.Fog, new Color(0.1f, 0.16f, 0.25f), 0.45f) * 0.62f);
            const int kinds = 5;
            const float tall = 30f;
            var near = new Mesh[kinds][];
            await Slices.Breath;
            for (int k = 0; k < kinds; k++) near[k] = Tower(k == 4 ? 0 : k % 4, 40 + k, 14f, tall, 15f);
            const int bays = 10;
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < bays; i++)
                {
                    int seed = i * 2 + (s > 0 ? 1 : 0), k = (i * 3 + (s > 0 ? 1 : 0)) % kinds;
                    float top = -4.6f + 9f * Hash(seed, 10), x = s * (23.4f + 2.6f * Hash(seed, 11)), face = x - s * 7.2f;
                    Transform n = Node("Sunken Block", Vector3.zero);
                    Raise(n, near[k], wall[seed % 3], stone, iron, lamp, new Vector3(x, top - tall, 0f), s > 0 ? 180f : 0f, seed % 6 == 3 ? -s * 5f : 0f, seed % 5 == 2 ? 3f : 0f);
                    // What they live with up there: a deck run out over the parapet, awnings, a tank, a stair, lines from roof to roof.
                    // Made for the right-hand side with the roof at y 0, in three kinds, and turned about for the left.
                    int kind = i % 3;
                    Transform up = Joint(n, new Vector3(x, top, 0f)), foot = Joint(n, new Vector3(x, Sea + 0.1f, 0f));
                    up.localRotation = foot.localRotation = Quaternion.Euler(0f, s > 0 ? 0f : 180f, 0f);
                    Again(up, "deck", tar, c => c.Box(new Vector3(-1.4f, 0.25f, 0f), new Vector3(13f, 0.5f, 13f)).Box(new Vector3(-7.2f, 0.1f, 3f), new Vector3(3f, 0.3f, 6f)));
                    Again(up, "awnings " + kind, cloth, c =>
                    {
                        for (int e = 0; e < 2; e++)
                        {
                            float ax = Tent(e, kind).x, az = Tent(e, kind).y;
                            c.Sheet(new Vector3(ax - 2.4f, 3.4f, az - 2.2f), new Vector3(ax + 2.4f, 2.9f, az - 2.2f), new Vector3(ax + 2.4f, 2.4f, az + 2.2f), new Vector3(ax - 2.4f, 2.9f, az + 2.2f));
                        }
                    });
                    Again(up, "poles " + kind, iron, c =>
                    {
                        for (int e = 0; e < 8; e++) { float ax = Tent(e / 4, kind).x + (e % 2 * 2 - 1) * 2.4f, az = Tent(e / 4, kind).y + (e / 2 % 2 * 2 - 1) * 2.2f; c.Beam(new Vector3(ax, 0.4f, az), new Vector3(ax, 2.9f, az), 0.1f); }
                        c.Tube(new[] { new Vector3(3.4f, 0.4f, 4.4f), new Vector3(3.4f, 3.4f, 4.4f), new Vector3(3.4f, 4.4f, 4.4f) }, new[] { 1.5f, 1.5f, 0.2f }, 12);
                        // The stair goes on down past any height the water can lie at.
                        var ladder = new Vector3(-7.5f, 0.2f, -4f);
                        Vector3 fall = new Vector3(0f, -17f, 4.4f);
                        c.Beam(ladder, ladder + fall, 0.16f).Beam(ladder + Vector3.forward * 0.8f, ladder + fall + Vector3.forward * 0.8f, 0.16f);
                        for (int e = 0; e < 16; e++) { Vector3 p = ladder + fall * (e / 16f); c.Beam(p, p + Vector3.forward * 0.8f, 0.1f); }
                        c.Beam(new Vector3(0f, 0.4f, 6f), new Vector3(0f, 6f, 6f), 0.18f);
                        Cable(c, new Vector3(0f, 5.8f, 6f), new Vector3(1f, 3.4f, 21f), 1.6f, 0.07f, 9);
                    });
                    void People(Sculpt coats, Sculpt lights) { for (int e = 0; e < 4; e++) Bearer(coats, lights, new Vector3(-6.6f + 2.4f * Hash(e, kind + 12), 0.5f, -5f + 2.7f * e), -90f, kind * 5 + e); }
                    Again(up, "people " + kind, coat, c => People(c, new Sculpt()));
                    Again(up, "their lamps " + kind, lamp, c =>
                    {
                        People(new Sculpt(), c);
                        for (int e = 0; e < 6; e++) { float u = (e + 0.5f) / 6f; c.Lump(Vector3.Lerp(new Vector3(0f, 5.8f, 6f), new Vector3(1f, 3.4f, 21f), u) + Vector3.down * (6.4f * u * (1f - u) + 0.34f), Vector3.one * 0.2f, Quaternion.identity, 0f, 6, 4); }
                    });
                    Again(foot, "lap " + kind, foam, c => { Lap(c, new Vector3(-7.2f, 0f, -7.4f), new Vector3(-7.2f, 0f, 7.4f), kind + 13); Lap(c, new Vector3(5.8f, 0f, -7.6f), new Vector3(-7.2f, 0f, -7.6f), kind + 17); });
                    if (seed % 2 == 0) Boat(Afloat(n, new Vector3(face - s * 2.3f, Sea + 0.2f, 2f), seed, 0.3f), seed / 2, seed % 4 == 0 ? hull : red, iron, lamp);
                    Aim(Stream(n, new Vector3(0f, 0f, Back + (i + (s > 0 ? 0.5f : 0f)) * Span / bays)));
                    Card(true, 0, new Vector3(face, top + 2.6f, (i + (s > 0 ? 0.5f : 0f)) * Span / bays), default, new Vector2(15f, 9f), 0.22f, t => Oil);
                    Card(true, 0, new Vector3(face - s * 2f, Sea + 0.6f, (i + (s > 0 ? 0.5f : 0f)) * Span / bays), new Vector3(90f, 0f, 0f), new Vector2(6f, 17f), 0.16f, t => Oil);
                }
            // Behind them taller ones, some gone over against their neighbours.
            var back = new[] { Tower(0, 51, 18f, 64f, 18f), Tower(1, 52, 20f, 70f, 16f), Tower(2, 53, 18f, 60f, 18f), Tower(3, 54, 19f, 66f, 18f), Tower(4, 55, 18f, 72f, 16f) };
            for (int i = 0; i < 24; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, row = i / 2 % 2;
                Transform n = Node("Tower", Vector3.zero);
                bool fallen = i % 7 == 3;
                Raise(n, back[(i * 2 + i / 5) % 5], wall[i % 3], stone, iron, lamp, new Vector3(s * (45f + 24f * row + 5f * Hash(i, 14)), Sea - 44f + 12f * row + 14f * Hash(i, 15), 0f), 90f * (i % 4), fallen ? -s * 17f : 2f * (Hash(i, 16) - 0.5f), fallen ? 7f : 0f);
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 24f));
            }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Card(false, i, new Vector3(-40f + 80f * Hash(i, 18), Sea + 2.4f, i * Span / 12f), default, new Vector2(44f, 6f), 0.3f, t => Color.Lerp(t.Fog, t.Accent, 0.16f) * 1.3f);
        }

        // ---------------------------------------------------------------- the market

        const int Aisles = 12;
        const float Aisle = Span / Aisles, Low = -1.6f, High = 8.6f;

        async void Market()
        {
            Material iron = Solid(t => Color.Lerp(t.Rock, new Color(0.12f, 0.24f, 0.22f), 0.7f) * 0.7f, 0.08f), gold = Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.4f, 0.14f), 0.6f) * 0.6f, 0.1f), plank = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.2f, 0.12f), 0.6f) * 0.6f, 0.08f, Surface.Sand, 9f),
                plaster = Finish.On(Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.38f, 0.28f), 0.4f) * 0.5f, 0.08f, Surface.Sand, 26f), Finish.Kind.Concrete, 0.1f, 0.8f), glass = Solid(t => Color.Lerp(t.Fog, new Color(0.4f, 0.22f, 0.26f), 0.4f) * 0.9f, 0.3f), lamp = Shine(t => t.Accent * 1.25f), window = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.5f, 0.3f), 0.3f) * 0.62f), blind = Solid(t => t.Rock * 0.16f, 0.04f),
                stripe = Solid(t => new Color(0.5f, 0.42f, 0.34f), 0.1f), dye = Solid(t => new Color(0.32f, 0.09f, 0.08f), 0.1f), green = Solid(t => new Color(0.1f, 0.24f, 0.2f), 0.1f), foam = Solid(t => Color.Lerp(t.Fog, new Color(0.7f, 0.62f, 0.5f), 0.36f), 0.14f), coat = Solid(t => t.Rock * 0.36f, 0.07f), hull = Solid(t => new Color(0.24f, 0.17f, 0.12f), 0.09f, Surface.Hide, 5f);
            iron.SetFloat("_Smoothness", 0.6f);
            gold.SetFloat("_Smoothness", 0.7f);
            Flood(t => Color.Lerp(t.Fog, new Color(0.1f, 0.12f, 0.12f), 0.5f) * 0.7f);
            // One bay of the right-hand side, twice over with different shops.
            var side = new List<KeyValuePair<Material, Mesh>>[3];
            for (int kind = 0; kind < 3; kind++)
            {
                await Slices.Breath;
                var by = new Dictionary<Material, Sculpt>();
                Sculpt Of(Material m) { if (!by.TryGetValue(m, out Sculpt s)) by[m] = s = new Sculpt(); return s; }
                const float x = 17.4f, wall = 27f, half = Aisle * 0.5f;
                // The column: base under the water, a fluted shaft in two storeys, capitals, and brackets that spread to the beams.
                Of(iron).Tube(new[] { new Vector3(x, Sea - 4f, -half), new Vector3(x, Low - 1.6f, -half), new Vector3(x, Low - 0.6f, -half), new Vector3(x, Low, -half) }, new[] { 0.72f, 0.6f, 1.05f, 1.15f }, 10).Tube(new[] { new Vector3(x, Low, -half), new Vector3(x, High - 1.6f, -half), new Vector3(x, High - 0.6f, -half), new Vector3(x, High, -half) }, new[] { 0.56f, 0.46f, 0.9f, 1f }, 10).Tube(new[] { new Vector3(x, High, -half), new Vector3(x, 17.4f, -half), new Vector3(x, 18.6f, -half) }, new[] { 0.46f, 0.4f, 0.9f }, 10);
                Of(gold).Lump(new Vector3(x, Low - 0.7f, -half), new Vector3(1.2f, 0.3f, 1.2f), Quaternion.identity, 0f, 10, 5).Lump(new Vector3(x, High - 0.7f, -half), new Vector3(1.05f, 0.26f, 1.05f), Quaternion.identity, 0f, 10, 5);
                foreach (float y in new[] { Low, High, 19f })
                {
                    for (int e = -1; e <= 1; e += 2)
                    {
                        // Pierced spandrels: an arc from each column to the middle of the beam over it.
                        Vector3 last = default;
                        for (int i = 0; i <= 6; i++) { float a = i / 6f * Mathf.PI * 0.5f; var p = new Vector3(x, y - 0.5f - 4f * (1f - Mathf.Sin(a)), e * (half - 6f * (1f - Mathf.Cos(a)))); if (i > 0) Of(iron).Beam(last, p, 0.26f); last = p; if (i > 0 && i < 6) Of(iron).Beam(p, new Vector3(x, y - 0.4f, p.z), 0.12f); }
                    }
                    Of(iron).Box(new Vector3(x, y - 0.2f, 0f), new Vector3(0.7f, 0.7f, Aisle)).Box(new Vector3((x + wall) * 0.5f, y - 0.4f, -half), new Vector3(wall - x, 0.8f, 0.5f));
                }
                foreach (float y in new[] { Low, High })
                {
                    Of(plank).Box(new Vector3((x + wall) * 0.5f + 0.2f, y + 0.05f, 0f), new Vector3(wall - x + 0.6f, 0.3f, Aisle));
                    Of(gold).Box(new Vector3(x - 0.1f, y + 1.5f, 0f), new Vector3(0.18f, 0.14f, Aisle));
                    for (int i = 0; i < 16; i++) Of(iron).Beam(new Vector3(x - 0.1f, y + 0.2f, -half + (i + 0.5f) * Aisle / 16f), new Vector3(x - 0.1f, y + 1.5f, -half + (i + 0.5f) * Aisle / 16f), 0.08f);
                    // Two shops to a bay on each floor: door, window with its goods showing dark against the light, awning, hanging lamp.
                    for (int i = 0; i < 2; i++)
                    {
                        float z = (i - 0.5f) * Aisle * 0.5f;
                        int seed = kind * 8 + i + (y > 0f ? 4 : 0);
                        bool open = Hash(seed, 30) > 0.24f;
                        Of(open ? window : blind).Box(new Vector3(wall - 0.05f, y + 2.7f, z + 0.8f), new Vector3(0.2f, 3.2f, 4.2f)).Box(new Vector3(wall - 0.05f, y + 2.2f, z - 2.6f), new Vector3(0.2f, 4f, 1.5f));
                        Of(plank).Box(new Vector3(wall - 0.3f, y + 0.8f, z + 0.8f), new Vector3(0.8f, 1f, 4.8f)).Box(new Vector3(wall - 0.2f, y + 4.6f, z), new Vector3(0.6f, 0.7f, 7.4f));
                        for (int k = 0; k < 4; k++) Of(plank).Box(new Vector3(wall - 0.25f, y + 2.7f, z - 1.4f + k * 1.45f), new Vector3(0.3f, 3.4f, 0.16f));
                        if (open) for (int k = 0; k < 5; k++) Of(coat).Lump(new Vector3(wall - 0.3f, y + 1.5f + 0.3f * Hash(k, seed + 31), z - 0.9f + k * 0.8f), new Vector3(0.2f, 0.2f + 0.4f * Hash(k, seed + 32), 0.26f), Quaternion.identity, 0.1f, 6, 4);
                        for (int k = 0; k < 6; k++) Of(k % 2 == 0 ? stripe : seed % 2 == 0 ? dye : green).Sheet(new Vector3(wall - 0.2f, y + 5.3f, z - 3.4f + k * 1.13f), new Vector3(wall - 0.2f, y + 5.3f, z - 2.27f + k * 1.13f), new Vector3(wall - 3.4f, y + 4.2f, z - 2.27f + k * 1.13f), new Vector3(wall - 3.4f, y + 4.2f, z - 3.4f + k * 1.13f));
                        Of(iron).Beam(new Vector3(wall - 4f, y + 9f, z), new Vector3(wall - 4f, y + 6.6f, z), 0.07f);
                        Of(lamp).Lump(new Vector3(wall - 4f, y + 6.2f, z), new Vector3(0.4f, 0.5f, 0.4f), Quaternion.identity, 0f, 8, 5);
                    }
                }
                Of(plaster).Face(new Vector3(wall, Sea - 5f, -half), new Vector3(wall, Sea - 5f, half), new Vector3(wall, 19f, half), new Vector3(wall, 19f, -half), Vector3.left);
                Of(plaster).Box(new Vector3(wall - 0.4f, 4f, -half), new Vector3(1f, 40f, 1.6f));
                // The people who have moved up out of it.
                for (int i = 0; i < 4; i++) if (Hash(i, kind + 33) > 0.3f) Bearer(Of(coat), Of(lamp), new Vector3(x + 1.6f, (i % 2 == 0 ? Low : High) + 0.2f, -6f + 3.6f * i), -90f, kind * 7 + i);
                // What is left of the stalls below: poles, a cloth sagging into the water, crates and barrels against the columns.
                for (int k = 0; k < 4; k++) Of(plank).Beam(new Vector3(19f + 3.4f * (k / 2), Sea - 2f, -3f + 5f * (k % 2)), new Vector3(19f + 3.4f * (k / 2), -6f + 0.6f * (k / 2), -3f + 5f * (k % 2)), 0.2f);
                Of(kind == 0 ? dye : kind == 1 ? stripe : green).Sheet(new Vector3(18.8f, -6f, -3.2f), new Vector3(18.8f, -6f, 2.2f), new Vector3(22.6f, -5.4f, 2.2f), new Vector3(22.6f, -5.4f, -3.2f)).Sheet(new Vector3(18.8f, -6f, -3.2f), new Vector3(18.8f, -6f, 2.2f), new Vector3(18.4f, -8f - kind, 2.4f), new Vector3(18.4f, -7.2f, -3.2f));
                for (int k = 0; k < 5; k++) Of(plank).Box(new Vector3(19f + 1.3f * k, Sea + 0.3f, 5f + 1.2f * Hash(k, kind + 34)), new Vector3(1.2f, 1f, 1.2f), Quaternion.Euler(20f * Hash(k, 35), 70f * Hash(k, kind + 36), 20f * Hash(k, 37)));
                Lap(Of(foam), new Vector3(wall - 0.3f, Sea + 0.1f, -half), new Vector3(wall - 0.3f, Sea + 0.1f, half), kind + 38);
                for (int k = 0; k < 5; k++) Of(foam).Lump(new Vector3(x + 0.9f * Mathf.Cos(k * 1.26f), Sea + 0.1f, -half + 0.9f * Mathf.Sin(k * 1.26f)), new Vector3(0.5f, 0.14f, 0.5f), Quaternion.identity, 0.19f, 6, 3);
                side[kind] = new List<KeyValuePair<Material, Mesh>>();
                foreach (var kv in by) side[kind].Add(new KeyValuePair<Material, Mesh>(kv.Key, kv.Value.Done("market bay")));
            }
            await Slices.Breath;
            for (int i = 0; i < Aisles; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Transform n = Node("Market Bay", Vector3.zero);
                    foreach (var p in side[(i * 2 + (s > 0 ? 1 : 0) + i / 3) % 3]) Part(n, "Bay", p.Value, p.Key, Vector3.zero, Vector3.zero, Vector3.one);
                    n.localRotation = Quaternion.Euler(0f, s > 0 ? 0f : 180f, 0f);
                    Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Aisle)));
                    for (int f = 0; f < 2; f++) Card(true, 0, new Vector3(s * 23f, (f == 0 ? Low : High) + 4.6f, (i + 0.5f) * Aisle), default, new Vector2(17f, 12f), 0.24f, t => t.Accent);
                    Card(true, 0, new Vector3(s * 13f, Sea + 0.7f, (i + 0.5f) * Aisle), new Vector3(90f, 0f, 0f), new Vector2(12f, 15f), 0.14f, t => t.Accent);
                }
            // Over it all the iron and glass: an arched truss to every bay, and the panes between, some gone.
            var truss = new Sculpt();
            var hung = new Sculpt();
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                Vector3 P(int k, float r) { float a = Mathf.PI * k / 14f; return new Vector3(Mathf.Cos(a) * (17.4f + r), 18.6f + Mathf.Sin(a) * (11f + r), 0f); }
                truss.Beam(P(i, 0f), P(i + 1, 0f), 0.4f).Beam(P(i, 2f), P(i + 1, 2f), 0.5f).Beam(P(i, i % 2 * 2f), P(i + 1, (i + 1) % 2 * 2f), 0.24f).Beam(P(i, 0f), P(i, 2f), 0.2f);
            }
            truss.Beam(new Vector3(-17.4f, 19f, 0f), new Vector3(17.4f, 19f, 0f), 0.16f).Beam(new Vector3(0f, 30f, 0f), new Vector3(0f, 19f, 0f), 0.14f);
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) { truss.Beam(new Vector3(e * 9f, 26.4f, 0f), new Vector3(e * 9f, 19.4f, 0f), 0.1f); hung.Lathe(new[] { new Vector2(0.2f, 19.6f), new Vector2(1.5f, 18.6f), new Vector2(1.4f, 18.4f), new Vector2(0f, 18.7f) }, 12, new Vector3(e * 9f, 0f, 0f), Quaternion.identity); }
            await Slices.Breath;
            Mesh ironwork = truss.Done("market truss"), shades = hung.Done("market lamps");
            for (int i = 0; i < Aisles; i++)
            {
                await Slices.Breath;
                Transform n = Node("Truss", Vector3.zero);
                Part(n, "Truss", ironwork, iron, Vector3.zero, Vector3.zero, Vector3.one);
                Part(n, "Lamps", shades, lamp, Vector3.zero, Vector3.zero, Vector3.one);
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.02f) * Aisle)));
                for (int e = -1; e <= 1; e += 2) Card(true, 0, new Vector3(e * 9f, 18.4f, i * Aisle), default, new Vector2(11f, 8f), 0.22f, t => t.Accent);
            }
            await Slices.Breath;
            Loft("Glass Roof", Span / 4f, 12, r => { var p = new Vector2[15]; for (int k = 0; k < 15; k++) { float a = Mathf.PI * k / 14f; p[k] = new Vector2(Mathf.Cos(a) * 28f, 18.8f + Mathf.Sin(a) * 13.6f); } return p; }, new[] { glass, plaster, iron }, (r, e) => e == 0 || e == 13 ? 1 : Hash(r * 14 + e, 39) < 0.07f ? 2 : 0, 1f);
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                Transform n = Node("Punt", Vector3.zero);
                float s = i % 2 * 2f - 1f;
                Boat(Afloat(n, new Vector3(s * 14.8f, Sea + 0.2f, 0f), i * 1.7f, 0.2f), i, hull, plank, lamp);
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.7f) * Span / 7f)));
            }
        }

        // ---------------------------------------------------------------- the fall

        async void Fall()
        {
            Material[] wall = { Rooms(t => t.Rock * 0.5f, new Color(0.5f, 0.9f, 0.85f), 10f, 0.05f), Rooms(t => Color.Lerp(t.Rock, new Color(0.16f, 0.24f, 0.3f), 0.5f) * 0.5f, new Color(1f, 0.68f, 0.36f), 12f, 0.05f) };
            Material stone = Concrete(0.5f), iron = Iron(0.36f), lamp = Shine(t => new Color(1.25f, 0.85f, 0.5f)), foam = Solid(t => Color.Lerp(t.Fog, new Color(0.62f, 0.8f, 0.82f), 0.45f), 0.18f), hull = Solid(t => new Color(0.3f, 0.14f, 0.11f), 0.09f, Surface.Plate, 7f), works = Solid(t => new Color(0.4f, 0.42f, 0.42f), 0.09f, Surface.Plate, 5f), house = Rooms(t => new Color(0.36f, 0.38f, 0.38f), new Color(1.2f, 0.8f, 0.45f), 4f);
            Material[] water = { Solid(t => new Color(0.05f, 0.15f, 0.18f), 0.16f), Solid(t => new Color(0.1f, 0.26f, 0.3f), 0.2f), Solid(t => new Color(0.26f, 0.44f, 0.47f), 0.24f) };
            await Slices.Breath;
            foreach (Material m in water) m.SetFloat("_Smoothness", 0.85f);
            Flood(t => Color.Lerp(t.Fog, new Color(0.03f, 0.12f, 0.15f), 0.5f) * 0.75f);
            // The sea overhead: long folds of it, the light of another day's surface coming through where it is thinnest.
            Material deep = Solid(t => Color.Lerp(t.Fog, new Color(0.03f, 0.17f, 0.22f), 0.6f) * 1.05f, 0.3f);
            deep.SetFloat("_Smoothness", 0.9f);
            const int rows = 26, across = 34;
            await Slices.Breath;
            Length[] over = Loft("Hung Sea", Span * 0.5f, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows;
                var o = new Vector2[across + 1];
                for (int i = 0; i <= across; i++)
                {
                    float k = i / (float)across * 2f - 1f, x = Mathf.Sign(k) * Mathf.Pow(Mathf.Abs(k), 1.3f) * 130f;
                    o[i] = new Vector2(x, Hung + 2.2f * Mathf.Sin(u * 2f + x * 0.07f) + 1.5f * Mathf.Sin(u * 5f - x * 0.13f) + 0.8f * Mathf.Sin(u * 7f + x * 0.31f) - 12f * Mathf.Pow(Mathf.Abs(k), 3f));
                }
                return o;
            }, new[] { deep }, (r, e) => 0, -1f, -4f);
            await Slices.Breath;
            Smooth(Array.ConvertAll(over, l => l.Mesh));
            // Falls between the towers: a rope of water that thins as it drops and opens again where it strikes.
            var falls = new Mesh[3][];
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                var parts = new[] { new Sculpt(), new Sculpt(), new Sculpt() };
                float r = 2.6f + 0.9f * k;
                for (int i = 0; i < 26; i++)
                {
                    float a = i * 2.4f, off = r * Mathf.Sqrt((i + 0.5f) / 26f), wide = 0.35f + 0.55f * Hash(i, k + 60);
                    var p = new Vector3[9];
                    var w = new float[9];
                    for (int j = 0; j < 9; j++) { float u = j / 8f, open = 1.6f - 1.1f * Mathf.Sin(Mathf.Min(1f, u * 1.4f) * Mathf.PI * 0.5f) + 1.3f * Mathf.Pow(u, 6f); p[j] = new Vector3(Mathf.Cos(a + u * 0.6f) * off * open, Mathf.Lerp(Hung + 3f, Sea - 0.4f, u), Mathf.Sin(a + u * 0.6f) * off * open); w[j] = wide * (1.1f - 0.3f * u + 0.24f * Mathf.Sin(u * 17f + i * 2f)); }
                    parts[i % 7 == 0 ? 2 : i % 2].Tube(p, w, 6);
                }
                for (int i = 0; i < 16; i++) { float a = i * Tunnel.TwoPi / 16f, d = r * (1.3f + 0.5f * Hash(i, k + 63)); parts[2].Lump(new Vector3(Mathf.Cos(a) * d, Sea + 0.4f, Mathf.Sin(a) * d), new Vector3(1.1f, 0.6f + 0.6f * Hash(i, k + 64), 1.1f), Quaternion.identity, 0.24f, 7, 4); }
                falls[k] = new Mesh[3];
                for (int m = 0; m < 3; m++) falls[k][m] = parts[m].Done("fall");
                Smooth(0.2f, falls[k]);
            }
            for (int i = 0; i < 11; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, z = (i + 0.4f) * Span / 11f, x = s * (24f + 13f * Hash(i, 65));
                Transform n = Node("Fall", Vector3.zero);
                for (int m = 0; m < 3; m++) Part(n, "Water", falls[i % 3][m], water[m], new Vector3(x, 0f, 0f), Vector3.zero, Vector3.one);
                Aim(Stream(n, new Vector3(0f, 0f, Back + z)));
                Card(false, i, new Vector3(x, Sea + 4f, z - 2f), default, new Vector2(24f, 13f), 0.46f, t => Color.Lerp(t.Fog, new Color(0.5f, 0.75f, 0.76f), 0.3f) * 1.25f, 1.1f);
                Card(false, i + 3, new Vector3(x, Hung - 3f, z - 2f), default, new Vector2(20f, 9f), 0.3f, t => t.Fog * 1.5f, 0.8f);
            }
            // The tall ones stand with their feet in one sea and their heads in the other.
            var tall = new[] { Tower(1, 71, 17f, 62f, 17f), Tower(2, 72, 16f, 58f, 16f), Tower(3, 73, 17f, 60f, 16f), Tower(0, 74, 17f, 46f, 17f), Tower(4, 75, 16f, 42f, 15f) };
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                int row = i / 2 % 3, k = (i * 3 + i / 4) % 5;
                bool leans = i % 9 == 4;
                float x = s * (27f + 21f * row + 4f * Hash(i, 66)), foot = Sea - 9f - 5f * Hash(i, 67);
                Transform n = Node("Tower", Vector3.zero);
                Raise(n, tall[k], wall[(i + row) % 2], stone, iron, lamp, new Vector3(x, foot, 0f), 90f * (i % 4), leans ? -s * 9f : 0f, 0f);
                if (row == 0) Again(Joint(n, new Vector3(x - s * 8.7f, Sea + 0.1f, 0f)), "far lap " + i % 4, foam, c => Lap(c, new Vector3(0f, 0f, -8f), new Vector3(0f, 0f, 8f), i % 4 + 68));
                if (row == 0) Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 26f))); else Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 26f));
            }
            // Ships still riding on it, masts down, their crews awake.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, z = (i + 0.8f) * Span / 6f, x = s * (15f + 17f * Hash(i, 69));
                Transform n = Node("Hung Ship", Vector3.zero);
                Float(n, i % 3 == 2 ? 1 : 0, hull, works, house, lamp, new Vector3(x, Hung - 0.6f, 0f), Quaternion.Euler(0f, 20f * (Hash(i, 70) - 0.5f) + (i % 4 == 1 ? 180f : 0f), 180f + 6f * s), 0.62f);
                Stream(n, new Vector3(0f, 0f, Back + z), default, 0.9f);
            }
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Card(false, i, new Vector3(-34f + 68f * Hash(i, 76), Sea + 2f, i * Span / 14f), default, new Vector2(40f, 6f), 0.3f, t => t.Fog * 1.5f);
            Rain(Shine(t => Color.Lerp(t.Fog, t.Accent, 0.3f) * 0.8f), 260, 0.2f, 10f);
        }

        // ---------------------------------------------------------------- the ways between

        static float Wall(float a, float side, float top, float foot) { float s = Mathf.Sin(a), c = Mathf.Abs(Mathf.Cos(a)); return Mathf.Min(side / Mathf.Max(0.02f, c), (s > 0f ? top : foot) / Mathf.Max(0.02f, Mathf.Abs(s))); }

        void Faced(Mesh[] made, Transform g, Material[] mats) { for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Wall", made[i], mats[i], Vector3.zero, Vector3.zero); }

        /// <summary>The market's front: one great arch in a stone gable, its keystones, its lamps, a balcony over it with people on it.</summary>
        async void MarketFront()
        {
            Transform g = Node("Market Front", Vector3.zero);
            Material stone = Finish.On(Solid(t => new Color(0.4f, 0.33f, 0.3f) * 0.85f, 0.09f, Surface.Sand, 24f), Finish.Kind.Ashlar, 0.1f, 0.8f), dressed = Solid(t => new Color(0.52f, 0.44f, 0.38f) * 0.8f, 0.09f), iron = Iron(0.4f), lamp = Shine(t => Oil * 1.25f), blind = Shine(t => Oil * 0.55f), coat = Solid(t => t.Rock * 0.36f, 0.07f);
            var mats = new[] { stone, dressed };
            await Slices.Breath;
            Faced(Bore((a, u) => 14.7f, a => Mathf.Max(16f, Wall(a, 48f, 27f + 7f * Mathf.Abs(Mathf.Sin(a)), 30f)), -4f, 4f, 72, 0f, 2, (a, r, face) => face == 0 || r < 18f ? 1 : 0), g, mats);
            Sculpt cut = new Sculpt(), bars = new Sculpt(), lights = new Sculpt(), panes = new Sculpt(), people = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                for (int k = 0; k <= 26; k++)
                {
                    float a = Mathf.PI * (-0.24f + 1.48f * k / 26f);
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    cut.Box(q * new Vector3(17.2f, 0f, 0f) + Vector3.forward * s * 4.5f, new Vector3(k == 13 ? 5.4f : 3.8f, 1.7f, k % 2 == 0 ? 1.7f : 1.3f), q);
                }
                foreach (float x in new[] { -44f, -31f, -22.5f, 22.5f, 31f, 44f }) cut.Box(new Vector3(x, 3f, s * 4.6f), new Vector3(2.6f, 46f, 1.4f)).Box(new Vector3(x, 25.4f, s * 4.8f), new Vector3(3.6f, 1.4f, 2f)).Box(new Vector3(x, -9.6f, s * 4.8f), new Vector3(3.4f, 3f, 1.8f));
                cut.Box(new Vector3(0f, 27f, s * 4.6f), new Vector3(98f, 1.8f, 2f)).Box(new Vector3(0f, 21.4f, s * 5.4f), new Vector3(40f, 0.8f, 3f));
                for (int e = -1; e <= 1; e += 2)
                    foreach (float x in new[] { 26.7f, 37.5f })
                        for (int f = 0; f < 3; f++) { (Hash(f, (int)x + e + 90) > 0.3f ? panes : bars).Box(new Vector3(e * x, -4f + 10f * f, s * 4.1f), new Vector3(4f, 6f, 0.3f)); cut.Box(new Vector3(e * x, -7.4f + 10f * f, s * 4.4f), new Vector3(5.4f, 0.7f, 1f)); bars.Box(new Vector3(e * x, -4f + 10f * f, s * 4.3f), new Vector3(0.2f, 6f, 0.2f)).Box(new Vector3(e * x, -3f + 10f * f, s * 4.3f), new Vector3(4f, 0.2f, 0.2f)); }
                for (int k = 0; k < 21; k++) bars.Beam(new Vector3(-20f + 2f * k, 21.8f, s * 6.7f), new Vector3(-20f + 2f * k, 23.2f, s * 6.7f), 0.12f);
                bars.Beam(new Vector3(-20f, 23.2f, s * 6.7f), new Vector3(20f, 23.2f, s * 6.7f), 0.2f);
                for (int k = 0; k < 6; k++) Bearer(people, lights, new Vector3(-14f + 5.4f * k, 21.8f, s * 5.8f), s > 0 ? 0f : 180f, k + 91);
                for (int e = -1; e <= 1; e += 2) { bars.Beam(new Vector3(e * 19.6f, 5f, s * 4f), new Vector3(e * 19.6f, 5f, s * 7f), 0.24f); lights.Lump(new Vector3(e * 19.6f, 4.1f, s * 7f), new Vector3(0.6f, 0.85f, 0.6f), Quaternion.identity, 0f, 9, 6); }
            }
            await Slices.Breath;
            Part(g, "Dressings", cut.Done("market dressings"), dressed, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Iron", bars.Done("market iron"), iron, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Lamps", lights.Done("market lights"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Panes", panes.Done("market panes"), blind, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "People", people.Done("market people"), coat, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>Where a ship came through the end of the hall: broken wall in three thicknesses, floors hanging off their rods.</summary>
        async void Breach()
        {
            Transform g = Node("Breach", Vector3.zero);
            Material stone = Finish.On(Solid(t => new Color(0.3f, 0.31f, 0.31f) * 0.8f, 0.08f, Surface.Sand, 20f), Finish.Kind.Ashlar, 0.1f, 0.8f), broken = Solid(t => new Color(0.42f, 0.4f, 0.38f) * 0.72f, 0.08f, Surface.Rock, 24f), iron = Iron(0.34f), foam = Solid(t => new Color(0.36f, 0.5f, 0.52f), 0.16f);
            await Slices.Breath;
            Faced(Bore((a, u) => 15f + 1.5f * Hash(Mathf.RoundToInt(a * 9.5f), 95) + 1.4f * Mathf.Abs(Mathf.Sin(a * 3f + 0.7f)) + 2.4f * u, a => 95f, -4f, 5f, 60, 1.6f, 2, (a, r, face) => face == 0 || r < 19f ? 1 : 0), g, new[] { stone, broken });
            Sculpt rubble = new Sculpt(), rods = new Sculpt(), lap = new Sculpt();
            for (int i = 0; i < 34; i++)
            {
                await Slices.Breath;
                float a = i * Tunnel.TwoPi / 34f + 0.1f * Hash(i, 96), r = 19.4f + 4f * Hash(i, 97), e = i % 2 * 2f - 1f;
                var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                rubble.Box(o * r + Vector3.forward * e * (5f + 1.6f * Hash(i, 98)), new Vector3(3f + 2f * Hash(i, 99), 2f + 1.4f * Hash(i, 100), 2.4f), Quaternion.Euler(30f * Hash(i, 101), 40f * Hash(i, 102), a * Mathf.Rad2Deg + 30f * Hash(i, 103)));
                Vector3 p = o * (r - 1f) + Vector3.forward * e * 5f;
                rods.Tube(new[] { p + o * 2f, p - o * 0.9f + Vector3.forward * e * 1.4f, p - o * 1.6f + Vector3.forward * e * 3.4f + Vector3.down * 0.6f }, new[] { 0.12f, 0.11f, 0f }, 5);
            }
            // The floors of the two galleries, cut off short.
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) foreach (float y in new[] { Low, High }) { rubble.Box(new Vector3(s * 22.6f, y, -7f), new Vector3(9f, 1f, 8f), Quaternion.Euler(6f, 0f, s * -5f)); for (int k = 0; k < 5; k++) rods.Tube(new[] { new Vector3(s * (18.6f + 1.8f * k), y, -3f), new Vector3(s * (18.6f + 1.8f * k), y - 0.4f, -0.6f), new Vector3(s * (18.6f + 1.8f * k), y - 1.6f, 0.4f) }, new[] { 0.12f, 0.12f, 0f }, 5); }
            Lap(lap, new Vector3(-30f, Sea + 0.1f, -4.6f), new Vector3(30f, Sea + 0.1f, -4.6f), 104);
            await Slices.Breath;
            Part(g, "Rubble", rubble.Done("breach rubble"), broken, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Rods", rods.Done("breach rods"), iron, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Lap", lap.Done("breach lap"), foam, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g);
        }
    }
}
