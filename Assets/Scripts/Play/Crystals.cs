using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A crystalline asteroid (RSG-T56): a cluster of glowing spikes riding out along its angle, like a rock. It
    /// breaks apart - when shot to pieces, and the big ones on their own partway in - into smaller crystals that
    /// spread across the ring, so a run of them is something to steer through rather than just shoot. Big
    /// (tier 2) breaks into three, medium (tier 1) into two, small (tier 0) just shatters.
    /// </summary>
    public sealed class Crystal : Hazard
    {
        static readonly float[] Radius = { 0.45f, 0.8f, 1.3f };
        static readonly int[] Hp = { 1, 2, 6 };
        static readonly int[] Points = { 100, 150, 300 };

        float angle, z, speed, spread, selfBreakZ;
        int tier, hp;
        bool broken, wide;     // wide: it came from far off, so it curves in, and so do its pieces (RSG-T179)
        Vector3 spin;
        Transform model;
        Color color;
        readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        readonly List<Color> baseColors = new List<Color>();
        readonly List<Color> emissions = new List<Color>();
        float shownFade = -1f;

        public float R => Radius[tier];

        /// <summary>spreadVel: angular speed it flies apart with (radians/s), easing off as it travels.</summary>
        public static Crystal Create(Transform parent, float angle, float z, int tier, float speed, float spreadVel, Color color, bool wide = false)
        {
            var go = new GameObject(tier == 2 ? "Big Crystal" : tier == 1 ? "Crystal" : "Crystal Shard");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Crystal>();
            c.angle = angle;
            c.wide = wide || z > 90f;
            c.z = z;
            c.tier = Mathf.Clamp(tier, 0, 2);
            c.speed = speed;
            c.spread = spreadVel;
            c.hp = Hp[c.tier];
            c.color = color;
            // Big ones break up on their own somewhere in the middle distance.
            c.selfBreakZ = c.tier == 2 ? Random.Range(32f, 55f) : c.tier == 1 && Random.value < 0.4f ? Random.Range(14f, 24f) : -999f;
            c.spin = Random.insideUnitSphere * (c.tier == 2 ? 60f : 160f);
            c.Build();
            go.transform.position = c.Place();
            c.ShowFade();
            return c;
        }

        void Build()
        {
            float r = R;
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            model.localRotation = Random.rotation;
            // A glowing core and a burst of spikes around it.
            Add(MeshKit.Child(model, "Core", MeshKit.Octa(r * 0.55f, r * 0.55f, r * 0.9f), Look.Glow(color, 2.2f), Vector3.zero, Vector3.zero), color * 2.2f, Color.black);
            int spikes = tier == 0 ? 3 : tier == 1 ? 5 : 7;
            Color hull = Color.Lerp(color, Color.white, 0.25f);
            Material lit = Look.Lit(hull, 0.8f);
            for (int i = 0; i < spikes; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                float len = r * Random.Range(0.9f, 1.5f);
                GameObject s = MeshKit.Child(model, "Spike", MeshKit.Pyramid(4, 1f, 1f), lit, dir * r * 0.15f, Vector3.zero);
                s.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                s.transform.localScale = new Vector3(r * 0.38f, len, r * 0.38f);
                Add(s, hull, hull * 0.8f);
            }
        }

        void Add(GameObject go, Color baseColor, Color emission)
        {
            renderers.Add(go.GetComponent<MeshRenderer>());
            baseColors.Add(baseColor);
            emissions.Add(emission);
        }

        Vector3 Place() => wide ? Entries.Drift(angle, Mathf.Max(0f, z)) : Tunnel.Point(angle, Mathf.Max(0f, z));

        void ShowFade()
        {
            float f = FadeAt(z);
            if (f >= 1f && shownFade >= 1f) return;
            if (Mathf.Abs(f - shownFade) < 0.01f && f < 1f) return;
            shownFade = f;
            for (int i = 0; i < renderers.Count; i++) Look.Fade(renderers[i], baseColors[i], emissions[i], f);
        }

        public override void Tick(float dt, Game game)
        {
            if (broken) { Shatter(game); return; }
            float prevZ = z;
            z -= speed * dt;
            angle = Tunnel.Wrap(angle + spread * dt);
            spread = Mathf.MoveTowards(spread, 0f, Mathf.Abs(spread) * 0.9f * dt);
            transform.position = Place();
            if (z < 0f) transform.position = Tunnel.Point(angle, 0f) + new Vector3(0f, 0f, z);
            model.Rotate(spin * dt, Space.Self);
            ShowFade();

            if (prevZ > selfBreakZ && z <= selfBreakZ) { Shatter(game); return; }

            PlayerShip ship = game.Player;
            float r = R;
            if (ship.Alive && !ship.Shielded && Vector3.Distance(transform.position, ship.Position) < r + 0.45f)
            {
                game.PlayerCrash();
                Effects.I.Burst(transform.position, color, 1.5f);
                Remove();
                return;
            }
            if (z < -6f) Remove();
        }

        /// <summary>Break into the next tier down, spreading out across the ring (children are spawned from Tick,
        /// never from a shot check, which walks the hazard list).</summary>
        void Shatter(Game game)
        {
            Effects.I.Burst(transform.position, color, R * 1.4f, 10 + tier * 4);
            AudioHub.I.Play(Sfx.Glass, 0.5f, 1f + (2 - tier) * 0.15f);
            if (tier > 0)
            {
                int n = tier == 2 ? 3 : 2;
                float fan = tier == 2 ? 0.55f : 0.45f;    // how hard the pieces fly apart (radians/s)
                for (int i = 0; i < n; i++)
                {
                    float t = n == 1 ? 0f : i / (n - 1f) * 2f - 1f;
                    game.SpawnCrystal(angle + t * 0.12f, z, tier - 1, speed * Random.Range(1.0f, 1.12f), t * fan + Random.Range(-0.08f, 0.08f), color, wide);
                }
            }
            Remove();
        }

        public override bool Threatens(float a, float within)
            => z > -1f && z < speed * within && Mathf.Abs(Tunnel.Delta(angle, a)) < (R + 0.6f) / Tunnel.RingRadius;

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p0, Vector3 p1, int damage, Game game)
        {
            if (broken || z > Tunnel.FarZ) return false;
            if (Tunnel.SegmentDistance(p0, p1, transform.position) > R + 0.15f) return false;
            hp -= damage;
            if (hp <= 0)
            {
                game.AddScore(Points[tier], transform.position);
                broken = true;   // shatters on its next tick
            }
            else
            {
                Effects.I.Sparks(Vector3.Lerp(p0, p1, 0.5f), Color.Lerp(color, Color.white, 0.5f), 3);
                AudioHub.I.Play(Sfx.Ping, 0.35f, 1.5f);
            }
            return true;
        }
    }
}
