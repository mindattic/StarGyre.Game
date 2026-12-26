using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 89, THE EYE: ARGUS (RSG-T219), a warship stood on its stern with a round battle station clamped to its deck. Three shells of armour
    /// plates lift, step round and seat themselves again; a ring of eight turrets turns about its waist; and in its face a nine-leaved shutter
    /// guards a stasis lens. When the shutter opens, whatever it faces stops: its own shots, yours, and most of your speed. When it shuts they
    /// all go on again, so the way to hurt it is to fill the stare with shots, get out, and let them land.
    /// </summary>
    public sealed class Argus : KitBoss
    {
        static readonly Color Amber = new Color(1f, 0.74f, 0.3f), Iron = new Color(0.3f, 0.33f, 0.4f), Street = new Color(0.34f, 0.38f, 0.48f);
        const int Leaves = 9, Guns = 8;
        const float Mouth = 1.75f, Face = -3.62f, WarnFor = 0.9f, StareFor = 4.3f, Wide = 62f;

        sealed class Plate { public Transform T; public Skeleton.Spring Out; public float To; public Vector3 Way; public bool Gone; }
        sealed class Shell { public Transform T; public Skeleton.Spring Round; public float To; public readonly List<Plate> Plates = new List<Plate>(); }

        /// <summary>The lens is bare while it stares: a shot from beside the stare goes straight in, one from within it is held and lands when the shutter lets go.</summary>
        sealed class Stared : Lock
        {
            readonly Argus boss;
            public Stared(Argus boss) { this.boss = boss; }
            public override bool Open(Part p) => boss.CoreOpen;
            public override float StandAt(Part p, KitBoss b, ref bool roll) => boss.CoreOpen ? boss.stare.Stand(boss.G.Player.Angle) : float.NaN;
        }

        readonly Shell[] shells = new Shell[3];
        readonly Skeleton.Hinge[] leaves = new Skeleton.Hinge[Leaves];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[Guns];
        readonly Transform[] muzzles = new Transform[Guns], hung = new Transform[4], coils = new Transform[3];
        Skeleton.Float frame;
        Skeleton.Spring belt;
        Transform rig, station, waist, lens, cracks, wounds, backlight;
        StasisStare stare;
        float beltTo, smoke, jam = -1f;

        protected override float Uptime => 0.3f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body; its front is at -z

        static Kitbash.Job Grey(string part, float shade = 1f) => Kitbash.Of(part).Paint(Livery.Grey, Iron * shade, 0f);
        static Vector3 About(float radians, float more = 0f) => new Vector3(0f, 0f, radians * Mathf.Rad2Deg + more);

        protected override void Build()
        {
            Body.Radius = 4.3f;
            Material plate = Skins.Of(Surface.Plate, new Color(0.17f, 0.19f, 0.25f), 6f, 0.06f), pale = Skins.Of(Surface.Plate, new Color(0.46f, 0.47f, 0.5f), 7f, 0.07f);
            Material dark = Skins.Of(Surface.Plate, new Color(0.06f, 0.065f, 0.085f), 6f, 0.04f), brass = Skins.Of(Surface.Plate, new Color(0.42f, 0.29f, 0.12f), 5f, 0.07f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.7f, 0.76f, 0.95f), 0.26f, R * 4.6f);
            rig = NewNode("Rig");
            station = SiegeYard.Node(rig, "Station", Vector3.zero);
            BuildShip(plate, pale, dark);
            BuildStation(plate, pale, dark, brass);
            BuildShells(plate, pale, dark, brass);
            BuildWaist(plate, pale, brass);
            BuildLens(plate, pale, dark, brass);
            BuildHung();
            frame = Bones.Hang(rig, 0.5f, 0.8f);
            frame.Breath = 0.14f;
            frame.Roll = 0.4f;
            Guard(new Stared(this), Core);
        }

        /// <summary>The ship it was made from, standing on its engines behind the station with its deck toward you, and the four jointed clamps
        /// that hold the two together.</summary>
        void BuildShip(Material plate, Material pale, Material dark)
        {
            Transform mast = SiegeYard.Node(rig, "Ship", new Vector3(0.4f, 0.8f, 3.1f), Quaternion.Euler(0f, 0f, 14f) * Quaternion.LookRotation(Vector3.up, Vector3.back));
            SiegeYard.Ship(mast, "GalacticLeopard", 8, Livery.Grey, 20f, 1.5f, Vector3.zero, t =>
            {
                Grey("GalacticLeopard_Main_Storage", 1.4f).Fill(5f, 3.2f, 12f).Put(t);
                Grey("GalacticLeopard_Main_Engine", 1.4f).Fill(6f, 4f, 5f).Put(t, new Vector3(0f, 0f, -7f));
                Grey("VoidWhale_Main_End", 1.4f).Fill(4f, 2.8f, 5f).Put(t, new Vector3(0f, 0f, 7.4f));
            });
            for (int k = -1; k <= 1; k++) Exhaust.Make(mast, 0.5f, 3f, new Color(0.45f, 0.62f, 1f), new Vector3(k * 1.5f, 0.2f, -9.8f), Quaternion.identity);
            Transform clamps = SiegeYard.Node(rig, "Clamps", Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.5f;
                Vector3 hip = Forge.Polar(a, 2.2f, 4f), knee = Forge.Polar(a, 5.1f, 3.4f), grip = Forge.Polar(a, 4.3f, 0.9f);
                SiegeYard.Put(clamps, "Arm", Foundry.Rod("argus arm" + i, 8, 0.62f, 0.5f, hip, Vector3.Lerp(hip, knee, 0.5f) + Vector3.forward * 0.3f, knee), plate);
                SiegeYard.Put(clamps, "Fore", Foundry.Rod("argus fore" + i, 8, 0.48f, 0.3f, knee, Vector3.Lerp(knee, grip, 0.5f) + Forge.Polar(a, 0.3f), grip), pale);
                Grey("Cylinderical_Joint", 1.3f).Fill(1.4f, 1.4f, 1.4f).Put(clamps, knee, About(a));
                Grey("StriderOx_Thruster", 1.2f).Fill(1.1f, 0.8f, 1.5f).Put(clamps, grip, About(a, -90f));
            }
            Kitbash.Join(clamps);
            wounds = SiegeYard.Node(station, "Wounds", Vector3.zero);
            for (int k = 0; k < 7; k++) SiegeYard.Put(wounds, "Torn", Foundry.Rod("argus torn", 5, 0.1f, 0.01f, Vector3.zero, new Vector3(0.1f, 0.3f, -0.3f), new Vector3(0.4f, 0.4f, -0.8f)), dark, Forge.Polar(0.5f + 0.16f * k, 2.9f + 0.25f * (k % 3), -1.9f), new Vector3(0f, 0f, k * 71f));
            wounds.gameObject.SetActive(false);
        }

        /// <summary>What is under the armour: a ribbed pressure sphere, its trunks and boxes, and at the front the shutter's housing.</summary>
        void BuildStation(Material plate, Material pale, Material dark, Material brass)
        {
            Transform t = SiegeYard.Node(station, "Sphere", Vector3.zero);
            var line = new Vector2[13];
            for (int i = 0; i < line.Length; i++) { float a = i * Mathf.PI / 12f; line[i] = new Vector2(-Mathf.Cos(a) * 3.05f, Mathf.Sin(a) * 3.05f); }
            SiegeYard.Put(t, "Pressure sphere", Foundry.Lathe("argus sphere", 24, line), dark);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tunnel.TwoPi / 12f;
                SiegeYard.Put(t, "Rib", Foundry.Rod("argus rib", 6, 0.16f, 0.16f, new Vector3(2f, 0f, -2.4f), new Vector3(2.8f, 0f, -1.4f), new Vector3(3.15f, 0f, 0f), new Vector3(2.8f, 0f, 1.4f), new Vector3(1.8f, 0f, 2.6f)), plate, Vector3.zero, About(a));
                if (i % 2 == 0) Grey(i % 4 == 0 ? "HyperFalcon_Vents" : "VoidWhale_Parts_Box").Fill(0.9f, 0.5f, 1.1f).Put(t, Forge.Polar(a + 0.26f, 2.75f, -1.3f), About(a, -75f));
            }
            // A deep barrel with a heavy lip, buttressed all round.
            SiegeYard.Put(t, "Housing", Foundry.Lathe("argus housing", 27, new Vector2(-2.3f, 2.75f), new Vector2(-3.3f, 2.62f), new Vector2(-3.95f, 2.4f), new Vector2(-4.1f, 2.2f), new Vector2(-4.1f, 1.86f), new Vector2(-3.8f, 1.72f), new Vector2(-2.7f, 1.7f), new Vector2(-2.6f, 0f)), plate);
            for (int i = 0; i < Leaves; i++)
            {
                float a = i * Tunnel.TwoPi / Leaves;
                SiegeYard.Put(t, "Buttress", Foundry.Hull("argus buttress", new Foundry.Rib(-1.2f, 0.34f, 0.3f, 0.06f, -0.12f), new Foundry.Rib(-0.8f, 0.6f, 0.55f, 0.1f), new Foundry.Rib(0.8f, 0.72f, 0.6f, 0.12f, 0.24f)), i % 3 == 0 ? brass : pale, Forge.Polar(a, 2.55f, -3.05f), About(a, -90f));
                SiegeYard.Put(t, "Bolt", MeshKit.Prism(6, 0.09f, 0.16f), brass, Forge.Polar(a + Mathf.PI / Leaves, 2.05f, -4.12f));
            }
            Kitbash.Join(t);
        }

        /// <summary>Three shells of armour over the sphere, front to back, each plate on its own lifting rams and lapped by the shell before it.</summary>
        void BuildShells(Material plate, Material pale, Material dark, Material brass)
        {
            (int count, float from, float to, float r)[] bands = { (9, 41f, 62f, 3.95f), (10, 58f, 82f, 3.72f), (10, 98f, 132f, 3.72f) };
            for (int b = 0; b < shells.Length; b++)
            {
                (int count, float from, float to, float r) = bands[b];
                Shell s = shells[b] = new Shell { T = SiegeYard.Node(station, "Shell " + b, Vector3.zero) };
                float half = Mathf.PI / count * 0.95f, mid = (from + to) * 0.5f * Mathf.Deg2Rad;
                // Point by point: u across the plate, v from its front edge to its back one; its corners are cut.
                Vector3 At(float u, float v, float lift)
                {
                    float th = Mathf.Lerp(from, to, v) * Mathf.Deg2Rad, ph = (u - 0.5f) * 2f * half * (1f - 0.22f * Mathf.InverseLerp(0.3f, 0.5f, Mathf.Abs(v - 0.5f)));
                    return new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Sin(th) * Mathf.Sin(ph), -Mathf.Cos(th)) * (r + lift);
                }
                string key = "argus plate" + b;
                for (int i = 0; i < count; i++)
                {
                    Transform on = SiegeYard.Node(s.T, "Place", Vector3.zero, About(i * Tunnel.TwoPi / count)), t = SiegeYard.Node(on, "Plate", Vector3.zero);
                    SiegeYard.Put(t, "Armour", Foundry.Sheet(key, 7, 5, (u, v) => At(u, v, 0f), (u, v) => 0.2f), i % 3 == 1 ? pale : plate);
                    SiegeYard.Put(t, "Step", Foundry.Sheet(key + " step", 5, 3, (u, v) => At(0.2f + 0.6f * u, 0.24f + 0.42f * v, 0.12f), (u, v) => 0.12f), i % 3 == 1 ? plate : dark);
                    SiegeYard.Put(t, "Band", Foundry.Sheet(key + " band", 7, 1, (u, v) => At(0.06f + 0.88f * u, 0.78f + 0.08f * v, 0.1f), (u, v) => 0.1f), brass);
                    for (int e = -1; e <= 1; e += 2) SiegeYard.Put(t, "Ram", Foundry.Rod(key + " ram" + e, 6, 0.09f, 0.09f, At(0.5f + e * 0.22f, 0.5f, -1.1f), At(0.5f + e * 0.22f, 0.5f, -0.6f), At(0.5f + e * 0.22f, 0.5f, 0f)), pale);
                    Kitbash.Join(t);
                    s.Plates.Add(new Plate { T = t, Way = new Vector3(Mathf.Sin(mid), 0f, -Mathf.Cos(mid)) });
                }
            }
        }

        /// <summary>The waist: a toothed race standing clear of the armour, and eight twin turrets riding it.</summary>
        void BuildWaist(Material plate, Material pale, Material brass)
        {
            waist = SiegeYard.Node(station, "Waist", Vector3.zero);
            Transform race = SiegeYard.Node(waist, "Race", Vector3.zero);
            SiegeYard.Put(race, "Rail", Foundry.Lathe("argus race", 40, new Vector2(-0.45f, 3.7f), new Vector2(-0.5f, 4.1f), new Vector2(-0.3f, 4.35f), new Vector2(0.3f, 4.35f), new Vector2(0.5f, 4.1f), new Vector2(0.45f, 3.7f)), plate);
            for (int k = 0; k < 40; k++) SiegeYard.Put(race, "Tooth", MeshKit.Box(new Vector3(0.22f, 0.26f, 0.5f)), k % 5 == 0 ? brass : pale, Forge.Polar(k * Tunnel.TwoPi / 40f, 4.42f), new Vector3(0f, 0f, k * 9f));
            for (int k = 0; k < Guns; k += 2)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / Guns;
                Grey("GalacticLeopard_Parts_Silo", 1.2f).Fill(0.8f, 0.55f, 1.4f).Put(race, Forge.Polar(a, 4.55f), About(a, -90f));
            }
            Kitbash.Join(race);
            for (int i = 0; i < Guns; i++)
            {
                float a = i * Tunnel.TwoPi / Guns;
                Transform seat = SiegeYard.Node(waist, "Seat", Forge.Polar(a, 4.4f, -0.1f), Quaternion.LookRotation(Vector3.back, Forge.Polar(a, 1f)));
                Transform mount = SiegeYard.Node(seat, "Turret", new Vector3(0f, 0.2f, 0f)), barrels = SiegeYard.Node(mount, "Barrels", new Vector3(0f, 0.5f, 0.4f));
                Grey("Bridge_TurretHexagonal", 1.3f).Fill(1.4f, 0.35f, 1.4f).Put(seat);
                Kitbash.Of("GalacticLeopard_Parts_Turret").Fill(1.05f, 0.75f, 1.4f).Paint(Livery.Grey, Iron * 1.6f, 0.8f).Put(mount, new Vector3(0f, 0.45f, 0f));
                for (int e = -1; e <= 1; e += 2) Grey("CraizanStar_TurretBarrel", 1.2f).Fill(0.2f, 0.26f, 1.9f).Pivot(0f, 0f, -0.8f).Put(barrels, new Vector3(e * 0.24f, 0f, 0f));
                Kitbash.Join(barrels);
                muzzles[i] = SiegeYard.Node(barrels, "Muzzle", new Vector3(0f, 0f, 1.8f));
                guns[i] = Bones.Gun(mount, barrels, 55f, 40f, 40f, 150f);
            }
        }

        /// <summary>The stasis lens at the bottom of the barrel, a stack of coils round a faceted glass, and the nine leaves that shut over it.</summary>
        void BuildLens(Material plate, Material pale, Material dark, Material brass)
        {
            lens = SiegeYard.Node(station, "Lens", new Vector3(0f, 0f, -2.75f));
            for (int k = 0; k < coils.Length; k++)
            {
                float r = 1.55f - 0.2f * k;
                coils[k] = SiegeYard.Node(lens, "Coil", new Vector3(0f, 0f, -0.08f - 0.2f * k));
                SiegeYard.Put(coils[k], "Ring", Foundry.Lathe("argus coil" + k, 27, new Vector2(-0.07f, r - 0.12f), new Vector2(-0.1f, r), new Vector2(0.07f, r + 0.06f), new Vector2(0.07f, r - 0.12f)), brass);
                for (int i = 0; i < 9; i++) SiegeYard.Put(coils[k], "Shoe", MeshKit.Box(new Vector3(0.22f, 0.3f, 0.2f)), dark, Forge.Polar(i * Tunnel.TwoPi / 9f, r), new Vector3(0f, 0f, i * 40f));
                Kitbash.Join(coils[k]);
            }
            Transform glass = NewNode("Lens glass");
            // Six-sided stones one inside another.
            for (int k = 0; k < 3; k++)
            {
                float r = 0.96f - 0.3f * k;
                Lamp(glass, Foundry.Lathe("argus glass" + k, 6, new Vector2(0.05f, r - 0.06f), new Vector2(-0.06f, r), new Vector2(-0.14f, r - 0.14f), new Vector2(-0.06f, r - 0.22f)), new Vector3(0f, 0f, -0.1f * k)).localRotation = Forge.Turn(20f * k);
            }
            Core = new Part { Name = "Lens", T = glass, Hp = 100, Max = 100, Color = Amber, Size = 2.4f };
            Ride(Core, SiegeYard.Node(lens, "Seat", new Vector3(0f, 0f, -0.35f)));
            for (int k = 0; k < 6; k++) SiegeYard.Put(lens, "Prong", Foundry.Rod("argus prong", 6, 0.1f, 0.03f, new Vector3(1.3f, 0f, -0.3f), new Vector3(1.05f, 0f, -0.55f), new Vector3(0.6f, 0.1f, -0.62f)), pale, Vector3.zero, new Vector3(0f, 0f, 30f + k * 60f));
            cracks = SiegeYard.Node(lens, "Cracks", new Vector3(0f, 0f, -0.68f));
            for (int k = 0; k < 7; k++)
            {
                float a = k * 0.93f;
                SiegeYard.Put(cracks, "Crack", Foundry.Rod("argus crack" + k, 4, 0.035f, 0.01f, Forge.Polar(a, 0.05f), Forge.Polar(a + 0.24f * (k % 2 * 2 - 1), 0.5f), Forge.Polar(a + 0.05f, 0.8f), Forge.Polar(a + 0.2f * (k % 3 - 1), 1.25f)), Look.Glow(Color.white, 2.4f));
            }
            cracks.gameObject.SetActive(false);

            // A hooked blade from its pin on the rim to just past the middle, each lying over the next.
            Vector3 At(float u, float v) => new Vector3((v - 0.5f) * 2f * Mathf.Lerp(0.74f, 0.1f, Mathf.Pow(u, 0.85f)) + 0.26f * Mathf.Sin(u * Mathf.PI), -Mathf.Lerp(-0.05f, 1.84f, u), (v - 0.5f) * 0.2f);
            for (int i = 0; i < Leaves; i++)
            {
                float a = i * Tunnel.TwoPi / Leaves;
                Transform on = SiegeYard.Node(station, "Hinge", Forge.Polar(a, Mouth, Face - 0.012f * i), About(a, -90f)), leaf = SiegeYard.Node(on, "Leaf", Vector3.zero);
                SiegeYard.Put(leaf, "Blade", Foundry.Sheet("argus leaf", 5, 8, (u, v) => At(v, u), (u, v) => 0.06f), i % 3 == 0 ? pale : plate);
                SiegeYard.Put(leaf, "Edge", Foundry.Rod("argus leaf edge", 5, 0.045f, 0.03f, At(0.02f, 0f), At(0.3f, 0f), At(0.65f, 0f), At(1f, 0.1f)), brass, new Vector3(0f, 0f, -0.05f));
                SiegeYard.Put(leaf, "Rib", Foundry.Rod("argus leaf rib", 5, 0.08f, 0.04f, At(0.04f, 0.5f), At(0.45f, 0.5f), At(0.9f, 0.5f)), dark, new Vector3(0f, 0f, -0.06f));
                SiegeYard.Put(leaf, "Pin", MeshKit.Prism(8, 0.13f, 0.3f), brass);
                Kitbash.Join(leaf);
                leaves[i] = Bones.Bend(leaf, Vector3.forward, 0f, 66f, 2.6f, 0.85f);
            }
        }

        /// <summary>Pieces of the city it has been holding all this time, hung about it.</summary>
        void BuildHung()
        {
            Material stone = Skins.Of(Surface.Plate, Street, 9f, 0.1f), front = Skins.Of(Surface.Windows, Street * 0.9f, 7f, 0.12f, new Color(0.6f, 0.45f, 0.24f)), tar = Look.Lit(new Color(0.12f, 0.13f, 0.17f), 0.08f);
            Transform all = NewNode("Held");
            for (int i = 0; i < hung.Length; i++)
            {
                Transform t = hung[i] = SiegeYard.Node(all, "Piece", Forge.Polar(0.5f + i * 1.45f, 9.2f + 0.8f * (i % 2), 2.5f + i), new Vector3(20f * i - 30f, 40f * i, 70f * i + 12f));
                if (i % 2 == 0)
                {
                    SiegeYard.Put(t, "Slab", MeshKit.Box(new Vector3(4.4f, 0.4f, 2.8f)), stone, new Vector3(0f, -0.2f, 0f));
                    SiegeYard.Put(t, "Kerb", MeshKit.Box(new Vector3(4.2f, 0.24f, 0.5f)), stone, new Vector3(0f, 0.1f, 1.2f));
                    SiegeYard.Put(t, "Road", MeshKit.Box(new Vector3(4.2f, 0.06f, 2f)), tar, new Vector3(0f, 0.04f, -0.2f));
                    SiegeYard.Put(t, "Lamp standard", Foundry.Rod("argus lamp standard", 6, 0.08f, 0.05f, new Vector3(0f, 0f, 0f), new Vector3(0f, 1.2f, 0f), new Vector3(0f, 2.1f, 0f), new Vector3(0f, 2.3f, -0.8f)), tar, new Vector3(-1.4f, 0.1f, 1.2f));
                }
                else
                {
                    SiegeYard.Put(t, "Corner", MeshKit.Box(new Vector3(2.6f, 3f, 2.2f)), front);
                    for (int k = 0; k < 3; k++) SiegeYard.Put(t, "Floor", MeshKit.Box(new Vector3(3f, 0.16f, 2.6f)), stone, new Vector3(0f, -1.5f + 1.5f * k, 0f));
                }
            }
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            yield return Reseat();
            // The ring of guns walks round, four at a time: a cross of shots that turns, with the gaps between its arms.
            float way = Random.value < 0.5f ? 1f : -1f;
            int volleys = Halved ? 6 : 5;
            for (int v = 0; v < volleys; v++)
            {
                beltTo += way * 15f;
                yield return Wait(0.12f);
                for (int i = v % 2; i < Guns; i += 2)
                {
                    Vector3 from = Kick(i);
                    G.Shots.FireEnemy(from, Tunnel.AngleOf(from), 14f);
                }
                yield return Wait(Halved ? 0.26f : 0.32f);
            }
            yield return Wait(0.35f);
            yield return Stop(0f);
            if (Halved)
            {
                // And again, and this time it follows you.
                yield return Wait(0.5f);
                yield return Stop(0.3f);
            }
            yield return Wait(0.5f);
            // Something it has been holding, thrown at you.
            Hurl(G.Player.Angle, Street, 1.15f, 13f);
            frame.Kick(new Vector3(0f, 0f, 2f), new Vector3(-14f, 0f, 0f));
            yield return Wait(0.55f);
        }

        /// <summary>One turret fires; where from.</summary>
        Vector3 Kick(int gun)
        {
            guns[gun].Fire(0.35f);
            Effects.I.Muzzle(muzzles[gun].position, Amber, 0.6f);
            AudioHub.I.Play(Sfx.Shot, 0.3f, 0.6f);
            return muzzles[gun].position;
        }

        /// <summary>The shutter opens on a slice of the ring and holds it, with its own shots hung there among yours; then it shuts, and everything goes on.</summary>
        IEnumerator Stop(float follow)
        {
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.45f);
            stare = StasisStare.Create(G.HazardRoot, this, G.Player.Angle, follow, WarnFor, StareFor, Amber);
            G.AddHazard(stare);
            yield return Wait(WarnFor);
            for (int i = 0; i < 8; i++)
            {
                // Side to side across the slice, so that all of it is taken by the time it lets go.
                stare.Hang(Kick(i * 3 % Guns), (i * 5 % 8 - 3.5f) / 3.5f * 0.86f);
                yield return Wait(StareFor / 9f);
            }
            while (stare != null && !stare.Dead) yield return null;
        }

        /// <summary>A shot of yours, let go again, has reached the lens.</summary>
        internal void Deliver(int damage)
        {
            if (!Fighting || !Core.Alive) return;
            frame.Kick(new Vector3(0f, 0f, 0.25f), Vector3.zero);
            Damage(Core, damage, LensAt);
        }

        internal Vector3 LensAt => lens.position;
        internal bool Fighting => State == St.Fight;

        /// <summary>The armour unseats itself, a shell at a time, steps round, and slams home.</summary>
        IEnumerator Reseat()
        {
            for (int b = 0; b < shells.Length; b++)
            {
                float way = b % 2 == 0 ? 1f : -1f;
                Shell s = shells[b];
                foreach (Plate p in s.Plates) p.To = 0.62f;
                AudioHub.I.Play(Sfx.Flick, 0.5f, 0.5f);
                yield return Wait(0.2f);
                s.To += way * 360f / s.Plates.Count;
                yield return Wait(0.3f);
                foreach (Plate p in s.Plates) p.To = 0f;
                AudioHub.I.Play(Sfx.Hit, 0.7f, 0.45f + 0.08f * b);
                frame.Kick(Vector3.zero, new Vector3(0f, 0f, way * 9f));
                Juice.I.Shake(0.08f);
            }
        }

        protected override void OnHalved()
        {
            wounds.gameObject.SetActive(true);
            for (int i = 0; i < 3; i++) Shear(shells[i % 2].Plates[1 + i * 2], 1f);
            frame.Kick(new Vector3(1.5f, 0f, 2f), new Vector3(10f, 0f, 30f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.4f);
        }

        void Shear(Plate p, float power)
        {
            if (p.Gone) return;
            p.Gone = true;
            Vector3 away = p.T.TransformDirection(p.Way);
            away.z = 0f;
            Effects.I.Sparks(p.T.TransformPoint(p.Way * 3.7f), Amber, 6);
            // Outward and back, never at you.
            Drifter.Loose(p.T, transform.parent, away.normalized * (5f * power) + new Vector3(0f, 0f, 4f), new Vector3(0f, -3f, 3f), new Vector3(50f, 70f, 30f), 4f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying, looks = stare != null && !stare.Dead;
            Around.Fade(backlight, CurrentZ - Z);
            if (!dying) CoreOpen = looks && stare.Holding;
            float open = jam >= 0f ? jam : looks && stare.Opening ? Wide : 0f;
            foreach (Skeleton.Hinge l in leaves) l.Aim = open;
            foreach (Shell s in shells)
            {
                s.Round.Tick(s.To, 2.4f, 0.85f, dt);
                s.T.localRotation = Forge.Turn(s.Round.At);
                for (int i = 0; i < s.Plates.Count; i++)
                {
                    Plate p = s.Plates[i];
                    if (p.Gone) continue;
                    p.Out.Tick(p.To, p.To > 0f ? 2.6f + 0.14f * i : 4.4f, 0.8f, dt);
                    p.T.localPosition = p.Way * Mathf.Max(-0.03f, p.Out.At);
                }
            }
            belt.Tick(beltTo, 2.6f, 0.85f, dt);
            waist.localRotation = Forge.Turn(belt.At);
            for (int k = 0; k < coils.Length; k++) coils[k].Rotate(0f, 0f, (k % 2 == 0 ? 1f : -1f) * (CoreOpen ? 210f : 24f) * dt, Space.Self);
            Vector3 mark = looks ? Tunnel.Ring(stare.Angle) : G.Player.Position;
            foreach (Skeleton.Turret g in guns) g.Track(mark);
            if (!dying)
            {
                // It turns its whole face to what it is about to stop, and keeps it there.
                Vector3 to = mark / Tunnel.RingRadius * (looks ? 15f : 5f);
                frame.Lean = new Vector3(to.y, 9f - to.x, 0f);
                frame.Shift = new Vector3(0f, 0f, looks ? -0.5f : 0f);
            }
            if (Halved && (smoke -= dt) < 0f) { smoke = 0.12f; Vfx.I.Burn(station.TransformPoint(new Vector3(2.1f, 2.2f, -1.8f)), 1.6f, Random.value); }
        }

        /// <summary>The shutter jams half shut. The plates shear away, the lens cracks across, and everything it was holding begins to fall.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            jam = Wide;
            AudioHub.I.Play(Sfx.Warning, 0.6f, 0.5f);
            yield return Wait(0.3f);
            // It tries to shut, and sticks; tries again, and sticks further open.
            foreach (float at in new[] { 26f, 38f, 24f, 33f })
            {
                jam = at;
                foreach (Skeleton.Hinge l in leaves) l.Kick(Random.Range(-90f, 90f));
                frame.Kick(Vector3.zero, new Vector3(8f, 0f, at > 30f ? 24f : -24f));
                AudioHub.I.Play(Sfx.Hit, 0.9f, 0.4f);
                Effects.I.Sparks(lens.TransformPoint(new Vector3(0f, 0f, -1f)) + (Vector3)(Random.insideUnitCircle * 1.6f), Amber, 8);
                yield return Wait(0.26f);
            }
            cracks.gameObject.SetActive(true);
            AudioHub.I.Play(Sfx.Ping, 0.9f, 1.7f);
            AudioHub.I.Play(Sfx.Boom, 0.7f, 1.5f);
            Juice.I.Flash(Amber, 0.2f);
            var all = new List<Plate>();
            foreach (Shell s in shells) foreach (Plate p in s.Plates) if (!p.Gone) all.Add(p);
            var speed = new float[hung.Length];
            float next = 0f;
            int gone = 0;
            for (float t = 0f; t < 2.8f; t += Time.deltaTime)
            {
                if (t >= next && gone < all.Count)
                {
                    next = t + Mathf.Lerp(0.14f, 0.05f, t / 2f);
                    // From all over it, not one after the next.
                    int pick = Random.Range(gone, all.Count);
                    (all[gone], all[pick]) = (all[pick], all[gone]);
                    Shear(all[gone], 1f + 0.5f * t);
                    if (gone % 4 == 0) { AudioHub.I.Play(Sfx.Boom, 0.6f, 0.9f); Juice.I.Shake(0.15f); }
                    gone++;
                }
                // What it held goes one piece after another, and it goes last.
                for (int i = 0; i < hung.Length; i++)
                {
                    if (t < 0.5f + 0.3f * i) continue;
                    speed[i] += 16f * Time.deltaTime;
                    hung[i].position += Vector3.down * (speed[i] * Time.deltaTime);
                    hung[i].Rotate(14f * Time.deltaTime, 0f, 22f * Time.deltaTime);
                }
                if (t > 1.7f)
                {
                    float fall = t - 1.7f;
                    frame.Shift = Vector3.down * (7f * fall * fall);
                    frame.Lean = new Vector3(-10f * fall, 9f, 22f * fall);
                }
                if (Random.value < 8f * Time.deltaTime) Vfx.I.Fireball(CentrePos + new Vector3(Random.Range(-3f, 3f), Random.Range(-3f, 3f), -2f), Random.Range(0.8f, 1.6f), Amber);
                yield return null;
            }
            Blast(6f);
        }
    }

    /// <summary>
    /// ARGUS's stare (RSG-T219): a slice of the ring from the lens out, in which everything stops. A ship in it can still move, at a third of its speed;
    /// shots of either side hang where it caught them. When it shuts, or moves off them, yours go on to the lens and the station's go on to you.
    /// Nothing in it hurts until then, and Threatens says when.
    /// </summary>
    public sealed class StasisStare : Hazard
    {
        const float Half = 0.52f, Slow = 0.66f, Leaving = 0.75f, Fast = 48f, Near = 5f, Far = 11.5f;
        sealed class Yours { public Transform T; public float Angle, Wait = -1f; public int Damage; public Vector3 At; }
        sealed class Its { public Transform T; public Vector3 From, To; public float K, Angle; }
        readonly List<Yours> yours = new List<Yours>();
        readonly List<Its> its = new List<Its>();
        readonly MeshRenderer[] panes = new MeshRenderer[3], edges = new MeshRenderer[4];
        Argus boss;
        Transform fan;
        MeshRenderer mark;
        Color color;
        float age, warn, hold, follow, was, deep = Near;
        int caught;
        bool let;

        public float Angle { get; private set; }
        /// <summary>From its first warning until it shuts.</summary>
        public bool Opening => !let;
        public bool Holding => age >= warn && !let;
        float Left => warn + hold - age;

        public static StasisStare Create(Transform parent, Argus boss, float angle, float follow, float warn, float hold, Color color)
        {
            var s = new GameObject("Stasis Stare").AddComponent<StasisStare>();
            s.transform.SetParent(parent, false);
            s.boss = boss; s.Angle = Tunnel.Wrap(angle); s.follow = follow; s.warn = warn; s.hold = hold; s.color = color;
            s.was = Game.I.Player.Angle;
            s.fan = Smith.Node(s.transform, "Fan");
            // Leaf behind leaf of soft light from the lens out to the ring, so that it fills the slice and hides nothing in it.
            for (int k = 0; k < s.panes.Length; k++) s.panes[k] = Signals.Light(s.fan, "Light", Pane(k));
            for (int i = 0; i < s.edges.Length; i++) s.edges[i] = Signals.Light(s.fan, "Edge", Signals.Ribbon);
            s.mark = MeshKit.Child(s.fan, "Mark", MeshKit.Arc(0.95f, 1.05f, -Half, Half * 2f, 8, 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.4f), Vector3.zero, Tunnel.RingRadius).GetComponent<MeshRenderer>();
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.8f);
            s.Draw();
            return s;
        }

        /// <summary>From a point one metre up the tunnel, which Draw stretches to the lens, out to a slice of the ring.</summary>
        static Mesh Pane(int k) => MeshKit.Keep("stasis pane" + k, () =>
        {
            const int across = 12;
            float wide = Half * (1f - 0.24f * k), reach = 1.16f - 0.16f * k;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var c = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i <= across; i++)
            {
                float u = i / (float)across * 2f - 1f;
                v.Add(new Vector3(0f, 0f, 1f));
                v.Add(Forge.Polar(u * wide, Tunnel.RingRadius * reach));
                uv.Add(new Vector2(0.5f, 0.5f));
                uv.Add(new Vector2(0.5f + 0.34f * u, 0.5f));
                c.Add(Color.white);
                c.Add(new Color(1f, 1f, 1f, 0.55f));
                if (i < across) t.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 3 });
            }
            var m = new Mesh { name = "stasis pane" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        });

        bool Faces(float angle, float half = Half) => Mathf.Abs(Tunnel.Delta(Angle, angle)) < half;

        /// <summary>Hang one of the station's own shots in the slice; across is -1 to 1 from side to side of it.</summary>
        public void Hang(Vector3 from, float across)
        {
            if (Dead || let) return;
            float a = Angle + across * Half;
            its.Add(new Its { T = Blaze.Shot(transform, "Held", Look.EnemyShot, 0.36f, 5f), From = from, To = Tunnel.Ring(a) * 0.96f + new Vector3(0f, 0f, 5f + 1.3f * (its.Count % 3)), Angle = a });
        }

        /// <summary>Where to stand to fill it: inside its nearer edge, and out again before it shuts.</summary>
        public float Stand(float from) => !Holding || Left < Leaving + 0.25f ? float.NaN : Tunnel.Wrap(Angle + Mathf.Sign(Tunnel.Delta(Angle, from)) * Half * 0.6f);

        public override void Tick(float dt, Game game)
        {
            age += dt;
            if (!boss.Fighting) { End(); return; }
            PlayerShip ship = game.Player;
            if (Holding && follow > 0f) Angle = Tunnel.Wrap(Angle + Mathf.Clamp(Tunnel.Delta(Angle, ship.Angle), -follow * dt, follow * dt));
            // In the stare most of what you do is taken back.
            float moved = Tunnel.Delta(was, ship.Angle);
            if (Holding && dt > 0f && ship.Alive && !ship.Rolling && Faces(ship.Angle) && Mathf.Abs(moved) < 0.5f) ship.Drift(-moved * Slow / dt, dt);
            was = ship.Angle;
            if (Holding)
            {
                if (Left <= 0f)
                {
                    let = true;
                    AudioHub.I.Play(Sfx.WallPass, 0.9f, 1.3f);
                    Juice.I.Shake(0.2f);
                }
                Free(game);
            }
            else if (let) Free(game);
            foreach (Its s in its)
            {
                s.K = Mathf.Min(1f, s.K + dt * 2.2f);
                s.T.position = Vector3.Lerp(s.From, s.To, Tunnel.EaseOut(s.K));       // slower and slower, and then not at all
                Vector3 to = Tunnel.Ring(s.Angle);
                s.T.rotation = Quaternion.LookRotation(new Vector3(to.x, to.y, -1f) - s.T.position);
            }
            Deliver(dt);
            Draw();
            if (let && its.Count == 0 && yours.Count == 0 && age > warn + hold + 0.5f) Remove();
        }

        /// <summary>Everything it no longer faces goes on its way.</summary>
        void Free(Game game)
        {
            int n = 0;
            foreach (Yours m in yours) if (m.Wait < 0f && (let || !Faces(m.Angle, Half + 0.04f))) m.Wait = 0.012f * n++;
            for (int i = its.Count - 1; i >= 0; i--)
            {
                Its s = its[i];
                if (!let && (s.K < 1f || Faces(s.Angle, Half + 0.04f))) continue;
                Vector3 to = Tunnel.Ring(s.Angle);
                to.z = -1f;
                game.Shots.FireEnemyAt(s.T.position, to, 15f, 1.1f);
                Destroy(s.T.gameObject);
                its.RemoveAt(i);
            }
        }

        /// <summary>Your shots, let go, fly on into the lens.</summary>
        void Deliver(float dt)
        {
            for (int i = yours.Count - 1; i >= 0; i--)
            {
                Yours m = yours[i];
                if (m.Wait < 0f) continue;
                if (m.Wait > 0f) { m.Wait = Mathf.Max(0f, m.Wait - dt); continue; }
                Vector3 d = boss.LensAt - m.At;
                float step = Fast * dt;
                if (d.magnitude > step + 0.4f)
                {
                    m.At += d.normalized * step;
                    m.T.SetPositionAndRotation(m.At, Quaternion.LookRotation(d));
                    continue;
                }
                Destroy(m.T.gameObject);
                yours.RemoveAt(i);
                boss.Deliver(m.Damage);
                if (!boss.Fighting) return;
            }
        }

        /// <summary>It is beaten: what it was holding falls.</summary>
        void End()
        {
            foreach (Its s in its) Drop(s.T);
            foreach (Yours m in yours) Drop(m.T);
            its.Clear();
            yours.Clear();
            Remove();
        }

        void Drop(Transform t) => Drifter.Loose(t, transform.parent, new Vector3(0f, -0.5f, 0f), new Vector3(0f, -14f, 0f), Vector3.zero, 2f);

        /// <summary>What it lets go of goes to the whole slice at once; until just before that there is nothing in it to hurt you.</summary>
        public override bool Threatens(float angle, float within)
            => Faces(angle, Half + 0.2f) && (let ? age < warn + hold + 0.7f : Left < Mathf.Max(within, Leaving));

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Holding || z < deep || prevZ > Far + 1f || yours.Count > 90 || !Faces(angle)) return false;
            float at = Mathf.Max(prevZ, deep);
            // Each at its own depth, so that they hang as a cloud and not a wall.
            deep = Mathf.Lerp(Near, Far, Mathf.Repeat(++caught * 0.618f, 1f));
            Vector3 p = Tunnel.Point(angle, at);
            Transform t = Blaze.Shot(transform, "Held shot", new Color(0.35f, 0.8f, 1f), 0.24f + 0.03f * Mathf.Min(damage, 6), 6f, 0.3f);
            t.position = p;
            t.rotation = Quaternion.LookRotation(Tunnel.Point(angle, at + 1f) - p);
            yours.Add(new Yours { T = t, Angle = angle, At = p, Damage = damage });
            if (caught % 3 == 0) AudioHub.I.Play(Sfx.Ping, 0.2f, 1.5f);
            return true;
        }

        void Draw()
        {
            Vector3 from = boss.LensAt;
            Quaternion turn = Forge.Turn(Angle * Mathf.Rad2Deg);
            fan.localRotation = turn;
            float k = Mathf.Clamp01(age / warn), bright = let ? Mathf.Clamp01(1f - (age - warn - hold) * 5f) : age < warn ? 0.22f * k : 1f;
            // The last of it flickers: get out.
            bool last = Holding && Left < Leaving;
            if (last && Mathf.Repeat(age * 9f, 1f) > 0.55f) bright *= 0.45f;
            foreach (MeshRenderer pane in panes)
            {
                pane.transform.localScale = new Vector3(1f, 1f, from.z);
                Signals.Tint(pane, color * (0.17f * bright));
            }
            Vector3 apex = Quaternion.Inverse(turn) * from;
            for (int i = 0; i < edges.Length; i++)
            {
                // Two to a side: a wide soft one and a thin bright one in it.
                bool soft = i % 2 == 0;
                Vector3 d = Forge.Polar(i < 2 ? Half : -Half, Tunnel.RingRadius * 1.12f) - apex;
                Transform t = edges[i].transform;
                t.localPosition = apex;
                t.localRotation = Quaternion.LookRotation(d, Vector3.back);
                t.localScale = new Vector3(soft ? 0.6f : 0.14f, 1f, d.magnitude);
                Signals.Tint(edges[i], (soft ? color * 0.7f : Color.Lerp(color, Color.white, 0.6f) * 2f) * bright);
            }
            mark.enabled = age < warn ? Mathf.Repeat(age * Mathf.Lerp(4f, 12f, k), 1f) < 0.55f : last;
        }
    }
}
