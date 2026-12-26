using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 71, THE COIL: a serpent made of a warship (RSG-T138). A stock strike cruiser, all wedge, is the head, in dark gunmetal edged with
    /// gold, with two courses of armour lapped back over its neck and a gun-house on either cheek; behind it runs a body of linked hull sections in lapped gold plate, every fourth with a gun of
    /// its own. The body keeps its length whatever it does: it winds itself down to a flat spiral, ratchets tight, and lets go, and
    /// the whole of it comes through the ring as one hoop, open only between its head and its tail. Wound tight, it has to turn its power
    /// cell outward.
    /// </summary>
    public sealed partial class Constrictor : KitBoss
    {
        static readonly Color Gold = new Color(0.5f, 0.355f, 0.13f), Seam = new Color(1f, 0.6f, 0.16f), Blue = new Color(0.16f, 0.5f, 1f), Shot = new Color(1f, 0.55f, 0.14f);
        const int Links = 37, CellAt = 8, FirstGun = 5, GunEvery = 4;
        const float Step = 1f;              // from one link to the next
        const float Wide = 4.46f, Pitch = 1.5f;     // the spiral: its outer turn, and from turn to turn
        const int Course = 5;               // plates across each of the hood's two courses
        const float Past = 11.2f;           // how wide the hoop goes once it is by you, inside the walls
        const float Chin = 1.8f, HeadLong = 6.4f;
        /// <summary>Half the opening the hoop leaves, from the middle of it to the nose or the tail.</summary>
        const float Opening = (Tunnel.TwoPi - (Links - 1) * Step / Tunnel.RingRadius - (Chin + HeadLong * 0.5f) / Tunnel.RingRadius) * 0.5f;
        const float Nose = (Chin + HeadLong * 0.5f) / Tunnel.RingRadius;

        readonly Transform[] link = new Transform[Links];
        readonly Vector3[] at = new Vector3[Links];
        readonly float[] turn = new float[Links];
        readonly Skeleton.Hinge[] hood = new Skeleton.Hinge[Course * 2], doors = new Skeleton.Hinge[2];
        readonly Transform[] muzzles = new Transform[(Links - FirstGun) / GunEvery + 1], chin = new Transform[2], loose = new Transform[6];
        Transform head, middle, seat, tail;
        Material gold, dull, gun, iron, steel, dark, seam;
        Piece coils;
        CoilLash lash;
        Skeleton.Spring flinch;
        float clock, headAt, headFrom, headTo, beat = 99f, wind = 0.9f, hold = 2.4f, shown, straight, nextGun;
        int ratchets;
        bool struck, dying, dark_, laid;
        Vector3 cellAt;

        const float Snap = 0.42f, Follow = 0.16f, Back = 0.55f, Settle = 0.9f;

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.2f;
        protected override bool HullTurns => false;
        protected override float BodyDepth => 1f;
        /// <summary>The body it answers for is the cell's own section; the rest of it is the coils.</summary>
        protected override Vector3 BodyPos => laid ? cellAt : base.BodyPos;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe("constrictor " + key, sides, line);
        }

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            gold = Skins.Of(Surface.Plate, Gold, 2.4f, 0.09f);
            dull = Skins.Of(Surface.Plate, new Color(0.3f, 0.2f, 0.085f), 2f, 0.07f);
            gun = Skins.Of(Surface.Plate, new Color(0.145f, 0.155f, 0.175f), 2.2f, 0.07f);
            iron = Skins.Of(Surface.Plate, new Color(0.085f, 0.08f, 0.085f), 1.8f, 0.05f);
            steel = Skins.Of(Surface.Plate, new Color(0.42f, 0.42f, 0.44f), 1.6f, 0.07f);
            dark = Look.Lit(new Color(0.02f, 0.018f, 0.016f));
            seam = new Material(Look.Glow(Seam, 1f));
            Body.Radius = 1.5f;
            Body.Solid = false;
            BodyOut = 0.5f;         // it has a side to be shot from
            middle = NewNode("Middle");
            coils = AddPiece("Coils", 0f, 0f, Wide);
            Ride(coils, middle);

            Transform shop = NewNode("Patterns");
            Transform plain = Section(shop, false), finned = Section(shop, true), armed = Section(shop, false), throat = Section(shop, false, true);
            Gun(armed);
            foreach (Transform t in new[] { plain, finned, armed, throat }) Kitbash.Join(t);
            Transform rig = NewNode("Serpent");
            for (int i = 0; i < Links; i++)
            {
                bool armedHere = i >= FirstGun && (i - FirstGun) % GunEvery == 0 && i != CellAt;
                Transform t = link[i] = Smith.Node(rig, "Link " + i);
                float w = Girth(i);
                t.localScale = P(w, w, 1f);
                if (i == CellAt) { BuildCell(t); continue; }
                Transform own = Instantiate(armedHere ? armed : i < 4 ? throat : i % 3 == 0 ? finned : plain, t, false);
                own.name = "Section";
                if (armedHere) muzzles[(i - FirstGun) / GunEvery] = Joint(t, "Muzzle", P(0f, 0.95f, 0.75f));
                if (i % 6 != 4) continue;
                // A few of its plates are only bolted on, and come off when it is hurt.
                Transform p = loose[i / 6] = Joint(t, "Loose plate", P(0f, 0.8f, 0f));
                Of("SpaceExcalibur_Armor_01", dull).Fill(0.24f, 0.8f, 1.1f).Put(p, default, P(0f, 0f, 90f));
                Kitbash.Join(p);
            }
            shop.gameObject.SetActive(false);
            BuildTail();
            BuildHead(rig);
            Heart("Power Cell", 210, Blue, 0.26f);
            Ride(Core, seat);
            for (int k = 0; k < 5; k++) Lamp(Core.T, Turned("cell ring", 14, -0.05f, 0.24f, -0.03f, 0.4f, 0.03f, 0.4f, 0.05f, 0.24f), P(0f, 0f, (k - 2f) * 0.2f));
            Guard(new Shown(this), Core);
            BuildSecond();
        }

        /// <summary>It narrows behind the head, is thickest a third of the way down, and runs out to a thin tail.</summary>
        static float Girth(int i) => i == CellAt ? 1.12f : Mathf.Lerp(0.86f, 1.05f, Tunnel.EaseInOut(i / 9f)) * Mathf.Lerp(1f, 0.42f, Tunnel.EaseInOut((i - 20f) / (Links - 21f)));

        /// <summary>One link: a barrel, a bright seam in the joint, three lapped plates over its back, a keel, and pipes along the belly.</summary>
        Transform Section(Transform on, bool fin, bool grey = false)
        {
            Transform t = Joint(on, "Section", default);
            Bit(t, "Barrel", Turned("barrel", 14, -0.56f, 0f, -0.56f, 0.4f, -0.34f, 0.52f, 0.3f, 0.52f, 0.5f, 0.4f, 0.5f, 0f), iron);
            Bit(t, "Seam", Turned("seam", 16, -0.54f, 0.42f, -0.5f, 0.54f, -0.44f, 0.54f, -0.4f, 0.42f), seam);
            for (int k = 0; k < 3; k++) Bit(t, "Plate", Lame(k), grey ? (k == 1 ? iron : gun) : k == 1 ? dull : gold);
            Bit(t, "Keel", Foundry.Hull("constrictor keel", Rib(-0.46f, 0.3f, 0.2f, 0.05f), Rib(0.3f, 0.34f, 0.26f, 0.06f), Rib(0.5f, 0.2f, 0.12f, 0.04f)), dull, P(0f, -0.56f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Of("VoidWhale_Parts_Pipe", steel).Fill(0.1f, 1f, 0.1f).Put(t, P(s * 0.34f, -0.5f, 0f), P(90f, 0f, 0f));
                Bit(t, "Bolt", Turned("bolt", 6, -0.04f, 0.09f, 0.03f, 0.08f, 0.03f, 0f), steel, P(s * 0.7f, 0f, 0.02f), P(0f, s * 90f, 0f));
            }
            if (fin) Bit(t, "Fin", Foundry.Hull("constrictor fin", Rib(0f, 0.12f, 1f, 0.04f), Rib(0.3f, 0.09f, 0.72f, 0.03f, -0.12f), Rib(0.62f, 0.04f, 0.2f, 0.015f, -0.38f)), gold, P(0f, 0.66f, 0.05f), P(-90f, 0f, 0f));
            else Of("SpaceSphinx_ShieldPlate", grey ? gun : gold).Fill(0.44f, 0.16f, 0.72f).Put(t, P(0f, 0.74f, 0f));
            return t;
        }

        /// <summary>A plate over the back, wrapped well down the flanks, standing off a little at its trailing edge and pointed there.</summary>
        static Mesh Lame(int k) => Foundry.Sheet("constrictor lame" + k, 12, 2, (u, v) =>
        {
            float a = Mathf.Lerp(-2.05f, 2.05f, u), r = 0.58f + 0.13f * v, point = 1f - Mathf.Abs(2f * u - 1f);
            return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0.52f - k * 0.32f - v * (0.36f + 0.14f * point));
        }, (u, v) => 0.035f);

        void Gun(Transform t)
        {
            Of("GalacticLeopard_Parts_Turret", dull).Fill(0.56f, 0.34f, 0.66f).Put(t, P(0f, 0.86f, 0f));
            for (int s = -1; s <= 1; s += 2) Of("Bridge_TurretGattling", steel).Fill(0.13f, 0.13f, 0.8f).Put(t, P(s * 0.13f, 0.9f, 0.4f));
        }

        /// <summary>The cell's own link: heavier, with a caged bay in its belly behind two armoured doors.</summary>
        void BuildCell(Transform t)
        {
            Transform b = Joint(t, "Cell section", default);
            Bit(b, "Barrel", Turned("cell barrel", 14, -0.62f, 0f, -0.62f, 0.42f, -0.5f, 0.6f, 0.46f, 0.6f, 0.58f, 0.42f, 0.58f, 0f), iron);
            for (int k = 0; k < 3; k++) Bit(b, "Plate", Lame(k), k == 1 ? gold : dull);
            Bit(b, "Cradle", Foundry.Hull("constrictor cradle", Rib(-0.62f, 0.9f, 0.3f, 0.1f), Rib(-0.55f, 1.16f, 0.5f, 0.12f), Rib(0.5f, 1.16f, 0.5f, 0.12f), Rib(0.58f, 0.9f, 0.3f, 0.1f)), steel, P(0f, -0.44f, 0f));
            for (int k = 0; k < 4; k++) Bit(b, "Cage", Foundry.Rod("constrictor cage", 6, 0.05f, 0.05f, P(-0.5f, 0.1f, 0f), P(-0.4f, -0.3f, 0f), P(0f, -0.46f, 0f), P(0.4f, -0.3f, 0f), P(0.5f, 0.1f, 0f)), steel, P(0f, -0.74f, (k - 1.5f) * 0.3f));
            Kitbash.Join(b);
            seat = Joint(t, "Cell Seat", P(0f, -0.76f, 0f));
            for (int k = 0; k < 2; k++)
            {
                float s = k * 2f - 1f;
                Transform d = Joint(t, "Door", P(s * 0.62f, -0.6f, 0f));
                Bit(d, "Leaf", Foundry.Hull("constrictor door", Rib(-0.56f, 0.66f, 0.1f, 0.03f), Rib(-0.48f, 0.68f, 0.18f, 0.05f), Rib(0.48f, 0.68f, 0.18f, 0.05f), Rib(0.56f, 0.66f, 0.1f, 0.03f)), gold, P(s * -0.27f, -0.42f, 0f), P(0f, 0f, s * 38f));
                Bit(d, "Hinge", Turned("door pin", 8, -0.6f, 0f, -0.6f, 0.08f, 0.6f, 0.08f, 0.6f, 0f), steel);
                Kitbash.Join(d);
                doors[k] = Bones.Bend(d, P(0f, 0f, s), 0f, 125f, 2.6f, 0.75f);
            }
        }

        void BuildTail()
        {
            tail = Joint(link[Links - 1], "Tail drive", P(0f, 0f, -0.4f));
            Of("Cylinderical_Thruster", dull).Fill(1.5f, 1.5f, 1.3f).Put(tail, P(0f, 0f, -0.4f));
            for (int k = 0; k < 3; k++) Bit(tail, "Vane", Foundry.Hull("constrictor tail vane", Rib(-1.5f, 0.05f, 0.3f, 0.02f, 1.5f), Rib(-0.7f, 0.09f, 1f, 0.03f, 1.1f), Rib(0.4f, 0.12f, 0.5f, 0.04f, 0.6f)), gold, default, P(0f, 0f, k * 120f));
            Kitbash.Join(tail);
            Exhaust.Make(tail, 0.36f, 2.4f, Seam, P(0f, 0f, -1.1f), Quaternion.identity);
        }

        static readonly Dictionary<Material, Material> steeled = new Dictionary<Material, Material>();

        void BuildHead(Transform rig)
        {
            head = Smith.Node(rig, "Head");
            if (Kitbash.Real && Fleet.Make(head, "CraizanStar", 11, Livery.Grey, HeadLong, 0.9f) is Transform stock)
            {
                // Broader than it was built, and in plain dark steel.
                stock.localScale = P(1.25f, 1.35f, 1f);
                foreach (MeshRenderer r in stock.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!steeled.TryGetValue(r.sharedMaterial, out Material m) || m == null)
                    {
                        m = new Material(r.sharedMaterial) { name = "constrictor head" };
                        m.SetColor("_BaseColor", new Color(1.5f, 1.6f, 1.8f));
                        steeled[r.sharedMaterial] = m;
                    }
                    r.sharedMaterial = m;
                }
            }
            Transform w = Joint(head, "Bow", default);
            // A wedge of armour over the stock hull: a glacis in two slopes, a cheek slab each side, and gold only along the edges.
            Bit(w, "Glacis", Foundry.Hull("constrictor glacis", Rib(-2.3f, 1.7f, 0.7f, 0.24f, 0.36f), Rib(-1.2f, 2.5f, 0.9f, 0.34f, 0.36f), Rib(0.6f, 2f, 0.66f, 0.26f, 0.24f), Rib(2.4f, 0.9f, 0.34f, 0.12f, 0.04f), Rib(3.3f, 0.2f, 0.12f, 0.03f, -0.06f)), gun);
            Bit(w, "Jaw", Foundry.Hull("constrictor jaw", Rib(-2f, 1.3f, 0.6f, 0.2f, -0.5f), Rib(0f, 1.6f, 0.6f, 0.22f, -0.5f), Rib(2.7f, 0.4f, 0.24f, 0.07f, -0.26f)), iron);
            for (int k = 0; k < 2; k++) Bit(w, "Course", Foundry.Hull("constrictor brow" + k, Rib(-0.7f, 1.5f - 0.35f * k, 0.16f, 0.05f), Rib(0.5f, 1.2f - 0.35f * k, 0.16f, 0.05f), Rib(0.9f, 0.5f - 0.1f * k, 0.1f, 0.03f)), k == 0 ? iron : gun, P(0f, 0.84f - 0.24f * k, -0.9f + 1.5f * k), P(7f, 0f, 0f));
            Bit(w, "Crest", Foundry.Rod("constrictor crest", 5, 0.055f, 0.03f, P(0f, 0.95f, -1.9f), P(0f, 0.92f, -0.6f), P(0f, 0.68f, 0.8f), P(0f, 0.3f, 2.4f), P(0f, 0.04f, 3.3f)), gold);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(w, "Cheek", Foundry.Hull("constrictor cheek", Rib(-2.1f, 0.3f, 0.9f, 0.1f), Rib(-0.8f, 0.44f, 1.2f, 0.14f), Rib(0.9f, 0.36f, 0.8f, 0.12f), Rib(2.1f, 0.1f, 0.24f, 0.03f)), gun, P(s * 1.42f, -0.02f, -0.1f), P(0f, s * -13f, s * 14f));
                Bit(w, "Edge", Foundry.Rod("constrictor edge" + s, 5, 0.06f, 0.035f, P(s * 0.86f, 0.5f, -2.3f), P(s * 1.28f, 0.52f, -1.2f), P(s * 1.02f, 0.38f, 0.6f), P(s * 0.46f, 0.12f, 2.4f), P(s * 0.08f, -0.04f, 3.3f)), gold);
                Bit(w, "Cheek edge", Foundry.Rod("constrictor cheek edge" + s, 5, 0.05f, 0.03f, P(s * 1.98f, 0.36f, -2f), P(s * 1.86f, 0.56f, -0.8f), P(s * 1.4f, 0.4f, 0.9f), P(s * 0.98f, 0.12f, 2f)), gold);
            }
            Kitbash.Join(w);

            Transform neck = Joint(head, "Neck", P(0f, 0f, -2.2f));
            Bit(neck, "Collar", Turned("collar", 16, -0.7f, 0f, -0.7f, 0.6f, -0.5f, 0.78f, 0.3f, 0.86f, 0.5f, 0.7f, 0.8f, 0.5f, 0.8f, 0f), iron);
            Bit(neck, "Gorget", Turned("gorget", 18, 0.16f, 0.8f, 0.2f, 1f, 0.36f, 1f, 0.4f, 0.8f), gold);
            for (int s = -1; s <= 1; s += 2) Of("Bridge_TurretLock", steel).Fill(0.4f, 0.5f, 0.6f).Mirror(s < 0).Put(neck, P(s * 0.7f, -0.36f, 0f));
            Kitbash.Join(neck);
            // The hood: two courses of thick curved plate lapped down the neck, each plate on its own hinge at the front edge.
            for (int i = 0; i < hood.Length; i++)
            {
                int row = i / Course;
                const float half = 0.5f;
                float a = (i % Course - (Course - 1) * 0.5f) * 52f + (row == 0 ? 0f : 9f), r = 1.02f - 0.14f * row, deep = 1.9f - 0.2f * row;
                Transform on = Joint(head, "Hood seat", P(0f, 0f, -1.95f - 1.05f * row), P(0f, 0f, a)), v = Joint(on, "Hood plate", P(0f, r, 0f));
                Bit(v, "Plate", MeshKit.Arc(r - 0.02f, r + 0.2f, Mathf.PI * 0.5f - half, half * 2f, 6, deep), row == 0 ? gun : iron, P(0f, -r, -deep * 0.5f));
                Bit(v, "Edge", MeshKit.Arc(r - 0.05f, r + 0.25f, Mathf.PI * 0.5f - half, half * 2f, 6, 0.12f), gold, P(0f, -r, -deep));
                Bit(v, "Rib", Foundry.Hull("constrictor hood rib", Rib(-1.5f, 0.2f, 0.12f, 0.04f), Rib(-0.3f, 0.34f, 0.24f, 0.07f), Rib(0.1f, 0.3f, 0.2f, 0.06f)), gun, P(0f, 0.22f, 0f));
                Bit(v, "Pin", Turned("hood pin", 8, -0.34f, 0f, -0.34f, 0.12f, 0.34f, 0.12f, 0.34f, 0f), steel, P(0f, 0.1f, 0f), P(0f, 90f, 0f));
                Kitbash.Join(v);
                // The back edge of it lifts.
                hood[i] = Bones.Bend(v, Vector3.right, 0f, 40f, 2.4f - 0.5f * row, 0.75f);
            }
            // A gun-house under each cheek, only the muzzles out of it.
            for (int k = 0; k < 2; k++)
            {
                float s = k * 2f - 1f;
                Transform g = Joint(head, "Cheek gun", P(s * 0.98f, -0.62f, 0.5f));
                Bit(g, "House", Foundry.Hull("constrictor gun house", Rib(-1.1f, 0.4f, 0.4f, 0.12f), Rib(-0.6f, 0.76f, 0.7f, 0.2f), Rib(0.7f, 0.72f, 0.62f, 0.18f), Rib(1.1f, 0.5f, 0.44f, 0.14f)), gun);
                Bit(g, "Port", Turned("gun port", 12, 1f, 0.12f, 1f, 0.25f, 1.2f, 0.25f, 1.2f, 0.12f), gold);
                for (int j = -1; j <= 1; j += 2) Bit(g, "Tube", Turned("cheek tube", 8, 0.6f, 0f, 0.6f, 0.085f, 1.5f, 0.075f, 1.52f, 0.1f, 1.66f, 0.1f, 1.66f, 0.05f, 1.5f, 0f), steel, P(j * 0.1f, 0f, 0f));
                Kitbash.Join(g);
                chin[k] = Joint(g, "Muzzle", P(0f, 0f, 1.7f));
            }
        }

        /// <summary>The cell can be hurt while its doors are open.</summary>
        sealed class Shown : Lock
        {
            readonly Constrictor of;
            public Shown(Constrictor of) { this.of = of; }
            public override bool Open(Part p) => of.CoreOpen;
        }

        // ---------------------------------------------------------------- how it moves

        float Loosed => wind + hold;                    // when it lets go
        float Level => Loosed + Snap;                 // when the hoop is at the ring
        bool Lashing => beat < Level + Follow + Back + Settle;

        protected override void Pose(float dt)
        {
            if (Form == 2 && !dying) { PoseWheel(dt); return; }      // it is a wheel then (RSG-T313); it dies as it always did
            clock += dt;
            // The lash and the hoop that is seen are one clock for as long as there is a lash.
            beat = lash != null && !lash.Dead ? lash.Now : beat + dt;
            flinch.Tick(0f, 3f, 0.6f, dt);
            if (!dying) Lay(dt);
            else straight = Mathf.Min(1f, straight + dt / 1.7f);
            Place(dt);
            float tight = Lashing && beat < Level ? Tunnel.EaseInOut(beat / wind) : 0f;
            bool open = !dying && beat > wind * 0.4f && beat < Loosed + 0.05f;
            CoreOpen = open && State == St.Fight;
            shown = Mathf.MoveTowards(shown, open || (Lashing && beat < Loosed && beat > wind * 0.2f) ? 1f : 0f, dt / 0.55f);
            foreach (Skeleton.Hinge d in doors) d.Aim = open ? 112f : 0f;
            // It rears its hood before it does anything to you, and folds it away to strike.
            float flare = dying || (Lashing && beat > Loosed) ? 0f : Lashing ? Mathf.Lerp(20f, 76f, Tunnel.EaseInOut((beat - Loosed + 1f) / 0.5f)) : clock < nextGun ? 62f : 24f;
            for (int i = 0; i < hood.Length; i++) hood[i].Aim = flare * (0.4f - 0.1f * (i / Course)) + (dying ? 0f : 1f * Mathf.Sin(clock * 1.7f - i / Course * 0.8f));
            if (Lashing && beat > wind && beat < Loosed && Mathf.FloorToInt((beat - wind) / hold * 3f) >= ratchets)
            {
                ratchets++;
                flinch.Speed -= 1.6f;
                AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f + ratchets * 0.12f);
            }
            if (Lashing && !struck && beat >= Loosed)
            {
                struck = true;
                AudioHub.I.Play(Sfx.WallPass, 1f, 0.7f);
                Juice.I.Shake(0.25f);
            }
            float glow = dark_ ? 0.02f : 0.5f + 2.2f * tight * (0.55f + 0.45f * Mathf.Clamp01((beat - wind) / Mathf.Max(0.1f, hold))) + (Halved ? 0.3f : 0f);
            seam.SetColor("_BaseColor", Seam * glow);
        }

        /// <summary>Where every link is: how far out and how deep each one is, and then as far round from the last as leaves it the same length.</summary>
        void Lay(float dt)
        {
            float a = 0f, u = 0f, ring = Tunnel.RingRadius, level = 0f, home = 1f;
            if (Lashing)
            {
                a = Tunnel.EaseInOut(beat / wind);
                u = Mathf.Clamp01((beat - Loosed) / Snap);
                float f = beat - Level;
                if (f > 0f) ring = Mathf.Lerp(Tunnel.RingRadius, Past, Tunnel.EaseOut(f / Follow));
                // Down the lane to you, just by, and home again outside the ring.
                level = f <= 0f ? CurrentZ * (1f - u * u) : f < Follow ? -3f * Tunnel.EaseOut(f / Follow) : Mathf.Lerp(-3f, CurrentZ, Tunnel.EaseInOut((f - Follow) / Back));
                home = Tunnel.EaseInOut((f - Follow - Back) / Settle);
                headAt = headFrom + (headTo - headFrom) * a;
            }
            else headAt -= 0.22f * dt;      // it slides round along its own length
            float squeeze = 1f - 0.07f * Mathf.Clamp(ratchets, 0, 3) / 3f * a;
            Vector3 last = default;
            for (int i = 0; i < Links; i++)
            {
                float k = i / (Links - 1f), neck = 1f - Tunnel.EaseInOut(i / 9f);
                float r = Mathf.Lerp(3.9f, 1.7f, neck) + 0.22f * Mathf.Sin(i * 0.5f - clock * 1.2f) * (1f - neck), z = CurrentZ - 4.4f * neck * neck + 0.09f * i;
                if (Lashing)
                {
                    float knot = Mathf.Sqrt(Mathf.Max(1.4f, Wide * Wide - i * Step * Pitch / Mathf.PI)) * squeeze, flat = CurrentZ + 0.35f * (Wide - knot);
                    // The outer turns are away first and the tail comes last.
                    float b = Tunnel.EaseInOut((u - 0.2f * k) / 0.6f), rest = r, deep = z;
                    r = Mathf.Lerp(Mathf.Lerp(r, knot, a), ring, b);
                    z = u <= 0f ? Mathf.Lerp(z, flat, a) : Mathf.Lerp(flat - CurrentZ, 0f, b) + level;
                    r = Mathf.Lerp(r, rest, home);
                    z = Mathf.Lerp(z, deep, home);
                }
                r += flinch.At * (1f - k);
                turn[i] = i == 0 ? headAt : turn[i - 1] + Mathf.Sqrt(Mathf.Max(0.04f, Step * Step - (r - last.x) * (r - last.x) - (z - last.y) * (z - last.y))) / Mathf.Max(0.8f, (r + last.x) * 0.5f);
                last = new Vector3(r, z, 0f);
                at[i] = new Vector3(Mathf.Cos(turn[i]) * r, Mathf.Sin(turn[i]) * r, z);
            }
        }

        void Place(float dt)
        {
            float flat = Lashing ? Tunnel.EaseInOut((beat - Loosed) / (Snap * 0.7f)) * (1f - Tunnel.EaseInOut((beat - Level - Follow - Back) / Settle)) : 0f, e = Tunnel.EaseInOut(straight);
            for (int i = 0; i < Links; i++)
            {
                Vector3 p = Laid(i, e), on = Laid(Mathf.Max(0, i - 1), e) - Laid(Mathf.Min(Links - 1, i + 1), e);
                Vector3 outward = new Vector3(p.x, p.y, 0f).normalized, up = Vector3.Slerp((Vector3.back + outward * 0.5f).normalized, outward, flat);
                // It rolls along its length to bring its belly, and the cell in it, round to the outside.
                float twist = 180f * Tunnel.EaseInOut(shown) * Tunnel.EaseInOut(1f - Mathf.Abs(i - CellAt) / 5.5f);
                link[i].SetPositionAndRotation(p, Quaternion.LookRotation(on, up) * Quaternion.AngleAxis(twist, Vector3.forward));
            }
            cellAt = seat.position; laid = true;
            middle.position = new Vector3(0f, 0f, CurrentZ + 0.8f);
            coils.Solid = !dying && !(Lashing && beat > Loosed);
            Vector3 along = Laid(0, e) - Laid(1, e), away = new Vector3(at[0].x, at[0].y, 0f).normalized;
            Quaternion want = Quaternion.LookRotation(along, Vector3.Slerp(Vector3.back, away, flat));
            if (!Lashing && !dying && PlayerReady) want = Quaternion.LookRotation(G.Player.Position - at[0], Vector3.up);
            else if (Lashing && beat > wind && beat < Loosed) want = Quaternion.LookRotation(along.normalized + Vector3.back * 0.3f, Vector3.back);
            head.rotation = flat > 0.5f ? want : Quaternion.Slerp(head.rotation, want, 1f - Mathf.Exp(-dt * (Lashing && beat > Loosed ? 26f : 7f)));
            head.position = Laid(0, e) + head.forward * Chin;
        }

        /// <summary>Where a link is, or where it will lie once it has let go: out along one long line, falling away into the distance.</summary>
        Vector3 Laid(int i, float e) => e <= 0f ? at[i] : Vector3.Lerp(at[i], new Vector3(-13.5f + 0.93f * i, -3.4f + 0.05f * i, Z - 3f + 0.36f * i), e);

        protected override void OnHurt(float share) => flinch.Speed -= Mathf.Clamp(share * 60f, 0.5f, 2.2f);

        /// <summary>Half gone: its bolted plates fly off it, and from now on it lashes twice.</summary>
        protected override void OnHalved()
        {
            foreach (Transform p in loose)
            {
                if (p == null) continue;
                Effects.I.Burst(p.position, Seam, 0.9f, 6, false);
                Bones.Shed(p, new Vector3(p.position.x, p.position.y, 0f).normalized * 4f + Vector3.back * 3f);
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
            Bones.Jolt(1.2f);
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>Winds down, holds, and lets go. The opening is wherever its head is pointing, right across from the cell.</summary>
        IEnumerator Lash(float gap, float windUp, float held)
        {
            Warn();
            wind = windUp; hold = held; ratchets = 0; struck = false;
            headFrom = headAt;
            float to = Tunnel.Delta(headAt, gap + Nose + Opening);
            if (to > 0f) to -= Tunnel.TwoPi;        // always the way its head is going
            headTo = headFrom + to;
            G.AddHazard(lash = CoilLash.Create(G.HazardRoot, gap, Opening, Level, Seam));
            beat = 0f;
            while (Lashing) yield return null;
            headAt = Tunnel.Wrap(headAt);
        }

        /// <summary>The guns along its back, from the neck to the tail and round again.</summary>
        IEnumerator Broadside(int shots, float way)
        {
            int n = 0;
            nextGun = clock + shots * 0.12f;
            yield return SpiralStream(shots, way * 0.37f, 0.12f, 16.5f, () =>
            {
                Transform m = null;
                for (int k = 0; k < muzzles.Length && m == null; k++) m = muzzles[(n + k) % muzzles.Length];
                n++;
                Effects.I.Burst(m.position, Shot, 0.4f, 3, false);
                return m.position;
            });
        }

        protected override IEnumerator Round()
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            yield return Broadside(Halved ? 17 : 13, way);
            yield return Wait(0.7f);
            nextGun = clock + 0.9f;
            yield return Wait(0.35f);
            int side = 0;
            yield return AimedBurst(() => chin[side++ % 2].position, Halved ? 5 : 4, 0.15f, 19f);
            yield return Wait(0.6f);
            float gap = Random.Range(-Mathf.PI, Mathf.PI);
            yield return Lash(gap, 0.9f, Halved ? 2.6f : 3.2f);
            if (Halved) yield return Lash(Tunnel.Wrap(gap + way * Random.Range(1.4f, 2.2f)), 0.8f, 2f);
            yield return Wait(0.5f);
        }

        /// <summary>It winds itself tighter than before and goes three times running, the opening a third of the way round each time.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.7f);
            float gap = Random.Range(-Mathf.PI, Mathf.PI), way = Random.value < 0.5f ? 1f : -1f;
            for (int k = 0; k < 3; k++) yield return Lash(Tunnel.Wrap(gap + way * k * Tunnel.TwoPi / 3f), 0.75f, 1.8f);
        }

        /// <summary>The tension goes out of it: it runs out straight, end to end, its seams go dark, and it lies there. Only then does it burn.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            if (lash != null && !lash.Dead) lash.Remove();
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.35f);
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                if (Random.value < Time.deltaTime * 14f) Effects.I.Sparks(link[Random.Range(0, Links)].position, Seam, 5);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.4f);
            Juice.I.Shake(0.3f);
            dark_ = true;
            tail.gameObject.SetActive(false);
            yield return Wait(1.5f);
            for (int i = Links - 1; i > 3; i -= 5)
            {
                Vfx.I.Fireball(link[i].position, 1.5f, Seam);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.7f + i * 0.01f);
                yield return Wait(0.09f);
            }
            Blast(5f);
        }

        void OnDestroy() => Destroy(seam);
    }

    /// <summary>
    /// What the Constrictor's lash does (RSG-T138): its whole body, one hoop, level with the ring for an instant all the way round but for the
    /// opening between its head and its tail. It is metal and it hits you by being there; this says when and where, and marks the ring.
    /// A roll across the middle at that moment is through the hoop and not into it.
    /// </summary>
    public sealed class CoilLash : Standing
    {
        const float Thick = 0.06f, MarkFor = 1.3f;     // seconds either side of level, and how long the ring is marked beforehand
        float gap, gapHalf;
        MeshRenderer mark;

        public static CoilLash Create(Transform parent, float gap, float gapHalf, float level, Color color)
        {
            CoilLash l = New<CoilLash>(parent, "Coil Lash", level - Thick, Thick * 2f, true);
            l.gap = gap; l.gapHalf = gapHalf;
            l.mark = Mark(l.transform, gap + Mathf.PI, Mathf.PI - gapHalf);
            l.mark.enabled = false;
            return l;
        }

        /// <summary>Seconds since it began to wind.</summary>
        public float Now => Age;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            return r > 0.88f - hull && r < 1.12f + hull && Mathf.Abs(Tunnel.Delta(gap, Mathf.Atan2(p.y, p.x))) > gapHalf - Mathf.Atan(hull / Mathf.Max(0.08f, r));
        }

        /// <summary>The opening, once it is time to be in it; before that there is a cell to shoot at.</summary>
        public override float LaneAt(float angle) => Age < WarnTime - 1.1f || Age >= LiveTo ? float.NaN : gap;

        protected override void Draw(float dt) => mark.enabled = Age > WarnTime - MarkFor && Age < WarnTime && Blink;

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.7f); Juice.I.Shake(0.45f); }
    }
}
