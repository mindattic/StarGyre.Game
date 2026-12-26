using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 90, RELAY FALLING: THE CORDON FLAGSHIP (RSG-T220), a long black warship with a gold crest and a grapple drum on its bow. From the drum run
    /// five arms, each made of its own escorts strung nose to tail on tow cable, with a three-fingered grab at the end; whichever arms are nearest
    /// hold Outer Relay between them, and hand her on as she is swung round to stand between you and the ship. The couplings on the far side from her
    /// are bare. An arm whose coupling is shot away dies with its grab shut, so the ship ends up chained to her; and when the last goes, they let go.
    /// </summary>
    public sealed partial class CordonFlagship : KitBoss
    {
        static readonly Color Red = new Color(1f, 0.16f, 0.08f), Gold = new Color(0.62f, 0.42f, 0.13f), Black = new Color(0.055f, 0.055f, 0.07f), Burn = new Color(1f, 0.6f, 0.26f), Lit = new Color(1f, 0.74f, 0.42f), Cyan = new Color(0.3f, 1f, 0.95f);
        const int Count = 5, Fingers = 3, Batteries = 5;
        /// <summary>Out is how far she is held from the middle, and Deep how far in front of the drum; Bare is how far round from her a coupling is clear.</summary>
        const float Out = 4.7f, Deep = -6f, Rim = 3f, Bare = 1.05f, Holds = 1.35f, LetsGo = 1.6f, Elbow = 5.5f;

        sealed class Arm
        {
            public float Seat;                  // where on the drum it is rooted
            public Part Lamp;
            public Transform Coupling, Knuckle, Grab;
            public readonly Transform[] Tugs = new Transform[2], Cables = new Transform[3], Plumes = new Transform[2];
            public readonly Skeleton.Hinge[] Finger = new Skeleton.Hinge[Fingers], Cover = new Skeleton.Hinge[2];
            public Skeleton.Spring3 Mid, Bend, Hand;
            public bool Holding, Dead, Loose, Hauls;
            public float Haul;                  // how far it has gone over to hauling (RSG-T313)
            public GrabStrike Strike;
        }

        /// <summary>A coupling can be hurt while she is well round from it.</summary>
        sealed class Uncovered : Lock
        {
            readonly CordonFlagship ship;
            public Uncovered(CordonFlagship ship) { this.ship = ship; }
            public override bool Open(Part p) { foreach (Arm a in ship.arms) if (a.Lamp == p) return ship.IsBare(a); return false; }
        }

        readonly Arm[] arms = new Arm[Count];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[Batteries];
        readonly Transform[] muzzles = new Transform[Batteries], drives = new Transform[3], tow = new Transform[2];
        Skeleton.Float keel;
        Skeleton.Spring swing, drum;
        Skeleton.Spring3 lift;
        Transform rig, hub, station, winch, backlight;
        float swingTo = -Mathf.PI * 0.5f, drumTo, smoke, burn = 1f;
        Vector3 liftTo;

        protected override float Uptime => 0.42f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body; its bow is at -z

        static Kitbash.Job Works(string part, float shade = 0.2f) => Kitbash.Of(part).Paint(Livery.Grey, new Color(shade, shade, shade * 1.15f), 0f);
        static Vector3 About(float radians, float more = 0f) => new Vector3(0f, 0f, radians * Mathf.Rad2Deg + more);

        protected override void Build()
        {
            Body.Radius = 3.2f;
            Material black = Skins.Of(Surface.Plate, Black * 1.6f, 7f, 0.05f), steel = Skins.Of(Surface.Plate, new Color(0.2f, 0.2f, 0.24f), 6f, 0.06f), gold = Skins.Of(Surface.Plate, Gold, 5f, 0.1f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.6f, 0.62f, 0.9f), 0.26f, R * 4.6f);
            rig = NewNode("Rig");
            BuildShip(black, gold);
            BuildDrum(black, steel, gold);
            swing.At = swingTo;
            BuildRelay();
            for (int i = 0; i < Count; i++) BuildArm(i, black, steel, gold);
            keel = Bones.Hang(rig, 0.42f, 0.85f);
            keel.Breath = 0.12f;
            keel.Roll = 0.5f;
            var parts = new Part[Count];
            for (int i = 0; i < Count; i++) parts[i] = arms[i].Lamp;
            Guard(new Uncovered(this), parts);
            // The winch the arms run on. Nothing reaches it: it goes when the last of them does.
            Transform w = NewNode("Winch");
            Lamp(w, Foundry.Lathe("flagship winch", 8, new Vector2(0.05f, 0.62f), new Vector2(-0.08f, 0.7f), new Vector2(-0.16f, 0.5f), new Vector2(-0.05f, 0.42f)), Vector3.zero);
            Core = new Part { Name = "Winch", T = w, Hp = 1, Max = 1, Color = Red, Size = 2.4f };
            Ride(Core, winch);
            BuildSecond(black, steel, gold);
            // Everything starts where it is held.
            Lay(0f, true);
        }

        /// <summary>The flagship: a stock black hull going away up the tunnel behind its bow, a gold crest down its back, and its drives.</summary>
        void BuildShip(Material black, Material gold)
        {
            Transform ship = flagship = SiegeYard.Node(rig, "Flagship", new Vector3(3.6f, 4.3f, 11.2f), new Vector3(20f, 198f, 0f));
            SiegeYard.Ship(ship, "StriderOx", 6, Livery.Grey, 25f, 1.7f, Vector3.zero, t =>
            {
                Works("GalacticLeopard_Main_Storage", 0.12f).Fill(7f, 4.4f, 15f).Put(t);
                Works("GalacticLeopard_Main_Engine", 0.14f).Fill(8f, 5f, 6f).Put(t, new Vector3(0f, 0f, -9.5f));
                Works("VoidWhale_Main_End", 0.12f).Fill(5f, 3.6f, 6f).Put(t, new Vector3(0f, 0f, 9.6f));
            });
            Transform crest = SiegeYard.Node(ship, "Crest", Vector3.zero);
            // A row of raked blades along the spine, rising to the stern like a sail, tied by a rail.
            for (int k = 0; k < 7; k++)
            {
                float tall = 0.7f + 0.34f * k;
                SiegeYard.Put(crest, "Blade", Foundry.Hull("flagship crest" + k, new Foundry.Rib(-1.2f, 0.1f, 0.3f, 0.02f), new Foundry.Rib(-0.5f, 0.24f, tall, 0.05f, tall * 0.5f), new Foundry.Rib(0.3f, 0.2f, tall * 0.7f, 0.04f, tall * 0.35f), new Foundry.Rib(1.1f, 0.08f, 0.2f, 0.02f)), gold, new Vector3(0f, 4.4f, 5.5f - 2.4f * k), new Vector3(-10f, 0f, 0f));
            }
            SiegeYard.Put(crest, "Rail", Foundry.Rod("flagship rail", 6, 0.16f, 0.12f, new Vector3(0f, 4.3f, 8f), new Vector3(0f, 4.5f, 2f), new Vector3(0f, 4.4f, -10.5f)), gold);
            for (int e = -1; e <= 1; e += 2) SiegeYard.Put(crest, "Strake", Foundry.Rod("flagship strake" + e, 6, 0.2f, 0.1f, new Vector3(e * 3.6f, 0.4f, 9f), new Vector3(e * 4.6f, 0.6f, 2f), new Vector3(e * 5f, 0.4f, -8f)), gold);
            Kitbash.Join(crest);
            for (int k = 0; k < drives.Length; k++) drives[k] = Exhaust.Make(ship, 1.1f, 7f, Burn, new Vector3((k - 1f) * 2.8f, 0f, -12.2f), Quaternion.identity);
        }

        /// <summary>The grapple drum on its bow: five sockets round a heavy barrel, a gun mount between each two, and the winch in its middle.</summary>
        void BuildDrum(Material black, Material steel, Material gold)
        {
            hub = SiegeYard.Node(rig, "Drum", Vector3.zero);
            Transform t = SiegeYard.Node(hub, "Barrel", Vector3.zero);
            SiegeYard.Put(t, "Barrel", Foundry.Lathe("flagship drum", 30, new Vector2(3.4f, 1.9f), new Vector2(2.2f, 2.5f), new Vector2(0.9f, 2.6f), new Vector2(0.7f, 2.2f), new Vector2(-0.5f, 2.2f), new Vector2(-0.7f, 2.45f), new Vector2(-1.1f, 2.35f), new Vector2(-1.25f, 1.5f), new Vector2(-0.95f, 1.1f), new Vector2(-0.85f, 0f)), black);
            SiegeYard.Put(t, "Band", Foundry.Lathe("flagship drum band", 30, new Vector2(-0.72f, 2.44f), new Vector2(-0.76f, 2.56f), new Vector2(-1.0f, 2.5f), new Vector2(-1.02f, 2.34f)), gold);
            for (int k = 0; k < 15; k++) SiegeYard.Put(t, "Cog", MeshKit.Box(new Vector3(0.3f, 0.3f, 0.9f)), steel, Forge.Polar(k * Tunnel.TwoPi / 15f, 2.3f, 0.1f), About(k * Tunnel.TwoPi / 15f));
            for (int i = 0; i < Count; i++)
            {
                float a = i * Tunnel.TwoPi / Count;
                Works("Cylinderical_Joint", 0.3f).Fill(1.5f, 1.5f, 1.5f).Put(t, Forge.Polar(a, 2.35f, 0.1f), About(a));
                SiegeYard.Put(t, "Cheek", Foundry.Hull("flagship cheek", new Foundry.Rib(-0.9f, 0.5f, 0.3f, 0.08f), new Foundry.Rib(0f, 1.9f, 0.5f, 0.12f), new Foundry.Rib(1.6f, 1.2f, 0.4f, 0.1f)), steel, Forge.Polar(a, 2.75f, 0.2f), About(a, -90f));
            }
            Kitbash.Join(t);
            winch = SiegeYard.Node(hub, "Winch", new Vector3(0f, 0f, -1.05f));
            for (int i = 0; i < Batteries; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / Batteries;
                Transform seat = SiegeYard.Node(hub, "Battery", Forge.Polar(a, 2.5f, -0.2f), Quaternion.LookRotation(Vector3.back, Forge.Polar(a, 1f)));
                seats[i] = seat;
                Transform mount = SiegeYard.Node(seat, "Turret", new Vector3(0f, 0.15f, 0f)), barrels = SiegeYard.Node(mount, "Barrels", new Vector3(0f, 0.4f, 0.35f));
                Works("Bridge_TurretHexagonal", 0.28f).Fill(1.2f, 0.3f, 1.2f).Put(seat);
                Kitbash.Of("GalacticLeopard_Parts_Turret").Fill(0.95f, 0.65f, 1.2f).Paint(Livery.Grey, Color.white * 0.45f, 0.8f).Put(mount, new Vector3(0f, 0.38f, 0f));
                for (int e = -1; e <= 1; e += 2) Works("CraizanStar_TurretBarrel", 0.36f).Fill(0.18f, 0.22f, 1.6f).Pivot(0f, 0f, -0.8f).Put(barrels, new Vector3(e * 0.22f, 0f, 0f));
                Kitbash.Join(barrels);
                muzzles[i] = SiegeYard.Node(barrels, "Muzzle", new Vector3(0f, 0f, 1.6f));
                guns[i] = Bones.Gun(mount, barrels, 55f, 45f, 40f, 140f);
            }
        }

        /// <summary>One arm, root to grab: cable, a tug, the big coupling, cable, a second tug, and the grab. Lay strings it out.</summary>
        void BuildArm(int i, Material black, Material steel, Material gold)
        {
            Arm a = arms[i] = new Arm { Seat = i * Tunnel.TwoPi / Count };
            Transform all = NewNode("Arm " + i);
            for (int k = 0; k < a.Cables.Length; k++)
            {
                // A metre of it, drawn out to whatever length it has to be: three lines twisted.
                a.Cables[k] = SiegeYard.Node(all, "Cable", Vector3.zero);
                for (int n = 0; n < 3; n++)
                {
                    var line = new Vector3[9];
                    for (int j = 0; j < line.Length; j++) line[j] = Forge.Polar(n * Tunnel.TwoPi / 3f + j * 0.9f, 0.13f, j / 8f);
                    SiegeYard.Put(a.Cables[k], "Line", Foundry.Rod("flagship tow line" + n, 5, 0.085f, 0.085f, line), steel);
                }
                Kitbash.Join(a.Cables[k]);
            }
            for (int k = 0; k < a.Tugs.Length; k++)
            {
                Transform t = a.Tugs[k] = SiegeYard.Node(all, "Escort", Vector3.zero);
                SiegeYard.Ship(t, "StriderOx", k == 0 ? 3 : 9, Livery.Grey, k == 0 ? 3.1f : 2.7f, 1.6f, Vector3.zero, s =>
                {
                    Works("GalacticLeopard_Main_Storage", 0.16f).Fill(1.3f, 1f, 2f).Put(s);
                    Works("StriderOx_Thruster", 0.24f).Fill(1.6f, 0.7f, 1f).Put(s, new Vector3(0f, 0f, -0.9f));
                });
                // The shackles it is made fast by, fore and aft.
                Transform fast = SiegeYard.Node(t, "Shackles", Vector3.zero);
                for (int e = -1; e <= 1; e += 2)
                {
                    SiegeYard.Put(fast, "Yoke", Foundry.Lathe("flagship yoke", 12, new Vector2(-0.22f, 0.24f), new Vector2(-0.22f, 0.46f), new Vector2(0.22f, 0.46f), new Vector2(0.22f, 0.24f)), gold, new Vector3(0f, 0f, e * 1.25f));
                    for (int n = -1; n <= 1; n += 2) SiegeYard.Put(fast, "Strap", Foundry.Rod("flagship strap", 5, 0.07f, 0.07f, new Vector3(0.38f, 0f, 1.25f), new Vector3(0.72f, 0f, 0.6f), new Vector3(0.76f, 0f, 0f)), steel, Vector3.zero, new Vector3(0f, e < 0 ? 180f : 0f, n < 0 ? 180f : 0f));
                }
                Kitbash.Join(fast);
                a.Plumes[k] = Exhaust.Make(t, 0.24f, 1.8f, Burn, new Vector3(0f, 0f, -1.4f), Quaternion.identity);
            }

            // The coupling: a caged lamp in a split armoured shell, that opens like a book when she is clear of it.
            a.Coupling = SiegeYard.Node(all, "Coupling", Vector3.zero);
            Transform cage = SiegeYard.Node(a.Coupling, "Cage", Vector3.zero);
            SiegeYard.Put(cage, "Block", Foundry.Hull("flagship coupling", new Foundry.Rib(-0.25f, 1.5f, 1.5f, 0.4f), new Foundry.Rib(0.35f, 1.9f, 1.9f, 0.5f), new Foundry.Rib(1f, 1.1f, 1.1f, 0.3f)), black);
            SiegeYard.Put(cage, "Collar", Foundry.Lathe("flagship coupling collar", 16, new Vector2(-0.2f, 0.62f), new Vector2(-0.5f, 0.68f), new Vector2(-0.5f, 0.9f), new Vector2(-0.1f, 0.95f)), gold);
            for (int k = 0; k < 4; k++) SiegeYard.Put(cage, "Bar", Foundry.Rod("flagship cage bar", 5, 0.05f, 0.05f, new Vector3(0.74f, 0f, -0.4f), new Vector3(0.5f, 0f, -0.92f), new Vector3(0f, 0f, -1.05f)), steel, Vector3.zero, new Vector3(0f, 0f, 45f + 90f * k));
            Kitbash.Join(cage);
            Transform lamp = NewNode("Coupling " + i);
            Lamp(lamp, Foundry.Lathe("flagship coupling lamp", 8, new Vector2(0.1f, 0.5f), new Vector2(-0.34f, 0.5f), new Vector2(-0.5f, 0.34f), new Vector2(-0.5f, 0.12f), new Vector2(-0.34f, 0f)), Vector3.zero);
            for (int k = 0; k < 2; k++) SiegeYard.Put(lamp, "Hoop", Foundry.Lathe("flagship lamp hoop", 8, new Vector2(-0.05f, 0.5f), new Vector2(-0.05f, 0.57f), new Vector2(0.05f, 0.57f), new Vector2(0.05f, 0.5f)), steel, new Vector3(0f, 0f, -0.08f - 0.2f * k));
            a.Lamp = AddPart("Coupling " + i, lamp, a.Seat, 0.3f, 20, Red, 1.3f);
            a.Lamp.Form = 1;
            Ride(a.Lamp, SiegeYard.Node(a.Coupling, "Seat", new Vector3(0f, 0f, -0.3f)));
            for (int k = 0; k < 2; k++)
            {
                float e = k == 0 ? 1f : -1f;
                Transform on = SiegeYard.Node(a.Coupling, "Cover hinge", new Vector3(e * 1.02f, 0f, -0.2f)), cover = SiegeYard.Node(on, "Cover", Vector3.zero);
                SiegeYard.Put(cover, "Shell", Foundry.Sheet("flagship cover" + k, 5, 5, (u, v) => { float th = Mathf.Lerp(0f, 86f, u) * Mathf.Deg2Rad; return new Vector3(e * (Mathf.Cos(th) * 1.1f - 1.02f), (v - 0.5f) * 1.7f * Mathf.Lerp(1f, 0.7f, u), -Mathf.Sin(th) * 1.15f); }, (u, v) => 0.09f), black);
                SiegeYard.Put(cover, "Rib", Foundry.Rod("flagship cover rib" + k, 5, 0.07f, 0.05f, new Vector3(e * 0.12f, 0f, -0.1f), new Vector3(-e * 0.18f, 0f, -0.88f), new Vector3(-e * 0.92f, 0f, -1.22f)), gold);
                Kitbash.Join(cover);
                a.Cover[k] = Bones.Bend(cover, Vector3.up * e, -100f, 0f, 3f, 0.85f);
            }

            a.Knuckle = SiegeYard.Node(all, "Knuckle", Vector3.zero);
            Works("Cylinderical_Joint", 0.3f).Fill(0.9f, 0.9f, 0.9f).Put(a.Knuckle);
            SiegeYard.Put(a.Knuckle, "Lamp", MeshKit.Box(new Vector3(0.34f, 0.16f, 0.12f)), Look.Glow(Red, 2.2f), new Vector3(0f, 0f, -0.5f));

            // The grab: three hooked fingers round a palm, shut on what it holds. It points along +z.
            a.Grab = SiegeYard.Node(all, "Grab", Vector3.zero);
            SiegeYard.Put(a.Grab, "Palm", Foundry.Lathe("flagship palm", 12, new Vector2(-0.8f, 0.2f), new Vector2(-0.7f, 0.46f), new Vector2(-0.1f, 0.6f), new Vector2(0.1f, 0.5f), new Vector2(0.14f, 0f)), black);
            SiegeYard.Put(a.Grab, "Cuff", Foundry.Lathe("flagship cuff", 12, new Vector2(-0.5f, 0.5f), new Vector2(-0.5f, 0.66f), new Vector2(-0.3f, 0.68f), new Vector2(-0.3f, 0.54f)), gold);
            for (int f = 0; f < Fingers; f++)
            {
                Transform on = SiegeYard.Node(a.Grab, "Knuckle", Forge.Polar(f * Tunnel.TwoPi / Fingers, 0.52f, -0.05f), About(f * Tunnel.TwoPi / Fingers)), finger = SiegeYard.Node(on, "Finger", Vector3.zero);
                SiegeYard.Put(finger, "Upper", Foundry.Rod("flagship finger", 6, 0.2f, 0.16f, Vector3.zero, new Vector3(0.44f, 0f, 0.4f), new Vector3(0.6f, 0f, 0.95f)), steel);
                SiegeYard.Put(finger, "Hook", Foundry.Rod("flagship hook", 6, 0.18f, 0.03f, new Vector3(0.6f, 0f, 0.92f), new Vector3(0.5f, 0f, 1.4f), new Vector3(0.1f, 0f, 1.75f)), black);
                SiegeYard.Put(finger, "Pin", MeshKit.Prism(8, 0.2f, 0.5f), gold, Vector3.zero, new Vector3(90f, 0f, 0f));
                Kitbash.Join(finger);
                a.Finger[f] = Bones.Bend(finger, Vector3.up, -30f, 40f, 3.2f, 0.75f);
            }
        }

        /// <summary>Outer Relay as he has her: the crew's wheel with a piece gone, her spine and berth, a dish still up, and her lights still on.</summary>
        void BuildRelay()
        {
            station = NewNode("Outer Relay");
            // In pieces that can part (RSG-T313): the wheel, the spine through it, and the spokes between them.
            Transform t = relay = SiegeYard.Node(station, "Hull", Vector3.zero, new Vector3(24f, -18f, 0f));
            wheel = SiegeYard.Node(t, "Wheel", Vector3.zero);
            spine = SiegeYard.Node(t, "Spine", Vector3.zero);
            spokes = SiegeYard.Node(spine, "Spokes", Vector3.zero);
            Color shell = new Color(0.5f, 0.52f, 0.6f), dull = new Color(0.22f, 0.22f, 0.28f);
            const int Sectors = 20;
            bool Gone(int k) => k == 4 || k == 5 || k == 13;
            Forge.Weld(wheel, "flagship relay shell", shell, 0f, s =>
            {
                for (int k = 0; k < Sectors; k++)
                {
                    if (Gone(k)) continue;
                    float a = k * Tunnel.TwoPi / Sectors;
                    bool big = k % 5 == 0;
                    s.Box(Forge.Polar(a, Rim), new Vector3(big ? 0.84f : 0.66f, 0.9f, big ? 1.1f : 0.8f), Quaternion.Euler(About(a)));
                }
            });
            Forge.Weld(spine, "flagship relay spine", shell, 0f, s =>
            {
                float[] z = { -2.4f, -2f, -1.9f, -0.8f, -0.7f, 0.7f, 0.8f, 1.8f, 1.9f, 2.8f }, r = { 0.3f, 0.48f, 0.66f, 0.7f, 0.95f, 0.95f, 0.7f, 0.62f, 0.4f, 0.32f };
                for (int i = 0; i + 1 < z.Length; i++) s.Tube(new[] { new Vector3(0f, 0f, z[i]), new Vector3(0f, 0f, z[i + 1]) }, new[] { r[i], r[i + 1] }, 16);
            });
            Forge.Weld(spokes, "flagship relay spokes", shell, 0f, s => { for (int k = 0; k < 4; k++) s.Rod(Forge.Polar(k * Mathf.PI * 0.5f + 0.2f, 0.9f), Forge.Polar(k * Mathf.PI * 0.5f + 0.2f, k == 1 ? 1.9f : Rim - 0.3f), 0.17f, 8); });
            Forge.Weld(spokes, "flagship relay stays", dull, 0f, s =>
            {
                for (int k = 0; k < 4; k++) for (int e = -1; e <= 1; e += 2) s.Beam(Forge.Polar(k * Mathf.PI * 0.5f + 0.2f + e * 0.3f, 0.95f, 0.2f), Forge.Polar(k * Mathf.PI * 0.5f + 0.2f + e * 0.05f, Rim - 0.35f, 0.2f), 0.07f);
            });
            Forge.Weld(wheel, "flagship relay works", dull, 0f, s =>
            {
                for (int k = 0; k < Sectors; k++) if (!Gone(k)) s.Box(Forge.Polar((k + 0.5f) * Tunnel.TwoPi / Sectors, Rim), new Vector3(0.44f, 0.3f, 0.6f), Quaternion.Euler(About((k + 0.5f) * Tunnel.TwoPi / Sectors)));
                // Bent frames where the sectors went, the mast, and the dish.
                foreach (int k in new[] { 4, 5, 13 }) for (int e = -1; e <= 1; e += 2) s.Rod(Forge.Polar((k - 0.5f) * Tunnel.TwoPi / Sectors, Rim + 0.2f * e, 0.2f * e), Forge.Polar((k - 0.1f) * Tunnel.TwoPi / Sectors, Rim + 0.36f * e, 0.35f * e), 0.05f, 5);
            });
            mast = SiegeYard.Node(spine, "Mast", Vector3.zero);
            Forge.Weld(mast, "flagship relay mast", dull, 0f, s =>
            {
                s.Truss(new Vector2(0f, 0.9f), new Vector2(0.4f, 2.4f), 1.2f, 0.36f, 0.36f, 0.06f, 5);
                for (int k = 0; k < 3; k++) s.Rod(new Vector3(0f, 0f, 2.4f), new Vector3((k - 1f) * 1.6f, -0.4f, 3f), 0.05f, 5);
            });
            Forge.Weld(wheel, "flagship relay windows", Lit, 1.7f, s =>
            {
                for (int k = 0; k < Sectors; k++)
                {
                    if (Gone(k) || k > 5 && k < 11) continue;
                    float a = k * Tunnel.TwoPi / Sectors;
                    for (int n = -1; n <= 1; n++) s.Box(Forge.Polar(a + n * 0.07f, Rim, k % 5 == 0 ? -0.56f : -0.41f), new Vector3(0.18f, 0.12f, 0.04f), Quaternion.Euler(About(a + n * 0.07f)));
                }
            });
            Forge.Weld(spine, "flagship relay berth", Lit, 1.7f, s =>
            {
                for (int k = 0; k < 8; k++) if (k % 3 != 1) s.Box(Forge.Polar(k * Tunnel.TwoPi / 8f, 0.69f, -1.4f), new Vector3(0.05f, 0.14f, 0.3f), Quaternion.Euler(About(k * Tunnel.TwoPi / 8f)));
            });
            Forge.Weld(spine, "flagship relay lamps", Cyan, 2f, s => { for (int k = 0; k < 4; k++) s.Box(Forge.Polar(k * Mathf.PI * 0.5f + 0.8f, 0.5f, -2.1f), Vector3.one * 0.13f); });
            SiegeYard.Put(mast, "Dish", Foundry.Lathe("flagship relay dish", 20, new Vector2(0.1f, 0f), new Vector2(0f, 0.4f), new Vector2(-0.26f, 0.95f), new Vector2(-0.3f, 0.95f), new Vector2(-0.06f, 0.4f), new Vector2(0.04f, 0f)), Skins.Of(Surface.Plate, shell, 5f, 0.1f), new Vector3(0.5f, 2.4f, 0.9f), new Vector3(-16f, 22f, 0f));
            // Two lines from the ship that is trying to hold her up. They are seen when she comes free.
            for (int k = 0; k < tow.Length; k++)
            {
                tow[k] = SiegeYard.Put(station, "Tow", Foundry.Rod("flagship relay tow", 5, 0.06f, 0.06f, Vector3.zero, new Vector3(-20f, 22f, 6f), new Vector3(-44f, 40f, 14f)), Look.Lit(new Color(0.5f, 0.5f, 0.6f), 0.3f), new Vector3(-1.6f + 2.6f * k, 2.4f, 0f));
                tow[k].gameObject.SetActive(false);
            }
            shield = AddPiece("Shield", 0f, 0f, 3.3f);
            Ride(shield, station);
        }

        // ---------------------------------------------------------------- the fight

        float Lies => swing.At;
        float Off(Arm a) => Mathf.Abs(Tunnel.Delta(Root(a), Lies));
        float Root(Arm a) => a.Seat + drum.At;
        bool IsBare(Arm a) => !a.Dead && Off(a) > Bare;

        protected override IEnumerator Round()
        {
            bool late = Halved;
            // She comes round to stand in front of you, and stops dead; what was loose on her does not.
            yield return Swing(G.Player.Angle, late ? 0.95f : 1.15f, true);
            yield return Wait(0.35f);
            yield return Strike(late ? 2 : 1);
            yield return AimedBurst(Gun, late ? 5 : 4, 0.17f, 15f, () => State != St.Fight);
            yield return Wait(0.5f);
            // The drum steps on, and hands her to the next pair.
            drumTo += Tunnel.TwoPi / Count * 0.5f;
            AudioHub.I.Play(Sfx.Roll, 0.5f, 0.4f);
            float way = Tunnel.Delta(Lies, G.Player.Angle) < 0f ? -1f : 1f;
            yield return Swing(Lies + way * 2.2f, late ? 1.1f : 1.3f, late);
            yield return RingVolley(late ? 20 : 16, late ? 62f : 72f, 12.5f, G.Player.Angle + way * 0.9f);
            yield return Wait(late ? 0.6f : 0.8f);
            if (late) yield return Strike(1);
        }

        /// <summary>The next gun with a clear line, and it kicks.</summary>
        Vector3 Gun()
        {
            int best = 0;
            float near = float.MaxValue;
            for (int i = 0; i < Batteries; i++)
            {
                float d = Mathf.Abs(Tunnel.Delta(Tunnel.AngleOf(muzzles[i].position), G.Player.Angle));
                if (d < near) { near = d; best = i; }
            }
            guns[best].Fire(0.4f);
            Effects.I.Muzzle(muzzles[best].position, Burn, 0.7f);
            AudioHub.I.Play(Sfx.Shot, 0.35f, 0.6f);
            return muzzles[best].position;
        }

        /// <summary>Swing her round, the shorter way, over so many seconds: a lean back first, then all of it. Shedding, she throws off three pieces as she stops.</summary>
        IEnumerator Swing(float to, float seconds, bool shedding)
        {
            float from = swingTo, by = Tunnel.Delta(from, to), back = -Mathf.Sign(by) * 0.12f;
            Warn();
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float u = t / seconds;
                swingTo = u < 0.25f ? from + back * Tunnel.EaseInOut(u / 0.25f) : Mathf.Lerp(from + back, from + by, Tunnel.EaseInOut((u - 0.25f) / 0.75f));
                yield return null;
            }
            swingTo = from + by;
            float turned = Mathf.Sign(by);
            keel.Kick(new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, turned * 16f));
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.55f);
            Juice.I.Shake(0.16f);
            if (!shedding) yield break;
            // On past where she stopped, the way she was going, so there is always the other side of her to go to.
            for (int k = 0; k < 3; k++) G.AddHazard(ShedPiece.Create(G.HazardRoot, station.position, swingTo + turned * (0.15f + 0.62f * k), CurrentZ + Deep, 13f + k, k + Random.Range(0, 3), Burn));
        }

        /// <summary>Free arms reach for you, one after another: the grab draws back over the mark, comes down on it, shuts, and hauls out again.</summary>
        IEnumerator Strike(int times)
        {
            for (int n = 0; n < times; n++)
            {
                Arm best = null;
                float near = float.MaxValue;
                foreach (Arm a in arms)
                {
                    float d = Mathf.Abs(Tunnel.Delta(Root(a), G.Player.Angle));
                    if (a.Dead || a.Holding || a.Strike != null || d >= near) continue;
                    near = d; best = a;
                }
                if (best == null) yield break;
                best.Strike = GrabStrike.Create(G.HazardRoot, G.Player.Angle, () => State == St.Fight);
                G.AddHazard(best.Strike);
                yield return Wait(n + 1 < times ? 0.75f : GrabStrike.Warned + 0.5f);
            }
        }

        protected override void OnHalved()
        {
            burn = 1.6f;
            keel.Kick(new Vector3(1f, 0f, 2f), new Vector3(8f, 0f, -24f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.4f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            if (Form == 2) { BreechGone(p); return; }
            bool any = false;
            foreach (Arm a in arms)
            {
                if (a.Lamp == p)
                {
                    // It dies shut: from now on it hangs on to her whichever way she goes.
                    a.Dead = true;
                    a.Holding = true;
                    foreach (Transform plume in a.Plumes) plume.gameObject.SetActive(false);
                    a.Bend.Kick(new Vector3(0f, 0f, -9f));
                    a.Mid.Kick(new Vector3(0f, -6f, 3f));
                }
                any |= !a.Dead;
            }
            keel.Kick(new Vector3(0f, 0f, 2f), new Vector3(-10f, 0f, 14f));
            if (!any) Damage(Core, Core.Hp, winch.position);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying;
            Around.Fade(backlight, CurrentZ - Z);
            Vector3 mark = G.Player.Position;
            if (Form == 1) foreach (Skeleton.Turret g in guns) g.Track(mark);
            if (!dying && Form == 1)
            {
                // The ship leans away from her weight, and is dragged a little toward her.
                Vector3 pull = Forge.Polar(Lies, 1f);
                keel.Shift = pull * 0.35f;
                keel.Lean = new Vector3(pull.y * 3f, -pull.x * 3f, 0f);
            }
            Lay(dt, false);
            foreach (Transform d in drives) d.localScale = new Vector3(burn, burn, burn * burn);
            smoke -= dt;
            if (smoke < 0f)
            {
                smoke = Form == 1 ? 0.13f : 0.5f;
                foreach (Arm a in arms) if (a.Dead && !a.Loose) Vfx.I.Burn(a.Coupling.position, 1.1f, Random.value);
            }
        }

        /// <summary>Puts her, the drum and every arm where they are: each arm strung from its socket through its coupling and knuckle to its grab.</summary>
        void Lay(float dt, bool atOnce)
        {
            swing.Tick(swingTo, 2.2f, 0.9f, dt);
            drum.Tick(drumTo, 1.3f, 0.85f, dt);
            lift.Tick(liftTo, 0.9f, 1f, dt);
            hub.localRotation = Forge.Turn(drum.At * Mathf.Rad2Deg);
            Vector3 held = Forge.Polar(Lies, Out, Deep) + lift.At;
            station.localPosition = held;
            // She turns with the swing, as a thing gripped by its edge does.
            station.localRotation = Quaternion.Euler(0f, 0f, Lies * Mathf.Rad2Deg * 0.35f) * Quaternion.Euler(0f, 0f, swing.Speed * 5f);
            if (Form == 2) held = LayWorn(held);
            bool dying = State == St.Dying;
            // Where the drum has gone, once the ship is going down: the arms are dragged after it.
            Vector3 fallen = dying ? transform.InverseTransformPoint(hub.position) : Vector3.zero;
            foreach (Arm a in arms)
            {
                float root = Root(a), off = Off(a);
                if (!dying && !a.Dead) a.Holding = a.Strike == null && off < (a.Holding ? LetsGo : Holds);
                if (a.Strike != null && a.Strike.Dead) a.Strike = null;
                bool grips = a.Holding && !a.Loose;

                Vector3 socket = transform.InverseTransformPoint(hub.TransformPoint(Forge.Polar(a.Seat, 2.7f, 0.1f)));
                Vector3 elbow = Forge.Polar(root, Elbow, -1.6f) + fallen, rest = Forge.Polar(root + 0.22f, 7.3f, -5.4f), mid = Vector3.Lerp(elbow, rest, 0.5f) + Forge.Polar(root - 0.1f, 0.9f, -0.4f), way = Vector3.back + Forge.Polar(root, 0.25f);
                Vector3 hand = rest;
                if (a.Loose) { hand = Forge.Polar(root, 6.4f, 5f) + fallen; mid = Forge.Polar(root, 6.6f, 1.6f) + fallen; way = Vector3.forward; }
                else if (grips)
                {
                    // It takes her by the edge that is nearest to it.
                    Vector3 from = elbow - held;
                    from.z = 0f;
                    way = -from.normalized;
                    hand = held - way * (Rim + 1.5f);
                    mid = Vector3.Lerp(elbow, hand, 0.5f) + Forge.Polar(root, 0.8f, -0.9f);
                }
                bool worn = Form == 2 && !a.Loose;
                if (worn) Brace(a, ref elbow, ref mid, ref hand, ref way);
                if (a.Strike != null)
                {
                    Vector3 at = transform.InverseTransformPoint(a.Strike.At);
                    way = (at - elbow).normalized;
                    // The palm stops short, so that it is the fingers that reach the ring.
                    a.Hand.Tick(at - way * 1.1f, 9f, 1f, dt);
                    a.Bend.Tick(Vector3.Lerp(elbow, at, 0.5f) + Forge.Polar(root, 0.5f), 5f, 0.9f, dt);
                }
                else if (atOnce) { a.Hand.Set(hand); a.Bend.Set(mid); }
                else { a.Hand.Tick(hand, worn && a.Hauls ? 9f : worn ? 6f : grips ? 4f : 1.5f, 0.9f, dt); a.Bend.Tick(mid, worn ? 4f : 2f, 0.7f, dt); }
                if (atOnce) a.Mid.Set(elbow); else a.Mid.Tick(elbow, worn ? 5f : 2.4f, 0.75f, dt);

                Vector3 outward = Forge.Polar(root, 1f);
                a.Coupling.SetLocalPositionAndRotation(a.Mid.At, Quaternion.LookRotation(Vector3.forward - outward * 0.35f, outward));
                a.Knuckle.localPosition = a.Bend.At;
                a.Grab.SetLocalPositionAndRotation(a.Hand.At, Quaternion.LookRotation(way, outward));
                Span(a.Cables[0], socket, a.Mid.At);
                Span(a.Cables[1], a.Mid.At, a.Bend.At);
                Span(a.Cables[2], a.Bend.At, a.Hand.At);
                Sit(a.Tugs[0], a.Mid.At, a.Bend.At, outward);
                Sit(a.Tugs[1], a.Bend.At, a.Hand.At, outward);
                float shut = a.Loose ? 38f : a.Strike != null ? a.Strike.Shut ? -24f : 34f : grips ? -8f : 14f;
                foreach (Skeleton.Hinge f in a.Finger) f.Aim = shut;
                foreach (Skeleton.Hinge c in a.Cover) c.Aim = IsBare(a) || a.Dead || dying ? -96f : 0f;
            }
        }

        static void Span(Transform cable, Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            if (d.sqrMagnitude < 0.01f) return;
            cable.SetLocalPositionAndRotation(from, Quaternion.LookRotation(d, Vector3.up));
            cable.localScale = new Vector3(1f, 1f, d.magnitude);
        }

        /// <summary>An escort rides the middle of its length of cable, nose to the grab.</summary>
        static void Sit(Transform tug, Vector3 from, Vector3 to, Vector3 up)
        {
            Vector3 d = to - from;
            if (d.sqrMagnitude > 0.01f) tug.SetLocalPositionAndRotation(Vector3.Lerp(from, to, 0.52f), Quaternion.LookRotation(d, up));
        }

        /// <summary>The arms let go one at a time. She goes up on her own lines; the flagship lights everything it has, and goes over the lip all the same.</summary>
        protected override IEnumerator Die()
        {
            Warn();
            yield return Wait(0.35f);
            for (int i = 0; i < Count; i++)
            {
                Arm a = arms[i];
                a.Loose = true;
                foreach (Skeleton.Hinge f in a.Finger) f.Kick(500f);
                a.Hand.Kick(Forge.Polar(Root(a), 7f, 12f));
                Effects.I.Sparks(a.Grab.position, Burn, 9);
                Vfx.I.Fireball(a.Coupling.position, 1.2f, Burn);
                AudioHub.I.Play(Sfx.Hit, 0.9f, 0.4f + 0.06f * i);
                keel.Kick(new Vector3(0f, -1.5f, 0f), new Vector3(6f, 0f, i % 2 == 0 ? 18f : -18f));
                Juice.I.Shake(0.2f);
                // She lurches as each one goes.
                swing.Speed += i % 2 == 0 ? 0.5f : -0.5f;
                yield return Wait(0.34f);
            }
            foreach (Transform t in tow) t.gameObject.SetActive(true);
            if (Form == 2) yield return SlipOff();
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.5f);
            // Up, across and away from you, slowly at first.
            for (float t = 0f; t < 3.8f; t += Time.deltaTime)
            {
                float up = Mathf.Max(0f, t - 0.2f), down = Mathf.Max(0f, t - 0.7f);
                liftTo = new Vector3(-3.4f, 4.4f, 2f) * (up * up);
                burn = Mathf.MoveTowards(burn, 2.6f, 2f * Time.deltaTime);
                keel.Shift = new Vector3(1f, -6f, 1.5f) * (down * down);
                keel.Lean = new Vector3(-15f * down, 0f, 9f * down);
                if (Random.value < 9f * Time.deltaTime) Vfx.I.Fireball(hub.position + new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(-2f, 2f), Random.Range(0f, 8f)), Random.Range(0.8f, 1.7f), Burn);
                if (down > 0f && Random.value < 3f * Time.deltaTime) { AudioHub.I.Play(Sfx.Boom, 0.6f, 0.8f); Juice.I.Shake(0.18f); }
                yield return null;
            }
            // Both are out of sight by now: she is safe, and it is not to go up in front of you.
            foreach (Transform c in transform) if (c != rig) c.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.45f);
            Juice.I.Flash(Burn, 0.35f);
            Juice.I.Shake(0.7f);
        }
    }

    /// <summary>
    /// One reach of the flagship's grab (RSG-T220): a mark on the ring, the open grab hung over it, then down on to it and shut. It kills only
    /// while it is on the ring, and then it is drawn out again up the tunnel.
    /// </summary>
    public sealed class GrabStrike : Hazard
    {
        internal const float Warned = 1f;
        const float Down = 0.24f, Hold = 0.4f, Back = 0.8f, Half = 0.34f, Over = 10f;
        float angle, age;
        System.Func<bool> on;
        MeshRenderer mark;

        /// <summary>Where the grab is.</summary>
        internal Vector3 At { get; private set; }
        internal bool Shut => age > Warned + Down;

        internal static GrabStrike Create(Transform parent, float angle, System.Func<bool> on)
        {
            var s = new GameObject("Grab Strike").AddComponent<GrabStrike>();
            s.transform.SetParent(parent, false);
            s.angle = Tunnel.Wrap(angle);
            s.on = on;
            s.mark = MeshKit.Child(s.transform, "Mark", MeshKit.Arc(0.93f, 1.07f, -Half, Half * 2f, 6, 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, angle * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>();
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.7f);
            s.Place();
            return s;
        }

        void Place()
        {
            float z = age < Warned ? Over + 1.6f * Tunnel.EaseInOut(age / Warned)
                : age < Warned + Down ? Mathf.Lerp(Over + 1.6f, 0f, Mathf.Pow((age - Warned) / Down, 1.6f))
                : age < Warned + Down + Hold ? 0f : Over * Tunnel.EaseInOut((age - Warned - Down - Hold) / Back);
            At = Tunnel.Point(angle, z);
            mark.enabled = age < Warned + Down && Mathf.Repeat(age * Mathf.Lerp(4f, 12f, age / Warned), 1f) < 0.55f;
        }

        bool Lands => At.z < 2.2f && age > Warned;

        public override void Tick(float dt, Game game)
        {
            bool was = Shut;
            age += dt;
            if (!on() || age > Warned + Down + Hold + Back) { Remove(); return; }
            Place();
            if (Shut && !was)
            {
                Vector3 at = Tunnel.Ring(angle);
                AudioHub.I.Play(Sfx.Boom, 0.8f, 0.6f);
                Effects.I.Sparks(at, Look.Gold, 9);
                Juice.I.Shake(0.28f);
            }
            if (Lands && game.Player.Alive && Mathf.Abs(Tunnel.Delta(angle, game.Player.Angle)) < Half) game.PlayerCrash();
        }

        public override bool Threatens(float a, float within)
            => Mathf.Abs(Tunnel.Delta(angle, a)) < Half + 0.08f && age + within > Warned && age < Warned + Down + Hold + Back * 0.4f;
        public override bool ShotHits(float a, float prevZ, float z, Vector3 p0, Vector3 p1, int damage, Game game) => false;
    }

    /// <summary>
    /// Something Outer Relay had loose on her, thrown off when she is stopped short (RSG-T220): a length of mast, a radiator or a pressure door,
    /// tumbling on down the cone to its mark.
    /// </summary>
    public sealed class ShedPiece : Mover
    {
        float speed, startZ;
        Vector3 from, spin;
        Transform model;
        MeshRenderer mark;

        public static ShedPiece Create(Transform parent, Vector3 from, float angle, float z, float speed, int kind, Color lamp)
        {
            ShedPiece s = New<ShedPiece>(parent, "Shed Piece", 0.8f);
            s.Angle = Tunnel.Wrap(angle); s.Z = s.startZ = z; s.speed = speed; s.from = from; s.Reach = 1.6f;
            s.spin = Random.onUnitSphere * 170f;
            s.model = SiegeYard.Node(s.transform, "Piece", Vector3.zero, Random.onUnitSphere * 180f);
            Color shell = new Color(0.5f, 0.52f, 0.6f), dull = new Color(0.24f, 0.24f, 0.3f);
            switch (kind % 3)
            {
                case 0:
                    Forge.Weld(s.model, "shed mast", shell, 0f, k => k.Truss(new Vector2(0f, -1.3f), new Vector2(0f, 1.3f), 0f, 0.44f, 0.44f, 0.09f, 5).Beam(new Vector3(-0.7f, 0.6f, 0f), new Vector3(0.7f, 0.6f, 0f), 0.11f).Beam(new Vector3(-0.5f, -0.4f, 0f), new Vector3(0.5f, -0.4f, 0f), 0.11f));
                    break;
                case 1:
                    Forge.Weld(s.model, "shed radiator", dull, 0f, k => { k.Box(Vector3.zero, new Vector3(1.7f, 1.9f, 0.1f)); for (int i = 0; i < 7; i++) k.Box(new Vector3(0f, -0.84f + 0.28f * i, -0.1f), new Vector3(1.6f, 0.05f, 0.12f)); k.Rod(new Vector3(-0.86f, -1f, 0f), new Vector3(-0.86f, 1f, 0f), 0.09f, 6).Rod(new Vector3(0.86f, -1f, 0f), new Vector3(0.86f, 1f, 0f), 0.09f, 6); });
                    break;
                default:
                    SiegeYard.Put(s.model, "Door", Foundry.Lathe("shed door", 20, new Vector2(-0.14f, 0f), new Vector2(-0.12f, 0.8f), new Vector2(0f, 1.1f), new Vector2(0.16f, 1.1f), new Vector2(0.2f, 0.9f), new Vector2(0.16f, 0f)), Skins.Of(Surface.Plate, shell, 4f, 0.1f));
                    Forge.Weld(s.model, "shed door dogs", dull, 0f, k => { for (int i = 0; i < 6; i++) k.Box(Forge.Polar(i * Tunnel.TwoPi / 6f, 0.8f, -0.2f), new Vector3(0.44f, 0.16f, 0.12f), Forge.Turn(i * 60f)); });
                    break;
            }
            Forge.Weld(s.model, "shed lamp", lamp, 2f, k => k.Box(new Vector3(0f, 0.6f, -0.16f), new Vector3(0.22f, 0.1f, 0.08f)));
            float half = s.Reach / Tunnel.RingRadius;
            s.mark = MeshKit.Child(s.transform, "Mark", MeshKit.Arc(0.95f, 1.05f, -half, half * 2f, 4, 0.02f), Signals.Marking, Vector3.zero, Vector3.zero, Tunnel.RingRadius).GetComponent<MeshRenderer>();
            s.Place();
            return s;
        }

        void Place()
        {
            // Off her and on to the cone over the first third of the throw.
            transform.position = Vector3.Lerp(new Vector3(from.x, from.y, Z), Tunnel.Point(Angle, Z), Tunnel.EaseOut((startZ - Z) / (startZ * 0.35f)));
            mark.transform.SetPositionAndRotation(new Vector3(0f, 0f, 0.4f), Forge.Turn(Angle * Mathf.Rad2Deg));
            mark.enabled = Z > 1f && Mathf.Repeat(Age * Mathf.Lerp(12f, 4f, Z / startZ), 1f) < 0.55f;
        }

        public override void Tick(float dt, Game game)
        {
            Age += dt;
            Z -= speed * dt;
            Place();
            model.Rotate(spin * dt, Space.World);
            if (Meets(game.Player)) game.PlayerCrash();
            if (Z < -8f) Remove();
        }

        protected override bool At(float ahead, out float angle, out float z)
        {
            angle = Angle;
            z = Z - speed * ahead;
            return true;
        }
    }
}
