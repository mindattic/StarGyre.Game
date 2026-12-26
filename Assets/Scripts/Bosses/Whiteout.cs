using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Graft;

namespace StarGyre
{
    /// <summary>
    /// Stage 43: the ship that hunts under avalanches (RSG-T132). A long flat courier's hull, needle-bowed, on wings that were never built for it: three
    /// swept panels a side, folding at two hinges, armoured in overlapping plates with the ice grown over them. A sensor boom ahead, its engines on a
    /// jointed tail behind, grapples under it. It goes the colour of the air, and there is only its shadow, sliding round the ring after you; where
    /// the shadow stops, it dives. Then it has to brake, and for as long as it does the armour over its braking engines stands open.
    /// </summary>
    public sealed class Whiteout : KitBoss
    {
        static readonly Color Hot = new Color(1f, 0.16f, 0.07f), Burn = new Color(0.55f, 0.78f, 1f), White = new Color(0.5f, 0.55f, 0.62f), Iron = new Color(0.2f, 0.225f, 0.265f);
        static readonly Quaternion Upright = Quaternion.LookRotation(Vector3.up, Vector3.forward), Diving = Quaternion.LookRotation(Vector3.back, Vector3.up);
        const int BoomLinks = 4, TailLinks = 5;
        const float Inner = 3.2f, Outer = 3f;

        sealed class Wing { public Skeleton.Hinge Root, Fold, Tip; public readonly Skeleton.Hinge[] Trail = new Skeleton.Hinge[4]; }

        readonly Wing[] wings = new Wing[2];
        readonly Skeleton.Hinge[] doors = new Skeleton.Hinge[4];
        readonly Skeleton.Limb[] claws = new Skeleton.Limb[2];
        readonly Skeleton.Hinge[] fingers = new Skeleton.Hinge[6];
        readonly Skeleton.Beat sling = new Skeleton.Beat(0.5f, 0.14f, 0.2f, 0.6f);
        readonly List<MeshRenderer> coat = new List<MeshRenderer>();
        readonly List<Color> colours = new List<Color>(), glows = new List<Color>();
        Timed braked;
        Skeleton.Float keel;
        Skeleton.Chain boom, tail;
        readonly Transform[] jets = new Transform[4], mains = new Transform[2];
        Transform way, trunk, backlight, pulse;
        Material plate, pale, grey, dark, ice;
        enum Air { Hover, Brake, Hidden, Stoop }
        Air air = Air.Hover;
        float veil, shown = -1f, trim, folded;

        protected override float Uptime => 0.25f;
        protected override float Grade => 0.35f;
        protected override float BodyDepth => 2f;

        // ---------------------------------------------------------------- the ship

        /// <summary>Built nose to +z and deck up, then stood on its tail with its belly, and the engines that stop it, to you.</summary>
        protected override void Build()
        {
            Body.Radius = R * 0.5f;
            plate = Skins.Of(Surface.Plate, new Color(0.5f, 0.54f, 0.6f), 2.2f, 0.03f);
            pale = Skins.Of(Surface.Plate, new Color(0.42f, 0.465f, 0.53f), 1.7f, 0.03f);
            grey = Skins.Of(Surface.Plate, new Color(0.3f, 0.34f, 0.4f), 1.5f, 0.03f);
            dark = Skins.Of(Surface.Plate, new Color(0.085f, 0.095f, 0.115f), 1.2f, 0.02f);
            ice = Skins.Of(Surface.Ice, new Color(0.3f, 0.39f, 0.48f), 2.4f, 0.05f);
            backlight = Around.Backlight(Hull, new Color(0.2f, 0.4f, 0.8f), 0.28f, R * 3.4f);
            way = Pivot(Hull, "Way", Vector3.zero, Upright);
            trunk = Pivot(way, "Hull", Vector3.zero);
            BuildHull();
            BuildBrakes();
            BuildBoom();
            BuildTail();
            for (int i = 0; i < 2; i++) { BuildWing(i); BuildClaw(i); }
            Kitbash.Join(trunk, moving.ToArray());
            keel = Bones.Hang(trunk, 0.8f, 0.7f);
            keel.Breath = 0.1f; keel.Roll = 0.6f;
            Guard(braked = new Timed(3f), Core);
            foreach (MeshRenderer r in trunk.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_EmissionColor") || r.transform.IsChildOf(Core.T) || r.transform == pulse || r.GetComponentInParent<Exhaust>(true) != null) continue;
                coat.Add(r); colours.Add(r.sharedMaterial.GetColor("_BaseColor")); glows.Add(r.sharedMaterial.GetColor("_EmissionColor"));
            }
        }

        readonly List<Transform> moving = new List<Transform>();
        Transform Turns(Transform t) { moving.Add(t); return t; }

        /// <summary>One plate of armour: thick, square-shouldered, its free edge toward the tail and lifted off the next.</summary>
        static Mesh Slab(float w, float len, float thick) => Foundry.Hull($"white slab {w:0.00} {len:0.00}", Rib(-len * 0.56f, w * 0.82f, thick * 0.5f, thick * 0.12f, thick * 0.5f), Rib(-len * 0.44f, w, thick, thick * 0.25f, thick * 0.4f), Rib(len * 0.36f, w, thick * 0.8f, thick * 0.24f), Rib(len * 0.5f, w * 0.86f, thick * 0.3f, thick * 0.08f, -thick * 0.1f));

        void BuildHull()
        {
            Of("LightFox_Body", White).Fill(3.5f, 1.45f, 9.2f).Put(trunk, P(0f, 0f, 0.6f));
            Of("LightFox_CockpitCover", Iron).Fill(1.3f, 0.7f, 2.7f).Put(trunk, P(0f, 0.8f, 0.9f));
            Of("HyperFalcon_Vents", Iron).Fill(1.5f, 0.35f, 1.4f).Put(trunk, P(0f, 0.8f, -1.6f));
            for (int e = 0; e < 2; e++)
            {
                float s = e * 2 - 1;
                Of("LightFox_Engine2", White).Fill(0.95f, 1.1f, 4.4f).Mirror(s < 0f).Put(trunk, P(s * 1.45f, 0.05f, -1.7f));
                Of("LightFox_Wing_3", White).Fill(0.24f, 1.5f, 2.4f).Pivot(0f, -1f, 0f).Put(trunk, P(s * 0.95f, 0.55f, -2.7f), P(0f, 0f, s * -34f));
                // The yoke each wing hangs on: a box beam out of the hull with the pins showing.
                Bit(trunk, "Yoke", Foundry.Hull("white yoke", Rib(-1.7f, 0.7f, 0.5f, 0.14f), Rib(-1.1f, 1.05f, 0.8f, 0.2f), Rib(0.8f, 1.05f, 0.8f, 0.2f), Rib(1.5f, 0.5f, 0.45f, 0.12f)), grey, P(s * 1.05f, 0.24f, -0.15f));
                // Two braking jets under each wing root, canted out.
                for (int k = 0; k < 2; k++)
                {
                    Vector3 at = P(s * 1.95f, -0.36f, 1.1f - 2.3f * k);
                    Quaternion down = Quaternion.LookRotation(P(-s * 0.2f, 1f, 0f), Vector3.forward);
                    Of("StarSparrow_Thruster", Iron).Fill(0.72f, 0.72f, 0.7f).Put(trunk, at, down.eulerAngles);
                    jets[e * 2 + k] = Turns(Exhaust.Make(trunk, 0.26f, 1.5f, Burn, at + down * P(0f, 0f, -0.42f), down));
                }
                for (int k = 0; k < 2; k++) Of("LightFox_Weapon", Iron).Fill(0.3f, 0.3f, 2.6f).Put(trunk, P(s * (0.42f + 0.3f * k), -0.5f, 3f - 0.7f * k));
            }
            // Extra armour bolted along the belly, forward of the doors and aft of them, no two plates alike; and ice in the lee of it.
            float[] wide = { 0.95f, 1.35f, 1.6f, 1.25f }, long_ = { 1.25f, 0.95f, 1.15f, 0.8f }, z = { 2.75f, 2.05f, -1.35f, -2.3f };
            for (int k = 0; k < 4; k++)
            {
                Bit(trunk, "Belly Armour", Slab(wide[k], long_[k], 0.18f), k % 3 == 0 ? pale : plate, P(0.05f * (k % 2 * 2 - 1), -0.7f + 0.04f * k, z[k]), P(4f, 0f, 180f));
                Bit(trunk, "Rime", Stones.Mesh(0.3f, 1, 0.3f, k), ice, P(wide[k] * (k % 2 - 0.5f), -0.72f, z[k] - long_[k] * 0.5f), P(k * 40f, 0f, k * 70f)).localScale = P(1.5f, 0.4f, 0.8f);
            }
        }

        /// <summary>What stops it. Two short engines side by side fire straight out of the belly, and the feed between them is bare; four slabs of armour shut over the lot.</summary>
        void BuildBrakes()
        {
            Transform seat = Turns(Pivot(trunk, "Brake Seat", P(0f, -0.72f, 0.45f), Quaternion.LookRotation(Vector3.up, Vector3.forward)));       // its -z is down, out of the belly
            Bit(seat, "Bay", Foundry.Hull("white brake bay", Rib(-0.02f, 2.3f, 1.9f, 0.3f), Rib(0.3f, 2.2f, 1.8f, 0.3f)), dark);
            for (int e = -1; e <= 1; e += 2)
            {
                // The well they stand in: four walls out of the belly, that the doors shut down on.
                Bit(seat, "Side Wall", MeshKit.Box(P(0.14f, 2.16f, 0.36f)), grey, P(e * 1.24f, 0f, -0.1f));
                Bit(seat, "End Wall", Foundry.Hull("white end wall", Rib(-0.32f, 2.36f, 0.12f, 0.03f), Rib(0.1f, 2.5f, 0.24f, 0.06f)), grey, P(0f, e * 1.07f, 0f));
                Of("Cylinderical_CoreShort", Iron).Fill(0.86f, 0.86f, 0.4f).Put(seat, P(e * 0.68f, 0f, -0.06f), P(0f, 180f, 0f));
                Bit(seat, "Throat", Shipwright.Turned("white throat", 16, -0.3f, 0.33f, -0.3f, 0.42f, -0.12f, 0.3f, 0f, 0.42f), grey, P(e * 0.68f, 0f, 0f));
                for (int k = -1; k <= 1; k += 2) Bit(seat, "Line", Foundry.Rod($"white brake line{e}{k}", 6, 0.07f, 0.07f, P(e * 0.2f, k * 0.42f, -0.1f), P(e * 0.45f, k * 0.62f, -0.26f), P(e * 0.72f, k * 0.44f, -0.18f)), grey);
            }
            Kitbash.Join(seat);
            Heart("Braking Reactor", 100, Hot, 0.24f, -1.2f);
            Ride(Core, seat);
            // The feed: a column of fuel cells standing between the engines, and a ring of them round each throat.
            for (int k = 0; k < 5; k++) Lamp(Core.T, MeshKit.Box(P(0.34f, 0.22f, 0.24f)), P(0f, (k - 2) * 0.31f, -0.2f));
            for (int k = 0; k < 10; k++) Lamp(Core.T, MeshKit.Box(P(0.1f, 0.13f, 0.12f)), P(k < 5 ? 0.68f : -0.68f, 0f, -0.2f) + Around.At(k * 1.257f + 0.3f, 0.5f));
            pulse = MeshKit.Child(seat, "Pulse", Look.HaloCard, Look.Halo(Hot, 0.45f), P(0f, 0f, -0.9f), Vector3.zero, 4f).transform;
            for (int k = 0; k < 4; k++)
            {
                float s = k % 2 * 2 - 1, deep = k < 2 ? 1.16f : 0.94f;
                Transform h = Turns(Pivot(trunk, "Brake Door", P(s * 1.24f, -1.02f, k < 2 ? 0.94f : -0.12f), Quaternion.LookRotation(Vector3.forward, Vector3.down)));
                // Seen from underneath, the hinge is outboard: the door reaches in to the middle line.
                Bit(h, "Door", Foundry.Hull("white brake door" + (k < 2), Rib(-deep * 0.5f, 1.1f, 0.14f, 0.04f), Rib(-deep * 0.4f, 1.22f, 0.24f, 0.07f), Rib(deep * 0.4f, 1.22f, 0.24f, 0.07f), Rib(deep * 0.5f, 1.1f, 0.14f, 0.04f)), k == 1 || k == 2 ? pale : plate, P(s * 0.62f, 0.16f, 0f));
                Bit(h, "Rib", Foundry.Hull("white door rib" + (k < 2), Rib(-deep * 0.36f, 0.16f, 0.14f, 0.03f), Rib(deep * 0.36f, 0.16f, 0.14f, 0.03f)), grey, P(s * (0.34f + 0.36f * (k / 2)), 0.32f, 0f));
                Bit(h, "Pin", Shipwright.Turned("white door pin" + (k < 2), 8, -deep * 0.46f, 0f, -deep * 0.46f, 0.12f, deep * 0.46f, 0.12f, deep * 0.46f, 0f), dark, P(0f, 0.1f, 0f));
                Kitbash.Join(h);
                doors[k] = Bones.Bend(h, Vector3.forward * s, -2f, 112f, 2.2f, 0.7f);
            }
        }

        /// <summary>Out of the bow, four lengths of lattice on pins, and at the end of them a flat array and its whips. It folds back over the hull when it dives.</summary>
        void BuildBoom()
        {
            var links = new Transform[BoomLinks];
            Transform on = trunk;
            const float len = 0.62f;
            for (int i = 0; i < BoomLinks; i++)
            {
                Transform l = links[i] = Pivot(on, "Boom", i == 0 ? P(0f, 0.05f, 4.7f) : P(0f, 0f, len));
                if (i == 0) Turns(l);
                float w = 0.2f - 0.025f * i;
                for (int s = -1; s <= 1; s += 2)
                {
                    Bit(l, "Chord", Foundry.Rod($"white boom chord{i}{s}", 5, 0.05f, 0.045f, P(s * w, -0.05f, 0f), P(s * (w - 0.02f), -0.05f, len)), grey);
                    Bit(l, "Lace", Foundry.Rod($"white boom lace{i}{s}", 4, 0.03f, 0.03f, P(s * w, -0.05f, 0.04f), P(0f, 0.14f, len * 0.5f), P(s * w, -0.05f, len - 0.04f)), dark);
                }
                Bit(l, "Pin", Shipwright.Turned("white boom pin" + i, 10, -w - 0.09f, 0f, -w - 0.09f, 0.12f, w + 0.09f, 0.12f, w + 0.09f, 0f), dark, Vector3.zero, P(0f, 90f, 0f));
                on = l;
            }
            Transform array = Pivot(on, "Array", P(0f, 0f, len));
            Of("CraizanStar_Detector", Iron).Fill(0.5f, 0.24f, 1.5f).Put(array, P(0f, 0f, 0.55f));
            for (int k = 0; k < 3; k++) Bit(array, "Whip", Foundry.Rod("white whip" + k, 4, 0.028f, 0.008f, P((k - 1) * 0.2f, 0.06f, 0.1f), P((k - 1) * 0.34f, 0.14f, 0.9f + 0.3f * k), P((k - 1) * 0.42f, 0.12f, 1.7f + 0.35f * k)), grey);
            for (int i = 0; i < BoomLinks; i++) if (i + 1 < BoomLinks) Kitbash.Join(links[i], links[i + 1]); else Kitbash.Join(links[i]);
            boom = Bones.String(links, 2.3f, 0.85f, 0.05f);
        }

        /// <summary>The engines are at the end of five armoured joints, so that it can throw them under itself. Two bells, one above the other's shoulder.</summary>
        void BuildTail()
        {
            var links = new Transform[TailLinks];
            Transform on = trunk;
            const float len = 0.8f;
            for (int i = 0; i < TailLinks; i++)
            {
                Transform l = links[i] = i == 0 ? Turns(Pivot(on, "Tail", P(0f, 0f, -3.7f), Quaternion.LookRotation(Vector3.back, Vector3.up))) : Pivot(on, "Tail", P(0f, 0f, len));
                float w = 1f - 0.07f * i;
                Of("Cylinderical_Connector", Iron).Fill(0.8f * w, 0.7f * w, 0.4f).Put(l, P(0f, 0f, 0.06f));
                Bit(l, "Case", Foundry.Hull("white tail case" + i, Rib(0.2f, 0.9f * w, 0.66f * w, 0.18f), Rib(0.32f, 1.15f * w, 0.82f * w, 0.22f), Rib(0.66f, 1.1f * w, 0.78f * w, 0.22f), Rib(0.76f, 0.8f * w, 0.58f * w, 0.16f)), i % 2 == 0 ? plate : pale);
                for (int s = -1; s <= 1; s += 2) Bit(l, "Hose", Foundry.Rod($"white tail hose{i}{s}", 6, 0.065f, 0.065f, P(s * 0.34f * w, -0.36f * w, -0.1f), P(s * 0.46f * w, -0.44f * w, 0.4f), P(s * 0.34f * w, -0.36f * w, 0.88f)), dark);
                on = l;
            }
            Transform end = on;
            for (int e = 0; e < 2; e++)
            {
                float s = e * 2 - 1;
                Of("LightFox_Engine1", White).Fill(0.82f, 0.82f, 2.3f).Put(end, P(s * 0.46f, 0f, 1.45f), P(0f, 180f, 0f));
                Bit(end, "Fin", Foundry.Hull("white tail fin", Rib(0f, 0.12f, 1.2f, 0.04f), Rib(1.1f, 0.14f, 1f, 0.05f, 0.2f), Rib(1.7f, 0.06f, 0.6f, 0.02f, 0.35f)), pale, P(s * 1f, 0f, 0.7f), P(0f, 0f, s * -62f));
                mains[e] = Exhaust.Make(end, 0.32f, 2.4f, Burn, P(s * 0.46f, 0f, 2.55f), Quaternion.Euler(0f, 180f, 0f));
            }
            for (int i = 0; i < TailLinks; i++) if (i + 1 < TailLinks) Kitbash.Join(links[i], links[i + 1]); else Kitbash.Join(links[i], mains);
            tail = Bones.String(links, 1.5f, 0.85f, 0.06f);
        }

        /// <summary>A wing in three swept panels with a hinge between each, raked back until the tip is level with the tail. Four air brakes on its trailing edge, a lance under it.</summary>
        void BuildWing(int i)
        {
            float s = i == 0 ? -1f : 1f;
            var w = wings[i] = new Wing();
            Transform root = Turns(Pivot(trunk, "Wing", P(s * 1.5f, 0.32f, 0f))), outer = Pivot(root, "Outer Wing", P(s * Inner, 0f, 0f)), tip = Pivot(outer, "Wing Tip", P(s * Outer, 0f, 0f));
            Panel(root, s, Inner, 1.75f, -0.2f, -1.75f, -2.75f, new[] { 3, 4, 3 }, 0.26f, "a");
            Panel(outer, s, Outer, -0.2f, -2.2f, -2.75f, -3.85f, new[] { 3, 3, 4 }, 0.19f, "b");
            Panel(tip, s, 1.5f, -2.2f, -3.7f, -3.85f, -4.7f, new[] { 2, 2 }, 0.12f, "c");
            var trails = new Transform[4];
            for (int k = 0; k < 4; k++)
            {
                bool near = k < 2;
                float u = k % 2 == 0 ? 0.27f : 0.74f, long_ = near ? Inner : Outer, b0 = near ? -1.75f : -2.75f, b1 = near ? -2.75f : -3.85f, width = long_ * (k % 2 == 0 ? 0.46f : 0.4f);
                Transform t = trails[k] = Pivot(near ? root : outer, "Air Brake", P(s * u * long_, 0f, Mathf.Lerp(b0, b1, u)), Quaternion.Euler(0f, s * Mathf.Atan2(b0 - b1, long_) * Mathf.Rad2Deg, 0f));
                Bit(t, "Flap", Foundry.Hull($"white flap{k}", Rib(0.08f, width, 0.16f, 0.05f), Rib(-0.6f, width, 0.12f, 0.04f), Rib(-0.86f - 0.12f * (k % 3), width * 0.9f, 0.05f, 0.01f)), k % 2 == 0 ? grey : pale);
                for (int n = -1; n <= 1; n += 2) Bit(t, "Horn", Foundry.Hull("white flap horn", Rib(0.12f, 0.09f, 0.3f, 0.03f, -0.1f), Rib(-0.45f, 0.06f, 0.1f, 0.02f, -0.06f)), dark, P(n * width * 0.3f, 0f, 0f));
                Kitbash.Join(t);
                w.Trail[k] = Bones.Bend(t, Vector3.right, -62f, 34f, 2.4f, 0.65f);
            }
            // Hinges are where it folds, and look it: a barrel fore and aft along the joint, in three knuckles.
            Knuckles(outer, -0.45f, -2.6f, 0.21f); Knuckles(tip, -2.35f, -3.75f, 0.15f);
            Of("LightFox_Weapon", Iron).Fill(0.46f, 0.46f, 3.6f).Put(outer, P(s * 2.25f, -0.4f, -1.2f));
            Bit(outer, "Pylon", Foundry.Hull("white pylon", Rib(-0.6f, 0.14f, 0.4f, 0.04f), Rib(0.4f, 0.16f, 0.4f, 0.05f)), dark, P(s * 2.25f, -0.2f, -2.1f));
            Kitbash.Join(tip); Kitbash.Join(outer, tip, trails[2], trails[3]); Kitbash.Join(root, outer, trails[0], trails[1]);
            // Up is positive on both sides.
            w.Root = Bones.Bend(root, Vector3.forward * s, -48f, 82f, 1.5f, 0.8f);
            w.Fold = Bones.Bend(outer, Vector3.forward * s, -165f, 40f, 1.7f, 0.75f);
            w.Tip = Bones.Bend(tip, Vector3.forward * s, -60f, 50f, 2.1f, 0.7f);
        }

        void Knuckles(Transform on, float front, float back, float r)
        {
            float each = (front - back) / 3f;
            for (int k = 0; k < 3; k++) Bit(on, "Knuckle", Shipwright.Turned($"white knuckle {each:0.00} {r}", 10, -each * 0.47f, 0f, -each * 0.47f, r * 0.8f, -each * 0.4f, r, each * 0.4f, r, each * 0.47f, r * 0.8f, each * 0.47f, 0f), k == 1 ? grey : dark, P(0f, 0f, front - each * (k + 0.5f)));
        }

        /// <summary>
        /// One panel: a spar along the leading edge, a dark deck, and on both faces ranks of plates lying one over the next, square to the sweep and
        /// all of different widths. Ice has built up on the leading edge and hangs from the plates' lee.
        /// </summary>
        void Panel(Transform on, float s, float span, float front0, float front1, float back0, float back1, int[] ranks, float spar, string key)
        {
            Vector3 At(float u, float v, float y) => P(s * u * span, y, Mathf.Lerp(Mathf.Lerp(front0, front1, u), Mathf.Lerp(back0, back1, u), v));
            float rake = Mathf.Atan2(front0 - front1, span) * Mathf.Rad2Deg, across = span / Mathf.Cos(rake * Mathf.Deg2Rad);
            Bit(on, "Spar", Foundry.Rod($"white spar{key}{s}", 8, spar * 1.1f, spar * 0.85f, At(0f, 0.03f, 0f), At(0.5f, 0.03f, 0f), At(1f, 0.03f, 0f)), grey);
            Bit(on, "Deck", Foundry.Sheet($"white deck{key}{s}", 3, 3, (u, v) => At(u, v, -0.05f), (u, v) => 0.1f), dark);
            for (int row = 0; row < ranks.Length; row++)
            {
                int n = ranks[row];
                float total = 0f, u = 0f, v = (row + 0.62f) / (ranks.Length + 0.35f);
                var share = new float[n];
                for (int k = 0; k < n; k++) total += share[k] = 0.6f + 0.9f * Forms.Hash(k * 3 + row * 11, key[0]);
                for (int k = 0; k < n; k++)
                {
                    float wide = share[k] / total, mid = u + wide * 0.5f, h = Forms.Hash(k + row * 7, key[0] + 5);
                    u += wide;
                    float chord = Mathf.Abs(At(mid, 1f, 0f).z - At(mid, 0f, 0f).z), len = chord * (1.25f + 0.35f * h) / ranks.Length * Mathf.Cos(rake * Mathf.Deg2Rad);
                    Mesh m = Slab(wide * across * 0.97f, len, 0.13f + 0.05f * h);
                    Material coat_ = h < 0.18f ? grey : h < 0.5f ? pale : plate;
                    Bit(on, "Slab", m, coat_, At(mid, v, 0.14f), P(-3f, s * rake * 0.85f, 0f));
                    Bit(on, "Under Slab", m, coat_, At(mid, v, -0.14f), P(3f, s * rake * 0.85f, 180f));
                    if (h > 0.62f) Bit(on, "Lee Ice", Stones.Mesh(0.2f, 1, 0.34f, k), ice, At(mid, Mathf.Min(0.97f, v + 0.5f / ranks.Length), -0.2f), P(0f, s * rake, 0f)).localScale = P(wide * across * 1.5f, 0.7f, 1.1f);
                }
            }
            // Rime: a broken, lumpy edge grown forward into the wind.
            for (int k = 0; k < 7; k++) { float h = Forms.Hash(k, key[0] + 9); Bit(on, "Rime", Stones.Mesh(0.17f + 0.13f * h, 1, 0.36f, k % 5), ice, At((k + 0.5f) / 7f, -0.02f, 0.04f * (k % 3 - 1)), P(k * 50f, s * rake, 0f)).localScale = P(1.7f, 0.8f, 1.1f); }
        }

        /// <summary>Under its stern two landing grapples: a ram for a thigh, a box arm, three steel fingers.</summary>
        void BuildClaw(int i)
        {
            float s = i == 0 ? -1f : 1f;
            Transform upper = Turns(Pivot(trunk, "Grapple", P(s * 0.75f, -0.45f, -1.9f))), lower = Pivot(upper, "Fore Arm", P(0f, 0f, 1.25f)), hand = Pivot(lower, "Hand", P(0f, 0f, 1.35f));
            Of("Cylinderical_Joint", Iron).Fill(0.6f, 0.6f, 0.6f).Put(upper);
            Bit(upper, "Arm", Foundry.Hull("white grapple arm", Rib(0.1f, 0.34f, 0.4f, 0.09f), Rib(0.35f, 0.46f, 0.52f, 0.12f), Rib(1f, 0.38f, 0.42f, 0.1f), Rib(1.2f, 0.28f, 0.3f, 0.08f)), pale);
            for (int e = -1; e <= 1; e += 2) Bit(upper, "Ram", Shipwright.Turned("white grapple ram", 8, 0.1f, 0f, 0.1f, 0.075f, 0.7f, 0.075f, 0.7f, 0.04f, 1.2f, 0.04f, 1.2f, 0f), dark, P(e * 0.27f, 0.1f, 0f));
            Of("Cylinderical_Joint", Iron).Fill(0.46f, 0.46f, 0.46f).Put(lower);
            Bit(lower, "Arm", Foundry.Hull("white grapple forearm", Rib(0.1f, 0.26f, 0.3f, 0.07f), Rib(0.4f, 0.36f, 0.4f, 0.1f), Rib(1.05f, 0.28f, 0.3f, 0.08f), Rib(1.3f, 0.2f, 0.2f, 0.05f)), grey);
            Bit(hand, "Palm", Shipwright.Turned("white grapple palm", 10, -0.12f, 0f, -0.12f, 0.2f, 0f, 0.27f, 0.14f, 0.24f, 0.18f, 0f), dark);
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.094f + Mathf.PI * 0.5f;
                Transform t = Pivot(hand, "Finger", Around.At(a, 0.2f, 0.08f), Quaternion.LookRotation(Vector3.forward, Around.At(a, 1f)));
                Bit(t, "Finger", Foundry.Hull("white finger", Rib(-0.06f, 0.18f, 0.16f, 0.04f), Rib(0.42f, 0.16f, 0.15f, 0.04f, 0.14f), Rib(0.5f, 0.15f, 0.14f, 0.04f, 0.13f), Rib(0.92f, 0.05f, 0.05f, 0.01f, -0.16f)), grey);
                Kitbash.Join(t);
                fingers[i * 3 + k] = Bones.Bend(t, Vector3.right, -50f, 30f, 3f, 0.7f);
            }
            Kitbash.Join(hand, fingers[i * 3].T, fingers[i * 3 + 1].T, fingers[i * 3 + 2].T); Kitbash.Join(lower, hand); Kitbash.Join(upper, lower);
            claws[i] = Bones.Arm(upper, lower, hand, 1.8f, 0.8f);
            claws[i].Elbow = P(s * 0.4f, 0.3f, -1f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            yield return Vanish();
            for (int n = 0; n < (Halved ? 2 : 1); n++) yield return Stoop(n == 0 ? 2.6f : 1.7f);
            yield return Brake(Halved ? 3.4f : 3.7f);
            yield return Volley();
            yield return Wait(0.3f);
        }

        /// <summary>Its engines go out, its plates take the colour of the air, and there is nothing there.</summary>
        IEnumerator Vanish()
        {
            foreach (Transform m in mains) m.gameObject.SetActive(false);
            yield return Wait(0.35f);
            air = Air.Hidden;
            Effects.I.Sparkle(CentrePos, Floe.Powder, 26, 5f);
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 0.4f);
            yield return Glide(1f, BodyAngle, 0f, Z + 9f);
        }

        /// <summary>The shadow comes round the ring after you, and stops. That is where it strikes, a moment later.</summary>
        IEnumerator Stoop(float hunt)
        {
            StoopShadow s = StoopShadow.Cast(G, G.Player.Angle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(1.7f, 2.6f), hunt, Halved ? 2.7f : 2.3f);
            while (s != null && !s.Dead && !s.Settled) yield return null;
            if (s == null || State != St.Fight) yield break;
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.7f);
            air = Air.Stoop;
            yield return Charge(s.Angle, 1f, 0.85f, 0.75f);
            air = Air.Hidden;
        }

        /// <summary>It comes in out of the haze with everything it has thrown open to stop itself; then it swings its wings and slings the ice off them.</summary>
        IEnumerator Brake(float seconds)
        {
            air = Air.Brake;
            AudioHub.I.Play(Sfx.Ice, 0.8f, 0.8f);
            Effects.I.Sparkle(CentrePos, Floe.Powder, 30, 6f);
            keel.Kick(P(0f, 0f, 3f), P(-26f, 0f, 0f));
            Juice.I.Shake(0.2f);
            braked.Show(seconds);
            yield return Wait(seconds * 0.42f);
            for (int n = 0; n < (Halved ? 3 : 2); n++)
            {
                int i = n % 2;
                G.Shots.FireEnemy(wings[i].Tip.T.position, G.Player.Angle + (i == 0 ? 0.4f : -0.4f), 13f, 1f);
                yield return Wait(0.45f);
            }
            yield return Wait(Mathf.Max(0f, seconds * 0.58f - 0.45f * (Halved ? 3 : 2)));
            braked.Hide();
            air = Air.Hover;
        }

        IEnumerator Volley()
        {
            // Both wings back, held, and a crown of snow driven off them: open at one place near you.
            sling.Go();
            Hazard gust = Wave(Floe.Powder, 0.85f, 0.65f, 0.46f, G.Player.Angle + (Random.value < 0.5f ? -0.9f : 0.9f), G.Player.Angle + Mathf.PI);
            yield return Until(gust);
            if (!Halved) yield break;
            sling.Go();
            yield return RingVolley(14, 64f, 12f);
        }

        /// <summary>Half gone: plates are off one wing, and a grapple hangs.</summary>
        protected override void OnHalved()
        {
            Bones.Shed(wings[1].Trail[1].T, P(2f, -2f, -4f));
            Bones.Shed(wings[1].Trail[2].T, P(3f, 1f, -5f));
            claws[1].Limp = true;
            Effects.I.Debris(wings[1].Fold.T.position, Floe.Powder, 14, 2.4f);
            keel.Kick(P(-2f, 0f, 1f), P(0f, 0f, -50f));
        }

        protected override void OnHurt(float share) { foreach (Skeleton.Hinge d in doors) d.Kick(70f); }

        /// <summary>In the stoop its wings are shut together above it: narrow across the ring, and tall toward the middle.</summary>
        protected internal override bool Touches(Vector2 at, float hull)
        {
            Vector3 c = CentrePos;
            Vector2 d = at - new Vector2(c.x, c.y), q = Lastlight.Turned(d, -(BodyAngle + Mathf.PI * 0.5f));
            return Mathf.Abs(q.x) < 2.7f + hull && q.y > -1.6f - hull && q.y < 3.9f + hull;
        }

        protected override void Pose(float dt)
        {
            CoreOpen = State == St.Fight && braked.Open(Core);
            Around.Fade(backlight, CurrentZ - Z);
            pulse.gameObject.SetActive(CoreOpen);
            if (CoreOpen) pulse.localScale = Vector3.one * (3.6f + 1f * Breath(FightTime, 0.7f));
            // White on white, until it is nearly on you.
            float want = air == Air.Hidden || (air == Air.Stoop && CurrentZ > Z - 1f) ? 1f : 0f;
            veil = Mathf.MoveTowards(veil, want, dt * (want > veil ? 1.3f : 3.4f));
            Wear();
            backlight.gameObject.SetActive(veil < 0.5f);
            if (State == St.Dying) return;
            sling.Tick(dt);

            bool dives = air == Air.Stoop;
            folded = Mathf.MoveTowards(folded, dives ? 1f : 0f, dt * (dives ? 1.7f : 2.4f));
            float e = Tunnel.EaseInOut(folded);
            Spin = Mathf.LerpAngle(Spin * Mathf.Rad2Deg, dives ? BodyAngle * Mathf.Rad2Deg + 90f : 0f, 1f - Mathf.Exp(-dt * 7f)) * Mathf.Deg2Rad;
            way.localRotation = Quaternion.Slerp(Upright, Diving, e);
            way.localPosition = P(0f, 0f, CurrentZ < 0f ? CurrentZ * 1.1f : 0f);

            // It is flown, not flapped: held still, and trimmed now and then on the hinges.
            float brake = air == Air.Brake ? 1f : 0f, buffet = brake * (Mathf.PerlinNoise(FightTime * 5f, 0.3f) - 0.5f);
            trim = Mathf.MoveTowards(trim, Mathf.Floor(FightTime / 2.7f) % 2f < 1f ? 1f : -1f, dt * 1.8f);
            for (int i = 0; i < 2; i++)
            {
                Wing w = wings[i];
                float s = i == 0 ? -1f : 1f;
                // At rest they droop at both hinges like a drawn bow; braking they are thrown out flat and cupped, and shake.
                float up = Mathf.Lerp(12f + 2.5f * trim * s, -9f + 5f * buffet, brake), fold = Mathf.Lerp(-27f + 3f * trim, -8f + 7f * buffet, brake), end = Mathf.Lerp(-22f, 16f + 8f * buffet, brake);
                up = sling.Mix(up, 38f, -40f); fold = sling.Mix(fold, 20f, -34f);
                w.Root.Aim = Mathf.Lerp(up, 78f, e);
                w.Fold.Aim = Mathf.Lerp(fold, -160f, e);
                w.Tip.Aim = Mathf.Lerp(end, -14f, e);
                for (int k = 0; k < 4; k++) w.Trail[k].Aim = Mathf.Lerp(brake > 0f ? (k % 2 == 0 ? -58f : 32f) + 10f * buffet : 6f * trim * (k % 2 == 0 ? s : -s), 0f, e);
                claws[i].Reach = air == Air.Brake ? P(s * 1.3f, -2.4f, -1.6f) : dives ? P(s * 0.75f, -0.95f, -3.6f) : P(s * 0.95f, -1.2f, -3.7f);
                for (int k = 0; k < 3; k++) fingers[i * 3 + k].Aim = air == Air.Brake ? -42f : 14f;
            }
            for (int k = 0; k < 4; k++) doors[k].Aim = CoreOpen ? 104f - 8f * (k / 2) : 0f;
            foreach (Transform j in jets) if (j.gameObject.activeSelf != brake > 0f) j.gameObject.SetActive(brake > 0f);
            bool drives = veil < 0.5f && air != Air.Hidden;
            foreach (Transform m in mains) if (m.gameObject.activeSelf != drives) m.gameObject.SetActive(drives);
            // The array is swung round to you, whatever the rest of it is doing; for the dive it is folded back over the deck.
            Vector3 to = PlayerReady ? (Vector3)((Vector2)G.Player.Position - (Vector2)CentrePos) / Tunnel.RingRadius : Vector3.zero;
            boom.Bend = P(Mathf.Lerp(38f - 16f * to.y, -168f, e), 20f * to.x * (1f - e), 0f);
            // Braking, it throws its engines out under it.
            tail.Bend = P(Mathf.Lerp(air == Air.Brake ? 54f : 10f + 3f * trim, 0f, e), 0f, 0f);
            keel.Lean = P(Mathf.Lerp(air == Air.Brake ? -12f : 14f, 0f, e), 0f, 0f);
            keel.Shift = P(0f, 0f, 0f);
            if (dives && CurrentZ < Z - 2f && Random.value < dt * 40f) Effects.I.Sparkle(trunk.position + Random.insideUnitSphere * 2f, Floe.Powder, 3, 2f);
        }

        /// <summary>What it is lit by goes out, and what is left is the colour of the air.</summary>
        void Wear()
        {
            if (Mathf.Abs(veil - shown) < 0.004f) return;
            shown = veil;
            Color air = Railscape.I != null ? Railscape.I.CurrentTheme.Fog : new Color(0.43f, 0.53f, 0.66f);
            for (int i = 0; i < coat.Count; i++)
            {
                if (coat[i] == null) continue;
                Color c = Color.Lerp(colours[i], Color.black, veil), g = Color.Lerp(glows[i], air, veil);
                c.a = colours[i].a;
                Look.Fade(coat[i], c, g, veil > 0.004f ? 0.999f : 1f);
            }
        }

        /// <summary>It hangs a moment on what way it has left. One engine goes out, then the other; and it goes down slowly, whitening as it falls, into the
        /// snow it was painted like.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            braked.Hide();
            Core.T.gameObject.SetActive(false);
            pulse.gameObject.SetActive(false);
            float a0 = BodyAngle, o0 = BodyOut, z0 = CurrentZ, spin0 = Spin;
            Quaternion q0 = way.localRotation;
            keel.Lean = P(-10f, 0f, 0f);
            foreach (Wing w in wings) { w.Root.Aim = 14f; w.Fold.Aim = -8f; w.Tip.Aim = 10f; }
            foreach (Skeleton.Hinge h in doors) h.Aim = 24f;
            foreach (Transform j in jets) j.gameObject.SetActive(false);
            foreach (Transform m in mains) m.gameObject.SetActive(true);
            tail.Bend = P(30f, 0f, 0f);
            boom.Bend = P(30f, 0f, 0f);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 1.2f);
                BodyAngle = a0; BodyOut = Mathf.Lerp(o0, 0f, e); CurrentZ = Mathf.Lerp(z0, Z - 3f, e);
                Spin = spin0 + Tunnel.Delta(spin0, 0f) * e;
                way.localRotation = Quaternion.Slerp(q0, Upright, e);
                veil = Mathf.MoveTowards(veil, 0f, Time.deltaTime * 2f);
                yield return null;
            }
            yield return Wait(0.5f);
            mains[0].gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.Ping, 0.4f, 0.45f);
            keel.Lean = P(-6f, 0f, 9f);
            boom.Bend = P(56f, 10f, 0f);
            yield return Wait(0.9f);
            mains[1].gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.Ping, 0.35f, 0.35f);
            yield return Wait(0.6f);
            foreach (Wing w in wings)
            {
                w.Root.Limp = w.Fold.Limp = w.Tip.Limp = true;
                w.Root.Droop = 58f; w.Fold.Droop = 24f; w.Tip.Droop = 20f;       // the air it falls through lifts them
                foreach (Skeleton.Hinge h in w.Trail) if (h.T != null) { h.Limp = true; h.Droop = 20f; }
            }
            foreach (Skeleton.Limb l in claws) l.Limp = true;
            boom.Bend = P(96f, 24f, 0f);
            tail.Bend = P(-28f, 14f, 0f);
            AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.3f);
            Vector3 from = way.localPosition;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                float e = t / 3f;
                way.localPosition = from + P(1.6f * Mathf.Sin(t * 1.3f) * e, -26f * e * e, 14f * e * e);
                way.localRotation = Quaternion.Euler(-30f * e, 0f, 18f * Mathf.Sin(t * 1.1f) * e) * Upright;
                veil = Tunnel.EaseInOut(Mathf.Clamp01(e * 1.3f - 0.3f));
                if (Random.value < Time.deltaTime * 40f) Effects.I.Sparkle(CentrePos + (Vector3)Random.insideUnitCircle * 8f + Vector3.up * 4f, Floe.Powder, 3, 1.4f);
                yield return null;
            }
            // It meets the slope out of sight, and the snow goes up and comes down again.
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.4f);
            Juice.I.Shake(0.4f);
            for (int k = 0; k < 14; k++) Effects.I.Sparkle(CentrePos + P(Random.Range(-10f, 10f), Random.Range(-12f, -5f), Random.Range(4f, 18f)), Floe.Powder, 12, 5f);
            HideAll();
            yield return Wait(1.1f);
        }
    }

    /// <summary>
    /// The shadow of something you can't see (RSG-T132), on the ring where the light through the blowing snow would put it. It circles after you, no
    /// faster than you can fly, then stops, darkens and draws in to the size of what is coming. Harmless itself: the stoop follows it.
    /// </summary>
    public sealed class StoopShadow : Standing
    {
        const float Held = 1.7f;
        float rate, hunt, speed;
        Transform shape;
        MeshRenderer dark, soft, mark;

        public float Angle { get; private set; }
        public bool Settled => Age >= hunt;

        public static StoopShadow Cast(Game g, float from, float hunt, float rate)
        {
            StoopShadow s = New<StoopShadow>(g.HazardRoot, "Shadow", hunt, Held, false);
            s.Angle = Tunnel.Wrap(from); s.hunt = hunt; s.rate = rate;
            s.shape = new GameObject("Shape").transform;
            s.shape.SetParent(s.transform, false);
            s.soft = MeshKit.Child(s.shape, "Soft", Outline(1.22f), Brine.Veil(new Color(0.03f, 0.06f, 0.14f, 0.3f)), new Vector3(0f, 0f, 0.5f), Vector3.zero).GetComponent<MeshRenderer>();
            s.dark = MeshKit.Child(s.shape, "Dark", Outline(1f), Brine.Veil(new Color(0.02f, 0.04f, 0.1f, 0.5f)), new Vector3(0f, 0f, 0.44f), Vector3.zero).GetComponent<MeshRenderer>();
            s.mark = Mark(s.transform, 0f, 0.3f);
            s.Draw(0f);
            g.AddHazard(s);
            return s;
        }

        /// <summary>A needle of a hull, two raked wings and the engines on their tail, seen from below.</summary>
        static Mesh Outline(float grown) => MeshKit.Keep("stoop shadow " + grown, () =>
        {
            var p = new[] { new Vector2(0f, 3.4f), new Vector2(0.1f, 2.5f), new Vector2(0.32f, 1.5f), new Vector2(0.72f, 0.75f), new Vector2(1.25f, 0.45f), new Vector2(3.5f, -1.35f), new Vector2(3.6f, -1.8f), new Vector2(2.3f, -1.85f), new Vector2(0.85f, -1.9f), new Vector2(0.3f, -1.95f), new Vector2(0.28f, -2.6f), new Vector2(0.55f, -2.65f), new Vector2(0.5f, -3.4f), new Vector2(0f, -3.45f) };
            var k = new MeshKit();
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i + 1 < p.Length; i++)
                {
                    Vector3 a = new Vector3(p[i].x * s, p[i].y, 0f) * grown, b = new Vector3(p[i + 1].x * s, p[i + 1].y, 0f) * grown, c = new Vector3(0f, a.y, 0f), d = new Vector3(0f, b.y, 0f);
                    k.Quad(c, a, b, d, Vector3.back);
                }
            return k.Build("stoop shadow");
        });

        protected override bool Covers(Vector2 p, float hull, float at) => false;

        protected override void Draw(float dt)
        {
            if (Game.I == null) return;
            if (!Settled)
            {
                // It turns with weight: it can be led, and it can be made to overrun.
                float off = Tunnel.Delta(Angle, Game.I.Player.Angle), to = Mathf.Clamp(off * 3f, -rate, rate) * Mathf.Clamp01((hunt - Age) / 0.3f);
                speed = Mathf.MoveTowards(speed, to, dt * 7f);
                Angle = Tunnel.Wrap(Angle + speed * dt);
            }
            float set = Mathf.Clamp01((Age - hunt) / 0.5f), here = Mathf.Clamp01(Age / 0.6f) * (1f - Mathf.Clamp01((Age - hunt - 1.35f) / 0.25f));
            shape.localPosition = Brine.At(Angle, Tunnel.RingRadius);
            // It flies nose first along the ring, and when it stops it turns in toward the middle.
            float lean = Mathf.Clamp(speed / Mathf.Max(0.1f, rate), -1f, 1f) * 90f;
            shape.localRotation = Quaternion.Euler(0f, 0f, Angle * Mathf.Rad2Deg + 90f + lean);
            shape.localScale = Vector3.one * Mathf.Lerp(1.05f, 0.8f, Tunnel.EaseInOut(set)) * (0.6f + 0.4f * here);
            dark.enabled = here > 0.35f; soft.enabled = here > 0.05f;
            mark.enabled = Settled && Age < hunt + 1.4f && Mathf.Repeat(Age * 8f, 1f) < 0.55f;
            mark.transform.localRotation = Quaternion.Euler(0f, 0f, Angle * Mathf.Rad2Deg);
        }
    }
}
