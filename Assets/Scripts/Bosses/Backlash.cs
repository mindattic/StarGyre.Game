using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 94, ELEVEN YEARS OF CALLS: a double-ended signal warship (RSG-T203). Two of the same stock hull are sunk stern to stern in one
    /// armoured waist; on either side of the waist a drum turret carries a long gun on a two-boned boom. It plays an attack from the near
    /// boom, a beam swept round the ring or a run of shells. It stops, and the red command cell rises out of the waist. Then it swings end
    /// for end and plays the same attack back, last to first, from the other side. A third gone, its waist armour blows off and both booms
    /// play back at once; two thirds gone it can't tell its ends apart: it lies square across the lane and plays both ways together.
    /// </summary>
    public sealed class Backlash : KitBoss
    {
        static readonly Color Key = new Color(1f, 0.05f, 0.08f), Signal = new Color(0.1f, 0.9f, 0.75f), Red = new Color(1f, 0.2f, 0.06f);
        const float Long = 9.4f, Upper = 3f, Fore = 2.8f, Yaw = 27f;

        /// <summary>One end of the ship: a whole hull, bow outward, hung on the keel so that it can whip a little when the ship swings.</summary>
        sealed class End { public float Side; public Transform T; public Skeleton.Hinge Whip, Sag; public Skeleton.Hinge[] Leaves; public Transform[] Jets; public MeshRenderer[] Lights; public Transform Dish; }

        /// <summary>One boom: its drum on the flank of the waist, two bones, and a long gun on the end.</summary>
        sealed class Boom { public float Face; public Transform Drum, Muzzle; public Skeleton.Limb Arm; public Skeleton.Turret Gun; public MeshRenderer Coil; public float Look; public bool Aimed; public Vector3 Mark; }

        readonly End[] ends = new End[2];
        readonly Boom[] booms = new Boom[2];
        readonly Skeleton.Hinge[] doors = new Skeleton.Hinge[2];
        readonly List<Transform> armour = new List<Transform>(), lateArmour = new List<Transform>();
        Transform ship, beam, trunk, cell, backlight;
        Skeleton.Float keel;
        Skeleton.Hinge swing;
        Skeleton.Spring rise;
        Timed stop;
        Material shell, steel, bone, dark, teal, ember, off;
        int phase = 1, turns;
        float square, flicker, yaw = -Yaw, wasYaw = -Yaw;
        bool sweeps, tearing;

        /// <summary>The booms reach through one another's side of the ship; which of them is toward you.</summary>
        int Near => turns % 2 == 0 ? 0 : 1;

        protected override float Uptime => 0.19f;
        protected override float Grade => 0.2f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        // The keel lies along Beam's x, one bow at each end; the deck is +y and leans toward you, so what rises out of it is seen.

        protected override void Build()
        {
            Body.Radius = 3.8f;
            shell = Skins.Of(Surface.Plate, new Color(0.15f, 0.17f, 0.2f), 2.2f, 0.04f);
            steel = Skins.Of(Surface.Plate, new Color(0.28f, 0.295f, 0.33f), 0.9f, 0.03f);
            bone = Skins.Of(Surface.Plate, new Color(0.36f, 0.34f, 0.32f), 1.7f, 0.04f);
            dark = Look.Lit(new Color(0.014f, 0.018f, 0.022f));
            teal = Look.Glow(Signal, 1.6f); ember = Look.Glow(Red, 1.8f); off = Look.Lit(new Color(0.04f, 0.04f, 0.045f));
            backlight = Around.Backlight(Hull, new Color(0.15f, 0.75f, 0.7f), 0.32f, R * 3.4f);
            ship = NewNode("Ship");
            beam = Joint(ship, "Beam", Vector3.zero);
            keel = Bones.Hang(ship, 0.5f, 0.5f);
            keel.Breath = 0.2f; keel.Roll = 0.9f;
            swing = Bones.Bend(beam, Vector3.up, -4000f, 4000f, 0.9f, 0.62f);
            swing.Snap(-Yaw);
            for (int i = 0; i < 2; i++) BuildEnd(i);
            BuildWaist();
            BuildCell();
            for (int i = 0; i < 2; i++) BuildBoom(i);
            // Cold light over the deck, a warmer one low on the near flank, and one behind it to draw its outline.
            Rim.Light(ship, new Color(0.6f, 0.95f, 1f), P(3f, 7f, -6f), 1.5f);
            Rim.Light(ship, new Color(1f, 0.8f, 0.62f), P(-7f, 1f, -7f), 0.75f);
            Rim.Light(ship, new Color(0.3f, 0.95f, 0.9f), P(-2f, 6f, 7f), 1.8f);
        }

        void BuildEnd(int i)
        {
            float s = i * 2 - 1;        // the first bow is on the left
            End e = ends[i] = new End { Side = s };
            Transform t = e.T = Joint(beam, "End", P(s * 0.7f, 0f, 0f), P(0f, s * 90f, 0f)), body = Joint(t, "Body", Vector3.zero);
            // From here on the bow is +z.
            if (Kitbash.Real && Fleet.Make(body, "GalacticLeopard", 1, Livery.Grey, Long, 1.4f) is Transform hull)
            {
                // These hulls come into the game bow to -z, whatever the pack's drawings say.
                hull.localRotation = Quaternion.Euler(0f, 180f, 0f);
                hull.localPosition = P(0f, 0f, Long * 0.5f - 0.5f);
                Brighten(hull, new Color(4.5f, 4.9f, 5.3f), 1.5f);
            }
            else BuildSpareHull(body);

            Transform k = Joint(body, "Fittings", Vector3.zero);
            // A signal ship: masts and aerials down its back, a dish aft of the bridge, armour lapped along the nose.
            for (int n = 0; n < 3; n++)
            {
                float z = 3.1f + n * 0.45f, tall = 1.5f - n * 0.28f;
                Works("Storage_AntennaShort", 0.4f).Fill(0.2f, tall, 0.2f).Put(k, P(n % 2 == 0 ? 0.3f : -0.3f, 0.75f + tall * 0.5f, z), P(-8f, 0f, 0f));
            }
            for (int h = -1; h <= 1; h += 2)
            {
                Of("SpaceExcalibur_Armor_01", bone).Fill(0.28f, 0.85f, 3.2f).Mirror(h < 0).Put(k, P(h * 0.95f, -0.2f, 5.4f), P(0f, h * -7f, 0f));
                Bit(k, "Aerial", Foundry.Rod("back aerial" + h, 6, 0.06f, 0.02f, P(h * 1.5f, 0.1f, 4.2f), P(h * 1.9f, 0.3f, 5.6f), P(h * 1.95f, 0.35f, 7.4f)), steel);
                Works("VoidWhale_Parts_Box", 0.36f).Fill(0.5f, 0.5f, 1.4f).Put(k, P(h * 1.45f, -0.35f, 3.9f));
                Bit(k, "Jet", Turned("back jet", 10, -0.1f, 0f, -0.1f, 0.24f, 0.34f, 0.3f, 0.36f, 0.24f, 0.05f, 0.14f, 0f, 0f), steel, P(h * 0.58f, -0.15f, 6.6f), P(0f, h * 90f, 0f));
            }
            Kitbash.Join(k);
            e.Jets = new Transform[2];
            for (int h = 0; h < 2; h++) e.Jets[h] = Exhaust.Make(body, 0.26f, 2.4f, new Color(0.45f, 0.85f, 1f), P((h * 2 - 1) * 0.94f, -0.15f, 6.6f), Quaternion.Euler(0f, h == 0 ? 90f : -90f, 0f));

            e.Dish = Joint(body, "Dish", P(0f, 1.4f, 2.3f));
            Works("Bridge_TurretNeck", 0.36f).Fill(0.4f, 0.5f, 0.4f).Put(e.Dish);
            Works("VoidWhale_Parts_Dish", 0.42f).Fill(1.3f, 1.3f, 0.35f).Put(e.Dish, P(0f, 0.6f, 0.2f), P(-20f, 0f, 0f));
            Kitbash.Join(e.Dish);

            // Running lights that say which way time is going: teal at the end that plays, red at the end that plays back.
            e.Lights = new MeshRenderer[3];
            for (int n = 0; n < 2; n++) e.Lights[n] = Bit(body, "Running light", Foundry.Rod("back light" + n, 5, 0.055f, 0.035f, P((n * 2 - 1) * 1.02f, 0.28f, 4.2f), P((n * 2 - 1) * 0.72f, 0.24f, 5.9f), P((n * 2 - 1) * 0.36f, 0.16f, 7.6f)), teal).GetComponent<MeshRenderer>();
            e.Lights[2] = Bit(body, "Bow light", Foundry.Hull("back bow light", Rib(-0.1f, 0.3f, 0.08f, 0.02f), Rib(0.1f, 0.24f, 0.08f, 0.02f)), teal, P(0f, 0.38f, 8.05f)).GetComponent<MeshRenderer>();

            // Two armoured leaves over the bow, that spread when this end takes the lead.
            e.Leaves = new Skeleton.Hinge[2];
            for (int h = 0; h < 2; h++)
            {
                float v = h * 2 - 1;
                Transform leaf = Joint(body, "Bow Leaf", P(0f, v > 0f ? 0.62f : -1.15f, 5.9f));
                Of("GalacticLeopard_Parts_Fender", shell).Fill(1.15f, 0.42f, 2.3f).Put(leaf, P(0f, v * 0.12f, 1.1f), P(0f, 0f, v < 0f ? 180f : 0f));
                Bit(leaf, "Edge", Foundry.Rod("back leaf edge" + h, 6, 0.09f, 0.03f, P(0f, v * 0.3f, 0.1f), P(0f, v * 0.36f, 1.2f), P(0f, v * 0.12f, 2.35f)), bone);
                Knuckle(leaf, 0.62f, 0.2f, steel);
                Kitbash.Join(leaf);
                e.Leaves[h] = Bones.Bend(leaf, P(-v, 0f, 0f), -4f, 34f, 1.8f, 0.55f);
            }
            e.Whip = Bones.Bend(t, Vector3.up, -16f, 16f, 1.1f, 0.42f);
            e.Sag = Bones.Bend(body, Vector3.right, -14f, 14f, 0.9f, 0.5f);
        }

        /// <summary>The same lines for a machine without the fleet.</summary>
        void BuildSpareHull(Transform on)
        {
            Transform h = Joint(on, "Hull", Vector3.zero);
            Bit(h, "Forepart", Foundry.Hull("back forepart", Rib(0f, 2.2f, 1.6f, 0.4f), Rib(3f, 2.6f, 1.9f, 0.5f), Rib(5f, 2.2f, 1.6f, 0.5f), Rib(7f, 1.2f, 1.1f, 0.35f, -0.1f), Rib(8.8f, 0.5f, 0.7f, 0.15f, -0.1f)), shell);
            Of("GalacticLeopard_Parts_ControlRoom", steel).Fill(1.7f, 0.8f, 1.2f).Put(h, P(0f, 1.1f, 4.4f));
            for (int s = -1; s <= 1; s += 2) Of("GalacticLeopard_Main_Storage", shell).Fill(1.1f, 1.3f, 3.4f).Put(h, P(s * 1.6f, -0.3f, 2f));
            Kitbash.Join(h);
        }

        /// <summary>The waist: two armoured collars round the sterns, a trunk between them, and the plates it will lose.</summary>
        void BuildWaist()
        {
            for (int i = 0; i < 2; i++)
            {
                // Each collar belongs to its own end, so that the ship can part between them.
                Transform c = Joint(ends[i].T, "Collar", Vector3.zero);
                Of("VoidWhale_Main_Link", shell).Fill(5f, 3.3f, 1.9f).Put(c, P(0f, -0.15f, 1f));
                Bit(c, "Rim", Foundry.Hull("back collar rim", Rib(-0.12f, 4.5f, 2.9f, 0.9f), Rib(0.12f, 4.7f, 3.1f, 0.95f)), steel, P(0f, -0.15f, 0.12f));
                Works("VoidWhale_Main_End", 0.3f).Fill(4.4f, 2.8f, 1.5f).Put(c, P(0f, -0.15f, 2.3f));
                for (int h = -1; h <= 1; h += 2)
                {
                    Works("GalacticLeopard_Parts_Silo", 0.34f).Fill(0.8f, 0.5f, 1.7f).Put(c, P(h * 1.5f, 1.55f, 1f));
                    Bit(c, "Main", Turned("back main bell", 14, 0f, 0.3f, -0.3f, 0.5f, -0.75f, 0.62f, -0.78f, 0.54f, -0.35f, 0.36f, -0.2f, 0f), steel, P(h * 1.1f, -1.9f, 1.2f), P(-62f, 0f, 0f));
                    Exhaust.Make(ends[i].T, 0.46f, 2.6f, new Color(0.3f, 0.75f, 1f), P(h * 1.1f, -2.5f, 0.9f), Quaternion.Euler(-62f, 0f, 0f));
                }
                Kitbash.Join(c);
                for (int h = -1; h <= 1; h += 2)
                {
                    Transform p = Joint(ends[i].T, "Waist Plate", P(h * 2.62f, 0.35f, 1.5f), P(0f, 0f, h * -8f));
                    Of("SpaceExcalibur_Armor_02", bone).Fill(0.4f, 1.9f, 2.6f).Mirror(h < 0).Put(p);
                    armour.Add(p);
                    Transform q = Joint(ends[i].T, "Deck Plate", P(h * 0.95f, 1.75f, 1.6f), P(0f, 0f, h * -10f));
                    Of("VoidWhale_Main_Ridge", shell).Fill(1.3f, 0.5f, 2.2f).Put(q);
                    lateArmour.Add(q);
                }
            }
            // The trunk that joins them, ringed, with hot ribs under the plates.
            trunk = Joint(beam, "Trunk", Vector3.zero);
            Bit(trunk, "Keel", Turned("back keel", 14, -1.1f, 1.05f, -0.6f, 1.05f, -0.5f, 1.25f, 0.5f, 1.25f, 0.6f, 1.05f, 1.1f, 1.05f), steel, P(0f, -0.2f, 0f), P(0f, 90f, 0f));
            for (int k = -2; k <= 2; k++) Bit(trunk, "Hot rib", Turned("back hot rib", 14, -0.05f, 1.2f, -0.04f, 1.3f, 0.04f, 1.3f, 0.05f, 1.2f), Look.Glow(Red, 0.9f), P(k * 0.22f, -0.2f, 0f), P(0f, 90f, 0f));
            Kitbash.Join(trunk);
        }

        /// <summary>The weak point's housing: a deep well in the waist's deck with two doors, and the command cell on a lift inside it.</summary>
        void BuildCell()
        {
            Transform w = Joint(beam, "Cell Well", P(0f, 1.05f, 0f));
            Bit(w, "Wall", Turned("back well", 8, -0.8f, 0.95f, 0.3f, 1.06f, 0.42f, 1.18f, 0.6f, 1.14f, 0.6f, 0.94f, 0.3f, 0.86f, -0.6f, 0.82f, -0.6f, 0f), shell, Vector3.zero, P(-90f, 0f, 0f));
            for (int k = 0; k < 4; k++) Of("StriderOx_Cover", bone).Fill(0.3f, 0.26f, 0.7f).Put(w, P(Mathf.Cos(k * Mathf.PI * 0.5f + 0.785f) * 1.16f, 0.4f, Mathf.Sin(k * Mathf.PI * 0.5f + 0.785f) * 1.16f), P(-90f, 45f - k * 90f, 0f));
            Kitbash.Join(w);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                Transform d = Joint(w, "Door", P(s * 0.96f, 0.64f, 0f));
                Bit(d, "Plate", Foundry.Hull("back door", Rib(-0.86f, 0.72f, 0.12f, 0.03f), Rib(-0.4f, 0.94f, 0.14f, 0.03f), Rib(0.4f, 0.94f, 0.14f, 0.03f), Rib(0.86f, 0.72f, 0.12f, 0.03f)), shell, P(-s * 0.47f, 0f, 0f));
                for (int k = -1; k <= 1; k++) Of("StriderOx_Cover", steel).Fill(0.18f, 0.1f, 0.74f).Put(d, P(-s * 0.47f, 0.1f, k * 0.45f), P(0f, 90f, 0f));
                Bit(d, "Pin", Turned("back door pin", 8, -0.8f, 0f, -0.8f, 0.09f, 0.8f, 0.09f, 0.8f, 0f), steel);
                Kitbash.Join(d);
                doors[i] = Bones.Bend(d, P(0f, 0f, -s), -2f, 118f, 2.6f, 0.5f);
            }
            // The cell: a caged red block of command cards in a lifting frame, not a bare light.
            cell = Joint(beam, "Command Cell", P(0f, 0.7f, 0f));
            Bit(cell, "Lift", Turned("back lift", 10, -1.3f, 0.2f, -0.5f, 0.2f, -0.46f, 0.6f, -0.34f, 0.66f, -0.3f, 0f), steel, Vector3.zero, P(-90f, 0f, 0f));
            Bit(cell, "Cap", Foundry.Hull("back cell cap", Rib(-0.42f, 0.7f, 0.1f, 0.03f), Rib(-0.3f, 0.98f, 0.16f, 0.05f), Rib(0.3f, 0.98f, 0.16f, 0.05f), Rib(0.42f, 0.7f, 0.1f, 0.03f)), bone, P(0f, 0.68f, 0f));
            for (int k = 0; k < 4; k++)
            {
                float x = k % 2 == 0 ? -0.46f : 0.46f, z = k < 2 ? -0.36f : 0.36f;
                Bit(cell, "Post", Foundry.Rod("back cell post" + k, 6, 0.065f, 0.065f, P(x, -0.36f, z), P(x * 1.08f, 0.15f, z * 1.08f), P(x, 0.62f, z)), steel);
            }
            Kitbash.Join(cell);
            Transform b = NewNode("Command cell");
            Mesh card = Foundry.Hull("back card", Rib(-0.3f, 0.12f, 0.72f, 0.03f), Rib(0.3f, 0.12f, 0.72f, 0.03f));
            for (int k = 0; k < 4; k++) Lamp(b, card, P((k - 1.5f) * 0.21f, 0.13f, 0f));
            for (int k = 0; k < 3; k++) Bit(b, "Spacer", MeshKit.Box(P(0.05f, 0.62f, 0.5f)), dark, P((k - 1) * 0.21f, 0.13f, 0f));
            Core = new Part { Name = "Command cell", T = b, Hp = 100, Max = 100, Color = Key, Size = 2.2f };
            Ride(Core, cell);
            Guard(stop = new Timed(2.8f), Core);
        }

        /// <summary>A boom: a drum turret lying on the flank, an upper arm and a forearm in stock plating, and a long gun on a yoke.</summary>
        void BuildBoom(int i)
        {
            float f = i * 2 - 1;        // the first is on the side toward you
            Boom b = booms[i] = new Boom { Face = f };
            b.Drum = Joint(beam, "Drum", P(0f, -0.35f, f * 2.35f), P(0f, i == 0 ? 180f : 0f, 0f));
            Works("Cylinderical_CoreShort", 0.34f).Fill(2.9f, 2.9f, 0.95f).Put(b.Drum, P(0f, 0f, 0.3f));
            Bit(b.Drum, "Race", Turned("back race", 20, -0.5f, 1.35f, -0.3f, 1.62f, 0f, 1.62f, 0.1f, 1.4f), shell);
            for (int k = 0; k < 6; k++) Of("StriderOx_Cover", bone).Fill(0.34f, 0.2f, 0.6f).Put(b.Drum, Forge.Polar(k * Mathf.PI / 3f, 1.18f, 0.8f), P(-90f, 0f, 0f));
            for (int h = -1; h <= 1; h += 2) Bit(b.Drum, "Ear", Foundry.Hull("back ear", Rib(0f, 0.34f, 1.1f, 0.1f), Rib(1f, 0.26f, 0.7f, 0.1f)), shell, P(h * 0.66f, 0f, 0.6f));
            Kitbash.Join(b.Drum);

            Transform upper = Joint(beam, "Boom", P(0f, -0.35f, f * 3.65f)), lower = Joint(upper, "Forearm", P(0f, 0f, Upper)), hand = Joint(lower, "Wrist", P(0f, 0f, Fore));
            Knuckle(upper, 0.62f, 0.52f, steel);
            Of("VoidWhale_Parts_Arm", shell).Fill(0.9f, 1.15f, Upper + 0.3f).Put(upper, P(0f, 0f, Upper * 0.5f));
            Of("SpaceExcalibur_Thruster_Place", bone).Fill(0.6f, 0.4f, 1.9f).Put(upper, P(0f, 0.62f, Upper * 0.5f));
            Kitbash.Join(upper, lower);
            Knuckle(lower, 0.6f, 0.46f, steel);
            Of("StriderOx_Arm", shell).Fill(0.62f, 0.9f, Fore + 0.2f).Put(lower, P(0f, 0f, Fore * 0.5f));
            for (int h = -1; h <= 1; h += 2) Bit(lower, "Cable", Foundry.Rod("back cable" + h, 6, 0.07f, 0.07f, P(h * 0.36f, 0.2f, 0.1f), P(h * 0.46f, 0.42f, 1.2f), P(h * 0.3f, 0.2f, 2.5f)), steel);
            Kitbash.Join(lower, hand);
            Transform mount = Joint(hand, "Yoke", Vector3.zero), gun = Joint(mount, "Long Gun", P(0f, 0f, 0.15f));
            Works("Bridge_TurretRotator", 0.34f).Fill(0.8f, 0.95f, 0.95f).Put(mount);
            for (int h = -1; h <= 1; h += 2) Bit(mount, "Cheek", Foundry.Hull("back cheek", Rib(-0.3f, 0.14f, 0.7f, 0.05f), Rib(0.6f, 0.14f, 0.44f, 0.05f)), bone, P(h * 0.5f, 0f, 0f));
            Kitbash.Join(mount, gun);
            Works("GalacticLeopard_Parts_Gun", 0.4f).Fill(0.6f, 0.75f, 3.2f).Put(gun, P(0f, 0f, 0.7f));
            Bit(gun, "Barrel", Turned("back barrel", 10, 1.6f, 0f, 1.6f, 0.26f, 2.2f, 0.18f, 3.7f, 0.15f, 3.7f, 0.27f, 4.1f, 0.24f, 4.1f, 0.13f, 3.8f, 0f), steel);
            for (int k = 0; k < 4; k++) Bit(gun, "Fin", Turned("back barrel fin", 10, -0.05f, 0.16f, -0.02f, 0.27f, 0.02f, 0.27f, 0.05f, 0.16f), bone, P(0f, 0f, 2.35f + k * 0.2f));
            Of("SpaceExcalibur_Ammunition", shell).Fill(0.7f, 0.8f, 0.9f).Put(gun, P(0f, 0.1f, -0.75f));
            Kitbash.Join(gun);
            b.Coil = Bit(gun, "Coil", Foundry.Merge("back coil", (Turned("back coil ring", 10, -0.04f, 0.16f, -0.02f, 0.23f, 0.02f, 0.23f, 0.04f, 0.16f), Foundry.At(0f, 0f, 3.25f)), (Turned("back coil ring", 10, -0.04f, 0.16f, -0.02f, 0.23f, 0.02f, 0.23f, 0.04f, 0.16f), Foundry.At(0f, 0f, 3.45f))), teal).GetComponent<MeshRenderer>();
            b.Muzzle = Joint(gun, "Muzzle", P(0f, 0f, 4.2f));
            b.Arm = Bones.Arm(upper, lower, hand, 1.5f, 0.62f);
            b.Gun = Bones.Gun(mount, gun, 78f, 70f, 70f, 230f);
            Piston(Bones, upper, P(0f, -0.5f, 0.7f), lower, P(0f, -0.4f, 1f), 1.7f, 0.14f, shell, steel);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            bool dying = State != St.Fight && State != St.Intro;
            if (!dying) CoreOpen = stop.Open(Core);
            square = Mathf.MoveTowards(square, phase == 3 ? 1f : 0f, dt * 0.7f);
            Vector3 mark = PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 17f;
            float broadside = Tunnel.EaseInOut(square);

            if (!dying)
            {
                keel.Lean = P(-20f - 4f * broadside - (CoreOpen ? 5f : 0f), Mathf.Clamp(mark.x / 8f, -1f, 1f) * -3f, Mathf.Sin(FightTime * 0.4f) * 2.2f + Mathf.Clamp(mark.y / 8f, -1f, 1f) * 1.5f);
                keel.Shift = P(Mathf.Sin(FightTime * 0.31f) * 0.4f, 0f, 0f);
                yaw = Mathf.MoveTowards(yaw, turns * 180f - Yaw * (1f - broadside), dt * 165f);       // it goes about at a steady rate, and its weight carries it past
                swing.Aim = yaw;
            }
            float rate = dt > 0f ? (swing.Angle - wasYaw) / dt : 0f, hard = Mathf.Clamp(rate / 130f, -1f, 1f);
            wasYaw = swing.Angle;

            rise.Tick(CoreOpen ? 1f : 0f, 2f, 0.6f, dt);
            cell.localPosition = P(0f, 0.7f + 1.45f * rise.At, 0f);
            for (int i = 0; i < 2; i++) if (!doors[i].Limp) doors[i].Aim = CoreOpen || rise.At > 0.25f ? 110f : 0f;

            flicker = phase == 3 && !dying ? Mathf.PerlinNoise(FightTime * 5f, 2f) : 0f;
            for (int i = 0; i < 2; i++) PoseEnd(i, hard, dying);
            for (int i = 0; i < 2; i++) PoseBoom(i, broadside, mark, dying);
        }

        void PoseEnd(int i, float hard, bool dying)
        {
            End e = ends[i];
            if (e.T == null) return;
            // The bows drag behind a swing and carry on past the end of it.
            if (!tearing) e.Whip.Aim = -hard * 9f;
            if (!tearing) e.Sag.Aim = phase == 3 ? 3.5f + Mathf.Sin(FightTime * 1.7f + i * 2f) * 1.6f : Mathf.Sin(FightTime * 0.9f + i * 2f) * 0.8f;
            bool lead = phase == 3 || i == Near;
            for (int h = 0; h < 2; h++)
            {
                e.Leaves[h].Aim = lead ? 20f + 4f * Mathf.Sin(FightTime * 1.6f + h) : 1f;
                // The jet on the side it is turning away from does the work, on both bows at once.
                float push = Mathf.Clamp01((h == 0 ? 1f : -1f) * hard * 1.3f);
                e.Jets[h].localScale = P(0.5f + 0.5f * push, 0.5f + 0.5f * push, Mathf.Max(0.02f, dying ? 0f : push));
            }
            e.Dish.Rotate(0f, (i == Near ? 50f : -50f) * Time.deltaTime, 0f, Space.Self);
            if (dying) return;
            bool back = phase == 3 ? flicker > 0.5f == (i == 0) : turns % 2 == 1;
            foreach (MeshRenderer l in e.Lights) l.sharedMaterial = back ? ember : teal;
        }

        void PoseBoom(int i, float broadside, Vector3 mark, bool dying)
        {
            Boom b = booms[i];
            if (b.Arm.Limp || dying) return;
            bool near = i == Near;
            float f = b.Face, breath = Mathf.Sin(FightTime * 1.1f + i * 2f) * 0.16f;
            // Places are in the ship's own frame, which turns end for end; f makes them the same to you whichever boom is near.
            Vector3 reach;
            if (near) reach = P(f * (b.Aimed ? -1.3f : -2.4f), -2f + breath, f * (b.Aimed ? 7.3f : 6.3f));
            else if (phase == 1) reach = P(f * 3f, -1.2f + breath, f * 4.8f);       // folded away along the far flank
            else reach = P(f * 2.3f, 3.7f + breath, f * 1.5f);                       // up and over the deck
            b.Arm.Reach = reach;
            b.Arm.Elbow = near ? P(f * -1f, 0.4f, f * 0.2f) : P(0f, 1f, f * 0.8f);
            Vector3 d = reach - b.Arm.T.localPosition;
            b.Look = Mathf.LerpAngle(b.Look, Mathf.Atan2(d.y, f * d.x) * Mathf.Rad2Deg - 90f, 1f - Mathf.Exp(-Time.deltaTime * 4f));
            b.Drum.localRotation = Quaternion.Euler(0f, i == 0 ? 180f : 0f, 0f) * Quaternion.Euler(0f, 0f, b.Look);
            if (b.Aimed || near || phase > 1) b.Gun.Track(b.Aimed ? b.Mark : mark); else b.Gun.Rest();
        }

        protected override void OnLit(Part p, bool open) => AudioHub.I.Play(open ? Sfx.PowerUp : Sfx.Hit, 0.4f, open ? 1.5f : 0.7f);

        // ---------------------------------------------------------------- what it does

        T Put<T>(T h) where T : Hazard { G.AddHazard(h); return h; }

        Vector3 Muzzle(int i) => booms[i].Muzzle.position;
        void Point(int i, float angle) { booms[i].Aimed = true; booms[i].Mark = Tunnel.Ring(angle); }
        void Stand() { foreach (Boom b in booms) b.Aimed = false; }

        /// <summary>The other end for you: the whole ship goes about, thrusters at both bows.</summary>
        IEnumerator Swing()
        {
            Stand();
            turns++;
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.5f);
            keel.Kick(Vector3.zero, P(0f, 0f, 14f));
            yield return Wait(1.15f);
        }

        protected override IEnumerator Round()
        {
            int now = Health01 > 0.67f ? 1 : Health01 > 0.34f ? 2 : 3;
            while (phase < now) yield return Change();
            float way = Random.value < 0.5f ? 1f : -1f;
            sweeps = !sweeps;
            if (phase == 3) yield return Both(way);
            else if (sweeps)
            {
                // Played: a sweep, a check, back a little, and on round.
                float[] legs = phase == 1 ? new[] { 2.4f * way, -1.5f * way, 2.9f * way } : new[] { 2.2f * way, -1.3f * way, 3.4f * way };
                float first = G.Player.Angle - 1.2f * way;
                yield return Track(Put(ReverseBeam.Create(G.HazardRoot, this, Near, first, legs, 1.7f, false)));
                yield return Stop();
                yield return Swing();
                ReverseBeam back = Put(ReverseBeam.Create(G.HazardRoot, this, Near, first + Mathf.PI, legs, phase == 1 ? 1.7f : 2.2f, true));
                if (phase == 2) ReverseBeam.Pair(back, Put(ReverseBeam.Create(G.HazardRoot, this, 1 - Near, first + Mathf.PI + 2.2f, legs, 2.2f, true)));
                yield return Track(back);
            }
            else
            {
                float from = G.Player.Angle, step = 0.72f * way;
                float[] places = { 0f, 1f, 2f, 1f, 3f, 4f };
                foreach (float p in places) { Shell(Near, from + step * p, false); yield return Wait(0.62f); }
                yield return Wait(1f);
                yield return Stop();
                yield return Swing();
                for (int i = places.Length - 1; i >= 0; i--)
                {
                    Shell(Near, from + Mathf.PI + step * places[i], true);
                    if (phase == 2) Shell(1 - Near, from + step * places[i] + Mathf.PI * 1.55f, true);
                    yield return Wait(phase == 1 ? 0.62f : 0.54f);
                }
                yield return Wait(1f);
            }
            Stand();
            yield return AimedBurst(() => { int g = Random.Range(0, 2); if (phase == 1) g = Near; booms[g].Gun.Fire(0.12f); return Muzzle(g); }, 3 + phase, 0.14f, 15f);
            yield return Wait(0.8f);
        }

        /// <summary>It can't tell which way it is going any more: the attack and its reverse together, one from each boom.</summary>
        IEnumerator Both(float way)
        {
            if (sweeps)
            {
                // These legs keep the two beams well over a radian apart all the way through.
                float[] legs = { 1.6f * way, -1.2f * way, 1.6f * way };
                float first = G.Player.Angle - 1.3f * way;
                ReverseBeam play = Put(ReverseBeam.Create(G.HazardRoot, this, Near, first, legs, 1.6f, false));
                ReverseBeam.Pair(play, Put(ReverseBeam.Create(G.HazardRoot, this, 1 - Near, first + Mathf.PI, legs, 1.6f, true)));
                yield return Track(play);
            }
            else
            {
                float from = G.Player.Angle, step = 0.72f * way;
                float[] places = { 0f, 1f, 2f, 1f, 3f, 4f };
                for (int i = 0; i < places.Length; i++)
                {
                    Shell(Near, from + step * places[i], false);
                    Shell(1 - Near, from + Mathf.PI + step * places[places.Length - 1 - i], true);
                    yield return Wait(0.66f);
                }
                yield return Wait(1f);
            }
            yield return Stop();
            // It starts to swing, and stops half way, and goes back.
            keel.Kick(Vector3.zero, P(0f, 60f, 0f));
        }

        void Shell(int boom, float angle, bool back)
        {
            Point(boom, angle);
            Put(ReverseShell.Create(G.HazardRoot, this, boom, angle, back));
        }

        /// <summary>See a beam out, never for longer than it can last.</summary>
        IEnumerator Track(ReverseBeam b)
        {
            for (float t = 0f; t < b.Lasts + 0.5f && b != null && !b.Dead; t += Time.deltaTime) yield return null;
            Stand();
        }

        internal Vector3 MuzzleOf(int boom) => booms[boom].Muzzle.position;
        internal void Follow(int boom, float angle) => Point(boom, angle);
        internal void Kick(int boom) { booms[boom].Gun.Fire(0.3f); keel.Kick(Vector3.forward * 0.8f, P(-3f, 0f, 0f)); }

        /// <summary>Everything stops. The doors part and the command cell comes up.</summary>
        IEnumerator Stop()
        {
            Stand();
            AudioHub.I.Play(Sfx.Flick, 1f, 0.5f);
            Juice.I.Shake(0.12f);
            float open = phase == 1 ? 2.9f : 2.6f;
            stop.Show(open);
            yield return Wait(open + 0.15f);
            AudioHub.I.Play(Sfx.Flick, 1f, 0.8f);
        }

        /// <summary>First the waist's flank armour goes and the far boom comes up over the deck; then the deck armour, and it lies square across the lane.</summary>
        IEnumerator Change()
        {
            Warn();
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { keel.Kick(Random.insideUnitSphere * (16f * Time.deltaTime), Random.insideUnitSphere * (260f * Time.deltaTime)); yield return null; }
            phase++;
            foreach (Transform p in phase == 2 ? armour : lateArmour)
            {
                Vfx.I.Fireball(p.position, 0.9f, Red);
                Bones.Shed(p, (p.position - CentrePos).normalized * 6f + Vector3.back * 2f);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 1.1f);
                Juice.I.Shake(0.2f);
                yield return Wait(0.1f);
            }
            if (phase == 3) foreach (End e in ends) e.Sag.Kick(60f);
            Bones.Jolt(0.8f);
            yield return Wait(0.9f);
        }

        /// <summary>One of the cell's doors is blown off its pin and the ship lists.</summary>
        protected override void OnHalved()
        {
            doors[1].Limp = true; doors[1].Droop = 74f;
            Effects.I.Burst(doors[1].T.position, Red, 1.6f, 14, false);
            keel.Roll = 2f;
            Bones.Jolt(1.3f);
        }

        /// <summary>Both ends try to go about at once, each its own way, and the keel parts between them. The lights stutter, like static, and
        /// go out; and then there is not even that.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            Core.T.gameObject.SetActive(false);
            tearing = true;
            Stand();
            foreach (Boom b in booms) b.Arm.Limp = true;
            keel.Lean = P(-22f, 0f, 0f);
            swing.Aim = Mathf.Round(swing.Angle / 180f) * 180f;
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.4f);
            Transform[] glow = { ends[0].T, ends[1].T };
            for (float t = 0f, next = 0.2f; t < 2f; t += Time.deltaTime)
            {
                // One bow is driven up and toward you, the other down and away, harder and harder.
                float e = t / 2f;
                for (int i = 0; i < 2; i++)
                {
                    ends[i].Whip.Min = -90f; ends[i].Whip.Max = 90f;
                    ends[i].Whip.Aim = ends[i].Side * 16f * e;
                    ends[i].Sag.Aim = (i == 0 ? -12f : 12f) * e;
                    for (int h = 0; h < 2; h++) ends[i].Jets[h].localScale = P(1f, 1f, h == 0 ? 1.4f * e : 0.02f);
                    foreach (MeshRenderer l in ends[i].Lights) l.sharedMaterial = Random.value < 0.5f ? teal : ember;
                }
                keel.Kick(Random.insideUnitSphere * (12f * e * Time.deltaTime), Random.insideUnitSphere * (220f * e * Time.deltaTime));
                if (t > next)
                {
                    next += Mathf.Lerp(0.4f, 0.16f, e);
                    Vector3 at = trunk.TransformPoint(P(Random.Range(-0.8f, 0.8f), Random.Range(-1f, 1.2f), -1.1f));
                    Vfx.I.Fireball(at, Random.Range(0.6f, 1.3f), Red);
                    Effects.I.Sparks(at, Red, 6);
                    AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.6f, 1.1f));
                    Juice.I.Shake(0.1f + 0.15f * e);
                }
                yield return null;
            }
            // It parts.
            Vector3 middle = trunk.position;
            Vfx.I.Fireball(middle, 3.4f, Red);
            Breakup.I.Wreck(trunk, middle, Vector3.zero, 1.8f, 2f, 0.5f, 24);
            Breakup.I.Wreck(cell, middle, Vector3.zero, 1.8f, 2f, 0.5f, 10);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(0.8f);
            Juice.I.HitStop(0.08f);
            foreach (Boom b in booms) Bones.Shed(b.Arm.T, P(-b.Face * 2f, -4f, b.Face * 2f), 3f);
            foreach (End e in ends) foreach (Transform j in e.Jets) j.gameObject.SetActive(false);
            Vector3[] from = { glow[0].localPosition, glow[1].localPosition };
            bool lit = true;
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                // The halves drift away from each other, still turning; the lights stutter less and less often, then stay out.
                for (int i = 0; i < 2; i++)
                {
                    glow[i].localPosition = from[i] + P(ends[i].Side * (1.5f * t + 0.5f * t * t), (i == 0 ? 0.5f : -0.7f) * t, (i == 0 ? -0.4f : 0.6f) * t);
                    ends[i].Whip.Aim = ends[i].Side * (16f + 20f * t);
                }
                bool on = t < 1.5f && Random.value < 0.75f - 0.5f * t;
                if (on != lit)
                {
                    lit = on;
                    foreach (End e in ends) foreach (MeshRenderer l in e.Lights) l.sharedMaterial = on ? ember : off;
                    if (on) AudioHub.I.Play(Sfx.Flick, 0.35f, Random.Range(0.4f, 1.8f));
                }
                yield return null;
            }
            foreach (End e in ends)
            {
                Vector3 at = e.T.TransformPoint(P(0f, 0f, 3.5f));
                Vfx.I.Fireball(at, 3f, Red);
                Effects.I.Debris(at, new Color(0.3f, 0.33f, 0.38f), 10, 1f);
            }
            Blast(5f);
        }
    }

    /// <summary>
    /// Backlash's beam (RSG-T203): from one gun to one place on the ring, swept round it by legs with a stop between. Played, light runs down it
    /// from the gun; played back, it makes the same legs last to first, each the other way, and the light runs home. A roll goes through.
    /// </summary>
    public sealed class ReverseBeam : Standing
    {
        const float Half = 0.09f, Rest = 0.45f, Wide = 0.5f, Reach = 1.3f;
        const int Pulses = 5;
        SoftBeam light;
        Backlash ship;
        int boom, said = -1;
        float first, rate, total;
        float[] legs;
        bool back;
        Color color;
        /// <summary>The other beam, when there are two at once: the place to be is between them.</summary>
        ReverseBeam other;

        public static ReverseBeam Create(Transform parent, Backlash ship, int boom, float first, float[] legs, float rate, bool back)
        {
            float total = 0f;
            foreach (float l in legs) total += Mathf.Abs(l) / rate + Rest;
            ReverseBeam b = New<ReverseBeam>(parent, back ? "Beam Played Back" : "Beam Played", 1.25f, total, false);
            b.ship = ship; b.boom = boom; b.first = first; b.legs = legs; b.rate = rate; b.back = back; b.total = total;
            b.color = back ? new Color(1f, 0.24f, 0.06f) : new Color(0.1f, 0.9f, 0.75f);
            b.light = new SoftBeam(b.transform, b.color, Pulses);
            b.Draw(0f);
            return b;
        }

        public static void Pair(ReverseBeam a, ReverseBeam b) { a.other = b; b.other = a; }

        /// <summary>From being made to being gone.</summary>
        public float Lasts => LiveTo + Leave;

        float AngleAt(float at)
        {
            float u = Mathf.Clamp(at - WarnTime, 0f, total);
            if (back) u = total - u;
            float a = first;
            for (int i = 0; i < legs.Length; i++)
            {
                float t = Mathf.Abs(legs[i]) / rate;
                // The stop comes before the leg played forwards, and after it played back.
                a += legs[i] * Tunnel.EaseInOut((u - Rest) / t);
                u -= t + Rest;
                if (u <= 0f) break;
            }
            return a;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            if (Dead || r < 0.8f || r > 1.2f) return false;
            return Mathf.Abs(Tunnel.Delta(AngleAt(at), Mathf.Atan2(p.y, p.x))) < Half + Mathf.Atan(hull / r);
        }

        // It sweeps nearly all the ring in turn: the answer is to keep opposite it, not to find a still place.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.3f));
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float soon = Mathf.Max(Age, WarnTime) + 0.2f, a = AngleAt(soon);
            // Opposite one; or the middle of the wider way round between two.
            float safe = a + Mathf.PI + (other != null && !other.Dead ? Tunnel.Delta(a, other.AngleAt(soon)) * 0.5f : 0f);
            return angle + Mathf.Clamp(Tunnel.Delta(angle, safe), -1.3f, 1.3f);
        }

        protected override void Draw(float dt)
        {
            if (ship == null || ship.State != Boss.St.Fight) { Remove(); return; }        // no beam without the gun it comes from
            float a = AngleAt(Age);
            if (Age < LiveTo) ship.Follow(boom, a);
            Vector3 gun = ship.MuzzleOf(boom), to = Tunnel.Ring(a), d = (to - gun) * Reach;
            float w = Live ? Wide * (0.92f + 0.08f * Mathf.Sin(Age * 43f)) : Age < WarnTime ? (Blink ? 0.08f : 0.03f) : Wide * (1f - Left01);
            // Warned of, it is a thread of light and a glow gathering in the gun; then all of it at once.
            float power = Live ? 1f : Age < WarnTime ? 0f : 1f - Left01, charge = Age < WarnTime ? Warned01 * Warned01 : power;
            light.Show(gun, gun + d, to, w, power, charge, back ? -1f : 1f);
            if (!Live) return;
            if (Random.value < dt * 14f) Effects.I.Sparks(to, color, 2);
            int beat = Mathf.FloorToInt((Age - WarnTime) / 0.3f);
            if (beat == said) return;
            said = beat;
            AudioHub.I.Play(Sfx.Flick, 0.3f, back ? 1.1f : 0.6f);
        }

        protected override void OnStrike() { ship.Kick(boom); AudioHub.I.Play(Sfx.BigBoom, 0.45f, back ? 1.9f : 1.4f); Juice.I.Shake(0.25f); }
        protected override void OnDestroy() { }        // all of it is on cards that everyone shares
    }

    /// <summary>
    /// One of Backlash's shells (RSG-T203). Played, it leaves the gun and bursts on the ring where the mark blinked. Played back, the burst is
    /// first: sparks draw in to the mark, it goes off, and the shell comes up out of it and flies home into the gun. A roll goes through.
    /// </summary>
    public sealed class ReverseShell : Standing
    {
        const float Half = 0.28f, Flight = 0.4f, Home = 0.45f;
        const int Shards = 10;
        readonly Transform[] shards = new Transform[Shards];
        Backlash ship;
        int boom;
        float angle;
        bool back, fired;
        Transform shell, flash;
        MeshRenderer mark;
        Vector3 from;

        public static ReverseShell Create(Transform parent, Backlash ship, int boom, float angle, bool back)
        {
            ReverseShell s = New<ReverseShell>(parent, back ? "Shell Played Back" : "Shell", 0.95f, 0.26f, false);
            s.ship = ship; s.boom = boom; s.angle = Tunnel.Wrap(angle); s.back = back; s.from = ship.MuzzleOf(boom);
            Color c = back ? new Color(1f, 0.24f, 0.06f) : new Color(0.1f, 0.9f, 0.75f);
            s.shell = Smith.Node(s.transform, "Shell", Vector3.zero);
            Blaze.Shot(s.shell, "Fire", c, 0.34f, 5f, 1.4f);
            s.flash = MeshKit.Child(s.transform, "Flash", Look.HaloCard, Look.Halo(c, 1.6f), Vector3.zero, Vector3.zero, 1f).transform;
            for (int i = 0; i < Shards; i++) s.shards[i] = Blaze.Shot(s.transform, "Shard", c, 0.11f, 5f, 0.5f);
            s.mark = Mark(s.transform, s.angle, Half);
            s.Draw(0f);
            return s;
        }

        protected override void OnDestroy() => MeshKit.ReleaseOwned(mark.gameObject);

        protected override bool Covers(Vector2 p, float hull, float at)
            => !Dead && (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))).magnitude < Mathf.Sin(Half) + hull;

        protected override void Draw(float dt)
        {
            if (ship == null || ship.State != Boss.St.Fight) { Remove(); return; }
            Vector3 at = Tunnel.Ring(angle);
            float before = WarnTime - Age, after = Age - WarnTime;
            mark.enabled = before > 0f && Blink;
            // The shell itself: in before it bursts, or home after.
            bool flying = back ? after >= 0f && after < Home : before > 0f && before < Flight;
            shell.gameObject.SetActive(flying);
            if (flying)
            {
                if (!back && !fired) { fired = true; ship.Kick(boom); from = ship.MuzzleOf(boom); AudioHub.I.Play(Sfx.Boom, 0.5f, 1.4f); }
                if (back) from = ship.MuzzleOf(boom);
                float k = back ? 1f - Mathf.Pow(after / Home, 1.6f) : 1f - before / Flight;
                shell.position = Vector3.Lerp(from, at, k);
                shell.rotation = Quaternion.LookRotation(at - from);
            }
            if (back && !fired && after >= Home) { fired = true; ship.Kick(boom); }
            // The burst: outward from the strike, or gathering to it.
            float out01 = back ? Mathf.Clamp01(before / 0.55f) : Mathf.Clamp01(after / 0.45f);
            bool shown = back ? before > 0f && before < 0.55f : after >= 0f && after < 0.45f;
            for (int i = 0; i < Shards; i++)
            {
                shards[i].gameObject.SetActive(shown);
                if (!shown) continue;
                float a = i * Tunnel.TwoPi / Shards + angle, far = 0.3f + 2.4f * Tunnel.EaseOut(out01);
                Vector3 way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), i % 2 == 0 ? -0.5f : 0.3f).normalized;
                shards[i].position = at + way * far;
                shards[i].rotation = Quaternion.LookRotation(way);
                shards[i].localScale = Vector3.one * (1.2f - out01);
            }
            flash.position = at + Vector3.back * 0.2f;
            flash.localScale = Vector3.one * (Live ? 6.5f : back ? 3f * (1f - Mathf.Clamp01(before / 0.5f)) : 6.5f * Mathf.Clamp01(1f - after / 0.6f) * (after > 0f ? 1f : 0f));
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.7f, back ? 1.3f : 0.8f); Juice.I.Shake(0.18f); }
    }
}
