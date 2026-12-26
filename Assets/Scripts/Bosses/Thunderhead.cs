using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 88, STORMWALL: a storm drake as long as the cloud front (RSG-T91, rebuilt in RSG-T206). Five charged spines stand on its
    /// withers behind the head and it calls every bolt down through one of them. Break them all and the charge has nowhere to go but the
    /// heart: the breastplates are forced open over it.
    /// </summary>
    public sealed class Thunderhead : KitBoss
    {
        static readonly Color Spark = new Color(0.12f, 0.5f, 1f), White = new Color(0.55f, 0.85f, 1f);
        const int Spines = 5, NeckLinks = 6, TailLinks = 12, Fingers = 4, Plates = 6;
        const float NeckLong = 0.64f, TailLong = 1.5f;
        static readonly float[] FingerLong = { 5.4f, 6f, 5.3f, 4.3f, 3.4f }, FingerAt = { 58f, 24f, -10f, -44f, -74f };

        sealed class Spine
        {
            public Part Part;
            public float Heat;
            public Transform Crest;
            public Skeleton.Hinge Root;
        }

        sealed class Wing
        {
            public float Side;
            public Skeleton.Hinge Raise, Sweep, Elbow;
            public readonly Skeleton.Hinge[] Finger = new Skeleton.Hinge[Fingers];
        }

        readonly Spine[] spines = new Spine[Spines];
        readonly Wing[] wings = new Wing[2];
        readonly Skeleton.Hinge[] breast = new Skeleton.Hinge[Plates];
        readonly Skeleton.Limb[] arms = new Skeleton.Limb[2];
        readonly Skeleton.Hinge[][] claws = new Skeleton.Hinge[2][];
        readonly Skeleton.Beat gust = new Skeleton.Beat(0.85f, 0.16f, 0.25f, 0.9f), call = new Skeleton.Beat(0.5f, 0.12f, 0.2f, 0.6f);
        readonly Transform[] arc = new Transform[7];
        readonly List<Transform> veins = new List<Transform>();
        Skeleton.Float keel;
        Skeleton.Chain neck, tail;
        Skeleton.Hinge jaw;
        Transform trunk, head, throat;
        Quaternion gaze = Quaternion.identity;
        float stance, stanceRate;
        bool gazing;
        Material hide, plate, bone, sail, charge;
        float gape, flap, arcIn;
        int arcFrom;

        protected override float Uptime => 0.7f;
        protected override bool HullTurns => false;

        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 2.7f;
            hide = Skins.Of(Surface.Hide, new Color(0.13f, 0.17f, 0.24f), 2.6f, 0.5f, new Color(0.05f, 0.24f, 0.55f));
            plate = Skins.Of(Surface.Hide, new Color(0.24f, 0.29f, 0.36f), 1.7f, 0.04f);
            bone = Skins.Of(Surface.Rock, new Color(0.42f, 0.45f, 0.48f), 1.6f, 0.03f);
            sail = Skins.Of(Surface.Hide, new Color(0.11f, 0.145f, 0.21f), 4.2f, 0.5f, new Color(0.03f, 0.15f, 0.4f));
            charge = Look.Glow(Spark, 1.8f);
            trunk = NewNode("Trunk");
            trunk.localPosition = P(0f, -0.5f, 0f);
            BuildTrunk();
            BuildBreast();
            BuildNeck();
            BuildTail();
            for (int i = 0; i < 2; i++) { BuildWing(i); BuildArm(i); }
            for (int i = 0; i < Spines; i++) BuildSpine(i);
            keel = Bones.Hang(trunk, 0.55f, 0.35f);
            keel.Breath = 0.22f; keel.Roll = 2f;

            Heart("Heart", 60, White, 0.72f, -1.7f);
            Ride(Core, Joint(trunk, "Heart Seat", P(0f, -0.9f, -1.75f)));
            // The heart is caged in its own vessels, which light with it.
            for (int k = 0; k < 6; k++)
            {
                float a = k * Tunnel.TwoPi / 6f;
                Lamp(Core.T, Foundry.Rod("drake vessel" + k, 6, 0.13f, 0.05f, Forge.Polar(a, 0.6f), Forge.Polar(a + 0.25f, 1.05f, -0.12f), Forge.Polar(a + 0.6f, 1.5f, 0.35f)), Vector3.zero);
            }
            for (int i = 0; i < arc.Length; i++) { arc[i] = Blaze.Beam(transform, "Arc", White); arc[i].gameObject.SetActive(false); }
        }

        void BuildTrunk()
        {
            Transform b = Joint(trunk, "Barrel", Vector3.zero);
            Bit(b, "Chest", Foundry.Hull("drake chest", Rib(-1.1f, 2.5f, 3f, 0.8f, -0.5f), Rib(-0.3f, 4f, 4.3f, 1.2f, -0.2f), Rib(1.3f, 4.7f, 4.6f, 1.35f), Rib(3.4f, 4.1f, 4f, 1.2f, -0.1f), Rib(5.6f, 2.9f, 3f, 0.85f, -0.4f), Rib(7.6f, 2f, 2.2f, 0.6f, -0.7f)), hide);
            for (int s = -1; s <= 1; s += 2)
            {
                // Armoured slabs over the shoulders and flanks, and ribs that wrap round from behind and end beside the heart.
                Of("CraizanStar_Armor2", plate).Fill(2.5f, 0.9f, 3f).Mirror(s < 0).Put(b, P(s * 1.75f, 1.75f, 0.7f), P(-24f, 180f, s * 42f));
                Of("CraizanStar_Armor1", plate).Fill(2.2f, 0.7f, 2.6f).Mirror(s < 0).Put(b, P(s * 2.35f, 0.1f, 0.4f), P(-18f, 180f, s * 88f));
                Of("SpaceExcalibur_Armor_01", plate).Fill(0.6f, 1.7f, 4f).Mirror(s < 0).Put(b, P(s * 2.15f, -1.5f, 2.2f), P(0f, 180f, s * -24f));
                for (int k = 0; k < 5; k++)
                {
                    float y = 0.75f - k * 0.72f, w = 2.15f - Mathf.Abs(k - 1.5f) * 0.22f;
                    Bit(b, "Rib", Foundry.Rod("drake rib" + k + s, 7, 0.26f, 0.08f, P(s * (w + 0.35f), y + 0.55f, 1.4f), P(s * (w + 0.4f), y + 0.25f, 0.2f), P(s * w, y, -0.9f), P(s * w * 0.72f, y - 0.2f, -1.55f), P(s * w * 0.44f, y - 0.32f, -1.65f)), bone);
                }
            }
            for (int k = 0; k < 6; k++) Of("MeteorMantis_Shell", plate).Fill(1.9f - k * 0.16f, 0.7f, 1.7f).Put(b, P(0f, 2.15f - k * k * 0.055f, 0.9f + k * 1.15f), P(-20f, 180f, 0f));
            Bit(b, "Keel", Foundry.Hull("drake keel", Rib(-1.7f, 0.3f, 0.5f, 0.1f, 0.2f), Rib(-0.6f, 0.8f, 1f, 0.25f), Rib(3.5f, 0.5f, 0.7f, 0.15f, 0.2f)), bone, P(0f, -2.75f, 0f));
            Kitbash.Join(b);
        }

        /// <summary>Six lapped plates over the heart, three a side, hinged out on the ribs.</summary>
        void BuildBreast()
        {
            for (int i = 0; i < Plates; i++)
            {
                float s = i < 3 ? -1f : 1f; int row = i % 3;
                Transform p = Joint(trunk, "Breastplate", P(s * (1.85f - row * 0.22f), 0.5f - row * 1.12f, -1.75f));
                float w = 2f - row * 0.22f;
                Bit(p, "Scale", Foundry.Sheet("drake breast" + row + s, 8, 5, (u, v) => P(-s * w * u, Mathf.Lerp(-0.85f + 0.3f * u, 0.62f - 0.12f * u, v), -0.62f * Mathf.Sin(u * 1.45f) - 0.16f * (1f - v)), (u, v) => 0.14f), plate);
                Bit(p, "Ridge", Foundry.Rod("drake breast ridge" + row + s, 6, 0.13f, 0.04f, P(0f, 0.1f, -0.05f), P(-s * w * 0.5f, 0f, -0.55f), P(-s * w * 0.96f, -0.12f, -0.74f)), bone);
                for (int k = 0; k < 3; k++) Bit(p, "Barb", Foundry.Rod("drake barb", 5, 0.08f, 0f, Vector3.zero, P(0f, -0.12f, -0.2f), P(0f, -0.36f, -0.3f)), bone, P(-s * w * (0.3f + 0.25f * k), -0.45f, -0.42f - 0.1f * k));
                Kitbash.Join(p);
                breast[i] = Bones.Bend(p, Vector3.up * -s, -4f, 128f, 1.6f, 0.35f);
            }
        }

        void BuildNeck()
        {
            var links = new Transform[NeckLinks];
            Transform on = trunk;
            for (int k = 0; k < NeckLinks; k++)
            {
                Transform l = links[k] = Joint(on, "Neck", k == 0 ? P(0f, 1.35f, -0.5f) : P(0f, 0f, NeckLong), P(13f, 0f, 0f));
                if (k == 0) l.localRotation = Quaternion.LookRotation(P(0f, 1f, -0.3f), Vector3.forward);     // its back is its +y
                float w = 1.12f - 0.075f * k;
                Bit(l, "Muscle", Foundry.Hull("drake neck" + k, Rib(-0.3f, w * 1.25f, w * 1.3f, w * 0.38f), Rib(0.25f, w * 1.4f, w * 1.45f, w * 0.42f), Rib(0.8f, w * 1.1f, w * 1.15f, w * 0.34f)), hide);
                Of("MeteorMantis_Shell", plate).Fill(w * 1.5f, 0.45f, 1f).Put(l, P(0f, w * 0.66f, 0.25f), P(-14f, 0f, 0f));
                Bit(l, "Throat scale", Foundry.Hull("drake throat" + k, Rib(-0.25f, w * 0.7f, 0.2f, 0.06f), Rib(0.5f, w * 0.85f, 0.26f, 0.08f)), bone, P(0f, -w * 0.72f, 0.1f), P(8f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2) Bit(l, "Quill", Foundry.Rod("drake quill" + s, 5, 0.1f, 0f, Vector3.zero, P(s * 0.3f, 0.25f, -0.2f), P(s * 0.5f, 0.6f, -0.7f)), bone, P(s * w * 0.6f, w * 0.4f, 0.2f));
                Kitbash.Join(l);
                on = l;
            }
            // A neck that holds its head up (RSG-T238): firm, well damped, hardly dragged by the body, breathing rather than swaying.
            neck = Bones.String(links, 2.5f, 0.85f, 0.08f);
            neck.Swim = P(1.6f, 1.1f, 0f); neck.Beats = 0.18f; neck.Waves = 0.3f;
            BuildHead(on);
        }

        /// <summary>A long wedge of a skull, snout along +z: brow ridges, swept horns, slit eyes, a lower jaw full of teeth.</summary>
        void BuildHead(Transform on)
        {
            head = Joint(on, "Head", P(0f, 0f, NeckLong));
            Transform skull = Joint(head, "Skull", Vector3.zero);
            Bit(skull, "Cranium", Foundry.Hull("drake skull", Rib(-0.75f, 1.1f, 0.9f, 0.3f, 0.1f), Rib(-0.1f, 1.75f, 1.15f, 0.36f, 0.12f), Rib(0.6f, 1.45f, 0.95f, 0.3f, 0.06f), Rib(1.5f, 0.86f, 0.6f, 0.2f, -0.06f), Rib(2.3f, 0.62f, 0.5f, 0.18f, -0.1f), Rib(2.6f, 0.34f, 0.3f, 0.12f, -0.16f)), hide);
            Of("AstroEagle_Cockpit_Base_1", plate).Fill(0.8f, 0.34f, 2.4f).Put(skull, P(0f, 0.42f, 1f), P(9f, 0f, 0f));
            Of("MeteorMantis_Shell", plate).Fill(1.5f, 0.5f, 1.3f).Put(skull, P(0f, 0.68f, -0.25f), P(-6f, 0f, 0f));
            Bit(skull, "Beak", Foundry.Rod("drake beak", 6, 0.24f, 0f, P(0f, 0.02f, 2.3f), P(0f, -0.04f, 2.75f), P(0f, -0.42f, 2.95f)), bone);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(skull, "Horn", Foundry.Rod("drake horn" + s, 8, 0.27f, 0f, P(s * 0.55f, 0.5f, -0.35f), P(s * 0.95f, 1f, -0.95f), P(s * 1.4f, 1.3f, -1.8f), P(s * 1.55f, 1.95f, -2.7f)), bone);
                Bit(skull, "Low horn", Foundry.Rod("drake low horn" + s, 7, 0.2f, 0f, P(s * 0.8f, 0.05f, -0.3f), P(s * 1.35f, 0f, -0.8f), P(s * 1.8f, 0.3f, -1.5f)), bone);
                Bit(skull, "Brow", Foundry.Rod("drake brow" + s, 6, 0.2f, 0.09f, P(s * 0.86f, 0.52f, -0.1f), P(s * 0.8f, 0.6f, 0.45f), P(s * 0.42f, 0.38f, 1.15f)), plate);
                Bit(skull, "Eye", MeshKit.Octa(0.09f, 0.13f, 0.3f), Look.Glow(White, 2.6f), P(s * 0.72f, 0.31f, 0.62f), P(0f, s * -20f, s * 28f));
                for (int k = 0; k < 6; k++) Bit(skull, "Fang", Foundry.Rod("drake fang", 5, 0.075f, 0f, Vector3.zero, P(0f, -0.2f, 0.03f), P(0f, -0.42f, -0.04f)), bone, P(s * (0.54f - k * 0.06f), -0.26f, 0.85f + k * 0.29f)).localScale = Vector3.one * (k == 4 ? 1.35f : 0.85f);
            }
            Kitbash.Join(skull);

            Transform j = Joint(head, "Jaw", P(0f, -0.28f, -0.15f));
            Bit(j, "Mandible", Foundry.Hull("drake mandible", Rib(-0.2f, 1.3f, 0.4f, 0.12f), Rib(0.9f, 1f, 0.38f, 0.12f, -0.06f), Rib(2.1f, 0.6f, 0.26f, 0.1f), Rib(2.5f, 0.3f, 0.2f, 0.08f, 0.04f)), hide, P(0f, -0.2f, 0f));
            Bit(j, "Chin", Foundry.Rod("drake chin", 6, 0.13f, 0f, P(0f, -0.35f, 1.9f), P(0f, -0.65f, 1.7f), P(0f, -0.95f, 1.2f)), bone);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 5; k++) Bit(j, "Fang", Foundry.Rod("drake low fang", 5, 0.065f, 0f, Vector3.zero, P(0f, 0.17f, 0.02f), P(0f, 0.34f, -0.05f)), bone, P(s * (0.42f - k * 0.05f), -0.04f, 0.95f + k * 0.3f));
            Kitbash.Join(j);
            throat = Bit(j, "Throat", MeshKit.Ico(0.3f, 1), Look.Glow(White, 2.2f), P(0f, 0.12f, 0.5f));
            jaw = Bones.Bend(j, Vector3.right, -1f, 42f, 2.6f, 0.4f);
        }

        /// <summary>Twelve segments that leave the hips, drop into sight below and trail off into the cloud.</summary>
        void BuildTail()
        {
            var links = new Transform[TailLinks];
            Transform on = trunk;
            for (int k = 0; k < TailLinks; k++)
            {
                Transform l = links[k] = Joint(on, "Tail", k == 0 ? P(0f, -0.8f, 7f) : P(0f, 0f, TailLong), k == 0 ? P(24f, 0f, 0f) : P(k < 5 ? 9f : -5f, k < 5 ? 0f : 9f, 0f));
                float w = Mathf.Lerp(1.9f, 0.3f, k / (TailLinks - 1f));
                Bit(l, "Segment", Foundry.Hull("drake tail" + k, Rib(-0.25f, w * 0.95f, w, w * 0.28f), Rib(0.4f, w * 1.05f, w * 1.1f, w * 0.3f), Rib(TailLong + 0.1f, w * 0.85f, w * 0.88f, w * 0.26f)), hide);
                Of("MeteorMantis_Shell", plate).Fill(w * 1.05f, w * 0.35f, 1.7f).Put(l, P(0f, w * 0.5f, 0.6f), P(8f, 180f, 0f));
                Of("ProtonLegacy_Fin", bone).Fill(0.2f, w * 0.9f, 1.1f).Pivot(0f, -1f, 0f).Put(l, P(0f, w * 0.55f, 0.9f), P(0f, 180f, 0f));
                if (k == TailLinks - 1)
                    for (int s = -1; s <= 1; s += 2) Bit(l, "Barb", Foundry.Rod("drake tail barb" + s, 6, 0.2f, 0f, P(0f, 0f, 1.2f), P(s * 0.8f, 0.2f, 1.9f), P(s * 0.9f, 0.3f, 3.3f)), bone);
                Kitbash.Join(l);
                on = l;
            }
            tail = Bones.String(links, 0.7f, 0.4f, 0.3f);
            tail.Swim = P(4f, 9f, 0f); tail.Beats = 0.28f; tail.Waves = 1.1f;
        }

        // ---------------------------------------------------------------- limbs

        /// <summary>
        /// One wing, laid out to the right and mirrored for the left: upper arm, forearm, a hooked wrist and four long fingers, each of
        /// which carries its own ragged panel of sail over the next, so that the wing shuts like a fan.
        /// </summary>
        void BuildWing(int i)
        {
            float side = i == 0 ? -1f : 1f;
            Wing w = wings[i] = new Wing { Side = side };
            Transform seat = Joint(trunk, "Wing", P(side * 1.9f, 1.3f, 1.2f));
            seat.localScale = P(side, 1f, 1f);
            Transform sweep = Joint(seat, "Sweep", Vector3.zero), upper = Joint(sweep, "Upper Arm", Vector3.zero, P(0f, 0f, 34f));
            Of("StriderOx_Arm", plate).Fill(0.8f, 1.1f, 3.4f).Put(upper, P(1.6f, 0f, 0f), P(0f, 90f, 0f));
            Bit(upper, "Muscle", Foundry.Rod("drake upper", 8, 0.62f, 0.3f, P(-0.2f, -0.1f, 0.1f), P(1.3f, 0.12f, 0.1f), P(3.3f, 0f, 0f)), hide);
            Bit(upper, "Sail", Foundry.Sheet("drake inner sail", 10, 6, (u, v) => P(3.3f * u, -v * (3.4f - 0.7f * Mathf.Sin(u * Mathf.PI) + Rag(u, 3)), 0.1f + 0.5f * Mathf.Sin(u * Mathf.PI) * v), (u, v) => 0.05f), sail);
            Transform fore = Joint(upper, "Forearm", P(3.3f, 0f, 0f), P(0f, 0f, -30f));
            Bit(fore, "Bone", Foundry.Rod("drake fore", 8, 0.34f, 0.24f, P(-0.1f, 0f, 0f), P(1.6f, 0.16f, 0f), P(3.4f, 0f, 0f)), hide);
            Of("SpaceExcalibur_Armor_02", plate).Fill(0.4f, 0.9f, 2.6f).Put(fore, P(1.7f, 0.25f, -0.1f), P(0f, 90f, 0f));
            Bit(fore, "Sail", Foundry.Sheet("drake fore sail", 10, 6, (u, v) => P(3.4f * u + v * 0.9f * u, -v * (3.7f - 0.8f * Mathf.Sin(u * Mathf.PI) + Rag(u, 7)), 0.14f + 0.5f * Mathf.Sin(u * Mathf.PI) * v), (u, v) => 0.05f), sail);
            for (int k = 0; k < 2; k++) Bit(fore, "Wrist claw", Foundry.Rod("drake wrist claw", 7, 0.2f, 0f, Vector3.zero, P(0.15f, 0.6f, -0.2f), P(0.65f, 1f, -0.45f)), bone, P(3.3f - k * 0.35f, 0.1f, -0.05f), P(0f, k * 60f, k * 12f));
            var fingers = new Transform[Fingers];
            for (int k = 0; k < Fingers; k++)
            {
                Transform f = fingers[k] = Joint(fore, "Finger", P(3.4f, 0f, 0.05f * k), P(0f, 0f, FingerAt[k]));
                float a = FingerLong[k], b = FingerLong[k + 1], span = (FingerAt[k] - FingerAt[k + 1] + 3f) * Mathf.Deg2Rad;
                int seed = k * 5 + 11;
                Bit(f, "Bone", Foundry.Rod("drake finger" + k, 6, 0.17f, 0.02f, Vector3.zero, P(a * 0.35f, 0.14f, 0f), P(a * 0.7f, 0.05f, 0f), P(a, -0.3f, 0f)), bone);
                Bit(f, "Knuckle", MeshKit.Ico(0.24f, 1), hide, P(a * 0.35f, 0.14f, 0f));
                Bit(f, "Sail", Foundry.Sheet("drake sail" + k, 12, 8, (u, v) =>
                {
                    float r = Mathf.Lerp(0.12f, 1f, v) * (Mathf.Lerp(a, b, u) * 0.97f * (1f - 0.24f * Mathf.Sin(u * Mathf.PI)) - v * v * v * Rag(u, seed));
                    return P(Mathf.Cos(u * span) * r, -Mathf.Sin(u * span) * r, 0.06f + 0.55f * Mathf.Sin(u * Mathf.PI) * v);
                }, (u, v) => 0.04f), sail);
                // Charge runs out along the bone.
                Transform vein = Bit(f, "Vein", Foundry.Rod("drake vein" + k, 4, 0.045f, 0.012f, P(0.2f, 0.05f, -0.17f), P(a * 0.35f, 0.17f, -0.17f), P(a * 0.8f, -0.02f, -0.07f)), charge);
                veins.Add(vein);
                Kitbash.Join(f, vein);
                w.Finger[k] = Bones.Bend(f, Vector3.forward, -60f, 40f, 1.3f - 0.12f * k, 0.4f);
            }
            Kitbash.Join(fore, fingers);
            Kitbash.Join(upper, fore);
            w.Sweep = Bones.Bend(sweep, Vector3.up, -60f, 60f, 1.1f, 0.45f);
            w.Raise = Bones.Bend(upper, Vector3.forward, -60f, 45f, 1f, 0.45f);
            w.Elbow = Bones.Bend(fore, Vector3.forward, -40f, 60f, 1.2f, 0.42f);
        }

        /// <summary>The torn edge of the sail: how much is missing at u, metres.</summary>
        static float Rag(float u, int seed) => 0.55f * Mathf.Abs(Mathf.Sin(u * 17f + seed)) * Mathf.PerlinNoise(u * 6f, seed * 1.7f) + 0.8f * Mathf.Max(0f, Mathf.PerlinNoise(u * 4f + 9f, seed * 1.3f) - 0.5f);

        void BuildArm(int i)
        {
            float s = i == 0 ? -1f : 1f;
            Transform upper = Joint(trunk, "Foreleg", P(s * 1.9f, -1.6f, 0.2f)), lower = Joint(upper, "Shin", P(0f, 0f, 1.9f)), hand = Joint(lower, "Claw", P(0f, 0f, 1.9f));
            Of("MeteorMantis_Arm", hide).Fill(0.9f, 1.1f, 2.3f).Put(upper, P(0f, 0f, 0.9f));
            Of("CraizanStar_Armor1", plate).Fill(1.2f, 0.5f, 1.6f).Put(upper, P(0f, 0.5f, 0.7f));
            Of("StriderOx_Arm", hide).Fill(0.6f, 0.75f, 2.2f).Put(lower, P(0f, 0f, 0.95f));
            Bit(lower, "Spur", Foundry.Rod("drake spur", 6, 0.16f, 0f, Vector3.zero, P(0f, 0.35f, -0.3f), P(0f, 0.5f, -0.9f)), bone, P(0f, 0.25f, 0.3f));
            Bit(hand, "Palm", Foundry.Hull("drake palm", Rib(-0.2f, 0.45f, 0.4f, 0.12f), Rib(0.4f, 0.85f, 0.4f, 0.14f)), hide);
            claws[i] = new Skeleton.Hinge[4];
            var toes = new Transform[4];
            for (int k = 0; k < 4; k++)
            {
                Transform c = toes[k] = Joint(hand, "Talon", k == 3 ? P(0f, -0.2f, 0f) : P((k - 1) * 0.3f, 0f, 0.4f), k == 3 ? P(100f, 0f, 0f) : P(0f, (k - 1) * 20f, 0f));
                Bit(c, "Toe", Foundry.Rod("drake toe", 6, 0.16f, 0.13f, Vector3.zero, P(0f, 0.1f, 0.35f), P(0f, 0f, 0.65f)), hide);
                Bit(c, "Nail", Foundry.Rod("drake nail", 6, 0.14f, 0f, P(0f, 0f, 0.6f), P(0f, -0.05f, 0.95f), P(0f, -0.4f, 1.25f)), bone);
                Kitbash.Join(c);
                claws[i][k] = Bones.Bend(c, Vector3.right, -25f, 60f, 2.4f, 0.4f);
            }
            Kitbash.Join(hand, toes);
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            arms[i] = Bones.Arm(upper, lower, hand, 1.2f, 0.45f);
            arms[i].Elbow = P(s, 0.4f, 0.8f);
        }

        /// <summary>A spine on the withers: a socket of plate, a long leaning horn with ridged collars, and the charged crest that is its weak point.</summary>
        void BuildSpine(int i)
        {
            float a = Mathf.PI * 0.5f + (i - 2) * 41f * Mathf.Deg2Rad;
            Spine n = spines[i] = new Spine();
            Transform root = Joint(trunk, "Spine", Forge.Polar(a, 1.75f, 0.4f));
            root.localRotation = Quaternion.LookRotation(Forge.Polar(a, 1f, -0.24f), Vector3.back);
            Bit(root, "Horn", Foundry.Rod("drake spine", 8, 0.46f, 0.07f, P(0f, 0f, -0.3f), P(0f, -0.16f, 1.3f), P(0f, -0.12f, 3f), P(0f, 0.25f, 5.1f)), bone);
            for (int k = 0; k < 5; k++)
            {
                float r = 0.62f - k * 0.075f;
                Bit(root, "Collar", Foundry.Lathe("drake collar" + k, 9, new Vector2(-0.16f, r * 0.6f), new Vector2(0.06f, r), new Vector2(0.18f, r * 0.62f)), k % 2 == 0 ? plate : hide, P(0f, -0.08f - 0.03f * k, 0.35f + k * 0.62f));
            }
            for (int s = -1; s <= 1; s += 2) Of("ProtonLegacy_Fin", plate).Fill(0.5f, 0.9f, 1.7f).Mirror(s < 0).Put(root, P(s * 0.45f, 0.1f, 0.3f), P(0f, s * 16f, s * -50f));
            Kitbash.Join(root);
            n.Root = Bones.Bend(root, Vector3.right, -22f, 22f, 1.6f, 0.3f);
            n.Crest = Joint(root, "Crest", P(0f, 0.02f, 3.95f));
            n.Part = WeakPoint("Spine " + (i + 1), a, 0.36f, 9, Spark, 0.95f, -1f, 1.1f);
            Ride(n.Part, n.Crest);
            // Blades of charged crystal grown round the horn, the long one outermost.
            Lamp(n.Part.T, MeshKit.Octa(0.34f, 0.34f, 1.05f), P(0f, 0f, 0.25f));
            for (int k = 0; k < 3; k++)
            {
                Vector3 off = Forge.Polar(k * Tunnel.TwoPi / 3f + 0.5f, 0.4f);
                Lamp(n.Part.T, MeshKit.Octa(0.15f, 0.15f, 0.7f), off + P(0f, 0f, -0.15f)).localRotation = Quaternion.LookRotation(off + Vector3.forward);
            }
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            gust.Tick(dt); call.Tick(dt);
            bool dying = State != St.Fight && State != St.Intro;
            if (!dying) PoseBody(dt);
            jaw.Aim = gape * 36f + 2f + 2f * Mathf.Sin(FightTime * 1.3f);
            throat.localScale = Vector3.one * (0.02f + gape);
            for (int i = 0; i < Plates; i++)
                breast[i].Aim = CoreOpen || dying ? 104f - (i % 3) * 9f + 5f * Mathf.Sin(FightTime * 6f + i) : 3f + 3f * Mathf.Sin(FightTime * 1.5f - (i % 3) * 0.6f);
            Core.T.localScale = Vector3.one * (1f + 0.09f * Mathf.Pow(Mathf.Abs(Mathf.Sin(FightTime * (CoreOpen ? 3.6f : 2f))), 5f));
            foreach (Spine n in spines)
            {
                n.Heat = Mathf.MoveTowards(n.Heat, 0f, dt * 1.6f);
                if (n.Root.Limp) continue;
                n.Root.Aim = 4f * Mathf.Sin(FightTime * 1.2f + n.Part.Angle * 2f) - n.Heat * 14f;
                if (Random.value < dt * 26f * n.Heat) Effects.I.Sparks(n.Crest.position, White, 1);
            }
            PoseArc(dt);
        }

        /// <summary>Long slow beats of the wings: the body rides up on each one, the fingers and the tail trail after it.</summary>
        void PoseBody(float dt)
        {
            flap += dt * (Halved ? 1.5f : 1.15f);
            float beat = Mathf.Sin(flap), late = Mathf.Sin(flap - 0.7f), bank = Mathf.Sin(FightTime * 0.37f) * 7f;
            keel.Lean = P(gust.Mix(0f, 11f, -13f) + call.Mix(0f, 5f, -4f), 0f, bank);
            keel.Shift = P(Mathf.Sin(FightTime * 0.37f + 0.8f) * 0.5f, -beat * 0.35f, gust.Mix(0f, 1.6f, -0.9f));
            foreach (Wing w in wings)
            {
                w.Raise.Aim = 8f + beat * 17f + gust.Mix(0f, 20f, -26f) + bank * w.Side * 0.6f;
                w.Sweep.Aim = late * 7f + gust.Mix(0f, -34f, 42f);
                w.Elbow.Aim = 4f - late * 10f + gust.Mix(0f, 14f, -12f);
                for (int k = 0; k < Fingers; k++) w.Finger[k].Aim = Mathf.Sin(flap - 1f - k * 0.3f) * 6f + gust.Mix(0f, -9f * k, 4f * k) + Mathf.Sin(FightTime * 11f + k * 2f) * 0.8f;
            }
            Vector3 mark = PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 17f;
            // The neck leans the way it is looking and stays there; it gives a little under each beat so that the head doesn't.
            stance = Mathf.SmoothDamp(stance, Mathf.Clamp(trunk.InverseTransformPoint(mark).x / 7f, -1f, 1f), ref stanceRate, 0.55f, 4f, Mathf.Max(dt, 0.0001f));
            neck.Bend = P(gust.Mix(0f, -34f, 26f) + call.Mix(0f, -26f, 14f) - beat * 5f, stance * -30f, 0f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                arms[i].Reach = P(s * (2.7f + gust.Mix(0f, 0.7f, -0.6f)), -4.1f + 0.3f * Mathf.Sin(FightTime * 1.1f + i * 2f), -1.7f - call.Mix(0f, 0f, 0.8f));
                for (int k = 0; k < 4; k++) claws[i][k].Aim = 14f + 16f * Mathf.Sin(FightTime * 1.7f - k * 0.5f + i) + gust.Mix(0f, -25f, 30f);
            }
            // The eyes are fixed on you and the head is steady in the air while the body heaves beneath it, but it is always on its neck:
            // never turned further from it than a real one could be.
            Quaternion held = head.parent.rotation;
            if (!gazing) { gaze = held; gazing = true; }
            gaze = Quaternion.Slerp(gaze, Quaternion.RotateTowards(held, Quaternion.LookRotation(mark - head.position, trunk.up), 48f), 1f - Mathf.Exp(-6f * dt));
            gaze = Quaternion.RotateTowards(held, gaze, 56f);
            head.rotation = gaze;
        }

        /// <summary>One arc that jumps from crest to crest, or, with them gone, from the heart to a stump.</summary>
        void PoseArc(float dt)
        {
            arcIn -= dt;
            if (arcIn > 0f) return;
            arcIn = 0.05f;
            if (Random.value < 0.18f) arcFrom = Random.Range(0, Spines);
            Spine a = spines[arcFrom], b = spines[(arcFrom + 1) % Spines];
            bool on = State == St.Fight && Mathf.PerlinNoise(FightTime * 2.1f, 4f) > 0.42f && (CoreOpen || (a.Part.Alive && b.Part.Alive));
            Vector3 was = CoreOpen ? Core.T.position : a.Crest.position, start = was, end = CoreOpen ? a.Root.T.position : b.Crest.position;
            for (int i = 0; i < arc.Length; i++)
            {
                arc[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 to = Vector3.Lerp(start, end, (i + 1f) / arc.Length) + (i == arc.Length - 1 ? Vector3.zero : Random.insideUnitSphere * 0.45f), d = to - was;
                arc[i].position = was;
                if (d.sqrMagnitude > 0.0001f) arc[i].rotation = Quaternion.LookRotation(d);
                arc[i].localScale = P(0.04f, 0.04f, d.magnitude * 1.2f);
                was = to;
            }
        }

        protected override void OnPartDestroyed(Part p)
        {
            foreach (Spine n in spines) if (n.Part == p) { n.Root.Limp = true; n.Root.Droop = 20f; n.Heat = 0f; }
            Bones.Jolt(1.2f);
            neck.Crack(P(-260f, Random.Range(-70f, 70f), 0f));
            if (AnyPartAlive) return;
            CoreOpen = true;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.5f);
            Juice.I.Flash(Spark, 0.3f);
            foreach (Skeleton.Hinge b in breast) b.Kick(500f);
        }

        /// <summary>Half gone: the outer half of one wing is broken and trails, and it beats harder to stay up.</summary>
        protected override void OnHalved()
        {
            Wing w = wings[1];
            for (int k = 1; k < 3; k++) { w.Finger[k].Limp = true; w.Finger[k].Droop = -34f; }
            Effects.I.Burst(w.Finger[1].T.position, White, 2f, 18, false);
            tail.Beats = 0.45f;
            Bones.Jolt(1.5f);
        }

        // ---------------------------------------------------------------- what it does

        void Drop(float angle, float warn) => G.AddHazard(Bolt.Create(G.HazardRoot, angle, warn, White));

        /// <summary>Whichever spine is left nearest to where a bolt will fall takes the charge for it.</summary>
        void Heat(float angle)
        {
            Spine best = null;
            float near = float.MaxValue;
            foreach (Spine n in spines)
            {
                float d = Mathf.Abs(Tunnel.Delta(AimAt(n.Part), angle));
                if (n.Part.Alive && d < near) { best = n; near = d; }
            }
            if (best != null) { best.Heat = 1f; best.Root.Kick(-160f); }
        }

        IEnumerator Gape(float to, float seconds)
        {
            float was = gape;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { gape = Mathf.Lerp(was, to, t / seconds); yield return null; }
            gape = to;
        }

        /// <summary>The wings go back, and come forward together: the wind follows them.</summary>
        IEnumerator Gust(float seconds)
        {
            gust.Go();
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.45f);
            yield return Wait(1.01f);
            Juice.I.Shake(0.35f);
            G.AddHazard(Pull.Create(G.HazardRoot, Random.value < 0.5f ? 1.5f : -1.5f, seconds, Spark));
        }

        protected override IEnumerator Round()
        {
            // Bolts that follow you round, called by a toss of the head.
            for (int i = 0; i < (Halved ? 7 : 5); i++)
            {
                if (PlayerReady)
                {
                    if (i % 2 == 0) call.Go();
                    Heat(G.Player.Angle);
                    Drop(G.Player.Angle, Halved ? 0.65f : 0.75f);
                }
                yield return Wait(Halved ? 0.4f : 0.5f);
            }
            yield return Wait(0.7f);
            yield return Gust(4f);
            yield return Gape(1f, 0.35f);
            yield return RingVolley(12, 70f, 13f);
            yield return Gape(0f, 0.3f);
            yield return Wait(0.6f);
            // A star of bolts, every spine at once: stand between them.
            float a = Random.value * Tunnel.TwoPi;
            call.Go();
            foreach (Spine n in spines) if (n.Part.Alive) { n.Heat = 1f; n.Root.Kick(-200f); }
            for (int i = 0; i < 5; i++) Drop(a + i * Tunnel.TwoPi / 5f, 1.1f);
            yield return Wait(Halved ? 1f : 1.3f);
            if (Halved) { call.Go(); for (int i = 0; i < 5; i++) Drop(a + (i + 0.5f) * Tunnel.TwoPi / 5f, 1.1f); }
            yield return Wait(1.3f);
            yield return Gape(1f, 0.35f);
            yield return SpiralStream(Halved ? 22 : 14, 0.33f, 0.07f, 15f, () => throat.position);
            yield return Gape(0f, 0.3f);
            yield return Wait(0.7f);
        }

        /// <summary>It rears over the loss of its wing and beats up the wind; nothing else is thrown.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.5f);
            StartCoroutine(Gape(1f, 0.25f));
            neck.Crack(P(-320f, 120f, 0f));
            yield return Gust(3f);
            yield return Wait(1.1f);
            yield return Gape(0f, 0.3f);
        }

        /// <summary>The charge leaves it all at once through every spine, the wings go to rags on the wind, and the rest falls away into the rain.</summary>
        protected override IEnumerator Die()
        {
            StartCoroutine(Gape(1f, 0.2f));
            neck.Bend = P(-80f, 0f, 0f);
            keel.Lean = P(24f, 0f, 0f);
            foreach (Wing w in wings) { w.Raise.Aim = 40f; w.Sweep.Aim = -30f; w.Elbow.Aim = 30f; }
            for (int i = 0; i < 10; i++)
            {
                Effects.I.Burst(spines[i % Spines].Crest.position, White, 1.4f + 0.15f * i, 10, false);
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.5f + 0.13f * i);
                Bones.Jolt(0.25f);
                yield return Wait(0.1f);
            }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 1.3f);
            Juice.I.Flash(White, 0.5f);
            Juice.I.Shake(0.9f);
            Core.T.gameObject.SetActive(false);
            throat.gameObject.SetActive(false);
            foreach (Transform v in veins) v.gameObject.SetActive(false);
            foreach (Spine n in spines) { n.Root.Limp = true; n.Root.Droop = 20f; }
            neck.Limp = tail.Limp = true;
            foreach (Skeleton.Limb l in arms) l.Limp = true;
            for (int k = 0; k < Fingers; k++)
            {
                foreach (Wing w in wings) Bones.Shed(w.Finger[k].T, P(w.Side * Random.Range(7f, 13f), Random.Range(1f, 7f), Random.Range(6f, 14f)), 2.6f);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f + 0.1f * k);
                yield return Wait(0.17f);
            }
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                float down = t / 1.5f;
                keel.Lean = P(-38f * down, 0f, 24f * down);
                keel.Shift = P(0f, -7f * down * down, 5f * down);
                if (Random.value < Time.deltaTime * 14f) Effects.I.Burst(trunk.position + Random.insideUnitSphere * 3.5f, new Color(0.3f, 0.4f, 0.55f), Random.Range(1f, 2f), 10, false);
                yield return null;
            }
            Blast(5f);
        }
    }
}
