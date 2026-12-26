using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of stages 81 to 85, the first half of act 9, LASTLIGHT (RSG-T140), built on the kit.

    /// <summary>What this half act's machines are fitted together with.</summary>
    static class Fitter
    {
        public static readonly Vector3 Back = new Vector3(0f, 180f, 0f);        // parts have their noses at +z, and you are at -z

        public static Mesh RamTube(float r, float length) => Foundry.Lathe($"ram {r} {length}", 10, new Vector2(-0.15f, 0f), new Vector2(-0.15f, r * 1.3f), new Vector2(0.15f, r * 1.3f), new Vector2(0.15f, r), new Vector2(length - 0.2f, r), new Vector2(length - 0.2f, r * 1.2f), new Vector2(length, r * 1.2f), new Vector2(length, 0f));

        /// <summary>A hydraulic ram from a place on one body to a place on another.</summary>
        public static void Ram(Skeleton bones, Transform a, Vector3 from, Transform b, Vector3 to, float thick, Material tube, Material rod)
        {
            Transform barrel = Smith.Node(a, "Ram", from), end = Smith.Node(b, "Ram end", to);
            float length = Mathf.Max(0.6f, (end.position - barrel.position).magnitude);
            MeshKit.Child(barrel, "Tube", RamTube(thick, length * 0.62f), tube, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Rod", RamTube(thick * 0.55f, length * 0.7f), rod, Vector3.zero, Vector3.zero);
            bones.Push(barrel, end);
        }

        /// <summary>A handrail along a path: posts and two bars.</summary>
        public static Mesh Railing(string key, float height, params Vector3[] path) => MeshKit.Keep("railing " + key, () =>
        {
            var s = new Sculpt();
            Vector3 up = Vector3.up * height;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                s.Beam(path[i] + up, path[i + 1] + up, 0.07f).Beam(path[i] + up * 0.55f, path[i + 1] + up * 0.55f, 0.05f);
                int n = Mathf.Max(1, Mathf.RoundToInt((path[i + 1] - path[i]).magnitude / 0.8f));
                for (int k = 0; k <= n; k++) { Vector3 p = Vector3.Lerp(path[i], path[i + 1], k / (float)n); s.Beam(p, p + up, 0.06f); }
            }
            return s.Done("railing");
        });
    }

    // ================================================================ 81

    /// <summary>
    /// Stage 81: a blockade cruiser across the harbour mouth, bow on. Two heavy turrets on the foredeck, an armoured prow, and a pair of folding
    /// ram arms: one drags a dead ship across in front of you, then both put their weight to her and shove her down the tunnel broadside on. Go
    /// through her open hatch. The bridge has its blast shutter up only while the shove is lined up.
    /// </summary>
    public sealed class HarbourGuard : KitBoss
    {
        static readonly Color Paint = new Color(0.72f, 0.76f, 0.84f), Dark = new Color(0.42f, 0.44f, 0.5f), Bridge = new Color(1f, 0.55f, 0.14f), Tracer = new Color(1f, 0.42f, 0.12f), Drive = new Color(0.35f, 0.65f, 1f);
        const float LineUp = 2.6f, Shove = 1.15f, Upper = 4.6f, Fore = 4.9f;

        sealed class Gun { public Transform House; public Skeleton.Turret Aim; public readonly Transform[] Muzzles = new Transform[3]; public MeshRenderer Lamp; }

        readonly Gun[] guns = new Gun[2];
        readonly Skeleton.Limb[] arms = new Skeleton.Limb[2];
        readonly Skeleton.Hinge[] shutters = new Skeleton.Hinge[2], cheeks = new Skeleton.Hinge[4], flaps = new Skeleton.Hinge[6], fingers = new Skeleton.Hinge[4];
        readonly Skeleton.Beat push = new Skeleton.Beat(0.7f, 0.2f, 0.5f, 1f);
        Skeleton.Float frame;
        Skeleton.Hinge bow, stern, radar;
        Transform cruiser, front, back, tower, wound;
        Timed blast;
        ShovedShip ship;
        Material grey, slate, iron, hazard, lit;
        float list, smoke;
        bool dying, broken;

        protected override float Uptime => 0.15f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = R * 0.85f;
            grey = Skins.Of(Surface.Plate, new Color(0.29f, 0.31f, 0.35f), 4f, 0.04f);
            slate = Skins.Of(Surface.Plate, new Color(0.17f, 0.19f, 0.235f), 3.2f, 0.04f);
            iron = Skins.Of(Surface.Plate, new Color(0.09f, 0.095f, 0.11f), 2f, 0.03f);
            hazard = Skins.Of(Surface.Hazard, new Color(0.34f, 0.25f, 0.07f), 1.3f, 0.04f);
            lit = Look.Glow(Bridge, 1.1f);

            cruiser = NewNode("Cruiser");
            cruiser.localPosition = new Vector3(0f, -0.3f, 0.6f);
            cruiser.localRotation = Quaternion.Euler(-19f, 0f, 0f);        // down by the bow, so that her decks are seen
            // She is built in two lengths, that meet under the bridge.
            front = Smith.Node(cruiser, "Fore body", new Vector3(0f, 0f, 1.6f));
            back = Smith.Node(cruiser, "After body", new Vector3(0f, 0f, 1.6f));
            BuildFore();
            BuildAft();
            for (int i = 0; i < 2; i++) BuildGun(i, i == 0 ? -1f : 1f);
            BuildBridge();
            frame = Bones.Hang(cruiser, 0.55f, 0.42f);
            frame.Breath = 0.24f; frame.Roll = 1.5f;
            bow = Bones.Bend(front, Vector3.right, -40f, 40f, 0.8f, 0.4f);
            stern = Bones.Bend(back, Vector3.right, -40f, 40f, 0.8f, 0.4f);
            for (int i = 0; i < 2; i++) BuildArm(i, i == 0 ? -1f : 1f);
            Guard(blast = new Timed(LineUp), Core);
        }

        Kitbash.Job Bit(string name, Color? tint = null, float lights = 0f) => Kitbash.Of(name).Paint(Livery.Grey, tint ?? Paint, lights);

        /// <summary>The fore body, from the ram bow back to the break: hull, layered cheeks, foredeck, anchors, spray plates.</summary>
        void BuildFore()
        {
            Transform t = Smith.Node(front, "Plating");
            Foundry.Rib B(float z, float w, float h, float c, float y = 0f) => new Foundry.Rib(z, w, h, c, y);
            MeshKit.Child(t, "Hull", Foundry.Hull("cruiser fore", B(-10.4f, 0.5f, 1.5f, 0.2f, -0.5f), B(-9.4f, 1.7f, 2.1f, 0.5f, -0.35f), B(-7f, 3.9f, 2.8f, 0.8f, -0.15f), B(-3.6f, 6.2f, 3.2f, 0.9f), B(0f, 7.2f, 3.4f, 0.9f)), slate, Vector3.zero, Vector3.zero);
            // The ram: a beak of three plates stepped back one behind another.
            for (int k = 0; k < 3; k++)
                MeshKit.Child(t, "Beak", Foundry.Hull("cruiser beak" + k, B(-1.6f, 0.35f, 0.5f, 0.1f, -0.7f), B(-0.7f, 1.5f + k * 0.5f, 1.7f + k * 0.35f, 0.35f, -0.25f), B(0.5f, 2.5f + k * 0.85f, 2.2f + k * 0.35f, 0.5f), B(0.8f, 2.2f + k * 0.85f, 1.9f + k * 0.35f, 0.5f)), k == 1 ? iron : grey, new Vector3(0f, -0.35f + k * 0.04f, -10f + k * 1.5f), Vector3.zero);
            // Foredeck, set in, with a breakwater before the guns.
            MeshKit.Child(t, "Deck", Foundry.Hull("cruiser deck", B(-8f, 1.5f, 0.3f, 0.1f), B(-6f, 3.4f, 0.3f, 0.1f), B(-3f, 5.4f, 0.3f, 0.1f), B(0f, 6.4f, 0.3f, 0.1f)), grey, new Vector3(0f, 1.62f, 0f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                MeshKit.Child(t, "Breakwater", Foundry.Hull("cruiser breakwater", B(-0.12f, 2.6f, 0.75f, 0.12f), B(0.12f, 2.4f, 0.6f, 0.12f)), iron, new Vector3(s * 1.05f, 2.05f, -6.4f), new Vector3(20f, s * -32f, 0f));
                Bit("CraizanStar_Armor2").Fill(1.7f, 1f, 5.6f).Mirror(s < 0).Put(t, new Vector3(s * 2.55f, -0.7f, -4.6f), new Vector3(0f, 180f - s * -19f, s * 74f));
                Bit("SpaceExcalibur_Armor_01", Dark).Fill(0.4f, 1.6f, 4.6f).Mirror(s < 0).Put(t, new Vector3(s * 3.45f, 0.35f, -2.3f), new Vector3(0f, 180f + s * 12f, 0f));
                Bit("GalacticLeopard_Parts_Fender").Fill(1.9f, 1.7f, 5.4f).Mirror(s < 0).Put(t, new Vector3(s * 3.6f, -1f, -1.6f), new Vector3(0f, 180f + s * 10f, 0f));
                Bit("SpaceSphinx_PipeSec", Dark).Fit(1.1f).Put(t, new Vector3(s * 0.7f, 1.9f, -7.3f), new Vector3(0f, s * 20f, 0f));
                Bit("Bridge_TurretRockets", Dark).Fill(0.8f, 0.7f, 1f).Put(t, new Vector3(s * 3f, 1.95f, -0.6f), Fitter.Back);
                // Anchor in its pocket.
                MeshKit.Child(t, "Anchor", Foundry.Rod("cruiser anchor", 5, 0.1f, 0.1f, new Vector3(-0.42f, 0.3f, 0f), new Vector3(-0.3f, -0.1f, -0.05f), new Vector3(0f, -0.26f, -0.1f), new Vector3(0.3f, -0.1f, -0.05f), new Vector3(0.42f, 0.3f, 0f)), iron, new Vector3(s * 1.5f, -0.1f, -8.35f), new Vector3(0f, s * -40f, 0f));
                for (int k = 0; k < 4; k++) MeshKit.Child(t, "Scuttle", MeshKit.Box(new Vector3(0.5f, 0.09f, 0.08f)), Look.Glow(Bridge, 0.7f), new Vector3(s * (2.1f + k * 0.42f), 0.95f, -7.1f + k * 1.1f), new Vector3(0f, s * -58f, 0f));
            }
            for (int k = 0; k < 9; k++) MeshKit.Child(t, "Frame", MeshKit.Box(new Vector3(0.12f, 0.1f, 1.6f)), iron, new Vector3((k - 4) * 0.62f, 1.8f, -1.2f - Mathf.Abs(k - 4) * -0.18f), Vector3.zero);
            MeshKit.Child(t, "Bow light", MeshKit.Ico(0.13f, 1), Look.Glow(Color.white, 1.8f), new Vector3(0f, 1.95f, -8f), Vector3.zero);
            Kitbash.Join(t);
            for (int k = 0; k < 4; k++)
            {
                // Loose cheek plates that rattle and open with the shove.
                float s = k % 2 == 0 ? -1f : 1f;
                Transform h = Smith.Node(front, "Cheek", new Vector3(s * (2.3f + (k / 2) * 0.9f), 0.5f, -7.6f + (k / 2) * 2.3f));
                h.localRotation = Quaternion.Euler(0f, s * -36f, 0f);
                MeshKit.Child(h, "Plate", Foundry.Hull("cruiser cheek", B(-0.12f, 1.9f, 1.5f, 0.35f), B(0.12f, 2.2f, 1.8f, 0.4f)), k < 2 ? grey : slate, new Vector3(0f, -0.7f, -0.2f), Vector3.zero);
                cheeks[k] = Bones.Bend(h, Vector3.right, -26f, 8f, 2.4f, 0.25f);
            }
        }

        /// <summary>The after body: a broader hull with a sponson down each side, engine block, vents that work.</summary>
        void BuildAft()
        {
            Transform t = Smith.Node(back, "Plating");
            Foundry.Rib B(float z, float w, float h, float c, float y = 0f) => new Foundry.Rib(z, w, h, c, y);
            MeshKit.Child(t, "Hull", Foundry.Hull("cruiser aft", B(0f, 7.2f, 3.4f, 0.9f), B(4f, 8.4f, 3.8f, 1f, 0.1f), B(8f, 7.8f, 3.6f, 1f, 0.2f), B(9.4f, 6f, 2.8f, 0.8f, 0.2f)), slate, Vector3.zero, Vector3.zero);
            Bit("VoidWhale_Main_Link").Fill(9.2f, 4f, 2.4f).Put(t, new Vector3(0f, 0.1f, 2f), Fitter.Back);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit("VoidWhale_Main_Side").Fill(2.4f, 2.2f, 8.4f).Put(t, new Vector3(s * 5f, 0.1f, 4.2f), new Vector3(0f, 180f, s * -14f));
                Bit("StriderOx_Thruster", Dark).Fill(1.7f, 2.5f, 4.6f).Mirror(s < 0).Put(t, new Vector3(s * 3.2f, 1.9f, 5.4f), Fitter.Back);
                Bit("GalacticLeopard_Main_Wing").Fill(0.6f, 3.4f, 4.6f).Put(t, new Vector3(s * 5.6f, 1.9f, 6.4f), new Vector3(0f, 180f, s * -24f));
                Bit("Cylinderical_Thruster", Dark).Fill(2.6f, 2.6f, 2.8f).Put(t, new Vector3(s * 2f, 0f, 9.8f), Fitter.Back);
                Lastlight.Glow(back, new Vector3(s * 4.6f, 0.2f, 11.4f), Drive, 9f, 0.5f);
                MeshKit.Child(t, "Side light", MeshKit.Ico(0.16f, 1), Look.Glow(s < 0 ? Lastlight.Green : Lastlight.Red, 2f), new Vector3(s * 6.1f, 0.9f, 0.4f), Vector3.zero);
            }
            Kitbash.Join(t);
            for (int k = 0; k < 6; k++)
            {
                float s = k < 3 ? -1f : 1f;
                Transform h = Smith.Node(back, "Vent", new Vector3(s * 3.2f, 3.3f, 3.6f + k % 3 * 0.9f));
                MeshKit.Child(h, "Louvre", Foundry.Hull("cruiser louvre", B(0f, 1.3f, 0.12f, 0.04f), B(0.8f, 1.2f, 0.1f, 0.04f)), iron, Vector3.zero, Vector3.zero);
                flaps[k] = Bones.Bend(h, Vector3.right, -70f, 2f, 3f, 0.3f);
            }
        }

        /// <summary>The tower: four stepped storeys of armour, a bridge that is one long slit, its two-leaf shutter, masts and a radar.</summary>
        void BuildBridge()
        {
            tower = Smith.Node(back, "Tower", new Vector3(0f, 1.6f, 1.7f));
            Transform t = Smith.Node(tower, "Armour");
            Foundry.Rib B(float z, float w, float h, float c, float y = 0f) => new Foundry.Rib(z, w, h, c, y);
            MeshKit.Child(t, "Base", Foundry.Hull("bridge base", B(-1.9f, 3f, 1.1f, 0.3f), B(-1.1f, 4.5f, 1.5f, 0.4f), B(2.6f, 4.6f, 1.6f, 0.4f)), grey, new Vector3(0f, 0.7f, 0f), Vector3.zero);
            MeshKit.Child(t, "Second", Foundry.Hull("bridge second", B(-1.2f, 2.8f, 0.8f, 0.25f), B(-0.6f, 3.6f, 1.2f, 0.3f), B(2.2f, 3.6f, 1.3f, 0.3f)), slate, new Vector3(0f, 1.8f, 0.1f), Vector3.zero);
            // The bridge itself: brow and chin with the slit between.
            MeshKit.Child(t, "Chin", Foundry.Hull("bridge chin", B(-1.5f, 3.2f, 0.4f, 0.15f, 0f), B(-0.8f, 4.3f, 0.75f, 0.25f, -0.05f), B(1.6f, 4f, 0.8f, 0.25f)), grey, new Vector3(0f, 2.55f, -0.1f), Vector3.zero);
            MeshKit.Child(t, "Brow", Foundry.Hull("bridge brow", B(-1.75f, 3.3f, 0.22f, 0.08f, -0.05f), B(-0.9f, 4.5f, 0.55f, 0.18f), B(1.6f, 4.1f, 0.8f, 0.25f, 0.1f)), slate, new Vector3(0f, 3.85f, -0.1f), Vector3.zero);
            MeshKit.Child(t, "Back wall", Foundry.Hull("bridge back", B(0f, 3.8f, 1.2f, 0.2f), B(1.6f, 3.6f, 1.2f, 0.2f)), slate, new Vector3(0f, 3.2f, 0f), Vector3.zero);
            for (int k = -2; k <= 2; k++) MeshKit.Child(t, "Mullion", MeshKit.Box(new Vector3(0.16f, 1f, 0.24f)), iron, new Vector3(k * 0.84f, 3.2f, -1.22f + Mathf.Abs(k) * 0.14f), new Vector3(0f, k * -9f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit("Bridge_TurretsArm").Fill(1f, 0.9f, 2.4f).Put(t, new Vector3(s * 2.5f, 3.3f, 0.3f), Fitter.Back);
                Bit("CraizanStar_MissileLauncher", Dark).Fill(1.6f, 0.8f, 1.7f).Put(t, new Vector3(s * 2.1f, 2.1f, 1.4f), Fitter.Back);
                Bit("ForceBadger_Sensor", Dark).Fit(0.9f).Put(t, new Vector3(s * 1.4f, 4.5f, -0.3f), Fitter.Back);
                Bit("Storage_AntennaShort", Dark).Tall(2.6f).Pivot(0f, -1f, 0f).Put(t, new Vector3(s * 1.1f, 4.2f, 0.9f), new Vector3(8f, 0f, s * -8f));
            }
            MeshKit.Child(t, "Mast", Lastlight.Lattice(3.2f, 0.7f, 0.1f, 5), iron, new Vector3(0f, 4.1f, 1f), new Vector3(0f, 0f, 90f));
            Kitbash.Join(t);
            Transform dish = Smith.Node(tower, "Radar", new Vector3(0f, 7.3f, 1f));
            MeshKit.Child(dish, "Bar", Foundry.Sheet("cruiser radar", 8, 2, (u, v) => new Vector3((u - 0.5f) * 3f, (v - 0.5f) * 0.7f, 0.5f * (u - 0.5f) * (u - 0.5f) * 2f), (u, v) => 0.08f), grey, Vector3.zero, Vector3.zero);
            Bit("Bridge_TurretNeck", Dark).Fill(0.4f, 0.6f, 0.4f).Put(dish, new Vector3(0f, -0.4f, 0.1f));
            radar = Bones.Bend(dish, Vector3.up, -4000f, 4000f, 0.8f, 0.9f);

            Heart("Bridge", 100, Bridge, 0.6f, -3f);
            Ride(Core, Smith.Node(tower, "Slit", new Vector3(0f, 3.2f, -0.72f)));
            Lamp(Core.T, Foundry.Hull("bridge glass", B(-0.3f, 3f, 0.78f, 0.1f), B(0.1f, 3.7f, 0.9f, 0.1f)), Vector3.zero);
            for (int k = 0; k < 2; k++)
            {
                // One leaf rolls up over the brow, the other drops across the chin.
                bool up = k == 0;
                Transform h = Smith.Node(tower, "Shutter", new Vector3(0f, 3.2f, 0.7f));
                MeshKit.Child(h, "Leaf", Foundry.Sheet("bridge shutter" + k, 10, 3, (u, v) =>
                {
                    float x = (u - 0.5f) * 4.2f, a = (up ? Mathf.Lerp(0f, 0.32f, v) : Mathf.Lerp(-0.32f, 0f, v));
                    return new Vector3(x, Mathf.Sin(a) * 2.25f, -Mathf.Cos(a) * 2.25f + 0.09f * x * x);
                }, (u, v) => 0.14f), grey, Vector3.zero, Vector3.zero);
                for (int j = -1; j <= 1; j++) MeshKit.Child(h, "Rib", MeshKit.Box(new Vector3(0.14f, 0.5f, 0.12f)), iron, new Vector3(j * 1.2f, up ? 0.36f : -0.36f, -2.24f + 0.13f * j * j), new Vector3(up ? 9f : -9f, 0f, 0f));
                shutters[k] = Bones.Bend(h, up ? Vector3.right : Vector3.left, -3f, 60f, 1.9f, 0.42f);
            }
        }

        /// <summary>A heavy triple turret: barbette, sloped gunhouse with plates laid on it, rangefinder ears, three long barrels.</summary>
        void BuildGun(int i, float s)
        {
            var g = guns[i] = new Gun();
            Transform seat = Smith.Node(front, "Gun seat", new Vector3(s * 1.95f, 1.75f, -3.3f + (i == 0 ? 0f : 0.9f)));
            seat.localRotation = Quaternion.Euler(0f, 180f, 0f);
            MeshKit.Child(seat, "Barbette", Foundry.Lathe("cruiser barbette", 20, new Vector2(-0.4f, 1.5f), new Vector2(0.35f, 1.5f), new Vector2(0.5f, 1.3f), new Vector2(0.5f, 0f)), iron, Vector3.zero, new Vector3(-90f, 0f, 0f));
            g.House = Smith.Node(seat, "Gunhouse", new Vector3(0f, 0.5f, 0f));
            Transform t = Smith.Node(g.House, "Armour"), b = Smith.Node(g.House, "Barrels", new Vector3(0f, 0.6f, 1.1f));
            MeshKit.Child(t, "Shell", Foundry.Hull("cruiser gunhouse", new Foundry.Rib(-2f, 2.1f, 0.9f, 0.25f, 0.62f), new Foundry.Rib(-1.2f, 3f, 1.35f, 0.35f, 0.66f), new Foundry.Rib(0.5f, 3f, 1.3f, 0.35f, 0.64f), new Foundry.Rib(1.7f, 2.3f, 0.5f, 0.18f, 0.35f)), grey, Vector3.zero, Vector3.zero);
            Bit("LightFox_CockpitCover", Dark).Fill(1.1f, 0.4f, 1.4f).Put(t, new Vector3(0f, 1.4f, -0.4f));
            for (int k = -1; k <= 1; k += 2)
            {
                Bit("SpaceExcalibur_Armor_02").Fill(0.3f, 1.1f, 2.4f).Mirror(k < 0).Put(t, new Vector3(k * 1.5f, 0.62f, -0.4f));
                Bit("Bridge_TurretNeck", Dark).Fill(0.5f, 0.6f, 0.5f).Put(t, new Vector3(k * 1.65f, 1f, -1f), new Vector3(0f, 0f, 90f));
            }
            for (int k = 0; k < 3; k++)
            {
                float x = (k - 1) * 0.72f;
                MeshKit.Child(b, "Mantlet", Foundry.Hull("cruiser mantlet", new Foundry.Rib(-0.5f, 0.66f, 0.8f, 0.2f), new Foundry.Rib(0.45f, 0.46f, 0.5f, 0.15f)), iron, new Vector3(x, 0f, 0.2f), Vector3.zero);
                MeshKit.Child(b, "Tube", Foundry.Lathe("cruiser barrel", 12, new Vector2(0f, 0f), new Vector2(0f, 0.25f), new Vector2(1.5f, 0.22f), new Vector2(1.55f, 0.16f), new Vector2(3.5f, 0.135f), new Vector2(3.55f, 0.22f), new Vector2(4.1f, 0.22f), new Vector2(4.1f, 0.11f), new Vector2(3.6f, 0.08f), new Vector2(3.6f, 0f)), k == 1 ? slate : iron, new Vector3(x, 0f, 0.3f), Vector3.zero);
                g.Muzzles[k] = Smith.Node(b, "Muzzle", new Vector3(x, 0f, 4.5f));
            }
            g.Lamp = MeshKit.Child(g.House, "Sight", MeshKit.Box(new Vector3(0.5f, 0.07f, 0.06f)), Look.Glow(Lastlight.Red, 1.8f), new Vector3(0f, 1.02f, 1.02f), Vector3.zero).GetComponent<MeshRenderer>();
            Kitbash.Join(t); Kitbash.Join(b);
            g.Aim = Bones.Gun(g.House, b, 70f, 50f, 30f, 110f);
        }

        /// <summary>A ram arm: shoulder in the sponson, box-section upper arm, elbow drum, forearm with twin rams, and a pusher head with two
        /// catches that hook on.</summary>
        void BuildArm(int i, float s)
        {
            Transform upper = Smith.Node(back, "Ram arm", new Vector3(s * 5.2f, 0.2f, 0.4f)), lower = Smith.Node(upper, "Forearm", new Vector3(0f, 0f, Upper)), head = Smith.Node(lower, "Ram head", new Vector3(0f, 0f, Fore));
            Transform a = Smith.Node(upper, "Plating"), b = Smith.Node(lower, "Plating"), c = Smith.Node(head, "Plating");
            Bit("Cylinderical_Joint", Dark).Fill(1.9f, 1.9f, 1.9f).Put(a);
            Bit("VoidWhale_Parts_Arm").Fill(1.2f, 1.6f, 5f).Pivot(0f, 0f, -0.9f).Mirror(s < 0f).Put(a);
            Bit("SpaceExcalibur_Armor_01").Fill(0.4f, 1.5f, 3.8f).Pivot(0f, 0f, -1f).Put(a, new Vector3(s * 0.7f, 0.1f, 0.6f));
            MeshKit.Child(b, "Elbow", Foundry.Lathe("ram elbow", 14, new Vector2(-1f, 0f), new Vector2(-1f, 0.6f), new Vector2(-0.8f, 0.85f), new Vector2(0.8f, 0.85f), new Vector2(1f, 0.6f), new Vector2(1f, 0f)), iron, Vector3.zero, new Vector3(0f, 90f, 0f));
            Bit("MeteorMantis_Arm").Fill(1.1f, 1.3f, 5f).Pivot(0f, 0f, -0.92f).Mirror(s < 0f).Put(b);
            Bit("Bridge_TurretRotator", Dark).Fill(1.2f, 1.3f, 1.3f).Put(c);
            MeshKit.Child(c, "Pusher", Foundry.Hull("ram pusher", new Foundry.Rib(0.4f, 1.5f, 2.2f, 0.4f), new Foundry.Rib(0.9f, 2.4f, 3.6f, 0.6f), new Foundry.Rib(1.35f, 2.5f, 3.8f, 0.6f)), slate, Vector3.zero, Vector3.zero);
            for (int k = -1; k <= 1; k++) MeshKit.Child(c, "Pad", Foundry.Hull("ram pad", new Foundry.Rib(0f, 2.2f, 0.9f, 0.2f), new Foundry.Rib(0.28f, 2f, 0.7f, 0.2f)), k == 0 ? hazard : iron, new Vector3(0f, k * 1.15f, 1.34f), Vector3.zero);
            Kitbash.Join(a); Kitbash.Join(b); Kitbash.Join(c);
            for (int k = 0; k < 2; k++)
            {
                float u = k == 0 ? -1f : 1f;
                Transform hook = Smith.Node(head, "Catch", new Vector3(0f, u * 1.8f, 0.9f));
                MeshKit.Child(hook, "Hook", Foundry.Rod("ram catch" + k, 5, 0.24f, 0.05f, Vector3.zero, new Vector3(0f, u * 0.5f, 0.5f), new Vector3(0f, u * 0.4f, 1.2f), new Vector3(0f, u * -0.1f, 1.5f)), iron, Vector3.zero, Vector3.zero);
                fingers[i * 2 + k] = Bones.Bend(hook, Vector3.right * u, -20f, 50f, 2.6f, 0.4f);
            }
            arms[i] = Bones.Arm(upper, lower, head, 1.1f, 0.55f);
            arms[i].Elbow = new Vector3(s, 0.35f, 0f);
            Fitter.Ram(Bones, upper, new Vector3(0f, 0.95f, 1.2f), lower, new Vector3(0f, 0.8f, 1.4f), 0.19f, iron, grey);
            Fitter.Ram(Bones, back, new Vector3(s * 3.4f, -0.6f, -0.2f), upper, new Vector3(0f, -0.6f, 1.7f), 0.17f, iron, grey);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            yield return Salvo(Halved ? 4 : 3);
            yield return Wait(0.25f);
            yield return Broadside();
            yield return Wait(0.4f);
        }

        /// <summary>The turrets lay on you by turns, and each fires its three barrels one after another.</summary>
        IEnumerator Salvo(int rounds)
        {
            for (int n = 0; n < rounds; n++)
            {
                Gun g = Halved ? guns[1] : guns[n % 2];
                for (float t = 0f; t < 0.32f || (g.Aim.OnMark < 0.985f && t < 0.8f); t += Time.deltaTime) yield return null;
                for (int k = 0; k < 3; k++)
                {
                    int barrel = k;
                    g.Aim.Fire(0.4f);
                    Vector3 at = g.Muzzles[barrel].position;
                    Effects.I.Muzzle(at, Tracer, 1.6f);
                    Vfx.I.Burn(at, 0.7f, 0.5f);
                    frame.Kick(new Vector3(0f, 0f, 0.8f), new Vector3(5f, g == guns[0] ? 5f : -5f, 0f));
                    StartCoroutine(AimedBurst(() => g.Muzzles[barrel].position, 1, 0.1f, 17f));
                    yield return Wait(0.13f);
                }
            }
        }

        /// <summary>A dead ship is dragged across, and shoved. After half health a second follows from the other side, close behind.</summary>
        IEnumerator Broadside()
        {
            float side = Random.value < 0.5f ? -1f : 1f, hatch = Tunnel.Wrap(G.Player.Angle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.8f, 2.3f));
            blast.Show(LineUp + 0.2f);
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.55f);
            yield return Send(side, hatch, 0);
            if (!Halved) { yield return Wait(Shove * 0.8f); yield break; }
            blast.Show(LineUp * 0.8f);
            hatch = Tunnel.Wrap(hatch + (Random.value < 0.5f ? -1f : 1f) * Random.Range(1.2f, 2.2f));
            yield return Send(-side, hatch, 1);
            yield return Wait(Shove * 0.8f);
        }

        IEnumerator Send(float side, float hatch, int n)
        {
            // She hangs well clear of the guns, and of the prow.
            ship = ShovedShip.Create(G, side, hatch, CurrentZ - 5.2f, n == 0 ? LineUp : LineUp * 0.82f, Shove, n);
            G.AddHazard(ship);
            float wait = ship.LineTime;
            yield return Wait(wait - 0.72f);
            push.Go();
            yield return Wait(0.72f);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.45f);
            Juice.I.Shake(0.35f);
            frame.Kick(new Vector3(0f, 0f, -3f), new Vector3(-12f, 0f, 0f));
            foreach (Skeleton.Hinge c in cheeks) c.Kick(Random.Range(-160f, 160f));
            for (int i = 0; i < 2; i++) Effects.I.Sparks(arms[i].Grip.position, Tracer, 10);
            yield return Wait(0.25f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            CoreOpen = blast.Open(Core) && State == St.Fight;
            float t = FightTime;
            push.Tick(dt);
            bool lining = ship != null && !ship.Dead && ship.Lining;
            // Half shut is as far as the upper leaf goes once it is bent.
            shutters[0].Aim = CoreOpen ? 46f : Halved ? 9f + 2f * Mathf.Sin(t * 9f) : 0f;
            shutters[1].Aim = CoreOpen ? 38f : 0f;
            radar.Aim += dt * 70f * (dying ? 0.1f : 1f);
            for (int k = 0; k < 6; k++) flaps[k].Aim = push.Draw > 0.2f || push.Blow > 0.2f ? -58f : -14f - 12f * Mathf.Sin(t * 1.4f - k % 3 * 0.8f);
            for (int k = 0; k < 4; k++) cheeks[k].Aim = dying ? -20f : push.Mix(-4f + 3f * Mathf.Sin(t * 1.9f - k * 0.7f), -22f, 5f);
            if (!dying)
            {
                // Drawn up to its height, then its whole length is thrown behind the arms.
                frame.Shift = push.Mix(new Vector3(Mathf.Sin(t * 0.5f) * 0.7f, 0.25f * Mathf.Sin(t * 0.83f), 0f), new Vector3(0f, 0.8f, 2.2f), new Vector3(0f, -0.4f, -1.2f));
                frame.Lean = new Vector3(push.Mix(0f, 6f, -4f), Mathf.Sin(t * 0.5f) * 11f * (lining ? 0.2f : 1f) + (lining ? ship.Side * 7f * ship.Out : 0f), list + Mathf.Cos(t * 0.5f) * -4f);
                bow.Aim = push.Mix(0f, 2f, -3f) + 0.8f * Mathf.Sin(t * 1.1f); stern.Aim = push.Mix(0f, -2f, 2f) + 0.8f * Mathf.Sin(t * 1.1f - 0.9f);
                for (int i = 0; i < 2; i++) if (i == 1 || !Halved) guns[i].Aim.Track(Tunnel.Ring(G.Player.Angle));
                PoseArms(t, lining);
            }
            if ((smoke -= dt) <= 0f && State != St.Done)
            {
                smoke = Halved ? 0.1f : 0.35f;
                int s = Random.Range(0, 6);
                Effects.I.Burst(flaps[s].T.position, new Color(0.22f, 0.24f, 0.28f), 0.5f, 2, false);
                if (Halved) Vfx.I.Burn(guns[0].House.TransformPoint(new Vector3(0f, 0.8f, -0.4f)), 1.2f, 0.4f);
            }
        }

        void PoseArms(float t, bool lining)
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Skeleton.Limb a = arms[i];
                bool near = lining && s == ship.Side;
                Vector3 to;
                if (push.Busy && ship != null && !ship.Dead)
                {
                    // Both heads go to her side; they draw back, and drive.
                    Vector3 on = back.InverseTransformPoint(ship.Flank(s * 5.6f));
                    to = on + new Vector3(0f, 0f, 1.4f + push.Mix(0f, 1.6f, -1f));
                    to.z = Mathf.Max(to.z, -8.4f);
                }
                else if (near) to = back.InverseTransformPoint(ship.Grip) + new Vector3(0f, 0f, 1.2f);
                // Folded back along the flanks like a mantis's, never quite still.
                else to = new Vector3(s * (7.6f + 0.3f * Mathf.Sin(t * 1.3f + i)), 0.9f + 0.35f * Mathf.Sin(t * 1.7f + i * 2f), -3.8f + 0.4f * Mathf.Sin(t * 0.9f + i));
                a.Reach = to;
                // The head stays square to what it pushes.
                a.Wrist = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(a.Grip.parent.rotation) * transform.rotation * Quaternion.Euler(0f, 180f, 0f), push.Busy ? 1f : 0.55f).eulerAngles;
                for (int k = 0; k < 2; k++) fingers[i * 2 + k].Aim = near && !push.Busy ? 34f : push.Busy ? -14f : 6f + 8f * Mathf.Sin(t * 1.8f + k + i);
            }
        }

        // ---------------------------------------------------------------- hurt, and the end

        /// <summary>The port turret burns out and drops its barrels, its cheek plates go, and she takes a list.</summary>
        protected override void OnHalved()
        {
            Vfx.I.Fireball(guns[0].House.position, 1.9f, Tracer);
            Effects.I.Debris(guns[0].House.position, Paint * 0.5f, 12, 1.6f);
            guns[0].Aim.Limp = true;
            guns[0].Lamp.sharedMaterial = Look.Lit(new Color(0.05f, 0.05f, 0.05f));
            Bones.Shed(cheeks[2].T, new Vector3(-6f, 4f, -6f));
            list = 7f;
            Bones.Jolt(1.7f);
        }

        /// <summary>Her guns droop, her back breaks under the bridge, and the two ends settle across the harbour mouth, burning.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            if (ship != null && !ship.Dead) ship.Remove();
            StartCoroutine(Glide(1f, BodyAngle, 0f, Z));
            Bones.Jolt(1.6f);
            guns[0].Aim.Limp = true;
            yield return Wait(0.45f);
            guns[1].Aim.Limp = true;
            guns[1].Lamp.sharedMaterial = Look.Lit(new Color(0.05f, 0.05f, 0.05f));
            foreach (Skeleton.Limb a in arms) a.Limp = true;
            AudioHub.I.Play(Sfx.Back, 0.8f, 0.4f);
            float fire = 0f;
            for (float t = 0f; t < 4.6f; t += Time.deltaTime)
            {
                float give = Tunnel.EaseInOut(Mathf.Clamp01((t - 0.7f) / 0.8f)), down = Tunnel.EaseInOut(Mathf.Clamp01(t / 4f));
                frame.Breath = 0.05f;
                frame.Shift = new Vector3(0f, -1.6f * down + 0.8f * give, 0f);
                frame.Lean = new Vector3(4f * give, 26f * down, 7f + 10f * down);
                bow.Aim = -21f * give; stern.Aim = 19f * give;
                if (!broken && t > 0.85f)
                {
                    broken = true;
                    wound = Smith.Node(cruiser, "Break", new Vector3(0f, 0.6f, 1.6f));
                    MeshKit.Child(wound, "Fire", Foundry.Lathe("cruiser wound", 12, new Vector2(-0.8f, 0f), new Vector2(-0.4f, 1.9f), new Vector2(0f, 2.5f), new Vector2(0.4f, 1.9f), new Vector2(0.8f, 0f)), Look.Glow(Tracer, 2f), Vector3.zero, Vector3.zero);
                    AudioHub.I.Play(Sfx.BigBoom, 1f, 0.4f);
                    Juice.I.Shake(0.8f);
                    Bones.Jolt(1.5f);
                    bow.Kick(-90f); stern.Kick(90f);
                    for (int k = -3; k <= 3; k++) { Vector3 at = cruiser.TransformPoint(new Vector3(k * 1.2f, 1.6f, 1.6f)); Vfx.I.Fireball(at, 1.2f, Tracer); Effects.I.Debris(at, Paint * 0.4f, 4, 1.4f); }
                    Bones.Shed(cheeks[3].T, new Vector3(6f, 5f, -6f));
                }
                if ((fire -= Time.deltaTime) <= 0f)
                {
                    fire = 0.09f;
                    Vfx.I.Burn(cruiser.TransformPoint(new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(0.5f, 2.4f), 1.6f + Random.Range(-1f, 1f) * (1f + t))), Random.Range(1f, 2.2f), Random.Range(0.2f, 0.6f));
                    if (Random.value < 0.14f) { Vfx.I.Fireball(front.TransformPoint(new Vector3(Random.Range(-2f, 2f), 1.6f, Random.Range(-7f, 0f))), 1.2f, Tracer); AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f); Bones.Jolt(0.35f); }
                }
                yield return null;
            }
            Blast(5f);
        }
    }

    /// <summary>
    /// A whole ship, broadside on, with a round cargo hatch open right through her where it crosses the ring (RSG-T140). She is hauled in from one
    /// side, hangs a moment, and is shoved down the tunnel. Solid but for the hatch, from bow to stern.
    /// </summary>
    public sealed class ShovedShip : Hazard
    {
        const float Hole = 2.75f, Thick = 2.1f, Slide = 36f, Ring = Tunnel.RingRadius;
        static readonly Vector2[] Profile = { new Vector2(25f, 5.6f), new Vector2(23.4f, 1f), new Vector2(18f, -7f), new Vector2(13f, -10.2f), new Vector2(-19f, -10.2f), new Vector2(-23f, -7.4f), new Vector2(-24f, 0f), new Vector2(-23.4f, 8f), new Vector2(-19f, 10.2f), new Vector2(14f, 10.2f), new Vector2(23f, 8.4f) };

        public float Side { get; private set; }
        public float LineTime { get; private set; }
        public bool Lining => age < LineTime;
        /// <summary>How far to the side she still is: 1 as she comes into view, 0 in line.</summary>
        public float Out => Mathf.Abs(across) / Slide;
        /// <summary>Where a ram arm has hold of her as she is dragged in: her near end.</summary>
        public Vector3 Grip => transform.TransformPoint(new Vector3(-Side * 17f, 1f, Thick + 0.4f));
        /// <summary>Where a ram is planted on her far side, this far out from the middle.</summary>
        public Vector3 Flank(float x) => transform.TransformPoint(new Vector3(x, 1f, Thick + 0.4f));

        float hatch, z, z0, shove, age, across, roll, speed, flare;
        Vector2 hole;
        Transform door;
        readonly List<MeshRenderer> lamps = new List<MeshRenderer>();

        public static ShovedShip Create(Game g, float side, float hatch, float from, float line, float shove, int n)
        {
            var go = new GameObject("Shoved Ship");
            go.transform.SetParent(g.HazardRoot, false);
            var s = go.AddComponent<ShovedShip>();
            s.Side = side; s.hatch = Tunnel.Wrap(hatch); s.z = s.z0 = from; s.LineTime = line; s.shove = shove;
            s.roll = n == 0 ? 0f : Random.Range(-0.16f, 0.16f);
            s.hole = Lastlight.Turned(Tunnel.Ring(hatch), -s.roll);
            s.across = side * Slide;
            s.Raise(n);
            s.Place();
            return s;
        }

        static float Bulge(float y) => -1.5f * (1f - Mathf.Pow(Mathf.Abs(y) / 10.6f, 2.4f)) - (y > 6.4f ? 0.25f : 0f);

        /// <summary>How far from the hatch's middle her outline is, this way.</summary>
        static float Edge(Vector2 from, Vector2 way)
        {
            float best = 60f;
            for (int i = 0; i < Profile.Length; i++)
            {
                Vector2 a = Profile[i], e = Profile[(i + 1) % Profile.Length] - a, d = a - from;
                float cross = way.x * e.y - way.y * e.x;
                if (Mathf.Abs(cross) < 1e-5f) continue;
                float t = (d.x * e.y - d.y * e.x) / cross, u = (d.x * way.y - d.y * way.x) / cross;
                if (t > 0f && u >= -0.001f && u <= 1.001f) best = Mathf.Min(best, t);
            }
            return best;
        }

        void Raise(int n)
        {
            Material plate = Skins.Of(Surface.Plate, n % 2 == 0 ? new Color(0.27f, 0.17f, 0.14f) : new Color(0.16f, 0.2f, 0.25f), 8f, 0.05f), band = Skins.Of(Surface.Plate, new Color(0.2f, 0.185f, 0.175f), 5f, 0.05f), iron = Skins.Of(Surface.Plate, new Color(0.1f, 0.1f, 0.12f), 1.8f, 0.03f), hazard = Skins.Of(Surface.Hazard, new Color(0.6f, 0.44f, 0.1f), 1.4f, 0.08f);
            Transform body = Smith.Node(transform, "Hull");
            body.localScale = new Vector3(-Side, 1f, 1f);       // she comes in bow first
            var h = new Vector2(hole.x * -Side, hole.y);

            // The side of her, laid out round the hatch: plating in rings from its lip to her outline.
            const int Around = 72, Rings = 9;
            var k = new MeshKit();
            var near = new Vector3[Around, Rings + 1];
            for (int i = 0; i < Around; i++)
            {
                float a = i * Tunnel.TwoPi / Around;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float far = Edge(h, way);
                for (int j = 0; j <= Rings; j++)
                {
                    Vector2 p = h + way * Mathf.Lerp(Hole, far, Mathf.Pow(j / (float)Rings, 1.25f));
                    near[i, j] = new Vector3(p.x, p.y, Bulge(p.y));
                }
            }
            Vector3 Far(Vector3 p) => new Vector3(p.x, p.y, Thick);
            for (int i = 0; i < Around; i++)
            {
                int m = (i + 1) % Around;
                for (int j = 0; j < Rings; j++)
                {
                    k.Quad(near[i, j], near[m, j], near[m, j + 1], near[i, j + 1], Vector3.back);
                    k.Quad(Far(near[i, j]), Far(near[m, j]), Far(near[m, j + 1]), Far(near[i, j + 1]), Vector3.forward);
                }
                Vector3 c = new Vector3(h.x, h.y, 0f), mid = (near[i, 0] + near[m, 0]) * 0.5f;
                k.Quad(near[i, 0], near[m, 0], Far(near[m, 0]), Far(near[i, 0]), c - mid);
                mid = (near[i, Rings] + near[m, Rings]) * 0.5f;
                k.Quad(near[i, Rings], near[m, Rings], Far(near[m, Rings]), Far(near[i, Rings]), mid - c);
            }
            MeshKit.Child(body, "Plating", k.Build("shoved hull"), plate, Vector3.zero, Vector3.zero);

            bool Clear(float x, float y, float by) => (new Vector2(x, y) - h).magnitude > Hole + by;
            // Frames down her side, a rubbing strake, two rows of ports, draught marks, rust, patches.
            for (float x = -21f; x <= 20f; x += 2.9f)
                for (int part = 0; part < 6; part++)
                {
                    float y = -8.2f + part * 3f;
                    if (x > 14f && y < -5f || !Clear(x, y, 1.9f)) continue;
                    MeshKit.Child(body, "Frame", MeshKit.Box(new Vector3(0.24f, 2.9f, 0.3f)), plate, new Vector3(x, y, Bulge(y) - 0.08f), new Vector3((Bulge(y + 1f) - Bulge(y - 1f)) * 28f, 0f, 0f));
                }
            Material lit = Look.Glow(new Color(1f, 0.7f, 0.35f), 0.7f), dark = Look.Lit(new Color(0.03f, 0.035f, 0.05f));
            for (int row = 0; row < 2; row++)
                for (float x = -20.05f; x <= 19f; x += 1.45f)
                {
                    float y = 4.2f + row * 2.7f;
                    if (Clear(x, y, 1f)) MeshKit.Child(body, "Port", MeshKit.Prism(8, 0.3f, 0.16f), Mathf.Abs(Mathf.Sin(x * 7f + row)) > 0.86f ? lit : dark, new Vector3(x, y, Bulge(y) - 0.2f), Vector3.zero);
                    if (row == 0 && Clear(x, 1.8f, 1.2f) && Clear(x, 2.5f, 1.2f)) MeshKit.Child(body, "Strake", MeshKit.Box(new Vector3(1.47f, 0.55f, 0.5f)), band, new Vector3(x, 1.9f, Bulge(1.9f) - 0.1f), Vector3.zero);
                }
            string name = n % 2 == 0 ? "MERROW" : "HIGH WATER";
            if (Clear(13f, -2.6f, 4.6f)) MeshKit.Child(body, "Name", Lastlight.Words(name, 0.27f), Look.Lit(new Color(0.5f, 0.48f, 0.44f), 0.1f), new Vector3(Side > 0f ? 17f : 9f, -2.6f, Bulge(-2.6f) - 0.12f), new Vector3(0f, 0f, 0f)).transform.localScale = new Vector3(-Side, 1f, 1f);
            Kitbash.Job Part(string part, float lights = 0f) => Kitbash.Of(part).Paint(Livery.Grey, new Color(0.6f, 0.56f, 0.52f), lights);
            // What stands on her deck and hangs at her stern is all outside the ring.
            Part("VoidWhale_Parts_Bridge", 0.8f).Fill(9f, 4.4f, 3.6f).Put(body, new Vector3(-13f, 12f, 0.3f), Fitter.Back);
            Part("Storage_Bridge", 0.8f).Fill(5f, 3f, 3f).Put(body, new Vector3(-13.6f, 15.2f, 0.3f), Fitter.Back);
            for (int i = 0; i < 3; i++) Part("GalacticLeopard_Parts_Cargo").Fill(6f, 2.6f, 3.4f).Put(body, new Vector3(-3f + i * 6.6f, 11.4f, 0.3f), Fitter.Back);
            Part("VoidWhale_Parts_Pipe").Fill(1.7f, 5f, 1.7f).Put(body, new Vector3(-18.4f, 12.6f, 0.4f), new Vector3(0f, 0f, 8f));
            for (int i = 0; i < 2; i++) Part("Cylinderical_Thruster").Fill(6f, 6f, 5f).Put(body, new Vector3(-25.6f, -4f + i * 7f, 0.4f), new Vector3(0f, 90f, 0f));
            // Dents where she has been pushed before.
            foreach (var d in new[] { new Vector3(-7f, -5f, 1.7f), new Vector3(8f, -6.2f, 1.4f), new Vector3(3.4f, 6f, 1.2f), new Vector3(-15f, -1f, 1.6f) })
                if (Clear(d.x, d.y, d.z + 1f)) MeshKit.Child(body, "Patch", Foundry.Hull("ship patch", new Foundry.Rib(-0.1f, 2.6f, 2.1f, 0.5f), new Foundry.Rib(0.2f, 2.8f, 2.3f, 0.5f)), band, new Vector3(d.x, d.y, Bulge(d.y) - 0.05f), new Vector3(0f, 0f, d.x * 9f));

            // The hatch: a striped coaming, lamps round it, its door swung right back against her side.
            var at = new Vector3(h.x, h.y, 0f);
            float lip = Mathf.Min(Bulge(h.y - Hole), Bulge(h.y + Hole));
            MeshKit.Child(body, "Coaming", Foundry.Lathe("ship coaming", 36, new Vector2(1.2f, Hole + 0.02f), new Vector2(-0.95f, Hole + 0.02f), new Vector2(-1.05f, Hole + 0.2f), new Vector2(-0.95f, Hole + 0.75f), new Vector2(1.2f, Hole + 0.9f)), hazard, at + Vector3.forward * lip, Vector3.zero);
            MeshKit.Child(body, "Sleeve", Foundry.Lathe("ship sleeve", 36, new Vector2(Thick, Hole + 0.01f), new Vector2(-1f, Hole + 0.01f)), iron, at, Vector3.zero);
            Kitbash.Join(body);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Tunnel.TwoPi / 16f;
                lamps.Add(MeshKit.Child(body, "Lamp", MeshKit.Ico(0.17f, 1), Look.Glow(Lastlight.Green, 2.2f), at + new Vector3(Mathf.Cos(a) * (Hole + 0.45f), Mathf.Sin(a) * (Hole + 0.45f), lip - 1.12f), Vector3.zero).GetComponent<MeshRenderer>());
            }
            Vector2 in_ = (-h).normalized;
            door = Smith.Node(body, "Door", at + new Vector3(in_.x * (Hole + 0.7f), in_.y * (Hole + 0.7f), lip - 0.9f));
            door.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(in_.y, in_.x) * Mathf.Rad2Deg);
            Transform leaf = Smith.Node(door, "Leaf");
            Part("SpaceExcalibur_Hatch").Fill(5.2f, 0.7f, 5.2f).Put(leaf, new Vector3(2.7f, 0f, -0.1f), new Vector3(-90f, 0f, 0f));
            MeshKit.Child(leaf, "Rim", Foundry.Lathe("ship door rim", 30, new Vector2(-0.18f, 2.3f), new Vector2(-0.18f, 2.62f), new Vector2(0.14f, 2.62f), new Vector2(0.14f, 2.3f)), hazard, new Vector3(2.7f, 0f, 0f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2) Part("Bridge_TurretNeck").Fill(0.6f, 0.9f, 0.6f).Put(leaf, new Vector3(0f, s * 0.9f, 0f), Vector3.zero);
        }

        void Place()
        {
            float scale = Tunnel.ConeRadius(Mathf.Max(0f, z)) / Ring;
            transform.localPosition = new Vector3(across * scale, 0f, z);
            transform.localRotation = Quaternion.Euler(0f, 0f, roll * Mathf.Rad2Deg);
            transform.localScale = Vector3.one * scale;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            if (Lining)
            {
                float k = age / LineTime;
                // Heavy: slow to start, and she runs a little past and is checked.
                across = Side * Slide * (1f - Tunnel.EaseInOut(Mathf.Clamp01(k / 0.86f))) - Side * 0.7f * Mathf.Sin(Mathf.InverseLerp(0.7f, 1f, k) * Mathf.PI);
                z = z0 + 0.5f * Mathf.Sin(k * 5f);
            }
            else
            {
                float t = age - LineTime;
                across = 0f;
                float a = z0 / (shove * shove);
                if (t < shove) { z = z0 - a * t * t; speed = 2f * a * t; }
                else z -= speed * dt;
            }
            Place();
            flare += dt * (Lining ? 5f : 11f);
            for (int i = 0; i < lamps.Count; i++) lamps[i].enabled = Mathf.Repeat(flare - i * 0.5f, 4f) < 2.6f;
            if (Lining || z > -Thick - 6f) if (Cross(game, Lining ? 40f : z, Thick) == Pass.Cleared) game.AddScore(500, game.Player.Position);
            if (z < Tunnel.CameraZ - 6f) Remove();
        }

        /// <summary>p in ring radii, as everything solid is asked.</summary>
        protected override bool Touches(Vector2 p, float hull)
        {
            Vector2 q = Lastlight.Turned(p * Ring - new Vector2(across, 0f), -roll);
            float h = hull * Ring;
            if ((q - hole).magnitude < Hole - h) return false;
            return Mathf.Abs(q.x) < 21f && Mathf.Abs(q.y) < 10.2f + h || Mathf.Abs(q.y) < 6f && Mathf.Abs(q.x) < 23.5f;
        }

        float Arrives => Lining ? LineTime - age + shove : Mathf.Max(0f, LineTime + shove - age);

        public override bool Threatens(float angle, float within)
        {
            if (z < -Thick || Arrives > within + 0.12f) return false;
            Vector2 q = Lastlight.Turned(Tunnel.Ring(angle), -roll);
            return (q - hole).magnitude > Hole - HullHalf - 0.1f;
        }

        public override float LaneAt(float angle) => z < -Thick || Arrives > 2.6f ? float.NaN : angle + Tunnel.Delta(angle, hatch);

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (z < 1f || prevZ > z || zz < z - 0.8f || !Touches(AcrossFrom(b, z), 0f)) return false;
            Effects.I.Sparks(new Vector3(b.x, b.y, z - 2f), new Color(0.8f, 0.7f, 0.6f), 2);
            return true;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    // ================================================================ 83

    /// <summary>
    /// Stage 83: a siege battleship, a long eight-faced wedge seen from the bow, with a battery of five turrets down each face. The batteries are
    /// lit and traversed in the shape of the next volley, one beat before it is fired, and the shells land where the shape was. Then she vents:
    /// the doors under her keel stand open on the reactor.
    /// </summary>
    public sealed partial class Basilisk : KitBoss
    {
        static readonly Color Fire = new Color(1f, 0.46f, 0.12f), Tint = new Color(0.6f, 0.64f, 0.62f), Dark = new Color(0.36f, 0.38f, 0.38f), Reactor = new Color(1f, 0.32f, 0.08f), Drive = new Color(0.3f, 0.9f, 0.75f);
        const int Banks = 8, Each = 5;
        const float Stem = -15f, Beat = 1.15f, Break = 1.4f;       // Break: where the fore body meets the after body

        sealed class Turret
        {
            public Transform Tubes, Muzzle; public Skeleton.Hinge Train; public MeshRenderer Lamp; public Skeleton.Spring Kick;
            public int Way, Along; public bool Lit, Dead; public Vector3 At;
        }

        readonly Turret[] guns = new Turret[Banks * Each];
        readonly Skeleton.Hinge[] doors = new Skeleton.Hinge[2], jaws = new Skeleton.Hinge[4], fins = new Skeleton.Hinge[4], plates = new Skeleton.Hinge[8];
        readonly Skeleton.Beat lance = new Skeleton.Beat(0.85f, 0.15f, 0.4f, 0.8f);
        Skeleton.Float frame;
        Skeleton.Hinge bow, stern, mast;
        Transform body, front, back, keel, muzzle;
        Timed vent;
        Material hull, dark, iron, trim, armed, blind;
        float smoke, list, breakUp;
        bool dying;

        protected override float Uptime => 0.2f;
        protected override float Grade => 0.6f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        /// <summary>Half her breadth and half her height, this far along her: broad and flat, a chisel at the bow.</summary>
        static Vector2 Beam(float z)
        {
            float u = Mathf.InverseLerp(Stem, 6.5f, z), tail = Mathf.InverseLerp(6.5f, 10f, z);
            return new Vector2(Mathf.Lerp(1.3f, 7.4f, Mathf.Pow(u, 0.92f)) - tail * 1.6f, Mathf.Lerp(0.45f, 4.1f, Mathf.Pow(u, 0.95f)) - tail * 1.2f);
        }
        /// <summary>A place on her skin; v runs from 0 to 1 across one face, and grow lifts it off.</summary>
        static Vector3 Skin(int face, float v, float z, float grow = 0f)
        {
            Vector2 b = Beam(z);
            float a0 = face * Tunnel.TwoPi / 8f, a1 = a0 + Tunnel.TwoPi / 8f;
            var p = Vector2.Lerp(new Vector2(Mathf.Cos(a0) * b.x, Mathf.Sin(a0) * b.y), new Vector2(Mathf.Cos(a1) * b.x, Mathf.Sin(a1) * b.y), v);
            return new Vector3(p.x, p.y, z) + (Vector3)(p.normalized * grow);
        }
        static Vector3 Out(int face, float z)
        {
            Vector3 along = Skin(face, 0.5f, z + 0.3f) - Skin(face, 0.5f, z - 0.3f), across = Skin(face, 1f, z) - Skin(face, 0f, z), n = Vector3.Cross(along, across).normalized;
            return Vector3.Dot(n, Skin(face, 0.5f, z) - new Vector3(0f, 0f, z)) < 0f ? -n : n;
        }

        protected override void Build()
        {
            Body.Radius = R * 0.9f;
            hull = Skins.Of(Surface.Plate, new Color(0.2f, 0.225f, 0.22f), 4.6f, 0.04f);
            trim = Skins.Of(Surface.Plate, new Color(0.31f, 0.32f, 0.3f), 3f, 0.04f);
            dark = Skins.Of(Surface.Plate, new Color(0.1f, 0.115f, 0.12f), 3.4f, 0.03f);
            iron = Skins.Of(Surface.Plate, new Color(0.065f, 0.07f, 0.075f), 1.8f, 0.03f);
            armed = Look.Glow(Fire, 2.4f); blind = Look.Lit(new Color(0.03f, 0.035f, 0.035f));

            body = NewNode("Battleship");
            body.localPosition = new Vector3(1.2f, 0.4f, 5.4f);
            // Three quarters on, so that her length and one flank are seen.
            body.localRotation = Quaternion.Euler(-13f, 24f, 0f);
            front = Smith.Node(body, "Fore body", new Vector3(0f, 0f, Break));
            back = Smith.Node(body, "After body", new Vector3(0f, 0f, Break));
            BuildHull(front, Stem, Break, 5);
            BuildHull(back, Break, 10f, 3);
            BuildBow();
            BuildStern();
            for (int f = 0; f < Banks; f++) for (int k = 0; k < Each; k++) BuildTurret(f, k);
            BuildKeel();
            frame = Bones.Hang(body, 0.45f, 0.42f);
            frame.Breath = 0.2f; frame.Roll = 1f;
            bow = Bones.Bend(front, new Vector3(1f, 0.25f, 0f), -40f, 40f, 0.7f, 0.4f);
            stern = Bones.Bend(back, new Vector3(1f, 0.25f, 0f), -40f, 40f, 0.7f, 0.4f);
            Guard(vent = new Timed(2.7f), Core);
            BuildNeck();
        }

        Kitbash.Job Bit(string name, Color? tint = null, float lights = 0f) => Kitbash.Of(name).Paint(Livery.Grey, tint ?? Tint, lights);

        /// <summary>One length of her: a dark inner hull, and on each face armour in strakes, stepped like slates, with a trench between faces.</summary>
        void BuildHull(Transform on, float from, float to, int strakes)
        {
            Transform t = Smith.Node(on, "Armour", new Vector3(0f, 0f, -Break));
            string id = from < 0f ? "f" : "a";
            for (int f = 0; f < 8; f++)
            {
                int face = f;
                MeshKit.Child(t, "Inner", Foundry.Sheet("basilisk inner" + id + f, 8, 1, (u, v) => Skin(face, v, Mathf.Lerp(from, to, u), -0.32f), (u, v) => 0.1f), iron, Vector3.zero, Vector3.zero);
                for (int k = 0; k < strakes; k++)
                {
                    float a = Mathf.Lerp(from, to, k / (float)strakes), b = Mathf.Lerp(from, to, (k + 1f) / strakes);
                    // Each strake starts proud of the one before it, and is cut back at its corners.
                    MeshKit.Child(t, "Strake", Foundry.Sheet($"basilisk strake{id}{f}{k}", 4, 4, (u, v) =>
                    {
                        float w = Mathf.Lerp(0.07f, 0.93f, v), cut = Mathf.Max(0f, Mathf.Abs(v - 0.5f) - 0.3f) * 1.5f;
                        return Skin(face, w, Mathf.Lerp(a + 0.1f + cut, b + 0.25f, u), 0.3f - 0.26f * u);
                    }, (u, v) => 0.2f), (f + k) % 3 == 0 ? trim : hull, Vector3.zero, Vector3.zero);
                    // Bays, hatches and conduits off the line of the guns.
                    if (k == 0 && id == "f") continue;
                    foreach (float v in new[] { 0.2f, 0.8f })
                    {
                        float z = Mathf.Lerp(a, b, 0.55f);
                        Quaternion lie = Quaternion.LookRotation((Skin(f, v, z - 0.4f) - Skin(f, v, z + 0.4f)).normalized, Out(f, z));
                        string part = new[] { "HyperFalcon_Vents", "SpaceExcalibur_Something", "VoidWhale_Main_Ridge", "SpaceSphinx_ShieldCell" }[(f * 3 + k + (v > 0.5f ? 1 : 0)) % 4];
                        Bit(part, Dark).Fill(0.8f, 0.4f, 1.7f).Put(t, Skin(f, v, z, 0.28f), lie.eulerAngles);
                    }
                }
                // Conduits down the trench at the corner.
                var pipe = new Vector3[6];
                for (int k = 0; k < 6; k++) pipe[k] = Skin(f, 0f, Mathf.Lerp(from, to, k / 5f), -0.02f);
                MeshKit.Child(t, "Conduit", Foundry.Rod("basilisk conduit" + id + f, 6, 0.13f, 0.17f, pipe), dark, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 3; k++) { float z = Mathf.Lerp(from, to, (k + 0.5f) / 3f); MeshKit.Child(t, "Clamp", MeshKit.Ico(0.26f, 1), trim, Skin(f, 0f, z), Vector3.zero); }
            }
            Kitbash.Join(t);
        }

        /// <summary>The prow: four armoured jaws that shut to a chisel round the mouth of a spinal gun.</summary>
        void BuildBow()
        {
            Transform t = Smith.Node(front, "Prow", new Vector3(0f, 0f, Stem - Break));
            MeshKit.Child(t, "Mouth", Foundry.Lathe("basilisk mouth", 16, new Vector2(1.4f, 0f), new Vector2(0.4f, 0.32f), new Vector2(-0.9f, 0.4f), new Vector2(-1f, 0.56f), new Vector2(0.2f, 0.66f), new Vector2(1.6f, 0.9f)), iron, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Coils", Foundry.Lathe("basilisk coils", 16, new Vector2(-0.5f, 0.6f), new Vector2(-0.4f, 0.74f), new Vector2(-0.2f, 0.74f), new Vector2(-0.1f, 0.6f)), Look.Glow(Fire, 0.9f), Vector3.zero, Vector3.zero);
            muzzle = Smith.Node(t, "Muzzle", new Vector3(0f, 0f, -1.4f));
            for (int k = 0; k < 4; k++)
            {
                bool flat = k < 2;      // top and bottom are broad, the sides narrow
                float s = k % 2 == 0 ? 1f : -1f;
                Transform h = Smith.Node(t, "Jaw", flat ? new Vector3(0f, s * 0.62f, 0.5f) : new Vector3(s * 1.5f, 0f, 0.5f));
                h.localRotation = flat ? (s > 0f ? Quaternion.identity : Quaternion.Euler(0f, 0f, 180f)) : Quaternion.Euler(0f, 0f, s * -90f);
                float w = flat ? 3.2f : 1.4f;
                MeshKit.Child(h, "Plate", Foundry.Hull("basilisk jaw" + flat, new Foundry.Rib(-3.2f, w * 0.5f, 0.14f, 0.05f, -0.46f), new Foundry.Rib(-1.9f, w * 0.8f, 0.36f, 0.12f, -0.22f), new Foundry.Rib(0f, w, 0.5f, 0.16f), new Foundry.Rib(0.7f, w * 0.9f, 0.4f, 0.14f)), hull, Vector3.zero, Vector3.zero);
                MeshKit.Child(h, "Ridge", Foundry.Hull("basilisk jaw ridge" + flat, new Foundry.Rib(-2.8f, 0.16f, 0.14f, 0.04f, -0.3f), new Foundry.Rib(-1.4f, w * 0.26f, 0.34f, 0.08f, 0.02f), new Foundry.Rib(0.4f, w * 0.34f, 0.4f, 0.1f, 0.3f)), trim, Vector3.zero, Vector3.zero);
                jaws[k] = Bones.Bend(h, Vector3.left, -4f, 60f, 1.8f, 0.4f);
            }
        }

        /// <summary>Aft: the citadel with one armoured slit, masts, four canted fins on hinges, and the drives.</summary>
        void BuildStern()
        {
            Transform t = Smith.Node(back, "Citadel", new Vector3(0f, 0f, -Break));
            Foundry.Rib B(float z, float w, float h, float c, float y = 0f) => new Foundry.Rib(z, w, h, c, y);
            MeshKit.Child(t, "Base", Foundry.Hull("citadel base", B(2.4f, 1.4f, 0.8f, 0.2f, 4.4f), B(4f, 3.4f, 1.8f, 0.5f, 4.9f), B(9f, 3.6f, 2.2f, 0.5f, 4.8f)), hull, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Upper", Foundry.Hull("citadel upper", B(4f, 1.5f, 0.6f, 0.2f, 6f), B(5f, 2.6f, 1.3f, 0.4f, 6.3f), B(8.4f, 2.4f, 1.4f, 0.4f, 6.3f)), trim, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Slit", MeshKit.Box(new Vector3(1.7f, 0.12f, 0.2f)), Look.Glow(Fire, 0.9f), new Vector3(0f, 6.42f, 4.42f), new Vector3(-20f, 0f, 0f));
            MeshKit.Child(t, "Brow", Foundry.Hull("citadel brow", B(3.9f, 1.7f, 0.12f, 0.04f, 6.6f), B(5f, 2.7f, 0.3f, 0.1f, 6.85f)), dark, Vector3.zero, Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit("CraizanStar_Detector", Dark).Fill(0.6f, 0.5f, 2.6f).Put(t, new Vector3(s * 1.7f, 6.1f, 5.8f), Fitter.Back);
                Bit("Cylinderical_Thruster", Dark).Fill(3f, 3f, 3f).Put(t, new Vector3(s * 3f, 0f, 10.6f), Fitter.Back);
                Lastlight.Glow(back, new Vector3(s * 5.4f, 0f, 11f), Drive, 12f, 0.35f);
            }
            Kitbash.Join(t);
            Transform m = Smith.Node(back, "Mast", new Vector3(0f, 7f, 5.4f));
            MeshKit.Child(m, "Lattice", Lastlight.Lattice(2.6f, 0.6f, 0.09f, 4), iron, Vector3.zero, new Vector3(0f, 0f, 90f));
            Bit("ForceBadger_Sensor", Dark).Fit(1.3f).Put(m, new Vector3(0f, 2.7f, 0f), Fitter.Back);
            mast = Bones.Bend(m, new Vector3(1f, 0f, 0.4f), -60f, 60f, 1.8f, 0.16f);
            for (int k = 0; k < 4; k++)
            {
                float a = new[] { 0.36f, Mathf.PI - 0.36f, Mathf.PI + 0.36f, -0.36f }[k];
                Transform f = Smith.Node(back, "Fin", new Vector3(Mathf.Cos(a) * 7.4f, Mathf.Sin(a) * 5f, 5.6f));
                f.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                MeshKit.Child(f, "Blade", Foundry.Hull("basilisk fin", B(0f, 0.7f, 4.4f, 0.2f, 0.2f), B(1.6f, 0.5f, 3.6f, 0.15f, 0.8f), B(3.6f, 0.2f, 1.6f, 0.06f, 2.2f)), hull, new Vector3(0f, 0f, 0f), new Vector3(-90f, 180f, 0f));
                Bit("SpaceExcalibur_Armor_02", Dark).Fill(0.3f, 1f, 2.4f).Put(f, new Vector3(0.4f, 1f, 0.2f), Fitter.Back);
                fins[k] = Bones.Bend(f, Vector3.forward, -28f, 28f, 0.9f, 0.3f);
            }
        }

        /// <summary>A twin turret of a battery, trained along her side at rest; its lamp is a bar across the back of the house.</summary>
        void BuildTurret(int f, int k)
        {
            float z = -9.4f + k * 3.7f;
            bool fore = z < Break;
            var g = guns[f * Each + k] = new Turret { Way = f, Along = k };
            float size = 0.62f + 0.09f * k;
            Transform seat = Smith.Node(fore ? front : back, "Turret", Skin(f, 0.5f, z, 0.22f) - new Vector3(0f, 0f, Break));
            seat.localRotation = Quaternion.LookRotation((Skin(f, 0.5f, z - 0.4f) - Skin(f, 0.5f, z + 0.4f)).normalized, Out(f, z));
            seat.localScale = Vector3.one * size;
            MeshKit.Child(seat, "Ring", Foundry.Lathe("battery ring", 14, new Vector2(-0.2f, 0.86f), new Vector2(0.16f, 0.86f), new Vector2(0.24f, 0.72f), new Vector2(0.24f, 0f)), iron, Vector3.zero, new Vector3(-90f, 0f, 0f));
            Transform house = Smith.Node(seat, "House", new Vector3(0f, 0.22f, 0f)), shell = Smith.Node(house, "Shell");
            MeshKit.Child(shell, "Armour", Foundry.Hull("battery house", new Foundry.Rib(-1f, 1f, 0.5f, 0.14f, 0.34f), new Foundry.Rib(-0.5f, 1.45f, 0.8f, 0.2f, 0.4f), new Foundry.Rib(0.3f, 1.4f, 0.75f, 0.2f, 0.38f), new Foundry.Rib(0.9f, 1f, 0.36f, 0.1f, 0.24f)), trim, Vector3.zero, Vector3.zero);
            for (int s = -1; s <= 1; s += 2) MeshKit.Child(shell, "Cheek", Foundry.Hull("battery cheek", new Foundry.Rib(-0.6f, 0.12f, 0.44f, 0.05f, 0.36f), new Foundry.Rib(0.5f, 0.16f, 0.5f, 0.05f, 0.34f)), dark, new Vector3(s * 0.76f, 0f, 0f), Vector3.zero);
            Kitbash.Join(shell);
            g.Lamp = MeshKit.Child(house, "Lamp", Foundry.Hull("battery lamp", new Foundry.Rib(-0.44f, 1.02f, 0.1f, 0.03f, 0.82f), new Foundry.Rib(0.3f, 0.92f, 0.1f, 0.03f, 0.79f)), blind, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            g.Tubes = Smith.Node(house, "Barrels", new Vector3(0f, 0.4f, 0.6f));
            for (int s = -1; s <= 1; s += 2) MeshKit.Child(g.Tubes, "Tube", Foundry.Lathe("battery barrel", 9, new Vector2(-0.2f, 0f), new Vector2(-0.2f, 0.17f), new Vector2(0.6f, 0.15f), new Vector2(0.64f, 0.1f), new Vector2(1.7f, 0.09f), new Vector2(1.74f, 0.16f), new Vector2(2.1f, 0.16f), new Vector2(2.1f, 0.07f), new Vector2(1.7f, 0f)), iron, new Vector3(s * 0.3f, 0f, 0f), Vector3.zero);
            Kitbash.Join(g.Tubes);
            g.Muzzle = Smith.Node(g.Tubes, "Muzzle", new Vector3(0f, 0f, 2.2f));
            g.Train = Bones.Bend(house, new Vector3(-1f, 0f, 0f), -6f, 62f, 2.6f, 0.42f);
            if (k != 2) return;
            // One loose plate to a face, that lifts as she draws breath and drops with the volley.
            Transform p = Smith.Node(fore ? front : back, "Breathing plate", Skin(f, 0.5f, z + 1.35f, 0.4f) - new Vector3(0f, 0f, Break));
            p.localRotation = Quaternion.LookRotation((Skin(f, 0.5f, z - 0.4f) - Skin(f, 0.5f, z + 0.4f)).normalized, Out(f, z));
            MeshKit.Child(p, "Plate", Foundry.Hull("breathing plate", new Foundry.Rib(-0.5f, 2.4f, 0.14f, 0.05f), new Foundry.Rib(0.5f, 2f, 0.14f, 0.05f)), dark, Vector3.zero, Vector3.zero);
            plates[f] = Bones.Bend(p, Vector3.right, -4f, 40f, 1.6f, 0.3f);
        }

        /// <summary>The keel pod, and in its nose the reactor vent behind two thick doors.</summary>
        void BuildKeel()
        {
            keel = Smith.Node(front, "Keel", new Vector3(0f, -3.2f, -8.2f));
            Transform t = Smith.Node(keel, "Pod");
            MeshKit.Child(t, "Strut", Foundry.Hull("keel strut", new Foundry.Rib(0.3f, 0.7f, 1.6f, 0.2f, 1.7f), new Foundry.Rib(1.6f, 1.6f, 2.2f, 0.4f, 1.3f), new Foundry.Rib(5f, 1.8f, 2.4f, 0.4f, 0.9f)), hull, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Shell", Foundry.Lathe("keel shell", 8, new Vector2(1.6f, 0.95f), new Vector2(-0.2f, 1.06f), new Vector2(-0.34f, 1.26f), new Vector2(-0.1f, 1.62f), new Vector2(1.4f, 1.8f), new Vector2(4.4f, 1.4f), new Vector2(5.8f, 0.5f), new Vector2(5.8f, 0f)), hull, Vector3.zero, new Vector3(0f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit("StriderOx_Engine", Dark).Fill(1f, 1.3f, 3.6f).Mirror(s < 0).Put(t, new Vector3(s * 1.7f, 0f, 2.2f), Fitter.Back);
                Bit("SpaceSphinx_PipeSec", Dark).Fit(1.4f).Put(t, new Vector3(s * 0.9f, 1.4f, 1f), new Vector3(0f, 0f, s * -30f));
            }
            Kitbash.Join(t);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Transform leaf = Smith.Node(keel, "Vent door", new Vector3(s * 1.4f, 0f, -0.5f));
                MeshKit.Child(leaf, "Leaf", MeshKit.Keep("vent leaf" + i, () =>
                {
                    var k = new MeshKit();
                    Vector2[] line = { new Vector2(0f, -0.62f), new Vector2(0.78f, -1.36f), new Vector2(1.39f, -1.36f), new Vector2(1.39f, 1.36f), new Vector2(0.78f, 1.36f), new Vector2(0f, 0.62f) };
                    for (int n = 0; n < 6; n++)
                    {
                        Vector3 a = new Vector3(-s * line[n].x, line[n].y, 0.1f), b = new Vector3(-s * line[(n + 1) % 6].x, line[(n + 1) % 6].y, 0.1f), c = new Vector3(-s * 0.95f, 0f, -0.22f), d = Vector3.forward * 0.3f;
                        k.Tri(c, a, b, Vector3.back); k.Tri(c + d * 1.6f, a + d, b + d, Vector3.forward); k.Quad(a, b, b + d, a + d, (a + b) * 0.5f - c);
                    }
                    return k.Build("vent leaf");
                }), trim, Vector3.zero, Vector3.zero);
                for (int n = -1; n <= 1; n++) MeshKit.Child(leaf, "Rib", MeshKit.Box(new Vector3(1.05f, 0.14f, 0.16f)), iron, new Vector3(-s * 0.66f, n * 0.6f, -0.1f), new Vector3(0f, s * -18f, 0f));
                Kitbash.Join(leaf);
                doors[i] = Bones.Bend(leaf, new Vector3(0f, s, 0f), -3f, 116f, 1.3f, 0.38f);
                Fitter.Ram(Bones, keel, new Vector3(s * 2.1f, 0.7f, 0.4f), leaf, new Vector3(-s * 0.6f, 0.4f, -0.1f), 0.08f, iron, trim);
            }
            Heart("Reactor vent", 100, Reactor, 0.7f, -3f);
            Ride(Core, Smith.Node(keel, "Reactor", new Vector3(0f, 0f, 0.1f)));
            Lamp(Core.T, Foundry.Lathe("reactor face", 18, new Vector2(-0.2f, 0f), new Vector2(-0.1f, 0.5f), new Vector2(0.2f, 0.86f), new Vector2(0.4f, 0.92f), new Vector2(0.4f, 0f)), Vector3.zero);
            // Vanes over it, turbine-fashion.
            for (int n = 0; n < 6; n++) MeshKit.Child(keel, "Vane", Foundry.Hull("vent vane", new Foundry.Rib(0.16f, 0.06f, 0.1f, 0.02f), new Foundry.Rib(1f, 0.1f, 0.34f, 0.03f)), iron, new Vector3(0f, 0f, -0.28f), Quaternion.LookRotation(Quaternion.Euler(0f, 0f, n * 60f) * Vector3.up, Vector3.back).eulerAngles);
            MeshKit.Child(keel, "Hub", Foundry.Lathe("vent hub", 10, new Vector2(-0.3f, 0f), new Vector2(-0.2f, 0.22f), new Vector2(0.2f, 0.24f)), iron, new Vector3(0f, 0f, -0.24f), Vector3.zero);
        }

        // ---------------------------------------------------------------- the fight

        static int Octant(float a) => Mathf.FloorToInt(Mathf.Repeat(a, Tunnel.TwoPi) / (Tunnel.TwoPi / 8f)) & 7;
        static int Turned(int s, int by) => (s << by | s >> 8 - by) & 255;

        /// <summary>The shapes she fires in, a bit for each eighth of the ring: a half, all but a quarter, a bow tie, all but two slits, all but one.</summary>
        static readonly int[] Shapes = { 0b00001111, 0b00111111, 0b00110011, 0b01110111, 0b01111111 };

        protected override IEnumerator Round()
        {
            int volleys = Halved ? 6 : 4;
            float beat = Halved ? 1.02f : Beat;
            int before = 0;
            for (int n = 0; n < volleys; n++)
            {
                // It takes in where you are, as a rule, and is never the same twice running.
                int s, tries = 0;
                do s = Turned(Shapes[Random.Range(0, Halved ? 5 : 4)], Random.Range(0, 8));
                while (tries++ < 30 && (s == before || (s >> Octant(G.Player.Angle) & 1) == 0 && tries < 14));
                before = s;
                Light(s);
                G.AddHazard(PortVolley.Create(G.HazardRoot, s, beat, Muzzles(s), Fire));
                yield return Wait(beat);
                Shoot();
                yield return Wait(0.1f);
            }
            yield return Wait(0.3f);
            vent.Show(2.7f);
            AudioHub.I.Play(Sfx.Back, 0.8f, 0.35f);
            yield return Wait(2.8f);
            yield return Spinal();
            if (Halved) { yield return Wait(1f); yield return Spinal(); }
            yield return Wait(0.9f);
        }

        List<Vector3> Muzzles(int s)
        {
            var at = new List<Vector3>();
            foreach (Turret g in guns) if ((s >> g.Way & 1) != 0) at.Add(g.Muzzle.position);
            return at;
        }

        void Light(int s)
        {
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.5f);
            foreach (Turret g in guns)
            {
                g.Lit = (s >> g.Way & 1) != 0;
                g.Lamp.sharedMaterial = g.Lit ? armed : blind;
            }
        }

        void Shoot()
        {
            AudioHub.I.Play(Sfx.BigBoom, 0.55f, 0.8f);
            Juice.I.Shake(0.3f);
            foreach (Turret g in guns)
            {
                if (!g.Lit) continue;
                g.Lit = false;
                g.Kick.Speed -= 14f;
                g.Lamp.sharedMaterial = blind;
                if (g.Along % 2 == 0) Effects.I.Muzzle(g.Muzzle.position, Fire, 1.1f);
            }
            for (int f = 0; f < 8; f++) plates[f].Kick(-150f);
            frame.Kick(new Vector3(0f, 0f, 1.8f), new Vector3(Random.Range(-6f, 6f), Random.Range(-6f, 6f), Random.Range(-4f, 4f)));
        }

        /// <summary>The prow opens and the spinal gun throws a shock down the tunnel, with two gaps in it.</summary>
        IEnumerator Spinal()
        {
            lance.Go();
            AudioHub.I.Play(Sfx.Warning, 0.4f, 0.7f);
            while (!lance.Landed) yield return null;
            Effects.I.Burst(muzzle.position, Fire, 2f, 14, false);
            Effects.I.Muzzle(muzzle.position, Fire, 2.4f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.5f);
            Juice.I.Shake(0.4f);
            float gap = G.Player.Angle + Random.Range(-0.9f, 0.9f);
            Wave(new Color(1f, 0.55f, 0.2f), 0.8f, 0.4f, 0.5f, gap, gap + Mathf.PI);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            if (Form == 2) { PoseRisen(dt); return; }
            CoreOpen = vent.Open(Core) && State == St.Fight;
            float t = FightTime;
            lance.Tick(dt);
            for (int i = 0; i < 2; i++) doors[i].Aim = CoreOpen ? 110f : dying ? 35f : 0f;
            foreach (Turret g in guns)
            {
                g.Kick.Tick(0f, 3.6f, 0.5f, dt);
                g.Tubes.localPosition = new Vector3(0f, 0.4f, 0.6f + Mathf.Clamp(g.Kick.At, -0.55f, 0.3f));
                if (g.Dead) continue;
                // At rest they breathe in a wave from bow to stern; lit, they swing off her side one after another.
                g.Train.Aim = g.Lit ? 34f + g.Along * 3f : 3f + 4f * Mathf.Sin(t * 1.5f - g.Along * 0.6f + g.Way);
            }
            for (int f = 0; f < 8; f++) plates[f].Aim = dying ? 0f : CoreOpen ? 26f : 5f + 4f * Mathf.Sin(t * 1.2f - f * 0.4f);
            for (int k = 0; k < 4; k++) { jaws[k].Aim = lance.Mix(1.5f + 1.5f * Mathf.Sin(t * 1.3f + k), 46f, 30f); fins[k].Aim = dying ? 0f : 9f * Mathf.Sin(t * 0.7f + k * 0.9f) + (k % 2 == 0 ? 6f : -6f) * lance.Draw; }
            if (!dying)
            {
                float roll = Mathf.Sin(t * 0.55f);
                frame.Shift = new Vector3(roll * 0.6f, 0.3f * Mathf.Sin(t * 0.9f), 0f) + lance.Mix(Vector3.zero, new Vector3(0f, 0.2f, 1.6f), new Vector3(0f, 0f, 0.8f)) + (CoreOpen ? new Vector3(0f, 1.1f, 0f) : Vector3.zero);
                frame.Lean = new Vector3(CoreOpen ? 9f : -3f, roll * 6f, roll * -2.5f + list);     // she lifts her bow to vent
                bow.Aim = Mathf.Sin(t * 0.8f) * 0.9f; stern.Aim = Mathf.Sin(t * 0.8f - 0.9f) * 0.9f;
            }
            else
            {
                frame.Shift = new Vector3(0f, -1.4f * breakUp, 0f);
                frame.Lean = new Vector3(0f, 24f * breakUp, list - 14f * breakUp);
                bow.Aim = -27f * breakUp; stern.Aim = 22f * breakUp;
            }
            if ((smoke -= dt) <= 0f && State != St.Done)
            {
                smoke = CoreOpen ? 0.07f : 0.3f;
                Effects.I.Burst(keel.TransformPoint(new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.8f, 0.8f), -0.8f)), CoreOpen ? Fire : new Color(0.16f, 0.2f, 0.2f), CoreOpen ? 0.8f : 0.4f, 2, false);
                if (Halved) Vfx.I.Burn(back.TransformPoint(Skin(3, 0.5f, 5f, 0.3f) - new Vector3(0f, 0f, Break)), 1.4f, 0.4f);
            }
        }

        // ---------------------------------------------------------------- hurt, and the end

        /// <summary>Her mast goes over, an after fin hangs, plates are torn off the upper face, and she carries a list.</summary>
        protected override void OnHalved()
        {
            Vector3 at = back.TransformPoint(Skin(3, 0.5f, 5f, 0.3f) - new Vector3(0f, 0f, Break));
            Vfx.I.Fireball(at, 2f, Fire);
            Effects.I.Debris(at, Tint * 0.5f, 14, 1.8f);
            mast.Limp = true; mast.Droop = -52f;
            fins[1].Limp = true; fins[1].Droop = 26f;
            Bones.Shed(plates[3].T, new Vector3(-5f, 6f, -7f));
            list = -8f;
            Bones.Jolt(1.8f);
        }

        /// <summary>Her batteries go dark from stern to bow, and then she breaks in two.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            Bones.Jolt(1.4f);
            if (Form == 2) { yield return DieRisen(); yield break; }
            foreach (Turret g in guns) { g.Lit = false; g.Lamp.sharedMaterial = armed; }
            StartCoroutine(Glide(1f, BodyAngle, 0f, Z));
            yield return Wait(0.45f);
            for (int k = Each - 1; k >= 0; k--)
            {
                foreach (Turret g in guns)
                {
                    if (g.Along != k) continue;
                    g.Dead = true; g.Lamp.sharedMaterial = blind; g.Train.Limp = true;
                    Effects.I.Sparks(g.Muzzle.position, Fire, 2);
                }
                AudioHub.I.Play(Sfx.Hit, 0.7f, 0.3f + k * 0.05f);
                Bones.Jolt(0.4f);
                yield return Wait(0.26f);
            }
            yield return Wait(0.3f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.4f);
            Juice.I.Shake(0.8f);
            Transform wound = Smith.Node(body, "Break", new Vector3(0f, 0f, Break));
            MeshKit.Child(wound, "Fire", Foundry.Lathe("basilisk wound", 14, new Vector2(-1f, 0f), new Vector2(-0.4f, 2.4f), new Vector2(0f, 3.1f), new Vector2(0.4f, 2.4f), new Vector2(1f, 0f)), Look.Glow(Fire, 1.9f), Vector3.zero, Vector3.zero);
            for (int k = 0; k < 8; k++) { Vector3 at = body.TransformPoint(Skin(k, 0.5f, Break, 0.2f)); Vfx.I.Fireball(at, 1.4f, Fire); Effects.I.Debris(at, Tint * 0.4f, 5, 1.6f); }
            for (int k = 0; k < 8; k += 3) Bones.Shed(plates[k].T, Out(k, Break) * 9f + Vector3.up * 2f);
            float burn = 0f;
            for (float t = 0f; t < 2.3f; t += Time.deltaTime)
            {
                breakUp = Tunnel.EaseOut(Mathf.Clamp01(t / 2.3f));
                if ((burn -= Time.deltaTime) <= 0f)
                {
                    burn = 0.08f;
                    Vfx.I.Burn(body.TransformPoint(new Vector3(Random.Range(-4f, 4f), Random.Range(-2.5f, 2.5f), Break + Random.Range(-2f, 1f))), Random.Range(1.2f, 2.4f), Random.Range(0.2f, 0.6f));
                }
                yield return null;
            }
            Blast(6f);
        }
    }

    // ================================================================ 84

    /// <summary>
    /// Stage 84: a black raider, swept wings of four jointed segments each, edged with blades that fan and fold; a sensor head on a short neck
    /// and a siege lance slung under the keel. It leans in to range you with the head unshuttered, then strikes: one wing, the other, and the
    /// lance, which takes every slice of the ring but the one its targeting lamp is on.
    /// </summary>
    public sealed class Scavenger : KitBoss
    {
        static readonly Color Edge = new Color(1f, 0.2f, 0.1f), Eye = new Color(1f, 0.26f, 0.12f), Light = new Color(1f, 0.78f, 0.36f), Tint = new Color(0.34f, 0.33f, 0.38f), Bare = new Color(0.6f, 0.56f, 0.56f);
        const int Segs = 4, Blades = 3;
        static readonly float[] Bone = { 2.6f, 2.8f, 2.5f, 3.4f };
        const float Ranging = 2.7f, Wind = 0.95f, LanceWind = 1.25f;

        readonly Skeleton.Chain[] wings = new Skeleton.Chain[2];
        readonly Skeleton.Hinge[,] fans = new Skeleton.Hinge[2, Segs * Blades];
        readonly Skeleton.Hinge[] hood = new Skeleton.Hinge[2], fins = new Skeleton.Hinge[4], claws = new Skeleton.Hinge[3];
        readonly Skeleton.Beat[] slash = { new Skeleton.Beat(Wind - 0.14f, 0.16f, 0.15f, 0.7f), new Skeleton.Beat(Wind - 0.14f, 0.16f, 0.15f, 0.7f) };
        readonly Skeleton.Beat thrust = new Skeleton.Beat(LanceWind - 0.12f, 0.14f, 0.3f, 0.8f);
        readonly Transform[] stages = new Transform[3], guns = new Transform[2];
        Skeleton.Float frame;
        Skeleton.Chain neck;
        Skeleton.Turret lance, lamp;
        Transform ship, head, tip;
        SliceLamp beam;
        Timed look;
        Material black, plate, iron, hot;
        float smoke, list, fall, down;
        int slice;
        bool marking, dying;

        protected override float Uptime => 0.35f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = R * 0.72f;
            black = Skins.Of(Surface.Plate, new Color(0.075f, 0.07f, 0.085f), 3.4f, 0.03f);
            plate = Skins.Of(Surface.Plate, new Color(0.17f, 0.155f, 0.18f), 3f, 0.04f);
            iron = Skins.Of(Surface.Plate, new Color(0.24f, 0.22f, 0.23f), 1.8f, 0.04f);
            hot = Look.Glow(Edge, 1.3f);

            ship = NewNode("Raider");
            ship.localPosition = new Vector3(0f, 0.7f, 1.6f);
            ship.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            ship.localScale = Vector3.one * 1.22f;
            BuildFuselage();
            BuildNeck();
            BuildLance();
            frame = Bones.Hang(ship, 0.7f, 0.4f);
            frame.Breath = 0.3f; frame.Roll = 2.2f;
            for (int i = 0; i < 2; i++) BuildWing(i, i == 0 ? -1f : 1f);
            beam = SliceLamp.Create(transform, Light);
            Guard(look = new Timed(Ranging), Core);
        }

        Kitbash.Job Bit(string name, Color? tint = null, float lights = 0f) => Kitbash.Of(name).Paint(Livery.Grey, tint ?? Tint, lights);
        static Foundry.Rib B(float z, float w, float h, float c, float y = 0f) => new Foundry.Rib(z, w, h, c, y);

        /// <summary>A long spined hull: three lengths of armour, intakes, a dorsal ridge, two engines, four canted fins.</summary>
        void BuildFuselage()
        {
            Transform t = Smith.Node(ship, "Fuselage");
            MeshKit.Child(t, "Fore", Foundry.Hull("raider fore", B(-5.4f, 0.7f, 0.7f, 0.2f, 0f), B(-3.8f, 1.7f, 1.4f, 0.4f, 0.05f), B(-0.6f, 2.7f, 2f, 0.6f, 0.1f)), black, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Waist", Foundry.Hull("raider waist", B(-0.5f, 2.3f, 1.7f, 0.5f, 0.1f), B(1.4f, 2.5f, 1.8f, 0.5f, 0.1f)), iron, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Aft", Foundry.Hull("raider aft", B(1.2f, 3.4f, 2.2f, 0.7f, 0.1f), B(5f, 3f, 1.9f, 0.6f, 0.2f), B(7.4f, 1.8f, 1.2f, 0.4f, 0.2f)), black, Vector3.zero, Vector3.zero);
            for (int k = 0; k < 7; k++)
                MeshKit.Child(t, "Spine", Foundry.Hull("raider spine", B(-0.6f, 0.12f, 0.2f, 0.04f, -0.1f), B(0f, 0.5f, 0.6f, 0.12f), B(0.7f, 0.34f, 0.4f, 0.08f)), k % 2 == 0 ? plate : iron, new Vector3(0f, 0.86f + 0.09f * Mathf.Min(k, 4), -3.6f + k * 1.3f), new Vector3(-9f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit("SpaceExcalibur_Armor_01").Fill(0.4f, 1.3f, 4f).Mirror(s < 0).Put(t, new Vector3(s * 1.3f, 0.5f, -2.4f), new Vector3(0f, 180f + s * 14f, s * 28f));
                Bit("StriderOx_Engine", Bare).Fill(1.3f, 1.6f, 3.6f).Mirror(s < 0).Put(t, new Vector3(s * 1.7f, -0.35f, 0.6f), Fitter.Back);
                Bit("CraizanStar_Armor2").Fill(1.8f, 0.6f, 3.6f).Mirror(s < 0).Put(t, new Vector3(s * 1.5f, 1.15f, 2.8f), new Vector3(0f, 180f, s * -24f));
                Bit("Cylinderical_Thruster", Bare).Fill(1.9f, 1.9f, 2.6f).Put(t, new Vector3(s * 1.2f, 0.1f, 7f), Fitter.Back);
                Bit("HyperFalcon_Vents", Bare).Fill(1f, 0.4f, 1.6f).Put(t, new Vector3(s * 0.8f, 1.25f, 4.6f), Fitter.Back);
                Bit("SpaceSphinx_PipeSec", Bare).Fit(1f).Put(t, new Vector3(s * 0.8f, -0.8f, -2f), new Vector3(0f, s * 90f, 180f));
                MeshKit.Child(t, "Gun shroud", Foundry.Hull("raider gun shroud", B(-1.6f, 0.34f, 0.34f, 0.1f), B(-0.4f, 0.6f, 0.56f, 0.15f), B(1.4f, 0.5f, 0.46f, 0.15f)), plate, new Vector3(s * 1.75f, -0.35f, -2f), Vector3.zero);
                MeshKit.Child(t, "Gun", Foundry.Lathe("raider gun", 9, new Vector2(-1.7f, 0f), new Vector2(-1.7f, 0.09f), new Vector2(-1.6f, 0.14f), new Vector2(-1.3f, 0.14f), new Vector2(-1.25f, 0.08f), new Vector2(0f, 0.09f)), iron, new Vector3(s * 1.75f, -0.35f, -3.4f), Vector3.zero);
                guns[s < 0 ? 0 : 1] = Smith.Node(ship, "Gun muzzle", new Vector3(s * 1.75f, -0.35f, -5.2f));
                Lastlight.Glow(ship, new Vector3(s * 1.2f, 0.1f, 8.6f), Edge, 6f, 0.5f);
            }
            Kitbash.Join(t);
            for (int k = 0; k < 4; k++)
            {
                float s = k % 2 == 0 ? -1f : 1f; bool top = k < 2;
                Transform f = Smith.Node(ship, "Fin", new Vector3(s * 1.1f, top ? 0.9f : -0.5f, 5.4f));
                f.localRotation = Quaternion.Euler(0f, 0f, top ? s * -32f : 180f + s * 40f);
                MeshKit.Child(f, "Blade", Foundry.Sheet("raider fin", 5, 4, (u, v) => new Vector3(0f, u * 3.2f, Mathf.Lerp(-1.3f + u * 2f, 1.5f + u * 1.5f, v)), (u, v) => 0.04f + 0.24f * Mathf.Sin(v * Mathf.PI) * (1f - 0.7f * u)), plate, Vector3.zero, Vector3.zero);
                fins[k] = Bones.Bend(f, Vector3.up, -30f, 30f, 1.6f, 0.35f);
            }
        }

        /// <summary>A wing: each segment a blade-edged plane with a knuckle at its root, laid along +z from the shoulder, chord on x.</summary>
        void BuildWing(int i, float s)
        {
            var links = new Transform[Segs];
            Transform on = ship;
            for (int k = 0; k < Segs; k++)
            {
                Transform l = links[k] = Smith.Node(on, "Wing " + k, k == 0 ? new Vector3(s * 1.5f, 0.35f, 0.4f) : new Vector3(0f, 0f, Bone[k - 1]));
                // Up from the shoulder, down from the elbow, and back.
                l.localRotation = k == 0 ? Quaternion.LookRotation(new Vector3(s, 0.4f, 0.1f), new Vector3(0f, 1f, -0.62f)) : Quaternion.Euler(k == 1 ? 13f : k == 2 ? 15f : 8f, s * new[] { 0f, -9f, -12f, -15f }[k], 0f);
                on = l;
                Transform t = Smith.Node(l, "Plating");
                float len = Bone[k], root = 3.7f - k * 0.55f, end = k == Segs - 1 ? 0.12f : 3.7f - (k + 1) * 0.55f;
                float mirror = s;      // local x runs towards you on the right wing, away on the left
                Vector3 On(float u, float v, float lift) => new Vector3(mirror * (Mathf.Lerp(root, end, u) * (0.42f - v) - u * u * (k == Segs - 1 ? 1.1f : 0f)), lift, u * len);
                MeshKit.Child(t, "Plane", Foundry.Sheet("raider plane" + i + k, 6, 6, (u, v) => On(u, v, 0.02f - 0.24f * Mathf.Sin(v * Mathf.PI) * (1f - 0.5f * u)), (u, v) => 0.05f + 0.42f * Mathf.Sin(v * Mathf.PI) * (1f - 0.5f * u)), black, Vector3.zero, Vector3.zero);
                // Raised armour in two strips, with the spar between showing.
                for (int n = 0; n < 2; n++)
                {
                    float a = n == 0 ? 0.06f : 0.5f, b = n == 0 ? 0.42f : 0.8f;
                    MeshKit.Child(t, "Strip", Foundry.Sheet("raider strip" + i + k + n, 4, 3, (u, v) => On(0.1f + u * 0.78f, Mathf.Lerp(a, b, v), 0.24f - 0.08f * u), (u, v) => 0.14f), n == 0 ? plate : iron, Vector3.zero, Vector3.zero);
                    MeshKit.Child(t, "Under strip", Foundry.Sheet("raider under" + i + k + n, 4, 3, (u, v) => On(0.14f + u * 0.7f, Mathf.Lerp(a, b, v), -0.34f + 0.1f * u), (u, v) => 0.12f), n == 0 ? iron : plate, Vector3.zero, Vector3.zero);
                }
                MeshKit.Child(t, "Spar", Foundry.Rod("raider spar" + i + k, 6, 0.17f - k * 0.02f, 0.13f - k * 0.02f, new Vector3(mirror * 0.1f, 0.24f, 0f), new Vector3(mirror * 0.02f, 0.3f, len * 0.5f), new Vector3(0f, 0.2f, len * 0.96f)), iron, Vector3.zero, Vector3.zero);
                Bit("Cylinderical_Joint", Bare).Fill(1.15f - k * 0.16f, 1f - k * 0.14f, 1.1f - k * 0.14f).Put(t);
                if (k < 3) Bit(k == 1 ? "Bridge_TurretRockets" : "HyperFalcon_Vents", Bare).Fill(0.7f, 0.4f, 1.1f).Put(t, new Vector3(mirror * 0.1f, 0.42f, len * 0.5f));
                // The leading edge is hot.
                var line = new Vector3[5];
                for (int n = 0; n < 5; n++) line[n] = On(0.06f + n * 0.225f, -0.012f, 0.02f);
                Kitbash.Join(t);
                MeshKit.Child(l, "Edge", Foundry.Rod("raider edge" + i + k, 4, 0.055f, k == Segs - 1 ? 0.01f : 0.05f, line), hot, Vector3.zero, Vector3.zero);
                for (int n = 0; n < Blades; n++)
                {
                    // Blades along the trailing edge: a hinge each, so that the wing can shut like a fan.
                    float u = (n + 0.5f) / Blades, size = (2.3f - k * 0.2f) * (n == 1 ? 1.12f : 1f);
                    Transform h = Smith.Node(l, "Blade", On(u, 0.86f, -0.05f));
                    h.localRotation = Quaternion.LookRotation(new Vector3(-mirror, 0f, 0.55f + 0.12f * k), Vector3.up);
                    MeshKit.Child(h, "Knife", Foundry.Sheet("raider knife", 5, 4, (a, b) => new Vector3((b - 0.5f) * 0.62f * (1f - a * 0.86f) + 0.22f * a * a, -0.05f, a), (a, b) => 0.015f + 0.1f * Mathf.Sin(b * Mathf.PI) * (1f - a * 0.7f)), n % 2 == 0 ? iron : plate, Vector3.zero, Vector3.zero, size);
                    fans[i, k * Blades + n] = Bones.Bend(h, Vector3.up * mirror, -30f, 62f, 2.2f, 0.36f);
                }
            }
            wings[i] = Bones.String(links, 1.5f, 0.42f, 0.35f);
            Fitter.Ram(Bones, ship, new Vector3(s * 0.9f, 1.3f, 1.4f), links[0], new Vector3(0f, 0.4f, 1.5f), 0.11f, iron, plate);
            Fitter.Ram(Bones, links[0], new Vector3(0f, 0.55f, 1.1f), links[1], new Vector3(0f, 0.5f, 1.1f), 0.09f, iron, plate);
        }

        /// <summary>The neck, three links with hoses, and the head: armoured skull, chin, side sensors, and the lens under a two-leaf hood.</summary>
        void BuildNeck()
        {
            var links = new Transform[4];
            Transform on = ship;
            for (int k = 0; k < 4; k++)
            {
                Transform l = links[k] = Smith.Node(on, k == 3 ? "Head" : "Neck " + k, k == 0 ? new Vector3(0f, 0.1f, -4.6f) : new Vector3(0f, 0f, 1.05f));
                if (k == 0) l.localRotation = Quaternion.Euler(0f, 180f, 0f);
                on = l;
                if (k == 3) break;
                MeshKit.Child(l, "Collar", Foundry.Hull("raider collar" + k, B(-0.3f, 1.05f - k * 0.1f, 1f - k * 0.1f, 0.3f), B(0.2f, 1.25f - k * 0.1f, 1.15f - k * 0.1f, 0.34f), B(0.75f, 0.9f - k * 0.1f, 0.85f - k * 0.1f, 0.26f)), k % 2 == 0 ? plate : black, Vector3.zero, Vector3.zero);
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(l, "Hose", Foundry.Rod("raider hose", 5, 0.09f, 0.09f, new Vector3(s * 0.4f, 0.48f, -0.4f), new Vector3(s * 0.52f, 0.62f, 0.2f), new Vector3(s * 0.4f, 0.46f, 0.9f)), iron, Vector3.zero, Vector3.zero);
            }
            head = links[3];
            Transform t = Smith.Node(head, "Skull");
            MeshKit.Child(t, "Case", Foundry.Hull("raider case", B(-0.4f, 1.2f, 1.1f, 0.3f), B(0.4f, 2f, 1.8f, 0.5f), B(1.15f, 1.9f, 1.7f, 0.5f)), black, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Crest", Foundry.Hull("raider crest", B(-1.3f, 0.2f, 0.16f, 0.05f, 1.25f), B(0.2f, 0.7f, 0.5f, 0.15f, 1.02f), B(1.5f, 0.9f, 0.3f, 0.1f, 0.92f)), plate, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Chin", Foundry.Hull("raider chin", B(0f, 0.9f, 0.5f, 0.15f, -0.9f), B(1.2f, 1.2f, 0.5f, 0.15f, -0.95f), B(1.9f, 0.5f, 0.24f, 0.08f, -0.98f)), plate, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Socket", Foundry.Lathe("raider socket", 16, new Vector2(0.6f, 0f), new Vector2(0.9f, 0.62f), new Vector2(1.24f, 0.74f), new Vector2(1.3f, 0.86f), new Vector2(1f, 0.98f)), iron, Vector3.zero, Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit("ForceBadger_Sensor", Bare).Fit(0.8f).Put(t, new Vector3(s * 1.05f, 0.35f, 0.7f));
                MeshKit.Child(t, "Cheek", Foundry.Hull("raider cheek", B(-0.6f, 0.12f, 0.7f, 0.05f), B(0.7f, 0.3f, 1.2f, 0.1f), B(1.6f, 0.12f, 0.5f, 0.05f)), plate, new Vector3(s * 1.02f, -0.2f, 0.2f), new Vector3(0f, s * -7f, 0f));
                Bit("Storage_AntennaShort", Bare).Tall(1.6f).Pivot(0f, -1f, 0f).Put(t, new Vector3(s * 0.6f, 0.9f, -0.1f), new Vector3(-50f, 0f, s * -14f));
            }
            for (int k = 0; k < 6; k++)
            {
                // The iris: six leaves round the lens.
                Quaternion q = Quaternion.Euler(0f, 0f, k * 60f);
                MeshKit.Child(t, "Iris", Foundry.Hull("raider iris", B(0.34f, 0.34f, 0.05f, 0.01f), B(0.8f, 0.62f, 0.08f, 0.02f)), iron, new Vector3(0f, 0f, 1.32f), (q * Quaternion.LookRotation(Vector3.up, Vector3.back)).eulerAngles);
            }
            Kitbash.Join(t);
            Heart("Sensor head", 100, Eye, 0.6f, -3f);
            Ride(Core, Smith.Node(head, "Lens", new Vector3(0f, 0f, 1.05f)));
            Lamp(Core.T, Foundry.Lathe("raider lens", 18, new Vector2(-0.3f, 0f), new Vector2(-0.1f, 0.6f), new Vector2(0.1f, 0.56f), new Vector2(0.26f, 0.34f), new Vector2(0.32f, 0f)), Vector3.zero);
            for (int k = 0; k < 2; k++)
            {
                bool up = k == 0;
                Transform h = Smith.Node(head, "Hood", new Vector3(0f, 0f, 0.55f));
                MeshKit.Child(h, "Leaf", Foundry.Sheet("raider hood" + k, 8, 5, (u, v) =>
                {
                    float a = (u - 0.5f) * 2.2f, b = up ? Mathf.Lerp(0f, 1.25f, v) : Mathf.Lerp(-1.25f, 0f, v);
                    return new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b)) * 1.12f;
                }, (u, v) => 0.1f), up ? plate : black, Vector3.zero, Vector3.zero);
                hood[k] = Bones.Bend(h, up ? Vector3.left : Vector3.right, -3f, 88f, 3f, 0.4f);
            }
            neck = Bones.String(links, 2.4f, 0.8f, 0.08f);
        }

        /// <summary>The siege lance: a cradle under the keel, three tubes one inside another, a clawed head, and the targeting lamp beside it.</summary>
        void BuildLance()
        {
            Transform seat = Smith.Node(ship, "Lance seat", new Vector3(0f, -1.15f, -0.6f));
            seat.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Bit("Bridge_TurretRotator", Bare).Fill(1.5f, 1.1f, 1.5f).Put(seat, new Vector3(0f, 0.2f, 0f));
            Transform yoke = Smith.Node(seat, "Yoke", new Vector3(0f, -0.4f, 0f)), cradle = Smith.Node(yoke, "Cradle", new Vector3(0f, -0.35f, 0f)), t = Smith.Node(cradle, "Breech");
            for (int s = -1; s <= 1; s += 2) MeshKit.Child(yoke, "Cheek plate", Foundry.Hull("lance yoke", B(-0.8f, 0.2f, 0.7f, 0.06f), B(0f, 0.26f, 1.3f, 0.08f), B(0.9f, 0.2f, 0.7f, 0.06f)), plate, new Vector3(s * 0.78f, -0.1f, 0f), Vector3.zero);
            MeshKit.Child(t, "Body", Foundry.Hull("lance body", B(-3.4f, 0.8f, 0.8f, 0.25f), B(-2.6f, 1.3f, 1.3f, 0.4f), B(1.2f, 1.2f, 1.2f, 0.36f), B(1.8f, 0.9f, 0.9f, 0.28f)), black, Vector3.zero, Vector3.zero);
            Bit("VoidWhale_Main_Ridge", Bare).Fill(0.8f, 0.6f, 3f).Put(t, new Vector3(0f, -0.7f, -0.8f), new Vector3(0f, 0f, 180f));
            for (int k = 0; k < 4; k++) MeshKit.Child(t, "Band", Foundry.Lathe("lance band", 14, new Vector2(-0.12f, 0.6f), new Vector2(-0.12f, 0.8f), new Vector2(0.12f, 0.8f), new Vector2(0.12f, 0.6f)), k % 2 == 0 ? iron : plate, new Vector3(0f, 0f, -2.2f + k * 1.1f), Vector3.zero);
            Kitbash.Join(t);
            Transform on = cradle;
            for (int k = 0; k < 3; k++)
            {
                float r = 0.42f - k * 0.1f;
                stages[k] = on = Smith.Node(on, "Stage " + k, new Vector3(0f, 0f, k == 0 ? 1.2f : 0.7f));
                MeshKit.Child(on, "Tube", Foundry.Lathe("lance tube" + k, 12, new Vector2(-1.4f, 0f), new Vector2(-1.4f, r), new Vector2(0.7f, r), new Vector2(0.75f, r + 0.07f), new Vector2(0.95f, r + 0.07f), new Vector2(0.95f, 0f)), k == 1 ? plate : iron, Vector3.zero, Vector3.zero);
            }
            tip = Smith.Node(on, "Lance head", new Vector3(0f, 0f, 1f));
            MeshKit.Child(tip, "Emitter", Foundry.Lathe("lance emitter", 10, new Vector2(-0.2f, 0f), new Vector2(0f, 0.24f), new Vector2(0.5f, 0.15f), new Vector2(1.2f, 0f)), hot, Vector3.zero, Vector3.zero);
            for (int k = 0; k < 3; k++)
            {
                Transform c = Smith.Node(tip, "Claw", Quaternion.Euler(0f, 0f, k * 120f) * new Vector3(0f, 0.3f, -0.1f));
                c.localRotation = Quaternion.Euler(0f, 0f, k * 120f);
                MeshKit.Child(c, "Tine", Foundry.Rod("lance tine", 5, 0.15f, 0f, new Vector3(0f, 0f, -0.2f), new Vector3(0f, 0.28f, 0.4f), new Vector3(0f, 0.2f, 1.1f), new Vector3(0f, -0.12f, 1.8f)), plate, Vector3.zero, Vector3.zero);
                claws[k] = Bones.Bend(c, Vector3.left, -8f, 50f, 2.4f, 0.4f);
            }
            lance = Bones.Gun(yoke, cradle, 50f, 40f, 50f, 90f);

            Transform mount = Smith.Node(ship, "Lamp mount", new Vector3(1.35f, -1.1f, -2.6f));
            mount.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Transform can = Smith.Node(mount, "Lamp can", new Vector3(0f, -0.3f, 0f));
            Bit("Bridge_TurretNeck", Bare).Fill(0.5f, 0.6f, 0.5f).Put(mount);
            MeshKit.Child(can, "Can", Foundry.Lathe("raider lamp", 12, new Vector2(-0.6f, 0f), new Vector2(-0.6f, 0.26f), new Vector2(0.2f, 0.42f), new Vector2(0.4f, 0.48f), new Vector2(0.4f, 0.36f), new Vector2(0.1f, 0f)), plate, Vector3.zero, Vector3.zero);
            MeshKit.Child(can, "Bulb", MeshKit.Prism(12, 0.34f, 0.05f), Look.Glow(Light, 2.6f), new Vector3(0f, 0f, 0.3f), Vector3.zero);
            lamp = Bones.Gun(mount, can, 80f, 80f, 80f, 260f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            yield return LeanIn();
            yield return Set();
            yield return Wait(0.7f);
        }

        /// <summary>It comes forward and looks at you with its hood open, and fires its hull guns while it does.</summary>
        IEnumerator LeanIn()
        {
            look.Show(Ranging + (Halved ? 0f : 0.4f));
            AudioHub.I.Play(Sfx.Back, 0.5f, 0.9f);
            yield return Wait(0.7f);
            for (int n = 0; n < (Halved ? 4 : 3); n++)
            {
                Transform g = guns[n % 2];
                Effects.I.Muzzle(g.position, Edge, 1.2f);
                frame.Kick(new Vector3(0f, 0f, 0.6f), new Vector3(2f, 0f, 0f));
                Pin(g.position);
                yield return Wait(0.55f);
            }
            yield return Wait(0.3f);
        }

        /// <summary>A shot to either side of you: stand and fire, or go wide, but do not drift.</summary>
        void Pin(Vector3 from)
        {
            if (PlayerReady) for (int s = -1; s <= 1; s += 2) G.Shots.FireEnemy(from, G.Player.Angle + s * 0.42f, 16f, 1.1f);
        }

        /// <summary>One, two, and the lance. Past half health the lamp moves on the second stroke.</summary>
        IEnumerator Set()
        {
            int here = Mathf.FloorToInt(Tunnel.Wrap(G.Player.Angle) / Tunnel.TwoPi * 8f) & 7, turn = Random.value < 0.5f ? 1 : -1;
            slice = here + turn * Random.Range(2, 4) & 7;
            marking = true;
            AudioHub.I.Play(Sfx.Flick, 0.8f, 0.7f);
            yield return Wait(0.35f);
            int first = Mathf.Cos(G.Player.Angle) < 0f ? 0 : 1;
            for (int n = 0; n < 2; n++)
            {
                int w = n == 0 ? first : 1 - first;
                slash[w].Go();
                // A wing takes three eighths, about where you are on its own side.
                float s = w == 0 ? -1f : 1f, tilt = Mathf.Clamp(Mathf.Sin(G.Player.Angle), -0.7f, 0.7f);
                G.AddHazard(Cleave.Create(G.HazardRoot, Mathf.Atan2(tilt, s * 0.9f), 3f * Mathf.PI / 8f, Halved ? Wind * 0.9f : Wind, CurrentZ - 3f, Edge));
                yield return Wait((Halved ? Wind * 0.9f : Wind) - 0.1f);
                AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.2f);
                wings[w].Crack(new Vector3(60f, 0f, 0f));
                yield return Wait(0.34f);
                if (n == 1 && Halved) { slice = slice + turn * 2 & 7; AudioHub.I.Play(Sfx.Flick, 0.9f, 0.9f); }
            }
            thrust.Go();
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.5f);
            G.AddHazard(Cleave.Create(G.HazardRoot, (slice + 0.5f) * Tunnel.TwoPi / 8f + Mathf.PI, Mathf.PI * 7f / 8f, LanceWind, CurrentZ - 4f, Edge));
            yield return Wait(LanceWind);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.45f);
            Juice.I.Shake(0.55f);
            Effects.I.Burst(tip.position, Edge, 2f, 14, false);
            frame.Kick(new Vector3(0f, 0f, 3f), new Vector3(-9f, 0f, 0f));
            yield return Wait(0.3f);
            marking = false;
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            CoreOpen = look.Open(Core) && State == St.Fight;
            float t = FightTime, safe = (slice + 0.5f) * Tunnel.TwoPi / 8f;
            slash[0].Tick(dt); slash[1].Tick(dt); thrust.Tick(dt);
            hood[0].Aim = CoreOpen ? 80f : Halved ? 7f : 0f; hood[1].Aim = CoreOpen ? 74f : 0f;
            beam.Show(marking && !dying, lamp.T.position, safe, dt);
            if (marking) lamp.Track(Tunnel.Ring(safe)); else lamp.Track(Tunnel.Ring(G.Player.Angle));
            for (int k = 0; k < 3; k++) { stages[k].localPosition = new Vector3(0f, 0f, (k == 0 ? 1.2f : 0.7f) + thrust.Mix(0f, k == 0 ? -0.5f : -0.35f, k == 0 ? 0.5f : 0.85f)); claws[k].Aim = thrust.Mix(2f, 40f, -4f) + (dying ? 30f : 0f); }
            for (int k = 0; k < 4; k++) fins[k].Aim = dying ? 0f : 10f * Mathf.Sin(t * 1.3f + k * 1.7f);
            if ((smoke -= dt) <= 0f && State != St.Done)
            {
                smoke = Halved ? 0.08f : 0.4f;
                if (Halved) Vfx.I.Burn(wings[0][1].TransformPoint(new Vector3(0f, 0.4f, 1.4f)), 1f, 0.4f);
            }
            if (dying)
            {
                // Half shut, and there they stay.
                for (int i = 0; i < 2; i++) { wings[i].Bend = new Vector3(i == 0 ? 74f : 40f, 0f, 0f); wings[i].Swim = Vector3.zero; for (int k = 0; k < Segs * Blades; k++) fans[i, k].Aim = 22f; }
                neck.Limp = true;
                frame.Shift = new Vector3(-1.6f * fall, -13f * down, -2f * fall);
                frame.Lean = new Vector3(38f * fall, -20f * fall, list + 64f * fall);
                return;
            }
            float both = Mathf.Max(thrust.Draw, 0f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, own = slash[i].Draw, hit = slash[i].Blow;
                // Raised and folded back to strike; then the whole length comes over and down, one joint after another.
                wings[i].Bend = slash[i].Mix(new Vector3(CoreOpen ? 26f : -4f, CoreOpen ? s * 22f : 0f, 0f), new Vector3(-88f, s * 50f, 0f), new Vector3(70f, s * -64f, 0f)) + new Vector3(-52f * both + 30f * thrust.Blow, s * 24f * both, 0f);
                wings[i].Swim = new Vector3(7f, 0f, 0f) * (1f - Mathf.Clamp01(own + hit + both));
                wings[i].Beats = 0.42f;
                for (int k = 0; k < Segs * Blades; k++)
                    fans[i, k].Aim = Mathf.Lerp(CoreOpen ? 40f : 12f, -20f, Mathf.Clamp01(own + both)) + hit * 14f + 5f * Mathf.Sin(t * 1.9f - k * 0.45f + i);
            }
            float roll = Mathf.Sin(t * 0.7f);
            float lash = slash[1].Draw - slash[0].Draw, over = slash[1].Blow - slash[0].Blow;
            frame.Shift = new Vector3(roll * 0.9f, 0.35f * Mathf.Sin(t * 1.1f), 0f) + (CoreOpen ? new Vector3(-roll * 0.5f, 0.1f, -1.5f) : Vector3.zero) + thrust.Mix(Vector3.zero, new Vector3(0f, 1.3f, 2.4f), new Vector3(0f, 0.2f, -1f));
            frame.Lean = new Vector3(CoreOpen ? 7f : -5f, roll * 9f + lash * -16f + over * 18f, roll * -7f + list + lash * 14f + over * -20f) + new Vector3(thrust.Mix(0f, -13f, 4f), 0f, 0f);
            neck.Bend = CoreOpen ? new Vector3(-10f + 3f * Mathf.Sin(t * 1.4f), 6f * Mathf.Sin(t * 0.9f), 0f) : new Vector3(26f, 6f * Mathf.Sin(t * 0.8f), 0f);
            if (thrust.Busy) lance.Track(Tunnel.Ring(safe + Mathf.PI) * 0.4f); else lance.Track(Tunnel.Ring(G.Player.Angle) * 0.6f);
        }

        // ---------------------------------------------------------------- hurt, and the end

        /// <summary>The port wing burns at the elbow and loses blades; it flies with a list from here on.</summary>
        protected override void OnHalved()
        {
            Vector3 at = wings[0][1].TransformPoint(new Vector3(0f, 0.2f, 1.4f));
            Vfx.I.Fireball(at, 1.8f, Edge);
            Effects.I.Debris(at, new Color(0.2f, 0.18f, 0.2f), 12, 1.6f);
            for (int k = 4; k < Segs * Blades; k += 3) Bones.Shed(fans[0, k].T, new Vector3(-5f - k * 0.3f, 3f, -6f));
            list = 9f;
            Bones.Jolt(1.7f);
        }

        /// <summary>Its wings lock half open, and it goes over and falls into the ruins.</summary>
        protected override IEnumerator Die()
        {
            marking = false;
            dying = true;
            Bones.Jolt(1.8f);
            StartCoroutine(Glide(0.8f, BodyAngle, 0f, Z));
            Vfx.I.Fireball(ship.position, 1.8f, Edge);
            float fire = 0f;
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                fall = Tunnel.EaseInOut(Mathf.Clamp01((t - 0.5f) / 2.6f));
                down = Mathf.Pow(Mathf.Clamp01((t - 1f) / 2.6f), 2f);
                if ((fire -= Time.deltaTime) <= 0f)
                {
                    fire = 0.08f;
                    Transform on = wings[Random.Range(0, 2)][Random.Range(0, 3)];
                    Vfx.I.Burn(Random.value < 0.5f ? on.position : ship.TransformPoint(new Vector3(Random.Range(-1f, 1f), 0.6f, Random.Range(-3f, 5f))), Random.Range(1f, 2f), Random.Range(0.2f, 0.6f));
                    if (Random.value < 0.12f) { Vfx.I.Fireball(on.position, 1.2f, Edge); Effects.I.Debris(on.position, new Color(0.2f, 0.18f, 0.2f), 4, 1.3f); AudioHub.I.Play(Sfx.Boom, 0.6f, 0.7f); }
                }
                yield return null;
            }
            Blast(5f);
        }
    }

    // ================================================================ 85

    /// <summary>
    /// Stage 85: a stealth cruiser of flat black plates. It goes under its cloak and throws a full-size double of itself in light, out to one
    /// side, with a beam laid on the ring where it says you are safe. It is a mirror image: the only eighth that is not fired on is the opposite
    /// one, under the hull you can barely see. Then the cloak drops, and every plate stands open to shed the heat.
    /// </summary>
    public sealed class Mirage : KitBoss
    {
        static readonly Color Heat = new Color(1f, 0.4f, 0.12f), Ghost = new Color(0.32f, 0.62f, 1f), Bolt = new Color(0.72f, 0.45f, 1f), Tint = new Color(0.36f, 0.4f, 0.5f);
        const float Notice = 1.9f, Out = 3.7f;

        /// <summary>A part of the skin: the renderers of one plate, and how far the cloak has it.</summary>
        sealed class Patch { public MeshRenderer[] Looks; public Material[][] Real; public Material[] Veil; public float At, Late; public bool Gone, Fails; }

        readonly List<Patch> patches = new List<Patch>();
        readonly List<Skeleton.Hinge> plates = new List<Skeleton.Hinge>();
        readonly List<(Transform from, Transform to)> copy = new List<(Transform, Transform)>();
        readonly List<Transform> emitters = new List<Transform>(), muzzles = new List<Transform>();
        readonly Skeleton.Hinge[] pods = new Skeleton.Hinge[2], tails = new Skeleton.Hinge[2], hatch = new Skeleton.Hinge[2];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        Skeleton.Float frame;
        Transform ship, twin;
        SliceLamp beam;
        MeshRenderer[] core;
        Timed vent;
        Material black, dark, iron, veil, light, lines;
        Vector3 side;
        float cloak, wanted, flicker, shown, smoke, list, breakUp;
        bool throwing, dying;

        protected override float Uptime => 0.22f;
        protected override float Grade => 0.6f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = R * 0.8f;
            black = Skins.Of(Surface.Plate, new Color(0.085f, 0.095f, 0.125f), 5f, 0.03f);
            dark = Skins.Of(Surface.Plate, new Color(0.14f, 0.155f, 0.2f), 4f, 0.03f);
            iron = Skins.Of(Surface.Plate, new Color(0.055f, 0.06f, 0.075f), 2.2f, 0.03f);
            veil = Sheer(0.022f); light = Sheer(0.1f); lines = Look.Glow(new Color(0.6f, 0.85f, 1f), 1.7f);

            ship = NewNode("Cruiser");
            ship.localPosition = new Vector3(0f, 0f, 1.4f);
            ship.localScale = Vector3.one * 1.18f;
            ship.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            BuildHull();
            BuildPlates();
            for (int i = 0; i < 2; i++) BuildSide(i, i == 0 ? -1f : 1f);
            Skin();
            Throw();
            frame = Bones.Hang(ship, 0.6f, 0.5f);
            frame.Breath = 0.2f; frame.Roll = 1.2f;
            beam = SliceLamp.Create(transform, Ghost);

            Heart("Heat core", 100, Heat, 0.7f, -3f);
            Ride(Core, Smith.Node(ship, "Core seat", new Vector3(0f, 1.15f, -2.1f)));
            Lamp(Core.T, Foundry.Hull("mirage core", new Foundry.Rib(-0.95f, 0.7f, 0.4f, 0.16f), new Foundry.Rib(-0.3f, 1.5f, 0.7f, 0.25f), new Foundry.Rib(1.3f, 1.4f, 0.7f, 0.25f)), Vector3.zero);
            for (int k = 0; k < 5; k++) MeshKit.Child(Core.T, "Grille", MeshKit.Box(new Vector3(1.66f, 0.1f, 0.12f)), iron, new Vector3(0f, 0.4f, -0.5f + k * 0.38f), Vector3.zero);
            core = Core.T.GetComponentsInChildren<MeshRenderer>(true);
            Guard(vent = new Timed(2.8f), Core);
        }

        Kitbash.Job Bit(string name, Color? tint = null, float lights = 0f) => Kitbash.Of(name).Paint(Livery.Grey, tint ?? Tint, lights);
        static Foundry.Rib B(float z, float w, float h, float c, float y = 0f) => new Foundry.Rib(z, w, h, c, y);

        /// <summary>Flat, even light: what a cloaked plate comes to, and what the double is made of.</summary>
        static Material Sheer(float bright)
        {
            Material m = Look.Halo(Ghost, bright);
            m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            return m;
        }

        /// <summary>A plate cut to four corners, with thickness: nothing on this ship is round.</summary>
        static Mesh Slab4(string key, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float thick) => MeshKit.Keep("mirage slab " + key, () =>
        {
            var k = new MeshKit();
            Vector3 mid = (a + b + c + d) * 0.25f, n = Vector3.Cross(b - a, d - a).normalized;
            if (n.y < 0f) n = -n;
            Vector3 lift = n * thick;
            Vector3[] low = { a, b, c, d }, top = new Vector3[4];
            for (int i = 0; i < 4; i++) top[i] = Vector3.Lerp(low[i], mid, 0.07f) + lift;
            k.Quad(top[0], top[1], top[2], top[3], n);
            k.Quad(low[0], low[1], low[2], low[3], -n);
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; k.Quad(low[i], low[j], top[j], top[i], (low[i] + low[j]) * 0.5f - mid + n * 0.2f); }
            return k.Build("slab");
        });

        /// <summary>The hull under the plates: a long arrowhead, ribbed, with heat pipes in the gaps, a slit bridge and shrouded drives.</summary>
        void BuildHull()
        {
            Transform t = Smith.Node(ship, "Keel");
            MeshKit.Child(t, "Under", Foundry.Hull("mirage under", B(-8.4f, 0.3f, 0.2f, 0.06f, -0.3f), B(-5f, 3.4f, 1.1f, 0.5f, -0.4f), B(-1f, 6.6f, 1.7f, 0.8f, -0.4f), B(4f, 7.4f, 1.9f, 0.9f, -0.3f), B(7.4f, 5.4f, 1.2f, 0.5f, -0.1f)), iron, Vector3.zero, Vector3.zero);
            for (int k = 0; k < 6; k++) MeshKit.Child(t, "Rib", Foundry.Hull("mirage rib" + k, B(-0.12f, 2.4f + k * 0.75f, 1.2f + k * 0.12f, 0.4f), B(0.12f, 2.4f + k * 0.75f, 1.2f + k * 0.12f, 0.4f)), dark, new Vector3(0f, 0.1f, -4.6f + k * 1.7f), Vector3.zero);
            MeshKit.Child(t, "Bridge", Foundry.Hull("mirage bridge", B(1.6f, 1.2f, 0.4f, 0.15f, 1.5f), B(2.8f, 2.4f, 1.3f, 0.5f, 1.7f), B(5.6f, 1.6f, 0.9f, 0.35f, 1.5f)), black, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Slit", MeshKit.Box(new Vector3(1.5f, 0.07f, 0.1f)), Look.Glow(Ghost, 1.2f), new Vector3(0f, 2.02f, 2.2f), new Vector3(-30f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit("StriderOx_Thruster").Fill(1.6f, 1.3f, 4f).Mirror(s < 0).Put(t, new Vector3(s * 1.9f, 0.6f, 5.4f), Fitter.Back);
                Bit("SpaceExcalibur_Armor_02").Fill(0.4f, 1.2f, 3.2f).Mirror(s < 0).Put(t, new Vector3(s * 3.4f, -0.4f, 1f), new Vector3(0f, 180f, s * 40f));
                Bit("HyperFalcon_Vents").Fill(1.1f, 0.4f, 1.8f).Put(t, new Vector3(s * 1.5f, 1.05f, 0.4f), Fitter.Back);
                Bit("SpaceSphinx_PipeSec").Fit(1.1f).Put(t, new Vector3(s * 1f, 0.8f, -3.2f), new Vector3(0f, s * 30f, 0f));
                Bit("CraizanStar_Detector").Fill(0.4f, 0.3f, 1.8f).Put(t, new Vector3(s * 0.9f, 2.1f, 3.6f), Fitter.Back);
            }
            Kitbash.Join(t);
            Lastlight.Glow(ship, new Vector3(0f, 0.2f, 8.6f), Bolt, 7f, 0.3f);
        }

        /// <summary>The armour: rows of flat plates down either side of the ridge, hinged at their outer edges.</summary>
        void BuildPlates()
        {
            for (int k = 0; k < 6; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float z0 = -7.6f + k * 2.05f, z1 = z0 + 2f;
                    float Wide(float z) => Mathf.Lerp(0.5f, 4.3f, Mathf.Pow(Mathf.InverseLerp(-8f, 4.6f, z), 0.9f));
                    float High(float z) => Mathf.Lerp(0.05f, 1.75f, Mathf.InverseLerp(-8f, 1.5f, z));
                    // Two to a row: the inner one covers the ridge, the outer one the shoulder.
                    for (int n = 0; n < 2; n++)
                    {
                        float a = n == 0 ? 0.02f : 0.53f, b = n == 0 ? 0.5f : 1f;
                        Vector3 At(float v, float z) => new Vector3(s * v * Wide(z), High(z) * (v < 0.5f ? 1f - v * 0.5f : 1.32f - v * 1.14f), z);
                        Vector3 hinge = (At(b, z0) + At(b, z1)) * 0.5f;
                        Transform h = Smith.Node(ship, "Plate", hinge);
                        // Zig-zag edges, so that no two seams line up.
                        float jag = 0.32f * (k % 2 == 0 ? 1f : -1f);
                        MeshKit.Child(h, "Slab", Slab4($"{k}{s}{n}", At(a, z0 + jag) - hinge, At(b, z0) - hinge, At(b, z1) - hinge, At(a, z1 + jag) - hinge, 0.16f), (k + n) % 2 == 0 ? black : dark, Vector3.zero, Vector3.zero);
                        MeshKit.Child(h, "Fins", Foundry.Hull("mirage radiator", B(-0.7f, 0.5f, 0.06f, 0.02f), B(0.7f, 0.5f, 0.06f, 0.02f)), iron, (At(a, z0) + At(b, z1)) * 0.5f - hinge + Vector3.down * 0.12f, Vector3.zero);
                        MeshKit.Child(h, "Strip", MeshKit.Box(new Vector3(0.06f, 0.06f, 1.5f)), Look.Glow(Heat, 1.2f), (At(a, z0) + At(a, z1)) * 0.5f - hinge + Vector3.down * 0.1f, Vector3.zero);
                        plates.Add(Bones.Bend(h, (At(b, z1) - At(b, z0)).normalized * -s, -2f, 74f, 2f, 0.42f));
                    }
                }
            for (int i = 0; i < 2; i++)
            {
                // The two leaves of the beak.
                float s = i == 0 ? -1f : 1f;
                Transform h = Smith.Node(ship, "Beak", new Vector3(s * 0.4f, 0.1f, -6.6f));
                MeshKit.Child(h, "Leaf", Slab4("beak" + i, new Vector3(-s * 0.38f, 0.2f, 0.6f), new Vector3(s * 0.75f, -0.3f, 0.6f), new Vector3(s * 0.1f, -0.36f, -2.2f), new Vector3(-s * 0.38f, -0.26f, -2.8f), 0.2f), dark, Vector3.zero, Vector3.zero);
                hatch[i] = Bones.Bend(h, Vector3.up * s, -2f, 34f, 1.8f, 0.4f);
            }
        }

        /// <summary>One side: a pylon on a hinge, a slab-sided outrigger hull with its own plates, a gun, a canted tail, and emitters along the edge.</summary>
        void BuildSide(int i, float s)
        {
            Transform arm = Smith.Node(ship, "Pylon", new Vector3(s * 3.2f, 0f, 1.4f)), t = Smith.Node(arm, "Plating");
            MeshKit.Child(t, "Wing", Slab4("wing" + i, new Vector3(0f, 0.1f, -2.4f), new Vector3(s * 3.4f, -0.5f, 0.4f), new Vector3(s * 3.4f, -0.5f, 3f), new Vector3(0f, 0.1f, 3.6f), 0.3f), black, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Under wing", Slab4("under wing" + i, new Vector3(0f, -0.5f, -1.8f), new Vector3(s * 3.3f, -0.75f, 0.7f), new Vector3(s * 3.3f, -0.75f, 2.8f), new Vector3(0f, -0.5f, 3.2f), 0.3f), dark, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Outrigger", Foundry.Hull("mirage outrigger", B(-4.2f, 0.2f, 0.24f, 0.05f, -0.2f), B(-1.6f, 1.3f, 1f, 0.4f), B(1.6f, 1.6f, 1.3f, 0.5f), B(4f, 1f, 0.8f, 0.3f)), black, new Vector3(s * 3.7f, -0.55f, 1.2f), Vector3.zero);
            MeshKit.Child(t, "Ridge", Foundry.Hull("mirage ridge", B(-2.6f, 0.2f, 0.1f, 0.03f), B(0f, 0.8f, 0.36f, 0.12f), B(2.4f, 0.6f, 0.3f, 0.1f)), dark, new Vector3(s * 3.7f, 0.15f, 1.6f), Vector3.zero);
            Bit("StriderOx_Engine").Fill(0.8f, 0.9f, 2.6f).Mirror(s < 0).Put(t, new Vector3(s * 3.1f, -0.9f, 2.4f), Fitter.Back);
            Bit("Bridge_TurretsArm").Fill(0.7f, 0.6f, 1.8f).Put(t, new Vector3(s * 1.7f, 0.15f, 0.8f), Fitter.Back);
            Kitbash.Join(t);
            for (int k = 0; k < 5; k++)
            {
                // What throws the light: small square lamps let into the leading edge.
                Transform e = Smith.Node(arm, "Emitter", new Vector3(s * (0.3f + k * 0.72f), 0.02f - k * 0.1f, -2.35f + k * 0.6f));
                e.localRotation = Quaternion.Euler(0f, s * -40f, 0f);
                MeshKit.Child(e, "Housing", MeshKit.Box(new Vector3(0.44f, 0.26f, 0.3f)), iron, Vector3.zero, Vector3.zero);
                MeshKit.Child(e, "Lens", MeshKit.Box(new Vector3(0.3f, 0.1f, 0.06f)), Look.Glow(Ghost, 1.8f), new Vector3(0f, 0f, -0.16f), Vector3.zero);
                emitters.Add(e);
            }
            Transform seat = Smith.Node(arm, "Gun seat", new Vector3(s * 3.7f, -1.2f, -0.6f));
            seat.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Transform yoke = Smith.Node(seat, "Yoke"), b = Smith.Node(yoke, "Barrel", new Vector3(0f, -0.2f, 0.2f));
            MeshKit.Child(yoke, "House", Foundry.Hull("mirage gunhouse", B(-0.8f, 0.6f, 0.4f, 0.1f), B(0f, 1f, 0.7f, 0.2f), B(0.6f, 0.6f, 0.5f, 0.12f)), dark, Vector3.zero, Vector3.zero);
            for (int n = -1; n <= 1; n += 2) MeshKit.Child(b, "Tube", Foundry.Lathe("mirage barrel", 6, new Vector2(0f, 0f), new Vector2(0f, 0.13f), new Vector2(1.5f, 0.1f), new Vector2(1.52f, 0.17f), new Vector2(2f, 0.17f), new Vector2(2f, 0f)), iron, new Vector3(n * 0.22f, 0f, 0f), Vector3.zero);
            guns[i] = Bones.Gun(yoke, b, 70f, 60f, 60f, 200f);
            Transform m = Smith.Node(b, "Muzzle", new Vector3(0f, 0f, 2.1f));
            muzzles.Add(m); muzzles.Add(emitters[i * 5 + 2]);
            Transform tail = Smith.Node(ship, "Tail", new Vector3(s * 2.2f, 0.9f, 5.2f));
            MeshKit.Child(tail, "Blade", Slab4("tail" + i, new Vector3(0f, 0f, -1.6f), new Vector3(s * 1.9f, 2.7f, 0.7f), new Vector3(s * 1.9f, 2.7f, 1.7f), new Vector3(0f, 0f, 1.7f), 0.2f), dark, Vector3.zero, Vector3.zero);
            tails[i] = Bones.Bend(tail, Vector3.forward, -30f, 30f, 1.4f, 0.36f);
            pods[i] = Bones.Bend(arm, Vector3.forward * s, -30f, 34f, 1f, 0.4f);
        }

        /// <summary>Every plate is one patch of the cloak, and so is every joined block.</summary>
        void Skin()
        {
            foreach (Transform t in ship)
            {
                MeshRenderer[] looks = t.GetComponentsInChildren<MeshRenderer>(true);
                if (looks.Length == 0) continue;
                var p = new Patch { Looks = looks, Real = new Material[looks.Length][], Late = Mathf.Clamp01((t.localPosition.z + 8f) / 14f) * 0.7f + Random.value * 0.3f };
                for (int i = 0; i < looks.Length; i++) p.Real[i] = looks[i].sharedMaterials;
                patches.Add(p);
            }
        }

        /// <summary>The double: the same ship, plate for plate, in nothing but light; its joints follow the real one's, turned over.</summary>
        void Throw()
        {
            twin = NewNode("Double");
            Transform t = Instantiate(ship.gameObject, twin).transform;
            foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < m.Length; i++) m[i] = r.sharedMaterials[i].name.StartsWith("glow-") ? lines : light;
                r.sharedMaterials = m;
            }
            Pair(ship, t);
            twin.gameObject.SetActive(false);
        }

        void Pair(Transform a, Transform b)
        {
            copy.Add((a, b));
            for (int i = 0; i < a.childCount; i++) if (a.GetChild(i).name != "Plating") Pair(a.GetChild(i), b.GetChild(i));
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            wanted = 1f;
            AudioHub.I.Play(Sfx.Back, 0.6f, 1.4f);
            yield return Wait(0.7f);
            int sets = Halved ? 3 : 2, last = -1;
            for (int n = 0; n < sets; n++)
            {
                int here = Mathf.FloorToInt(Tunnel.Wrap(G.Player.Angle) / Tunnel.TwoPi * 8f) & 7, safe, tries = 0;
                // It never leaves you standing in the right place.
                do safe = Random.Range(0, 8); while (tries++ < 20 && (safe == here || safe == last));
                last = safe;
                float a = (safe + 0.5f) * Tunnel.TwoPi / 8f;
                side = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                throwing = true;
                AudioHub.I.Play(Sfx.Flick, 0.8f, 1.3f);
                float warn = Halved ? Notice * 0.86f : Notice;
                yield return Wait(0.25f);
                var from = new List<Vector3>();
                foreach (Transform m in muzzles) { Vector3 v = m.position; from.Add(v); from.Add(new Vector3(-v.x, -v.y, v.z)); }
                G.AddHazard(PortVolley.Create(G.HazardRoot, 255 & ~(1 << safe), warn, from, Bolt));
                yield return Wait(warn);
                AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.1f);
                Juice.I.Shake(0.35f);
                foreach (Skeleton.Turret g in guns) g.Fire(0.4f);
                foreach (Transform m in muzzles) Effects.I.Muzzle(m.position, Bolt, 1.2f);
                frame.Kick(new Vector3(0f, 0f, 1.6f), new Vector3(-4f, 0f, 0f));
                yield return Wait(0.2f);
                throwing = false;
                yield return Wait(n < sets - 1 ? 0.55f : 0.25f);
            }
            // The cloak cannot be held any longer.
            wanted = 0f; side = Vector3.zero;
            AudioHub.I.Play(Sfx.Back, 0.8f, 0.5f);
            yield return Wait(0.45f);
            vent.Show(3f);
            yield return Wait(0.6f);
            for (int n = 0; n < (Halved ? 4 : 3); n++)
            {
                Skeleton.Turret g = guns[n % 2];
                Transform m = muzzles[n % 2 * 2];
                g.Fire(0.3f);
                Effects.I.Muzzle(m.position, Bolt, 1.2f);
                if (PlayerReady) for (int s = -1; s <= 1; s += 2) G.Shots.FireEnemy(m.position, G.Player.Angle + s * 0.42f, 17f, 1.1f);
                yield return Wait(0.6f);
            }
            yield return Wait(0.7f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            CoreOpen = vent.Open(Core) && State == St.Fight;
            float t = FightTime;
            cloak = Mathf.MoveTowards(cloak, wanted, dt / 0.75f);
            Cloak();
            for (int i = 0; i < plates.Count; i++)
            {
                // They open from the bow aft, and stand trembling in the heat.
                float late = i / 4 * 0.06f;
                plates[i].Aim = dying ? 30f * breakUp : CoreOpen ? 54f + (i % 4 < 2 ? 8f : 0f) + 4f * Mathf.Sin(t * 5f - i * 0.6f) - late * 40f : 1.5f + 1.5f * Mathf.Sin(t * 1.6f - i * 0.4f);
            }
            for (int i = 0; i < 2; i++)
            {
                pods[i].Aim = dying ? -14f * breakUp : (CoreOpen ? 13f : throwing ? -9f : 0f) + 4f * Mathf.Sin(t * 0.9f + i);
                tails[i].Aim = dying ? 0f : 8f * Mathf.Sin(t * 1.1f + i * 1.9f) + (CoreOpen ? (i == 0 ? 14f : -14f) : 0f);
                hatch[i].Aim = CoreOpen ? 26f : 1f;
                if (!dying) guns[i].Track(Tunnel.Ring(throwing ? Mathf.Atan2(side.y, side.x) + (i == 0 ? 2.2f : -2.2f) : G.Player.Angle));
            }
            float roll = Mathf.Sin(t * 0.6f);
            if (!dying)
            {
                frame.Shift = side * Out + new Vector3(roll * 0.6f, 0.3f * Mathf.Sin(t * 0.95f), 0f) * (side == Vector3.zero ? 1f : 0.4f);
                frame.Lean = new Vector3(CoreOpen ? 7f : 0f, roll * 8f - side.x * 10f, roll * -4f - side.x * 14f + list);
            }
            else
            {
                frame.Shift = new Vector3(0f, -1.8f * breakUp, 0f);
                frame.Lean = new Vector3(14f * breakUp, 18f * breakUp, list - 22f * breakUp);
            }
            Double(dt);
            if ((smoke -= dt) <= 0f && State != St.Done && cloak < 0.3f)
            {
                smoke = CoreOpen ? 0.06f : 0.35f;
                Effects.I.Burst(Core.T.position + new Vector3(Random.Range(-0.8f, 0.8f), 0.6f, 0f), CoreOpen ? Heat : new Color(0.18f, 0.2f, 0.26f), CoreOpen ? 0.9f : 0.4f, 2, false);
                if (Halved) Vfx.I.Burn(pods[1].T.TransformPoint(new Vector3(3.2f, 0f, 1.5f)), 1.1f, 0.4f);
            }
        }

        /// <summary>Patch by patch, bow to stern: what is under the cloak is a shimmer, and what is not is black plate.</summary>
        void Cloak()
        {
            bool seat = cloak < 0.5f;
            foreach (MeshRenderer r in core) if (r.enabled != seat) r.enabled = seat;
            foreach (Patch p in patches)
            {
                bool gone = !p.Fails && cloak * 1.05f > p.Late;
                if (gone == p.Gone) continue;
                p.Gone = gone;
                for (int i = 0; i < p.Looks.Length; i++)
                {
                    if (p.Looks[i] == null) continue;
                    if (gone) { var m = new Material[p.Real[i].Length]; for (int k = 0; k < m.Length; k++) m[k] = veil; p.Looks[i].sharedMaterials = m; }
                    else p.Looks[i].sharedMaterials = p.Real[i];
                }
                if (Random.value < 0.5f && p.Looks[0] != null) Effects.I.Sparks(p.Looks[0].bounds.center, Ghost, 2);
            }
        }

        void Double(float dt)
        {
            shown = Mathf.MoveTowards(shown, throwing ? 1f : 0f, dt / 0.22f);
            bool on = shown > 0f;
            if (twin.gameObject.activeSelf != on) twin.gameObject.SetActive(on);
            beam.Show(throwing && !dying, twin.TransformPoint(copy[0].to.localPosition), Mathf.Atan2(-side.y, -side.x), dt);
            if (!on) return;
            for (int i = 0; i < copy.Count; i++) if (copy[i].from != null) copy[i].to.SetLocalPositionAndRotation(copy[i].from.localPosition, copy[i].from.localRotation);
            // Across the middle from the real one: its place turned over, not its hull.
            Transform d = copy[0].to;
            Vector3 at = ship.localPosition;
            d.localPosition = new Vector3(-at.x, -at.y, at.z - 1.2f);
            // Light will not hold quite still.
            flicker = Mathf.PerlinNoise(Time.time * 9f, 3f) * 0.5f + (Random.value < 0.05f ? 0.2f : 0.75f);
            light.SetColor("_BaseColor", new Color(Ghost.r, Ghost.g, Ghost.b, 1f) * (0.2f * shown * flicker));
        }

        // ---------------------------------------------------------------- hurt, and the end

        /// <summary>The starboard outrigger burns, plates are gone, and from now on part of the cloak does not take.</summary>
        protected override void OnHalved()
        {
            Vector3 at = pods[1].T.TransformPoint(new Vector3(3.2f, 0f, 1.5f));
            Vfx.I.Fireball(at, 1.8f, Bolt);
            Effects.I.Debris(at, new Color(0.14f, 0.15f, 0.2f), 12, 1.6f);
            for (int i = 6; i < patches.Count; i += 9) patches[i].Fails = true;
            Bones.Shed(plates[15].T, new Vector3(6f, 5f, -6f));
            Bones.Shed(plates[19].T, new Vector3(5f, 7f, -5f));
            list = -7f;
            Bones.Jolt(1.6f);
        }

        /// <summary>The cloak tries to take and fails in patches; doubles come and go about it, one at a time; what is left is the ship, burning.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            throwing = false; side = Vector3.zero;
            Bones.Jolt(1.6f);
            StartCoroutine(Glide(0.8f, BodyAngle, 0f, Z));
            for (int n = 0; n < 6; n++)
            {
                wanted = n % 2 == 0 ? 0.75f : 0.1f;
                foreach (Patch p in patches) if (Random.value < 0.22f) p.Fails = true;
                float a = n * 2.4f;
                side = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (1f - n * 0.12f);
                shown = n < 5 ? 1f : 0f;
                frame.Shift = side * 1.4f;
                AudioHub.I.Play(Sfx.Flick, 0.6f, 1.3f - n * 0.14f);
                Bones.Jolt(0.5f);
                Vfx.I.Fireball(ship.TransformPoint(new Vector3(Random.Range(-3f, 3f), 0.8f, Random.Range(-4f, 4f))), 1f, Heat);
                yield return Wait(0.3f);
            }
            wanted = 0f; side = Vector3.zero;
            foreach (Patch p in patches) p.Fails = true;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.5f);
            Juice.I.Shake(0.6f);
            for (int i = 2; i < plates.Count; i += 5) if (i != 15 && i != 19) Bones.Shed(plates[i].T, new Vector3(Random.Range(-6f, 6f), Random.Range(3f, 7f), -6f));
            float fire = 0f;
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                breakUp = Tunnel.EaseInOut(t / 2.4f);
                if ((fire -= Time.deltaTime) <= 0f)
                {
                    fire = 0.07f;
                    Vfx.I.Burn(ship.TransformPoint(new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(0.2f, 1.4f), Random.Range(-5f, 5f))), Random.Range(1f, 2.2f), Random.Range(0.2f, 0.6f));
                }
                yield return null;
            }
            Blast(5.5f);
        }
    }

    // ================================================================ what they throw

    /// <summary>A beam from a ship to one eighth of the ring: soft, tapering, gone when it is put out.</summary>
    public sealed class SliceLamp : MonoBehaviour
    {
        Material glow, pool;
        Transform cone, spot;
        Color hue;
        float up, at;

        public static SliceLamp Create(Transform on, Color hue)
        {
            var l = new GameObject("Slice lamp").AddComponent<SliceLamp>();
            l.transform.SetParent(on.parent, false);
            l.hue = hue;
            l.glow = Look.Halo(hue, 0f); l.pool = Look.Halo(hue, 0f);
            l.cone = MeshKit.Child(l.transform, "Beam", MeshKit.Keep("slice beam", () =>
            {
                // Crossed cards along +z, bright at the lamp and at the middle.
                var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
                for (int n = 0; n < 3; n++)
                {
                    Vector3 way = Quaternion.Euler(0f, 0f, n * 60f) * Vector3.right;
                    for (int j = 0; j <= 6; j++)
                        for (int i = 0; i <= 4; i++)
                        {
                            float x = i / 2f - 1f, z = j / 6f;
                            v.Add(way * (x * Mathf.Lerp(0.3f, 2.7f, z)) + Vector3.forward * z);
                            c.Add(Color.white * ((1f - x * x) * Mathf.Lerp(1f, 0.35f, z)));
                            u.Add(new Vector2(0.5f, 0.5f));
                            if (i < 4 && j < 6) { int p = n * 35 + j * 5 + i; t.AddRange(new[] { p, p + 5, p + 1, p + 1, p + 5, p + 6 }); }
                        }
                }
                var m = new Mesh { name = "slice beam" };
                m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds();
                return m;
            }), l.glow, Vector3.zero, Vector3.zero).transform;
            l.spot = MeshKit.Child(l.transform, "Pool", Look.HaloCard, l.pool, Vector3.zero, Vector3.zero, 7.4f).transform;
            l.gameObject.SetActive(false);
            return l;
        }

        /// <summary>Light this place, from there. It swings to a new one, and does not jump.</summary>
        public void Show(bool on, Vector3 from, float angle, float dt)
        {
            if (on && up <= 0f) at = angle;
            up = Mathf.MoveTowards(up, on ? 1f : 0f, dt / 0.2f);
            if (gameObject.activeSelf != up > 0f) gameObject.SetActive(up > 0f);
            if (up <= 0f) return;
            at += Tunnel.Delta(at, angle) * (1f - Mathf.Exp(-9f * dt));
            Vector3 to = Tunnel.Ring(at);
            cone.position = from;
            cone.rotation = Quaternion.LookRotation(to - from);
            cone.localScale = new Vector3(1f, 1f, (to - from).magnitude);
            spot.position = to + Vector3.forward * 0.6f;
            glow.SetColor("_BaseColor", new Color(hue.r, hue.g, hue.b, 1f) * (0.3f * up));
            pool.SetColor("_BaseColor", new Color(hue.r, hue.g, hue.b, 1f) * (0.75f * up));
        }

        void OnDestroy() { Destroy(glow); Destroy(pool); }
    }

    /// <summary>
    /// A stroke of the Scavenger's: a blade of heat as long as the arc it is struck through. It is thrown when the wing or the lance lands, and
    /// is on the ring as the warning ends; before that the warning is the ship, winding up.
    /// </summary>
    public sealed class Cleave : Standing
    {
        const float Flight = 0.42f;
        float mid, half, from;
        Transform blade;
        Material sheen;

        public static Cleave Create(Transform parent, float mid, float half, float warn, float from, Color hue)
        {
            Cleave c = New<Cleave>(parent, "Cleave", warn, 0.1f, false);
            c.mid = mid; c.half = half; c.from = from;
            c.blade = Smith.Node(c.transform, "Blade");
            c.sheen = Look.Halo(hue, 1.1f);
            Vector3 turn = new Vector3(0f, 0f, mid * Mathf.Rad2Deg);
            // A thin hot edge that ends in points, and the heat it drags behind it.
            var line = new Vector3[Mathf.Max(13, Mathf.CeilToInt(half * 14f) | 1)];
            for (int i = 0; i < line.Length; i++) { float x = i / (line.Length - 1f) * 2f - 1f; line[i] = new Vector3(Mathf.Cos(x * half), Mathf.Sin(x * half), 0.05f * x * x); }
            var thick = new float[line.Length];
            for (int i = 0; i < thick.Length; i++) thick[i] = 0.024f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(i / (thick.Length - 1f) * 2f - 1f), 5f)), 0.6f);
            MeshKit.Child(c.blade, "Edge", MeshKit.Keep($"cleave edge {half:0.00}", () => new Sculpt().Tube(line, thick, 4).Done("cleave edge")), Look.Glow(new Color(1f, 0.55f, 0.3f), 1.5f), Vector3.zero, turn);
            MeshKit.Child(c.blade, "Heat", MeshKit.Keep($"cleave heat {half:0.00}", () =>
            {
                var v = new List<Vector3>(); var k = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
                int n = line.Length;
                for (int side = 0; side < 2; side++)
                    for (int i = 0; i < n; i++)
                    {
                        // One skirt trails back into the tunnel, one runs in towards the middle.
                        float x = i / (n - 1f) * 2f - 1f, on = Mathf.Pow(Mathf.Clamp01(1f - x * x), 0.7f);
                        int p = v.Count;
                        v.Add(line[i]); v.Add(side == 0 ? line[i] * 0.97f + Vector3.forward * (0.75f * on) : line[i] * (1f - 0.2f * on) + Vector3.forward * 0.12f);
                        k.Add(Color.white * on); k.Add(Color.black);
                        u.Add(new Vector2(0.5f, 0.5f)); u.Add(new Vector2(0.5f, 0.5f));
                        if (i < n - 1) t.AddRange(new[] { p, p + 1, p + 2, p + 2, p + 1, p + 3 });
                    }
                var m = new Mesh { name = "cleave heat" };
                m.SetVertices(v); m.SetColors(k); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds();
                return m;
            }), c.sheen, Vector3.zero, turn);
            c.blade.gameObject.SetActive(false);
            return c;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.72f && Mathf.Abs(Tunnel.Delta(Mathf.Atan2(p.y, p.x), mid)) < half - 0.05f + hull;

        protected override void Draw(float dt)
        {
            float k = (Age - WarnTime + Flight) / Flight;
            bool on = k > 0f && k < 1.8f;
            if (blade.gameObject.activeSelf != on) blade.gameObject.SetActive(on);
            if (!on) return;
            float z = from * (1f - k);
            blade.localPosition = new Vector3(0f, 0f, z);
            blade.localScale = Vector3.one * (Tunnel.ConeRadius(z) * Mathf.Clamp01(k * 4f + 0.3f));
        }

        protected override void OnDestroy() { Destroy(sheen); base.OnDestroy(); }

        protected override void OnStrike()
        {
            for (int i = 0; i < 7; i++) Effects.I.Sparks(Tunnel.Ring(mid + (i / 3f - 1f) * half * 0.9f), new Color(1f, 0.5f, 0.2f), 3);
        }
    }

    /// <summary>
    /// The Basilisk's guns, falling (RSG-T140): the ring is cut in eighths, and those in the shape are struck together when the beat is up.
    /// Until the shells are on their way there is nothing on the ring to see; the warning is on her flanks.
    /// </summary>
    public sealed class PortVolley : Standing
    {
        const float Eighth = Tunnel.TwoPi / 8f;
        int shape;

        readonly List<(Transform t, Vector3 from, Vector3 to, float late)> shells = new List<(Transform, Vector3, Vector3, float)>();

        public static PortVolley Create(Transform parent, int shape, float warn, List<Vector3> muzzles, Color color)
        {
            PortVolley v = New<PortVolley>(parent, "Port Volley", warn, 0.24f, false);
            v.shape = shape;
            Mesh dart = Foundry.Lathe("port shell", 6, new Vector2(-0.35f, 0f), new Vector2(0f, 0.17f), new Vector2(1.9f, 0f));
            int each = 0;
            for (int i = 0; i < 8; i++) each += shape >> i & 1;
            for (int i = 0, n = 0; i < 8; i++)
            {
                if ((shape >> i & 1) == 0) continue;
                for (int k = 0; k < 3; k++, n++)
                {
                    Vector3 to = Tunnel.Ring((i + 0.2f + k * 0.3f) * Eighth);
                    // From a port that is on that side of the face.
                    Vector3 from = muzzles.Count == 0 ? new Vector3(0f, 0f, 14f) : muzzles[0];
                    float best = float.MaxValue;
                    foreach (Vector3 m in muzzles) { float d = Mathf.Abs(Tunnel.Delta(Mathf.Atan2(m.y, m.x), (i + 0.2f + k * 0.3f) * Eighth)) + Random.value * 0.35f; if (d < best) { best = d; from = m; } }
                    Transform t = MeshKit.Child(v.transform, "Shell", dart, Look.Glow(color, 2.2f), from, Vector3.zero).transform;
                    t.gameObject.SetActive(false);
                    v.shells.Add((t, from, to, k * 0.02f));
                }
            }
            return v;
        }

        protected override float LiveFrom => WarnTime + 0.08f;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), w = hull / Mathf.Max(0.2f, r);
            return r > 0.75f && ((shape >> Slot(a) & 1) != 0 || (shape >> Slot(a + w) & 1) != 0 || (shape >> Slot(a - w) & 1) != 0);
        }

        static int Slot(float a) => Mathf.FloorToInt(Mathf.Repeat(a, Tunnel.TwoPi) / Eighth) & 7;

        protected override void Draw(float dt)
        {
            if (Age < WarnTime) return;
            foreach ((Transform t, Vector3 from, Vector3 to, float late) in shells)
            {
                // They cross in the first instants of the strike, and go on by.
                float k = (Age - WarnTime - late) / 0.12f;
                t.gameObject.SetActive(k > 0f && k < 2f);
                Vector3 at = Vector3.LerpUnclamped(from, to, k);
                t.localPosition = at;
                t.localRotation = Quaternion.LookRotation(from - to);
                t.localScale = Vector3.one * Mathf.Clamp01(2f - k);
            }
        }

        protected override void OnStrike()
        {
            for (int i = 0; i < 8; i++)
                if ((shape >> i & 1) != 0) for (int k = 0; k < 2; k++) Effects.I.Burst(Tunnel.Ring((i + 0.25f + k * 0.5f) * Eighth), new Color(1f, 0.45f, 0.12f), 1.1f, 6, false);
        }
    }
}
