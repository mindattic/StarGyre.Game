using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 99, THE RECALL: the machine's copy of the MERIDIAN, on her own hull at many times the size (RSG-T210): white plate over bare machinery,
    /// guns that fold out from under the wings, a dark bridge with nobody on it, a crest of masts. She unlatches her armour and throws it at you, a
    /// plate at a time, and under each plate is a line of open seams. When every seam of a layer is burnt out she drops what is left of it, falls
    /// back, and comes in again smaller, quicker and harder to stand in front of; at the last there is only a frame and the empty bridge.
    /// </summary>
    public sealed partial class MeridianShadow : KitBoss
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => BossCatalog.Add<MeridianShadow>(99, "throws its own armour plates and comes back smaller and faster, a seam bared under each");

        static readonly Color Seam = new Color(1f, 0.5f, 0.16f), Beam = new Color(1f, 0.24f, 0.14f), Order = new Color(1f, 0.32f, 0.2f);
        const int Layers = 3, Masts = 5;
        const float Span = 17f;
        static readonly float[] Sizes = { 1f, 0.78f, 0.6f, 0.56f };

        /// <summary>A plate of her armour, and the seams it covers.</summary>
        sealed class Plate
        {
            public int Layer;
            public Transform T, Bed;
            public Vector2 Size;
            public Part Part;
            public Vector3 At;
            public Quaternion Turn;
            public float Lift;          // 0 latched, 1 standing off and about to go
            public bool Off;
        }

        /// <summary>A line of seams can be hurt once its plate has gone.</summary>
        sealed class Bared : Lock
        {
            readonly Plate plate;
            public Bared(Plate plate) { this.plate = plate; }
            public override bool Open(Part p) => plate.Off;
        }

        sealed class WingGun { public Skeleton.Hinge Fold; public Skeleton.Turret Gun; public Transform Mouth; }

        readonly List<Plate> plates = new List<Plate>();
        readonly WingGun[] guns = new WingGun[2];
        readonly Skeleton.Hinge[] masts = new Skeleton.Hinge[Masts];
        readonly MeshRenderer[] tips = new MeshRenderer[Masts];
        readonly Transform[] pods = new Transform[2], cheeks = new Transform[2], burns = new Transform[2];
        Transform ship, hung, stock, frame, reactor;
        Skeleton.Float poise;
        Skeleton.Spring roll, size;
        Material white, plating, steel, machine, dark, tipOff, tipOn;
        int layer, turn;
        float bank, rollTo, tipsOn, sink;
        Vector3 was;
        bool bright, armed, sending, dying, charging;

        protected override float Uptime => 0.32f;
        protected override float Grade => 0.55f;
        protected override bool HullTurns => false;
        protected override float BodyDepth => Form == 2 ? 4f : 3.6f * Sizes[layer];

        // ---------------------------------------------------------------- the body: her bow is to -z, toward you

        protected override void Build()
        {
            white = Skins.Of(Surface.Plate, new Color(0.56f, 0.57f, 0.6f), 2.2f, 0.05f);
            plating = Skins.Of(Surface.Plate, new Color(0.4f, 0.41f, 0.45f), 1.8f, 0.05f);
            steel = Skins.Of(Surface.Plate, new Color(0.15f, 0.15f, 0.18f), 0.9f, 0.04f);
            machine = Skins.Of(Surface.Plate, new Color(0.24f, 0.2f, 0.2f), 1.1f, 0.08f);
            dark = Look.Lit(new Color(0.012f, 0.012f, 0.016f));
            tipOff = Look.Lit(new Color(0.1f, 0.04f, 0.035f), 0.04f);
            tipOn = Look.Glow(Order, 2.6f);

            ship = Joint(Hull, "Ship", Vector3.zero);
            hung = Joint(ship, "Hung", Vector3.zero);
            poise = Bones.Hang(hung, 0.6f, 0.7f);
            poise.Breath = 0.1f; poise.Roll = 0.5f;
            if (Kitbash.Real && Fleet.Make(hung, "SpaceExcalibur", 2, Livery.Grey, Span, 1.6f) is Transform t)
            {
                stock = t;
                t.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            else stock = BuildHull(hung);
            BuildFrame();
            BuildBridge();
            BuildGuns();
            BuildPods();
            BuildPlates();
            BuildReactor();
            BuildSecond();
            frame.gameObject.SetActive(false);
            size.At = Sizes[0];
            SetBody();
            Transform sky = Joint(Hull, "Lamps", Vector3.zero);
            // The star is under her: its light comes up, and a little cold comes down.
            Rim.Light(sky, new Color(1f, 0.6f, 0.28f), P(-4f, -13f, -8f), 1.7f);
            Rim.Light(sky, new Color(0.7f, 0.82f, 1f), P(7f, 9f, -10f), 1.1f);
        }

        void SetBody()
        {
            Body.Radius = 3.4f * Sizes[layer];
            Body.Solid = true;
        }

        /// <summary>The hull where the pack is missing: the same lines, in polygons.</summary>
        Transform BuildHull(Transform on)
        {
            Transform h = Joint(on, "Hull", Vector3.zero);
            Bit(h, "Body", Foundry.Hull("shadow hull", Rib(-4.1f, 1f, 0.9f, 0.25f, -0.7f), Rib(-2.4f, 1.8f, 1.9f, 0.5f, -0.6f), Rib(0.6f, 2.5f, 2.5f, 0.7f, -0.6f), Rib(3f, 2.2f, 2.2f, 0.6f, -0.6f), Rib(4f, 1.4f, 1.4f, 0.4f, -0.6f)), plating);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(h, "Wing", Foundry.Hull("shadow wing", Rib(-3.6f, 1.5f, 0.3f, 0.1f), Rib(-0.6f, 2.6f, 0.34f, 0.12f), Rib(3.6f, 2.9f, 0.6f, 0.2f)), plating, P(s * 4.9f, -0.85f, 1.8f), P(0f, s * -90f, 0f));
                Bit(h, "Fin", Foundry.Hull("shadow fin", Rib(-1.7f, 0.2f, 1f, 0.06f), Rib(1.7f, 0.4f, 1.6f, 0.1f)), plating, P(s * 5.2f, -0.6f, 1.8f));
            }
            return h;
        }

        /// <summary>What is left at the last: a keel of girder, five ribs, the wing spars, and two engines, open all through.</summary>
        void BuildFrame()
        {
            frame = Joint(hung, "Frame", Vector3.zero);
            Transform f = Joint(frame, "Works", Vector3.zero);
            for (int k = 0; k < 2; k++) spars[k] = Joint(frame, "Spars", Vector3.zero);       // on their own, to swing (RSG-T313)
            for (int k = 0; k < 4; k++)
            {
                float x = (k & 1) == 0 ? -1f : 1f, y = (k & 2) == 0 ? -1.6f : 0.5f;
                Bit(f, "Longeron", Foundry.Rod("shadow longeron" + k, 6, 0.13f, 0.13f, P(x * 0.45f, -0.6f + (y + 0.6f) * 0.4f, -4f), P(x * 0.95f, y, -1.6f), P(x, y, 2.4f), P(x * 0.7f, -0.6f + (y + 0.6f) * 0.7f, 3.8f)), machine);
            }
            for (int r = 0; r < 5; r++)
            {
                float z = -2.4f + r * 1.35f, w = 1.08f - 0.06f * Mathf.Abs(r - 2);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI * 0.25f + Mathf.PI / 8f, b = a + Mathf.PI * 0.25f;
                    if (r % 2 == 1 && k == 2) continue;         // rusted through
                    Bit(f, "Rib", Foundry.Rod($"shadow rib {r} {k}", 5, 0.12f, 0.12f, P(Mathf.Cos(a) * w * 1.1f, -0.55f + Mathf.Sin(a) * w * 1.15f, z), P(Mathf.Cos(b) * w * 1.1f, -0.55f + Mathf.Sin(b) * w * 1.15f, z)), steel);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Transform arm = spars[s < 0 ? 0 : 1];
                for (int k = 0; k < 2; k++) Bit(arm, "Spar", Foundry.Rod($"shadow spar {s} {k}", 6, 0.17f, 0.07f, P(s * 1f, -0.7f, 0.5f + k * 1.8f), P(s * 4.4f, -0.8f, 0.9f + k * 1.5f), P(s * 7.6f, -0.85f, 1.5f + k * 0.7f)), machine);
                for (int k = 0; k < 6; k++)
                {
                    float u = (k + 0.5f) / 6f, x = s * Mathf.Lerp(1.4f, 7f, u);
                    Bit(arm, "Lace", Foundry.Rod($"shadow lace {s} {k}", 5, 0.07f, 0.07f, P(x - s * 0.45f, -0.78f, Mathf.Lerp(0.6f, 1.45f, u)), P(x + s * 0.45f, -0.82f, Mathf.Lerp(2.3f, 2.2f, u))), steel);
                }
                Works("GalacticLeopard_Parts_Thruster", 0.34f).Fill(1.3f, 1.3f, 2.6f).Put(f, P(s * 1.65f, -0.6f, 2.6f));
                Works("VoidWhale_Parts_Pipe", 0.3f).Fill(0.26f, 0.26f, 4.8f).Put(f, P(s * 0.55f, 0.25f, 0f));
                Of("SpaceExcalibur_Small_Wing", plating).Fill(1.6f, 0.24f, 1.3f).Mirror(s < 0).Put(arm, P(s * 6.4f, -0.8f, 1.7f), P(0f, 180f, 0f));       // a last rag of plate
                Kitbash.Join(arm);
            }
            Kitbash.Join(f);
        }

        /// <summary>The bridge: a pillared cab with nothing behind the glass, and a crest of five masts astern of it.</summary>
        void BuildBridge()
        {
            Transform b = Joint(hung, "Bridge", P(0f, 1.15f, -1.5f)), w = Joint(b, "Works", Vector3.zero);
            Bit(w, "Foot", Foundry.Hull("shadow foot", Rib(-1.1f, 2f, 0.7f, 0.22f, -0.35f), Rib(0.2f, 2.5f, 1f, 0.3f, -0.4f), Rib(1.9f, 1.9f, 0.9f, 0.26f, -0.4f)), white);
            Bit(w, "Hollow", Foundry.Hull("shadow hollow", Rib(-0.86f, 1.8f, 0.7f, 0.12f, 0.36f), Rib(0.9f, 1.9f, 0.74f, 0.12f, 0.36f)), dark);
            Bit(w, "Roof", Foundry.Hull("shadow roof", Rib(-1.35f, 2f, 0.16f, 0.05f, 0.78f), Rib(-0.2f, 2.4f, 0.26f, 0.1f, 0.86f), Rib(1.4f, 1.9f, 0.3f, 0.1f, 0.84f)), white);
            for (int k = 0; k < 6; k++)
            {
                float x = -0.94f + k * 0.376f;
                Bit(w, "Pillar", Foundry.Rod("shadow pillar" + k, 5, 0.06f, 0.06f, P(x, 0f, -0.98f), P(x * 1.04f, 0.74f, -1.2f)), plating);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 3; k++) Bit(w, "Side pillar", Foundry.Rod($"shadow side pillar {s} {k}", 5, 0.06f, 0.06f, P(s * 1f, 0f, -0.5f + k * 0.55f), P(s * 1.08f, 0.76f, -0.5f + k * 0.55f)), plating);
                Bit(w, "Wing", Foundry.Hull("shadow bridge wing", Rib(-0.4f, 0.9f, 0.2f, 0.06f), Rib(0.6f, 1.1f, 0.24f, 0.07f)), white, P(s * 1.55f, 0.02f, 0f));
                Works("Bridge_Antenna", 0.45f).Fill(0.3f, 0.9f, 0.3f).Put(w, P(s * 1.8f, 0.5f, 0.1f));
            }
            Kitbash.Join(w);
            for (int k = 0; k < Masts; k++)
            {
                float x = (k - 2) * 0.52f, tall = 3.6f - 0.55f * Mathf.Abs(k - 2);
                Transform m = Joint(b, "Mast " + k, P(x, 0.75f, 1f + 0.16f * Mathf.Abs(k - 2)), P(0f, 0f, (k - 2) * -9f)), i = Joint(m, "Works", Vector3.zero);
                Bit(i, "Pole", Foundry.Rod("shadow mast" + Mathf.Abs(k - 2), 6, 0.12f, 0.03f, P(0f, -0.2f, 0f), P(0f, tall * 0.5f, 0.06f), P(0f, tall, 0.2f)), steel);
                for (int y = 0; y < 4; y++) Bit(i, "Yard", Foundry.Rod("shadow yard" + y, 5, 0.045f, 0.045f, P(-0.42f + 0.07f * y, 0f, 0f), P(0.42f - 0.07f * y, 0f, 0f)), plating, P(0f, tall * (0.36f + 0.16f * y), 0.04f + 0.04f * y));
                Bit(i, "Heel", Turned("shadow heel", 8, -0.24f, 0f, -0.24f, 0.2f, 0.24f, 0.2f, 0.24f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
                Kitbash.Join(i);
                tips[k] = Bit(m, "Tip", MeshKit.Octa(0.09f, 0.26f, 0.09f), tipOff, P(0f, tall + 0.1f, 0.2f)).GetComponent<MeshRenderer>();
                masts[k] = Bones.Bend(m, Vector3.right, -4f, 74f, 1.1f, 0.6f);
            }
        }

        /// <summary>The wing guns: each on an arm that lies back along the underside of the wing until it is wanted, then swings over to look at you.</summary>
        void BuildGuns()
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var g = guns[i] = new WingGun();
                Transform a = Joint(hung, "Gun Arm", P(s * 3.9f, -1.35f, 1.6f), P(0f, 180f, 0f)), aw = Joint(a, "Works", Vector3.zero);
                Knuckle(aw, 0.6f, 0.36f, steel);
                Bit(aw, "Arm", Foundry.Hull("shadow gun arm", Rib(-0.2f, 0.5f, 0.6f, 0.14f), Rib(1.2f, 0.62f, 0.56f, 0.16f, -0.08f), Rib(2.2f, 0.5f, 0.5f, 0.14f, -0.12f)), plating);
                Works("VoidWhale_Parts_Pipe", 0.32f).Fill(0.14f, 0.14f, 1.8f).Put(aw, P(0.32f, 0f, 1.1f));
                Kitbash.Join(aw);
                g.Fold = Bones.Bend(a, Vector3.right, -4f, 166f, 1.3f, 0.7f);
                Transform m = Joint(a, "Mount", P(0f, -0.1f, 2.4f)), b = Joint(m, "Barrel", P(0f, 0f, 0.1f)), bw = Joint(b, "Works", Vector3.zero);
                Bit(bw, "Breech", Foundry.Hull("shadow breech", Rib(-0.8f, 0.7f, 0.66f, 0.18f), Rib(0.2f, 0.95f, 0.86f, 0.24f), Rib(1f, 0.6f, 0.56f, 0.16f)), white);
                Bit(bw, "Tube", Turned("shadow tube", 12, 0.8f, 0.24f, 1.4f, 0.26f, 1.46f, 0.17f, 3f, 0.15f, 3f, 0.25f, 3.5f, 0.23f, 3.5f, 0.14f, 3f, 0f), steel);
                for (int k = 0; k < 3; k++) Bit(bw, "Ring", Turned("shadow tube ring", 12, 0f, 0.15f, 0.03f, 0.24f, 0.14f, 0.24f, 0.17f, 0.15f), plating, P(0f, 0f, 1.75f + k * 0.38f));
                Kitbash.Join(bw);
                g.Mouth = Joint(b, "Mouth", P(0f, 0f, 3.6f));
                g.Gun = Bones.Gun(m, b, 60f, 60f, 60f, 170f);
                g.Fold.Snap(158f);
            }
        }

        /// <summary>What the first layer carries off with it: a pod on each wing's end; and the second, a cowl either side of the stern.</summary>
        void BuildPods()
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Transform p = pods[i] = Joint(hung, "Wing Pod", P(s * 8.3f, -0.8f, 1.7f));
                Bit(p, "Pod", Foundry.Hull("shadow pod", Rib(-2.9f, 0.5f, 0.6f, 0.14f), Rib(-1.8f, 1.1f, 1.4f, 0.34f), Rib(0.8f, 1.3f, 1.7f, 0.4f), Rib(2.2f, 0.9f, 1.1f, 0.28f)), white);
                Of("SpaceExcalibur_Armor_01", plating).Fill(0.24f, 1.3f, 2.4f).Mirror(s < 0f).Put(p, P(s * 0.66f, 0f, -0.4f), P(0f, 180f, 0f));
                Works("SpaceExcalibur_Thrusters_Big", 0.36f).Fill(0.9f, 0.9f, 1f).Put(p, P(0f, 0f, 2.4f));
                Bit(p, "Fin", Foundry.Sheet("shadow pod fin", 4, 3, (u, v) => P(0f, 0.7f + 1.7f * v, -0.8f + 2f * u + 0.9f * v - 0.7f * u * v), (u, v) => 0.12f), white);
                Kitbash.Join(p);
                Transform c = cheeks[i] = Joint(hung, "Stern Cowl", P(s * 2.1f, 0.35f, 2.2f), P(0f, 0f, s * -24f));
                Of("CraizanStar_Armor2", white).Fill(1.7f, 0.5f, 3.4f).Put(c, Vector3.zero, P(0f, 180f, 0f));
                Works("HyperFalcon_Vents", 0.34f).Fill(1f, 0.3f, 0.8f).Put(c, P(0f, 0.3f, -0.2f));
                Kitbash.Join(c);
                burns[i] = Exhaust.Make(hung, 0.55f, 4f, new Color(1f, 0.42f, 0.28f), P(s * 1.65f, -0.65f, 4.1f), Quaternion.Euler(0f, 180f, 0f));
            }
        }

        void BuildPlates()
        {
            // Outermost: over each wing, and either side of the prow.
            AddPlate(0, "Port wing", P(-5.3f, -0.75f, -0.35f), P(0f, 8f, 3f), 4.8f, 2.5f, 9);
            AddPlate(0, "Starboard wing", P(5.3f, -0.75f, -0.35f), P(0f, -8f, -3f), 4.8f, 2.5f, 9);
            AddPlate(0, "Port bow", P(-1.75f, -2.35f, -2.9f), P(-14f, 16f, -32f), 3.1f, 2.1f, 9);
            AddPlate(0, "Starboard bow", P(1.75f, -2.35f, -2.9f), P(-14f, -16f, 32f), 3.1f, 2.1f, 9);
            // Under those: the wing roots and the keel.
            AddPlate(1, "Port root", P(-2.85f, -0.55f, -1.2f), P(0f, 14f, 0f), 2.6f, 2f, 9);
            AddPlate(1, "Starboard root", P(2.85f, -0.55f, -1.2f), P(0f, -14f, 0f), 2.6f, 2f, 9);
            AddPlate(1, "Keel", P(0f, -2f, -2.5f), P(-18f, 0f, 0f), 2.7f, 1.7f, 9);
            // And her cheeks, close in by the prow.
            AddPlate(2, "Port cheek", P(-1.5f, -0.5f, -2.7f), P(0f, 30f, -8f), 2f, 1.8f, 10);
            AddPlate(2, "Starboard cheek", P(1.5f, -0.5f, -2.7f), P(0f, -30f, 8f), 2f, 1.8f, 10);
        }

        /// <summary>One plate, bowed toward you and flanged at its ends, on four latches; behind it a trough in the hull with the seams along it.</summary>
        void AddPlate(int on, string name, Vector3 at, Vector3 degrees, float wide, float high, int share)
        {
            var p = new Plate { Layer = on, Size = new Vector2(wide, high) };
            string key = $"{wide} {high}";
            p.Bed = Joint(hung, name + " bed", at, degrees);
            Transform w = Joint(p.Bed, "Trough", Vector3.zero);
            float w2 = wide * 0.5f, h2 = high * 0.5f;
            Bit(w, "Back", MeshKit.Keep("shadow back " + key, () => new Sculpt().Box(P(0f, 0f, 0.5f), P(wide * 0.9f, high * 0.72f, 0.4f)).Done("shadow back")), machine);
            Bit(w, "Lips", MeshKit.Keep("shadow lips " + key, () =>
            {
                var s = new Sculpt();
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Box(P(0f, e * h2 * 0.56f, 0.28f), P(wide * 0.88f, high * 0.14f, 0.34f)).Box(P(e * w2 * 0.86f, 0f, 0.28f), P(wide * 0.07f, high * 0.6f, 0.34f));
                    for (int k = 0; k < 7; k++) s.Box(P((k - 3) * wide * 0.12f, e * h2 * 0.56f, 0.1f), P(0.1f, 0.1f, 0.06f));
                    for (int f = -1; f <= 1; f += 2) s.Box(P(e * w2 * 0.72f, f * h2 * 0.74f, 0.2f), P(0.3f, 0.22f, 0.36f));
                }
                return s.Done("shadow lips");
            }), steel);
            Kitbash.Join(w);
            p.Part = WeakPoint(name + " seams", 0f, 0.44f, share, Seam, 0.7f, 0f, 1.2f);
            Mesh slit = MeshKit.Keep("shadow slit " + key, () => new Sculpt().Box(Vector3.zero, P(wide * 0.075f, high * 0.2f, 0.1f), Quaternion.Euler(0f, 0f, -24f)).Done("shadow slit"));
            for (int k = 0; k < 7; k++) Lamp(p.Part.T, slit, P((k - 3) * wide * 0.112f, 0f, 0.26f));
            Ride(p.Part, p.Bed);
            Guard(new Bared(p), p.Part);
            p.Part.Targetable = false;          // until its plate goes: the deeper seams lie nearer you, and would take the shots meant for the open ones

            p.At = P(0f, 0f, -0.12f);
            p.Turn = Quaternion.identity;
            p.T = Joint(p.Bed, "Plate", p.At);
            Bit(p.T, "Skin", Foundry.Sheet("shadow plate " + key, 8, 4, (u, v) =>
            {
                float x = u * 2f - 1f, y = v * 2f - 1f, end = Mathf.Max(0f, Mathf.Abs(x) - 0.8f) * 5f;
                return P(x * w2, y * h2 * (1f - 0.16f * end), -0.34f * (1f - x * x) - 0.12f * (1f - y * y) + 0.16f * end);
            }, (u, v) => 0.16f), white);
            for (int e = -1; e <= 1; e += 2)
            {
                Bit(p.T, "Strake", Foundry.Sheet($"shadow strake {key} {e}", 6, 1, (u, v) => { float x = (u * 2f - 1f) * 0.72f; return P(x * w2, e * h2 * (0.38f + 0.2f * v), -0.34f * (1f - x * x) - 0.2f); }, (u, v) => 0.12f), plating);
                for (int f = -1; f <= 1; f += 2) Bit(p.T, "Latch", Foundry.Hull("shadow latch", Rib(-0.3f, 0.26f, 0.2f, 0.05f), Rib(0.2f, 0.34f, 0.26f, 0.07f)), steel, P(e * w2 * 0.72f, f * h2 * 0.74f, -0.06f));
            }
            Kitbash.Join(p.T);
            plates.Add(p);
        }

        /// <summary>In the middle of the frame, seen only when nothing covers it: a drum of coils round three rods.</summary>
        void BuildReactor()
        {
            reactor = Joint(hung, "Reactor", P(0f, -0.55f, -0.9f));
            Transform c = NewNode("Reactor");
            Mesh rod = Turned("shadow rod", 6, -0.62f, 0f, -0.62f, 0.14f, 0.62f, 0.14f, 0.62f, 0f);
            for (int k = 0; k < 3; k++) Lamp(c, rod, Forge.Polar(k * Tunnel.TwoPi / 3f + Mathf.PI * 0.5f, 0.3f, 0f));
            for (int k = 0; k < 4; k++) Bit(c, "Coil", Turned("shadow coil", 14, -0.09f, 0.56f, -0.09f, 0.74f, 0.09f, 0.74f, 0.09f, 0.56f, -0.09f, 0.56f), steel, P(0f, 0f, -0.48f + k * 0.32f));
            Core = new Part { Name = "Reactor", T = c, Hp = 17, Max = 17, Color = Seam, Size = 2f };
            Ride(Core, reactor);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            if (!bright && FightTime > 0.05f) { bright = true; Shade(); }          // the entrance clears it
            size.Tick(Sizes[layer], 1.1f, 1f, dt);
            ship.localScale = Vector3.one * size.At;
            foreach (Plate p in plates) p.Part.T.localScale = Vector3.one * size.At;
            Core.T.localScale = Vector3.one * size.At;

            // She banks into the way she is going, unless a pass has laid her over.
            Vector3 at = BodyPos;
            float across = Form == 1 && dt > 0f ? (at.x - was.x) / dt : 0f;
            was = at;
            bank = Mathf.Lerp(bank, Mathf.Clamp(across * 3.2f, -30f, 30f), 1f - Mathf.Exp(-4f * dt));
            float to = charging ? rollTo : bank;
            roll.Tick(roll.At + Mathf.DeltaAngle(roll.At, to), 1.1f, 0.85f, dt);
            ship.localRotation = Quaternion.Euler(0f, 0f, roll.At);
            ship.localPosition = new Vector3(0f, -sink, sink * 1.6f);

            foreach (Plate p in plates)
            {
                if (p.Off || p.T == null) continue;
                // Off its latches, square to you, edges trembling.
                float k = Tunnel.EaseOut(p.Lift), tremble = p.Lift > 0.5f ? 1.6f * Mathf.Sin(FightTime * 70f) : 0f;
                p.T.localPosition = p.At + Vector3.back * (1.5f * k);
                p.T.localRotation = p.Turn * Quaternion.Euler(-9f * k, 0f, tremble);
            }
            foreach (WingGun g in guns)
            {
                if (dying) continue;
                g.Fold.Aim = armed ? 0f : 158f;
                if (!armed) g.Gun.Rest();
            }
            tipsOn -= dt;
            for (int k = 0; k < Masts; k++)
            {
                if (!dying) masts[k].Aim = sending ? 0f : 26f + 7f * Mathf.Abs(k - 2);
                Material m = tipsOn > 0f ? tipOn : tipOff;
                if (tips[k].sharedMaterial != m) tips[k].sharedMaterial = m;
            }
            float burn = dying ? 0f : 0.7f + 0.2f * layer + 0.12f * Mathf.PerlinNoise(FightTime * 6f, 3f);
            foreach (Transform b in burns) b.localScale = P(1f, 1f, Mathf.Max(0.02f, burn));
        }

        /// <summary>White at first; darker with every layer she loses.</summary>
        void Shade()
        {
            if (stock == null || !Kitbash.Real) return;
            Color[] by = { new Color(4f, 4.1f, 4.3f), new Color(2.9f, 2.9f, 3f), new Color(2.1f, 2f, 2f) };
            Brighten(stock, by[Mathf.Min(layer, 2)], 1.3f);
        }

        /// <summary>For a pass: her wings, not a round body.</summary>
        protected internal override bool Touches(Vector2 at, float hull)
        {
            Vector3 me = BodyPos;
            float a = -(charging ? rollTo : roll.At) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), k = Sizes[layer];
            var d = new Vector2(at.x - me.x, at.y - me.y);
            var q = new Vector2(d.x * c - d.y * s, d.x * s + d.y * c);
            float wing = layer == 0 ? 9f : 8.5f;
            return Mathf.Abs(q.x) < wing * k + hull && Mathf.Abs(q.y) < 1.95f * k + hull || Mathf.Abs(q.x) < 2.2f * k + hull && q.y > -3.4f * k - hull && q.y < 6f * k + hull;
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.Ping, 0.35f, p == Core ? 0.6f : 0.9f); }

        protected override void OnPartDestroyed(Part p)
        {
            if (Form == 2) { CannonGone(p); return; }
            Vector3 at = p.T.position;
            Vfx.I.Fireball(at, 1.7f * size.At, Seam);
            Effects.I.Debris(at, new Color(0.6f, 0.55f, 0.5f), 7, 0.8f);
            poise.Kick(Vector3.forward * 2f, new Vector3(0f, 0f, -Mathf.Sign(at.x - BodyPos.x) * 24f));
        }

        protected override void OnHalved() { Juice.I.Shake(0.45f); AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.7f); }

        // ---------------------------------------------------------------- what it does

        Plate Next() => plates.Find(p => p.Layer == layer && !p.Off);
        bool Bare() => plates.Exists(p => p.Layer == layer && p.Off && p.Part.Alive);
        bool Done => layer < Layers && Next() == null && !Bare();

        protected override IEnumerator Round()
        {
            if (Done) { yield return Strip(); yield break; }
            if (layer < Layers)
            {
                for (int i = 0; i < (layer == 0 ? 2 : 1); i++)
                {
                    Plate p = Next();
                    if (p == null) break;
                    yield return Throw(p);
                    yield return Wait(0.35f);
                }
            }
            int what = turn++;
            switch (layer)
            {
                case 0: yield return what % 2 == 0 ? Rake(0.8f, 3f) : Recall(2); break;
                case 1:
                    yield return Shift(0.24f, 0.8f);
                    if (what % 3 == 0) yield return Recall(3);
                    else if (what % 3 == 1) yield return Rake(1.05f, 3f);
                    else yield return Hunt(3);
                    break;
                case 2:
                    if (what % 2 == 0) yield return Pass(); else yield return Circle(2.6f, 1.5f);
                    break;
                default:
                    if (what % 3 == 0) yield return Circle(3f, 1.9f);
                    else if (what % 3 == 1) yield return Pass();
                    else { yield return Home(0.7f); yield return Rake(1.25f, 2.6f); }
                    break;
            }
        }

        /// <summary>The latches blow, the plate stands off her for a moment, and then it comes: at where you are, spinning flat.</summary>
        IEnumerator Throw(Plate p)
        {
            float stand = layer == 0 ? 0.7f : layer == 1 ? 0.6f : 0.5f, fly = layer == 0 ? 1.25f : layer == 1 ? 1.1f : 0.95f;
            Warn();
            for (int e = -1; e <= 1; e += 2) Effects.I.Sparks(p.T.TransformPoint(P(e * p.Size.x * 0.36f, 0f, 0f)), Seam, 4);
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.6f);
            for (float t = 0f; t < stand; t += Time.deltaTime) { p.Lift = t / stand; yield return null; }
            // Not if there is nobody to throw it at.
            while (!PlayerReady) yield return null;
            p.Off = p.Part.Targetable = true;
            float way = Random.value < 0.5f ? 1f : -1f;
            G.AddHazard(ThrownPlate.Create(G.HazardRoot, p.T, p.Size * (0.5f * size.At), G.Player.Angle, fly, way * (2.2f + 0.8f * layer)));
            Vector3 out_ = p.Bed.position - BodyPos;
            poise.Kick(Vector3.forward * 4f, new Vector3(-10f, 0f, -Mathf.Sign(out_.x) * 34f));
            Vfx.I.Wake(p.Bed.position + Vector3.back * 1.5f, Seam, 2f * size.At);
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.8f + 0.15f * layer);
            Juice.I.Shake(0.2f);
        }

        /// <summary>The wing guns fold out, and two beams come down either side of you and march round the ring, closing in as they go.</summary>
        IEnumerator Rake(float rate, float hold)
        {
            armed = true;
            float way = Random.value < 0.5f ? 1f : -1f;
            Plate to = plates.Find(p => p.Layer == layer && p.Off && p.Part.Alive);
            if (to != null) way = Mathf.Sign(Tunnel.Delta(G.Player.Angle, AimAt(to.Part)));       // toward the seams that are open
            yield return Wait(0.45f);
            WingBeams b = WingBeams.Create(G.HazardRoot, guns[0].Mouth, guns[1].Mouth, G.Player.Angle, way * rate, 1.05f, hold, Beam, this);
            G.AddHazard(b);
            while (b != null && !b.Dead)
            {
                for (int i = 0; i < 2; i++) guns[i].Gun.Track(b.Lands(i));
                yield return null;
            }
            armed = false;
            yield return Wait(0.4f);
        }

        internal bool Fighting => State == St.Fight;

        /// <summary>Where the open seams nearest this angle are to be shot from; NaN when none are open.</summary>
        internal float OpenSeam(float from)
        {
            if (Form == 2) return Meeting(from);
            float best = float.NaN;
            foreach (Plate p in plates)
                if (p.Part.Alive && p.Part.Targetable && !(Mathf.Abs(Tunnel.Delta(from, AimAt(p.Part))) >= Mathf.Abs(Tunnel.Delta(from, best)))) best = AimAt(p.Part);
            return best;
        }

        /// <summary>The masts stand up and the order goes out; the way through each ring of it is nearer the seams than the last.</summary>
        IEnumerator Recall(int rings)
        {
            sending = true;
            yield return Wait(0.55f);
            float gap = G.Player.Angle;
            for (int n = 0; n < rings; n++)
            {
                Plate to = plates.Find(p => p.Layer == layer && p.Off && p.Part.Alive);
                float left = to != null ? Tunnel.Delta(gap, AimAt(to.Part)) : 0f;
                gap = Tunnel.Wrap(gap + (Mathf.Abs(left) > 0.35f ? Mathf.Clamp(left, -0.9f, 0.9f) : (n % 2 == 0 ? 0.6f : -0.6f)));
                tipsOn = 0.7f;
                Wave(Order, 0.85f, 0.75f, 0.42f, gap);
                yield return Wait(1.25f);
            }
            sending = false;
            yield return Wait(0.5f);
        }

        IEnumerator Hunt(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Seek(G.Player.Angle + (i - (count - 1) * 0.5f) * 1.2f, Seam, 12f);
                yield return Wait(0.35f);
            }
            yield return AimedBurst(() => reactor.position, 3, 0.2f, 17f);
            yield return Wait(0.6f);
        }

        /// <summary>A short slide to another place across the lane.</summary>
        IEnumerator Shift(float outward, float seconds) => Glide(seconds, BodyAngle + Random.Range(1.6f, 2.8f) * (Random.value < 0.5f ? -1f : 1f), outward, Z);

        /// <summary>Round the lane at speed, firing as she goes.</summary>
        IEnumerator Circle(float seconds, float rate)
        {
            armed = true;
            float way = Tunnel.Delta(BodyAngle, G.Player.Angle) > 0f ? 1f : -1f;
            StartCoroutine(OrbitRim(way * rate, seconds, 0.45f));
            yield return Wait(0.5f);
            for (float t = 0.5f; t < seconds; t += 0.62f)
            {
                WingGun g = guns[turn++ % 2];
                foreach (WingGun w in guns) w.Gun.Track(G.Player.Position);
                if (PlayerReady)
                {
                    G.Shots.FireEnemy(g.Mouth.position, G.Player.Angle, 18f, 1.1f);
                    g.Gun.Fire(0.6f);
                    Vfx.I.Wake(g.Mouth.position, Beam, 1.3f);
                }
                yield return Wait(0.62f);
            }
            armed = false;
            yield return Wait(0.2f);
        }

        /// <summary>She lays herself over along your side of the ring and comes through it.</summary>
        IEnumerator Pass()
        {
            float at = G.Player.Angle;
            rollTo = at * Mathf.Rad2Deg + 90f;
            charging = true;
            yield return Charge(at, 1f, 1.15f, 0.95f);
            charging = false;
            yield return Wait(0.2f);
        }

        /// <summary>The last seam of a layer has gone. What is left of the layer comes away, and she falls back into the deep and comes in again, less of her.</summary>
        IEnumerator Strip()
        {
            Warn();
            for (int i = 0; i < 4; i++)
            {
                Vfx.I.Fireball(hung.TransformPoint(P(Random.Range(-5f, 5f), Random.Range(-1.8f, 0.6f), -0.5f)), 1.5f, Seam);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.8f + 0.1f * i);
                yield return Wait(0.13f);
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.7f + 0.1f * layer);
            Juice.I.Shake(0.55f);
            Transform[] go = layer == 0 ? pods : layer == 1 ? cheeks : null;
            if (go != null) for (int i = 0; i < 2; i++) Bones.Shed(go[i], P((i == 0 ? -1f : 1f) * 7f, 2f, 16f));
            else
            {
                // The hull itself: nothing under it but the frame.
                Vfx.I.Fireball(CentrePos, 3.4f, Seam);
                Breakup.I.Wreck(stock, CentrePos, new Vector3(0f, 0f, 8f), 1.8f, 1.9f, 0.5f, 60);
                stock.gameObject.SetActive(false);
                frame.gameObject.SetActive(true);
            }
            foreach (Plate p in plates) if (p.Layer == layer) p.Bed.gameObject.SetActive(false);
            yield return Retreat(52f, 1f, 0.1f);
            layer++;
            size.At = Sizes[layer]; size.Speed = 0f;
            turn = 0;
            SetBody();
            Bones.Pace = 1f + 0.2f * layer;
            if (layer < Layers) Shade(); else CoreOpen = true;
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.9f + 0.2f * layer);
            yield return Home(1.1f - 0.15f * layer);
        }

        // ---------------------------------------------------------------- how it ends

        /// <summary>A frame and an empty bridge. The masts stand up once more and it sends that it is home; it waits; it sends again; nobody answers,
        /// and its lights go out and it settles into the star.</summary>
        protected override IEnumerator Die()
        {
            if (Form == 2) CopyEnds();
            CoreOpen = armed = charging = false;
            dying = true;
            Vfx.I.Fireball(reactor.position, 2.4f, Seam);
            Effects.I.Debris(reactor.position, new Color(0.5f, 0.45f, 0.4f), 12, 1f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.7f);
            Juice.I.Shake(0.6f);
            Core.T.gameObject.SetActive(false);
            foreach (WingGun g in guns) { g.Fold.Limp = true; g.Fold.Droop = 70f; g.Gun.Limp = true; }
            StartCoroutine(Glide(1.6f, BodyAngle, 0f, Z));
            foreach (Skeleton.Hinge m in masts) m.Aim = 0f;
            yield return Wait(1.7f);
            // Three short, twice, and the second time slower.
            for (int n = 0; n < 2; n++)
            {
                for (int k = 0; k < 3; k++)
                {
                    tipsOn = 0.22f + 0.12f * n;
                    AudioHub.I.Play(Sfx.Ping, 0.7f, 1.1f - 0.3f * n);
                    yield return Wait(0.42f + 0.25f * n);
                }
                yield return Wait(1f);
            }
            for (int k = 0; k < Masts; k++) { masts[k].Limp = true; masts[k].Droop = 40f + 9f * k; }
            poise.Lean = new Vector3(16f, 0f, 14f);
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                sink = 2.6f * t * t;
                if (Random.value < 2f * Time.deltaTime) Vfx.I.Fireball(hung.TransformPoint(P(Random.Range(-4f, 4f), -0.8f, 0.5f)), 0.8f, Seam);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.45f);
        }
    }

    /// <summary>
    /// A plate of the Shadow's armour on its way to you (RSG-T210): the plate itself, off her hull, flying straight at one place on the ring and
    /// turning flat about its middle. It is solid, and it stops shots. A mark on the ring says where it will go by.
    /// </summary>
    public sealed class ThrownPlate : Hazard
    {
        const float Thick = 0.8f;
        Transform plate;
        Vector2 half;
        Vector3 from, to;
        Quaternion flat, start;
        float age, fly, rate, angle;
        MeshRenderer mark;

        /// <summary>half: half its width and height, in metres; fly: seconds until it is level with the ring.</summary>
        public static ThrownPlate Create(Transform parent, Transform plate, Vector2 half, float angle, float fly, float rate)
        {
            var go = new GameObject("Thrown Plate");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<ThrownPlate>();
            p.plate = plate; p.half = half; p.fly = fly; p.rate = rate; p.angle = Tunnel.Wrap(angle);
            plate.SetParent(go.transform, true);
            p.from = plate.position; p.start = plate.rotation;
            p.to = Tunnel.Ring(angle);
            float reach = half.x / Tunnel.RingRadius;
            p.mark = MeshKit.Child(go.transform, "Mark", MeshKit.Arc(0.95f, 1.05f, -reach, reach * 2f, 6, 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, angle * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>();
            // Lying along the ring as it gets there.
            p.flat = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f);
            p.Place();
            return p;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);

        float Turn(float at) => rate * (at - fly);

        void Place()
        {
            float u = age / fly;
            plate.position = Vector3.LerpUnclamped(from, to, u);
            plate.rotation = Quaternion.Slerp(start, Quaternion.Euler(0f, 0f, Turn(age) * Mathf.Rad2Deg) * flat, Mathf.Clamp01(age / 0.25f));
            mark.enabled = u < 1f && Mathf.Repeat(age * Mathf.Lerp(5f, 12f, u), 1f) < 0.55f;
        }

        /// <summary>Does it cover this place on the ring's plane, at this moment of its flight?</summary>
        bool Covers(Vector2 p, float hull, float at)
        {
            Vector3 me = Vector3.LerpUnclamped(from, to, at / fly);
            float a = -(Turn(at) + angle + Mathf.PI * 0.5f), c = Mathf.Cos(a), s = Mathf.Sin(a);
            var d = new Vector2(p.x - me.x, p.y - me.y);
            return Mathf.Abs(d.x * c - d.y * s) < half.x + hull && Mathf.Abs(d.x * s + d.y * c) < half.y + hull;
        }

        public override void Tick(float dt, Game game)
        {
            float before = plate.position.z;
            age += dt;
            Place();
            float z = plate.position.z;
            if (before > 0f && z <= 0f) { AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.1f); Juice.I.Shake(0.15f); }
            PlayerShip ship = game.Player;
            if (ship.Alive && before > -Thick && z < Thick && Covers(ship.Position, HullHalf, Mathf.Min(age, fly))) game.PlayerCrash();
            if (z < Tunnel.CameraZ - 4f) Remove();
        }

        public override bool Threatens(float at, float within)
        {
            float left = fly - age;
            return left > -0.12f && left < within && Covers(Tunnel.Ring(at), HullHalf + 0.25f, fly);
        }

        public override bool ShotHits(float at, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (plate.position.z < 0f || Tunnel.SegmentDistance(a, b, plate.position) > half.y) return false;
            Effects.I.Sparks(Vector3.Lerp(a, b, 0.5f), Color.white, 2);
            AudioHub.I.Play(Sfx.Ping, 0.25f);
            return true;
        }
    }

    /// <summary>The Shadow's two wing beams (RSG-T210): they come down either side of you, march round the ring together, and draw in as they go. Fly with
    /// them, between them, or roll out. They are light: a roll goes through.</summary>
    public sealed class WingBeams : Standing
    {
        const float Half = 0.09f, Open = 0.85f, Shut = 0.5f;
        readonly SoftBeam[] beams = new SoftBeam[2];
        readonly Transform[] mouths = new Transform[2];
        MeridianShadow boss;
        float centre, rate;

        public static WingBeams Create(Transform parent, Transform port, Transform starboard, float centre, float rate, float warn, float hold, Color color, MeridianShadow boss)
        {
            WingBeams w = New<WingBeams>(parent, "Wing Beams", warn, hold, false);
            w.centre = centre; w.rate = rate; w.boss = boss;
            w.mouths[0] = port; w.mouths[1] = starboard;
            // Each gun takes the side it is on.
            w.crossed = Mathf.Cos(centre + Open) < Mathf.Cos(centre - Open);
            for (int i = 0; i < 2; i++) w.beams[i] = new SoftBeam(Joint(w.transform, "Beam", Vector3.zero), color, 5);
            w.Draw(0f);
            return w;
        }

        bool crossed;

        /// <summary>Where one of the pair is, at a moment of its life: 1 leads the way the angle grows, -1 the other.</summary>
        float AngleAt(int side, float at)
        {
            float t = Mathf.Clamp(at - WarnTime, 0f, Hold);
            // Gathering way over the first half second.
            float gone = t < 0.5f ? t * t : t - 0.25f;
            return centre + rate * gone + side * Mathf.Lerp(Open, Shut, Tunnel.EaseInOut(t / Hold));
        }

        int Side(int gun) => (gun == 0) == crossed ? 1 : -1;

        /// <summary>Where this gun's beam meets the ring now.</summary>
        public Vector3 Lands(int gun) => Tunnel.Ring(AngleAt(Side(gun), Age));

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            if (r < 0.8f || r > 1.25f) return false;
            float a = Mathf.Atan2(p.y, p.x), wide = Half + hull;
            return Mathf.Abs(Tunnel.Delta(AngleAt(1, at), a)) < wide || Mathf.Abs(Tunnel.Delta(AngleAt(-1, at), a)) < wide;
        }

        /// <summary>Between the two, as near the open seams as there is room to be. Once they are live and you are outside them, stay there.</summary>
        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - 0.55f || Age >= LiveTo || boss == null) return float.NaN;
            float at = Age + 0.12f, half = Tunnel.Delta(AngleAt(-1, at), AngleAt(1, at)) * 0.5f, middle = AngleAt(1, at) - half;
            if (Live && Mathf.Abs(Tunnel.Delta(middle, angle)) > half) return float.NaN;
            float seam = boss.OpenSeam(middle), room = half - Half - 0.2f;
            return Tunnel.Wrap(middle + (float.IsNaN(seam) ? 0f : Mathf.Clamp(Tunnel.Delta(middle, seam), -room, room)));
        }

        protected override void Draw(float dt)
        {
            if (boss == null || !boss.Fighting) { Remove(); return; }
            float power = Age < WarnTime ? 0f : (1f - Left01) * Mathf.Clamp01((Age - WarnTime) * 14f);
            for (int i = 0; i < 2; i++)
            {
                Vector3 from = mouths[i].position, lands = Lands(i), way = (lands - from).normalized;
                beams[i].Show(from, lands + way * 14f, lands, 0.42f, power, Age < WarnTime ? Warned01 : 1f - Left01, 1f);
                if (Live && Random.value < 0.5f) Effects.I.Sparks(lands, new Color(1f, 0.5f, 0.3f), 1);
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.5f, 1.3f); Juice.I.Shake(0.2f); }
    }
}
