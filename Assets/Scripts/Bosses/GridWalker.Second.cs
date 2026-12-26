using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Grid's second form (RSG-T313). The hulk it has lived on breaks off and rolls over under it; it comes down on the wreck, rears up on its four
    /// hind legs with its belly to you, and holds its forefeet out as the corners of a frame. Each forefoot has an emitter in its sole and draws one side
    /// of a grid, which comes down the lane; an emitter shot away draws no more. Then it lays the third dimension, lines along the lane that turn with
    /// the ring. Between nets it has to come down on all eight feet to charge, and the hub, which it has driven out through its own keel, is bare.
    /// </summary>
    public sealed partial class GridWalker
    {
        const int Emitters = 4;                 // the feet of its two front pairs
        const float Reared = 80f, Leaning = 57f;
        static readonly Vector3 Stood = new Vector3(0f, 0.55f, -0.7f), Sat = new Vector3(0f, -0.9f, -0.5f);
        // How the wreck lies under it, across the lane, and where: so that its middle, which is not the hulk's own, is below the walker.
        static readonly Quaternion Lying = Quaternion.Euler(8f, 96f, -5f);
        static readonly Vector3 Under = new Vector3(0f, -7.1f, 1.7f) - Lying * new Vector3(0f, 0f, 0.4f * DeadHull.Long);
        // Where the feet go, right side: raised, and down on the wreck; how high they are there is the wreck's own business (Planted). The hind pairs only stand.
        static readonly Vector3[] Raised = { new Vector3(3.9f, 5.1f, -1.6f), new Vector3(6f, 1.1f, -1.9f), new Vector3(4.6f, 0f, 1.4f), new Vector3(2.5f, 0f, 2.9f) };
        static readonly Vector3[] Down = { new Vector3(2.6f, 0f, -0.1f), new Vector3(4.5f, 0f, 0.4f), new Vector3(4.6f, 0f, 1.9f), new Vector3(2.5f, 0f, 3.1f) };

        readonly Part[] soles = new Part[Emitters];
        readonly float[] stepped = new float[Legs];         // how far each foot has gone from the hulk to its new place
        readonly Vector3[] footFrom = new Vector3[Legs];
        readonly List<GridPane> panes = new List<GridPane>();
        readonly List<GridRails> rails = new List<GridRails>();
        Transform deadShip;
        Vector3 walkerFrom, hulkFrom, hubFrom;
        Quaternion walkerTurn, hulkTurn, hubTurn;
        Skeleton.Spring pitch, sag, recoil;
        float centred, dropped, reared, driven, fanned;
        bool weaving;

        public override bool HasSecond => true;
        protected override int SecondCore => 120;
        protected override float SecondUptime => 0.32f;

        /// <summary>An emitter is open only while it draws.</summary>
        sealed class Drawing : Lock
        {
            readonly GridWalker boss;
            public Drawing(GridWalker boss) { this.boss = boss; }
            public override bool Open(Part p) => boss.weaving;
        }

        void BuildSecond()
        {
            for (int i = 0; i < Emitters; i++)
            {
                Leg l = legs[i];
                Transform eye = NewNode("Sole");
                eye.localScale = Vector3.one * Big;
                Lamp(eye, Foundry.Lathe("grid sole ring", 12, new Vector2(0f, 0.34f), new Vector2(-0.07f, 0.31f), new Vector2(-0.07f, 0.22f), new Vector2(0f, 0.2f)), Vector3.zero);
                Lamp(eye, Foundry.Lathe("grid sole lens", 10, new Vector2(0f, 0.15f), new Vector2(-0.09f, 0.1f), new Vector2(-0.11f, 0f)), Vector3.zero);
                Part p = soles[i] = AddPart("Emitter", eye, l.Side > 0f ? 0f : Mathf.PI, 0.3f, 30, Red, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, SiegeYard.Node(l.Pad, "Sole seat", new Vector3(0f, 0f, -0.12f)));
            }
            Guard(new Drawing(this), soles);
            // The hub's own socket, inside the hull until the hub is driven through it.
            SiegeYard.Put(hub, "Socket", Foundry.Lathe("grid hub socket", 16, new Vector2(1.1f, 0.5f), new Vector2(0.05f, 0.84f), new Vector2(-0.24f, 0.8f), new Vector2(-0.24f, 0.66f), new Vector2(0f, 0.58f), new Vector2(0f, 0f)), Skins.Of(Surface.Plate, Pale, 6f, 0.07f));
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
            foreach (LaserLine l in lines) if (l != null) l.Fade();
            lines.Clear();
            Unguard(Core);
            dry = squats = weaving = false;
            deadShip = hulk.Find("Dead ship");
            walkerFrom = walker.localPosition; walkerTurn = walker.localRotation;
            hulkFrom = hulk.localPosition; hulkTurn = hulk.localRotation;
            hubFrom = hub.localPosition; hubTurn = hub.localRotation;
            for (int i = 0; i < Legs; i++) footFrom[i] = legs[i].Pad.localPosition * Big;
            pitch.At = 4f;

            // It fails: the charge goes out of the coils and the hulk starts to go under it.
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.4f);
            float was = charge;
            yield return Over(0.75f, u =>
            {
                charge = was * (1f - u) * (Mathf.PerlinNoise(u * 13f, 2f) > 0.4f ? 1f : 0.25f);
                recoil.Speed += Mathf.Sin(u * 60f) * 1.5f;
                if (Random.value < 0.3f) Effects.I.Sparks(cuts[Random.Range(1, Cuts)].position + Forge.Polar(Random.value * Tunnel.TwoPi, Girth), Red, 3);
            });

            // Her back breaks. The rest of the ship goes away behind, and what is left rolls over, with the walker let go of it.
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(0.7f);
            Vfx.I.Fireball(cuts[Cuts - 1].position, 2.6f, Red);
            Breakup.I.Scatter(cuts[0].Find("Inside"), cuts[0].position, new Vector3(0f, -2f, 3f), 0.8f, 1.6f, 0.2f, 14);
            Drifter.Loose(deadShip, transform.parent, new Vector3(-3f, 2f, 14f), new Vector3(0f, 0f, 9f), new Vector3(9f, 14f, 21f), 4f);
            for (int i = 0; i < Legs; i++) StartCoroutine(Step(i, 0.1f + 0.07f * (i % 2 == 0 ? i : i + 3), 0.95f));
            yield return Over(1.15f, u => { dropped = Tunnel.EaseInOut(u); centred = Tunnel.EaseInOut((u - 0.12f) / 0.88f); });

            // Down on it with all its weight.
            sag.Speed -= 9f;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.7f);
            Juice.I.Shake(0.6f);
            for (int i = 0; i < Legs; i++) Effects.I.Sparks(legs[i].Pad.position, Color.white, 6);
            yield return Wait(0.3f);

            // It rears, and the hub is driven out through the keel.
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.6f);
            bool through = false;
            yield return Over(1.05f, u =>
            {
                reared = Tunnel.EaseInOut(u / 0.85f);
                driven = Tunnel.EaseInOut((u - 0.35f) / 0.5f);
                if (through || driven < 0.6f) return;
                through = true;
                Effects.I.Burst(hub.position, Color.white, 1.8f, 18, false);
                Vfx.I.Fireball(hub.position, 1.2f, Red);
                AudioHub.I.Play(Sfx.Boom, 0.9f, 0.6f);
                recoil.Speed += 7f;
            });

            // The coils swing up off its back, one after another, and the four soles light.
            for (int i = 0; i < Emitters; i++) { soles[i].Targetable = true; }
            yield return Over(0.85f, u =>
            {
                fanned = u;
                charge = u;
                if (Random.value < 0.25f) Effects.I.Sparks(soles[Random.Range(0, Emitters)].T.position, Red, 2);
            });
            fanned = charge = 1f;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.5f);
            Juice.I.Flash(Red, 0.15f);
            foreach (Part p in soles) Effects.I.Shock(p.T.position, Red, 2f);
            yield return Wait(0.45f);
        }

        IEnumerator Step(int leg, float after, float seconds)
        {
            yield return Wait(after);
            yield return Over(seconds, u => stepped[leg] = u);
            Effects.I.Sparks(legs[leg].Pad.position, Color.white * 0.8f, 3);
            AudioHub.I.Play(Sfx.Hit, 0.4f, 0.5f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator SecondRound()
        {
            bool late = Halved;
            yield return Weave(late ? 4 : 3, late);
            yield return Recharge(late ? 2.7f : 3f);
            yield return AimedBurst(Eye, late ? 5 : 4, 0.2f, 15f, () => State != St.Fight);
            yield return Wait(0.4f);
            yield return Lengthwise(late);
            yield return Recharge(late ? 2.7f : 3f);
            yield return Wait(0.3f);
        }

        /// <summary>Net after net, each turned a little from the last: the way through moves, and never by more than you can fly in the time.</summary>
        IEnumerator Weave(int count, bool late)
        {
            weaving = true;
            float turn = G.Player.Angle + Random.Range(-0.3f, 0.3f), way = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < count; i++)
            {
                Pane(turn, late);
                if (Random.value < 0.4f) way = -way;
                turn += way * Random.Range(0.45f, 0.75f);
                for (float t = 0f; t < (late ? 1.45f : 1.6f); t += Time.deltaTime) { charge = 1f - (i + t / 1.6f) / count; yield return null; }
            }
            charge = 0f;
            weaving = false;
            yield return Wait(0.5f);
        }

        /// <summary>The other dimension: lines down the lane, turning, and you turn with them. One net comes down through them, open in the middle of every
        /// space between.</summary>
        IEnumerator Lengthwise(bool late)
        {
            weaving = true;
            float way = Random.value < 0.5f ? 1f : -1f, rate = way * (late ? 0.62f : 0.48f), first = G.Player.Angle + Mathf.PI * 0.25f, hold = late ? 5.4f : 4.6f;
            GridRails r = GridRails.Create(G.HazardRoot, Sole, first, rate, 1.2f, hold, () => State == St.Fight);
            G.AddHazard(r);
            rails.RemoveAll(x => x == null);
            rails.Add(r);
            int nets = late ? 2 : 1;
            for (float t = 0f, next = 1.5f; t < 1.2f + hold; t += Time.deltaTime)
            {
                charge = 1f - t / (1.2f + hold);
                if (t > next && nets > 0)
                {
                    nets--;
                    next = t + 1.9f;
                    // A net is open at its own quarters: laid so that each is in the middle of a space when it gets there.
                    Pane(first + Mathf.PI * 0.25f + rate * (t - 1.2f + GridPane.Arrives), false, rate);
                }
                yield return null;
            }
            charge = 0f;
            weaving = false;
            yield return Wait(0.4f);
        }

        void Pane(float turn, bool late, float rate = 0f)
        {
            int live = 0;
            for (int i = 0; i < Emitters; i++) if (soles[i].Alive) live |= 1 << i;
            // From half its health the head under its bow draws a line through the middle as well; with every foot shot out it draws two sides by itself.
            if (live == 0) { live = 5; late = false; }
            GridPane p = GridPane.Create(G.HazardRoot, Sole, () => lens.position, turn, rate, live, late, () => State == St.Fight);
            G.AddHazard(p);
            panes.RemoveAll(x => x == null);
            panes.Add(p);
            recoil.Speed -= 2.5f;
        }

        /// <summary>Where a line is drawn from: that foot, or the head under the bow once the foot is shot out.</summary>
        Vector3 Sole(int i) => soles[i].Alive ? soles[i].T.position : lens.position;

        Vector3 Eye()
        {
            Effects.I.Muzzle(lens.position, Red, 0.7f);
            AudioHub.I.Play(Sfx.Shot, 0.4f, 0.6f);
            recoil.Speed += 1.6f;
            return lens.position;
        }

        /// <summary>Down on all eight, leaning over you, with the hood off the hub. From anywhere on the ring it can be hit.</summary>
        IEnumerator Recharge(float seconds)
        {
            squats = true;
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.5f);
            yield return Wait(0.45f);
            dry = true;
            twitch = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { charge = Mathf.Clamp01(t / (seconds - 0.2f)); yield return null; }
            charge = 1f;
            dry = squats = false;
            AudioHub.I.Play(Sfx.Flick, 0.8f, 0.5f);
            yield return Wait(0.6f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            int i = System.Array.IndexOf(soles, p);
            if (i < 0) return;
            recoil.Speed += 6f;
            legs[i].Knock = 1f;
            Effects.I.Debris(p.T.position, Pale, 6, 0.8f);
        }

        protected override void OnSecondHalved()
        {
            sag.Speed -= 8f;
            Vector3 up = walker.up;
            Drifter.Loose(plates[1], transform.parent, up * 5f + new Vector3(3f, 0f, 3f), new Vector3(0f, -5f, 2f), new Vector3(60f, 40f, 90f), 3f);
            Vfx.I.Fireball(walker.position, 1.8f, Red);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.9f);
            Juice.I.Shake(0.45f);
        }

        // ---------------------------------------------------------------- how it stands

        protected override void PoseSecond(float dt)
        {
            if (Form == 1) return;
            bool dying = State == St.Dying;
            Around.Fade(backlight, CurrentZ - Z);
            twitch += dt;
            pitch.Tick(Mathf.Lerp(4f, squats ? Leaning : Reared, reared), 1.5f, 0.55f, dt);
            sag.Tick(squats ? 1f : 0f, 1.7f, 0.5f, dt);
            recoil.Tick(0f, 2.6f, 0.4f, dt);
            float shake = dry ? 0.035f * Mathf.Sin(twitch * 41f) * Mathf.Clamp01(1f - charge) : 0f, breath = Mathf.Sin(FightTime * 1.3f);
            if (!dying)
            {
                CoreOpen = dry && !Turning && hood.Angle > 55f;
                hood.Aim = dry ? 104f : 0f;
                hulk.SetLocalPositionAndRotation(Vector3.Lerp(hulkFrom, Under, dropped) + new Vector3(0f, 0.025f * sag.Speed * dropped, 0f), Quaternion.Slerp(hulkTurn, Lying, dropped));
            }
            Vector3 stand = Vector3.Lerp(Stood, Sat, sag.At) + new Vector3(0.12f * Mathf.Sin(FightTime * 0.7f), 0.1f * breath + shake, 0.18f * recoil.At);
            walker.localPosition = Vector3.Lerp(walkerFrom, stand, centred);
            walker.localRotation = Quaternion.Slerp(walkerTurn, Quaternion.Euler(0f, 0f, -5f), centred);       // it stands as the wreck slopes
            float lean = Mathf.Clamp(Tunnel.Delta(-Mathf.PI * 0.5f, G.Player.Angle), -1.5f, 1.5f);
            body.localRotation = Quaternion.Euler(pitch.At + 1.2f * breath + 3f * recoil.At, 0f, 0f) * Quaternion.Euler(0f, 0f, 4f * lean * reared);
            hub.localPosition = Vector3.Lerp(hubFrom, new Vector3(0f, -1.3f, 0.1f), driven);
            hub.localRotation = Quaternion.Slerp(hubTurn, Quaternion.Euler(-90f, 0f, 0f), driven);
            foreach (Skeleton.Turret g in guns) g.Track(G.Player.Position);
            cutter.Track(G.Player.Position);
            for (int k = 0; k < Coils; k++)
            {
                // A fan over its head: each hoop swings up later than the one before, and past its mark.
                float u = Mathf.Clamp01(fanned * 1.9f - k * 0.2f), over = Tunnel.EaseOut(u) + 0.12f * Mathf.Sin(u * Mathf.PI) * (1f - u);
                coils[k].transform.localRotation = Quaternion.Euler(-Mathf.Lerp(18f, 82f, 1f - k / (Coils - 1f)) * over + 1.5f * breath, 0f, 0f);
                coils[k].transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.32f, over);
                float full = Mathf.Clamp01(charge * Coils - (Coils - 1 - k));
                Look.Fade(coils[k], Red * Mathf.Lerp(0.1f, 2.2f + 0.3f * Mathf.Sin(FightTime * 17f + k), full), Color.black, 0.999f);
            }
            for (int i = 0; i < Legs; i++) if (!legs[i].Loose) Foot(i, dt);
            smoke -= dt;
            if (smoke < 0f && !dying) { smoke = Halved ? 0.11f : 0.24f; Vfx.I.Burn(wounds.position, Halved ? 1.8f : 1.1f, Random.value); }
        }

        /// <summary>The wreck's plating straight under or over a place, and which way it faces there (RSG-T347). What is off the side of it is brought in
        /// to where a foot can hold.</summary>
        Vector3 Planted(Vector3 p, out Vector3 normal)
        {
            Vector3 mid = hulk.localPosition, along = hulk.localRotation * Vector3.forward, side = Vector3.Cross(Vector3.up, along).normalized;
            float off = Vector3.Dot(p - mid, side), most = Girth * 0.72f;
            p -= side * (off - Mathf.Clamp(off, -most, most));
            Quaternion into = Quaternion.Inverse(hulk.localRotation);
            float Out(float y) { Vector3 q = into * (new Vector3(p.x, y, p.z) - mid); return ((Vector2)q).magnitude - DeadHull.Skin(Mathf.Atan2(q.y, q.x), Girth); }
            var level = new Vector2(along.x, along.z);
            float lo = mid.y + along.y * Vector2.Dot(new Vector2(p.x - mid.x, p.z - mid.z), level) / Mathf.Max(0.01f, level.sqrMagnitude), hi = lo + Girth * 1.6f;
            for (int k = 0; k < 14; k++) { float y = (lo + hi) * 0.5f; if (Out(y) > 0f) hi = y; else lo = y; }
            p.y = hi;
            Vector3 r = into * (p - mid);
            normal = hulk.localRotation * new Vector3(r.x, r.y, 0f).normalized;
            return p + normal * 0.14f;
        }

        void Foot(int i, float dt)
        {
            Leg l = legs[i];
            int pair = i / 2;
            bool front = i < Emitters;
            Vector3 up = Raised[pair], down = Down[pair];
            // The forefeet work to and fro along the sides they draw; one with its emitter gone hangs from the knee.
            if (front)
            {
                float work = weaving && !dry ? 1f : 0.25f;
                up += new Vector3(-up.y, up.x * l.Side, 0f).normalized * (0.75f * work * Mathf.Sin(FightTime * 2.1f + i * 1.7f)) + Vector3.forward * (0.3f * Mathf.Sin(FightTime * 0.9f + i));
                if (!soles[i].Alive) { l.Knock = Mathf.Max(0.55f, l.Knock - dt * 0.8f); up = Vector3.Lerp(up, new Vector3(4.6f, 0.6f - 2.4f * pair, 1.2f), l.Knock) + new Vector3(0f, 0.18f * Mathf.Sin(FightTime * 5f + i), 0f); }
            }
            up.x *= l.Side;
            down.x *= l.Side;
            float put = front ? Mathf.Clamp01(sag.At * 1.1f) : 1f;
            down = Planted(front ? down : Vector3.Lerp(up, down, 0.2f * sag.At), out Vector3 stands);
            Vector3 to = Vector3.Lerp(up, down, put);
            if (front && !squats) to += (Vector3)(Vector2)(walker.localPosition - Stood) * 0.7f;
            float u = Tunnel.EaseInOut(stepped[i]);
            Vector3 at = Vector3.Lerp(footFrom[i], to, u) + new Vector3(l.Side * 1.1f, 0.4f, -0.8f) * Mathf.Sin(u * Mathf.PI);
            Vector3 outward = Vector3.Slerp(((Vector3)(Vector2)footFrom[i]).normalized, front ? Vector3.Slerp(Vector3.forward, stands, put) : stands, u);
            Set(l, transform.InverseTransformPoint(l.Hip.position) / Big, at / Big, new Vector3(l.Side, front ? 0.7f : 0.25f, -0.9f));
            l.Pad.SetLocalPositionAndRotation(at / Big, Quaternion.LookRotation(outward, Vector3.right * l.Side + Vector3.up * 0.1f));
        }

        /// <summary>It draws one more net round itself, and that one closes.</summary>
        IEnumerator DieStanding()
        {
            weaving = dry = squats = false;
            CoreOpen = false;
            foreach (GridPane p in panes) if (p != null) p.Fade();
            foreach (GridRails r in rails) if (r != null) r.Fade();
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.4f);
            Transform net = SiegeYard.Node(NewNode("Last net"), "Net", new Vector3(0f, 0f, -3.2f));
            var sides = new Transform[8];
            for (int k = 0; k < sides.Length; k++) sides[k] = Blaze.Beam(net, "Line", Red);
            float from = 7.5f;
            yield return Over(1.5f, u =>
            {
                float at = Mathf.Lerp(from, 0.35f, Mathf.Pow(Mathf.Clamp01((u - 0.45f) / 0.55f), 2f));
                charge = 1f - u;
                net.localRotation = Forge.Turn(40f * u);
                for (int k = 0; k < sides.Length; k++)
                {
                    float grown = Tunnel.EaseOut(u * 4f - k * 0.18f), half = at * (k < 4 ? 1f : 0.45f);
                    sides[k].localRotation = Forge.Turn(k * 90f) * Quaternion.LookRotation(Vector3.up, Vector3.back);
                    sides[k].localPosition = Forge.Turn(k * 90f) * new Vector3(half, -from * 1.2f, 0f);
                    sides[k].localScale = new Vector3(0.14f, 0.14f, Mathf.Max(0.001f, from * 2.4f * grown));
                }
            });
            Juice.I.Flash(Red, 0.3f);
            Juice.I.Shake(0.7f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.8f);
            Destroy(net.gameObject);
            // Cut through at every joint: the legs drop off it one by one, and it goes over backward into the wreck.
            for (int i = 0; i < Legs; i++)
            {
                Leg l = legs[(i * 3) % Legs];
                l.Loose = true;
                foreach (Transform b in new[] { l.Upper, l.Lower, l.Pad })
                    Drifter.Loose(b, transform.parent, new Vector3(l.Side * Random.Range(1f, 5f), Random.Range(0f, 4f), Random.Range(1f, 5f)), new Vector3(0f, -5f, 2f), Random.onUnitSphere * 110f, 3f);
                Effects.I.Sparks(l.Hip.position, Red, 8);
                AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f);
                sag.Speed += 1.5f;
                yield return Wait(0.09f);
            }
            float fall = 0f;
            yield return Over(1.3f, u =>
            {
                fall += Time.deltaTime * 7f * u;
                walkerFrom = new Vector3(0f, -fall, 2.4f * u);
                walkerTurn = Quaternion.Euler(-34f * u * u, 0f, 9f * u);
                centred = 1f - Tunnel.EaseInOut(u * 1.6f);
                for (int c = 0; c < Cuts; c++) cuts[c].localPosition += new Vector3(0f, -0.5f, (c - 1.6f) * 1.4f) * (u * Time.deltaTime);
                if (Random.value < 9f * Time.deltaTime) Vfx.I.Fireball(walker.position + Random.insideUnitSphere * 3f, Random.Range(0.9f, 1.9f), Red);
                if (Random.value < 5f * Time.deltaTime) AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.7f, 1.1f));
            });
            Blast(6.5f);
        }

        // ---------------------------------------------------------------- the nets

        /// <summary>
        /// A square net of laser that stands off at depth while it is drawn, side by side, and then comes down the lane. Its sides cross the ring close to its
        /// corners, so each quarter is open for a sixth of the way round. What is drawn is what kills, a roll through the middle square is good.
        /// </summary>
        sealed class GridPane : Hazard
        {
            const float DrawTime = 0.85f, From = 12.5f, Pace = 11.5f, Side = 4.6f, Reach = 12.5f, Half = 0.12f, Thick = 0.35f;
            /// <summary>Seconds from when it is thrown to when it is level with the ring.</summary>
            internal const float Arrives = DrawTime + From / Pace;
            readonly List<Transform> bars = new List<Transform>();
            readonly List<MeshRenderer> glows = new List<MeshRenderer>(), beams = new List<MeshRenderer>();
            readonly List<float> normal = new List<float>(), offset = new List<float>();
            readonly List<int> by = new List<int>();
            System.Func<int, Vector3> emitter;
            System.Func<Vector3> head;
            System.Func<bool> on;
            Transform frame;
            float age, turn, rate, fading = -1f;

            public override bool Thrown => true;

            internal static GridPane Create(Transform parent, System.Func<int, Vector3> emitter, System.Func<Vector3> head, float turn, float rate, int live, bool middle, System.Func<bool> on)
            {
                var p = new GameObject("Laser Net").AddComponent<GridPane>();
                p.transform.SetParent(parent, false);
                p.emitter = emitter; p.head = head; p.turn = turn; p.rate = rate; p.on = on;
                p.frame = SiegeYard.Node(p.transform, "Frame", Vector3.zero);
                for (int i = 0; i < Emitters; i++) if ((live & 1 << i) != 0) p.Add(i, i * Mathf.PI * 0.5f + Mathf.PI * 0.5f, Side);
                if (middle) p.Add(-1, Mathf.PI * 0.5f, 0f);
                AudioHub.I.Play(Sfx.Warning, 0.4f, 1.2f);
                p.Show();
                return p;
            }

            void Add(int from, float n, float off)
            {
                by.Add(from); normal.Add(n); offset.Add(off);
                bars.Add(Blaze.Beam(frame, "Line", Red));
                glows.Add(Signals.Light(frame, "Glow", Signals.Bead));
                beams.Add(Signals.Light(transform, "Beam", Signals.Ribbon));
            }

            internal void Fade() { if (fading < 0f) fading = 0f; }

            float DepthAt(float at) => at < DrawTime ? From : From - (at - DrawTime) * Pace;
            float TurnAt(float at) => turn + rate * (Mathf.Min(at, Arrives) - Arrives);

            /// <summary>Is a hull this wide in one of its lines? The place is in units of the ring's radius, the hull in metres.</summary>
            bool On(Vector2 p, float hull, float at)
            {
                p *= Tunnel.RingRadius;
                float t = TurnAt(at);
                for (int i = 0; i < normal.Count; i++)
                {
                    float a = normal[i] + t;
                    if (Mathf.Abs(p.x * Mathf.Cos(a) + p.y * Mathf.Sin(a) - offset[i]) < Half + hull) return true;
                }
                return false;
            }

            public override void Tick(float dt, Game game)
            {
                age += dt;
                if (!on()) Fade();
                if (fading >= 0f && (fading += dt) > 0.3f) { Remove(); return; }
                float z = DepthAt(age);
                PlayerShip ship = game.Player;
                if (fading < 0f && ship.Alive && Mathf.Abs(z - ship.Position.z) < Thick && On(AcrossFrom(ship.Position, z), 0.42f, age)) game.PlayerCrash();
                if (age - dt < DrawTime && age >= DrawTime) AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.3f);
                if (z < -14f) { Remove(); return; }
                Show();
            }

            void Show()
            {
                float z = DepthAt(age), bright = fading < 0f ? 1f : 1f - fading / 0.3f, scale = Tunnel.ConeRadius(Mathf.Max(0f, z)) / Tunnel.RingRadius;
                frame.localPosition = new Vector3(0f, 0f, z);
                frame.localRotation = Forge.Turn(TurnAt(age) * Mathf.Rad2Deg);
                frame.localScale = Vector3.one * scale;
                for (int i = 0; i < bars.Count; i++)
                {
                    // Each side is started a little after the last, from one corner to the other.
                    float u = Tunnel.EaseInOut((age - 0.1f * i) / (DrawTime - 0.1f * bars.Count)), a = normal[i], length = Reach * 2f * u;
                    Vector3 n = Forge.Polar(a, 1f), along = Forge.Polar(a + Mathf.PI * 0.5f, 1f), mid = n * offset[i] + along * (length * 0.5f - Reach);
                    bars[i].localPosition = mid - along * (length * 0.5f);
                    bars[i].localRotation = Quaternion.LookRotation(along, Vector3.back);
                    bars[i].localScale = new Vector3(0.17f * bright, 0.17f * bright, Mathf.Max(0.001f, length));
                    glows[i].transform.localPosition = mid;
                    glows[i].transform.localRotation = Quaternion.LookRotation(along, Vector3.back);
                    glows[i].transform.localScale = new Vector3(1.7f, 1f, Mathf.Max(0.001f, length));
                    Signals.Tint(glows[i], Red * (0.75f * bright));
                    bool draws = u > 0f && u < 1f && fading < 0f;
                    beams[i].enabled = draws;
                    if (!draws) continue;
                    Vector3 from = by[i] < 0 ? head() : emitter(by[i]), tip = frame.TransformPoint(mid + along * (length * 0.5f)), d = tip - from;
                    beams[i].transform.SetPositionAndRotation(from, Quaternion.LookRotation(d, Vector3.back));
                    beams[i].transform.localScale = new Vector3(0.7f, 1f, d.magnitude * 1.05f);
                    Signals.Tint(beams[i], Color.Lerp(Red, Color.white, 0.35f) * 1.5f);
                    if (Random.value < 0.5f) Effects.I.Sparks(tip, Color.Lerp(Red, Color.white, 0.5f), 1);
                }
            }

            public override bool Threatens(float angle, float within)
            {
                if (fading >= 0f) return false;
                float left = Arrives - age;
                return left < within && left > -0.2f && On(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.75f, Arrives);
            }

            public override bool ShotHits(float a, float prevZ, float z, Vector3 p0, Vector3 p1, int damage, Game game) => false;
            void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
        }

        /// <summary>
        /// Four lines along the lane, one from each forefoot, that light and then turn together: walls between the quarters of the ring. They lie on the
        /// ring itself and not inside it, so a roll goes over.
        /// </summary>
        sealed class GridRails : Standing
        {
            const float Near = 0.085f, Back = -13f, Deep = 13f;
            float first, rate;
            bool off;
            System.Func<int, Vector3> emitter;
            System.Func<bool> on;
            readonly Transform[] core = new Transform[Emitters];
            readonly MeshRenderer[] glow = new MeshRenderer[Emitters], lead = new MeshRenderer[Emitters], mark = new MeshRenderer[Emitters];

            internal static GridRails Create(Transform parent, System.Func<int, Vector3> emitter, float first, float rate, float warn, float hold, System.Func<bool> on)
            {
                GridRails r = New<GridRails>(parent, "Laser Rails", warn, hold, false);
                r.first = first; r.rate = rate; r.emitter = emitter; r.on = on;
                for (int i = 0; i < Emitters; i++)
                {
                    r.glow[i] = Signals.Light(r.transform, "Glow", Signals.Ribbon);
                    r.lead[i] = Signals.Light(r.transform, "Lead", Signals.Ribbon);
                    r.core[i] = Blaze.Beam(r.transform, "Line", Red);
                    r.mark[i] = Mark(r.transform, first + i * Mathf.PI * 0.5f, 0.09f);
                }
                r.Draw(0f);
                return r;
            }

            internal void Fade()
            {
                if (off || Age >= LiveTo) return;
                off = true;
                WarnTime = Mathf.Min(WarnTime, Age);
                Hold = Age - WarnTime;
            }

            float AngleAt(int i, float at) => first + i * Mathf.PI * 0.5f + rate * Mathf.Clamp(at - WarnTime, 0f, Hold);

            protected override bool Covers(Vector2 p, float hull, float at)
            {
                float r = p.magnitude;
                if (off || r < 0.86f || r > 1.2f) return false;
                float a = Mathf.Atan2(p.y, p.x);
                for (int i = 0; i < Emitters; i++) if (Mathf.Abs(Tunnel.Delta(AngleAt(i, at), a)) < Near + hull) return true;
                return false;
            }

            protected override void Draw(float dt)
            {
                if (!on()) Fade();
                bool come = Age >= WarnTime;
                float bright = come ? 1f - Left01 : Blink ? 0.3f : 0.1f, thick = come ? 1f - Left01 : 0.25f;
                for (int i = 0; i < Emitters; i++)
                {
                    float a = AngleAt(i, Age);
                    // From the foot to the lane, then straight along it past you.
                    Vector3 far = Tunnel.Ring(a) + Vector3.forward * Deep, foot = emitter(i), d = far - foot;
                    core[i].localPosition = far;
                    core[i].localRotation = Quaternion.LookRotation(Vector3.back);
                    core[i].localScale = new Vector3(0.17f * thick, 0.17f * thick, thick > 0.02f ? Deep - Back : 0f);
                    glow[i].transform.localPosition = far;
                    glow[i].transform.localRotation = Quaternion.LookRotation(Vector3.back, Forge.Polar(a + Mathf.PI * 0.5f, 1f));
                    glow[i].transform.localScale = new Vector3(1.6f, 1f, Deep - Back);
                    Signals.Tint(glow[i], Red * (1.1f * bright));
                    lead[i].enabled = bright > 0.02f;
                    lead[i].transform.localPosition = foot;
                    lead[i].transform.localRotation = Quaternion.LookRotation(d, Vector3.back);
                    lead[i].transform.localScale = new Vector3(0.7f, 1f, d.magnitude * 1.1f);
                    Signals.Tint(lead[i], Color.Lerp(Red, Color.white, 0.3f) * (1.3f * bright));
                    mark[i].enabled = !come && Blink;
                }
                if (Live && Random.value < 0.5f) Effects.I.Sparks(Tunnel.Ring(AngleAt(Random.Range(0, Emitters), Age)), Color.Lerp(Red, Color.white, 0.4f), 1);
            }

            /// <summary>The middle of the space it is in, a moment on.</summary>
            public override float LaneAt(float angle)
            {
                if (off || Age < WarnTime - 0.8f || Age >= LiveTo) return float.NaN;
                float mid = AngleAt(0, Age + 0.15f) + Mathf.PI * 0.25f;
                mid += Mathf.Round(Tunnel.Delta(mid, angle) / (Mathf.PI * 0.5f)) * Mathf.PI * 0.5f;
                return Mathf.Abs(Tunnel.Delta(mid, angle)) < 0.3f ? float.NaN : Tunnel.Wrap(mid);
            }

            protected override void OnStrike() { if (off) return; AudioHub.I.Play(Sfx.WallPass, 0.8f, 1.1f); Juice.I.Shake(0.2f); }
        }
    }
}
