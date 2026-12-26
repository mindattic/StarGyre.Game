using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The Anchor's second form (RSG-T313): there never was anything on the other end. The claws open, the ship falls away behind, and what comes on up the lane
    /// is the anchor by itself. Its flukes swing forward round the lamp into a grapnel, and the chain goes out over its back with the last
    /// field coils wound on the end of it for a weight. It swings that across the ring on a longer and longer arc: get to the far side of it. The coils can be broken
    /// while it hauls them in again. Then it strikes with the grapnel, three times or four, and hangs open after the last with the lamp bare.
    /// </summary>
    public sealed partial class TetherShip
    {
        const int Weights = 3, First = Coils - 5;       // the coils that stay on the chain: the third one and the two after it
        const float Grown = 1.55f;
        readonly Vector3[] ringed = new Vector3[Links];
        readonly Part[] windings = new Part[2];
        readonly float[] unhooked = new float[4];
        Transform flail;
        Pendulum swing;
        LimbBlow bite;
        Vector3 loose, flailAt, flailWas;
        Quaternion facing = Quaternion.identity;
        float shut = 1f, shutTo = 1f, paid, hauled, big = 1f, twist, twistRate, strain;
        bool free, slack;

        public override bool HasSecond => true;
        protected override int SecondCore => 78;
        protected override float SecondUptime => 0.15f;

        void BuildSecond()
        {
            for (int n = 0; n < 2; n++)
            {
                Part p = windings[n] = WeakPoint("Coil " + (n + 1), -Mathf.PI * 0.5f, 0.4f, 11, Amber, 0.6f, 2f, 1.3f);
                p.Form = 2;
                p.Targetable = false;
                Lamp(p.T, Turned("hot winding", 20, -0.34f, 0.7f, -0.34f, 1.3f, 0.34f, 1.3f, 0.34f, 0.7f, -0.34f, 0.7f), default);
                for (int k = 0; k < 4; k++) Bit(p.T, "Clip", MeshKit.Box(P(0.4f, 0.3f, 0.95f)), steel, Forge.Polar(k * Mathf.PI * 0.5f, 1.32f), P(0f, 0f, k * 90f));
                Guard(new When(_ => slack), p);
            }
        }

        int Coiled => (windings[0].Alive ? 1 : 0) + (windings[1].Alive ? 1 : 0);

        protected override void PoseSecond(float dt)
        {
            if (Form == 1) { foreach (Part p in windings) Show(p.T, false); return; }
            if (dying) return;
            float t = FightTime;
            shut = Mathf.MoveTowards(shut, shutTo, dt * 3f);
            strain = Mathf.MoveTowards(strain, 0f, dt * 1.6f);
            twist += twistRate * dt;

            // Where the anchor is, and which way it looks.
            Vector3 to = free ? P(1.1f * Mathf.Sin(t * 0.7f), 0.7f * Mathf.Sin(t * 0.93f + 1f), CurrentZ) : P(0f, 0f, headZ);
            Quaternion look = Quaternion.Euler(6f * Mathf.Sin(t * 0.8f), 180f + 8f * Mathf.Sin(t * 0.6f), 0f);
            float quick = 5f;
            if (swing != null && !swing.Dead)
            {
                // It leans away from its own weight.
                float a = swing.Angle;
                to = Forge.Polar(a + Mathf.PI, 1.9f, CurrentZ);
                look = Quaternion.LookRotation(Vector3.back + Forge.Polar(a, 0.22f), Vector3.up);
            }
            if (bite != null && !bite.Dead)
            {
                float a = bite.Angle(), down = bite.Down;
                to = Vector3.Lerp(to, Vector3.Lerp(Forge.Polar(a, 1.6f, CurrentZ + 1.5f), Forge.Polar(a, 5.2f, 4.6f), down), bite.Raised);
                look = Quaternion.Slerp(look, Quaternion.LookRotation(Forge.Polar(a, 8.3f) - to, Forge.Polar(a + Mathf.PI * 0.5f, 1f)), bite.Raised);
                quick = down > 0f ? 45f : 8f;
            }
            loose = free ? Vector3.Lerp(loose, to, 1f - Mathf.Exp(-dt * quick)) : to;
            facing = Quaternion.Slerp(facing, look, 1f - Mathf.Exp(-dt * quick));
            head.SetPositionAndRotation(loose, facing * Quaternion.Euler(0f, 0f, (twist + turn) * Mathf.Rad2Deg + 3f * strain * Mathf.Sin(t * 40f)));
            head.localScale = Vector3.one * big;

            // The flukes: from along the chain, right over, to closed about the lamp; or wide, when it gapes.
            for (int i = 0; i < 4; i++)
            {
                float f = Tunnel.EaseInOut(unhooked[i]), gapeTo = Mathf.Lerp(62f, 11f, Tunnel.EaseInOut(shut)) + 2.5f * Mathf.Sin(t * 1.6f + i * 1.6f);
                // 180 lies back along the chain, 90 stands out, 0 points at you.
                float lie = Mathf.Lerp(179f, gapeTo, f) * Mathf.Deg2Rad;
                flukes[i].localRotation = Quaternion.LookRotation(P(0f, Mathf.Sin(lie), Mathf.Cos(lie)), Vector3.right);
                stages[i, 0].localPosition = P(0f, 0f, 1.13f * f);
                stages[i, 1].localPosition = P(0f, 0f, 2.27f * f);
            }
            PoseChain(Mathf.Max(dt, 0.0001f));
            foreach (Part p in windings) Show(p.T, p.Alive && free);
        }

        /// <summary>The chain goes from the shackle back, over in one long bend, and out to the weight.</summary>
        void PoseChain(float dt)
        {
            float t = FightTime;
            Vector3 root = head.TransformPoint(P(0f, 0f, -1.75f)), back = head.TransformDirection(Vector3.back);
            // Carried, it hangs coiled over behind the anchor like a tail.
            Vector3 rest = P(6.2f * Mathf.Sin(t * 0.55f), 6.6f + 0.8f * Mathf.Sin(t * 0.9f), CurrentZ + 3.5f), at = rest;
            bool swinging = swing != null && !swing.Dead;
            if (swinging)
            {
                float a = swing.Angle;
                at = Vector3.Lerp(Vector3.Lerp(rest, Forge.Polar(a, 10.5f, 4f), swing.Raised), Forge.Polar(a, 7.9f, 0.2f), swing.Level);
            }
            else if (slack) at = Vector3.Lerp(P(4.4f * Mathf.Sin(t * 0.8f), -5.6f + 0.5f * Mathf.Sin(t * 1.3f), 9f), rest, hauled);
            if (!free) at = root + back * Mathf.Lerp(2f, 13f, paid) + P(0f, 2f * paid, 0f);
            float hold = swinging && swing.Level > 0f ? 60f : 6f;
            flailAt = flailAt == Vector3.zero ? at : Vector3.Lerp(flailAt, at, 1f - Mathf.Exp(-dt * hold));
            Vector3 b = root + back * 5f, c = Vector3.Lerp(root, flailAt, 0.55f) + P(flailAt.x * 0.35f, flailAt.y * 0.35f, 6f), was = root;
            for (int i = 0; i < Links; i++)
            {
                float u = (i + 0.6f) / (Links + 0.2f), v = 1f - u;
                Vector3 p = v * v * v * root + 3f * v * v * u * b + 3f * v * u * u * c + u * u * u * flailAt;
                // A little slack in it, that runs down it when it is snatched.
                p += P(Mathf.Sin(t * 7f - i * 0.7f), Mathf.Cos(t * 6f - i * 0.7f), 0f) * (strain * u * v);
                ringed[i] = p;
                Transform l = links[i].parent;
                Vector3 along = p - was;
                was = p;
                l.position = p;
                if (along.sqrMagnitude > 0.0001f) l.rotation = Quaternion.LookRotation(along, Mathf.Abs(along.normalized.y) > 0.96f ? Vector3.right : Vector3.up);
                // As many links as there are, spread along what there is to reach.
                l.localScale = Vector3.one * Mathf.Clamp(along.magnitude / Pitch, 0.9f, 1.9f);
                if (!links[i].gameObject.activeSelf) links[i].gameObject.SetActive(true);
            }
            if (flail == null) return;
            Vector3 line = flailAt - ringed[Links - 2];
            float pace = (flailAt - flailWas).magnitude / dt;
            flailWas = flailAt;
            flail.position = flailAt;
            if (line.sqrMagnitude > 0.001f) flail.rotation = Quaternion.Slerp(flail.rotation, Quaternion.LookRotation(line, Vector3.right) * Quaternion.Euler(0f, 0f, t * 40f), 1f - Mathf.Exp(-dt * 12f));
            for (int k = 1; k < Weights; k++) if (coils[First + k].IsChildOf(flail)) coils[First + k].localRotation = Quaternion.Euler(Mathf.Clamp(pace * 0.3f, 0f, 9f) * Mathf.Sin(t * 9f - k), 0f, 0f);
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen), Core);
            if (Gated) gate.Remove();
            reeling = false;
            loose = P(0f, 0f, headZ);
            facing = Quaternion.Euler(0f, 180f, 0f);
            float z = headZ;
            // The chain snatches taut; the ship is pulled round by it, once, and again.
            for (int n = 0; n < 2; n++)
            {
                Rehang.Clang(P(0f, 0f, Mouth), Amber, 0.6f);
                strain = 1f;
                Bones.Jolt(0.8f);
                Quaternion from = ship.rotation;
                yield return Over(0.3f, e =>
                {
                    float pull = Mathf.Sin(e * Mathf.PI);
                    headZ = z - 1.4f * pull;
                    turret.rotation = Quaternion.Euler(-7f * pull, 180f, 0f);
                    ship.rotation = Quaternion.Euler(5f * e, 0f, 7f * e) * from;
                });
            }
            // Its own claws are thrown open, and it has gone.
            for (int i = 0; i < 4; i++) { claws[i].Aim = 62f; fingers[i].Aim = 50f; claws[i].Kick(500f); }
            hulk.Solid = false;
            Transform last = coils[First];
            if (coils[Coils - 2].IsChildOf(coils[Coils - 3])) Bones.Shed(coils[Coils - 2], P(4f, 5f, 5f));
            flail = NewNode("Flail");
            flail.SetPositionAndRotation(last.position, last.rotation);
            last.SetParent(flail, true);
            flailAt = flailWas = last.position;
            Vfx.I.Fireball(P(0f, 0f, Mouth), 2.6f, Amber);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.6f);
            Bones.Shed(ship, P(4f, 3f, 13f), 3f);
            Bones.Shed(turret, P(-1f, -5f, 12f), 3f);

            var go = new Rehang();
            go.Take(last, flail, P(0f, 0f, -0.6f), Quaternion.identity, 0f, 1f, default, 1.05f);
            for (int n = 0; n < 2; n++) Ride(windings[n], Joint(coils[First + n], "Winding", P(0f, 0f, 0.8f)));
            // One fluke at a time goes over, and each is heard to lock.
            for (int i = 0; i < 4; i++) go.At(1.15f + 0.22f * i, () => { Rehang.Clang(head.TransformPoint(P(0f, 1f, 1f)), Lamplight, 0.55f); strain = 0.7f; });
            go.At(0.55f, () => free = true);
            go.At(2.3f, () => { shutTo = 0f; AudioHub.I.Play(Sfx.WallPass, 1f, 0.5f); });
            go.At(2.75f, () =>
            {
                shutTo = 1f; strain = 1f;
                Vfx.I.Warp(head.position, Lamplight, 3f);
                AudioHub.I.Play(Sfx.BigBoom, 1f, 0.8f);
                Juice.I.Shake(0.55f); Juice.I.Flash(Lamplight, 0.15f);
            });
            go.At(3.2f, () => { });
            float start = CurrentZ = Mathf.Max(6f, z);
            yield return go.Run(t =>
            {
                paid = Tunnel.EaseInOut(t / 0.8f);
                big = Mathf.Lerp(1f, Grown, Tunnel.EaseInOut((t - 0.3f) / 1.6f));
                CurrentZ = Mathf.Lerp(start, Z, Tunnel.EaseInOut((t - 0.2f) / 1.8f));
                for (int i = 0; i < 4; i++) unhooked[i] = Mathf.Clamp01((t - 0.5f - 0.22f * i) / 0.75f);
            });
            CurrentZ = Z;
            foreach (Part p in windings) p.Targetable = true;
            yield return Wait(0.25f);
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            yield return Sling();
            yield return HaulIn(Halved ? 2.2f : 2.6f);
            yield return Bites(Halved ? 4 : 3);
            yield return Gape(Halved ? 3f : 3.4f);
            yield return Wait(0.3f);
        }

        /// <summary>The weight goes over the ring at you and swings there, farther each time.</summary>
        IEnumerator Sling()
        {
            Warn();
            StartCoroutine(Glide(1.2f, BodyAngle, 0f, 10f));
            strain = 1f;
            float at = PlayerReady ? G.Player.Angle : -Mathf.PI * 0.5f;
            // Lighter by a coil, it is narrower; and it always leaves the place across from it.
            swing = Pendulum.Create(G.HazardRoot, at, Halved ? 2.15f : 1.9f, Halved ? 2.05f : 1.8f, 0.2f + 0.055f * Coiled, 1.5f, Halved ? 5.6f : 5f, Amber);
            G.AddHazard(swing);
            yield return Wait(2.6f);
            yield return AimedBurst(() => head.position, 2, 0.4f, 13f);
            while (!swing.Dead && !swing.Done) yield return null;
        }

        /// <summary>In heaves, hand over hand.</summary>
        IEnumerator HaulIn(float seconds)
        {
            hauled = 0f;
            StartCoroutine(Home(1.2f));
            slack = Coiled > 0;
            int heard = 0;
            for (float t = 0f; t < seconds && Coiled > 0; t += Time.deltaTime)
            {
                float u = t / seconds * 5f, k = Mathf.Floor(u);
                hauled = 0.7f * (k + Tunnel.EaseInOut((u - k) * 1.8f)) / 5f;
                if (k > heard) { heard = (int)k; strain = 0.8f; AudioHub.I.Play(Sfx.Hit, 0.35f, 0.7f); }
                yield return null;
            }
            slack = false; hauled = 1f;
            yield return Wait(0.3f);
        }

        /// <summary>The grapnel opens, and goes for your lane, and shuts.</summary>
        IEnumerator Bites(int count)
        {
            for (int i = 0; i < count; i++)
            {
                shutTo = 0f; twistRate = 2f;
                bite = Blow(PlayerReady ? G.Player.Angle : 0f, 0f, 2f, 1f, 0.3f, 5f, 12f, 0f);
                yield return Wait(0.86f);
                twistRate = 0f; shutTo = 1f; shut = 0.5f;
                yield return Wait(0.14f);
                strain = 1f;
                Rehang.Clang(Tunnel.Ring(bite.Angle()), Lamplight, 0.7f);
                yield return Wait(Halved ? 0.5f : 0.7f);
            }
            yield return Wait(0.3f);
        }

        /// <summary>It has bitten on nothing too often: it hangs there with its flukes sprung.</summary>
        IEnumerator Gape(float seconds)
        {
            shutTo = 0f; twistRate = 0.5f;
            AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.6f);
            yield return Wait(0.3f);
            CoreOpen = true;
            yield return Wait(0.6f);
            yield return RingVolley(Halved ? 16 : 13, 74f, 11f);
            yield return Wait(Mathf.Max(0.3f, seconds - 0.9f));
            CoreOpen = false;
            shutTo = 1f; twistRate = 0f;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.5f);
            yield return Wait(0.45f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            if (p != windings[0] && p != windings[1]) return;
            Vector3 at = PartPos(p);
            Effects.I.Burst(at, Amber, 2.4f, 20, false);
            Vfx.I.Fireball(at, 1.8f, Amber);
            Effects.I.Debris(at, new Color(0.5f, 0.3f, 0.16f), 10, 2f);
            strain = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f);
            Juice.I.Shake(0.35f);
            // With both burst there is nothing left to hold the last of them on.
            if (Coiled == 0 && coils[Coils - 3].IsChildOf(flail)) Bones.Shed(coils[Coils - 3], P(3f, -4f, 6f), 2.4f);
        }

        protected override void OnSecondHalved()
        {
            strain = 1f;
            Effects.I.Burst(head.position, Lamplight, 2.4f, 18, false);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.7f);
            Juice.I.Shake(0.4f);
        }

        /// <summary>Its end: the lamp goes out, the flukes fall open one by one, and link by link the chain comes apart behind it as it sinks.</summary>
        IEnumerator Sink()
        {
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.9f);
            Juice.I.Shake(0.5f);
            Vfx.I.Fireball(head.position, 2.4f, Lamplight);
            if (flail != null) Bones.Shed(flail, P(3f, -3f, 6f), 3f);
            int next = Links - 1;
            Vector3 at = head.position;
            Quaternion was = head.rotation;
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                while (next >= 0 && next > Links - 1 - t / 1.7f * Links)
                {
                    Effects.I.Sparks(links[next].position, Amber, 3);
                    Bones.Shed(links[next], Random.insideUnitSphere * 3f + Vector3.forward * 5f, 2f);
                    if (next-- % 4 == 0) AudioHub.I.Play(Sfx.Hit, 0.4f, 0.6f + 0.02f * next);
                }
                for (int i = 0; i < 4; i++)
                {
                    float f = Mathf.Lerp(11f, 128f, Tunnel.EaseInOut((t - 0.35f * i) / 0.8f)) * Mathf.Deg2Rad;
                    flukes[i].localRotation = Quaternion.LookRotation(P(0f, Mathf.Sin(f), Mathf.Cos(f)), Vector3.right);
                }
                head.SetPositionAndRotation(at + P(0f, -0.9f * t * t, 1.4f * t * t), was * Quaternion.Euler(12f * t * t, 0f, 7f * t * t));
                loose = head.position;
                yield return null;
            }
            Blast(5f);
        }
    }

    /// <summary>
    /// The Anchor's weight swinging on its chain through the ring (RSG-T313): to and fro about one place, on an arc that grows. The whole of the arc it will
    /// come to is marked from the start, so the free place, across from it, can be seen. Solid.
    /// </summary>
    public sealed class Pendulum : Standing
    {
        const int Points = 33;
        float at, reach, pace, half;
        MeshRenderer mark;
        Skein arc;
        Color color;

        public static Pendulum Create(Transform parent, float at, float reach, float pace, float half, float warn, float hold, Color color)
        {
            Pendulum h = New<Pendulum>(parent, "Pendulum", warn, hold, true);
            h.at = at; h.reach = reach; h.pace = pace; h.half = half; h.color = color;
            h.mark = Mark(h.transform, at, half);
            h.arc = new Skein(h.transform, "Arc", 2, Points);
            h.Draw(0f);
            return h;
        }

        public bool Done => Age >= LiveTo;
        /// <summary>How far it has been taken up over its place, and how nearly it is level with the ring.</summary>
        public float Raised => Tunnel.EaseInOut(Age / Mathf.Max(0.1f, WarnTime - 0.25f)) * (1f - Left01);
        public float Level { get { float k = Mathf.Clamp01((Age - WarnTime + 0.2f) / 0.2f); return k * k * (1f - Tunnel.EaseInOut((Age - LiveTo) / 0.3f)); } }

        float AngleAt(float t)
        {
            float run = Mathf.Clamp(t - WarnTime, 0f, Hold), wide = reach * Mathf.Clamp01(0.45f + run / Mathf.Max(0.1f, Hold * 0.6f) * 0.55f);
            return at + wide * Mathf.Sin(run * pace);
        }
        public float Angle => AngleAt(Age);

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            float r = p.magnitude;
            return r > 0.68f && r < 1.4f && Mathf.Abs(Tunnel.Delta(AngleAt(t), Mathf.Atan2(p.y, p.x))) < half + hull / r;
        }

        /// <summary>The pilot goes to the place across from it and waits there.</summary>
        public override float LaneAt(float angle) => Age > LiveTo ? float.NaN : Tunnel.Wrap(at + Mathf.PI);

        protected override void Draw(float dt)
        {
            mark.enabled = Age < WarnTime && Blink;
            float shown = Mathf.Clamp01(Age * 3f) * (1f - Left01) * (Age < WarnTime ? 0.45f + 0.25f * Mathf.Sin(Age * 12f) : 0.3f);
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < Points; i++)
                {
                    float u = i / (Points - 1f) * 2f - 1f, end = Mathf.Clamp01((1f - Mathf.Abs(u)) * 14f);
                    arc.Set(s, i, Forge.Polar(at + u * (reach + half), Tunnel.RingRadius * (s == 0 ? 0.94f : 1.08f)), 0.22f, color, shown * end);
                }
            arc.Lay(1.8f);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.6f); Juice.I.Shake(0.35f); }
        protected override void OnDestroy() { arc?.Drop(); base.OnDestroy(); }
    }
}
