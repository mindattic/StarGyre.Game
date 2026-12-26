using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The battleship that was never only a ship (RSG-T313). Her fore body bursts from inside, and out of the wound comes a neck as long as she was, with her own prow
    /// for a head and the reactor in its throat. She rears up out of the water, and the scales stand up all along her back, a gun port under
    /// each. The broadside goes round by turns, every other twelfth of the ring; with the scales up, the gills that cool her are open. She
    /// strikes with the whole neck, and when she breathes you can shoot down her throat. With no gills left she can't close her mouth again.
    /// </summary>
    public sealed partial class Basilisk
    {
        const int Bones2 = 13, Gills = 4, BackScales = 12;
        const float Vertebra = 1.85f, Reared = 13f;

        sealed class Scale
        {
            public Skeleton.Hinge H;
            public MeshRenderer Port;
            public Transform Seat;
            /// <summary>0 at the tail end to 1 at the head: they stand up in that order.</summary>
            public float Along;
            public bool Gone;
        }

        readonly Transform[] spine = new Transform[Bones2], gillSeats = new Transform[Gills];
        readonly Scale[] scales = new Scale[BackScales + Bones2 * 2 - 6];
        readonly Part[] gills = new Part[Gills];
        Transform neck, skull, stump, prow, heart;
        Striker striker;
        Vector3 tip, tipTo, look;
        float risen, grown = 0.02f, bristle, bristleTo, rush = 2.2f;
        bool torn, throat, choking;
        int lit;

        public override bool HasSecond => true;
        protected override int SecondCore => 70;
        protected override float SecondUptime => 0.3f;

        bool Gilled => System.Array.Exists(gills, g => g.Alive);

        // ---------------------------------------------------------------- what was in the fore body

        static float Girth(int k) => Mathf.Lerp(1.35f, 0.78f, k / (Bones2 - 1f));

        void BuildNeck()
        {
            Foundry.Rib B(float z, float w, float h, float c, float y = 0f) => new Foundry.Rib(z, w, h, c, y);
            stump = Smith.Node(back, "Wound", new Vector3(0f, 0f, 0.1f));
            MeshKit.Child(stump, "Bulkhead", Foundry.Lathe("basilisk bulkhead", 24, new Vector2(0.6f, 0f), new Vector2(0.6f, 0.3f), new Vector2(-0.1f, 0.5f), new Vector2(-0.5f, 0.9f), new Vector2(0f, 1f)), iron, Vector3.zero, Vector3.zero).transform.localScale = new Vector3(5.9f, 3.1f, 1f);
            for (int k = 0; k < 16; k++)
            {
                // Torn ribs all round it, bent outward by what came through.
                float a = k * Tunnel.TwoPi / 16f;
                Vector3 on = new Vector3(Mathf.Cos(a) * 5.6f, Mathf.Sin(a) * 2.95f, 0f), o = on.normalized;
                MeshKit.Child(stump, "Rib", Foundry.Rod("basilisk torn rib" + k, 5, 0.3f, 0.04f, on, on + o * 0.35f + Vector3.back * 0.9f, on + o * (1f + 0.6f * (k * 7 % 5) / 5f) + Vector3.back * (1.3f + 0.9f * (k * 3 % 4) / 4f)), k % 3 == 0 ? trim : hull, Vector3.zero, Vector3.zero);
            }
            Kitbash.Join(stump);

            neck = Smith.Node(back, "Neck", new Vector3(0f, 0f, 0.5f));
            Transform on2 = neck;
            int n = 0;
            for (int k = 0; k < Bones2; k++)
            {
                Transform l = spine[k] = Smith.Node(on2, "Vertebra", k == 0 ? Vector3.zero : new Vector3(0f, 0f, Vertebra)), t = Smith.Node(l, "Plating");
                on2 = l;
                float w = Girth(k);
                MeshKit.Child(t, "Joint", MeshKit.Ico(w * 0.82f, 2), iron, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Barrel", Foundry.Hull("basilisk vertebra" + k, B(0.05f, w * 1.5f, w * 1.3f, w * 0.4f), B(0.35f, w * 2f, w * 1.75f, w * 0.5f), B(1.15f, w * 1.85f, w * 1.6f, w * 0.48f), B(1.6f, w * 1.4f, w * 1.2f, w * 0.38f)), k % 2 == 0 ? hull : trim, Vector3.zero, Vector3.zero);
                // Belly plates, lapped, on the side away from you.
                MeshKit.Child(t, "Belly", Foundry.Hull("basilisk belly" + k, B(-0.3f, w * 1.1f, 0.12f, 0.05f, 0.1f), B(0.4f, w * 1.6f, 0.26f, 0.09f), B(1.5f, w * 1.3f, 0.18f, 0.07f)), dark, new Vector3(0f, -w * 0.86f, 0f), Vector3.zero);
                for (int s = -1; s <= 1; s += 2)
                {
                    MeshKit.Child(t, "Conduit", Foundry.Rod("basilisk neck pipe" + k + s, 6, 0.12f, 0.12f, new Vector3(s * w * 0.8f, -w * 0.5f, -0.35f), new Vector3(s * w * 1.08f, -w * 0.4f, 0.6f), new Vector3(s * w * 0.8f, -w * 0.5f, 1.6f)), dark, Vector3.zero, Vector3.zero);
                    MeshKit.Child(t, "Rib", Foundry.Rod("basilisk side rib" + k + s, 5, 0.17f, 0.03f, new Vector3(s * w * 0.7f, w * 0.5f, 0.75f), new Vector3(s * w * 1.25f, w * 0.1f, 0.6f), new Vector3(s * w * 1.5f, -w * 0.55f, 0.1f)), trim, Vector3.zero, Vector3.zero);
                }
                Kitbash.Join(t);
                // Not the first three: they never leave the wound.
                if (k >= 3) for (int s = -1; s <= 1; s += 2) scales[n++] = MakeScale(l, new Vector3(s * w * 0.42f, w * 0.9f, 1.5f), Quaternion.Euler(0f, 0f, s * -34f), w * 1.5f, 2.5f, (k + BackScales / 2f) / (Bones2 + BackScales / 2f));
            }
            for (int i = 0; i < BackScales; i++)
            {
                int face = i % 4, row = i / 4;
                float z = 2.5f + row * 2.2f, v = i % 2 == 0 ? 0.22f : 0.78f;
                Vector3 fore = (Skin(face, v, z - 0.4f) - Skin(face, v, z + 0.4f)).normalized;
                scales[n++] = MakeScale(back, Skin(face, v, z, 0.3f) - new Vector3(0f, 0f, Break), Quaternion.LookRotation(fore, Out(face, z)), 2f, 2.9f, 0.3f * (1f - row / 3f));
            }
            BuildSkull();
            // The gills: in the back of the neck, under its scales.
            int[] at = { 5, 7, 8, 10 };
            for (int i = 0; i < Gills; i++)
            {
                float w = Girth(at[i]);
                Transform seat = gillSeats[i] = Smith.Node(spine[at[i]], "Gill seat", new Vector3(0f, w * 0.98f, 0.6f));
                seat.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                Part p = gills[i] = WeakPoint("Gill " + (i + 1), 0f, 0.34f, 9, Reactor, 0.5f, 0f, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                for (int k = 0; k < 4; k++) Lamp(p.T, Foundry.Hull("basilisk gill slit", B(-0.1f, 0.9f, 0.1f, 0.03f), B(0.05f, 1.05f, 0.15f, 0.04f)), new Vector3(0f, (k - 1.5f) * 0.29f, -0.02f * k));
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(p.T, "Lip", Foundry.Hull("basilisk gill lip", B(-0.16f, 0.12f, 1.1f, 0.04f), B(0.2f, 0.22f, 1.3f, 0.05f)), trim, new Vector3(s * 0.62f, 0f, 0f), Vector3.zero);
                Ride(p, seat);
                Guard(new When(_ => bristle > 0.6f && !Turning), p);
            }
            striker = new Striker(spine, Vertebra) { TipIn = 9.4f, Elbow = 13f, Deep = 6f, TipZ = -0.3f };
        }

        /// <summary>One scale and the port under it. It is hinged at the end toward the head, and lies toward the tail.</summary>
        Scale MakeScale(Transform on, Vector3 at, Quaternion turn, float w, float len, float along)
        {
            Foundry.Rib B(float z, float a, float h, float c, float y = 0f) => new Foundry.Rib(z, a, h, c, y);
            var s = new Scale { Along = along, Seat = Smith.Node(on, "Scale seat", at) };
            s.Seat.localRotation = turn;
            string key = $"{w:0.0}{len:0.0}";
            MeshKit.Child(s.Seat, "Sill", Foundry.Hull("basilisk scale sill" + key, B(-len * 0.7f, w * 0.5f, 0.12f, 0.04f), B(0f, w * 0.7f, 0.2f, 0.06f)), iron, new Vector3(0f, -0.06f, 0f), Vector3.zero);
            s.Port = MeshKit.Child(s.Seat, "Port", Foundry.Hull("basilisk scale port" + key, B(-len * 0.55f, w * 0.2f, 0.1f, 0.03f), B(-len * 0.12f, w * 0.44f, 0.14f, 0.04f)), blind, new Vector3(0f, 0.05f, 0f), Vector3.zero).GetComponent<MeshRenderer>();
            Transform h = Smith.Node(s.Seat, "Scale", new Vector3(0f, 0.12f, 0f));
            MeshKit.Child(h, "Plate", Foundry.Hull("basilisk scale" + key, B(-len, w * 0.08f, 0.05f, 0.01f, 0.16f), B(-len * 0.72f, w * 0.7f, 0.12f, 0.04f, 0.12f), B(-len * 0.35f, w, 0.18f, 0.06f, 0.06f), B(0.12f, w * 0.72f, 0.24f, 0.08f)), along > 0.45f ? hull : trim, Vector3.zero, Vector3.zero);
            MeshKit.Child(h, "Ridge", Foundry.Hull("basilisk scale ridge" + key, B(-len * 0.96f, 0.05f, 0.08f, 0.01f, 0.2f), B(-len * 0.4f, w * 0.16f, 0.24f, 0.04f, 0.2f), B(0.1f, w * 0.2f, 0.2f, 0.05f, 0.12f)), dark, Vector3.zero, Vector3.zero);
            Kitbash.Join(h);
            s.H = Bones.Bend(h, Vector3.right, -3f, 86f, 2.4f, 0.34f);
            return s;
        }

        /// <summary>What the prow is hung on: a brow, two swept horns and a frill, with a slit of an eye to each side.</summary>
        void BuildSkull()
        {
            Foundry.Rib B(float z, float w, float h, float c, float y = 0f) => new Foundry.Rib(z, w, h, c, y);
            skull = Smith.Node(spine[Bones2 - 1], "Skull", new Vector3(0f, 0f, Vertebra));
            Transform t = Smith.Node(skull, "Case");
            MeshKit.Child(t, "Cranium", Foundry.Hull("basilisk cranium", B(-0.7f, 1.3f, 1.1f, 0.35f), B(0.2f, 2.5f, 1.7f, 0.55f), B(1.2f, 2.8f, 1.7f, 0.5f), B(1.7f, 2.4f, 1.3f, 0.4f)), hull, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Brow", Foundry.Hull("basilisk brow", B(-1.6f, 0.3f, 0.2f, 0.05f, 0.7f), B(0.3f, 2f, 0.5f, 0.15f, 0.3f), B(2.6f, 1.5f, 0.24f, 0.08f, -0.1f)), trim, new Vector3(0f, 0.95f, 0f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                MeshKit.Child(t, "Horn", Foundry.Rod("basilisk horn" + s, 7, 0.36f, 0.02f, new Vector3(s * 1f, 0.7f, 0.4f), new Vector3(s * 1.7f, 1.4f, -0.8f), new Vector3(s * 2f, 1.7f, -2.4f), new Vector3(s * 1.7f, 1.5f, -4f)), trim, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Low horn", Foundry.Rod("basilisk low horn" + s, 6, 0.26f, 0.02f, new Vector3(s * 1.2f, -0.2f, 0.4f), new Vector3(s * 2.1f, -0.4f, -0.6f), new Vector3(s * 2.4f, -0.5f, -2f)), dark, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Eye", MeshKit.Box(new Vector3(0.08f, 0.13f, 0.9f)), Look.Glow(Fire, 2.4f), new Vector3(s * 1.36f, 0.42f, 1.2f), new Vector3(0f, s * -6f, s * 20f));
                MeshKit.Child(t, "Eye ridge", Foundry.Hull("basilisk eye ridge", B(-0.7f, 0.2f, 0.12f, 0.03f), B(0.6f, 0.34f, 0.16f, 0.05f)), dark, new Vector3(s * 1.38f, 0.6f, 1.2f), new Vector3(0f, 0f, s * -18f));
            }
            Kitbash.Join(t);
        }

        protected override void PoseSecond(float dt)
        {
            bool on = Form == 2 && torn;
            Show(neck, on);
            Show(stump, on);
            foreach (Scale s in scales) if (!s.Gone) Show(s.Seat, on);
            for (int i = 0; i < Gills; i++) Show(gills[i].T, on && grown > 0.95f && gills[i].Alive);
        }

        // ---------------------------------------------------------------- how she moves

        void PoseRisen(float dt)
        {
            float t = FightTime;
            CoreOpen = !Turning && !dying && (throat || choking);
            bristle = Mathf.MoveTowards(bristle, bristleTo, dt * 1.6f);
            foreach (Turret g in guns)
            {
                if (g.Dead) continue;
                g.Kick.Tick(0f, 3.6f, 0.5f, dt);
                g.Tubes.localPosition = new Vector3(0f, 0.4f, 0.6f + Mathf.Clamp(g.Kick.At, -0.55f, 0.3f));
                g.Train.Aim = 6f + 28f * bristle + 4f * Mathf.Sin(t * 1.5f - g.Along * 0.6f + g.Way);
            }
            foreach (Scale s in scales)
            {
                // A wave of it from tail to head; standing, they shiver.
                float up = Tunnel.EaseInOut(bristle * 1.7f - s.Along * 0.7f);
                s.H.Aim = up * (66f + 3f * Mathf.Sin(t * 9f + s.Along * 30f)) + (1f - up) * (4f + 4f * Mathf.Sin(t * 1.6f - s.Along * 9f));
                s.Port.sharedMaterial = up > 0.5f && !dying && (lit < 0 || Mathf.RoundToInt(s.Along * 40f) % 2 == lit) ? armed : blind;
            }
            // Her fins are spread now, to hold her up.
            for (int k = 0; k < 4; k++) if (!fins[k].Limp) fins[k].Aim = dying ? 0f : (k < 2 ? 1f : -1f) * (k % 2 == 0 ? 1f : -1f) * 12f * risen + 9f * Mathf.Sin(t * 0.8f + k * 0.5f);
            bool striking = striker.Held > 0.1f;
            for (int k = 0; k < 4; k++) jaws[k].Aim = throat ? 54f + 3f * Mathf.Sin(t * 17f + k) : choking ? 38f + 6f * Mathf.Sin(t * 2.6f) : striking ? 30f * striker.Held : 5f + 3f * Mathf.Sin(t * 1.4f + k * 0.4f);

            float roll = Mathf.Sin(t * 0.5f);
            frame.Shift = Vector3.Lerp(Vector3.zero, new Vector3(-1.2f, -4.4f, -1f), risen) + new Vector3(0.5f * roll, 0.3f * Mathf.Sin(t * 0.8f), 0f) + (dying ? new Vector3(0f, -3f * breakUp, 2f * breakUp) : Vector3.zero);
            frame.Lean = new Vector3(Mathf.Lerp(-3f, 30f, risen) - 16f * breakUp, -24f * risen + roll * 4f, roll * -3f + list * (1f - risen) - 20f * breakUp);
            bow.Aim = torn ? 0f : -10f * risen; stern.Aim = Mathf.Sin(t * 0.7f) * 1.2f;

            if ((smoke -= dt) <= 0f && State != St.Done)
            {
                smoke = 0.09f;
                // It still runs off her.
                if (risen > 0f && !dying) Vfx.I.Wake(back.TransformPoint(new Vector3(Random.Range(-5f, 5f), -2.6f, Random.Range(0f, 6f))), new Color(0.2f, 0.26f, 0.28f), 1.4f);
                if (Halved && torn) Vfx.I.Burn(spine[4].position + Random.insideUnitSphere, 1.1f, 0.4f);
            }
            if (!torn) return;

            neck.localScale = Vector3.one * grown;
            neck.rotation = Quaternion.identity;
            Vector3 mark = PlayerReady ? G.Player.Position : Vector3.zero, root = spine[0].position;
            tip = Vector3.Lerp(tip, tipTo + (dying || Turning ? Vector3.zero : new Vector3(1.9f * Mathf.Sin(t * 0.62f), 0.9f * Mathf.Sin(t * 1.1f), 0f)), 1f - Mathf.Exp(-dt * rush));
            look = Vector3.Slerp(look.sqrMagnitude < 0.1f ? Vector3.back : look, (throat ? look : (mark - tip).normalized), 1f - Mathf.Exp(-dt * 5f));
            // Up out of the wound, over, and down to where she looks at you.
            Vector3 b = root + new Vector3(-3.2f * Mathf.Sin(t * 0.4f), 5.5f, -4f) * grown, c = tip - look * (6.5f * grown) + Vector3.up * (3.6f * grown);
            Rehang.Lay(spine, Vertebra * grown, b, c, tip, new Vector3(0f, 0.6f, -1f));
            striker.Tick(dt, new Vector3(0f, 0.4f, -1f));
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen), Core);
            foreach (Turret g in guns) { g.Lit = false; g.Lamp.sharedMaterial = blind; }
            StartCoroutine(Glide(1.8f, BodyAngle, 0f, Reared));
            // Something in the fore body is trying to get out.
            float knock = 0f;
            for (float t = 0f; t < 1.15f; t += Time.deltaTime)
            {
                risen = 0.4f * Tunnel.EaseInOut(t / 1.15f);
                if ((knock -= Time.deltaTime) <= 0f)
                {
                    knock = Mathf.Lerp(0.3f, 0.12f, t);
                    Vector3 at = body.TransformPoint(Skin(Random.Range(0, 8), 0.5f, Random.Range(-10f, 0f), 0.2f));
                    Vfx.I.Fireball(at, 0.9f, Fire);
                    Effects.I.Debris(at, Tint * 0.5f, 3, 1.2f);
                    AudioHub.I.Play(Sfx.Hit, 0.8f, 0.3f + 0.1f * t);
                    Juice.I.Shake(0.2f);
                    frame.Kick(Vector3.zero, new Vector3(Random.Range(-20f, 20f), Random.Range(-14f, 14f), Random.Range(-20f, 20f)));
                }
                yield return null;
            }
            // What she keeps of it comes off first: the prow, the reactor, and one gun from every face.
            prow = front.Find("Prow");
            heart = keel.Find("Reactor");
            prow.SetParent(body, true);
            heart.SetParent(prow, true);
            foreach (Turret g in guns)
            {
                Transform seat = g.Train.T.parent;
                if (!seat.IsChildOf(front)) continue;
                if (g.Along == 2) seat.SetParent(body, true); else g.Dead = true;
            }
            Vector3 middle = front.TransformPoint(new Vector3(0f, 0f, -7f));
            for (int k = 0; k < 5; k++) Vfx.I.Fireball(front.TransformPoint(new Vector3(Random.Range(-2f, 2f), Random.Range(-1f, 1f), -2.6f * k)), 2.2f, Fire);
            Breakup.I.Wreck(front, middle, new Vector3(0f, -3f, 8f), 1.8f, 2.2f, 0.4f, 60);
            front.gameObject.SetActive(false);
            torn = true;
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.45f);
            Juice.I.Shake(0.9f); Juice.I.Flash(Fire, 0.3f); Juice.I.HitStop(0.09f);
            Vector3 root = spine[0].position;
            tip = tipTo = root + Vector3.back * 0.5f;
            look = Vector3.up;
            Body.Radius = 3f;

            var work = new Rehang();
            work.Take(prow, skull, new Vector3(0f, 0f, 1.75f), Quaternion.Euler(0f, 180f, 0f), 0.3f, 1.25f, new Vector3(0f, 0f, 2f), 0.95f, () => Rehang.Clang(prow.position, Fire, 0.9f));
            work.Take(heart, prow, new Vector3(0f, 0f, -0.75f), Quaternion.identity, 0.2f, 1.1f, Vector3.zero, 1f);
            int n = 0;
            foreach (Turret g in guns)
            {
                if (g.Along != 2) continue;
                int k = 2 + n;      // one to a vertebra, to alternate sides
                float s = n % 2 == 0 ? 1f : -1f, w = Girth(k);
                Transform seat = g.Train.T.parent;
                work.Take(seat, spine[k], new Vector3(s * w * 1.02f, 0.05f, 0.8f), Quaternion.LookRotation(Vector3.forward, Vector3.right * s), 0.75f + 0.12f * n, 0.8f, new Vector3(s * 3f, 1f, 0f), 0.72f, () => Rehang.Clang(seat.position, Fire, 0.25f));
                n++;
            }
            Vector3 coreWas = Core.T.localScale;
            work.At(1.1f, () => AudioHub.I.Play(Sfx.Warning, 0.9f, 0.35f));
            Vector3 high = new Vector3(0f, 9.5f, Reared - 2f), idle = new Vector3(0f, 1.6f, 7.4f);
            rush = 5f;
            yield return work.Run(t =>
            {
                risen = Mathf.Max(0.4f, Become.Heavy(t, 0f, 1.6f));
                grown = Mathf.Max(0.05f, Tunnel.EaseInOut(t / 1.35f));
                Core.T.localScale = Vector3.Lerp(coreWas, coreWas * 0.66f, Tunnel.EaseInOut(t / 1.3f));
                tipTo = t < 1.3f ? Vector3.Lerp(root, high, Tunnel.EaseInOut(t / 1.2f)) : idle;
                if (Random.value < 0.5f) Vfx.I.Wake(spine[Random.Range(0, Bones2)].position, new Color(0.22f, 0.28f, 0.3f), 2f);
            });
            grown = risen = 1f;
            tipTo = idle;
            // And then the scales, from her tail to her head.
            lit = -1;
            bristleTo = 1f;
            for (int k = 0; k < 6; k++) { AudioHub.I.Play(Sfx.Hit, 0.5f, 0.45f + 0.07f * k); yield return Wait(0.09f); }
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.1f);
            Juice.I.Shake(0.5f); Juice.I.Aberrate(0.4f);
            throat = true;
            yield return Wait(0.7f);
            throat = false;
            bristleTo = 0f;
            rush = 2.2f;
            foreach (Part p in gills) p.Targetable = true;
            yield return Wait(0.25f);
        }

        // ---------------------------------------------------------------- what she does

        protected override IEnumerator SecondRound()
        {
            yield return Broadside();
            for (int k = 0; k < (Halved ? 3 : 2); k++) yield return Strike(k);
            yield return Breathe();
            yield return Wait(0.5f);
        }

        /// <summary>Every other twelfth of the ring, and then the others, from under the scales. They stand for a while after, to cool.</summary>
        IEnumerator Broadside()
        {
            Warn();
            bristleTo = 1f;
            tipTo = new Vector3(0f, 3.4f, 8.5f);
            float beat = Halved ? 0.82f : 0.98f;
            // Past half her strength she doesn't always change over.
            int[] beats = Halved ? new[] { 0, 1, 1, 0, 1, 0 } : new[] { 0, 1, 0, 1 };
            float at = (PlayerReady ? G.Player.Angle : 0f) - Mathf.PI / 12f;
            FlankFire fire = FlankFire.Create(G.HazardRoot, beats, at, beat, 1.3f, Port, Fire);
            G.AddHazard(fire);
            int done = 0;
            while (!fire.Dead && fire.Fired < beats.Length)
            {
                lit = beats[Mathf.Min(fire.Fired, beats.Length - 1)];
                if (fire.Fired != done)
                {
                    done = fire.Fired;
                    AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.85f);
                    Juice.I.Shake(0.28f);
                    foreach (Turret g in guns) if (!g.Dead) g.Kick.Speed -= 12f;
                    foreach (Scale s in scales) s.H.Kick(-120f);
                    frame.Kick(new Vector3(0f, 0f, 1.4f), new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f)));
                }
                yield return null;
            }
            lit = -1;
            yield return Wait(Halved ? 1.9f : 2.3f);
            bristleTo = 0f;
        }

        Vector3 Port(int k)
        {
            Scale s = scales[k * 5 % scales.Length];
            return s.Gone ? skull.position : s.Seat.position;
        }

        /// <summary>The whole neck across the ring, with a drag to it.</summary>
        IEnumerator Strike(int k)
        {
            Warn();
            float at = PlayerReady ? G.Player.Angle : 0f, way = Random.value < 0.5f ? 1f : -1f;
            striker.Blow = Blow(at, way * (Halved ? 1.5f : 1.1f), 2.1f, Halved ? 1f : 1.15f, 0.95f, 5.4f, 13f, 0.3f);
            LimbBlow mine = striker.Blow;
            while (!mine.Struck && !mine.Over && !mine.Dead) yield return null;
            if (mine.Struck) Rehang.Clang(Tunnel.Ring(at), Fire, 0.9f);
            while (!mine.Dead && !mine.Over) yield return null;
            yield return Wait(0.45f);
        }

        /// <summary>Fire from the throat, drawn round the ring; and after it she has to get her breath.</summary>
        IEnumerator Breathe()
        {
            Warn();
            tipTo = new Vector3(0f, 0.4f, 7f);
            yield return Wait(0.45f);
            throat = true;
            float way = Random.value < 0.5f ? 1f : -1f, rate = way * (Halved ? 1.55f : 1.25f), from = (PlayerReady ? G.Player.Angle : 0f) - way * 1.55f;
            const float warn = 1.1f, hold = 2.6f;
            var fan = Cone(from, 0.32f, rate, hold, Fire, warn);
            for (float t = 0f; t < warn + hold && fan != null && !fan.Dead; t += Time.deltaTime)
            {
                look = Vector3.Slerp(look, (Tunnel.Ring(from + rate * Mathf.Max(0f, t - warn)) - tip).normalized, 1f - Mathf.Exp(-Time.deltaTime * 9f));
                if (t > warn && Random.value < 0.5f) Effects.I.Muzzle(muzzle.position, Fire, 1.8f);
                yield return null;
            }
            yield return Wait(Halved ? 1.3f : 1.7f);
            throat = false;
            tipTo = new Vector3(0f, 1.6f, 7.4f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            int i = System.Array.IndexOf(gills, p);
            if (i < 0) return;
            Become.Give(gillSeats[i].position, Fire, 1.6f);
            Bones.Jolt(0.9f);
            tip += Random.insideUnitSphere * 2f;
            Tear(6 + i * 3);
            if (Gilled || choking) return;
            // Nothing cools her any more, and she can't shut her mouth.
            choking = true;
            AudioHub.I.Play(Sfx.Warning, 0.9f, 0.5f);
            Juice.I.Shake(0.5f);
        }

        void Tear(int i)
        {
            Scale s = scales[i % scales.Length];
            if (s.Gone) return;
            s.Gone = true;
            Vector3 at = s.Seat.position;
            Effects.I.Sparks(at, Fire, 5);
            Bones.Shed(s.Seat, new Vector3(at.x * 0.6f + Random.Range(-3f, 3f), Random.Range(1f, 5f), 6f));
        }

        protected override void OnSecondHalved()
        {
            for (int i = 1; i < scales.Length; i += 6) Tear(i);
            Become.Give(spine[4].position, Fire, 2f);
            if (!mast.Limp) { mast.Limp = true; mast.Droop = -52f; }
            Bones.Jolt(1.6f);
        }

        /// <summary>She rears to her full height and burns from the wound upward; the scales come off as it passes them, and she goes over backward.</summary>
        IEnumerator DieRisen()
        {
            throat = choking = false;
            if (striker.Blow != null && !striker.Blow.Dead) striker.Blow.LetGo();
            StartCoroutine(Glide(0.8f, BodyAngle, 0f, Reared + 2f));
            AudioHub.I.Play(Sfx.Warning, 1f, 0.3f);
            rush = 3.5f;
            tipTo = new Vector3(0f, 10f, Reared - 3f);
            bristleTo = 1f; lit = -1;
            int torn2 = 0;
            for (float t = 0f; t < 2.9f; t += Time.deltaTime)
            {
                float u = t / 2.9f;
                if (u > 0.55f)
                {
                    float fall = Mathf.InverseLerp(0.55f, 1f, u);
                    breakUp = Tunnel.EaseInOut(fall);
                    tipTo = Vector3.Lerp(new Vector3(0f, 10f, Reared - 3f), new Vector3(7f, -13f, Reared + 6f), fall * fall);
                }
                while (torn2 < scales.Length && torn2 < u * 1.2f * scales.Length) Tear(torn2++);
                int k = Mathf.Min(Bones2 - 1, Mathf.FloorToInt(u * 1.3f * Bones2));
                if (Random.value < 0.35f) Vfx.I.Fireball(spine[k].position + Random.insideUnitSphere * 0.6f, 1.4f, Fire);
                if (Random.value < 0.4f) Vfx.I.Burn(spine[Random.Range(0, k + 1)].position, 1.8f, Random.value);
                yield return null;
            }
            Vfx.I.Fireball(CentrePos + Vector3.down * 3f, 5f, Fire);
            Blast(6.5f);
        }
    }

    /// <summary>
    /// The Basilisk's broadside (RSG-T313): the ring is cut in twelfths, and every other one is struck on each beat, the ones to come next being marked as soon as the last
    /// have fallen: one step aside, and back. Fire: a roll goes through.
    /// </summary>
    public sealed class FlankFire : Standing
    {
        const int Slots = 12, Each = 2;
        const float Slot = Tunnel.TwoPi / Slots, Burn = 0.17f, Fly = 0.34f;
        int[] beats;
        float from, beat;
        System.Func<int, Vector3> port;
        readonly MeshRenderer[] marks = new MeshRenderer[Slots];
        readonly Transform[] shells = new Transform[Slots / 2 * Each];
        readonly Vector3[] starts = new Vector3[Slots / 2 * Each];
        Color color;
        int aimed = -1, fired;

        /// <summary>beats: which half is struck each time, 0 or 1. from: where the first twelfth begins.</summary>
        public static FlankFire Create(Transform parent, int[] beats, float from, float beat, float warn, System.Func<int, Vector3> port, Color color)
        {
            FlankFire f = New<FlankFire>(parent, "Flank Fire", warn, beat * (beats.Length - 1) + Burn, false);
            f.beats = (int[])beats.Clone(); f.from = from; f.beat = beat; f.port = port; f.color = color;
            for (int i = 0; i < Slots; i++) f.marks[i] = Mark(f.transform, from + (i + 0.5f) * Slot, Slot * 0.46f);
            Mesh dart = Foundry.Lathe("port shell", 6, new Vector2(-0.35f, 0f), new Vector2(0f, 0.17f), new Vector2(1.9f, 0f));
            for (int i = 0; i < f.shells.Length; i++)
            {
                f.shells[i] = MeshKit.Child(f.transform, "Shell", dart, Look.Glow(color, 2.2f), Vector3.zero, Vector3.zero).transform;
                f.shells[i].gameObject.SetActive(false);
            }
            f.Draw(0f);
            return f;
        }

        /// <summary>How many of its salvos have come down.</summary>
        public int Fired => Age < WarnTime ? 0 : Mathf.Min(beats.Length, Mathf.FloorToInt((Age - WarnTime) / beat) + 1);

        int SlotOf(float a) => Mathf.FloorToInt(Mathf.Repeat(a - from, Tunnel.TwoPi) / Slot) % Slots;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, since = at - WarnTime;
            if (r < 0.75f || since < 0f) return false;
            int n = Mathf.FloorToInt(since / beat);
            if (n >= beats.Length || since - n * beat > Burn) return false;
            float a = Mathf.Atan2(p.y, p.x), w = hull / r;
            return SlotOf(a - w) % 2 == beats[n] || SlotOf(a + w) % 2 == beats[n];
        }

        /// <summary>The nearest twelfth that the next salvo leaves alone; but not before the last has burnt out.</summary>
        public override float LaneAt(float angle)
        {
            float since = Age - WarnTime;
            int n = since < 0f ? 0 : Mathf.FloorToInt((since - Burn) / beat) + 1;
            if (n >= beats.Length) return float.NaN;
            int s = SlotOf(angle);
            if (s % 2 != beats[n]) return Tunnel.Wrap(from + (s + 0.5f) * Slot);
            float before = from + (s - 0.5f) * Slot, after = from + (s + 1.5f) * Slot;
            return Tunnel.Wrap(Mathf.Abs(Tunnel.Delta(angle, before)) < Mathf.Abs(Tunnel.Delta(angle, after)) ? before : after);
        }

        protected override void Draw(float dt)
        {
            int next = Fired;
            float left = WarnTime + next * beat - Age;
            bool blink = Mathf.Repeat(left * (left < 0.45f ? 9f : 4.5f), 1f) < 0.6f;
            for (int i = 0; i < Slots; i++) marks[i].enabled = next < beats.Length && i % 2 == beats[next] && blink;
            // The shells that belong to the last salvo go on by; then they are the next one's.
            float gone = next > 0 ? Age - WarnTime - (next - 1) * beat : float.MaxValue;
            int salvo = gone < Fly * 0.7f ? next - 1 : next;
            bool fly = salvo < beats.Length && (salvo < next || left < Fly);
            if (fly && aimed != salvo) { aimed = salvo; for (int i = 0; i < shells.Length; i++) starts[i] = port(i + salvo * 3); }
            for (int i = 0; i < shells.Length; i++)
            {
                shells[i].gameObject.SetActive(fly);
                if (!fly) continue;
                float k = 1f + (Age - WarnTime - salvo * beat) / Fly;
                Vector3 to = Tunnel.Ring(from + (i / Each * 2 + beats[salvo] + 0.28f + 0.44f * (i % Each)) * Slot);
                shells[i].position = Vector3.LerpUnclamped(starts[i], to, k);
                shells[i].rotation = Quaternion.LookRotation(starts[i] - to);
                shells[i].localScale = Vector3.one * Mathf.Clamp01((1.7f - k) * 2f);
            }
            while (fired < next)
            {
                for (int i = 0; i < Slots; i++) if (i % 2 == beats[fired]) Effects.I.Burst(Tunnel.Ring(from + (i + 0.5f) * Slot), color, 1.3f, 7, false);
                fired++;
            }
        }
    }
}
