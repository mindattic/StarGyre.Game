using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Graft;

namespace StarGyre
{
    // The bosses of the first half of act 4, THE DREAMING, built on the kit (RSG-T130, RSG-T169, RSG-T201).

    /// <summary>Short names for what these bodies are built of: joints, meshes on them, the owned parts, and lengths of limb (RSG-T201).</summary>
    static class Graft
    {
        public static Vector3 P(float x, float y, float z = 0f) => new Vector3(x, y, z);
        public static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        public static Transform Pivot(Transform on, string name, Vector3 at, Quaternion? q = null) { Transform t = Smith.Node(on, name, at); t.localRotation = q ?? Quaternion.identity; return t; }
        /// <summary>A node at one end of a length of body, its +z along it, its back (+y) to the player where it can be.</summary>
        public static Transform Along(Transform on, string name, Vector3 from, Vector3 to) => Pivot(on, name, from, Quaternion.LookRotation(to - from, Vector3.back));
        public static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        public static Kitbash.Job Of(string name, Color tint) => Kitbash.Of(name).Paint(Livery.Grey, tint, 0f);
        public static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);

        /// <summary>A breath, 0 to 1: in, held, out, and a rest. Nothing alive goes in and out like a pendulum.</summary>
        public static float Breath(float t, float period)
        {
            float u = Mathf.Repeat(t / period, 1f);
            return u < 0.3f ? Tunnel.EaseInOut(u / 0.3f) : u < 0.42f ? 1f : u < 0.78f ? 1f - Tunnel.EaseInOut((u - 0.42f) / 0.36f) : 0f;
        }
        /// <summary>A stroke of a wing, -1 to 1: down hard, up slowly, and held a moment at the top.</summary>
        public static float Stroke(float u)
        {
            u = Mathf.Repeat(u, 1f);
            return u < 0.34f ? 1f - 2f * Tunnel.EaseInOut(u / 0.34f) : u < 0.86f ? -1f + 2f * Tunnel.EaseInOut((u - 0.34f) / 0.52f) : 1f;
        }
    }

    static class Around
    {
        public static Vector3 At(float angle, float radius, float z = 0f) => new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);

        /// <summary>A soft light behind a dark body, so that its outline reads against a dark place.</summary>
        public static Transform Backlight(Transform on, Color color, float strength, float size)
            => MeshKit.Child(on, "Backlight", Look.HaloCard, Look.Halo(color, strength), new Vector3(0f, 0f, 3.5f), Vector3.zero, size).transform;

        /// <summary>It is additive, so nothing hides it far off: it opens out as the body arrives. The card's full size is kept in its z.</summary>
        public static void Fade(Transform light, float beyond)
        {
            float full = light.localScale.z, k = Mathf.Clamp01(1f - beyond / 28f);
            light.localScale = new Vector3(full * k, full * k, full);
        }
    }

    /// <summary>
    /// Stage 31: a vast four-winged predator (rebuilt in RSG-T201): a plated thorax in a mane of quills, a jointed abdomen, clawed legs,
    /// wings of long bones and torn, smouldering skin, and a split plate of bone where a face should be. It beats dust over the ring that
    /// settles only where you fly, and a flame runs along it after you. Then it folds its wings low in front of it to watch, and the claws
    /// at its wingtips open on the organs they hold. Both out, its breastplates part each time it watches.
    /// </summary>
    public sealed class Emberwing : KitBoss
    {
        static readonly Color Organ = new Color(1f, 0.5f, 0.08f), Edge = new Color(1f, 0.26f, 0.04f), Dust = new Color(1f, 0.62f, 0.5f), Ash = new Color(0.42f, 0.36f, 0.38f), Deep = new Color(0.75f, 0.05f, 0.015f);
        const float Bulk = 1.32f;          // how much bigger than it is modelled it hangs back there; it stoops at its own size
        const int Fingers = 5, Talons = 5, Tail = 7, NeckLinks = 3;
        static readonly float[] Fore = { 2.7f, 3.7f, 3.8f, 3.3f, 2.6f }, Hind = { 3.9f, 3.7f, 3.1f, 2.4f };

        sealed class Wing
        {
            public Skeleton.Hinge Sweep, Raise, Elbow, HindRaise;
            public readonly Skeleton.Hinge[] Finger = new Skeleton.Hinge[Fingers], HindFinger = new Skeleton.Hinge[4], Claw = new Skeleton.Hinge[Talons];
        }

        readonly Wing[] wings = new Wing[2];
        readonly Part[] organs = new Part[2];
        readonly Skeleton.Hinge[] breast = new Skeleton.Hinge[4], mask = new Skeleton.Hinge[2], horns = new Skeleton.Hinge[2];
        readonly Skeleton.Limb[] legs = new Skeleton.Limb[4];
        readonly List<MeshRenderer> skins = new List<MeshRenderer>();
        Material hide, plate, bone, skin, hindSkin, burn;
        Skeleton.Float keel;
        Skeleton.Chain neck, tail;
        readonly Transform[] heat = new Transform[2];
        Transform trunk, head, backlight;
        Quaternion gaze = Quaternion.identity;
        Timed bare;
        bool gazing;
        float folded, stoop, beat = 1f, stroke, small = 1f, bulk = Bulk, gape;

        protected override Surface Made => Surface.Hide;
        protected override float Uptime => 0.24f;
        protected override float Grade => 0.3f;
        protected override float BodyDepth => 1.8f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            if (!Haze.On) Haze.Over(G, Haze.Rose, 18f, 128f, Biomes.Owned(31) ? 0f : 0.8f);
            Body.Radius = R * 0.4f;
            hide = Skins.Of(Surface.Hide, new Color(0.2f, 0.125f, 0.15f), 2.3f, 0.12f, new Color(0.3f, 0.05f, 0.01f));
            plate = Skins.Of(Surface.Hide, new Color(0.36f, 0.25f, 0.26f), 1.7f, 0.06f);
            bone = Skins.Of(Surface.Rock, new Color(0.46f, 0.395f, 0.37f), 1.8f, 0.05f);
            skin = Skins.Of(Surface.Hide, new Color(0.3f, 0.1f, 0.095f), 3.4f, 0.35f, new Color(0.5f, 0.1f, 0.015f));
            hindSkin = Skins.Of(Surface.Hide, new Color(0.2f, 0.07f, 0.085f), 3.4f, 0.25f, new Color(0.34f, 0.05f, 0.01f));
            burn = Look.Glow(Edge, 1.5f);
            backlight = Around.Backlight(Hull, new Color(0.95f, 0.36f, 0.25f), 0.42f, R * 2.9f);
            trunk = Pivot(Hull, "Trunk", Vector3.zero);
            BuildThorax();
            BuildBreast();
            BuildNeck();
            BuildTail();
            for (int i = 0; i < 2; i++) { BuildWing(i); BuildLeg(i, 0); BuildLeg(i, 1); }
            keel = Bones.Hang(trunk, 0.8f, 0.8f);
            keel.Breath = 0.05f; keel.Roll = 0.5f;
            Heart("Ember", 46, new Color(1f, 0.3f, 0.05f), 0.8f, -1.4f);
            Ride(Core, Pivot(trunk, "Ember Seat", P(0f, -0.15f, -1.35f)));
            for (int k = 0; k < 6; k++)
            {
                float a = k * Tunnel.TwoPi / 6f;
                Lamp(Core.T, Foundry.Rod("ember vessel" + k, 6, 0.12f, 0.04f, Around.At(a, 0.6f), Around.At(a + 0.3f, 1f, 0.05f), Around.At(a + 0.6f, 1.3f, 0.4f)), Vector3.zero);
            }
            Guard(bare = new Timed(1f), organs[0], organs[1], Core);
        }

        void BuildThorax()
        {
            Transform b = Along(trunk, "Thorax", P(0f, -1.7f), P(0f, 2.4f));
            Bit(b, "Barrel", Foundry.Hull("ember thorax", Rib(-0.3f, 1.7f, 1.7f, 0.5f), Rib(0.7f, 2.6f, 2.5f, 0.75f, 0.05f), Rib(2.1f, 3.3f, 3f, 0.95f, 0.1f), Rib(3.2f, 3f, 2.8f, 0.9f), Rib(4.1f, 1.7f, 1.7f, 0.5f, -0.1f)), hide);
            for (int s = -1; s <= 1; s += 2)
            {
                Of("CraizanStar_Armor2", plate).Fill(2.1f, 0.7f, 2.4f).Mirror(s < 0).Put(b, P(s * 1.25f, 0.9f, 3f), P(-16f, 0f, s * -38f));       // shoulders
                Of("CraizanStar_Armor1", plate).Fill(1.7f, 0.6f, 2.2f).Mirror(s < 0).Put(b, P(s * 1.55f, 0.2f, 1.6f), P(0f, 0f, s * -82f));
                for (int k = 0; k < 4; k++)       // ribs come round from behind and end beside the breast
                {
                    float z = 0.35f + 0.66f * k, w = 1.32f + 0.1f * k;
                    Bit(b, "Rib", Foundry.Rod("ember rib" + k + s, 7, 0.2f, 0.06f, P(s * (w - 0.3f), -1f, z + 0.5f), P(s * (w + 0.28f), 0.1f, z + 0.25f), P(s * w, 1.1f, z), P(s * w * 0.6f, 1.6f, z - 0.25f)), bone);
                }
            }
            Kitbash.Join(b);
            // The mane: quills laid back from the neck, longest over the shoulders.
            var mane = new Sculpt();
            for (int k = 0; k < 104; k++)
            {
                int row = k / 26;
                float a = (k % 26 + 0.5f * (row % 2)) * Tunnel.TwoPi / 26f, h = Forms.Hash(k, 3), r = 0.62f + 0.32f * row, up = Mathf.Sin(a);
                Vector3 root = P(Mathf.Cos(a) * r, 2.25f - 0.34f * row + up * 0.12f, -0.35f + 0.1f * row - up * r * 0.75f), dir = P(Mathf.Cos(a), -0.1f, -up * 0.8f).normalized;
                float len = 0.9f + 0.5f * h + 0.2f * row;
                mane.Tube(new[] { root, root + (dir + Vector3.up * 0.35f) * len * 0.5f, root + (dir + Vector3.down * (0.1f + 0.35f * h)) * len }, new[] { 0.13f, 0.09f, 0f }, 4);
            }
            Forms.Put(trunk, "Mane", mane, Skins.Of(Surface.Hide, new Color(0.3f, 0.2f, 0.22f), 1.2f, 0.08f));
        }

        /// <summary>Four lapped breastplates over the ember, hinged out on the ribs.</summary>
        void BuildBreast()
        {
            for (int i = 0; i < 4; i++)
            {
                float s = i < 2 ? -1f : 1f; int row = i % 2;
                float w = 1.42f - row * 0.16f;
                Transform p = Pivot(trunk, "Breastplate", P(s * (1.3f - row * 0.14f), 0.55f - row * 1.15f, -1.6f));
                Bit(p, "Scale", Foundry.Sheet("ember breast" + row + s, 8, 5, (u, v) => P(-s * w * u, Mathf.Lerp(-0.85f + 0.3f * u, 0.66f - 0.1f * u, v), -0.62f * Mathf.Sin(u * 1.45f) - 0.14f * (1f - v)), (u, v) => 0.13f), plate);
                Bit(p, "Ridge", Foundry.Rod("ember breast ridge" + row + s, 6, 0.12f, 0.03f, P(0f, 0.1f, -0.05f), P(-s * w * 0.5f, 0f, -0.52f), P(-s * w * 0.96f, -0.12f, -0.72f)), bone);
                for (int k = 0; k < 3; k++) Bit(p, "Barb", Foundry.Rod("ember barb", 5, 0.07f, 0f, Vector3.zero, P(0f, -0.12f, -0.18f), P(0f, -0.34f, -0.26f)), bone, P(-s * w * (0.3f + 0.25f * k), -0.45f, -0.4f - 0.1f * k));
                Kitbash.Join(p);
                breast[i] = Bones.Bend(p, Vector3.up * -s, -4f, 125f, 1.9f, 0.7f);
            }
        }

        void BuildNeck()
        {
            var links = new Transform[NeckLinks];
            Transform on = trunk;
            for (int k = 0; k < NeckLinks; k++)
            {
                Transform l = links[k] = k == 0 ? Pivot(on, "Neck", P(0f, 2.1f, -0.35f), Quaternion.LookRotation(P(0f, 1f, -0.5f), Vector3.forward)) : Pivot(on, "Neck", P(0f, 0f, 0.58f), Quaternion.Euler(18f, 0f, 0f));
                float w = 0.94f - 0.1f * k;
                Bit(l, "Muscle", Foundry.Hull("ember neck" + k, Rib(-0.25f, w * 1.2f, w * 1.25f, w * 0.38f), Rib(0.25f, w * 1.35f, w * 1.4f, w * 0.42f), Rib(0.72f, w * 1.05f, w * 1.1f, w * 0.34f)), hide);
                Of("MeteorMantis_Shell", plate).Fill(w * 1.4f, 0.4f, 0.9f).Put(l, P(0f, w * 0.64f, 0.25f), P(-14f, 0f, 0f));
                Kitbash.Join(l);
                on = l;
            }
            neck = Bones.String(links, 2.5f, 0.85f, 0.06f);
            BuildHead(on);
        }

        /// <summary>A long skull with no eyes in it. The whole face is one blank plate of bone, split down the middle and hinged at the
        /// temples; behind it is only a dark throat and the heat in it.</summary>
        void BuildHead(Transform on)
        {
            head = Pivot(on, "Head", P(0f, 0f, 0.6f));
            Transform k = Pivot(head, "Skull", Vector3.zero);
            Bit(k, "Cranium", Foundry.Hull("ember skull", Rib(-1f, 0.8f, 0.9f, 0.28f, 0.35f), Rib(-0.35f, 1.5f, 1.9f, 0.45f, 0.12f), Rib(0.25f, 1.42f, 2.1f, 0.4f, -0.05f)), hide);
            Bit(k, "Throat", Foundry.Hull("ember gullet", Rib(0.2f, 1.1f, 1.7f, 0.35f, -0.05f), Rib(0.42f, 0.9f, 1.5f, 0.3f, -0.05f)), Look.Lit(new Color(0.03f, 0.015f, 0.02f)));
            for (int n = 0; n < 4; n++) Bit(k, "Heat", MeshKit.Octa(0.3f - 0.03f * Mathf.Abs(n - 1.5f), 0.05f, 0.05f), Look.Glow(Deep, 1.5f), P(0f, 0.45f - 0.32f * n, 0.45f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(k, "Mandible", Foundry.Rod("ember mandible" + s, 6, 0.19f, 0f, P(s * 0.55f, -0.65f, -0.1f), P(s * 0.72f, -1.15f, 0.35f), P(s * 0.42f, -1.55f, 0.85f), P(s * 0.1f, -1.6f, 1.15f)), bone);
                Of("AstroEagle_Cockpit_Base_1", plate).Fill(0.35f, 0.5f, 1.5f).Put(k, P(s * 0.72f, 0.35f, -0.35f), P(-14f, s * 6f, 0f));
            }
            Kitbash.Join(k);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                Transform m = Pivot(head, "Mask", P(s * 0.8f, 0f, 0.2f));
                Bit(m, "Bone", Foundry.Sheet("ember mask" + s, 8, 12, (u, v) =>
                {
                    float wide = 0.13f + 0.72f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Lerp(0.05f, 0.93f, v), 0.8f));
                    return P(s * (wide * (1f - u) + 0.02f - 0.8f), Mathf.Lerp(-1.5f, 1.55f, v), 0.42f + 0.42f * u - 0.55f * (v - 0.42f) * (v - 0.42f) + 0.05f * Mathf.Sin(v * 21f) * (1f - u));
                }, (u, v) => 0.1f), bone);
                for (int n = 0; n < 3; n++) Bit(m, "Crack", Foundry.Rod("ember crack" + n + s, 4, 0.035f, 0.01f, P(s * -0.74f, 0.7f - 0.55f * n, 0.92f), P(s * -0.5f, 0.86f - 0.55f * n, 0.84f), P(s * -0.28f, 0.78f - 0.5f * n, 0.72f)), hide);
                Kitbash.Join(m);
                mask[i] = Bones.Bend(m, Vector3.up * s, -2f, 70f, 2.6f, 0.75f);
                Transform h = Pivot(head, "Horn", P(s * 0.5f, 0.95f, -0.3f));
                Vector3 On(float u) => P(s * 2.4f * Mathf.Sin(u * 1.9f), 2.5f * u, -0.9f * u * u);
                var line = new Vector3[8];
                for (int n = 0; n < 8; n++) line[n] = On(n / 7f);
                Bit(h, "Shaft", Foundry.Rod("ember horn" + s, 7, 0.21f, 0f, line), bone);
                for (int n = 1; n < 10; n++) Bit(h, "Tine", Foundry.Rod("ember tine" + n + s, 4, 0.07f, 0f, On(n / 10.5f), On(n / 10.5f) + P(s * 0.3f, 0.3f, -0.1f) * (1.25f - n * 0.08f), On(n / 10.5f) + P(s * 0.42f, 0.75f, -0.25f) * (1.25f - n * 0.08f)), bone);
                Kitbash.Join(h);
                horns[i] = Bones.Bend(h, Vector3.right, -30f, 30f, 2f, 0.7f);
            }
        }

        /// <summary>Seven plated rings, the heat of it showing between them, ending in two hooks.</summary>
        void BuildTail()
        {
            var links = new Transform[Tail];
            Transform on = trunk;
            for (int k = 0; k < Tail; k++)
            {
                Transform l = links[k] = k == 0 ? Pivot(on, "Abdomen", P(0f, -1.5f, 0.05f), Quaternion.LookRotation(P(0f, -1f, 0.32f), Vector3.back)) : Pivot(on, "Abdomen", P(0f, 0f, 0.72f), Quaternion.Euler(k < 4 ? 5f : -13f, 0f, 0f));
                float w = Mathf.Lerp(1.02f, 0.3f, Mathf.Pow(k / (Tail - 1f), 1.2f));
                Bit(l, "Ring", Foundry.Lathe("ember ring" + k, 10, new Vector2(-0.08f, w * 0.7f), new Vector2(0.02f, w * 1.02f), new Vector2(0.34f, w * 1.06f), new Vector2(0.62f, w * 0.82f), new Vector2(0.64f, w * 0.6f)), hide);
                Bit(l, "Seam", Foundry.Lathe("ember seam" + k, 10, new Vector2(0.56f, w * 0.72f), new Vector2(0.8f, w * 0.7f)), Look.Glow(Deep, 1.6f));
                Of("MeteorMantis_Shell", plate).Fill(w * 1.5f, w * 0.42f, 0.86f).Put(l, P(0f, w * 0.86f, 0.24f), P(10f, 180f, 0f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Bit(l, "Spur", Foundry.Rod("ember spur" + s, 5, 0.1f, 0f, Vector3.zero, P(s * 0.28f, 0f, 0.16f), P(s * 0.42f, 0f, 0.5f)), bone, P(s * w * 0.92f, 0.1f, 0.2f));
                    if (k == Tail - 1) Bit(l, "Hook", Foundry.Rod("ember hook" + s, 6, 0.17f, 0f, P(0f, 0f, 0.4f), P(s * 0.55f, 0.1f, 1f), P(s * 0.6f, 0.35f, 1.7f), P(s * 0.2f, 0.7f, 2.1f)), bone);
                }
                Kitbash.Join(l);
                on = l;
            }
            tail = Bones.String(links, 1.3f, 0.85f, 0.08f);
        }

        // ---------------------------------------------------------------- the wings

        /// <summary>A panel of wing skin over this surface, torn through in places and alight along every edge.</summary>
        void Skin(Transform on, Material m, int seed, int across, int down, System.Func<float, float, Vector3> at, List<Transform> keep)
        {
            Sculpt web = new Sculpt(), fire = new Sculpt();
            Vector3 On(int i, int j) => at(i / (float)across, j / (float)down);
            bool Torn(int i, int j) => i > 0 && i < across - 1 && j > 1 && j < down - 1 && Forms.Hash(seed * 29 + j, i * 3) < 0.05f + 0.16f * j / down;
            for (int i = 0; i < across; i++)
                for (int j = 0; j < down; j++)
                {
                    if (Torn(i, j)) { fire.Beam(On(i, j), On(i + 1, j), 0.05f).Beam(On(i, j), On(i, j + 1), 0.045f).Beam(On(i + 1, j), On(i + 1, j + 1), 0.045f); continue; }
                    web.Sheet(On(i, j), On(i + 1, j), On(i + 1, j + 1), On(i, j + 1));
                    if (j == down - 1) fire.Beam(On(i, down), On(i + 1, down), 0.075f);
                }
            Transform t = Forms.Put(on, "Wing Skin", web, m);
            skins.Add(t.GetComponent<MeshRenderer>());
            keep.Add(t);
            Forms.Put(on, "Burning Edge", fire, burn);
        }

        static float Rag(float u, int seed) => 0.5f * Mathf.Abs(Mathf.Sin(u * 15f + seed)) * Mathf.PerlinNoise(u * 6f, seed * 1.7f) + 0.7f * Mathf.Max(0f, Mathf.PerlinNoise(u * 4f + 9f, seed * 1.3f) - 0.5f);

        /// <summary>One long finger and the panel it carries over to the next, so that the wing shuts like a fan.</summary>
        Transform Finger(Transform on, Vector3 at, int k, float a, float b, float span, Material m, int seed)
        {
            Transform f = Pivot(on, "Finger", at + P(0f, 0f, 0.06f * k));
            var keep = new List<Transform>();
            Bit(f, "Bone", Foundry.Rod($"ember finger{a}", 6, 0.17f, 0.03f, Vector3.zero, P(a * 0.33f, 0.16f, 0f), P(a * 0.68f, 0.07f, 0f), P(a, -0.12f, 0f)), bone);
            Bit(f, "Knuckle", Foundry.Lathe("ember knuckle", 7, new Vector2(-0.2f, 0.05f), new Vector2(-0.1f, 0.22f), new Vector2(0.1f, 0.22f), new Vector2(0.2f, 0.05f)), hide, P(a * 0.33f, 0.16f, 0f));
            if (span > 0f)
                Skin(f, m, seed, 8, 7, (u, v) =>
                {
                    float r = Mathf.Lerp(0.1f, 1f, v) * (Mathf.Lerp(a, b, u) * 0.97f * (1f - 0.24f * Mathf.Sin(u * Mathf.PI)) - v * v * v * Rag(u, seed)), w = u * span * Mathf.Deg2Rad;
                    return P(Mathf.Cos(w) * r, -Mathf.Sin(w) * r, 0.05f + 0.5f * Mathf.Sin(u * Mathf.PI) * v);
                }, keep);
            Kitbash.Join(f, keep.ToArray());
            return f;
        }

        /// <summary>Laid out to the right and mirrored for the left: shoulder, upper arm, forearm, five fingers, and behind them a hind wing on a root of its own.</summary>
        void BuildWing(int i)
        {
            float side = i == 0 ? 1f : -1f;
            Wing w = wings[i] = new Wing();
            Transform seat = Pivot(trunk, "Wing", P(side * 1.35f, 1.15f, 0.35f));
            seat.localScale = P(side, 1f, 1f);
            Transform sweep = Pivot(seat, "Sweep", Vector3.zero), upper = Pivot(sweep, "Upper Arm", Vector3.zero), fore = Pivot(upper, "Forearm", P(2.3f, 0f, 0f));
            var keep = new List<Transform>();
            for (int k = 0; k < Fingers; k++)
            {
                Transform f = Finger(fore, P(2.5f, 0f, 0f), k, Fore[k], k + 1 < Fingers ? Fore[k + 1] : 0f, k + 1 < Fingers ? 34f : 0f, skin, k * 5 + 11);
                keep.Add(f);
                if (k == 0) BuildClaw(i, w, f);
                w.Finger[k] = Bones.Bend(f, Vector3.forward, -210f, 40f, 2.1f - 0.16f * k, 0.8f);
            }
            Bit(fore, "Bone", Foundry.Rod("ember fore", 8, 0.32f, 0.22f, P(-0.1f, 0f, 0f), P(1.2f, 0.14f, 0f), P(2.5f, 0f, 0f)), hide);
            Of("SpaceExcalibur_Armor_02", plate).Fill(0.36f, 0.75f, 2f).Put(fore, P(1.2f, 0.2f, -0.1f), P(0f, 90f, 0f));
            Bit(fore, "Thumb", Foundry.Rod("ember thumb", 6, 0.2f, 0f, P(2.4f, 0f, 0f), P(2.5f, 0.65f, -0.25f), P(3f, 1.1f, -0.5f)), bone);
            Skin(fore, skin, 3, 7, 6, (u, v) => P(2.5f * u, -v * (2.7f - 0.6f * Mathf.Sin(u * Mathf.PI) + Rag(u, 7)), 0.3f + 0.4f * Mathf.Sin(u * Mathf.PI) * v), keep);
            Kitbash.Join(fore, keep.ToArray());
            keep.Clear(); keep.Add(fore);
            Bit(upper, "Muscle", Foundry.Rod("ember upper", 8, 0.58f, 0.3f, P(-0.3f, -0.1f, 0.1f), P(0.9f, 0.12f, 0.05f), P(2.3f, 0f, 0f)), hide);
            Of("StriderOx_Arm", plate).Fill(0.6f, 0.85f, 2.3f).Put(upper, P(1.1f, 0.05f, 0f), P(0f, 90f, 0f));
            Skin(upper, skin, 5, 6, 6, (u, v) => P(2.3f * u, -v * (2.6f - 0.5f * Mathf.Sin(u * Mathf.PI) + Rag(u, 3)), 0.35f + 0.4f * Mathf.Sin(u * Mathf.PI) * v), keep);
            Kitbash.Join(upper, keep.ToArray());
            w.Sweep = Bones.Bend(sweep, Vector3.up, -70f, 70f, 1.7f, 0.8f);
            w.Raise = Bones.Bend(upper, Vector3.forward, -30f, 130f, 1.6f, 0.8f);
            w.Elbow = Bones.Bend(fore, Vector3.forward, -150f, 20f, 1.8f, 0.8f);

            Transform hind = Pivot(trunk, "Hind Wing", P(side * 1.05f, -0.1f, 0.95f)), root = Pivot(hind, "Root", Vector3.zero);
            hind.localScale = P(side, 1f, 1f);
            keep.Clear();
            for (int k = 0; k < Hind.Length; k++)
            {
                Transform f = Finger(root, P(1.1f, 0f, 0f), k, Hind[k], k + 1 < Hind.Length ? Hind[k + 1] : 0f, k + 1 < Hind.Length ? 33f : 0f, hindSkin, k * 7 + 40);
                keep.Add(f);
                w.HindFinger[k] = Bones.Bend(f, Vector3.forward, -170f, 40f, 1.7f - 0.15f * k, 0.8f);
            }
            Bit(root, "Muscle", Foundry.Rod("ember hind root", 7, 0.42f, 0.24f, P(-0.2f, 0f, 0f), P(1.1f, 0f, 0f)), hide);
            Kitbash.Join(root, keep.ToArray());
            w.HindRaise = Bones.Bend(root, Vector3.forward, -100f, 60f, 1.4f, 0.8f);
        }

        /// <summary>Five talons at the wingtip, shut like a fist on the organ they hold.</summary>
        void BuildClaw(int i, Wing w, Transform finger)
        {
            Transform tip = Pivot(finger, "Wingtip", P(Fore[0], -0.1f, -0.15f));
            for (int k = 0; k < Talons; k++)
            {
                float a = k * Tunnel.TwoPi / Talons + 0.4f;
                Transform c = Pivot(tip, "Talon", Around.At(a, 0.42f, 0.55f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                Bit(c, "Blade", Foundry.Rod("ember talon", 6, 0.23f, 0f, P(-0.2f, 0f, 0.1f), P(0.38f, 0f, -0.1f), P(0.62f, 0f, -0.75f), P(0.35f, 0f, -1.35f), P(-0.15f, 0f, -1.62f)), bone);
                Bit(c, "Sheath", Foundry.Rod("ember sheath", 6, 0.28f, 0.2f, P(-0.2f, 0f, 0.12f), P(0.38f, 0f, -0.08f)), hide);
                Kitbash.Join(c);
                w.Claw[k] = Bones.Bend(c, Vector3.up, -75f, 4f, 2.8f, 0.6f);
            }
            organs[i] = WeakPoint("Organ", 0f, 0.42f, 32, Organ, 1.2f, -1.1f);
            BuildOrgan(organs[i].T);
            heat[i] = MeshKit.Child(organs[i].T, "Heat", Look.HaloCard, Look.Halo(new Color(1f, 0.3f, 0.06f), 0.55f), P(0f, 0f, -0.9f), Vector3.zero, 3.4f).transform;
            Ride(organs[i], tip);
        }

        /// <summary>A gland of wet red flesh in seven swollen lobes, grown apart at the seams so that the heat inside shows between them, with
        /// vessels wound over it and a mouth at the front where it is brightest.</summary>
        void BuildOrgan(Transform on)
        {
            Material flesh = Skins.Of(Surface.Hide, new Color(0.36f, 0.075f, 0.05f), 0.9f, 0.3f, new Color(0.6f, 0.12f, 0.02f)), gut = Skins.Of(Surface.Hide, new Color(0.17f, 0.045f, 0.045f), 0.7f, 0.1f);
            const int Lobes = 7;
            Lamp(on, MeshKit.Ico(0.46f, 2), Vector3.zero);
            var sac = Pivot(on, "Sac", Vector3.zero);
            for (int k = 0; k < Lobes; k++)
            {
                float a = k * Tunnel.TwoPi / Lobes, big = 0.7f + 0.09f * Forms.Hash(k, 51);
                Vector3 At(float u, float v, float grow)       // u across the lobe, v from its mouth to the stalk
                {
                    float polar = Mathf.Lerp(0.5f, 2.95f, v), w = u * 2f - 1f, r = big * (1f + 0.16f * Mathf.Sqrt(Mathf.Max(0f, 1f - w * w)) * Mathf.Sin(polar)) + grow, turn = a + w * 0.36f + 0.25f * (v - 0.5f);
                    return P(Mathf.Cos(turn) * Mathf.Sin(polar) * r, Mathf.Sin(turn) * Mathf.Sin(polar) * r, -Mathf.Cos(polar) * r * 1.12f);
                }
                Bit(sac, "Lobe", Foundry.Sheet("ember lobe" + k, 5, 9, (u, v) => At(u, v, 0f), (u, v) => 0.12f), flesh);
                Bit(sac, "Vessel", Foundry.Rod("ember vein" + k, 5, 0.05f, 0.02f, At(0.2f, 0.95f, 0.03f), At(0.65f, 0.7f, 0.04f), At(0.35f, 0.45f, 0.04f), At(0.6f, 0.15f, 0.02f)), gut);
                Bit(sac, "Branch", Foundry.Rod("ember venule" + k, 4, 0.032f, 0.01f, At(0.65f, 0.7f, 0.03f), At(0.9f, 0.5f, 0.03f), At(0.8f, 0.3f, 0.02f)), gut);
                if (k % 2 == 0) Lamp(on, Foundry.Rod("ember seam lit" + k, 4, 0.045f, 0.015f, At(0.95f, 0.75f, 0.02f), At(0.75f, 0.52f, 0.05f), At(0.95f, 0.3f, 0.03f)), Vector3.zero);
            }
            Bit(sac, "Stalk", Foundry.Rod("ember organ stalk", 7, 0.34f, 0.22f, P(0f, 0f, 0.6f), P(0.05f, 0.05f, 1f), P(0f, 0f, 1.4f)), gut);
            Kitbash.Join(sac);
        }

        void BuildLeg(int i, int row)
        {
            float s = i == 0 ? 1f : -1f, big = 1f - 0.18f * row;
            Transform upper = Pivot(trunk, "Leg", P(s * 1.2f, 0f - row * 0.95f, -0.9f)), lower = Pivot(upper, "Shin", P(0f, 0f, 1.5f * big)), foot = Pivot(lower, "Foot", P(0f, 0f, 1.6f * big));
            Of("MeteorMantis_Arm", hide).Fill(0.55f * big, 0.7f * big, 1.8f * big).Put(upper, P(0f, 0f, 0.7f * big));
            Bit(upper, "Thorn", Foundry.Rod("ember thorn", 5, 0.12f, 0f, Vector3.zero, P(0f, 0.3f, 0.1f), P(0f, 0.55f, 0.4f)), bone, P(0f, 0.25f, 1.1f * big));
            Of("StriderOx_Arm", plate).Fill(0.34f * big, 0.5f * big, 1.8f * big).Put(lower, P(0f, 0f, 0.8f * big));
            for (int k = 0; k < 3; k++) Bit(foot, "Claw", Foundry.Rod("ember claw" + k, 5, 0.12f, 0f, Vector3.zero, P((k - 1) * 0.24f, 0.14f, 0.42f), P((k - 1) * 0.3f, -0.1f, 0.85f)), bone);
            Kitbash.Join(foot); Kitbash.Join(lower, foot); Kitbash.Join(upper, lower);
            Skeleton.Limb l = legs[i * 2 + row] = Bones.Arm(upper, lower, foot, 1.8f, 0.8f);
            l.Elbow = P(s, 0.5f, -0.3f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            for (int pass = 0; pass < (Halved ? 2 : 1); pass++)
            {
                folded = 0f; beat = 2.6f; gape = 1f;       // wings wide, and the dust comes off them
                EmberTrail trail = EmberTrail.Lay(G, Halved ? 4.6f : 4.2f, Dust);
                yield return Wait(1.9f);
                beat = 1f; folded = 1f; gape = 0f;
                yield return Wait(0.6f);
                bare.Show(Halved ? 3.8f : 4.2f);
                yield return Until(trail);
            }
            folded = 0f;
            yield return Wait(0.4f);
            if (Halved)
            {
                // It goes for whatever is burning: straight down your own side of the ring.
                stoop = 1f; gape = 1f; Body.Radius = R * 0.62f;
                yield return Charge(G.Player.Angle, 1f, 1.1f, 1f);
                stoop = 0f; gape = 0f; Body.Radius = R * 0.4f;
            }
            else yield return AimedBurst(() => head.position + head.forward, 4, 0.24f, 14f);
            yield return Wait(0.5f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            int i = p == organs[0] ? 0 : 1;
            foreach (Skeleton.Hinge c in wings[i].Claw) { c.Limp = true; c.Droop = -40f; }
            keel.Kick(P(i == 0 ? -2f : 2f, 0f, 1.5f), P(0f, 0f, i == 0 ? 60f : -60f));
            if (!organs[0].Alive && !organs[1].Alive) CoreOpen = bare.Open(Core);
        }

        /// <summary>Half gone: it is well alight, and the outer fingers of one wing are broken.</summary>
        protected override void OnHalved()
        {
            foreach (MeshRenderer r in skins) if (r.sharedMaterial == skin) r.sharedMaterial = Skins.Of(Surface.Hide, new Color(0.5f, 0.14f, 0.08f), 3.4f, 0.6f, new Color(1f, 0.24f, 0.03f));
            for (int k = 3; k < Fingers; k++) { wings[1].Finger[k].Limp = true; wings[1].Finger[k].Droop = -112f; }
        }

        void Ignite(Color c, float glow) { foreach (MeshRenderer r in skins) if (r != null) r.sharedMaterial = Look.Lit(c, glow); }

        protected override void Pose(float dt)
        {
            bool open = State == St.Fight, bared = !organs[0].Alive && !organs[1].Alive;
            CoreOpen = open && bared && bare.Open(Core);
            Around.Fade(backlight, CurrentZ - Z);
            Core.T.gameObject.SetActive(open && bared);      // the ember is deep in the body until then
            // Full size back there; drawn in to what its charge can touch before it comes past.
            bulk = Mathf.MoveTowards(bulk, stoop > 0f ? 1f : Bulk, dt * 0.7f);
            transform.localScale = Vector3.one * small * bulk;
            foreach (Transform h in heat) h.gameObject.SetActive(State == St.Fight && bare.Open(Core));
            PoseWings(dt);
            for (int i = 0; i < 4; i++) breast[i].Aim = CoreOpen ? 108f - 8f * (i % 2) : 2f * Breath(FightTime - (i % 2) * 0.2f, 3.4f);
            Vector3 mark = PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 17f;
            // It holds still to watch: the head goes to you and stays, whatever the wings do under it.
            neck.Bend = P(Mathf.Lerp(4f, 24f, folded) + 30f * stoop, 0f, 0f);
            tail.Bend = P(Mathf.Lerp(-10f, -46f, folded) + 70f * stoop + 6f * Stroke(stroke - 0.2f) * (1f - folded), 0f, 0f);
            for (int i = 0; i < 2; i++) { mask[i].Aim = 46f * gape; horns[i].Aim = 12f * gape - 8f * folded; }
            for (int i = 0; i < 4; i++)
            {
                float s = i < 2 ? 1f : -1f; int row = i % 2;
                // Held in under the breast; reaching as it stoops.
                legs[i].Reach = P(s * Mathf.Lerp(0.95f, 1.5f, stoop), -1.5f - row * 0.9f + 0.6f * stoop, Mathf.Lerp(-2.1f, -3.5f, stoop) + 0.4f * row);
                legs[i].Wrist = P(20f - 45f * stoop, 0f, 0f);
            }
            Quaternion held = head.parent.rotation;
            if (!gazing) { gaze = held; gazing = true; }
            if (State != St.Dying) gaze = Quaternion.Slerp(gaze, Quaternion.RotateTowards(held, Quaternion.LookRotation(mark - head.position, trunk.up), 70f), 1f - Mathf.Exp(-7f * dt));
            gaze = Quaternion.RotateTowards(held, gaze, 78f);
            head.rotation = gaze;
        }

        /// <summary>Wide and beating; or shut down in front of it and dead still; or laid back for the stoop. The elbow follows the
        /// shoulder and the fingers follow the elbow.</summary>
        void PoseWings(float dt)
        {
            stroke += dt * 0.42f * beat;
            float air = (1f - folded) * (1f - stoop), s0 = Stroke(stroke) * air, s1 = Stroke(stroke - 0.09f) * air, s2 = Stroke(stroke - 0.17f) * air;
            float Mix(float wide, float shut, float back) => Mathf.Lerp(Mathf.Lerp(wide, shut, folded), back, stoop);
            keel.Shift = P(0f, -0.34f * s1, stoop > 0f ? 0f : 0.5f * folded);
            keel.Lean = P(Mix(0f, 9f, -14f) + 2f * s0, 0f, 0f);
            foreach (Wing w in wings)
            {
                w.Raise.Aim = Mix(50f, 36f, 60f) + 19f * s0;
                w.Sweep.Aim = Mix(0f, 34f, -65f) - 12f * s1;
                w.Elbow.Aim = Mix(-24f, -106f, -50f) + 11f * s1;
                for (int k = 0; k < Fingers; k++) if (!w.Finger[k].Limp) w.Finger[k].Aim = Mix(-23f - 31f * k, -30f - 11f * k, -14f - 7f * k) + (6f + 2f * k) * s2;
                w.HindRaise.Aim = Mix(-16f, -58f, -70f) + 12f * s1;
                for (int k = 0; k < w.HindFinger.Length; k++) w.HindFinger[k].Aim = Mix(4f - 30f * k, -10f - 9f * k, -6f - 6f * k) + 7f * s2;
                for (int k = 0; k < Talons; k++) if (!w.Claw[k].Limp) w.Claw[k].Aim = State == St.Fight && bare.Open(Core) ? -56f : 0f;
            }
        }

        /// <summary>Its own fire takes it: the wings close over the body, the flame goes up through them, and what is left is ash.</summary>
        protected override IEnumerator Die()
        {
            folded = 0.35f; beat = 0.5f; stoop = 0f; gape = 1f;
            foreach (Part p in organs) p.T.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.45f);
            bool alight = false; float burning = 0f;
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                float u = t / 3.6f;
                FightTime += Time.deltaTime;                    // it goes on moving, slower
                folded = Mathf.Clamp01(0.35f + t * 0.5f);
                burning += Time.deltaTime * 70f * Tunnel.EaseInOut(t / 1.1f);
                for (; burning > 1f; burning--)      // real fire, out of the wings and up the body
                {
                    MeshRenderer from = skins[Random.Range(0, skins.Count)];
                    Vector3 spot = Random.value < 0.35f ? trunk.TransformPoint(P(Random.Range(-1.2f, 1.2f), Random.Range(-2.5f, 2.5f), -1.8f)) : from.bounds.center + Vector3.Scale(Random.insideUnitSphere, from.bounds.extents) * 0.8f;
                    Vfx.I.Burn(spot + Vector3.back * 0.5f, 2.3f * small, Random.Range(0f, 0.55f));
                }
                small = 1f - 0.72f * Mathf.Pow(u, 2.2f);
                BodyAngle = -Mathf.PI * 0.5f; BodyOut = 0.16f * u * u;
                if (!alight && t > 0.8f) { alight = true; Ignite(new Color(1f, 0.32f, 0.1f), 0.9f); AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.35f); }
                if (Random.value < 0.5f) Effects.I.Sparkle(CentrePos + (Vector3)(Random.insideUnitCircle * R * small * 0.8f), Random.value < 0.5f ? Organ : Ash, 2, 1.3f);
                yield return null;
            }
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.35f);
            Vector3 at = CentrePos;
            Vfx.I.Fireball(at, 1.8f, Edge);
            Breakup.I.Wreck(Hull, at, Vector3.down * 2f, 0.7f, 1.9f, 0f, 60, 0.35f);          // charred, and falling to bits
            HideAll();
            Juice.I.Flash(new Color(1f, 0.5f, 0.25f), 0.25f);
            Effects.I.Debris(at, Ash, 18, 1.1f);
            for (float t = 0f; t < 1.8f; t += 0.06f)            // ash, coming down slowly
            {
                for (int i = 0; i < 3; i++) Effects.I.Sparkle(at + new Vector3(Random.Range(-4f, 4f), Random.Range(-2f, 3f) - t * 2.4f, Random.Range(-6f, 0f)), i == 0 && t < 0.9f ? Organ : Ash, 3, 1.4f);
                yield return Wait(0.06f);
            }
        }
    }

    /// <summary>
    /// The Emberwing's dust: it settles wherever you fly, and a moment later it catches, in the order you flew it. Keep
    /// moving, slowly, and never back over your own path. It is fire: a roll goes over it.
    /// </summary>
    public sealed class EmberTrail : Standing
    {
        const int Cells = 90;
        const float Fuse = 1.45f, Burn = 1.5f, Cell = Tunnel.TwoPi / Cells;
        readonly float[] lit = new float[Cells];         // when it catches; 0 for clean
        readonly Transform[] dust = new Transform[Cells], fire = new Transform[Cells];
        float dusting, way, last;
        int lastCell = -1;

        public static EmberTrail Lay(Game g, float dusting, Color color)
        {
            EmberTrail p = New<EmberTrail>(g.HazardRoot, "Ember Trail", 0.7f, dusting + Fuse + Burn - 0.7f, false);
            p.dusting = dusting;
            p.way = Random.value < 0.5f ? -1f : 1f;
            Material mote = Look.Glow(color, 0.9f), outer = Look.Glow(new Color(1f, 0.16f, 0.02f), 1.5f), hot = Look.Glow(new Color(1f, 0.42f, 0.06f), 2f), heart = Look.Glow(new Color(1f, 0.78f, 0.36f), 2.2f), glow = Look.Halo(new Color(1f, 0.3f, 0.06f), 0.42f);
            for (int i = 0; i < Cells; i++)
            {
                float a = (i + 0.5f) * Cell;
                p.dust[i] = new GameObject("Dust").transform;
                p.dust[i].SetParent(p.transform, false);
                p.fire[i] = new GameObject("Fire").transform;
                p.fire[i].SetParent(p.transform, false);
                foreach (Transform t in new[] { p.dust[i], p.fire[i] }) { t.localPosition = Tunnel.Ring(a); t.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f); t.gameObject.SetActive(false); }
                for (int k = 0; k < 6; k++)          // fine grit, thrown wide of the line and never in a row
                {
                    float h = Forms.Hash(i, k);
                    MeshKit.Child(p.dust[i], "Mote", MeshKit.Octa(0.1f, 0.05f, 0.05f), mote, new Vector3((k - 2.5f) * 0.11f, (Forms.Hash(k, i) - 0.5f) * 1.5f, (h - 0.5f) * 0.6f), new Vector3(0f, 0f, h * 180f), 0.45f + 0.75f * h);
                }
                for (int k = 0; k < 2; k++)          // two tongues a place, each its own height and lean
                {
                    float h = Forms.Hash(i * 2 + k, 9), lean = (Forms.Hash(i, 20 + k) - 0.5f) * 44f, x = (k - 0.5f) * 0.3f + (h - 0.5f) * 0.16f;
                    MeshKit.Child(p.fire[i], "Flame", MeshKit.Pyramid(4, 0.3f, 1f), outer, new Vector3(x, -0.55f, 0.1f * k), new Vector3(0f, 0f, lean)).transform.localScale = new Vector3(1f, 0.8f + 0.7f * h, 1f);
                    MeshKit.Child(p.fire[i], "Inner", MeshKit.Pyramid(4, 0.2f, 1f), hot, new Vector3(x, -0.5f, -0.22f), new Vector3(0f, 0f, lean * 0.8f)).transform.localScale = new Vector3(1f, 0.5f + 0.5f * h, 1f);
                }
                MeshKit.Child(p.fire[i], "Heart", MeshKit.Pyramid(4, 0.17f, 0.6f), heart, new Vector3(0f, -0.5f, -0.4f), Vector3.zero);
                if (i % 3 == 0) MeshKit.Child(p.fire[i], "Glow", Look.HaloCard, glow, new Vector3(0f, 0.1f, 0.3f), Vector3.zero, 3.4f);
            }
            g.AddHazard(p);
            return p;
        }

        static int CellOf(float a) => Mathf.FloorToInt(Mathf.Repeat(a, Tunnel.TwoPi) / Cell) % Cells;

        bool BurnsAt(int c, float at) => lit[c] > 0f && at >= lit[c] && at < lit[c] + Burn;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (p.magnitude < 0.75f) return false;
            float a = Mathf.Atan2(p.y, p.x);
            return BurnsAt(CellOf(a), at) || BurnsAt(CellOf(a - 0.05f), at) || BurnsAt(CellOf(a + 0.05f), at);
        }

        // Every place you wait will burn, so the answer is a lane: slowly round, one way, ahead of the flame.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.4f));
        public override float LaneAt(float angle) => Age < dusting + Fuse ? angle + 0.14f * way : float.NaN;

        void Dust(float from, float to)
        {
            int n = Mathf.CeilToInt(Mathf.Abs(Tunnel.Delta(from, to)) / (Cell * 0.5f)) + 1;
            for (int i = 0; i <= n; i++)
            {
                int c = CellOf(from + Tunnel.Delta(from, to) * i / n);
                if (lit[c] > 0f && Age < lit[c] + Burn) continue;
                lit[c] = Age + Fuse;
            }
        }

        protected override void Draw(float dt)
        {
            PlayerShip ship = Game.I.Player;
            if (Age > 0.25f && Age < dusting)
            {
                if (ship.Alive && !ship.Rolling) { Dust(lastCell < 0 ? ship.Angle : last, ship.Angle); last = ship.Angle; lastCell = 0; }
                else lastCell = -1;                 // in a roll it is off the ring, and nothing settles
                if (Random.value < 0.5f) Effects.I.Sparkle(Tunnel.Ring(Random.value * Tunnel.TwoPi) + Vector3.forward * Random.Range(0f, 9f), new Color(1f, 0.62f, 0.5f), 1, 0.8f);
            }
            for (int i = 0; i < Cells; i++)
            {
                bool dusted = lit[i] > 0f && Age < lit[i], burning = BurnsAt(i, Age);
                if (dust[i].gameObject.activeSelf != dusted) dust[i].gameObject.SetActive(dusted);
                if (burning && Random.value < dt * 10f) Vfx.I.Burn(fire[i].position + Vector3.back * 0.5f, 1.5f, Random.Range(0f, 0.3f));
                if (fire[i].gameObject.activeSelf != burning)
                {
                    fire[i].gameObject.SetActive(burning);
                    if (burning && i % 4 == 0) { AudioHub.I.Play(Sfx.WallPass, 0.35f, 1.7f); Effects.I.Sparks(fire[i].position, new Color(1f, 0.7f, 0.3f), 2); }
                }
                if (dusted) dust[i].localScale = Vector3.one * (0.8f + 0.5f * Mathf.Abs(Mathf.Sin(Age * 6f + i * 1.7f)));
                if (burning)
                {
                    float t = Age - lit[i], h = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((Burn - t) / 0.3f);
                    fire[i].localScale = new Vector3(1f, h * (0.75f + 0.45f * Mathf.PerlinNoise(Age * 7f, i * 0.7f)), 1f);
                }
            }
        }
    }

    /// <summary>
    /// Stage 32: a war colossus nobody living built (rebuilt in RSG-T201), lying curled on its side with its knees to its chest: old
    /// machinery under carved armour slabs, moss in the joints, light along the seam of a shut visor. It puts a hand down, shoves, and turns
    /// over, and the whole tunnel turns with it; the boulders lying loose in the bottom roll round the ring to wherever the bottom is now.
    /// Each turn parts the plates at the back of its neck.
    /// </summary>
    public sealed class Sleeper : KitBoss
    {
        static readonly Color Rock = new Color(0.86f, 0.78f, 0.74f), Dark = new Color(0.44f, 0.38f, 0.44f), Eye = new Color(0.25f, 1f, 0.7f), Sore = new Color(1f, 0.3f, 0.1f), Old = new Color(0.62f, 0.6f, 0.54f);
        const float Neck = 2.2f, TurnTime = 1.5f;
        const int Plates = 8, Glims = 11;
        readonly Skeleton.Hinge[] back = new Skeleton.Hinge[Plates], lids = new Skeleton.Hinge[2], knuckles = new Skeleton.Hinge[10];
        Skeleton.Hinge[] collar, hatch;
        readonly MeshRenderer[] glims = new MeshRenderer[Glims];
        readonly Skeleton.Beat toss = new Skeleton.Beat(0.6f, 0.13f, 0.25f, 0.8f);
        Skeleton.Float curl;
        Skeleton.Hinge nod, pauldron;
        Skeleton.Limb arm, near, far;
        Transform backlight, trunk, head, beam;
        Material stone, pale, iron, rune, moss;
        Part nape;
        Timed gap;
        float down = -Mathf.PI * 0.5f, stir, heave, side = 1f, wide, lying;
        float rolled;           // degrees the tunnel stands at

        protected override Surface Made => Surface.Plate;
        protected override float Uptime => 0.34f;
        protected override float Grade => 0.3f;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = R * 0.62f;
            stone = Skins.Of(Surface.Plate, new Color(0.3f, 0.285f, 0.255f), 3.6f, 0.05f);
            pale = Skins.Of(Surface.Plate, new Color(0.42f, 0.4f, 0.35f), 3f, 0.05f);
            iron = Skins.Of(Surface.Plate, new Color(0.075f, 0.085f, 0.095f), 1.7f, 0.03f);
            rune = Look.Glow(Eye, 1.1f);
            moss = Look.Lit(new Color(0.3f, 0.42f, 0.2f), 0.05f);
            backlight = Around.Backlight(Hull, new Color(0.3f, 0.75f, 0.7f), 0.42f, R * 3.6f);
            Transform lie = Pivot(Hull, "Curl", Vector3.zero);
            lie.localScale = Vector3.one * 1.06f;
            curl = Bones.Hang(lie, 0.7f, 0.8f);
            curl.Breath = 0.05f; curl.Roll = 0.35f;
            trunk = Pivot(lie, "Trunk", Vector3.zero);
            far = Leg(lie, "Far", P(-1.9f, -3f, 1.5f), P(2.2f, -4.3f, 1.3f));
            BuildTrunk();
            BuildBack();
            BuildHead();
            near = Leg(lie, "Near", P(-2.3f, -3.3f, -1.5f), P(1.4f, -4.9f, -1.7f));
            BuildArm(lie);

            // The back of its neck: two plates over the one soft place in it.
            Vector3 along = P(Mathf.Sin(Neck), -Mathf.Cos(Neck)), outward = Around.At(Neck, 1f);
            Transform seat = Pivot(trunk, "Nape", Around.At(Neck, 4.5f, -1f), Quaternion.LookRotation(along, outward * 0.55f + Vector3.back * 0.84f));
            collar = Hatch(seat, 1.05f);
            nape = WeakPoint("Nape", Neck, 0.5f, 62, Sore, 0.86f, -0.9f);
            Lamp(nape.T, MeshKit.Octa(0.5f, 0.45f, 1f), P(0f, 0.1f, 0f));
            for (int k = 0; k < 4; k++) Lamp(nape.T, Foundry.Rod("sleeper nerve" + k, 6, 0.12f, 0.12f, P(-0.75f, -0.1f, (k - 1.5f) * 0.5f), P(0f, 0.34f, (k - 1.5f) * 0.44f), P(0.75f, -0.1f, (k - 1.5f) * 0.5f)), Vector3.zero);
            Ride(nape, seat);
            Heart("Core", 44, Sore, 0.72f, -3.4f);
            Transform hold = Pivot(trunk, "Core Seat", P(-2.75f, 0.75f, -2.05f), Quaternion.LookRotation(P(0.25f, 1f), Vector3.back));
            hatch = Hatch(hold, 1.15f);
            Ride(Core, hold);
            for (int k = 0; k < 3; k++) Lamp(Core.T, Foundry.Lathe("sleeper core ring" + k, 10, new Vector2(-0.05f, 0.82f + 0.12f * k), new Vector2(0f, 0.9f + 0.12f * k), new Vector2(0.05f, 0.82f + 0.12f * k)), P(0f, 0.12f, 0f)).localRotation = Quaternion.Euler(90f, 0f, 0f);
            Guard(gap = new Timed(1f), nape, Core);
        }

        /// <summary>A dark well with two slabs over it, hinged at its long sides; +y is out of it.</summary>
        Skeleton.Hinge[] Hatch(Transform on, float half)
        {
            var two = new Skeleton.Hinge[2];
            Transform rim = Pivot(on, "Well", Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(rim, "Coaming", Foundry.Hull("sleeper coaming" + half, Rib(-half * 1.2f, 0.4f, 0.7f, 0.12f), Rib(half * 1.2f, 0.4f, 0.7f, 0.12f)), iron, P(s * half * 1.1f, -0.1f, 0f));
                Bit(rim, "Lintel", Foundry.Hull("sleeper lintel" + half, Rib(-half * 1.1f, 0.35f, 0.6f, 0.1f), Rib(half * 1.1f, 0.35f, 0.6f, 0.1f)), iron, P(0f, -0.12f, s * half * 1.15f), P(0f, 90f, 0f));
            }
            Bit(rim, "Floor", MeshKit.Box(P(half * 2f, 0.1f, half * 2.2f)), Look.Lit(new Color(0.03f, 0.03f, 0.035f)), P(0f, -0.4f, 0f));
            Kitbash.Join(rim);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                Transform d = Pivot(on, "Slab", P(s * half, 0.3f, 0f));
                Bit(d, "Plate", Foundry.Hull("sleeper hatch" + half, Rib(-half * 1.05f, half * 0.7f, 0.22f, 0.08f), Rib(-half * 0.6f, half * 0.96f, 0.42f, 0.12f), Rib(half * 0.7f, half * 0.96f, 0.42f, 0.12f), Rib(half * 1.1f, half * 0.75f, 0.22f, 0.08f)), pale, P(-s * half * 0.49f, 0.1f, 0f));
                Bit(d, "Lap", Foundry.Hull("sleeper hatch lap" + half, Rib(-half * 0.6f, half * 0.4f, 0.16f, 0.05f), Rib(half * 0.6f, half * 0.5f, 0.16f, 0.05f)), stone, P(-s * half * 0.42f, 0.36f, 0f));
                Bit(d, "Pin", Foundry.Lathe("sleeper pin" + half, 8, new Vector2(-half, 0f), new Vector2(-half, 0.16f), new Vector2(half, 0.16f), new Vector2(half, 0f)), iron);
                Kitbash.Join(d);
                two[i] = Bones.Bend(d, Vector3.forward * -s, -2f, 118f, 2.2f, 0.65f);
            }
            return two;
        }

        /// <summary>One length of limb along +z: a drum at the joint, a machine and its rams for a core, and carved slabs laid round it with the works showing between.</summary>
        void Bone(Transform n, string key, float len, float w, float h, string core)
        {
            Bit(n, "Drum", Foundry.Lathe("sleeper drum" + key, 14, new Vector2(-w * 0.62f, 0f), new Vector2(-w * 0.62f, h * 0.34f), new Vector2(-w * 0.52f, h * 0.5f), new Vector2(w * 0.52f, h * 0.5f), new Vector2(w * 0.62f, h * 0.34f), new Vector2(w * 0.62f, 0f)), iron, Vector3.zero, P(0f, 90f, 0f));
            Of(core, Old * 0.6f).Fill(w * 0.62f, h * 0.66f, len * 0.95f).Put(n, P(0f, 0f, len * 0.5f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(n, "Ram", Foundry.Lathe("sleeper ram" + key, 8, new Vector2(len * 0.1f, 0f), new Vector2(len * 0.1f, w * 0.1f), new Vector2(len * 0.55f, w * 0.1f), new Vector2(len * 0.56f, w * 0.055f), new Vector2(len * 0.95f, w * 0.055f)), iron, P(s * w * 0.24f, -h * 0.4f, 0f));
                // Two slabs a side, the lower lapped under the upper, each carved with one lit line.
                Bit(n, "Slab", Foundry.Hull("sleeper slab a" + key, Rib(len * 0.08f, w * 0.18f, h * 0.7f, w * 0.06f), Rib(len * 0.18f, w * 0.3f, h, w * 0.1f), Rib(len * 0.46f, w * 0.28f, h * 0.92f, w * 0.1f), Rib(len * 0.52f, w * 0.16f, h * 0.7f, w * 0.06f)), pale, P(s * w * 0.42f, 0f, 0f));
                Bit(n, "Slab", Foundry.Hull("sleeper slab b" + key, Rib(len * 0.48f, w * 0.16f, h * 0.7f, w * 0.06f), Rib(len * 0.56f, w * 0.26f, h * 0.86f, w * 0.09f), Rib(len * 0.82f, w * 0.24f, h * 0.76f, w * 0.09f), Rib(len * 0.9f, w * 0.14f, h * 0.55f, w * 0.05f)), stone, P(s * w * 0.4f, 0f, 0f));
                Bit(n, "Rune", MeshKit.Box(P(0.06f, 0.09f, len * 0.22f)), rune, P(s * w * 0.572f, h * 0.18f, len * 0.31f));
                Bit(n, "Rune", MeshKit.Box(P(0.06f, h * 0.3f, 0.09f)), rune, P(s * w * 0.572f, h * 0.04f, len * 0.42f));
                Bit(n, "Boss", Foundry.Lathe("sleeper boss" + key, 6, new Vector2(0f, 0f), new Vector2(0f, h * 0.2f), new Vector2(0.18f, h * 0.15f), new Vector2(0.18f, 0f)), stone, P(s * w * 0.6f, 0f, 0f), P(0f, s * 90f, 0f));
            }
            Bit(n, "Greave", Foundry.Hull("sleeper greave" + key, Rib(len * 0.1f, w * 0.4f, h * 0.16f, 0.05f, -h * 0.04f), Rib(len * 0.24f, w * 0.7f, h * 0.24f, 0.08f), Rib(len * 0.74f, w * 0.6f, h * 0.22f, 0.08f), Rib(len * 0.9f, w * 0.3f, h * 0.12f, 0.04f, -h * 0.06f)), stone, P(0f, h * 0.5f, 0f));
        }

        void Moss(Transform on, int seed, params Vector3[] at)
        {
            var s = new Sculpt();
            for (int k = 0; k < at.Length; k++)
                for (int n = 0; n < 4; n++)
                {
                    float h = Forms.Hash(seed + k, n);
                    s.Lump(at[k] + P((h - 0.5f) * 0.9f, (Forms.Hash(n, k) - 0.5f) * 0.5f, (Forms.Hash(k, n + 5) - 0.5f) * 0.6f), new Vector3(0.24f + 0.3f * h, 0.13f + 0.1f * h, 0.24f), Quaternion.Euler(0f, 0f, h * 90f), 0.22f, 7, 4);
                }
            Forms.Put(on, "Moss", s, moss);
        }

        void BuildTrunk()
        {
            // A starship's hull for a chest, sunk in armour; bellows for a waist; a second hull for the hips.
            Transform c = Along(trunk, "Chest", P(-2.1f, -0.5f), P(-1.05f, 3.4f));
            Of("VoidWhale_Main_Body", Old).Fill(4.2f, 3.5f, 4.7f).Put(c, P(0f, 0f, 2f));
            Of("GalacticLeopard_Main_Hold", Old * 0.75f).Fill(4.8f, 3f, 2.4f).Put(c, P(0f, -0.2f, 2.9f));
            Bit(c, "Breastplate", Foundry.Hull("sleeper breast", Rib(-0.1f, 1.5f, 0.3f, 0.1f), Rib(0.7f, 2.3f, 0.6f, 0.16f), Rib(2.6f, 2.5f, 0.7f, 0.2f), Rib(3.7f, 1.6f, 0.35f, 0.1f)), stone, P(1.05f, 1.75f, 0f), P(0f, 0f, -14f));
            for (int k = 0; k < 4; k++) Bit(c, "Rib slab", Foundry.Hull("sleeper rib" + k, Rib(-1.1f, 0.5f, 0.3f, 0.08f, -0.25f), Rib(-0.4f, 0.72f, 0.44f, 0.12f), Rib(0.9f, 0.66f, 0.4f, 0.12f, -0.1f)), k % 2 == 0 ? pale : stone, P(1.9f - 0.1f * k, 0.9f, 0.3f + 0.82f * k), P(0f, 90f, -26f));
            Kitbash.Join(c);
            Transform w = Along(trunk, "Waist", P(-2.75f, -2.7f), P(-2.1f, -0.3f));
            for (int k = 0; k < 5; k++) Bit(w, "Bellows", Foundry.Lathe("sleeper bellows" + k % 2, 12, new Vector2(-0.24f, 1.1f), new Vector2(0f, 1.55f - 0.12f * (k % 2)), new Vector2(0.24f, 1.1f)), iron, P(0f, 0f, 0.1f + 0.5f * k)).localScale = P(1.15f, 1f, 1f);
            for (int k = 0; k < 4; k++) Of("VoidWhale_Parts_Cylinder", Old * 0.7f).Fill(0.45f, 2.3f, 0.45f).Put(w, Around.At(0.5f + k * 0.72f, 1.5f, 1.15f), P(90f, 0f, 0f));
            Kitbash.Join(w);
            Transform h = Along(trunk, "Hips", P(-3.1f, -4.5f), P(-2.6f, -2.3f));
            Of("VoidWhale_Main_End", Old).Fill(3.6f, 3.3f, 2.9f).Put(h, P(0f, 0f, 1.2f));
            Bit(h, "Hip slab", Foundry.Hull("sleeper hip", Rib(-0.3f, 1.8f, 0.3f, 0.1f), Rib(0.4f, 2.7f, 0.6f, 0.2f), Rib(1.9f, 2.4f, 0.5f, 0.16f), Rib(2.4f, 1.5f, 0.3f, 0.1f)), pale, P(-0.4f, 1.7f, 0f));
            Kitbash.Join(h);
            // The far arm lies under the near one.
            Transform f = Along(trunk, "Far Arm", P(-0.7f, 2.3f, 1.7f), P(2.9f, 1.2f, 1.1f));
            Bone(f, "far", 3.8f, 1.3f, 1.35f, "SpaceExcalibur_Thrusters_Big");
            Kitbash.Join(f);
            // The neck: a dark column, its cables and collar rings.
            Transform n = Along(trunk, "Neck", P(-1.05f, 3.2f, -0.2f), P(0.75f, 3.75f, -0.8f));
            for (int k = 0; k < 4; k++) Bit(n, "Vertebra", Foundry.Lathe("sleeper vertebra", 10, new Vector2(-0.26f, 0.7f), new Vector2(-0.1f, 1.02f), new Vector2(0.14f, 1.02f), new Vector2(0.28f, 0.7f)), iron, P(0f, 0f, 0.15f + 0.52f * k));
            for (int s = -1; s <= 1; s += 2) Of("SpaceSphinx_PipeSec", Old * 0.7f).Fill(0.4f, 0.9f, 2.2f).Put(n, P(s * 0.95f, 0.2f, 0.9f), P(0f, 0f, s * -60f));
            Kitbash.Join(n);
            Moss(trunk, 3, P(-3f, 2.6f, -1.5f), P(-3.9f, 0.2f, -1.4f), P(-3.6f, -2.6f, -1.4f), P(-0.8f, 3.7f, -1.4f), P(-2.4f, -1.6f, -1.6f));
        }

        /// <summary>Eight slabs down its spine, each lapped on the next, over lit machinery. They lift in turn as it moves.</summary>
        void BuildBack()
        {
            Transform works = Pivot(trunk, "Spine", Vector3.zero);
            for (int i = 0; i < Plates; i++)
            {
                float a = Mathf.Lerp(4.15f, 2.52f, i / (Plates - 1f)), big = 1f - 0.035f * Mathf.Abs(i - 4f);
                Quaternion q = Quaternion.LookRotation(P(Mathf.Sin(a), -Mathf.Cos(a)), Around.At(a, 1f));       // toward the head; +y out
                Transform under = Pivot(works, "Vertebra", Around.At(a, 4.05f, -0.2f), q);
                Of("VoidWhale_Parts_Buffer", Old * 0.55f).Fill(2f, 0.9f, 1.05f).Put(under, Vector3.zero, P(0f, 90f, 0f));
                for (int s = -1; s <= 1; s += 2) Bit(under, "Channel", MeshKit.Box(P(0.1f, 0.12f, 0.8f)), rune, P(s * 0.8f, 0.46f, 0f));
                Transform p = Pivot(trunk, "Back Plate", Around.At(a, 4.5f, -0.2f), q * Quaternion.Euler(-7f, 0f, 0f));
                Bit(p, "Slab", Foundry.Hull("sleeper back" + i, Rib(-0.35f, 2.5f * big, 0.24f, 0.08f, -0.1f), Rib(0f, 3.4f * big, 0.46f, 0.16f), Rib(0.8f, 3.7f * big, 0.55f, 0.18f, 0.06f), Rib(1.25f, 3f * big, 0.24f, 0.08f, 0.1f)), i % 2 == 0 ? pale : stone);
                Bit(p, "Crest", Foundry.Hull("sleeper crest" + i, Rib(-0.2f, 0.5f, 0.1f, 0.03f), Rib(0.35f, 0.8f, 0.6f, 0.14f, 0.2f), Rib(1.15f, 0.3f, 0.7f, 0.1f, 0.5f)), stone, P(0f, 0.3f, 0f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Bit(p, "Cheek", Foundry.Hull("sleeper cheek" + i, Rib(-0.1f, 0.5f, 0.2f, 0.06f), Rib(0.8f, 0.7f, 0.26f, 0.08f)), i % 2 == 0 ? stone : pale, P(s * 1.15f * big, 0.34f, 0.1f), P(0f, 0f, s * -9f));
                    Bit(p, "Carving", MeshKit.Box(P(0.09f, 0.07f, 0.7f)), rune, P(s * 0.66f * big, 0.33f, 0.4f));
                }
                Kitbash.Join(p);
                if (i % 3 == 1) Moss(p, i * 7, P(-0.9f, 0.5f, 0.4f), P(0.8f, 0.45f, 0.9f));
                back[i] = Bones.Bend(p, Vector3.right, -46f, 3f, 2.2f, 0.6f);
            }
            Kitbash.Join(works);
        }

        /// <summary>An armoured helm, chin on its chest: brow, cheeks, crest and jaw of cut stone on an old machine, and the visor, two lids shut on a seam of light.</summary>
        void BuildHead()
        {
            Transform turn = Pivot(trunk, "Head", P(1.25f, 3.5f, -1.35f), Quaternion.LookRotation(P(0.42f, -0.36f, -0.83f), P(0.35f, 0.93f, 0f)));
            head = Pivot(turn, "Helm", Vector3.zero);
            Of("StriderOx_Cockpit", Old * 0.7f).Fill(2.3f, 3f, 3.2f).Put(head, P(0f, 0f, -0.2f));
            Bit(head, "Crown", Foundry.Hull("sleeper crown", Rib(-2f, 1.5f, 0.6f, 0.2f, -0.3f), Rib(-0.8f, 2.9f, 1f, 0.35f, 0.1f), Rib(0.9f, 2.7f, 0.85f, 0.3f, 0.05f), Rib(1.75f, 2f, 0.4f, 0.14f, -0.2f)), pale, P(0f, 1.45f, 0f));
            Bit(head, "Brow", Foundry.Hull("sleeper brow", Rib(0f, 3.1f, 0.4f, 0.12f), Rib(0.55f, 2.9f, 0.5f, 0.14f), Rib(1f, 1.6f, 0.26f, 0.08f, -0.12f)), stone, P(0f, 1.1f, 1.2f), P(8f, 0f, 0f));
            Bit(head, "Keel", Foundry.Hull("sleeper keel", Rib(-1.9f, 0.3f, 0.5f, 0.1f, -0.2f), Rib(-0.3f, 0.55f, 0.8f, 0.14f, 0.1f), Rib(1.5f, 0.4f, 0.4f, 0.1f, -0.1f)), stone, P(0f, 2f, 0f));
            Bit(head, "Chin", Foundry.Hull("sleeper chin", Rib(-0.6f, 1.9f, 0.9f, 0.25f, 0.1f), Rib(0.8f, 1.8f, 0.95f, 0.28f), Rib(1.75f, 1.1f, 0.7f, 0.2f, 0.05f), Rib(2.05f, 0.7f, 0.4f, 0.12f, 0.1f)), stone, P(0f, -1.35f, 0f));
            for (int k = -2; k <= 2; k++) Bit(head, "Grille", MeshKit.Box(P(0.09f, 0.5f, 0.12f)), iron, P(k * 0.2f, -1.32f, 2f - 0.06f * Mathf.Abs(k)));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(head, "Cheek", Foundry.Hull("sleeper cheekplate" + s, Rib(-1f, 0.3f, 1.8f, 0.1f), Rib(0.2f, 0.46f, 2.1f, 0.16f), Rib(1.3f, 0.36f, 1.2f, 0.12f, -0.3f), Rib(1.85f, 0.18f, 0.6f, 0.06f, -0.6f)), pale, P(s * 1.42f, -0.35f, 0f), P(0f, s * -7f, 0f));
                Bit(head, "Scar", MeshKit.Box(P(0.06f, 0.08f, 0.9f)), rune, P(s * 1.67f, -0.55f, 0.35f), P(12f, s * -7f, 0f));
                Of("CraizanStar_Armor1", Old).Fill(1.5f, 0.5f, 2.2f).Mirror(s < 0).Put(head, P(s * 1.6f, 0.9f, -0.7f), P(-18f, 0f, s * 74f));
            }
            Bit(head, "Socket", Foundry.Hull("sleeper socket", Rib(0f, 2.7f, 1.7f, 0.3f), Rib(1.15f, 2.3f, 1.5f, 0.3f)), Look.Lit(new Color(0.03f, 0.035f, 0.04f)), P(0f, 0.05f, 0f));
            Kitbash.Join(head);
            Moss(head, 21, P(-0.7f, 2f, -0.7f), P(0.9f, 1.9f, -0.2f));
            for (int k = 0; k < Glims; k++)       // the light behind the visor, in lengths that go one by one
            {
                float a = Mathf.Lerp(-1.02f, 1.02f, k / (Glims - 1f));
                glims[k] = Bit(head, "Glim", MeshKit.Box(P(0.32f, 0.62f, 0.05f)), Look.Glow(Eye, 1.7f), P(Mathf.Sin(a) * 1.36f, 0.12f, 0.55f + Mathf.Cos(a) * 1.02f), P(0f, a * 62f, 0f)).GetComponent<MeshRenderer>();
            }
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;       // upper, lower
                Transform l = Pivot(head, "Visor", P(0f, 0.12f + s * 0.75f, 0.35f));
                Bit(l, "Lid", Foundry.Sheet("sleeper lid" + s, 12, 4, (u, v) =>
                {
                    float a = (u - 0.5f) * 2.5f, lean = 1f - 0.18f * v * v;
                    return P(Mathf.Sin(a) * 1.5f * lean, s * Mathf.Lerp(-0.69f, 0.14f, v), 0.25f + Mathf.Cos(a) * 1.14f * lean);
                }, (u, v) => 0.13f), stone);
                for (int k = -1; k <= 1; k++) Bit(l, "Bar", MeshKit.Box(P(0.13f, 0.62f, 0.13f)), iron, P(Mathf.Sin(k * 0.72f) * 1.5f, s * -0.34f, 0.32f + Mathf.Cos(k * 0.72f) * 1.12f), P(0f, k * 41f, 0f));
                Kitbash.Join(l);
                lids[i] = Bones.Bend(l, Vector3.right * -s, -2f, 42f, 1.6f, 0.75f);
            }
            nod = Bones.Bend(turn, Vector3.right, -34f, 26f, 1.1f, 0.8f);
        }

        Skeleton.Limb Leg(Transform on, string which, Vector3 hip, Vector3 ankle)
        {
            Transform thigh = Pivot(on, which + " Thigh", hip), shin = Pivot(thigh, "Shin", P(0f, 0f, 5.5f)), foot = Pivot(shin, "Foot", P(0f, 0f, 4.5f));
            Bone(thigh, "thigh", 5.5f, 1.85f, 2.3f, "VoidWhale_Parts_Arm");
            Bone(shin, "shin", 4.5f, 1.6f, 1.75f, "SpaceExcalibur_Thrusters_Big");
            Bit(shin, "Kneecap", Foundry.Hull("sleeper kneecap", Rib(-0.9f, 1f, 0.4f, 0.14f, -0.3f), Rib(0f, 1.8f, 0.8f, 0.25f), Rib(0.9f, 1.3f, 0.5f, 0.16f, -0.2f)), pale, P(0f, 1.05f, 0f));
            Bit(foot, "Sole", Foundry.Hull("sleeper sole", Rib(-1f, 1.3f, 0.9f, 0.25f), Rib(0.3f, 1.7f, 1.1f, 0.3f), Rib(1.4f, 1.9f, 0.7f, 0.2f, -0.12f), Rib(2.3f, 1.6f, 0.35f, 0.1f, -0.24f)), stone, P(0f, 0f, 0.15f), P(-90f, 180f, 0f));
            for (int k = -1; k <= 1; k++) Bit(foot, "Toe", Foundry.Hull("sleeper toe", Rib(0f, 0.5f, 0.5f, 0.12f), Rib(0.9f, 0.3f, 0.26f, 0.08f, -0.1f)), pale, P(k * 0.55f, 2f, 0.25f), P(-90f, 180f, 0f));
            Kitbash.Join(foot); Kitbash.Join(shin, foot); Kitbash.Join(thigh, shin);
            Skeleton.Limb l = Bones.Arm(thigh, shin, foot, 0.9f, 0.8f);
            l.Elbow = P(0.4f, 0.92f, 0f);
            l.Reach = ankle;
            return l;
        }

        void BuildArm(Transform on)
        {
            Transform cap = Pivot(on, "Pauldron", P(-1.5f, 2.5f, -2.1f), Quaternion.LookRotation(P(-0.5f, 0.86f), Vector3.back));
            Of("CraizanStar_Armor2", Old).Fill(3.6f, 1.2f, 3.2f).Put(cap, P(0f, 0.75f, 0.1f));
            for (int k = 0; k < 3; k++) Bit(cap, "Lame", Foundry.Hull("sleeper lame" + k, Rib(-0.7f, 2.4f - 0.3f * k, 0.3f, 0.1f, -0.2f), Rib(0f, 2.9f - 0.35f * k, 0.5f, 0.16f), Rib(0.7f, 2.3f - 0.3f * k, 0.26f, 0.08f, -0.1f)), k % 2 == 0 ? pale : stone, P(0f, 1.05f + 0.16f * k, -0.75f + 0.75f * k), P(-10f, 0f, 0f));
            Bit(cap, "Sigil", Foundry.Lathe("sleeper sigil", 6, new Vector2(0f, 0.4f), new Vector2(0.06f, 0.5f), new Vector2(0f, 0.6f)), rune, P(0f, 1.62f, 0.75f), P(-100f, 0f, 0f));
            Kitbash.Join(cap);
            Moss(cap, 33, P(-0.8f, 1.35f, -0.5f), P(0.9f, 1.3f, 0.2f));
            pauldron = Bones.Bend(cap, Vector3.forward, -40f, 40f, 1.5f, 0.7f);

            Transform upper = Pivot(on, "Upper Arm", P(-1.5f, 2.4f, -2.3f)), fore = Pivot(upper, "Forearm", P(0f, 0f, 3.5f)), hand = Pivot(fore, "Hand", P(0f, 0f, 3.4f));
            Bone(upper, "upper", 3.5f, 1.35f, 1.5f, "SpaceExcalibur_Thrusters_Big");
            Bone(fore, "fore", 3.4f, 1.45f, 1.55f, "StriderOx_Core");
            Bit(hand, "Palm", Foundry.Hull("sleeper palm", Rib(-0.2f, 0.9f, 0.8f, 0.2f), Rib(0.5f, 1.7f, 0.75f, 0.2f), Rib(1.2f, 1.8f, 0.6f, 0.16f)), stone);
            Bit(hand, "Back", Foundry.Hull("sleeper back of hand", Rib(0f, 0.8f, 0.2f, 0.06f), Rib(0.5f, 1.3f, 0.3f, 0.1f), Rib(1.15f, 1.3f, 0.2f, 0.06f)), pale, P(0f, -0.45f, 0f));
            var fingers = new Transform[5];
            for (int k = 0; k < 5; k++)
            {
                bool thumb = k == 4;
                Transform a = fingers[k] = Pivot(hand, "Finger", thumb ? P(0.85f, 0.15f, 0.3f) : P((k - 1.5f) * 0.46f, 0f, 1.2f), Quaternion.Euler(0f, thumb ? 48f : (k - 1.5f) * 5f, 0f)), b = Pivot(a, "Tip", P(0f, 0f, 0.95f));
                Bit(a, "Joint", MeshKit.Prism(8, 0.24f, 0.42f), iron, Vector3.zero, P(0f, 90f, 0f));
                Bit(a, "Shell", Foundry.Hull("sleeper finger", Rib(0.05f, 0.34f, 0.4f, 0.08f), Rib(0.5f, 0.42f, 0.46f, 0.1f), Rib(0.86f, 0.32f, 0.36f, 0.08f)), pale);
                Bit(b, "Joint", MeshKit.Prism(8, 0.2f, 0.36f), iron, Vector3.zero, P(0f, 90f, 0f));
                Bit(b, "Shell", Foundry.Hull("sleeper fingertip", Rib(0.05f, 0.32f, 0.36f, 0.08f), Rib(0.45f, 0.36f, 0.38f, 0.08f), Rib(0.95f, 0.16f, 0.16f, 0.04f, 0.06f)), stone);
                Kitbash.Join(b); Kitbash.Join(a, b);
                knuckles[k] = Bones.Bend(a, Vector3.right, -80f, 20f, 2.4f, 0.7f);
                knuckles[k + 5] = Bones.Bend(b, Vector3.right, -80f, 8f, 2.2f, 0.7f);
            }
            Kitbash.Join(hand, fingers); Kitbash.Join(fore, hand); Kitbash.Join(upper, fore);
            arm = Bones.Arm(upper, fore, hand, 1.5f, 0.75f);
            arm.Elbow = P(-0.35f, -0.92f, -0.2f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            Scree loose = Scree.Fall(G, down, Halved ? 6 : 5, 1.5f);
            yield return Wait(2.1f);
            int turns = Halved ? 2 : 1;
            for (int i = 0; i < turns; i++)
            {
                // Which way it stirs is which way it will go. Halved, the second time it goes right over.
                float turn = (Random.value < 0.5f ? 1f : -1f) * (i == 1 ? Mathf.PI : Mathf.PI * 0.5f);
                AudioHub.I.Play(Sfx.Warning, 0.6f, 0.45f);
                loose.Tip(turn, 1.15f, TurnTime);
                yield return TurnOver(turn, 1.15f);
                gap.Show(Halved ? 3.1f : 4.6f);
                yield return Wait(0.5f);
                for (int k = 0; k < (Halved ? 1 : 2); k++) { float at = Time.time; yield return Toss(); yield return Wait((Halved ? 1.2f : 1.7f) - (Time.time - at)); }
            }
            loose.Clear();
            yield return Wait(0.9f);
        }

        /// <summary>It gropes behind it for a loose boulder and slings it at whatever is stinging it, without waking.</summary>
        IEnumerator Toss()
        {
            toss.Go();
            while (!toss.Landed && toss.Busy) yield return null;
            curl.Kick(P(0f, 0f, 1f), P(-14f, 0f, -10f));
            Hurl(G.Player.Angle, Dark, 0.9f, 10f);
        }

        /// <summary>The hand comes off the knee and is set down on the side it will go to; it draws in, shoves, goes over all at once, and
        /// curls up again.</summary>
        IEnumerator TurnOver(float turn, float warn)
        {
            side = Mathf.Sign(turn);
            for (float t = 0f; t < warn; t += Time.deltaTime) { heave = Tunnel.EaseInOut(t / warn * 1.25f); stir = -side * 7f * Tunnel.EaseInOut(t / warn); wide = 0.16f * heave; yield return null; }
            float from = rolled, spin = Spin;
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.4f);
            foreach (Skeleton.Hinge p in back) p.Kick(-160f);
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / TurnTime;
                float e = Tunnel.EaseInOut(t);
                rolled = from + turn * Mathf.Rad2Deg * e;
                Spin = Tunnel.Wrap(spin - turn * 0.8f * e);           // over it goes, further than the world does
                stir = side * 9f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) - side * 7f * (1f - e);
                heave = 1f - Tunnel.EaseInOut((t - 0.55f) / 0.45f);
                Tilt();
                Juice.I.Shake(0.05f);
                yield return null;
            }
            wide = 0f; heave = 0f; stir = 0f;
            down = Tunnel.Wrap(down + turn);
            curl.Kick(P(0f, -2.5f, 0f), P(0f, 0f, -side * 40f));
            Juice.I.Shake(0.5f);
            AudioHub.I.Play(Sfx.Boom, 0.8f, 0.4f);
        }

        void Tilt() { if (Railscape.I != null) Railscape.I.SpinDeg = rolled; }

        protected override void OnPartDestroyed(Part p)
        {
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.5f);
            foreach (Skeleton.Hinge c in collar) { c.Limp = true; c.Droop = 74f; }
            nod.Kick(-120f);
        }

        /// <summary>Half gone: the light behind its visor turns, and two slabs come off its back.</summary>
        protected override void OnHalved()
        {
            foreach (MeshRenderer g in glims) g.sharedMaterial = Look.Glow(new Color(1f, 0.68f, 0.14f), 1.9f);
            for (int i = 2; i < 6; i += 3) { Effects.I.Debris(back[i].T.position, Rock, 6, 1.2f); Bones.Shed(back[i].T, back[i].T.up * 4f + Vector3.back * 3f); }
        }

        protected override void Pose(float dt)
        {
            toss.Tick(dt);
            bool fights = State == St.Fight;
            CoreOpen = fights && !nape.Alive && gap.Open(Core);
            Core.T.gameObject.SetActive(fights && !nape.Alive);
            Around.Fade(backlight, CurrentZ - Z);
            float air = Breath(FightTime, State == St.Dying ? 9f : 5.2f);
            curl.Lean = P(0f, 0f, stir + lying);
            foreach (Skeleton.Hinge c in collar) if (!c.Limp) c.Aim = fights && gap.Open(nape) ? 104f : 0f;
            foreach (Skeleton.Hinge c in hatch) c.Aim = CoreOpen ? 108f : 0f;
            for (int i = 0; i < Plates; i++)       // the breath goes up its spine, slab by slab; so does the shove
                back[i].Aim = -5f * Breath(FightTime - 0.12f * i, 5.2f) - 34f * heave * Mathf.Clamp01(1.6f - 0.12f * i);
            nod.Aim = 3f * air + 15f * heave + toss.Mix(0f, -8f, 9f);
            foreach (Skeleton.Hinge l in lids) l.Aim = wide * 40f;
            Vector3 rest = P(3f, 0.55f - 0.1f * air, -3f), plant = side > 0f ? P(4.9f, 2.6f, -3f) : P(4.4f, -3.2f, -3.4f);
            arm.Reach = toss.Mix(Vector3.Lerp(rest, plant, heave), P(-1.2f, 6.4f, -3.4f), P(4.4f, 2.4f, -5.4f));
            arm.Wrist = P(toss.Mix(-24f - 20f * heave, 30f, -40f), 0f, 0f);
            pauldron.Aim = toss.Mix(-4f * heave, 22f, -14f);
            near.Reach = P(1.4f, -4.9f, -1.7f) + P(0.9f, -0.35f, -0.2f) * heave + P(0f, 0.06f, 0f) * air;
            far.Reach = P(2.2f, -4.3f, 1.3f) + P(1.1f, 0.2f, 0f) * heave;
            for (int k = 0; k < 5; k++)
            {
                float shut = toss.Mix(Mathf.Lerp(-34f - 3f * k, -8f, heave), -58f, 6f);
                knuckles[k].Aim = shut; knuckles[k + 5].Aim = shut * 0.9f;
            }
        }

        /// <summary>The visor lights from end to end and opens; one long look sweeps the lane, and it goes dark. The tunnel turns back the
        /// right way up, and the stones settle over it.</summary>
        protected override IEnumerator Die()
        {
            Material cold = Look.Lit(new Color(0.08f, 0.1f, 0.105f)), lit = Look.Glow(Eye, 2.8f), dim = Look.Glow(Eye, 0.5f);
            foreach (MeshRenderer g in glims) g.sharedMaterial = cold;
            float from = rolled, home = Mathf.Round(rolled / 360f) * 360f;
            yield return Wait(0.35f);
            for (int k = 0; k < Glims; k++) { glims[k].sharedMaterial = lit; if (k % 2 == 0) AudioHub.I.Play(Sfx.Ping, 0.4f, 0.4f + 0.03f * k); yield return Wait(0.06f); }
            beam = MeshKit.Child(transform, "Look", Look.HaloCard, Look.Halo(Eye, 0.9f), Vector3.zero, Vector3.zero).transform;
            Transform glare = MeshKit.Child(transform, "Glare", Look.HaloCard, Look.Halo(Eye, 1.3f), Vector3.zero, Vector3.zero, 7f).transform;
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.3f);
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 1.7f), on = Mathf.Clamp01(t * 6f) * Mathf.Clamp01((1.7f - t) * 5f), a = Mathf.Lerp(2.5f, -0.9f, e);
                wide = 0.95f * Tunnel.EaseOut(t / 0.4f);
                Vector3 at = head.position + head.forward * 2f;
                glare.position = at; glare.localScale = Vector3.one * 7f * on;
                beam.SetPositionAndRotation(at + Around.At(a, 17f, -3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                beam.localScale = P(40f, 4.6f * on, 1f);
                yield return null;
            }
            beam.gameObject.SetActive(false); glare.gameObject.SetActive(false);
            for (int k = 0; k < Glims; k++) { glims[k].sharedMaterial = dim; yield return Wait(0.045f); glims[k].sharedMaterial = cold; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.2f)
            {
                float e = Tunnel.EaseInOut(t);
                rolled = Mathf.Lerp(from, home, e);
                Tilt();
                wide = Mathf.Lerp(0.95f, 0f, e * 1.3f);
                lying = 24f * e;
                BodyAngle = -Mathf.PI * 0.5f; BodyOut = 0.35f * e;
                if (t > 0.4f) { arm.Limp = true; pauldron.Limp = true; }
                yield return null;
            }
            rolled = home; Level();
            // Settling: dust, and it is only a heap of stones again.
            for (int i = 0; i < 9; i++)
            {
                Effects.I.Debris(CentrePos + new Vector3(Random.Range(-0.8f, 0.8f) * R, -R * 0.6f, -2f), Rock, 4, 1.2f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, Random.Range(0.25f, 0.4f));
                Juice.I.Shake(0.12f);
                yield return Wait(0.16f);
            }
            backlight.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.3f);
            Breakup.I.Wreck(Hull, CentrePos, new Vector3(0f, -2.5f, 3f), 0.55f, 2.4f, 0f, 110, 0f);          // cold stone: it comes apart and drifts off among the rest
            HideAll();
            yield return Wait(1.6f);
        }

        /// <summary>The camera back to its own count of turns, with nothing to unwind.</summary>
        void Level()
        {
            if (Railscape.I == null) return;
            float whole = Mathf.Round(Railscape.I.SpinDeg / 360f) * 360f;
            if (Juice.I != null) Juice.I.ShiftRoll(whole);
            Railscape.I.SpinDeg = 0f;
            rolled = 0f;
        }

        void OnDestroy() { if (rolled != 0f) Level(); }
    }

    /// <summary>
    /// The Sleeper's boulders: a heap lying in the bottom of the ring. When the tunnel tips they shiver towards the side
    /// they will go, then roll round to the new bottom; tipped right over, they go both ways at once, and only the place
    /// they came from is clear. Solid.
    /// </summary>
    public sealed class Scree : Standing
    {
        const float Size = 0.17f, Space = 0.33f;
        readonly List<Transform> rocks = new List<Transform>();
        readonly List<Transform> hot = new List<Transform>();
        float bottom, turn, tipAt = float.MaxValue, stir, roll;
        bool rumbled;

        public static Scree Fall(Game g, float bottom, int count, float warn)
        {
            Scree s = New<Scree>(g.HazardRoot, "Scree", warn, 40f, true);
            s.bottom = bottom;
            for (int i = 0; i < count; i++)
            {
                Transform t = new GameObject("Boulder").transform;
                t.SetParent(s.transform, false);
                MeshKit.Child(t, "Rock", MeshKit.Ico(Size, 1, 0.16f, i % 6), Skins.Grown(Surface.Rock, i % 2 == 0 ? new Color(0.5f, 0.45f, 0.52f) : new Color(0.38f, 0.34f, 0.42f), 0.36f, 0.08f), Vector3.zero, Vector3.zero);
                for (int k = 0; k < 3; k++) MeshKit.Child(t, "Moss", MeshKit.Ico(Size * 0.34f, 1, 0.3f, k), Look.Lit(new Color(0.58f, 0.68f, 0.54f), 0.04f), Around.At(k * 2.1f, Size * 0.86f, -0.05f), Vector3.zero);
                s.rocks.Add(t);
                Transform rim = new GameObject("Rim").transform;          // heat round its edge, broken where the rock is broken
                rim.SetParent(s.transform, false);
                for (int k = 0; k < 4; k++) MeshKit.Child(rim, "Heat", MeshKit.Arc(Size * 1.0f, Size * 1.1f, k * 1.571f + i, 0.9f + 0.4f * Forms.Hash(i, k), 7, 0.04f), Look.Glow(new Color(1f, 0.26f, 0.06f), 2.2f), Vector3.zero, Vector3.zero);
                s.hot.Add(rim);
            }
            s.Draw(0f);
            g.AddHazard(s);
            return s;
        }

        /// <summary>The tunnel will turn by this much: a stir for so long, then they roll for so long.</summary>
        public void Tip(float by, float stirFor, float rollFor)
        {
            bottom = Tunnel.Wrap(bottom + (tipAt < float.MaxValue ? turn : 0f));
            turn = by; stir = stirFor; roll = rollFor; tipAt = Age; rumbled = false;
        }

        public void Clear() => Hold = Mathf.Min(Hold, Age - WarnTime);

        float AngleOf(int i, float at)
        {
            float off = (i - (rocks.Count - 1) * 0.5f) * Space, t = at - tipAt;
            if (tipAt == float.MaxValue || t <= 0f) return bottom + off;
            bool over = Mathf.Abs(turn) > 2f;
            float way = over ? (off >= 0f ? 1f : -1f) : Mathf.Sign(turn);
            if (t < stir) return bottom + off + way * 0.05f * (0.5f - 0.5f * Mathf.Cos(t * 16f)) * Mathf.Clamp01(t * 2f);
            // The nearest to the new bottom go first; they run a little past it and back.
            float late = 0.12f * (over ? (rocks.Count - 1) * 0.5f - Mathf.Abs(off / Space) : way > 0f ? rocks.Count - 1 - i : i) * 0.5f;
            float u = Mathf.Clamp01((t - stir - late) / (roll * (over ? 1.25f : 1f)));
            float gone = Tunnel.EaseInOut(u) + 0.05f * Mathf.Sin(u * Mathf.PI * 2f) * u;
            // Right over, each half ends the other way about, so that they meet in a heap and not on top of each other.
            float sweep = over ? way * (Mathf.PI - Mathf.Abs(off) * 2f) : Mathf.Abs(turn) * way;
            return bottom + off + sweep * gone;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            for (int i = 0; i < rocks.Count; i++)
            {
                float a = AngleOf(i, at);
                if (Vector2.Distance(p, new Vector2(Mathf.Cos(a), Mathf.Sin(a))) < Size + hull) return true;
            }
            return false;
        }

        protected override void Draw(float dt)
        {
            float k = Warned01, z = Left01 > 0f ? -14f * Left01 * Left01 : 110f * (1f - k * k);
            transform.localPosition = new Vector3(0f, 0f, z);
            transform.localScale = Vector3.one * Tunnel.ConeRadius(Mathf.Max(0f, z));
            bool going = tipAt < float.MaxValue && Age > tipAt + stir;
            if (going && !rumbled) { rumbled = true; AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.6f); }
            for (int i = 0; i < rocks.Count; i++)
            {
                float a = AngleOf(i, Age);
                rocks[i].localPosition = hot[i].localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                rocks[i].localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg * (1f - 1f / Size));
                if (going && Age < tipAt + stir + roll && Random.value < 0.2f) Effects.I.Sparks(rocks[i].position * 1.12f, new Color(1f, 0.75f, 0.5f), 1);
            }
        }
    }

    /// <summary>One of the Shoal's drones (RSG-T201): a slab of real wedge hull with a pair of swept blades on it, one unit long, its nose along +x
    /// and its flat to you. The edge that cuts is what lights. All of them share two meshes.</summary>
    static class Drone
    {
        static Material slate, cold;
        static readonly Material[] steels = new Material[4];          // dark, and no two neighbours quite alike

        public static (Transform t, MeshRenderer body, MeshRenderer trim) Make(Transform on, int i, ref Mesh hull)
        {
            if (steels[0] == null)
            {
                var tones = new[] { new Color(0.17f, 0.21f, 0.3f), new Color(0.24f, 0.27f, 0.34f), new Color(0.12f, 0.145f, 0.21f), new Color(0.2f, 0.19f, 0.28f) };
                for (int k = 0; k < steels.Length; k++) steels[k] = Skins.Of(Surface.Plate, tones[k], 0.7f, 0.06f);
            }
            Material steel = Steel(i);
            slate ??= Skins.Of(Surface.Plate, new Color(0.17f, 0.12f, 0.13f), 0.9f, 0.07f);
            cold ??= Look.Lit(new Color(0.24f, 0.25f, 0.3f));
            Transform t = Smith.Node(on, "Drone");
            if (hull == null)
            {
                Transform made = Smith.Node(t, "Pattern");
                Of("MeteorMantis_Cockpit_Base", steel).Fill(0.26f, 0.11f, 0.92f).Put(made, P(0.03f, 0f, -0.05f), Quaternion.LookRotation(Vector3.left, Vector3.back).eulerAngles);
                for (int s = -1; s <= 1; s += 2)
                {
                    Bit(made, "Blade", Forms.Loft(new Sculpt(), new[] { new[] { P(0.3f, s * 0.05f, -0.03f), P(-0.28f, s * 0.05f, -0.03f), P(-0.28f, s * 0.05f, 0.03f), P(0.3f, s * 0.05f, 0.03f) }, new[] { P(-0.1f, s * 0.26f, -0.02f), P(-0.4f, s * 0.24f, -0.02f), P(-0.4f, s * 0.24f, 0.02f), P(-0.1f, s * 0.26f, 0.02f) }, new[] { P(-0.42f, s * 0.41f, -0.005f), P(-0.56f, s * 0.4f, -0.005f), P(-0.56f, s * 0.4f, 0.005f), P(-0.42f, s * 0.41f, 0.005f) } }).Done("drone blade"), steel);
                    Bit(made, "Barb", MeshKit.Octa(0.16f, 0.025f, 0.03f), steel, P(0.42f, s * 0.1f, 0f), P(0f, 0f, s * -14f));
                }
                Bit(made, "Engine", MeshKit.Box(P(0.14f, 0.2f, 0.12f)), steel, P(-0.42f, 0f, 0f));
                Kitbash.Join(made);
                hull = made.GetComponentInChildren<MeshFilter>().sharedMesh;
                made.gameObject.SetActive(false);
            }
            MeshRenderer body = Bit(t, "Hull", hull, steel).GetComponent<MeshRenderer>();
            MeshRenderer trim = Bit(t, "Edge", Edge(), Look.Glow(new Color(0.62f, 0.76f, 1f), 1.25f)).GetComponent<MeshRenderer>();
            return (t, body, trim);
        }

        static Material Steel(int i) => steels[(i * 7 + i / 5) % steels.Length];

        static Mesh Edge() => MeshKit.Keep("drone edge", () =>
        {
            var s = new Sculpt();
            for (int e = -1; e <= 1; e += 2) s.Beam(P(0.31f, e * 0.06f, -0.035f), P(-0.1f, e * 0.27f, -0.03f), 0.045f).Beam(P(-0.1f, e * 0.27f, -0.03f), P(-0.43f, e * 0.415f, -0.01f), 0.036f);
            s.Box(P(-0.5f, 0f, 0f), P(0.03f, 0.15f, 0.07f));
            return s.Done("drone edge");
        });

        public static void Harden(int i, MeshRenderer body, MeshRenderer trim, bool hard)
        {
            body.sharedMaterial = hard ? slate : Steel(i);
            trim.sharedMaterial = hard ? Look.Glow(Flake.Hot, 2.4f) : Look.Glow(new Color(0.62f, 0.76f, 1f), 1.25f);
        }

        /// <summary>Whatever was driving it has stopped.</summary>
        public static void GoCold(MeshRenderer body, MeshRenderer trim) { body.sharedMaterial = cold; trim.sharedMaterial = Look.Lit(new Color(0.12f, 0.12f, 0.15f)); }
    }

    /// <summary>
    /// Stage 34: three hundred blade drones and the one ship that thinks for them (rebuilt in RSG-T201). Locked together as a raptor they strike
    /// where you are; as a dart they fly through your side of the ring; as a folded blade they lie right across the tunnel and turn. Between
    /// shapes they only wheel round it in three schools, off to one side, and it has to open the shutters over its red reactor to call them in.
    /// </summary>
    public sealed class Shoal : KitBoss
    {
        const int Count = 300, Talon = 45;          // the last of them are the leg that strikes
        enum Shape { Loose, Raptor, Dart, Blade }
        // Drones: where each was, how late it starts, and its place in its school.
        sealed class Leaf { public Transform T; public MeshRenderer Body, Trim; public Vector3 From; public float Late, Phase, Reach; public bool Hard; public Vector3 Out; }

        readonly List<Leaf> leaves = new List<Leaf>();
        readonly Vector3[] spots = new Vector3[Count];         // the shape, about the body's middle, in world units
        readonly float[] slant = new float[Count], girth = new float[Count];
        Shape shape = Shape.Loose;
        Timed node;
        float folded = 1f, stab, stabAt, face, foldTime = 0.9f;
        BladeSweep blade;
        const float Ship = 0.9f;
        readonly Skeleton.Hinge[] claws = new Skeleton.Hinge[6], shutters = new Skeleton.Hinge[2], wings = new Skeleton.Hinge[2];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        readonly Transform[] muzzles = new Transform[2];
        Transform backlight;
        Skeleton.Spring bank;
        Quaternion course;
        Transform glare;
        float opened, deep = -2.4f;
        bool flying, set;

        protected override float Uptime => 0.235f;
        protected override float Grade => 0.3f;
        protected override float BodyDepth => 3f;

        protected override void Build()
        {
            if (!Haze.On) Haze.Over(G, Haze.Ink, 24f, 150f, Biomes.Owned(34) ? 0f : 0.85f);
            Body.Radius = R * 0.34f;
            backlight = Around.Backlight(Hull, new Color(0.32f, 0.42f, 0.95f), 0.6f, R * 4f);
            Transform flock = NewNode("Flock");
            Mesh hull = null;
            for (int i = 0; i < Count; i++)
            {
                var (t, body, trim) = Drone.Make(flock, i, ref hull);
                leaves.Add(new Leaf { T = t, Body = body, Trim = trim, Late = 0.4f * Forms.Hash(i % 60), Phase = i * Tunnel.TwoPi / Count + 0.05f * Forms.Hash(i, 2), Reach = 0.6f + 0.21f * (i % 3) + 0.05f * (i / 3 % 4 - 1.5f) });
            }
            Heart("Node", 100, Flake.Node, 0.34f, -2.4f);
            // The fire itself, small and deep, and three rings of it round that, tipped the way the deck lies.
            Transform fire = Pivot(Core.T, "Coils", Vector3.zero, Quaternion.LookRotation(Vector3.down, Vector3.forward));
            for (int k = 0; k < 3; k++) Lamp(fire, Foundry.Lathe("shoal coil" + k, 16, new Vector2(-0.05f, 0.46f + 0.17f * k), new Vector2(-0.09f, 0.5f + 0.17f * k), new Vector2(-0.05f, 0.54f + 0.17f * k)), P(0f, 0f, 0.18f - 0.08f * k));
            glare = MeshKit.Child(fire, "Glare", Look.HaloCard, Look.Halo(Flake.Node, 0.5f), P(0f, 0f, -0.75f), Vector3.zero, 4.4f).transform;
            BuildCommand();
            Guard(node = new Timed(1f), Core);
        }

        static readonly Vector3 Seat = new Vector3(0f, 1.05f, -0.55f);          // where on her back the reactor sits

        static readonly Vector3 Aft = new Vector3(0f, 180f, 0f);
        /// <summary>A wing stood on its root, turned bow for stern, then laid over by this much.</summary>
        static Vector3 Tilt(float degrees) => (Quaternion.Euler(0f, 0f, degrees) * Quaternion.Euler(Aft)).eulerAngles;

        /// <summary>The ship all of them answer to: one long-nosed gunship, whole and plain to see, with too much bolted on. Her wings swing back to
        /// fly; behind the cockpit a reactor stands in an armoured housing under two shutters; and six clawed arms stand up round it, spread
        /// when it is bare and drawn half in when it is not. She is built nose to +z, deck up, about the reactor.</summary>
        void BuildCommand()
        {
            Material plate = Skins.Of(Surface.Plate, new Color(0.17f, 0.2f, 0.27f), 2.4f, 0.05f), dark = Skins.Of(Surface.Plate, new Color(0.07f, 0.08f, 0.105f), 1.1f, 0.03f), edge = Skins.Of(Surface.Plate, new Color(0.36f, 0.4f, 0.48f), 1f, 0.05f);
            Color tint = new Color(0.92f, 1f, 1.2f), iron = new Color(0.6f, 0.66f, 0.8f);
            Material rim = Look.Glow(new Color(0.45f, 0.62f, 1f), 1.2f), lamp = Look.Glow(new Color(0.75f, 0.85f, 1f), 1.6f);
            Transform s = Pivot(Core.T, "Command Ship", -Seat * Ship);
            s.localScale = Vector3.one * Ship;
            Of("HyperFalcon_Core", tint).Fill(3.6f, 1.7f, 9f).Put(s, P(0f, 0f, 0.4f), Aft);          // these parts are made bow to -z
            Of("HyperFalcon_Cockpit", iron).Fill(0.95f, 0.6f, 2.3f).Put(s, P(0f, 0.55f, 1.6f), Aft);
            Of("HyperFalcon_Support", iron).Fill(1.5f, 1.5f, 2.6f).Put(s, P(0f, 0.25f, -2.6f));
            var moving = new List<Transform>();
            for (int k = 0; k < 2; k++)
            {
                float x = k * 2 - 1;
                Of("HyperFalcon_Engine", tint).Fill(1.35f, 1.8f, 3.6f).Mirror(x < 0f).Put(s, P(x * 1.95f, 0f, -1.7f), Aft);
                Of("HyperFalcon_Exhaust", iron).Fill(1.2f, 1.15f, 2f).Mirror(x < 0f).Put(s, P(x * 1.95f, 0f, -3.7f));
                Of("LightFox_Engine1", iron).Fill(0.6f, 0.6f, 2.4f).Put(s, P(x * 0.55f, 0.55f, -3.4f), P(0f, 180f, 0f));
                moving.Add(Exhaust.Make(s, 0.4f, 2.2f, new Color(0.25f, 0.5f, 1f), P(x * 1.95f, 0f, -4.65f), Quaternion.identity));
                moving.Add(Exhaust.Make(s, 0.2f, 1.2f, new Color(0.25f, 0.5f, 1f), P(x * 0.55f, 0.55f, -4.55f), Quaternion.identity));
                Bit(s, "Chine", Foundry.Rod("shoal chine" + x, 4, 0.045f, 0.03f, P(x * 1.72f, 0.12f, -1.6f), P(x * 1.1f, 0.1f, 1.4f), P(x * 0.3f, 0.02f, 4.5f)), rim);
                Bit(s, "Pod Edge", Foundry.Rod("shoal pod edge" + x, 4, 0.04f, 0.04f, P(x * 2.62f, 0.55f, -3.2f), P(x * 2.62f, 0.5f, -0.2f)), rim);
                Of("HyperFalcon_Wing_2", tint).Fill(0.2f, 2f, 2.1f).Pivot(0f, -1f, 0f).Put(s, P(x * 1.5f, 0.75f, -2.9f), Tilt(x * -24f));       // twin tails
                Of("GalaxyRaptor_Wing2", iron).Fill(0.16f, 1.1f, 2f).Pivot(0f, -1f, 0f).Put(s, P(x * 0.6f, 0.1f, 2.4f), Tilt(x * -100f));       // foreplanes
                Bit(s, "Running Light", MeshKit.Octa(0.08f, 0.08f, 0.2f), lamp, P(x * 0.42f, 0.3f, 3.3f));

                Transform wing = Pivot(s, "Wing", P(x * 2.3f, 0f, -1.2f));
                Of("LightFox_Wing_1", tint).Fill(0.3f, 3.3f, 2.9f).Pivot(0f, -1f, 0f).Put(wing, Vector3.zero, Tilt(x * -94f));
                Bit(wing, "Leading Edge", Foundry.Rod("shoal wing edge" + x, 4, 0.045f, 0.03f, P(x * 0.5f, 0.06f, 1.35f), P(x * 3.1f, -0.1f, 0.2f)), rim);
                Of("MeteorMantis_Arm", iron).Fill(0.7f, 0.7f, 2.3f).Put(wing, P(x * 0.35f, 0f, 0.1f));
                Of("LightFox_Weapon", iron).Fill(0.36f, 0.36f, 3.2f).Put(wing, P(x * 2.1f, -0.25f, 0.9f), Aft);
                Bit(wing, "Tip Light", MeshKit.Octa(0.07f, 0.07f, 0.3f), lamp, P(x * 3.25f, -0.2f, -0.6f));
                Kitbash.Join(wing);
                wings[k] = Bones.Bend(wing, Vector3.up * x, -10f, 75f, 1.5f, 0.85f);
                moving.Add(wing);
            }
            // The reactor's housing: a thick collar on a plinth, eight clamps over its lip, and dark vanes across the fire.
            Transform h = Pivot(s, "Housing", Seat, Quaternion.LookRotation(Vector3.down, Vector3.forward));       // its -z is straight up off the deck
            Bit(h, "Collar", Foundry.Lathe("shoal collar", 16, new Vector2(0.95f, 1.75f), new Vector2(0.25f, 1.5f), new Vector2(-0.2f, 1.42f), new Vector2(-0.34f, 1.25f), new Vector2(-0.3f, 1.02f), new Vector2(0.15f, 0.95f), new Vector2(0.45f, 0.8f), new Vector2(0.5f, 0f)), dark);
            for (int k = 0; k < 8; k++)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / 8f;
                Bit(h, "Clamp", Foundry.Rod("shoal clamp" + k, 4, 0.2f, 0.13f, Around.At(a, 1.72f, 0.5f), Around.At(a, 1.6f, -0.2f), Around.At(a, 1.28f, -0.48f), Around.At(a, 0.95f, -0.38f)), k % 2 == 0 ? plate : edge);
                Bit(h, "Vane", Foundry.Rod("shoal vane" + k, 4, 0.075f, 0.05f, Around.At(a, 1.05f, -0.22f), Around.At(a + 0.25f, 0.72f, -0.4f), Around.At(a + 0.5f, 0.46f, -0.45f)), dark);
            }
            Bit(h, "Hub", Foundry.Lathe("shoal hub", 12, new Vector2(-0.42f, 0.36f), new Vector2(-0.52f, 0.42f), new Vector2(-0.52f, 0.5f), new Vector2(-0.4f, 0.52f)), dark);
            Kitbash.Join(h);
            moving.Add(h);
            for (int k = 0; k < 2; k++)
            {
                float x = k * 2 - 1;
                Transform d = Pivot(h, "Shutter", P(x * 1.42f, 0f, -0.36f));
                Bit(d, "Leaf", Foundry.Sheet("shoal shutter" + x, 8, 6, (u, v) =>
                {
                    float y = (u * 2f - 1f) * 1.34f, wide = Mathf.Sqrt(Mathf.Max(0f, 1.42f * 1.42f - y * y)), far = Mathf.Lerp(wide, 0.02f, v);
                    return P(x * (far - 1.42f), y, -0.42f * (1f - (far * far + y * y) / 2.1f));
                }, (u, v) => 0.1f), plate);
                for (int n = -1; n <= 1; n++) Bit(d, "Brace", Foundry.Rod($"shoal brace{x}{n}", 4, 0.1f, 0.07f, P(0f, n * 0.62f, -0.08f), P(-x * 0.6f, n * 0.5f, -0.42f), P(-x * 1.3f, n * 0.36f, -0.52f)), dark);
                Kitbash.Join(d);
                shutters[k] = Bones.Bend(d, Vector3.up * -x, -4f, 130f, 2.4f, 0.75f);
            }
            Kitbash.Join(s, moving.ToArray());
            for (int k = 0; k < 6; k++)
            {
                // Three a side, clear of the bow and of the tail.
                int row = k % 3 - 1;
                float side = k < 3 ? 0f : 180f, a = (side + (k < 3 ? 1f : -1f) * row * 44f) * Mathf.Deg2Rad;
                Transform c = Pivot(h, "Claw Arm", Around.At(a, 1.95f, 0.35f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                Of("MeteorMantis_Joint", iron).Fill(0.66f, 0.55f, 0.66f).Put(c, Vector3.zero, P(-90f, 0f, 0f));
                Of("StriderOx_Arm", tint).Fill(0.4f, 0.55f, 1.8f).Put(c, P(0.25f, 0f, -0.7f), P(0f, 188f, 0f));
                Vector3 On(float u) { float w = Mathf.Lerp(0.15f, 2.1f, u); return P(0.42f + 0.35f * Mathf.Sin(w) - 0.95f * (1f - Mathf.Cos(w)), 0f, -1.3f - 1.15f * Mathf.Sin(w * 0.75f)); }
                Bit(c, "Blade", Foundry.Sheet("shoal claw", 4, 9, (u, v) => On(v) + P(0f, (u - 0.5f) * Mathf.Lerp(0.5f, 0.03f, v * v), 0.14f * Mathf.Abs(u - 0.5f)), (u, v) => 0.2f - 0.15f * v), edge);
                Bit(c, "Spine", Foundry.Rod("shoal claw spine", 6, 0.15f, 0.02f, On(0f) + P(0.1f, 0f), On(0.35f) + P(0.1f, 0f), On(0.7f) + P(0.06f, 0f), On(1f)), dark);
                Kitbash.Join(c);
                claws[k] = Bones.Bend(c, Vector3.up, -100f, 5f, 2.4f, 0.65f);
            }
            for (int k = 0; k < 2; k++)
            {
                float x = k * 2 - 1;
                Transform mount = Pivot(s, "Mount", P(x * 1.25f, 0.55f, 0.9f)), barrel = Pivot(mount, "Barrel", P(0f, 0.18f, 0.15f));
                Of("Bridge_TurretRotator", iron).Fill(0.55f, 0.6f, 0.75f).Put(mount);
                Of("GalaxyRaptor_Gun", iron).Fill(0.34f, 0.34f, 1.7f).Put(barrel, P(0f, 0f, 0.65f), Aft);
                Kitbash.Join(mount, barrel);
                guns[k] = Bones.Gun(mount, barrel, 60f, 70f, 25f, 140f);
                muzzles[k] = Pivot(barrel, "Muzzle", P(0f, 0f, 1.6f));
            }
        }

        /// <summary>Her bow toward you and dipped, so that you look down on her deck; as the dart she lies flat along the way it flies.</summary>
        void PoseCommand(float dt)
        {
            bool dart = shape == Shape.Dart;
            float way = dart && flying ? face : G.Player != null ? G.Player.Angle : -Mathf.PI * 0.5f;
            Vector3 d = new Vector3(Mathf.Cos(way), Mathf.Sin(way), 0f);
            bank.Tick(shape == Shape.Raptor ? 16f : shape == Shape.Blade ? -22f : 0f, 1f, 0.85f, dt);
            Quaternion to = dart ? Quaternion.LookRotation(d, Vector3.back) : Quaternion.LookRotation(d * 0.8f + Vector3.back * 0.6f, Vector3.back * 0.8f - d * 0.6f) * Quaternion.Euler(0f, 0f, bank.At);
            if (!set) { course = to; set = true; }
            course = Quaternion.Slerp(course, to, 1f - Mathf.Exp(-dt * (flying ? 14f : 4.5f)));
            Core.T.rotation = course;
            deep = Mathf.MoveTowards(deep, dart ? 0.2f : -2.4f, dt * 3f);          // as the dart she keeps her claws within the depth that kills
            Core.T.localPosition = new Vector3(0f, 0f, deep);
            opened = Mathf.MoveTowards(opened, CoreOpen ? 1.3f : 0f, dt * (CoreOpen ? 4f : 5f));
            for (int k = 0; k < 6; k++) claws[k].Aim = Mathf.Lerp(dart ? 0f : -30f, -84f, Tunnel.EaseInOut(opened - 0.05f * k));
            foreach (Skeleton.Hinge s in shutters) s.Aim = 122f * Tunnel.EaseInOut(opened * 1.4f);
            foreach (Skeleton.Hinge w in wings) w.Aim = dart ? 66f : shape == Shape.Loose ? 0f : 22f;
            for (int k = 0; k < 2; k++) if (shape == Shape.Loose && PlayerReady) guns[k].Track(G.Player.Position); else guns[k].Rest();
        }

        // ---- the shapes

        /// <summary>Spread this many flakes, from the first given, along these lines, each with its share, in the order given.</summary>
        void Along(int first, int count, params (Vector2 a, Vector2 b, float wide, float share, float tip)[] lines)
        {
            float all = 0f;
            foreach (var l in lines) all += l.share;
            int n = 0;
            for (int k = 0; k < lines.Length; k++)
            {
                var l = lines[k];
                int here = k == lines.Length - 1 ? count - n : Mathf.RoundToInt(count * l.share / all);
                Vector2 d = l.b - l.a, side = new Vector2(-d.y, d.x).normalized;
                for (int i = 0; i < here && n < count; i++, n++)
                {
                    float u = (i + 0.5f) / here, thin = Mathf.Lerp(1f, l.tip, u);
                    spots[first + n] = (Vector3)((l.a + d * u + side * (i % 3 - 1) * l.wide * thin) * R) + Vector3.back * (0.3f * (i % 3));
                    girth[first + n] = thin;
                    slant[first + n] = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                }
            }
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        void Take(Shape next)
        {
            shape = next; folded = 0f;
            foreach (Leaf l in leaves) l.From = l.T.localPosition;
            if (next == Shape.Raptor)
            {
                // Seen head on, stooping: wings up and spread, tail fanned, hooked beak, and the leg that strikes.
                var lines = new List<(Vector2 a, Vector2 b, float wide, float share, float tip)>
                {
                    (V(0f, 0.3f), V(0f, -0.38f), 0.095f, 24f, 0.6f), (V(0f, 0.3f), V(0.05f, 0.5f), 0.05f, 9f, 0.9f), (V(0.05f, 0.52f), V(0.25f, 0.36f), 0.03f, 7f, 0.35f)
                };
                for (int s = -1; s <= 1; s += 2)
                {
                    lines.Add((V(0.08f * s, 0.14f), V(0.42f * s, 0.6f), 0.065f, 15f, 0.8f));
                    lines.Add((V(0.42f * s, 0.6f), V(1.02f * s, 0.74f), 0.05f, 14f, 0.45f));
                    for (int k = 0; k < 8; k++)          // the flight feathers, each swept farther out than the last
                    {
                        float u = k / 7f, a = Mathf.Lerp(-1.75f, -0.15f, u), len = 0.34f + 0.26f * Mathf.Sin(u * 2.4f);
                        Vector2 root = u < 0.4f ? Vector2.Lerp(V(0.16f, 0.24f), V(0.42f, 0.56f), u / 0.4f) : Vector2.Lerp(V(0.42f, 0.56f), V(0.94f, 0.7f), (u - 0.4f) / 0.6f), to = root + V(Mathf.Cos(a), Mathf.Sin(a)) * len;
                        lines.Add((V(root.x * s, root.y), V(to.x * s, to.y), 0.026f, 9f, 0.3f));
                    }
                }
                for (int k = -2; k <= 2; k++) lines.Add((V(0f, -0.34f), V(0.15f * k, -0.86f + 0.035f * k * k), 0.026f, 7f, 0.4f));
                Along(0, Count - Talon, lines.ToArray());
                Along(Count - Talon, Talon, (V(0.1f, -0.12f), V(0.34f, -0.34f), 0.035f, 12f, 0.9f), (V(0.34f, -0.34f), V(0.28f, -0.56f), 0.022f, 12f, 0.8f), (V(0.28f, -0.56f), V(0.42f, -0.78f), 0.055f, 16f, 0.5f));
            }
            else if (next == Shape.Dart)
                Along(0, Count, (V(0f, 0.75f), V(-0.72f, -0.6f), 0.05f, 24f, 0.8f), (V(0f, 0.75f), V(0.72f, -0.6f), 0.05f, 24f, 0.8f), (V(0f, 0.75f), V(0f, -0.72f), 0.03f, 22f, 0.8f),
                    (V(-0.72f, -0.6f), V(-0.06f, -0.34f), 0.05f, 14f, 0.8f), (V(0.72f, -0.6f), V(0.06f, -0.34f), 0.05f, 14f, 0.8f), (V(-0.34f, 0f), V(0f, -0.2f), 0.1f, 12f, 0.8f), (V(0.34f, 0f), V(0f, -0.2f), 0.1f, 12f, 0.8f));
            AudioHub.I.Play(Sfx.WallPass, 0.7f, next == Shape.Loose ? 0.8f : 1.4f);
        }

        // ---- the fight

        protected override IEnumerator Round()
        {
            // Raptor: it draws up its leg, and the talons come down where you are.
            yield return Fold(Shape.Raptor);
            for (int i = 0; i < (Halved ? 4 : 3); i++)
            {
                float at = G.Player.Angle, warn = Halved ? 0.85f : 1f;
                stabAt = at;
                TalonStrike.Aim(G, at, warn, 0.35f);
                for (float t = 0f; t < warn; t += Time.deltaTime) { stab = -0.25f * Tunnel.EaseInOut(t / warn * 1.4f) + (t > warn - 0.12f ? 1.25f * (t - warn + 0.12f) / 0.12f : 0f); yield return null; }
                stab = 1f;
                Juice.I.Shake(0.3f);
                yield return Wait(0.35f);
                for (float t = 0f; t < 0.3f; t += Time.deltaTime) { stab = 1f - t / 0.3f; yield return null; }
                stab = 0f;
            }
            yield return Unfold();

            // Dart: nose to you, and through.
            yield return Fold(Shape.Dart);
            for (int i = 0; i < (Halved ? 2 : 1); i++)
            {
                flying = true;
                face = G.Player.Angle;
                yield return Charge(face, 1f, 1.1f, 0.95f);
                flying = false;
            }
            yield return Unfold();

            // Blade: one edge from wall to wall, turning; halved, it turns back on itself.
            shape = Shape.Blade; folded = 0f;
            foreach (Leaf l in leaves) l.From = l.T.localPosition;
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.8f);
            blade = BladeSweep.Open(G, G.Player.Angle + Mathf.PI * 0.5f, (Random.value < 0.5f ? -1f : 1f) * (Halved ? 1.55f : 1.2f), 1.4f, Halved ? 5.4f : 4f, Halved);
            foldTime = 1.3f;
            yield return Until(blade);
            blade = null; foldTime = 0.9f;
            yield return Unfold();
        }

        IEnumerator Fold(Shape next)
        {
            StartCoroutine(Home(0.8f));
            Take(next);
            yield return Wait(1.1f);
        }

        /// <summary>It comes undone, and what was in the middle of it is out in the open, over on one side.</summary>
        IEnumerator Unfold()
        {
            Take(Shape.Loose);
            float side = G.Player.Angle + Random.Range(1f, 2.4f) * (Random.value < 0.5f ? -1f : 1f);
            yield return Glide(0.7f, side, 0.6f, Z);
            node.Show(Halved ? 2.7f : 3.1f);
            for (int i = 0; i < 3; i++) { yield return Volley(i % 2); yield return Wait(Halved ? 0.9f : 1.1f); }
            yield return Wait(0.4f);
        }

        /// <summary>The deck guns. Under her nose they fire down either side of you, so that holding still on the reactor is right and swinging
        /// about is not; anywhere else on the ring one of them is aimed at you.</summary>
        IEnumerator Volley(int gun)
        {
            for (int n = 0; n < (Halved ? 2 : 1); n++)
            {
                if (PlayerReady)
                {
                    float at = G.Player.Angle;
                    bool under = Mathf.Abs(Tunnel.Delta(BodyAngle, at)) < 0.5f;
                    for (int k = 0; k < 2; k++)
                    {
                        if (!under && k != gun) continue;
                        guns[k].Fire(0.4f);
                        G.Shots.FireEnemy(muzzles[k].position, under ? at + (k * 2 - 1) * 0.42f : at, 13f, 1.1f);
                    }
                }
                yield return Wait(0.16f);
            }
        }

        protected override void OnHalved() { foreach (Leaf l in leaves) l.Trim.sharedMaterial = Look.Glow(Flake.Hot, 1.8f); }

        /// <summary>As the dart it is as wide as its wings, lying across the way it is pointing.</summary>
        protected internal override bool Touches(Vector2 at, float hull)
        {
            Vector2 d = at - (Vector2)BodyPos, up = new Vector2(Mathf.Cos(face), Mathf.Sin(face)), across = new Vector2(-up.y, up.x);
            float x = Mathf.Abs(Vector2.Dot(d, across)), y = Vector2.Dot(d, up);
            return y < 0.75f * R + hull && y > -0.65f * R - hull && x < 0.3f + hull + Mathf.Clamp01((0.75f * R - y) / (1.35f * R)) * 0.72f * R;
        }

        protected override void Pose(float dt)
        {
            CoreOpen = State == St.Fight && node.Open(Core);
            if (State == St.Dying) return;
            Around.Fade(backlight, CurrentZ - Z);
            PoseCommand(dt);
            glare.gameObject.SetActive(CoreOpen);
            folded = Mathf.Min(1.5f, folded + dt / foldTime);
            Quaternion turn = shape == Shape.Dart ? Quaternion.Euler(0f, 0f, (flying ? face : G.Player.Angle) * Mathf.Rad2Deg - 90f)
                            : Quaternion.identity;
            bool mirror = shape == Shape.Raptor && Mathf.Cos(stab != 0f ? stabAt : G.Player.Angle) < 0f;      // it looks your way
            Vector3 eye = transform.InverseTransformPoint(Tunnel.Ring(stabAt));
            for (int i = 0; i < Count; i++)
            {
                Leaf l = leaves[i];
                float e = Tunnel.EaseInOut((folded - l.Late) / 0.6f), size = 0.95f;
                Vector3 to; Quaternion lie;
                bool hard = false;
                if (shape == Shape.Loose)
                {
                    // Three schools, each on its own tilted course round the ship, nose to tail and banked into the turn.
                    int school = i % 3;
                    float a = l.Phase + 0.4f * Mathf.Sin(l.Phase * 3f) + FightTime * (school == 0 ? 0.95f : school == 1 ? -0.75f : 0.6f), r = R * l.Reach, way = school == 1 ? -1f : 1f;
                    Quaternion course = school == 0 ? Quaternion.Euler(30f, 0f, 0f) : school == 1 ? Quaternion.Euler(-14f, 27f, 0f) : Quaternion.Euler(-10f, -26f, 0f);
                    to = course * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f) + Vector3.forward * 0.6f;
                    Vector3 ahead = course * new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f) * way, flat = Quaternion.AngleAxis(32f * way, ahead) * (course * Vector3.forward);
                    lie = Quaternion.LookRotation(flat, Vector3.Cross(flat, ahead));
                    size = 0.9f + 0.42f * Forms.Hash(i, 13);
                }
                else if (shape == Shape.Blade)
                {
                    bool has = !ReferenceEquals(blade, null);       // its last frame still counts
                    // Laid edge to edge right across the ring itself, not back where the boss was.
                    float u = ((i / 2) + 0.5f) / (Count / 2) * 2f - 1f;
                    float a = has ? blade.Angle : 0f, out_ = has ? blade.Out : 0f;
                    Vector3 along = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), across = new Vector3(-along.y, along.x, 0f);
                    to = transform.InverseTransformPoint(along * (u * Tunnel.RingRadius * 1.36f) + across * ((i & 1) * 2 - 1) * 0.31f + Vector3.forward * (Mathf.Lerp(0.2f, -20f, out_) + (i & 1) * 0.3f));
                    lie = Quaternion.Euler(((i & 1) * 2 - 1) * 24f, 0f, a * Mathf.Rad2Deg);
                    size = 1.02f;
                    hard = has && blade.Hard;
                }
                else
                {
                    Vector3 s = spots[i];
                    float deg = slant[i];
                    if (shape == Shape.Raptor)
                    {
                        int n = i - (Count - Talon);
                        if (n >= 0)
                        {
                            float leg = n / (Talon - 1f);         // from the hip to the points of the claws
                            if (stab < 0f) s = Vector3.Lerp(s, new Vector3(0.2f, -0.05f, 0f) * R + s * 0.25f, -stab * 2.4f * leg);
                            if (mirror) s.x = -s.x;
                            if (stab > 0f)
                            {
                                // One line out to the ring, and there three claws, no wider than what kills.
                                Vector3 hip = new Vector3(mirror ? -0.1f : 0.1f, -0.14f, 0f) * R, d = (eye - hip).normalized, across = new Vector3(-d.y, d.x, 0f);
                                float claw = Mathf.Clamp01((leg - 0.55f) / 0.45f), fan = (n % 3 - 1) * (claw > 0f ? 0.35f + 0.6f * Mathf.Sin(claw * 2.6f) : 0.22f);
                                s = Vector3.Lerp(s, Vector3.Lerp(hip, eye * 1.12f, leg) + across * fan, stab); hard = true;
                                deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg * (mirror ? -1f : 1f) + (mirror ? 180f : 0f);
                            }
                        }
                        else if (mirror) s.x = -s.x;
                        if (mirror) deg = 180f - deg;
                        // The wings are swept back and beat from the shoulder, the tips behind the rest.
                        if (!hard)
                        {
                            float span = Mathf.Abs(s.x) / R;
                            s.y += Mathf.Pow(span, 1.7f) * 1.15f * (Stroke(FightTime * 0.42f - 0.16f * span) - 0.2f);
                            s.z += Mathf.Pow(span, 1.4f) * 1.6f;
                            deg += (s.x < 0f ? -1f : 1f) * 9f * span * Stroke(FightTime * 0.42f - 0.16f * span);
                        }
                    }
                    else { hard = flying; s.z += Mathf.Abs(s.x) * 0.3f; }
                    to = turn * s;
                    size = (1.02f + 0.26f * Forms.Hash(i, 14)) * girth[i];
                    lie = turn * Quaternion.Euler(shape == Shape.Dart ? 0f : 14f, 0f, deg);
                }
                l.T.localPosition = Vector3.Lerp(folded < 1f ? l.From : l.T.localPosition, to, folded < 1f ? e : 1f - Mathf.Exp(-dt * (stab > 0f || flying || shape == Shape.Blade ? 60f : 14f)));
                l.T.localRotation = Quaternion.Slerp(l.T.localRotation, lie, 1f - Mathf.Exp(-dt * 12f));
                l.T.localScale = Vector3.one * size;
                if (hard == l.Hard) continue;
                l.Hard = hard;
                Drone.Harden(i, l.Body, l.Trim, hard);
                if (!hard && Halved) l.Trim.sharedMaterial = Look.Glow(Flake.Hot, 1.8f);
            }
        }

        /// <summary>The node breaks. Every flake goes cold where it hangs; then they scatter, all at once, back into the dust.</summary>
        protected override IEnumerator Die()
        {
            glare.gameObject.SetActive(false);
            foreach (Skeleton.Hinge s in claws) { s.Limp = true; s.Kick(-300f); }
            Vfx.I.Fireball(CentrePos, 2.6f, Flake.Node);
            backlight.gameObject.SetActive(false);
            Effects.I.Debris(CentrePos, Flake.Node, 16, 1.4f);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.6f);
            foreach (Leaf l in leaves)
            {
                Drone.GoCold(l.Body, l.Trim);
                Vector2 d = Random.insideUnitCircle.normalized;
                l.Out = new Vector3(d.x, d.y, Random.Range(-0.9f, 0.5f)).normalized;
            }
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                foreach (Leaf l in leaves) { l.T.localPosition += l.Out * (0.5f * Time.deltaTime); l.T.localRotation = Quaternion.Slerp(l.T.localRotation, Quaternion.LookRotation(Vector3.forward, l.Out), Time.deltaTime * 5f); }
                yield return null;
            }
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.5f);
            Breakup.I.Wreck(Core.T, Core.T.position, Vector3.back * 2f, 1.1f, 2f, 0.4f, 60, 0.6f);
            Core.T.gameObject.SetActive(false);
            Juice.I.Flash(new Color(1f, 0.35f, 0.3f), 0.2f);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                foreach (Leaf l in leaves)
                {
                    l.T.localPosition += l.Out * ((4f + 46f * t * t) * Time.deltaTime);
                    if (Random.value < 0.05f) Effects.I.Sparkle(l.T.position, Flake.Steel * 0.6f, 1, 0.7f);
                }
                yield return null;
            }
            HideAll();          // they are all gone past
        }
    }

    /// <summary>The raptor's talons on the ring: solid in one narrow slice, from the moment it lands until it is drawn back.</summary>
    public sealed class TalonStrike : Standing
    {
        const float Half = 0.13f;
        float angle;
        MeshRenderer mark;
        public static TalonStrike Aim(Game g, float angle, float warn, float hold)
        {
            TalonStrike b = New<TalonStrike>(g.HazardRoot, "Talons", warn, hold, true);
            b.angle = angle;
            b.mark = Mark(b.transform, angle, Half);
            g.AddHazard(b);
            return b;
        }
        protected override bool Covers(Vector2 p, float hull, float at)
        {
            Vector2 d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            return Vector2.Dot(p, d) > 0.35f && Mathf.Abs(p.x * d.y - p.y * d.x) < Half + hull;
        }
        protected override void Draw(float dt) => mark.enabled = Age < WarnTime && Blink;
        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 1f, 0.5f); Effects.I.Sparks(Tunnel.Ring(angle), Flake.Hot, 10); }
    }

    /// <summary>The folded blade: solid right across the tunnel, turning; it may stop and turn back. No roll goes through it. The flakes are the boss's.</summary>
    public sealed class BladeSweep : Standing
    {
        const float Half = 0.09f, Pause = 0.55f;
        float first, rate;
        bool back;
        Transform edges;
        MeshRenderer[] marks;
        public float Angle => AngleAt(Age);
        public float Out => Left01;
        public bool Hard => Live;

        public static BladeSweep Open(Game g, float first, float rate, float warn, float hold, bool back)
        {
            BladeSweep p = New<BladeSweep>(g.HazardRoot, "Blade", warn, hold, true);
            p.first = first; p.rate = rate; p.back = back;
            p.edges = new GameObject("Edges").transform;
            p.edges.SetParent(p.transform, false);
            for (int s = -1; s <= 1; s += 2) MeshKit.Child(p.edges, "Edge", MeshKit.Box(new Vector3(Tunnel.RingRadius * 2.72f, 0.14f, 0.3f)), Look.Glow(Flake.Hot, 2.6f), new Vector3(0f, Half * Tunnel.RingRadius * s, -0.3f), Vector3.zero);
            p.marks = new[] { Mark(p.transform, first, 0.14f), Mark(p.transform, first + Mathf.PI, 0.14f) };
            p.Draw(0f);
            g.AddHazard(p);
            return p;
        }

        float AngleAt(float at)
        {
            float t = Mathf.Clamp(at - WarnTime, 0f, Hold);
            if (!back) return first + rate * (t - 0.3f * (1f - Mathf.Exp(-t / 0.3f)));
            float half = (Hold - Pause) * 0.5f;
            return first + rate * (Mathf.Min(t, half) - Mathf.Max(0f, t - half - Pause));
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float a = AngleAt(at);
            return Mathf.Abs(p.y * Mathf.Cos(a) - p.x * Mathf.Sin(a)) < Half + hull;
        }

        protected override void Draw(float dt)
        {
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
            edges.gameObject.SetActive(Live);
            edges.localRotation = Quaternion.Euler(0f, 0f, Angle * Mathf.Rad2Deg);
        }

        // It sweeps every place: the answer is to go round with it, half way between its two ends.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.35f));
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float a = AngleAt(Mathf.Max(Age, WarnTime) + 0.12f) + Mathf.PI * 0.5f;
            return Mathf.Abs(Tunnel.Delta(a, angle)) < Mathf.PI * 0.5f ? a : a + Mathf.PI;
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.6f, 1.3f); Juice.I.Shake(0.3f); }
    }

    /// <summary>
    /// Stage 35: a heavy hauler that went in and never came out (rebuilt in RSG-T201). She is still a ship: bow, bridge, cargo flasks, three engines
    /// and one of them turning over. But the growth she carried has split her along the back; her own deck plates stand on her ribs as ten
    /// jointed gills, her derricks have become six cable arms with a pod in each claw, and its light is in the hold under the hatches. The arms let
    /// down pods all round the ring in a curtain, with one bare patch in it that wanders; keep inside it. From in there, and only there,
    /// the light can be hit.
    /// </summary>
    public sealed class SporeHive : KitBoss
    {
        static readonly Color Glow = new Color(0.12f, 1f, 0.3f), Paint = new Color(0.86f, 0.74f, 0.5f), Iron = new Color(0.46f, 0.45f, 0.44f);
        static readonly Vector3 Fore = new Vector3(0f, 180f, 0f);          // turns a part's bow to her bow
        const int Gills = 5, Arms = 6, Links = 7;
        const float Big = 1.12f, Bay = 0.92f;          // Bay: the distance between two of her frames

        /// <summary>The light is felt only from inside the bare patch.</summary>
        sealed class InPatch : Lock
        {
            public SporeCurtain Curtain; public bool Awake;
            bool Down => Curtain != null && !Curtain.Dead && Curtain.IsDown && Awake;
            public override bool Open(Part p) => Down;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Down ? Curtain.Patch : float.NaN;
        }

        readonly Skeleton.Hinge[] gill = new Skeleton.Hinge[Gills * 2], tip = new Skeleton.Hinge[Gills * 2], hatches = new Skeleton.Hinge[2];
        readonly Skeleton.Chain[] arms = new Skeleton.Chain[Arms];
        readonly Skeleton.Beat cough = new Skeleton.Beat(0.55f, 0.14f, 0.3f, 0.9f);
        Skeleton.Float keel;
        Skeleton.Hinge bow, stern;
        Transform ship, fore, aft, backlight, blaze, burning;
        InPatch light;
        Material hide, darkHide, steel, dark;
        float let, slump, away = 1f, smoke;

        protected override float Uptime => 0.36f;
        protected override float Grade => 0.35f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the ship

        static Kitbash.Job Hulk(string name, Color? tint = null) => Kitbash.Of(name).Paint(Livery.Grey, tint ?? Paint, 0f);

        /// <summary>Built bow to +z and deck up, then laid across the tunnel with her back to you.</summary>
        protected override void Build()
        {
            Body.Radius = R * 0.72f;
            hide = Skins.Of(Surface.Hide, new Color(0.27f, 0.2f, 0.185f), 1.3f, 0.05f);
            darkHide = Skins.Of(Surface.Hide, new Color(0.13f, 0.085f, 0.09f), 1f, 0.04f);
            steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.28f, 0.24f), 1.3f, 0.05f);
            dark = Skins.Of(Surface.Plate, new Color(0.085f, 0.085f, 0.09f), 1f, 0.03f);
            backlight = Around.Backlight(Hull, new Color(0.36f, 0.68f, 0.56f), 0.46f, R * 3.7f);
            ship = Pivot(Hull, "Hauler", Vector3.zero, Quaternion.LookRotation(P(-0.66f, -0.56f, -0.5f), P(0f, 0.3f, -1f)));
            ship.localScale = Vector3.one * Big;
            BuildHold();
            BuildBow();
            BuildStern();
            BuildGrowth();
            for (int k = 0; k < Gills * 2; k++) BuildGill(k);
            for (int k = 0; k < Arms; k++) BuildArm(k);
            Kitbash.Join(ship, Moving());
            keel = Bones.Hang(ship, 0.4f, 0.75f);
            keel.Breath = 0.1f; keel.Roll = 0.8f;
            Guard(light = new InPatch(), Core);
        }

        readonly List<Transform> moving = new List<Transform>();
        Transform[] Moving() => moving.ToArray();
        Transform Turns(Transform t) { moving.Add(t); return t; }

        /// <summary>Amidships: two side walls, a keel and a floor, and nothing over them but her bared frames. The hatches lie over the light.</summary>
        void BuildHold()
        {
            Hulk("VoidWhale_Main_Ridge", Iron).Fill(3.4f, 1.2f, 5.6f).Put(ship, P(0f, -1.05f, 0f), P(0f, 0f, 180f));
            Bit(ship, "Floor", MeshKit.Box(P(3.2f, 0.2f, 5.2f)), dark, P(0f, -0.62f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Hulk("VoidWhale_Main_Side").Fill(1.25f, 2.1f, 5.5f).Mirror(s < 0).Put(ship, P(s * 1.95f, 0f, 0f), Fore);
                Hulk("Storage_Tank", s < 0 ? new Color(0.72f, 0.36f, 0.24f) : new Color(0.42f, 0.5f, 0.55f)).Fill(1.05f, 1.05f, 2.2f).Put(ship, P(s * 2.95f, -0.45f, s * 1.3f));
                Hulk("GalacticLeopard_Parts_Cargo", new Color(0.5f, 0.55f, 0.52f)).Fill(1.9f, 1f, 1.15f).Put(ship, P(s * 2.9f, -0.5f, s * -1.2f), P(0f, 90f, 0f));
                for (int k = 0; k < 3; k++) Bit(ship, "Cradle", Foundry.Rod("bloom cradle" + s, 4, 0.13f, 0.1f, P(s * 2.2f, 0.45f, 0f), P(s * 3.2f, 0.32f, 0f), P(s * 3.65f, -0.4f, 0f), P(s * 3f, -1.1f, 0f), P(s * 1.9f, -0.9f, 0f)), dark, P(0f, 0f, -1.7f + 1.7f * k));
                for (int k = 0; k <= Gills; k++)          // the frames, sprung outward where the deck tore off them
                {
                    float z = (k - Gills * 0.5f) * Bay, bent = 0.25f * Forms.Hash(k, s + 5);
                    Bit(ship, "Frame", Foundry.Rod($"bloom frame{k}{s}", 4, 0.17f, 0.09f, P(s * 1.3f, -0.6f, z), P(s * 1.55f, 0.4f, z), P(s * (1.62f + bent), 1.25f, z), P(s * (1.35f + 2f * bent), 1.85f + bent, z + 0.1f)), steel);
                }
                Transform h = Turns(Pivot(ship, "Hatch", P(s * 1.28f, 0.98f, 0f)));
                Hulk("Hangars_Gate", Iron).Fill(0.16f, 1.26f, 3.3f).Pivot(0f, -1f, 0f).Put(h, Vector3.zero, P(0f, 0f, s * 90f));
                for (int k = 0; k < 4; k++) Bit(h, "Dog", Foundry.Rod("bloom hatch dog" + s, 4, 0.09f, 0.06f, P(0f, 0.12f, 0f), P(s * -0.6f, 0.2f, 0f), P(s * -1.18f, 0.12f, 0f)), dark, P(0f, 0f, -1.2f + 0.8f * k));
                Kitbash.Join(h);
                hatches[s < 0 ? 0 : 1] = Bones.Bend(h, Vector3.forward * -s, -3f, 128f, 1.7f, 0.75f);
            }
            // The light: a swollen heart of it, clamped in what was the cargo cradle.
            Transform t = Turns(Pivot(ship, "Light Seat", P(0f, 0.2f, 0f), Quaternion.LookRotation(Vector3.down, Vector3.forward)));          // its -z is up out of the hold
            Bit(t, "Collar", Foundry.Lathe("bloom collar", 14, new Vector2(0.75f, 1.05f), new Vector2(0.1f, 1.2f), new Vector2(-0.1f, 1.1f), new Vector2(-0.05f, 0.9f), new Vector2(0.45f, 0.75f), new Vector2(0.5f, 0f)), dark);
            for (int k = 0; k < 8; k++)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / 8f;
                Bit(t, "Sinew", Foundry.Rod("bloom sinew" + k, 6, 0.24f, 0.07f, Around.At(a, 1.15f, 0.5f), Around.At(a + 0.2f, 1.1f, -0.1f), Around.At(a + 0.45f, 0.75f, -0.42f), Around.At(a + 0.7f, 0.42f, -0.62f)), k % 2 == 0 ? hide : darkHide);
            }
            Kitbash.Join(t);
            Heart("Light", 100, Glow, 0.58f, -1.2f);
            Ride(Core, t);
            for (int k = 0; k < 6; k++) Lamp(Core.T, Foundry.Rod("bloom nerve" + k, 5, 0.1f, 0.03f, Around.At(k * 1.047f, 0.5f, 0f), Around.At(k * 1.047f + 0.35f, 0.85f, 0.05f), Around.At(k * 1.047f + 0.6f, 1.25f, -0.15f), Around.At(k * 1.047f + 0.7f, 1.7f, -0.2f)), Vector3.zero);
            blaze = MeshKit.Child(t, "Glow", Look.HaloCard, Look.Halo(Glow, 0.6f), P(0f, 0f, -1.3f), Vector3.zero, 5.5f).transform;
        }

        /// <summary>A hauler's blunt working bow, her bridge behind it with its windows dark, and a mast.</summary>
        void BuildBow()
        {
            fore = Turns(Pivot(ship, "Fore Body", P(0f, -0.3f, 2.5f)));
            Hulk("GalacticLeopard_Main_Forepart").Fill(4.1f, 2f, 4.4f).Put(fore, P(0f, 0.25f, 1.9f), Fore);
            Hulk("VoidWhale_Main_Link", Iron).Fill(4.5f, 2.3f, 0.9f).Put(fore, P(0f, 0.3f, 0f));
            Hulk("VoidWhale_Parts_Bridge").Fill(2.9f, 1.25f, 1.9f).Put(fore, P(0f, 1.75f, 0.45f), Fore);
            Hulk("Bridge_Dish", Iron).Fill(1.1f, 1.1f, 0.35f).Put(fore, P(-1.05f, 2.65f, 0.3f), P(-50f, 200f, 0f));
            Hulk("Bridge_Antenna", Iron).Fill(0.16f, 1.8f, 0.16f).Pivot(0f, -1f, 0f).Put(fore, P(0.8f, 2.3f, 0.1f), P(-14f, 0f, -8f));
            for (int s = -1; s <= 1; s += 2)
            {
                Hulk("GalacticLeopard_Parts_Fender", Iron).Fill(0.8f, 0.9f, 3.4f).Mirror(s < 0).Put(fore, P(s * 2f, -0.1f, 1.4f), Fore);
                Hulk("Storage_Clamp", Iron).Fill(0.9f, 0.6f, 1.3f).Put(fore, P(s * 0.9f, 1.05f, 2.6f), Fore);
            }
            Kitbash.Join(fore);
            bow = Bones.Bend(fore, P(1f, 0f, 0.25f), -8f, 46f, 0.7f, 0.6f);
        }

        /// <summary>Engine house and three engines. One still burns, one is cold, and one is choked with the growth.</summary>
        void BuildStern()
        {
            aft = Turns(Pivot(ship, "After Body", P(0f, -0.3f, -2.6f)));
            Hulk("VoidWhale_Main_End").Fill(5f, 2.7f, 2.7f).Put(aft, P(0f, 0.35f, -0.9f));
            Hulk("GalacticLeopard_Parts_Silo", Iron).Fill(1.2f, 0.8f, 2.2f).Put(aft, P(0f, 1.9f, -0.8f));
            for (int s = -1; s <= 1; s++)
            {
                Vector3 at = P(s * 1.75f, s == 0 ? 0.75f : 0.1f, s == 0 ? -2.7f : -2.9f);
                Hulk("GalacticLeopard_Parts_Thruster", s == 1 ? Iron : Paint).Fill(1.5f, 1.5f, 2.3f).Put(aft, at);
                Bit(aft, "Throat", Foundry.Lathe("bloom nozzle", 12, new Vector2(0f, 0.42f), new Vector2(0.1f, 0.52f), new Vector2(0.5f, 0.3f), new Vector2(0.5f, 0f)), dark, at + P(0f, 0f, -1.2f));
                if (s != 0) Hulk("GalacticLeopard_Main_Wing", Iron).Fill(0.3f, 1.9f, 2.4f).Pivot(0f, -1f, 0f).Put(aft, P(s * 2.2f, 0.9f, -1.1f), (Quaternion.Euler(0f, 0f, s * -32f) * Quaternion.Euler(Fore)).eulerAngles);
            }
            for (int k = 0; k < 7; k++)
            {
                float a = k * 0.9f;
                Bit(aft, "Choke", Foundry.Rod("bloom choke" + k, 6, 0.3f, 0.06f, P(1.75f + 0.3f * Mathf.Cos(a), 0.1f + 0.3f * Mathf.Sin(a), -4.1f), P(1.75f + 0.95f * Mathf.Cos(a), 0.1f + 0.95f * Mathf.Sin(a), -3.9f), P(1.75f + 0.9f * Mathf.Cos(a + 0.5f), 0.1f + 0.9f * Mathf.Sin(a + 0.5f), -2.6f), P(1.4f + 1f * Mathf.Cos(a + 0.8f), 0.4f + 0.9f * Mathf.Sin(a + 0.8f), -1.3f)), k % 2 == 0 ? hide : darkHide);
            }
            burning = Exhaust.Make(aft, 0.42f, 2f, new Color(0.45f, 0.7f, 1f), P(-1.75f, 0.1f, -4.1f), Quaternion.identity);
            Kitbash.Join(aft, burning);
            stern = Bones.Bend(aft, P(1f, 0f, -0.3f), -46f, 8f, 0.7f, 0.6f);
        }

        /// <summary>What came up through her: roots as thick as a man, out of the hold, over the walls and hooked into her seams.</summary>
        void BuildGrowth()
        {
            Sculpt pale = new Sculpt(), deep = new Sculpt();
            for (int k = 0; k < 16; k++)
            {
                float s = k % 2 * 2 - 1, z = -2.3f + 4.6f * (k / 2) / 7f, h = Forms.Hash(k, 71), far = (Forms.Hash(k, 72) - 0.5f) * 1.8f, w = 0.13f + 0.14f * h;
                (k % 3 == 0 ? deep : pale).Tube(new[] { P(s * 0.95f, -0.45f, z * 0.6f), P(s * 1.35f, 0.7f, z), P(s * 1.95f, 1.12f, z + far * 0.3f), P(s * 2.65f, 0.55f, z + far * 0.7f), P(s * (2.7f + 0.3f * h), -0.35f, z + far) }, new[] { w * 1.6f, w * 1.3f, w, w * 0.7f, 0f }, 7);
            }
            for (int k = 0; k < 8; k++)          // along her, fore and aft
            {
                float s = k % 2 * 2 - 1, e = k < 4 ? 1f : -1f, h = Forms.Hash(k, 75), x = s * (0.45f + 0.5f * (k / 2 % 2));
                (k % 3 == 1 ? deep : pale).Tube(new[] { P(x, -0.3f, e * 1.3f), P(x * 1.4f, 0.75f, e * 2.1f), P(x * 1.6f, 1.05f, e * 2.9f), P(x * (1.5f + h), 0.9f + 0.3f * h, e * (3.6f + 0.8f * h)) }, new[] { 0.3f, 0.24f, 0.16f, 0f }, 7);
            }
            Forms.Put(ship, "Roots", pale, hide);
            Forms.Put(ship, "Deep Roots", deep, darkHide);
        }

        /// <summary>One gill: two slabs of her own deck, the first hinged on her frames and the second on the first, webbed with sinew and barbed.</summary>
        void BuildGill(int k)
        {
            float s = k < Gills ? -1f : 1f, z = (k % Gills - Gills * 0.5f + 0.5f) * Bay, len = 1.55f - 0.12f * Mathf.Abs(k % Gills - 2);
            Transform a = Turns(Pivot(ship, "Gill", P(s * 1.72f, 1.2f, z))), b = Pivot(a, "Gill Tip", P(0f, len, 0f));
            Hulk("Cylinderical_Joint", Iron).Fill(0.42f, 0.42f, 0.8f).Put(a);
            Hulk(k % 3 == 0 ? "SpaceExcalibur_Armor_01" : "SpaceExcalibur_Armor_02", k % 4 == 1 ? Iron : Paint).Fill(0.24f, len * 1.04f, 0.84f).Mirror(s < 0).Pivot(0f, -1f, 0f).Put(a, P(s * 0.06f, 0f, 0f));
            Hulk("CraizanStar_Armor1", k % 4 == 2 ? Iron : Paint).Fill(0.8f, 0.22f, 1.5f).Pivot(0f, 0f, 1f).Put(b, P(s * 0.05f, -0.1f, 0f), Quaternion.LookRotation(Vector3.down, Vector3.right * s).eulerAngles);
            for (int e = -1; e <= 1; e += 2)
            {
                Bit(a, "Sinew", Foundry.Rod($"bloom gill sinew{s}{e}", 5, 0.12f, 0.07f, P(s * -0.2f, -0.35f, e * 0.2f), P(s * -0.2f, len * 0.4f, e * 0.28f), P(s * -0.13f, len, e * 0.18f)), e < 0 ? hide : darkHide);
                Bit(b, "Barb", Foundry.Rod($"bloom gill barb{s}{e}", 5, 0.09f, 0f, P(0f, 0.3f, e * 0.22f), P(s * -0.12f, 0.8f, e * 0.36f), P(s * -0.4f, 1.15f, e * 0.42f)), dark);
            }
            Bit(b, "Tendon", Foundry.Rod("bloom gill tendon" + s, 5, 0.1f, 0.02f, P(s * -0.14f, -0.1f, 0f), P(s * -0.16f, 0.6f, 0f), P(s * -0.08f, 1.25f, 0f)), hide);
            Kitbash.Join(b); Kitbash.Join(a, b);
            gill[k] = Bones.Bend(a, Vector3.forward * -s, -60f, 95f, 1.1f, 0.8f);
            tip[k] = Bones.Bend(b, Vector3.forward * -s, -50f, 60f, 1.4f, 0.75f);
        }

        /// <summary>A derrick's cable, collared and wound with the growth, and at the end of it a claw shut on a pod.</summary>
        void BuildArm(int k)
        {
            float s = k % 2 * 2 - 1, z = 1.95f - 1.9f * (k / 2), len = 0.56f - 0.03f * (k / 2 % 2);
            Transform seat = Turns(Pivot(ship, "Derrick", P(s * 2.55f, 0.55f, z)));
            Hulk("Bridge_TurretRotator", Iron).Fill(0.8f, 0.9f, 0.9f).Put(seat, Vector3.zero, P(0f, s * 90f, 0f));
            Kitbash.Join(seat);
            var links = new Transform[Links];
            Transform on = seat;
            for (int i = 0; i < Links; i++)
            {
                Transform l = links[i] = i == 0 ? Pivot(on, "Cable", P(s * 0.15f, 0.3f, 0f), Quaternion.LookRotation(P(s * 0.85f, 0.75f, 0.45f * (1 - k / 2)), Vector3.up)) : Pivot(on, "Cable", P(0f, 0f, len));
                float w = Mathf.Lerp(0.27f, 0.17f, i / (Links - 1f));
                Bit(l, "Cable", Foundry.Rod($"bloom cable{i}{len}", 8, w * 0.72f, w * 0.68f, P(0f, 0f, -0.06f), P(0f, 0f, len + 0.06f)), dark);
                Hulk("Cylinderical_Connector", i % 2 == 0 ? Paint : Iron).Fill(w * 2f, w * 2f, len * 0.5f).Put(l, P(0f, 0f, len * 0.5f));
                float a = i * 1.3f + k;
                Bit(l, "Vine", Foundry.Rod($"bloom vine{i}{k}", 5, w * 0.36f, w * 0.3f, Around.At(a, w * 0.95f, -0.04f), Around.At(a + 0.65f, w * 1.2f, len * 0.5f), Around.At(a + 1.3f, w * 0.93f, len + 0.04f)), i % 2 == 0 ? hide : darkHide);
                if (i == Links - 1) BuildPod(l, len, k);
                Kitbash.Join(l);
                on = l;
            }
            arms[k] = Bones.String(links, 1.1f - 0.05f * (k / 2), 0.85f, 0.08f);
            arms[k].Swim = P(0.5f, 0.4f, 0f); arms[k].Beats = 0.1f; arms[k].Waves = 0.4f;
        }

        void BuildPod(Transform on, float at, int seed)
        {
            Bit(on, "Pod", Foundry.Lathe("bloom pod", 10, new Vector2(0f, 0.1f), new Vector2(0.15f, 0.34f), new Vector2(0.5f, 0.5f), new Vector2(0.9f, 0.42f), new Vector2(1.2f, 0.18f), new Vector2(1.32f, 0f)), hide, P(0f, 0f, at + 0.1f));
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f + seed;
                Bit(on, "Claw", Foundry.Rod("bloom pod claw" + k + seed, 4, 0.14f, 0.04f, Around.At(a, 0.16f, at), Around.At(a, 0.56f, at + 0.25f), Around.At(a, 0.62f, at + 0.75f), Around.At(a, 0.36f, at + 1.22f)), steel);
                Bit(on, "Ripe", Foundry.Rod("bloom pod seam" + k + seed, 4, 0.03f, 0.05f, Around.At(a + 0.78f, 0.47f, at + 0.5f), Around.At(a + 0.78f, 0.45f, at + 0.95f)), Look.Glow(new Color(1f, 0.24f, 0.06f), 1.1f));
            }
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            // The hatches stay shut through the first: nothing to hit, only the patch to keep to.
            yield return Curtain(false, Halved ? 2.6f : 2.2f);
            yield return Puffs();
            for (int i = 0; i < 2; i++)
            {
                yield return Curtain(true, Halved ? 6f : 5.4f);
                if (i == 0) yield return Puffs();
            }
            yield return Wait(0.5f);
        }

        IEnumerator Curtain(bool awake, float hold)
        {
            Warn();
            let = 1f;
            // The patch comes down a little way off from you, never on the far side.
            float from = G.Player.Angle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.7f, 1.4f);
            light.Curtain = SporeCurtain.LetDown(G, from, (Random.value < 0.5f ? -1f : 1f) * (Halved ? 1.25f : 0.85f), 1.7f, hold, Halved);
            light.Awake = awake;
            yield return Until(light.Curtain);
            let = 0f;
            light.Awake = false;
        }

        IEnumerator Puffs()
        {
            // Her gills clap: pods that take hold round the ring and go off in order.
            cough.Go();
            while (!cough.Landed && cough.Busy) yield return null;
            // They fly out to one side of you, never through you, and the first one's blast still reaches where you are.
            float way = Random.value < 0.5f ? -1f : 1f, a = G.Player.Angle + way * 0.42f;
            var at = new float[Halved ? 5 : 3];
            for (int i = 0; i < at.Length; i++) at[i] = a + way * i * 0.62f;
            Effects.I.Sparkle(ship.position + Vector3.back * 2f, new Color(1f, 0.6f, 0.3f), 20, 2.4f);
            AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.5f);
            keel.Kick(P(0f, 0f, 2.5f), P(14f, 0f, 0f));
            yield return Until(PlantCharges(0.3f, new Color(1f, 0.45f, 0.12f), 1.3f, 0.42f, at));
        }

        protected override void OnLit(Part p, bool lit) { if (lit) AudioHub.I.Play(Sfx.Ping, 0.5f, 0.5f); }

        /// <summary>Half gone: her back is breaking. Two gills hang by their hinges, a derrick is dead, and the last engine is out.</summary>
        protected override void OnHalved()
        {
            slump = 1f;
            AudioHub.I.Play(Sfx.Boom, 0.8f, 0.45f);
            Vfx.I.Fireball(aft.TransformPoint(P(-1.75f, 0.1f, -3.4f)), 1.6f, new Color(1f, 0.5f, 0.2f));
            burning.gameObject.SetActive(false);
            foreach (int k in new[] { 1, Gills + 3 }) { gill[k].Limp = true; gill[k].Droop = 84f; tip[k].Limp = true; tip[k].Droop = 40f; }
            arms[5].Limp = true;
            keel.Kick(P(0f, -1.5f, 2f), P(0f, 0f, 30f));
        }

        protected override void Pose(float dt)
        {
            CoreOpen = State == St.Fight && light.Open(Core);
            if (State == St.Dying) return;
            cough.Tick(dt);
            blaze.gameObject.SetActive(CoreOpen);
            Around.Fade(backlight, CurrentZ - Z);
            away = Mathf.MoveTowards(away, 1f - let, dt * 1.2f);
            float reach = Tunnel.EaseInOut(1f - away);
            // She rolls her back to you while the curtain is out, and holds there.
            keel.Lean = P(-7f * reach + cough.Mix(0f, 8f, -10f), 0f, 9f * slump);
            bow.Aim = 7f * slump; stern.Aim = -8f * slump;
            for (int k = 0; k < Gills * 2; k++)
            {
                if (gill[k].Limp) continue;
                // Folded over the hold like hands; then up and out, one frame after another from the bow.
                float late = Tunnel.EaseInOut(reach * 1.6f - 0.12f * (Gills - 1 - k % Gills)), lift = 4f * Breath(FightTime - 0.12f * (k % Gills), 4.4f);
                gill[k].Aim = Mathf.Lerp(-34f + lift, 52f + 5f * (k % 2), late) + cough.Mix(0f, -14f, 46f) * (1f - late);
                tip[k].Aim = Mathf.Lerp(-34f, 26f, late) + cough.Mix(0f, -8f, 30f) * (1f - late);
            }
            for (int k = 0; k < Arms; k++)
            {
                if (arms[k].Limp) continue;
                float late = Tunnel.EaseInOut(reach * 1.5f - 0.1f * (k / 2));
                // At rest the cables arch over and hang their pods outboard; letting the curtain down they reach out straight and stay so.
                arms[k].Bend = P(Mathf.Lerp(96f + 14f * Forms.Hash(k, 31), 18f + 10f * Forms.Hash(k, 32), late) + cough.Mix(0f, 14f, -30f), 0f, 0f);
            }
            float open = CoreOpen ? 1f : 0f;
            foreach (Skeleton.Hinge h in hatches) h.Aim = 122f * open;
            Core.T.localScale = Vector3.one * Big * (0.94f + 0.12f * Breath(FightTime, 1.3f));
            if (Halved && (smoke -= dt) < 0f) { smoke = 0.09f; Vfx.I.Burn(aft.TransformPoint(P(-1.75f, 0.3f, -3.4f)), 1.7f, Random.value); }
        }

        /// <summary>The light goes out, and with it whatever was holding her together: the arms drop, she breaks at the hold, and burns.</summary>
        protected override IEnumerator Die()
        {
            blaze.gameObject.SetActive(false);
            backlight.gameObject.SetActive(false);
            Core.T.gameObject.SetActive(false);
            burning.gameObject.SetActive(false);
            Vector3 heart = Core.T.position;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.45f);
            Vfx.I.Fireball(heart, 2.4f, Glow);
            Juice.I.Shake(0.7f);
            foreach (Skeleton.Chain a in arms) a.Limp = true;
            for (int k = 0; k < Gills * 2; k++) { gill[k].Limp = tip[k].Limp = true; gill[k].Droop = 88f; tip[k].Droop = 45f; gill[k].Kick(160f); }
            foreach (Skeleton.Hinge h in hatches) { h.Limp = true; h.Droop = 120f; h.Kick(400f); }
            float next = 0f, puff = 0f;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 2.6f);
                bow.Aim = 42f * e; stern.Aim = -40f * e;
                keel.Lean = P(-7f, 0f, 9f + 16f * e);
                keel.Shift = P(0f, -1.2f * e, 0f);
                if ((next -= Time.deltaTime) < 0f)
                {
                    next = 0.42f;
                    Vfx.I.Fireball(ship.TransformPoint(P(Random.Range(-1.8f, 1.8f), 0.8f, Random.Range(-4.6f, 4.2f))), Random.Range(0.9f, 1.6f), new Color(1f, 0.5f, 0.2f));
                    AudioHub.I.Play(Sfx.Boom, 0.5f, 0.6f + 0.3f * Random.value);
                }
                for (puff += Time.deltaTime * 40f; puff > 1f; puff--) Vfx.I.Burn(ship.TransformPoint(P(Random.Range(-1.5f, 1.5f), 0.4f, Random.Range(-2.4f, 2.4f))), 2f, Random.value * 0.7f);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.5f);
            Juice.I.Shake(0.9f);
            Vfx.I.Fireball(CentrePos, 3f, new Color(1f, 0.5f, 0.2f));
            Breakup.I.Wreck(Hull, CentrePos, Vector3.down * 2f, 1f, 2.4f, 0.4f, 90, 0.5f);
            HideAll();
            for (float t = 0f; t < 1.6f; t += 0.08f)          // the last of the spores, going grey
            {
                Effects.I.Sparkle(CentrePos + new Vector3(Random.Range(-4f, 4f), Random.Range(-2f, 3f) - t * 2f, Random.Range(-5f, 0f)), new Color(0.5f, 0.55f, 0.48f), 3, 1.4f);
                yield return Wait(0.08f);
            }
        }
    }

    /// <summary>
    /// The hive's curtain: cords of pods hung across the ring at every angle but for one bare patch, which walks. They swing in
    /// from the wall as they come down, so the patch is there to be seen and flown to first. Solid.
    /// </summary>
    public sealed class SporeCurtain : Standing
    {
        public const float PatchHalf = 0.46f;
        const int Threads = 60, Pods = 6;
        const float Inner = 0.72f, Outer = 1.34f;
        readonly Transform[] threads = new Transform[Threads];
        readonly float[] down = new float[Threads];
        readonly Transform[] posts = new Transform[2];
        float first, rate;
        bool turns;

        public bool IsDown => Live;
        /// <summary>The middle of the bare patch.</summary>
        public float Patch => PatchAt(Age);

        public static SporeCurtain LetDown(Game g, float patch, float rate, float warn, float hold, bool turns)
        {
            SporeCurtain c = New<SporeCurtain>(g.HazardRoot, "Spore Curtain", warn, hold, true);
            c.first = patch; c.rate = rate; c.turns = turns;
            Material husk = Skins.Of(Surface.Hide, new Color(0.42f, 0.33f, 0.3f), 0.8f, 0.08f), cord = Look.Lit(new Color(0.56f, 0.45f, 0.46f), 0.06f), hot = Look.Glow(new Color(1f, 0.24f, 0.06f), 1.9f);
            float len = (Outer - Inner) * Tunnel.RingRadius;
            for (int i = 0; i < Threads; i++)
            {
                Transform t = c.threads[i] = new GameObject("Cord").transform;
                t.SetParent(c.transform, false);
                Sculpt line = new Sculpt(), pods = new Sculpt(), ripe = new Sculpt();
                float sway = 0.12f * (Forms.Hash(i, 1) - 0.5f);
                Vector3 On(float u) => new Vector3(-len * u, sway * Mathf.Sin(u * 5f) * 2f, 0f);
                line.Tube(new[] { On(-0.1f), On(0.3f), On(0.65f), On(0.98f) }, new[] { 0.11f, 0.08f, 0.055f, 0.03f }, 5);
                for (int b = 0; b < Pods; b++)          // swelling toward the tip, the last one split and burning
                {
                    float u = (b + 0.65f + 0.3f * Forms.Hash(i, b)) / Pods, w = 0.13f + 0.022f * b + 0.05f * Forms.Hash(b, i);
                    bool tip = b == Pods - 1;
                    Vector3 at = On(tip ? 1f - 0.24f / len : u) + Vector3.up * (tip ? 0f : 0.1f * (b % 2 * 2 - 1));
                    pods.Lump(at, new Vector3(w * 1.55f, w, w), Quaternion.Euler(0f, 0f, tip ? 0f : 24f * (b % 2 * 2 - 1)), 0.12f, 6, 4);
                    if (tip) ripe.Lump(at + new Vector3(0f, 0f, -w * 0.75f), new Vector3(w * (0.7f + 0.6f * Forms.Hash(i, 40)), w * 0.24f, w * 0.4f), Quaternion.identity, 0.1f, 6, 4);
                    else if ((b * 3 + i) % 4 == 0) ripe.Box(at + Vector3.back * w * 0.9f, new Vector3(w * 1.7f, w * 0.35f, w * 0.4f), Quaternion.Euler(0f, 0f, 24f * (b % 2 * 2 - 1)));
                }
                Forms.Put(t, "Cord", line, cord); Forms.Put(t, "Pods", pods, husk); Forms.Put(t, "Ripe", ripe, hot);
            }
            // The edges of the patch, in the hive's own green: this is the way in.
            for (int s = 0; s < 2; s++)
            {
                c.posts[s] = new GameObject("Edge").transform;
                c.posts[s].SetParent(c.transform, false);
                var vein = new Sculpt();
                var p = new Vector3[9]; var r = new float[9];
                for (int b = 0; b < 9; b++) { float u = b / 8f; p[b] = new Vector3((Inner + (Outer - Inner) * u) * Tunnel.RingRadius, 0.12f * Mathf.Sin(u * 14f), -0.3f); r[b] = 0.03f + 0.09f * u; }
                r[0] = 0f;
                vein.Tube(p, r, 5);
                for (int b = 1; b < 8; b += 2) vein.Lump(p[b], new Vector3(0.24f, 0.15f, 0.15f), Quaternion.identity, 0.1f, 6, 4);
                Forms.Put(c.posts[s], "Vein", vein, Look.Glow(new Color(0.12f, 1f, 0.3f), 1.7f));
            }
            c.Draw(0f);
            g.AddHazard(c);
            return c;
        }

        float PatchAt(float at)
        {
            float t = Mathf.Clamp(at - WarnTime - 0.5f, 0f, Hold);
            if (!turns) return first + rate * t;
            float leg = (Hold - 0.5f) * 0.5f;      // halved, it turns half way and walks back
            return first + rate * (t < leg ? t : leg - (t - leg) * 0.85f);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            return r > Inner - hull && Mathf.Abs(Tunnel.Delta(PatchAt(at), Mathf.Atan2(p.y, p.x))) > PatchHalf - Mathf.Atan(hull / Mathf.Max(0.1f, r));
        }

        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.5f));
        public override float LaneAt(float angle) => Age >= LiveTo ? float.NaN : Age < WarnTime - 1.5f ? float.NaN : Tunnel.Delta(angle, PatchAt(Age + 0.12f)) + angle;

        protected override void Draw(float dt)
        {
            float patch = Patch, fall = Tunnel.EaseInOut((Warned01 - 0.15f) / 0.85f) * (1f - Left01);
            for (int i = 0; i < Threads; i++)
            {
                float a = i * Tunnel.TwoPi / Threads, d = Mathf.Abs(Tunnel.Delta(patch, a));
                // By the patch they lift out of its way and drop again behind it.
                float want = d > PatchHalf + 0.05f ? fall : 0f;
                down[i] = Mathf.MoveTowards(down[i], want, dt * (Age < WarnTime ? 1.1f : 7f));
                float k = down[i];
                threads[i].gameObject.SetActive(k > 0.02f);
                threads[i].localPosition = Tunnel.Ring(a) * (Outer + 0.5f * (1f - k)) + Vector3.back * 0.1f;
                threads[i].localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 2.5f * Mathf.Sin(Age * 4f + i * 1.3f));
                threads[i].localScale = new Vector3(Mathf.Max(0.05f, k), 1f, 1f);
            }
            for (int s = 0; s < 2; s++)
            {
                posts[s].localRotation = Quaternion.Euler(0f, 0f, (patch + (s * 2 - 1) * PatchHalf) * Mathf.Rad2Deg);
                posts[s].localScale = Vector3.one * Mathf.Max(0.01f, Mathf.Clamp01(Age / 0.4f) * (1f - Left01));
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 0.8f, 0.6f); Juice.I.Shake(0.2f); }
    }
}
