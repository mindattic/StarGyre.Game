using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The boss framework (RSG-T18). A boss sits deep in the tunnel at <see cref="Z"/>, built from destructible
    /// parts placed around the rim of the cone of fire (so the player shoots a part by orbiting to its angle) and
    /// a core that only takes damage while it is open. It runs Intro (flies in under a warning), Fight (the
    /// subclass's attack coroutine), Dying (chained explosions) and Done. Shared attack patterns: aimed burst,
    /// ring volley with one safe gap, spiral stream, and a telegraphed sweeping beam.
    /// </summary>
    public abstract class Boss : MonoBehaviour
    {
        public enum St { Intro, Fight, Dying, Done }

        public sealed class Part
        {
            public string Name;
            public Transform T;
            public float Angle;          // relative to the boss's spin
            public float Half = 0.35f;   // angular half-width that catches shots
            public float RadiusScale = 1f;
            public float ZOffset;
            public int Hp, Max;
            public bool Alive = true;
            public bool Targetable = true;
            /// <summary>Which of its boss's forms it belongs to (RSG-T313): 0 for all of them, else 1 or 2.</summary>
            public int Form;
            public Color Color;
            public float Size = 1f;
            public MeshRenderer[] R;
            public Material[] M;
            public float Flash;
            /// <summary>Whether the place it was shot off goes on burning; false for one that only folds away.</summary>
            public bool Burns = true;
            public float WorldAngle(float spin) => Tunnel.Wrap(Angle + spin);
        }

        public abstract string Title { get; }
        public abstract string Subtitle { get; }
        public virtual float Z => 17f;
        /// <summary>Its body, just as drawn, kills the ship that touches it (RSG-T212), for as long as it fights: not its wreck.</summary>
        public bool SolidBody => State == St.Fight;

        /// <summary>
        /// Health against plasma, as a multiple of what it was built with (RSG-T98), set from timed fights so none is over
        /// in seconds. Twin lasers meet a third of the extra, the single laser none, so a better gun is always quicker.
        /// </summary>
        protected virtual float Toughness => 1f;
        public St State { get; private set; } = St.Intro;
        public float CurrentZ { get; protected set; }
        public bool CoreOpen { get; protected set; }

        protected Game G;
        protected readonly List<Part> Parts = new List<Part>();
        protected Part Core;
        protected float Spin;
        protected float SpinSpeed;
        protected float FightTime;

        float introT;
        BossBeam beam;

        public float Health01
        {
            get
            {
                float hp = 0, max = 0;
                foreach (Part p in Parts) if (InForm(p)) { hp += Mathf.Max(0, p.Hp); max += p.Max; }
                if (Core != null) { hp += Mathf.Max(0, Core.Hp); max += Core.Max; }
                return max <= 0 ? 0 : hp / max;
            }
        }

        /// <summary>Which form it is in, 1 or 2 (RSG-T313). Its health is that form's own.</summary>
        public int Form { get; private protected set; } = 1;
        protected bool InForm(Part p) => p.Form == 0 || p.Form == Form;

        /// <summary>The core has gone: true if that was only the first of it, and it goes on.</summary>
        private protected virtual bool Rises() => false;
        /// <summary>Whether it is turning into its second form just now, for the film of it.</summary>
        internal virtual bool Becoming => false;
        private protected void Hush() { StopAllCoroutines(); beam.Stop(); }

        public void Init(Game game)
        {
            G = game;
            CurrentZ = Tunnel.FarZ - 5f;
            transform.position = new Vector3(0, 0, CurrentZ);
            beam = BossBeam.Create(transform.parent);
            Build();
            SetBudget();
            int gun = game.Player != null ? game.Player.Power : 1;
            float tough = 1f + (Toughness - 1f) * (gun >= 3 ? 1f : gun == 2 ? 0.35f : 0f);
            foreach (Part p in Parts) p.Hp = p.Max = Mathf.RoundToInt(p.Max * tough);
            if (Core != null) Core.Hp = Core.Max = Mathf.RoundToInt(Core.Max * tough);
            foreach (Part p in Parts) Capture(p);
            if (Core != null) Capture(Core);
            AudioHub.I.Play(Sfx.Warning, 0.8f);
        }

        static void Capture(Part p)
        {
            p.R = p.T.GetComponentsInChildren<MeshRenderer>();
            p.M = new Material[p.R.Length];
            for (int i = 0; i < p.R.Length; i++) p.M[i] = p.R[i].sharedMaterial;
        }

        /// <summary>A chance to set the health Build gave each part before the gun is allowed for (the kit's, by stage: RSG-T111).</summary>
        protected virtual void SetBudget() { }

        /// <summary>Make the model, filling <see cref="Parts"/> and <see cref="Core"/>.</summary>
        protected abstract void Build();

        /// <summary>The attack loop; runs until the core dies.</summary>
        protected abstract IEnumerator Fight();

        /// <summary>Per-frame animation (opening plates, sway...).</summary>
        protected virtual void Animate(float dt) { }

        protected virtual void OnPartDestroyed(Part p) { }

        protected Part AddPart(string name, Transform t, float angle, float half, int hp, Color color, float size = 1f, float radiusScale = 1f)
        {
            var p = new Part { Name = name, T = t, Angle = angle, Half = half, Hp = hp, Max = hp, Color = color, Size = size, RadiusScale = radiusScale };
            Parts.Add(p);
            return p;
        }

        protected virtual Vector3 PartPos(Part p) => Tunnel.Point(p.WorldAngle(Spin), CurrentZ + p.ZOffset, p.RadiusScale);
        /// <summary>Where the body is: dead centre, unless the boss moves about the tunnel (RSG-T111).</summary>
        protected virtual Vector3 BodyPos => new Vector3(0, 0, CurrentZ);
        protected Vector3 CentrePos => BodyPos;
        protected bool AnyPartAlive { get { foreach (Part p in Parts) if (p.Alive && p.Targetable) return true; return false; } }

        public void Tick(float dt)
        {
            switch (State)
            {
                case St.Intro:
                    introT += dt;
                    CurrentZ = Mathf.Lerp(Tunnel.FarZ - 5f, Z, Tunnel.EaseOut(Mathf.Clamp01((introT - RiftTime) / (IntroTime - RiftTime))));
                    if (introT >= IntroTime)
                    {
                        CurrentZ = Z;
                        State = St.Fight;
                        StartCoroutine(Fight());
                    }
                    break;
                case St.Fight:
                    FightTime += dt;
                    break;
            }
            Spin = Tunnel.Wrap(Spin + SpinSpeed * dt);
            transform.position = BodyPos;
            foreach (Part p in Parts)
            {
                if (p.T == null) continue;
                p.T.position = PartPos(p);
                p.T.rotation = Tunnel.FaceCentre(p.WorldAngle(Spin));
                TickFlash(p, dt);
            }
            if (Core != null) TickFlash(Core, dt);
            Animate(dt);
            if (State == St.Intro || !lit) Arrive(dt);
            if (State == St.Fight) Smoulder(dt);
            weak ??= new WeakLights(this);
            foreach (Part p in Parts) weak.Tick(p, Open(p), PartPos(p), false, dt);
            if (Core != null) weak.Tick(Core, Open(Core), SpotOf(Core), true, dt);
            beam.Tick(dt, G);
        }

        WeakLights weak;
        /// <summary>Can it be hurt just now, from somewhere (RSG-T333)?</summary>
        private protected virtual bool Open(Part p) => State == St.Fight && p.Alive && p.Targetable && (p != Core || CoreOpen);

        protected Vector3 SpotOf(Part p) => p != Core ? PartPos(p) : Core.T != null ? Core.T.position : CentrePos;

        /// <summary>
        /// The lit spot that a shot from this angle, and as deep as this, goes into, and the depth it strikes at (RSG-T338). The shot bends in to it over the last of its
        /// way, so that it is seen to go through whatever turns before the spot and to land on the spot itself.
        /// </summary>
        private protected virtual bool Lure(float angle, float from, out Vector3 at, out float plane, out Part to)
        {
            at = Vector3.zero; plane = 0f; to = null;
            if (State != St.Fight) return false;
            float best = float.MaxValue;
            foreach (Part p in Parts)
            {
                if (!Open(p)) continue;
                float d = Mathf.Abs(Tunnel.Delta(p.WorldAngle(Spin), angle));
                if (d < p.Half && d < best) { to = p; best = d; }
            }
            if (to == null && Core != null && Open(Core)) to = Core;
            if (to == null) return false;
            at = SpotOf(to);
            plane = at.z - 1.5f;
            return true;
        }

        const float Bend = 16f;
        /// <summary>Where a shot from this angle is at this depth, once a lit spot has it; false while nothing does.</summary>
        internal bool Draws(float angle, float z, out Vector3 at)
        {
            at = default;
            if (!Lure(angle, z - 3f, out Vector3 spot, out float plane, out _) || z < plane - Bend || z > plane + 6f) return false;
            z = Mathf.Min(z, plane);
            Vector3 p = Tunnel.Point(angle, z);
            at = Vector3.Lerp(p, new Vector3(spot.x, spot.y, z), Tunnel.EaseInOut(1f - (plane - z) / Bend));
            return true;
        }

        // ---------------------------------------------------------------- the entrance (RSG-T177)

        const float IntroTime = 2.8f, RiftTime = 0.7f;
        bool torn, lit;
        float riftIn;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        Color Hue => Core != null ? Core.Color : Parts.Count > 0 ? Parts[0].Color : Look.Danger;

        /// <summary>
        /// Light gathers at the end of the way, tears open, and it comes through dark: a shape against the glare. Its
        /// power comes up as it closes, stuttering, until it stops in front of you fully lit and vents.
        /// </summary>
        void Arrive(float dt)
        {
            MeshRenderer[] all = GetComponentsInChildren<MeshRenderer>();
            if (State != St.Intro)
            {
                lit = true;
                foreach (MeshRenderer r in all) r.SetPropertyBlock(null);
                Juice.I.Shake(0.55f);
                Juice.I.Flash(Hue, 0.16f);
                AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.5f);
                for (int i = 0; i < 14 && all.Length > 0; i++) Vfx.I.Burn(all[Random.Range(0, all.Length)].bounds.center, 1.5f, 1f);
                return;
            }
            float gather = Mathf.Clamp01(introT / RiftTime);
            Vector3 rift = new Vector3(0f, 0f, Tunnel.FarZ - 6f);
            riftIn -= dt;
            if (riftIn <= 0f && introT < 1.5f)
            {
                riftIn = 0.05f;
                float fade = introT < RiftTime ? gather : 1f - (introT - RiftTime) / 0.8f;
                Vfx.I.Wake(rift, Color.Lerp(Hue, Color.white, 0.3f) * fade, 4f + 15f * gather * fade);
                if (introT < RiftTime) Vfx.I.Warp(rift, Hue, 0.5f + 1.6f * gather);
            }
            if (!torn && introT >= RiftTime)
            {
                torn = true;
                Vfx.I.Warp(rift, Hue, 4.5f);
                Juice.I.Flash(Color.Lerp(Hue, Color.white, 0.5f), 0.3f);
                Juice.I.Shake(0.5f);
                AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.7f);
            }
            float power = Mathf.InverseLerp(1.3f, 2.55f, introT);
            // The lights catch, fail, and catch again on the way up.
            if (power > 0f && power < 1f) power *= Mathf.PerlinNoise(introT * 14f, 3f) > 0.42f ? 1f : 0.35f;
            float k = Mathf.Lerp(introT < RiftTime ? 0f : 0.05f, 0.99f, power);
            foreach (MeshRenderer r in all)
            {
                Material m = r.sharedMaterial;
                if (m == null || !m.HasProperty(BaseColor)) continue;
                Look.Fade(r, m.GetColor(BaseColor), m.HasProperty(EmissionColor) ? m.GetColor(EmissionColor) : Color.black, k);
            }
        }

        // ---------------------------------------------------------------- coming apart (RSG-T177)

        float smoulderIn;

        /// <summary>Where a part was shot away the wound burns for the rest of the fight.</summary>
        void Smoulder(float dt)
        {
            smoulderIn -= dt;
            if (smoulderIn > 0f) return;
            smoulderIn = 0.09f;
            foreach (Part p in Parts) if (!p.Alive && p.Burns && Random.value < 0.7f) Vfx.I.Burn(PartPos(p), 0.95f * p.Size, Random.Range(0.1f, 0.9f));
        }

        /// <summary>Everything still showing is cut to pieces and thrown, with fires going off all through it. The end of any boss.</summary>
        protected void BlowApart(float power = 1.7f, int most = 120)
        {
            MeshRenderer[] all = Showing();
            if (all.Length == 0) return;
            for (int i = 0; i < 9; i++) Vfx.I.Fireball(all[Random.Range(0, all.Length)].bounds.center, Random.Range(1.4f, 2.8f), Hue);
            Breakup.I.Wreck(transform, CentrePos, new Vector3(0f, 0f, 2f), power, 2.1f, 0.5f, most);
        }

        MeshRenderer[] Showing() => System.Array.FindAll(GetComponentsInChildren<MeshRenderer>(), r => r.enabled);

        /// <summary>Blasts run over its hull, quicker and quicker, each tearing off a piece of it.</summary>
        protected IEnumerator Rupture(float seconds, float share = 0.5f)
        {
            int start = Showing().Length, torn = 0;
            for (float t = 0f; t < seconds;)
            {
                MeshRenderer[] all = Showing();
                if (all.Length == 0) yield break;
                MeshRenderer r = all[Random.Range(0, all.Length)];
                Vector3 at = r.bounds.center;
                Vfx.I.Fireball(at, Random.Range(0.8f, 1.7f), Hue);
                if (torn < start * share) { torn++; Breakup.I.Wreck(r.transform, CentrePos, Vector3.zero, 1.3f, 1.6f, 0.6f, 7); }
                AudioHub.I.Play(Sfx.Boom, 0.7f, Random.Range(0.6f, 1.1f));
                Juice.I.Shake(0.22f);
                float step = Mathf.Lerp(0.26f, 0.07f, t / seconds) * Random.Range(0.7f, 1.3f);
                t += step;
                yield return new WaitForSeconds(step);
            }
        }

        static void TickFlash(Part p, float dt)
        {
            if (p.Flash <= 0f) return;
            p.Flash -= dt;
            if (p.Flash <= 0f) for (int i = 0; i < p.R.Length; i++) if (p.R[i] != null) p.R[i].sharedMaterial = p.M[i];
        }

        static void StartFlash(Part p)
        {
            p.Flash = 0.05f;
            foreach (MeshRenderer r in p.R) if (r != null) r.sharedMaterial = Look.Flash;
        }

        /// <summary>
        /// A player shot's flight this frame, from depth prevZ to z: true when the boss stopped it. One plane just in front
        /// of the body for most bosses; the kit's answer at the depth of each weak point (RSG-T111).
        /// </summary>
        public virtual bool SweepShot(float angle, float prevZ, float z, int damage)
        {
            if (State == St.Done) return false;
            float plane = CurrentZ - 1.5f;
            return prevZ < plane && z >= plane && TakeShot(angle, damage, Tunnel.Point(angle, plane));
        }

        /// <summary>A player shot reached the boss's plane at this angle. Always stops the shot.</summary>
        public bool TakeShot(float angle, int damage, Vector3 at)
        {
            if (State != St.Fight) { Effects.I.Sparks(at, Color.white, 2); return true; }
            Part best = null;
            float bestD = float.MaxValue;
            foreach (Part p in Parts)
            {
                if (!p.Alive || !p.Targetable) continue;
                float d = Mathf.Abs(Tunnel.Delta(p.WorldAngle(Spin), angle));
                if (d < p.Half && d < bestD) { best = p; bestD = d; }
            }
            if (best != null) { Damage(best, damage, at); return true; }
            if (CoreOpen && Core != null && Core.Alive) { Damage(Core, damage, at); return true; }
            Effects.I.Sparks(at, new Color(0.7f, 0.8f, 1f), 2);
            AudioHub.I.Play(Sfx.Ping, 0.25f);
            return true;
        }

        protected void Damage(Part p, int damage, Vector3 at)
        {
            if (!p.Alive) return;
            p.Hp -= damage;
            StartFlash(p);
            Effects.I.Sparks(at, p.Color, 3);
            AudioHub.I.Play(Sfx.Hit, 0.4f, p == Core ? 0.8f : 1f);
            if (p.Hp > 0) return;
            p.Alive = false;
            if (p == Core && Rises()) return;
            if (p == Core && SelfTest.Active) Debug.Log($"[StarGyre] boss down: {Title} in {FightTime:0.0}s, gun {G.Player.WeaponName}");
            Vector3 pos = p == Core ? CentrePos : PartPos(p);
            for (int i = 0; i < p.R.Length; i++) if (p.R[i] != null) p.R[i].sharedMaterial = p.M[i];     // not white-hot from the last hit
            Vfx.I.Fireball(pos, 1.9f * p.Size, p.Color);
            Effects.I.Burst(pos, p.Color, 2.2f * p.Size, 12, false);
            if (p != Core && p.T != null) Breakup.I.Wreck(p.T, pos, new Vector3(pos.x, pos.y, 0f).normalized * 3f, 1.4f, 1.6f, 0.55f, 16);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.2f);
            Juice.I.Shake(0.4f);
            Juice.I.HitStop(0.06f);
            G.AddScore(p == Core ? 10000 : 1500, pos);
            if (p == Core)
            {
                StopAllCoroutines();
                beam.Stop();
                StartCoroutine(DeathSequence());
                return;
            }
            if (p.T != null) p.T.gameObject.SetActive(false);
            OnPartDestroyed(p);
        }

        /// <summary>For the boss viewer (RSG-T196): bring it down to this share of its health as shots would, weak points first,
        /// whether or not they are open. 0 kills it.</summary>
        internal void BringTo(float share)
        {
            float max = 0f, left = 0f;
            foreach (Part p in Parts) if (InForm(p)) { max += p.Max; left += Mathf.Max(0, p.Hp); }
            if (Core != null) { max += Core.Max; left += Mathf.Max(0, Core.Hp); }
            float take = left - max * share;
            foreach (Part p in Parts.ToArray())
            {
                if (take < 1f || State != St.Fight) return;
                if (!p.Alive || p.Hp <= 0 || !InForm(p)) continue;
                int cut = Mathf.Min(p.Hp, Mathf.CeilToInt(take));
                take -= cut;
                Damage(p, cut, PartPos(p));
            }
            if (Core != null && Core.Alive && take >= 1f && State == St.Fight) Damage(Core, share <= 0f ? Core.Hp : Mathf.Min(Core.Hp - 1, Mathf.CeilToInt(take)), CentrePos);
        }

        /// <summary>For a boss whose end isn't an explosion (the Giant Mouth's swallow, RSG-T58).</summary>
        protected void MarkDying() => State = St.Dying;
        protected void Finish() => State = St.Done;

        protected virtual IEnumerator DeathSequence()
        {
            State = St.Dying;
            G.Shots.ClearEnemyShots();
            SpinSpeed *= 1.6f;
            // It breaks up from the outside in, holds together for one last breath while its heart runs away, and goes.
            yield return Rupture(2.3f);
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                Vfx.I.Wake(CentrePos, Color.Lerp(Core.Color, Color.white, t * 2f), 3f + 16f * t);
                Juice.I.Shake(0.05f);
                yield return null;
            }
            Vfx.I.Fireball(CentrePos, 4.5f, Core.Color);
            Effects.I.Burst(CentrePos, Core.Color, 4.5f, 26, false);
            BlowApart(2.1f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(1f);
            Juice.I.Flash(Color.white, 0.8f);
            Juice.I.HitStop(0.15f);
            foreach (Transform c in transform) c.gameObject.SetActive(false);
            yield return new WaitForSeconds(2.2f);      // while the pieces burn and go off
            State = St.Done;
        }

        public void Cleanup()
        {
            if (beam != null) Destroy(beam.gameObject);
            MeshKit.ReleaseOwned(gameObject);   // its arcs are built per boss
            Destroy(gameObject);
        }

        // ---------------------------------------------------------------- shared attack patterns

        protected bool PlayerReady => G.Player.Alive;

        protected IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.deltaTime; yield return null; }
        }

        protected Part RandomLivePart()
        {
            var live = new List<Part>();
            foreach (Part p in Parts) if (p.Alive && p.Targetable) live.Add(p);
            return live.Count == 0 ? null : live[Random.Range(0, live.Count)];
        }

        /// <summary>Snipes the player's angle from a point, a few shots in a row.</summary>
        /// <param name="stop">Ends the burst early: a part shot away mid-burst stops firing (RSG-T75).</param>
        protected IEnumerator AimedBurst(System.Func<Vector3> from, int count, float interval, float speed, System.Func<bool> stop = null)
        {
            for (int i = 0; i < count; i++)
            {
                if (stop != null && stop()) yield break;
                if (PlayerReady) G.Shots.FireEnemy(from(), G.Player.Angle, speed, 1.1f);
                yield return Wait(interval);
            }
        }

        /// <summary>A ring of shots at the whole orbit, leaving one gap the player must reach.</summary>
        protected IEnumerator RingVolley(int count, float gapDeg, float speed, float? safeAngle = null)
        {
            float safe = safeAngle ?? Random.value * Tunnel.TwoPi;
            float gap = gapDeg * Mathf.Deg2Rad * 0.5f;
            Vector3 from = CentrePos;
            for (int i = 0; i < count; i++)
            {
                float a = safe + gap + (Tunnel.TwoPi - gap * 2f) * (i + 0.5f) / count;
                G.Shots.FireEnemy(from + Tunnel.Point(a, CurrentZ, 0.35f) - new Vector3(0, 0, CurrentZ), a, speed, 1.2f);
            }
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f);
            yield return Wait(0.2f);
        }

        /// <summary>A corkscrew of shots that forces sustained orbiting.</summary>
        protected IEnumerator SpiralStream(int shots, float stepRad, float interval, float speed, System.Func<Vector3> from = null)
        {
            float a = PlayerReady ? G.Player.Angle + Mathf.PI * 0.6f : Random.value * Tunnel.TwoPi;
            float dir = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < shots; i++)
            {
                Vector3 origin = from != null ? from() : CentrePos;
                G.Shots.FireEnemy(origin, a, speed, 1f);
                a += stepRad * dir;
                yield return Wait(interval);
            }
        }

        /// <summary>Telegraphs a radial beam, then sweeps it around the ring; touching it is death.</summary>
        protected IEnumerator SweepBeam(float startAngle, float speed, float telegraph, float duration, float halfWidth)
        {
            beam.Begin(startAngle, speed, telegraph, duration, halfWidth, () => CurrentZ);
            yield return Wait(telegraph + duration + 0.1f);
        }

        protected Transform NewNode(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }
    }

    /// <summary>The sweeping beam: a flickering warning line first, then a solid beam from the boss to past the ring.</summary>
    public sealed class BossBeam : MonoBehaviour
    {
        Transform body;
        float angle, speed, telegraph, duration, half, t;
        bool on;
        System.Func<float> bossZ;

        public static BossBeam Create(Transform parent)
        {
            var go = new GameObject("Beam");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<BossBeam>();
            b.body = Blaze.Beam(go.transform, "Body", Look.Danger);
            b.body.gameObject.SetActive(false);
            return b;
        }

        public void Begin(float startAngle, float sweepSpeed, float telegraphTime, float activeTime, float halfWidth, System.Func<float> z)
        {
            angle = startAngle; speed = sweepSpeed; telegraph = telegraphTime; duration = activeTime; half = halfWidth;
            bossZ = z;
            t = 0f;
            on = true;
            body.gameObject.SetActive(true);
            AudioHub.I.Play(Sfx.Warning, 0.4f, 1.6f);
        }

        public void Stop() { on = false; body.gameObject.SetActive(false); }

        public void Tick(float dt, Game game)
        {
            if (!on) return;
            t += dt;
            bool active = t >= telegraph;
            if (active) angle = Tunnel.Wrap(angle + speed * dt);
            if (t >= telegraph + duration) { Stop(); return; }

            float z = bossZ();
            Vector3 from = new Vector3(0, 0, z);
            Vector3 to = Tunnel.Ring(angle) * 1.45f;
            to.z = -0.5f;
            bool blink = !active && Mathf.Repeat(t * 10f, 1f) < 0.5f;
            float width = active ? Mathf.Tan(half) * Tunnel.RingRadius * 0.55f : blink ? 0.06f : 0.02f;
            body.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            body.localScale = new Vector3(width, width, (to - from).magnitude);
            Blaze.Recolour(body, active ? new Color(1f, 0.35f, 0.25f) : Look.Danger);

            if (active)
            {
                PlayerShip ship = game.Player;
                if (ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(angle, ship.Angle)) < half) game.PlayerHit();
                if (Random.value < 0.4f) Effects.I.Sparks(Tunnel.Ring(angle) * 1.02f, new Color(1f, 0.5f, 0.3f), 1);
            }
        }
    }
}
