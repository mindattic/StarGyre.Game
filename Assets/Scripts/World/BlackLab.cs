using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 53, Black Lab (RSG-T280): a station with every light on and nobody in it. The White Ward, a clean corridor of panels
    /// and observation windows. Through the frame of a vault door the Tank Hall, green and wet, where what is in the
    /// tanks turns over to face you as you pass. And through an airlock the Containment Hall, dark, with the Warden's rail along
    /// its roof.
    /// </summary>
    public sealed class BlackLab : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<BlackLab>(53);

        static readonly Color Green = new Color(0.35f, 1f, 0.45f), Cold = new Color(0.82f, 0.93f, 1f), Warn = new Color(1f, 0.32f, 0.16f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The White Ward", Build = Ward, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.62f, 0.67f, 0.7f); t.Accent = Cold;
                    t.Fog = new Color(0.16f, 0.185f, 0.2f); t.Background = new Color(0.05f, 0.06f, 0.07f);
                    t.FogStart = 34f; t.FogEnd = 170f;
                },
                Air = new Surrounds.Place()
            },
            new District
            {
                Name = "The Tank Hall", From = 0.3f, Gate = VaultFrame, Build = Tanks, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.33f, 0.41f, 0.38f); t.Accent = Green;
                    t.Fog = new Color(0.03f, 0.075f, 0.055f); t.Background = new Color(0.008f, 0.024f, 0.018f);
                    t.FogStart = 22f; t.FogEnd = 138f;
                },
                Air = new Surrounds.Place()
            },
            new District
            {
                Name = "The Containment Hall", From = 0.62f, Gate = Airlock, Build = Containment, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.4f, 0.47f); t.Accent = new Color(0.6f, 0.78f, 1f);
                    t.Fog = new Color(0.04f, 0.055f, 0.08f); t.Background = new Color(0.011f, 0.016f, 0.026f);
                    t.FogStart = 28f; t.FogEnd = 158f;
                },
                Air = new Surrounds.Place()
            }
        };

        /// <summary>What is in a tank: it hangs with its back to the hall until you come, and then it has turned round.</summary>
        sealed class Kept { public Item It; public Transform T; public float Side, Seed; public MeshRenderer Glow; }
        static Material halo;
        readonly List<Kept> kept = new List<Kept>();

        protected override void Stir(float dt)
        {
            foreach (Kept k in kept)
            {
                if (!k.It.T.gameObject.activeSelf) continue;
                float z = k.It.Pos.z, turned = Ease(64f, 34f, z + 6f * k.Seed), about = k.Side > 0f ? 0f : 180f;
                float to = Mathf.Atan2(-22.5f * k.Side, -Mathf.Clamp(z, -20f, 30f)) * Mathf.Rad2Deg - about, away = (k.Side > 0f ? 60f : -60f) - about;
                k.T.localRotation = Quaternion.Euler(4f * Mathf.Sin(Clock * 0.5f + k.Seed * 9f), away + Mathf.DeltaAngle(away, to) * turned, 5f * Mathf.Sin(Clock * 0.37f + k.Seed * 5f));
                Look.Fade(k.Glow, k.It.Home.Seen.Accent * ((0.2f + 0.12f * turned) * Ease(130f, 80f, z) * Ease(-12f, 8f, z)), Color.black, 0.999f);
            }
        }

        Material Panel(float how, float tile = 9f) => Solid(t => t.Rock * how, 0.09f, Surface.Plate, tile);

        // ---------------------------------------------------------------- the White Ward

        const float Side = 19.5f, Top = 17.5f, Down = -18.5f;

        async void Ward()
        {
            // Clean panels carry no texture: what gives them shape is their joints, their ribs and the light.
            Material white = Solid(t => t.Rock * 0.74f, 0.14f), grey = Solid(t => t.Rock * 0.42f, 0.1f), floor = Solid(t => t.Rock * 0.36f, 0.08f, Surface.Plate, 11f), dark = Solid(t => t.Rock * 0.1f, 0.03f);
            Material lamp = Shine(t => t.Accent * 1.15f), line = Shine(t => Green * 0.6f), screen = Shine(t => Color.Lerp(Green, t.Accent, 0.4f) * 0.7f);
            white.SetFloat("_Smoothness", 0.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Loft("Ward", Period, 80, r =>
                {
                    float rib = r % 16 == 0 ? 0.9f : 0f, joint = r % 4 == 2 ? 0.06f : 0f;
                    return new[]
                    {
                        new Vector2(0f, Down), new Vector2(side * 13f, Down), new Vector2(side * 13.6f, Down + 0.5f), new Vector2(side * (Side - 1.6f), Down + 0.5f), new Vector2(side * (Side - rib), Down + 3.4f), new Vector2(side * (Side - rib - 0.5f), -9.4f),
                        new Vector2(side * (Side + 0.5f + joint), -8.9f), new Vector2(side * (Side + 0.5f - rib), 7.6f), new Vector2(side * (Side - rib - 0.5f), 8.1f), new Vector2(side * (Side - rib - 1f), 12.4f), new Vector2(side * 14f, Top - rib * 0.5f), new Vector2(side * 9.4f, Top + 0.4f),
                        new Vector2(side * 9f, Top + 1.5f), new Vector2(side * 6.4f, Top + 1.5f), new Vector2(side * 6f, Top + 0.4f), new Vector2(0f, Top + 0.4f)
                    };
                }, new[] { white, grey, floor, lamp, line }, (r, e) => e == 0 ? 2 : e == 1 ? 4 : e < 4 ? 1 : e == 12 ? r % 16 == 0 || r % 16 == 15 ? 1 : 3 : e == 5 || e == 7 || e == 11 || e == 13 ? 1 : 0, side);
            }
            // Rooms behind glass: dark, a bench in each, and the screens still running.
            var room = new Mesh[2][];
            for (int v = 0; v < 2; v++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(4);
                const float x = 19.6f;
                s[1].Box(new Vector3(x + 0.4f, 0f, 0f), new Vector3(0.2f, 12f, 19f));
                for (int k = -1; k <= 1; k += 2) s[0].Box(new Vector3(x, k * 6.2f, 0f), new Vector3(1.3f, 0.7f, 20f)).Box(new Vector3(x, 0f, k * 9.8f), new Vector3(1.3f, 12.4f, 0.7f)).Box(new Vector3(x, 0f, k * 3.2f), new Vector3(0.9f, 12f, 0.34f));
                for (int k = 0; k < 3; k++)
                {
                    float z = -6.4f + 6.4f * k;
                    s[0].Box(new Vector3(x + 0.1f, -4.2f, z), new Vector3(0.3f, 0.3f, 5f)).Box(new Vector3(x + 0.1f, -5.1f, z - 1.8f), new Vector3(0.3f, 1.6f, 0.3f)).Box(new Vector3(x + 0.1f, -5.1f, z + 1.8f), new Vector3(0.3f, 1.6f, 0.3f));
                    if (Hash(k, v + 400) > 0.3f) s[2].Box(new Vector3(x + 0.1f, -2.6f, z + 0.6f), new Vector3(0.2f, 1.5f, 2.2f));
                    s[0].Tube(new[] { new Vector3(x + 0.1f, 6f, z), new Vector3(x + 0.1f, 3.8f, z) }, new[] { 0.1f, 0.1f }, 5);
                    if (Hash(k, v + 402) > 0.45f) s[3].Box(new Vector3(x + 0.1f, 3.6f, z), new Vector3(0.3f, 0.25f, 3f));
                    // Tall cabinets, a stool pushed over.
                    if (k != 1) s[0].Box(new Vector3(x + 0.15f, -1.4f, z + 2.6f), new Vector3(0.2f, 7f, 0.9f));
                }
                room[v] = Cast("Observation Room", false, s);
            }
            // Ten bays between the ribs, rooms and doors by turns down each side.
            const float bay = Span / 10f;
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Set("Observation Room", room[i / 2 % 2], new[] { grey, dark, screen, lamp }, (i / 2 * 4 + i % 2 + 0.5f) * bay, 0f, i % 2 == 1);
            Sculpt[] d = Sculpts(4);
            {
                // A sealed door: leaves meeting on a slant, its frame, a wheel, a lamp over it that says it is shut.
                const float x = 19f;
                d[0].Box(new Vector3(x, -2.4f, -4.9f), new Vector3(1.8f, 15f, 1.3f)).Box(new Vector3(x, -2.4f, 4.9f), new Vector3(1.8f, 15f, 1.3f)).Box(new Vector3(x, 5.4f, 0f), new Vector3(1.8f, 1.4f, 11f));
                d[1].Box(new Vector3(x + 0.7f, -2.4f, 0f), new Vector3(0.4f, 14.6f, 8.8f));
                for (int k = -1; k <= 1; k += 2)
                {
                    d[2].Face(new Vector3(x + 0.35f, -9.4f, k * 4.3f), new Vector3(x + 0.35f, 4.6f, k * 4.3f), new Vector3(x + 0.35f, 4.6f, k * 0.14f + 1.6f), new Vector3(x + 0.35f, -9.4f, k * 0.14f - 1.6f), Vector3.left);
                    for (int j = 0; j < 3; j++) d[0].Box(new Vector3(x + 0.2f, -6.4f + 4.2f * j, k * 3f), new Vector3(0.4f, 0.5f, 1.9f));
                }
                d[0].Lathe(new[] { new Vector2(1.5f, 0.2f), new Vector2(1.9f, 0.45f), new Vector2(1.9f, 0.7f), new Vector2(1.4f, 0.7f) }, 20, new Vector3(x + 0.6f, -2f, 0f), Quaternion.Euler(0f, 0f, 90f));
                for (int k = 0; k < 3; k++) { float a = k * 1.047f; d[0].Beam(new Vector3(x - 0.1f, -2f + 1.6f * Mathf.Sin(a), 1.6f * Mathf.Cos(a)), new Vector3(x - 0.1f, -2f - 1.6f * Mathf.Sin(a), -1.6f * Mathf.Cos(a)), 0.26f); }
                d[3].Box(new Vector3(x - 0.95f, 5.4f, 0f), new Vector3(0.12f, 0.5f, 3f));
            }
            Mesh[] door = Cast("Ward Door", false, d);
            Material shut = Shine(t => Warn * 0.95f);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Set("Ward Door", door, new[] { grey, dark, white, i % 3 == 0 ? line : shut }, (new[] { 2, 3, 6, 7, 4, 9 }[i] + 0.5f) * bay, 0f, new[] { 3, 7, 4 }.Contains(new[] { 2, 3, 6, 7, 4, 9 }[i]));
            // Cable trays and a duct under the roof; trolleys left standing along the wall.
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                Transform t = Node("Service Duct", Vector3.zero);
                Put(t, "Duct", grey, s =>
                {
                    s.Tube(new[] { new Vector3(-19f, 11f, 0f), new Vector3(-15.5f, 15.6f, 0f), new Vector3(-9f, 16.9f, 0f), new Vector3(9f, 16.9f, 0f), new Vector3(15.5f, 15.6f, 0f), new Vector3(19f, 11f, 0f) }, new[] { 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f }, 10);
                    for (int k = -2; k <= 2; k++) s.Tube(new[] { new Vector3(4.4f * k - 0.25f, 16.9f, 0f), new Vector3(4.4f * k + 0.25f, 16.9f, 0f) }, new[] { 0.95f, 0.95f }, 10);
                });
                Stand(t, 0f, 0f, Back + (i + 0.2f) * Span / 5f);
            }
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                float x = (i % 2 * 2f - 1f) * 16f;
                Transform t = Node("Trolley", Vector3.zero);
                Put(t, "Frame", grey, s => { for (int k = 0; k < 4; k++) s.Tube(new[] { new Vector3(x + (k % 2 - 0.5f) * 1.6f, Down + 0.8f, (k / 2 - 0.5f) * 4.6f), new Vector3(x + (k % 2 - 0.5f) * 1.6f, Down + 3.6f, (k / 2 - 0.5f) * 4.6f) }, new[] { 0.1f, 0.1f }, 5); s.Box(new Vector3(x, Down + 1.7f, 0f), new Vector3(1.8f, 0.15f, 4.8f)); });
                Put(t, "Cover", white, s => { s.Box(new Vector3(x, Down + 3.5f, 0f), new Vector3(1.9f, 0.35f, 5.2f)); if (i % 2 == 0) s.Lump(new Vector3(x, Down + 3.9f, 0.2f), new Vector3(0.75f, 0.5f, 2.1f), Quaternion.identity, 0.12f, 12, 6); });
                Stand(t, 0f, 0f, Back + (i + 0.65f) * Span / 7f);
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * 7.7f, 14f, (i + 0.5f) * Span / 10f), Vector3.zero, new Vector2(14f, 12f), 0.14f, t => t.Accent, 0.1f);
        }
        const float Period = Half;

        /// <summary>A shaft ring about the line of flight, its outline given as (radius, along).</summary>
        static void Turned(Sculpt s, int round, Vector3 at, params Vector2[] line) => s.Lathe(line, round, at, Quaternion.Euler(90f, 0f, 0f));

        // ---------------------------------------------------------------- the way in to the tanks: the vault's own frame, open

        Material wet, steel, pit, gloom;

        async void VaultFrame()
        {
            Transform g = Hole("Vault Frame", new[] { pit, steel, wet }, (a, u) => 16.6f, a => 74f, -10f, 10f, 0.1f, (a, r, face) => face == 0 ? 0 : r < 23f ? 1 : 2, false);
            Sculpt[] s = Sculpts(3);
            await Slices.Breath;
            foreach (float z in new[] { -10.6f, -3.6f, 3.6f, 10.6f }) Turned(s[0], 48, new Vector3(0f, 0f, z), new Vector2(17.4f, -1.3f), new Vector2(15f, -0.9f), new Vector2(14.7f, 0f), new Vector2(15f, 0.9f), new Vector2(17.4f, 1.3f));
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                for (int k = 0; k < 16; k++)
                {
                    float a = (k + 0.5f) * Tunnel.TwoPi / 16f;
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    s[0].Box(Around(a, 22f, e * 11f), new Vector3(5.4f, 5.6f, 2.4f), q);
                    s[1].Box(Around(a, 33f, e * 10.6f), new Vector3(12f, 11f, 1.6f), q).Box(Around(a, 50f, e * 10.4f), new Vector3(17f, 17f, 1.4f), q);
                    if (k % 2 == 0) s[2].Box(Around(a + 0.2f, 18.6f, e * 11.6f), new Vector3(0.5f, 2.6f, 0.4f), Quaternion.Euler(0f, 0f, (a + 0.2f) * Mathf.Rad2Deg));
                }
            }
            On(g, steel, s[0]);
            On(g, wet, s[1]);
            On(g, gloom, s[2]);
            // The door itself, swung back flat against the wall on the ward's side.
            Transform d = Joint(g, new Vector3(-37f, 0f, -15f));
            var leaf = new Sculpt();
            Turned(leaf, 40, Vector3.zero, new Vector2(0f, 2.6f), new Vector2(6f, 2.6f), new Vector2(6.4f, 1.6f), new Vector2(13f, 1.6f), new Vector2(13.6f, 2.8f), new Vector2(16f, 2.8f), new Vector2(16.4f, -1.8f), new Vector2(0f, -1.8f));
            await Slices.Breath;
            for (int k = 0; k < 8; k++) { float a = k * Tunnel.TwoPi / 8f; leaf.Box(Around(a, 14f, -1.9f), new Vector3(8f, 1.9f, 1.2f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            await Slices.Breath;
            MeshKit.Child(d, "Vault Door", leaf.Done("vault leaf"), steel, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Tank Hall

        async void Tanks()
        {
            wet = Panel(0.32f, 11f); steel = Panel(0.46f, 6f);
            pit = Solid(t => t.Rock * 0.13f, 0.04f, Surface.Plate, 8f);
            gloom = Shine(t => t.Accent * 0.55f);
            Material fluid = Shine(t => Color.Lerp(t.Fog, t.Accent, 0.24f) * 0.85f), flesh = Solid(t => Color.Lerp(t.Background, t.Rock, 0.12f), 0.06f, Surface.Hide, 3f), pool = Solid(t => Color.Lerp(t.Background, t.Accent, 0.06f), 0.3f), edge = Shine(t => Color.Lerp(t.Accent, Color.white, 0.35f) * 0.45f);
            pool.SetFloat("_Smoothness", 0.9f);
            ShipMirror.Sheen(pool, 0.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Loft("Tank Hall", Period, 20, r =>
                {
                    float rib = r % 4 == 0 ? 1.6f : 0f;
                    return new[]
                    {
                        new Vector2(side * 9f, -24f), new Vector2(side * 9.4f, -20f), new Vector2(side * 30f, -20f), new Vector2(side * (33f - rib), -18f), new Vector2(side * (33f - rib), 4f), new Vector2(side * (35f - rib), 5f), new Vector2(side * (35f - rib), 19f), new Vector2(side * (28f - rib), 27f), new Vector2(side * 12f, 31f - rib), new Vector2(0f, 32f - rib)
                    };
                }, new[] { wet, pit, steel }, (r, e) => e == 0 || e == 4 ? 1 : e == 1 ? 2 : 0, side);
            }
            await Slices.Breath;
            Loft("Drain", Period, 6, r => new[] { new Vector2(-9.2f, -23f), new Vector2(0f, -23.1f), new Vector2(9.2f, -23f) }, new[] { pool }, (r, e) => 0, 1f);

            // One tank: foot, crown, cage, and the lit fluid at the back of it, so that what hangs in it stands dark before the light.
            const float x = 22.5f, wide = 5.2f, foot = -13f, head = 10f;
            Mesh[] Tank(float hand)
            {
            Sculpt[] k3 = Sculpts(3);
            k3[0].Lathe(new[] { new Vector2(0f, -20f), new Vector2(7.6f, -20f), new Vector2(7.6f, -18f), new Vector2(6.4f, -16.4f), new Vector2(6.4f, foot - 0.4f), new Vector2(5.6f, foot), new Vector2(0f, foot) }, 24, new Vector3(x, 0f, 0f), Quaternion.identity);
            k3[0].Lathe(new[] { new Vector2(0f, head), new Vector2(5.6f, head), new Vector2(6.4f, head + 0.5f), new Vector2(6.4f, head + 3.4f), new Vector2(4.4f, head + 5.4f), new Vector2(2.4f, head + 6f), new Vector2(2f, head + 15f) }, 24, new Vector3(x, 0f, 0f), Quaternion.identity);
            for (int k = 0; k < 6; k++)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / 6f;
                k3[0].Beam(new Vector3(x + Mathf.Cos(a) * 5.7f, foot, Mathf.Sin(a) * 5.7f), new Vector3(x + Mathf.Cos(a) * 5.7f, head, Mathf.Sin(a) * 5.7f), 0.34f);
                k3[0].Tube(new[] { new Vector3(x + Mathf.Cos(a) * 4f, head + 5f, Mathf.Sin(a) * 4f), new Vector3(x + 5f + Mathf.Cos(a) * 3f, head + 10f, Mathf.Sin(a) * 5f), new Vector3(x + 9f, head + 7f, Mathf.Sin(a) * 7f) }, new[] { 0.42f, 0.42f, 0.42f }, 7);
            }
            foreach (float y in new[] { foot + 7.6f, head - 7.6f }) for (int k = 0; k < 24; k++) { float a = k * Tunnel.TwoPi / 24f, b = a + Tunnel.TwoPi / 24f; k3[0].Beam(new Vector3(x + Mathf.Cos(a) * 5.7f, y, Mathf.Sin(a) * 5.7f), new Vector3(x + Mathf.Cos(b) * 5.7f, y, Mathf.Sin(b) * 5.7f), 0.24f); }
            // The far half of the cylinder only, bright side in: seen from the lane and from ahead of it.
            for (int k = 0; k < 16; k++)
            {
                float a = hand * Mathf.Lerp(-0.62f, 2.2f, k / 16f), b = hand * Mathf.Lerp(-0.62f, 2.2f, (k + 1) / 16f);
                k3[1].Face(new Vector3(x + Mathf.Cos(a) * wide, foot, Mathf.Sin(a) * wide), new Vector3(x + Mathf.Cos(b) * wide, foot, Mathf.Sin(b) * wide), new Vector3(x + Mathf.Cos(b) * wide, head, Mathf.Sin(b) * wide), new Vector3(x + Mathf.Cos(a) * wide, head, Mathf.Sin(a) * wide), new Vector3(-Mathf.Cos(a), 0f, -Mathf.Sin(a)));
            }
            foreach (float a in new[] { 2.95f, 4.1f }) k3[2].Box(new Vector3(x + Mathf.Cos(a) * wide, (foot + head) * 0.5f, Mathf.Sin(a) * wide), new Vector3(0.09f, 19f, 0.09f));
            k3[2].Box(new Vector3(x - 6.5f, foot - 2f, 0f), new Vector3(0.12f, 0.6f, 1.8f));
            return Cast("Tank", false, k3);
            }
            Mesh[] right = Tank(1f), left = Tank(-1f);
            var forms = new[] { Drowned(0), Drowned(1), Drowned(2) };
            const int each = 8;
            if (halo == null) halo = Look.Halo(Color.white, 1f);
            for (int i = 0; i < each * 2; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Item it = Set("Tank", side < 0f ? left : right, new[] { steel, fluid, edge }, (i / 2 + (i % 2 == 0 ? 0.25f : 0.75f)) * Span / each, 0f, side < 0f);
                Transform j = Joint(it.T, new Vector3(x, -1.5f, 0f));
                j.name = "Kept";
                Part(j, "Kept", forms[i % 3], flesh, Vector3.zero, Vector3.zero, Vector3.one);
                var one = new Kept { It = it, T = j, Side = side, Seed = Hash(i, 420) };
                one.Glow = Part(it.T, "Glow", Look.HaloCard, halo, new Vector3(x - 1f, -1f, side > 0f ? -7f : 7f), new Vector3(0f, side > 0f ? 0f : 180f, 0f), new Vector3(24f, 38f, 1f)).GetComponent<MeshRenderer>();
                kept.Add(one);
            }
            // Mains and a catwalk overhead, and small tanks stacked where there was no more room.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Transform t = Node("Catwalk", Vector3.zero);
                Put(t, "Walk", steel, s =>
                {
                    Lattice(s, new Vector3(-34f, 21f, 0f), new Vector3(34f, 21f, 0f), 3.4f, 1.6f, 0.3f, 18);
                    for (int e = -1; e <= 1; e += 2) { s.Beam(new Vector3(-34f, 24.4f, e * 1.7f), new Vector3(34f, 24.4f, e * 1.7f), 0.16f); for (int k = -6; k <= 6; k++) s.Beam(new Vector3(5.5f * k, 21.6f, e * 1.7f), new Vector3(5.5f * k, 24.4f, e * 1.7f), 0.14f); }
                });
                Stand(t, 0f, 0f, Back + (i + 0.1f) * Span / 6f);
            }
            Sculpt[] jars = Sculpts(3);
            for (int row = 0; row < 3; row++)
            {
                await Slices.Breath;
                jars[0].Box(new Vector3(30.5f, -17.6f + 6.4f * row, 0f), new Vector3(4.6f, 0.4f, 9f));
                for (int k = 0; k < 4; k++)
                {
                    var c = new Vector3(29.8f, -17.3f + 6.4f * row, -3.3f + 2.2f * k);
                    jars[0].Lathe(new[] { new Vector2(0.95f, 0f), new Vector2(0.95f, 0.5f), new Vector2(0f, 0.5f) }, 10, c, Quaternion.identity).Lathe(new[] { new Vector2(0f, 4.6f), new Vector2(0.95f, 4.6f), new Vector2(0.8f, 5.3f), new Vector2(0f, 5.4f) }, 10, c, Quaternion.identity);
                    jars[1].Lathe(new[] { new Vector2(0.78f, 0.5f), new Vector2(0.78f, 4.6f) }, 10, c, Quaternion.identity);
                    jars[2].Lump(c + new Vector3(-0.72f, 2.3f + 0.7f * Hash(k, row + 430), 0f), new Vector3(0.24f, 1.1f, 0.42f), Quaternion.Euler(0f, 0f, 20f * (Hash(k, row + 431) - 0.5f)), 0.19f, 8, 6);
                }
            }
            Mesh[] rack = Cast("Specimen Rack", false, jars);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Set("Specimen Rack", rack, new[] { steel, fluid, flesh }, (i + 0.06f) * Span / 8f, 0f, i % 2 == 1);
            await Slices.Breath;
            for (int i = 0; i < 18; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (4f + 18f * Hash(i, 432)), -19f + 1.5f * Hash(i, 433), (i + 0.5f) * Span / 18f), Vector3.zero, new Vector2(13f, 3.2f), 0.34f, t => Color.Lerp(t.Fog, t.Accent, 0.16f), 0.4f);
        }

        /// <summary>
        /// Something kept in fluid, hanging head down in its shoulders, about 13 high. Its face is to +z. Long bones, a ridge of
        /// spine, limbs drawn up; 1 is broader with a tail, 2 thin with four arms.
        /// </summary>
        static Mesh Drowned(int kind)
        {
            var s = new Sculpt();
            float big = kind == 1 ? 1.2f : kind == 2 ? 0.85f : 1f;
            Vector3[] spine = { new Vector3(0f, -4.4f, 0.4f), new Vector3(0f, -2f, -0.9f), new Vector3(0f, 0.8f, -1.2f), new Vector3(0f, 3f, -0.5f), new Vector3(0f, 4.3f, 0.6f), new Vector3(0f, 4.9f, 1.7f) };
            s.Tube(spine, new[] { 0.7f * big, 0.95f * big, 1.35f * big, 1.6f * big, 0.75f, 0.55f }, 12, 1.15f);
            s.Lump(new Vector3(0f, 4.9f, 2.2f), new Vector3(0.85f, 1f, 1.5f), Quaternion.Euler(38f, 0f, 0f), 0.06f, 14, 9);
            for (int k = 0; k < 6; k++) { float u = k / 5f; Vector3 p = Vector3.Lerp(spine[1], spine[3], u); s.Tube(new[] { p + new Vector3(0f, 0f, -0.7f * big), p + new Vector3(0f, 0.3f, -1.9f * big - 0.4f * Mathf.Sin(u * 3f)) }, new[] { 0.3f, 0f }, 5); }
            int arms = kind == 2 ? 2 : 1;
            for (int e = -1; e <= 1; e += 2)
            {
                for (int a = 0; a < arms; a++)
                {
                    float y = 3f - 2.1f * a;
                    Vector3 shoulder = new Vector3(e * 1.4f * big, y, -0.4f), elbow = new Vector3(e * 2.7f * big, y - 2.8f, 0.2f + 0.8f * a), hand = new Vector3(e * 1.2f, y - 3.6f - 1.2f * a, 2.4f);
                    s.Tube(new[] { shoulder, elbow, hand }, new[] { 0.52f * big, 0.36f, 0.24f }, 8).Lump(shoulder, Vector3.one * (0.75f * big), Quaternion.identity, 0.08f, 9, 6);
                    for (int f = -1; f <= 1; f++) s.Tube(new[] { hand, hand + new Vector3(0.36f * f, -0.9f, 0.4f), hand + new Vector3(0.44f * f, -1.7f, 0f) }, new[] { 0.16f, 0.12f, 0f }, 5);
                }
                Vector3 hip = new Vector3(e * 0.7f, -4.1f, 0.3f), knee = new Vector3(e * 1.5f, -4.4f, 2.8f), heel = new Vector3(e * 1f, -7.2f, 1.2f);
                s.Tube(new[] { hip, knee, heel, heel + new Vector3(0f, -1f, 0.9f) }, new[] { 0.72f * big, 0.46f, 0.28f, 0f }, 8);
            }
            if (kind == 1) s.Tube(new[] { spine[0], new Vector3(0.4f, -6.6f, -0.6f), new Vector3(-0.8f, -8.4f, 0.4f), new Vector3(-2f, -8f, 1.4f) }, new[] { 0.6f, 0.42f, 0.24f, 0f }, 8);
            Mesh m = s.Done("kept thing");
            Smooth(0.5f, m);
            return m;
        }

        // ---------------------------------------------------------------- the airlock

        Material armour, plain, joints, cool;

        async void Airlock()
        {
            Transform g = Hole("Airlock", new[] { joints, armour }, (a, u) => 17f, a => 70f, -11f, 11f, 0.1f, (a, r, face) => face == 0 ? 0 : 1, false);
            Sculpt[] s = Sculpts(3);
            Material hazard = Solid(t => Color.Lerp(new Color(0.8f, 0.62f, 0.2f), t.Rock, 0.45f) * 0.5f, 0.07f, Surface.Hazard, 2.6f);
            await Slices.Breath;
            foreach (float z in new[] { -11f, 0f, 11f }) Turned(s[0], 8, new Vector3(0f, 0f, z), new Vector2(20f, -1.7f), new Vector2(16.4f, -1.3f), new Vector2(16f, 0f), new Vector2(16.4f, 1.3f), new Vector2(20f, 1.7f));
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2)
                for (int k = 0; k < 8; k++)
                {
                    float a = (k + 0.5f) * Tunnel.TwoPi / 8f;
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    // Leaves drawn back like an iris, with their rams.
                    s[0].Box(Around(a, 24.5f, e * 12f), new Vector3(8.6f, 17f, 1.8f), q);
                    s[1].Box(Around(a, 20.4f, e * 13f), new Vector3(1.4f, 13f, 0.4f), q);
                    s[2].Tube(new[] { Around(a, 28f, e * 13.4f), Around(a, 41f, e * 12.6f) }, new[] { 0.9f, 1.4f }, 9).Box(Around(a, 43f, e * 12f), new Vector3(7f, 6f, 3f), q);
                }
            On(g, armour, s[0]);
            On(g, hazard, s[1]);
            On(g, plain, s[2]);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Containment Hall

        async void Containment()
        {
            armour = Panel(0.36f, 10f); plain = Panel(0.48f, 7f);
            joints = Solid(t => t.Rock * 0.14f, 0.03f, Surface.Plate, 8f);
            cool = Shine(t => t.Accent * 0.75f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Loft("Containment Hall", Period, 20, r =>
                {
                    float rib = r % 5 == 0 ? 2.6f : 0f;
                    return new[]
                    {
                        new Vector2(0f, -25f), new Vector2(side * 10f, -25f), new Vector2(side * 10.6f, -22.6f), new Vector2(side * 26f, -22f), new Vector2(side * (31f - rib), -16f), new Vector2(side * (33f - rib), -4f), new Vector2(side * (33f - rib), 9f), new Vector2(side * (28f - rib), 20f), new Vector2(side * 13f, 26f - rib * 0.4f), new Vector2(side * 12.4f, 28f), new Vector2(0f, 28f)
                    };
                }, new[] { armour, joints, plain }, (r, e) => e == 0 || e == 9 ? 1 : e == 1 || e == 8 ? 2 : 0, side);
                // The Warden's rail: two deep girders under the roof, toothed on their inner faces.
                Loft("Rail", 5.5f, 4, r => new[] { new Vector2(side * 6.4f, 27f), new Vector2(side * (r % 4 < 2 ? 4.9f : 5.6f), 26.6f), new Vector2(side * (r % 4 < 2 ? 4.9f : 5.6f), 23.6f), new Vector2(side * 4.4f, 23.2f), new Vector2(side * 4.4f, 22.2f), new Vector2(side * 8.6f, 22.2f), new Vector2(side * 8.6f, 23.2f), new Vector2(side * 7f, 23.6f), new Vector2(side * 7f, 27f) }, new[] { plain }, (r, e) => 0, -side);
            }
            // Cells down both sides, shut behind ribbed doors, a lamp by each; one stands open and empty.
            Sculpt[] c = Sculpts(4);
            {
                const float x = 27.6f;
                for (int e = -1; e <= 1; e += 2)
                {
                    c[0].Box(new Vector3(x + 1f, -7f, e * 7.6f), new Vector3(5f, 25f, 2.6f)).Tube(new[] { new Vector3(x - 1.6f, -20f, e * 7.6f), new Vector3(x - 1.6f, 6f, e * 7.6f) }, new[] { 0.7f, 0.7f }, 9);
                    c[3].Box(new Vector3(x - 1.7f, -4f, e * 6.1f), new Vector3(0.2f, 3f, 0.3f));
                }
                c[0].Box(new Vector3(x + 1f, 6.4f, 0f), new Vector3(5f, 3f, 17.6f));
                c[1].Box(new Vector3(x + 3f, -7f, 0f), new Vector3(0.6f, 25f, 13f));
                for (int k = 0; k < 7; k++) c[2].Box(new Vector3(x + 1.6f, -17.4f + 3.6f * k, 0f), new Vector3(2f, 2.9f, 12.6f), Quaternion.Euler(0f, 0f, 9f));
                for (int k = -1; k <= 1; k++) c[0].Tube(new[] { new Vector3(x - 0.2f, 8f, k * 4f), new Vector3(x + 0.4f, 15f, k * 4f), new Vector3(x - 3f, 20f, k * 4f) }, new[] { 0.6f, 0.6f, 0.6f }, 8);
            }
            Mesh[] cell = Cast("Cell", false, c);
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                bool open = i == 5;
                Set("Cell", open ? new[] { cell[0], cell[1], null, cell[3] } : cell, new[] { armour, joints, plain, open ? Shine(t => Warn * 0.8f) : cool }, (i + 0.5f) * Span / 8f, 0f, i % 2 == 1);
            }
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                // A charge standard on each side, coils up its stem: what holds the field.
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Field Standard", Vector3.zero);
                Put(t, "Stem", plain, s =>
                {
                    s.Tube(new[] { new Vector3(side * 20f, -23f, 0f), new Vector3(side * 20f, -9f, 0f) }, new[] { 1.5f, 0.8f }, 12);
                    for (int k = 0; k < 6; k++) s.Lathe(new[] { new Vector2(1f, -0.4f), new Vector2(2.3f - 0.17f * k, -0.25f), new Vector2(2.3f - 0.17f * k, 0.25f), new Vector2(1f, 0.4f) }, 16, new Vector3(side * 20f, -20f + 1.8f * k, 0f), Quaternion.identity);
                    s.Lump(new Vector3(side * 20f, -8f, 0f), Vector3.one * 1.5f, Quaternion.identity, 0f, 14, 9);
                });
                Light(t, new Vector3(side * 20f, -8f, -1.6f), 0.35f, new Color(0.5f, 0.72f, 1f), i * 0.19f, 0f);
                Stand(t, 0f, 0f, Back + (i + 0.05f) * Span / 6f);
            }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * 26f, -5f, (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(16f, 22f), 0.1f, t => t.Accent, 0.2f);
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (3f + 18f * Hash(i, 460)), -21f, (i + 0.5f) * Span / 14f), Vector3.zero, new Vector2(15f, 3f), 0.3f, t => Color.Lerp(t.Fog, t.Rock, 0.3f), 0.4f);
        }
    }
}
