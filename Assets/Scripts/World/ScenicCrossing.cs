using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    // The part of a scenery that lets a crossing build it in slices, and let it end or begin at a torn edge that rides with the rail (RSG-T295).
    public abstract partial class Scenic
    {
        /// <summary>Nothing of this place is to be seen past the one or before the other.</summary>
        internal float WorldEnds = Never, WorldBegins = -Never;
        /// <summary>0 to 1: how much shows of what is still a whole turn of the rail away.</summary>
        internal float Reaching = 1f;
        /// <summary>The stage it was built for in slices, or 0. It serves no other: see Railscape.ScenicFor.</summary>
        internal int MadeFor;

        protected internal bool IsTorn => WorldEnds < Never || WorldBegins > -Never;
        internal void Mend() { WorldEnds = Never; WorldBegins = -Never; Reaching = 1f; }

        // ---------------------------------------------------------------- built in slices

        struct Job { public District Of; public Action Do; public string Name; }
        readonly Queue<Job> jobs = new Queue<Job>();
        bool half;
        internal bool Unbuilt => half || jobs.Count > 0 || Baking;
        /// <summary>Pieces another thread is still at, and what puts one that is ready in its place.</summary>
        private protected virtual bool Baking => false;
        private protected virtual void Bake() { }
        /// <summary>What it is at, for the log.</summary>
        internal string At { get; private set; } = "";

        void Later(District d)
        {
            // A builder may be several, one after another.
            if (d.Build != null) foreach (Delegate one in d.Build.GetInvocationList()) jobs.Enqueue(new Job { Of = d, Do = (Action)one, Name = d.Name });
            if (d.Mark != null) jobs.Enqueue(new Job { Of = d, Do = () => { d.Far = d.Mark(); SkyDome.Landmark(d.Far); }, Name = d.Name + " (landmark)" });
            if (d.Gate != null) jobs.Enqueue(new Job { Of = d, Do = d.Gate, Name = d.Name + " (gate)" });
        }

        /// <summary>What has to follow Settle: at once, or once everything is built.</summary>
        protected void Then(Action what)
        {
            if (Slices.Cutting && Unbuilt) jobs.Enqueue(new Job { Do = what, Name = "the rest" });
            else what();
        }

        /// <summary>One more slice.</summary>
        internal void Work()
        {
            Action go = null;
            if (!half)
            {
                if (jobs.Count == 0) { if (Baking) { At = "finer rock"; Bake(); } return; }
                Job j = jobs.Dequeue();
                making = j.Of;
                At = j.Name;
                go = j.Do;
            }
            half = !Slices.Run(this, go);
            if (!half) making = null;
        }

        /// <summary>The first part of making it: whatever isn't a district's.</summary>
        internal void Begin(Railscape rail) { At = "materials"; Slices.Run(this, () => Init(rail)); }

        /// <summary>Some places are only built when they take a stage's colours. They take them again when they are shown, so what
        /// looks for something not built yet does no harm here.</summary>
        internal void Rehearse(Theme t)
        {
            At = "colours";
            Slices.Run(this, () =>
            {
                try { Dress(t); }
                catch (NullReferenceException e) { Debug.Log($"[StarGyre] {name}: dressed again once it is built ({e.StackTrace?.Split('\n')[0].Trim()})"); }
            });
        }

        // ---------------------------------------------------------------- torn edges

        const float Rag = 17f, Peel = 46f;

        /// <summary>How far back from the edge the break runs at this side of the way, 0 to Rag.</summary>
        static float Jag(float x, float y)
        {
            float a = Mathf.Repeat(Mathf.Atan2(y, x) / Tunnel.TwoPi, 1f);
            float Tooth(int n, int salt)
            {
                float u = a * n;
                int i = (int)u;
                return Mathf.Lerp(Bit(i % n, salt), Bit((i + 1) % n, salt), u - i);
            }
            return Rag * (0.6f * Tooth(11, 3) + 0.4f * Tooth(37, 7));
        }
        static float Bit(int i, int salt) => Mathf.Repeat(Mathf.Sin(i * 127.1f + salt * 311.7f) * 43758.547f, 1f);

        /// <summary>A point of a long piece, near where its world breaks off: the break is jagged, and the last of the wall lies open.</summary>
        protected Vector3 Broken(Vector3 v, Vector3 laid)
        {
            float end = WorldEnds - laid.z, begin = laid.z - WorldBegins;
            if (Mathf.Min(end, begin) > Peel + Rag) return laid;
            float jag = Jag(v.x, v.y), z = end < begin ? Mathf.Min(laid.z, WorldEnds - jag) : Mathf.Max(laid.z, WorldBegins + jag);
            float k = 1f - Mathf.Clamp01((end < begin ? WorldEnds - z : z - WorldBegins) / Peel);
            float open = 1f + 0.4f * k * k;         // outward only: nothing of a world comes in to where the ship flies
            Vector3 b = Rail.Bend(z);
            return new Vector3(v.x * open + b.x, v.y * open + b.y, z);
        }

        // ---------------------------------------------------------------- its pieces, for the space between

        /// <summary>One streaming thing measured: where its middle is from its own point, unturned, and how far it reaches from there.</summary>
        internal sealed class Bulk
        {
            public Item It;
            public Vector3 Middle;
            public float Size;
            public int Parts, Corners, Seed;
            public bool Solid, Wide, Turns;
            public Quaternion Was;
            public bool Turned;
        }

        static readonly List<MeshFilter> filters = new List<MeshFilter>();
        static int seeds;

        internal static Bulk Measure(Item it)
        {
            if (it.T == null) return null;
            it.T.GetComponentsInChildren(true, filters);
            if (filters.Count == 0) return null;
            var b = new Bulk { It = it, Parts = filters.Count, Seed = seeds++ };
            Matrix4x4 home = Matrix4x4.TRS(it.T.position, it.T.rotation, Vector3.one).inverse;
            var box = new Bounds();
            bool any = false;
            foreach (MeshFilter f in filters)
            {
                Mesh m = f.sharedMesh;
                if (m == null) continue;
                Matrix4x4 at = home * f.transform.localToWorldMatrix;
                Vector3 c = at.MultiplyPoint3x4(m.bounds.center), e = m.bounds.extents;
                Vector3 x = at.GetColumn(0), y = at.GetColumn(1), z = at.GetColumn(2);
                var one = new Bounds(c, 2f * new Vector3(
                    Mathf.Abs(x.x) * e.x + Mathf.Abs(y.x) * e.y + Mathf.Abs(z.x) * e.z,
                    Mathf.Abs(x.y) * e.x + Mathf.Abs(y.y) * e.y + Mathf.Abs(z.y) * e.z,
                    Mathf.Abs(x.z) * e.x + Mathf.Abs(y.z) * e.y + Mathf.Abs(z.z) * e.z));
                if (any) box.Encapsulate(one); else { box = one; any = true; }
                b.Corners += m.vertexCount;
                if (f.TryGetComponent(out MeshRenderer r)) b.Solid |= StarGyre.Solid.IsSolid(r.sharedMaterial);
            }
            if (!any) return null;
            b.Middle = box.center;
            b.Size = box.extents.magnitude;
            // What stands right across the way stays as it is; what has its middle elsewhere is moved but never turned about.
            Vector2 side = Side(b);
            b.Wide = side.magnitude < Mathf.Max(9f, b.Size * 0.6f);
            b.Turns = new Vector2(b.Middle.x, b.Middle.y).magnitude < 2.5f && b.Size < 22f;
            return b;
        }

        /// <summary>Where the thing's middle lies, across the rail.</summary>
        internal static Vector2 Side(Bulk b)
        {
            Vector3 m = b.It.T.localRotation * b.Middle;
            return new Vector2(b.It.Pos.x + m.x, b.It.Pos.y + m.y);
        }

        /// <summary>Everything under the place that neither streams nor is laid along the rail: weather, haze, lights in the air.</summary>
        internal void Loose(List<MeshRenderer> into)
        {
            into.Clear();
            var known = new HashSet<Transform>();
            foreach (Item it in Items) if (it.T != null) known.Add(it.T);
            if (run != null) foreach (District d in run) { if (d.Far != null) known.Add(d.Far); foreach (var kv in d.Door) known.Add(kv.Key); }
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform t = transform.GetChild(i);
                if (known.Contains(t)) continue;
                foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null && f.sharedMesh.bounds.size.x < 600f) into.Add(r);      // wider than that is laid along the rail
            }
        }

        /// <summary>The materials and images it made for itself alone, for when it goes.</summary>
        protected internal virtual void Mine(List<UnityEngine.Object> all) { foreach (var kv in distant) all.Add(kv.Key); }
    }
}
