using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Wrecker without its arms (RSG-T313). They let go of it one after another, and it takes the one hull it has left, its own: the battleship
    /// breaks down her length, and her two halves come round on folded beams, toothed on the inside, in front of the furnace. A crusher.
    /// A half swings out, hangs over a side of the ring, and shuts through it; or both do. Under a half that is raised, the furnace is
    /// bare from that side. The two rams on the bow end of each half can be shot out while it is in, and then it hangs.
    /// </summary>
    public sealed partial class Wrecker
    {
        const float Beam = 8.5f, Shut = 3.6f, Spread = 11.4f, In = -3f, Over = -7.5f, Slam = 0.2f, Clear = 0.35f;

        /// <summary>One half of the ship: a press. Its own x runs out from the middle, z down the tunnel; its teeth are at x 0.</summary>
        sealed class Press
        {
            public Transform T, Root;
            public Skeleton.Limb Limb;
            public readonly Part[] Rams = new Part[2];
            public LimbFall Run;
            public float Hold, Ang, Wide, WantWide, R, Along, Grip, Kick;
            public bool Slack;
            public bool Struck;
        }

        /// <summary>The furnace, from under a half that is raised or hangs broken.</summary>
        sealed class Under : Lock
        {
            public Wrecker Of;
            public override bool Open(Part p) { foreach (Press h in Of.halves) if (h.Slack || h.Wide > 0.5f) return true; return false; }
            public override float StandAt(Part p, KitBoss boss, ref bool roll)
            {
                // At its edge, not in the middle of where it will come down.
                float you = Of.G.Player.Angle, best = float.NaN;
                foreach (Press h in Of.halves)
                    if (h.Slack || h.Wide > 0.5f) { float a = h.Ang + (Tunnel.Delta(h.Ang, you) >= 0f ? 1.05f : -1.05f); if (float.IsNaN(best) || Mathf.Abs(Tunnel.Delta(you, a)) < Mathf.Abs(Tunnel.Delta(you, best))) best = a; }
                return best;
            }
        }

        /// <summary>A ram can be hit while its half is in close, where you can see the end of it.</summary>
        sealed class Close : Lock
        {
            public Wrecker Of;
            public override bool Open(Part p) { foreach (Press h in Of.halves) if (h.Rams[0] == p || h.Rams[1] == p) return !h.Slack && h.Wide < 0.4f; return false; }
        }

        readonly Press[] halves = new Press[2];
        readonly Vector3[] adrift = new Vector3[Count];
        readonly bool[] loose = new bool[Count], eaten = new bool[Count];
        Transform warship, scars, stern;
        float axis, born, heat;
        int feeding = -1;

        public override bool HasSecond => true;
        protected override int SecondCore => 70;
        protected override float SecondUptime => 0.45f;

        // ---------------------------------------------------------------- the halves

        void BuildCrusher()
        {
            stern = Slipway.Joint(body, "Stern", new Vector3(0f, 0f, 7.6f));
            Slipway.Warship(stern, "VoidWhale", 7, 9.5f, new Vector3(4.8f, 4.4f, 9.5f), new Color(3f, 3f, 3.1f), hull, dark);
            for (int s = -1; s <= 1; s += 2) Slipway.Bit(stern, "Torn frame", Foundry.Rod("wrecker torn frame" + s, 5, 0.24f, 0.08f, new Vector3(s * 1.6f, 0.4f, -2.8f), new Vector3(s * 2.8f, 1.1f, -1f), new Vector3(s * 3.3f, 1.9f, 1.4f), new Vector3(s * 2.9f, 2.7f, 3.4f)), trim);
            stern.gameObject.SetActive(false);
            for (int i = 0; i < 2; i++) BuildHalf(i);
            Guard(new Close { Of = this }, halves[0].Rams[0], halves[0].Rams[1], halves[1].Rams[0], halves[1].Rams[1]);
        }

        void BuildHalf(int i)
        {
            var h = halves[i] = new Press { Ang = i * Mathf.PI, R = 0.2f, Along = 9.4f };
            Transform p = h.T = Slipway.Joint(body, "Half");
            Transform side = Slipway.Warship(p, "VoidWhale", 11, 14f, new Vector3(4.2f, 9.2f, 13.4f), new Color(3f, 3f, 3.1f), hull, dark);
            side.localPosition = new Vector3(2.5f, 0f, 0f);
            Slipway.Bit(p, "Bulkhead", Foundry.Hull("wrecker bulkhead", Slipway.Rib(-6.3f, 0.7f, 7.4f, 0.24f), Slipway.Rib(-5.6f, 0.9f, 8.8f, 0.3f), Slipway.Rib(5.6f, 0.9f, 8.8f, 0.3f), Slipway.Rib(6.3f, 0.7f, 7.4f, 0.24f)), dark, new Vector3(0.45f, 0f, 0f));
            Mesh tooth = Foundry.Hull("wrecker press tooth", Slipway.Rib(-0.1f, 1.25f, 1.5f, 0.22f), Slipway.Rib(0.5f, 1.05f, 1.3f, 0.2f), Slipway.Rib(1.2f, 0.22f, 1.1f, 0.06f));
            // The teeth of the one stand between the teeth of the other.
            for (int row = 0; row < 4; row++)
                for (int k = 0; k < 5; k++)
                    Slipway.Bit(p, "Tooth", tooth, (row + k) % 3 == 0 ? trim : steel, new Vector3(0.05f, (row - 1.5f) * 2.15f, (k - 2f) * 2.5f + (i == 0 ? -0.6f : 0.6f)), new Vector3(0f, -90f, 0f));
            for (int row = 0; row < 3; row++) Slipway.Bit(p, "Embers", MeshKit.Box(new Vector3(0.12f, 0.12f, 10.6f)), ember, new Vector3(-0.02f, (row - 1f) * 2.15f, 0f));
            for (int k = 0; k < 6; k++)
            {
                // Her frames, seen from outside where the plating has gone.
                float z = (k - 2.5f) * 2.1f, bow = 0.25f * Mathf.Sin(k * 2.3f + i);
                Slipway.Bit(p, "Rib", Foundry.Rod("wrecker half rib" + k + i, 5, 0.2f, 0.12f, new Vector3(0.7f, 4.5f, z), new Vector3(3.6f, 4.2f + bow, z), new Vector3(4.9f + bow, 1.4f, z), new Vector3(4.8f, -1.6f, z + bow), new Vector3(3.4f, -4.3f, z), new Vector3(0.7f, -4.5f, z)), k % 2 == 0 ? steel : trim);
            }
            for (int e = -1; e <= 1; e += 2)
            {
                Slipway.Of("SpaceExcalibur_Armor_02", trim).Fill(0.5f, 3f, 4f).Put(p, new Vector3(4.6f, e * 2.4f, -3f), new Vector3(0f, 0f, e * 18f));
                Slipway.Works("VoidWhale_Parts_Pipe", 0.4f).Fill(0.34f, 9f, 0.34f).Put(p, new Vector3(1.6f, e * 4.7f, 0f), new Vector3(90f, 0f, 0f));
                // The ram that shuts it, end on to you.
                Transform seat = Slipway.Joint(p, "Ram Seat", new Vector3(2.3f, e * 2.4f, -6.9f));
                Slipway.Works("Cylinderical_CoreShort", 0.42f).Fill(1.9f, 1.9f, 1.6f).Put(seat, new Vector3(0f, 0f, 0.5f));
                Slipway.Bit(seat, "Rim", Slipway.Turned("wrecker ram rim", 14, -0.35f, 0.62f, -0.35f, 0.98f, 0.1f, 1.08f, 0.4f, 0.98f, 0.4f, 0.62f), steel);
                Part r = h.Rams[(e + 1) / 2] = WeakPoint("Ram " + (i * 2 + (e + 1) / 2 + 1), 0f, 0.28f, 13, Open, 1f, 0f, 1.2f);
                r.Form = 2;
                r.Targetable = false;
                Ride(r, seat);
                Lamp(r.T, Slipway.Turned("wrecker ram eye", 14, -0.5f, 0f, -0.46f, 0.3f, -0.3f, 0.58f, -0.1f, 0.6f, -0.1f, 0f), Vector3.zero);
                for (int k = 0; k < 4; k++) Lamp(r.T, MeshKit.Box(new Vector3(0.14f, 0.5f, 0.16f)), Slipway.Polar(k * Mathf.PI * 0.5f + 0.785f, 0.82f, -0.42f)).localRotation = Quaternion.Euler(0f, 0f, k * 90f - 45f);
                r.T.gameObject.SetActive(false);
            }
            Kitbash.Join(p);

            // The beam it hangs on, folded in the middle, made fast behind the collar.
            Transform upper = h.Root = Slipway.Joint(body, "Beam", Slipway.Polar(h.Ang, 3.1f, 3f)), lower = Slipway.Joint(upper, "Fore Beam", new Vector3(0f, 0f, Beam)), hand = Slipway.Joint(lower, "Beam Foot", new Vector3(0f, 0f, Beam));
            Mesh keel = Foundry.Hull("wrecker press beam", Slipway.Rib(0.2f, 1.1f, 1.3f, 0.24f), Slipway.Rib(2.4f, 0.9f, 1.6f, 0.26f), Slipway.Rib(6.4f, 0.8f, 1.2f, 0.22f), Slipway.Rib(8.2f, 0.9f, 0.9f, 0.22f));
            foreach (Transform t in new[] { upper, lower })
            {
                Slipway.Bit(t, "Keel", keel, t == upper ? trim : hull);
                Slipway.Of("Cylinderical_Joint", steel).Fill(1.8f, 2f, 1.8f).Put(t);
                for (int k = 0; k < 5; k++) for (int e = -1; e <= 1; e += 2) Slipway.Bit(t, "Frame", Foundry.Hull("wrecker frame", Slipway.Rib(-0.1f, 0.14f, 1f, 0.04f), Slipway.Rib(0.1f, 0.14f, 1f, 0.04f)), steel, new Vector3(e * 0.48f, 0f, 2.4f + k * 1.1f));
                Slipway.Works("StriderOx_Arm", 0.42f).Fill(1.2f, 1.4f, 3.4f).Put(t, new Vector3(0f, 0.35f, 2.6f));
            }
            Slipway.Of("Cylinderical_Joint", steel).Fill(1.5f, 1.9f, 1.5f).Put(hand);
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            h.Limb = Bones.Arm(upper, lower, hand, 7f, 0.9f);
            Slipway.Ram(Bones, upper, new Vector3(0f, 1f, Beam - 3.2f), lower, new Vector3(0f, 0.8f, 2.4f), 0.24f, dark, steel);
            p.gameObject.SetActive(false);
            upper.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Become.Clear(G);
            Guard(new Under { Of = this }, Core);
            StopSights();
            pull.gameObject.SetActive(false);
            pulling = 0f; leading = null; seized = true; SpinSpeed = 0f;
            axis = 0f;
            frame.Kick(new Vector3(0f, -2f, 2f), new Vector3(20f, 0f, 30f));
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.4f);
            yield return Wait(0.3f);
            // Every ship it had taken goes, claw last.
            for (int n = 0; n < Count; n++)
            {
                int i = n == Count - 1 ? System.Array.IndexOf(arms, claw) : System.Array.IndexOf(arms, claw) == n ? Count - 1 : n;
                LetGo(i);
                yield return Wait(0.15f);
            }
            yield return Wait(0.2f);
            // And then she cracks, from the bays aft.
            for (int k = 0; k < 6; k++)
            {
                Vector3 at = body.TransformPoint(new Vector3(0.4f * Mathf.Sin(k * 2f), 2.6f - 0.3f * k, -0.5f + 2.6f * k));
                Vfx.I.Fireball(at, 1.1f, Ember);
                Effects.I.Sparks(at, Ember, 7);
                frame.Kick(Random.insideUnitSphere * 2f, new Vector3(0f, 0f, k % 2 == 0 ? 22f : -22f));
                AudioHub.I.Play(Sfx.Hit, 0.9f, 0.32f + 0.04f * k);
                Juice.I.Shake(0.1f + 0.03f * k);
                yield return Wait(0.11f);
            }
            Break();
            yield return Become.Over(1.55f, t => born = t);
            // Shut once, to see that it does.
            foreach (Press h in halves) StartCoroutine(Bite(h, 0.16f, 0.35f));
            yield return Wait(0.16f);
            Clang(CentrePos + Vector3.back * 4f, 1f);
            yield return Wait(0.75f);
            foreach (Press h in halves) foreach (Part r in h.Rams) r.Targetable = true;
        }

        void LetGo(int i)
        {
            Arm a = arms[i];
            a.Dropped = true; a.Hot = a.Busy = false;
            Vector3 at = a.Upper.position;
            Become.Give(at, Ember, 1.5f);
            loose[i] = true;
            float out_ = Spin + a.Offset;
            adrift[i] = Slipway.Polar(out_, 5f, 11f + 1.5f * (i % 3));
            a.Limb.Kick(Slipway.Polar(out_ + 1.2f, 12f, 4f));
            frame.Kick(Slipway.Polar(out_, -1.5f), new Vector3(0f, 0f, i % 2 == 0 ? 16f : -16f));
            Juice.I.Shake(0.2f);
        }

        void Break()
        {
            Vector3 at = body.TransformPoint(new Vector3(0f, 0.7f, 7f));
            Vfx.I.Fireball(at, 6f, Ember);
            Vfx.I.Fireball(CentrePos, 3.4f, Ember);
            Effects.I.Shock(CentrePos, Ember, 14f, 0.7f);
            Breakup.I.Wreck(scars, at, new Vector3(0f, 0f, 8f), 1.8f, 2.2f, 0.4f, 40);
            scars.gameObject.SetActive(false);
            warship.gameObject.SetActive(false);
            stern.gameObject.SetActive(true);
            foreach (Press h in halves)
            {
                h.T.gameObject.SetActive(true);
                h.Root.gameObject.SetActive(true);
                foreach (Part r in h.Rams) r.T.gameObject.SetActive(true);
                // Taken up at once, not swung in from wherever the beam was last.
                h.Limb.Reach = Slipway.Polar(h.Ang, h.R + 4.7f, h.Along);
                h.Limb.At.Set(h.Limb.Reach);
            }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(1f); Juice.I.Flash(Ember, 0.3f);
        }

        void Clang(Vector3 at, float size)
        {
            Effects.I.Sparks(at, Ember, Mathf.RoundToInt(12 * size));
            Effects.I.Shock(at, Ember, 5f * size, 0.35f);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.3f);
            Juice.I.Shake(0.45f * size);
        }

        // ---------------------------------------------------------------- how it moves

        void PoseCrusher(float dt)
        {
            heat = Mathf.MoveTowards(heat, 0f, dt * 0.8f);
            if (State == St.Fight && !Turning)
            {
                axis = Tunnel.Wrap(axis + 0.12f * dt);
                CoreOpen = true;       // the halves over it are its only door
            }
            collar.localRotation = Quaternion.Euler(0f, 0f, axis * Mathf.Rad2Deg);
            foreach (Skeleton.Hinge s in shutters) s.Aim = 108f;
            for (int f = 0; f < 4; f++) { knuckles[f].Aim = -10f; talons[f].Aim = -20f; }
            foreach (Press h in halves) Place(h, dt);
            for (int i = 0; i < Count; i++) Adrift(i, dt);
        }

        void Place(Press h, float dt)
        {
            if (!h.T.gameObject.activeSelf) return;
            int me = h == halves[0] ? 0 : 1;
            h.Kick = Mathf.MoveTowards(h.Kick, 0f, dt * 2.5f);
            bool run = h.Run != null && !h.Run.Dead && !h.Slack;
            float shake = 0.12f * h.Kick * Mathf.Sin(FightTime * 60f);
            if (h.Slack)
            {
                // Its own weight has it: out at the end of the beam, well behind the ring.
                float low = -Mathf.PI * 0.5f + (me == 0 ? 0.75f : -0.75f);
                h.Ang = Tunnel.Wrap(h.Ang + Tunnel.Delta(h.Ang, low) * (1f - Mathf.Exp(-1.6f * dt)));
                h.R = Mathf.Lerp(h.R, 8.4f + 0.4f * Mathf.Sin(FightTime * 1.3f + me), 1f - Mathf.Exp(-2f * dt));
                h.Along = Mathf.Lerp(h.Along, 4.5f, 1f - Mathf.Exp(-2.4f * dt));
            }
            else if (run)
            {
                float left = h.Run.Until;
                h.Wide = Mathf.MoveTowards(h.Wide, left > -h.Hold + Clear ? 1f : 0f, dt * (left > 0f ? 1.5f : 4f));
                if (left > 0f)
                {
                    h.Struck = false;
                    h.Ang = Tunnel.Wrap(h.Ang + Mathf.Clamp(Tunnel.Delta(h.Ang, h.Run.At()), -6f * dt, 6f * dt));
                    float o = h.Wide, up = Mathf.Lerp(Shut, Spread, Tunnel.EaseInOut(o * 1.5f)), fore = Mathf.Lerp(In, Over, Tunnel.EaseInOut(o * 1.5f - 0.5f));
                    // It draws back a little further before it comes.
                    up += 1.1f * Tunnel.EaseInOut(1f - (left - Slam) / 0.4f) * Mathf.Clamp01(left / Slam);
                    float k = 1f - Mathf.Clamp01(left / Slam);
                    h.R = Mathf.Lerp(up, 2.4f, k * k);
                    h.Along = fore;
                }
                else
                {
                    if (!h.Struck) { h.Struck = true; h.Kick = 1f; Clang(Tunnel.Ring(h.Run.At()) * 0.6f, 0.9f); }
                    h.Ang = h.Run.At();
                    h.R = 2.4f;
                    h.Along = Mathf.Lerp(Over, In, Tunnel.EaseInOut((-left - h.Hold + Clear) / Clear));
                    if (Random.value < 0.4f) Effects.I.Sparks(Tunnel.Ring(h.Ang + Random.Range(-0.5f, 0.5f)), Ember, 1);
                }
            }
            else
            {
                h.Run = null;
                h.Wide = Mathf.MoveTowards(h.Wide, h.WantWide, dt * 1.6f);
                float o = h.Wide, r = Mathf.Lerp(Shut + 0.25f * Mathf.Sin(FightTime * 1.7f), Spread, Tunnel.EaseInOut(o * 1.5f)), z = Mathf.Lerp(In, Over, Tunnel.EaseInOut(o * 1.5f - 0.5f));
                r = Mathf.Lerp(r, 1.25f, h.Grip);
                float home = axis + me * Mathf.PI;
                if (born < 1f)
                {
                    // Out of the hull, round the collar by the outside, and in front of it.
                    float k = Become.Heavy(born, 0f, 0.92f), e = Mathf.Clamp01(k);
                    h.R = Mathf.Lerp(0.2f, r, k) + 4.2f * Mathf.Sin(e * Mathf.PI);
                    h.Along = Mathf.Lerp(9.4f, z, k);
                    h.Ang = Tunnel.Wrap(me * Mathf.PI + 0.35f * Mathf.Sin(e * Mathf.PI));
                }
                else
                {
                    h.R = Mathf.MoveTowards(h.R, r, dt * (h.Grip > 0f ? 60f : 16f));
                    h.Along = Mathf.MoveTowards(h.Along, z, dt * 16f);
                    h.Ang = Tunnel.Wrap(h.Ang + Mathf.Clamp(Tunnel.Delta(h.Ang, home), -2.6f * dt, 2.6f * dt));
                }
            }
            h.T.localPosition = Slipway.Polar(h.Ang, h.R + shake, h.Along);
            h.T.localRotation = Quaternion.Euler(0f, 0f, h.Ang * Mathf.Rad2Deg) * Quaternion.Euler(0f, h.Slack ? -24f : 0f, h.Slack ? 14f : 0f);
            // The fold of the beam stands aft of it and out.
            h.Root.localPosition = Slipway.Polar(axis + me * Mathf.PI + 0.5f * Tunnel.Delta(axis + me * Mathf.PI, h.Ang), 3.1f, 3f);
            h.Limb.Elbow = Vector3.forward + Slipway.Polar(h.Ang, 0.75f);
            h.Limb.Reach = h.T.localPosition + h.T.localRotation * new Vector3(4.7f, 0f, 1f);
        }

        /// <summary>What it let go of hangs about in the gorge behind it, turning over, until it is wanted.</summary>
        void Adrift(int i, float dt)
        {
            if (eaten[i]) return;
            Arm a = arms[i];
            Vector3 at = a.Upper.localPosition;
            if (!loose[i]) { a.Limb.Reach = at + Slipway.Polar(Spin + a.Offset, 4f, -4f); return; }
            if (i != feeding)
            {
                Vector3 rest = Slipway.Polar(Spin + a.Offset, 11.5f, 30f + 3f * (i % 3));
                adrift[i] = Vector3.Lerp(adrift[i], Vector3.ClampMagnitude(rest - at, 8f) * 0.5f, 1f - Mathf.Exp(-0.8f * dt));
                at += adrift[i] * dt;
                a.Upper.localPosition = at;
            }
            float turn = FightTime * (i % 2 == 0 ? 0.5f : -0.4f) + i;
            a.Limb.Reach = at + (i == feeding ? new Vector3(0f, 0f, 6f) : new Vector3(Mathf.Cos(turn) * 8f, Mathf.Sin(turn) * 8f, 5f));
        }

        IEnumerator Bite(Press h, float seconds, float hold)
        {
            float from = h.Grip;
            yield return Become.Over(seconds, t => h.Grip = Mathf.Lerp(from, 1f, t * t));
            h.Kick = 1f;
            yield return Wait(hold);
            yield return Become.Over(0.3f, t => h.Grip = 1f - Tunnel.EaseInOut(t));
        }

        // ---------------------------------------------------------------- what it does

        int Working2 => (halves[0].Slack ? 0 : 1) + (halves[1].Slack ? 0 : 1);

        LimbFall Strike(Press h, float warn, float stand, System.Func<float, float> course)
        {
            h.Hold = stand + Clear;
            h.Run = LimbFall.Create(G.HazardRoot, warn, h.Hold, 2f, 14f, 4.7f, course);
            G.AddHazard(h.Run);
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.4f);
            return h.Run;
        }

        protected override IEnumerator SecondRound()
        {
            if (Working2 == 0) { yield return Bare(); yield break; }
            yield return Hammer();
            yield return Wait(0.3f);
            for (int n = 0; n < 2; n++) yield return Crush(n);
            int next = Left();
            if (next >= 0 && Working2 == 2) yield return Feed(next);
            yield return Vent();
        }

        /// <summary>The halves in turn, each on where you are, the second up before the first has let go.</summary>
        IEnumerator Hammer()
        {
            int blows = Halved ? 6 : 4;
            float every = Working2 == 2 ? (Halved ? 0.9f : 1.05f) : 1.95f;
            LimbFall last = null;
            for (int n = 0; n < blows; n++)
            {
                Press h = halves[n % 2].Slack ? halves[1 - n % 2] : halves[n % 2];
                if (h.Slack) yield break;
                while (h.Run != null && !h.Run.Dead) yield return null;
                float a = G.Player.Angle;
                last = Strike(h, 1.2f, 0.12f, _ => a);
                if (Working2 < 2) n++;
                yield return Wait(every);
            }
            if (last != null) yield return Until(last);
        }

        /// <summary>Both at once from either side of you, and shut they turn: you go round with the gap.</summary>
        IEnumerator Crush(int n)
        {
            Warn();
            while (halves[0].Run != null && !halves[0].Run.Dead || halves[1].Run != null && !halves[1].Run.Dead) yield return null;
            float a = G.Player.Angle, way = n % 2 == 0 ? 1f : -1f, rate = Halved ? 1f : 0.65f, stand = Halved ? 1.5f : 1.1f;
            float Turned(float t) { float m = Mathf.Min(t, stand); return way * rate * Mathf.Max(0f, m - 0.25f * (1f - Mathf.Exp(-4f * m))); }
            LimbFall last = null;
            for (int i = 0; i < 2; i++)
            {
                if (halves[i].Slack) continue;
                float at = a + i * Mathf.PI;
                last = Strike(halves[i], 1.35f, stand, t => at + Turned(t));
            }
            if (last == null) yield break;
            axis = Tunnel.Wrap(a);
            yield return Until(last);
            yield return Wait(0.2f);
        }

        int Left() { for (int i = 0; i < Count; i++) if (loose[i] && !eaten[i] && arms[i].Upper.localPosition.z > 14f) return i; return -1; }

        /// <summary>It opens, one of the ships it let go of is drawn in from behind, and it shuts on her. What was in her comes out through the ring.</summary>
        IEnumerator Feed(int i)
        {
            Arm a = arms[i];
            foreach (Press h in halves) h.WantWide = 0.62f;
            feeding = i;
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.3f);
            Vector3 from = a.Upper.localPosition;
            yield return Become.Over(1.25f, t =>
            {
                float k = Tunnel.EaseInOut(t);
                a.Upper.localPosition = new Vector3(from.x, from.y, 0f) * (1f - k * k * k) + Vector3.forward * Mathf.Lerp(from.z, -5.5f, k * 0.5f + t * t * 0.5f);
            });
            foreach (Press h in halves) h.WantWide = 0f;
            float you = G.Player.Angle;
            // Shut on her in the time the burst takes to gather.
            Shockwave burst = Halved ? Wave(Ember, 0.85f, 0.75f, 0.42f, you + 0.9f, you - 1.7f) : Wave(Ember, 0.95f, 0.75f, 0.46f, you + 0.8f, you + 2.6f, you - 1.6f);
            yield return Wait(0.3f);
            foreach (Press h in halves) if (!h.Slack) StartCoroutine(Bite(h, 0.42f, 0.7f));
            yield return Wait(0.42f);
            Vector3 at = body.TransformPoint(a.Upper.localPosition);
            Breakup.I.Wreck(a.Upper, at, new Vector3(0f, 0f, 4f), 1.6f, 1.6f, 0.3f, 40);
            a.Upper.gameObject.SetActive(false);
            eaten[i] = true; feeding = -1;
            Vfx.I.Fireball(at, 3.2f, Ember);
            Clang(at, 1.3f);
            heat = 1f;
            yield return Until(burst);
            yield return Wait(0.2f);
        }

        /// <summary>It has to stand open to breathe: the furnace is bare from every side, and throws out what it can't burn.</summary>
        IEnumerator Vent()
        {
            foreach (Press h in halves) h.WantWide = 1f;
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.3f);
            yield return Wait(0.9f);
            for (int n = 0; n < (Halved ? 4 : 3); n++)
            {
                Hurl(G.Player.Angle + (n % 2 == 0 ? 0.12f : -0.12f), Ember, 1.1f, 12f, Halved ? (n % 2 == 0 ? 0.6f : -0.6f) : 0f);
                Vfx.I.Fireball(CentrePos + Vector3.back * 2.5f, 0.9f, Ember);
                yield return Wait(0.7f);
            }
            foreach (Press h in halves) h.WantWide = 0f;
            yield return Wait(0.6f);
        }

        /// <summary>Nothing left to shut: it burns.</summary>
        IEnumerator Bare()
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            yield return Until(Cone(G.Player.Angle - way * 1.2f, 0.4f, way * 1.9f, 2f, Ember, 1f));
            for (int n = 0; n < 2; n++) { Wave(Ember, 0.9f, 0.7f, 0.45f, G.Player.Angle + 0.9f, G.Player.Angle - 1.6f); yield return Wait(1.3f); }
        }

        void RamGone(Part p)
        {
            foreach (Press h in halves)
            {
                if (h.Rams[0] != p && h.Rams[1] != p) continue;
                Become.Give(p.T.position, Ember, 2f);
                h.Kick = 1f;
                frame.Kick(Slipway.Polar(h.Ang, 2.5f), new Vector3(0f, 0f, 30f));
                if (h.Rams[0].Alive || h.Rams[1].Alive) return;
                // Nothing holds it now. A half that is down on the ring lets go of it at once.
                h.Slack = true;
                h.Wide = h.WantWide = h.Grip = 0f;
                if (h.Run != null && !h.Run.Dead) h.Run.LetGo();
                Vfx.I.Fireball(h.T.position, 3f, Ember);
                AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.5f);
                Juice.I.Shake(0.6f);
            }
        }

        protected override void OnSecondHalved()
        {
            foreach (Press h in halves) h.Kick = 1f;
            Effects.I.Burst(CentrePos, Ember, 3f, 18, false);
        }

        // ---------------------------------------------------------------- the end

        /// <summary>The halves shut on the only thing left between them, a little further each time, and it goes on until there is nothing to shut on.</summary>
        IEnumerator DieCrushed()
        {
            foreach (Press h in halves) { h.Run = null; h.WantWide = 0f; h.Slack = false; h.Wide = Mathf.Min(h.Wide, 0.5f); }
            yield return Wait(0.45f);
            for (int n = 0; n < 3; n++)
            {
                foreach (Press h in halves) StartCoroutine(Bite(h, 0.18f, n == 2 ? 3f : 0.12f));
                yield return Wait(0.18f);
                Clang(CentrePos + Vector3.back * 2f, 0.8f + 0.25f * n);
                Vfx.I.Fireball(CentrePos + Vector3.back * 2f, 1.4f + 0.6f * n, Ember);
                yield return Wait(n == 2 ? 0.1f : 0.5f);
            }
            yield return Rupture(0.8f, 0.05f);
            Blast(6.5f);
        }
    }
}
