using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Enforcer's second form (RSG-T313): the winches run out and drag the cables clean through its own arms, and the bones fall off them. What it has then is
    /// four long red cables, two to a drum, each with a grapple shut to a fist on the end, and the ship hangs between them like a spider with its bow to you.
    /// It drives the fists into the ring one after another, where you are, and leaves them there: keep yourself a way out. With all of them in, it heaves,
    /// and the tensioners on the taut cables can be shot. Then it hauls its own hull down on your lane, and hangs there with the fire control bare.
    /// </summary>
    public sealed partial class Enforcer
    {
        const int Fists = 4, Lengths = 12;
        const float Knuckles = 1.9f;            // half the width a fist shuts, in metres
        readonly Transform[] fists = new Transform[Fists], seats = new Transform[Fists];
        readonly Skeleton.Hinge[,] grip = new Skeleton.Hinge[Fists, 4];
        readonly Cable[] ropes = new Cable[Fists];
        readonly Part[] tensioners = new Part[Fists];
        readonly LimbBlow[] punches = new LimbBlow[Fists];
        readonly float[] clench = new float[Fists], whip = new float[Fists];
        readonly Vector3[] fistAt = new Vector3[Fists];
        readonly bool[] cut = new bool[Fists];
        LimbBlow fall;
        float unwound, slung, heaving, heaveTo;
        bool reft, strung, away;
        Vector3 sag;

        public override bool HasSecond => true;
        protected override int SecondCore => 70;
        protected override float SecondUptime => 0.12f;

        /// <summary>The corner of the tunnel a fist holds on by, and the drum its cable comes off: the rig's left is your right.</summary>
        static float Corner(int i) => (45f + 90f * i) * Mathf.Deg2Rad;
        static int DrumOf(int i) => i == 0 || i == 3 ? 0 : 1;

        void BuildSecond()
        {
            for (int i = 0; i < Fists; i++)
            {
                fists[i] = Smith.Node(transform, "Fist");
                ropes[i] = new Cable(transform, "Limb", Lengths, 0.19f);
                // Two are the grapples it has at its wrists; the other two are the spares out of the barrels.
                if (i < 2)
                {
                    var f = new Skeleton.Hinge[4];
                    Claw(fists[i], steel, dark, f, Bones);
                    for (int k = 0; k < 4; k++) grip[i, k] = f[k];
                    Fit(fists[i]);
                }
                seats[i] = Smith.Node(transform, "Tensioner Seat");
                Part p = tensioners[i] = WeakPoint("Tensioner " + (i + 1), Corner(i), 0.62f, 9, Red, 0.7f, -6f, 1.2f);
                p.Form = 2;
                p.Targetable = false;
                Lamp(p.T, Foundry.Lathe("enforcer tensioner lamp", 12, new Vector2(-0.5f, 0.3f), new Vector2(-0.42f, 0.56f), new Vector2(0.42f, 0.56f), new Vector2(0.5f, 0.3f)), Vector3.zero);
                for (int e = -1; e <= 1; e += 2) Smith.Bit(p.T, "Collar", Foundry.Lathe("enforcer tensioner", 12, new Vector2(-0.3f, 0.2f), new Vector2(-0.3f, 0.62f), new Vector2(0f, 0.76f), new Vector2(0.3f, 0.62f), new Vector2(0.3f, 0.2f)), steel, P(0f, 0f, e * 0.75f));
                for (int k = 0; k < 3; k++) Smith.Bit(p.T, "Rod", MeshKit.Box(P(0.16f, 0.16f, 1.6f)), dark, Quaternion.Euler(0f, 0f, 120f * k) * P(0f, 0.66f, 0f));
                Ride(p, seats[i]);
                int n = i;
                // It is shot past the fist that it belongs to, from either side.
                Guard(new When(_ => heaving > 0.3f && Down(n), null, _ => Beside(n)), p);
            }
        }

        /// <summary>A cuff on the back of a fist, and a plate over the knuckles.</summary>
        void Fit(Transform fist)
        {
            Transform w = Smith.Node(fist, "Cuff");
            Smith.Bit(w, "Socket", Foundry.Lathe("enforcer fist cuff", 14, new Vector2(-1.3f, 0.16f), new Vector2(-1.1f, 0.42f), new Vector2(-0.5f, 0.72f), new Vector2(0.2f, 0.78f), new Vector2(0.3f, 0.5f)), livery);
            for (int k = 0; k < 4; k++) Smith.Bit(w, "Lug", MeshKit.Box(P(0.3f, 0.26f, 0.8f)), steel, Quaternion.Euler(0f, 0f, 90f * k) * P(0f, 0.74f, -0.3f), P(0f, 0f, 90f * k));
            Kitbash.Join(w);
        }

        bool Down(int i) => punches[i] != null && !punches[i].Dead && !punches[i].Over && punches[i].Struck;

        float Beside(int i)
        {
            if (!Down(i)) return float.NaN;
            // On the side you are, unless the cable comes in too far round from there.
            float a = punches[i].Angle(), side = Tunnel.Delta(a, G.Player.Angle) < 0f ? -0.46f : 0.46f;
            if (Mathf.Abs(Tunnel.Delta(AimAt(tensioners[i]), a + side)) > 0.54f) side = -side;
            return Tunnel.Wrap(a + side);
        }

        // ---------------------------------------------------------------- how it hangs

        protected override void PoseSecond(float dt)
        {
            if (!reft)
            {
                foreach (Transform f in fists) Show(f, false);
                foreach (Part p in tensioners) Show(p.T, false);
                return;
            }
            if (away) return;
            float t = FightTime;
            bool dying = State == St.Dying;
            if (!dying)
            {
                heaving = Mathf.MoveTowards(heaving, heaveTo, dt * 2.5f);
                float s = Tunnel.EaseInOut(slung);
                // It hangs where its cables hold it, and with one gone it hangs away from that corner.
                Vector3 pull = Vector3.zero;
                for (int i = 0; i < Fists; i++) if (cut[i]) pull -= Forge.Polar(Corner(i), 0.8f);
                sag = Vector3.Lerp(sag, pull, 1f - Mathf.Exp(-dt * 2f));
                Vector3 hang = P(0.7f * Mathf.Sin(t * 0.62f), 0.5f * Mathf.Sin(t * 0.9f + 1f), 0f) + sag + P(0f, 0f, 0.5f * heaving * Mathf.Sin(t * 13f) + 1.2f * heaving);
                rig.localPosition = Vector3.Lerp(rig.localPosition, Vector3.Lerp(P(0f, 0.6f, 1f), hang, s), 1f - Mathf.Exp(-dt * 6f));
                // Bow to you, rolled by whichever way it was swung last.
                Quaternion bow = Quaternion.LookRotation(P(0f, -0.3f, -0.95f), P(0f, 0.95f, -0.3f));
                Quaternion turn = Quaternion.Euler(6f * Mathf.Sin(t * 0.8f) - 7f * heaving, 7f * Mathf.Sin(t * 0.53f), 9f * Mathf.Sin(t * 0.62f + 1.2f) - sag.x * 9f) * Quaternion.Slerp(Rest, bow, s);
                rig.localRotation = Quaternion.Slerp(rig.localRotation, turn, 1f - Mathf.Exp(-dt * 5f));
                for (int i = 0; i < 2; i++) if (PlayerReady) guns[i].Track(G.Player.Position);
                for (int i = 0; i < drives.Length; i++) drives[i].localScale = P(1f, 1f, 0.6f + 0.6f * heaving + 0.1f * Mathf.Sin(t * 23f + i));
                foreach (Side a in sides)
                {
                    float spin = Turning && !strung ? -22f : heaving > 0.1f ? 4f + 7f * Mathf.Max(0f, Mathf.Sin(t * 9f)) : 0.8f * Mathf.Sin(t * 0.8f + a.S);
                    a.Wind = Mathf.Lerp(a.Wind, spin, 1f - Mathf.Exp(-dt * 6f));
                    a.Drum.Rotate(a.Wind * Mathf.Rad2Deg * dt, 0f, 0f, Space.Self);
                }
            }
            for (int i = 0; i < Fists; i++) PoseLimb(i, dt, dying);
        }

        void PoseLimb(int i, float dt, bool dying)
        {
            whip[i] = Mathf.MoveTowards(whip[i], 0f, dt * 1.3f);
            if (cut[i] || !fists[i].gameObject.activeSelf) { ropes[i].Hide(); Show(tensioners[i].T, false); return; }
            float t = FightTime, corner = Corner(i) + 0.05f * Mathf.Sin(t * 0.7f + i * 2f), quick = 7f, close = 0.4f;
            Side side = sides[DrumOf(i)];
            Vector3 root = side.Drum.TransformPoint(P(i % 2 == 0 ? 0.5f : -0.5f, 0f, 0f)) + Forge.Polar(corner, 1.1f);
            // Holding on by the wall outside the ring, well off from it.
            Vector3 to = Forge.Polar(corner, 11.2f, Mathf.Max(5.5f, CurrentZ - 7f)), look = Forge.Polar(corner, 1f, -0.2f);
            LimbBlow b = punches[i];
            if (b != null && !b.Dead && !dying)
            {
                float a = b.Angle(), down = b.Down, up = b.Raised;
                Vector3 drawn = Forge.Polar(a, 4.2f, CurrentZ - 3.5f), struck = Forge.Polar(a, 8.4f, 0.5f);
                to = Vector3.Lerp(to, Vector3.Lerp(drawn, struck, down), up);
                look = Vector3.Slerp(look, (struck - drawn).normalized, up);
                close = Mathf.Lerp(0.4f, 1f, up);
                quick = down > 0f ? 50f : 9f;
                if (heaving > 0f) to += Forge.Polar(a, 0.12f * heaving * Mathf.Sin(t * 37f + i), 0f);
            }
            if (dying) { to = rig.TransformPoint(P(side.S * 3f, 0.6f, 2f - 2.4f * (i / 2))); quick = 2.2f; close = 1f; }
            float paid = Tunnel.EaseInOut(unwound);
            to = Vector3.Lerp(fistAt[i], to, Turning && !strung ? paid : 1f);
            fistAt[i] = Vector3.Lerp(fistAt[i], to, 1f - Mathf.Exp(-dt * quick));
            clench[i] = Mathf.MoveTowards(clench[i], close, dt * 6f);
            for (int k = 0; k < 4; k++) if (grip[i, k] != null) grip[i, k].Aim = Mathf.Lerp(40f, -20f, clench[i]);
            fists[i].position = fistAt[i];
            fists[i].rotation = Quaternion.Slerp(fists[i].rotation, Quaternion.LookRotation(look, Vector3.back), 1f - Mathf.Exp(-dt * 9f));
            fists[i].localScale = Vector3.one * Mathf.Lerp(1f, 1.45f, paid);

            // The cable: taut when it heaves, and otherwise with a wave running down it that is worse after a snatch.
            Vector3 end = fists[i].TransformPoint(P(0f, 0f, -1.2f)), line = end - root, across = Vector3.Cross(line, Vector3.forward).normalized, over = Vector3.Cross(across, line).normalized;
            if (line.sqrMagnitude < 0.01f) { ropes[i].Hide(); return; }
            float loose = (1f - heaving) * (0.28f + 1.5f * whip[i]);
            Vector3 At(float u) => root + line * u + (across * Mathf.Sin(u * 9f - t * 6f + i) + over * (0.7f * Mathf.Cos(u * 7f - t * 5f + i))) * (loose * Mathf.Sin(u * Mathf.PI)) + Vector3.down * (loose * 2f * u * (1f - u));
            ropes[i].Begin(root);
            for (int k = 1; k <= Lengths; k++) ropes[i].To(k == Lengths ? end : At(k / (float)Lengths));
            ropes[i].End();
            seats[i].position = At(0.62f);
            seats[i].rotation = Quaternion.LookRotation(line);
            Show(tensioners[i].T, strung && !dying && tensioners[i].Alive);
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => lifted > 0.6f), Core);
            liftUntil = lifted = 0f;
            CoreOpen = false;
            if (volley != null) foreach (SealedSlice s in volley.Slices) if (s != null) s.LetGo();
            foreach (Side a in sides) { a.Out = false; a.Claw.gameObject.SetActive(true); }
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.45f);
            // The drums run; the cables bite into the arms they lie along, and the arms are dragged out straight, shaking.
            for (float t = 0f; t < 0.95f; t += Time.deltaTime)
            {
                foreach (Side a in sides)
                {
                    a.Drum.Rotate(-(8f + 24f * t) * Mathf.Rad2Deg * Time.deltaTime, 0f, 0f, Space.Self);
                    a.Arm.Reach = P(a.S * (6.6f + 5f * t), -3.6f + 2.4f * t, 6.8f - 1.5f * t) + Random.insideUnitSphere * (0.7f * t);
                    float tight = 0.5f * (1f - t);
                    a.Line.Begin(a.Drum.position + rig.up * 1.15f);
                    a.Line.Sag(a.Elbow.position + a.Elbow.parent.up * 0.5f, Vector3.down * tight, 3);
                    a.Line.Sag(a.Wrist.position, Vector3.down * tight, 3);
                    a.Line.End();
                    if (Random.value < Time.deltaTime * 14f) Effects.I.Sparks(a.Elbow.position, Red, 4);
                }
                Juice.I.Shake(0.02f + 0.06f * t);
                yield return null;
            }
            // Fists 2 and 3 are the old grapples; 0 and 1 come up out of the drums' own bays.
            for (int n = 0; n < 2; n++)
            {
                Side a = sides[n];
                int i = n == 0 ? 3 : 2;
                Vector3 elbow = a.Elbow.position;
                fists[i].SetPositionAndRotation(a.Claw.position, a.Claw.rotation);
                a.Claw.SetParent(fists[i], true);
                for (int k = 0; k < 4; k++) grip[i, k] = a.Fingers[k];
                Fit(fists[i]);
                fistAt[i] = fists[i].position;
                fists[n].position = fistAt[n] = a.Drum.position;
                a.Line.Hide();
                // The bones have nothing to hold them any longer.
                Bones.Shed(a.Arm.T, P(-a.S * 6f, -4f, 2f), 2.6f);
                Vfx.I.Fireball(elbow, 2f, Sight);
                Effects.I.Debris(elbow, new Color(0.4f, 0.4f, 0.45f), 12, 2.4f);
                AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.8f + 0.15f * n);
                Juice.I.Shake(0.5f);
                Bones.Jolt(1.5f);
                if (n == 0) { reft = true; foreach (Transform f in fists) f.gameObject.SetActive(false); }
                fists[i].gameObject.SetActive(true);
                whip[i] = 1f;
                yield return Wait(0.22f);
            }
            for (int i = 0; i < 2; i++) { fists[i].gameObject.SetActive(true); whip[i] = 1f; }
            // Out to the four corners, and one after another they take hold.
            yield return Over(1.05f, e => { unwound = e; slung = e * 0.4f; });
            unwound = 1f;
            strung = true;
            for (int i = 0; i < Fists; i++)
            {
                Rehang.Clang(fistAt[i], Red, 0.6f);
                whip[i] = 0.6f;
                tensioners[i].T.gameObject.SetActive(true);
                Bones.Jolt(0.5f);
                yield return Wait(0.1f);
            }
            yield return Over(0.55f, e => slung = 0.4f + 0.6f * e);
            // It tries its weight on them.
            heaveTo = 1f;
            AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.4f);
            yield return Wait(0.4f);
            heaveTo = 0f;
            Vfx.I.Warp(rig.position, Red, 3.2f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.55f);
            Juice.I.Shake(0.5f); Juice.I.Flash(Red, 0.12f);
            foreach (Part p in tensioners) p.Targetable = true;
            yield return Wait(0.35f);
        }

        // ---------------------------------------------------------------- what it does

        int Left { get { int n = 0; for (int i = 0; i < Fists; i++) if (!cut[i]) n++; return n; } }

        protected override IEnumerator SecondRound()
        {
            if (Left > 0)
            {
                yield return Punch();
                yield return Heave(Halved ? 2.2f : 2.5f);
            }
            int falls = Halved || Left == 0 ? 2 : 1;
            for (int i = 0; i < falls; i++) yield return HaulDown(i == falls - 1 ? 3f : 1.7f);
            yield return AimedBurst(Shoot, Halved ? 4 : 3, 0.2f, 15f);
            yield return Wait(0.5f);
        }

        /// <summary>Would a fist here leave you a way out? Only the ones that are in the ring or on their way count.</summary>
        bool Fair(float at)
        {
            const float Need = Knuckles / Tunnel.RingRadius + 0.55f;
            bool right = true, left = true;
            for (int i = 0; i < Fists; i++)
            {
                if (punches[i] == null || punches[i].Dead || punches[i].Over) continue;
                float off = Tunnel.Delta(at, punches[i].Angle());
                if (off >= 0f && off < Need + Knuckles / Tunnel.RingRadius) right = false;
                if (off <= 0f && -off < Need + Knuckles / Tunnel.RingRadius) left = false;
            }
            return right || left;
        }

        /// <summary>One fist after another into the lane you are in; each stays in.</summary>
        IEnumerator Punch()
        {
            Warn();
            float every = Halved ? 0.62f : 0.78f, stay = every * Left + (Halved ? 3.1f : 3.4f);
            for (int n = 0, done = 0; n < Fists; n++)
            {
                // The one whose corner is nearest to you, of those still up.
                int best = -1;
                float at = PlayerReady ? G.Player.Angle : Corner(n);
                if (!Fair(at)) at = Tunnel.Wrap(at + Mathf.PI);
                for (int i = 0; i < Fists; i++)
                {
                    if (cut[i] || punches[i] != null && !punches[i].Dead && !punches[i].Over) continue;
                    if (best < 0 || Mathf.Abs(Tunnel.Delta(Corner(i), at)) < Mathf.Abs(Tunnel.Delta(Corner(best), at))) best = i;
                }
                if (best < 0) break;
                if (Fair(at))
                {
                    punches[best] = Blow(at, 0f, Knuckles, 1f, stay - every * done, 6.2f, 11f, 0f);
                    done++;
                    AudioHub.I.Play(Sfx.Flick, 0.7f, 0.6f);
                    StartCoroutine(Land(best));
                }
                yield return Wait(every);
            }
            yield return Wait(1f);
        }

        IEnumerator Land(int i)
        {
            yield return Wait(1f);
            if (cut[i] || !Down(i)) yield break;
            whip[i] = 1f;
            Rehang.Clang(fistAt[i], Red, 0.7f);
        }

        /// <summary>All of them in, it leans back on the cables and heaves.</summary>
        IEnumerator Heave(float seconds)
        {
            bool any = false;
            for (int i = 0; i < Fists; i++) any |= Down(i);
            if (!any) yield break;
            heaveTo = 1f;
            AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.45f);
            int was = Left;
            for (float t = 0f, next = 0.7f; t < seconds && Left > 0; t += Time.deltaTime)
            {
                if (t > next) { next += 0.7f; Bones.Jolt(0.4f); Juice.I.Shake(0.12f); AudioHub.I.Play(Sfx.Hit, 0.4f, 0.45f); }
                yield return null;
            }
            heaveTo = 0f;
            // They come out all together, and it goes back with them, further if it has lost one.
            for (int i = 0; i < Fists; i++) { punches[i]?.LetGo(); whip[i] = 1f; }
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.6f);
            yield return Wait(was > Left ? 0.8f : 0.5f);
        }

        /// <summary>The far cables pay out, the near ones wind in, and the whole ship comes down on your lane. It is slow to get up from it.</summary>
        IEnumerator HaulDown(float bare)
        {
            const float warn = 1.3f;
            Warn();
            float at = PlayerReady ? G.Player.Angle : 0f;
            fall = Blow(at, 0f, 3.6f, warn, 0.6f, 3f, 12.5f, 0f);
            BodyAngle = at;
            float from = CurrentZ;
            for (float t = 0f; t < warn; t += Time.deltaTime)
            {
                // Drawn back and to the far side first.
                float back = Tunnel.EaseInOut(t / (warn - 0.3f)), go = Mathf.Clamp01((t - warn + 0.24f) / 0.24f);
                BodyOut = Mathf.Lerp(-0.22f * back, 0.6f, go * go);
                CurrentZ = Mathf.Lerp(Mathf.Lerp(from, Z + 2f, back), 4.6f, go * go);
                yield return null;
            }
            BodyOut = 0.6f; CurrentZ = 4.6f;
            Vector3 where = Tunnel.Ring(at);
            Effects.I.Debris(where, new Color(0.4f, 0.4f, 0.45f), 14, 2.4f);
            Vfx.I.Fireball(where, 1.8f, Sight);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.6f);
            Juice.I.Shake(0.6f);
            Bones.Jolt(1.3f);
            for (int i = 0; i < Fists; i++) whip[i] = 1f;
            yield return Wait(0.3f);
            // Off the ring at once, and then it hangs there on that side with the visor up.
            liftUntil = FightTime + bare;
            yield return Over(0.6f, e => { CurrentZ = Mathf.Lerp(4.6f, 10f, e); BodyOut = Mathf.Lerp(0.6f, 0.5f, e); });
            yield return Wait(Mathf.Max(0.1f, bare - 0.6f));
            float z = CurrentZ, o = BodyOut;
            yield return Over(0.7f, e => { CurrentZ = Mathf.Lerp(z, Z, e); BodyOut = Mathf.Lerp(o, 0f, e); });
            CurrentZ = Z; BodyOut = 0f;
            yield return Wait(0.2f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            for (int i = 0; i < Fists; i++)
            {
                if (tensioners[i] != p) continue;
                cut[i] = true;
                punches[i]?.LetGo();
                Vector3 at = seats[i].position;
                Vfx.I.Fireball(at, 1.8f, Red);
                for (int k = 0; k < 5; k++) Effects.I.Sparks(Vector3.Lerp(at, fistAt[i], k / 4f), Red, 6);
                Bones.Shed(fists[i], Forge.Polar(Corner(i), 7f, -1f) + Vector3.up * 2f, 2.6f);
                AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.1f);
                Juice.I.Shake(0.4f);
                Bones.Jolt(1.2f);
                sides[DrumOf(i)].Wind = 30f;
            }
        }

        protected override void OnSecondHalved()
        {
            Vfx.I.Fireball(rig.TransformPoint(P(-2.4f, 1.4f, -3f)), 2f, Sight);
            for (int i = 0; i < Fists; i++) whip[i] = 1f;
            Bones.Jolt(1.6f);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
        }

        /// <summary>The limbs hang on the boss itself and not on its hull, so they are put away with it.</summary>
        void PutAway()
        {
            away = true;
            for (int i = 0; i < Fists; i++) { fists[i].gameObject.SetActive(false); ropes[i].Hide(); }
        }
    }
}
