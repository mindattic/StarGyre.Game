using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>An enemy that belongs to the place (RSG-T250): it is there, out of sight, when its wave starts, and never flies in with the others.</summary>
    public interface ILurk { }

    /// <summary>Attacks that come from the walls, the ground, the wreckage and the fog.</summary>
    public abstract class LairStyle : AttackStyle
    {
        readonly List<RingMark> marks = new List<RingMark>();
        bool begun;

        /// <summary>True once, if it started where it lurks and not from a flight in with the wave.</summary>
        protected bool Fresh()
        {
            bool yes = !begun && Life < 0.35f;
            begun = true;
            return yes;
        }

        /// <summary>A line of its own, made again if something cleared the last one away.</summary>
        protected LiveLine Ask(ref LiveLine line, Color color, int points = 2)
        {
            if (line == null || line.Dead) line = Line(color, points);
            return line;
        }

        /// <summary>The same for a mark on the ring.</summary>
        protected RingMark Ask(ref RingMark mark)
        {
            if (mark == null || mark.Dead) marks.Add(mark = RingMark.Create(G, E));
            return mark;
        }

        protected static void Off(LiveLine line) { if (line != null && !line.Dead) line.Off(); }
        protected static void Off(RingMark mark) { if (mark != null && !mark.Dead) mark.Off(); }

        /// <summary>So far from the middle, whatever the depth.</summary>
        protected void Stand(float radius) => S = radius / Mathf.Max(0.5f, Tunnel.ConeRadius(Z));

        protected override void Ended()
        {
            foreach (RingMark m in marks) if (m != null && !m.Dead) m.Remove();
            marks.Clear();
        }
    }

    /// <summary>Hazard stripes along a stretch of the ring where something is about to pass. Harmless itself; it goes with its owner.</summary>
    public sealed class RingMark : Hazard
    {
        const int Cells = 20;
        const float HalfShip = 0.16f;       // radians the drawn hull takes up to each side

        static readonly int[] faces = Faces();
        readonly Vector3[] corners = new Vector3[(Cells + 1) * 2];
        Enemy owner;
        Mesh mesh;
        MeshRenderer shown;
        float from, to;
        bool on, laid;

        internal static RingMark Create(Game g, Enemy owner)
        {
            var m = new GameObject("Ring mark").AddComponent<RingMark>();
            m.transform.SetParent(g.HazardRoot, false);
            m.owner = owner;
            m.mesh = new Mesh { name = "ring mark" };
            m.mesh.MarkDynamic();
            m.shown = MeshKit.Child(m.transform, "Mark", m.mesh, Signals.Marking, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            m.shown.enabled = false;
            g.AddHazard(m);
            return m;
        }

        static int[] Faces()
        {
            var t = new int[Cells * 6];
            for (int i = 0, n = 0; i < Cells; i++)
            {
                int a = i * 2;
                t[n++] = a; t[n++] = a + 3; t[n++] = a + 1;
                t[n++] = a; t[n++] = a + 2; t[n++] = a + 3;
            }
            return t;
        }

        /// <summary>Mark the ring between two angles: k 0 to 1, how soon. The band widens as it comes, and blinks near the end.</summary>
        public void Show(float a, float b, float k)
        {
            from = Mathf.Min(a, b);
            to = Mathf.Max(a, b);
            float half = Mathf.Lerp(0.12f, 0.42f, k);
            for (int i = 0; i <= Cells; i++)
            {
                float at = Mathf.Lerp(from, to, i / (float)Cells);
                var way = new Vector3(Mathf.Cos(at), Mathf.Sin(at), 0f);
                corners[i * 2] = way * (Tunnel.RingRadius - half);
                corners[i * 2 + 1] = way * (Tunnel.RingRadius + half);
            }
            mesh.vertices = corners;
            if (!laid) { laid = true; mesh.triangles = faces; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f); }
            shown.enabled = to - from > 0.005f && (k < 0.65f || Mathf.Repeat(Time.time * 9f, 1f) > 0.3f);
            on = true;
        }

        public void Off() { on = false; shown.enabled = false; }

        public override void Tick(float dt, Game game) { if (owner == null || owner.Dead) Remove(); }
        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        public override bool Thrown => true;
        public override bool Threatens(float angle, float within) => on && Mathf.Abs(Tunnel.Delta((from + to) * 0.5f, angle)) < (to - from) * 0.5f + HalfShip;
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>Where the walls are and what they are made of.</summary>
    public static class Lair
    {
        /// <summary>How far from the middle the scenery starts, that way and that deep; most where there is none so near.</summary>
        public static float Wall(float angle, float z, float most)
        {
            Vector3 way = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f), at = Vector3.forward * z;
            float from = Tunnel.ConeRadius(z) + 1.2f;
            return Solid.Hit(at + way * from, at + way * most, out Vector3 hit, out _, out _) ? new Vector2(hit.x, hit.y).magnitude : most;
        }

        public static Vector3 At(float angle, float radius, float z) => new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);

        /// <summary>What lies about here: rock, ice, hide, or the plates of dead ships.</summary>
        public static Material Skin
        {
            get
            {
                Kin k = Place.Natural;
                Color c = Place.Tint(k);
                switch (k)
                {
                    case Kin.Ice: case Kin.Crystal: return Skins.Of(Surface.Ice, c, 2.4f);
                    case Kin.Flesh: return Skins.Of(Surface.Hide, c, 1.8f);
                    case Kin.Rock: case Kin.Stone: return Skins.Of(Surface.Rock, c, 2.4f);
                    default: return Skins.Of(Surface.Plate, c * 0.7f, 2.6f);
                }
            }
        }

        /// <summary>Dust and chips thrown up off a wall, out of what the wall is made of.</summary>
        public static void Stir(Vector3 at, float size, int chips)
        {
            Color c = Place.Tint(Place.Natural);
            Effects.I.Burst(at, Color.Lerp(c, new Color(0.6f, 0.57f, 0.52f), 0.4f), size, 5, false);
            if (chips > 0) Effects.I.Debris(at, c, chips, 0.5f * size);
        }

        /// <summary>The burning light of an enemy shot, flying along the node's forward. Add it after anything is welded.</summary>
        public static Transform Bolt(Transform on, Vector3 at, float size) 
        {
            Transform t = Blaze.Shot(on, "Bolt", Look.EnemyShot, 0.32f, 5f);
            t.localPosition = at;
            t.localScale = Vector3.one * size;
            return t;
        }
    }

    /// <summary>
    /// Long two-part legs that hold a body out from the wall, on the cone of fire where it can be shot, with each foot on the wall itself.
    /// The scenery comes past all the time, so standing still is running: a foot rides back with the wall and steps forward again.
    /// </summary>
    public sealed class Legs
    {
        const float Stride = 1.5f, Down = 0.68f;     // half the length of a step, and the part of it a foot is on the wall

        readonly Transform[] thigh, shin;
        readonly float[] side, row, reach, phase, wall;
        readonly bool[] down;
        readonly float upper, lower, spread;

        /// <summary>Hang a pair of legs on each row, in Build. The nodes are called Thigh0, Shin0 and so on, left then right.</summary>
        public static Transform[] Build(Transform root, float upper, float lower, float wide, params float[] rows)
        {
            var all = new Transform[rows.Length * 2];
            for (int i = 0; i < all.Length; i++)
            {
                bool left = i % 2 == 0;
                Transform t = all[i] = FoeArt.Joint(root, "Thigh" + i, new Vector3(left ? -wide : wide, 0f, rows[i / 2]));
                Kitbash.Of("Bridge_TurretNeck").Fit(0.62f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(t);
                Kitbash.Of("MeteorMantis_Arm").Fill(0.62f, 0.85f, upper).Pivot(0f, 0f, -1f).Mirror(left).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(t);
                Transform s = FoeArt.Joint(t, "Shin" + i, new Vector3(0f, 0f, upper));
                Kitbash.Of("Cylinderical_Joint").Fit(0.6f).Paint(Livery.Grey, FoeArt.Gunmetal * 2f, 0f).Put(s);
                Kitbash.Of("CraizanStar_Wing3").Fill(0.3f, 0.8f, lower).Pivot(0f, 0f, 1f).Paint(Livery.Grey, new Color(0.55f, 0.57f, 0.62f), 0f).Put(s, default, new Vector3(0f, 180f, 0f));
                Kitbash.Of("SpaceSphinx_PipeSec").Fill(0.16f, 0.2f, lower * 0.5f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(s, new Vector3(0f, 0.35f, 0f));
                FoeArt.Weld(s);
                FoeArt.Weld(t, s);
            }
            return all;
        }

        /// <summary>Take hold of them, in Rig. spread is how far round the wall the feet stand to either side, in radians; length how far ahead of the body the first row does.</summary>
        public Legs(System.Func<string, Transform> find, int count, float upper, float lower, float spread, float length)
        {
            thigh = new Transform[count]; shin = new Transform[count];
            side = new float[count]; row = new float[count]; reach = new float[count]; phase = new float[count]; wall = new float[count];
            down = new bool[count];
            this.upper = upper; this.lower = lower; this.spread = spread;
            for (int i = 0; i < count; i++)
            {
                thigh[i] = find("Thigh" + i); shin[i] = find("Shin" + i);
                bool left = i % 2 == 0;
                side[i] = left ? 1f : -1f;                       // the model's right is clockwise
                row[i] = Mathf.Lerp(length, -length, (i / 2) / (count / 2 - 1f));
                reach[i] = 0.85f + 0.3f * Mathf.Repeat(i * 0.37f, 1f);
                phase[i] = (i / 2 + (left ? 0 : 1)) % 2 * 0.5f + i * 0.06f;
            }
        }

        /// <summary>Put every foot where it belongs, with the body at this angle and depth. gait: steps taken so far.</summary>
        public void Pose(float angle, float z, float gait)
        {
            for (int i = 0; i < thigh.Length; i++)
            {
                float p = Mathf.Repeat(gait + phase[i], 1f), along, lift = 0f;
                bool on = p < Down;
                if (on) along = Mathf.Lerp(Stride, -Stride, p / Down);
                else
                {
                    float k = (p - Down) / (1f - Down);
                    along = Mathf.Lerp(-Stride, Stride, Tunnel.EaseInOut(k));
                    lift = Mathf.Sin(k * Mathf.PI) * 1.3f;
                }
                float a = angle + side[i] * spread * reach[i];
                if (wall[i] <= 0f || (down[i] && !on)) wall[i] = Lair.Wall(a, z - row[i] + Stride, Tunnel.ConeRadius(z) + upper + lower * 0.75f);      // where it will come down
                down[i] = on;
                Set(i, Lair.At(a, wall[i] - lift, z - row[i] + along));
            }
        }

        void Set(int i, Vector3 foot)
        {
            Vector3 hip = thigh[i].position, to = foot - hip, way = to.normalized;
            float far = Mathf.Clamp(to.magnitude, Mathf.Abs(upper - lower) + 0.2f, upper + lower - 0.05f);
            // The knee stands up, away from the wall.
            Vector3 up = Vector3.ProjectOnPlane(-new Vector3(hip.x, hip.y, 0f).normalized, way);
            if (up.sqrMagnitude < 1e-4f) up = Vector3.ProjectOnPlane(Vector3.forward, way);
            up.Normalize();
            float cos = Mathf.Clamp((upper * upper + far * far - lower * lower) / (2f * upper * far), -1f, 1f);
            Vector3 one = way * cos + up * Mathf.Sqrt(1f - cos * cos);
            thigh[i].rotation = Quaternion.LookRotation(one, up);
            shin[i].rotation = Quaternion.LookRotation(way * far - one * upper, up);
        }
    }
}
