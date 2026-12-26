using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 38, DEEP HOLLOW: a breaching mech still working a mine that closed (RSG-T236). It stands across the last gallery on four
    /// braced legs, and on its turning chest carries two breaching arms, a hammer and a cutter, with a shuttered searchlight between the
    /// shoulders. It breaks the wall, the cracks run round the gallery, and where two of them meet the roof falls. Then the shutter goes
    /// up while it looks at what it did, and that is when it can be hurt.
    /// </summary>
    public sealed partial class Overseer : KitBoss
    {
        static readonly Color Ochre = new Color(0.6f, 0.36f, 0.1f), Search = new Color(0.3f, 0.7f, 1f), Amber = new Color(1f, 0.42f, 0.06f), Dust = new Color(0.36f, 0.3f, 0.34f), Crystal = new Color(0.1f, 0.75f, 0.42f);
        const int Slats = 5, Keys = 9;
        const float UpperArm = 5.2f, Forearm = 4.9f, HeadLong = 2.7f, Lip = -5.2f;

        /// <summary>A leg of two bones; its foot stays where it stands on the rock whatever the body does.</summary>
        sealed class Leg
        {
            public Skeleton.Limb Bones;
            public Transform Sole;
            public Vector3 Stands;      // on the rock, in the boss's own space
            public Quaternion Flat;
            public float Step = 9f;     // seconds since it last lifted
            public bool Down = true;
        }

        sealed class Arm
        {
            public Skeleton.Limb Bones;
            public Skeleton.Turret Head;
            public Transform Tool;      // the chisel that slides, or the cutter that spins
            public readonly Skeleton.Beat Blow = new Skeleton.Beat(0.75f, 0.13f, 0.5f, 0.95f);
            public Vector3 Shoulder, Rest, At;
            public float Spin, Ring;
        }

        /// <summary>The shutter over the searchlight: up while it is looking.</summary>
        sealed class Shutter : Lock
        {
            float left;
            public void Show(float seconds) => left = Mathf.Max(left, seconds);
            public override void Tick(float dt, KitBoss boss) => left -= dt;
            public override bool Open(Part p) => left > 0f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Open(p) ? ((Overseer)boss).G.Player.Angle : float.NaN;     // anywhere will do
        }

        // Built facing +z and turned to face you, so arm 0, at its own -x, is on the right of the picture.
        readonly Leg[] legs = new Leg[4];
        readonly Arm[] arms = new Arm[2];
        readonly Skeleton.Hinge[] slats = new Skeleton.Hinge[Slats], stacks = new Skeleton.Hinge[2];
        readonly Transform[] keys = new Transform[Keys], stackTop = new Transform[2];
        readonly Vector3[] keyRest = new Vector3[Keys];
        readonly bool[] shed = new bool[Keys];
        readonly List<MeshRenderer> workLights = new List<MeshRenderer>(), tubes = new List<MeshRenderer>();
        readonly Shutter shutter = new Shutter();
        Skeleton.Float frame;
        Skeleton.Hinge chestTurn, rackLid;
        Skeleton.Turret lamp, rivet;
        Transform mech, pelvis, chest, lens, rivetMuzzle, beacon;
        MeshRenderer beam, pool;
        Material ochre, steel, dark, black, hazard, rock, pale;
        Vector3 lookAt;
        float shutterUp, lean, quake, puffIn, stepIn = 1.5f;
        int nextArm, nextLeg;
        bool lastLight, lightsOut, down;

        protected override float Uptime => 0.32f;
        protected override bool HullTurns => false;

        static float Side(int i) => i % 2 == 0 ? -1f : 1f;
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Kitbash.Job Painted(string name, float shade = 1f) => Kitbash.Of(name).Paint(Livery.Grey, Ochre * shade, 0f);
        static Kitbash.Job Works(string name, float shade = 0.26f) => Kitbash.Of(name).Paint(Livery.Grey, new Color(shade * 1.08f, shade, shade * 0.95f), 0f);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe("overseer " + key, sides, line);
        }

        // ---------------------------------------------------------------- the gallery

        static float Rough(float a, float v) => 0.5f * Mathf.Sin(5f * a + 1.3f + v * 3f) + 0.32f * Mathf.Sin(11f * a + 0.4f + v * 7f) + 0.2f * Mathf.Sin(23f * a - v * 5f);

        /// <summary>A place on the broken rock face round the mouth of the gallery, in the boss's own space: v runs from the lip outward.</summary>
        internal static Vector3 Face(float a, float v) => Polar(a, 11f + 6.5f * v + 0.55f * Rough(a, v), Lip - 3.4f * v + 0.45f * Rough(a + 1f, v));

        /// <summary>A place on the wall inside it: v runs from the lip back into the dark.</summary>
        static Vector3 Wall(float a, float v) => Polar(a, 11f - 3.2f * v + 0.55f * Rough(a, -v), Lip + 12f * v + 0.45f * Rough(a + 1f, -v) * (1f - v));

        static Vector3 Polar(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        void BuildGallery()
        {
            Transform g = gallery = NewNode("Gallery");
            Bit(g, "Rock face", Foundry.Sheet("overseer face", 84, 6, (u, v) => Face(u * Tunnel.TwoPi, v), (u, v) => 0.7f), rock);
            Bit(g, "Wall", Foundry.Sheet("overseer wall", 84, 7, (u, v) => Wall(u * Tunnel.TwoPi, v), (u, v) => 0.7f), rock);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.399f, v = Mathf.Repeat(i * 0.618f, 1f) * 0.7f, size = 0.5f + 0.8f * Mathf.Repeat(i * 0.37f, 1f);
                Bit(g, "Boulder", Stones.Mesh(1f, 1, 0.24f, i % 6), rock, i % 2 == 0 ? Face(a, v) : Wall(a, v * 0.8f), P(i * 47f, i * 83f, i * 29f)).localScale = P(size, size * 0.7f, size * 0.85f);
            }
            // What the crew left: steel sets round the wall, bent where the ground has moved, and a string of dead lamps between them.
            for (int k = 0; k < 2; k++)
            {
                float v = 0.2f + 0.33f * k;
                for (int i = 0; i < 6; i++)
                {
                    if (k == 1 && i == 2) continue;     // this one has shed
                    float from = i * Tunnel.TwoPi / 6f + 0.04f;
                    var path = new Vector3[7];
                    for (int n = 0; n < path.Length; n++) { path[n] = Wall(from + n * 0.16f, v); path[n] -= Polar(from + n * 0.16f, 0.25f, 0f); }
                    Bit(g, "Steel set", Foundry.Rod($"overseer set {k} {i}", 4, 0.2f, 0.2f, path), steel);
                    Works("Bridge_TurretLock", 0.2f).Fill(0.9f, 0.7f, 0.6f).Put(g, path[0], P(0f, 0f, from * Mathf.Rad2Deg + 90f));
                }
            }
            for (int i = 0; i < 6; i++)
            {
                float a = 0.7f + i * 1.13f;
                for (int n = 0; n < 4; n++)
                    Bit(g, "Crystal", MeshKit.Octa(0.16f, 0.16f, 0.6f + 0.25f * n), Look.Lit(Crystal * 0.5f, 0.5f), Wall(a + n * 0.05f, 0.35f + 0.1f * (i % 3)), P(-40f + n * 24f, a * Mathf.Rad2Deg + 90f, n * 31f));
            }
            Kitbash.Join(g);
            for (int k = 0; k < Keys; k++)
            {
                // Loose ground over its head: it shivers at every blow, and comes down at the end.
                float a = Mathf.Lerp(0.2f, Mathf.PI - 0.2f, k / (Keys - 1f));
                keyRest[k] = Vector3.Lerp(Face(a, 0f), Wall(a, 0.35f), k % 3 * 0.5f);
                Transform t = keys[k] = Joint(g, "Loose rock", keyRest[k], P(0f, 0f, a * Mathf.Rad2Deg - 90f));
                for (int n = 0; n < 3; n++)
                    Bit(t, "Rock", Stones.Mesh(1f, 1, 0.26f, (k + n * 2) % 6), rock, P((n - 1) * 1f, 0.2f * n, 0.4f * (n % 2)), P(k * 40f, n * 70f, k * 21f)).localScale = P(1.15f - 0.2f * n, 0.9f, 1.1f);
                Kitbash.Join(t);
            }
            MeshKit.Child(transform, "Dust behind", Look.HaloCard, Look.Halo(new Color(0.5f, 0.36f, 0.3f), 0.42f), P(0f, 1f, 9f), Vector3.zero, 24f);
        }

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 4.4f;
            ochre = Skins.Of(Surface.Plate, Ochre * 0.8f, 1.7f, 0.03f);
            steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.29f, 0.28f), 1f, 0.03f);
            dark = Skins.Of(Surface.Plate, new Color(0.13f, 0.125f, 0.13f), 1.5f, 0.03f);
            pale = Skins.Of(Surface.Plate, new Color(0.5f, 0.48f, 0.44f), 1.2f, 0.04f);
            hazard = Skins.Of(Surface.Hazard, new Color(0.5f, 0.48f, 0.45f), 0.9f, 0.04f);
            rock = Skins.Of(Surface.Rock, new Color(0.13f, 0.108f, 0.14f), 6.5f, 0.03f);
            black = Look.Lit(new Color(0.02f, 0.018f, 0.02f));
            BuildGallery();
            mech = NewNode("Mech");
            mech.localRotation = Quaternion.Euler(0f, 180f, 0f);
            frame = Bones.Hang(mech, 0.6f, 0.5f);
            frame.Breath = 0.16f; frame.Roll = 0.8f;
            BuildPelvis();
            BuildChest();
            chestTurn = Bones.Bend(chest, Vector3.up, -34f, 34f, 0.8f, 0.5f);
            for (int i = 0; i < 4; i++) BuildLeg(i);
            for (int i = 0; i < 2; i++) BuildArm(i);
            BuildLamp();
            BuildRivetGun();
            for (int i = 0; i < 2; i++) BuildStack(i);
            BuildRack();
            BuildSecond();
            lookAt = P(0f, -4f, 0f);
        }

        void BuildPelvis()
        {
            pelvis = Joint(mech, "Pelvis", P(0f, -1.5f, 0f));
            Painted("GalacticLeopard_Main_Hold", 0.85f).Fill(6.2f, 2.5f, 4.8f).Put(pelvis, P(0f, -0.1f, 0f));
            Bit(pelvis, "Belly", Foundry.Hull("overseer belly", Rib(-2.3f, 2.4f, 1.1f, 0.35f), Rib(-0.6f, 3.4f, 1.6f, 0.45f), Rib(1.4f, 3.2f, 1.5f, 0.45f), Rib(2.4f, 2.3f, 0.9f, 0.3f, 0.15f)), dark, P(0f, -0.75f, 0f));
            Bit(pelvis, "Skid plate", Foundry.Hull("overseer skid", Rib(-1.7f, 1.8f, 0.25f, 0.1f), Rib(1.9f, 2f, 0.25f, 0.1f), Rib(2.6f, 1.5f, 0.2f, 0.08f, 0.3f)), steel, P(0f, -1.65f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Works("Storage_Capsule", 0.3f).Fill(0.9f, 0.9f, 2.9f).Put(pelvis, P(s * 1.75f, -1.35f, 0f));
                Works("SpaceSphinx_PipeSec", 0.3f).Fill(0.3f, 0.9f, 1.6f).Put(pelvis, P(s * 2.4f, -1.1f, 0.5f));
                Works("StriderOx_Support", 0.22f).Fill(1.3f, 0.6f, 0.9f).Put(pelvis, P(s * 1.1f, 0.5f, 2.35f));
                for (int k = 0; k < 4; k++) Bit(pelvis, "Bolt", Turned("bolt", 6, 0f, 0.1f, 0.08f, 0.09f, 0.08f, 0f), steel, P(s * (0.35f + k * 0.42f), -0.3f, 2.42f));
            }
            Bit(pelvis, "Stripe", MeshKit.Box(P(0.24f, 0.8f, 0.06f)), hazard, P(2f, -0.1f, 2.44f));
            Bit(pelvis, "Slewing ring", Turned("slew", 24, 0f, 1.7f, 0f, 2.15f, 0.22f, 2.15f, 0.26f, 1.85f, 0.5f, 1.85f, 0.5f, 0f), steel, P(0f, 1f, 0f), P(-90f, 0f, 0f));
            for (int k = 0; k < 16; k++) Bit(pelvis, "Ring stud", MeshKit.Box(P(0.16f, 0.14f, 0.16f)), dark, P(Mathf.Cos(k * 0.3927f) * 2f, 1.26f, Mathf.Sin(k * 0.3927f) * 2f), P(0f, -k * 22.5f, 0f));
            chest = Joint(pelvis, "Chest", P(0f, 1.5f, 0f));
            Kitbash.Join(pelvis, chest);
        }

        /// <summary>The bow of a bulk carrier, cut down and stood on the slewing ring: broad in the shoulder, a power pack behind, the empty cab
        /// on one side of the searchlight and the charge rack on the other.</summary>
        void BuildChest()
        {
            Painted("VoidWhale_Main_End").Fill(6.8f, 2.9f, 3.9f).Put(chest, P(0f, 1.5f, 0.3f));
            Painted("VoidWhale_Parts_Engine", 0.7f).Fill(3.6f, 2.9f, 3.8f).Put(chest, P(0f, 1.9f, -2.5f), P(0f, 180f, 0f));
            Bit(chest, "Breastplate", Foundry.Hull("overseer breast", Rib(0f, 3.6f, 1.7f, 0.5f), Rib(0.35f, 3.3f, 1.4f, 0.45f), Rib(0.55f, 2.4f, 0.8f, 0.3f, 0.1f)), dark, P(0f, 0.95f, 2.1f), P(8f, 0f, 0f));
            Of("SpaceSphinx_ShieldPlate", steel).Fill(2.4f, 0.4f, 1.3f).Put(chest, P(-0.9f, 2.35f, 2.05f), P(38f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Works("Cylinderical_CoreShort", 0.34f).Fill(2.6f, 2.6f, 1.5f).Put(chest, P(s * 3.7f, 1.5f, 0.5f), P(0f, s * 90f, 0f));
                Of("SpaceExcalibur_Armor_01", ochre).Fill(0.5f, 1.7f, 2.4f).Mirror(s < 0).Put(chest, P(s * 2.55f, 0.9f, 2f), P(0f, s * -38f, 0f));
                Works("HyperFalcon_Vents", 0.2f).Fill(1.2f, 0.3f, 1.4f).Put(chest, P(s * 1.7f, 3f, -1.2f));
                Works("VoidWhale_Parts_Pipe", 0.36f).Fill(0.24f, 3.2f, 0.24f).Put(chest, P(s * 2.1f, 2.9f, -1.4f), P(76f, 0f, s * 6f));
                Bit(chest, "Hose", Foundry.Rod("overseer hose" + s, 6, 0.13f, 0.13f, P(s * 1.5f, 2.2f, 1.5f), P(s * 2.1f, 2.9f, 1.9f), P(s * 2.9f, 2.6f, 1.95f), P(s * 3.5f, 1.8f, 1.7f)), black);
            }
            // One shoulder still has its cowl. The other lost it, and shows the cable drum beneath.
            Painted("VoidWhale_Main_Corner", 0.95f).Fill(2.9f, 1.7f, 3.4f).Put(chest, P(-3.75f, 3f, 0.4f), P(0f, 0f, 14f));
            Bit(chest, "Cowl stripe", MeshKit.Box(P(1.9f, 0.2f, 0.06f)), hazard, P(-3.75f, 2.35f, 2.12f), P(0f, 0f, 14f));
            Bit(chest, "Cable drum", Turned("drum", 16, -0.9f, 0f, -0.9f, 0.95f, -0.75f, 0.95f, -0.72f, 0.66f, 0.72f, 0.66f, 0.75f, 0.95f, 0.9f, 0.95f, 0.9f, 0f), steel, P(3.5f, 3f, 0.2f), P(0f, 90f, 0f));
            for (int k = 0; k < 8; k++) Bit(chest, "Cable", Turned("winding", 14, -0.08f, 0.66f, 0f, 0.76f, 0.08f, 0.66f), dark, P(3.5f + (k - 3.5f) * 0.17f, 3f, 0.2f), P(0f, 90f, 0f));
            Bit(chest, "Hose", Foundry.Rod("overseer low hose", 6, 0.1f, 0.1f, P(-1.2f, 0.3f, 2.4f), P(-1.9f, -0.1f, 2.7f), P(-2.7f, 0.2f, 2.3f), P(-3.3f, 0.8f, 1.8f)), black);
            BuildCab();
            // The spoil boom, folded up behind.
            Works("Bridge_Truss", 0.34f).Fill(1f, 6.4f, 1f).Pivot(0f, -1f, 0f).Put(chest, P(-2.3f, 2.2f, -2.6f), P(-14f, 0f, 27f));
            Works("Storage_Hinge", 0.3f).Fill(0.6f, 1.9f, 0.8f).Put(chest, P(-2.2f, 2.3f, -2.6f), P(0f, 0f, 90f));
            beacon = Joint(chest, "Beacon", P(-1.9f, 4.6f, -0.9f));
            Bit(beacon, "Shade", MeshKit.Box(P(0.34f, 0.26f, 0.06f)), dark, P(0f, 0f, -0.12f));
            workLights.Add(Bit(beacon, "Flasher", MeshKit.Box(P(0.26f, 0.2f, 0.12f)), Look.Glow(Amber, 1.9f)).GetComponent<MeshRenderer>());
            for (int k = 0; k < 3; k++) workLights.Add(Bit(chest, "Work light", MeshKit.Box(P(0.16f, 0.4f, 0.06f)), Look.Glow(Amber, 1.4f), P(2.75f, 0.7f + k * 0.62f, 2.42f)).GetComponent<MeshRenderer>());
            Kitbash.Join(chest, beacon, workLights[1].transform, workLights[2].transform, workLights[3].transform);
        }

        /// <summary>A driver's cab under a rock guard, low behind the shoulder and turned away, so that it never pairs with the lamp as a second eye. There has been nobody in it for years.</summary>
        void BuildCab()
        {
            Transform cab = Joint(chest, "Cab", P(-1.7f, 2.65f, -0.6f), P(0f, -24f, 0f));
            Kitbash.Of("Bridge_Window").Fill(1.9f, 1.4f, 2.4f).Pivot(0f, -1f, 0f).Paint(Livery.Grey, Ochre * 0.9f, 0f).Put(cab);
            for (int s = -1; s <= 1; s += 2)
                Bit(cab, "Guard post", Foundry.Rod("overseer guard" + s, 6, 0.09f, 0.09f, P(s * 1.05f, -0.1f, 1.35f), P(s * 1.05f, 1.45f, 1.05f), P(s * 1.05f, 1.72f, 0.5f), P(s * 1.05f, 1.72f, -0.9f), P(s * 1.05f, 0f, -1.2f)), steel);
            for (int k = 0; k < 6; k++) Bit(cab, "Guard bar", MeshKit.Box(P(2.1f, 0.09f, 0.12f)), steel, P(0f, 1.74f, 0.85f - k * 0.34f));
        }

        /// <summary>Four heavy legs: the front pair stand steep and close, the hind pair reach out flat and wide to brace it.</summary>
        void BuildLeg(int i)
        {
            float s = Side(i);
            bool fore = i < 2;
            float up = fore ? 3.8f : 3.4f, low = fore ? 3.9f : 3.6f;
            Leg l = legs[i] = new Leg();
            float down = (fore ? 50f : 21f) * Mathf.Deg2Rad, a = s > 0f ? Mathf.PI + down : -down;     // it faces you, so its +x is at your left
            Vector3 there = Wall(a, fore ? 0.3f : 0.7f);
            Vector3 upright = -new Vector3(there.x, there.y, 0f).normalized;
            l.Stands = there + upright * 0.75f;
            l.Flat = Quaternion.LookRotation(Vector3.back, upright);
            Transform hip = Joint(pelvis, "Hip", fore ? P(s * 2.7f, -0.3f, 1.7f) : P(s * 2.8f, 0.25f, -1.7f)), shin = Joint(hip, "Shin", P(0f, 0f, up)), ankle = Joint(shin, "Ankle", P(0f, 0f, low));
            Works("Cylinderical_CoreShort", 0.3f).Fill(1.7f, 1.7f, 1.1f).Put(pelvis, hip.localPosition - P(s * 0.25f, 0f, 0f), P(0f, 90f, 0f));

            Of("Cylinderical_Joint", steel).Fill(1.25f, 1.4f, 1.25f).Put(hip);
            Works("StriderOx_Arm", 0.36f).Fill(1f, 1.3f, up).Put(hip, P(0f, 0f, up * 0.5f));
            Of("SpaceExcalibur_Armor_02", ochre).Fill(0.45f, 1.45f, up * 0.75f).Mirror(s < 0).Put(hip, P(s * 0.55f, 0.1f, up * 0.52f));
            Painted("VoidWhale_Parts_Buffer", 0.8f).Fill(1.15f, 0.8f, up * 0.6f).Put(hip, P(0f, 0.62f, up * 0.5f));

            // Between the knee's two cheeks the shin turns on a pin you can see.
            for (int k = -1; k <= 1; k += 2) Works("Cylinderical_CoreWide", 0.32f).Fill(1.35f, 1.35f, 0.3f).Put(shin, P(k * 0.55f, 0f, 0f), P(0f, 90f, 0f));
            Bit(shin, "Knee pin", Turned("pin", 10, -0.85f, 0f, -0.85f, 0.26f, 0.85f, 0.26f, 0.85f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            Works("ProtonLegacy_Arm", 0.32f).Fill(0.95f, 1.15f, low).Put(shin, P(0f, 0f, low * 0.5f));
            Of("SpaceExcalibur_Armor_01", ochre).Fill(1.1f, 0.4f, low * 0.7f).Put(shin, P(0f, 0.6f, low * 0.48f));
            Bit(shin, "Shin band", MeshKit.Box(P(1.16f, 0.1f, 0.36f)), hazard, P(0f, 0.84f, low * 0.62f));

            l.Sole = Joint(ankle, "Sole", Vector3.zero);
            Of("Cylinderical_Joint", steel).Fill(0.9f, 0.9f, 0.9f).Put(l.Sole);
            Works("Storage_Triangle", 0.34f).Fill(1.5f, 1.1f, 1.7f).Put(l.Sole, P(0f, -0.1f, 0f));
            Bit(l.Sole, "Pad", Foundry.Hull("overseer pad", Rib(-1.2f, 1.6f, 0.3f, 0.1f), Rib(-0.4f, 2.2f, 0.42f, 0.14f), Rib(0.7f, 2.2f, 0.42f, 0.14f), Rib(1.4f, 1.4f, 0.28f, 0.1f)), dark, P(0f, -0.6f, 0f));
            for (int k = 0; k < 5; k++)
            {
                float t = (k - 2f) * 0.62f;
                Bit(l.Sole, "Spade", Foundry.Rod("overseer spade", 5, 0.24f, 0.05f, P(0f, 0.15f, 0.7f), P(0f, 0f, 1.35f), P(0f, -0.4f, 1.8f), P(0f, -0.95f, 1.95f)), pale, P(0f, -0.55f, 0f), P(0f, t * Mathf.Rad2Deg, 0f));
            }
            Kitbash.Join(l.Sole);
            Kitbash.Join(shin, ankle);
            Kitbash.Join(hip, shin);
            l.Bones = Bones.Arm(hip, shin, ankle, 12f, 1f);
            l.Bones.Elbow = fore ? P(s * 0.9f, 0.75f, 0.5f) : P(s * 0.3f, 1f, -0.15f);
            Piston(hip, P(-s * 0.35f, 0.75f, up * 0.28f), shin, P(-s * 0.35f, 0.7f, low * 0.3f), 2.1f, 0.17f);
        }

        /// <summary>A breaching arm: shoulder, boom, forearm and rams, and on a gimbal at the end a rock hammer or a cutter.</summary>
        void BuildArm(int i)
        {
            float s = Side(i);
            Arm m = arms[i] = new Arm { Shoulder = P(s * 4.6f, 1.5f, 0.6f), Rest = i == 0 ? P(-6.1f, 4.5f, 4.4f) : P(5.5f, -1.5f, 5.2f) };
            m.At = Face(i == 0 ? 0.6f : Mathf.PI - 0.6f, 0.1f);
            Transform upper = Joint(chest, "Boom", m.Shoulder), lower = Joint(upper, "Forearm", P(0f, 0f, UpperArm)), hand = Joint(lower, "Wrist", P(0f, 0f, Forearm));
            Of("Cylinderical_Joint", steel).Fill(1.6f, 1.9f, 1.6f).Put(upper);
            Painted("VoidWhale_Parts_Arm").Fill(1.3f, 1.7f, UpperArm).Put(upper, P(0f, 0f, UpperArm * 0.5f));
            Of("SpaceExcalibur_Armor_02", dark).Fill(0.4f, 1.4f, 3f).Mirror(s < 0).Put(upper, P(s * 0.75f, 0.1f, 2.1f));
            Works("Hangars_BeamShort", 0.3f).Fill(0.3f, 4f, 0.4f).Put(upper, P(-s * 0.6f, -0.5f, 2.5f), P(90f, 0f, 0f));
            for (int k = -1; k <= 1; k += 2) Works("Cylinderical_CoreWide", 0.36f).Fill(1.6f, 1.6f, 0.36f).Put(lower, P(k * 0.72f, 0f, 0f), P(0f, 90f, 0f));
            Bit(lower, "Elbow pin", Turned("elbow pin", 10, -1.05f, 0f, -1.05f, 0.3f, 1.05f, 0.3f, 1.05f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            Works("MeteorMantis_Arm", 0.36f).Fill(1.05f, 1.35f, Forearm).Put(lower, P(0f, 0f, Forearm * 0.5f));
            Of("SpaceExcalibur_Armor_01", ochre).Fill(0.35f, 1.3f, 3.4f).Mirror(s < 0).Put(lower, P(s * 0.62f, 0.15f, 2.3f));
            Bit(lower, "Hose", Foundry.Rod("overseer arm hose", 6, 0.11f, 0.11f, P(0f, 0.7f, 0.3f), P(0.2f, 1.05f, 1.4f), P(-0.1f, 0.95f, 2.9f), P(0f, 0.55f, 4.3f)), black);
            Bit(lower, "Band", MeshKit.Box(P(1.2f, 1.42f, 0.34f)), hazard, P(0f, 0f, 4f));
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            m.Bones = Bones.Arm(upper, lower, hand, 2.4f, 0.55f);
            m.Bones.Elbow = P(s, i == 0 ? 0.9f : 0.45f, -0.3f);
            Piston(upper, P(0f, 1f, 1.5f), lower, P(0f, 0.85f, 1.5f), 2.9f, 0.2f);
            Piston(chest, P(s * 3.1f, 3f, 1f), upper, P(-s * 0.2f, 0.95f, 2.1f), 2.7f, 0.2f);

            Transform mount = Joint(hand, "Mount", Vector3.zero), head = Joint(mount, "Head", P(0f, 0f, 0.15f));
            Of("Cylinderical_Joint", steel).Fill(1.1f, 1.5f, 1.1f).Put(mount);
            Kitbash.Join(mount, head);
            if (i == 0) BuildHammer(m, head); else BuildCutter(m, head);
            m.Head = Bones.Gun(mount, head, 80f, 80f, 80f, 260f);
        }

        void BuildHammer(Arm m, Transform head)
        {
            Works("Cylinderical_CoreMain", 0.34f).Fill(1.3f, 1.3f, 2.1f).Put(head, P(0f, 0f, 0.55f));
            for (int s = -1; s <= 1; s += 2)
            {
                Painted("SpaceExcalibur_Armor_02", 0.9f).Fill(0.3f, 1.5f, 2.2f).Mirror(s < 0).Put(head, P(s * 0.75f, 0f, 0.5f));
                Bit(head, "Tie rod", Turned("tie rod", 8, -0.7f, 0f, -0.7f, 0.12f, 1.75f, 0.12f, 1.75f, 0f), steel, P(s * 0.45f, 0.68f, 0f));
            }
            Bit(head, "Collar", Turned("hammer collar", 14, 1.45f, 0f, 1.45f, 0.62f, 1.75f, 0.66f, 1.95f, 0.5f, 1.95f, 0.3f, 1.6f, 0.28f), dark);
            m.Tool = Joint(head, "Chisel", Vector3.zero);
            Bit(m.Tool, "Moil", Turned("moil", 10, 1.2f, 0f, 1.2f, 0.27f, 2.2f, 0.27f, 2.24f, 0.32f, 2.4f, 0.32f, 2.44f, 0.26f, 2.9f, 0.05f, 2.92f, 0f), pale);
            Kitbash.Join(m.Tool);
            Kitbash.Join(head, m.Tool);
        }

        /// <summary>A tapering cutter with its picks set in three spirals.</summary>
        void BuildCutter(Arm m, Transform head)
        {
            Works("SpaceSphinx_MainEngine", 0.32f).Fill(1.5f, 1.5f, 1.5f).Put(head, P(0f, 0f, 0.2f));
            Painted("VoidWhale_Parts_Cover", 0.85f).Fill(1.7f, 1.2f, 1.1f).Put(head, P(0f, 0.55f, 0.3f));
            Bit(head, "Bearing", Turned("cutter bearing", 16, 0.75f, 0f, 0.75f, 0.72f, 0.95f, 0.78f, 1.1f, 0.6f, 1.1f, 0f), steel);
            m.Tool = Joint(head, "Cutter", Vector3.zero);
            Bit(m.Tool, "Core", Turned("cutter core", 12, 1.05f, 0f, 1.05f, 0.7f, 1.3f, 0.92f, 1.8f, 0.86f, 2.3f, 0.58f, 2.6f, 0.2f, 2.65f, 0f), dark);
            for (int k = 0; k < 27; k++)
            {
                float t = k / 27f, a = k * 2.0944f + t * 4.2f, r = t < 0.25f ? Mathf.Lerp(0.72f, 0.9f, t * 4f) : Mathf.Lerp(0.9f, 0.25f, Mathf.Pow((t - 0.25f) / 0.75f, 1.6f));
                Vector3 at = Polar(a, r, 1.12f + t * 1.42f), way = (Polar(a, 1f, 0f) + P(-Mathf.Sin(a), Mathf.Cos(a), 0f) * 0.7f + Vector3.forward * (0.2f + t)).normalized;
                Bit(m.Tool, "Pick", Foundry.Rod("overseer pick", 5, 0.13f, 0.02f, Vector3.zero, P(0f, 0f, 0.2f), P(0f, 0f, 0.42f)), pale, at, Quaternion.LookRotation(way).eulerAngles);
            }
            Kitbash.Join(m.Tool);
            Kitbash.Join(head, m.Tool);
        }

        /// <summary>The searchlight: a wide flat lamp house in a yoke, five upright tubes in it, and five steel slats that shut across them.</summary>
        void BuildLamp()
        {
            Transform mount = Joint(chest, "Searchlight", P(0.95f, 3.4f, 0.7f)), house = Joint(mount, "Lamp house", P(0f, 1.05f, 0.1f));
            Works("Bridge_TurretHexagonal", 0.32f).Fill(2.5f, 0.5f, 2.5f).Put(mount, P(0f, 0.1f, 0f));
            Works("Bridge_TurretNeck", 0.26f).Fill(1.5f, 0.8f, 1.5f).Put(chest, P(0.95f, 3.1f, 0.7f));
            for (int s = -1; s <= 1; s += 2)
            {
                Of("Hangars_Rectangle", dark).Fill(0.3f, 1.7f, 0.7f).Pivot(0f, -1f, 0f).Put(mount, P(s * 1.62f, 0.2f, 0f), P(0f, 0f, s * 4f));
                Bit(mount, "Trunnion", Turned("trunnion", 10, -0.25f, 0f, -0.25f, 0.24f, 0.25f, 0.24f, 0.25f, 0f), steel, P(s * 1.55f, 1.05f, 0.1f), P(0f, 90f, 0f));
            }
            Kitbash.Join(mount, house);

            Painted("GalacticLeopard_Parts_Silo", 0.8f).Fill(2.7f, 1.35f, 1.7f).Put(house, P(0f, 0f, -0.35f), P(0f, 180f, 0f));
            Bit(house, "Recess", MeshKit.Box(P(2.6f, 1.26f, 0.06f)), black, P(0f, 0f, 0.5f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(house, "Rail", Foundry.Hull("overseer lamp rail", Rib(-0.35f, 3f, 0.2f, 0.05f), Rib(0.4f, 3f, 0.2f, 0.05f)), steel, P(0f, s * 0.74f, 0.75f));
                Bit(house, "Cheek", Foundry.Hull("overseer lamp cheek", Rib(-0.4f, 0.2f, 1.6f, 0.05f), Rib(0.5f, 0.2f, 1.4f, 0.05f)), dark, P(s * 1.42f, 0f, 0.75f));
                Works("SpaceExcalibur_Tiny_Thrusters", 0.22f).Fill(0.9f, 0.5f, 0.8f).Put(house, P(s * 0.75f, 0.85f, -0.4f));
            }
            Bit(house, "Hood", Foundry.Sheet("overseer hood", 6, 2, (u, v) => P(Mathf.Lerp(-1.6f, 1.6f, u), 0.98f - 0.26f * v - 0.2f * Mathf.Pow(2f * u - 1f, 4f), 0.5f + 1.05f * v), (u, v) => 0.07f), ochre);
            lens = Joint(house, "Lens", P(0f, 0f, 0.72f));
            var keep = new List<Transform> { lens };
            for (int k = 0; k < Slats; k++)
            {
                Transform t = Joint(house, "Slat", P(0f, (k - (Slats - 1) * 0.5f) * 0.265f, 1.05f));
                Bit(t, "Blade", Foundry.Hull("overseer slat", Rib(-0.05f, 2.58f, 0.27f, 0.03f), Rib(0.02f, 2.58f, 0.27f, 0.03f), Rib(0.06f, 2.5f, 0.14f, 0.02f)), steel);
                for (int s = -1; s <= 1; s += 2) Bit(t, "Lug", MeshKit.Box(P(0.1f, 0.16f, 0.2f)), dark, P(s * 0.8f, 0f, -0.02f));
                Kitbash.Join(t);
                slats[k] = Bones.Bend(t, Vector3.right, -2f, 84f, 4f, 0.4f);
                keep.Add(t);
            }
            Kitbash.Join(house, keep.ToArray());
            lamp = Bones.Gun(mount, house, 85f, 75f, 60f, 210f);

            Heart("Searchlight", 60, Search, 0.12f);
            Guard(shutter, Core);
            Ride(Core, lens);
            for (int k = 0; k < 5; k++)
            {
                Vector3 at = P((k - 2f) * 0.48f, 0f, 0f);
                Mesh tube = Foundry.Hull("overseer tube", Rib(-0.08f, 0.3f, 1.1f, 0.08f), Rib(0.08f, 0.22f, 1f, 0.08f));
                Lamp(Core.T, tube, at);
                // The kit darkens a dead boss's lamp; these burn through its last look.
                MeshRenderer t = Bit(lens, "Last light", tube, Look.Glow(Search, 2.2f), at + P(0f, 0f, 0.02f)).GetComponent<MeshRenderer>();
                t.enabled = false;
                tubes.Add(t);
            }
            beam = MeshKit.Child(transform, "Beam", Look.HaloCard, Look.Halo(new Color(0.55f, 0.8f, 1f), 0.2f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            pool = MeshKit.Child(transform, "Pool", Look.HaloCard, Look.Halo(new Color(0.55f, 0.8f, 1f), 0.45f), Vector3.zero, Vector3.zero, 7f).GetComponent<MeshRenderer>();
            beam.enabled = pool.enabled = false;
        }

        void BuildRivetGun()
        {
            Transform mount = Joint(pelvis, "Bolt gun", P(-1.5f, -1.75f, 1.9f)), barrel = Joint(mount, "Barrel", P(0f, -0.25f, 0.1f));
            Works("Bridge_TurretBase", 0.3f).Fill(1f, 0.3f, 1f).Put(mount, Vector3.zero, P(0f, 0f, 180f));
            Kitbash.Join(mount, barrel);
            Of("GalacticLeopard_Parts_Turret", ochre).Fill(0.8f, 0.5f, 1.1f).Put(barrel);
            Works("Bridge_TurretGattling", 0.3f).Fill(0.34f, 0.34f, 1.5f).Put(barrel, P(0f, 0f, 1f));
            Kitbash.Join(barrel);
            rivetMuzzle = Joint(barrel, "Muzzle", P(0f, 0f, 1.8f));
            rivet = Bones.Gun(mount, barrel, 80f, 70f, 70f, 220f);
        }

        void BuildStack(int i)
        {
            float tall = i == 0 ? 2.9f : 2.1f;
            Transform t = Joint(chest, "Stack", P(1.1f + i * 0.85f, 3f, -2.3f - i * 0.3f), P(-6f, 0f, -7f));
            Bit(t, "Pipe", Turned("stack" + i, 10, 0f, 0f, 0f, 0.36f, 0.35f, 0.36f, 0.4f, 0.25f, tall * 0.5f, 0.25f, tall * 0.53f, 0.31f, tall * 0.6f, 0.31f, tall * 0.62f, 0.25f, tall, 0.27f, tall, 0.2f, tall - 0.4f, 0.18f, tall - 0.4f, 0f), steel, Vector3.zero, P(-90f, 0f, 0f));
            for (int k = 0; k < 5; k++) Bit(t, "Heat shield", MeshKit.Box(P(0.1f, tall * 0.34f, 0.05f)), dark, P(Mathf.Cos(k * 0.6f + 0.35f) * 0.36f, tall * 0.34f, Mathf.Sin(k * 0.6f + 0.35f) * 0.36f), P(0f, 90f - (k * 0.6f + 0.35f) * Mathf.Rad2Deg, 0f));
            Kitbash.Join(t);
            stackTop[i] = Joint(t, "Mouth", P(0f, tall, 0f));
            stacks[i] = Bones.Bend(t, Vector3.forward, -70f, 70f, 2.6f, 0.25f);
        }

        /// <summary>Blasting charges, eight in a box under a sprung lid.</summary>
        void BuildRack()
        {
            Transform r = Joint(chest, "Charge rack", P(3.5f, 4.05f, -0.9f), P(-24f, 0f, 0f));
            Works("CraizanStar_MissileLauncher", 0.26f).Fill(1.9f, 0.7f, 1.6f).Put(r, P(0f, -0.35f, 0f));
            Works("Bridge_TurretRockets", 0.24f).Fill(1.7f, 0.95f, 1.5f).Put(r, P(0f, 0.15f, 0f));
            Transform lid = Joint(r, "Lid", P(0f, 0.66f, 0.8f));
            Bit(lid, "Door", Foundry.Hull("overseer lid", Rib(0f, 1.75f, 0.95f, 0.08f), Rib(0.1f, 1.7f, 0.9f, 0.1f)), ochre, P(0f, -0.48f, 0f));
            Bit(lid, "Stripe", MeshKit.Box(P(1.4f, 0.2f, 0.04f)), hazard, P(0f, -0.7f, 0.12f));
            Kitbash.Join(lid);
            Kitbash.Join(r, lid);
            rackLid = Bones.Bend(lid, Vector3.right, -110f, 1f, 2.6f, 0.35f);
        }

        /// <summary>A hydraulic ram from one place to another.</summary>
        void Piston(Transform on, Vector3 at, Transform to, Vector3 there, float length, float thick)
        {
            Transform barrel = Joint(on, "Ram", at), rod = Joint(to, "Rod", there);
            string key = $"{length} {thick}";
            Bit(barrel, "Barrel", Turned("ram " + key, 9, -thick, 0f, -thick, thick, length * 0.62f, thick, length * 0.66f, thick * 1.25f, length * 0.74f, thick * 1.25f, length * 0.74f, 0f), dark);
            Bit(rod, "Rod", Turned("rod " + key, 8, -thick, 0f, -thick, thick * 1.1f, thick, thick * 1.1f, thick, thick * 0.55f, length * 0.9f, thick * 0.55f, length * 0.9f, 0f), pale);
            Bones.Push(barrel, rod);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            bool dying = State != St.Fight && State != St.Intro;
            if (Form == 1) CoreOpen = State == St.Fight && shutter.Open(Core);
            Vector3 mark = PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 17f;
            foreach (Arm m in arms) m.Blow.Tick(dt);
            if (!dying && !dug) PoseBody();
            if (!dug) for (int i = 0; i < 2; i++) PoseArm(i, dt, mark, dying);
            if (!free) PoseLegs(dt, dying);

            for (int k = 0; k < Slats; k++) slats[k].Aim = shutterUp > k * 0.12f ? 82f : 0f;       // they go up one after another, lowest first
            bool looking = shutterUp > 0f || lastLight;
            if (looking) lamp.Track(lookAt); else lamp.Rest();
            if (!rivet.Limp) rivet.Track(mark);
            if (!stacks[0].Limp) stacks[0].Aim = Mathf.Sin(FightTime * 31f) * 0.5f;
            stacks[1].Aim = Mathf.Sin(FightTime * 27f) * 0.6f;
            beacon.localRotation = Quaternion.Euler(0f, FightTime * (down ? 0f : 210f), 0f);
            foreach (MeshRenderer r in workLights) r.enabled = !lightsOut && !(Halved && Mathf.PerlinNoise(FightTime * 6f, 2f) > 0.6f);
            ShineBeam();

            quake = Mathf.MoveTowards(quake, 0f, dt * 1.6f);
            for (int k = 0; k < Keys; k++)
                if (!shed[k]) keys[k].localPosition = keyRest[k] + Random.insideUnitSphere * (0.14f * quake);
            if (quake > 0.3f && Random.value < dt * 26f) Effects.I.Debris(transform.TransformPoint(Wall(Random.Range(0.2f, Mathf.PI - 0.2f), 0.1f)), Dust, 1, 0.5f);

            puffIn -= dt;
            if (puffIn > 0f || down || State == St.Intro) return;
            bool straining = arms[0].Blow.Busy || arms[1].Blow.Busy;
            puffIn = straining ? 0.07f : 0.24f;
            int stack = Halved ? 1 : Random.Range(0, 2);
            Vfx.I.Burn(stackTop[stack].position, straining ? 0.75f : 0.5f, Random.Range(0.8f, 1f));
        }

        /// <summary>All of its weight goes into a blow: it rocks away from the wall, turns its chest to it, and drives off its hind legs.</summary>
        void PoseBody()
        {
            float push = 0f, back = 0f, yaw = Mathf.Sin(FightTime * 0.42f) * 7f, tilt = 0f;
            for (int i = 0; i < 2; i++)
            {
                Arm m = arms[i];
                float draw = m.Blow.Draw, blow = m.Blow.Blow, s = Side(i);
                back += draw; push += blow;
                float toward = Mathf.Clamp(-m.At.x * 2.6f, -30f, 30f);      // +x of the boss's space is its -x
                yaw += (-0.55f * draw + blow) * (toward - yaw) * 0.8f;
                tilt += s * (draw * 3f - blow * 4f);
            }
            chestTurn.Aim = yaw;
            frame.Shift = P(Mathf.Sin(FightTime * 0.5f) * 0.2f, -0.35f * back + 0.25f * push - (Halved ? 0.5f : 0f), 0.6f * back - 0.7f * push);
            frame.Lean = P(-4f * back + 5f * push + (shutterUp > 0f ? -2f : 0f), 0f, tilt + lean);
        }

        void PoseArm(int i, float dt, Vector3 mark, bool dying)
        {
            Arm m = arms[i];
            float s = Side(i);
            bool working = m.Blow.Busy;
            m.Spin = Mathf.MoveTowards(m.Spin, dying ? 0f : working ? 1500f : 90f, dt * 1900f);
            m.Ring = Mathf.MoveTowards(m.Ring, 0f, dt * 2f);
            if (i == 1) m.Tool.Rotate(0f, 0f, m.Spin * dt, Space.Self);
            else m.Tool.localPosition = P(0f, 0f, m.Blow.Landed ? 0.22f * Mathf.Sin(FightTime * 95f) : m.Blow.Mix(0f, -0.5f, 0.2f));
            if (dying) return;
            Vector3 world = transform.TransformPoint(m.At), wall = chest.InverseTransformPoint(world), way = (wall - m.Shoulder).normalized;
            Vector3 rest = m.Rest + P(Mathf.Sin(FightTime * 0.8f + i * 2.1f) * 0.3f, Mathf.Sin(FightTime * 1.05f + i * 1.4f) * 0.35f, Mathf.Sin(FightTime * 0.63f + i) * 0.25f);
            Vector3 drawn = m.Shoulder + way * 3.4f + P(s * 1.4f, 1.6f, -1.2f), struck = wall - way * (HeadLong - 0.1f);
            m.Bones.Reach = m.Blow.Mix(rest, drawn, struck) + Random.insideUnitSphere * (0.12f * m.Ring);
            // The tool is turned on the wall before the arm goes, and only then.
            if (working) m.Head.Track(world + (world - chest.TransformPoint(m.Shoulder)).normalized * 2f);
            else m.Head.Track(Vector3.Lerp(mark, transform.TransformPoint(Polar(i == 0 ? 0.5f : Mathf.PI + 0.5f, 7f, -12f)), 0.6f));
        }

        void PoseLegs(float dt, bool dying)
        {
            stepIn -= dt;
            if (stepIn <= 0f && !dying && !arms[0].Blow.Busy && !arms[1].Blow.Busy)
            {
                stepIn = Random.Range(1.1f, 2f);
                nextLeg = (nextLeg + (nextLeg % 2 == 0 ? 3 : 1)) % 4;       // corner to corner
                Leg l = legs[nextLeg];
                if (!l.Bones.Limp) { l.Step = 0f; l.Down = false; }
            }
            foreach (Leg l in legs)
            {
                l.Sole.rotation = transform.rotation * l.Flat;
                if (l.Bones.Limp) continue;
                l.Step += dt;
                // Up slowly, down hard.
                float t = Mathf.Clamp01(l.Step / 0.62f), lift = Mathf.Sin(Mathf.Pow(t, 0.7f) * Mathf.PI);
                Vector3 up = l.Flat * Vector3.up;
                l.Bones.Reach = pelvis.InverseTransformPoint(transform.TransformPoint(l.Stands + up * (0.95f * lift)));
                if (l.Down || t < 1f) continue;
                l.Down = true;
                frame.Kick(P(0f, -0.5f, 0f), P(2f, 0f, Random.Range(-4f, 4f)));
                AudioHub.I.Play(Sfx.Hit, 0.4f, 0.4f);
                Effects.I.Debris(transform.TransformPoint(l.Stands - up * 0.7f), Dust, 2, 0.5f);
            }
        }

        void ShineBeam()
        {
            bool on = (State == St.Fight && CoreOpen) || lastLight;
            beam.enabled = pool.enabled = on;
            foreach (MeshRenderer t in tubes) t.enabled = lastLight;
            if (!on) return;
            Vector3 from = lens.position, along = lens.forward * Mathf.Min(24f, Vector3.Distance(from, lookAt)), middle = from + along * 0.5f;
            Vector3 view = Vector3.ProjectOnPlane(middle - new Vector3(0f, 0f, Tunnel.CameraZ), along);
            if (view.sqrMagnitude < 0.001f) view = Vector3.forward;
            beam.transform.SetPositionAndRotation(middle, Quaternion.LookRotation(view, along));
            beam.transform.localScale = P(3f, along.magnitude * 1.25f, 1f);
            pool.transform.SetPositionAndRotation(from + along * 0.96f, Quaternion.identity);
        }

        protected override void OnLit(Part p, bool open) => AudioHub.I.Play(open ? Sfx.WallPass : Sfx.Hit, 0.5f, open ? 0.6f : 0.5f);

        protected override void OnHurt(float share) => frame.Kick(P(0f, 0f, 1.2f), P(-6f, 0f, 0f));

        /// <summary>Half gone: a hind leg's ram bursts and it sags on that corner, the tall stack goes over, and half its lights fail.</summary>
        protected override void OnHalved()
        {
            Leg l = legs[3];
            l.Bones.Limp = true;
            lean = -7f;
            stacks[0].Limp = true; stacks[0].Droop = -58f;
            stacks[0].Kick(-160f);
            Effects.I.Burst(l.Bones.T.position, Amber, 2f, 18, false);
            Effects.I.Burst(stacks[0].T.position, Amber, 1.4f, 12, false);
            frame.Kick(P(0f, -3f, 0f), P(10f, 0f, -40f));
            frame.Roll = 1.5f;
            Bones.Jolt(1.4f);
            quake = 1f;
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>The place in an arm's half of the gallery to hit, as far as it can be from where the roof is to come down.</summary>
        float BlowAngle(int arm, float away)
        {
            float middle = arm == 0 ? 0.6f : Mathf.PI - 0.6f, best = middle, far = -1f;
            for (int k = 0; k < 8; k++)
            {
                float a = middle + Random.Range(-0.85f, 0.85f), d = Mathf.Min(1.7f, Mathf.Abs(Tunnel.Delta(a, away)));
                if (d > far) { far = d; best = a; }
            }
            return best;
        }

        /// <summary>Draw back, strike, and all that a blow does besides breaking the wall.</summary>
        IEnumerator Strike(int arm, float angle)
        {
            Arm m = arms[arm];
            m.At = Face(angle, 0.12f);
            m.Blow.Go();
            Warn();
            yield return Wait(0.7f);
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.6f);
            yield return Wait(0.27f);
            Vector3 at = transform.TransformPoint(m.At);
            m.Ring = 1f; quake = 1f;
            frame.Kick(P(0f, 1f, 1.5f), P(-10f, 0f, Side(arm) * 12f));
            chestTurn.Kick(-Side(arm) * 40f);
            Effects.I.Debris(at, Dust, 9, 1.3f);
            Effects.I.Sparks(at, Amber, 10);
            Vfx.I.Fireball(at, 0.9f, Dust);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.45f);
        }

        float Ship => PlayerReady ? G.Player.Angle : Tunnel.AngleOf(Tunnel.Ring(-1f));

        /// <summary>One blow: its two cracks go round both ways, one quicker than the other, and meet somewhere near you.</summary>
        IEnumerator Breach(float looks)
        {
            int arm = nextArm;
            nextArm = 1 - nextArm;
            float meet = Ship + Random.Range(-0.25f, 0.25f);
            if (Mathf.Abs(Tunnel.Delta(arm == 0 ? 0.6f : Mathf.PI - 0.6f, meet)) < 0.6f) arm = 1 - arm;
            float blow = BlowAngle(arm, meet);
            yield return Strike(arm, blow);
            yield return Crack(looks, meet, new[] { blow }, new[] { meet });
        }

        /// <summary>Both arms at once: four cracks, and the roof falls in two places.</summary>
        IEnumerator BreachBoth(float looks)
        {
            float right = 0.6f + Random.Range(-0.7f, 0.35f), left = Mathf.PI - 0.6f + Random.Range(-0.35f, 0.7f), ship = Ship;
            StartCoroutine(Strike(0, right));
            yield return Strike(1, left);
            // Over the top from right to left, and under the bottom from left to right; one of the two is yours.
            float over = Mathf.Repeat(left - right, Tunnel.TwoPi), under = Tunnel.TwoPi - over, at = Mathf.Repeat(ship - right, Tunnel.TwoPi);
            bool above = at < over;
            float first = right + (above ? Mathf.Clamp(at, over * 0.25f, over * 0.75f) : over * 0.5f);
            float second = left + (above ? under * Random.Range(0.35f, 0.65f) : Mathf.Clamp(at - over, under * 0.2f, under * 0.8f));
            yield return Crack(looks, above ? first : second, new[] { right, left }, new[] { first, second });
        }

        IEnumerator Crack(float looks, float watch, float[] blows, float[] meets)
        {
            float warn = Halved ? 1.85f : 2.15f;
            G.AddHazard(Fracture.Create(G.HazardRoot, CurrentZ, blows, meets, warn, Halved ? 2.1f : 1.6f));
            if (looks <= 0f) { yield return Wait(warn * 0.75f); yield break; }
            yield return Wait(warn - 0.75f);
            yield return Watch(watch, looks);
        }

        /// <summary>The slats go up and the light finds the fall; then it comes round to find you, with the bolt gun behind it.</summary>
        IEnumerator Watch(float angle, float seconds)
        {
            StartCoroutine(Raise(seconds));
            lookAt = Tunnel.Ring(angle) * 1.15f + Vector3.forward * 3f;
            yield return Wait(0.3f);
            shutter.Show(seconds);
            yield return Wait(seconds * 0.45f);
            StartCoroutine(FollowShip(seconds * 0.55f));
            yield return Wait(0.45f);
            yield return AimedBurst(() => { rivet.Fire(0.2f); return rivetMuzzle.position; }, Halved ? 6 : 4, 0.16f, 18f);
            while (shutter.Open(Core)) yield return null;
            yield return Wait(0.3f);
        }

        IEnumerator Raise(float seconds)
        {
            for (float t = 0f; t < seconds + 0.25f; t += Time.deltaTime) { shutterUp = Mathf.Clamp01(shutterUp + Time.deltaTime * 2.6f); yield return null; }
            shutterUp = 0f;
        }

        IEnumerator FollowShip(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (PlayerReady) lookAt = Vector3.MoveTowards(lookAt, G.Player.Position, 16f * Time.deltaTime);
                yield return null;
            }
        }

        /// <summary>Short blows, one arm and then the other, each knocking a boulder out of the wall and down your lane.</summary>
        IEnumerator Jabs(int count)
        {
            for (int i = 0; i < count; i++)
            {
                int arm = nextArm;
                nextArm = 1 - nextArm;
                float blow = (arm == 0 ? 0.6f : Mathf.PI - 0.6f) + Random.Range(-0.6f, 0.6f);
                yield return Strike(arm, blow);
                G.AddHazard(Lump.Create(G.HazardRoot, transform.TransformPoint(arms[arm].At), Ship, CurrentZ - 5f, 11f, Halved ? 1.35f : 1.15f, 0f, 0f, 0, new Color(0.55f, 0.44f, 0.5f)));
                yield return Wait(Halved ? 0.15f : 0.4f);
            }
        }

        /// <summary>The lid springs up and charges go out to the wall round you, to blow one after another.</summary>
        IEnumerator Blasting()
        {
            rackLid.Aim = -100f;
            Warn();
            yield return Wait(0.45f);
            int count = Halved ? 5 : 4;
            float way = Random.value < 0.5f ? 1f : -1f, from = Ship;
            var at = new float[count];
            for (int i = 0; i < count; i++) at[i] = from + way * i * 0.62f;
            for (int i = 0; i < 3; i++)
            {
                chestTurn.Kick(-18f); frame.Kick(P(0f, -0.4f, 0.6f), P(-4f, 0f, 0f));
                Effects.I.Sparks(rackLid.T.position, Amber, 5);
                AudioHub.I.Play(Sfx.Shot, 0.6f, 0.5f);
                if (i == 1) PlantCharges(0.3f, Amber, 1.5f, 0.42f, at);
                yield return Wait(0.13f);
            }
            yield return Wait(0.5f);
            rackLid.Aim = 0f;
            yield return Wait(1f + count * 0.42f);
        }

        protected override IEnumerator Round()
        {
            bool whole = !Halved;
            if (Halved) yield return BreachBoth(3f); else yield return Breach(3f);
            if (whole && Halved) yield break;       // on to the double blow at once
            yield return Wait(0.4f);
            yield return Jabs(Halved ? 4 : 3);
            yield return Wait(1f);
            yield return Breach(0f);
            yield return Wait(Halved ? 0.9f : 1.3f);        // the first fall is let go before the second comes to stand
            yield return Breach(3.2f);
            if (whole && Halved) yield break;
            yield return Wait(0.4f);
            yield return Blasting();
        }

        /// <summary>It sags, gets its three good legs under it, and puts both arms into the wall.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.6f);
            frame.Kick(P(0f, 2.5f, 0f), P(-20f, 0f, 20f));
            yield return Wait(0.9f);
            yield return BreachBoth(3.6f);
        }

        /// <summary>The arms drop. The light goes once round the empty gallery and out, and the roof comes in on it.</summary>
        protected override IEnumerator Die()
        {
            shutterUp = 1f;
            lastLight = true;
            rivet.Limp = true;
            foreach (Arm m in arms) { m.Bones.Limp = m.Head.Limp = true; m.Bones.Kick(P(0f, -6f, 0f)); }
            chestTurn.Aim = 0f;
            frame.Shift = P(0f, -0.8f, 0f); frame.Lean = P(7f, 0f, lean);
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.35f);
            const float turn = 2.7f;
            for (float t = 0f; t < turn; t += Time.deltaTime)
            {
                lookAt = transform.TransformPoint(Face(Mathf.PI * 0.5f - Tunnel.EaseInOut(t / turn) * Tunnel.TwoPi, 0.15f));
                if (t > turn - 0.5f) lastLight = Mathf.PerlinNoise(t * 22f, 1f) > 0.4f;
                yield return null;
            }
            lastLight = false; shutterUp = 0f; lightsOut = down = true;
            AudioHub.I.Play(Sfx.Ping, 0.6f, 0.35f);
            yield return Wait(0.7f);

            var order = new List<int>();
            for (int k = 0; k < Keys; k++) order.Insert(Random.Range(0, order.Count + 1), k);
            for (int n = 0; n < Keys; n++)
            {
                Transform t = keys[order[n]];
                if (shed[order[n]]) continue;
                quake = 1f;
                Effects.I.Debris(t.position, Dust, 6, 1.4f);
                Vector3 fall = (mech.position + Vector3.up - t.position) * 0.9f;
                shed[order[n]] = true;
                Bones.Shed(t, new Vector3(fall.x, Mathf.Min(fall.y, -5f), fall.z));
                AudioHub.I.Play(Sfx.Boom, 0.7f, Random.Range(0.45f, 0.7f));
                Juice.I.Shake(0.3f);
                if (n % 2 == 1)
                {
                    // Struck from above, it goes down by one corner and then another.
                    Leg l = legs[n / 2 % 4];
                    l.Bones.Limp = true;
                    frame.Shift += P(0f, -0.75f, 0f);
                    frame.Lean += P(3f, 0f, Side(n / 2) * 5f);
                    frame.Kick(P(0f, -4f, 0f), P(12f, 0f, Side(n / 2) * 25f));
                    Effects.I.Debris(mech.position + Vector3.up * 2f, Dust, 6, 1.2f);
                }
                yield return Wait(Mathf.Lerp(0.3f, 0.12f, n / (Keys - 1f)));
            }
            yield return Wait(0.35f);
            Blast(5f);
        }
    }

    /// <summary>
    /// What the Overseer's blows do to the gallery (RSG-T236). Two cracks leave each blow and run round the rock face, one each way, and
    /// every pair arrives together; there the roof comes away and is jammed across that slice of the ring for a while. The cracks are only
    /// a warning. The fall is solid.
    /// </summary>
    public sealed class Fracture : Standing
    {
        const float Half = 0.4f, Inner = 0.74f, Outer = 1.34f, FallFor = 0.7f, Loosens = 1.5f;
        const int Steps = 22;
        sealed class Run { public float From, Over; public readonly GameObject[] Bits = new GameObject[Steps]; public int Shown; }
        sealed class Fall { public float At; public Transform Slab; public Vector3 Tip; public readonly List<Transform> Cut = new List<Transform>(); public readonly Transform[] Haze = new Transform[3]; }

        static readonly Color Hot = new Color(1f, 0.2f, 0.04f), Dust = new Color(0.36f, 0.3f, 0.34f);
        readonly List<Run> runs = new List<Run>();
        readonly List<Fall> falls = new List<Fall>();
        float depth;
        bool met;

        /// <summary>meets[i] is on the way anticlockwise from blows[i] to the next blow, or back to itself when there is only one.</summary>
        public static Fracture Create(Transform parent, float depth, float[] blows, float[] meets, float warn, float hold)
        {
            Fracture f = New<Fracture>(parent, "Roof Fall", warn, hold, true);
            f.depth = depth;
            for (int i = 0; i < blows.Length; i++)
            {
                float next = blows[(i + 1) % blows.Length];
                f.AddRun(blows[i], Mathf.Repeat(meets[i] - blows[i], Tunnel.TwoPi));
                f.AddRun(next, -Mathf.Repeat(next - meets[i], Tunnel.TwoPi));
                f.AddFall(Tunnel.Wrap(meets[i]), i);
            }
            f.Draw(0f);
            return f;
        }

        Vector3 OnFace(float a, float v) => Overseer.Face(a, v) + new Vector3(0f, 0f, depth - 0.3f);

        void AddRun(float from, float over)
        {
            var r = new Run { From = from, Over = over };
            Mesh box = MeshKit.Box(Vector3.one);
            Material gap = Look.Lit(new Color(0.012f, 0.008f, 0.01f));
            float seed = Random.value * 20f;
            // It wanders over the rock face as it goes, and starts where the blow fell.
            Vector3 Place(int k)
            {
                float t = k / (float)Steps, wild = Mathf.Min(1f, k * 0.3f) * Mathf.Min(1f, (Steps - k) * 0.3f);
                return OnFace(from + over * t, 0.12f + (0.1f + 0.16f * (Mathf.PerlinNoise(seed + k * 0.83f, 3f) - 0.35f) + (k % 2 == 0 ? 0.035f : -0.035f)) * wild);
            }
            for (int k = 0; k < Steps; k++)
            {
                float wide = Mathf.Lerp(0.6f, 0.34f, k / (float)Steps);
                Transform t = Split(Place(k), Place(k + 1), wide);
                if (k % 3 == 1) MeshKit.Child(t, "Branch", box, gap, new Vector3(k % 2 == 0 ? 0.5f : -0.5f, 0.2f, 0f), new Vector3(0f, 0f, k % 2 == 0 ? -55f : 55f)).transform.localScale = new Vector3(wide * 0.4f, 1.3f, 0.1f);
                t.gameObject.SetActive(false);
                r.Bits[k] = t.gameObject;
            }
            runs.Add(r);
        }

        /// <summary>One straight piece of a crack: a black gap with heat down in it. Not shown until it is reached.</summary>
        Transform Split(Vector3 a, Vector3 b, float wide)
        {
            Mesh box = MeshKit.Box(Vector3.one);
            Vector3 d = b - a;
            Transform t = Smith.Node(transform, "Crack", (a + b) * 0.5f);
            t.localRotation = Quaternion.LookRotation(Vector3.forward, d);
            MeshKit.Child(t, "Gap", box, Look.Lit(new Color(0.012f, 0.008f, 0.01f)), Vector3.zero, Vector3.zero).transform.localScale = new Vector3(wide, d.magnitude * 1.1f, 0.12f);
            MeshKit.Child(t, "Heat", box, Look.Glow(Hot, 2f), new Vector3(0f, 0f, -0.08f), Vector3.zero).transform.localScale = new Vector3(wide * 0.3f, d.magnitude * 1.04f, 0.05f);
            t.gameObject.SetActive(false);
            return t;
        }

        /// <summary>The piece that is going to fall, cut out of the face: a ragged crack down either side, exactly as wide as what it will
        /// shut, and the ground between them crazed.</summary>
        void CutLoose(Fall f)
        {
            const int along = 7;
            const float top = 0.72f;
            for (int k = 0; k < along; k++)
            {
                Vector3 Edge(int s, int n) => OnFace(f.At + s * (Half - (n % 2 == 0 ? 0f : 0.035f)), top * n / along);
                Vector3 Craze(int s, int n) => OnFace(f.At + s * (0.05f + 0.22f * n / along + (n % 2 == 0 ? 0.045f : -0.045f)), 0.02f + top * n / along);
                for (int s = -1; s <= 1; s += 2)
                {
                    f.Cut.Add(Split(Edge(s, k), Edge(s, k + 1), 0.72f));
                    if (k < along - 1) f.Cut.Add(Split(Craze(s, k), Craze(s, k + 1), 0.3f));
                }
            }
            Material haze = Look.Halo(new Color(0.6f, 0.34f, 0.24f), 0.4f);
            for (int k = 0; k < f.Haze.Length; k++) f.Haze[k] = MeshKit.Child(transform, "Dust", Look.HaloCard, haze, Vector3.zero, Vector3.zero, 0.001f).transform;
        }

        void AddFall(float at, int shape)
        {
            var f = new Fall { At = at, Tip = new Vector3(Random.Range(-38f, 38f), Random.Range(-30f, 30f), Random.Range(-10f, 10f)) };
            Material rock = Skins.Grown(Surface.Rock, new Color(0.28f, 0.23f, 0.28f), 0.85f, 0.05f);
            // The slab lies along +x of its own node, in units of the ring, drawn to the very edges it kills to.
            f.Slab = Smith.Node(transform, "Slab");
            Transform body = Smith.Node(f.Slab, "Rock");
            MeshKit.Child(body, "Face", Foundry.Sheet("overseer slab" + shape, 9, 5, (u, v) =>
            {
                float a = Mathf.Lerp(-Half, Half, u), edge = Mathf.Min(u, 1f - u) * Mathf.Min(v, 1f - v) * 4f, r = Mathf.Lerp(Inner, Outer, v);
                return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.05f - 0.3f * Mathf.Sqrt(Mathf.Max(0f, edge)) - 0.05f * Mathf.Sin(u * 9f + shape * 2f) * Mathf.Sin(v * 7f));
            }, (u, v) => 0.24f), rock, Vector3.zero, Vector3.zero);
            for (int k = 0; k < 7; k++)
            {
                float a = Mathf.Lerp(-Half + 0.09f, Half - 0.09f, k / 6f), r = k % 2 == 0 ? Inner + 0.1f : Outer - 0.14f, size = 0.1f + 0.03f * (k % 3);
                MeshKit.Child(body, "Lump", Stones.Mesh(1f, 1, 0.24f, (k + shape * 2) % 6), rock, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.14f), new Vector3(k * 50f, k * 77f, k * 31f), size);
            }
            for (int s = -1; s <= 1; s += 2)
                MeshKit.Child(body, "Vein", Foundry.Rod("overseer vein" + s, 4, 0.012f, 0.006f, Vein(s, 0f), Vein(s, 0.3f), Vein(s, 0.62f), Vein(s, 1f)), Look.Glow(Hot, 1.8f), Vector3.zero, Vector3.zero);
            Kitbash.Join(body);
            f.Slab.gameObject.SetActive(false);
            CutLoose(f);
            falls.Add(f);
        }

        static Vector3 Vein(int side, float t)
        {
            float a = side * (0.12f + 0.13f * t + 0.05f * Mathf.Sin(t * 9f)), r = Mathf.Lerp(Inner + 0.05f, Outer - 0.12f, t);
            return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.3f - 0.05f * Mathf.Sin(t * Mathf.PI));
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (r < Inner - hull || r > Outer + hull) return false;
            foreach (Fall f in falls) if (Mathf.Abs(Tunnel.Delta(f.At, a)) < Half + wide) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            float gone = Mathf.Clamp01(Age / (WarnTime - FallFor)), going = Mathf.Clamp01((Age - WarnTime + FallFor) / FallFor);
            foreach (Run r in runs)
            {
                int upTo = Mathf.Min(Steps, Mathf.CeilToInt(gone * Steps));
                for (; r.Shown < upTo; r.Shown++)
                {
                    r.Bits[r.Shown].SetActive(true);
                    Effects.I.Debris(r.Bits[r.Shown].transform.position, Dust, 1, 0.6f);
                    if (r.Shown % 4 == 0) AudioHub.I.Play(Sfx.Hit, 0.25f, 0.5f + 0.5f * gone);
                }
                if (Left01 > 0f) foreach (GameObject b in r.Bits) b.transform.localScale = new Vector3(1f - Left01, 1f, 1f);       // they close again as it goes
            }
            if (!met && gone >= 1f)
            {
                met = true;
                AudioHub.I.Play(Sfx.Boom, 0.8f, 0.6f);
                Juice.I.Shake(0.25f);
                foreach (Fall f in falls) { f.Slab.gameObject.SetActive(true); Effects.I.Debris(OnFace(f.At, 0.1f), Dust, 7, 1.2f); }
            }
            foreach (Fall f in falls)
            {
                float loose = Mathf.Clamp01((Age - WarnTime + Loosens) / Loosens), beat = 0.75f + 0.45f * Mathf.Abs(Mathf.Sin(Age * Mathf.Lerp(6f, 15f, loose)));
                for (int n = 0; n < f.Cut.Count; n++)
                {
                    f.Cut[n].gameObject.SetActive(loose * 2.2f * f.Cut.Count > n && Left01 < 1f);
                    f.Cut[n].localScale = new Vector3((Age < WarnTime ? beat : 0.6f) * (1f - Left01), 1f, 1f);
                }
                for (int n = 0; n < f.Haze.Length; n++)
                {
                    // Dust pours out along the lane ahead of the rock.
                    float a = f.At + (n - 1) * Half * 0.6f, run = Mathf.Repeat(Age * 1.3f + n * 0.37f, 1f), thick = Mathf.Sin(run * Mathf.PI) * loose * Mathf.Clamp01((WarnTime + 0.3f - Age) * 3f);
                    f.Haze[n].localPosition = Vector3.Lerp(OnFace(a, 0.15f), Tunnel.Ring(a), run * 0.9f);
                    f.Haze[n].localScale = Vector3.one * Mathf.Max(0.001f, 5.5f * thick);
                }
                if (Age < WarnTime && Random.value < dt * 30f * loose) Effects.I.Debris(Tunnel.Ring(f.At + Random.Range(-Half, Half)) * Random.Range(0.95f, 1.2f) + Vector3.forward * Random.Range(1f, 6f), Dust, 1, 0.55f);
                // Grit comes down there before anything else does.
                if (!met && Random.value < dt * 9f) Effects.I.Debris(OnFace(f.At + Random.Range(-Half, Half), 0.05f), Dust, 1, 0.5f);
                // Out of the face, slowly and then not, level with the ring at the moment it can kill.
                float k = going * going, z = Left01 > 0f ? -14f * Left01 * Left01 : (depth - 5f) * (1f - k), up = 0.42f * (1f - k);
                f.Slab.localPosition = new Vector3(Mathf.Cos(f.At) * up, Mathf.Sin(f.At) * up, 0f) * Tunnel.RingRadius + new Vector3(0f, 0f, z);
                f.Slab.localScale = Vector3.one * Tunnel.RingRadius;
                Transform body = f.Slab.GetChild(0);
                f.Slab.localRotation = Quaternion.Euler(0f, 0f, f.At * Mathf.Rad2Deg);
                // It turns about its own middle as it drops, and comes to rest square.
                Vector3 mid = new Vector3((Inner + Outer) * 0.5f, 0f, 0f);
                Quaternion turn = Quaternion.Euler(f.Tip * Mathf.Sin(going * Mathf.PI));
                body.localRotation = turn;
                body.localPosition = mid - turn * mid;
            }
        }

        protected override void OnStrike()
        {
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.65f);
            Juice.I.Shake(0.45f);
            foreach (Fall f in falls)
                for (int s = -1; s <= 1; s++) Effects.I.Debris(Tunnel.Ring(f.At + s * Half * 0.8f), Dust, 5, 1.1f);
        }
    }
}
