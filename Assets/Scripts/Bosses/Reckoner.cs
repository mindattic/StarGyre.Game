using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 80, THE COGWORKS: a command station (RSG-T242). A stock heavy cruiser with a gun disc clamped to its prow: twelve bays round
    /// the disc's face, a launching ring turning behind them, four armoured generators on outriggers, and one siege cannon on a jointed arm
    /// that slews round the reactor. The arm calls the bays one after another, and three of them stay shut.
    /// </summary>
    public sealed partial class Reckoner : KitBoss
    {
        static readonly Color Amber = new Color(1f, 0.55f, 0.1f), Siege = new Color(1f, 0.36f, 0.08f), Arc = new Color(0.12f, 0.45f, 1f), Red = new Color(1f, 0.08f, 0.05f), Violet = new Color(0.42f, 0.16f, 1f);
        const int Bays = TwelveCount.Bays, Gens = 4;
        const float Tilt = 16f, Disc = 3.2f, BayAt = 2.12f, SlewRate = 260f, Grown = 1.4f;
        /// <summary>Where the generators stand on the rim, as the player sees it: turned off the upright, so that no two of them sit level like eyes.</summary>
        static readonly float[] GenAt = { 0.3f, 2.05f, 3.75f, 5.2f };

        sealed class Bay
        {
            public Skeleton.Hinge Shutter;
            public Transform Barrel, Muzzle;
            public MeshRenderer Lamp;
            public Skeleton.Spring Run;
            public bool Loaded, Dark;
        }

        sealed class Generator
        {
            public Part Part;
            public Skeleton.Hinge Mount;
            public Skeleton.Turret Gun;
            public Transform Seat, Muzzle, Leaf;
            public MeshRenderer Feed;
        }

        readonly Bay[] bays = new Bay[Bays];
        readonly Generator[] gens = new Generator[Gens];
        readonly Skeleton.Beat fling = new Skeleton.Beat(0.75f, 0.12f, 0.3f, 0.9f);
        Skeleton.Float keel;
        Skeleton.Hinge slew, mast;
        Skeleton.Limb arm;
        Skeleton.Turret cannon;
        Transform ship, ring, dish, heartSeat, turntable, cradle, muzzle, coil, counter;
        TwelveCount count;
        SiegeBeam siege;
        Material hull, plate, steel, iron, hazard, dark;
        float armAt, stepIn, ringAt, ringSpeed = 14f;
        bool fired, dying, dead;

        protected override float Uptime => 0.72f;
        protected override bool HullTurns => false;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        /// <summary>A place on the disc by the player's angle: the ship is built bow along +z and turned to face you, so its x runs the other way.</summary>
        static Vector3 On(float a, float r, float z) => new Vector3(-Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
        /// <summary>Turned so that its +y points out from the middle of the disc.</summary>
        static Vector3 Outward(float a) => new Vector3(0f, 0f, 90f - a * Mathf.Rad2Deg);
        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Kitbash.Job Works(string name, float shade = 0.3f) => Kitbash.Of(name).Paint(Livery.Grey, new Color(shade * 1.2f, shade * 1.4f, shade * 1.75f), 0f);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe("reckoner " + key, sides, line);
        }

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 3.9f * Grown;
            // Cold blue steel: the hall behind it is all brass and rust.
            hull = Skins.Of(Surface.Plate, new Color(0.22f, 0.27f, 0.36f), 3.6f, 0.08f);
            plate = Skins.Of(Surface.Plate, new Color(0.36f, 0.42f, 0.52f), 2.6f, 0.08f);
            steel = Skins.Of(Surface.Plate, new Color(0.5f, 0.55f, 0.62f), 1.8f, 0.08f);
            iron = Skins.Of(Surface.Plate, new Color(0.075f, 0.09f, 0.12f), 2.2f, 0.04f);
            hazard = Skins.Of(Surface.Hazard, new Color(0.55f, 0.52f, 0.45f), 0.9f, 0.05f);
            dark = Look.Lit(new Color(0.02f, 0.018f, 0.016f));
            ship = NewNode("Station");
            // Bow down, so that the cruiser behind the disc stands up over it.
            ship.localRotation = Quaternion.Euler(Tilt, 180f, 0f);
            ship.localScale = Vector3.one * Grown;
            // Its prow runs from x -1 to 1 and y -0.4 to 4 and ends at z -1.4; the holds from x 2.7 to 4.8, back of z -6; the pods hang at x 6.8, z -14.
            if (Kitbash.Real && Fleet.Make(ship, "VoidWhale", 1, Livery.Blue, 18f, 0.25f) is Transform stock) { stock.localPosition = P(0f, 1.8f, -10.4f); cruiser = stock; }
            else BuildSpareShip();
            // A cold haze behind it, for its outline to stand against.
            MeshKit.Child(NewNode("Haze"), "Halo", Look.HaloCard, Look.Halo(new Color(0.3f, 0.5f, 0.8f), 0.35f), P(0f, 3f, 25f), Vector3.zero, 36f);
            BuildDisc();
            BuildClamps();
            BuildReactor();
            BuildRing();
            BuildKeel();
            BuildMast();
            keel = Bones.Hang(ship, 0.36f, 0.42f);
            keel.Breath = 0.22f; keel.Roll = 0.8f;
            for (int i = 0; i < Bays; i++) BuildBay(i);
            for (int i = 0; i < Gens; i++) BuildGenerator(i);
            BuildArm();
            BuildAstrolabe();
        }

        /// <summary>The same cruiser on the same lines for a machine without the fleet.</summary>
        void BuildSpareShip()
        {
            Transform h = Joint(ship, "Cruiser", P(0f, 1.8f, -10.4f));
            Bit(h, "Prow", Foundry.Hull("reckoner prow", Rib(-8f, 2.4f, 4f, 0.7f), Rib(3f, 2.2f, 4.2f, 0.5f), Rib(8.4f, 2f, 4.4f, 0.4f), Rib(9f, 1.6f, 3.8f, 0.4f)), hull);
            Bit(h, "Waist", Foundry.Hull("reckoner waist", Rib(-7f, 5.4f, 1.9f, 0.5f), Rib(3f, 5f, 1.8f, 0.5f), Rib(5f, 3f, 1.6f, 0.4f)), iron);
            Of("VoidWhale_Parts_Bridge", plate).Fill(2.6f, 1.6f, 3f).Pivot(0f, -1f, 0f).Put(h, P(0f, 1.4f, -5.4f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(h, "Hold", Foundry.Hull("reckoner hold", Rib(-7.4f, 1.8f, 3.6f, 0.4f), Rib(-6.4f, 2.1f, 4.2f, 0.4f), Rib(3f, 2.1f, 4.2f, 0.4f), Rib(4f, 1.9f, 3.2f, 0.4f)), hull, P(s * 3.75f, -0.5f, 0f));
                for (int k = 0; k < 4; k++) Of("SpaceExcalibur_Armor_02", k % 2 == 0 ? plate : hull).Fill(0.4f, 3.2f, 2.5f).Mirror(s < 0).Put(h, P(s * 4.85f, -0.4f, 2.2f - k * 2.5f));
                Of("VoidWhale_Main_Wing", plate).Fill(2.4f, 0.6f, 1.8f).Put(h, P(s * 5.8f, -0.4f, -6f));
                Works("VoidWhale_Parts_Thruster", 0.28f).Fill(1.7f, 1.7f, 3.4f).Put(h, P(s * 7f, -0.4f, -6f));
            }
            Kitbash.Join(h);
        }

        void BuildDisc()
        {
            Transform d = Joint(ship, "Disc", Vector3.zero);
            Works("Cylinderical_CoreShort", 0.42f).Fill(Disc * 2f, Disc * 2f, 2f).Put(d);
            Bit(d, "Back", Turned("back", 24, -1.9f, 0f, -1.9f, 1.5f, -0.9f, 2.7f, -0.6f, 2.9f), hull);
            for (int i = 0; i < Bays; i++)
            {
                // Between every two bays a buttress, and over it a lapped rim plate, wider at every third.
                float a = (i + 0.5f) * Tunnel.TwoPi / Bays;
                Transform b = Joint(d, "Buttress", On(a, BayAt + 0.2f, 1.02f), Outward(a));
                Bit(b, "Rib", Foundry.Hull("reckoner buttress", Rib(-0.3f, 0.26f, 1.7f, 0.06f), Rib(0.2f, 0.2f, 1.5f, 0.06f), Rib(0.36f, 0.12f, 1f, 0.05f, -0.1f)), i % 2 == 0 ? steel : plate);
                Works("SpaceSphinx_PipeSec").Fill(0.16f, 0.2f, 0.9f).Put(b, P(0.17f, 0.1f, 0.05f), P(90f, 0f, 0f));
                Of("SpaceSphinx_ShieldPlate", i % 3 == 0 ? steel : hull).Fill(i % 3 == 0 ? 1.45f : 1.2f, 0.22f, 0.8f).Put(b, P(0f, 0.72f, -0.05f), P(68f, 0f, 0f));
                for (int k = -1; k <= 1; k += 2) Bit(b, "Bolt", Turned("bolt", 6, 0f, 0.07f, 0.05f, 0.065f, 0.05f, 0f), steel, P(k * 0.3f, 0.68f, 0.14f));
            }
            Bit(d, "Hub", Turned("hub", 24, 0.7f, 1.55f, 1.05f, 1.55f, 1.12f, 1.46f, 1.12f, 0.98f, 1.68f, 0.98f, 1.72f, 0.9f, 1.72f, 0.8f, 0.6f, 0.76f, 0.6f, 0f), steel);
            Kitbash.Join(d);
        }

        /// <summary>What holds the disc on the prow: a saddle, two jaws over the plating with rams on them, and struts to the holds.</summary>
        void BuildClamps()
        {
            Transform c = Joint(ship, "Saddle", Vector3.zero);
            Bit(c, "Trunnion", Foundry.Hull("reckoner trunnion", Rib(-3.4f, 2.7f, 4.7f, 0.5f, 1.8f), Rib(-2.2f, 3.2f, 4.9f, 0.7f, 1.6f), Rib(-1.2f, 3.6f, 4.2f, 1f, 0.8f)), iron);
            for (int s = -1; s <= 1; s += 2)
            {
                Of("SpaceExcalibur_Armor_01", plate).Fill(0.4f, 3.6f, 3f).Mirror(s < 0).Put(c, P(s * 1.65f, 1.7f, -3f), P(0f, s * -6f, 0f));
                Bit(c, "Jaw", Foundry.Rod("reckoner jaw" + s, 8, 0.24f, 0.17f, P(s * 1.7f, 1.8f, -1.6f), P(s * 1.9f, 3.6f, -1.9f), P(s * 1.4f, 4.4f, -2.4f), P(s * 0.6f, 4.35f, -2.8f)), steel);
                Bit(c, "Strut", Foundry.Rod("reckoner strut" + s, 8, 0.17f, 0.2f, P(s * 2.3f, 0.9f, -0.9f), P(s * 2.9f, 1.1f, -3.4f), P(s * 3.4f, 1.6f, -6.2f)), steel);
                Bit(c, "Low strut", Foundry.Rod("reckoner low strut" + s, 8, 0.15f, 0.18f, P(s * 1.9f, -1.4f, -1f), P(s * 2.7f, -0.9f, -3.4f), P(s * 3.6f, 0.2f, -6.2f)), plate);
                Works("Cylinderical_Joint").Fill(0.7f, 0.8f, 0.7f).Put(c, P(s * 3.4f, 1.6f, -6f));
                Works("Cylinderical_Joint").Fill(0.6f, 0.7f, 0.6f).Put(c, P(s * 2.3f, 0.9f, -0.9f));
            }
            Kitbash.Join(c);
            for (int s = -1; s <= 1; s += 2) Piston(ship, P(s * 1.5f, 4.1f, -4.6f), ship, P(s * 1.4f, 4.25f, -2.4f), 1.8f, 0.13f);
        }

        /// <summary>The reactor sits deep in the hub in a cage of coils, under four armoured leaves, each held shut by its own generator.</summary>
        void BuildReactor()
        {
            Transform r = Joint(ship, "Reactor", P(0f, 0f, 1.1f));
            for (int k = 0; k < 8; k++)
            {
                float a = (k + 0.5f) * Mathf.PI / 4f;
                Bit(r, "Coil", Foundry.Rod("reckoner coil" + k, 6, 0.08f, 0.045f, Forge.Polar(a, 0.78f, -0.4f), Forge.Polar(a, 0.76f, 0.2f), Forge.Polar(a, 0.6f, 0.44f), Forge.Polar(a, 0.42f, 0.5f)), k % 2 == 0 ? steel : iron);
            }
            Kitbash.Join(r);
            Heart("Reactor", 210, Red, 0.42f);
            Core.T.localScale = Vector3.one * Grown;
            Ride(Core, heartSeat = Joint(r, "Heart Seat", P(0f, 0f, 0.05f)));
            for (int k = 0; k < 4; k++) Lamp(Core.T, Turned("core ring", 16, -0.035f, 0.5f, 0f, 0.56f, 0.035f, 0.5f), P(0f, 0f, -0.3f + k * 0.13f));
        }

        /// <summary>The launching ring behind the bays: a stock warp ring on rollers, with two carriages that throw the doors.</summary>
        void BuildRing()
        {
            ring = Joint(ship, "Launching ring", P(0f, 0f, -0.5f));
            Works("Cylinderical_WarpRing", 0.4f).Fill(7.5f, 8f, 0.95f).Put(ring);
            for (int k = 0; k < 2; k++)
            {
                float a = k * Mathf.PI + 0.3f;
                Transform c = Joint(ring, "Carriage", On(a, 3.62f, 0.35f), Outward(a));
                Of("VoidWhale_Parts_Buffer", steel).Fill(1.5f, 0.5f, 0.7f).Put(c);
                for (int s = -1; s <= 1; s += 2) Of("Bridge_TurretLock", plate).Fill(0.35f, 0.7f, 0.4f).Mirror(s < 0).Put(c, P(s * 0.6f, 0.1f, 0.22f));
                Bit(c, "Stripe", MeshKit.Box(P(0.8f, 0.14f, 0.05f)), hazard, P(0f, 0f, 0.37f));
            }
            Kitbash.Join(ring);
            for (int k = 0; k < 6; k++)
            {
                float a = (k + 0.25f) * Tunnel.TwoPi / 6f;
                Transform w = Joint(ship, "Roller", On(a, 3.86f, -0.95f), Outward(a));
                Works("Cylinderical_HingeInverted").Fill(0.3f, 0.7f, 0.9f).Put(w);
                Bit(w, "Wheel", Turned("roller", 10, -0.2f, 0f, -0.2f, 0.17f, 0.2f, 0.17f, 0.2f, 0f), steel, P(0f, -0.05f, 0.4f), P(0f, 90f, 0f));
                Bit(w, "Stay", Foundry.Rod("reckoner stay", 6, 0.12f, 0.12f, P(0f, 0.1f, -0.2f), P(0f, -0.7f, -0.9f), P(0f, -1.9f, -0.7f)), iron);
                Kitbash.Join(w);
            }
        }

        /// <summary>Under it a long docking keel, off the middle line, with a boom out to one side.</summary>
        void BuildKeel()
        {
            Transform k = Joint(ship, "Keel", P(0.35f, -2.2f, -1.5f), P(10f, 0f, 0f));
            Bit(k, "Fin", Foundry.Hull("reckoner keel", Rib(-0.4f, 1.9f, 2.2f, 0.4f), Rib(1.6f, 1.5f, 1.9f, 0.4f), Rib(2.2f, 1f, 1.4f, 0.3f), Rib(4.4f, 0.5f, 0.8f, 0.16f)), hull, Vector3.zero, P(90f, 0f, 0f));
            Of("VoidWhale_Parts_Cockpit", plate).Fill(1.1f, 2.8f, 1.5f).Put(k, P(0f, -1.5f, 0.75f));
            for (int s = -1; s <= 1; s += 2)
            {
                Of("SpaceExcalibur_Armor_02", plate).Fill(0.26f, 2f, 1.7f).Mirror(s < 0).Put(k, P(s * 0.9f, -0.7f, 0.1f));
                Works("VoidWhale_Parts_Pipe", 0.34f).Fill(0.16f, 2.6f, 0.16f).Put(k, P(s * 0.55f, -2.2f, 0.5f), P(0f, 0f, s * 7f));
            }
            Works("Bridge_Antenna", 0.36f).Fill(0.14f, 2.2f, 0.14f).Pivot(0f, 1f, 0f).Put(k, P(0f, -4.2f, 0f));
            Works("Bridge_Truss", 0.34f).Fill(0.5f, 2.9f, 0.5f).Pivot(0f, -1f, 0f).Put(k, P(0.6f, -1.6f, -0.2f), P(0f, 0f, -112f));
            Works("Storage_Tank", 0.34f).Fill(0.8f, 0.8f, 1.9f).Put(k, P(2.3f, -2.75f, -0.2f));
            Works("Bridge_TurretLock", 0.34f).Fill(0.9f, 0.7f, 0.6f).Put(k, P(3.3f, -2.65f, -0.2f), P(0f, 0f, -20f));
            Kitbash.Join(k);
        }

        /// <summary>A command mast on the cruiser's own bridge, to one side, with a turning dish.</summary>
        void BuildMast()
        {
            Transform m = Joint(ship, "Mast", P(-0.9f, 4.2f, -14.8f));
            Works("Bridge_AntennaBase", 0.34f).Fill(0.9f, 1.4f, 1.2f).Pivot(0f, -1f, 0f).Put(m, P(0f, -0.1f, 0f));
            Works("Bridge_Truss", 0.36f).Fill(0.45f, 2.6f, 0.45f).Pivot(0f, -1f, 0f).Put(m, P(0f, 0.8f, 0f));
            Works("Bridge_Antenna", 0.4f).Fill(0.16f, 2.2f, 0.16f).Pivot(0f, -1f, 0f).Put(m, P(0.3f, 2.6f, 0f), P(0f, 0f, -6f));
            dish = Joint(m, "Dish", P(-0.1f, 2.7f, 0.3f));
            Works("Bridge_Dish", 0.42f).Fill(1.9f, 1.3f, 0.5f).Put(dish, P(0f, 0f, 0.3f));
            Works("Bridge_TurretNeck").Fill(0.4f, 0.5f, 0.5f).Put(dish);
            Kitbash.Join(dish);
            Kitbash.Join(m, dish);
            mast = Bones.Bend(m, P(1f, 0f, 0.5f), -20f, 20f, 1.4f, 0.16f);
        }

        /// <summary>A gun bay: a deep port, a shutter hinged on its outer edge, and a barrel that runs out when the bay is called.</summary>
        void BuildBay(int i)
        {
            float a = i * Tunnel.TwoPi / Bays;
            Bay b = bays[i] = new Bay();
            Transform t = Joint(ship, "Bay", On(a, BayAt, 1f), Outward(a)), frame = Joint(t, "Frame", Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(frame, "Cheek", Foundry.Hull("reckoner bay cheek", Rib(-0.2f, 0.15f, 1.12f, 0.04f), Rib(0.3f, 0.13f, 1.06f, 0.04f), Rib(0.4f, 0.07f, 0.9f, 0.03f)), plate, P(s * 0.34f, 0f, 0f));
                Bit(frame, "Lintel", Foundry.Hull("reckoner bay lintel", Rib(-0.2f, 0.8f, 0.17f, 0.04f), Rib(0.32f, 0.72f, 0.14f, 0.04f)), steel, P(0f, s * 0.5f, 0f));
            }
            Bit(frame, "Well", MeshKit.Box(P(0.62f, 0.92f, 0.04f)), dark, P(0f, 0f, 0.05f));
            Kitbash.Join(frame);
            b.Barrel = Joint(t, "Barrel", P(0f, -0.04f, 0f));
            Bit(b.Barrel, "Tube", Turned("bay gun", 10, -0.4f, 0f, -0.4f, 0.24f, 0.05f, 0.24f, 0.1f, 0.17f, 0.42f, 0.16f, 0.44f, 0.22f, 0.62f, 0.22f, 0.64f, 0.18f, 0.64f, 0.11f, 0.4f, 0.1f, 0.4f, 0f), steel);
            b.Muzzle = Joint(b.Barrel, "Muzzle", P(0f, 0f, 0.66f));
            // Along the bay and not across it: across, the lit ones join up into a curve like a grin.
            b.Lamp = Bit(t, "Bay lamp", MeshKit.Box(P(0.05f, 0.7f, 0.04f)), dark, P(0.34f, 0f, 0.42f)).GetComponent<MeshRenderer>();
            Transform d = Joint(t, "Shutter", P(0f, 0.43f, 0.36f));
            Bit(d, "Door", Foundry.Hull("reckoner shutter", Rib(-0.04f, 0.6f, 0.86f, 0.06f), Rib(0.04f, 0.6f, 0.86f, 0.06f), Rib(0.09f, 0.44f, 0.6f, 0.06f)), i % 3 == 0 ? plate : hull, P(0f, -0.43f, 0f));
            Bit(d, "Pin", Turned("shutter pin", 7, -0.32f, 0f, -0.32f, 0.06f, 0.32f, 0.06f, 0.32f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            Kitbash.Join(d);
            b.Shutter = Bones.Bend(d, Vector3.left, 0f, 112f, 2.6f, 0.38f);
        }

        /// <summary>A generator on an outrigger over the launching ring: a banded drum in a yoke, armour lapped over it, a guard gun at its foot,
        /// and a feed running in to the leaf it holds shut.</summary>
        void BuildGenerator(int i)
        {
            float a = GenAt[i];
            const float D = 1.05f;
            Generator g = gens[i] = new Generator();
            Transform t = Joint(ship, "Generator", On(a, 3.3f, 0.62f), Outward(a));
            Of("Bridge_TurretsArm", steel).Fill(0.75f, 0.55f, 1.5f).Put(t, P(0f, 0.2f, -0.05f), P(-90f, 0f, 0f));
            Works("Cylinderical_Joint", 0.34f).Fill(0.9f, 0.6f, 0.7f).Put(t);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(t, "End", Turned("drum end", 14, -0.1f, 0f, -0.1f, 0.6f, 0.16f, 0.66f, 0.34f, 0.6f, 0.42f, 0.36f, 0.42f, 0f), steel, P(s * 0.62f, D, 0f), P(0f, s * 90f, 0f));
                Bit(t, "Yoke", Foundry.Rod("reckoner yoke" + s, 6, 0.14f, 0.12f, P(s * 0.25f, 0.2f, -0.2f), P(s * 0.8f, 0.4f, -0.5f), P(s * 0.86f, D, -0.66f), P(s * 0.8f, 1.6f, -0.4f)), plate);
                Of("SpaceExcalibur_Armor_02", hull).Fill(0.24f, 1.2f, 1.1f).Mirror(s < 0).Put(t, P(s * 0.52f, D + 0.6f, 0.05f), P(0f, 0f, s * 62f));
                Works("VoidWhale_Parts_Pipe", 0.36f).Fill(0.12f, 1.2f, 0.12f).Put(t, P(s * 0.3f, 0.35f, 0.3f), P(0f, 0f, s * -14f));
            }
            Bit(t, "Shaft", Turned("drum shaft", 12, -0.6f, 0.3f, 0.6f, 0.3f), iron, P(0f, D, 0f), P(0f, 90f, 0f));
            Of("CraizanStar_Armor1", plate).Fill(1.6f, 0.3f, 1.2f).Put(t, P(0f, D + 0.76f, 0f));
            g.Seat = Joint(t, "Drum", P(0f, D, 0f));
            Transform mount = Joint(t, "Guard gun", P(0f, -0.05f, 0.42f)), barrel = Joint(mount, "Guns", P(0f, 0.14f, 0.05f));
            Works("Bridge_TurretBase", 0.34f).Fill(0.6f, 0.2f, 0.6f).Put(mount);
            Kitbash.Join(mount, barrel);
            Of("GalacticLeopard_Parts_Turret", plate).Fill(0.5f, 0.34f, 0.6f).Put(barrel);
            for (int k = -1; k <= 1; k += 2) Works("Bridge_TurretGattling", 0.34f).Fill(0.13f, 0.13f, 0.8f).Put(barrel, P(k * 0.13f, 0f, 0.55f));
            Kitbash.Join(barrel);
            g.Muzzle = Joint(barrel, "Muzzle", P(0f, 0f, 1f));
            Kitbash.Join(t, g.Seat, mount);
            g.Mount = Bones.Bend(t, Vector3.forward, -46f, 46f, 1.1f, 0.3f);
            g.Gun = Bones.Gun(mount, barrel, 80f, 65f, 65f, 220f);
            g.Part = WeakPoint("Generator " + (i + 1), a, 0.36f, 44, Arc, 0.65f, -0.6f, 1.2f);
            g.Part.T.localScale = Vector3.one * Grown;
            Ride(g.Part, g.Seat);
            // The windings show between the drum's bands.
            for (int k = 0; k < 4; k++) Lamp(g.Part.T, Turned("winding", 14, -0.09f, 0.44f, -0.06f, 0.56f, 0.06f, 0.56f, 0.09f, 0.44f), P((k - 1.5f) * 0.27f, 0f, 0f)).localRotation = Quaternion.Euler(0f, 90f, 0f);

            g.Feed = Bit(ship, "Feed", Foundry.Rod("reckoner feed" + i, 5, 0.05f, 0.05f, On(a, 3.2f, 1.2f), On(a, 2.75f, 1.32f), On(a, 1.62f, 1.36f), On(a, 1.4f, 1.14f)), Look.Glow(Violet, 1.8f)).GetComponent<MeshRenderer>();
            float at = i * Mathf.PI * 0.5f + 0.7f;
            Transform l = g.Leaf = Joint(ship, "Leaf", On(at, 0.9f, 1.76f), Outward(at));
            Bit(l, "Plate", Foundry.Sheet("reckoner leaf", 5, 4, (u, v) =>
            {
                float turn = Mathf.Lerp(-0.76f, 0.76f, u), r = Mathf.Lerp(0.06f, 0.94f, v);
                return P(Mathf.Sin(turn) * r, Mathf.Cos(turn) * r - 0.9f, 0.34f * (1f - r * r));
            }, (u, v) => 0.1f), i % 2 == 0 ? plate : hull);
            Bit(l, "Rib", Foundry.Rod("reckoner leaf rib", 6, 0.08f, 0.04f, P(0f, 0f, 0.1f), P(0f, -0.35f, 0.34f), P(0f, -0.8f, 0.46f)), steel);
            Bit(l, "Knuckle", Turned("leaf knuckle", 8, -0.3f, 0f, -0.3f, 0.1f, 0.3f, 0.1f, 0.3f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            Kitbash.Join(l);
        }

        /// <summary>The turntable round the hub, the arm on it with the siege cannon in its fist, and opposite a counterweight of shells.</summary>
        void BuildArm()
        {
            turntable = Joint(ship, "Turntable", P(0f, 0f, 1.36f));
            Transform t = Joint(turntable, "Race", Vector3.zero);
            Bit(t, "Ring", Turned("race", 28, -0.2f, 1.02f, -0.2f, 1.4f, -0.08f, 1.5f, 0.1f, 1.5f, 0.24f, 1.38f, 0.24f, 1.02f), steel);
            for (int k = 0; k < 14; k++) Bit(t, "Cog", MeshKit.Box(P(0.12f, 0.16f, 0.2f)), iron, Forge.Polar(k * Tunnel.TwoPi / 14f, 1.5f, 0f), P(0f, 0f, k * 360f / 14f));
            for (int s = -1; s <= 1; s += 2) Of("SpaceSphinx_Crank", plate).Fill(0.8f, 1.3f, 0.7f).Mirror(s < 0).Put(t, P(s * 1.25f, 0f, 0.3f));
            Kitbash.Join(t);

            counter = Joint(turntable, "Counterweight", P(-1.3f, 0f, 0.55f));
            Bit(counter, "Block", Foundry.Hull("reckoner counterweight", Rib(0f, 0.7f, 0.5f, 0.12f), Rib(0.9f, 1.5f, 0.9f, 0.2f), Rib(2f, 1.7f, 1f, 0.25f), Rib(2.3f, 1.3f, 0.7f, 0.2f)), hull, Vector3.zero, P(0f, -90f, 0f));
            for (int s = -1; s <= 1; s += 2) Works("SpaceExcalibur_Ammunition", 0.34f).Fill(0.7f, 0.6f, 0.9f).Put(counter, P(-1.5f, s * 0.55f, 0.5f), P(0f, -90f, 0f));
            Bit(counter, "Stripe", MeshKit.Box(P(0.2f, 1.2f, 0.05f)), hazard, P(-1.9f, 0f, 0.53f));
            Kitbash.Join(counter);

            Transform upper = Joint(turntable, "Boom", P(1.25f, 0f, 0.5f)), lower = Joint(upper, "Forearm", P(0f, 0f, 2.05f)), hand = Joint(lower, "Fist", P(0f, 0f, 2.05f));
            Of("Cylinderical_Joint", steel).Fill(1f, 1.2f, 1f).Put(upper);
            Of("VoidWhale_Parts_Arm", plate).Fill(0.95f, 1f, 2.3f).Put(upper, P(0f, 0f, 1f));
            Of("Cylinderical_Joint", steel).Fill(0.9f, 1f, 0.9f).Put(lower);
            Of("ProtonLegacy_Arm", hull).Fill(0.8f, 0.95f, 2.2f).Put(lower, P(0f, 0f, 1f));
            for (int s = -1; s <= 1; s += 2)
            {
                Of("SpaceExcalibur_Armor_02", hull).Fill(0.22f, 0.8f, 1.7f).Mirror(s < 0).Put(upper, P(s * 0.52f, 0.05f, 1f));
                Works("VoidWhale_Parts_Pipe", 0.36f).Fill(0.13f, 1.8f, 0.13f).Put(lower, P(s * 0.3f, -0.45f, 1f), P(90f, 0f, 0f));
            }
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            slew = Bones.Bend(turntable, Vector3.forward, -1e6f, 1e6f, 1.5f, 0.6f);
            arm = Bones.Arm(upper, lower, hand, 1f, 0.55f);
            arm.Elbow = Vector3.forward;
            for (int s = -1; s <= 1; s += 2) Piston(turntable, P(1.7f, s * 0.45f, 0.2f), lower, P(s * 0.34f, 0.5f, 0.15f), 2f, 0.12f);
            Piston(upper, P(0f, 0.62f, 0.7f), lower, P(0f, 0.55f, 1.2f), 1.5f, 0.12f);

            cradle = Joint(hand, "Gimbal", Vector3.zero);
            Transform mount = Joint(cradle, "Mount", Vector3.zero), barrel = Joint(mount, "Cannon", P(0f, 0f, 0.3f));
            Works("CraizanStar_TurretBase", 0.36f).Fill(1.5f, 1.4f, 1.2f).Put(mount, P(0f, 0f, -0.1f));
            Kitbash.Join(mount, barrel);
            Of("SpaceSphinx_Cannon", plate).Fill(1.4f, 1.3f, 2.3f).Put(barrel, P(0f, 0f, -0.1f));
            Of("Cylinderical_Thruster", hull).Fill(1.25f, 1.25f, 1.2f).Put(barrel, P(0f, 0f, 1.1f));
            Bit(barrel, "Tube", Turned("siege tube", 14, 1f, 0f, 1f, 0.5f, 2.3f, 0.46f, 2.4f, 0.38f, 3.9f, 0.34f, 3.95f, 0.52f, 4.5f, 0.52f, 4.56f, 0.4f, 4.62f, 0.4f, 4.68f, 0.54f, 5.1f, 0.54f, 5.18f, 0.46f, 5.18f, 0.28f, 4.3f, 0.25f, 4.3f, 0f), steel);
            for (int k = 0; k < 5; k++) Bit(barrel, "Band", Turned("siege band", 14, -0.08f, 0.36f, -0.05f, 0.5f, 0.05f, 0.5f, 0.08f, 0.36f), k % 2 == 0 ? plate : iron, P(0f, 0f, 2.55f + k * 0.28f));
            for (int k = 0; k < 3; k++)
            {
                // Recoil cylinders, three round the barrel, from the breech to the sleeve.
                Vector3 off = Quaternion.Euler(0f, 0f, 30f + k * 120f) * Vector3.up * 0.56f;
                Bit(barrel, "Recoil", Turned("recoil", 8, 0f, 0f, 0f, 0.13f, 1.5f, 0.13f, 1.5f, 0.07f, 2.6f, 0.07f, 2.6f, 0f), k == 0 ? iron : plate, off + Vector3.forward * 0.7f);
                Of("SpaceExcalibur_Armor_01", hull).Fill(0.18f, 0.7f, 1.8f).Put(barrel, off * 1.42f, P(0f, 0f, 120f + k * 120f));
            }
            Kitbash.Join(barrel);
            coil = Bit(barrel, "Charge", Turned("siege charge", 12, -0.2f, 0f, -0.2f, 0.24f, 0.1f, 0.2f, 0.16f, 0f), Look.Glow(Siege, 2.4f), P(0f, 0f, 4.7f));
            muzzle = Joint(barrel, "Muzzle", P(0f, 0f, 5.2f));
            cannon = Bones.Gun(mount, barrel, 80f, 75f, 75f, 190f);
        }

        /// <summary>A hydraulic ram from one place to another.</summary>
        void Piston(Transform on, Vector3 at, Transform to, Vector3 there, float length, float thick)
        {
            Transform barrel = Joint(on, "Ram", at), rod = Joint(to, "Rod", there);
            string key = $"{length} {thick}";
            Bit(barrel, "Barrel", Turned("ram " + key, 9, -thick, 0f, -thick, thick, length * 0.62f, thick, length * 0.66f, thick * 1.25f, length * 0.74f, thick * 1.25f, length * 0.74f, 0f), plate);
            Bit(rod, "Rod", Turned("rod " + key, 8, -thick, 0f, -thick, thick * 1.1f, thick, thick * 1.1f, thick, thick * 0.55f, length * 0.9f, thick * 0.55f, length * 0.9f, 0f), steel);
            Bones.Push(barrel, rod);
        }

        // ---------------------------------------------------------------- how it moves

        static bool Running(Standing s) => s != null && !s.Dead;

        protected override void Pose(float dt)
        {
            fling.Tick(dt);
            if (Form == 2) { PoseAstrolabe(dt); return; }
            Vector3 mark = PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 17f;
            bool counting = Running(count) && !dying, laying = Running(siege) && !dying;
            dish.localRotation = Quaternion.Euler(0f, FightTime * 48f, 0f);
            mast.Aim = Mathf.Sin(FightTime * 0.9f) * 1.5f;
            heartSeat.localRotation = Quaternion.Euler(Mathf.Sin(FightTime * 2.3f) * 9f, Mathf.Cos(FightTime * 2.3f) * 9f, 0f);

            PoseArm(dt, counting, laying);
            for (int i = 0; i < Bays; i++) PoseBay(i, dt, counting);

            float spin = dead ? 0f : dying ? 6f : fling.Draw > 0f || fling.Blow > 0f ? 420f : Halved ? 34f : 14f;
            ringSpeed = Mathf.MoveTowards(ringSpeed, spin, dt * (spin > ringSpeed ? 620f : 260f));
            ringAt = Mathf.Repeat(ringAt + ringSpeed * dt, 360f);
            ring.localRotation = Quaternion.Euler(0f, 0f, ringAt);
            ring.localPosition = P(0f, 0f, fling.Mix(-0.5f, -0.8f, -0.25f));

            for (int i = 0; i < Gens; i++)
            {
                Generator g = gens[i];
                if (!g.Mount.Limp) g.Mount.Aim = Mathf.Sin(FightTime * 1.3f - i * 1.1f) * 2f + fling.Mix(0f, 5f, -7f);
                if (!g.Gun.Limp) g.Gun.Track(mark);
            }
            if (dying) return;
            // The disc is hung out over the prow, so all of it leans after the arm, whose weight it carries.
            float a = armAt * Mathf.Deg2Rad;
            keel.Lean = P(Mathf.Sin(a) * -2.2f + fling.Mix(0f, 3f, -4f), Mathf.Cos(a) * -3f, Mathf.Cos(a) * 1.6f + (Halved ? 5f : 0f));
            keel.Shift = P(Mathf.Sin(FightTime * 0.29f) * 0.3f, 0f, fling.Mix(0f, 0.6f, -0.4f));
        }

        void PoseArm(float dt, bool counting, bool laying)
        {
            if (counting) armAt = count.Sweep * Mathf.Rad2Deg;
            else if (laying) armAt = siege.AngleNow * Mathf.Rad2Deg;
            else if (!dying && (stepIn -= dt) <= 0f && PlayerReady)
            {
                // Between attacks it follows you a bay at a time, and stops dead at each.
                stepIn = Halved ? 0.6f : 0.85f;
                float off = Mathf.DeltaAngle(armAt, G.Player.Angle * Mathf.Rad2Deg);
                if (Mathf.Abs(off) > 20f) armAt = Mathf.Round(armAt / 30f) * 30f + Mathf.Sign(off) * 30f;
            }
            slew.Aim += Mathf.Clamp(Mathf.DeltaAngle(slew.Aim, 180f - armAt), -SlewRate * dt, SlewRate * dt);
            float charge = laying ? siege.Charge : 0f;
            coil.localScale = Vector3.one * Mathf.Max(0.01f, charge);
            arm.Reach = P(Mathf.Lerp(4.05f, 4.4f, charge) + Mathf.Sin(FightTime * 0.8f) * 0.1f, Mathf.Sin(FightTime * 0.6f) * 0.12f, Mathf.Lerp(1.05f, 1.35f, charge));
            cradle.rotation = turntable.rotation;       // square to the turntable however the boom bends
            if (cannon.Limp) return;
            Vector3 along = Tunnel.Ring(armAt * Mathf.Deg2Rad);
            cannon.Track(laying ? siege.Target : along * 1.4f + Vector3.forward * 2f);
            if (!laying || !siege.Firing || fired) return;
            fired = true;
            cannon.Fire(0.9f);
            arm.Kick(P(-2.5f, 0f, -5f));
            keel.Kick(P(0f, 0f, 1.6f), P(-10f * along.normalized.y, 14f * along.normalized.x, 0f));
        }

        void PoseBay(int i, float dt, bool counting)
        {
            Bay b = bays[i];
            bool open = counting && b.Loaded, shut = counting && !b.Loaded;
            b.Shutter.Aim = b.Dark || shut ? 0f : open ? 106f : 14f + 9f * Mathf.Sin(FightTime * 1.5f - i * Tunnel.TwoPi / Bays);
            b.Run.Tick(open ? 0.34f : -0.12f, 3f, 0.55f, dt);
            b.Barrel.localPosition = P(0f, -0.04f, b.Run.At);
            b.Lamp.sharedMaterial = b.Dark || shut ? dark : Look.Glow(Amber, open ? 2.6f : 0.7f);
        }

        /// <summary>A bay goes off: its gun jumps back and the disc shudders under it.</summary>
        void OnBay(int i)
        {
            bays[i].Run.Speed -= 9f;
            keel.Kick(P(0f, 0f, 0.35f), Vector3.zero);
        }

        protected override void OnPartDestroyed(Part p)
        {
            Generator g = Array.Find(gens, x => x.Part == p);
            float side = Mathf.Cos(p.Angle), up = Mathf.Sin(p.Angle);
            g.Feed.enabled = false;
            g.Mount.Limp = g.Gun.Limp = true;
            g.Mount.Droop = side > 0f ? 24f : -24f;
            g.Mount.Kick(g.Mount.Droop * 7f);
            // With its power gone the leaf lets go, and is blown off the hub.
            Effects.I.Burst(g.Leaf.position, Violet, 1.2f, 12, false);
            Bones.Shed(g.Leaf, P(side * 4f, up * 4f + 2f, -3f));
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.4f);
            keel.Kick(P(0f, -1.2f, 1.4f), P(-16f, 0f, side * -26f));
            Bones.Jolt(1f);
            if (AnyPartAlive) return;
            CoreOpen = true;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.9f);
            Juice.I.Shake(0.5f);
        }

        /// <summary>Half gone: the counterweight tears off, and from now on the arm runs past every bay and swings back to it.</summary>
        protected override void OnHalved()
        {
            Effects.I.Burst(counter.position, Amber, 1.8f, 16, false);
            Bones.Shed(counter, P(Random.Range(-2f, 2f), -3f, -4f));
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.7f);
            slew.Damp = 0.3f;
            slew.Kick(220f);
            keel.Roll = 1.7f;
            Bones.Jolt(1.4f);
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>Nine bays run out and fire one after another as the arm calls them; the three between stay shut.</summary>
        IEnumerator Count(int from, int way, int quiet)
        {
            G.AddHazard(count = TwelveCount.Create(G.HazardRoot, Array.ConvertAll(bays, b => b.Muzzle), from, way, quiet, Halved ? 0.14f : 0.17f, Halved ? 1.2f : 1.4f, Amber, OnBay));
            for (int i = 0; i < Bays; i++) bays[i].Loaded = count.Loaded(i);
            yield return Until(count);
        }

        /// <summary>The ring runs up to speed and throws a spinning door off its carriages.</summary>
        IEnumerator Door()
        {
            fling.Go();
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.5f);
            yield return Wait(0.87f);
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.6f);
            Juice.I.Shake(0.25f);
            keel.Kick(P(0f, 0f, 1.4f), Vector3.zero);
            G.AddHazard(BarGate.Door(G.HazardRoot, CoreOpen ? 3 : 2, 11f, Random.value < 0.5f ? 0.9f : -0.9f, Amber).From(Z - 2f));
            yield return Wait(1.7f);
        }

        /// <summary>The siege cannon, laid where you are; with a rate it starts well to one side of you and sweeps across.</summary>
        IEnumerator Lay(float rate)
        {
            Warn();
            float at = PlayerReady ? G.Player.Angle : 0f;
            fired = false;
            G.AddHazard(siege = rate == 0f ? SiegeBeam.Create(G.HazardRoot, muzzle, at, 0f, 1.25f, 0.45f, Siege) : SiegeBeam.Create(G.HazardRoot, muzzle, at - 2.2f * Mathf.Sign(rate), rate, 1.2f, 3f, Siege));
            yield return Until(siege);
        }

        protected override IEnumerator Round()
        {
            yield return Count(Random.Range(0, Bays), Random.value < 0.5f ? 1 : -1, Random.Range(3, 9));
            yield return Wait(0.7f);
            yield return Door();
            Part p = RandomLivePart();
            if (p != null)
            {
                Generator g = Array.Find(gens, x => x.Part == p);
                yield return AimedBurst(() => { g.Gun.Fire(0.2f); return g.Muzzle.position; }, 4, 0.16f, 19f, () => !p.Alive);
                yield return Wait(0.5f);
                yield return Lay(0f);
            }
            else yield return Lay((Random.value < 0.5f ? 1f : -1f) * (Halved ? 1.3f : 1.15f));
            yield return Wait(0.8f);
        }

        /// <summary>It counts right round, and straight back again with other bays silent.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.7f);
            Juice.I.Shake(0.4f);
            int from = Random.Range(0, Bays);
            yield return Count(from, 1, 3);
            yield return Wait(0.3f);
            yield return Count(from, -1, 3);
            yield return Wait(0.6f);
        }

        /// <summary>The arm drives on for the next bay and can't make it; the bays go dark one after another; then it swings back one bay, stops, and it is quiet.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            if (Running(count)) count.Remove();
            if (Running(siege)) siege.Remove();
            if (Form == 2) { yield return DieAstrolabe(); yield break; }
            slew.Damp = 0.5f;
            float stop = armAt = Mathf.Round(armAt / 30f) * 30f;
            for (int k = 0; k < 3; k++)
            {
                armAt = stop + 17f;
                AudioHub.I.Play(Sfx.Hit, 0.6f, 0.45f);
                yield return Wait(0.16f);
                armAt = stop;
                Effects.I.Sparks(turntable.position, Amber, 6);
                yield return Wait(0.2f);
            }
            keel.Limp = true;
            int first = Mathf.RoundToInt(stop / 30f);
            for (int k = 0; k < Bays; k++)
            {
                Bay b = bays[((first + k) % Bays + Bays) % Bays];
                b.Dark = true;
                b.Shutter.Kick(-300f);
                float sag = (k + 1f) / Bays;
                keel.Shift = P(0f, -1.1f * sag, 0f);
                keel.Lean = P(10f * sag, 0f, 7f * sag);
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.9f - k * 0.045f);
                if (k % 4 == 1) { Effects.I.Burst(gens[k / 4].Seat.position, Amber, 1.4f, 10, false); Bones.Jolt(0.4f); }
                yield return Wait(0.12f);
            }
            cannon.Limp = true;
            armAt = stop - 30f;
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.35f);
            yield return Wait(0.55f);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.4f);
            Juice.I.Shake(0.4f);
            keel.Kick(P(0f, -1f, 0f), P(0f, 0f, 14f));
            dead = true;
            yield return Wait(1.3f);
            Blast(5.5f);
        }
    }

    /// <summary>
    /// The Reckoner's count (RSG-T242): twelve bays round the ring, called one after another, each firing one slug straight down its own line.
    /// Three neighbours stay shut, and their side is safe from first to last. It is fire, so a roll goes through.
    /// </summary>
    public sealed class TwelveCount : Standing
    {
        public const int Bays = 12;
        const int Silent = 3;
        const float Half = 0.15f, Burn = 0.2f, Fly = 0.16f, Near = 0.55f, Step = Tunnel.TwoPi / Bays;
        readonly Transform[] slugs = new Transform[Bays], rays = new Transform[Bays];
        Transform[] muzzles;
        Action<int> fire;
        Material faint, bright;
        Color color;
        float gap;
        int first, way, quiet, gone;

        /// <summary>first is the bay it begins with, way 1 or -1 round, quiet how many it calls before the three it leaves out.</summary>
        public static TwelveCount Create(Transform parent, Transform[] muzzles, int first, int way, int quiet, float gap, float warn, Color color, Action<int> fire)
        {
            TwelveCount c = New<TwelveCount>(parent, "Twelve Count", warn, (Bays - 1) * gap + Burn, false);
            c.muzzles = muzzles; c.first = first; c.way = way; c.quiet = quiet; c.gap = gap; c.color = color; c.fire = fire;
            c.faint = Look.Glow(color * 0.4f, 0.5f); c.bright = Look.Glow(color, 1.3f);
            Mesh ray = Foundry.Lathe("reckoner ray", 6, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            Mesh slug = Foundry.Lathe("reckoner slug", 10, new Vector2(-1f, 0f), new Vector2(-0.6f, 0.3f), new Vector2(0.4f, 0.8f), new Vector2(0.8f, 0.6f), new Vector2(1f, 0f));
            for (int k = 0; k < Bays; k++)
            {
                if (c.IsQuiet(k)) continue;
                c.rays[k] = MeshKit.Child(c.transform, "Ray", ray, c.faint, Vector3.zero, Vector3.zero).transform;
                c.slugs[k] = MeshKit.Child(c.transform, "Slug", slug, Look.Glow(color, 2.6f), Vector3.zero, Vector3.zero).transform;
            }
            c.Draw(0f);
            return c;
        }

        bool IsQuiet(int k) => k >= quiet && k < quiet + Silent;
        int BayOf(int k) => ((first + way * k) % Bays + Bays) % Bays;
        float AngleOf(int k) => (first + way * k) * Step;
        float Lands(int k) => WarnTime + k * gap;

        /// <summary>Whether this bay is one of the nine that fire.</summary>
        public bool Loaded(int bay) { for (int k = 0; k < Bays; k++) if (BayOf(k) == bay) return !IsQuiet(k); return false; }
        /// <summary>The way the arm points as it calls them: at each bay as it goes off.</summary>
        public float Sweep => (first + way * Mathf.Clamp((Age - WarnTime + Fly) / gap, 0f, Bays - 1f)) * Step;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (r < 0.8f || r > 1.2f) return false;
            int last = Mathf.Min(Bays - 1, Mathf.FloorToInt((at - WarnTime) / gap));
            for (int k = Mathf.Max(0, last - 2); k <= last; k++)
                if (!IsQuiet(k) && at < Lands(k) + Burn && Mathf.Abs(Tunnel.Delta(AngleOf(k), a)) < Half + wide) return true;
            return false;
        }

        public override float LaneAt(float angle) => Age >= LiveTo ? float.NaN : Tunnel.Wrap(AngleOf(quiet + 1));

        protected override void Draw(float dt)
        {
            for (int k = 0; k < Bays; k++)
            {
                if (rays[k] == null) continue;
                Transform from = muzzles[BayOf(k)];
                float t = Age - Lands(k);
                bool ray = from != null && t < -Fly, slug = from != null && t >= -Fly && t < Burn;
                rays[k].gameObject.SetActive(ray);
                slugs[k].gameObject.SetActive(slug);
                if (from == null) continue;
                Vector3 a = from.position, b = Tunnel.Ring(AngleOf(k)), d = b - a;
                if (ray)
                {
                    // Hardly there until its own bay is about to go.
                    bool soon = t > -Near;
                    float w = soon ? 0.035f : 0.016f;
                    rays[k].GetComponent<MeshRenderer>().sharedMaterial = soon && Mathf.Repeat(Age * 11f, 1f) < 0.6f ? bright : faint;
                    rays[k].SetPositionAndRotation(a, Quaternion.LookRotation(d));
                    rays[k].localScale = new Vector3(w, w, d.magnitude);
                }
                if (!slug) continue;
                if (gone <= k)
                {
                    gone = k + 1;
                    fire(BayOf(k));
                    Effects.I.Burst(a, color, 0.7f, 5, false);
                    AudioHub.I.Play(Sfx.Boom, 0.5f, 0.7f + k * 0.04f);
                }
                // It is level with the ring while it can kill, and shrinks away as it flies on past.
                float u = Mathf.Clamp01((t + Fly) / Fly), past = Mathf.Clamp01(t / Burn), wide = Mathf.Lerp(0.35f, Half * Tunnel.RingRadius, u) * (1f - 0.5f * past * past);
                slugs[k].SetPositionAndRotation(a + d * (u + past * 0.12f), Quaternion.LookRotation(d));
                slugs[k].localScale = new Vector3(wide, wide, wide * 1.9f);
                if (t >= 0f && t - dt < 0f) Effects.I.Sparks(b, color, 5);
            }
        }
    }

    /// <summary>The Reckoner's siege cannon (RSG-T242): one heavy beam from the gun in its arm to the ring, still or sweeping. Light: a roll goes through.</summary>
    public sealed class SiegeBeam : Standing
    {
        const float Half = 0.14f;
        Transform muzzle, beam;
        readonly Transform[] pulses = new Transform[4];
        float from, rate;
        Color color;

        public static SiegeBeam Create(Transform parent, Transform muzzle, float from, float rate, float warn, float hold, Color color)
        {
            SiegeBeam s = New<SiegeBeam>(parent, "Siege Beam", warn, hold, false);
            s.muzzle = muzzle; s.from = from; s.rate = rate; s.color = color;
            Mesh tube = Foundry.Lathe("siege beam", 12, new Vector2(0f, 0f), new Vector2(0f, 0.4f), new Vector2(0.06f, 0.7f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            Mesh pulse = Foundry.Lathe("siege pulse", 12, new Vector2(-0.5f, 0.7f), new Vector2(0f, 1f), new Vector2(0.5f, 0.7f));
            s.beam = MeshKit.Child(s.transform, "Beam", tube, Look.Glow(color, 2.2f), Vector3.zero, Vector3.zero).transform;
            for (int k = 0; k < s.pulses.Length; k++) s.pulses[k] = MeshKit.Child(s.transform, "Pulse", pulse, Look.Glow(new Color(1f, 0.75f, 0.4f), 2.4f), Vector3.zero, Vector3.zero).transform;
            s.Draw(0f);
            return s;
        }

        float AngleAt(float at) => from + rate * Mathf.Clamp(at - WarnTime, 0f, Hold);
        public float AngleNow => AngleAt(Age);
        public Vector3 Target => Tunnel.Ring(AngleNow);
        public bool Firing => Live;
        /// <summary>0 to 1 as it gathers, 1 while it fires, and away again.</summary>
        public float Charge => Age < WarnTime ? Warned01 : 1f - Left01;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            return r > 0.8f && r < 1.2f && Mathf.Abs(Tunnel.Delta(AngleAt(at), a)) < Half + wide;
        }

        /// <summary>Behind it, while it sweeps.</summary>
        public override float LaneAt(float angle) => rate == 0f || Age >= LiveTo ? float.NaN : Tunnel.Wrap(AngleNow - Mathf.Sign(rate));

        protected override void Draw(float dt)
        {
            bool show = muzzle != null;
            beam.gameObject.SetActive(show);
            foreach (Transform p in pulses) p.gameObject.SetActive(show && Live);
            if (!show) return;
            Vector3 a = muzzle.position, d = Target - a;
            float full = Half * Tunnel.RingRadius, w = Live ? full * (0.94f + 0.06f * Mathf.Sin(Age * 43f)) : Age < WarnTime ? (Blink ? 0.05f : 0.02f) : full * (1f - Left01);
            beam.SetPositionAndRotation(a, Quaternion.LookRotation(d));
            beam.localScale = new Vector3(w, w, d.magnitude * 1.2f);
            if (!Live) return;
            for (int k = 0; k < pulses.Length; k++)
            {
                float u = Mathf.Repeat(Age * 1.9f + k / (float)pulses.Length, 1f), r = w * Mathf.Lerp(0.8f, 1.08f, u);
                pulses[k].SetPositionAndRotation(a + d * u, beam.rotation);
                pulses[k].localScale = new Vector3(r, r, 0.3f);
            }
            if (Random.value < dt * 40f) Effects.I.Sparks(Target, color, 2);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f); Juice.I.Shake(0.45f); }
    }
}
