using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of stages 12 to 15, the first half of act 2 (RSG-T126), built on the kit.

    /// <summary>Meshes made once and shared by name (<see cref="Act01A.Weld"/>) must outlive the hazard that borrowed them.</summary>
    static class Borrowed
    {
        /// <summary>Let go of them before what is left under root is destroyed with it.</summary>
        public static void Return(GameObject root)
        {
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == f.name) f.sharedMesh = null;
        }
    }

    /// <summary>Something let go of by a boss, that leaves by itself.</summary>
    public sealed class Drifter : MonoBehaviour
    {
        Vector3 vel, push, spin;
        float left;
        public static void Loose(Transform t, Transform on, Vector3 vel, Vector3 push, Vector3 spin, float life)
        {
            t.SetParent(on, true);
            var d = t.gameObject.AddComponent<Drifter>();
            d.vel = vel; d.push = push; d.spin = spin; d.left = life;
        }
        void Update()
        {
            float dt = Time.deltaTime;
            vel += push * dt;
            transform.position += vel * dt;
            transform.Rotate(spin * dt, Space.World);
            if ((left -= dt) <= 0f || transform.position.z < Tunnel.CameraZ - 4f) Destroy(gameObject);
        }
        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>What this act's machines are fitted with: jointed nodes, bent armour, owned hulls.</summary>
    static class SiegeYard
    {
        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Transform Node(Transform on, string name, Vector3 at, Vector3 degrees = default)
        {
            Transform t = Smith.Node(on, name, at);
            t.localRotation = Quaternion.Euler(degrees);
            return t;
        }

        public static Transform Node(Transform on, string name, Vector3 at, Quaternion turn)
        {
            Transform t = Smith.Node(on, name, at);
            t.localRotation = turn;
            return t;
        }

        public static Transform Put(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default, float scale = 1f)
            => MeshKit.Child(on, name, mesh, m, at, degrees, scale).transform;

        /// <summary>A piece of armour looking along outward, its head toward up: a keeled plate with cut corners, a raised band, a
        /// dark lip along its foot, and bolts.</summary>
        public static void Plate(Transform on, float foot, float top, float tall, float bulge, Vector3 at, Vector3 outward, Vector3 up, Material face, Material band, Material lip)
        {
            Transform t = Node(on, "Plate", at, Quaternion.LookRotation(-outward, up));
            string key = $"siege plate {foot} {top} {tall} {bulge} ";
            Vector3 At(float u, float v, float lift)
            {
                float c = 2f * v - 1f, w = Mathf.Lerp(foot, top, v) * (1f - 0.24f * Mathf.InverseLerp(0.7f, 1f, Mathf.Abs(c)));
                return V((u - 0.5f) * w, c * 0.5f * tall, -bulge * (1f - Mathf.Pow(Mathf.Abs(2f * u - 1f), 1.5f)) + 0.1f * c * c - lift);
            }
            void Piece(string name, float u0, float u1, float v0, float v1, float lift, float thick, Material m, int rows)
                => Put(t, name, Foundry.Sheet(key + name, 6, rows, (u, v) => At(Mathf.Lerp(u0, u1, u), Mathf.Lerp(v0, v1, v), lift), (u, v) => thick), m);
            Piece("Face", 0f, 1f, 0f, 1f, 0f, 0.16f, face, 6);
            Piece("Panel", 0.18f, 0.82f, 0.2f, 0.58f, 0.05f, 0.1f, lip, 3);
            Piece("Band", 0.05f, 0.95f, 0.7f, 0.84f, 0.07f, 0.12f, band, 2);
            Piece("Lip", -0.02f, 1.02f, -0.02f, 0.08f, 0.05f, 0.22f, lip, 1);
            for (int i = 0; i < 4; i++) Put(t, "Bolt", MeshKit.Ico(0.07f, 0), band, At(i % 2 == 0 ? 0.1f : 0.9f, i < 2 ? 0.14f : 0.62f, 0.02f));
        }

        /// <summary>One of the owned warships, nose along +z, its middle at a place; built from its own modules where the whole ship isn't there.</summary>
        public static Transform Ship(Transform on, string family, int pick, Livery livery, float length, float glow, Vector3 at, System.Action<Transform> without)
        {
            Transform t = Node(on, "Ship", at);
            if (Fleet.Make(t, family, pick, livery, length, glow) == null) { without(t); Kitbash.Join(t); }
            return t;
        }

        /// <summary>Where a place in the world is, seen from a joint's parent: for a hand or a foot that has to stay put.</summary>
        public static Vector3 Within(Transform joint, Vector3 world) => joint.parent.InverseTransformPoint(world);
    }

    /// <summary>
    /// Stage 11, THE BRISTLE: a Concord warship made over into a minelayer. The ship stands through the middle of a great armoured
    /// disc, with telescoping launchers all round the disc's edge and a mine locked on each; the disc turns, the ship stays upright. It drops on
    /// to the rim of the ring, throws mines either side of you off its own launchers and comes round at you: roll across as it
    /// passes, and it doubles back. After the third lap it stops to draw its launchers in, and the reactor pod under its chin opens.
    /// </summary>
    public sealed class Bristle : KitBoss
    {
        static readonly Color Hull_ = new Color(0.36f, 0.42f, 0.6f), Gun = new Color(0.26f, 0.27f, 0.32f), Slit = new Color(1f, 0.5f, 0.1f), Hub = new Color(0.1f, 0.95f, 0.45f), Tip = new Color(1f, 0.2f, 0.1f), Burn = new Color(1f, 0.36f, 0.07f);
        const int Rim = 14, Face = 6;
        const float Pod = 0.8f;
        const float Disc = 4.1f, Groove = 0.93f, AtRing = 0.6f;
        const float Fence = 1f;             // half the room it leaves you, radians

        /// <summary>A launcher: a sleeve in the disc's edge, two tubes that run out of it one after the other, and a claw round a mine.</summary>
        sealed class Launcher { public Transform T, Mid, Inner, Mine; public MeshRenderer Tip; public Skeleton.Spring Out; public float Angle, Reach, Empty; public bool Gone; }
        readonly List<Launcher> launchers = new List<Launcher>();
        readonly Skeleton.Hinge[] leaves = new Skeleton.Hinge[4];
        readonly Transform[] drives = new Transform[3];
        Skeleton.Float frame;
        Skeleton.Turret gun;
        Skeleton.Spring rumble;
        Transform gimbal, disc, hub, wounds, muzzle, well, seat, backlight;
        Timed open;
        RimWheel rim;
        float bristleTo = 1f, smoke, flat;

        protected override float Uptime => 0.19f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body: built facing +z, then turned to face you

        protected override void Build()
        {
            Body.Radius = Disc + 0.5f;
            Material steel = Skins.Of(Surface.Plate, new Color(0.2f, 0.23f, 0.32f), 5.8f, 0.05f), pale = Skins.Of(Surface.Plate, new Color(0.38f, 0.4f, 0.47f), 5.1f, 0.05f), dark = Skins.Of(Surface.Plate, new Color(0.085f, 0.09f, 0.115f), 5.1f, 0.04f), warn = Skins.Of(Surface.Hazard, new Color(0.45f, 0.33f, 0.1f), 1f, 0.08f);
            Kitbash.Job Blue(string part) => Kitbash.Of(part).Paint(Livery.Grey, Hull_, 0f);
            Kitbash.Job Grey(string part) => Kitbash.Of(part).Paint(Livery.Grey, Gun, 0f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.42f, 0.4f, 0.75f), 0.36f, R * 4.4f);
            gimbal = NewNode("Gimbal");
            Transform face = SiegeYard.Node(gimbal, "Ship", Vector3.zero, new Vector3(0f, 180f, 0f));
            frame = Bones.Hang(gimbal, 1.2f, 0.8f);
            frame.Breath = 0.14f; frame.Roll = 0.7f;

            disc = SiegeYard.Node(face, "Disc", Vector3.zero);
            Transform plate = SiegeYard.Node(disc, "Plate", Vector3.zero);
            Blue("Cylinderical_CoreWide").Fill(Disc * 2f, Disc * 2f, 1.7f).Put(plate);
            Grey("Cylinderical_WarpRing").Fill(Disc * 2.18f, Disc * 2.18f, 1.25f).Put(plate);
            Grey("Cylinderical_CoreShort").Fill(5.6f, 5.6f, 1.6f).Put(plate, new Vector3(0f, 0f, -1.1f), new Vector3(0f, 180f, 0f));
            for (int i = 0; i < Rim; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / Rim;
                Vector3 way = Forge.Polar(a, 1f);
                // Between two launchers, a wedge of belt armour lapped over the edge, and the shoe that grips the ring.
                SiegeYard.Plate(plate, 0.75f, 1.35f, 1.5f, 0.16f, Forge.Polar(a, Disc - 0.5f, 0.78f), new Vector3(way.x * 0.45f, way.y * 0.45f, 1f), way, i % 2 == 0 ? steel : pale, pale, dark);
                SiegeYard.Put(plate, "Shoe", Foundry.Hull("bristle shoe", new Foundry.Rib(-0.75f, 0.95f, 0.3f, 0.08f), new Foundry.Rib(-0.35f, 1.1f, 0.5f, 0.1f), new Foundry.Rib(0.35f, 1.1f, 0.5f, 0.1f), new Foundry.Rib(0.75f, 0.95f, 0.3f, 0.08f)), dark, Forge.Polar(a, Disc + 0.32f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
            }
            for (int i = 0; i < Face; i++)
            {
                // Magazines run out from the hub to feed the edge, with a lit rail along each.
                float a = i * Tunnel.TwoPi / Face;
                Quaternion q = Quaternion.LookRotation(Forge.Polar(a, 1f), Vector3.forward);
                Blue("GalacticLeopard_Parts_Silo").Fill(0.95f, 0.75f, 1.7f).Put(plate, Forge.Polar(a, 2.95f, 1f)).localRotation = q;
                SiegeYard.Put(plate, "Feed", Foundry.Hull("bristle feed", new Foundry.Rib(-0.5f, 0.3f, 0.2f, 0.05f), new Foundry.Rib(0.5f, 0.24f, 0.12f, 0.04f)), warn, Forge.Polar(a, 2.9f, 1.42f)).localRotation = q;
            }
            Kitbash.Join(plate);
            Transform rails = SiegeYard.Node(disc, "Rail lamps", Vector3.zero);
            for (int i = 0; i < Rim; i++) { float a = i * Tunnel.TwoPi / Rim; SiegeYard.Put(rails, "Lamp", MeshKit.Box(new Vector3(0.5f, 0.07f, 0.06f)), Look.Glow(Slit, 1.4f), Forge.Polar(a, Disc - 0.55f, 0.94f), new Vector3(0f, 0f, a * Mathf.Rad2Deg)); }
            Kitbash.Join(rails);
            wounds = SiegeYard.Node(disc, "Wounds", Vector3.zero);
            for (int i = 0; i < 9; i++)
            {
                float a = 1.9f + 0.17f * i, r = Disc - 0.4f - 0.24f * (i * 5 % 7);
                SiegeYard.Put(wounds, "Ember", MeshKit.Octa(0.42f, 0.055f, 0.05f), Look.Glow(Burn, 1.9f), Forge.Polar(a, r, 1.02f), new Vector3(0f, 0f, i * 61f));
                SiegeYard.Put(wounds, "Torn", Foundry.Rod("bristle torn", 5, 0.09f, 0f, Vector3.zero, new Vector3(0.1f, 0.35f, 0.3f), new Vector3(0.4f, 0.5f, 0.75f)), dark, Forge.Polar(a + 0.07f, r, 0.8f), new Vector3(0f, 0f, i * 77f));
            }
            wounds.gameObject.SetActive(false);

            for (int i = 0; i < Rim; i++) { float a = i * Tunnel.TwoPi / Rim; Add(a, Forge.Polar(a, Disc - 0.15f, i % 2 == 0 ? 0.25f : -0.25f), Forge.Polar(a, 1f), i % 2 == 0 ? 1f : 0.62f, steel, pale, dark, warn); }
            for (int i = 0; i < Face; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / Face; Add(a, Forge.Polar(a, 3.15f, 0.7f), new Vector3(Mathf.Cos(a) * 0.95f, Mathf.Sin(a) * 0.95f, 1f), 0.45f, steel, pale, dark, warn); }
            BuildHub(face, steel, pale, dark, warn);

            Core = new Part { Name = "Hub", T = well, Hp = 100, Max = 100, Color = Hub, Size = 2.2f };
            Guard(open = new Timed(4.6f), Core);
            G.AddHazard(rim = RimWheel.Create(G.HazardRoot));
        }

        void Add(float angle, Vector3 at, Vector3 way, float reach, Material steel, Material pale, Material dark, Material warn)
        {
            var l = new Launcher { Angle = angle, Reach = reach, T = SiegeYard.Node(disc, "Launcher", at, Quaternion.LookRotation(way, Vector3.forward + Vector3.up * 0.01f)) };
            Transform sleeve = SiegeYard.Node(l.T, "Sleeve", Vector3.zero);
            SiegeYard.Put(sleeve, "Tube", Foundry.Lathe("bristle sleeve", 10, new Vector2(-0.3f, 0f), new Vector2(-0.3f, 0.46f), new Vector2(0.15f, 0.5f), new Vector2(0.22f, 0.38f), new Vector2(0.72f, 0.36f), new Vector2(0.78f, 0.46f), new Vector2(1.05f, 0.46f), new Vector2(1.05f, 0.3f), new Vector2(0.8f, 0.28f)), steel);
            SiegeYard.Put(sleeve, "Collar", Foundry.Lathe("bristle collar", 10, new Vector2(0.84f, 0.45f), new Vector2(0.84f, 0.5f), new Vector2(0.98f, 0.5f), new Vector2(0.98f, 0.45f)), warn);
            for (int k = 0; k < 4; k++) SiegeYard.Put(sleeve, "Fin", Foundry.Hull("bristle fin", new Foundry.Rib(-0.2f, 0.1f, 0.42f, 0.03f), new Foundry.Rib(0.75f, 0.08f, 0.14f, 0.03f, -0.1f)), dark, Quaternion.Euler(0f, 0f, 45f + k * 90f) * new Vector3(0f, 0.5f, 0f), new Vector3(0f, 0f, 45f + k * 90f));
            Kitbash.Join(sleeve);
            l.Mid = SiegeYard.Node(l.T, "Middle tube", Vector3.zero);
            SiegeYard.Put(l.Mid, "Tube", Foundry.Lathe("bristle middle", 9, new Vector2(-0.1f, 0f), new Vector2(-0.1f, 0.26f), new Vector2(0.86f, 0.26f), new Vector2(0.86f, 0.32f), new Vector2(1f, 0.32f), new Vector2(1f, 0.18f)), pale);
            l.Inner = SiegeYard.Node(l.Mid, "Inner tube", Vector3.zero);
            Transform claw = SiegeYard.Node(l.Inner, "Claw", Vector3.zero);
            SiegeYard.Put(claw, "Tube", Foundry.Lathe("bristle inner", 8, new Vector2(-0.1f, 0f), new Vector2(-0.1f, 0.17f), new Vector2(0.95f, 0.17f), new Vector2(1f, 0.3f), new Vector2(1.1f, 0.3f), new Vector2(1.14f, 0f)), dark);
            for (int k = 0; k < 3; k++) SiegeYard.Put(claw, "Finger", Foundry.Rod("bristle finger", 5, 0.09f, 0.04f, new Vector3(0f, 0.2f, 1.02f), new Vector3(0f, 0.52f, 1.2f), new Vector3(0f, 0.64f, 1.6f), new Vector3(0f, 0.5f, 1.95f)), pale, Vector3.zero, new Vector3(0f, 0f, k * 120f));
            Kitbash.Join(claw);
            l.Mine = SiegeYard.Node(l.Inner, "Mine", new Vector3(0f, 0f, 1.58f));
            Act02A.MineShape(l.Mine, 0.46f, "bristle");
            l.Tip = l.Mine.Find("mine-tips-bristle").GetComponent<MeshRenderer>();
            l.Out = new Skeleton.Spring { At = 1f };
            launchers.Add(l);
        }

        /// <summary>What the disc turns round: the ship itself, its bow and stern standing out either side of the disc; a reactor pod bolted
        /// under its chin behind four leaves; a gun on its back.</summary>
        void BuildHub(Transform face, Material steel, Material pale, Material dark, Material warn)
        {
            hub = SiegeYard.Node(face, "Hub", Vector3.zero);
            Kitbash.Job Blue(string part) => Kitbash.Of(part).Paint(Livery.Blue, new Color(0.7f, 0.75f, 0.85f), 0f);
            Kitbash.Job Grey(string part) => Kitbash.Of(part).Paint(Livery.Grey, Gun, 0f);
            SiegeYard.Ship(hub, "GalacticLeopard", 15, Livery.Blue, 7.6f, 1.6f, new Vector3(0f, 0.85f, 0.25f), t =>
            {
                Blue("GalacticLeopard_Main_Storage").Fill(3f, 2.8f, 5.6f).Put(t, new Vector3(0f, -0.2f, 1f));
                Blue("GalacticLeopard_Main_Engine").Fill(3.4f, 3.4f, 3f).Put(t, new Vector3(0f, 0f, -2.2f));
                Blue("Bridge_Cockpit").Fill(2.4f, 0.9f, 1.4f).Put(t, new Vector3(0f, 1.4f, 0.6f));
            });
            Transform drum = SiegeYard.Node(hub, "Turntable", Vector3.zero);
            // The turntable the disc runs on, clamped round her waist.
            for (int e = -1; e <= 1; e += 2)
            {
                SiegeYard.Put(drum, "Race", Foundry.Lathe("bristle race", 24, new Vector2(-0.2f, 2.2f), new Vector2(-0.2f, 2.62f), new Vector2(0.12f, 2.7f), new Vector2(0.2f, 2.5f), new Vector2(0.2f, 2.2f)), pale, new Vector3(0f, 0f, e * 1.02f), new Vector3(0f, e < 0 ? 180f : 0f, 0f));
                for (int k = -1; k <= 1; k += 2)
                {
                    Grey("Cylinderical_Joint").Fill(0.7f, 0.9f, 0.7f).Put(drum, new Vector3(k * 2.05f, e * 0.95f, 1.2f), new Vector3(0f, 0f, 90f));
                    Grey("StriderOx_Thruster").Fill(0.6f, 0.9f, 1.8f).Put(drum, new Vector3(k * 2.25f, e * 0.75f, -1.6f), new Vector3(0f, 180f, k * -90f));
                }
            }
            Transform pod = SiegeYard.Node(hub, "Pod", new Vector3(0f, -2.05f, 2.2f));
            pod.localScale = Vector3.one * Pod;
            Grey("Cylinderical_Engine").Fill(3.3f, 3.3f, 3.4f).Put(pod, new Vector3(0f, 0f, -0.9f));
            Grey("StarSparrow_Thruster").Fill(3f, 3f, 0.8f).Put(pod, new Vector3(0f, 0f, 0.75f));
            Blue("VoidWhale_Parts_Buffer").Fill(1.3f, 1.5f, 3f).Put(pod, new Vector3(0f, 1.4f, -0.9f));
            SiegeYard.Put(pod, "Throat", Foundry.Lathe("bristle throat", 16, new Vector2(0.55f, 0f), new Vector2(0.55f, 1.2f), new Vector2(1.1f, 1.32f), new Vector2(1.2f, 1.5f), new Vector2(0.9f, 1.62f)), dark);
            for (int i = 0; i < 2; i++) SiegeYard.Put(pod, "Cage", Foundry.Rod("bristle cage", 6, 0.08f, 0.08f, new Vector3(0f, -1.25f, 0.9f), new Vector3(0f, -0.65f, 1.6f), new Vector3(0f, 0.65f, 1.6f), new Vector3(0f, 1.25f, 0.9f)), dark, Vector3.zero, new Vector3(0f, 0f, 45f + i * 90f));
            Kitbash.Join(pod);
            Kitbash.Join(drum);
            for (int i = 0; i < 3; i++) drives[i] = Exhaust.Make(hub, 0.34f, 1.9f, new Color(0.3f, 0.55f, 1f), new Vector3((i - 1) * 1.1f, 0.85f, -3.5f), Quaternion.identity);

            seat = SiegeYard.Node(pod, "Seat", new Vector3(0f, 0f, 0.95f));
            well = NewNode("Reactor");
            Lamp(well, MeshKit.Ico(0.86f, 1), Vector3.zero);
            for (int i = 0; i < 6; i++) Lamp(well, MeshKit.Box(new Vector3(0.14f, 0.4f, 0.14f)), Quaternion.Euler(0f, 0f, i * 60f) * new Vector3(0f, 1.12f, 0f)).localRotation = Quaternion.Euler(0f, 0f, i * 60f);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.5f;
                Transform leaf = SiegeYard.Node(pod, "Leaf", Forge.Polar(a, 1.58f, 1.3f), new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                Vector3 At(float u, float r, float lift) { float b = (u - 0.5f) * 1.5f; return new Vector3(Mathf.Cos(b) * r * 1.62f - 1.58f, Mathf.Sin(b) * r * 1.62f, 0.62f * (1f - r * r) + lift); }
                SiegeYard.Put(leaf, "Leaf", Foundry.Sheet("bristle leaf", 6, 5, (u, v) => At(u, Mathf.Lerp(0.03f, 1f, v), 0f), (u, v) => 0.14f), pale);
                SiegeYard.Put(leaf, "Band", Foundry.Sheet("bristle leaf band", 6, 1, (u, v) => At(u, Mathf.Lerp(0.72f, 0.88f, v), 0.1f), (u, v) => 0.1f), warn);
                SiegeYard.Put(leaf, "Rib", Foundry.Rod("bristle leaf rib", 6, 0.1f, 0.06f, At(0.5f, 1f, 0.15f), At(0.5f, 0.6f, 0.2f), At(0.5f, 0.12f, 0.18f)), dark);
                SiegeYard.Put(leaf, "Hinge", Foundry.Rod("bristle leaf hinge", 7, 0.15f, 0.15f, new Vector3(0f, -0.55f, 0f), Vector3.zero, new Vector3(0f, 0.55f, 0f)), dark);
                Kitbash.Join(leaf);
                leaves[i] = Bones.Bend(leaf, Vector3.up, 0f, 118f, 2.4f, 0.75f);
            }
            Transform mount = SiegeYard.Node(hub, "Gun mount", new Vector3(0f, 2.75f, 0.3f)), barrel = SiegeYard.Node(mount, "Gun", new Vector3(0f, 0.55f, 0.2f));
            Grey("Bridge_TurretNeck").Fill(0.9f, 0.7f, 0.9f).Put(mount);
            Blue("SpaceSphinx_Cannon").Fill(1.3f, 0.95f, 1.6f).Put(barrel);
            for (int s = -1; s <= 1; s += 2) Grey("GalaxyRaptor_Barrel").Fill(0.22f, 0.22f, 1.7f).Put(barrel, new Vector3(s * 0.38f, -0.05f, 1.1f));
            Kitbash.Join(barrel);
            muzzle = SiegeYard.Node(barrel, "Muzzle", new Vector3(0f, 0f, 2f));
            gun = Bones.Gun(mount, barrel, 60f, 50f, 50f, 160f);
        }

        // ---------------------------------------------------------------- the fight

        float Rate => Halved ? 2.75f : 2.35f;

        protected override IEnumerator Round()
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            Warn();
            rim.On = true;
            bristleTo = 0f;         // drawn in while it is on the rim: it rolls on its shoes, and nothing sticks out past its edge
            yield return Glide(1.1f, Tunnel.Wrap(G.Player.Angle + Mathf.PI), Groove, 0f);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.6f);
            Juice.I.Shake(0.4f);
            for (int lap = 0; lap < 3; lap++) { yield return Lap(way); way = -way; }
            // Off the rim and back, to draw its launchers in.
            rim.Go = 99f; rim.Run = 0f;
            StartCoroutine(Lift());
            yield return Home(0.9f);
            open.Show(Halved ? 4.3f : 4.6f);
            bristleTo = 0f;
            yield return Wait(0.8f);
            yield return Volley(Halved ? 5 : 3, 15f);
            yield return Wait(1.1f);
            yield return Volley(Halved ? 5 : 3, 15.5f);
            yield return Wait(Halved ? 0.7f : 1.2f);
            bristleTo = 1f;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.9f);
            yield return Wait(0.5f);
        }

        IEnumerator Volley(int shots, float speed)
        {
            StartCoroutine(Kicks(shots));
            yield return AimedBurst(() => muzzle.position, shots, 0.17f, speed);
        }
        IEnumerator Kicks(int shots) { for (int i = 0; i < shots; i++) { gun.Fire(0.35f); yield return Wait(0.17f); } }

        IEnumerator Lift() { yield return Wait(0.35f); rim.On = false; }

        /// <summary>One lap: roll until it is across from you, throw mines either side of you, wind up, and come.</summary>
        IEnumerator Lap(float way)
        {
            for (float t = 0f; t < 1.3f && Mathf.Abs(Tunnel.Delta(BodyAngle, G.Player.Angle)) < 2.5f; t += Time.deltaTime) { rim.Run = 1.4f; Turn(way * Rate * Mathf.Clamp01(t * 4f)); yield return null; }
            // Out to throw, across the ring from you, and in again before it comes.
            bristleTo = 1f;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { rim.Run = 0f; yield return null; }
            float to = G.Player.Angle, run = Mathf.PI + Fence + 0.75f;
            G.AddHazard(MineFence.Create(G.HazardRoot, Throw(), to, Fence, 1f, 0.25f + (Mathf.PI + Fence) / Rate));
            bristleTo = 0f;
            rim.Way = way * Rate;
            rim.Run = run;
            const float rev = 1.25f;
            for (float t = 0f; t < rev; t += Time.deltaTime)
            {
                rim.Go = rev - t;
                // It drags its shoes back against the ring, harder and harder, before they bite.
                Spin -= way * 9f * t * Time.deltaTime;
                if (t > 0.35f && Random.value < 0.5f) Effects.I.Sparks(Tunnel.Point(BodyAngle, 0f, 1.3f), new Color(1f, 0.7f, 0.35f), 2);
                yield return null;
            }
            rim.Go = 0f;
            rumble.Speed += 5f;
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.5f);
            for (float gone = 0f; gone < run;)
            {
                float step = Rate * Time.deltaTime * Mathf.Clamp01((run - gone) * 3f + 0.25f);
                gone += step;
                rim.Run = run - gone;
                Turn(way * step / Mathf.Max(0.0001f, Time.deltaTime));
                if (Random.value < 0.5f) Effects.I.Sparks(Tunnel.Point(BodyAngle, 0f, 1.25f), new Color(1f, 0.7f, 0.35f), 1);
                yield return null;
            }
            rumble.Speed += 4f;
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.4f);
            Juice.I.Shake(0.2f);
        }

        /// <summary>Six launchers let go of their mines, one after another round the edge; where each was.</summary>
        Vector3[] Throw()
        {
            var from = new Vector3[6];
            int n = 0;
            for (int i = 0; i < Rim && n < 6; i++)
            {
                Launcher l = launchers[(i * 2 + i * 2 / Rim) % Rim];
                if (l.Gone || l.Empty > 0f) continue;
                from[n++] = l.Mine.position;
                l.Empty = 1.7f;
                l.Out.Speed -= 9f;
            }
            for (; n < 6; n++) from[n] = BodyPos;
            AudioHub.I.Play(Sfx.Boom, 0.5f, 1.3f);
            return from;
        }

        /// <summary>It grips the ring: so far round, so much of a turn about its own middle.</summary>
        void Turn(float rate)
        {
            rim.Way = rate; rim.Go = 0f;
            BodyAngle = Tunnel.Wrap(BodyAngle + rate * Time.deltaTime);
            Spin = Tunnel.Wrap(Spin - rate * Time.deltaTime * Tunnel.RingRadius / (Disc * 1.1f * AtRing));
        }

        /// <summary>A third of its launchers are blown out of their sockets, and the disc behind them burns.</summary>
        protected override void OnHalved()
        {
            wounds.gameObject.SetActive(true);
            for (int i = 0; i < 4; i++) Break(launchers[4 + i]);
            Break(launchers[Rim + 2]);
            frame.Kick(new Vector3(0f, 0f, 3f), new Vector3(30f, -40f, 60f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.5f);
        }

        void Break(Launcher l)
        {
            if (l.Gone) return;
            l.Gone = true;
            Vector3 at = l.Mid.position;
            Vfx.I.Fireball(at, 1.4f, Tip);
            Breakup.I.Wreck(l.Mid, CentrePos, Vector3.zero, 1.6f, 1.5f, 0.5f, 6);
            l.Mid.gameObject.SetActive(false);
        }

        /// <summary>Every launcher runs out past its stops, and it lets one ring of splinters go.</summary>
        protected override IEnumerator HalfTime()
        {
            Warn();
            bristleTo = 1.3f;
            yield return Wait(0.9f);
            Wave(Tip, 0.8f, 0.5f, 0.5f, G.Player.Angle + 1.2f, G.Player.Angle + 1.2f + Mathf.PI);
            foreach (Launcher l in launchers) l.Out.Speed -= 6f;
            yield return Wait(1.6f);
            bristleTo = 1f;
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            float near = Mathf.Clamp01(CurrentZ / Z), size = Mathf.Lerp(AtRing, 1f, near);
            bool dying = State == St.Dying;
            Around.Fade(backlight, Mathf.Abs(CurrentZ - Z));
            gimbal.localScale = Vector3.one * size;
            disc.localRotation = Quaternion.Euler(0f, 0f, -Spin * Mathf.Rad2Deg);
            // Off the ring it stands three quarters on and keeps its bow on you; down on the rim it is flat to the ring, so its edge is where it looks.
            Vector2 you = (Vector2)G.Player.Position / Tunnel.RingRadius;
            flat = Mathf.MoveTowards(flat, near < 0.75f ? 1f : 0f, dt * 2.6f);
            if (!dying) frame.Lean = Vector3.Lerp(new Vector3(11f + you.y * 6f, -24f - you.x * 6f, 0f), Vector3.zero, Tunnel.EaseInOut(flat));
            frame.Breath = Mathf.Lerp(0.14f, 0f, flat); frame.Roll = Mathf.Lerp(0.7f, 0f, flat);
            rumble.Tick(0f, 5f, 0.35f, dt);
            frame.Shift = new Vector3(0f, 0.12f * rumble.At, 0f);
            for (int i = 0; i < launchers.Count; i++)
            {
                Launcher l = launchers[i];
                if (l.Gone) continue;
                // They run out and in as a wave round the disc, each on its own ram.
                float late = 0.5f + 0.5f * Mathf.Cos(l.Angle), to = bristleTo;
                if (l.Empty > 0f) { l.Empty -= dt; to = 0f; if (l.Empty > 0.55f && l.Mine.gameObject.activeSelf) l.Mine.gameObject.SetActive(false); }
                else if (!l.Mine.gameObject.activeSelf) { l.Mine.gameObject.SetActive(true); AudioHub.I.Play(Sfx.Flick, 0.2f, 0.8f); }
                l.Out.Tick(to, Mathf.Lerp(3.2f, 1.7f, late), 0.8f, dt);
                float o = Mathf.Clamp(l.Out.At, -0.1f, 1.4f) * l.Reach;
                l.Mid.localPosition = new Vector3(0f, 0f, 0.05f + 0.62f * o);
                l.Inner.localPosition = new Vector3(0f, 0f, 0.05f + 0.62f * o);
                l.Mine.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, l.Out.At * 1.6f);
                if (dying) continue;
                float hot = (0.35f + 0.65f * Mathf.Clamp01(l.Out.At)) * (Halved ? 1f + 0.4f * Mathf.Sin(Time.time * 13f + l.Angle * 3f) : 1f);
                Look.Fade(l.Tip, Tip * 2f * hot, Color.black, 0.999f);
            }
            if (Halved && (smoke -= dt) < 0f) { smoke = 0.12f; Vfx.I.Burn(disc.TransformPoint(Forge.Polar(2.4f + 0.8f * Random.value, 3.4f, 1f)), 1.3f * size, Random.value); }
            if (!dying) CoreOpen = open.Open(Core);
            for (int i = 0; i < 4; i++) leaves[i].Aim = CoreOpen || dying ? 108f : 0f;
            well.localScale = Vector3.one * (size * Pod);
            well.SetPositionAndRotation(seat.position, seat.rotation);
            gun.Track(G.Player.Position);
            float burn = 0.75f + 0.12f * Mathf.Sin(Time.time * 31f) + 0.5f * flat;
            foreach (Transform d in drives) d.localScale = new Vector3(1f, 1f, burn);
            rim.At = BodyPos; rim.Angle = BodyAngle;
        }

        protected override void OnLit(Part p, bool lit) { AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Flick, 0.5f, lit ? 0.7f : 0.5f); }

        /// <summary>A mine goes off in its launcher and takes the next with it, and the next. It lurches off its line, turns edge on,
        /// strikes the floor of the trench and breaks up down it.</summary>
        protected override IEnumerator Die()
        {
            rim.On = false;
            bristleTo = 1f;
            float lean = 0f;
            int next = 0;
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                if (t > next * 0.17f && next < 9)
                {
                    Launcher l = launchers[(next + 9) % Rim];
                    if (!l.Gone) frame.Kick(-(l.Mid.position - CentrePos).normalized * 3f, new Vector3(0f, 0f, 30f));
                    Break(l);
                    AudioHub.I.Play(Sfx.Boom, 0.8f, 0.7f + 0.05f * next);
                    Juice.I.Shake(0.3f);
                    next++;
                }
                lean = Mathf.Lerp(0f, 34f, Tunnel.EaseInOut(t / 1.7f));
                transform.rotation = Quaternion.Euler(lean * 0.35f, lean, 0f);
                yield return null;
            }
            float burn = 0f, struck = 0f;
            for (float t = 0f; t < 2.3f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 0.7f), k = t / 2.3f;
                BodyAngle = -Mathf.PI * 0.5f + 0.5f * Mathf.Sin(t * 2.1f);
                BodyOut = 1.15f * e - 0.12f * Mathf.Abs(Mathf.Sin(t * 5.5f));
                CurrentZ = Z + 34f * k * k;
                Spin = Tunnel.Wrap(Spin - Time.deltaTime * 8f);
                transform.rotation = Quaternion.Euler(lean * 0.35f * (1f - e), Mathf.Lerp(lean, 66f, e), 13f * Mathf.Sin(t * 5.5f));
                if ((burn -= Time.deltaTime) < 0f) { burn = 0.04f; Vfx.I.Burn(CentrePos + (Vector3)Random.insideUnitCircle * Disc * 0.7f, 2.4f, 0.4f); }
                if ((struck -= Time.deltaTime) < 0f)
                {
                    struck = 0.34f;
                    Vector3 floor = CentrePos + Vector3.down * Disc;
                    Effects.I.Sparks(floor, new Color(1f, 0.7f, 0.35f), 12);
                    Effects.I.Debris(floor, new Color(0.35f, 0.32f, 0.42f), 6, 1.6f);
                    Vfx.I.Fireball(CentrePos + Random.insideUnitSphere * 3f, 1.6f, Tip);
                    AudioHub.I.Play(Sfx.Hit, 0.9f, Random.Range(0.35f, 0.5f));
                    Juice.I.Shake(0.3f);
                }
                yield return null;
            }
            Blast(6f);
        }
    }

    /// <summary>The Bristle while it is down on the rim: solid wherever it has got to, and it says where it is going.</summary>
    public sealed class RimWheel : Hazard
    {
        public const float Radius = 3.8f;
        public bool On;
        public Vector3 At;
        public float Angle, Way, Go, Run;       // which way and how fast; seconds until it starts; how far it will go

        public static RimWheel Create(Transform parent)
        {
            var go = new GameObject("Rim Wheel");
            go.transform.SetParent(parent, false);
            return go.AddComponent<RimWheel>();
        }

        public override void Tick(float dt, Game game)
        {
            if (game.Boss == null) { Remove(); return; }
            PlayerShip ship = game.Player;
            if (On && ship.Alive && Mathf.Abs(At.z - ship.Position.z) < 2.4f && Vector2.Distance(At, ship.Position) < Radius + HullHalf) game.PlayerCrash();
        }

        public override bool Threatens(float angle, float within)
        {
            if (!On || At.z > 12f) return false;
            float reach = 0.7f, ahead = Mathf.Min(Mathf.Max(0f, within - Go) * Mathf.Abs(Way), Mathf.Max(Run, 0f)), off = Tunnel.Delta(Angle, angle) * Mathf.Sign(Way);
            if (off < -reach) off += Tunnel.TwoPi;
            return off < ahead + reach || off > Tunnel.TwoPi - reach;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>
    /// Three mines to each side of the ship, thrown off the Bristle's launchers: too many to slip past before it comes round, but a
    /// shot from close by sets one off. They go up by themselves when it has rolled over them.
    /// </summary>
    public sealed class MineFence : Standing
    {
        const float Size = 0.82f, Half = 0.105f;
        sealed class Mine { public Transform T; public float Angle; public int Hp = 6; public MeshRenderer Mark; public Vector3 From; }
        readonly List<Mine> mines = new List<Mine>();
        float middle;
        bool spent;

        public static MineFence Create(Transform parent, Vector3[] from, float to, float room, float warn, float hold)
        {
            MineFence f = New<MineFence>(parent, "Mine Fence", warn, hold, true);
            f.middle = Tunnel.Wrap(to);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    var m = new Mine { From = from[(s + 1) / 2 * 3 + k], Angle = Tunnel.Wrap(to + s * (room + Half + 0.26f * k)), T = new GameObject("Mine").transform };
                    m.T.SetParent(f.transform, false);
                    Act02A.MineShape(m.T, Size * 0.86f, "fence");
                    m.T.gameObject.AddComponent<Tumble>().Rate = new Vector3(40f + 20f * k, 55f * s, 25f);
                    m.Mark = Mark(f.transform, m.Angle, Half * 0.7f);
                    f.mines.Add(m);
                }
            f.Draw(0f);
            return f;
        }

        /// <summary>Stay where they left you, and roll when it comes.</summary>
        public override float LaneAt(float angle) => !spent && Mathf.Abs(Tunnel.Delta(angle, middle)) < 1f ? middle : float.NaN;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            foreach (Mine m in mines) if (Vector2.Distance(p, new Vector2(Mathf.Cos(m.Angle), Mathf.Sin(m.Angle))) < Size / Tunnel.RingRadius + hull) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            float k = Warned01;
            foreach (Mine m in mines)
            {
                Vector3 to = Tunnel.Ring(m.Angle);
                // An arc out and round to its place, never across the middle.
                m.T.position = Vector3.Lerp(m.From, to, Tunnel.EaseOut(k)) + new Vector3(0f, 0f, 13f * Mathf.Sin(k * Mathf.PI));
                m.T.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, k);
                m.Mark.enabled = Age < WarnTime && Blink;
            }
            if (spent || Age < LiveTo) return;
            spent = true;
            foreach (Mine m in mines) { Vfx.I.Fireball(m.T.position, 1.1f, new Color(1f, 0.4f, 0.2f)); m.T.gameObject.SetActive(false); }
            if (mines.Count > 0) AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.1f);
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Live || prevZ > 1.5f) return false;
            foreach (Mine m in mines)
            {
                if (Mathf.Abs(Tunnel.Delta(m.Angle, angle)) > Half + 0.2f) continue;
                m.Hp -= damage;
                Vector3 at = Tunnel.Ring(m.Angle);
                Effects.I.Sparks(at, new Color(1f, 0.6f, 0.3f), 2);
                AudioHub.I.Play(Sfx.Hit, 0.4f, 1.3f);
                if (m.Hp > 0) return true;
                Vfx.I.Fireball(at, 1.2f, new Color(1f, 0.4f, 0.2f));
                AudioHub.I.Play(Sfx.Boom, 0.6f, 1.2f);
                m.T.gameObject.SetActive(false);
                mines.Remove(m);
                return true;
            }
            return false;
        }

        protected override void OnDestroy() { Borrowed.Return(gameObject); base.OnDestroy(); }
    }

    /// <summary>
    /// Stage 13, THE SAPPER: a heavy workship made over to break fortresses. It hangs under what is left of a bridge by four jointed
    /// legs that grip the truss, a boring head on its bow, demolition charges racked along its belly, two long arms to lay them, and a
    /// shuttered sensor turret slung beneath. It throws a charge on to each third of the ring and fires them in the order it laid them:
    /// stand on the last, and step into each blast's place as it clears. It cannot arm them and keep the turret shut at once. From half
    /// health it lays six.
    /// </summary>
    public sealed class Sapper : KitBoss
    {
        static readonly Color Ochre = new Color(0.85f, 0.56f, 0.3f), Iron = new Color(0.3f, 0.28f, 0.29f), Bare = new Color(0.36f, 0.34f, 0.38f), Stone = new Color(0.36f, 0.3f, 0.32f), Lens = new Color(0.1f, 1f, 0.42f), Fuse = new Color(1f, 0.3f, 0.07f), Work = new Color(1f, 0.62f, 0.25f);
        const int Ticks = 12;
        const float Upper = 3.5f, Lower = 3.7f, ArmUpper = 3f, ArmLower = 3.2f;

        sealed class Leg { public Skeleton.Limb Bones; public Transform Grip; public Skeleton.Hinge[] Jaws; public bool Dead; }
        sealed class Arm { public Skeleton.Limb Bones; public Skeleton.Hinge[] Fingers; public Transform Load; public Vector3 Goal; public bool World; public float Shut = 1f; }

        readonly Leg[] legs = new Leg[4];
        readonly Arm[] arms = new Arm[2];
        readonly Transform[] racked = new Transform[6], spans = new Transform[2], drums = new Transform[3];
        readonly Skeleton.Hinge[] shutters = new Skeleton.Hinge[2];
        readonly MeshRenderer[] ticks = new MeshRenderer[Ticks];
        readonly Vector3[] left = new Vector3[6];
        readonly Skeleton.Beat bore = new Skeleton.Beat(0.3f, 0.1f, 0.2f, 0.3f);
        Skeleton.Float frame;
        Skeleton.Turret eye;
        Transform hang, body, bow, wounds, backlight;
        MeshRenderer heldLamp;
        Timed count;
        float left01 = 1f, turning = 60f, smoke;

        protected override float Uptime => 0.58f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.62f;
            Material ochre = Skins.Of(Surface.Plate, new Color(0.42f, 0.25f, 0.11f), 5.8f, 0.05f), steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.3f, 0.33f), 4.8f, 0.05f), bright = Skins.Of(Surface.Plate, new Color(0.5f, 0.5f, 0.53f), 4.1f, 0.06f), dark = Skins.Of(Surface.Plate, new Color(0.09f, 0.085f, 0.095f), 4.8f, 0.04f), warn = Skins.Of(Surface.Hazard, new Color(0.5f, 0.35f, 0.1f), 1f, 0.08f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.85f, 0.42f, 0.26f), 0.36f, R * 4.4f);
            BuildBridge(dark);
            hang = NewNode("Walker");
            // Side on and bow toward you, so its length, its boring head and the legs of both sides are all seen.
            body = SiegeYard.Node(hang, "Workship", new Vector3(1.1f, 1.5f, 0f), new Vector3(0f, 236f, 0f));
            frame = Bones.Hang(hang, 0.9f, 0.75f);
            frame.Breath = 0.16f; frame.Roll = 0.6f;
            BuildShip(ochre, steel, dark, warn);
            BuildBore(steel, bright, dark, warn);
            for (int i = 0; i < 4; i++) BuildLeg(i, steel, bright, dark, ochre);
            for (int i = 0; i < 2; i++) BuildArm(i, steel, bright, dark, ochre);
            BuildTurret(steel, bright, dark, ochre);
            Guard(count = new Timed(5f), Core);
        }

        /// <summary>The bridge it hangs from: two broken ends of deck, torn where the middle was, and a stump of pier for its boring head.</summary>
        void BuildBridge(Material dark)
        {
            Transform bridge = NewNode("Bridge");
            Material concrete = Skins.Of(Surface.Stone, Stone, 4f, 0.08f);
            for (int s = 0; s < 2; s++)
            {
                float d = s == 0 ? -1f : 1f;
                spans[s] = SiegeYard.Node(bridge, "Span", new Vector3(d * R * 2.6f, R * 1.42f, 0.6f));
                var deck = new Sculpt();
                for (int k = 0; k < 6; k++) deck.Box(new Vector3(-d * R * (0.2f + 0.42f * k), 0.6f - 0.1f * (k % 2), 0f), new Vector3(R * 0.44f, 1.5f, 3.6f - 0.3f * (k == 5 ? 2 : 0)), Forge.Turn(d * (k == 5 ? 7f : 0f)));
                for (int k = 0; k < 6; k++) deck.Box(new Vector3(-d * R * (0.1f + 0.42f * k), 1.7f, -1.3f), new Vector3(1.5f, 1.1f, 0.5f), Quaternion.Euler(-16f, 0f, 0f));
                MeshKit.Child(spans[s], "Deck", deck.Done("deck"), concrete, Vector3.zero, Vector3.zero);
                Forge.Weld(spans[s], "Truss", new Color(0.24f, 0.2f, 0.22f), 0f, c =>
                {
                    for (int k = 0; k < 2; k++) c.Truss(new Vector2(-d * 0.2f, -0.9f), new Vector2(-d * R * 2.35f, -0.9f), k == 0 ? -0.7f : 0.7f, 1.2f, 0.9f, 0.2f, 11);
                    for (int k = 0; k < 7; k++) c.Rod(new Vector3(-d * R * 2.3f, 0.1f + 0.2f * k, -1.2f + 0.4f * k), new Vector3(-d * (R * 2.3f + 0.9f + 0.4f * (k % 3)), 0.2f * k - 0.3f * (k % 2), -1.2f + 0.4f * k), 0.09f, 4, 0f);
                });
                Forge.Weld(spans[s], "Lamps", Work, 1.6f, c => { for (int k = 0; k < 5; k++) if (k != 2) c.Box(new Vector3(-d * R * (0.3f + 0.42f * k), 0.2f, -1.9f), new Vector3(0.7f, 0.12f, 0.1f)); });
            }
            // What it bores: a pier still standing under the near end, chewed where it has been at it.
            var pier = new Sculpt();
            for (int k = 0; k < 6; k++) pier.Lump(new Vector3(0.12f * Mathf.Sin(k * 2.3f), -1.2f - 1.15f * k, 0f), new Vector3(1.35f - 0.1f * (k % 2), 0.85f, 1.35f), Quaternion.Euler(4f * k, 31f * k, 0f), 0.14f, 9, 5);
            MeshKit.Child(spans[0], "Pier", pier.Done("pier"), concrete, new Vector3(R * 1.49f, 0f, -4.2f), Vector3.zero);
        }

        Kitbash.Job Rust(string part) => Kitbash.Of(part).Paint(Livery.Grey, Ochre, 0f);
        static Kitbash.Job Grey(string part) => Kitbash.Of(part).Paint(Livery.Grey, Iron, 0f);

        void BuildShip(Material ochre, Material steel, Material dark, Material warn)
        {
            SiegeYard.Ship(body, "StriderOx", 11, Livery.Red, 7.8f, 1.2f, Vector3.zero, t =>
            {
                Rust("StriderOx_Core").Fill(2.2f, 2.4f, 5.8f).Put(t);
                Rust("StriderOx_Cockpit").Fill(1.6f, 1.9f, 2.4f).Put(t, new Vector3(0f, 0.2f, 2.2f));
                for (int s = -1; s <= 1; s += 2) Rust("StriderOx_Engine").Fill(1.7f, 2.6f, 5f).Mirror(s < 0).Put(t, new Vector3(s * 2.4f, -0.3f, 0f));
            });
            // Bolted over it: a spine the legs hang from, armour on its flank, ducts, two stacks.
            Transform works = SiegeYard.Node(body, "Works", Vector3.zero);
            Grey("VoidWhale_Main_Ridge").Fill(2.2f, 1f, 5.6f).Put(works, new Vector3(0f, 1.35f, -0.2f));
            for (int e = -1; e <= 1; e += 2)
            {
                Grey("Hangars_BeamShort").Fill(0.7f, 5.4f, 0.8f).Put(works, new Vector3(0f, 1.55f, e * 1.9f), new Vector3(0f, 0f, 90f));
                Grey("Cylinderical_CoreTall").Fill(0.9f, 0.9f, 3f).Put(works, new Vector3(e * 1.2f, 1.75f, -1f));
                for (int k = 0; k < 3; k++) SiegeYard.Plate(works, 1.2f, 1.35f, 1.25f, 0.14f, new Vector3(e * 3.55f, 0.2f, -1.7f + 1.35f * k), new Vector3(e, 0.12f, 0f), Vector3.up, ochre, warn, dark);
                SiegeYard.Put(works, "Duct", Foundry.Rod("sapper duct" + e, 7, 0.16f, 0.16f, new Vector3(e * 0.8f, 1.9f, 2.4f), new Vector3(e * 1.5f, 1.7f, 1.2f), new Vector3(e * 1.7f, 1.6f, -1f), new Vector3(e * 1.1f, 1.6f, -2.8f)), steel);
                Transform stack = Grey("StarSparrow_Engine").Fill(0.6f, 0.6f, 1.8f).Pivot(0f, 0f, -1f).Put(works, new Vector3(e * 0.7f, 1.5f, -2.7f));
                stack.localRotation = Quaternion.LookRotation(new Vector3(e * 0.12f, 1f, -0.45f), Vector3.back);
                // The rack: a rail under each side, three charges clamped to it.
                SiegeYard.Put(works, "Rail", Foundry.Hull("sapper rail", new Foundry.Rib(-2.2f, 0.7f, 0.24f, 0.06f), new Foundry.Rib(2.2f, 0.7f, 0.24f, 0.06f)), steel, new Vector3(e * 1.6f, -1.95f, -1.4f));
                SiegeYard.Put(works, "Edge", MeshKit.Box(new Vector3(0.05f, 0.2f, 4.2f)), warn, new Vector3(e * 1.98f, -1.95f, -1.4f));
            }
            Kitbash.Join(works);
            for (int i = 0; i < 6; i++) { racked[i] = SiegeYard.Node(body, "Racked charge", new Vector3(i % 2 == 0 ? -1.6f : 1.6f, -2.62f, -3f + 1.45f * (i / 2)), new Vector3(90f, 0f, 0f)); racked[i].localScale = Vector3.one * 0.85f; Charge(racked[i], 0); }
            Transform lamps = SiegeYard.Node(body, "Work lamps", Vector3.zero);
            for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 2; k++) SiegeYard.Put(lamps, "Lamp", MeshKit.Box(new Vector3(0.08f, 0.16f, 0.5f)), Look.Glow(Work, 1.7f), new Vector3(e * 3.75f, 1.05f, -1f + 2f * k));
            Kitbash.Join(lamps);
            wounds = SiegeYard.Node(body, "Wounds", Vector3.zero);
            for (int k = 0; k < 7; k++)
            {
                SiegeYard.Put(wounds, "Ember", MeshKit.Octa(0.06f, 0.4f, 0.07f), Look.Glow(Fuse, 1.9f), new Vector3(-3.8f, 0.6f * Mathf.Sin(k * 5f), -2.2f + 0.5f * k), new Vector3(k * 53f, 0f, 0f));
                SiegeYard.Put(wounds, "Torn", Foundry.Rod("sapper torn", 5, 0.09f, 0f, Vector3.zero, new Vector3(-0.3f, 0.2f, 0.1f), new Vector3(-0.75f, 0.15f, 0.3f)), dark, new Vector3(-3.6f, 0.6f * Mathf.Sin(k * 5f + 1f), -2f + 0.5f * k), new Vector3(k * 71f, 0f, 0f));
            }
            wounds.gameObject.SetActive(false);
        }

        /// <summary>Three cutter drums stepping down to a point, each turning against the next, behind a collar with four jacks.</summary>
        void BuildBore(Material steel, Material bright, Material dark, Material warn)
        {
            bow = SiegeYard.Node(body, "Boring head", new Vector3(0f, -0.35f, 3f));
            Transform collar = SiegeYard.Node(bow, "Collar", Vector3.zero);
            Grey("Cylinderical_CoreShort").Fill(3.2f, 3.2f, 1.2f).Put(collar);
            SiegeYard.Put(collar, "Stripe", Foundry.Lathe("sapper stripe", 18, new Vector2(-0.1f, 1.6f), new Vector2(-0.1f, 1.7f), new Vector2(0.25f, 1.7f), new Vector2(0.25f, 1.6f)), warn);
            for (int k = 0; k < 4; k++) { Vector3 o = Quaternion.Euler(0f, 0f, 45f + k * 90f) * Vector3.up; Grey("SpaceExcalibur_Thrusters_Big").Fill(0.5f, 0.5f, 2.2f).Put(collar, o * 1.35f + Vector3.back * 0.9f); }
            Kitbash.Join(collar);
            for (int k = 0; k < 3; k++)
            {
                float r = 1.5f - 0.45f * k;
                drums[k] = SiegeYard.Node(bow, "Drum", new Vector3(0f, 0f, 0.6f + 0.95f * k));
                SiegeYard.Put(drums[k], "Drum", Foundry.Lathe("sapper drum" + k, 12, new Vector2(0f, r), new Vector2(0.25f, r + 0.06f), new Vector2(0.32f, r - 0.12f), new Vector2(0.62f, r - 0.16f), new Vector2(0.7f, r - 0.02f), new Vector2(0.92f, r - 0.3f), new Vector2(0.95f, 0f)), k == 1 ? dark : steel);
                int n = 11 - 3 * k;
                for (int i = 0; i < n; i++)
                    for (int row = 0; row < 2; row++)
                        SiegeYard.Put(drums[k], "Tooth", Foundry.Rod("sapper tooth" + row, 5, 0.19f, 0f, Vector3.zero, new Vector3(0.05f, 0.26f, 0.12f), new Vector3(0.28f, 0.42f, 0.5f)), bright, Forge.Polar((i + row * 0.5f) * Tunnel.TwoPi / n, r - 0.08f - 0.1f * row, 0.15f + 0.48f * row), new Vector3(0f, 0f, (i + row * 0.5f) * 360f / n - 90f));
                if (k == 2) SiegeYard.Put(drums[k], "Bit", Foundry.Lathe("sapper bit", 6, new Vector2(0.8f, 0.42f), new Vector2(1.1f, 0.34f), new Vector2(2f, 0f)), bright);
                Kitbash.Join(drums[k]);
            }
        }

        void BuildLeg(int i, Material steel, Material bright, Material dark, Material ochre)
        {
            float s = i % 2 == 0 ? -1f : 1f, f = i < 2 ? 1f : -1f;
            Transform hip = SiegeYard.Node(body, "Hip", new Vector3(s * 2.5f, 1.65f, f * 1.9f)), knee = SiegeYard.Node(hip, "Shin", new Vector3(0f, 0f, Upper)), hand = SiegeYard.Node(knee, "Grip", new Vector3(0f, 0f, Lower));
            Grey("Cylinderical_Joint").Fill(1.15f, 1.15f, 1.15f).Put(hip, Vector3.zero, new Vector3(0f, 0f, 90f));
            Rust("StriderOx_Arm").Fill(0.95f, 1.35f, Upper).Pivot(0f, 0f, -0.95f).Put(hip);
            SiegeYard.Plate(hip, 0.8f, 1.1f, 2f, 0.2f, new Vector3(0f, 0.72f, 1.7f), Vector3.up, Vector3.back, ochre, bright, dark);
            Kitbash.Join(hip, knee);
            Grey("Cylinderical_Joint").Fill(0.95f, 1f, 0.95f).Put(knee, Vector3.zero, new Vector3(0f, 0f, 90f));
            Grey("MeteorMantis_Arm").Fill(0.8f, 1.05f, Lower).Pivot(0f, 0f, -0.95f).Put(knee);
            SiegeYard.Put(knee, "Ram", Foundry.Rod("sapper shin ram", 7, 0.13f, 0.08f, new Vector3(0f, -0.55f, 0.3f), new Vector3(0f, -0.55f, 1.6f), new Vector3(0f, -0.3f, 3f)), bright);
            Kitbash.Join(knee, hand);
            Grey("MeteorMantis_Joint").Fill(0.8f, 0.7f, 0.8f).Put(hand);
            var leg = legs[i] = new Leg { Jaws = new Skeleton.Hinge[2] };
            for (int k = 0; k < 2; k++)
            {
                Transform jaw = SiegeYard.Node(hand, "Jaw", new Vector3(0f, k == 0 ? 0.25f : -0.25f, 0.2f), new Vector3(0f, 0f, k * 180f));
                SiegeYard.Put(jaw, "Hook", Foundry.Rod("sapper hook", 6, 0.22f, 0.09f, Vector3.zero, new Vector3(0f, 0.5f, 0.35f), new Vector3(0f, 0.55f, 0.9f), new Vector3(0f, 0.12f, 1.25f)), steel);
                SiegeYard.Put(jaw, "Pin", MeshKit.Prism(7, 0.2f, 0.6f), dark, Vector3.zero, new Vector3(0f, 90f, 0f));
                leg.Jaws[k] = Bones.Bend(jaw, Vector3.left, -8f, 50f, 4f, 0.7f);
            }
            // The feet stay where they grip, so they go with the span when it goes.
            leg.Grip = SiegeYard.Node(spans[i < 2 ? 0 : 1], "Hold", Vector3.zero);
            leg.Grip.position = transform.position + new Vector3(i < 2 ? -4.7f : 5.6f, R * 1.42f - 2f, s < 0f ? -0.6f : 1.7f);
            leg.Bones = Bones.Arm(hip, knee, hand, 4f, 0.9f);
            leg.Bones.Elbow = new Vector3(s, -0.35f, f * 0.7f);
            Fitter.Ram(Bones, body, new Vector3(s * 1.4f, 0.9f, f * 1.9f), hip, new Vector3(0f, -0.6f, 1.5f), 0.14f, dark, bright);
        }

        void BuildArm(int i, Material steel, Material bright, Material dark, Material ochre)
        {
            float s = i == 0 ? -1f : 1f;
            Transform top = SiegeYard.Node(body, "Shoulder", new Vector3(s * 1.9f, -1.35f, 1.9f)), low = SiegeYard.Node(top, "Forearm", new Vector3(0f, 0f, ArmUpper)), hand = SiegeYard.Node(low, "Hand", new Vector3(0f, 0f, ArmLower));
            Grey("Cylinderical_Joint").Fill(0.95f, 0.95f, 0.95f).Put(top, Vector3.zero, new Vector3(0f, 0f, 90f));
            Rust("ProtonLegacy_Arm").Fill(0.75f, 1f, ArmUpper).Pivot(0f, 0f, -0.95f).Put(top);
            SiegeYard.Put(top, "Hose", Foundry.Rod("sapper hose", 6, 0.08f, 0.08f, new Vector3(0.3f, 0.45f, 0.2f), new Vector3(0.45f, 0.7f, 1.4f), new Vector3(0.3f, 0.4f, 2.8f)), dark);
            Kitbash.Join(top, low);
            Grey("MeteorMantis_Joint").Fill(0.8f, 0.8f, 0.8f).Put(low);
            Grey("StriderOx_Arm").Fill(0.6f, 0.8f, ArmLower).Pivot(0f, 0f, -0.95f).Put(low);
            Kitbash.Join(low, hand);
            Grey("Bridge_TurretNeck").Fill(0.7f, 0.5f, 0.7f).Put(hand, Vector3.zero, new Vector3(90f, 0f, 0f));
            var arm = arms[i] = new Arm { Fingers = new Skeleton.Hinge[3], Load = SiegeYard.Node(hand, "Load", new Vector3(0f, 0f, 0.95f)) };
            for (int k = 0; k < 3; k++)
            {
                Transform finger = SiegeYard.Node(hand, "Finger", Quaternion.Euler(0f, 0f, k * 120f) * new Vector3(0f, 0.25f, 0.15f), new Vector3(0f, 0f, k * 120f));
                SiegeYard.Put(finger, "Tine", Foundry.Rod("sapper finger", 6, 0.14f, 0.05f, Vector3.zero, new Vector3(0f, 0.5f, 0.35f), new Vector3(0f, 0.62f, 0.95f), new Vector3(0f, 0.25f, 1.6f)), bright);
                arm.Fingers[k] = Bones.Bend(finger, Vector3.left, -5f, 48f, 5f, 0.7f);
            }
            Charge(arm.Load, 0);
            if (i == 1) heldLamp = MeshKit.Child(arm.Load, "Lamp", MeshKit.Ico(0.3f, 1), Look.Glow(Fuse, 2.4f), new Vector3(0f, 0f, 0.75f), Vector3.zero).GetComponent<MeshRenderer>();
            if (heldLamp != null) heldLamp.enabled = false;
            arm.Load.gameObject.SetActive(false);
            arm.Goal = Rest(i);
            arm.Bones = Bones.Arm(top, low, hand, 3.4f, 0.8f);
            arm.Bones.Elbow = new Vector3(s, 0.5f, -0.6f);
        }

        /// <summary>The sensor turret on its yoke under the keel: a deep armoured cup, a lens, twelve lights round it that go out as it counts, and
        /// two clamshell shutters that swing right back over its sides.</summary>
        void BuildTurret(Material steel, Material bright, Material dark, Material ochre)
        {
            Transform slung = SiegeYard.Node(body, "Slung", new Vector3(0f, -1.6f, 1f), new Vector3(0f, -56f, 0f)), swivel = SiegeYard.Node(slung, "Swivel", Vector3.zero), ball = SiegeYard.Node(swivel, "Turret", new Vector3(0f, -1.85f, 0.35f));
            Grey("Bridge_TurretNeck").Fill(1.6f, 0.9f, 1.6f).Put(slung);
            for (int s = -1; s <= 1; s += 2) SiegeYard.Put(swivel, "Yoke", Foundry.Hull("sapper yoke", new Foundry.Rib(-0.35f, 0.3f, 1.9f, 0.1f), new Foundry.Rib(0.35f, 0.3f, 1.7f, 0.1f)), steel, new Vector3(s * 1.72f, -1f, 0.35f));
            SiegeYard.Put(swivel, "Yoke head", Foundry.Hull("sapper yoke head", new Foundry.Rib(-0.55f, 3.6f, 0.4f, 0.14f), new Foundry.Rib(0.55f, 3.6f, 0.4f, 0.14f)), steel, new Vector3(0f, -0.2f, 0.35f));
            Kitbash.Join(swivel, ball);
            Transform cup = SiegeYard.Node(ball, "Cup", Vector3.zero);
            SiegeYard.Put(cup, "Cup", Foundry.Lathe("sapper cup", 18, new Vector2(-1.35f, 0f), new Vector2(-1.3f, 0.7f), new Vector2(-0.6f, 1.25f), new Vector2(0.55f, 1.36f), new Vector2(0.85f, 1.24f), new Vector2(0.85f, 0.98f), new Vector2(0.2f, 0.82f), new Vector2(0.1f, 0f)), dark);
            SiegeYard.Put(cup, "Bezel", Foundry.Lathe("sapper bezel", 18, new Vector2(0.4f, 0.8f), new Vector2(0.62f, 0.8f), new Vector2(0.62f, 0.9f), new Vector2(0.4f, 0.9f)), bright);
            for (int s = -1; s <= 1; s += 2) SiegeYard.Put(cup, "Trunnion", MeshKit.Prism(10, 0.42f, 0.5f), bright, new Vector3(s * 1.5f, 0f, 0f), new Vector3(0f, 90f, 0f));
            Grey("SpaceExcalibur_Tiny_Thrusters").Fill(1.2f, 0.7f, 0.6f).Put(cup, new Vector3(0f, 0f, -1.35f));
            // A guard over the lens: six blades in from the rim.
            for (int k = 0; k < 6; k++) SiegeYard.Put(cup, "Blade", Foundry.Rod("sapper lens blade", 5, 0.11f, 0.05f, new Vector3(0f, 1.2f, 0.75f), new Vector3(0f, 0.95f, 1.15f), new Vector3(0f, 0.42f, 1.28f)), steel, Vector3.zero, new Vector3(0f, 0f, 30f + k * 60f));
            Kitbash.Join(cup);
            Heart("Sensor", 100, Lens, 0.74f, 0f);
            Lamp(Core.T, Foundry.Lathe("sapper lens ring", 18, new Vector2(0.1f, 0.9f), new Vector2(0.16f, 0.9f), new Vector2(0.16f, 0.98f), new Vector2(0.1f, 0.98f)), Vector3.zero);
            Ride(Core, SiegeYard.Node(ball, "Lens", new Vector3(0f, 0f, 0.45f)));
            for (int i = 0; i < Ticks; i++) { float a = Mathf.PI * 0.5f - (i + 0.5f) * Tunnel.TwoPi / Ticks; ticks[i] = SiegeYard.Put(ball, "Tick", MeshKit.Box(new Vector3(0.2f, 0.12f, 0.1f)), Look.Glow(Fuse, 1.4f), Forge.Polar(a, 1.11f, 0.86f), new Vector3(0f, 0f, a * Mathf.Rad2Deg)).GetComponent<MeshRenderer>(); }
            for (int i = 0; i < 2; i++)
            {
                float up = i == 0 ? 1f : -1f;
                Transform lid = SiegeYard.Node(ball, "Shutter", Vector3.zero);
                Vector3 At(float u, float v, float r) { float az = Mathf.Lerp(-1.4f, 1.4f, u), e = v * 1.4f; return new Vector3(Mathf.Cos(e) * Mathf.Sin(az), up * Mathf.Sin(e), Mathf.Cos(e) * Mathf.Cos(az)) * r; }
                SiegeYard.Put(lid, "Shell", Foundry.Sheet("sapper shutter" + i, 12, 6, (u, v) => At(u, v, 1.46f), (u, v) => 0.12f), ochre);
                SiegeYard.Put(lid, "Edge", Foundry.Sheet("sapper shutter edge" + i, 12, 1, (u, v) => At(u, 0.01f + v * 0.14f, 1.56f), (u, v) => 0.08f), dark);
                for (int k = -1; k <= 1; k++) { int n = k; SiegeYard.Put(lid, "Rib", Foundry.Sheet($"sapper shutter rib{i}{k}", 1, 6, (u, v) => At(0.5f + n * 0.26f + (u - 0.5f) * 0.07f, 0.16f + v * 0.8f, 1.57f), (u, v) => 0.09f), bright); }
                Kitbash.Join(lid);
                shutters[i] = Bones.Bend(lid, Vector3.left * up, 0f, 96f, 2.6f, 0.8f);
            }
            eye = Bones.Gun(swivel, ball, 50f, 28f, 28f, 110f);
        }

        /// <summary>A demolition charge: a ribbed drum in a clamp frame, with as many lit bars as its number.</summary>
        internal static void Charge(Transform on, int number)
        {
            MeshKit.Child(on, "Drum", Foundry.Lathe("charge drum", 10, new Vector2(-0.66f, 0f), new Vector2(-0.66f, 0.4f), new Vector2(-0.52f, 0.5f), new Vector2(-0.2f, 0.5f), new Vector2(-0.16f, 0.44f), new Vector2(0.16f, 0.44f), new Vector2(0.2f, 0.5f), new Vector2(0.52f, 0.5f), new Vector2(0.66f, 0.4f), new Vector2(0.66f, 0f)), Skins.Of(Surface.Plate, new Color(0.42f, 0.13f, 0.08f), 3.4f, 0.08f), Vector3.zero, new Vector3(90f, 0f, 0f));
            Forge.Weld(on, "Clamps", Bare, 0f, s =>
            {
                for (int e = -1; e <= 1; e += 2) { s.Box(new Vector3(0f, e * 0.58f, 0f), new Vector3(1.24f, 0.2f, 1.15f)).Box(new Vector3(e * 0.56f, 0f, 0f), new Vector3(0.14f, 1.2f, 0.5f)); s.Rod(new Vector3(e * 0.3f, 0.62f, -0.1f), new Vector3(e * 0.12f, 1.05f, -0.1f), 0.07f, 5); }
            });
            if (number > 0) Forge.Weld(on, "Number", new Color(1f, 0.72f, 0.2f), 2.2f, s => { for (int k = 0; k < number; k++) s.Box(new Vector3((k % 3 - (Mathf.Min(number, 3) - 1) * 0.5f) * 0.3f, number > 3 ? 0.2f - 0.4f * (k / 3) : 0f, -0.55f), new Vector3(0.14f, number > 3 ? 0.3f : 0.62f, 0.08f)); });
        }

        // ---------------------------------------------------------------- the fight

        static Vector3 Rest(int i) => new Vector3((i == 0 ? -1f : 1f) * 2.9f, -2.5f, 5f);

        /// <summary>The hand goes to its rack, shuts on a charge and brings it out.</summary>
        IEnumerator Take(int arm, int from)
        {
            Arm a = arms[arm];
            a.World = false; a.Goal = racked[from].localPosition + new Vector3(arm == 0 ? -0.9f : 0.9f, -0.5f, 0.4f); a.Shut = 0f;
            yield return Wait(0.3f);
            a.Shut = 0.55f;
            racked[from].gameObject.SetActive(false);
            a.Load.gameObject.SetActive(true);
            AudioHub.I.Play(Sfx.Hit, 0.35f, 1.1f);
            a.Goal = Rest(arm) + new Vector3(0f, 0.4f, -1.4f);       // drawn back, ready
        }

        /// <summary>It is flung toward its place; the charge leaves the open hand.</summary>
        IEnumerator Fling(int arm, float angle, float wait)
        {
            Arm a = arms[arm];
            yield return Wait(wait);
            a.World = true; a.Goal = CentrePos + new Vector3(Mathf.Cos(angle) * R * 0.85f, Mathf.Sin(angle) * R * 0.85f, -6f);
            a.Bones.Kick((SiegeYard.Within(a.Bones.T, a.Goal) - a.Bones.T.localPosition).normalized * 16f);
            a.Shut = 0f;
            a.Load.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.Hit, 0.5f, 0.75f);
            yield return Wait(0.32f);
            a.World = false; a.Goal = Rest(arm); a.Shut = 1f;
        }

        protected override IEnumerator Round()
        {
            int charges = Halved ? 6 : 3;
            float way = Random.value < 0.5f ? 1f : -1f, every = Halved ? 0.82f : 0.98f, plant = Halved ? 0.36f : 0.42f, fuse = 1.05f;
            // Shutters back first: it cannot arm them and cover itself at once.
            const float ready = 0.62f;
            count.Show(ready + plant * 3f + fuse + every * (charges - 1) + 0.5f);
            left01 = 1f;
            StartCoroutine(Take(0, 0));
            yield return Wait(0.14f);
            StartCoroutine(Take(1, 1));
            yield return Wait(ready - 0.14f);
            float first = G.Player.Angle;
            var angles = new float[charges];
            for (int i = 0; i < charges; i++) angles[i] = first + way * i * Tunnel.TwoPi / 3f;
            // One hand and then the other, whichever side they go to.
            for (int i = 0; i < charges; i++) left[i] = CentrePos + new Vector3(i % 2 == 0 ? 1.5f : -1.5f, -2f, -4f);
            G.AddHazard(Countdown.Create(G.HazardRoot, left, angles, plant * 3f + fuse, every, plant, Fuse));
            for (int i = 0; i < 3; i++)
            {
                int arm = i % 2;
                left[i] = arms[arm].Load.position;
                StartCoroutine(Fling(arm, angles[i], 0f));
                if (i == 1) StartCoroutine(Reload(0, 2));
                yield return Wait(plant);
            }
            if (charges > 3) StartCoroutine(Second(angles, plant * 3f + fuse, every, plant));
            // Counting: the ring of lights runs down, a share of it to a blast.
            for (int i = 0; i < charges; i++)
            {
                left01 = 1f - (i + 1f) / charges;
                AudioHub.I.Play(Sfx.Ping, 0.6f, 0.9f - 0.05f * i);
                yield return Wait(i == 0 ? fuse : every);
            }
            yield return Wait(0.5f);
            count.Hide();
            // Shutters to: it drives its boring head into its own bridge, and throws you the pieces.
            foreach (Transform t in racked) t.gameObject.SetActive(true);
            for (int k = 0; k < (Halved ? 3 : 2); k++)
            {
                bore.Go();
                turning = 900f;
                AudioHub.I.Play(Sfx.Roll, 0.5f, 0.6f);
                while (!bore.Landed) yield return null;
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f);
                Juice.I.Shake(0.25f);
                Vector3 bite = drums[2].TransformPoint(new Vector3(0f, 0f, 1.6f));
                Effects.I.Debris(bite, Stone, 9, 1.4f);
                Effects.I.Sparks(bite, Work, 10);
                Hurl(G.Player.Angle, Stone, 1.15f, 13f);
                yield return Wait(0.42f);
            }
            turning = 60f;
            yield return Wait(0.7f);
        }

        IEnumerator Reload(int arm, int from)
        {
            Arm a = arms[arm];
            yield return Wait(0.02f);
            a.Load.gameObject.SetActive(true); racked[from].gameObject.SetActive(false); a.Shut = 0.55f;
        }

        /// <summary>The second three, each thrown the moment its place is clear.</summary>
        IEnumerator Second(float[] angles, float fuse, float every, float plant)
        {
            float next = fuse - plant * 3f + 0.25f;
            for (int i = 3; i < 6; i++)
            {
                int arm = i % 2;
                StartCoroutine(Take(arm, i));
                yield return Wait(Mathf.Max(0.45f, i == 3 ? next : every));
                left[i] = arms[arm].Load.position;
                StartCoroutine(Fling(arm, angles[i], 0f));
            }
        }

        /// <summary>It has gone through one of the bridge's ends: a leg loses its hold and hangs, and the rest take the weight.</summary>
        protected override IEnumerator HalfTime()
        {
            Warn();
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.6f);
            for (int i = 0; i < 3; i++) Vfx.I.Fireball(spans[1].position + new Vector3(-R * (1f + 0.4f * i), 0f, -2f), 2.4f, Fuse);
            Leg lost = legs[2];
            lost.Dead = true; lost.Bones.Limp = true;
            frame.Kick(new Vector3(0f, -5f, 0f), new Vector3(0f, 0f, -55f));
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseOut(t / 0.9f);
                spans[1].localRotation = Quaternion.Euler(0f, 0f, 9f * e + 2f * Mathf.Sin(t * 9f) * (1f - e));
                yield return null;
            }
        }

        protected override void OnHalved()
        {
            wounds.gameObject.SetActive(true);
            Effects.I.Debris(CentrePos + new Vector3(0f, 2f, -2f), Ochre, 10, 1.5f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying;
            Around.Fade(backlight, CurrentZ - Z);
            if (!dying) CoreOpen = count.Open(Core);
            bool open = CoreOpen || dying;
            bore.Tick(dt);
            foreach (Skeleton.Hinge s in shutters) s.Aim = open ? 90f : 0f;
            for (int i = 0; i < Ticks; i++) Look.Fade(ticks[i], open ? (i < Mathf.CeilToInt(left01 * Ticks - 0.01f) ? Fuse * 2.2f : new Color(0.05f, 0.04f, 0.04f)) : Fuse * 0.25f, Color.black, 0.999f);
            // It leans its whole weight along its own length into the bore; at rest it sits low and square on its legs.
            Vector3 ahead = Quaternion.Euler(0f, 236f, 0f) * Vector3.forward;
            frame.Shift = ahead * bore.Mix(0f, -0.9f, 1.3f) + new Vector3(0f, (Halved ? -0.7f : 0f) + bore.Mix(0f, 0.25f, 0f), 0f);
            frame.Lean = new Vector3(0f, 0f, (Halved ? -6f : 0f) + bore.Mix(0f, -3f, 4f));
            for (int k = 0; k < 3; k++) drums[k].Rotate(0f, 0f, (k % 2 == 0 ? 1f : -1f) * Mathf.Lerp(turning, 60f, bore.Busy ? 0f : 0.6f) * dt, Space.Self);
            eye.Track(G.Player.Position);
            foreach (Leg l in legs)
            {
                if (l.Dead) continue;
                l.Bones.Reach = SiegeYard.Within(l.Bones.T, l.Grip.position);
                foreach (Skeleton.Hinge j in l.Jaws) j.Aim = 0f;
            }
            if (legs[2].Dead) foreach (Skeleton.Hinge j in legs[2].Jaws) j.Aim = 44f;
            for (int i = 0; i < 2; i++)
            {
                Arm a = arms[i];
                a.Bones.Reach = a.World ? SiegeYard.Within(a.Bones.T, a.Goal) : a.Goal;
                foreach (Skeleton.Hinge f in a.Fingers) f.Aim = 44f * (1f - a.Shut);
            }
            if (Halved && (smoke -= dt) < 0f) { smoke = 0.13f; Vfx.I.Burn(body.TransformPoint(new Vector3(-3.6f, 0.5f, -1f)), 1.6f, Random.value); }
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.5f, lit ? 0.6f : 0.5f);

        /// <summary>The last charge is still clamped in its own hand. The lights run down once more.</summary>
        protected override IEnumerator Die()
        {
            foreach (Transform t in racked) t.gameObject.SetActive(false);
            left01 = 1f;
            Arm a = arms[1];
            arms[0].World = a.World = false;
            arms[0].Load.gameObject.SetActive(false);
            arms[0].Goal = Rest(0);
            a.Load.gameObject.SetActive(true);
            a.Shut = 0.55f;
            a.Goal = new Vector3(3.4f, -2.8f, 4.2f);
            yield return Wait(0.4f);
            // It wrenches at the arm to be rid of it: held poses, each harder than the last; the other hand comes over to help.
            float next = 0f, pull = 0f;
            int tug = 0;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                float u = t / 1.9f;
                if (t >= pull)
                {
                    pull = t + 0.38f;
                    a.Goal = tug % 2 == 0 ? new Vector3(4.6f, -3.4f + tug * 0.3f, 4.8f) : new Vector3(2.2f, -2.2f, 5.6f);
                    frame.Kick(new Vector3(tug % 2 == 0 ? 2f : -2f, -1f, 0f), new Vector3(0f, 0f, (tug % 2 == 0 ? -20f : 20f) * (1f + u)));
                    tug++;
                }
                arms[0].World = true; arms[0].Goal = a.Load.position; arms[0].Shut = u > 0.6f ? 0.5f : 0f;
                left01 = 1f - Mathf.Clamp01(u * 1.08f);
                heldLamp.enabled = Mathf.Repeat(t * Mathf.Lerp(3f, 13f, u), 1f) < 0.5f;
                if (t >= next) { next = t + Mathf.Lerp(0.34f, 0.07f, u); AudioHub.I.Play(Sfx.Ping, 0.6f, 0.8f + 0.4f * u); }
                if (Random.value < 0.12f) Vfx.I.Fireball(CentrePos + new Vector3(Random.Range(-R, R) * 0.7f, Random.Range(-1.5f, 1.5f), -2f), 0.9f, Fuse);
                yield return null;
            }
            left01 = 0f;
            heldLamp.enabled = true;
            yield return Wait(0.35f);
            Vfx.I.Fireball(a.Load.position, 4.2f, Fuse);
            Breakup.I.Wreck(hang, CentrePos + new Vector3(R * 0.5f, -1f, 0f), Vector3.zero, 2f, 2.2f, 0.5f, 90);
            hang.gameObject.SetActive(false);
            Core.T.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.55f);
            Juice.I.Shake(1f);
            Juice.I.Flash(new Color(1f, 0.7f, 0.4f), 0.5f);
            Juice.I.HitStop(0.1f);
            // And what was left of the bridge comes down after it.
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                for (int s = 0; s < 2; s++)
                {
                    float d = s == 0 ? 1f : -1f;
                    spans[s].localRotation = Quaternion.Euler(0f, 0f, (s == 1 ? 9f : 0f) - d * 52f * Tunnel.EaseInOut(t / 1.5f));
                    spans[s].localPosition += new Vector3(0f, -16f * t * Time.deltaTime, 0f);
                }
                if (Random.value < 0.2f) Effects.I.Debris(CentrePos + new Vector3(Random.Range(-R, R) * 1.6f, R, 0f), Stone, 3, 1.5f);
                yield return null;
            }
        }
    }

    /// <summary>
    /// The Sapper's count: a charge to each third of the ring, wearing its number in lit bars, laid one after the other and
    /// fired in that order. Each blast fills its whole third, so there is always one place left: where the last one was.
    /// </summary>
    public sealed class Countdown : Standing
    {
        const float Third = Mathf.PI / 3f, Blast = 0.3f, Flight = 0.42f;
        sealed class One { public Transform T, Edges; public MeshRenderer Lamp; public bool Landed, Blown; }
        readonly List<One> all = new List<One>();
        float[] angles;
        float every, plant;
        Vector3[] from;

        public static Countdown Create(Transform parent, Vector3[] from, float[] angles, float fuse, float every, float plant, Color color)
        {
            Countdown c = New<Countdown>(parent, "Countdown", fuse, (angles.Length - 1) * every + Blast, false);
            c.from = from; c.angles = angles; c.every = every; c.plant = plant;
            for (int i = 0; i < angles.Length; i++)
            {
                var o = new One { T = new GameObject("Charge " + (i + 1)).transform };
                o.T.SetParent(c.transform, false);
                o.T.localRotation = Quaternion.Euler(0f, 0f, c.At(i) * Mathf.Rad2Deg - 90f);
                Sapper.Charge(o.T, i + 1);
                o.Lamp = MeshKit.Child(o.T, "Lamp", MeshKit.Octa(0.26f, 0.26f, 0.24f), Look.Glow(color, 2.6f), new Vector3(0f, -0.95f, -0.2f), Vector3.zero).GetComponent<MeshRenderer>();
                // What it will reach: two trip lines out from near the middle, either side of its third.
                o.Edges = new GameObject("Reach").transform;
                o.Edges.SetParent(c.transform, false);
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = angles[i] + s * (Third - 0.02f);
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Tunnel.RingRadius;
                    MeshKit.Child(o.Edges, "Line", MeshKit.Pyramid(4, 0.1f, Tunnel.RingRadius * 0.9f), Signals.Marking, d * 1.32f, new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f));
                }
                o.Edges.gameObject.SetActive(false);
                c.all.Add(o);
            }
            c.Draw(0f);
            return c;
        }

        // Set a little apart when a third gets a second one.
        float At(int i) => angles[i] + (angles.Length > 3 ? (i < 3 ? -0.17f : 0.17f) : 0f);
        float When(int i) => WarnTime + i * every;
        float Planted(int i) => i < 3 ? i * plant : When(i - 3) + 0.25f;       // a second one goes down as soon as its place is clear

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (p.magnitude < 0.5f) return false;
            float a = Mathf.Atan2(p.y, p.x);
            for (int i = 0; i < angles.Length; i++)
                if (at >= When(i) && at < When(i) + Blast && Mathf.Abs(Tunnel.Delta(angles[i], a)) < Third + hull * 0.5f) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            for (int i = 0; i < all.Count; i++)
            {
                One o = all[i];
                float left = When(i) - Age, down = Age - Planted(i);
                bool there = down > 0f && left > 0f;
                o.T.gameObject.SetActive(there);
                if (there)
                {
                    float k = Mathf.Clamp01(down / Flight);
                    // It lies on the wall just ahead of the ring, where no wing tip reaches it.
                    o.T.localPosition = Vector3.Lerp(from[i], Tunnel.Ring(At(i)) * 1.25f + new Vector3(0f, 0f, 5f), Tunnel.EaseOut(k));
                    o.T.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.3f, k);
                    if (k >= 1f && !o.Landed) { o.Landed = true; AudioHub.I.Play(Sfx.Hit, 0.6f, 0.7f + 0.1f * (i % 3)); }
                }
                // Quick for the next to go, slow for the ones behind it.
                bool next = left < every, blink = Mathf.Repeat(Age * (left < 0.5f ? 12f : next ? 6f : 1.6f), 1f) < 0.55f;
                o.Lamp.transform.localScale = Vector3.one * (blink ? 1.4f : 0.5f);
                o.Edges.gameObject.SetActive(there && next && blink);
                if (left > 0f || o.Blown) continue;
                o.Blown = true;
                // The whole third goes up, from the wall in to where the reach ends.
                for (int k = 0; k < 7; k++) Vfx.I.Fireball(Tunnel.Ring(angles[i] + Mathf.Lerp(-0.86f, 0.86f, k / 6f)) * (k % 2 == 0 ? 1.02f : 0.78f), k % 2 == 0 ? 1.5f : 1.1f, new Color(1f, 0.5f, 0.2f));
                Effects.I.Debris(Tunnel.Ring(angles[i]), new Color(0.4f, 0.3f, 0.3f), 8, 1.2f);
                AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.75f + 0.1f * (i % 3));
                Juice.I.Shake(0.35f);
            }
        }
    }

    /// <summary>
    /// Stage 15, THE GAOLER: a black high-sterned prison cruiser, bow on, a ram bolted to its prow and on its deck a bridge
    /// tower over an armoured signal furnace, towing seven cell hulls from a turning tow ring at its stern. It drops a cage round your ship and marches it about the ring; the
    /// tower's mast shows how many bars that coupling wears, the coupling turns red, and the cage is walked past it. Shoot it and the cage falls away, the cell hull
    /// goes free, and the furnace opens. When the furnace is shot out it lets its whole block go and keeps the chains: Gaoler.Second.cs (RSG-T313).
    /// </summary>
    public sealed partial class Gaoler : KitBoss
    {
        static readonly Color Black = new Color(0.34f, 0.38f, 0.46f), Link_ = new Color(0.33f, 0.36f, 0.41f), Iron = new Color(0.2f, 0.24f, 0.29f), Dark = new Color(0.07f, 0.085f, 0.11f), Flame = new Color(1f, 0.58f, 0.12f), Bars = new Color(0.75f, 1f, 0.3f), Cabin = new Color(1f, 0.62f, 0.26f);
        static readonly Color Cold = new Color(0.7f, 0.86f, 1f), Live = new Color(1f, 0.1f, 0.07f);
        const int Blocks = 7;

        /// <summary>Only the coupling that matches the lamp can be hurt.</summary>
        sealed class Match : Lock { public Part Now; public override bool Open(Part p) => p == Now && p.Alive; }

        /// <summary>A cell hull on its three-link tow, and the coupling that holds it.</summary>
        sealed class Block { public Transform T; public Skeleton.Chain Tow; public Skeleton.Hinge Left, Right; public Skeleton.Hinge[] Jaws; public MeshRenderer Light; public MeshRenderer[] Pips; public float Angle, Was; public bool Free; }
        readonly Part[] couplings = new Part[Blocks];
        readonly Block[] blocks = new Block[Blocks];
        readonly Skeleton.Hinge[] shutters = new Skeleton.Hinge[2], bays = new Skeleton.Hinge[2];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        readonly Transform[] muzzles = new Transform[2];
        Match match;
        Timed lamp;
        CellCage cell;
        Skeleton.Float frame;
        Transform ship, wounds, backlight;
        MeshRenderer beam;
        readonly List<MeshRenderer> signs = new List<MeshRenderer>();
        float turn, strain, smoke, drop, side = 1f;
        int last;

        protected override float Uptime => 0.4f;

        protected override void Build()
        {
            Body.Radius = R * 0.62f;
            Material steel = Skins.Of(Surface.Plate, new Color(0.17f, 0.19f, 0.235f), 5.8f, 0.05f), pale = Skins.Of(Surface.Plate, new Color(0.36f, 0.39f, 0.45f), 4.8f, 0.06f), dark = Skins.Of(Surface.Plate, new Color(0.075f, 0.085f, 0.11f), 5.1f, 0.04f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.4f, 0.58f, 0.72f), 0.5f, R * 4.6f);
            BuildTow(steel, pale, dark);
            Transform berth = NewNode("Berth");
            // Three quarters on and nose down, so the length of her and her high stern stand up behind the prow.
            ship = SiegeYard.Node(berth, "Cruiser", Vector3.zero, new Vector3(-13f, 206f, 0f));
            frame = Bones.Hang(berth, 0.6f, 0.8f);
            frame.Breath = 0.18f; frame.Roll = 0.7f;
            BuildShip(steel, pale, dark);
            Guard(match = new Match(), couplings);
            Guard(lamp = new Timed(4f), Core);
            BuildFlails(steel, pale, dark);
        }

        static Kitbash.Job Hull_(string part) => Kitbash.Of(part).Paint(Livery.Grey, Black, 0f);

        void BuildShip(Material steel, Material pale, Material dark)
        {
            SiegeYard.Ship(ship, "VoidWhale", 11, Livery.Grey, 12.6f, 1.4f, new Vector3(0f, 0.2f, -1.4f), t =>
            {
                Hull_("VoidWhale_Main_Body").Fill(5.2f, 3f, 9f).Put(t);
                Hull_("GalacticLeopard_Main_Tail").Fill(4f, 5f, 4f).Put(t, new Vector3(0f, 1.2f, -4.4f));
                Hull_("VoidWhale_Parts_Bridge").Fill(3.4f, 1.3f, 2.4f).Put(t, new Vector3(0f, 2.4f, -1.4f));
            });
            // The ram: a bolted chisel of plate under and before her own bow, on two long shoes, with a lit edge to it.
            Transform ram = prow = SiegeYard.Node(ship, "Ram", new Vector3(0f, -1.35f, 4f));
            SiegeYard.Put(ram, "Chisel", Foundry.Hull("gaoler ram", new Foundry.Rib(-1.4f, 3.5f, 1.8f, 0.4f), new Foundry.Rib(0.8f, 3f, 1.9f, 0.45f, 0.05f), new Foundry.Rib(2.6f, 1.6f, 1.3f, 0.35f, -0.15f), new Foundry.Rib(4.3f, 0.22f, 0.5f, 0.06f, -0.45f)), steel);
            Hull_("StriderOx_Thruster").Fill(1.1f, 0.6f, 2.6f).Put(ram, new Vector3(0f, 0.95f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 3; k++) SiegeYard.Plate(ram, 1.1f, 1.35f, 1.25f, 0.16f, new Vector3(s * (1.62f - 0.42f * k), 0.05f - 0.08f * k, 0f + 1.15f * k), new Vector3(s, 0.1f, 0.36f + 0.12f * k), Vector3.up, k == 1 ? steel : dark, pale, dark);
                SiegeYard.Put(ram, "Shoe", Foundry.Hull("gaoler shoe", new Foundry.Rib(-4.6f, 0.4f, 0.5f, 0.1f), new Foundry.Rib(-1f, 0.6f, 0.8f, 0.14f), new Foundry.Rib(1.2f, 0.3f, 0.5f, 0.1f)), dark, new Vector3(s * 2f, -0.4f, 0f));
            }
            Kitbash.Join(ram);
            // The bridge tower amidships, out of her own kind of parts, a gun on its roof and the signal mast to one side.
            Transform tower = SiegeYard.Node(ship, "Tower", new Vector3(0f, 2.1f, 0.4f));
            Hull_("Bridge_Pillar").Fill(3f, 2.6f, 2.8f).Put(tower, new Vector3(0f, 1.1f, -0.2f));
            Hull_("VoidWhale_Main_Ridge").Fill(3.6f, 1.1f, 4.4f).Put(tower, new Vector3(0f, 0.1f, -1f));
            Kitbash.Of("VoidWhale_Parts_Bridge").Fill(4.4f, 1.7f, 3.4f).Paint(Livery.Grey, Black, 1.6f).Put(tower, new Vector3(0f, 3f, 0.1f));
            Hull_("Bridge_Extra").Fill(0.8f, 2.4f, 1.4f).Put(tower, new Vector3(1.75f, 1.4f, -0.4f));
            Hull_("Storage_AntennaShort").Tall(2.6f).Put(tower, new Vector3(1.3f, 4.8f, -0.9f));
            Hull_("Bridge_TurretHexagonal").Fill(1.5f, 0.35f, 1.5f).Put(tower, new Vector3(-0.4f, 3.95f, -0.2f));
            Hull_("Bridge_TurretRockets").Fill(1.1f, 0.8f, 1.3f).Put(tower, new Vector3(-0.4f, 4.45f, -0.1f));
            Kitbash.Join(tower);
            Transform mast = SiegeYard.Node(ship, "Signal mast", new Vector3(-2.35f, 2.2f, 1.1f));
            SiegeYard.Put(mast, "Post", Foundry.Hull("gaoler mast", new Foundry.Rib(-0.2f, 0.9f, 4.6f, 0.12f), new Foundry.Rib(0.1f, 0.7f, 4.3f, 0.12f)), dark, new Vector3(0f, 2.1f, 0f));
            for (int k = 0; k < 2; k++) Hull_("Bridge_TurretsArm").Fill(0.4f, 0.4f, 1.6f).Put(mast, new Vector3(0.9f, 1f + 2f * k, -0.2f), new Vector3(0f, 90f, 0f));
            Kitbash.Join(mast);
            for (int k = 0; k < Blocks; k++) signs.Add(SiegeYard.Put(mast, "Signal bar", MeshKit.Box(new Vector3(0.52f, 0.26f, 0.12f)), Look.Lit(Dark), new Vector3(0f, 0.45f + 0.55f * k, 0.16f)).GetComponent<MeshRenderer>());

            // The signal furnace in the tower's foot: rods in a rack, sunk in an armoured box behind two blast doors, one up and one down.
            Transform post = furnace = SiegeYard.Node(ship, "Furnace", new Vector3(0f, 2.75f, 2.5f)), house = SiegeYard.Node(post, "House", Vector3.zero);
            for (int e = -1; e <= 1; e += 2)
            {
                SiegeYard.Put(house, "Wall", Foundry.Hull("gaoler wall", new Foundry.Rib(-1.4f, 0.5f, 2.9f, 0.12f), new Foundry.Rib(0.5f, 0.5f, 2.7f, 0.12f), new Foundry.Rib(0.85f, 0.3f, 2.3f, 0.1f)), steel, new Vector3(e * 1.62f, 0f, 0f));
                SiegeYard.Put(house, "Lintel", Foundry.Hull("gaoler lintel", new Foundry.Rib(-1.4f, 3.5f, 0.42f, 0.1f), new Foundry.Rib(0.5f, 3.4f, 0.42f, 0.1f)), steel, new Vector3(0f, e * 1.24f, 0f));
                Hull_("StriderOx_Thruster").Fill(0.6f, 1.6f, 2.4f).Put(house, new Vector3(e * 2.05f, -0.4f, -0.5f));
            }
            SiegeYard.Put(house, "Back", MeshKit.Box(new Vector3(3.2f, 2.4f, 0.2f)), dark, new Vector3(0f, 0f, -0.35f));
            for (int k = 0; k < 5; k++) SiegeYard.Put(house, "Rack", MeshKit.Box(new Vector3(0.1f, 2.1f, 0.3f)), dark, new Vector3(-1.2f + 0.6f * k, 0f, 0.12f));
            Kitbash.Join(house);
            Transform fire = NewNode("Furnace");
            for (int k = 0; k < 4; k++) Lamp(fire, MeshKit.Prism(8, 0.19f, 1.9f), new Vector3(-0.9f + 0.6f * k, 0f, 0f)).localRotation = Quaternion.Euler(90f, 0f, 0f);
            Core = new Part { Name = "Lamp", T = fire, Hp = 100, Max = 100, Color = Flame, Size = 2.2f };
            Ride(Core, rods = SiegeYard.Node(post, "Rods", new Vector3(0f, 0f, 0.1f)));
            for (int i = 0; i < 2; i++)
            {
                float up = i == 0 ? 1f : -1f;
                Transform leaf = SiegeYard.Node(post, "Blast door", new Vector3(0f, up * 1.12f, 0.72f));
                SiegeYard.Put(leaf, "Slab", Foundry.Hull("gaoler blast door", new Foundry.Rib(-0.1f, 2.76f, 1.08f, 0.1f), new Foundry.Rib(0.16f, 2.5f, 0.86f, 0.1f)), pale, new Vector3(0f, up * -0.56f, 0f));
                for (int k = -1; k <= 1; k++) SiegeYard.Put(leaf, "Stiffener", Foundry.Hull("gaoler stiffener", new Foundry.Rib(-0.06f, 0.22f, 0.9f, 0.04f), new Foundry.Rib(0.12f, 0.12f, 0.7f, 0.04f)), dark, new Vector3(k * 0.85f, up * -0.56f, 0.2f));
                SiegeYard.Put(leaf, "Hinge", Foundry.Rod("gaoler hinge bar", 7, 0.13f, 0.13f, new Vector3(-1.4f, 0f, 0f), Vector3.zero, new Vector3(1.4f, 0f, 0f)), dark);
                Kitbash.Join(leaf);
                shutters[i] = Bones.Bend(leaf, Vector3.left * up, 0f, 112f, 2.4f, 0.75f);
            }
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                // The cage's bays: a long hatch under each side of her bow.
                Transform bay = SiegeYard.Node(ship, "Cage bay", new Vector3(s * 2.55f, -0.9f, 1.6f), new Vector3(0f, 0f, s * 24f));
                Hull_("GalacticLeopard_Parts_Silo").Fill(1.2f, 1.3f, 4f).Put(bay);
                Kitbash.Join(bay);
                Transform hatch = SiegeYard.Node(bay, "Hatch", new Vector3(0f, 0.6f, 2.05f));
                SiegeYard.Put(hatch, "Plate", Foundry.Hull("gaoler hatch", new Foundry.Rib(0f, 1.25f, 1.25f, 0.2f, -0.62f), new Foundry.Rib(0.2f, 1.05f, 1.05f, 0.2f, -0.62f)), steel);
                SiegeYard.Put(hatch, "Bar", MeshKit.Box(new Vector3(0.9f, 0.1f, 0.1f)), Look.Glow(Bars, 1.3f), new Vector3(0f, -0.95f, 0.24f));
                bays[i] = Bones.Bend(hatch, Vector3.left, 0f, 105f, 2.6f, 0.7f);
                // And a twin gun on each shoulder.
                Transform mount = SiegeYard.Node(ship, "Mount", new Vector3(s * 2.35f, 1.35f, 0.6f)), barrel = SiegeYard.Node(mount, "Barrels", new Vector3(0f, 0.5f, 0.3f));
                Hull_("Bridge_TurretHexagonal").Fill(1.3f, 0.4f, 1.3f).Put(mount);
                Hull_("GalacticLeopard_Parts_Turret").Fill(1f, 0.7f, 1.3f).Put(mount, new Vector3(0f, 0.45f, 0f));
                for (int e = -1; e <= 1; e += 2) Hull_("CraizanStar_TurretBarrel").Fill(0.22f, 0.3f, 2f).Pivot(0f, 0f, -0.8f).Put(barrel, new Vector3(e * 0.24f, 0f, 0f));
                Kitbash.Join(barrel);
                muzzles[i] = SiegeYard.Node(barrel, "Muzzle", new Vector3(0f, 0f, 1.9f));
                guns[i] = Bones.Gun(mount, barrel, 55f, 30f, 40f, 130f);
            }
            // Running lights down her sides.
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 4; k++) SiegeYard.Put(ship, "Running light", MeshKit.Box(new Vector3(0.1f, 0.14f, 0.5f)), Look.Glow(Bars, 1.4f), new Vector3(s * 3.05f, -0.1f, 1.6f - 2f * k));
            }
            wounds = SiegeYard.Node(ship, "Wounds", Vector3.zero);
            for (int k = 0; k < 8; k++)
            {
                SiegeYard.Put(wounds, "Ember", MeshKit.Octa(0.4f, 0.06f, 0.07f), Look.Glow(new Color(1f, 0.36f, 0.07f), 1.9f), new Vector3(2.1f + 0.28f * (k % 3), 1.2f - 0.36f * k, 2.4f - 0.5f * k), new Vector3(0f, 40f, k * 71f));
                SiegeYard.Put(wounds, "Torn", Foundry.Rod("gaoler torn", 5, 0.1f, 0f, Vector3.zero, new Vector3(0.3f, 0.25f, 0.1f), new Vector3(0.8f, 0.2f, 0.4f)), dark, new Vector3(2.2f, 1f - 0.36f * k, 2.2f - 0.5f * k), new Vector3(0f, 0f, k * 47f));
            }
            wounds.gameObject.SetActive(false);
            beam = MeshKit.Child(post, "Lamp Glow", Look.HaloCard, Look.Halo(Flame, 0.7f), new Vector3(0f, 0f, 1.5f), new Vector3(0f, 180f, 0f), 5f).GetComponent<MeshRenderer>();
        }

        /// <summary>At her stern a tow ring that turns, seven braced booms out from it, a coupling on the end of each with two jaws, a lock
        /// in its face and one to seven bars to know it by, and from every coupling a three-link tow and a cell hull.</summary>
        void BuildTow(Material steel, Material pale, Material dark)
        {
            Transform ring = SiegeYard.Node(Hull, "Tow ring", Vector3.zero);
            var spokes = new Transform[Blocks];
            Hull_("Cylinderical_WarpRing").Fill(7.6f, 7.6f, 1.3f).Put(ring, new Vector3(0f, 0f, 3.6f));
            for (int i = 0; i < Blocks; i++)
            {
                float a = i * Tunnel.TwoPi / Blocks + 0.2f;
                Vector3 root = Forge.Polar(a, 3.5f, 3.5f), tip = Forge.Polar(a, R * 0.86f, -0.2f), along = tip - root;
                Quaternion q = Quaternion.LookRotation(along, Vector3.back);
                // Each boom on its own bearing in the ring, so that it can come round, or off.
                spokes[i] = SiegeYard.Node(ring, "Bearing", Vector3.zero);
                Transform boom = booms[i] = SiegeYard.Node(spokes[i], "Boom", root, q);
                Vector3 In(Vector3 v) => Quaternion.Inverse(q) * (v - root);
                Hull_("StriderOx_Arm").Fill(0.9f, 1.4f, along.magnitude + 0.8f).Put(boom, new Vector3(0f, 0f, along.magnitude * 0.5f));
                Hull_("Cylinderical_Joint").Fill(1.1f, 1.1f, 1.1f).Put(boom);
                for (int e = -1; e <= 1; e += 2) SiegeYard.Put(boom, "Brace", Foundry.Rod("gaoler boom brace" + i + e, 6, 0.13f, 0.09f, In(Forge.Polar(a + e * 0.36f, 3.6f, 3.5f)), In(Forge.Polar(a + e * 0.17f, R * 0.68f, 1.8f)), In(tip)), dark);
                Kitbash.Join(boom);
                tips[i] = SiegeYard.Node(boom, "Tip", new Vector3(0f, 0f, along.magnitude));
            }
            Kitbash.Join(ring, spokes);
            for (int i = 0; i < Blocks; i++)
            {
                float a = i * Tunnel.TwoPi / Blocks + 0.2f;
                Part k = couplings[i] = WeakPoint("Coupling " + (i + 1), a, 0.36f, 5, Cold, 1f, -0.8f, 1.2f);
                k.Form = 1;
                // The node's +y looks at the middle.
                Transform on = k.T, head = SiegeYard.Node(on, "Head", Vector3.zero);
                SiegeYard.Put(head, "Drum", Foundry.Lathe("gaoler coupling", 6, new Vector2(-0.12f, 0.6f), new Vector2(-0.25f, 0.75f), new Vector2(-0.2f, 0.98f), new Vector2(0.35f, 1.05f), new Vector2(0.7f, 0.8f), new Vector2(0.7f, 0f)), steel);
                Hull_("VoidWhale_Parts_Box").Fill(0.8f, 0.8f, 1.3f).Put(head, new Vector3(0f, 0.95f, 0.45f), new Vector3(90f, 0f, 0f));
                Kitbash.Join(head);
                // The lock: three bolts sunk in a six-sided block, and a plate beside it with the coupling's number in bars.
                SiegeYard.Put(on, "Lock plate", MeshKit.Box(new Vector3(1.05f, 0.95f, 0.1f)), dark, new Vector3(0f, 0f, -0.14f));
                for (int e = -1; e <= 1; e++) Lamp(on, MeshKit.Box(new Vector3(0.18f, 0.66f, 0.14f)), new Vector3(e * 0.32f, 0f, -0.22f));
                for (int e = -1; e <= 1; e += 2) SiegeYard.Put(on, "Guard", Foundry.Hull("gaoler lock guard", new Foundry.Rib(-0.1f, 1.3f, 0.2f, 0.05f), new Foundry.Rib(0.25f, 1.4f, 0.26f, 0.05f)), pale, new Vector3(0f, e * 0.52f, -0.26f));
                SiegeYard.Put(on, "Number plate", MeshKit.Box(new Vector3(0.62f, 1.36f, 0.1f)), dark, new Vector3(1.15f, 0.35f, -0.12f));
                var pips = new MeshRenderer[i + 1];
                for (int n = 0; n <= i; n++) pips[n] = SiegeYard.Put(on, "Bar", MeshKit.Box(new Vector3(0.44f, 0.1f, 0.08f)), Look.Glow(Cold, 0.9f), new Vector3(1.15f, 0.35f + (n - i * 0.5f) * 0.18f, -0.19f)).GetComponent<MeshRenderer>();
                var b = blocks[i] = new Block { Angle = a, Pips = pips, Jaws = new Skeleton.Hinge[2] };
                for (int e = 0; e < 2; e++)
                {
                    float s = e == 0 ? -1f : 1f;
                    Transform jaw = SiegeYard.Node(on, "Jaw", new Vector3(s * 0.75f, -0.45f, 0.1f));
                    SiegeYard.Put(jaw, "Hook", Foundry.Rod("gaoler jaw" + e, 7, 0.24f, 0.13f, Vector3.zero, new Vector3(s * 0.22f, -0.55f, 0f), new Vector3(s * 0.05f, -1.05f, 0f), new Vector3(s * -0.5f, -1.2f, 0f)), pale);
                    b.Jaws[e] = Bones.Bend(jaw, Vector3.forward * s, -4f, 58f, 3.4f, 0.6f);
                }
                MakeBlock(b, i, steel, pale, dark);
            }
        }

        /// <summary>A cell hull on its tow: an armoured lighter with two barred doors toward you and the cells lit behind them.</summary>
        void MakeBlock(Block b, int i, Material steel, Material pale, Material dark)
        {
            var way = new Vector3(Mathf.Cos(b.Angle), Mathf.Sin(b.Angle), 0.42f);
            Transform on = Hull;
            var links = new Transform[3];
            for (int k = 0; k < 3; k++)
            {
                links[k] = k == 0 ? SiegeYard.Node(on, "Tow link", Forge.Polar(b.Angle, R * 1.13f, -0.5f), Quaternion.LookRotation(way, Vector3.back)) : SiegeYard.Node(on, "Tow link", new Vector3(0f, 0f, 0.95f));
                on = links[k];
                SiegeYard.Put(on, "Bar", Foundry.Hull("gaoler link", new Foundry.Rib(-0.2f, 0.42f, 0.3f, 0.08f), new Foundry.Rib(0.45f, 0.26f, 0.2f, 0.05f), new Foundry.Rib(1.05f, 0.4f, 0.3f, 0.08f)), pale);
                SiegeYard.Put(on, "Pin", MeshKit.Prism(8, 0.27f, 0.62f), dark, Vector3.zero, k % 2 == 0 ? new Vector3(90f, 0f, 0f) : new Vector3(0f, 90f, 0f));
                Kitbash.Join(on);
            }
            b.Tow = Bones.String(links, 1.5f, 0.85f, 0.06f);
            b.T = SiegeYard.Node(links[2], "Cell hull", new Vector3(0f, 0f, 3.5f));
            Transform shell = SiegeYard.Node(b.T, "Shell", Vector3.zero);
            // Up is the side that faces you. A trough of armour with the cells in it, blunt ends, a keel and a little drive of its own.
            for (int e = -1; e <= 1; e += 2)
            {
                Hull_("VoidWhale_Main_Side").Fill(0.95f, 1.9f, 5f).Mirror(e < 0).Put(shell, new Vector3(e * 1.5f, -0.1f, 0f));
                Hull_("VoidWhale_Main_Corner").Fill(3.2f, 1.7f, 1.3f).Put(shell, new Vector3(0f, -0.1f, e * 2.3f), new Vector3(0f, e < 0 ? 180f : 0f, 0f));
                SiegeYard.Put(shell, "Frame", Foundry.Hull("gaoler frame", new Foundry.Rib(-0.14f, 3.9f, 0.34f, 0.1f), new Foundry.Rib(0.14f, 3.9f, 0.34f, 0.1f)), pale, new Vector3(0f, 0.86f, e * 1.75f));
            }
            Hull_("Storage_Cap").Fill(2.4f, 0.9f, 4.4f).Put(shell, new Vector3(0f, -0.95f, 0f), new Vector3(0f, 0f, 180f));
            SiegeYard.Put(shell, "Floor", MeshKit.Box(new Vector3(2.2f, 0.2f, 3.4f)), dark, new Vector3(0f, -0.5f, 0f));
            for (int k = -1; k <= 1; k++) SiegeYard.Put(shell, "Deck", MeshKit.Box(new Vector3(2.2f, 0.7f, 0.12f)), dark, new Vector3(0f, 0f, k * 0.85f));
            SiegeYard.Put(shell, "Deck", MeshKit.Box(new Vector3(0.12f, 0.7f, 3.3f)), dark);
            Kitbash.Join(shell);
            b.Light = SiegeYard.Put(b.T, "Cell Light", MeshKit.Box(new Vector3(2.05f, 0.08f, 3.2f)), Look.Glow(Cabin, 0.9f), new Vector3(0f, -0.34f, 0f)).GetComponent<MeshRenderer>();
            for (int e = 0; e < 2; e++)
            {
                float s = e == 0 ? -1f : 1f;
                Transform leaf = SiegeYard.Node(b.T, "Door", new Vector3(s * 1.16f, 0.72f, 0f));
                for (int k = 0; k < 6; k++) SiegeYard.Put(leaf, "Bar", MeshKit.Box(new Vector3(1.1f, 0.13f, 0.1f)), pale, new Vector3(-s * 0.55f, 0f, -1.45f + 0.58f * k));
                for (int k = 0; k < 2; k++) SiegeYard.Put(leaf, "Rail", MeshKit.Box(new Vector3(0.15f, 0.18f, 3.3f)), steel, new Vector3(-s * (0.06f + 1f * k), 0f, 0f));
                Kitbash.Join(leaf);
                Skeleton.Hinge h = Bones.Bend(leaf, Vector3.back * s, 0f, 112f, 1.4f, 0.7f);
                if (e == 0) b.Left = h; else b.Right = h;
            }
            b.Was = b.Angle;
        }

        // ---------------------------------------------------------------- the fight

        /// <summary>So many bars on the mast, and the coupling that wears as many shown the same colour.</summary>
        void Sign(int bars, Color c)
        {
            for (int k = 0; k < Blocks; k++) signs[k].sharedMaterial = k < bars ? Look.Glow(c, 2.2f) : Look.Lit(Dark);
            for (int i = 0; i < Blocks; i++) foreach (MeshRenderer p in blocks[i].Pips) if (p != null) p.sharedMaterial = i + 1 == bars ? Look.Glow(c, 2.2f) : Look.Glow(Cold, 0.9f);
        }

        /// <summary>One coupling's lock runs hot and can be broken; the rest stay cold. None: all shut.</summary>
        void Unlock(Part key)
        {
            match.Now = key;
            foreach (Part k in couplings) k.Color = k == key ? Live : Cold;
        }

        Part NextCoupling()
        {
            // The live one nearest a comfortable march away.
            Part best = null; float bestOff = 99f;
            for (int i = 0; i < Blocks; i++)
            {
                Part k = couplings[(i + last) % Blocks];
                if (!k.Alive) continue;
                float off = Mathf.Abs(Mathf.Abs(Tunnel.Delta(G.Player.Angle, k.WorldAngle(Spin))) - 1.45f);
                if (off < bestOff) { bestOff = off; best = k; }
            }
            return best;
        }

        protected override IEnumerator Round()
        {
            Part key = NextCoupling();
            if (key == null) { yield return Bare(); yield break; }
            // The colour first, and a breath to read it.
            last++;
            Unlock(null);
            Sign(System.Array.IndexOf(couplings, key) + 1, Live);
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.7f);
            drop = 1f;
            yield return Wait(0.35f);
            float at = G.Player.Angle, to = Tunnel.Delta(at, key.WorldAngle(Spin)), way = Mathf.Sign(to), rate = Halved ? 1.3f : 0.95f;
            const float shut = 1.15f;
            // The march: to the coupling, a halt there, on past it, back, and a halt again.
            var walk = new List<Vector2> { new Vector2(0f, at), new Vector2(shut + 0.25f, at) };
            void Step(float angle, float halt)
            {
                Vector2 was = walk[walk.Count - 1];
                walk.Add(new Vector2(was.x + Mathf.Abs(angle - was.y) / rate, angle));
                if (halt > 0f) walk.Add(new Vector2(walk[walk.Count - 1].x + halt, angle));
            }
            Step(at + to, 0.9f);
            Step(at + to + way * 1.25f, 0.1f);
            Step(at + to, 1.1f);
            Step(at + to - way * 0.8f, 0f);
            frame.Kick(new Vector3(0f, 1.6f, 1.5f), new Vector3(-16f, 0f, 0f));
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f);
            G.AddHazard(cell = CellCage.Create(G.HazardRoot, walk, shut, Halved, Bars));
            yield return Wait(shut);
            drop = 0f;
            Unlock(key);
            float hold = walk[walk.Count - 1].x - shut, spit = 1.6f;
            for (float t = 0f; t < hold && key.Alive; t += Time.deltaTime)
            {
                // Halved, it fires in through the bars now and then.
                if (Halved && (spit -= Time.deltaTime) < 0f) { spit = 2.2f; StartCoroutine(Volley(2, 0.2f, 13f)); }
                yield return null;
            }
            Unlock(null);
            if (key.Alive) { cell.Open(); yield return Wait(0.8f); yield break; }
            yield return Bare();
        }

        /// <summary>From one shoulder and then the other.</summary>
        IEnumerator Volley(int shots, float every, float speed)
        {
            for (int i = 0; i < shots; i++)
            {
                int g = i % 2;
                guns[g].Fire(0.4f);
                Effects.I.Muzzle(muzzles[g].position, Flame, 0.7f);
                StartCoroutine(AimedBurst(() => muzzles[g].position, 1, 0.05f, speed));
                yield return Wait(every);
            }
        }

        protected override void OnPartDestroyed(Part p)
        {
            if (p.Form == 2) { WinchGone(p); return; }
            if (cell != null && !cell.Dead) cell.Open();
            for (int i = 0; i < Blocks; i++) if (couplings[i] == p) Release(blocks[i]);
            Effects.I.Debris(PartPos(p), Link_, 10, 1.5f);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.5f);
            strain = 1f;
            frame.Kick(Vector3.zero, new Vector3(0f, 0f, 24f * Mathf.Sign(PartPos(p).x)));
        }

        /// <summary>A cell hull goes free: the jaws spring, its doors swing back, and it drifts out of the fight with its lights on.</summary>
        void Release(Block b)
        {
            if (b.Free) return;
            b.Free = true;
            b.Left.Aim = b.Right.Aim = 106f;
            foreach (Skeleton.Hinge j in b.Jaws) j.Aim = 54f;
            b.Light.sharedMaterial = Look.Glow(new Color(0.5f, 1f, 0.75f), 1.1f);
            Vector3 way = (b.T.position - CentrePos).normalized;
            Drifter.Loose(b.T, transform.parent, way * 3f, way * 5f + new Vector3(0f, 0f, 5f), new Vector3(7f, 11f, 14f), 5f);
            Breakup.I.Wreck(b.Tow[0], b.Tow[0].position, Vector3.zero, 1f, 1.4f, 0f, 8, 0f);
            b.Tow[0].gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.PowerUp, 0.4f, 0.6f);
        }

        /// <summary>Out of the cage, with the furnace open.</summary>
        IEnumerator Bare()
        {
            Sign(0, Live);
            lamp.Show(4.1f);
            yield return Wait(0.9f);
            frame.Kick(new Vector3(0f, 0f, 2.5f), Vector3.zero);
            Hurl(G.Player.Angle, Iron, 1.25f, 12f);
            yield return Wait(0.9f);
            yield return Volley(Halved ? 5 : 3, 0.17f, 15f);
            yield return Wait(0.6f);
            if (Halved) { frame.Kick(new Vector3(0f, 0f, 2.5f), Vector3.zero); Hurl(G.Player.Angle, Iron, 1.25f, 13f); }
            yield return Wait(1.2f);
            turn += Tunnel.TwoPi / Blocks * 0.5f;      // the tow ring turns half a place
            strain = 1f;
            AudioHub.I.Play(Sfx.Roll, 0.5f, 0.5f);
            yield return Wait(0.6f);
        }

        protected override void OnHalved()
        {
            wounds.gameObject.SetActive(true);
            side = -1f;
            Vfx.I.Fireball(ship.TransformPoint(new Vector3(2.4f, 0.4f, 1f)), 2.2f, Flame);
            Effects.I.Debris(CentrePos + new Vector3(-2f, 1f, -2f), Iron, 10, 1.5f);
            frame.Kick(new Vector3(2f, 0f, 2f), new Vector3(10f, 0f, 45f));
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            strain = Mathf.MoveTowards(strain, 0f, dt * 0.8f);
            if (Form == 2) { PoseFlails(dt); return; }
            bool dying = State == St.Dying;
            foreach (Block b in blocks)
            {
                if (b.Free) continue;
                // The hulls ride out on their tows and hold there; when the ring turns they drag behind it, then come up and settle.
                float gone = Mathf.DeltaAngle(b.Was * Mathf.Rad2Deg, (b.Angle + Spin) * Mathf.Rad2Deg);
                b.Was = Mathf.LerpAngle(b.Was * Mathf.Rad2Deg, (b.Angle + Spin) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 1.5f)) * Mathf.Deg2Rad;
                b.Tow.Bend = new Vector3(6f * Mathf.Sin(FightTime * 0.7f + b.Angle * 2f), Mathf.Clamp(gone * 1.1f, -34f, 34f), 0f);
                foreach (Skeleton.Hinge j in b.Jaws) j.Aim = 0f;
            }
            guns[0].Track(G.Player.Position); guns[1].Track(G.Player.Position);
            foreach (Skeleton.Hinge h in bays) h.Aim = drop > 0f ? 100f : 0f;
            if (dying) return;
            CoreOpen = lamp.Open(Core);
            Spin = Mathf.Lerp(Spin, turn, 1f - Mathf.Exp(-dt * 3.2f));
            foreach (Skeleton.Hinge s in shutters) s.Aim = CoreOpen ? 104f : 0f;
            Vector2 you = (Vector2)G.Player.Position / Tunnel.RingRadius;
            // The bow swings after you, slowly, for she is long; halved, she carries a list she can't trim.
            frame.Lean = new Vector3(you.y * 6f, -you.x * 7f, Halved ? 7f : -you.x * 3f);
            frame.Shift = new Vector3(-you.x * 0.25f, Halved ? -0.3f : 0f, 0f);
            Look.Fade(beam, Flame * (CoreOpen ? 0.9f : 0.12f), Color.black, 0.999f);
            if (Halved && (smoke -= dt) < 0f) { smoke = 0.12f; Vfx.I.Burn(ship.TransformPoint(new Vector3(2.4f, 0.9f, 1.2f)), 1.7f, Random.value); }
        }

        /// <summary>Its couplings release. All down the line the cell doors open and lifeboats launch; behind them the lamp goes
        /// out, and the cruiser rolls over, empty, and burns.</summary>
        protected override IEnumerator Die()
        {
            if (Form == 2) { yield return DieArmed(); yield break; }
            Sign(Blocks, new Color(0.2f, 1f, 0.5f));
            foreach (Skeleton.Hinge s in shutters) s.Aim = 104f;
            float next = 0.2f, launch = 0.5f;
            int k = 0, boats = 0;
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                if (t > next && k < Blocks)
                {
                    next += 0.24f;
                    Block b = blocks[k];
                    if (!b.Free)
                    {
                        for (int n = 0; n < 2; n++) Lifeboat(b.T.position + new Vector3(n - 0.5f, 0f, -1.5f), (b.T.position - CentrePos).normalized, n);
                        couplings[k].T.gameObject.SetActive(false);
                        Release(b);
                        frame.Kick(Vector3.zero, new Vector3(0f, 0f, k % 2 == 0 ? 14f : -14f));
                    }
                    k++;
                    AudioHub.I.Play(Sfx.Hit, 0.8f, 0.5f);
                }
                if (t > launch && boats < 10)
                {
                    // From the hulks beyond it too.
                    launch += 0.22f;
                    float a = boats * 2.4f;
                    Lifeboat(CentrePos + new Vector3(Mathf.Cos(a) * 15f, Mathf.Sin(a) * 11f, 16f + 2f * boats), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), boats);
                    boats++;
                }
                float e = Tunnel.EaseInOut((t - 0.8f) / 2.4f);
                Look.Fade(beam, Flame * 0.9f * (Mathf.PerlinNoise(t * 15f, 1f) > 0.5f ? 1f - e : 0f), Color.black, 0.999f);
                frame.Lean = new Vector3(-14f * e, 0f, side * 38f * e);
                frame.Shift = new Vector3(0f, -2.4f * e, 5f * e);
                if (Random.value < 0.09f + 0.12f * e) { Vfx.I.Fireball(CentrePos + new Vector3(Random.Range(-4f, 4f), Random.Range(-4f, 4f), -1f), Random.Range(0.8f, 1.7f), Flame); AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.6f, 1f)); }
                yield return null;
            }
            foreach (MeshRenderer r in Core.T.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Look.Lit(Dark);
            yield return Wait(0.3f);
            Blast(6f);
        }

        /// <summary>A small boat with its drive lit, away outward and up the lane past you, its wake running out to a point.</summary>
        void Lifeboat(Vector3 at, Vector3 outward, int seed)
        {
            Transform t = new GameObject("Lifeboat").transform;
            t.position = at;
            Vector3 vel = outward * (5f + seed % 3) + new Vector3(0f, 1.5f, -11f - seed % 4);
            t.rotation = Quaternion.LookRotation(vel);
            Forge.Weld(t, "Boat", new Color(0.6f, 0.4f, 0.2f), 0f, s => s.Tube(new[] { new Vector3(0f, 0f, -0.9f), new Vector3(0f, 0f, 0.3f), new Vector3(0f, 0f, 1.1f) }, new[] { 0.42f, 0.5f, 0.1f }, 7, 0.8f).Box(new Vector3(0f, 0.42f, -0.1f), new Vector3(0.5f, 0.24f, 0.8f)));
            Forge.Weld(t, "Boat Lights", new Color(0.4f, 1f, 0.6f), 2f, s => { for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 0.48f, 0f, 0.3f), new Vector3(0.1f, 0.16f, 0.4f)); });
            Exhaust.Make(t, 0.3f, 3.6f, new Color(0.35f, 0.75f, 1f), new Vector3(0f, 0f, -0.95f), Quaternion.identity);
            Drifter.Loose(t, transform.parent, vel, outward * 3f, Vector3.zero, 4f);
        }
    }

    /// <summary>
    /// The Gaoler's cage: a line of barrier pylons either side of the ship and a barrier at its back, so there is no rolling out. It goes where its
    /// march says, in strides when it is told to, and you go with it. Opened, its back falls off and it drops away.
    /// </summary>
    public sealed class CellCage : Standing
    {
        const float Room = 0.54f, Bar = 0.055f, Back = 0.6f, Wing = 0.11f;     // Wing: what a wing reaches past the hull, so it never crosses a bar unpunished (RSG-T215)
        List<Vector2> walk;
        float openedAt = -1f;
        bool inStep;
        Transform model, door;
        MeshRenderer markA, markB;

        public static CellCage Create(Transform parent, List<Vector2> walk, float shut, bool inStep, Color color)
        {
            CellCage c = New<CellCage>(parent, "Cell Cage", shut, walk[walk.Count - 1].x - shut + 0.1f, true);
            c.walk = walk; c.inStep = inStep;
            c.model = new GameObject("Cage").transform;
            c.model.SetParent(c.transform, false);
            Material iron = Look.Lit(new Color(0.5f, 0.56f, 0.62f), 0.16f), frame = Skins.Grown(Surface.Plate, new Color(0.3f, 0.34f, 0.4f), 1.1f, 0.12f);
            float half = Room + Bar;
            void Weld(Transform on, string name, Material m, System.Action<Sculpt> cut) { var s = new Sculpt(); cut(s); MeshKit.Child(on, name, s.Done("cage"), m, Vector3.zero, Vector3.zero); }
            for (int e = -1; e <= 1; e += 2)
            {
                Transform side = new GameObject("Side").transform;
                side.SetParent(c.model, false);
                side.localRotation = Quaternion.Euler(0f, 0f, e * half * Mathf.Rad2Deg);
                // Four pylons in line, each a tapered post on a heavy foot with an emitter for a head; three live rails run through them.
                for (int k = 0; k < 4; k++)
                {
                    var foot = new Vector3(0.58f, 0f, -0.42f + 0.21f * k);
                    MeshKit.Child(side, "Pylon", Foundry.Hull("cage pylon", new Foundry.Rib(0f, 0.1f, 0.1f, 0.025f), new Foundry.Rib(0.1f, 0.1f, 0.1f, 0.025f), new Foundry.Rib(0.14f, 0.055f, 0.06f, 0.015f), new Foundry.Rib(0.64f, 0.05f, 0.05f, 0.015f), new Foundry.Rib(0.68f, 0.09f, 0.09f, 0.02f), new Foundry.Rib(0.77f, 0.06f, 0.06f, 0.02f)), k % 3 == 0 ? iron : frame, foot, new Vector3(0f, 90f, 0f));
                    for (int n = 0; n < 3; n++) MeshKit.Child(side, "Collar", MeshKit.Prism(8, 0.05f, 0.05f), iron, foot + new Vector3(0.24f + 0.17f * n, 0f, 0f), new Vector3(0f, 90f, 0f));
                    MeshKit.Child(side, "Head", MeshKit.Octa(0.03f, 0.03f, 0.03f), Look.Glow(color, 2.2f), foot + new Vector3(0.79f, 0f, 0f), Vector3.zero);
                }
                for (int n = 0; n < 3; n++) MeshKit.Child(side, "Rail", MeshKit.Box(new Vector3(0.022f, 0.022f, 0.64f)), Look.Glow(color, 2f), new Vector3(0.82f + 0.17f * n, 0f, -0.105f), Vector3.zero);
                Weld(side, "Sill", frame, s => s.Box(new Vector3(0.6f, 0f, -0.1f), new Vector3(0.06f, 0.09f, 0.78f)));
            }
            c.door = new GameObject("Barrier").transform;
            c.door.SetParent(c.model, false);
            for (int k = 0; k < 3; k++) MeshKit.Child(c.door, "Hoop", MeshKit.Arc(Back - 0.028f, Back + 0.028f, -half, half * 2f, 8, 0.07f), frame, new Vector3(0f, 0f, -0.42f + 0.32f * k), Vector3.zero);
            Weld(c.door, "Rungs", iron, s => { for (int k = -3; k <= 3; k++) { float a = k * half * 0.31f; s.Rod(Forge.Polar(a, Back, -0.46f), Forge.Polar(a, Back, 0.26f), 0.022f, 6); } });
            Weld(c.door, "Lock", frame, s => s.Box(new Vector3(Back - 0.01f, 0f, -0.49f), new Vector3(0.12f, 0.17f, 0.1f)));
            MeshKit.Child(c.door, "Edge", MeshKit.Arc(Back + 0.02f, Back + 0.04f, -half, half * 2f, 8, 0.03f), Look.Glow(color, 2f), new Vector3(0f, 0f, -0.47f), Vector3.zero);
            float at = walk[0].y;
            c.markA = Mark(c.transform, at - half, 0.09f); c.markB = Mark(c.transform, at + half, 0.09f);
            c.Draw(0f);
            return c;
        }

        /// <summary>The coupling is gone: nothing of it is solid any more.</summary>
        public void Open()
        {
            if (openedAt >= 0f) return;
            openedAt = Age;
            Hold = Mathf.Max(0f, Age - WarnTime) + 0.9f;
            AudioHub.I.Play(Sfx.Hit, 1f, 0.7f);
            AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.8f);
            Effects.I.Sparks(Tunnel.Ring(AngleAt(Age)) * 0.6f, new Color(1f, 0.8f, 0.4f), 10);
        }

        float AngleAt(float at)
        {
            for (int i = 1; i < walk.Count; i++)
            {
                if (at > walk[i].x) continue;
                float k = Mathf.Clamp01((at - walk[i - 1].x) / Mathf.Max(0.001f, walk[i].x - walk[i - 1].x)), run = Mathf.Abs(walk[i].y - walk[i - 1].y);
                if (inStep && run > 0.05f)
                {
                    // A stride, and a stand.
                    float n = Mathf.Max(1f, Mathf.Round(run / 0.42f)), s = k * n, whole = Mathf.Floor(s);
                    k = (whole + Tunnel.EaseInOut((s - whole) / 0.7f)) / n;
                }
                return Mathf.Lerp(walk[i - 1].y, walk[i].y, k);
            }
            return walk[walk.Count - 1].y;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (openedAt >= 0f) return false;
            float r = p.magnitude, off = Mathf.Abs(Tunnel.Delta(AngleAt(at), Mathf.Atan2(p.y, p.x))), wide = Mathf.Atan(hull / Mathf.Max(0.1f, r));
            if (r > Back - 0.04f - hull && r < 1.36f + hull && Mathf.Abs(off - Room - Bar) < Bar * 0.6f + wide + Wing) return true;
            return Mathf.Abs(r - Back) < 0.03f + hull && off < Room + Bar;
        }

        public override float LaneAt(float angle) => (openedAt >= 0f ? Age - openedAt : Age - LiveTo) > 0.3f ? float.NaN : AngleAt(openedAt >= 0f ? openedAt : Age + 0.08f);      // and until its bars are behind you

        protected override void Draw(float dt)
        {
            float k = Warned01, z = Left01 > 0f && openedAt < 0f ? 46f * Left01 * Left01 : 17f * (1f - k * k), gone = openedAt >= 0f ? Age - openedAt : 0f;
            float a = AngleAt(openedAt >= 0f ? openedAt : Age);
            model.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            // Let go, it runs straight away up the tunnel off the ship, never back at the camera; its barrier falls in toward the middle.
            model.localPosition = new Vector3(0f, 0f, z + 10f * gone + 60f * gone * gone);
            model.localScale = Vector3.one * Tunnel.ConeRadius(Mathf.Max(0f, z));
            if (gone > 0f) { door.localPosition = new Vector3(-0.9f * gone, 0f, -0.6f * gone); door.localRotation = Quaternion.Euler(0f, 160f * gone, 90f * gone); }
            markA.enabled = markB.enabled = Age < WarnTime && Blink;
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 1f, 0.4f); Juice.I.Shake(0.4f); }
    }

    /// <summary>
    /// Stage 14, THE BATTERY: a warship run aground on an asteroid and built into it, unmanned, that never ceased fire. One colossal gun stands
    /// on a carriage across its deck. To load, it swings its breech round to you; six rammers round the breech strike home one after another,
    /// and the breech shuts at the fifth. On the sixth the whole gun trains round until its mouth is on you, and it fires a shell that fills
    /// half the tunnel. Halved, there is a second round behind the first.
    /// </summary>
    public sealed class SiegeBattery : KitBoss
    {
        static readonly Color Dark = new Color(0.07f, 0.06f, 0.09f), Rock = new Color(0.19f, 0.145f, 0.22f), Iron = new Color(0.33f, 0.31f, 0.36f), Breech = new Color(1f, 0.16f, 0.06f), Rose = new Color(1f, 0.3f, 0.55f);
        const int Strikes = 6, Staves = 12;
        const float Long = 11.5f, Bore = 1.15f, Back = -3.9f;      // from the trunnions: to the mouth, across, and to the breech
        static readonly Vector2 Lie = new Vector2(38f, 17f);        // which way it lies to load: round, and up

        sealed class Rammer { public Transform Head, Shell; public MeshRenderer Lamp; public Skeleton.Spring At; public float To = 1f; }
        readonly Rammer[] rams = new Rammer[Strikes];
        readonly Transform[] halves = new Transform[2], barrel = new Transform[2], muzzles = new Transform[2];
        readonly Skeleton.Turret[] turrets = new Skeleton.Turret[2];
        Transform carriage, cradle, tube, wheel, works, wounds, core, backlight;
        Skeleton.Hinge door;
        Skeleton.Spring recoil, slew, lift, spin, shudder;
        Timed breech;
        Vector2 from, goal;
        float train = 1f, swing = 1f, wheelTo, smoke;

        protected override float Uptime => 0.38f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.7f;
            Material steel = Skins.Of(Surface.Plate, new Color(0.23f, 0.23f, 0.28f), 6.1f, 0.05f), pale = Skins.Of(Surface.Plate, new Color(0.4f, 0.39f, 0.44f), 5.1f, 0.06f), dark = Skins.Of(Surface.Plate, new Color(0.09f, 0.08f, 0.11f), 5.4f, 0.04f), brass = Skins.Of(Surface.Plate, new Color(0.42f, 0.25f, 0.1f), 4.1f, 0.07f), warn = Skins.Of(Surface.Hazard, new Color(0.5f, 0.34f, 0.1f), 1.2f, 0.08f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.7f, 0.34f, 0.56f), 0.36f, R * 4.6f);
            BuildRock();
            BuildFort(steel, pale, dark, warn);
            BuildGun(steel, pale, dark, brass, warn);
            from = goal = Lie;
            slew.At = Lie.x; lift.At = Lie.y;
            Guard(breech = new Timed(3f), Core);
        }

        static Kitbash.Job Grey(string part) => Kitbash.Of(part).Paint(Livery.Grey, Iron, 0f);
        static Kitbash.Job Red(string part) => Kitbash.Of(part).Paint(Livery.Red, new Color(0.75f, 0.6f, 0.66f), 0f);

        /// <summary>The rock in two halves, below the gun's line and above and behind it. They are one until the end.</summary>
        void BuildRock()
        {
            Material rock = Skins.Of(Surface.Rock, Rock, 7f, 0.1f);
            for (int h = 0; h < 2; h++)
            {
                float d = h == 0 ? -1f : 1f;
                halves[h] = NewNode(h == 0 ? "Lower Rock" : "Upper Rock");
                MeshKit.Child(halves[h], "Asteroid", Stones.Mesh(R * 1.1f, 2, 0.17f, 4 + h), rock, new Vector3(h == 0 ? 0f : -R * 0.5f, d * R * (h == 0 ? 1.42f : 1.05f), h == 0 ? 1.8f : 7.5f), Vector3.zero).transform.localScale = h == 0 ? new Vector3(1.75f, 0.8f, 1f) : new Vector3(1.2f, 0.62f, 0.7f);
                for (int i = 0; i < 6; i++) MeshKit.Child(halves[h], "Boulder", Stones.Mesh(1.9f, 1, 0.3f, i), rock, new Vector3((i - 2.5f) * R * 0.62f, d * R * ((h == 0 ? 1.16f : 0.95f) + 0.08f * Mathf.Abs(i - 2.5f)), h == 0 ? -2.2f - 0.5f * (i % 2) : 5.6f), new Vector3(i * 31f, i * 47f, i * 60f));
            }
        }

        /// <summary>What was the ship: she lies on her side of the rock, bow to the left, stove in and built over with casemates; two turrets still work.</summary>
        void BuildFort(Material steel, Material pale, Material dark, Material warn)
        {
            Transform low = halves[0], ship = SiegeYard.Node(low, "Hulk", new Vector3(0f, -R * 0.78f, -0.4f), new Vector3(-24f, 0f, -4f));
            Transform hull = SiegeYard.Ship(ship, "VoidWhale", 8, Livery.Red, 19f, 1.3f, Vector3.zero, t =>
            {
                Red("VoidWhale_Main_Body").Fill(5.6f, 2.6f, 9f).Put(t);
                Red("VoidWhale_Main_End").Fill(5.4f, 2.6f, 4.4f).Put(t, new Vector3(0f, 0f, -6.6f));
                Red("VoidWhale_Main_End").Fill(5f, 2.4f, 4.4f).Put(t, new Vector3(0f, 0f, 6.6f));
                Red("VoidWhale_Parts_Bridge").Fill(3f, 1.6f, 2.6f).Put(t, new Vector3(0f, 2f, -5f));
            });
            hull.localRotation = Quaternion.Euler(0f, 258f, 0f);
            works = SiegeYard.Node(low, "Works", Vector3.zero);
            for (int k = -3; k <= 3; k++)
            {
                // Buttresses that pin her to the rock, armour hung between them, a lit gallery along the top.
                if (k != 0) Grey("StriderOx_Thruster").Fill(1f, 2.6f, 2.2f).Put(works, new Vector3(k * 2.35f, -R * 0.98f, -3.4f - 0.1f * Mathf.Abs(k)), new Vector3(0f, 180f, 0f));
                if (k < 3) SiegeYard.Plate(works, 1.7f, 1.5f, 1.7f, 0.16f, new Vector3((k + 0.5f) * 2.35f, -R * 0.98f, -3.5f), new Vector3(0f, 0.3f, -1f), Vector3.up, k % 2 == 0 ? steel : dark, k % 2 == 0 ? warn : pale, dark);
            }
            for (int e = -1; e <= 1; e += 2)
            {
                Grey("Bridge_Pillar").Fill(2.6f, 2.4f, 2.6f).Put(works, new Vector3(e * R * 1.3f, -R * 0.72f, -0.8f));
                Grey("Storage_AntennaShort").Tall(4.6f).Put(works, new Vector3(e * R * 1.52f, -R * 0.2f, 0.6f), new Vector3(0f, 0f, e * -8f));
            }
            Kitbash.Join(works);
            for (int k = -3; k < 3; k++) SiegeYard.Put(works, "Gallery", MeshKit.Box(new Vector3(1.1f, 0.1f, 0.1f)), Look.Glow(Rose, 1.3f), new Vector3((k + 0.5f) * 2.35f, -R * 0.82f, -3.62f));
            wounds = SiegeYard.Node(low, "Wounds", Vector3.zero);
            for (int k = 0; k < 9; k++)
            {
                SiegeYard.Put(wounds, "Ember", MeshKit.Octa(0.5f, 0.07f, 0.08f), Look.Glow(new Color(1f, 0.36f, 0.07f), 1.9f), new Vector3((k - 4f) * 1.5f, -R * (0.86f + 0.1f * Mathf.Sin(k * 4f)), -3.95f), new Vector3(0f, 0f, k * 67f));
                SiegeYard.Put(wounds, "Torn", Foundry.Rod("battery torn", 5, 0.12f, 0f, Vector3.zero, new Vector3(0.1f, 0.4f, -0.3f), new Vector3(0.5f, 0.7f, -0.9f)), dark, new Vector3((k - 4f) * 1.5f + 0.4f, -R * 0.88f, -3.6f), new Vector3(0f, 0f, k * 83f));
            }
            wounds.gameObject.SetActive(false);
            for (int s = 0; s < 2; s++)
            {
                Transform seat = SiegeYard.Node(low, "Turret", new Vector3((s == 0 ? -1f : 1f) * R * 1.3f, -R * 0.5f, -1f), new Vector3(0f, 180f, 0f)), mount = SiegeYard.Node(seat, "House", Vector3.zero), guns = SiegeYard.Node(mount, "Guns", new Vector3(0f, 0.75f, 0.7f));
                Grey("Bridge_TurretHexagonal").Fill(2.6f, 0.5f, 2.6f).Put(seat);
                Red("GalacticLeopard_Parts_Turret").Fill(1.9f, 1.2f, 2.3f).Put(mount, new Vector3(0f, 0.75f, 0f));
                for (int e = -1; e <= 1; e += 2) Grey("CraizanStar_TurretBarrel").Fill(0.34f, 0.44f, 3f).Pivot(0f, 0f, -0.75f).Put(guns, new Vector3(e * 0.4f, 0f, 0f));
                Kitbash.Join(guns);
                muzzles[s] = SiegeYard.Node(guns, "Muzzle", new Vector3(0f, 0f, 2.7f));
                turrets[s] = Bones.Gun(mount, guns, 60f, 50f, 20f, 100f);
            }
        }

        /// <summary>The gun, its mouth along +z of the cradle: a turning carriage with two cheeks, a cradle in its trunnions, a built-up barrel that
        /// slides in the cradle on four recoil rams, and at its back end the breech.</summary>
        void BuildGun(Material steel, Material pale, Material dark, Material brass, Material warn)
        {
            carriage = SiegeYard.Node(NewNode("Gun"), "Carriage", new Vector3(0f, 0f, 0.6f));
            Transform bed = SiegeYard.Node(carriage, "Bed", Vector3.zero);
            Grey("Cylinderical_CoreShort").Fill(6.4f, 6.4f, 1.5f).Put(bed, new Vector3(0f, -4f, 0f), new Vector3(-90f, 0f, 0f));
            for (int e = -1; e <= 1; e += 2)
            {
                SiegeYard.Put(bed, "Cheek", Foundry.Hull("battery cheek plate", new Foundry.Rib(-3.4f, 0.8f, 4.6f, 0.3f), new Foundry.Rib(-1.2f, 0.8f, 3f, 0.3f), new Foundry.Rib(0.6f, 0.75f, 1.8f, 0.3f), new Foundry.Rib(1.1f, 0.6f, 1.1f, 0.3f)), steel, new Vector3(e * 2.55f, 0f, 0f), new Vector3(-90f, 0f, 0f));
                SiegeYard.Put(bed, "Cap", Foundry.Lathe("battery trunnion", 14, new Vector2(-0.6f, 0f), new Vector2(-0.6f, 0.75f), new Vector2(0.4f, 0.95f), new Vector2(0.6f, 0.7f), new Vector2(0.6f, 0f)), brass, new Vector3(e * 2.8f, 0f, 0f), new Vector3(0f, e * 90f, 0f));
                Grey("SpaceExcalibur_Thrusters_Big").Fill(0.7f, 0.7f, 3.2f).Put(bed, new Vector3(e * 2.2f, -2.3f, -1.5f), new Vector3(-65f, 0f, 0f));
                Grey("HyperFalcon_Vents").Fill(1.4f, 0.4f, 1.6f).Put(bed, new Vector3(e * 3.05f, -2.1f, 0f), new Vector3(0f, 0f, e * -90f));
            }
            Kitbash.Join(bed);

            cradle = SiegeYard.Node(carriage, "Cradle", Vector3.zero);
            Transform sleeve = SiegeYard.Node(cradle, "Sleeve", Vector3.zero);
            SiegeYard.Put(sleeve, "Jacket", Foundry.Lathe("battery jacket", 16, new Vector2(-1.9f, 1.5f), new Vector2(-1.9f, 1.95f), new Vector2(-1.4f, 2.15f), new Vector2(0.9f, 2.15f), new Vector2(1.3f, 1.95f), new Vector2(2.7f, 1.8f), new Vector2(2.7f, 1.5f)), steel);
            SiegeYard.Put(sleeve, "Band", Foundry.Lathe("battery jacket band", 16, new Vector2(-0.5f, 2.1f), new Vector2(-0.5f, 2.28f), new Vector2(0.4f, 2.28f), new Vector2(0.4f, 2.1f)), warn);
            for (int k = 0; k < 4; k++) Grey("SpaceExcalibur_Something").Fill(0.8f, 0.6f, 3f).Put(sleeve, Quaternion.Euler(0f, 0f, 45f + k * 90f) * new Vector3(0f, 2.15f, 0.3f), new Vector3(0f, 0f, 45f + k * 90f));
            Kitbash.Join(sleeve);

            tube = SiegeYard.Node(cradle, "Tube", Vector3.zero);
            for (int h = 0; h < 2; h++)
            {
                // Built up from staves under hoops, the top six and the bottom six apart, for the day it splits.
                barrel[h] = SiegeYard.Node(tube, h == 0 ? "Lower staves" : "Upper staves", Vector3.zero);
                for (int i = 0; i < Staves / 2; i++)
                {
                    float a = (h == 0 ? Mathf.PI : 0f) + (i + 0.5f) * Tunnel.TwoPi / Staves, w = Bore * 0.62f;
                    var turnTo = new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f);
                    SiegeYard.Put(barrel[h], "Stave", Foundry.Hull("battery stave", new Foundry.Rib(-2.6f, w * 1.24f, 0.7f, 0.1f, 0.3f), new Foundry.Rib(3.4f, w * 1.2f, 0.62f, 0.1f, 0.24f), new Foundry.Rib(3.6f, w * 1.06f, 0.4f, 0.08f, 0.12f), new Foundry.Rib(Long - 1.9f, w * 0.98f, 0.32f, 0.07f, 0.04f)), i % 2 == 0 ? steel : dark, Forge.Polar(a, Bore), turnTo);
                    for (int k = 0; k < 4; k++) SiegeYard.Put(barrel[h], "Hoop", Foundry.Hull("battery hoop" + k, new Foundry.Rib(-0.3f, w * 1.3f, 0.5f, 0.05f, 0.34f - 0.06f * k), new Foundry.Rib(0.3f, w * 1.3f, 0.5f, 0.05f, 0.34f - 0.06f * k)), k % 2 == 0 ? brass : pale, Forge.Polar(a, Bore, 3.6f + 1.75f * k), turnTo);
                    // The muzzle brake: a heavy ring with slots through it.
                    SiegeYard.Put(barrel[h], "Lip", Foundry.Hull("battery lip", new Foundry.Rib(-0.75f, w * 1.36f, 0.75f, 0.12f, 0.3f), new Foundry.Rib(-0.3f, w * 1.44f, 0.95f, 0.14f, 0.38f)), pale, Forge.Polar(a, Bore, Long - 1f), turnTo);
                    SiegeYard.Put(barrel[h], "Lip", Foundry.Hull("battery lip fore", new Foundry.Rib(0.1f, w * 1.44f, 0.95f, 0.14f, 0.38f), new Foundry.Rib(0.75f, w * 1.3f, 0.62f, 0.12f, 0.22f)), pale, Forge.Polar(a, Bore, Long - 1f), turnTo);
                    if (i % 2 == 0) SiegeYard.Put(barrel[h], "Bridge", MeshKit.Box(new Vector3(w * 0.5f, 0.5f, 0.6f)), dark, Forge.Polar(a, Bore + 0.3f, Long - 1.1f), turnTo);
                }
                Kitbash.Join(barrel[h]);
            }
            SiegeYard.Put(tube, "Bore", Foundry.Lathe("battery bore", 14, new Vector2(Long - 0.5f, Bore * 0.98f), new Vector2(Long - 4f, Bore * 0.8f), new Vector2(Long - 4f, 0f)), Look.Lit(new Color(0.02f, 0.015f, 0.02f)));

            // The breech rides the tube, so it goes back with every shot.
            Transform end = SiegeYard.Node(tube, "Breech", new Vector3(0f, 0f, Back)), ring = SiegeYard.Node(end, "Ring", Vector3.zero);
            SiegeYard.Put(ring, "Block", Foundry.Lathe("battery breech", 18, new Vector2(0.3f, 0f), new Vector2(0.3f, 1.4f), new Vector2(-0.25f, 1.5f), new Vector2(-0.25f, 2.05f), new Vector2(0.2f, 2.3f), new Vector2(1.5f, 2.3f), new Vector2(2f, 1.7f)), steel, Vector3.zero);
            for (int k = 0; k < 12; k++) SiegeYard.Put(ring, "Lug", Foundry.Hull("battery lug", new Foundry.Rib(-0.2f, 0.42f, 0.4f, 0.06f), new Foundry.Rib(0.5f, 0.5f, 0.5f, 0.08f)), k % 3 == 0 ? brass : pale, Forge.Polar(k * Tunnel.TwoPi / 12f, 1.85f, -0.3f), new Vector3(0f, 0f, k * 30f - 90f));
            Kitbash.Join(ring);
            Heart("Breech", 100, Breech, 1f, 0f);
            Lamp(Core.T, Foundry.Lathe("battery hot ring", 18, new Vector2(-0.12f, 1.28f), new Vector2(-0.12f, 1.46f), new Vector2(0.1f, 1.46f), new Vector2(0.1f, 1.28f)), Vector3.zero);
            core = SiegeYard.Node(end, "Chamber", new Vector3(0f, 0f, -0.18f), new Vector3(0f, 180f, 0f));
            Ride(Core, core);
            // The breech block, a screw plug with steps cut in it, on a carrier arm hinged at the ring's side.
            Transform arm = SiegeYard.Node(end, "Carrier", new Vector3(2.15f, 0f, -0.55f));
            SiegeYard.Put(arm, "Plug", Foundry.Lathe("battery plug", 16, new Vector2(-0.55f, 0f), new Vector2(-0.55f, 0.5f), new Vector2(-0.4f, 0.6f), new Vector2(-0.35f, 1.5f), new Vector2(-0.05f, 1.6f), new Vector2(0.15f, 1.32f), new Vector2(0.55f, 1.2f), new Vector2(0.55f, 0f)), pale, new Vector3(-2.15f, 0f, -0.1f));
            for (int k = 0; k < 6; k++) SiegeYard.Put(arm, "Thread", Foundry.Hull("battery thread", new Foundry.Rib(-0.1f, 0.5f, 0.3f, 0.05f), new Foundry.Rib(0.25f, 0.5f, 0.2f, 0.05f)), brass, new Vector3(-2.15f, 0f, -0.5f) + Forge.Polar(k * Mathf.PI / 3f, 1.15f), new Vector3(0f, 0f, k * 60f - 90f));
            SiegeYard.Put(arm, "Arm", Foundry.Hull("battery carrier", new Foundry.Rib(-0.25f, 2.6f, 0.75f, 0.15f), new Foundry.Rib(0.1f, 2.8f, 0.95f, 0.15f)), dark, new Vector3(-1.1f, 0f, -0.7f));
            SiegeYard.Put(arm, "Pin", Foundry.Rod("battery pin", 8, 0.26f, 0.26f, new Vector3(0f, -0.85f, 0f), Vector3.zero, new Vector3(0f, 0.85f, 0f)), brass);
            Kitbash.Join(arm);
            door = Bones.Bend(arm, Vector3.up, -2f, 128f, 1.9f, 0.7f);

            // Round the breech a loading wheel that steps on with each strike, and six rammers that drive the charge home.
            wheel = SiegeYard.Node(end, "Loading wheel", new Vector3(0f, 0f, 1.6f));
            Transform race = SiegeYard.Node(wheel, "Race", Vector3.zero);
            SiegeYard.Put(race, "Rim", Foundry.Lathe("battery wheel", 24, new Vector2(-0.3f, 2.5f), new Vector2(-0.3f, 2.75f), new Vector2(0.3f, 2.75f), new Vector2(0.3f, 2.5f), new Vector2(-0.3f, 2.5f)), dark);
            for (int k = 0; k < 24; k++) SiegeYard.Put(race, "Tooth", MeshKit.Box(new Vector3(0.24f, 0.26f, 0.5f)), brass, Forge.Polar(k * Tunnel.TwoPi / 24f, 2.82f), new Vector3(0f, 0f, k * 15f - 90f));
            Kitbash.Join(race);
            for (int i = 0; i < Strikes; i++)
            {
                float a = Mathf.PI * 0.5f - i * Tunnel.TwoPi / Strikes;
                var m = rams[i] = new Rammer();
                m.Shell = SiegeYard.Node(wheel, "Charge", Forge.Polar(a, 3.1f, 0.4f));
                Red("Cylinderical_Cell").Fill(0.95f, 0.95f, 2.6f).Put(m.Shell);
                Transform cylinder = SiegeYard.Node(end, "Rammer", Forge.Polar(a, 3.1f, -1.1f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f)), casing = SiegeYard.Node(cylinder, "Casing", Vector3.zero);
                SiegeYard.Put(casing, "Cylinder", Foundry.Lathe("battery rammer", 12, new Vector2(-0.8f, 0.3f), new Vector2(-0.8f, 0.6f), new Vector2(-0.6f, 0.72f), new Vector2(-0.35f, 0.72f), new Vector2(-0.3f, 0.6f), new Vector2(0.7f, 0.6f), new Vector2(0.75f, 0.72f), new Vector2(1f, 0.72f), new Vector2(1f, 0.3f)), steel);
                SiegeYard.Put(casing, "Bracket", Foundry.Hull("battery bracket", new Foundry.Rib(-0.3f, 0.7f, 1f, 0.1f), new Foundry.Rib(0.7f, 0.8f, 1.2f, 0.1f)), dark, new Vector3(0f, -0.85f, 0.1f));
                Kitbash.Join(casing);
                m.Head = SiegeYard.Node(cylinder, "Head", Vector3.zero);
                SiegeYard.Put(m.Head, "Rod", Foundry.Lathe("battery ram rod", 10, new Vector2(-1f, 0f), new Vector2(-1f, 0.46f), new Vector2(-0.65f, 0.5f), new Vector2(-0.6f, 0.26f), new Vector2(1.6f, 0.26f)), pale);
                m.Lamp = SiegeYard.Put(cylinder, "Lamp", Foundry.Hull("battery ram lamp", new Foundry.Rib(-0.5f, 0.55f, 0.14f, 0.04f), new Foundry.Rib(0.6f, 0.55f, 0.14f, 0.04f)), Look.Lit(Dark), new Vector3(0f, 0.72f, 0f)).GetComponent<MeshRenderer>();
                m.At.At = 1f;
            }
            // Four rams between the cradle and the breech take the recoil.
            for (int k = 0; k < 4; k++)
            {
                Vector3 o = Quaternion.Euler(0f, 0f, 45f + k * 90f) * Vector3.up;
                Fitter.Ram(Bones, cradle, o * 1.8f + Vector3.forward * 2.6f, end, o * 1.75f + Vector3.forward * 1.9f, 0.24f, dark, pale);
            }
        }

        // ---------------------------------------------------------------- the fight

        float Beat => Halved ? 0.6f : 0.74f;

        protected override IEnumerator Round()
        {
            Train(Lie, 1.1f);
            for (int i = 0; i < Strikes; i++) { rams[i].Lamp.sharedMaterial = Look.Lit(Dark); rams[i].To = 1f; }
            yield return Wait(0.6f);
            for (int i = 0; i < Strikes; i++)
            {
                // Each draws back a little first, then goes home.
                rams[i].To = 1.45f;
                yield return Wait(0.16f);
                Hit(i);
                // Open from the first strike to the fifth.
                if (i == 0) breech.Show(Beat * 4f + 0.12f);
                if (i == 1 || i == 3) StartCoroutine(Pair(i / 2, Halved ? 4 : 3));
                if (Halved && i == 2) G.AddHazard(Flak.Salvo(G.HazardRoot, 13f, new[] { G.Player.Angle }, 0.36f).From(20f));
                if (i < Strikes - 1) yield return Wait(Beat - 0.16f);
            }
            yield return Fire(0.95f);
            if (!Halved) { yield return Wait(0.5f); yield break; }
            // A second round behind the first.
            yield return Wait(0.35f);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.45f);
            foreach (Rammer m in rams) m.Lamp.sharedMaterial = Look.Glow(Breech, 2.2f);
            yield return Fire(0.5f);
            yield return Wait(0.4f);
        }

        IEnumerator Pair(int s, int shots)
        {
            StartCoroutine(AimedBurst(() => muzzles[s].position, shots, 0.13f, 15f));
            for (int i = 0; i < shots; i++) { turrets[s].Fire(0.45f); yield return Wait(0.13f); }
        }

        void Hit(int i)
        {
            rams[i].To = 0f;
            rams[i].At.Speed = -16f;
            wheelTo -= 60f;
            shudder.Speed += 7f;
            rams[i].Lamp.sharedMaterial = Look.Glow(i == Strikes - 1 ? Breech : Rose, 2.2f);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.36f + 0.035f * i);
            AudioHub.I.Play(Sfx.Boom, 0.5f, 0.45f);
            Effects.I.Sparks(rams[i].Head.position, new Color(1f, 0.7f, 0.35f), 8);
            Juice.I.Shake(0.16f);
        }

        /// <summary>Start it round to a bearing: it gathers way, and eases into its stops.</summary>
        void Train(Vector2 to, float seconds) { from = new Vector2(slew.At, lift.At); goal = to; train = 0f; swing = seconds; }

        /// <summary>The whole gun trains round until its mouth is on you, steadies, and fires.</summary>
        IEnumerator Fire(float swinging)
        {
            float to = G.Player.Angle;
            var mark = new Vector3(Mathf.Cos(to) * R * 0.75f, Mathf.Sin(to) * R * 0.75f, -Z);
            Vector3 d = mark.normalized;
            Train(new Vector2(Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 360f), Mathf.Asin(d.y) * Mathf.Rad2Deg), swinging);
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.4f);
            float steady = swinging + 0.3f;
            const float flight = 0.98f;
            G.AddHazard(HalfShell.Create(G.HazardRoot, to, 6f, flight, steady));
            yield return Wait(steady);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.42f);
            Vector3 lip = tube.TransformPoint(new Vector3(0f, 0f, Long));
            Vfx.I.Fireball(lip, 2.4f, new Color(1f, 0.55f, 0.25f));
            for (int k = 0; k < 4; k++) Vfx.I.Burn(tube.TransformPoint(Forge.Polar(k * Mathf.PI * 0.5f, 2f, Long - 1f)), 2f, 0.2f);
            Juice.I.Flash(new Color(1f, 0.6f, 0.35f), 0.22f);
            Juice.I.Shake(0.6f);
            recoil.Speed = -34f;
            shudder.Speed += 14f;
            yield return Wait(flight + 0.25f);
        }

        protected override void OnHalved()
        {
            wounds.gameObject.SetActive(true);
            Effects.I.Debris(CentrePos + new Vector3(0f, -R * 0.7f, -3f), Rock, 12, 1.8f);
            shudder.Speed += 16f;
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
        }

        /// <summary>The magazines under it cook off one after the other, and the hulk lights up from inside.</summary>
        protected override IEnumerator HalfTime()
        {
            for (int i = 0; i < 3; i++)
            {
                Warn();
                shudder.Speed += 9f;
                Vfx.I.Fireball(CentrePos + new Vector3((i - 1) * R * 0.8f, -R * 0.75f, -3.4f), 1.5f, Breech);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 0.7f);
                yield return Wait(0.32f);
            }
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying;
            Around.Fade(backlight, CurrentZ - Z);
            train = Mathf.MoveTowards(train, 1f, dt / Mathf.Max(0.1f, swing));
            float e = Tunnel.EaseInOut(train);
            slew.Tick(Mathf.Lerp(from.x, goal.x, e), 3.4f, 0.8f, dt);
            lift.Tick(Mathf.Lerp(from.y, goal.y, e), 3.4f, 0.8f, dt);
            shudder.Tick(0f, 5f, 0.3f, dt);
            carriage.localRotation = Quaternion.Euler(0f, slew.At, 0f);
            carriage.localPosition = new Vector3(0f, -0.05f * shudder.At, 0.6f);
            cradle.localRotation = Quaternion.Euler(-lift.At, 0f, 0f);
            // Back in an instant, home again slowly against its rams.
            recoil.Tick(0f, recoil.Speed < 0f ? 2.2f : 0.85f, 1f, dt);
            recoil.At = Mathf.Max(recoil.At, -1.9f);
            tube.localPosition = new Vector3(0f, 0f, recoil.At);
            spin.Tick(wheelTo, 3.2f, 0.7f, dt);
            wheel.localRotation = Quaternion.Euler(0f, 0f, -spin.At);
            foreach (Rammer m in rams)
            {
                m.At.Tick(m.To, m.To < 0.5f ? 5f : 2.6f, 0.75f, dt);
                m.Head.localPosition = new Vector3(0f, 0f, -0.75f * Mathf.Max(-0.1f, m.At.At));
            }
            foreach (Skeleton.Turret t in turrets) t.Track(G.Player.Position);
            if (Halved && (smoke -= dt) < 0f) { smoke = 0.1f; Vfx.I.Burn(CentrePos + new Vector3(Random.Range(-R, R), -R * 0.8f, -3.5f), 1.5f, Random.value); }
            if (dying) return;
            CoreOpen = breech.Open(Core);
            door.Aim = CoreOpen ? 122f : 0f;
        }

        /// <summary>A round goes off in the open breech. The barrel splits from end to end, and the rock along the line of it.</summary>
        protected override IEnumerator Die()
        {
            door.Aim = 122f;
            Train(Lie, 0.5f);
            foreach (Rammer m in rams) m.To = 1f;
            for (int i = 0; i < Strikes; i++) { Hit(i); rams[i].Lamp.sharedMaterial = Look.Glow(Breech, 2.4f); Core.T.localScale = Vector3.one * (1f + 0.07f * i); yield return Wait(0.2f); }
            yield return Wait(0.25f);
            Transform end = wheel.parent;
            Vfx.I.Fireball(end.position, 3.6f, Breech);
            Breakup.I.Wreck(end, end.position, new Vector3(0f, 0f, -3f), 2f, 1.8f, 0.5f, 60);
            end.gameObject.SetActive(false);
            Core.T.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(1f);
            Juice.I.Flash(new Color(1f, 0.6f, 0.35f), 0.5f);
            Juice.I.HitStop(0.12f);
            // Upper staves go with the upper rock, lower with the lower.
            Vector3 along = tube.forward, up = Vector3.Cross(Vector3.forward, along).normalized;
            if (up.y < 0f) up = -up;
            Vector3 mouth = tube.position;
            for (int h = 0; h < 2; h++) barrel[h].SetParent(halves[h], true);
            float fire = 0f;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 2.4f);
                for (int h = 0; h < 2; h++)
                {
                    float d = h == 0 ? -1f : 1f;
                    halves[h].localPosition = up * d * (R * 0.62f * e + 0.12f * Mathf.Sin(t * 50f) * (1f - e));
                    halves[h].localRotation = Forge.Turn(d * 15f * e);
                }
                carriage.parent.localPosition = new Vector3(0f, -R * 0.62f * e, 0f);
                carriage.parent.localRotation = Forge.Turn(-15f * e);
                if ((fire -= Time.deltaTime) < 0f)
                {
                    // It runs up the seam from the breech to the mouth.
                    fire = 0.05f;
                    Vector3 at = mouth + along * Random.Range(-2f, Mathf.Lerp(2f, Long, t / 1.1f)) + new Vector3(0f, 0f, -0.5f);
                    if (Random.value < 0.4f) Vfx.I.Fireball(at, Random.Range(0.9f, 2f), Breech); else Vfx.I.Burn(at, 3f, 0.2f);
                    if (Random.value < 0.25f) { AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.5f, 0.9f)); Juice.I.Shake(0.2f); }
                }
                yield return null;
            }
            Blast(6f);
        }
    }
}
