using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A lightning strike (RSG-T91): a slice of the ring crackles faintly, brighter and faster, and then the bolt
    /// comes down it out of the storm. It is light, not metal, so a roll carries you through; sitting still doesn't.
    /// </summary>
    public sealed class Bolt : Hazard
    {
        const float Half = 0.2f, FlashTime = 0.28f;
        const int Joints = 9, Forks = 5, Crawl = 6, All = Joints + Forks + Crawl;
        float angle, warn, t;
        bool struck;
        Color color;
        MeshRenderer mark;
        readonly Transform[] links = new Transform[All];
        readonly Vector3[] at = new Vector3[Joints + 1];
        static Mesh markMesh;
        float reroll;

        public static Bolt Create(Transform parent, float angle, float warn, Color color)
        {
            var go = new GameObject("Bolt");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<Bolt>();
            b.angle = Tunnel.Wrap(angle);
            b.warn = warn;
            b.color = color;
            if (markMesh == null) markMesh = MeshKit.Arc(0.86f, 1.14f, -Half, Half * 2f, 10, 0.02f);
            b.mark = MeshKit.Child(go.transform, "Mark", markMesh, Look.Glow(Look.Danger, 1.6f), new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, b.angle * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>();
            for (int i = 0; i < All; i++)
            {
                b.links[i] = Blaze.Beam(go.transform, "Link", color);
                b.links[i].gameObject.SetActive(false);
            }
            return b;
        }

        /// <summary>A jagged line from deep in the storm to the marked slice, thin as a warning, thick as the strike.</summary>
        void Draw(float width, bool on)
        {
            for (int i = 0; i <= Joints; i++)
            {
                float k = i / (float)Joints;
                Vector3 p = Tunnel.Point(angle, Mathf.Lerp(90f, 0f, k), Mathf.Lerp(2.2f, 1f, k));
                at[i] = p + (Vector3)(Random.insideUnitCircle * (i == Joints ? 0f : 1.1f));
            }
            for (int i = 0; i < Joints; i++)
            {
                Link(i, at[i], at[i + 1], width, on);
            }
            // Forks leave the bolt on its way down, and thin arcs crawl along the slice it strikes, from edge to edge (RSG-T263).
            for (int i = 0; i < Forks; i++)
            {
                Vector3 from = at[3 + i], along = at[4 + i] - from;
                Link(Joints + i, from, from + along * Random.Range(0.4f, 0.8f) + (Vector3)(Random.insideUnitCircle.normalized * Random.Range(1.2f, 2.6f)), width * 0.35f, on && struck);
            }
            Vector3 last = Tunnel.Point(angle - Half, 0f, 1f);
            for (int i = 0; i < Crawl; i++)
            {
                Vector3 to = Tunnel.Point(angle - Half + Half * 2f * (i + 1f) / Crawl, 0f, i == Crawl - 1 ? 1f : Random.Range(0.93f, 1.07f));
                Link(Joints + Forks + i, last, to, width * 0.45f, on && struck);
                last = to;
            }
        }

        void Link(int i, Vector3 from, Vector3 to, float width, bool on)
        {
            links[i].gameObject.SetActive(on);
            Vector3 d = to - from;
            links[i].position = from;
            if (d.sqrMagnitude > 1e-6f) links[i].rotation = Quaternion.LookRotation(d);
            links[i].localScale = new Vector3(width * 0.5f, width * 0.5f, d.magnitude * 1.2f);
        }

        public override void Tick(float dt, Game game)
        {
            t += dt;
            reroll -= dt;
            if (t < warn)
            {
                float k = t / warn;
                bool lit = Mathf.Repeat(t * Mathf.Lerp(5f, 16f, k), 1f) < 0.55f;
                Look.Fade(mark, Look.Danger * (1f + k * 2f), Color.black, lit ? 0.95f : 0.25f);
                if (reroll <= 0f) { reroll = 0.09f; Draw(0.05f, Random.value < k * 0.8f); }
                return;
            }
            if (!struck)
            {
                struck = true;
                AudioHub.I.Play(Sfx.BigBoom, 0.55f, 1.7f);
                Juice.I.Shake(0.35f);
                Juice.I.Flash(color, 0.22f);
                Effects.I.Burst(Tunnel.Ring(angle), color, 1.6f, 16, false);
            }
            // The slice only glows, and cools as the bolt goes out: the arcs show where it kills.
            Look.Fade(mark, color * Mathf.Lerp(0.7f, 0.1f, (t - warn) / FlashTime), Color.black, Mathf.Lerp(0.45f, 0f, (t - warn) / FlashTime));
            if (reroll <= 0f) { reroll = 0.04f; Draw(0.5f * (1f - (t - warn) / FlashTime) + 0.12f, true); }
            PlayerShip ship = game.Player;
            if (!ship.Rolling && Mathf.Abs(Tunnel.Delta(angle, ship.Angle)) < Half) game.PlayerHit();
            if (t > warn + FlashTime) Remove();
        }

        public override bool Threatens(float a, float within) => warn - t < within && Mathf.Abs(Tunnel.Delta(angle, a)) < Half + 0.06f;
        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p0, Vector3 p1, int damage, Game game) => false;
    }
}
