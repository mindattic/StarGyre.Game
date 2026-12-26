using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The boss of stage 95 (RSG-T142, RSG-T214), built on the kit. The rest of the first half of act 10 have files of their own:
    // Preserved.cs (91), KestrelEarlier.cs (92), Hexarch.cs (93), Backlash.cs (94).

    /// <summary>
    /// Stage 95, THE GATEKEEPER (RSG-T214): the last sentinel, a tall war machine of pale armour on a drifting pier of the bridge, hooded and
    /// blank but for one sensor slit, with a gravity lance as tall as itself planted beside it. It hauls on the lance and draws the
    /// distance in: a file of fortress gates comes in by one, goes out by one, comes in by two, through the ring each time. Then it
    /// lowers the lance and looks behind it for its relief, and its breastplates stand open. Halved, the vanes on its back spread.
    /// </summary>
    public sealed class Gatekeeper : KitBoss
    {
        static readonly Color Star = new Color(1f, 0.62f, 0.06f), Cold = new Color(0.12f, 0.5f, 1f), Hot = new Color(1f, 0.2f, 0.05f), Frame = new Color(0.4f, 0.41f, 0.45f), Shell = new Color(1.25f, 1.27f, 1.32f);
        const float Deck = -8.1f, Ankle = 1.18f, Thigh = 3.65f, Shin = 3.65f, Upper = 3.4f, Fore = 3.3f, Length = 16.5f, ShaftDown = 0.5f, ShaftOut = 1f;
        const int Motes = 34;

        /// <summary>Two bones and what is on the end of them. The feet stand where they are put and the hands stay on the lance, whatever the body does.</summary>
        sealed class Limb
        {
            public Transform Top, Low, End;
            public float A, B, Side;
            public readonly List<Transform> Digits = new List<Transform>();
            public Skeleton.Spring Curl;
            public Skeleton.Spring3 Free;
            public Vector3 At, From, To;        // feet: where it stands, and the step it is taking
            public float Step = 1f;

            /// <summary>Put the end at a place. pole is the way the elbow or knee points; face, the way the lower bone's armour looks.</summary>
            public void Solve(Vector3 to, Vector3 pole, Vector3 face, float scale)
            {
                float a = A * scale, b = B * scale;
                Vector3 line = to - Top.position;
                float d = Mathf.Clamp(line.magnitude, 0.3f * a, (a + b) * 0.998f);
                line.Normalize();
                float cos = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
                Vector3 side = Vector3.ProjectOnPlane(pole, line).normalized, elbow = line * (cos * a) + side * (Mathf.Sqrt(1f - cos * cos) * a);
                Top.rotation = Quaternion.LookRotation(elbow, side);
                Low.rotation = Quaternion.LookRotation(line * d - elbow, face);
            }
        }

        readonly Limb[] legs = new Limb[2], arms = new Limb[2];        // 0 is the side away from the lance, 1 the lance's own
        readonly Skeleton.Hinge[] doors = new Skeleton.Hinge[2], pauldrons = new Skeleton.Hinge[2], vanes = new Skeleton.Hinge[4];
        readonly List<(Transform barrel, Transform rod)> rams = new List<(Transform, Transform)>();
        readonly Transform[] motes = new Transform[Motes], jets = new Transform[4];
        readonly Skeleton.Beat stab = new Skeleton.Beat(0.9f, 0.13f, 0.35f, 0.7f);
        Skeleton.Float stand, pelvis, belly, chest, neck, head;
        Transform lance, halo, backlight;
        MeshRenderer slit, channel;
        Skeleton.Spring3 butt, way;
        Skeleton.Spring kick, hold, lookBack;
        Material pale, bright, mid, dark, cold;
        Timed away;
        WoundGates gates;
        float pull, flow, aimAt, level, give, sag, unfolded, power, shown = 1f;
        bool looking;

        protected override float Uptime => 0.15f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body: built facing +z, then turned to face you

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(degrees);
            return t;
        }

        static Kitbash.Job Steel(string part) => Kitbash.Of(part).Paint(Livery.Grey, Frame, 0f);
        static Kitbash.Job Pale(string part) => Kitbash.Of(part).Paint(Livery.Grey, Shell, 0f);

        /// <summary>A piece of armour looking along out, its head toward up: a keeled plate with cut corners, a sunk panel, a raised band, a dark lip and bolts.</summary>
        void Plate(Transform on, float foot, float top, float tall, float bulge, Vector3 at, Vector3 outward, Vector3 up, float curl = 0.12f)
        {
            Transform t = Joint(on, "Plate", at);
            t.localRotation = Quaternion.LookRotation(-outward, up);
            string key = $"sentinel {foot} {top} {tall} {bulge} {curl} ";
            Vector3 At(float u, float v, float lift)
            {
                float c = 2f * v - 1f, w = Mathf.Lerp(foot, top, v) * (1f - 0.24f * Mathf.InverseLerp(0.7f, 1f, Mathf.Abs(c)));
                return V((u - 0.5f) * w, c * 0.5f * tall, -bulge * (1f - Mathf.Pow(Mathf.Abs(2f * u - 1f), 1.5f)) + curl * c * c - lift);
            }
            void Piece(string name, float u0, float u1, float v0, float v1, float lift, float thick, Material m, int up_)
                => MeshKit.Child(t, name, Foundry.Sheet(key + name, 6, up_, (u, v) => At(Mathf.Lerp(u0, u1, u), Mathf.Lerp(v0, v1, v), lift), (u, v) => thick), m, Vector3.zero, Vector3.zero);
            Piece("Face", 0f, 1f, 0f, 1f, 0f, 0.16f, pale, 7);
            Piece("Panel", 0.2f, 0.8f, 0.2f, 0.56f, 0.05f, 0.1f, mid, 3);
            Piece("Inlay", 0.28f, 0.72f, 0.25f, 0.51f, 0.09f, 0.1f, bright, 3);
            Piece("Band", 0.06f, 0.94f, 0.68f, 0.84f, 0.07f, 0.12f, bright, 2);
            Piece("Lip", -0.02f, 1.02f, -0.02f, 0.08f, 0.05f, 0.24f, dark, 1);
            Piece("Keel", 0.46f, 0.54f, 0.08f, 0.95f, 0.13f, 0.14f, mid, 5);
            for (int i = 0; i < 4; i++) MeshKit.Child(t, "Bolt", MeshKit.Ico(0.055f, 0), dark, At(i % 2 == 0 ? 0.11f : 0.89f, i < 2 ? 0.14f : 0.62f, 0.02f), Vector3.zero);
        }

        static Mesh Tube(float r, float length) => Foundry.Lathe($"sentinel ram {r} {length}", 10, new Vector2(-0.12f, 0f), new Vector2(-0.12f, r * 1.35f), new Vector2(0.14f, r * 1.35f), new Vector2(0.14f, r), new Vector2(length - 0.16f, r), new Vector2(length - 0.16f, r * 1.25f), new Vector2(length, r * 1.25f), new Vector2(length, 0f));

        void Ram(Transform a, Vector3 from, Transform b, Vector3 to, float thick)
        {
            Transform barrel = Joint(a, "Ram", from), rod = Joint(b, "Ram end", to);
            float length = (rod.position - barrel.position).magnitude;
            MeshKit.Child(barrel, "Tube", Tube(thick, length * 0.62f), dark, Vector3.zero, Vector3.zero);
            MeshKit.Child(rod, "Rod", Tube(thick * 0.55f, length * 0.6f), bright, Vector3.zero, Vector3.zero);
            rams.Add((barrel, rod));
        }

        protected override void Build()
        {
            Body.Radius = R * 0.6f;
            pale = Look.Lit(new Color(0.86f, 0.88f, 0.94f), 0.09f);        // flat: a hull skin on this many plates is all noise
            bright = Look.Lit(new Color(1.1f, 1.12f, 1.16f), 0.12f);
            mid = Skins.Of(Surface.Plate, new Color(0.17f, 0.18f, 0.21f), 1.8f, 0.05f);
            dark = Skins.Of(Surface.Plate, new Color(0.085f, 0.09f, 0.105f), 1.5f, 0.04f);
            cold = Look.Glow(Cold, 1.5f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.3f, 0.48f, 1f), 0.34f, R * 4.2f);

            Transform root = NewNode("Sentinel");
            root.localRotation = Quaternion.Euler(0f, 180f, 0f);
            root.localPosition = V(0f, 0.6f, 2f);        // far enough back that the levelled lance stops short of the ring
            root.localScale = Vector3.one * 1.2f;
            Transform pier = Joint(root, "Pier", Vector3.zero);
            BuildPier(pier);
            stand = Bones.Hang(pier, 0.45f, 0.5f); stand.Breath = 0.3f; stand.Roll = 0.9f;

            Transform hips = Joint(pier, "Pelvis", V(0f, -0.3f, 0f));
            Steel("SpaceExcalibur_Body_03").Fill(2.1f, 1.5f, 1.8f).Put(hips);
            for (int k = -1; k <= 1; k += 2)
            {
                Steel("Cylinderical_Joint").Fill(1.15f, 1.15f, 1.15f).Put(hips, V(k * 1.35f, -0.3f, 0f), V(0f, 0f, 90f));
                Plate(hips, 0.5f, 0.85f, 1.15f, 0.12f, V(k * 0.55f, 0.2f, 0.98f), V(k * 0.35f, -0.1f, 1f), V(-k * 0.25f, 1f, 0f));
            }
            Steel("StriderOx_Support").Fill(1.5f, 0.7f, 0.9f).Put(hips, V(0f, -0.65f, 0.4f));
            Kitbash.Join(hips);
            pelvis = Bones.Hang(hips, 1.1f, 0.5f); pelvis.Breath = 0.1f; pelvis.Roll = 0.8f;

            // A waist of three turning collars with short plates down the front of it.
            Transform waist = Joint(hips, "Waist", V(0f, 0.85f, 0f));
            for (int i = 0; i < 3; i++)
            {
                Steel("VoidWhale_Parts_TurretLink").Fill(1.75f - 0.1f * i, 0.5f, 1.5f).Put(waist, V(0f, 0.2f + i * 0.5f, 0f), V(0f, i * 40f, 0f));
                Plate(waist, 0.8f, 1f, 0.46f, 0.12f, V(0f, 0.25f + i * 0.48f, 0.86f), V(0f, -0.15f, 1f), Vector3.up, 0.03f);
            }
            Kitbash.Join(waist);
            belly = Bones.Hang(waist, 1.4f, 0.45f); belly.Breath = 0.03f; belly.Roll = 0.5f;

            BuildChest(Joint(waist, "Chest", V(0f, 1.5f, 0f)));
            for (int i = 0; i < 2; i++) { BuildLeg(i, pier); BuildArm(i, chest.T); }
            BuildLance(pier);
            for (int k = -1; k <= 1; k += 2)
            {
                Ram(hips, V(k * 0.95f, 0.3f, 0.55f), chest.T, V(k * 1.35f, 0.5f, 0.75f), 0.15f);
                Ram(hips, V(k * 0.95f, 0.3f, -0.6f), chest.T, V(k * 1.35f, 0.5f, -0.75f), 0.15f);
            }
            for (int i = 0; i < Motes; i++) { motes[i] = MeshKit.Child(pier, "Mote", MeshKit.Octa(0.045f, 0.045f, 0.7f), cold, Vector3.zero, Vector3.zero).transform; motes[i].localScale = Vector3.zero; }
            butt.Set(V(3.9f, Deck, 1.9f)); way.Set(V(0.04f, 1f, 0f));
            Guard(away = new Timed(3.3f), Core);
        }

        /// <summary>What it stands on: a pier broken out of the bridge, that flies on its own lifters.</summary>
        void BuildPier(Transform on)
        {
            Transform t = Joint(on, "Deck", V(0.5f, 0f, 0f));
            Pale("VoidWhale_Main_Body").Fill(9.6f, 2.3f, 6.6f).Put(t, V(0f, Deck - 1.5f, 0f));
            for (int k = -1; k <= 1; k += 2)
            {
                Steel("VoidWhale_Main_Side").Fill(1.7f, 1.3f, 7.4f).Mirror(k < 0).Put(t, V(k * 4.3f, Deck - 0.75f, 0f));
                Pale("VoidWhale_Main_Corner").Fill(2.6f, 1.9f, 3f).Mirror(k < 0).Put(t, V(k * 5.4f, Deck - 1.7f, 0.6f), V(0f, k * 60f, 0f));
                Steel("Hangars_BeamShort").Tall(3.4f).Put(t, V(k * 3f, Deck - 3.1f, -1.2f), V(24f, 0f, k * 18f));
            }
            for (int i = 0; i < 5; i++) MeshKit.Child(t, "Tread", Foundry.Hull("sentinel tread", new Foundry.Rib(-2.9f, 1.55f, 0.42f, 0.08f), new Foundry.Rib(2.9f, 1.55f, 0.42f, 0.08f), new Foundry.Rib(3.3f, 1.3f, 0.2f, 0.05f)), i % 2 == 0 ? mid : dark, V((i - 2f) * 1.62f, Deck - 0.22f, 0f), Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = V((i % 2 * 2 - 1) * 2.7f, Deck - 2.9f, i < 2 ? 1.6f : -1.9f);
                Steel("Cylinderical_Thruster").Fill(1.7f, 1.7f, 1.5f).Put(t, at, V(-90f, 0f, 0f));
                jets[i] = Blaze.Rush(t, Cold);
                jets[i].localPosition = at + V(0f, -0.7f, 0f);
                jets[i].localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            Steel("Bridge_TurretHexagonal").Fill(2.2f, 0.6f, 2.2f).Put(t, V(3.4f, Deck + 0.1f, 1.9f));        // the lance's socket
            Kitbash.Join(t, jets);
        }

        void BuildChest(Transform t)
        {
            Pale("SpaceExcalibur_Body_01").Fill(3.3f, 2.7f, 2.3f).Put(t, V(0f, 1.5f, -0.35f));
            Steel("GalacticLeopard_Main_Engine").Fill(2.7f, 3.2f, 1.9f).Put(t, V(0f, 1.8f, -2f));
            Steel("VoidWhale_Main_Ridge").Fill(5.4f, 0.95f, 1.9f).Put(t, V(0f, 2.65f, -0.2f));
            // The well the heart sits in, and what frames it.
            Steel("StarSparrow_Thruster").Fill(2.1f, 2.1f, 0.9f).Put(t, V(0f, 1.45f, 0.75f));
            for (int k = -1; k <= 1; k += 2)
            {
                Steel("HyperFalcon_Tracks").Fill(0.6f, 1.5f, 1.7f).Mirror(k < 0).Put(t, V(k * 1.75f, 0.9f, 0f), V(0f, 0f, k * -8f));
                Plate(t, 0.7f, 1f, 1.1f, 0.12f, V(k * 1.5f, 0.35f, 0.72f), V(k * 0.6f, -0.35f, 1f), V(0f, 1f, 0.2f));
                Plate(t, 1.1f, 0.9f, 1.1f, 0.14f, V(k * 0.75f, 3.15f, 0.75f), V(k * 0.45f, 0.35f, 1f), V(-k * 0.2f, 1f, -0.3f));        // the gorget
                Plate(t, 1.2f, 0.9f, 1.4f, 0.14f, V(k * 0.95f, 3.35f, -0.75f), V(k * 0.7f, 0.2f, -1f), V(-k * 0.2f, 1f, 0f));
                MeshKit.Child(t, "Vent", MeshKit.Box(V(0.55f, 0.07f, 0.1f)), cold, V(k * 1.95f, 2.72f, 0.8f), V(0f, 0f, k * -12f));
                Steel("GalaxyRaptor_Engine").Fill(1f, 1f, 1.7f).Put(t, V(k * 0.85f, 0.9f, -2.9f), V(20f, 0f, 0f));
            }
            Kitbash.Join(t);
            chest = Bones.Hang(t, 1.5f, 0.45f); chest.Breath = 0.06f; chest.Roll = 0.9f;

            Transform well = Joint(t, "Heart", V(0f, 1.45f, 1.05f));
            Lamp(well, MeshKit.Ico(0.72f, 1), Vector3.zero);
            for (int i = 0; i < 6; i++) Lamp(well, MeshKit.Box(V(0.12f, 0.34f, 0.12f)), Quaternion.Euler(0f, 0f, i * 60f) * V(0f, 0.98f, 0.12f)).localRotation = Quaternion.Euler(0f, 0f, i * 60f);
            for (int i = 0; i < 3; i++) MeshKit.Child(well, "Bar", Foundry.Rod("sentinel bar", 6, 0.07f, 0.07f, V(0f, -1f, 0f), V(0f, -0.55f, 0.62f), V(0f, 0.55f, 0.62f), V(0f, 1f, 0f)), dark, Vector3.zero, V(0f, 0f, i * 60f));
            Core = new Part { Name = "The heart of the watch", T = well, Hp = 100, Max = 100, Color = Star, Size = 2f };

            for (int i = 0; i < 2; i++)
            {
                int k = i * 2 - 1;
                Transform door = Joint(t, "Breastplate", V(k * 2.05f, 1.55f, 1.05f));
                Plate(door, 1.35f, 2.15f, 2.25f, 0.34f, V(-k * 1.02f, 0f, 0.32f), V(k * 0.24f, 0.08f, 1f), Vector3.up, 0.22f);
                Plate(door, 0.7f, 0.95f, 0.95f, 0.14f, V(-k * 0.7f, 0.85f, 0.72f), V(k * 0.34f, 0.35f, 1f), Vector3.up);
                Steel("Storage_Hinge").Fill(0.35f, 2f, 0.4f).Put(door);
                Kitbash.Join(door);
                doors[i] = Bones.Bend(door, Vector3.up * k, -3f, 105f, 2.2f, 0.4f);
                // Vanes stood up off the back like a pair of drawn blades, the second inside the first.
                for (int n = 0; n < 2; n++)
                {
                    Transform vane = Joint(t, "Vane", V(k * (1.35f - n * 0.45f), 2.4f, -1.9f - n * 0.45f));
                    Transform blade = Joint(vane, "Blade", Vector3.zero);
                    blade.localRotation = Quaternion.LookRotation(V(k * 0.14f, 1f, -0.1f), V(k, 0f, 0f));
                    Steel("Cylinderical_Joint").Fill(0.75f, 0.75f, 0.75f).Put(blade);
                    MeshKit.Child(blade, "Edge", Foundry.Hull("sentinel vane", new Foundry.Rib(0f, 0.3f, 0.6f, 0.1f), new Foundry.Rib(0.9f, 0.36f, 1.35f, 0.14f, 0.1f), new Foundry.Rib(4.3f, 0.26f, 1.05f, 0.1f, 0.12f), new Foundry.Rib(6.3f, 0.05f, 0.1f, 0.02f, 0.6f)), n == 0 ? pale : mid, Vector3.zero, Vector3.zero, n == 0 ? 1f : 0.8f);
                    MeshKit.Child(blade, "Course", Foundry.Hull("sentinel vane course", new Foundry.Rib(1.1f, 0.44f, 0.34f, 0.06f, 0.45f), new Foundry.Rib(4.2f, 0.34f, 0.26f, 0.05f, 0.42f), new Foundry.Rib(5.4f, 0.1f, 0.08f, 0.02f, 0.46f)), n == 0 ? bright : pale, Vector3.zero, Vector3.zero, n == 0 ? 1f : 0.8f);
                    Steel("StarSparrow_Weapon").Fill(0.45f, 0.6f, 3.6f).Pivot(0f, 0f, -0.9f).Put(blade, V(0f, -0.55f, 0.3f));
                    MeshKit.Child(blade, "Seam", MeshKit.Box(V(0.06f, 0.09f, 2.4f)), cold, V(0f, -0.95f, 2.4f), Vector3.zero);
                    Kitbash.Join(blade);
                    vanes[i * 2 + n] = Bones.Bend(vane, Vector3.forward * -k, -10f, 100f, 1.1f, 0.3f);
                }
            }

            Transform stem = Joint(t, "Neck", V(0f, 3.05f, 0f));
            Steel("Cylinderical_Connector").Fill(0.95f, 0.95f, 1.5f).Put(stem, V(0f, 0.35f, 0f), V(-90f, 0f, 0f));
            neck = Bones.Hang(stem, 1.7f, 0.42f); neck.Breath = 0.02f; neck.Roll = 0.6f;
            BuildHead(Joint(stem, "Head", V(0f, 1.15f, 0.05f)));
        }

        /// <summary>A cowl of armour drawn back to a point, a blank wedge deep inside it, and one hard slit across that.</summary>
        void BuildHead(Transform t)
        {
            Foundry.Rib Rib(float z, float w, float h, float cut, float y) => new Foundry.Rib(z, w, h, cut, y);
            void Solid(string name, Material m, params Foundry.Rib[] ribs) => MeshKit.Child(t, name, Foundry.Hull("sentinel " + name, ribs), m, Vector3.zero, Vector3.zero);
            Solid("cowl", pale, Rib(-2.3f, 0.25f, 0.3f, 0.06f, 1.15f), Rib(-1.3f, 1.25f, 1.5f, 0.38f, 0.7f), Rib(-0.2f, 2f, 2.35f, 0.62f, 0.4f), Rib(0.65f, 2.05f, 2.5f, 0.6f, 0.3f), Rib(1.05f, 1.85f, 2.25f, 0.5f, 0.27f));
            Solid("rim", bright, Rib(0.72f, 2.14f, 2.6f, 0.62f, 0.3f), Rib(0.9f, 2.1f, 2.54f, 0.6f, 0.29f));
            Solid("void", Look.Lit(new Color(0.012f, 0.013f, 0.017f)), Rib(0.95f, 1.5f, 1.9f, 0.4f, 0.18f), Rib(1.09f, 1.48f, 1.88f, 0.4f, 0.18f));
            Solid("mask", mid, Rib(0.9f, 1.06f, 1.75f, 0.3f, 0.1f), Rib(1.22f, 0.92f, 1.55f, 0.28f, 0.08f), Rib(1.46f, 0.24f, 1.2f, 0.08f, 0f));
            Solid("brow", pale, Rib(0.55f, 1.7f, 0.5f, 0.16f, 1.38f), Rib(1.2f, 1.45f, 0.36f, 0.12f, 1.2f), Rib(1.75f, 0.34f, 0.14f, 0.05f, 0.92f));
            Solid("crest", bright, Rib(-2.7f, 0.08f, 0.2f, 0.02f, 1.85f), Rib(-1f, 0.2f, 0.9f, 0.06f, 1.6f), Rib(0.9f, 0.24f, 0.5f, 0.07f, 1.55f), Rib(1.65f, 0.1f, 0.16f, 0.03f, 1.08f));
            Solid("jaw", pale, Rib(0.3f, 1.3f, 0.5f, 0.15f, -0.95f), Rib(1.15f, 1f, 0.42f, 0.14f, -0.86f), Rib(1.55f, 0.36f, 0.22f, 0.07f, -0.72f));
            for (int k = -1; k <= 1; k += 2)
            {
                Pale("CraizanStar_Armor2").Fill(0.5f, 1.5f, 1.7f).Mirror(k < 0).Put(t, V(k * 1.06f, 0.1f, 0f), V(0f, k * 6f, 0f));
                Steel("SpaceExcalibur_Tiny_Thrusters").Fill(0.3f, 0.5f, 0.6f).Put(t, V(k * 1.12f, -0.55f, 0.3f));
                Steel("StriderOx_Weapon").Fill(0.16f, 0.16f, 1.7f).Put(t, V(k * 1.2f, 0.95f, -0.9f), V(-16f, 180f, 0f));
            }
            // Wider than the wedge and as long, so it runs round it from side to side.
            slit = MeshKit.Child(t, "Slit", Foundry.Hull("sentinel slit", Rib(1f, 1.07f, 0.085f, 0.02f, 0.2f), Rib(1.235f, 0.95f, 0.085f, 0.02f, 0.27f), Rib(1.475f, 0.3f, 0.085f, 0.02f, 0.4f)), Look.Glow(new Color(0.2f, 0.62f, 1f), 2.2f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            Kitbash.Join(t, slit.transform);
            head = Bones.Hang(t, 2f, 0.5f); head.Breath = 0.01f; head.Roll = 0.7f;
        }

        void BuildLeg(int i, Transform on)
        {
            float k = i * 2 - 1;
            Transform top = Joint(on, "Thigh", V(k * 1.4f, -0.6f, 0f)), low = Joint(top, "Shin", V(0f, 0f, Thigh)), foot = Joint(low, "Foot", V(0f, 0f, Shin));
            foot.localScale = Vector3.one * 1.27f;
            Vector3 front = Vector3.up, back = Vector3.back, side = Vector3.right * k;       // the bone runs down +z and its armour looks along +y
            Steel("StriderOx_Arm").Fill(1f, 1.35f, 3.7f).Pivot(0f, 0f, -0.92f).Put(top);
            Plate(top, 1.15f, 1.55f, 2.5f, 0.3f, V(0f, 0.78f, 1.65f), front, back, 0.16f);
            Plate(top, 0.95f, 1.4f, 2.1f, 0.2f, V(k * 0.72f, 0.05f, 1.2f), side + front * 0.15f, back);
            Steel("SpaceExcalibur_Thrusters_Big").Fill(0.45f, 0.45f, 2.2f).Put(top, V(-k * 0.45f, -0.6f, 1.9f));
            Kitbash.Join(top, low);
            Steel("Cylinderical_Joint").Fill(1.2f, 1.25f, 1.2f).Put(low, Vector3.zero, V(0f, 0f, 90f));
            Pale("MeteorMantis_Arm").Fill(1.15f, 1.4f, 3.7f).Pivot(0f, 0f, -0.95f).Put(low);
            Plate(low, 0.95f, 1.75f, 3f, 0.36f, V(0f, 0.8f, 1.85f), front, back, 0.2f);
            Plate(low, 0.8f, 1.2f, 1.25f, 0.3f, V(0f, 1.05f, 0.05f), front + back * 0.35f, back, 0.14f);
            Plate(low, 0.8f, 1.25f, 2.3f, 0.16f, V(k * 0.75f, -0.15f, 1.7f), side, back);
            Steel("StriderOx_Thruster").Fill(1.05f, 1.5f, 2.3f).Put(low, V(0f, -0.75f, 1.35f), V(0f, 180f, 0f));
            Steel("NightAye_WingMini").Fill(0.16f, 1.4f, 2f).Put(low, V(k * 0.55f, -1.4f, 0.8f), V(180f, 0f, k * 14f));
            Kitbash.Join(low, foot);
            Steel("MeteorMantis_Joint").Fill(1f, 0.9f, 1f).Put(foot);
            MeshKit.Child(foot, "Sole", Foundry.Hull("sentinel sole", new Foundry.Rib(-1.25f, 0.8f, 0.4f, 0.12f, -0.72f), new Foundry.Rib(-0.6f, 1.35f, 0.7f, 0.2f, -0.58f), new Foundry.Rib(0.6f, 1.55f, 0.62f, 0.2f, -0.62f), new Foundry.Rib(1.05f, 1.5f, 0.42f, 0.14f, -0.72f)), dark, Vector3.zero, Vector3.zero);
            for (int n = -1; n <= 1; n += 2)
                MeshKit.Child(foot, "Toe", Foundry.Hull("sentinel toe", new Foundry.Rib(0f, 0.68f, 0.62f, 0.16f, 0.1f), new Foundry.Rib(0.8f, 0.66f, 0.5f, 0.15f, 0f), new Foundry.Rib(1.3f, 0.5f, 0.24f, 0.09f, -0.1f)), pale, V(n * 0.4f, -0.72f, 0.85f), V(0f, n * 7f, 0f));
            MeshKit.Child(foot, "Spur", Foundry.Hull("sentinel toe", new Foundry.Rib(0f, 0.68f, 0.62f, 0.16f, 0.1f), new Foundry.Rib(0.8f, 0.66f, 0.5f, 0.15f, 0f), new Foundry.Rib(1.3f, 0.5f, 0.24f, 0.09f, -0.1f)), pale, V(0f, -0.74f, -0.95f), V(0f, 180f, 0f), 0.75f);
            Plate(foot, 1.3f, 0.95f, 1.1f, 0.24f, V(0f, 0.05f, 0.72f), V(0f, 1f, 0.75f), V(0f, 0.75f, -1f));
            Kitbash.Join(foot);
            Ram(top, V(0f, -0.62f, 1.6f), low, V(0f, -0.65f, 1f), 0.16f);
            Ram(low, V(-k * 0.5f, 0.1f, 2f), foot, V(-k * 0.5f, 0f, 0.6f), 0.11f);
            legs[i] = new Limb { Top = top, Low = low, End = foot, A = Thigh, B = Shin, Side = k, At = V(k * 1.9f, Deck + Ankle, -k * 0.7f) };
        }

        void BuildArm(int i, Transform on)
        {
            float k = i * 2 - 1;
            Transform top = Joint(on, "Upper arm", V(k * 2.65f, 2.3f, 0f)), low = Joint(top, "Forearm", V(0f, 0f, Upper)), hand = Joint(low, "Hand", V(0f, 0f, Fore));
            Vector3 outside = Vector3.up, back = Vector3.back;
            Steel("MeteorMantis_Joint").Fill(1.35f, 1.2f, 1.35f).Put(top, Vector3.zero, V(0f, 0f, -k * 90f));
            Steel("StriderOx_Arm").Fill(0.85f, 1.05f, 3.4f).Pivot(0f, 0f, -0.92f).Put(top);
            Plate(top, 0.95f, 1.2f, 1.8f, 0.22f, V(0f, 0.62f, 1.95f), outside, back);
            Kitbash.Join(top, low);
            Steel("Cylinderical_Joint").Fill(0.95f, 1.05f, 0.95f).Put(low, Vector3.zero, V(0f, 0f, 90f));
            Pale("ProtonLegacy_Arm").Fill(0.95f, 1.15f, 3.1f).Pivot(0f, 0f, -0.95f).Put(low);
            Plate(low, 0.6f, 0.95f, 0.9f, 0.24f, V(0f, 0.72f, -0.05f), outside + back * 0.5f, back);
            if (i == 1) Plate(low, 1f, 1.45f, 2.3f, 0.28f, V(0f, 0.66f, 1.6f), outside, back, 0.16f);
            else
            {
                // The guard arm carries a long narrow shield, held across its heart.
                Plate(low, 1.5f, 2.1f, 2.7f, 0.36f, V(0f, 1f, 0.7f), outside, back, 0.24f);
                Plate(low, 0.7f, 1.7f, 1.9f, 0.3f, V(0f, 0.86f, 2.75f), outside, back, 0.1f);
                Steel("Bridge_TurretLock").Fill(0.9f, 0.6f, 1.2f).Put(low, V(0f, 0.6f, 1.2f));
            }
            Steel("NightAye_Spike").Fill(0.2f, 0.2f, 2.6f).Put(low, V(k * 0.5f, 0.1f, 1.5f));
            Kitbash.Join(low, hand);
            Ram(top, V(0f, -0.52f, 1.3f), low, V(0f, -0.5f, 0.95f), 0.13f);

            Limb a = arms[i] = new Limb { Top = top, Low = low, End = hand, A = Upper, B = Fore, Side = k };
            Steel("Bridge_TurretNeck").Fill(0.7f, 0.7f, 0.6f).Put(hand);
            MeshKit.Child(hand, "Palm", Foundry.Hull("sentinel palm", new Foundry.Rib(0.05f, 0.75f, 0.5f, 0.14f), new Foundry.Rib(0.4f, 1.12f, 0.52f, 0.14f), new Foundry.Rib(0.92f, 1.16f, 0.4f, 0.12f)), dark, Vector3.zero, Vector3.zero);
            Plate(hand, 1.05f, 0.85f, 0.85f, 0.12f, V(0f, 0.36f, 0.5f), outside, back, 0.05f);
            Kitbash.Join(hand);
            for (int f = 0; f < 5; f++)
            {
                bool thumb = f == 4;
                Transform t = Joint(hand, "Knuckle", thumb ? V(-k * 0.55f, -0.1f, 0.35f) : V((f - 1.5f) * 0.29f, 0f, 0.95f), thumb ? V(0f, -k * 32f, 0f) : default);
                for (int n = 0; n < (thumb ? 2 : 3); n++)
                {
                    float len = (thumb ? 0.62f : 0.58f - 0.03f * Mathf.Abs(f - 1.5f)) * (1f - 0.16f * n), w = 0.26f - 0.03f * n;
                    Transform d = Joint(t, "Finger", Vector3.zero);
                    MeshKit.Child(d, "Bone", Foundry.Hull($"sentinel finger {len} {w}", new Foundry.Rib(-0.06f, w * 0.8f, w * 0.8f, 0.05f), new Foundry.Rib(0.1f, w, w * 1.1f, 0.06f), new Foundry.Rib(len * 0.8f, w * 0.88f, w * 0.9f, 0.05f), new Foundry.Rib(len, w * 0.5f, w * 0.5f, 0.04f)), n == 1 ? bright : pale, Vector3.zero, Vector3.zero);
                    MeshKit.Child(d, "Pin", Foundry.Lathe("sentinel pin", 8, new Vector2(-0.16f, 0f), new Vector2(-0.16f, 0.11f), new Vector2(0.16f, 0.11f), new Vector2(0.16f, 0f)), dark, Vector3.zero, V(0f, 90f, 0f));
                    a.Digits.Add(d);
                    t = Joint(d, "Next", V(0f, 0f, len));
                }
            }
            a.Free.Set(Rest(i));

            // Shoulder: three lames, each riding over the next, that lift with the arm.
            Transform cap = Joint(on, "Pauldron", V(k * 2.6f, 2.8f, 0f));
            cap.localScale = Vector3.one * 1.18f;
            Pale("CraizanStar_Armor2").Fill(2.5f, 0.95f, 2.9f).Mirror(k < 0).Put(cap, V(k * 0.55f, 0.35f, 0f), V(0f, 0f, -k * 14f));
            for (int n = 0; n < 3; n++) Plate(cap, 2.5f - n * 0.35f, 2.7f - n * 0.4f, 1.15f, 0.3f, V(k * (1.75f - n * 0.13f), -0.15f - n * 0.62f, 0f), V(k, 0.42f - n * 0.22f, 0f), V(-k * 0.4f, 1f, 0f), 0.1f);
            Plate(cap, 1f, 1.35f, 1.3f, 0.2f, V(k * 0.85f, -0.1f, 1.42f), V(k * 0.3f, 0.15f, 1f), Vector3.up);
            Plate(cap, 1f, 1.35f, 1.3f, 0.2f, V(k * 0.85f, -0.1f, -1.42f), V(k * 0.3f, 0.15f, -1f), Vector3.up);
            Kitbash.Join(cap);
            pauldrons[i] = Bones.Bend(cap, Vector3.forward * k, -16f, 40f, 1.8f, 0.35f);
        }

        /// <summary>The gravity lance, along +z from its butt: a banded shaft, and a head of two long tines with the light held between them.</summary>
        void BuildLance(Transform on)
        {
            lance = Joint(on, "Lance", V(3.9f, Deck, 1.9f), V(-90f, 0f, 0f));
            MeshKit.Child(lance, "Shaft", Foundry.Lathe("sentinel shaft", 12, new Vector2(-0.35f, 0f), new Vector2(0.5f, 0.2f), new Vector2(0.55f, 0.42f), new Vector2(1.2f, 0.46f), new Vector2(1.4f, 0.24f), new Vector2(4.6f, 0.21f), new Vector2(4.65f, 0.31f), new Vector2(4.95f, 0.31f), new Vector2(5f, 0.21f), new Vector2(11.4f, 0.21f), new Vector2(11.5f, 0.42f), new Vector2(12.1f, 0.5f), new Vector2(12.2f, 0f)), mid, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 14; i++) MeshKit.Child(lance, "Band", Foundry.Lathe("sentinel band", 12, new Vector2(-0.07f, 0f), new Vector2(-0.05f, 0.26f), new Vector2(0.05f, 0.26f), new Vector2(0.07f, 0f)), i % 7 == 0 ? bright : dark, V(0f, 0f, 7.2f + i * 0.3f), Vector3.zero);
            Pale("SpaceExcalibur_Thruster_Place").Fill(0.95f, 0.95f, 2.2f).Put(lance, V(0f, 0f, 11.1f));
            Steel("StarSparrow_Thruster").Fill(1.35f, 1.35f, 0.8f).Put(lance, V(0f, 0f, 12.2f));
            for (int s = 0; s < 2; s++)
            {
                Transform t = Joint(lance, "Tine", V(0f, 0f, 12.1f), V(0f, 0f, s * 180f));
                MeshKit.Child(t, "Blade", Foundry.Hull("sentinel tine", new Foundry.Rib(0f, 0.36f, 0.5f, 0.08f, 0.5f), new Foundry.Rib(0.8f, 0.34f, 0.85f, 0.12f, 0.82f), new Foundry.Rib(2f, 0.26f, 0.6f, 0.1f, 0.68f), new Foundry.Rib(3.5f, 0.16f, 0.3f, 0.06f, 0.4f), new Foundry.Rib(4.5f, 0.03f, 0.05f, 0.01f, 0.14f)), pale, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Edge", Foundry.Hull("sentinel tine edge", new Foundry.Rib(0.5f, 0.12f, 0.12f, 0.03f, 1.28f), new Foundry.Rib(0.85f, 0.14f, 0.2f, 0.03f, 1.3f), new Foundry.Rib(2f, 0.1f, 0.16f, 0.03f, 1.02f), new Foundry.Rib(3.6f, 0.06f, 0.1f, 0.02f, 0.58f)), bright, Vector3.zero, Vector3.zero);
                Pale("ProtonLegacy_Fin").Fill(0.4f, 1.1f, 1.7f).Put(t, V(0f, 0.75f, -0.9f), V(0f, 180f, 0f));
            }
            channel = MeshKit.Child(lance, "Channel", Foundry.Hull("sentinel channel", new Foundry.Rib(12.5f, 0.12f, 0.5f, 0.05f), new Foundry.Rib(13.4f, 0.14f, 0.62f, 0.06f), new Foundry.Rib(16f, 0.04f, 0.1f, 0.01f)), Look.Glow(Cold, 1.7f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            Kitbash.Join(lance, channel.transform);
            halo = MeshKit.Child(lance, "Halo", Look.HaloCard, Look.Halo(Cold, 0.8f), V(0f, 0f, 14f), Vector3.zero, 1f).transform;
        }

        Vector3 Tip => lance.TransformPoint(V(0f, 0f, Length - 0.4f));

        // ---------------------------------------------------------------- the fight

        // In, out, in by two: +1 brings the next gate through the ring, -1 takes the last one back out again.
        static readonly int[][] Windings = { new[] { 1, -1, 1, 1 }, new[] { 1, 1, -1, 1, 1 }, new[] { 1, -1, 1, 1, -1, 1 } };

        protected override IEnumerator Round()
        {
            int[] moves = Windings[Halved ? Random.Range(1, 3) : Random.Range(0, 2)];
            gates = WoundGates.Create(G.HazardRoot, G.Player.Angle, moves, Halved ? 1.15f : 1.35f, Halved ? 0.42f : 0f, Hot);
            G.AddHazard(gates);
            yield return Until(gates);
            gates = null;
            yield return Wait(0.3f);
            // It lowers the lance, and looks behind it.
            looking = true;
            AudioHub.I.Play(Sfx.Ping, 0.6f, 0.5f);
            yield return Wait(0.45f);
            away.Show(3.3f);
            yield return Wait(3.4f);
            looking = false;
            yield return Wait(0.35f);
            yield return Bunched(Halved ? 9 : 7);
            yield return Wait(0.35f);
            for (int i = 0; i < (Halved ? 2 : 1); i++) yield return Thrust();
            level = 0f;
            yield return Wait(0.5f);
        }

        /// <summary>It levels the lance and lets shots go one after another that crowd together on the way, and all arrive at once.</summary>
        IEnumerator Bunched(int count)
        {
            level = 1f;
            aimAt = G.Player.Angle;
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.7f);
            yield return Wait(0.75f);
            float at = aimAt, all = 2.3f, every = 0.15f, step = 0.21f, side = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < count; i++)
            {
                Vector3 from = Tip;
                float left = all - i * every;
                aimAt = at + side * step * (i - (count - 1) * 0.5f);
                G.Shots.FireEnemy(from, aimAt, (from.magnitude + 2f) / left, 1.2f);
                Effects.I.Burst(from, Cold, 0.5f, 4, false);
                kick.Speed += 16f;
                power = 1f;
                chest.Kick(V(0f, 0f, -0.5f), V(-9f, 5f, 0f));
                AudioHub.I.Play(Sfx.Flick, 0.4f, 0.7f + 0.08f * i);
                yield return Wait(every);
            }
        }

        /// <summary>It draws the lance back, plants its feet and drives it at where you were; the pull of it runs down that slice.</summary>
        IEnumerator Thrust()
        {
            level = 1f;
            aimAt = G.Player.Angle;
            stab.Go();
            Hazard beam = Column(aimAt, 0.3f, Cold, 1.02f, 0.5f);
            while (stab.Draw > 0f || !stab.Landed) yield return null;
            power = 1.6f;
            Juice.I.Shake(0.3f);
            Effects.I.Burst(Tip, Cold, 1.4f, 14, false);
            chest.Kick(V(0f, 0f, 2f), V(26f, 0f, 0f));
            head.Kick(Vector3.zero, V(40f, 0f, 0f));
            yield return Until(beam);
            yield return Wait(0.45f);
        }

        /// <summary>Its hood splits its light to red, the shield arm's shoulder is shot away, and the vanes on its back spread.</summary>
        protected override void OnHalved()
        {
            slit.sharedMaterial = Look.Glow(Hot, 2.6f);
            unfolded = 1f;
            Vfx.I.Fireball(pauldrons[0].T.position, 1.7f, Star);
            Bones.Shed(pauldrons[0].T, V(7f, 5f, -4f));
            Bones.Jolt(1.8f);
        }

        /// <summary>It hauls itself: out to where you can hardly see it, and then it is right there.</summary>
        protected override IEnumerator HalfTime()
        {
            Warn();
            pull = -1f;
            yield return Glide(0.9f, 0f, 0f, 62f);
            yield return Wait(0.45f);
            pull = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.3f);
            yield return Glide(0.28f, 0f, 0f, 10.5f);
            Juice.I.Shake(0.5f);
            stand.Kick(V(0f, 0f, 4f), V(12f, 0f, 0f));
            Bones.Jolt(1f);
            pull = 0f;
            yield return Wait(0.5f);
            yield return Home(0.9f);
        }

        // ---------------------------------------------------------------- how it moves

        static Vector3 Rest(int i) => i == 0 ? V(-4.1f, -0.1f, 1.7f) : V(4f, 2f, 2f);

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, Mathf.Abs(CurrentZ - Z));
            bool dying = State == St.Dying;
            CoreOpen = !dying && away.Open(Core);
            if (dying) looking = false;
            float t = FightTime, w = gates != null ? gates.Winding : pull;
            bool braced = gates != null || pull != 0f, aimed = level > 0f && !dying;
            if (gates != null && State == St.Fight) CurrentZ = Z - 1.4f * w;        // even it is a little nearer, or further
            stab.Tick(dt);
            lookBack.Tick(looking ? 1f : 0f, 0.95f, 0.72f, dt);
            float back = lookBack.At;

            // The lance: planted, hauled on, levelled at you, let fall aside, or held out flat on both hands.
            Vector3 b = V(3.9f, Deck, 1.9f), d = V(0.03f + 0.02f * Mathf.Sin(t * 0.9f), 1f, 0.02f * Mathf.Sin(t * 0.7f));
            if (braced) { b = V(3.7f, Deck, 1.7f); d = V(-0.1f, 1f, 0.1f - 0.42f * w); }
            if (looking) { b = V(3f, Deck, 2.4f); d = V(0.37f, 1f, 0.12f); }
            Vector3 mark = stand.T.InverseTransformPoint(Vector3.Lerp(CentrePos, Tunnel.Ring(aimAt), 0.72f));        // its point crosses the line the beam takes
            if (aimed)
            {
                b = V(2.9f, 2.5f, stab.Mix(-5.6f, -8f, -4.3f));
                b.y += stab.Mix(0f, 1f, -0.4f);
                d = (mark - b).normalized;
            }
            if (give > 0f) { b = Vector3.Lerp(b, V(8f, 1.7f, 4.3f), give); d = Vector3.Lerp(d, V(-1f, 0.05f, 0.02f), give); }
            butt.Tick(b, aimed ? 1.5f : 1.3f, 0.75f, dt);
            way.Tick(d, braced ? 2.4f : 1.4f, braced ? 0.5f : 0.7f, dt);
            kick.Tick(0f, 2.6f, 0.6f, dt);
            Vector3 along = way.At.sqrMagnitude < 0.01f ? Vector3.up : way.At.normalized;
            lance.localPosition = butt.At - along * kick.At * 0.5f;
            lance.localRotation = Quaternion.LookRotation(along, Vector3.Cross(along, Vector3.right));

            // The body goes with it: hips first, then waist, chest, neck and head, each later and further than the last.
            float squat = braced ? -0.55f : aimed ? -0.7f : 0f, sway = Mathf.Sin(t * 0.55f);
            pelvis.Shift = V(sway * 0.22f + back * 0.25f, squat - sag, braced ? 0.15f - 0.75f * w : stab.Mix(0f, -0.7f, 0.9f));
            pelvis.Lean = V(-5f * w + sag * 8f + stab.Mix(0f, -5f, 7f), braced || aimed ? 14f : -12f * back, -2f * sway);
            belly.Lean = V(-7f * w + stab.Mix(0f, -5f, 8f), braced || aimed ? 10f : -10f * back, 2f * sway + 3f * back);
            chest.Lean = V((braced ? 6f : 0f) - 13f * w + stab.Mix(0f, -7f, 12f) + sag * 10f, (braced || aimed ? 14f : -8f * back) - give * 6f, (Halved ? 3f : 0f) + 2f * sway);
            Vector3 you = stand.T.InverseTransformPoint(Tunnel.Ring(G.Player.Angle));
            float turned = pelvis.Lean.y + belly.Lean.y + chest.Lean.y, bowed = pelvis.Lean.x + belly.Lean.x + chest.Lean.x;
            float yaw = Mathf.Atan2(you.x, you.z) * Mathf.Rad2Deg - turned, nod = -Mathf.Atan2(you.y - 6.5f, you.z) * Mathf.Rad2Deg * 0.7f - bowed;
            neck.Lean = Vector3.Lerp(V(nod * 0.4f, yaw * 0.4f, 0f), V(-4f, -42f, 5f), back);
            head.Lean = Vector3.Lerp(V(nod * 0.6f + sag * 12f, yaw * 0.6f, 0f), V(4f, -58f - 8f * Mathf.Sin(t * 1.1f), 8f), back);
            if (give > 0f) { neck.Lean = V(8f, 0f, 0f) * give; head.Lean = V(10f + sag * 12f, 0f, 0f) * give; }

            hold.Tick(!dying && (braced || aimed) ? 1f : give, 1.7f, 0.8f, dt);
            for (int i = 0; i < 2; i++)
            {
                doors[i].Aim = (looking || CoreOpen ? 92f : 0f) + (Mathf.Sin(t * 2.1f + i) - 1f) * 0.8f - 3f * Mathf.Abs(w);
                if (pauldrons[i] != null) pauldrons[i].Aim = 6f * Mathf.Sin(t * 1.3f + i * 1.7f) + (i == 0 ? 20f * hold.At : 4f + 16f * back + stab.Mix(0f, 16f, -6f));
                for (int n = 0; n < 2; n++)
                    vanes[i * 2 + n].Aim = unfolded * (24f + 30f * n) + 3f * Mathf.Sin(t * 1.2f - n * 0.8f + i * 0.5f) + 9f * Mathf.Abs(w) + (dying ? 20f : 0f) * n;
            }
            arms[0].Free.Tick(Vector3.Lerp(Rest(0) + V(0.12f * Mathf.Sin(t * 1.1f), 0.18f * Mathf.Sin(t * 1.5f), 0.1f * sway), V(-4.3f, -0.6f, 0.9f), back), 1.2f, 0.6f, dt);
            Step(dt, braced || aimed);
            Glow(dt, w, aimed);
        }

        /// <summary>It shifts its feet to brace, one after the other, and stands easy again after.</summary>
        void Step(float dt, bool braced)
        {
            for (int i = 0; i < 2; i++)
            {
                Limb l = legs[i];
                Vector3 to = braced ? V(l.Side * 2.3f, Deck + Ankle, i == 0 ? 1.5f : -1.5f) : V(l.Side * 1.8f, Deck + Ankle, i == 0 ? 0.6f : -0.5f);
                if (l.Step >= 1f && (to - l.At).sqrMagnitude > 0.05f && legs[1 - i].Step >= 0.75f) { l.Step = 0f; l.From = l.At; l.To = to; }
                if (l.Step >= 1f) continue;
                l.Step = Mathf.Min(1f, l.Step + dt / 0.38f);
                l.At = Vector3.Lerp(l.From, l.To, Tunnel.EaseInOut(l.Step)) + Vector3.up * (0.75f * Mathf.Sin(l.Step * Mathf.PI));
                if (l.Step < 1f) continue;
                pelvis.Kick(V(0f, -1.6f, 0f), V(4f, 0f, l.Side * 5f));
                Effects.I.Sparks(l.End.position + Vector3.down * 0.8f, Star, 3);
                AudioHub.I.Play(Sfx.Hit, 0.35f, 0.35f);
            }
        }

        /// <summary>The light in the lance swells as it works, and draws what is loose in the air into it, or drives it out.</summary>
        void Glow(float dt, float w, bool aimed)
        {
            power = Mathf.MoveTowards(power, State == St.Dying ? 0f : Mathf.Max(Mathf.Abs(w) * 1.3f, aimed ? 0.4f + 0.7f * stab.Draw : 0.12f), dt * 2.4f);
            halo.localScale = Vector3.one * (shown <= 0f ? 0f : 1.6f + 3.4f * power + 0.15f * Mathf.Sin(FightTime * 9f));
            halo.rotation = Quaternion.identity;
            Look.Fade(channel, Cold * ((1.1f + 1.8f * power) * shown), Color.black, 0.999f);
            for (int i = 0; i < jets.Length; i++) jets[i].localScale = V(0.45f, 0.45f, 2.6f + 0.4f * Mathf.Sin(FightTime * 23f + i * 1.9f)) * shown;
            flow += dt * (0.25f + (Mathf.Abs(w) > 0.02f ? 1.7f * w : aimed ? 0.8f : 0f));
            Vector3 to = stand.T.InverseTransformPoint(Tip);
            for (int i = 0; i < Motes; i++)
            {
                float u = Mathf.Repeat(flow + i * 0.618f, 1f), a = i * 2.4f, r = 3.5f + 5f * Mathf.Repeat(i * 0.382f, 1f);
                Vector3 from = to + V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 2f + 5f * Mathf.Repeat(i * 0.77f, 1f)), at = Vector3.Lerp(from, to, u * u);
                motes[i].localPosition = at;
                motes[i].localRotation = Quaternion.LookRotation(to - from);
                motes[i].localScale = V(1f, 1f, 0.4f + 1.4f * u) * (Mathf.Sin(u * Mathf.PI) * Mathf.Clamp01(power * 1.3f));
            }
        }

        /// <summary>After every joint has settled: legs down to the feet, hands to the lance, fingers shut on it, rams across it all.</summary>
        void LateUpdate()
        {
            if (lance == null || stand.T.lossyScale.x < 0.01f) return;
            Transform at = stand.T;
            float scale = at.lossyScale.x, dt = Time.deltaTime;
            foreach (Limb l in legs)
            {
                if (l.Top == null) continue;
                l.Top.position = pelvis.T.TransformPoint(V(l.Side * 1.4f, -0.3f, 0f));
                l.Solve(at.TransformPoint(l.At), at.TransformDirection(V(l.Side * 0.22f, 0f, 1f)), at.TransformDirection(V(l.Side * 0.3f, 0.1f, 1f)), scale);
                l.End.rotation = at.rotation * Quaternion.Euler(l.Step < 1f ? 16f * Mathf.Sin(l.Step * Mathf.PI) : 0f, l.Side * 14f, 0f);
            }
            for (int i = 1; i >= 0; i--)
            {
                Limb a = arms[i];
                bool planted = i == 1;
                float grip = planted ? 1f : Mathf.Clamp01(hold.At);
                // How far up the shaft each hand holds it: the lance hand below when it is upright, behind when it is levelled.
                float where = level > 0f && State != St.Dying ? planted ? 5.3f : 8.6f : give > 0.5f ? planted ? 5.8f : 10.2f : planted ? 10.1f : 12f;
                a.Curl.Tick(grip > 0.9f ? 1f : 0.3f + 0.12f * Mathf.Sin(FightTime * 1.7f + i), 2.4f, 0.5f, dt);
                a.At.x = a.At.x == 0f ? where : Mathf.Lerp(a.At.x, where, 1f - Mathf.Exp(-6f * dt));
                Vector3 shaft = lance.forward, on = lance.TransformPoint(V(0f, 0f, a.At.x)), ahead = Vector3.ProjectOnPlane(on - a.Low.position, shaft).normalized;
                Quaternion holding = Quaternion.LookRotation(ahead, Vector3.Cross(ahead, -a.Side * shaft));
                Vector3 wrist = on - holding * V(0f, -ShaftDown, ShaftOut) * scale;
                if (planted)
                {
                    // Never out of its reach: the lance comes to the hand.
                    Vector3 from = a.Top.position, short_ = Vector3.ClampMagnitude(wrist - from, (a.A + a.B) * 0.985f * scale) - (wrist - from);
                    lance.position += short_;
                    wrist += short_;
                }
                Vector3 pole = at.TransformDirection(V(a.Side * 0.9f, -0.75f, level > 0f ? -0.5f : -0.2f)), face = at.TransformDirection(V(a.Side, 0.1f, 0.35f));
                if (!planted)
                {
                    wrist = Vector3.Lerp(at.TransformPoint(a.Free.At), wrist, grip);
                    face = Vector3.Slerp(at.TransformDirection(Vector3.Lerp(V(-0.55f, 0.1f, 1f), V(-1f, 0f, 0.3f), lookBack.At)), at.TransformDirection(V(-0.5f, 0.6f, 0.8f)), grip);
                }
                a.Solve(wrist, pole, face, scale);
                a.End.rotation = Quaternion.Slerp(a.Low.rotation * Quaternion.Euler(8f + 6f * Mathf.Sin(FightTime * 1.2f), 0f, 0f), holding, grip);
                for (int n = 0; n < a.Digits.Count; n++)
                {
                    bool thumb = n >= 12;
                    float late = grip > 0.9f ? 0f : 6f * Mathf.Sin(FightTime * 1.9f - n / 3 * 0.6f), curl = a.Curl.At * (thumb ? 48f : n % 3 == 0 ? 52f : 74f);
                    a.Digits[n].localRotation = Quaternion.Euler(curl + late, thumb ? a.Side * 30f * a.Curl.At : 0f, 0f);
                }
            }
            foreach ((Transform barrel, Transform rod) in rams)
            {
                if (barrel == null || rod == null) continue;
                Vector3 d = rod.position - barrel.position;
                if (d.sqrMagnitude < 0.0001f) continue;
                barrel.rotation = Quaternion.LookRotation(d, barrel.parent.up);
                rod.rotation = Quaternion.LookRotation(-d, rod.parent.up);
            }
        }

        // ---------------------------------------------------------------- the end

        /// <summary>It reverses the lance and holds it out to you across both hands. Then it goes dark, from the feet up; and dark, its knees give, and it comes down.</summary>
        protected override IEnumerator Die()
        {
            gates = null; level = 0f; pull = 0f;
            StartCoroutine(Glide(0.8f, 0f, 0f, Z));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f) { give = Tunnel.EaseInOut(t); yield return null; }
            give = 1f;
            AudioHub.I.Play(Sfx.Ping, 0.8f, 0.4f);
            yield return Wait(0.7f);
            // The dark climbs it. The lance's own light is the last thing to go.
            Material dead = Skins.Of(Surface.Plate, new Color(0.055f, 0.06f, 0.075f), 2f, 0f), off = Look.Lit(new Color(0.02f, 0.022f, 0.03f));
            var left = new List<MeshRenderer>();
            foreach (MeshRenderer r in stand.T.GetComponentsInChildren<MeshRenderer>()) if (r.transform != halo && r != channel) left.Add(r);
            int beat = 0;
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                float line = CentrePos.y + Mathf.Lerp(-12f, 10f, t / 1.7f);
                for (int i = left.Count - 1; i >= 0; i--)
                {
                    MeshRenderer r = left[i];
                    if (r != null && r.bounds.center.y > line) continue;
                    if (r != null) r.sharedMaterial = r.sharedMaterial.shader.name.EndsWith("Unlit") ? off : dead;
                    left.RemoveAt(i);
                }
                if (t > beat * 0.24f) { beat++; AudioHub.I.Play(Sfx.Flick, 0.8f, 0.7f - 0.06f * beat); Effects.I.Sparks(CentrePos + V(Random.Range(-2f, 2f), Mathf.Lerp(-7f, 7f, t / 1.7f), -1.5f), Star, 3); }
                yield return null;
            }
            shown = 0f;
            yield return Wait(0.35f);
            // Down: the knees go, the vanes fall, and what is left of it folds over the lance.
            foreach (Skeleton.Hinge v in vanes) { v.Limp = true; v.Droop = 95f; }
            foreach (Skeleton.Hinge d in doors) { d.Limp = true; d.Droop = 30f; }
            stand.Lean = V(9f, 0f, -7f);
            int burst = 0;
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                sag = 3.1f * Mathf.Min(1f, t * t / 0.9f);
                stand.Shift = V(0f, -2.4f * t * t, 0f);
                if (t > 0.25f + burst * 0.22f)
                {
                    Vector3 on = burst % 2 == 0 ? legs[burst / 2 % 2].Low.position : burst == 1 ? chest.T.position : arms[burst / 2 % 2].Low.position;
                    Vfx.I.Fireball(on, 1.2f + 0.2f * burst, Star);
                    AudioHub.I.Play(Sfx.Boom, 0.8f, 0.9f - 0.07f * burst);
                    Juice.I.Shake(0.2f);
                    Bones.Jolt(0.7f);
                    if (burst == 2) Bones.Shed(vanes[0].T, V(6f, 6f, 3f));
                    if (burst == 3) Bones.Shed(vanes[3].T, V(-6f, 5f, 3f));
                    if (burst == 4) Bones.Shed(pauldrons[1].T, V(-6f, 7f, -2f));
                    burst++;
                }
                yield return null;
            }
            Blast(6.5f);
        }
    }

    /// <summary>
    /// The Gatekeeper's gates: fortress gates of the same pale armour, five great leaves locked round a ring with one leaf missing, hung one behind
    /// another down the lane. They don't fly; it hauls the lane, and one comes in through the ring, or the last one goes back out. The
    /// next to move burns at its jaws before it does. Where everything will be is settled from the start.
    /// </summary>
    public sealed class WoundGates : Hazard
    {
        sealed class Ring { public Transform T; public float Gap; public MeshRenderer[] Edges, Plates; public Color[] Paint; }
        const float Apart = 11f, Arrive = 1.7f, Inner = 0.6f, Outer = 1.28f, GapHalf = 0.54f, Swing = 0.42f, Leave = 1.3f, Deep = 0.75f, Clear = 1.4f, Ship = 1.4f;
        const float First = GapHalf + 0.06f;        // where the leaves begin, so that the frame round them stops at the gap too
        const int Leaves = 5;
        readonly List<Ring> rings = new List<Ring>();
        int[] moves;
        float every, drift, age, end;
        int moved;
        Color hot;

        /// <summary>-1 to 1: how hard it is winding now, out or in; it swings the other way a little first.</summary>
        public float Winding { get; private set; }

        public static WoundGates Create(Transform parent, float ship, int[] moves, float every, float drift, Color hot)
        {
            var go = new GameObject("Wound Gates");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<WoundGates>();
            g.moves = moves; g.every = every; g.drift = drift; g.hot = hot;
            g.end = Arrive + moves.Length * every + 0.35f;
            int most = 0, at = 0;
            foreach (int m in moves) { at += m; most = Mathf.Max(most, at); }
            float gap = ship, way = UnityEngine.Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i <= most; i++)
            {
                gap += way * (1.35f + 0.5f * (i % 2));
                if (i % 2 == 1) way = -way;
                g.rings.Add(Build(go.transform, gap, i, hot));
            }
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.7f);
            g.Draw();
            return g;
        }

        static readonly Color Armour = new Color(0.2f, 0.22f, 0.27f), Steel = new Color(0.085f, 0.095f, 0.12f), Trim = new Color(0.34f, 0.37f, 0.43f);

        static Ring Build(Transform on, float gap, int number, Color hot)
        {
            Transform t = new GameObject("Gate").transform;
            t.SetParent(on, false);
            const float sweep = (Tunnel.TwoPi - First * 2f) / Leaves;
            Vector3 At(float r, float a, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            // One leaf, lying from angle 0 to sweep: keeled armour that comes to a blunt fang inward, a sunk panel and raised courses on it.
            Mesh Skin(string key, float r0, float r1, float a0, float a1, float lift, float thick) => Foundry.Sheet("gate " + key, 8, 5, (u, v) =>
            {
                float a = Mathf.Lerp(a0, a1, u), c = 1f - Mathf.Abs(2f * u - 1f), inner = r0 - (r0 < Inner + 0.03f ? 0.045f * c : 0f), r = Mathf.Lerp(inner, r1, v);
                return At(r, a * sweep, -0.05f * Mathf.Sqrt(c) - 0.035f * Mathf.Sin(v * Mathf.PI) - lift);
            }, (u, v) => thick);
            Mesh armour = Leafed("armour", sweep, (Skin("leaf", Inner + 0.02f, Outer - 0.02f, 0.035f, 0.965f, 0f, 0.05f), Matrix4x4.identity));
            Mesh trim = Leafed("trim", sweep,
                (Skin("lip", Inner + 0.01f, Inner + 0.075f, 0.05f, 0.95f, 0.02f, 0.05f), Matrix4x4.identity),
                (Skin("course", 0.93f, 0.985f, 0.06f, 0.94f, 0.018f, 0.03f), Matrix4x4.identity),
                (Skin("crown", 1.18f, 1.25f, 0.05f, 0.95f, 0.02f, 0.05f), Matrix4x4.identity));
            // The frame the leaves are locked in: ribs between them with their clamps, sunk panels, and a heavy hoop behind.
            var frame = new List<(Mesh, Matrix4x4)> { (Skin("panel", 0.72f, 0.88f, 0.22f, 0.78f, 0.012f, 0.03f), Matrix4x4.identity), (Skin("panel2", 1.03f, 1.14f, 0.16f, 0.84f, 0.012f, 0.03f), Matrix4x4.identity) };
            Mesh rib = Foundry.Hull("gate rib", new Foundry.Rib(Inner + 0.01f, 0.05f, 0.07f, 0.015f), new Foundry.Rib(0.74f, 0.085f, 0.13f, 0.03f), new Foundry.Rib(1.2f, 0.11f, 0.17f, 0.035f), new Foundry.Rib(1.34f, 0.08f, 0.12f, 0.03f));
            Mesh clamp = MeshKit.Box(new Vector3(0.17f, 0.15f, 0.07f));
            Matrix4x4 Out(float a) => Matrix4x4.Rotate(Quaternion.LookRotation(At(1f, a, 0f), Vector3.back));
            for (int e = 0; e < 2; e++)
            {
                frame.Add((rib, Out(e * sweep)));
                foreach (float r in new[] { 0.8f, 1.1f }) frame.Add((clamp, Out(e * sweep) * Matrix4x4.Translate(new Vector3(0f, 0.03f, r))));
            }
            frame.Add((MeshKit.Keep("gate hoop", () => MeshKit.Arc(1.2f, Outer + 0.03f, 0f, sweep, 10, 0.12f)), Matrix4x4.Translate(new Vector3(0f, 0f, 0.06f))));
            Mesh bones = Leafed("frame", sweep, frame.ToArray());
            MeshRenderer Lay(string name, Mesh m, Color c) => MeshKit.Child(t, name, m, Skins.Grown(Surface.Plate, c, 1.1f, 0.1f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            // The jaws either side of the way through, and a line of the same light along the throat: lit when it is next.
            var edges = new List<MeshRenderer>();
            Material edge = Look.Glow(hot, 2.4f);
            for (int s = -1; s <= 1; s += 2)
                edges.Add(MeshKit.Child(t, "Jaw", MeshKit.Box(new Vector3(Outer - Inner - 0.1f, 0.022f, 0.03f)), edge, At((Inner + Outer) * 0.5f, s * First, -0.1f), new Vector3(0f, 0f, s * First * Mathf.Rad2Deg)).GetComponent<MeshRenderer>());
            for (int i = 0; i < Leaves; i++)
                edges.Add(MeshKit.Child(t, "Lamp", MeshKit.Keep("gate lamp", () => MeshKit.Arc(1.205f, 1.222f, sweep * 0.3f, sweep * 0.4f, 6, 0.03f)), edge, new Vector3(0f, 0f, -0.1f), new Vector3(0f, 0f, (First + i * sweep) * Mathf.Rad2Deg)).GetComponent<MeshRenderer>());
            return new Ring { T = t, Gap = gap, Edges = edges.ToArray(), Plates = new[] { Lay("Leaves", armour, Armour), Lay("Trim", trim, Trim), Lay("Frame", bones, Steel) }, Paint = new[] { Armour, Trim, Steel } };
        }

        /// <summary>The same pieces on every leaf of the ring.</summary>
        static Mesh Leafed(string key, float sweep, params (Mesh mesh, Matrix4x4 at)[] pieces)
        {
            var all = new List<(Mesh, Matrix4x4)>();
            for (int i = 0; i < Leaves; i++)
                foreach ((Mesh mesh, Matrix4x4 at) in pieces) all.Add((mesh, Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, (First + i * sweep) * Mathf.Rad2Deg)) * at));
            return Foundry.Merge("gate " + key, all.ToArray());
        }

        /// <summary>How many gates have been wound in by then.</summary>
        float Wound(float at)
        {
            float w = 0f;
            for (int i = 0; i < moves.Length; i++) w += moves[i] * Tunnel.EaseInOut((at - (Arrive + (i + 1) * every - Swing)) / Swing);
            return w;
        }

        float ZAt(int i, float at)
        {
            float z = (i + 0.5f - Wound(at)) * Apart, inFrom = 1f - Tunnel.EaseOut(at / Arrive), gone = Mathf.Max(0f, at - end) / Leave;
            z += 135f * inFrom * inFrom;
            // Done with: those that are through go on past, the rest are wound right out.
            return at <= end ? z : z < 0f ? z - 26f * gone : z + 140f * gone * gone;
        }

        float GapAt(int i, float at) => rings[i].Gap + drift * (i % 2 == 0 ? 1f : -1f) * Mathf.Sin(at * 0.9f);

        bool Blocks(int i, float at, Vector2 p, float hull)
        {
            float r = p.magnitude;
            if (r < Inner - hull || r > Outer + hull) return false;
            return Mathf.Abs(Tunnel.Delta(GapAt(i, at), Mathf.Atan2(p.y, p.x))) > GapHalf - Mathf.Atan(hull * 0.8f / Mathf.Max(0.1f, r));
        }

        public override void Tick(float dt, Game game)
        {
            float was = age;
            age += dt;
            PlayerShip ship = game.Player;
            if (ship.Alive)
                for (int i = 0; i < rings.Count; i++)
                {
                    float a = ZAt(i, was) - ship.Position.z, b = ZAt(i, age) - ship.Position.z;
                    if (Mathf.Min(a, b) > Deep || Mathf.Max(a, b) < -Deep) continue;
                    if (Blocks(i, age, (Vector2)ship.Position / Tunnel.RingRadius, HullHalf / Tunnel.RingRadius)) { game.PlayerCrash(); break; }
                }
            // Its arm: a draw back, then the pull.
            Winding = 0f;
            for (int i = 0; i < moves.Length; i++)
            {
                float t = age - (Arrive + (i + 1) * every - Swing);
                if (t > -0.35f && t < 0f) Winding = -0.25f * moves[i] * Mathf.Sin((t + 0.35f) / 0.35f * Mathf.PI);
                else if (t >= 0f && t < Swing) Winding = moves[i] * Mathf.Sin(t / Swing * Mathf.PI);
                if (t >= 0f && moved == i)
                {
                    moved++;
                    AudioHub.I.Play(Sfx.WallPass, 0.9f, moves[i] > 0 ? 0.8f : 1.25f);
                    Juice.I.Kick(moves[i] > 0 ? 7f : -7f);
                    Juice.I.Shake(0.12f);
                }
            }
            Draw();
            if (age > end + Leave) Remove();
        }

        /// <summary>The gate that the next winding will take through the ring; -1 when it is done.</summary>
        int Next(float at)
        {
            int k = Mathf.Clamp(Mathf.FloorToInt((at - Arrive) / every), 0, moves.Length);
            if (k >= moves.Length) return -1;
            int w = 0;
            for (int i = 0; i < k; i++) w += moves[i];
            return moves[k] > 0 ? w : w - 1;
        }

        void Draw()
        {
            int next = Next(age);
            float beat = Mathf.Repeat(Mathf.Max(0f, age - Arrive) / every, 1f), flash = 0.65f + 0.35f * Mathf.Sin(beat * beat * 40f);
            for (int i = 0; i < rings.Count; i++)
            {
                float z = ZAt(i, age);
                Ring r = rings[i];
                r.T.position = new Vector3(0f, 0f, z);
                // Once through, it opens out past the edge of the view, so it never hides the ship; to go back it draws in again first.
                r.T.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)) * Mathf.Lerp(1f, Clear, Tunnel.EaseInOut((-z - 2.2f) / 2.6f)));
                r.T.localRotation = Quaternion.Euler(0f, 0f, GapAt(i, age) * Mathf.Rad2Deg);
                float bright = (i == next ? 2.6f * flash : 0.55f) * PassDim(z);
                float near = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01((z + 5f) / 5f));
                for (int k = 0; k < r.Plates.Length; k++) Look.Fade(r.Plates[k], r.Paint[k] * near, r.Paint[k] * (0.1f * near), 0.999f);
                foreach (MeshRenderer m in r.Edges) Look.Fade(m, hot * bright, Color.black, 0.999f);
            }
        }

        public override bool Threatens(float angle, float within)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (float t = age; t <= age + within; t += 0.035f)
                for (int i = 0; i < rings.Count; i++)
                    if (Mathf.Abs(ZAt(i, t)) < Deep + 1.8f && Blocks(i, t, p, Ship / Tunnel.RingRadius)) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (int i = 0; i < rings.Count; i++)
            {
                float at = ZAt(i, age);
                if (prevZ > at || z < at || !Blocks(i, age, p, 0.01f)) continue;
                Effects.I.Sparks(Tunnel.Point(angle, at), hot, 2);
                return true;
            }
            return false;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }
}
