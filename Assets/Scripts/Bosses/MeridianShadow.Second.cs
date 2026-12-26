using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// The Shadow stops copying the Meridian and copies the KESTREL (RSG-T313). The spars of the bare frame swing in round the reactor and give up what is on
    /// them, and it goes together into a fighter with nobody in the cockpit; the frame drops back and hangs behind it, dead. The copy flies what you
    /// fly, as you fly it, on the other side of a mirror that stands across the lane: you meet only where the mirror cuts the ring, and there each has
    /// the other in front of its guns. Then the mirror lights up and turns. When it is half gone the frame wakes behind it, and there are both at once.
    /// </summary>
    public sealed partial class MeridianShadow
    {
        const float Big = 2.3f, Reach = 0.72f, Behind = 9f;

        readonly Transform[] spars = new Transform[2];
        readonly Vector3[] gunAt = new Vector3[2];
        readonly List<Transform> bits = new List<Transform>();
        readonly List<Vector3> homes = new List<Vector3>(), sizes = new List<Vector3>();
        readonly Part[] cells = new Part[2];
        readonly Transform[] beds = new Transform[2];
        Airframe kestrel;
        Transform copy, seat;
        MirrorLine divide;
        float mirror = Mathf.PI * 0.5f, back, swing, moved, facing, faceAt, spinLeft, clock2, steer;
        int rolls;
        bool flying, together;
        Vector2 flown;

        public override bool HasSecond => true;
        protected override int SecondCore => 66;
        protected override float SecondUptime => 0.46f;

        void BuildSecond()
        {
            copy = NewNode("Copy");
            copy.localScale = Vector3.one * Big;
            kestrel = new Airframe(Bones, copy, Airframe.Coat.Ember, true) { Burn = 0f };
            // The seat is there, and nobody in it.
            foreach (Transform t in copy.GetComponentsInChildren<Transform>()) if (t.name == "Pilot" || t.name == "Visor" || t.name == "Arm") t.gameObject.SetActive(false);
            Transform on = copy.Find("Airframe");
            int guns_ = 0;
            foreach (Transform t in on)
            {
                bits.Add(t); homes.Add(t.localPosition); sizes.Add(t.localScale);
                if (t.name == "Gun Bed" && guns_ < 2) beds[guns_++] = t;
            }
            for (int i = 0; i < 2; i++)
            {
                gunAt[i] = guns[i].Fold.T.localPosition;
                Part p = cells[i] = WeakPoint(i == 0 ? "Port cannon" : "Starboard cannon", 0f, 0.15f, 12, Seam, 0.7f, 0f, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, Joint(beds[i], "Cell", P(0f, 0.16f, -0.12f)));
                Lamp(p.T, Turned("shadow cell", 8, -0.42f, 0f, -0.36f, 0.2f, 0.36f, 0.2f, 0.42f, 0f), Vector3.zero);
                for (int k = -1; k <= 1; k++) Bit(p.T, "Hoop", Turned("shadow cell hoop", 10, -0.05f, 0.2f, -0.05f, 0.28f, 0.05f, 0.28f, 0.05f, 0.2f), steel, P(0f, 0f, k * 0.26f));
            }
            seat = NewNode("Seat");
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            // The reactor had no lock of its own; now it has the copy's.
            Unguard(Core);
            Guard(new When(p => CoreOpen, null, _ => Meeting(G.Player.Angle)), Core);
            // A cannon is to one side of it. For every step you take from the mirror it takes one the other way, so stand half as far off.
            Guard(new When(p => CoreOpen, null, p => Tunnel.Wrap(Meeting(G.Player.Angle) + Mathf.Clamp(Tunnel.Delta(BodyAngle, AimAt(p)) * 0.5f, -0.3f, 0.3f))), cells);
            charging = armed = sending = dying = flying = together = false;
            sink = tipsOn = back = swing = moved = 0f;
            divide = null;
            mirror = Mathf.PI * 0.5f;
            if (layer < Layers) Bare_();
            // Caught going past the ring, she goes in to the middle before anything else: that is away from you.
            if (CurrentZ < 4f) yield return Glide(0.3f, BodyAngle, 0f, CurrentZ);
            StartCoroutine(Glide(0.9f, BodyAngle, 0f, Z));
            poise.Kick(new Vector3(0f, -1.5f, 5f), new Vector3(22f, 0f, 30f));
            for (int i = 0; i < 3; i++)
            {
                Vfx.I.Fireball(hung.TransformPoint(P((i - 1) * 3.4f, -0.8f, 0.8f)), 1.2f, Seam);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f + 0.1f * i);
                yield return Wait(0.12f);
            }

            // The spars come in round the reactor, and what is on them goes together about it.
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.35f);
            StartCoroutine(Become.Over(0.85f, t => swing = Become.Heavy(t, 0f, 1f)));
            yield return Wait(0.55f);
            Show(copy, true);
            facing = 0f; faceAt = -Mathf.PI * 0.5f; spinLeft = 0f; flown = Vector2.zero;
            AudioHub.I.Play(Sfx.PowerUp, 0.8f, 0.45f);
            const float every = 0.055f, takes = 0.6f;
            float all = every * bits.Count + takes;
            int landed = 0;
            for (float t = 0f; t < all; t += Time.deltaTime)
            {
                moved = Tunnel.EaseInOut(t / all);
                for (int i = 0; i < bits.Count; i++) Gather(i, (t - every * i) / takes);
                while (landed < bits.Count && t > every * landed + takes)
                {
                    if (landed % 4 == 0) Rehang.Clang(bits[landed].position, Seam, 0.4f);
                    landed++;
                }
                yield return null;
            }
            for (int i = 0; i < bits.Count; i++) Gather(i, 1f);
            moved = 1f;

            // Let go: the frame falls away behind it and goes dark, and its engines light.
            StartCoroutine(Become.Over(1f, t => { swing = 1f - 1.12f * Become.Heavy(t, 0f, 1f); back = Tunnel.EaseInOut(t); }));
            yield return Wait(0.35f);
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.7f);
            Vfx.I.Wake(copy.position + Vector3.forward * 2f, Seam, 3f);
            StartCoroutine(Become.Over(0.4f, t => kestrel.Burn = t * 1.2f));
            yield return Wait(0.35f);
            // It turns over once, as you do, and is across the mirror from you.
            spinLeft = 1f;
            rolls = G.Player.RollCount;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.8f);
            yield return Become.Over(0.75f, t => { flown = Across() * Tunnel.EaseInOut(t); facing = Tunnel.EaseInOut(t); Place(); });
            kestrel.Raised = true;
            flying = true;
            foreach (Part p in cells) p.Targetable = true;
            yield return Wait(0.25f);
        }

        /// <summary>One piece of the fighter on its way from the spar on its side to its place.</summary>
        void Gather(int i, float t)
        {
            float k = Tunnel.EaseInOut(t);
            Vector3 home = homes[i], from = P((home.x < 0f ? -1f : 1f) * (i == 0 ? 0f : 1.3f), -0.3f, home.z * 0.5f - 0.7f);
            bits[i].localPosition = Vector3.LerpUnclamped(from, home, k) + P(0f, 0.35f * Mathf.Sin(k * Mathf.PI), 0f);
            bits[i].localScale = sizes[i] * Mathf.Max(0.01f, Tunnel.EaseOut(t * 1.4f));
        }

        /// <summary>Nothing is left but the frame, however she came to this.</summary>
        void Bare_()
        {
            foreach (Plate p in plates) if (p.Bed != null) p.Bed.gameObject.SetActive(false);
            foreach (Transform t in pods) t.gameObject.SetActive(false);
            foreach (Transform t in cheeks) t.gameObject.SetActive(false);
            if (stock.gameObject.activeSelf) Breakup.I.Wreck(stock, CentrePos, new Vector3(0f, 0f, 8f), 1.8f, 1.9f, 0.5f, 60);
            stock.gameObject.SetActive(false);
            frame.gameObject.SetActive(true);
            layer = Layers;
        }

        // ---------------------------------------------------------------- how it flies

        /// <summary>Your place on the other side of the mirror, in ring radii.</summary>
        Vector2 Across()
        {
            Vector2 p = (Vector2)G.Player.Position / Tunnel.RingRadius;
            float c = Mathf.Cos(2f * mirror), s = Mathf.Sin(2f * mirror);
            return G.Player.Alive ? new Vector2(c * p.x + s * p.y, s * p.x - c * p.y) : flown;
        }

        /// <summary>Of the two places where the mirror cuts the ring, the nearer.</summary>
        float Meeting(float from) => Tunnel.Wrap(Mathf.Abs(Tunnel.Delta(from, mirror)) < Mathf.PI * 0.5f ? mirror : mirror + Mathf.PI);

        void Place()
        {
            if (flown.sqrMagnitude > 0.0004f) BodyAngle = Tunnel.Wrap(Mathf.Atan2(flown.y, flown.x));
            BodyOut = flown.magnitude * Reach;
        }

        protected override void PoseSecond(float dt)
        {
            if (Form == 1)
            {
                Show(copy, false);
                foreach (Part p in cells) Show(p.T, false);
                return;
            }
            clock2 += dt;
            Body.Radius = 3f;
            bool fights = State == St.Fight && !Turning;
            if (divide != null && !divide.Dead) mirror = divide.Line;
            if (fights && flying)
            {
                Vector2 last = flown;
                flown = Vector2.Lerp(flown, Across(), 1f - Mathf.Exp(-11f * dt));
                Place();
                // It banks into its turn as you do yours.
                float turning = dt > 0f && last.sqrMagnitude > 0.1f ? Tunnel.Delta(Mathf.Atan2(last.y, last.x), Mathf.Atan2(flown.y, flown.x)) / dt : 0f;
                steer = Mathf.Lerp(steer, Mathf.Clamp(turning / 4f, -1f, 1f), 1f - Mathf.Exp(-9f * dt));
                if (G.Player.RollCount != rolls) { rolls = G.Player.RollCount; spinLeft = 1f; AudioHub.I.Play(Sfx.Roll, 0.5f, 0.75f); }
            }
            spinLeft = Mathf.Max(0f, spinLeft - dt / 0.6f);
            // Rolling, it is as hard to hit as you are.
            CoreOpen = fights && flying && spinLeft <= 0f;

            // The frame stays in the middle of the lane, behind.
            ship.position = new Vector3(0f, -sink, CurrentZ + Behind * back + sink * 1.6f) + (back <= 0f ? new Vector3(BodyPos.x, BodyPos.y, 0f) : Vector3.zero);
            for (int i = 0; i < 2; i++)
            {
                float k = i == 0 ? -1f : 1f;
                Vector3 pivot = P(k, -0.7f, 1.4f);
                Quaternion q = Quaternion.Euler(0f, k * 64f * swing, 0f);
                spars[i].localRotation = q;
                spars[i].localPosition = pivot - q * pivot;
                guns[i].Fold.T.localPosition = pivot + q * (gunAt[i] - pivot);      // they hang from the spars
            }

            // Nose to you, and its back to the middle, tipped so that it is seen.
            float a = BodyAngle;
            // It turns to its new side by degrees: crossing the middle must not flip it over in one frame.
            if (facing > 0f) faceAt = Tunnel.Wrap(faceAt + Tunnel.Delta(faceAt, a) * (1f - Mathf.Exp(-12f * facing * dt)));
            Vector3 outward = P(Mathf.Cos(faceAt), Mathf.Sin(faceAt), 0f);
            Vector3 nose = Vector3.back * 0.82f + outward * 0.57f, top = -outward * 0.82f + Vector3.back * 0.57f;
            float over = Tunnel.EaseInOut(1f - spinLeft) * 360f + steer * 26f;
            copy.SetPositionAndRotation(BodyPos, Quaternion.AngleAxis(over, nose) * Quaternion.LookRotation(-top, nose));
            kestrel.Steer = steer;
            kestrel.Swept = Mathf.Lerp(kestrel.Swept, spinLeft > 0f ? 1f : 0f, 1f - Mathf.Exp(-9f * dt));
            kestrel.Open = moved > 0.9f;        // the reactor burns too hot for the vent to shut on it
            kestrel.Pose(clock2, Tunnel.Ring(a));

            if (moved < 1f) seat.SetPositionAndRotation(Vector3.Lerp(reactor.position, kestrel.Vent.position, moved), Quaternion.Slerp(reactor.rotation, kestrel.Vent.rotation, moved));
            else seat.SetPositionAndRotation(kestrel.Vent.position, kestrel.Vent.rotation);
            Ride(Core, seat);
            foreach (Part p in cells) Show(p.T, p.Alive && copy.gameObject.activeSelf && moved >= 1f);
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            bool late = Halved;
            yield return Wait(0.35f);
            yield return Duel(late ? 4 : 3);
            yield return Wait(0.4f);
            yield return Divide(late ? 0.95f : 0.8f, late ? Mathf.PI * 0.75f : Mathf.PI * 0.5f);
            yield return Wait(0.4f);
            if (!late)
            {
                // The way through is where you meet.
                for (int i = 0; i < 2; i++) { yield return RingVolley(24, 74f, 13f, Meeting(G.Player.Angle)); yield return Wait(0.85f); }
                yield break;
            }
            // Both at once: her wing guns from behind, and its cannons.
            together = true;
            StartCoroutine(Beside());
            yield return Wait(1.6f);
            yield return Duel(3);
            while (together) yield return null;
        }

        IEnumerator Beside() { yield return Rake(0.7f, 3.2f); together = false; }

        /// <summary>Its cannons fire where they point: down its own side. They are in front of you only when you are in front of it.</summary>
        IEnumerator Duel(int bursts)
        {
            for (int n = 0; n < bursts; n++)
            {
                for (int i = 0; i < 2; i++) if (cells[i].Alive) Vfx.I.Wake(kestrel.Muzzles[i].position, Beam, 1.5f);
                AudioHub.I.Play(Sfx.Ping, 0.45f, 0.7f);
                yield return Wait(0.45f);
                for (int s = 0; s < 4; s++)
                {
                    int i = s % 2;
                    // With both cannons gone the reactor itself spits, at half the rate.
                    bool dry = !cells[0].Alive && !cells[1].Alive;
                    if (PlayerReady && (cells[i].Alive || dry && i == 0))
                    {
                        Vector3 from = dry ? seat.position : kestrel.Muzzles[i].position;
                        G.Shots.FireEnemy(from, BodyAngle + (dry ? 0f : (i * 2 - 1) * 0.06f), 19f, 1.1f);
                        Vfx.I.Wake(from, Beam, 1.1f);
                        AudioHub.I.Play(Sfx.Hit, 0.4f, 1.3f);
                    }
                    yield return Wait(0.13f);
                }
                yield return Wait(0.75f);
            }
        }

        /// <summary>The mirror itself lights, right across the ring, and turns; wherever it stops, that is where you meet from now on.</summary>
        IEnumerator Divide(float rate, float through)
        {
            sending = true;
            tipsOn = 1.1f;
            AudioHub.I.Play(Sfx.Warning, 0.6f, 0.6f);
            divide = MirrorLine.Create(G.HazardRoot, this, mirror, Random.value < 0.5f ? rate : -rate, 1.15f, through / rate + MirrorLine.Ease * 0.5f, Order);
            G.AddHazard(divide);
            while (divide != null && !divide.Dead) { tipsOn = 0.2f; yield return null; }
            divide = null;
            sending = false;
        }

        internal Vector3 Mast(int i) => tips[i * (Masts - 1)].transform.position;

        void CannonGone(Part p)
        {
            int i = p == cells[0] ? 0 : 1;
            if (p != cells[i]) return;
            Vfx.I.Fireball(p.T.position, 1.4f, Seam);
            Breakup.I.Wreck(beds[i], beds[i].position, new Vector3(0f, 0f, 6f), 1.2f, 1.6f, 0f, 9);
            beds[i].gameObject.SetActive(false);
        }

        protected override void OnSecondHalved()
        {
            // Its armour goes, and the frame behind it stirs.
            foreach (Transform t in kestrel.Cowls) Lose(t);
            foreach (Transform t in kestrel.Panels) Lose(t);
            Juice.I.Shake(0.45f);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
        }

        static void Lose(Transform t)
        {
            if (!t.gameObject.activeSelf) return;
            Breakup.I.Wreck(t, t.position, new Vector3(0f, 0f, 6f), 1.1f, 1.6f, 0f, 5);
            t.gameObject.SetActive(false);
        }

        /// <summary>The masts stand up, the guns fold out, and the dead frame is not dead.</summary>
        protected override IEnumerator SecondHalfTime()
        {
            sending = armed = true;
            for (int n = 0; n < 3; n++) { tipsOn = 0.2f; AudioHub.I.Play(Sfx.Ping, 0.6f, 0.8f); yield return Wait(0.34f); }
            Vfx.I.Warp(reactor.position, Order, 2.5f);
            sending = armed = false;
            yield return Wait(0.3f);
        }

        /// <summary>The copy breaks up first; what sends its call after that is the frame.</summary>
        void CopyEnds()
        {
            flying = false;
            Vfx.I.Fireball(copy.position, 2.6f, Seam);
            Breakup.I.Wreck(copy, copy.position, new Vector3(0f, 0f, 5f), 1.7f, 2f, 0.5f, 50);
            copy.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// The mirror the Shadow's copy flies behind, lit (RSG-T313): a bar of light through the middle of the lane from one side of the ring to the other,
    /// held by two beams from the frame's masts, that waits, and then turns. Keep ahead of it, or let it go by on a roll.
    /// </summary>
    public sealed class MirrorLine : Standing
    {
        internal const float Ease = 0.6f;
        const float Half = 0.1f;
        MeridianShadow boss;
        float from, rate;
        readonly SoftBeam[] beams = new SoftBeam[4];
        readonly MeshRenderer[] marks = new MeshRenderer[2];

        internal static MirrorLine Create(Transform parent, MeridianShadow boss, float from, float rate, float warn, float hold, Color color)
        {
            MirrorLine h = New<MirrorLine>(parent, "Mirror", warn, hold, false);
            h.boss = boss; h.from = from; h.rate = rate;
            for (int i = 0; i < 4; i++) h.beams[i] = new SoftBeam(Joint(h.transform, "Beam", Vector3.zero), color, 4);
            for (int i = 0; i < 2; i++) h.marks[i] = Mark(h.transform, from + i * Mathf.PI, Half + 0.05f);
            h.Draw(0f);
            return h;
        }

        float LineAt(float at)
        {
            float t = Mathf.Clamp(at - WarnTime, 0f, Hold);
            return from + rate * (t < Ease ? t * t / (2f * Ease) : t - Ease * 0.5f);
        }
        internal float Line => LineAt(Age);

        /// <summary>How far this place is from the nearer end of it, the way the angle grows.</summary>
        static float Off(float line, float a)
        {
            float d = Tunnel.Delta(line, a);
            return Mathf.Abs(d) <= Mathf.PI * 0.5f ? d : d - Mathf.Sign(d) * Mathf.PI;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
            => p.magnitude is > 0.8f and < 1.2f && Mathf.Abs(Off(LineAt(at), Mathf.Atan2(p.y, p.x))) < Half + hull;

        /// <summary>Well behind it once it has gone by; until then the middle of the side you are on.</summary>
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float line = Line, d = Off(line, angle), way = Mathf.Sign(rate);
            if (d * way < 0f) return Mathf.Abs(d) > 0.6f && Mathf.Abs(d) < 1.3f ? float.NaN : Tunnel.Wrap(angle - d - way * 0.8f);
            return Tunnel.Wrap(angle - d + way * 1.7f);
        }

        protected override void Draw(float dt)
        {
            if (boss == null || !boss.Fighting) { Remove(); return; }
            float power = Age < WarnTime ? 0f : 1f - Left01, charge = Age < WarnTime ? Warned01 : power;
            Vector3 end = Tunnel.Ring(Line);
            beams[0].Show(Vector3.zero, end * 1.25f, end, 0.6f, power, charge, 1f);
            beams[1].Show(Vector3.zero, end * -1.25f, -end, 0.6f, power, charge, 1f);
            for (int i = 0; i < 2; i++)
            {
                // Each mast takes the end on its own side.
                Vector3 mast = boss.Mast(i), to = (end.x > 0f) == (i == 1) ? end : -end;
                beams[2 + i].Show(mast, to, to, 0.22f, power, charge, 1f);
                marks[i].enabled = Age < WarnTime && Blink;
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.4f); Juice.I.Shake(0.25f); }
    }
}
