using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The flagship with Outer Relay on its bow (RSG-T313). Its five dead arms are winched in with her still in their grabs, and it
    /// rams its own bow through her wheel and wears it: her spokes go, the winch takes hold of her spine by the tail, the arms are bent back
    /// round the rim to brace it, and the bow guns climb out on to it. The wheel turns, and the guns go round with it. Nothing gets past it to
    /// the winch but through the piece that is missing from it, so you go round with the gap. A gun's breech is open while it reloads.
    /// </summary>
    public sealed partial class CordonFlagship
    {
        const int Guns = 4;                     // the fifth is lost in the ram, and its place is the gap
        /// <summary>How much of the wheel is worn: its size over what it was, where it sits on the drum, and where the winch holds her spine.</summary>
        const float Collar = 1.3f, Seated = -0.55f, Gripped = -3.7f, Before = -7.5f, Near = 13.5f;
        /// <summary>The gap's place round the drum, how the wheel is turned to put it there, and how far either side of it a shot gets in.</summary>
        const float GapAt = 4.5f * Tunnel.TwoPi / Count, GapTurn = 240.3f;
        const float Reload = 1.8f;

        const float GapHalf = 0.42f;

        readonly Transform[] seats = new Transform[Batteries], lids = new Transform[Guns];
        readonly Skeleton.Hinge[] lid = new Skeleton.Hinge[Guns];
        readonly Part[] breeches = new Part[Guns];
        readonly float[] bare = new float[Guns], braced = new float[Count];
        Transform flagship, relay, wheel, spine, spokes, mast, leak, line;
        Piece shield;
        HauledLine hauled;
        float gather, wheelZ = Before, strung, roll, rollTo, slip;
        bool slipping, laid;
        Vector3 slipFrom;
        Quaternion slipTurn;

        public override bool HasSecond => true;
        protected override int SecondCore => 52;
        protected override float SecondUptime => 0.44f;

        float Gap => Tunnel.Wrap(drum.At + GapAt);

        private protected override bool Barred(float angle, float from, out Vector3 at)
        {
            at = default;
            if (Form != 2 || wheel == null || Mathf.Abs(Tunnel.Delta(Gap, angle)) < GapHalf || from >= wheel.position.z) return false;
            at = wheel.position + Forge.Polar(angle, seats[0] != null ? ((Vector2)(seats[0].position - wheel.position)).magnitude : 4f);
            return true;
        }
        float GunAngle(int i) => Tunnel.Wrap(drum.At + (i + 0.5f) * Tunnel.TwoPi / Batteries);
        bool AnyGun => System.Array.Exists(breeches, p => p.Alive);

        void BuildSecond(Material black, Material steel, Material gold)
        {
            for (int i = 0; i < Guns; i++)
            {
                // The breech stands out of the back of the turret, on its outer side, under a lid of its own.
                Transform at = SiegeYard.Node(seats[i], "Breech seat", new Vector3(0f, 0.92f, 0.1f));
                Part p = breeches[i] = WeakPoint("Breech " + (i + 1), 0f, 0.3f, 12, Red, 1f, 0f, 1.3f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, at);
                for (int k = 0; k < 2; k++) Lamp(p.T, MeshKit.Prism(10, 0.32f, 0.26f), new Vector3((k - 0.5f) * 0.36f, 0f, 0f)).localRotation = Quaternion.Euler(0f, 90f, 0f);
                Transform block = SiegeYard.Node(p.T, "Block", Vector3.zero);
                for (int e = -1; e <= 1; e += 2)
                    SiegeYard.Put(block, "Cheek", Foundry.Lathe("flagship breech cheek", 10, new Vector2(-0.07f, 0f), new Vector2(-0.07f, 0.36f), new Vector2(0.03f, 0.42f), new Vector2(0.08f, 0.3f), new Vector2(0.08f, 0f)), steel, new Vector3(e * 0.4f, 0f, 0f), new Vector3(0f, e * 90f, 0f));
                SiegeYard.Put(block, "Tray", Foundry.Hull("flagship breech tray", new Foundry.Rib(-0.5f, 0.9f, 0.14f, 0.04f), new Foundry.Rib(0.4f, 0.8f, 0.2f, 0.05f)), black, new Vector3(0f, -0.34f, 0f));
                Kitbash.Join(block);
                lids[i] = SiegeYard.Node(at, "Lid hinge", new Vector3(0f, -0.05f, -0.48f));
                Transform cover = SiegeYard.Node(lids[i], "Lid", Vector3.zero);
                SiegeYard.Put(cover, "Shell", Foundry.Sheet("flagship breech lid", 3, 7, (u, v) => { float th = Mathf.Lerp(0f, 165f, v) * Mathf.Deg2Rad; return new Vector3((u - 0.5f) * 1.06f, Mathf.Sin(th) * 0.5f, 0.48f - Mathf.Cos(th) * 0.5f); }, (u, v) => 0.06f), black);
                for (int e = -1; e <= 1; e += 2) SiegeYard.Put(cover, "Rib", Foundry.Rod("flagship breech rib", 5, 0.05f, 0.04f, new Vector3(0f, 0.02f, -0.04f), new Vector3(0f, 0.4f, 0.12f), new Vector3(0f, 0.55f, 0.48f), new Vector3(0f, 0.36f, 0.86f)), gold, new Vector3(e * 0.4f, 0f, 0f));
                Kitbash.Join(cover);
                lid[i] = Bones.Bend(cover, Vector3.right, -115f, 0f, 3.4f, 0.6f);
            }
            // The winch's works, that show through the gap and nowhere else.
            leak = SiegeYard.Node(Core.T, "Works", Vector3.zero);
            for (int k = -1; k <= 1; k++)
            {
                float a = GapAt + k * 0.17f;
                Lamp(leak, MeshKit.Box(new Vector3(0.8f, 0.13f, 0.24f)), Forge.Polar(a, 2.95f, 0.1f)).localRotation = Quaternion.Euler(About(a));
                SiegeYard.Put(leak, "Rail", MeshKit.Box(new Vector3(0.9f, 0.09f, 0.3f)), steel, Forge.Polar(a + 0.085f, 2.95f, 0.16f), About(a + 0.085f));
            }
            // The line that is strung between two of its arms: the same cable, heavier.
            line = SiegeYard.Node(NewNode("Hauled line"), "Cable", Vector3.zero);
            for (int n = 0; n < 3; n++)
            {
                var strand = new Vector3[25];
                for (int j = 0; j < strand.Length; j++) strand[j] = Forge.Polar(n * Tunnel.TwoPi / 3f + j * 1.1f, 0.17f, j / 24f);
                SiegeYard.Put(line, "Line", Foundry.Rod("flagship hauled line" + n, 5, 0.12f, 0.12f, strand), n == 0 ? gold : steel);
            }
            Kitbash.Join(line);
        }

        // ---------------------------------------------------------------- the change

        /// <summary>The winch takes in all five arms with her on the end of them, slips once, and has her square before the bow; it draws back and goes through her.</summary>
        protected override IEnumerator Metamorphosis()
        {
            shield.Solid = false;
            foreach (Arm a in arms)
            {
                a.Strike = null; a.Hauls = false; a.Haul = 0f;
                a.Dead = a.Holding = true;
            }
            // It is open whenever it fights, but only to a shot that comes in by the gap.
            Guard(new When(p => CoreOpen, p => Gap), Core);
            Guard(new When(p => { int i = System.Array.IndexOf(breeches, p); return i >= 0 && bare[i] > 0f; }), breeches);
            Body.Radius = 4.2f;
            drumTo = drum.At;
            burn = 1.5f;
            StartCoroutine(Glide(3.2f, BodyAngle, 0f, Near));

            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.35f);
            for (int i = 0; i < Count; i += 2) Effects.I.Sparks(arms[i].Coupling.position, Burn, 6);
            yield return Become.Over(0.85f, t => gather = 0.6f * Tunnel.EaseInOut(t));
            // A cable jumps the drum: she drops back, and is snatched up again.
            Become.Give(hub.TransformPoint(new Vector3(0f, 2.6f, -0.6f)), Burn, 1.2f);
            keel.Kick(new Vector3(0f, -2f, 1f), new Vector3(10f, 0f, 26f));
            yield return Become.Over(0.24f, t => gather = 0.6f - 0.14f * Tunnel.EaseInOut(t));
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.5f);
            yield return Become.Over(0.6f, t => gather = Mathf.Lerp(0.46f, 1f, Tunnel.EaseInOut(t)));
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.4f);
            keel.Kick(new Vector3(0f, 0f, 6f), Vector3.zero);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { burn = Mathf.Lerp(1.5f, 3f, t / 0.4f); yield return null; }

            // Through her.
            AudioHub.I.Play(Sfx.PowerUp, 0.8f, 0.35f);
            keel.Kick(new Vector3(0f, 0f, -13f), Vector3.zero);
            yield return Become.Over(0.34f, t => wheelZ = Mathf.Lerp(Before, Seated, t * t));
            Vector3 bow = hub.TransformPoint(new Vector3(0f, 0f, -1.2f));
            Breakup.I.Wreck(spokes, bow, new Vector3(0f, 0f, -3f), 1.7f, 1.6f, 0.2f, 18);
            spokes.gameObject.SetActive(false);
            Bones.Shed(mast, new Vector3(3f, 5f, 6f), 2.6f);
            Breakup.I.Wreck(seats[Guns], seats[Guns].position, new Vector3(2f, -3f, 3f), 1.4f, 1.5f, 0.4f, 9);
            seats[Guns].gameObject.SetActive(false);
            Become.Give(bow, Burn, 2.4f);
            for (int k = 0; k < Count; k++) Effects.I.Sparks(hub.TransformPoint(Forge.Polar(k * 1.3f, 3.3f, -0.8f)), Burn, 6);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.45f);
            keel.Kick(new Vector3(0f, 0f, 9f), new Vector3(-14f, 0f, 8f));
            Juice.I.Shake(0.7f);
            Juice.I.HitStop(0.08f);

            // Each arm is hauled back round the rim and shuts on it; the guns ride out to their new places; she comes round bow on behind it all.
            var move = new Rehang().Take(flagship, rig, new Vector3(0.6f, 2.2f, 11.6f), Quaternion.Euler(10f, 186f, 0f), 0f, 1.4f);
            for (int i = 0; i < Count; i++)
            {
                Arm a = arms[i];
                move.At(0.35f + 0.17f * i, () => { Rehang.Clang(a.Grab.position, Gold, SeatOf(a) == Count - 1 ? 0.8f : 0.45f); foreach (Skeleton.Hinge f in a.Finger) f.Kick(-220f); });
            }
            for (int i = 0; i < Guns; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / Batteries;
                int n = i;
                move.Take(seats[i], hub, Forge.Polar(a, 4.3f, -0.55f), seats[i].localRotation, 0.12f + 0.16f * i, 0.7f, Forge.Polar(a, 0.5f, -1.2f), 1.35f, () => { AudioHub.I.Play(Sfx.Hit, 0.6f, 0.6f + 0.07f * n); guns[n].Fire(0.3f); });
                breeches[i].T.gameObject.SetActive(true);
                breeches[i].T.localScale = Vector3.one * 0.03f;
                lids[i].localScale = Vector3.one * 0.03f;
                Show(lids[i], true);
            }
            leak.localScale = Vector3.one;
            Show(leak, true);
            yield return move.Run(t =>
            {
                burn = Mathf.Lerp(3f, 1.3f, Mathf.Clamp01(t));
                for (int i = 0; i < Count; i++) braced[i] = Become.Heavy(t, 0.05f + 0.17f * i, 0.75f + 0.17f * i);
                for (int i = 0; i < Guns; i++)
                {
                    float up = Mathf.Max(0.03f, Become.Part(t, 0.7f + 0.1f * i, 1.1f + 0.1f * i));
                    lids[i].localScale = Vector3.one * up;
                    breeches[i].T.localScale = Vector3.one * (1.35f * up);
                }
            });
            for (int i = 0; i < Count; i++) braced[i] = 1f;
            // It takes the weight of the wheel, and turns it.
            rollTo = 0.55f;
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.4f);
            yield return Wait(0.5f);
            foreach (Part p in breeches) p.Targetable = true;
        }

        static int SeatOf(Arm a) => Mathf.RoundToInt(a.Seat / (Tunnel.TwoPi / Count));

        // ---------------------------------------------------------------- how it moves

        protected override void PoseSecond(float dt)
        {
            if (Form == 1)
            {
                for (int i = 0; i < Guns; i++) { Show(breeches[i].T, false); Show(lids[i], false); }
                Show(leak, false);
                Show(line, false);
                return;
            }
            bool fights = State == St.Fight;
            if (fights) CoreOpen = !Turning;
            roll = Mathf.MoveTowards(roll, fights ? rollTo : 0f, 1.6f * dt);
            drumTo += roll * dt;
            if (fights)
            {
                keel.Shift = Vector3.zero;
                keel.Lean = new Vector3(0f, 0f, roll * -5f);
            }
            for (int i = 0; i < Guns; i++)
            {
                bare[i] = Mathf.Max(0f, bare[i] - dt);
                lid[i].Aim = bare[i] > 0f ? -112f : 0f;
                guns[i].Track(laid || !fights ? Tunnel.Ring(GunAngle(i)) : G.Player.Position);
                if (!breeches[i].Alive && fights && Random.value < 1.6f * dt) Vfx.I.Burn(seats[i].position, 1.1f, Random.value);
            }
            PoseLine(dt);
        }

        /// <summary>Where she is once they have hold of her: from their grabs to square before the bow, then round it. It returns her middle, for the arms to keep to.</summary>
        Vector3 LayWorn(Vector3 held)
        {
            Quaternion mine = Quaternion.Inverse(transform.rotation) * hub.rotation * Forge.Turn(GapTurn);
            Vector3 front = transform.InverseTransformPoint(hub.TransformPoint(new Vector3(0f, 0f, wheelZ)));
            Vector3 at = Vector3.LerpUnclamped(held, front, gather);
            Quaternion turn = Quaternion.Slerp(station.localRotation, mine, gather);
            if (slipping) { at = slipFrom + new Vector3(0f, 0f, -5.5f * Tunnel.EaseInOut(slip)) + lift.At; turn = slipTurn; }
            station.SetLocalPositionAndRotation(at, turn);
            relay.localRotation = Quaternion.Slerp(Quaternion.Euler(24f, -18f, 0f), Quaternion.identity, gather);
            wheel.localScale = Vector3.one * Mathf.Lerp(1f, Collar, gather);
            // The drum goes through the wheel, and stops against her spine.
            spine.localPosition = new Vector3(0f, 0f, (Mathf.Min(wheelZ, Gripped) - wheelZ) * (1f - Tunnel.EaseInOut(slip)));
            return at;
        }

        /// <summary>An arm bent back over its own shoulder and down on the rim from outside; or away down the lane with one end of the line.</summary>
        void Brace(Arm a, ref Vector3 elbow, ref Vector3 mid, ref Vector3 hand, ref Vector3 way)
        {
            float b = braced[SeatOf(a)];
            Vector3 On(float r, float z) => transform.InverseTransformPoint(hub.TransformPoint(Forge.Polar(a.Seat, r, z)));
            Vector3 outward = Forge.Polar(Root(a), 1f);
            hand += outward * (0.9f * gather);
            elbow = Vector3.LerpUnclamped(elbow, On(3.7f, 1.4f), b);
            mid = Vector3.LerpUnclamped(mid, On(7.2f, 2.3f), b);
            hand = Vector3.LerpUnclamped(hand, On(5.45f, Seated - 0.1f), b);
            way = Vector3.Slerp(way, -outward, b);
            a.Haul = Mathf.MoveTowards(a.Haul, a.Hauls ? 1f : 0f, Time.deltaTime / 0.65f);
            if (a.Haul <= 0f) return;
            // The line may be gone while the arm is still on its way home.
            int k = a == haulers[0] ? 0 : 1;
            if (hauled != null) haulEnd[k] = hauled.End(k == 0 ? 1f : -1f, 0.03f);
            float h = Tunnel.EaseInOut(a.Haul);
            Vector3 end = transform.InverseTransformPoint(haulEnd[k]), half = Vector3.Lerp(elbow, end, 0.5f);
            half += ((Vector3)(Vector2)half).normalized * 1.8f;
            hand = Vector3.Lerp(hand, end, h);
            mid = Vector3.Lerp(mid, half, h);
            way = Vector3.Slerp(way, (end - half).normalized, h);
        }

        readonly Arm[] haulers = new Arm[2];
        readonly Vector3[] haulEnd = new Vector3[2];

        /// <summary>The line runs out from one grab to the other, and is wound back in when it is done with.</summary>
        void PoseLine(float dt)
        {
            bool working = hauled != null && !hauled.Over && State == St.Fight;
            foreach (Arm a in haulers) if (a != null) a.Hauls = working;
            strung = Mathf.MoveTowards(strung, working ? 1f : 0f, dt / 0.35f);
            if (strung <= 0f || haulers[0] == null || hauled == null) { Show(line, false); return; }
            Show(line, true);
            // Down at the ring it is where it kills; on the way there it is where the grabs have it.
            float home = hauled.Down01;
            Vector3 a0 = Vector3.Lerp(haulers[0].Hand.At, transform.InverseTransformPoint(hauled.End(1f, 0f)), home), a1 = Vector3.Lerp(haulers[1].Hand.At, transform.InverseTransformPoint(hauled.End(-1f, 0f)), home);
            Span(line, a0, Vector3.Lerp(a0, a1, Tunnel.EaseInOut(strung)));
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            bool late = Halved;
            yield return RollingFire(late ? 0.72f : 0.55f, late ? 4f : 3.4f);
            yield return Broadside(late ? 3 : 2);
            yield return Haul(G.Player.Angle);
            if (late) yield return Haul(G.Player.Angle);
            rollTo = roll < 0f ? -0.4f : 0.4f;
            yield return AimedBurst(LiveGun, late ? 5 : 4, 0.18f, 15f);
            yield return Wait(0.5f);
        }

        /// <summary>The nearest gun that is left, and it kicks.</summary>
        Vector3 LiveGun()
        {
            int best = -1;
            float near = float.MaxValue;
            for (int i = 0; i < Guns; i++)
            {
                float d = Mathf.Abs(Tunnel.Delta(GunAngle(i), G.Player.Angle));
                if (breeches[i].Alive && d < near) { near = d; best = i; }
            }
            if (best < 0) return hub.TransformPoint(new Vector3(0f, 0f, -1.4f));
            Kick(best, 0.7f);
            AudioHub.I.Play(Sfx.Shot, 0.35f, 0.6f);
            return muzzles[best].position;
        }

        void Kick(int i, float size)
        {
            guns[i].Fire(0.3f * size);
            Effects.I.Muzzle(muzzles[i].position, Burn, size);
        }

        /// <summary>The wheel goes round and every gun on it fires straight out as it goes. There is no gun by the gap: go round behind it.</summary>
        IEnumerator RollingFire(float rate, float seconds)
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            laid = true;
            rollTo = way * rate;
            Warn();
            yield return Wait(0.7f);
            float next = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = AnyGun ? 0.19f : 0.6f;
                    for (int i = 0; i < Guns; i++)
                    {
                        if (!breeches[i].Alive) continue;
                        Kick(i, 0.5f);
                        G.Shots.FireEnemy(muzzles[i].position, GunAngle(i), 13f, 1f);
                    }
                    if (AnyGun) AudioHub.I.Play(Sfx.Shot, 0.3f, 0.5f);
                    else if (PlayerReady) G.Shots.FireEnemy(LiveGun(), G.Player.Angle, 14f, 1.1f);
                }
                yield return null;
            }
            laid = false;
        }

        /// <summary>It turns a gun on you, and all of them fire down the lane at once. Then their breeches stand open.</summary>
        IEnumerator Broadside(int volleys)
        {
            const float Lay = 1.1f;
            laid = true;
            rollTo = 0f;
            for (int n = 0; n < volleys && AnyGun; n++)
            {
                while (Mathf.Abs(roll) > 0.01f) yield return null;
                int best = -1;
                float turn = 0f;
                for (int i = 0; i < Guns; i++)
                {
                    float d = Tunnel.Delta(Tunnel.Wrap(drumTo + (i + 0.5f) * Tunnel.TwoPi / Batteries), G.Player.Angle);
                    if (breeches[i].Alive && (best < 0 || Mathf.Abs(d) < Mathf.Abs(turn))) { best = i; turn = d; }
                }
                drumTo += turn;
                AudioHub.I.Play(Sfx.Roll, 0.6f, 0.45f);
                AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.5f);
                for (int i = 0; i < Guns; i++)
                {
                    if (!breeches[i].Alive) continue;
                    // Marked where the gun will be when the wheel has stopped.
                    float a = Tunnel.Wrap(drumTo + (i + 0.5f) * Tunnel.TwoPi / Batteries);
                    G.AddHazard(Downpour.Create(G.HazardRoot, Forge.Polar(a, 5f, CurrentZ - 2.4f), a, 0.2f, Lay, 0.3f, false, Burn));
                }
                yield return Wait(Lay);
                bool any = false;
                for (int i = 0; i < Guns; i++)
                {
                    if (!breeches[i].Alive) continue;
                    any = true;
                    bare[i] = Reload;
                    Kick(i, 1.6f);
                    Vfx.I.Fireball(muzzles[i].position, 0.9f, Burn);
                }
                if (any)
                {
                    AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.6f);
                    keel.Kick(new Vector3(0f, 0f, 5f), new Vector3(-12f, 0f, 0f));
                    Juice.I.Shake(0.3f);
                }
                yield return Wait(Halved ? 0.85f : 1.05f);
            }
            yield return Wait(0.9f);
            laid = false;
        }

        /// <summary>Two arms let go of the rim, reach down either side of you with a line between them, and haul it across the ring as far as the mark goes.
        /// The wheel comes round meanwhile to put its gap over the side that is left.</summary>
        IEnumerator Haul(float from)
        {
            rollTo = 0f;
            while (Mathf.Abs(roll) > 0.01f) yield return null;
            drumTo += Tunnel.Delta(Tunnel.Wrap(drumTo + GapAt), Tunnel.Wrap(from + Mathf.PI));
            haulers[0] = haulers[1] = null;
            for (int k = 0; k < 2; k++)
            {
                float near = float.MaxValue, side = from + (k == 0 ? 1.3f : -1.3f);
                foreach (Arm a in arms)
                {
                    float d = Mathf.Abs(Tunnel.Delta(a.Seat + drumTo, side));
                    if (k == 1 && a == haulers[0] || d >= near) continue;
                    near = d; haulers[k] = a;
                }
            }
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.6f);
            hauled = HauledLine.Create(G.HazardRoot, from);
            G.AddHazard(hauled);
            for (float t = 0f; !hauled.Over && t < 5f; t += Time.deltaTime) yield return null;
            yield return Wait(0.7f);
        }

        void BreechGone(Part p)
        {
            int i = System.Array.IndexOf(breeches, p);
            if (i < 0) return;
            Become.Give(seats[i].position, Burn, 1.5f);
            guns[i].Limp = true;
            Bones.Shed(lids[i], Forge.Polar(GunAngle(i), 5f, -1f), 2f);
            keel.Kick(new Vector3(0f, 0f, 2f), new Vector3(-6f, 0f, i % 2 == 0 ? 20f : -20f));
        }

        protected override void OnSecondHalved()
        {
            burn = 1.8f;
            Become.Give(hub.TransformPoint(Forge.Polar(GapAt + 0.6f, 3.6f, -0.9f)), Burn, 2f);
            keel.Kick(new Vector3(1f, 0f, 2f), new Vector3(8f, 0f, -26f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.7f);
        }

        // ---------------------------------------------------------------- the end

        /// <summary>With nothing holding her on, she slides off its bow the way she was put on it, and her spine back to the middle of her wheel.</summary>
        IEnumerator SlipOff()
        {
            slipFrom = station.localPosition;
            slipTurn = station.localRotation;
            slipping = true;
            Become.Give(hub.TransformPoint(new Vector3(0f, 0f, -1.6f)), Burn, 2f);
            keel.Kick(new Vector3(0f, -1f, 6f), new Vector3(-12f, 0f, 10f));
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.35f);
            yield return Become.Over(0.8f, t => slip = t);
        }
    }

    /// <summary>
    /// The line the flagship hauls across the ring between two of its arms (RSG-T313): it comes down outside the ring on one side, and is drawn over it
    /// as far as the mark goes, a little past the middle. The ship draws the arms and the line; this says where they are. Nothing can roll through it.
    /// </summary>
    public sealed class HauledLine : Standing
    {
        const float First = 1.34f, Last = -0.22f, Cross = 1.15f, Wide = 0.03f, Reach = 1.3f, Deep = 13f;
        float angle;
        MeshRenderer mark;

        internal static HauledLine Create(Transform parent, float angle)
        {
            HauledLine h = New<HauledLine>(parent, "Hauled Line", 1.25f, Cross + 0.3f, true);
            h.angle = Tunnel.Wrap(angle);
            h.mark = Mark(h.transform, h.angle, Mathf.Acos(Last) + 0.12f);
            return h;
        }

        static float Across(float at) => Mathf.Lerp(First, Last, Tunnel.EaseInOut(at / Cross));
        float Depth(float at) => at < WarnTime ? Deep * (1f - Tunnel.EaseInOut(at / WarnTime)) : at < LiveTo ? 0f : Deep * Mathf.Pow(Mathf.Clamp01((at - LiveTo) / Leave), 2f);

        internal bool Over => Dead || Age >= LiveTo;
        /// <summary>0 while the arms still have it up the lane, 1 when it is down.</summary>
        internal float Down01 => Age >= LiveTo ? 1f - Left01 : Mathf.Clamp01(Warned01 * 1.6f - 0.6f);

        /// <summary>One end of it, this far ahead for the time an arm takes to follow.</summary>
        internal Vector3 End(float side, float ahead)
        {
            float at = Mathf.Min(Age + ahead, LiveTo), z = Depth(Age), r = Tunnel.RingRadius * (1f - z * 0.03f);
            return Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg) * new Vector3(Across(at - WarnTime) * r, side * Reach * r, z);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float x = p.x * Mathf.Cos(angle) + p.y * Mathf.Sin(angle);
            return Mathf.Abs(x - Across(at - WarnTime)) < Wide + hull;
        }

        protected override void Draw(float dt) => mark.enabled = Age < WarnTime && Blink;
        protected override void OnStrike() => AudioHub.I.Play(Sfx.Roll, 0.8f, 0.8f);

        /// <summary>Round to the far side, and stay there.</summary>
        public override float LaneAt(float a) => Age < LiveTo && Mathf.Abs(Tunnel.Delta(angle, a)) > 1.7f ? Tunnel.Wrap(angle + Mathf.PI) : float.NaN;
    }
}
