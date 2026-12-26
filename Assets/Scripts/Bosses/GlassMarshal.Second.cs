using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Glass Marshal without its glass (RSG-T313). The plates go to pieces and the ship behind them falls away; the frame draws in to a crown
    /// about the bare reactor, and the pieces close round it in one turning ring of blades, edge to edge. It sends them out in ranks, or
    /// lets a whole ring of them down onto yours with two gaps in it. A shot gets in only where blades are missing: out on an
    /// errand, or for good, once the points of the crown that herd them are shot out.
    /// </summary>
    public sealed partial class GlassMarshal
    {
        const int Blades = 24, Herders = 4;
        const float Orbit = 5.5f, Flight = 1.05f, HalfBlade = 1.35f;

        enum Duty { Loose, Orbit, Drawn, Flying, Ring, Home, Lost }

        sealed class Blade
        {
            public Transform T;
            public Duty On;
            public int Slot;
            public float Clock, Lane, Wind, Late;
            public Vector3 From;
            public Quaternion Turn;
        }

        /// <summary>The reactor can be hit wherever there is no blade before it.</summary>
        sealed class Veil : Lock
        {
            public override bool Open(Part p) => true;
            public override float StandAt(Part p, KitBoss boss, ref bool roll)
            {
                if (!(boss is GlassMarshal m)) return float.NaN;
                for (int k = 0; k <= Blades / 2; k++)
                    for (int s = -1; s <= 1; s += 2) { float a = m.G.Player.Angle + s * k * Tunnel.TwoPi / Blades; if (m.Gap(a)) return Tunnel.Wrap(a); }
                return float.NaN;
            }
        }

        readonly Blade[] blades = new Blade[Blades];
        readonly Part[] herders = new Part[Herders];
        Transform flagship;
        BladeFlight flight;
        float wheel, wheelRate = 0.35f, crowned, blazing;
        float ringLane, ringRate, ringClock, ringHold;
        bool ringed;

        public override bool HasSecond => true;
        protected override int SecondCore => 72;
        protected override float SecondUptime => 0.46f;

        void BuildVeil()
        {
            for (int i = 0; i < Blades; i++)
            {
                Transform t = NewNode("Blade");
                int kind = i % 3;
                float w = 0.95f - 0.12f * kind;
                // A long splinter of plate: a pale cutting edge, the violet of its face, and what was a band of light across it.
                Slipway.Bit(t, "Edge", Foundry.Hull("marshal splinter edge" + kind, Slipway.Rib(-HalfBlade, 0.12f, 0.03f, 0.01f), Slipway.Rib(-0.35f - 0.2f * kind, w + 0.14f, 0.06f, 0.02f), Slipway.Rib(0.55f, w * 0.75f + 0.12f, 0.05f, 0.02f), Slipway.Rib(HalfBlade + 0.12f, 0.03f, 0.02f, 0.005f)), edge);
                Slipway.Bit(t, "Face", Foundry.Hull("marshal splinter" + kind, Slipway.Rib(-HalfBlade + 0.05f, 0.06f, 0.08f, 0.02f), Slipway.Rib(-0.35f - 0.2f * kind, w, 0.2f, 0.07f), Slipway.Rib(0.55f, w * 0.75f, 0.17f, 0.06f), Slipway.Rib(HalfBlade, 0.03f, 0.05f, 0.01f)), kind == 1 ? mid : deep);
                Slipway.Bit(t, "Band", Foundry.Hull("marshal splinter band", Slipway.Rib(-0.2f, 0.6f, 0.05f, 0.02f), Slipway.Rib(0.2f, 0.52f, 0.05f, 0.02f)), bright, new Vector3(0f, 0.09f, -0.1f + 0.2f * kind), new Vector3(0f, 22f, 0f));
                Slipway.Bit(t, "Band", Foundry.Hull("marshal splinter band", Slipway.Rib(-0.2f, 0.6f, 0.05f, 0.02f), Slipway.Rib(0.2f, 0.52f, 0.05f, 0.02f)), bright, new Vector3(0f, -0.09f, -0.1f + 0.2f * kind), new Vector3(0f, 22f, 0f));
                Kitbash.Join(t);
                t.gameObject.SetActive(false);
                blades[i] = new Blade { T = t, Slot = i };
            }
            for (int i = 0; i < Herders; i++)
            {
                Part p = herders[i] = WeakPoint("Crown point " + (i + 1), 0f, 0.3f, 14, Bare, 1f, 0f, 1f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, plates[i * 2].Arm.Grip);
                // A point of the crown: a tall split spike on the wrist, with the light between its halves.
                Lamp(p.T, Foundry.Lathe("marshal herder", 8, new Vector2(-0.5f, 0.05f), new Vector2(-0.1f, 0.4f), new Vector2(0.5f, 0.32f), new Vector2(1.9f, 0f)), Vector3.zero);
                for (int k = 0; k < 3; k++)
                    MeshKit.Child(p.T, "Claw", Foundry.Rod("marshal crown claw", 5, 0.17f, 0f, new Vector3(0f, 0.3f, -0.4f), new Vector3(0f, 0.66f, 0.2f), new Vector3(0f, 0.56f, 1.2f), new Vector3(0f, 0.16f, 2.4f)), steel, Vector3.zero, new Vector3(0f, 0f, k * 120f));
                p.T.gameObject.SetActive(false);
            }
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Become.Clear(G);
            // Whatever is still in the lane goes to pieces where it is, and cuts nothing.
            foreach (Plate p in plates)
            {
                if (p.At != Where.Out) continue;
                Breakup.I.Wreck(p.T, p.T.position, new Vector3(0f, 0f, 6f), 1f, 1.2f, 0f, 8, 0f);
                p.T.gameObject.SetActive(false);
                p.At = Where.Gone;
            }
            turn = 0f;
            foreach (Plate p in plates) { p.Aside = p.Glare = p.Drawn = 0f; p.Gun.Rest(); }
            Guard(new Veil(), Core);
            Bones.Jolt(1.4f);
            yield return Wait(0.35f);
            // One plate after another goes white, and to three long splinters.
            for (int n = 0; n < Plates; n++)
            {
                int i = n * 3 % Plates;
                BreakPlate(i);
                yield return Wait(0.13f);
            }
            // The ship behind lets go of the frame.
            Become.Give(CentrePos + Vector3.forward * 4f, Violet, 2.2f);
            Bones.Shed(flagship, new Vector3(1.5f, -1f, 13f), 3.5f);
            frame.Kick(new Vector3(0f, 0f, -5f), new Vector3(26f, 0f, 30f));
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.6f);
            Juice.I.Shake(0.5f);
            yield return Wait(0.25f);
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.5f);
            for (int i = 0; i < Herders; i++) { herders[i].T.gameObject.SetActive(true); herders[i].T.localScale = Vector3.one * 0.05f; }
            yield return Become.Over(1.1f, t =>
            {
                crowned = Become.Heavy(t, 0f, 0.85f);
                foreach (Part p in herders) p.T.localScale = Vector3.one * Mathf.Max(0.05f, Become.Heavy(t, 0.35f, 1f));
            });
            // The splinters have hung where they broke. Now they all come.
            AudioHub.I.Play(Sfx.PowerUp, 0.8f, 0.6f);
            for (int i = 0; i < Blades; i++) { Send(blades[i], Duty.Home, 0f); blades[i].Late = 0.018f * i; }
            yield return Wait(1f);
            blazing = 1f;
            wheelRate = 1.5f;
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.7f);
            Effects.I.Shock(CentrePos, Violet, 12f, 0.5f);
            Juice.I.Shake(0.3f);
            yield return Wait(0.45f);
            foreach (Part p in herders) p.Targetable = true;
        }

        void BreakPlate(int i)
        {
            Plate p = plates[i];
            bool here = p.At == Where.Held && p.T.gameObject.activeSelf;
            // The ones that were gone come in out of the dark behind it.
            Vector3 at = here ? p.T.position : Slipway.Polar(Bearing(i), 11f, CurrentZ + 24f);
            Quaternion turned = here ? p.T.rotation : Random.rotation;
            if (here)
            {
                Breakup.I.Wreck(p.T, at, new Vector3(0f, 0f, 3f), 1f, 1.1f, 0f, 9, 0f);
                Effects.I.Debris(at, Pale, 6, 1.2f);
                p.Arm.Kick(new Vector3(0f, 0f, 9f));
                AudioHub.I.Play(Sfx.Hit, 0.8f, 1.5f + 0.06f * i);
                Juice.I.Shake(0.12f);
            }
            p.T.gameObject.SetActive(false);
            p.At = Where.Lost;
            for (int k = 0; k < 3; k++)
            {
                Blade b = blades[i * 3 + k];
                b.T.gameObject.SetActive(true);
                b.On = Duty.Loose;
                b.From = (at - CentrePos) + turned * new Vector3((k - 1) * 0.8f, (k - 1) * 0.9f, 0f);
                b.Turn = turned * Quaternion.Euler(-90f, 0f, (k - 1) * 14f);
                b.Clock = 0f;
                b.T.SetPositionAndRotation(CentrePos + b.From, b.Turn);
            }
        }

        // ---------------------------------------------------------------- how it moves

        float SlotAngle(int slot) => Tunnel.Wrap(wheel + slot * Tunnel.TwoPi / Blades);

        /// <summary>Is there no blade in the ring before this angle?</summary>
        private protected override bool Barred(float angle, float from, out Vector3 at)
        {
            at = default;
            if (Form != 2 || Gap(angle)) return false;
            Transform blade = blades[Mathf.RoundToInt(Mathf.Repeat(Tunnel.Delta(wheel, angle), Tunnel.TwoPi) / Tunnel.TwoPi * Blades) % Blades].T;
            if (blade == null || from >= blade.position.z) return false;
            at = blade.position;
            return true;
        }

        bool Gap(float angle)
        {
            int slot = Mathf.RoundToInt(Mathf.Repeat(Tunnel.Delta(wheel, angle), Tunnel.TwoPi) / Tunnel.TwoPi * Blades) % Blades;
            return blades[slot].On != Duty.Orbit;
        }

        void PoseCrown(float dt)
        {
            if (State == St.Dying) return;
            SpinSpeed = Mathf.MoveTowards(SpinSpeed, Turning ? 0f : -0.3f * Mathf.Sign(wheelRate), dt);
            wheel = Tunnel.Wrap(wheel + wheelRate * dt);
            crown.localRotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg);
            crown.localPosition = new Vector3(0f, 0f, -1.7f * crowned);
            CoreOpen = !Turning;
            blazing = Mathf.MoveTowards(blazing, 0f, dt * 1.2f);
            frame.Lean = Vector3.zero;
            for (int i = 0; i < Plates; i++)
            {
                Plate p = plates[i];
                float local = i * Tunnel.TwoPi / Plates;
                bool tall = i % 2 == 0;
                // The arms that held the glass draw in and stand forward: four tall points and four short between them, opening a little as it breathes.
                float breath = 0.14f * Mathf.Sin(Time.time * 1.3f + i) + 0.7f * blazing;
                p.Arm.Reach = Vector3.Lerp(Slipway.Polar(local, 3.55f, -2f), Slipway.Polar(local, (tall ? 3.3f : 2.7f) + breath, tall ? -3.3f : -1.9f), crowned);
                p.Arm.Wrist = Vector3.zero;
                if (!Turning && PlayerReady && crowned > 0.9f) p.Gun.Track(G.Player.Position);
            }
            foreach (Blade b in blades) PoseBlade(b, dt);
            if (!ringed) return;
            ringClock += dt;
            if (ringClock < ringHold + Down) return;
            ringed = false;
            foreach (Blade b in blades) if (b.On == Duty.Ring) Send(b, Duty.Home, 0f);
        }

        const float Down = 1.35f;       // seconds the ring of blades takes to come down

        void PoseBlade(Blade b, float dt)
        {
            b.Clock += dt;
            float a = SlotAngle(b.Slot);
            Vector3 seatAt = transform.position + Slipway.Polar(a, Orbit + 0.25f * (b.Slot % 2), -0.9f + 0.9f * (b.Slot % 2));
            Quaternion rides = Quaternion.LookRotation(Slipway.Polar(a + Mathf.PI * 0.5f * Mathf.Sign(wheelRate), 1f), Slipway.Polar(a, 1f, -0.7f));
            switch (b.On)
            {
                case Duty.Loose:
                    // Hanging where it broke, drifting out and turning over.
                    b.T.position = transform.position + b.From * (1f + 0.12f * b.Clock);
                    b.T.rotation = b.Turn * Quaternion.Euler(24f * b.Clock, 0f, 40f * b.Clock);
                    break;
                case Duty.Orbit:
                    b.T.SetPositionAndRotation(seatAt, rides);
                    break;
                case Duty.Home:
                {
                    float u = Tunnel.EaseInOut((b.Clock - b.Late) / 0.95f);
                    // In from wherever it was, never back across the ring.
                    Vector3 mid = Slipway.Polar(a - 0.6f * Mathf.Sign(wheelRate), 8.6f, CurrentZ + 5f);
                    b.T.position = Vector3.Lerp(Vector3.Lerp(b.From, mid, u), Vector3.Lerp(mid, seatAt, u), u);
                    b.T.rotation = Quaternion.Slerp(b.Turn, rides, u);
                    if (u >= 1f) { b.On = Duty.Orbit; if (b.Slot % 4 == 0) AudioHub.I.Play(Sfx.Ping, 0.35f, 1.1f + 0.02f * b.Slot); }
                    break;
                }
                case Duty.Drawn:
                {
                    // Out of the ring into its rank, point toward you, and back a little before it goes.
                    float u = Tunnel.EaseInOut(b.Clock / (b.Wind * 0.7f)), pull = Mathf.Clamp01((b.Clock - b.Wind * 0.7f) / (b.Wind * 0.3f));
                    b.T.position = Vector3.Lerp(b.From, Slipway.Polar(b.Lane, 6.1f, CurrentZ - 4.5f + 1.2f * pull), u);
                    b.T.rotation = Quaternion.Slerp(b.Turn, Quaternion.LookRotation(Vector3.back, Slipway.Polar(b.Lane, 1f)), u);
                    if (b.Clock < b.Wind) break;
                    b.On = Duty.Flying; b.Clock = 0f; b.From = b.T.position;
                    break;
                }
                case Duty.Flying:
                {
                    float z = Mathf.Lerp(b.From.z, -13f, b.Clock / (Flight * (b.From.z + 13f) / b.From.z)), near = Mathf.Clamp01(1f - z / b.From.z);
                    b.T.position = Slipway.Polar(b.Lane, Mathf.Lerp(6.1f, Tunnel.RingRadius, near) + Mathf.Max(0f, -z) * 0.5f, z);
                    b.T.rotation = Quaternion.LookRotation(Vector3.back, Slipway.Polar(b.Lane, 1f));
                    if (z > -12.9f) break;
                    // Behind you now. It comes in again from the deep.
                    b.On = Duty.Home; b.Clock = 0f; b.Late = 0.4f + 0.03f * b.Slot;
                    b.From = Slipway.Polar(b.Lane, 11f, CurrentZ + 26f);
                    b.Turn = Random.rotation;
                    b.T.position = b.From;
                    break;
                }
                case Duty.Ring:
                {
                    float u = Mathf.Clamp01(ringClock / Down), at = RingAngle(b, 0f);
                    Vector3 there = Slipway.Polar(at, Mathf.Lerp(6.3f, Tunnel.RingRadius, u), Mathf.Lerp(CurrentZ - 5f, 0f, u * u));
                    b.T.position = Vector3.Lerp(b.From, there, Tunnel.EaseInOut(u * 3f));
                    b.T.rotation = Quaternion.Slerp(b.Turn, Quaternion.LookRotation(Slipway.Polar(at + Mathf.PI * 0.5f * Mathf.Sign(ringRate), 1f), Slipway.Polar(at, 1f)), Tunnel.EaseInOut(u * 3f));
                    if (u >= 1f && Random.value < dt * 1.2f) Effects.I.Sparks(b.T.position, Pale, 1);
                    break;
                }
            }
        }

        void Send(Blade b, Duty on, float lane, float wind = 0f)
        {
            if (b.On == Duty.Lost) return;
            b.On = on; b.Lane = Tunnel.Wrap(lane); b.Wind = wind; b.Clock = 0f; b.Late = 0f;
            b.From = b.T.position; b.Turn = b.T.rotation;
        }

        /// <summary>Where a blade of the ring that comes down is, so many seconds from now. Its Lane is its place from the middle of the gap.</summary>
        float RingAngle(Blade b, float ahead) => Tunnel.Wrap(ringLane + b.Lane + ringRate * (ringClock + ahead - Down));

        // ---------------------------------------------------------------- the attacks

        /// <summary>What the blades cut: the ones in flight, and the ring of them on yours. Solid: a roll goes over only where there is none.</summary>
        sealed class BladeFlight : Hazard
        {
            public GlassMarshal Of;

            public override void Tick(float dt, Game game)
            {
                if (Of == null || Of.State != St.Fight) { Remove(); return; }
                PlayerShip ship = game.Player;
                if (!ship.Alive || Of.Turning) return;
                foreach (Blade b in Of.blades)
                {
                    if (b.On != Duty.Flying && b.On != Duty.Ring) continue;
                    Vector3 d = Quaternion.Inverse(b.T.rotation) * (ship.Position - b.T.position);
                    if (Mathf.Abs(d.z) < HalfBlade + HullHalf * 0.6f && Mathf.Abs(d.x) < 0.45f + HullHalf * 0.8f && Mathf.Abs(d.y) < 0.75f) { game.PlayerCrash(); return; }
                }
            }

            public override bool Threatens(float angle, float within)
            {
                if (Of == null) return false;
                foreach (Blade b in Of.blades)
                {
                    if (b.On == Duty.Drawn || b.On == Duty.Flying)
                    {
                        float due = b.On == Duty.Flying ? Flight - b.Clock : b.Wind - b.Clock + Flight;
                        if (due > -0.2f && due < within + 0.25f && Mathf.Abs(Tunnel.Delta(b.Lane, angle)) < 0.2f) return true;
                    }
                    else if (b.On == Duty.Ring)
                    {
                        if (Of.ringClock + within < Down - 0.35f) continue;
                        for (int k = 0; k <= 3; k++) if (Mathf.Abs(Tunnel.Delta(Of.RingAngle(b, within * k / 3f), angle)) < 0.3f) return true;
                    }
                }
                return false;
            }

            public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        }

        void Watch()
        {
            if (flight != null && !flight.Dead) return;
            var go = new GameObject("Blade Flight");
            go.transform.SetParent(G.HazardRoot, false);
            flight = go.AddComponent<BladeFlight>();
            flight.Of = this;
            G.AddHazard(flight);
        }

        /// <summary>The blades in the ring, those nearest this angle first.</summary>
        List<Blade> Nearest(float angle)
        {
            var near = new List<Blade>();
            foreach (Blade b in blades) if (b.On == Duty.Orbit) near.Add(b);
            near.Sort((x, y) => Mathf.Abs(Tunnel.Delta(SlotAngle(x.Slot), angle)).CompareTo(Mathf.Abs(Tunnel.Delta(SlotAngle(y.Slot), angle))));
            return near;
        }

        protected override IEnumerator SecondRound()
        {
            Watch();
            yield return Ranks(Halved ? 5 : 4);
            yield return Crossfire(Halved ? 4 : 3);
            while (System.Array.Exists(blades, b => b.On == Duty.Flying || b.On == Duty.Drawn)) yield return null;
            yield return Wait(0.4f);
            yield return Descend();
            yield return Crossfire(3);
            wheelRate = -wheelRate;
            yield return Wait(0.8f);
        }

        /// <summary>Six at a time leave the ring, draw up shoulder to shoulder where you are, and go.</summary>
        IEnumerator Ranks(int count)
        {
            for (int n = 0; n < count; n++)
            {
                List<Blade> near = Nearest(G.Player.Angle);
                int many = Mathf.Min(near.Count, Halved ? 7 : 6);
                if (many == 0) break;
                near.RemoveRange(many, near.Count - many);
                // Each keeps its order round the rank, so that no two cross.
                near.Sort((x, y) => Tunnel.Delta(G.Player.Angle, SlotAngle(x.Slot)).CompareTo(Tunnel.Delta(G.Player.Angle, SlotAngle(y.Slot))));
                float mid = G.Player.Angle + (n % 2 == 0 ? 0.25f : -0.25f);
                for (int k = 0; k < many; k++) Send(near[k], Duty.Drawn, mid + (k - (many - 1) * 0.5f) * 0.235f, 0.8f);
                AudioHub.I.Play(Sfx.Warning, 0.5f, 1.5f);
                StartCoroutine(Loosed(0.8f));
                yield return Wait(Halved ? 0.85f : 1.05f);
            }
        }

        IEnumerator Loosed(float after)
        {
            yield return Wait(after);
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.6f);
            frame.Kick(new Vector3(0f, 0f, 2f), new Vector3(-6f, 0f, 0f));
        }

        /// <summary>The guns of the crown, two and two.</summary>
        IEnumerator Crossfire(int count)
        {
            for (int n = 0; n < count; n++)
            {
                int i = Facing(n % 2 == 0 ? 0 : 1);
                for (int s = 0; s < 2 && PlayerReady; s++) Shoot(plates[(i + s * 4) % Plates], s == 0 ? G.Player.Angle : G.Player.Angle + (n % 2 == 0 ? 0.5f : -0.5f), 14f);
                yield return Wait(0.32f);
            }
        }

        /// <summary>Half the blades come down as a ring onto yours, turning, with two gaps across from each other: get into one and go round with it.</summary>
        IEnumerator Descend()
        {
            List<Blade> near = Nearest(Spin);
            int many = Mathf.Min(12, near.Count);
            if (many < 4) { yield return Ranks(2); yield break; }
            float way = Random.value < 0.5f ? 1f : -1f;
            ringLane = Tunnel.Wrap(G.Player.Angle + Random.Range(-0.5f, 0.5f));
            ringRate = way * (Halved ? 1.25f : 0.95f);
            ringClock = 0f;
            ringHold = Halved ? 4f : 3.3f;
            ringed = true;
            const float half = 0.62f, step = (Mathf.PI - 2f * half) / 5f;
            for (int k = 0; k < many; k++)
            {
                int side = k % 2, place = k / 2;
                Send(near[k * near.Count / many], Duty.Ring, side * Mathf.PI + half + place * step);
            }
            Warn();
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.8f);
            yield return Wait(Down);
            Juice.I.Shake(0.3f);
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.8f);
            while (ringed) yield return null;
            yield return Wait(0.5f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            int h = System.Array.IndexOf(herders, p);
            if (h < 0) return;
            // The blades it herded fall out of the ring: four side by side, for good.
            for (int k = 0; k < 4; k++)
            {
                Blade b = blades[h * 6 + k];
                if (b.On == Duty.Lost) continue;
                bool seen = b.T.position.z > 6f;
                b.On = Duty.Lost;
                if (seen) Bones.Shed(b.T, (Vector3)(Vector2)(b.T.position - CentrePos) * 0.8f + new Vector3(0f, 1f, 8f), 3f);
                else { Breakup.I.Wreck(b.T, b.T.position, new Vector3(0f, 0f, 5f), 1f, 1f, 0f, 3, 0f); b.T.gameObject.SetActive(false); }
            }
            plates[h * 2].Arm.Limp = true;
            Become.Give(PartPos(p), Bare, 1.3f);
            AudioHub.I.Play(Sfx.Ping, 0.9f, 0.5f);
        }

        protected override void OnSecondHalved()
        {
            blazing = 1f;
            wheelRate *= 1.35f;
            Effects.I.Shock(CentrePos, Bare, 9f, 0.4f);
        }

        // ---------------------------------------------------------------- the end

        /// <summary>The ring of blades loses its hold and flies out into the dark, the points of the crown fall in, and it freezes and goes to pieces.</summary>
        IEnumerator DieCrowned()
        {
            ringed = false;
            foreach (Blade b in blades)
            {
                if (b.On == Duty.Lost || !b.T.gameObject.activeSelf) continue;
                b.On = Duty.Lost;
                Vector3 round = (Vector3)(Vector2)(b.T.position - CentrePos);
                if (b.T.position.z < 6f) { Breakup.I.Wreck(b.T, b.T.position, new Vector3(0f, 0f, 4f), 1f, 1.2f, 0f, 3, 0f); b.T.gameObject.SetActive(false); }
                else Bones.Shed(b.T, new Vector3(-round.y, round.x, 0f) * 1.1f + round * 0.8f + new Vector3(0f, 0f, 6f), 3f);
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.5f);
            for (int i = 0; i < Plates; i++)
            {
                plates[i].Arm.Limp = true;
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.6f + 0.05f * i);
                yield return Wait(0.09f);
            }
            yield return Rupture(0.6f, 0f);
            yield return Shatter(1.1f);
        }
    }
}
