using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // Bosses of stages 5 and 6, built on the kit (RSG-T124). Those of stages 2, 4 and 8 are in Act01.cs.

    /// <summary>
    /// Stage 5, THE BREAKER: a siege frigate with no crew, rearing bow up on four braced engines, an armoured winch turret at its waist and a
    /// spiked iron mass on a long chain. The mass swings right round the ring, each lap faster, until the chain winds itself onto the hull;
    /// while it is wound tight the turret hangs open. Then it unwinds the other way. The two red brake pods at its shoulders can be shot
    /// at any time, and each one out leaves the turret open longer. From half health the smaller mass at its bow is loose as well, and
    /// swings opposite the first.
    /// </summary>
    public sealed class Breaker : KitBoss
    {
        static readonly Color Hide = new Color(0.85f, 0.7f, 0.66f), Iron = new Color(0.34f, 0.34f, 0.38f), Amber = new Color(1f, 0.42f, 0.08f), Red = new Color(1f, 0.1f, 0.06f), Go = new Color(0.2f, 1f, 0.35f), Drive = new Color(1f, 0.36f, 0.1f);
        const int Links = 26, Coils = 5;

        Transform hull, aft, fore, turret, trolley, drum, ball, shackle, weight, weightShackle, wounds, jibEnd, backlight;
        readonly Transform[] chain = new Transform[Links], strap = new Transform[5], coils = new Transform[Coils], flames = new Transform[4];
        readonly Skeleton.Hinge[] doors = new Skeleton.Hinge[2], pods = new Skeleton.Hinge[4];
        readonly List<Transform> loose = new List<Transform>();
        Skeleton.Float ship;
        Skeleton.Turret gun;
        Skeleton.Spring lean, lead;
        Timed housing;
        DemolitionMass swing;
        Material red, mid, dark, hazard;
        float wrapped, way = 1f, clock, snap = -1f, reel, thrust = 1f;
        Vector3 ballAt, weightAt, ballWas;
        int lampsOut;

        protected override float Uptime => 0.31f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        static Kitbash.Job Hulled(string part) => Kitbash.Of(part).Paint(Livery.Red, Hide, 0f);
        static Kitbash.Job Steel(string part) => Drydock.Part(part, Iron);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        protected override void Build()
        {
            Body.Radius = R * 0.45f;
            red = Drydock.Paint(new Color(0.42f, 0.1f, 0.08f));
            mid = Drydock.Paint(new Color(0.17f, 0.165f, 0.18f), 0.05f);
            dark = Drydock.Paint(new Color(0.075f, 0.072f, 0.08f), 0.04f);
            hazard = Skins.Of(Surface.Hazard, new Color(0.5f, 0.32f, 0.08f), 1.3f, 0.08f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.85f, 0.35f, 0.22f), 0.28f, R * 4f);

            hull = NewNode("Siege Frigate");
            hull.localPosition = V(0f, 0f, 1.4f);
            // Built lying down, nose at +z and deck up, then reared up until the bow hangs over you. In two halves: it will need them.
            aft = Drydock.Node(hull, "Aft", Vector3.zero, V(-99f, 0f, 0f));
            fore = Drydock.Node(hull, "Fore", Vector3.zero, V(-99f, 0f, 0f));
            BuildAft();
            BuildFore();
            ship = Bones.Hang(hull, 0.6f, 0.75f);
            ship.Breath = 0.14f; ship.Roll = 0.6f;
            for (int i = 0; i < 4; i++) BuildPod(i);
            BuildTurret();
            for (int i = 0; i < 2; i++) BuildBrake(i * 2 - 1);

            ball = NewNode("Demolition Mass");
            shackle = BuildMass(ball, 2.35f, new Color(0.3f, 0.29f, 0.31f));
            weight = NewNode("Second Mass");
            weightShackle = BuildMass(weight, 1.7f, new Color(0.24f, 0.23f, 0.26f));
            Material links = Drydock.Paint(new Color(0.3f, 0.3f, 0.33f), 0.1f);
            Mesh link = Drydock.LinkMesh(1f, 0.13f);
            for (int i = 0; i < Links; i++) chain[i] = MeshKit.Child(transform, "Link", link, links, Vector3.zero, Vector3.zero).transform;
            for (int i = 0; i < strap.Length; i++) strap[i] = MeshKit.Child(transform, "Link", link, links, Vector3.zero, Vector3.zero).transform;
            // Turns of the chain round the hull under the turret, one laid on the last.
            for (int i = 0; i < Coils; i++)
            {
                coils[i] = Drydock.Node(hull, "Turn Of Chain", V(0f, -2.5f - i * 0.62f, 0.1f), V(0f, i * 9f, i % 2 == 0 ? 3f : -3f));
                const int round = 20;
                for (int k = 0; k < round; k++)
                {
                    float a = k * Tunnel.TwoPi / round;
                    Vector3 p = V(Mathf.Cos(a) * 3.55f, 0f, Mathf.Sin(a) * 2.35f), q = V(-Mathf.Sin(a) * 3.55f, 0f, Mathf.Cos(a) * 2.35f);
                    Transform t = MeshKit.Child(coils[i], "Link", link, links, p, Vector3.zero).transform;
                    t.localRotation = Quaternion.LookRotation(q, Vector3.up) * Quaternion.Euler(0f, 0f, k * 90f);
                    t.localScale = V(1f, 1f, q.magnitude * Tunnel.TwoPi / round);
                }
                Kitbash.Join(coils[i]);
                coils[i].gameObject.SetActive(false);
            }
            ballAt = ballWas = Rest; weightAt = WeightRest;
        }

        void BuildAft()
        {
            Hulled("VoidWhale_Main_Body").Fill(5.8f, 3f, 7.6f).Put(aft, V(0f, 0f, -3f));
            Steel("GalacticLeopard_Main_Tail").Fill(3.6f, 3.4f, 3f).Put(aft, V(0f, -0.2f, -6.6f));
            Steel("VoidWhale_Main_Link").Fill(6.6f, 2.8f, 2f).Put(aft, V(0f, 0f, 0.2f));
            for (int k = -1; k <= 1; k += 2)
            {
                bool left = k < 0;
                Hulled("StriderOx_Engine").Fill(1.6f, 2.4f, 4.6f).Mirror(left).Put(aft, V(k * 3.1f, 0f, -0.4f), V(0f, 0f, k * -12f));
                Steel("HyperFalcon_Tracks").Fill(0.9f, 0.7f, 2.6f).Mirror(left).Put(aft, V(k * 1.9f, 1.5f, -4.9f));
                Steel("VoidWhale_Parts_Pipe").Fill(0.36f, 3.2f, 0.36f).Put(aft, V(k * 0.75f, 1.62f, -5.2f), V(90f, 0f, 0f));
                // The braces out to the engines: a heavy one and a light one to each.
                for (int n = 0; n < 2; n++)
                {
                    Vector3 to = Pod((k + 1) / 2 + n * 2), from = V(k * 2.3f, 0f, n == 0 ? -0.6f : -5f);
                    Vector3 d = to - from;
                    Transform b = Drydock.Node(aft, "Brace", from);
                    b.localRotation = Quaternion.LookRotation(d, Vector3.up);
                    Steel("Storage_Arm").Fill(0.95f, 0.8f, d.magnitude + 0.4f).Pivot(0f, 0f, -1f).Put(b);
                    Drydock.Armour(b, 1.1f, d.magnitude * 0.5f, 0.2f, V(0f, 0.45f, d.magnitude * 0.5f), V(90f, 0f, 0f), red, mid, dark);
                    MeshKit.Child(aft, "Stay", Foundry.Rod($"breaker stay {n}{k}", 6, 0.14f, 0.14f, from + V(0f, 0.7f, n == 0 ? 1.9f : -1.4f), to + V(0f, 0.5f, 0.1f)), mid, Vector3.zero, Vector3.zero);
                }
            }
            for (int i = 0; i < 4; i++)
            {
                int k = i % 2 * 2 - 1;
                Transform a = Drydock.Armour(aft, 1.5f, 1.6f, 0.3f, V(k * 0.95f, 1.5f, -3.7f - 1.75f * (i / 2)), Vector3.zero, i == 1 || i == 2 ? red : mid, mid, dark);
                a.localRotation = Quaternion.LookRotation(V(-k * 0.12f, -1f, 0f), Vector3.forward);
                if (i == 1 || i == 2) loose.Add(a);
            }
            wounds = Drydock.Node(aft, "Wounds", Vector3.zero);
            foreach (Transform a in loose)
                for (int k = 0; k < 4; k++)
                {
                    MeshKit.Child(wounds, "Frame", MeshKit.Box(V(1.2f, 0.18f, 0.12f)), dark, a.localPosition + V(0f, -0.08f, (k - 1.5f) * 0.38f), V(0f, k * 7f - 9f, 0f));
                    MeshKit.Child(wounds, "Embers", MeshKit.Box(V(0.7f - 0.12f * k, 0.1f, 0.16f)), Look.Glow(Look.Danger, 1.6f), a.localPosition + V((k % 2 - 0.5f) * 0.3f, -0.12f, (k - 1.1f) * 0.38f), V(0f, k * 23f, 0f));
                }
            wounds.gameObject.SetActive(false);
            var keep = new List<Transform>(loose) { wounds };
            Kitbash.Join(aft, keep.ToArray());
        }

        /// <summary>The bow: a blunt armoured ram with a gun in its throat, and the jib the second mass hangs from.</summary>
        void BuildFore()
        {
            Hulled("GalacticLeopard_Main_Arch").Fill(5.4f, 3.2f, 5.6f).Put(fore, V(0f, 0.1f, 3.6f));
            Steel("GalacticLeopard_Main_Forepart").Fill(4.2f, 2f, 5f).Put(fore, V(0f, -0.3f, 5.4f));
            for (int k = -1; k <= 1; k += 2)
            {
                bool left = k < 0;
                Hulled("SpaceExcalibur_Armor_02").Fill(0.9f, 2.6f, 4.2f).Mirror(left).Put(fore, V(k * 2.6f, 0.4f, 4f), V(0f, k * -12f, 0f));
                // Two ram horns, set wide.
                MeshKit.Child(fore, "Ram Horn", Foundry.Merge("breaker horn" + k, (Foundry.Rod("breaker horn rod" + k, 6, 0.5f, 0.06f, V(0f, 0f, 0f), V(k * 0.5f, 0.35f, 1.4f), V(k * 0.55f, 0.9f, 2.6f), V(k * 0.2f, 1.7f, 3.6f)), Matrix4x4.identity), (Foundry.Lathe("breaker horn cup", 10, new Vector2(-0.5f, 0.5f), new Vector2(-0.2f, 0.75f), new Vector2(0.4f, 0.7f), new Vector2(0.5f, 0.45f)), Matrix4x4.identity)), mid, V(k * 1.9f, 0.4f, 5.6f), Vector3.zero);
                Steel("SpaceExcalibur_Tiny_Thrusters").Fill(1.1f, 0.6f, 0.9f).Put(fore, V(k * 1.5f, 1.55f, 2.6f));
            }
            Hulled("GalacticLeopard_Parts_Cockpit").Fill(2.4f, 1.3f, 1.6f).Put(fore, V(0f, 1.5f, 5.9f));
            // The bridge is shut: a plate where the glass was, and one dead slit.
            Transform visor = Drydock.Node(fore, "Blind Visor", V(0f, 2.15f, 5.8f));
            visor.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            Drydock.Armour(visor, 2f, 0.9f, 0.26f, Vector3.zero, Vector3.zero, mid, dark, dark);
            MeshKit.Child(visor, "Slit", MeshKit.Box(V(1.3f, 0.07f, 0.05f)), Look.Glow(Red, 1.2f), V(0f, -0.05f, -0.36f), Vector3.zero);
            // Jib, with a sheave at its head.
            Transform jib = Drydock.Node(fore, "Jib", V(2.9f, 0.6f, 6.1f));
            jib.localRotation = Quaternion.LookRotation(V(0.86f, 0.25f, 0.35f), Vector3.up);
            Steel("Hangars_BeamCorner").Fill(0.7f, 0.9f, 3f).Pivot(0f, 0f, -0.9f).Put(jib);
            MeshKit.Child(jib, "Sheave", Foundry.Lathe("breaker sheave", 16, new Vector2(-0.3f, 0f), new Vector2(-0.3f, 0.65f), new Vector2(-0.12f, 0.45f), new Vector2(0.12f, 0.45f), new Vector2(0.3f, 0.65f), new Vector2(0.3f, 0f)), dark, V(0f, 0f, 2.9f), V(0f, 90f, 0f));
            jibEnd = Drydock.Node(jib, "Jib End", V(0f, 0f, 3.1f));

            Transform mount = Drydock.Node(fore, "Bow Gun", V(0f, 1.75f, 3.6f));
            mount.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward) * Quaternion.Euler(9f, 0f, 0f);
            Steel("Bridge_TurretHexagonal").Fill(1.9f, 0.4f, 1.9f).Put(mount, Vector3.zero, V(90f, 0f, 0f));
            Transform swivel = Drydock.Node(mount, "Swivel", V(0f, 0f, 0.55f)), barrel = Drydock.Node(swivel, "House", Vector3.zero);
            Hulled("Bridge_TurretsArm").Fill(1.3f, 1f, 1.7f).Put(barrel, V(0f, 0f, 0.1f));
            for (int k = -1; k <= 1; k += 2) Steel("StriderOx_Weapon").Fill(0.42f, 0.42f, 2.2f).Pivot(0f, 0f, -0.9f).Put(barrel, V(k * 0.33f, 0f, 0.6f));
            Kitbash.Join(barrel);
            Kitbash.Join(fore, mount, jibEnd);
            gun = Bones.Gun(swivel, barrel, 55f, 50f, 50f, 150f);
        }

        /// <summary>Where each engine hangs, in the hull's own space: two wide at the waist, two closer under the stern.</summary>
        static Vector3 Pod(int i) => V((i % 2 * 2 - 1) * (i < 2 ? 6.1f : 4.7f), 0f, i < 2 ? -1.7f : -5.9f);

        /// <summary>An engine on a gimbal: it swings to push against the pull of the mass.</summary>
        void BuildPod(int i)
        {
            Transform pod = Drydock.Node(aft, "Engine", Pod(i));
            Steel("MeteorMantis_Joint").Fill(1.6f, 1.2f, 1.6f).Put(pod, V(0f, 0.2f, 0f));
            Hulled("VoidWhale_Parts_Thruster").Fill(1.9f, 1.9f, 3.8f).Put(pod, V(0f, 0f, -0.7f));
            for (int k = 0; k < 3; k++) Steel("ForceBadger_Fin").Fill(0.3f, 1f, 1.4f).Put(pod, Quaternion.Euler(0f, 0f, k * 120f) * V(0f, 1.05f, -1.2f), V(0f, 180f, k * 120f));
            Kitbash.Join(pod);
            flames[i] = Drydock.Flame(pod, 0.62f, 2.8f, Drive, V(0f, 0f, -2.5f));
            pods[i] = Bones.Bend(pod, Vector3.up, -20f, 20f, 1.4f, 0.8f);
        }

        /// <summary>The winch turret: a drum in a casemate with two blast doors, and a fairlead that runs round it after the chain.</summary>
        void BuildTurret()
        {
            turret = Drydock.Node(hull, "Winch Turret", V(0f, 0f, -2f));
            Transform fix = Drydock.Node(turret, "Casemate", Vector3.zero);
            Steel("Cylinderical_CoreWide").Fill(6f, 6f, 1.2f).Put(fix, V(0f, 0f, 0.6f), V(0f, 180f, 0f));
            MeshKit.Child(fix, "Race", Foundry.Lathe("breaker race", 32, new Vector2(-0.35f, 2.55f), new Vector2(-0.35f, 2.8f), new Vector2(-0.1f, 2.95f), new Vector2(0.3f, 2.95f), new Vector2(0.3f, 2.55f)), hazard, Vector3.zero, Vector3.zero);
            for (int e = -1; e <= 1; e += 2)
            {
                Drydock.Hull(fix, "Beam", red, V(0f, e * 1.75f, -0.8f), Vector3.zero, Drydock.Rib(-0.95f, 3.5f, 0.5f, 0.16f), Drydock.Rib(-0.6f, 4f, 0.8f, 0.2f), Drydock.Rib(0.8f, 4.3f, 1f, 0.2f));
                Drydock.Hull(fix, "Cheek", mid, V(e * 2.05f, 0f, -0.7f), Vector3.zero, Drydock.Rib(-0.9f, 0.4f, 2.9f, 0.1f), Drydock.Rib(0.8f, 0.7f, 3.4f, 0.2f));
                for (int k = -1; k <= 1; k += 2) Steel("Cylinderical_CubeSmall").Fill(0.8f, 0.8f, 0.9f).Put(fix, V(e * 1.95f, k * 1.7f, -1.45f), V(0f, 0f, 45f));
            }
            MeshKit.Child(fix, "Dark", MeshKit.Box(V(3.6f, 2.8f, 0.1f)), Look.Lit(new Color(0.02f, 0.02f, 0.022f)), V(0f, 0f, 0.1f), Vector3.zero);
            Kitbash.Join(fix);
            drum = Drydock.Node(turret, "Drum", V(0f, 0f, -0.2f));
            MeshKit.Child(drum, "Barrel", Foundry.Lathe("breaker drum", 14, new Vector2(-1.65f, 0f), new Vector2(-1.65f, 1.15f), new Vector2(-1.4f, 1.15f), new Vector2(-1.4f, 0.8f), new Vector2(1.4f, 0.8f), new Vector2(1.4f, 1.15f), new Vector2(1.65f, 1.15f), new Vector2(1.65f, 0f)), dark, Vector3.zero, V(0f, 90f, 0f));
            for (int i = 0; i < 40; i++)
            {
                float a = i * Tunnel.TwoPi / 8f;
                Transform t = MeshKit.Child(drum, "Wound Link", Drydock.LinkMesh(0.6f, 0.1f), mid, V(-1.12f + (i / 8) * 0.56f, Mathf.Cos(a) * 0.9f, Mathf.Sin(a) * 0.9f), Vector3.zero).transform;
                t.localRotation = Quaternion.LookRotation(V(0f, -Mathf.Sin(a), Mathf.Cos(a)), i % 2 == 0 ? Vector3.right : V(0f, Mathf.Cos(a), Mathf.Sin(a)));
            }
            Kitbash.Join(drum);
            trolley = Drydock.Node(turret, "Fairlead", Vector3.zero);
            Steel("Bridge_TurretRotator").Fill(1f, 0.9f, 1.1f).Put(trolley, V(2.85f, 0f, -0.2f), V(0f, 90f, 0f));
            for (int k = -1; k <= 1; k += 2) MeshKit.Child(trolley, "Roller", Foundry.Lathe("breaker roller", 10, new Vector2(-0.5f, 0f), new Vector2(-0.5f, 0.26f), new Vector2(0f, 0.17f), new Vector2(0.5f, 0.26f), new Vector2(0.5f, 0f)), dark, V(3.4f, k * 0.3f, -0.3f), Vector3.zero);
            Kitbash.Join(trolley);

            Core = new Part { Name = "Winch", T = Drydock.Node(turret, "Winch Core", V(0f, 0f, -1.1f)), Hp = 66, Max = 66, Color = Go, Size = 2.2f };
            Lamp(Core.T, MeshKit.Prism(10, 0.6f, 0.2f), V(0f, 0f, -0.42f));
            for (int i = 0; i < 4; i++) Lamp(Core.T, MeshKit.Box(V(0.26f, 1.9f, 0.18f)), V((i - 1.5f) * 0.8f, 0f, -0.3f));
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                Transform door = Drydock.Node(turret, "Blast Door", V(s * 1.95f, 0f, -1.75f));
                Drydock.Armour(door, 1.95f, 2.9f, 0.38f, V(-s * 0.98f, 0f, 0f), V(0f, s * 3f, 0f), red, mid, dark);
                Drydock.Hull(door, "Bar", mid, V(-s * 1f, 0f, -0.42f), Vector3.zero, Drydock.Rib(-0.14f, 1.4f, 0.28f, 0.08f), Drydock.Rib(0.1f, 1.7f, 0.42f, 0.1f));
                MeshKit.Child(door, "Edge", MeshKit.Box(V(0.16f, 2.6f, 0.42f)), hazard, V(-s * 1.9f, 0f, -0.05f), Vector3.zero);
                Steel("Storage_Hinge").Fill(0.4f, 2.7f, 0.45f).Put(door);
                Kitbash.Join(door);
                doors[i] = Bones.Bend(door, Vector3.up * -s, -3f, 128f, 1.8f, 0.6f);
            }
            Guard(housing = new Timed(3.6f), Core);
        }

        /// <summary>A brake pod at the shoulder of the hull, its red lamp under a hood. A weak point's own +Y points at the middle, so it rides a node instead.</summary>
        void BuildBrake(int k)
        {
            Transform on = Drydock.Node(hull, "Brake", V(k * 4.15f, 1.6f, -1.4f));
            Part p = WeakPoint(k < 0 ? "Left Brake" : "Right Brake", k < 0 ? Mathf.PI - 0.5f : 0.5f, 0.38f, 19, Red, 0.72f, -1.4f);
            Ride(p, on);
            Steel("VoidWhale_Parts_Buffer").Fill(1.8f, 1.8f, 2.4f).Put(p.T, V(0f, 0f, 0.9f), V(0f, 180f, 0f));
            Hulled("StarSparrow_Thruster").Fill(1.9f, 1.9f, 0.8f).Put(p.T, V(0f, 0f, -0.25f), V(0f, 180f, 0f));
            Drydock.Hull(p.T, "Hood", mid, V(0f, 0.95f, -0.5f), V(6f, 0f, 0f), Drydock.Rib(-0.6f, 1.6f, 0.14f, 0.05f), Drydock.Rib(0.7f, 2f, 0.34f, 0.1f));
            Lamp(p.T, MeshKit.Prism(12, 0.62f, 0.25f), V(0f, 0f, -0.5f));
            Lamp(p.T, MeshKit.Box(V(0.9f, 0.1f, 0.1f)), V(0f, -0.98f, -0.45f));
            // The arm it sits on stays when it is shot away.
            Transform arm = Drydock.Node(hull, "Brake Arm", V(k * 2.4f, 1.6f, 0f));
            arm.localRotation = Quaternion.LookRotation(V(k * 1.7f, 0.05f, -0.2f), Vector3.up);
            Steel("StriderOx_Arm").Fill(0.8f, 1.1f, 2.6f).Pivot(0f, 0f, -0.8f).Mirror(k < 0).Put(arm);
        }

        /// <summary>A spiked iron mass, banded, split by hot cracks; it is as big as the place it kills. Gives back the shackle its chain is made fast to.</summary>
        Transform BuildMass(Transform on, float r, Color c)
        {
            Transform iron = Drydock.Node(on, "Iron", Vector3.zero);
            MeshKit.Child(iron, "Core", MeshKit.Ico(r * 0.86f, 2, 0.035f, 2), Skins.Of(Surface.Rock, c, 2.2f, 0.05f), Vector3.zero, Vector3.zero);
            for (int k = 0; k < 3; k++)
            {
                var turn = V(k * 60f + 15f, 35f, k * 40f);
                MeshKit.Child(iron, "Band", Foundry.Lathe($"breaker band {r}", 20, new Vector2(-r * 0.12f, r * 0.8f), new Vector2(-r * 0.1f, r * 0.93f), new Vector2(r * 0.1f, r * 0.93f), new Vector2(r * 0.12f, r * 0.8f)), dark, Vector3.zero, turn);
                for (int i = 0; i < 10; i++) MeshKit.Child(iron, "Rivet", MeshKit.Ico(r * 0.045f, 0), mid, Quaternion.Euler(turn) * Forge.Polar(i * Tunnel.TwoPi / 10f, r * 0.94f), Vector3.zero);
            }
            Mesh spike = Foundry.Lathe($"breaker spike {r}", 6, new Vector2(r * 0.72f, r * 0.24f), new Vector2(r * 0.88f, r * 0.24f), new Vector2(r * 0.9f, r * 0.15f), new Vector2(r * 1.16f, 0f));
            Material steel = Drydock.Paint(new Color(0.42f, 0.41f, 0.43f), 0.1f);
            for (int i = 0; i < 20; i++)
            {
                float y = 1f - (i + 0.5f) / 10f, a = i * 2.4f, q = Mathf.Sqrt(1f - y * y);
                MeshKit.Child(iron, "Spike", spike, i % 3 == 0 ? mid : steel, Vector3.zero, Quaternion.LookRotation(V(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q)).eulerAngles);
            }
            for (int i = 0; i < 16; i++)
            {
                float y = 1f - (i + 0.5f) / 8f, a = i * 2.4f + 1.1f, q = Mathf.Sqrt(1f - y * y);
                Vector3 d = V(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q);
                MeshKit.Child(iron, "Crack", MeshKit.Box(V(r * (0.2f + 0.05f * (i % 3)), r * 0.035f, r * 0.1f)), Look.Glow(Red, 1.8f), d * (r * 0.87f), (Quaternion.LookRotation(d) * Forge.Turn(i * 53f)).eulerAngles);
            }
            Kitbash.Join(iron);
            Transform ring = Drydock.Node(on, "Shackle", Vector3.zero);
            MeshKit.Child(ring, "Eye", Drydock.LinkMesh(r * 0.55f, r * 0.11f), mid, V(0f, 0f, r * 1.08f), Vector3.zero);
            MeshKit.Child(ring, "Boss", Foundry.Lathe($"breaker boss {r}", 10, new Vector2(r * 0.6f, r * 0.4f), new Vector2(r * 0.9f, r * 0.36f), new Vector2(r * 1.02f, r * 0.2f), new Vector2(r * 1.02f, 0f)), dark, Vector3.zero, Vector3.zero);
            return ring;
        }

        // Where the two hang when nothing swings them.
        Vector3 Rest => new Vector3(-R * 0.72f, -R * 0.92f, CurrentZ - 2.4f);
        Vector3 WeightRest => jibEnd.position + new Vector3(0.3f, -R * 0.44f, -0.4f);

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            Warn();
            // It comes down on the far side of the ring from you and sets off after you.
            float from = G.Player.Angle + Mathf.PI;
            yield return Swing(from, Halved ? new[] { 2.05f, 2.75f } : new[] { 1.75f, 2.5f }, 1.4f, false);
            // The chain winds on.
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.6f);
            float last = way > 0f ? 1f : -1f, a = Tunnel.AngleOf(ballAt);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                wrapped = t / 0.7f;
                a += last * 9f * Time.deltaTime;
                float r = Mathf.Lerp(R * 0.75f, 2.9f, wrapped);
                ballAt = new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(Mathf.Sin(a) * r, -R * 0.66f, wrapped * wrapped), CurrentZ - 3.4f);
                yield return null;
            }
            wrapped = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.3f);
            Juice.I.Shake(0.35f);
            Effects.I.Sparks(CentrePos + new Vector3(0f, -3f, -3f), Amber, 12);
            ship.Kick(V(0f, 0f, 2.5f), V(8f, 0f, last * 32f));
            float open = 3.4f + 0.9f * lampsOut;
            housing.Show(open);
            yield return Wait(0.8f);
            for (float t = 0.8f; t < open - 0.5f; t += 1.25f)
            {
                for (int k = 0; k < (Halved ? 3 : 2); k++)
                {
                    gun.Fire(0.4f);
                    yield return AimedBurst(() => gun.T.GetChild(0).TransformPoint(V(k % 2 == 0 ? -0.33f : 0.33f, 0f, 2.6f)), 1, 0.16f, 14f);
                }
                yield return Wait(1.25f - 0.16f * (Halved ? 3 : 2));
            }
            // And off again, the other way.
            way = -way;
            Warn();
            StartCoroutine(Unwind());
            yield return Swing(G.Player.Angle + Mathf.PI, new[] { Halved ? 2.7f : 2.4f }, 1.4f, true);
            yield return Wait(0.5f);
        }

        IEnumerator Unwind()
        {
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { wrapped = 1f - t / 0.6f; yield return null; }
            wrapped = 0f;
        }

        IEnumerator Swing(float from, float[] laps, float warn, bool release)
        {
            swing = DemolitionMass.Create(G.HazardRoot, from, way, laps, warn, Halved, !release);
            G.AddHazard(swing);
            yield return Until(swing);
            swing = null;
        }

        protected override void OnPartDestroyed(Part p) { lampsOut++; Effects.I.Sparkle(PartPos(p), Red, 20); ship.Kick(V(0f, 0f, 2f), V(0f, 0f, p.Name[0] == 'L' ? -24f : 24f)); }
        protected override void OnLit(Part p, bool open) { if (p == Core) AudioHub.I.Play(open ? Sfx.PowerUp : Sfx.Hit, 0.5f, open ? 0.8f : 0.6f); }

        protected override void OnHalved()
        {
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f);
            Effects.I.Sparks(weight.position, Amber, 16);
            foreach (Transform p in loose) { Vfx.I.Fireball(p.position, 1f, Amber); Bones.Shed(p, V(Mathf.Sign(p.position.x) * 4f, 1f, -5f)); }
            wounds.gameObject.SetActive(true);
            flames[2].gameObject.SetActive(false);      // one engine out: the rest work harder
            pods[2].Limp = true; pods[2].Droop = 16f;
            Vfx.I.Fireball(pods[2].T.position, 1.6f, Drive);
            Bones.Jolt(1.5f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            clock += dt;
            Around.Fade(backlight, CurrentZ - Z);
            for (int i = 0; i < 4; i++) { float k = thrust * (0.9f + 0.2f * Mathf.PerlinNoise(clock * 9f, i * 7f)); flames[i].localScale = V(Mathf.Lerp(0.6f, 1f, k), Mathf.Lerp(0.6f, 1f, k), Mathf.Max(0.01f, k)); }
            if (State == St.Dying) { Chain(); return; }
            CoreOpen = housing.Open(Core);
            for (int i = 0; i < 2; i++) doors[i].Aim = CoreOpen ? 122f : 0f;
            gun.Track(Tunnel.Ring(G.Player.Angle));

            bool ran = false;
            if (swing != null && !swing.Dead)
            {
                float k = swing.Reach;
                Vector3 at = swing.BallAt(0);
                ballAt = Vector3.Lerp(ballAt, at, k >= 1f ? 1f : 1f - Mathf.Exp(-dt * Mathf.Lerp(3f, 40f, k * k)));
                if (swing.Two) { ran = true; weightAt = Vector3.Lerp(weightAt, swing.BallAt(1), k >= 1f ? 1f : 1f - Mathf.Exp(-dt * Mathf.Lerp(3f, 40f, k * k))); }
            }
            else if (wrapped <= 0f) ballAt = Vector3.Lerp(ballAt, Rest, 1f - Mathf.Exp(-dt * 5f));
            if (!ran) weightAt = Vector3.Lerp(weightAt, WeightRest, 1f - Mathf.Exp(-dt * 4f));
            ball.position = ballAt;
            weight.position = weightAt;
            // It rolls the way it is flung.
            Vector3 went = ballAt - ballWas;
            ballWas = ballAt;
            if (dt > 0f) ball.GetChild(0).Rotate(Vector3.Cross(Vector3.forward, went).normalized, Mathf.Min(went.magnitude * 9f, 9f), Space.World);

            // The hull lies back against the pull and the engines swing over to hold it; before it lets go, it leans into the throw.
            bool pulling = swing != null && swing.Reach > 0.5f;
            float angle = Tunnel.AngleOf(ballAt), pull = pulling ? Mathf.Cos(angle) : 0f;
            lean.Tick(pulling ? pull * 7f : swing != null ? -way * 6f : wrapped > 0f ? 0f : 1.5f, 1f, 0.85f, dt);
            ship.Lean = V(pulling ? -3f + 3f * Mathf.Sin(angle) : 0f, 0f, lean.At + (Halved ? 3f : 0f));
            ship.Shift = V(-0.5f * pull, 0f, pulling ? 0.5f : 0f);
            for (int i = 0; i < 4; i++) if (!pods[i].Limp) pods[i].Aim = -pull * 15f;
            thrust = Mathf.MoveTowards(thrust, pulling ? 1.45f : 1f, dt * 1.5f);
            // The drum pays out and reels in; the fairlead runs round to where the chain goes.
            float reeling = swing != null ? (swing.Reach < 1f ? 520f : 120f) : wrapped > 0f && wrapped < 1f ? -520f : 0f;
            reel = Mathf.MoveTowards(reel, reeling, dt * 1400f);
            drum.Rotate(reel * dt, 0f, 0f, Space.Self);
            Vector3 off = ballAt - turret.position;
            lead.Tick(lead.At + Tunnel.Delta(lead.At, Mathf.Atan2(off.y, off.x)), 3.5f, 0.9f, dt);
            trolley.localRotation = Quaternion.Euler(0f, 0f, lead.At * Mathf.Rad2Deg);
            if (Halved && Random.value < dt * 12f) Vfx.I.Burn(wounds.GetChild(Random.Range(0, wounds.childCount)).position, 1f, Random.Range(0.2f, 0.9f));
            Chain();
        }

        void Chain()
        {
            Vector3 from = trolley.TransformPoint(V(3.5f, 0f, -0.3f)), top = jibEnd.position;
            Aim(shackle, from - ball.position);
            Aim(weightShackle, top - weight.position);
            if (snap >= 0f) foreach (Transform t in chain) t.gameObject.SetActive(false);
            else
            {
                Vector3 end = ball.position + shackle.forward * 2.9f;
                for (int i = 0; i < Links; i++) Link(chain[i], Hung(from, end, i / (float)Links), Hung(from, end, (i + 1f) / Links), i);
            }
            Vector3 low = weight.position + weightShackle.forward * 2.1f;
            for (int i = 0; i < strap.Length; i++)
            {
                strap[i].gameObject.SetActive(snap < 0f);
                Link(strap[i], Hung(top, low, i / (float)strap.Length), Hung(top, low, (i + 1f) / strap.Length), i);
            }
            for (int i = 0; i < Coils; i++) { bool on = wrapped * Coils > i + 0.5f; if (coils[i].gameObject.activeSelf != on) coils[i].gameObject.SetActive(on); }
        }

        static void Aim(Transform t, Vector3 way) { if (way.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(way); }

        /// <summary>A place along a chain that sags less the harder it is pulled.</summary>
        Vector3 Hung(Vector3 a, Vector3 b, float u)
        {
            float slack = Mathf.Lerp(1.6f, 0.2f, swing != null ? swing.Reach : wrapped);
            return Vector3.Lerp(a, b, u) + Vector3.down * (slack * 4f * u * (1f - u));
        }

        static void Link(Transform t, Vector3 a, Vector3 b, int i)
        {
            Vector3 d = b - a;
            t.position = (a + b) * 0.5f;
            if (d.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(0f, 0f, i * 90f);
            t.localScale = V(1f, 1f, d.magnitude);
        }

        /// <summary>The mass comes round once more, winding in, and shears through its own hull. The bow goes over, and the mass with it.</summary>
        protected override IEnumerator Die()
        {
            housing.Hide();
            wrapped = 0f;
            float a = Tunnel.AngleOf(ballAt - CentrePos), spin = way * 3f;
            Vector3 start = ballAt;
            ship.Breath = 0f; ship.Roll = 0f;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                float u = t / 1.9f;
                spin = way * Mathf.Lerp(3f, 13f, u);
                a += spin * Time.deltaTime;
                float r = Mathf.Lerp(R * 1.25f, 1.4f, u * u);
                Vector3 at = CentrePos + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r + 2.2f * u, -2.4f);
                ballAt = Vector3.Lerp(start, at, Mathf.Clamp01(t * 4f));
                ball.position = ballAt;
                ship.Lean = V(0f, 0f, Mathf.Cos(a) * 10f * u);
                wrapped = Mathf.Clamp01(u * 1.2f - 0.3f);
                if (Mathf.Repeat(t, 0.35f) < Time.deltaTime) AudioHub.I.Play(Sfx.Roll, 0.7f, 0.7f + u);
                yield return null;
            }
            snap = 0f;
            wrapped = 0f;
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.9f);
            Juice.I.HitStop(0.1f);
            Juice.I.Flash(Amber, 0.35f);
            Vector3 hit = CentrePos + new Vector3(0f, R * 0.3f, -1f);
            Effects.I.Burst(hit, Amber, 3f, 26);
            Vfx.I.Fireball(hit, 3f, Amber);
            Effects.I.Debris(hit, new Color(0.4f, 0.15f, 0.12f), 14);
            thrust = 0f;
            ship.Limp = true;
            // The bow breaks off where it was struck and goes over; the mass flies past you.
            Vector3 fly = new Vector3(way * 9f, 7f, -13f), pivot = V(0f, R * 0.3f, 0f), drop = Vector3.zero;
            Quaternion stood = fore.localRotation;
            float burst = 0f;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                snap = t;
                Quaternion turn = Quaternion.Euler(-20f * t, 0f, -way * 95f * Mathf.Min(1f, t * t / 2.2f));
                if (t > 0.9f) drop += Vector3.down * (24f * (t - 0.9f) * Time.deltaTime);
                fore.localRotation = turn * stood;
                fore.localPosition = pivot - turn * pivot + drop + V(-way * 1.2f * t, 0.4f * t, 0f);
                fly.y -= 12f * Time.deltaTime;
                ball.position += fly * Time.deltaTime;
                ball.Rotate(200f * Time.deltaTime, 90f * Time.deltaTime, 0f, Space.World);
                weight.position += Vector3.down * (3f + 14f * t) * Time.deltaTime;
                ship.Lean = V(10f * t, 0f, way * 12f * t);
                ship.Shift = V(0f, -1.6f * t * t, t);
                if ((burst -= Time.deltaTime) <= 0f) { burst = 0.16f; Vfx.I.Fireball(aft.TransformPoint(V(Random.Range(-2.5f, 2.5f), 1f, Random.Range(-6f, 2f))), Random.Range(0.7f, 1.5f), Amber); }
                yield return null;
            }
            Blast(5f);
        }
    }

    /// <summary>The mass (and, later, the counterweight opposite it) going round the ring, lap after lap. It is wound in at the end.</summary>
    public sealed class DemolitionMass : Standing
    {
        const float Big = 0.3f, Small = 0.22f, WindIn = 0.8f;
        float first, way, total;
        float[] laps;
        bool two, winds;
        float deep;
        MeshRenderer[] marks;
        int lap;

        public bool Two => two;
        /// <summary>0 at the mast, 1 out on the ring.</summary>
        public float Reach => Tunnel.EaseInOut(Warned01) * (1f - Left01);

        public static DemolitionMass Create(Transform parent, float first, float way, float[] laps, float warn, bool two, bool winds)
        {
            float total = 0f;
            foreach (float r in laps) total += Tunnel.TwoPi / r;
            DemolitionMass k = New<DemolitionMass>(parent, "Demolition Mass", warn, total, true);
            k.first = first; k.way = way; k.laps = laps; k.total = total; k.two = two; k.winds = winds;
            k.deep = 15f;
            k.marks = new MeshRenderer[two ? 2 : 1];
            for (int i = 0; i < k.marks.Length; i++) k.marks[i] = Mark(k.transform, first + i * Mathf.PI, i == 0 ? Big : Small);
            return k;
        }

        /// <summary>It creeps the first moment of its first lap, then each lap runs at its own rate, the change smoothed.</summary>
        float AngleAt(float at)
        {
            float t = at - WarnTime, a = first;
            if (t <= 0f) return a - way * 0.25f * Mathf.Sin(Mathf.Clamp01(at / WarnTime) * Mathf.PI);        // drawn back
            foreach (float r in laps)
            {
                float lasts = Tunnel.TwoPi / r;
                a += way * r * Mathf.Min(t, lasts);
                t -= lasts;
                if (t <= 0f) break;
            }
            return a;
        }

        float OutAt(float at)
        {
            float left = LiveTo - at;
            return winds && left < WindIn ? Mathf.Lerp(0.6f, 1f, Tunnel.EaseOut(Mathf.Clamp01(left / WindIn))) : 1f;
        }

        public Vector3 BallAt(int i)
        {
            float a = AngleAt(Age) + i * Mathf.PI, k = Reach, r = OutAt(Age);
            float z = Mathf.Lerp(deep, 0f, k) + (1f - r) / 0.4f * 12f;
            return Tunnel.Ring(a) * (Mathf.Lerp(0.7f, 1f, k) * r) + new Vector3(0f, 0f, z);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = OutAt(at);
            if (r < 0.8f) return false;
            for (int i = 0; i < (two ? 2 : 1); i++)
            {
                float a = AngleAt(at) + i * Mathf.PI;
                if ((p - new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r).magnitude < (i == 0 ? Big : Small) + hull) return true;
            }
            return false;
        }

        // It sweeps the whole ring, so there is no angle to wait at: keep away round the other side of it.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.3f));
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo - 0.2f || Age < WarnTime * 0.4f) return float.NaN;
            float round = two ? Mathf.PI : Tunnel.TwoPi, past = Mathf.Repeat(angle - AngleAt(Mathf.Max(Age, WarnTime) + 0.12f), round);
            return angle + Mathf.Clamp(round * 0.5f - past, -1.2f, 1.2f);
        }

        protected override void Draw(float dt)
        {
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
            float t = Age - WarnTime;
            for (int i = 0; i < lap && i < laps.Length; i++) t -= Tunnel.TwoPi / laps[i];
            if (lap >= laps.Length || t < 0f || Age < WarnTime) return;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.45f + 0.2f * lap);        // a rush of air for each lap, higher as it quickens
            lap++;
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f); Juice.I.Shake(0.2f); }
    }

    /// <summary>
    /// Stage 6, THE LATTICE: eleven wedge-hulled attack drones and a larger lead drone, locked in formation and strung together with heavy
    /// conducting cable. Two of them glow; a moment later current jumps from one to the other, down onto the ring and straight across it.
    /// A glowing drone can be shot, and burns out for good, and hurts the one it was linked to. Now and then all but one discharge
    /// together: only its place on the ring is safe. The last one left is the lead drone. When that is burnt out too it couples up what is
    /// left of them: Lattice.Second.cs (RSG-T313).
    /// </summary>
    public sealed partial class Lattice : KitBoss
    {
        const int Rim = 11, Sag = 6;
        static readonly Color Steel = new Color(1f, 1.1f, 1.3f), Dark = new Color(0.12f, 0.13f, 0.16f), Spark = new Color(1f, 0.55f, 0.22f), Current = new Color(1f, 0.2f, 0.03f);

        /// <summary>Open while it glows.</summary>
        sealed class Glowing : Lock
        {
            public readonly Dictionary<Part, float> Left = new Dictionary<Part, float>();
            public override bool Open(Part p) => Left.TryGetValue(p, out float t) && t > 0f;
            public override void Tick(float dt, KitBoss boss) { foreach (Part p in Parts) if (Left.TryGetValue(p, out float t)) Left[p] = t - dt; }
            public void Show(Part p, float seconds) => Left[p] = seconds;
        }

        readonly Part[] drones = new Part[Rim];
        readonly Transform[] husks = new Transform[Rim];
        readonly Craft[] crafts = new Craft[Rim];
        readonly Skeleton.Spring[] kick = new Skeleton.Spring[Rim];
        readonly float[] outs = new float[Rim];
        readonly List<(int a, int b)> ropes = new List<(int, int)>();
        readonly List<MeshRenderer> cable = new List<MeshRenderer>();
        Craft lead;
        Skeleton.Float leadBody;
        Skeleton.Spring bank;
        Transform backlight;
        Material cold, hot;
        Glowing line;
        float slack, turning, rate, charged;
        readonly int[] partner = new int[Rim];
        int round, lastA = -1;
        bool cut;

        protected override float Uptime => 0.37f;
        protected override float Grade => 0.45f;

        /// <summary>One drone: its hull, the four fins that fold along it, and the emitter at its nose.</summary>
        sealed class Craft
        {
            public Transform T, Nose, Tail;
            public readonly Skeleton.Hinge[] Fins = new Skeleton.Hinge[4];
            /// <summary>0 with the fins folded, 1 spread to take the charge.</summary>
            public void Spread(float k) { foreach (Skeleton.Hinge f in Fins) if (f != null && !f.Limp) f.Aim = Mathf.Lerp(0f, 62f, k); }
        }

        protected override void Build()
        {
            Body.Radius = R * 0.3f;
            line = new Glowing();
            backlight = Around.Backlight(NewNode("Light"), new Color(0.42f, 0.58f, 0.9f), 0.5f, R * 3.8f);
            for (int i = 0; i < Rim; i++)
            {
                float a = Mathf.PI * 0.5f + i * Tunnel.TwoPi / Rim;
                outs[i] = i % 3 == 0 ? 1.02f : i % 3 == 1 ? 0.66f : 0.88f;
                Part p = drones[i] = WeakPoint("Drone " + (i + 1), a, 0.28f, 7, Current, outs[i], -1.2f + 1.2f * (i % 2));
                p.Form = 1;
                crafts[i] = Drone(p.T, 1f, false);
                Lamp(p.T, Eye(0.8f), p.T.InverseTransformPoint(crafts[i].Nose.position));
                Guard(line, p);
                // What is left when it has burnt out: the same drone, black, a fin gone and the rest hanging.
                husks[i] = NewNode("Husk");
                burnt[i] = Drone(husks[i], 1f, true);
                husks[i].gameObject.SetActive(false);
                ropes.Add((i, (i + 1) % Rim));
            }
            foreach (int i in new[] { 0, 2, 4, 6, 8, 9 }) ropes.Add((i, -1));
            ropes.Add((1, 5)); ropes.Add((3, 8)); ropes.Add((7, 10));
            Heart("Lead Drone", 26, new Color(0.55f, 0.85f, 1f), R * 0.17f, -1.6f);
            lead = Drone(Core.T, 1.55f, false);
            Lamp(Core.T, Eye(1.25f), Core.T.InverseTransformPoint(lead.Nose.position));
            leadBody = Bones.Hang(lead.T, 1.1f, 0.8f);
            leadBody.Breath = 0.06f; leadBody.Roll = 0.5f;
            Guard(line, Core);
            cold = Drydock.Paint(new Color(0.5f, 0.24f, 0.13f), 0.16f);
            hot = Look.Glow(Spark, 1.3f);
            // Ribbed conductor, a metre long, with a clamp at the joint.
            Mesh lay = Foundry.Lathe("lattice cable", 8, new Vector2(-0.52f, 0f), new Vector2(-0.52f, 0.19f), new Vector2(-0.4f, 0.19f), new Vector2(-0.4f, 0.12f), new Vector2(-0.06f, 0.12f), new Vector2(0f, 0.15f), new Vector2(0.06f, 0.12f), new Vector2(0.52f, 0.12f), new Vector2(0.52f, 0f));
            for (int i = 0; i < ropes.Count * Sag; i++) cable.Add(MeshKit.Child(transform, "Cable", lay, cold, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>());
            BuildCrawler();
        }

        /// <summary>
        /// A wedge-hulled attack drone, nose out at the ring and leaning towards you so its deck shows (a weak point's +y points at the
        /// middle). Two engines, a cable reel at its tail, four fins that fold flat along it, and a two-pronged emitter for a nose.
        /// </summary>
        Craft Drone(Transform on, float size, bool burnt)
        {
            Color hide = burnt ? new Color(0.13f, 0.12f, 0.13f) : Steel, iron = burnt ? new Color(0.1f, 0.1f, 0.11f) : new Color(0.7f, 0.76f, 0.9f);
            Material plate = Drydock.Paint(burnt ? new Color(0.055f, 0.05f, 0.052f) : new Color(0.4f, 0.47f, 0.62f), burnt ? 0.05f : 0.2f), dark = Drydock.Paint(burnt ? new Color(0.05f, 0.052f, 0.06f) : new Color(0.13f, 0.15f, 0.2f)), mark = Drydock.Paint(burnt ? new Color(0.08f, 0.05f, 0.04f) : new Color(0.9f, 0.34f, 0.1f), burnt ? 0.05f : 0.35f);
            var c = new Craft();
            var burns = new List<Transform>();
            Transform t = c.T = Drydock.Node(on, "Drone", new Vector3(0f, 0.35f, 0f) * size);
            t.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.84f, -0.54f), Vector3.back);
            t.localScale = Vector3.one * size;
            // The wedge: broad and thin at the back, running down to a blunt nose, with a raised spine.
            Drydock.Hull(t, "Wedge", plate, Vector3.zero, Vector3.zero, Drydock.Rib(-1.35f, 1.5f, 0.34f, 0.1f), Drydock.Rib(-0.95f, 1.95f, 0.5f, 0.14f), Drydock.Rib(0.5f, 1.1f, 0.44f, 0.14f), Drydock.Rib(1.35f, 0.46f, 0.26f, 0.08f));
            Drydock.Part("SpaceExcalibur_Armor_02", hide).Fill(1.05f, 0.5f, 2.1f).Put(t, new Vector3(0f, 0.24f, -0.3f));
            Drydock.Hull(t, "Spine", mark, new Vector3(0f, 0.5f, -0.2f), new Vector3(8f, 0f, 0f), Drydock.Rib(-0.7f, 0.26f, 0.16f, 0.05f), Drydock.Rib(0.6f, 0.14f, 0.1f, 0.03f));
            for (int k = -1; k <= 1; k += 2)
            {
                bool left = k < 0;
                Drydock.Part("StarSparrow_Thruster", iron).Fill(0.6f, 0.6f, 0.95f).Mirror(left).Put(t, new Vector3(k * 0.55f, 0.12f, -1.35f));
                if (!burnt)
                {
                    burns.Add(Drydock.Flame(t, 0.2f, 1.1f, new Color(0.3f, 0.6f, 1f), new Vector3(k * 0.55f, 0.12f, -1.75f)));
                    // Running lights down the edge of the wedge, and a lit panel beside the spine.
                    MeshKit.Child(t, "Edge Light", MeshKit.Box(new Vector3(0.07f, 0.07f, 1.35f)), Look.Glow(new Color(0.45f, 0.75f, 1f), 1.3f), new Vector3(k * 0.79f, 0.17f, -0.22f), new Vector3(0f, k * -16f, 0f));
                    for (int n = 0; n < 3; n++) MeshKit.Child(t, "Lit Panel", MeshKit.Box(new Vector3(0.16f, 0.05f, 0.2f)), Look.Glow(new Color(0.6f, 0.85f, 1f), 1f), new Vector3(k * 0.32f, 0.5f - 0.03f * n, -0.75f + 0.42f * n), Vector3.zero);
                }
                Drydock.Hull(t, "Cheek", dark, new Vector3(k * 0.62f, 0.16f, 0.35f), new Vector3(0f, k * -20f, 0f), Drydock.Rib(-0.6f, 0.22f, 0.34f, 0.06f), Drydock.Rib(0.7f, 0.12f, 0.2f, 0.04f));
                // The emitter: a prong each side of the lamp.
                MeshKit.Child(t, "Prong", Foundry.Rod("lattice prong" + k, 5, 0.12f, 0.04f, new Vector3(k * 0.2f, 0f, 1.1f), new Vector3(k * 0.42f, 0.04f, 1.5f), new Vector3(k * 0.4f, 0.04f, 1.95f), new Vector3(k * 0.2f, 0.04f, 2.2f)), Drydock.Paint(iron * 0.8f), Vector3.zero, Vector3.zero);
            }
            Drydock.Part("Storage_Hinge", iron).Fill(0.8f, 0.36f, 0.4f).Put(t, new Vector3(0f, 0.1f, -1.6f));
            c.Nose = Drydock.Node(t, "Nose", new Vector3(0f, 0.08f, 1.7f));
            c.Tail = Drydock.Node(t, "Tail", new Vector3(0f, 0.1f, -1.75f));
            if (burnt)
            {
                Transform h = Drydock.Node(t, "Embers", new Vector3(0f, 0.42f, 0f));
                for (int k = 0; k < 4; k++) MeshKit.Child(h, "Ember", MeshKit.Box(new Vector3(0.62f - 0.1f * k, 0.09f, 0.08f)), Look.Glow(new Color(1f, 0.25f, 0.06f), 1.3f), new Vector3(0.24f * (k % 2 * 2 - 1), 0.12f - 0.04f * k, -0.6f + 0.42f * k), new Vector3(0f, 47f * k, 12f));
                t.localRotation *= Quaternion.Euler(Random.Range(-24f, 18f), 0f, Random.Range(-38f, 38f));
            }
            var fins = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                if (burnt && i == 1) continue;
                int k = i % 2 * 2 - 1;
                bool high = i < 2;
                // Hinged at its leading root: folded it lies back along the hull; open it stands out square.
                fins[i] = Drydock.Node(t, "Fin", new Vector3(k * (high ? 0.72f : 0.6f), high ? 0.16f : -0.14f, high ? 0f : -0.5f));
                fins[i].localRotation = Quaternion.Euler(0f, 0f, k * (high ? 18f : -28f)) * Quaternion.Euler(0f, k * 172f, 0f);
                float l = high ? 1.55f : 1.1f;
                Drydock.Hull(fins[i], "Blade", high ? plate : dark, new Vector3(0f, 0f, 0f), Vector3.zero, Drydock.Rib(-0.12f, 0.62f, 0.14f, 0.03f), Drydock.Rib(l * 0.7f, 0.42f, 0.09f, 0.02f), Drydock.Rib(l, 0.14f, 0.04f, 0.01f));
                Drydock.Hull(fins[i], "Edge", mark, new Vector3(0f, 0f, l * 0.72f), Vector3.zero, Drydock.Rib(-0.1f, 0.44f, 0.11f, 0.02f), Drydock.Rib(0.1f, 0.38f, 0.1f, 0.02f));
                Drydock.Part("Storage_Hinge", iron).Fill(0.24f, 0.3f, 0.34f).Put(fins[i]);
                Kitbash.Join(fins[i]);
                if (!burnt) c.Fins[i] = Bones.Bend(fins[i], Vector3.up * -k, -4f, 74f, 2.6f, 0.62f);
                else fins[i].localRotation *= Quaternion.Euler(0f, -k * 24f * i, 0f);
            }
            var keep = new List<Transform>(burns) { c.Nose, c.Tail };
            foreach (Transform f in fins) if (f != null) keep.Add(f);
            Kitbash.Join(t, keep.ToArray());
            return c;
        }

        /// <summary>A drone's charge: a hot bead between two bars, caught in the prongs of its nose.</summary>
        static Mesh Eye(float r)
        {
            var s = new Sculpt();
            s.Lump(Vector3.zero, new Vector3(r * 0.4f, r * 0.56f, r * 0.34f), Quaternion.identity, 0f, 8, 5);
            for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * r * 0.66f, 0f, 0f), new Vector3(r * 0.14f, r * 1.1f, 0.18f), Forge.Turn(k * 10f));
            return s.Done("eye");
        }

        Vector3 At(int i) => i < 0 ? CentrePos + new Vector3(0f, 0f, -0.8f) : PartPos(drones[i]);
        /// <summary>Where the current leaves it: its nose, or what is left of it.</summary>
        Vector3 Nose(int i) => i < 0 ? lead.Nose.position : At(i) + Quaternion.Euler(0f, 0f, AngleOf(i) * Mathf.Rad2Deg + 90f) * new Vector3(0f, -1.05f, -0.95f);
        float AngleOf(int i) => drones[i].WorldAngle(Spin);
        List<int> Up() { var l = new List<int>(); for (int i = 0; i < Rim; i++) if (drones[i].Alive) l.Add(i); return l; }

        protected override IEnumerator Round()
        {
            round++;
            List<int> up = Up();
            if (up.Count == 0) { yield return HeartAlone(); yield break; }
            if (up.Count >= 4 && round % 5 == 4) { yield return Everyone(up); yield break; }
            // One near you, so it can be shot, and one anywhere else; two pairs at once when it is halved.
            var wires = new List<int[]>();
            for (int w = 0; w < (Halved && up.Count >= 4 ? 2 : 1); w++)
            {
                int a = Pick(up, w == 0), b = Pick(up, false);
                if (a < 0) break;
                if (b < 0) b = Dead(a);
                wires.Add(new[] { a, b });
            }
            float warn = Halved ? 1.45f : 1.75f;
            foreach (int[] w in wires)
            {
                foreach (int i in w) if (drones[i].Alive) line.Show(drones[i], warn + 0.75f);
                partner[w[0]] = w[1]; partner[w[1]] = w[0];
                G.AddHazard(LatticeArc.Across(G.HazardRoot, Nose(w[0]), Nose(w[1]), AngleOf(w[0]), AngleOf(w[1]), warn, 0.45f, Spark));
                AudioHub.I.Play(Sfx.Ping, 0.7f, 0.5f);
                AudioHub.I.Play(Sfx.Ping, 0.7f, 0.55f);
                yield return Wait(0.12f);
            }
            charged = warn;
            yield return Wait(warn);
            Recoil();
            yield return Wait(0.6f);
            // The formation turns over between discharges.
            turning = round % 2 == 0 ? 0.55f : -0.75f;
            if (round % 2 == 0) yield return AimedBurst(() => CentrePos, Halved ? 3 : 2, 0.15f, 14f);
            yield return Wait(0.5f);
            while (turning != 0f) yield return null;
        }

        /// <summary>The discharge throws every drone that made it back towards the middle.</summary>
        void Recoil() { for (int i = 0; i < Rim; i++) if (drones[i].Alive && line.Open(drones[i])) kick[i].Speed -= 1.6f; }

        int Pick(List<int> up, bool near)
        {
            if (up.Count == 0) return -1;
            int best = up[Random.Range(0, up.Count)];
            if (near)
            {
                float d = 9f;
                foreach (int i in up) { float off = Mathf.Abs(Tunnel.Delta(AngleOf(i), G.Player.Angle)) + (i == lastA ? 0.7f : 0f); if (off < d) { d = off; best = i; } }
                lastA = best;
            }
            up.Remove(best);
            return best;
        }

        /// <summary>A burnt-out one still takes the current, well away round the ring from the first.</summary>
        int Dead(int from) => (from + 4 + Random.Range(0, 4)) % Rim;

        /// <summary>All of them glow but one, and the current runs right round the ring; that one's place is safe.</summary>
        IEnumerator Everyone(List<int> up)
        {
            Warn();
            int quiet = up[0];
            float far = -1f;
            foreach (int i in up) { float d = Mathf.Abs(Tunnel.Delta(AngleOf(i), G.Player.Angle)); if (d < 2.2f && d > far) { far = d; quiet = i; } }
            const float warn = 2.2f;
            foreach (int i in up) { partner[i] = i; if (i != quiet) line.Show(drones[i], warn + 0.7f); }
            var from = new List<Vector3>();
            for (int i = 0; i < Rim; i++) if (i != quiet) from.Add(Nose(i));
            for (int k = 0; k < 6; k++) AudioHub.I.Play(Sfx.Ping, 0.3f, 0.42f + 0.03f * k);
            G.AddHazard(LatticeArc.Round(G.HazardRoot, from, AngleOf(quiet), 0.42f, warn, 0.5f, Spark));
            charged = warn;
            yield return Wait(warn);
            Recoil();
            leadBody.Kick(new Vector3(0f, 0f, 5f), new Vector3(-50f, 0f, 0f));
            yield return Wait(0.9f);
            turning = 0.9f;
            while (turning != 0f) yield return null;
        }

        /// <summary>The last one: it discharges through the dead drones in turn, and glows as it does.</summary>
        IEnumerator HeartAlone()
        {
            int a = 0;
            float d = 9f;
            for (int i = 0; i < Rim; i++) { float off = Mathf.Abs(Tunnel.Delta(AngleOf(i), G.Player.Angle)); if (off < d) { d = off; a = i; } }
            const float warn = 1.3f;
            line.Show(Core, warn + 1.2f);
            charged = warn;
            int b = Dead(a), c = Dead(a);
            AudioHub.I.Play(Sfx.Ping, 0.8f, 0.5f);
            G.AddHazard(LatticeArc.Across(G.HazardRoot, Nose(-1), Nose(b), AngleOf(a), AngleOf(b), warn, 0.4f, Spark));
            yield return Wait(0.35f);
            G.AddHazard(LatticeArc.Across(G.HazardRoot, Nose(-1), Nose(c), AngleOf(c), AngleOf((c + 3) % Rim), warn, 0.4f, Spark));
            yield return Wait(warn - 0.35f);
            leadBody.Kick(new Vector3(0f, 0f, 5f), new Vector3(-60f, 0f, 0f));
            yield return Wait(1.15f);
            turning = 0.7f;
            while (turning != 0f) yield return null;
        }

        protected override void OnPartDestroyed(Part p)
        {
            int i = Array.IndexOf(drones, p);
            if (i < 0) { Uncouple(p); return; }
            husks[i].gameObject.SetActive(true);
            // Its charge has nowhere to go but back: the drone on the other end takes most of it.
            Part other = drones[partner[i]];
            if (other != p && other.Alive && line.Open(other)) { Effects.I.Sparks(PartPos(other), Spark, 14); Strike(other, 0.65f); }
            Effects.I.Sparkle(PartPos(p), p.Color, 16);
            AudioHub.I.Play(Sfx.Flick, 0.9f, 0.5f);
        }

        protected override void OnHalved()
        {
            // The conductors have run too hot: they stay scorched, and spit.
            cold = Drydock.Paint(new Color(0.34f, 0.1f, 0.05f), 0.25f);
            foreach (MeshRenderer m in cable) m.sharedMaterial = cold;
            Bones.Jolt(1f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (Form == 2) { PoseCrawler(dt); return; }
            charged = Mathf.Max(0f, charged - dt);
            if (State != St.Dying)
            {
                // The formation turns as one: up to speed, round, and stopped dead on its mark, every drone banked into it.
                float left = Mathf.Abs(turning), most = Mathf.Min(1.4f, Mathf.Sqrt(2f * 5f * left));
                rate = left < 0.004f ? 0f : Mathf.MoveTowards(rate, Mathf.Sign(turning) * Mathf.Max(0.08f, most), 7f * dt);
                float step = Mathf.Clamp(rate * dt, -left, left);
                if (left < 0.004f) { step = turning; turning = 0f; } else turning -= step;
                Spin += step;
                CoreOpen = line.Open(Core);
                bank.Tick(rate * 30f, 1.6f, 0.75f, dt);
                lead.Spread(CoreOpen ? 1f : 0.12f);
                leadBody.Lean = new Vector3(0f, 0f, bank.At * 0.5f);
            }
            for (int i = 0; i < Rim; i++)
            {
                bool lit = line.Open(drones[i]);
                // It draws in while the charge builds, and spreads its fins to hold it.
                kick[i].Tick(lit && charged > 0f ? -0.05f : 0f, 1.5f, 0.75f, dt);
                drones[i].RadiusScale = outs[i] + Mathf.Clamp(kick[i].At, -0.16f, 0.06f);
                crafts[i].Spread(lit ? 1f : 0f);
                crafts[i].T.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.84f, -0.54f), Vector3.back) * Quaternion.Euler(lit ? 8f : 0f, 0f, bank.At);
                if (!cut) { husks[i].position = At(i); husks[i].rotation = Quaternion.Euler(0f, 0f, AngleOf(i) * Mathf.Rad2Deg + 90f - bank.At); }
            }
            int n = 0;
            foreach ((int a, int b) in ropes)
            {
                Vector3 p = End(a), q = End(b);
                // Live between two that are charging; the weight of it takes up as the formation swings.
                bool live = State != St.Dying && charged > 0f && (a < 0 || line.Open(drones[a])) && (b < 0 ? line.Open(Core) || line.Open(drones[a]) : line.Open(drones[b]));
                float sag = 0.35f + 0.07f * (q - p).magnitude + slack;
                Vector3 way = Vector3.down * sag + Vector3.right * (bank.At * 0.02f);
                for (int k = 0; k < Sag; k++)
                {
                    float u = k / (float)Sag, v = (k + 1f) / Sag;
                    Vector3 c = Vector3.Lerp(p, q, u) + way * (4f * u * (1f - u)), d = Vector3.Lerp(p, q, v) + way * (4f * v * (1f - v));
                    MeshRenderer m = cable[n++];
                    Material want = live ? hot : cold;
                    if (m.sharedMaterial != want) m.sharedMaterial = want;
                    Transform t = m.transform;
                    t.position = (c + d) * 0.5f;
                    if ((d - c).sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d - c);
                    t.localScale = new Vector3(1f, 1f, (d - c).magnitude);
                }
            }
            if (Halved && Random.value < dt * 2.5f) Effects.I.Sparks(cable[Random.Range(0, cable.Count)].transform.position, Spark, 3);
        }

        /// <summary>Where a cable is made fast: a drone's tail, or under the lead drone.</summary>
        Vector3 End(int i)
        {
            if (i < 0) return Core.T.position + Vector3.forward * 1.1f;
            Vector3 tail = new Vector3(0f, 1.8f, 0.95f);
            return cut ? husks[i].TransformPoint(tail) : At(i) + Quaternion.Euler(0f, 0f, AngleOf(i) * Mathf.Rad2Deg + 90f) * tail;
        }

        /// <summary>Every emitter relights and flickers in unison, faster and faster; then all go dark, the cables go slack and the formation
        /// falls apart, each drone rolling off on its own dead weight.</summary>
        protected override IEnumerator Die()
        {
            if (Form == 2) { yield return DieCrawling(); yield break; }
            var lamps = new MeshRenderer[Rim + 1];
            for (int i = 0; i <= Rim; i++)
            {
                Transform on = i < Rim ? husks[i] : Core.T;
                on.gameObject.SetActive(true);
                lamps[i] = MeshKit.Child(on, "Last Lamp", Eye(i < Rim ? 0.8f : 1.25f), Look.Glow(Color.white, 2f), i < Rim ? new Vector3(0f, -1.05f, -0.95f) : Core.T.InverseTransformPoint(lead.Nose.position) + Vector3.back * 0.1f, Vector3.zero).GetComponent<MeshRenderer>();
            }
            int step = 0;
            for (float t = 0f, next = 0f; t < 2.6f; t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next = t + Mathf.Lerp(0.3f, 0.06f, t / 2.2f);
                    step++;
                    AudioHub.I.Play(Sfx.Ping, 0.45f, 0.4f + 0.03f * step);
                    lead.Spread(step % 2);
                    for (int i = 0; i <= Rim; i++) lamps[i].sharedMaterial = step % 2 == 0 ? Look.Glow(Current, 2.4f) : Look.Lit(Dark);
                }
                yield return null;
            }
            // The current stops.
            AudioHub.I.Play(Sfx.Hit, 1f, 0.35f);
            AudioHub.I.Play(Sfx.Flick, 1f, 0.4f);
            Juice.I.Shake(0.4f);
            foreach (Skeleton.Hinge f in lead.Fins) { f.Limp = true; f.Droop = 20f; }
            foreach (MeshRenderer m in lamps) m.sharedMaterial = Look.Lit(new Color(0.1f, 0.1f, 0.12f));
            yield return Wait(0.55f);
            cut = true;
            for (float t = 0f; t < 1.8f; t += Time.deltaTime)
            {
                slack = 5f * t;
                for (int i = 0; i < Rim; i++)
                {
                    float late = Mathf.Max(0f, t - 0.09f * (i * 4 % Rim));
                    husks[i].position += new Vector3((i % 2 * 2 - 1) * 2.5f * Mathf.Min(1f, late * 3f), -26f * late, 2f * late) * Time.deltaTime;
                    husks[i].Rotate((40f + 9f * i) * late * Time.deltaTime * 2f, 0f, (i % 2 == 0 ? 130f : -150f) * late * Time.deltaTime);
                }
                if (Random.value < 0.2f) Effects.I.Sparks(husks[Random.Range(0, Rim)].position, Spark, 2);
                Core.T.localPosition += Vector3.down * (22f * Mathf.Max(0f, t - 0.4f) * Time.deltaTime);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.4f, 0.5f);
        }
    }

    /// <summary>
    /// A discharge: current from one drone down to the ring, across it to another place, and up to the drone there;
    /// or round nearly the whole ring at once. It threads the way first. A roll goes through it.
    /// </summary>
    public sealed class LatticeArc : Standing
    {
        const float Thick = 0.07f, Foot = 0.2f;
        sealed class Line { public Vector3[] P; public Transform[] L; public int Full; }

        readonly List<Line> lines = new List<Line>();
        readonly List<Vector2> deadly = new List<Vector2>();        // the path across the ring, in radii
        readonly List<Vector2> feet = new List<Vector2>();
        readonly List<MeshRenderer> marks = new List<MeshRenderer>();
        Color color;
        float gapAt, gap, reroll;

        public static LatticeArc Across(Transform parent, Vector3 a, Vector3 b, float at, float to, float warn, float hold, Color color)
        {
            LatticeArc w = New<LatticeArc>(parent, "Lattice Arc", warn, hold, false);
            w.color = color;
            Vector3 p = Tunnel.Ring(at), q = Tunnel.Ring(to);
            w.deadly.Add(p / Tunnel.RingRadius); w.deadly.Add(q / Tunnel.RingRadius);
            w.feet.AddRange(w.deadly);
            w.String(a, p); w.String(p, q); w.String(q, b);
            foreach (float f in new[] { at, to }) w.marks.Add(Mark(w.transform, f, Foot));
            w.Draw(0f);
            return w;
        }

        public static LatticeArc Round(Transform parent, List<Vector3> from, float gapAt, float gap, float warn, float hold, Color color)
        {
            LatticeArc w = New<LatticeArc>(parent, "Lattice Arc", warn, hold, false);
            w.color = color; w.gapAt = gapAt; w.gap = gap;
            const int n = 40;
            for (int i = 0; i < n; i++)
            {
                float a = gapAt + gap + (Tunnel.TwoPi - 2f * gap) * i / n, b = gapAt + gap + (Tunnel.TwoPi - 2f * gap) * (i + 1) / n;
                w.String(Tunnel.Ring(a), Tunnel.Ring(b));
                if (i % 5 == 2) w.marks.Add(Mark(w.transform, a, Foot));
            }
            foreach (Vector3 v in from) { float a = Tunnel.AngleOf(v); if (Mathf.Abs(Tunnel.Delta(a, gapAt)) > gap) w.String(v, Tunnel.Ring(a)); }
            w.Draw(0f);
            return w;
        }

        void String(Vector3 a, Vector3 b)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 1.7f));
            var l = new Line { P = new Vector3[n + 1], L = new Transform[n] };
            for (int i = 0; i <= n; i++) l.P[i] = Vector3.Lerp(a, b, i / (float)n);
            for (int i = 0; i < n; i++) l.L[i] = Blaze.Beam(transform, "Bolt", lines.Count % 2 == 0 ? color : Color.Lerp(color, Color.white, 0.6f));
            lines.Add(l);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (gap > 0f) return Mathf.Abs(p.magnitude - 1f) < 0.25f && Mathf.Abs(Tunnel.Delta(gapAt, Mathf.Atan2(p.y, p.x))) > gap;
            foreach (Vector2 f in feet) if ((p - f).magnitude < Foot + hull) return true;
            for (int i = 1; i < deadly.Count; i++) if (Tunnel.SegmentDistance(deadly[i - 1], deadly[i], p) < Thick + hull) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
            reroll -= dt;
            if (reroll > 0f) return;
            reroll = 0.045f;
            // A thread that flickers along the way in the second half of the warning, then the bolt.
            float width = Live ? 0.42f : Age < WarnTime && Warned01 > 0.35f && Blink ? 0.06f : 0f, loose = Live ? 0.55f : 0.12f;
            foreach (Line l in lines)
            {
                Vector3 from = l.P[0];
                for (int i = 0; i < l.L.Length; i++)
                {
                    Vector3 to = l.P[i + 1] + (i + 1 < l.L.Length ? Random.insideUnitSphere * loose : Vector3.zero), d = to - from;
                    if (l.L[i].gameObject.activeSelf != width > 0f) l.L[i].gameObject.SetActive(width > 0f);
                    l.L[i].localPosition = from;
                    if (d.sqrMagnitude > 1e-4f) l.L[i].localRotation = Quaternion.LookRotation(d, Vector3.back);
                    float w = width * Random.Range(0.6f, 1.3f);
                    l.L[i].localScale = new Vector3(w * 0.5f, w * 0.5f, d.magnitude * 1.2f);
                    from = to;
                }
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.45f, 2.1f); Juice.I.Shake(0.22f); Juice.I.Flash(color, 0.12f); }
    }
}
