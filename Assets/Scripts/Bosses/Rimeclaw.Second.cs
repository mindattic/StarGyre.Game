using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Rimeclaw's second form (RSG-T313): it freezes solid, and then what was keeping it alive under the ice breaks through. The shell
    /// splits down the back and stands open in two rows of ribs over a white-hot pile; the crest runs off it as water; and the six broken claws,
    /// each down to its one fixed finger, are driven out as scythes for it to stand on. It boils half the ring and lets the rest freeze:
    /// stand on the ice while the heat strikes, and on the melted ground when the ice comes up. It has to vent between, heart bare; and when it
    /// marches on the ring its last scythe sticks fast, and the joint can be shot from beside it.
    /// </summary>
    public sealed partial class Rimeclaw
    {
        static readonly Color WhiteHot = new Color(1f, 0.78f, 0.5f), Ember = new Color(1f, 0.32f, 0.05f);
        const int Bands = 5;
        static readonly int LightId = Shader.PropertyToID("_LightColor");
        readonly Skeleton.Hinge[] bands = new Skeleton.Hinge[Bands * 2];
        readonly Transform[] coals = new Transform[Bands + 1];
        readonly Part[] joints = new Part[Claws];
        readonly LimbBlow[] stabs = new LimbBlow[Claws];
        readonly bool[] stands = new bool[Claws];
        Material ember, hotGem, hotPale;
        float heat, heatTo, spread, spreadTo, opened;     // how hot it is; how far the ribs stand open; how many pairs have gone
        int stuck = -1;
        bool bare, changed;

        public override bool HasSecond => true;
        protected override int SecondCore => 72;
        protected override float SecondUptime => 0.19f;

        void BuildSecond()
        {
            hotGem = Skins.Of(Surface.Molten, new Color(0.5f, 0.16f, 0.04f), 0.9f, 0.7f, new Color(1.4f, 0.5f, 0.1f));
            hotPale = Skins.Of(Surface.Molten, new Color(0.9f, 0.5f, 0.2f), 0.9f, 0.9f, new Color(1.6f, 0.9f, 0.4f));
            ember = new Material(Look.Glow(Ember, 0.01f));
            // The pile: hoops of it lie on the body under the shell, and one line down the back.
            for (int k = 0; k < Bands; k++)
            {
                float w = 5.55f - Mathf.Abs(k - 1.4f) * 0.55f, h = 1.86f - Mathf.Abs(k - 1.2f) * 0.13f, z = -0.45f + k * 1.25f;
                var path = new Vector3[11];
                for (int n = 0; n < path.Length; n++) { float a = Mathf.Lerp(0.05f, Mathf.PI - 0.05f, n / 10f); path[n] = P(Mathf.Cos(a) * w * 0.49f, 0.08f + Mathf.Sin(a) * h, z + 0.16f * (n % 2)); }
                coals[k] = Bit(trunk, "Pile", Foundry.Rod("rime pile" + k, 7, 0.2f, 0.2f, path), ember);
            }
            coals[Bands] = Bit(trunk, "Pile", Foundry.Rod("rime pile spine", 7, 0.3f, 0.12f, P(0f, 1.6f, -1.1f), P(0f, 1.95f, 0.4f), P(0f, 1.95f, 2.4f), P(0f, 1.5f, 4.9f)), ember);
            for (int i = 0; i < Claws; i++)
            {
                Claw c = claws[i];
                Part p = joints[i] = WeakPoint("Joint " + (i + 1), c.Part.Angle, 0.5f, 11, Ember, 0.8f, -3f, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                Lamp(p.T, Foundry.Lathe("rime hot joint", 11, new Vector2(-0.4f, 0.5f), new Vector2(-0.25f, 0.95f), new Vector2(0.25f, 0.95f), new Vector2(0.4f, 0.5f)), Vector3.zero);
                for (int k = 0; k < 6; k++) Bit(p.T, "Slag", MeshKit.Octa(0.16f, 0.5f, 0.2f), pale, Forge.Polar(k * Tunnel.TwoPi / 6f, 0.92f), P(0f, 0f, k * 60f - 90f));
                Ride(p, c.Arm.Lower);
                int n = i;
                Guard(new When(q => stuck == n), p);
            }
        }

        protected override void PoseSecond(float dt)
        {
            if (!changed)
            {
                foreach (Transform c in coals) Show(c, false);
                foreach (Part p in joints) Show(p.T, false);
                return;
            }
            bool dying = State == St.Dying;
            heat = Mathf.MoveTowards(heat, heatTo, dt * 1.5f);
            spread = Mathf.MoveTowards(spread, spreadTo, dt * 1.8f);
            float flicker = 0.8f + 0.2f * Mathf.PerlinNoise(FightTime * 9f, 2f), hot = heat * flicker;
            ember.SetColor("_BaseColor", Color.Lerp(new Color(0.12f, 0.03f, 0.02f), Color.Lerp(Ember, WhiteHot, hot), hot) * (0.3f + 2.2f * hot));
            foreach ((Material m, Color c, Color glow) in skins)
            {
                // Its frozen seams are what shows the fire.
                m.SetColor("_BaseColor", Color.Lerp(Color.Lerp(c, new Color(0.4f, 0.46f, 0.5f), glaze * 0.7f), c * 0.75f, heat));
                m.SetColor("_EmissionColor", Color.Lerp(glow, Ember * 0.06f, heat));
                m.SetColor(LightId, Color.Lerp(new Color(0.012f, 0.07f, 0.11f), Ember * 1.5f, hot));
            }
            for (int k = 0; k < Bands; k++)
                for (int s = 0; s < 2; s++)
                    bands[k * 2 + s].Aim = opened * Bands < k ? 0f : (58f + k * 9f) * spread + 5f * Mathf.Sin(FightTime * 1.7f - k * 0.7f) * spread;
            if (heat > 0.5f && Random.value < dt * 14f * spread) Vfx.I.Burn(trunk.TransformPoint(P(Random.Range(-1.2f, 1.2f), 2f, Random.Range(-0.5f, 4f))), 0.9f, Random.Range(0.4f, 1f));
            if (dying) return;

            float t = FightTime;
            keel.Lean = P(-4f + 4f * Mathf.Sin(t * 0.8f) - (bare ? 10f : 0f), 4f * Mathf.Sin(t * 0.5f), 3f * Mathf.Sin(t * 0.63f));
            keel.Shift = P(0.25f * Mathf.Sin(t * 0.63f), 0.3f * Mathf.Sin(t * 1.25f), bare ? 0.7f : 0f);
            Vector3 to = trunk.InverseTransformPoint(PlayerReady ? G.Player.Position : Vector3.zero) - neck.T.localPosition;
            neck.Aim = Mathf.Clamp(-Mathf.Atan2(to.x, -to.z) * Mathf.Rad2Deg, -24f, 24f);
            nod.Aim = bare ? -18f : 6f * Mathf.Sin(t * 1.1f);
            tail.Bend = P(-20f + 6f * Mathf.Sin(t), 12f * Mathf.Sin(t * 0.7f), 0f);
            for (int i = 0; i < Legs; i++) legs[i].Reach = P((i < 2 ? -1f : 1f) * 3.4f, -3.6f + 0.2f * Mathf.Sin(t + i), 4.6f + i % 2);     // folded up under it: it does not walk on these now
            for (int i = 0; i < Claws; i++) if (stands[i] && !claws[i].Arm.Limp) PoseScythe(i, dt);
        }

        /// <summary>Planted wide on the rim, or raised and driven down where its blow is.</summary>
        void PoseScythe(int i, float dt)
        {
            Claw c = claws[i];
            LimbBlow b = stabs[i];
            float a = c.Part.Angle + 0.03f * Mathf.Sin(FightTime * 0.9f + i), depth = CurrentZ - 3.4f;
            Vector3 wrist = Forge.Polar(a, 9.2f, CurrentZ - 0.6f), way = Forge.Polar(a, 0.42f, -0.9f);
            float quick = 7f;
            if (b != null && !b.Dead)
            {
                float at = b.Angle(), down = b.Down;
                way = Vector3.Slerp(Forge.Polar(at, -0.75f, -0.4f), Forge.Polar(at, -0.3f, -0.95f), down).normalized;
                Vector3 tip = Forge.Polar(at, Mathf.Lerp(12.5f, 8f, down), Mathf.Lerp(3.5f, -0.5f, down));
                wrist = Vector3.Lerp(wrist, tip - way * (4.3f * Big * c.Palm.localScale.x), b.Raised);
                quick = 18f;
            }
            else if (depth < 4f) wrist += Forge.Polar(a, 1.6f, 1f);     // close in, the others are held up clear of the ring
            c.Arm.Reach = Vector3.Lerp(c.Arm.Reach, trunk.InverseTransformPoint(wrist), 1f - Mathf.Exp(-quick * 1.6f * dt));
            c.Arm.Elbow = trunk.InverseTransformDirection(Forge.Polar(a, 0.7f, -0.2f) + Forge.Polar(a + c.Side * 1.57f, 0.8f));
            Turn(c, way, quick, dt);
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            changed = true;
            Guard(new When(p => CoreOpen), Core);
            frozen = true;
            glaze = 0.2f;
            ice.On = true;          // it glazes over, for the last time
            keel.Shift = P(0f, -0.7f, 0.5f);
            AudioHub.I.Play(Sfx.Ping, 0.9f, 0.35f);
            var go = new Rehang();
            go.At(1f, () =>
            {
                ice.On = false;
                Core.Color = WhiteHot;
                heatTo = 0.6f;
                foreach (Transform t in coals) t.gameObject.SetActive(true);
                AudioHub.I.Play(Sfx.BigBoom, 0.9f, 1.5f);
                Juice.I.Shake(0.4f);
            });
            for (int k = 0; k < Bands; k++)
            {
                // The shell parts down the back, from the shoulders to the tail.
                int n = k;
                go.At(1.25f + 0.2f * k, () =>
                {
                    opened = (n + 0.5f) / Bands;
                    spreadTo = 1f;
                    for (int s = 0; s < 2; s++) bands[n * 2 + s].Kick(260f);
                    Vector3 at = trunk.TransformPoint(P(0f, 2.1f, -0.4f + n * 1.25f));
                    Vfx.I.Fireball(at, 1.5f, WhiteHot);
                    Effects.I.Burst(at, Steam, 2.2f, 14, false);
                    Effects.I.Debris(at, Frost, 5, 1.2f);
                    AudioHub.I.Play(Sfx.Boom, 0.7f, 1.3f - 0.1f * n);
                    keel.Kick(P(0f, 1.5f, 0f), P(-12f, 0f, (n % 2 * 2 - 1) * 14f));
                });
            }
            for (int n = 0; n < Claws; n++)
            {
                // Bottom pair first, then the middle, then the top: it gets up.
                int i = n % 2 == 0 ? 2 - n / 2 : 5 - n / 2;
                Claw c = claws[i];
                go.At(1.9f + 0.2f * n, () =>
                {
                    c.Arm.Limp = false;
                    c.Arm.Hz = 2.2f;
                    c.Arm.Reach = c.Arm.At.At;
                    stands[i] = true;
                    joints[i].T.gameObject.SetActive(true);
                    Vfx.I.Fireball(c.Palm.position, 1f, Ember);
                    AudioHub.I.Play(Sfx.Hit, 0.6f, 0.6f);
                });
                go.At(2.35f + 0.2f * n, () => Rehang.Clang(c.Tip.position, Ember, 0.6f));
            }
            go.Take(keel, P(0f, 0.7f, 0.4f), Quaternion.Euler(24f, 0f, 0f), 1.9f, 1.7f, P(0f, 0.8f, 0f));
            go.At(3.65f, () =>
            {
                heatTo = 1f;
                bare = true;
                foreach (Skeleton.Hinge h in plates) h.Kick(500f);
                Vfx.I.Warp(Core.T.position, WhiteHot, 3.2f);
                Vfx.I.Fireball(Core.T.position, 2.4f, WhiteHot);
                AudioHub.I.Play(Sfx.BigBoom, 1f, 0.45f);
                Juice.I.Shake(0.7f); Juice.I.Flash(WhiteHot, 0.35f); Juice.I.Aberrate(0.6f);
            });
            go.At(4.5f, () => bare = false);
            yield return go.Run(t =>
            {
                for (int k = 0; k < Crests; k++)
                {
                    // The ice of the crest runs off it.
                    float left = 1f - Mathf.Clamp01((t - 1.1f - 0.09f * k) / 1.3f);
                    crests[k].T.localScale = new Vector3(left, left, Mathf.Max(0.02f, left));
                    if (left > 0f && left < 1f && Random.value < 0.2f) Effects.I.Burst(crests[k].T.position, Steam, 0.9f, 3, false);
                    if (left <= 0f) crests[k].T.gameObject.SetActive(false);
                }
                if (t < 1f) Juice.I.Shake(0.02f + 0.05f * t);
            });
            opened = 1f;
            foreach (Part p in joints) p.Targetable = true;
            yield return Wait(0.3f);
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            int turns = Halved ? 3 : 2;
            for (int i = 0; i < turns; i++)
            {
                heatTo = 0.45f + 0.55f * (i + 1f) / turns;
                yield return Thaw();
                yield return Wait(Halved ? 0.2f : 0.45f);
            }
            yield return Vent(Halved ? 4.6f : 4.2f);
            yield return Wait(0.4f);
            yield return March();
        }

        /// <summary>Three of the ring's six stretches boil; then the other three freeze, and stand.</summary>
        IEnumerator Thaw()
        {
            Warn();
            float at = (PlayerReady ? G.Player.Angle : 0f) + Random.Range(-0.3f, 0.3f), part = Tunnel.TwoPi / 6f;
            var hot = new bool[6];
            hot[0] = true;          // where you are is always one that boils
            for (int left = 2; left > 0;) { int k = Random.Range(1, 6); if (!hot[k]) { hot[k] = true; left--; } }
            var burn = new List<float>();
            for (int k = 0; k < 6; k++) if (hot[k]) burn.Add(at + k * part);
            float warn = Halved ? 1.15f : 1.35f;
            Slices(part * 0.5f - 0.05f, Ember, warn, 0.35f, burn.ToArray());
            G.AddHazard(Refreeze.Create(G.HazardRoot, at, hot, warn, warn + 1.25f, Halved ? 1.4f : 1.7f, Frost, Ember));
            yield return Wait(warn);
            for (int k = 0; k < 6; k++) if (hot[k]) { Vector3 p = Tunnel.Ring(at + k * part); Effects.I.Burst(p * 1.1f, Steam, 2f, 8, false); Vfx.I.Burn(p, 2f, 1f); }
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.8f);
            yield return Wait(1.25f + (Halved ? 1.2f : 1.5f));
        }

        /// <summary>It cannot hold the heat: the plates go up, the ribs stand wide and it blows steam down the lane at you.</summary>
        IEnumerator Vent(float seconds)
        {
            AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.5f);
            spreadTo = 1.35f; heatTo = 1f;
            CoreOpen = true;
            float next = 0.7f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (t >= next && t < seconds - 0.8f)
                {
                    next += Halved ? 0.75f : 0.95f;
                    Column(PlayerReady ? G.Player.Angle : 0f, 0.2f, Steam, 0.75f, 0.45f);
                }
                yield return null;
            }
            CoreOpen = false;
            spreadTo = 0.75f; heatTo = 0.3f;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.4f);
        }

        /// <summary>It comes up to the ring and walks on it, scythe after scythe round the lane, and the last one goes in too deep.</summary>
        IEnumerator March()
        {
            Warn();
            StartCoroutine(Glide(1.3f, BodyAngle, 0f, 7f));
            yield return Wait(0.35f);
            var order = new List<int>();
            for (int i = 0; i < Claws; i++) if (!claws[i].Arm.Limp) order.Add(i);
            if (order.Count == 0) { yield return Wait(1f); yield return Home(1f); yield break; }
            order.Sort((x, y) => Mathf.Repeat(claws[x].Part.Angle, Tunnel.TwoPi).CompareTo(Mathf.Repeat(claws[y].Part.Angle, Tunnel.TwoPi)));
            if (Random.value < 0.5f) order.Reverse();
            int steps = order.Count + (Halved ? order.Count / 2 : 0);
            for (int n = 0; n < steps; n++)
            {
                int i = order[n % order.Count];
                stabs[i] = Blow(claws[i].Part.Angle, 0f, 0.95f, 1.05f, 0.42f, 6.4f, 11f);
                yield return Wait(Halved ? 0.27f : 0.33f);
            }
            yield return Wait(0.7f);
            // The one nearest to you.
            int last = order[0];
            foreach (int i in order) if (Mathf.Abs(Tunnel.Delta(claws[i].Part.Angle, G.Player.Angle)) < Mathf.Abs(Tunnel.Delta(claws[last].Part.Angle, G.Player.Angle))) last = i;
            float hold = Halved ? 2.7f : 3.1f;
            stabs[last] = Blow(claws[last].Part.Angle, 0f, 0.95f, 1.1f, hold, 6.4f, 11f);
            yield return Wait(1.1f);
            stuck = last;
            AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.6f);
            for (float t = 0f; t < hold - 0.1f && joints[last].Alive; t += Time.deltaTime)
            {
                // It heaves at it.
                if (Random.value < Time.deltaTime * 5f) { keel.Kick(P(0f, 0f, 1.2f), P(-8f, 0f, claws[last].Side * 10f)); Effects.I.Debris(claws[last].Tip.position, Frost, 3, 1f); }
                yield return null;
            }
            stuck = -1;
            yield return Home(1.1f);
            yield return Wait(0.3f);
        }

        void LoseScythe(int i)
        {
            Claw c = claws[i];
            stabs[i]?.LetGo();
            stands[i] = false;
            Vfx.I.Fireball(c.Arm.Lower.position, 1.8f, WhiteHot);
            Bones.Shed(c.Arm.Lower, trunk.TransformDirection(c.Out) * 6f + Vector3.up * 2f + Vector3.back * 2f, 2.6f);
            c.Arm.Limp = true;
            keel.Kick(P(-c.Side * 2f, 0f, 1f), P(0f, c.Side * -50f, c.Side * 40f));
        }

        protected override void OnSecondHalved()
        {
            for (int s = 0; s < 2; s++) Bones.Shed(bands[(Bands - 1) * 2 + s].T, P(s == 0 ? 6f : -6f, 4f, -2f));
            Vfx.I.Fireball(trunk.TransformPoint(P(0f, 2f, 4f)), 2.2f, WhiteHot);
        }
    }

    /// <summary>
    /// What the Rimeclaw's heat leaves of the ring (RSG-T313): six even stretches, and those that were not boiled freeze. Rime creeps over them while the
    /// others still steam, then ridges of ice shoot up, stand a while, and break off. Solid. A warm line marks the melted ones: that is where to be.
    /// </summary>
    public sealed class Refreeze : Standing
    {
        const int Each = 8, Points = 9;
        const float Half = Mathf.PI / 6f, Rise = 0.4f;
        float at, melts;
        bool[] hot;
        Color cold, warm;
        readonly List<Transform> spikes = new List<Transform>();
        readonly List<Vector2> seat = new List<Vector2>();      // angle, and how tall
        Skein lines;

        public static Refreeze Create(Transform parent, float at, bool[] hot, float melts, float warn, float hold, Color cold, Color warm)
        {
            Refreeze h = New<Refreeze>(parent, "Refreeze", warn, hold, true);
            h.at = at; h.hot = hot; h.melts = melts; h.cold = cold; h.warm = warm;
            Material ice = Skins.Of(Surface.Ice, new Color(0.3f, 0.52f, 0.64f), 1.8f, 0.2f), pale = Skins.Of(Surface.Ice, new Color(0.5f, 0.68f, 0.76f), 1.4f, 0.3f);
            Mesh spike = Foundry.Lathe("rime ridge spike", 6, new Vector2(0f, 0f), new Vector2(0.02f, 0.5f), new Vector2(1.1f, 0.42f), new Vector2(2f, 0.2f), new Vector2(2.6f, 0f));
            for (int k = 0; k < 6; k++)
            {
                if (hot[k]) continue;
                for (int i = 0; i < Each; i++)
                {
                    float a = at + k * Half * 2f + ((i + 0.5f) / Each * 2f - 1f) * (Half - 0.09f), tall = 1f + 0.22f * Mathf.Sin(i * 2.4f + k);
                    Transform t = Smith.Bit(h.transform, "Ridge", spike, i % 3 == 0 ? pale : ice);
                    // From outside the ring in across it, leaning this way and that along it and toward you.
                    t.localPosition = Forge.Polar(a, 9.6f, 0.5f * (i % 2));
                    t.localRotation = Quaternion.LookRotation(Forge.Polar(a + 0.28f * Mathf.Sin(i * 1.9f), -1f, i % 2 == 0 ? -0.18f : 0.12f), Vector3.back);
                    h.spikes.Add(t); h.seat.Add(new Vector2(a, tall));
                }
            }
            h.lines = new Skein(h.transform, "Ground", 6, Points);
            h.Draw(0f);
            return h;
        }

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            float r = p.magnitude;
            if (r < 0.78f - hull || r > 1.3f) return false;
            float a = Mathf.Repeat(Mathf.Atan2(p.y, p.x) - at + Half, Tunnel.TwoPi);
            int k = Mathf.Min(5, Mathf.FloorToInt(a / (Half * 2f)));
            float off = Mathf.Abs(a - (k + 0.5f) * Half * 2f), wide = hull / Mathf.Max(0.3f, r);
            return !hot[k] && off < Half - 0.05f + wide;
        }

        protected override void Draw(float dt)
        {
            float up = Mathf.Clamp01((Age - WarnTime + Rise) / Rise), creep = Mathf.Clamp01((Age - melts) / Mathf.Max(0.1f, WarnTime - melts - Rise)), gone = Left01;
            float grown = 0.16f * Tunnel.EaseInOut(creep) + 0.84f * up * up;
            for (int i = 0; i < spikes.Count; i++)
            {
                bool on = grown > 0.01f && gone < 1f;
                if (spikes[i].gameObject.activeSelf != on) spikes[i].gameObject.SetActive(on);
                if (!on) continue;
                float s = seat[i].y * (1f - 0.9f * gone * gone);
                spikes[i].localScale = new Vector3(1.15f, 1.15f, Mathf.Max(0.02f, grown * s));
            }
            float shown = Mathf.Clamp01(Age * 3f) * (1f - gone), beat = Age < WarnTime ? 0.6f + 0.4f * Mathf.Sin(Age * 14f) : 0.7f;
            for (int k = 0; k < 6; k++)
                for (int i = 0; i < Points; i++)
                {
                    float u = i / (Points - 1f), end = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 8f);
                    bool safe = hot[k] ? Age > melts + 0.35f : Age < melts + 0.35f;
                    lines.Set(k, i, Forge.Polar(at + k * Half * 2f + (u * 2f - 1f) * (Half - 0.12f), Tunnel.RingRadius * 1.13f), 0.34f, hot[k] ? warm : cold, shown * end * (safe ? beat : 0.15f));
                }
            lines.Lay(2f);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.6f, 1.6f); AudioHub.I.Play(Sfx.Ping, 0.7f, 0.5f); Juice.I.Shake(0.25f); }
        protected override void OnDestroy() => lines?.Drop();     // the ice itself is shared
    }
}
