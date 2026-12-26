using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 54, SUBJECT NINE (RSG-T134): something that grew over the ship it stole and out of both sides of it. Two halves, each a stock interceptor hull
    /// sheathed in cold clear tissue, with a jointed foreleg, a hind leg and half a cage of ribs, and the cuff it broke still locked on its wrist. Shut
    /// together, the ribs mesh over one violet spark. It parts, the halves run round the ring opposite ways and slam together where you are; the way out is
    /// straight across once they have left it. Thrown back by its own blow, it hangs open with the spark bare while the tissue knits.
    /// </summary>
    public sealed partial class SubjectNine : KitBoss
    {
        static readonly Color Violet = new Color(0.72f, 0.42f, 1f);
        const float Length = 7f, Upper = 3f, Fore = 3.2f;

        sealed class Half
        {
            public float Side;
            public Transform T, Spill;
            public Skeleton.Limb Arm, Leg;
            public readonly Skeleton.Hinge[] Claws = new Skeleton.Hinge[3], Ribs = new Skeleton.Hinge[4];
            public Vector3 At;
            public Quaternion Turn = Quaternion.identity;
            public float Snap;
        }

        readonly Half[] halves = { new Half { Side = -1f }, new Half { Side = 1f } };
        readonly Transform[] strands = new Transform[5];
        Transform seat;
        Material tissue, deep, bone, steel;
        NineRun run;
        float gape, open, shock;
        bool dying;

        protected override float Grade => 0.55f;
        protected override float Uptime => 0.27f;
        public override float Z => 15f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            tissue = Skins.Of(Surface.Ice, new Color(0.24f, 0.33f, 0.42f), 2.6f, 0.26f);
            deep = Skins.Of(Surface.Hide, new Color(0.2f, 0.14f, 0.32f), 1.8f, 0.14f);
            bone = Skins.Of(Surface.Hide, new Color(0.42f, 0.44f, 0.48f), 1.5f, 0.12f);
            steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.32f, 0.35f), 1.4f, 0.08f);
            Body.Radius = 2f;
            foreach (Half h in halves) BuildHalf(h);
            BuildSpark();
            BuildSecond();
        }

        void BuildHalf(Half h)
        {
            float s = h.Side;
            string side = s < 0f ? "left" : "right";
            Transform t = h.T = Joint(transform, "Half " + side, P(s * 1.9f, 0f, 0f), P(0f, 180f, 0f));
            h.At = P(s * 1.9f, 0f, Z);
            // Its own frame: nose +z, inner side +x for the left one (it faces you turned about), -x for the right.
            float i = -s;                                                   // which way its outer side lies, in its own frame
            Transform hold = Joint(t, "Hull", P(i * 0.7f, 0.2f, 0f));
            if (Kitbash.Real && Fleet.Make(hold, "MeteorMantis", 10, Livery.Grey, Length, 0.6f) is Transform stock)
            {
                stock.localPosition = default;
                if (s > 0f) hold.localScale = P(-1f, 1f, 1f);
            }
            else Bit(hold, "Hull", Foundry.Hull("nine hull", Rib(-3.2f, 1.3f, 1.6f, 0.4f), Rib(-0.6f, 2.2f, 3.2f, 0.7f), Rib(1.8f, 1.6f, 2.2f, 0.5f), Rib(3.5f, 0.3f, 0.5f, 0.1f)), steel);
            // Tissue: long clear muscles laid along the hull from nose to stern, thick in the middle, and the dark fibre under them.
            Transform w = Joint(t, "Tissue", default);
            for (int k = 0; k < 5; k++)
            {
                float a = (-70f + 38f * k) * Mathf.Deg2Rad, r = 1.35f + 0.2f * (k % 2);
                Vector3 A(float z, float fat) => P(i * (0.6f + Mathf.Cos(a) * r * fat), 0.2f + Mathf.Sin(a) * r * 1.35f * fat, z);
                Bit(w, "Muscle", new Sculpt().Tube(new[] { A(3f, 0.5f), A(1.7f, 0.95f), A(0.2f, 1.12f), A(-1.4f, 1.02f), A(-3.1f, 0.6f) }, new[] { 0.06f, 0.4f, 0.56f, 0.42f, 0.05f }, 9).Done("nine muscle"), tissue);
                Bit(w, "Fibre", new Sculpt().Tube(new[] { A(2.8f, 0.72f), A(0.6f, 1.3f), A(-1f, 1.32f), A(-2.9f, 0.8f) }, new[] { 0.03f, 0.1f, 0.1f, 0.03f }, 5).Done("nine fibre"), deep);
            }
            // Spines down its back, shortest at both ends.
            for (int k = 0; k < 6; k++) Bit(w, "Spine", Foundry.Rod("nine spine" + k, 5, 0.15f, 0.01f, P(0f, 0f, 0f), P(0f, 0.6f + 0.12f * (3 - Mathf.Abs(k - 2)), -0.35f), P(0f, 1f + 0.22f * (3 - Mathf.Abs(k - 2)), -1f)), bone, P(i * 0.6f, 2f, 2f - 0.85f * k), P(0f, 0f, -i * 14f));
            Kitbash.Join(w);

            // Half the cage: ribs hinged on the hull, that curl round the spark from this side.
            for (int k = 0; k < h.Ribs.Length; k++)
            {
                Transform r = Joint(t, "Rib " + k, P(i * -0.25f, 1.35f, 1.5f - 0.75f * k - (s > 0f ? 0.37f : 0f)));
                Bit(r, "Bone", Foundry.Rod($"nine rib{i}", 7, 0.19f, 0.05f, P(0f, 0f, 0f), P(-i * 0.95f, 0.05f, 0f), P(-i * 1.75f, -0.8f, 0.05f), P(-i * 1.85f, -1.75f, 0.05f), P(-i * 1.3f, -2.5f, 0f)), bone);
                Bit(r, "Root", MeshKit.Ico(0.27f, 1), deep);
                Kitbash.Join(r);
                h.Ribs[k] = Bones.Bend(r, P(0f, 0f, -i), -6f, 74f, 2.8f - 0.2f * k, 0.6f);
            }

            h.Arm = BuildLeg(h, t, "Foreleg", P(i * 1.5f, 0.6f, 1.5f), 1f, true);
            h.Leg = BuildLeg(h, t, "Hind leg", P(i * 1.3f, 0.1f, -2.2f), 0.8f, false);
            h.Arm.Reach = P(i * 3.6f, -2.6f, 3f); h.Leg.Reach = P(i * 3f, -2.6f, -3f);
            h.Spill = Joint(t, "Half spark", P(-i * 0.7f, 0f, 0.3f));
        }

        Skeleton.Limb BuildLeg(Half h, Transform on, string name, Vector3 at, float big, bool clawed)
        {
            float u = Upper * big, f = Fore * big;
            Transform up = Joint(on, name, at), low = Joint(up, "Lower", P(0f, 0f, u)), hand = Joint(low, "Foot", P(0f, 0f, f));
            Bit(up, "Thigh", new Sculpt().Tube(new[] { P(0f, 0f, -0.2f), P(0f, 0.14f, u * 0.3f), P(0f, 0.08f, u * 0.7f), P(0f, 0f, u) }, new[] { 0.3f * big, 0.56f * big, 0.38f * big, 0.24f * big }, 9).Done("nine thigh"), tissue);
            Bit(up, "Bone", Foundry.Rod("nine thigh bone" + big, 6, 0.13f, 0.13f, P(0f, -0.42f * big, 0.1f), P(0f, -0.38f * big, u)), bone);
            Knuckle(up, 0.34f * big, 0.32f * big, bone, P(0f, 0f, u));
            Kitbash.Join(up, low);
            Bit(low, "Shin", new Sculpt().Tube(new[] { P(0f, 0f, 0f), P(0f, 0.1f, f * 0.3f), P(0f, 0f, f) }, new[] { 0.26f * big, 0.36f * big, 0.15f * big }, 8).Done("nine shin"), tissue);
            Bit(low, "Spur", Foundry.Rod("nine spur" + big, 5, 0.17f * big, 0.01f, P(0f, 0.2f, 0.4f), P(0f, 0.7f * big, 0f), P(0f, 1.15f * big, -0.9f * big)), bone);
            Kitbash.Join(low, hand);
            if (clawed)
            {
                // The cuff, a stub of its bracket and the length of cable that came with it.
                Transform cuff = Joint(low, "Cuff", P(0f, 0f, f * 0.72f));
                Bit(cuff, "Ring", MeshKit.Arc(0.36f, 0.56f, 0f, Tunnel.TwoPi * 0.98f, 18, 0.6f), steel);
                for (int k = 0; k < 4; k++) Bit(cuff, "Lug", MeshKit.Box(P(0.24f, 0.2f, 0.7f)), steel, Quaternion.Euler(0f, 0f, k * 90f) * P(0f, 0.58f, 0f), P(0f, 0f, k * 90f));
                Bit(cuff, "Cable", Foundry.Rod("nine cable" + h.Side, 6, 0.09f, 0.07f, P(0f, 0.6f, 0f), P(0.2f, 1.2f, -0.5f), P(-0.1f, 1.7f, -1.3f), P(0.2f, 1.6f, -2.2f)), deep);
                Kitbash.Join(cuff);
            }
            for (int k = 0; k < 3; k++)
            {
                Transform seat = Joint(hand, "Toe seat", default, P(0f, 0f, 120f * k)), c = Joint(seat, "Toe", P(0f, 0.14f, 0f));
                Bit(c, "Claw", Foundry.Rod("nine claw" + big, 6, 0.17f * big, 0.01f, P(0f, 0f, 0f), P(0f, 0.34f * big, 0.6f * big), P(0f, 0.2f * big, 1.3f * big), P(0f, -0.12f * big, 1.7f * big)), bone);
                Skeleton.Hinge hinge = Bones.Bend(c, Vector3.left, -20f, 50f, 3.4f, 0.6f);
                if (clawed) h.Claws[k] = hinge;
            }
            return Bones.Arm(up, low, hand, 3.6f, 0.8f);
        }

        void BuildSpark()
        {
            seat = Joint(transform, "Spark", P(0f, 0f, -0.4f));
            // The housing it carried out of the laboratory: three hoops on a spindle, and the light held inside them.
            Bit(seat, "Spindle", Turned("nine spindle", 8, -1.15f, 0f, -1.1f, 0.12f, 1.1f, 0.12f, 1.15f, 0f), steel, default, P(90f, 0f, 0f));
            for (int k = 0; k < 3; k++) Bit(seat, "Hoop", MeshKit.Arc(0.98f, 1.12f, 0f, Tunnel.TwoPi * 0.99f, 22, 0.12f), k == 1 ? steel : bone, default, P(0f, k * 60f, 0f));
            Kitbash.Join(seat);
            Heart("Spark", 210, Violet, 0.2f);
            Ride(Core, seat);
            for (int k = 0; k < 4; k++) Lamp(Core.T, Turned("nine spark" + k % 2, 7, -0.72f + 0.1f * (k % 2), 0f, -0.2f, 0.3f, 0.1f, 0.34f, 0.6f, 0f), default).localRotation = Quaternion.Euler(47f * k, 80f * k, 30f * k);
            for (int k = 0; k < strands.Length; k++)
            {
                strands[k] = Joint(transform, "Strand", default);
                Bit(strands[k], "Tissue", new Sculpt().Tube(new[] { P(0f, 0f, 0f), P(0f, -0.1f, 0.25f), P(0f, -0.16f, 0.5f), P(0f, -0.1f, 0.75f), P(0f, 0f, 1f) }, new[] { 0.26f, 0.12f, 0.07f, 0.12f, 0.26f }, 7).Done("nine strand"), k % 2 == 0 ? tissue : deep);
            }
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            if (dying || Form == 2) return;
            open -= dt;
            bool wide = open > 0f && State == St.Fight, apart = run != null && !run.Dead;
            CoreOpen = wide && gape > 0.4f && !apart;
            gape = Mathf.MoveTowards(gape, wide ? 1f : 0f, dt * (wide ? 3.5f : 1.1f));
            shock = Mathf.MoveTowards(shock, 0f, dt * 1.5f);
            float breath = Mathf.Sin(FightTime * 1.7f);

            foreach (Half h in halves)
            {
                float s = h.Side, i = -s;
                // At rest, shut together: a slow sway, and each half works against the other a little.
                Vector3 to = P(s * (1.9f + 0.1f * breath + 1.45f * gape) + 0.5f * Mathf.Sin(FightTime * 0.6f), 0.35f * Mathf.Sin(FightTime * 0.9f + s * 0.5f), CurrentZ + 0.3f * s * breath);
                Quaternion turn = Quaternion.LookRotation(P(-s * 0.1f - s * 0.35f * gape, 0f, -1f), P(s * 0.12f, 1f, 0f)) * Quaternion.Euler(-7f * shock * Mathf.Sin(FightTime * 31f), 0f, 0f);
                float hard = 6f, running = 0f;
                if (apart)
                {
                    run.Place(s, out Vector3 on, out Vector3 along, out float held);
                    to = Vector3.Lerp(to, on, held);
                    Vector3 up = -P(on.x, on.y, 0f).normalized;                      // its back to the lane's middle, its legs on the outside
                    turn = Quaternion.Slerp(turn, Quaternion.LookRotation(along, up), held);
                    running = held;
                    hard = held > 0.98f ? 400f : Mathf.Lerp(6f, 60f, held);          // where it can kill, it is exactly where it is judged to be
                }
                float k = 1f - Mathf.Exp(-dt * hard);
                h.At = State == St.Fight ? Vector3.Lerp(h.At, to, k) : to;
                h.Turn = Quaternion.Slerp(h.Turn, turn, 1f - Mathf.Exp(-dt * Mathf.Min(hard, 14f)));
                h.T.SetPositionAndRotation(h.At, h.Turn);

                // On the run the legs pass each other; at rest the claws hold on to nothing, and flex.
                float step = FightTime * 15f + (s > 0f ? 1.2f : 0f), stride = running * 1.1f;
                h.Snap = Mathf.MoveTowards(h.Snap, 0f, dt * 2.2f);
                h.Arm.Elbow = P(i, 0.7f, 0f); h.Leg.Elbow = P(i, 0.6f, -0.2f);
                h.Arm.Reach = P(i * (3.7f - 1.2f * running), -2.5f + 0.7f * running + 0.35f * stride * Mathf.Sin(step), 3.1f - 1.4f * running + stride * Mathf.Cos(step) + 1.4f * h.Snap);
                h.Leg.Reach = P(i * (3f - 0.9f * running), -2.4f + 0.5f * running + 0.3f * stride * Mathf.Sin(step + 2.6f), -3.1f + 0.9f * running + stride * Mathf.Cos(step + 2.6f));
                h.Arm.Wrist = P(34f - 40f * h.Snap, 0f, 0f); h.Leg.Wrist = P(38f, 0f, 0f);
                foreach (Skeleton.Hinge c in h.Claws) c.Aim = 8f + 6f * breath + 34f * Mathf.Max(h.Snap, 0.6f * gape);
                for (int r = 0; r < h.Ribs.Length; r++) h.Ribs[r].Aim = apart ? 14f : wide ? 62f - 6f * r : 2f * breath;
            }

            // The spark goes with whichever half has it: the left one.
            Vector3 mid = (halves[0].At + halves[1].At) * 0.5f + Vector3.back * 0.4f;
            float away = apart ? Mathf.Clamp01((Vector3.Distance(halves[0].At, halves[1].At) - 4f) / 3f) : 0f;
            seat.SetPositionAndRotation(Vector3.Lerp(mid, halves[0].Spill.position, away), Quaternion.Euler(0f, FightTime * 40f, 12f));
            seat.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, away);
            Knit();
        }

        /// <summary>What holds the halves together, drawn thin as they part.</summary>
        void Knit()
        {
            for (int k = 0; k < strands.Length; k++)
            {
                float y = 1.5f - 0.75f * k, z = 0.8f * Mathf.Sin(k * 2.1f);
                Vector3 a = halves[0].T.TransformPoint(P(-0.1f, y, z)), b = halves[1].T.TransformPoint(P(0.1f, y - 0.2f, z)), line = b - a;
                float far = line.magnitude;
                bool holds = far < 7f && far > 0.2f;
                if (strands[k].gameObject.activeSelf != holds) strands[k].gameObject.SetActive(holds);
                if (!holds) continue;
                strands[k].SetPositionAndRotation(a, Quaternion.LookRotation(line, Vector3.up));
                float thin = Mathf.Clamp(2.6f / far, 0.25f, 1f);
                strands[k].localScale = P(thin, thin, far);
            }
        }

        // ---------------------------------------------------------------- what it does

        IEnumerator Ready() { while (PlayerReady && G.Player.RollReady01 < 1f) yield return null; }

        /// <summary>It parts across the ring from you, and the halves run round both ways and meet on you.</summary>
        IEnumerator Slam()
        {
            yield return Ready();
            float at = PlayerReady ? G.Player.Angle : 0f;
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.5f);
            run = NineRun.Meet(G.HazardRoot, at, CurrentZ, Halved ? 1.35f : 1.55f, Halved ? 1.12f : 1.3f, Violet);
            G.AddHazard(run);
            NineRun mine = run;
            bool met = false;
            while (mine != null && !mine.Dead)
            {
                if (!met && mine.Met)
                {
                    met = true;
                    Vector3 where = Tunnel.Ring(at);
                    foreach (Half h in halves) h.Snap = 1f;
                    Effects.I.Burst(where, Violet, 2.4f, 20, false);
                    Effects.I.Debris(where, new Color(0.7f, 0.85f, 0.95f), 10, 1.2f);
                    AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.7f);
                    Juice.I.Shake(0.6f);
                    Bones.Jolt(0.8f);
                    shock = 1f;
                }
                yield return null;
            }
            run = null;
            open = Halved ? 2.7f : 3f;
            // Stunned, it can still spit.
            yield return Wait(1.1f);
            yield return AimedBurst(() => seat.position, Halved ? 3 : 2, 0.2f, 15.5f);
            while (open > 0f) yield return null;
            yield return Wait(0.5f);
        }

        /// <summary>One each side of you, and round and round after you, all the way round and then back.</summary>
        IEnumerator Hunt()
        {
            float at = PlayerReady ? G.Player.Angle : 0f, way = Random.value < 0.5f ? -1f : 1f;
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.6f);
            run = NineRun.Circle(G.HazardRoot, at + Mathf.PI * 0.5f, CurrentZ, 1.5f, Halved ? 4.6f : 3.6f, way * (Halved ? 1.75f : 1.5f), Violet);
            G.AddHazard(run);
            NineRun mine = run;
            while (mine != null && !mine.Dead) yield return null;
            run = null;
            yield return Wait(0.7f);
        }

        /// <summary>Shut again, it rakes the ring: each foreleg throws a spread of splinters, first one side and then the other.</summary>
        IEnumerator Rake()
        {
            for (int n = 0; n < (Halved ? 4 : 3); n++)
            {
                Half h = halves[n % 2];
                float at = PlayerReady ? G.Player.Angle : 0f;
                Warn();
                h.Snap = 1f;
                yield return Wait(0.42f);
                for (int k = 0; k < 5; k++) G.Shots.FireEnemy(h.Arm.Grip.position, at + h.Side * (0.1f + 0.3f * k), 15f + 0.8f * k, 1f);
                h.Snap = 0.9f;
                AudioHub.I.Play(Sfx.Hit, 0.6f, 0.6f);
                yield return Wait(0.5f);
            }
            yield return Wait(0.5f);
        }

        protected override IEnumerator Round()
        {
            yield return Rake();
            yield return Slam();
            yield return Hunt();
            yield return Slam();
        }

        protected override void OnHalved()
        {
            // The hind legs come off; what is left goes faster without them.
            foreach (Half h in halves)
            {
                Effects.I.Burst(h.Leg.T.position, Violet, 1.3f, 12, false);
                Bones.Shed(h.Leg.T, P(h.Side * 5f, -2f, 4f));
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.9f);
            Bones.Jolt(1f);
        }

        // ---------------------------------------------------------------- how it ends

        sealed class Bit9 { public Transform T; public MeshRenderer Light; public Vector3 At, Way; public float Size, Turn; }

        /// <summary>It parts, and each part parts again, and again, every one with a smaller share of the light, until none is big enough to hold any.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            if (Form == 2) LetGo();
            if (run != null && !run.Dead) run.Stop();
            Vector3 mid = (halves[0].At + halves[1].At) * 0.5f;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.6f);
            Juice.I.Shake(0.6f);
            foreach (Transform s in strands) s.gameObject.SetActive(false);
            // The hulls it wore fall away first.
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                foreach (Half h in halves)
                {
                    h.At += P(h.Side * 4.5f * (1f - t * 0.6f), 0f, 1.5f) * Time.deltaTime;
                    h.T.SetPositionAndRotation(h.At, h.Turn = Quaternion.Euler(0f, 0f, -h.Side * 40f * Time.deltaTime) * h.Turn);
                    foreach (Skeleton.Hinge r in h.Ribs) r.Aim = 74f;
                }
                yield return null;
            }
            var all = new List<Bit9>();
            foreach (Half h in halves)
            {
                Effects.I.Burst(h.At, Violet, 2f, 16, false);
                for (int k = 0; k < 2; k++) all.Add(Piece9(h.At + P(0f, k == 0 ? 1f : -1f, 0f), P(h.Side * 3f, k == 0 ? 2.6f : -2.6f, 0f), 1.15f));
                Breakup.I.Wreck(h.T, h.At, P(h.Side * 3f, -1f, 6f), 0.8f, 1.8f, 0.4f, 40);
                h.T.gameObject.SetActive(false);
            }
            seat.gameObject.SetActive(false);
            for (int gen = 0; gen < 4; gen++)
            {
                float span = 0.62f - 0.07f * gen;
                AudioHub.I.Play(Sfx.Boom, 0.6f - 0.1f * gen, 0.9f + 0.3f * gen);
                for (float t = 0f; t < span; t += Time.deltaTime)
                {
                    // Drawn out before it parts, round again after.
                    float pull = Tunnel.EaseInOut((t / span - 0.45f) / 0.55f);
                    foreach (Bit9 b in all)
                    {
                        b.At += b.Way * Time.deltaTime;
                        b.Way *= Mathf.Exp(-Time.deltaTime * 1.6f);
                        b.T.position = b.At;
                        b.T.rotation = Quaternion.LookRotation(b.Way.sqrMagnitude > 0.01f ? b.Way : Vector3.up) * Quaternion.Euler(0f, 0f, b.Turn += 90f * Time.deltaTime);
                        b.T.localScale = P(1f - 0.45f * pull, 1f - 0.45f * pull, 1f + 1.1f * pull) * b.Size;
                        Signals.Tint(b.Light, Violet * ((1.3f - 0.32f * gen) * (0.7f + 0.3f * Mathf.PerlinNoise(b.Turn * 0.05f, t * 9f)) * (1f - (gen == 3 ? t / span : 0f))));
                    }
                    yield return null;
                }
                if (gen == 3) break;
                var next = new List<Bit9>();
                foreach (Bit9 b in all)
                {
                    Vector3 off = Vector3.Cross(b.Way.sqrMagnitude > 0.01f ? b.Way.normalized : Vector3.up, Vector3.forward).normalized;
                    for (int k = -1; k <= 1; k += 2) next.Add(Piece9(b.At + off * k * b.Size * 0.4f, b.Way * 0.6f + (off * k + Random.insideUnitSphere * 0.4f) * (3.2f - 0.4f * gen), b.Size * 0.68f));
                    Destroy(b.T.gameObject);
                }
                all = next;
            }
            // Too small. The last of them are only ice.
            foreach (Bit9 b in all) { Effects.I.Debris(b.At, new Color(0.5f, 0.62f, 0.72f), 1, 0.7f); Destroy(b.T.gameObject); }
            AudioHub.I.Play(Sfx.Ping, 0.5f, 0.4f);
            yield return Wait(0.5f);
        }

        Bit9 Piece9(Vector3 at, Vector3 way, float size)
        {
            var b = new Bit9 { At = at, Way = way, Size = size, T = Smith.Node(transform, "Piece") };
            Bit(b.T, "Tissue", MeshKit.Ico(0.9f, 1), tissue);
            Bit(b.T, "Bone", Turned("nine shard", 5, -1.1f, 0f, -0.2f, 0.42f, 1.2f, 0f), bone, P(0.3f, 0.5f, 0f), P(20f, 30f, 0f));
            b.Light = Signals.Light(b.T, "Light", Look.HaloCard, P(0f, 0f, 0f), 3.4f);
            b.T.position = at;
            b.T.localScale = Vector3.one * size;
            return b;
        }
    }

    /// <summary>
    /// Where the two halves run. The boss is drawn from this, so what is seen is what is judged. Meet: both start across from a place and run to it opposite
    /// ways. Circle: they start either side and go round together, half the ring apart, and turn back once.
    /// </summary>
    public sealed class NineRun : Standing
    {
        const float Reach = 0.54f, Leap = 0.3f, Start = 0.62f, End = 0.42f, Back = 0.45f;
        const int Darts = 7;
        bool meet;
        float at, deep, rate;
        Color color;
        MeshRenderer spot, spotB;
        readonly MeshRenderer[] darts = new MeshRenderer[Darts * 2];

        /// <summary>They have hit each other.</summary>
        public bool Met => meet && Age >= LiveTo - 0.24f;

        public static NineRun Meet(Transform on, float at, float deep, float warn, float takes, Color c) => Make(on, true, at, deep, warn, takes + 0.24f, 0f, c);
        public static NineRun Circle(Transform on, float at, float deep, float warn, float takes, float rate, Color c) => Make(on, false, at, deep, warn, takes, rate, c);

        static NineRun Make(Transform on, bool meet, float at, float deep, float warn, float hold, float rate, Color c)
        {
            var h = New<NineRun>(on, "Nine's Run", warn, hold, true);
            h.meet = meet; h.at = Tunnel.Wrap(at); h.deep = deep; h.rate = rate; h.color = c;
            // Where they will come down, and marks that run ahead of them the way they will go.
            float half = meet ? Start + Reach + 0.17f : Reach + 0.17f;
            h.spot = Mark(h.transform, meet ? at + Mathf.PI : at, half);
            if (!meet) h.spotB = Mark(h.transform, at + Mathf.PI, half);
            for (int i = 0; i < h.darts.Length; i++) h.darts[i] = MeshKit.Child(h.transform, "Dart", Dart, Signals.Marking, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            h.Draw(0f);
            return h;
        }

        /// <summary>A chevron on the ring, pointing the way angles grow.</summary>
        static Mesh Dart => MeshKit.Keep("nine dart", () =>
        {
            var k = new MeshKit();
            Vector3 a = new Vector3(-0.5f, 0.55f, 0f), b = new Vector3(0f, 0.55f, 0f), c = new Vector3(0.6f, 0f, 0f), d = new Vector3(0.1f, 0f, 0f);
            k.Quad(a, b, c, d, Vector3.back);
            k.Quad(new Vector3(-0.5f, -0.55f, 0f), d, c, new Vector3(0f, -0.55f, 0f), Vector3.back);
            return k.Build("dart");
        });

        public void Stop() => Age = Mathf.Max(Age, LiveTo + Leave);

        /// <summary>It can touch before it is level: from when it is nearly down.</summary>
        protected override float LiveFrom => WarnTime - 0.1f;

        /// <summary>The angle a half is at, this long into its life.</summary>
        float Angle(float side, float age)
        {
            float t = age - WarnTime;
            if (meet)
            {
                float u = Mathf.Clamp01(t / (Hold - 0.24f));
                // Away hard, and hardest at the end.
                u = u * u * (1.7f - 0.7f * u);
                return at + Mathf.PI - side * Mathf.Lerp(Start, Mathf.PI - End, u);
            }
            // Round, a check, and back again.
            float turn = Hold * 0.56f, ease = 0.28f, run = Mathf.Max(0f, t);
            float gone = run < turn ? Mathf.Max(0f, run - ease * 0.5f * Mathf.Clamp01(run / ease)) : turn - ease * 0.5f - Mathf.Max(0f, Mathf.Min(run, Hold) - turn - ease * 0.8f);
            return at + (side > 0f ? 0f : Mathf.PI) + rate * gone;
        }

        /// <summary>Where that half is, which way it is headed, and how much it has to be there.</summary>
        public void Place(float side, out Vector3 on, out Vector3 along, out float held)
        {
            float a = Angle(side, Age), ahead = Tunnel.Delta(a, Angle(side, Age + 0.05f));
            float way = meet ? -side : Age - WarnTime > Hold * 0.56f ? -Mathf.Sign(rate) : Mathf.Sign(rate);
            if (Mathf.Abs(ahead) > 0.002f && Age > WarnTime) way = Mathf.Sign(ahead);
            along = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f) * way;
            float down = Tunnel.EaseInOut((Age - (WarnTime - Leap)) / Leap);                 // the leap from the deep to the ring
            float back = Tunnel.EaseInOut((Age - LiveTo) / Back);                             // and thrown off it again
            float z = Mathf.Lerp(deep - 1.5f, 0f, down * (1f - back));
            on = Tunnel.Point(a, z);
            along = Vector3.Slerp(along, Vector3.back, 0.35f * (1f - down) * (1f - back)).normalized;
            held = Tunnel.EaseInOut(Age / Mathf.Max(0.1f, WarnTime - Leap)) * (1f - back);
        }

        protected override bool Covers(Vector2 p, float hull, float age)
        {
            float r = p.magnitude;
            if (r < 0.66f || r > 1.5f) return false;
            float a = Mathf.Atan2(p.y, p.x), near = Reach + hull / r;
            age = Mathf.Clamp(age, WarnTime, LiveTo);
            return Mathf.Abs(Tunnel.Delta(Angle(-1f, age), a)) < near || Mathf.Abs(Tunnel.Delta(Angle(1f, age), a)) < near;
        }

        public override float LaneAt(float angle)
        {
            if (meet || Age < WarnTime - 1f || Age > LiveTo) return float.NaN;
            float a = Angle(1f, Age + 0.12f) + Mathf.PI * 0.5f;
            return Mathf.Abs(Tunnel.Delta(angle, a)) < Mathf.PI * 0.5f ? Tunnel.Wrap(a) : Tunnel.Wrap(a + Mathf.PI);
        }

        protected override void Draw(float dt)
        {
            bool warning = Age < WarnTime;
            foreach (MeshRenderer m in new[] { spot, spotB })
            {
                if (m == null) continue;
                m.enabled = warning && Blink;
                Signals.Tint(m, color * 1.2f);
            }
            for (int i = 0; i < darts.Length; i++)
            {
                float side = i < Darts ? -1f : 1f, k = (i % Darts + 1f) / (Darts + 1f);
                // They run along the path in the warning, a lit one passing down the row, and go out as it is run over.
                float when = WarnTime + k * (meet ? Hold - 0.24f : Hold * 0.4f), a = Angle(side, when), way = meet ? -side : Mathf.Sign(rate);
                float lit = Mathf.Repeat(Age * 1.6f - k, 1f), show = Age < when ? Mathf.Clamp01(Age * 3f) * (0.35f + 1.1f * Mathf.Max(0f, 1f - 3f * lit)) : 0f;
                darts[i].enabled = show > 0.01f;
                darts[i].transform.localPosition = Tunnel.Ring(a) + Vector3.forward * 0.5f;
                darts[i].transform.localRotation = Quaternion.Euler(0f, 0f, (a + way * Mathf.PI * 0.5f) * Mathf.Rad2Deg);
                Signals.Tint(darts[i], color * show);
            }
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }
}
