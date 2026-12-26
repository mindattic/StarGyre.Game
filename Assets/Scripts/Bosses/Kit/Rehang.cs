using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    // What the second forms of the bosses of acts 4 to 7 share (RSG-T313): carrying pieces to new places, laying a limb along a curve, and a
    // limb's blow on the ring.

    /// <summary>
    /// Takes a boss to pieces and hangs them somewhere else, each on its own clock (RSG-T313): a piece swings out of the way of the rest, runs a little
    /// past its new seat and settles into it. A joint keeps its springs: what is moved is where it rests.
    /// </summary>
    sealed class Rehang
    {
        sealed class Move
        {
            public Transform T, On;
            public Skeleton.Hinge Hinge;
            public Skeleton.Float Float;
            public Vector3 A, B, Swing, SizeA, SizeB;
            public Quaternion TurnA, TurnB;
            public float Start, Length;
            public Action Landed;
            public bool Begun, Done;
        }
        struct Cue { public float When; public Action What; }

        readonly List<Move> moves = new List<Move>();
        readonly List<Cue> cues = new List<Cue>();
        float t;
        public float Ends { get; private set; }

        /// <summary>From where it is then to a place on another node. swing: how far aside it goes half way, in that node's space.</summary>
        public Rehang Take(Transform piece, Transform on, Vector3 at, Quaternion turn, float start, float length, Vector3 swing = default, float size = 1f, Action landed = null)
        {
            moves.Add(new Move { T = piece, On = on, B = at, TurnB = turn, SizeB = Vector3.one * size, Start = start, Length = Mathf.Max(0.05f, length), Swing = swing, Landed = landed });
            Ends = Mathf.Max(Ends, start + length);
            return this;
        }

        public Rehang Take(Skeleton.Hinge joint, Transform on, Vector3 at, Quaternion turn, float start, float length, Vector3 swing = default, Action landed = null)
        {
            Take(joint.T, on, at, turn, start, length, swing, 1f, landed);
            moves[moves.Count - 1].Hinge = joint;
            return this;
        }

        public Rehang Take(Skeleton.Float joint, Vector3 at, Quaternion turn, float start, float length, Vector3 swing = default)
        {
            Take(joint.T, joint.T.parent, at, turn, start, length, swing);
            moves[moves.Count - 1].Float = joint;
            return this;
        }

        /// <summary>What was built small and hidden in its socket comes out of it.</summary>
        public Rehang Grow(Transform piece, float start, float length, float size = 1f)
            => At(start, () => { piece.localScale = Vector3.one * 0.02f; piece.gameObject.SetActive(true); }).Take(piece, piece.parent, piece.localPosition, piece.localRotation, start, length, default, size);

        public Rehang At(float when, Action what) { cues.Add(new Cue { When = when, What = what }); Ends = Mathf.Max(Ends, when); return this; }

        /// <summary>Slow to start, a little past, and back.</summary>
        static float Ease(float u) => u < 0.78f ? 1.045f * Tunnel.EaseInOut(u / 0.78f) : 1.045f - 0.045f * Tunnel.EaseInOut((u - 0.78f) / 0.22f);

        public void Tick(float dt)
        {
            t += dt;
            for (int i = 0; i < cues.Count; i++)
                if (cues[i].When <= t) { Action what = cues[i].What; cues.RemoveAt(i--); what(); }
            foreach (Move m in moves)
            {
                if (m.Done || t < m.Start || m.T == null) continue;
                if (!m.Begun)
                {
                    m.Begun = true;
                    m.T.SetParent(m.On, true);
                    m.SizeA = m.T.localScale;
                    m.A = m.T.localPosition; m.TurnA = m.T.localRotation;
                    if (m.Hinge != null) m.TurnA *= Quaternion.Inverse(Quaternion.AngleAxis(m.Hinge.Angle, m.Hinge.Axis));
                    if (m.Float != null) { m.A = m.Float.RestAt; m.TurnA = m.Float.Rest; }
                }
                float u = Mathf.Clamp01((t - m.Start) / m.Length), e = Ease(u);
                Vector3 at = Vector3.LerpUnclamped(m.A, m.B, e) + m.Swing * Mathf.Sin(Mathf.PI * Tunnel.EaseInOut(u));
                Quaternion turn = Quaternion.SlerpUnclamped(m.TurnA, m.TurnB, e);
                if (m.Float != null) { m.Float.RestAt = at; m.Float.Rest = turn; }
                else
                {
                    m.T.localPosition = at;
                    if (m.Hinge != null) { m.Hinge.Rest = turn; m.T.localRotation = turn * Quaternion.AngleAxis(m.Hinge.Angle, m.Hinge.Axis); }
                    else m.T.localRotation = turn;
                }
                m.T.localScale = Vector3.LerpUnclamped(m.SizeA, m.SizeB, e);
                if (u < 1f) continue;
                m.Done = true;
                m.Landed?.Invoke();
            }
        }

        /// <summary>All of it, with something else done each frame beside it, told the time.</summary>
        public IEnumerator Run(Action<float> beside = null)
        {
            while (t < Ends + 0.02f)
            {
                Tick(Time.deltaTime);
                beside?.Invoke(t);
                yield return null;
            }
        }

        /// <summary>A piece goes home hard: sparks, a knock, and the picture jumps.</summary>
        public static void Clang(Vector3 at, Color c, float weight = 0.5f)
        {
            Effects.I.Sparks(at, c, 4 + Mathf.RoundToInt(weight * 6f));
            Vfx.I.Burn(at, 0.8f + weight, 0.5f);
            AudioHub.I.Play(weight > 0.6f ? Sfx.Boom : Sfx.Hit, 0.4f + 0.4f * weight, 0.75f - 0.3f * weight);
            Juice.I.Shake(0.1f + 0.25f * weight);
        }

        static readonly Vector3[] walk = new Vector3[33];

        /// <summary>
        /// Lay links, each hung on the last along its +z, on a curve from where the first is, by b and c, to d: a limb that has to be exactly
        /// where its blow is. Call it after the skeleton has had its turn; how says how much of the skeleton's own pose is taken over.
        /// </summary>
        public static void Lay(Transform[] links, float last, Vector3 b, Vector3 c, Vector3 d, Vector3 back, float how = 1f)
        {
            if (how <= 0f || links.Length == 0 || links[0] == null) return;
            Vector3 a = links[0].position;
            for (int i = 0; i < walk.Length; i++)
            {
                float u = i / (walk.Length - 1f), v = 1f - u;
                walk[i] = a * (v * v * v) + b * (3f * v * v * u) + c * (3f * v * u * u) + d * (u * u * u);
            }
            int seg = 0;
            float along = 0f;       // how far into this stretch of the curve
            Vector3 Step(float far)
            {
                while (seg < walk.Length - 2)
                {
                    float left = (walk[seg + 1] - walk[seg]).magnitude - along;
                    if (far <= left) break;
                    far -= left; seg++; along = 0f;
                }
                along += far;
                return walk[seg] + (walk[seg + 1] - walk[seg]).normalized * along;
            }
            Vector3 at = a;
            for (int i = 0; i < links.Length; i++)
            {
                if (links[i] == null) return;
                float far = i + 1 < links.Length && links[i + 1] != null && links[i + 1].parent == links[i] ? (links[i + 1].position - links[i].position).magnitude : last;
                Vector3 to = Step(far), way = to - at;
                if (way.sqrMagnitude > 0.00001f) links[i].rotation = Quaternion.Slerp(links[i].rotation, Quaternion.LookRotation(way, back), how);
                at = to;
            }
        }
    }

    /// <summary>
    /// A blow on the ring by some limb of a boss's own (RSG-T313): the stretch is marked, the limb comes down across it from outside to near the middle,
    /// and may drag along. The boss lays the limb where this says, so what is marked, what kills and what is seen are the same place.
    /// It is called off when the boss stops fighting.
    /// </summary>
    public sealed class LimbBlow : Standing
    {
        float from, sweep, side, inner, outer, pause, fall;
        Boss boss;
        int form;
        bool off;
        MeshRenderer mark;

        /// <summary>side: half its width in metres. pause: how long it lies where it fell before it drags. fall: how long it takes to come down.</summary>
        public static LimbBlow Create(Transform parent, Boss boss, float from, float sweep, float side, float warn, float hold, float inner = 4.6f, float outer = 12.5f, float pause = 0.25f, float fall = 0.4f)
        {
            // Never quicker than the ship can keep ahead of.
            hold = Mathf.Max(hold, pause + 0.1f + Mathf.Abs(sweep) * 1.5f / 3.4f);
            LimbBlow h = New<LimbBlow>(parent, "Blow", Mathf.Max(warn, 0.95f), hold, true);
            h.boss = boss; h.form = boss.Form; h.from = from; h.sweep = sweep; h.side = side; h.inner = inner; h.outer = outer; h.pause = pause; h.fall = fall;
            // One that goes most of the way round shows where it lands, not the whole ring.
            float shown = Mathf.Abs(sweep) > 3f ? Mathf.Sign(sweep) * 0.7f : sweep;
            h.mark = Mark(h.transform, from + shown * 0.5f, Mathf.Abs(shown) * 0.5f + side / Tunnel.RingRadius);
            return h;
        }

        float AngleAt(float at) => from + sweep * Tunnel.EaseInOut((at - WarnTime - pause) / Mathf.Max(0.1f, Hold - pause - 0.1f));
        /// <summary>The angle the limb should lie at now, this far ahead for the time it takes to follow.</summary>
        public float Angle(float ahead = 0f) => AngleAt(Age + ahead);
        /// <summary>0 while it hangs over the ring, 1 when it lies across it, and back to 0 as it is taken up.</summary>
        public float Down
        {
            get
            {
                if (Age >= LiveTo || off) return 1f - Tunnel.EaseInOut(Left01);
                float u = Mathf.Clamp01((Age - WarnTime + fall) / fall);
                return u * u;
            }
        }
        /// <summary>0 to 1 as it is raised to strike.</summary>
        public float Raised => Tunnel.EaseInOut(Age / Mathf.Max(0.1f, WarnTime - fall));
        public bool Struck => !off && Age >= WarnTime;
        public bool Over => off || Age >= LiveTo;

        public void LetGo()
        {
            if (off || Age >= LiveTo) return;
            off = true;
            WarnTime = Mathf.Min(WarnTime, Age);
            Hold = Age - WarnTime;
        }

        public override void Tick(float dt, Game game)
        {
            if (boss == null || boss.State != Boss.St.Fight || boss.Form != form) LetGo();
            base.Tick(dt, game);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            p *= Tunnel.RingRadius; hull *= Tunnel.RingRadius;
            float a = AngleAt(at), c = Mathf.Cos(a), n = Mathf.Sin(a), x = p.x * c + p.y * n, y = p.y * c - p.x * n;
            return x > inner - hull && x < outer && Mathf.Abs(y) < side + hull;
        }

        protected override void Draw(float dt) => mark.enabled = !off && Age < WarnTime && Blink;
        protected override void OnStrike() { if (off) return; AudioHub.I.Play(Sfx.BigBoom, 0.55f, 0.8f); Juice.I.Shake(0.3f); }
    }

    /// <summary>One long limb of links and the blow it is giving (RSG-T313): it is taken out of its idling pose, held over the marked place, brought down with
    /// the blow and given back. Tick it after the skeleton, every frame.</summary>
    sealed class Striker
    {
        public readonly Transform[] Links;
        public LimbBlow Blow;
        /// <summary>Where the tip lies when it is down, how far out its elbow is, and how deep the elbow stays.</summary>
        public float TipIn = 6.6f, Elbow = 12.5f, Deep = 5f, TipZ = -0.4f;
        readonly float last;
        float how;
        Vector3 b, c, d;

        public Striker(Transform[] links, float last) { Links = links; this.last = last; }
        public bool Free => Blow == null || Blow.Dead || Blow.Over;
        public float Held => how;

        public void Tick(float dt, Vector3 back)
        {
            if (Blow != null && !Blow.Dead)
            {
                float a = Blow.Angle(0.02f), down = Blow.Down;
                Vector3 root = Links[0].position;
                b = Vector3.Lerp(root, Forge.Polar(a, Elbow * 0.75f, root.z), 0.55f) + Vector3.back * 1.5f;
                c = Forge.Polar(a, Elbow, Mathf.Lerp(Deep + 3f, Deep * 0.55f, down));
                d = Forge.Polar(a, Mathf.Lerp(Elbow + 0.5f, TipIn, down), Mathf.Lerp(Deep * 0.8f, TipZ, down));
                how = Blow.Over ? Mathf.MoveTowards(how, 0f, dt * 1.6f) : Mathf.Max(how, Blow.Raised);
            }
            else how = Mathf.MoveTowards(how, 0f, dt * 1.6f);
            Rehang.Lay(Links, last, b, c, d, back, Tunnel.EaseInOut(how));
        }
    }

    public abstract partial class KitBoss
    {
        /// <summary>Open whenever the boss says so (RSG-T313); the autopilot stands where it is told, or stays where it is.</summary>
        protected sealed class When : Lock
        {
            readonly Func<Part, bool> open;
            readonly Func<Part, float> stand;
            public When(Func<Part, bool> open, Func<Part, float> stand = null) { this.open = open; this.stand = stand; }
            public override bool Open(Part p) => open(p);
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => !open(p) ? float.NaN : stand != null ? stand(p) : p == boss.Core && boss.BodyOut < 0.05f ? boss.G.Player.Angle : boss.AimAt(p);
        }

        /// <summary>Something eased from 0 to 1 over a time.</summary>
        protected static IEnumerator Over(float seconds, Action<float> each)
        {
            for (float t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.01f, seconds));
                each(Tunnel.EaseInOut(t));
                yield return null;
            }
        }

        /// <summary>One limb's blow on the ring, in play.</summary>
        protected LimbBlow Blow(float from, float sweep, float side, float warn, float hold, float inner = 5.6f, float outer = 12.5f, float pause = 0.25f)
        {
            LimbBlow b = LimbBlow.Create(G.HazardRoot, this, from, sweep, side, warn, hold, inner, outer, pause);
            G.AddHazard(b);
            return b;
        }

        /// <summary>Show or hide what only one form has.</summary>
        protected static void Show(Transform t, bool on) { if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
    }
}
