using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 47, THE OBSIDIAN SHAFT: an alien warship like a dagger, hung bow-down in the shaft, with the heart of a star caged amidships
    /// (RSG-T133). Twelve jointed ribs of black armour lap over the core like a hand. She lifts them and draws every ember in the shaft in
    /// between them; at full draw two of them are forced apart and hold a seam open, and everything goes out as a ring of fire but for the
    /// slice that seam looks down. From that slice, while the seam is held, her core can be hit. Two slag arms and two lances on her
    /// flanks work between breaths.
    /// </summary>
    public sealed class BlackDwarf : KitBoss
    {
        static readonly Color White = new Color(1f, 0.8f, 0.45f), Fire = new Color(1f, 0.38f, 0.07f), Coal = new Color(1f, 0.16f, 0.03f);
        const int Ribs = 12, Embers = 64, Vanes = 6;
        const float Step = Tunnel.TwoPi / Ribs, Lip = 2.75f, Cage = 1.14f, Upper = 3.3f, Lower = 3.1f, Heave = 0.35f, Fling = 0.6f;

        /// <summary>It is hurt only through the seam: open, and from the slice behind it.</summary>
        sealed class Seam : Lock
        {
            readonly BlackDwarf ship;
            public Seam(BlackDwarf ship) { this.ship = ship; }
            public override bool Open(Part p) => ship.split > 0.6f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => ship.held ? ship.seam : float.NaN;
        }

        /// <summary>An armour rib: it swings along the rim of the cage, lifts at the rim, and folds at its middle joint.</summary>
        sealed class Rib { public float At; public Skeleton.Hinge Swing, Lift, Fold; public MeshRenderer Hot; public bool Shut; }
        sealed class Ember { public Transform T; public Vector3 From; public float Late, Curl; }

        readonly Rib[] ribs = new Rib[Ribs];
        readonly Ember[] embers = new Ember[Embers];
        readonly Skeleton.Limb[] arms = new Skeleton.Limb[2];
        readonly Skeleton.Hinge[] tongs = new Skeleton.Hinge[6], vanes = new Skeleton.Hinge[Vanes];
        readonly Skeleton.Turret[] lances = new Skeleton.Turret[2];
        readonly Transform[] muzzles = new Transform[2], palms = new Transform[2], burns = new Transform[3], gimbals = new Transform[3];
        readonly Skeleton.Beat blow = new Skeleton.Beat(Heave, 0.1f, 0.35f, 0.8f), fling = new Skeleton.Beat(Fling, 0.12f, 0.2f, 0.7f);
        Skeleton.Float keel;
        Transform ship, cage, star, halo, backlight;
        MeshRenderer photosphere, hearth;
        Material black, shell, steel, bronze;
        float seam, split, draw, drawTo, heat = 0.35f, throwAt, lastSeam = 0.7f;
        bool held;
        int thrower, fired;

        protected override float Uptime => 0.42f;
        protected override bool HullTurns => false;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        // ---------------------------------------------------------------- the ship

        protected override void Build()
        {
            Body.Radius = 4.3f;
            black = Smith.Plate(new Color(0.075f, 0.07f, 0.085f), 2.6f);
            shell = Smith.Plate(new Color(0.14f, 0.13f, 0.155f), 3f);
            steel = Smith.Plate(new Color(0.27f, 0.26f, 0.29f), 2f);
            bronze = Smith.Plate(new Color(0.32f, 0.19f, 0.11f), 1.8f);
            backlight = Around.Backlight(Hull, new Color(1f, 0.3f, 0.08f), 0.42f, R * 4f);
            ship = Smith.Node(Hull, "Dagger", P(0f, 0.9f, 0.6f));
            BuildHull();
            BuildCage();
            for (int i = 0; i < Ribs; i++) BuildRib(i);
            for (int s = 0; s < 2; s++) { BuildArm(s); BuildLance(s); }
            for (int i = 0; i < Vanes; i++) BuildVane(i);
            keel = Bones.Hang(ship, 0.45f, 0.65f);
            keel.Breath = 0.16f; keel.Roll = 0.8f;
            Mesh mote = Foundry.Rod("dwarf ember", 4, 0.07f, 0f, P(0f, 0f, 0.5f), P(0f, 0f, 0f), P(0f, 0f, -1.4f));
            for (int i = 0; i < Embers; i++)
            {
                embers[i] = new Ember { T = Smith.Bit(transform, "Ember", mote, Look.Glow(i % 3 == 0 ? White : Fire, i % 3 == 0 ? 1.9f : 1.6f)), Late = i * 0.618f % 1f, Curl = Random.Range(0.5f, 1.2f) };
                embers[i].T.gameObject.SetActive(false);
            }
            Guard(new Seam(this), Core);
        }

        void BuildHull()
        {
            // The dagger itself: bow at the bottom and a little away, her deck toward you.
            Transform h = Smith.Node(ship, "Hull", P(0f, -0.6f, 0.9f));
            h.localRotation = Quaternion.LookRotation(P(0f, -0.965f, 0.26f), P(0f, -0.26f, -0.965f));
            if (!Smith.Ship(h, "CraizanStar", 9, Livery.Grey, 21f, 1.2f, 0.5f))
            {
                Smith.Bit(h, "Blade", Foundry.Hull("dwarf blade", Smith.Rib(-9.5f, 2.4f, 0.9f, 0.3f), Smith.Rib(-5f, 4.6f, 1.7f, 0.6f), Smith.Rib(0.5f, 5.6f, 1.9f, 0.7f), Smith.Rib(3.8f, 2.6f, 1.3f, 0.4f), Smith.Rib(6f, 0.9f, 0.7f, 0.2f), Smith.Rib(10.5f, 0.12f, 0.12f, 0.03f)), black);
                Smith.Of("CraizanStar_Bridge", shell).Fill(1.7f, 1.2f, 2.4f).Put(h, P(0f, 1.2f, 2.6f));
                for (int s = -1; s <= 1; s += 2) Smith.Of("CraizanStar_Thruster", shell).Fill(1.3f, 1.3f, 4.8f).Put(h, P(s * 2.9f, 0f, -1.5f));
                Kitbash.Join(h);
            }
            // Over the stock hull: a keel of lapped plates up her stern, conduits running down it to the cage, barbs of bronze by the point.
            Transform k = Smith.Node(ship, "Fittings");
            for (int i = 0; i < 5; i++) Smith.Of("MeteorMantis_Shell", i % 2 == 0 ? shell : black).Fill(2.5f - 0.24f * i, 0.8f, 1.9f).Put(k, P(0f, 4f + 1.25f * i, -0.5f - 0.05f * i), P(80f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int e = 0; e < 3; e++) Smith.Bit(k, "Conduit", Foundry.Rod("dwarf conduit" + s + e, 7, 0.14f, 0.14f, P(s * (0.5f + 0.35f * e), 9f - e, 0f), P(s * (1.3f + 0.3f * e), 6.6f, -0.9f), P(s * (1.1f + 0.4f * e), 4.2f, -1.2f), P(s * (1f + 0.5f * e), 3f, -0.9f)), e == 1 ? bronze : steel);
                Smith.Of("SpaceExcalibur_Armor_01", shell).Fill(0.6f, 1.6f, 3.4f).Mirror(s < 0).Put(k, P(s * 3f, 0f, 0.1f), P(90f, 0f, s * 14f));
                Smith.Of("VoidWhale_Parts_Arm", black).Fill(1f, 1.1f, 4f).Put(k, P(s * 2.5f, 1.9f, 0.1f), P(0f, s * 80f, s * 18f));
                // The outriggers that carry the lances.
                Smith.Bit(k, "Outrigger", Foundry.Rod("dwarf outrigger" + s, 7, 0.5f, 0.34f, P(s * 0.9f, -2.7f, 0.5f), P(s * 2.5f, -3.2f, 0.3f), P(s * 4f, -3.1f, -0.2f)), steel);
                Smith.Of("SpaceExcalibur_Armor_02", shell).Fill(0.5f, 1.1f, 2.4f).Mirror(s < 0).Put(k, P(s * 2.6f, -3f, -0.1f), P(0f, s * 90f, s * 90f));
                Smith.Bit(k, "Barb", Foundry.Rod("dwarf barb" + s, 6, 0.36f, 0f, P(s * 1.7f, -3.4f, 0.3f), P(s * 2.5f, -4.6f, 0f), P(s * 2.2f, -6.4f, 0f)), bronze);
            }
            Kitbash.Join(k);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 3f, y = i == 1 ? 9.9f : 3.9f;
                burns[i] = Exhaust.Make(ship, i == 1 ? 0.55f : 0.4f, i == 1 ? 3f : 2.2f, Coal, P(x, y, i == 1 ? -1.6f : 0.4f), Quaternion.LookRotation(P(0f, -1f, 0.2f), Vector3.back));
            }
            Rim.Light(ship, new Color(1f, 0.55f, 0.3f), P(7f, -5f, -5f), 0.8f);
            Rim.Light(ship, new Color(0.6f, 0.65f, 1f), P(-8f, 8f, -4f), 0.6f);
        }

        /// <summary>The cage amidships: a deep bowl on a toothed bearing, the star core hung in it inside three turning bands.</summary>
        void BuildCage()
        {
            cage = Smith.Node(ship, "Cage", P(0f, 0.3f, -1f));
            cage.localScale = Vector3.one * Cage;
            Transform b = Smith.Node(cage, "Bowl");
            Smith.Bit(b, "Shell", Foundry.Lathe("dwarf bowl", 24, new Vector2(1.2f, 0f), new Vector2(1.1f, 1.6f), new Vector2(0.5f, 2.7f), new Vector2(-0.35f, 3.1f), new Vector2(-0.6f, 2.95f), new Vector2(-0.55f, 2.45f), new Vector2(0f, 2.2f), new Vector2(0.55f, 1.4f), new Vector2(0.7f, 0f)), black);
            Smith.Bit(b, "Race", Foundry.Lathe("dwarf race", 30, new Vector2(-0.35f, 2.95f), new Vector2(-0.35f, 3.26f), new Vector2(0.1f, 3.3f), new Vector2(0.25f, 2.9f)), steel);
            for (int i = 0; i < 36; i++) Smith.Bit(b, "Tooth", MeshKit.Box(P(0.22f, 0.2f, 0.36f)), i % 3 == 0 ? bronze : steel, Around.At(i * Tunnel.TwoPi / 36f, 3.34f, -0.12f), P(0f, 0f, i * 10f));
            for (int i = 0; i < 6; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 3f;
                Smith.Bit(b, "Buttress", Foundry.Rod("dwarf buttress" + i, 6, 0.34f, 0.2f, Around.At(a, 3.6f, 1.3f), Around.At(a, 3.5f, 0.4f), Around.At(a, 3.05f, -0.4f)), shell);
            }
            Kitbash.Join(b);
            // The bowl is lined with what has spilled from the core: this is what shows down the open seam.
            hearth = Smith.Bit(cage, "Hearth", Foundry.Lathe("dwarf hearth", 24, new Vector2(-0.5f, 2.42f), new Vector2(-0.06f, 2.16f), new Vector2(0.48f, 1.36f), new Vector2(0.62f, 0f)), Skins.Of(Surface.Molten, new Color(0.5f, 0.15f, 0.04f), 2.4f, 0.5f, new Color(1f, 0.42f, 0.09f) * 1.3f)).GetComponent<MeshRenderer>();
            star = Smith.Node(cage, "Star", P(0f, 0f, -0.75f));
            photosphere = Smith.Bit(star, "Photosphere", MeshKit.Ico(1f, 3, 0.05f), Skins.Of(Surface.Molten, new Color(0.7f, 0.25f, 0.06f), 1.6f, 0.7f, new Color(1f, 0.6f, 0.2f) * 1.6f)).GetComponent<MeshRenderer>();
            for (int i = 0; i < 3; i++)
            {
                float r = 1.2f + 0.2f * i;
                gimbals[i] = Smith.Node(star, "Band");
                Smith.Bit(gimbals[i], "Hoop", Foundry.Lathe("dwarf band" + i, 26, new Vector2(-0.1f, r), new Vector2(-0.07f, r + 0.1f), new Vector2(0.07f, r + 0.1f), new Vector2(0.1f, r), new Vector2(-0.1f, r)), i == 1 ? bronze : steel);
                for (int e = 0; e < 4; e++) Smith.Bit(gimbals[i], "Clamp", MeshKit.Box(P(0.26f, 0.42f, 0.32f)), shell, Around.At(e * Mathf.PI * 0.5f, r + 0.05f), P(0f, 0f, e * 90f));
                Kitbash.Join(gimbals[i]);
            }
            Heart("Core", 100, White, 0.3f, -2.4f);
            Ride(Core, star);
            // What lights when it can be hurt: the core's own granules, standing proud of its surface.
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, r = 0.32f * Mathf.Sqrt(i);
                Vector3 at = P(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -Mathf.Sqrt(Mathf.Max(0.1f, 1f - r * r))) * Cage;
                Lamp(Core.T, MeshKit.Ico(0.27f, 1, 0.2f, i % 5), at);
            }
            halo = MeshKit.Child(Hull, "Corona", Look.HaloCard, Look.Halo(Fire, 0.9f), Vector3.zero, Vector3.zero, 1f).transform;
        }

        /// <summary>One rib: from its root on the rim a broad ridged blade out and over the core, jointed half way, its tip among the others'.</summary>
        void BuildRib(int i)
        {
            var g = ribs[i] = new Rib { At = (i + 0.5f) * Step };
            Transform swing = Smith.Node(cage, "Rib");
            Transform hub = Smith.Node(swing, "Hub"); hub.localRotation = Quaternion.Euler(0f, 0f, g.At * Mathf.Rad2Deg);
            Transform root = Smith.Node(hub, "Root", P(Lip, 0f, -0.45f)), fore = Smith.Node(root, "Fore", P(-0.35f, 0f, -1.35f));
            bool even = i % 2 == 0;
            float deep = even ? 0f : 0.09f;        // every other one lies under its neighbours
            Vector3[] a = { P(0.1f, 0f, 0.1f), P(0.28f, 0f, -0.5f), P(0.12f, 0f, -1.05f), P(-0.35f, 0f, -1.45f + deep) }, b = { P(0.05f, 0f, 0.05f), P(-0.55f, 0f, -0.4f + deep), P(-1.25f, 0f, -0.6f + deep), P(-2.05f, 0f, -0.62f + deep) };
            Vector3 On(Vector3[] p, float u) { float x = u * 3f; int k = Mathf.Min(2, (int)x); return Vector3.Lerp(p[k], p[k + 1], x - k); }
            Smith.Bit(root, "Plate", Foundry.Sheet("dwarf rib a" + even, 6, 6, (u, v) => { float w = v * 2f - 1f; return On(a, u) + P(-0.2f * w * w, w * Mathf.Lerp(0.62f, 0.86f, u), 0.12f * w * w); }, (u, v) => 0.12f), even ? black : shell);
            Smith.Bit(root, "Keel", Foundry.Rod("dwarf rib keel a", 6, 0.2f, 0.17f, a[0] + P(0.1f, 0f, 0f), a[1] + P(0.12f, 0f, -0.05f), a[2] + P(0.1f, 0f, -0.12f), a[3] + P(0f, 0f, -0.14f)), steel);
            Smith.Bit(root, "Knuckle", Foundry.Rod("dwarf rib knuckle", 8, 0.26f, 0.26f, P(0f, -0.62f, 0f), P(0f, 0.62f, 0f)), bronze);
            for (int s = -1; s <= 1; s += 2) Smith.Bit(root, "Bolt", MeshKit.Ico(0.1f, 0), bronze, P(0.3f, s * 0.45f, -0.5f));
            Smith.Bit(fore, "Plate", Foundry.Sheet("dwarf rib b" + even, 7, 6, (u, v) => { float w = v * 2f - 1f; return On(b, u) + P(0f, w * Mathf.Lerp(0.84f, 0.1f, Mathf.Pow(u, 0.8f)), 0.16f * w * w); }, (u, v) => 0.11f), even ? shell : black);
            Smith.Bit(fore, "Keel", Foundry.Rod("dwarf rib keel b", 6, 0.17f, 0.04f, b[0] + P(0f, 0f, -0.1f), b[1] + P(0f, 0f, -0.12f), b[2] + P(0f, 0f, -0.1f), b[3] + P(-0.1f, 0f, -0.05f)), steel);
            Smith.Bit(fore, "Knuckle", Foundry.Rod("dwarf rib knuckle b", 8, 0.2f, 0.2f, P(0f, -0.66f, 0f), P(0f, 0.66f, 0f)), steel);
            // The inner face takes the heat of what it holds.
            Transform hot = Smith.Bit(fore, "Lining", Foundry.Sheet("dwarf rib lining", 5, 3, (u, v) => On(b, 0.08f + 0.82f * u) + P(0f, (v * 2f - 1f) * Mathf.Lerp(0.55f, 0.08f, u), 0.2f), (u, v) => 0.03f), Look.Glow(Fire, 0.7f));
            g.Hot = hot.GetComponent<MeshRenderer>();
            Kitbash.Join(fore, hot);
            Kitbash.Join(root, fore);
            g.Swing = Bones.Bend(swing, Vector3.forward, -26f, 26f, 1.9f, 0.7f);
            g.Lift = Bones.Bend(root, Vector3.up, -96f, 6f, 1.8f, 0.68f);
            g.Fold = Bones.Bend(fore, Vector3.up, -70f, 8f, 2.2f, 0.68f);
        }

        /// <summary>A slag arm off her flank: two heavy lengths and a three-pronged ladle hand.</summary>
        void BuildArm(int i)
        {
            float s = i * 2 - 1;
            Transform upper = Smith.Node(ship, "Upper Arm", P(s * 4.1f, 2.5f, 0.2f)), lower = Smith.Node(upper, "Forearm", P(0f, 0f, Upper)), hand = Smith.Node(lower, "Hand", P(0f, 0f, Lower));
            Smith.Of("Cylinderical_Joint", bronze).Fill(1.5f, 1.5f, 1.5f).Put(upper);
            Smith.Of("StriderOx_Arm", shell).Fill(1.25f, 1.35f, Upper + 0.5f).Put(upper, P(0f, 0f, Upper * 0.5f));
            Smith.Of("SpaceExcalibur_Armor_02", black).Fill(0.5f, 1.3f, 2.4f).Put(upper, P(s * 0.62f, 0.1f, Upper * 0.5f));
            for (int e = -1; e <= 1; e += 2) Smith.Bit(upper, "Ram", Foundry.Rod("dwarf arm ram" + e, 7, 0.16f, 0.12f, P(e * 0.4f, 0.75f, 0.5f), P(e * 0.36f, 0.82f, 1.9f), P(e * 0.3f, 0.6f, Upper)), steel);
            Smith.Of("Cylinderical_Joint", steel).Fill(1.2f, 1.2f, 1.2f).Put(lower);
            Smith.Bit(lower, "Bone", Foundry.Hull("dwarf forearm", Smith.Rib(0f, 0.7f, 0.8f, 0.2f), Smith.Rib(0.7f, 1f, 1.15f, 0.3f), Smith.Rib(2.2f, 0.7f, 0.8f, 0.2f), Smith.Rib(Lower, 0.6f, 0.6f, 0.16f)), black);
            Smith.Of("CraizanStar_Armor2", shell).Fill(1.25f, 0.5f, 2f).Mirror(s < 0f).Put(lower, P(0f, 0.6f, 1.3f));
            Smith.Bit(hand, "Palm", Foundry.Lathe("dwarf palm", 12, new Vector2(-0.35f, 0.3f), new Vector2(-0.1f, 0.62f), new Vector2(0.35f, 0.86f), new Vector2(0.45f, 0.76f), new Vector2(0.1f, 0.4f), new Vector2(0.05f, 0f)), bronze);
            Smith.Bit(hand, "Crucible", Foundry.Lathe("dwarf crucible", 12, new Vector2(0.12f, 0f), new Vector2(0.2f, 0.42f), new Vector2(0.28f, 0f)), Skins.Of(Surface.Molten, new Color(0.6f, 0.2f, 0.05f), 0.8f, 0.6f, new Color(1f, 0.45f, 0.1f) * 1.8f));
            var fine = new Transform[3];
            for (int f = 0; f < 3; f++)
            {
                Transform hub = fine[f] = Smith.Node(hand, "Knuckle"); hub.localRotation = Quaternion.Euler(0f, 0f, 90f + 120f * f);
                Transform c = Smith.Node(hub, "Prong", P(0.72f, 0f, 0.15f));
                Smith.Bit(c, "Prong", Foundry.Rod("dwarf prong", 7, 0.24f, 0.03f, P(0f, 0f, 0f), P(0.35f, 0f, 0.6f), P(0.2f, 0f, 1.3f), P(-0.4f, 0f, 1.8f)), steel);
                Smith.Bit(c, "Guard", Foundry.Hull("dwarf prong guard", Smith.Rib(0.1f, 0.3f, 0.5f, 0.1f), Smith.Rib(0.9f, 0.24f, 0.4f, 0.08f)), shell, P(0.32f, 0f, 0f), P(0f, 14f, 0f));
                Kitbash.Join(c);
                tongs[i * 3 + f] = Bones.Bend(c, Vector3.up, -20f, 55f, 2.4f, 0.6f);
            }
            palms[i] = Smith.Node(hand, "Ladle", P(0f, 0f, 0.7f));
            Kitbash.Join(hand, fine[0], fine[1], fine[2], palms[i]);
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            arms[i] = Bones.Arm(upper, lower, hand, 1.7f, 0.75f);
            arms[i].Elbow = P(s, 0.7f, -0.2f);
        }

        /// <summary>A heat lance in a turret under each shoulder.</summary>
        void BuildLance(int i)
        {
            float s = i * 2 - 1;
            Transform seat = Smith.Node(ship, "Lance Seat", P(s * 3.9f, -3.1f, -0.4f));
            seat.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            Smith.Of("Bridge_TurretHexagonal", steel).Fill(1.5f, 0.5f, 1.5f).Put(seat);
            Transform mount = Smith.Node(seat, "Mount", P(0f, 0.25f, 0f)), barrel = Smith.Node(mount, "Barrel", P(0f, 0.5f, 0.1f));
            Smith.Of("CraizanStar_TurretBase", shell).Fill(1.2f, 1f, 1.2f).Put(mount, P(0f, 0.35f, 0f));
            Smith.Of("SpaceSphinx_laserGun", black).Fill(0.8f, 0.7f, 1.8f).Put(barrel, P(0f, 0f, 0.3f));
            Smith.Bit(barrel, "Tube", Foundry.Lathe("dwarf lance", 10, new Vector2(0.9f, 0.24f), new Vector2(2.3f, 0.17f), new Vector2(2.35f, 0.3f), new Vector2(2.7f, 0.26f), new Vector2(2.7f, 0.12f), new Vector2(2.3f, 0f)), steel);
            for (int k = 0; k < 3; k++) Smith.Bit(barrel, "Fin", Foundry.Lathe("dwarf lance fin", 10, new Vector2(-0.05f, 0.2f), new Vector2(-0.05f, 0.4f), new Vector2(0.05f, 0.4f), new Vector2(0.05f, 0.2f)), bronze, P(0f, 0f, 1.2f + 0.35f * k));
            Kitbash.Join(barrel);
            muzzles[i] = Smith.Node(barrel, "Muzzle", P(0f, 0f, 2.8f));
            lances[i] = Bones.Gun(mount, barrel, 80f, 70f, 40f, 160f);
        }

        /// <summary>Radiator vanes in pairs up her stern, that spread as she takes heat in.</summary>
        void BuildVane(int i)
        {
            float s = i % 2 * 2 - 1; int row = i / 2;
            Transform v = Smith.Node(ship, "Vane", P(s * (1.7f - 0.2f * row), 5.2f + 1.45f * row, 0f));
            v.localRotation = Quaternion.Euler(0f, 0f, s * -52f);
            float l = 3.5f - 0.5f * row;
            Smith.Bit(v, "Blade", Foundry.Sheet("dwarf vane" + row, 3, 8, (u, w) => P((u - 0.5f) * Mathf.Lerp(1.3f, 0.3f, w), l * w, 0.25f * w * w), (u, w) => 0.1f), black);
            for (int k = 0; k < 4; k++)
            {
                float at = 0.18f + 0.19f * k;
                Smith.Bit(v, "Tube", Foundry.Rod("dwarf vane tube", 5, 0.05f, 0.04f, P(-0.5f, 0f, -0.06f), P(0.5f, 0f, -0.06f)), bronze, P(0f, l * at, 0.25f * at * at)).localScale = P(1f - 0.18f * k, 1f, 1f);
            }
            Smith.Bit(v, "Spar", Foundry.Rod("dwarf vane spar" + row, 6, 0.16f, 0.05f, P(0f, -0.3f, 0.12f), P(0f, l * 0.5f, 0.2f), P(0f, l * 1.05f, 0.4f)), steel);
            Kitbash.Join(v);
            vanes[i] = Bones.Bend(v, Vector3.forward, -45f, 45f, 1.2f, 0.65f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            yield return Breath(1.95f);
            if (Halved) yield return Breath(1.75f);       // and again, before you have settled
            yield return Wait(1.5f);
            held = false;
            for (int i = 0; i < (Halved ? 3 : 2); i++)
            {
                yield return Throw();
                yield return Wait(0.35f);
            }
            yield return Wait(0.3f);
            yield return AimedBurst(Muzzle, Halved ? 4 : 3, 0.2f, 14.5f);
            yield return Wait(0.8f);
        }

        /// <summary>In, held, and out. The seam shows where it will be from the start, and stays open a while after.</summary>
        IEnumerator Breath(float warn)
        {
            // Never where you are, never the same twice, and always on the line between two ribs.
            int best = 0; float score = float.MinValue;
            for (int k = 0; k < Ribs; k++)
            {
                float from = Mathf.Abs(Tunnel.Delta(k * Step, G.Player.Angle)), s = Random.Range(0f, 1.1f) + (from > 0.7f && from < 2.2f ? 2f : 0f) + (Mathf.Abs(Tunnel.Delta(k * Step, lastSeam)) > 0.9f ? 1f : 0f);
                if (s > score) { score = s; best = k; }
            }
            seam = lastSeam = Tunnel.Wrap(best * Step);
            split = 0f;
            held = true;
            drawTo = 1f;
            Warn();
            AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.4f);
            G.AddHazard(EmberRing.Create(G.HazardRoot, seam, warn, () => cage.position));
            yield return Wait(warn - EmberRing.Travel - Heave);
            blow.Go();
            yield return Wait(Heave);
            drawTo = 0f; draw = 0f;
            keel.Kick(P(0f, 0f, 5f), P(-24f, 0f, 0f));
            Vfx.I.Fireball(cage.position + Vector3.back * 2.5f, 2.4f, Fire);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.55f);
            Juice.I.Shake(0.4f);
            yield return Wait(EmberRing.Travel + 0.75f);
        }

        /// <summary>An arm dips its ladle, draws back, and flings a lump of slag down your line.</summary>
        IEnumerator Throw()
        {
            thrower = Halved ? 1 : Mathf.Cos(G.Player.Angle) > 0f ? 1 : 0;
            throwAt = G.Player.Angle;
            fling.Go();
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.5f);
            yield return Wait(Fling + 0.1f);
            throwAt = G.Player.Angle;
            Vfx.I.Fireball(palms[thrower].position, 0.9f, Fire);
            Hurl(throwAt, Fire, 1f, 15f);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.7f);
        }

        Vector3 Muzzle()
        {
            int s = fired++ % 2;
            lances[s].Fire(0.4f);
            Effects.I.Muzzle(muzzles[s].position, Fire, 0.9f);
            return muzzles[s].position;
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.5f); }

        /// <summary>Half gone: she runs hotter, one arm hangs dead, and the vanes on that side trail.</summary>
        protected override void OnHalved()
        {
            arms[0].Limp = true;
            for (int i = 0; i < Vanes; i += 2) { vanes[i].Limp = true; vanes[i].Droop = -30f; }
            for (int i = 0; i < 2; i++) Vfx.I.Fireball(ship.TransformPoint(P(-4.2f, 2.4f + i * 3f, -0.6f)), 1.7f, Fire);
            Bones.Jolt(1.5f);
        }

        protected override void Pose(float dt)
        {
            blow.Tick(dt); fling.Tick(dt);
            Around.Fade(backlight, CurrentZ - Z);
            bool dying = State == St.Dying;
            if (!dying)
            {
                draw = Mathf.MoveTowards(draw, drawTo, dt * (drawTo > draw ? 0.75f : 3f));
                split = Mathf.MoveTowards(split, held ? 1f : 0f, dt * (held ? 1.1f : 2.6f));
                CoreOpen = split > 0.6f;
                heat = Mathf.Lerp(heat, 0.3f + 0.6f * draw + (CoreOpen ? 0.35f : 0f) + (Halved ? 0.12f : 0f), 1f - Mathf.Exp(-dt * 5f));
                keel.Lean = P(-4f * draw + blow.Mix(0f, -3f, 6f), PlayerReady ? -4f * Mathf.Cos(G.Player.Angle) : 0f, 0f);
                keel.Shift = P(0f, -0.25f * draw, blow.Mix(0f, 0.5f, -0.6f));
            }
            PoseRibs(dying);
            // The core swells as it fills.
            float size = (1f + 0.16f * draw - (dying ? 0.1f : 0f)) * (1f + 0.015f * Mathf.Sin(FightTime * 7f));
            photosphere.transform.localScale = Vector3.one * size;
            photosphere.transform.localRotation = Quaternion.Euler(12f, FightTime * 22f, 0f);
            for (int i = 0; i < 3; i++) gimbals[i].localRotation = Quaternion.Euler(70f * i + FightTime * 26f, 35f * i, FightTime * (i % 2 == 0 ? 30f : -24f));
            if (!dying) Light(heat);
            halo.position = star.position + Vector3.forward * 0.4f;
            Suck(dt, dying);

            for (int i = 0; i < Vanes; i++) if (!vanes[i].Limp) vanes[i].Aim = (i % 2 * 2 - 1) * (16f - 34f * draw + blow.Mix(0f, -6f, 22f) + 2f * Mathf.Sin(FightTime * 1.3f - i / 2 * 0.7f));
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                if (PlayerReady) lances[i].Track(G.Player.Position);
                if (arms[i].Limp) continue;
                Vector3 rest = P(s * (6.6f + 0.5f * draw), -1.6f + 0.25f * Mathf.Sin(FightTime * 1.1f + i * 2f), -2.2f - 0.8f * draw);
                bool mine = i == thrower && fling.Busy;
                Vector3 aim = P(Mathf.Cos(throwAt), Mathf.Sin(throwAt), 0f);
                arms[i].Reach = mine ? fling.Mix(rest, P(s * 6.4f, 5.4f, 1.6f), P(s * 4.4f, 0f, 0f) + aim * 3.4f + P(0f, 0f, -5f)) : rest;
                for (int f = 0; f < 3; f++) tongs[i * 3 + f].Aim = mine ? fling.Mix(4f, -14f, 46f) : 6f + 4f * Mathf.Sin(FightTime * 1.7f + f + i);
            }
            for (int i = 0; i < 3; i++) burns[i].localScale = P(1f, 1f, dying ? 0f : 0.55f + 0.35f * draw + blow.Mix(0f, 0f, 0.9f));
        }

        void PoseRibs(bool dying)
        {
            for (int i = 0; i < Ribs; i++)
            {
                Rib g = ribs[i];
                if (dying) { g.Swing.Aim = 0f; g.Lift.Aim = g.Shut ? 4f : -46f; g.Fold.Aim = g.Shut ? 6f : -26f; continue; }
                float off = Tunnel.Delta(seam, g.At), beside = Mathf.Abs(off) < Step ? 1f : 0f, near = Mathf.Exp(-(Mathf.Abs(off) - Step * 0.5f) * 1.5f);
                float wave = 0.5f + 0.5f * Mathf.Sin(FightTime * 1.2f - i * Step * 2f);
                // Drawing, they all stand off the core and flutter in turn; the two at the seam are dragged apart and held.
                g.Swing.Aim = Mathf.Sign(off) * 21f * split * near;
                g.Lift.Aim = -5f * wave - Mathf.Lerp(15f, 88f, split * beside) * Mathf.Max(draw, split * beside) - blow.Mix(0f, -8f, 26f) * (1f - split * 0.4f);
                g.Fold.Aim = -3f * wave - Mathf.Lerp(9f, 58f, split * beside) * Mathf.Max(draw, split * beside) - blow.Mix(0f, -4f, 20f);
            }
        }

        void Light(float hot)
        {
            Color c = Color.Lerp(Coal, White, hot);
            Look.Fade(photosphere, new Color(0.7f, 0.25f, 0.06f) * (0.5f + hot), c * (0.7f + 1.6f * hot), 0.999f);
            Look.Fade(hearth, new Color(0.5f, 0.15f, 0.04f) * hot, Fire * 1.5f * hot, 0.999f);
            foreach (Rib g in ribs) if (g.Hot != null) Look.Fade(g.Hot, Color.Lerp(Coal * 0.4f, Fire * 1.6f, hot), Color.black, 0.999f);
            halo.localScale = Vector3.one * R * (0.5f + 0.9f * hot);
        }

        /// <summary>Embers off the walls of the shaft, winding in to the core faster and faster.</summary>
        void Suck(float dt, bool dying)
        {
            Vector3 to = star.position;
            bool on = draw > 0.03f && drawTo > 0f && !dying;
            foreach (Ember e in embers)
            {
                if (e.From == Vector3.zero && !on) continue;
                e.Late += dt * 0.95f;
                if (e.Late >= 1f || e.From == Vector3.zero)
                {
                    e.Late = e.From == Vector3.zero ? e.Late % 1f : 0f;
                    float a = Random.Range(0f, Tunnel.TwoPi);
                    e.From = on ? Around.At(a, Random.Range(9f, 16f), Random.Range(-8f, 34f)) : Vector3.zero;
                    e.T.gameObject.SetActive(on);
                    if (!on) continue;
                }
                float k = e.Late * e.Late;
                Vector3 At(float u) { Vector3 d = Vector3.LerpUnclamped(e.From, to, u) - to; return to + Quaternion.Euler(0f, 0f, e.Curl * 130f * u) * d; }
                Vector3 p = At(k), way = At(Mathf.Min(1f, k + 0.02f)) - p;
                e.T.position = p;
                if (way.sqrMagnitude > 1e-6f) e.T.rotation = Quaternion.LookRotation(way);
                float grow = Mathf.Clamp01(e.Late * 5f) * Mathf.Clamp01((1f - e.Late) * 6f);
                e.T.localScale = P(grow, grow, grow * (0.5f + 2.4f * e.Late));
            }
        }

        /// <summary>The core dims from white to red to black, and one after another the ribs close over it for good. Then nothing holds her up:
        /// she goes on down the shaft, point first, in silence, and far below something swallows her.</summary>
        protected override IEnumerator Die()
        {
            held = false; split = 0f; draw = drawTo = 0f;
            foreach (Ember e in embers) { e.From = Vector3.zero; e.T.gameObject.SetActive(false); }
            foreach (MeshRenderer m in Core.T.GetComponentsInChildren<MeshRenderer>()) m.enabled = false;
            arms[1].Limp = true; lances[0].Limp = lances[1].Limp = true;
            const float cooling = 2.9f;
            int shut = 0;
            for (float t = 0f; t < cooling; t += Time.deltaTime)
            {
                float hot = 1f - t / cooling;
                Light(Mathf.Max(0f, hot * 1.25f - 0.25f));
                Look.Fade(photosphere, Color.Lerp(new Color(0.03f, 0.028f, 0.032f), new Color(0.7f, 0.25f, 0.06f), hot), Color.Lerp(Color.black, Color.Lerp(Coal, White, hot * 1.4f - 0.4f), hot * 1.5f) * 1.8f, 0.999f);
                halo.localScale *= Mathf.Clamp01(hot * 1.4f);
                keel.Lean = P(3f * (1f - hot), 0f, 5f * (1f - hot));
                // Down one side and the other to the last one, each a clang, quicker and quicker.
                if (shut < Ribs && t > 0.5f + 2.1f * Mathf.Pow(shut / (Ribs - 1f), 0.75f))
                {
                    Rib g = ribs[shut % 2 == 0 ? shut / 2 : Ribs - 1 - shut / 2];
                    g.Shut = true;
                    g.Lift.Kick(260f);
                    g.Hot.enabled = false;
                    AudioHub.I.Play(Sfx.Hit, 0.9f, 0.55f - 0.012f * shut);
                    Effects.I.Sparks(cage.position + Around.At(g.At, 2.4f, -1.5f), Coal, 5);
                    Juice.I.Shake(0.12f);
                    shut++;
                }
                yield return null;
            }
            halo.gameObject.SetActive(false);
            yield return Wait(0.45f);
            backlight.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.3f);
            for (float t = 0f; t < 2.1f; t += Time.deltaTime)
            {
                keel.Shift = P(0.4f * t, -1.6f * t * t, 26f * t * t);
                keel.Lean = P(3f + 24f * t, 0f, 5f + 16f * t);
                yield return null;
            }
            Vfx.I.Fireball(ship.position, 7f, Fire);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.4f);
            Juice.I.Shake(0.5f);
            Juice.I.Flash(new Color(1f, 0.45f, 0.15f), 0.25f);
            Hull.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// The Black Dwarf's breath let go: a wall of fire that opens out from the core and is level with the ring at the end of its warning.
    /// It is hot all the way round but for one slice, in line with the seam in the ribs, and the ring is marked everywhere but there.
    /// </summary>
    public sealed class EmberRing : Standing
    {
        /// <summary>Half the slice that stays cool, in radians; and how long the fire takes to reach the ring.</summary>
        public const float Cool = 0.55f, Travel = 0.42f;
        const float Wing = 0.12f;
        System.Func<Vector3> mouth;
        float angle, fromZ;
        MeshRenderer mark;
        Transform front;
        readonly Transform[] sheets = new Transform[4];

        public static EmberRing Create(Transform parent, float seam, float warn, System.Func<Vector3> mouth)
        {
            EmberRing e = New<EmberRing>(parent, "Ember Ring", warn, 0.22f, true);
            e.angle = Tunnel.Wrap(seam); e.mouth = mouth;
            e.mark = Mark(e.transform, seam + Mathf.PI, Mathf.PI - Cool);
            e.front = Smith.Node(e.transform, "Front");
            e.front.localRotation = Quaternion.Euler(0f, 0f, seam * Mathf.Rad2Deg);
            for (int i = 0; i < e.sheets.Length; i++) e.sheets[i] = MeshKit.Child(e.front, "Flame", Sheet(i), Look.Halo(Color.white, i == 0 ? 1.5f : 1.15f), Vector3.zero, Vector3.zero).transform;
            e.Draw(0f);
            return e;
        }

        /// <summary>A sheet of flame round the ring, sized in ring radii, lying from Cool to as much short of a full turn: white at its root, torn into tongues outside.</summary>
        static Mesh Sheet(int kind) => MeshKit.Keep("ember sheet" + kind, () =>
        {
            const int n = 260, rows = 7;
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n, a = Mathf.Lerp(Cool, Tunnel.TwoPi - Cool, k), end = Mathf.Clamp01(Mathf.Min(k, 1f - k) * 16f);
                float lick = 0.5f + 0.5f * Mathf.Sin(a * (17f + kind * 5f) + kind * 2f) * Mathf.Sin(a * (7f + kind) + 1f), roar = 0.5f + 0.5f * Mathf.Sin(a * (31f - kind * 4f) + kind);
                float inner = 0.8f - 0.06f * roar - 0.05f * kind, outer = 1.06f + (0.42f * lick + 0.16f * roar) * end;
                for (int j = 0; j < rows; j++)
                {
                    float w = j / (rows - 1f), r = Mathf.Lerp(inner, outer, w), lean = 0.07f * w * w * Mathf.Sin(a * 9f + kind * 3f) * end;
                    v.Add(new Vector3(Mathf.Cos(a + lean) * r, Mathf.Sin(a + lean) * r, -0.12f * w + 0.05f * kind));
                    float bright = Mathf.Clamp01(w * 5f) * Mathf.Pow(1f - w, 0.9f) * 1.5f * (0.55f + 0.45f * roar) * (0.25f + 0.75f * end);
                    c.Add(Color.Lerp(new Color(1f, 0.74f, 0.34f), new Color(1f, 0.16f, 0.02f), Mathf.Pow(w, 0.6f)) * bright);
                    u.Add(new Vector2(0.5f, 0.5f));
                }
            }
            for (int i = 0; i < n; i++)
                for (int j = 0; j + 1 < rows; j++) { int p = i * rows + j, q = p + rows; t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 }); }
            var m = new Mesh { name = "ember-sheet" };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        });

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.55f && Mathf.Abs(Tunnel.Delta(angle, Mathf.Atan2(p.y, p.x))) > Cool - hull - Wing;

        public override float LaneAt(float from) => Age > WarnTime - 1.2f && Age < LiveTo + 0.1f ? angle : float.NaN;

        protected override void Draw(float dt)
        {
            mark.enabled = Age < WarnTime;
            float k = Mathf.Clamp01((Age - WarnTime + Travel) / Travel);
            bool on = k > 0f && Left01 < 1f;
            if (front.gameObject.activeSelf != on) front.gameObject.SetActive(on);
            if (!on) return;
            if (fromZ <= 0f) fromZ = mouth().z - 3f;
            // Out of the cage to the ring in Travel, through it, and away past you.
            float past = Mathf.Max(0f, Age - WarnTime), z = past > 0f ? -past * 24f : fromZ * (1f - k * k);
            float wide = past > 0f ? Tunnel.RingRadius * (1f + past * 0.5f) : Mathf.Lerp(1.6f, Tunnel.RingRadius, k);
            front.localPosition = new Vector3(0f, 0f, z);
            for (int i = 0; i < sheets.Length; i++)
            {
                float flick = (1f + 0.05f * Mathf.Sin(Age * (43f + i * 9f) + i * 2f)) * (1f - 0.03f * i);
                sheets[i].localScale = new Vector3(wide * flick, wide * flick, wide);
                sheets[i].localPosition = new Vector3(0f, 0f, i * 0.8f * k);
            }
        }

        protected override void OnStrike()
        {
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.5f);
            Juice.I.Shake(0.35f);
            for (int i = 0; i < 9; i++) { float a = angle + Mathf.Lerp(Cool + 0.3f, Tunnel.TwoPi - Cool - 0.3f, i / 8f); Vfx.I.Fireball(Tunnel.Ring(a) * 1.15f, 1.3f, new Color(1f, 0.4f, 0.1f)); }
        }
    }
}
