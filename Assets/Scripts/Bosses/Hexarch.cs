using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 93, PRISM HALLS: a six-winged alien warship (RSG-T244). A long stock hull lies across the hall, three-quarter on, with
    /// an armoured hub clamped to its flank; round the hub runs a slewing ring with six jointed arms on it, each with a fan of mirror blades and a lance. At rest it holds four wings high and trails
    /// two; to attack it draws them all into an even hexagon, and whatever it does then it does six times. The blades hide the light bus
    /// each wing runs on until they turn edge-on. With all six gone the iris over its lens has nothing left to shut it.
    /// </summary>
    public sealed partial class Hexarch : KitBoss
    {
        static readonly Color Clear = new Color(0.1f, 0.85f, 1f), Beam = new Color(0.62f, 0.12f, 1f);
        const int Count = 6, Blades = 3, Dogs = 3;
        /// <summary>The whole ship is modelled small and grown by this: its wings reach out past the cone of fire.</summary>
        const float Size = 1.5f;
        const float Step = Tunnel.TwoPi / Count, Shoulder = 1.95f, Upper = 1.35f, Spar = 2.75f;
        // Where each wing is held at rest, in degrees round the hub; the hexagon is at 0, 60, 120 and so on.
        static readonly float[] Held6 = { 10f, 57f, 123f, 170f, 243f, 297f };

        sealed class Facet { public MeshRenderer Face; public Transform On; public Vector3 Out; }

        sealed class Wing
        {
            public int I;
            public float Hand;              // which way its blades sweep: the two sides of the ship are mirror images
            public Part Part;
            public Transform Sled, Fan, Seat, Muzzle, Spare, RootRam, ElbowRam;
            public Skeleton.Spring Round;
            public Skeleton.Hinge Root, Elbow, Feather;
            public readonly Skeleton.Hinge[] Blade = new Skeleton.Hinge[Blades];
            public Skeleton.Turret Lance;
            public readonly List<Facet> Facets = new List<Facet>();
        }

        /// <summary>A wing can be hurt while its blades are turned edge-on, and only then.</summary>
        sealed class EdgeOn : Lock
        {
            readonly Hexarch ship;
            public EdgeOn(Hexarch ship) { this.ship = ship; }
            public override bool Open(Part p)
            {
                foreach (Wing w in ship.wings) if (w.Part == p) return w.Feather.Angle > 58f;
                return false;
            }
        }

        readonly Wing[] wings = new Wing[Count];
        readonly Skeleton.Hinge[] iris = new Skeleton.Hinge[Count], dogs = new Skeleton.Hinge[Dogs];
        readonly Transform[] plumes = new Transform[3];
        readonly Skeleton.Beat cast = new Skeleton.Beat(0.55f, 0.12f, 0.2f, 0.9f), brace = new Skeleton.Beat(0.6f, 0.15f, 0.5f, 0.8f);
        Transform ship, stern, wheel, lens;
        Transform[] rings;
        Skeleton.Float keel;
        Material dark, shell, steel, bone, glass;
        HexBeams beams;
        MirrorVanes vanes;
        float turn, form, formTo, edgeSince, reload, ringAngle;
        bool edge, dead;

        protected override float Uptime => 0.42f;
        protected override bool HullTurns => false;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Kitbash.Job Works(string name, float shade = 0.26f) => Kitbash.Of(name).Paint(Livery.Grey, new Color(shade, shade * 0.98f, shade * 1.15f), 0f);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe(key, sides, line);
        }

        // ---------------------------------------------------------------- the body

        // Everything but the stock hull is built facing the player: outward is a wing's own +x, and its front is at -z.

        protected override void Build()
        {
            Body.Radius = 4.2f;
            dark = Look.Lit(new Color(0.016f, 0.014f, 0.026f));
            shell = Skins.Of(Surface.Plate, new Color(0.1f, 0.088f, 0.14f), 2.2f, 0.04f);
            steel = Skins.Of(Surface.Plate, new Color(0.25f, 0.25f, 0.3f), 0.9f, 0.03f);
            bone = Skins.Of(Surface.Plate, new Color(0.4f, 0.37f, 0.42f), 1.7f, 0.04f);
            glass = Skins.Of(Surface.Plate, new Color(0.6f, 0.6f, 0.7f), 3.4f, 0.1f);
            ship = NewNode("Ship");
            ship.localScale = Vector3.one * Size;
            BuildStern();
            BuildHub();
            BuildLens();
            keel = Bones.Hang(ship, 0.5f, 0.45f);
            keel.Breath = 0.2f; keel.Roll = 1f;
            for (int i = 0; i < Count; i++) BuildIris(i);
            for (int i = 0; i < Dogs; i++) BuildDog(i);
            var lockOn = new EdgeOn(this);
            for (int i = 0; i < Count; i++) { BuildWing(i); Guard(lockOn, wings[i].Part); }
            BuildSecond();
        }

        // The hull runs from its nose, low on one side of the hub, up and away behind it to its engines on the other. Along it is +z in Stern.
        static readonly Vector3 Nose = new Vector3(-3.9f, -1.7f, 1.8f), Aft = new Vector3(0.83f, 0.3f, 0.47f);
        const float Long = 20f;

        /// <summary>The stock hull, its deck rolled toward you; the yoke that holds the hub to its flank; its engines burning; lamps to show it.</summary>
        void BuildStern()
        {
            stern = Joint(ship, "Stern", Nose);
            stern.localRotation = Quaternion.LookRotation(Aft, P(-0.1f, 0.78f, -0.62f));
            if (Kitbash.Real && Fleet.Make(stern, "CraizanStar", 4, Livery.Grey, Long, 1.6f) is Transform stock)
            {
                stock.localRotation = Quaternion.Euler(0f, 180f, 0f);
                stock.localPosition = P(0f, 0f, Long * 0.5f);
                foreach (MeshRenderer r in stock.GetComponentsInChildren<MeshRenderer>()) Look.Fade(r, new Color(4.2f, 3.9f, 5f), Color.white * 1.8f, 0.999f);
            }
            else BuildSpareHull();

            Transform k = Joint(stern, "Fittings", Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = P((i - 1) * 1.55f, i == 1 ? 0.75f : 0f, Long - 1.2f);
                Works("GalacticLeopard_Parts_Thruster", 0.4f).Fill(1.7f, 1.7f, 3.4f).Put(k, at, P(0f, 180f, 0f));
                Bit(k, "Nozzle", Turned("hex nozzle", 14, 0f, 0.62f, 0.5f, 0.86f, 0.62f, 0.82f, 0.3f, 0.5f, 0.1f, 0f), steel, at + P(0f, 0f, 1.5f));
                plumes[i] = Bit(stern, "Plume", Turned("hex plume", 10, 0f, 0.5f, 0.5f, 0.6f, 2f, 0.3f, 4.2f, 0f), Look.Glow(new Color(0.42f, 0.2f, 1f), 1.8f), at + P(0f, 0f, 1.8f));
            }
            // Gun decks and radiators down the back of it, so its length can be read.
            for (int i = 0; i < 4; i++)
            {
                float z = 5.6f + i * 3f, side = i % 2 == 0 ? 1f : -1f;
                Works("Bridge_TurretHexagonal", 0.42f).Fill(1.5f, 0.4f, 1.5f).Put(k, P(side * 1.2f, 0.95f, z));
                Works("GalacticLeopard_Parts_Turret", 0.42f).Fill(1.1f, 0.7f, 1.5f).Put(k, P(side * 1.2f, 1.4f, z - 0.1f), P(0f, 180f - side * 12f, 0f));
                for (int s = -1; s <= 1; s += 2) Bit(k, "Barrel", Turned("hex deck gun", 8, 0f, 0.1f, 1.5f, 0.075f, 1.5f, 0.12f, 1.75f, 0.11f, 1.75f, 0f), steel, P(side * 1.2f + s * 0.22f, 1.45f, z - 0.6f), P(8f, 180f - side * 12f, 0f));
                Of("HyperFalcon_Vents", bone).Fill(1.3f, 0.35f, 1.9f).Put(k, P(-side * 1.3f, 1f, z));
            }
            Kitbash.Join(k);

            // The yoke: four thick beams off the flank, bolted round the back of the hub.
            Transform y = Joint(ship, "Yoke", Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.5f;
                Vector3 hub = Forge.Polar(a, 1.55f, 1.3f), hull = Nose + Aft * (i == 0 || i == 3 ? 7.4f : 2.8f) + P(0f, i < 2 ? 0.7f : -0.7f, 0f);
                Bit(y, "Beam", Foundry.Rod("hex yoke" + i, 8, 0.38f, 0.5f, hub, Vector3.Lerp(hub, hull, 0.45f) + Forge.Polar(a, 0.5f, -0.1f), hull), i % 2 == 0 ? shell : steel);
                Bit(y, "Flange", Turned("hex flange", 10, -0.16f, 0f, -0.16f, 0.5f, 0.16f, 0.56f, 0.2f, 0f), bone, hub);
            }
            Works("SpaceSphinx_MainPipe", 0.34f).Fill(1f, 1f, 3.2f).Put(y, P(1.7f, 1.2f, 1.9f), P(0f, 60f, 0f));
            Kitbash.Join(y);
            Rim.Light(ship, new Color(0.75f, 0.7f, 1f), P(5f, 6f, -3f), 1.1f);
            Rim.Light(ship, new Color(0.55f, 0.3f, 1f), P(12f, 8f, 10f), 0.8f);
        }

        /// <summary>The same lines for a machine without the fleet.</summary>
        void BuildSpareHull()
        {
            Transform h = Joint(stern, "Hull", P(0f, 0f, 0.2f));
            h.localScale = P(1.25f, 1.25f, Long / 14.5f);
            Bit(h, "Spine", Foundry.Hull("hex spine", Rib(-0.2f, 2.6f, 1.9f, 0.5f), Rib(2f, 4.4f, 2.2f, 0.7f), Rib(6f, 5.2f, 1.9f, 0.7f, 0.2f), Rib(10.5f, 3f, 1.5f, 0.5f, 0.3f), Rib(14f, 0.8f, 0.7f, 0.2f, 0.4f)), shell);
            Bit(h, "Crown", Turned("hex crown", 12, 0f, 1.5f, 0.3f, 1.5f, 0.45f, 1.1f, 0.8f, 0.8f, 1f, 0f), steel, P(0f, 1f, 4f), P(-90f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 6; k++)
                    Bit(h, "Rib", Foundry.Rod("hex rib" + s, 6, 0.2f, 0f, P(0f, 0.7f, 0f), P(s * 1.1f, 0.5f, -0.2f), P(s * 1.6f, -0.5f, -0.7f), P(s * 1.3f, -1.7f, -1.3f)), k % 2 == 0 ? bone : steel, P(s * (1.6f + 0.25f * Mathf.Sin(k * 0.6f)), 0f, 1.4f + k * 1.3f));
                Of("CraizanStar_Armor2", shell).Fill(2.4f, 0.6f, 5f).Mirror(s < 0).Put(h, P(s * 1.7f, 0.9f, 5f), P(0f, 180f, s * -14f));
                Works("CraizanStar_Thruster", 0.24f).Fill(1.3f, 1.3f, 4f).Put(h, P(s * 1.9f, -0.2f, 11f), P(0f, 180f, 0f));
            }
            Kitbash.Join(h);
        }

        /// <summary>The hub: a deep barrel in a crown of six bastions, long and short by turns, a lookout on its brow and a ram under its chin;
        /// and the toothed ring the six arms ride on.</summary>
        void BuildHub()
        {
            Transform h = Joint(ship, "Hub", Vector3.zero);
            Bit(h, "Barrel", Turned("hex barrel", 18, -1.4f, 1.18f, -1.95f, 1.3f, -2.1f, 1.42f, -2.1f, 1.6f, -1.75f, 1.74f, -1.05f, 1.78f, -0.95f, 1.5f, 0.35f, 1.5f, 0.5f, 1.95f, 1.3f, 1.85f, 2.4f, 1.2f), shell);
            Bit(h, "Well", Turned("hex well", 18, -1.4f, 1.2f, -0.9f, 1.18f, -0.1f, 1.05f, 0f, 0f), dark);
            Bit(h, "Inner race", Turned("hex inner race", 18, -1.62f, 1.24f, -1.66f, 1.1f, -1.5f, 1.06f, -1.42f, 1.2f), steel);
            Works("Cylinderical_CoreWide", 0.24f).Fill(3.8f, 3.8f, 0.9f).Put(h, P(0f, 0f, 0.95f));
            for (int k = 0; k < Count; k++)
            {
                bool big = k % 2 == 0;
                float deep = big ? 2.5f : 1.55f, tall = big ? 1.5f : 1.2f;
                Transform q = Joint(h, "Bastion", Vector3.zero, P(0f, 0f, (k + 0.5f) * 60f));
                Bit(q, "Block", Foundry.Hull("hex bastion" + big, Rib(-1f - deep, 0.3f, tall * 0.5f, 0.1f, 0f), Rib(-0.7f - deep * 0.8f, 0.62f, tall * 0.85f, 0.16f), Rib(-1.5f, 0.85f, tall, 0.2f), Rib(-0.95f, 0.8f, tall, 0.2f)), big ? shell : steel, P(1.95f, 0f, 0f));
                Of("SpaceExcalibur_Armor_01", bone).Fill(0.3f, tall * 0.8f, deep * 0.95f).Put(q, P(2.4f, 0f, -1.15f - deep * 0.42f), P(0f, 180f, 0f));
                Works("HyperFalcon_Vents", 0.34f).Fill(tall * 0.6f, 0.22f, 0.7f).Put(q, P(1.62f, 0f, -1.75f), P(0f, 0f, 90f));
                for (int s = -1; s <= 1; s += 2)
                {
                    if (big) Bit(q, "Gun port", Turned("hex port", 8, -0.5f, 0f, -0.35f, 0.06f, -0.55f, 0.1f, 0f, 0.13f), steel, P(2f, s * 0.32f, -3.05f));
                    Bit(q, "Bolt", Turned("hex bolt", 6, -0.08f, 0f, -0.08f, 0.08f, 0f, 0.1f), steel, P(1.5f, s * 0.3f, -2.1f));
                }
            }
            // Up is up: what sits on its brow and hangs from its chin keeps it from being a wheel.
            Kitbash.Of("CraizanStar_Bridge").Fill(1.7f, 1.25f, 2.4f).Pivot(0f, -1f, 0f).Paint(Livery.Grey, new Color(0.42f, 0.4f, 0.5f), 0.8f).Put(h, P(0f, 2.05f, -1.9f), P(-6f, 180f, 0f));
            Of("SpaceSphinx_ShieldPlate", shell).Fill(2.3f, 0.4f, 2f).Put(h, P(0f, 2f, -1.7f));
            Of("CraizanStar_Wing2", bone).Fill(0.8f, 2f, 5f).Put(h, P(0f, -2.5f, -2.3f), P(6f, 180f, 180f));
            Bit(h, "Ram step", Foundry.Hull("hex ram step", Rib(-3.2f, 0.4f, 0.4f, 0.1f, 0.1f), Rib(-2.2f, 1f, 0.8f, 0.2f), Rib(-1f, 1.1f, 0.8f, 0.2f)), shell, P(0f, -2.05f, 0f));
            Kitbash.Join(h);
            wheel = Joint(ship, "Slew ring", Vector3.zero);
            Bit(wheel, "Race", Turned("hex race", 36, -0.62f, 1.52f, -0.62f, 1.96f, -0.4f, 2.1f, 0f, 2.1f, 0.2f, 1.96f, 0.2f, 1.52f), steel);
            var tooth = Foundry.Hull("hex tooth", Rib(-0.22f, 0.2f, 0.15f, 0.03f), Rib(0.22f, 0.2f, 0.15f, 0.03f));
            for (int k = 0; k < 48; k++) Bit(wheel, "Tooth", tooth, k % 8 == 0 ? bone : steel, Forge.Polar(k * Tunnel.TwoPi / 48f, 2.16f, -0.2f), P(0f, 0f, k * 7.5f));
            Kitbash.Join(wheel);
        }

        /// <summary>One clear lens deep in the barrel: hexagonal glasses one behind another in a cage, not a ball of light.</summary>
        void BuildLens()
        {
            lens = Joint(ship, "Lens Seat", P(0f, 0f, -0.7f));
            Transform cage = Joint(ship, "Cage", P(0f, 0f, -0.7f));
            for (int k = 0; k < Count; k++)
                Bit(cage, "Prong", Foundry.Rod("hex prong" + k, 6, 0.09f, 0.04f, Forge.Polar(k * Step, 1.18f, 0.5f), Forge.Polar(k * Step, 1.12f, 0f), Forge.Polar(k * Step + 0.12f, 0.92f, -0.42f), Forge.Polar(k * Step + 0.2f, 0.7f, -0.5f)), steel);
            Bit(cage, "Mount", Turned("hex lens mount", 6, 0.3f, 1.12f, 0.1f, 1.12f, 0.05f, 0.98f, 0.3f, 0.9f), steel);
            Kitbash.Join(cage);
            Heart("Lens", 40, Clear, 0.3f);
            Ride(Core, lens);
            Core.T.localScale = Vector3.one * Size;
            rings = new Transform[4];
            for (int k = 0; k < rings.Length; k++)
            {
                float r = 0.92f - k * 0.17f;
                rings[k] = Lamp(Core.T, Turned("hex glass" + k, 6, 0.05f, r - 0.1f, 0f, r, -0.09f, r - 0.05f, -0.05f, r - 0.1f), P(0f, 0f, 0.2f - k * 0.15f));
            }
        }

        /// <summary>One of six leaves over the lens, down inside the barrel: a hooked blade that laps the next, like a camera's, with an edge of
        /// steel and a rib. It is hinged at the wall and stands up out of the way.</summary>
        void BuildIris(int i)
        {
            Transform on = Joint(ship, "Iris", Vector3.zero, P(0f, 0f, i * 60f)), t = Joint(on, "Leaf", P(1.12f, 0f, -1.42f));
            Vector3 At(float u, float v)
            {
                float x = -Mathf.Lerp(1.17f, 0f, u), wide = Mathf.Lerp(0.16f, 0.66f, Mathf.Sqrt(u));
                return P(x, (v - 0.5f) * 2f * wide + 0.3f * Mathf.Sin(u * Mathf.PI), -0.12f * (1f - u) + (v - 0.5f) * 0.2f);
            }
            Bit(t, "Plate", Foundry.Sheet("hex leaf", 8, 4, At, (u, v) => 0.07f), shell);
            Bit(t, "Edge", Foundry.Rod("hex leaf edge", 5, 0.05f, 0.05f, At(0f, 0f), At(0.25f, 0f), At(0.5f, 0f), At(0.75f, 0f), At(1f, 0.05f)), steel, P(0f, 0f, -0.02f));
            Bit(t, "Rib", Foundry.Rod("hex leaf rib", 6, 0.07f, 0.11f, At(0.08f, 0.45f), At(0.4f, 0.45f), At(0.7f, 0.45f), At(1f, 0.5f)), dark, P(0f, 0f, -0.05f));
            Bit(t, "Pin", Turned("hex leaf pin", 8, -0.4f, 0f, -0.4f, 0.1f, 0.4f, 0.1f, 0.4f, 0f), steel, Vector3.zero, P(90f, 0f, 0f));
            Kitbash.Join(t);
            iris[i] = Bones.Bend(t, Vector3.up, -112f, 2f, 1.7f, 0.35f);
        }

        /// <summary>One of three great dogs on the barrel's lip, reaching over the iris to hold it down.</summary>
        void BuildDog(int i)
        {
            Transform on = Joint(ship, "Dog", Vector3.zero, P(0f, 0f, 30f + i * 120f)), t = Joint(on, "Claw", P(1.58f, 0f, -2.2f));
            Of("Cylinderical_Joint", steel).Fill(0.55f, 0.85f, 0.55f).Put(t);
            Bit(t, "Arm", Foundry.Rod("hex dog", 7, 0.24f, 0.09f, P(0.1f, 0f, 0f), P(-0.35f, 0f, -0.36f), P(-0.95f, 0f, -0.2f), P(-1.32f, 0f, 0.42f)), shell);
            Of("SpaceExcalibur_Armor_02", bone).Fill(0.2f, 0.5f, 1f).Put(t, P(-0.45f, 0f, -0.52f), P(0f, 82f, 0f));
            Kitbash.Join(t);
            dogs[i] = Bones.Bend(t, Vector3.up, -125f, 3f, 1.3f, 0.35f);
        }

        void BuildWing(int i)
        {
            Wing w = wings[i] = new Wing { I = i, Hand = i == 0 || i == 1 || i == 5 ? 1f : -1f };
            w.Round = new Skeleton.Spring { At = Held6[i] };
            // The truck that runs on the ring, gripping it front and back.
            w.Sled = Joint(ship, "Truck", Vector3.zero, P(0f, 0f, Held6[i]));
            Works("Bridge_TurretRotator", 0.3f).Fill(1f, 1.3f, 1.2f).Put(w.Sled, P(2.15f, 0f, -0.2f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(w.Sled, "Grip", Foundry.Rod("hex grip", 6, 0.13f, 0.08f, P(2.1f, 0f, -0.75f), P(1.85f, 0f, -0.86f), P(1.62f, 0f, -0.72f)), steel, P(0f, s * 0.3f, 0f));
                Bit(w.Sled, "Ear", Foundry.Rod("hex ear", 7, 0.34f, 0.3f, P(2f, 0f, -0.2f), P(2.3f, 0f, -0.2f), P(2.42f, 0f, -0.2f)), shell, P(0f, s * 0.6f, 0f));
            }

            Transform upper = Joint(w.Sled, "Arm", P(2.42f, 0f, -0.2f)), spar = Joint(upper, "Spar", P(Upper, 0f, 0f));
            Bit(upper, "Knuckle", Turned("hex knuckle", 10, -0.8f, 0f, -0.8f, 0.3f, -0.45f, 0.46f, 0.45f, 0.46f, 0.8f, 0.3f, 0.8f, 0f), steel, Vector3.zero, P(90f, 0f, 0f));
            Of("MeteorMantis_Arm", shell).Fill(1f, 1.15f, Upper + 0.4f).Put(upper, P(Upper * 0.5f, 0f, 0f), P(0f, 90f, 0f));
            Of("SpaceSphinx_ShieldPlate", bone).Fill(1.15f, 0.34f, 1.35f).Put(upper, P(Upper * 0.5f, 0f, -0.6f), P(-90f, 0f, 0f));
            Kitbash.Join(upper, spar);

            // The spar is the lance's own barrel housing; the blades turn round it on two collars.
            Bit(spar, "Knuckle", Turned("hex elbow", 10, -0.62f, 0f, -0.62f, 0.24f, -0.36f, 0.42f, 0.36f, 0.42f, 0.62f, 0.24f, 0.62f, 0f), steel, Vector3.zero, P(90f, 0f, 0f));
            Bit(spar, "Spar", Turned("hex spar", 10, 0f, 0.32f, 0.5f, 0.28f, 1.6f, 0.22f, Spar, 0.17f, Spar, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            for (int k = 0; k < 5; k++) Bit(spar, "Band", Turned("hex band", 10, -0.09f, 0.18f, -0.05f, 0.32f, 0.05f, 0.32f, 0.09f, 0.18f), k % 2 == 0 ? bone : steel, P(0.7f + k * 0.42f, 0f, 0f), P(0f, 90f, 0f));
            Transform mount = Joint(spar, "Lance Mount", P(Spar, 0f, 0f), P(0f, 180f, 0f)), barrel = Joint(mount, "Lance", Vector3.zero);
            Kitbash.Join(spar, mount);
            Works("Bridge_TurretNeck", 0.3f).Fill(0.5f, 0.7f, 0.5f).Put(mount);
            Kitbash.Join(mount, barrel);
            Works("SpaceSphinx_laserGun", 0.32f).Fill(0.85f, 0.6f, 1.4f).Put(barrel, P(0f, 0f, 0.15f));
            Bit(barrel, "Tube", Turned("hex lance", 8, 0.5f, 0f, 0.5f, 0.17f, 1.15f, 0.12f, 1.15f, 0.21f, 1.45f, 0.18f, 1.45f, 0.09f, 1.2f, 0f), steel);
            Kitbash.Join(barrel);
            w.Muzzle = Joint(barrel, "Muzzle", P(0f, 0f, 1.5f));

            w.Root = Bones.Bend(upper, Vector3.up, -55f, 62f, 1.5f, 0.45f);
            w.Elbow = Bones.Bend(spar, Vector3.up, -65f, 78f, 1.9f, 0.4f);
            w.Lance = Bones.Gun(mount, barrel, 65f, 60f, 60f, 260f);
            BuildFan(w, spar);
            Kitbash.Join(w.Sled, upper);
            w.RootRam = Piston(w.Sled, P(2.15f, 0f, 0.62f), upper, P(1f, 0f, 0.5f), 1.2f, 0.16f);
            w.ElbowRam = Piston(upper, P(0.35f, 0f, 0.58f), spar, P(0.6f, 0f, 0.36f), 1.5f, 0.12f);
        }

        /// <summary>The fan of mirror blades, and behind it the light bus they hide while they face you.</summary>
        void BuildFan(Wing w, Transform spar)
        {
            Transform f = w.Fan = Joint(spar, "Fan", P(0.28f, 0f, 0f));
            for (int k = 0; k < 2; k++) Bit(f, "Collar", Turned("hex collar" + k, 10, -0.18f, 0.3f, -0.18f, 0.45f - k * 0.06f, 0.18f, 0.45f - k * 0.06f, 0.18f, 0.3f), bone, P(0.05f + k * 1.5f, 0f, 0f), P(0f, 90f, 0f));
            // The bus: three crystals end to end in an open frame, held off the back of the spar.
            for (int s = -1; s <= 1; s += 2) Bit(f, "Rail", Foundry.Rod("hex rail" + s, 6, 0.075f, 0.06f, P(0.05f, s * 0.18f, 0.3f), P(0.35f, s * 0.34f, 0.6f), P(1.75f, s * 0.3f, 0.6f), P(2.05f, s * 0.12f, 0.26f)), steel);
            for (int k = 0; k < 4; k++) Bit(f, "Clip", Turned("hex clip", 6, -0.05f, 0.27f, -0.05f, 0.4f, 0.05f, 0.4f, 0.05f, 0.27f), k % 3 == 0 ? bone : steel, P(0.36f + k * 0.47f, 0f, 0.6f), P(0f, 90f, 0f));
            w.Seat = Joint(f, "Bus", P(1.07f, 0f, 0.6f));

            for (int j = Blades - 1; j >= 0; j--)
            {
                float length = 3.5f - j * 0.4f, chord = 1.45f - j * 0.12f, sweep = 0.55f + j * 0.16f;
                Transform b = Joint(f, "Blade", P(0.12f, 0f, -0.46f + j * 0.16f));
                string key = $"hex blade {j} {w.Hand}";
                Bit(b, "Back", Foundry.Sheet(key + " back", 10, 4, (u, v) => BladeAt(u, v, length, chord, sweep, w.Hand) + P(0f, 0f, 0.045f), (u, v) => 0.09f), shell);
                Bit(b, "Spine", Foundry.Rod(key + " spine", 6, 0.15f, 0.03f, Along(0f, length, sweep, w.Hand), Along(0.35f, length, sweep, w.Hand), Along(0.7f, length, sweep, w.Hand), Along(1.04f, length, sweep, w.Hand)), bone, P(0f, 0f, 0.16f));
                if (j == 0) Of("CraizanStar_Wing", bone).Fill(0.2f, 0.7f, 2.7f).Mirror(w.Hand < 0f).Put(b, Along(0.42f, length, sweep, w.Hand) + P(0f, -w.Hand * 0.6f, 0.08f), P(0f, 90f, 0f));
                Kitbash.Join(b);
                // Four bevels to a blade, set in from the edge of its backing. Each takes its own shade from the way it faces (Mirror).
                for (int m = 0; m < 4; m++)
                {
                    float u0 = m % 2 == 0 ? 0.05f : 0.5f, u1 = m % 2 == 0 ? 0.485f : 0.94f, v0 = m < 2 ? 0.07f : 0.515f, v1 = m < 2 ? 0.485f : 0.93f;
                    Vector3 At(float u, float v) => BladeAt(Mathf.Lerp(u0, u1, u), Mathf.Lerp(v0, v1, v), length, chord, sweep, w.Hand);
                    Vector3 o = Vector3.Cross(At(0.5f, 1f) - At(0.5f, 0f), At(1f, 0.5f) - At(0f, 0.5f)).normalized;
                    w.Facets.Add(new Facet { Face = Bit(b, "Mirror", Foundry.Sheet(key + " mirror" + m, 5, 2, At, (u, v) => 0.03f), glass).GetComponent<MeshRenderer>(), On = b, Out = o.z > 0f ? -o : o });
                }
                w.Blade[j] = Bones.Bend(b, Vector3.forward * w.Hand, -14f, 60f, 1.6f - j * 0.15f, 0.4f);
                if (j == 1) w.Spare = b;
            }
            Kitbash.Join(f, w.Blade[0].T, w.Blade[1].T, w.Blade[2].T, w.Seat);
            w.Feather = Bones.Bend(f, Vector3.right * w.Hand, -14f, 98f, 1.7f, 0.5f);

            w.Part = WeakPoint("Wing " + (w.I + 1), Held6[w.I] * Mathf.Deg2Rad, 0.3f, 10, Clear, 0.75f, 0f, 1.2f);
            w.Part.Form = 1;
            Ride(w.Part, w.Seat);
            w.Part.T.localScale = Vector3.one * Size;
            for (int k = 0; k < 3; k++) Lamp(w.Part.T, MeshKit.Octa(0.25f, 0.27f, 0.27f), P((k - 1) * 0.47f, 0f, 0f));
        }

        static Vector3 Along(float u, float length, float sweep, float hand) => P(length * u, hand * sweep * u * u, 0.16f * u * u);

        /// <summary>A sickle, broad near the root, with a ridge down its middle that stands toward you.</summary>
        static Vector3 BladeAt(float u, float v, float length, float chord, float sweep, float hand)
        {
            float wide = chord * ((1f - Mathf.Pow(u, 2.4f)) * (0.62f + 1.3f * u * (1f - u)) + 0.03f), off = (v - 0.5f) * wide;
            return Along(u, length, sweep, hand) + P(0f, off, Mathf.Abs(off) * 0.4f - 0.1f * wide);
        }

        /// <summary>A hydraulic ram from one place to another.</summary>
        Transform Piston(Transform on, Vector3 at, Transform to, Vector3 there, float length, float thick)
        {
            Transform barrel = Joint(on, "Ram", at), rod = Joint(to, "Rod", there);
            string key = $"{length} {thick}";
            Bit(barrel, "Barrel", Turned("hex ram " + key, 9, -thick, 0f, -thick, thick, length * 0.6f, thick, length * 0.64f, thick * 1.25f, length * 0.7f, thick * 1.25f, length * 0.7f, 0f), shell);
            Bit(rod, "Rod", Turned("hex rod " + key, 8, -thick, 0f, -thick, thick * 1.1f, thick, thick * 1.1f, thick, thick * 0.55f, length * 0.8f, thick * 0.55f, length * 0.8f, 0f), steel);
            Bones.Push(barrel, rod);
            return barrel;
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            cast.Tick(dt); brace.Tick(dt);
            bool dying = State != St.Fight && State != St.Intro;
            Vector3 mark = PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 17f;
            bool firing = beams != null && !beams.Dead && !dying, casting = vanes != null && !vanes.Dead && !dying;
            if (firing) turn = beams.Base * Mathf.Rad2Deg;
            else if (casting) turn = vanes.Base * Mathf.Rad2Deg;
            form = Mathf.MoveTowards(form, formTo, dt * 1.7f);
            float square = Tunnel.EaseInOut(form);
            reload -= dt;

            if (!dying && Form == 1)
            {
                Vector3 to = ship.InverseTransformPoint(mark);
                keel.Lean = P(Mathf.Clamp(to.y / 8f, -1f, 1f) * 3f + brace.Mix(0f, -5f, 4f), Mathf.Clamp(to.x / 8f, -1f, 1f) * -5f, Mathf.Sin(FightTime * 0.5f) * 2.5f * (1f - square));
                keel.Shift = P(Mathf.Sin(FightTime * 0.37f) * 0.25f, Mathf.Sin(FightTime * 0.29f) * 0.15f, brace.Mix(0f, 0.6f, -0.4f) + cast.Mix(0f, 0.5f, -0.3f));
            }

            float mean = 0f;
            foreach (Wing w in wings)
            {
                int i = w.I;
                w.Round.Tick(Mathf.Lerp(Held6[i], turn + i * 60f, square), 1.7f, 0.8f, dt);
                w.Sled.localRotation = Quaternion.Euler(0f, 0f, w.Round.At);
                mean += w.Round.At / Count;
                if (!w.Part.Alive || dying) continue;
                float breath = Mathf.Sin(FightTime * 1.5f - (i % 3) * 0.6f), low = i >= 4 ? 1f : 0f;
                w.Root.Aim = Mathf.Lerp(-10f - low * 22f + breath * 6f, firing ? 16f : 4f, square) + cast.Mix(0f, -26f, 34f);
                w.Elbow.Aim = Mathf.Lerp(26f + low * 20f + breath * 4f, firing ? 24f : 14f, square) + cast.Mix(0f, -30f, 38f);
                bool open = edge && FightTime - edgeSince > i * 0.11f;
                w.Feather.Aim = open ? 88f + breath * 3f : breath * 5f;
                for (int j = 0; j < Blades; j++) w.Blade[j].Aim = j * Mathf.Lerp(9f, 21f, square) + Mathf.Sin(FightTime * 2.1f - i * 0.7f - j * 0.9f) * 2.2f + cast.Mix(0f, -4f, 9f) * j;
                w.Spare.gameObject.SetActive(reload <= 0f);
                w.Lance.Track(firing ? Tunnel.Ring(beams.AngleOf(i)) : mark);
            }
            wheel.localRotation = Quaternion.Euler(0f, 0f, dying ? ringAngle : ringAngle = mean);

            bool drawn = CoreOpen || Form == 2;        // the crystal stands in the well (RSG-T313)
            for (int i = 0; i < Count; i++)
                if (!iris[i].Limp) iris[i].Aim = drawn ? -104f + Mathf.Sin(FightTime * 2f - i) * 4f : Mathf.Min(0f, -4f + Mathf.Sin(FightTime * 1.3f - i * 1.05f) * 3f - brace.Mix(0f, 0f, 14f));
            for (int k = 0; k < rings.Length; k++) rings[k].localRotation = Quaternion.Euler(0f, 0f, dead ? 0f : FightTime * (CoreOpen ? 34f : 9f) * (k % 2 == 0 ? 1f : -1f) + k * 15f);
            for (int i = 0; i < Dogs; i++)
                if (!dogs[i].Limp) dogs[i].Aim = drawn ? -118f : Mathf.Min(0f, -3f + Mathf.Sin(FightTime * 1.1f - i * 2.1f) * 3f - brace.Mix(0f, -3f, 22f));
            for (int i = 0; i < plumes.Length; i++)
            {
                float burn = dead ? 0f : 0.85f + 0.1f * Mathf.Sin(FightTime * 27f + i * 2f) + 0.3f * Mathf.PerlinNoise(FightTime * 2.3f, i * 4f) + brace.Mix(0f, 0.2f, 0.7f);
                if (Halved && i == 2 && Mathf.PerlinNoise(FightTime * 3f, 9f) > 0.55f) burn *= 0.2f;
                plumes[i].localScale = P(1f, 1f, Mathf.Max(0.01f, burn));
            }
            Mirror();
        }

        /// <summary>What each bevel reflects: a dark hall with two bright shafts across it, looked up by where the bevel throws the eye.
        /// So light runs along the blades as they turn, as it does over real mirrors.</summary>
        void Mirror()
        {
            foreach (Wing w in wings)
                foreach (Facet f in w.Facets)
                {
                    if (f.Face == null) continue;
                    Vector3 n = f.On.TransformDirection(f.Out);
                    Vector3 r = Vector3.forward - 2f * n.z * n;
                    float a = (r.y * 0.9f + r.x * 0.45f - 0.3f) / 0.24f, b = (r.x * 0.9f - r.y * 0.35f + 0.5f) / 0.17f;
                    float shaft = Mathf.Exp(-a * a) + 0.7f * Mathf.Exp(-b * b);
                    Color c = Color.Lerp(new Color(0.07f, 0.055f, 0.13f), new Color(0.3f, 0.27f, 0.44f), 0.5f + 0.5f * r.y) + new Color(0.75f, 0.78f, 0.9f) * shaft;
                    c.a = 1f;
                    Look.Fade(f.Face, c, c * (dead ? 0.02f : 0.16f), 0.999f);
                }
        }

        protected override void OnLit(Part p, bool open)
        {
            if (open && p != Core) AudioHub.I.Play(Sfx.Ping, 0.2f, 0.7f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            if (Form == 2) { SeatGone(p); return; }
            foreach (Wing w in wings)
            {
                if (w.Part != p) continue;
                Vector3 at = w.Seat.position, away = (at - CentrePos).normalized;
                // It goes at the elbow; a heavy stump is left hanging off the ring.
                w.ElbowRam.gameObject.SetActive(false);
                Bones.Shed(w.Elbow.T, away * 6f + Vector3.up * 2f + Vector3.forward * 3f);
                w.Root.Limp = true;
                w.Root.Droop = -34f;
                w.Root.Kick(-160f);
                Effects.I.Burst(at, Clear, 2f, 18, false);
                Effects.I.Debris(at, new Color(0.6f, 0.6f, 0.75f), 8, 0.7f);
                keel.Kick(-away * 2f, P(away.y * -22f, away.x * 22f, w.Hand * 25f));
            }
            Bones.Jolt(1f);
            if (AnyPartAlive) return;
            CoreOpen = true;
            foreach (Skeleton.Hinge h in dogs) h.Kick(-200f);
            foreach (Skeleton.Hinge h in iris) h.Kick(-240f);
            AudioHub.I.Play(Sfx.Warning, 0.7f, 1.4f);
            Juice.I.Shake(0.4f);
        }

        /// <summary>Half gone: a dog is broken off its pin, two leaves of the iris hang ajar, and the hull rolls more than it means to.</summary>
        protected override void OnHalved()
        {
            iris[4].Limp = iris[5].Limp = true;
            dogs[1].Limp = true; dogs[1].Droop = -76f;
            iris[4].Droop = -34f; iris[5].Droop = -52f;
            Effects.I.Burst(iris[5].T.position, Beam, 1.8f, 16, false);
            keel.Roll = 2.6f;
            Bones.Jolt(1.5f);
        }

        // ---------------------------------------------------------------- what it does

        float AngleOf(int i) => turn * Mathf.Deg2Rad + i * Step;

        /// <summary>Where wing i's fire comes from: its lance, or the lip of the hub once it is gone.</summary>
        Vector3 From(int i)
        {
            Wing w = wings[i];
            return w.Part.Alive ? w.Muzzle.position : ship.TransformPoint(Forge.Polar(w.Round.At * Mathf.Deg2Rad, 2.3f, -2.4f));
        }

        /// <summary>Hand it to the game, which moves it, judges it and clears it away; then see it out, but never for longer than it can last.</summary>
        IEnumerator See(Hazard h, float longest)
        {
            for (float t = 0f; t < longest && h != null && !h.Dead; t += Time.deltaTime) yield return null;
            if (h != null && !h.Dead) h.Remove();
        }

        void Edge(bool on) { if (edge == on) return; edge = on; edgeSince = FightTime; AudioHub.I.Play(Sfx.Roll, 0.35f, on ? 1.5f : 1.2f); }

        /// <summary>All six swing to their places in the hexagon: the sign that it is about to do something.</summary>
        IEnumerator Square(float at)
        {
            turn = at;
            formTo = 1f;
            yield return Wait(0.85f);
        }

        /// <summary>Back to rest, by the short way round.</summary>
        void Ease()
        {
            formTo = 0f;
            float whole = Mathf.Round(turn / 360f) * 360f;
            turn -= whole;
            foreach (Wing w in wings) w.Round.At -= whole;
        }

        void Shoot(int i, float angle, float speed)
        {
            Vector3 from = From(i);
            if (wings[i].Part.Alive) wings[i].Lance.Fire(0.16f);
            G.Shots.FireEnemy(from, angle, speed, 1f);
        }

        /// <summary>Six arms of shots, one along each wing, bending as the ring turns: go round with them.</summary>
        IEnumerator Arms(int pulses, float bend, float gap, float speed)
        {
            for (int n = 0; n < pulses; n++)
            {
                for (int i = 0; i < Count; i++) Shoot(i, AngleOf(i), speed);
                for (float t = 0f; t < gap; t += Time.deltaTime) { turn += bend * Mathf.Rad2Deg * Time.deltaTime / gap; yield return null; }
            }
        }

        /// <summary>Six fans at once, then the wings step half a place round and do it again: where it was safe, it won't be.</summary>
        IEnumerator Swap(int times)
        {
            for (int n = 0; n < times; n++)
            {
                for (int i = 0; i < Count; i++) for (int s = -1; s <= 1; s++) Shoot(i, AngleOf(i) + s * 0.12f, 13f);
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.8f + n * 0.12f);
                turn += n % 2 == 0 ? 30f : -30f;
                yield return Wait(0.78f);
            }
        }

        IEnumerator Beams()
        {
            Edge(false);
            brace.Go();
            Warn();
            // It starts with you in the middle of a gap.
            float near = PlayerReady ? G.Player.Angle * Mathf.Rad2Deg - 30f : 0f;
            yield return Square(turn + Mathf.DeltaAngle(turn * Count, near * Count) / Count);
            beams = HexBeams.Create(G.HazardRoot, turn * Mathf.Deg2Rad, (Random.value < 0.5f ? 1f : -1f) * (Halved ? 1.1f : 0.85f), Halved ? 3 : 2, this, From, Beam);
            G.AddHazard(beams);
            yield return See(beams, beams.Lasts + 1f);
        }

        /// <summary>Every wing left throws a blade, which stands on the ring and goes round it; then one half of every gap is shot at, then the other.</summary>
        IEnumerator Cast()
        {
            Edge(false);
            float near = PlayerReady ? G.Player.Angle * Mathf.Rad2Deg - 30f : 0f;
            yield return Square(turn + Mathf.DeltaAngle(turn * Count, near * Count) / Count);
            cast.Go();
            yield return Wait(0.67f);
            var thrown = new List<int>();
            foreach (Wing w in wings) if (w.Part.Alive) thrown.Add(w.I);
            reload = 3.2f;
            AudioHub.I.Play(Sfx.Boom, 0.6f, 1.3f);
            float hold = Halved ? 5.6f : 4.8f;
            vanes = MirrorVanes.Create(G.HazardRoot, Z - 2f, turn * Mathf.Deg2Rad, thrown, (Random.value < 0.5f ? 1f : -1f) * (Halved ? 0.7f : 0.55f), 1.3f, hold);
            G.AddHazard(vanes);
            yield return Wait(1.5f);
            const float speed = 15f;
            for (int n = 0; n < (Halved ? 5 : 4) && vanes != null && !vanes.Dead; n++)
            {
                float then = vanes.BaseIn(Vector3.Distance(From(0), Tunnel.Ring(AngleOf(0))) / speed), side = n % 2 == 0 ? 1f : -1f;
                for (int i = 0; i < Count; i++) for (int s = 0; s < 2; s++) Shoot(i, then + (i + 0.5f) * Step + side * (0.1f + s * 0.12f), speed);
                yield return Wait(0.85f);
            }
            yield return See(vanes, vanes == null ? 0f : vanes.Lasts);
        }

        IEnumerator Rest(float seconds) { Ease(); Edge(true); yield return Wait(seconds); }

        protected override IEnumerator Round()
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            Edge(true);
            yield return Square(Random.Range(-20f, 20f));
            yield return Arms(Halved ? 12 : 9, 0.11f * way, 0.17f, 14f);
            yield return Wait(0.4f);
            yield return Arms(9, -0.13f * way, 0.16f, 15f);
            yield return Wait(0.6f);
            yield return Swap(Halved ? 5 : 3);
            yield return Beams();
            yield return Rest(2f);
            if (!AnyPartAlive) yield break;
            yield return Cast();
            yield return Rest(1.8f);
        }

        /// <summary>It gathers itself: the wings snap square, the sprung iris blows open and shut, and it swaps faster than before.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.7f);
            brace.Go();
            Edge(true);
            yield return Square(0f);
            Juice.I.Shake(0.4f);
            yield return Swap(6);
            yield return Wait(0.5f);
        }

        /// <summary>Six explosions, all the same explosion, one to a wing; the hull drops away behind; and then the hub alone, dark, turning.</summary>
        protected override IEnumerator Die()
        {
            if (beams != null && !beams.Dead) beams.Remove();
            if (vanes != null && !vanes.Dead) vanes.Remove();
            if (Form == 2) yield return Shattered(); else Ease();
            foreach (Skeleton.Hinge h in dogs) { h.Limp = true; h.Droop = -90f; }
            foreach (Skeleton.Hinge h in iris) { h.Limp = true; h.Droop = -70f; }
            yield return Wait(0.5f);
            foreach (Wing w in wings)
            {
                Vector3 at = w.Sled.TransformPoint(P(2.9f, 0f, -0.3f)), away = (at - CentrePos).normalized;
                Effects.I.Burst(at, Clear, 2.6f, 22, false);
                Effects.I.Debris(at, new Color(0.3f, 0.3f, 0.38f), 6, 0.8f);
                AudioHub.I.Play(Sfx.Boom, 0.8f, 1f);
                Juice.I.Shake(0.3f);
                keel.Kick(-away * 2.5f, P(away.y * -16f, away.x * 16f, 0f));
                w.RootRam.gameObject.SetActive(false);
                Bones.Shed(w.Root.T, away * 6f + Vector3.forward * 2f);
                yield return Wait(0.32f);
            }
            Bones.Shed(stern, P(3f, -1f, 7f));
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.6f);
            dead = true;
            keel.Lean = P(20f, 34f, 0f); keel.Shift = Vector3.zero;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                keel.Lean = P(20f, 34f + t * 30f, t * 55f);
                yield return null;
            }
            Blast(5f);
        }
    }

    /// <summary>
    /// The Hexarch's six beams (RSG-T244), one from each lance, evenly round the ring. They turn together; then they go out, the wings step half
    /// a place round while thin lines blink where they will strike, and they light again and turn the other way. They are light: a roll goes through.
    /// </summary>
    public sealed class HexBeams : Standing
    {
        const float Half = 0.075f, On = 2.1f, Off = 1f, Ease = 0.5f, Step = Tunnel.TwoPi / 6f, Wide = 0.5f;
        readonly Transform[] beams = new Transform[6], rings = new Transform[12];
        Boss owner;
        System.Func<int, Vector3> source;
        float from, rate;
        bool was;
        Color color;

        public static HexBeams Create(Transform parent, float from, float rate, int times, Boss owner, System.Func<int, Vector3> source, Color color)
        {
            HexBeams b = New<HexBeams>(parent, "Six Beams", 1.2f, times * On + (times - 1) * Off, false);
            b.from = from; b.rate = rate; b.owner = owner; b.source = source; b.color = color;
            Mesh beam = Foundry.Lathe("hex beam", 10, new Vector2(0f, 0f), new Vector2(0f, 0.6f), new Vector2(0.02f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            Mesh ring = Foundry.Lathe("hex beam ring", 6, new Vector2(-0.5f, 0.7f), new Vector2(0f, 1f), new Vector2(0.5f, 0.7f));
            for (int i = 0; i < 6; i++) b.beams[i] = MeshKit.Child(b.transform, "Beam", beam, Look.Glow(color, 2.3f), Vector3.zero, Vector3.zero).transform;
            for (int k = 0; k < b.rings.Length; k++) b.rings[k] = MeshKit.Child(b.transform, "Pulse", ring, Look.Glow(new Color(0.8f, 0.75f, 1f), 1.9f), Vector3.zero, Vector3.zero).transform;
            b.Draw(0f);
            return b;
        }

        /// <summary>Which turn of it this is, and how far in; past On they are out.</summary>
        void At(float at, out int n, out float into)
        {
            float run = Mathf.Clamp(at - WarnTime, 0f, Hold - 0.001f);     // stops short of the end, so a dying beam doesn't step on
            n = Mathf.FloorToInt(run / (On + Off));
            into = run - n * (On + Off);
        }

        /// <summary>The angle of the first beam; it gathers speed over the first half second of each turn. half: where it is stepping to.</summary>
        float BaseAt(float at, bool half = false)
        {
            At(at, out int n, out float into);
            const float turn = On - Ease * 0.5f;
            float a = from;
            for (int k = 0; k < n; k++) a += (k % 2 == 0 ? rate : -rate) * turn + Step * 0.5f;
            float u = Mathf.Min(into, On);
            a += (n % 2 == 0 ? rate : -rate) * (u < Ease ? u * u / (2f * Ease) : u - Ease * 0.5f);
            if (into > On) a += Step * 0.5f * (half ? 1f : Tunnel.EaseInOut(Mathf.Clamp01((into - On) / (Off * 0.6f))));
            return a;
        }

        /// <summary>From being made to being gone.</summary>
        public float Lasts => LiveTo + Leave;

        bool Lit(float at) { At(at, out _, out float into); return into <= On; }

        public float Base => BaseAt(Age);
        public float AngleOf(int i) => Base + i * Step;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (Dead || r < 0.8f || r > 1.2f || !Lit(at)) return false;
            float a = Mathf.Repeat(Mathf.Atan2(p.y, p.x) - BaseAt(at) + Step * 0.5f, Step) - Step * 0.5f;
            return Mathf.Abs(a) < Half + wide;
        }

        /// <summary>The middle of the nearest gap, as it will be when they light again if they are out.</summary>
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float middle = BaseAt(Age + 0.12f, true) + Step * 0.5f;
            return Tunnel.Wrap(middle + Mathf.Round(Tunnel.Delta(middle, angle) / Step) * Step);
        }

        protected override void Draw(float dt)
        {
            if (owner == null || owner.State != Boss.St.Fight) { Remove(); return; }        // no beam without the ship it comes from
            bool lit = Live && Lit(Age), coming = Age < WarnTime || (Live && !lit);
            if (lit && !was && Age > WarnTime + On) { AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.7f); Juice.I.Shake(0.25f); }
            if (!lit && was && Live) AudioHub.I.Play(Sfx.Warning, 0.5f, 1.6f);
            was = lit;
            float b = BaseAt(Age, true);
            for (int i = 0; i < 6; i++)
            {
                Vector3 a = source(i), to = Tunnel.Ring(b + i * Step), d = to - a;
                float w = lit ? Wide * (0.92f + 0.08f * Mathf.Sin(Age * 41f + i)) : coming ? (Mathf.Repeat(Age * 8f, 1f) < 0.55f ? 0.08f : 0.03f) : Wide * (1f - Left01);
                beams[i].position = a;
                beams[i].rotation = Quaternion.LookRotation(d);
                beams[i].localScale = new Vector3(w, w, d.magnitude * 1.25f);
                for (int k = 0; k < 2; k++)
                {
                    Transform r = rings[i * 2 + k];
                    r.gameObject.SetActive(lit);
                    r.position = a + d * Mathf.Repeat(Age * 1.7f + k * 0.5f, 1f);
                    r.rotation = beams[i].rotation;
                    r.localScale = new Vector3(w * 1.35f, w * 1.35f, 0.3f);
                }
                if (lit && Random.value < dt * 12f) Effects.I.Sparks(to, color, 2);
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.5f); Juice.I.Shake(0.3f); }
    }

    /// <summary>The Hexarch's thrown blades (RSG-T244): each wing's middle mirror, standing across the ring like a spoke. They come up out of the
    /// deep, bite, and go round together. Solid.</summary>
    public sealed class MirrorVanes : Standing
    {
        const float Half = 0.12f, Step = Tunnel.TwoPi / 6f, Ease = 0.8f, In = 0.76f, Out = 1.28f;
        readonly List<int> places = new List<int>();
        readonly List<Transform> nodes = new List<Transform>();
        readonly List<MeshRenderer> marks = new List<MeshRenderer>();
        Transform model;
        float from, rate, fromZ;

        /// <summary>places: which of the six are there.</summary>
        public static MirrorVanes Create(Transform parent, float fromZ, float from, List<int> places, float rate, float warn, float hold)
        {
            MirrorVanes v = New<MirrorVanes>(parent, "Mirror Blade", warn, hold, true);
            v.from = from; v.rate = rate; v.fromZ = fromZ;
            v.places.AddRange(places);
            v.model = Smith.Node(v.transform, "Model", Vector3.zero);
            Material back = Skins.Grown(Surface.Plate, new Color(0.13f, 0.115f, 0.18f), 0.25f, 0.04f), bone = Skins.Grown(Surface.Plate, new Color(0.42f, 0.39f, 0.45f), 0.2f, 0.05f);
            Material bright = Skins.Grown(Surface.Plate, new Color(0.8f, 0.8f, 0.95f), 0.5f, 0.3f), dim = Skins.Grown(Surface.Plate, new Color(0.3f, 0.27f, 0.46f), 0.5f, 0.12f);
            foreach (int i in places)
            {
                Transform n = Smith.Node(v.model, "Blade", Vector3.zero);
                // Its own +x points outward; as wide at each radius as the slice it shuts.
                Vector3 At(float u, float side, float grow)
                {
                    float r = Mathf.Lerp(In, Out, u), wide = r * Mathf.Tan(Half) * Mathf.Lerp(0.72f, 1f, Mathf.Sin(u * Mathf.PI)) * grow;
                    return new Vector3(r, side * wide, Mathf.Abs(side) * 0.05f - 0.03f);
                }
                MeshKit.Child(n, "Back", Foundry.Sheet("hex vane back", 6, 4, (u, w) => At(u, w * 2f - 1f, 1f) + new Vector3(0f, 0f, 0.012f), (u, w) => 0.035f), back, Vector3.zero, Vector3.zero);
                for (int m = 0; m < 4; m++)
                {
                    float u0 = m % 2 == 0 ? 0.05f : 0.52f, s0 = m < 2 ? -0.9f : 0.04f;
                    MeshKit.Child(n, "Mirror", Foundry.Sheet("hex vane mirror" + m, 3, 1, (u, w) => At(u0 + u * 0.43f, s0 + w * 0.86f, 1f), (u, w) => 0.008f), m == 1 || m == 2 ? bright : dim, Vector3.zero, Vector3.zero);
                }
                MeshKit.Child(n, "Spine", Foundry.Rod("hex vane spine", 6, 0.022f, 0.012f, new Vector3(In - 0.06f, 0f, 0.05f), new Vector3(1f, 0f, 0.06f), new Vector3(Out + 0.04f, 0f, 0.05f)), bone, Vector3.zero, Vector3.zero);
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(n, "Claw", Foundry.Rod("hex vane claw" + s, 5, 0.02f, 0.004f, new Vector3(Out - 0.06f, s * 0.05f, 0.03f), new Vector3(Out + 0.02f, s * 0.1f, 0.02f), new Vector3(Out + 0.05f, s * 0.06f, -0.02f)), bone, Vector3.zero, Vector3.zero);
                Kitbash.Join(n);
                v.nodes.Add(n);
                v.marks.Add(Mark(v.transform, from + i * Step, Half));
            }
            v.Draw(0f);
            return v;
        }

        float BaseAt(float at)
        {
            float run = Mathf.Clamp(at - WarnTime, 0f, Hold);
            return from + rate * (run < Ease ? run * run / (2f * Ease) : run - Ease * 0.5f);
        }

        /// <summary>From being made to being gone.</summary>
        public float Lasts => LiveTo + Leave;

        /// <summary>The angle of the first place, now or some seconds on.</summary>
        public float Base => BaseAt(Age);
        public float BaseIn(float seconds) => BaseAt(Age + seconds);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (r < In - hull || r > Out + hull) return false;
            foreach (int i in places) if (Mathf.Abs(Tunnel.Delta(BaseAt(at) + i * Step, a)) < Half + wide) return true;
            return false;
        }

        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float middle = BaseAt(Age + 0.12f) + Step * 0.5f;
            return Tunnel.Wrap(middle + Mathf.Round(Tunnel.Delta(middle, angle) / Step) * Step);
        }

        protected override void Draw(float dt)
        {
            Carry(model, fromZ);
            float b = BaseAt(Age), roll = (1f - Tunnel.EaseOut(Warned01)) * 300f;
            for (int k = 0; k < nodes.Count; k++)
            {
                // Each spins about its own length as it comes, and is flat across the ring well before it bites.
                nodes[k].localRotation = Forge.Turn((b + places[k] * Step) * Mathf.Rad2Deg) * Quaternion.Euler(roll, 0f, 0f);
                marks[k].enabled = Age < WarnTime && Blink;
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 0.9f, 0.7f); Juice.I.Shake(0.3f); }
    }
}
