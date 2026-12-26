using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Graft;

namespace StarGyre
{
    /// <summary>
    /// Stage 42: an armoured drill ship whose crew is dead and whose drill is not (RSG-T132). A stock cruiser hull, rimed white, on shaft
    /// tracks, with a turning prow bolted to her bow: four jointed cutting jaws round three toothed rollers, and a grab arm at each shoulder.
    /// She rams through the ring, and on both sides of where she went the ice stands up in ridges that can't be flown over. Then she comes for
    /// the part you are shut in. Only when she backs off to ram do the plates sprung round her bridge lift from the hot deck under them.
    /// </summary>
    public sealed class Icebreaker : KitBoss
    {
        static readonly Color Hot = new Color(1f, 0.36f, 0.05f), Hulk = new Color(0.72f, 0.8f, 0.9f), Iron = new Color(0.42f, 0.46f, 0.52f), Lamplight = new Color(0.8f, 0.92f, 1f);
        static readonly Vector3 Fore = new Vector3(0f, 180f, 0f);          // turns a part's bow to her bow
        const int Jaws = 4, Rollers = 3, Plates = 6;
        // How far out she comes through the ring, how wide her jaws sweep there, and how far to each side of her the ice splits.
        const float RamOut = 0.62f, Sweep = 6.6f, Reach = 1.52f;

        static readonly Quaternion Idle = Quaternion.LookRotation(P(-0.5f, -0.34f, -0.8f), P(0f, 0.85f, -0.55f));
        static readonly Quaternion Bared = Quaternion.LookRotation(P(-0.62f, -0.6f, -0.5f), P(0f, 0.35f, -1f));
        static readonly Quaternion Bow = Quaternion.LookRotation(Vector3.back, Vector3.up);

        readonly Skeleton.Hinge[] jaws = new Skeleton.Hinge[Jaws], tips = new Skeleton.Hinge[Jaws], plates = new Skeleton.Hinge[Plates];
        readonly Skeleton.Limb[] arms = new Skeleton.Limb[2];
        readonly Skeleton.Hinge[] fingers = new Skeleton.Hinge[6];
        readonly Skeleton.Beat[] throws = { new Skeleton.Beat(0.65f, 0.13f, 0.25f, 0.8f), new Skeleton.Beat(0.65f, 0.13f, 0.25f, 0.8f) };
        readonly Transform[] rollers = new Transform[Rollers], held = new Transform[2], fires = new Transform[2];
        readonly List<Transform> moving = new List<Transform>();
        readonly List<IceRidge> ridges = new List<IceRidge>();
        Timed sprung;
        Skeleton.Float keel;
        Skeleton.Turret lamp;
        Transform way, ship, prow, backlight, blaze, beam;
        Material snow, ice, steel, dark;
        Quaternion heading = Idle;
        float gape = 0.25f, turning = 60f, turn, spin, ramming, lampOut;
        bool braced;

        protected override float Uptime => 0.27f;
        protected override float Grade => 0.4f;
        protected override float BodyDepth => 2.4f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the ship

        Transform Turns(Transform t) { moving.Add(t); return t; }

        /// <summary>Built bow to +z and deck up.</summary>
        protected override void Build()
        {
            Body.Radius = R * 0.7f;
            snow = Skins.Of(Surface.Sand, new Color(0.52f, 0.6f, 0.7f), 9f, 0.13f);
            ice = Skins.Of(Surface.Ice, new Color(0.26f, 0.42f, 0.58f), 4f, 0.14f);
            steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.32f, 0.36f), 1.2f, 0.05f);
            dark = Skins.Of(Surface.Plate, new Color(0.09f, 0.1f, 0.12f), 1f, 0.03f);
            backlight = Around.Backlight(Hull, new Color(0.3f, 0.6f, 1f), 0.42f, R * 3.6f);
            way = Pivot(Hull, "Way", Vector3.zero, Idle);
            ship = Pivot(way, "Drill Ship", Vector3.zero);
            BuildHull();
            BuildBridge();
            BuildProw();
            for (int i = 0; i < 2; i++) BuildArm(i);
            BuildRime();
            Kitbash.Join(ship, moving.ToArray());
            keel = Bones.Hang(ship, 0.5f, 0.75f);
            keel.Breath = 0.08f; keel.Roll = 0.6f;
            Guard(sprung = new Timed(3f), Core);
        }

        static Kitbash.Job Steel(string name, Color? tint = null) => Of(name, tint ?? Hulk);

        void BuildHull()
        {
            Steel("CraizanStar_Base2").Fill(4.9f, 2.3f, 9.6f).Put(ship, P(0f, 0f, -2.2f), Fore);
            Steel("CraizanStar_Armor2", Iron).Fill(4.2f, 0.9f, 3.6f).Put(ship, P(0f, -1f, 0.6f), P(0f, 180f, 180f));
            Steel("VoidWhale_Main_Link", Iron).Fill(4.4f, 3f, 1.1f).Put(ship, P(0f, 0f, 2.4f));
            for (int s = -1; s <= 1; s += 2)
            {
                Steel("GalacticLeopard_Parts_Fender").Fill(1f, 1.5f, 6.2f).Mirror(s < 0).Put(ship, P(s * 2.5f, 0.35f, -1.6f), Fore);
                // Shaft tracks: she grips the walls of what she has cut.
                for (int k = 0; k < 2; k++)
                {
                    Vector3 at = P(s * 2.85f, -0.85f, 0.5f - 3.7f * k);
                    Steel("HyperFalcon_Tracks", Iron).Fill(1f, 1.35f, 3f).Mirror(s < 0).Put(ship, at);
                    for (int w = 0; w < 9; w++) Bit(ship, "Cleat", MeshKit.Box(P(0.34f, 0.18f, 0.14f)), dark, at + P(s * 0.5f, 0.6f, -1.35f + 0.34f * w));
                }
                Steel("GalacticLeopard_Main_Engine").Fill(1.7f, 1.9f, 3f).Mirror(s < 0).Put(ship, P(s * 1.45f, 0.25f, -5.6f));
                Steel("CraizanStar_Thruster", Iron).Fill(1.7f, 1.7f, 2.3f).Put(ship, P(s * 1.45f, 0.15f, -7.4f));
                fires[s < 0 ? 0 : 1] = Turns(Exhaust.Make(ship, 0.55f, 2.6f, new Color(0.45f, 0.72f, 1f), P(s * 1.45f, 0.15f, -8.5f), Quaternion.identity));
                Steel("CraizanStar_Wing3", Iron).Fill(0.32f, 1.9f, 3f).Pivot(0f, -1f, 0f).Put(ship, P(s * 1.7f, 0.9f, -5.6f), (Quaternion.Euler(0f, 0f, s * -28f) * Quaternion.Euler(Fore)).eulerAngles);
                // Feed lines, hull to prow.
                for (int k = 0; k < 2; k++) Bit(ship, "Line", Foundry.Rod($"breaker line{s}{k}", 6, 0.11f, 0.11f, P(s * (0.9f + 0.4f * k), 1.05f, -0.6f), P(s * (1.3f + 0.5f * k), 1.55f, 0.6f), P(s * (1.4f + 0.4f * k), 1.6f, 1.8f), P(s * (1f + 0.4f * k), 1.3f, 2.7f)), dark);
            }
        }

        /// <summary>The bridge aft, its searchlight still hunting, and in front of it the deck that has burst: six plates on their hinges over the drill's reactor.</summary>
        void BuildBridge()
        {
            Steel("CraizanStar_Bridge").Fill(2.8f, 1.9f, 3f).Put(ship, P(0f, 1.75f, -3.7f), Fore);
            Steel("Bridge_Extra", Iron).Fill(1.2f, 1.3f, 1f).Put(ship, P(-0.8f, 2.7f, -4.6f));
            Steel("Bridge_Antenna", Iron).Fill(0.14f, 2f, 0.14f).Pivot(0f, -1f, 0f).Put(ship, P(0.9f, 2.4f, -4.7f), P(-12f, 0f, -10f));
            Transform mount = Turns(Pivot(ship, "Lamp Mount", P(0f, 2.95f, -3.1f))), barrel = Pivot(mount, "Lamp", P(0f, 0.35f, 0f));
            Steel("Bridge_TurretNeck", Iron).Fill(0.6f, 0.5f, 0.6f).Put(mount);
            Bit(barrel, "Housing", Foundry.Lathe("breaker lamp", 12, new Vector2(-0.35f, 0f), new Vector2(-0.35f, 0.2f), new Vector2(0.05f, 0.36f), new Vector2(0.36f, 0.42f), new Vector2(0.36f, 0.34f), new Vector2(0.24f, 0.3f), new Vector2(0.24f, 0f)), dark);
            Kitbash.Join(mount, barrel);
            beam = Pivot(barrel, "Light", P(0f, 0f, 0.3f));
            Bit(beam, "Lens", MeshKit.Prism(12, 0.29f, 0.05f), Look.Glow(Lamplight, 2.2f));
            for (int k = 0; k < 2; k++) Bit(beam, "Bar", MeshKit.Box(P(k == 0 ? 0.62f : 0.05f, k == 0 ? 0.05f : 0.62f, 0.06f)), dark, P(0f, 0f, 0.05f));
            MeshKit.Child(beam, "Glare", Look.HaloCard, Look.Halo(Lamplight, 0.8f), P(0f, 0f, 0.3f), P(0f, 180f, 0f), 2.6f);
            lamp = Bones.Gun(mount, barrel, 170f, 80f, 80f, 90f);

            Transform seat = Turns(Pivot(ship, "Reactor Deck", P(0f, 1.25f, -0.7f), Quaternion.LookRotation(Vector3.down, Vector3.forward)));      // its -z is up out of the deck
            Bit(seat, "Well", Foundry.Lathe("breaker well", 12, new Vector2(0.5f, 0f), new Vector2(0.45f, 0.95f), new Vector2(-0.12f, 1.05f), new Vector2(-0.18f, 1.25f), new Vector2(0.1f, 1.45f), new Vector2(0.6f, 1.5f)), steel);
            for (int k = 0; k < 6; k++) Bit(seat, "Rib", Foundry.Rod("breaker rib" + k, 4, 0.1f, 0.07f, Around.At(k * 1.047f + 0.52f, 1f, 0f), Around.At(k * 1.047f + 0.52f, 0.62f, -0.3f), Around.At(k * 1.047f + 0.52f, 0.2f, -0.42f)), dark);
            Kitbash.Join(seat);
            Heart("Reactor", 100, Hot, 0.5f, -1.2f);
            Ride(Core, seat);
            for (int k = 0; k < 6; k++) Lamp(Core.T, Foundry.Lathe("breaker coil" + k, 8, new Vector2(-0.16f, 0f), new Vector2(-0.16f, 0.13f), new Vector2(0.16f, 0.17f), new Vector2(0.16f, 0f)), Around.At(k * 1.047f, 0.7f, 0f));
            blaze = MeshKit.Child(seat, "Heat", Look.HaloCard, Look.Halo(Hot, 0.55f), P(0f, 0f, -0.9f), Vector3.zero, 4.6f).transform;
            for (int k = 0; k < Plates; k++)
            {
                float a = k * Tunnel.TwoPi / Plates;
                // Each lies inward from its hinge at the rim; no two sprang quite alike.
                Transform h = Turns(Pivot(ship, "Sprung Plate", P(Mathf.Cos(a) * 1.35f, 1.5f, -0.7f + Mathf.Sin(a) * 1.35f), Quaternion.LookRotation(P(-Mathf.Cos(a), 0f, -Mathf.Sin(a)), Vector3.up)));
                Bit(h, "Plate", Foundry.Hull("breaker plate", Rib(-0.12f, 1.5f, 0.2f, 0.05f), Rib(0.5f, 1.05f, 0.22f, 0.05f, 0.04f), Rib(1.24f, 0.2f, 0.14f, 0.03f, 0.02f)), k % 2 == 0 ? steel : ice);
                Bit(h, "Lip", Foundry.Rod("breaker lip" + k % 3, 4, 0.07f, 0.03f, P(-0.6f, 0.12f, 0f), P(-0.3f, 0.2f, 0.62f), P(0f, 0.1f, 1.2f)), dark);
                Bit(h, "Hinge", MeshKit.Box(P(1f, 0.2f, 0.2f)), dark, P(0f, 0f, -0.1f));
                Kitbash.Join(h);
                plates[k] = Bones.Bend(h, Vector3.right, -128f - 8f * Forms.Hash(k, 2), 2f, 1.5f + 0.5f * Forms.Hash(k, 3), 0.6f);
            }
        }

        /// <summary>The prow turns as one: a bearing ring, three toothed rollers in the middle of it, and the four jaws hinged on its rim.</summary>
        void BuildProw()
        {
            prow = Turns(Pivot(ship, "Prow", P(0f, 0f, 3f)));
            Steel("Cylinderical_CoreWide", Iron).Fill(4.4f, 4.4f, 1.2f).Put(prow, P(0f, 0f, 0.2f));
            Bit(prow, "Bearing", Foundry.Lathe("breaker bearing", 20, new Vector2(-0.3f, 2.1f), new Vector2(0f, 2.4f), new Vector2(0.5f, 2.35f), new Vector2(0.9f, 1.8f), new Vector2(1.1f, 1.1f), new Vector2(1.2f, 0f)), steel);
            for (int k = 0; k < 16; k++) Bit(prow, "Bolt", MeshKit.Prism(6, 0.12f, 0.2f), dark, Around.At(k * Tunnel.TwoPi / 16f, 2.12f, 0.62f), P(-24f * Mathf.Sin(k * Tunnel.TwoPi / 16f), 24f * Mathf.Cos(k * Tunnel.TwoPi / 16f), 0f));
            var keep = new List<Transform>();
            for (int k = 0; k < Rollers; k++)
            {
                float a = k * Tunnel.TwoPi / Rollers;
                Transform r = rollers[k] = Pivot(prow, "Roller", Around.At(a, 0.95f, 1.45f), Quaternion.LookRotation(Around.At(a, -0.75f, 1f)));
                Bit(r, "Cutter", Foundry.Lathe("breaker cutter", 12, new Vector2(-0.6f, 0f), new Vector2(-0.6f, 0.66f), new Vector2(-0.3f, 0.86f), new Vector2(0f, 0.8f), new Vector2(0.05f, 0.62f), new Vector2(0.4f, 0.6f), new Vector2(0.45f, 0.42f), new Vector2(0.8f, 0.34f), new Vector2(1f, 0.1f), new Vector2(1f, 0f)), dark);
                for (int row = 0; row < 3; row++)
                    for (int n = 0; n < 9 - row * 2; n++)
                    {
                        float b = n * Tunnel.TwoPi / (9 - row * 2) + row, far = 0.8f - 0.22f * row, z = -0.2f + 0.44f * row;
                        Bit(r, "Tooth", Foundry.Rod($"breaker tooth{row}{n}", 4, 0.13f, 0.02f, Around.At(b, far, z), Around.At(b, far + 0.24f, z + 0.08f)), steel);
                    }
                Kitbash.Join(r);
                keep.Add(r);
            }
            for (int k = 0; k < Jaws; k++) keep.Add(BuildJaw(k));
            for (int k = 0; k < Jaws; k++)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / Jaws;
                Transform ram = Shipwright.Piston(Bones, prow, Around.At(a, 1.55f, 0.9f), jaws[k].T, P(0f, -0.55f, 1.9f), 2.4f, 0.17f, dark, steel);
                keep.Add(ram);
            }
            Kitbash.Join(prow, keep.ToArray());
        }

        /// <summary>One jaw: a boxed arm in armour, and on its end a hooked cutting blade with a joint of its own; teeth down the inside of both.</summary>
        Transform BuildJaw(int k)
        {
            float a = (k + 0.5f) * Tunnel.TwoPi / Jaws;
            Transform j = Pivot(prow, "Jaw", Around.At(a, 2.15f, 0.55f), Quaternion.LookRotation(Vector3.forward, Around.At(a, 1f))), t = Pivot(j, "Jaw Blade", P(0f, 0.1f, 2.5f));
            Bit(j, "Arm", Foundry.Hull("breaker jaw arm", Rib(-0.5f, 1.1f, 0.9f, 0.2f), Rib(0.2f, 1.7f, 1.15f, 0.26f), Rib(1.4f, 1.9f, 1.05f, 0.26f, 0.05f), Rib(2.5f, 1.5f, 0.8f, 0.2f, 0.05f)), steel);
            Steel("SpaceExcalibur_Armor_02").Fill(0.42f, 1.9f, 2.7f).Put(j, P(0f, 0.6f, 1.2f), P(0f, 0f, 90f));
            Steel("Cylinderical_Joint", Iron).Fill(1.5f, 0.9f, 0.9f).Put(j, P(0f, 0f, -0.1f));
            Steel("Cylinderical_Joint", Iron).Fill(1.3f, 0.7f, 0.7f).Put(t);
            Bit(t, "Blade", Foundry.Hull("breaker jaw blade", Rib(-0.1f, 1.35f, 0.75f, 0.2f), Rib(0.7f, 1.5f, 0.7f, 0.2f, 0.05f), Rib(1.5f, 1f, 0.55f, 0.16f, -0.15f), Rib(2.2f, 0.28f, 0.34f, 0.08f, -0.6f)), k % 2 == 0 ? steel : dark);
            Bit(t, "Edge", Foundry.Rod("breaker jaw edge", 4, 0.16f, 0.03f, P(0f, 0.42f, 0f), P(0f, 0.5f, 0.8f), P(0f, 0.24f, 1.6f), P(0f, -0.35f, 2.3f), P(0f, -0.95f, 2.6f)), dark);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int n = 0; n < 4; n++) Bit(j, "Tooth", Foundry.Rod("breaker jaw tooth" + n, 4, 0.2f, 0.02f, P(0f, 0f, 0f), P(0f, -0.3f, 0.12f), P(0f, -0.55f, 0.36f)), dark, P(s * 0.55f, -0.4f, 0.35f + n * 0.58f));
                for (int n = 0; n < 3; n++) Bit(t, "Tooth", Foundry.Rod("breaker blade tooth" + n, 4, 0.17f, 0.02f, P(0f, 0f, 0f), P(0f, -0.26f, 0.12f), P(0f, -0.46f, 0.34f)), dark, P(s * (0.45f - 0.1f * n), -0.24f - 0.08f * n, 0.2f + n * 0.52f));
            }
            Forms.Put(j, "Rime", new Sculpt().Lump(P(0.1f, 0.78f, 0.7f), P(0.75f, 0.24f, 0.9f), Quaternion.identity, 0.19f, 8, 4), snow);
            Kitbash.Join(t); Kitbash.Join(j, t);
            jaws[k] = Bones.Bend(j, Vector3.right, -92f, 16f, 1.7f, 0.65f);
            tips[k] = Bones.Bend(t, Vector3.right, -20f, 46f, 2.1f, 0.6f);
            return j;
        }

        /// <summary>A grab arm at the shoulder: it braces against the shaft, and when there is no shaft it throws what she has cut.</summary>
        void BuildArm(int i)
        {
            float s = i == 0 ? -1f : 1f;
            Steel("Bridge_TurretRotator", Iron).Fill(1.2f, 1.3f, 1.3f).Put(ship, P(s * 2.7f, 0.95f, 1.2f), P(0f, s * 90f, 0f));
            Transform upper = Turns(Pivot(ship, "Arm", P(s * 3f, 1.05f, 1.2f))), lower = Pivot(upper, "Forearm", P(0f, 0f, 2.7f)), hand = Pivot(lower, "Grab", P(0f, 0f, 2.6f));
            Steel("MeteorMantis_Arm").Fill(0.95f, 1.15f, 3f).Mirror(s < 0).Pivot(0f, 0f, -0.9f).Put(upper);
            Steel("Cylinderical_Joint", Iron).Fill(0.95f, 0.95f, 0.95f).Put(lower);
            Steel("ProtonLegacy_Arm").Fill(0.85f, 0.95f, 2.8f).Mirror(s < 0).Pivot(0f, 0f, -0.9f).Put(lower);
            Steel("Cylinderical_Connector", Iron).Fill(0.72f, 0.72f, 0.7f).Put(hand);
            for (int k = 0; k < 3; k++)
            {
                float a = k * Tunnel.TwoPi / 3f + 0.5f;
                Transform f = Pivot(hand, "Finger", Around.At(a, 0.36f, 0.3f), Quaternion.LookRotation(Vector3.forward, Around.At(a, 1f)));
                Bit(f, "Finger", Foundry.Hull("breaker finger", Rib(-0.1f, 0.42f, 0.36f, 0.08f), Rib(0.5f, 0.46f, 0.34f, 0.08f, 0.14f), Rib(1.05f, 0.32f, 0.26f, 0.06f, 0.05f), Rib(1.5f, 0.1f, 0.12f, 0.02f, -0.32f)), k == 0 ? steel : dark);
                Kitbash.Join(f);
                fingers[i * 3 + k] = Bones.Bend(f, Vector3.right, -62f, 22f, 2.6f, 0.6f);
            }
            held[i] = Pivot(hand, "Held Ice", P(0f, 0f, 1.25f));
            Bit(held[i], "Ice", Stones.Mesh(0.8f, 1, 0.28f, i + 2), ice);
            Kitbash.Join(hand, fingers[i * 3].T, fingers[i * 3 + 1].T, fingers[i * 3 + 2].T, held[i]); Kitbash.Join(lower, hand); Kitbash.Join(upper, lower);
            arms[i] = Bones.Arm(upper, lower, hand, 1.7f, 0.7f);
            arms[i].Elbow = P(s, 0.9f, -0.2f);
        }

        /// <summary>A winter's ice on her: snow lying on whatever is level, glazed blocks caught in the angles, icicles under the edges.</summary>
        void BuildRime()
        {
            Sculpt lying = new Sculpt(), hung = new Sculpt();
            for (int k = 0; k < 15; k++)
            {
                float h = Forms.Hash(k, 41), g = Forms.Hash(k, 42), s = k % 2 * 2 - 1;
                lying.Lump(P(s * (1.6f + 1.1f * g), 1f + 0.12f * h, -5.8f + 7.6f * k / 14f), P(0.5f + 0.5f * h, 0.2f + 0.12f * g, 0.7f + 0.5f * g), Quaternion.Euler(0f, 60f * h, s * -7f), 0.19f, 8, 4);
            }
            lying.Lump(P(0.2f, 2.7f, -3.9f), P(1f, 0.24f, 1f), Quaternion.identity, 0.19f, 9, 4).Lump(P(-0.6f, 1.35f, 1.5f), P(1.1f, 0.3f, 0.8f), Quaternion.Euler(8f, 0f, 0f), 0.19f, 9, 4);
            for (int k = 0; k < 26; k++)
            {
                float h = Forms.Hash(k, 51), s = k % 2 * 2 - 1, z = -5.6f + 7.8f * (k / 2) / 12f, len = 0.35f + 0.9f * h * h;
                Vector3 p = P(s * (2.95f - 0.15f * h), -0.2f, z);
                if (k % 5 == 4) p = P(s * 1.3f * h, 1.35f, -2.2f);
                hung.Tube(new[] { p + P(0f, 0.25f, 0f), p + P(0f, -len * 0.5f, 0f), p + P(0f, -len, 0f) }, new[] { 0.13f, 0.07f, 0f }, 5);
            }
            Forms.Put(ship, "Rime", lying, snow);
            Forms.Put(ship, "Icicles", hung, ice);
            for (int k = 0; k < 6; k++) Bit(ship, "Glaze", Stones.Mesh(0.55f, 1, 0.32f, k), ice, P((k % 2 * 2 - 1) * 2.35f, 0.95f, -4.6f + 1.15f * k), P(k * 40f, k * 70f, 0f));
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            yield return Throw(Halved ? 3 : 2);
            float first = G.Player.Angle;
            yield return Ram(first);
            yield return BackOff(Halved ? 3.2f : 3.5f);
            // You are shut in now, between two ridges, and she takes the whole of whichever half you are in.
            yield return Ram(Mathf.Abs(Tunnel.Delta(first, G.Player.Angle)) < Mathf.PI * 0.5f ? first : Tunnel.Wrap(first + Mathf.PI));
            yield return BackOff(Halved ? 3.2f : 3.5f);
            if (Halved)
            {
                gape = 0.7f;
                yield return Until(Wave(Floe.Powder, 0.95f, 0.8f, 0.44f, G.Player.Angle + (Random.value < 0.5f ? -0.7f : 0.7f), G.Player.Angle + Mathf.PI));
                gape = 0.25f;
            }
            yield return Wait(0.4f);
        }

        /// <summary>An arm draws back with a block of ice in its grab and lets it go down your lane.</summary>
        IEnumerator Throw(int count)
        {
            for (int n = 0; n < count; n++)
            {
                int i = n % 2;
                held[i].gameObject.SetActive(true);
                yield return Wait(0.25f);
                throws[i].Go();
                while (!throws[i].Landed && throws[i].Busy) yield return null;
                held[i].gameObject.SetActive(false);
                Hurl(G.Player.Angle, new Color(0.45f, 0.62f, 0.8f), 1.2f, 13f, 0f, 2.5f, 6);
                keel.Kick(P(i == 0 ? 0.8f : -0.8f, 0f, 0.8f), P(0f, i == 0 ? 14f : -14f, 0f));
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.6f);
                yield return Wait(0.95f);
            }
            yield return Wait(0.5f);
        }

        /// <summary>Through the ring on your side of it, jaws wide and turning. As her shoulders go through, the ice splits at both ends of her stroke.</summary>
        IEnumerator Ram(float angle)
        {
            heading = Bow; gape = 1f; turning = 430f; ramming = 1f; braced = true;
            AudioHub.I.Play(Sfx.Ice, 0.7f, 0.6f);
            StartCoroutine(SplitIce(angle));
            yield return Charge(angle, RamOut, 1.45f, 1.05f);
            heading = Idle; gape = 0.2f; turning = 60f; ramming = 0f; braced = false;
        }

        IEnumerator SplitIce(float angle)
        {
            while (State == St.Fight && !(ramming > 0f && CurrentZ < 3f)) yield return null;
            if (State != St.Fight) yield break;
            foreach (IceRidge r in ridges) if (r != null && !r.Dead) r.Clear();
            ridges.Clear();
            Juice.I.Shake(0.6f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.7f);
            for (int s = -1; s <= 1; s += 2) ridges.Add(IceRidge.Open(G, angle + s * Reach, 1.1f, Halved ? 14f : 12f));
        }

        /// <summary>She backs down her own shaft for another run, and the plates round the bridge spring up off the heat.</summary>
        IEnumerator BackOff(float seconds)
        {
            heading = Bared; gape = 0f;
            sprung.Show(seconds + 0.7f);
            yield return Retreat(Z + 3f, 0.7f);
            yield return Wait(seconds * 0.45f);
            // She answers from the lamp's own mast, either side of you.
            for (int i = 0; i < (Halved ? 4 : 3); i++)
            {
                G.Shots.FireEnemy(beam.position, G.Player.Angle + (i % 2 == 0 ? 0.42f : -0.42f), 14f, 1f);
                yield return Wait(0.28f);
            }
            yield return Wait(seconds * 0.55f - (Halved ? 1.12f : 0.84f));
            sprung.Hide();
            heading = Idle;
            yield return Home(0.7f);
        }

        protected override void OnLit(Part p, bool lit)
        {
            if (!lit) return;
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.6f);
            Effects.I.Sparkle(blaze.position, Floe.Powder, 16, 2f);
        }

        /// <summary>Half gone: one jaw hangs broken off its ram, an engine is out, a plate has gone and the lamp is failing.</summary>
        protected override void OnHalved()
        {
            tips[1].Limp = true; tips[1].Droop = 44f;
            fires[1].gameObject.SetActive(false);
            Vfx.I.Fireball(ship.TransformPoint(P(1.45f, 0.4f, -6.5f)), 1.7f, Hot);
            Bones.Shed(plates[4].T, P(1.5f, 4f, -3f));
            lampOut = 0.4f;
            keel.Kick(P(0f, -1.4f, 1.5f), P(0f, 0f, 24f));
            AudioHub.I.Play(Sfx.Ice, 0.9f, 0.5f);
        }

        /// <summary>Coming through, she is what her turning jaws sweep; the hull behind them is inside that.</summary>
        protected internal override bool Touches(Vector2 at, float hull)
        {
            Vector3 p = CentrePos;
            return Vector2.Distance(new Vector2(p.x, p.y), at) < Sweep + hull;
        }

        protected override void Pose(float dt)
        {
            CoreOpen = State == St.Fight && sprung.Open(Core);
            Around.Fade(backlight, CurrentZ - Z);
            blaze.gameObject.SetActive(CoreOpen);
            bool lit = State != St.Dying && (lampOut <= 0f || Mathf.PerlinNoise(FightTime * 9f, 0.3f) > lampOut);
            if (beam.gameObject.activeSelf != lit) beam.gameObject.SetActive(lit);
            if (State == St.Dying) return;

            // Past the camera all her length has to be gone by before she is brought round again.
            way.localPosition = P(0f, 0f, CurrentZ < 0f ? CurrentZ * 1.25f : 0f);
            float off = Quaternion.Angle(way.localRotation, heading);
            way.localRotation = Quaternion.RotateTowards(way.localRotation, heading, dt * Mathf.Clamp(off * 2.6f, 8f, 150f));

            spin = Mathf.MoveTowards(spin, turning, dt * 520f);
            turn += spin * dt;
            prow.localRotation = Quaternion.Euler(0f, 0f, turn);
            for (int k = 0; k < Rollers; k++) rollers[k].localRotation *= Quaternion.Euler(0f, 0f, -spin * 1.9f * dt);
            for (int k = 0; k < Jaws; k++)
            {
                // Closed to bore, wide to ram, and working against one another between.
                float chew = ramming > 0f ? 0f : 9f * Mathf.Sin(FightTime * 2.2f + k * Mathf.PI * 0.5f);
                jaws[k].Aim = Mathf.Lerp(8f, -84f, gape) + chew;
                tips[k].Aim = Mathf.Lerp(16f, 34f, gape) - chew * 0.5f;
            }
            for (int k = 0; k < Plates; k++) if (plates[k].T != null) plates[k].Aim = CoreOpen ? -118f : 0f;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                throws[i].Tick(dt);
                Vector3 rest = P(s * 4.4f, -0.6f, 4.2f);
                // To ram she folds them back along her sides.
                arms[i].Reach = braced ? P(s * 3.7f, 0.4f, -3f) : throws[i].Mix(rest, P(s * 5.6f, 3.4f, -0.6f), P(s * 3.9f, 0.6f, 6.1f));
                for (int k = 0; k < 3; k++) fingers[i * 3 + k].Aim = held[i].gameObject.activeSelf && !braced ? -6f : braced ? 14f : -40f;
            }
            if (PlayerReady) lamp.Track(G.Player.Position);
            if (ramming > 0f && CurrentZ > -6f && Random.value < dt * 30f) Effects.I.Sparkle(prow.position + Random.insideUnitSphere * 3f, Floe.Powder, 3, 2.2f);
        }

        /// <summary>The jaws seize one at a time, half shut on nothing. The lamp goes out. Then she begins to slide, and goes back down the shaft stern
        /// first, slowly and then not slowly, striking the walls.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            blaze.gameObject.SetActive(false);
            foreach (IceRidge r in ridges) if (r != null && !r.Dead) r.Clear();
            float a0 = BodyAngle, o0 = BodyOut, z0 = CurrentZ, still = spin;
            Quaternion hung = way.localRotation;
            for (int k = 0; k < Jaws; k++)
            {
                jaws[k].Aim = -22f - 9f * k; tips[k].Aim = 30f;
                jaws[k].Kick(k % 2 == 0 ? 90f : -90f);
                Effects.I.Sparks(jaws[k].T.position, Hot, 12);
                AudioHub.I.Play(Sfx.Hit, 0.9f, 0.7f - 0.1f * k);
                Juice.I.Shake(0.25f);
                for (float t = 0f; t < 0.42f; t += Time.deltaTime)
                {
                    float e = Tunnel.EaseInOut((k + t / 0.42f) / Jaws);
                    BodyAngle = a0; BodyOut = Mathf.Lerp(o0, 0f, e); CurrentZ = Mathf.Lerp(z0, Z, e);
                    spin = Mathf.Lerp(still, 0f, e);
                    // The bearing binds: it stops, slips, and stops.
                    if (Mathf.Repeat(t * 9f, 1f) < 0.6f) turn += spin * Time.deltaTime;
                    prow.localRotation = Quaternion.Euler(0f, 0f, turn);
                    way.localRotation = Quaternion.Slerp(hung, Idle, e);
                    yield return null;
                }
                jaws[k].Limp = true; jaws[k].Droop = -30f - 7f * k;
            }
            foreach (Transform f in fires) f.gameObject.SetActive(false);
            foreach (Skeleton.Limb l in arms) l.Limp = true;
            yield return Wait(0.5f);
            // One last flicker, and the lamp is out.
            beam.gameObject.SetActive(true);
            yield return Wait(0.35f);
            beam.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.Ping, 0.5f, 0.4f);
            yield return Wait(0.45f);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.45f);
            float next = 0.7f, side = 0f;
            for (float t = 0f; t < 3.1f; t += Time.deltaTime)
            {
                float e = t / 3.1f;
                CurrentZ = Z + 108f * e * e * e + 3f * e;
                BodyOut = 0.12f * Mathf.Abs(Mathf.Sin(side)) * e; BodyAngle = side * 1.7f;
                way.localRotation = Idle * Quaternion.Euler(-16f * e, 10f * Mathf.Sin(t * 1.1f) * e, 22f * e);
                if (t > next)
                {
                    next = t + Mathf.Lerp(0.6f, 0.25f, e); side += 1.3f;
                    Vector3 at = CentrePos + (Vector3)(Random.insideUnitCircle.normalized * 4f);
                    Effects.I.Debris(at, Floe.Powder, 9, 2.4f); Effects.I.Sparkle(at, Floe.Powder, 12, 3f); Effects.I.Sparks(at, Hot, 8);
                    AudioHub.I.Play(Sfx.Hit, 0.7f * (1f - 0.6f * e), 0.5f);
                    Juice.I.Shake(0.22f * (1f - e));
                }
                yield return null;
            }
            Juice.I.Flash(new Color(0.6f, 0.8f, 1f), 0.12f);
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.35f);
            HideAll();
        }
    }

    /// <summary>
    /// The ice split along one line down the tunnel (RSG-T132): a ridge of blades thrown up from outside the ring to well inside it. It is as
    /// wide as it is drawn and can't be flown over; a roll goes across the middle, past the points of it.
    /// </summary>
    public sealed class IceRidge : Standing
    {
        const float Inner = 0.76f, Outer = 1.75f, Half = 0.105f;
        float angle;
        Transform model;
        MeshRenderer mark;
        readonly List<Transform> blades = new List<Transform>();

        public static IceRidge Open(Game g, float angle, float warn, float hold)
        {
            IceRidge r = New<IceRidge>(g.HazardRoot, "Ice Ridge", warn, hold, true);
            r.angle = Tunnel.Wrap(angle);
            r.mark = Mark(r.transform, r.angle, Half);
            r.model = new GameObject("Model").transform;
            r.model.SetParent(r.transform, false);
            r.model.localRotation = Quaternion.Euler(0f, 0f, r.angle * Mathf.Rad2Deg);
            r.model.localScale = Vector3.one * Tunnel.RingRadius;
            Material clear = Skins.Of(Surface.Ice, new Color(0.3f, 0.5f, 0.68f), 5f, 0.2f), deep = Skins.Of(Surface.Ice, new Color(0.12f, 0.26f, 0.44f), 5f, 0.14f);
            for (int i = 0; i < 15; i++)
            {
                // Along the tunnel and up out of the wall: tall in the middle, lower each way, leaning as they were shoved.
                float h = Forms.Hash(i, 61), z = (i % 5 - 2f) * 0.15f, side = (i / 5 - 1f) * 0.05f, tall = (i / 5 == 1 ? 1f : 0.74f + 0.2f * h) - 0.07f * Mathf.Abs(i % 5 - 2);
                Transform b = Pivot(r.model, "Blade", P(Outer, side, z), Quaternion.Euler(0f, 0f, 6f * (h - 0.5f)));
                Bit(b, "Ice", Foundry.Hull($"ridge blade{i % 5}{i / 5}", Rib(0f, 0.2f, 0.12f, 0.03f), Rib(0.45f, 0.17f, 0.11f, 0.03f), Rib(0.8f, 0.1f, 0.07f, 0.02f), Rib(1f, 0.02f, 0.015f, 0.004f)), i % 3 == 1 ? deep : clear, Vector3.zero, P(0f, -90f, 0f)).localScale = new Vector3(1f, 1f, tall * (Outer - Inner));
                r.blades.Add(b);
            }
            for (int i = 0; i < 6; i++) Bit(r.model, "Rubble", Stones.Mesh(0.13f, 1, 0.34f, i), i % 2 == 0 ? clear : Floe.Snow, P(1.72f - 0.05f * (i % 3), (i % 2 * 2 - 1) * 0.07f, (i - 2.5f) * 0.14f), P(i * 50f, i * 80f, 0f));
            r.Draw(0f);
            g.AddHazard(r);
            return r;
        }

        /// <summary>It gives way early: another ridge has taken the strain.</summary>
        public void Clear() => Hold = Mathf.Min(Hold, Mathf.Max(0f, Age - WarnTime));

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float c = Mathf.Cos(-angle), s = Mathf.Sin(-angle);
            var q = new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
            return q.x > Inner - hull && q.x < Outer + hull && Mathf.Abs(q.y) < Half + hull;
        }

        protected override void Draw(float dt)
        {
            mark.enabled = Age < WarnTime && Blink;
            // It shows as a low broken line while it warns, then stands up all at once.
            float up = Age < WarnTime ? 0.16f * Warned01 : Left01 > 0f ? 1f - Left01 : 1f;
            float burst = Mathf.Clamp01((Age - WarnTime + 0.14f) / 0.14f);
            if (Age < WarnTime) up = Mathf.Lerp(up, 1f, burst * burst);
            for (int i = 0; i < blades.Count; i++) blades[i].localScale = new Vector3(Mathf.Max(0.02f, up), 1f, 1f);
            model.localPosition = new Vector3(0f, 0f, Left01 > 0f ? -14f * Left01 * Left01 : 0f);
        }

        protected override void OnStrike()
        {
            AudioHub.I.Play(Sfx.Ice, 0.8f, 1.2f);
            Vector3 at = Tunnel.Ring(angle);
            Effects.I.Debris(at, Floe.Powder, 12, 2f);
            Effects.I.Sparkle(at, Floe.Powder, 18, 3.2f);
            Juice.I.Shake(0.25f);
        }
    }
}
