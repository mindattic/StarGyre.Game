using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The weak-point puzzles (RSG-T111). A weak point under a lock can only be hurt while the lock says so; its lamps
    /// (any mesh made with Lamp) are lit exactly then, so what is lit is always what can be shot.
    /// </summary>
    public abstract partial class KitBoss
    {
        protected abstract class Lock
        {
            internal readonly List<Part> Parts = new List<Part>();
            public virtual void Tick(float dt, KitBoss boss) { }
            /// <summary>Can it be hurt now? This is what lights its lamps, and all that a shot asks (RSG-T338).</summary>
            public abstract bool Open(Part p);
            /// <summary>Where the autopilot should stand; NaN for nowhere yet.</summary>
            public virtual float StandAt(Part p, KitBoss boss, ref bool roll) => Open(p) ? boss.AimAt(p) : float.NaN;
        }

        readonly List<Lock> locks = new List<Lock>();
        readonly Dictionary<Part, Lock> lockOf = new Dictionary<Part, Lock>();

        /// <summary>Put weak points (or the core, once CoreOpen) under a lock; one lock may hold several.</summary>
        protected T Guard<T>(T with, params Part[] parts) where T : Lock
        {
            if (!locks.Contains(with)) locks.Add(with);
            foreach (Part p in parts)
            {
                if (lockOf.TryGetValue(p, out Lock was)) was.Parts.Remove(p);
                lockOf[p] = with;
                with.Parts.Add(p);
            }
            return with;
        }

        /// <summary>Take a weak point's lock away: it can be hurt at any time.</summary>
        protected void Unguard(Part p)
        {
            if (lockOf.TryGetValue(p, out Lock was)) was.Parts.Remove(p);
            lockOf.Remove(p);
        }

        Lock LockOf(Part p) => p != null && lockOf.TryGetValue(p, out Lock l) ? l : null;

        /// <summary>Opens for a while, on its own clock or when an attack calls Show: the plate that slides back after a turn.</summary>
        protected sealed class Timed : Lock
        {
            readonly float open, shut;
            float clock, left;
            /// <summary>open and shut in seconds; leave shut out for one that opens only when Show is called.</summary>
            public Timed(float open, float shut = 0f, float start = 0f) { this.open = open; this.shut = shut; clock = start; }
            public void Show(float seconds) => left = Mathf.Max(left, seconds);
            public void Hide() { left = 0f; clock = 0f; }
            public override void Tick(float dt, KitBoss boss)
            {
                left -= dt;
                if (shut > 0f && boss.State == St.Fight) clock = Mathf.Repeat(clock + dt, open + shut);
            }
            public override bool Open(Part p) => left > 0f || (shut > 0f && clock >= shut);
        }

        /// <summary>One at a time in a set order, the lit one only; when the last goes, done is called (open the core, say).</summary>
        protected sealed class Sequence : Lock
        {
            readonly Action done;
            bool finished;
            public Sequence(Action done = null) { this.done = done; }
            public Part Next => Parts.Find(p => p.Alive);
            public override bool Open(Part p) => p == Next;
            public override void Tick(float dt, KitBoss boss)
            {
                if (finished || Parts.Count == 0 || Next != null) return;
                finished = true;
                done?.Invoke();
            }
        }

        /// <summary>Shots do nothing: only its own orb, shot back at it, hurts it. Throw one with ThrowOrb.</summary>
        protected sealed class Reflect : Lock
        {
            internal ReturnOrb Orb;
            public bool InFlight => Orb != null && !Orb.Dead;
            public override bool Open(Part p) => false;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => InFlight && !Orb.Returning ? Orb.Angle : float.NaN;
        }

        /// <summary>Opens only when the boss's own blow lands on it: it strikes where you stood, so stand there, then leave. The
        /// attack calls Land with the angle it struck.</summary>
        protected sealed class Bait : Lock
        {
            readonly float window, reach;
            float left;
            public Bait(float window = 3.5f, float reach = 0.4f) { this.window = window; this.reach = reach; }
            public bool Land(float angle, KitBoss boss)
            {
                foreach (Part p in Parts)
                    if (p.Alive && Mathf.Abs(Tunnel.Delta(boss.AimAt(p), angle)) < reach) { left = window; return true; }
                return false;
            }
            public override void Tick(float dt, KitBoss boss) => left -= dt;
            public override bool Open(Part p) => left > 0f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => boss.AimAt(p);
        }

        /// <summary>A guard that turns to face you faster than you can circle. Barrel roll and it loses you for a moment: its
        /// back, on the far side, is open until it finds you again.</summary>
        protected sealed class FarSide : Lock
        {
            const float TurnRate = 5.4f;    // the ship circles at 4.6
            readonly float window, half;
            float lost;
            bool wasRolling;
            /// <summary>The angle its guard faces; turn the shield's model to it in Pose.</summary>
            public float Facing { get; private set; } = -Mathf.PI * 0.5f;
            public bool Lost => lost > 0f;
            /// <summary>half: how far either side of where it faces is covered, in radians.</summary>
            public FarSide(float window = 1.7f, float half = 1.2f) { this.window = window; this.half = half; }
            public override void Tick(float dt, KitBoss boss)
            {
                PlayerShip ship = boss.G.Player;
                bool rolling = ship.Alive && ship.Rolling;
                lost -= dt;
                if (wasRolling && !rolling && ship.Alive) lost = window;
                wasRolling = rolling;
                if (!rolling && lost <= 0f && ship.Alive)
                    Facing = Tunnel.Wrap(Facing + Mathf.Clamp(Tunnel.Delta(Facing, ship.Angle), -TurnRate * dt, TurnRate * dt));
            }
            public override bool Open(Part p) => lost > 0f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll)
            {
                roll = !Lost && !boss.G.Player.Rolling && boss.G.Player.RollReady01 >= 1f;
                return Lost ? Tunnel.Wrap(Facing + Mathf.PI) : boss.G.Player.Angle;
            }
        }

        /// <summary>
        /// Throw a slow orb down the lane at this angle. Enough shots turn it round, and it flies home and takes a share of the
        /// target's health; left alone it reaches the ring, where a roll or a step aside dodges it.
        /// </summary>
        protected ReturnOrb ThrowOrb(Reflect from, Part target, float share, float angle, float speed = 9f, int hits = 14)
        {
            from.Orb = ReturnOrb.Create(G.HazardRoot, angle, CurrentZ - 2f, speed, hits, target.Color, () => CurrentZ - 1f, () => Strike(target, share));
            G.AddHazard(from.Orb);
            return from.Orb;
        }

        // ---- lamps

        readonly Dictionary<Part, bool> lit = new Dictionary<Part, bool>();

        private protected override bool Open(Part p) => !Turning && base.Open(p) && (LockOf(p)?.Open(p) ?? true);

        void Relight(Part p)
        {
            bool on = Open(p);
            if (lit.TryGetValue(p, out bool was) && was == on) return;
            lit[p] = on;
            for (int i = 0; i < p.R.Length; i++)
            {
                if (p.R[i] == null || p.R[i].name != LampName) continue;
                p.M[i] = on ? Look.Glow(WeakLights.Hue, 2.6f) : Look.Lit(p.Color * 0.22f, 0.02f);
                if (p.Flash <= 0f) p.R[i].sharedMaterial = p.M[i];
            }
            if (State == St.Fight) OnLit(p, on);
        }

        /// <summary>A weak point has just opened or shut: slide its plate, sound its click.</summary>
        protected virtual void OnLit(Part p, bool open) { }
    }
}
