using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The Reckoner with its count run out (RSG-T313). It stops, winds itself back two whole turns, and the spring goes: the siege arm is thrown off, the cruiser
    /// it was clamped to falls away, and the escapement opens out toward you into an astrolabe, three rings one before another with a gap in
    /// each. The rings stand across every line from the lane to the reactor. When the three gaps come into line there is one place to shoot
    /// from, and the reactor looks out through the same gaps; a shot from anywhere else stops on the plates. When it throws the rings down the lane one after another, it has nothing left
    /// to hide behind until they come home.
    /// </summary>
    public sealed partial class Reckoner
    {
        const int Hoops = 3, Mounts = 9;
        const float Third = Mathf.PI / 6f, HoopGap = 0.74f, Tooth = Mathf.PI / 12f, FlyIn = 0.95f, FlyHome = 2f;
        // Each stands where a line from the ship to the reactor goes through it.
        static readonly float[] HoopR = { 2.15f, 3.5f, 5f }, HoopZ = { -5.4f, -8.2f, -11f };

        sealed class Hoop
        {
            public Transform T;
            /// <summary>Where its gap is, where it is going, and what is seen of it between two teeth.</summary>
            public float At, To, Shown, Next, Out, Jar;
            public bool Home = true;
        }

        readonly Hoop[] hoops = new Hoop[Hoops];
        readonly Bay[] mounted = new Bay[Mounts];
        Transform cruiser, rays, eye;
        HoopRun run;
        float runAt = -1f, windBack, lane, raysAt, raysUp, wobble = 1f, ratchet = 0.11f;
        bool unwound, sight, ringGone, freeze;

        public override bool HasSecond => true;
        protected override int SecondCore => 100;
        protected override float SecondUptime => 0.17f;

        // ---------------------------------------------------------------- the astrolabe

        void BuildAstrolabe()
        {
            Material brass = Skins.Of(Surface.Plate, new Color(0.46f, 0.33f, 0.14f), 1.6f, 0.1f);
            for (int n = 0; n < Hoops; n++)
            {
                Hoop h = hoops[n] = new Hoop { T = NewNode("Hoop") };
                float r = HoopR[n], open = Tunnel.TwoPi - HoopGap * 2f;
                for (int s = -1; s <= 1; s += 2)
                {
                    var rail = new Vector3[25];
                    for (int k = 0; k < rail.Length; k++) rail[k] = Forge.Polar(HoopGap + open * k / (rail.Length - 1f), r * (1f + 0.115f * s));
                    Bit(h.T, "Rail", Foundry.Rod("reckoner hoop rail" + n + s, 6, r * 0.026f, r * 0.026f, rail), s > 0 ? brass : steel);
                }
                const int plates = 18;
                float each = open / plates;
                for (int k = 0; k < plates; k++)
                {
                    float a = HoopGap + each * (k + 0.5f), w = each * r * 0.93f;
                    Transform p = Joint(h.T, "Plate", Forge.Polar(a, r), P(0f, 0f, a * Mathf.Rad2Deg - 90f));
                    Bit(p, "Armour", Foundry.Hull("reckoner hoop plate" + n, Rib(-0.05f * r, w * 0.8f, r * 0.13f, r * 0.02f), Rib(-0.025f * r, w, r * 0.19f, r * 0.02f), Rib(0.03f * r, w, r * 0.19f, r * 0.02f)), (k + n) % 3 == 0 ? plate : hull);
                    // Its degrees, cut on the inner edge, and teeth on the outer one.
                    Bit(p, "Degree", MeshKit.Box(P(r * 0.012f, r * (k % 3 == 0 ? 0.13f : 0.07f), r * 0.02f)), brass, P(0f, -r * 0.03f, -r * 0.055f));
                    for (int e = 0; e < 2; e++) Bit(p, "Tooth", MeshKit.Box(P(w * 0.24f, r * 0.05f, r * 0.05f)), steel, P((e - 0.5f) * w * 0.5f, r * 0.155f, 0f));
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    // The two ends, either side of the gap, are lit: where it is should be seen at once.
                    float a = s * (HoopGap + 0.02f);
                    Transform jaw = Joint(h.T, "End", Forge.Polar(a, r), P(0f, 0f, a * Mathf.Rad2Deg - 90f));
                    Bit(jaw, "Block", Foundry.Hull("reckoner hoop end" + n, Rib(-0.07f * r, r * 0.07f, r * 0.24f, r * 0.02f), Rib(0.05f * r, r * 0.09f, r * 0.29f, r * 0.02f)), hazard);
                    Bit(jaw, "Light", MeshKit.Box(P(r * 0.02f, r * 0.24f, r * 0.03f)), Look.Glow(n == 0 ? Red : n == 1 ? Siege : Amber, 2.4f), P(-s * r * 0.05f, 0f, -r * 0.05f));
                }
                Kitbash.Join(h.T);
            }
            // Behind it all a great dial with a ray for every hour.
            rays = NewNode("Dial");
            Bit(rays, "Rim", Turned("dial rim", 48, -0.16f, 7f, -0.16f, 7.35f, 0.16f, 7.35f, 0.16f, 7f, -0.16f, 7f), brass);
            for (int k = 0; k < 12; k++)
            {
                float a = k * Third;
                Bit(rays, "Ray", Foundry.Rod("reckoner ray" + k, 5, 0.2f, 0.02f, Forge.Polar(a, 4.2f, 0.2f), Forge.Polar(a, 7f, 0f), Forge.Polar(a, k % 3 == 0 ? 9.8f : 8.6f, -0.3f)), k % 3 == 0 ? brass : steel);
                Bit(rays, "Boss", Turned("dial boss", 8, -0.2f, 0f, -0.2f, 0.3f, 0.1f, 0.42f, 0.2f, 0f), steel, Forge.Polar(a, 7.17f, 0f));
            }
            Kitbash.Join(rays);
            eye = Joint(heartSeat, "Eye", P(0f, 0f, 0.4f));
        }

        protected override void PoseSecond(float dt)
        {
            foreach (Hoop h in hoops) Show(h.T, Form == 2 && h.Out > 0f);
            Show(rays, Form == 2 && raysUp > 0f);
        }

        // ---------------------------------------------------------------- how it moves

        bool Away => runAt >= 0f;

        /// <summary>The open side of a ring is wide enough here for a shot. One that has been thrown is in nobody's way.</summary>
        bool Through(Hoop h, float angle) => !h.Home || h.Out < 0.5f || Mathf.Abs(Tunnel.Delta(h.Shown, angle)) < HoopGap - 0.06f;

        /// <summary>The nearest place to the player from which there is an open way through all that stand; NaN while there is none.</summary>
        float WayIn()
        {
            float from = PlayerReady ? G.Player.Angle : lane;
            for (int k = 0; k <= 24; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = from + s * k * Mathf.PI / 24f;
                    bool clear = true;
                    foreach (Hoop h in hoops) clear &= Through(h, a);
                    if (clear) return Tunnel.Wrap(a);
                }
            return float.NaN;
        }

        private protected override bool Barred(float angle, float from, out Vector3 at)
        {
            at = default;
            if (Form != 2) return false;
            // The nearest to you is the outermost.
            for (int n = Hoops - 1; n >= 0; n--)
            {
                Hoop h = hoops[n];
                if (Through(h, angle) || from >= h.T.position.z) continue;
                at = h.T.position + Forge.Polar(angle, HoopR[n]);
                return true;
            }
            return false;
        }

        void PoseAstrolabe(float dt)
        {
            float t = FightTime;
            bool counting = Running(count) && !dying, looking = Running(siege) && !dying;
            heartSeat.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.3f) * 9f, Mathf.Cos(t * 2.3f) * 9f, 0f);
            keel.Lean = P(-Tilt * raysUp + (dying ? 0f : 2f * Mathf.Sin(t * 0.6f)), 2.5f * Mathf.Sin(t * 0.47f), 0f);
            keel.Shift = Vector3.zero;
            if (!unwound)
            {
                // The arm goes round backward, faster and faster.
                slew.Aim -= windBack * dt;
                ringAt -= windBack * 1.6f * dt;
                ring.localRotation = Quaternion.Euler(0f, 0f, ringAt);
                arm.Reach = P(4.05f, 0f, 1.05f);
                cradle.rotation = turntable.rotation;
                cannon.Rest();
            }
            else
            {
                slew.Aim -= (sight ? 0f : 40f) * dt;
                if (!ringGone) { ringAt += (Away ? 200f : 24f) * dt; ring.localRotation = Quaternion.Euler(0f, 0f, ringAt); }
            }
            if (looking) { lane = Tunnel.Wrap(siege.AngleNow); }
            coil.localScale = Vector3.one * 0.01f;

            // A tooth at a time, all of it.
            raysAt = Mathf.MoveTowards(raysAt, Mathf.Floor(t * 1.25f) * -6f, dt * 90f);
            rays.localPosition = P(0f, 0f, 1.9f);
            rays.localRotation = Quaternion.Euler(0f, 0f, raysAt);
            rays.localScale = Vector3.one * Mathf.Max(0.05f, raysUp);

            wobble = Mathf.MoveTowards(wobble, dying ? 0f : sight || Away ? 0f : Halved ? 1.7f : 1f, dt * 2.6f);
            if (Away)
            {
                runAt = run != null && !run.Dead ? run.Clock : runAt + dt * (dying ? 2f : 1f);
            }
            bool home = true;
            for (int n = 0; n < Hoops; n++) home &= hoops[n].Home = PoseHoop(n, dt, t, looking);
            CoreOpen = !Turning && !dying && !float.IsNaN(WayIn());
            if (Away && home) { runAt = -1f; run = null; }

            for (int k = 0; k < Mounts; k++)
            {
                Bay b = mounted[k];
                if (b == null) continue;
                b.Shutter.Aim = counting ? 106f : 10f + 9f * Mathf.Sin(t * 1.7f - k * 0.7f);
                b.Run.Tick(counting ? 0.34f : -0.12f, 3f, 0.55f, dt);
                b.Barrel.localPosition = P(0f, -0.04f, b.Run.At);
                b.Lamp.sharedMaterial = dying ? dark : Look.Glow(Amber, counting ? 2.6f : 0.7f);
            }
        }

        /// <summary>One ring: round by the tooth, and where it has got to if it is thrown. True once it is at home.</summary>
        bool PoseHoop(int n, float dt, float t, bool looking)
        {
            Hoop h = hoops[n];
            if ((h.Next -= dt) <= 0f && !freeze)
            {
                h.Next = ratchet;
                float left = Tunnel.Delta(h.At, h.To);
                if (Mathf.Abs(left) > 0.001f)
                {
                    h.At = Tunnel.Wrap(h.At + Mathf.Clamp(left, -Tooth, Tooth));
                    h.Jar = 1f;
                    if (Random.value < 0.5f) AudioHub.I.Play(Sfx.Flick, 0.16f, 0.5f + 0.16f * n);
                }
            }
            // While it looks out, the gaps go with its look.
            if (looking && sight) h.At = h.To = h.Shown = lane;
            else h.Shown = Tunnel.Wrap(h.Shown + Tunnel.Delta(h.Shown, h.At) * (1f - Mathf.Exp(-dt * 26f)));
            h.Jar = Mathf.MoveTowards(h.Jar, 0f, dt * 7f);

            float z = CentrePos.z + HoopZ[n], size = 1f, since = runAt - HoopRun.LandsAt(Order(n), Halved);
            bool home = true;
            if (Away && since > -FlyIn)
            {
                float near = Tunnel.RingRadius / HoopR[n];
                if (since < 0f)
                {
                    float u = 1f + since / FlyIn, e = Mathf.Pow(u, 1.6f);
                    size = Mathf.Lerp(1f, near, e); z *= 1f - e;
                    home = false;
                }
                else if (since < FlyHome)
                {
                    // On past the camera, out wide of everything, and home again round the outside.
                    const float past = 0.6f;
                    float u = since < past ? since / past : (since - past) / (FlyHome - past), e = Tunnel.EaseInOut(u), at = z;
                    z = since < past ? -15f * u : Mathf.Lerp(-15f, at, e);
                    float wide = since < past ? Mathf.Lerp(8f, 21f, u) : Mathf.Lerp(21f, HoopR[n], Tunnel.EaseInOut(Mathf.InverseLerp(at * 0.35f, at, z)));
                    size = wide / HoopR[n];
                    home = false;
                }
            }
            float opened = Tunnel.EaseInOut(h.Out);
            Vector3 middle = CentrePos;
            h.T.position = new Vector3(middle.x, middle.y, 0f) * Mathf.Clamp01(z / 6f) + Vector3.forward * Mathf.Lerp(middle.z - 2.6f, z, opened);
            h.T.localScale = Vector3.one * (size * Mathf.Lerp(0.3f, 1f, opened));
            float sway = home ? wobble : 0f;
            h.T.rotation = Quaternion.Euler(sway * 7f * Mathf.Sin(t * 0.8f + n * 2.1f), sway * 7f * Mathf.Cos(t * 0.66f + n * 1.7f), h.Shown * Mathf.Rad2Deg + 1.6f * h.Jar + (1f - opened) * 400f);
            return home;
        }

        /// <summary>The outermost goes first, or it would have to be gone through.</summary>
        static int Order(int n) => Hoops - 1 - n;

        // ---------------------------------------------------------------- the change

        static void Hide(Transform on, params string[] names)
        {
            foreach (Transform t in on) if (System.Array.IndexOf(names, t.name) >= 0) t.gameObject.SetActive(false);
        }

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen, p => WayIn()), Core);
            slew.Damp = 0.8f;
            // It stops. For a moment nothing in it moves.
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.35f);
            Juice.I.Shake(0.3f);
            foreach (Bay b in bays) { b.Dark = true; b.Shutter.Aim = 0f; b.Shutter.Kick(-260f); b.Lamp.sharedMaterial = dark; }
            yield return Wait(0.4f);
            // And then backward.
            AudioHub.I.Play(Sfx.Back, 0.9f, 0.6f);
            float ticked = 0f;
            for (float t = 0f; t < 1.05f; t += Time.deltaTime)
            {
                windBack = 1250f * (t / 1.05f) * (t / 1.05f);
                if (t > ticked) { ticked = t + Mathf.Lerp(0.2f, 0.05f, t); AudioHub.I.Play(Sfx.Ping, 0.4f, 0.5f + t); Effects.I.Sparks(turntable.position, Amber, 3); }
                if (Random.value < 0.2f) Bones.Jolt(0.12f);
                yield return null;
            }
            // The spring goes.
            Vector3 at = turntable.position;
            Become.Give(at + Vector3.back, Siege, 2.6f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.8f); Juice.I.Flash(Siege, 0.25f); Juice.I.HitStop(0.08f);
            Hide(turntable, "Ram");
            Vector3 way = (arm.Grip.position - at).normalized;
            Bones.Shed(arm.T, P(way.x * 8f, way.y * 8f + 3f, 7f), 2.8f);
            unwound = true;
            slew.Damp = 0.4f;
            slew.Aim = slew.Angle + 30f;
            Hide(ship, "Ram", "Rod", "Feed", "Roller");
            foreach (Generator g in gens)
            {
                if (g.Mount.T.IsChildOf(ship)) { Effects.I.Sparks(g.Seat.position, Arc, 6); Bones.Shed(g.Mount.T, (g.Seat.position - at).normalized * 6f + P(0f, 1f, 6f)); }
                if (g.Leaf.IsChildOf(ship)) Bones.Shed(g.Leaf, P(Random.Range(-4f, 4f), 4f, 5f));
            }
            if (counter.IsChildOf(ship)) Bones.Shed(counter, P(-3f, -2f, 6f));
            yield return Wait(0.18f);
            // The ship it was clamped to falls away behind.
            if (cruiser == null) cruiser = ship.Find("Cruiser");
            Transform saddle = ship.Find("Saddle"), under = ship.Find("Keel"), haze = transform.Find("Haze");
            if (saddle != null) Bones.Shed(saddle, P(2f, 3f, 9f));
            if (under != null) Bones.Shed(under, P(-2f, -5f, 6f));
            Bones.Shed(mast.T, P(3f, 4f, 9f));
            if (cruiser != null) { Become.Give(cruiser.position, Siege, 3f); Bones.Shed(cruiser, P(-1.5f, -3f, 12f), 3f); }
            Vector3 hazeWas = haze != null ? haze.localScale : Vector3.one;
            Body.Radius = 3.4f;

            for (int n = 0; n < Hoops; n++) hoops[n].At = hoops[n].To = hoops[n].Shown = Random.Range(0, 24) * Tooth;
            hoops[2].At = hoops[2].To = hoops[2].Shown = 0f;
            var work = new Rehang();
            for (int n = 0; n < Hoops; n++)
            {
                int k = n;
                work.At(0.35f + 0.32f * n + 0.72f, () => { Rehang.Clang(hoops[k].T.position + Vector3.right * HoopR[k], Amber, 0.5f + 0.15f * k); hoops[k].Jar = 2f; });
            }
            for (int i = 0; i < Bays; i++)
            {
                Bay b = bays[i];
                Transform t = b.Shutter.T.parent;
                b.Dark = false;
                if (i < 2 || i > 10) { Bones.Shed(t, P(Random.Range(-2f, 2f), Random.Range(-1f, 4f), 7f)); continue; }
                float a = i * Third;
                mounted[i - 2] = b;
                Vector3 to = Forge.Polar(a, HoopR[2] * 1.03f, -0.28f);
                Transform seat = t;
                work.Take(t, hoops[2].T, to, Quaternion.LookRotation(Vector3.back, Forge.Polar(a, 1f)), 1.35f + 0.09f * (i - 2), 0.75f, Forge.Polar(a, 2.2f, -1f), 1.1f, () => Rehang.Clang(seat.position, Amber, 0.3f));
            }
            yield return work.Run(t =>
            {
                for (int n = 0; n < Hoops; n++) hoops[n].Out = Mathf.Clamp01((t - 0.35f - 0.32f * n) / 0.72f);
                raysUp = Become.Heavy(t, 0.5f, 1.7f);
                if (haze != null) haze.localScale = hazeWas * (1f + 0.25f * raysUp);
            });
            // Once, all three come round into line, and it sees you.
            raysUp = 1f;
            foreach (Hoop h in hoops) h.Out = 1f;
            ratchet = 0.05f;
            foreach (Hoop h in hoops) h.To = PlayerReady ? G.Player.Angle : 0f;
            for (float t = 0f; t < 0.9f && !InLine; t += Time.deltaTime) yield return null;
            AudioHub.I.Play(Sfx.PowerUp, 0.8f, 0.5f);
            Vfx.I.Warp(eye.position, Red, 3f);
            Juice.I.Aberrate(0.4f); Juice.I.Shake(0.3f);
            yield return Wait(0.35f);
            Scatter();
        }

        // ---------------------------------------------------------------- what it does

        bool InLine { get { foreach (Hoop h in hoops) if (Mathf.Abs(Tunnel.Delta(h.Shown, h.To)) > 0.03f) return false; return true; } }

        /// <summary>The gaps go each to its own side.</summary>
        void Scatter()
        {
            ratchet = 0.09f;
            float way = Random.value < 0.5f ? 1f : -1f;
            for (int n = 0; n < Hoops - 1; n++) hoops[n].To = Tunnel.Wrap(hoops[2].To + way * (n + 1) * Tunnel.TwoPi / 3f);
        }

        protected override IEnumerator SecondRound()
        {
            yield return Tally();
            yield return Sight();
            if (Halved) { yield return Tally(); yield return Sight(); }
            yield return Wait(0.3f);
            yield return Throw();
            yield return Wait(0.4f);
        }

        /// <summary>The count again, but its bays are on the outer ring now, and what is left out of it is the gap: the ring turns to show you which.</summary>
        IEnumerator Tally()
        {
            Warn();
            int way = Random.value < 0.5f ? 1 : -1, quiet = Random.Range(4, 8);
            int mid = Mathf.RoundToInt((PlayerReady ? G.Player.Angle : 0f) / Third) + (Random.value < 0.5f ? 1 : -1) * Random.Range(2, 5), first = ((mid - way * (quiet + 1)) % Bays + Bays) % Bays;
            mid = ((mid % Bays) + Bays) % Bays;
            ratchet = 0.05f;
            hoops[2].To = Tunnel.Wrap(mid * Third);
            for (float t = 0f; t < 1.4f && !InLine; t += Time.deltaTime) yield return null;
            var guns = new Transform[Bays];
            // The bay that fires at an hour is the one that has come to stand there.
            for (int k = 0; k < Mounts; k++) guns[(mid + k + 2) % Bays] = mounted[k].Muzzle;
            G.AddHazard(count = TwelveCount.Create(G.HazardRoot, guns, first, way, quiet, Halved ? 0.13f : 0.16f, Halved ? 1.15f : 1.35f, Amber, i =>
            {
                int k = ((i - mid - 2) % Bays + Bays) % Bays;
                if (k < Mounts) mounted[k].Run.Speed -= 9f;
                hoops[2].Jar = 1.5f;
            }));
            lane = Tunnel.Wrap(mid * Third);
            TwelveCount mine = count;
            // As it nears the end the other two come round to the same hour.
            yield return Wait(Halved ? 1.8f : 2.1f);
            ratchet = 0.08f;
            hoops[0].To = hoops[1].To = lane;
            yield return Until(mine);
        }

        /// <summary>The three gaps in line: you can see in, and it can see out. It burns whatever stands there, and after half its strength follows it.</summary>
        IEnumerator Sight()
        {
            for (float t = 0f; t < 1.4f && !InLine; t += Time.deltaTime) yield return null;
            sight = true;
            Rehang.Clang(eye.position + Vector3.back * 4f, Red, 0.6f);
            AudioHub.I.Play(Sfx.Ping, 0.8f, 0.7f);
            yield return Wait(1.25f);
            float way = Random.value < 0.5f ? 1f : -1f;
            G.AddHazard(siege = SiegeBeam.Create(G.HazardRoot, eye, lane, Halved ? way * 0.95f : 0f, 1.15f, Halved ? 1.9f : 0.5f, Red));
            SiegeBeam mine = siege;
            yield return Until(mine);
            sight = false;
            Scatter();
        }

        /// <summary>The rings themselves come down the lane, one after another, each open at another place; and the reactor is bare till they are home.</summary>
        IEnumerator Throw()
        {
            Warn();
            float at = PlayerReady ? G.Player.Angle : 0f, turn = Random.value < 0.5f ? 1f : -1f;
            var gaps = new float[Hoops];
            for (int k = 0; k < Hoops; k++)
            {
                at += turn * Random.Range(0.9f, Halved ? 1.7f : 1.4f);
                if (Random.value < 0.45f) turn = -turn;
                gaps[k] = Tunnel.Wrap(at);
            }
            ratchet = 0.045f;
            for (int n = 0; n < Hoops; n++) hoops[n].To = gaps[Order(n)];
            G.AddHazard(run = HoopRun.Create(G.HazardRoot, gaps, HoopGap, Halved, Amber));
            runAt = 0f;
            for (int k = 0; k < Hoops; k++)
            {
                float leaves = HoopRun.LandsAt(k, Halved) - FlyIn;
                while (Away && runAt < leaves) yield return null;
                AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.55f + 0.12f * k);
                keel.Kick(P(0f, 0f, 1.6f), Vector3.zero);
                Bones.Jolt(0.2f);
            }
            yield return Wait(FlyIn);
            // Alone, it can only spit.
            for (int k = 0; k < (Halved ? 3 : 2) && Away; k++)
            {
                yield return AimedBurst(() => eye.position, 3, 0.15f, 17f);
                yield return Wait(0.45f);
            }
            while (Away) yield return null;
            Rehang.Clang(CentrePos + Vector3.back * 6f, Amber, 0.8f);
            Scatter();
        }

        /// <summary>The launching ring lets go, and two of the hours with it.</summary>
        protected override void OnSecondHalved()
        {
            ringGone = true;
            Become.Give(ring.position, Amber, 2f);
            Bones.Shed(ring, P(2f, -3f, 8f), 2.8f);
            Bones.Jolt(1.2f);
        }

        /// <summary>It tries to reckon up what is left. The rings run round faster than they can be followed, stop dead, all in line, and fall apart.</summary>
        IEnumerator DieAstrolabe()
        {
            sight = false;
            if (run != null && !run.Dead) run.Remove();
            ratchet = 0.025f;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                for (int n = 0; n < Hoops; n++) hoops[n].To = Tunnel.Wrap(hoops[n].At + (n % 2 == 0 ? 1f : -1f) * 1.2f);
                if (Random.value < 0.3f) Effects.I.Sparks(CentrePos + Vector3.back * 4f + (Vector3)Random.insideUnitCircle * 4f, Amber, 4);
                yield return null;
            }
            while (Away) yield return null;
            freeze = true;
            foreach (Hoop h in hoops) h.At = h.To = h.Shown = Mathf.PI * 0.5f;
            AudioHub.I.Play(Sfx.Hit, 1f, 0.3f);
            Juice.I.Shake(0.4f);
            yield return Wait(0.5f);
            for (int n = Hoops - 1; n >= 0; n--)
            {
                Vector3 at = hoops[n].T.position;
                Become.Give(at + (Vector3)Forge.Polar(n * 2.1f, HoopR[n]), Siege, 1.6f);
                // Whole from here on; it is not told where to be any more.
                Transform loose = Joint(transform, "Fallen hoop", hoops[n].T.localPosition);
                while (hoops[n].T.childCount > 0) hoops[n].T.GetChild(0).SetParent(loose, true);
                Bones.Shed(loose, P(n == 1 ? -4f : 3f, 1f - n, 3f), 2.6f);
                yield return Wait(0.22f);
            }
            yield return Wait(0.35f);
            Blast(6f);
        }
    }

    /// <summary>
    /// The Reckoner's three rings on their way down the lane (RSG-T313): each crosses the ship's ring at its own moment and is open at its own place, that is not
    /// marked while all the rest is. Solid; a roll goes inside them, if it is well under way when they pass. The boss lays the rings by this clock.
    /// </summary>
    public sealed class HoopRun : Standing
    {
        /// <summary>From the call to the first crossing.</summary>
        public const float Wind = 1.75f;
        const float Near = 0.13f, Inner = 0.86f, Shown = 0.85f;
        float[] gaps;
        float gap;
        bool quick;
        MeshRenderer[] marks;

        public static float LandsAt(int k, bool quick) => Wind + k * (quick ? 0.82f : 1f);

        public static HoopRun Create(Transform parent, float[] gaps, float gap, bool quick, Color color)
        {
            HoopRun h = New<HoopRun>(parent, "Hoop Run", Wind - Near, LandsAt(gaps.Length - 1, quick) - Wind + Near * 2f, true);
            h.gaps = (float[])gaps.Clone(); h.gap = gap; h.quick = quick;
            h.marks = new MeshRenderer[gaps.Length];
            for (int k = 0; k < gaps.Length; k++) h.marks[k] = Mark(h.transform, gaps[k] + Mathf.PI, Mathf.PI - gap);
            h.Draw(0f);
            return h;
        }

        public float Clock => Age;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            if (r < Inner - hull) return false;
            float a = Mathf.Atan2(p.y, p.x), wide = hull / Mathf.Max(0.2f, r);
            for (int k = 0; k < gaps.Length; k++)
                if (Mathf.Abs(at - LandsAt(k, quick)) < Near && Mathf.Abs(Tunnel.Delta(gaps[k], a)) > gap - wide) return true;
            return false;
        }

        /// <summary>The gap of the next to come.</summary>
        public override float LaneAt(float angle)
        {
            for (int k = 0; k < gaps.Length; k++) if (Age < LandsAt(k, quick) + Near) return gaps[k];
            return float.NaN;
        }

        protected override void Draw(float dt)
        {
            bool next = true;
            for (int k = 0; k < gaps.Length; k++)
            {
                float left = LandsAt(k, quick) - Age;
                bool mine = next && left > 0f;
                if (mine) next = false;
                marks[k].enabled = mine && (k > 0 || left < Shown + 0.6f) && Mathf.Repeat(left * (left < 0.4f ? 10f : 5f), 1f) < 0.6f;
                if (left <= 0f && left + dt > 0f && dt > 0f) { AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.8f); Juice.I.Shake(0.3f); }
            }
        }
    }
}
