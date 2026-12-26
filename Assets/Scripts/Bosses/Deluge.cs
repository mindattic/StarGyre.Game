using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Graft;

namespace StarGyre
{
    /// <summary>
    /// Stage 44, THE DELUGE (RSG-T132): the machine that was built to hold the river in its bed. An armoured carrier's hull reared up between four
    /// jointed legs that stand across the whole canyon, the upper pair planted while the hull works above them, the lower pair
    /// folded up behind her until she needs them (RSG-T349); and in her belly, turned on you, a slewing ring of
    /// six projector gates. She opens them one after another, in an order that her lamps show first, and lava comes down the lane of each. The
    /// control bridge is behind gate six, and gate six is always the last. Once it has run dry it stands open.
    /// </summary>
    public sealed class Deluge : KitBoss
    {
        static readonly Color Bridge = new Color(0.2f, 0.75f, 1f), Lava = new Color(1f, 0.38f, 0.06f), Paint = new Color(0.78f, 0.52f, 0.32f), Iron = new Color(0.4f, 0.37f, 0.36f);
        const int Gates = 6, Six = 5;
        const float Seat = 3.75f, Upper = 11.5f, Lower = 13.5f, River = -23f;
        static readonly Quaternion Reared = Quaternion.LookRotation(P(0f, 0.93f, -0.37f), P(0f, 0.37f, 0.93f));      // bow up and over you, belly to you

        // Which gates run, from nought; six comes last in every one of them. Its two neighbours never both run late: that would shut you in under it.
        static readonly int[][] Orders = { new[] { 0, 3, 1, Six }, new[] { 4, 0, 2, Six }, new[] { 3, 1, 2, Six }, new[] { 4, 2, 0, Six } };
        static readonly int[][] Harder = { new[] { 0, 3, 1, 4, Six }, new[] { 4, 2, 0, 3, Six }, new[] { 1, 3, 4, 2, Six } };

        /// <summary>Only from the lanes gate six stands over can you see in through it.</summary>
        sealed class ThroughSix : Lock
        {
            public float Left;
            public override void Tick(float dt, KitBoss boss) => Left -= dt;
            public override bool Open(Part p) => Left > 0f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Left > 0f ? ((Deluge)boss).LaneOf(Six) : float.NaN;
        }

        readonly Transform[] gates = new Transform[Gates], glows = new Transform[Gates], feet = new Transform[4];
        readonly MeshRenderer[] lamps = new MeshRenderer[Gates];
        readonly Skeleton.Hinge[] shutters = new Skeleton.Hinge[Gates * 3], sides = new Skeleton.Hinge[2];
        readonly Skeleton.Limb[] legs = new Skeleton.Limb[4];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        readonly Transform[] muzzles = new Transform[2];
        readonly float[] open = new float[Gates], shown = new float[Gates];
        readonly Vector3[] planted = new Vector3[4];
        readonly Skeleton.Beat stamp = new Skeleton.Beat(0.75f, 0.16f, 0.35f, 0.9f);
        readonly List<LavaFall> falls = new List<LavaFall>();
        readonly List<Transform> moving = new List<Transform>(), fires = new List<Transform>();
        ThroughSix six;
        Skeleton.Float keel;
        Transform ship, ring, backlight, glare;
        Material plate, dark, steel, burnt;
        float slew, slewTo, slewRate, split, drop, brace, curl;
        int step, stamper;

        protected override float Uptime => 0.24f;
        protected override float Grade => 0.45f;
        protected override bool HullTurns => false;
        internal float LaneOf(int gate) => Tunnel.Wrap(Mathf.PI * 0.5f - gate * Tunnel.TwoPi / Gates + slewTo);

        // ---------------------------------------------------------------- the machine

        Transform Turns(Transform t) { moving.Add(t); return t; }
        static Kitbash.Job Steel(string name, Color? tint = null) => Of(name, tint ?? Paint);

        /// <summary>Built bow to +z, deck to +y, belly down; then reared up.</summary>
        protected override void Build()
        {
            Body.Radius = R * 0.72f;
            plate = Skins.Of(Surface.Plate, new Color(0.36f, 0.24f, 0.16f), 1.6f, 0.05f);
            dark = Skins.Of(Surface.Plate, new Color(0.1f, 0.09f, 0.09f), 1.2f, 0.03f);
            steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.29f, 0.29f), 1.4f, 0.05f);
            burnt = Skins.Of(Surface.Molten, new Color(0.12f, 0.06f, 0.05f), 1.6f, 0.2f, new Color(1.2f, 0.36f, 0.07f));
            backlight = Around.Backlight(Hull, new Color(1f, 0.42f, 0.16f), 0.3f, R * 4.2f);
            ship = Pivot(Hull, "Machine", Vector3.zero, Reared);
            for (int i = 0; i < 2; i++) BuildSide(i);
            BuildSpine();
            BuildRing();
            for (int k = 0; k < 4; k++) BuildLeg(k);
            Kitbash.Join(ship, moving.ToArray());
            keel = Bones.Hang(ship, 0.55f, 0.75f);
            keel.Breath = 0.07f; keel.Roll = 0.35f;
            Guard(six = new ThroughSix(), Core);
        }

        /// <summary>Half of her: she is built in two shells on one keel, which is where she will break.</summary>
        void BuildSide(int i)
        {
            float s = i == 0 ? -1f : 1f;
            Transform h = Turns(Pivot(ship, "Shell", P(s * 0.6f, 1.8f, 0f)));
            Vector3 At(float x, float y, float z) => P(s * (x - 0.6f), y - 1.8f, z);
            Steel("GalacticLeopard_Main_Storage").Fill(4.2f, 3.4f, 7f).Mirror(s < 0).Put(h, At(2.6f, 1.6f, -0.4f), P(0f, 180f, 0f));
            Steel("VoidWhale_Main_Side").Fill(1.6f, 3f, 8.6f).Mirror(s < 0).Put(h, At(4.9f, 1.5f, -0.2f), P(0f, 180f, 0f));
            Steel("GalacticLeopard_Main_Forepart").Fill(3.4f, 2.4f, 5f).Mirror(s < 0).Put(h, At(1.9f, 1.7f, 5f), P(0f, 180f, 0f));
            Steel("GalacticLeopard_Main_Engine").Fill(2.6f, 3.4f, 3.6f).Mirror(s < 0).Put(h, At(2.4f, 1.8f, -5f));
            Steel("GalacticLeopard_Parts_Fender", Iron).Fill(1.3f, 1.4f, 7.4f).Mirror(s < 0).Put(h, At(5.5f, 0.2f, 0f), P(0f, 180f, 0f));
            // Tanks and pumps down the flank: what lifts the river.
            for (int k = 0; k < 3; k++)
            {
                Steel("Storage_Tank", k == 1 ? Paint : Iron).Fill(1.5f, 1.5f, 2.4f).Put(h, At(5.6f, 2.5f, -2.8f + 2.8f * k));
                Bit(h, "Main", Foundry.Rod($"deluge main{s}{k}", 8, 0.34f, 0.3f, At(5.9f, 1.9f, -2.8f + 2.8f * k), At(6.2f, 0.6f, -2.5f + 2.6f * k), At(5.4f, -0.5f, -2f + 2f * k), At(4.4f, -0.7f, -1.4f + 1.4f * k)), burnt);
                Steel("Cylinderical_Connector", Iron).Fill(0.95f, 0.95f, 0.5f).Put(h, At(6.15f, 0.7f, -2.5f + 2.6f * k), P(80f, 0f, 0f));
            }
            for (int k = 0; k < 2; k++)
            {
                Steel("CraizanStar_Thruster", Iron).Fill(1.5f, 1.5f, 2.2f).Put(h, At(1.5f + 1.9f * k, 2f, -7f));
                Transform f = Exhaust.Make(h, 0.5f, 2.2f, new Color(1f, 0.5f, 0.18f), At(1.5f + 1.9f * k, 2f, -8.1f), Quaternion.identity);
                fires.Add(f); 
            }
            Steel("GalacticLeopard_Parts_Turret", Iron).Fill(1.6f, 1f, 2f).Put(h, At(3f, 3.6f, 3.4f), P(0f, 180f, 0f));
            // The broken edge, dark until she opens: decks and girders cut through.
            for (int k = 0; k < 6; k++) Bit(h, "Deck", MeshKit.Box(P(1.6f, 0.14f, 1.9f)), dark, At(1.1f, 0.6f + 0.5f * (k % 3), -4f + 1.7f * k), P(0f, 0f, s * 4f));
            // A twin gun at the shoulder of each shell.
            Transform mount = Pivot(h, "Mount", At(3.9f, -0.1f, 4.9f), Quaternion.LookRotation(Vector3.down, Vector3.forward)), barrel = Pivot(mount, "Barrels", P(0f, 0f, 0.5f));
            Steel("Bridge_TurretRotator", Iron).Fill(1.1f, 1.1f, 1f).Put(mount);
            for (int e = -1; e <= 1; e += 2) Steel("CraizanStar_TurretBarrel", Iron).Fill(0.34f, 0.5f, 2.6f).Pivot(0f, 0f, -0.7f).Put(barrel, P(e * 0.32f, 0f, 0f));
            muzzles[i] = Pivot(barrel, "Muzzle", P(0f, 0f, 2.3f));
            Kitbash.Join(barrel, muzzles[i]); Kitbash.Join(mount, barrel);
            var keep = new List<Transform> { mount };
            keep.AddRange(fires.GetRange(i * 2, 2));
            Kitbash.Join(h, keep.ToArray());
            guns[i] = Bones.Gun(mount, barrel, 75f, 60f, 60f, 110f);
            sides[i] = Bones.Bend(h, Vector3.forward * s, 0f, 62f, 0.5f, 0.6f);
        }

        /// <summary>The keel both shells hang on, and at the head of it her old bridge, long empty.</summary>
        void BuildSpine()
        {
            Steel("VoidWhale_Main_Ridge", Iron).Fill(2.2f, 1.6f, 12f).Put(ship, P(0f, 3.6f, 0f));
            Steel("GalacticLeopard_Parts_ControlRoom").Fill(3.8f, 1.6f, 2.8f).Put(ship, P(0f, 2.6f, 7.2f), P(0f, 180f, 0f));
            Steel("Bridge_Dish", Iron).Fill(2f, 2f, 0.6f).Put(ship, P(1.3f, 4.1f, 5.6f), P(-60f, 160f, 0f));
            for (int k = 0; k < 2; k++) Steel("Bridge_Antenna", Iron).Fill(0.2f, 3.4f, 0.2f).Pivot(0f, -1f, 0f).Put(ship, P(-0.9f + 1.4f * k, 3.4f, 7.4f - k), P(20f, 0f, 8f - 16f * k));
            Bit(ship, "Well", Shipwright.Turned("deluge well", 24, -1.3f, 4.4f, -1f, 5f, -0.6f, 5.1f, 0.4f, 4.6f, 0.4f, 0f), dark, P(0f, 0.3f, 0f), P(90f, 0f, 0f));
        }

        /// <summary>The slewing ring in her belly. Its -z is down out of the belly, toward you: a toothed race, six gate housings on it, and between them the hub the mains
        /// feed. Each gate is a deep barrel shut by three leaves, with its lamps on the rim beside it: one for gate one, two for gate two.</summary>
        void BuildRing()
        {
            ring = Turns(Pivot(ship, "Slewing Ring", P(0f, -0.9f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.forward)));
            Bit(ring, "Race", Shipwright.Turned("deluge race", 30, 0.6f, 1.8f, -0.2f, 1.9f, -0.2f, 2.2f, 0.15f, 2.4f, 0.1f, 4.7f, -0.35f, 4.9f, -0.3f, 5.2f, 0.1f, 5.4f, 0.6f, 5.1f, 0.6f, 2f), plate);
            for (int k = 0; k < 36; k++) Bit(ring, "Tooth", MeshKit.Box(P(0.32f, 0.3f, 0.5f)), steel, Around.At(k * Tunnel.TwoPi / 36f, 5.4f, 0.2f), P(0f, 0f, k * 10f));
            Steel("Cylinderical_CoreShort", Iron).Fill(3.4f, 3.4f, 1.2f).Put(ring, P(0f, 0f, 0f));
            Bit(ring, "Hub", Shipwright.Turned("deluge hub", 16, -1.2f, 0f, -1.15f, 0.62f, -0.85f, 0.7f, -0.8f, 1.1f, -0.5f, 1.45f, 0f, 1.5f), steel);
            var keep = new List<Transform>();
            for (int k = 0; k < Gates; k++)
            {
                float a = Mathf.PI * 0.5f - k * Tunnel.TwoPi / Gates;
                Transform g = gates[k] = Pivot(ring, "Gate " + (k + 1), Around.At(a, Seat, -0.1f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f));
                keep.Add(g);
                Bit(g, "Housing", Shipwright.Turned("deluge housing", 18, 0.5f, 0f, 0.5f, 0.95f, -0.4f, 1.08f, -0.95f, 1.16f, -0.95f, 1.4f, -0.6f, 1.55f, 0f, 1.5f, 1.2f, 1.05f, 1.2f, 0f), k == Six ? steel : plate);
                for (int n = 0; n < 6; n++) { float b = n * 1.047f + 0.52f; Bit(g, "Clamp", MeshKit.Box(P(0.5f, 0.34f, 1.2f)), dark, Around.At(b, 1.56f, -0.2f), P(0f, 0f, b * Mathf.Rad2Deg)); }
                Bit(g, "Feed", Foundry.Rod("deluge feed", 8, 0.42f, 0.36f, P(0f, -1.3f, 0f), P(0f, -1.75f, -0.5f), P(0f, -2.3f, -0.45f), P(0f, -2.7f, 0f)), burnt);
                // Scorched where it has run: slag hanging off the lower lip.
                for (int n = 0; n < 5; n++) Bit(g, "Slag", Stones.Mesh(0.2f + 0.05f * (n % 3), 1, 0.3f, n), burnt, Around.At(-Mathf.PI * 0.5f + (n - 2) * 0.35f, 1.36f, -0.95f));
                // Its number, told in lamps on the outer rim.
                var tally = new Sculpt();
                for (int n = 0; n <= k; n++) { float b = Mathf.PI * 0.5f + (n - k * 0.5f) * 0.24f; tally.Box(Around.At(b, 1.62f, -0.72f), P(0.2f, 0.17f, 0.3f), Quaternion.Euler(0f, 0f, b * Mathf.Rad2Deg - 90f)); }
                lamps[k] = MeshKit.Child(g, "Tally", tally.Done("deluge tally" + k), Look.Glow(Lava, 1.6f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
                Transform glow = glows[k] = Pivot(g, "Fire", P(0f, 0f, 0.1f));
                Bit(glow, "Melt", MeshKit.Ico(0.92f, 2, 0.1f, k), Skins.Of(Surface.Molten, new Color(0.5f, 0.16f, 0.05f), 0.9f, 0.9f, new Color(2.4f, 0.9f, 0.2f))).localScale = new Vector3(1f, 1f, 0.45f);
                MeshKit.Child(glow, "Heat", Look.HaloCard, Look.Halo(Lava, 0.5f), P(0f, 0f, -0.9f), Vector3.zero, 4.2f);
                var own = new List<Transform> { lamps[k].transform, glow };
                for (int n = 0; n < 3; n++)
                {
                    float b = n * Tunnel.TwoPi / 3f + 0.4f;
                    Transform l = Pivot(g, "Leaf", Around.At(b, 1.12f, -0.62f), Quaternion.LookRotation(Around.At(b, -1f), Vector3.back));
                    Bit(l, "Leaf", Foundry.Hull("deluge leaf", Rib(-0.12f, 1.75f, 0.22f, 0.06f), Rib(0.4f, 1.35f, 0.26f, 0.07f, 0.05f), Rib(1.02f, 0.2f, 0.2f, 0.05f, 0.08f)), k == Six ? steel : dark);
                    Bit(l, "Rib", Foundry.Rod("deluge leaf rib", 4, 0.11f, 0.05f, P(0f, 0.16f, 0f), P(0f, 0.26f, 0.45f), P(0f, 0.2f, 0.95f)), plate);
                    Kitbash.Join(l);
                    shutters[k * 3 + n] = Bones.Bend(l, Vector3.right, -106f, 2f, 3f, 0.6f);
                    own.Add(l);
                }
                if (k == Six)
                {
                    // The control bridge, down inside the barrel: a pressure hull with its lit consoles in a ring.
                    Transform seat = Pivot(g, "Control Bridge", P(0f, 0f, 0f));
                    own.Add(seat);
                    Bit(seat, "Cab", Shipwright.Turned("deluge cab", 12, 0.1f, 0.5f, -0.24f, 0.56f, -0.3f, 0.7f, -0.1f, 0.86f, 0.4f, 0.8f, 0.4f, 0f), steel);
                    for (int n = 0; n < 6; n++) { float b = n * 1.047f; Bit(seat, "Mullion", Foundry.Rod("deluge mullion" + n, 4, 0.06f, 0.045f, Around.At(b, 0.78f, -0.22f), Around.At(b, 0.42f, -0.46f), Around.At(b, 0f, -0.54f)), dark); }
                    Kitbash.Join(seat);
                    Heart("Control Bridge", 100, Bridge, 0.4f, -1.2f);
                    Ride(Core, seat);
                    for (int n = 0; n < 6; n++) Lamp(Core.T, MeshKit.Box(P(0.42f, 0.12f, 0.08f)), Around.At(n * 1.047f + 0.52f, 0.54f, -0.3f)).localRotation = Quaternion.Euler(0f, 0f, n * 60f + 120f);
                    glare = MeshKit.Child(seat, "Glare", Look.HaloCard, Look.Halo(Bridge, 0.55f), P(0f, 0f, -1.1f), Vector3.zero, 4.4f).transform;
                }
                Kitbash.Join(g, own.ToArray());
            }
            Kitbash.Join(ring, keep.ToArray());
        }

        /// <summary>A leg: a hip in a ball housing, a thigh in armour with its rams outside, a shin like a bridge tower, an ankle and a three-clawed foot as broad as a house.</summary>
        void BuildLeg(int k)
        {
            float s = k % 2 == 0 ? -1f : 1f, fore = k < 2 ? 1f : -1f;
            Vector3 hip = P(s * 5.4f, 1.6f, fore * 3.6f);
            Steel("Cylinderical_CubeSmall", Iron).Fill(2f, 2f, 2f).Put(ship, hip);
            Transform upper = Turns(Pivot(ship, "Leg", hip + P(s * 0.9f, 0f, 0f))), lower = Pivot(upper, "Shin", P(0f, 0f, Upper)), foot = Pivot(lower, "Foot", P(0f, 0f, Lower));
            Steel("Cylinderical_Joint", Iron).Fill(2.3f, 2.3f, 2.3f).Put(upper);
            Steel("GalacticLeopard_Parts_Fork").Fill(2f, 2.5f, Upper * 0.98f).Mirror(s < 0).Pivot(0f, 0f, -1f).Put(upper);
            Bit(upper, "Thigh", Foundry.Hull("deluge thigh", Rib(0.6f, 1.3f, 1.5f, 0.36f), Rib(3f, 1.7f, 2f, 0.5f), Rib(7.5f, 1.4f, 1.6f, 0.4f), Rib(Upper - 0.6f, 1.1f, 1.2f, 0.3f)), steel);
            for (int e = -1; e <= 1; e += 2) Bit(upper, "Ram", Shipwright.Turned("deluge ram", 9, 1.4f, 0f, 1.4f, 0.32f, 6f, 0.32f, 6.1f, 0.4f, 6.6f, 0.4f, 6.6f, 0.17f, 10.6f, 0.17f, 10.6f, 0f), dark, P(e * 0.95f, 1f, 0f));
            Steel("Cylinderical_Joint", Iron).Fill(2f, 2f, 2f).Put(lower);
            Steel("SpaceExcalibur_Armor_01").Fill(0.6f, 2f, 3.2f).Put(lower, P(0f, 1.1f, 0.5f), P(0f, 0f, 90f));       // the plate over the knee
            Bit(lower, "Shin", Foundry.Hull("deluge shin", Rib(0.2f, 1.1f, 1.2f, 0.3f), Rib(2.4f, 1.45f, 1.7f, 0.42f), Rib(8f, 1f, 1.1f, 0.28f), Rib(Lower - 0.4f, 0.9f, 1f, 0.26f)), plate);
            for (int e = -1; e <= 1; e += 2) Bit(lower, "Truss", Lastlight.Lattice(Lower - 3f, 0.8f, 0.16f, 7), dark, P(e * 0.7f, -0.7f, 1.8f), P(0f, -90f, 0f));
            Steel("Cylinderical_Joint", Iron).Fill(1.6f, 1.6f, 1.6f).Put(foot);
            Bit(foot, "Sole", Foundry.Hull("deluge sole", Rib(0.2f, 1.8f, 1.8f, 0.5f), Rib(1.2f, 3.4f, 3.4f, 0.9f), Rib(1.9f, 3.8f, 3.8f, 1f), Rib(2.1f, 3.4f, 3.4f, 0.9f)), steel);
            for (int n = 0; n < 3; n++) { float a = n * 2.094f + 0.5f; Bit(foot, "Claw", Foundry.Rod("deluge claw" + n, 6, 0.6f, 0.08f, Around.At(a, 1.3f, 0.8f), Around.At(a, 2.7f, 0.9f), Around.At(a, 3.4f, 2.2f), Around.At(a, 3.3f, 3f)), dark); }
            Bit(foot, "Heat", Foundry.Rod("deluge foot heat", 8, 1.7f, 1.8f, P(0f, 0f, 1.7f), P(0f, 0f, 2.25f)), burnt);
            Kitbash.Join(foot); Kitbash.Join(lower, foot); Kitbash.Join(upper, lower);
            legs[k] = Bones.Arm(upper, lower, foot, 1.3f, 0.8f);
            feet[k] = foot;
            // Two on the near ledges and two on the far, at the edges of the river. Reared up, her left is on your right.
            planted[k] = P(-s * (fore > 0f ? 15.5f : 13.5f), fore > 0f ? -13f : -17f, fore > 0f ? 5f : 17f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            yield return Slew();
            yield return OpenGates();
            yield return Dry();
            yield return Stamp();
            yield return Guns();
        }

        /// <summary>The ring turns so many teeth and drops into its stops: gate six stands over somewhere else.</summary>
        IEnumerator Slew()
        {
            int by = Random.Range(1, 3) * (Random.value < 0.5f ? -1 : 1);
            slewTo += by * Tunnel.TwoPi / Gates;
            AudioHub.I.Play(Sfx.Flick, 0.8f, 0.4f);
            yield return Wait(0.45f + 0.5f * Mathf.Abs(by));
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.45f);
            keel.Kick(Vector3.zero, P(0f, -14f * Mathf.Sign(by), 0f));
            Juice.I.Shake(0.15f);
        }

        /// <summary>First the lamps go through the order; then the gates do.</summary>
        IEnumerator OpenGates()
        {
            int[][] from = Halved ? Harder : Orders;
            int[] order = from[step++ % from.Length];
            float beat = Halved ? 0.7f : 0.82f;
            foreach (int k in order)
            {
                shown[k] = 0.9f;
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.55f + 0.09f * k);
                yield return Wait(0.24f);
            }
            yield return Wait(0.25f);
            falls.Clear();
            foreach (int k in order)
            {
                int gate = k;
                float hold = k == Six ? 1.5f : Halved ? 2.1f : 1.9f;
                open[k] = 1f + 0.95f + hold;
                shown[k] = 1f + hold;
                LavaFall f = LavaFall.Open(G, () => gates[gate].TransformPoint(P(0f, 0f, -0.7f)), LaneOf(k), 0.95f, hold);
                falls.Add(f);
                keel.Kick(P(0f, 0f, 0.8f), Vector3.zero);
                yield return Wait(beat);
            }
            yield return Until(falls[falls.Count - 1]);
        }

        /// <summary>Six has run dry. Its leaves are back and there is nothing in front of the bridge but smoke.</summary>
        IEnumerator Dry()
        {
            float window = Halved ? 3.6f : 3.9f;
            six.Left = window;
            open[Six] = window;
            yield return Wait(window * 0.5f);
            for (int n = 0; n < 2; n++)
            {
                guns[n].Fire(0.4f);
                G.Shots.FireEnemy(muzzles[n].position, G.Player.Angle + (n == 0 ? -0.46f : 0.46f), 14f, 1.1f);
                AudioHub.I.Play(Sfx.Hit, 0.6f, 0.6f);
                yield return Wait(0.4f);
            }
            yield return Wait(window * 0.5f - 0.7f);
        }

        /// <summary>One great foot comes up, hangs, and comes down: the canyon jumps, and a ring of broken rock runs out from it.</summary>
        IEnumerator Stamp()
        {
            stamper = step % 2;
            // The lower pair come down and take the weight before an upper foot leaves the ground.
            brace = 3f;
            yield return Wait(0.5f);
            stamp.Go();
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.3f);
            while (!stamp.Landed && stamp.Busy) yield return null;
            Vector3 at = feet[stamper].position;
            Juice.I.Shake(0.7f);
            AudioHub.I.Play(Sfx.Splash, 1f, 0.7f);
            Effects.I.Debris(at, new Color(0.5f, 0.28f, 0.2f), 20, 3f);
            for (int k = 0; k < 5; k++) Effects.I.Sparks(at + (Vector3)Random.insideUnitCircle * 3f, Lava, 8);
            keel.Kick(P(0f, -2.4f, 0f), P(0f, stamper == 0 ? 16f : -16f, 0f));
            float gap = G.Player.Angle + (Random.value < 0.5f ? -0.75f : 0.75f);
            yield return Until(Wave(Lava, 0.95f, 0.5f, 0.46f, gap, gap + Mathf.PI));
        }

        IEnumerator Guns()
        {
            if (Halved) Hurl(G.Player.Angle, new Color(0.42f, 0.22f, 0.15f), 1.25f, 12f, 0f, 2.5f, 6);
            for (int n = 0; n < (Halved ? 6 : 4); n++)
            {
                guns[n % 2].Fire(0.4f);
                G.Shots.FireEnemy(muzzles[n % 2].position, G.Player.Angle, 15f, 1.1f);
                AudioHub.I.Play(Sfx.Hit, 0.6f, 0.6f);
                yield return Wait(0.27f);
            }
            yield return Wait(0.8f);
        }

        protected override void OnLit(Part p, bool lit) { if (lit) AudioHub.I.Play(Sfx.Ping, 0.6f, 0.9f); }

        /// <summary>Half gone: a seam has opened down the middle of her with the fire showing in it, a gun is dead and one side has lost its engines.</summary>
        protected override void OnHalved()
        {
            split = 7f;
            guns[1].Limp = true;
            fires[2].gameObject.SetActive(false); fires[3].gameObject.SetActive(false);
            Vfx.I.Fireball(ship.TransformPoint(P(3f, 2f, -5f)), 2.4f, Lava);
            for (int n = 0; n < 5; n++) Effects.I.Sparks(ship.TransformPoint(P(0f, 0f, -5f + 2.4f * n)), Lava, 9);
            keel.Kick(P(1f, -1.6f, 1f), P(0f, -20f, 0f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.6f);
        }

        protected override void Pose(float dt)
        {
            CoreOpen = State == St.Fight && six.Open(Core);
            Around.Fade(backlight, CurrentZ - Z);
            glare.gameObject.SetActive(CoreOpen);
            stamp.Tick(dt);

            // The ring starts and stops like the weight it is.
            float off = (slewTo - slew) * Mathf.Rad2Deg, want = Mathf.Clamp(off * 3.4f, -125f, 125f);
            slewRate = Mathf.MoveTowards(slewRate, want, dt * 420f);
            slew += slewRate * dt * Mathf.Deg2Rad;
            // Seen from below, her own left is yours: the turn is given in your terms, about the line from you to her.
            if (ring.parent == ship) ring.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward) * Quaternion.Euler(0f, 0f, slew * Mathf.Rad2Deg);

            for (int k = 0; k < Gates; k++)
            {
                open[k] -= dt; shown[k] -= dt;
                bool lit = State == St.Fight && shown[k] > 0f && (shown[k] > 0.7f || Mathf.Repeat(Time.time * 9f, 1f) < 0.6f);
                Signals.Tint(lamps[k], lit ? Lava * 2.6f : Lava * 0.12f);
                bool wide = State == St.Fight && open[k] > 0f, dry = k == Six && CoreOpen;
                for (int n = 0; n < 3; n++) if (State != St.Dying) shutters[k * 3 + n].Aim = wide ? -98f : k == Six ? 0f : -3f;
                if (glows[k].gameObject.activeSelf != (wide && !dry)) glows[k].gameObject.SetActive(wide && !dry);
            }
            for (int i = 0; i < 2; i++)
            {
                if (State != St.Dying) sides[i].Aim = split;
                if (PlayerReady && State == St.Fight) guns[i].Track(G.Player.Position); else guns[i].Rest();
            }
            if (split > 0f && State == St.Fight && Random.value < dt * 6f) Effects.I.Sparks(ship.TransformPoint(P(0f, -0.2f, Random.Range(-6f, 6f))), Lava, 3);
            brace -= dt;
            bool tucked = State == St.Fight && brace <= 0f;
            curl = Mathf.MoveTowards(curl, tucked ? 1f : 0f, dt / (tucked ? 1.1f : 0.45f));
            // Planted feet: whatever the hull does, the legs give and the feet stay where they stand.
            for (int k = 0; k < 4; k++)
            {
                if (legs[k].Limp) continue;
                Vector3 at = planted[k];
                float walk = CurrentZ - Z;
                if (walk > 0.5f && State == St.Intro)
                {
                    // She comes down the canyon at a stride: each foot stands still in the world for half its step and swings for the other.
                    const float stride = 26f;
                    float u = Mathf.Repeat(walk / stride + (k == 0 || k == 3 ? 0f : 0.5f), 1f), stand = u < 0.5f ? u * 2f : 1f - (u - 0.5f) * 2f;
                    float settle = Mathf.Clamp01(walk / 14f);
                    at += P(0f, u < 0.5f ? 0f : 5f * Mathf.Sin((u - 0.5f) * Tunnel.TwoPi) * settle, walk + (stand - 0.5f) * -stride * 0.5f * settle);
                }
                if (k == stamper && stamp.Busy) at += stamp.Mix(Vector3.zero, P(k == 0 ? -2.5f : 2.5f, 9f, -1f), P(0f, -0.6f, 0f));
                legs[k].Reach = ship.InverseTransformPoint(at + P(0f, 1.9f, 0f));
                // Knees up and out.
                legs[k].Elbow = ship.InverseTransformDirection(P(k % 2 == 0 ? 0.7f : -0.7f, 1f, k < 2 ? -0.3f : 0.3f));
                Vector3 sole = Vector3.down;
                if (k > 1 && curl > 0f)
                {
                    // Curled: the knee goes back behind the hull, the shin doubles under the thigh and the claws close toward her side.
                    float c = Tunnel.EaseInOut(curl), side = k % 2 == 0 ? 1f : -1f;
                    Vector3 tuck = legs[k].T.position + P(side * 3.6f, -3.4f + 0.25f * Mathf.Sin(Time.time * 0.9f + k), 0.5f);
                    legs[k].Reach = ship.InverseTransformPoint(Vector3.Lerp(at + P(0f, 1.9f, 0f), tuck, c) + P(side * 3f, 0f, -1f) * Mathf.Sin(c * Mathf.PI));
                    legs[k].Elbow = ship.InverseTransformDirection(Vector3.Lerp(P(side * 0.7f, 1f, 0.3f), P(side * 0.4f, 0.35f, 1f), c));
                    sole = Vector3.Slerp(sole, P(-side, 0.35f, 0.15f).normalized, c);
                }
                legs[k].Wrist = (Quaternion.Inverse(feet[k].parent.rotation) * Quaternion.LookRotation(sole, Vector3.forward)).eulerAngles;      // soles flat
            }
        }

        // ---------------------------------------------------------------- her end

        /// <summary>The gates all run at once, thinly, and stop. One knee goes, then the one across from it. She comes down on the river, her back breaks along the keel, and
        /// the halves turn away from each other and go under; and the lava closes over the place and goes on the way it used to.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            six.Left = 0f;
            Core.T.gameObject.SetActive(false);
            foreach (LavaFall f in falls) if (f != null && !f.Dead) f.Shut();
            foreach (Skeleton.Hinge h in shutters) { h.Limp = true; h.Droop = -52f; }
            foreach (Transform f in fires) f.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.Flick, 0.8f, 0.25f);
            yield return Wait(0.7f);
            int[] goes = { 1, 2, 0, 3 };
            for (int n = 0; n < 4; n++)
            {
                int k = goes[n];
                // The knee folds: its foot slides out from under her, and she drops on that corner.
                float s = k % 2 == 0 ? -1f : 1f;
                Vector3 from = planted[k];
                AudioHub.I.Play(Sfx.Splash, 0.9f, 0.6f - 0.06f * n);
                Vfx.I.Fireball(legs[k].T.TransformPoint(P(0f, 0f, Upper)), 1.7f, Lava);
                Juice.I.Shake(0.4f);
                float drop0 = drop;
                Vector3 lean0 = keel.Lean;
                for (float t = 0f; t < 0.62f; t += Time.deltaTime)
                {
                    float e = Tunnel.EaseInOut(t / 0.62f);
                    planted[k] = from + P(-s * 7f * e, -2.5f * e, (k < 2 ? -3f : 4f) * e);
                    drop = drop0 + 2.5f * e;
                    keel.Shift = P(0f, -drop, 0f);
                    keel.Lean = lean0 + P(k < 2 ? 5f : -4f, s * 7f, 0f) * e;
                    yield return null;
                }
                Effects.I.Debris(feet[k].position, new Color(0.5f, 0.28f, 0.2f), 12, 2.4f);
            }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.45f);
            Juice.I.Shake(0.8f);
            Juice.I.Flash(Lava, 0.25f);
            foreach (Skeleton.Hinge h in sides) h.Aim = 46f;
            Bones.Shed(ring, P(0f, -9f, -1f));          // the gates drop out from between them
            for (int n = 0; n < 7; n++)
            {
                Vector3 at = ship.TransformPoint(P(0f, 0.6f, -6f + 2f * n));
                Vfx.I.Fireball(at, 1.6f + 0.3f * (n % 3), Lava);
                Effects.I.Sparks(at, Lava, 14);
                AudioHub.I.Play(Sfx.Splash, 0.7f, 0.9f - 0.05f * n);
                yield return Wait(0.13f);
            }
            foreach (Skeleton.Limb l in legs) l.Limp = true;
            Vector3 lean = keel.Lean;
            for (float t = 0f, next = 0f; t < 2.6f; t += Time.deltaTime)
            {
                float e = t / 2.6f;
                keel.Shift = P(0f, -drop - 34f * e * e, 5f * e);
                keel.Lean = lean + P(18f * e, 10f * e, 0f);
                if (t > next)
                {
                    next = t + 0.16f;
                    Vector3 at = P(ship.position.x + Random.Range(-9f, 9f), River + 3f, Z + Random.Range(-3f, 8f));
                    Vfx.I.Fireball(at, 1.4f + 1.4f * e, Lava);
                    Effects.I.Sparks(at, Lava, 12);
                    if (Random.value < 0.4f) AudioHub.I.Play(Sfx.Splash, 0.6f, 0.5f);
                }
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.35f);
            Juice.I.Shake(0.5f);
            HideAll();
            for (int n = 0; n < 8; n++) { Effects.I.Sparks(P(Random.Range(-12f, 12f), River + 3f, Z + Random.Range(-2f, 14f)), Lava, 16); yield return Wait(0.12f); }
        }
    }

    /// <summary>
    /// Lava out of one gate (RSG-T132): a drip and a mark on the lane, then a solid column as thick as it is drawn, from the gate through the ring and on
    /// past you, lumps of crust riding down it. It thins from the top when the gate shuts.
    /// </summary>
    public sealed class LavaFall : Standing
    {
        const float Wide = 1.95f, Past = -15f;
        static readonly Color Hot = new Color(1f, 0.46f, 0.1f);
        System.Func<Vector3> from;
        float angle, spat;
        MeshRenderer mark;
        Transform stream, heat;
        readonly Transform[] skins = new Transform[3], lumps = new Transform[9];

        public static LavaFall Open(Game g, System.Func<Vector3> from, float angle, float warn, float hold)
        {
            LavaFall f = New<LavaFall>(g.HazardRoot, "Lava Fall", warn, hold, true);
            f.from = from; f.angle = Tunnel.Wrap(angle);
            f.mark = Mark(f.transform, f.angle, 0.25f);
            f.stream = Pivot(f.transform, "Stream", Vector3.zero);
            Material melt = Skins.Of(Surface.Molten, new Color(0.62f, 0.2f, 0.05f), 2.4f, 0.75f, new Color(2.6f, 1f, 0.22f)), crust = Skins.Of(Surface.Molten, new Color(0.14f, 0.06f, 0.045f), 1.6f, 0.2f, new Color(1.4f, 0.42f, 0.08f));
            // Three ropes of it wound on each other, one unit long and one across, drawn out to where it goes.
            for (int k = 0; k < 3; k++)
            {
                f.skins[k] = Pivot(f.stream, "Rope", Vector3.zero);
                var path = new Vector3[15]; var wide = new float[15];
                for (int i = 0; i < 15; i++) { float u = i / 14f, a = k * 2.094f + u * 5.5f, r = 0.34f + 0.08f * Mathf.Sin(u * 17f + k); path[i] = P(Mathf.Cos(a) * r, Mathf.Sin(a) * r, u); wide[i] = 0.6f + 0.07f * Mathf.Sin(u * 23f + k * 2f); }
                Bit(f.skins[k], "Melt", Roped(k, path, wide), k == 2 ? crust : melt);
            }
            for (int k = 0; k < f.lumps.Length; k++) { f.lumps[k] = Pivot(f.transform, "Lump", Vector3.zero); Bit(f.lumps[k], "Crust", Stones.Mesh(0.62f, 1, 0.3f, k), k % 3 == 0 ? melt : crust); }
            f.heat = MeshKit.Child(f.transform, "Heat", Look.HaloCard, Look.Halo(Hot, 0.4f), Vector3.zero, Vector3.zero, 9f).transform;
            f.Draw(0f);
            g.AddHazard(f);
            return f;
        }

        // The ropes are drawn out some thirty times as long as they are wide, so they are laid flat-ended and kept.
        static Mesh Roped(int k, Vector3[] path, float[] wide) => MeshKit.Keep("lava rope" + k, () =>
        {
            var kit = new MeshKit();
            const int sides = 9;
            Vector3 At(int i, int j) { float a = j * Tunnel.TwoPi / sides; return path[i] + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * wide[i]; }
            for (int i = 0; i + 1 < path.Length; i++)
                for (int j = 0; j < sides; j++) kit.Quad(At(i, j), At(i, j + 1), At(i + 1, j + 1), At(i + 1, j), (At(i, j) + At(i, j + 1)) * 0.5f - path[i]);
            return kit.Build("lava rope");
        });

        /// <summary>The gate is shut on it.</summary>
        public void Shut() => Hold = Mathf.Min(Hold, Mathf.Max(0f, Age - WarnTime));

        protected override bool Covers(Vector2 p, float hull, float at)
            => Vector2.Distance(p, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))) < (Wide + (hull > HullHalf / Tunnel.RingRadius + 0.005f ? 1.3f : hull * Tunnel.RingRadius)) / Tunnel.RingRadius;

        protected override void Draw(float dt)
        {
            Vector3 a = from(), lane = Tunnel.Ring(angle), way = (lane - a).normalized;
            Vector3 end = a + way * ((Past - a.z) / Mathf.Min(-0.2f, way.z));
            float reach = Vector3.Distance(a, end);
            mark.enabled = Age < WarnTime && Blink;
            // A thread that stops short, while it warns; its head comes down in the last sixth of a second; at the end its tail runs out past you.
            float head = Age < WarnTime ? Mathf.Clamp01((Age - WarnTime + 0.16f) / 0.16f) : 1f, tail = Left01;
            bool runs = head > 0f && tail < 1f;
            stream.gameObject.SetActive(runs);
            heat.gameObject.SetActive(runs);
            float drip = Mathf.Clamp01(Age / WarnTime);
            if (runs)
            {
                stream.localPosition = Vector3.Lerp(a, end, tail);
                stream.localRotation = Quaternion.LookRotation(way);
                float thick = Wide / 0.98f * (1f - 0.25f * tail);
                stream.localScale = new Vector3(thick, thick, Mathf.Max(0.01f, reach * (head - tail)));
                for (int k = 0; k < 3; k++) skins[k].localRotation = Quaternion.Euler(0f, 0f, Age * (150f + 40f * k) + k * 40f);
                heat.localPosition = Vector3.Lerp(a, lane, 0.9f) + Vector3.back * 1.2f;
            }
            for (int k = 0; k < lumps.Length; k++)
            {
                // Riding down it on the outside; before it comes, only a few, small, falling clear of the lane.
                float u = Mathf.Repeat(Age * 1.7f + k / (float)lumps.Length, 1f);
                bool on = runs ? u < head && u > tail : k < 3 && drip > 0.2f && u < 0.45f;
                if (lumps[k].gameObject.activeSelf != on) lumps[k].gameObject.SetActive(on);
                if (!on) continue;
                float b = k * 2.4f + Age * 2f, r = runs ? Wide * 0.72f : 0.3f;
                lumps[k].localPosition = Vector3.Lerp(a, end, u) + (runs ? Vector3.zero : Vector3.down * 9f * u * u) + new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, 0f);
                lumps[k].localRotation = Quaternion.Euler(Age * 200f + k * 40f, k * 60f, 0f);
                lumps[k].localScale = Vector3.one * (runs ? 1f : 0.4f);
            }
            if (runs && (spat += dt) > 0.07f) { spat = 0f; Effects.I.Sparks(lane + (Vector3)Random.insideUnitCircle * 1.6f, Hot, 3); }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Splash, 0.7f, 0.6f); Juice.I.Shake(0.2f); }
    }
}
