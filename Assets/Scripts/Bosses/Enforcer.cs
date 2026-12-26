using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 66, SCRAP CANYON: a grappling pursuit ship (RSG-T137). Two round barrels of hull side by side, a cable drum on each shoulder and a long
    /// jointed arm under it. It closes the ring a slice at a time: an arm throws two spreader bars out and three red cables hang slack between them,
    /// in your line of fire. Shoot them through while they hang; once the drum has them taut, that slice is shut until it lets go. Its plated
    /// visor lifts off the fire control for each slice it marks. In between it throws the grapples themselves.
    /// </summary>
    public sealed partial class Enforcer : KitBoss
    {
        public static readonly Color Red = new Color(1f, 0.13f, 0.08f);
        static readonly Color Sight = new Color(1f, 0.5f, 0.16f);
        const int Slats = 3, Slots = 6, Coils = 6;
        const float Bone = 5.4f;

        /// <summary>The fire control: bare while the visor is up.</summary>
        sealed class Visor : Lock
        {
            readonly Enforcer ship;
            public Visor(Enforcer ship) { this.ship = ship; }
            public override bool Open(Part p) => ship.lifted > 0.6f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => float.NaN;
        }

        sealed class Side
        {
            public float S;
            public Skeleton.Limb Arm;
            public Transform Drum, Wrist, Claw, Elbow;
            public readonly Skeleton.Hinge[] Fingers = new Skeleton.Hinge[4];
            public Cable Line;
            public Vector3 Target;
            public float Reaching, Wind, Shut = 1f;
            public bool Out;
        }

        readonly Side[] sides = { new Side { S = -1f }, new Side { S = 1f } };
        readonly Skeleton.Hinge[] slats = new Skeleton.Hinge[Slats];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        readonly Transform[] muzzles = new Transform[2], drives = new Transform[4], wraps = new Transform[Coils];
        Transform rig, sight, scan, backlight;
        Material armour, dark, steel, livery;
        SealVolley volley;
        float lifted, liftUntil, lean;
        int fired;

        protected override float Uptime => 0.29f;
        protected override bool HullTurns => false;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        // ---------------------------------------------------------------- the ship

        protected override void Build()
        {
            Body.Radius = 3.6f;
            armour = Smith.Plate(new Color(0.34f, 0.35f, 0.39f), 3f);
            dark = Smith.Plate(new Color(0.12f, 0.12f, 0.15f), 2f);
            steel = Smith.Plate(new Color(0.25f, 0.26f, 0.3f), 1.8f);
            livery = Smith.Plate(new Color(0.42f, 0.07f, 0.06f), 2.6f);
            backlight = Around.Backlight(Hull, new Color(1f, 0.55f, 0.4f), 0.34f, R * 4.4f);
            // Nose on to you and down, so the length of both barrels shows. In the rig +z is the bow, and +x is on your left.
            rig = Smith.Node(Hull, "Rig", P(0f, 0.6f, 1f));
            rig.localRotation = Rest;
            Transform h = Smith.Node(rig, "Hull");
            if (!Smith.Ship(h, "StriderOx", 7, Livery.Grey, 14f, 1f, 0.85f))
            {
                for (int s = -1; s <= 1; s += 2) Smith.Bit(h, "Barrel", Foundry.Lathe("enforcer barrel", 16, new Vector2(-6f, 0f), new Vector2(-6f, 1.3f), new Vector2(-4f, 1.7f), new Vector2(4f, 1.7f), new Vector2(5.2f, 1.4f), new Vector2(5.2f, 0f)), armour, P(s * 1.9f, 0f, 0f));
                Smith.Bit(h, "Keel", Foundry.Hull("enforcer keel", Smith.Rib(-5f, 2f, 2f, 0.5f), Smith.Rib(0f, 2.6f, 2.4f, 0.6f), Smith.Rib(6.3f, 0.9f, 0.8f, 0.2f)), dark);
                Kitbash.Join(h);
            }
            Transform f = Smith.Node(rig, "Fittings");
            for (int s = -1; s <= 1; s += 2)
            {
                // Hoops down each barrel, a red band among them, and a shoulder to carry drum and arm.
                for (int i = 0; i < 5; i++) Smith.Bit(f, "Hoop", Foundry.Lathe("enforcer hoop", 18, new Vector2(-0.2f, 1.5f), new Vector2(-0.16f, 1.86f), new Vector2(0.16f, 1.86f), new Vector2(0.2f, 1.5f)), i == 3 ? livery : dark, P(s * 1.75f, 0.35f, -4.2f + 1.7f * i));
                Smith.Of("SpaceExcalibur_Armor_02", armour).Fill(1.2f, 2f, 4.4f).Mirror(s < 0).Put(f, P(s * 4.1f, 1f, 0.4f));
                Smith.Bit(f, "Shoulder", Foundry.Hull("enforcer shoulder", Smith.Rib(-1.8f, 2f, 1.2f, 0.4f), Smith.Rib(0f, 2.8f, 2f, 0.6f), Smith.Rib(1.8f, 1.8f, 1.4f, 0.4f)), dark, P(s * 4.3f, 0.2f, 2f));
                Smith.Bit(f, "Yoke", MeshKit.Box(P(0.3f, 2.4f, 1.6f)), steel, P(s * 3.05f, 2.2f, 0.7f));
                Smith.Bit(f, "Yoke", MeshKit.Box(P(0.3f, 2.4f, 1.6f)), steel, P(s * 5.75f, 2.2f, 0.7f));
                Smith.Of("CraizanStar_Thruster", steel).Fill(1.6f, 1.6f, 3.4f).Put(f, P(s * 1.9f, 0.2f, -6.6f));
                for (int e = 0; e < 2; e++) drives[(s + 1) + e] = Exhaust.Make(rig, 0.55f, 4.4f, Red, P(s * (1.9f + 2.6f * e), 0.2f + 0.3f * e, e == 0 ? -8.3f : -5f), Quaternion.identity);
            }
            Smith.Of("Bridge_TurretLock", dark).Fill(1.6f, 0.9f, 1.8f).Put(f, P(0f, 1.8f, -2.4f));
            Kitbash.Join(f);
            BuildSight();
            foreach (Side s in sides) BuildSide(s);
            for (int i = 0; i < 2; i++) BuildGun(i);
            Rim.Light(rig, new Color(0.8f, 0.85f, 1f), P(0f, 7f, 3f), 0.8f);
            Guard(new Visor(this), Core);
            BuildSecond();
        }

        static Quaternion Rest => Quaternion.LookRotation(P(0f, -0.62f, -0.78f), P(0f, 0.78f, -0.62f));

        /// <summary>The fire control, in a drum on the spine facing you: a rangefinder of five glasses in one frame, and over it a visor of three curved
        /// plates that slide up one over the other.</summary>
        void BuildSight()
        {
            sight = Smith.Node(rig, "Sight", P(0f, 2.05f, 2.9f));
            sight.localRotation = Quaternion.Euler(-34f, 0f, 0f);
            Transform s = Smith.Node(sight, "Housing");
            Smith.Bit(s, "Pan", Foundry.Hull("enforcer pan", Smith.Rib(-1.6f, 2.6f, 2.2f, 0.6f), Smith.Rib(-0.6f, 4.1f, 3.2f, 0.7f), Smith.Rib(0.1f, 4.1f, 3.2f, 0.7f)), dark);
            for (int e = -1; e <= 1; e += 2)
            {
                Smith.Bit(s, "Cheek", Foundry.Lathe("enforcer cheek", 18, new Vector2(-0.22f, 0f), new Vector2(-0.22f, 1.9f), new Vector2(0f, 2.15f), new Vector2(0.22f, 1.9f), new Vector2(0.22f, 0f)), armour, P(e * 2.05f, 0f, 0f), P(0f, 90f, 0f));
                Smith.Bit(s, "Boss", Foundry.Lathe("enforcer trunnion", 10, new Vector2(-0.4f, 0f), new Vector2(-0.4f, 0.5f), new Vector2(0.4f, 0.5f), new Vector2(0.4f, 0f)), livery, P(e * 2.2f, 0f, 0f), P(0f, 90f, 0f));
            }
            Smith.Bit(s, "Sill", MeshKit.Box(P(3.8f, 0.3f, 1f)), steel, P(0f, -1.35f, 0.7f));
            Smith.Bit(s, "Lintel", MeshKit.Box(P(3.8f, 0.3f, 0.8f)), steel, P(0f, 1.35f, 0.5f));
            Kitbash.Join(s);
            scan = Smith.Node(sight, "Scanner", P(0f, 0f, 0.75f));
            Heart("Fire Control", 100, Sight, 0.3f, -2.2f);
            Ride(Core, scan);
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 0.66f, tall = i == 2 ? 1.7f : i % 2 == 0 ? 0.8f : 1.2f;
                Smith.Bit(scan, "Cell", Foundry.Hull("enforcer cell" + i % 3, Smith.Rib(-0.5f, 0.6f, tall + 0.1f, 0.1f), Smith.Rib(0.1f, 0.64f, tall + 0.24f, 0.12f)), steel, P(x, 0f, 0f));
                Lamp(Core.T, MeshKit.Box(P(0.42f, tall, 0.16f)), P(x, 0f, 0.14f));
            }
            for (int k = 0; k < Slats; k++)
            {
                float low = -58f + 38f * k, r = 1.72f + 0.15f * k;
                Transform t = Smith.Node(sight, "Slat");
                Smith.Bit(t, "Plate", Foundry.Sheet("enforcer slat" + k, 6, 6, (u, v) =>
                {
                    float a = (low + 42f * v) * Mathf.Deg2Rad, x = (u * 2f - 1f) * 1.8f;
                    return P(x, Mathf.Sin(a) * r, Mathf.Cos(a) * (r + 0.14f * (1f - (u * 2f - 1f) * (u * 2f - 1f))));
                }, (u, v) => 0.13f), k == 1 ? livery : armour);
                float mid = (low + 21f) * Mathf.Deg2Rad;
                for (int e = -1; e <= 1; e++) Smith.Bit(t, "Rib", MeshKit.Box(P(0.22f, 0.9f, 0.14f)), dark, P(e * 1.1f, Mathf.Sin(mid) * (r + 0.12f), Mathf.Cos(mid) * (r + 0.2f)), P(-(low + 21f), 0f, 0f));
                Kitbash.Join(t);
                slats[k] = Bones.Bend(t, Vector3.left, 0f, 128f, 2.6f - 0.3f * k, 0.66f);
            }
        }

        void BuildSide(Side a)
        {
            float s = a.S;
            a.Drum = Smith.Node(rig, "Cable Drum", P(s * 4.4f, 2.9f, 0.7f));
            for (int e = -1; e <= 1; e += 2)
                Smith.Bit(a.Drum, "Flange", Foundry.Lathe("enforcer flange", 20, new Vector2(-0.12f, 0f), new Vector2(-0.12f, 1.45f), new Vector2(0f, 1.6f), new Vector2(0.12f, 1.45f), new Vector2(0.12f, 0f)), steel, P(e * 1.05f, 0f, 0f), P(0f, 90f, 0f));
            for (int k = 0; k < 6; k++) { float q = k * Mathf.PI / 3f; for (int e = -1; e <= 1; e += 2) Smith.Bit(a.Drum, "Spoke", MeshKit.Box(P(0.14f, 0.3f, 1.2f)), dark, P(e * 1.2f, Mathf.Sin(q) * 0.75f, Mathf.Cos(q) * 0.75f), P(-q * Mathf.Rad2Deg, 0f, 0f)); }
            // The wound cable: a ridge to each turn.
            for (int i = 0; i < 8; i++) Smith.Bit(a.Drum, "Turn", Foundry.Lathe("enforcer turn", 18, new Vector2(-0.13f, 1.02f), new Vector2(0f, 1.2f), new Vector2(0.13f, 1.02f)), Cable.Skin, P(-0.84f + 0.24f * i, 0f, 0f), P(0f, 90f, 0f));
            Kitbash.Join(a.Drum);

            Transform upper = Smith.Node(rig, "Upper Arm", P(s * 5f, -0.2f, 2.8f)), lower = Smith.Node(upper, "Forearm", P(0f, 0f, Bone)), hand = Smith.Node(lower, "Hand", P(0f, 0f, Bone));
            Smith.Of("Cylinderical_Joint", steel).Fill(1.7f, 1.7f, 1.7f).Put(upper);
            Smith.Bit(upper, "Bone", Foundry.Hull("enforcer upper", Smith.Rib(0.2f, 1.2f, 1.3f, 0.3f), Smith.Rib(1.6f, 1.5f, 1.6f, 0.4f), Smith.Rib(4.4f, 0.9f, 1f, 0.24f), Smith.Rib(5.3f, 0.7f, 0.8f, 0.2f)), armour);
            Smith.Of("StriderOx_Arm", dark).Fill(0.7f, 0.7f, 3.6f).Put(upper, P(0f, -0.95f, 2.4f));
            Smith.Bit(upper, "Ram", Foundry.Rod("enforcer ram", 7, 0.2f, 0.13f, P(0.75f, 0.2f, 0.8f), P(0.7f, 0.1f, 4.8f)), steel);
            a.Elbow = Smith.Node(lower, "Elbow Sheave", P(0f, 1f, 0f));
            Smith.Bit(a.Elbow, "Wheel", Foundry.Lathe("enforcer sheave", 14, new Vector2(-0.24f, 0f), new Vector2(-0.24f, 0.7f), new Vector2(0f, 0.5f), new Vector2(0.24f, 0.7f), new Vector2(0.24f, 0f)), dark, Vector3.zero, P(0f, 90f, 0f));
            Smith.Of("Cylinderical_Joint", steel).Fill(1.3f, 1.3f, 1.3f).Put(lower);
            Smith.Bit(lower, "Bone", Foundry.Hull("enforcer forearm", Smith.Rib(0.2f, 0.9f, 1f, 0.24f), Smith.Rib(1.4f, 1.2f, 1.3f, 0.32f), Smith.Rib(4.6f, 0.7f, 0.8f, 0.2f)), armour);
            Smith.Bit(lower, "Band", MeshKit.Box(P(1.3f, 1.4f, 0.4f)), livery, P(0f, 0f, 1.6f));
            Smith.Bit(lower, "Line", Foundry.Rod("enforcer hose", 6, 0.1f, 0.1f, P(-0.6f, 0.3f, 0.3f), P(-0.85f, 0.1f, 2.4f), P(-0.4f, 0.2f, 4.8f)), dark);
            // The launcher at the wrist: a socket the claw sits in, with a fairlead on it.
            Smith.Bit(hand, "Socket", Foundry.Lathe("enforcer socket", 14, new Vector2(-0.9f, 0f), new Vector2(-0.9f, 0.6f), new Vector2(-0.4f, 0.95f), new Vector2(0.35f, 0.9f), new Vector2(0.35f, 0.6f), new Vector2(-0.1f, 0f)), steel);
            a.Wrist = Smith.Node(hand, "Fairlead", P(0f, 0f, 0.4f));
            a.Claw = Smith.Node(hand, "Claw", P(0f, 0f, 0.3f));
            Claw(a.Claw, steel, dark, a.Fingers, Bones);
            Kitbash.Join(lower, a.Elbow, hand);
            Kitbash.Join(upper, lower);
            a.Arm = Bones.Arm(upper, lower, hand, 1.5f, 0.68f);
            a.Arm.Elbow = P(s * 1f, 0.7f, -0.3f);
            a.Line = new Cable(transform, "Feed", 6, 0.11f);
        }

        /// <summary>A grapple: a finned hub and four hooked fingers. With no joints given it is a dead copy, fingers wide.</summary>
        public static void Claw(Transform on, Material steel, Material dark, Skeleton.Hinge[] fingers, Skeleton bones)
        {
            Transform hub = Smith.Node(on, "Hub");
            Smith.Bit(hub, "Core", Foundry.Lathe("enforcer claw hub", 12, new Vector2(-0.5f, 0f), new Vector2(-0.5f, 0.3f), new Vector2(0f, 0.62f), new Vector2(0.6f, 0.6f), new Vector2(1.1f, 0.24f), new Vector2(1.4f, 0f)), dark);
            Kitbash.Join(hub);
            for (int i = 0; i < 4; i++)
            {
                Transform root = Smith.Node(on, "Knuckle"); root.localRotation = Quaternion.Euler(0f, 0f, 90f * i + 45f);
                Transform t = Smith.Node(root, "Finger", P(0.5f, 0f, 0.35f));
                Smith.Bit(t, "Hook", Foundry.Rod("enforcer hook", 7, 0.24f, 0.07f, P(0f, 0f, 0f), P(0.7f, 0f, 0.5f), P(0.95f, 0f, 1.3f), P(0.6f, 0f, 2.1f), P(0.1f, 0f, 2.4f)), steel);
                Smith.Bit(t, "Knuckle", MeshKit.Box(P(0.5f, 0.42f, 0.5f)), dark, P(0.3f, 0f, 0.2f));
                Kitbash.Join(t);
                if (fingers != null) fingers[i] = bones.Bend(t, Vector3.up, -20f, 45f, 3f, 0.6f);
                else t.localRotation = Quaternion.Euler(0f, 34f, 0f);
            }
        }

        void BuildGun(int i)
        {
            Transform seat = Smith.Node(rig, "Gun Seat", P((i * 2 - 1) * 2.6f, -1.5f, 3.6f));
            Smith.Of("Bridge_TurretHexagonal", dark).Fill(1.2f, 0.5f, 1.2f).Put(seat);
            Transform mount = Smith.Node(seat, "Mount"), tube = Smith.Node(mount, "Barrels", P(0f, 0f, 0.2f));
            Smith.Of("CraizanStar_TurretBase", armour).Fill(1.1f, 0.9f, 1.1f).Put(mount);
            Smith.Of("Bridge_TurretGun", steel).Fill(0.6f, 0.6f, 2.4f).Put(tube, P(0f, 0f, 1.1f));
            Kitbash.Join(tube);
            muzzles[i] = Smith.Node(tube, "Muzzle", P(0f, 0f, 2.4f));
            guns[i] = Bones.Gun(mount, tube, 60f, 60f, 60f, 200f);
        }

        // ---------------------------------------------------------------- the fight

        /// <summary>The arm on that side of the ring: the rig's left is your right.</summary>
        Side For(float angle) => sides[Mathf.Cos(angle) > 0f ? 0 : 1];

        /// <summary>Where the cables of that arm run out from.</summary>
        public Vector3 Fairlead(int side) => sides[side].Wrist.position;

        protected override IEnumerator Round()
        {
            yield return Seal();
            yield return Wait(0.5f);
            int throws = Halved ? 3 : 2;
            for (int i = 0; i < throws; i++) yield return Throw(Halved && i > 0);
            yield return Wait(0.3f);
            yield return AimedBurst(Shoot, Halved ? 5 : 3, 0.2f, 15.5f);
            yield return Wait(0.8f);
        }

        /// <summary>Slice after slice, side by side, starting with yours. Two of the six are always left.</summary>
        IEnumerator Seal()
        {
            int n = Halved ? 4 : 3;
            float warn = Halved ? 1.95f : 2.25f, every = Halved ? 1.35f : 1.6f, slot = Tunnel.TwoPi / Slots, way = Random.value < 0.5f ? 1f : -1f, from = G.Player.Angle + way * 0.15f;
            volley = new SealVolley();
            for (int i = 0; i < n; i++)
            {
                float at = Tunnel.Wrap(from + way * slot * i);
                Side a = For(at);
                liftUntil = FightTime + 1.2f;
                a.Target = Tunnel.Ring(at); a.Reaching = FightTime + 0.9f; a.Shut = 0f;
                AudioHub.I.Play(Sfx.Flick, 0.7f, 0.6f);
                yield return Wait(0.22f);
                a.Arm.Kick(rig.InverseTransformDirection(Tunnel.Ring(at).normalized) * 14f);
                Effects.I.Muzzle(a.Wrist.position, Red, 1.3f);
                SealedSlice s = SealedSlice.Create(G.HazardRoot, this, a == sides[0] ? 0 : 1, volley, at, warn);
                volley.Slices.Add(s);
                G.AddHazard(s);
                yield return Wait(every - 0.22f);
            }
            yield return Wait(warn - every + 0.95f);
            foreach (SealedSlice s in volley.Slices) if (s != null) s.LetGo();
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.7f);
            yield return Wait(0.35f);
        }

        /// <summary>A line cut before it was taut: the arm is thrown back, the drum runs away, and the visor stays up while it looks for the end.</summary>
        public void Snapped(int side)
        {
            sides[side].Arm.Kick(Random.insideUnitSphere * 12f);
            sides[side].Wind = -26f;
            liftUntil = Mathf.Max(liftUntil, FightTime + 0.9f);
            Bones.Jolt(0.8f);
        }

        /// <summary>One grapple thrown down your lane and hauled back, or one from each arm.</summary>
        IEnumerator Throw(bool both)
        {
            const float warn = 1.05f;
            float at = G.Player.Angle;
            Loose(at, warn);
            if (both)
            {
                // The other arm takes a lane on its own side.
                float other = Tunnel.Wrap(Mathf.PI - at);
                if (Mathf.Abs(Tunnel.Delta(at, other)) < 0.8f) other = Tunnel.Wrap(at + Mathf.PI);
                Loose(other, warn);
            }
            yield return Wait(warn + 0.95f);
        }

        void Loose(float at, float warn)
        {
            Side a = For(at);
            if (a.Out) a = sides[0] == a ? sides[1] : sides[0];
            a.Out = true; a.Target = Tunnel.Ring(at); a.Reaching = FightTime + warn + 0.7f; a.Shut = 0f;
            G.AddHazard(ThrownGrapple.Create(G.HazardRoot, this, a == sides[0] ? 0 : 1, at, warn, steel, dark));
        }

        /// <summary>The claw has left its socket, or it is home again.</summary>
        public void Carry(int side, bool home)
        {
            Side a = sides[side];
            if (a.Claw.gameObject.activeSelf != home) { a.Claw.gameObject.SetActive(home); a.Arm.Kick(rig.InverseTransformDirection((a.Wrist.position - a.Target).normalized) * (home ? 7f : 12f)); }
            if (home) { a.Out = false; a.Shut = 1f; }
        }

        Vector3 Shoot()
        {
            int s = fired++ % 2;
            guns[s].Fire(0.35f);
            Effects.I.Muzzle(muzzles[s].position, Sight, 0.9f);
            return muzzles[s].position;
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.3f); }

        protected override void OnHalved()
        {
            Vfx.I.Fireball(rig.TransformPoint(P(2.4f, 1.4f, -3f)), 1.8f, Sight);
            Bones.Jolt(1.5f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (State == St.Dying) return;
            lifted = Mathf.MoveTowards(lifted, State == St.Fight && FightTime < liftUntil ? 1f : 0f, dt * 4f);
            CoreOpen = lifted > 0.6f;
            for (int k = 0; k < Slats; k++) slats[k].Aim = lifted * (122f - 38f * k);
            scan.localRotation = Quaternion.Euler(0f, 9f * lifted * Mathf.Sin(FightTime * 2.3f), 0f);

            if (Form == 2) return;

            // It hunts from side to side, banks into it, and leans after whichever arm is out.
            float pull = 0f;
            foreach (Side a in sides) if (FightTime < a.Reaching) pull += Mathf.Clamp(a.Target.x / 8f, -1f, 1f);
            lean = Mathf.Lerp(lean, pull, 1f - Mathf.Exp(-dt * 3.4f));
            float drift = 1.1f * Mathf.Sin(FightTime * 0.55f), rate = Mathf.Cos(FightTime * 0.55f);
            rig.localPosition = P(drift + 0.7f * lean, 0.6f + 0.35f * Mathf.Sin(FightTime * 0.83f), 1f);
            rig.localRotation = Quaternion.Euler(0f, 0f, -7f * rate - 11f * lean) * Rest;

            for (int i = 0; i < 2; i++)
            {
                Side a = sides[i];
                Vector3 rest = P(a.S * 6.6f, -3.6f + 0.4f * Mathf.Sin(FightTime * 1.3f + i * 2f), 6.8f), want = rest;
                if (FightTime < a.Reaching)
                {
                    Vector3 root = rig.TransformPoint(P(a.S * 5f, -0.2f, 2.8f));
                    want = rig.InverseTransformPoint(root + (a.Target - root).normalized * (Bone * 1.88f));
                }
                a.Arm.Reach = want;
                foreach (Skeleton.Hinge f in a.Fingers) f.Aim = a.Shut > 0.5f ? -8f : 36f;
                // The drum pays out while the arm is out and winds in otherwise; the cable goes over the elbow to the wrist.
                float spin = FightTime < a.Reaching ? -9f : volley != null && volley.Holding ? 5f : 1.2f;
                a.Wind = Mathf.Lerp(a.Wind, spin, 1f - Mathf.Exp(-dt * 3f));
                a.Drum.Rotate(a.Wind * Mathf.Rad2Deg * dt, 0f, 0f, Space.Self);
                a.Elbow.Rotate(a.Wind * 1.6f * Mathf.Rad2Deg * dt, 0f, 0f, Space.Self);
                float slack = FightTime < a.Reaching ? 0.1f : 0.5f;
                a.Line.Begin(a.Drum.position + rig.up * 1.15f);
                a.Line.Sag(a.Elbow.position + a.Elbow.parent.up * 0.5f, Vector3.down * slack, 3);
                a.Line.Sag(a.Wrist.position, Vector3.down * slack * 0.6f, 3);
                a.Line.End();
            }
            for (int i = 0; i < 2; i++) if (PlayerReady) guns[i].Track(G.Player.Position);
            for (int i = 0; i < drives.Length; i++) drives[i].localScale = P(1f, 1f, 0.8f + 0.12f * Mathf.Sin(FightTime * 23f + i));
        }

        /// <summary>The drums run away with it. Its own cables come in round the hull, the arms are dragged flat against it, and they go on winding.</summary>
        protected override IEnumerator Die()
        {
            if (volley != null) foreach (SealedSlice s in volley.Slices) if (s != null) s.Remove();
            foreach (MeshRenderer m in Core.T.GetComponentsInChildren<MeshRenderer>()) m.enabled = false;
            foreach (Side a in sides) { a.Claw.gameObject.SetActive(true); a.Line.Hide(); }
            Vfx.I.Fireball(sight.position, 2.4f, Sight);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.2f);
            Juice.I.Shake(0.5f); Juice.I.HitStop(0.07f);
            // Six turns round both barrels, each a closed loop, thrown wide.
            for (int i = 0; i < Coils; i++)
            {
                wraps[i] = Smith.Node(rig, "Wrap", P(0f, 0.3f, -4.4f + 1.75f * i));
                wraps[i].localRotation = Quaternion.Euler(i % 2 == 0 ? 11f : -9f, i % 3 == 0 ? 8f : -10f, 0f);
                for (int k = 0; k < 2; k++) Smith.Bit(wraps[i], "Turn", Foundry.Lathe("enforcer wrap", 26, new Vector2(-0.13f, 1f), new Vector2(0f, 1.035f), new Vector2(0.13f, 1f), new Vector2(0f, 0.97f), new Vector2(-0.13f, 1f)), Cable.Skin, P(0f, 0f, 0.32f * k));
            }
            Vector3 from = rig.position, stand = rig.localScale;
            Quaternion turn = rig.rotation;
            const float wind = 2.7f;
            int caught = 0;
            for (float t = 0f; t < wind; t += Time.deltaTime)
            {
                float u = t / wind, crush = Mathf.Clamp01((t - 1.3f) / 1.4f), dt = Time.deltaTime;
                for (int i = 0; i < Coils; i++)
                {
                    // One after the other: in fast, bite, and then a little more at every turn of the drums.
                    float k = Tunnel.EaseInOut(Mathf.Clamp01((t - 0.17f * i) / 0.55f)), bite = 0.86f - 0.2f * crush;
                    wraps[i].localScale = P(Mathf.Lerp(11f, 5.6f * bite, k), Mathf.Lerp(9f, 3.1f * bite, k), 1f);
                    if (k >= 1f && caught <= i) { caught = i + 1; Bones.Jolt(1.2f); Juice.I.Shake(0.25f); AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f + 0.05f * i); Effects.I.Sparks(wraps[i].position, Red, 8); }
                }
                foreach (Side a in sides)
                {
                    a.Drum.Rotate((14f + 30f * u) * Mathf.Rad2Deg * dt, 0f, 0f, Space.Self);
                    a.Arm.Reach = Vector3.Lerp(P(a.S * 6.6f, -3.6f, 6.8f), P(a.S * 2.2f, 1.2f, -3.4f), Tunnel.EaseInOut(Mathf.Clamp01(t / 1.4f)));
                }
                float judder = crush * 0.12f;
                rig.position = from + P(Random.Range(-judder, judder), -1.4f * u * u + Random.Range(-judder, judder), 3f * u * u);
                rig.rotation = Quaternion.Euler(0f, 0f, 24f * u * u) * turn;
                rig.localScale = Vector3.Scale(stand, P(1f - 0.2f * crush, 1f - 0.12f * crush, 1f));
                if (crush > 0f && Random.value < dt * 9f) { Vector3 at = rig.TransformPoint(P(Random.Range(-3f, 3f), 0.8f, Random.Range(-4f, 4f))); Vfx.I.Fireball(at, 1.1f, Sight); Effects.I.Sparks(at, Red, 5); }
                yield return null;
            }
            for (int i = 0; i < 4; i++) Vfx.I.Fireball(rig.TransformPoint(P((i % 2 * 2 - 1) * 1.8f, 0f, -4f + 2.6f * i)), 4.6f, i % 2 == 0 ? Sight : Red);
            Vfx.I.Fireball(rig.position, 7.5f, Sight);
            Effects.I.Debris(rig.position, new Color(0.4f, 0.4f, 0.45f), 26, 5f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(1f); Juice.I.Flash(new Color(1f, 0.6f, 0.45f), 0.5f); Juice.I.HitStop(0.1f);
            backlight.gameObject.SetActive(false);
            Hull.gameObject.SetActive(false);
            PutAway();
        }
    }

    /// <summary>A red cable through any points: a row of round lengths, end to end. Lay it anew every frame, in the world.</summary>
    public sealed class Cable
    {
        public static Material Skin => Skins.Of(Surface.Plate, new Color(0.62f, 0.05f, 0.04f), 0.5f, 0.3f);
        readonly Transform[] parts;
        readonly float r;
        Vector3 last;
        int n;

        public Cable(Transform on, string name, int lengths, float r)
        {
            this.r = r;
            parts = new Transform[lengths];
            for (int i = 0; i < lengths; i++) { parts[i] = MeshKit.Child(on, name, Foundry.Rod("red cable", 7, 1f, 1f, Vector3.zero, Vector3.forward), Skin, Vector3.zero, Vector3.zero).transform; parts[i].gameObject.SetActive(false); }
        }

        public void Begin(Vector3 at) { last = at; n = 0; }
        /// <summary>Take it up again somewhere else.</summary>
        public void From(Vector3 at) => last = at;

        public void To(Vector3 at)
        {
            if (n >= parts.Length) return;
            Vector3 d = at - last;
            Transform t = parts[n++];
            t.gameObject.SetActive(d.sqrMagnitude > 0.0001f);
            if (d.sqrMagnitude > 0.0001f) t.SetPositionAndRotation(last, Quaternion.LookRotation(d));
            t.localScale = new Vector3(r, r, d.magnitude + r * 0.5f);
            last = at;
        }

        /// <summary>On to a point in so many lengths, hanging out by that much in the middle.</summary>
        public void Sag(Vector3 at, Vector3 by, int lengths)
        {
            Vector3 from = last;
            for (int i = 1; i <= lengths; i++) { float u = i / (float)lengths; To(Vector3.Lerp(from, at, u) + by * (4f * u * (1f - u))); }
        }

        public void End() { for (int i = n; i < parts.Length; i++) parts[i].gameObject.SetActive(false); }
        public void Hide() { n = 0; End(); }
    }

    /// <summary>The slices of one closing of the ring, so each knows which way out is left.</summary>
    public sealed class SealVolley
    {
        public readonly List<SealedSlice> Slices = new List<SealedSlice>();
        public bool Holding { get { foreach (SealedSlice s in Slices) if (s != null && !s.Dead) return true; return false; } }

        bool Shut(float a, bool now)
        {
            foreach (SealedSlice s in Slices) if (s != null && !s.Dead && s.Bars(a, now)) return true;
            return false;
        }

        /// <summary>The nearest angle no slice has, by a way that is not shut already.</summary>
        public float Out(float from)
        {
            if (!Shut(from, false)) return float.NaN;
            bool left = true, right = true;
            for (int i = 1; i <= 63; i++)
            {
                float d = i * 0.05f;
                if (left) { left = !Shut(from + d, true); if (left && !Shut(from + d, false)) return Tunnel.Wrap(from + d + 0.05f); }
                if (right) { right = !Shut(from - d, true); if (right && !Shut(from - d, false)) return Tunnel.Wrap(from - d - 0.05f); }
            }
            return float.NaN;
        }
    }

    /// <summary>
    /// One slice of the ring being shut. Two spreader bars come out and stand off the ring with three cables hanging slack between them; shots
    /// through the slice hit the cables, and enough of them cut it. When the drum has the slack in, the whole thing snaps down across the ring, solid,
    /// until it is let go.
    /// </summary>
    public sealed class SealedSlice : Standing
    {
        const float Half = 0.4f, Wing = 0.15f, Off = 6.5f, Fly = 0.45f, Snap = 0.22f;
        const int Lines = 3, Lengths = 7;
        static readonly float[] Radii = { 6.95f, 8.35f, 9.75f };
        Enforcer ship;
        SealVolley volley;
        int side, hp = 11;
        float angle, cut = -1f;
        MeshRenderer mark;
        readonly Transform[] bars = new Transform[2];
        readonly Cable[] lines = new Cable[Lines], feeds = new Cable[2];
        SoftLine heat;
        readonly Vector3[] along = new Vector3[Lengths + 1];

        protected override float LiveFrom => WarnTime - 0.06f;

        public static SealedSlice Create(Transform parent, Enforcer ship, int side, SealVolley volley, float angle, float warn)
        {
            SealedSlice s = New<SealedSlice>(parent, "Sealed Slice", warn, 60f, true);
            s.ship = ship; s.side = side; s.volley = volley; s.angle = angle;
            s.mark = Mark(s.transform, angle, Half + 0.05f);
            Material steel = Smith.Plate(new Color(0.24f, 0.25f, 0.29f), 1.4f), dark = Smith.Plate(new Color(0.12f, 0.12f, 0.14f), 1.4f);
            for (int i = 0; i < 2; i++)
            {
                // Along its own x, outward; the middle of it at the origin.
                Transform b = s.bars[i] = Smith.Node(s.transform, "Spreader");
                Smith.Bit(b, "Bar", Foundry.Hull("seal spreader", Smith.Rib(-1.9f, 0.3f, 0.36f, 0.08f), Smith.Rib(-1.4f, 0.46f, 0.56f, 0.12f), Smith.Rib(1.4f, 0.46f, 0.56f, 0.12f), Smith.Rib(1.9f, 0.3f, 0.36f, 0.08f)), steel, Vector3.zero, new Vector3(0f, 90f, 0f));
                for (int k = 0; k < Lines; k++) Smith.Bit(b, "Clamp", MeshKit.Box(new Vector3(0.4f, 0.62f, 0.62f)), dark, new Vector3(-1.4f + 1.4f * k, 0f, 0f));
                Smith.Bit(b, "Jet", Foundry.Lathe("seal jet", 10, new Vector2(-0.5f, 0.2f), new Vector2(-0.5f, 0.42f), new Vector2(0.3f, 0.3f), new Vector2(0.3f, 0f)), dark, new Vector3(0.7f, 0f, 0.5f), new Vector3(0f, 180f, 0f));
                Kitbash.Join(b);
                s.feeds[i] = new Cable(s.transform, "Feed", 4, 0.1f);
            }
            for (int k = 0; k < Lines; k++) s.lines[k] = new Cable(s.transform, "Cable", Lengths, 0.15f);
            s.heat = new SoftLine(s.transform, "Heat", Enforcer.Red, Lengths + 1, false);
            s.Draw(0f);
            return s;
        }

        /// <summary>The drum lets it off: it is no longer in the way.</summary>
        public void LetGo()
        {
            if (cut >= 0f || Dead) return;
            if (Age < WarnTime) { Remove(); return; }
            Hold = Age - WarnTime;
        }

        /// <summary>Is this angle in it? now: only if it is already as good as shut.</summary>
        public bool Bars(float a, bool now) => cut < 0f && Age < LiveTo && (!now || Age > WarnTime - 0.3f) && Mathf.Abs(Tunnel.Delta(angle, a)) < Half + Wing + HullHalf / Tunnel.RingRadius + 0.03f;

        protected override bool Covers(Vector2 p, float hull, float at) => cut < 0f && p.magnitude > 0.5f && Mathf.Abs(Tunnel.Delta(angle, Mathf.Atan2(p.y, p.x))) < Half + Wing + hull;

        public override float LaneAt(float from) => volley.Out(from);

        /// <summary>How far off the ring it stands.</summary>
        float Depth(float age) => age >= WarnTime ? 0f : Off * (1f - Mathf.Pow(Mathf.Clamp01((age - WarnTime + Snap) / Snap), 2f));

        public override bool ShotHits(float a, float prevZ, float z, Vector3 p0, Vector3 p1, int damage, Game game)
        {
            float at = Depth(Age);
            if (cut >= 0f || Age < Fly || Age > WarnTime - Snap || prevZ > at + 0.5f || z < at || Mathf.Abs(Tunnel.Delta(angle, a)) > Half + 0.08f) return false;
            Vector3 where = Tunnel.Ring(a) * 0.94f + new Vector3(0f, 0f, at);
            hp -= damage;
            Effects.I.Sparks(where, Enforcer.Red, 3);
            AudioHub.I.Play(Sfx.Hit, 0.35f, 1.6f);
            if (hp > 0) return true;
            cut = Age;
            Hold = 0f;
            Effects.I.Sparks(where, Color.white, 14);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 1.7f);
            Juice.I.Shake(0.2f);
            game.AddScore(250, where);
            ship.Snapped(side);
            return true;
        }

        public override void Tick(float dt, Game game)
        {
            base.Tick(dt, game);
            if (cut >= 0f && Age > cut + 0.55f && !Dead) Remove();
        }

        protected override void Draw(float dt)
        {
            if (ship == null) { Remove(); return; }
            bool whole = cut < 0f;
            mark.enabled = whole && Age < WarnTime;
            Vector3 home = ship.Fairlead(side);
            // Out in half a second; the slack comes in by pulls; and at the end it is all over the ring at once.
            float fly = Tunnel.EaseOut(Mathf.Clamp01(Age / Fly)), wound = Mathf.InverseLerp(Fly, WarnTime, Age), pulls = wound * 5f;
            float tight = Mathf.Clamp01((Mathf.Floor(pulls) + Tunnel.EaseInOut(Mathf.Clamp01(Mathf.Repeat(pulls, 1f) * 2f))) / 5f);
            float back = whole ? Left01 : Mathf.Clamp01((Age - cut) / 0.55f), z = whole ? Depth(Age) : Off;
            back *= back;
            for (int i = 0; i < 2; i++)
            {
                float e = i * 2f - 1f, a = angle + e * Half;
                Vector3 stand = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Radii[1] + new Vector3(0f, 0f, z);
                Vector3 at = Vector3.Lerp(Vector3.Lerp(home, stand, fly), home, back);
                if (!whole) at += new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (2f * Mathf.Sin(back * Mathf.PI));
                bars[i].SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + e * 90f * (1f - fly) + (whole ? 0f : e * 260f * back)));
                bars[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, back);
                Vector3 inner = bars[i].TransformPoint(new Vector3(-1.9f, 0f, 0f));
                feeds[i].Begin(home);
                feeds[i].Sag(inner, Vector3.down * (0.9f * (1f - tight)), 4);
                feeds[i].End();
            }
            Vector3 inward = -new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            for (int k = 0; k < Lines; k++)
            {
                Vector3 p = bars[0].TransformPoint(new Vector3(-1.4f + 1.4f * k, 0f, 0f)), q = bars[1].TransformPoint(new Vector3(-1.4f + 1.4f * k, 0f, 0f));
                if (!whole)
                {
                    // Two ends whipping away from each other.
                    float u = Mathf.Lerp(0.46f, 0.08f, back);
                    Vector3 whip = inward * (1.6f * Mathf.Sin((Age - cut) * 16f + k)) + new Vector3(0f, 0f, 2.5f * back);
                    lines[k].Begin(p); lines[k].Sag(Vector3.Lerp(p, q, u) + whip, inward * 0.6f, 3);
                    // The other half goes on in the lengths that are left, with a break between them.
                    lines[k].From(q); lines[k].Sag(Vector3.Lerp(q, p, u) - whip, inward * 0.6f, 3);
                    lines[k].End();
                    continue;
                }
                float slack = 1f - tight, sway = Mathf.Sin(Age * 7f + k * 1.3f) * 0.35f * slack;
                Vector3 sag = (inward * (1.5f + 0.5f * k) + Vector3.down * 0.5f + new Vector3(0f, 0f, 1.4f + sway)) * (slack * fly);
                if (Live) sag = inward * (0.05f * Mathf.Sin(Age * 70f + k) * Mathf.Exp(-(Age - WarnTime) * 5f));
                lines[k].Begin(p); lines[k].Sag(q, sag, Lengths); lines[k].End();
                if (k != 1) continue;
                for (int i = 0; i <= Lengths; i++) { float u = i / (float)Lengths; along[i] = Vector3.Lerp(p, q, u) + sag * (4f * u * (1f - u)); }
            }
            heat.Lay(along, Lengths + 1, Live ? 2.4f : 1.5f, 0f, false, whole && Left01 <= 0f ? Live ? 1.6f : 0.25f + 0.7f * tight : 0f);
        }

        protected override void OnStrike()
        {
            if (cut >= 0f) return;
            for (int e = -1; e <= 1; e += 2) Effects.I.Sparks(Tunnel.Ring(angle + e * Half), Enforcer.Red, 8);
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.7f);
            Juice.I.Shake(0.25f);
        }

        protected override void OnDestroy() { heat?.Drop(); base.OnDestroy(); }
    }

    /// <summary>One of the grapples, thrown through the ring at a marked angle and hauled back up the same line.</summary>
    public sealed class ThrownGrapple : Standing
    {
        const float Half = 0.09f, Wing = 0.13f, Out = 0.36f, Haul = 0.3f;
        Enforcer ship;
        int side;
        float angle;
        bool gone, back;
        MeshRenderer mark;
        Transform claw;
        Cable line;

        protected override float LiveFrom => WarnTime - 0.08f;

        public static ThrownGrapple Create(Transform parent, Enforcer ship, int side, float angle, float warn, Material steel, Material dark)
        {
            ThrownGrapple g = New<ThrownGrapple>(parent, "Thrown Grapple", warn, 0.62f, true);
            g.ship = ship; g.side = side; g.angle = Tunnel.Wrap(angle);
            g.mark = Mark(g.transform, g.angle, Half + Wing);
            g.claw = Smith.Node(g.transform, "Grapple");
            Enforcer.Claw(g.claw, steel, dark, null, null);
            g.line = new Cable(g.transform, "Line", 6, 0.13f);
            g.claw.gameObject.SetActive(false);
            g.Draw(0f);
            return g;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.5f && Mathf.Abs(Tunnel.Delta(angle, Mathf.Atan2(p.y, p.x))) < Half + Wing + hull;

        public override float LaneAt(float from)
        {
            float off = Tunnel.Delta(angle, from), need = Half + Wing + 0.16f;
            return Age > LiveTo || Mathf.Abs(off) > need ? float.NaN : Tunnel.Wrap(angle + (off >= 0f ? 1f : -1f) * (need + 0.1f));
        }

        protected override void Draw(float dt)
        {
            mark.enabled = Age < WarnTime;
            bool flying = Age > WarnTime - Out && Left01 < 1f;
            if (ship == null) { Remove(); return; }
            if (flying != gone) { if (flying) ship.Carry(side, false); gone = flying; claw.gameObject.SetActive(flying); }
            if (!flying) { line.Hide(); return; }
            Vector3 home = ship.Fairlead(side), ring = Tunnel.Ring(angle), far = ring * 1.2f + new Vector3(0f, 0f, -5f), at;
            float t = Age - WarnTime;
            // Through the ring just as the warning runs out, on past you, and back up into the socket.
            if (t < 0f) { float u = 1f + t / Out; at = Vector3.Lerp(home, ring, u * u); }
            else if (t < Hold - Haul) at = Vector3.Lerp(ring, far, Tunnel.EaseOut(Mathf.Clamp01(t / 0.16f)));
            else if (Age < LiveTo) { float u = (t - Hold + Haul) / Haul; at = Vector3.Lerp(far, ring, u * u); }
            else at = Vector3.Lerp(ring, home, Left01);
            Vector3 way = far - home;
            claw.SetPositionAndRotation(at, Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, 200f * Age));
            line.Begin(home); line.Sag(at - way.normalized * 0.4f, Vector3.down * (t < 0f ? 0.5f : 0.05f), 6); line.End();
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.WallPass, 0.8f, 1.1f); Juice.I.Shake(0.18f); }

        protected override void OnDestroy()
        {
            if (!back && ship != null) { back = true; ship.Carry(side, true); }
            base.OnDestroy();
        }
    }
}
