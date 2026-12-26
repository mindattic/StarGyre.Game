using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 46, CALDERA: the volcano was the shell of a basalt-armoured behemoth (RSG-T71, rebuilt in RSG-T243). It has hauled itself out
    /// of its broken mountain and holds on to the rim with both claws. Five magma vents stand along its humped shell; one swells white and
    /// lobs bombs that leave burning pools on the ring. With all five dead the crust over its heart cracks apart.
    /// </summary>
    public sealed class Pyroclast : KitBoss
    {
        static readonly Color Molten = new Color(1f, 0.3f, 0.03f), Ember = new Color(1f, 0.17f, 0.012f), WhiteHot = new Color(1f, 0.72f, 0.3f), Ash = new Color(0.12f, 0.1f, 0.1f);
        const int Vents = 5, NeckLinks = 5, Plates = 6, Toes = 4, Rafts = 5, ColumnKinds = 4;
        const float NeckLong = 0.74f, UpperLong = 3.3f, LowerLong = 3.1f, Buried = 8.5f, FullNeck = 26f;
        static readonly Vector3 HeartAt = new Vector3(0f, -1.75f, -2.45f);

        sealed class Vent
        {
            public Part Part;
            public float Heat, Turn;
            public Transform Crater, Swell;
            public Skeleton.Hinge Root;
            public readonly Skeleton.Beat Cough = new Skeleton.Beat(0.6f, 0.1f, 0.12f, 0.6f);
        }

        sealed class Fore
        {
            public float Side;
            public bool Lame;
            public Skeleton.Limb Arm;
            public Transform Hand;
            public readonly Skeleton.Hinge[] Toe = new Skeleton.Hinge[Toes];
            public readonly Skeleton.Beat Slam = new Skeleton.Beat(0.82f, 0.13f, 0.4f, 0.95f);
        }

        readonly Vent[] vents = new Vent[Vents];
        readonly Fore[] fores = new Fore[2];
        readonly Skeleton.Hinge[] breast = new Skeleton.Hinge[Plates];
        readonly Skeleton.Float[] rafts = new Skeleton.Float[Rafts];
        readonly Skeleton.Beat heave = new Skeleton.Beat(0.7f, 0.18f, 1f, 1f), lunge = new Skeleton.Beat(0.6f, 0.13f, 0.2f, 0.7f);
        readonly List<(Material M, Color Base, Color Light)> skins = new List<(Material, Color, Color)>();
        Skeleton.Float keel;
        Skeleton.Chain neck;
        Skeleton.Hinge turn, nod, jaw;
        Transform rise, trunk, throat, horn;
        Material basalt, slab, crust, hide, ash, scorched, melt, organ;
        float up, gape, gapeTo, yaw, yawRate, pitch, pitchRate, sweep = float.NaN, fire = 1f, fireWas = -1f, fireTo = 1f, list;
        Fallout fallout;

        protected override float Uptime => 0.9f;
        protected override bool HullTurns => false;
        protected override Surface Made => Surface.Rock;

        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        /// <summary>0 to 1, the same every time for the same two numbers.</summary>
        static float Odd(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.55f, 1f);

        // ---------------------------------------------------------------- the body

        /// <summary>A skin of its own, since the fire in its cracks flares and dies with it.</summary>
        Material Skin(Surface s, Color c, float tile, float glow, Color light)
        {
            var m = new Material(Skins.Of(s, c, tile, glow, light));
            skins.Add((m, c, light));
            return m;
        }

        void OnDestroy() { foreach ((Material m, _, _) in skins) Destroy(m); }

        protected override void Build()
        {
            Body.Radius = 3.2f;
            // Rock at a broad tile, so its pits are weathering and not holes; what is meant to be looked at is cracked crust.
            basalt = Skins.Of(Surface.Rock, new Color(0.22f, 0.19f, 0.185f), 8f, 0.04f);
            slab = Skins.Of(Surface.Rock, new Color(0.31f, 0.265f, 0.25f), 10f, 0.04f);
            ash = Skins.Of(Surface.Rock, new Color(0.5f, 0.45f, 0.4f), 6f, 0.05f);
            scorched = Skin(Surface.Molten, new Color(0.17f, 0.13f, 0.125f), 3.4f, 0.03f, Molten * 0.45f);
            crust = Skin(Surface.Molten, new Color(0.3f, 0.15f, 0.1f), 3.2f, 0.12f, Molten * 1.7f);
            hide = Skin(Surface.Molten, new Color(0.2f, 0.15f, 0.14f), 4.5f, 0.05f, Molten * 0.8f);
            melt = Skin(Surface.Molten, new Color(0.55f, 0.18f, 0.06f), 2.6f, 0.5f, new Color(1f, 0.42f, 0.08f) * 1.6f);
            organ = Skin(Surface.Molten, new Color(0.5f, 0.09f, 0.03f), 1.5f, 0.3f, new Color(1f, 0.34f, 0.05f) * 1.9f);
            BuildMountain();
            rise = NewNode("Rise");
            trunk = Joint(rise, "Trunk", P(0f, -0.5f, 0f));
            BuildTrunk();
            BuildShell();
            BuildBreast();
            BuildNeck();
            for (int i = 0; i < 2; i++) BuildFore(i);
            for (int i = 0; i < Vents; i++) BuildVent(i);
            keel = Bones.Hang(trunk, 0.42f, 0.62f);
            keel.Breath = 0.2f; keel.Roll = 1f;

            Heart("Heart", 58, Ember, 0.2f, HeartAt.z);
            Ride(Core, Joint(trunk, "Heart Seat", HeartAt));
            BuildHeart(Core.T);
        }

        /// <summary>
        /// A knot of half-molten muscle in the pit of its chest: a core and seven lobes that turn in on each other, with the light coming
        /// out of the furrows between them, slung in thick vessels that run back into the crust.
        /// </summary>
        void BuildHeart(Transform on)
        {
            Bit(on, "Core", MeshKit.Ico(0.6f, 2, 0.06f, 4), organ, P(0f, 0f, 0.08f));
            Mesh lobe = Foundry.Lathe("pyro lobe", 10, new Vector2(-0.5f, 0f), new Vector2(-0.42f, 0.17f), new Vector2(-0.16f, 0.31f), new Vector2(0.14f, 0.28f), new Vector2(0.42f, 0.13f), new Vector2(0.52f, 0f));
            for (int k = 0; k < 7; k++)
            {
                float a = k * Tunnel.TwoPi / 7f + 0.2f, b = a + Tunnel.TwoPi / 14f;
                Transform t = Bit(on, "Lobe", lobe, organ, Forge.Polar(a, 0.46f, -0.26f + 0.1f * Odd(k, 1)));
                t.localRotation = Quaternion.LookRotation(Forge.Polar(a + 0.5f, 0.75f, 0.75f), Vector3.back);
                t.localScale = Vector3.one * (0.9f + 0.3f * Odd(k, 2));
                Bit(on, "Vessel", Foundry.Rod("pyro vessel" + k, 7, 0.21f, 0.09f, Forge.Polar(a, 0.5f, 0.05f), Forge.Polar(a + 0.2f, 0.98f, -0.2f), Forge.Polar(a + 0.45f, 1.55f, 0.2f)), k % 2 == 0 ? hide : organ);
                Lamp(on, Foundry.Rod("pyro furrow" + k, 5, 0.075f, 0.02f, Forge.Polar(b, 0.12f, -0.52f), Forge.Polar(b + 0.06f, 0.38f, -0.44f), Forge.Polar(b + 0.02f, 0.66f, -0.2f), Forge.Polar(b, 0.8f, 0.1f)), Vector3.zero);
            }
        }

        /// <summary>One column of cooled lava, a metre out and a metre long: six-sided, broken across, its head worn round.</summary>
        static Mesh ColumnOf(int kind)
        {
            float a = 0.24f + 0.09f * kind, b = a + 0.34f;
            return Foundry.Lathe("pyro column" + kind, 6, new Vector2(0f, 1f), new Vector2(a, 0.98f), new Vector2(a + 0.02f, 0.88f), new Vector2(a + 0.04f, 0.97f), new Vector2(b, 0.95f), new Vector2(b + 0.015f, 0.86f),
                new Vector2(b + 0.03f, 0.94f), new Vector2(0.95f, 0.9f), new Vector2(1f, 0.74f), new Vector2(1.01f, 0f));
        }

        void Column(Transform on, Vector3 at, Vector3 way, float radius, float length, int seed)
        {
            Transform t = Bit(on, "Column", ColumnOf(seed % ColumnKinds), Odd(seed, 5) < 0.42f ? slab : basalt, at);
            t.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, Odd(seed, 9) * 14f);
            t.localScale = P(radius, radius, length);
        }

        /// <summary>
        /// What is left of the mountain it slept in: a broken ring of columns standing in the lava, in five pieces that shift against each
        /// other when it leans on them, with the melt running out between.
        /// </summary>
        void BuildMountain()
        {
            Transform m = NewNode("Mountain");
            for (int i = 0; i < Rafts; i++)
            {
                float mid = (i - 2) * 48f;
                Transform r = Joint(m, "Rim", P(0f, 0f, 0f));
                for (int k = 0; k < 15; k++)
                {
                    int seed = i * 40 + k, row = k % 3;
                    float a = (mid + ((k / 3) - 2f + (row - 1) * 0.33f) * 9.4f) * Mathf.Deg2Rad, s = Mathf.Sin(a), far = 1f + row * 0.13f;
                    float top = RimTop(s) - row * 1.5f - Odd(seed, 1) * 0.9f, foot = -16.5f;
                    Column(r, P(s * 8.7f * far, foot, 1.8f - Mathf.Cos(a) * 6f * far), Quaternion.Euler(Mathf.Cos(a) * -5f, 0f, s * -5f) * Vector3.up, 0.95f + 0.4f * Odd(seed, 2), top - foot, seed);
                }
                for (int k = 0; k < 3; k++)
                {
                    float a = (mid + (k - 1) * 15f + 4f) * Mathf.Deg2Rad, s = Mathf.Sin(a), y = RimTop(s), z = Mathf.Cos(a);
                    Vector3 At(float outward, float height) => P(s * 8.7f * outward, height, 1.8f - z * 6f * outward);
                    // Melt that has found a way out, and the skin it leaves.
                    Bit(r, "Fall", Foundry.Rod("pyro fall" + i + k, 6, 0.2f, 0.5f, At(0.85f, y - 0.3f), At(1.1f, y - 1.1f), At(1.27f, y - 3.4f), At(1.38f, y - 6.2f), At(1.46f, -15.5f)), k == 1 ? crust : melt);
                    Of("SpaceSphinx_ShieldPlate", slab).Fill(1.9f, 0.7f, 1.7f).Put(r, At(1.02f, y - 0.15f), P(18f * z, -a * Mathf.Rad2Deg, 14f * s + 20f * (Odd(i, k) - 0.5f)));
                }
                // The melt it stands in, seen over the rim.
                if (i == 2) Bit(r, "Melt", Foundry.Lathe("pyro melt", 18, new Vector2(-3f, 1.12f), new Vector2(0f, 0.95f), new Vector2(0.4f, 0.5f), new Vector2(0.5f, 0f)), crust, P(0f, -7.7f, 1.8f), P(-90f, 0f, 0f)).localScale = P(8.6f, 6f, 1f);
                Kitbash.Join(r);
                rafts[i] = Bones.Hang(r, 0.6f, 0.4f);
                rafts[i].Breath = 0.12f; rafts[i].Roll = 0.25f;
            }
        }

        /// <summary>How high the rim stands at a place round it: 0 in front of the heart, 1 or -1 at the sides.</summary>
        static float RimTop(float side) => -6.9f + 1.9f * side * side;

        void BuildTrunk()
        {
            Transform b = Joint(trunk, "Barrel", Vector3.zero);
            Bit(b, "Chest", Foundry.Hull("pyro chest", Rib(-2.35f, 3.5f, 3.5f, 1f, -1.6f), Rib(-1.3f, 5.4f, 5f, 1.5f, -1.2f), Rib(1.2f, 7f, 6.2f, 1.9f, -0.9f), Rib(4.2f, 4.6f, 4.4f, 1.3f, -0.8f)), hide);
            Bit(b, "Gut", Foundry.Hull("pyro gut", Rib(1.2f, 5f, 3.8f, 1.2f), Rib(3.6f, 6.2f, 4.8f, 1.5f, -0.1f), Rib(6f, 7f, 5.6f, 1.7f), Rib(9f, 6.6f, 5.4f, 1.6f, 0.3f)), hide, P(0f, 0f, 0.7f), P(90f, 0f, 0f));
            // Lapped belly bands under the heart, each broken in two down the middle.
            for (int k = 0; k < 4; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int seed = k * 2 + s; float w = 2.4f + k * 0.28f, y = -3.35f - k * 1f, z = -2.05f - k * 0.08f;
                    Bit(b, "Band", Foundry.Sheet("pyro band" + k + s, 7, 3, (u, v) => P(s * (0.14f + w * u), y - 0.95f * v + 0.22f * u + 0.13f * Mathf.Sin(u * 9f + seed), z - 0.3f * (1f - v) + 1.3f * u * u * u * u), (u, v) => 0.3f), k % 2 == 0 ? slab : basalt);
                }
            for (int s = -1; s <= 1; s += 2)
            {
                // Collar and shoulder armour, then ribs of cooled rock that come round and end beside the heart.
                Of("CraizanStar_Armor2", slab).Fill(2.9f, 1f, 2.8f).Mirror(s < 0).Put(b, P(s * 2.2f, 1.25f, -1.35f), P(-38f, 180f, s * 38f));
                Of("CraizanStar_Armor1", basalt).Fill(2.6f, 0.9f, 2.7f).Mirror(s < 0).Put(b, P(s * 3.1f, 0.15f, -1.05f), P(-30f, 180f, s * 72f));
                Of("SpaceExcalibur_Armor_01", slab).Fill(0.9f, 2.4f, 4f).Mirror(s < 0).Put(b, P(s * 3.2f, -3.2f, 0.2f), P(0f, 180f, s * -14f));
                for (int k = 0; k < 4; k++)
                {
                    float y = -0.25f - k * 0.78f;
                    Bit(b, "Rib", Foundry.Rod("pyro rib" + k + s, 7, 0.42f, 0.17f, P(s * 3.1f, y + 0.45f, -0.6f), P(s * 2.65f, y + 0.3f, -1.6f), P(s * 2.1f, y + 0.08f, -2.3f), P(s * 1.62f, y - 0.05f, -2.5f)), ash);
                }
                for (int k = 0; k < 6; k++) Column(b, P(s * (2.7f + 0.55f * (k % 3)), 0.9f - 0.5f * (k / 3) - 0.35f * (k % 3), -1.25f + 0.2f * (k % 3)), P(s * (0.5f + 0.3f * (k % 3)), 0.55f, -0.75f), 0.42f, 1.15f + 0.5f * Odd(k, s + 3), 300 + k * 2 + s);
            }
            Bit(b, "Socket", Foundry.Lathe("pyro socket", 9, new Vector2(0.5f, 0.6f), new Vector2(0f, 0.85f), new Vector2(-0.22f, 1.2f), new Vector2(-0.1f, 1.5f), new Vector2(0.5f, 1.7f)), crust, HeartAt + P(0f, 0f, 0.55f));
            Kitbash.Join(b);
        }

        /// <summary>The hump: melt under a hide of basalt columns, packed as they cool in nature, taller along the crown.</summary>
        void BuildShell()
        {
            Transform b = Joint(trunk, "Shell", Vector3.zero);
            Bit(b, "Melt", Foundry.Lathe("pyro under shell", 20, new Vector2(-1.95f, 2.75f), new Vector2(-1.1f, 3.85f), new Vector2(0.4f, 4.5f), new Vector2(2.4f, 4.15f), new Vector2(4.2f, 2.9f), new Vector2(5.4f, 0f)), crust);
            // Each row: how far back, how far out, which way it leans, how many.
            var rows = new[] { (Z: -1.75f, Out: 3.05f, Lean: -0.62f, N: 9), (Z: -0.75f, Out: 4.05f, Lean: -0.4f, N: 13), (Z: 0.75f, Out: 4.4f, Lean: 0f, N: 14), (Z: 2.25f, Out: 4.1f, Lean: 0.3f, N: 13), (Z: 3.7f, Out: 3.2f, Lean: 0.65f, N: 10) };
            for (int j = 0; j < rows.Length; j++)
                for (int k = 0; k < rows[j].N; k++)
                {
                    int seed = 500 + j * 30 + k;
                    float deg = Mathf.Lerp(-30f, 210f, (k + (j % 2) * 0.5f) / (rows[j].N - 0.5f)), a = deg * Mathf.Deg2Rad;
                    Vector3 at = Forge.Polar(a, rows[j].Out - 0.45f, rows[j].Z);
                    bool taken = false;
                    for (int v = 0; v < Vents; v++) if ((at - VentAt(v)).magnitude < 1.25f) taken = true;
                    if (taken) continue;
                    float crown = Mathf.Exp(-(deg - 90f) * (deg - 90f) / 2600f);
                    Column(b, at, Forge.Polar(a, 1f, rows[j].Lean + 0.12f * (Odd(seed, 3) - 0.5f)), 0.74f + 0.14f * Odd(seed, 2), 0.95f + 0.45f * crown + 0.6f * Odd(seed, 1), seed);
                }
            // The lip over its neck and shoulders.
            for (int k = 0; k < 7; k++)
            {
                float a = (90f + (k - 3) * 27f) * Mathf.Deg2Rad;
                Transform t = Of("SpaceSphinx_ShieldPlate", k % 2 == 0 ? slab : basalt).Fill(1.75f, 0.6f, 1.7f).Put(b, Forge.Polar(a, 2.75f, -2.1f));
                t.localRotation = Quaternion.LookRotation(Forge.Polar(a, 0.45f, -1f), Forge.Polar(a, 1f, 0.45f));
            }
            Kitbash.Join(b);
        }

        /// <summary>Six wedges of crust over the heart, meeting in the middle, each hinged at its outer edge.</summary>
        void BuildBreast()
        {
            for (int i = 0; i < Plates; i++)
            {
                float a = 30f + i * 60f; int seed = i;
                Transform p = Joint(trunk, "Crust plate", HeartAt + Forge.Polar(a * Mathf.Deg2Rad, 1.72f, -0.05f), P(0f, 0f, a - 90f));
                Bit(p, "Wedge", Foundry.Sheet("pyro wedge" + i, 6, 6, (u, v) =>
                {
                    float w = 1.86f * (1f - v) + 0.1f, tear = 0.09f * Mathf.Sin(v * 11f + seed) * (Mathf.Abs(u - 0.5f) * 2f);
                    return P((u - 0.5f) * w + tear, -1.68f * v, -0.85f * Mathf.Sin(v * 1.35f) - 0.16f * Mathf.Sin(u * Mathf.PI) - 0.08f * Mathf.Sin(u * 7f + v * 9f + seed));
                }, (u, v) => 0.24f), i % 2 == 0 ? slab : basalt);
                for (int k = 0; k < 3; k++) Column(p, P((k - 1) * 0.44f, -0.24f - 0.18f * (k % 2), -0.2f), P((k - 1) * 0.2f, 0.25f, -1f), 0.26f, 0.42f + 0.25f * Odd(i, k), 700 + i * 3 + k);
                Bit(p, "Knuckle", Foundry.Lathe("pyro wedge knuckle", 7, new Vector2(-0.55f, 0.16f), new Vector2(-0.4f, 0.27f), new Vector2(0.4f, 0.27f), new Vector2(0.55f, 0.16f)), ash, P(0f, 0.04f, 0.08f), P(0f, 90f, 0f));
                Kitbash.Join(p);
                breast[i] = Bones.Bend(p, Vector3.right, -3f, 128f, 1.3f, 0.4f);
            }
        }

        // ---------------------------------------------------------------- the head

        void BuildNeck()
        {
            var links = new Transform[NeckLinks];
            Transform on = trunk;
            for (int k = 0; k < NeckLinks; k++)
            {
                Transform l = links[k] = Joint(on, "Neck", k == 0 ? P(0f, 0.95f, -1.55f) : P(0f, 0f, NeckLong), P(8f, 0f, 0f));
                if (k == 0) l.localRotation = Quaternion.LookRotation(P(0f, 0.42f, -1f), Vector3.up);
                float w = 2.1f - 0.13f * k;
                Bit(l, "Muscle", Foundry.Hull("pyro neck" + k, Rib(-0.5f, w * 0.96f, w * 0.94f, w * 0.29f), Rib(0.25f, w * 1.06f, w * 1.03f, w * 0.32f), Rib(1f, w * 0.9f, w * 0.88f, w * 0.27f)), hide);
                Of("MeteorMantis_Shell", k % 2 == 0 ? basalt : scorched).Fill(w * 1.15f, 0.62f, 1.15f).Put(l, P(0f, w * 0.47f, 0.25f), P(-12f, 0f, 0f));
                Bit(l, "Throat band", Foundry.Hull("pyro throat" + k, Rib(-0.25f, w * 0.6f, 0.3f, 0.1f), Rib(0.55f, w * 0.72f, 0.36f, 0.12f)), ash, P(0f, -w * 0.5f, 0.1f), P(7f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Of("SpaceSphinx_ShieldCell", basalt).Fill(w * 0.75f, 0.34f, 0.95f).Mirror(s < 0).Put(l, P(s * w * 0.5f, w * 0.05f, 0.22f), P(-9f, 0f, s * -84f));
                    Column(l, P(s * w * 0.27f, w * 0.42f, 0.3f), P(s * 0.45f, 1f, -0.4f), 0.2f, 0.62f + 0.2f * Odd(k, s + 2), 800 + k * 2 + s);
                }
                Kitbash.Join(l);
                on = l;
            }
            // As thick as its head: it bends slowly and stops where it means to.
            neck = Bones.String(links, 2.4f, 0.9f, 0.05f);
            neck.Swim = P(0.8f, 0.6f, 0f); neck.Beats = 0.16f; neck.Waves = 0.25f;
            BuildHead(on);
        }

        /// <summary>A broad low skull, muzzle along +z: a slab of a brow over two slits, bull's horns, a horn on the nose, tusks in a deep jaw.</summary>
        void BuildHead(Transform on)
        {
            Transform yawing = Joint(on, "Atlas", P(0f, 0f, NeckLong)), head = Joint(yawing, "Head", Vector3.zero), h = Joint(head, "Skull", Vector3.zero);
            Bit(h, "Cranium", Foundry.Hull("pyro skull", Rib(-0.75f, 1.8f, 1.5f, 0.45f, 0.05f), Rib(0f, 2.5f, 1.75f, 0.52f, 0.1f), Rib(0.85f, 2.05f, 1.35f, 0.42f, 0.05f), Rib(1.75f, 1.5f, 1f, 0.32f, -0.05f), Rib(2.55f, 1.25f, 0.85f, 0.28f, -0.1f), Rib(2.85f, 0.85f, 0.5f, 0.18f, -0.12f)), scorched);
            Of("AstroEagle_Cockpit_Base_1", basalt).Fill(1.25f, 0.5f, 2.6f).Put(h, P(0f, 0.55f, 1.3f), P(10f, 0f, 0f));
            Of("CraizanStar_Armor1", scorched).Fill(2.3f, 0.65f, 1.7f).Put(h, P(0f, 0.92f, -0.1f), P(-4f, 0f, 0f));
            Bit(h, "Nose horn", Foundry.Rod("pyro nose horn", 8, 0.36f, 0f, P(0f, 0.2f, 2.05f), P(0f, 0.75f, 2.3f), P(0f, 1.3f, 2.3f), P(0f, 1.85f, 2.05f)), ash);
            for (int k = 0; k < 7; k++)
            {
                // A frill of columns behind the brow.
                float a = (90f + (k - 3) * 25f) * Mathf.Deg2Rad;
                Column(h, Forge.Polar(a, 0.72f, -0.35f), Forge.Polar(a, 1f, -0.75f), 0.32f, 1.3f - 0.1f * Mathf.Abs(k - 3) + 0.25f * Odd(k, 1), 900 + k);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(h, "Brow", Foundry.Hull("pyro brow", Rib(-0.75f, 0.5f, 0.45f, 0.14f), Rib(0f, 0.72f, 0.56f, 0.18f), Rib(0.8f, 0.3f, 0.3f, 0.1f)), slab, P(s * 0.86f, 0.63f, 0.85f), P(14f, s * -24f, s * -18f));
                Of("SpaceSphinx_ShieldPlate", basalt).Fill(1.2f, 0.4f, 1.6f).Mirror(s < 0).Put(h, P(s * 1.13f, -0.12f, 0.35f), P(0f, s * -6f, s * -84f));
                Bit(h, "Low horn", Foundry.Rod("pyro low horn" + s, 7, 0.26f, 0f, P(s * 1.05f, -0.2f, 0.1f), P(s * 1.65f, -0.25f, 0.2f), P(s * 2f, 0.05f, 0.75f)), ash);
                Bit(h, "Eye", MeshKit.Octa(0.27f, 0.075f, 0.14f), Look.Glow(new Color(1f, 0.42f, 0.06f), 2.6f), P(s * 0.86f, 0.27f, 1.18f), P(0f, s * 32f, s * 17f));
                Bit(h, "Nostril", MeshKit.Octa(0.13f, 0.08f, 0.09f), Look.Glow(Molten, 1.7f), P(s * 0.36f, 0.05f, 2.83f), P(0f, s * 20f, s * 28f));
                for (int k = 0; k < 5; k++) Bit(h, "Tooth", Foundry.Rod("pyro tooth", 6, 0.14f, 0f, Vector3.zero, P(0f, -0.22f, 0.03f), P(0f, -0.46f, -0.03f)), ash, P(s * (0.8f - k * 0.075f), -0.42f, 0.95f + k * 0.4f)).localScale = Vector3.one * (k == 3 ? 1.35f : 0.9f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Transform t = Joint(h, "Horn", P(s * 0.95f, 0.62f, -0.05f));
                Bit(t, "Horn", Foundry.Rod("pyro horn" + s, 9, 0.46f, 0f, P(s * -0.15f, 0f, 0f), P(s * 0.75f, 0.22f, -0.15f), P(s * 1.5f, 0.35f, 0.2f), P(s * 1.95f, 0.65f, 1f), P(s * 1.9f, 1.1f, 1.85f)), ash);
                Bit(t, "Boss", Foundry.Lathe("pyro horn boss", 8, new Vector2(-0.3f, 0.62f), new Vector2(0.12f, 0.6f), new Vector2(0.26f, 0.46f)), slab, P(s * 0.05f, 0f, 0f), P(0f, s * 90f, 0f));
                if (s > 0) { Kitbash.Join(t); horn = t; }
            }
            Kitbash.Join(h, horn);

            Transform j = Joint(head, "Jaw", P(0f, -0.42f, 0.05f));
            Bit(j, "Mandible", Foundry.Hull("pyro mandible", Rib(-0.35f, 1.8f, 0.7f, 0.2f), Rib(0.9f, 1.6f, 0.75f, 0.22f, -0.08f), Rib(2f, 1.2f, 0.6f, 0.2f, -0.02f), Rib(2.6f, 0.7f, 0.34f, 0.12f, 0.08f)), scorched, P(0f, -0.36f, 0f));
            Of("MeteorMantis_Shell", slab).Fill(1.35f, 0.4f, 1.8f).Put(j, P(0f, -0.72f, 1.15f), P(-6f, 0f, 180f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(j, "Tusk", Foundry.Rod("pyro tusk" + s, 7, 0.23f, 0f, P(s * 0.6f, -0.2f, 1.75f), P(s * 0.92f, 0.12f, 2.1f), P(s * 1f, 0.75f, 2.25f), P(s * 0.88f, 1.15f, 2.1f)), ash);
                for (int k = 0; k < 4; k++) Bit(j, "Tooth", Foundry.Rod("pyro low tooth", 6, 0.12f, 0f, Vector3.zero, P(0f, 0.18f, 0.02f), P(0f, 0.38f, -0.03f)), ash, P(s * (0.62f - k * 0.06f), -0.05f, 0.85f + k * 0.42f));
            }
            for (int k = 0; k < 3; k++) Column(j, P(0f, -0.6f, 0.4f + 0.6f * k), P(0f, -1f, -0.35f), 0.2f, 0.62f - 0.1f * k, 920 + k);
            Kitbash.Join(j);
            throat = Bit(j, "Throat", MeshKit.Ico(0.5f, 1), Look.Glow(WhiteHot, 1.9f), P(0f, 0.1f, 0.85f));
            jaw = Bones.Bend(j, Vector3.right, -1f, 40f, 1.9f, 0.6f);
            turn = Bones.Bend(yawing, Vector3.up, -20f, 20f, 1.2f, 0.95f);
            nod = Bones.Bend(head, Vector3.right, -26f, 22f, 1.3f, 0.95f);
        }

        // ---------------------------------------------------------------- limbs and vents

        void BuildFore(int i)
        {
            float s = i == 0 ? -1f : 1f;
            Fore f = fores[i] = new Fore { Side = s };
            Transform upper = Joint(trunk, "Foreleg", P(s * 3.3f, -0.95f, -0.85f)), lower = Joint(upper, "Shin", P(0f, 0f, UpperLong)), hand = f.Hand = Joint(lower, "Claw", P(0f, 0f, LowerLong));
            Bit(upper, "Shoulder", MeshKit.Ico(1.15f, 1, 0.16f, 3), hide);
            Bit(upper, "Muscle", Foundry.Hull("pyro upper", Rib(-0.3f, 1.7f, 1.8f, 0.55f), Rib(1f, 1.75f, 1.9f, 0.58f), Rib(2.7f, 1.35f, 1.4f, 0.44f), Rib(3.4f, 1.1f, 1.1f, 0.35f)), hide);
            Of("CraizanStar_Armor1", slab).Fill(2.1f, 0.9f, 2.5f).Put(upper, P(0f, 0.95f, 0.9f), P(6f, 0f, 0f));
            Of("StriderOx_Arm", basalt).Fill(0.7f, 1.3f, 2.9f).Put(upper, P(s * 0.8f, 0f, 1.6f));
            for (int k = 0; k < 5; k++) Column(upper, P((k % 3 - 1) * 0.55f, 0.8f, 0.2f + 0.45f * k), P((k % 3 - 1) * 0.4f, 1f, -0.25f), 0.36f, 0.85f + 0.4f * Odd(k, 4), 1000 + k);
            Bit(lower, "Elbow", Foundry.Lathe("pyro elbow", 9, new Vector2(-0.95f, 0.5f), new Vector2(-0.7f, 0.86f), new Vector2(0.7f, 0.86f), new Vector2(0.95f, 0.5f)), ash, default, P(0f, 90f, 0f));
            Bit(lower, "Forearm", Foundry.Hull("pyro forearm", Rib(-0.1f, 1.2f, 1.2f, 0.38f), Rib(1f, 1.75f, 1.75f, 0.55f), Rib(2.3f, 1.65f, 1.55f, 0.5f), Rib(3.1f, 1.3f, 1.1f, 0.36f)), hide);
            Of("SpaceSphinx_ShieldPlate", slab).Fill(1.8f, 0.6f, 2.3f).Put(lower, P(0f, 0.85f, 1.5f), P(-4f, 180f, 0f));
            for (int q = -1; q <= 1; q += 2) Of("SpaceSphinx_ShieldCell", basalt).Fill(1.5f, 0.42f, 2f).Mirror(q < 0).Put(lower, P(q * 0.86f, 0.1f, 1.6f), P(0f, 0f, q * -84f));
            for (int k = 0; k < 4; k++) Column(lower, P((k % 2 - 0.5f) * 0.6f, 0.9f, 0.5f + 0.5f * k), P((k % 2 - 0.5f) * 0.6f, 1f, -0.5f), 0.27f, 0.75f + 0.35f * Odd(k, 6), 1020 + k);
            Bit(lower, "Spur", Foundry.Rod("pyro spur", 7, 0.34f, 0f, Vector3.zero, P(0f, 0.5f, -0.5f), P(0f, 0.65f, -1.35f)), ash, P(0f, 0.35f, -0.1f));
            Bit(hand, "Palm", Foundry.Hull("pyro palm", Rib(-0.35f, 1.15f, 0.95f, 0.3f), Rib(0.35f, 1.95f, 0.95f, 0.32f), Rib(0.95f, 1.8f, 0.7f, 0.24f)), basalt);
            Of("MeteorMantis_Shell", slab).Fill(1.8f, 0.45f, 1.4f).Put(hand, P(0f, 0.48f, 0.25f), P(6f, 0f, 0f));
            var toes = new Transform[Toes];
            for (int k = 0; k < Toes; k++)
            {
                bool thumb = k == Toes - 1;
                Transform c = toes[k] = Joint(hand, "Talon", thumb ? P(s * 0.85f, -0.1f, 0f) : P((k - 1) * 0.62f, 0f, 0.8f), thumb ? P(12f, s * 62f, 0f) : P(0f, (k - 1) * 16f, 0f));
                Bit(c, "Toe", Foundry.Hull("pyro toe", Rib(-0.2f, 0.52f, 0.56f, 0.18f), Rib(0.45f, 0.6f, 0.62f, 0.2f, 0.06f), Rib(0.95f, 0.44f, 0.46f, 0.15f)), hide);
                Of("MeteorMantis_Shell", basalt).Fill(0.58f, 0.24f, 0.8f).Put(c, P(0f, 0.33f, 0.35f));
                Bit(c, "Nail", Foundry.Rod("pyro nail", 7, 0.25f, 0f, P(0f, 0.02f, 0.75f), P(0f, 0.12f, 1.25f), P(0f, -0.12f, 1.75f), P(0f, -0.62f, 2.05f)), ash);
                Kitbash.Join(c);
                f.Toe[k] = Bones.Bend(c, Vector3.right, -30f, 55f, 2f, 0.5f);
            }
            Kitbash.Join(hand, toes);
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            f.Arm = Bones.Arm(upper, lower, hand, 1.05f, 0.65f);
            f.Arm.Elbow = P(s, 0.35f, 0.25f);
        }

        static float VentAngle(int i) => (90f + (2 - i) * 38f) * Mathf.Deg2Rad;
        static Vector3 VentAt(int i) => Forge.Polar(VentAngle(i), 3.95f, -0.1f);

        /// <summary>A vent: a chimney of its own slag on the shell, columns crowded round its foot, and a crater that swells before it throws.</summary>
        void BuildVent(int i)
        {
            float a = VentAngle(i);
            Vent v = vents[i] = new Vent { Turn = a };
            Transform root = Joint(trunk, "Vent", VentAt(i));
            root.localRotation = Quaternion.LookRotation(Forge.Polar(a, 1f, -0.36f), Vector3.back);
            Bit(root, "Chimney", Foundry.Lathe("pyro chimney", 10, new Vector2(-0.4f, 1.35f), new Vector2(0.15f, 1.18f), new Vector2(0.24f, 1.26f), new Vector2(0.7f, 1.02f), new Vector2(0.78f, 1.1f), new Vector2(1.2f, 0.86f), new Vector2(1.45f, 0.8f), new Vector2(1.3f, 0f)), crust);
            for (int k = 0; k < 8; k++)
            {
                float b = k * Tunnel.TwoPi / 8f + 0.2f;
                Column(root, Forge.Polar(b, 1.18f, -0.5f), Forge.Polar(b, -0.16f, 1f), 0.36f + 0.1f * Odd(i, k), 1.2f + 0.75f * Odd(k, i + 3), 1100 + i * 8 + k);
            }
            Transform crater = v.Crater = Joint(root, "Crater", P(0f, 0f, 1.35f));
            Bit(crater, "Cup", Foundry.Lathe("pyro crater", 10, new Vector2(-0.15f, 0.8f), new Vector2(0.18f, 0.98f), new Vector2(0.5f, 0.9f), new Vector2(0.66f, 0.76f), new Vector2(0.6f, 0.6f), new Vector2(0.25f, 0.5f), new Vector2(0f, 0f)), basalt);
            for (int k = 0; k < 7; k++)
            {
                float b = k * Tunnel.TwoPi / 7f + i;
                Bit(crater, "Slag", Stones.Mesh(0.24f, 0, 0.3f, k), k % 2 == 0 ? slab : basalt, Forge.Polar(b, 0.82f, 0.52f + 0.1f * Odd(k, i))).localScale = P(1f, 1f, 1.5f);
            }
            Kitbash.Join(crater);
            v.Swell = Bit(crater, "Swell", MeshKit.Ico(0.62f, 1, 0.1f, 1), Look.Glow(WhiteHot, 3f), P(0f, 0f, 0.5f));
            v.Swell.localScale = Vector3.one * 0.01f;
            Kitbash.Join(root, crater);
            v.Root = Bones.Bend(root, Vector3.right, -16f, 16f, 1.8f, 0.45f);

            v.Part = WeakPoint("Vent " + (i + 1), a, 0.33f, 9, Ember, 0.9f, -1f, 1.2f);
            Ride(v.Part, crater);
            Lamp(v.Part.T, MeshKit.Ico(0.54f, 1, 0.1f, 2), P(0f, 0f, 0.38f));
            // Melt slopping over the lip and down the chimney.
            for (int k = 0; k < 4; k++)
            {
                float b = k * Tunnel.TwoPi / 4f + 0.5f, c = b + 0.22f * (k % 2 == 0 ? 1f : -1f);
                Lamp(v.Part.T, Foundry.Rod("pyro run" + k, 5, 0.15f, 0.06f, Forge.Polar(b, 0.45f, 0.52f), Forge.Polar(b, 0.8f, 0.7f), Forge.Polar(b, 1.02f, 0.34f), Forge.Polar(c, 0.97f, -0.2f), Forge.Polar(c, 1.2f, -0.75f)), Vector3.zero);
            }
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            heave.Tick(dt); lunge.Tick(dt);
            foreach (Fore f in fores) f.Slam.Tick(dt);
            bool dying = State != St.Fight && State != St.Intro;
            if (!dying)
            {
                // It drags itself up out of the mountain as it arrives, hands on the rim first.
                up += dt;
                rise.localPosition = Vector3.down * (Buried * (1f - Tunnel.EaseInOut(Mathf.Clamp01((up - 1.2f) / 2f))));
                PoseBody(dt);
            }
            PoseVents(dt, dying);
            gape = Mathf.MoveTowards(gape, gapeTo, dt * 2.6f);
            jaw.Aim = gape * 36f + 2f + 2f * Mathf.Sin(FightTime * 1.1f);
            throat.localScale = Vector3.one * (0.02f + gape * (1f + 0.1f * Mathf.Sin(FightTime * 17f)));
            for (int i = 0; i < Plates; i++)
                if (!breast[i].Limp) breast[i].Aim = CoreOpen || dying ? 98f + 14f * Odd(i, 2) + 4f * Mathf.Sin(FightTime * 3.4f + i) : 1.5f + 2f * Mathf.Sin(FightTime * 1.4f - i * 0.5f);
            Core.T.localScale = Vector3.one * (1f + 0.1f * Mathf.Pow(Mathf.Abs(Mathf.Sin(FightTime * (CoreOpen ? 3.1f : 1.6f))), 5f));

            fire = Mathf.MoveTowards(fire, fireTo, dt * 0.7f);
            float now = fire * (1f + 0.12f * Mathf.Sin(FightTime * 1.4f)) + 0.35f * Mathf.Max(0f, heave.Blow);
            if (Mathf.Abs(now - fireWas) < 0.004f) return;
            fireWas = now;
            foreach ((Material m, Color c, Color light) in skins)
            {
                m.SetColor("_LightColor", light * now);
                m.SetColor("_BaseColor", Color.Lerp(c * 0.45f, c, now));
            }
        }

        /// <summary>A vent draws in, swells and whitens, then coughs: the chimney kicks and the crater snaps back.</summary>
        void PoseVents(float dt, bool dying)
        {
            for (int i = 0; i < Vents; i++)
            {
                Vent v = vents[i];
                v.Cough.Tick(dt);
                v.Heat = Mathf.MoveTowards(v.Heat, v.Cough.Draw > 0f ? 1f : 0f, dt * (v.Cough.Draw > 0f ? 1.7f : 4f));
                if (!v.Root.Limp) v.Root.Aim = 1.5f * Mathf.Sin(FightTime * 1.4f - i * 0.6f) + v.Cough.Mix(0f, -11f, 9f);
                if (!v.Part.Alive || dying) continue;
                v.Crater.localScale = Vector3.one * (1f + 0.34f * v.Heat + 0.03f * Mathf.Sin(FightTime * 2.2f + i));
                v.Swell.localScale = Vector3.one * (0.01f + 1.15f * v.Heat);
                if (Random.value < dt * (1.2f + 24f * v.Heat)) Effects.I.Sparks(v.Crater.position + v.Crater.forward * 0.6f, Random.value < 0.6f ? Molten : WhiteHot, 1);
            }
        }

        /// <summary>It breathes under the weight of the shell. Leaning, throwing and striking all start in the trunk; the limbs and neck answer.</summary>
        void PoseBody(float dt)
        {
            float t = FightTime, step = Mathf.Max(dt, 0.0001f), blow = 0f, draw = 0f;
            foreach (Fore f in fores) { blow += f.Slam.Mix(0f, -1f, 1f) * f.Side; draw += f.Slam.Mix(0f, 1f, -0.8f); }
            list = Mathf.MoveTowards(list, fores[1].Lame ? 1f : 0f, dt * 0.6f);
            keel.Lean = P(heave.Mix(0f, 9f, -10f) + draw * 5f + lunge.Mix(0f, 4f, -5f), blow * -5f, -3.5f * list + blow * -3f + 1.6f * Mathf.Sin(t * 0.55f));
            keel.Shift = P(0.3f * Mathf.Sin(t * 0.55f + 0.5f) + 0.35f * list, heave.Mix(0f, -0.55f, 0.35f) + draw * 0.35f, heave.Mix(0f, 0.9f, -0.5f) + lunge.Mix(0f, 0.5f, -0.6f));

            // It looks at you with the whole neck, and the skull makes up the rest.
            Vector3 mark = !float.IsNaN(sweep) ? Tunnel.Ring(sweep) : PlayerReady ? G.Player.Position : Vector3.zero;
            Vector3 to = trunk.InverseTransformPoint(mark) - neck.T.localPosition;
            yaw = Mathf.SmoothDamp(yaw, Mathf.Clamp(Mathf.Atan2(to.x, -to.z) * Mathf.Rad2Deg, -34f, 34f), ref yawRate, 0.55f, 60f, step);
            pitch = Mathf.SmoothDamp(pitch, Mathf.Clamp(Mathf.Atan2(to.y, -to.z) * Mathf.Rad2Deg, -22f, 26f), ref pitchRate, 0.6f, 50f, step);
            float tuck = lunge.Mix(0f, -30f, 16f) + heave.Mix(0f, 14f, -20f) - gape * 5f;
            neck.Bend = P(-pitch * 0.45f + tuck, Mathf.Clamp(-yaw * 0.6f, -FullNeck, FullNeck), yaw * 0.12f);
            turn.Aim = yaw * -0.4f;
            nod.Aim = -pitch * 0.55f - tuck * 0.45f + 0.8f * Mathf.Sin(t * 0.9f);
            foreach (Fore f in fores) PoseFore(f);
        }

        /// <summary>The claws hold the rim while the body moves over them, and leave it only to come down again.</summary>
        void PoseFore(Fore f)
        {
            float s = f.Side, t = FightTime, knead = Mathf.Sin(t * 0.8f + s);
            Vector3 rest = P(s * 6.3f, RimTop(0.72f) + 0.55f, -2.9f);
            if (f.Lame) rest = P(s * 4.4f, -4.6f + 0.12f * knead, -3.2f);
            Vector3 at = f.Slam.Mix(rest, P(s * 7.7f, 1.9f, -2.2f), P(s * 5.7f, RimTop(0.65f) + 0.35f, -4.4f));
            f.Arm.Reach = Quaternion.Inverse(trunk.localRotation) * (at - rise.localPosition - trunk.localPosition);
            // Palm down on the rock, claws toward you; drawn back it opens at you, and it comes down flat.
            Vector3 way = f.Slam.Mix(f.Lame ? P(-s * 0.5f, -0.9f, -0.6f) : P(s * 0.22f, -0.3f, -1f), P(s * 0.1f, 0.75f, -0.8f), P(-s * 0.05f, -0.38f, -1f));
            Quaternion held = transform.rotation * Quaternion.LookRotation(way, P(0f, 1f, -0.35f));
            f.Arm.Wrist = (Quaternion.Inverse(f.Hand.parent.rotation) * held).eulerAngles;
            for (int k = 0; k < Toes; k++) f.Toe[k].Aim = f.Slam.Mix((f.Lame ? 38f : 14f) + 5f * Mathf.Sin(t * 0.8f - k * 0.6f + s), -26f, 24f);
        }

        // ---------------------------------------------------------------- what is done to it

        protected override void OnPartDestroyed(Part p)
        {
            foreach (Vent v in vents)
            {
                if (v.Part != p) continue;
                // The crater is blown off the chimney; what is left smokes.
                Vector3 at = v.Crater.position;
                Effects.I.Burst(at, Molten, 2.6f, 20, false);
                Effects.I.Burst(at, Ash, 2.2f, 12, false);
                v.Swell.gameObject.SetActive(false);
                Bones.Shed(v.Crater, trunk.TransformDirection(Forge.Polar(v.Turn, 6f, -2f)) + Vector3.up * 3f, 2.4f);
                Ride(p, Joint(v.Root.T, "Stump", P(0f, 0f, 1.4f)));      // it burns there, not where the crater falls
                v.Root.Kick(-260f);
                keel.Kick(P(-Mathf.Cos(v.Turn) * 2f, -Mathf.Sin(v.Turn) * 2f, 1.5f), P(14f, 0f, Mathf.Cos(v.Turn) * 26f));
            }
            Bones.Jolt(0.8f);
            neck.Crack(P(-90f, 0f, 0f));
            if (AnyPartAlive) return;
            CoreOpen = true;
            fireTo = 1.7f;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.6f);
            Juice.I.Shake(0.5f);
            Juice.I.Flash(Molten, 0.3f);
            // Two wedges are thrown clear and the rest are forced open.
            for (int i = 0; i < Plates; i++)
            {
                breast[i].Kick(420f);
                if (i % 3 != 1) continue;
                breast[i].Limp = true;
                Bones.Shed(breast[i].T, P(i == 1 ? 1f : -1f, 5f, -4f), 2.2f);
            }
            Effects.I.Burst(Core.T.position, WhiteHot, 2.6f, 22, false);
        }

        /// <summary>Half gone: a horn is broken off and the fire in it burns hotter. Its arm goes at the end of the round.</summary>
        protected override void OnHalved()
        {
            Effects.I.Burst(horn.position, Ash, 2f, 16, false);
            Bones.Shed(horn, P(5f, 5f, -1f), 2.6f);
            fireTo = Mathf.Max(fireTo, 1.35f);
            Bones.Jolt(1.2f);
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>The live vent nearest an angle, but not the one that has just thrown if there is another.</summary>
        Vent Nearest(float angle, Vent not = null)
        {
            Vent best = null;
            float near = float.MaxValue;
            foreach (Vent v in vents)
            {
                float d = Mathf.Abs(Tunnel.Delta(AimAt(v.Part), angle)) + (v == not ? 20f : 0f);
                if (v.Part.Alive && d < near) { best = v; near = d; }
            }
            return best;
        }

        Fallout Falls
        {
            get
            {
                if (fallout == null || fallout.Dead) G.AddHazard(fallout = Fallout.Create(G.HazardRoot));
                return fallout;
            }
        }

        /// <summary>Throws a bomb there, if that still leaves the ship a clear lane it can reach. The vent coughs either way.</summary>
        void Lob(Vector3 from, float angle, float flight, bool big)
        {
            Effects.I.Burst(from, Molten, 1.3f, 9, false);
            Effects.I.Burst(from, Ash, 1.1f, 5, false);
            AudioHub.I.Play(Sfx.Fire, 0.5f, 0.6f);
            Juice.I.Shake(0.14f);
            angle = Tunnel.Wrap(angle);
            Fallout.Blot blot = Fallout.Of(from, angle, flight, big);
            if (!Falls.Leaves(Ship, blot)) return;
            LavaBomb b = LavaBomb.Lob(G.HazardRoot, from, angle, flight, big);
            // Crusted over like the rest of it, with the melt only showing where the crust has split.
            foreach (MeshRenderer m in b.GetComponentsInChildren<MeshRenderer>())
            {
                if (m.name == "Core") { m.sharedMaterial = Look.Glow(Ember, 2f); m.transform.localScale = Vector3.one * 0.84f; }
                else if (m.name == "Crust") m.sharedMaterial = Skins.Of(Surface.Molten, new Color(0.3f, 0.13f, 0.08f), 1.3f, 0.15f, new Color(1f, 0.34f, 0.05f) * 1.8f);
                else if (m.name == "Plate") m.sharedMaterial = basalt;
            }
            blot.Bomb = b;
            Falls.Add(blot);
            G.AddHazard(b);
        }

        float Ship => PlayerReady ? G.Player.Angle : 0f;

        /// <summary>Waits for the ring to be clear of bombs and pools, so what takes the whole of it never meets them.</summary>
        IEnumerator Settle() { while (Falls.Any) yield return null; }

        IEnumerator Cough(Vent v, float angle, float flight, bool big)
        {
            v.Cough.Go();
            yield return Wait(0.7f);
            if (!v.Part.Alive) yield break;
            Lob(v.Crater.position + v.Crater.forward * 0.6f, angle, flight, big);
            keel.Kick(P(0f, -0.7f, 0.4f), P(3f, 0f, Mathf.Cos(v.Turn) * 7f));
        }

        /// <summary>
        /// Its own trick: it squeezes, a vent swells white, and bombs go up one after another, the first at you and the rest stepped out
        /// either side with room between. Each leaves a pool on the ring.
        /// </summary>
        IEnumerator Erupt(int count, float flight)
        {
            heave.Go();
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.6f);
            yield return Wait(0.2f);
            float centre = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
            Vent was = null;
            for (int i = 0; i < count; i++)
            {
                float angle = centre + (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 0.78f;
                Vent v = Nearest(angle, was);
                if (v == null) yield break;
                while (v.Cough.Busy) yield return null;      // the last ones left have to draw breath between
                StartCoroutine(Cough(v, angle, flight, i % 3 == 0));
                was = v;
                yield return Wait(0.26f);
            }
            yield return Wait(0.7f);
        }

        /// <summary>With no vents left it brings them up: the neck goes back, and the head throws one off its tongue.</summary>
        IEnumerator Spit(int count)
        {
            for (int i = 0; i < count; i++)
            {
                lunge.Go();
                gapeTo = 1f;
                yield return Wait(0.72f);
                float at = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
                Vector3 mouth = throat.position + throat.forward * 1.2f;
                Lob(mouth, at, 1.25f, true);
                if (Halved) { Lob(mouth, at + 0.8f, 1.4f, false); Lob(mouth, at - 0.8f, 1.4f, false); }
                yield return Wait(0.35f);
                gapeTo = 0.1f;
                yield return Wait(0.45f);
            }
            gapeTo = 0f;
        }

        /// <summary>A claw comes up, hangs, and falls on the rim. Where the shock comes out, the lava stands up in pillars.</summary>
        IEnumerator Slam(Fore f, float angle)
        {
            f.Slam.Go();
            AudioHub.I.Play(Sfx.Fire, 0.5f, 0.4f);
            // A pillar at you and one either side, less any that would shut you in with the pools.
            var at = new List<float>();
            for (int i = 0; i < 3; i++)
            {
                float a = Tunnel.Wrap(angle + (i == 2 ? -1f : i) * Tunnel.TwoPi / 3f);
                Fallout.Blot b = Fallout.Flat(a, 0.26f, 0.96f, 1.45f);
                if (!Falls.Leaves(Ship, b)) continue;
                Falls.Add(b);
                at.Add(a);
            }
            if (at.Count > 0) Slices(0.2f, Molten, 0.96f, 0.45f, at.ToArray());
            yield return Wait(0.95f);
            Land(f);
        }

        void Land(Fore f)
        {
            Vector3 at = f.Hand.position;
            Effects.I.Burst(at, Ash, 2f, 14, false);
            Effects.I.Sparks(at, WhiteHot, 8);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.6f);
            Juice.I.Shake(0.35f);
            keel.Kick(P(0f, 1.4f, 0f), P(-8f, 0f, f.Side * 14f));
            for (int i = 0; i < Rafts; i++)
            {
                float near = Mathf.Clamp01(1f - Mathf.Abs((i - 2) * 0.5f - f.Side * 0.7f));
                rafts[i].Kick(P(0f, -4.5f * near, 0f), P(-3f * near, 0f, 0f));
            }
        }

        IEnumerator Slams(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Fore f = fores[1].Lame ? fores[0] : fores[i % 2];
                yield return Slam(f, PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi);
                yield return Wait(fores[1].Lame ? 1.35f : 0.75f);
            }
        }

        /// <summary>A river of it from the mouth, carried round the ring; the neck goes with it.</summary>
        IEnumerator River()
        {
            const float Warned = 1.15f;
            float lasts = Halved ? 2.9f : 2.3f, rate = (Random.value < 0.5f ? 1f : -1f) * (Halved ? 1.15f : 0.9f), from = PlayerReady ? G.Player.Angle + Mathf.PI : Random.value * Tunnel.TwoPi;
            sweep = from;
            gapeTo = 1f;
            Warn();
            Cone(from, 0.3f, rate, lasts, Molten, Warned);
            yield return Wait(Warned);
            for (float t = 0f; t < lasts; t += Time.deltaTime)
            {
                sweep = from + rate * t;
                if (Random.value < Time.deltaTime * 26f) Effects.I.Sparks(throat.position + throat.forward, WhiteHot, 2);
                yield return null;
            }
            gapeTo = 0f;
            sweep = float.NaN;
            yield return Wait(0.5f);
        }

        protected override IEnumerator Round()
        {
            if (AnyPartAlive) yield return VentRound();
            else yield return HeartRound();
        }

        IEnumerator VentRound()
        {
            yield return Erupt(Halved ? 5 : 4, 1.5f);
            yield return Wait(1.1f);
            if (!AnyPartAlive) yield break;
            yield return Slams(2);
            yield return Settle();
            Vent v = Nearest(Ship);
            if (v == null) yield break;
            v.Cough.Go();
            yield return Wait(0.7f);
            yield return AimedBurst(() => v.Crater.position, Halved ? 4 : 3, 0.2f, 15f, () => !v.Part.Alive);
            yield return Wait(0.6f);
            if (!AnyPartAlive) yield break;
            yield return River();
        }

        /// <summary>Its heart is bare, and it throws everything it has.</summary>
        IEnumerator HeartRound()
        {
            yield return Spit(3);
            yield return Wait(0.8f);
            yield return Slams(2);
            yield return Settle();
            yield return SpiralStream(16, 0.4f, 0.08f, 13f, () => Core.T.position + Vector3.back);
            yield return Wait(0.6f);
            yield return River();
        }

        /// <summary>It rears up off the rim and comes down on it with both claws. One of them doesn't come back from it.</summary>
        protected override IEnumerator HalfTime()
        {
            yield return Settle();
            gapeTo = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.4f);
            yield return Wait(0.3f);
            foreach (Fore f in fores) f.Slam.Go();
            float gap = PlayerReady ? G.Player.Angle + (Random.value < 0.5f ? 0.9f : -0.9f) : 0f;
            Wave(Molten, 0.95f, 0.95f, 0.46f, gap, gap + Mathf.PI);
            yield return Wait(0.95f);
            foreach (Fore f in fores) Land(f);
            Juice.I.Shake(0.7f);
            Fore hurt = fores[1];
            Effects.I.Burst(hurt.Hand.position, Molten, 2f, 18, false);
            Bones.Shed(hurt.Toe[2].T, P(4f, 4f, -3f), 2.2f);
            hurt.Lame = true;
            yield return Wait(1f);
            gapeTo = 0f;
            yield return Wait(0.8f);
        }

        /// <summary>It roars until the vents run dry, loses its hold on the rim, goes down into the lava with its head last, and the mountain closes over it.</summary>
        protected override IEnumerator Die()
        {
            sweep = float.NaN;
            gapeTo = 1f;
            fireTo = 1.8f;
            keel.Lean = P(12f, 0f, 0f);
            keel.Shift = P(0f, 0.6f, 0.4f);
            neck.Bend = P(-46f, 0f, 0f);
            turn.Aim = 0f; nod.Aim = -8f;
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.4f);
            for (int i = 0; i < 15; i++)
            {
                // Every chimney spouts in turn, each time with less in it.
                float left = 1f - i / 15f;
                Transform v = vents[i * 2 % Vents].Root.T;
                Vector3 mouth = v.position + v.forward * 1.5f;
                for (int k = 0; k < 3; k++) Effects.I.Burst(mouth + v.forward * (0.9f * k * left), k == 0 ? WhiteHot : Molten, 0.5f + 1.5f * left, 7, false);
                vents[i * 2 % Vents].Root.Kick(-120f * left);
                AudioHub.I.Play(Sfx.Fire, 0.3f + 0.5f * left, 0.45f + 0.3f * left);
                Juice.I.Shake(0.1f + 0.25f * left);
                fireTo = 1.8f * left;
                yield return Wait(0.15f);
            }
            Core.T.gameObject.SetActive(false);
            fireTo = 0f;
            foreach (Vent v in vents) Effects.I.Burst(v.Root.T.position + v.Root.T.forward * 1.5f, Ash, 1.6f, 8, false);
            yield return Wait(0.35f);
            fores[1].Arm.Limp = true;
            keel.Lean = P(6f, 0f, -13f);
            AudioHub.I.Play(Sfx.Fire, 0.8f, 0.4f);
            yield return Wait(0.4f);
            const float Sinks = 2.6f;
            for (float t = 0f; t < Sinks; t += Time.deltaTime)
            {
                float down = t / Sinks;
                if (down > 0.2f) fores[0].Arm.Limp = true;
                rise.localPosition = Vector3.down * (22f * down * down);
                keel.Lean = P(6f + 22f * down, 0f, -13f - 6f * down);
                neck.Bend = P(-46f - 40f * down, 0f, 0f);
                gapeTo = 1f - down;
                // The rim breaks up from the front and follows it down.
                for (int i = 0; i < Rafts; i++) rafts[i].Shift = P((i - 2) * -0.5f * down, -11f * Mathf.Pow(Mathf.Clamp01(down * 1.5f - 0.3f - 0.08f * Mathf.Abs(i - 2)), 2f), 0f);
                if (Random.value < Time.deltaTime * 24f)
                {
                    Vector3 at = trunk.position + P(Random.Range(-6f, 6f), 0f, Random.Range(-4f, 3f));
                    at.y = transform.position.y - 7f - 5f * down;
                    Effects.I.Burst(at, Random.value < 0.6f ? Molten : Ash, Random.Range(1.2f, 2.4f), 9, false);
                }
                Juice.I.Shake(0.05f);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.45f);
            Juice.I.Shake(0.8f);
            for (int i = 0; i < 6; i++) Effects.I.Burst(transform.position + P((i - 2.5f) * 2.4f, -11f, 0f), i % 2 == 0 ? Molten : Ash, 3f, 14, false);
            HideAll();
        }
    }

    /// <summary>
    /// What Pyroclast has thrown, and where on the ring it leaves no room, from the sweep of each bomb as it comes down to the end of its
    /// pool. The boss asks it before it throws anything more, and the autopilot steers by it. It touches nothing itself.
    /// </summary>
    sealed class Fallout : Hazard
    {
        const float Pool = 0.24f, PoolTime = 1.7f, Wing = 0.12f, Lane = 0.3f, Reach = 1.3f;     // the first two are LavaBomb's

        internal sealed class Blot
        {
            public LavaBomb Bomb;
            public float Angle, Lo, Hi, Half, Lands, Ends;     // Lo and Hi while it comes down, Half once it is there
            public bool Thrown;
            public bool Down => Time.time >= Lands;
            public bool Gone => Time.time >= Ends || (Thrown && (Bomb == null || Bomb.Dead));
            public bool Covers(float a, float wide)
            {
                float d = Tunnel.Delta(Angle, a), lo = Down ? -Half : Mathf.Min(Lo, -Half), hi = Down ? Half : Mathf.Max(Hi, Half);
                return d > lo - wide && d < hi + wide;
            }
        }

        readonly List<Blot> blots = new List<Blot>();

        public static Fallout Create(Transform parent)
        {
            var go = new GameObject("Fallout");
            go.transform.SetParent(parent, false);
            return go.AddComponent<Fallout>();
        }

        public static Blot Flat(float angle, float half, float after, float until) => new Blot { Angle = angle, Half = half, Lands = Time.time + after, Ends = Time.time + until };

        /// <summary>A bomb comes down out of a high arc, so toward the sides of the ring it sweeps along it from above.</summary>
        public static Blot Of(Vector3 from, float angle, float flight, bool big)
        {
            Blot b = Flat(angle, Pool + Wing, flight, flight + PoolTime);
            b.Thrown = true;
            Vector3 to = Tunnel.Ring(angle);
            float size = big ? 0.95f : 0.65f;
            for (float u = 0.8f; u < 1f; u += 0.02f)
            {
                Vector3 at = Vector3.Lerp(from, to, u) + Vector3.up * ((big ? 7f : 5.5f) * 4f * u * (1f - u));
                if (Mathf.Abs(at.z) > size + 1.6f || Mathf.Abs(new Vector2(at.x, at.y).magnitude - Tunnel.RingRadius) > size + 1f) continue;
                float d = Tunnel.Delta(angle, Tunnel.AngleOf(at)), w = size / Tunnel.RingRadius + Wing;
                b.Lo = Mathf.Min(b.Lo, d - w);
                b.Hi = Mathf.Max(b.Hi, d + w);
            }
            return b;
        }

        public void Add(Blot b) => blots.Add(b);
        public bool Any { get { foreach (Blot b in blots) if (!b.Gone) return true; return false; } }

        /// <summary>With this one as well, is there still a lane the ship can fly to without crossing something that is already burning?</summary>
        public bool Leaves(float ship, Blot more)
        {
            for (int way = -1; way <= 1; way += 2)
                for (float d = 0f; d < Reach; d += 0.08f)
                {
                    float a = ship + way * d;
                    bool shut = false, free = !more.Covers(a, Lane);
                    foreach (Blot b in blots)
                    {
                        if (b.Gone) continue;
                        if (d > 0f && b.Down && b.Covers(a, 0f)) shut = true;
                        if (b.Covers(a, Lane)) free = false;
                    }
                    if (shut) break;
                    if (free) return true;
                }
            return false;
        }

        public override void Tick(float dt, Game game) => blots.RemoveAll(b => b.Gone);
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        public override bool Threatens(float angle, float within)
        {
            foreach (Blot b in blots) if (!b.Gone && Time.time + within > b.Lands - 0.3f && b.Covers(angle, 0f)) return true;
            return false;
        }
    }
}
