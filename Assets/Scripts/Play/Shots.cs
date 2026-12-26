using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Every projectile (RSG-T11). Player shots ride the cone of fire from the ring to the vanishing point, so a
    /// shot fired at angle a hits whatever sits at angle a at any depth; hits are swept along the shot's path each
    /// frame so fast shots can't skip through a target. Enemy shots fly in straight lines at points on the ring.
    /// </summary>
    public sealed class Shots : MonoBehaviour
    {
        sealed class PShot { public Transform T; public PlasmaBall Ball; public float Angle, Z, MoteIn, Clear, Stop; public int Damage; public bool Plasma, Turn; }
        sealed class EShot { public Transform T; public Vector3 Pos, Vel, Clear; public float Size, Since; public int Frames; }

        readonly List<PShot> player = new List<PShot>();
        readonly List<EShot> enemy = new List<EShot>();
        readonly Stack<PShot> pPool = new Stack<PShot>();
        readonly Stack<PShot> plasmaPool = new Stack<PShot>();
        readonly Stack<EShot> ePool = new Stack<EShot>();
        bool turn;
        static readonly Color SolidSpark = new Color(1f, 0.72f, 0.35f);
        // How far into an obstacle a shot still reaches, so the obstacle can answer for it; and how far from its muzzle
        // an enemy's shot is before the scenery counts, so it leaves whatever fired it.
        const float Into = 1.5f, Muzzle = 1.5f;

        // Plasma (RSG-T68): a ball wider than a bolt, so it also catches what sits just beside its line.
        const float PlasmaSpread = 0.09f;

        public int PlayerShotCount => player.Count;

        /// <summary>The ship's own newest shots still close by it, for its mirror image (RSG-T322): how many were put in at.</summary>
        internal int Near(Vector3[] at)
        {
            int n = 0;
            for (int i = player.Count - 1; i >= 0 && n < at.Length; i--) if (player[i].Z < 14f) at[n++] = player[i].T.position;
            return n;
        }

        /// <summary>Enemy fire between the ship and the middle distance, for the light it throws (RSG-T323): how many were put in at.</summary>
        internal int Hostile(Vector3[] at)
        {
            int n = 0;
            for (int i = 0; i < enemy.Count && n < at.Length; i++) if (enemy[i].Pos.z > -4f && enemy[i].Pos.z < 55f) at[n++] = enemy[i].Pos;
            return n;
        }

        /// <summary>A plasma ball (RSG-T68): the top gun's big blue-white shot, one of a staggered pair (RSG-T96), all particles
        /// (RSG-T247). Late is how long ago, within this frame, it left the gun: it starts that much further on, so that the spacing
        /// between shots is exact whatever the frame rate.</summary>
        public void FirePlasma(float angle, int damage, float late = 0f)
        {
            if (player.Count > 60) return;
            PShot s = plasmaPool.Count > 0 ? plasmaPool.Pop() : null;
            if (s == null)
            {
                PlasmaBall ball = PlasmaBall.Create(transform);
                s = new PShot { T = ball.transform, Ball = ball, Plasma = true };
            }
            Launch(s, angle, damage, late);
            s.Ball.Light();
        }

        void Launch(PShot s, float angle, int damage, float late)
        {
            s.Angle = angle;
            s.Clear = 0.6f;
            s.Stop = float.MaxValue;
            s.Z = 0.6f + late * Tuning.D.shotSpeed;
            s.Damage = damage;
            s.Turn = turn = !turn;
            Orient(s);
            player.Add(s);
        }

        public void FirePlayer(float angle, int damage, float late = 0f)
        {
            if (player.Count > 60) return;
            PShot s = pPool.Count > 0 ? pPool.Pop() : new PShot { T = Blaze.Shot(transform, "Shot", Look.PlayerShot, 0.16f, 10f, 0.2f) };
            s.T.gameObject.SetActive(true);
            Launch(s, angle, damage, late);
        }

        public void FireEnemy(Vector3 from, float targetAngle, float speed, float size = 1f)
        {
            Vector3 target = Tunnel.Ring(targetAngle) * 1.04f;
            target.z = -1f;
            FireEnemyAt(from, target, speed, size);
        }

        public void FireEnemyAt(Vector3 from, Vector3 target, float speed, float size = 1f)
        {
            EShot s = ePool.Count > 0 ? ePool.Pop() : null;
            if (s == null)
            {
                s = new EShot { T = Blaze.Shot(transform, "EnemyShot", Look.EnemyShot, 0.32f, 5f) };
            }
            s.T.gameObject.SetActive(true);
            s.Pos = from;
            s.Vel = (target - from).normalized * speed;
            s.Size = size;
            s.Clear = from + s.Vel.normalized * Muzzle;
            s.Since = 0f;
            s.Frames = 0;
            s.T.position = from;
            if (s.Vel != Vector3.zero) s.T.rotation = Quaternion.LookRotation(s.Vel);     // its tail streams out behind it
            s.T.localScale = Vector3.one * size;
            enemy.Add(s);
        }

        public void ClearEnemyShots()
        {
            foreach (EShot s in enemy) { s.T.gameObject.SetActive(false); ePool.Push(s); }
            enemy.Clear();
        }

        public void ClearAll()
        {
            ClearEnemyShots();
            foreach (PShot s in player) { s.T.gameObject.SetActive(false); (s.Plasma ? plasmaPool : pPool).Push(s); }
            player.Clear();
        }

        /// <summary>Down the cone of fire, and at the end of it into the boss's lit spot (RSG-T338).</summary>
        static Vector3 Where(PShot s, float z, out bool drawn)
        {
            Boss boss = Game.I.Boss;
            Vector3 at = default;
            drawn = boss != null && boss.Draws(s.Angle, z, out at);
            return drawn ? at : Tunnel.Point(s.Angle, z);
        }

        static void Orient(PShot s)
        {
            Vector3 p = Where(s, s.Z, out bool drawn), ahead = Where(s, s.Z + 1f, out _);
            if (drawn && (ahead - p).sqrMagnitude < 0.01f) ahead = p + Vector3.forward;
            s.T.position = p;
            s.T.rotation = Quaternion.LookRotation(ahead - p, Vector3.up);
        }

        /// <summary>Where this shot will meet the scenery, looked for a frame ahead so that nothing behind it is hit first.</summary>
        static void Sight(PShot s, float step)
        {
            float to = Mathf.Min(s.Z + step + 1f, Tunnel.FarZ);
            if (Solid.Hit(Tunnel.Point(s.Angle, s.Clear), Tunnel.Point(s.Angle, to), out Vector3 at, out _, out Transform on))
            {
                s.Stop = at.z + (on.GetComponentInParent<Hazard>() != null ? Into : 0f);
                s.Clear = Mathf.Max(0.6f, Mathf.Min(s.Z, at.z - Into));     // the scenery comes on: keep it in the next look
            }
            else
            {
                s.Stop = float.MaxValue;
                s.Clear = s.Z;
            }
        }

        public void Tick(float dt, Game game)
        {
            float speed = Tuning.D.shotSpeed;
            for (int i = player.Count - 1; i >= 0; i--)
            {
                PShot s = player[i];
                float prevZ = s.Z;
                s.Z += speed * dt;
                // Rock, columns, hulls: a shot ends where the scenery begins (RSG-T185). Each looks every other frame,
                // over all it has covered since and a frame on, and reaches nothing past what it found.
                if (s.Turn = !s.Turn) Sight(s, speed * dt);
                float reach = Mathf.Max(prevZ, Mathf.Min(s.Z, s.Stop));
                Vector3 a = Where(s, prevZ, out _), b = Where(s, reach, out bool drawn);
                bool spent = s.Z > Tunnel.FarZ - 4f || game.ResolvePlayerShot(s.Angle, prevZ, reach, a, b, s.Damage);
                if (!spent && s.Plasma)
                {
                    // The ball's width: try just either side of its line too.
                    float l = s.Angle - PlasmaSpread, r = s.Angle + PlasmaSpread;
                    spent = game.ResolvePlayerShot(l, prevZ, reach, Tunnel.Point(l, prevZ), Tunnel.Point(l, reach), s.Damage)
                         || game.ResolvePlayerShot(r, prevZ, reach, Tunnel.Point(r, prevZ), Tunnel.Point(r, reach), s.Damage);
                }
                if (!spent && s.Z >= s.Stop)
                {
                    Vector3 from = Tunnel.Point(s.Angle, s.Clear), to = Tunnel.Point(s.Angle, Mathf.Min(s.Z + 1f, Tunnel.FarZ));
                    s.Stop = float.MaxValue;
                    if (Solid.Hit(from, to, out Vector3 at, out Vector3 face, out Transform on))
                    {
                        Vfx.I.Impact(at, s.Plasma);
                        Effects.I.Sparks(at + face * 0.2f, SolidSpark, s.Plasma ? 6 : 3);
                        Solid.Scorch(at, face, on, s.Plasma ? 2.3f : 1.1f);
                        s.Z = Tunnel.FarZ;      // spent, and its own hit already shown
                        spent = true;
                    }
                }
                if (spent)
                {
                    // Hit sparks at the impact in the shot's colour (RSG-T78): the middle of this frame's sweep is
                    // closer to the target than its far end. A shot that just ran out of tunnel makes none.
                    if (s.Z <= Tunnel.FarZ - 4f) 
                    {
                        Vector3 at = drawn ? b : (a + b) * 0.5f;
                        Vfx.I.Impact(at, s.Plasma);
                    }
                    s.T.gameObject.SetActive(false);
                    (s.Plasma ? plasmaPool : pPool).Push(s);
                    player[i] = player[player.Count - 1];
                    player.RemoveAt(player.Count - 1);
                    continue;
                }
                Orient(s);
                if (s.Plasma)
                {
                    Vfx.I.PlasmaWake(a, b);
                    s.MoteIn -= dt;
                    if (s.MoteIn <= 0f) { s.MoteIn = 0.03f; Vfx.I.PlasmaMote(s.T.position); }
                }
            }

            PlayerShip ship = game.Player;
            for (int i = enemy.Count - 1; i >= 0; i--)
            {
                EShot s = enemy[i];
                s.Pos += s.Vel * dt;
                s.T.position = s.Pos;
                bool gone = s.Pos.z < -4f || s.Pos.magnitude > 60f;
                bool near = !gone && ship.Alive && Mathf.Abs(s.Pos.z - ship.Position.z) < 1.4f
                    && Vector3.Distance(s.Pos, ship.Position) < 0.55f + 0.25f * s.Size;
                // Every third frame, and before it may hit the ship: has it run into the scenery (RSG-T185)?
                s.Since += dt;
                if ((++s.Frames % 3 == 0 || near) && Vector3.Dot(s.Pos - s.Clear, s.Vel) > 0f)
                {
                    // What it has covered since the last look, as the scenery that came on meanwhile met it.
                    Vector3 from = s.Clear + Vector3.back * (Fixture.WorldPace * s.Since);
                    s.Clear = s.Pos;
                    s.Since = 0f;
                    if (Solid.Stops(from, s.Pos, null, out Vector3 at, out Vector3 face, out Transform on))
                    {
                        Solid.Struck(at, face, on, Look.Danger, 0.9f * s.Size);
                        gone = true;
                        near = false;
                    }
                }
                if (near)
                {
                    // A hit that kills clears every enemy shot, this list included, so stop walking it then.
                    if (!ship.Invulnerable) { game.PlayerHit(); if (!ship.Alive) return; }
                }
                if (gone)
                {
                    s.T.gameObject.SetActive(false);
                    ePool.Push(s);
                    enemy[i] = enemy[enemy.Count - 1];
                    enemy.RemoveAt(enemy.Count - 1);
                }
            }
        }
    }
}
