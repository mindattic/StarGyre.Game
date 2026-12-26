using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 38, Deep Hollow (RSG-T270): down through a mine that closed. The Worked Galleries, cut square and propped with steel,
    /// lamps still burning over the rails and the crew still clipped to the line; past a breakthrough the Seam, a slanting crack in
    /// the world with the crystal they came for standing out of both its sides; and the Floor No Crew Reached, a raw black gallery
    /// under a broken roof. The Overseer brings a mouth of rock of its own (Overseer.Face), 17.5 across its rim: the last gallery is
    /// the same rock, a little wider, so that the one runs into the other.
    /// </summary>
    public sealed class DeepHollow : Hollow
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<DeepHollow>(38);

        static readonly Color Amber = new Color(1f, 0.62f, 0.26f), Steel = new Color(0.4f, 0.36f, 0.33f), Ochre = new Color(0.6f, 0.36f, 0.1f), Search = new Color(0.5f, 0.75f, 1f);
        static Color Lit(Theme t) => t.Accent;
        static Color Dusty(Theme t) => Color.Lerp(t.Fog * 1.9f, t.Rock, 0.12f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Worked Galleries", Build = Galleries, Mark = Borer, Up = 2f,
                Look = t =>
                {
                    t.Rock = new Color(0.42f, 0.35f, 0.33f); t.Accent = Amber;
                    t.Fog = new Color(0.095f, 0.066f, 0.05f); t.Background = new Color(0.03f, 0.021f, 0.019f);
                    t.FogStart = 24f; t.FogEnd = 140f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.22f, Size = 18f, From = 190f, To = 350f, Tint = 0.12f }
            },
            new District
            {
                Name = "The Seam", From = 0.32f, Gate = Breakthrough, Build = Seam, Mark = Druse, Up = 4f,
                Look = t =>
                {
                    t.Rock = new Color(0.32f, 0.29f, 0.38f); t.Accent = new Color(0.35f, 1f, 0.7f);
                    t.Fog = new Color(0.03f, 0.095f, 0.075f); t.Background = new Color(0.01f, 0.032f, 0.03f);
                    t.FogStart = 28f; t.FogEnd = 158f;
                },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.2f, Size = 26f, Tint = 0.3f }
            },
            new District
            {
                Name = "The Floor No Crew Reached", From = 0.66f, Gate = RoofFall, Build = LastFloor, Mark = Chimney, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.3f, 0.25f, 0.32f); t.Accent = Search;
                    t.Fog = new Color(0.075f, 0.07f, 0.095f); t.Background = new Color(0.026f, 0.023f, 0.034f);
                    t.FogStart = 20f; t.FogEnd = 126f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.34f, Size = 22f, From = 170f, To = 370f, Pale = 0.12f }
            }
        };

        // ---------------------------------------------------------------- the Worked Galleries

        /// <summary>The section they cut: a flat floor, straight sides and a low arch, this far out from the lining.</summary>
        static Vector2[] Cut(float more, float u, float rough)
        {
            var p = new Vector2[15];
            for (int k = 0; k < 15; k++)
            {
                float a = Mathf.Lerp(180f, 0f, (k - 3) / 8f) * Mathf.Deg2Rad, s = k < 7 ? -1f : 1f;
                Vector2 at = k < 3 ? new Vector2(-1f, (k - 3) * 6.6f + 3f) : k > 11 ? new Vector2(1f, (11 - k) * 6.6f + 3f) : new Vector2(Mathf.Cos(a), 0f);
                p[k] = k < 3 || k > 11 ? new Vector2(at.x * (19.5f + more), at.y) : new Vector2(Mathf.Cos(a) * (19.5f + more), 3f + Mathf.Sin(a) * (14.5f + more));
                p[k] += new Vector2(s * rough * (Hash(k, 1 + Mathf.RoundToInt(u * 31f)) - 0.2f), 0f);
            }
            return p;
        }

        async void Galleries()
        {
            Material[] rock = Tones(t => t.Rock, 0.4f, 0.95f, Surface.Rock, 12f);
            Material iron = Solid(t => Steel * 0.6f, 0.08f, Surface.Plate, 4f), rust = Solid(t => Color.Lerp(Steel, new Color(0.5f, 0.22f, 0.1f), 0.6f) * 0.62f, 0.08f, Surface.Plate, 5f), wood = Solid(t => new Color(0.24f, 0.17f, 0.11f), 0.08f, Surface.Sand, 3f), ochre = Solid(t => Ochre * 0.6f, 0.08f, Surface.Plate, 5f), suit = Solid(t => new Color(0.34f, 0.31f, 0.27f), 0.08f);
            Material lamp = Shine(t => t.Accent * 1.9f), visor = Shine(t => t.Accent * 0.5f);
            const int rows = 44;
            // Blasted by the round: each length of wall steps back from the last.
            Long("Cut Rock", rows, r => Cut(1.6f + (r % 4) * 0.55f, r * Tunnel.TwoPi / rows, 1.6f), rock, e => e < 3 || e > 10 ? 1 + e % 2 : e % 2 == 0 ? 0 : 1, -1f);
            Ground("Roadway", 25f, 15, 36, (x, u) => -17.8f + 0.35f * Mathf.Sin(x * 1.1f + u * 4f) + (Mathf.Abs(x) > 14f ? 1.1f : 0f), rock[1]);

            // Steel sets every few metres, lagged with planks between them; some have buckled and lean on a prop.
            const int sets = 24;
            Sculpt plank = new Sculpt();
            for (int k = 0; k < 13; k++)
            {
                await Slices.Breath;
                Vector2[] c = Cut(0.9f, 0f, 0f);
                Vector2 a = c[k], b = c[k + 1], m = (a + b) * 0.5f;
                for (int j = 0; j < 4; j++) if (Hash(k * 4 + j, 2) > 0.3f) { Vector2 at = Vector2.Lerp(a, b, (j + 0.5f) / 4f); plank.Box(new Vector3(at.x, at.y, Span / sets * 0.5f), new Vector3((b - a).magnitude / 4f * 0.86f, 0.3f, Span / sets * 1.04f), Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg + 3f * (Hash(j, k) - 0.5f))); }
            }
            await Slices.Breath;
            Mesh lagging = plank.Done("lagging");
            await Slices.Breath;
            Mesh Arch(int kind)
            {
                var s = new Sculpt();
                Vector2[] c = Cut(-0.2f, 0f, 0f);
                for (int k = 0; k < 14; k++)
                {
                    Vector2 a = c[k], b = c[k + 1], o = ((a + b) * 0.5f).normalized * 0.55f;
                    if (kind == 1 && k > 4 && k < 9) { a += Vector2.down * 0.5f; b += Vector2.down * 0.5f; }
                    // An I beam: two flanges and a web.
                    Vector3 A = a, B = b, O = o;
                    s.Beam(A - O, B - O, 0.34f).Beam(A + O, B + O, 0.34f);
                    s.Box((A + B) * 0.5f, new Vector3(0.12f, 1f, (B - A).magnitude), Quaternion.LookRotation(B - A, O));
                    if (k % 4 == 1) s.Box(A, new Vector3(1.5f, 1.5f, 1.1f), Quaternion.Euler(0f, 0f, Mathf.Atan2(o.y, o.x) * Mathf.Rad2Deg));
                }
                return s.Done("steel set");
            }
            Mesh[] arch = { Arch(0), Arch(1) };
            for (int i = 0; i < sets; i++)
            {
                await Slices.Breath;
                Transform t = Node("Steel Set", Vector3.zero);
                bool bad = i % 7 == 4;
                Part(t, "Set", arch[bad ? 1 : 0], i % 3 == 0 ? rust : iron, Vector3.zero, Vector3.zero, Vector3.one);
                if (i % 5 != 3) Part(t, "Lagging", lagging, wood, Vector3.zero, Vector3.zero, Vector3.one);
                if (bad) Put(t, "Props", wood, s => { for (int k = -1; k <= 1; k += 2) s.Rod(new Vector3(k * 16.4f, -18f, 0.8f), new Vector3(k * 15.6f, 10f, 0f), 0.55f, 9).Box(new Vector3(k * 15.6f, 10.6f, 0f), new Vector3(3.2f, 0.7f, 1.4f)); });
                Set(t, i, sets, 0f);
            }
            // Rails and pipes the whole length, and lamps on their cable, one in five dead.
            Transform way = Node("Haulage", Vector3.zero);
            const float bay = Period / 10f;
            Put(way, "Rails", iron, s =>
            {
                for (int k = -1; k <= 1; k += 2) for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(k * 6.4f + e * 1.2f, -16.7f, bay * 0.5f), new Vector3(0.28f, 0.45f, bay));
                for (int k = 0; k < 3; k++) s.Box(new Vector3(-18.2f + 0.2f * k, -9.4f + 1.5f * k, bay * 0.5f), new Vector3(0.5f, 0.5f, bay));
                for (int k = 0; k < 2; k++) s.Box(new Vector3(-18.6f, -7.9f, bay * (0.25f + 0.5f * k)), new Vector3(0.9f, 4.6f, 0.3f));
            });
            Put(way, "Sleepers", wood, s => { for (int k = -1; k <= 1; k += 2) for (int j = 0; j < 6; j++) s.Box(new Vector3(k * 6.4f, -17.1f, (j + 0.5f) * bay / 6f), new Vector3(4f, 0.36f, 0.7f)); });
            await Slices.Breath;
            Strew(way, bay);
            for (int i = 0; i < 15; i++)
            {
                await Slices.Breath;
                Transform t = Node("Lamp", Vector3.zero);
                Put(t, "Cable", iron, s => { for (int k = -1; k <= 1; k += 2) Cable(s, new Vector3(k * 13f, 13.2f, 0f), new Vector3(k * 13f, 13.2f, Span / 15f), 0.8f, 0.12f, 6); for (int k = -1; k <= 1; k += 2) s.Lathe(new[] { new Vector2(0.2f, 0.7f), new Vector2(0.8f, 0f) }, 10, new Vector3(k * 13f, 12.3f, 0f), Quaternion.identity); });
                bool dead = i % 5 == 2;
                if (!dead) Put(t, "Bulbs", lamp, s => { for (int k = -1; k <= 1; k += 2) s.Lump(new Vector3(k * 13f, 12.1f, 0f), Vector3.one * 0.4f, Quaternion.identity, 0f, 8, 5); });
                Item it = Set(t, i, 15, 0.2f);
                if (dead) continue;
                Glows(it, new List<Vector3> { new Vector3(-13f, 12f, -0.6f), new Vector3(13f, 12f, -0.6f) }, 8f, Lit, 0.4f);
                for (int k = -1; k <= 1; k += 2) Glow(it, new Vector3(k * 13f, -16.4f, 0f), new Vector2(11f, 13f), Lit, 0.2f, new Vector3(90f, 0f, 0f));
            }
            // The crew: suits in a row along the wall, each clipped to the one line, heads down.
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                Transform t = Node("The Line", Vector3.zero);
                Sculpt body = new Sculpt(), glass = new Sculpt(), line = new Sculpt();
                Cable(line, new Vector3(16.9f, -11.8f, -11f), new Vector3(16.9f, -11.8f, 11f), 0.4f, 0.1f, 12);
                for (int k = 0; k < 9; k++)
                {
                    float z = (k - 4) * 2.3f + 0.7f * (Hash(i * 9 + k, 10) - 0.5f), slump = 0.35f * Hash(i * 9 + k, 11);
                    var hip = new Vector3(17f, -15.4f - slump, z);
                    if (i == 3 && k == 5) continue;     // one of them got loose
                    Vector3 neck = hip + new Vector3(0.1f, 1.7f, 0.2f * slump), head = neck + new Vector3(-0.35f - slump * 0.5f, 0.45f, 0f);
                    body.Tube(new[] { hip, hip + Vector3.up * 0.9f, neck }, new[] { 0.5f, 0.6f, 0.36f }, 9).Lump(head, Vector3.one * 0.46f, Quaternion.identity, 0f, 9, 6).Box(hip + new Vector3(0.6f, 1.1f, 0f), new Vector3(0.6f, 1.3f, 0.9f));
                    for (int e = -1; e <= 1; e += 2) body.Rod(hip + new Vector3(0f, 0f, e * 0.28f), hip + new Vector3(-0.35f, -1.2f, e * 0.34f), 0.25f, 7).Rod(neck + new Vector3(0f, -0.1f, e * 0.5f), neck + new Vector3(-0.5f, -1.3f, e * 0.5f), 0.18f, 7);
                    glass.Lump(head + new Vector3(-0.2f, -0.08f, 0f), new Vector3(0.34f, 0.26f, 0.34f), Quaternion.identity, 0f, 8, 5);
                    line.Beam(neck + Vector3.up * -0.4f, new Vector3(16.9f, -12f, z), 0.07f);
                }
                Part(t, "Suits", body.Done("suits"), suit, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Visors", glass.Done("visors"), visor, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Line", line.Done("safety line"), iron, Vector3.zero, Vector3.zero, Vector3.one);
                Set(t, i, 5, 0.35f);
            }
            // Machines left where they stopped, on the other side.
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                Transform t = Node("Machine", Vector3.zero);
                Kitbash.Of(i % 2 == 0 ? "StriderOx_Core" : "GalacticLeopard_Main_Hold").Fit(6.5f).Coat(ochre).Put(t, new Vector3(-17.4f, -14.6f, 0f), new Vector3(0f, 30f * (i % 3 - 1), 0f));
                Kitbash.Of("StriderOx_Arm").Fit(7f).Coat(iron).Put(t, new Vector3(-17f, -12.4f, -4.4f), new Vector3(-24f - 9f * (i % 3), 0f, 0f));
                Put(t, "Muck", rock[1], s => { for (int k = 0; k < 7; k++) { float big = 0.8f + 1.4f * Hash(i * 7 + k, 12); Boulder(s, new Vector3(-13f - 6f * Hash(i * 7 + k, 13), -17f, 5f + 6f * Hash(i * 7 + k, 14)), new Vector3(big, big * 0.7f, big), i * 7 + k, 0.2f, 8, 5); } });
                Light(t, new Vector3(-16.4f, -9.9f, 0f), 0.45f, new Color(1f, 0.36f, 0.05f), Hash(i, 15), 0.7f);
                Set(t, i, 7, 0.65f);
            }
            Motes(6, 24, 0.2f, -0.6f, 1f, 0.35f, Lit, 20);
            Lying(12, -16.5f, -14f, 20f, new Vector2(11f, 2.6f), 0.24f, Dusty);
        }

        /// <summary>The borer that cut the main drive, standing where it stopped: a wheel of cutters as wide as the drive, its work lamps on.</summary>
        Transform Borer()
        {
            Transform end = Node("The Borer", Vector3.zero);
            Material[] steel = FarTones(t => Color.Lerp(Steel, t.Accent, 0.45f) * 0.85f), rock = FarTones(t => Color.Lerp(t.Rock, t.Accent, 0.35f) * 0.8f), paint = FarTones(t => Color.Lerp(Ochre, t.Accent, 0.25f) * 0.9f);
            var sun = new Vector3(-0.5f, 0.75f, -0.55f);
            FarWall(end, Vector2.up * 4f, a => 37f + 2f * Mathf.Sin(a * 8f), rock, p => 0.8f * Mathf.Exp(-(Vector2.Distance(p, Vector2.up * 4f) - 37f) / 15f) * (0.55f + 0.45f * Mathf.Clamp01(p.y / 30f + 0.5f)), Distant(t => t.Background * 0.8f), 30, 52);
            Transform wheel = Joint(end, new Vector3(0f, 4f, 2f));
            Sculpt disc = new Sculpt(), arms = new Sculpt(), teeth = new Sculpt();
            disc.Tube(new[] { new Vector3(0f, 0f, 9f), new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -0.6f), new Vector3(0f, 0f, -1.4f) }, new[] { 33f, 33f, 30f, 12f }, 44);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Tunnel.TwoPi / 8f + 0.2f;
                Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                arms.Box(q * new Vector3(18f, 0f, -2.6f), new Vector3(27f, 4.4f, 2.6f), q).Box(q * new Vector3(24f, 5.2f, -2.2f), new Vector3(11f, 1.1f, 2f), q);
                for (int j = 0; j < 7; j++)
                {
                    // Roller cutters in their saddles.
                    Vector3 c = q * new Vector3(8f + 3.7f * j, 0f, -4.4f);
                    teeth.Tube(new[] { c - q * new Vector3(0.7f, 0f, 0f), c - q * new Vector3(0.12f, 0f, 0f), c + q * new Vector3(0.12f, 0f, 0f), c + q * new Vector3(0.7f, 0f, 0f) }, new[] { 0.7f, 1.6f, 1.6f, 0.7f }, 12);
                    if (j < 6) arms.Box(q * new Vector3(9.8f + 3.7f * j, 0f, -4.2f), new Vector3(0.9f, 3.2f, 1.4f), q);
                }
                Vector3 bucket = q * new Vector3(32.6f, 0f, -1.5f);
                teeth.Box(bucket, new Vector3(2.6f, 5f, 4f), q * Quaternion.Euler(0f, 0f, 16f));
            }
            arms.Lathe(new[] { new Vector2(0f, 0f), new Vector2(4.6f, 0.4f), new Vector2(6f, 2.4f), new Vector2(6.6f, 5f) }, 20, new Vector3(0f, 0f, -6f), Quaternion.Euler(90f, 0f, 0f));
            Relief(wheel, disc.Done("borer disc"), new[] { steel[0], steel[1], steel[2] }, sun);
            Relief(wheel, arms.Done("borer arms"), paint, sun);
            Relief(wheel, teeth.Done("borer cutters"), steel, sun, -0.12f);
            var fallen = new Sculpt();
            for (int k = 0; k < 34; k++) { float x = 80f * (Hash(k, 31) - 0.5f), big = 2f + 4.4f * Hash(k, 32); fallen.Lump(new Vector3(x, -34f + 0.12f * (40f - Mathf.Abs(x)) + 5f * Hash(k, 33), -9f - 5f * Hash(k, 34)), new Vector3(big * 1.2f, big * 0.8f, big), Quaternion.Euler(0f, 0f, 60f * Hash(k, 35)), 0.2f, 8, 5); }
            Relief(end, fallen.Done("borer muck"), new[] { rock[0], rock[1], rock[2], rock[3] }, sun);
            Veil v = Before(end);
            var bulbs = new Sculpt();
            for (int k = 0; k < 5; k++)
            {
                var at = new Vector3((k - 2) * 15f, 36f - 1.6f * (k - 2) * (k - 2), -6f);
                bulbs.Box(at, new Vector3(2.2f, 1.1f, 0.6f));
                v.Glow(at + Vector3.back * 4f, new Vector3(17f, 17f, 1f), t => t.Accent * 0.4f);
                v.Glow(at + new Vector3(0f, -13f, -5f), new Vector3(20f, 40f, 1f), t => t.Accent * 0.09f);
            }
            MeshKit.Child(end, "Work Lamps", bulbs.Done("borer lamps"), Distant(t => Color.Lerp(t.Accent, Color.white, 0.4f) * 1.6f), Vector3.zero, Vector3.zero);
            return end;
        }

        // ---------------------------------------------------------------- the Seam

        /// <summary>Where a round went through into nothing: the last steel set hanging, drill holes round the edge, crystal in the break.</summary>
        async void Breakthrough()
        {
            Transform g = Node("Breakthrough", Vector3.zero);
            Material[] rock = Tones(t => t.Rock, 0.4f, 0.95f, Surface.Rock, 13f);
            await Slices.Breath;
            Bored(g, "Rock", Bore((a, u) => 14.8f + 1.8f * Mathf.Abs(Mathf.Sin(a * 4f + u * 2f)) + 2.4f * Hash(Mathf.RoundToInt(a * 6f), 40) + 5f * u * u, a => 95f, -12f, 14f, 54, 5f, 4, (a, r, face) => face == 0 ? 2 : 1), rock);
            Put(g, "Bent Sets", Solid(t => Steel * 0.55f, 0.08f, Surface.Plate, 4f), s =>
            {
                for (int ring = 0; ring < 3; ring++)
                    for (int k = 0; k < 22; k++)
                    {
                        if (ring > 0 && Hash(k / 3, ring + 41) < 0.3f) continue;
                        float A(int j) => -0.35f + j * (Mathf.PI + 0.7f) / 22f;
                        Vector3 P(int j) => Out(Around(A(j), 17.4f + ring * 1.1f + 0.7f * ring * Mathf.Sin(j * 0.45f + ring), -14.5f - 4.5f * ring + 0.8f * ring * Mathf.Sin(j * 0.35f)), 0.6f);
                        s.Beam(P(k), P(k + 1), 0.8f);
                    }
                for (int k = 0; k < 9; k++) s.Rod(Around(0.36f * k + 0.1f, 20f, -11f), Around(0.36f * k + 0.12f + 0.1f * Hash(k, 42), 19f, -17f - 3f * Hash(k, 39)), 0.16f, 6);
            });
            var bits = new Sculpt();
            for (int k = 0; k < 40; k++)
            {
                await Slices.Breath;
                float a = k * 2.399f, r = 17.5f + 20f * Hash(k, 43);
                Vector3 foot = Around(a, r + 1f, 16.5f), way = new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 1f).normalized;
                Crystal(bits, foot, way, 0.4f + 0.8f * Hash(k, 44), 2.5f + 5f * Hash(k, 45));
            }
            await Slices.Breath;
            Part(g, "Crystal", bits.Done("break crystal"), Solid(t => Color.Lerp(t.Rock, t.Accent, 0.6f) * 0.6f, 0.6f), Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Boulders", rock[1], s => { for (int k = 0; k < 20; k++) { float big = 1.5f + 2.6f * Hash(k, 46); Boulder(s, new Vector3(34f * (Hash(k, 47) - 0.5f), -19f - 3f * Hash(k, 48), -16f - 7f * Hash(k, 49)), new Vector3(big, big * 0.75f, big), k, 0.16f); } });
            await Slices.Breath;
            Portal(g);
        }

        // The crack leans: Along runs up it, Across from its foot wall to its hanging wall.
        const float Lean = 34f * Mathf.Deg2Rad;
        static readonly Vector2 Along = new Vector2(Mathf.Sin(Lean), Mathf.Cos(Lean)), Across = new Vector2(Mathf.Cos(Lean), -Mathf.Sin(Lean));

        /// <summary>How far each wall stands off the middle: the crack opens and closes, one side's bays facing the other's.</summary>
        static float Gape(float side, float v, float u) => 23f + 4.2f * Mathf.Sin(u * 2f + v * 0.05f) + 2.2f * side * Mathf.Sin(u * 3f + 1f) + 1.8f * Mathf.Sin(v * 0.19f + u * 2f + side) + Mathf.Max(0f, Mathf.Abs(v) - 30f) * -0.24f;

        async void Seam()
        {
            Material[] rock = Tones(t => t.Rock, 0.4f, 1.05f, Surface.Rock, 16f);
            Material[] glass = { Solid(t => Color.Lerp(t.Rock, t.Accent, 0.45f) * 0.55f, 0.4f), Solid(t => Color.Lerp(t.Rock, t.Accent, 0.65f) * 0.7f, 0.6f), Solid(t => Color.Lerp(t.Accent, Color.white, 0.35f) * 0.8f, 0.8f) };
            Material vein = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.5f) * 0.34f, 0.5f, Surface.Ice, 7f);
            const int n = 19, rows = 40;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // Slabs let go along the lean of it, so the beds run the way the crack does.
                Long("Fault", rows, r =>
                {
                    float u = r * Tunnel.TwoPi / rows;
                    var p = new Vector2[n];
                    for (int k = 0; k < n; k++)
                    {
                        float v = -72f + 8f * k + 1.2f * Mathf.Sin(u * 3f + k * 2f);
                        p[k] = Along * v + Across * (side * (Gape(side, v, u) + 1.9f * (k % 2)));
                    }
                    return p;
                }, new[] { rock[0], rock[1], rock[2], rock[3], vein }, e => e == (side > 0f ? 11 : 6) ? 4 : (side > 0f ? 0 : 1) + e % 3, side);
            }
            // The crystal, growing out of both walls along the vein, big ones leaning up the crack.
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, z = (i + 0.5f * Hash(i, 50)) * Span / 26f, u = Turn(Back + z), at = (side > 0f ? 20f : -20f) + 22f * (Hash(i, 51) - 0.5f);
                Transform t = Node("Crystal", Vector3.zero);
                var c = new[] { new Sculpt(), new Sculpt(), new Sculpt() };
                Vector3 foot = Along * at + Across * (side * (Gape(side, at, u) + 1.6f));
                float great = i % 4 == 0 ? 1.7f : 1f;
                for (int k = 0; k < 11; k++)
                {
                    float tall = (4f + 7f * Hash(i * 11 + k, 52)) * great, thick = tall * (0.11f + 0.05f * Hash(i * 11 + k, 53));
                    Vector3 from = foot + (Vector3)Along * (9f * (Hash(i * 11 + k, 54) - 0.5f)) + Vector3.forward * (8f * (Hash(i * 11 + k, 55) - 0.5f));
                    Vector3 way = ((Vector3)Across * -side + (Vector3)Along * (1.5f * (Hash(i * 11 + k, 56) - 0.35f)) + Vector3.forward * (1.3f * (Hash(i * 11 + k, 57) - 0.5f))).normalized;
                    // Shortened until its point is out of the lane, however it leans.
                    for (int cut = 0; cut < 12 && Nearest(from, from + way * tall) < 14f + thick; cut++) tall *= 0.84f;
                    if (tall > thick * 1.5f) Crystal(c[k % 5 == 0 ? 2 : k % 2], from, way, thick, tall);
                }
                for (int k = 0; k < 3; k++) Part(t, "Crystal", c[k].Done("seam crystal"), glass[k], Vector3.zero, Vector3.zero, Vector3.one);
                Item it = Stand(t, 0f, 0f, Back + z);
                Glow(it, foot - (Vector3)Across * (side * 2f) + Vector3.back * 2f, new Vector2(24f, 24f) * (0.7f + 0.3f * great), Lit, 0.15f);
            }
            // Blocks that slid down and jammed where the crack is tight, far below and far above.
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float v = (i % 2 == 0 ? -1f : 1f) * (31f + 14f * Hash(i, 60)), big = 7f + 4.5f * Hash(i, 61);
                Vector2 at = Along * v + Across * (12f * (Hash(i, 62) - 0.5f));
                Stream("Chockstone", Crag(i % 5, 2), rock[1 + i % 2], new Vector3(at.x, at.y, Back + (i + 0.5f) * Span / 14f), new Vector3(Hash(i, 63), Hash(i, 64), Hash(i, 65)) * 360f, new Vector3(big * 1.3f, big, big));
            }
            // Ropes and a ladder the first of them went down by.
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                Transform t = Node("Ladders", Vector3.zero);
                Put(t, "Ladder", Solid(x => Steel * 0.7f, 0.08f), s =>
                {
                    Vector3 a = Along * 40f - Across * 17.6f, b = Along * -40f - Across * 17.6f, w = Vector3.forward * 0.8f;
                    a = Out(a, 0.5f); b = Out(b, 0.5f);
                    s.Beam(a - w, b - w, 0.2f).Beam(a + w, b + w, 0.2f);
                    for (int k = 1; k < 50; k++) { Vector3 p = Vector3.Lerp(a, b, k / 50f); s.Beam(p - w, p + w, 0.12f); }
                    Cable(s, a + w * 4f, b + w * 5f, 0f, 0.14f, 6);
                });
                Set(t, i, 5);
            }
            Motes(8, 26, 0.26f, 0.7f, 1f, 0.6f, Lit, 70);
        }

        /// <summary>How near a straight line comes to the lane's middle.</summary>
        static float Nearest(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            return (a + d * Mathf.Clamp01(-Vector2.Dot(a, d) / Mathf.Max(1e-4f, d.sqrMagnitude))).magnitude;
        }

        /// <summary>The Druse: the seam's heart, a hollow in the shape of an eye, leaning with the crack, all its points turned in on one light.</summary>
        Transform Druse()
        {
            Transform end = Node("The Druse", Vector3.zero);
            Material[] rock = FarTones(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.75f), glass = FarTones(t => Color.Lerp(t.Accent, Color.white, 0.35f) * 1.05f, 7, 0.9f);
            var mid = new Vector2(0f, 6f);
            float Eye(float a) { float b = a - (Mathf.PI * 0.5f - Lean); return 1f / Mathf.Sqrt(Mathf.Pow(Mathf.Cos(b) / 54f, 2f) + Mathf.Pow(Mathf.Sin(b) / 25f, 2f)); }
            FarWall(end, mid, Eye, rock, p => { Vector2 d = p - mid; float e = d.magnitude / Eye(Mathf.Atan2(d.y, d.x)); return 0.85f * Mathf.Exp(-(e - 1f) * 1.8f); }, Distant(t => Color.Lerp(t.Fog, t.Accent, 0.3f)), 80, 60);
            for (int ring = 0; ring < 3; ring++)
            {
                var s = new Sculpt();
                int count = 46 - ring * 10;
                for (int k = 0; k < count; k++)
                {
                    float a = (k + 0.6f * Hash(k, ring + 81)) * Tunnel.TwoPi / count, r = Eye(a) * (1.06f - 0.17f * ring), tall = r * (0.24f + 0.3f * Hash(k, ring + 84)), aim = a + 0.5f * (Hash(k, ring + 87) - 0.5f);
                    var foot = new Vector3(mid.x + Mathf.Cos(a) * r, mid.y + Mathf.Sin(a) * r, 3f * ring - 3f);
                    Crystal(s, foot, new Vector3(-Mathf.Cos(aim), -Mathf.Sin(aim), -0.35f).normalized, tall * (0.09f + 0.06f * Hash(k, ring + 90)), tall);
                }
                Relief(end, s.Done("druse"), glass, new Vector3(-0.35f, 0.7f, -0.45f), 0.22f - 0.13f * ring);
            }
            Veil v = Before(end);
            v.Glow(new Vector3(mid.x, mid.y, -14f), new Vector3(74f, 84f, 1f), t => Color.Lerp(t.Accent, Color.white, 0.25f) * 0.4f);
            v.Glow(new Vector3(mid.x, mid.y, -15f), new Vector3(150f, 150f, 1f), t => t.Accent * 0.16f);
            return end;
        }

        // ---------------------------------------------------------------- the Floor No Crew Reached

        /// <summary>Where the props gave: the roof lying across the way in blocks, steel crushed under it, one hole left.</summary>
        async void RoofFall()
        {
            Transform g = Node("Roof Fall", Vector3.zero);
            Material[] rock = Tones(t => t.Rock, 0.36f, 0.85f, Surface.Rock, 11f);
            await Slices.Breath;
            Bored(g, "Rock", Bore((a, u) => 15f + 2.4f * Mathf.Abs(Mathf.Sin(a * 2.5f + 1.2f)) + 1.8f * Hash(Mathf.RoundToInt(a * 8f), 100) + 1.5f * u, a => 95f, -11f, 14f, 50, 5f, 4, (a, r, face) => face == 0 ? 2 : 1), rock);
            await Slices.Breath;
            for (int tone = 0; tone < 3; tone++)
                Put(g, "Blocks", rock[1 + tone], s =>
                {
                    for (int k = tone; k < 42; k += 3)
                    {
                        // Slabs, not boulders: it came off along its beds.
                        float a = k * 2.399f, big = 2.6f + 4.6f * Hash(k, 101), r = 16f + big * 1.2f + 15f * Hash(k, 102) * Hash(k, 103), thin = 0.34f + 0.3f * Hash(k, 104);
                        Boulder(s, Around(a, r, -14f - 5f * Hash(k, 105) - (Mathf.Sin(a) < 0f ? 5f : 0f)), new Vector3(big, big * thin, big * 0.8f), k, 0.1f, 9, 6);
                    }
                });
            Put(g, "Crushed Steel", Solid(t => Steel * 0.5f, 0.08f, Surface.Plate, 4f), s =>
            {
                for (int k = 0; k < 11; k++)
                {
                    float a = 0.4f + k * 0.55f;
                    Vector3 p = Around(a, 17f + 5f * Hash(k, 106), -13f), q = Around(a + 0.5f * (Hash(k, 107) - 0.5f), 21f + 12f * Hash(k, 108), -23f - 5f * Hash(k, 109)), m = Out((p + q) * 0.5f + new Vector3(0f, 2.5f * (Hash(k, 110) - 0.5f), -2f), 0.8f);
                    s.Beam(Out(p, 0.8f), m, 0.8f).Beam(m, Out(q, 0.8f), 0.8f);
                }
            });
            Light(g, new Vector3(-18.6f, -13f, -20f), 0.6f, Amber, 0f, 0f);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>How much of the roof has come down at a place along, 0 to 1.</summary>
        static float Fallen(float u) => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * 2f + 0.8f)), 2f);

        async void LastFloor()
        {
            // The rock of the Overseer's own gallery, so that its mouth is a narrowing of this one.
            Material[] rock = Tones(t => t.Rock, 0.36f, 0.78f, Surface.Rock, 7f);
            Material dead = Solid(t => Steel * 0.45f, 0.08f, Surface.Plate, 4f), shard = Solid(t => new Color(0.1f, 0.42f, 0.3f), 0.5f);
            Shell("Raw Gallery", 43, 44, 236f, -56f, (a, u) =>
            {
                // Round where it was bored, broken wherever a bed has dropped out of the roof.
                float r = 21f + 1.2f * Mathf.Sin(a * 5f + 1.3f + u) + 0.9f * Mathf.Sin(a * 11f - u * 2f) + 0.8f * Mathf.Sin(u * 4f + a * 3f), fell = 9f * Mathf.Max(0f, Mathf.Sin(a)) * Fallen(u);
                return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * (r + fell));
            }, rock, (e, a) => Bed(a));
            Ground("Fallen Floor", 22f, 15, 40, (x, u) => -17.2f + 0.9f * Mathf.Sin(x * 0.7f + u * 3f) + 0.7f * Mathf.Sin(x * 0.33f - u * 5f) + 0.006f * x * x, rock[1]);
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                // What fell, in slabs with their broken edges up, and what is still to fall.
                Transform t = Node("Slabs", Vector3.zero);
                float late = 0.6f * Hash(i, 119), z = (i + late) * Span / 16f;
                for (int tone = 0; tone < 2; tone++)
                    Put(t, "Slabs", rock[1 + (i + tone) % 3], s =>
                    {
                        for (int k = tone; k < 8; k += 2)
                        {
                            float side = (i + k / 2) % 2 * 2f - 1f, big = 1.1f + 2.3f * Hash(i * 8 + k, 111);
                            Boulder(s, new Vector3(side * (6f + 11f * Hash(i * 8 + k, 112)), -17f - big * 0.2f, 11f * (Hash(i * 8 + k, 113) - 0.5f)), new Vector3(big, big * 0.42f, big * 0.85f), i * 8 + k, 0.12f, 9, 5);
                        }
                        if (tone == 0) for (int k = 0; k < 3; k++)
                            {
                                float x = 11f * (Hash(i * 3 + k, 114) * 2f - 1f), big = 1.8f + 1.8f * Hash(i * 3 + k, 115);
                                float a = Mathf.Acos(x / 21f), top = Mathf.Sin(a) * (21f + 9f * Mathf.Sin(a) * Fallen(Turn(Back + z + 5f * k - 5f)));
                                s.Lump(Out(new Vector3(x, top - 0.2f, 5f * k - 5f), big * 1.2f), new Vector3(big * 1.2f, big * 0.5f, big), Quaternion.Euler(18f * (Hash(k, i) - 0.5f), 90f * k, 26f * (Hash(i, k) - 0.5f)), 0.12f, 9, 5);
                            }
                    });
                if (i % 4 == 1) Put(t, "Lost Steel", dead, s => { float side = i % 8 == 1 ? 1f : -1f; s.Beam(new Vector3(side * 17f, -18f, -3f), new Vector3(side * 18.6f, -4f, 0f), 0.8f).Beam(new Vector3(side * 18.6f, -4f, 0f), new Vector3(side * 16.8f, 5f, 3f), 0.8f).Beam(new Vector3(side * 15f, -16.5f, 4f), new Vector3(side * 19f, -9f, -4f), 0.5f); });
                if (i % 3 == 0) { var c = new Sculpt(); for (int k = 0; k < 6; k++) { float a = -0.55f + 0.4f * Hash(i, 116) + 0.3f * (Hash(k, i + 141) - 0.5f); if (i % 2 == 1) a = Mathf.PI - a; Crystal(c, Around(a, 23.5f, 5f * (Hash(k, i + 142) - 0.5f)), new Vector3(-Mathf.Cos(a), -Mathf.Sin(a) + 0.3f, 0.3f * (k % 3 - 1)).normalized, 0.5f + 0.3f * Hash(k, i + 117), 3.2f + 4.6f * Hash(k, i + 118)); } Part(t, "Shards", c.Done("last crystal"), shard, Vector3.zero, Vector3.zero, Vector3.one); }
                Set(t, i, 16, late);
            }
            // Grit coming down in threads from the cracks: this roof has not finished.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Item it = Set(Node("Grit", Vector3.zero), i, 9);
                Glow(it, new Vector3(side * (15.2f + 2f * Hash(i, 120)), 1f, 0f), new Vector2(1.7f, 40f), t => Color.Lerp(t.Rock, t.Accent, 0.3f), 0.3f);
            }
            Motes(8, 26, 0.17f, -14f, 6f, 0.45f, t => Color.Lerp(t.Rock, Color.white, 0.4f), 121);
            Lying(18, -16f, -12.5f, 17f, new Vector2(12f, 3.4f), 0.34f, Dusty);
        }

        /// <summary>The end of it: a hill of fallen roof, and over it a chimney broken right up to the outside, a little cold light in it.</summary>
        Transform Chimney()
        {
            Transform end = Node("The Chimney", Vector3.zero);
            Material[] rock = FarTones(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.95f);
            var mid = new Vector2(3f, 37f);
            FarWall(end, mid, a => (Mathf.Sin(a) > 0f ? 17f : 10f) * (1f + 0.22f * Mathf.Sin(a * 3f + 0.5f)), rock, p =>
            {
                Vector2 d = p - mid;
                float cone = d.y < 0f ? 0.6f * Mathf.Exp(-Mathf.Abs(d.x) / (10f - 0.32f * d.y)) : 0f;
                return cone + 0.8f * Mathf.Exp(-(d.magnitude - 12f) / 7f);
            }, Distant(t => Color.Lerp(t.Accent, Color.white, 0.3f) * 0.85f), 130, 50);
            var hill = new Sculpt();
            for (int k = 0; k < 74; k++)
            {
                float x = 46f * (Hash(k, 131) + Hash(k, 132) - 1f), top = 4f - 0.75f * Mathf.Abs(x - 3f), big = 3f + 4.4f * Hash(k, 133);
                hill.Lump(new Vector3(x, Mathf.Lerp(-36f, top, Mathf.Sqrt(Hash(k, 134))), -5f - 7f * Hash(k, 135)), new Vector3(big * 1.25f, big * 0.55f, big), Quaternion.Euler(20f * Hash(k, 136), 0f, 70f * (Hash(k, 137) - 0.5f)), 0.12f, 8, 5);
            }
            Relief(end, hill.Done("chimney hill"), rock, new Vector3(0.1f, 0.95f, -0.3f), 0.06f);
            var lost = new Sculpt();
            for (int k = 0; k < 7; k++) lost.Beam(new Vector3(-30f + 9f * k, -22f + 6f * Hash(k, 138), -14f), new Vector3(-26f + 9f * k + 9f * (Hash(k, 139) - 0.5f), -6f + 12f * Hash(k, 140), -15f), 0.8f);
            Relief(end, lost.Done("lost steel"), new[] { rock[0], rock[1] }, new Vector3(0f, 1f, 0f));
            Veil v = Before(end);
            v.Glow(new Vector3(3f, 12f, -20f), new Vector3(34f, 92f, 1f), t => t.Accent * 0.24f);
            v.Glow(new Vector3(3f, 38f, -9f), new Vector3(62f, 58f, 1f), t => t.Accent * 0.3f);
            for (int k = 0; k < 4; k++) v.Cloud(Look.CloudCard(k), true, new Vector3((k - 1.5f) * 17f, -12f + 3f * (k % 2), -21f), new Vector3(19f, 7f, 1f), t => t.Accent * 0.09f);
            return end;
        }
    }
}
