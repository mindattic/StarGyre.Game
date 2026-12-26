using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The Hexarch with its blades back (RSG-T313). The six fans that were shot off come up out of the dark, seat themselves on their stumps and
    /// shut forward together, mirrors inward, round a crystal that grows out of the lens: one long prism, with the hull behind it end on. It catches one of
    /// the hall's shafts of light and lets it out as six coloured beams, and leans to bend them: they close up on one side and spread on the
    /// other, so the room is wherever it is leaning. Only while there is light in it are the blades apart, and the crystal and the seats of the blades bare.
    /// </summary>
    public sealed partial class Hexarch
    {
        /// <summary>How far a blade stands off its arm when the prism is shut, and when it is letting light out.</summary>
        const float Closed = 60f, Apart = 6f, Bent = 0.55f;
        static readonly Color[] Spectrum =
        {
            new Color(0.62f, 0.12f, 1f), new Color(0.16f, 0.3f, 1f), new Color(0.05f, 0.8f, 1f),
            new Color(0.1f, 0.95f, 0.3f), new Color(1f, 0.62f, 0.08f), new Color(1f, 0.16f, 0.12f)
        };

        readonly Part[] seats = new Part[Count];
        readonly Skeleton.Spring[] leaf = new Skeleton.Spring[Count];
        readonly bool[] seated = new bool[Count];
        Transform crystal, collet, yoke;
        MeshRenderer crystalFace, gleam;
        SoftBeam shaft;
        PrismRays rays;
        float lit, litTo, grown, leanAt;
        Skeleton.Spring leanHow;
        bool apart;

        public override bool HasSecond => true;
        protected override int SecondCore => 52;
        protected override float SecondUptime => 0.46f;

        bool AnySeat => Array.Exists(seats, p => p.Alive);
        /// <summary>Where the light leaves the crystal on wing i's side.</summary>
        Vector3 Face(int i) => ship.TransformPoint(Forge.Polar((wings[i].Round.At) * Mathf.Deg2Rad, 1.15f, -3.2f));
        Vector3 Tip => crystal.TransformPoint(P(0f, 0f, -4.4f));

        void BuildSecond()
        {
            yoke = ship.Find("Yoke");
            crystal = Joint(Core.T, "Crystal", Vector3.zero);
            crystalFace = Bit(crystal, "Body", Turned("hex crystal", 6, -4.6f, 0f, -4.1f, 0.42f, -3.7f, 0.62f, -2f, 1.24f, -1.7f, 1.28f, -0.5f, 1.12f, 0f, 0.8f, 0.2f, 0f), glass).GetComponent<MeshRenderer>();
            // Its edges are bound in steel, as a cut stone is held.
            collet = Joint(crystal, "Collet", Vector3.zero);
            for (int k = 0; k < Count; k++)
            {
                float a = k * Step;
                Bit(collet, "Claw", Foundry.Rod("hex collet" + k, 5, 0.09f, 0.03f, Forge.Polar(a, 1.02f, 0.05f), Forge.Polar(a, 1.17f, -0.5f), Forge.Polar(a, 1.33f, -1.7f), Forge.Polar(a, 1.27f, -2.1f), Forge.Polar(a, 0.98f, -2.9f)), steel);
            }
            Bit(collet, "Ring", Turned("hex collet ring", 6, -0.62f, 1.1f, -0.66f, 1.26f, -0.42f, 1.28f, -0.4f, 1.08f), bone);
            Kitbash.Join(collet);
            gleam = Signals.Light(NewNode("Gleam"), "Gleam", Look.HaloCard);
            shaft = new SoftBeam(NewNode("Shaft"), new Color(0.85f, 0.88f, 1f), 4);
            for (int i = 0; i < Count; i++)
            {
                Part p = seats[i] = WeakPoint("Blade seat " + (i + 1), i * Step, 0.3f, 8, Clear, 1f, 0f, 1.2f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, Joint(wings[i].Root.T, "Blade seat", P(Upper + 0.12f, 0f, 0.52f)));
                p.T.localScale = Vector3.one * Size;
                Bit(p.T, "Shoe", Foundry.Hull("hex blade shoe", Rib(-0.55f, 0.5f, 0.3f, 0.08f), Rib(0f, 0.78f, 0.42f, 0.1f), Rib(0.55f, 0.5f, 0.3f, 0.08f)), bone, P(0f, 0f, -0.18f), P(90f, 0f, 0f));
                for (int k = -1; k <= 1; k++) Lamp(p.T, MeshKit.Octa(0.2f, 0.2f, 0.24f), P(0f, k * 0.36f, 0.12f));
            }
        }

        // ---------------------------------------------------------------- the change

        /// <summary>The hub breaks out of its yoke and the hull swings in behind it; the blades come home two and two; the crystal grows; the prism shuts; and light finds it.</summary>
        protected override IEnumerator Metamorphosis()
        {
            // The lens had no lock and gets none: CoreOpen is all that shuts it.
            Unguard(Core);
            Guard(new When(p => lit > 0.5f), seats);
            beams = null; vanes = null; rays = null;
            edge = apart = false;
            lit = litTo = 0f;
            Ease();
            formTo = 1f;
            keel.Shift = Vector3.zero;
            foreach (Skeleton.Hinge h in dogs) h.Limp = false;
            foreach (Skeleton.Hinge h in iris) h.Limp = false;
            foreach (Wing w in wings)
            {
                // One not yet shot off has to come off first: its joints would fight what is to be done with it.
                if (w.Elbow.T.IsChildOf(w.Root.T)) Bones.Shed(w.Elbow.T, Forge.Polar(w.Round.At * Mathf.Deg2Rad, 6f, 4f));
                w.ElbowRam.gameObject.SetActive(false);
            }
            Become.Give(lens.position + Vector3.back * 2f, Clear, 2f);
            StartCoroutine(Glide(1.6f, BodyAngle, 0f, Z));
            keel.Kick(P(0f, 0f, -4f), P(12f, -16f, 20f));
            yield return Wait(0.3f);
            if (yoke != null) Bones.Shed(yoke, P(-2f, -5f, 7f), 2.4f);
            Become.Give(ship.TransformPoint(P(-1.6f, -0.6f, 1.8f)), Beam, 1.8f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.6f);

            // The stumps lift and point ahead, and the hull comes round behind them.
            foreach (Wing w in wings) { w.Root.Limp = false; w.Root.Kick(90f); }
            var move = new Rehang().Take(stern, ship, P(0f, 0.5f, 2.1f), Quaternion.LookRotation(P(0.03f, 0.26f, 0.96f), P(0f, 0.96f, -0.26f)), 0f, 2.1f, P(-1.5f, -1f, 3f));
            int[] order = { 0, 3, 1, 4, 2, 5 };
            for (int n = 0; n < Count; n++)
            {
                Wing w = wings[order[n]];
                float start = 0.35f + 0.24f * n, side = w.I * Step;
                Transform fan = w.Elbow.T;
                move.At(start - 0.02f, () =>
                {
                    // Out from behind the ship, where they could not be seen.
                    fan.SetParent(transform, true);
                    fan.gameObject.SetActive(true);
                    fan.SetPositionAndRotation(Forge.Polar(side, 2f, CurrentZ + 32f), Random.rotation);
                    w.Fan.localRotation = Quaternion.identity;
                    for (int j = 0; j < Blades; j++) if (w.Blade[j].T != null) w.Blade[j].T.localRotation = Quaternion.identity;
                });
                move.Take(fan, w.Root.T, P(Upper, 0f, 0f), Quaternion.Euler(0f, Apart, 0f), start, 1.05f, P(4.5f, 0f, 2f), 1f, () =>
                {
                    seated[w.I] = true;
                    leaf[w.I] = new Skeleton.Spring { At = Apart, Speed = -140f };
                    w.ElbowRam.gameObject.SetActive(true);
                    Rehang.Clang(w.Root.T.TransformPoint(P(Upper, 0f, 0f)), Clear, 0.55f);
                    AudioHub.I.Play(Sfx.Ping, 0.5f, 0.6f + 0.08f * w.I);
                    keel.Kick(Forge.Polar(side, -1.6f), Vector3.zero);
                });
            }
            move.At(1.5f, () => { Show(crystal, true); crystal.localScale = P(0.6f, 0.6f, 0.02f); AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.5f); });
            yield return move.Run(t => { if (t > 1.52f) Grow(Become.Heavy(t, 1.52f, 2.7f)); });
            Grow(1f);
            yield return Wait(0.12f);
            // All six at once.
            apart = false;
            for (int i = 0; i < Count; i++) { seated[i] = true; leaf[i].Speed += 160f; }
            shutting = true;
            yield return Wait(0.3f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.9f);
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.5f);
            Juice.I.Shake(0.45f);
            for (int i = 0; i < Count; i++) { Effects.I.Sparks(Face(i), Clear, 5); seats[i].T.localScale = Vector3.one * 0.03f; Show(seats[i].T, true); }
            litTo = 0.5f;
            yield return Become.Over(0.6f, t => { foreach (Part p in seats) p.T.localScale = Vector3.one * (Size * Mathf.Max(0.03f, Become.Heavy(t, 0f, 0.8f))); });
            litTo = 0f;
            foreach (Part p in seats) p.Targetable = true;
        }

        bool shutting;

        void Grow(float to)
        {
            grown = to;
            crystal.localScale = P(Mathf.Lerp(0.6f, 1f, to), Mathf.Lerp(0.6f, 1f, to), Mathf.Max(0.02f, to));
        }

        // ---------------------------------------------------------------- how it moves

        protected override void PoseSecond(float dt)
        {
            if (Form == 1)
            {
                Show(crystal, false);
                Show(gleam.transform.parent, false);
                Show(ShaftNode, false);
                foreach (Part p in seats) Show(p.T, false);
                return;
            }
            bool fights = State == St.Fight, shining = rays != null && !rays.Dead && fights;
            if (shining) turn = rays.Base * Mathf.Rad2Deg;
            leanHow.Tick(shining ? rays.Bend01 : 0f, 0.9f, 0.7f, dt);
            if (shining && rays.Bend01 > 0f) leanAt = rays.Leans;
            Vector3 lean = Forge.Polar(leanAt, leanHow.At);
            if (fights)
            {
                // It leans toward the side it is spreading them on, and its front leans further than the ship does.
                keel.Lean = P(-lean.y * 7f, lean.x * 7f, 0f) + P(brace.Mix(0f, -5f, 4f), 0f, 0f);
                keel.Shift = P(Mathf.Sin(FightTime * 0.37f) * 0.2f, Mathf.Sin(FightTime * 0.29f) * 0.12f, cast.Mix(0f, 0.7f, -0.5f)) + lean * 0.5f;
                CoreOpen = !Turning && (lit > 0.5f || !AnySeat);
            }
            lens.localRotation = Quaternion.FromToRotation(Vector3.back, Vector3.back + (Vector3)(Vector2)lean * 0.13f);

            foreach (Wing w in wings)
            {
                int i = w.I;
                if (!w.Root.Limp) w.Root.Aim = 60f + cast.Mix(0f, -8f, 2f);
                if (!seated[i] || w.Elbow.T == null || !w.Elbow.T.IsChildOf(w.Root.T)) continue;
                leaf[i].Tick(apart || !shutting ? Apart + 4f * Mathf.Sin(FightTime * 1.6f - i) : Closed + cast.Mix(0f, -10f, 3f), 1.9f, 0.5f, dt);
                w.Elbow.T.localRotation = Quaternion.Euler(0f, Mathf.Clamp(leaf[i].At, -12f, Closed + 6f), 0f);
                float open = Mathf.Clamp01((Closed - leaf[i].At) / (Closed - Apart));
                for (int j = 0; j < Blades; j++)
                    if (w.Blade[j].T != null) w.Blade[j].T.localRotation = Quaternion.AngleAxis(Mathf.Lerp(j * 7f - 9f, j * 21f - 20f, open), Vector3.forward * w.Hand);
            }

            lit = Mathf.MoveTowards(lit, fights ? litTo : 0f, dt * (litTo > lit ? 2.4f : 3.4f));
            float flicker = 0.9f + 0.1f * Mathf.Sin(FightTime * 31f);
            if (crystalFace != null) Look.Fade(crystalFace, Color.Lerp(new Color(0.16f, 0.2f, 0.34f), new Color(0.8f, 0.95f, 1f), lit), Color.Lerp(new Color(0.01f, 0.03f, 0.06f), new Color(0.7f, 1f, 1.25f) * 1.5f, lit * flicker), 0.999f);
            Show(gleam.transform.parent, lit > 0.01f);
            Show(ShaftNode, lit > 0.01f);
            if (lit <= 0.01f) return;
            Vector3 heart = crystal.TransformPoint(P(0f, 0f, -2.2f));
            gleam.transform.SetPositionAndRotation(heart, Quaternion.identity);
            gleam.transform.localScale = Vector3.one * (7f * lit * flicker);
            Signals.Tint(gleam, new Color(0.45f, 0.8f, 1f) * (0.55f * lit));
            // It comes in over the ship's back, from the hall behind.
            shaft.Show(new Vector3(9f, 26f, CurrentZ + 52f), heart, heart, 0.42f, Mathf.Clamp01(lit), 0f, 1f);
        }

        Transform shaftNode;
        Transform ShaftNode => shaftNode != null ? shaftNode : shaftNode = transform.Find("Shaft");

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            bool late = Halved;
            formTo = 1f;
            yield return AimedBurst(() => { cast.Go(); return Tip; }, late ? 4 : 3, 0.2f, 15f);
            yield return Wait(0.5f);
            if (AnySeat) yield return Refract(late ? 5f : 4.2f);
            else yield return SpiralStream(late ? 26 : 20, 0.42f, 0.1f, 13f, () => Tip);
            yield return Shut();
            yield return PartLight(G.Player.Angle);
            if (late) { yield return Wait(0.35f); yield return PartLight(G.Player.Angle); }
            yield return Shut();
        }

        /// <summary>The light goes in: the blades stand apart, and the warning lines are already where it will come out.</summary>
        void Shine()
        {
            apart = true;
            litTo = 1f;
            brace.Go();
            Warn();
            AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.8f);
        }

        /// <summary>Six beams, even at first; then it leans, and they bunch on the far side from the lean and open out on the near one, and the lean goes round.</summary>
        IEnumerator Refract(float hold)
        {
            Shine();
            float at = G.Player.Angle, way = Random.value < 0.5f ? 1f : -1f;
            // It starts with you in the middle of a gap, and the lean on your side.
            float now = turn * Mathf.Deg2Rad, off = Tunnel.Delta(now, at - Step * 0.5f), from = now + off - Mathf.Round(off / Step) * Step;
            // The same six places, but wing 0's is the one nearest to where wing 0 is: nothing has far to go.
            turn = from * Mathf.Rad2Deg;
            float slow = way * 0.3f, round = way * (Halved ? 1f : 0.8f);
            rays = PrismRays.Create(G.HazardRoot, this, Count, 1.25f, hold, Spectrum, Face, i => seats[i].Alive);
            rays.Bent(from, slow, at, round, Bent);
            G.AddHazard(rays);
            yield return See(rays, 1.25f + hold + 1f);
        }

        /// <summary>One beam down on you from its point, that parts in two; and the halves go round the ring both ways, and stop short of meeting.</summary>
        IEnumerator PartLight(float at)
        {
            Shine();
            rays = PrismRays.Create(G.HazardRoot, this, 2, 1.15f, 1.95f, Halves, i => Tip, null);
            rays.Parting(at, turn * Mathf.Deg2Rad);
            G.AddHazard(rays);
            yield return See(rays, 4.5f);
        }

        static readonly Color[] Halves = { new Color(0.05f, 0.8f, 1f), new Color(0.62f, 0.12f, 1f) };

        /// <summary>It slams, and what light was left in it goes out as a crown of splinters with three ways through.</summary>
        IEnumerator Shut()
        {
            apart = false;
            litTo = 0f;
            cast.Go();
            yield return Wait(0.45f);
            float at = G.Player.Angle + (Random.value < 0.5f ? 0.9f : -0.9f);
            Wave(Clear, 0.8f, 0.6f, 0.42f, at, at + Tunnel.TwoPi / 3f, at - Tunnel.TwoPi / 3f);
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.7f);
            Juice.I.Shake(0.25f);
            yield return Wait(1.2f);
        }

        /// <summary>A blade goes with its seat, and the colour it let out with it.</summary>
        void SeatGone(Part p)
        {
            int i = Array.IndexOf(seats, p);
            if (i < 0) return;
            Wing w = wings[i];
            Vector3 away = Forge.Polar(w.Round.At * Mathf.Deg2Rad, 1f);
            w.ElbowRam.gameObject.SetActive(false);
            if (w.Elbow.T != null && w.Elbow.T.IsChildOf(w.Root.T)) Bones.Shed(w.Elbow.T, away * 7f + P(0f, 1f, 5f));
            w.Root.Limp = true;
            w.Root.Droop = -34f;
            Become.Give(Face(i), Spectrum[i], 1.6f);
            keel.Kick(-away * 2f, P(away.y * -20f, away.x * 20f, w.Hand * 20f));
            Bones.Jolt(0.8f);
        }

        protected override void OnSecondHalved()
        {
            Become.Give(ship.TransformPoint(P(1.4f, 1.2f, 0.4f)), Beam, 2f);
            keel.Kick(P(1f, 0f, 2f), P(8f, 0f, 30f));
            keel.Roll = 2.2f;
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
        }

        // ---------------------------------------------------------------- the end

        /// <summary>More light goes in than can come out: the blades are held apart, it runs up white, and the crystal bursts.</summary>
        IEnumerator Shattered()
        {
            apart = true;
            brace.Go();
            AudioHub.I.Play(Sfx.PowerUp, 0.9f, 0.4f);
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                lit = Mathf.Clamp01(0.2f + t);
                Juice.I.Shake(0.05f);
                if (Random.value < 8f * Time.deltaTime) Effects.I.Sparks(Face(Random.Range(0, Count)), Spectrum[Random.Range(0, Count)], 4);
                yield return null;
            }
            Become.Give(crystal.TransformPoint(P(0f, 0f, -2.2f)), Clear, 3.4f);
            Breakup.I.Wreck(crystal, crystal.position, new Vector3(0f, 0f, -2f), 2f, 1.8f, 0f, 26, 0.2f);
            Show(crystal, false);
            lit = 0f;
            AudioHub.I.Play(Sfx.BigBoom, 1f, 1.2f);
            Juice.I.Flash(Clear, 0.3f);
        }
    }

    /// <summary>
    /// Light out of the Hexarch's prism (RSG-T313): beams across the ring that keep no even spacing. Bent, they crowd together on one side and spread on
    /// the other, and the wide side goes round; parting, two of them start as one and go round both ways. Thin lines show where they will strike. A roll goes through.
    /// </summary>
    public sealed class PrismRays : Standing
    {
        const float Half = 0.075f, Ease = 0.8f, Apart = 0.13f, Short = 0.6f;
        Boss owner;
        int form, count;
        Func<int, Vector3> source;
        Func<int, bool> has;
        Color[] colors;
        SoftBeam[] beams;
        Transform[] nodes;
        float[] sorted;
        float from, rate, lean, leanRate, bend, body;
        bool parting;

        public static PrismRays Create(Transform parent, Boss owner, int count, float warn, float hold, Color[] colors, Func<int, Vector3> source, Func<int, bool> has)
        {
            PrismRays r = New<PrismRays>(parent, "Prism Rays", warn, hold, false);
            r.owner = owner; r.form = owner.Form; r.count = count; r.colors = colors; r.source = source; r.has = has;
            r.beams = new SoftBeam[count];
            r.sorted = new float[count];
            r.nodes = new Transform[count];
            for (int i = 0; i < count; i++) r.beams[i] = new SoftBeam(r.nodes[i] = Smith.Node(r.transform, "Ray", Vector3.zero), colors[i], 3);
            return r;
        }

        public void Bent(float from, float rate, float lean, float leanRate, float bend) { this.from = from; this.rate = rate; this.lean = lean; this.leanRate = leanRate; this.bend = bend; Draw(0f); }
        public void Parting(float at, float body) { parting = true; from = at; this.body = body; Draw(0f); }

        /// <summary>How long it has been running, slow to start.</summary>
        float Run(float at) { float run = Mathf.Clamp(at - WarnTime, 0f, Hold); return run < Ease ? run * run / (2f * Ease) : run - Ease * 0.5f; }
        float How(float at) => parting ? 0f : bend * Tunnel.EaseInOut((at - WarnTime + 0.3f) / 1.2f);

        float AngleAt(int i, float at)
        {
            if (parting) return from + (i == 0 ? -1f : 1f) * Mathf.Lerp(Apart, Mathf.PI - Short, Tunnel.EaseInOut((at - WarnTime) / (Hold - 0.15f)));
            float a = from + rate * Run(at) + i * Tunnel.TwoPi / count;
            return a + How(at) * Mathf.Sin(a - lean - leanRate * Run(at));
        }

        /// <summary>The way the ship under it faces, which way it leans, and how far.</summary>
        internal float Base => parting ? body : from + rate * Run(Age);
        internal float Leans => Tunnel.Wrap(lean + leanRate * Run(Age));
        internal float Bend01 => parting || bend <= 0f ? 0f : How(Age) / bend * (1f - Left01);
        bool There(int i) => has == null || has(i);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            if (r < 0.8f || r > 1.2f) return false;
            float a = Mathf.Atan2(p.y, p.x), wide = Half + Mathf.Atan(hull / r);
            for (int i = 0; i < count; i++) if (There(i) && Mathf.Abs(Tunnel.Delta(AngleAt(i, at), a)) < wide) return true;
            return false;
        }

        /// <summary>Well inside the nearest gap that is wide enough to stay in.</summary>
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            int n = 0;
            float soon = Mathf.Max(Age, WarnTime) + 0.25f, best = float.MaxValue, lane = float.NaN;
            for (int i = 0; i < count; i++) if (There(i)) sorted[n++] = Mathf.Repeat(AngleAt(i, soon), Tunnel.TwoPi);
            if (n < 2) return float.NaN;
            Array.Sort(sorted, 0, n);
            for (int i = 0; i < n; i++)
            {
                float a = sorted[i], wide = (i + 1 < n ? sorted[i + 1] : sorted[0] + Tunnel.TwoPi) - a;
                if (wide < 0.44f) continue;
                float mid = a + wide * 0.5f, room = Mathf.Max(0f, wide * 0.5f - 0.36f), to = mid + Mathf.Clamp(Tunnel.Delta(mid, angle), -room, room), d = Mathf.Abs(Tunnel.Delta(angle, to));
                if (d < best) { best = d; lane = Tunnel.Wrap(to); }
            }
            return lane;
        }

        protected override void Draw(float dt)
        {
            if (owner == null || owner.State != Boss.St.Fight || owner.Form != form) { Remove(); return; }       // no light without what bends it
            float power = Live ? 1f : Age < WarnTime ? 0f : 1f - Left01;
            for (int i = 0; i < count; i++)
            {
                if (!There(i)) { nodes[i].gameObject.SetActive(false); continue; }
                Vector3 a = source(i), to = Tunnel.Ring(AngleAt(i, Age));
                float wide = Age < WarnTime ? (Mathf.Repeat(Age * 8f, 1f) < 0.55f ? 0.1f : 0.04f) : 0.34f * Mathf.Max(0.1f, power);
                beams[i].Show(a, a + (to - a) * 1.3f, to, wide, power, Mathf.Lerp(0.35f, 1f, power), 1f);
                if (Live && UnityEngine.Random.value < dt * 10f) Effects.I.Sparks(to, colors[i], 1);
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.4f); Juice.I.Shake(0.3f); }
    }
}
