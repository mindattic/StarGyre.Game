using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The Coil's second form (RSG-T313). It runs its bow into its own tail drive and is a wheel from then on. Drawn out on its couplings it is wide enough
    /// to come down over the ring with the ship inside it, and there it tightens: it bends in on two sides (then three) and the bend turns, so that you
    /// ride round in the room between. Back at its own depth the couplings are slow to close, and can be hurt; or it wheels with all its guns firing
    /// straight down the lane together, until the cell runs hot and has to be opened.
    /// </summary>
    public sealed partial class Constrictor
    {
        static readonly int[] CoupledAt = { 14, 22, 30 };
        const float RestR = 6.75f, RestZ = 14.6f, RingR = 11f, HeadRun = 5f;     // the wheel at its own depth, and round the ring; what the head takes up of it
        const float Thin = 0.95f;           // from the middle of a link to what it touches

        readonly Part[] couplings = new Part[3];
        readonly Vector3[] was = new Vector3[Links];
        Transform burner;
        SqueezeRound squeeze;
        Skeleton.Spring wheelR, wheelZ;
        float wheelAt, wheelRate, rateTo, radiusTo = RestR, depthTo = RestZ, apart, apartTo, joined, bitten, gripped, pulse, heat, rush = 1f;
        bool cellOpen, drawnOpen;

        public override bool HasSecond => true;
        protected override int SecondCore => 130;
        protected override float SecondUptime => 0.2f;

        sealed class Drawn : Lock
        {
            readonly Constrictor of;
            public Drawn(Constrictor of) { this.of = of; }
            public override bool Open(Part p) => of.drawnOpen;
        }

        void BuildSecond()
        {
            // What the links are strung on: a bellows out of the back of each, inside the next one until the body is drawn out.
            Mesh bellows = Turned("bellows", 10, -1.38f, 0f, -1.38f, 0.24f, -1.28f, 0.33f, -1.18f, 0.24f, -1.08f, 0.33f, -0.98f, 0.24f, -0.88f, 0.33f, -0.78f, 0.24f, -0.68f, 0.33f, -0.58f, 0.24f, -0.44f, 0.24f, -0.44f, 0f);
            for (int i = 0; i < Links - 1; i++) Bit(link[i], "Bellows", bellows, i % 2 == 0 ? steel : iron);
            for (int k = 0; k < couplings.Length; k++)
            {
                Transform t = NewNode("Coupling");
                Lamp(t, Turned("coupling", 14, -0.13f, 0.3f, -0.09f, 0.44f, 0.09f, 0.44f, 0.13f, 0.3f), Vector3.zero);
                Lamp(t, Turned("coupling band", 14, -0.34f, 0.3f, -0.32f, 0.37f, -0.26f, 0.37f, -0.24f, 0.3f), Vector3.zero);
                Part p = couplings[k] = AddPart("Coupling", t, 0f, 0.26f, 45, Blue, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, Joint(link[CoupledAt[k]], "Coupling seat", P(0f, 0f, -0.76f)));
            }
            Guard(new Drawn(this), couplings);
        }

        // ---------------------------------------------------------------- the change

        static IEnumerator Over(float seconds, System.Action<float> with)
        {
            for (float t = 0f; t < seconds;)
            {
                t += Time.deltaTime;
                with(Mathf.Clamp01(t / seconds));
                yield return null;
            }
        }

        protected override IEnumerator Metamorphosis()
        {
            if (lash != null && !lash.Dead) lash.Remove();
            lash = null;
            beat = 99f;
            nextGun = 0f;
            if (burner == null) { Exhaust e = tail.GetComponentInChildren<Exhaust>(); if (e != null) burner = e.transform; }
            for (int i = 0; i < Links; i++) was[i] = at[i];
            wheelAt = Tunnel.AngleOf(at[0]);
            wheelR.At = RestR + 0.6f; wheelZ.At = Z;
            radiusTo = RestR + 0.6f; depthTo = RestZ + 1.2f;
            wheelRate = rateTo = -0.1f;

            // Slack: the lights in its seams stutter and the coils slide off each other.
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.35f);
            yield return Over(1.35f, u =>
            {
                joined = u;
                heat = Mathf.PerlinNoise(u * 17f, 4f) > 0.45f ? 0.7f : -0.4f;
                if (Random.value < Time.deltaTime * 18f) Effects.I.Sparks(link[Random.Range(0, Links)].position, Seam, 4);
            });
            joined = 1f;

            // The head goes round after the tail, faster and faster, and has it.
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.5f);
            rateTo = -4.2f;
            yield return Over(1.05f, u => { bitten = u * u * u; heat = u; });
            bitten = 1f;
            rateTo = -1.1f;
            flinch.Speed -= 4f;
            Vector3 mouth = head.position + head.forward * HeadLong * 0.45f;
            Vfx.I.Fireball(mouth, 1.8f, Seam);
            Effects.I.Burst(mouth, Seam, 2.4f, 20, false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.55f);
            Juice.I.Shake(0.7f);
            Juice.I.Flash(Seam, 0.15f);
            Bones.Jolt(1.4f);
            yield return Wait(0.35f);

            // It tries its length: out on the couplings in three hard pulls, and shut again.
            for (int k = 0; k < 3; k++)
            {
                radiusTo = RestR + 0.75f * (k + 1);
                flinch.Speed += 1.5f;
                AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f + 0.14f * k);
                Juice.I.Shake(0.15f);
                foreach (Part p in couplings) Effects.I.Sparks(p.T.position, Blue, 4);
                yield return Wait(0.28f);
            }
            foreach (Part p in couplings) p.Targetable = true;
            radiusTo = RestR; depthTo = RestZ;
            rateTo = -0.35f;
            yield return Wait(0.5f);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.9f);
            pulse = 1f;
            yield return Wait(0.4f);
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            yield return Tighten(2, Halved ? 4.4f : 3.6f);
            yield return ShowCouplings(3.6f);
            yield return Battery(Halved ? 6 : 5);
            yield return RunHot(Halved ? 2.9f : 3.3f);
            if (!Halved) yield break;
            yield return Tighten(3, 3.4f);
            yield return ShowCouplings(3.2f);
        }

        /// <summary>Over the ring and down on it. It stands off outside until the bend is marked, then bends, then the bend turns.</summary>
        IEnumerator Tighten(int sides, float hold)
        {
            Warn();
            // One way through is always near where you are.
            float room = G.Player.Angle + Random.Range(-0.5f, 0.5f), way = Random.value < 0.5f ? 1f : -1f;
            radiusTo = RingR;
            rush = 1.25f;
            rateTo = -1.7f;
            heat = 0.6f;
            yield return Wait(0.65f);
            squeeze = SqueezeRound.Create(G.HazardRoot, room + Mathf.PI / sides, sides, way * (sides == 3 ? 0.95f : 1.25f), 1.55f, hold, () => State == St.Fight);
            G.AddHazard(squeeze);
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.5f);
            // Only once it is wider than the lane does it come down.
            depthTo = 1.2f;
            bool went = false;
            while (squeeze != null && !squeeze.Dead && !squeeze.Over)
            {
                if (!went && squeeze.Amount > 0.3f) { went = true; flinch.Speed -= 1.5f; Juice.I.Shake(0.35f); }
                heat = 0.6f + 1.4f * squeeze.Amount;
                yield return null;
            }
            // Off again the way it came, and only then small.
            depthTo = RestZ;
            rateTo = -0.5f;
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.8f);
            for (float t = 0f; t < 2f && wheelZ.At < 8f; t += Time.deltaTime) yield return null;
            radiusTo = RestR;
            rush = 1f;
            heat = 0f;
            yield return Wait(0.5f);
        }

        /// <summary>What it stretched is slow to come back: three joints stand open while the pumps draw them in.</summary>
        IEnumerator ShowCouplings(float seconds)
        {
            bool any = false;
            foreach (Part p in couplings) any |= p.Alive;
            if (!any) { yield return RunHot(2.4f); yield break; }
            radiusTo = RestR + 0.42f;
            apartTo = 1f;
            rateTo = (Random.value < 0.5f ? 1f : -1f) * 0.42f;
            yield return Wait(0.45f);
            drawnOpen = true;
            int left = Living();
            for (float t = 0f; t < seconds && Living() > 0; t += Time.deltaTime)
            {
                if (Living() < left) { left = Living(); flinch.Speed -= 3f; }
                if (Random.value < Time.deltaTime * 5f) Effects.I.Sparks(couplings[Random.Range(0, 3)].T.position, Blue, 2);
                yield return null;
            }
            drawnOpen = false;
            apartTo = 0f;
            radiusTo = RestR;
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.45f);
            yield return Wait(0.5f);
        }

        int Living() { int n = 0; foreach (Part p in couplings) if (p.Alive) n++; return n; }

        /// <summary>It wheels, and every gun on its back fires at once straight down the lane, again and again: fly in the space between two, at its pace.
        /// Once on the way it turns about, and says so by stopping.</summary>
        IEnumerator Battery(int volleys)
        {
            float way = Random.value < 0.5f ? 1f : -1f, pace = Halved ? 1.05f : 0.85f;
            nextGun = clock + 60f;
            for (int half = 0; half < 2; half++)
            {
                rateTo = way * pace;
                heat = 0.8f;
                AudioHub.I.Play(Sfx.Ping, 0.6f, 0.6f);
                yield return Wait(half == 0 ? 0.8f : 0.7f);
                for (int v = 0; v < volleys; v++)
                {
                    foreach (Transform m in muzzles)
                    {
                        if (m == null) continue;
                        G.Shots.FireEnemy(m.position, Tunnel.AngleOf(m.position), 13f, 1.1f);
                        Effects.I.Muzzle(m.position, Shot, 0.5f);
                    }
                    flinch.Speed += 0.9f;
                    AudioHub.I.Play(Sfx.Shot, 0.7f, 0.5f);
                    yield return Wait(0.52f);
                }
                rateTo = 0f;
                way = -way;
                yield return Wait(0.35f);
            }
            nextGun = 0f;
        }

        /// <summary>The doors over the cell, held open until it has cooled.</summary>
        IEnumerator RunHot(float seconds)
        {
            rateTo = (Random.value < 0.5f ? 1f : -1f) * 0.3f;
            heat = 1.6f;
            AudioHub.I.Play(Sfx.Warning, 0.4f, 0.6f);
            cellOpen = true;
            yield return Over(seconds, u =>
            {
                heat = 1.6f * (1f - u);
                if (Random.value < Time.deltaTime * 7f) Vfx.I.Burn(seat.position, 0.8f, 0.3f);
            });
            cellOpen = false;
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.6f);
            yield return Wait(0.5f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            if (p.Form != 2) return;
            flinch.Speed -= 3.5f;
            pulse = 1f;
            Bones.Jolt(1f);
        }

        protected override void OnSecondHalved()
        {
            // Two plates of the hood tear off, away from the lane.
            for (int i = 1; i < 5; i += 2) Bones.Shed(hood[i].T, new Vector3(Random.Range(-3f, 3f), 4f, 5f));
            Vfx.I.Fireball(head.position, 1.8f, Seam);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
            Juice.I.Shake(0.4f);
        }

        // ---------------------------------------------------------------- the wheel

        void PoseWheel(float dt)
        {
            clock += dt;
            beat += dt;
            flinch.Tick(0f, 3f, 0.5f, dt);
            wheelR.Tick(radiusTo, 0.75f * rush, 0.8f, dt);
            wheelZ.Tick(depthTo, 0.6f * rush, 0.95f, dt);
            wheelRate = Mathf.MoveTowards(wheelRate, rateTo, 4.5f * dt);
            wheelAt = Tunnel.Wrap(wheelAt + wheelRate * dt);
            apart = Mathf.MoveTowards(apart, apartTo, dt / 0.4f);
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 1.6f);
            gripped = Mathf.MoveTowards(gripped, wheelZ.At < 9f ? 1f : 0f, dt * 2.2f);
            if (burner != null) burner.localScale = Vector3.one * Mathf.Max(0.001f, 1f - bitten);
            LayWheel();
            PlaceWheel(dt);
            CoreOpen = cellOpen && shown > 0.7f && !Turning;
            shown = Mathf.MoveTowards(shown, cellOpen ? 1f : 0f, dt / 0.5f);
            foreach (Skeleton.Hinge d in doors) d.Aim = cellOpen ? 112f : 0f;
            // The hood is clamped down over its own tail; it lifts only as the thing strains.
            float flare = Turning ? Mathf.Lerp(24f, 4f, bitten) + 40f * bitten * (1f - bitten) : 5f + 14f * (squeeze != null ? squeeze.Amount : 0f) + (cellOpen ? 16f : 0f);
            for (int i = 0; i < hood.Length; i++) hood[i].Aim = flare * (1f - 0.25f * (i / Course)) + Mathf.Sin(clock * 1.7f - i / Course * 0.8f);
            seam.SetColor("_BaseColor", Seam * Mathf.Max(0.04f, 0.5f + heat * (0.8f + 0.2f * Mathf.Sin(clock * 11f)) + 2.5f * pulse + (Halved ? 0.25f : 0f)));
        }

        /// <summary>Round at an even pace from the head to the tail. What the wheel is longer than the links are is taken up by the couplings: by all of them
        /// alike, or by the three that hang open.</summary>
        void LayWheel()
        {
            // Never narrow while it is near the ring, whatever its spring is doing: it has to go round the ship and not into it.
            float R = Mathf.Max(wheelR.At, Mathf.Lerp(10.4f, 0f, Mathf.InverseLerp(4.5f, 8f, wheelZ.At))), gap = 1.9f * (1f - bitten);
            float slack = (Tunnel.TwoPi - gap) * R - HeadRun - (Links - 1), along = 0f;
            for (int i = 0; i < Links; i++)
            {
                if (i > 0) along += 1f + slack * Mathf.Lerp(1f / (Links - 1), Coupled(i - 1) ? 1f / 3f : 0f, apart);
                float a = wheelAt + along / R, r = R + flinch.At * 0.6f * Mathf.Cos(a * 2f - clock) + 0.1f * Mathf.Sin(a * 5f + clock * 2.3f) * (1f - gripped);
                if (squeeze != null && !squeeze.Dead) r -= squeeze.Bend(a);
                float z = wheelZ.At + (0.45f * Mathf.Sin(a * 2f + clock * 0.9f) + 0.16f * Mathf.Sin(a * 7f - clock * 3f)) * (1f - gripped);
                var place = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
                turn[i] = a;
                float e = Tunnel.EaseInOut(joined * 1.5f - 0.5f * i / (Links - 1f));
                at[i] = e >= 1f ? place : Vector3.Lerp(was[i], place, e);
            }
        }

        static bool Coupled(int i) => i == CoupledAt[0] || i == CoupledAt[1] || i == CoupledAt[2];

        void PlaceWheel(float dt)
        {
            for (int i = 0; i < Links; i++)
            {
                Vector3 p = at[i], on = at[Mathf.Max(0, i - 1)] - at[Mathf.Min(Links - 1, i + 1)];
                Vector3 outward = new Vector3(p.x, p.y, 0f).normalized, up = Vector3.Slerp((Vector3.back + outward * 0.5f).normalized, outward, gripped);
                float twist = 180f * Tunnel.EaseInOut(shown) * Tunnel.EaseInOut(1f - Mathf.Abs(i - CellAt) / 5.5f);
                link[i].SetPositionAndRotation(p, Quaternion.LookRotation(on, up) * Quaternion.AngleAxis(twist, Vector3.forward));
            }
            cellAt = seat.position; laid = true;
            middle.position = new Vector3(0f, 0f, wheelZ.At + 0.9f);
            coils.Radius = 7.4f;
            coils.Solid = wheelR.At < 8.2f && wheelZ.At > 6f;
            // The bow is on the same round as the rest, pointing at the drive it has hold of.
            Vector3 first = at[0], along = at[0] - at[1], away = new Vector3(first.x, first.y, 0f).normalized;
            float half = (HeadRun * 0.5f) / Mathf.Max(5f, wheelR.At) * Mathf.Rad2Deg;
            Vector3 way = Quaternion.AngleAxis(-half * bitten, Vector3.forward) * along.normalized;
            Quaternion want = Quaternion.LookRotation(way, Vector3.Slerp((Vector3.back + away * 0.35f).normalized, away, gripped));
            head.rotation = Quaternion.Slerp(head.rotation, want, 1f - Mathf.Exp(-dt * Mathf.Lerp(7f, 30f, joined)));
            head.position = first + head.forward * Chin;
        }

        /// <summary>
        /// The wheel round the ring, bending in on so many sides at once, and the bend going round. The boss lays its links by it, so what is marked, what kills
        /// and what is seen are one thing. It is metal: a roll through the bend is a crash like any other, and one from room to room is good.
        /// </summary>
        sealed class SqueezeRound : Standing
        {
            const float Deep = 3.9f, Bite = 0.5f, Ease = 0.45f;
            float middle, rate;
            int sides;
            System.Func<bool> on;
            MeshRenderer[] marks;

            internal static SqueezeRound Create(Transform parent, float middle, int sides, float rate, float warn, float hold, System.Func<bool> on)
            {
                SqueezeRound s = New<SqueezeRound>(parent, "Tightening", warn, hold, true);
                s.middle = middle; s.sides = sides; s.rate = rate; s.on = on;
                s.marks = new MeshRenderer[sides];
                for (int i = 0; i < sides; i++) s.marks[i] = Mark(s.transform, middle + i * Tunnel.TwoPi / sides, s.HalfWide);
                return s;
            }

            /// <summary>How far to each side of a bend the ring is shut.</summary>
            float HalfWide => sides == 2 ? 0.62f : 0.42f;
            internal bool Over => Age >= LiveTo;
            internal float Amount => AmountAt(Age);
            float AmountAt(float t) => Tunnel.EaseInOut((t - WarnTime) / Bite) * (1f - Tunnel.EaseInOut((t - LiveTo + Ease) / Ease));
            float MiddleAt(float t) => middle + rate * Mathf.Max(0f, Mathf.Min(t, LiveTo) - WarnTime - 0.75f);

            /// <summary>How far in the wheel is at this angle.</summary>
            internal float Bend(float angle) => BendAt(angle, Age);
            float BendAt(float angle, float t)
            {
                float c = Mathf.Max(0f, Mathf.Cos(sides * (angle - MiddleAt(t))));
                return Deep * AmountAt(t) * c * Mathf.Sqrt(c);
            }

            protected override bool Covers(Vector2 p, float hull, float t)
                => p.magnitude * Tunnel.RingRadius > RingR - Thin - 0.15f - hull * Tunnel.RingRadius - BendAt(Mathf.Atan2(p.y, p.x), t);

            public override float LaneAt(float angle)
            {
                if (Age < WarnTime - 1.1f || Age >= LiveTo - 0.2f) return float.NaN;
                float step = Tunnel.TwoPi / sides, room = MiddleAt(Age + 0.12f) + step * 0.5f;
                room += Mathf.Round(Tunnel.Delta(room, angle) / step) * step;
                return Mathf.Abs(Tunnel.Delta(room, angle)) < 0.12f ? float.NaN : Tunnel.Wrap(room);
            }

            protected override void Draw(float dt)
            {
                if (!on() && Age < LiveTo) { WarnTime = Mathf.Min(WarnTime, Age); Hold = Age - WarnTime; }
                foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
                if (!Live || Random.value > 0.4f) return;
                float a = MiddleAt(Age) + Random.Range(0, sides) * Tunnel.TwoPi / sides + Random.Range(-0.3f, 0.3f);
                Effects.I.Sparks(Forge.Polar(a, RingR - BendAt(a, Age) - Thin), Seam, 1);
            }

            protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.5f); }
        }
    }
}
