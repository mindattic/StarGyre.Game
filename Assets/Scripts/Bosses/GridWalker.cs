using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 68, KILL ZONE: THE GRID (RSG-T137), an armoured warship on eight jointed legs that lives on the hulk of the last ship to come this way,
    /// and runs round it. A cutting head under its bow draws a line of laser on the ring as it goes, and the line stays: keep ahead of the head,
    /// and never cross what it has drawn. The coils on its back burn down as it draws. When they are dark it squats, the hood over its emitter
    /// hub lifts so that it can charge, and the hub can be hurt from right in front of it.
    /// </summary>
    public sealed partial class GridWalker : KitBoss
    {
        internal static readonly Color Red = new Color(1f, 0.13f, 0.08f);
        static readonly Color Steel = new Color(0.2f, 0.22f, 0.24f), Pale = new Color(0.42f, 0.46f, 0.48f), Wreck = new Color(0.13f, 0.14f, 0.15f);
        const int Pairs = 4, Legs = Pairs * 2, Coils = 5, Cuts = 5;
        // The hulk's girth, how big the walker is, how high it stands off the hulk, and how far to each side its feet go down.
        const float Girth = 2.9f, Big = 1.4f, Stands = 2.05f * Big, Squats = 1.7f * Big, Splay = 1.12f, Thigh = 1.9f, Shin = 2.5f, Depth = -1.4f;
        const float Bare = 0.62f;

        sealed class Leg
        {
            public float Side, Z, Foot, From, Swing = 1f;       // where the foot is, round the hulk; Swing 0 to 1 while it is in the air
            public int Set;
            public Transform Upper, Lower, Pad, Hip;
            public bool Loose;
            public float Knock;         // in the second form: 0 to 1, how far it hangs since its emitter was shot off (RSG-T313)
        }

        sealed class Hub : Lock
        {
            readonly GridWalker boss;
            public Hub(GridWalker boss) { this.boss = boss; }
            public override bool Open(Part p) => boss.CoreOpen;
            public override float StandAt(Part p, KitBoss b, ref bool roll) => boss.CoreOpen ? Tunnel.Wrap(boss.at.At) : float.NaN;
        }

        readonly Leg[] legs = new Leg[Legs];
        readonly MeshRenderer[] coils = new MeshRenderer[Coils];
        readonly Transform[] cuts = new Transform[Cuts], muzzles = new Transform[2], plates = new Transform[2];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        Skeleton.Spring at, height;
        Skeleton.Hinge hood;
        Skeleton.Turret cutter;
        Transform hulk, walker, body, lens, hub, backlight, wounds;
        readonly List<LaserLine> lines = new List<LaserLine>();
        float atTo = Mathf.PI * 0.5f, charge = 1f, smoke, twitch;
        bool dry, squats;
        int next;

        protected override float Uptime => 0.27f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body; everything faces -z

        static Kitbash.Job Works(string part, float shade = 1f) => Kitbash.Of(part).Paint(Livery.Grey, new Color(0.36f, 0.39f, 0.41f) * shade, 0f);

        protected override void Build()
        {
            Body.Radius = 3.8f;
            Material steel = Skins.Of(Surface.Plate, Steel, 6f, 0.06f), pale = Skins.Of(Surface.Plate, Pale, 6f, 0.07f), dark = Skins.Of(Surface.Plate, Wreck * 0.55f, 6f, 0.04f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.62f, 0.85f, 0.75f), 0.28f, R * 4.6f);
            hulk = NewNode("Hulk");
            BuildHulk();
            walker = NewNode("Walker");
            walker.localScale = Vector3.one * Big;
            body = SiegeYard.Node(walker, "Body", Vector3.zero);
            BuildWalker(steel, pale, dark);
            BuildCoils(steel, pale, dark);
            for (int i = 0; i < Legs; i++) BuildLeg(i, steel, pale, dark);
            at.At = atTo;
            height.At = Stands;
            foreach (Leg l in legs) l.Foot = l.From = Rest(l);
            BuildSecond();
            Walk(0f);
        }

        /// <summary>What is left of number four hundred and twelve, broken off short and long cold: you see into her from the break, with the rest of the ship behind.</summary>
        void BuildHulk()
        {
            Material Burnt(float shade, float tile = 6f) => Skins.Of(Surface.Plate, new Color(shade * 1.04f, shade, shade * 0.95f), tile, 0.03f);
            Material skin = Burnt(0.062f, 8f), soot = Burnt(0.024f), frame = Burnt(0.075f);
            for (int i = 0; i < Cuts; i++)
            {
                int n = i;
                Transform t = cuts[i] = SiegeYard.Node(hulk, "Length", new Vector3(0f, 0f, (i - 1.6f) * DeadHull.Long));
                Act01A.Weld(t, "grid hulk plating" + i, skin, s => DeadHull.Plating(s, n, Girth));
                if (i > 1) Act01A.Weld(t, "grid hulk drum", soot, s => DeadHull.Drum(s, Girth));
            }
            Act01A.Weld(cuts[0], "grid hulk tongues", soot, s => DeadHull.Tongues(s, Girth));
            Act01A.Weld(cuts[0], "grid hulk bones", frame, s => DeadHull.Bones(s, Girth));
            Act01A.Weld(cuts[Cuts - 1], "grid hulk stumps", skin, s => DeadHull.Stumps(s, Girth));
            // Her decks don't lie level: she rolled as she broke.
            Transform inside = SiegeYard.Node(cuts[0], "Inside", Vector3.zero, new Vector3(0f, 0f, 13f));
            Act01A.Weld(inside, "grid hulk decks", frame, s => DeadHull.Decks(s));
            for (int k = 0; k < 4; k++) { int n = k; Act01A.Weld(inside, "grid hulk rooms" + k, Burnt(new[] { 0.055f, 0.036f, 0.021f, 0.008f }[k]), s => DeadHull.Backs(s, n)); }
            Act01A.Weld(inside, "grid hulk fittings", Burnt(0.085f, 4f), s => DeadHull.Fittings(s));
            Act01A.Weld(inside, "grid hulk cables", Look.Lit(new Color(0.03f, 0.028f, 0.027f), 0.2f), s => DeadHull.Cables(s));
            Transform rest = SiegeYard.Node(hulk, "Dead ship", new Vector3(0f, 0f, 15.5f), new Vector3(0f, 180f, 9f));
            SiegeYard.Ship(rest, "VoidWhale", 10, Livery.Grey, 19f, 0f, Vector3.zero, t => Works("VoidWhale_Main_Body", 0.3f).Fill(6f, 5f, 17f).Put(t));
        }

        /// <summary>The walker: a stock hull with its forelimbs raised, shouldered in extra plate, the cutter slung under its bow and a gun on each shoulder.
        /// +y of it is away from the hulk.</summary>
        void BuildWalker(Material steel, Material pale, Material dark)
        {
            Transform ship = SiegeYard.Node(body, "Hull", new Vector3(0f, 0.25f, 0.4f), new Vector3(0f, 180f, 0f));
            SiegeYard.Ship(ship, "SpaceSphinx", 4, Livery.Grey, 5.4f, 1.3f, Vector3.zero, t =>
            {
                Works("GalacticLeopard_Main_Forepart").Fill(2.6f, 1.5f, 4.6f).Put(t);
                for (int e = -1; e <= 1; e += 2) Works("StriderOx_Thruster").Fill(1.2f, 1.1f, 2.4f).Mirror(e < 0).Put(t, new Vector3(e * 1.7f, 0.1f, 0f));
            });
            Transform belly = SiegeYard.Node(body, "Chassis", Vector3.zero);
            SiegeYard.Put(belly, "Keel", Foundry.Hull("grid keel", new Foundry.Rib(-2.3f, 1.1f, 0.6f, 0.16f), new Foundry.Rib(-1.4f, 1.9f, 0.9f, 0.24f), new Foundry.Rib(1.8f, 1.9f, 0.9f, 0.24f), new Foundry.Rib(2.6f, 1.2f, 0.6f, 0.16f)), steel, new Vector3(0f, -0.62f, 0f));
            for (int k = 0; k < Pairs; k++) SiegeYard.Put(belly, "Axle", Foundry.Rod("grid axle", 8, 0.2f, 0.2f, new Vector3(-1.25f, 0f, 0f), Vector3.zero, new Vector3(1.25f, 0f, 0f)), pale, new Vector3(0f, -0.6f, HipZ(k)));
            Kitbash.Join(belly);
            for (int i = 0; i < 2; i++)
            {
                float e = i == 0 ? -1f : 1f;
                Transform p = plates[i] = SiegeYard.Node(body, "Shoulder", new Vector3(e * 1.75f, 0.8f, -0.5f));
                for (int k = 0; k < 3; k++) SiegeYard.Put(p, "Plate", Foundry.Sheet("grid shoulder" + i + k, 5, 4, (u, v) => { float th = Mathf.Lerp(-20f, 70f, v) * Mathf.Deg2Rad; return new Vector3(e * Mathf.Cos(th) * (1f - 0.12f * k), Mathf.Sin(th) * (0.95f - 0.1f * k), (u - 0.5f) * 1.25f + 1.1f * k - 0.6f); }, (u, v) => 0.12f), k == 1 ? pale : steel);
                Kitbash.Join(p);
                Transform seat = SiegeYard.Node(body, "Battery", new Vector3(e * 1.25f, 1.25f, 0.3f), Quaternion.LookRotation(Vector3.back, Vector3.up)), mount = SiegeYard.Node(seat, "Turret", new Vector3(0f, 0.1f, 0f)), barrels = SiegeYard.Node(mount, "Barrels", new Vector3(0f, 0.3f, 0.3f));
                Works("Bridge_TurretBase").Fill(0.9f, 0.25f, 0.9f).Put(seat);
                Kitbash.Of("GalacticLeopard_Parts_Turret").Fill(0.75f, 0.5f, 1f).Paint(Livery.Grey, new Color(0.5f, 0.54f, 0.56f), 0.8f).Put(mount, new Vector3(0f, 0.28f, 0f));
                for (int k = -1; k <= 1; k += 2) Works("CraizanStar_TurretBarrel", 1.2f).Fill(0.15f, 0.18f, 1.3f).Pivot(0f, 0f, -0.8f).Put(barrels, new Vector3(k * 0.17f, 0f, 0f));
                Kitbash.Join(barrels);
                muzzles[i] = SiegeYard.Node(barrels, "Muzzle", new Vector3(0f, 0f, 1.3f));
                guns[i] = Bones.Gun(mount, barrels, 70f, 60f, 60f, 160f);
            }
            // The cutter: a gimballed head on a bracket under the bow, its lens in a deep hood.
            Transform hang = SiegeYard.Node(body, "Cutter", new Vector3(0f, -0.75f, -2.5f), Quaternion.LookRotation(Vector3.back, Vector3.up)), neck = SiegeYard.Node(hang, "Gimbal", Vector3.zero), head = SiegeYard.Node(neck, "Head", new Vector3(0f, 0f, 0.35f));
            SiegeYard.Put(neck, "Yoke", Foundry.Lathe("grid cutter yoke", 14, new Vector2(-0.4f, 0.3f), new Vector2(0f, 0.52f), new Vector2(0.3f, 0.52f), new Vector2(0.3f, 0.36f)), pale);
            SiegeYard.Put(head, "Barrel", Foundry.Lathe("grid cutter", 16, new Vector2(-0.4f, 0f), new Vector2(-0.4f, 0.42f), new Vector2(0.4f, 0.4f), new Vector2(0.7f, 0.5f), new Vector2(1f, 0.46f), new Vector2(1f, 0.32f), new Vector2(0.5f, 0.24f), new Vector2(0.5f, 0f)), steel);
            for (int k = 0; k < 4; k++) SiegeYard.Put(head, "Fin", MeshKit.Box(new Vector3(0.07f, 0.24f, 0.9f)), dark, Forge.Polar(k * Mathf.PI * 0.5f + 0.78f, 0.5f, 0.1f), new Vector3(0f, 0f, k * 90f - 45f));
            Kitbash.Join(head);
            SiegeYard.Put(head, "Lens", Foundry.Lathe("grid cutter lens", 12, new Vector2(0.56f, 0.24f), new Vector2(0.62f, 0.14f), new Vector2(0.64f, 0f)), Look.Glow(Red, 2.4f));
            lens = SiegeYard.Node(head, "Emitter", new Vector3(0f, 0f, 1f));
            cutter = Bones.Gun(neck, head, 80f, 80f, 80f, 420f);
            wounds = SiegeYard.Node(body, "Wounds", new Vector3(-1.4f, 0.9f, -0.8f));
            for (int k = 0; k < 6; k++) SiegeYard.Put(wounds, "Torn", Foundry.Rod("grid torn", 5, 0.07f, 0.01f, Vector3.zero, new Vector3(0.05f, 0.25f, -0.2f), new Vector3(0.25f, 0.35f, -0.5f)), dark, Forge.Polar(k, 0.4f), new Vector3(0f, 0f, k * 61f));
            wounds.gameObject.SetActive(false);
        }

        /// <summary>Its battery: five coils over the back that say how much line it has left, and in front of them, over the bow, the emitter hub under its hood.</summary>
        void BuildCoils(Material steel, Material pale, Material dark)
        {
            Transform rack = SiegeYard.Node(body, "Rack", Vector3.zero);
            for (int k = 0; k < Coils; k++)
            {
                // Each stands higher than the one before it, so that all five show over the hub from in front.
                float z = -0.7f + 0.62f * k, w = 1.02f + 0.07f * k, h = 1.35f + 0.38f * k;
                Vector3[] Hoop(float under) => new[] { new Vector3(-w, 0.6f, z), new Vector3(-w * 0.94f, 0.7f + h * 0.52f, z), new Vector3(-w * 0.6f, 0.7f + h * 0.86f - under, z), new Vector3(0f, 0.7f + h - under, z), new Vector3(w * 0.6f, 0.7f + h * 0.86f - under, z), new Vector3(w * 0.94f, 0.7f + h * 0.52f, z), new Vector3(w, 0.6f, z) };
                SiegeYard.Put(rack, "Former", Foundry.Rod("grid tall former" + k, 8, 0.17f, 0.17f, Hoop(0.13f)), dark);
                coils[k] = SiegeYard.Put(body, "Coil", Foundry.Rod("grid tall coil" + k, 6, 0.1f, 0.1f, Hoop(0f)), Look.Glow(Color.white, 1f)).GetComponent<MeshRenderer>();
            }
            // The hub's housing, tipped toward you.
            SiegeYard.Put(rack, "Housing", Foundry.Lathe("grid hub housing", 16, new Vector2(0.9f, 0.7f), new Vector2(-0.1f, 0.92f), new Vector2(-0.4f, 0.86f), new Vector2(-0.4f, 0.66f), new Vector2(0f, 0.6f), new Vector2(0f, 0f)), steel, new Vector3(0f, 1f, -1.6f), new Vector3(24f, 0f, 0f));
            Kitbash.Join(rack);
            hub = SiegeYard.Node(body, "Hub seat", new Vector3(0f, 1f, -1.6f), new Vector3(24f, 0f, 0f));
            Transform glass = NewNode("Hub");
            glass.localScale = Vector3.one * Big;
            for (int k = 0; k < 2; k++) Lamp(glass, Foundry.Lathe("grid hub ring" + k, 6, new Vector2(0.06f, 0.56f - 0.26f * k), new Vector2(-0.1f - 0.12f * k, 0.52f - 0.26f * k), new Vector2(-0.14f - 0.14f * k, 0.36f - 0.26f * k), new Vector2(0f, 0.34f - 0.26f * k)), Vector3.zero).localRotation = Forge.Turn(30f * k);
            for (int k = 0; k < 3; k++) SiegeYard.Put(glass, "Contact", Foundry.Rod("grid contact", 5, 0.07f, 0.04f, new Vector3(0.62f, 0f, 0f), new Vector3(0.5f, 0f, -0.26f), new Vector3(0.2f, 0f, -0.34f)), pale, Vector3.zero, new Vector3(0f, 0f, 90f + 120f * k));
            Core = new Part { Name = "Emitter Hub", T = glass, Hp = 100, Max = 100, Color = Red, Size = 2f };
            Ride(Core, SiegeYard.Node(hub, "Seat", new Vector3(0f, 0f, -0.16f)));
            Guard(new Hub(this), Core);
            Transform lid = SiegeYard.Node(SiegeYard.Node(hub, "Hood hinge", new Vector3(0f, 0.9f, 0f)), "Hood", Vector3.zero);
            SiegeYard.Put(lid, "Shell", Foundry.Sheet("grid hood", 6, 5, (u, v) => { float a = (u - 0.5f) * 2f; return new Vector3(a * 0.98f * (1f - 0.24f * v * v), -1.84f * v, -0.52f - 0.2f * Mathf.Sin(v * Mathf.PI) + 0.22f * a * a); }, (u, v) => 0.12f), steel);
            for (int e = -1; e <= 1; e += 2) SiegeYard.Put(lid, "Arm", Foundry.Rod("grid hood arm" + e, 5, 0.09f, 0.07f, new Vector3(e * 0.6f, 0f, 0f), new Vector3(e * 0.7f, -0.2f, -0.5f), new Vector3(e * 0.6f, -1.3f, -0.66f)), pale);
            Kitbash.Join(lid);
            hood = Bones.Bend(lid, Vector3.right, 0f, 112f, 2.6f, 0.75f);
        }

        static float HipZ(int pair) => (pair - 1.5f) * 1.15f;

        void BuildLeg(int i, Material steel, Material pale, Material dark)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            int pair = i / 2;
            var l = legs[i] = new Leg { Side = side, Z = (pair - 1.5f) * 2.1f, Set = (pair + (side > 0f ? 0 : 1)) % 2 };
            l.Hip = SiegeYard.Node(body, "Hip", new Vector3(side * 1.25f, -0.55f, HipZ(pair)));
            Works("Cylinderical_Joint", 1.2f).Fill(0.6f, 0.6f, 0.6f).Put(l.Hip);
            Transform all = NewNode("Leg");
            all.localScale = Vector3.one * Big;
            l.Upper = SiegeYard.Node(all, "Thigh", Vector3.zero);
            SiegeYard.Put(l.Upper, "Bone", Foundry.Hull("grid thigh", new Foundry.Rib(0f, 0.3f, 0.34f, 0.08f), new Foundry.Rib(0.4f, 0.46f, 0.6f, 0.14f), new Foundry.Rib(1.4f, 0.4f, 0.5f, 0.12f), new Foundry.Rib(Thigh, 0.28f, 0.34f, 0.08f)), steel);
            SiegeYard.Put(l.Upper, "Ram", Foundry.Rod("grid thigh ram", 6, 0.09f, 0.09f, new Vector3(0f, -0.34f, 0.2f), new Vector3(0f, -0.4f, 0.9f), new Vector3(0f, -0.2f, 1.7f)), pale);
            Works("Cylinderical_Joint", 1.4f).Fill(0.5f, 0.5f, 0.5f).Put(l.Upper, new Vector3(0f, 0f, Thigh));
            Kitbash.Join(l.Upper);
            l.Lower = SiegeYard.Node(all, "Shin", Vector3.zero);
            SiegeYard.Put(l.Lower, "Bone", Foundry.Hull("grid shin", new Foundry.Rib(0f, 0.26f, 0.32f, 0.07f), new Foundry.Rib(0.5f, 0.34f, 0.52f, 0.1f), new Foundry.Rib(1.5f, 0.22f, 0.3f, 0.06f), new Foundry.Rib(Shin, 0.12f, 0.14f, 0.03f)), pale);
            SiegeYard.Put(l.Lower, "Guard", Foundry.Hull("grid shin guard", new Foundry.Rib(0.2f, 0.3f, 0.08f, 0.02f, 0.3f), new Foundry.Rib(0.9f, 0.36f, 0.1f, 0.02f, 0.34f), new Foundry.Rib(1.7f, 0.14f, 0.06f, 0.02f, 0.2f)), steel);
            Kitbash.Join(l.Lower);
            l.Pad = SiegeYard.Node(all, "Pad", Vector3.zero);
            SiegeYard.Put(l.Pad, "Foot", Foundry.Lathe("grid foot", 10, new Vector2(-0.1f, 0f), new Vector2(-0.1f, 0.34f), new Vector2(0.06f, 0.3f), new Vector2(0.3f, 0.12f), new Vector2(0.3f, 0f)), dark);
            for (int k = 0; k < 3; k++) SiegeYard.Put(l.Pad, "Claw", Foundry.Rod("grid foot claw", 5, 0.08f, 0.02f, new Vector3(0.2f, 0f, 0.05f), new Vector3(0.48f, 0f, 0f), new Vector3(0.56f, 0f, -0.2f)), pale, Vector3.zero, new Vector3(0f, 0f, 120f * k + 30f));
            Kitbash.Join(l.Pad);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            bool late = Halved;
            yield return Draw(late);
            yield return Dry(late ? 2.5f : 2.8f);
            // Up again, and its guns keep you moving while the head cools.
            yield return AimedBurst(Gun, late ? 5 : 4, 0.18f, 15f, () => State != St.Fight);
            yield return Wait(0.3f);
            if (!late) yield break;
            yield return Net();
            yield return Dry(2.3f);
            yield return Wait(0.3f);
        }

        /// <summary>It sets off after you from well behind, and what it draws stays drawn until the coils are dark.</summary>
        IEnumerator Draw(bool late)
        {
            float way = Random.value < 0.5f ? 1f : -1f, rate = late ? 1.95f : 1.6f, length = late ? 4.3f : 4.1f, start = G.Player.Angle - way * 1.35f;
            Go(start);
            LaserLine l = Line(start, way, rate, length);
            yield return Wait(LaserLine.Warn);
            while (l != null && l.Drawing)
            {
                Go(l.HeadTurned);
                charge = 1f - l.Share;
                yield return null;
            }
            charge = 0f;
        }

        /// <summary>From half its health on: it plants itself across from you and draws both ways at once, until there is one opening left, and you are in it.</summary>
        IEnumerator Net()
        {
            float across = G.Player.Angle + Mathf.PI;
            Go(across);
            LaserLine a = Line(across, 1f, 2.1f, Mathf.PI - 0.82f), b = Line(across, -1f, 2.1f, Mathf.PI - 0.82f);
            yield return Wait(LaserLine.Warn);
            bool shot = false;
            while (a != null && a.Drawing)
            {
                charge = 1f - a.Share;
                if (!shot && a.Share > 0.55f)
                {
                    shot = true;
                    G.Shots.FireEnemy(Gun(), across + Mathf.PI + 0.3f, 13f);
                }
                yield return null;
            }
            charge = 0f;
        }

        LaserLine Line(float start, float way, float rate, float length)
        {
            LaserLine l = LaserLine.Create(G.HazardRoot, () => lens.position, start, way, rate, length, () => State == St.Fight);
            G.AddHazard(l);
            lines.Add(l);
            return l;
        }

        /// <summary>Round the hulk to there, the shorter way.</summary>
        void Go(float to) => atTo = at.At + Tunnel.Delta(at.At, to);

        /// <summary>Out of charge: the line dies, it goes down on its haunches, and the hood lifts off the hub until the coils are full.</summary>
        IEnumerator Dry(float seconds)
        {
            foreach (LaserLine l in lines) if (l != null) l.Fade();
            lines.Clear();
            dry = squats = true;
            twitch = 0f;
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.5f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                charge = Mathf.Clamp01((t - 0.5f) / (seconds - 0.6f));
                yield return null;
            }
            charge = 1f;
            dry = squats = false;
            AudioHub.I.Play(Sfx.Flick, 0.8f, 0.5f);
            yield return Wait(0.35f);
        }

        Vector3 Gun()
        {
            next = 1 - next;
            guns[next].Fire(0.35f);
            Effects.I.Muzzle(muzzles[next].position, Red, 0.6f);
            AudioHub.I.Play(Sfx.Shot, 0.35f, 0.7f);
            return muzzles[next].position;
        }

        protected override void OnHalved()
        {
            wounds.gameObject.SetActive(true);
            height.Speed -= 6f;
            Vector3 up = walker.up;
            Drifter.Loose(plates[0], transform.parent, up * 6f + new Vector3(0f, 0f, 3f), new Vector3(0f, -4f, 2f), new Vector3(40f, 90f, 60f), 3f);
            Effects.I.Burst(walker.position, Red, 2f, 16, false);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.9f);
            Juice.I.Shake(0.4f);
        }

        // ---------------------------------------------------------------- how it moves

        float Rest(Leg l) => at.At - l.Side * (Splay - 0.1f * Mathf.Abs(l.Z) / 3.1f);

        protected override void Pose(float dt)
        {
            if (Form == 2) return;      // it stands then, and PoseSecond says how (RSG-T313)
            bool dying = State == St.Dying;
            Around.Fade(backlight, CurrentZ - Z);
            if (!dying) at.Tick(atTo, 1.9f, 1f, dt);
            height.Tick(squats ? Squats : Stands, 2f, 0.7f, dt);
            CoreOpen = dry && !dying && hood.Angle > 55f;
            hood.Aim = dry || dying ? 104f : 0f;
            Walk(dt);
            foreach (Skeleton.Turret g in guns) g.Track(G.Player.Position);
            LaserLine now = null;
            foreach (LaserLine l in lines) if (l != null && !l.Dead) { now = l; break; }
            cutter.Track(Tunnel.Ring(now != null ? now.Head : at.At));
            for (int k = 0; k < Coils; k++)
            {
                // They go dark from the back forward as the charge runs down.
                float full = Mathf.Clamp01(charge * Coils - (Coils - 1 - k));
                Look.Fade(coils[k], Red * Mathf.Lerp(0.1f, 2.2f + 0.3f * Mathf.Sin(FightTime * 17f + k), full), Color.black, 0.999f);
            }
            smoke -= dt;
            if (Halved && smoke < 0f && !dying) { smoke = 0.13f; Vfx.I.Burn(wounds.position, 1.5f, Random.value); }
        }

        /// <summary>The walker where it is on the hulk, and every foot either planted or on its way to where it should be. One set of legs steps at a time.</summary>
        void Walk(float dt)
        {
            float a = at.At;
            Vector3 up = Forge.Polar(a, 1f);
            // Sunk between its knees when it squats, with a shudder in it while it charges.
            twitch += dt;
            float shake = dry ? 0.03f * Mathf.Sin(twitch * 41f) * Mathf.Clamp01(1f - charge) : 0f;
            walker.localPosition = Forge.Polar(a, Girth + height.At + shake, Depth);
            walker.localRotation = Quaternion.LookRotation(Vector3.forward, up);
            body.localRotation = Quaternion.Euler(squats ? -3f : 4f, 0f, -Mathf.Clamp(at.Speed, -2.5f, 2.5f) * 5f);

            int moving = -1;
            foreach (Leg l in legs) if (l.Swing < 1f && !l.Loose) moving = l.Set;
            foreach (Leg l in legs)
            {
                if (l.Loose) continue;
                float rest = Rest(l) + Mathf.Clamp(at.Speed * 0.13f, -0.32f, 0.32f);
                if (l.Swing >= 1f && Mathf.Abs(rest - l.Foot) > (Mathf.Abs(at.Speed) > 0.3f ? 0.26f : 0.07f) && (moving < 0 || moving == l.Set)) { l.Swing = 0f; l.From = l.Foot; moving = l.Set; }
                float lift = 0f;
                if (l.Swing < 1f)
                {
                    l.Swing = Mathf.Min(1f, l.Swing + dt / Mathf.Lerp(0.24f, 0.11f, Mathf.Clamp01(Mathf.Abs(at.Speed) / 2f)));
                    l.Foot = Mathf.Lerp(l.From, rest, Tunnel.EaseInOut(l.Swing));
                    lift = 0.8f * Mathf.Sin(l.Swing * Mathf.PI);
                    if (l.Swing >= 1f && dt > 0f && Random.value < 0.3f) Effects.I.Sparks(l.Pad.position, Color.white * 0.8f, 1);
                }
                Vector3 outward = Forge.Polar(l.Foot, 1f), foot = Forge.Polar(l.Foot, DeadHull.Skin(l.Foot, Girth) + 0.14f + lift, Depth + l.Z) / Big;
                Set(l, transform.InverseTransformPoint(l.Hip.position) / Big, foot, up - Forge.Polar(a + Mathf.PI * 0.5f, 0.9f * l.Side));
                l.Pad.SetLocalPositionAndRotation(foot, Quaternion.LookRotation(outward, Vector3.forward));
            }
        }

        /// <summary>Two bones from hip to foot, the knee standing out that way.</summary>
        static void Set(Leg l, Vector3 hip, Vector3 foot, Vector3 knee)
        {
            Vector3 d = foot - hip;
            float far = Mathf.Clamp(d.magnitude, Shin - Thigh + 0.05f, Thigh + Shin - 0.02f);
            d = d.normalized;
            float along = (Thigh * Thigh - Shin * Shin + far * far) / (2f * far), out_ = Mathf.Sqrt(Mathf.Max(0f, Thigh * Thigh - along * along));
            Vector3 side = Vector3.ProjectOnPlane(knee, d).normalized, joint = hip + d * along + side * out_;
            l.Upper.SetLocalPositionAndRotation(hip, Quaternion.LookRotation(joint - hip, side));
            l.Lower.SetLocalPositionAndRotation(joint, Quaternion.LookRotation(foot - joint, side));
        }

        /// <summary>It starts a last line, and closes it. The loop draws in, a net of them, and goes through the hulk and everything on it.</summary>
        protected override IEnumerator Die()
        {
            if (Form == 2) { yield return DieStanding(); yield break; }
            squats = dry = false;
            charge = 1f;
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.5f);
            var hoops = new Transform[Cuts - 1];
            var lights = new List<MeshRenderer>();
            for (int i = 0; i < hoops.Length; i++)
            {
                hoops[i] = SiegeYard.Node(NewNode("Loop"), "Loop", new Vector3(0f, 0f, cuts[i].localPosition.z + 1.15f));
                for (int k = 0; k < LaserLine.Round; k++) lights.Add(LaserLine.Bit(hoops[i], k * Tunnel.TwoPi / LaserLine.Round));
            }
            // It runs right round, faster than it ever has, with the line closing behind it.
            float from = at.At;
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                float u = t / 1.1f;
                at.Speed = Tunnel.TwoPi / 1.1f;
                at.At = from + Tunnel.TwoPi * u;
                charge = 1f - u;
                for (int n = 0; n < lights.Count; n++)
                {
                    int k = n % LaserLine.Round, h = n / LaserLine.Round;
                    lights[n].enabled = Mathf.Repeat(k * Tunnel.TwoPi / LaserLine.Round - from, Tunnel.TwoPi) < Tunnel.TwoPi * u - 0.25f * h;
                }
                foreach (Transform h in hoops) h.localScale = Vector3.one * (Girth + 5f);
                yield return null;
            }
            foreach (MeshRenderer m in lights) m.enabled = true;
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.7f);
            yield return Wait(0.18f);
            // In it comes.
            var gone = new float[Cuts];
            bool through = false;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                float size = Mathf.Lerp(Girth + 5f, 0.01f, Mathf.Pow(Mathf.Clamp01(t / 0.8f), 1.6f));
                foreach (Transform h in hoops) { h.localScale = Vector3.one * size; h.gameObject.SetActive(t < 0.8f); }
                if (!through && size < Girth + 2f)
                {
                    through = true;
                    AudioHub.I.Play(Sfx.BigBoom, 0.9f, 1f);
                    Juice.I.Shake(0.6f);
                    Juice.I.Flash(Red, 0.25f);
                    Vfx.I.Fireball(walker.position, 2.4f, Red);
                    foreach (Leg l in legs)
                    {
                        l.Loose = true;
                        foreach (Transform b in new[] { l.Upper, l.Lower, l.Pad })
                            Drifter.Loose(b, transform.parent, walker.up * Random.Range(2f, 6f) + new Vector3(Random.Range(-3f, 3f), Random.Range(-2f, 2f), Random.Range(1f, 5f)), new Vector3(0f, -3f, 2f), Random.onUnitSphere * 120f, 3f);
                    }
                    Drifter.Loose(plates[1], transform.parent, walker.up * 6f + new Vector3(2f, 0f, 3f), new Vector3(0f, -4f, 2f), new Vector3(60f, 40f, 90f), 3f);
                }
                if (through)
                {
                    // The hulk comes apart in lengths, each going its own way; what is left of the walker goes with it.
                    for (int i = 0; i < Cuts; i++)
                    {
                        gone[i] += Time.deltaTime;
                        float a = i * 2.3f + 0.6f;
                        cuts[i].localPosition += (Forge.Polar(a, 1.1f) + new Vector3(0f, 0f, 0.9f * (i - 1.4f))) * (gone[i] * 1.6f * Time.deltaTime);
                        cuts[i].Rotate((i % 2 == 0 ? 13f : -17f) * Time.deltaTime, (i % 3 - 1) * 15f * Time.deltaTime, 0f);
                        if (Random.value < 1.6f * Time.deltaTime) Effects.I.Sparks(cuts[i].position + Forge.Polar(Random.value * Tunnel.TwoPi, Girth), Red, 5);
                    }
                    height.Speed += 5f * Time.deltaTime;
                    if (Random.value < 8f * Time.deltaTime) Vfx.I.Fireball(CentrePos + new Vector3(Random.Range(-3f, 3f), Random.Range(-3f, 3f), Random.Range(-3f, 4f)), Random.Range(0.8f, 1.8f), Red);
                    if (Random.value < 4f * Time.deltaTime) AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.7f, 1.1f));
                }
                yield return null;
            }
            Blast(6.5f);
        }
    }

    /// <summary>
    /// What THE GRID walks on: a ship broken in two, seen into from the break. Slab-sided, holed, burnt at the edge, with its decks and rooms
    /// open and its frames, stringers, pipes and cables standing out of it. Lengths run along z about each one's own middle.
    /// </summary>
    static class DeadHull
    {
        internal const float Long = 2.3f;
        const int Sides = 14, Teeth = Sides * 3;
        const float Side = Tunnel.TwoPi / Sides, Inside = Long * 1.5f;      // how far back from the middle of the first length you can see in
        // How far out each corner of it still stands.
        static readonly float[] corners = { 1f, 0.93f, 1.02f, 0.86f, 0.97f, 1.03f, 0.88f, 1f, 0.84f, 0.99f, 1.03f, 0.89f, 0.98f, 0.85f };
        static readonly float[] decks = { -2.5f, -1.62f, -0.78f, 0.12f, 1f, 1.74f, 2.5f };

        static float H(int a, int b) => Forms.Hash(a, b + 400);

        /// <summary>How far out its plating is at this angle, on a hull this big: the feet stand on it.</summary>
        internal static float Skin(float angle, float girth)
        {
            float k = Mathf.Repeat(angle, Tunnel.TwoPi) / Side;
            int i = Mathf.FloorToInt(k) % Sides, j = (i + 1) % Sides;
            Vector3 p = Forge.Polar(i * Side, corners[i]), q = Forge.Polar((i + 1) * Side, corners[j]), d = Forge.Polar(angle, 1f), e = q - p;
            return girth * (p.x * e.y - p.y * e.x) / (d.x * e.y - d.y * e.x);
        }

        static Vector3 On(float angle, float girth, float under, float z) => Forge.Polar(angle, Skin(angle, girth) - under, z);

        /// <summary>Where the plating of the first length ends, toward you: in teeth, with bites taken out of it.</summary>
        static float Edge(int tooth)
        {
            int t = (tooth % Teeth + Teeth) % Teeth;
            bool bite = t % 14 > 10;
            return bite ? -0.95f - 0.3f * H(t, 1) : -1.5f - 1.15f * H(t, 2) * H(t, 3) - (t % 3 == 1 ? 0.35f : 0f);
        }

        /// <summary>A length's plating, with thickness, some of it gone. The first is torn along its near edge.</summary>
        internal static void Plating(Sculpt s, int length, float girth)
        {
            const float thick = 0.13f, back = Long * 0.49f;
            for (int t = 0; t < Teeth; t++)
            {
                if (H(t / 3, length + 10) > (length < 2 ? 0.9f : 0.78f)) continue;
                float a = t * Side / 3f, b = (t + 1) * Side / 3f, za = length == 0 ? Edge(t) : -back, zb = length == 0 ? Edge(t + 1) : -back;
                Vector3 o = Forge.Polar((a + b) * 0.5f, 1f);
                Vector3 a0 = On(a, girth, 0f, za), b0 = On(b, girth, 0f, zb), a1 = On(a, girth, thick, za), b1 = On(b, girth, thick, zb), a2 = On(a, girth, 0f, back), b2 = On(b, girth, 0f, back), a3 = On(a, girth, thick, back), b3 = On(b, girth, thick, back);
                s.Face(a0, b0, b2, a2, o).Face(a1, b1, b3, a3, -o).Face(a0, b0, b1, a1, Vector3.back).Face(a2, b2, b3, a3, Vector3.forward);
                s.Face(a0, a1, a3, a2, Forge.Polar(a - Mathf.PI * 0.5f, 1f)).Face(b0, b1, b3, b2, Forge.Polar(b + Mathf.PI * 0.5f, 1f));
            }
        }

        /// <summary>What is under the plating of the lengths you can't see into: a drum, closed at both ends.</summary>
        internal static void Drum(Sculpt s, float girth)
        {
            const float end = Long * 0.47f;
            for (int k = 0; k < Sides; k++)
            {
                float a = k * Side, b = a + Side;
                Vector3 a0 = On(a, girth, 0.22f, -end), b0 = On(b, girth, 0.22f, -end), a1 = On(a, girth, 0.22f, end), b1 = On(b, girth, 0.22f, end);
                s.Face(a0, b0, b1, a1, Forge.Polar(a + Side * 0.5f, 1f));
                s.Face(a0, b0, new Vector3(0f, 0f, -end), new Vector3(0f, 0f, -end), Vector3.back).Face(a1, b1, new Vector3(0f, 0f, end), new Vector3(0f, 0f, end), Vector3.forward);
            }
        }

        /// <summary>The burnt lip of the break: tongues of plate bent in, out and back on themselves.</summary>
        internal static void Tongues(Sculpt s, float girth)
        {
            for (int t = 0; t < Teeth; t++)
            {
                if (H(t, 20) < 0.45f) continue;
                float a = (t + 0.1f) * Side / 3f, b = a + Side * (0.2f + 0.14f * H(t, 21)), m = (a + b) * 0.5f, z = Mathf.Max(Edge(t), Edge(t + 1)) + 0.06f;
                float bend = H(t, 22) < 0.7f ? 0.5f + 0.75f * H(t, 23) : -0.22f, run = 0.4f + 0.45f * H(t, 24);
                Vector3 a0 = On(a, girth, 0.03f, z), b0 = On(b, girth, 0.03f, z), a1 = On(a, girth, 0.03f + bend * 0.4f, z - run), b1 = On(b, girth, 0.03f + bend * 0.4f, z - run * 0.9f), tip = On(m + 0.05f, girth, bend, z - run * 1.35f);
                s.Sheet(a0, b0, b1, a1).Sheet(a1, b1, tip, tip);
            }
        }

        /// <summary>Its skeleton: a frame every so often round the inside, the first broken into pieces, and stringers running out past them, bent at the ends.</summary>
        internal static void Bones(Sculpt s, float girth)
        {
            for (int f = 0; f < 5; f++)
            {
                float z = -1.42f + 0.95f * f;
                for (int k = 0; k < Sides * 2; k++)
                {
                    if (f == 0 && H(k / 2, 30) < 0.42f) continue;
                    float a = k * Side * 0.5f, b = a + Side * 0.5f;
                    s.Beam(On(a, girth, 0.26f, z), On(b, girth, 0.26f, z), 0.15f);
                }
            }
            for (int k = 0; k < 22; k++)
            {
                float a = (k + 0.6f * H(k, 31)) * Tunnel.TwoPi / 22f, z = -1.2f - 1f * H(k, 32), bend = 0.3f + 0.7f * H(k, 33);
                Vector3 root = On(a, girth, 0.34f, z), tip = On(a + 0.14f * (H(k, 34) - 0.5f), girth, 0.34f + bend, z - 0.35f - 0.4f * H(k, 35));
                s.Beam(On(a, girth, 0.34f, Inside), root, 0.1f).Rod(root, tip, 0.055f, 5, 0.015f);
            }
        }

        static float Across(int storey) { float y = Mathf.Min(2.05f, Mathf.Max(Mathf.Abs(decks[storey]), Mathf.Abs(decks[storey + 1]))); return Mathf.Sqrt(2.3f * 2.3f - y * y); }
        /// <summary>The walls between the rooms of a storey, from its left side to its right.</summary>
        static float WallAt(int storey, int wall, int rooms) => Across(storey) * (wall == 0 ? -1f : wall == rooms ? 1f : -1f + 2f * (wall + 0.5f * (H(storey, wall + 40) - 0.5f)) / rooms);
        static int RoomsOf(int storey) => storey == 0 || storey == 5 ? 2 : 3 + (storey + 1) % 2;

        /// <summary>Decks, each torn off at its own ragged line and sagging there, and the walls between rooms.</summary>
        internal static void Decks(Sculpt s)
        {
            for (int d = 1; d < 6; d++)
            {
                float y = decks[d], half = Mathf.Sqrt(2.42f * 2.42f - y * y), wide = half / 4f;
                for (int k = 0; k < 8; k++)
                {
                    float x = -half + wide * (k + 0.5f), z = -1.35f + 1.35f * H(k, d + 50) + (k > 4 && d > 3 ? 1.5f : 0f);       // a whole corner of it is gone
                    s.Box(new Vector3(x, y, (z + Inside) * 0.5f), new Vector3(wide * 1.01f, 0.09f, Inside - z));
                    if (H(k, d + 60) < 0.4f) continue;
                    // The torn end of it, bent down or up.
                    float bent = (H(k, d + 70) < 0.7f ? -1f : 1f) * (18f + 40f * H(k, d + 80)), run = 0.25f + 0.3f * H(k, d + 90);
                    Quaternion q = Quaternion.Euler(bent, 0f, 12f * (H(k, d + 95) - 0.5f));
                    s.Box(new Vector3(x, y, z) + q * new Vector3(0f, 0f, -run * 0.5f), new Vector3(wide * (0.5f + 0.45f * H(k, d + 99)), 0.05f, run), q);
                }
            }
            for (int r = 0; r < 6; r++)
                for (int w = 1; w < RoomsOf(r); w++)
                {
                    float z = -0.9f + 1.1f * H(r, w + 100) + (r > 3 && w > 1 ? 1.2f : 0f), low = Mathf.Max(-2.2f, decks[r]), high = Mathf.Min(2.2f, decks[r + 1]);
                    s.Box(new Vector3(WallAt(r, w, RoomsOf(r)), (low + high) * 0.5f, (z + Inside) * 0.5f), new Vector3(0.09f, high - low, Inside - z));
                }
        }

        /// <summary>The back walls of the rooms, near (0), further in (1) and furthest (2), or (3) what is dark in them: doorways and holes.</summary>
        internal static void Backs(Sculpt s, int which)
        {
            for (int r = 0; r < 6; r++)
                for (int w = 0; w < RoomsOf(r); w++)
                {
                    float x0 = WallAt(r, w, RoomsOf(r)), x1 = WallAt(r, w + 1, RoomsOf(r)), low = Mathf.Max(-2.2f, decks[r]), high = Mathf.Min(2.2f, decks[r + 1]), z = 0.25f + 2.9f * H(w * 3 + r, 110);
                    var mid = new Vector3((x0 + x1) * 0.5f, (low + high) * 0.5f, z);
                    int deep = z < 1.1f ? 0 : z < 2.1f ? 1 : 2;
                    if (which == deep) s.Box(mid, new Vector3(x1 - x0, high - low, 0.08f));
                    if (which == 3)
                    {
                        float at = mid.x + (H(w, r + 120) - 0.5f) * (x1 - x0) * 0.4f;
                        if (H(w, r + 130) < 0.65f) s.Box(new Vector3(at, low + 0.34f, z - 0.045f), new Vector3(0.3f, 0.58f, 0.03f));
                        else s.Box(new Vector3(at, mid.y, z - 0.045f), new Vector3((x1 - x0) * 0.55f, 0.2f, 0.03f));
                    }
                }
        }

        /// <summary>What was in the rooms: racks, tanks, a bench on its side; and the pipes that ran through the decks, snapped.</summary>
        internal static void Fittings(Sculpt s)
        {
            for (int r = 0; r < 6; r++)
                for (int w = 0; w < RoomsOf(r); w++)
                {
                    float x0 = WallAt(r, w, RoomsOf(r)), x1 = WallAt(r, w + 1, RoomsOf(r)), low = Mathf.Max(-2.2f, decks[r]) + 0.05f, z = 0.25f + 2.9f * H(w * 3 + r, 110);
                    float x = Mathf.Lerp(x0, x1, 0.22f), pick = H(w * 5, r + 140);
                    if (pick < 0.4f) for (int k = 0; k < 3; k++) s.Box(new Vector3(x, low + 0.12f + 0.2f * k, z - 0.25f), new Vector3(0.34f, 0.05f, 0.4f)).Box(new Vector3(x + 0.03f * k, low + 0.18f + 0.2f * k, z - 0.22f), new Vector3(0.2f, 0.1f, 0.26f));
                    else if (pick < 0.75f) s.Rod(new Vector3(x, low, z - 0.3f), new Vector3(x, low + 0.56f, z - 0.3f), 0.16f, 9);
                    else s.Box(new Vector3(x + 0.1f, low + 0.17f, z - 0.4f), new Vector3(0.5f, 0.1f, 0.3f), Quaternion.Euler(20f, 15f, 34f));
                }
            for (int k = 0; k < 9; k++)
            {
                int d = 1 + k % 5;
                float x = (H(k, 150) - 0.5f) * 3.2f, y = decks[d] - 0.16f, z = -0.9f - 0.9f * H(k, 151), thick = 0.05f + 0.05f * H(k, 152);
                var bend = new Vector3(x + 0.1f, y - 0.05f, z);
                s.Tube(new[] { new Vector3(x, y, Inside), bend, bend + new Vector3(0.3f * (H(k, 153) - 0.5f), -0.2f - 0.25f * H(k, 154), -0.35f) }, new[] { thick, thick, thick * 0.9f }, 7);
            }
        }

        /// <summary>Cables out of the ends of the decks, drifting: down, round, and nowhere.</summary>
        internal static void Cables(Sculpt s)
        {
            for (int k = 0; k < 15; k++)
            {
                int d = 1 + k * 2 % 5;
                var p = new Vector3[7];
                var r = new float[7];
                float x = (H(k, 160) - 0.5f) * 3.4f, long_ = 0.7f + 0.9f * H(k, 161), way = H(k, 162) < 0.5f ? -1f : 1f, turn = 2f + 2.5f * H(k, 163);
                p[0] = new Vector3(x, decks[d] - 0.08f, 0f);
                for (int i = 1; i < 7; i++)
                {
                    float u = i / 6f;
                    Vector3 at = p[0] + new Vector3(way * 0.42f * long_ * Mathf.Sin(u * turn), -long_ * u * u, -1.2f - 0.9f * long_ * Mathf.Sin(u * 1.9f));
                    Vector2 flat = Vector2.ClampMagnitude(at, 2.5f);
                    p[i] = new Vector3(flat.x, flat.y, at.z);
                }
                for (int i = 0; i < 7; i++) r[i] = 0.016f + 0.009f * (k % 3);
                s.Tube(p, r, 5);
            }
        }

        /// <summary>What stuck out of her further back, behind where anything walks: stumps of wing and mast, frames bare at the ends, no two the same.</summary>
        internal static void Stumps(Sculpt s, float girth)
        {
            float[] at = { 0.42f, 1.28f, 2.36f, 3.3f, 4.02f, 5.45f }, far = { 2.3f, 1.3f, 1.7f, 2.4f, 1.4f, 2f };
            for (int k = 0; k < at.Length; k++)
            {
                float a = at[k], root = girth * 0.8f;
                Quaternion q = Forge.Turn(a * Mathf.Rad2Deg);
                Vector3 P(float along, float side, float z) => q * new Vector3(root + along, side, z);
                for (int n = 0; n < 4; n++)
                {
                    // Skin in strips, each torn at its own length.
                    float run = far[k] * (0.45f + 0.55f * H(k * 4 + n, 170));
                    s.Box(P(run * 0.5f, 0.32f - 0.21f * n, -0.6f + 0.42f * n), new Vector3(run, 0.2f, 0.5f), q * Quaternion.Euler(0f, 7f * (H(n, k + 171) - 0.5f), 9f * (H(n, k + 172) - 0.5f)));
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Beam(P(0f, e * 0.55f, -0.5f), P(far[k] * 1.1f, e * 0.16f, -0.3f), 0.12f).Rod(P(far[k] * 1.1f, e * 0.16f, -0.3f), P(far[k] * 1.32f, e * 0.16f + 0.24f, -0.75f), 0.05f, 5, 0.012f);
                    s.Beam(P(far[k] * 0.4f, 0.42f * e, -0.45f), P(far[k] * 0.85f, -0.24f * e, -0.35f), 0.08f);
                }
            }
        }
    }

    /// <summary>
    /// The line THE GRID draws (RSG-T137). A mark where it will start; then the head sets off round the ring at a steady rate, slower than you fly,
    /// and everything behind it is a wall until the coils run out. It always stops short of closing, so there is always somewhere to be.
    /// </summary>
    public sealed class LaserLine : Hazard
    {
        internal const float Warn = 0.95f;
        internal const int Round = 72;
        const float Margin = 0.09f, Each = Tunnel.TwoPi / Round;
        readonly MeshRenderer[] bits = new MeshRenderer[Round], glow = new MeshRenderer[Round], beam = new MeshRenderer[2];
        const int Burns = 6;        // lengths of it to each run of fire
        readonly Transform[] fires = new Transform[Round / Burns];
        MeshRenderer mark, spot;
        System.Func<Vector3> from;
        System.Func<bool> on;
        float start, way, rate, length, age, fading = -1f;
        static Material core;

        public override bool Thrown => true;
        float Drawn => Mathf.Clamp((age - Warn) * rate, 0f, length);
        internal bool Drawing => !Dead && fading < 0f && Drawn < length;
        internal float Share => Drawn / length;
        /// <summary>Where the head is now, in turns kept on from where it started.</summary>
        internal float HeadTurned => start + way * Drawn;
        internal float Head => Tunnel.Wrap(HeadTurned);

        internal static LaserLine Create(Transform parent, System.Func<Vector3> from, float start, float way, float rate, float length, System.Func<bool> on)
        {
            var l = new GameObject("Laser Line").AddComponent<LaserLine>();
            l.transform.SetParent(parent, false);
            l.from = from; l.start = start; l.way = way; l.rate = rate; l.length = Mathf.Min(length, Tunnel.TwoPi - 1.5f); l.on = on;
            for (int k = 0; k < Round; k++)
            {
                float a = start + way * (k + 0.5f) * Each;
                l.bits[k] = Signals.Light(l.transform, "Heart", Signals.Bead);
                l.bits[k].transform.localPosition = Tunnel.Ring(a) + Vector3.back * 0.05f;
                l.bits[k].transform.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f), Vector3.back);
                l.bits[k].transform.localScale = new Vector3(0.5f, 1f, 1.5f);
                Signals.Tint(l.bits[k], Color.Lerp(GridWalker.Red, Color.white, 0.6f) * 1.8f);
                l.glow[k] = Signals.Light(l.transform, "Glow", Signals.Bead);
                l.glow[k].transform.localPosition = Tunnel.Ring(a);
                l.glow[k].transform.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f), Vector3.back);
                l.glow[k].transform.localScale = new Vector3(1.9f, 1f, 1.3f);
                Signals.Tint(l.glow[k], GridWalker.Red * 0.5f);
                l.bits[k].enabled = l.glow[k].enabled = false;
            }
            for (int i = 0; i < l.fires.Length; i++)
            {
                Vector3 p = Tunnel.Ring(start + way * i * Each * Burns), d = Tunnel.Ring(start + way * (i + 1) * Each * Burns) - p;
                Transform t = l.fires[i] = Blaze.Rush(l.transform, GridWalker.Red, false);
                t.localPosition = p;
                t.localRotation = Quaternion.LookRotation(d);
                t.localScale = new Vector3(0.18f, 0.18f, d.magnitude);
                t.gameObject.SetActive(false);
            }
            for (int i = 0; i < 2; i++) l.beam[i] = Signals.Light(l.transform, "Beam", Signals.Ribbon);
            l.spot = Signals.Light(l.transform, "Spot", Look.HaloCard, Vector3.zero, 3.6f);
            l.mark = MeshKit.Child(l.transform, "Mark", MeshKit.Arc(0.93f, 1.07f, -0.2f, 0.4f, 4, 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.3f), new Vector3(0f, 0f, start * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>();
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.9f);
            l.Show();
            return l;
        }

        /// <summary>A length of the line itself, a wall as deep as it is thick, at this angle round a circle this big.</summary>
        internal static MeshRenderer Bit(Transform on, float angle, float radius = 1f)
        {
            if (core == null) core = Look.Glow(Color.Lerp(GridWalker.Red, Color.white, 0.3f), 2.6f);
            float thick = radius > 1f ? 0.16f : 0.03f, deep = radius > 1f ? 0.7f : 0.1f;
            return MeshKit.Child(on, "Line", MeshKit.Box(new Vector3(thick, radius * Each * 1.04f, deep)), core, Forge.Polar(angle, radius), new Vector3(0f, 0f, angle * Mathf.Rad2Deg)).GetComponent<MeshRenderer>();
        }

        /// <summary>The coils are empty: it goes out, and is harmless from then on.</summary>
        internal void Fade() { if (fading < 0f) fading = 0f; }

        /// <summary>How far round from the start, the way it draws, a place is: 0 to a whole turn.</summary>
        float From(float angle) => Mathf.Repeat((angle - start) * way, Tunnel.TwoPi);

        /// <summary>Is a place on the line, or within a margin of either end of it, when so much of it is drawn?</summary>
        bool On(float angle, float drawn, float margin)
        {
            float f = From(angle);
            return f < drawn + margin || f > Tunnel.TwoPi - margin;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            if (!on()) Fade();
            if (fading >= 0f && (fading += dt) > 0.35f) { Remove(); return; }
            PlayerShip ship = game.Player;
            // A roll goes over the middle, and there is no line there.
            Vector2 p = ship.Position;
            if (fading < 0f && age > Warn && ship.Alive && p.magnitude > Tunnel.RingRadius - 1.1f && On(Mathf.Atan2(p.y, p.x), Drawn, Margin)) game.PlayerCrash();
            if (Drawing && age > Warn && Random.value < dt * 26f) Effects.I.Sparks(Tunnel.Ring(Head), Color.Lerp(GridWalker.Red, Color.white, 0.5f), 2);
            Show();
        }

        void Show()
        {
            float drawn = Drawn, bright = fading < 0f ? 1f : 1f - fading / 0.35f;
            bool runs = age > Warn;
            for (int k = 0; k < Round; k++)
            {
                bool lit = runs && (k + 0.5f) * Each < drawn && (fading < 0f || Mathf.Repeat(k * 0.618f, 1f) < bright);
                if (bits[k].enabled != lit) bits[k].enabled = glow[k].enabled = lit;
            }
            for (int i = 0; i < fires.Length; i++)
            {
                bool burns = runs && fading < 0f && (i + 1) * Burns * Each < drawn;
                if (fires[i].gameObject.activeSelf != burns) fires[i].gameObject.SetActive(burns);
            }
            Vector3 a = from(), d = Tunnel.Ring(Head) - a;
            bool cuts = fading < 0f && (Drawing || !runs);
            for (int i = 0; i < 2; i++)
            {
                beam[i].enabled = cuts;
                beam[i].transform.SetPositionAndRotation(a, Quaternion.LookRotation(d, Vector3.back));
                beam[i].transform.localScale = new Vector3(i == 0 ? 1.1f : 0.24f, 1f, d.magnitude * 1.04f);
                Signals.Tint(beam[i], (i == 0 ? GridWalker.Red : Color.Lerp(GridWalker.Red, Color.white, 0.6f) * 2f) * (runs ? 1f : 0.16f * age / Warn));
            }
            spot.enabled = cuts && runs;
            spot.transform.position = Tunnel.Ring(Head) + Vector3.back * 0.3f;
            Signals.Tint(spot, Color.Lerp(GridWalker.Red, Color.white, 0.35f) * (1.2f + 0.3f * Mathf.Sin(age * 47f)));
            mark.enabled = !runs && Mathf.Repeat(age * Mathf.Lerp(4f, 12f, age / Warn), 1f) < 0.55f;
        }

        public override bool Threatens(float angle, float within)
        {
            float left = fading >= 0f ? 0f : age + within - Warn;
            return left > 0f && On(angle, Mathf.Min(length, left * rate), Margin + 0.12f);
        }
        public override bool ShotHits(float a, float prevZ, float z, Vector3 p0, Vector3 p1, int damage, Game game) => false;
        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }
}
