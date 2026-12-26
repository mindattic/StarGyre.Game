using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 29 (RSG-T62, rebuilt in RSG-T204): THE BLACK TIDE, a fleet tanker driven bow-on by the living oil that has filled her. Ropes of
    /// it haul at the hull by turns and hold the bridge in their grip. Five deck cannon along the low arc lob shot and burning drums; a drum
    /// can be shot down before it lands. With the cannon gone the shutters fall off the bridge and what is inside is open to fire. She goes
    /// up in a pillar of smoke, and the level's next step is the climb through it.
    /// </summary>
    public sealed class OilTanker : KitBoss
    {
        static readonly Color Alive = new Color(0.55f, 1f, 0.32f), Fire = new Color(1f, 0.5f, 0.14f);
        // Where the cannon stand: angles along the low arc, each pushed out so that all five are at deck height.
        static readonly float[] Bearings = { -145f, -118f, -90f, -62f, -35f };
        const float DeckY = -5.6f, PortOut = 2.75f;
        const int Slats = 7, Ports = 16, Links = 9;

        sealed class Cannon
        {
            public Part Part;
            public Skeleton.Turret Gun;
            public Transform Seat, Muzzle;
            public Vector3 At;
            public float Laid;
            public bool Gone;
        }

        /// <summary>A rope of oil from somewhere below to a place on the hull. It hangs slack, then hauls.</summary>
        sealed class Rope
        {
            public Transform From, To;
            public Transform[] Link;
            public Vector3 Slack;
            public float Thick, Hauling;
            public Skeleton.Spring Taut;
        }

        readonly Cannon[] cannon = new Cannon[Bearings.Length];
        readonly Transform[] slats = new Transform[Slats];
        readonly MeshRenderer[] ports = new MeshRenderer[Ports];
        readonly List<Rope> ropes = new List<Rope>();
        readonly List<SoftJet> fires = new List<SoftJet>();
        readonly List<TankerLob> lobs = new List<TankerLob>(16);
        readonly Skeleton.Hinge[] nozzles = new Skeleton.Hinge[2];
        TankerSmoke smoke;
        SweptBeam jet;
        Skeleton.Float frame, seething;
        Transform body, backlight, seat, spout;
        Material hull, red, steel, dark, oil, portLit, portDark;
        float burn = 0.7f, haulIn = 1f, dropIn;
        int dropped, haul, cycle;

        public override float Z => 24f;
        protected override float Uptime => 0.55f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the ship

        protected override void Build()
        {
            Body.Radius = 4f;
            hull = Skins.Of(Surface.Plate, new Color(0.34f, 0.24f, 0.18f), 2.2f, 0.04f);
            red = Skins.Of(Surface.Plate, new Color(0.4f, 0.13f, 0.09f), 1.8f, 0.04f);
            steel = Skins.Of(Surface.Plate, new Color(0.42f, 0.41f, 0.4f), 1.1f, 0.04f);
            dark = Skins.Of(Surface.Plate, new Color(0.13f, 0.12f, 0.12f), 1.3f, 0.03f);
            oil = Skins.Of(Surface.Hide, new Color(0.055f, 0.05f, 0.075f), 1.2f, 0.02f);
            portLit = Look.Glow(Fire, 2.4f); portDark = Look.Lit(new Color(0.05f, 0.05f, 0.05f));
            backlight = Around.Backlight(NewNode("Light"), new Color(0.95f, 0.42f, 0.2f), 0.42f, R * 5.4f);

            body = NewNode("Tanker");
            // Her flight deck is the cargo deck: long, flat, and just under the cannon.
            Transform ship = Slipway.Warship(body, "VoidWhale", 0, 66.8f, new Vector3(17f, 8f, 66f), new Color(3.4f, 2.6f, 2.1f), hull, red);
            ship.localPosition = new Vector3(0.9f, -7.4f, 26.6f);
            BuildDeck();
            BuildBridge();
            frame = Bones.Hang(body, 0.32f, 0.7f);
            frame.Breath = 0.2f; frame.Roll = 0.9f;
            for (int i = 0; i < cannon.Length; i++) BuildCannon(i);
            for (int s = -1; s <= 1; s += 2)
            {
                AddRope(new Vector3(s * 13f, -14f, -9f), new Vector3(s * 4.8f, -6.4f, -3f), new Vector3(s * 0.6f, -3.4f, 0f), 0.5f);
                AddRope(new Vector3(s * 17f, -11f, -4f), new Vector3(s * 7f, -7.4f, 1f), new Vector3(0f, -3f, 0f), 0.42f);
                AddRope(new Vector3(s * 14f, -15f, 5f), new Vector3(s * 6.4f, -6.2f, 9f), new Vector3(s * 1f, -2.4f, 0f), 0.38f);
                AddRope(new Vector3(s * 4.9f, -5.7f, 2.4f), new Vector3(s * 2.9f, 5f, 4.6f), new Vector3(s * 2.2f, 0.4f, -1.4f), 0.34f);
            }
            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f;
                fires.Add(new SoftJet(body, new Vector3(s * (3.6f + (i * 1.7f) % 3f), DeckY + 0.4f, 7f + i * 3.4f), new Vector3(s * 0.25f, 1f, 0.1f), 1.7f + 0.3f * (i % 3), 4.2f + i % 3, Fire, 0.8f));
            }
            smoke = TankerSmoke.Create(NewNode("Smoke"), new Vector3(-5.2f, 9f, 17f), new Vector3(5.2f, 9f, 17f));
            SpinSpeed = 0f;
        }

        /// <summary>The cargo deck ahead of the bridge: armoured tank tops, pipe runs, the stem, gun platforms out over the sides, and oil spilling over all of it.</summary>
        void BuildDeck()
        {
            Transform t = Slipway.Joint(body, "Deck");
            Slipway.Bit(t, "Bow deck", Foundry.Hull("tanker bow", Slipway.Rib(-6f, 5.5f, 0.7f, 0.2f), Slipway.Rib(-3f, 11.5f, 1.1f, 0.3f), Slipway.Rib(6f, 14f, 1.1f, 0.3f), Slipway.Rib(24f, 14f, 1.1f, 0.3f)), hull, new Vector3(0f, DeckY - 0.75f, 0f));
            Slipway.Bit(t, "Stem", Foundry.Hull("tanker stem", Slipway.Rib(-6.4f, 1.2f, 6f, 0.3f, -0.6f), Slipway.Rib(-3f, 5f, 7.4f, 1.2f), Slipway.Rib(3f, 9f, 7.6f, 1.8f)), red, new Vector3(0f, DeckY - 4.6f, 0f));
            Slipway.Of("SpaceExcalibur_Armor_02", steel).Fill(1f, 4f, 3f).Put(t, new Vector3(-1.9f, DeckY - 3.8f, -4.6f), new Vector3(0f, -28f, 0f));
            Slipway.Of("SpaceExcalibur_Armor_02", steel).Fill(1f, 4f, 3f).Mirror().Put(t, new Vector3(1.9f, DeckY - 3.8f, -4.6f), new Vector3(0f, 28f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 5; k++)
                {
                    Transform tank = Slipway.Joint(t, "Tank", new Vector3(s * (k < 1 ? 2.7f : 5.4f), DeckY + 0.1f, 1.2f + k * 3.9f));
                    Slipway.Bit(tank, "Dome", Slipway.Turned("tanker dome", 16, 0f, 0f, 0f, 0.5f, 0.25f, 1f, 0.75f, 1.35f, 0.95f, 1.35f, 0.95f, 0f), k % 2 == 0 ? hull : red, new Vector3(0f, 0.8f, 0f), new Vector3(90f, 0f, 0f));
                    Slipway.Works("Storage_Hinge", 0.4f).Fill(0.6f, 0.4f, 0.6f).Put(tank, new Vector3(0f, 0.85f, 0f));
                    Slipway.Works("VoidWhale_Parts_Bend", 0.4f).Fill(0.5f, 0.6f, 0.9f).Put(tank, new Vector3(-s * 1.3f, 0.2f, 0.3f), new Vector3(0f, s * 90f, 0f));
                }
                for (int k = 0; k < 3; k++) Slipway.Bit(t, "Pipe", Foundry.Rod("tanker pipe", 7, 0.17f, 0.17f, new Vector3(0f, 0f, -2.4f), new Vector3(0f, 0.12f, 3f), new Vector3(0f, 0f, 22f)), k == 1 ? red : steel, new Vector3(s * (3.6f + k * 0.45f), DeckY + 0.1f, 0f));
                Slipway.Bit(t, "Rail", Foundry.Rod("tanker rail" + s, 5, 0.07f, 0.07f, new Vector3(s * 2.6f, 0.6f, -5.6f), new Vector3(s * 5.6f, 0.6f, -2.8f), new Vector3(s * 7f, 0.6f, 6f), new Vector3(s * 7f, 0.6f, 20f)), steel, new Vector3(0f, DeckY, 0f));
                // Platforms for the outer guns.
                Slipway.Bit(t, "Platform", Foundry.Hull("tanker platform", Slipway.Rib(-1.8f, 3.4f, 0.5f, 0.2f), Slipway.Rib(0f, 4.4f, 0.8f, 0.3f), Slipway.Rib(3f, 4.6f, 1f, 0.3f)), dark, new Vector3(s * 7.4f, DeckY - 0.75f, -1f));
                for (int k = 0; k < 2; k++) Slipway.Bit(t, "Strut", Foundry.Rod("tanker strut" + s + k, 6, 0.22f, 0.16f, new Vector3(s * 8.4f, DeckY - 1f, k * 1.8f), new Vector3(s * 5.4f, DeckY - 4.4f, 0.6f + k * 1.8f)), steel);
                Slipway.Works("Bridge_Truss", 0.4f).Fill(0.5f, 3.4f, 0.5f).Pivot(0f, -1f, 0f).Put(t, new Vector3(s * 5.8f, DeckY, -1.8f));
                Slipway.Works("VoidWhale_Parts_Cylinder", 0.38f).Fill(1f, 1f, 0.6f).Put(t, new Vector3(s * 1.9f, DeckY - 2f, -5.1f), new Vector3(0f, s * 30f, 0f));
            }
            // Where it has come over the side.
            for (int i = 0; i < 9; i++)
            {
                float x = -4.6f + i * 1.15f, z = -3.1f - 2.6f * Mathf.Clamp01(1f - Mathf.Abs(x) / 5f), fall = 1.6f + 2.4f * Mathf.Repeat(i * 0.618f, 1f);
                Slipway.Bit(t, "Spill", Foundry.Rod("tanker spill" + i, 7, 0.5f, 0.12f, new Vector3(x * 0.8f, 0.12f, z + 1.6f), new Vector3(x, 0.02f, z - 0.05f), new Vector3(x * 1.02f, -fall * 0.5f, z - 0.15f), new Vector3(x, -fall, z + 0.2f)), oil, new Vector3(0f, DeckY - 0.1f, 0f));
            }
            Kitbash.Join(t);
        }

        /// <summary>The bridge: an armoured tower with a broad visor above, a strongroom face below it, and louvres over what has got in.</summary>
        void BuildBridge()
        {
            Transform t = Slipway.Joint(body, "Bridge");
            Slipway.Bit(t, "Foot", Foundry.Hull("tanker tower foot", Slipway.Rib(3.2f, 7f, 3.4f, 0.5f), Slipway.Rib(4.4f, 8.6f, 3.6f, 0.6f), Slipway.Rib(13f, 8f, 3.4f, 0.6f)), hull, new Vector3(0f, -4f, 0f));
            Slipway.Bit(t, "Tower", Foundry.Hull("tanker tower", Slipway.Rib(4.6f, 6.4f, 6f, 0.7f), Slipway.Rib(5.6f, 7.2f, 6.6f, 0.8f), Slipway.Rib(11f, 6.4f, 6f, 0.7f)), hull, new Vector3(0f, 0.1f, 0f));
            Slipway.Bit(t, "Decks", Foundry.Hull("tanker decks", Slipway.Rib(4.5f, 7.3f, 0.6f, 0.1f), Slipway.Rib(10f, 7f, 0.6f, 0.1f)), Skins.Of(Surface.Windows, new Color(0.12f, 0.11f, 0.1f), 1.2f, 0.05f, new Color(1f, 0.7f, 0.35f) * 1.4f), new Vector3(0f, 3.05f, 0f));
            Slipway.Of("Bridge_Cockpit", hull).Fill(6.6f, 2.4f, 4f).Put(t, new Vector3(0f, 4.5f, 6f), Fitter.Back);
            for (int s = -1; s <= 1; s += 2)
            {
                Slipway.Bit(t, "Wing", Foundry.Hull("tanker bridge wing", Slipway.Rib(4.8f, 3.4f, 0.4f, 0.1f), Slipway.Rib(7.4f, 4.2f, 0.7f, 0.2f)), steel, new Vector3(s * 4.9f, 3.9f, 0f), new Vector3(0f, 0f, s * 4f));
                Slipway.Of("SpaceExcalibur_Armor_02", red).Fill(0.6f, 5f, 3.6f).Mirror(s < 0).Put(t, new Vector3(s * 3.8f, 0f, 6f));
                Slipway.Works("HyperFalcon_Vents", 0.36f).Fill(1.3f, 0.5f, 1f).Put(t, new Vector3(s * 2.7f, -3.6f, 3.3f), new Vector3(90f, 0f, 0f));
                // Stacks.
                Slipway.Bit(t, "Stack", Slipway.Turned("tanker stack", 14, 0f, 1.5f, 3f, 1.35f, 9.4f, 1.2f, 9.8f, 1.45f, 12.4f, 1.45f, 12.6f, 1.3f, 12.6f, 1.05f, 11f, 1f), dark, new Vector3(s * 5.2f, -3.6f, 17f), new Vector3(-90f, 0f, 0f));
                Slipway.Bit(t, "Stack band", Slipway.Turned("tanker stack band", 14, 10.2f, 1.45f, 10.25f, 1.52f, 11.3f, 1.52f, 11.35f, 1.45f), red, new Vector3(s * 5.2f, -3.6f, 17f), new Vector3(-90f, 0f, 0f));
            }
            Slipway.Works("Bridge_Truss", 0.5f).Fill(0.5f, 4.4f, 0.5f).Pivot(0f, -1f, 0f).Put(t, new Vector3(0.6f, 5.6f, 7.4f));
            Slipway.Works("Bridge_Dish", 0.5f).Fit(1.8f).Put(t, new Vector3(-1.6f, 6.4f, 7f), new Vector3(-24f, 200f, 0f));
            // The strongroom: a heavy round frame with a ring of ports in it.
            Slipway.Bit(t, "Frame", Slipway.Turned("tanker frame", 28, 5.4f, 1.9f, 3.6f, 2f, 3.3f, 2.2f, 3.2f, 2.9f, 3.5f, 3.2f, 5f, 3.3f), steel);
            Slipway.Bit(t, "Well", Slipway.Turned("tanker well", 20, 5.6f, 0f, 5.6f, 2f), dark);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 8f;
                Slipway.Works("Bridge_TurretLock", 0.5f).Fill(0.8f, 0.6f, 0.7f).Put(t, Slipway.Polar(a, 3.2f, 3.5f), new Vector3(0f, 180f, a * Mathf.Rad2Deg - 90f));
            }
            for (int i = 0; i < 7; i++)
            {
                // It has come through the seams.
                float a = i * 0.97f + 0.4f;
                Slipway.Bit(t, "Vein", Foundry.Rod("tanker vein" + i, 6, 0.24f, 0.07f, Slipway.Polar(a, 1.9f, 3.6f), Slipway.Polar(a + 0.12f, 2.6f, 3.05f), Slipway.Polar(a - 0.1f, 3.4f, 3.4f), Slipway.Polar(a + 0.15f, 4.4f, 4.4f)), oil);
            }
            Kitbash.Join(t);
            for (int i = 0; i < Ports; i++)
            {
                float a = i * Tunnel.TwoPi / Ports;
                Transform p = Slipway.Joint(body, "Port", Slipway.Polar(a, PortOut, 3.2f), new Vector3(0f, 180f, 0f));
                Slipway.Bit(p, "Shroud", Slipway.Turned("tanker port", 8, -0.1f, 0.26f, 0.2f, 0.23f, 0.2f, 0.17f, 0f, 0.15f, 0f, 0f), dark);
                ports[i] = Slipway.Bit(p, "Port light", Slipway.Turned("tanker port light", 8, 0.02f, 0f, 0.02f, 0.15f, 0.12f, 0.11f, 0.14f, 0f), portDark).GetComponent<MeshRenderer>();
            }
            for (int i = 0; i < Slats; i++)
            {
                float y = (i - (Slats - 1) * 0.5f) * 0.58f, w = 2f * Mathf.Sqrt(2.12f * 2.12f - y * y);
                slats[i] = Slipway.Joint(body, "Slat", new Vector3(0f, y, 3.05f), new Vector3(-16f, 0f, 0f));
                Slipway.Bit(slats[i], "Plate", Foundry.Hull("tanker slat" + i, Slipway.Rib(-0.14f, w * 0.96f, 0.4f, 0.08f), Slipway.Rib(0f, w, 0.66f, 0.1f), Slipway.Rib(0.16f, w, 0.6f, 0.1f)), i % 2 == 0 ? red : hull);
                for (int s = -1; s <= 1; s += 2) Slipway.Bit(slats[i], "Bolt", Slipway.Turned("slip bolt", 6, 0f, 0f, 0f, 0.07f, 0.07f, 0.06f, 0.07f, 0f), steel, new Vector3(s * w * 0.42f, 0f, -0.14f), new Vector3(180f, 0f, 0f));
                Kitbash.Join(slats[i]);
            }
            // What is inside: a mass of it, swelling out of the well round something alight.
            seat = Slipway.Joint(body, "Mass", new Vector3(0f, 0f, 4.3f));
            Slipway.Bit(seat, "Swell", MeshKit.Ico(1.55f, 2, 0.22f, 5), oil, new Vector3(0f, 0f, 0.6f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Tunnel.TwoPi / 8f + 0.2f * (i % 3);
                Slipway.Bit(seat, "Strand", Foundry.Rod("tanker strand" + i, 6, 0.3f, 0.1f, Slipway.Polar(a, 0.9f, -0.1f), Slipway.Polar(a + 0.2f, 1.35f, -0.65f), Slipway.Polar(a + 0.35f, 1.95f, -0.3f)), oil);
            }
            Kitbash.Join(seat);
            Heart("Bridge", 170, Alive, 0.95f);
            Ride(Core, seat);
            seething = Bones.Hang(seat, 1.1f, 0.6f);
            seething.Breath = 0.16f; seething.Roll = 7f;
            for (int s = 0; s < 2; s++)
            {
                // Fire mains on the bridge wings: they throw burning oil across the ring.
                Transform n = Slipway.Joint(body, "Nozzle", new Vector3(s == 0 ? -4.9f : 4.9f, 4.5f, 5.2f), Fitter.Back);
                Slipway.Works("Bridge_TurretBase", 0.42f).Fill(1.2f, 0.7f, 1.2f).Put(n, new Vector3(0f, -0.2f, 0f));
                Slipway.Bit(n, "Main", Slipway.Turned("tanker main", 10, 0f, 0f, 0f, 0.3f, 1.6f, 0.22f, 1.7f, 0.34f, 2.2f, 0.3f, 2.2f, 0.18f, 1.7f, 0f), steel, new Vector3(0f, 0.3f, 0f));
                Kitbash.Join(n);
                nozzles[s] = Bones.Bend(n, Vector3.up, -40f, 40f, 1.4f, 0.8f);
            }
            spout = Slipway.Joint(nozzles[0].T, "Spout", new Vector3(0f, 0.3f, 2.3f));
        }

        void BuildCannon(int i)
        {
            float a = Bearings[i] * Mathf.Deg2Rad, y = DeckY + 0.5f;
            var c = cannon[i] = new Cannon { At = new Vector3(y / Mathf.Tan(a), y, i % 2 == 0 ? -1.6f : -3f) };
            c.Seat = Slipway.Joint(body, "Cannon", c.At, Fitter.Back);
            Slipway.Works("Bridge_TurretHexagonal", 0.4f).Fill(2.4f, 0.8f, 2.4f).Put(c.Seat, new Vector3(0f, -0.4f, 0f));
            Kitbash.Join(c.Seat);
            Transform mount = Slipway.Joint(c.Seat, "Mount"), gun = Slipway.Joint(mount, "Gun", new Vector3(0f, 0.75f, 0f));
            for (int s = -1; s <= 1; s += 2) Slipway.Bit(mount, "Cheek", Foundry.Hull("tanker cheek", Slipway.Rib(-1f, 0.24f, 0.7f, 0.08f, -0.2f), Slipway.Rib(0f, 0.34f, 1.7f, 0.12f), Slipway.Rib(0.9f, 0.24f, 0.8f, 0.08f, -0.2f)), hull, new Vector3(s * 0.82f, 0.5f, 0f));
            Slipway.Of("CraizanStar_Armor2", red).Fill(2.3f, 0.6f, 2f).Put(mount, new Vector3(0f, 0.15f, 0.2f));
            Slipway.Bit(gun, "Breech", Foundry.Hull("tanker breech", Slipway.Rib(-1.2f, 0.9f, 0.9f, 0.2f), Slipway.Rib(-0.2f, 1.2f, 1.2f, 0.3f), Slipway.Rib(0.7f, 0.9f, 0.9f, 0.24f)), dark);
            Slipway.Bit(gun, "Barrel", Slipway.Turned("tanker barrel", 14, 0.5f, 0f, 0.5f, 0.42f, 1.5f, 0.36f, 1.55f, 0.46f, 1.8f, 0.46f, 1.85f, 0.33f, 3.1f, 0.29f, 3.15f, 0.44f, 3.7f, 0.42f, 3.7f, 0.24f, 3.1f, 0f), steel);
            for (int s = -1; s <= 1; s += 2) Slipway.Bit(gun, "Recoil", Slipway.Turned("tanker recoil", 8, 0f, 0f, 0f, 0.13f, 1.7f, 0.13f, 1.7f, 0f), steel, new Vector3(s * 0.32f, 0.42f, 0f));
            Kitbash.Join(gun);
            Kitbash.Join(mount, gun);
            c.Muzzle = Slipway.Joint(gun, "Muzzle", new Vector3(0f, 0f, 3.8f));
            c.Gun = Bones.Gun(mount, gun, 60f, 70f, 10f, 130f);
            c.Part = WeakPoint("Cannon" + i, a, 0.2f, 30, Alive, new Vector2(c.At.x, c.At.y).magnitude / R, c.At.z, 1.4f);
            Ride(c.Part, gun);
            // The oil in the breech shows through its ports.
            for (int s = -1; s <= 1; s += 2) Lamp(c.Part.T, MeshKit.Box(new Vector3(0.1f, 0.34f, 0.9f)), new Vector3(s * 0.6f, 0.05f, -0.1f));
            Lamp(c.Part.T, Slipway.Turned("tanker breech ring", 14, 0.66f, 0.44f, 0.7f, 0.56f, 0.95f, 0.56f, 0.99f, 0.4f), Vector3.zero);
        }

        void AddRope(Vector3 from, Vector3 to, Vector3 slack, float thick)
        {
            var r = new Rope { From = Slipway.Joint(NewNode("Rope"), "Root", from), To = Slipway.Joint(body, "Grip", to), Slack = slack, Thick = thick, Link = new Transform[Links] };
            Mesh link = Slipway.Turned("tanker rope", 9, -0.12f, 0f, -0.08f, 0.6f, 0f, 1f, 1f, 1f, 1.08f, 0.6f, 1.12f, 0f);
            for (int i = 0; i < Links; i++) r.Link[i] = Slipway.Bit(r.From.parent, "Link", link, oil);
            Slipway.Bit(r.To, "Hold", MeshKit.Ico(thick * 1.7f, 1, 0.2f, ropes.Count), oil);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.4f;
                Slipway.Bit(r.To, "Finger", Foundry.Rod("tanker finger" + i, 5, 0.26f, 0.06f, Vector3.zero, Slipway.Polar(a, 0.7f, -0.25f), Slipway.Polar(a + 0.3f, 1.5f, 0.1f)), oil);
            }
            Kitbash.Join(r.To);
            ropes.Add(r);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            Haul(dt);
            burn = Mathf.MoveTowards(burn, CoreOpen ? 1.3f : 0.8f, dt * 0.4f);
            foreach (SoftJet f in fires) f.Tick(burn, FightTime, CurrentZ - Z);
            foreach (Cannon c in cannon)
            {
                if (c.Gone) continue;
                c.Laid -= dt;
                if (c.Laid <= 0f) c.Gun.Rest();
            }
            // The louvres drop off one after another.
            if (!AnyPartAlive && State == St.Fight && dropped < Slats && (dropIn -= dt) <= 0f)
            {
                dropIn = 0.13f;
                Transform s = slats[dropped++];
                Bones.Shed(s, new Vector3(Random.Range(-2f, 2f), 1f, -5f));
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.6f);
            }
            CoreOpen = dropped >= Slats && State == St.Fight;
            if (jet != null && jet.Lit)
            {
                float side = Mathf.Cos(jet.Angle);
                foreach (Skeleton.Hinge n in nozzles) n.Aim = -side * 26f;
            }
        }

        /// <summary>The ropes take it in turns: a pair goes taut and the whole ship gives to it, then they slacken.</summary>
        void Haul(float dt)
        {
            haulIn -= dt;
            if (haulIn <= 0f && State != St.Dying)
            {
                haulIn = Random.Range(1.5f, 2.3f);
                haul = (haul + 1 + Random.Range(0, 2)) % 4;
                bool one = Random.value < 0.4f;
                int side = Random.Range(0, 2);
                for (int s = 0; s < 2; s++) if (!one || s == side) ropes[s * 4 + haul].Hauling = 0.75f;
                float lean = one ? (side == 0 ? -1f : 1f) : 0f;
                if (haul < 3) frame.Kick(new Vector3(lean * 0.7f, -0.3f, haul == 2 ? 0.2f : -1.5f), new Vector3(3f, lean * 4f, -lean * 5f));
            }
            foreach (Rope r in ropes)
            {
                r.Hauling -= dt;
                r.Taut.Tick(r.Hauling > 0f ? 1f : 0f, r.Hauling > 0f ? 2.4f : 0.7f, 0.75f, dt);
                Vector3 a = r.From.position, b = r.To.position, sag = r.Slack * (1f - 0.85f * r.Taut.At);
                float thick = r.Thick * (1f - 0.22f * r.Taut.At);
                Vector3 last = a;
                for (int i = 0; i < Links; i++)
                {
                    float u = (i + 1f) / Links;
                    Vector3 next = Vector3.Lerp(a, b, u) + sag * (4f * u * (1f - u));
                    r.Link[i].position = last;
                    r.Link[i].rotation = Quaternion.LookRotation(next - last);
                    r.Link[i].localScale = new Vector3(thick * Mathf.Lerp(1.5f, 0.85f, u), thick * Mathf.Lerp(1.5f, 0.85f, u), (next - last).magnitude);
                    last = next;
                }
            }
        }

        // ---------------------------------------------------------------- the attacks

        protected override IEnumerator Round()
        {
            if (cycle == 0) yield return Wait(0.5f);
            cycle++;
            bool armed = AnyPartAlive;
            if (!armed) while (!CoreOpen) yield return null;
            yield return Shot(armed ? 4 : 6);
            yield return Wait(armed ? 0.8f : 0.5f);
            yield return Drums(armed ? 2 : 3);
            yield return Wait(armed ? 1.1f : 0.7f);
            if (!armed || cycle % 3 == 0)
            {
                // Burning oil played right across the ring.
                float start = (PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi) + Mathf.PI;
                jet = SweptBeam.Create(G.HazardRoot, () => spout.position, start, (Random.value < 0.5f ? 1f : -1f) * (armed ? 0.8f : 1.05f), 1.1f, armed ? 2.4f : 3f, 0.14f, Fire);
                G.AddHazard(jet);
                yield return Until(jet);
            }
            else yield return Snipe(Any(), 3, 0.2f, 15f);
            if (!armed) yield return Volley(16, 62f, 14f);
            yield return Wait(armed ? 0.9f : 0.55f);
        }

        Cannon Any()
        {
            Part p = RandomLivePart();
            return p == null ? null : System.Array.Find(cannon, c => c.Part == p);
        }

        /// <summary>Lay a gun for a throw that lands at this angle: it points where the shot goes first, which is up.</summary>
        void Lay(Cannon c, float angle, float seconds)
        {
            if (c == null || c.Gone) return;
            c.Laid = seconds;
            c.Gun.Track(Vector3.Lerp(c.Seat.position, Tunnel.Ring(angle), 0.5f) + Vector3.up * 9f);
        }

        /// <summary>The throw itself: from the gun if there is one, or flung out of the open bridge.</summary>
        void Throw(Cannon c, TankerLob.Kind kind, float angle, float flight)
        {
            Vector3 from = seat.position + Vector3.back * 2f;
            if (c != null && !c.Gone)
            {
                from = c.Muzzle.position;
                c.Gun.Fire(0.6f);
                Effects.I.Muzzle(from, Fire, 1.8f);
                frame.Kick(new Vector3(0f, 0f, 0.5f), new Vector3(0f, 0f, c.At.x * -0.3f));
            }
            else seething.Kick(new Vector3(0f, 0f, -5f), Vector3.zero);
            for (int i = lobs.Count - 1; i >= 0; i--) if (lobs[i] == null || lobs[i].Dead) lobs.RemoveAt(i);
            TankerLob lob = TankerLob.Create(G.HazardRoot, kind, from, Tunnel.Wrap(angle), flight);
            G.AddHazard(lob);
            lobs.Add(lob);
        }

        /// <summary>The first at you, the rest stepped out either side; a roll gets you clear.</summary>
        IEnumerator Shot(int count)
        {
            float centre = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
            var by = new Cannon[count];
            var at = new float[count];
            for (int i = 0; i < count; i++)
            {
                at[i] = centre + (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 0.58f + Random.Range(-0.06f, 0.06f);
                Lay(by[i] = Any(), at[i], 0.8f + i * 0.2f);
            }
            AudioHub.I.Play(Sfx.Flick, 0.6f, 0.5f);
            yield return Wait(0.45f);
            for (int i = 0; i < count; i++)
            {
                Throw(by[i], TankerLob.Kind.Cannonball, at[i], 1.3f);
                AudioHub.I.Play(Sfx.Boom, 0.5f, 0.75f);
                Juice.I.Shake(0.08f);
                yield return Wait(0.2f);
            }
        }

        /// <summary>Drums that burst into burning oil where they land: near you, not on top of each other.</summary>
        IEnumerator Drums(int count)
        {
            float centre = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi, dir = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < count; i++)
            {
                float a = centre + dir * i * 0.75f * (i % 2 == 0 ? 1f : -1f) + Random.Range(-0.08f, 0.08f);
                Cannon c = Any();
                Lay(c, a, 0.7f);
                yield return Wait(0.3f);
                Throw(c, TankerLob.Kind.Drum, a, 1.7f);
                AudioHub.I.Play(Sfx.Roll, 0.45f, 0.5f);
                yield return Wait(0.15f);
            }
        }

        IEnumerator Snipe(Cannon c, int count, float every, float speed)
        {
            if (c == null) yield break;
            for (int i = 0; i < count + 2 && !c.Gone; i++)
            {
                c.Laid = 0.5f;
                c.Gun.Track(G.Player.Position);
                if (i > 1 && PlayerReady)
                {
                    G.Shots.FireEnemy(c.Muzzle.position, G.Player.Angle, speed, 1.1f);
                    c.Gun.Fire(0.35f);
                    Effects.I.Muzzle(c.Muzzle.position, Fire, 1f);
                    AudioHub.I.Play(Sfx.Hit, 0.35f, 0.8f);
                }
                yield return Wait(every);
            }
        }

        /// <summary>The ports round the strongroom light, all but the ones over the gap, then fire together.</summary>
        IEnumerator Volley(int count, float gapDegrees, float speed)
        {
            float safe = Random.value * Tunnel.TwoPi, gap = gapDegrees * Mathf.Deg2Rad * 0.5f;
            for (int i = 0; i < Ports; i++) ports[i].sharedMaterial = Mathf.Abs(Tunnel.Delta(safe, i * Tunnel.TwoPi / Ports)) > gap ? portLit : portDark;
            AudioHub.I.Play(Sfx.Flick, 0.6f, 0.7f);
            yield return Wait(0.65f);
            for (int i = 0; i < count; i++)
            {
                float a = safe + gap + (Tunnel.TwoPi - gap * 2f) * (i + 0.5f) / count;
                G.Shots.FireEnemy(BodyPos + Slipway.Polar(a, PortOut, 2.8f), a, speed, 1.2f);
            }
            foreach (MeshRenderer m in ports) { if (m.sharedMaterial == portLit) Effects.I.Muzzle(m.transform.position, Fire, 0.6f); m.sharedMaterial = portDark; }
            frame.Kick(new Vector3(0f, 0f, 1.6f), Vector3.zero);
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f);
            yield return Wait(0.2f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            foreach (Cannon c in cannon)
            {
                if (c.Part != p) continue;
                c.Gone = true;
                // Torn open and burning, no two alike: some gout, some only smoulder (RSG-T336).
                float torn = Forms.Hash(Mathf.RoundToInt(c.At.x * 10f), 7), lean = Forms.Hash(Mathf.RoundToInt(c.At.x * 10f), 31) * 2f - 1f;
                Vector3 from = c.At + new Vector3(lean * 0.9f, -0.2f + 0.3f * torn, 1.4f * (torn - 0.3f));
                if (torn > 0.45f) fires.Add(new SoftJet(body, from, new Vector3(lean * 0.8f, 1f, 0.5f), 1f + 1.2f * torn, 2.2f + 3.4f * torn, Fire, 0.9f));
                WreckFire.On(body, from, 4f + 5f * torn);
                Bones.Shed(c.Gun.T, new Vector3(c.At.x * 0.35f, 5f, -3f));
            }
            smoke.Rate += 0.15f;
            Juice.I.Shake(0.3f);
            if (AnyPartAlive) return;
            dropIn = 0.4f;
            AudioHub.I.Play(Sfx.Warning, 0.6f, 0.7f);
            G.ShowBanner("", "The bridge is open", 1.8f);
        }

        // ---------------------------------------------------------------- the end

        /// <summary>Fire runs aft along the hull, the tanks go, and a black pillar comes out of her that you are about to climb. The smoke outlives the ship.</summary>
        protected override IEnumerator Die()
        {
            foreach (TankerLob l in lobs) if (l != null && !l.Dead) l.Remove();
            lobs.Clear();
            if (jet != null && !jet.Dead) jet.Remove();
            foreach (MeshRenderer m in ports) m.sharedMaterial = portDark;
            foreach (Rope r in ropes) r.Hauling = 0f;
            smoke.Rate = 3.5f; smoke.Grow = 2f;
            Bones.Jolt(1.4f);
            const float Runs = 2.4f;
            for (float t = 0f; t < Runs;)
            {
                float z = Mathf.Lerp(-4f, 22f, t / Runs);
                Vector3 at = CentrePos + new Vector3(Random.Range(-6f, 6f), DeckY + Random.Range(0f, 2.5f), z);
                Vfx.I.Fireball(at, Random.Range(1.6f, 3f), Fire);
                AudioHub.I.Play(Sfx.Boom, 0.7f, Random.Range(0.5f, 0.8f));
                Juice.I.Shake(0.28f);
                frame.Kick(new Vector3(0f, 0.8f, 0.6f), new Vector3(-3f, 0f, Random.Range(-4f, 4f)));
                float step = Random.Range(0.1f, 0.18f);
                t += step;
                yield return Wait(step);
            }
            smoke.transform.SetParent(transform.parent, true);
            smoke.Erupt();
            Vfx.I.Fireball(CentrePos + new Vector3(0f, -2f, 14f), 7f, Fire);
            Vfx.I.Fireball(CentrePos + new Vector3(0f, 0f, 4f), 5f, Fire);
            Juice.I.Flash(new Color(1f, 0.55f, 0.2f), 0.7f);
            Blast(7f);
        }
    }

    /// <summary>
    /// Two columns of black smoke out of the tanker's stacks, soft clouds that rise, spread and bend off with the wind. When she goes up
    /// it erupts forward over everything, and clears itself away once the climb through it has begun.
    /// </summary>
    public sealed class TankerSmoke : MonoBehaviour
    {
        sealed class Puff { public Transform T; public Vector3 Vel; public float Age, Life, Size, Turn; public bool Live; }
        const int Count = 72;
        readonly Puff[] puffs = new Puff[Count];
        readonly Vector3[] tops = new Vector3[2];
        readonly Material[] soot = new Material[4];
        public float Rate = 1f, Grow = 1f;
        float next, left = float.MaxValue;
        int stack;
        bool erupting;

        public static TankerSmoke Create(Transform node, Vector3 a, Vector3 b)
        {
            var s = node.gameObject.AddComponent<TankerSmoke>();
            s.tops[0] = a; s.tops[1] = b;
            for (int i = 0; i < 4; i++) { float k = i / 3f; s.soot[i] = Look.Cloud(new Color(0.05f + 0.07f * k, 0.045f + 0.05f * k, 0.045f + 0.04f * k, 0.85f), false); }
            for (int i = 0; i < Count; i++)
            {
                GameObject go = MeshKit.Make("Puff", Look.CloudCard(i), s.soot[i / 4 % 4], node);
                go.SetActive(false);
                s.puffs[i] = new Puff { T = go.transform };
            }
            for (int i = 0; i < 36; i++) s.Emit(Random.Range(0f, 4.5f));       // already standing when she arrives
            return s;
        }

        /// <summary>The tanks have gone: thick black smoke in every direction, up and toward you.</summary>
        public void Erupt()
        {
            erupting = true;
            Rate = 6f; Grow = 2.6f; left = 7f;
            for (int i = 0; i < 26; i++) Emit(0f);
        }

        void Emit(float age)
        {
            Puff p = System.Array.Find(puffs, q => !q.Live);
            if (p == null) return;
            Vector3 top = tops[stack = 1 - stack];
            p.Live = true;
            p.Life = Random.Range(4.2f, 6f);
            p.Size = Random.Range(2.6f, 4f);
            p.Turn = Random.Range(-14f, 14f);
            p.Vel = new Vector3(Random.Range(0.6f, 2.2f) * Mathf.Sign(top.x), Random.Range(5.5f, 7.5f), Random.Range(0.4f, 1.6f));
            if (erupting)
            {
                top = new Vector3(Random.Range(-7f, 7f), Random.Range(-6f, 3f), Random.Range(4f, 18f));
                p.Vel = new Vector3(top.x * 0.7f, Random.Range(3f, 10f), Random.Range(-9f, -3f));
            }
            p.Age = Mathf.Min(age, p.Life * 0.9f);
            p.T.localPosition = top + p.Vel * p.Age;
            p.T.localRotation = Quaternion.Euler(0f, 0f, Random.value * 360f);
            Shape(p);
            p.T.gameObject.SetActive(true);
        }

        /// <summary>Grows as it rises, and thins to nothing at the end rather than stopping.</summary>
        void Shape(Puff p)
        {
            float u = p.Age / p.Life;
            p.T.localScale = Vector3.one * Mathf.Max(0.001f, p.Size * (0.45f + u * 1.9f * Grow) * Mathf.Clamp01(u * 8f + 0.2f) * Mathf.Clamp01((1f - u) * 3.5f));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            left -= dt;
            if (left <= 0f) { Destroy(gameObject); return; }
            next -= dt * Rate;
            while (next <= 0f) { next += 0.11f; if (left > 5f) Emit(0f); }
            foreach (Puff p in puffs)
            {
                if (!p.Live) continue;
                p.Age += dt;
                if (p.Age >= p.Life) { p.Live = false; p.T.gameObject.SetActive(false); continue; }
                p.T.localPosition += p.Vel * dt;
                p.Vel.y = Mathf.Max(1.5f, p.Vel.y - dt * 0.8f);
                p.T.Rotate(0f, 0f, p.Turn * dt);
                Shape(p);
            }
        }

        void OnDestroy() { foreach (Material m in soot) Destroy(m); }
    }

    /// <summary>
    /// Something the tanker lobs (RSG-T62): an iron shell or a burning oil drum flying an arc from the deck to a spot on the ring, marked
    /// there the whole flight. A shell smashes the slice it lands on; a drum bursts into a slick of burning oil that holds its slice for a
    /// couple of seconds. A drum can be shot down on the way in; a shell can't.
    /// </summary>
    public sealed class TankerLob : Hazard
    {
        public enum Kind { Cannonball, Drum }

        const float BallHalf = 0.17f, FireHalf = 0.24f, BurnTime = 2.3f;
        const int Flames = 5;
        static readonly Color Fire = new Color(1f, 0.5f, 0.14f);

        Kind kind;
        Vector3 from, to;
        float angle, flight, t, burnLeft, arc;
        bool landed;
        Transform model, marker;
        MeshRenderer markerR;
        SoftJet trail;
        SoftJet[] flames;
        Transform slick;
        Vector3 tumble;

        public static TankerLob Create(Transform parent, Kind kind, Vector3 from, float angle, float flight)
        {
            var go = new GameObject(kind == Kind.Drum ? "Oil Drum" : "Shell");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<TankerLob>();
            l.kind = kind;
            l.from = from;
            l.angle = angle;
            l.to = Tunnel.Ring(angle);
            l.to.z = -0.3f;
            l.flight = flight;
            l.arc = kind == Kind.Drum ? 7f : 5f;
            l.tumble = Random.insideUnitSphere * (kind == Kind.Drum ? 300f : 90f);
            l.Build();
            go.transform.position = from;
            return l;
        }

        void Build()
        {
            model = Slipway.Joint(transform, "Model");
            if (kind == Kind.Cannonball)
            {
                Blaze.Shot(model, "Shell", Fire, 0.55f, 5f, 1.8f);
            }
            else
            {
                Material red = Skins.Of(Surface.Plate, new Color(0.5f, 0.12f, 0.07f), 0.8f, 0.04f), rib = Skins.Of(Surface.Plate, new Color(0.4f, 0.38f, 0.34f), 0.8f, 0.03f);
                Slipway.Bit(model, "Drum", Slipway.Turned("lob drum", 14, -0.62f, 0f, -0.62f, 0.44f, 0.62f, 0.44f, 0.62f, 0f), red);
                foreach (float z in new[] { -0.58f, -0.2f, 0.2f, 0.58f }) Slipway.Bit(model, "Rib", Slipway.Turned("lob rib", 14, -0.05f, 0.42f, -0.04f, 0.5f, 0.04f, 0.5f, 0.05f, 0.42f), rib, new Vector3(0f, 0f, z));
                Kitbash.Join(model);
                trail = new SoftJet(transform, Vector3.zero, Vector3.up, 0.8f, 2f, Fire, 0.8f);
            }
            // Where it comes down, on the ring.
            marker = MeshKit.Make("Mark", MeshKit.Octa(0.32f, 0.32f, 0.08f), Look.Glow(Look.Danger, 2.5f), transform.parent).transform;
            marker.position = Tunnel.Ring(angle) + new Vector3(0f, 0f, -0.2f);
            marker.rotation = Tunnel.FaceCentre(angle);
            markerR = marker.GetComponent<MeshRenderer>();
        }

        public override void Tick(float dt, Game game)
        {
            if (!landed)
            {
                t += dt;
                float u = Mathf.Clamp01(t / flight);
                // Lobbed high and early, so that it comes the last of the way straight down its own slice.
                float left = 1f - u, across = 1f - left * left;
                Vector3 was = transform.position;
                // The height of the lob is toward the middle of the tunnel, so it is never off to one side of its slice.
                transform.position = new Vector3(Mathf.Lerp(from.x, to.x, across), Mathf.Lerp(from.y, to.y, across), Mathf.Lerp(from.z, to.z, u)) - new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (arc * 6.75f * u * left * left);
                Vector3 way = transform.position - was;
                if (kind == Kind.Drum) { model.Rotate(tumble * dt, Space.Self); trail.Way = way.sqrMagnitude > 0.0001f ? -way.normalized : Vector3.up; trail.Tick(1f, t, 0f); }
                else if (way.sqrMagnitude > 0.0001f) model.rotation = Quaternion.LookRotation(way);
                markerR.enabled = Mathf.Repeat(t * Mathf.Lerp(4f, 14f, u), 1f) < 0.55f;        // faster as it comes down
                if (u >= 1f) Land(game);
                return;
            }
            burnLeft -= dt;
            float height = Mathf.Clamp01(burnLeft * 2f) * Mathf.Clamp01((BurnTime - burnLeft) * 6f);
            foreach (SoftJet f in flames) f.Tick(height, Time.time, 0f);
            slick.localScale = new Vector3(1f, 1f, Mathf.Clamp01(burnLeft * 1.6f));
            PlayerShip ship = game.Player;
            if (burnLeft > 0.25f && ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(angle, ship.Angle)) < FireHalf) game.PlayerHit();
            if (burnLeft <= 0f) Remove();
        }

        public override bool Threatens(float at, float within)
        {
            float off = Mathf.Abs(Tunnel.Delta(angle, at));
            return landed ? burnLeft > 0f && off < FireHalf + 0.06f : flight - t < within && off < (kind == Kind.Drum ? FireHalf : BallHalf) + 0.1f;
        }

        void Land(Game game)
        {
            landed = true;
            markerR.enabled = false;
            PlayerShip ship = game.Player;
            if (kind == Kind.Cannonball)
            {
                if (ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(angle, ship.Angle)) < BallHalf) game.PlayerHit();
                Vfx.I.Fireball(to, 1.1f, Fire);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.5f);
                Juice.I.Shake(0.12f);
                Remove();
                return;
            }
            // The drum bursts: a slick of burning oil along its slice, its flames licking in toward the middle.
            model.gameObject.SetActive(false);
            trail.Tick(0f, t, 0f);
            Effects.I.Burst(to, Fire, 1.6f, 14, false);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.9f);
            Juice.I.Shake(0.15f);
            burnLeft = BurnTime;
            transform.position = Vector3.zero;
            slick = Slipway.Joint(transform, "Slick", Vector3.zero, new Vector3(0f, 0f, angle * Mathf.Rad2Deg));
            Slipway.Bit(slick, "Oil", Foundry.Sheet("lob slick", 10, 2, (u, v) => Slipway.Polar((u * 2f - 1f) * FireHalf * 0.92f, Tunnel.RingRadius + 0.55f, (v - 0.5f) * (1.5f + 0.4f * Mathf.Sin(u * 11f))), (u, v) => 0.12f), Skins.Of(Surface.Hide, new Color(0.055f, 0.05f, 0.075f), 1.2f, 0.02f));
            flames = new SoftJet[Flames];
            for (int i = 0; i < Flames; i++)
            {
                float a = angle + (i / (Flames - 1f) * 2f - 1f) * FireHalf * 0.8f;
                flames[i] = new SoftJet(transform, Slipway.Polar(a, Tunnel.RingRadius + 0.4f, -0.1f), -Slipway.Polar(a, 1f), 0.75f, 1.9f, Fire, 0.9f);
            }
        }

        public override bool ShotHits(float a, float prevZ, float z, Vector3 p0, Vector3 p1, int damage, Game game)
        {
            if (landed || kind != Kind.Drum) return false;
            if (Tunnel.SegmentDistance(p0, p1, transform.position) > 0.85f) return false;
            Effects.I.Burst(transform.position, Fire, 1.2f, 10, false);
            AudioHub.I.Play(Sfx.Boom, 0.4f, 1.3f);
            game.AddScore(200, transform.position);
            Remove();
            return true;
        }

        void OnDestroy()
        {
            if (marker != null) Destroy(marker.gameObject);
        }
    }
}
