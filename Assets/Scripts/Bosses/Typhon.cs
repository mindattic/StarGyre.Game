using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 50, STORM MAST: the station that was built to keep the weather of four worlds (RSG-T133). It stands upright, moored to a length of
    /// the mast behind it, a command turret on its head and four long jointed booms off its shoulders and hips, each with a stack of charged
    /// coils at the end. The turret swings to a quarter of the ring, a boom follows and the quarter lights up; then lightning fills it and leaves
    /// it burning, iced over or dark. The ring the turret turns on is bare for as long as it is aiming.
    /// </summary>
    public sealed class Typhon : KitBoss
    {
        static readonly Color Volt = new Color(1f, 0.86f, 0.5f), Pale = new Color(0.75f, 0.9f, 1f);
        const int Booms = 4, Bolts = 10, Kinks = 14;
        const float Upper = 5.6f, Lower = 5.8f, Head = 8.1f;       // the booms' two lengths; how high up the turret ring is
        const float Size = 0.7f, Leaning = 14f, Moored = 4.4f;      // small enough to be seen from end to end, her head laid back; how far behind her the mast is

        /// <summary>The bearing under the command deck: its shutters are lifted while it turns and while it holds its aim.</summary>
        sealed class Bearing : Lock
        {
            readonly Typhon it;
            public Bearing(Typhon it) { this.it = it; }
            public override bool Open(Part p) => it.lifted > 0.55f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => float.NaN;       // from anywhere that isn't lit
        }

        sealed class Boom
        {
            public float Side, Up, Quarter;
            public Skeleton.Limb Arm;
            public Transform Coil, Tip;
            public MeshRenderer[] Hot;
            public MeshRenderer Glow;
            public float Charge;
            public bool Aimed;
        }

        readonly Boom[] booms = new Boom[Booms];
        readonly SoftLine[] bolts = new SoftLine[Bolts];
        readonly Vector3[] kink = new Vector3[Kinks];
        readonly List<Standing>[] left = { new List<Standing>(), new List<Standing>(), new List<Standing>(), new List<Standing>() };       // what is still in each quarter
        readonly Skeleton.Hinge[] shutters = new Skeleton.Hinge[8], vanes = new Skeleton.Hinge[4];
        readonly Transform[] burns = new Transform[2], muzzles = new Transform[2], dishes = new Transform[2];
        Skeleton.Float keel;
        Transform ship, turret, ringGlow, beam, backlight, windows;
        MeshRenderer beamSkin;
        Material shell, dark, brass, steel;
        float lifted, liftTo, face, faceTo, strike, wild;
        bool aiming;
        int struck, fired;
        Quaternion deckTurn = Quaternion.identity;

        protected override float Uptime => 0.65f;
        protected override bool HullTurns => false;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static float Middle(int q) => (45f + 90f * q) * Mathf.Deg2Rad;
        static int QuarterOf(float angle) => Mathf.FloorToInt(Mathf.Repeat(angle, Tunnel.TwoPi) / (Mathf.PI * 0.5f)) % 4;

        // ---------------------------------------------------------------- the station

        protected override void Build()
        {
            Body.Radius = 3.4f;
            shell = Smith.Plate(new Color(0.42f, 0.44f, 0.47f), 3f);
            dark = Smith.Plate(new Color(0.15f, 0.16f, 0.19f), 2f);
            brass = Smith.Plate(new Color(0.5f, 0.36f, 0.17f), 1.6f);
            steel = Smith.Plate(new Color(0.29f, 0.31f, 0.35f), 2f);
            backlight = Around.Backlight(Hull, new Color(0.6f, 0.75f, 1f), 0.4f, R * 4.6f);
            Transform stand = Smith.Node(Hull, "Stand");
            stand.localRotation = Quaternion.Euler(Leaning, 0f, 0f);
            stand.localScale = Vector3.one * Size;
            ship = Smith.Node(stand, "Station", P(0f, -1f, 0.5f));
            BuildHull();
            BuildMast();
            BuildTurret();
            for (int i = 0; i < Booms; i++) BuildBoom(i);
            for (int i = 0; i < Bolts; i++) bolts[i] = new SoftLine(transform, "Bolt", i % 3 == 0 ? Pale : Volt, Kinks, false);
            keel = Bones.Hang(ship, 0.4f, 0.6f);
            keel.Breath = 0.12f; keel.Roll = 0.6f;
            Guard(new Bearing(this), Core);
        }

        void BuildHull()
        {
            Transform h = Smith.Node(ship, "Hull");
            h.localRotation = Quaternion.LookRotation(P(0f, 1f, 0.08f), P(0f, 0.08f, -1f));      // stood on her stern, deck to you
            if (!Smith.Ship(h, "VoidWhale", 4, Livery.Grey, 17f, 1.3f, 1f))
            {
                Smith.Bit(h, "Hull", Foundry.Hull("typhon hull", Smith.Rib(-8.5f, 3f, 2.4f, 0.8f), Smith.Rib(-6f, 4.4f, 3.6f, 1.2f), Smith.Rib(4f, 4.2f, 3.4f, 1.1f), Smith.Rib(8f, 2.6f, 2.2f, 0.7f)), shell);
                for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 4; k++) Smith.Bit(h, "Yard", MeshKit.Box(P(4.6f, 0.7f, 0.9f)), steel, P(s * 4.2f, 0f, -6f + 3f * k));
                Kitbash.Join(h);
            }
            // Down her front: a spine of insulator stacks and the bus bars that feed the booms; armour over her shoulders and hips.
            Transform f = Smith.Node(ship, "Fittings");
            for (int i = 0; i < 6; i++) Smith.Bit(f, "Insulator", Foundry.Lathe("typhon insulator", 14, new Vector2(-0.5f, 0.3f), new Vector2(-0.4f, 0.62f), new Vector2(-0.28f, 0.34f), new Vector2(-0.1f, 0.34f), new Vector2(0f, 0.66f), new Vector2(0.12f, 0.34f), new Vector2(0.3f, 0.34f), new Vector2(0.4f, 0.58f), new Vector2(0.5f, 0.3f)), i % 2 == 0 ? brass : shell, P(0f, -5.4f + 1.7f * i, -1.2f), P(90f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int e = 0; e < 2; e++) Smith.Bit(f, "Bus", Foundry.Rod("typhon bus" + s + e, 7, 0.15f, 0.15f, P(s * 0.5f, 6.4f, -0.9f), P(s * (0.9f + 0.4f * e), 4.8f, -1f), P(s * (0.9f + 0.4f * e), e == 0 ? -3.4f : 3.9f, -1.1f), P(s * 2.9f, e == 0 ? -4.2f : 4.6f, -0.9f)), brass);
                Smith.Of("SpaceExcalibur_Armor_01", shell).Fill(1f, 2.6f, 3.4f).Mirror(s < 0).Put(f, P(s * 2.7f, 4.9f, -0.5f), P(90f, 0f, s * -12f));
                Smith.Of("SpaceExcalibur_Armor_02", dark).Fill(1f, 2.4f, 3.2f).Mirror(s < 0).Put(f, P(s * 2.7f, -5.6f, -0.4f), P(90f, 0f, s * 12f));
                Smith.Of("CraizanStar_Thruster", dark).Fill(1.3f, 1.3f, 3.4f).Put(f, P(s * 1.3f, -8f, 0.2f), P(-90f, 0f, 0f));
                burns[(s + 1) / 2] = Exhaust.Make(ship, 0.5f, 2.4f, Pale, P(s * 1.3f, -9.8f, 0.2f), Quaternion.LookRotation(Vector3.up, Vector3.back));
            }
            Kitbash.Join(f);
            for (int i = 0; i < 4; i++)
            {
                // Weather vanes on the ends of her yards: they lie into the wind of whatever she calls up.
                float s = i % 2 * 2 - 1, y = i < 2 ? 1.6f : -5.9f;
                Transform v = Smith.Node(ship, "Vane", P(s * 6.6f, y, -0.2f));
                Smith.Bit(v, "Pivot", Foundry.Rod("typhon pivot", 6, 0.12f, 0.12f, P(0f, -0.6f, 0f), P(0f, 1.3f, 0f)), steel);
                Smith.Bit(v, "Blade", Foundry.Sheet("typhon vane", 4, 3, (a, b) => P(-0.3f + 1.9f * a, 0.35f + 0.8f * (b - 0.5f) * (0.4f + 0.9f * a), 0f), (a, b) => 0.05f), shell);
                Smith.Bit(v, "Weight", Foundry.Rod("typhon weight", 6, 0.08f, 0.16f, P(0f, 0.35f, 0f), P(-0.9f, 0.35f, 0f)), brass);
                Kitbash.Join(v);
                vanes[i] = Bones.Bend(v, Vector3.up, -110f, 110f, 0.9f, 0.45f);
            }
            Rim.Light(ship, Pale, P(-7f, 9f, -5f), 0.8f);
            Rim.Light(ship, new Color(1f, 0.5f, 0.25f), P(8f, -7f, -4f), 0.7f);
        }

        /// <summary>The length of the mast she is moored to: four legs, braced, running out of sight up and down, held in three clamps.</summary>
        void BuildMast()
        {
            Transform m = Smith.Node(Hull, "Mast", P(0f, 0f, Moored));
            var s = new Sculpt();
            const float half = 1.5f, step = 3.2f;
            Vector3 Leg(int k, float y) { float w = half * (1f + 0.012f * (20f - y)); return P(k % 3 == 0 ? w : -w, y, k < 2 ? -w : w); }
            for (int k = 0; k < 4; k++)
            {
                s.Beam(Leg(k, -34f), Leg(k, 30f), 0.42f);
                for (int i = 0; i < 20; i++)
                {
                    float y = -34f + i * step;
                    s.Beam(Leg(k, y), Leg((k + 1) % 4, y + step), 0.18f).Beam(Leg(k, y), Leg((k + 1) % 4, y), 0.22f);
                }
            }
            MeshKit.Child(m, "Lattice", s.Done("typhon mast"), steel, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                float y = 4.4f - 5f * i;
                for (int e = -1; e <= 1; e += 2)
                {
                    Smith.Of("StriderOx_Arm", dark).Fill(1f, 1.2f, 4.8f).Put(m, P(e * 1.5f, y, -2.9f), P(0f, e * 10f, 0f));
                    Smith.Of("Cylinderical_Joint", brass).Fill(1.1f, 1.1f, 1.1f).Put(m, P(e * 1.8f, y, -0.9f));
                }
            }
            Kitbash.Join(m);
            Lastlight.Glow(m, P(0f, 21f, -2f), new Color(1f, 0.3f, 0.2f), 5f, 0.8f);
        }

        /// <summary>The command turret: a toothed bearing on her head, its shutters, and over them a deck that turns with a bridge, two dishes and two guns.</summary>
        void BuildTurret()
        {
            Transform seat = Smith.Node(ship, "Bearing", P(0f, Head - 0.6f, -0.2f));
            seat.localRotation = Quaternion.Euler(-6f, 0f, 0f);
            Transform b = Smith.Node(seat, "Seat");
            Vector2[] drum = { new Vector2(-1.1f, 1.3f), new Vector2(-0.7f, 2.3f), new Vector2(-0.25f, 2.6f), new Vector2(-0.1f, 2.45f), new Vector2(-0.1f, 1.5f), new Vector2(1.1f, 1.5f), new Vector2(1.1f, 0f) };
            Smith.Bit(b, "Drum", Foundry.Lathe("typhon drum", 26, drum), dark, Vector3.zero, P(-90f, 0f, 0f));
            for (int i = 0; i < 24; i++) { float a = i * Tunnel.TwoPi / 24f; Smith.Bit(b, "Tooth", MeshKit.Box(P(0.3f, 0.26f, 0.24f)), i % 2 == 0 ? brass : steel, P(Mathf.Cos(a) * 2.42f, 0.02f, Mathf.Sin(a) * 2.42f), P(0f, -a * Mathf.Rad2Deg, 0f)); }
            Kitbash.Join(b);
            Heart("Turret Ring", 100, Volt, 0.3f, -2.6f);
            ringGlow = Smith.Node(seat, "Ring", P(0f, 0.55f, 0f));
            Ride(Core, ringGlow);
            // Rollers and windings, lit when they are bare.
            Lamp(Core.T, Foundry.Lathe("typhon winding", 26, new Vector2(-0.34f, 1.62f), new Vector2(-0.2f, 1.84f), new Vector2(-0.06f, 1.62f), new Vector2(0.06f, 1.62f), new Vector2(0.2f, 1.84f), new Vector2(0.34f, 1.62f)), Vector3.zero).localRotation = Quaternion.Euler(-90f, 0f, 0f);
            for (int i = 0; i < 12; i++) { float a = i * Tunnel.TwoPi / 12f; Lamp(Core.T, MeshKit.Box(P(0.26f, 0.8f, 0.26f)), P(Mathf.Cos(a) * 1.9f, 0f, Mathf.Sin(a) * 1.9f)).localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f); }
            for (int i = 0; i < shutters.Length; i++)
            {
                float a = (i + 0.5f) * 45f;
                Transform hub = Smith.Node(seat, "Shutter Hub"); hub.localRotation = Quaternion.Euler(0f, a, 0f);
                Transform s = Smith.Node(hub, "Shutter", P(0f, 0.02f, -2.36f));
                Smith.Bit(s, "Plate", Foundry.Sheet("typhon shutter", 5, 3, (u, v) => { float w = (u - 0.5f) * 0.76f; return P(Mathf.Sin(w) * 2.4f, 1.15f * v, 2.4f - Mathf.Cos(w) * 2.4f); }, (u, v) => 0.14f), shell);
                Smith.Bit(s, "Rib", MeshKit.Box(P(0.24f, 1f, 0.2f)), brass, P(0f, 0.55f, -0.12f));
                Kitbash.Join(s);
                shutters[i] = Bones.Bend(s, Vector3.right, -100f, 4f, 2f, 0.65f);
            }
            turret = Smith.Node(seat, "Command Deck", P(0f, 1.25f, 0f));
            Smith.Bit(turret, "Deck", Foundry.Lathe("typhon deck", 26, new Vector2(-0.1f, 0f), new Vector2(-0.1f, 2f), new Vector2(0.1f, 2.7f), new Vector2(0.45f, 2.8f), new Vector2(0.75f, 2.2f), new Vector2(0.9f, 0f)), shell, Vector3.zero, P(-90f, 0f, 0f));
            Smith.Of("CraizanStar_Bridge", shell).Fill(2.3f, 1.7f, 2.9f).Put(turret, P(0f, 1.5f, 0.2f));
            windows = Smith.Node(turret, "Windows");
            for (int i = 0; i < 5; i++) Smith.Bit(windows, "Window", MeshKit.Box(P(0.34f, 0.2f, 0.06f)), Look.Glow(Pale, 1.5f), P(-0.9f + 0.45f * i, 0.55f, 2.52f - 0.12f * Mathf.Abs(i - 2)));
            for (int s = -1; s <= 1; s += 2)
            {
                Transform d = dishes[(s + 1) / 2] = Smith.Node(turret, "Dish", P(s * 2.2f, 1.6f, -0.4f));
                Smith.Bit(d, "Bowl", Foundry.Lathe("typhon dish", 18, new Vector2(-0.12f, 0f), new Vector2(0.05f, 0.5f), new Vector2(0.45f, 1f), new Vector2(0.5f, 0.98f), new Vector2(0.12f, 0.46f), new Vector2(0f, 0f)), steel);
                Smith.Bit(d, "Horn", Foundry.Rod("typhon horn", 6, 0.06f, 0.12f, P(0f, 0f, 0f), P(0f, 0f, 0.9f)), brass);
                Smith.Bit(d, "Yoke", Foundry.Rod("typhon yoke", 6, 0.16f, 0.2f, P(0f, 0f, -0.1f), P(0f, -0.5f, -0.3f), P(-s * 0.6f, -1f, 0f)), dark);
                Kitbash.Join(d);
                Smith.Of("SpaceSphinx_laserGun", dark).Fill(0.7f, 0.7f, 2.4f).Put(turret, P(s * 1.3f, 0.5f, 2.2f));
                muzzles[(s + 1) / 2] = Smith.Node(turret, "Muzzle", P(s * 1.3f, 0.5f, 3.6f));
            }
            Smith.Bit(turret, "Mast", Foundry.Rod("typhon aerial", 5, 0.12f, 0f, P(0.4f, 2f, -0.6f), P(0.4f, 5.2f, -0.8f)), steel);
            Kitbash.Join(turret, windows, dishes[0], dishes[1], muzzles[0], muzzles[1]);
            // What it aims with: a soft light that opens from the turret to the quarter it has picked.
            beam = Smith.Node(transform, "Aim");
            beamSkin = Signals.Light(beam, "Light", Signals.Flare);
            beamSkin.enabled = false;
        }

        /// <summary>A boom: a lattice arm in two lengths with rams, and at its end a stack of coils in a cage of tines.</summary>
        void BuildBoom(int i)
        {
            // 0 upper right, then round against the clock with the quarters.
            var b = booms[i] = new Boom { Side = i == 0 || i == 3 ? 1f : -1f, Up = i < 2 ? 1f : -1f, Quarter = Middle(i) };
            Transform upper = Smith.Node(ship, "Boom", P(b.Side * 3.1f, b.Up > 0f ? 5f : -4f, -0.6f)), lower = Smith.Node(upper, "Jib", P(0f, 0f, Upper)), hand = Smith.Node(lower, "Head", P(0f, 0f, Lower));
            Smith.Of("Cylinderical_Joint", brass).Fill(1.8f, 1.8f, 1.8f).Put(upper);
            Mesh Lattice(string key, float len, float w0, float w1) => MeshKit.Keep("typhon boom " + key, () =>
            {
                var s = new Sculpt();
                const int n = 5;
                Vector3 At(int k, float u) { float w = Mathf.Lerp(w0, w1, u); return new Vector3((k == 0 || k == 3 ? 1f : -1f) * w, (k < 2 ? 1f : -1f) * w, u * len); }
                for (int k = 0; k < 4; k++)
                {
                    s.Beam(At(k, 0f), At(k, 1f), 0.2f);
                    for (int e = 0; e < n; e++) s.Beam(At(k, e / (float)n), At((k + 1) % 4, (e + 1f) / n), 0.1f).Beam(At(k, (e + 1f) / n), At((k + 1) % 4, (e + 1f) / n), 0.12f);
                }
                return s.Done("typhon boom");
            });
            Smith.Bit(upper, "Lattice", Lattice("a", Upper, 0.62f, 0.44f), steel);
            Smith.Of("SpaceExcalibur_Armor_02", shell).Fill(0.6f, 1.5f, 2.8f).Put(upper, P(0f, 0.75f, 1.9f), P(0f, 0f, 90f));
            for (int e = -1; e <= 1; e += 2) Smith.Bit(upper, "Ram", Foundry.Rod("typhon ram" + e, 7, 0.2f, 0.13f, P(e * 0.6f, -0.7f, 0.5f), P(e * 0.55f, -0.85f, 2.6f), P(e * 0.4f, -0.5f, Upper)), dark);
            Smith.Bit(upper, "Feed", Foundry.Rod("typhon feed a", 6, 0.12f, 0.12f, P(0f, 0.7f, 0f), P(0f, 1.05f, 2f), P(0f, 0.9f, 4f), P(0f, 0.75f, Upper)), brass);
            Smith.Of("Cylinderical_Joint", dark).Fill(1.3f, 1.3f, 1.3f).Put(lower);
            Smith.Bit(lower, "Lattice", Lattice("b", Lower, 0.42f, 0.3f), steel);
            Smith.Of("CraizanStar_Armor2", shell).Fill(1.1f, 0.4f, 2.2f).Put(lower, P(0f, 0.6f, 1.6f));
            Smith.Bit(lower, "Feed", Foundry.Rod("typhon feed b", 6, 0.12f, 0.12f, P(0f, 0.75f, 0f), P(0f, 0.8f, 2.4f), P(0f, 0.4f, Lower)), brass);
            Smith.Of("Cylinderical_Joint", brass).Fill(1f, 1f, 1f).Put(hand);
            b.Coil = Smith.Node(hand, "Coil");
            Smith.Bit(b.Coil, "Core", Foundry.Lathe("typhon coil core", 14, new Vector2(-0.6f, 0.5f), new Vector2(-0.4f, 0.8f), new Vector2(0.1f, 0.42f), new Vector2(2.4f, 0.3f), new Vector2(2.5f, 0.55f), new Vector2(2.9f, 0.3f), new Vector2(3.5f, 0f)), brass);
            b.Hot = new MeshRenderer[4];
            for (int k = 0; k < 4; k++)
            {
                float z = 0.45f + 0.55f * k, r = 1.05f - 0.14f * k;
                Smith.Bit(b.Coil, "Housing", Foundry.Lathe("typhon coil" + k, 18, new Vector2(-0.16f, r - 0.24f), new Vector2(-0.19f, r), new Vector2(-0.08f, r + 0.1f), new Vector2(-0.06f, r - 0.02f), new Vector2(0.06f, r - 0.02f), new Vector2(0.08f, r + 0.1f), new Vector2(0.19f, r), new Vector2(0.16f, r - 0.24f), new Vector2(-0.16f, r - 0.24f)), dark, P(0f, 0f, z));
                b.Hot[k] = Smith.Bit(b.Coil, "Winding", Foundry.Lathe("typhon hot" + k, 18, new Vector2(-0.05f, r - 0.02f), new Vector2(0f, r + 0.05f), new Vector2(0.05f, r - 0.02f)), Look.Glow(Volt, 1f), P(0f, 0f, z)).GetComponent<MeshRenderer>();
            }
            for (int k = 0; k < 3; k++) Smith.Bit(b.Coil, "Tine", Foundry.Rod("typhon tine", 6, 0.16f, 0.02f, P(0.7f, 0f, -0.4f), P(1.45f, 0f, 0.3f), P(1.35f, 0f, 2f), P(0.7f, 0f, 3.3f)), shell, Vector3.zero, P(0f, 0f, 120f * k + 30f));
            b.Tip = Smith.Node(b.Coil, "Tip", P(0f, 0f, 3.5f));
            b.Glow = Lastlight.Glow(b.Coil, P(0f, 0f, 1.6f), Volt, 6f, 1f).GetComponent<MeshRenderer>();
            var keep = new List<Transform> { b.Tip, b.Glow.transform };
            foreach (MeshRenderer m in b.Hot) keep.Add(m.transform);
            Kitbash.Join(b.Coil, keep.ToArray());
            Kitbash.Join(hand, b.Coil);
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            b.Arm = Bones.Arm(upper, lower, hand, 1.1f, 0.78f);
            b.Arm.Elbow = P(b.Side * 0.8f, b.Up, 0.2f);
            b.Arm.Reach = Rest(b);
        }

        static Vector3 Rest(Boom b) => P(b.Side * 9.2f, b.Up > 0f ? 9.6f : -9.2f, -1.6f);

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            for (int n = 0; n < (Halved ? 3 : 2); n++) yield return Aim(Halved ? 1.55f : 1.85f);
            liftTo = 0f;
            yield return Wait(0.4f);
            yield return AimedBurst(Muzzle, Halved ? 5 : 3, 0.2f, 14.5f);
            yield return Wait(1f);
        }

        bool Blocked(int q) { left[q].RemoveAll(s => s == null || s.Dead); return left[q].Count > 0; }

        int Taken { get { int n = 0; for (int q = 0; q < 4; q++) if (Blocked(q)) n++; return n; } }

        /// <summary>Pick a quarter, swing to it, light it, and fill it. Yours for choice, but never one you could not leave.</summary>
        IEnumerator Aim(float warn)
        {
            // No more than two are ever taken; it waits for one to clear.
            while (Taken >= 2) yield return Wait(0.2f);
            int mine = QuarterOf(G.Player.Angle), taken = Taken;
            var free = new List<int>();
            for (int q = 0; q < 4; q++)
            {
                if (Blocked(q)) continue;
                if (q != mine || !Blocked((q + 1) % 4) || !Blocked((q + 3) % 4)) free.Add(q);
            }
            if (free.Count == 0) { yield return Wait(0.9f); yield break; }
            int pick = free.Contains(mine) && Random.value < 0.75f ? mine : free[Random.Range(0, free.Count)];
            // Halved, with nothing else left on the ring, it takes the one across from it as well.
            int also = Halved && taken == 0 && Random.value < 0.6f ? (pick + 2) % 4 : -1;

            Warn();
            liftTo = 1f;
            faceTo = Middle(pick);
            aiming = true; strike = -warn;
            AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.55f);
            Fill(pick, warn);
            if (also >= 0) Fill(also, warn);
            for (int i = 0; i < Booms; i++) booms[i].Aimed = i == pick || i == also;
            yield return Wait(warn);
            // The kick of it goes back through the whole of her.
            Vector3 away = P(Mathf.Cos(faceTo), Mathf.Sin(faceTo), 0f);
            keel.Kick(-away * 5f, P(away.y * 16f, -away.x * 16f, 0f));
            foreach (Boom b in booms) if (b.Aimed) b.Arm.Kick(P(-Mathf.Cos(b.Quarter), -Mathf.Sin(b.Quarter), 0.6f) * 16f);
            AudioHub.I.Play(Sfx.Thunder, 1f, 1.1f);
            Juice.I.Shake(0.5f);
            Juice.I.Flash(new Color(1f, 0.95f, 0.8f), 0.18f);
            yield return Wait(0.55f);
            aiming = false;
            foreach (Boom b in booms) b.Aimed = false;
            yield return Wait(0.35f);
            liftTo = 0f;
            yield return Wait(Halved ? 0.45f : 0.75f);
        }

        void Fill(int q, float warn)
        {
            LitQuarter lit = LitQuarter.Create(G.HazardRoot, Middle(q), warn);
            G.AddHazard(lit);
            left[q].Add(lit);
            int kind = struck++ % 3;
            Leavings after = Leavings.Create(G.HazardRoot, Middle(q), warn, kind);
            G.AddHazard(after);
            left[q].Add(after);
            if (kind != 2) return;
            // The dark one is still charged: it goes once more before it clears.
            LitQuarter again = LitQuarter.Create(G.HazardRoot, Middle(q), warn + 2.6f, warn + 1f);
            G.AddHazard(again);
            left[q].Add(again);
        }

        Vector3 Muzzle()
        {
            int s = fired++ % 2;
            Effects.I.Muzzle(muzzles[s].position, Volt, 0.9f);
            return muzzles[s].position;
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.8f); }

        /// <summary>Half gone: a shoulder is burnt out and that boom sparks as it moves; she strikes faster, and in two quarters at once.</summary>
        protected override void OnHalved()
        {
            for (int i = 0; i < 3; i++) Vfx.I.Fireball(ship.TransformPoint(P(2.8f - 0.6f * i, 5f - 1.4f * i, -1.4f)), 1.6f, Volt);
            Bones.Jolt(1.6f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            bool dying = State == St.Dying;
            strike += dt;
            if (!dying)
            {
                lifted = Mathf.MoveTowards(lifted, liftTo, dt * 3.2f);
                CoreOpen = lifted > 0.55f;
                keel.Lean = P(0f, PlayerReady ? -3f * Mathf.Cos(G.Player.Angle) : 0f, 0f);
            }
            for (int i = 0; i < shutters.Length; i++) shutters[i].Aim = -92f * lifted - 1.5f * Mathf.Sin(FightTime * 1.4f + i);

            // The deck comes round to the way it is going to strike, and looks down the ring at it.
            face = Tunnel.Wrap(face + Mathf.Clamp(Tunnel.Delta(face, aiming ? faceTo : PlayerReady ? G.Player.Angle : face), -3.4f * dt, 3.4f * dt));
            if (!dying)
            {
                Vector3 to = Quaternion.Inverse(turret.parent.rotation) * (Tunnel.Point(face, 0f) - turret.position);
                deckTurn = Quaternion.Slerp(deckTurn, Quaternion.Euler(0f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0f), 1f - Mathf.Exp(-dt * 7f));
                turret.localRotation = deckTurn;
                for (int s = 0; s < 2; s++) dishes[s].rotation = Quaternion.Slerp(dishes[s].rotation, Quaternion.LookRotation(Tunnel.Point(face, 0f) - dishes[s].position, Vector3.up), 1f - Mathf.Exp(-dt * 5f));
            }
            bool light = aiming && strike < 0f && !dying;
            beamSkin.enabled = light;
            if (light)
            {
                Vector3 from = turret.TransformPoint(P(0f, 0.9f, 2.6f)), at = Tunnel.Ring(faceTo) * 0.96f;
                beam.position = from;
                beam.rotation = Quaternion.LookRotation(at - from, Vector3.Cross(at - from, Vector3.Cross(Signals.Eye - from, at - from)));
                beam.localScale = P(9f, 1f, (at - from).magnitude);
                Signals.Tint(beamSkin, Volt * (0.22f + 0.3f * Mathf.Clamp01(1f + strike)));
            }
            foreach (Boom b in booms) PoseBoom(b, dt, dying);
            Arcs(dying);
            for (int i = 0; i < 4; i++) vanes[i].Aim = dying ? 0f : (aiming ? Tunnel.Delta(Mathf.PI * 0.5f, faceTo) * 45f : 30f * Mathf.Sin(FightTime * 0.7f + i));
            for (int i = 0; i < 2; i++) burns[i].localScale = P(1f, 1f, dying ? 0f : 0.7f + 0.08f * Mathf.Sin(FightTime * 13f + i));
        }

        void PoseBoom(Boom b, float dt, bool dying)
        {
            float full = b.Aimed && aiming ? Mathf.Clamp01(1.3f + strike) : 0f;
            b.Charge = Mathf.MoveTowards(b.Charge, dying ? wild : full, dt * (full > b.Charge ? 1.6f : 2.4f));
            Vector3 ring = Tunnel.Point(b.Quarter, 0f);
            if (dying)
            {
                float t = FightTime * 2.1f + b.Quarter * 3f;
                if (!b.Arm.Limp) b.Arm.Reach = Rest(b) + P(5f * Mathf.Sin(t), 6f * Mathf.Sin(t * 1.3f + 1f), -4f * Mathf.Abs(Mathf.Sin(t * 0.7f))) * wild;
            }
            else if (b.Aimed)
            {
                // Out over its quarter, and drawn back a little before it lets go.
                Vector3 over = P(Mathf.Cos(b.Quarter) * 8.6f, Mathf.Sin(b.Quarter) * 8.6f, 10f + 1.4f * Mathf.Clamp01(1f + strike * 2.5f) * (strike < 0f ? 1f : 0f));
                b.Arm.Reach = ship.InverseTransformPoint(over);
            }
            else b.Arm.Reach = Rest(b) + P(0.3f * Mathf.Sin(FightTime * 0.6f + b.Quarter), 0.4f * Mathf.Sin(FightTime * 0.5f + b.Quarter * 2f), 0f);
            if (!b.Arm.Limp)
            {
                Quaternion look = Quaternion.LookRotation(ring - b.Coil.position, Vector3.up);
                b.Coil.rotation = Quaternion.Slerp(b.Coil.rotation, look, 1f - Mathf.Exp(-dt * (b.Aimed ? 8f : 2.5f)));
            }
            for (int k = 0; k < 4; k++)
            {
                // They light one after another, root to tip.
                float hot = Mathf.Clamp01(b.Charge * 4.5f - k);
                Look.Fade(b.Hot[k], Color.Lerp(new Color(0.24f, 0.17f, 0.08f), Volt * 2.6f, hot), Color.black, 0.999f);
            }
            Look.Fade(b.Glow, Volt * (0.75f * b.Charge * (0.85f + 0.15f * Mathf.Sin(FightTime * 41f))), Color.black, 0.999f);
        }

        /// <summary>A bolt from here to there: broken anew each time, and flung a little aside in the middle.</summary>
        void Bolt(int i, Vector3 a, Vector3 b, float loose, float glow, float core, float bright)
        {
            Vector3 way = b - a, side = Vector3.Cross(way, Vector3.forward + Vector3.up * 0.3f).normalized, up = Vector3.Cross(way, side).normalized;
            float s1 = Random.Range(-1f, 1f), s2 = Random.Range(-1f, 1f);
            for (int k = 0; k < Kinks; k++)
            {
                float u = k / (Kinks - 1f), bow = Mathf.Sin(u * Mathf.PI);
                kink[k] = a + way * u + (side * (s1 * bow + Random.Range(-0.4f, 0.4f) * Mathf.Sqrt(bow)) + up * (s2 * bow + Random.Range(-0.4f, 0.4f) * Mathf.Sqrt(bow))) * loose;
            }
            bolts[i].Lay(kink, Kinks, glow, core, false, bright);
        }

        void Arcs(bool dying)
        {
            for (int i = 0; i < Bolts; i++)
            {
                Boom b = null;
                int n = 0;
                foreach (Boom x in booms) if (x.Aimed) { if (i % 2 == n || b == null) b = x; n++; }
                if (dying)
                {
                    // Everything it has goes to ground through its own hull and down the mast.
                    Boom x = booms[i % 4];
                    if (wild < 0.15f || Random.value > 0.55f * wild + 0.2f) { bolts[i].Lay(kink, 0, 0f, 0f, false, 0f); continue; }
                    if (i < 6) Bolt(i, x.Tip.position, ship.TransformPoint(P(Random.Range(-2f, 2f), Random.Range(-7f, 7f), -1.8f)), 1.6f, 1.1f, 0.14f, 1.6f * wild);
                    else Bolt(i, ship.TransformPoint(P(0f, -6f, 2f)), Hull.TransformPoint(P(Random.Range(-1.5f, 1.5f), -32f, 6f)), 1.8f, 1.8f, 0.24f, 1.8f * wild);
                }
                else if (b != null && aiming && strike >= 0f && strike < 0.34f)
                {
                    // It fills the quarter from edge to edge.
                    float a = b.Quarter + Mathf.Lerp(-0.7f, 0.7f, (i + Random.value) / Bolts);
                    Bolt(i, b.Tip.position, Brine.At(a, Tunnel.RingRadius * Random.Range(0.92f, 1.12f), -1f), 1.5f, 1.7f, 0.22f, 2.2f * (1f - strike / 0.34f * 0.7f));
                }
                else if (b != null && aiming && strike < 0f && strike > -1f && i < 4 && Random.value < 0.5f + 0.5f * (1f + strike))
                {
                    // Feelers, that never come as far as the ring.
                    Vector3 to = Brine.At(b.Quarter + Random.Range(-0.6f, 0.6f), Tunnel.RingRadius * 1.02f, 5f);
                    Bolt(i, b.Tip.position, Vector3.Lerp(b.Tip.position, to, 0.55f + 0.4f * Random.value), 0.7f, 0.5f, 0.06f, 0.9f * (1f + strike));
                }
                else bolts[i].Lay(kink, 0, 0f, 0f, false, 0f);
            }
        }

        /// <summary>The booms swing wild, the charge goes to ground through its own hull, and the four storms fall silent.</summary>
        protected override IEnumerator Die()
        {
            aiming = false; liftTo = 0f;
            foreach (List<Standing> l in left) foreach (Standing s in l) if (s != null && !s.Dead) s.Remove();
            foreach (MeshRenderer m in Core.T.GetComponentsInChildren<MeshRenderer>()) m.enabled = false;
            Vfx.I.Fireball(turret.position, 3f, Volt);
            AudioHub.I.Play(Sfx.Thunder, 1f, 0.9f);
            float crack = 0f;
            for (float t = 0f; t < 2.7f; t += Time.deltaTime)
            {
                wild = Mathf.Clamp01(t / 0.6f) * Mathf.Clamp01((2.7f - t) / 0.35f);
                lifted = Mathf.Repeat(t * 3f, 1f) * wild;
                turret.localRotation *= Quaternion.Euler(0f, 260f * wild * Time.deltaTime, 0f);
                keel.Shift = Random.insideUnitSphere * 0.18f * wild;
                if (t > crack)
                {
                    crack = t + Random.Range(0.16f, 0.36f);
                    Vector3 at = ship.TransformPoint(P(Random.Range(-2f, 2f), Random.Range(-7f, 7f), -2f));
                    Vfx.I.Fireball(at, 1.3f, Volt);
                    Effects.I.Sparks(at, Pale, 6);
                    AudioHub.I.Play(Sfx.Zap, 0.7f, Random.Range(0.8f, 1.5f));
                    Juice.I.Shake(0.3f);
                    Juice.I.Flash(new Color(0.95f, 0.97f, 1f), 0.12f);
                }
                yield return null;
            }
            // Nothing. Every light on her is out, the booms hang, and she settles away down the mast.
            wild = 0f; lifted = 0f;
            foreach (Boom b in booms) { b.Arm.Limp = true; b.Glow.enabled = false; }
            windows.gameObject.SetActive(false);
            keel.Shift = Vector3.zero;
            yield return Wait(1f);
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.3f);
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                keel.Shift = P(0.5f * t, -1.7f * t * t, 1.6f * t * t);
                keel.Lean = P(4f * t, 0f, -5f * t);
                Transform mast = Hull.Find("Mast");
                if (mast != null) mast.localPosition = P(0f, -2.6f * t * t, Moored + 9f * t * t);
                yield return null;
            }
            backlight.gameObject.SetActive(false);
            Hull.gameObject.SetActive(false);
        }

        void OnDestroy() { foreach (SoftLine l in bolts) l?.Drop(); }
    }

    /// <summary>
    /// A quarter of the ring that Typhon has lit: marked from edge to edge, brighter as it comes, then full of lightning for an instant. The
    /// bolts themselves are the station's; this is what they do.
    /// </summary>
    public sealed class LitQuarter : Standing
    {
        public const float Half = Mathf.PI * 0.25f;
        const float Wing = 0.1f;
        float angle, quiet;
        MeshRenderer mark, wash;

        /// <summary>quiet: how long before it is marked at all, for one that is set to go again.</summary>
        public static LitQuarter Create(Transform parent, float angle, float warn, float quiet = 0f)
        {
            LitQuarter q = New<LitQuarter>(parent, "Lit Quarter", warn, 0.26f, true);
            q.angle = Tunnel.Wrap(angle); q.quiet = quiet;
            q.mark = Mark(q.transform, q.angle, Half);
            q.wash = MeshKit.Child(q.transform, "Wash", Wedge, Look.Halo(new Color(1f, 0.86f, 0.5f), 1f), new Vector3(0f, 0f, 0.6f), new Vector3(0f, 0f, q.angle * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>();
            q.Draw(0f);
            return q;
        }

        /// <summary>Soft light over a quarter of the ring, strongest on it and fading in, out, and at its ends.</summary>
        static Mesh Wedge => MeshKit.Keep("typhon wedge", () =>
        {
            const int n = 40, rows = 8;
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= rows; j++)
                {
                    float a = Mathf.Lerp(-Half, Half, i / (float)n), r = Mathf.Lerp(0.62f, 1.3f, j / (float)rows), ends = Mathf.Clamp01(Mathf.Min(i, n - i) * 0.4f);
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
                    float w = 1f - Mathf.Abs(r - 0.98f) / 0.36f;
                    c.Add(Color.white * (Mathf.Clamp01(w) * Mathf.Clamp01(w) * ends));
                    u.Add(new Vector2(0.5f, 0.5f));
                }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < rows; j++) { int p = i * (rows + 1) + j, q = p + rows + 1; t.AddRange(new[] { p, q, p + 1, p + 1, q, q + 1 }); }
            var m = new Mesh { name = "typhon-wedge" };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        });

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.5f && Mathf.Abs(Tunnel.Delta(angle, Mathf.Atan2(p.y, p.x))) < Half - 0.05f + Wing + hull;

        /// <summary>The nearer way out of it, once it is plainly lit.</summary>
        public override float LaneAt(float from)
        {
            float off = Tunnel.Delta(angle, from);
            if (Age < Mathf.Max(quiet, WarnTime - 1.3f) || Age > LiveTo || Mathf.Abs(off) > Half + 0.24f) return float.NaN;
            return Tunnel.Wrap(angle + (off >= 0f ? 1f : -1f) * (Half + 0.3f));
        }

        protected override void Draw(float dt)
        {
            bool on = Age >= quiet;
            mark.enabled = on && Age < WarnTime;
            float k = Mathf.Clamp01((Age - quiet) / Mathf.Max(0.01f, WarnTime - quiet));
            float bright = !on ? 0f : Age < WarnTime ? (0.1f + 0.3f * k * k) * (0.8f + 0.2f * Mathf.Sin(Age * Mathf.Lerp(9f, 30f, k))) : 2f * (1f - Mathf.Clamp01((Age - WarnTime) / 0.4f));
            wash.enabled = bright > 0.005f;
            if (wash.enabled) Look.Fade(wash, new Color(1f, 0.86f, 0.5f) * bright, Color.black, 0.999f);
        }

        protected override void OnStrike()
        {
            if (quiet > 0f) { AudioHub.I.Play(Sfx.Zap, 0.8f, 1.4f); Juice.I.Shake(0.3f); }
            for (int i = 0; i < 6; i++) Effects.I.Sparks(Tunnel.Ring(angle + Mathf.Lerp(-Half, Half, (i + 0.5f) / 6f)), new Color(0.85f, 0.94f, 1f), 5);
        }
    }

    /// <summary>What the lightning leaves in its quarter: 0 fire, that a roll goes through; 1 ice, that nothing does; 2 a black cloud, harmless
    /// in itself, that hides what is in it.</summary>
    public sealed class Leavings : Standing
    {
        const float Half = LitQuarter.Half - 0.1f, Wing = 0.1f;
        float angle;
        int kind;
        readonly List<MeshRenderer> soft = new List<MeshRenderer>();
        readonly List<Transform> parts = new List<Transform>();
        Transform root;

        public static Leavings Create(Transform parent, float angle, float at, int kind)
        {
            Leavings l = New<Leavings>(parent, "Leavings", at, kind == 0 ? 3.4f : kind == 1 ? 3.8f : 2.4f, kind == 1);
            l.angle = Tunnel.Wrap(angle); l.kind = kind;
            l.root = Smith.Node(l.transform, "On The Ring");
            l.Build();
            l.root.gameObject.SetActive(false);
            return l;
        }

        void Build()
        {
            Material smoke = null;
            int n = kind == 0 ? 11 : kind == 1 ? 12 : 9;
            for (int i = 0; i < n; i++)
            {
                float a = angle + Mathf.Lerp(-Half, Half, (i + 0.5f) / n), r = Tunnel.RingRadius * (1f + 0.05f * Mathf.Sin(i * 2.7f));
                Transform t = Smith.Node(root, "Piece", Brine.At(a, r, 0.4f * Mathf.Sin(i * 1.9f)));
                t.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                parts.Add(t);
                if (kind == 0)
                {
                    for (int k = 0; k < 2; k++) { MeshRenderer f = Signals.Light(t, "Flame", Signals.Tongues, new Vector3(0f, 0.3f * k, -0.2f * k), 1f); soft.Add(f); }
                }
                else if (kind == 1)
                {
                    // Spears of it, grown out of the air where the bolt stood, each with its lesser ones about its foot.
                    Material ice = Skins.Of(Surface.Ice, i % 3 == 0 ? new Color(0.45f, 0.72f, 0.92f) : new Color(0.72f, 0.88f, 0.98f), 3f, 0.3f);
                    float tall = 1.5f + 0.7f * Mathf.Abs(Mathf.Sin(i * 2.3f));
                    Smith.Bit(t, "Spear", Foundry.Rod("typhon ice", 6, 0.42f, 0f, new Vector3(0f, -0.7f, 0f), new Vector3(0.05f, 0.3f, 0f), new Vector3(0f, 1f, 0f)), ice, Vector3.zero, new Vector3(14f * Mathf.Sin(i * 4f), 0f, 16f * Mathf.Sin(i * 3f))).localScale = Vector3.one * tall;
                    for (int s = -1; s <= 1; s += 2) Smith.Bit(t, "Splinter", Foundry.Rod("typhon ice splinter", 5, 0.24f, 0f, new Vector3(0f, -0.5f, 0f), new Vector3(0f, 0.8f, 0f)), ice, new Vector3(s * 0.3f, -0.3f, 0f), new Vector3(20f * s, 0f, s * -38f));
                }
                else
                {
                    if (smoke == null) smoke = Look.Smoke();
                    for (int k = 0; k < 3; k++) soft.Add(MeshKit.Child(t, "Cloud", Look.HaloCard, smoke, new Vector3(0.6f * (k - 1), 1.3f * (k - 1), -0.5f - 0.2f * k), new Vector3(0f, 0f, i * 67f + k * 120f), 4.6f).GetComponent<MeshRenderer>());
                }
            }
        }

        protected override bool Covers(Vector2 p, float hull, float at) => kind != 2 && p.magnitude > 0.5f && Mathf.Abs(Tunnel.Delta(angle, Mathf.Atan2(p.y, p.x))) < Half + Wing + hull;

        protected override void Draw(float dt)
        {
            float t = Age - WarnTime, show = Mathf.Clamp01(t / 0.18f) * (1f - Left01);
            bool on = t >= 0f && Left01 < 1f;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) return;
            for (int i = 0; i < parts.Count; i++)
            {
                if (kind == 0)
                {
                    float lick = 0.8f + 0.25f * Mathf.Sin(Age * 13f + i * 2f) + 0.12f * Mathf.Sin(Age * 29f + i);
                    parts[i].localScale = new Vector3(1.15f, 1.75f * lick, 1f) * Mathf.Max(0.01f, show);
                }
                else if (kind == 1) parts[i].localScale = Vector3.one * Mathf.Max(0.01f, Tunnel.EaseOut(Mathf.Clamp01(t / 0.2f - 0.03f * (i % 4))) * (1f - Left01));
            }
            for (int i = 0; i < soft.Count; i++)
            {
                if (kind == 0) Signals.Tint(soft[i], (i % 2 == 0 ? new Color(1f, 0.36f, 0.07f) : new Color(1f, 0.72f, 0.3f)) * (1.5f * show));
                else Look.Fade(soft[i], new Color(0.035f, 0.04f, 0.06f, 0.85f * show), Color.black, 0.999f);
            }
        }

        protected override void OnStrike() { if (kind == 1) AudioHub.I.Play(Sfx.Zap, 0.7f, 1.6f); }
    }
}
