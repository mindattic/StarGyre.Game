using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 49, THE CANOPY: a dead cruiser with an armoured parasite wound round her from bow to stern (RSG-T133). Its body is one long run
    /// of plated rings, always tightening; ten jointed limbs hold her hull. To strike it lets go with some of them, sets their barbs over your
    /// places on the ring and drives them straight through. A barb still held back, or fresh in, can be shot off; left alone it hardens and is
    /// there for good. While limbs are out the coils over the torn hull part, and her reactor can be hit from anywhere no bar stands before you.
    /// </summary>
    public sealed class Strangler : KitBoss
    {
        static readonly Color Acid = new Color(0.86f, 1f, 0.36f), Reactor = new Color(0.45f, 0.95f, 1f);
        const int Rings = 78, Limbs = 10, Slots = 9, Neck = 7, Jaws = 5;
        const float Upper = 7f, Lower = 7.4f, Blade = 8.8f, Pitch = 3.3f, Turns = 4.7f, Ready = 9.5f, Driven = 6.2f;
        const float Warned = 2.2f;

        /// <summary>The reactor: bare while the coils are parted, and only from where no bar stands between.</summary>
        sealed class Between : Lock
        {
            readonly Strangler it;
            public Between(Strangler it) { this.it = it; }
            public override bool Open(Part p) => it.parted > 0.6f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll)
            {
                if (!Open(p)) return float.NaN;
                float a = it.G.Player.Angle;
                for (int i = 0; i < 24; i++) for (int s = -1; s <= 1; s += 2) if (it.Clear(a + s * i * 0.06f) >= Shade + 0.05f) return Tunnel.Wrap(a + s * i * 0.06f);
                return float.NaN;
            }
        }
        const float Shade = 0.3f;       // how close beside a bar the reactor is hidden by it

        sealed class Leg
        {
            public float Home;                          // the way on the ring it is nearest to
            public Vector3 Root, Hold, Elbow;
            public Skeleton.Limb Bone;
            public Transform Barb;
            public readonly Transform[] Sleeves = new Transform[3];
            public Barb Bar;
            public float Out = 0.3f, Grown = 1f;       // how far the barb is run out of its sheath; how much of a cut one has grown back
        }

        readonly Leg[] legs = new Leg[Limbs];
        readonly Transform[] rings = new Transform[Rings];
        readonly Skeleton.Hinge[] jaws = new Skeleton.Hinge[Jaws];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        readonly Transform[] muzzles = new Transform[2], fans = new Transform[2];
        readonly Skeleton.Beat clench = new Skeleton.Beat(0.45f, 0.16f, 0.4f, 1.1f), spit = new Skeleton.Beat(0.55f, 0.14f, 0.5f, 0.7f);
        Skeleton.Float keel;
        Skeleton.Chain neck;
        Transform ship, axis, reactor, mouth, halo, backlight, neckRoot;
        MeshRenderer plasma;
        Material shell, plate, flesh, horn, hull, frame;
        Quaternion lie;
        float parted, partTo, creep, slack, heat = 0.6f;
        int shotFrom;

        protected override float Uptime => 0.64f;
        protected override bool HullTurns => false;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        // ---------------------------------------------------------------- the wreck and what has her

        protected override void Build()
        {
            Body.Radius = 4f;
            shell = Skins.Of(Surface.Hide, new Color(0.2f, 0.17f, 0.2f), 2.2f, 0.08f);
            plate = Skins.Of(Surface.Hide, new Color(0.33f, 0.3f, 0.22f), 1.6f, 0.1f);
            flesh = Skins.Of(Surface.Hide, new Color(0.44f, 0.5f, 0.2f), 1.8f, 0.3f);
            horn = Skins.Of(Surface.Hide, new Color(0.62f, 0.6f, 0.44f), 1.2f, 0.16f);
            hull = Smith.Plate(new Color(0.3f, 0.33f, 0.37f), 3f);
            frame = Smith.Plate(new Color(0.16f, 0.17f, 0.19f), 2f);
            backlight = Around.Backlight(Hull, new Color(0.5f, 0.75f, 0.6f), 0.36f, R * 4.4f);
            ship = Smith.Node(Hull, "Wreck", P(0f, 0f, 1f));
            // She lies across the way, bow to the left and a little toward you, her deck to the camera. In axis: +z her bow, +y her deck.
            lie = Quaternion.LookRotation(P(-0.93f, 0.3f, -0.2f), P(-0.1f, 0.32f, -1f));
            axis = Smith.Node(ship, "Axis");
            axis.localRotation = lie;
            BuildWreck();
            BuildReactor();
            BuildBody();
            BuildHead();
            for (int i = 0; i < Limbs; i++) BuildLeg(i);
            for (int i = 0; i < 2; i++) BuildGun(i);
            keel = Bones.Hang(ship, 0.4f, 0.6f);
            keel.Breath = 0.2f; keel.Roll = 1f;
            Guard(new Between(this), Core);
        }

        void BuildWreck()
        {
            Transform h = Smith.Node(axis, "Cruiser");
            if (!Smith.Ship(h, "VoidWhale", 5, Livery.Grey, 23f, 0f, 0.95f))
            {
                Smith.Bit(h, "Hull", Foundry.Hull("strangled hull", Smith.Rib(-11f, 3f, 3f, 0.9f), Smith.Rib(-9f, 5.4f, 4.4f, 1.3f), Smith.Rib(3f, 5f, 4.2f, 1.2f), Smith.Rib(7f, 4f, 3.4f, 1f), Smith.Rib(11f, 2.4f, 2f, 0.6f)), hull);
                Smith.Of("CraizanStar_Bridge", hull).Fill(2.4f, 1.6f, 3f).Put(h, P(0f, 2.5f, -7f));
                Kitbash.Join(h);
            }
            // Amidships she has been torn open: bent frames standing out of the hole, plates curled back off its edge.
            Transform k = Smith.Node(axis, "Torn");
            Smith.Bit(k, "Hole", Foundry.Lathe("strangled hole", 14, new Vector2(1.5f, 0f), new Vector2(1.45f, 1.5f), new Vector2(0.6f, 2f), new Vector2(-0.3f, 2.25f), new Vector2(-0.45f, 2.1f), new Vector2(0.4f, 1.7f), new Vector2(1.1f, 1.2f), new Vector2(1.2f, 0f)), frame, P(0f, 1.75f, 0f), P(90f, 0f, 0f));
            for (int i = 0; i < 7; i++)
            {
                float z = -2.4f + 0.8f * i, s = i % 2 * 2 - 1, up = 0.5f + 0.35f * (i * 5 % 3);
                Smith.Bit(k, "Frame", Foundry.Rod("strangled frame" + i, 6, 0.2f, 0.11f, P(s * 2.7f, 0.4f, z), P(s * 2.6f, 1.7f, z), P(s * 2.1f, 2.1f + up, z + 0.2f * s), P(s * 1.6f, 2.3f + up, z + 0.35f)), i % 3 == 0 ? hull : frame);
            }
            for (int i = 0; i < 10; i++)
            {
                float a = i * Tunnel.TwoPi / 10f + 0.2f;
                Transform c = Smith.Node(k, "Curl", P(Mathf.Cos(a) * 2.1f, 1.85f, Mathf.Sin(a) * 2.3f));
                c.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                Smith.Bit(c, "Plate", Foundry.Sheet("strangled curl" + i % 3, 4, 4, (u, v) => P(0.9f * u, 0.8f * u * u * (1f + 0.3f * (i % 3)), (v - 0.5f) * (1.3f - 0.8f * u)), (u, v) => 0.07f), hull);
            }
            // The hold's ribs along her flanks, where the coils have crushed the plating in.
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++) Smith.Of("SpaceExcalibur_Armor_02", i % 2 == 0 ? hull : frame).Fill(0.6f, 2f, 2.6f).Mirror(s < 0).Put(k, P(s * 3f, 0.2f, -7.4f + i * 4.6f + (i > 1 ? 1.4f : 0f)), P(7f * s, i * 5f, s * 8f));
            Kitbash.Join(k);
            for (int s = 0; s < 2; s++)
            {
                fans[s] = Smith.Node(axis, "Lamp");
                Lastlight.Glow(fans[s], P(0f, 3f, s == 0 ? 7.6f : -8.2f), new Color(1f, 0.3f, 0.2f), 4f, 0.8f);         // her distress lamps, still turning over
            }
            Rim.Light(ship, new Color(0.75f, 0.95f, 1f), P(-6f, 9f, -5f), 0.8f);
            Rim.Light(ship, new Color(1f, 0.55f, 0.3f), P(8f, -8f, -3f), 0.7f);
        }

        /// <summary>Her reactor in the bottom of the hole: a glass column of plasma between two collars, with its coolant lines.</summary>
        void BuildReactor()
        {
            reactor = Smith.Node(axis, "Reactor", P(0f, 1.8f, 0f));
            Transform b = Smith.Node(reactor, "Works");
            for (int s = -1; s <= 1; s += 2)
            {
                Smith.Bit(b, "Collar", Foundry.Lathe("strangled collar", 16, new Vector2(-0.35f, 0f), new Vector2(-0.35f, 0.8f), new Vector2(-0.1f, 1.02f), new Vector2(0.2f, 1.02f), new Vector2(0.35f, 0.7f), new Vector2(0.35f, 0f)), frame, P(0f, 0f, s * 1.35f), P(0f, s > 0 ? 180f : 0f, 0f));
                for (int e = 0; e < 5; e++) { float a = (e * 72f + 18f) * Mathf.Deg2Rad; Smith.Bit(b, "Clamp", MeshKit.Box(P(0.24f, 0.24f, 0.5f)), hull, P(Mathf.Cos(a) * 0.98f, Mathf.Sin(a) * 0.98f, s * 1.3f), P(0f, 0f, e * 72f + 18f)); }
                Smith.Bit(b, "Coolant", Foundry.Rod("strangled coolant" + s, 7, 0.16f, 0.16f, P(s * 0.9f, 0.1f, 1.3f), P(s * 1.5f, 0.3f, 0.7f), P(s * 1.5f, 0.1f, -0.6f), P(s * 1f, -0.3f, -1.5f)), Smith.Plate(new Color(0.4f, 0.24f, 0.13f), 1.4f));
            }
            for (int e = 0; e < 4; e++) { float a = (e * 90f + 45f) * Mathf.Deg2Rad; Smith.Bit(b, "Stay", Foundry.Rod("strangled stay" + e, 5, 0.07f, 0.07f, P(Mathf.Cos(a) * 0.95f, Mathf.Sin(a) * 0.95f, -1.3f), P(Mathf.Cos(a) * 0.95f, Mathf.Sin(a) * 0.95f, 1.3f)), hull); }
            Kitbash.Join(b);
            plasma = Smith.Bit(reactor, "Plasma", Foundry.Lathe("strangled plasma", 16, new Vector2(-1.2f, 0.5f), new Vector2(-0.6f, 0.66f), new Vector2(0f, 0.56f), new Vector2(0.6f, 0.68f), new Vector2(1.2f, 0.5f)), Skins.Of(Surface.Molten, new Color(0.2f, 0.5f, 0.55f), 1.6f, 0.5f, Reactor * 1.5f)).GetComponent<MeshRenderer>();
            Heart("Reactor", 100, Reactor, 0.3f, -3.4f);
            Ride(Core, reactor);
            for (int i = 0; i < 5; i++) Lamp(Core.T, Foundry.Lathe("strangled hot ring", 16, new Vector2(-0.09f, 0.7f), new Vector2(0f, 0.8f), new Vector2(0.09f, 0.7f)), P(0f, 0f, -0.9f + 0.45f * i));
            halo = MeshKit.Child(Hull, "Reactor Light", Look.HaloCard, Look.Halo(Reactor, 0.8f), Vector3.zero, Vector3.zero, 1f).transform;
        }

        /// <summary>One ring of the body: a barrel of dark hide, a ridged plate over its back lapping the next, side scutes, and a hooked spine.</summary>
        Transform RingOf(int kind)
        {
            Transform t = Smith.Node(ship, "Ring" + kind);
            Smith.Bit(t, "Barrel", Foundry.Hull("strangler barrel", Smith.Rib(-0.75f, 1.5f, 1.2f, 0.4f), Smith.Rib(0f, 1.85f, 1.5f, 0.5f), Smith.Rib(0.75f, 1.5f, 1.2f, 0.4f)), shell);
            Smith.Bit(t, "Back", Foundry.Sheet("strangler back", 6, 5, (u, v) => { float w = u * 2f - 1f; return P(w * Mathf.Lerp(1.02f, 0.74f, v), 0.98f - 0.52f * w * w + 0.16f * (1f - v), Mathf.Lerp(-1.05f, 0.75f, v) + 0.24f * w * w); }, (u, v) => 0.11f), plate);
            Smith.Bit(t, "Ridge", Foundry.Rod("strangler ridge", 5, 0.17f, 0.08f, P(0f, 1.02f, 0.7f), P(0f, 1.2f, -0.2f), P(0f, 1.18f, -1f)), shell);
            for (int s = -1; s <= 1; s += 2)
            {
                Smith.Bit(t, "Scute", Foundry.Hull("strangler scute", Smith.Rib(-0.7f, 0.3f, 0.5f, 0.1f), Smith.Rib(0f, 0.44f, 0.9f, 0.14f), Smith.Rib(0.6f, 0.2f, 0.4f, 0.08f)), plate, P(s * 0.96f, 0.05f, 0f), P(0f, s * -8f, 0f));
                if (kind == 1) Smith.Bit(t, "Hook", Foundry.Rod("strangler hook" + s, 5, 0.17f, 0f, P(s * 0.95f, 0.45f, 0f), P(s * 1.45f, 0.75f, -0.3f), P(s * 1.6f, 0.65f, -1.05f)), horn);
            }
            if (kind == 2) Smith.Bit(t, "Spine", Foundry.Rod("strangler spine", 5, 0.2f, 0f, P(0f, 1.05f, 0.2f), P(0f, 1.6f, -0.2f), P(0f, 1.75f, -1f)), horn);
            // Living flesh in the joint, seen when it bends or tightens.
            Smith.Bit(t, "Joint", Foundry.Lathe("strangler joint", 12, new Vector2(0.6f, 0.68f), new Vector2(0.95f, 0.72f), new Vector2(1.2f, 0.6f)), flesh);
            Kitbash.Join(t);
            return t;
        }

        void BuildBody()
        {
            Transform[] kinds = { RingOf(0), RingOf(1), RingOf(2) };
            for (int i = 0; i < Rings; i++) { rings[i] = Instantiate(kinds[i % 4 == 0 ? 2 : i % 2], ship, false); rings[i].name = "Coil"; }
            foreach (Transform k in kinds) Destroy(k.gameObject);
        }

        /// <summary>Where the body lies this far along it, 0 at her bow and 1 at its tail, in the wreck's own frame.</summary>
        Vector3 Coil(float u, out Vector3 outward)
        {
            float turn = Turns * u, z = (Turns * 0.5f - turn) * Pitch, a = turn * Tunnel.TwoPi + creep - Turns * Mathf.PI + Mathf.PI * 1.5f;
            // Where it crosses the hole it slides off to either side.
            z += parted * 1.55f * (float)System.Math.Tanh(z / 1.1f) * Mathf.Exp(-Mathf.Abs(z) / 7f);
            float squeeze = 0.07f * Mathf.Sin(FightTime * 1.5f - u * 26f) + 0.16f * clench.Mix(0f, -0.6f, 1f) * (1f - parted);
            float r = 3.75f + 0.25f * Mathf.Cos(z * 0.5f) - 0.7f * squeeze - 1.3f * Mathf.InverseLerp(0.86f, 1f, u) + slack * (1.6f + Mathf.Sin(u * 40f));
            outward = P(Mathf.Cos(a), Mathf.Sin(a), 0f);
            return P(outward.x * r, outward.y * r * 0.76f, z);        // she is broader than she is deep
        }

        void BuildHead()
        {
            neckRoot = Smith.Node(ship, "Neck");
            var links = new Transform[Neck];
            Transform on = neckRoot;
            for (int i = 0; i < Neck; i++)
            {
                links[i] = Smith.Node(on, "Link", i == 0 ? Vector3.zero : P(0f, 0f, 1.3f));
                float s = 1f - 0.045f * i;
                Smith.Bit(links[i], "Barrel", Foundry.Hull("strangler barrel", Smith.Rib(-0.75f, 1.5f, 1.2f, 0.4f), Smith.Rib(0f, 1.85f, 1.5f, 0.5f), Smith.Rib(0.75f, 1.5f, 1.2f, 0.4f)), shell).localScale = Vector3.one * s;
                Smith.Bit(links[i], "Back", Foundry.Hull("strangler neck back", Smith.Rib(-1f, 1.7f, 0.5f, 0.2f, 0.1f), Smith.Rib(0.3f, 1.4f, 0.5f, 0.2f), Smith.Rib(0.9f, 0.7f, 0.3f, 0.1f)), plate, P(0f, 0.82f * s, 0f)).localScale = Vector3.one * s;
                for (int e = -1; e <= 1; e += 2) Smith.Bit(links[i], "Barb", Foundry.Rod("strangler neck barb" + e, 5, 0.18f, 0f, P(e * 0.85f, 0.3f, 0f), P(e * 1.5f, 0.6f, -0.35f), P(e * 1.7f, 0.5f, -1.1f)), horn).localScale = Vector3.one * s;
                on = links[i];
            }
            // The head: a long armoured wedge, blind, that splits at the front into five barbed jaws round a throat.
            Transform head = Smith.Node(links[Neck - 1], "Head", P(0f, 0f, 0.7f));
            Smith.Bit(head, "Skull", Foundry.Hull("strangler skull", Smith.Rib(-0.4f, 1.3f, 1.1f, 0.35f), Smith.Rib(0.6f, 2.3f, 1.7f, 0.6f), Smith.Rib(1.7f, 2f, 1.6f, 0.5f), Smith.Rib(2.2f, 1.5f, 1.4f, 0.4f)), shell);
            Smith.Bit(head, "Crest", Foundry.Hull("strangler crest", Smith.Rib(-1.9f, 0.3f, 0.3f, 0.08f, 0.5f), Smith.Rib(-0.2f, 1.5f, 0.6f, 0.2f, 0.15f), Smith.Rib(1.8f, 1.2f, 0.4f, 0.14f, -0.1f), Smith.Rib(2.5f, 0.3f, 0.2f, 0.06f, -0.25f)), plate, P(0f, 0.95f, 0f));
            for (int e = -1; e <= 1; e += 2) Smith.Bit(head, "Cheek", Foundry.Rod("strangler cheek" + e, 6, 0.32f, 0f, P(e * 0.95f, 0.1f, 1.3f), P(e * 1.6f, 0.3f, 0.5f), P(e * 1.9f, 0.5f, -1.2f)), horn);
            Smith.Bit(head, "Throat", Foundry.Lathe("strangler throat", 14, new Vector2(2.25f, 0.72f), new Vector2(1.8f, 0.55f), new Vector2(1.4f, 0f)), Look.Glow(Acid, 1.1f));
            Transform[] parts = new Transform[Jaws + 1];
            for (int i = 0; i < Jaws; i++)
            {
                Transform hub = parts[i] = Smith.Node(head, "Jaw Root", P(0f, 0f, 2f)); hub.localRotation = Quaternion.Euler(0f, 0f, 90f + i * 72f);
                Transform j = Smith.Node(hub, "Jaw", P(0.72f, 0f, 0f));
                Smith.Bit(j, "Bone", Foundry.Hull("strangler jaw", Smith.Rib(-0.2f, 0.4f, 0.8f, 0.12f), Smith.Rib(0.7f, 0.4f, 0.95f, 0.12f), Smith.Rib(1.8f, 0.3f, 0.5f, 0.08f, 0f), Smith.Rib(2.6f, 0.08f, 0.08f, 0.02f)), plate, Vector3.zero, P(0f, -14f, 0f));
                for (int e = 0; e < 3; e++) Smith.Bit(j, "Tooth", Foundry.Rod("strangler tooth", 5, 0.1f, 0f, P(0f, 0f, 0f), P(-0.3f, 0f, 0.05f), P(-0.55f, 0f, -0.15f)), horn, P(-0.2f - 0.12f * e, 0f, 0.5f + 0.6f * e));
                Kitbash.Join(j);
                jaws[i] = Bones.Bend(j, Vector3.up, -12f, 62f, 2.4f, 0.65f);
            }
            mouth = parts[Jaws] = Smith.Node(head, "Mouth", P(0f, 0f, 2.6f));
            Kitbash.Join(head, parts);
            for (int i = 0; i < Neck; i++) { if (i + 1 < Neck) Kitbash.Join(links[i], links[i + 1]); else Kitbash.Join(links[i], head); }
            neck = Bones.String(links, 2f, 0.85f, 0.05f);
            neck.Swim = P(3f, 5f, 0f); neck.Beats = 0.22f; neck.Waves = 0.6f;
        }

        /// <summary>A limb: two plated bones, and a barb in three sleeves that run out of one another.</summary>
        void BuildLeg(int i)
        {
            var g = legs[i] = new Leg { Home = (i + 0.5f) * Tunnel.TwoPi / Limbs };
            Vector3 to = P(Mathf.Cos(g.Home), Mathf.Sin(g.Home), 0f), bow = lie * Vector3.forward, across = lie * Vector3.right;
            float along = Vector3.Dot(to, bow), side = Vector3.Dot(to, across) >= 0f ? 1f : -1f;
            g.Root = bow * (along * 8.2f) + across * (side * 2.7f) + lie * P(0f, 1f, 0f);
            g.Hold = bow * (along * 8.2f + (along >= 0f ? -2.6f : 2.6f)) + across * (side * 3.6f) + lie * P(0f, 2.2f, 0f);
            g.Elbow = to + P(0f, 0f, -0.35f);
            Transform upper = Smith.Node(ship, "Limb", g.Root), lower = Smith.Node(upper, "Shin", P(0f, 0f, Upper)), hand = Smith.Node(lower, "Wrist", P(0f, 0f, Lower));
            Smith.Bit(upper, "Hip", Foundry.Lathe("strangler hip", 10, new Vector2(-0.8f, 0f), new Vector2(-0.6f, 0.75f), new Vector2(0.2f, 0.9f), new Vector2(0.9f, 0.5f)), shell);
            Smith.Bit(upper, "Bone", Foundry.Hull("strangler thigh", Smith.Rib(0f, 0.6f, 0.7f, 0.2f), Smith.Rib(1.6f, 0.95f, 1.25f, 0.3f), Smith.Rib(4.6f, 0.65f, 0.8f, 0.2f), Smith.Rib(Upper, 0.5f, 0.55f, 0.15f)), shell);
            Smith.Bit(upper, "Plate", Foundry.Hull("strangler thigh plate", Smith.Rib(0.6f, 0.5f, 0.2f, 0.08f, 0.5f), Smith.Rib(1.9f, 1.05f, 0.4f, 0.14f, 0.62f), Smith.Rib(4.4f, 0.7f, 0.3f, 0.1f, 0.42f), Smith.Rib(5.8f, 0.2f, 0.14f, 0.04f, 0.4f)), plate);
            for (int e = 0; e < 3; e++) Smith.Bit(upper, "Spur", Foundry.Rod("strangler spur", 5, 0.14f, 0f, P(0f, 0f, 0f), P(0f, 0.5f, -0.2f), P(0f, 0.75f, -0.8f)), horn, P(0f, 0.7f - 0.08f * e, 2f + 1.3f * e));
            Smith.Bit(lower, "Knee", Foundry.Lathe("strangler knee", 10, new Vector2(-0.55f, 0f), new Vector2(-0.4f, 0.5f), new Vector2(0.2f, 0.56f), new Vector2(0.6f, 0.36f)), plate);
            Smith.Bit(lower, "Sinew", Foundry.Rod("strangler sinew", 6, 0.2f, 0.12f, P(0f, -0.3f, 0.2f), P(0f, -0.55f, 1.6f), P(0f, -0.3f, 3.6f)), flesh);
            Smith.Bit(lower, "Bone", Foundry.Hull("strangler shin", Smith.Rib(0f, 0.45f, 0.5f, 0.14f), Smith.Rib(1.2f, 0.75f, 1f, 0.24f), Smith.Rib(4.6f, 0.6f, 0.7f, 0.2f), Smith.Rib(Lower, 0.7f, 0.7f, 0.2f)), shell);
            Smith.Bit(lower, "Plate", Foundry.Hull("strangler shin plate", Smith.Rib(0.2f, 0.3f, 0.2f, 0.06f, 0.4f), Smith.Rib(1.5f, 0.8f, 0.36f, 0.12f, 0.5f), Smith.Rib(6.4f, 0.4f, 0.2f, 0.08f, 0.36f)), plate);
            Smith.Bit(hand, "Sheath", Foundry.Lathe("strangler sheath", 10, new Vector2(-0.5f, 0.3f), new Vector2(-0.1f, 0.62f), new Vector2(0.9f, 0.55f), new Vector2(1f, 0.42f)), plate);
            g.Barb = Smith.Node(hand, "Barb");
            float[] wide = { 0.44f, 0.38f, 0.32f };
            for (int s = 0; s < 3; s++)
            {
                Transform t = g.Sleeves[s] = Smith.Node(g.Barb, "Sleeve");
                float w = wide[s];
                if (s < 2) Smith.Bit(t, "Bone", Foundry.Lathe("strangler sleeve" + s, 9, new Vector2(-0.2f, w * 0.8f), new Vector2(0.1f, w), new Vector2(2.1f, w * 0.9f), new Vector2(2.35f, w * 1.12f), new Vector2(2.6f, w * 0.8f)), horn);
                else Smith.Bit(t, "Point", Foundry.Lathe("strangler point", 9, new Vector2(-0.2f, w * 0.8f), new Vector2(0.3f, w), new Vector2(1.5f, w * 0.8f), new Vector2(2.8f, 0f)), horn);
                for (int e = 0; e < 3; e++) Smith.Bit(t, "Catch", Foundry.Rod("strangler catch" + s, 5, 0.12f, 0f, P(w * 0.7f, 0f, 0.3f), P(w * 1.1f, 0f, 0f), P(w * 1.35f, 0f, -0.6f)), horn, P(0f, 0f, 1.4f), P(0f, 0f, e * 120f + s * 60f));
                Kitbash.Join(t);
            }
            Kitbash.Join(hand, g.Barb);
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            g.Bone = Bones.Arm(upper, lower, hand, 1.9f, 0.82f);
            g.Bone.Elbow = g.Elbow;
            g.Bone.Reach = g.Hold;
        }

        /// <summary>One of the cruiser's own guns: it fires when the coils crush the works under it.</summary>
        void BuildGun(int i)
        {
            Transform seat = Smith.Node(axis, "Gun Seat", P(i == 0 ? 1.1f : -1.1f, 1.5f, i == 0 ? 6.4f : -6.2f));
            Smith.Of("Bridge_TurretHexagonal", frame).Fill(1.5f, 0.5f, 1.5f).Put(seat);
            Transform swivel = Smith.Node(seat, "Swivel", P(0f, 0.6f, 0f));
            swivel.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Transform mount = Smith.Node(swivel, "Mount"), barrel = Smith.Node(mount, "Barrel");
            Smith.Of("CraizanStar_TurretBase", hull).Fill(1.2f, 1f, 1.2f).Put(mount, P(0f, 0f, -0.1f), P(90f, 0f, 0f));
            Smith.Of("Bridge_TurretGun", hull).Fill(0.9f, 0.7f, 2.4f).Put(barrel, P(0f, 0f, 0.9f));
            Kitbash.Join(barrel);
            muzzles[i] = Smith.Node(barrel, "Muzzle", P(0f, 0f, 2.2f));
            guns[i] = Bones.Gun(mount, barrel, 75f, 60f, 60f, 130f);
        }

        // ---------------------------------------------------------------- the fight

        /// <summary>How far the nearest bar through the ring is from here, in radians.</summary>
        float Clear(float angle)
        {
            float least = 9f;
            foreach (Leg g in legs) if (g.Bar != null && g.Bar.Through) least = Mathf.Min(least, Mathf.Abs(Tunnel.Delta(g.Bar.Angle, angle)));
            return least;
        }

        int Hardened { get { int n = 0; foreach (Leg g in legs) if (g.Bar != null && g.Bar.Hard) n++; return n; } }

        protected override IEnumerator Round()
        {
            Warn();
            partTo = 1f;
            Drive(Halved ? 3 : 2, Warned - (Halved ? 0.3f : 0f));
            yield return Wait(Warned + 0.6f);
            // The coils go on tightening with fewer limbs to hold them, and her guns go off.
            clench.Go();
            yield return Wait(0.45f);
            Groan();
            yield return AimedBurst(Muzzle, Halved ? 5 : 3, 0.22f, 14f);
            yield return Wait(1.6f);
            // What was not shot off by now is there for good, as long as there is room left to fly in.
            int most = Halved ? 3 : 2;
            foreach (Leg g in legs)
            {
                if (g.Bar == null || g.Bar.Hard) continue;
                if (g.Bar.Through && Hardened < most) g.Bar.Harden(); else g.Bar.Withdraw();
            }
            yield return Wait(0.5f);
            partTo = 0f;
            clench.Go();
            yield return Wait(0.7f);
            Groan();
            spit.Go();
            yield return Wait(0.62f);
            if (Halved) Seek(Tunnel.AngleOf(mouth.position), Acid, 10f, 1.6f, 3);
            yield return AimedBurst(Throat, Halved ? 4 : 3, 0.16f, 13.5f);
            yield return Wait(1.3f);
        }

        /// <summary>Set barbs over the ring: the first over you, none beside another, and never closer than leaves room between.</summary>
        void Drive(int count, float warn)
        {
            var taken = new List<float>();
            foreach (Leg g in legs) if (g.Bar != null) taken.Add(g.Bar.Angle);
            float near = Mathf.Round(G.Player.Angle / (Tunnel.TwoPi / Slots)) * (Tunnel.TwoPi / Slots);
            for (int n = 0; n < count; n++)
            {
                float best = float.NaN, score = float.MinValue;
                for (int k = 0; k < Slots; k++)
                {
                    float a = near + k * Tunnel.TwoPi / Slots, s = Random.value - (n == 0 ? Mathf.Abs(Tunnel.Delta(a, G.Player.Angle)) * 3f : 0f);
                    bool room = true;
                    foreach (float t in taken) if (Mathf.Abs(Tunnel.Delta(t, a)) < 1.3f) room = false;
                    if (room && s > score) { score = s; best = a; }
                }
                if (float.IsNaN(best)) return;
                Leg with = null;
                foreach (Leg g in legs)
                    if (g.Bar == null && g.Grown >= 1f && (with == null || Mathf.Abs(Tunnel.Delta(g.Home, best)) < Mathf.Abs(Tunnel.Delta(with.Home, best)))) with = g;
                if (with == null || Mathf.Abs(Tunnel.Delta(with.Home, best)) > 0.75f) return;
                taken.Add(best);
                Leg cut = with;
                with.Bar = Barb.Create(G.HazardRoot, best, warn + 0.22f * n, Ready - 3.3f, () => Cut(cut));
                G.AddHazard(with.Bar);
            }
        }

        /// <summary>A barb is shot off: it goes spinning, and the limb draws back to grow another.</summary>
        void Cut(Leg g)
        {
            Vector3 at = g.Barb.position + g.Barb.forward * 2f;
            Vfx.I.Fireball(at, 1.3f, Acid);
            Effects.I.Debris(at, new Color(0.62f, 0.6f, 0.44f), 10, 1.4f);
            AudioHub.I.Play(Sfx.Boom, 0.7f, 1.1f);
            G.AddScore(150, at);
            g.Bone.Kick(P(0f, 0f, 14f));
            g.Bar = null;
            g.Grown = 0f; g.Out = 0f;
        }

        void Groan()
        {
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.4f);
            Juice.I.Shake(0.2f);
            keel.Kick(P(0f, 0f, 1.5f), P(9f, 0f, 14f));
            for (int i = 0; i < 3; i++) Effects.I.Sparks(axis.TransformPoint(P(Random.Range(-2f, 2f), 2.8f, Random.Range(-7f, 7f))), Reactor, 4);
        }

        Vector3 Muzzle()
        {
            int i = shotFrom++ % 2;
            guns[i].Fire(0.4f);
            Effects.I.Muzzle(muzzles[i].position, Reactor, 0.9f);
            return muzzles[i].position;
        }

        Vector3 Throat() { Effects.I.Muzzle(mouth.position, Acid, 1.1f); return mouth.position; }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.7f); }

        /// <summary>Half gone: the reactor runs away, venting, and the thing is afraid of it; it strikes with more limbs at once.</summary>
        protected override void OnHalved()
        {
            for (int i = 0; i < 3; i++) Vfx.I.Fireball(axis.TransformPoint(P(0f, 3f, -3f + 3f * i)), 1.5f, Reactor);
            Bones.Jolt(1.5f);
        }

        protected override void Pose(float dt)
        {
            clench.Tick(dt); spit.Tick(dt);
            Around.Fade(backlight, CurrentZ - Z);
            bool dying = State == St.Dying;
            if (!dying)
            {
                parted = Mathf.MoveTowards(parted, partTo, dt * 1.3f);
                CoreOpen = parted > 0.6f;
                creep = 0.3f * Mathf.Sin(FightTime * 0.31f);
                keel.Lean = P(0f, PlayerReady ? -3f * Mathf.Cos(G.Player.Angle) : 0f, clench.Mix(0f, -1.5f, 3f));
                heat = Mathf.Lerp(heat, 0.55f + 0.45f * parted + (Halved ? 0.3f : 0f), 1f - Mathf.Exp(-dt * 4f)) * (Halved ? 1f + 0.05f * Mathf.Sin(FightTime * 23f) : 1f);
                Look.Fade(plasma, new Color(0.2f, 0.5f, 0.55f), Reactor * (1.6f * heat), 0.999f);
                halo.localScale = Vector3.one * R * (0.35f + 0.65f * heat * (0.4f + 0.6f * parted));
            }
            halo.position = reactor.position + Vector3.back * 0.6f;
            plasma.transform.localRotation = Quaternion.Euler(0f, 0f, FightTime * 90f);
            for (int s = 0; s < 2; s++) fans[s].gameObject.SetActive(!dying && Mathf.Repeat(FightTime * 0.7f + s * 0.5f, 1f) < 0.3f);

            // The body, ring by ring along its coil.
            Vector3 up;
            for (int i = 0; i < Rings; i++)
            {
                float u = (i + 0.5f) / Rings;
                Vector3 at = Coil(u, out up), next = Coil(u - 0.006f, out _);
                Vector3 fall = slack <= 0f ? Vector3.zero : P(0f, -1f, 0.3f) * (slack * slack * (3f + 5f * Mathf.Repeat(i * 0.618f, 1f)));
                rings[i].localPosition = lie * at + fall;
                rings[i].localRotation = lie * Quaternion.LookRotation(next - at, up);
                float thin = 1f - 0.72f * Mathf.InverseLerp(0.8f, 1f, u), swell = 1f + 0.06f * Mathf.Sin(FightTime * 1.5f - u * 26f);
                rings[i].localScale = P(thin * swell, thin * swell, 1f);
            }
            Vector3 head = Coil(0f, out up), way = head - Coil(0.012f, out _);
            neckRoot.localPosition = lie * head;
            neckRoot.localRotation = Quaternion.Slerp(lie * Quaternion.LookRotation(way, up), Quaternion.LookRotation(P(-0.35f, 0.1f, -1f), Vector3.up), 0.6f);
            if (!dying && PlayerReady) neck.Reach(Vector3.Lerp(G.Player.Position, neckRoot.position + P(-1f, 5f, -4f), spit.Mix(0.45f, 1f, 0f)), 0.55f);
            for (int i = 0; i < Jaws; i++) jaws[i].Aim = dying ? 50f : 7f + 4f * Mathf.Sin(FightTime * 1.3f + i) + spit.Mix(0f, 12f, 44f);

            for (int i = 0; i < 2; i++) if (PlayerReady) guns[i].Track(G.Player.Position);
            foreach (Leg g in legs) PoseLeg(g, dt, dying);
        }

        void PoseLeg(Leg g, float dt, bool dying)
        {
            if (g.Bar != null && g.Bar.Gone) g.Bar = null;
            Barb b = g.Bar;
            g.Grown = Mathf.MoveTowards(g.Grown, 1f, dt / 4.5f);
            float out_ = 0.3f;
            Quaternion point = g.Bone.Grip.rotation;
            if (b != null && !dying)
            {
                // Over its place, straight down the lane; drawn back a little; then in, sleeve out of sleeve.
                Vector3 lane = Tunnel.Point(b.Angle, 0f), wrist = lane + P(0f, 0f, Mathf.Lerp(Ready, Driven, b.In) + 0.8f * b.Pull);
                g.Bone.Reach = ship.InverseTransformPoint(wrist);
                out_ = Mathf.Lerp(0.3f, 1f, b.In);
                point = Quaternion.Slerp(point, Quaternion.LookRotation(Vector3.back, lane), b.Set);
                // The wrist hangs on a spring; the point does not miss.
                g.Barb.position = Vector3.Lerp(g.Bone.Grip.position, wrist, b.Set * b.In);
            }
            else
            {
                g.Bone.Reach = g.Hold + lie * P(0f, 0f, 0.35f * Mathf.Sin(FightTime * 0.8f + g.Home * 3f)) + g.Elbow * (1.2f * clench.Mix(0f, 0.5f, -0.3f));
                g.Barb.localPosition = Vector3.zero;
            }
            g.Barb.rotation = point;
            g.Out = b != null && b.In > 0f ? out_ : Mathf.MoveTowards(g.Out, out_, dt * 1.5f);
            float step = Blade / 3f * g.Out;
            for (int s = 0; s < 3; s++) g.Sleeves[s].localPosition = P(0f, 0f, s == 0 ? step - 2.45f + 0.35f : step);
            for (int s = 1; s < 3; s++) if (g.Sleeves[s].parent != g.Sleeves[s - 1]) g.Sleeves[s].SetParent(g.Sleeves[s - 1], false);
            g.Barb.localScale = Vector3.one * Mathf.Clamp01(g.Grown * 1.2f);
        }

        /// <summary>The reactor goes. The coils fall slack ring by ring, the limbs let go, and what is left of the cruiser drops free of it all into the light.</summary>
        protected override IEnumerator Die()
        {
            foreach (Leg g in legs) { if (g.Bar != null) g.Bar.Withdraw(); g.Bar = null; }
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float k = t / 0.9f;
                Look.Fade(plasma, Color.white, Color.Lerp(Reactor, Color.white, k) * (2f + 3f * k), 0.999f);
                halo.localScale = Vector3.one * R * (1f + 2.4f * k * k);
                keel.Shift = Random.insideUnitSphere * 0.25f * k;
                yield return null;
            }
            Vfx.I.Fireball(reactor.position, 6.5f, Reactor);
            Effects.I.Burst(reactor.position, Reactor, 4f, 24, false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(0.9f); Juice.I.Flash(new Color(0.8f, 1f, 1f), 0.6f); Juice.I.HitStop(0.1f);
            plasma.enabled = false;
            foreach (MeshRenderer m in Core.T.GetComponentsInChildren<MeshRenderer>()) m.enabled = false;
            foreach (Leg g in legs) g.Bone.Limp = true;
            neck.Limp = true; guns[0].Limp = guns[1].Limp = true;
            Transform light = Lastlight.Glow(Hull, P(0f, -16f, 22f), new Color(1f, 0.93f, 0.7f), 46f, 0.01f);
            Material glow = light.GetComponent<MeshRenderer>().material;
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.35f);
            for (float t = 0f; t < 3.2f; t += Time.deltaTime)
            {
                // The body first, rings sliding off her; then she rolls over once and goes.
                slack = Mathf.Min(3f, 1.1f * t);
                float drop = Mathf.Max(0f, t - 0.9f);
                halo.localScale *= Mathf.Exp(-Time.deltaTime * 3f);
                axis.localPosition = P(-0.4f * drop, -3.4f * drop * drop, 4f * drop * drop);
                axis.localRotation = Quaternion.Euler(0f, 0f, -11f * drop * drop) * Quaternion.Euler(9f * drop, 0f, 0f) * lie;
                glow.SetColor("_BaseColor", new Color(1f, 0.93f, 0.7f) * (0.8f * Mathf.Clamp01(t / 1.4f) * Mathf.Clamp01((3.2f - t) / 0.7f)));
                yield return null;
            }
            Destroy(glow);
            backlight.gameObject.SetActive(false);
            Hull.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// One barb of the Strangler's, from the time it is set over a place on the ring: held back and marked, then driven through as a bar.
    /// The limb it is the end of is the boss's own, and follows this. Held back it can be shot off from its own lane; fresh in, from close beside
    /// it; hardened, not at all.
    /// </summary>
    public sealed class Barb : Standing
    {
        const float Half = 0.05f, Wing = 0.125f, Rush = 0.16f;
        float angle, tip, drawnAt = -1f;
        int hp = 14;
        bool cut;
        System.Action lost;
        MeshRenderer mark;

        public float Angle => angle;
        /// <summary>It stands through the ring now.</summary>
        public bool Through => !cut && Live;
        public bool Hard { get; private set; }
        public bool Gone => cut || Left01 >= 1f;
        /// <summary>0 held back over its place, 1 all the way in.</summary>
        public float In => drawnAt >= 0f ? 1f - Tunnel.EaseInOut((Age - drawnAt) / Leave) : Mathf.Pow(Mathf.Clamp01((Age - WarnTime + Rush) / Rush), 1.5f);
        /// <summary>The draw back before the blow.</summary>
        public float Pull => Mathf.Clamp01((Age - WarnTime + 0.6f) / 0.35f) * (1f - In);
        /// <summary>How nearly it is lined up.</summary>
        public float Set => Tunnel.EaseInOut(Age / 0.7f);

        public static Barb Create(Transform parent, float angle, float warn, float tip, System.Action lost)
        {
            Barb b = New<Barb>(parent, "Barb", warn, 600f, true);
            b.angle = Tunnel.Wrap(angle); b.tip = tip; b.lost = lost;
            b.mark = Mark(b.transform, b.angle, Half + Wing);
            return b;
        }

        public void Harden()
        {
            Hard = true;
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.7f);
            Effects.I.Sparks(Tunnel.Ring(angle), new Color(0.86f, 1f, 0.36f), 6);
        }

        /// <summary>Pulled out again, or never driven.</summary>
        public void Withdraw()
        {
            if (drawnAt >= 0f || cut) return;
            if (Age < WarnTime) { cut = true; mark.enabled = false; Remove(); return; }
            drawnAt = Age;
            Hold = Age - WarnTime;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => !cut && p.magnitude > 0.5f && Mathf.Abs(Tunnel.Delta(angle, Mathf.Atan2(p.y, p.x))) < Half + Wing + hull;

        protected override void Draw(float dt) => mark.enabled = !cut && Age < WarnTime && Blink;

        protected override void OnStrike()
        {
            if (cut) return;
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.5f);
            Juice.I.Shake(0.3f);
            Effects.I.Sparks(Tunnel.Ring(angle), new Color(0.86f, 1f, 0.36f), 8);
        }

        public override bool ShotHits(float at, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (cut || drawnAt >= 0f || Age < 0.5f) return false;
            float off = Mathf.Abs(Tunnel.Delta(angle, at));
            if (Through ? off > Half + 0.42f || prevZ > 1.5f : off > 0.2f || z < tip || prevZ > tip + 3f) return false;
            if (Hard) { if (off > Half + 0.08f) return false; Effects.I.Sparks(b, Color.white, 1); return true; }
            hp -= damage;
            Effects.I.Sparks(Through ? Tunnel.Ring(angle) : b, new Color(0.86f, 1f, 0.36f), 2);
            AudioHub.I.Play(Sfx.Hit, 0.4f, 1.3f);
            if (hp > 0) return true;
            cut = true;
            mark.enabled = false;
            lost?.Invoke();
            Remove();
            return true;
        }
    }
}
