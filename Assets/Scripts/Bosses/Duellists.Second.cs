using System.Collections;
using UnityEngine;
using static StarGyre.Machining;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The duel is over and one of them has won it (RSG-T313). The red ship kicks off its clamp, flies through the pivot and breaks the boom; from the blue one it
    /// takes both blades and both engines, from the pivot the drive, and it is a ship with four crescents now and nobody to finish its strokes but
    /// itself: two cuts that close on you like shears, a pass through the ring, and its blades locked flat into a star that stands in the ring
    /// and turns a notch on every beat. After each blow it hangs bow down, and the drive on its back is bare. The blue engines were not made for
    /// it, and burn in the open whenever it flies about.
    /// </summary>
    public sealed partial class Duellists
    {
        const int Blades = 4;
        const float Hover = 14.5f, Notch = Mathf.PI * 0.25f;

        /// <summary>One crescent on the winner: its place round the hull, and the way it has come there.</summary>
        sealed class Crescent
        {
            public Skeleton.Hinge H;
            public float Phi, Hand, Seat;
            public Vector3 From;
            public Quaternion Was;
        }

        readonly Crescent[] blades = new Crescent[Blades];
        readonly Part[] engines = new Part[2];
        readonly Transform[] pods = new Transform[2], plumes = new Transform[2];
        readonly Vector3[] podFrom = new Vector3[2];
        readonly Quaternion[] podWas = new Quaternion[2];
        readonly float[] podSeat = new float[2];
        DuelStar star;
        Vector3 redAt, heartFrom;
        Quaternion redTurn = Quaternion.identity, heartWas;
        float heartSeatAt, flat, flatTo, bow, bowTo, folded, square, rollAt, rush, list;
        bool freed, cruising;

        public override bool HasSecond => true;
        protected override int SecondCore => 74;
        protected override float SecondUptime => 0.22f;

        Ship Winner => ships[1];
        Ship Loser => ships[0];

        /// <summary>The blue engines, in the loser until they are taken out of her.</summary>
        void BuildVictor()
        {
            Material blueHull = Skins.Of(Surface.Plate, new Color(0.1f, 0.17f, 0.34f), 1.9f, 0.08f);
            for (int k = 0; k < 2; k++)
            {
                float e = k * 2 - 1;
                pods[k] = Node(transform, "Blue engine seat");
                Part p = engines[k] = WeakPoint(k == 0 ? "Left blue engine" : "Right blue engine", 0f, 0.3f, 13, Blue, 0.5f, 0f, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                p.T.localScale = Vector3.one * Big;
                Works("VoidWhale_Parts_Thruster", 0.24f).Fill(0.66f, 0.66f, 1.9f).Put(p.T, P(0f, 0f, -0.3f));
                Bit(p.T, "Intake", Turned("duel blue intake", 16, 0.5f, 0.24f, 0.5f, 0.36f, 0.62f, 0.44f, 0.95f, 0.4f, 1f, 0.34f, 0.9f, 0.3f), steel);
                Bit(p.T, "Cowl", Foundry.Hull("duel blue cowl", Rib(-1f, 0.5f, 0.16f, 0.05f), Rib(0.4f, 0.6f, 0.22f, 0.06f), Rib(0.9f, 0.3f, 0.1f, 0.03f)), blueHull, P(0f, 0.36f, 0f));
                Bit(p.T, "Torn mount", Foundry.Rod("duel torn mount" + k, 5, 0.12f, 0.03f, P(0f, 0f, -0.1f), P(-e * 0.4f, 0.05f, 0f), P(-e * 0.8f, -0.12f, 0.25f)), steel);
                for (int n = 0; n < 3; n++) Lamp(p.T, Turned("duel blue ring" + n, 14, -0.03f, 0.07f + 0.09f * n, 0.05f, 0.09f + 0.09f * n, 0.05f, 0.14f + 0.09f * n, -0.03f, 0.13f + 0.09f * n), P(0f, 0f, 0.86f - 0.1f * n));
                Ride(p, pods[k]);
                plumes[k] = Exhaust.Make(pods[k], 0.34f, 3.4f, Blue, P(0f, 0f, -1.9f), Quaternion.identity);
            }
            for (int i = 0; i < Blades; i++)
            {
                // Its own two above, hers below; each hand of crescent on the side it was made for.
                Ship s = i < 2 ? Winner : Loser;
                int k = i % 2;
                blades[i] = new Crescent { H = s.Wings[k], Hand = k * 2 - 1, Phi = (i < 2 ? k == 1 ? 45f : 135f : k == 1 ? -45f : 225f) * Mathf.Deg2Rad, Seat = i < 2 ? 1f : 0f };
            }
        }

        protected override void PoseSecond(float dt)
        {
            for (int k = 0; k < 2; k++)
            {
                bool on = Form == 2 && podSeat[k] > 0f && engines[k].Alive;
                Show(engines[k].T, on);
                Show(pods[k], on);
            }
        }

        // ---------------------------------------------------------------- how it moves

        void PoseVictor(float dt)
        {
            Ship s = Winner;
            bool away = s.Flight != null && !s.Flight.Dead && !dying;
            flat = Mathf.MoveTowards(flat, flatTo, dt * 2.9f);
            bow = Mathf.MoveTowards(bow, bowTo, dt * 3.2f);
            folded = Mathf.MoveTowards(folded, away ? 1f : 0f, dt * 3.5f);
            rush = Mathf.MoveTowards(rush, away || cruising || Turning ? 1f : 0.25f, dt * 3f);
            s.Kick.Tick(Vector3.zero, 2.2f, 0.4f, dt);
            if (star != null && !star.Dead && !dying) rollAt = star.Angle(0.02f) - Notch;
            if (away) { s.T.position = s.Flight.Now; s.Aim = s.Flight.Facing; }
            else if (Turning || dying) { s.T.position = redAt + s.Aim * s.Kick.At; s.Aim = redTurn; }
            else
            {
                s.Flight = null;
                float t = FightTime;
                Vector3 bob = P(0.3f * Mathf.Sin(t * 0.9f), 0.25f * Mathf.Sin(t * 1.4f), 0f) * (1f - flat);
                s.T.position = CentrePos + bob + s.Aim * s.Kick.At;
                Vector3 mark = PlayerReady ? G.Player.Position : Vector3.zero;
                // Square on to the lane while its blades are flat; bow down, back to you, when it has overreached itself.
                Quaternion track = Quaternion.LookRotation(mark - s.T.position, Vector3.up) * Quaternion.Euler(74f * Tunnel.EaseInOut(bow), 0f, 9f * Mathf.Sin(t * 0.7f) + list);
                Quaternion level = Quaternion.AngleAxis(rollAt * Mathf.Rad2Deg, Vector3.forward) * Quaternion.LookRotation(Vector3.back, Vector3.up);
                s.Aim = Quaternion.Slerp(Quaternion.Slerp(s.Aim, track, 1f - Mathf.Exp(-dt * 6f)), level, square);
            }
            s.T.rotation = s.Aim;
            foreach (Crescent c in blades) PoseBlade(c);
            for (int k = 0; k < 2; k++)
            {
                if (podSeat[k] <= 0f) continue;
                float e = k * 2 - 1, u = Tunnel.EaseInOut(podSeat[k]);
                pods[k].localPosition = Vector3.Lerp(podFrom[k], P(e * 1.35f, -0.22f, -0.9f), u) + P(e * 1.6f, 0.4f, 0f) * Mathf.Sin(Mathf.PI * u);
                pods[k].localRotation = Quaternion.Slerp(podWas[k], Quaternion.Euler(0f, e * -4f, e * -18f), u);
                plumes[k].localScale = new Vector3(1f, 1f, (podSeat[k] >= 1f ? 0.3f + rush : 0.05f) * (0.9f + 0.2f * Mathf.PerlinNoise(Time.time * 11f, k * 5f)));
                engines[k].Targetable = engines[k].Alive && cruising && !Turning && !dying;
            }
            s.Plume.localScale = new Vector3(1f, 1f, 0.3f + 1.2f * rush);
            if (heartSeatAt > 0f)
            {
                float u = Tunnel.EaseInOut(heartSeatAt);
                heartSeat.localPosition = Vector3.Lerp(heartFrom, Vector3.zero, u) + Vector3.forward * (2.2f * Mathf.Sin(Mathf.PI * u));
                heartSeat.localRotation = Quaternion.Slerp(heartWas, Quaternion.identity, u) * Quaternion.Euler(0f, 0f, FightTime * 160f);
            }
        }

        /// <summary>
        /// Swept forward round the bow like the fingers of a hand; folded in two pairs, for the pass; or out flat, point to the rim, each following the last. Its
        /// joint goes on springing about whatever rest it is given.
        /// </summary>
        void PoseBlade(Crescent c)
        {
            if (c.H.T == null || !c.H.T.IsChildOf(Winner.T)) return;
            float side = Mathf.Cos(c.Phi) < 0f ? Mathf.PI : 0f, pair = side + Tunnel.Delta(side, c.Phi) * 0.24f, phi = Mathf.LerpAngle(c.Phi * Mathf.Rad2Deg, pair * Mathf.Rad2Deg, Tunnel.EaseInOut(folded)) * Mathf.Deg2Rad;
            float open = Tunnel.EaseInOut(flat);
            Vector3 way = Forge.Polar(phi, 1f);
            Quaternion swept = Quaternion.Euler(0f, 0f, phi * Mathf.Rad2Deg - (c.Hand < 0f ? 180f : 0f));
            Quaternion spoke = Quaternion.LookRotation(way, Vector3.forward * c.Hand) * Quaternion.Euler(0f, -25f * c.Hand, 0f);
            Vector3 at = Vector3.Lerp(way * 0.5f + Vector3.back * 0.7f, way * 0.95f + Vector3.forward * 0.25f, open);
            Quaternion turn = Quaternion.Slerp(swept, spoke, open);
            float size = Mathf.Lerp(1f, 1.2f, open);
            if (c.Seat < 1f)
            {
                float u = Tunnel.EaseInOut(c.Seat);
                at = Vector3.Lerp(c.From, at, u) + way * (2.4f * Mathf.Sin(Mathf.PI * u));
                turn = Quaternion.Slerp(c.Was, turn, u);
            }
            c.H.Aim = Turning ? 0f : 3f * Mathf.Sin(FightTime * 2.1f + c.Phi) * (1f - flat);
            c.H.T.localPosition = at;
            c.H.Rest = turn;
            c.H.T.localScale = Vector3.one * size;
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen), Core);
            foreach (Ship s in ships) { if (s.Flight != null && !s.Flight.Dead) s.Flight.Remove(); s.Flight = null; }
            stopped = true;
            Ship red = Winner, blue = Loser;
            // The beat goes out of it: the boom drags at its pivot, once each way, and sticks.
            for (int k = 0; k < 3; k++)
            {
                boom.Kick(k % 2 == 0 ? 240f : -200f);
                Effects.I.Sparks(boom.T.position + Vector3.back * 0.8f, Pivot, 8);
                AudioHub.I.Play(Sfx.Hit, 0.7f, 0.7f - 0.12f * k);
                Juice.I.Shake(0.15f);
                yield return Wait(0.2f);
            }
            // Red kicks off.
            Vector3 centre = CentrePos, start = red.T.position, side = (Vector3)((Vector2)(start - centre)).normalized, blueAt = blue.T.position;
            Quaternion began = red.Aim, blueTurn = blue.Aim;
            redAt = start; redTurn = began;
            freed = true;
            Become.Give(red.Clamp.position, Red, 1.3f);
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.7f);
            boom.Kick(red.Side * 220f);
            Vector3 wide = start + side * 3.4f + Vector3.Cross(Vector3.back, side) * 2.5f + Vector3.back * 2.5f, through = centre + Vector3.back * 1.6f, past = centre - side * 4.6f + Vector3.back * 2.2f + Vector3.up * 2f;
            Vector3 Path(float u) => u < 0.5f ? Quad(start, wide, wide * 0.4f + through * 0.6f, u * 2f) : Quad(wide * 0.4f + through * 0.6f, through, past, u * 2f - 1f);
            bool cut = false;
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / 1.15f;
                float u = Mathf.Clamp01(t * t * 0.45f + t * 0.55f);
                redAt = Path(u);
                Vector3 way = Path(Mathf.Min(1f, u + 0.02f)) - Path(u - 0.02f);
                if (way.sqrMagnitude > 1e-6f) redTurn = Quaternion.Slerp(redTurn, Quaternion.LookRotation(way, Quaternion.Euler(0f, 0f, 200f * u) * Vector3.up), 1f - Mathf.Exp(-Time.deltaTime * 9f));
                if (!cut && u > 0.72f)
                {
                    cut = true;
                    BreakBoom();
                }
                yield return null;
            }
            // It stands over the other, and takes what it wants.
            foreach (Crescent c in blades)
            {
                if (c.Seat >= 1f) continue;
                Effects.I.Burst(c.H.T.position, Blue, 1.2f, 10, false);
                c.H.T.SetParent(red.T, true);
                c.From = c.H.T.localPosition; c.Was = c.H.T.localRotation;
            }
            AudioHub.I.Play(Sfx.Hit, 1f, 0.5f);
            Juice.I.Shake(0.35f);
            for (int k = 0; k < 2; k++)
            {
                pods[k].SetParent(red.T, false);
                pods[k].position = blue.T.TransformPoint(P((k * 2 - 1) * 0.72f, 0f, -1.2f));
                pods[k].rotation = blue.T.rotation;
                podFrom[k] = pods[k].localPosition; podWas[k] = pods[k].localRotation;
                podSeat[k] = 0.001f;
            }
            heartSeat.SetParent(red.Seat, true);
            heartFrom = heartSeat.localPosition; heartWas = heartSeat.localRotation; heartSeatAt = 0.001f;
            Vector3 stood = redAt;
            Quaternion had = redTurn, face = Quaternion.LookRotation(Vector3.back, Vector3.up);
            bool gone = false;
            bool[] home = new bool[Blades];
            float z = CurrentZ;
            for (float t = 0f; t < 1.75f; t += Time.deltaTime)
            {
                CurrentZ = Mathf.Lerp(z, Hover, Tunnel.EaseInOut(t / 1.7f));
                redAt = Vector3.Lerp(stood, CentrePos, Tunnel.EaseInOut(t / 1.6f));
                redTurn = Quaternion.Slerp(had, face, Tunnel.EaseInOut(t / 1.1f));
                heartSeatAt = Mathf.Clamp(t / 0.95f, 0.001f, 1f);
                for (int k = 0; k < 2; k++) podSeat[k] = Mathf.Clamp((t - 0.35f - 0.15f * k) / 0.8f, 0.001f, 1f);
                for (int i = 2; i < Blades; i++)
                {
                    blades[i].Seat = Mathf.Clamp01((t - 0.5f - 0.22f * (i - 2)) / 0.85f);
                    if (blades[i].Seat < 1f || home[i]) continue;
                    home[i] = true;
                    Rehang.Clang(blades[i].H.T.position, i == 2 ? Blue : Red, 0.8f);
                    red.Kick.Kick(P(i == 2 ? 2f : -2f, 0f, -2f));
                }
                if (!gone)
                {
                    // What is left of her rolls over and goes.
                    float u = t / 0.7f;
                    blue.T.position = blueAt + P(0f, -0.8f * u, 1.5f * u * u);
                    blue.T.rotation = Quaternion.AngleAxis(70f * u * u, Vector3.forward + Vector3.right * 0.6f) * blueTurn;
                    if (Random.value < 0.4f) Vfx.I.Burn(blue.T.position + Random.insideUnitSphere, 1f, Random.value);
                    if (u >= 1f)
                    {
                        gone = true;
                        Vfx.I.Fireball(blue.T.position, 3f, Blue);
                        Breakup.I.Wreck(blue.T, blue.T.position, P(0f, -1f, 6f), 1.6f, 1.9f, 0.5f, 40);
                        blue.T.gameObject.SetActive(false);
                        AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.8f);
                        Juice.I.Shake(0.5f);
                    }
                }
                yield return null;
            }
            foreach (Crescent c in blades) c.Seat = 1f;
            podSeat[0] = podSeat[1] = heartSeatAt = 1f;
            frame.gameObject.SetActive(false);
            Body.Radius = 2.4f;
            BodyOut = 0f;
            // The salute: all four thrown open, held, and brought back to guard.
            flatTo = 1f;
            AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.6f);
            yield return Wait(0.35f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.2f);
            Vfx.I.Warp(red.T.position, Red, 3.4f);
            Juice.I.Flash(Red, 0.2f); Juice.I.Aberrate(0.4f); Juice.I.Shake(0.4f);
            yield return Wait(0.45f);
            flatTo = 0f;
            yield return Wait(0.35f);
        }

        static Vector3 Quad(Vector3 a, Vector3 b, Vector3 c, float u) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(b, c, u), u);

        /// <summary>Through the pivot: the boom goes one way, the wheel another, and the drive hangs loose in the middle.</summary>
        void BreakBoom()
        {
            Vector3 c = CentrePos;
            heartSeat.SetParent(transform, true);
            Vfx.I.Fireball(c, 3f, Pivot);
            Effects.I.Burst(c, Pivot, 2.6f, 22);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(0.7f); Juice.I.HitStop(0.08f); Juice.I.Flash(Pivot, 0.25f);
            Transform yoke = frame.Find("Yoke"), drive = frame.Find("Drive");
            Bones.Shed(pendulum.T, P(-1.5f, -3f, 4f));
            Bones.Shed(wheel, P(3.5f, 4f, 5f));
            Bones.Shed(boom.T, P(-1f, 1.5f, 6f), 2.8f);
            if (yoke != null) Bones.Shed(yoke, P(1f, -2f, 8f));
            if (drive != null) drive.gameObject.SetActive(false);
            foreach (Transform t in frame) t.gameObject.SetActive(false);       // what is left there is the yoke's own fire
        }

        // ---------------------------------------------------------------- what it does

        bool Bare { set { CoreOpen = value && !Turning; bowTo = value ? 1f : 0f; } }
        int Engines => (engines[0].Alive ? 1 : 0) + (engines[1].Alive ? 1 : 0);

        protected override IEnumerator SecondRound()
        {
            yield return Prowl(Halved ? 2.2f : 2.6f);
            for (int k = 0; k < (Halved ? 3 : 2); k++) yield return Shears();
            yield return Pass();
            yield return Star(Halved);
        }

        /// <summary>Round the lane on all its engines, shooting; the stolen ones burn in the open.</summary>
        IEnumerator Prowl(float seconds)
        {
            cruising = true;
            float way = Random.value < 0.5f ? 1f : -1f, at = PlayerReady ? G.Player.Angle : 0f;
            StartCoroutine(Fire(seconds));
            BodyAngle = BodyOut < 0.02f ? at : BodyAngle;
            yield return OrbitRim(way * (0.5f + 0.25f * Engines), seconds, 0.58f);
            cruising = false;
            yield return Glide(0.6f, BodyAngle, 0f, Hover);
        }

        IEnumerator Fire(float seconds)
        {
            for (float t = 0.5f; t < seconds; t += 0.9f)
            {
                yield return Wait(0.45f);
                StartCoroutine(Volley(Winner, PlayerReady ? G.Player.Angle : 0f, 1.05f));
                yield return Wait(0.45f);
            }
        }

        /// <summary>Red from one side and blue from the other, meeting where you were on the beat: out between them before they close, or through one with a roll.</summary>
        IEnumerator Shears()
        {
            Warn();
            float at = PlayerReady ? G.Player.Angle : 0f, lands = ToBeat(1f);
            const float hold = 1f, reach = 1.35f;
            var a = DuelCut.Create(G.HazardRoot, Winner.MuzzleL, at - reach, (reach - 0.05f) / hold, lands, hold, Red, 0.8f);
            var b = DuelCut.Create(G.HazardRoot, MuzzleOfBlue(), at + reach, -(reach - 0.05f) / hold, lands, hold, Blue, 1.05f);
            G.AddHazard(a);
            G.AddHazard(b);
            yield return Wait(lands);
            Winner.Kick.Kick(P(0f, 0f, -6f));
            yield return Wait(hold);
            Effects.I.Burst(Tunnel.Ring(at), Color.white, 1.3f, 12, false);
            AudioHub.I.Play(Sfx.Hit, 0.8f, 1.6f);
            yield return Overreached(Halved ? 1.25f : 1.5f);
        }

        /// <summary>The gun in the root of her right blade, wherever that is now.</summary>
        Transform MuzzleOfBlue() => Loser.MuzzleR != null && Loser.MuzzleR.IsChildOf(Winner.T) ? Loser.MuzzleR : Winner.MuzzleR;

        /// <summary>It hangs bow down with its drive toward you.</summary>
        IEnumerator Overreached(float seconds)
        {
            Bare = true;
            yield return Wait(seconds);
            Bare = false;
            yield return Wait(0.25f);
        }

        /// <summary>Through the ring on the beat, blades folded; with a stolen engine left it comes straight round and does it again.</summary>
        IEnumerator Pass()
        {
            int times = Halved && Engines > 0 ? 2 : 1;
            for (int k = 0; k < times; k++)
            {
                Warn();
                float lands = ToBeat(k == 0 ? 1.5f : 1.35f);
                Ship s = Winner;
                s.Flight = Lunge.Fly(G.HazardRoot, s.T.position, s.Aim, () => CentrePos, PlayerReady ? G.Player.Angle : 0f, lands, Red);
                G.AddHazard(s.Flight);
                Lunge mine = s.Flight;
                yield return Until(mine);
            }
            Winner.Kick.Kick(P(0f, 0f, 5f));
            yield return Overreached(Halved ? 1.6f : 2f);
        }

        /// <summary>It comes right up into the ring, throws its blades out flat to the rim, and steps round an eighth on every beat: step with it.</summary>
        IEnumerator Star(bool turnsBack)
        {
            Warn();
            float lands = ToBeat(1.75f), way = Random.value < 0.5f ? 1f : -1f, from = (PlayerReady ? G.Player.Angle : 0f) + Notch;
            int[] steps = turnsBack ? new[] { 1, 1, 1, 0, -1, -1, -1 } : new[] { 1, 1, 1, 1, 1 };
            star = DuelStar.Create(G.HazardRoot, from, way, steps, EscapeClock.Beat, lands, Red);
            G.AddHazard(star);
            yield return Glide(lands - 0.5f, BodyAngle, 0f, 0.4f);
            yield return Over(0.12f, e => square = e);
            // Its blades run out just before the beat they are deadly from.
            flatTo = 1f;
            yield return Wait(0.38f);
            Rehang.Clang(CentrePos, Red, 0.9f);
            DuelStar mine = star;
            int done = 0;
            while (mine != null && !mine.Dead && !mine.Over)
            {
                if (mine.Taken != done)
                {
                    done = mine.Taken;
                    bool rest = done <= steps.Length && steps[done - 1] == 0;
                    AudioHub.I.Play(rest ? Sfx.Warning : Sfx.Hit, 0.8f, rest ? 1.2f : 0.5f);
                    if (!rest) Juice.I.Shake(0.2f);
                }
                yield return null;
            }
            flatTo = 0f;
            yield return Wait(0.3f);
            yield return Over(0.25f, e => square = 1f - e);
            star = null;
            yield return Glide(0.8f, BodyAngle, 0f, Hover);
            yield return Overreached(Halved ? 2.1f : 2.5f);
        }

        void EngineGone(Part p)
        {
            int k = p == engines[0] ? 0 : 1;
            float e = k * 2 - 1;
            pods[k].gameObject.SetActive(false);
            Winner.Kick.Kick(P(-e * 5f, 2f, -4f));
            list += e * 13f;
            Bones.Jolt(0.8f);
        }

        /// <summary>One of her blades has never sat right on it; it goes, point first.</summary>
        protected override void OnSecondHalved()
        {
            Become.Give(Winner.T.position, Red, 1.8f);
            Winner.Kick.Kick(P(3f, 0f, -7f));
            list -= 6f;
            Bones.Jolt(1f);
        }

        /// <summary>It tries the star once more. The stolen engines run away with it, round and round, and the blades go off it one after another.</summary>
        IEnumerator DieVictor()
        {
            if (star != null && !star.Dead) star.Remove();
            if (Winner.Flight != null && !Winner.Flight.Dead) Winner.Flight.Remove();
            Winner.Flight = null;
            redAt = Winner.T.position; redTurn = Winner.Aim;
            flatTo = 1f; bowTo = 0f; rush = 1f;
            Vector3 from = redAt;
            Quaternion was = redTurn;
            float turn = 0f;
            int off = 0;
            for (float t = 0f; t < 2.3f; t += Time.deltaTime)
            {
                float u = t / 2.3f;
                turn += Time.deltaTime * Mathf.Lerp(60f, 1050f, u * u);
                redAt = Vector3.Lerp(from, P(0f, 0f, Z), Tunnel.EaseInOut(u * 1.3f)) + (Vector3)Forge.Polar(turn * 0.01f, 1.1f * u);
                redTurn = Quaternion.AngleAxis(turn, Vector3.forward) * Quaternion.Slerp(was, Quaternion.LookRotation(Vector3.back, Vector3.up), Tunnel.EaseInOut(u * 2.5f));
                if (off < Blades && u > 0.42f + 0.14f * off)
                {
                    Transform b = blades[3 - off].H.T;
                    off++;
                    Vector3 way = (b.position - redAt).normalized;
                    Become.Give(b.position, off <= 2 ? Blue : Red, 1.3f);
                    Bones.Shed(b, way * 9f + Vector3.Cross(Vector3.forward, way) * 7f + Vector3.forward * 3f, 2.4f);
                }
                if (Random.value < 0.4f) Vfx.I.Burn(redAt + Random.insideUnitSphere * 1.6f, 1.2f, Random.value);
                yield return null;
            }
            Vfx.I.Fireball(redAt, 4.4f, Red);
            Effects.I.Burst(redAt, Red, 3f, 24);
            Blast(5.5f);
        }
    }

    /// <summary>
    /// The four blades of the last Duellist standing flat in the ring (RSG-T313), square to each other, that go an eighth of the way round on every beat and stand still
    /// between. Solid from the hull to outside the ring: keep in the quarter you are in, and step when it steps. The boss draws the blades where this says.
    /// </summary>
    public sealed class DuelStar : Standing
    {
        const int Spokes = 4;
        const float Go = 0.38f, Inner = 4.2f, Outer = 10.2f, Side = 0.85f, Step = Mathf.PI * 0.25f;
        float from, way, beat;
        int[] steps;
        readonly MeshRenderer[] marks = new MeshRenderer[Spokes];

        public static DuelStar Create(Transform parent, float from, float way, int[] steps, float beat, float lands, Color color)
        {
            DuelStar s = New<DuelStar>(parent, "Duel Star", lands, beat * (steps.Length + 1) - 0.1f, true);
            s.from = from; s.way = way; s.steps = (int[])steps.Clone(); s.beat = beat;
            for (int i = 0; i < Spokes; i++) s.marks[i] = Mark(s.transform, from + i * Mathf.PI * 0.5f, Side / Tunnel.RingRadius);
            return s;
        }

        /// <summary>How many beats have gone since it landed.</summary>
        public int Taken => Mathf.Clamp(Mathf.FloorToInt((Age - WarnTime) / beat), 0, steps.Length);
        public bool Over => Dead || Age >= LiveTo;

        float AngleAt(float at)
        {
            float t = Mathf.Max(0f, at - WarnTime) / beat, sum = 0f;
            for (int k = 0; k < steps.Length; k++) sum += steps[k] * Tunnel.EaseInOut((t - k - 1f) * beat / Go);
            return from + way * Step * sum;
        }
        public float Angle(float ahead) => AngleAt(Age + ahead);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            p *= Tunnel.RingRadius; hull *= Tunnel.RingRadius;
            // The hull itself fills the middle: no roll goes through.
            if (p.magnitude < Inner) return true;
            float a = AngleAt(at);
            for (int i = 0; i < Spokes; i++)
            {
                float b = a + i * Mathf.PI * 0.5f, c = Mathf.Cos(b), n = Mathf.Sin(b), x = p.x * c + p.y * n, y = p.y * c - p.x * n;
                if (x > 0f && x < Outer + hull && Mathf.Abs(y) < Side + hull) return true;
            }
            return false;
        }

        /// <summary>The middle of the quarter it is in, as that steps round.</summary>
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float a = AngleAt(Age) + Step, near = a + Mathf.Round(Tunnel.Delta(a, angle) / (Mathf.PI * 0.5f)) * Mathf.PI * 0.5f;
            return Tunnel.Wrap(near + AngleAt(Age + 0.12f) - AngleAt(Age));
        }

        protected override void Draw(float dt)
        {
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
        }
        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f); Juice.I.Shake(0.35f); }
    }
}
