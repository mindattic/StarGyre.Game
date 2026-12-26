using System.Collections;
using UnityEngine;
using static StarGyre.Shipwright;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Subject Nine's second form (RSG-T313). The threads between the halves shorten until they are one body, and it stands up: two hulls on end for a
    /// trunk, the forelegs folded over the cage in front, and out of the shoulders the arms it never showed the laboratory, each as long as the way to
    /// the ring. What it was held with it wears: collar, straps and greaves. It casts its open cuffs down the tunnel, to be flown through at the
    /// break; then takes hold of the ring with both hands and turns it, and you with it, toward one of them. While it holds on it cannot cover its spark.
    /// The knots of tissue at its shoulders are bare after each throw: with one gone, that side of the cage no longer shuts.
    /// </summary>
    public sealed partial class SubjectNine
    {
        const float Lift = 6.9f, Cast = 7.3f, Lean9 = 5f;
        Transform torso;
        readonly Skeleton.Limb[] arms = new Skeleton.Limb[2];
        readonly Transform[] uppers = new Transform[2], armour = new Transform[7];
        readonly Skeleton.Hinge[,] fingers = new Skeleton.Hinge[2, 4];
        readonly Part[] knots = new Part[2];
        readonly LimbBlow[] grips = new LimbBlow[2];
        readonly float[] thrown = new float[2], long9 = new float[2], bared = new float[2];
        float joined, stood, heave, heaveTo, clad;
        bool changed, holding;

        public override bool HasSecond => true;
        protected override int SecondCore => 76;
        protected override float SecondUptime => 0.24f;

        void BuildSecond()
        {
            torso = Joint(transform, "Torso", default);
            for (int n = 0; n < 2; n++)
            {
                float s = halves[n].Side;
                Transform up = uppers[n] = Joint(torso, "Long arm", Shoulder(s)), low = Joint(up, "Long forearm", P(0f, 0f, Lift)), hand = Joint(low, "Hand", P(0f, 0f, Cast));
                // Clear muscle in three bellies over one long bone, dark fibre between them.
                Bit(up, "Bone", Foundry.Rod("nine long bone", 7, 0.24f, 0.2f, P(0f, -0.1f, -0.2f), P(0f, -0.2f, Lift * 0.5f), P(0f, 0f, Lift)), bone);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 A(float z, float r) => Forge.Polar(k * 2.094f + 0.5f + z * 0.12f, r, z);
                    Bit(up, "Muscle", new Sculpt().Tube(new[] { A(0f, 0.1f), A(1.4f, 0.38f), A(3.2f, 0.42f), A(5f, 0.26f), A(6.6f, 0.14f) }, new[] { 0.2f, 0.42f, 0.4f, 0.22f, 0.06f }, 8).Done("nine long muscle"), tissue);
                    Bit(up, "Fibre", new Sculpt().Tube(new[] { A(0.4f, 0.5f), A(2.6f, 0.75f), A(5f, 0.45f), A(6.7f, 0.2f) }, new[] { 0.05f, 0.09f, 0.08f, 0.04f }, 5).Done("nine long fibre"), deep);
                }
                Knuckle(up, 0.5f, 0.46f, bone, P(0f, 0f, Lift));
                for (int k = 0; k < 4; k++) Bit(up, "Spine", Foundry.Rod("nine arm spine", 5, 0.14f, 0.01f, P(0f, 0f, 0f), P(0f, 0.45f, -0.2f), P(0f, 0.85f, -0.7f)), bone, P(0f, 0.5f - 0.05f * k, 1.6f + 1.3f * k));
                Kitbash.Join(up, low);
                for (int k = -1; k <= 1; k += 2) Bit(low, "Bone", Foundry.Rod("nine forearm bone" + k, 6, 0.15f, 0.12f, P(k * 0.1f, 0f, 0f), P(k * 0.3f, 0f, Cast * 0.45f), P(k * 0.1f, 0f, Cast)), bone);
                Bit(low, "Muscle", new Sculpt().Tube(new[] { P(0f, 0.1f, 0.1f), P(0f, 0.3f, 1.6f), P(0f, 0.18f, 3.6f), P(0f, 0f, 6.4f) }, new[] { 0.3f, 0.5f, 0.34f, 0.08f }, 9).Done("nine forearm"), tissue);
                Bit(low, "Muscle", new Sculpt().Tube(new[] { P(0f, -0.1f, 0.3f), P(0f, -0.3f, 1.9f), P(0f, -0.15f, 4.4f) }, new[] { 0.16f, 0.34f, 0.06f }, 8).Done("nine forearm under"), tissue);
                // A greave of the frame it was kept in, bolted on by nobody.
                Of("SpaceExcalibur_Armor_01", steel).Fill(1.1f, 0.4f, 3.4f).Put(low, P(0f, 0.55f, 3f), P(3f, 180f, 0f));
                for (int k = 0; k < 2; k++)
                {
                    Bit(low, "Band", MeshKit.Arc(0.5f, 0.68f, 0.5f, Tunnel.TwoPi * 0.86f, 16, 0.4f), steel, P(0f, 0f, 1.7f + 2.8f * k));
                    for (int q = 0; q < 3; q++) Bit(low, "Lug", MeshKit.Box(P(0.2f, 0.18f, 0.5f)), steel, Forge.Polar(1.2f + q * 1.9f, 0.7f, 1.7f + 2.8f * k), P(0f, 0f, (1.2f + q * 1.9f) * Mathf.Rad2Deg - 90f));
                }
                Bit(low, "Cable", Foundry.Rod("nine long cable" + s, 6, 0.1f, 0.05f, P(0f, -0.6f, 4.5f), P(0.3f * s, -1.3f, 4.2f), P(0.1f, -2f, 3.4f), P(0.5f * s, -2.8f, 3f)), deep);
                Kitbash.Join(low, hand);
                for (int k = 0; k < 4; k++)
                {
                    Transform root = Joint(hand, "Finger seat", default, P(0f, 0f, 90f * k + 45f)), f = Joint(root, "Finger", P(0f, 0.2f, 0f));
                    Bit(f, "Claw", Foundry.Rod("nine long claw", 7, 0.24f, 0.01f, P(0f, 0f, -0.1f), P(0f, 0.5f, 0.9f), P(0f, 0.42f, 1.9f), P(0f, -0.1f, 2.7f)), bone);
                    Bit(f, "Pad", new Sculpt().Tube(new[] { P(0f, 0.05f, 0f), P(0f, 0.36f, 0.8f), P(0f, 0.34f, 1.5f) }, new[] { 0.2f, 0.24f, 0.05f }, 7).Done("nine finger pad"), tissue);
                    Kitbash.Join(f);
                    fingers[n, k] = Bones.Bend(f, Vector3.left, -30f, 60f, 3f, 0.6f);
                }
                arms[n] = Bones.Arm(up, low, hand, 2.6f, 0.8f);
                arms[n].Reach = P(s * 5f, 3f, 1f);

                Part p = knots[n] = WeakPoint(n == 0 ? "Left knot" : "Right knot", s < 0f ? 2.5f : 0.6f, 0.45f, 12, Violet, 0.5f, -1f, 1.2f);
                p.Form = 2;
                p.Targetable = false;
                for (int k = 0; k < 4; k++) Lamp(p.T, new Sculpt().Tube(new[] { Forge.Polar(k * 1.57f, 0.3f, 0.7f), Forge.Polar(k * 1.57f + 0.8f, 0.62f, 0f), Forge.Polar(k * 1.57f + 1.6f, 0.2f, -0.6f) }, new[] { 0.08f, 0.28f, 0.1f }, 7).Done("nine knot"), default);
                Bit(p.T, "Fibre", new Sculpt().Tube(new[] { P(-0.8f, 0.1f, 0.3f), P(0f, 0.5f, -0.4f), P(0.8f, -0.1f, 0.3f) }, new[] { 0.1f, 0.14f, 0.1f }, 6).Done("nine knot fibre"), deep);
                Ride(p, Joint(torso, "Knot", Shoulder(s) + P(0f, 0.1f, -0.75f)));
                int m = n;
                Guard(new When(_ => bared[m] > 0f), p);
            }
            BuildArmour();
        }

        static Vector3 Shoulder(float s) => P(s * 2.5f, 2.3f, 0.2f);

        /// <summary>Collar, two shoulder guards, three straps and a yoke down the back: the frame it was held in, which folded away into the hulls with it.</summary>
        void BuildArmour()
        {
            Transform c = armour[0] = Joint(torso, "Collar", P(0f, 3.3f, 0.2f), P(82f, 0f, 0f));
            Bit(c, "Ring", MeshKit.Arc(2.35f, 2.75f, -1.2f, 4.9f, 30, 0.7f), steel);
            for (int k = 0; k < 7; k++) { float a = -1f + k * 0.75f; Bit(c, "Lug", MeshKit.Box(P(0.5f, 0.36f, 0.95f)), steel, Forge.Polar(a, 2.8f), P(0f, 0f, a * Mathf.Rad2Deg - 90f)); }
            for (int n = 0; n < 2; n++)
            {
                float s = n * 2 - 1;
                Transform g = armour[1 + n] = Joint(torso, "Guard", Shoulder(s) + P(s * 0.4f, 0.75f, 0.1f), P(0f, 0f, s * -28f));
                Of("CraizanStar_Armor2", steel).Fill(2f, 0.8f, 2.8f).Mirror(s < 0f).Put(g, default, P(-10f, 180f, 0f));
                Bit(g, "Rail", Foundry.Rod("nine guard rail", 6, 0.1f, 0.1f, P(-0.9f, 0.2f, -1.2f), P(-1f, 0.35f, 0f), P(-0.9f, 0.2f, 1.2f)), bone);
            }
            for (int k = 0; k < 3; k++)
            {
                Transform b = armour[3 + k] = Joint(torso, "Strap", P(0f, 1.1f - 1.55f * k, 0.3f), P(90f, 0f, 0f));
                float r = 2.7f - 0.35f * k;
                // Open in front, where the cage is.
                Bit(b, "Band", MeshKit.Arc(r, r + 0.22f, -0.75f, Mathf.PI + 1.5f, 28, 0.42f), steel);
                for (int s = -1; s <= 1; s += 2) Bit(b, "Buckle", MeshKit.Box(P(0.55f, 0.4f, 0.75f)), steel, Forge.Polar(Mathf.PI * 0.5f + s * (Mathf.PI * 0.5f + 0.72f), r + 0.12f), P(0f, 0f, s * 40f));
            }
            Transform y = armour[6] = Joint(torso, "Yoke", P(0f, 0.6f, 2.1f));
            Of("Cylinderical_Joint", steel).Fill(1f, 6.2f, 0.9f).Put(y, default);
            foreach (Transform t in armour) Kitbash.Join(t);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void PoseSecond(float dt)
        {
            if (Form == 1 || !changed)
            {
                Show(torso, false);
                foreach (Part p in knots) Show(p.T, false);
                if (Form == 1) return;
            }
            if (dying) return;
            float breath = Mathf.Sin(FightTime * 1.3f), up = Tunnel.EaseInOut(stood);
            heave = Mathf.MoveTowards(heave, heaveTo, dt * 1.6f);
            shock = Mathf.MoveTowards(shock, 0f, dt * 1.5f);
            for (int n = 0; n < 2; n++) { thrown[n] = Mathf.MoveTowards(thrown[n], 0f, dt * 1.1f); if (!Turning) bared[n] -= dt; }
            CoreOpen = !Turning && holding;
            // It strains with both arms, bent forward over the hold.
            Vector3 body = P(0.4f * Mathf.Sin(FightTime * 0.6f) + 0.25f * heave * Mathf.Sin(FightTime * 5f), 0.3f * breath * up - 0.4f * up, CurrentZ - 0.8f * heave);
            Quaternion lean = Quaternion.Euler(-9f * heave - 5f * shock * Mathf.Sin(FightTime * 31f) + 2f * breath, 5f * Mathf.Sin(FightTime * 0.5f), 7f * (thrown[0] - thrown[1]) + 3f * heave * Mathf.Sin(FightTime * 2.3f));
            torso.SetPositionAndRotation(body, lean);

            foreach (Half h in halves)
            {
                int n = h.Side < 0f ? 0 : 1;
                float s = h.Side, i = -s;
                Vector3 flat = P(s * Mathf.Lerp(3.2f, 1.55f, joined) + 0.4f * Mathf.Sin(FightTime * 0.6f), 0.3f * breath * s, CurrentZ + 0.5f * (1f - joined) * s * Mathf.Sin(FightTime * 9f));
                Quaternion lie = Quaternion.LookRotation(P(-s * 0.45f * (1f - joined), 0f, -1f), P(s * 0.12f, 1f, 0f));
                Vector3 on = torso.TransformPoint(P(s * (1.42f + 0.06f * breath), 0f, 0f));
                Quaternion stand = lean * Quaternion.LookRotation(P(s * 0.1f, 1f, 0f), Vector3.forward);
                h.At = Vector3.Lerp(h.At, Vector3.Lerp(flat, on, up), 1f - Mathf.Exp(-dt * 12f));
                h.Turn = Quaternion.Slerp(h.Turn, Quaternion.Slerp(lie, stand, up), 1f - Mathf.Exp(-dt * 12f));
                h.T.SetPositionAndRotation(h.At, h.Turn);
                bool wide = !knots[n].Alive && !Turning;
                float bare = Mathf.Max(wide ? 0.55f : 0f, holding ? 1f : 0f);
                // The forelegs are its hands now for one thing only: they are held over the cage.
                h.Arm.Elbow = P(i, -0.2f, 0.3f);
                h.Arm.Reach = Vector3.Lerp(P(i * 3.6f, -2.6f, 3f), Vector3.Lerp(P(-i * 0.7f, -2.9f, 0.7f + 0.8f * n), P(i * 3.4f, -3.2f, 2.2f), bare) + P(0f, 0.12f * breath, 0f), up);
                h.Arm.Wrist = P(34f - 60f * up * (1f - bare), 0f, 0f);
                h.Leg.Elbow = P(i, 0.6f, -0.2f);
                h.Leg.Reach = Vector3.Lerp(P(i * 3f, -2.6f, -3f), P(i * (1.6f + 0.3f * breath), -1.2f + 0.5f * Mathf.Sin(FightTime * 0.9f + n), -5.6f), up);
                h.Leg.Wrist = P(20f, 0f, 0f);
                foreach (Skeleton.Hinge c in h.Claws) c.Aim = 10f + 6f * breath + 26f * bare;
                for (int r = 0; r < h.Ribs.Length; r++) h.Ribs[r].Aim = 66f * bare + 2.5f * breath + (Turning ? 50f * (1f - joined) : 0f);

                Skeleton.Limb a = arms[n];
                if (!changed || a.Limp) continue;
                float k = Mathf.Max(0.02f, Tunnel.EaseInOut(long9[n]));
                uppers[n].localScale = Vector3.one * k;
                PoseArm(n, s, breath);
            }
            float far = Tunnel.EaseInOut(clad);
            seat.SetPositionAndRotation(Vector3.Lerp((halves[0].At + halves[1].At) * 0.5f + Vector3.back * 0.4f, torso.TransformPoint(P(0f, 0.35f, -0.55f)), up), Quaternion.Euler(0f, FightTime * (40f + 90f * heave), 12f));
            seat.localScale = Vector3.one * (1f + 0.15f * far);
            Knit();
        }

        void PoseArm(int n, float s, float breath)
        {
            Skeleton.Limb a = arms[n];
            LimbBlow g = grips[n];
            float t = FightTime * 0.8f + n * 1.3f, open = 14f + 8f * breath;
            Vector3 to = torso.TransformPoint(P(s * (7.2f + 0.5f * Mathf.Sin(t)), 1.2f + 0.9f * Mathf.Sin(t * 0.9f + 1f), -4.2f + 0.5f * Mathf.Cos(t)));
            if (g != null && !g.Dead)
            {
                float at = g.Angle();
                Vector3 raised = Forge.Polar(at, 11f, 4f), on = Forge.Polar(at, 8.9f, 0.9f);
                to = Vector3.Lerp(to, Vector3.Lerp(raised, on, g.Down), g.Raised);
                open = Mathf.Lerp(48f, 6f, g.Down);
                a.Hz = 6f;
            }
            else
            {
                // A throw: drawn back over the shoulder, and through.
                float u = thrown[n];
                if (u > 0f)
                {
                    float back = Tunnel.EaseInOut((1f - u) / 0.32f), go = Tunnel.EaseInOut((0.68f - u) / 0.1f), home = Tunnel.EaseInOut((0.36f - u) / 0.36f);
                    Vector3 cocked = torso.TransformPoint(P(s * 5f, 6.5f, 3f)), loosed = torso.TransformPoint(P(s * 3.4f, -0.6f, -10f));
                    to = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(to, cocked, back), loosed, go), to, home);
                    open = Mathf.Lerp(-8f, 52f, go) * (1f - home) + open * home;
                }
                a.Hz = u > 0f ? 5f : 1.9f;
            }
            a.Reach = torso.InverseTransformPoint(to);
            a.Elbow = P(s, 0.55f, 0.35f);
            a.Wrist = P(12f, 0f, 0f);
            for (int k = 0; k < 4; k++) fingers[n, k].Aim = open + 4f * Mathf.Sin(FightTime * 2.3f + k);
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen), Core);
            if (run != null && !run.Dead) run.Stop();
            run = null; open = 0f;
            shock = 1f;
            joined = 0f;
            // It is thrown open as wide as its threads go; they pull; they slip; they pull again.
            Effects.I.Burst(seat.position, Violet, 2f, 16, false);
            yield return Wait(0.35f);
            yield return Over(0.4f, e => joined = 0.45f * e);
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.6f);
            yield return Over(0.3f, e => joined = 0.45f - 0.3f * e);
            yield return Over(0.38f, e => joined = 0.15f + 0.85f * e * e);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.7f);
            Juice.I.Shake(0.5f);
            Bones.Jolt(1f);
            shock = 1f;
            Vfx.I.Warp(seat.position, Violet, 2.4f);
            Effects.I.Debris(seat.position, new Color(0.7f, 0.85f, 0.95f), 12, 1.6f);
            yield return Wait(0.15f);

            var go = new Rehang();
            changed = true;
            torso.gameObject.SetActive(true);
            foreach (Transform t in armour) t.gameObject.SetActive(false);
            foreach (Transform t in uppers) t.gameObject.SetActive(false);
            // On end; and out of the shoulders, one and then the other.
            for (int n = 0; n < 2; n++)
            {
                int m = n;
                go.At(0.65f + 0.35f * n, () =>
                {
                    uppers[m].gameObject.SetActive(true);
                    knots[m].T.gameObject.SetActive(true);
                    Effects.I.Burst(uppers[m].position, Violet, 1.8f, 14, false);
                    Effects.I.Debris(uppers[m].position, new Color(0.7f, 0.85f, 0.95f), 6, 1.2f);
                    arms[m].Kick(P(halves[m].Side * 9f, 8f, 0f));
                    AudioHub.I.Play(Sfx.Boom, 0.7f, 0.6f + 0.1f * m);
                    Juice.I.Shake(0.3f);
                    thrown[m] = 0.62f;
                });
            }
            Vector3[] from = { P(0f, 1.5f, 0.6f), P(-1.6f, 1f, 0.4f), P(1.6f, 1f, 0.4f), P(0f, 0.4f, 0.6f), P(0f, 0f, 0.6f), P(0f, -0.6f, 0.6f), P(0f, 0.2f, 0.9f) };
            for (int k = 0; k < armour.Length; k++)
            {
                Transform t = armour[k];
                Vector3 to = t.localPosition;
                float when = 1.35f + 0.13f * k;
                t.localPosition = from[k];
                go.Grow(t, when, 0.5f);
                go.Take(t, torso, to, t.localRotation, when + 0.02f, 0.5f, default, 1f, () => Rehang.Clang(t.position, Violet, 0.35f));
            }
            go.At(2.75f, () =>
            {
                // It has never stood before. Arms wide.
                AudioHub.I.Play(Sfx.WallPass, 1f, 0.4f);
                AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.45f);
                Juice.I.Shake(0.6f); Juice.I.Aberrate(0.5f); Juice.I.Flash(Violet, 0.18f);
                Vfx.I.Warp(torso.position, Violet, 3.4f);
                foreach (Skeleton.Limb a in arms) a.Kick(P(0f, 7f, -4f));
            });
            yield return go.Run(t =>
            {
                stood = Mathf.Clamp01(t / 1.15f);
                clad = Mathf.Clamp01((t - 1.3f) / 1.2f);
                for (int n = 0; n < 2; n++) long9[n] = Mathf.Clamp01((t - 0.65f - 0.35f * n) / 0.95f);
            });
            stood = clad = long9[0] = long9[1] = 1f;
            foreach (Part p in knots) p.Targetable = true;
            yield return Wait(0.4f);
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            yield return Fetters(Halved ? 4 : 3);
            yield return Wait(0.3f);
            yield return Hold(Halved ? 4.6f : 4.2f);
            yield return Wait(0.5f);
        }

        /// <summary>Open cuffs, as wide as the ring, one from each hand in turn. The break in each is the way through.</summary>
        IEnumerator Fetters(int count)
        {
            float at = PlayerReady ? G.Player.Angle : 0f;
            for (int i = 0; i < count; i++)
            {
                int n = i % 2;
                thrown[n] = 1f;
                Warn();
                yield return Wait(0.34f);
                at = Tunnel.Wrap((PlayerReady ? G.Player.Angle : at) + (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.8f, 1.6f));
                G.AddHazard(Fetter.Create(G.HazardRoot, uppers[n], arms[n].Grip, at, Halved ? 0.44f : 0.5f, Halved ? 1.45f : 1.6f, steel, Violet));
                AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.7f);
                bared[n] = 1.9f;          // stretched out after it, the knot of that shoulder is bare
                yield return Wait(Halved ? 0.85f : 1.15f);
            }
            yield return Wait(1.1f);
        }

        /// <summary>Both hands come down on the ring across from each other, and it wrings it: fly against the turn, or be carried into a hand.</summary>
        IEnumerator Hold(float seconds)
        {
            Warn();
            StartCoroutine(Glide(1.2f, BodyAngle, 0f, 10.5f));
            float at = PlayerReady ? G.Player.Angle : Mathf.PI * 0.5f;
            // As near level with its shoulders as can be, and never on you.
            float level = Mathf.Clamp(Tunnel.Delta(Mathf.PI * 0.5f, Mathf.Sin(at) >= 0f ? at : at + Mathf.PI), -0.55f, 0.55f);
            for (int n = 0; n < 2; n++) grips[n] = Blow((halves[n].Side > 0f ? 0f : Mathf.PI) + level, 0f, 1.05f, 1.35f, seconds, 5.6f, 12f, 0f);
            yield return Wait(1.35f);
            holding = true; heaveTo = 1f;
            foreach (LimbBlow g in grips) Effects.I.Debris(Tunnel.Ring(g.Angle()), new Color(0.6f, 0.6f, 0.65f), 8, 1.4f);
            float way = Random.value < 0.5f ? -1f : 1f, rate = Halved ? 2.1f : 1.8f;
            AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.4f);
            if (Halved)
            {
                // One way, and then the other.
                Drag(way * rate, seconds * 0.45f, Violet);
                yield return Wait(seconds * 0.5f);
                AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.5f);
                Bones.Jolt(0.5f);
                Drag(-way * rate, seconds * 0.4f, Violet);
                yield return Wait(seconds * 0.5f - 0.3f);
            }
            else
            {
                Drag(way * rate, seconds - 0.6f, Violet);
                yield return Wait(1.4f);
                yield return AimedBurst(() => seat.position, 2, 0.5f, 13f);
                yield return Wait(Mathf.Max(0.1f, seconds - 2.7f));
            }
            holding = false; heaveTo = 0f;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.5f);
            yield return Wait(0.35f);
            yield return Home(1f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            for (int n = 0; n < 2; n++)
            {
                if (knots[n] != p) continue;
                float s = halves[n].Side;
                Effects.I.Burst(PartPos(p), Violet, 2.4f, 20, false);
                Bones.Shed(armour[1 + n], P(s * 6f, 4f, -2f), 2.2f);
                arms[n].Kick(P(s * 6f, -8f, 4f));
                shock = 1f;
                foreach (Skeleton.Hinge r in halves[n].Ribs) r.Kick(400f);
                AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f);
                Bones.Jolt(0.8f);
            }
        }

        /// <summary>The straps give, and the collar with them.</summary>
        protected override void OnSecondHalved()
        {
            foreach (int k in new[] { 0, 4 }) { Effects.I.Sparks(armour[k].position, Violet, 10); Bones.Shed(armour[k], P(k == 0 ? 3f : -4f, 5f, -3f), 2.2f); }
            shock = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1f);
        }

        /// <summary>At its end the arms and the iron go first, and what is left are the two halves, that part as they always did.</summary>
        void LetGo()
        {
            holding = false;
            foreach (LimbBlow g in grips) g?.LetGo();
            for (int n = 0; n < 2; n++) if (uppers[n].IsChildOf(torso)) Bones.Shed(uppers[n], P(halves[n].Side * 5f, -1f, 3f), 2f);
            foreach (Transform t in armour) if (t.IsChildOf(torso)) Bones.Shed(t, P(Random.Range(-3f, 3f), Random.Range(-2f, 4f), -1.5f), 2f);
        }
    }

    /// <summary>
    /// One of Subject Nine's cuffs, thrown (RSG-T313): a steel ring with a break in it, that leaves the hand small, opens to the width of the ring and comes down the
    /// tunnel turning, slower and slower, until the break lies where its two lights have shown it from the start. Solid: through the break, or across the middle.
    /// </summary>
    public sealed class Fetter : Standing
    {
        const float Pass = 0.16f;
        float at, half, far, spin;
        Transform ring;
        Vector3 from;
        readonly MeshRenderer[] ends = new MeshRenderer[2];
        MeshRenderer mark;
        Color color;

        public static Fetter Create(Transform parent, Transform shoulder, Transform hand, float at, float half, float warn, Material steel, Color color)
        {
            Fetter h = New<Fetter>(parent, "Fetter", warn, Pass, true);
            h.at = at; h.half = half; h.color = color;
            h.from = hand.position; h.far = Mathf.Max(8f, hand.position.z); h.spin = Random.value < 0.5f ? -1f : 1f;
            Transform t = h.ring = Smith.Node(h.transform, "Cuff", hand.position);
            string key = "nine fetter " + half;
            float R = Tunnel.RingRadius, round = Tunnel.TwoPi - 2f * half - 0.06f;
            Smith.Bit(t, "Ring", MeshKit.Keep(key, () => MeshKit.Arc(R * 0.9f, R * 1.1f, half + 0.03f, round, 56, 0.9f)), steel);
            Smith.Bit(t, "Flange", MeshKit.Keep(key + "b", () => MeshKit.Arc(R * 1.08f, R * 1.17f, half + 0.12f, round - 0.18f, 56, 1.3f)), steel);
            for (int k = 0; k < 9; k++)
            {
                float a = half + 0.25f + (round - 0.44f) * k / 8f;
                Smith.Bit(t, "Lug", MeshKit.Box(new Vector3(0.9f, 1.5f, 1.5f)), steel, Forge.Polar(a, R * 1.13f), new Vector3(0f, 0f, a * Mathf.Rad2Deg));
            }
            // The torn ends of it.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                    Smith.Bit(t, "Tear", Foundry.Rod("nine fetter tear", 5, 0.24f, 0.02f, Vector3.zero, new Vector3(0f, 0f, 0.5f), new Vector3(0.1f, 0f, 0.85f)), steel, Forge.Polar(s * (half + 0.05f), R * (0.95f + 0.06f * k)), Quaternion.LookRotation(new Vector3(0f, -s, 0.1f * (k - 1)), Vector3.back).eulerAngles);
            for (int s = 0; s < 2; s++) h.ends[s] = Signals.Light(h.transform, "End light", Look.HaloCard, Tunnel.Ring(at + (s * 2 - 1) * half), 2f);
            h.mark = MeshKit.Child(h.transform, "Way through", MeshKit.Arc(0.95f, 1.05f, -half, half * 2f, 12, 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.5f), new Vector3(0f, 0f, at * Mathf.Rad2Deg), R).GetComponent<MeshRenderer>();
            h.Draw(0f);
            return h;
        }

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            float r = p.magnitude;
            return r > 0.88f - hull && r < 1.3f && Mathf.Abs(Tunnel.Delta(at, Mathf.Atan2(p.y, p.x))) > half - hull / Mathf.Max(0.3f, r);
        }

        protected override void Draw(float dt)
        {
            // It comes at one pace; past the ring it goes on by you.
            float u = Age / WarnTime, z = Mathf.LerpUnclamped(far, 0f, u), open = Tunnel.EaseInOut(u / 0.45f), left = Mathf.Max(0f, 1f - u);
            ring.localPosition = Vector3.Lerp(from, Vector3.zero, open) + Vector3.forward * (z - Mathf.Lerp(from.z, 0f, open));
            ring.localRotation = Quaternion.Euler(40f * (1f - open), 25f * (1f - open), (at + spin * 2.6f * left * left) * Mathf.Rad2Deg);
            ring.localScale = Vector3.one * Mathf.Lerp(0.1f, 1f, open);
            float on = Mathf.Clamp01(Age * 4f) * (Age < LiveTo ? 1f : 0f), beat = 0.7f + 0.3f * Mathf.Sin(Age * 13f);
            foreach (MeshRenderer m in ends) Signals.Tint(m, color * (on * beat * 1.1f));
            Signals.Tint(mark, color * (on * beat * 0.8f));
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.5f); Juice.I.Shake(0.15f); }
        protected override void OnDestroy() => Brine.Release(gameObject);
    }
}
