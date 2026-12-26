using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The kit the campaign's bosses are built from (RSG-T111). A boss made with it writes three things: Build (its shape,
    /// from the builders in KitBoss.Body.cs, with weak points put under a <see cref="Lock"/>), Round (one turn of its
    /// attack pattern, called again and again) and Die (one of the endings, or its own). The kit moves the body about the
    /// tunnel, works out what a shot meets on the way in, lights each weak point's lamps while it can be hurt, and sets
    /// its health from its stage so a plasma fight lasts as long as it should.
    /// Angles are the tunnel's; "out" is how far from the centre, 0 to 1 (1 is on the cone, in line with the ring).
    /// </summary>
    public abstract partial class KitBoss : Boss
    {
        /// <summary>The campaign stage it guards, 1 to 100. Set by <see cref="BossCatalog"/> before it is built.</summary>
        public int Stage { get; internal set; } = 1;

        Campaign.BossDesign design;
        /// <summary>Its page in the campaign script: name, body, signature, weak point and death.</summary>
        protected Campaign.BossDesign Design => design ??= Campaign.StageAt(Stage)?.boss ?? new Campaign.BossDesign { name = GetType().Name.ToUpperInvariant(), subtitle = "" };
        public override string Title => Design.name;
        public override string Subtitle => Design.subtitle;

        // ---------------------------------------------------------------- health

        const float PlasmaDamagePerSecond = 30f;

        /// <summary>Where in its stage's range of fight lengths this boss sits: 0 the shortest, 1 the longest.</summary>
        protected virtual float Grade => 0.5f;
        /// <summary>The share of the fight in which something is open and being hit. Lower it for a boss that is shut most of
        /// the time, until the self-test's "boss down in" time comes out near <see cref="PlasmaSeconds"/>.</summary>
        protected virtual float Uptime => 0.5f;
        /// <summary>Fixed, so a better gun is always quicker by the same measure (RSG-T98): the twin laser takes about a fifth
        /// longer than plasma, the single laser not quite twice as long.</summary>
        protected sealed override float Toughness => 1.8f;

        /// <summary>How long a plasma fight should last: 25 to 45 seconds at stage 1, rising to 40 to 75 at stage 100.</summary>
        public static float PlasmaSeconds(int stage, float grade)
        {
            float t = Mathf.Clamp01((stage - 1) / 99f);
            return Mathf.Lerp(Mathf.Lerp(25f, 40f, t), Mathf.Lerp(45f, 75f, t), grade);
        }

        /// <summary>Health given in Build counts only as shares of the whole; the whole comes from the stage.</summary>
        protected sealed override void SetBudget()
        {
            _ = Body;       // Build may never have asked for it, and without it nothing stops a shot or shows the core
            float total = Core != null ? Core.Max : 0f;
            foreach (Part p in Parts) if (p.Form != 2) total += p.Max;
            if (total <= 0f) return;
            // One with a second form has less in each, and more in the two together (RSG-T313).
            float whole = PlasmaDamagePerSecond * PlasmaSeconds(Stage, Grade) * (HasSecond ? 0.7f : 1f) / Toughness, scale = whole * Uptime / total;
            if (HasSecond)
            {
                float later = SecondCore;
                foreach (Part p in Parts) if (p.Form == 2) later += p.Max;
                float to = whole * SecondUptime / Mathf.Max(1f, later);
                foreach (Part p in Parts) if (p.Form == 2) p.Max = Mathf.Max(1, Mathf.RoundToInt(p.Max * to / scale));
                secondCore = SecondCore * to;
            }
            foreach (Part p in Parts) p.Max = Mathf.Max(1, Mathf.RoundToInt(p.Max * scale));
            if (Core != null) Core.Max = Mathf.Max(1, Mathf.RoundToInt(Core.Max * scale));
        }

        /// <summary>The share of a weak point's health one successful trick should take, when the trick comes round this often
        /// (for the thrown-back orb, whose damage is by the blow and not by the gun).</summary>
        protected float ShareFor(float secondsBetween) => Mathf.Clamp(secondsBetween / PlasmaSeconds(Stage, Grade), 0.04f, 0.5f);

        // ---------------------------------------------------------------- the fight

        /// <summary>One turn of its pattern; the kit starts it again when it ends. Look at <see cref="Halved"/> for what changes.</summary>
        protected abstract IEnumerator Round();

        /// <summary>True from the moment it is down to half its health.</summary>
        protected bool Halved { get; private set; }
        /// <summary>Once, on the hit that takes it to half: lights, armour, spin. Its attack carries on.</summary>
        protected virtual void OnHalved() { }
        /// <summary>Once, when the round it was halved in is over: the change that has to be watched.</summary>
        protected virtual IEnumerator HalfTime() { yield break; }

        protected sealed override IEnumerator Fight()
        {
            bool turned = false;
            while (true)
            {
                while (Held) yield return null;
                yield return Round();
                if (Halved && !turned) { turned = true; yield return HalfTime(); }
                yield return null;      // a round that does nothing must not hang the game
            }
        }

        /// <summary>Per-frame posing, in place of Animate (which the kit uses).</summary>
        protected virtual void Pose(float dt) { }

        protected sealed override void Animate(float dt)
        {
            if (State == St.Fight && !Turning && !Halved && Health01 <= 0.5f) { Halved = true; if (Form == 1) OnHalved(); else OnSecondHalved(); }
            if (hull != null && HullTurns) hull.localRotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg);
            foreach (Piece c in pieces) PlacePiece(c);
            if (State == St.Dying) foreach (Part p in Parts) if (p.T != null) p.T.rotation = transform.rotation * p.T.rotation;
            for (int i = 0; i < locks.Count; i++) if (Form == 1 || !locks[i].Parts.TrueForAll(p => p.Form == 1)) locks[i].Tick(dt, this);      // a finished sequence may put a new lock on
            Pose(dt);
            TickBones(dt);
            foreach (Part p in Parts) Relight(p);
            if (Core != null) Relight(Core);
            if (Form == 2 || HasSecond) PoseSecond(dt);
            foreach (Part p in Parts) planes[p] = PlaneOf(p);
            foreach (Piece c in pieces) c.LastPlane = PlaneOf(c);
        }

        // ---------------------------------------------------------------- where it is

        /// <summary>A solid lump of the boss: the body itself, or something that splits off it.</summary>
        protected sealed class Piece
        {
            public string Name;
            public Transform T;
            /// <summary>Round the body's centre: angle, distance (as "out") and depth against the body's.</summary>
            public float Angle, Out, Z;
            public float RestAngle, RestOut;
            public float Radius;
            /// <summary>Stops shots and kills on touch. Off, only the weak points on it are there to be hit.</summary>
            public bool Solid = true;
            internal float LastPlane = float.MinValue;
            internal Transform Rides;       // the limb it is part of, if any (Ride)
        }

        Transform hull;
        /// <summary>The node to build the body on. It turns with Spin, as the weak points round it do.</summary>
        protected Transform Hull => hull != null ? hull : hull = NewNode("Hull");
        protected virtual bool HullTurns => true;

        readonly List<Piece> pieces = new List<Piece>();
        readonly Dictionary<Part, Piece> mounts = new Dictionary<Part, Piece>();
        readonly Dictionary<Part, float> planes = new Dictionary<Part, float>();
        Piece body;

        /// <summary>The main body; its Radius (across the tunnel, in world units) is what blocks shots and rams.</summary>
        protected Piece Body
        {
            get
            {
                if (body == null) { body = new Piece { Name = "Body", Radius = Tunnel.ConeRadius(Z) * 0.85f }; pieces.Add(body); }
                return body;
            }
        }

        /// <summary>Where the body is across the tunnel: 0 out is dead centre, where every boss starts.</summary>
        protected float BodyAngle, BodyOut;
        /// <summary>Half its thickness along the tunnel when it comes through the ring.</summary>
        protected virtual float BodyDepth => 1.4f;

        protected override Vector3 BodyPos => Tunnel.Point(BodyAngle, CurrentZ, BodyOut) + fallen;

        /// <summary>A lump that can come away from the body (see Split). Build it round its own transform's origin.</summary>
        protected Piece AddPiece(string name, float angle, float outward, float radius)
        {
            _ = Body;
            var c = new Piece { Name = name, T = NewNode(name), Angle = angle, RestAngle = angle, Out = outward, RestOut = outward, Radius = radius };
            pieces.Add(c);
            return c;
        }

        /// <summary>Hang a weak point on a piece: from now on its angle and distance are measured from the piece's middle.</summary>
        protected void Mount(Part p, Piece on) => mounts[p] = on;

        Vector3 PiecePos(Piece c)
        {
            Vector3 at = BodyPos;
            if (c == body) return at;
            if (c.Rides != null) return c.Rides.position;
            float a = c.Angle + Spin, r = Tunnel.ConeRadius(CurrentZ) * c.Out;
            return at + transform.TransformVector(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, c.Z));   // an ending may tip or shrink it all
        }

        void PlacePiece(Piece c)
        {
            if (c.T == null || c.Rides != null) return;
            c.T.position = PiecePos(c);
            c.T.localRotation = Quaternion.Euler(0f, 0f, (Spin + c.Angle - c.RestAngle) * Mathf.Rad2Deg);
        }

        protected override Vector3 PartPos(Part p)
        {
            if (riders.TryGetValue(p, out Transform limb) && limb != null) return limb.position;
            Vector3 at = mounts.TryGetValue(p, out Piece on) ? PiecePos(on) : BodyPos;
            float a = p.WorldAngle(Spin), r = Tunnel.ConeRadius(at.z + p.ZOffset) * p.RadiusScale;
            return at + transform.TransformVector(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, p.ZOffset));
        }

        /// <summary>The angle to shoot a weak point from, wherever the body has carried it.</summary>
        protected float AimAt(Part p) => p == Core ? Tunnel.AngleOf(BodyPos) : Tunnel.AngleOf(PartPos(p));

        // ---------------------------------------------------------------- what a shot meets

        const float ShotMargin = 1.5f;      // shots stop this far short of a thing's middle, as with the older bosses

        float PlaneOf(Part p) => PartPos(p).z - ShotMargin;
        float PlaneOf(Piece c) => PiecePos(c).z - ShotMargin;

        /// <summary>Did the shot pass this depth, allowing for the depth itself having moved since the last frame?</summary>
        static bool Crossed(float prevZ, float z, float was, float now) => prevZ < Mathf.Max(was, now) && z >= now;

        /// <summary>Is a lump this big, there, in the way of a shot from this angle?</summary>
        static bool Covers(Vector3 at, float radius, float angle)
        {
            float d = new Vector2(at.x, at.y).magnitude;
            return d <= radius || Mathf.Abs(Tunnel.Delta(Tunnel.AngleOf(at), angle)) < Mathf.Asin(radius / d);
        }

        /// <summary>
        /// Every weak point and lump has its own depth and its own place across the tunnel; the shot stops at the nearest. Where a lit one lies
        /// ahead nothing else on the boss stops it (RSG-T338), but for armour with an opening in it: that is shot through where it is open (Barred).
        /// </summary>
        public sealed override bool SweepShot(float angle, float prevZ, float z, int damage)
        {
            if (State == St.Done) return false;
            if (Lure(angle, prevZ, out Vector3 spot, out float into, out Part bright))
            {
                if (z < into) return false;
                if (bright == null) { Deflect(new Vector3(spot.x, spot.y, into)); return true; }
                Damage(bright, damage, new Vector3(spot.x, spot.y, into));
                return true;
            }
            Part hit = null;
            Piece struck = null;
            float at = float.MaxValue, off = float.MaxValue;
            foreach (Part p in Parts)
            {
                if (!p.Alive || !p.Targetable) continue;
                float plane = PlaneOf(p), d = Mathf.Abs(Tunnel.Delta(AimAt(p), angle));
                if (d >= p.Half || !Crossed(prevZ, z, planes.TryGetValue(p, out float was) ? was : plane, plane)) continue;
                if (plane > at + 0.5f || (plane > at - 0.5f && d >= off)) continue;
                hit = p; at = plane; off = d;
            }
            foreach (Piece c in pieces)
            {
                if (!c.Solid) continue;
                float plane = PlaneOf(c);
                if (!Crossed(prevZ, z, c.LastPlane, plane) || !Covers(PiecePos(c), c.Radius, angle)) continue;
                if (plane >= at - (struck == null ? 2f : 0f)) continue;
                struck = c; at = plane;
            }
            if (hit == null && struck == null) return false;
            Vector3 where = Tunnel.Point(angle, at);
            if (State != St.Fight || Turning) { Effects.I.Sparks(where, Color.white, 2); return true; }
            Deflect(where);
            return true;
        }

        /// <summary>The nearest lit weak point before a shot from this angle, or the core when that is lit: it takes one from all round.</summary>
        private protected override bool Lure(float angle, float from, out Vector3 at, out float plane, out Part to)
        {
            at = Vector3.zero; plane = float.MaxValue; to = null;
            if (State != St.Fight || Turning) return false;
            float off = float.MaxValue;
            foreach (Part p in Parts)
            {
                if (!Open(p)) continue;
                float d = Mathf.Abs(Tunnel.Delta(AimAt(p), angle)), z = PlaneOf(p);
                if (d >= p.Half || from >= Mathf.Max(z, planes.TryGetValue(p, out float was) ? was : z) || z > plane + 0.5f || (z > plane - 0.5f && d >= off)) continue;
                to = p; at = PartPos(p); plane = z; off = d;
            }
            if (Core != null && Open(Core) && Covers(PiecePos(body), body.Radius + 2f, angle) && from < Mathf.Max(PlaneOf(body), body.LastPlane) && PlaneOf(body) < plane - (to == null ? 0f : 2f))
            {
                to = Core; at = SpotOf(Core); plane = PlaneOf(body);
                if (Barred(angle, from, out Vector3 armour)) { to = null; at = armour; plane = armour.z; return true; }
            }
            return to != null;
        }

        /// <summary>Does armour stand between the core and a shot from this angle that has come as far as this, and where does the shot strike it? For
        /// bosses whose core lies behind a ring with a gap: through the open side shots go in, on the plates they stop.</summary>
        private protected virtual bool Barred(float angle, float from, out Vector3 at) { at = default; return false; }

        /// <summary>A shot rings off armour.</summary>
        protected static void Deflect(Vector3 at)
        {
            Effects.I.Sparks(at, new Color(0.7f, 0.8f, 1f), 2);
            AudioHub.I.Play(Sfx.Ping, 0.25f);
        }

        /// <summary>Hurt a weak point by something other than a shot, by a share of its full health: its own orb come back, its
        /// own beam. Nothing happens outside the fight.</summary>
        protected void Strike(Part p, float share)
        {
            if (State != St.Fight || Turning || p == null || !p.Alive) return;
            Vector3 at = p == Core ? CentrePos : PartPos(p);
            Effects.I.Burst(at, p.Color, 1.6f, 14);
            Juice.I.Shake(0.3f);
            Damage(p, Mathf.Max(1, Mathf.CeilToInt(p.Max * share)), at);
        }

        // ---------------------------------------------------------------- the self-test's autopilot

        /// <summary>Where to stand to hurt it now, and whether to roll to get there; false when nowhere in particular is best.</summary>
        public bool Aim(float from, out float angle, out bool roll)
        {
            angle = from; roll = false;
            if (State != St.Fight || Turning) return false;
            float best = float.MaxValue;
            foreach (Part p in Parts) if (p.Alive && p.Targetable) Consider(p, from, ref best, ref angle, ref roll);
            if (best == float.MaxValue && CoreOpen && Core != null && Core.Alive && (LockOf(Core) != null || BodyOut > 0.05f)) Consider(Core, from, ref best, ref angle, ref roll);
            return best < float.MaxValue;
        }

        void Consider(Part p, float from, ref float best, ref float angle, ref bool roll)
        {
            Lock l = LockOf(p);
            bool wantsRoll = false;
            float a = l == null ? AimAt(p) : l.StandAt(p, this, ref wantsRoll);
            if (float.IsNaN(a)) return;
            float d = Mathf.Abs(Tunnel.Delta(from, a));
            if (d >= best) return;
            best = d; angle = a; roll = wantsRoll;
        }
    }
}
