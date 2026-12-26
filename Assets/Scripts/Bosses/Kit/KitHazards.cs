using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>A kit boss's body on its way through the ring (RSG-T111): judged like everything else solid, against where the
    /// ship really is, mid-roll included. It has no shape of its own; it asks the boss.</summary>
    public sealed class BossRam : Hazard
    {
        KitBoss boss;

        public static BossRam Create(Transform parent, KitBoss boss)
        {
            var go = new GameObject("Boss Ram");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<BossRam>();
            r.boss = boss;
            return r;
        }

        public override void Tick(float dt, Game game)
        {
            if (boss == null || !boss.Ramming) { Remove(); return; }
            Cross(game, boss.CurrentZ, boss.RamDepth);
        }

        protected override bool Touches(Vector2 p, float hull)
        {
            float scale = Tunnel.ConeRadius(Mathf.Max(0f, boss.CurrentZ));
            return boss.Touches(p * scale, hull * scale);
        }

        public override bool Threatens(float angle, float within) => boss != null && boss.WillRam(angle, within);
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;    // the boss answers for its own armour
    }

    /// <summary>An orb a boss throws that your shots can turn round (RSG-T111). It swells and whitens as it takes them, then
    /// flies home; a miss runs on to the ring, where it is a shot like any other: a roll dodges it.</summary>
    public sealed class ReturnOrb : Hazard
    {
        const float Half = 0.24f;
        public float Angle { get; private set; }
        public bool Returning { get; private set; }

        float z, speed;
        int hits, need;
        Func<float> home;
        Action arrived;
        Color color;
        Transform orb;

        public static ReturnOrb Create(Transform parent, float angle, float z, float speed, int hits, Color color, Func<float> home, Action arrived)
        {
            var go = new GameObject("Return Orb");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<ReturnOrb>();
            o.Angle = Tunnel.Wrap(angle); o.z = z; o.speed = speed; o.need = Mathf.Max(1, hits); o.color = color; o.home = home; o.arrived = arrived;
            o.orb = Blaze.Shot(go.transform, "Orb", color, 0.62f, 4f, 1.6f);
            Signals.Tint(Signals.Light(go.transform, "Halo", Look.HaloCard, new Vector3(0f, 0f, 0.4f), 4f), color * 1.2f);
            o.transform.position = Tunnel.Point(o.Angle, z);
            return o;
        }

        public override void Tick(float dt, Game game)
        {
            z += (Returning ? speed * 5f : -speed) * dt;
            transform.position = Tunnel.Point(Angle, z);
            transform.localScale = Vector3.one * (1f + 0.5f * hits / need);
            if (Returning)
            {
                if (UnityEngine.Random.value < 0.6f) Effects.I.Sparks(transform.position, Color.white, 1);
                if (z >= home()) { Remove(); arrived(); }
                return;
            }
            PlayerShip ship = game.Player;
            if (ship.Alive && Mathf.Abs(z - ship.Position.z) < 0.9f && Vector3.Distance(transform.position, ship.Position) < 1.3f) game.PlayerHit();
            if (z < -6f) Remove();
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (Returning || z < 1f || prevZ > z || zz < z - 0.8f || Mathf.Abs(Tunnel.Delta(Angle, angle)) > Half) return false;
            hits += damage;
            Effects.I.Sparks(transform.position, color, 2);
            AudioHub.I.Play(Sfx.Hit, 0.4f, 1f + 0.8f * hits / need);
            if (hits < need) return true;
            Returning = true;
            Blaze.Recolour(orb, Color.white);
            AudioHub.I.Play(Sfx.PowerUp, 0.6f, 1.4f);
            return true;
        }

        public override bool Threatens(float angle, float within) => !Returning && z > -1f && z < Mathf.Min(6f, speed * within) && Mathf.Abs(Tunnel.Delta(Angle, angle)) < 0.22f;
    }
}
