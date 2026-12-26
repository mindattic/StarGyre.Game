using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>Slices of light on the ring (RSG-T113): one swept round it from the boss as a cone, or several that strike flat
    /// where they stand. Drawn soft, with a hot line of light where the danger ends.</summary>
    public sealed class LightFan : Standing
    {
        float[] angles;
        float half, rate;
        Color color;
        Material soft;
        Transform fan;
        readonly List<MeshRenderer> panes = new List<MeshRenderer>(), edges = new List<MeshRenderer>();
        readonly List<Transform> fires = new List<Transform>();

        /// <summary>apexZ: the depth the light comes from; at 0 it lies flat on the ring's plane.</summary>
        public static LightFan Create(Transform parent, float apexZ, float[] angles, float half, float rate, float warn, float hold, Color color)
        {
            LightFan f = New<LightFan>(parent, apexZ > 1f ? "Cone" : "Slices", warn, hold, false);
            f.angles = (float[])angles.Clone(); f.half = half; f.rate = rate; f.color = color;
            f.soft = Look.Halo(color, 1f);
            f.fan = new GameObject("Fan").transform;
            f.fan.SetParent(f.transform, false);
            Mesh pane = Pane(half, apexZ);
            foreach (float a in angles)
            {
                // Fire rushing down it, or, where it lies flat, up through it.
                int tongues = Mathf.Clamp(Mathf.RoundToInt(half * 10f), 1, 5);
                for (int i = 0; i < tongues; i++)
                {
                    float at = a + half * ((i + 0.5f) / tongues * 2f - 1f), wide = half / tongues * Tunnel.RingRadius * 0.75f;
                    Transform t = Blaze.Rush(f.fan, color, false);
                    Vector3 to = Tunnel.Ring(at) * 1.3f, from = apexZ > 1f ? new Vector3(0f, 0f, apexZ) : Tunnel.Ring(at) + Vector3.forward * 7f;
                    if (apexZ <= 1f) to = Tunnel.Ring(at) + Vector3.back * 3f;
                    t.localPosition = from;
                    t.localRotation = Quaternion.LookRotation(to - from);
                    t.localScale = new Vector3(wide, wide, (to - from).magnitude);
                    t.gameObject.SetActive(false);
                    f.fires.Add(t);
                }
                f.panes.Add(MeshKit.Child(f.fan, "Light", pane, f.soft, Vector3.zero, new Vector3(0f, 0f, a * Mathf.Rad2Deg)).GetComponent<MeshRenderer>());
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 from = new Vector3(0f, 0f, apexZ), to = Tunnel.Ring(a + half * s) * 1.3f, d = to - from;
                    for (int k = 0; k < 2; k++)         // a glow, and its core over it
                    {
                        MeshRenderer e = Signals.Light(f.fan, "Edge", Signals.Ribbon, from);
                        e.transform.localRotation = Quaternion.LookRotation(d, Vector3.back);
                        e.transform.localScale = new Vector3(k == 0 ? 0.75f : 0.2f, 1f, d.magnitude * 1.1f);
                        f.edges.Add(e);
                    }
                }
            }
            f.Draw(0f);
            return f;
        }

        static Mesh Pane(float half, float apexZ)
        {
            const int Segs = 10;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            for (int i = 0; i <= Segs; i++)
            {
                float k = i / (float)Segs * 2f - 1f;
                v.Add(new Vector3(0f, 0f, apexZ)); v.Add(Tunnel.Ring(k * half) * 1.3f);
                var u = new Vector2(0.5f + k * 0.3f, 0.5f);     // the soft dot's middle: bright at the centre, fainter at the sides
                uv.Add(u); uv.Add(u); c.Add(Color.white); c.Add(Color.white);
                if (i < Segs) { int n = i * 2; t.AddRange(new[] { n, n + 1, n + 3, n, n + 3, n + 1 }); }
            }
            var m = new Mesh { name = "light" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        protected override void OnDestroy() { base.OnDestroy(); Destroy(soft); }

        float TurnAt(float at) => rate * Mathf.Clamp(at - WarnTime, 0f, Hold);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x) - TurnAt(at), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (r > 1.3f) return false;
            foreach (float x in angles) if (Mathf.Abs(Tunnel.Delta(x, a)) < half + wide) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            fan.localRotation = Quaternion.Euler(0f, 0f, TurnAt(Age) * Mathf.Rad2Deg);
            float b = Age < WarnTime ? (Blink ? 0.16f : 0.05f) : Live ? 0.3f + 0.06f * Mathf.Sin(Age * 30f) : 0.3f * (1f - Left01);
            foreach (Transform t in fires) if (t.gameObject.activeSelf != Live) t.gameObject.SetActive(Live);
            foreach (MeshRenderer r in panes) Look.Fade(r, color, Color.black, b);
            float e = Age < WarnTime ? (Blink ? 0.6f : 0.25f) : Live ? 0.99f : 1f - Left01;
            for (int i = 0; i < edges.Count; i++) { edges[i].enabled = e > 0.02f; Signals.Tint(edges[i], (i % 2 == 0 ? color * 0.8f : Color.Lerp(color, Color.white, 0.6f) * 2.4f) * e); }
            if (!Live) return;
            foreach (float x in angles) if (Random.value < 0.3f) Effects.I.Sparks(Tunnel.Ring(x + TurnAt(Age) + Random.Range(-half, half)), color, 1);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.4f, 1.8f); Juice.I.Shake(0.15f); Juice.I.Flash(color, 0.1f); }
    }

    /// <summary>A round column down one slice of the ring from the boss (RSG-T113): water, air, fire. A thin thread first, then the whole
    /// width at once, with surges running down it.</summary>
    public sealed class Downpour : Standing
    {
        const int Surges = 4;
        float angle, half, wide;
        Transform line, fire;
        MeshRenderer mark;

        public static Downpour Create(Transform parent, Vector3 from, float angle, float half, float warn, float hold, bool solid, Color color)
        {
            Downpour d = New<Downpour>(parent, "Column", warn, hold, solid);
            d.angle = Tunnel.Wrap(angle); d.half = half; d.wide = Mathf.Sin(half) * Tunnel.RingRadius;
            Vector3 to = Tunnel.Ring(angle) + new Vector3(0f, 0f, -1f), way = to - from;
            Transform line = d.line = new GameObject("Line").transform;
            line.SetParent(d.transform, false);
            line.localPosition = from;
            line.localRotation = Quaternion.LookRotation(way);
            line.localScale = new Vector3(1f, 1f, way.magnitude);
            d.fire = Blaze.Beam(line, "Column", color);
            d.mark = Mark(d.transform, angle, half);
            d.Draw(0f);
            return d;
        }

        // All else it is drawn with is shared, so only the mark is this one's own.
        protected override void OnDestroy() => MeshKit.ReleaseOwned(mark.gameObject);

        protected override bool Covers(Vector2 p, float hull, float at)
            => (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))).magnitude < Mathf.Sin(half) + hull;

        protected override void Draw(float dt)
        {
            float w = Age < WarnTime ? (Blink ? 0.06f : 0.02f) : Live ? Mathf.Lerp(0.5f, 1f, (Age - WarnTime) / 0.06f) * (1f + 0.03f * Mathf.Sin(Age * 40f)) : 1f - Mathf.Clamp01(Left01 * (IsSolid ? 2f : 1f));
            fire.gameObject.SetActive(w > 0.005f);
            fire.localScale = new Vector3(wide * w * 0.75f, wide * w * 0.75f, 1f);
            mark.enabled = Age < WarnTime && Blink;
            if (Live && Random.value < 0.5f) Effects.I.Sparks(Tunnel.Ring(angle + Random.Range(-half, half)), Color.white, 1);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.7f, 0.8f); Juice.I.Shake(0.2f); }
    }

    /// <summary>A live wire through a string of points (RSG-T113). Its emitters come in round the rim and light first, so you
    /// see what it will join; then it arcs between them, crackling.</summary>
    public sealed class LiveWire : Standing
    {
        const float Thick = 0.06f;
        readonly List<Vector2> path = new List<Vector2>();
        Vector3[] at, by;
        SoftLine arc, strand;
        Post[] posts;
        Color color;
        float reroll;

        /// <summary>An emitter: a coil in its housing, clear of the ring, its arc running to the place it holds.</summary>
        sealed class Post { public Transform Coil; public Vector3 At, From, Way; public MeshRenderer Glow, Core, Lead, Hot; }

        public static LiveWire Create(Transform parent, Vector2[] points, int posts, float warn, float hold, Color color)
        {
            LiveWire w = New<LiveWire>(parent, "Live Wire", warn, hold, false);
            w.color = color;
            w.path.Add(points[0]);
            for (int i = 1; i < points.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((points[i] - points[i - 1]).magnitude / 0.17f));
                for (int k = 1; k <= n; k++) w.path.Add(Vector2.Lerp(points[i - 1], points[i], k / (float)n));
            }
            w.at = new Vector3[w.path.Count];
            w.by = new Vector3[w.path.Count];
            w.arc = new SoftLine(w.transform, "Arc", color, w.at.Length, false);
            w.strand = new SoftLine(w.transform, "Strand", color, w.at.Length, false);
            w.posts = new Post[Mathf.Min(posts, points.Length)];
            for (int i = 0; i < w.posts.Length; i++)
            {
                Vector2 p = points[w.posts.Length == 1 ? 0 : i * (points.Length - 1) / (w.posts.Length - 1)];
                var o = new Post { At = p * Tunnel.RingRadius };
                // Out on the rim it points in from outside; anywhere else it stands behind the ring, facing it.
                bool rim = p.magnitude > 0.75f;
                o.Way = rim ? -(Vector3)p.normalized : Vector3.back;
                o.From = o.At - o.Way * (rim ? 1.6f : 2.2f);
                o.Coil = Munitions.Emitter(w.transform, color);
                o.Coil.localRotation = Quaternion.LookRotation(o.Way);
                o.Lead = Signals.Light(w.transform, "Lead", Signals.Ribbon); o.Hot = Signals.Light(w.transform, "Lead", Signals.Ribbon);
                o.Glow = Signals.Light(w.transform, "Glow", Look.HaloCard, o.At); o.Core = Signals.Light(w.transform, "Core", Look.HaloCard, o.At);
                w.posts[i] = o;
            }
            w.Draw(0f);
            return w;
        }

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            for (int i = 1; i < path.Count; i++) if (Tunnel.SegmentDistance(path[i - 1], path[i], p) < Thick + hull) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            float size = Age < WarnTime ? (Blink ? 1.3f : 0.6f) * Mathf.Lerp(0.6f, 1.2f, Warned01) : Live ? 1.4f : Mathf.Max(0.01f, 1f - Left01);
            float here = Tunnel.EaseOut(Mathf.Clamp01(Warned01 / 0.45f)) * (1f - Left01 * Left01), lit = Live ? Random.Range(0.75f, 1.2f) : Age < WarnTime ? 0.55f * here : 1f - Left01;
            Quaternion turn = Juice.I.Cam.transform.rotation;
            foreach (Post o in posts)
            {
                // In from outside, never out of nothing, and away again the same way.
                Vector3 stands = o.From - o.Way * ((1f - here) * (o.Way.z < -0.5f ? 45f : 9f)), tip = stands + o.Way * 0.62f, run = o.At - tip;
                o.Coil.localPosition = stands;
                o.Glow.transform.rotation = o.Core.transform.rotation = turn;
                o.Glow.transform.localScale = Vector3.one * (1.5f * size); o.Core.transform.localScale = Vector3.one * (0.55f * size);
                Signals.Tint(o.Glow, color * (1.3f * lit)); Signals.Tint(o.Core, Color.Lerp(color, Color.white, 0.8f) * (2.2f * lit));
                o.Lead.enabled = o.Hot.enabled = here > 0.95f && lit > 0.05f && (Live || Blink);
                if (!o.Lead.enabled) continue;
                o.Lead.transform.localPosition = o.Hot.transform.localPosition = tip;
                o.Lead.transform.localRotation = o.Hot.transform.localRotation = Quaternion.LookRotation(run, Signals.Eye - tip);
                float thick = Live ? 1f : 0.3f;
                o.Lead.transform.localScale = new Vector3(0.9f * thick * lit, 1f, run.magnitude * 1.2f); o.Hot.transform.localScale = new Vector3(0.24f * thick, 1f, run.magnitude * 1.2f);
                Signals.Tint(o.Lead, color * (0.9f * lit)); Signals.Tint(o.Hot, Color.Lerp(color, Color.white, 0.8f) * (2f * lit));
            }
            reroll -= dt;
            if (reroll > 0f && Live) return;
            reroll = 0.045f;
            // A hair-thin flicker along the route in the second half of the warning.
            float width = Live ? Random.Range(0.3f, 0.5f) : Age < WarnTime && Warned01 > 0.4f && Blink ? 0.05f : 0f;
            float loose = Live ? 0.4f : 0.15f;
            for (int i = 0; i < at.Length; i++)
            {
                bool end = i == 0 || i == at.Length - 1;
                Vector2 p = path[i] * Tunnel.RingRadius;
                at[i] = p + (end ? Vector2.zero : Random.insideUnitCircle * loose);
                by[i] = p + (end ? Vector2.zero : Random.insideUnitCircle * loose);
            }
            arc.Lay(at, at.Length, width * 3.6f, width * 0.75f, false, width > 0f ? 2f : 0f);
            strand.Lay(by, by.Length, width * 1.6f, width * 0.35f, false, Live ? 1.3f : 0f);
        }

        // The emitters' and the cards' meshes are everyone's; only the arcs are its own.
        protected override void OnDestroy() { arc.Drop(); strand.Drop(); }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.45f, 2f); Juice.I.Shake(0.2f); Juice.I.Flash(color, 0.12f); }
    }

    /// <summary>A front of energy that bursts out of the boss and rolls out through the ring (RSG-T113): a hot crest, fire licking ahead of it
    /// and a haze falling away behind. With gaps to stand in, or
    /// none: then a roll timed to it is the way through.</summary>
    public sealed class Shockwave : Standing
    {
        const float Thick = 0.1f;       // seconds either side of the moment it is level with the ring
        const int Count = 144;
        // Across the front, from ahead of it to behind: how far out from the crest, how far it lags, how bright, how white.
        static readonly Vector4[] Rows = { new Vector4(1.25f, 0f, 0f, 0f), new Vector4(0.4f, 0f, 0.4f, 0f), new Vector4(0.08f, 0f, 1f, 0.85f), new Vector4(-0.25f, 0.25f, 0.65f, 0.1f), new Vector4(-0.85f, 0.8f, 0.22f, 0f), new Vector4(-1.7f, 1.8f, 0f, 0f) };
        float fromZ, windUp, travel, gapHalf;
        float[] gaps;
        readonly Vector3[] v = new Vector3[Count * Rows.Length];
        readonly Vector2[] round = new Vector2[Count];
        Mesh front;
        MeshRenderer crest;
        Transform bud;
        readonly MeshRenderer[] charge = new MeshRenderer[4];
        Color color;

        public static Shockwave Create(Transform parent, float fromZ, float windUp, float travel, float[] gaps, float gapHalf, Color color)
        {
            Shockwave s = New<Shockwave>(parent, "Shockwave", windUp + travel - Thick, Thick * 2f, false);
            s.fromZ = fromZ; s.windUp = windUp; s.travel = travel; s.gaps = (float[])gaps.Clone(); s.gapHalf = gapHalf; s.color = color;
            // The charge gathering in front of the body, or it would hide it: a glow, its core, and two long glints across it.
            s.bud = new GameObject("Bud").transform;
            s.bud.SetParent(s.transform, false);
            s.bud.localPosition = new Vector3(0f, 0f, fromZ - 3f);
            for (int i = 0; i < s.charge.Length; i++) s.charge[i] = Signals.Light(s.bud, "Charge", Look.HaloCard);
            s.charge[0].transform.localScale = Vector3.one * 3f; s.charge[1].transform.localScale = Vector3.one * 1.2f;
            s.charge[2].transform.localScale = new Vector3(4.4f, 0.4f, 1f); s.charge[3].transform.localScale = new Vector3(0.3f, 3f, 1f);
            s.front = s.Front();
            s.crest = MeshKit.Child(s.transform, "Front", s.front, Signals.Soft, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            s.crest.enabled = false;
            return s;
        }

        /// <summary>Its strips all round but for the gaps; Draw moves the points.</summary>
        Mesh Front()
        {
            var uv = new Vector2[v.Length]; var c = new Color[v.Length]; var t = new List<int>();
            Color own = color / Mathf.Max(0.01f, color.maxColorComponent);
            for (int i = 0; i < Count; i++)
            {
                float a = i * Tunnel.TwoPi / Count;
                round[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                bool open = InGap(a, 0.05f) || InGap(a + Tunnel.TwoPi / Count, 0.05f);
                for (int k = 0; k < Rows.Length; k++)
                {
                    int n = i * Rows.Length + k, next = (i + 1) % Count * Rows.Length + k;
                    Color at = Color.Lerp(own, Color.white, Rows[k].w);
                    at.a = Rows[k].z;
                    c[n] = at; uv[n] = new Vector2(0.5f, 0.5f);
                    if (!open && k + 1 < Rows.Length) { t.Add(n); t.Add(next); t.Add(n + 1); t.Add(next); t.Add(next + 1); t.Add(n + 1); }
                }
            }
            var m = new Mesh { name = "front" };
            m.MarkDynamic();
            m.vertices = v; m.uv = uv; m.colors = c; m.SetTriangles(t, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            return m;
        }

        protected override void OnDestroy() => Destroy(front);

        /// <summary>within: how much of the hull has to be clear.</summary>
        bool InGap(float a, float within)
        {
            foreach (float g in gaps) if (Mathf.Abs(Tunnel.Delta(g, a)) < gapHalf - within) return true;
            return false;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.5f && !InGap(Mathf.Atan2(p.y, p.x), hull);

        /// <summary>With nowhere to stand, the far side is the answer: say so just in time for a roll to be in the air as it passes.</summary>
        public override bool Threatens(float angle, float within)
        {
            if (gaps.Length > 0) return base.Threatens(angle, within);
            float left = windUp + travel - Age;
            return left > -Thick && left < 0.35f && Mathf.Abs(Tunnel.Delta(Game.I.Player.Angle, angle)) < 1.7f;
        }

        protected override void Draw(float dt)
        {
            float k = (Age - windUp) / travel;
            bud.gameObject.SetActive(k < 0f);
            if (k < 0f)
            {
                bud.localScale = Vector3.one * (0.5f + 2.2f * Age / windUp) * (Blink ? 1.1f : 0.85f);
                bud.Rotate(0f, 0f, 40f * dt);
                float hot = Blink ? 1f : 0.65f;
                for (int i = 0; i < charge.Length; i++) Signals.Tint(charge[i], Color.Lerp(color, Color.white, i == 0 ? 0f : i == 1 ? 0.85f : 0.45f) * ((i == 0 ? 1.1f : i == 1 ? 2.2f : 0.9f) * hot * (0.85f + 0.3f * Mathf.PerlinNoise(Age * 15f, i * 8f))));
                return;
            }
            float z = k < 1f ? fromZ * (1f - k) : -(k - 1f) * 9f, r = k * Tunnel.ConeRadius(Mathf.Max(0f, z)), size = Mathf.Lerp(0.35f, 1f, k) * (1f - Left01);
            crest.enabled = size > 0.02f;
            if (!crest.enabled) return;
            for (int i = 0; i < Count; i++)
            {
                // It licks and curls on its own all along, faster ahead of the crest than behind.
                Vector2 d = round[i];
                float lick = Mathf.PerlinNoise(20f + d.x * 6f + Age * 5f, 20f + d.y * 6f), curl = Mathf.PerlinNoise(60f + d.x * 3f, 60f + d.y * 3f - Age * 3f);
                for (int j = 0; j < Rows.Length; j++)
                {
                    float o = Rows[j].x * (j < 2 ? 0.35f + 1.3f * lick : 0.6f + 0.8f * curl) + (curl - 0.5f) * 0.25f, at = Mathf.Max(0f, r + o * size);
                    v[i * Rows.Length + j] = new Vector3(d.x * at, d.y * at, z + Rows[j].y * size);
                }
            }
            front.SetVertices(v);
            Signals.Tint(crest, Color.white * (2.2f * Mathf.Clamp01(k * 6f) * (1f - Left01)));
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.7f, 0.6f); Juice.I.Shake(0.35f); }
    }
}
