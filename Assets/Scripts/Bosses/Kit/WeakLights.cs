using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Where a boss can be hurt, for as long as it can (RSG-T333): bright boxes of light, in rows on a weak point and in a ring about a core,
    /// lying on the very surface the pilot sees there and moving with it. They are dark, and gone, the moment it is covered. Every boss has
    /// them, whatever lamps of its own it wears besides, and all in one colour that nothing else has: lime means shoot here.
    /// They are shot off it one by one as its health goes, so what is left of them is what is left to do (RSG-T338).
    /// </summary>
    sealed class WeakLights
    {
        const int Cells = 8;
        internal static readonly Color Hue = new Color(0.62f, 1f, 0.1f);
        sealed class Set
        {
            public readonly Transform[] T = new Transform[Cells];
            public readonly MeshRenderer[] R = new MeshRenderer[Cells];
            public MeshRenderer Halo;
            public bool On;
            public int Left = Cells;
            public float Since, Again, Size;
        }

        readonly Dictionary<Boss.Part, Set> sets = new Dictionary<Boss.Part, Set>();
        readonly Boss boss;

        public WeakLights(Boss of) => boss = of;

        static Mesh Box => MeshKit.Keep("weak light", () => MeshKit.Box(Vector3.one));

        public void Tick(Boss.Part p, bool open, Vector3 at, bool core, float dt)
        {
            if (!sets.TryGetValue(p, out Set s)) { if (!open) return; sets[p] = s = new Set(); }
            if (!open)
            {
                if (s.Halo != null) s.Halo.enabled = false;
                if (s.On) foreach (Transform t in s.T) if (t != null) t.gameObject.SetActive(false);
                s.On = false;
                return;
            }
            int left = Mathf.Clamp(Mathf.CeilToInt(Cells * (float)p.Hp / Mathf.Max(1, p.Max)), 1, Cells);
            if (left > s.Left) s.Again = 0f;        // it is whole again
            for (int i = 0; i < Cells; i++) if (Rank[i] < s.Left && Rank[i] >= left && s.T[i] != null && s.T[i].gameObject.activeInHierarchy) Knock(s.T[i]);
            s.Left = left;
            s.Since = s.On ? s.Since + dt : 0f;
            s.Again -= dt;
            // Laid as it opens, and laid afresh if what they lay on has moved out from under them or gone.
            if (!s.On || s.Again <= 0f) { s.Again = 0.6f; Lay(p, s, at, core, !s.On); }
            s.On = true;
            float beat = 0.5f + 0.5f * Mathf.Sin(s.Since * 9f), glow = (3.6f + 1.8f * beat) * (s.Since < 0.25f ? 1.8f : 1f) + (p.Flash > 0f ? 3f : 0f);
            Color c = Color.Lerp(Hue, Color.white, p.Flash > 0f ? 0.7f : 0.12f) * glow;
            Vector3 mid = Vector3.zero;
            int lit = 0;
            for (int i = 0; i < Cells; i++) if (s.R[i] != null && Rank[i] < left) { Signals.Tint(s.R[i], c); mid += s.T[i].position; lit++; }
            if (lit == 0) return;
            if (s.Halo == null) s.Halo = Signals.Light(boss.transform, "Weak halo", Look.HaloCard);
            s.Halo.enabled = true;
            mid /= lit;
            Vector3 look = (mid - Signals.Eye).normalized;
            s.Halo.transform.SetPositionAndRotation(mid - look * 0.9f, Quaternion.LookRotation(look));
            float wide = s.Size * (4.2f + 0.7f * beat), scale = Mathf.Max(0.01f, boss.transform.lossyScale.x);
            s.Halo.transform.localScale = Vector3.one * (wide / scale);
            // Shared out among all that are lit at once, so that together they never drown the boss they are on.
            int alight = 0;
            foreach (Set o in sets.Values) if (o.On) alight++;
            Signals.Tint(s.Halo, Hue * ((0.34f + 0.2f * beat) / Mathf.Sqrt(Mathf.Max(1, alight))));
        }

        // The order they go in, last first, so that they go here and there and not along the row.
        static readonly int[] Rank = { 3, 6, 1, 4, 7, 0, 5, 2 };

        static void Knock(Transform t)
        {
            Vector3 at = t.position;
            Effects.I.Burst(at, Hue, 0.8f, 7, false);
            Effects.I.Debris(at, new Color(0.12f, 0.14f, 0.12f), 4, 0.6f);
            AudioHub.I.Play(Sfx.Ping, 0.5f, 0.7f);
            t.gameObject.SetActive(false);
        }

        void Lay(Boss.Part p, Set s, Vector3 at, bool core, bool fresh)
        {
            Vector3 eye = Signals.Eye;
            Vector2 mid = at;
            Vector3 up = mid.magnitude > 0.5f ? (Vector3)(mid / mid.magnitude) : Vector3.up, side = new Vector3(-up.y, up.x, 0f);
            float size = s.Size = core ? 1.5f : Mathf.Clamp(p.Half * Tunnel.ConeRadius(at.z), 0.95f, 1.6f);
            for (int i = 0; i < Cells; i++)
            {
                if (Rank[i] >= s.Left) continue;
                if (!fresh && s.T[i] != null && s.T[i].gameObject.activeInHierarchy && Vector3.Distance(s.T[i].position, at) < size * 2.6f + 0.8f) continue;
                if (s.T[i] == null)
                {
                    GameObject g = MeshKit.Child(boss.transform, "Weak light", Box, Look.Glow(Color.white, 1f), Vector3.zero, Vector3.zero);
                    s.T[i] = g.transform;
                    s.R[i] = g.GetComponent<MeshRenderer>();
                    // Set in a black frame, so that it stands out on a bright hull too.
                    MeshKit.Child(g.transform, "Weak frame", Box, Look.Glow(new Color(0.01f, 0.012f, 0.01f), 1f), new Vector3(0f, 0f, 0.35f), Vector3.zero).transform.localScale = new Vector3(1.22f, 1.6f, 0.8f);
                }
                Vector3 off, along;
                if (core)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / Cells;
                    off = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * size;
                    along = new Vector3(-off.y, off.x, 0f).normalized;
                }
                else
                {
                    // Two strips of four, across the way to the middle.
                    off = side * ((i % 4 - 1.5f) * 0.52f * size) + up * ((i < 4 ? 0.36f : -0.36f) * size);
                    along = side;
                }
                Vector3 face = Vector3.back, spot = at;
                Transform on = p.T != null ? p.T : boss.transform;
                bool lies = false;
                // Drawn in toward the middle until there is something there for it to lie on: none hangs in the air beside a small part.
                for (float k = 1f; k > 0.2f && !lies; k -= 0.25f)
                {
                    Vector3 want = at + off * k, ray = (want - eye).normalized;
                    lies = Solid.Skin(boss, want - ray * (2.2f + size), want + ray * (1.8f + size), out Vector3 hit, out Vector3 normal, out Transform skin);
                    if (lies) { spot = hit + normal * 0.03f; face = normal; on = skin; }
                    else { spot = want - ray * (0.5f * size); face = -ray; }
                }
                Transform t = s.T[i];
                t.gameObject.SetActive(true);
                t.SetParent(boss.transform, false);
                Vector3 flat = Vector3.ProjectOnPlane(along, face);
                t.SetPositionAndRotation(spot, Quaternion.LookRotation(-face, flat.sqrMagnitude > 0.01f ? Vector3.Cross(face, flat) : up));
                t.localScale = new Vector3(0.44f * size, 0.21f * size, 0.12f);
                t.SetParent(on, true);
            }
        }
    }
}
