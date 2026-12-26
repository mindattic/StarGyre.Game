using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 82, Neon Mile (RSG-T273): one road through three parts of the city. The Strip, ten lanes in the rain between towers
    /// hung with signs, the dying star at the end of it; in through a stone front to the Galleria, where the road runs under a
    /// glass vault past four floors of lit shops; and out over the Lamp Bridge at first light, where the people who carry lamps
    /// for the dead stand along both sides to let you by. The bridge is pale, because the ship that waits there is black.
    /// </summary>
    public sealed class NeonMile : CityPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<NeonMile>(82);

        static readonly Color Pink = new Color(1f, 0.16f, 0.58f), Cyan = new Color(0.18f, 0.85f, 1f), Violet = new Color(0.55f, 0.28f, 1f), Gold = new Color(1f, 0.62f, 0.2f), Flame = new Color(1f, 0.72f, 0.36f);
        static readonly Color[] Neon = { Pink, Cyan, Violet, Gold };

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Strip", Build = Strip, Mark = DyingStar, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.2f, 0.18f, 0.33f); t.Accent = Cyan;
                    t.Fog = new Color(0.1f, 0.03f, 0.16f); t.Background = new Color(0.03f, 0.008f, 0.055f);
                    t.FogStart = 38f; t.FogEnd = 190f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.26f, Size = 28f, Tint = 0.3f, From = 195f, To = 345f }
            },
            new District
            {
                Name = "The Galleria", From = 0.3f, Gate = StoneFront, Build = Galleria, Mark = RoseWindow, Up = 0f, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.33f, 0.25f); t.Accent = Gold;
                    t.Fog = new Color(0.21f, 0.105f, 0.075f); t.Background = new Color(0.07f, 0.03f, 0.035f);
                    t.FogStart = 42f; t.FogEnd = 185f;
                },
                Air = new Surrounds.Place { Banks = 12, Thick = 0.12f, Size = 22f, Tint = 0.3f, From = 200f, To = 340f }
            },
            new District
            {
                Name = "The Lamp Bridge", From = 0.62f, Gate = Bridgehead, Build = LampBridge, Mark = Assize, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.5f, 0.46f, 0.55f); t.Accent = Flame;
                    t.Fog = new Color(0.4f, 0.29f, 0.37f); t.Background = new Color(0.27f, 0.2f, 0.32f);
                    t.FogStart = 30f; t.FogEnd = 175f;
                },
                Air = new Surrounds.Place { Banks = 44, Thick = 0.3f, Size = 36f, Pale = 0.3f, Tint = 0.1f, From = 190f, To = 350f }
            }
        };

        // ---------------------------------------------------------------- the road

        /// <summary>The road's deck, 19 below the lane: its wet surface, its edges, and whatever its sides rise into.</summary>
        void Road(float half, Material tar, Material edge, Material dash, Material kerb)
        {
            const float y = Street;
            Loft("Road", Span * 0.25f, 4, r => new[] { new Vector2(half, y), new Vector2(half * 0.33f, y + 0.12f), new Vector2(-half * 0.33f, y + 0.12f), new Vector2(-half, y) }, new[] { tar }, (r, e) => 0, -1f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * half;
                Loft("Road Edge", Span * 0.25f, 4, r => new[] { new Vector2(x, y), new Vector2(x, y + 1.5f), new Vector2(x + s * 0.8f, y + 1.7f), new Vector2(x + s * 1.2f, y - 3f), new Vector2(x - s * 3f, y - 4.4f) }, new[] { edge }, (r, e) => 0, s);
            }
            Transform n = Node("Road Lines", Vector3.zero);
            const float period = Span / 10f;
            Put(n, "Dashes", dash, s => { for (int k = -4; k <= 4; k++) if (k != 0) s.Box(new Vector3(k * half * 0.2f, y + 0.24f, period * 0.25f), new Vector3(0.3f, 0.06f, period * 0.32f)); });
            Put(n, "Kerb Lights", kerb, s => { for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * (half - 0.12f), y + 1f, period * 0.5f), new Vector3(0.14f, 0.24f, period * 0.86f)).Box(new Vector3(e * 0.5f, y + 0.28f, period * 0.5f), new Vector3(0.2f, 0.1f, period)); });
            Strew(n, period);
        }

        void Traffic(int cars, float low, float high, Color paint, float over)
        {
            Material[] body = { Solid(t => paint * 0.5f, 0.1f, Surface.Plate, 3f), Solid(t => new Color(0.3f, 0.07f, 0.1f), 0.1f, Surface.Plate, 3f), Solid(t => new Color(0.32f, 0.3f, 0.28f), 0.1f, Surface.Plate, 3f) };
            Material glass = Solid(t => new Color(0.03f, 0.04f, 0.06f), 0.05f), head = Shine(t => new Color(1f, 0.95f, 0.85f) * 1.5f), tail = Shine(t => new Color(1f, 0.1f, 0.12f) * 1.5f);
            for (int i = 0; i < cars; i++)
            {
                bool toward = i % 2 == 0, up = i % 5 < over * 5f;
                float x = (toward ? -1f : 1f) * (up ? 2f + 9f * Hash(i, 20) : 2.4f + (i / 2 % 4) * 3.8f);
                Drive(i % 4 == 3 ? 1 : 0, body[i % 3], glass, head, tail, new Vector3(x, up ? high + 3f * Hash(i, 21) : low + 0.4f * Hash(i, 22), Back + (i + Hash(i, 23)) * Span / cars), toward, toward ? 1.5f + 0.3f * Hash(i, 24) : 0.4f + 0.25f * Hash(i, 25), 1.15f);
            }
        }

        // ---------------------------------------------------------------- the Strip

        async void Strip()
        {
            Material[] wall = { Rooms(t => t.Rock * 0.5f, Warm, 13f), Rooms(t => t.Rock * new Color(0.4f, 0.55f, 0.6f), Cold, 15f), Rooms(t => t.Rock * new Color(0.62f, 0.42f, 0.55f), Rose, 11f) };
            Material stone = Concrete(0.62f), iron = Iron(0.55f), dark = Iron(0.26f), tar = Solid(t => new Color(0.05f, 0.045f, 0.085f), 0.08f, Surface.Plate, 12f), shade = Solid(t => t.Rock * 0.3f, 0.06f, Surface.Plate, 6f);
            Material[] neon = Array.ConvertAll(Neon, c => Shine(t => c * 1.7f)), dim = Array.ConvertAll(Neon, c => Shine(t => c * 0.8f));
            Road(22f, tar, stone, Shine(t => new Color(0.7f, 0.75f, 0.9f) * 0.8f), neon[0]);
            Traffic(26, Street + 1.3f, 16f, new Color(0.2f, 0.24f, 0.5f), 0.3f);

            // Ground floors: shops in a row under their awnings, the pavement before them, a terrace on top.
            for (int i = 0; i < 24; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform n = Node("Shops", Vector3.zero);
                const float deep = Span / 12f - 0.6f;
                Put(n, "Front", shade, k =>
                {
                    k.Box(new Vector3(s * 33f, Street + 5.4f, 0f), new Vector3(12f, 12f, deep)).Box(new Vector3(s * 32.6f, Street + 12f, 0f), new Vector3(14f, 1f, deep + 0.4f));
                });
                Put(n, "Piers", stone, k =>
                {
                    for (int c = 0; c < 4; c++) k.Box(new Vector3(s * 26.6f, Street + 5.6f, (c - 1.5f) * deep * 0.31f), new Vector3(1.1f, 11.8f, 1.02f));
                    k.Box(new Vector3(s * 26.5f, Street + 8.2f, 0f), new Vector3(0.8f, 0.5f, deep)).Box(new Vector3(s * 25.7f, Street + 13.2f, 0f), new Vector3(0.3f, 1f, deep));
                });
                Put(n, "Panes", dim[(i / 2 + i % 2) % 4], k => { for (int c = 0; c < 3; c++) if (Hash(i + c, 30) > 0.2f) k.Box(new Vector3(s * 26.85f, Street + 3.4f, (c - 1f) * deep * 0.31f), new Vector3(0.24f, 4.6f, deep * 0.23f)); });
                Put(n, "Upper Panes", dim[(i / 2 + 3 * (i % 2) + 2) % 4], k => { for (int c = 0; c < 3; c++) if (Hash(i + c, 29) > 0.45f) k.Box(new Vector3(s * 26.85f, Street + 10f, (c - 1f) * deep * 0.31f), new Vector3(0.24f, 1.7f, deep * 0.23f)); });
                Put(n, "Awnings", i % 3 == 0 ? Felt(t => new Color(0.36f, 0.07f, 0.16f), 0.12f, 4f) : shade, k =>
                {
                    for (int c = 0; c < 3; c++) { float z = (c - 1f) * deep * 0.31f, w = deep * 0.14f; k.Sheet(new Vector3(s * 26.9f, Street + 7.2f, z - w), new Vector3(s * 26.9f, Street + 7.2f, z + w), new Vector3(s * 23.6f, Street + 5.7f, z + w), new Vector3(s * 23.6f, Street + 5.7f, z - w)); }
                });
                // Cables and lamps strung along, and a stair or two up to the terrace.
                Put(n, "Wires", dark, k => { Cable(k, new Vector3(s * 24.4f, Street + 11f, -deep * 0.5f), new Vector3(s * 24.4f, Street + 11f, deep * 0.5f), 1.8f, 0.09f); k.Beam(new Vector3(s * 24.4f, Street, -deep * 0.5f), new Vector3(s * 24.4f, Street + 11.4f, -deep * 0.5f), 0.26f); });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f) * Span / 12f)));
            }
            // Towers on the terraces, and a second rank behind them, taller.
            string[] words = { "HOTEL", "LAMPS", "NOODLES", "OPEN", "ROOMS", "REPAIR", "CREDIT", "BAR 9", "PARTS", "LUCK", "TEA", "DOCTOR" };
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, w = 13f + 3f * (i % 3), h = 40f + 9f * (i * 7 % 5);
                int kind = i * 3 % 5;
                Transform n = Node("Tower", Vector3.zero);
                Raise(n, Tower(kind, i % 4, w, h, 15f), wall[i % 3], stone, iron, neon[i % 4], new Vector3(s * (28.6f + w * 0.5f), Street + 12f, 0f), s > 0f ? 180f : 0f);
                string word = words[i * 5 % words.Length];
                if (i % 5 != 4) Sign(n, word, new Vector3(s * 25.45f, 3f + word.Length * 2.6f + 8f * Hash(i, 31), -5.62f), 0.56f, dark, neon[(i + 1) % 4]);
                if (i % 4 == 1) Board(n, words[(i + 3) % words.Length], new Vector3(s * 34f, 26f + 9f * Hash(i, 32), -9f), 0.6f, dark, neon[(i + 2) % 4]);
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.25f + 0.5f * (i % 2)) * Span / 10f)));
            }
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, h = 74f + 12f * (i * 3 % 4);
                Transform n = Node("Tower Behind", Vector3.zero);
                Raise(n, Tower(i % 5, 5, 22f, h, 22f), wall[(i + 1) % 3], shade, dark, neon[(i + 2) % 4], new Vector3(s * (62f + 8f * Hash(i, 33)), -24f, 0f));
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.4f + 0.4f * (i % 2)) * Span / 7f)));
            }
            // Glazed bridges from terrace to terrace, high over the road.
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                Transform n = Node("Skybridge", Vector3.zero);
                float y = 23f + 5f * (i % 3), tilt = i % 2 == 0 ? 3f : -2f;
                Put(n, "Glazing", wall[i % 2], k => k.Box(new Vector3(0f, y + 2.6f, 0f), new Vector3(62f, 3.4f, 5f)));
                Put(n, "Frame", iron, k =>
                {
                    k.Box(new Vector3(0f, y + 0.5f, 0f), new Vector3(62f, 0.8f, 5.8f)).Box(new Vector3(0f, y + 4.7f, 0f), new Vector3(62f, 0.8f, 5.8f));
                    for (int c = 0; c < 13; c++) for (int f = -1; f <= 1; f += 2) k.Beam(new Vector3((c - 6f) * 4.8f, y + 0.6f, f * 2.75f), new Vector3((c - 6f + (c % 2 == 0 ? 0.9f : -0.9f)) * 4.8f, y + 4.6f, f * 2.75f), 0.3f);
                });
                Put(n, "Underlights", dim[(i + 1) % 4], k => { for (int f = -1; f <= 1; f += 2) k.Box(new Vector3(0f, y - 0.06f, f * 2.5f), new Vector3(46f, 0.16f, 0.24f)); });
                n.localRotation = Quaternion.Euler(0f, tilt * 3f, tilt);
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.15f) * Span / 5f)));
            }
            Rain(Shine(t => Color.Lerp(t.Fog, new Color(0.6f, 0.75f, 1f), 0.45f)), 420, 0.5f, 22f);
        }

        /// <summary>The star that is dying over the city, cut across by the towers at the end of the road.</summary>
        Transform DyingStar()
        {
            Transform end = Node("The Dying Star", Vector3.zero);
            const float r = 27f;
            Material[] heat = new Material[7];
            for (int i = 0; i < heat.Length; i++) { float u = i / 6f; heat[i] = Distant(t => Color.Lerp(new Color(0.4f, 0.05f, 0.13f), new Color(1.15f, 0.46f, 0.2f), u)); }
            var kits = new Sculpt[heat.Length];
            // A round of rows and wedges: it cools toward the limb and the foot, and is mottled.
            for (int row = 0; row < 9; row++)
                for (int k = 0; k < 44; k++)
                {
                    Vector3 P(int a, int b) { float q = Mathf.Sin((a) / 9f * Mathf.PI * 0.5f) * r; return Around(b * Tunnel.TwoPi / 44f, q, 6f); }
                    Vector3 m = (P(row, k) + P(row + 1, k + 1)) * 0.5f;
                    int h = Mathf.Clamp(Mathf.RoundToInt(6.3f - row * 0.36f - 1.6f * Mathf.InverseLerp(6f, -r, m.y) * 1.6f + 1.5f * (Mathf.PerlinNoise(m.x * 0.13f + 9f, m.y * 0.4f + 5f) - 0.5f)), 0, 6);
                    (kits[h] ??= new Sculpt()).Face(P(row, k), P(row + 1, k), P(row + 1, k + 1), P(row, k + 1), Vector3.back);
                }
            for (int h = 0; h < kits.Length; h++) if (kits[h] != null) Part(end, "Star", kits[h].Done("star"), heat[h], new Vector3(0f, 9f, 0f), Vector3.zero, Vector3.one);
            Material[] tone = Far(t => new Color(0.5f, 0.2f, 0.42f));
            var city = new Sculpt();
            for (int i = 0; i < 26; i++)
            {
                float x = (i - 12.5f) * 6.4f, side = Mathf.Abs(x), w = 2.2f + 1.6f * Hash(i, 34), h = 12f + 14f * Hash(i, 35) + (side < 26f ? 0f : 26f * Hash(i, 36) + 12f);
                if (side < 5f) continue;
                city.Pier(new Vector3(x, -30f, -3f - 2f * Hash(i, 37)), new[] { new Vector3(0f, w, 2f), new Vector3(h * 0.7f, w, 2f), new Vector3(h * 0.7f, w * 0.65f, 1.5f), new Vector3(h, w * 0.65f, 1.5f) }, 0.5f, Quaternion.identity).Beam(new Vector3(x, h - 30f, -4f), new Vector3(x, h - 24f + 5f * Hash(i, 38), -4f), 0.35f);
            }
            // Two that stand apart, joined at the shoulder: the head of the Mile.
            for (int e = -1; e <= 1; e += 2)
                city.Pier(new Vector3(e * 11.5f, -30f, -9f), new[] { new Vector3(0f, 4.6f, 3f), new Vector3(30f, 4f, 3f), new Vector3(30f, 3.2f, 2.6f), new Vector3(52f, 2.4f, 2.4f), new Vector3(66f, 0.4f, 0.6f) }, 1f, Quaternion.identity);
            city.Box(new Vector3(0f, 2f, -9f), new Vector3(20f, 3f, 2f)).Box(new Vector3(0f, 13f, -9f), new Vector3(19f, 1.4f, 2f));
            Relief(end, city.Done("star city"), tone, new Vector3(0.1f, 0.6f, 0.35f), 0.1f);
            Material lit = Distant(t => Pink * 1.4f), cold = Distant(t => Cyan * 1.2f);
            Put(end, "Far Signs", lit, s => { for (int i = 0; i < 16; i++) { float x = (i - 7.5f) * 9.7f; s.Box(new Vector3(x, -14f + 16f * Hash(i, 39), -7f), new Vector3(0.6f, 3f + 5f * Hash(i, 40), 0.3f)); } });
            Put(end, "Far Bridge Lamps", cold, s => { for (int i = 0; i < 9; i++) s.Box(new Vector3((i - 4f) * 2f, 2f, -10.3f), new Vector3(0.7f, 0.7f, 0.2f)); });
            Veil air = Before(end);
            air.Glow(new Vector3(0f, 9f, 10f), new Vector3(112f, 112f, 1f), t => new Color(0.5f, 0.09f, 0.12f) * 0.55f);
            return end;
        }

        // ---------------------------------------------------------------- the stone front

        /// <summary>The Galleria's front: four storeys of columns and lit arcades right across the Mile, with one great round-headed door.</summary>
        async void StoneFront()
        {
            Transform g = Node("Stone Front", Vector3.zero);
            Material stone = Solid(t => t.Rock * 0.8f, 0.1f, Surface.Stone, 9f), pale = Worn(t => t.Rock * 1.25f, 0.12f, 8f), rooms = Rooms(t => t.Rock * 0.42f, Warm, 9f), gold = Shine(t => Gold * 1.6f), dark = Iron(0.3f);
            // A square front round the door, which is round over the road and straight-sided below it.
            float Door(float a, float u) => Mathf.Sin(a) > 0f ? 17.4f : Mathf.Min(17.4f / Mathf.Max(0.2f, Mathf.Abs(Mathf.Cos(a))), 19.8f / Mathf.Max(0.05f, -Mathf.Sin(a)));
            await Slices.Breath;
            Mesh[] m = Bore(Door, a => Builder.Edge(a, 84f, 58f, 24f), 0f, 18f, 72, 0f, 2, (a, r, face) => face == 0 ? 1 : 0);
            Part(g, "Front", m[0], stone, Vector3.zero, Vector3.zero, Vector3.one); Part(g, "Door", m[1], pale, Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Front Edge", Builder.Rim(a => Builder.Edge(a, 84f, 58f, 24f), 0f, 18f, 72), stone, Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Mouldings", pale, s =>
            {
                for (int ring = 0; ring < 3; ring++)
                {
                    var path = new Vector3[25];
                    for (int k = 0; k < 25; k++) { float a = Mathf.Lerp(-0.2f, Mathf.PI + 0.2f, k / 24f), r = 18.6f + ring * 1.42f; path[k] = k == 0 || k == 24 ? new Vector3((k == 0 ? 1f : -1f) * r, Street, -0.5f - ring * 0.7f) : Around(Mathf.Lerp(0f, Mathf.PI, (k - 1) / 22f), r, -0.5f - ring * 0.7f); }
                    for (int k = 0; k < 24; k++) s.Beam(path[k], path[k + 1], 1.2f);
                }
                // Columns by twos, a cornice to every storey, figures standing along the top.
                for (int e = -1; e <= 1; e += 2)
                {
                    for (int c = 0; c < 6; c++)
                    {
                        float x = e * (26f + c / 2 * 18f + c % 2 * 3.6f);
                        s.Tube(new[] { new Vector3(x, Street, -2.6f), new Vector3(x, Street + 2f, -2.6f), new Vector3(x, Street + 2.2f, -2.6f), new Vector3(x, 14f, -2.6f), new Vector3(x, 16f, -2.6f) }, new[] { 1.9f, 1.9f, 1.3f, 1.1f, 1.8f }, 10);
                        if (c % 2 == 0) s.Pier(new Vector3(x + e * 1.8f, 38f, -2f), new[] { new Vector3(0f, 1.6f, 1.6f), new Vector3(2.5f, 1.6f, 1.6f), new Vector3(2.5f, 1f, 0.9f), new Vector3(7f, 0.7f, 0.6f), new Vector3(8.6f, 1.2f, 0.7f), new Vector3(9.4f, 0.4f, 0.4f), new Vector3(10.6f, 0.5f, 0.5f) }, 0.4f, Quaternion.identity);
                    }
                    s.Box(new Vector3(e * 53f, 17.4f, -2f), new Vector3(62f, 2.4f, 4.6f)).Box(new Vector3(e * 53f, 19f, -2.6f), new Vector3(62f, 0.8f, 6f));
                }
                s.Box(new Vector3(0f, 36f, -1.6f), new Vector3(168f, 2.2f, 4f)).Box(new Vector3(0f, 37.5f, -2.2f), new Vector3(170f, 0.9f, 5.4f));
                s.Lump(new Vector3(0f, 21.2f, -2.4f), new Vector3(2.4f, 3.4f, 1.6f), Quaternion.identity, 0.05f, 8, 6);
            });
            Put(g, "Rooms", rooms, s => { for (int e = -1; e <= 1; e += 2) for (int c = 0; c < 3; c++) s.Box(new Vector3(e * (36.5f + c * 18f), -3f, -0.5f), new Vector3(10f, 28f, 1.6f)).Box(new Vector3(e * (36.5f + c * 18f), 27f, -0.5f), new Vector3(11f, 13f, 1.6f)); });
            Board(g, "GALLERIA", new Vector3(0f, 28.6f, -3.4f), 0.92f, dark, gold);
            Put(g, "Door Lamps", gold, s => { for (int k = 0; k < 15; k++) s.Lump(Around(Mathf.PI * (k + 0.5f) / 15f, 17.9f, -1.6f), Vector3.one * 0.42f, Quaternion.identity, 0f, 6, 4); });
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the Galleria

        const float Bay = Span / 11f;

        async void Galleria()
        {
            Material stone = Worn(t => t.Rock * 0.95f, 0.1f, 10f), shade = Solid(t => t.Rock * 0.42f, 0.07f, Surface.Stone, 8f), iron = Solid(t => new Color(0.1f, 0.17f, 0.15f), 0.1f, Surface.Plate, 4f), gild = Solid(t => new Color(0.6f, 0.4f, 0.14f), 0.16f, Surface.Plate, 3f);
            Material glass = Solid(t => Color.Lerp(t.Background, new Color(0.3f, 0.2f, 0.42f), 0.5f), 0.35f), pane = Solid(t => Color.Lerp(t.Background, new Color(0.5f, 0.27f, 0.36f), 0.5f), 0.4f), tar = Solid(t => t.Rock * 0.24f, 0.07f, Surface.Plate, 10f);
            Material[] shop = { Shine(t => new Color(1f, 0.66f, 0.3f) * 0.85f), Shine(t => new Color(1f, 0.5f, 0.42f) * 0.75f), Shine(t => new Color(0.5f, 0.9f, 0.85f) * 0.6f), Shine(t => new Color(1f, 0.8f, 0.5f) * 0.6f) };
            Material lamp = Shine(t => new Color(1f, 0.82f, 0.5f) * 1.6f);
            Road(21f, tar, stone, Shine(t => new Color(1f, 0.85f, 0.6f) * 0.6f), Shine(t => Gold * 1.1f));
            Traffic(16, Street + 1.3f, 15f, new Color(0.5f, 0.42f, 0.36f), 0f);

            // The walls step back floor by floor, each floor with its gallery; the vault springs from the last.
            float[] floor = { Street, -8f, 3f, 14f };
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                var line = new System.Collections.Generic.List<Vector2>();
                for (int f = 0; f < 4; f++)
                {
                    float back = 33f + f * 1.25f, lip = 26.5f + f * 0.9f;
                    line.Add(new Vector2(s * back, floor[f] + 0.5f));
                    line.Add(new Vector2(s * back, floor[f] + 9.4f));
                    if (f < 3) { line.Add(new Vector2(s * (lip + 0.9f), floor[f + 1] - 1.4f)); line.Add(new Vector2(s * lip, floor[f + 1] - 0.9f)); line.Add(new Vector2(s * lip, floor[f + 1] + 0.5f)); }
                }
                Vector2[] outline = line.ToArray();
                Loft("Galleries", Bay, 1, r => outline, new[] { shade, stone }, (r, e) => e % 5 == 0 ? 0 : 1, s);
            }
            const int arc = 12;
            Vector2 Vault(int i, float r) { float a = Mathf.Lerp(-0.08f, Mathf.PI + 0.08f, i / (float)arc); return new Vector2(Mathf.Cos(a) * r, 22f + Mathf.Sin(a) * r * 0.62f); }
            await Slices.Breath;
            Loft("Vault", Bay * 0.5f, 1, r => { var o = new Vector2[arc + 1]; for (int i = 0; i <= arc; i++) o[i] = Vault(i, 37.6f); return o; }, new[] { glass, pane }, (r, e) => e % 3 == 1 ? 1 : 0, 1f);

            // One bay of it: columns, balustrades, shopfronts, the vault's iron ribs.
            Transform n = Node("Bay", Vector3.zero);
            Put(n, "Ribs", iron, k =>
            {
                for (int i = 0; i < arc; i++)
                {
                    k.Beam((Vector3)Vault(i, 36.6f), (Vector3)Vault(i + 1, 36.6f), 1.1f);
                    Vector3 mid = new Vector3(0f, 0f, Bay * 0.5f);
                    k.Beam((Vector3)Vault(i, 37f) + mid, (Vector3)Vault(i + 1, 37f) + mid, 0.5f);
                    k.Beam((Vector3)Vault(i, 36.9f), (Vector3)Vault(i, 36.9f) + Vector3.forward * Bay, 0.4f);
                    // The web of each rib.
                    if (i > 0 && i < arc) k.Beam((Vector3)Vault(i, 36.6f), (Vector3)Vault(i, 34.2f), 0.4f);
                    k.Beam((Vector3)Vault(i, 34.2f), (Vector3)Vault(i + 1, 34.2f), 0.6f);
                    k.Beam((Vector3)Vault(i, 34.2f), (Vector3)Vault(i + 1, 36.6f), 0.3f);
                }
            });
            Put(n, "Columns", stone, k =>
            {
                for (int s = -1; s <= 1; s += 2)
                    for (int f = 0; f < 4; f++)
                    {
                        float x = s * (28.4f + f * 0.95f), y0 = floor[f] + (f == 0 ? 0f : 0.5f), y1 = f < 3 ? floor[f + 1] - 1.2f : 23.6f;
                        k.Tube(new[] { new Vector3(x, y0, 0f), new Vector3(x, y0 + 0.9f, 0f), new Vector3(x, y0 + 1f, 0f), new Vector3(x, y1 - 1.2f, 0f), new Vector3(x, y1, 0f) }, new[] { 1.05f, 1.05f, 0.66f, 0.58f, 1.3f }, 8);
                        // Shallow arches from column to column.
                        for (int j = 0; j < 6; j++) { float A(int q) => y1 - 2.4f * Mathf.Pow(Mathf.Abs(q / 3f - 1f), 2f) - 0.3f; k.Beam(new Vector3(x, A(j), Bay * j / 6f), new Vector3(x, A(j + 1), Bay * (j + 1) / 6f), 0.55f); }
                    }
            });
            Put(n, "Balustrades", gild, k =>
            {
                for (int s = -1; s <= 1; s += 2)
                    for (int f = 1; f < 4; f++)
                    {
                        float x = s * (26.8f + (f - 1) * 0.9f), y = floor[f] + 0.5f;
                        k.Beam(new Vector3(x, y + 1.7f, 0f), new Vector3(x, y + 1.7f, Bay), 0.26f).Beam(new Vector3(x, y + 0.3f, 0f), new Vector3(x, y + 0.3f, Bay), 0.18f);
                        for (int j = 0; j < 12; j++) k.Beam(new Vector3(x, y, Bay * (j + 0.5f) / 12f), new Vector3(x, y + 1.7f, Bay * (j + 0.5f) / 12f), 0.14f);
                    }
            });
            Put(n, "Gallery Lamps", lamp, k => { for (int s = -1; s <= 1; s += 2) for (int f = 0; f < 4; f++) k.Lump(new Vector3(s * (27.2f + f * 0.95f), floor[f] + 6.4f, 0f), new Vector3(0.34f, 0.5f, 0.34f), Quaternion.identity, 0f, 6, 4); });
            await Slices.Breath;
            Strew(n, Bay);

            // The shops themselves, each lit its own way, things standing in the windows.
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform t = Node("Shopfronts", Vector3.zero);
                for (int f = 0; f < 4; f++)
                {
                    int hue = (int)(Hash(i, 50 + f) * 4f);
                    if (Hash(i, 60 + f) < 0.16f) continue;
                    float x = s * (32.7f + f * 1.2f), y = floor[f] + 0.8f, w = Bay * (0.58f + 0.2f * Hash(i, 70 + f));
                    Put(t, "Pane", shop[hue], k => k.Box(new Vector3(x, y + 3.6f, 0f), new Vector3(0.3f, 5.6f, w)));
                    Put(t, "Frames", iron, k =>
                    {
                        for (int j = 0; j <= 4; j++) k.Box(new Vector3(x - s * 0.3f, y + 3.6f, w * (j / 4f - 0.5f)), new Vector3(0.5f, 6.4f, 0.34f));
                        k.Box(new Vector3(x - s * 0.4f, y + 7f, 0f), new Vector3(0.9f, 0.9f, w + 1f)).Box(new Vector3(x - s * 0.3f, y + 2f, 0f), new Vector3(0.4f, 0.24f, w));
                        for (int j = 0; j < 4; j++) { float z = w * ((j + 0.5f) / 4f - 0.5f), h = 1f + 2f * Hash(i * 5 + j, 71 + f); k.Lump(new Vector3(x - s * 0.7f, y + 0.6f + h * 0.5f, z), new Vector3(0.5f, h * 0.6f, 0.5f), Quaternion.identity, 0.1f, 6, 4); }
                    });
                }
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i / 2 + 0.5f) * Bay)));
            }
            // Great lamps on chains under the ribs, banners from the galleries, trees in tubs by the road.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Transform t = Node("Chandelier", Vector3.zero);
                float y = 23f + 3f * (i % 2);
                Put(t, "Chandelier", gild, k =>
                {
                    k.Beam(new Vector3(0f, y + 3f, 0f), new Vector3(0f, 44f, 0f), 0.22f);
                    for (int h = 0; h < 2; h++) k.Hoop(new Vector3(0f, y + h * 2.2f, 0f), Vector3.right, Vector3.forward, 5.2f - h * 2f, 0.2f, 20, 4);
                    for (int j = 0; j < 8; j++) { float a = j * Tunnel.TwoPi / 8f; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); k.Beam(new Vector3(0f, y + 5.6f, 0f), d * 5.2f + Vector3.up * y, 0.12f); }
                });
                Put(t, "Lights", lamp, k => { for (int j = 0; j < 20; j++) { float a = j * Tunnel.TwoPi / (j < 12 ? 12f : 8f), r = j < 12 ? 5.2f : 3.2f; k.Lump(new Vector3(Mathf.Cos(a) * r, y + (j < 12 ? 0.55f : 2.7f), Mathf.Sin(a) * r), new Vector3(0.3f, 0.45f, 0.3f), Quaternion.identity, 0f, 5, 4); } });
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 6f)));
            }
            Material[] cloth = { Felt(t => new Color(0.46f, 0.07f, 0.13f), 0.14f, 5f), Felt(t => new Color(0.1f, 0.2f, 0.34f), 0.14f, 5f), gild };
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * 25.4f, l = 9f + 6f * Hash(i, 72);
                Transform t = Node("Banner", Vector3.zero);
                Put(t, "Cloth", cloth[i / 2 % 2], k => { for (int j = 0; j < 6; j++) { float A(int q) => 0.5f * Mathf.Sin(q * 1.3f + i) * q / 6f; k.Sheet(new Vector3(x - 1.5f, 14f - l * j / 6f, A(j)), new Vector3(x + 1.5f, 14f - l * j / 6f, A(j) + 0.2f), new Vector3(x + 1.5f, 14f - l * (j + 1) / 6f, A(j + 1) + 0.2f), new Vector3(x - 1.5f, 14f - l * (j + 1) / 6f, A(j + 1))); } });
                Put(t, "Pole", gild, k => k.Beam(new Vector3(x - s * 1.9f, 14.2f, 0f), new Vector3(x + s * 3f, 14.2f, 0f), 0.24f).Beam(new Vector3(x - 1.5f, 14f - l, 0.5f * Mathf.Sin(7.8f + i)), new Vector3(x + 1.5f, 14f - l, 0.5f * Mathf.Sin(7.8f + i) + 0.2f), 0.2f));
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i / 2 + 0.5f) * Span / 8f)));
            }
            Material leaf = Felt(t => new Color(0.1f, 0.2f, 0.1f), 0.1f, 2f);
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float x = (i % 2 * 2f - 1f) * 23.6f;
                Transform t = Node("Tree", Vector3.zero);
                Put(t, "Tub", stone, k => k.Tube(new[] { new Vector3(x, Street, 0f), new Vector3(x, Street + 1.6f, 0f), new Vector3(x, Street + 1.8f, 0f) }, new[] { 1f, 1.3f, 1.5f }, 8).Tube(new[] { new Vector3(x, Street + 1.6f, 0f), new Vector3(x + 0.3f, Street + 6f, 0f) }, new[] { 0.3f, 0.16f }, 6));
                Put(t, "Leaves", leaf, k => { for (int j = 0; j < 5; j++) k.Lump(new Vector3(x + 1.3f * Mathf.Sin(j * 2.4f), Street + 5.5f + j * 0.6f, 1.3f * Mathf.Cos(j * 2.4f)), new Vector3(1.5f, 1.1f, 1.5f), Quaternion.identity, 0.19f, 7, 4); });
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i / 2 + 0.15f) * Span / 7f)));
            }
        }

        /// <summary>The end of the vault: a wheel window five floors high with the night's star behind it, a clock for its hub.</summary>
        Transform RoseWindow()
        {
            Transform end = Node("The Rose Window", Vector3.zero);
            const float r = 26f;
            Material[] stained = { Distant(t => new Color(0.92f, 0.36f, 0.12f)), Distant(t => new Color(0.55f, 0.09f, 0.1f)), Distant(t => new Color(1f, 0.6f, 0.2f)), Distant(t => new Color(0.3f, 0.07f, 0.14f)), Distant(t => new Color(0.74f, 0.2f, 0.1f)) };
            Material face = Distant(t => new Color(1f, 0.86f, 0.62f) * 1.2f), dark = Distant(t => t.Background * 0.6f);
            Material[] tone = Far(t => t.Rock * 1.3f);
            var at = new Vector3(0f, 6f, 0f);
            float[] ring = { 6.4f, 12f, 18.6f, r };
            for (int h = 0; h < 5; h++)
                Put(end, "Glass", stained[h], s =>
                {
                    for (int q = 0; q < 3; q++)
                    {
                        int parts = q == 0 ? 12 : 24;
                        for (int k = 0; k < parts; k++)
                        {
                            if ((q == 0 ? 2 : k / 2 % 2 == 0 ? q == 1 ? 2 : 0 : q == 1 ? 4 : 1) != h) continue;
                            float a = k * Tunnel.TwoPi / parts, b = (k + 1) * Tunnel.TwoPi / parts;
                            s.Face(at + Around(a, ring[q], 1f), at + Around(b, ring[q], 1f), at + Around(b, ring[q + 1], 1f), at + Around(a, ring[q + 1], 1f), Vector3.back);
                        }
                    }
                });
            var stone = new Sculpt();
            for (int q = 0; q < 4; q++) stone.Hoop(at, Vector3.right, Vector3.up, ring[q], q == 3 ? 1.5f : 0.7f, 48, 5);
            for (int k = 0; k < 24; k++) { float a = k * Tunnel.TwoPi / 24f; stone.Beam(at + Around(a, ring[k % 2 == 0 ? 0 : 1], -0.4f), at + Around(a, r, -0.4f), k % 2 == 0 ? 0.8f : 0.44f); if (k % 2 == 1) stone.Hoop(at + Around(a, 22.4f, -0.4f), Vector3.right, Vector3.up, 2.2f, 0.3f, 12, 4); }
            // The wall it is set in, with galleries each side and a door for the road.
            for (int e = -1; e <= 1; e += 2)
            {
                stone.Box(new Vector3(e * 47f, 6f, 3f), new Vector3(38f, 80f, 3f));
                for (int f = 0; f < 5; f++) { stone.Box(new Vector3(e * 42f, -20f + f * 11f, 0f), new Vector3(28f, 1.6f, 4f)); for (int c = 0; c < 4; c++) stone.Rod(new Vector3(e * (31.5f + c * 6.6f), -19f + f * 11f, -0.4f), new Vector3(e * (31.5f + c * 6.6f), -10f + f * 11f, -0.4f), 0.8f, 8); }
                stone.Pier(new Vector3(e * 29.5f, -32f, -1f), new[] { new Vector3(0f, 2.8f, 2.4f), new Vector3(56f, 2.4f, 2f), new Vector3(56f, 3.2f, 2.8f), new Vector3(59f, 3.2f, 2.8f), new Vector3(70f, 0.3f, 0.3f) }, 0.6f, Quaternion.identity);
            }
            stone.Box(new Vector3(0f, -28f, 3f), new Vector3(60f, 14f, 3f)).Box(new Vector3(0f, 41f, 3f), new Vector3(60f, 16f, 3f));
            for (int k = 0; k < 32; k++) { float a = k * Tunnel.TwoPi / 32f, b = (k + 1) * Tunnel.TwoPi / 32f; Vector3 O(float q) => new Vector3(Mathf.Cos(q) * 40f, 6f + Mathf.Sin(q) * 40f, 3.4f); stone.Face(at + Around(a, r, 2f), at + Around(b, r, 2f), O(b), O(a), Vector3.back); }
            Relief(end, stone.Done("rose stone"), tone, new Vector3(0f, 0.5f, -0.6f), 0.12f);
            Put(end, "Clock", face, s => { for (int k = 0; k < 24; k++) { float a = k * Tunnel.TwoPi / 24f, b = (k + 1) * Tunnel.TwoPi / 24f; s.Face(at + Vector3.back * 0.6f, at + Around(a, 5.8f, -0.6f), at + Around(b, 5.8f, -0.6f), at + Vector3.back * 0.6f, Vector3.back); } });
            Put(end, "Clock Hands", dark, s =>
            {
                for (int k = 0; k < 12; k++) s.Beam(at + Around(k * Tunnel.TwoPi / 12f, 4.4f, -1f), at + Around(k * Tunnel.TwoPi / 12f, 5.4f, -1f), 0.4f);
                s.Beam(at + new Vector3(0f, -0.8f, -1.2f), at + new Vector3(1.6f, 3f, -1.2f), 0.5f).Beam(at + new Vector3(0.6f, -0.6f, -1.5f), at + new Vector3(-3.4f, 3.4f, -1.5f), 0.34f);
            });
            Before(end).Glow(new Vector3(0f, 6f, -14f), new Vector3(96f, 96f, 1f), t => new Color(1f, 0.45f, 0.2f) * 0.16f);
            return end;
        }

        // ---------------------------------------------------------------- the bridgehead

        /// <summary>The way out on to the bridge: the back wall of the Galleria as an anchorage, great blocks with the bridge's cables let into them.</summary>
        async void Bridgehead()
        {
            Transform g = Node("Bridgehead", Vector3.zero);
            Material stone = Solid(t => t.Rock * 0.62f, 0.1f, Surface.Stone, 10f), pale = Worn(t => t.Rock * 0.95f, 0.12f, 9f), iron = Iron(0.6f), lamp = Shine(t => Flame * 1.6f);
            float Hole(float a, float u) => Mathf.Sin(a) > 0f ? Mathf.Min(18.5f / Mathf.Max(0.3f, Mathf.Abs(Mathf.Cos(a))), 20.5f / Mathf.Max(0.3f, Mathf.Sin(a) + 0.42f * Mathf.Abs(Mathf.Cos(a)))) : Mathf.Min(18.5f / Mathf.Max(0.2f, Mathf.Abs(Mathf.Cos(a))), 19.8f / Mathf.Max(0.05f, -Mathf.Sin(a)));
            float Out(float a) => Builder.Edge(a, 76f, 48f, 24f);
            await Slices.Breath;
            Mesh[] m = Bore(Hole, Out, 0f, 22f, 72, 0f, 2, (a, r, face) => face == 0 ? 1 : 0);
            Part(g, "Anchorage", m[0], stone, Vector3.zero, Vector3.zero, Vector3.one); Part(g, "Way", m[1], pale, Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Anchorage Edge", Builder.Rim(Out, 0f, 22f, 72), stone, Vector3.zero, Vector3.zero, Vector3.one);
            for (int face = 0; face < 2; face++)
            {
                await Slices.Breath;
                float z = face == 0 ? -1f : 23f, o = face == 0 ? -1f : 1f;
                Put(g, "Courses", pale, s =>
                {
                    for (int e = -1; e <= 1; e += 2)
                    {
                        s.Pier(new Vector3(e * 25f, -24f, z), new[] { new Vector3(0f, 5f, 2.6f), new Vector3(24f, 4.6f, 2.2f), new Vector3(24f, 5.4f, 3f), new Vector3(27f, 5.4f, 3f), new Vector3(27f, 4f, 2f), new Vector3(60f, 3.4f, 1.6f), new Vector3(60f, 4.4f, 2.6f), new Vector3(63f, 4.4f, 2.6f), new Vector3(74f, 0.6f, 0.6f) }, 0.9f, Quaternion.identity);
                        for (int k = 0; k < 4; k++) s.Box(new Vector3(e * 53f, -14f + k * 15f, z), new Vector3(46f, 1.6f, 2.6f));
                    }
                    s.Box(new Vector3(0f, 25f, z), new Vector3(41f, 2f, 3f)).Box(new Vector3(0f, 34f, z), new Vector3(41f, 1.6f, 2.6f));
                });
                Put(g, "Lamps", lamp, s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 3; k++) s.Lump(new Vector3(e * 20f, -10f + k * 11f, z + o * 0.8f), new Vector3(0.4f, 0.7f, 0.4f), Quaternion.identity, 0f, 6, 4); });
            }
            // Shoes and eye-bars where the cables go in.
            Put(g, "Cable Shoes", iron, s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 3; k++) { s.Box(new Vector3(e * (37f + k * 8f), 20f - k * 3f, 24f), new Vector3(4f, 6f, 5f), Quaternion.Euler(-24f, 0f, 0f)).Rod(new Vector3(e * (37f + k * 8f), 20f - k * 3f, 25f), new Vector3(e * (35f + k * 7f), 28f - k * 2f, 40f), 0.8f, 8); } });
            await Slices.Breath;
            Portal(g, -4f);
        }

        // ---------------------------------------------------------------- the Lamp Bridge

        async void LampBridge()
        {
            Material stone = Concrete(0.72f, 12f), pale = Concrete(1.05f, 10f), iron = Iron(0.62f), cable = Iron(0.42f), tar = Solid(t => t.Rock * 0.34f, 0.08f, Surface.Plate, 12f);
            Material coat = Felt(t => new Color(0.1f, 0.09f, 0.13f), 0.1f, 1.5f), brown = Felt(t => new Color(0.2f, 0.13f, 0.12f), 0.1f, 1.5f), lamp = Shine(t => Flame * 2f);
            Road(19f, tar, stone, Shine(t => new Color(0.95f, 0.85f, 0.85f) * 0.7f), Shine(t => Flame * 0.9f));
            // Walks either side a step up from the road, and the open air past them.
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                Loft("Walk", Span * 0.25f, 4, r => new[] { new Vector2(s * 20.4f, Street + 1.9f), new Vector2(s * 27.4f, Street + 1.9f), new Vector2(s * 27.4f, Street + 3.2f), new Vector2(s * 28.2f, Street + 3.2f), new Vector2(s * 28.6f, Street - 1.6f), new Vector2(s * 21f, Street - 3.6f) }, new[] { pale, stone }, (r, e) => e < 3 ? 0 : 1, s);
            // The lamp bearers, six deep.
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform n = Node("Lamp Bearers", Vector3.zero);
                Sculpt a = new Sculpt(), b = new Sculpt(), l = new Sculpt();
                for (int k = 0; k < 26; k++)
                {
                    float x = s * (21f + 5.8f * Hash(i * 31 + k, 80)), z = (k + 0.7f * Hash(i * 31 + k, 81)) * Span / 11f / 26f;
                    Bearer(k % 3 == 0 ? b : a, l, new Vector3(x, Street + 1.9f, z), -s * 90f + 40f * (Hash(k, 82) - 0.5f), i * 31 + k);
                }
                Part(n, "Coats", a.Done("bearers"), coat, Vector3.zero, Vector3.zero, Vector3.one); Part(n, "Coats", b.Done("bearers"), brown, Vector3.zero, Vector3.zero, Vector3.one); Part(n, "Lamps", l.Done("bearers' lamps"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2) * Span / 11f)));
            }
            // Pylons astride the road: legs that lean in and meet above it, and the stays fanned from their heads.
            const float gap = Span / 4f;
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                Transform n = Node("Pylon", Vector3.zero);
                Put(n, "Pylon", pale, k =>
                {
                    for (int e = -1; e <= 1; e += 2)
                    {
                        Vector3 foot = new Vector3(e * 34f, -24f, 0f), knee = new Vector3(e * 30f, 0f, 0f), neck = new Vector3(e * 6f, 40f, 0f), head = new Vector3(e * 3.4f, 72f, 0f);
                        Leg(k, foot, knee, 3f, 4.4f, 2.6f, 3.8f); Leg(k, knee, neck, 2.6f, 3.8f, 1.9f, 3f); Leg(k, neck, head, 1.9f, 3f, 1.3f, 2.2f);
                    }
                    k.Box(new Vector3(0f, 41f, 0f), new Vector3(13f, 3f, 4.4f)).Box(new Vector3(0f, 56f, 0f), new Vector3(9f, 1.6f, 3f)).Box(new Vector3(0f, 73f, 0f), new Vector3(10f, 2.4f, 4f));
                    k.Box(new Vector3(0f, Street - 3.4f, 0f), new Vector3(64f, 1.4f, 4f));
                });
                Put(n, "Stays", cable, k =>
                {
                    for (int e = -1; e <= 1; e += 2)
                        for (int f = -1; f <= 1; f += 2)
                            for (int c = 0; c < 6; c++) k.Beam(new Vector3(e * 3.4f, 70f - c * 4.4f, f * 1.4f), new Vector3(e * 28.4f, Street + 3f, f * gap * 0.49f * (6 - c) / 6f), 0.26f);
                });
                Put(n, "Pylon Lamps", lamp, k => { for (int e = -1; e <= 1; e += 2) { k.Box(new Vector3(e * 27.6f, -2f, -3.6f), new Vector3(1f, 2.2f, 0.5f)); k.Lump(new Vector3(e * 3.4f, 75f, 0f), Vector3.one * 0.6f, Quaternion.identity, 0f, 6, 4); } });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * gap)));
            }
            // Lamp posts along the kerb, with garlands from one to the next.
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * 20.2f;
                Transform n = Node("Lamp Post", Vector3.zero);
                Put(n, "Post", iron, k =>
                {
                    k.Tube(new[] { new Vector3(x, Street + 1.4f, 0f), new Vector3(x, Street + 2.6f, 0f), new Vector3(x, Street + 2.8f, 0f), new Vector3(x, Street + 9f, 0f) }, new[] { 0.6f, 0.46f, 0.2f, 0.14f }, 7).Beam(new Vector3(x - 1.2f, Street + 8.4f, 0f), new Vector3(x + 1.2f, Street + 8.4f, 0f), 0.14f);
                    Cable(k, new Vector3(x, Street + 8.4f, 0f), new Vector3(x, Street + 8.4f, Span / 10f), 2.2f, 0.07f);
                });
                Put(n, "Lamp", lamp, k =>
                {
                    k.Lump(new Vector3(x - 1.2f, Street + 7.8f, 0f), new Vector3(0.34f, 0.5f, 0.34f), Quaternion.identity, 0f, 6, 4).Lump(new Vector3(x + 1.2f, Street + 7.8f, 0f), new Vector3(0.34f, 0.5f, 0.34f), Quaternion.identity, 0f, 6, 4);
                    for (int c = 1; c < 6; c++) { float u = c / 6f; k.Lump(new Vector3(x, Street + 8f - 8.8f * u * (1f - u), u * Span / 10f), new Vector3(0.16f, 0.22f, 0.16f), Quaternion.identity, 0f, 5, 3); }
                });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.4f) * Span / 10f)));
            }
            // Out in the mist to each side, the roofs and chimneys of the low town, and barges in the air between.
            Material[] wall = { Rooms(t => t.Rock * 0.7f, Warm * 0.7f, 10f), Rooms(t => t.Rock * new Color(0.8f, 0.66f, 0.66f), Warm * 0.6f, 12f) };
            Material slate = Solid(t => t.Rock * 0.5f, 0.08f, Surface.Plate, 5f);
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (44f + 46f * Hash(i, 83)), w = 5f + 4f * Hash(i, 84), h = 5f + 9f * Hash(i, 85), d = 6f + 3f * Hash(i, 86);
                Transform n = Node("Low Town", Vector3.zero);
                Put(n, "House", wall[i % 2], k => k.Box(new Vector3(x, -26f + h * 0.5f, 0f), new Vector3(w * 2f, h, d * 2f)));
                Put(n, "Roof", slate, k =>
                {
                    float y = h - 26f; Vector3 A(float e, float f) => new Vector3(x + e * (w + 0.7f), y, f * (d + 0.7f)); Vector3 R(float f) => new Vector3(x, y + w * 0.7f, f * (d + 0.7f));
                    k.Face(A(1f, -1f), A(1f, 1f), R(1f), R(-1f), Vector3.right + Vector3.up).Face(A(-1f, -1f), A(-1f, 1f), R(1f), R(-1f), Vector3.left + Vector3.up).Face(A(-1f, -1f), A(1f, -1f), R(-1f), R(-1f), Vector3.back).Face(A(-1f, 1f), A(1f, 1f), R(1f), R(1f), Vector3.forward);
                    k.Box(new Vector3(x + w * 0.5f, y + w * 0.6f, d * 0.3f), new Vector3(1.4f, w * 0.9f + 1.4f, 1.4f));
                });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f * Hash(i, 87)) * Span / 13f)));
            }
        }

        /// <summary>A limb of a pylon: a square-cut shaft from a to b, its sides narrowing.</summary>
        static void Leg(Sculpt s, Vector3 a, Vector3 b, float x0, float z0, float x1, float z1)
        {
            Vector3 side = Vector3.Cross(Vector3.forward, (b - a).normalized);
            Vector3 P(int k, bool top) { float e = k == 0 || k == 3 ? -1f : 1f, f = k < 2 ? -1f : 1f; return (top ? b : a) + side * (e * (top ? x1 : x0) * 0.5f) + Vector3.forward * (f * (top ? z1 : z0) * 0.5f); }
            for (int k = 0; k < 4; k++) s.Face(P(k, false), P((k + 1) % 4, false), P((k + 1) % 4, true), P(k, true), (P(k, false) + P((k + 1) % 4, false)) * 0.5f - a);
        }

        /// <summary>The Assize, where the city keeps its law: a stepped mass of courts under a drum and a dome, the bridge running in at its door.</summary>
        Transform Assize()
        {
            Transform end = Node("The Assize", Vector3.zero);
            Material[] tone = Far(t => new Color(0.86f, 0.62f, 0.56f));
            var sun = new Vector3(0.75f, 0.5f, -0.4f);
            var s = new Sculpt();
            Quaternion q = Quaternion.identity;
            s.Pier(new Vector3(0f, -34f, 12f), new[] { new Vector3(0f, 58f, 14f), new Vector3(16f, 56f, 13f), new Vector3(16f, 44f, 11f), new Vector3(30f, 42f, 10f), new Vector3(30f, 27f, 9f), new Vector3(42f, 26f, 8f) }, 2f, q);
            s.Tube(new[] { new Vector3(0f, 8f, 12f), new Vector3(0f, 22f, 12f), new Vector3(0f, 22.2f, 12f), new Vector3(0f, 24f, 12f) }, new[] { 17f, 17f, 19f, 19f }, 28);
            var dome = new Vector3[8]; var size = new float[8];
            for (int k = 0; k < 8; k++) { float a = k / 7f * Mathf.PI * 0.5f; dome[k] = new Vector3(0f, 24f + 17f * Mathf.Sin(a), 12f); size[k] = Mathf.Max(1.6f, 16.5f * Mathf.Cos(a)); }
            s.Tube(dome, size, 28).Pier(new Vector3(0f, 40f, 12f), new[] { new Vector3(0f, 2.6f, 2.6f), new Vector3(6f, 2.2f, 2.2f), new Vector3(6f, 3f, 3f), new Vector3(7f, 3f, 3f), new Vector3(16f, 0.2f, 0.2f) }, 0.9f, q);
            for (int k = 0; k < 18; k++) { float a = k * Tunnel.TwoPi / 18f; if (Mathf.Sin(a) < 0.3f) s.Rod(new Vector3(Mathf.Cos(a) * 18.2f, 8f, 12f + Mathf.Sin(a) * 18.2f), new Vector3(Mathf.Cos(a) * 18.2f, 22f, 12f + Mathf.Sin(a) * 18.2f), 0.9f, 7); }
            // Colonnades on every step, towers at the four corners of it, a porch over the road.
            for (int f = 0; f < 3; f++) { int n = 20 - f * 4; float w = 108f - f * 27f, y = -33f + f * 14f; for (int k = 0; k < n; k++) { float x = (k / (n - 1f) - 0.5f) * w; if (f == 0 && Mathf.Abs(x) < 13f) continue; s.Rod(new Vector3(x, y, -2.8f + f * 3f), new Vector3(x, y + 13f, -2.8f + f * 3f), 1f, 7); } s.Box(new Vector3(0f, y + 14.2f, -2f + f * 3f), new Vector3(w + 6f, 2.2f, 5f)); }
            for (int e = -1; e <= 1; e += 2)
            {
                s.Pier(new Vector3(e * 63f, -34f, 6f), new[] { new Vector3(0f, 7f, 7f), new Vector3(38f, 6.4f, 6.4f), new Vector3(38f, 7.6f, 7.6f), new Vector3(41f, 7.6f, 7.6f), new Vector3(41f, 5f, 5f), new Vector3(54f, 4.6f, 4.6f), new Vector3(72f, 0.3f, 0.3f) }, 1.4f, q);
                s.Pier(new Vector3(e * 13f, -34f, -5f), new[] { new Vector3(0f, 3f, 3f), new Vector3(24f, 2.6f, 2.6f), new Vector3(24f, 3.4f, 3.4f), new Vector3(26f, 3.4f, 3.4f), new Vector3(26f, 1.4f, 1.4f), new Vector3(35f, 1.1f, 1f), new Vector3(37f, 0.7f, 0.7f) }, 0.7f, q);
            }
            s.Face(new Vector3(-17f, -10f, -7f), new Vector3(17f, -10f, -7f), new Vector3(0f, -2f, -7f), new Vector3(0f, -2f, -7f), Vector3.back).Box(new Vector3(0f, -11f, -5f), new Vector3(35f, 2.4f, 6f)).Beam(new Vector3(-18f, -10f, -7f), new Vector3(0f, -1.6f, -7f), 1.2f).Beam(new Vector3(18f, -10f, -7f), new Vector3(0f, -1.6f, -7f), 1.2f);
            Relief(end, s.Done("assize"), tone, sun);
            Material lit = Distant(t => Flame * 1.3f), door = Distant(t => new Color(1f, 0.8f, 0.5f) * 1.2f);
            Put(end, "Courts Lit", lit, k => { for (int i = 0; i < 24; i++) { int f = i % 3; float x = (Hash(i, 88) - 0.5f) * (92f - f * 26f); if (Mathf.Abs(x) < 15f && f == 0) continue; k.Box(new Vector3(x, -27f + f * 14f, -4.4f + f * 3f), new Vector3(1f, 3.2f, 0.2f)); } });
            Put(end, "Door", door, k => k.Box(new Vector3(0f, -21f, -3.2f), new Vector3(9f, 16f, 0.4f)));
            Veil air = Before(end);
            air.Glow(new Vector3(34f, 10f, 34f), new Vector3(210f, 150f, 1f), t => new Color(1f, 0.55f, 0.4f) * 0.3f);
            air.Glow(new Vector3(0f, -21f, -8f), new Vector3(40f, 34f, 1f), t => Flame * 0.4f);
            return end;
        }
    }
}
