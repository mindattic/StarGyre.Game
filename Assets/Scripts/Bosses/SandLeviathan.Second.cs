using System.Collections;
using UnityEngine;
using static StarGyre.Graft;

namespace StarGyre
{
    /// <summary>
    /// The Burrower's second form (RSG-T313): it does not go down again. It runs out of its last leap, heaves up the pan in front of you and stands there on
    /// its own coil, the neck drawn back in a curve; the stub fins behind its head open out to a hood, and from there down its back the fused
    /// glass stands up in three rows. In the hood are three great lenses. While it lets light through them they throw burning places that wander the
    /// ring, and they can be broken. Then it strikes with its whole neck, over and over, at where you are; spent, it hangs its head
    /// with its gills open.
    /// </summary>
    public sealed partial class SandLeviathan
    {
        const int Hooded = 11, QuillFrom = 2, QuillTo = 17, Lenses = 3, Fixed = 9, Path = 14;
        readonly Skeleton.Hinge[] quills = new Skeleton.Hinge[(QuillTo - QuillFrom) * 3];
        readonly Part[] eyes = new Part[Lenses];
        readonly Transform[] seats = new Transform[Lenses];
        readonly Vector3[] stand = new Vector3[Path];
        Caustics light;
        LimbBlow strike;
        Vector3 headAt, recoil;
        float hood, risen, shaken;
        bool standing, spent;

        public override bool HasSecond => true;
        protected override int SecondCore => 90;
        protected override float SecondUptime => 0.26f;

        void BuildSecond()
        {
            Mesh quill = Foundry.Hull("levi quill", Rib(-0.2f, 0.5f, 0.14f, 0.05f), Rib(0.5f, 0.82f, 0.22f, 0.08f, 0.05f), Rib(1.5f, 0.66f, 0.16f, 0.06f, 0.1f), Rib(2.5f, 0.06f, 0.04f, 0.01f, 0.3f));
            for (int i = QuillFrom; i < QuillTo; i++)
                for (int k = 0; k < 3; k++)
                {
                    float a = Mathf.PI * 0.5f + (k - 1) * 0.72f, size = (k == 1 ? 1.15f : 0.85f) * (1f - 0.03f * (i - QuillFrom));
                    Transform t = Pivot(rings[i], "Quill", Around.At(a, GirthOf(i) * 1.02f, 0.2f), Quaternion.LookRotation(Vector3.back, Around.At(a, 1f)));
                    Bit(t, "Glass", quill, (i + k) % 3 == 0 ? deep : glass).localScale = Vector3.one * size;
                    quills[(i - QuillFrom) * 3 + k] = Bones.Bend(t, Vector3.left, -4f, 92f, 1.5f, 0.3f);
                }
            for (int k = 0; k < Lenses; k++)
            {
                // One to each side of the hood and one over it, on an arm of horn.
                Vector3 at = k == 0 ? P(4f, 0.9f, 0.4f) : k == 1 ? P(-4f, 0.9f, 0.4f) : P(0f, 4.3f, 0.2f);
                seats[k] = Pivot(rings[4], "Lens Seat", at, Quaternion.Euler(0f, 180f, 0f));
                Part p = eyes[k] = WeakPoint("Lens " + (k + 1), k == 0 ? 0f : k == 1 ? Mathf.PI : Mathf.PI * 0.5f, 0.42f, 26, Glint, 0.6f, 2f, 1.3f);
                p.Form = 2;
                p.Targetable = false;
                Lamp(p.T, Foundry.Lathe("levi lens", 18, new Vector2(-0.34f, 0f), new Vector2(-0.28f, 0.42f), new Vector2(-0.1f, 0.8f), new Vector2(0.1f, 0.96f), new Vector2(0.26f, 0.5f), new Vector2(0.3f, 0f)), Vector3.zero);
                Bit(p.T, "Rim", Foundry.Lathe("levi lens rim", 18, new Vector2(-0.16f, 0.98f), new Vector2(-0.24f, 1.12f), new Vector2(0.02f, 1.24f), new Vector2(0.24f, 1.12f), new Vector2(0.16f, 0.94f)), horn);
                for (int n = 0; n < 7; n++) Bit(p.T, "Glass", Foundry.Hull("levi lens claw", Rib(0f, 0.4f, 0.16f, 0.05f), Rib(0.5f, 0.34f, 0.14f, 0.05f), Rib(1.2f, 0.04f, 0.03f, 0.01f, 0.15f)), n % 2 == 0 ? glass : deep, Around.At(n * Tunnel.TwoPi / 7f, 1.12f), Quaternion.LookRotation(Around.At(n * Tunnel.TwoPi / 7f, 1f, -0.3f), Vector3.back).eulerAngles);
                Vector3 root = Quaternion.Inverse(seats[k].localRotation) * (at.normalized * 1.2f - at);
                Bit(p.T, "Arm", Foundry.Rod("levi lens arm" + k, 6, 0.32f, 0.12f, root, root * 0.55f + P(0f, 0.4f, 0.5f), root.normalized * 1.1f), flesh);
                Ride(p, seats[k]);
                Guard(new When(q => light != null && !light.Dead && !light.Over), p);
            }
        }

        // ---------------------------------------------------------------- how it stands

        /// <summary>Its coil lies on the pan and does not move; the neck goes from there by a high bend to wherever the head is.</summary>
        void Raise(float dt)
        {
            float t = FightTime;
            stand[0] = P(-9f, -70f, 32f); stand[1] = P(-8f, -21f, 27f); stand[2] = P(-3.5f, -17f, 20f); stand[3] = P(4f, -15.2f, 19.5f); stand[4] = P(7.4f, -13.6f, 26f);
            stand[5] = P(2.5f, -12f, 32f); stand[6] = P(-4.6f, -10.2f, 30.5f); stand[7] = P(-6f, -7.8f, 25f); stand[8] = P(-3f, -5f, 21.5f);
            Vector3 rest = P(1.5f * Mathf.Sin(t * 0.62f), 0.9f + 0.7f * Mathf.Sin(t * 0.9f), 13.6f);
            float down = 0f, set = 0f;
            Vector3 mark = rest;
            if (strike != null && !strike.Dead)
            {
                float a = strike.Angle();
                down = strike.Down; set = strike.Over ? 1f - Tunnel.EaseInOut(1f - down) : strike.Raised;
                recoil = Forge.Polar(a + Mathf.PI, 2.2f, 17.5f) + P(0f, 1.2f, 0f);
                mark = Vector3.Lerp(recoil, Forge.Polar(a, 9.4f, -1.4f), down);
            }
            else if (spent) rest = P(0.7f * Mathf.Sin(t * 0.8f), -0.4f, 13.4f);
            headAt = Vector3.Lerp(headAt, Vector3.Lerp(rest, mark, set), 1f - Mathf.Exp(-dt * (down > 0.01f ? 40f : 7f)));
            float far = Mathf.Clamp01((13f - headAt.z) / 14f);          // how much of the bend it has let out
            Vector3 lean = P(headAt.x, headAt.y, 0f) * 0.45f;
            stand[Fixed] = P(0.2f, -2.2f, 20.5f) + lean * (0.3f * far);
            stand[Fixed + 1] = Vector3.Lerp(P(0.8f, 3f, 22f), P(0f, 0.6f, 17f) + lean * 0.35f, far) + P(0.5f * Mathf.Sin(t * 0.8f + 1f), 0f, 0f);
            stand[Fixed + 2] = Vector3.Lerp(P(0.4f, 5f, 18.6f), P(0f, 0.8f, 11.5f) + lean * 0.6f, far) + P(0.8f * Mathf.Sin(t * 0.7f + 0.5f), 0.4f * Mathf.Sin(t), 0f);
            stand[Fixed + 3] = Vector3.Lerp(headAt + P(0f, 1.9f, 2.8f), headAt * 0.55f + P(0f, 0f, 4f), far);
            stand[Fixed + 4] = headAt;
            Lay(stand);
        }

        /// <summary>The fins behind the head stand straight out and breathe.</summary>
        float Hood(int i) => Mathf.Lerp(0f, 12f + 7f * Mathf.Sin(FightTime * 1.6f - i * 0.4f), hood);

        protected override void PoseSecond(float dt)
        {
            if (!standing)
            {
                foreach (Skeleton.Hinge q in quills) Show(q.T, false);
                foreach (Part p in eyes) Show(p.T, false);
                return;
            }
            bool dying = State == St.Dying;
            shaken = Mathf.MoveTowards(shaken, 0f, dt);
            if (!dying) { Raise(dt); gone = Mathf.Lerp(Nearest(stand[1], 0f), whole, risen); }
            for (int i = QuillFrom; i < QuillTo; i++)
                for (int k = 0; k < 3; k++)
                {
                    // They go up in a wave from the hood down, and rattle.
                    float up01 = Mathf.Clamp01(hood * 2.2f - (i - QuillFrom) * 0.08f), bristle = light != null && !light.Dead ? 1f : spent ? 0.35f : 0.75f;
                    quills[(i - QuillFrom) * 3 + k].Aim = up01 * (68f * bristle + 5f * Mathf.Sin(FightTime * 2f - i * 0.5f) + shaken * 9f * Mathf.Sin(Time.time * 47f + i * 2f));
                }
            for (int i = 2; i < Hooded; i++)
            {
                // Widest a third of the way down, like the hood of a snake.
                float u = (i - 2f) / (Hooded - 3f), wide = 1f + hood * 2.9f * Mathf.Sin(Mathf.PI * Mathf.Pow(u * 0.88f + 0.12f, 0.65f)) * (spent ? 0.75f : 1f);
                for (int s = 0; s < 2; s++) if (fins[i * 2 + s] != null) fins[i * 2 + s].T.localScale = new Vector3(wide, Mathf.Lerp(1f, 1.4f, hood), Mathf.Lerp(1f, 1.75f, hood));
            }
            for (int k = 0; k < Lenses; k++)
            {
                eyes[k].T.localScale = Vector3.one * Mathf.Max(0.02f, Tunnel.EaseInOut(hood * 1.6f - 0.3f * k));
                Show(eyes[k].T, eyes[k].Alive && hood > 0.05f && !dying);
            }
            if (!spent) for (int k = 0; k < gills.Length; k++) if (!gills[k].Limp) gills[k].Aim = -10f * hood;
            Around.Fade(backlight, Mathf.Lerp(28f, 0f, hood));
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen), Core);
            running = false; hanging.Hide();
            sway = 1f; gape = 1f; grind = 60f;
            if (lane != null && !lane.Dead) lane.Clear();
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.35f);
            // What is left of the leap: it runs out along its own length and goes under, bleeding light.
            float under = whole + Rings * Space - 32f;
            for (float t = 0f, pace = 12f; t < 1.5f && up && gone < under; t += Time.deltaTime)
            {
                pace = Mathf.MoveTowards(pace, 105f, Time.deltaTime * 150f);
                gone += pace * Time.deltaTime;
                if (Random.value < Time.deltaTime * 20f) Vfx.I.Burn(rings[Random.Range(0, 8)].position, 2f, 0.3f);
                yield return null;
            }
            up = false; sunk = 0f;
            Vector3 mouth = P(-8f, Ground, 27f);
            Burst(mouth, 1.2f);
            ridgeAt = P(-6f, Ground, 40f);
            // The pan heaves, and stops, and heaves.
            for (float t = 0f; t < 0.75f; t += Time.deltaTime)
            {
                ridgeAt = Vector3.Lerp(ridgeAt, P(-6f, Ground + 0.6f * Mathf.Sin(t * 13f), 26f), Time.deltaTime * 5f);
                Juice.I.Shake(0.03f + 0.05f * t);
                if (Random.value < Time.deltaTime * 40f) Effects.I.Sparkle(P(Random.Range(-10f, 6f), Ground + 1f, Random.Range(20f, 30f)), Grit, 5, 4f);
                yield return null;
            }
            foreach (Skeleton.Hinge q in quills) { q.T.gameObject.SetActive(true); q.Snap(0f); }
            hangAt = -100f; laneAt = 0f; sway = 0f;
            headAt = P(0f, 0.9f, 13.6f);
            up = standing = true; risen = 0f;
            Raise(0f);
            Burst(mouth, 2.4f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.4f);
            Juice.I.Shake(0.9f);
            // Up out of it, round on itself, and into the curve it will strike from.
            for (float t = 0f, said = 0f; t < 1.7f; t += Time.deltaTime)
            {
                risen = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 1.65f), 2.3f);
                said -= Time.deltaTime;
                if (said <= 0f) { said = 0.2f; Effects.I.Sparkle(head.position, Grit, 14, 5f); Effects.I.Debris(head.position, new Color(0.5f, 0.75f, 0.75f), 4, 2f); }
                yield return null;
            }
            risen = 1f;
            // It is still; then the hood.
            yield return Wait(0.22f);
            gape = 1f; grind = 800f; shaken = 1.2f;
            AudioHub.I.Play(Sfx.WallPass, 1f, 1.7f);
            yield return Over(0.75f, e => hood = e);
            Vfx.I.Warp(rings[4].position, Glint, 3.4f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 1.3f);
            Juice.I.Flash(Glint, 0.25f); Juice.I.Aberrate(0.8f); Juice.I.Shake(0.5f);
            yield return Wait(0.35f);
            gape = 0.4f; grind = 150f;
            foreach (Part p in eyes) p.Targetable = true;
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            yield return Burning();
            yield return Wait(0.5f);
            yield return Strikes(Halved ? 4 : 3);
            yield return Hang(Halved ? 3f : 3.5f);
            yield return Wait(0.4f);
        }

        int LensesLeft { get { int n = 0; foreach (Part p in eyes) if (p.Alive) n++; return n; } }

        /// <summary>Light goes through the lenses and lies on the ring in burning places that wander, some one way and some the other.</summary>
        IEnumerator Burning()
        {
            Warn();
            shaken = 0.8f;
            gape = 0.8f;
            int count = Mathf.Max(2, LensesLeft + 1);
            light = Caustics.Create(G.HazardRoot, G.Player.Angle + Mathf.PI / count, count, 1.4f, Halved ? 6.4f : 5.4f, Halved ? 1f : 0.8f, k =>
            {
                // Every one comes by a lens, while there is a lens to come by.
                for (int n = 0; n < Lenses; n++) { int at = (k + n) % Lenses; if (eyes[at].Alive) return seats[at].position; }
                return rings[3].position;
            }, Glint);
            G.AddHazard(light);
            if (Halved) { yield return Wait(2.4f); if (!light.Dead) Drag(Random.value < 0.5f ? 1.1f : -1.1f, 3f, Grit); }
            while (!light.Dead) yield return null;
            gape = 0.4f;
        }

        /// <summary>The neck goes back, and the whole head comes through the ring where you were.</summary>
        IEnumerator Strikes(int count)
        {
            for (int i = 0; i < count; i++)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.4f);
                shaken = 0.5f;
                gape = 0.9f; grind = 700f;
                strike = Blow(G.Player.Angle, 0f, 2.35f, 1f, 0.32f, 4.8f, 12f, 0f);
                yield return Wait(1f);
                gape = 0.1f;
                Effects.I.Sparkle(Tunnel.Ring(strike.Angle()), Glint, 12, 3f);
                yield return Wait(0.32f + (Halved ? 0.22f : 0.34f));
            }
            yield return Wait(0.35f);
        }

        IEnumerator Hang(float seconds)
        {
            spent = true;
            gape = 0.55f; grind = 110f;
            yield return Wait(seconds * 0.35f);
            yield return Spit(Halved ? 4 : 3);
            yield return Wait(Mathf.Max(0.2f, seconds * 0.65f - 0.32f * (Halved ? 5 : 4)));
            spent = false;
        }

        protected override void OnPartDestroyed(Part p)
        {
            shaken = 1.2f; sway = 1f;
            light?.Lose();
            Effects.I.Debris(PartPos(p), new Color(0.6f, 0.9f, 0.95f), 16, 2.2f);
            AudioHub.I.Play(Sfx.Hit, 0.9f, 1.7f);
        }

        /// <summary>A run of its raised glass goes, down one side.</summary>
        protected override void OnSecondHalved()
        {
            for (int i = 4; i < QuillTo; i += 2)
            {
                Skeleton.Hinge q = quills[(i - QuillFrom) * 3];
                Effects.I.Debris(q.T.position, new Color(0.5f, 0.88f, 0.9f), 6, 1.8f);
                Bones.Shed(q.T, rings[i].TransformDirection(P(5f, 3f, 0f)), 2f);
            }
            AudioHub.I.Play(Sfx.Boom, 0.8f, 1.6f);
        }

        /// <summary>For its end: the curve goes on from its head down into the sand, as it did in its first form.</summary>
        void LetDown()
        {
            spent = false;
            foreach (Part p in eyes) if (p.Alive) { Effects.I.Debris(PartPos(p), Glint, 8, 1.6f); p.T.gameObject.SetActive(false); }
            var on = new Vector3[Path + 3];
            stand.CopyTo(on, 0);
            on[Path] = headAt + P(-2f, -6f, -2.5f);
            if (on[Path].z < 8f) on[Path] = P(on[Path].x * 0.5f, Mathf.Min(-5f, headAt.y - 3f), 8f);
            on[Path + 1] = P(-5f, Ground, 16f);
            on[Path + 2] = P(-7f, Ground - 60f, 34f);
            Lay(on);
            gone = Nearest(headAt, whole * 0.3f);
        }
    }

    /// <summary>
    /// Light thrown on the ring by the Burrower's glass (RSG-T313): burning places joined to the lenses they come through, that wander round it, every other
    /// one the other way, so that they close and cross and part again. They hang faint and still first. A roll goes through.
    /// </summary>
    public sealed class Caustics : Standing
    {
        const int Points = 9;
        const float Half = 0.17f;
        float at, pace;
        int count, lost;
        System.Func<int, Vector3> from;
        Color color;
        SoftLine[] rays;
        Skein pools;
        readonly Vector3[] two = new Vector3[2];

        public static Caustics Create(Transform parent, float at, int count, float warn, float hold, float pace, System.Func<int, Vector3> from, Color color)
        {
            Caustics h = New<Caustics>(parent, "Burning Light", warn, hold, false);
            h.at = at; h.count = count; h.pace = pace; h.from = from; h.color = color;
            h.rays = new SoftLine[count];
            for (int i = 0; i < count; i++) h.rays[i] = new SoftLine(h.transform, "Ray", color, 2, false);
            h.pools = new Skein(h.transform, "Pools", count * 3, Points);
            h.Draw(0f);
            return h;
        }

        public bool Over => Age >= LiveTo;
        /// <summary>A lens has gone, and the light that came by it.</summary>
        public void Lose() { if (count - lost > 1) lost++; }

        float Place(int i, float t)
        {
            float run = Mathf.Max(0f, t - WarnTime), way = i % 2 == 0 ? 1f : -1f, ease = Mathf.Min(1f, run / 0.8f);
            return at + i * Tunnel.TwoPi / count + way * pace * (run - 0.4f * ease) + 0.3f * ease * Mathf.Sin(run * 1.25f + i * 1.7f);
        }

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            if (p.magnitude < 0.75f) return false;
            float a = Mathf.Atan2(p.y, p.x);
            for (int i = 0; i < count - lost; i++) if (Mathf.Abs(Tunnel.Delta(Place(i, t), a)) < Half + hull) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            float live = Mathf.Clamp01((Age - WarnTime) / 0.15f), fade = Mathf.Clamp01(Age * 2f) * (1f - Left01), near = Mathf.Lerp(0.12f, 0.3f, Warned01) * (Age < WarnTime && !Blink ? 0.5f : 1f);
            for (int i = 0; i < count; i++)
            {
                bool gone = i >= count - lost;
                float a = Place(i, Age), bright = gone ? 0f : fade * Mathf.Lerp(near, 1f, live), shimmer = 0.85f + 0.15f * Mathf.Sin(Age * 31f + i * 2f);
                two[0] = from(i); two[1] = Tunnel.Ring(a) * 1.02f;
                rays[i].Lay(two, 2, Mathf.Lerp(0.25f, 1.5f, live), Mathf.Lerp(0.06f, 0.3f, live), false, bright * shimmer * 0.8f);
                for (int s = 0; s < 3; s++)
                    for (int k = 0; k < Points; k++)
                    {
                        // Three bright curves lying across each other, as light through moving glass does.
                        float u = k / (Points - 1f), x = (u * 2f - 1f) * (Half + 0.02f), sway = 0.55f * Mathf.Sin(u * 5f + s * 2.1f + Age * (3f + s));
                        pools.Set(i * 3 + s, k, Forge.Polar(a + x, Tunnel.RingRadius + (s - 1) * 0.55f + sway * 0.5f), Mathf.Lerp(0.15f, s == 1 ? 1.5f : 0.6f, live), s == 1 ? color : Color.Lerp(color, Color.white, 0.7f), bright * shimmer * Mathf.Clamp01(Mathf.Min(u, 1f - u) * 6f + 0.15f));
                    }
            }
            pools.Lay(2.4f);
            if (Live && Random.value < dt * 20f) Effects.I.Sparks(Tunnel.Ring(Place(Random.Range(0, Mathf.Max(1, count - lost)), Age)), color, 1);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.4f, 2f); Juice.I.Shake(0.15f); }
        protected override void OnDestroy() { if (rays != null) foreach (SoftLine l in rays) l.Drop(); pools?.Drop(); }
    }
}
