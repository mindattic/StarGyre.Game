using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// A growth of the place's own stuff reaching in from the scenery across part of the ring (RSG-T186): crystal, ice, coral, roots, pipes,
    /// wreckage. It comes out of the haze with the scenery it is rooted in. Shoot a way through, go round, or thread a gap. It breaks where it is
    /// hit, and what hung on the broken part goes with it. The ship meets the drawn meshes themselves (<see cref="Solid"/>), so what is
    /// gone is gone. What each kind is made of and how it gives way is its <see cref="Growth"/>.
    /// </summary>
    public sealed class Outcrop : Fixture
    {
        /// <summary>How its limbs stand round the ring.</summary>
        public enum Lie { Bank, Gap, Pincer }

        internal sealed class Part
        {
            public Limb Of;
            public int I, Hp;
            public Growth.PartShape Shape;
            public Transform T;
            public MeshRenderer[] R;
            public ulong Lo, Hi;            // the bins of the ring it stands in
            public bool Gone;
        }

        internal sealed class Limb
        {
            public int I;
            public float Angle, Turn;       // where on the ring it crosses, and which way it runs out from there
            public Vector3 At;
            public Transform T;
            public Part[] Parts;
            public Growth.Model Model;
            public bool Flip, Cut;
            public float CutAge, Draw, DrawTo, Phase, Wall;      // Wall: how far along it what it grows out of is
            public int Hops;
        }

        sealed class Drop { public Part P; public Vector3 Vel, Axis, Pivot; public float Spin, Left; }
        struct Due { public int Limb; public float At; public int Damage, Hops; }
        struct Vent { public Transform On; public Vector3 At, Way; public float Left; }

        // ---------------------------------------------------------------- the ring in bins

        const int Bins = 128;
        const float Bin = Tunnel.TwoPi / Bins;
        internal const float BandIn = 5.7f, BandOut = 9.7f;     // the ship's own reach, with a little over
        const float Spare = 0.075f;                             // each side: for swaying, and for the eye
        /// <summary>The least way that is left free, whatever is shot. The brief asks for 0.55.</summary>
        internal const float LeastWay = 0.72f;
        const float From = 205f, Reach = 9f;

        static int BinOf(float a) => (int)(Mathf.Repeat(a, Tunnel.TwoPi) / Bin) % Bins;
        static void Mark(ref ulong lo, ref ulong hi, int bin) { bin = (bin + Bins) % Bins; if (bin < 64) lo |= 1UL << bin; else hi |= 1UL << (bin - 64); }
        static bool Has(ulong lo, ulong hi, int bin) { bin = (bin + Bins) % Bins; return bin < 64 ? (lo >> bin & 1UL) != 0 : (hi >> (bin - 64) & 1UL) != 0; }

        ulong lo, hi;                   // what still stands
        internal Growth Kind { get; private set; }
        internal int Kept { get; private set; }          // limbs
        internal float Covered { get; private set; }
        internal float Way { get; private set; }         // the widest free way it came with
        internal int Broken { get; private set; }

        readonly List<Limb> limbs = new List<Limb>();
        readonly Dictionary<Transform, Part> parts = new Dictionary<Transform, Part>();
        readonly List<Drop> drops = new List<Drop>();
        readonly List<Due> dues = new List<Due>();
        readonly List<Vent> vents = new List<Vent>();
        IEnumerator<bool> work;
        bool nowhere;            // nothing here to grow from: it was never there
        bool passed;
        float puffAt;
        static readonly Stopwatch watch = new Stopwatch();
        static int live;

        internal static bool Any => live > 0;
        internal float Speed => Rush;
        internal float Away => Depth;
        internal bool Standing(Part p) => !p.Gone;
        internal IReadOnlyList<Limb> Limbs => limbs;

        /// <summary>One of this kind, its shapes ready made (<see cref="Growth.Ready"/>), lying so, about this angle.</summary>
        internal static Outcrop Launch(Game g, Growth kind, Lie lie, OutcropSky sky, float about, float cover)
        {
            var o = new GameObject("Outcrop " + kind.Name).AddComponent<Outcrop>();
            o.transform.SetParent(g.HazardRoot, false);
            o.Kind = kind;
            live++;
            o.Join(45f);
            o.Depth = From;
            o.Settle();
            o.work = o.Raise(lie, sky, about, cover);
            DigDust.Ready();
            g.AddHazard(o);
            return o;
        }

        void OnDestroy()
        {
            live--;
            Growth.Swept();
        }

        protected override void Settle()
        {
            base.Settle();
            transform.localScale = Vector3.one;         // it is in world units
        }

        // ---------------------------------------------------------------- where its limbs stand

        static float Down => -Mathf.PI * 0.5f;

        // What it can feel of the place where it stands (RSG-T353): how far out from the ring's middle the first surface is, along a limb.
        const float Farthest = 40f;
        PropsGround ground;
        float groundZ;
        bool needs;                     // there are walls here, so nothing stands without one

        /// <summary>How far along a limb crossing the ring at one angle and running another way its wall is; 0 if there is none.</summary>
        float Wall(float at, float turn)
        {
            if (ground == null) return 0f;
            Vector3 way = Forge.Polar(turn, 1f), from = Forge.Polar(at, Tunnel.RingRadius);
            return ground.Look(new Vector3(from.x, from.y, groundZ), new Vector3(way.x, way.y, 0f), Farthest, out Vector3 hit, out _, out _, out _)
                ? Tunnel.RingRadius + Vector2.Distance(hit, new Vector2(from.x, from.y)) : 0f;
        }

        /// <summary>Is there anything out that way for a limb to grow from?</summary>
        static bool Rooted(OutcropSky sky, float a)
        {
            switch (sky)
            {
                case OutcropSky.Ground: return Mathf.Sin(a) < 0.12f;
                case OutcropSky.Walls: return Mathf.Sin(a) < 0.72f;
                default: return true;
            }
        }

        /// <summary>The way a limb runs out from the ring, by what holds it up.</summary>
        static float Runs(Growth kind, OutcropSky sky, float a)
        {
            float level = Mathf.Cos(a), up = Mathf.Sin(a);
            if (sky == OutcropSky.Ground) return Down + 0.85f * level;           // out of the ground, spreading a little
            if (!kind.Upright || Mathf.Abs(up) < 0.2f) return a;
            float plumb = up > 0f ? -Down - 0.6f * level : Down + 0.6f * level;
            return a + Tunnel.Delta(a, plumb) * Mathf.SmoothStep(0f, 1f, (Mathf.Abs(up) - 0.2f) / 0.6f);
        }

        void Lay(Lie lie, OutcropSky sky, float about, float cover)
        {
            if (needs) { }              // it was turned to the nearest wall already
            else if (sky == OutcropSky.Ground) about = Down + Mathf.Clamp(Tunnel.Delta(Down, about), -0.8f, 0.8f);
            if (!needs && sky == OutcropSky.Walls && Mathf.Sin(about) > 0.5f) about = Mathf.Cos(about) > 0f ? 0.3f : Mathf.PI - 0.3f;
            float span = Mathf.Clamp(cover, 0.27f, 0.68f) * Tunnel.TwoPi;
            if (lie == Lie.Pincer && sky != OutcropSky.Ground)
            {
                Bank(sky, about, span * 0.5f, -1f);
                Bank(sky, about + Mathf.PI, span * 0.5f, -1f);
            }
            else if (lie == Lie.Gap) Bank(sky, about, span + 0.62f, Random.Range(0.36f, 0.64f));
            else Bank(sky, about, span, -1f);
            Remask();
            if (Share() < 0.25f) { limbs.Clear(); Bank(sky, needs || sky == OutcropSky.Round || sky == OutcropSky.Open ? about : Down, Mathf.Max(span, 2f), -1f); Remask(); }
            // Too tight: the end limbs were never there.
            while (limbs.Count > 2 && (Widest(out _) < LeastWay || Share() > 0.7f)) { limbs.RemoveAt(limbs.Count - 1); Remask(); }
            Kept = limbs.Count;
            Covered = Share();
            Way = Widest(out _);
            if (SelfTest.Active || Outcrops.Viewing) Debug.Log($"[StarGyre] outcrop: {Kind.Name}, {lie}, {Kept} limbs, over {Covered:0%} of the ring, widest way {Way:0.00} rad");
            if (Way < 0.55f) Debug.LogWarning($"[StarGyre] outcrop: {Kind.Name} leaves no way free");
        }

        void Bank(OutcropSky sky, float mid, float span, float gapAt)
        {
            float a = mid - span * 0.5f, end = mid + span * 0.5f, gap = gapAt > 0f ? a + span * gapAt : float.MaxValue;
            int first = limbs.Count, v = Random.Range(0, Kind.Shapes);
            while (a < end && limbs.Count < 18)
            {
                Growth.Model m = Kind.Get(v++ % Kind.Shapes);
                float half = m.Wide * 0.5f, at = a + half, turn = Runs(Kind, sky, at) + (Kind.Upright ? 0f : needs ? Random.Range(-0.24f, 0.24f) : Random.Range(-0.5f, 0.5f)), slant = 1f / Mathf.Max(0.55f, Mathf.Cos(Tunnel.Delta(at, turn)));
                if (at > gap - half) { a = gap + 0.62f + Spare * 2f; gap = float.MaxValue; continue; }
                // With one of them gone there is room for a ship between its neighbours.
                a += Mathf.Max(m.Wide + Random.Range(0.03f, 0.1f), (m.Wide + 0.52f) * 0.5f + Random.Range(0f, 0.03f)) * slant;
                float wall = Wall(at, turn);
                if (needs ? wall <= 0f : !Rooted(sky, at)) continue;
                Vector3 on = Forge.Polar(at, Tunnel.RingRadius) - Forge.Polar(turn, Tunnel.RingRadius);
                on += Forge.Polar(turn, Random.Range(0f, 1.5f));          // no two reach in as far
                on.z = (limbs.Count % 2 == 0 ? 1f : -1f) * Random.Range(0.4f, 4.8f);
                var l = new Limb { I = limbs.Count, Angle = Tunnel.Wrap(at), Turn = turn, Wall = wall, At = on, Model = m, Flip = !Kind.Faced && Random.value < 0.5f, Phase = Random.value * 6.28f };
                l.Parts = new Part[m.Parts.Count];
                for (int i = 0; i < l.Parts.Length; i++)
                {
                    var p = l.Parts[i] = new Part { Of = l, I = i, Shape = m.Parts[i], Hp = m.Parts[i].Hp };
                    Stands(p);
                }
                limbs.Add(l);
            }
            // The later a limb is in the list the sooner it is left out: the ends go first.
            if (first == 0) limbs.Sort((x, y) => Mathf.Abs(Tunnel.Delta(mid, x.Angle)).CompareTo(Mathf.Abs(Tunnel.Delta(mid, y.Angle))));
            for (int i = 0; i < limbs.Count; i++) limbs[i].I = i;
        }

        /// <summary>Which bins of the ring this part stands in, from the prints of its own mesh.</summary>
        static void Stands(Part p)
        {
            float c = Mathf.Cos(p.Of.Turn), s = Mathf.Sin(p.Of.Turn);
            foreach (Vector2 q in p.Shape.Prints)
            {
                float y = p.Of.Flip ? -q.y : q.y;
                var at = new Vector2(p.Of.At.x + q.x * c - y * s, p.Of.At.y + q.x * s + y * c);
                float r = at.magnitude;
                if (r < BandIn || r > BandOut) continue;
                float a = Mathf.Atan2(at.y, at.x);
                for (int k = -1; k <= 1; k++) Mark(ref p.Lo, ref p.Hi, BinOf(a + k * Spare));
            }
        }

        void Remask()
        {
            lo = hi = 0UL;
            foreach (Limb l in limbs) foreach (Part p in l.Parts) if (!p.Gone) { lo |= p.Lo; hi |= p.Hi; }
        }

        float Share() { int n = 0; for (int i = 0; i < Bins; i++) if (Has(lo, hi, i)) n++; return n / (float)Bins; }

        float Widest(out float mid)
        {
            int best = 0, end = 0, run = 0;
            for (int i = 0; i < Bins * 2; i++)
            {
                run = Has(lo, hi, i) ? 0 : run + 1;
                if (run > best) { best = run; end = i; }
            }
            best = Mathf.Min(best, Bins);
            mid = (end + 1 - best * 0.5f) * Bin;
            return best * Bin;
        }

        /// <summary>A few parts a frame, while the haze still hides it.</summary>
        IEnumerator<bool> Raise(Lie lie, OutcropSky sky, float about, float cover)
        {
            // The place is not there yet so far out: wait for it, then feel all round for the walls.
            Props p0 = Railscape.I != null ? Railscape.I.Dressing : null;
            while (Depth > 172f) yield return false;
            while (Depth > 132f && p0 != null && p0.Lends)
            {
                groundZ = Depth;
                if ((ground = p0.Lend(Depth, 6f)) != null) break;
                yield return false;
            }
            if (ground != null)
            {
                const int Ways = 32;
                var out_ = new float[Ways];
                int found = 0;
                for (int i = 0; i < Ways; i++)
                {
                    float a = i * Tunnel.TwoPi / Ways;
                    if ((out_[i] = Wall(a, Runs(Kind, sky, a))) > 0f) found++;
                    p0.Keep();
                    if (i % 4 == 3) yield return true;
                }
                needs = found >= 4 || sky != OutcropSky.Open;
                if (SelfTest.Active || Outcrops.Viewing) Debug.Log($"[StarGyre] outcrop: {Kind.Name}, {sky}, walls {found} ways of {Ways}, {string.Join(" ", System.Array.ConvertAll(out_, x => x.ToString("0")))}");
                if (found == 0 && needs) { limbs.Clear(); parts.Clear(); nowhere = true; yield break; }
                if (needs)
                {
                    // Turned to where it has most to stand on, the nearest such way to where it was wanted.
                    float best = float.MinValue, to = about;
                    for (int i = 0; i < Ways; i++)
                    {
                        float a = i * Tunnel.TwoPi / Ways, has = 0f;
                        for (int k = -4; k <= 4; k++) if (out_[(i + k + Ways) % Ways] > 0f) has += 1f - 0.012f * out_[(i + k + Ways) % Ways];
                        has -= 1.6f * Mathf.Abs(Tunnel.Delta(a, about));
                        if (has > best) { best = has; to = a; }
                    }
                    about = to;
                }
            }
            p0?.Keep();
            Lay(lie, sky, about, cover);
            ground = null;
            yield return true;
            Material[] coats = Kind.Coats;
            foreach (Limb l in limbs)
            {
                l.T = Smith.Node(transform, Kind.Name);
                Stand(l);
                foreach (Part p in l.Parts)
                {
                    var bits = p.Shape.Bits;
                    p.R = new MeshRenderer[bits.Count];
                    p.T = MeshKit.Child(l.T, p.Shape.Name, bits[0].M, coats[bits[0].Coat], p.Shape.Pivot, Vector3.zero).transform;
                    p.R[0] = p.T.GetComponent<MeshRenderer>();
                    parts[p.T] = p;
                    for (int i = 1; i < bits.Count; i++)
                    {
                        Transform t = MeshKit.Child(p.T, p.Shape.Name, bits[i].M, coats[bits[i].Coat], Vector3.zero, Vector3.zero).transform;
                        p.R[i] = t.GetComponent<MeshRenderer>();
                        parts[t] = p;
                    }
                    yield return true;
                }
                if (l.Wall > Growth.StemFrom + 3f)
                {
                    float length = l.Wall + 2.5f - Growth.StemFrom;
                    Mesh stem = Kind.Stem(length, l.I, out Material coat, out float stretch);
                    Transform t = MeshKit.Child(l.T, "Stem", stem, coat, new Vector3(Growth.StemFrom, 0f, 0f), new Vector3(l.I * 97f, 0f, 0f)).transform;
                    t.localScale = new Vector3(stretch, 1f, 1f);
                    yield return true;
                }
                Kind.Risen(this, l);
            }
            StarGyre.Solid.Again();
        }

        void Stand(Limb l, float lean = 0f)
        {
            Quaternion q = Forge.Turn(l.Turn * Mathf.Rad2Deg);
            // It sways about its root and slides along its own length.
            const float root = 20f;
            Quaternion sway = Forge.Turn(lean);
            Vector3 local = new Vector3(root + l.Draw, 0f, 0f) - sway * new Vector3(root, 0f, 0f);
            l.T.localPosition = l.At + q * local;
            l.T.localRotation = q * sway * (l.Flip ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.identity);
        }

        // ---------------------------------------------------------------- frame

        public override void Tick(float dt, Game game)
        {
            Fly(dt);
            if (Railscape.I != null && Depth > 0f) Railscape.I.Ease();       // a shot has to be able to reach it round the bends
            if (work != null)
            {
                watch.Restart();
                while (watch.Elapsed.TotalMilliseconds < 1.2)
                {
                    if (!work.MoveNext()) { work = null; break; }
                    if (!work.Current) break;            // it waits for the next frame
                }
                if (nowhere) Remove();
                return;
            }
            for (int i = dues.Count - 1; i >= 0; i--)
            {
                Due d = dues[i];
                d.At -= dt;
                dues[i] = d;
                if (d.At > 0f) continue;
                dues.RemoveAt(i);
                Limb l = limbs[d.Limb];
                Part p = Neck(l);
                if (p == null || Depth < 4f) continue;
                l.Hops = d.Hops;
                Hurt(p, d.Damage, p.T.TransformPoint(p.Shape.Middle), game);
            }
            foreach (Limb l in limbs)
            {
                if (l.Cut) l.CutAge += dt;
                l.Draw = Mathf.Lerp(l.Draw, l.DrawTo, 1f - Mathf.Exp(-6f * dt));
                Stand(l, Kind.Sway > 0f ? Kind.Sway * Mathf.Sin(Time.time * Kind.Beat + l.Phase) : 0f);
                Kind.Live(this, l, dt, game);
            }
            Fall(dt);
            Blow(dt, game);
            if (!passed && Depth < -Reach * 0.5f)
            {
                passed = true;
                if (Broken > 0 && game.Player.Alive) { AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.9f); game.AddScore(300, game.Player.Position); }
            }
            if (Depth < Tunnel.CameraZ - 3f - Reach) Remove();
        }

        // ---------------------------------------------------------------- shots

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (work != null || b.z < Depth - Reach - 2f || a.z > Depth + Reach + 2f) return false;
            Vector3 back = a - (b - a).normalized * 1.5f;
            if (!StarGyre.Solid.Hit(back, b, out Vector3 at, out Vector3 normal, out Transform on)) return false;
            if (!parts.TryGetValue(on, out Part p)) return false;
            if (p.Gone) { Kind.Chips(this, at, 3); return true; }      // on its way down
            Kind.Chips(this, at + normal * 0.2f, damage >= 3 ? 7 : 4);
            StarGyre.Solid.Scorch(at, normal, on, damage >= 3 ? 1.9f : 0.9f);
            p.Of.Hops = 0;
            Hurt(p, damage, at, game);
            return true;
        }

        /// <summary>Damage to a part goes half on into what it grows from: the far end is the first a shot can reach.</summary>
        void Hurt(Part p, int damage, Vector3 at, Game game)
        {
            p.Hp -= damage;
            Part on = p.Shape.Parent >= 0 ? p.Of.Parts[p.Shape.Parent] : null;
            if (p.Hp <= 0 && !p.Shape.Holds) { Break(p, at, game); return; }
            if (on != null && !on.Shape.Holds && !on.Gone && on.Hp > 1) on.Hp -= Mathf.Max(1, damage / 2);
            Kind.Hurt(this, p, at);
        }

        /// <summary>The part that crosses the ring, if it still stands.</summary>
        internal static Part Neck(Limb l)
        {
            foreach (Part p in l.Parts) if (p.Shape.Neck && !p.Gone) return p;
            return null;
        }

        static bool HangsOn(Part p, int on)
        {
            for (int i = p.Shape.Parent; i >= 0; i = p.Of.Parts[i].Shape.Parent) if (i == on) return true;
            return false;
        }

        readonly List<Part> loose = new List<Part>();

        /// <summary>It goes, and all that hung on it.</summary>
        void Break(Part p, Vector3 at, Game game)
        {
            loose.Clear();
            loose.Add(p);
            foreach (Part q in p.Of.Parts) if (!q.Gone && q != p && HangsOn(q, p.I)) loose.Add(q);
            int worth = 0;
            foreach (Part q in loose) { q.Gone = true; worth += q.Shape.Neck ? 150 : 40; }
            Remask();
            game.AddScore(worth, at);
            if (p.Shape.Neck && !p.Of.Cut && Neck(p.Of) == null) { p.Of.Cut = true; Broken++; if (Broken == Kept) game.AddScore(1500, at); }
            Kind.Broke(this, p.Of, p, loose, at);
        }

        // ---------------------------------------------------------------- what a kind can do with a broken part

        Vector3 Drift => new Vector3(0f, 0f, -Rush);

        /// <summary>It flies to pieces where it is.</summary>
        internal void Shatter(Part p, float power, int most, float heat = 0f, float fuses = 0f)
        {
            Breakup.I.Wreck(p.T, p.T.TransformPoint(p.Shape.Middle), Drift, power, 1.3f, fuses, most, heat);
            foreach (MeshRenderer r in p.R) r.enabled = false;          // its lights too
        }

        /// <summary>It comes away whole, swinging about a place on the limb, and goes to pieces a moment later, long before it could reach
        /// the ship. Too near for that, and it goes to pieces at once.</summary>
        internal void Tumble(Part p, Vector3 vel, Vector3 axis, float spin, Vector3 pivot, float after)
        {
            if (Depth < 24f) { Shatter(p, 1.1f, p.Shape.Neck ? 9 : 5, Kind.Heat); return; }
            Vector3 at = transform.InverseTransformPoint(p.Of.T.TransformPoint(pivot));
            p.T.SetParent(transform, true);
            drops.Add(new Drop { P = p, Vel = vel, Axis = axis, Spin = spin, Pivot = at, Left = after });
        }

        void Fall(float dt)
        {
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                Drop d = drops[i];
                d.Left -= dt;
                d.Vel += new Vector3(0f, Kind.Weight * -17f * dt, 0f);
                Quaternion turn = Quaternion.AngleAxis(d.Spin * dt, d.Axis);
                d.P.T.localPosition = d.Pivot + turn * (d.P.T.localPosition - d.Pivot) + d.Vel * dt;
                d.P.T.localRotation = turn * d.P.T.localRotation;
                d.Pivot += d.Vel * dt;
                if (d.Left > 0f && Depth > 22f) continue;
                drops.RemoveAt(i);
                Shatter(d.P, 0.9f, d.P.Shape.Neck ? 8 : 4, Kind.Heat);
                DigDust.Puff(d.P.T.TransformPoint(d.P.Shape.Middle), Kind.Chip, 1.6f, 6, Rush);
            }
        }

        /// <summary>It runs on into the limb beside this one, that much later. Never more than a few in a row.</summary>
        internal void Onward(Limb l, float after, int damage, int most, int side = 0)
        {
            if (l.Hops >= most) return;
            for (int s = -1; s <= 1; s += 2)
            {
                if (side != 0 && s != side) continue;
                Limb best = null;
                float near = 0.62f;
                foreach (Limb k in limbs)
                {
                    if (k == l || k.Cut) continue;
                    float d = Tunnel.Delta(l.Angle, k.Angle) * s;
                    if (d > 0f && d < near) { near = d; best = k; }
                }
                if (best != null) dues.Add(new Due { Limb = best.I, At = after, Damage = damage, Hops = l.Hops + 1 });
            }
        }

        /// <summary>Which way round, +1 or -1, leads from this limb away from the widest way.</summary>
        internal int AwayFromWay(Limb l) { Widest(out float mid); return Tunnel.Delta(l.Angle, mid) > 0f ? -1 : 1; }

        /// <summary>From here it blows steam at the lane until it has gone by. It pushes the ship and does no more.</summary>
        internal void Vents(Transform on, Vector3 at, Vector3 way) => vents.Add(new Vent { On = on, At = at, Way = way, Left = 9f });

        void Blow(float dt, Game game)
        {
            if (vents.Count == 0) return;
            puffAt -= dt;
            bool puff = puffAt <= 0f;
            if (puff) puffAt = 0.05f;
            PlayerShip ship = game.Player;
            for (int i = 0; i < vents.Count; i++)
            {
                Vent v = vents[i];
                if (v.On == null) continue;
                Vector3 at = v.On.TransformPoint(v.At);
                if (puff && at.z > -8f && at.z < 110f) DigDust.Puff(at + v.On.TransformDirection(v.Way) * Random.Range(0.3f, 2.6f), Steam, Random.Range(0.9f, 1.5f), 0, Rush);
                if (Mathf.Abs(at.z) > 6f || !ship.Alive) continue;
                float d = Tunnel.Delta(Tunnel.AngleOf(at), ship.Angle);
                if (Mathf.Abs(d) > 0.55f) continue;
                // Towards the nearer way through, never into what still stands beside it.
                float lane = Nearest(ship.Angle, 0.3f), push = float.IsNaN(lane) ? 0f : Tunnel.Delta(ship.Angle, lane);
                if (Mathf.Abs(push) < 0.05f) push = d;
                ship.Drift((push < 0f ? -1f : 1f) * 1.3f * (1f - Mathf.Abs(d) / 0.55f), dt);
            }
        }
        static readonly Color Steam = new Color(0.72f, 0.75f, 0.78f);

        // ---------------------------------------------------------------- the autopilot (RSG-T88)

        public override bool Threatens(float angle, float within)
        {
            if (Depth < -Reach || Depth - Reach > Rush * within) return false;
            return Has(lo, hi, BinOf(angle));
        }

        bool Clear(int bin, int half)
        {
            for (int k = -half; k <= half; k++) if (Has(lo, hi, bin + k)) return false;
            return true;
        }

        /// <summary>The nearest angle with this much free on each side, or NaN.</summary>
        float Nearest(float angle, float half)
        {
            int n = Mathf.CeilToInt(half / Bin), at = BinOf(angle);
            for (int k = 0; k <= Bins / 2; k++)
            {
                if (Clear(at + k, n)) return angle + k * Bin;
                if (Clear(at - k, n)) return angle - k * Bin;
            }
            return float.NaN;
        }

        /// <summary>To the middle of the nearest way through, in steps the autopilot will take.</summary>
        public override float LaneAt(float angle)
        {
            if (Depth < -Reach * 0.6f || Depth - Reach > Rush * 2.1f) return float.NaN;
            float to = Nearest(angle, 0.27f);
            if (float.IsNaN(to)) return float.NaN;
            return Tunnel.Wrap(angle + Mathf.Clamp(Tunnel.Delta(angle, to), -1.2f, 1.2f));
        }
    }
}
