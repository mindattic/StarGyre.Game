using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of campaign stages 7 and 9 (RSG-T125). Stage 8's, the Plough, is in Act01.cs.

    /// <summary>
    /// Stage 7, THE CORMORANT: Tobias Dray's salvage ship, a hooked prow over an open hold, plated from a dozen dead warships,
    /// with guns on its crane mounts and two grapple arms. It snatches at you, then fires a net of cable and scrap right
    /// across the ring with one torn gap in it. The net is still on its lines, so it is hauled home through the ring a second
    /// time, and the cargo doors stand open to take it. Halved, a sponson goes, and a first net is cut loose before the second.
    /// </summary>
    public sealed class Cormorant : KitBoss
    {
        static readonly Color Gun = new Color(0.22f, 0.235f, 0.26f), Rust = new Color(0.23f, 0.13f, 0.095f), Navy = new Color(0.115f, 0.145f, 0.19f), Bone = new Color(0.33f, 0.315f, 0.28f), Dark = new Color(0.09f, 0.09f, 0.11f), Amber = new Color(1f, 0.55f, 0.16f), Hold = new Color(1f, 0.42f, 0.05f), Red = new Color(1f, 0.13f, 0.07f);
        static readonly Vector3 Mouth = new Vector3(0f, -0.17f, -0.5f);       // of the hold, in body radii as everything on the ship is
        const float Size = 1.28f;      // the ship against the kit's own body radius
        readonly Transform[] doors = new Transform[2], shoulders = new Transform[2], elbows = new Transform[2], claws = new Transform[6], guns = new Transform[2];
        readonly float[] reach = new float[2], wantReach = new float[2], kick = new float[2];
        readonly List<MeshRenderer> lamps = new List<MeshRenderer>();
        Transform ship, sponson, bared, backlight;
        Timed open;
        float gape, spread, wantSpread, smoke, heave;

        protected override float Grade => 0.45f;
        protected override float Uptime => 0.3f;
        protected override bool HullTurns => false;

        static Material Plated(Color c, float tile = 1.8f) => Skins.Of(Surface.Plate, c, tile, 0.06f);

        Transform Joint(Transform on, string name, Vector3 at)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            return t;
        }

        void Light(Transform on, string name, Sculpt s, Color c, float glow) => lamps.Add(Forms.Put(on, name, s, Look.Glow(c, glow)).GetComponent<MeshRenderer>());

        /// <summary>One frame of a hull across the view: half its beam, its deck and its keel, with the corners cut.</summary>
        static Vector3[] Frame(float x, float z, float half, float deck, float keel, float cut = 0.3f)
        {
            float c = half * cut, v = (deck - keel) * cut * 0.8f;
            return new[] { new Vector3(x + half, keel + v, z), new Vector3(x + half, deck - v, z), new Vector3(x + half - c, deck, z), new Vector3(x - half + c, deck, z), new Vector3(x - half, deck - v, z), new Vector3(x - half, keel + v, z), new Vector3(x - half + c, keel, z), new Vector3(x + half - c, keel, z) };
        }

        protected override void Build()
        {
            Body.Radius = R * 0.8f;
            ship = Joint(Hull, "Cormorant", Vector3.zero);
            ship.localScale = Vector3.one * (R * Size);
            backlight = Around.Backlight(Hull, new Color(0.62f, 0.36f, 0.18f), 0.42f, R * 4.4f);

            // The hull proper: deep, blunt, with the hold cut into its face.
            var hull = new Sculpt();
            Forms.Loft(hull, new[] { Frame(0f, 0.85f, 0.3f, 0.24f, -0.3f), Frame(0f, 0.3f, 0.5f, 0.38f, -0.46f), Frame(0f, -0.2f, 0.52f, 0.36f, -0.5f), Frame(0f, -0.36f, 0.46f, 0.3f, -0.46f) });
            Forms.Put(ship, "Hull", hull, Plated(Gun));
            // The prow: a long hooked beak out over the hold, in lapping courses.
            var prow = new Sculpt();
            Forms.Loft(prow, new[] { Frame(0f, 0f, 0.4f, 0.48f, 0.08f), Frame(0f, -0.5f, 0.3f, 0.43f, 0.09f), Frame(0f, -0.95f, 0.17f, 0.32f, 0.08f), Frame(0f, -1.25f, 0.07f, 0.17f, -0.03f), Frame(0f, -1.36f, 0.02f, 0.0f, -0.12f) });
            Forms.Put(ship, "Prow", prow, Plated(Gun * 0.8f, 1.4f));
            Sculpt navy = new Sculpt(), rust = new Sculpt(), bone = new Sculpt(), dark = new Sculpt(), lit = new Sculpt(), warn = new Sculpt();
            for (int i = 0; i < 4; i++)
            {
                float z = -0.14f - i * 0.28f, w = 0.36f - 0.075f * i, y = 0.47f - 0.012f * i - 0.022f * i * i;
                Sculpt on = i == 1 ? rust : i == 3 ? bone : navy;
                for (int s = -1; s <= 1; s += 2)
                {
                    on.Box(new Vector3(s * w * 0.5f, y, z), new Vector3(w * 0.96f, 0.035f, 0.32f), Quaternion.Euler(-7f - 3f * i, 0f, -s * 15f));
                    (i == 2 ? rust : navy).Box(new Vector3(s * w * 0.97f, y - 0.16f, z + 0.02f), new Vector3(0.04f, 0.24f, 0.3f), Quaternion.Euler(0f, s * 15f, s * 9f));
                }
            }
            bone.Tube(new[] { new Vector3(0f, 0.5f, 0f), new Vector3(0f, 0.47f, -0.5f), new Vector3(0f, 0.36f, -0.95f), new Vector3(0f, 0.15f, -1.3f), new Vector3(0f, -0.2f, -1.42f) }, new[] { 0.05f, 0.05f, 0.045f, 0.045f, 0f }, 5);       // the ram down its ridge, ending in the hook
            // A lookout's gallery down one side of it only, and a red running light on the hook.
            for (int k = 0; k < 5; k++) lit.Box(new Vector3(0.365f - 0.034f * k, 0.3f - 0.018f * k, -0.3f - 0.13f * k), new Vector3(0.014f, 0.022f, 0.07f), Quaternion.Euler(4f, 15f, 0f));

            // Round the hold: a heavy lintel, jambs, a lower jaw, and a keel blade.
            for (int s = -1; s <= 1; s += 2)
            {
                dark.Box(new Vector3(s * 0.45f, -0.18f, -0.4f), new Vector3(0.1f, 0.54f, 0.16f), Quaternion.Euler(0f, 0f, s * 3f));
                rust.Box(new Vector3(s * 0.5f, -0.3f, -0.3f), new Vector3(0.09f, 0.3f, 0.34f), Quaternion.Euler(0f, s * 12f, s * 8f));
                navy.Box(new Vector3(s * 0.53f, 0.05f, -0.12f), new Vector3(0.05f, 0.36f, 0.44f), Quaternion.Euler(0f, s * 5f, s * 4f));
                bone.Box(new Vector3(s * 0.26f, -0.5f, -0.38f), new Vector3(0.42f, 0.1f, 0.22f), Quaternion.Euler(0f, 0f, s * 9f));
                for (int k = 0; k < 3; k++) dark.Tube(new[] { new Vector3(s * (0.1f + 0.15f * k), -0.5f, -0.42f), new Vector3(s * (0.11f + 0.155f * k), -0.62f + 0.02f * k, -0.56f), new Vector3(s * (0.1f + 0.15f * k), -0.6f + 0.03f * k, -0.74f) }, new[] { 0.045f, 0.035f, 0f }, 5);       // grabs along the sill
                // Cable drums either side, wound full.
                dark.Lathe(new[] { new Vector2(0f, -0.07f), new Vector2(0.13f, -0.07f), new Vector2(0.13f, -0.05f), new Vector2(0.1f, -0.045f), new Vector2(0.1f, 0.045f), new Vector2(0.13f, 0.05f), new Vector2(0.13f, 0.07f), new Vector2(0f, 0.07f) }, 14, new Vector3(s * 0.62f, -0.42f, -0.2f), Quaternion.Euler(0f, 0f, 90f));
            }
            warn.Box(new Vector3(0f, 0.065f, -0.42f), new Vector3(0.9f, 0.05f, 0.12f)).Box(new Vector3(0f, -0.42f, -0.46f), new Vector3(0.84f, 0.05f, 0.08f));
            dark.Beam(new Vector3(0f, -0.46f, 0.4f), new Vector3(0f, -0.86f, 0.05f), 0.08f).Beam(new Vector3(0f, -0.86f, 0.05f), new Vector3(0f, -0.52f, -0.34f), 0.06f);

            // The bridge stands to one side, tall and narrow; the other side has the stacks.
            Forms.Loft(navy, new[] { Frame(0.2f, 0.42f, 0.14f, 0.7f, 0.3f), Frame(0.2f, 0.1f, 0.15f, 0.78f, 0.3f), Frame(0.2f, -0.02f, 0.12f, 0.72f, 0.4f) });
            rust.Box(new Vector3(0.2f, 0.82f, 0.14f), new Vector3(0.4f, 0.06f, 0.24f), Quaternion.Euler(6f, 0f, 0f)).Box(new Vector3(0.36f, 0.58f, 0.14f), new Vector3(0.04f, 0.3f, 0.3f));
            lit.Box(new Vector3(0.2f, 0.66f, -0.02f), new Vector3(0.2f, 0.028f, 0.03f)).Box(new Vector3(0.2f, 0.56f, -0.03f), new Vector3(0.12f, 0.018f, 0.03f));
            dark.Beam(new Vector3(0.28f, 0.8f, 0.2f), new Vector3(0.36f, 1.24f, 0.34f), 0.025f).Beam(new Vector3(0.12f, 0.8f, 0.2f), new Vector3(0.09f, 1.1f, 0.3f), 0.02f).Beam(new Vector3(0.22f, 1.04f, 0.28f), new Vector3(0.46f, 1.02f, 0.28f), 0.018f);
            for (int i = 0; i < 3; i++)
            {
                dark.Lathe(new[] { new Vector2(0.055f, 0f), new Vector2(0.055f, 0.36f - 0.05f * i), new Vector2(0.07f, 0.38f - 0.05f * i), new Vector2(0.045f, 0.4f - 0.05f * i) }, 9, new Vector3(-0.12f - 0.14f * i, 0.36f, 0.16f + 0.07f * i), Quaternion.Euler(-14f, 0f, 9f));
                lit.Box(new Vector3(-0.18f - 0.145f * i, 0.74f - 0.052f * i, 0.07f + 0.08f * i), new Vector3(0.05f, 0.02f, 0.05f));
            }

            // Two warships' wings, bolted on behind and swept back: its outline from any distance.
            for (int s = -1; s <= 1; s += 2)
            {
                Sculpt on = s < 0 ? navy : bone;
                for (int k = 0; k < 4; k++)
                {
                    float a = (12f + 21f * k) * Mathf.Deg2Rad, len = (s < 0 ? 0.98f : 0.86f) - 0.12f * k;
                    Vector3 root = new Vector3(s * (0.5f - 0.05f * k), 0.12f + 0.07f * k, 0.36f), tip = root + new Vector3(s * Mathf.Cos(a) * len, Mathf.Sin(a) * len, 0.3f), mid = Vector3.Lerp(root, tip, 0.55f) + new Vector3(0f, 0.03f, 0f);
                    dark.Tube(new[] { root, mid, tip }, new[] { 0.045f, 0.03f, 0f }, 5);
                    if (k == 3) continue;
                    float b = a + 0.3f;
                    Vector3 up = new Vector3(s * Mathf.Cos(b), Mathf.Sin(b), 0.3f);
                    on.Sheet(root + new Vector3(0f, 0.02f, 0f), Vector3.Lerp(root, tip, 0.86f - 0.1f * (k % 2)), root + up * (len * 0.74f), root + up * 0.16f);
                    (k % 2 == 0 ? rust : navy).Box(Vector3.Lerp(root, tip, 0.45f) + new Vector3(0f, 0.05f, -0.03f), new Vector3(0.3f, 0.1f, 0.025f), Quaternion.Euler(0f, 0f, s * a * Mathf.Rad2Deg));
                }
                // Pylons out to the sponsons.
                dark.Beam(new Vector3(s * 0.45f, 0.08f, 0f), new Vector3(s * 0.8f, 0.04f, 0f), 0.13f).Beam(new Vector3(s * 0.45f, -0.18f, 0.1f), new Vector3(s * 0.8f, -0.06f, 0.05f), 0.08f);
            }
            Forms.Put(ship, "Navy Plate", navy, Plated(Navy));
            Forms.Put(ship, "Rusted Plate", rust, Plated(Rust, 1.3f));
            Forms.Put(ship, "Bone Plate", bone, Plated(Bone * 0.85f, 1.5f));
            Forms.Put(ship, "Ironwork", dark, Plated(Dark * 1.5f, 1f));
            Forms.Put(ship, "Warning Stripes", warn, Skins.Of(Surface.Hazard, new Color(0.4f, 0.32f, 0.12f), 1.2f, 0.1f));
            Light(ship, "Slits", lit, Amber, 1.7f);

            // A sponson each side; the right one is the one you will take off it.
            Forms.Put(ship, "Left Sponson", Sponson(-1f), Plated(Navy * 1.1f, 1.5f));
            sponson = Joint(ship, "Right Sponson", Vector3.zero);
            Forms.Put(sponson, "Armour", Sponson(1f), Plated(Rust * 1.1f, 1.5f));
            bared = Joint(ship, "Bared Frames", Vector3.zero);
            Sculpt ribs = new Sculpt(), embers = new Sculpt();
            for (int i = 0; i < 5; i++)
            {
                float z = -0.36f + 0.18f * i;
                for (int e = 0; e < 6; e++) { if (e == i) continue; float a = e * Mathf.PI / 3f, b = (e + 1) * Mathf.PI / 3f; ribs.Beam(new Vector3(0.88f + Mathf.Cos(a) * 0.15f, Mathf.Sin(a) * 0.19f, z), new Vector3(0.88f + Mathf.Cos(b) * 0.15f, Mathf.Sin(b) * 0.19f, z), 0.022f); }
                embers.Box(new Vector3(0.86f + 0.03f * (i % 2), 0.05f * (i % 3 - 1), z), new Vector3(0.08f, 0.018f, 0.1f), Quaternion.Euler(0f, i * 40f, i * 33f));
            }
            Forms.Put(bared, "Ribs", ribs, Plated(Dark * 1.4f, 0.8f));
            Forms.Put(bared, "Embers", embers, Look.Glow(Hold, 1.8f));
            bared.gameObject.SetActive(false);

            for (int s = 0; s < 2; s++) { Door(s, s == 0 ? -1f : 1f); Arm(s, s == 0 ? -1f : 1f); Cannon(s, s == 0 ? -1f : 1f); }

            // The hold: black inside, and the winch that hauls the net, white hot with it.
            Forms.Put(ship, "Hold", new Sculpt().Box(Mouth + new Vector3(0f, 0f, 0.1f), new Vector3(0.8f, 0.46f, 0.04f)), Look.Lit(new Color(0.02f, 0.02f, 0.025f)));
            var winch = new Sculpt();
            for (int k = 0; k < 6; k++) winch.Box(Mouth + new Vector3((k - 2.5f) * 0.125f, 0f, 0.07f), new Vector3(0.03f, 0.42f, 0.03f));
            winch.Box(Mouth + new Vector3(0f, 0.15f, 0.05f), new Vector3(0.76f, 0.03f, 0.03f)).Box(Mouth + new Vector3(0f, -0.15f, 0.05f), new Vector3(0.76f, 0.03f, 0.03f));
            Forms.Put(ship, "Racks", winch, Plated(Rust * 0.8f, 0.8f));
            Transform drum = NewNode("Winch");
            drum.localPosition = Mouth * (R * Size);
            Lamp(drum, MeshKit.Prism(12, R * Size * 0.055f, R * Size * 0.09f), Vector3.zero);
            for (int k = 0; k < 6; k++)
            {
                // Cable wound on it in broken turns, so it can be seen to spin.
                float a = k * Mathf.PI / 3f;
                Lamp(drum, MeshKit.Arc(R * Size * 0.075f, R * Size * 0.098f, a + 0.12f, 0.8f, 5, R * Size * 0.06f), Vector3.zero);
                if (k % 2 == 0) Lamp(drum, MeshKit.Arc(R * Size * 0.125f, R * Size * 0.15f, a, 1.5f, 8, R * Size * 0.05f), Vector3.zero);
            }
            for (int k = 0; k < 6; k++) { float a = k * Mathf.PI / 3f; Lamp(drum, MeshKit.Octa(R * Size * 0.02f, R * Size * 0.02f, R * Size * 0.02f), new Vector3((k % 3 - 1) * R * Size * 0.3f, (k / 3 - 0.5f) * R * Size * 0.3f, 0f)); }
            Core = new Part { Name = "Hold Winch", T = drum, Hp = 100, Max = 100, Color = Hold, Size = 2.2f };
            Guard(open = new Timed(3.4f), Core);
        }

        /// <summary>An armoured pod with its gun deck on top, plates standing off it like scales.</summary>
        static Sculpt Sponson(float s)
        {
            var p = new Sculpt();
            float x = s * 0.86f, k = s > 0f ? 1.12f : 1f;
            Forms.Loft(p, new[] { Frame(x, 0.46f, 0.1f * k, 0.1f, -0.1f), Frame(x, 0.2f, 0.17f * k, 0.19f * k, -0.2f * k), Frame(x, -0.26f, 0.16f * k, 0.18f * k, -0.2f * k), Frame(x + s * 0.02f, -0.52f, 0.07f * k, 0.05f, -0.14f) });
            for (int i = 0; i < 4; i++)
            {
                float z = 0.26f - i * 0.2f;
                p.Box(new Vector3(x + s * 0.18f * k, 0.03f, z), new Vector3(0.035f, 0.3f * k, 0.24f), Quaternion.Euler(0f, s * 10f, s * 13f));
                p.Box(new Vector3(x + s * 0.09f, 0.19f * k, z), new Vector3(0.2f, 0.03f, 0.22f), Quaternion.Euler(-9f, 0f, -s * 24f));
            }
            for (int i = 0; i < 3; i++) p.Tube(new[] { new Vector3(x + s * 0.16f, 0.1f - 0.09f * i, -0.3f), new Vector3(x + s * 0.3f, 0.14f - 0.12f * i, -0.36f), new Vector3(x + s * 0.4f, 0.24f - 0.16f * i, -0.3f) }, new[] { 0.035f, 0.025f, 0f }, 5);
            return p;
        }

        /// <summary>One cargo door, hinged at its outer edge: a slab of somebody's armoured belt, braced, with its lock.</summary>
        void Door(int s, float side)
        {
            Transform d = doors[s] = Joint(ship, "Cargo Door", new Vector3(side * 0.41f, Mouth.y, -0.55f));
            const float wide = 0.405f, tall = 0.46f;
            var leaf = new Sculpt().Box(new Vector3(-side * wide * 0.5f, 0f, 0f), new Vector3(wide, tall, 0.045f));
            for (int k = -1; k <= 1; k += 2) leaf.Box(new Vector3(-side * wide * 0.5f, k * tall * 0.27f, -0.03f), new Vector3(wide * 0.86f, tall * 0.36f, 0.03f), Quaternion.Euler(0f, 0f, side * k * 2f));
            Forms.Put(d, "Leaf", leaf, Plated(s == 0 ? Bone * 0.8f : Navy * 1.1f, 1.4f));
            var brace = new Sculpt().Beam(new Vector3(-side * 0.02f, tall * 0.42f, -0.05f), new Vector3(-side * wide * 0.94f, -tall * 0.4f, -0.05f), 0.035f).Beam(new Vector3(-side * 0.02f, -tall * 0.42f, -0.05f), new Vector3(-side * wide * 0.94f, tall * 0.4f, -0.05f), 0.035f);
            for (int k = -1; k <= 1; k++) brace.Box(new Vector3(-side * 0.01f, k * tall * 0.36f, -0.02f), new Vector3(0.06f, 0.07f, 0.08f));
            Forms.Put(d, "Braces", brace, Plated(Dark * 1.5f, 1f));
            Forms.Put(d, "Edge Stripes", new Sculpt().Box(new Vector3(-side * wide * 0.95f, 0f, -0.035f), new Vector3(0.05f, tall * 0.98f, 0.04f)), Skins.Of(Surface.Hazard, new Color(0.45f, 0.34f, 0.12f), 0.9f, 0.1f));
            Light(d, "Lock", new Sculpt().Box(new Vector3(-side * wide * 0.8f, 0f, -0.065f), new Vector3(0.05f, 0.09f, 0.02f)), Red, 1.7f);
        }

        void Arm(int s, float side)
        {
            // Folded like a mantis: the upper arm out and up, the forearm hanging back down with its claw. Built along +x; Pose turns the left one round.
            shoulders[s] = Joint(ship, "Shoulder", new Vector3(side * 0.88f, -0.16f, -0.3f));
            var upper = new Sculpt().Lump(Vector3.zero, Vector3.one * 0.095f, Quaternion.identity, 0.05f, 9, 6).Truss(new Vector2(0.03f, 0f), new Vector2(0.62f, 0f), 0f, 0.11f, 0.1f, 0.026f, 5);
            upper.Box(new Vector3(0.24f, 0.05f, -0.03f), new Vector3(0.36f, 0.05f, 0.13f), Quaternion.Euler(0f, 0f, -3f));
            Forms.Put(shoulders[s], "Upper Arm", upper, Plated(s == 0 ? Rust : Gun, 1f));
            Forms.Put(shoulders[s], "Ram", new Sculpt().Rod(new Vector3(0.05f, -0.09f, -0.02f), new Vector3(0.34f, -0.075f, -0.02f), 0.03f).Rod(new Vector3(0.34f, -0.075f, -0.02f), new Vector3(0.58f, -0.02f, -0.02f), 0.015f), Plated(Bone * 0.8f, 0.8f));
            elbows[s] = Joint(shoulders[s], "Elbow", new Vector3(0.62f, 0f, 0f));
            var fore = new Sculpt().Lump(Vector3.zero, Vector3.one * 0.075f, Quaternion.identity, 0.05f, 9, 6).Truss(new Vector2(0.03f, 0f), new Vector2(0.68f, 0f), 0f, 0.075f, 0.075f, 0.022f, 6).Rod(new Vector3(0.1f, 0.055f, 0f), new Vector3(0.6f, 0.045f, 0f), 0.018f);
            fore.Lathe(new[] { new Vector2(0f, -0.04f), new Vector2(0.06f, -0.03f), new Vector2(0.07f, 0.03f), new Vector2(0f, 0.05f) }, 9, new Vector3(0.7f, 0f, 0f), Quaternion.Euler(0f, 0f, -90f));
            Forms.Put(elbows[s], "Forearm", fore, Plated(Gun * 1.1f, 1f));
            for (int k = 0; k < 3; k++)
            {
                Transform c = claws[s * 3 + k] = Joint(elbows[s], "Claw", new Vector3(0.7f, 0f, 0f));
                Forms.Put(c, "Tine", new Sculpt().Tube(new[] { Vector3.zero, new Vector3(0.1f, 0.07f, 0f), new Vector3(0.24f, 0.075f, 0f), new Vector3(0.36f, -0.01f, 0f) }, new[] { 0.03f, 0.034f, 0.026f, 0f }, 5), Plated(Bone * 0.75f, 0.6f));
            }
        }

        void Cannon(int s, float side)
        {
            guns[s] = Joint(ship, "Crane Gun", new Vector3(side * 0.86f, 0.28f, -0.02f));
            var mount = new Sculpt().Lathe(new[] { new Vector2(0f, -0.08f), new Vector2(0.13f, -0.08f), new Vector2(0.12f, 0.02f), new Vector2(0f, 0.03f) }, 12, Vector3.zero, Quaternion.identity);
            // The crane's own jib still stands behind the breech.
            mount.Beam(new Vector3(-0.06f, 0f, 0.08f), new Vector3(0f, 0.32f, 0.26f), 0.03f).Beam(new Vector3(0.06f, 0f, 0.08f), new Vector3(0f, 0.32f, 0.26f), 0.03f).Beam(new Vector3(0f, 0.32f, 0.26f), new Vector3(0f, 0.12f, -0.16f), 0.014f);
            mount.Box(new Vector3(0f, 0.08f, 0f), new Vector3(0.2f, 0.12f, 0.26f), Quaternion.Euler(8f, 0f, 0f));
            Forms.Put(guns[s], "Mount", mount, Plated(Gun * 1.1f, 1f));
            var barrels = new Sculpt();
            for (int e = -1; e <= 1; e += 2) barrels.Rod(new Vector3(e * 0.05f, 0.08f, -0.1f), new Vector3(e * 0.05f, 0.08f, -0.62f), 0.022f, 7).Rod(new Vector3(e * 0.05f, 0.08f, -0.56f), new Vector3(e * 0.05f, 0.08f, -0.66f), 0.034f, 7);
            Forms.Put(guns[s], "Barrels", barrels, Plated(Dark * 1.7f, 0.7f));
        }

        // ---------------------------------------------------------------- the fight

        Vector3 Muzzle(int s) => guns[s].TransformPoint(new Vector3(0f, 0.08f, -0.68f));

        protected override IEnumerator Round()
        {
            for (int i = 0; i < 2; i++)
            {
                int arm = Mathf.Cos(G.Player.Angle) > 0f ? 1 : 0;
                wantReach[arm] = 1f;
                AudioHub.I.Play(Sfx.Flick, 0.7f, 0.6f);
                G.AddHazard(CraneGrab.Create(G.HazardRoot, G.Player.Angle, () => shoulders[arm] != null ? shoulders[arm].position + Vector3.back : CentrePos, 1f, 0.35f));
                yield return Wait(0.75f);
                yield return Fire(1 - arm, Halved ? 3 : 2);
                yield return Wait(0.3f);
                wantReach[arm] = 0f;
                yield return Wait(0.2f);
            }
            if (Halved)
            {
                yield return Cast(true);
                AudioHub.I.Play(Sfx.Roll, 0.8f, 0.6f);
                G.AddHazard(ThrownWreck.Create(G.HazardRoot, G.Player.Angle, CentrePos + new Vector3(0f, Mouth.y * R * Size, 0f)));
                yield return Wait(0.6f);
            }
            yield return Cast(false);
            yield return Wait(0.4f);
        }

        /// <summary>One of the crane guns, from its own barrels. With its sponson gone the right one is silent.</summary>
        IEnumerator Fire(int s, int shots)
        {
            if (s == 1 && Halved) s = 0;
            for (int i = 0; i < shots; i++)
            {
                kick[s] = 1f;
                if (PlayerReady) G.Shots.FireEnemy(Muzzle(s), G.Player.Angle, 15f, 1.1f);
                Vfx.I.Wake(Muzzle(s), Amber, 2.2f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.55f);
                yield return Wait(0.16f);
            }
        }

        /// <summary>Out with the net. A loose one is cut from its lines and gone; the other is hauled back in with the doors open.</summary>
        IEnumerator Cast(bool loose)
        {
            wantSpread = 1f;
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.5f);
            for (float t = 0f; t < 0.45f; t += Time.deltaTime) { heave = Mathf.Sin(t / 0.45f * Mathf.PI); yield return null; }
            heave = 0f;
            float hole = G.Player.Angle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(1.1f, 2.3f);
            ScrapNet net = ScrapNet.Create(G.HazardRoot, CentrePos.z - R * Size * 0.8f, hole, Halved ? 0.47f : 0.54f, loose ? 0f : (Random.value < 0.5f ? -1f : 1f) * (Halved ? 0.5f : 0.3f), loose);
            G.AddHazard(net);
            Vfx.I.Fireball(CentrePos + Mouth * (R * Size) + Vector3.back, 0.9f, Amber);
            Juice.I.Shake(0.2f);
            while (net != null && !net.Dead && !net.Away) yield return null;
            if (!loose)
            {
                open.Show(ScrapNet.HaulTime + 0.35f);
                yield return Until(net);
            }
            wantSpread = 0f;
        }

        protected override void OnLit(Part p, bool lit)
        {
            AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.5f, 0.55f);
            foreach (MeshRenderer l in lamps) if (l.name == "Lock") l.sharedMaterial = Look.Glow(lit ? Hold : Red, 1.7f);
        }

        protected override void OnHalved()
        {
            // The right sponson goes, and its gun with it.
            Vector3 at = ship.TransformPoint(new Vector3(0.88f, 0.05f, -0.1f));
            Vfx.I.Fireball(at, 2.4f, Amber);
            Breakup.I.Wreck(sponson, at, new Vector3(3f, 1f, 0f), 1.5f, 1.8f, 0.5f, 26);
            Breakup.I.Wreck(guns[1], at, new Vector3(3f, 4f, 0f), 1.3f, 1.8f, 0.4f, 10);
            sponson.gameObject.SetActive(false);
            guns[1].gameObject.SetActive(false);
            bared.gameObject.SetActive(true);
            foreach (MeshRenderer l in lamps) if (l.name == "Slits") l.sharedMaterial = Look.Glow(Red, 1.7f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.9f);
            Juice.I.Shake(0.6f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            Fumes(dt);
            if (State == St.Dying) return;
            CoreOpen = open.Open(Core);
            gape = Mathf.MoveTowards(gape, CoreOpen ? 1f : 0f, dt * 3f);
            Swing(gape);
            spread = Mathf.MoveTowards(spread, wantSpread, dt * 3f);
            float bob = Mathf.Sin(FightTime * 1.1f), list = Halved ? -5f : 0f;
            ship.localPosition = new Vector3(0.2f * Mathf.Sin(FightTime * 0.6f), 0.25f * bob, -1.1f * heave);
            ship.localRotation = Quaternion.Euler(-4f * heave + 1.2f * bob, 0f, list + 1.8f * Mathf.Sin(FightTime * 0.7f));
            Core.T.localPosition = ship.localPosition + ship.localRotation * Mouth * (R * Size);
            Core.T.Rotate(0f, 0f, (CoreOpen ? 420f : 0f) * dt);
            Vector3 you = G.Player.Position;
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                reach[s] = Mathf.MoveTowards(reach[s], wantReach[s], dt * 4f);
                float a = Mathf.Lerp(Mathf.Lerp(50f, 14f, spread), -8f, reach[s]) + 3f * bob, fold = Mathf.Lerp(Mathf.Lerp(-136f, -24f, spread), -10f, reach[s]);
                shoulders[s].localRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, a);
                elbows[s].localRotation = Quaternion.Euler(0f, 0f, fold);
                for (int k = 0; k < 3; k++) claws[s * 3 + k].localRotation = Quaternion.Euler(k * 120f, 0f, 0f) * Quaternion.Euler(0f, 0f, 6f + 24f * Mathf.Max(spread, reach[s]) + 2f * bob);
                kick[s] = Mathf.MoveTowards(kick[s], 0f, dt * 6f);
                guns[s].rotation = Quaternion.Slerp(guns[s].rotation, Quaternion.LookRotation(guns[s].position - you), 1f - Mathf.Exp(-dt * 6f));
                guns[s].GetChild(1).localPosition = new Vector3(0f, 0f, 0.1f * kick[s]);
            }
        }

        /// <summary>Its stacks smoke, and where it has been opened up it burns.</summary>
        void Fumes(float dt)
        {
            smoke -= dt;
            if (smoke > 0f || CurrentZ > Z + 30f) return;
            smoke = 0.07f;
            int i = Random.Range(0, 3);
            Vfx.I.Burn(ship.TransformPoint(new Vector3(-0.2f - 0.145f * i, 0.78f - 0.05f * i, 0.06f)), 1.1f, 1f);
            if (Halved) Vfx.I.Burn(ship.TransformPoint(new Vector3(0.88f, 0.12f * Random.Range(-1f, 1f), Random.Range(-0.3f, 0.3f))), 1.5f, Random.Range(0.2f, 0.9f));
        }

        void Swing(float k)
        {
            for (int s = 0; s < 2; s++) doors[s].localRotation = Quaternion.Euler(0f, (s == 0 ? 1f : -1f) * 124f * Tunnel.EaseInOut(k), 0f);
        }

        /// <summary>It isn't destroyed. The hold is blown, everything in it goes past you, smoke fills the lane, and behind the
        /// smoke it comes about, lights its drives and runs.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            Vector3 mouth = CentrePos + Mouth * (R * Size);
            var load = new List<Transform>();
            var fling = new List<Vector3>();
            for (int i = 0; i < 18; i++)
            {
                Transform j = NewNode("Load");
                Salvage.Make(j, i % Salvage.Kinds, 1.5f + 0.3f * (i % 3), false);
                j.position = mouth + (Vector3)(Random.insideUnitCircle * 1.6f);
                j.localScale = Vector3.zero;
                load.Add(j);
                fling.Add(new Vector3(Random.Range(-8f, 8f), Random.Range(-3f, 8f), Random.Range(-13f, -5f)));
            }
            Core.T.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.8f);
            Juice.I.Shake(0.6f);
            // Smoke in soft banks, thick enough to lose it in.
            const int Clouds = 30;
            var clouds = new MeshRenderer[Clouds];
            var at = new Vector3[Clouds];
            Material dark = Look.Cloud(new Color(0.16f, 0.15f, 0.16f), false);
            for (int i = 0; i < Clouds; i++)
            {
                clouds[i] = MeshKit.Child(transform, "Smoke", Look.CloudCard(i), dark, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
                clouds[i].enabled = false;
                float a = i * 2.4f, r = Mathf.Sqrt(i / (float)Clouds) * 12f;
                at[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -5f + 0.35f * i);
            }
            // The drives, seen once it has turned its back.
            var drives = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++)
                {
                    Transform d = Joint(ship, "Drive", new Vector3(s * (0.16f + 0.2f * k), 0.04f - 0.2f * k, 0.88f));
                    // Seen from dead astern: a hot throat in a ring of vanes, with its glare round it.
                    Forms.Put(d, "Vanes", new Sculpt().Lathe(new[] { new Vector2(0.075f, -0.05f), new Vector2(0.1f, 0f), new Vector2(0.105f, 0.09f), new Vector2(0.09f, 0.1f), new Vector2(0.075f, 0.02f) }, 12, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)), Plated(Dark * 1.7f, 0.6f));
                    MeshKit.Child(d, "Throat", MeshKit.Arc(0.045f, 0.075f, 0f, Tunnel.TwoPi, 16, 0.02f), Look.Glow(new Color(0.25f, 0.5f, 1f), 1.8f), new Vector3(0f, 0f, 0.03f), Vector3.zero);
                    MeshKit.Child(d, "Core", MeshKit.Prism(10, 0.03f, 0.02f), Look.Glow(new Color(0.75f, 0.87f, 1f), 2f), new Vector3(0f, 0f, 0.03f), Vector3.zero);
                    MeshKit.Child(d, "Glare", Look.HaloCard, Look.Halo(new Color(0.3f, 0.55f, 1f), 0.5f), new Vector3(0f, 0f, 0.16f), new Vector3(0f, 180f, 0f), 0.55f);
                    d.localScale = Vector3.zero;
                    drives.Add(d);
                }
            float z = CurrentZ, bang = 0f;
            bool lit = false;
            Quaternion stood = ship.localRotation;
            Vector3 sat = ship.localPosition;
            for (float t = 0f; t < 5.4f; t += Time.deltaTime)
            {
                float dt = Time.deltaTime;
                Swing(Mathf.Clamp01(t * 6f));
                for (int i = 0; i < load.Count; i++)
                {
                    float since = t - i * 0.06f;
                    if (since < 0f) continue;
                    load[i].localScale = Vector3.one * Mathf.Clamp01(since * 6f);
                    load[i].position += fling[i] * dt;
                    load[i].Rotate(90f * dt, 60f * dt, (i % 2 == 0 ? 110f : -80f) * dt);
                    if (load[i].position.z < Tunnel.CameraZ + 1f) load[i].gameObject.SetActive(false);
                }
                bang -= dt;
                if (t < 1.6f && bang <= 0f)
                {
                    bang = 0.2f;
                    Vfx.I.Fireball(mouth + (Vector3)(Random.insideUnitCircle * R * 0.6f), Random.Range(0.8f, 1.6f), Amber);
                    AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.6f, 0.9f));
                    Juice.I.Shake(0.15f);
                }
                for (int i = 0; i < Clouds; i++)
                {
                    float age = t - 0.5f - i * 0.045f;
                    if (age <= 0f) continue;
                    clouds[i].enabled = true;
                    float grow = Tunnel.EaseOut(age / 1.6f), thin = 1f - Tunnel.EaseInOut((age - 1.8f) / 1.5f);
                    clouds[i].transform.position = mouth + at[i] * (0.35f + 0.75f * grow) + new Vector3(0f, 0.5f * age, 0f);
                    clouds[i].transform.localScale = new Vector3(1f, 1f, 1f) * (1.5f + 5.5f * grow);
                    clouds[i].transform.rotation = Quaternion.Euler(0f, 0f, i * 77f + 9f * age * (i % 2 == 0 ? 1f : -1f));
                    float tone = 0.1f + 0.07f * (i % 3);
                    Look.Fade(clouds[i], new Color(tone * 1.1f, tone, tone * 1.02f, 0.62f * thin * Mathf.Clamp01(age * 4f)), Color.black, 0.999f);
                }
                if (t > 1.9f)
                {
                    float k = t - 1.9f;
                    if (!lit && k > 0.9f) { lit = true; AudioHub.I.Play(Sfx.Roll, 1f, 0.5f); AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.3f); Juice.I.Kick(5f); Juice.I.Shake(0.3f); }
                    ship.localRotation = Quaternion.Slerp(stood, Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(-6f, 0f, 14f * Mathf.Sin(Mathf.Clamp01(k / 1.4f) * Mathf.PI)), Tunnel.EaseInOut(k / 1.1f));
                    ship.localPosition = Vector3.Lerp(sat, Vector3.zero, k);
                    float burn = Tunnel.EaseInOut((k - 0.8f) / 0.4f);
                    foreach (Transform d in drives) d.localScale = new Vector3(burn, burn, burn * Random.Range(0.85f, 1.2f));
                    CurrentZ = z + 115f * Mathf.Pow(Mathf.Clamp01((k - 0.9f) / 2.4f), 2f);
                    BodyAngle = Mathf.PI * 0.5f;
                    BodyOut = 0.8f * Tunnel.EaseInOut((k - 0.9f) / 1.6f);
                }
                yield return null;
            }
            // Gone, not blown up: nothing is left showing for the kit to break.
            HideAll();
        }
    }

    /// <summary>What comes out of dead warships: plates, drive bells, girders, wings, guns and containers.</summary>
    static class Salvage
    {
        public const int Kinds = 6;

        /// <summary>One piece, about two units long before size. grown: it hangs on something drawn at unit size on the cone.</summary>
        public static void Make(Transform on, int kind, float size, bool grown)
        {
            var root = new GameObject("Salvage").transform;
            root.SetParent(on, false);
            root.localScale = Vector3.one * size;
            Material M(Color c) => grown ? Skins.Grown(Surface.Plate, c, 1.1f, 0.12f) : Skins.Of(Surface.Plate, c, 1.3f, 0.08f);
            Color grey = new Color(0.3f, 0.33f, 0.38f), rust = new Color(0.4f, 0.19f, 0.12f), navy = new Color(0.17f, 0.25f, 0.38f), dark = new Color(0.14f, 0.14f, 0.17f), hot = new Color(1f, 0.32f, 0.08f);
            Sculpt a = new Sculpt(), b = new Sculpt(), glow = new Sculpt();
            switch (kind)
            {
                case 0:     // a panel of hull with its frames
                    a.Box(Vector3.zero, new Vector3(1.5f, 1.1f, 0.1f)).Box(new Vector3(0.5f, 0.62f, -0.02f), new Vector3(0.6f, 0.4f, 0.1f), Quaternion.Euler(14f, 0f, 9f));
                    for (int i = 0; i < 4; i++) b.Box(new Vector3((i - 1.5f) * 0.42f, 0.04f, 0.12f), new Vector3(0.07f, 1.3f - 0.12f * (i % 2), 0.14f));
                    glow.Box(new Vector3(-0.75f, 0.1f, 0f), new Vector3(0.03f, 0.8f, 0.05f));
                    break;
                case 1:     // a drive bell
                    a.Lathe(new[] { new Vector2(0.22f, -0.7f), new Vector2(0.3f, -0.4f), new Vector2(0.24f, -0.2f), new Vector2(0.5f, 0.2f), new Vector2(0.66f, 0.75f) }, 11, Vector3.zero, Quaternion.identity);
                    b.Lathe(new[] { new Vector2(0f, -0.95f), new Vector2(0.34f, -0.9f), new Vector2(0.34f, -0.62f), new Vector2(0f, -0.58f) }, 9, Vector3.zero, Quaternion.identity);
                    for (int i = 0; i < 4; i++) b.Tube(new[] { Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0.33f, -0.75f, 0f), Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0.5f, -0.2f, 0f), Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0.52f, 0.25f, 0f) }, new[] { 0.06f, 0.05f, 0.05f }, 5);
                    break;
                case 2:     // a girder torn at both ends
                    b.Truss(new Vector2(-1.15f, 0f), new Vector2(1.15f, 0.08f), 0f, 0.36f, 0.34f, 0.08f, 6);
                    for (int e = -1; e <= 1; e += 2) glow.Box(new Vector3(e * 1.17f, 0.04f, 0f), new Vector3(0.05f, 0.4f, 0.1f), Quaternion.Euler(0f, 0f, 20f));
                    break;
                case 3:     // a fighter's wing
                    a.Sheet(new Vector3(-1f, -0.4f, 0f), new Vector3(1.05f, -0.15f, 0f), new Vector3(0.7f, 0.2f, 0.02f), new Vector3(-1f, 0.5f, 0.04f)).Box(new Vector3(-0.75f, 0.02f, 0f), new Vector3(0.5f, 0.86f, 0.16f));
                    b.Rod(new Vector3(0.1f, -0.3f, -0.12f), new Vector3(0.1f, 0.75f, -0.12f), 0.06f).Box(new Vector3(-0.1f, 0.05f, -0.06f), new Vector3(0.8f, 0.12f, 0.08f), Quaternion.Euler(0f, 0f, 5f));
                    break;
                case 4:     // a naval gun
                    b.Rod(new Vector3(0f, -0.2f, 0f), new Vector3(0f, 1.2f, 0f), 0.1f, 8).Rod(new Vector3(0f, 1.05f, 0f), new Vector3(0f, 1.25f, 0f), 0.15f, 8);
                    a.Box(new Vector3(0f, -0.45f, 0f), new Vector3(0.66f, 0.6f, 0.5f)).Box(new Vector3(0f, -0.8f, 0f), new Vector3(0.95f, 0.16f, 0.7f));
                    break;
                default:    // a cargo container, stove in
                    a.Box(Vector3.zero, new Vector3(1.6f, 0.74f, 0.7f));
                    for (int i = 0; i < 7; i++) b.Box(new Vector3((i - 3) * 0.25f, 0f, 0f), new Vector3(0.05f, 0.8f, 0.76f));
                    glow.Box(new Vector3(0.82f, 0f, -0.1f), new Vector3(0.03f, 0.5f, 0.4f));
                    break;
            }
            Forms.Put(root, "Plate", a, M(kind == 3 ? navy : kind == 5 ? rust : grey));
            Forms.Put(root, "Ironwork", b, M(kind == 0 || kind == 2 ? rust * 0.8f : dark * 1.3f));
            if (kind == 0 || kind == 2 || kind == 5) Forms.Put(root, "Cut Edges", glow, Look.Glow(hot, 1.7f));
        }
    }

    /// <summary>
    /// The Cormorant's net. It unfurls in front of the ship, showing its one torn hole, and is thrown through the ring. Loose, it is
    /// gone; otherwise it is still on its lines, which run back past the ship either side of the hole, and after a moment it is
    /// drawn home, back through the ring from behind, the hole creeping round. Keep between the lines.
    /// </summary>
    public sealed class ScrapNet : Hazard
    {
        const float Unfurl = 1.15f, Throw = 17f, Behind = -15f, Pause = 1f, Haul = 11f, Seen = -9.5f;
        /// <summary>From the moment it has gone by to the moment it is home.</summary>
        public const float HaulTime = Pause + (13f - Behind) / Haul;
        static readonly Color Rope = new Color(0.6f, 0.62f, 0.66f), Hot = new Color(1f, 0.2f, 0.1f);
        float hole, half, creep, startZ, z, age, back;
        bool loose, crossed, crossedBack, whooshed;
        Transform net;
        readonly Transform[] lines = new Transform[2];
        readonly MeshRenderer[] lineR = new MeshRenderer[2];
        MeshRenderer[] torn;

        /// <summary>It has gone through the ring and out of sight behind.</summary>
        public bool Away { get; private set; }

        public static ScrapNet Create(Transform parent, float z, float hole, float half, float creep, bool loose)
        {
            var go = new GameObject("Scrap Net");
            go.transform.SetParent(parent, false);
            var n = go.AddComponent<ScrapNet>();
            n.startZ = n.z = z; n.hole = hole; n.half = half; n.creep = creep; n.loose = loose;
            n.Build();
            n.Place();
            AudioHub.I.Play(Sfx.Warning, 0.6f, 0.9f);
            return n;
        }

        void Build()
        {
            // Built with its hole to the right, in ring radii.
            net = new GameObject("Net").transform;
            net.SetParent(transform, false);
            Material rope = Look.Lit(Rope, 0.3f);
            float open = Tunnel.TwoPi - half * 2f;
            // Diamonds of steel cable, sagging, no two the same; the cords that tore run red down each side of the hole.
            float[] rows = { 0.2f, 0.38f, 0.58f, 0.78f, 0.98f, 1.18f, 1.4f };
            const int Cols = 15;
            var cords = new MeshKit();
            var edges = new MeshKit();
            Vector3 Knot(int row, int half2) => At(half + open * Mathf.Clamp(half2, 0, Cols * 2) / (Cols * 2f), rows[row] + (half2 <= 0 || half2 >= Cols * 2 ? 0f : 0.06f * Mathf.Sin(half2 * 2.7f + row * 1.9f)));
            for (int row = 0; row + 1 < rows.Length; row++)
                for (int c = row % 2 == 0 ? 0 : -1; c <= Cols * 2; c += 2)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (c + s < -1 || c + s > Cols * 2 + 1 || (c < 0 && s < 0)) continue;
                        bool torn0 = (c <= 0 && c + s <= 0) || (c >= Cols * 2 && c + s >= Cols * 2);
                        Cord(torn0 ? edges : cords, Knot(row, c), Knot(row + 1, c + s), torn0 ? 0.022f : 0.012f);
                    }
            MeshKit.Make("Rope", cords.Build("net"), rope, net);
            MeshKit.Make("Torn", edges.Build("torn"), Look.Glow(Hot, 2.4f), net);
            // The shackle all of it is slung from, with its weights.
            Forms.Put(net, "Shackle", new Sculpt().Lathe(new[] { new Vector2(0.15f, -0.03f), new Vector2(0.2f, -0.04f), new Vector2(0.21f, 0.03f), new Vector2(0.15f, 0.04f) }, 8, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)), Skins.Grown(Surface.Plate, new Color(0.24f, 0.25f, 0.29f), 0.4f, 0.1f));
            var ends = new List<MeshRenderer>();
            for (int s = -1; s <= 1; s += 2)
                for (int i = 1; i < rows.Length; i++)
                {
                    // Frayed ends hanging into the hole.
                    float a = s * half;
                    ends.Add(MeshKit.Child(net, "Frayed", MeshKit.Pyramid(4, 0.026f, 0.08f + 0.05f * (i * 5 % 3)), Look.Glow(Hot, 2.4f), At(a, rows[i]), new Vector3(0f, 0f, a * Mathf.Rad2Deg + (s > 0 ? 180f : 0f) + 25f * Mathf.Sin(i * 3f + s))).GetComponent<MeshRenderer>());
                }
            torn = ends.ToArray();
            // The takings, big enough that nobody tries to fly between them.
            for (int i = 0; i < 15; i++)
            {
                float a = half + open * (i + 0.5f) / 15f, r = i % 2 == 0 ? 0.98f : i % 4 == 1 ? 0.6f : 1.22f;
                Transform at = new GameObject("Catch").transform;
                at.SetParent(net, false);
                at.localPosition = At(a, r);
                at.localRotation = Quaternion.Euler(0f, 0f, i * 77f);
                Salvage.Make(at, i % Salvage.Kinds, 0.175f + 0.02f * (i % 3), true);
            }
            for (int i = 0; i < 2; i++)
            {
                lineR[i] = MeshKit.Child(transform, "Line", MeshKit.Octa(0.16f, 0.16f, 0.5f), Look.Glow(Rope, 0.9f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
                lines[i] = lineR[i].transform;
            }
        }

        static Vector3 At(float a, float r) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);

        static void Cord(MeshKit k, Vector3 a, Vector3 b, float half)
        {
            Vector3 way = (b - a).normalized, side = new Vector3(-way.y, way.x, 0f) * half, front = Vector3.back * half;
            k.Quad(a - side + front, b - side + front, b + side + front, a + side + front, Vector3.back);
            k.Quad(a - side - front, b - side - front, b + side - front, a + side - front, Vector3.forward);
            k.Quad(a + side + front, b + side + front, b + side - front, a + side - front, side);
            k.Quad(a - side + front, b - side + front, b - side - front, a - side - front, -side);
        }

        void Place()
        {
            float out01 = Tunnel.EaseOut(age / 0.8f), wob = Mathf.Exp(-age * 2.4f) * Mathf.Sin(age * 15f) * 0.12f;
            net.position = new Vector3(0f, 0f, z);
            net.localScale = new Vector3(1f, 1f, 1f) * (Tunnel.ConeRadius(Mathf.Max(0f, z)) * Mathf.Max(0.05f, out01 + wob));
            net.localRotation = Quaternion.Euler(0f, 0f, hole * Mathf.Rad2Deg + (1f - out01) * 160f);
            bool see = z > Seen;
            if (net.gameObject.activeSelf != see) net.gameObject.SetActive(see);
            for (int i = 0; i < 2; i++)
            {
                lines[i].gameObject.SetActive(!loose);
                if (loose) continue;
                // From the ship's own claws, along the line of fire either side of the hole, to wherever the net is.
                float a = hole + (i == 0 ? -1f : 1f) * half;
                Vector3 from = Tunnel.Point(a, startZ + 2f, 0.9f), to = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Tunnel.ConeRadius(Mathf.Max(0f, z)) + new Vector3(0f, 0f, z), way = to - from;
                lines[i].position = (from + to) * 0.5f;
                lines[i].rotation = Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.back);
                lines[i].localScale = new Vector3(1f, 1f, way.magnitude);
                bool soon = Away && back > Pause - 0.6f && !crossedBack;
                Look.Fade(lineR[i], (soon ? Hot : Rope) * (soon ? 1.9f + 0.9f * Mathf.Sin(age * 34f) : 0.9f), Color.black, 0.999f);
            }
            foreach (MeshRenderer m in torn) Look.Fade(m, Hot * (z < 1f ? 1.2f : 2.4f), Color.black, 0.999f);
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            float was = z;
            if (!Away)
            {
                if (age > Unfurl)
                {
                    if (!whooshed) { whooshed = true; AudioHub.I.Play(Sfx.Roll, 0.7f, 0.7f); }
                    z -= Throw * dt;
                }
                if (z < Behind)
                {
                    Away = true;
                    if (loose) { Remove(); return; }
                }
            }
            else
            {
                back += dt;
                hole += creep * dt * Mathf.Clamp01(back * 2f);
                if (back > Pause) z += Haul * dt;
                if (back > Pause && back - dt <= Pause) AudioHub.I.Play(Sfx.Warning, 0.7f, 0.75f);
                if (z > startZ) { Remove(); return; }
            }
            Place();
            PlayerShip ship = game.Player;
            float reach = 0.8f, at = ship.Position.z;
            if (Mathf.Min(was, z) < at + reach && Mathf.Max(was, z) > at - reach && ship.Alive && Touches((Vector2)ship.Position / Tunnel.RingRadius, HullHalf / Tunnel.RingRadius)) game.PlayerCrash();
            if (!crossed && z < -reach) Passed(game, ref crossed, 300);
            if (Away && !crossedBack && z > reach) Passed(game, ref crossedBack, 500);
        }

        static void Passed(Game game, ref bool done, int points)
        {
            done = true;
            Juice.I.Shake(0.12f);
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.9f);
            if (game.Player.Alive) game.AddScore(points, game.Player.Position);
        }

        protected override bool Touches(Vector2 p, float hull)
        {
            float r = p.magnitude;
            return r < 0.2f || Mathf.Abs(Tunnel.Delta(hole, Mathf.Atan2(p.y, p.x))) + hull / r > half;
        }

        public override bool Threatens(float angle, float within)
        {
            float lands = !Away ? (crossed ? 99f : Mathf.Max(0f, Unfurl - age) + z / Throw) : crossedBack ? 99f : Mathf.Max(0f, Pause - back) - z / Haul;
            if (lands > within + 0.6f || lands < -0.1f) return false;
            float then = hole + (Away ? creep * Mathf.Max(0f, lands) : 0f);
            return Mathf.Abs(Tunnel.Delta(then, angle)) + HullHalf / Tunnel.RingRadius + 0.03f > half;
        }

        /// <summary>The middle of the hole, from when it shows until it is through.</summary>
        public override float LaneAt(float angle) => crossedBack || (crossed && loose) ? float.NaN : hole;

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (Away || prevZ > z || zz < z || Mathf.Abs(Tunnel.Delta(hole, angle)) < half) return false;
            Effects.I.Sparks(b, Rope, 2);
            return true;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>One of the Cormorant's grapple arms let out: the claw hangs open over your place, then shuts on it.</summary>
    public sealed class CraneGrab : Standing
    {
        const float Half = 0.17f;
        float angle;
        Func<Vector3> from;
        Transform boom, claw;
        readonly Transform[] jaws = new Transform[3];
        MeshRenderer mark;

        public static CraneGrab Create(Transform parent, float angle, Func<Vector3> from, float warn, float hold)
        {
            CraneGrab g = New<CraneGrab>(parent, "Grapple", warn, hold, true);
            g.angle = Tunnel.Wrap(angle); g.from = from;
            Material steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.32f, 0.36f), 1.2f, 0.08f), rust = Skins.Of(Surface.Plate, new Color(0.38f, 0.19f, 0.12f), 1f, 0.08f);
            // Telescoping: two square sections, and the hoses down the side.
            g.boom = new GameObject("Boom").transform;
            g.boom.SetParent(g.transform, false);
            Forms.Put(g.boom, "Sections", new Sculpt().Box(new Vector3(0f, 0f, -0.25f), new Vector3(0.95f, 0.95f, 0.5f)).Box(new Vector3(0f, 0f, 0.22f), new Vector3(0.66f, 0.66f, 0.56f)), rust);
            Forms.Put(g.boom, "Rods", new Sculpt().Box(new Vector3(0.45f, 0.3f, 0f), new Vector3(0.14f, 0.14f, 1f)).Box(new Vector3(-0.45f, 0.3f, 0f), new Vector3(0.14f, 0.14f, 1f)), steel);
            g.claw = new GameObject("Claw").transform;
            g.claw.SetParent(g.transform, false);
            Forms.Put(g.claw, "Knuckle", new Sculpt().Lathe(new[] { new Vector2(0f, -0.6f), new Vector2(0.7f, -0.45f), new Vector2(0.85f, 0.1f), new Vector2(0.5f, 0.7f), new Vector2(0f, 0.75f) }, 9, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)), steel);
            for (int i = 0; i < 3; i++)
            {
                g.jaws[i] = new GameObject("Jaw").transform;
                g.jaws[i].SetParent(g.claw, false);
                Forms.Put(g.jaws[i], "Tine", new Sculpt().Tube(new[] { new Vector3(0f, 0.3f, 0f), new Vector3(0f, 1f, -0.7f), new Vector3(0f, 0.95f, -1.8f), new Vector3(0f, 0.15f, -2.8f) }, new[] { 0.34f, 0.32f, 0.24f, 0f }, 6), steel);
                Forms.Put(g.jaws[i], "Edge", new Sculpt().Tube(new[] { new Vector3(0f, 0.72f, -0.7f), new Vector3(0f, 0.72f, -1.7f), new Vector3(0f, 0.08f, -2.75f) }, new[] { 0.03f, 0.09f, 0f }, 4), Look.Glow(new Color(1f, 0.2f, 0.1f), 2.2f));
            }
            g.mark = Mark(g.transform, angle, Half);
            g.Draw(0f);
            return g;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))).magnitude < Half + hull;

        protected override void Draw(float dt)
        {
            float near = Age < WarnTime ? 0.55f * Tunnel.EaseOut(Warned01 * 1.8f) - 0.1f * Mathf.Clamp01((Warned01 - 0.8f) * 5f) : Live ? Mathf.Lerp(0.5f, 1f, (Age - WarnTime) / 0.06f) : 1f - Left01;
            Vector3 start = from(), end = Vector3.Lerp(start, Tunnel.Ring(angle) + Vector3.forward * 1.9f, near), way = end - start;
            boom.position = (start + end) * 0.5f;
            if (way.sqrMagnitude > 0.01f) { boom.rotation = Quaternion.LookRotation(way); claw.rotation = Quaternion.LookRotation(Vector3.forward, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f)); }
            boom.localScale = new Vector3(1f, 1f, Mathf.Max(0.05f, way.magnitude));
            claw.position = end;
            float shut = Live ? Mathf.Clamp01((Age - WarnTime) / 0.09f) : Age < WarnTime ? 0f : 1f;
            for (int i = 0; i < 3; i++) jaws[i].localRotation = Quaternion.Euler(0f, 0f, i * 120f) * Quaternion.Euler(Mathf.Lerp(34f, -6f, shut), 0f, 0f);
            mark.enabled = Age < WarnTime && Blink;
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 0.9f, 0.6f); Juice.I.Shake(0.18f); Effects.I.Sparks(Tunnel.Ring(angle), new Color(1f, 0.7f, 0.35f), 8); }
    }

    /// <summary>Half a fighter out of the hold, thrown at where you are; shoot it to pieces or be elsewhere.</summary>
    public sealed class ThrownWreck : Hazard
    {
        const float Speed = 13f, Radius = 0.24f;
        float angle, z, fire;
        int hp = 14;
        Vector3 off;
        Transform hulk;

        public static ThrownWreck Create(Transform parent, float angle, Vector3 from)
        {
            var go = new GameObject("Thrown Wreck");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<ThrownWreck>();
            t.angle = Tunnel.Wrap(angle); t.z = from.z - 3f;
            t.off = new Vector3(from.x, from.y, 0f) - new Vector3(Tunnel.Point(t.angle, t.z).x, Tunnel.Point(t.angle, t.z).y, 0f);
            t.hulk = new GameObject("Hulk").transform;
            t.hulk.SetParent(go.transform, false);
            Wrecks.Hulk(t.hulk, Random.Range(0, 3), 1.25f, 4.4f, true);
            Salvage.Make(t.hulk, 3, 1.35f, false);
            Forms.Put(t.hulk, "Torn", new Sculpt().Tube(new[] { new Vector3(-1.1f, 0.5f, -1.5f), new Vector3(-1.4f, 0.9f, -1.9f), new Vector3(-1.5f, 1.5f, -2.4f) }, new[] { 0.12f, 0.12f, 0f }, 4).Tube(new[] { new Vector3(1f, -0.6f, -1.5f), new Vector3(1.3f, -1f, -1.9f), new Vector3(1.3f, -1.6f, -2.3f) }, new[] { 0.12f, 0.12f, 0f }, 4), Look.Glow(new Color(1f, 0.25f, 0.1f), 2.2f));
            t.Place();
            return t;
        }

        void Place()
        {
            // Out of the hold and onto your line within the first third of its flight.
            transform.position = Tunnel.Point(angle, Mathf.Max(0f, z)) + new Vector3(0f, 0f, Mathf.Min(0f, z)) + off * Mathf.Clamp01((z - 5f) / 6f);
            transform.localScale = Vector3.one * Mathf.Clamp01((16f - z) / 3f);
        }

        public override void Tick(float dt, Game game)
        {
            z -= Speed * dt;
            Place();
            hulk.Rotate(160f * dt, 40f * dt, 110f * dt);
            fire -= dt;
            if (fire <= 0f && z > -4f) { fire = 0.05f; Vfx.I.Burn(transform.position, 1.3f, Random.Range(0.1f, 0.8f)); }
            if (Cross(game, z, 1.4f) == Pass.Cleared) game.AddScore(150, game.Player.Position);
            if (z < -14f) Remove();
        }

        protected override bool Touches(Vector2 p, float hull) => (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))).magnitude < Radius + hull;
        public override bool Threatens(float a, float within) => z / Speed < within && z > -1.5f && Mathf.Abs(Tunnel.Delta(angle, a)) < Radius + 0.11f;

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p0, Vector3 p1, int damage, Game game)
        {
            if (prevZ > z || zz < z || Mathf.Abs(Tunnel.Delta(angle, a)) > Radius) return false;
            hp -= damage;
            Effects.I.Sparks(transform.position, Color.white, 3);
            AudioHub.I.Play(Sfx.Hit, 0.4f, 1.2f);
            if (hp > 0) return true;
            Vfx.I.Fireball(transform.position, 1.7f, new Color(1f, 0.6f, 0.25f));
            Breakup.I.Wreck(hulk, transform.position, new Vector3(0f, 0f, -3f), 1.3f, 1.4f, 0.4f, 22);
            AudioHub.I.Play(Sfx.Boom, 0.8f, 0.9f);
            game.AddScore(500, transform.position);
            Remove();
            return true;
        }

        void OnDestroy() => Wrecks.Release(gameObject);
    }

    /// <summary>
    /// Stage 9, THE STALKER: the beacon itself. An alien war machine that hung there folded: a hooded armoured head carrying one great
    /// searchlight, a collar of black plates below it, and three long many-jointed legs on which it stands up. It sows the ring with
    /// sleeping mines, then turns its light round it: whatever lies in the light wakes and goes off. The back of the head is only a thin
    /// shutter, so stay behind the beam and shoot that. Between lights it walks over you. Halved, it sows again behind its own light and
    /// turns back. When the light is shot out it throws off its shell and goes on all its legs: Stalker.Second.cs (RSG-T313).
    /// </summary>
    public sealed partial class Stalker : KitBoss
    {
        static readonly Color Black = new Color(0.055f, 0.06f, 0.08f), Slate = new Color(0.1f, 0.11f, 0.14f), Rust = new Color(0.34f, 0.095f, 0.045f), Light = new Color(1f, 0.9f, 0.62f), Burnt = new Color(1f, 0.45f, 0.14f), Seam = new Color(0.1f, 0.75f, 1f);
        const float Half = 0.42f, Tilt = 32f;

        /// <summary>Open while the light is up, and only to shots from behind it.</summary>
        sealed class Behind : Lock
        {
            public bool Lit;
            public override bool Open(Part p) => Lit;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Lit && boss is Stalker l ? Tunnel.Wrap(l.facing + Mathf.PI) : float.NaN;
        }

        readonly Transform[] hips = new Transform[3], knees = new Transform[3], ankles = new Transform[3], slats = new Transform[3];
        readonly Vector3[] feet = new Vector3[3], stepFrom = new Vector3[3], stepTo = new Vector3[3];
        readonly float[] stepAt = { 9f, 9f, 9f };
        readonly Skeleton.Hinge[] doors = new Skeleton.Hinge[2];
        readonly Skeleton.Spring[] ruff = new Skeleton.Spring[10];
        readonly List<Transform> cracks = new List<Transform>();
        Transform[] collar;
        Transform tower, head, beam, backlight;
        MeshRenderer glass, halo;
        MeshRenderer[] shafts;
        Material shaft;
        Behind back;
        bool lightUp;
        float facing = -Mathf.PI * 0.5f, glow, wantGlow, clock, stride, risen, fell, trod, nextStep;
        int foot;
        Skeleton.Spring3 stance, sway;
        Skeleton.Spring slat;

        protected override float Grade => 0.45f;
        protected override float Uptime => 0.55f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- its body, which the stage's own beacon shares

        static Material Plated(Color c, float r, float tile = 0.3f) => Skins.Of(Surface.Plate, c, r * tile, 0.06f, new Color(0.9f, 0.75f, 0.4f) * 0.5f);

        static Transform Node(Transform on, string name, Vector3 at)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            return t;
        }

        /// <summary>The tower, hanging below a lens at the node's own place: a neck, shoulders, and a long twisted blade of a trunk
        /// that runs out to a point. r is the whole thing's scale.</summary>
        public static void Trunk(Transform on, float r)
        {
            // Six-sided rings, each turned a little further than the last.
            float[] y = { -0.22f, -0.36f, -0.44f, -0.56f, -0.7f, -0.9f, -1.12f, -1.34f }, w = { 0.13f, 0.15f, 0.27f, 0.31f, 0.24f, 0.17f, 0.1f, 0.015f };
            Vector3 P(int i, int k, float more) { float a = (k + i * 0.28f) * Mathf.PI / 3f; return new Vector3(Mathf.Cos(a) * w[i] * more, y[i], Mathf.Sin(a) * w[i] * more * 0.85f) * r; }
            var trunk = new Sculpt();
            var rings = new List<Vector3[]>();
            for (int i = 0; i < y.Length; i++) { var g = new Vector3[6]; for (int k = 0; k < 6; k++) g[k] = P(i, k, 1f); rings.Add(g); }
            Forms.Loft(trunk, rings);
            Forms.Put(on, "Trunk", trunk, Plated(Black * 1.25f, r));
            // A blade down each edge, broken into scales.
            Sculpt blades = new Sculpt(), veins = new Sculpt();
            for (int k = 0; k < 6; k++)
                for (int i = 2; i < 7; i++)
                {
                    Vector3 a = P(i, k, 0.98f), b = P(i + 1, k, 0.98f), o = P(i, k, 1.34f) + new Vector3(0f, -0.075f * r, 0f);
                    blades.Sheet(a, o, Vector3.Lerp(o, b, 0.6f), b);
                    if (k % 2 == 0 && i < 6) veins.Beam(Vector3.Lerp(P(i, k, 1.01f), P(i, k + 1, 1.01f), 0.5f) + new Vector3(0f, -0.02f, 0f) * r, Vector3.Lerp(P(i + 1, k, 1.02f), P(i + 1, k + 1, 1.02f), 0.5f) + new Vector3(0f, 0.03f, 0f) * r, 0.014f * r);
                }
            Forms.Put(on, "Blades", blades, Plated(Slate, r));
            Forms.Put(on, "Veins", veins, Look.Glow(Light, 1.2f));
        }

        /// <summary>Ten plates round the neck, hinged at their tops; each hangs down and out from its node.</summary>
        public static Transform[] Collar(Transform on, float r)
        {
            var all = new Transform[10];
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i] = Node(on, "Collar Plate", new Vector3(0f, -0.27f * r, 0f));
                t.localRotation = Quaternion.Euler(0f, i * 36f + 18f, 0f);
                // Along -z from the neck, then down: a broad scale with a keel, running out to a point.
                float z = 0.15f, l = 0.4f + 0.09f * (i % 2);
                Vector3 a = new Vector3(-0.055f, 0f, -z), b = new Vector3(0.055f, 0f, -z), c = new Vector3(0.1f, -l * 0.42f, -z - 0.13f), d = new Vector3(-0.1f, -l * 0.42f, -z - 0.13f), e = new Vector3(0f, -l, -z - 0.17f), top = new Vector3(0f, -0.02f, -z - 0.05f), mid = new Vector3(0f, -l * 0.42f, -z - 0.19f);
                var p = new Sculpt().Sheet(a * r, top * r, mid * r, d * r).Sheet(top * r, b * r, c * r, mid * r).Sheet(d * r, mid * r, e * r, e * r).Sheet(mid * r, c * r, e * r, e * r);
                Forms.Put(t, "Plate", p, Plated(i % 2 == 0 ? Slate : Rust, r));
            }
            return all;
        }

        /// <summary>The head on its node, the light going out along +x and leaning toward the ring: housing, lens, iris, and an armoured hood
        /// of lapped plates, cut away on the near side so the lens shows.</summary>
        public static void Lens(Transform on, float r, out MeshRenderer glass, out Transform bowl)
        {
            bowl = Node(on, "Bowl", Vector3.zero);
            bowl.localRotation = Quaternion.Euler(0f, Tilt, 0f);
            Quaternion along = Quaternion.Euler(0f, 0f, -90f);      // a lathe's y becomes the way the light goes
            var shell = new Sculpt().Lathe(new[] { new Vector2(0.05f, -0.3f), new Vector2(0.18f, -0.27f), new Vector2(0.31f, -0.13f), new Vector2(0.37f, 0.03f), new Vector2(0.39f, 0.15f), new Vector2(0.33f, 0.17f), new Vector2(0.31f, 0.06f) }.Scaled(r), 16, Vector3.zero, along);
            Forms.Put(bowl, "Housing", shell, Plated(Black * 1.35f, r));
            Transform g = MeshKit.Child(bowl, "Glass", MeshKit.Ico(0.315f * r, 3), Look.Lit(Light, 0.3f), new Vector3(0.05f * r, 0f, 0f), Vector3.zero).transform;
            g.localScale = new Vector3(0.5f, 1f, 1f);
            glass = g.GetComponent<MeshRenderer>();
            Sculpt ribs = new Sculpt(), crown = new Sculpt(), brow = new Sculpt();
            for (int i = 0; i < 10; i++)
            {
                Quaternion q = Quaternion.Euler(i * 36f, 0f, 0f);
                // Shutter leaves over the edge of the lens, and hoops down the housing.
                ribs.Sheet(q * new Vector3(0.17f, 0.37f, -0.09f) * r, q * new Vector3(0.17f, 0.37f, 0.09f) * r, q * new Vector3(0.225f, 0.2f, 0.035f) * r, q * new Vector3(0.225f, 0.21f, -0.05f) * r);
                ribs.Tube(new[] { q * new Vector3(0.14f, 0.4f, 0f) * r, q * new Vector3(-0.02f, 0.39f, 0f) * r, q * new Vector3(-0.17f, 0.28f, 0f) * r, q * new Vector3(-0.29f, 0.1f, 0f) * r }, new[] { 0.022f * r, 0.024f * r, 0.02f * r, 0.012f * r }, 5);
if ((q * Vector3.up).z < -0.5f) continue;
                crown.Box(q * new Vector3(0.1f, 0.445f, 0f) * r, new Vector3(0.36f, 0.05f, 0.27f) * r, q * Quaternion.Euler(0f, 0f, 7f)).Box(q * new Vector3(-0.13f, 0.385f, 0f) * r, new Vector3(0.2f, 0.05f, 0.2f) * r, q * Quaternion.Euler(0f, 0f, 33f));
                brow.Box(q * new Vector3(0.36f, 0.475f, 0f) * r, new Vector3(0.26f, 0.035f, 0.21f) * r, q * Quaternion.Euler(0f, 0f, 3f));
            }
            Forms.Put(bowl, "Iris", ribs, Plated(Slate, r));
            Forms.Put(bowl, "Brow", brow, Plated(Rust, r));
            Forms.Put(bowl, "Hood", crown, Plated(Slate * 1.2f, r));
        }

        const float Thigh = 0.95f, Shin = 1f, Shank = 0.8f;

        /// <summary>One leg of three bones, each along its node's +x: an armoured thigh, a shin with a ram down it, and a long shank that
        /// runs out to a spike between two toes.</summary>
        static void Leg(Transform on, float r, int i, out Transform hip, out Transform knee, out Transform ankle)
        {
            hip = Node(on, "Hip", HipAt(i) * r);
            Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z) * r;
            float[] F(params float[] f) { for (int n = 0; n < f.Length; n++) f[n] *= r; return f; }
            Material bones = Plated(Black * 1.4f, r), plates = Plated(Slate, r), lit = Look.Glow(Light, 1.2f);
            Sculpt bone = new Sculpt(), plate = new Sculpt(), vein = new Sculpt();
            bone.Lump(Vector3.zero, Vector3.one * 0.11f * r, Quaternion.identity, 0f, 9, 6).Tube(new[] { Vector3.zero, V(0.3f, 0.02f), V(0.7f, 0.02f), V(Thigh, 0f) }, F(0.06f, 0.075f, 0.055f, 0.045f), 6);
            for (int k = 0; k < 4; k++) plate.Box(V(0.18f + 0.19f * k, 0.065f, -0.03f), V(0.23f, 0.05f, 0.17f - 0.018f * k), Quaternion.Euler(0f, 0f, 9f)).Box(V(0.18f + 0.19f * k, 0f, -0.08f), V(0.2f, 0.12f, 0.03f), Quaternion.Euler(0f, 6f, 5f));
            bone.Tube(new[] { V(0.2f, -0.09f), V(0.84f, -0.07f) }, F(0.026f, 0.026f), 6).Tube(new[] { V(0.5f, -0.085f), V(0.97f, -0.062f) }, F(0.015f, 0.015f), 6);
            vein.Beam(V(0.14f, -0.045f, -0.09f), V(0.86f, -0.04f, -0.065f), 0.011f * r);
            Forms.Put(hip, "Thigh", bone, bones);
            Forms.Put(hip, "Scales", plate, plates);
            Forms.Put(hip, "Vein", vein, lit);

            knee = Node(hip, "Knee", V(Thigh, 0f));
            Sculpt shin = new Sculpt(), greave = new Sculpt(), guard = new Sculpt(), thread = new Sculpt();
            // A round joint with its pin, and a guard over it.
            shin.Tube(new[] { V(0f, 0f, -0.09f), V(0f, 0f, 0.09f) }, F(0.085f, 0.085f), 10).Tube(new[] { V(0f, 0f, -0.115f), V(0f, 0f, 0.115f) }, F(0.04f, 0.04f), 8).Tube(new[] { Vector3.zero, V(0.35f, 0.03f), V(0.75f, 0.01f), V(Shin, 0f) }, F(0.05f, 0.06f, 0.045f, 0.036f), 6);
            guard.Box(V(-0.05f, 0.095f), V(0.2f, 0.045f, 0.16f), Quaternion.Euler(0f, 0f, 24f));
            for (int k = 0; k < 4; k++) greave.Box(V(0.2f + 0.19f * k, 0.062f - 0.007f * k), V(0.24f, 0.04f, 0.14f - 0.016f * k), Quaternion.Euler(0f, 0f, 8f)).Box(V(0.22f + 0.19f * k, 0f, -0.062f + 0.005f * k), V(0.19f, 0.085f, 0.025f), Quaternion.Euler(0f, 6f, 0f));
            shin.Tube(new[] { V(0.12f, -0.08f), V(0.66f, -0.055f) }, F(0.022f, 0.022f), 6).Tube(new[] { V(0.4f, -0.068f), V(0.98f, -0.045f) }, F(0.012f, 0.012f), 6);
            thread.Beam(V(0.1f, 0.03f, -0.08f), V(0.92f, 0.02f, -0.056f), 0.01f * r);
            Forms.Put(knee, "Shin", shin, bones);
            Forms.Put(knee, "Greaves", greave, plates);
            Forms.Put(knee, "Knee Guard", guard, Plated(Rust, r));
            Forms.Put(knee, "Vein", thread, lit);

            ankle = Node(knee, "Ankle", V(Shin, 0f));
            Sculpt shank = new Sculpt(), blade = new Sculpt();
            shank.Tube(new[] { V(0f, 0f, -0.07f), V(0f, 0f, 0.07f) }, F(0.06f, 0.06f), 10).Tube(new[] { Vector3.zero, V(0.25f, 0.012f), V(0.58f, 0f), V(Shank, 0f) }, F(0.036f, 0.046f, 0.03f, 0f), 6);
            for (int k = 0; k < 3; k++) blade.Box(V(0.13f + 0.17f * k, 0.05f - 0.008f * k), V(0.2f, 0.03f, 0.1f - 0.018f * k), Quaternion.Euler(0f, 0f, 9f));
            for (int k = -1; k <= 1; k += 2) shank.Tube(new[] { V(0.56f, 0f, k * 0.02f), V(0.64f, 0.01f, k * 0.1f), V(0.77f, 0f, k * 0.13f) }, F(0.028f, 0.022f, 0f), 5);
            Forms.Put(ankle, "Shank", shank, bones);
            Forms.Put(ankle, "Blades", blade, plates);
        }

        static Vector3 HipAt(int i) => new Vector3(i == 0 ? -0.24f : i == 1 ? 0.24f : 0.05f, -0.52f, i == 2 ? 0.26f : -0.06f);
        /// <summary>Where each foot stands, in the hull's own scale: two wide in front, one behind.</summary>
        static Vector3 FootAt(int i) => i == 2 ? new Vector3(0.12f, -1.5f, 0.95f) : new Vector3(i == 0 ? -1.3f : 1.3f, -1.55f, -0.1f);

        /// <summary>A leg folded up against the tower. The left one is the right one in a mirror.</summary>
        static void Fold(int i, Transform hip, Transform knee, Transform ankle)
        {
            hip.localScale = new Vector3(1f, 1f, i == 0 ? -1f : 1f);
            hip.localRotation = Quaternion.Euler(0f, 0f, 90f - (i == 0 ? -9f : i == 2 ? 4f : 9f)) * Quaternion.Euler(i == 0 ? 180f : 0f, 0f, 0f);
            knee.localRotation = Quaternion.Euler(0f, 0f, -172f);
            ankle.localRotation = Quaternion.Euler(0f, 0f, 4f);
        }

        /// <summary>The leg from folded (0) to standing with its spike at a place in the hull's space (1). The shank comes down steep, and the
        /// thigh and shin find their own angles to it.</summary>
        static void Stand(int i, Transform hip, Transform knee, Transform ankle, float r, Vector3 tip, float up, Vector3 plant = default)
        {
            Fold(i, hip, knee, ankle);
            if (up <= 0f) return;
            Vector3 root = hip.localPosition, line = tip - root, pole = i == 0 ? new Vector3(-1f, 1.4f, 0f) : i == 1 ? new Vector3(1f, 1.4f, 0f) : new Vector3(0.5f, 1.4f, 0.9f);
            Vector3 x = line.normalized, y = Vector3.ProjectOnPlane(pole, x).normalized;
            // Everything lies in the plane of x (hip to spike) and y (out and up).
            Vector2 In(Vector3 v) => new Vector2(Vector3.Dot(v, x), Vector3.Dot(v, y));
            Vector2 down = In(plant != default ? plant : new Vector3(-0.22f * Mathf.Sign(HipAt(i).x), -1f, i == 2 ? -0.2f : 0f)).normalized, at = In(line) - down * Shank * r;
            float a = Thigh * r, b = Shin * r, d = Mathf.Clamp(at.magnitude, Mathf.Abs(a - b) + 0.05f, a + b - 0.01f);
            float to = Mathf.Atan2(at.y, at.x), open = Mathf.Acos(Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f)), one = to + open;
            Vector2 k = new Vector2(Mathf.Cos(one), Mathf.Sin(one)) * a, end = new Vector2(Mathf.Cos(to), Mathf.Sin(to)) * d;
            float two = Mathf.Atan2(end.y - k.y, end.x - k.x), three = Mathf.Atan2(down.y, down.x);
            Vector3 along = x * Mathf.Cos(one) + y * Mathf.Sin(one), over = y * Mathf.Cos(one) - x * Mathf.Sin(one);
            hip.localRotation = Quaternion.Slerp(hip.localRotation, Quaternion.LookRotation(along, over) * Quaternion.Euler(0f, -90f, 0f), up);
            knee.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-172f, Mathf.DeltaAngle(0f, (two - one) * Mathf.Rad2Deg), up));
            ankle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(4f, Mathf.DeltaAngle(0f, (three - two) * Mathf.Rad2Deg), up));
        }

        /// <summary>The three legs clasped round the tower, for the beacon before it stands.</summary>
        public static void Folded(Transform on, float r)
        {
            for (int i = 0; i < 3; i++) { Leg(on, r, i, out Transform hip, out Transform knee, out Transform ankle); Fold(i, hip, knee, ankle); }
            Transform[] plates = Collar(on, r);
            foreach (Transform p in plates) p.localRotation *= Quaternion.Euler(10f, 0f, 0f);
        }

        /// <summary>A fan of light from (0, 0, 1) out through the ring at z = 0 and a little past it, soft at its sides; for a
        /// <see cref="Look.Particle"/> material. x and y are in ring radii.</summary>
        public static Mesh Fan(float half, float bright)
        {
            const int Across = 8, Along = 10;
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var idx = new List<int>();
            for (int i = 0; i <= Along; i++)
                for (int j = 0; j <= Across; j++)
                {
                    float k = i / (float)Along, s = j / (float)Across * 2f - 1f, a = s * half, r = k * 1.75f;
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 1f - k * 1.03f));
                    c.Add(new Color(1f, 1f, 1f, bright * (1f - s * s) * Mathf.Lerp(1f, 0.3f, k)));
                    uv.Add(Vector2.one * 0.5f);
                    if (i == Along || j == Across) continue;
                    int m = v.Count - 1, n = m + Across + 1;
                    idx.AddRange(new[] { m, n, m + 1, m + 1, n, n + 1 });
                }
            var mesh = new Mesh { name = "fan" };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(idx, 0);
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 6f);
            return mesh;
        }

        // ---------------------------------------------------------------- built for the fight

        protected override void Build()
        {
            Body.Radius = R * 0.5f;
            backlight = Around.Backlight(Hull, new Color(0.36f, 0.48f, 0.72f), 0.46f, R * 3.6f);
            tower = Node(Hull, "Tower", Vector3.zero);
            Trunk(tower, R);
            collar = Collar(tower, R);
            for (int i = 0; i < 3; i++) { Leg(Hull, R, i, out hips[i], out knees[i], out ankles[i]); feet[i] = stepFrom[i] = stepTo[i] = FootAt(i) * R; }
            head = Node(Hull, "Head", Vector3.zero);
            Lens(head, R, out glass, out Transform bowl);
            // Two armoured doors over the lens: shut until it means to look at you.
            for (int i = 0; i < 2; i++)
            {
                float k = i * 2 - 1;
                Transform door = Node(bowl, "Lamp Door", new Vector3(0.3f, k * 0.385f, -0.02f) * R);
                var leaf = new Sculpt().Box(new Vector3(0.18f, k * 0.02f, 0f) * R, new Vector3(0.36f, 0.045f, 0.46f) * R).Box(new Vector3(0.17f, k * 0.055f, 0f) * R, new Vector3(0.22f, 0.03f, 0.3f) * R).Box(new Vector3(0f, 0f, 0f), new Vector3(0.07f, 0.08f, 0.5f) * R);
                var ribs = new Sculpt();
                for (int n = -1; n <= 1; n++) ribs.Box(new Vector3(0.18f, k * 0.075f, n * 0.13f) * R, new Vector3(0.3f, 0.02f, 0.03f) * R);
                Forms.Put(door, "Leaf", leaf, Plated(Slate * 1.15f, R));
                Forms.Put(door, "Ribs", ribs, Plated(Rust, R));
                doors[i] = Bones.Bend(door, Vector3.forward * -k, -14f, 100f, 2f, 0.65f);
                doors[i].Snap(88f);
            }
            // The back of it: a shutter box with three thin slats over the light inside.
            var box = new Sculpt();
            for (int s = -1; s <= 1; s += 2) box.Box(new Vector3(-0.36f, s * 0.255f, -0.16f) * R, new Vector3(0.24f, 0.05f, 0.3f) * R, Quaternion.Euler(0f, 0f, s * 8f)).Tube(new[] { new Vector3(-0.42f, s * 0.26f, -0.16f) * R, new Vector3(-0.5f, s * 0.285f, -0.17f) * R, new Vector3(-0.57f, s * 0.27f, -0.18f) * R }, new[] { 0.035f * R, 0.025f * R, 0f }, 5);
            box.Box(new Vector3(-0.27f, 0f, -0.12f) * R, new Vector3(0.05f, 0.5f, 0.26f) * R);
            Forms.Put(head, "Shutter Box", box, Plated(Slate, R));
            for (int i = 0; i < 3; i++)
            {
                slats[i] = Node(head, "Slat", new Vector3(-0.45f, (i - 1) * 0.16f, -0.2f) * R);
                Forms.Put(slats[i], "Thin Plate", new Sculpt().Box(Vector3.zero, new Vector3(0.035f, 0.15f, 0.26f) * R, Quaternion.Euler(0f, 0f, 8f)), Plated(Slate * 1.7f, R, 0.2f));
            }
            for (int i = 0; i < 7; i++)
            {
                // Cracks in the lens, for when it is hurt.
                float a = i * 0.9f + 0.3f;
                var c = new Sculpt();
                Vector3 at = new Vector3(0.21f, Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.05f);
                for (int k = 0; k < 3; k++) { float b = a + 0.5f * Mathf.Sin(i * 3f + k * 2f), q = 0.12f + 0.09f * k; Vector3 to = new Vector3(0.21f - 0.045f * k, Mathf.Cos(b) * q, Mathf.Sin(b) * q); c.Beam(at * R, to * R, 0.014f * R); at = to; }
                Transform t = Forms.Put(bowl, "Crack", c, Look.Glow(Color.white, 2.2f));
                t.gameObject.SetActive(false);
                cracks.Add(t);
            }
            halo = MeshKit.Child(Hull, "Halo", Look.HaloCard, Look.Halo(Light, 1f), new Vector3(0f, 0f, -R * 0.5f), Vector3.zero, R * 2f).GetComponent<MeshRenderer>();
            Heart("Shutter", 100, Seam, R * 0.13f, -R * 0.3f);
            for (int i = -1; i <= 1; i++) Lamp(Core.T, MeshKit.Box(new Vector3(0.24f, R * 0.13f, R * 0.24f)), new Vector3(-R * 0.03f, i * R * 0.15f, 0.2f));
            beam = NewNode("Beam");
            shaft = Look.Particle(1f);
            shaft.SetFloat("_Cull", 0f);
            shafts = new MeshRenderer[3];
            for (int i = 0; i < 3; i++) shafts[i] = MeshKit.Make("Shaft", Fan(Half * (1f - 0.35f * i), 0.36f), shaft, beam).GetComponent<MeshRenderer>();
            Guard(back = new Behind(), Core);
            BuildLow(bowl);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            Sleepers field = Sleepers.Create(G.HazardRoot, G.Player.Angle, Halved ? 11 : 9, () => CentrePos);
            G.AddHazard(field);
            yield return Wait(1.7f);
            // The light comes round to you and warms up. That is the time to get behind it.
            float from = facing, turn = Tunnel.Delta(facing, G.Player.Angle);
            wantGlow = 0.35f;
            Step(1);
            AudioHub.I.Play(Sfx.Warning, 0.6f, 0.7f);
            for (float t = 0f; t < 1.15f; t += Time.deltaTime) { facing = Tunnel.Wrap(from + turn * Tunnel.EaseInOut(t / 0.45f)); yield return null; }
            wantGlow = 1f;
            AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.5f);
            float way = Random.value < 0.5f ? -1f : 1f, rate = Halved ? 1.35f : 1.05f;
            yield return Turn(field, way * rate, Tunnel.TwoPi * (Halved ? 0.8f : 1.15f));
            if (Halved)
            {
                // More of them, laid behind the light where you are, and back it comes.
                wantGlow = 0.45f;
                field.Sow(facing + Mathf.PI, 9, 0.55f);
                AudioHub.I.Play(Sfx.Warning, 0.7f, 0.9f);
                yield return Wait(1.3f);
                wantGlow = 1f;
                yield return Turn(field, -way * rate, Tunnel.TwoPi * 1.05f);
            }
            back.Lit = false;
            wantGlow = 0f;
            field.Finish();
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.6f);
            yield return Wait(0.7f);
            yield return StepOver();
        }

        IEnumerator Turn(Sleepers field, float rate, float sweep)
        {
            float shot = 1.5f, ease = 0f;
            for (float gone = 0f; gone < sweep;)
            {
                ease = Mathf.Min(1f, ease + Time.deltaTime * 1.5f);
                float d = Mathf.Abs(rate) * ease * Time.deltaTime;
                gone += d;
                facing = Tunnel.Wrap(facing + Mathf.Sign(rate) * d);
                field.Shine(facing, Half);
                // It steps round after its own light, one leg at a time.
                trod += d;
                if (trod > 1.05f) { trod = 0f; Step(rate > 0f ? 1 : 2); }
                if (!back.Lit && gone / Mathf.Abs(rate) > 0.6f) back.Lit = true;      // the shutter drops once the light is up
                shot -= Time.deltaTime;
                if (shot <= 0f) { shot = Halved ? 1.7f : 2.2f; StartCoroutine(AimedBurst(() => CentrePos + new Vector3(0f, -R * 0.6f, -2f), Halved ? 3 : 2, 0.16f, 13f)); }
                yield return null;
            }
        }

        /// <summary>The next leg lifts, reaches the way the light is going, and comes down.</summary>
        void Step(int onward)
        {
            foot = (foot + onward) % 3;
            stepAt[foot] = 0f;
            stepFrom[foot] = feet[foot];
            stepTo[foot] = (FootAt(foot) + new Vector3(0.13f * Mathf.Cos(facing), 0.05f * Mathf.Sin(facing), Random.Range(-0.06f, 0.06f))) * R;
        }

        /// <summary>It draws itself up out of the lane and walks over it: three legs come down through the ring. Stand between two.</summary>
        IEnumerator StepOver()
        {
            stride = 1f;
            yield return Glide(1f, Mathf.PI * 0.5f, 2.7f, Z - 1f);
            for (int i = 0; i < (Halved ? 2 : 1); i++)
            {
                G.AddHazard(Legs(Mathf.Clamp(Mathf.Cos(G.Player.Angle), -0.9f, 0.9f), i));
                yield return Wait(2.4f);
            }
            yield return Wait(0.5f);
            stride = 0f;
            yield return Home(1.1f);
        }

        Obstacle Legs(float x, int seed)
        {
            var look = new ObstacleLook { Skin = Skin.Slab, Body = Slate, Trim = Black };
            Obstacle o = Obstacle.Create(G.HazardRoot, "Legs", look, 15f, 0.22f, 400);
            // One where you are, then the next two either side, each down a beat after the last.
            float[] at = { x, x - 0.86f, x + 0.86f };
            for (int i = 0; i < 3; i++)
            {
                float land = 1.35f - 0.22f * i;
                bool thud = false;
                o.Bar(new Vector2(at[i], -1.65f), new Vector2(at[i], 2.6f), 0.095f, t =>
                {
                    if (!thud && t < land + 0.02f && t > 0f) { thud = true; AudioHub.I.Play(Sfx.Boom, 0.6f, 0.5f); Juice.I.Shake(0.2f); }
                    float up = Mathf.Clamp01((t - land) / 0.7f);
                    return new Obstacle.Pose { Shift = new Vector2(0f, 4.4f * up * up), Warn = Mathf.Clamp01(land + 0.7f - t) };
                });
            }
            Material plate = Skins.Grown(Surface.Plate, Slate * 1.1f, 0.4f, 0.12f), bone = Skins.Grown(Surface.Plate, Black * 1.6f, 0.3f, 0.1f);
            o.Dress((on, i) =>
            {
                // x runs up the leg: the same shin that is standing over you, plated, barbed and lit down its front.
                Act01A.Weld(on, "stalker-shin", bone, s => s.Tube(new[] { new Vector3(-2.125f, 0f, 0f), new Vector3(-1.5f, 0f, 0f), new Vector3(0.4f, 0f, 0f), new Vector3(2.12f, 0f, 0f) }, new[] { 0.05f, 0.085f, 0.095f, 0.095f }, 6).Lump(new Vector3(1.4f, 0f, 0f), new Vector3(0.15f, 0.12f, 0.15f), Quaternion.identity, 0.06f));
                Act01A.Weld(on, "stalker-scales", plate, s => { for (int k = 0; k < 9; k++) s.Box(new Vector3((k - 4) * 0.45f, 0f, -0.1f), new Vector3(0.36f, 0.16f, 0.04f), Quaternion.Euler(0f, 7f, 0f)); });
                Act01A.Weld(on, "stalker-thread", Look.Glow(Light, 1.2f), s => s.Box(new Vector3(0f, 0f, -0.128f), new Vector3(3.9f, 0.014f, 0.014f)));
            }, true);
            return o.From(46f);
        }

        protected override void OnLit(Part p, bool lit) { if (lit) AudioHub.I.Play(Sfx.Ping, 0.6f, 0.5f); }

        protected override void OnHalved()
        {
            // Half its collar goes and the lens cracks: from here on it burns a dirty orange.
            for (int i = 0; i < collar.Length; i += 2)
            {
                Breakup.I.Wreck(collar[i], CentrePos + new Vector3(0f, -R * 0.4f, 0f), new Vector3(0f, -2f, -1f), 1.5f, 1.7f, 0.4f, 5);
                collar[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < 4; i++) cracks[i].gameObject.SetActive(true);
            Vfx.I.Fireball(CentrePos + new Vector3(0f, -R * 0.4f, -2f), 2f, Burnt);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.1f);
            Juice.I.Shake(0.5f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            clock += dt;
            if (Form == 2) { PoseLow(dt); return; }
            // It arrives as the beacon it was, folded and low, and stands up.
            if (State == St.Intro) { if (CurrentZ < 40f) risen = Mathf.MoveTowards(risen, 1f, dt * 0.55f); }
            else if (State == St.Fight) risen = Mathf.MoveTowards(risen, 1f, dt * 0.9f);
            float up = Tunnel.EaseInOut(risen);
            CoreOpen = State != St.Dying && back.Open(Core);
            glow = Mathf.MoveTowards(glow, wantGlow, dt * 2.6f);
            Shine();
            if (State != St.Dying) Walk(dt, up);
            for (int i = 0; i < 3; i++) Stand(i, hips[i], knees[i], ankles[i], R, Quaternion.Inverse(Hull.localRotation) * (feet[i] - Hull.localPosition), up);
            // The collar stands open while the light is up, plate after plate, and claps shut with it.
            for (int i = 0; i < collar.Length; i++)
            {
                ruff[i].Tick(wantGlow > 0.9f ? -34f : wantGlow > 0f ? -12f : 9f, 1.3f + 0.12f * (i * 3 % 10), 0.6f, dt);
                collar[i].localRotation = Quaternion.Euler(0f, i * 36f + 18f, 0f) * Quaternion.Euler(ruff[i].At, 0f, 0f);
            }
            for (int i = 0; i < 2; i++) doors[i].Aim = wantGlow > 0.9f ? -8f : wantGlow > 0f ? 38f : 88f;
            if (State == St.Dying) return;
            tower.localRotation = Quaternion.Euler(sway.At);
            head.localRotation = Quaternion.Euler(0f, 0f, facing * Mathf.Rad2Deg);
            slat.Tick(CoreOpen ? 1f : 0f, 3f, 0.6f, dt);
            for (int i = 0; i < 3; i++) slats[i].localPosition = new Vector3(-0.45f - 0.05f * glow, (i - 1) * (0.16f + 0.1f * slat.At), -0.2f + slat.At * (i == 1 ? 0.2f : 0.05f)) * R;
            Core.T.localRotation = head.localRotation;
            Core.T.localPosition = Hull.localPosition + head.localRotation * new Vector3(-R * 0.41f, 0f, 0f) + Vector3.back * R * 0.22f;
        }

        /// <summary>The feet stay where they are put; the body rides between them, dropping its weight on the ones that are down.</summary>
        void Walk(float dt, float up)
        {
            bool striding = stride > 0f;
            if (striding && (nextStep -= dt) <= 0f) { nextStep = 0.62f; Step(1); }
            float lasts = striding ? 0.55f : 0.42f;
            Vector3 lean = Vector3.zero;
            for (int i = 0; i < 3; i++)
            {
                if (stepAt[i] >= lasts) continue;
                stepAt[i] += dt;
                float u = Mathf.Clamp01(stepAt[i] / lasts);
                // Quick off the ground, over, and planted.
                feet[i] = Vector3.Lerp(stepFrom[i], stepTo[i], Tunnel.EaseInOut(u)) + Vector3.up * (Mathf.Sin(Mathf.PI * Mathf.Sqrt(u)) * R * (striding ? 0.55f : 0.2f));
                lean = new Vector3(-FootAt(i).x * 0.09f, 0.03f, 0f) * R;
                if (u >= 1f)
                {
                    stance.Kick(Vector3.down * (striding ? 4f : 2f));
                    sway.Kick(new Vector3(striding ? 26f : 12f, 0f, 0f));
                    AudioHub.I.Play(Sfx.Hit, striding ? 0.5f : 0.25f, 0.5f);
                }
            }
            // Low and braced behind the light; tall when it walks.
            float tall = striding ? 0.3f : wantGlow > 0.9f ? -0.1f : 0f;
            stance.Tick(lean + Vector3.up * R * (tall - 0.75f * (1f - up)), 1.1f, 0.7f, dt);
            sway.Tick(new Vector3(wantGlow > 0f ? -5f * Mathf.Sin(facing) : 0f, 0f, wantGlow > 0f ? 5f * Mathf.Cos(facing) : 0f), 0.9f, 0.75f, dt);
            Hull.localPosition = stance.At;
        }

        void Shine()
        {
            Color c = Halved ? Burnt : Light;
            Look.Fade(glass, c * (0.4f + 0.45f * glow), c * (0.22f + 0.95f * glow), 0.999f);
            Look.Fade(halo, c * (0.08f + 0.3f * glow), Color.black, 0.999f);
            halo.transform.localPosition = head.localRotation * new Vector3(R * 0.22f, 0f, 0f) + Vector3.back * R * 0.5f;
            beam.gameObject.SetActive(glow > 0.02f);
            // The fan starts at the lens and reaches out past the ring.
            beam.position = new Vector3(CentrePos.x, CentrePos.y, 0f);
            beam.localScale = new Vector3(Tunnel.RingRadius, Tunnel.RingRadius, Mathf.Max(1f, CurrentZ));
            beam.rotation = Quaternion.Euler(0f, 0f, facing * Mathf.Rad2Deg);
            float k = glow * (glow < 0.6f ? 0.6f + 0.4f * Mathf.Sin(clock * 22f) : 1f);
            foreach (MeshRenderer s in shafts) Look.Fade(s, c * k, Color.black, 0.999f);
        }

        /// <summary>The lens cracks from side to side, and for a second the whole lane is lit from wall to wall. Then it is dark,
        /// and what is left of it buckles at the knees and comes down.</summary>
        protected override IEnumerator Die()
        {
            if (Form == 2) { yield return DieLow(); yield break; }
            wantGlow = 0.5f;
            for (int i = 0; i < cracks.Count; i++)
            {
                cracks[i].gameObject.SetActive(true);
                AudioHub.I.Play(Sfx.Hit, 0.6f, 1.2f + 0.09f * i);
                Juice.I.Shake(0.1f);
                yield return Wait(0.14f);
            }
            lightUp = true;
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(0.7f);
            Juice.I.Flash(new Color(1f, 0.95f, 0.8f), 0.4f);
            MeshRenderer sun = MeshKit.Child(transform, "Last Light", Look.HaloCard, Look.Halo(Light, 1f), new Vector3(0f, 0f, 4f), Vector3.zero, 110f).GetComponent<MeshRenderer>();
            wantGlow = glow = 1f;
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t * 8f) * (1f - Tunnel.EaseInOut((t - 0.8f) / 0.9f));
                Lighting.Flood = new Color(1.3f, 1.2f, 0.95f) * k;       // RSG-T323
                Look.Fade(sun, Light * (0.42f * k), Color.black, 0.999f);
                yield return null;
            }
            RestoreLight();
            Destroy(sun.gameObject);
            wantGlow = glow = 0f;
            Core.T.gameObject.SetActive(false);
            foreach (Transform c in cracks) c.gameObject.SetActive(false);
            Breakup.I.Wreck(head, CentrePos, new Vector3(0f, 1f, -1f), 1.6f, 1.9f, 0.4f, 34);
            Vfx.I.Fireball(CentrePos, 2.6f, Burnt);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.9f);
            head.gameObject.SetActive(false);
            // Headless, it stands a moment; then the knees go.
            yield return Wait(0.4f);
            Quaternion stood = Hull.localRotation;
            Vector3 from = Hull.localPosition;
            float bang = 0f;
            for (float t = 0f; t < 2.1f; t += Time.deltaTime)
            {
                float k = t / 2.1f;
                fell += Time.deltaTime * (1f + 17f * k * k);
                Hull.localRotation = stood * Quaternion.Euler(-18f * k, 0f, -44f * k * k * k);
                Hull.localPosition = from + new Vector3(2.5f * k, -fell, 4f * k);
                // The feet hold and the knees go; then one after another the feet are dragged down after it.
                for (int i = 0; i < 3; i++) { float late = t - 1.1f - 0.25f * i; if (late > 0f) feet[i] += new Vector3(-feet[i].x * 0.5f, -26f * late, 0f) * Time.deltaTime; }
                bang -= Time.deltaTime;
                if (bang <= 0f)
                {
                    bang = 0.24f;
                    Transform j = Random.value < 0.5f ? hips[Random.Range(0, 3)] : knees[Random.Range(0, 3)];
                    Vfx.I.Fireball(j.position, Random.Range(0.8f, 1.5f), Burnt);
                    AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.6f, 0.9f));
                }
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.45f);
            Juice.I.Shake(0.5f);
        }

        void RestoreLight() { if (lightUp) Lighting.Flood = Color.black; lightUp = false; }
        void OnDestroy() { RestoreLight(); if (beam != null) MeshKit.ReleaseOwned(beam.gameObject); if (shaft != null) Destroy(shaft); }
    }

    static class Profiles
    {
        /// <summary>A turning's outline, grown to size.</summary>
        public static Vector2[] Scaled(this Vector2[] line, float by) => Array.ConvertAll(line, p => p * by);
    }

    /// <summary>
    /// The Stalker's sowing: mines asleep just outside the ring, a blue eye shut on each. They do nothing there. In the light
    /// one opens a red eye, drops onto the ring and, half a second later, blows out its slice of it.
    /// </summary>
    public sealed class Sleepers : Hazard
    {
        const float Fuse = 0.8f, Blow = 0.28f, Slice = 0.27f, Rest = 1.34f, Throw = 0.9f;
        static readonly Color Asleep = new Color(0.15f, 0.55f, 1f), Awake = new Color(1f, 0.16f, 0.06f), Shell = new Color(0.62f, 0.68f, 0.78f), Horn = new Color(0.62f, 0.3f, 0.2f);
        sealed class One { public float Angle, Age, Gone, Woke = -1f; public Vector3 From; public Transform T; public Transform Flame; public MeshRenderer Ball, Eye, Halo; public MeshRenderer[] Horns; }
        static Material halo, fire;
        readonly List<One> all = new List<One>();
        Func<Vector3> from;
        bool finished;

        public static Sleepers Create(Transform parent, float first, int count, Func<Vector3> from)
        {
            var go = new GameObject("Sleepers");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<Sleepers>();
            s.from = from;
            for (int i = 0; i < count; i++) s.Lay(first + i * Tunnel.TwoPi / count, i * 0.06f);
            AudioHub.I.Play(Sfx.Flick, 0.8f, 0.6f);
            return s;
        }

        /// <summary>More of them, from this angle out to both sides.</summary>
        public void Sow(float centre, int count, float step)
        {
            for (int i = 0; i < count; i++) Lay(centre + (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * step, i * 0.05f);
            AudioHub.I.Play(Sfx.Flick, 0.8f, 0.7f);
        }

        void Lay(float angle, float late)
        {
            foreach (One o in all) if (o.Woke < 0f && Mathf.Abs(Tunnel.Delta(o.Angle, angle)) < 0.3f) return;
            var m = new One { Angle = Tunnel.Wrap(angle), Age = -late, From = from(), T = new GameObject("Sleeper").transform };
            m.T.SetParent(transform, false);
            DarkMines.Build(m.T, 0.95f, out m.Ball, out m.Horns, out MeshRenderer[] eyes, all.Count);
            m.Eye = eyes[0];
            if (halo == null) halo = Look.Halo(Asleep, 1f);
            m.Halo = MeshKit.Child(m.T, "Halo", Look.HaloCard, halo, new Vector3(0f, 0f, -0.7f), Vector3.zero, 4f).GetComponent<MeshRenderer>();
            // The blast itself is fire thrown when it goes; this is its light.
            m.Flame = new GameObject("Blast").transform;
            m.Flame.SetParent(transform, false);
            m.Flame.localPosition = Tunnel.Ring(angle);
            if (fire == null) fire = Look.Halo(new Color(1f, 0.5f, 0.15f), 1f);
            MeshKit.Child(m.Flame, "Glow", Look.HaloCard, fire, new Vector3(0f, 0f, 0.6f), Vector3.zero, 13f);
            m.Flame.gameObject.SetActive(false);
            m.T.localScale = Vector3.zero;
            all.Add(m);
        }

        /// <summary>The light is here now: what lies in it wakes.</summary>
        public void Shine(float angle, float half)
        {
            foreach (One m in all)
            {
                if (m.Woke >= 0f || m.Age < Throw || Mathf.Abs(Tunnel.Delta(angle, m.Angle)) > half) continue;
                m.Woke = 0f;
                AudioHub.I.Play(Sfx.Warning, 0.35f, 1.7f);
            }
        }

        /// <summary>The light is out: those never woken drop away.</summary>
        public void Finish() => finished = true;

        static bool Burning(One m) => m.Woke >= Fuse && m.Woke < Fuse + Blow;

        public override void Tick(float dt, Game game)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                One m = all[i];
                m.Age += dt;
                if (m.Woke >= 0f) m.Woke += dt;
                float k = Mathf.Clamp01(m.Age / Throw), out01 = Rest;
                if (m.Woke >= 0f) out01 = Mathf.Lerp(Rest, 1.04f, Tunnel.EaseInOut(m.Woke / (Fuse * 0.6f)));
                if (finished && m.Woke < 0f) out01 += m.Gone += dt * 2.2f;
                Vector3 to = Tunnel.Ring(m.Angle) * out01;
                // Thrown wide first, then on down to its place outside the ring: never across it.
                Vector3 way = Vector3.Lerp(m.From, to, Tunnel.EaseOut(Mathf.Clamp01(k * 1.8f)));
                m.T.position = new Vector3(way.x, way.y, Mathf.Lerp(m.From.z, to.z, k * k));
                bool gone = m.Woke >= Fuse;
                m.T.localScale = gone ? Vector3.zero : Vector3.one * (Mathf.Clamp01(m.Age * 5f) * (m.Woke >= 0f ? 1f + 0.16f * Mathf.Sin(m.Woke * 40f) : 1f));
                m.T.localRotation = Quaternion.Euler(0f, 0f, m.Angle * 60f + Mathf.Min(m.Age, 1f) * 200f);
                float up = m.Woke >= 0f ? 1f : 0f, breath = 0.55f + 0.25f * Mathf.Sin(m.Age * 2f);
                Look.Fade(m.Ball, Shell * (0.42f + 0.2f * up), Shell * (0.06f + 0.14f * up), 0.999f);
                foreach (MeshRenderer h in m.Horns) Look.Fade(h, Horn * (0.6f + 0.4f * up), Horn * 0.5f * up, 0.999f);
                Look.Fade(m.Eye, up > 0f ? Awake * 3f : Asleep * (1.3f * breath), Color.black, 0.999f);
                Look.Fade(m.Halo, up > 0f ? Awake * 0.8f : Asleep * (0.22f * breath), Color.black, 0.999f);
                bool burning = Burning(m);
                if (burning && !m.Flame.gameObject.activeSelf)
                {
                    m.Flame.gameObject.SetActive(true);
                    for (int n = 0; n < 3; n++) Vfx.I.Fireball(Tunnel.Ring(m.Angle) * (0.68f + 0.27f * n), 0.8f, new Color(1f, 0.55f, 0.2f));      // out along its whole slice
                    AudioHub.I.Play(Sfx.Boom, 0.8f, 0.9f);
                    Juice.I.Shake(0.16f);
                }
                if (burning)
                {
                    float b = (m.Woke - Fuse) / Blow;
                    m.Flame.localScale = Vector3.one * (Mathf.Clamp01(b * 8f + 0.3f) * (1f - b * b * b));
                    if (game.Player.Alive && Meets(m, (Vector2)game.Player.Position / Tunnel.RingRadius, HullHalf / Tunnel.RingRadius)) game.PlayerCrash();
                }
                if (m.Woke >= Fuse + Blow || (finished && m.Woke < 0f && out01 > 3f)) { Destroy(m.T.gameObject); Destroy(m.Flame.gameObject); all.RemoveAt(i); }
            }
            if (finished && all.Count == 0) Remove();
        }

        static bool Meets(One m, Vector2 p, float hull) => p.magnitude > 0.5f && Mathf.Abs(Tunnel.Delta(m.Angle, Mathf.Atan2(p.y, p.x))) < Slice + hull;

        public override bool Threatens(float angle, float within)
        {
            foreach (One m in all)
                if (m.Woke >= 0f && m.Woke < Fuse + Blow && Mathf.Abs(Tunnel.Delta(m.Angle, angle)) < Slice + HullHalf / Tunnel.RingRadius + 0.03f) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
