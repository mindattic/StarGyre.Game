using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// The Hush's second form (RSG-T313). The fighter was only what it hid in. It draws its wings over itself like a cloak, and all sound goes with them;
    /// behind them it drops the ship, and its own shell comes out of the housing leaf from leaf until it is a black sphere in four plates, with the
    /// vanes of its wings for fins and its two forearms for needles. When the plates stand off the core you can shoot in between them; and what it says goes out
    /// by the same way. It draws the sound in first: when your own guns go quiet, get behind a plate. Closed, it turns its needles on you and
    /// drags them round the ring.
    /// </summary>
    public sealed partial class Hush
    {
        const int Leaves = 4;
        const float Ball = 3.5f, Hidden = 0.45f;          // the sphere, and how far round from its middle a plate that stands off still covers
        readonly Transform[] leaves = new Transform[Leaves];
        readonly Skeleton.Hinge[] brows = new Skeleton.Hinge[Leaves], fins = new Skeleton.Hinge[Leaves];
        readonly bool[] torn = new bool[Leaves];
        readonly LimbBlow[] drags = new LimbBlow[2];
        readonly Transform[] needles = new Transform[2];
        readonly Vector3[] points = new Vector3[2];
        float turned, turnRate, apart, apartTo, grownTo, grownNow = 0.02f, cloak, compass, wake;
        bool loud, sphere, armed;

        public override bool HasSecond => true;
        protected override float SecondUptime => 0.36f;

        void BuildSecond()
        {
            for (int i = 0; i < Leaves; i++)
            {
                Transform t = leaves[i] = Joint(frame, "Leaf " + i, default, P(0f, 0f, LeafAt(i) * Mathf.Rad2Deg));
                // Its middle lies along +x. Three courses, each lapping the one behind it; the first is a lid of its own.
                float q = 0.98f;
                Vector3 pin = P(Mathf.Sin(q), 0f, -Mathf.Cos(q)) * Ball;
                Transform b = Joint(t, "Brow", pin);
                Bit(b, "Plate", Course("hush brow", 0.05f, 1.04f, 0.14f, pin), plate);
                Bit(b, "Edge", Foundry.Rod("hush brow edge", 6, 0.05f, 0.09f, On3(0f, 0.1f, 0.1f) - pin, On3(0f, 0.4f, 0.16f) - pin, On3(0f, 0.7f, 0.18f) - pin, On3(0f, 1f, 0.16f) - pin), trim);
                for (int s = -1; s <= 1; s += 2) Bit(b, "Rib", Foundry.Rod("hush brow rib" + s, 5, 0.04f, 0.07f, On3(s * 0.4f, 0.2f, 0.12f) - pin, On3(s * 0.42f, 0.55f, 0.16f) - pin, On3(s * 0.44f, 0.95f, 0.16f) - pin), steel);
                Kitbash.Join(b);
                Bit(t, "Plate", Course("hush belt", 0.96f, 1.98f, 0.06f, Vector3.zero), black);
                Bit(t, "Plate", Course("hush stern", 1.9f, 2.98f, 0f, Vector3.zero), plate);
                for (int s = -1; s <= 1; s += 2)
                {
                    Of("SpaceExcalibur_Armor_02", black).Fill(0.22f, 0.8f, 2.4f).Put(t, On3(s * 0.38f, 1.45f, 0.12f), P(0f, 8f, s * 22f));
                    Bit(t, "Seam", Foundry.Rod("hush leaf seam" + s, 6, 0.06f, 0.06f, On3(s * 0.74f, 1f, -0.05f), On3(s * 0.74f, 1.5f, -0.05f), On3(s * 0.74f, 2.1f, -0.05f), On3(s * 0.74f, 2.7f, -0.05f)), steel);
                    // The inside is ribbed, and holds the arm that carries the leaf.
                    Bit(t, "Arm", Foundry.Rod("hush leaf arm" + s, 7, 0.12f, 0.17f, P(0.6f, s * 0.2f, 0.9f), P(1.7f, s * 0.7f, 1.1f), On3(s * 0.4f, 1.6f, -0.2f)), steel);
                }
                Bit(t, "Hinge", Turned("hush leaf hinge", 9, -1.1f, 0f, -1.1f, 0.13f, 1.1f, 0.13f, 1.1f, 0f), steel, pin * 0.97f, P(-90f, 0f, 0f));
                Kitbash.Join(t, b);
                brows[i] = Bones.Bend(b, Vector3.down, -2f, 78f, 2.4f, 0.6f);
            }
        }

        static float LeafAt(int i) => (i + 0.5f) * Tunnel.TwoPi / Leaves;
        /// <summary>A place on the sphere: round from the leaf's middle, back from its front, and off its face.</summary>
        static Vector3 On3(float a, float q, float off) => P(Mathf.Cos(a) * Mathf.Sin(q), Mathf.Sin(a) * Mathf.Sin(q), -Mathf.Cos(q)) * (Ball + off);

        static Mesh Course(string key, float from, float to, float lift, Vector3 pin) => Foundry.Sheet(key, 11, 6, (u, v) =>
        {
            float q = Mathf.Lerp(from, to, v), a = (u - 0.5f) * 1.53f;
            // The free edge is cut in a shallow wave.
            return On3(a, q + 0.05f * Mathf.Sin(u * Mathf.PI * 3f) * (1f - v), lift) - pin;
        }, (u, v) => 0.12f);

        // ---------------------------------------------------------------- how it moves

        /// <summary>Where a leaf's middle is, round the ring.</summary>
        float LeafNow(int i) => LeafAt(i) + turned;
        private protected override bool Barred(float angle, float from, out Vector3 at)
        {
            at = CentrePos + Forge.Polar(angle, Ball * 0.8f, -2f);
            return Form == 2 && from < at.z && Behind(angle, 0f);
        }

        /// <summary>Is there a plate between the core and this place?</summary>
        internal bool Behind(float angle, float room)
        {
            for (int i = 0; i < Leaves; i++) if (!torn[i] && Mathf.Abs(Tunnel.Delta(LeafNow(i), angle)) < Hidden - room) return true;
            return false;
        }

        /// <summary>The middle of the nearest way in.</summary>
        float WayIn(float from)
        {
            float best = 9f, at = from;
            for (int i = 0; i < Leaves; i++) { float a = LeafNow(i) + Tunnel.TwoPi / Leaves * 0.5f, d = Mathf.Abs(Tunnel.Delta(a, from)); if (d < best) { best = d; at = a; } }
            return at;
        }

        protected override void PoseSecond(float dt)
        {
            if (Form == 1) { foreach (Transform t in leaves) Show(t, false); return; }
            wake += dt;
            if (!sphere) { PoseCloak(); return; }
            apart = Mathf.MoveTowards(apart, apartTo, dt * 1.7f);
            grownNow = Mathf.MoveTowards(grownNow, grownTo, dt * 0.95f);
            turned += turnRate * dt;
            float open = Tunnel.EaseInOut(apart), size = Mathf.Max(0.02f, Tunnel.EaseInOut(grownNow)), fall = dying ? Mathf.Max(0f, sag - 0.4f) : 0f;
            for (int i = 0; i < Leaves; i++)
            {
                if (torn[i]) continue;
                float a = LeafNow(i), breath = 0.12f * Mathf.Sin(FightTime * 1.5f + i * 1.57f);
                // In its last moments they just drift off it.
                leaves[i].localPosition = P(Mathf.Cos(a), Mathf.Sin(a), 0f) * (open * (2.9f + breath) + fall * (1.1f + 0.3f * i)) + P(0f, 0f, 0.5f * open - 0.6f * fall);
                leaves[i].localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg) * Quaternion.Euler(fall * 14f * (i - 1.5f), -16f * open + fall * 20f, 0f);
                leaves[i].localScale = Vector3.one * size;
                brows[i].Aim = 34f * open + (hush > 0f ? -6f : 4f * Mathf.Sin(FightTime * 2.1f - i)) + fall * 30f;
                if (fins[i] != null && fins[i].T != null) fins[i].Aim = 6f + 5f * Mathf.Sin(FightTime * 1.3f + i) + 26f * open;
            }
            if (dying) return;
            foreach (Wing w in wings) w.Cowl.Aim = CoreOpen || Turning && open > 0.5f ? 112f : 0f;
            body.Lean = P(3f * Mathf.Sin(FightTime * 0.7f), 4f * Mathf.Sin(FightTime * 0.5f), 0f);
            body.Shift = P(0f, 0f, -0.6f * hush);
            if (armed) for (int n = 0; n < 2; n++) PoseNeedle(n, dt);
        }

        /// <summary>The wings come over in front of it and close.</summary>
        void PoseCloak()
        {
            float c = Tunnel.EaseInOut(cloak);
            foreach (Wing w in wings)
            {
                w.Beat.Tick(Time.deltaTime);
                w.Cowl.Aim = 0f;
                w.Arm.Reach = Vector3.Lerp(Rest(w), P(-w.Side * 1.4f, -3.4f + w.Side * 0.5f, -4.8f - w.Side * 0.35f), c);
                w.Arm.Elbow = Vector3.Slerp(P(w.Side * 0.4f, 1f, 0f), P(w.Side, 0.35f, -0.2f), c);
                w.Arm.Wrist = P(30f * c, 0f, 0f);
                for (int k = 0; k < Plates; k++) if (w.Fan[k].T != null) w.Fan[k].Aim = Mathf.Lerp(58f + 35f * k, 96f + 34f * k, c) + 5f * Mathf.Sin(wake * 23f + k) * c;
            }
            body.Lean = P(10f * c, 0f, 0f);
            body.Shift = P(0f, -0.4f * c, 0.8f * c);
        }

        /// <summary>The two lie opposite each other like a compass needle, seeking you; and are brought down with their blows.</summary>
        void PoseNeedle(int n, float dt)
        {
            Transform t = needles[n];
            LimbBlow b = drags[n];
            bool on = b != null && !b.Dead;
            if (n == 0) compass = Tunnel.Wrap(compass + Mathf.Clamp(Tunnel.Delta(compass, on ? b.Angle() : (PlayerReady ? G.Player.Angle : compass) + 0.35f * Mathf.Sin(FightTime * 1.1f)), -3f * dt, 3f * dt));
            float a = on ? b.Angle() : compass + n * Mathf.PI;
            Vector3 root = frame.TransformPoint(P(Mathf.Cos(a), Mathf.Sin(a), 0.25f) * 1.7f), way = Forge.Polar(a, 1f, 0.35f + 0.05f * Mathf.Sin(FightTime * 1.7f + n)).normalized;
            if (on)
            {
                Vector3 cocked = Forge.Polar(a, 1f, -0.25f).normalized, down = (Forge.Polar(a, 8.6f, -0.4f) - root).normalized;
                way = Vector3.Slerp(way, Vector3.Slerp(cocked, down, b.Down), b.Raised).normalized;
            }
            points[n] = points[n] == Vector3.zero ? way : Vector3.Slerp(points[n], way, 1f - Mathf.Exp(-dt * (on && b.Down > 0f ? 45f : 8f))).normalized;
            t.SetPositionAndRotation(root, Quaternion.LookRotation(points[n], Vector3.Cross(points[n], Vector3.forward)));
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen, p => WayIn(G.Player.Angle)), Core);
            loud = false;
            hush = 1f;          // the whole of it goes by without a sound
            foreach (Wing w in wings)
            {
                w.Open = 0f;
                if (w.Fan[Plates - 1].T != null && w.Fan[Plates - 1].T.IsChildOf(frame)) Bones.Shed(w.Fan[Plates - 1].T, P(w.Side * 4f, 3f, 5f));
            }
            yield return Over(0.95f, e => cloak = e);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { Juice.I.Shake(0.05f); yield return null; }
            // Behind them the ship it wore comes away.
            Bones.Shed(works, P(0f, -5f, 7f), 2.4f);
            Bones.Shed(shell, P(1.5f, 6f, 9f), 2.6f);
            Effects.I.Burst(shell.position, Pale, 2.4f, 18, false);
            Juice.I.Shake(0.4f);

            var go = new Rehang();
            for (int n = 0; n < 2; n++)
            {
                Wing w = wings[n];
                Transform low = needles[n] = w.Wrist.parent, up = low.parent;
                // The upper arms have nothing to hang on now.
                low.SetParent(frame, true);
                points[n] = low.forward;
                Bones.Shed(up, P(w.Side * 7f, 4f, 3f), 2.4f);
                w.Wrist.localRotation = Quaternion.identity;
                go.Take(w.Cowl, frame, P(w.Side * 1.36f, 0f, 0.12f), Quaternion.identity, 0f, 0.9f);
                for (int k = 0; k < Plates - 1; k++)
                {
                    int leaf = LeafFor(n, k);
                    Skeleton.Hinge fin = w.Fan[k];
                    fins[leaf] = fin;
                    // The root of it at the leaf's shoulder, the vane outward, raked back.
                    go.Take(fin, leaves[leaf], P(Ball, 0f, -0.4f), Quaternion.LookRotation(P(0.42f, 0f, 0.9f), P(-0.9f, 0f, 0.42f)), 0.55f + 0.14f * (n * 2 + k), 1.05f, P(1.5f, 0f, -1.5f), () =>
                    {
                        Effects.I.Sparks(fin.T.position, Pale, 8);
                        Juice.I.Shake(0.18f);
                    });
                }
            }
            sphere = true;
            grownTo = 1f; apart = 0f; apartTo = 0.45f; turnRate = 2.4f;
            foreach (Transform t in leaves) t.gameObject.SetActive(true);
            body.Roll = 0f;
            go.Take(eye, frame, P(0f, 0f, -0.15f), Quaternion.identity, 0f, 0.9f);
            compass = PlayerReady ? G.Player.Angle : 0f;
            go.At(0.7f, () => armed = true);        // the needles swing out as soon as there is a sphere to stand them on
            go.At(1.75f, () => { apartTo = 0f; turnRate = 0.4f; });
            yield return go.Run(_ => { });
            while (apart > 0f) yield return null;
            // Shut. It is still quiet. And then everything it has been holding.
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { body.Shift = P(0f, 0f, 1.2f * t); yield return null; }
            Speak(1f);
            foreach (Skeleton.Hinge b in brows) b.Kick(500f);
            yield return Wait(0.45f);
        }

        /// <summary>Four vanes, four leaves: each goes to one on its own side.</summary>
        static int LeafFor(int wing, int k) => wing == 0 ? 1 + k : k == 0 ? 0 : 3;

        /// <summary>The sound comes back all at once.</summary>
        void Speak(float how)
        {
            hush = 0f; loud = true;
            AudioHub.I.Play(Sfx.BigBoom, how, 0.5f);
            AudioHub.I.Play(Sfx.Boom, how, 0.9f);
            AudioHub.I.Play(Sfx.Warning, 0.5f * how, 0.5f);
            Vfx.I.Warp(Core.T.position, Pale, 3.4f);
            Effects.I.Shock(Core.T.position, Pale, 6f);
            Juice.I.Shake(0.55f * how); Juice.I.Clench(0.7f * how); Juice.I.Flash(Pale, 0.16f * how);
            body.Kick(P(0f, 0f, 3f), Vector3.zero);
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            yield return Voice(Halved ? 4 : 3);
            yield return Wait(0.4f);
            yield return Needle(Halved ? 3 : 2);
            yield return Wait(0.4f);
        }

        /// <summary>The plates stand off and turn. Shoot in between them, until the sound goes.</summary>
        IEnumerator Voice(int times)
        {
            apartTo = 1f;
            turnRate = (Random.value < 0.5f ? -1f : 1f) * (Halved ? 0.75f : 0.55f);
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.35f);
            yield return Wait(0.6f);
            CoreOpen = true;
            for (int i = 0; i < times; i++)
            {
                yield return Wait(Halved ? 1.7f : 2.1f);
                const float warn = 1.35f;
                loud = false; hush = 1f;
                float rate = turnRate;
                G.AddHazard(Utterance.Create(G.HazardRoot, this, warn, 0.45f, Pale));
                for (float t = 0f; t < warn; t += Time.deltaTime)
                {
                    turnRate = Mathf.Lerp(rate, 0f, t / 0.5f);          // it stops turning well before, so that a place behind a plate stays one
                    yield return null;
                }
                Speak(0.8f);
                yield return Wait(0.55f);
                turnRate = i % 2 == 0 ? -rate : rate;
            }
            yield return Wait(0.7f);
            CoreOpen = false;
            apartTo = 0f;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.35f);
            yield return Wait(0.6f);
        }

        /// <summary>Closed and near, it brings both needles down at once, one on you and one across from you, and drags them round.</summary>
        IEnumerator Needle(int times)
        {
            yield return Glide(1f, BodyAngle, 0f, 9f);
            for (int i = 0; i < times; i++)
            {
                loud = false; hush = 1f;
                float at = PlayerReady ? G.Player.Angle : compass, way = Random.value < 0.5f ? -1f : 1f;
                for (int n = 0; n < 2; n++) drags[n] = Blow(at + n * Mathf.PI, way * (Halved ? 2.1f : 1.8f), 0.55f, 1.2f, 1.45f, 5.4f, 12.5f, 0.2f);
                yield return Wait(1.2f);
                Speak(0.6f);
                yield return Wait(1.45f);
                if (Halved) yield return RingVolley(10, 80f, 12f, G.Player.Angle);
                yield return Wait(0.75f);
            }
            yield return Home(1f);
        }

        /// <summary>One plate is broken off it for good. The way in there is wide, and so is what comes out by it.</summary>
        protected override void OnSecondHalved()
        {
            int i = 0;
            for (int k = 1; k < Leaves; k++) if (Mathf.Abs(Tunnel.Delta(LeafNow(k), G.Player.Angle)) < Mathf.Abs(Tunnel.Delta(LeafNow(i), G.Player.Angle))) i = k;
            torn[i] = true;
            Vfx.I.Fireball(leaves[i].position, 2f, Rose);
            Effects.I.Debris(leaves[i].position, new Color(0.3f, 0.34f, 0.4f), 10, 2.4f);
            Bones.Shed(leaves[i], P(Mathf.Cos(LeafNow(i)), Mathf.Sin(LeafNow(i)), 0.5f) * 7f, 2.6f);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
        }
    }

    /// <summary>
    /// What the Hush says (RSG-T313): it comes out between its plates and strikes everything that is not behind one. While it draws breath, faint bows of light run
    /// in along those lanes toward it; then its breath comes back down them as a pale fire.
    /// </summary>
    public sealed class Utterance : Standing
    {
        const int Lanes = 14, Rows = 4, Points = 5;
        Hush of;
        Skein bows;
        readonly Transform[] breath = new Transform[Lanes];
        Color color;

        public static Utterance Create(Transform parent, Hush of, float warn, float hold, Color color)
        {
            Utterance h = New<Utterance>(parent, "Utterance", warn, hold, false);
            h.of = of; h.color = color;
            for (int k = 0; k < Lanes; k++) (h.breath[k] = Blaze.Rush(h.transform, color, false)).gameObject.SetActive(false);
            h.bows = new Skein(h.transform, "Bows", Lanes * Rows, Points);
            h.Draw(0f);
            return h;
        }

        public override void Tick(float dt, Game game)
        {
            if (of == null || of.State != Boss.St.Fight) { Remove(); return; }
            base.Tick(dt, game);
        }

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            float r = p.magnitude;
            return r > 0.6f && r < 1.4f && of != null && !of.Behind(Mathf.Atan2(p.y, p.x), hull * 0.5f);
        }

        protected override void Draw(float dt)
        {
            if (of == null) return;
            bool live = Age >= WarnTime;
            float shown = Mathf.Clamp01(Age * 3f) * (1f - Left01), run = live ? (Age - WarnTime) * 3.4f : -Age * 1.15f - 0.25f * Age * Age, wide = Mathf.PI / Lanes;
            for (int k = 0; k < Lanes; k++)
            {
                float a = k * wide * 2f;
                bool safe = of.Behind(a, 0f), burns = live && Left01 <= 0f && !safe;
                if (breath[k].gameObject.activeSelf != burns) breath[k].gameObject.SetActive(burns);
                if (burns)
                {
                    Vector3 from = Forge.Polar(a, 2.6f, of.transform.position.z - 1f), to = Forge.Polar(a, 10.4f, -3f);
                    breath[k].SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                    breath[k].localScale = new Vector3(0.95f, 0.95f, (to - from).magnitude);
                }
                for (int n = 0; n < Rows; n++)
                {
                    float u = Mathf.Repeat(run + n / (float)Rows, 1f), here = safe ? 0f : shown * (live ? 1f : 0.5f * Mathf.Sin(u * Mathf.PI)) * Mathf.Clamp01(u * 5f);
                    float r = Mathf.Lerp(3.4f, 8.6f, u), z = Mathf.Lerp(of.transform.position.z - 1f, -0.5f, u);
                    for (int i = 0; i < Points; i++)
                    {
                        float x = i / (Points - 1f) * 2f - 1f;
                        bows.Set(k * Rows + n, i, Forge.Polar(a + x * wide * 0.92f, r, z - 0.6f * (1f - x * x)), 0.35f, color, live ? here * 0.6f : here);
                    }
                }
            }
            bows.Lay(1.4f);
        }

        protected override void OnDestroy() => bows?.Drop();
    }
}
