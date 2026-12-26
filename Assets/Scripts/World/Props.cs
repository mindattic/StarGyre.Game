using System.Collections.Generic;
using UnityEngine;
using Random = StarGyre.PropsDice;

namespace StarGyre
{
    /// <summary>
    /// What makes a place lived in (RSG-T310): drums in the works, grass in the jungle, spikes in the cave, small creatures that run
    /// from the ship, ships on courses of their own. It lies over every place alike. Each group is set down out in the far haze, on the
    /// place's own floor, wall or roof, rides past with it and is forgotten. None of it can be touched: it all stands clear of the ring,
    /// and it is drawn straight to the screen, with no object that a shot or the ship could meet.
    /// </summary>
    public sealed class Props : MonoBehaviour
    {
        /// <summary>The player's choice: how much of it there is, 0 to 1. It may be changed at any time; at 0 it costs nothing.</summary>
        public static float Amount { get => amount; set => amount = Mathf.Clamp01(value); }
        /// <summary>How much of that is given up to keep the frame rate, 0 to 1. Props are the first to go: they thin out in a second or so.</summary>
        public static float Shed { get => shed; set => shed = Mathf.Clamp01(value); }
        static float amount = 0.6f, shed;
        internal static float Share => amount * (1f - shed);

        const float Clear = 12.6f, Widest = 46f;        // from the rail's middle
        const float Arrive = 152f, Gone = -24f;         // well past where the veil hides everything
        const float Close = 4.5f, Sparse = 26f;         // metres of rail to a group, at the most and the least
        const int Warm = 6;                             // frames to watch the place move before anything is set on it

        enum Side { Floor, Wall, Roof }

        internal sealed class Member { public PropDef Def; public Matrix4x4 At; public Vector4 Tint; public float Late, Keep, Shown, Place; public bool Ready; }

        /// <summary>One group and what it stands on.</summary>
        internal sealed class Cluster
        {
            internal readonly List<Member> Members = new List<Member>();
            internal readonly List<PropsLife.Critter> Life = new List<PropsLife.Critter>();
            internal Transform On;              // null: it rides with the rail itself
            internal Matrix4x4 In, Now;
            internal float Drift, Moved, Z, LastZ;
            internal Vector3 Mid;              // its middle, in the same reckoning as its members
            internal bool Placed;

            /// <summary>Where a place in the group's own reckoning is now.</summary>
            internal Vector3 At(Vector3 p, Railscape rail)
            {
                if (On != null) return Now.MultiplyPoint3x4(p);
                p.z -= Moved;
                Vector3 b = rail.Bend(p.z);
                return new Vector3(p.x + b.x, p.y + b.y, p.z);
            }
            internal Quaternion Turn => On != null ? Now.rotation : Quaternion.identity;
        }

        Railscape rail;
        Scenic scenic;
        PropsKind plain;
        string sky = "";
        int stage, ticks;
        readonly PropsGround ground = new PropsGround();
        readonly List<Cluster> clusters = new List<Cluster>();
        readonly Stack<Cluster> spareClusters = new Stack<Cluster>();
        readonly Stack<Member> spareMembers = new Stack<Member>();
        readonly List<PropDef> used = new List<PropDef>();
        PropsTraffic traffic;
        MaterialPropertyBlock block;
        static readonly int TintId = Shader.PropertyToID("_PropTint"), WayId = Shader.PropertyToID("_PropWay");
        float flown, nextAt, clock;
        bool on, listed;
        int lent = -9;          // the frame another was last let feel about

        internal static Props Create(Railscape rail)
        {
            var p = new GameObject("Dressing").AddComponent<Props>();
            p.transform.SetParent(rail.transform, false);
            p.rail = rail;
            p.block = new MaterialPropertyBlock();
            p.traffic = new PropsTraffic(rail, p.transform);
            return p;
        }

        internal void SetTheme(Theme t)
        {
            foreach (Cluster c in clusters) Free(c);
            clusters.Clear();
            if (job.C != null) Free(job.C);
            job.C = null;
            traffic.Clear();
            stage = t.Stage;
            listed = false;
            plain = PropsKind.Of(stage, out sky);
            ticks = 0;
            fillAt = 34f;
            flown = nextAt = 0f;
            on = PropShapes.Able() && (plain != null || sky != "");
        }

        void Free(Cluster c)
        {
            foreach (Member m in c.Members) spareMembers.Push(m);
            foreach (PropsLife.Critter k in c.Life) PropsLife.Free(k);
            c.Members.Clear();
            c.Life.Clear();
            c.On = null;
            c.Drift = c.Moved = 0f;
            c.Placed = false;
            spareClusters.Push(c);
        }

        // ---------------------------------------------------------------- each frame

        /// <summary>Runs after the scenery has moved.</summary>
        internal void Tick(float dt, float speed)
        {
            if (!listed && rail.Active && rail.View != null) 
            {
                listed = true;
                float t0 = Time.realtimeSinceStartup;
                ground.List(rail, rail.View);
                if (Time.realtimeSinceStartup - t0 > 0.008f) Debug.Log($"[StarGyre] slow: the ground listed in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
                return;
            }        // outcrops feel for their walls by it too
            if (!on) return;
            float share = Share;
            if (share <= 0.001f && clusters.Count == 0 && !traffic.Busy) { if (job.C != null) { Free(job.C); job.C = null; } return; }
            clock += dt;
            scenic = rail.View;
            foreach (Cluster c in clusters) c.Moved += (speed + c.Drift) * dt;
            if (job.C != null) job.C.Moved += (speed + job.C.Drift) * dt;
            traffic.Tick(dt, speed, sky, share);
            if (plain == null || scenic == null) return;
            ticks++;
            if (ticks == 1) { ReadyKinds(); return; }
            if (share <= 0.001f || !ground.Any || !Modelled() || ticks < Warm || Time.frameCount - lent < 3) return;
            if (fillAt < Arrive) { Fill(share, speed * dt); return; }
            flown += speed * dt;
            if (job.C == null && flown >= nextAt)
            {
                flown = 0f;
                nextAt = Gap(share);
                Begin(Arrive + 12f * Random.value, share);
            }
            if (job.C != null) { Step(true); if (job.C != null && job.Stage > 1) Step(true); }
            else if (ticks % 3 == 0) ground.Prepare();
        }

        /// <summary>The place's surfaces about depth z, for something else to feel for (RSG-T353). Null while it is busy or not ready: ask again next
        /// frame, and every frame for as long as it is wanted.</summary>
        internal PropsGround Lend(float z, float reach)
        {
            if (!listed || !ground.Any || job.C != null) return null;
            lent = Time.frameCount;
            return ground.Come(z, reach, true) ? ground : null;
        }
        internal void Keep() => lent = Time.frameCount;
        internal bool Lends => listed && ground.Any;

        static float Gap(float share) => Mathf.Lerp(Sparse, Close, share) * Random.Range(0.6f, 1.4f);

        void ReadyKinds()
        {
            used.Clear();
            modelled = 0;
            plain.Ready(used);
            if (scenic.Stretches != null) foreach (District d in scenic.Stretches) PropsKind.Of(stage, d)?.Ready(used);
        }

        /// <summary>Model the shapes this place needs that no place before it has, a few each frame.</summary>
        bool Modelled()
        {
            watch.Restart();
            for (; modelled < used.Count; modelled++)
            {
                if (watch.Elapsed.TotalMilliseconds > 2.0) return false;
                PropShapes.Ready(used[modelled]);
            }
            return true;
        }
        int modelled;
        float fillAt;

        readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();

        /// <summary>The stage opens with its first stretch dressed already: from near to far, a small share of each frame until it is done.</summary>
        void Fill(float share, float slid)
        {
            watch.Restart();
            fillAt -= slid;
            for (; fillAt < Arrive && watch.Elapsed.TotalMilliseconds < 4.0; fillAt += Gap(share))
            {
                if (job.C == null) Begin(fillAt, share);
                while (job.C != null) Step(false);
            }
            if (fillAt >= Arrive) Debug.Log($"[StarGyre] props: {plain.Name}, {clusters.Count} groups at the start");
        }

        void LateUpdate()
        {
            if (!on || rail == null) return;
            if (clusters.Count == 0 && !traffic.Busy || rail.View != null && !rail.View.gameObject.activeInHierarchy) return;
            float dt = Time.deltaTime, share = Share, fade = dt / (shed > 0f ? 0.6f : 0.9f);
            for (int i = clusters.Count - 1; i >= 0; i--)
            {
                Cluster c = clusters[i];
                if (!Follow(c)) { clusters.RemoveAt(i); Free(c); continue; }
                foreach (Member m in c.Members)
                {
                    m.Shown = Mathf.MoveTowards(m.Shown, m.Keep <= share ? 1f : 0f, fade);
                    if (m.Shown <= 0f) continue;
                    float size = m.Shown * m.Shown * (3f - 2f * m.Shown);
                    Matrix4x4 at;
                    if (c.On != null) at = c.Now * m.At;
                    else
                    {
                        at = m.At;
                        at.m23 -= c.Moved;
                        Vector3 b = rail.Bend(at.m23);
                        at.m03 += b.x; at.m13 += b.y;
                    }
                    if (size < 1f) { at.m00 *= size; at.m10 *= size; at.m20 *= size; at.m01 *= size; at.m11 *= size; at.m21 *= size; at.m02 *= size; at.m12 *= size; at.m22 *= size; }
                    m.Def.Draw(at, m.Tint, clock * m.Def.Rate + m.Late, m.Def.Swing, m.Place);
                    if (m.Def.Wheels != null) foreach (PropDef.Wheel w in m.Def.Wheels) w.Def.Draw(at * w.Now(clock + m.Late), m.Tint, 0f, 0f, m.Place);
                }
                foreach (PropsLife.Critter k in c.Life) PropsLife.Go(k, c, rail, dt, clock, share, fade);
            }
            traffic.Draw(clock);
            foreach (PropDef d in used) Flush(d);
            foreach (PropDef d in traffic.Used) Flush(d);
        }

        void Flush(PropDef d)
        {
            if (d.Count == 0 || d.Mesh == null) return;
            block.SetVectorArray(TintId, d.Tints);
            block.SetVectorArray(WayId, d.Ways);
            var how = new RenderParams(d.M) { worldBounds = new Bounds(new Vector3(0f, 0f, 90f), Vector3.one * 700f), matProps = block };
            Graphics.RenderMeshInstanced(how, d.Mesh, 0, d.At, d.Count);
            d.Count = 0;
        }

        /// <summary>Where the group is now; false once it has gone by, or what it stood on has.</summary>
        bool Follow(Cluster c)
        {
            if (c.On != null)
            {
                if (!c.On.gameObject.activeInHierarchy) return false;
                c.Now = c.On.localToWorldMatrix * c.In;
                float z = c.Now.MultiplyPoint3x4(c.Mid).z;
                bool jumped = c.Placed && Mathf.Abs(z - c.LastZ) > 60f;     // it has gone round to the far end
                c.LastZ = z;
                c.Placed = true;
                return !jumped && z > Gone && z < 230f;
            }
            float at = c.Z - c.Moved;
            return at > Gone && at < 230f;
        }

        // ---------------------------------------------------------------- setting a group down

        // One group at a time, a little of it each frame.
        struct Job
        {
            public Cluster C;
            public int Stage, Next, Tries;
            public float Z, Share, Yaw, Spread;
            public Side Side;
            public Vector3 At, Normal;
            public PropsGround.Source On;
            public PropsKind Kind;
            public string Life;
        }
        Job job;
        readonly List<PropDef> wanted = new List<PropDef>();
        readonly List<Vector4> taken = new List<Vector4>();        // where the group's other things stand, and how wide

        void Begin(float z, float share)
        {
            PropsKind kind = plain;
            if (scenic.Stretches != null) foreach (District d in scenic.Stretches) if (scenic.Shows(d, z)) { kind = PropsKind.Of(stage, d) ?? plain; break; }
            job = new Job { C = spareClusters.Count > 0 ? spareClusters.Pop() : new Cluster(), Z = z, Share = share, Kind = kind };
        }

        void Drop() { Free(job.C); job.C = null; }

        void Step(bool patient)
        {
            switch (job.Stage)
            {
                case 0:
                    // What moved while it waited is asked for afresh, at the same place on the rail.
                    if (!ground.Come(job.Z - job.C.Moved, 9f, patient)) return;
                    job.Z -= job.C.Moved;
                    job.C.Moved = 0f;
                    job.Stage = Search() ? 1 : 9;
                    break;
                case 1:
                    ground.Gather(job.At, job.Life != null ? 8f : Mathf.Min(8f, job.Spread + 2.6f));
                    job.Stage = 2;
                    break;
                case 2:
                    if (job.Next >= wanted.Count && job.Life == null) { job.Stage = 9; break; }
                    if (job.Life != null) { if (!Alive()) job.Stage = 9; }
                    else Put(wanted[job.Next++]);
                    break;
                default:
                    if (job.C.Members.Count + job.C.Life.Count == 0) { Drop(); return; }
                    clusters.Add(job.C);
                    job.C = null;
                    break;
            }
        }

        /// <summary>Look out from the middle of the rail for somewhere to stand, and choose what belongs there.</summary>
        bool Search()
        {
            PropsKind kind = job.Kind;
            for (int t = 0; t < 4; t++)
            {
                // Floors first: it is where most things end up.
                float a = (kind.Any || Random.value > 0.6f ? Random.Range(0f, 360f) : Random.Range(196f, 344f)) * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                if (!ground.Look(new Vector3(0f, 0f, job.Z), way, Widest, out job.At, out job.Normal, out job.On, out bool holds) || !holds) continue;
                float r = Out(job.At), up = job.Normal.y;
                if (r < Clear + 0.6f) continue;
                if (job.On.Moves && Mathf.Abs(job.At.y) < Clear + 4f) continue;       // it will be carried round, and must not come into the lane
                if (kind.Any || up > 0.66f) job.Side = Side.Floor;
                else if (up < -0.66f) job.Side = Side.Roof;
                else if (Mathf.Abs(up) < 0.5f) job.Side = Side.Wall;
                else continue;
                job.C.Z = job.Z;
                job.C.Mid = job.At;
                job.C.On = job.On.It != null ? job.On.T : null;
                job.C.Drift = job.On.It != null ? 0f : job.On.Drift;
                if (job.On.It != null) job.C.In = ground.Onto(job.On);
                job.Yaw = Mathf.Atan2(-job.At.x, -Mathf.Abs(job.At.x) * 0.8f - 4f) * Mathf.Rad2Deg;      // square things show their fronts to the rail
                taken.Clear();
                wanted.Clear();
                if (kind.Life.Length > 0 && Random.value < 0.3f)
                {
                    job.Life = kind.Life[Random.Range(0, kind.Life.Length)];
                    if (PropsLife.Walks(job.Life) ? job.Side == Side.Floor || job.Life == "beetle" || job.Life == "lizard" : job.Life != "devil") { job.Tries = PropsLife.Many(job.Life); return true; }
                    if (job.Life == "devil" && job.Side == Side.Floor && r > 17f && traffic.Twist(job.C, job.At)) { job.Life = null; }
                    job.Life = null;
                }
                PropsKind.Group[] groups = kind.Groups[(int)job.Side];
                if (groups.Length == 0) continue;
                PropsKind.Group g = groups[Random.Range(0, groups.Length)];
                float area = 0f;
                for (int i = 0; i < g.Of.Length; i++)
                    for (int n = Random.Range(g.From[i], g.To[i] + 1); n > 0; n--) { wanted.Add(One(g.Of[i])); area += g.Of[i].Foot * g.Of[i].Foot * g.Of[i].Max * g.Of[i].Max; }
                job.Spread = 1.7f * Mathf.Sqrt(area);
                return wanted.Count > 0;
            }
            return false;
        }

        static PropDef One(PropDef d) { int n = d.Also == null ? 0 : Random.Range(0, d.Also.Count + 1); return n == 0 ? d : d.Also[n - 1]; }

        static float Out(Vector3 p) => Mathf.Sqrt(p.x * p.x + p.y * p.y);

        /// <summary>The way a thing on this side stands: up, down, or straight out.</summary>
        Vector3 Stands(Vector3 normal) => job.Kind.Any || job.Side == Side.Wall ? normal : job.Side == Side.Floor ? Vector3.up : Vector3.down;

        /// <summary>The surface under a spot near the group's middle, if it is one to stand on.</summary>
        bool Under(Vector3 near, Vector3 up, float above, out Vector3 at, out Vector3 normal)
        {
            bool hit = ground.Feel(near + up * above, -up, above + 2.6f, out float depth, out normal, out PropsGround.Source s);
            at = near + up * (above - depth);
            return hit && PropsGround.Together(s, job.On);
        }

        void Put(PropDef d)
        {
            if (d.Mesh == null) return;
            Vector3 up = Stands(job.Normal), side = Vector3.Cross(up, Mathf.Abs(up.z) < 0.9f ? Vector3.forward : Vector3.right).normalized, fore = Vector3.Cross(side, up);
            float size = Random.Range(d.Min, d.Max) * Mathf.Lerp(1f, 1.35f, Mathf.InverseLerp(16f, 36f, Out(job.At)));      // far off, small things would be lost
            for (int t = 0; t < 7; t++, size *= 0.93f)
            {
                float a = Random.value * Tunnel.TwoPi, r = taken.Count == 0 && t < 2 ? 0f : job.Spread * Mathf.Sqrt(Random.value), foot = d.Foot * size;
                Vector3 want = job.At + (side * Mathf.Cos(a) + fore * Mathf.Sin(a)) * r;
                bool free = true;
                foreach (Vector4 o in taken) if (((Vector3)o - want).sqrMagnitude < (o.w + foot) * (o.w + foot)) { free = false; break; }
                if (!free) continue;
                ground.Narrow(want, Mathf.Max(foot, 1f) + d.High * size * 0.5f + 0.6f);
                if (!Under(want, up, 1.6f, out Vector3 at, out Vector3 normal) || Vector3.Dot(normal, up) < (d.Grows ? 0.74f : 0.93f)) continue;
                // Firm under its whole foot, not only its middle.
                float level = Vector3.Dot(at, up), low = level, most = foot * (d.Grows ? 0.7f : 0.22f) + 0.05f;
                bool firm = true;
                for (int k = 0; k < 4 && firm; k++)
                {
                    Vector3 edge = want + (k < 2 ? side : fore) * ((k % 2 * 2 - 1) * foot * 0.85f);
                    firm = Under(edge, up, 1.6f, out Vector3 e, out _);
                    float h = Vector3.Dot(e, up);
                    firm &= Mathf.Abs(h - level) < most;
                    low = Mathf.Min(low, h);
                }
                if (!firm) continue;
                at += up * ((d.Grows ? (low - level) * 0.5f : low - level) - d.Sink * size);
                Vector3 axis = d.Grows && job.Side == Side.Floor ? Vector3.Slerp(up, normal, 0.5f) : job.Side == Side.Wall ? normal : up;
                Vector3 tip = at + axis * (d.High * size);
                // Clear of the ring, foot, middle and tip; and nothing in the way of it as it stands.
                if (Mathf.Min(Out(at), Mathf.Min(Out((at + tip) * 0.5f), Out(tip))) - d.Reach * size < Clear) { size *= 0.8f; continue; }
                if (ground.Feel(at + axis * (0.35f + d.Sink * size), axis, d.High * size, out _, out _, out _)) continue;
                Quaternion q;
                if (job.Side == Side.Wall && !job.Kind.Any)
                {
                    Vector3 rise = Vector3.ProjectOnPlane(Vector3.up, axis);
                    q = Quaternion.LookRotation(rise, axis) * Quaternion.Euler(0f, d.Square ? 0f : Random.Range(-7f, 7f), 0f);
                }
                else q = Quaternion.FromToRotation(Vector3.up, axis) * Quaternion.Euler(0f, d.Square ? job.Yaw + Random.Range(-12f, 12f) : Random.value * 360f, 0f);
                Member m = spareMembers.Count > 0 ? spareMembers.Pop() : new Member();
                m.Def = d;
                m.At = Matrix4x4.TRS(at, q, Vector3.one * size);
                m.Tint = TintOf(d);
                m.Late = Random.value * Tunnel.TwoPi;
                m.Place = Random.value * 5f;
                m.Keep = Random.value * job.Share;
                m.Shown = 0f;
                if (job.Z > 125f) m.Shown = 1f;         // hidden by the veil: it need not grow
                job.C.Members.Add(m);
                taken.Add(new Vector4(at.x, at.y, at.z, foot));
                return;
            }
        }

        static bool Flat => QualitySettings.activeColorSpace != ColorSpace.Linear;

        Vector4 TintOf(PropDef d)
        {
            Color c = d.Native ? PropsGround.ColourOf(job.On) : d.Paints != null ? d.Paints[Random.Range(0, d.Paints.Length)] : Color.white;
            c *= Random.Range(0.84f, 1.14f);
            if (!Flat) c = c.linear;
            return new Vector4(c.r, c.g, c.b, 1f);
        }

        // ---------------------------------------------------------------- setting creatures down

        /// <summary>One creature of the group; false when there are no more to come.</summary>
        bool Alive()
        {
            if (job.Tries-- <= 0) return false;
            PropDef d = PropShapes.Of(job.Life);
            if (d.Mesh == null) return false;
            Vector3 up = Stands(job.Normal), away = Vector3.ProjectOnPlane(new Vector3(job.At.x, job.At.y, 0f), up);
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.Cross(up, Vector3.forward).normalized;
            Vector3 along = Vector3.Cross(up, away);
            PropsLife.Critter k = PropsLife.New(job.Life);
            k.Tint = TintOf(d);
            k.Keep = Random.value * job.Share;
            k.Shown = job.Z > 125f ? 1f : 0f;
            if (!k.Walks && !k.Perches)
            {
                // A flock keeps to the open air between the surface and the ring.
                Vector3 mid = job.At + (job.Kind.Any ? job.Normal : Vector3.Slerp(job.Normal, -new Vector3(job.At.x, job.At.y, 0f).normalized, 0.5f)) * (k.Wide * 1.1f + 0.8f);
                if (Out(mid) - k.Wide * 1.25f - 1f < Clear) { PropsLife.Free(k); return false; }
                k.P[0] = mid;
                k.Away = (new Vector3(mid.x, mid.y, 0f).normalized * 0.45f + Vector3.up * 0.2f + Vector3.forward * 0.8f).normalized;
                k.Late = job.C.Life.Count * 0.9f + Random.value * 0.5f;
                job.C.Life.Add(k);
                return true;
            }
            Vector3 from = job.At + along * Random.Range(-1.8f, 1.8f) + away * Random.Range(-0.6f, 1.2f);
            float lean = Random.Range(-0.7f, 0.7f);
            bool whole = true;
            for (int i = 0; i < 4 && whole; i++)
            {
                Vector3 p = i == 0 ? from : i == 1 ? from + along * Random.Range(-1.6f, 1.6f) + away * Random.Range(-0.5f, 1f) : from + (away + along * lean).normalized * (i == 2 ? 2.4f : 4.8f);
                ground.Narrow(p, 1.2f);
                whole = Under(p, up, 1.4f, out k.P[i], out k.N[i]) && Vector3.Dot(k.N[i], up) > 0.6f && Out(k.P[i]) > Clear + 0.6f;
                if (whole && i > 0) { Vector3 was = k.P[i - (i == 2 ? 2 : 1)]; whole = Mathf.Abs(Vector3.Dot(k.P[i] - was, up)) < 0.8f * (k.P[i] - was).magnitude; }
                if (!whole && i >= 2) { k.P[i] = k.P[i - 1]; k.N[i] = k.N[i - 1]; whole = true; }         // it goes to ground sooner
            }
            if (!whole) { PropsLife.Free(k); return true; }
            k.Away = (away * 0.55f + up * 0.75f + Vector3.forward * 0.45f).normalized;
            job.C.Life.Add(k);
            return true;
        }
    }

    /// <summary>Dice of their own, so that how many props are drawn never changes what the game itself throws.</summary>
    static class PropsDice
    {
        static uint at = 2463534242;
        public static float value { get { at ^= at << 13; at ^= at >> 17; at ^= at << 5; return (at & 0xffffff) / 16777216f; } }
        public static float Range(float from, float to) => from + (to - from) * value;
        /// <summary>to itself never comes up.</summary>
        public static int Range(int from, int to) => from + (int)((to - from) * value);
    }
}
