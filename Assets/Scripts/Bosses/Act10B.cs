using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>A boss's own body lying in the ring (RSG-T143): solid wherever its line passes, asked of the boss itself so
    /// what is seen is what kills.</summary>
    public sealed class Backbone : Standing
    {
        float thick;
        Func<float, Vector2[]> line;
        Func<float, float> lane;
        float cachedAt = -1f;
        Vector2[] cached;

        /// <summary>line gives the body where it meets the ring, in ring radii, so many seconds into this; lane, the way out for the self-test.</summary>
        public static Backbone Create(Transform parent, float thick, float warn, float hold, Func<float, Vector2[]> line, Func<float, float> lane = null)
        {
            Backbone b = New<Backbone>(parent, "Backbone", warn, hold, true);
            b.thick = thick; b.line = line; b.lane = lane;
            return b;
        }

        public float Time => Age;
        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (at != cachedAt) { cached = line(at); cachedAt = at; }
            for (int i = 0; i < cached.Length; i++) if (!float.IsNaN(cached[i].x) && (cached[i] - p).sqrMagnitude < (thick + hull) * (thick + hull)) return true;
            return false;
        }
        protected override void Draw(float dt) { }
        public override float LaneAt(float angle)
        {
            if (lane == null || Age > LiveTo) return float.NaN;
            return Tunnel.Wrap(angle + Mathf.Clamp(Tunnel.Delta(angle, lane(Age)), -1.3f, 1.3f));
        }
    }

    /// <summary>
    /// Stage 96, THE PROGENITOR (RSG-T143): the skeleton of the first leviathan, still swimming. Fifty vertebrae on one
    /// line, each with its own fine ribs, a pair of finned arms and a fluke, all following the skull. She swims her spine
    /// through the ring in a knot of three loops and you fly inside them. Her skull follows you; lose her gaze and she
    /// turns her head to look for you, and the light behind her eyes is bare while she does.
    /// </summary>
    public sealed partial class Progenitor : KitBoss
    {
        const int Count = 52, Arms = 7;
        const float KnotWarn = 1.5f, Swim = 1.25f, Lag = 0.6f, Thick = 0.14f;
        static readonly Color Cold = new Color(0.03f, 0.5f, 1f);

        sealed class Joint
        {
            public Transform T, Left, Right;
            public float Rib, Size, Rest;
            public Quaternion Turn = Quaternion.identity;
            public bool Set;
        }

        /// <summary>Opens while she has lost sight of the ship. To hurt her, get out from under her gaze.</summary>
        sealed class Unseen : Lock
        {
            readonly Progenitor her;
            public Unseen(Progenitor her) { this.her = her; }
            public override bool Open(Part p) => her.search > 0f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => her.search > 0f ? float.NaN : Tunnel.Wrap(her.gaze + (her.away > 0f ? 2.4f : -2.4f));
        }

        readonly Joint[] joints = new Joint[Count];
        readonly Transform[] shoulder = new Transform[2], elbow = new Transform[2], wrist = new Transform[2];
        readonly List<Transform>[] digits = { new List<Transform>(), new List<Transform>() };
        Transform skull, jaw, horn, halo, embers;
        Material haloLight;
        float clock, gaze, away = 1f, search, blind, jawAt, jawTo, jawSpeed, hurt, hurtSpeed, lean, coreSize;
        int hpWas;
        Vector3 headAt; Quaternion headTurn = Quaternion.identity; bool placed;

        protected override float Uptime => 0.35f;
        protected override float BodyDepth => 2f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the bones

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        protected override void Build()
        {
            Material bone = Skins.Of(Surface.Ice, new Color(0.4f, 0.4f, 0.39f), 7f, 0.13f), old = Skins.Of(Surface.Ice, new Color(0.36f, 0.3f, 0.23f), 5f, 0.12f);
            Material sinew = Look.Lit(new Color(0.16f, 0.12f, 0.13f), 0.1f);
            Mesh[] drum = { Vertebra(0).Done("progenitor-v0"), Vertebra(1).Done("progenitor-v1") };
            Mesh disc = new Sculpt().Lathe(new[] { new Vector2(0f, -0.3f), new Vector2(0.62f, -0.26f), new Vector2(0.72f, 0f), new Vector2(0.62f, 0.26f), new Vector2(0f, 0.3f) }, 9, V(0f, 0f, 1.05f), Quaternion.Euler(90f, 0f, 0f)).Done("progenitor-disc");
            Mesh[] left = new Mesh[3], right = new Mesh[3];
            for (int i = 0; i < 3; i++) { left[i] = Ribs(-1, i).Done("progenitor-ribs"); right[i] = Ribs(1, i).Done("progenitor-ribs"); }
            for (int i = 0; i < Count; i++)
            {
                float u = i / (Count - 1f);
                var j = joints[i] = new Joint { T = NewNode("Joint") };
                j.Size = Mathf.Lerp(0.8f, 1.12f, Mathf.SmoothStep(0f, 1f, u * 5f)) * Mathf.Lerp(1f, 0.3f, Mathf.SmoothStep(0f, 1f, (u - 0.42f) / 0.58f));
                j.Rib = i < 4 ? 0f : Mathf.SmoothStep(0.25f, 1f, (u - 0.06f) * 6f) * Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, (u - 0.5f) / 0.32f));
                MeshKit.Child(j.T, "Vertebra", drum[i % 5 == 3 ? 1 : 0], i % 7 == 4 ? old : bone, Vector3.zero, Vector3.zero);
                MeshKit.Child(j.T, "Disc", disc, sinew, Vector3.zero, Vector3.zero);
                if (j.Rib < 0.08f) continue;
                j.Left = MeshKit.Child(j.T, "Ribs", left[i % 3], bone, V(-0.6f, -0.15f, 0f), Vector3.zero).transform;
                j.Right = MeshKit.Child(j.T, "Ribs", right[(i + 1) % 3], bone, V(0.6f, -0.15f, 0f), Vector3.zero).transform;
            }
            Fluke(joints[Count - 1].T, bone);
            for (int s = 0; s < 2; s++) Arm(s, bone, old);
            Skull(bone, old);
            Body.Radius = R * 0.55f;
            Guard(new Unseen(this), Core);
            BuildSecond(bone, old);
        }

        /// <summary>One of her vertebrae: a waisted drum along z with a raked spine above, wings, locking horns and a keel below.</summary>
        static Sculpt Vertebra(int kind)
        {
            var s = new Sculpt();
            s.Lathe(new[] { new Vector2(0f, -0.86f), new Vector2(0.62f, -0.86f), new Vector2(0.86f, -0.74f), new Vector2(0.62f, -0.42f), new Vector2(0.5f, 0f), new Vector2(0.62f, 0.42f), new Vector2(0.86f, 0.74f), new Vector2(0.62f, 0.86f), new Vector2(0f, 0.86f) }, 10, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            float tall = kind == 0 ? 2.5f : 1.5f;
            s.Tube(new[] { V(0f, 0.4f, -0.1f), V(0f, 0.4f + tall * 0.35f, 0.05f), V(0f, 0.4f + tall * 0.7f, 0.4f), V(0f, 0.4f + tall, 0.95f) }, new[] { 0.52f, 0.4f, 0.3f, kind == 0 ? 0f : 0.2f }, 6, 0.4f);
            s.Tube(new[] { V(0f, -0.4f, 0f), V(0f, -1f, 0.25f), V(0f, -1.45f, 0.7f) }, new[] { 0.3f, 0.2f, 0f }, 5, 0.5f);
            for (int k = -1; k <= 1; k += 2)
            {
                s.Tube(new[] { V(k * 0.4f, 0.15f, 0f), V(k * 1f, 0.35f, 0.15f), V(k * 1.55f, 0.75f, 0.5f) }, new[] { 0.34f, 0.24f, 0f }, 6, 0.55f);
                s.Tube(new[] { V(k * 0.35f, 0.5f, 0.3f), V(k * 0.42f, 0.85f, 0.85f), V(k * 0.36f, 0.9f, 1.35f) }, new[] { 0.2f, 0.15f, 0f }, 5);
                s.Lump(V(k * 0.6f, -0.12f, 0f), V(0.26f, 0.26f, 0.34f), Quaternion.identity, 0.05f, 7, 5);
            }
            return s;
        }

        /// <summary>Four fine ribs a side to each joint, no two sets alike, hung from the origin.</summary>
        static Sculpt Ribs(int side, int kind)
        {
            var s = new Sculpt();
            for (int n = 0; n < 4; n++)
            {
                float z = (n - 1.5f) * 0.46f, reach = 1f - 0.16f * Forms.Hash(kind * 7 + n, side + 3);
                bool snapped = (n + kind * 5 + side) % 11 == 0;
                int last = snapped ? 4 : 8;
                var p = new Vector3[last + 1]; var r = new float[last + 1];
                for (int i = 0; i <= last; i++)
                {
                    float u = i / 8f, a = Mathf.Lerp(0.5f, -1.95f, u);
                    p[i] = V(side * (Mathf.Cos(a) * 2.35f - 2.06f + 1.15f * Mathf.Sin(u * 1.4f)) * reach, (Mathf.Sin(a) - 0.48f) * 2.1f * reach, z + 0.95f * u * u);
                    r[i] = !snapped && i == last ? 0f : Mathf.Lerp(0.15f, 0.07f, u);
                }
                s.Tube(p, r, 5, 1.3f);
            }
            return s;
        }

        static void Fluke(Transform on, Material bone)
        {
            var s = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
                for (int i = 0; i < 6; i++)
                {
                    float a = 0.2f + i * 0.2f, len = 9.5f - i * 1.05f;
                    Vector3 d = V(k * Mathf.Cos(a), 0f, Mathf.Sin(a));
                    s.Tube(new[] { V(k * 0.4f, 0f, 0.3f), d * len * 0.35f + V(0f, 0.25f, 0f), d * len * 0.7f + V(0f, 0.2f, 0.5f), d * len + V(0f, -0.2f, 1.6f) }, new[] { 0.34f, 0.24f, 0.17f, 0f }, 5, 0.7f);
                }
            Forms.Put(on, "Fluke", s, bone);
        }

        /// <summary>A swimming arm: shoulder, elbow and wrist each a joint, and five fingers in chains of three.</summary>
        void Arm(int s, Material bone, Material old)
        {
            int k = s == 0 ? -1 : 1;
            Transform Hinge(Transform on, Vector3 at) { Transform t = new GameObject("Hinge").transform; t.SetParent(on, false); t.localPosition = at; return t; }
            Sculpt Limb(float len, float a, float b) => new Sculpt()
                .Lump(Vector3.zero, Vector3.one * a * 1.35f, Quaternion.identity, 0.05f, 9, 6)
                .Tube(new[] { Vector3.zero, V(k * len * 0.2f, 0f, 0.04f), V(k * len * 0.5f, 0.08f, 0.12f), V(k * len * 0.82f, 0f, 0.04f), V(k * len, 0f, 0f) }, new[] { a * 1.1f, a * 0.8f, a * 0.62f, b * 0.8f, b * 1.1f }, 8);
            Transform root = joints[Arms].T;
            Forms.Put(root, "Blade", new Sculpt().Tube(new[] { V(k * 0.5f, 1.5f, 1.6f), V(k * 1.5f, 0.9f, 0.9f), V(k * 1.9f, -0.2f, 0.1f), V(k * 1.7f, -1.2f, -0.6f) }, new[] { 0f, 0.7f, 0.5f, 0.26f }, 7, 0.3f), old);
            shoulder[s] = Hinge(root, V(k * 1.9f, -0.5f, 0f));
            Forms.Put(shoulder[s], "Upper", Limb(3f, 0.46f, 0.36f), bone);
            elbow[s] = Hinge(shoulder[s], V(k * 3f, 0f, 0f));
            Forms.Put(elbow[s], "Fore", Limb(2.5f, 0.3f, 0.24f), bone);
            Forms.Put(elbow[s], "Fore", new Sculpt().Tube(new[] { V(k * 0.1f, 0f, 0.42f), V(k * 1.2f, 0f, 0.62f), V(k * 2.4f, 0f, 0.36f) }, new[] { 0.2f, 0.14f, 0.2f }, 6), bone);
            wrist[s] = Hinge(elbow[s], V(k * 2.6f, 0f, 0.1f));
            Forms.Put(wrist[s], "Wrist", new Sculpt().Lump(V(k * 0.1f, 0f, 0f), V(0.4f, 0.26f, 0.5f), Quaternion.identity, 0.15f, 9, 6), old);
            for (int f = 0; f < 5; f++)
            {
                Transform on = wrist[s];
                Vector3 at = V(k * 0.3f, 0f, (f - 2f) * 0.2f);
                float len = 1.35f - Mathf.Abs(f - 1.6f) * 0.17f;
                for (int n = 0; n < 3; n++)
                {
                    Transform d = Hinge(on, at);
                    if (n == 0) d.localRotation = Quaternion.Euler(0f, -k * (f - 2f) * 15f, 0f);
                    float w = 0.15f - n * 0.03f, l = len * (1f - n * 0.18f);
                    Forms.Put(d, "Finger", new Sculpt().Lump(Vector3.zero, Vector3.one * w * 1.3f, Quaternion.identity, 0f, 6, 4).Tube(new[] { Vector3.zero, V(k * l * 0.5f, 0.03f, 0f), V(k * l, 0f, 0f) }, new[] { w, w * 0.65f, n == 2 ? 0f : w * 0.85f }, 5), bone);
                    if (n > 0) digits[s].Add(d);
                    on = d; at = V(k * l, 0f, 0f);
                }
            }
        }

        // The skull looks along -z: a long toothed muzzle, sunk eyes under heavy brows, open cheeks, horns swept back.
        static readonly float[] Along = { 3.5f, 2.6f, 1.4f, 0.2f, -1.1f, -2.4f, -3.8f, -5f, -5.7f };
        static readonly float[] Wide = { 0.8f, 1.9f, 2.55f, 2.6f, 2.0f, 1.5f, 1.25f, 1.05f, 0.4f };
        static readonly float[] High = { 0.7f, 1.45f, 1.85f, 1.8f, 1.35f, 1f, 0.8f, 0.62f, 0.25f };
        static readonly float[] Mid = { 0.7f, 0.65f, 0.6f, 0.5f, 0.2f, -0.05f, -0.2f, -0.3f, -0.35f };

        static float Pick(float[] of, float t)
        {
            int i = Mathf.Clamp((int)t, 0, of.Length - 2);
            float f = t - i, a = of[Mathf.Max(0, i - 1)], b = of[i], c = of[i + 1], d = of[Mathf.Min(of.Length - 1, i + 2)];
            return b + 0.5f * f * (c - a + f * (2f * a - 5f * b + 4f * c - d + f * (3f * (b - c) + d - a)));
        }

        static Sculpt Cranium()
        {
            const int rows = 34, round = 30;
            float Dent(Vector3 p, Vector3 c, float size) => Mathf.Exp(-Mathf.Pow((p - c).sqrMagnitude / (size * size), 2f));
            var rings = new List<Vector3[]>();
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows * (Along.Length - 1.001f), w = Pick(Wide, t), h = Pick(High, t), y = Pick(Mid, t), z = Pick(Along, t);
                var ring = new Vector3[round];
                for (int k = 0; k < round; k++)
                {
                    float a = k * Tunnel.TwoPi / round, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    // Squared off, flat in the palate, a keel along the top.
                    float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.8f) * w, u = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.85f) * h * (s < 0f ? 0.55f : 1f);
                    var p = V(x, y + u, z);
                    float side = Mathf.Sign(x);
                    float eye = Dent(p, V(side * 2.05f, 1.05f, -0.35f), 0.98f), cheek = Dent(p, V(side * 2.5f, 0.9f, 1.75f), 0.85f), nose = Dent(p, V(side * 0.5f, 0.45f, -4.1f), 0.42f), front = Dent(p, V(side * 1.5f, 0.1f, -2.2f), 0.6f);
                    Vector3 to = V(0f, y + 0.2f, z + 0.3f) - p;
                    p += to.normalized * (eye * 1.35f + cheek * 0.9f + nose * 0.4f + front * 0.28f);
                    p.y += 0.22f * Mathf.Exp(-x * x * 9f) * Mathf.Clamp01(s * 3f);
                    ring[k] = p + V(0.03f, 0.02f, 0f) * (Forms.Hash(i, k) - 0.5f);
                }
                rings.Add(ring);
            }
            return Forms.Loft(new Sculpt(), rings);
        }

        static void Fang(Sculpt s, Vector3 root, float len, float up, float lean, float fat = 0.13f)
            => s.Tube(new[] { root, root + V(lean * 0.3f, up * len * 0.5f, -0.12f * len), root + V(0f, up * len, 0.1f * len) }, new[] { fat, fat * 0.72f, 0f }, 6);

        void Skull(Material bone, Material old)
        {
            skull = NewNode("Skull");
            Forms.Put(skull, "Cranium", Cranium(), bone);
            Sculpt ridges = new Sculpt(), teeth = new Sculpt(), dark = new Sculpt(), light = new Sculpt(), pits = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                // Brow, cheek arch standing clear of the skull, jaw hinge, ridge down the muzzle.
                ridges.Tube(new[] { V(k * 0.5f, 0.95f, -2.9f), V(k * 1f, 1.3f, -1.9f), V(k * 1.9f, 1.72f, -1f), V(k * 2.9f, 2.15f, 0.1f), V(k * 3.7f, 2.75f, 1.6f), V(k * 4.3f, 3.6f, 3.4f) }, new[] { 0f, 0.2f, 0.3f, 0.32f, 0.22f, 0f }, 8);
                ridges.Tube(new[] { V(k * 1.6f, -0.1f, -1.7f), V(k * 2.6f, -0.1f, -0.7f), V(k * 3.2f, 0f, 0.6f), V(k * 3f, 0.1f, 1.9f), V(k * 2.2f, 0.2f, 2.8f) }, new[] { 0.28f, 0.34f, 0.36f, 0.42f, 0.3f }, 8, 1.2f);
                ridges.Tube(new[] { V(k * 2.6f, 1.7f, 0.75f), V(k * 2.95f, 0.8f, 0.85f), V(k * 3.1f, 0.05f, 0.6f) }, new[] { 0.3f, 0.2f, 0.28f }, 7);
                ridges.Lump(V(k * 2.6f, -0.35f, 2.1f), V(0.45f, 0.5f, 0.5f), Quaternion.identity, 0.06f, 9, 6);
                ridges.Tube(new[] { V(k * 0.75f, 0.95f, -2f), V(k * 0.85f, 0.55f, -3.2f), V(k * 0.75f, 0.35f, -4.6f), V(k * 0.4f, 0.1f, -5.5f) }, new[] { 0.12f, 0.17f, 0.15f, 0f }, 6);
                for (int i = 0; i < 4; i++) ridges.Tube(new[] { V(k * (1.1f + i * 0.35f), 2.2f - i * 0.12f, 1.2f + i * 0.35f), V(k * (1.6f + i * 0.5f), 3f - i * 0.25f, 2.4f + i * 0.5f) }, new[] { 0.24f, 0f }, 6);
                for (int i = 0; i < 11; i++)
                {
                    float t = i / 10f, z = Mathf.Lerp(-5.35f, -0.9f, t), x = Mathf.Lerp(0.55f, 1.65f, Mathf.Pow(t, 0.7f));
                    Fang(teeth, V(k * x, -0.62f + 0.2f * t, z), i == 1 ? 2.7f : i == 4 ? 2f : 0.75f + 0.25f * Forms.Hash(i, k + 4), -1f, k * 0.35f, i == 1 || i == 4 ? 0.2f : 0.13f);
                }
                // Three sockets to a side, long and slanted, and only a slit of light in the bottom of each. Nothing in them looks at you.
                Quaternion slant = Quaternion.Euler(0f, 0f, k * 24f);
                dark.Lump(V(k * 1.74f, 0.98f, -0.4f), V(0.78f, 0.4f, 0.55f), slant, 0f, 12, 8);
                light.Lump(V(k * 1.98f, 1f, -0.84f), V(0.6f, 0.11f, 0.2f), slant, 0f, 12, 6);
                dark.Lump(V(k * 2.3f, 0.42f, -0.35f), V(0.4f, 0.22f, 0.4f), slant, 0f, 9, 6);
                pits.Lump(V(k * 2.42f, 0.43f, -0.68f), V(0.3f, 0.07f, 0.12f), slant, 0f, 9, 5);
                dark.Lump(V(k * 1.12f, 0.55f, -2.5f), V(0.2f, 0.16f, 0.62f), Quaternion.Euler(0f, k * -14f, 0f), 0f, 9, 6);
                dark.Lump(V(k * 1.85f, 0.9f, 1.75f), V(0.42f, 0.5f, 0.6f), Quaternion.identity, 0f, 9, 6);
                light.Lump(V(k * 2.16f, 0.9f, 1.75f), V(0.2f, 0.36f, 0.46f), Quaternion.identity, 0f, 9, 6);
            }
            // A crest of blades from the tip of the muzzle to the crown, each laid back over the next.
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f, z = Mathf.Lerp(-5f, 1.6f, t), foot = Mathf.Lerp(0.05f, 1.75f, Mathf.SmoothStep(0f, 1f, t)), tall = Mathf.Lerp(0.75f, 2.3f, t);
                ridges.Tube(new[] { V(0f, foot, z), V(0f, foot + tall * 0.6f, z + 0.35f + 0.5f * t), V(0f, foot + tall, z + 0.9f + 1.2f * t) }, new[] { Mathf.Lerp(0.2f, 0.36f, t), Mathf.Lerp(0.13f, 0.22f, t), 0f }, 6);
            }
            ridges.Lump(V(0f, 0.7f, 3.5f), V(0.75f, 0.7f, 0.5f), Quaternion.identity, 0.05f, 10, 6);
            Forms.Put(skull, "Ridges", ridges, bone);
            Forms.Put(skull, "Teeth", teeth, old);
            Forms.Put(skull, "Hollows", dark, Look.Lit(new Color(0.02f, 0.02f, 0.03f)));
            embers = Forms.Put(skull, "Embers", pits, Look.Glow(new Color(0.25f, 0.65f, 1f), 1.5f));
            Horn(-1, bone);
            horn = Horn(1, bone);

            jaw = new GameObject("Jaw").transform;
            jaw.SetParent(skull, false);
            jaw.localPosition = V(0f, -0.45f, 2.1f);
            Sculpt mandible = new Sculpt(), low = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                mandible.Tube(new[] { V(k * 2.55f, 0.25f, 0.1f), V(k * 2.65f, -0.55f, -0.5f), V(k * 2.3f, -0.85f, -2.2f), V(k * 1.55f, -0.85f, -4.6f), V(k * 0.95f, -0.75f, -6.4f), V(0f, -0.72f, -7.35f) }, new[] { 0.34f, 0.5f, 0.42f, 0.34f, 0.34f, 0.4f }, 8, 1.35f);
                mandible.Tube(new[] { V(k * 2.6f, -0.5f, -0.9f), V(k * 2.35f, 0.5f, -1f), V(k * 2.25f, 0.95f, -0.75f) }, new[] { 0.4f, 0.26f, 0f }, 7, 0.5f);
                for (int i = 0; i < 10; i++)
                {
                    float t = i / 9f, z = Mathf.Lerp(-7.1f, -2.9f, t), x = Mathf.Lerp(0.42f, 1.95f, Mathf.Pow(t, 0.85f));
                    Fang(low, V(k * x, -0.5f, z), i == 1 ? 2.1f : 0.7f + 0.2f * Forms.Hash(i, k + 9), 1f, k * 0.3f, i == 1 ? 0.18f : 0.12f);
                }
            }
            for (int i = 0; i < 3; i++) mandible.Tube(new[] { V(0f, -0.95f, -6.9f + i * 0.6f), V(0f, -1.6f, -6.6f + i * 0.7f) }, new[] { 0.2f, 0f }, 5);
            Forms.Put(jaw, "Mandible", mandible, bone);
            Forms.Put(jaw, "Teeth", low, old);

            var core = new GameObject("Light").transform;
            core.SetParent(skull, false);
            Lamp(core, light.Done("progenitor-light"), Vector3.zero);
            haloLight = Look.Halo(Cold, 0f);
            halo = MeshKit.Child(skull, "Halo", Look.HaloCard, haloLight, V(0f, 1f, 0.6f), Vector3.zero, 9f).transform;
            Core = new Part { Name = "The light behind her eyes", T = core, Hp = 100, Max = 100, Color = Cold, Size = 1.5f };
        }

        Transform Horn(int k, Material bone)
        {
            Transform t = new GameObject("Horn").transform;
            t.SetParent(skull, false);
            t.localPosition = V(k * 1.7f, 1.95f, 1.1f);
            var p = new List<Vector3>(); var r = new List<float>();
            for (int i = 0; i <= 12; i++)
            {
                float u = i / 12f;
                p.Add(V(k * (3.3f * u + 1.1f * Mathf.Sin(u * 3f)), 1.9f * Mathf.Sin(u * 2.5f) - 1.4f * u * u, 4.6f * u * u - 0.4f * u));
                r.Add(i == 12 ? 0f : Mathf.Lerp(0.6f, 0.12f, Mathf.Pow(u, 0.8f)) * (i % 2 == 0 ? 1.08f : 0.93f));     // growth rings
            }
            Forms.Put(t, "Horn", new Sculpt().Tube(p, r, 9), bone);
            return t;
        }

        // ---------------------------------------------------------------- how she lies: s runs 0 at the neck to 1 at the fluke

        enum Way { Coil, Knot, Lash, Laid, Cage }
        /// <summary>Lying close by the ring she folds her own ribs flat.</summary>
        static bool Folds(Way w) => w == Way.Knot || w == Way.Lash || w == Way.Cage;
        Way was = Way.Coil, now = Way.Coil;
        float changed = -9f, startWas, startNow;        // when each began, by the clock
        float knotAt, knotRate, lashAt;

        void Go(Way to) { was = now; startWas = startNow; now = to; changed = startNow = clock; }

        /// <summary>Hung in great turns round the tunnel, running off into the dark behind her.</summary>
        Vector3 CoilAt(float s)
        {
            float a = 1.9f + s * 8.4f - clock * 0.16f, r = 14.5f * Mathf.SmoothStep(0f, 1f, s * 2.9f) + 2.5f * Mathf.Sin(s * 9f + clock * 0.5f) * s;
            Vector3 p = V(Mathf.Cos(a) * r * 1.3f, Mathf.Sin(a) * r * 0.85f, CurrentZ + 4f + 5f * Mathf.Sin(Mathf.Min(1f, s * 5f) * 1.57f) + 15f * s);
            float wave = 0.7f * Mathf.Sin(clock * 1.5f - s * 17f) * Mathf.Clamp01(s * 6f);
            return p + V(Mathf.Cos(a), Mathf.Sin(a), 0f) * wave;
        }

        const float Neck = 0.17f;
        /// <summary>The knot itself, t seconds into it, u round it: three loops out past the ring and three crossings inside it.</summary>
        Vector3 Loop(float u, float t)
        {
            float turn = knotAt + knotRate * t, x = Mathf.Sin(u) + 2f * Mathf.Sin(2f * u), y = Mathf.Cos(u) - 2f * Mathf.Cos(2f * u), c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            const float k = Tunnel.RingRadius * 0.5f;
            return V((x * c - y * s) * k, (x * s + y * c) * k, -1.7f * Mathf.Sin(3f * u));
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float i = 1f - t;
            return a * i * i * i + b * 3f * i * i * t + c * 3f * i * t * t + d * t * t * t;
        }

        Vector3 KnotAt(float s, float t)
        {
            const float first = 0.05f, span = 6.0f;
            if (s >= Neck) return Loop(first + span * (s - Neck) / (1f - Neck), t);
            Vector3 to = Loop(first, t), way = (Loop(first + 0.1f, t) - to).normalized;
            return Bezier(V(0f, 0.3f, KnotZ + 3.6f), V(0f, 0f, KnotZ + 8f), to - way * 7f + V(0f, 0f, 4f), to, s / Neck);
        }
        const float KnotZ = 14f;

        // Straight across the ring, bearing down from one side past the middle, then drawing off again.
        const float LashWarn = 1.5f, LashHold = 3.4f;
        static float LashOff(float t)
        {
            float u = Mathf.Clamp01((t - LashWarn * 0.75f) / (LashHold + LashWarn * 0.25f));
            return Mathf.Lerp(1.75f, -0.3f, Mathf.SmoothStep(0f, 1f, Mathf.Min(u * 1.7f, (1f - u) * 2.6f)));
        }
        Vector3 LashAt(float s, float t)
        {
            float c = Mathf.Cos(lashAt), n = Mathf.Sin(lashAt);
            Vector3 across = V(-n, c, 0f), down = V(c, n, 0f);
            float x = Mathf.Lerp(-14f, 25f, (s - Neck) / (1f - Neck));
            Vector3 P(float at) => across * at + down * (LashOff(t) * Tunnel.RingRadius + 0.55f * Mathf.Sin(at * 0.34f - t * 3f)) + V(0f, 0f, at * at * 0.006f);
            if (s >= Neck) return P(x);
            return Bezier(V(0f, 0.3f, CurrentZ + 3.8f), V(0f, 1f, CurrentZ + 11f), P(-14f) - across * 6f + V(0f, 0f, 10f), P(-14f), s / Neck);
        }

        /// <summary>Stretched out along the lane, under the ring, going by.</summary>
        float slid;
        Vector3 LaidAt(float s) => V(9f * Mathf.Sin(s * 10f) * Mathf.Min(1f, s * 4f), -11.6f + 0.5f * Mathf.Sin(s * 11f), 18f + 118f * s - slid);

        Vector3 Shape(Way w, float s, float t) => w == Way.Knot ? KnotAt(s, t) : w == Way.Lash ? LashAt(s, t) : w == Way.Laid ? LaidAt(s) : w == Way.Cage ? CageAt(s) : CoilAt(s);

        /// <summary>Every change runs down her from the skull, each joint later than the last.</summary>
        Vector3 Lies(float s, out float folded)
        {
            if (now == Way.Cage) return IntoCage(s, out folded);
            float k = Tunnel.EaseInOut((clock - changed - Lag * s) / (Swim - Lag));
            folded = Mathf.Lerp(Folds(was) ? 1f : 0f, Folds(now) ? 1f : 0f, k);
            Vector3 to = Shape(now, s, clock - startNow);
            if (k >= 1f) return to;
            return Vector3.Lerp(Shape(was, s, clock - startWas), to, k);
        }

        // ---------------------------------------------------------------- moving

        protected override void Pose(float dt)
        {
            clock += dt;
            Look_(dt);
            const float step = 1f / Count;
            for (int i = 0; i < Count; i++)
            {
                Joint j = joints[i];
                if (j.T == null) continue;
                float s = i * step;
                Vector3 at = Lies(s, out float fold), next = Lies(s + step, out _);
                // The start of the neck answers to the skull: a blow or a turn of the head runs back down it and dies away.
                float near = Mathf.Exp(-i * 0.45f);
                at += Hang * near; next += Hang * Mathf.Exp(-(i + 1) * 0.45f);
                bool on = at.z > Tunnel.CameraZ - 3f;
                if (j.T.gameObject.activeSelf != on) j.T.gameObject.SetActive(on);
                if (!on) continue;
                Vector3 way = next - at;
                float len = Mathf.Max(0.05f, way.magnitude);
                Vector3 outward = V(at.x, at.y, 0f);
                Vector3 up = Vector3.Slerp(Vector3.up, outward.sqrMagnitude > 0.01f ? outward.normalized : Vector3.up, now == Way.Laid ? 0f : Mathf.Clamp01((outward.magnitude - 1.5f) / 4f));
                Quaternion q = Quaternion.LookRotation(way / len, up);
                j.Turn = j.Set ? Quaternion.Slerp(j.Turn, q, 1f - Mathf.Exp(-14f * dt)) : q;
                j.Set = true;
                j.T.SetPositionAndRotation(at + way * 0.5f, j.Turn);
                j.T.localScale = V(j.Size, j.Size * (1f - 0.35f * fold), Mathf.Clamp(len / 2.1f, 0.35f, 2.2f));
                if (j.Left == null) continue;
                // Ribs breathe down her length, and sweep back flat against her when she swims through the ring.
                float breath = 7f * Mathf.Sin(clock * 1.9f - i * 0.32f) + hurt * 9f * near;
                float girth = j.Rib * Mathf.Lerp(1f, 0.5f, fold);
                j.Left.localScale = j.Right.localScale = V(girth, girth, 1f);
                j.Left.localRotation = Quaternion.Euler(0f, 34f * fold, -breath);
                j.Right.localRotation = Quaternion.Euler(0f, -34f * fold, breath);
            }
            Paddle();
            Head(dt);
        }

        Vector3 Hang => V(Mathf.Cos(lean), Mathf.Sin(lean), 0f) * hurt * 0.9f;

        /// <summary>The arms row: the shoulder leads, and elbow, wrist and fingers each follow late.</summary>
        void Paddle()
        {
            Lies(Arms / (float)Count, out float fold);
            for (int s = 0; s < 2; s++)
            {
                float k = s == 0 ? -1f : 1f, t = clock * 1.7f + s * 0.5f;
                float Beat(float late) => Mathf.Sin(t - late);
                shoulder[s].localRotation = Quaternion.Euler(20f * Beat(0.4f), -k * Mathf.Lerp(24f + 26f * Beat(0f), 74f, fold), k * Mathf.Lerp(-16f + 16f * Beat(0.6f), -8f, fold));
                elbow[s].localRotation = Quaternion.Euler(0f, -k * Mathf.Lerp(20f + 20f * Beat(0.8f), 12f, fold), k * 9f * Beat(1f));
                wrist[s].localRotation = Quaternion.Euler(12f * Beat(1.4f), -k * (8f + 18f * Beat(1.3f)), k * 14f * Beat(1.5f));
                for (int i = 0; i < digits[s].Count; i++) digits[s][i].localRotation = Quaternion.Euler(0f, 0f, k * (7f * Beat(1.9f + i % 2 * 0.4f) - 6f));
            }
        }

        /// <summary>Follow the ship; when it gets out from under her eyes, stop, then turn to look for it.</summary>
        void Look_(float dt)
        {
            if (State == St.Dying) { search = 0f; CoreOpen = false; return; }
            if (Form == 2) { LookDown(dt); return; }
            float me = G.Player.Angle, off = Tunnel.Delta(gaze, me);
            blind -= dt;
            if (search > 0f)
            {
                search -= dt;
                gaze = Tunnel.Wrap(gaze + away * (search > 2.5f ? 0.15f : 1.15f) * dt);
                if (search <= 0f) { blind = Halved ? 1f : 1.3f; Jaw(8f); }
            }
            else
            {
                float rate = blind > 0f ? 5f : Halved ? 1.35f : 1.05f;
                gaze = Tunnel.Wrap(gaze + Mathf.Clamp(off * 3f, -rate, rate) * dt);
                if (State == St.Fight && blind <= 0f && Mathf.Abs(off) > 1.05f)
                {
                    away = Mathf.Sign(off);
                    search = Halved ? 2.6f : 2.9f;
                    Jaw(17f);
                    AudioHub.I.Play(Sfx.Warning, 0.3f, 0.5f);
                }
            }
            CoreOpen = State == St.Fight && search > 0f;
        }

        void Jaw(float open) => jawTo = open;

        void Head(float dt)
        {
            // Knocked by what hits her, on a stiff spring.
            if (Core.Hp < hpWas && State == St.Fight) { hurtSpeed += Mathf.Min(5f, 1.2f + (hpWas - Core.Hp) * 0.08f); lean = G.Player.Angle + Mathf.PI; }
            hpWas = Core.Hp;
            hurtSpeed += (-90f * hurt - 9f * hurtSpeed) * dt; hurt += hurtSpeed * dt;
            jawSpeed += ((jawTo - jawAt) * 70f - jawSpeed * 11f) * dt; jawAt += jawSpeed * dt;

            Vector3 neck = Lies(0f, out _), behind = Lies(0.03f, out _);
            float turned = search > 0f ? 2.6f : 1f;
            Vector3 way;
            if (now == Way.Laid)
            {
                // Laid down, she still watches the ship go.
                Vector3 to = (G.Player.Position - neck).normalized;
                way = Vector3.Slerp(Vector3.back, to, 0.3f * Mathf.InverseLerp(-14f, 6f, neck.z));
            }
            else if (Form == 2) way = (Tunnel.Ring(gaze) - neck).normalized;
            else way = V(Mathf.Cos(gaze) * 6.5f * turned, Mathf.Sin(gaze) * 6.5f * turned, -Mathf.Max(9f, neck.z)).normalized;
            float roll = 5f * Mathf.Sin(clock * 0.9f) + (search > 0f ? -away * 9f : 0f) + (Halved ? 4f + 2f * Mathf.Sin(clock * 7f) * Mathf.Clamp01(Mathf.Sin(clock * 0.8f)) : 0f);
            Quaternion aim = Quaternion.LookRotation(-way, V(Mathf.Sin(roll * Mathf.Deg2Rad), Mathf.Cos(roll * Mathf.Deg2Rad), 0f));
            headTurn = placed ? Quaternion.Slerp(headTurn, aim, 1f - Mathf.Exp((search > 0f ? -5.5f : -7f) * dt)) : aim;
            headAt = neck + Hang + V(0.35f * Mathf.Sin(clock * 0.7f), 0.45f * Mathf.Sin(clock * 1.1f), 0f) + headTurn * V(0f, 0f, -3.4f);
            placed = true;
            skull.SetPositionAndRotation(headAt, headTurn);
            skull.localScale = Vector3.one * 1.12f;
            bool gone = headAt.z < Tunnel.CameraZ - 3f;
            if (skull.gameObject.activeSelf == gone) skull.gameObject.SetActive(!gone);
            jaw.localRotation = Quaternion.Euler(-(jawAt + 2.5f + 2f * Mathf.Sin(clock * 1.3f)), 0f, Halved ? 7f : 0f);
            float lit = State == St.Dying ? 0.35f : CoreOpen ? 1.1f + 0.25f * Mathf.Sin(clock * 9f) : 0.16f;
            coreSize = Mathf.Lerp(coreSize, lit, 1f - Mathf.Exp(-9f * dt));
            haloLight.SetColor("_BaseColor", Cold * coreSize);
            halo.rotation = Quaternion.identity;
        }

        Vector3 Mouth => skull.TransformPoint(V(0f, -0.9f, -4.4f));

        // ---------------------------------------------------------------- the fight

        static Vector2[] InRing(int count, Func<float, Vector3> at)
        {
            var p = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 v = at(Mathf.Lerp(Neck, 1f, i / (count - 1f)));
                p[i] = Mathf.Abs(v.z) < 2.6f ? new Vector2(v.x, v.y) / Tunnel.RingRadius : new Vector2(float.NaN, 0f);
            }
            return p;
        }

        /// <summary>The middle of the loop nearest the ship; there is one every third of the way round.</summary>
        float InLoop(float first)
        {
            const float third = Tunnel.TwoPi / 3f;
            return first + third * Mathf.Round(Tunnel.Delta(first, G.Player.Angle) / third);
        }

        IEnumerator Knot(float rate, float hold)
        {
            // She sinks back and opens her jaws, then pours through.
            Jaw(26f);
            AudioHub.I.Play(Sfx.BigBoom, 0.45f, 0.4f);
            yield return Wait(0.45f);
            Jaw(5f);
            knotRate = rate;
            // The loops open to either side of the ship.
            knotAt = G.Player.Angle + Mathf.PI * 0.5f + rate * -KnotWarn;
            Go(Way.Knot);
            Backbone b = Backbone.Create(G.HazardRoot, Thick, KnotWarn, hold, t => InRing(110, s => KnotAt(s, t)), t => InLoop(knotAt + rate * t - Mathf.PI * 0.5f));
            G.AddHazard(b);
            float fire = KnotWarn + 1.1f;
            while (b != null && b.Time < KnotWarn + hold)
            {
                fire -= Time.deltaTime;
                if (fire <= 0f && hold - b.Time > -0.6f) { fire = Halved ? 1.5f : 2f; yield return Spit(Halved ? 3 : 2); }
                yield return null;
            }
            Go(Way.Coil);
            yield return Wait(Swim * 0.8f);
        }

        IEnumerator Lash(int side)
        {
            Jaw(20f);
            yield return Wait(0.35f);
            Jaw(6f);
            lashAt = G.Player.Angle + side * 1.05f;
            float at = lashAt;
            Go(Way.Lash);
            Backbone b = Backbone.Create(G.HazardRoot, Thick, LashWarn, LashHold, t => InRing(80, s => LashAt(s, t)), _ => at + Mathf.PI);
            G.AddHazard(b);
            AudioHub.I.Play(Sfx.Warning, 0.6f, 0.6f);
            yield return Wait(LashWarn + LashHold);
            Go(Way.Coil);
            yield return Wait(Swim * 0.8f);
        }

        IEnumerator Spit(int count)
        {
            Jaw(24f);
            yield return Wait(0.3f);
            yield return AimedBurst(() => Mouth, count, 0.17f, Halved ? 17f : 15f);
            Jaw(6f);
        }

        /// <summary>Her head goes back, the jaws open as far as they will, and the call comes out as cold sparks all round but one way.</summary>
        IEnumerator Call()
        {
            Jaw(-3f);
            hurtSpeed -= 2.5f; lean = Mathf.PI * 0.5f;
            yield return Wait(0.5f);
            Jaw(38f);
            Vfx.I.Warp(Mouth, Cold, 2.5f);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.35f);
            Juice.I.Shake(0.4f);
            yield return Wait(0.15f);
            for (int i = 0; i < (Halved ? 3 : 2); i++)
            {
                yield return RingVolley(26, 78f, 13f, G.Player.Angle + (i % 2 == 0 ? 0.7f : -0.7f));
                yield return Wait(0.55f);
            }
            Jaw(6f);
        }

        int turn_;
        protected override IEnumerator Round()
        {
            turn_++;
            float way = turn_ % 2 == 0 ? -1f : 1f;
            yield return Wait(0.9f);
            yield return Spit(Halved ? 5 : 4);
            yield return Wait(1.1f);
            yield return Knot(way * (Halved ? 0.62f : 0.42f), Halved ? 6.5f : 5.5f);
            yield return Wait(0.7f);
            yield return Call();
            yield return Wait(0.8f);
            yield return Lash(turn_ % 2 == 0 ? 1 : -1);
            if (!Halved) yield break;
            yield return Wait(0.6f);
            yield return Lash(turn_ % 2 == 0 ? -1 : 1);
        }

        protected override void OnHalved()
        {
            // A horn goes, and some of her ribs with it; the jaw hangs crooked from now on.
            Breakup.I.Wreck(horn, horn.position, V(2f, 4f, -3f), 1.2f, 2f, 0f, 12, 0f);
            horn.gameObject.SetActive(false);
            for (int i = 9; i < 24; i += 5)
            {
                Transform r = i % 2 == 0 ? joints[i].Left : joints[i].Right;
                if (r == null) continue;
                Breakup.I.Wreck(r, r.position, V(0f, 0f, -4f), 1f, 1.8f, 0f, 8, 0f);
                r.gameObject.SetActive(false);
            }
            hurtSpeed += 7f;
            Juice.I.Shake(0.5f);
        }

        protected override IEnumerator HalfTime() => Call();

        // ---------------------------------------------------------------- her end

        protected override IEnumerator Die()
        {
            if (Form == 2) yield return FallIn();
            // The jaw drops, she sags, and lets herself down along the lane.
            Jaw(30f);
            hurtSpeed += 5f;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.4f);
            embers.GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(new Color(0.2f, 0.5f, 0.85f), 1.1f);
            yield return Wait(0.7f);
            Go(Way.Laid);
            Jaw(3f);
            yield return Wait(1.5f);
            Juice.I.Shake(0.45f);
            Effects.I.Debris(headAt, new Color(0.7f, 0.68f, 0.62f), 14, 2.5f);
            AudioHub.I.Play(Sfx.Boom, 0.8f, 0.4f);
            yield return Wait(1.3f);
            // Then the lane carries you over her, and she goes by underneath, the lights still in her skull.
            for (float t = 0f; slid < 158f; t += Time.deltaTime)
            {
                slid += Mathf.Min(50f, 22f * t) * Time.deltaTime;
                yield return null;
            }
        }
    }
}
