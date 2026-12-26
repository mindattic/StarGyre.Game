using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 82, NEON MILE: a police dreadnought as wide as the road (RSG-T239). A stock twin-hold warship in black, with everything that does
    /// the fighting bolted on: a long gun on a jointed boom at either side, catapults and shuttered beacon towers on the holds, and between
    /// the holds an armoured ramp over the reactor, held shut by the beacons. It opens the holds for pursuit craft, throws roadblocks off
    /// its deck, and crosses the beams of both guns round the ring like scissors.
    /// </summary>
    public sealed class Lawbringer : KitBoss
    {
        static readonly Color Cyan = new Color(0.1f, 0.85f, 1f), Red = new Color(1f, 0.05f, 0.09f), Blue = new Color(0.08f, 0.2f, 1f), Amber = new Color(1f, 0.55f, 0.14f), White = new Color(0.75f, 0.85f, 1f), Violet = new Color(0.42f, 0.16f, 1f);
        const int Banks = 4, Sirens = 10, Dogs = 4;

        /// <summary>A boom of two bones with a gimballed gun in its fist.</summary>
        sealed class LongGun
        {
            public Skeleton.Limb Boom;
            public Skeleton.Turret Gun;
            public Transform Cradle, Muzzle;
            public float Out;       // 0 folded against the hull, 1 run right out
        }

        sealed class Tower
        {
            public Part Part;
            public Skeleton.Hinge Mast;
            public Transform Head, Seat;
            public MeshRenderer Seam;
        }

        sealed class Bank
        {
            public Skeleton.Hinge Pod;
            public MeshRenderer Fire;
            public bool Out;
        }

        // Side 0 is at the ship's own -x, side 1 at +x. It is built bow along +z and turned to face you.
        readonly LongGun[] guns = new LongGun[2];
        readonly Tower[] towers = new Tower[2];
        readonly Bank[] banks = new Bank[Banks];
        readonly Skeleton.Hinge[] racks = new Skeleton.Hinge[2], hatches = new Skeleton.Hinge[2], dogs = new Skeleton.Hinge[Dogs];
        readonly Skeleton.Turret[] small = new Skeleton.Turret[4];
        readonly Transform[] smallMuzzle = new Transform[4], loads = new Transform[2];
        readonly MeshRenderer[] sirens = new MeshRenderer[Sirens];
        readonly List<MeshRenderer> headlights = new List<MeshRenderer>();
        readonly Skeleton.Beat toss = new Skeleton.Beat(0.5f, 0.12f, 0.25f, 0.8f), brace = new Skeleton.Beat(0.7f, 0.2f, 0.5f, 1.1f);
        Skeleton.Float keel;
        Skeleton.Hinge ramp, leaf;
        Transform ship, dish, reactor;
        ScissorGuns scissors;
        Material black, plate, steel, pale, navy, hazard, dark;
        float hatchOpen, siren, reload;
        bool dead;

        protected override float Uptime => 0.72f;
        protected override bool HullTurns => false;

        static float Side(int i) => i == 0 ? -1f : 1f;
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Kitbash.Job Works(string name, float shade = 0.26f) => Kitbash.Of(name).Paint(Livery.Grey, new Color(shade, shade * 1.04f, shade * 1.15f), 0f);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe(key, sides, line);
        }

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 4.2f;
            black = Skins.Of(Surface.Plate, new Color(0.085f, 0.093f, 0.12f), 2.4f, 0.3f, new Color(0.5f, 0.24f, 0.06f));
            plate = Skins.Of(Surface.Plate, new Color(0.17f, 0.18f, 0.215f), 1.5f, 0.03f);
            steel = Skins.Of(Surface.Plate, new Color(0.27f, 0.285f, 0.31f), 0.9f, 0.03f);
            pale = Skins.Of(Surface.Plate, new Color(0.5f, 0.53f, 0.57f), 1.6f, 0.06f);
            navy = Skins.Of(Surface.Plate, new Color(0.05f, 0.1f, 0.4f), 1.6f, 0.06f);
            hazard = Skins.Of(Surface.Hazard, new Color(0.55f, 0.55f, 0.55f), 0.9f, 0.05f);
            dark = Look.Lit(new Color(0.018f, 0.02f, 0.028f));
            ship = NewNode("Ship");
            ship.localRotation = Quaternion.Euler(0f, 180f, 0f);
            if (Kitbash.Real && Fleet.Make(ship, "GalacticLeopard", 4, Livery.Grey, 14.7f, 1.5f) is Transform stock) stock.localPosition = P(0f, 0f, -3.7f);
            else BuildSpareHull();
            BuildYoke();
            BuildBow();
            BuildSirens();
            BuildReactor();
            keel = Bones.Hang(ship, 0.42f, 0.42f);
            keel.Breath = 0.2f; keel.Roll = 0.9f;
            BuildArmour();
            for (int i = 0; i < 2; i++) { BuildTower(i); BuildGun(i); BuildRack(i); BuildHatch(i); }
            for (int i = 0; i < small.Length; i++) BuildSmallGun(i);
            for (int i = 0; i < Banks; i++) BuildBank(i);
        }

        // The stock ship's lines, which everything is bolted to: holds from x 1.45 to 4.2, y -2 to 1.7, their doors at z 3.2 leaning back below
        // the middle; the pod between them ends at z 1.3; the nacelles stand out from x 4.3 to 5.8, y -1.6 to 1.4, back of z -0.4.
        const float Hold = 2.95f;

        /// <summary>The same ship on the same lines for a machine without the fleet.</summary>
        void BuildSpareHull()
        {
            Transform h = Joint(ship, "Hull", Vector3.zero);
            Bit(h, "Stern", Foundry.Hull("law stern", Rib(-11f, 6f, 2.6f, 0.7f), Rib(-6.5f, 9f, 3.6f, 1f), Rib(-3.6f, 8.4f, 3f, 0.9f)), black);
            Bit(h, "Pod", Foundry.Hull("law pod", Rib(-4f, 3f, 2.7f, 0.5f), Rib(0.8f, 3f, 2.6f, 0.5f), Rib(1.3f, 2.7f, 2f, 0.4f)), plate, P(0f, -0.1f, 0f));
            Of("GalacticLeopard_Parts_ControlRoom", plate).Fill(3.4f, 1.1f, 3f).Pivot(0f, -1f, 0f).Put(h, P(0f, 1.2f, -5f));
            Kitbash.Of("Bridge_Cockpit").Fill(2.6f, 0.9f, 2f).Pivot(0f, -1f, 0f).Paint(Livery.Grey, new Color(0.24f, 0.25f, 0.3f), 0.5f).Put(h, P(0f, 1.9f, -4.9f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(h, "Hold", Foundry.Hull("law hold", Rib(-4.5f, 2.6f, 3.2f, 0.7f), Rib(-3.4f, 2.8f, 3.6f, 0.4f), Rib(2.6f, 2.8f, 3.6f, 0.4f), Rib(3.1f, 2.6f, 2.2f, 0.4f, 0.55f)), black, P(s * 2.85f, -0.18f, 0f));
                Of("SpaceExcalibur_Armor_01", plate).Fill(0.4f, 3f, 5.6f).Mirror(s < 0).Put(h, P(s * 4.25f, -0.15f, -0.2f));
                Of("SpaceSphinx_ShieldPlate", plate).Fill(2.6f, 0.4f, 2.2f).Put(h, P(s * 2.85f, 1.6f, 2f));
                Bit(h, "Nacelle", Foundry.Hull("law nacelle", Rib(-5f, 1.1f, 2f, 0.4f), Rib(-3.4f, 1.5f, 2.9f, 0.5f), Rib(-1.4f, 1.5f, 2.7f, 0.5f), Rib(-0.4f, 0.9f, 1.4f, 0.3f)), black, P(s * 5.05f, -0.1f, 0f));
                Works("HyperFalcon_Vents", 0.22f).Fill(1f, 0.3f, 1.6f).Put(h, P(s * 5.05f, 1.35f, -2.4f));
                Works("GalacticLeopard_Parts_Thruster", 0.24f).Fill(2f, 2f, 3f).Put(h, P(s * 2.9f, 0f, -10f));
            }
            Kitbash.Join(h);
        }

        /// <summary>The casemate clamped between the holds to take the reactor: a sill and a lintel with claws over the plating, jambs and tie rods.</summary>
        void BuildYoke()
        {
            Transform y = Joint(ship, "Yoke", Vector3.zero);
            Bit(y, "Lintel", Foundry.Hull("law lintel", Rib(0.6f, 3.4f, 0.6f, 0.15f), Rib(3f, 3.4f, 0.8f, 0.2f), Rib(3.65f, 2.9f, 0.5f, 0.15f)), black, P(0f, 1.9f, 0f));
            Bit(y, "Sill", Foundry.Hull("law casemate sill", Rib(0.4f, 3f, 0.7f, 0.2f), Rib(3f, 3.2f, 0.8f, 0.25f), Rib(3.7f, 2.8f, 0.55f, 0.2f, 0.05f)), black, P(0f, -1.8f, 0f));
            Bit(y, "Well", MeshKit.Box(P(2.9f, 2.9f, 0.1f)), dark, P(0f, 0f, 1.36f));
            Bit(y, "Stripe", MeshKit.Box(P(2.7f, 0.22f, 0.08f)), hazard, P(0f, -1.7f, 3.7f));
            for (int s = -1; s <= 1; s += 2)
            {
                Of("Storage_ConnectorBar", steel).Fill(0.3f, 3.2f, 0.5f).Put(y, P(s * 1.52f, 0f, 3.35f));
                for (int k = 0; k < 2; k++)
                {
                    // Claws: over the hold's roof and under its floor, each with a bolt through it.
                    float z = 1.1f + k * 1.7f;
                    Bit(y, "Claw", Foundry.Rod("law claw" + s, 6, 0.17f, 0.12f, P(s * 1.3f, 1.95f, 0f), P(s * 1.75f, 2.05f, 0f), P(s * 2.3f, 1.86f, 0f), P(s * 2.45f, 1.62f, 0f)), steel, P(0f, 0f, z));
                    Bit(y, "Low claw", Foundry.Rod("law low claw" + s, 6, 0.17f, 0.12f, P(s * 1.3f, -2f, 0f), P(s * 1.8f, -2.3f, 0f), P(s * 2.4f, -2.24f, 0f), P(s * 2.6f, -1.95f, 0f)), steel, P(0f, 0f, z));
                    Bit(y, "Tie rod", Foundry.Rod("law tie rod" + s, 5, 0.07f, 0.07f, P(s * 1.38f, 1.6f, 0f), P(s * 1.44f, 0f, 0f), P(s * 1.38f, -1.6f, 0f)), plate, P(0f, 0f, 1.7f + k * 0.8f));
                }
            }
            Of("SpaceSphinx_ShieldPlate", plate).Fill(2.8f, 0.35f, 1.8f).Put(y, P(0f, 2.32f, 2.5f), P(6f, 0f, 0f));
            Kitbash.Join(y);
        }

        // Slits on the lamp panels, where and how large; the two sides are not a pair, or the bow gets eyes.
        static readonly Vector4[] PortLamps = { new Vector4(-0.62f, -0.08f, 0.62f, 0.06f), new Vector4(-0.62f, -0.24f, 0.62f, 0.06f), new Vector4(0.5f, -0.42f, 0.9f, 0.06f), new Vector4(0.82f, -0.12f, 0.24f, 0.06f) },
            StarboardLamps = { new Vector4(0.4f, -0.08f, 1.1f, 0.06f), new Vector4(0.66f, -0.24f, 0.58f, 0.06f), new Vector4(0.82f, -0.4f, 0.26f, 0.06f), new Vector4(-0.72f, -0.42f, 0.4f, 0.06f) };

        /// <summary>On each hold's lower door a lamp panel in police checks, and across its foot a push bar.</summary>
        void BuildBow()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Transform f = Joint(ship, "Lamp panel", P(s * Hold, -0.86f, 2.92f), P(30f, 0f, 0f));
                Bit(f, "Panel", Foundry.Hull("law lamp panel", Rib(-0.1f, 2.25f, 1.45f, 0.14f), Rib(0.06f, 2.25f, 1.45f, 0.14f), Rib(0.12f, 2.05f, 1.25f, 0.12f)), black);
                for (int k = 0; k < 14; k++) Bit(f, "Check", MeshKit.Box(P(0.28f, 0.2f, 0.06f)), (k % 7 + k / 7) % 2 == 0 ? pale : navy, P((k % 7 - 3) * 0.28f, 0.46f - (k / 7) * 0.2f, 0.12f));
                Vector4[] slits = s < 0 ? PortLamps : StarboardLamps;
                foreach (Vector4 l in slits) Bit(f, "Hood", MeshKit.Box(P(l.z + 0.1f, l.w + 0.08f, 0.1f)), steel, P(l.x, l.y + 0.03f, 0.12f));
                Kitbash.Join(f);
                foreach (Vector4 l in slits) headlights.Add(Bit(f, "Headlight", MeshKit.Box(P(l.z, l.w, 0.03f)), Look.Glow(White, 1.5f), P(l.x, l.y, 0.175f)).GetComponent<MeshRenderer>());
                Transform b = Joint(ship, "Push bar", Vector3.zero);
                for (int k = 0; k < 2; k++)
                    Bit(b, "Bar", Foundry.Rod("law push bar" + k + s, 7, 0.13f, 0.13f, P(s * 1.75f, -1.75f - k * 0.5f, 3.2f), P(s * 1.85f, -1.75f - k * 0.5f, 3.9f), P(s * 3f, -1.75f - k * 0.5f, 4.05f), P(s * 4.1f, -1.7f - k * 0.45f, 3.7f), P(s * 4.5f, -1.6f - k * 0.4f, 2.4f)), steel);
                for (int k = 0; k < 3; k++) Works("StriderOx_Support", 0.24f).Fill(0.4f, 0.9f, 1.3f).Put(b, P(s * (2.1f + k * 0.85f), -1.95f, 3.35f - k * 0.05f));
                Kitbash.Join(b);
            }
        }

        /// <summary>A gantry over the pod with the siren bar on it, and the dish on the ship's own bridge.</summary>
        void BuildSirens()
        {
            Transform b = Joint(ship, "Gantry", P(0f, 0f, 0.1f));
            for (int s = -1; s <= 1; s += 2)
            {
                Works("Bridge_Truss", 0.32f).Fill(0.4f, 1.7f, 0.4f).Pivot(0f, -1f, 0f).Put(b, P(s * 1.5f, 1.4f, 0f), P(0f, 0f, s * 3f));
                Bit(b, "Stay", Foundry.Rod("law gantry stay", 5, 0.06f, 0.06f, P(0f, 0f, 0f), P(0f, -0.7f, -0.9f), P(0f, -1.4f, -1.9f)), steel, P(s * 1.5f, 2.95f, 0f));
                Of("Bridge_TurretLock", steel).Fill(0.8f, 0.3f, 0.8f).Put(b, P(s * 1.6f, 1.62f, 0f));
            }
            Bit(b, "Siren rail", Foundry.Hull("law siren rail", Rib(-0.2f, 3.5f, 0.16f, 0.05f), Rib(0.2f, 3.5f, 0.16f, 0.05f)), steel, P(0f, 3.06f, 0f));
            for (int k = 0; k <= Sirens; k++) Bit(b, "Siren stop", MeshKit.Box(P(0.05f, 0.3f, 0.34f)), steel, P((k - Sirens * 0.5f) * 0.34f, 3.24f, 0f));
            Kitbash.Join(b);
            for (int k = 0; k < Sirens; k++) sirens[k] = Bit(b, "Siren", Foundry.Hull("law siren", Rib(-0.14f, 0.26f, 0.2f, 0.05f), Rib(0.14f, 0.26f, 0.2f, 0.05f)), dark, P((k - (Sirens - 1) * 0.5f) * 0.34f, 3.25f, 0f)).GetComponent<MeshRenderer>();
            Works("Bridge_AntennaBase", 0.28f).Fill(0.6f, 1.2f, 0.8f).Pivot(0f, -1f, 0f).Put(ship, P(0f, 2.4f, -5f));
            dish = Joint(ship, "Dish", P(0f, 3.7f, -5f));
            Works("Bridge_Dish", 0.32f).Fill(1.9f, 0.9f, 0.45f).Put(dish, P(0f, 0.2f, 0.1f));
            Works("Bridge_TurretNeck", 0.25f).Fill(0.4f, 0.4f, 0.4f).Put(dish, P(0f, -0.1f, 0f));
            Kitbash.Join(dish);
        }

        /// <summary>The reactor hangs in the well in a cage of coils; only the armour hides it.</summary>
        void BuildReactor()
        {
            Transform r = Joint(ship, "Reactor", P(0f, -0.05f, 2.05f));
            r.localScale = Vector3.one * 0.9f;
            Works("Cylinderical_CoreWide", 0.3f).Fill(2.9f, 2.9f, 0.7f).Put(r, P(0f, 0f, -0.75f));
            Bit(r, "Collar", Turned("law collar", 16, -0.6f, 1.45f, -0.2f, 1.5f, 0f, 1.3f, -0.1f, 1.12f, -0.6f, 1.1f), steel);
            for (int k = 0; k < 8; k++)
            {
                float a = (k + 0.5f) * Mathf.PI / 4f;
                Bit(r, "Coil", Foundry.Rod("law coil" + k, 6, 0.13f, 0.07f, Forge.Polar(a, 1.45f, -0.5f), Forge.Polar(a, 1.4f, 0.15f), Forge.Polar(a, 1.12f, 0.5f), Forge.Polar(a, 0.86f, 0.55f)), k % 2 == 0 ? steel : plate);
            }
            for (int s = -1; s <= 1; s += 2) Works("SpaceSphinx_MainPipe", 0.28f).Fill(0.5f, 0.5f, 1.4f).Put(r, P(s * 1.45f, s * 1.1f, -0.2f));
            Kitbash.Join(r);
            reactor = Joint(r, "Heart Seat", Vector3.zero);
            Heart("Reactor", 60, Cyan, 0.72f);
            Ride(Core, reactor);
            for (int k = 0; k < 4; k++) Lamp(Core.T, Turned("law reactor ring", 16, -0.05f, 0.8f, 0f, 0.88f, 0.05f, 0.8f), P(0f, 0f, -0.45f + k * 0.16f));
        }

        /// <summary>Two thick leaves over the well, one jointed on top of the other; the lower turns on the sill, so they fall outward together.
        /// Four dogs in the cheeks hold them, and two rams stay them.</summary>
        void BuildArmour()
        {
            Transform low = Joint(ship, "Ramp", P(0f, -1.45f, 3.42f)), high = Joint(low, "Leaf", P(0f, 1.52f, 0f));
            foreach (Transform t in new[] { low, high })
            {
                bool top = t == high;
                Bit(t, "Slab", Foundry.Hull("law slab", Rib(-0.16f, 2.8f, 1.46f, 0.12f), Rib(0.08f, 2.8f, 1.46f, 0.12f), Rib(0.26f, 2.4f, 1.05f, 0.2f)), top ? plate : black, P(0f, 0.75f, 0f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Of("SpaceSphinx_ShieldCell", plate).Fill(1.1f, 0.3f, 0.95f).Put(t, P(s * 0.6f, 0.75f, 0.34f), P(90f, 0f, 0f));
                    Bit(t, "Knuckle", Turned("law knuckle", 9, -0.4f, 0f, -0.4f, 0.17f, 0.4f, 0.17f, 0.4f, 0f), steel, P(s * 0.92f, 0f, 0f), P(0f, 90f, 0f));
                    for (int k = 0; k < 3; k++) Bit(t, "Bolt", Turned("law bolt", 6, 0f, 0.09f, 0.07f, 0.08f, 0.07f, 0f), steel, P(s * 1.24f, 0.3f + k * 0.42f, 0.2f));
                }
                Bit(t, "Back rib", Foundry.Hull("law back rib", Rib(-0.34f, 2f, 0.2f, 0.05f), Rib(-0.14f, 2.4f, 0.34f, 0.08f)), steel, P(0f, 0.75f, 0f));
            }
            Bit(high, "Stripe", MeshKit.Box(P(2.3f, 0.2f, 0.06f)), hazard, P(0f, 1.28f, 0.2f));
            Kitbash.Join(high);
            Kitbash.Join(low, high);
            ramp = Bones.Bend(low, Vector3.right, -2f, 118f, 1.15f, 0.3f);
            leaf = Bones.Bend(high, Vector3.right, -2f, 60f, 1.5f, 0.28f);
            for (int i = 0; i < 2; i++)
            {
                // Each beacon holds one half of a square frame round the ramp.
                float s = Side(i);
                Mesh half = Foundry.Merge("law shield frame" + i,
                    (MeshKit.Box(P(0.07f, 2.95f, 0.05f)), Foundry.At(s * 1.5f, 0.12f, 0f)), (MeshKit.Box(P(1.46f, 0.07f, 0.05f)), Foundry.At(s * 0.8f, 1.63f, 0f)), (MeshKit.Box(P(1.46f, 0.07f, 0.05f)), Foundry.At(s * 0.8f, -1.39f, 0f)));
                (towers[i] = new Tower()).Seam = Bit(ship, "Shield frame", half, Look.Glow(Violet, 1.5f), P(0f, 0f, 3.76f)).GetComponent<MeshRenderer>();
            }
            for (int k = 0; k < Dogs; k++)
            {
                float s = Side(k % 2), y = k < 2 ? 0.95f : -0.75f;
                Transform d = Joint(ship, "Dog", P(s * 1.62f, y, 3.62f));
                Of("Bridge_TurretLock", steel).Fill(0.8f, 0.4f, 0.4f).Mirror(s < 0).Put(d, P(-s * 0.25f, 0f, 0.12f));
                Bit(d, "Pin", Turned("law pin", 8, -0.2f, 0f, -0.2f, 0.17f, 0.3f, 0.17f, 0.3f, 0f), plate);
                Kitbash.Join(d);
                dogs[k] = Bones.Bend(d, Vector3.up * s, -4f, 95f, 3f, 0.35f);
            }
            for (int s = -1; s <= 1; s += 2) Piston(ship, P(s * 1.28f, -1.5f, 1.9f), low, P(s * 1.28f, 0.8f, -0.2f), 1.5f, 0.1f);
        }

        /// <summary>A hydraulic ram from one place to another.</summary>
        void Piston(Transform on, Vector3 at, Transform to, Vector3 there, float length, float thick)
        {
            Transform barrel = Joint(on, "Ram", at), rod = Joint(to, "Rod", there);
            string key = $"{length} {thick}";
            Bit(barrel, "Barrel", Turned("law ram " + key, 9, -thick, 0f, -thick, thick, length * 0.62f, thick, length * 0.66f, thick * 1.25f, length * 0.74f, thick * 1.25f, length * 0.74f, 0f), plate);
            Bit(rod, "Rod", Turned("law rod " + key, 8, -thick, 0f, -thick, thick * 1.1f, thick, thick * 1.1f, thick, thick * 0.55f, length * 0.9f, thick * 0.55f, length * 0.9f, 0f), steel);
            Bones.Push(barrel, rod);
        }

        /// <summary>A lattice tower on the shoulder, and on it a shuttered beacon that turns like a lighthouse's.</summary>
        void BuildTower(int i)
        {
            float s = Side(i);
            Tower w = towers[i];
            Works("Bridge_TurretHexagonal", 0.3f).Fill(1.9f, 0.5f, 1.9f).Put(ship, P(s * 3.72f, 1.68f, 0.5f));
            for (int k = -1; k <= 1; k += 2) Bit(ship, "Clamp", Foundry.Rod("law tower clamp" + s, 6, 0.15f, 0.11f, P(s * 3.4f, 1.9f, 0f), P(s * 4.15f, 1.85f, 0f), P(s * 4.5f, 1.3f, 0f), P(s * 4.35f, 0.7f, 0f)), steel, P(0f, 0f, 0.5f + k * 0.55f));
            Transform m = Joint(ship, "Tower", P(s * 3.72f, 1.75f, 0.5f), P(0f, 0f, s * 8f));
            Works("Bridge_Truss", 0.34f).Fill(0.8f, 1.5f, 0.8f).Pivot(0f, -1f, 0f).Put(m);
            Of("SpaceExcalibur_Armor_02", black).Fill(0.3f, 1.2f, 1f).Mirror(s < 0).Put(m, P(s * 0.46f, 0.65f, 0f));
            Bit(m, "Foot", Turned("law tower foot", 8, -0.1f, 0f, -0.1f, 0.72f, 0.2f, 0.62f, 0.34f, 0.46f, 0.34f, 0f), plate, Vector3.zero, P(-90f, 0f, 0f));
            for (int k = 0; k < 2; k++) Works("VoidWhale_Parts_Pipe", 0.4f).Fill(0.12f, 1.4f, 0.12f).Pivot(0f, -1f, 0f).Put(m, P(-s * 0.38f, 0.1f, k * 0.4f - 0.2f));
            Bit(m, "Bearing", Turned("law bearing", 12, 0f, 0.42f, 0.12f, 0.62f, 0.26f, 0.62f, 0.32f, 0.4f, 0.32f, 0f), steel, P(0f, 1.42f, 0f), P(-90f, 0f, 0f));
            Kitbash.Join(m);
            w.Mast = Bones.Bend(m, Vector3.forward, -40f, 40f, 0.9f, 0.3f);
            w.Head = Joint(m, "Beacon", P(0f, 1.74f, 0f));
            for (int k = 0; k < 2; k++)
            {
                // Two curved shutters and a cap: light gets out between them.
                float at = k * Mathf.PI;
                Bit(w.Head, "Shutter", Foundry.Sheet("law shutter" + k, 8, 2, (u, v) => { float a = at + Mathf.Lerp(0.55f, 1.95f, u); return P(Mathf.Cos(a) * 0.7f, 0.05f + v * 1f, Mathf.Sin(a) * 0.7f); }, (u, v) => 0.09f), black);
                Bit(w.Head, "Reflector", MeshKit.Box(P(0.1f, 0.9f, 0.1f)), steel, P(Mathf.Cos(at + 0.5f) * 0.68f, 0.55f, Mathf.Sin(at + 0.5f) * 0.68f));
            }
            Bit(w.Head, "Cap", Turned("law cap", 12, 0f, 0f, 0f, 0.78f, 0.12f, 0.8f, 0.28f, 0.5f, 0.42f, 0.16f, 0.6f, 0f), plate, P(0f, 1.06f, 0f), P(-90f, 0f, 0f));
            Kitbash.Join(w.Head);
            w.Seat = Joint(w.Head, "Lens", P(0f, 0.55f, 0f));
            w.Part = WeakPoint(i == 0 ? "Port beacon" : "Starboard beacon", i == 0 ? 0.78f : Mathf.PI - 0.78f, 0.34f, 26, Cyan, 0.95f, 0f, 1.2f);
            Ride(w.Part, w.Seat);
            Lamp(w.Part.T, MeshKit.Octa(0.42f, 0.5f, 0.42f), Vector3.zero);
            for (int k = 0; k < 4; k++) Lamp(w.Part.T, Turned("law lens", 10, -0.05f, 0.4f, 0f, 0.52f, 0.05f, 0.4f), P(0f, -0.36f + k * 0.24f, 0f)).localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        /// <summary>The long gun: a shoulder on the flank, a boom of two bones and a ram, a gimbal, and five metres of sleeved barrel.</summary>
        void BuildGun(int i)
        {
            float s = Side(i);
            LongGun g = guns[i] = new LongGun();
            Works("SpaceSphinx_Crank", 0.3f).Fill(1f, 2.2f, 1.9f).Mirror(s < 0).Put(ship, P(s * 5.8f, -0.05f, -1.7f));
            for (int k = 0; k < 2; k++) Bit(ship, "Bracket", Foundry.Rod("law bracket" + s, 7, 0.2f, 0.16f, P(s * 6f, 0f, 0f), P(s * 5.85f, 1.3f, 0f), P(s * 5f, 1.65f, 0f), P(s * 4.3f, 1.2f, 0f)), k == 0 ? steel : plate, P(0f, 0f, -2.2f + k * 1f), P(k * 180f, 0f, 0f));
            Transform upper = Joint(ship, "Boom", P(s * 6.2f, -0.05f, -1.4f)), lower = Joint(upper, "Forearm", P(0f, 0f, 2.3f)), hand = Joint(lower, "Fist", P(0f, 0f, 2.3f));
            Of("Cylinderical_Joint", steel).Fill(1.25f, 1.5f, 1.25f).Put(upper);
            Of("ProtonLegacy_Arm", plate).Fill(1f, 1.3f, 2.6f).Put(upper, P(0f, 0f, 1.12f));
            Of("SpaceExcalibur_Armor_02", black).Fill(0.35f, 1.1f, 2f).Mirror(s < 0).Put(upper, P(s * 0.55f, 0.1f, 1.1f));
            Of("Cylinderical_Joint", steel).Fill(1f, 1.2f, 1f).Put(lower);
            Of("StriderOx_Arm", plate).Fill(0.75f, 1f, 2.5f).Put(lower, P(0f, 0f, 1.12f));
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            g.Boom = Bones.Arm(upper, lower, hand, 0.9f, 0.55f);
            g.Boom.Elbow = P(s, 0.5f, 0f);
            Piston(upper, P(0f, 0.72f, 0.4f), lower, P(0f, 0.58f, 0.95f), 1.7f, 0.13f);

            g.Cradle = Joint(hand, "Gimbal", Vector3.zero);
            Transform mount = Joint(g.Cradle, "Mount", Vector3.zero), barrel = Joint(mount, "Barrel", P(0f, 0.1f, 0.1f));
            Works("CraizanStar_TurretBase", 0.3f).Fill(1.3f, 1.1f, 1.3f).Put(mount, P(0f, -0.2f, 0f));
            Kitbash.Join(mount, barrel);
            Of("SpaceSphinx_Cannon", plate).Fill(1.15f, 1f, 2.2f).Put(barrel, P(0f, 0.05f, 0f));
            Works("SpaceExcalibur_Ammunition", 0.22f).Fill(0.6f, 0.8f, 0.9f).Put(barrel, P(s * 0.7f, 0f, -0.5f));
            Bit(barrel, "Tube", Turned("law tube", 12, 0.8f, 0f, 0.8f, 0.36f, 2.3f, 0.34f, 2.4f, 0.27f, 3.9f, 0.23f, 4.6f, 0.21f, 4.6f, 0.34f, 5.3f, 0.34f, 5.4f, 0.28f, 5.4f, 0.17f, 4.9f, 0.15f, 4.9f, 0f), steel);
            for (int k = 0; k < 6; k++) Bit(barrel, "Cooling ring", Turned("law cooling ring", 12, -0.06f, 0.3f, -0.03f, 0.42f, 0.03f, 0.42f, 0.06f, 0.3f), k % 2 == 0 ? plate : black, P(0f, 0f, 2.55f + k * 0.26f));
            for (int k = -1; k <= 1; k += 2)
            {
                Of("CraizanStar_TurretBarrel", black).Fill(0.16f, 0.3f, 3.2f).Put(barrel, P(k * 0.3f, -0.2f, 2.5f));
                Of("SpaceExcalibur_Armor_01", black).Fill(0.16f, 0.8f, 2f).Mirror(k < 0).Put(barrel, P(k * 0.6f, 0.1f, 1f));
            }
            Kitbash.Join(barrel);
            g.Muzzle = Joint(barrel, "Muzzle", P(0f, 0f, 5.4f));
            g.Gun = Bones.Gun(mount, barrel, 70f, 65f, 65f, 170f);
        }

        /// <summary>A catapult on the shoulder with a folded roadblock on its rails.</summary>
        void BuildRack(int i)
        {
            float s = Side(i);
            Transform r = Joint(ship, "Catapult", P(s * 2.42f, 1.95f, -0.9f));
            for (int k = -1; k <= 1; k += 2) Works("Hangars_BeamShort", 0.34f).Fill(0.18f, 2.9f, 0.24f).Put(r, P(k * 0.5f, 0.08f, 1.25f), P(90f, 0f, 0f));
            for (int k = 0; k < 4; k++) Bit(r, "Tie", MeshKit.Box(P(1.1f, 0.1f, 0.16f)), steel, P(0f, 0.02f, 0.2f + k * 0.75f));
            Works("Storage_Hinge", 0.3f).Fill(0.3f, 1.4f, 0.4f).Put(r, Vector3.zero, P(0f, 0f, 90f));
            Transform load = loads[i] = Joint(r, "Load", P(0f, 0.3f, 1.4f));
            for (int k = 0; k < 3; k++) Bit(load, "Panel", Foundry.Hull("law folded panel", Rib(-0.9f, 1f, 0.1f, 0.03f), Rib(0.9f, 1f, 0.1f, 0.03f)), k == 2 ? hazard : plate, P(0f, k * 0.14f - 0.1f, 0f));
            Kitbash.Join(load);
            Kitbash.Join(r, load);
            racks[i] = Bones.Bend(r, Vector3.right, -58f, 4f, 1.7f, 0.35f);
            Bit(ship, "Bed", MeshKit.Box(P(1.1f, 0.16f, 3f)), plate, P(s * 2.42f, 1.74f, 0.5f));
            Piston(ship, P(s * 2.42f, 1.8f, 0.2f), r, P(0f, -0.02f, 1.7f), 0.8f, 0.09f);
        }

        /// <summary>A launch door in the upper half of each hold, hinged along the top.</summary>
        void BuildHatch(int i)
        {
            float s = Side(i);
            Bit(ship, "Hold", MeshKit.Box(P(2.2f, 1.45f, 0.06f)), dark, P(s * Hold, 0.62f, 3.24f));
            Bit(ship, "Hold light", MeshKit.Box(P(1.9f, 0.06f, 0.06f)), Look.Glow(Red, 1.8f), P(s * Hold, 1.2f, 3.27f));
            Transform d = Joint(ship, "Hatch", P(s * Hold, 1.36f, 3.36f));
            Bit(d, "Door", Foundry.Hull("law hatch", Rib(-0.05f, 2.2f, 1.46f, 0.12f), Rib(0.08f, 2.2f, 1.46f, 0.12f), Rib(0.14f, 1.9f, 1.15f, 0.14f)), plate, P(0f, -0.74f, 0f));
            for (int k = -1; k <= 1; k++) Of("StriderOx_Cover", steel).Fill(0.2f, 0.16f, 1.15f).Put(d, P(k * 0.68f, -0.74f, 0.17f), P(90f, 0f, 0f));
            Bit(d, "Rod", Turned("law hatch pin", 8, -1.1f, 0f, -1.1f, 0.09f, 1.1f, 0.09f, 1.1f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            Kitbash.Join(d);
            hatches[i] = Bones.Bend(d, Vector3.right, -100f, 1f, 1.8f, 0.4f);
        }

        void BuildSmallGun(int i)
        {
            float s = Side(i % 2); bool low = i >= 2;
            Transform mount = Joint(ship, "Turret", low ? P(s * 0.85f, -2.3f, 2.4f) : P(s * 0.85f, 2.55f, 2.6f)), barrel = Joint(mount, "Guns", P(0f, low ? -0.28f : 0.28f, 0.1f));
            Works("Bridge_TurretBase", 0.3f).Fill(1f, 0.3f, 1f).Put(mount, Vector3.zero, low ? P(0f, 0f, 180f) : Vector3.zero);
            Kitbash.Join(mount, barrel);
            Of("GalacticLeopard_Parts_Turret", plate).Fill(0.8f, 0.5f, 1f).Put(barrel);
            for (int k = -1; k <= 1; k += 2) Works("Bridge_TurretGattling", 0.3f).Fill(0.2f, 0.2f, 1.2f).Put(barrel, P(k * 0.2f, 0f, 0.9f));
            Kitbash.Join(barrel);
            smallMuzzle[i] = Joint(barrel, "Muzzle", P(0f, 0f, 1.5f));
            small[i] = Bones.Gun(mount, barrel, 80f, 60f, 60f, 200f);
        }

        /// <summary>One of four banks of lift engines on trunnions, two under the holds and two under the nacelles.</summary>
        void BuildBank(int i)
        {
            Bank b = banks[i] = new Bank();
            Transform t = Joint(ship, "Engine bank", P((i < 2 ? -1f : 1f) * (i % 3 == 0 ? 5.15f : Hold), i % 3 == 0 ? -1.75f : -2.3f, i % 3 == 0 ? -1.9f : 0.2f), P(-26f, 0f, 0f));
            Of("VoidWhale_Parts_Cover", plate).Fill(2.1f, 0.6f, 1.7f).Put(t, P(0f, 0f, 0f));
            for (int k = -1; k <= 1; k += 2)
            {
                Works("Cylinderical_Thruster", 0.26f).Fill(0.95f, 0.95f, 1f).Put(t, P(k * 0.52f, -0.55f, 0f), P(-90f, 0f, 0f));
                Works("StarSparrow_Thruster", 0.34f).Fill(1f, 1f, 0.35f).Put(t, P(k * 0.52f, -0.95f, 0f), P(-90f, 0f, 0f));
            }
            Kitbash.Join(t);
            var disc = Turned("law jet", 12, 0f, 0.36f, 0.1f, 0.3f, 0.12f, 0f);
            b.Fire = Bit(t, "Jets", Foundry.Merge("law jets", (disc, Matrix4x4.TRS(P(-0.52f, -1.08f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one)), (disc, Matrix4x4.TRS(P(0.52f, -1.08f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one))), Look.Glow(Blue, 1.6f)).GetComponent<MeshRenderer>();
            b.Pod = Bones.Bend(t, Vector3.right, -24f, 24f, 1.4f, 0.4f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            toss.Tick(dt); brace.Tick(dt);
            bool dying = State != St.Fight && State != St.Intro;
            Vector3 mark = PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 17f;
            bool cutting = scissors != null && !scissors.Dead && !dying;
            dish.localRotation = Quaternion.Euler(0f, FightTime * (dead ? 0f : 70f), 0f);
            PoseSirens(dt);

            if (!dying)
            {
                // A great weight on four engines: it yaws after you late and little, and settles back on its haunches when it throws or fires.
                float yaw = Mathf.Clamp(ship.InverseTransformPoint(mark).x / 8f, -1f, 1f) * 4f;
                keel.Lean = P(toss.Mix(0f, 3f, -4.5f) + brace.Mix(0f, 4f, -3f) + (CoreOpen ? 3f : 0f), yaw, Mathf.Sin(FightTime * 0.45f) * 2f);
                keel.Shift = P(Mathf.Sin(FightTime * 0.31f) * 0.35f, 0f, brace.Mix(0f, 0.7f, -0.35f));
            }

            for (int i = 0; i < 2; i++)
            {
                float s = Side(i);
                LongGun g = guns[i];
                g.Out = Mathf.MoveTowards(g.Out, cutting ? 1f : 0f, dt * 1.3f);
                float o = Tunnel.EaseInOut(g.Out);
                if (!dying)
                {
                    g.Boom.Reach = Vector3.Lerp(P(s * 6.7f, -1.35f, 1.5f), P(s * 6.3f, -0.3f, 2.7f), o) + P(0f, Mathf.Sin(FightTime * 0.9f + i * 1.7f) * 0.14f, 0f);
                    g.Gun.Track(cutting ? scissors.Mark(i) : mark);
                }
                g.Cradle.rotation = ship.rotation;      // stabilised: level with the ship however the boom turns
                Tower w = towers[i];
                w.Head.localRotation = Quaternion.Euler(0f, FightTime * (w.Part.Alive ? 95f : 0f) * s, 0f);
                if (!w.Mast.Limp) w.Mast.Aim = Mathf.Sin(FightTime * 1.1f + i) * 1.2f;
                if (!racks[i].Limp) racks[i].Aim = toss.Mix(0f, 3f, -46f);
                hatches[i].Aim = -92f * hatchOpen;
            }
            reload -= dt;
            foreach (Transform l in loads) l.gameObject.SetActive(!toss.Landed && reload <= 0f);
            foreach (Skeleton.Turret t in small) if (!t.Limp) t.Track(mark);
            ramp.Aim = CoreOpen || dying ? 112f : 0f;
            leaf.Aim = CoreOpen || dying ? 38f : 0f;
            for (int k = 0; k < Dogs; k++) dogs[k].Aim = !towers[k % 2].Part.Alive ? 88f : 0f;
            for (int k = 0; k < Banks; k++)
            {
                Bank b = banks[k];
                float gust = b.Out ? 0f : 0.85f + 0.12f * Mathf.Sin(FightTime * 23f + k * 2f) + 0.25f * Mathf.PerlinNoise(FightTime * 2f, k * 3f);
                if (Halved && k == 3 && !dead && Mathf.PerlinNoise(FightTime * 3f, 7f) > 0.62f) gust *= 0.2f;       // it misfires once it is hurt
                b.Fire.enabled = gust > 0f;
                b.Fire.transform.localScale = P(1f, Mathf.Max(0.01f, gust), 1f);
                b.Pod.Aim = 5f * Mathf.Sin(FightTime * 0.8f - k * 0.7f) - brace.Mix(0f, -10f, 14f) - toss.Mix(0f, -6f, 9f);
            }
            Core.T.localRotation = Quaternion.Euler(0f, 0f, FightTime * (CoreOpen ? 120f : 30f));
        }

        /// <summary>Red chases one way along the roof, blue the other; hurt, they strobe.</summary>
        void PoseSirens(float dt)
        {
            siren += dt * (Halved ? 15f : 9f);
            for (int k = 0; k < Sirens; k++)
            {
                bool red = k < Sirens / 2;
                int at = red ? k : Sirens - 1 - k, step = (int)siren;
                bool on = !dead && (Halved ? step % 4 / 2 == (red ? 0 : 1) && step % 2 == 0 : (step - at + 50) % 5 < 2);
                sirens[k].sharedMaterial = on ? Look.Glow(red ? Red : Blue, 2.6f) : dark;
            }
        }

        protected override void OnPartDestroyed(Part p)
        {
            for (int i = 0; i < 2; i++)
            {
                Tower w = towers[i];
                if (w.Part != p) continue;
                w.Mast.Limp = true; w.Mast.Droop = Side(i) * -26f;
                w.Mast.Kick(Side(i) * -120f);
                w.Seam.enabled = false;
                Effects.I.Burst(w.Seat.position, Cyan, 2f, 18, false);
                for (int k = i; k < Dogs; k += 2) { dogs[k].Kick(500f); Effects.I.Sparks(dogs[k].T.position, White, 4); }
            }
            keel.Kick(P(0f, -1.5f, 1.5f), P(-20f, 0f, 30f));
            Bones.Jolt(1f);
            if (AnyPartAlive) return;
            CoreOpen = true;
            ramp.Kick(60f);
            StartCoroutine(RampLands());
        }

        /// <summary>The armour goes over slowly, then all at once, and the whole bow jumps when it hits the end of its rams.</summary>
        IEnumerator RampLands()
        {
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.5f);
            for (float t = 0f; t < 1.5f && ramp.Angle < 100f; t += Time.deltaTime) yield return null;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.5f);
            keel.Kick(P(0f, -2.5f, 0f), P(26f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2) Effects.I.Debris(ship.TransformPoint(P(s * 1.4f, -1.6f, 4f)), new Color(0.2f, 0.21f, 0.25f), 5, 0.8f);
        }

        /// <summary>Half gone: one catapult is knocked off its pins, a deck gun hangs dead, half the headlights go.</summary>
        protected override void OnHalved()
        {
            racks[1].Limp = true; racks[1].Droop = 16f;
            loads[1].gameObject.SetActive(false);
            small[1].Limp = true;
            for (int k = 4; k < headlights.Count; k++) if (k != 6) headlights[k].sharedMaterial = dark;
            Effects.I.Burst(racks[1].T.position, Amber, 2f, 16, false);
            keel.Roll = 1.8f;
            Bones.Jolt(1.5f);
        }

        // ---------------------------------------------------------------- what it does

        IEnumerator Hatch(float to, float seconds)
        {
            float was = hatchOpen;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { hatchOpen = Mathf.Lerp(was, to, t / seconds); yield return null; }
            hatchOpen = to;
        }

        /// <summary>The doors go up, and racers come out of them turn about.</summary>
        IEnumerator Pursuit(int cars, float gap)
        {
            Warn();
            yield return Hatch(1f, 0.5f);
            for (int i = 0; i < cars; i++)
            {
                if (PlayerReady) G.SpawnDiver(EnemyKind.Racer, ship.TransformPoint(P(Side(i % 2) * Hold, 0.5f, 4.1f)), G.Player.Angle + Random.Range(-0.5f, 0.5f));
                AudioHub.I.Play(Sfx.Roll, 0.4f, 1.5f);
                keel.Kick(Vector3.forward * 0.5f, P(-3f, Side(i % 2) * 5f, 0f));
                yield return Wait(gap);
            }
            StartCoroutine(Hatch(0f, 0.7f));
        }

        /// <summary>The catapults go over, and the roadblocks they threw open out on the ring.</summary>
        IEnumerator Barricade()
        {
            toss.Go();
            yield return Wait(0.62f);
            reload = 3f;
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.7f);
            keel.Kick(Vector3.forward * 1.2f, P(-14f, 0f, 0f));
            int count = Halved ? 4 : 3;
            G.AddHazard(Roadblock.Create(G.HazardRoot, Z - 2f, PlayerReady ? G.Player.Angle : 0f, count, Halved ? 0.36f : 0.42f, 1.25f, Halved ? 3.2f : 2.8f));
            yield return Wait(1.7f);
            int from = Halved ? 0 : Random.Range(0, 2);
            yield return Volley(from);
            yield return Volley(from + 2);
        }

        IEnumerator Volley(int gun)
            => AimedBurst(() => { small[gun].Fire(0.25f); return smallMuzzle[gun].position; }, Halved ? 5 : 4, 0.14f, 20f, () => small[gun].Limp);

        IEnumerator Scissor()
        {
            brace.Go();
            Warn();
            G.AddHazard(scissors = ScissorGuns.Create(G.HazardRoot, PlayerReady ? G.Player.Angle : 0f, (Random.value < 0.5f ? 1f : -1f) * (Halved ? 0.85f : 0.65f), Halved ? 1.15f : 1f, guns[0].Muzzle, guns[1].Muzzle, Red, Blue));
            yield return Until(scissors);
        }

        protected override IEnumerator Round()
        {
            yield return Pursuit(Halved ? 5 : 3, Halved ? 0.4f : 0.55f);
            yield return Wait(0.8f);
            yield return Barricade();
            yield return Wait(1f);
            yield return Scissor();
            yield return Wait(0.8f);
        }

        /// <summary>It squares up: engines roar, both doors fly open and everything it still carries comes out.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.7f);
            brace.Go();
            yield return Wait(0.7f);
            Juice.I.Shake(0.4f);
            yield return Pursuit(6, 0.3f);
            yield return Wait(0.6f);
        }

        /// <summary>Its engines cut out a bank at a time, and it settles by that corner; then the belly is on the road, and it grinds to a halt.</summary>
        protected override IEnumerator Die()
        {
            foreach (LongGun g in guns) g.Boom.Limp = g.Gun.Limp = true;
            foreach (Skeleton.Turret t in small) t.Limp = true;
            hatchOpen = 0.35f;
            float drop = 0f, list = 0f;
            foreach (int k in new[] { 3, 0, 2, 1 })
            {
                Bank b = banks[k];
                b.Out = true;
                b.Pod.Limp = true; b.Pod.Droop = 14f;
                drop += 0.65f;
                list = (k < 2 ? -1f : 1f) * (k == 0 || k == 3 ? 7f : 3f);
                keel.Shift = P(0f, -drop, 0f);
                keel.Lean = P(3f, 0f, -list);
                Effects.I.Burst(b.Pod.T.position, Amber, 1.8f, 14, false);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 0.9f - 0.12f * drop);
                Juice.I.Shake(0.25f);
                Bones.Jolt(0.5f);
                yield return Wait(0.55f);
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.55f);
            keel.Kick(P(0f, 3f, 0f), P(30f, 0f, 0f));
            const float grind = 1.9f;
            for (float t = 0f; t < grind; t += Time.deltaTime)
            {
                float left = 1f - t / grind;        // all its way comes off against the road
                keel.Shift = P(0f, -drop - 0.5f + Random.Range(-0.12f, 0.12f) * left, -3.2f * (1f - left * left));
                keel.Lean = P(5f * left, 6f * (1f - left), Random.Range(-1.6f, 1.6f) * left);
                if (Random.value < Time.deltaTime * 40f * left)
                {
                    Vector3 at = ship.TransformPoint(P(Random.Range(-5f, 5f), -2.9f, Random.Range(0f, 3.5f)));
                    Effects.I.Sparks(at, Amber, 5);
                    if (Random.value < 0.25f) Effects.I.Debris(at, new Color(0.15f, 0.16f, 0.2f), 3, 0.8f);
                }
                if (Random.value < Time.deltaTime * 7f) { AudioHub.I.Play(Sfx.Hit, 0.5f * left, 0.5f); Juice.I.Shake(0.2f * left); }
                yield return null;
            }
            dead = true;
            foreach (MeshRenderer l in headlights) { l.sharedMaterial = dark; if (Random.value < 0.6f) yield return Wait(0.05f); }
            yield return Wait(0.5f);
            Blast(5.5f);
        }
    }

    /// <summary>
    /// The Lawbringer's two beams (RSG-T239), one from each long gun. They open wide, close on the side you are on like the blades of a pair
    /// of scissors while that side walks round the ring, open, close again, and the last time go right across each other: roll out.
    /// They are light, so a roll goes through.
    /// </summary>
    public sealed class ScissorGuns : Standing
    {
        const float Half = 0.075f, Wide = 0.55f;
        // When, and how far each blade then stands from the middle of the open side. Below nothing they have crossed.
        static readonly Vector2[] Keys = { new Vector2(0f, 2.3f), new Vector2(1.5f, 0.66f), new Vector2(1.9f, 0.66f), new Vector2(3f, 1.75f), new Vector2(4.3f, 0.6f), new Vector2(5.15f, 0.6f), new Vector2(5.75f, -0.75f), new Vector2(6.55f, -2.2f) };
        const float Closes = 5.15f, Tell = 0.8f;        // when they start across, and how long before it they flare
        readonly Transform[] muzzles = new Transform[2], beams = new Transform[2], rings = new Transform[8];
        readonly float[] sign = new float[2], wide = new float[2];
        float from, rate, pace;
        bool snipped;
        Color[] colors;

        public static ScissorGuns Create(Transform parent, float from, float rate, float pace, Transform gunA, Transform gunB, Color a, Color b)
        {
            ScissorGuns s = New<ScissorGuns>(parent, "Scissor Guns", 1.2f, Keys[Keys.Length - 1].x / pace, false);
            s.from = from; s.rate = rate; s.pace = pace; s.colors = new[] { a, b };
            s.muzzles[0] = gunA; s.muzzles[1] = gunB;
            // Each gun starts on its own side.
            bool swap = (Tunnel.Ring(from + Keys[0].y).x > Tunnel.Ring(from - Keys[0].y).x) != (gunA.position.x > gunB.position.x);
            s.sign[0] = swap ? -1f : 1f; s.sign[1] = -s.sign[0];
            for (int i = 0; i < 2; i++) s.beams[i] = Blaze.Beam(s.transform, "Beam", s.colors[i]);
            for (int k = 0; k < s.rings.Length; k++) s.rings[k] = Blaze.Shot(s.transform, "Pulse", s.colors[k * 2 / s.rings.Length], 0.5f, 3f, 0.4f);
            s.Draw(0f);
            return s;
        }

        float Run(float at) => Mathf.Clamp(at - WarnTime, 0f, Hold) * pace;
        float Middle(float at) => from + rate * Run(at) / pace;
        static float Open(float t)
        {
            for (int i = 1; i < Keys.Length; i++)
                if (t < Keys[i].x) return Mathf.Lerp(Keys[i - 1].y, Keys[i].y, Tunnel.EaseInOut((t - Keys[i - 1].x) / (Keys[i].x - Keys[i - 1].x)));
            return Keys[Keys.Length - 1].y;
        }
        float AngleAt(int i, float at) => Middle(at) + sign[i] * Open(Run(at));

        /// <summary>Where on the ring gun i is to be pointed.</summary>
        public Vector3 Mark(int i) => Tunnel.Ring(AngleAt(i, Age));

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (r < 0.8f || r > 1.2f) return false;
            for (int i = 0; i < 2; i++) if (Mathf.Abs(Tunnel.Delta(AngleAt(i, at), a)) < Half + wide) return true;
            return false;
        }

        /// <summary>From the flare until they have crossed, the only way off the closing side is a roll: to fly out is to fly through a blade.</summary>
        public override bool Threatens(float angle, float within)
            => base.Threatens(angle, within) || (Live && Run(Age) > Closes - Tell && Run(Age) < Closes + 0.6f && Mathf.Abs(Tunnel.Delta(Middle(Age), angle)) < 1.6f);

        /// <summary>The middle of the open side, until they are about to cross and there is no open side.</summary>
        public override float LaneAt(float angle) => Age >= LiveTo || Run(Age) > Closes - Tell ? float.NaN : Middle(Age + 0.15f);

        protected override void Draw(float dt)
        {
            float run = Run(Age);
            if (Live && !snipped && run > Closes - Tell) { snipped = true; AudioHub.I.Play(Sfx.Warning, 0.7f, 1.5f); }      // here it comes
            bool flare = Live && run > Closes - Tell && run < Closes && Mathf.Repeat(Age * 11f, 1f) < 0.5f;
            for (int i = 0; i < 2; i++)
            {
                wide[i] = Live ? Wide * (0.92f + 0.08f * Mathf.Sin(Age * 41f + i)) * (flare ? 1.3f : 1f) : Age < WarnTime ? (Blink ? 0.07f : 0.03f) : Wide * (1f - Left01);
                if (Live && Random.value < dt * 30f) Effects.I.Sparks(Tunnel.Ring(AngleAt(i, Age)), colors[i], 2);
            }
            Lay();
        }

        /// <summary>The guns move after the hazards do: join the beams to them where they are drawn.</summary>
        void LateUpdate() => Lay();

        void Lay()
        {
            for (int i = 0; i < 2; i++)
            {
                if (muzzles[i] == null) { beams[i].gameObject.SetActive(false); continue; }
                Vector3 b = Tunnel.Ring(AngleAt(i, Age)), way = (b - muzzles[i].position).normalized, a = muzzles[i].position - way * 0.4f;
                float run = (b - a).magnitude;
                beams[i].SetPositionAndRotation(a, Quaternion.LookRotation(way));
                beams[i].localScale = new Vector3(wide[i], wide[i], run * 1.25f);
                for (int k = 0; k < rings.Length / 2; k++)
                {
                    Transform r = rings[i * (rings.Length / 2) + k];
                    r.gameObject.SetActive(Live);
                    r.SetPositionAndRotation(a + way * (Mathf.Repeat(Age * 1.7f + k / (rings.Length * 0.5f), 1f) * run), beams[i].rotation);
                    r.localScale = new Vector3(wide[i] * 1.3f, wide[i] * 1.3f, 0.35f);
                }
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.5f); Juice.I.Shake(0.35f); }
    }

    /// <summary>The Lawbringer's roadblocks (RSG-T239): folding crash barriers thrown off its deck, which open out as they come and stand on
    /// the ring for a while. Solid.</summary>
    public sealed class Roadblock : Standing
    {
        const int Leaves = 3;
        sealed class Block { public float At; public Transform Node; public readonly Transform[] Leaf = new Transform[Leaves]; public MeshRenderer Mark; public readonly MeshRenderer[] Lamp = new MeshRenderer[2]; }
        readonly List<Block> blocks = new List<Block>();
        float half, fromZ;
        Transform model;
        static readonly Color Red = new Color(1f, 0.05f, 0.09f), Blue = new Color(0.08f, 0.2f, 1f);

        /// <summary>count of them round the ring, evenly, the first of them at an angle; half is half of what each one shuts.</summary>
        public static Roadblock Create(Transform parent, float fromZ, float first, int count, float half, float warn, float hold)
        {
            Roadblock r = New<Roadblock>(parent, "Roadblock", warn, hold, true);
            r.half = half; r.fromZ = fromZ;
            r.model = Smith.Node(r.transform, "Model", Vector3.zero);
            Material plate = Skins.Grown(Surface.Plate, new Color(0.1f, 0.105f, 0.13f), 0.2f, 0.03f), stripe = Skins.Grown(Surface.Hazard, new Color(0.17f, 0.17f, 0.18f), 0.1f, 0f);
            Mesh box = MeshKit.Box(Vector3.one);
            float arc = half * 2f / Leaves, wide = arc * 1.02f;
            for (int i = 0; i < count; i++)
            {
                var b = new Block { At = Tunnel.Wrap(first + i * Tunnel.TwoPi / count) };
                b.Node = Smith.Node(r.model, "Roadblock", Vector3.zero);
                for (int k = 0; k < Leaves; k++)
                {
                    // Each leaf stands square to the ring; its own +x points outward and +y along the ring.
                    Transform l = b.Leaf[k] = Smith.Node(b.Node, "Leaf", Vector3.zero);
                    Transform c = Smith.Node(l, "Barrier", new Vector3(1.02f, 0f, 0f));
                    void Box(Material m, float x, float y, float z, float sx, float sy, float sz, float turn = 0f) => MeshKit.Child(c, "Part", box, m, new Vector3(x, y, z), new Vector3(0f, 0f, turn)).transform.localScale = new Vector3(sx, sy, sz);
                    for (int s = -1; s <= 1; s++) Box(s < 0 ? stripe : plate, s * 0.14f, 0f, 0f, 0.022f, wide, 0.028f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Box(plate, 0f, s * wide * 0.42f, 0.015f, 0.32f, 0.012f, 0.018f);
                        Box(plate, 0f, s * wide * 0.2f, 0.02f, 0.3f, 0.009f, 0.009f, s * 28f);
                    }
                    Kitbash.Join(c);
                    if (k == 1) continue;
                    b.Lamp[k / 2] = MeshKit.Child(c, "Lamp", MeshKit.Octa(0.026f, 0.026f, 0.026f), Look.Glow(k == 0 ? Red : Blue, 2.4f), new Vector3(-0.19f, 0f, -0.02f), Vector3.zero).GetComponent<MeshRenderer>();
                }
                b.Mark = Mark(r.transform, b.At, half);
                r.blocks.Add(b);
            }
            r.Draw(0f);
            return r;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (r < 0.86f - hull || r > 1.18f + hull) return false;
            foreach (Block b in blocks) if (Mathf.Abs(Tunnel.Delta(b.At, a)) < half + wide) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            Carry(model, fromZ);
            float open = Tunnel.EaseInOut(Mathf.Clamp01((Warned01 - 0.25f) / 0.6f)), arc = half * 2f / Leaves;
            foreach (Block b in blocks)
            {
                b.Node.localRotation = Forge.Turn(b.At * Mathf.Rad2Deg);
                for (int k = 0; k < Leaves; k++) b.Leaf[k].localRotation = Forge.Turn((k - 1) * arc * open * Mathf.Rad2Deg);
                b.Mark.enabled = Age < WarnTime && Blink;
                for (int s = 0; s < 2; s++) b.Lamp[s].enabled = (int)(Age * 6f) % 2 == s;
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 0.9f, 0.5f); Juice.I.Shake(0.3f); }
    }
}
