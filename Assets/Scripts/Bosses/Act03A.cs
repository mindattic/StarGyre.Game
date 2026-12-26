using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    // The bosses of stages 21 to 23 (RSG-T128): a submarine that has gone on calling since her crew died, a reef beast on guard over
    // the spawn, and the thing that owns the kelp. All three are built of many parts on real joints and moved by springs, so that
    // what hangs from them follows late and comes to rest late.

    /// <summary>A number on a spring: follows late, runs past, settles.</summary>
    public struct Spring
    {
        public float X, V;
        public float Tick(float to, float stiff, float damp, float dt)
        {
            dt = Mathf.Min(dt, 0.033f);
            V += ((to - X) * stiff - V * damp) * dt;
            return X += V * dt;
        }
    }

    /// <summary>What the three are modelled with.</summary>
    static class Sinew
    {
        /// <summary>A limb through these points, drawn afresh: a point where its radius is nothing.</summary>
        public static void Limb(Weave w, IList<Vector3> p, IList<float> r, int sides, int count = 0)
        {
            int n = count > 0 ? count : p.Count;
            Vector3 side = Vector3.zero, s0 = default, u0 = default;
            for (int i = 0; i < n; i++)
            {
                Vector3 along = (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                if (along == Vector3.zero) along = Vector3.forward;
                if (i == 0) side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up);
                side = Vector3.ProjectOnPlane(side, along).normalized;
                Vector3 up = Vector3.Cross(along, side);
                if (i > 0)
                    for (int k = 0; k < sides; k++)
                    {
                        float a = k * Tunnel.TwoPi / sides, b = (k + 1) * Tunnel.TwoPi / sides;
                        Vector3 A(Vector3 c, Vector3 x, Vector3 y, float q, float rad) => c + (x * Mathf.Cos(q) + y * Mathf.Sin(q)) * rad;
                        w.From((p[i - 1] + p[i]) * 0.5f, A(p[i - 1], s0, u0, a, r[i - 1]), A(p[i], side, up, a, r[i]), A(p[i], side, up, b, r[i]), A(p[i - 1], s0, u0, b, r[i - 1]));
                    }
                s0 = side; u0 = up;
            }
        }

        /// <summary>A hoop of rod.</summary>
        public static Sculpt Hoop(this Sculpt s, Vector3 c, Vector3 x, Vector3 y, float radius, float thick, int round = 24, int sides = 6)
        {
            var p = new Vector3[round + 1]; var r = new float[round + 1];
            for (int i = 0; i <= round; i++) { float a = i * Tunnel.TwoPi / round; p[i] = c + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * radius; r[i] = thick; }
            return s.Tube(p, r, sides);
        }
    }

    // ================================================================ 21

    /// <summary>
    /// THE FATHOM. An attack submarine that went down with her crew and has two seasons of growth on her. She lies bow-on, nose a little
    /// down, so the sail and the planes stand over the bow: four armour plates hinged round her torpedo flat, each on its own ram. When she
    /// calls, the plates throw open, a mast runs her sonar out to one side on its gimbal, and with each call the water stands higher in
    /// the ring. When the hull goes, what was inside it goes on without it: Fathom.Second.cs (RSG-T313).
    /// </summary>
    public sealed partial class Fathom : KitBoss
    {
        static readonly Color Bronze = new Color(0.2f, 0.27f, 0.235f), Rust = new Color(0.25f, 0.115f, 0.06f), Pale = new Color(0.42f, 0.44f, 0.38f), Sonar = new Color(0.1f, 1f, 0.35f), Steel = new Color(0.5f, 0.6f, 0.53f);
        const int Tubes = 6, Stages = 4, Weeds = 12;
        const float Beam = 3.5f, Nose = 4.4f, Stage = 2.4f;
        /// <summary>Her side: how far back from the bow, and how far out.</summary>
        static readonly Vector2[] Side = { new Vector2(-19.5f, 0.5f), new Vector2(-18f, 1.1f), new Vector2(-15f, 2.3f), new Vector2(-11f, 3.2f), new Vector2(-6f, 3.5f), new Vector2(0f, 3.5f) };
        static readonly Vector3 Foot = new Vector3(0f, 0f, -1.2f);

        readonly Skeleton.Hinge[] petals = new Skeleton.Hinge[4], caps = new Skeleton.Hinge[Tubes], planes = new Skeleton.Hinge[4], fins = new Skeleton.Hinge[4];
        readonly Transform[] mouths = new Transform[Tubes], stages = new Transform[Stages];
        readonly List<MeshRenderer> cracks = new List<MeshRenderer>(), ports = new List<MeshRenderer>();
        Skeleton.Float boat;
        Transform sub, boom, yoke, ring, cradle, head, glow, backlight, inner, screw, search;
        Material bronze, rust, dark, bare, growth, shell;
        Weave weed;
        Spring reach, yawing, swayX, swayY, rise;
        Vector3 aim = Vector3.forward, was;
        Clear open;
        Flood flood;
        float wantRise, wantReach, wantOpen = 0.25f, wantYaw, flinch, pulse, side = 1f, crackle, bright, turn = 1f, capsOpen;
        bool dying;

        protected override float Grade => 0.4f;
        protected override float Uptime => 0.34f;
        protected override bool HullTurns => false;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 V2(float z, float r) => new Vector2(z, r);

        /// <summary>A place on her side: z back from the bow, a round her from starboard.</summary>
        static Vector3 On(float z, float a, float off, out Vector3 normal)
        {
            int i = 0;
            while (i < Side.Length - 2 && Side[i + 1].x < z) i++;
            float r = Mathf.Lerp(Side[i].y, Side[i + 1].y, Mathf.InverseLerp(Side[i].x, Side[i + 1].x, z)) + off;
            normal = V(Mathf.Cos(a), Mathf.Sin(a), 0f);
            return V(normal.x * r, normal.y * r, z);
        }

        /// <summary>A bow plate from its hinge line (v 0) to the point (v 1), out along y and forward along z.</summary>
        static Vector3 Bow(float u, float v, float off)
        {
            float k = v * 0.975f, a = (u - 0.5f) * Mathf.PI * 0.485f, r = Beam * Mathf.Pow(1f - Mathf.Pow(k, 2.2f), 0.55f) * (1f - 0.05f * k) + off;
            return V(Mathf.Sin(a) * r, Mathf.Cos(a) * r - Beam, 0.12f + Nose * k);
        }

        static Kitbash.Job Of(string part, float shade = 1f) => Kitbash.Of(part).Paint(Livery.Grey, Steel * shade, 0f);

        protected override void Build()
        {
            Body.Radius = R * 0.84f;
            backlight = Around.Backlight(Hull, new Color(0.15f, 0.65f, 0.6f), 0.34f, R * 4.4f);
            bronze = Skins.Of(Surface.Plate, Bronze, 5.2f, 0.07f); rust = Skins.Of(Surface.Plate, Rust, 3f, 0.05f); dark = Skins.Of(Surface.Plate, Bronze * 0.45f, 3f, 0.05f); bare = Skins.Of(Surface.Plate, Bronze * 1.5f, 1.6f, 0.07f);
            growth = Skins.Of(Surface.Rock, new Color(0.2f, 0.25f, 0.2f), 1.6f, 0.06f); shell = Skins.Of(Surface.Stone, Pale * 0.42f, 1.5f, 0.06f);
            sub = NewNode("Submarine");
            sub.localPosition = V(0f, -0.9f, 0.8f);
            sub.localRotation = Quaternion.Euler(19f, 180f, 0f);
            Transform hull = plating = Smith.Node(sub, "Pressure Hull");
            tower = Smith.Node(sub, "Sail Tower");
            Boat(hull);
            Sail(tower);
            Growth(hull);
            Kitbash.Join(hull);
            Kitbash.Join(tower);
            Lights();
            boat = Bones.Hang(sub, 0.5f, 0.4f); boat.Breath = 0.28f; boat.Roll = 1.6f;
            Planes();
            for (int i = 0; i < 4; i++) Petal(i);
            for (int i = 0; i < Tubes; i++) Tube(i);
            Mast();
            weed = new Weave(Hull, "Weed", Skins.Of(Surface.Hide, new Color(0.13f, 0.24f, 0.1f), 1.5f, 0.1f));
            inner = MeshKit.Child(sub, "Light Inside", Look.HaloCard, Look.Halo(new Color(0.12f, 0.8f, 0.4f), 0.5f), V(0f, 0f, 0.4f), Vector3.zero, 4f).transform;
            BuildCarcass();
        }

        // ---------------------------------------------------------------- the boat, bow along +z

        void Boat(Transform on)
        {
            MeshKit.Child(on, "Casting", Foundry.Lathe("fathom hull", 32, V2(-19.5f, 0f), Side[0], Side[1], Side[2], Side[3], Side[4], V2(-0.3f, 3.5f), V2(0f, 3.36f), V2(0f, 2.95f), V2(-2.5f, 2.75f), V2(-2.6f, 0f)), bronze, Vector3.zero, Vector3.zero);
            Sculpt iron = new Sculpt(), rivets = new Sculpt(), patch = new Sculpt(), slots = new Sculpt();
            foreach (float z in new[] { -0.7f, -3.2f, -5.8f, -8.4f, -11f, -13.4f, -15.6f })
            {
                iron.Hoop(V(0f, 0f, z), Vector3.right, Vector3.up, On(z, 0f, 0.05f, out _).x, 0.13f, 32);
                for (int i = 0; i < 28; i++) rivets.Lump(On(z + 0.3f, (i + 0.5f) * Tunnel.TwoPi / 28f, 0.02f, out _), Vector3.one * 0.08f, Quaternion.identity, 0f, 5, 3);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 8f;
                for (int k = 1; k < Side.Length - 1; k++) iron.Beam(On(Side[k].x, a, 0.04f, out _), On(Side[k + 1].x, a, 0.04f, out _), 0.17f);
            }
            // Repairs, plate over plate, each a little crooked.
            for (int i = 0; i < 22; i++)
            {
                float h = Forms.Hash(i, 3);
                Vector3 p = On(-1.6f - 11f * Forms.Hash(i, 8), i * 2.4f, 0.04f, out Vector3 n);
                Quaternion q = Quaternion.LookRotation(n, Vector3.forward) * Forge.Turn(9f * (h - 0.5f));
                Vector3 size = V(0.8f + 0.8f * h, 0.8f + 0.8f * Forms.Hash(i, 9), 0.12f);
                patch.Box(p, size, q);
                for (int c = 0; c < 4; c++) rivets.Lump(p + q * V((c % 2 - 0.5f) * size.x * 0.8f, (c / 2 - 0.5f) * size.y * 0.8f, 0.08f), Vector3.one * 0.07f, Quaternion.identity, 0f, 5, 3);
            }
            // The deck casing along her back, drain slots down both sides of it, and a rail.
            MeshKit.Child(on, "Casing", Foundry.Hull("fathom casing", new Foundry.Rib(-15f, 0.6f, 0.5f, 0.15f, 2.3f), new Foundry.Rib(-11f, 1.7f, 0.9f, 0.25f, 3.3f), new Foundry.Rib(-1.4f, 2f, 0.9f, 0.25f, 3.5f), new Foundry.Rib(-0.6f, 1.3f, 0.6f, 0.2f, 3.45f)), dark, Vector3.zero, Vector3.zero);
            for (int e = -1; e <= 1; e += 2)
            {
                for (int i = 0; i < 12; i++) slots.Box(V(e * 1.02f, 3.55f, -1.9f - 0.78f * i), V(0.06f, 0.2f, 0.42f));
                iron.Handrail(V(e * 0.85f, 3.9f, -1.5f), V(e * 0.85f, 3.9f, -6f), V(0f, 0.6f, 0f), 6);
                Of("GalacticLeopard_Parts_Fender", 0.8f).Fill(1.5f, 2.3f, 9f).Mirror(e < 0).Put(on, V(e * 3.05f, -1.5f, -6.4f), V(0f, 0f, e * 24f));
                Of("VoidWhale_Parts_Buffer", 0.7f).Fill(0.9f, 1.1f, 2.6f).Put(on, V(e * 3.35f, 1.5f, -5.4f));
                Of("HyperFalcon_Vents", 0.6f).Fill(1.1f, 0.3f, 1.6f).Put(on, V(e * 2.55f, 2.5f, -9f), V(0f, 0f, e * -45f));
                for (int i = 0; i < 2; i++)
                {
                    // Torpedoes still in their collars.
                    Vector3 at = On(-3.6f, e > 0 ? 0.3f - 0.34f * i : Mathf.PI - 0.3f + 0.34f * i, 0.45f, out Vector3 n);
                    Of("SpaceExcalibur_Missile", 0.9f).Fill(0.6f, 0.6f, 4.2f).Put(on, at);
                    for (int k = -1; k <= 1; k += 2) iron.Hoop(at + V(0f, 0f, k * 1.1f), Vector3.right, Vector3.up, 0.36f, 0.07f, 12, 5).Beam(at + V(0f, 0f, k * 1.1f), at - n * 0.5f + V(0f, 0f, k * 1.1f), 0.16f);
                }
            }
            Of("Cylinderical_CoreShort", 0.7f).Fill(5.3f, 5.3f, 1.2f).Put(on, V(0f, 0f, -2.1f));
            Of("Cylinderical_Thruster", 0.6f).Fill(2f, 2f, 2.4f).Put(on, V(0f, 0f, -18.6f));
            iron.Hoop(V(0f, 0f, -19.6f), Vector3.right, Vector3.up, 2.35f, 0.2f, 24, 6);
            Forms.Put(on, "Frames", iron, rust); Forms.Put(on, "Rivets", rivets, bare); Forms.Put(on, "Repairs", patch, Skins.Of(Surface.Plate, new Color(0.27f, 0.24f, 0.2f), 1.8f, 0.06f)); Forms.Put(on, "Slots", slots, Look.Lit(new Color(0.02f, 0.03f, 0.03f)));
            screw = Smith.Node(sub, "Screw", V(0f, 0f, -19.4f));
            Of("Cylinderical_Fan", 0.8f).Fill(4.3f, 4.3f, 0.9f).Put(screw);
        }

        void Sail(Transform on)
        {
            MeshKit.Child(on, "Sail", Foundry.Hull("fathom sail", new Foundry.Rib(0f, 2.1f, 5.6f, 0.95f), new Foundry.Rib(0.7f, 1.7f, 5.1f, 0.8f), new Foundry.Rib(3f, 1.45f, 4.6f, 0.68f), new Foundry.Rib(3.7f, 1.1f, 3.9f, 0.5f)), bronze, V(0f, 3.4f, -6.6f), V(-90f, 0f, 0f));
            Of("Bridge_Window", 0.8f).Fill(1.35f, 0.75f, 1.5f).Put(on, V(0f, 6.55f, -4.75f));
            for (int e = -1; e <= 1; e += 2) Of("SpaceExcalibur_Armor_02", 0.8f).Fill(0.3f, 2f, 3.2f).Mirror(e < 0).Put(on, V(e * 0.83f, 5.2f, -6.6f));
            Of("VoidWhale_Parts_Pipe").Tall(2.2f).Put(on, V(0.25f, 8f, -6.2f));
            Of("Storage_AntennaShort").Tall(2.9f).Put(on, V(-0.25f, 8.2f, -7f), V(0f, 0f, 7f));
            Of("ForceBadger_Support").Deep(1.9f).Put(on, V(0.2f, 7.8f, -7.9f), V(-83f, 0f, 0f));
            var iron = new Sculpt();
            for (int i = 0; i < 7; i++) iron.Beam(V(-0.3f, 3.9f + 0.4f * i, -3.98f - 0.05f * i), V(0.3f, 3.9f + 0.4f * i, -3.98f - 0.05f * i), 0.07f);
            // Stays from the sail to the bow, one of them parted.
            iron.Rod(V(0.1f, 6.9f, -4.8f), V(0.4f, 4f, -0.9f), 0.05f, 5).Tube(new[] { V(-0.1f, 6.9f, -4.8f), V(-0.35f, 5.6f, -4f), V(-0.5f, 4.4f, -3.7f) }, new[] { 0.05f, 0.05f, 0.05f }, 5);
            Forms.Put(on, "Rungs", iron, rust);
            search = Smith.Node(sub, "Search Head", V(0.25f, 9.1f, -6.2f));
            Of("ForceBadger_Sensor", 0.9f).Fill(1.3f, 0.7f, 0.9f).Put(search);
        }

        void Growth(Transform on)
        {
            // Two seasons of it, thickest along her keel and wherever water stands: mussels in clumps, worm tubes, sponge.
            Sculpt g = new Sculpt(), s = new Sculpt();
            for (int i = 0; i < 46; i++)
            {
                float a = -Mathf.PI * 0.5f + (i % 2 == 0 ? 1f : -1f) * 2.9f * Mathf.Pow(Forms.Hash(i, 4), 1.5f);
                Clump(g, s, On(-0.4f - 12f * Forms.Hash(i, 5), a, 0.05f, out Vector3 n), n, i);
            }
            for (int i = 0; i < 9; i++) Clump(g, s, V(i % 2 == 0 ? 0.85f : -0.85f, 3.9f + 2.6f * Forms.Hash(i, 2), -4.6f - 3.6f * Forms.Hash(i, 6)), V(i % 2 == 0 ? 1f : -1f, 0f, 0f), i);
            Forms.Put(on, "Growth", g, growth); Forms.Put(on, "Mussels", s, shell);
        }

        static void Clump(Sculpt g, Sculpt s, Vector3 p, Vector3 n, int i, float size = 1f)
        {
            float k = (0.22f + 0.3f * Forms.Hash(i, 6)) * size;
            Quaternion q = Quaternion.LookRotation(n, Vector3.forward);
            g.Lump(p, V(k * 1.5f, k * 1.2f, k * 0.7f), q, 0.19f, 8, 5);
            for (int c = 0; c < 6; c++)
            {
                float b = c * 1.05f + i, r = k * (0.7f + 0.5f * Forms.Hash(i, c));
                Vector3 o = p + q * V(Mathf.Cos(b) * r, Mathf.Sin(b) * r, k * 0.45f);
                if (i % 3 == 0) s.Tube(new[] { o - n * 0.1f, o + n * 0.1f, o + n * 0.22f + Vector3.up * 0.06f }, new[] { 0.04f, 0.045f, 0.06f }, 6);
                else s.Lump(o, V(0.1f, 0.18f, 0.07f), q * Forge.Turn(b * 57f), 0.05f, 6, 4);
            }
        }

        /// <summary>Scuttles along both sides and in the sail, most of them still lit, and the seams that will open when she goes, bow first.</summary>
        void Lights()
        {
            for (int i = 0; i < 14; i++)
            {
                bool sail = i >= 10;
                float e = i % 2 == 0 ? 1f : -1f, z = sail ? -5.6f - 1.3f * (i / 2 - 5) : -1.6f - 1.9f * (i / 2);
                Vector3 p = On(z, e > 0f ? 0.95f : Mathf.PI - 0.95f, 0.03f, out Vector3 n);
                if (sail) { n = V(e, 0f, 0f); p = V(e * 0.82f, 6.5f, z); }
                Forms.Put(sub, "Rim", new Sculpt().Hoop(p + n * 0.05f, Vector3.Cross(Vector3.forward, n), Vector3.forward, 0.3f, 0.09f, 12, 5), rust);
                ports.Add(Forms.Put(sub, "Port", new Sculpt().Lump(p, V(0.29f, 0.29f, 0.1f), Quaternion.LookRotation(n, Vector3.forward), 0f, 12, 5), i % 5 == 1 ? Dead : Look.Glow(new Color(0.75f, 0.62f, 0.3f), 0.9f)).GetComponent<MeshRenderer>());
            }
            for (int i = 0; i < 7; i++)
            {
                var p = new List<Vector3>(); var r = new List<float>();
                float a = Mathf.PI * (0.5f + 0.17f * (i % 3 - 1));
                for (int k = 0; k < 7; k++) { a += 0.2f * (Forms.Hash(i, k) - 0.5f); p.Add(On(-0.2f - 2.1f * i - 0.42f * k, a, 0.1f, out _)); r.Add(k == 6 ? 0f : 0.11f); }
                Crack(sub, p, r);
            }
        }

        static Material Dead => Skins.Of(Surface.Ice, new Color(0.05f, 0.07f, 0.08f), 1f, 0.06f);

        void Crack(Transform on, List<Vector3> p, List<float> r)
        {
            MeshRenderer c = Forms.Put(on, "Crack", new Sculpt().Tube(p, r, 4), Look.Glow(new Color(0.65f, 1f, 0.8f), 2f)).GetComponent<MeshRenderer>();
            c.gameObject.SetActive(false);
            cracks.Add(c);
        }

        void Planes()
        {
            for (int i = 0; i < 4; i++)
            {
                float e = i % 2 == 0 ? 1f : -1f; bool sail = i < 2;
                Transform t = Smith.Node(sub, sail ? "Sail Plane" : "Bow Plane", sail ? V(e * 0.7f, 5.9f, -6.3f) : V(e * 3.3f, 0.5f, -4.4f));
                Of("Cylinderical_Joint", 0.7f).Fill(0.6f, 0.9f, 0.6f).Put(t, Vector3.zero, V(0f, 0f, 90f));
                Of("StarSparrow_Wing", 0.85f).Fill(0.34f, sail ? 3.1f : 3.4f, sail ? 1.9f : 2.4f).Pivot(0f, -1f, 0f).Put(t, V(e * 0.2f, 0f, 0f), V(0f, 0f, -90f * e));
                planes[i] = Bones.Bend(t, Vector3.right, -32f, 32f, 0.9f, 0.4f);
                Transform f = Smith.Node(sub, "Stern Fin", V(0f, 0f, -15.8f));
                f.localRotation = Forge.Turn(45f + 90f * i);
                Transform rudder = Smith.Node(f, "Rudder", V(0f, 1.7f, 0f));
                Of("SpaceExcalibur_Small_Wing", 0.85f).Fill(0.4f, 3.4f, 2.4f).Pivot(0f, -1f, 0f).Put(rudder);
                fins[i] = Bones.Bend(rudder, Vector3.up, -28f, 28f, 1f, 0.4f);
            }
        }

        // ---------------------------------------------------------------- the bow

        void Petal(int i)
        {
            Transform frame = Smith.Node(sub, "Bow Frame");
            frame.localRotation = Forge.Turn(45f + 90f * i);
            Of("Storage_Hinge", 0.7f).Fill(0.7f, 3.4f, 0.7f).Put(frame, V(0f, Beam - 0.05f, -0.1f), V(0f, 0f, 90f));
            Transform t = Smith.Node(frame, "Bow Plate", V(0f, Beam, 0f)), still = Smith.Node(t, "Plate");
            MeshKit.Child(still, "Armour", Foundry.Sheet("fathom bow", 12, 14, (u, v) => Bow(u, v, 0f), (u, v) => 0.24f), bronze, Vector3.zero, Vector3.zero);
            MeshKit.Child(still, "Collar", Foundry.Sheet("fathom bow collar", 12, 2, (u, v) => Bow(u, 0.02f + 0.13f * v, 0.2f), (u, v) => 0.14f), rust, Vector3.zero, Vector3.zero);
            MeshKit.Child(still, "Doubler", Foundry.Sheet("fathom bow doubler", 6, 8, (u, v) => Bow(0.27f + 0.46f * u, 0.26f + 0.44f * v, 0.2f), (u, v) => 0.12f), dark, Vector3.zero, Vector3.zero);
            MeshKit.Child(still, "Keel", Foundry.Sheet("fathom bow keel", 2, 10, (u, v) => Bow(0.47f + 0.06f * u, 0.16f + 0.8f * v, 0.2f), (u, v) => 0.3f), rust, Vector3.zero, Vector3.zero);
            Sculpt ribs = new Sculpt(), bolts = new Sculpt(), g = new Sculpt(), s = new Sculpt();
            for (int k = 0; k < 5; k++)
            {
                // Frames inside, seen when she opens.
                float u = 0.08f + 0.21f * k;
                for (int j = 0; j < 8; j++) ribs.Beam(Bow(u, j / 8f, -0.1f), Bow(u, (j + 1) / 8f, -0.1f), 0.17f);
                if (k > 0) for (int j = 0; j < 7; j++) ribs.Beam(Bow(j / 7f, 0.19f * k, -0.08f), Bow((j + 1) / 7f, 0.19f * k, -0.08f), 0.14f);
            }
            for (int e = 0; e < 2; e++)
                for (int k = 0; k < 6; k++)
                {
                    // Locking dogs down both edges.
                    ribs.Box(Bow(e == 0 ? 0.06f : 0.94f, 0.12f + 0.135f * k, 0.02f), V(0.42f, 0.36f, 0.3f), Forge.Turn(e == 0 ? 35f : -35f));
                    bolts.Lump(Bow(e == 0 ? 0.2f : 0.8f, 0.2f + 0.11f * k, 0.27f), Vector3.one * 0.09f, Quaternion.identity, 0f, 5, 3);
                }
            for (int k = 0; k < 6; k++) Clump(g, s, Bow(0.12f + 0.76f * Forms.Hash(k, i), 0.1f + 0.7f * Forms.Hash(k, i + 5), 0.24f), Vector3.up, k + i, i > 1 ? 0.9f : 0.55f);
            Forms.Put(still, "Ribs", ribs, dark); Forms.Put(still, "Bolts", bolts, bare); Forms.Put(still, "Growth", g, growth); Forms.Put(still, "Mussels", s, shell);
            Of("ForceBadger_Thruster", 0.7f).Fill(0.8f, 0.4f, 0.9f).Put(still, Bow(0.24f, 0.4f, 0.3f), V(20f, 0f, 20f));
            Kitbash.Join(still);
            petals[i] = Bones.Bend(t, Vector3.left, 0f, 96f, 1.1f, 0.42f);
            var p = new List<Vector3>(); var r = new List<float>();
            for (int k = 0; k < 8; k++) { p.Add(Bow(0.35f + 0.3f * Forms.Hash(k, i + 20), 0.94f - 0.125f * k, 0.36f)); r.Add(k == 0 ? 0f : 0.1f); }
            Crack(t, p, r);
            Transform barrel = Smith.Node(frame, "Ram", V(0f, Beam + 0.45f, -2.3f)), rod = Smith.Node(t, "Ram End", V(0f, 0.6f, 1.4f));
            MeshKit.Child(barrel, "Tube", Foundry.Lathe("fathom ram", 10, V2(-0.2f, 0f), V2(-0.2f, 0.3f), V2(1.9f, 0.24f), V2(2f, 0.3f), V2(2.2f, 0.3f), V2(2.2f, 0f)), dark, Vector3.zero, Vector3.zero);
            MeshKit.Child(rod, "Rod", Foundry.Lathe("fathom ram rod", 8, V2(-0.18f, 0f), V2(-0.18f, 0.24f), V2(0.18f, 0.24f), V2(0.2f, 0.13f), V2(2f, 0.13f), V2(2f, 0f)), bare, Vector3.zero, Vector3.zero);
            Bones.Push(barrel, rod);
        }

        void Tube(int i)
        {
            float a = (i + 0.5f) * Tunnel.TwoPi / Tubes;
            Transform t = Smith.Node(sub, "Torpedo Tube", V(Mathf.Cos(a) * 1.95f, Mathf.Sin(a) * 1.95f, -1.5f));
            t.localRotation = Forge.Turn(a * Mathf.Rad2Deg - 90f);
            MeshKit.Child(t, "Tube", Foundry.Lathe("fathom tube", 14, V2(-0.6f, 0.5f), V2(0.5f, 0.5f), V2(0.62f, 0.6f), V2(0.8f, 0.6f), V2(0.8f, 0.4f), V2(-0.4f, 0.38f), V2(-0.4f, 0f)), rust, Vector3.zero, Vector3.zero);
            mouths[i] = Smith.Node(t, "Mouth", V(0f, 0f, 0.9f));
            Transform c = Smith.Node(t, "Cap", V(0f, 0.6f, 0.85f));
            MeshKit.Child(c, "Door", Foundry.Lathe("fathom cap", 14, V2(-0.05f, 0f), V2(-0.05f, 0.52f), V2(0.1f, 0.52f), V2(0.2f, 0.3f), V2(0.2f, 0f)), bare, V(0f, -0.6f, 0f), Vector3.zero);
            MeshKit.Child(c, "Lug", MeshKit.Box(V(0.3f, 0.3f, 0.22f)), dark, Vector3.zero, Vector3.zero);
            caps[i] = Bones.Bend(c, Vector3.left, 0f, 118f, 3f, 0.4f);
        }

        void Mast()
        {
            Of("Bridge_TurretNeck", 0.7f).Fill(1.5f, 1.5f, 1.5f).Put(sub, Foot);
            boom = Smith.Node(sub, "Mast", Foot);
            for (int i = 0; i < Stages; i++)
            {
                stages[i] = Smith.Node(boom, "Mast Stage");
                float r = 0.5f - 0.075f * i;
                var s = new Sculpt();
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = Yard.At(k * Tunnel.TwoPi / 3f, r), q = Yard.At((k + 1) * Tunnel.TwoPi / 3f, r);
                    s.Rod(p, p + V(0f, 0f, Stage), 0.075f, 6);
                    for (int j = 0; j < 3; j++) s.Rod(p + V(0f, 0f, j * 0.8f), q + V(0f, 0f, (j + 1) * 0.8f), 0.045f, 5);
                }
                s.Hoop(V(0f, 0f, Stage - 0.08f), Vector3.right, Vector3.up, r + 0.1f, 0.1f, 14, 5).Hoop(V(0f, 0f, 0.08f), Vector3.right, Vector3.up, r + 0.04f, 0.07f, 14, 5);
                Forms.Put(stages[i], "Truss", s, i % 2 == 0 ? dark : rust);
            }
            // A yoke at the end of it, a ring that turns in the yoke, a cradle that turns in the ring.
            yoke = Smith.Node(boom, "Yoke");
            Forms.Put(yoke, "Fork", new Sculpt().Tube(new[] { V(-1.95f, 0f, 1.7f), V(-1.8f, 0f, 0.7f), V(-0.9f, 0f, 0f), V(0.9f, 0f, 0f), V(1.8f, 0f, 0.7f), V(1.95f, 0f, 1.7f) }, new[] { 0.16f, 0.2f, 0.24f, 0.24f, 0.2f, 0.16f }, 8).Rod(V(-2.15f, 0f, 1.7f), V(-1.6f, 0f, 1.7f), 0.22f, 8).Rod(V(1.6f, 0f, 1.7f), V(2.15f, 0f, 1.7f), 0.22f, 8), dark);
            ring = Smith.Node(yoke, "Gimbal Ring", V(0f, 0f, 1.7f));
            Forms.Put(ring, "Ring", new Sculpt().Hoop(Vector3.zero, Vector3.right, Vector3.up, 1.62f, 0.13f, 26, 6).Rod(V(0f, 1.3f, 0f), V(0f, 1.8f, 0f), 0.18f, 8).Rod(V(0f, -1.3f, 0f), V(0f, -1.8f, 0f), 0.18f, 8), rust);
            cradle = Smith.Node(ring, "Cradle");
            var cage = new Sculpt();
            for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f + 0.39f; Vector3 o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)); cage.Tube(new[] { o * 0.5f + Vector3.up * 0.95f, o * 1.2f + Vector3.up * 0.4f, o * 1.22f + Vector3.down * 0.4f, o * 0.5f + Vector3.down * 0.95f }, new[] { 0.07f, 0.07f, 0.07f, 0.07f }, 6); }
            Forms.Put(cradle, "Cage", cage.Hoop(Vector3.zero, Vector3.right, Vector3.forward, 1.24f, 0.08f, 20, 5), rust);
            Forms.Put(cradle, "Housing", new Sculpt().Tube(new[] { V(0f, 1.1f, 0f), V(0f, 0.8f, 0f), V(0f, 0.55f, 0f), V(0f, -0.55f, 0f), V(0f, -0.8f, 0f), V(0f, -1.1f, 0f) }, new[] { 0.3f, 0.62f, 0.86f, 0.86f, 0.62f, 0.3f }, 14), dark);

            head = NewNode("Sonar");
            var cells = new Sculpt();
            for (int row = 0; row < 3; row++) for (int k = 0; k < 12; k++) { float a = (k + row * 0.5f) * Tunnel.TwoPi / 12f; cells.Box(V(Mathf.Cos(a) * 0.9f, 0.36f - 0.36f * row, Mathf.Sin(a) * 0.9f), V(0.34f, 0.27f, 0.16f), Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f)); }
            Lamp(head, cells.Done("sonar cells"), Vector3.zero);
            glow = MeshKit.Child(Hull, "Call", Look.HaloCard, Look.Halo(Sonar, 0.8f), Vector3.zero, Vector3.zero, 1f).transform;
            Core = new Part { Name = "Emitter", T = head, Hp = 100, Max = 100, Color = Sonar, Size = 2f };
            Ride(Core, cradle);
            Guard(open = new Clear(), Core);
        }

        /// <summary>Only while the sonar is out past the bow plates, and only from the side it has swung out to.</summary>
        sealed class Clear : Lock
        {
            public bool Out;
            public float At = 0.5f;
            public override bool Open(Part p) => Out;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Out ? At : float.NaN;
        }

        // ---------------------------------------------------------------- the fight

        void Call()
        {
            pulse = 1f;
            boat.Kick(V(-side * 1.5f, 0f, -5f), V(9f, 0f, side * 14f));
            foreach (Skeleton.Hinge p in petals) p.Kick(150f);
            AudioHub.I.Play(Sfx.Ping, 1f, 0.42f); AudioHub.I.Play(Sfx.Ping, 0.7f, 0.84f); AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.4f);
            Effects.I.Shock(head.position, Sonar, 5f, 0.6f);
            Juice.I.Shake(0.3f);
        }

        protected override IEnumerator Round()
        {
            flood = Flood.Create(G.HazardRoot, Halved ? 0.3f : 0f);
            G.AddHazard(flood);
            float[] level = Halved ? new[] { -0.42f, -0.08f, 0.14f } : new[] { -0.6f, -0.24f, 0.1f };
            for (int k = 0; k < 3; k++)
            {
                side = -side;
                // She shuts up tight and leans the other way first; then the plates throw open and the mast runs out.
                wantOpen = 0.04f; wantYaw = -side; turn = 4f;
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.35f);
                yield return Wait(0.62f);
                open.At = side > 0f ? 0.5f : Mathf.PI - 0.5f;
                wantOpen = 1f; wantYaw = side;
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.4f);
                yield return Wait(0.4f);
                wantReach = 1f;
                yield return Wait(0.55f);
                open.Out = true;
                Call();
                flood.Raise(level[k]);
                wantRise = 1.1f * (k + 1);        // she floats on it
                yield return Wait(1.05f);
                // The call goes out as a ring of light: there is one gap in it, up where the water has not reached.
                Wave(Sonar, 0.9f, 0.5f, 0.55f, Mathf.PI * 0.5f - side * (Halved ? 0.75f : 0.5f));
                yield return Wait(Halved ? 1.45f : 1.75f);
                open.Out = false;
                wantReach = 0f;
                yield return Wait(0.3f);
            }
            wantOpen = 0.55f; wantYaw = 0f; turn = 1f;
            yield return Wait(0.5f);
            flood.Drain(); wantRise = 0f;
            AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.3f);
            // What she still carries: a spread from the tubes, and charges rolled out while the water falls.
            float you = G.Player.Angle;
            capsOpen = 1f;
            yield return Wait(0.4f);
            for (int i = 0; i < (Halved ? 7 : 5); i++)
            {
                Transform m = mouths[i % Tubes];
                Vfx.I.Wake(m.position, new Color(1f, 0.55f, 0.15f), 1.6f);
                boat.Kick(V(0f, 0f, -0.9f), V(-3f, 0f, 0f));
                yield return AimedBurst(() => m.position, 1, 0.16f, 14f);
            }
            yield return Wait(0.6f);
            capsOpen = 0f; wantOpen = 0.25f;
            Charges c = PlantCharges(0.36f, new Color(1f, 0.55f, 0.15f), 1.5f, 0.35f, you, you + 1.1f, you - 1.1f, you + Mathf.PI);
            yield return Until(c);
            yield return Wait(0.3f);
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.4f, lit ? 0.7f : 0.5f);

        protected override void OnHalved()
        {
            // An upper bow plate drops on its hinge, a sail plane tears off, half the scuttles blow in, and the first seams show.
            petals[0].Limp = true; petals[0].Droop = 74f;
            Transform lost = planes[0].T;
            Vfx.I.Fireball(lost.position, 1.8f, new Color(1f, 0.6f, 0.25f));
            Vfx.I.Fireball(petals[0].T.position, 1.3f, new Color(1f, 0.6f, 0.25f));
            Bones.Shed(lost, V(-6f, 3f, -5f));
            for (int i = 0; i < ports.Count; i += 2) { Effects.I.Sparkle(ports[i].bounds.center, Brine.Foam, 6, 1.2f); ports[i].sharedMaterial = Dead; }
            for (int i = 0; i < 3; i++) cracks[i * 3].gameObject.SetActive(true);
            boat.Kick(V(0f, -3f, 0f), V(0f, 0f, 60f * side));
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.9f);
            Juice.I.Shake(0.7f);
        }

        protected override void OnHurt(float share) => flinch = 1f;

        protected override void Pose(float dt)
        {
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 4f);
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 1.1f);
            float t = FightTime + 0.01f;
            Around.Fade(backlight, CurrentZ - Z);
            if (Form == 2) { PoseSilent(dt, t); return; }
            float y = yawing.Tick(wantYaw, 9f, 3.4f, dt);
            boat.Shift = V(0.5f * y, 0.35f * Mathf.Sin(t * 0.7f) + rise.Tick(dying ? 0f : wantRise, 1.6f, 2.2f, dt), 0f);
            boat.Lean = V((Halved ? 4f : 0f) + 2.5f * Mathf.Sin(t * 0.6f) - 3f * pulse, 13f * Mathf.Sin(t * 0.37f) * (1f - 0.7f * Mathf.Abs(wantYaw)) + 11f * y, 9f * y + (Halved ? 5f : 0f));
            for (int i = 0; i < 4; i++)
            {
                petals[i].Aim = 86f * wantOpen + 5f * Mathf.Sin(t * 1.5f - i * 0.8f) * Mathf.Clamp01(wantOpen * 4f);
                planes[i].Aim = 20f * Mathf.Sin(t * 0.9f - i * 0.5f) + (i % 2 == 0 ? -14f : 14f) * y;
                fins[i].Aim = 16f * Mathf.Sin(t * 0.8f - 1f - i * 0.4f) + 18f * wantYaw;
            }
            for (int i = 0; i < Tubes; i++) caps[i].Aim = dying ? 60f + 40f * Mathf.Sin(t * 9f + i) : 110f * capsOpen;
            screw.Rotate(0f, 0f, dt * 150f * turn);
            search.localRotation = Quaternion.Euler(0f, t * 60f, 0f);

            // The mast: run in behind the plates, or out past them to the side she calls on.
            float k = reach.Tick(wantReach, 46f, 8.5f, dt);
            Vector3 mark = sub.InverseTransformPoint(Hull.TransformPoint(V(Mathf.Cos(open.At) * 6.2f, Mathf.Sin(open.At) * 6.2f, -4.4f))) - Foot, ahead = V(0.12f * Mathf.Sin(t * 1.1f), 0.12f * Mathf.Cos(t * 0.8f), 1f);
            aim = Vector3.Slerp(ahead.normalized, mark.normalized, Mathf.Clamp01(k)).normalized;
            float length = Mathf.LerpUnclamped(1.5f, mark.magnitude - 1.7f, k) + 0.08f * flinch * Mathf.Sin(t * 40f);
            boom.localRotation = Quaternion.LookRotation(aim);
            for (int i = 0; i < Stages; i++) stages[i].localPosition = V(0f, 0f, length * (i + 1f) / Stages - Stage);
            yoke.localPosition = V(0f, 0f, length);
            // The sonar hangs back in its rings when the mast moves, and runs on when it stops.
            Vector3 now = sub.InverseTransformPoint(yoke.position), moved = (now - was) / Mathf.Max(dt, 0.004f);
            was = now;
            swayX.Tick(Mathf.Clamp(moved.x * 9f, -60f, 60f) + 12f * Mathf.Sin(t * 1.7f), 38f, 3.6f, dt);
            swayY.Tick(Mathf.Clamp(moved.y * 9f, -50f, 50f) + 10f * Mathf.Sin(t * 1.3f + 1f), 32f, 3.2f, dt);
            ring.localRotation = Quaternion.Euler(swayY.X, 0f, 0f);
            cradle.localRotation = Quaternion.Euler(0f, swayX.X + t * 70f, 0f);

            bright = Mathf.MoveTowards(bright, open.Out ? 1f : 0.25f, dt * 3f);
            glow.localPosition = Hull.InverseTransformPoint(cradle.position) + Vector3.back * 1.6f;
            glow.localScale = Vector3.one * ((State == St.Intro ? 0.4f : 1f) * (3.2f * bright + 6f * pulse + 0.5f * Mathf.Sin(t * 6f) * bright));
            inner.rotation = Quaternion.identity;
            inner.localScale = Vector3.one * (2.5f + 5f * pulse + (dying ? 14f * crackle : 0f));
            Strands(t);
            if (State != St.Dying) CoreOpen = open.Out;
        }

        void Strands(float t)
        {
            weed.Clear();
            var p = new Vector3[7]; var r = new float[7];
            for (int i = 0; i < Weeds; i++)
            {
                float a = -Mathf.PI * 0.5f + (i / (Weeds - 1f) - 0.5f) * 4.2f, len = 1.6f + 2.4f * Forms.Hash(i, 7);
                Vector3 at = On(-0.5f - 5f * Forms.Hash(i, 9), a, 0.1f, out Vector3 n), d = Hull.InverseTransformDirection(sub.TransformDirection(n));
                p[0] = Hull.InverseTransformPoint(sub.TransformPoint(at));
                for (int j = 1; j < 7; j++)
                {
                    float k = j / 6f;
                    d = Vector3.Lerp(d, Vector3.down + V(-yawing.V * 0.35f + 0.4f * Mathf.Sin(t * 1.6f + i - k * 3f), 0f, -0.2f), 0.45f).normalized;
                    p[j] = p[j - 1] + d * (len / 6f);
                    r[j] = 0.13f * (1f - k) * (j % 2 == 0 ? 1f : 1.7f);
                }
                r[0] = 0.1f;
                Sinew.Limb(weed, p, r, 4);
            }
            weed.Done();
        }

        protected override IEnumerator Die()
        {
            if (Form == 2) { yield return DieSilent(); yield break; }
            // The last call has no answer either. The bow falls open, her seams part from the bow aft, light fills her, and she goes in on herself.
            dying = true; open.Out = false; wantReach = 0.3f; wantYaw = 0f; turn = 0.2f;
            boat.Kick(Vector3.zero, V(0f, 0f, 70f * side));
            for (int i = 0; i < cracks.Count; i++)
            {
                MeshRenderer c = cracks[(i + 7) % cracks.Count];        // the bow plates' seams were made last, and go first
                c.gameObject.SetActive(true);
                crackle = (i + 1f) / cracks.Count;
                if (i < 4) { petals[i].Limp = true; petals[i].Droop = i < 2 ? 70f : 95f; }
                boat.Kick(Random.insideUnitSphere * 3f, Random.insideUnitSphere * 25f); flinch = 1f;
                Vector3 at = c.bounds.center;
                Effects.I.Sparkle(at, new Color(0.6f, 1f, 0.85f), 8, 1.5f);
                Effects.I.Debris(at, Bronze * 1.8f, 5, 1.2f);
                AudioHub.I.Play(Sfx.Hit, 0.8f, 0.35f + 0.05f * i);
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.42f - 0.02f * i);
                Juice.I.Shake(0.12f + 0.04f * i);
                yield return Wait(Mathf.Lerp(0.42f, 0.14f, crackle));
            }
            foreach (MeshRenderer m in ports) m.sharedMaterial = Look.Glow(new Color(0.65f, 1f, 0.8f), 2f);
            pulse = 1f;
            AudioHub.I.Play(Sfx.Ping, 1f, 0.3f);
            yield return Wait(0.45f);
            Vector3 full = transform.localScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f)
            {
                // Crushed: she folds from the sides first.
                float e = t * t;
                transform.localScale = Vector3.Scale(full, V(Mathf.Max(0.04f, 1f - e * 1.1f), Mathf.Max(0.05f, 1f - 0.7f * e), Mathf.Max(0.04f, 1f - e)));
                if (Random.value < 0.8f) Effects.I.Sparks(CentrePos + (Vector3)(Random.insideUnitCircle.normalized * R * (1.2f - e)), Brine.Foam, 2);
                Juice.I.Shake(0.2f);
                yield return null;
            }
            HideAll();
            transform.localScale = full;
            Vfx.I.Fireball(CentrePos, 5f, new Color(0.5f, 1f, 0.85f));
            Effects.I.Burst(CentrePos, new Color(0.6f, 1f, 0.9f), 6f, 40, false);
            Effects.I.Shock(CentrePos, Brine.Foam, 12f, 0.7f);
            Effects.I.Debris(CentrePos, Bronze * 1.8f, 30, 2f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Flash(new Color(0.7f, 1f, 0.9f), 0.6f);
            Juice.I.Shake(1f);
        }
    }

    /// <summary>
    /// Water across the ring, up to a level. It is solid to a ship until it drains. After the Fathom is hurt it slops from side to side as
    /// well. Levels are in ring radii, up from the middle.
    /// </summary>
    public sealed class Flood : Hazard
    {
        const int Wide = 24, Along = 15;
        const float Front = -1.4f, Back = 84f, Dry = -1.7f;
        Weave water, foam, veil;
        Weave[] sheets;
        static readonly Vector2[] Kinds = { new Vector2(0f, 0.5f), new Vector2(0.85f, 1f) };
        float level = Dry, want = Dry, slop, age, hurt;
        bool draining;
        /// <summary>It is only running out: she has gone to pieces (RSG-T313).</summary>
        public bool Harmless;

        public static Flood Create(Transform parent, float slop)
        {
            var go = new GameObject("Flood");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<Flood>();
            f.slop = slop;
            Material wet = Weave.Water(Brine.Deep, Brine.Mid * 1.4f, Brine.Foam * 0.8f);
            f.water = new Weave(go.transform, "Water", wet);
            f.foam = new Weave(go.transform, "Foam", wet);
            f.sheets = new[] { f.water, f.foam };
            f.veil = new Weave(go.transform, "Under Water", Brine.Veil(new Color(0.03f, 0.2f, 0.25f, 0.5f)));
            f.Draw();
            return f;
        }

        public void Raise(float to) => want = to;
        public void Drain() { want = Dry; draining = true; }

        float Tip(float at) => slop * Mathf.Sin(at * 1.75f);
        bool Under(Vector2 p, float hull, float later)
        {
            float t = Tip(age + later), l = Mathf.MoveTowards(level, want, later * 0.75f);
            return Mathf.Cos(t) * p.y - Mathf.Sin(t) * p.x < l + hull;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt; hurt -= dt;
            level = Mathf.MoveTowards(level, want, dt * (draining ? 1.1f : 0.75f) * Mathf.Clamp(Mathf.Abs(want - level) * 6f, 0.15f, 1f));
            Draw();
            PlayerShip ship = game.Player;
            if (!Harmless && ship.Alive && hurt <= 0f && !(draining && level < -1.02f) && Under((Vector2)ship.Position / Tunnel.RingRadius, HullHalf * 0.6f / Tunnel.RingRadius, 0f)) { hurt = 0.6f; Effects.I.Sparkle(ship.Position, Brine.Foam, 12, 1.4f); game.PlayerCrash(); }
            if (draining && level <= Dry + 0.02f) Remove();
        }

        float Height(float x, float z) => 0.3f * Mathf.Sin(x * 0.5f + age * 2.1f + z * 0.13f) + 0.24f * Mathf.Sin(z * 0.42f - age * 2.7f + x * 0.2f) + 0.12f * Mathf.Sin(x * 1.3f - age * 3.4f);

        void Draw()
        {
            water.Clear(); foam.Clear(); veil.Clear();
            float t = Tip(age), y = level * Tunnel.RingRadius;
            Vector3 x = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f), u = new Vector3(-x.y, x.x, 0f);
            Vector3 P(int i, int j)
            {
                float a = (i / (float)Wide - 0.5f) * 60f, k = j / (float)Along, z = Mathf.Lerp(Front, Back, k * k);
                return x * a + u * (y + Height(a, z) * (0.5f + k)) + new Vector3(0f, 0f, z) + Brine.Bend(z) * Tunnel.EaseInOut(z / 24f);
            }
            for (int j = 0; j < Along; j++)
                for (int i = 0; i < Wide; i++)
                    water.Quad(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j));
            // Foam lies on it in long thin streaks, thickest in the middle, drawn out to nothing.
            for (int n = 0; n < 34; n++)
            {
                float a = (Forms.Hash(n, 2) - 0.5f) * 46f, z = 1f + Mathf.Repeat(60f * Forms.Hash(n, 4) - age * 9f, 60f), long1 = 2f + 3f * Forms.Hash(n, 6), wide = (0.12f + 0.2f * Forms.Hash(n, 7)) * Mathf.Clamp01((60f - z) / 12f);
                Vector3 On(float x1, float z1) => x * x1 + u * (y + Height(x1, z1) * (0.5f + Mathf.Sqrt((z1 - Front) / (Back - Front))) + (y > 0f ? -0.1f : 0.1f)) + new Vector3(0f, 0f, z1) + Brine.Bend(z1) * Tunnel.EaseInOut(z1 / 24f);
                foam.Quad(On(a - long1, z), On(a, z + wide), On(a + long1, z + 0.4f), On(a, z - wide));
            }
            for (int i = 0; i < Wide; i++)
            {
                Vector3 a = P(i, 0), b = P(i + 1, 0), n = Vector3.back * 0.06f;
                float h = 0.3f + 0.25f * Mathf.Sin(i * 1.9f + age * 3f), h2 = 0.3f + 0.25f * Mathf.Sin((i + 1) * 1.9f + age * 3f);
                foam.Quad(a + n, b + n, b + n - u * h2, a + n - u * h);
                veil.Quad(a, b, b - u * 26f, a - u * 26f);
            }
            Weave.Wet(sheets, Kinds); veil.Done();
        }

        public override bool Threatens(float angle, float within) => Harmless ? false : Under(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.12f, 0f) || Under(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.12f, within);
        public override float LaneAt(float angle) => Threatens(angle, 0.7f) ? Mathf.PI * 0.5f + (Tunnel.Delta(Mathf.PI * 0.5f, angle) > 0f ? 0.6f : -0.6f) : float.NaN;
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            // Fire from under it or through it is lost.
            if (level < -1f || prevZ > 6f) return false;
            return Under((Vector2)b / Tunnel.RingRadius, -0.05f, 0f);
        }
        void OnDestroy() => Brine.Release(gameObject);
    }

    // ================================================================ 22

    /// <summary>
    /// SPINEBACK. A reef beast the size of a gunboat, round as a mine and plated like one: every scute carries a spine on its own root,
    /// laid flat along it until it is roused. Two yellow eyes in sockets of bone, a beak that cracks coral. It guards the spawn. It
    /// gulps, swells, rolls its pale belly up at you, and its spines stand out through the whole ring; then they go down again, a slice
    /// at a time.
    /// </summary>
    public sealed class Spineback : KitBoss
    {
        static readonly Color Hide = new Color(0.25f, 0.12f, 0.12f), Bone = new Color(0.36f, 0.3f, 0.23f), Belly = new Color(0.44f, 0.29f, 0.25f), Eye = new Color(1f, 0.6f, 0.05f), Venom = new Color(0.75f, 1f, 0.12f), Fin = new Color(0.56f, 0.24f, 0.12f), Heart0 = new Color(1f, 0.3f, 0.12f);
        const int Scutes = 78, Rings = 20, Sides = 24, Rays = 10;
        sealed class Scute { public Transform T, Spine; public float U, A, Size, Lag; public Spring Up; public bool Bare; }
        readonly List<Scute> scutes = new List<Scute>();
        readonly Transform[] eye = new Transform[2], brow = new Transform[2], lid = new Transform[2], gill = new Transform[6];
        Transform fish, upper, lower, heart, backlight, face;
        Weave back, pale, fins, rays;
        Spring swell, pitch, yaw, roll, jaw;
        Timed open;
        float wantSwell, wantPitch, wantYaw, wantRoll, wantJaw, erect, wantErect, flinch, blink, blinkIn = 2f, stroke = 1f, beat, gone;
        int hp;
        SpineRing ring;

        protected override float Grade => 0.45f;
        protected override float Uptime => 0.4f;
        protected override bool HullTurns => false;
        protected override float BodyDepth => 3f;

        // ---- its shape. Nose at -z, back up. u runs nose to tail, a round it: 0 to its left as you face it... to the right on the screen.

        static float Girth(float u) => u < 0.06f ? Mathf.Lerp(0.95f, 1.9f, u / 0.06f) : u < 0.72f ? Mathf.Lerp(1.9f, 4.1f, Mathf.Sin(Mathf.Clamp01((u - 0.06f) / 0.38f) * Mathf.PI * 0.5f)) * (u > 0.44f ? 1f - 0.42f * Mathf.Pow((u - 0.44f) / 0.28f, 2f) : 1f) : Mathf.Lerp(4.1f * 0.58f, 0.75f, Tunnel.EaseOut((u - 0.72f) / 0.28f));
        Vector3 At(float u, float a)
        {
            float s = swell.X, g = Girth(u), c = Mathf.Cos(a), e = Mathf.Sin(a), mid = Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - 0.02f) / 0.86f));
            g *= 1f + (0.34f + 0.16f * Mathf.Max(0f, -e)) * s * mid + 0.02f * Mathf.Sin(beat * 1.7f) * mid;
            // A brow, a flat-sided face, a keel of belly.
            float w = g * (1f - 0.1f * Mathf.Max(0f, 0.3f - u) * 3f), h = g * (0.93f + (e < 0f ? 0.1f * mid : 0f));
            float z = Mathf.Lerp(-5f, 5.8f, u) * (1f - 0.13f * s), bend = u > 0.55f ? (u - 0.55f) * (u - 0.55f) * 9f : 0f;
            return new Vector3(c * w + bend * Mathf.Sin(beat * 2.2f) * stroke, e * h - 0.25f * mid, z);
        }
        Vector3 Out(float u, float a)
        {
            Vector3 p = At(u, a), n = Vector3.Cross(At(u + 0.02f, a) - p, At(u, a + 0.05f) - p).normalized;
            return Vector3.Dot(n, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f)) < 0f ? -n : n;
        }

        protected override void Build()
        {
            Body.Radius = R * 0.84f;
            backlight = Around.Backlight(Hull, new Color(1f, 0.55f, 0.3f), 0.34f, R * 4.4f);
            fish = Smith.Node(Hull, "Beast");
            Material hide = Skins.Of(Surface.Hide, Hide, 3f, 0.08f), bone = Skins.Of(Surface.Rock, Bone, 3.6f, 0.07f), horn = Skins.Of(Surface.Rock, Bone * 0.6f, 2.6f, 0.06f), dark = Look.Lit(new Color(0.05f, 0.03f, 0.03f));
            back = new Weave(fish, "Back", hide);
            pale = new Weave(fish, "Belly", Skins.Of(Surface.Hide, Belly, 5.5f, 0.1f));
            fins = new Weave(fish, "Fin Skin", Skins.Of(Surface.Hide, Fin, 2f, 0.2f));
            rays = new Weave(fish, "Fin Rays", horn);
            var plate = new Mesh[4]; var spine = new Mesh[3]; var tips = new Mesh[3];
            for (int k = 0; k < 4; k++) plate[k] = Plate(k);
            for (int k = 0; k < 3; k++) { plate[3] = plate[3]; Spine(k, out spine[k], out tips[k]); }
            Material venom = Look.Glow(Venom, 1.1f);
            for (int i = 0; scutes.Count < Scutes && i < 400; i++)
            {
                // Rows of them, each set in the gaps of the row before.
                int row = i / 15; float u = 0.2f + row * 0.07f, a = (i % 15 + (row % 2) * 0.5f) * Tunnel.TwoPi / 15f - Mathf.PI * 0.5f, under = Mathf.Abs(Tunnel.Delta(a, -Mathf.PI * 0.5f));
                if (u > 0.9f) break;
                if (under < 0.95f || u < 0.27f && Mathf.Abs(Mathf.Cos(a)) > 0.8f || Mathf.Abs(Mathf.Sin(a)) < 0.17f && u > 0.33f && u < 0.45f) continue;
                int kind = i * 7 % 4;
                var s = new Scute { U = u, A = a, Size = Mathf.Lerp(0.62f, 1.06f, Mathf.Clamp01(Girth(u) / 4.1f)) * (0.92f + 0.16f * Forms.Hash(i, 2)), Lag = Forms.Hash(i, 3), T = Smith.Node(fish, "Scute") };
                MeshKit.Child(s.T, "Plate", plate[kind], i % 5 == 2 ? horn : bone, Vector3.zero, Vector3.zero);
                s.Spine = Smith.Node(s.T, "Spine Root", new Vector3(0f, 0f, 0.34f));
                MeshKit.Child(s.Spine, "Spine", spine[kind % 3], horn, Vector3.zero, Vector3.zero);
                MeshKit.Child(s.Spine, "Venom", tips[kind % 3], venom, Vector3.zero, Vector3.zero);
                scutes.Add(s);
            }
            Face(bone, horn, dark);
            heart = NewNode("Air Heart");
            // Seen through the skin of its belly: chambers, and the vessels between them.
            Sculpt cells = new Sculpt();
            // Wrapped round the belly it lies in.
            Vector3 Lie(float x, float y, float z) => new Vector3(x, y, z + 0.17f * (x * x + y * y));
            // Air sacs in pairs down the midline, like lit ribs under the skin.
            for (int i = 0; i < 6; i++) for (int e = -1; e <= 1; e += 2) { float y = (i - 2.5f) * 0.62f, long1 = 1.75f - 0.13f * (i - 2.5f) * (i - 2.5f); cells.Tube(new[] { Lie(e * 0.16f, y, 0f), Lie(e * 0.5f, y + 0.14f, -0.06f), Lie(e * long1 * 0.75f, y + 0.02f, -0.02f), Lie(e * long1, y - 0.3f, 0.02f) }, new[] { 0.06f, 0.17f, 0.12f, 0f }, 7); }
            for (int i = 0; i < 7; i++) cells.Lump(Lie(0f, (i - 3f) * 0.56f, 0.02f), new Vector3(0.1f, 0.2f, 0.12f), Quaternion.identity, 0.08f, 7, 5);
            Lamp(heart, cells.Done("air heart"), Vector3.zero);
            Core = new Part { Name = "Air Heart", T = heart, Hp = 100, Max = 100, Color = Heart0, Size = 2.4f };
            Guard(open = new Timed(3f), Core);
        }

        /// <summary>A shield of bone, six or seven sided, ridged up to the root of its spine. It lies in x and y, out along z.</summary>
        static Mesh Plate(int kind)
        {
            var s = new Sculpt();
            int n = 6 + kind % 2;
            Vector3[] Loop(float r, float z, float rough) { var p = new Vector3[n]; for (int i = 0; i < n; i++) { float a = i * Tunnel.TwoPi / n + kind * 0.3f, q = r * (1f + rough * (Forms.Hash(i, kind) - 0.5f)); p[i] = new Vector3(Mathf.Cos(a) * q * 0.96f, Mathf.Sin(a) * q * 1.16f, z); } return p; }
            Forms.Loft(s, new[] { Loop(1f, -0.25f, 0.2f), Loop(1.04f, 0.02f, 0.2f), Loop(0.86f, 0.17f, 0.2f), Loop(0.5f, 0.25f, 0.25f), Loop(0.4f, 0.42f, 0.1f), Loop(0.26f, 0.48f, 0f) });
            for (int i = 0; i < n; i++) { float a = i * Tunnel.TwoPi / n + kind * 0.3f; s.Tube(new[] { new Vector3(Mathf.Cos(a) * 0.88f, Mathf.Sin(a) * 1.02f, 0.12f), new Vector3(Mathf.Cos(a) * 0.6f, Mathf.Sin(a) * 0.68f, 0.25f), new Vector3(Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.34f, 0.42f) }, new[] { 0.03f, 0.07f, 0.09f }, 5); }
            for (int i = 0; i < 5; i++) { float a = i * 1.26f + kind; s.Lump(new Vector3(Mathf.Cos(a) * 0.72f, Mathf.Sin(a) * 0.82f, 0.21f), Vector3.one * (0.07f + 0.05f * Forms.Hash(i, kind + 9)), Quaternion.identity, 0.1f, 6, 4); }
            return s.Done("scute " + kind);
        }

        /// <summary>A grooved spine with a knuckle at its root, a slight curve to it, and barbs near the point.</summary>
        static void Spine(int kind, out Mesh shaft, out Mesh tip)
        {
            Sculpt s = new Sculpt(), t = new Sculpt();
            float len = 2.5f + 0.35f * kind;
            Vector3 On(float k) => new Vector3(0f, 0.24f * k * k, len * k);
            s.Lump(Vector3.zero, new Vector3(0.24f, 0.24f, 0.2f), Quaternion.identity, 0.08f, 8, 5);
            s.Tube(new[] { On(0f), On(0.1f), On(0.3f), On(0.55f), On(0.8f), On(1f) }, new[] { 0.15f, 0.2f, 0.165f, 0.115f, 0.07f, 0f }, 7);
            for (int i = 0; i < 3; i++) s.Tube(new[] { On(0.34f + 0.12f * i), On(0.34f + 0.12f * i) + new Vector3(i % 2 == 0 ? 0.22f : -0.22f, 0.05f, -0.16f) }, new[] { 0.06f, 0f }, 4);
            t.Tube(new[] { On(0.74f), On(0.86f), On(1.03f) }, new[] { 0.092f, 0.074f, 0f }, 6);
            shaft = s.Done("spine " + kind); tip = t.Done("venom " + kind);
        }

        void Face(Material bone, Material horn, Material dark)
        {
            face = Smith.Node(fish, "Face");
            for (int e = 0; e < 2; e++)
            {
                float side = e == 0 ? -1f : 1f;
                Transform socket = Smith.Node(face, "Socket", new Vector3(side * 2.0f, 1.12f, -4.2f));
                socket.localRotation = Quaternion.Euler(-14f, side * -40f, 0f);
                socket.localScale = Vector3.one * 0.88f;
                // Bone round the eye, built up in knuckles, deep enough to shade it.
                var s = new Sculpt();
                for (int i = 0; i < 11; i++) { float a = i * Tunnel.TwoPi / 11f, up = Mathf.Sin(a) > 0.2f ? 1.25f : 1f; s.Lump(new Vector3(Mathf.Cos(a) * 1.08f, Mathf.Sin(a) * 1.02f, -0.12f), new Vector3(0.38f * up, 0.34f * up, 0.5f), Forge.Turn(a * Mathf.Rad2Deg), 0.14f, 7, 5); }
                Forms.Put(socket, "Orbit", s, bone);
                Forms.Put(socket, "Hollow", new Sculpt().Lump(new Vector3(0f, 0f, 0.25f), new Vector3(1f, 0.96f, 0.4f), Quaternion.identity, 0f, 12, 5), dark);
                eye[e] = Smith.Node(socket, "Eye", new Vector3(0f, 0f, 0.12f));
                Forms.Put(eye[e], "Ball", new Sculpt().Lump(Vector3.zero, Vector3.one * 0.86f, Quaternion.Euler(90f, 0f, 0f), 0f, 16, 10), Look.Lit(new Color(0.5f, 0.36f, 0.08f), 0.3f));
                var iris = new Sculpt(); var pupil = new Sculpt();
                for (int i = 0; i < 20; i++) { float a = i * Tunnel.TwoPi / 20f; iris.Beam(new Vector3(Mathf.Cos(a) * 0.16f, Mathf.Sin(a) * 0.2f, -0.845f), new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, -0.7f), 0.12f); }
                pupil.Lump(new Vector3(0f, 0f, -0.8f), new Vector3(0.13f, 0.42f, 0.1f), Quaternion.identity, 0f, 10, 6);
                Forms.Put(eye[e], "Iris", iris, Look.Glow(Eye, 1.15f)); Forms.Put(eye[e], "Pupil", pupil, dark);
                // Lids: two shells on one hinge line through the eye.
                lid[e] = Smith.Node(socket, "Lid", new Vector3(0f, 0f, 0.12f));
                var l = new Sculpt();
                for (int i = 0; i < 6; i++) for (int k = 0; k < 4; k++)
                {
                    Vector3 L(float q, float v) { float x = (q - 0.5f) * 2.9f, y = v * 1.45f; return new Vector3(Mathf.Sin(x) * Mathf.Cos(y), Mathf.Sin(y), -Mathf.Cos(x) * Mathf.Cos(y)) * 0.93f; }
                    l.Sheet(L(i / 6f, k / 4f), L((i + 1) / 6f, k / 4f), L((i + 1) / 6f, (k + 1) / 4f), L(i / 6f, (k + 1) / 4f));
                }
                Forms.Put(lid[e], "Shell", l, Skins.Of(Surface.Hide, Hide * 0.8f, 1.2f, 0.06f));
                brow[e] = Smith.Node(socket, "Brow", new Vector3(0f, 0.85f, 0f));
                Forms.Put(brow[e], "Ridge", new Sculpt().Tube(new[] { new Vector3(-side * 1.35f, -0.25f, -0.5f), new Vector3(-side * 0.6f, 0.12f, -0.75f), new Vector3(side * 0.3f, 0.34f, -0.6f), new Vector3(side * 1.4f, 0.75f, 0.1f), new Vector3(side * 2.1f, 1.35f, 0.7f) }, new[] { 0.22f, 0.36f, 0.4f, 0.27f, 0f }, 7).Thorn(new Vector3(side * 0.3f, 0.5f, -0.5f), new Vector3(side * 0.3f, 1f, 0f), new Vector3(0f, 0f, 0.5f), 0.2f).Thorn(new Vector3(-side * 0.4f, 0.35f, -0.6f), new Vector3(0f, 0.8f, 0f), new Vector3(0f, 0f, 0.4f), 0.16f), bone);
            }
            // The beak: two plates of fused teeth on one hinge, worn at the edge, and the lips behind them.
            for (int j = 0; j < 2; j++)
            {
                float up = j == 0 ? 1f : -1f;
                Transform hinge = Smith.Node(face, j == 0 ? "Upper Jaw" : "Lower Jaw", new Vector3(0f, -0.5f, -3.6f));
                if (j == 0) upper = hinge; else lower = hinge;
                Sculpt teeth = new Sculpt(), lip = new Sculpt();
                // Fangs, long and short, raked back and crossing the row above; the mouth is drawn down at the corners.
                for (int i = 0; i < 17; i++)
                {
                    float a = ((i + (j == 0 ? 0f : 0.5f)) / 16f - 0.5f) * 2.5f, x = Mathf.Sin(a), front = Mathf.Cos(a), long1 = (i % 2 == 0 ? 1.15f : 0.62f) * (0.75f + 0.5f * Forms.Hash(i, j + 3)) * (0.6f + 0.4f * front);
                    var root = new Vector3(x * 1.62f, up * (0.5f + 0.18f * front) - 0.75f * x * x, -0.45f - front * 1.75f);
                    teeth.Thorn(root, new Vector3(-x * 0.12f, -up * long1, -0.3f * front), new Vector3(x * 0.1f, 0f, 0.42f), i % 2 == 0 ? 0.17f : 0.12f);
                    if (i % 2 == 0) lip.Lump(root + new Vector3(0f, up * 0.04f, 0f), new Vector3(0.24f, 0.2f, 0.24f), Quaternion.identity, 0.1f, 7, 5);
                }
                for (int i = 0; i < 8; i++) { float a = ((i + 0.5f) / 8f - 0.5f) * 2.7f; lip.Lump(new Vector3(Mathf.Sin(a) * 1.75f, up * (0.62f + 0.2f * Mathf.Cos(a)) - 0.75f * Mathf.Sin(a) * Mathf.Sin(a), -0.35f - Mathf.Cos(a) * 1.6f), new Vector3(0.42f, 0.3f, 0.4f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), 0.1f, 8, 5); }
                lip.Tube(new[] { new Vector3(-2f, up * 0.3f - 1.25f, 0.2f), new Vector3(-1.25f, up * 0.75f - 0.5f, -0.75f), new Vector3(0f, up * 0.95f, -1.4f), new Vector3(1.25f, up * 0.75f - 0.5f, -0.75f), new Vector3(2f, up * 0.3f - 1.25f, 0.2f) }, new[] { 0.3f, 0.5f, 0.6f, 0.5f, 0.3f }, 8);
                Forms.Put(hinge, "Beak", teeth, Skins.Of(Surface.Ice, new Color(0.5f, 0.42f, 0.27f), 2f, 0.1f)); Forms.Put(hinge, "Lip", lip, Skins.Of(Surface.Hide, Hide * 0.6f, 1.4f, 0.07f));
            }
            Forms.Put(face, "Throat", new Sculpt().Lump(new Vector3(0f, -0.5f, -3.9f), new Vector3(1.35f, 0.75f, 0.7f), Quaternion.identity, 0f, 12, 6), Look.Lit(new Color(0.16f, 0.02f, 0.03f), 0.2f));
            for (int i = 0; i < 6; i++)
            {
                // Three gill plates a side, each hinged along its front edge and lying over the next.
                float side = i % 2 == 0 ? -1f : 1f; int k = i / 2;
                gill[i] = Smith.Node(fish, "Gill Plate");
                var g = new Sculpt(); var h = new List<Vector3[]>();
                for (int r = 0; r <= 4; r++) { float y = (r / 4f - 0.5f) * (3f - 0.5f * k), w = 1.05f * Mathf.Sqrt(Mathf.Max(0.08f, 1f - Mathf.Pow(Mathf.Abs(r / 2f - 1f), 2.4f))); h.Add(new[] { new Vector3(0f, y, 0f), new Vector3(side * 0.2f, y, w * 0.5f), new Vector3(side * 0.08f, y, w), new Vector3(-side * 0.12f, y, w * 0.5f) }); }
                Forms.Loft(g, h);
                Forms.Put(gill[i], "Plate", g, k == 1 ? horn : bone);
            }
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            // One turn on the reef: it noses round to look at you and flings loose spines.
            wantYaw = Random.value < 0.5f ? 34f : -34f; wantErect = 0.45f; wantJaw = 0.3f;
            yield return Wait(0.7f);
            wantJaw = 1f;
            yield return AimedBurst(() => upper.position, Halved ? 6 : 4, 0.17f, 15f);
            wantYaw = 0f; wantJaw = 0.1f;
            yield return Wait(0.5f);
            // It gulps first: in, small and tight. Then out.
            wantSwell = -0.35f; wantErect = 0f; wantPitch = -16f; wantJaw = 1f;
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.35f);
            yield return Wait(0.6f);
            wantJaw = 0f; wantSwell = 1f; wantErect = 1f; wantPitch = 74f;
            float dir = Random.value < 0.5f ? 1f : -1f;
            ring = SpineRing.Create(G.HazardRoot, Z, G.Player.Angle, dir, Halved ? 6 : 4, Halved ? 0.92f : 1.15f, Halved);
            G.AddHazard(ring);
            yield return Wait(1.05f);
            open.Show(ring.Length - 0.6f);
            yield return Until(ring);
            // The breath goes out of it all at once.
            wantSwell = 0f; wantErect = 0.15f; wantPitch = 0f; stroke = 2.4f;
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.45f);
            for (int i = 0; i < 6; i++) Effects.I.Sparkle(upper.position + Random.insideUnitSphere, Brine.Foam, 5, 1.6f);
            yield return Wait(0.8f);
            stroke = 1f;
            for (int i = 0; i < (Halved ? 2 : 1); i++)
            {
                wantRoll = 24f * dir; wantErect = 0.8f; wantJaw = 0.7f; stroke = 3f;
                yield return Charge(G.Player.Angle, 0.95f, 1.15f, 0.95f);
                wantRoll = 0f; wantErect = 0.15f; wantJaw = 0.1f; stroke = 1f;
            }
            yield return Wait(0.2f);
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.4f, 0.6f);

        protected override void OnHalved()
        {
            // One flank loses its armour: the plates go, and what is under them shows.
            int lost = 0;
            foreach (Scute s in scutes)
            {
                if (Mathf.Cos(s.A) < 0.2f || Forms.Hash(lost * 3 + (int)(s.U * 40f), 7) < 0.35f || s.U > 0.7f) { lost++; continue; }
                Breakup.I.Wreck(s.T, s.T.position, new Vector3(4f, 1f, -4f), 1.6f, 1.6f, 0f, 3, 0f);
                s.T.gameObject.SetActive(false); s.Bare = true; lost++;
            }
            flinch = 1f; yaw.V += 260f; roll.V -= 200f;
            Vfx.I.Fireball(CentrePos + new Vector3(4f, 1f, -3f), 1.6f, Heart0);
            Effects.I.Sparkle(CentrePos + new Vector3(4f, 1f, -3f), Venom, 18, 1.8f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.6f);
        }

        protected override void Pose(float dt)
        {
            if (Core.Hp < hp) flinch = 1f;
            hp = Core.Hp;
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 5f);
            beat += dt * (1f + 0.6f * (stroke - 1f));
            float t = beat;
            Around.Fade(backlight, CurrentZ - Z);
            bool calm = State == St.Intro;
            if (calm) { wantErect = 0.7f; wantJaw = 0.6f; }
            swell.Tick(wantSwell - 0.06f * flinch, 34f, 6.2f, dt);
            pitch.Tick(wantPitch + 5f * Mathf.Sin(t * 0.8f), 22f, 6.5f, dt);
            yaw.Tick(wantYaw + 13f * Mathf.Sin(t * 0.57f) * (wantPitch > 40f ? 0.3f : 1f), 16f, 5f, dt);
            roll.Tick(wantRoll + 6f * Mathf.Sin(t * 0.43f) - yaw.V * 0.06f, 18f, 5f, dt);
            jaw.Tick(wantJaw + 0.1f * Mathf.Sin(t * 2.4f), 70f, 9f, dt);
            erect = Mathf.MoveTowards(erect, wantErect, dt * 2.4f);
            fish.localPosition = new Vector3(0.35f * Mathf.Sin(t * 0.7f), 0.3f * Mathf.Sin(t * 1.1f), 0f) + Random.insideUnitSphere * (0.05f * flinch);
            fish.localRotation = Quaternion.Euler(pitch.X, yaw.X, roll.X);
            fish.localScale = Vector3.one * 1.12f;
            Skin();
            foreach (Scute s in scutes)
            {
                if (s.Bare) continue;
                Vector3 p = At(s.U, s.A), n = Out(s.U, s.A), aft = (At(s.U + 0.04f, s.A) - p).normalized;
                s.T.localPosition = p - n * 0.06f;
                s.T.localRotation = Quaternion.LookRotation(n, -aft);
                s.T.localScale = Vector3.one * (s.Size * (1f + 0.16f * Mathf.Max(0f, swell.X)));
                // Up they come in a wave from the head back; laid down they point at the tail.
                float up = s.Up.Tick(Mathf.Clamp01(erect * 1.5f - 0.5f * s.U - 0.2f * s.Lag + 0.12f * flinch * Mathf.Sin(t * 60f + s.Lag * 9f)), 90f, 11f, dt);
                s.Spine.localRotation = Quaternion.Euler(Mathf.LerpUnclamped(74f, 4f, up) + 2f * Mathf.Sin(t * 1.9f + s.Lag * 7f), 0f, 0f);
            }
            // Face: it watches you, whichever way the rest of it is turned.
            face.localScale = Vector3.one * (1f - 0.04f * swell.X);
            face.localPosition = new Vector3(0f, 0f, 0.6f * Mathf.Max(0f, swell.X));
            blinkIn -= dt;
            if (blinkIn < 0f) { blinkIn = 2.2f + 2f * Random.value; blink = 1f; }
            blink = Mathf.MoveTowards(blink, 0f, dt * 5f);
            float shut = Mathf.Max(Mathf.Sin(Mathf.PI * Mathf.Clamp01(blink)), 0.8f * flinch, State == St.Dying ? gone : 0f);
            for (int e = 0; e < 2; e++)
            {
                Vector3 look = eye[e].parent.InverseTransformPoint(G.Player.Position) - eye[e].localPosition;
                look = Vector3.RotateTowards(Vector3.back, look.normalized, 0.62f, 0f);
                eye[e].localRotation = Quaternion.Slerp(eye[e].localRotation, Quaternion.FromToRotation(Vector3.back, look), 1f - Mathf.Exp(-9f * dt));
                lid[e].localRotation = Quaternion.Euler(Mathf.Lerp(16f, -46f, shut), 0f, (e == 0 ? -1f : 1f) * 17f);
                brow[e].localRotation = Forge.Turn((e == 0 ? 1f : -1f) * (-6f - 13f * jaw.X + 4f * Mathf.Sin(t * 0.9f)));
            }
            upper.localRotation = Quaternion.Euler(11f * jaw.X, 0f, 0f);
            lower.localRotation = Quaternion.Euler(-27f * jaw.X, 0f, 0f);
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, u = 0.235f + 0.045f * (i / 2), a = side > 0f ? -0.12f : Mathf.PI + 0.12f, flap = 9f + 11f * Mathf.Max(0f, Mathf.Sin(t * 2.6f - (i / 2) * 0.55f)) + 22f * Mathf.Max(0f, -swell.V * 0.2f);
                Vector3 p = At(u, a), n = Out(u, a), aft = (At(u + 0.05f, a) - p).normalized;
                gill[i].localPosition = p + n * 0.1f;
                gill[i].localRotation = Quaternion.LookRotation(aft, Vector3.up) * Quaternion.Euler(0f, side * flap, 0f);
            }
            Vector3 belly = At(0.42f, -Mathf.PI * 0.5f), under = Out(0.42f, -Mathf.PI * 0.5f);
            heart.position = fish.TransformPoint(belly + under * 0.12f);
            heart.rotation = fish.rotation * Quaternion.LookRotation(-under, Vector3.back);
            float thump = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(FightTime * 7f)), 6f);
            heart.localScale = Vector3.one * (0.72f + 0.3f * Mathf.Max(0f, swell.X) + 0.06f * thump);
            Paddle(t);
            if (State != St.Dying) CoreOpen = open.Open(Core);
        }

        void Skin()
        {
            back.Clear(); pale.Clear();
            for (int j = 0; j < Rings; j++)
                for (int i = 0; i < Sides; i++)
                {
                    float u = j / (float)Rings, v = (j + 1f) / Rings, a = i * Tunnel.TwoPi / Sides, b = (i + 1f) * Tunnel.TwoPi / Sides;
                    bool under = Mathf.Abs(Tunnel.Delta((a + b) * 0.5f, -Mathf.PI * 0.5f)) < 0.92f && j > 1 && j < Rings - 3;
                    (under ? pale : back).From((At(u, 0f) + At(v, Mathf.PI)) * 0.5f, At(u, b), At(v, b), At(v, a), At(u, a));
                }
            back.Done(); pale.Done();
        }

        /// <summary>Fins: rays on their own joints with skin slung between them, each ray a little behind the one before.</summary>
        void Paddle(float t)
        {
            fins.Clear(); rays.Clear();
            var line = new Vector3[5]; var last = new Vector3[5]; var r = new float[5];
            void Fan(Vector3 root, Vector3 along, Vector3 first, Vector3 end, float len, float wave, float rate, float phase, Vector3 beatWay, int n)
            {
                for (int i = 0; i < n; i++)
                {
                    float k = i / (n - 1f);
                    Vector3 at = root + along * (k - 0.5f), d = Vector3.Slerp(first, end, k).normalized;
                    float l = len * (0.72f + 0.28f * Mathf.Sin(Mathf.PI * (0.2f + 0.75f * k)));
                    for (int j = 0; j < 5; j++) { float q = j / 4f; line[j] = at + d * (l * q) + beatWay * (wave * q * q * Mathf.Sin(t * rate + phase - k * 1.5f - q * 1.2f)); r[j] = Mathf.Lerp(0.13f, 0.02f, q); }
                    Sinew.Limb(rays, line, r, 5);
                    if (i > 0) for (int j = 0; j < 4; j++)
                    {
                        // The edge is notched between the rays.
                        Vector3 mid0 = (last[j] + line[j]) * 0.5f, mid1 = (last[j + 1] + line[j + 1]) * 0.5f - d * (j == 3 ? l * 0.1f : 0f);
                        fins.Both(last[j], last[j + 1], mid1, mid0); fins.Both(mid0, mid1, line[j + 1], line[j]);
                    }
                    line.CopyTo(last, 0);
                }
            }
            for (int e = -1; e <= 1; e += 2)
            {
                float a = e > 0 ? -0.1f : Mathf.PI + 0.1f;
                Vector3 root = At(0.4f, a);
                Fan(root, new Vector3(0f, -1.6f, 0.5f), new Vector3(e, 0.75f, 0.25f), new Vector3(e * 0.8f, -0.9f, 0.7f), 3.9f, 1.25f, 3.6f, e * 0.6f, new Vector3(0f, 0.25f, -1f), Rays);
            }
            Vector3 top = At(0.74f, Mathf.PI * 0.5f), low = At(0.76f, -Mathf.PI * 0.5f), end1 = (At(1f, 0f) + At(1f, Mathf.PI)) * 0.5f;
            Fan(top, new Vector3(0f, 0f, 1.8f), new Vector3(0f, 1f, 0.1f), new Vector3(0f, 0.6f, 1f), 2.9f, 0.5f, 3f, 1f, Vector3.right, 8);
            Fan(low, new Vector3(0f, 0f, 1.5f), new Vector3(0f, -1f, 0.1f), new Vector3(0f, -0.5f, 1f), 2.3f, 0.5f, 3f, 2f, Vector3.right, 7);
            Fan(end1, new Vector3(0f, -1.1f, 0f), new Vector3(0f, 1f, 0.8f), new Vector3(0f, -1f, 0.8f), 4.2f, 0.9f * stroke, 2.2f, -1.2f, Vector3.right, 11);
            fins.Done(); rays.Done();
        }

        protected override IEnumerator Die()
        {
            // It swells once more, past what it can hold, and the air goes out through the side of it.
            wantSwell = 1.5f; wantErect = 1f; wantPitch = 40f; wantJaw = 1f;
            for (float s = 0f; s < 1.15f; s += Time.deltaTime) { flinch = Mathf.Max(flinch, s); Juice.I.Shake(0.05f + 0.12f * s); yield return null; }
            Vector3 hole = CentrePos + new Vector3(3f, -1.5f, -3f);
            Vfx.I.Fireball(hole, 2.6f, Heart0);
            Effects.I.Burst(hole, Brine.Foam, 4f, 30, false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.8f); Juice.I.HitStop(0.08f);
            wantSwell = -0.45f; wantErect = 0f; stroke = 0.2f;
            // Backward through the reef, turning over, shedding spines and breaking what it hits.
            Vector3 at = fish.localPosition;
            float next = 0f; int shed = 0;
            for (float s = 0f; s < 2.7f; s += Time.deltaTime)
            {
                float k = s / 2.7f;
                gone = Mathf.Clamp01(s * 1.2f);
                Vector3 way = new Vector3(-3.6f * Mathf.Sin(k * 7f) * (1f - 0.4f * k), 1.8f * Mathf.Sin(k * 9f), 40f * k * k + 6f * k);
                transform.position = CentrePos + way;
                wantPitch = 40f + 420f * k; wantRoll = 260f * k;
                Effects.I.Sparkle(fish.TransformPoint(new Vector3(3f, -2f, -1f)), Brine.Foam, 2, 1.8f);
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = 0.16f;
                    for (int i = 0; i < 5 && shed < scutes.Count; i++, shed++)
                    {
                        Scute c = scutes[(shed * 29) % scutes.Count];
                        if (c.Bare) continue;
                        Breakup.I.Wreck(c.T, c.T.position, new Vector3(0f, 0f, -9f), 1.7f, 1.7f, 0f, 3, 0f);
                        c.T.gameObject.SetActive(false); c.Bare = true;
                    }
                    if (shed % 3 == 0)
                    {
                        Effects.I.Debris(transform.position + new Vector3(way.x > 0f ? 5f : -5f, 0f, 2f), new Color(0.9f, 0.4f, 0.4f), 9, 2f);
                        AudioHub.I.Play(Sfx.Boom, 0.6f, 0.55f); Juice.I.Shake(0.35f);
                    }
                }
                yield return null;
            }
            Vfx.I.Fireball(transform.position, 4f, Heart0);
            Effects.I.Debris(transform.position, Bone * 1.6f, 26, 2.4f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.5f);
            Juice.I.Shake(0.7f);
            HideAll();
            transform.position = CentrePos;
        }
    }

    /// <summary>
    /// Spineback's spines at full stretch: two dozen of them from its hide out past the ring, all the way round, but for one slice where
    /// they are drawn in. That slice moves a step at a time; the next one draws in before the last goes out again. At the end they go in
    /// for good, slice after slice.
    /// </summary>
    public sealed class SpineRing : Standing
    {
        const int Count = 24;
        const float Step = Tunnel.TwoPi / Count, Clear = 0.56f, Turn = 1.02f, Overlap = 0.5f;
        readonly Transform[] spine = new Transform[Count], tip = new Transform[Count];
        readonly Spring[] len = new Spring[Count];
        float first, dir, every, from;
        int steps, heard = -1;
        bool back;

        public float Length => WarnTime + Hold;

        public static SpineRing Create(Transform parent, float fromZ, float you, float dir, int steps, float every, bool back)
        {
            var s = New<SpineRing>(parent, "Spine Ring", 1.3f, steps * every + 1.7f, true);
            s.first = you; s.dir = dir; s.steps = steps; s.every = every; s.from = fromZ; s.back = back;
            Material horn = Skins.Of(Surface.Rock, new Color(0.33f, 0.25f, 0.18f), 3f, 0.08f);
            for (int i = 0; i < Count; i++)
            {
                Transform t = s.spine[i] = Smith.Node(s.transform, "Long Spine");
                int kind = i % 3;
                Sculpt shaft = new Sculpt(), hot = new Sculpt();
                // Along x (out) and z (toward you); drawn to its full reach and scaled down to nothing in the body.
                Vector3 root = new Vector3(3.6f, 0f, -1.5f), end = new Vector3(9.9f, 0f, -fromZ - 1.4f), bow = new Vector3(0.9f, 0f, 1.6f);
                Vector3 On(float k) => Vector3.Lerp(root, end, k) + bow * (4f * k * (1f - k));
                shaft.Tube(new[] { On(0f), On(0.06f), On(0.12f), On(0.3f), On(0.5f), On(0.7f), On(0.85f), On(1f) }, new[] { 0.3f, 0.46f, 0.33f, 0.31f, 0.26f, 0.21f, 0.15f, 0.04f }, 8);
                for (int k = 0; k < 7; k++) { float q = 0.36f + 0.075f * k, e = k % 2 == 0 ? 1f : -1f; shaft.Tube(new[] { On(q), On(q - 0.02f) + new Vector3(0.1f, e * 0.42f, 0.55f) }, new[] { 0.12f, 0f }, 5); }
                for (int k = 0; k < 5; k++) shaft.Hoop(On(0.16f + 0.05f * k), Vector3.up, Vector3.Cross(Vector3.up, end - root).normalized, 0.33f, 0.05f, 9, 4);
                hot.Tube(new[] { On(0.88f), On(0.95f), On(1.03f) }, new[] { 0.15f, 0.12f, 0f }, 7);
                Forms.Put(t, "Shaft", shaft, horn);
                s.tip[i] = Forms.Put(t, "Venom", hot, Look.Glow(new Color(0.62f, 0.72f, 0.1f), 1f));
            }
            s.Draw(0f);
            return s;
        }

        float Slice(int n) { n = Mathf.Clamp(n, 0, steps); if (back && n > steps / 2) n = steps - n + 0; return first + dir * Turn * n; }

        /// <summary>Is it safe there at this moment of its life?</summary>
        bool Down(float angle, float at, float w)
        {
            float t = at - WarnTime, room = Clear - w;
            if (t < 0f) return Mathf.Abs(Tunnel.Delta(Slice(0), angle)) < room;
            float end = steps * every;
            if (t > end)
            {
                // Drawn in slice by slice, spreading from the last one.
                return Mathf.Abs(Tunnel.Delta(Slice(steps), angle)) < room + (t - end) * 2.6f;
            }
            int n = (int)(t / every);
            float into = t - n * every;
            if (Mathf.Abs(Tunnel.Delta(Slice(n), angle)) < room) return true;
            // While both are down so is all between them: there is never a sliver standing in the way across.
            float mid = Slice(n) + 0.5f * Tunnel.Delta(Slice(n), Slice(n + 1));
            return into > every - Overlap && Mathf.Abs(Tunnel.Delta(mid, angle)) < room + 0.5f * Mathf.Abs(Tunnel.Delta(Slice(n), Slice(n + 1)));
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float d = p.magnitude;
            return d > 0.62f && !Down(Mathf.Atan2(p.y, p.x), at, hull / Mathf.Max(0.3f, d));
        }

        public override bool Threatens(float angle, float within) => Age > WarnTime - 0.55f && base.Threatens(angle, Mathf.Min(within, 0.45f));

        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - 0.9f || Age > LiveTo - 1f) return float.NaN;
            float t = Mathf.Max(0f, Age - WarnTime); int n = (int)(t / every);
            return Tunnel.Wrap(t - n * every > every - Overlap + 0.05f ? Slice(n + 1) : Slice(n));
        }

        protected override void Draw(float dt)
        {
            for (int i = 0; i < Count; i++)
            {
                float a = (i + 0.5f) * Step + first;
                // Judged a moment ahead, so that a spine is seen coming out before it can kill.
                bool down = Down(a, Mathf.Max(Age, 0f) + 0.1f, 0f) || Age > LiveTo;
                float to = down ? 0.3f : Age < WarnTime - 0.42f ? 0.5f + 0.1f * Warned01 : 1f;
                if (Age < 0.12f) len[i].X = 0.05f;
                len[i].Tick(to, down ? 60f : 210f, down ? 13f : 19f, dt);
                float k = Mathf.Clamp(len[i].X, 0.02f, 1.04f) * (1f - Left01);
                spine[i].localPosition = new Vector3(0f, 0f, from);
                spine[i].localRotation = Forge.Turn(a * Mathf.Rad2Deg + 1.2f * Mathf.Sin(Age * 3f + i));
                spine[i].localScale = new Vector3(Mathf.Lerp(0.62f, 1f, k), 1f, k) * (k < 0.05f ? 0f : 1f);
            }
            int now = Age < WarnTime ? -1 : (int)((Age - WarnTime) / every);
            if (now == heard || now > steps) return;
            heard = now;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.55f + 0.05f * now);
            Juice.I.Shake(0.14f);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.7f); Juice.I.Shake(0.3f); }
        protected override void OnDestroy() => Brine.Release(gameObject);
    }

    // ================================================================ 24

    /// <summary>
    /// THE MANTLE. A cephalopod that fills the well: a long sac that breathes, fins that never stop rippling, lidded eyes that follow
    /// you, eight arms with skin slung between them. Every arm is one long chain that moves from the root and is followed late by its tip.
    /// It takes the colour of the water until it wants to be seen. Then the arms come past you on every side, the web shuts, and there
    /// is one slit of light left. Hurt enough, it turns itself inside out: Mantle.Second.cs (RSG-T313).
    /// </summary>
    public sealed partial class Mantle : KitBoss
    {
        const int Arms = 8, Joints = 17, Rings = 16, Sides = 20;
        const float Water = 0.62f;
        static readonly Color Skin0 = new Color(0.42f, 0.17f, 0.15f), Hidden = new Color(0.07f, 0.16f, 0.12f), Under0 = new Color(0.66f, 0.55f, 0.46f), Blue = new Color(0.2f, 0.6f, 1f), Gill = new Color(1f, 0.42f, 0.16f);
        readonly Vector3[,] arm = new Vector3[Arms, Joints];
        readonly float[] thick = new float[Joints];
        readonly Vector3[] line = new Vector3[Joints];
        readonly List<Renderer> lids = new List<Renderer>();
        readonly Transform[] eye = new Transform[2], lidUp = new Transform[2], lidLow = new Transform[2], beak = new Transform[2];
        readonly float[] rise = new float[Arms];
        Weave sac, belly, fins, limbs, suckers, web, lights;
        Transform body, backlight, heart, siphon, mouth;
        Spring wrap, breath, lean, sway, turn;
        Clear open;
        Shroud shroud;
        Lash lash;
        float wantWrap, wantLean, seen, wantSeen = 1f, flinch, blink, blinkIn = 2f, clock, slit, spin = 1f, jet, death = -1f;
        int hp;
        bool set;

        sealed class Clear : Lock
        {
            public Shroud Of;
            bool On => Of != null && !Of.Dead && Of.Shut;
            public override bool Open(Part p) => On;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => On ? Of.Slit : float.NaN;
        }

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.32f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.84f;
            backlight = Around.Backlight(Hull, new Color(0.3f, 0.8f, 0.45f), 0.4f, R * 4.6f);
            body = Smith.Node(Hull, "Body");
            sac = new Weave(body, "Sac", Skins.Of(Surface.Hide, Skin0, 3.2f, 0.1f));
            belly = new Weave(Hull, "Underside", Skins.Of(Surface.Hide, Under0, 2.6f, 0.12f));
            fins = new Weave(body, "Fins", Skins.Of(Surface.Hide, Skin0 * 0.9f, 2.4f, 0.14f));
            limbs = new Weave(Hull, "Arms", Skins.Of(Surface.Hide, Skin0, 2.2f, 0.1f));
            suckers = new Weave(Hull, "Suckers", Look.Lit(new Color(0.74f, 0.6f, 0.52f), 0.12f));
            web = new Weave(Hull, "Web", Skins.Of(Surface.Hide, Skin0 * 0.72f, 6f, 0.16f));
            lights = new Weave(Hull, "Light Organs", Look.Glow(Blue, 1.7f));
            Material dark = Look.Lit(new Color(0.03f, 0.03f, 0.035f)), lidSkin = Skins.Of(Surface.Hide, Skin0 * 0.85f, 1.3f, 0.08f);
            for (int e = 0; e < 2; e++)
            {
                float side = e == 0 ? -1f : 1f;
                Transform socket = Smith.Node(body, "Socket", new Vector3(side * 2.05f, 1.55f, -1.5f));
                socket.localRotation = Quaternion.Euler(-6f, side * -34f, side * -14f);
                Forms.Put(socket, "Orbit", new Sculpt().Hoop(new Vector3(0f, 0f, -0.05f), Vector3.right * 1.12f, Vector3.up, 0.98f, 0.33f, 18, 7).Lump(new Vector3(0f, 0f, 0.55f), new Vector3(1.35f, 1.2f, 0.9f), Quaternion.identity, 0.06f, 12, 7), lidSkin);
                lids.Add(socket.GetComponentInChildren<Renderer>());
                eye[e] = Smith.Node(socket, "Eye");
                Forms.Put(eye[e], "Ball", new Sculpt().Lump(Vector3.zero, new Vector3(0.92f, 0.86f, 0.86f), Quaternion.Euler(90f, 0f, 0f), 0f, 18, 11), Look.Lit(new Color(0.62f, 0.5f, 0.2f), 0.4f));
                // A cephalopod's pupil: a wide dark bar, turned down at both ends.
                Forms.Put(eye[e], "Pupil", new Sculpt().Tube(new[] { new Vector3(-0.56f, -0.2f, -0.68f), new Vector3(-0.34f, 0.02f, -0.79f), new Vector3(0f, 0.09f, -0.84f), new Vector3(0.34f, 0.02f, -0.79f), new Vector3(0.56f, -0.2f, -0.68f) }, new[] { 0.06f, 0.15f, 0.17f, 0.15f, 0.06f }, 8), dark);
                for (int l = 0; l < 2; l++)
                {
                    Transform lid = Smith.Node(socket, l == 0 ? "Upper Lid" : "Lower Lid");
                    if (l == 0) lidUp[e] = lid; else lidLow[e] = lid;
                    float up = l == 0 ? 1f : -1f; var s = new Sculpt();
                    for (int i = 0; i < 8; i++) for (int k = 0; k < 4; k++)
                    {
                        Vector3 L(float q, float v) { float x = (q - 0.5f) * 3f, y = v * 1.5f; return new Vector3(Mathf.Sin(x) * Mathf.Cos(y) * 1.03f, up * Mathf.Sin(y), -Mathf.Cos(x) * Mathf.Cos(y)) * 0.97f; }
                        s.Sheet(L(i / 8f, k / 4f), L((i + 1) / 8f, k / 4f), L((i + 1) / 8f, (k + 1) / 4f), L(i / 8f, (k + 1) / 4f));
                    }
                    lids.Add(Forms.Put(lid, "Skin", s, lidSkin).GetComponent<Renderer>());
                }
            }
            siphon = Smith.Node(body, "Siphon", new Vector3(1.5f, -0.4f, -0.6f));
            Forms.Put(siphon, "Funnel", new Sculpt().Tube(new[] { new Vector3(-0.4f, 0.2f, 0.9f), new Vector3(0f, 0f, 0.2f), new Vector3(0.35f, -0.1f, -0.6f), new Vector3(0.6f, -0.12f, -1.3f), new Vector3(0.66f, -0.12f, -1.45f) }, new[] { 0.75f, 0.66f, 0.5f, 0.52f, 0.36f }, 12), lidSkin);
            mouth = NewNode("Mouth");
            Forms.Put(mouth, "Lips", new Sculpt().Hoop(Vector3.zero, Vector3.right, Vector3.up, 0.72f, 0.26f, 18, 7).Hoop(new Vector3(0f, 0f, 0.2f), Vector3.right, Vector3.up, 1.02f, 0.3f, 20, 7), Skins.Of(Surface.Hide, Under0 * 0.7f, 1f, 0.08f));
            for (int k = 0; k < 2; k++)
            {
                float up = k == 0 ? 1f : -1f;
                beak[k] = Smith.Node(mouth, "Beak", new Vector3(0f, 0f, 0.35f));
                var s = new Sculpt();
                Vector3[] Cut(float z, float w, float h, float y) => new[] { new Vector3(-w, up * y, z), new Vector3(-w * 0.6f, up * (y + h), z), new Vector3(w * 0.6f, up * (y + h), z), new Vector3(w, up * y, z) };
                Forms.Loft(s, new[] { Cut(0f, 0.55f, 0.45f, 0f), Cut(-0.45f, 0.48f, 0.4f, 0.02f), Cut(-0.85f, 0.28f, 0.26f, k == 0 ? -0.02f : 0.04f), Cut(-1.1f, 0.05f, 0.06f, k == 0 ? -0.22f : 0.02f) });
                Forms.Put(beak[k], "Horn", s, dark);
            }
            // Gill lines, one down each valley between the arms: dark until the web is shut and it has nothing over them.
            heart = NewNode("Gills");
            var g = new Sculpt();
            for (int i = 0; i < Arms; i++) { float a = i * Tunnel.TwoPi / Arms; for (int k = -1; k <= 1; k++) { float b = a + k * 0.13f; g.Tube(new[] { Brine.At(b, 1.45f, 0f), Brine.At(b + 0.03f * k, 1.95f, -0.12f), Brine.At(b + 0.05f * k, 2.55f + (k == 0 ? 0.35f : 0f), 0.1f) }, new[] { 0.05f, 0.13f, 0f }, 6); } }
            Lamp(heart, g.Done("gill lines"), Vector3.zero);
            Core = new Part { Name = "Gills", T = heart, Hp = 100, Max = 100, Color = Gill, Size = 2.4f };
            Guard(open = new Clear(), Core);
            for (int j = 0; j < Joints; j++) thick[j] = 0.92f * Mathf.Pow(1f - j / (Joints - 1f), 0.8f) + (j == Joints - 1 ? 0f : 0.05f);
            wrap.X = 0f; seen = 1f;
            BuildFunnel();
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            // It goes: only the lights on it are left, and then the arms.
            wantSeen = 0.12f; wantLean = -8f; spin = -spin;
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 0.3f);
            yield return Wait(0.8f);
            for (int i = 0; i < (Halved ? 3 : 2); i++)
            {
                lash = Lash.Create(G.HazardRoot, G.Player.Angle, Halved ? 4 : 3, (i % 2 == 0 ? spin : -spin) * (Halved ? 0.75f : 0.5f), Halved ? 1f : 1.15f, Halved ? 1.5f : 1.3f);
                G.AddHazard(lash);
                yield return Until(lash);
                yield return Wait(0.15f);
            }
            yield return RingVolley(Halved ? 24 : 18, 60f, 13f);
            // It draws all its arms in; and then it is all round you.
            wantSeen = 1f; wantLean = 14f; wantWrap = -0.35f;
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.28f);
            yield return Wait(0.75f);
            wantLean = -52f; wantWrap = 1f; jet = 1f;
            shroud = Shroud.Create(G.HazardRoot, G.Player.Angle + spin * 0.45f, spin, Halved ? 1.75f : 1.45f, Halved ? 0.82f : 0.62f, Halved ? 8f : 7f, Halved ? 0.42f : 0.47f);
            G.AddHazard(shroud);
            open.Of = shroud;
            yield return Wait(2.6f);
            // Light out of the gills, down the slit: never quite where you are.
            while (shroud != null && !shroud.Dead && shroud.Left > 1.2f)
            {
                G.Shots.FireEnemy(CentrePos + Vector3.back * 2f, shroud.Slit + Random.Range(-0.3f, 0.3f), 11.5f, 1.1f);
                yield return Wait(Halved ? 0.7f : 1f);
            }
            yield return Until(shroud);
            wantWrap = 0f; wantLean = 0f; jet = 1f;
            yield return Wait(0.9f);
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.4f, 0.5f);

        protected override void OnHalved()
        {
            // It blanches from end to end, and loses the ends of two arms.
            flinch = 1f; seen = 0f; sway.V += 200f; breath.V += 6f;
            for (int k = 2; k < Arms; k += 4)
            {
                Vector3 at = Hull.TransformPoint(arm[k, 11]);
                Effects.I.Sparkle(at, Blue, 14, 1.7f); Effects.I.Debris(at, Skin0 * 1.6f, 9, 1.5f);
                rise[k] = -1f;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.1f);
            Juice.I.Shake(0.5f);
        }

        protected override void Pose(float dt)
        {
            if (Core.Hp < hp) flinch = 1f;
            hp = Core.Hp;
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 4f);
            jet = Mathf.MoveTowards(jet, 0f, dt * 0.9f);
            clock += dt * (death >= 0f ? Mathf.Lerp(1f, 0.25f, death) : 1f);
            float t = clock;
            Around.Fade(backlight, CurrentZ - Z);
            if (Form == 2) { PoseFunnel(dt, t); return; }
            bool over = shroud == null || shroud.Dead;
            if (over && wantWrap > 0.5f) wantWrap = 0f;
            // Shut exactly when it starts to kill, and away as it lets go.
            if (!over) { wrap.X = shroud.Closed; wrap.V = 0f; } else wrap.Tick(wantWrap, 30f, 8f, dt);
            breath.Tick(0.5f + 0.5f * Mathf.Sin(t * 1.5f) - 1.4f * jet, 40f, 5f, dt);
            lean.Tick(wantLean + 4f * Mathf.Sin(t * 0.7f), 18f, 6f, dt);
            sway.Tick(9f * Mathf.Sin(t * 0.5f), 14f, 4f, dt);
            turn.Tick(5f * Mathf.Sin(t * 0.63f + 1f), 14f, 4f, dt);
            float w = Mathf.Clamp01(wrap.X);
            body.localScale = Vector3.one * 1.12f;
            body.localPosition = new Vector3(0.5f * Mathf.Sin(t * 0.6f), 0.35f * Mathf.Sin(t * 0.9f) + 0.1f, 0.9f + 1.5f * w) + Random.insideUnitSphere * (0.06f * flinch);
            body.localRotation = Quaternion.Euler(lean.X * -0.55f, turn.X, sway.X);
            slit = over ? Tunnel.Wrap(slit + Tunnel.Delta(slit, Mathf.PI * 0.5f + 0.12f * Mathf.Sin(t * 0.4f)) * (1f - Mathf.Exp(-dt * 1.8f))) : Tunnel.Wrap(slit + Tunnel.Delta(slit, shroud.Slit) * (1f - Mathf.Exp(-dt * (shroud.Shut ? 40f : 9f))));
            Sac(t, w);
            Reach(t, dt, w);
            Eyes(t, dt);
            Hide(dt);
            mouth.localPosition = new Vector3(0f, -0.3f - 1.9f * (1f - w), -1.6f); mouth.localScale = Vector3.one * (0.78f + 0.12f * w);
            float bite = 14f + 14f * Mathf.Max(0f, Mathf.Sin(t * 2.3f)) * (0.5f + w);
            beak[0].localRotation = Quaternion.Euler(bite, 0f, 0f); beak[1].localRotation = Quaternion.Euler(-bite, 0f, 0f);
            heart.localPosition = new Vector3(0f, -0.3f, -1.95f);
            heart.localRotation = Forge.Turn((slit) * Mathf.Rad2Deg);
            heart.localScale = Vector3.one * (1f + 0.3f * w + 0.05f * Mathf.Sin(t * 6f) * w);
            if (State != St.Dying) CoreOpen = open.Open(Core);
        }

        /// <summary>The sac stands up and back from the head, breathing; fins ripple down both sides of it.</summary>
        void Sac(float t, float w)
        {
            Vector3 On(float u, float a, out Vector3 mid)
            {
                float b = breath.X, r = u < 0.2f ? Mathf.Lerp(1.7f, 2.35f, u / 0.2f) : u < 0.32f ? Mathf.Lerp(2.35f, 2.1f, (u - 0.2f) / 0.12f) : Mathf.Lerp(2.1f, 3.15f, Mathf.Sin(Mathf.Clamp01((u - 0.32f) / 0.34f) * 1.571f)) * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Clamp01((u - 0.6f) / 0.4f), 2.3f)));
                r *= 1f + 0.07f * b * Mathf.Clamp01((u - 0.3f) * 4f) + 0.05f * Mathf.Sin(t * 1.5f - u * 5f) * u + 0.035f * Mathf.Sin(a * 5f + u * 17f);
                float s = u * 9.6f;
                mid = new Vector3(0.5f * u * u * Mathf.Sin(t * 0.8f - u * 2f) * 2f, -0.5f + s * 0.9f - 0.3f * u * u, 0.25f + 1.4f * u + 2.6f * u * u + 0.3f * Mathf.Sin(t * 0.7f - u * 2f) * u);
                return mid + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * -0.25f, Mathf.Sin(a) * r * 0.86f);
            }
            sac.Clear(); fins.Clear();
            for (int j = 0; j < Rings; j++)
                for (int i = 0; i < Sides; i++)
                {
                    float u = j / (float)Rings, v = (j + 1f) / Rings, a = i * Tunnel.TwoPi / Sides, b = (i + 1f) * Tunnel.TwoPi / Sides;
                    Vector3 p = On(u, a, out Vector3 mid);
                    sac.From(mid, p, On(v, a, out _), On(v, b, out _), On(u, b, out _));
                }
            // Warts and horns over the eyes.
            for (int k = 0; k < 18; k++)
            {
                float u = 0.16f + 0.72f * Forms.Hash(k, 3), a = -Mathf.PI * 0.5f + 2.3f * (Forms.Hash(k, 5) - 0.5f), h = 0.2f + 0.34f * Forms.Hash(k, 6) + 0.25f * (1f - seen);
                Vector3 p = On(u, a, out Vector3 mid), n = (p - mid).normalized;
                Vector3[] q = { p - n * 0.1f, p + n * h * 0.6f, p + n * h + Vector3.up * 0.12f };
                Sinew.Limb(sac, q, new[] { 0.24f, 0.13f, 0f }, 5);
            }
            for (int e = 0; e < 2; e++)
            {
                Vector3 l0 = default, l1 = default, l2 = default;
                for (int j = 0; j <= 14; j++)
                {
                    float u = Mathf.Lerp(0.4f, 0.97f, j / 14f), wide = 2.1f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(j / 14f * 0.9f + 0.06f)), wave = Mathf.Sin(t * 3.4f - j * 0.75f + e * 0.5f), side = e == 0 ? -1f : 1f;
                    Vector3 p = On(u, e == 0 ? Mathf.PI : 0f, out _), m = p + new Vector3(side * wide * 0.55f, 0.1f, 0.3f * wave), o = p + new Vector3(side * wide * (1f - 0.12f * wave), 0.3f, 0.95f * wave);
                    if (j > 0) { fins.Both(l0, l1, m, p); fins.Both(l1, l2, o, m); }
                    l0 = p; l1 = m; l2 = o;
                }
            }
            sac.Done(); fins.Done();
        }

        /// <summary>Where the arms are, and everything that is drawn on them.</summary>
        void Reach(float t, float dt, float w)
        {
            limbs.Clear(); suckers.Clear(); web.Clear(); lights.Clear(); belly.Clear();
            Vector3 centre = new Vector3(0f, (-0.3f - 1.9f * (1f - w)) * (1f - flare), 0f);
            bool lashing = lash != null && !lash.Dead;
            float half = shroud != null && !shroud.Dead ? shroud.Half : 0.45f, draw = Mathf.Max(0f, -wrap.X) * 1.7f;
            for (int k = 0; k < Arms; k++)
            {
                float rest = 1.2f + k / (Arms - 1f) * (Tunnel.TwoPi - 2.4f), shut = half + 0.15f + k / (Arms - 1f) * (Tunnel.TwoPi - 2f * half - 0.3f), a = slit + Mathf.Lerp(Mathf.Lerp(rest, shut, Mathf.Clamp01(w * 1.3f)), k * Tunnel.TwoPi / Arms, back);
                int mine = -1;
                if (lashing) for (int i = 0; i < lash.Count; i++) if (k == Mathf.RoundToInt(i * Arms / (float)lash.Count) % Arms) mine = i;
                float hit = 0f, pull = 0f, la = 0f;
                if (mine >= 0) { hit = lash.Out(out pull); la = lash.Line(mine); }
                Vector3 at = centre + Brine.At(a, 1.55f, -0.9f);
                float head = a, grown = 1f + 0.32f * Mathf.Min(0f, rise[k]);
                for (int j = 0; j < Joints; j++)
                {
                    float u = j / (Joints - 1f);
                    // At rest: out from the root, each length turned a little from the last, the tip curling.
                    float curl = 0.55f * u * Mathf.Sin(t * 0.95f + k * 1.3f - u * 2.6f) + (k % 2 == 0 ? 1f : -1f) * Mathf.Pow(u, 3f) * (2.2f + 0.7f * Mathf.Sin(t * 0.6f + k) + 1.4f * draw);
                    head = a + curl;
                    if (j > 0) at += Brine.At(head, 9.4f * (1f - 0.55f * Mathf.Clamp01(draw)) / (Joints - 1f));
                    Vector3 p = at + Vector3.back * (2.1f * Mathf.Sin(Mathf.PI * u * 0.8f) + 0.9f * u * Mathf.Sin(t * 1.15f + k * 0.9f - u * 3f) + 1.2f * draw * u);
                    if (w > 0f)
                    {
                        // Shut: past you on every side, bellied out like the inside of a bell.
                        float z = Mathf.Lerp(14.6f, -8.5f, Tunnel.EaseOut(u) * 0.35f + u * 0.65f), r = 1.6f + 6.25f * Mathf.Sin(Mathf.Clamp01(u * 1.9f) * Mathf.PI * 0.5f) + 0.12f * Mathf.Sin(t * 2f + u * 7f + k);
                        r += 1.3f * Mathf.Clamp01((-3f - z) / 5f) + 5f * u * (1f - w);      // it shuts from outside the ring, and opens outward
                        Vector3 q = Brine.At(a, r, z - CurrentZ);
                        p = Vector3.Lerp(p, q, Tunnel.EaseInOut(w * 1.6f - 0.6f * (1f - u) * (1f - w)));
                    }
                    if (mine >= 0)
                    {
                        // It lifts and coils back; then the whip runs down it from the root.
                        Vector3 back = centre + Brine.At(la, 1.5f + 5.5f * u - 2f * u * u, -0.9f - 1.5f * u) + Brine.At(la + 1.57f, 1.6f * Mathf.Sin(u * 5f)) * u, z = Brine.At(la, 1.5f + 7.6f * Mathf.Pow(u, 0.7f), Mathf.Lerp(-1f, -CurrentZ - 2.2f, u)) + Brine.At(la + 1.57f, 0.22f * Mathf.Sin(t * 5f - u * 9f) * (1f - u));
                        p = Vector3.Lerp(p, back, pull);
                        p = Vector3.Lerp(p, z, Mathf.Clamp01(hit * 2f - u * (hit < 1f ? 1f : 0f)));
                    }
                    if (Form == 2) p = Turned(k, u, a, t, p);
                    if (death >= 0f) p += Vector3.up * (4.6f * death * u * u) + Vector3.forward * (3f * death * u) - Brine.At(a, 3.5f * death * u);
                    // The tip follows late.
                    float quick = mine >= 0 && hit > 0f || w > 0.7f || Form == 2 && Turning ? 34f : Form == 2 && Down(k) > 0f ? 30f : Mathf.Lerp(16f, 5.5f, u);
                    arm[k, j] = set ? Vector3.Lerp(arm[k, j], p, 1f - Mathf.Exp(-dt * quick)) : p;
                    line[j] = arm[k, j];
                }
                int count = Mathf.Max(3, Mathf.RoundToInt(Joints * grown));
                float keep = thick[count - 1]; if (grown < 1f) thick[count - 1] = 0f;
                Sinew.Limb(limbs, line, thick, 9, count);
                thick[count - 1] = keep;
                for (int j = 1; j < count - 1; j++)
                {
                    // Suckers in two rows on the side toward the middle, and the lights along the back of each.
                    Vector3 along = (line[j + 1] - line[j - 1]).normalized, inward = Vector3.ProjectOnPlane(Vector3.Lerp(Vector3.back, new Vector3(-line[j].x, -line[j].y, 0f).normalized, Mathf.Max(w, flare * 0.75f)), along).normalized, side = Vector3.Cross(along, inward);
                    for (int e = -1; e <= 1; e += 2) for (int n = 0; n < 2; n++)
                    {
                        float r = thick[j] * 0.36f; if (r < 0.05f) continue;
                        Vector3 p = Vector3.Lerp(line[j], line[j + 1], n * 0.5f) + (inward * 0.86f + side * (e * 0.46f)) * thick[j], y = (inward + side * (e * 0.5f)).normalized, x = Vector3.Cross(along, y).normalized;
                        Cup(p, x, along, y, r);
                    }
                    float beat = Form == 2 ? Along(k, j, t) : Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 3.4f - j * 0.7f + k * 0.4f), 3f), s = (0.05f + 0.15f * beat) * (0.7f + 0.5f * (1f - seen)) * (death > 0.6f ? 0f : 1f);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        Vector3 p = line[j] + (side * (e * 0.95f) + inward * 0.35f) * (thick[j] + 0.03f);
                        lights.Both(p - along * s * 2f, p + side * s * 0.8f + inward * s * 0.5f, p + along * s * 2f, p - side * s * 0.8f - inward * s * 0.5f);
                    }
                }
            }
            set = true;
            // Skin between each arm and the next, slung in toward the middle, its free edge scalloped.
            for (int k = 0; k < Arms; k++)
            {
                int n = (k + 1) % Arms;
                bool gap = n == 0;       // the slit is always between the last arm and the first
                float upTo = gap ? Mathf.Lerp(0.2f, 0f, w * 2.5f) : Mathf.Lerp(0.42f, 1f, w);
                upTo = Mathf.Lerp(upTo, 0.6f, back);
                if (upTo <= 0.02f) continue;
                const int cross = 5;
                Vector3 Hang(int j, int c, float f)
                {
                    float q = c / (float)cross, sag = Mathf.Sin(Mathf.PI * q), jj = Mathf.Min(j * f - sag * 1.6f * (1f - 0.5f * w) * Mathf.Clamp01(j / 4f), Joints - 1.001f); jj = Mathf.Max(0f, jj);
                    int i = (int)jj; float m = jj - i;
                    Vector3 x = Vector3.Lerp(arm[k, i], arm[k, i + 1], m), y = Vector3.Lerp(arm[n, i], arm[n, i + 1], m);
                    // Sides the middle, not straight across.
                    float ra = new Vector2(x.x, x.y).magnitude, rb = new Vector2(y.x, y.y).magnitude, aa = Mathf.Atan2(x.y, x.x), d = Tunnel.Delta(aa, Mathf.Atan2(y.y, y.x));
                    float fold = 0.14f * sag * Mathf.Sin(q * 12.6f + clock * 2f + j * 0.3f);
                    Vector3 o = Brine.At(aa + d * q, Mathf.Lerp(ra, rb, q) * (1f - 0.05f * sag * (1f - w)) + fold);
                    o.z = Mathf.Lerp(x.z, y.z, q) + 0.5f * sag * (1f - w);
                    return o;
                }
                const int rows = 12;
                float reach = (Joints - 1f) * upTo / rows;
                for (int j = 0; j < rows; j++)
                    for (int c = 0; c < cross; c++) web.Both(Hang(j, c, reach), Hang(j + 1, c, reach), Hang(j + 1, c + 1, reach), Hang(j, c + 1, reach));
            }
            if (Form == 2) Throat(t);
            // The pale ring of flesh the arms grow from.
            for (int i = 0; i < 24; i++)
                for (int j = 0; j < 4; j++)
                {
                    Vector3 P(int q, int r) { float a = slit + q * Tunnel.TwoPi / 24f, k = r / 4f; return centre + Brine.At(a, Mathf.Lerp(0.9f, 2.9f, k) + 0.12f * Mathf.Sin(a * 8f) * k, -1.35f - 0.5f * Mathf.Sin(k * Mathf.PI) + 0.7f * k); }
                    belly.Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1));
                }
            limbs.Done(); suckers.Done(); web.Done(); lights.Done(); belly.Done();
        }

        void Cup(Vector3 p, Vector3 x, Vector3 y, Vector3 n, float r)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f, b = a + Mathf.PI / 3f;
                Vector3 u = x * Mathf.Cos(a) + y * Mathf.Sin(a), v = x * Mathf.Cos(b) + y * Mathf.Sin(b);
                suckers.Both(p + u * r, p + v * r, p + v * r * 0.75f + n * r * 0.55f, p + u * r * 0.75f + n * r * 0.55f);
                suckers.Tri(p + u * r * 0.75f + n * r * 0.55f, p + v * r * 0.75f + n * r * 0.55f, p + n * r * 0.15f); suckers.Tri(p + v * r * 0.75f + n * r * 0.55f, p + u * r * 0.75f + n * r * 0.55f, p + n * r * 0.15f);
            }
        }

        void Eyes(float t, float dt)
        {
            blinkIn -= dt;
            if (blinkIn < 0f) { blinkIn = 2.6f + 2.4f * Random.value; blink = 1f; }
            blink = Mathf.MoveTowards(blink, 0f, dt * 3f);
            float shut = Mathf.Max(Mathf.Sin(Mathf.PI * Mathf.Clamp01(blink)), 0.75f * flinch, 0.35f * (1f - seen), death >= 0f ? Mathf.Clamp01(death * 1.3f) : 0f);
            for (int e = 0; e < 2; e++)
            {
                Vector3 look = eye[e].parent.InverseTransformPoint(G.Player.Position);
                look = Vector3.RotateTowards(Vector3.back, look.normalized, 0.6f, 0f);
                eye[e].localRotation = Quaternion.Slerp(eye[e].localRotation, Quaternion.FromToRotation(Vector3.back, look), 1f - Mathf.Exp(-6f * dt));
                lidUp[e].localRotation = Quaternion.Euler(Mathf.Lerp(48f, -4f, shut), 0f, 0f);
                lidLow[e].localRotation = Quaternion.Euler(Mathf.Lerp(-62f, 2f, shut), 0f, 0f);
            }
            siphon.localRotation = Quaternion.Euler(10f * Mathf.Sin(t * 1.5f), 14f * Mathf.Sin(t * 0.8f) + 30f * jet, 0f);
            siphon.localScale = Vector3.one * (1f + 0.12f * breath.X);
            if (jet > 0.5f && Random.value < 0.4f) Effects.I.Sparkle(siphon.position, Brine.Foam, 2, 1.2f);
        }

        /// <summary>Its colour: the water's while it hides, its own while it hunts, and bands of both running over it between.</summary>
        void Hide(float dt)
        {
            seen = Mathf.MoveTowards(seen, wantSeen, dt * 0.95f);
            if (State == St.Intro) return;
            Color c = Color.Lerp(Hidden, Skin0, seen), pale = Color.Lerp(Hidden * 1.6f, Under0, Mathf.Lerp(0.4f + 0.6f * seen, 1f, Mathf.Clamp01(wrap.X)));
            c = Color.Lerp(c, new Color(0.62f, 0.4f, 0.34f), 0.5f * flinch + 0.12f * seen * Mathf.Sin(clock * 2.7f));
            if (death >= 0f)
            {
                // Through every shade it has, quicker and quicker, and stops at white.
                Color any = Color.HSVToRGB(Mathf.Repeat(0.4f + death * death * 4.5f, 1f), 0.55f, 0.32f);
                c = Color.Lerp(any, new Color(0.4f, 0.43f, 0.42f), Tunnel.EaseInOut((death - 0.62f) / 0.25f)); pale = Color.Lerp(c, pale, 0.3f);
            }
            void Paint(Weave w, Color col, float e) => Look.Fade(w.R, col, col * e, 0.995f);
            foreach (Renderer lid in lids) Look.Fade(lid, c * 0.85f, c * 0.07f, 0.995f);
            Paint(sac, c, 0.12f); Paint(limbs, c, 0.12f); Paint(fins, c * 0.9f, 0.16f); Paint(web, c * 0.72f, 0.16f); Paint(belly, pale, 0.12f); Paint(suckers, pale * 1.1f, 0.12f);
        }

        protected override IEnumerator Die()
        {
            if (Form == 2) { yield return DieFunnel(); yield break; }
            open.Of = null; wantWrap = 0f; wantLean = 30f; wantSeen = 1f; jet = 1f;
            flinch = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.4f);
            Juice.I.Shake(0.6f);
            const float long1 = 5f;
            Vector3 from = transform.position;
            float note = 0f;
            for (float s = 0f; s < long1; s += Time.deltaTime)
            {
                death = Mathf.Clamp01(s / (long1 * 0.72f));
                // It hangs there while the colours run. Then, white, it goes down.
                float k = Mathf.Clamp01((s - long1 * 0.5f) / (long1 * 0.5f));
                transform.position = from + new Vector3(0.6f * Mathf.Sin(s * 1.3f), -26f * k * k, 20f * k * k);
                note -= Time.deltaTime;
                if (note <= 0f && s < long1 * 0.7f) { note = 0.3f; AudioHub.I.Play(Sfx.Ping, 0.4f, 1.2f - 0.9f * s / long1); Effects.I.Sparkle(CentrePos + Random.insideUnitSphere * 5f, Color.HSVToRGB(Mathf.Repeat(s * 0.9f, 1f), 0.6f, 1f), 5, 1.4f); }
                yield return null;
            }
            HideAll();
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.2f);
        }
    }

    /// <summary>
    /// The web shut round the ring. It is solid everywhere but the slit, and the slit wanders: one way, slower, and back. The beast
    /// draws it with its own arms; this only says when, where and what kills.
    /// </summary>
    public sealed class Shroud : Standing
    {
        float from, dir, swing, rate;
        public float Half { get; private set; }
        public bool Shut => Age >= WarnTime - 0.15f && Age < LiveTo;
        public float Closed => Mathf.Min(Tunnel.EaseInOut(Age / WarnTime), 1f - Left01);
        public float Left => LiveTo - Age;
        public float Slit => At(Age);

        public static Shroud Create(Transform parent, float slit, float dir, float swing, float rate, float hold, float half)
        {
            var s = New<Shroud>(parent, "Shroud", 1.9f, hold, true);
            s.from = slit; s.dir = dir; s.swing = swing; s.rate = rate; s.Half = half;
            return s;
        }

        float At(float at) => Tunnel.Wrap(from + dir * swing * Mathf.Sin(rate * Mathf.Max(0f, at - WarnTime)));
        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float d = p.magnitude;
            return d > 0.9f - hull && Mathf.Abs(Tunnel.Delta(At(at), Mathf.Atan2(p.y, p.x))) > Half - hull * 0.8f;
        }
        public override bool Threatens(float angle, float within) => Age > WarnTime - 0.9f && base.Threatens(angle, Mathf.Min(within, 0.5f));
        public override float LaneAt(float angle) => Age > WarnTime - 1.2f && Age < LiveTo ? At(Age + 0.12f) : float.NaN;
        protected override void Draw(float dt) { }
        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.35f); Juice.I.Shake(0.35f); }
        protected override void OnDestroy() { }
    }

    /// <summary>Arms brought down across the ring and dragged round it. They are the beast's own; this says when, where and what kills.</summary>
    public sealed class Lash : Standing
    {
        const float Wide = 0.085f;
        float first, rate;
        public int Count { get; private set; }

        public static Lash Create(Transform parent, float you, int count, float rate, float warn, float hold)
        {
            var l = New<Lash>(parent, "Lash", warn, hold, true);
            l.first = you; l.Count = count; l.rate = rate;
            return l;
        }

        public float Line(int i) => LineAt(i, Age);
        float LineAt(int i, float at) => first + i * Tunnel.TwoPi / Count + rate * Mathf.Max(0f, at - WarnTime);
        /// <summary>1 while it lies across the ring; pull: how far it has drawn back to strike.</summary>
        public float Out(out float pull)
        {
            const float strike = 0.22f;
            pull = Tunnel.EaseInOut(Age / (WarnTime - strike));      // and it goes back the way it came
            return Age < WarnTime - strike ? 0f : Left01 > 0f ? 1f - Left01 : Mathf.Clamp01((Age - WarnTime + strike) / strike);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float d = p.magnitude, a = Mathf.Atan2(p.y, p.x), w = hull / Mathf.Max(0.3f, d);
            if (d < 0.8f - hull) return false;
            for (int i = 0; i < Count; i++) if (Mathf.Abs(Tunnel.Delta(LineAt(i, at), a)) < Wide + w) return true;
            return false;
        }
        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - 0.7f || Age > LiveTo) return float.NaN;
            float best = angle, d = 99f, half = Mathf.PI / Count;
            for (int i = 0; i < Count; i++) { float m = Line(i) + half, off = Mathf.Abs(Tunnel.Delta(m, angle)); if (off < d) { d = off; best = m; } }
            return d > half * 0.55f ? Tunnel.Wrap(best) : float.NaN;
        }
        protected override void Draw(float dt) { }
        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.8f, 0.6f); Juice.I.Shake(0.35f); }
        protected override void OnDestroy() { }
    }
}
