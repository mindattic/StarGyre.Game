using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A line of light an enemy draws (RSG-T249): a beam, a cable, or a mark on the ring where something is about to pass. As a warning it
    /// is a hair's breadth and harmless; live it is thick and kills whatever it reaches, though a roll dodges it like a shot. It goes when
    /// its owner does. Set At each frame it moves.
    /// </summary>
    public sealed class LiveLine : Hazard
    {
        const float Hull = 0.35f;
        static readonly Dictionary<Color, Material> glows = new Dictionary<Color, Material>();

        /// <summary>Its points, in the world.</summary>
        public Vector3[] At;
        /// <summary>Half as thick as it kills.</summary>
        public float Width = 0.3f;
        /// <summary>How far its points shake while it is live: 0 a beam, 0.3 a live cable.</summary>
        public float Crackle;
        public bool Live { get; private set; }

        Enemy owner;
        LineRenderer glow;
        Transform[] fire;
        Vector3[] shown;
        float warn;

        internal static LiveLine Create(Game g, Enemy owner, Color color, int points)
        {
            var l = new GameObject("Line").AddComponent<LiveLine>();
            l.transform.SetParent(g.HazardRoot, false);
            l.owner = owner;
            l.At = new Vector3[Mathf.Max(2, points)];
            l.shown = new Vector3[l.At.Length];
            l.glow = l.Strand("Glow", GlowOf(color));
            l.fire = new Transform[l.At.Length - 1];
            for (int i = 0; i < l.fire.Length; i++) l.fire[i] = Blaze.Beam(l.transform, "Fire", color);
            l.Off();
            g.AddHazard(l);
            return l;
        }

        static Material GlowOf(Color c)
        {
            if (!glows.TryGetValue(c, out Material m) || m == null) glows[c] = m = Look.Glow(c, 1.5f);
            return m;
        }

        LineRenderer Strand(string name, Material mat)
        {
            var r = new GameObject(name).AddComponent<LineRenderer>();
            r.transform.SetParent(transform, false);
            r.sharedMaterial = mat;
            r.useWorldSpace = true;
            r.positionCount = At.Length;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.numCapVertices = 3;
            r.numCornerVertices = 2;
            return r;
        }

        public void Off() { Live = false; warn = 0f; glow.enabled = false; Burn(false); }

        void Burn(bool on) { foreach (Transform t in fire) if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }

        /// <summary>Show where it will be: k 0 to 1, how soon. It blinks near the end.</summary>
        public void Warn(float k) { Live = false; warn = Mathf.Max(0.05f, k); }

        public void Fire() { Live = true; warn = 0f; }

        /// <summary>Lay it from one place to another.</summary>
        public void Lay(Vector3 from, Vector3 to) { for (int i = 0; i < At.Length; i++) At[i] = Vector3.Lerp(from, to, i / (At.Length - 1f)); }

        /// <summary>Lay it round the cone of fire at a depth, 0 the ring.</summary>
        public void Lay(float from, float to, float z) { for (int i = 0; i < At.Length; i++) At[i] = Tunnel.Point(Mathf.Lerp(from, to, i / (At.Length - 1f)), z); }

        public override void Tick(float dt, Game game)
        {
            if (owner == null || owner.Dead) { Remove(); return; }
            bool on = Live || warn > 0f;
            if (on)
            {
                for (int i = 0; i < At.Length; i++)
                    shown[i] = Live && Crackle > 0f && i > 0 && i < At.Length - 1 ? At[i] + Random.insideUnitSphere * Crackle : At[i];
                glow.SetPositions(shown);
                float blink = warn > 0.65f && Mathf.Repeat(Time.time * 11f, 1f) < 0.45f ? 0.35f : 1f;
                float w = Live ? Width * Random.Range(0.85f, 1.1f) : Mathf.Lerp(0.03f, 0.075f, warn) * blink;
                glow.widthMultiplier = w;
                if (Live)
                    for (int i = 0; i < fire.Length; i++)
                    {
                        Vector3 d = shown[i + 1] - shown[i];
                        if (d.sqrMagnitude > 0.0001f) fire[i].SetPositionAndRotation(shown[i], Quaternion.LookRotation(d));
                        fire[i].localScale = new Vector3(w * 0.7f, w * 0.7f, d.magnitude);
                    }
            }
            Burn(Live);
            glow.enabled = on && !Live;
            PlayerShip ship = game.Player;
            if (Live && ship.Alive && Distance(ship.Position) < Width + Hull) game.PlayerHit();
        }

        float Distance(Vector3 p)
        {
            float d = float.MaxValue;
            for (int i = 0; i + 1 < At.Length; i++) d = Mathf.Min(d, Tunnel.SegmentDistance(At[i], At[i + 1], p));
            return d;
        }

        public override bool Thrown => true;
        public override bool Threatens(float angle, float within) => (Live || warn > 0f) && Distance(Tunnel.Ring(angle)) < Width + 0.9f;
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
