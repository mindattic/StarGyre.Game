using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// The Choir's second form (RSG-T313): with the core failing, all eight leave the ring, the silenced ones too, and close round it into one figure:
    /// one for the head, four for its arms, three for its robe. The collar they stood on goes up behind it, and its eight empty docking arms open out into a
    /// burning halo. It folds its arms over the core, and sings from its hands. Then it lifts both, and the light behind it falls on the whole ring but for
    /// the two shadows of its hands: stay in one as it moves, and shoot the core that it has uncovered.
    /// </summary>
    public sealed partial class TheChoir
    {
        // The place each stands in, by where it was in the ring: counted from the right, as the ring's angles are.
        enum Limb { RightFore, RightUpper, Head, LeftUpper, LeftFore, LeftRobe, Robe, RightRobe }
        static readonly Vector3 HaloAt = new Vector3(0f, 3.4f, 2.4f);
        readonly int[] at = new int[Voices];                // who stands where
        readonly float[] seated = new float[Voices];        // how far each has come to its place
        readonly Vector3[] fromAt = new Vector3[Voices];
        readonly Quaternion[] fromTurn = new Quaternion[Voices];
        readonly Part[] palms = new Part[2];
        readonly bool[] singing = new bool[2], stilled = new bool[2];
        readonly float[] beat = new float[2], lifted = new float[2];
        readonly Vector3[] reach = new Vector3[2];
        Transform crown;
        Material fire;
        MeshRenderer sun;
        Eclipse eclipse;
        float halo, blaze, blazeTo, leafed, spun;
        bool figure;

        public override bool HasSecond => true;
        protected override int SecondCore => 78;
        protected override float SecondUptime => 0.28f;

        void BuildSecond()
        {
            // The halo's own hoops, folded away in the collar until it goes up.
            crown = Joint(collar, "Halo", default);
            fire = new Material(Look.Glow(Song, 0.02f));
            Bit(crown, "Hoop", Turned("choir halo hoop", 56, -0.05f, 5.5f, -0.05f, 5.66f, 0.05f, 5.66f, 0.05f, 5.5f, -0.05f, 5.5f), fire);
            Bit(crown, "Hoop", Turned("choir halo inner", 48, -0.04f, 4.3f, -0.04f, 4.4f, 0.04f, 4.4f, 0.04f, 4.3f, -0.04f, 4.3f), fire);
            Material gilt = Skins.Of(Surface.Plate, new Color(0.48f, 0.35f, 0.15f), 2f, 0.08f);
            for (int k = 0; k < Voices * 3; k++)
            {
                float a = (k + 0.5f) * Place / 3f;
                Bit(crown, "Ray", Foundry.Rod("choir halo ray" + k % 3, 5, 0.1f, 0.015f, P(4.4f, 0f, 0f), P(5.2f, 0f, -0.06f), P(k % 3 == 1 ? 7f : 6.2f, 0f, 0f)), gilt, default, P(0f, 0f, a * Mathf.Rad2Deg));
            }
            sun = Signals.Light(crown, "Sun", Look.HaloCard, P(0f, 0f, 1.2f), 17f);
            for (int n = 0; n < 2; n++)
            {
                Part p = palms[n] = WeakPoint(n == 0 ? "Right hand" : "Left hand", n == 0 ? 0f : Mathf.PI, 0.42f, 11, Song, 0.6f, -1.5f, 1.2f);
                p.Form = 2;
                p.Targetable = false;
                Bit(p.T, "Lamp", Turned("choir palm lamp", 14, -0.32f, 0f, -0.26f, 0.26f, 0f, 0.38f, 0.18f, 0.32f, 0.24f, 0f), Look.Lit(Color.black));
                int m = n;
                Guard(new When(_ => singing[m]), p);
            }
        }

        static float Side(int n) => n == 0 ? 1f : -1f;
        static Vector3 Elbow(int n) => P(Side(n) * 3.7f, 1.3f, -0.4f);

        protected override void PoseSecond(float dt)
        {
            if (!figure)
            {
                Show(crown, false);
                foreach (Part p in palms) Show(p.T, false);
                return;
            }
            bool dying = State == St.Dying;
            float t = FightTime, up = Tunnel.EaseInOut(halo);
            blaze = Mathf.MoveTowards(blaze, dying ? 0f : blazeTo, dt * 1.6f);
            spun += dt * (0.12f + 0.5f * blaze) * up;
            keel.Lean = P(1.4f * Mathf.Sin(t * 0.45f), 2.4f * Mathf.Sin(t * 0.31f), 0f);
            keel.Shift = P(0f, 0.25f * Mathf.Sin(t * 0.6f) - 0.9f * up, 0f);

            // The halo: the collar, and the arms on it straight out like rays, that shiver as it burns.
            collar.localPosition = Vector3.Lerp(P(0f, 0f, 1.7f), HaloAt, up) + P(0f, 1.2f, 2f) * Mathf.Sin(up * Mathf.PI);
            collar.localRotation = Quaternion.Euler(0f, 0f, turn.At + spun * Mathf.Rad2Deg);
            for (int i = 0; i < Voices; i++)
                voices[i].Arm.Reach = Forge.Polar(i * Place, Mathf.Lerp(3.2f, 5.75f + 0.05f * blaze * Mathf.Sin(t * 27f + i * 2f), up), -0.1f * up);
            crown.localScale = Vector3.one * Mathf.Max(0.02f, up);
            float flick = 0.92f + 0.08f * Mathf.Sin(Time.time * 17f);
            fire.SetColor("_BaseColor", Color.Lerp(Song, Color.white, 0.5f * blaze) * ((0.35f + 2.4f * blaze) * up * flick));
            Signals.Tint(sun, Color.Lerp(Song, Color.white, 0.4f * blaze) * ((0.12f + 0.5f * blaze) * up * flick));

            leafed = Mathf.MoveTowards(leafed, CoreOpen || dying ? 1f : 0f, dt * 2.5f);
            for (int k = 0; k < Voices; k++) shutters[k].Aim = -108f * leafed - (leafed > 0f ? 3f * Mathf.Sin(t * 6f + k) : 0f);
            Signals.Tint(glow, new Color(1f, 0.95f, 0.85f) * (dying ? 0.15f : 0.1f + 0.75f * leafed));
            nave.localPosition = P(0f, 0f, 0.6f * up);

            for (int n = 0; n < 2; n++) beat[n] = Mathf.MoveTowards(beat[n], 0f, dt * 1.7f);
            PoseHands(dt, dying);
            for (int i = 0; i < Voices; i++) PoseVoice(i, dt, dying);
        }

        /// <summary>Where each hand is held: crossed over the core, out on its side to sing, or up between you and the light.</summary>
        void PoseHands(float dt, bool dying)
        {
            bool dark = eclipse != null && !eclipse.Dead && !eclipse.Over;
            for (int n = 0; n < 2; n++)
            {
                float s = Side(n), b = Tunnel.EaseInOut(beat[n]);
                lifted[n] = Mathf.MoveTowards(lifted[n], dark && !dying ? 1f : 0f, dt * 1.3f);
                Vector3 folded = P(-s * 0.35f, 0.25f - 0.5f * n + 0.08f * Mathf.Sin(FightTime * 1.2f), -2.9f - 0.35f * n);
                Vector3 sings = P(s * (4.6f + 0.6f * b), 2.4f + 1.8f * b, -3.6f - 0.9f * b);
                Vector3 to = CoreOpen ? P(s * 5.2f, -1.4f, -2.6f) : singing[n] || beat[n] > 0f ? sings : folded;
                if (stilled[n]) to = P(s * 4.4f, -2.9f, -0.6f);
                if (dying) to = P(s * 3.6f, -3f, -0.4f);
                if (lifted[n] > 0f && eclipse != null)
                {
                    float a = eclipse.Angle(n);
                    to = Vector3.Lerp(to, P(Mathf.Cos(a), Mathf.Sin(a), 0f) * 4.9f + Elbow(n) * 0.35f + P(0f, 0f, -2.4f), Tunnel.EaseInOut(lifted[n]));
                }
                reach[n] = reach[n] == Vector3.zero ? to : Vector3.Lerp(reach[n], to, 1f - Mathf.Exp(-dt * 6f));
            }
        }

        void PoseVoice(int i, float dt, bool dying)
        {
            Voice v = voices[i];
            v.Bow.Tick(dt);
            var limb = (Limb)at[i];
            float t = FightTime, breath = 0.07f * Mathf.Sin(t * 1.1f + at[i]), fall = 0f;
            Vector3 to; Quaternion turned;
            int n = limb == Limb.RightFore || limb == Limb.RightUpper || limb == Limb.RightRobe ? 0 : 1;
            float s = Side(n);
            switch (limb)
            {
                case Limb.Head:
                    to = P(0f, 4.55f + breath, -0.5f);
                    turned = Quaternion.Euler(-9f - 5f * Mathf.Sin(t * 0.7f) - (dying ? 22f : 0f), 6f * Mathf.Sin(t * 0.43f), 0f);
                    break;
                case Limb.RightUpper: case Limb.LeftUpper:
                {
                    // From the shoulder down to the elbow, bow at the neck.
                    Vector3 neck = P(s * 1.15f, 4f + breath, 0f), line = neck - Elbow(n);
                    to = Vector3.Lerp(Elbow(n), neck, 0.52f);
                    turned = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, line), line);
                    break;
                }
                case Limb.RightFore: case Limb.LeftFore:
                {
                    Vector3 line = reach[n] - Elbow(n);
                    if (line.sqrMagnitude < 0.01f) line = Vector3.up;
                    to = Elbow(n) + line.normalized * Mathf.Clamp(line.magnitude - 1.9f, 1.3f, 2.6f);
                    // Its bow is the hand, and the open side of its cowl the palm.
                    turned = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward + 0.3f * Vector3.up, line), line);
                    break;
                }
                case Limb.Robe:
                    to = P(0f, -2.9f - breath, 0.5f);
                    turned = Quaternion.Euler(6f + 3f * Mathf.Sin(t * 0.8f), 0f, 0f);
                    break;
                default:
                    to = P(s * 1.75f, -2.2f - breath, 0.9f);
                    turned = Quaternion.Euler(4f + 3f * Mathf.Sin(t * 0.8f + s), s * -14f, s * 11f);
                    break;
            }
            if (v.Out && dying) { fall = 1f; turned *= Quaternion.Euler(-20f, 0f, 8f * Mathf.Sin(i * 2.4f)); }
            float u = seated[i], e = u < 0.8f ? 1.06f * Tunnel.EaseInOut(u / 0.8f) : 1.06f - 0.06f * Tunnel.EaseInOut((u - 0.8f) / 0.2f);
            // Out and toward you first, so that they pass in front of the core and not through it.
            Vector3 now = Vector3.LerpUnclamped(fromAt[i], to, e) + (fromAt[i].normalized * 1.6f + P(0f, 0f, -2.4f)) * Mathf.Sin(Mathf.PI * Tunnel.EaseInOut(u));
            v.T.localPosition = u >= 1f ? Vector3.Lerp(v.T.localPosition, now + P(0f, -0.3f * fall, 0f), 1f - Mathf.Exp(-dt * 14f)) : now;
            v.T.localRotation = u >= 1f ? Quaternion.Slerp(v.T.localRotation, turned, 1f - Mathf.Exp(-dt * 10f)) : Quaternion.SlerpUnclamped(fromTurn[i], turned, e);

            bool hand = limb == Limb.RightFore || limb == Limb.LeftFore, sings = hand && singing[n] && !stilled[n], dead = v.Out || hand && stilled[n];
            v.Lit = Mathf.MoveTowards(v.Lit, dead ? 0f : sings ? 1f : 0.25f + 0.5f * blaze, dt * 2.5f);
            if (!v.Cowl.Limp)
            {
                v.Cowl.Aim = sings ? 84f : hand && lifted[n] > 0.4f ? 40f : limb == Limb.Head ? 6f : 0f;
                v.Chin.Aim = sings ? -30f : 0f;
            }
            // The robe's plates fan out round it; the sleeves' hang from the arm.
            for (int k = 0; k < 3; k++) v.Skirt[k].Aim = (at[i] >= (int)Limb.LeftRobe ? 14f : hand ? 22f * Mathf.Sin(t * 0.9f + k) : 4f) + 6f * Mathf.Sin(t * 1.4f + i + k * 0.8f);
            float flick = 0.9f + 0.1f * Mathf.Sin(Time.time * 19f + i);
            for (int k = 0; k < 3; k++) Signals.Tint(v.Seams[k], Song * (v.Lit * flick * 1.3f));
            Signals.Tint(v.Halo, Song * (flick * (v.Lit * (sings ? 0.7f : 0.25f) + held * (v.Out ? 0f : 0.9f))));
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen), Core);
            leading.Now = null;
            open = 0f; hushed = false; leafed = 1f;
            for (int i = 0; i < Voices; i++)
            {
                Voice v = voices[i];
                v.Lit = 0f;
                fromAt[i] = v.T.localPosition; fromTurn[i] = v.T.localRotation;
                at[i] = (PlaceOf(i) % Voices + Voices) % Voices;
            }
            // Every light in the ring goes out. Then one takes up the note, and the one across from it, and the dead ones with them.
            AudioHub.I.DuckMusic(true);
            var order = new List<int>();
            foreach (Limb l in new[] { Limb.Robe, Limb.RightRobe, Limb.LeftRobe, Limb.RightUpper, Limb.LeftUpper, Limb.RightFore, Limb.LeftFore, Limb.Head })
                for (int i = 0; i < Voices; i++) if (at[i] == (int)l) order.Add(i);
            var go = new Rehang();
            for (int k = 0; k < Voices; k++)
            {
                int i = order[k], m = k;
                go.At(0.35f + 0.09f * k, () =>
                {
                    Voice v = voices[i];
                    v.Silent = v.Out = false;
                    v.Cowl.Limp = v.Chin.Limp = false;
                    v.Lit = 1f;
                    v.Arm.Kick(P(0f, 0f, 4f));
                    AudioHub.I.Play(Sfx.Ping, 0.5f, 0.4f * Mathf.Pow(2f, new[] { 0, 3, 7, 8, 12, 15, 19, 24 }[m] / 12f));
                });
                go.At(1.9f + 0.16f * k, () =>
                {
                    Rehang.Clang(voices[i].T.position, Song, m == Voices - 1 ? 0.9f : 0.45f);
                    keel.Kick(P(0f, -0.5f, 0.6f), P(3f, 0f, (m % 2 * 2 - 1) * 5f));
                });
            }
            figure = true;
            go.At(2f, () => { crown.gameObject.SetActive(true); AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.4f); });
            go.At(3.35f, () =>
            {
                blazeTo = 1f; blaze = 1f;
                AudioHub.I.DuckMusic(false);
                Vfx.I.Warp(collar.position, Song, 4f);
                AudioHub.I.Play(Sfx.BigBoom, 1f, 0.45f);
                Juice.I.Shake(0.6f); Juice.I.Flash(Song, 0.3f); Juice.I.Aberrate(0.5f);
            });
            go.At(4.1f, () => blazeTo = 0.15f);
            yield return go.Run(t =>
            {
                for (int k = 0; k < Voices; k++) seated[order[k]] = Mathf.Clamp01((t - 0.85f - 0.16f * k) / 1.1f);
                halo = Mathf.Clamp01((t - 1.9f) / 1.3f);
            });
            for (int i = 0; i < Voices; i++) seated[i] = 1f;
            halo = 1f;
            for (int i = 0; i < Voices; i++)
            {
                int n = at[i] == (int)Limb.RightFore ? 0 : at[i] == (int)Limb.LeftFore ? 1 : -1;
                if (n < 0) continue;
                Ride(palms[n], voices[i].Throat);
                palms[n].T.gameObject.SetActive(true);
                palms[n].Targetable = true;
            }
            yield return Wait(0.3f);
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            yield return Dirge(Halved ? 7 : 6);
            yield return Wait(0.4f);
            yield return Shadow(Halved ? 5.4f : 4.6f);
            yield return Wait(0.6f);
        }

        /// <summary>One hand and then the other gives the beat, and at each a ring of song goes out with one place in it left silent, a step on from the last.
        /// A hand that has been stilled leaves a rest.</summary>
        IEnumerator Dirge(int notes)
        {
            Warn();
            float gap = PlayerReady ? G.Player.Angle : 0f, way = Random.value < 0.5f ? 1f : -1f;
            int[] tune = Random.value < 0.5f ? new[] { 1, 1, -1, 1, 1, -1, 1 } : new[] { 1, -1, -1, -1, 1, -1, -1 };
            for (int i = 0; i < notes; i++)
            {
                int n = i % 2;
                gap = Tunnel.Wrap(gap + way * tune[i % tune.Length] * (Halved ? 0.85f : 0.75f));
                singing[1 - n] = false;
                if (stilled[n]) { yield return Wait(0.7f); continue; }
                singing[n] = true;
                beat[n] = 1f;
                Wave(Song, 0.85f, 0.75f, 0.44f, gap);
                AudioHub.I.Play(Sfx.Ping, 0.6f, 0.45f * Mathf.Pow(2f, new[] { 0, 3, 5, 7, 8, 10, 12 }[i % 7] / 12f));
                yield return Wait(Halved ? 0.8f : 0.95f);
            }
            yield return Wait(1f);
            singing[0] = singing[1] = false;
        }

        /// <summary>It lifts its hands. Everything on the ring burns but what lies in the shadow of one.</summary>
        IEnumerator Shadow(float seconds)
        {
            AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.35f);
            float p = PlayerReady ? G.Player.Angle : 0f, right = Tunnel.Delta(0f, p), left = Tunnel.Delta(Mathf.PI, p);
            // Turned as near to you as its shoulders let it.
            float lean = Mathf.Clamp(Mathf.Abs(right) < Mathf.Abs(left) ? right : left, -0.6f, 0.6f);
            eclipse = Eclipse.Create(G.HazardRoot, collar, lean, (Random.value < 0.5f ? 1f : -1f) * (Halved ? 0.85f : 0.7f), Halved ? 1.55f : 1.3f, 0.5f, 1.75f, seconds, Song);
            G.AddHazard(eclipse);
            blazeTo = 0.5f;
            yield return Wait(1f);
            CoreOpen = true;
            yield return Wait(0.75f);
            blazeTo = blaze = 1f;
            keel.Kick(P(0f, 0f, -1.5f), P(-8f, 0f, 0f));
            yield return Wait(seconds);
            blazeTo = 0.15f;
            // The light sinks; the arms are slow to come down.
            yield return Wait(Halved ? 0.9f : 1.3f);
            CoreOpen = false;
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.4f);
            yield return Wait(0.5f);
        }

        void StillHand(int n)
        {
            stilled[n] = true;
            singing[n] = false;
            for (int i = 0; i < Voices; i++)
            {
                if (at[i] != (int)(n == 0 ? Limb.RightFore : Limb.LeftFore)) continue;
                Vfx.I.Fireball(voices[i].Throat.position, 1.6f, Song);
                voices[i].Cowl.Limp = voices[i].Chin.Limp = true;
                voices[i].Cowl.Droop = 70f; voices[i].Chin.Droop = -30f;
            }
            keel.Kick(P(-Side(n), 0.4f, 2f), P(6f, 0f, Side(n) * 12f));
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f);
            Juice.I.Shake(0.35f);
        }

        /// <summary>Two of the halo's rays are torn out of it.</summary>
        protected override void OnSecondHalved()
        {
            for (int i = 1; i < Voices; i += 4)
            {
                Transform t = voices[i].Arm.T;
                if (!t.IsChildOf(collar)) continue;
                Vfx.I.Fireball(t.position, 1.5f, Song);
                Bones.Shed(t, collar.TransformDirection(Forge.Polar(i * Place, 5f, 2f)), 2.4f);
            }
            keel.Kick(P(0f, 0.6f, 2f), P(8f, 0f, 14f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.4f);
        }
    }

    /// <summary>
    /// The light behind the Choir and the two shadows in it (RSG-T313): the beams show faint, with the dark lanes between them, before they burn;
    /// then the shadows swing slowly to and fro and all the rest of the ring is fire.
    /// </summary>
    public sealed class Eclipse : Standing
    {
        const int Beams = 72, Points = 3;
        float at, swing, pace, half;
        Transform sun;
        Skein rays;
        Color color;

        public static Eclipse Create(Transform parent, Transform sun, float at, float swing, float pace, float half, float warn, float hold, Color color)
        {
            Eclipse h = New<Eclipse>(parent, "Eclipse", warn, hold, false);
            h.sun = sun; h.at = at; h.swing = swing; h.pace = pace; h.half = half; h.color = color;
            h.rays = new Skein(h.transform, "Rays", Beams, Points);
            h.Draw(0f);
            return h;
        }

        public bool Over => Age >= LiveTo;
        float AngleAt(int n, float t)
        {
            // It gathers way only after the light has struck.
            float run = Mathf.Max(0f, t - WarnTime), ease = Mathf.Clamp01(run / 0.8f);
            return at + n * Mathf.PI + swing * ease * Mathf.Sin(run * pace);
        }
        public float Angle(int n) => AngleAt(n, Age);

        float Off(float angle, float t) => Mathf.Min(Mathf.Abs(Tunnel.Delta(AngleAt(0, t), angle)), Mathf.Abs(Tunnel.Delta(AngleAt(1, t), angle)));

        protected override bool Covers(Vector2 p, float hull, float t) => p.magnitude > 0.55f && Off(Mathf.Atan2(p.y, p.x), t) > half - hull;

        /// <summary>Fly with the shadow you are in, and not just out of the light.</summary>
        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - 1.2f || Age > LiveTo) return float.NaN;
            float a = AngleAt(0, Age + 0.1f), b = AngleAt(1, Age + 0.1f);
            return Tunnel.Wrap(Mathf.Abs(Tunnel.Delta(angle, a)) < Mathf.Abs(Tunnel.Delta(angle, b)) ? a : b);
        }

        protected override void Draw(float dt)
        {
            if (sun == null) return;
            float live = Mathf.Clamp01((Age - WarnTime) / 0.12f), fade = Mathf.Clamp01(Age * 1.6f) * (1f - Left01), dim = Mathf.Lerp(0.05f, 0.2f, Warned01);
            Vector3 c = sun.position;
            for (int k = 0; k < Beams; k++)
            {
                float a = k * Tunnel.TwoPi / Beams, off = Off(a, Age) - half, lit = Mathf.Clamp01(off / 0.05f + 0.5f), edge = Mathf.Exp(-off * off / 0.0081f);
                float bright = fade * lit * Mathf.Lerp(dim + 0.3f * edge, 0.75f + 0.12f * Mathf.Sin(Age * 23f + k * 1.7f) + 0.25f * edge, live);
                Vector3 far = Forge.Polar(a, 9.4f, -1.5f), near = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 4.2f;
                rays.Set(k, 0, near, 0.3f, color, bright * 0.7f);
                rays.Set(k, 1, Vector3.Lerp(near, far, 0.5f), 0.6f, color, bright * 0.8f);
                rays.Set(k, 2, far, Mathf.Lerp(0.35f, 1f, live), Color.Lerp(color, Color.white, 0.5f * live), bright);
            }
            rays.Lay(Mathf.Lerp(1.4f, 2.4f, live));
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.7f); Juice.I.Shake(0.3f); }
        protected override void OnDestroy() => rays?.Drop();
    }
}
