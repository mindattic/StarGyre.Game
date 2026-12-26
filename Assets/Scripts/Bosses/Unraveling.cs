using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 100, EVENT HORIZON: the last thing there is (RSG-T296). It has three bodies, each made out of the one before while you watch.
    /// The Weave: an eye of nested iris plates in a wreath of wound cord, and round it six strands, each threaded with pieces of a place it
    /// has taken apart. It throws those places at you, first as fragments and then whole, and where it looks the lane comes undone. Four
    /// knots hold it together, two at a time. The Loose Thread: untied, the wreath opens, the cut ends are drawn back and joined to the
    /// wrong strands, and it comes forward on six long limbs braced past the ring. The Undoing: the pattern is gone; every place it took is
    /// a hoop in a body far wider than the tunnel, always folding through itself, with the naked eye at the heart of it.
    /// </summary>
    public sealed class Unraveling : KitBoss
    {
        static readonly Color Thread = new Color(0.72f, 0.66f, 1f), Gold = new Color(1f, 0.62f, 0.2f), Rent = new Color(1f, 0.16f, 0.42f);
        const int Strands = Realms.Count, Links = 8, KnotAt = 3, Frays = 26, FrayPoints = 9, PulledPoints = 40;
        const float Wrap = 2.25f;       // how far round the eye a strand is wound, in radians
        const int Arcs = 3;             // each wreath is so many lengths, end to end
        const float Loosening = 5f, Undoing = 5.6f;     // seconds each change takes

        sealed class Strand
        {
            public readonly Transform[] Link = new Transform[Links];
            public Transform Tip, Seat;
            public Skeleton.Chain Chain;
            public readonly Skeleton.Hinge[] Jaws = new Skeleton.Hinge[2];
            public readonly Skeleton.Beat Throw = new Skeleton.Beat(0.55f, 0.22f, 1.3f, 1.1f);
            public Part Knot, Loop;
            public float Way;
            public int Left = Links;    // links not yet pulled off it

            // As a limb: every joint has its own place in the lane on its own spring, and the links are laid along them.
            public bool Limb;
            public readonly float[] Long = new float[Links];            // each link's length as built
            public readonly Quaternion[] Twist = new Quaternion[Links]; // how each is turned about its own line, against one facing you
            public readonly Skeleton.Spring3[] At = new Skeleton.Spring3[Links + 1];
            public float Slot, Step, StepTo, Plant, Size = 1f, Down;            // where its foot goes round the ring; how far it is put down; its scale; hurry
            public bool Foot;
            public LimbStrike Strike;
        }

        /// <summary>A cut end on its way back, to a strand that isn't its own.</summary>
        sealed class Reel { public Strand To; public int First; public Transform T; public Vector3 From; public Quaternion Turn; public float Start; public bool Set; }

        struct Fray { public int Strand, Link; public Vector3 Out, Side; public float Long, Phase, Rate; }

        /// <summary>Only the pair of knots now under strain can be got at.</summary>
        sealed class Strained : Lock
        {
            readonly Unraveling it;
            public Strained(Unraveling u) { it = u; }
            public override bool Open(Part p) => it.Under(p);
        }

        /// <summary>The loop that is running now: one at a time, from side to side.</summary>
        sealed class Running : Lock
        {
            readonly Unraveling it;
            public Running(Unraveling u) { it = u; }
            public override bool Open(Part p) => it.form == 1 && !it.turning && it.settled <= 0f && it.Runs == p;
        }

        readonly Strand[] strands = new Strand[Strands];
        readonly List<Skeleton.Hinge>[] iris = { new List<Skeleton.Hinge>(), new List<Skeleton.Hinge>(), new List<Skeleton.Hinge>() };
        readonly Fray[] frays = new Fray[Frays];
        Skeleton.Float sway;
        Skeleton.Turret eye;
        readonly List<Skeleton.Hinge> inner = new List<Skeleton.Hinge>(), outer = new List<Skeleton.Hinge>();
        readonly List<Vector3>[] pins = { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
        readonly List<Part> seams = new List<Part>();
        readonly List<Reel> reels = new List<Reel>();
        readonly Transform[] lights = new Transform[3];
        Transform rig, turn, wreath, outerWreath, deep, seat, throat, twineBall;
        Vector3 throatAt, seatAt;
        Skein loose, pulled, veins, reeled;
        Country country;
        StolenReality reality;
        UnpickingGaze gaze;
        ThreadLoom loom;
        ClosingEye closing;
        FoldedPlaces fold;
        LaneUndone undoneLane;
        Material iron, bone, cord, twine;
        int lost, mood = -1;            // lost: pairs of knots untied; mood: whose sky it is, -1 its own
        float settled, spin, spinWay = 1f, spread, shut, tug, weight, cut;
        Color sky = Color.black;
        Vector2 haze = new Vector2(40f, 180f);
        bool dying, quiet;

        // Which body it has, and how far it is into the next. The two weights are how much of the second and the third it is.
        int form;
        bool turning, lifted;
        float clock, clockWas, unwound, undone, grown, roamIn, winding;
        Skeleton.Spring3 place;
        Vector3 roam = new Vector3(0f, 0f, 11f);

        protected override float Uptime => 0.54f;
        protected override float Grade => 0.85f;
        protected override bool HullTurns => false;
        public override float Z => 20f;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static float Either(float v) => Random.value < 0.5f ? v : -v;
        float Me => PlayerReady ? G.Player.Angle : 0f;
        Vector3 Behind() => CentrePos + Vector3.forward * 2.6f;

        bool Under(Part p) => settled <= 0f && form == 0 && !turning && lost < 2 && (strands[lost].Knot == p || strands[lost + 3].Knot == p);

        /// <summary>The loop to be shot now: right, left, right, left.</summary>
        Part Runs
        {
            get
            {
                for (int i = 0; i < 4; i++) { Part p = strands[i % 2 == 0 ? i / 2 : 3 + i / 2].Loop; if (p != null && p.Alive) return p; }
                return null;
            }
        }
        bool SeamsLeft { get { foreach (Part p in seams) if (p.Alive) return true; return false; } }
        /// <summary>Its light, and its threads': violet, then a cold green, then the white of something with nothing left to hide behind.</summary>
        Color Hue => Color.Lerp(Color.Lerp(Thread, new Color(0.42f, 1f, 0.8f), unwound), new Color(1f, 0.88f, 0.68f), undone);
        float Scale => 1f + 0.5f * unwound;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 3.7f;
            iron = Skins.Of(Surface.Plate, new Color(0.11f, 0.1f, 0.14f), 1.6f, 0.04f);
            bone = Skins.Of(Surface.Hide, new Color(0.4f, 0.36f, 0.31f), 1.7f, 0.05f);
            cord = Skins.Of(Surface.Hide, new Color(0.23f, 0.16f, 0.32f), 1.1f, 0.06f);
            twine = Skins.Of(Surface.Hide, new Color(0.12f, 0.09f, 0.16f), 0.8f, 0.05f);

            lights[0] = Around.Backlight(transform, new Color(0.42f, 0.3f, 1f), 0.5f, R * 3.6f);
            lights[1] = Around.Backlight(transform, new Color(0.12f, 0.72f, 0.55f), 0.42f, R * 5.2f);
            lights[2] = Around.Backlight(transform, new Color(0.95f, 0.74f, 0.45f), 0.34f, R * 11f);
            rig = NewNode("Weave");
            turn = Smith.Node(rig, "Winding");
            BuildWreaths();
            BuildEye();
            for (int s = 0; s < Strands; s++) BuildStrand(s);
            sway = Bones.Hang(rig, 0.5f, 0.85f);
            sway.Breath = 0.16f; sway.Roll = 0.9f;

            var strained = new Strained(this);
            for (int s = 0; s < Strands; s++) if (strands[s].Knot != null) Guard(strained, strands[s].Knot);
            var running = new Running(this);
            for (int s = 0; s < Strands; s++) if (strands[s].Knot != null) Guard(running, BuildLoop(s, strands[s]));
            for (int i = 0; i < Arcs; i++) BuildSeam(i);

            loose = new Skein(transform, "Loose threads", Frays, FrayPoints);
            pulled = new Skein(transform, "The pulled thread", 2, PulledPoints);
            veins = new Skein(transform, "Lit threads", Strands, Links + 1);
            for (int i = 0; i < Frays; i++)
                frays[i] = new Fray { Strand = i % Strands, Link = 1 + i * 5 % (Links - 1), Out = Random.onUnitSphere, Side = Random.onUnitSphere, Long = Random.Range(1.6f, 3.8f), Phase = Random.value, Rate = Random.Range(0.16f, 0.3f) };
            country = Country.Create(transform.parent);
        }

        /// <summary>Two wreaths of cord wound round the eye, one within the other and wound the other way, with pieces of places caught in the outer.
        /// Each is three lengths lying end to end, pinned at one end, so that it can come open.</summary>
        void BuildWreaths()
        {
            const int n = 96, each = n / Arcs, lap = 2;
            static Mesh Wound(string key, int arc, float round, float deep, int turns, float phase, float thick) => MeshKit.Keep($"unraveling wreath {key} {arc}", () =>
            {
                var p = new Vector3[each + 2 * lap + 1]; var r = new float[p.Length];
                Vector3 pin = Forge.Polar(arc * each * Tunnel.TwoPi / n, round);
                for (int k = 0; k < p.Length; k++)
                {
                    int i = arc * each + k - lap;
                    float a = i * Tunnel.TwoPi / n, b = a * turns + phase;
                    p[k] = Forge.Polar(a, round + deep * Mathf.Cos(b), deep * Mathf.Sin(b)) - pin;
                    r[k] = thick * (0.85f + 0.3f * Mathf.PerlinNoise((i + n) % n * 0.37f, phase * 3f)) * Mathf.Clamp01(Mathf.Min(k, p.Length - 1 - k) * 0.5f);     // the ends run out under the next length
                }
                return new Sculpt().Tube(p, r, 6).Done("wreath");
            });
            wreath = Smith.Node(turn, "Wreath", P(0f, 0f, -0.1f));
            outerWreath = Smith.Node(rig, "Outer wreath", P(0f, 0f, 0.75f));
            Material[] of = { bone, cord, iron };
            for (int k = 0; k < Arcs; k++)
            {
                Transform a = Smith.Node(wreath, "Length", Forge.Polar(k * Tunnel.TwoPi / Arcs, 3.1f));
                for (int i = 0; i < 3; i++) Smith.Bit(a, "Cord", Wound("in" + i, k, 3.1f, 0.5f, 7, i * Tunnel.TwoPi / 3f, 0.22f), of[i]);
                inner.Add(Bones.Bend(a, Vector3.back, -3f, 75f, 0.9f, 0.9f));
                Transform b = Smith.Node(outerWreath, "Length", Forge.Polar(k * Tunnel.TwoPi / Arcs, 3.95f));
                for (int i = 0; i < 2; i++) Smith.Bit(b, "Cord", Wound("out" + i, k, 3.95f, 0.42f, 5, i * Mathf.PI, 0.17f), i == 0 ? cord : twine);
                for (int i = 0; i < 9; i++)
                {
                    float at = (i + 0.3f * Mathf.Sin(i * 2.7f)) * Tunnel.TwoPi / 9f;
                    if ((int)(Mathf.Repeat(at, Tunnel.TwoPi) / Tunnel.TwoPi * Arcs) != k) continue;
                    Transform t = Realms.Chunk(b, i * 5 % Realms.Count, i, 0.52f + 0.07f * (i % 3));
                    t.localPosition = Forge.Polar(at, 3.95f, 0.15f * Mathf.Sin(i * 1.9f)) - b.localPosition;
                    t.localRotation = Quaternion.LookRotation(Forge.Polar(at + Mathf.PI * 0.5f + 0.35f * Mathf.Sin(i * 3.1f), 1f, 0.25f * Mathf.Cos(i * 2.3f)), Forge.Polar(at, 1f));
                }
                Kitbash.Join(b);
                outer.Add(Bones.Bend(b, Vector3.back, -3f, 75f, 0.75f, 0.9f));
            }
        }

        /// <summary>The eye looks along its own +z. A ribbed throat, three irises one behind another, each of another stuff, and at the bottom a knot
        /// of lit thread round a dark ball of twine.</summary>
        void BuildEye()
        {
            Transform socket = Smith.Node(rig, "Socket", P(0f, 0f, -0.5f));
            socket.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Transform mount = Smith.Node(socket, "Mount"), ball = Smith.Node(mount, "Eye");
            Transform t = throat = Smith.Node(ball, "Throat");
            Smith.Bit(t, "Funnel", Foundry.Lathe("unraveling throat", 28, V(-2.3f, 0f), V(-2.3f, 1.5f), V(-1.2f, 2.3f), V(0.15f, 2.62f), V(0.6f, 2.5f), V(0.62f, 2.32f), V(0.1f, 2.05f), V(-1f, 1.35f), V(-1.9f, 0.8f), V(-1.9f, 0f)), iron);
            for (int k = 0; k < 14; k++)
            {
                float a = k * Tunnel.TwoPi / 14f;
                Smith.Bit(t, "Rib", Foundry.Rod("unraveling throat rib", 5, 0.1f, 0.05f, P(0f, 2.42f, 0.66f), P(0f, 2.02f, 0.2f), P(0f, 1.36f, -0.9f), P(0f, 0.72f, -1.85f)), k % 2 == 0 ? bone : cord, default, P(0f, 0f, a * Mathf.Rad2Deg));
                Smith.Bit(t, "Brow", Foundry.Hull("unraveling brow", Smith.Rib(-1.1f, 0.5f, 0.16f, 0.05f, -0.24f), Smith.Rib(-0.2f, 0.86f, 0.3f, 0.09f), Smith.Rib(0.5f, 0.62f, 0.24f, 0.08f, 0.02f), Smith.Rib(0.85f, 0.2f, 0.1f, 0.03f, -0.1f)), k % 3 == 0 ? bone : iron, Forge.Polar(a, 2.68f), P(0f, 0f, a * Mathf.Rad2Deg - 90f));
            }
            Kitbash.Join(t);

            Material hull = Wet(Skins.Of(Surface.Plate, new Color(0.17f, 0.175f, 0.25f), 1.5f, 0.05f, new Color(0.5f, 0.36f, 1f) * 1.7f)), brass = Skins.Of(Surface.Plate, new Color(0.34f, 0.22f, 0.11f), 1.1f, 0.05f);
            throatAt = t.localPosition;
            BuildIris(ball, 0, 9, 2.4f, 0.62f, 1f, hull, 1.5f);
            BuildIris(ball, 1, 8, 1.95f, 0.24f, -1f, bone, 1.9f);
            BuildIris(ball, 2, 7, 1.5f, -0.24f, 1f, brass, 2.5f);

            seat = Smith.Node(ball, "Pupil", seatAt = P(0f, 0f, -1.05f));
            Transform wound = twineBall = Smith.Node(ball, "Ball of twine", seat.localPosition);
            Mesh hoop = Trefoil("unraveling twine", 0.3f, 0.17f);
            for (int k = 0; k < 4; k++) Smith.Bit(wound, "Twine", hoop, k % 2 == 0 ? twine : iron, default, P(k * 47f, k * 71f, k * 23f));
            Kitbash.Join(wound);
            deep = MeshKit.Child(ball, "Deep light", Look.HaloCard, Look.Halo(new Color(1f, 0.55f, 0.24f), 0.7f), P(0f, 0f, -1.5f), P(0f, 180f, 0f), 2f).transform;
            // Light from inside comes out between the leaves and lies on them.
            MeshKit.Child(ball, "Inner light", Look.HaloCard, Look.Halo(new Color(0.5f, 0.36f, 1f), 0.34f), P(0f, 0f, 1.1f), P(0f, 180f, 0f), 6.4f);

            Heart("Eye", 200, Gold, 0.18f, -0.5f);
            Ride(Core, seat);
            Lamp(Core.T, Trefoil("unraveling pupil", 0.36f, 0.085f), Vector3.zero);
            eye = Bones.Gun(mount, ball, 30f, 30f, 30f, 130f);
        }

        static Material wet;
        /// <summary>The same surface with a wet shine to it. One copy, kept.</summary>
        static Material Wet(Material of)
        {
            if (wet != null) return wet;
            wet = new Material(of) { name = "unraveling iris" };
            if (wet.HasProperty("_Gloss")) wet.SetFloat("_Gloss", 0.86f);
            return wet;
        }

        static Vector2 V(float along, float outward) => new Vector2(along, outward);

        /// <summary>A trefoil knot of cord facing along z, about 2.9 sizes in radius.</summary>
        static Mesh Trefoil(string key, float size, float thick) => MeshKit.Keep("trefoil " + key, () =>
        {
            const int n = 48;
            var p = new Vector3[n + 1]; var r = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = i % n * Tunnel.TwoPi / n;
                p[i] = P(Mathf.Sin(a) + 2f * Mathf.Sin(2f * a), Mathf.Cos(a) - 2f * Mathf.Cos(2f * a), -1.1f * Mathf.Sin(3f * a)) * size;
                r[i] = thick;
            }
            return new Sculpt().Tube(p, r, 6).Done("trefoil");
        });

        /// <summary>One iris: curved leaves pivoted on the rim, each lapped over the next, that swing aside in their own plane.</summary>
        void BuildIris(Transform on, int ring, int count, float rim, float z, float way, Material m, float hz)
        {
            Mesh leaf = Foundry.Sheet("unraveling leaf " + ring, 7, 4, (u, v) =>
            {
                float wide = rim * (0.06f + 0.62f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)) * Mathf.Clamp01(0.45f + u * 2.2f));
                Vector2 side = new Vector2(1f, u).normalized;
                return P(way * (rim * 0.5f * u * u + side.x * wide * (v - 0.5f)), -rim * u + side.y * wide * (v - 0.5f), 0.12f * rim * (v - 0.5f) - 0.1f * rim * u);
            }, (u, v) => 0.05f);
            Mesh ridge = Foundry.Rod("unraveling leaf ridge " + ring, 5, 0.075f, 0.02f, P(0f, 0.04f, 0.06f), P(way * rim * 0.05f, -rim * 0.3f, 0.05f), P(way * rim * 0.2f, -rim * 0.62f, 0f), P(way * rim * 0.44f, -rim * 0.93f, -0.05f));
            for (int k = 0; k < count; k++)
            {
                float a = (k + 0.5f * ring) * Tunnel.TwoPi / count;
                Transform h = Smith.Node(on, "Leaf", Forge.Polar(a, rim, z));
                h.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                Smith.Bit(h, "Plate", leaf, m);
                Smith.Bit(h, "Ridge", ridge, iron);
                Smith.Bit(h, "Pin", Foundry.Lathe("unraveling leaf pin", 8, V(-0.12f, 0f), V(-0.12f, 0.13f), V(0.12f, 0.13f), V(0.17f, 0.08f), V(0.17f, 0f)), iron);
                Kitbash.Join(h);
                iris[ring].Add(Bones.Bend(h, Vector3.forward * way, -4f, 66f, hz, 0.8f));
                pins[ring].Add(h.localPosition);
            }
        }

        /// <summary>Where a strand lies when it is wound: round the eye and outward, over the ones that go the other way and under them again. The ones with knots
        /// come to the front where the knot is.</summary>
        static Vector3 Lie(int s, float way, float u)
        {
            float a = s * Tunnel.TwoPi / Strands + way * Wrap * u;
            return Forge.Polar(a, 3.3f + 3.6f * u, (way > 0f ? -0.35f : 0.5f) + 0.95f * Mathf.Sin(u * 5f + (s % 3 == 2 ? -0.75f : 2.51f)) - 1.1f * u * u);
        }

        /// <summary>A strand: eight jointed lengths of three-ply cord, on each a piece of the one place it was pulled out of, and a frayed end.</summary>
        void BuildStrand(int s)
        {
            var q = strands[s] = new Strand { Way = s % 3 == 1 ? -1f : 1f };
            Transform on = turn;
            for (int i = 0; i < Links; i++)
            {
                float u = i / (float)Links;
                Vector3 at = Lie(s, q.Way, u), next = Lie(s, q.Way, (i + 1f) / Links), outward = ((Vector3)(Vector2)at).normalized + Vector3.back * 0.5f;
                Transform t = q.Link[i] = Smith.Node(on, "Link " + i);
                t.SetPositionAndRotation(turn.TransformPoint(at), turn.rotation * Quaternion.LookRotation(next - at, outward));
                float length = q.Long[i] = (next - at).magnitude, thick = Mathf.Lerp(0.3f, 0.11f, u);
                q.Twist[i] = Quaternion.Inverse(Quaternion.LookRotation(next - at, Vector3.back)) * Quaternion.LookRotation(next - at, outward);
                Transform ply = Smith.Bit(t, "Cord", Ply(i, thick), s % 2 == 0 ? cord : bone);
                ply.localScale = P(1f, 1f, length * 1.06f);
                Transform piece = Realms.Chunk(t, s, i, 1f);
                float k = Mathf.Lerp(0.82f, 0.4f, u);
                piece.localPosition = P(0f, 0.1f * k, length * 0.52f);
                piece.localRotation = Quaternion.Euler(0f, 0f, i * 67f);
                piece.localScale = P(k, k, length * 0.78f / 2.4f);
                if (i < Links - 1) Smith.Bit(t, "Whipping", Foundry.Lathe("unraveling whipping " + i, 10, V(-0.16f, thick * 0.9f), V(-0.12f, thick * 1.35f), V(0f, thick * 1.45f), V(0.12f, thick * 1.35f), V(0.16f, thick * 0.9f)), s % 2 == 0 ? cord : bone);
                else
                {
                    q.Tip = Smith.Node(t, "Tip", P(0f, 0f, length));
                    for (int k2 = 0; k2 < 5; k2++)
                    {
                        float a = k2 * 1.26f, far = 0.9f + 0.35f * Mathf.Sin(k2 * 2.1f);
                        Smith.Bit(t, "Frayed end", Foundry.Rod("unraveling frayed end " + k2, 4, 0.05f, 0f, Vector3.zero, P(Mathf.Cos(a) * 0.1f, Mathf.Sin(a) * 0.1f, far * 0.4f), P(Mathf.Cos(a + 0.5f) * 0.34f, Mathf.Sin(a + 0.5f) * 0.34f, far * 0.8f), P(Mathf.Cos(a + 1.1f) * 0.42f, Mathf.Sin(a + 1.1f) * 0.42f, far * 1.15f)), s % 2 == 0 ? cord : bone, P(0f, 0f, length));
                    }
                }
                Kitbash.Join(t);
                on = t;
            }
            if (s % 3 != 2) BuildKnot(s, q);
            q.Chain = Bones.String(q.Link, 2.1f, 0.88f, 0.05f);
            q.Chain.Beats = 0.14f + 0.012f * s; q.Chain.Waves = 0.7f;
        }

        /// <summary>A loop of the thread that runs through a limb, slipped out where its knot was: the limb is only held by its running.</summary>
        Part BuildLoop(int s, Strand q)
        {
            static Mesh Bight(string key, float thick) => MeshKit.Keep("unraveling bight " + key, () =>
            {
                const int n = 40;
                var p = new Vector3[n + 1]; var r = new float[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float a = i % n * Tunnel.TwoPi / n;
                    p[i] = P(1.05f * Mathf.Sin(a), 0.5f * Mathf.Sin(2f * a), -0.2f * Mathf.Cos(a) - 0.3f);
                    r[i] = thick;
                }
                return new Sculpt().Tube(p, r, 6).Done("bight");
            });
            q.Loop = WeakPoint("Loop " + (s + 1), 0f, 0.4f, 95, Gold, 1f, 0f, 1.5f);
            q.Loop.Targetable = false;
            Ride(q.Loop, q.Seat);
            Lamp(q.Loop.T, Bight("lit", 0.11f), Vector3.zero);
            Smith.Bit(q.Loop.T, "Dark cord", Bight("dark", 0.13f), twine, P(0f, 0f, 0.12f), P(0f, 0f, 90f));
            return q.Loop;
        }

        /// <summary>A row of lit stitches that holds one length of the inner wreath to what is behind it.</summary>
        void BuildSeam(int i)
        {
            Transform on = inner[i].T, at = Smith.Node(on, "Seam seat", Forge.Polar((i + 0.5f) * Tunnel.TwoPi / Arcs, 3.1f, -0.75f) - on.localPosition);
            at.localRotation = Quaternion.Euler(0f, 0f, (i + 0.5f) * 360f / Arcs);
            Part p = WeakPoint("Seam " + (i + 1), 0f, 0.4f, 60, Gold, 1f, 0f, 1.6f);
            p.Targetable = false;
            Ride(p, at);
            var line = new Vector3[9];
            for (int k = 0; k < 9; k++) line[k] = P((k % 2 == 0 ? 0.34f : -0.34f), (k - 4f) * 0.24f, -0.12f * Mathf.Cos((k - 4f) * 0.35f));
            Lamp(p.T, Foundry.Rod("unraveling stitches", 6, 0.085f, 0.085f, line), Vector3.zero);
            for (int k = -1; k <= 1; k += 2)
                Smith.Bit(p.T, "Lip", Foundry.Rod("unraveling lip " + k, 6, 0.12f, 0.04f, P(k * 0.2f, -1.25f, 0.1f), P(k * 0.52f, -0.5f, 0f), P(k * 0.52f, 0.5f, 0f), P(k * 0.2f, 1.25f, 0.1f)), k < 0 ? bone : iron);
            seams.Add(p);
        }

        /// <summary>Three plies twisted once round one another, a metre long.</summary>
        static Mesh Ply(int i, float thick) => MeshKit.Keep("unraveling ply " + i, () =>
        {
            const int n = 9;
            var s = new Sculpt();
            var p = new Vector3[n]; var r = new float[n];
            for (int k = 0; k < 3; k++)
            {
                for (int j = 0; j < n; j++) { float u = j / (n - 1f), a = (u + k / 3f) * Tunnel.TwoPi; p[j] = P(Mathf.Cos(a) * thick * 0.52f, Mathf.Sin(a) * thick * 0.52f, u); r[j] = thick * 0.56f; }
                s.Tube(p, r, 5);
            }
            return s.Done("ply");
        });

        /// <summary>A knot on a strand: lit thread tied through dark cord, held in a housing of two hooked jaws that ease apart when it is strained.</summary>
        void BuildKnot(int s, Strand q)
        {
            Transform link = q.Link[KnotAt];
            Vector3 at = (Lie(s, q.Way, KnotAt / (float)Links) + Lie(s, q.Way, (KnotAt + 1f) / Links)) * 0.5f + Vector3.back * 0.85f;
            q.Seat = Smith.Node(link, "Knot seat");
            q.Seat.SetPositionAndRotation(turn.TransformPoint(at), turn.rotation * Quaternion.Euler(0f, 0f, Tunnel.AngleOf(at) * Mathf.Rad2Deg));
            Transform bed = Smith.Node(q.Seat, "Bed");
            Smith.Bit(bed, "Plate", Foundry.Lathe("unraveling knot bed", 12, V(0.5f, 0f), V(0.42f, 0.72f), V(0.2f, 0.98f), V(0.32f, 1.06f), V(0.62f, 0.9f), V(0.9f, 0.4f), V(0.9f, 0f)), iron);
            for (int k = 0; k < 6; k++) Smith.Bit(bed, "Lashing", Foundry.Rod("unraveling lashing", 5, 0.09f, 0.06f, P(0.98f, 0f, 0.3f), P(0.74f, 0f, 0.62f), P(0.2f, 0f, 0.95f)), k % 2 == 0 ? bone : cord, default, P(0f, 0f, k * 60f));
            Kitbash.Join(bed);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? 1f : -1f;
                Transform j = Smith.Node(q.Seat, "Jaw", P(0f, side * 0.92f, 0.3f));
                for (int f = -1; f <= 1; f++)
                    Smith.Bit(j, "Hook", Foundry.Rod($"unraveling hook {k} {f}", 6, 0.14f, 0.035f, Vector3.zero, P(f * 0.32f, side * 0.24f, -0.42f), P(f * 0.42f, side * 0.1f, -0.92f), P(f * 0.3f, side * -0.42f, -1.12f)), f == 0 ? bone : iron);
                Smith.Bit(j, "Guard", Foundry.Hull("unraveling guard", Smith.Rib(-0.62f, 0.6f, 0.1f, 0.03f, 0.02f), Smith.Rib(-0.2f, 1f, 0.16f, 0.05f), Smith.Rib(0.24f, 0.8f, 0.14f, 0.05f, -0.06f)), iron, P(0f, side * 0.24f, -0.3f), P(0f, 0f, side > 0f ? 0f : 180f));
                Kitbash.Join(j);
                q.Jaws[k] = Bones.Bend(j, Vector3.right * side, -4f, 70f, 2.2f, 0.75f);
            }
            q.Knot = WeakPoint("Knot " + (s + 1), Tunnel.AngleOf(at), 0.36f, 110, Gold, ((Vector2)at).magnitude / R, 0f, 1.3f);
            Ride(q.Knot, q.Seat);
            Lamp(q.Knot.T, Trefoil("unraveling knot", 0.24f, 0.1f), P(0f, 0f, -0.2f));
            Smith.Bit(q.Knot.T, "Dark cord", Trefoil("unraveling knot cord", 0.23f, 0.12f), twine, P(0f, 0f, 0.02f), P(0f, 0f, 60f));
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            dying = State != St.Fight && State != St.Intro;
            settled = Mathf.MoveTowards(settled, 0f, dt);
            shut = Mathf.MoveTowards(shut, 0f, dt);
            tug = Mathf.MoveTowards(tug, 0f, dt * 1.3f);
            if (State == St.Fight) { Change(dt); Move(dt); }
            rig.localScale = Vector3.one * Scale;

            // Everything is always being wound in; it slows to nothing before a change. The second body only turns to put its limbs where they go.
            if (form == 1 && !dying && unwound > 0f)
            {
                spin = 0f;
                turn.localRotation = Quaternion.Euler(0f, 0f, Mathf.SmoothDampAngle(turn.localEulerAngles.z, 0f, ref winding, 0.7f, 150f, Mathf.Max(dt, 0.0001f)));
                outerWreath.Rotate(0f, 0f, 14f * spinWay * dt, Space.Self);
            }
            else
            {
                float rate = (quiet ? 0f : form == 2 ? 9f : 7f + 4f * lost + (Halved ? 3f : 0f)) * spinWay + (dying && !quiet ? 90f * cut : 0f);
                spin = Mathf.MoveTowards(spin, rate, dt * (dying ? 60f : 22f));
                turn.Rotate(0f, 0f, spin * dt, Space.Self);
                outerWreath.Rotate(0f, 0f, -1.6f * spin * dt, Space.Self);
            }
            float drawnIn = 1f - 0.07f * Tunnel.EaseInOut(tug);
            wreath.localScale = Vector3.one * (drawnIn * (1f + 0.6f * undone));
            outerWreath.localScale = Vector3.one * (drawnIn * (1f + 0.09f * Mathf.Min(lost, 1) + 0.09f * unwound + 0.9f * undone));
            bool folded = Alive(closing);
            for (int i = 0; i < Arcs; i++)
            {
                inner[i].Aim = folded ? 0f : Mathf.Lerp(54f * unwound, 24f, undone);
                outer[i].Aim = folded ? 0f : 60f * unwound;
            }

            PoseStrands(dt);
            PoseEye();
            PoseFrays();
            PoseVeins();
            PoseLights();
            PoseSky(dt);
            for (int s = 0; s < Strands; s++) if (strands[s].Loop != null) Grow(strands[s].Loop, form == 1 ? grown : 0f, 1.55f);
            foreach (Part p in seams) Grow(p, form == 2 ? grown : 0f, 2.1f);
            if (!dying) Core.T.localScale = Vector3.one * (Scale * (1f + undone));
            country.Tick(dt);
        }

        static bool Alive(Hazard h) => h != null && !h.Dead;

        static void Grow(Part p, float how, float size)
        {
            bool there = p.Alive && how > 0.01f;
            if (p.T.gameObject.activeSelf != there && (there || p.Alive)) p.T.gameObject.SetActive(there);
            if (there) p.T.localScale = Vector3.one * (size * how);
        }

        // ---------------------------------------------------------------- what it becomes

        /// <summary>Which body it should have, by what is left of it; and the change to it, by its own clock, so nothing can hold one up.</summary>
        void Change(float dt)
        {
            int due = lost < 2 ? 0 : Runs != null ? 1 : 2;
            if (!turning && due > form) Begin();
            if (!turning) return;
            clockWas = clock; clock += dt;
            if (form == 1) Loosen(); else Undo();
        }

        bool Did(float when) => clockWas < when && clock >= when;

        void Begin()
        {
            form++;
            AudioHub.I.PlayMusic("last-" + (form + 1), -1, 2.5f);
            turning = quiet = lifted = true;
            clock = clockWas = grown = 0f;
            mood = -1;
            LetGoAll();
            G.Shots.ClearEnemyShots();
            foreach (Part p in Parts) if (!p.Alive) p.Burns = false;      // what burnt there has been drawn back in
            shut = 1.4f;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.35f);
            if (form != 1) return;
            place.Set(P(0f, 0f, CurrentZ));
            foreach (Strand q in strands) { q.Chain.Limp = false; q.Foot = false; }
        }

        void LetGoAll()
        {
            if (Alive(reality)) reality.LetGo();
            if (Alive(gaze)) gaze.LetGo();
            if (Alive(loom)) loom.LetGo();
            if (Alive(closing)) closing.LetGo();
            if (Alive(fold)) fold.LetGo();
            if (Alive(undoneLane)) undoneLane.LetGo();
            foreach (Strand q in strands) if (Alive(q.Strike)) q.Strike.LetGo();
        }

        /// <summary>
        /// The Weave to the Loose Thread. It stops winding and every strand stands out straight, while every sky it has goes by. The cut ends
        /// come back out of the dark and are joined on, each to a strand it did not come from. The wreath opens length by length, the whole of it
        /// comes forward, and one after another six limbs are set down past the ring.
        /// </summary>
        void Loosen()
        {
            quiet = clock < 3.2f;
            if (!strands[0].Limb) spread = 0.8f * Tunnel.EaseInOut(clock / 0.9f);
            for (int i = 0; i < Strands; i++) if (Did(0.7f + 0.24f * i)) FlickSky(i, 0.5f + 0.1f * i);
            if (Did(2.2f)) mood = -1;
            if (Did(1f))
            {
                spread = 0f;
                foreach (Strand q in strands) Free(q);
                Reclaim();
                AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.5f);
                Juice.I.Shake(0.45f);
                sway.Kick(P(0f, 0f, -1.6f), P(0f, 0f, 18f * spinWay));
            }
            foreach (Reel reel in reels) if (!reel.Set) Haul(reel);
            unwound = Tunnel.EaseInOut((clock - 1.1f) / 2.1f);
            for (int s = 0; s < Strands; s++)
                if (Did(3f + 0.17f * s)) { strands[s * 5 % Strands].Foot = true; AudioHub.I.Play(Sfx.Boom, 0.6f, 0.5f + 0.04f * s); Juice.I.Shake(0.12f); }
            grown = Tunnel.EaseInOut((clock - 3.9f) / 0.8f);
            if (clock < Loosening) return;
            Ended();
            spinWay = -spinWay;
            foreach (Strand q in strands) { if (q.Loop != null) q.Loop.Targetable = true; q.Foot = true; }
        }

        /// <summary>
        /// The Loose Thread to the Undoing. It lets go of the lane and falls back, and its light goes out of its colours. The great pieces of every
        /// place it took come out of the haze and do not go by: they are caught, six hoops of them, wider than the tunnel. The limbs become the
        /// arms between them, the plates of the eye drift apart, and with nothing left round it the eye is bare. Then it all begins to fold.
        /// </summary>
        void Undo()
        {
            quiet = clock < 3.4f;
            if (Did(0.3f)) country.Gather();
            for (int i = 0; i < 11; i++) if (Did(0.8f + 0.25f * i)) FlickSky(i * 5 % Strands, 0.45f + 0.05f * i);
            if (Did(3.6f)) mood = -1;
            if (Did(0.9f))
            {
                AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.4f);
                Juice.I.Shake(0.55f); Juice.I.Clench(1f);
                Effects.I.Shock(CentrePos, Hue, 20f, 0.8f);
                sway.Kick(P(0f, 0f, 2f), P(10f, 0f, -14f * spinWay));
            }
            undone = Tunnel.EaseInOut((clock - 0.9f) / 2.9f);
            if (Did(3.7f)) { AudioHub.I.Play(Sfx.BigBoom, 1f, 0.32f); Juice.I.Shake(0.7f); Juice.I.Kick(5f); Juice.I.Flash(new Color(1f, 0.93f, 0.8f), 0.25f); }
            grown = Tunnel.EaseInOut((clock - 4.4f) / 0.9f);
            if (clock < Undoing) return;
            Ended();
            foreach (Part p in seams) p.Targetable = true;
        }

        void Ended() { turning = quiet = lifted = false; settled = 0.05f; AudioHub.I.Play(Sfx.Warning, 0.8f, 0.6f); }

        void FlickSky(int i, float pitch) { mood = i; country.Call(i); AudioHub.I.Play(Sfx.Ping, 0.35f, pitch); Juice.I.Clench(0.8f); }

        /// <summary>The cut ends of the four untied strands, wherever they had got to, each sent to the next strand along.</summary>
        void Reclaim()
        {
            int[] of = { 0, 1, 3, 4 };
            foreach (int s in of) if (strands[s].Left != KnotAt + 1) return;
            const int first = KnotAt + 1, more = Links - first;
            var link = new Transform[4, more]; var tips = new Transform[4]; var length = new float[4, more]; var twist = new Quaternion[4, more];
            for (int j = 0; j < 4; j++)
            {
                Strand q = strands[of[j]];
                tips[j] = q.Tip;
                for (int k = 0; k < more; k++) { link[j, k] = q.Link[first + k]; length[j, k] = q.Long[first + k]; twist[j, k] = q.Twist[first + k]; }
            }
            for (int j = 0; j < 4; j++)
            {
                Strand to = strands[of[(j + 1) % 4]];
                to.Tip = tips[j];
                for (int k = 0; k < more; k++) { to.Link[first + k] = link[j, k]; to.Long[first + k] = length[j, k]; to.Twist[first + k] = twist[j, k]; }
                for (int k = 0; k < more; k += 2)
                {
                    Transform t = link[j, k];
                    bool gone = !t.gameObject.activeInHierarchy;
                    t.SetParent(transform, true);
                    if (gone) t.position = Forge.Polar(j * 1.6f + k * 0.5f, 20f, 125f);      // it had fallen out of sight: it comes from as far as there is
                    reels.Add(new Reel { To = to, First = first + k, T = t, From = t.position, Turn = t.rotation, Start = clock + 0.18f * k });
                }
            }
            if (reeled == null) reeled = new Skein(transform, "Drawn in", reels.Count, 8);
        }

        void Haul(Reel r)
        {
            float k = Mathf.Clamp01((clock - r.Start) / 1.45f), e = k * k * (3f - 2f * k);
            int line = reels.IndexOf(r);
            if (r.To.Left < r.First) return;
            Transform onto = r.To.Link[r.First - 1];
            Vector3 end = EndOf(r.To, r.First - 1), at = Vector3.Lerp(r.From, end, e);
            r.T.SetPositionAndRotation(at, Quaternion.Slerp(r.Turn, onto.rotation, e));
            r.T.localScale = Vector3.one * Mathf.Lerp(1f, r.To.Size, e);
            for (int p = 0; p < 8; p++) { float u = p / 7f; reeled.Set(line, p, Vector3.Lerp(end, at, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * (1f - e)), 0.16f, Hue, Mathf.Clamp01(k * 6f) * 0.9f); }
            if (k >= 1f)
            {
                r.Set = true;
                r.T.SetParent(onto, true);
                r.T.localPosition = P(0f, 0f, r.To.Long[r.First - 1]);
                r.T.localScale = Vector3.one;
                r.To.Left = r.First + 2;
                for (int i = r.First; i < r.To.Left; i++) r.To.At[i + 1].Set(EndOf(r.To, i));
                reeled.Hide(line);
                Effects.I.Sparkle(end, Hue, 6, 1.2f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.6f);
            }
            reeled.Lay();
        }

        // ---------------------------------------------------------------- where it goes

        void Move(float dt)
        {
            if (form == 0) { CurrentZ = Mathf.MoveTowards(CurrentZ, Z - 1.1f * lost, dt * 1.4f); return; }
            roamIn -= dt;
            Vector3 to; float hz;
            if (form == 1)
            {
                if (roamIn <= 0f && !turning)
                {
                    // It keeps to the other side of the lane from you, and never stays.
                    roamIn = Random.Range(2.1f, 2.9f);
                    roam = Forge.Polar(Me + Mathf.PI + Random.Range(-0.9f, 0.9f), Random.Range(3f, 4.2f), Random.Range(10.2f, 12.5f));
                }
                bool over = Alive(closing);
                to = turning ? P(0f, 0f, clock < 1f ? CurrentZ : 11f) : over ? closing.Place : roam;
                hz = over ? closing.In ? 1.5f : 0.8f : 0.42f;
            }
            else
            {
                if (roamIn <= 0f && !turning) { roamIn = Random.Range(3f, 4f); roam = Forge.Polar(Random.value * Tunnel.TwoPi, Random.Range(0.6f, 1.5f), Random.Range(20f, 23f)); }
                to = turning ? P(0f, 0f, 22f) : roam;
                hz = 0.36f;
            }
            place.Tick(to, hz, 0.95f, dt);
            Vector3 at = place.At;
            CurrentZ = at.z;
            BodyAngle = Tunnel.AngleOf(at);
            BodyOut = ((Vector2)at).magnitude / Tunnel.ConeRadius(Mathf.Max(0f, at.z));
            Body.Radius = Mathf.Lerp(3.7f, 5.6f, unwound);
            // It leans the way it goes, and lags behind it.
            Vector3 left = Vector3.ClampMagnitude(to - at, 8f);
            sway.Lean = P(left.y * 1.1f, -left.x * 1.1f, -left.x * 1.6f);
        }

        // ---------------------------------------------------------------- the strands

        void PoseStrands(float dt)
        {
            for (int s = 0; s < Strands; s++)
            {
                Strand q = strands[s];
                q.Throw.Tick(dt);
                if (!q.Limb)
                {
                    float out01 = Mathf.Max(q.Throw.Blow, spread), draw = Mathf.Max(q.Throw.Draw, tug * 0.6f);
                    // Bent back about its own x it unwinds and stands out straight; the other way it winds tighter.
                    q.Chain.Bend = P(-112f * out01 + 24f * draw, -q.Way * 40f * out01, 0f);
                    q.Chain.Swim = P(1.6f, 2.2f, 0f) * (quiet ? 0f : 1f + 0.4f * lost);
                }
                else Drive(s, q, dt);
                if (q.Knot == null) continue;
                float jaws = form == 0 ? !q.Knot.Alive ? 62f : State == St.Fight && Under(q.Knot) ? 34f : 0f : !q.Loop.Alive || turning ? 62f : Runs == q.Loop ? 48f : 6f;
                foreach (Skeleton.Hinge j in q.Jaws) j.Aim = jaws;
            }
        }

        Vector3 EndOf(Strand q, int link) => q.Link[link].TransformPoint(0f, 0f, q.Long[link]);

        /// <summary>From now on the links are laid where the limb should be, and not hung on one another's springs. The chain is left with
        /// one empty node to swing.</summary>
        void Free(Strand q)
        {
            if (q.Limb) return;
            q.Limb = true;
            q.Chain.Links = new[] { Smith.Node(turn, "Let go") };
            q.Chain.Rests = new[] { Quaternion.identity };
            q.Chain.Was = new[] { turn.rotation };
            q.Chain.S = new Skeleton.Spring3[1];
            q.Chain.Bend = q.Chain.Swim = Vector3.zero;
            q.Slot = Slots[Array.IndexOf(strands, q)] * Mathf.Deg2Rad;
            for (int i = 0; i < Links; i++) q.At[i + 1].Set(i < q.Left ? EndOf(q, i) : EndOf(q, q.Left - 1));
        }

        // Where the feet go: three to a side, clear of the top and the bottom of the picture; and which end of a thread of the loom each holds.
        static readonly float[] Slots = { 4f, 38f, 142f, 176f, 218f, -38f };
        static readonly int[] EndHeld = { 2, 0, 1, 3, 5, 4 }, Holder = { 1, 2, 0, 3, 5, 4 };

        readonly Vector3[] line = new Vector3[6], rest = new Vector3[6], curve = new Vector3[26], want = new Vector3[Links + 1];
        readonly float[] along = new float[26];

        /// <summary>
        /// The line a limb should lie along, root to tip, in the lane. Whatever it does it keeps outside the ring by a good margin wherever it is
        /// level with the ship, but for a strike, which says so first; and it only goes over the lane well behind the ring.
        /// </summary>
        void Shape(int s, Strand q, Vector3 root)
        {
            Vector3 off = root - CentrePos;
            off.z = 0f;
            off = off.sqrMagnitude < 0.01f ? Forge.Polar(q.Slot, 1f) : off.normalized;
            float a = q.Slot + q.Step, down = Tunnel.EaseInOut(q.Plant), z = root.z;
            line[0] = root;
            if (Alive(closing))
            {
                // Swept back behind it, out of the way of what it is about to do.
                line[1] = root + off * 0.2f + Vector3.forward * 6f;
                line[2] = Forge.Polar(a, 9f, 12f); line[3] = Forge.Polar(a, 10.5f, 15f); line[4] = Forge.Polar(a, 12f, 18f); line[5] = Forge.Polar(a, 13.5f, 21f);
            }
            else if (Alive(q.Strike))
            {
                float at = q.Strike.At, high = Mathf.Lerp(10.5f, 0f, q.Down);
                line[1] = root + off * 1.5f + Vector3.forward * 1.5f;
                line[2] = Forge.Polar(at + 0.3f * Tunnel.Delta(at, a), 9.5f, 12.5f);
                line[3] = Forge.Polar(at, 13.2f, high + 4.5f); line[4] = Forge.Polar(at, 11.6f, high + 0.4f); line[5] = Forge.Polar(at, 3.4f, high);
            }
            else if (Alive(loom))
            {
                float at = loom.HeldAt(EndHeld[s]);
                line[1] = root + off * 2.5f + Vector3.forward * 4f;
                line[2] = Forge.Polar(a, 9.6f, 10f); line[3] = Forge.Polar(at + 0.5f * Tunnel.Delta(at, a), 13.6f, 5f); line[4] = Forge.Polar(at, 13.7f, 1.6f); line[5] = Forge.Polar(at, 12.6f, 0f);
            }
            else
            {
                line[1] = root + off * 2.5f + Vector3.forward * 4f;
                line[2] = Forge.Polar(a, Mathf.Lerp(10.5f, 9.5f, down), Mathf.Lerp(12f, 10f, down));
                line[3] = Forge.Polar(a, Mathf.Lerp(13f, 13.8f, down), Mathf.Lerp(10.5f, 3f, down));
                line[4] = Forge.Polar(a, Mathf.Lerp(15f, 14f, down), Mathf.Lerp(9.5f, -2f, down));
                line[5] = Forge.Polar(a, Mathf.Lerp(16.5f, 12.2f, down), Mathf.Lerp(8.5f, -7f, down));
            }
            if (undone <= 0f) return;
            // The arms of the last body: out from the eye and round, to the hoops.
            float turned = turn.eulerAngles.z * Mathf.Deg2Rad + s * Tunnel.TwoPi / Strands;
            rest[0] = root;
            rest[1] = root + off * 4f + Vector3.back * 0.5f;
            rest[2] = Forge.Polar(turned + 0.25f, 13f, z - 2.5f); rest[3] = Forge.Polar(turned + 0.55f, 19f, z); rest[4] = Forge.Polar(turned + 0.85f, 24f, z + 5f); rest[5] = Forge.Polar(turned + 1.1f, 28f, z + 11f);
            for (int i = 1; i < 6; i++) line[i] = Vector3.Lerp(line[i], rest[i], undone);
        }

        void Drive(int s, Strand q, float dt)
        {
            if (q.Left == 0 || dt <= 0f) return;
            bool striking = Alive(q.Strike);
            q.Plant = Mathf.MoveTowards(q.Plant, q.Foot && !lifted && !striking && !Alive(closing) || turning && form == 1 && q.Foot ? 1f : 0f, dt * 1.5f);
            q.Down = Mathf.MoveTowards(q.Down, striking && q.Strike.Down ? 1f : 0f, dt * (striking && q.Strike.Down ? 6f : 4f));
            q.Step = Mathf.MoveTowards(q.Step, q.StepTo, dt * 0.35f);
            Vector3 p = q.Link[0].position;
            Shape(s, q, p);

            // The line, smoothed, and the joints spaced along it as their links are long; the limb is grown to fit.
            const int each = 5;
            int n = 0;
            float whole = 0f, built = 0f;
            for (int k = 0; k < 5; k++)
            {
                Vector3 a = line[Mathf.Max(0, k - 1)], b = line[k], c = line[k + 1], d = line[Mathf.Min(5, k + 2)];
                for (int j = k == 0 ? 0 : 1; j <= each; j++)
                {
                    float u = j / (float)each;
                    curve[n] = b + 0.5f * u * (c - a + u * (2f * a - 5f * b + 4f * c - d + u * (3f * (b - c) + d - a)));
                    along[n] = n == 0 ? 0f : whole += (curve[n] - curve[n - 1]).magnitude;
                    n++;
                }
            }
            foreach (float l in q.Long) built += l;
            float gone = 0f, chords = 0f;
            want[0] = p;
            for (int i = 0, k = 1; i < Links; i++)
            {
                gone += q.Long[i];
                float to = whole * gone / built;
                while (k < n - 1 && along[k] < to) k++;
                want[i + 1] = Vector3.Lerp(curve[k - 1], curve[k], Mathf.InverseLerp(along[k - 1], along[k], to));
                chords += (want[i + 1] - want[i]).magnitude;
            }
            q.Size = Mathf.Lerp(q.Size, Mathf.Clamp(chords / built, 0.9f, striking ? 2.9f : 2.5f), 1f - Mathf.Exp(-4f * dt));
            q.Link[0].localScale = Vector3.one * (q.Size / rig.lossyScale.x);

            float hz = striking || Alive(closing) ? 2.7f : 1.5f, turnTo = 1f - Mathf.Exp(-7f * dt);
            for (int i = 0; i < Links; i++)
            {
                q.At[i + 1].Tick(want[i + 1], hz * Mathf.Lerp(1.15f, 0.9f, i / 7f), 0.9f, dt);
                if (i >= q.Left) continue;
                // Along the line, and part of the way back to it from wherever the link before has ended: never simply at the next place, which
                // can fall behind the end of the last link and turn this one about in a frame.
                Vector3 before = i == 0 ? p : q.At[i].At, dir = q.At[i + 1].At - before + 0.6f * (before - p);
                // Where the limb doubles back on itself it swings round outside the ring, or behind it, and no faster than a limb can.
                dir += (((Vector2)p).magnitude > 10f ? ((Vector3)(Vector2)p).normalized : Vector3.forward) * Mathf.Max(0f, 0.6f * q.Long[i] * q.Size - dir.magnitude);
                dir = Vector3.RotateTowards(q.Link[i].forward, dir.normalized, 9f * dt, 0f).normalized;
                // Its open side is kept toward you: back, and in toward the lane.
                Vector3 inward = Vector3.back * 0.75f - ((Vector3)(Vector2)p).normalized * 0.65f;
                if (Vector3.Cross(dir, inward).sqrMagnitude < 0.02f) inward = Vector3.up;
                Quaternion now = q.Link[i].rotation, aligned = Quaternion.FromToRotation(now * Vector3.forward, dir) * now;
                q.Link[i].rotation = Quaternion.Slerp(aligned, Quaternion.LookRotation(dir, inward) * q.Twist[i], turnTo);
                p += dir * (q.Long[i] * q.Size);
            }
        }

        /// <summary>Now and then one foot is taken up and set down a little further round.</summary>
        void StepOne()
        {
            Strand q = strands[Random.Range(0, Strands)];
            q.StepTo = Random.Range(-0.12f, 0.12f);
            q.Plant = Mathf.Min(q.Plant, 0.55f);
        }

        void PoseEye()
        {
            bool gazing = Alive(gaze);
            float open = dying ? 1f : gazing ? 1f : shut > 0f ? 0.04f : Mathf.Lerp(Mathf.Lerp(0.34f, 0.6f, unwound), 1f, undone);
            open = Mathf.Max(open, undone);
            for (int i = 0; i < iris.Length; i++)
                for (int k = 0; k < iris[i].Count; k++)
                {
                    iris[i][k].Aim = open * (60f - 4f * i);
                    // The plates drift off the eye, the outermost furthest, until there is nothing over it.
                    if (!dying && undone > 0f) iris[i][k].T.localPosition = pins[i][k] * (1f + (0.95f - 0.22f * i) * undone) + Vector3.forward * ((0.3f + 0.35f * i) * undone);
                }
            throat.localPosition = throatAt + Vector3.back * (1.7f * undone);
            seat.localPosition = twineBall.localPosition = seatAt + Vector3.forward * (1.1f * undone);
            twineBall.localScale = Vector3.one * (1f + undone);
            eye.Yaw = eye.Up = eye.Down = Mathf.Lerp(30f, 52f, unwound);
            if (gazing && gaze.Looks == 1) eye.Track(Tunnel.Ring(gaze.At));
            else if (gazing || dying) eye.Track(CentrePos + Vector3.back * 20f);
            else eye.Track(PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 20f);
            deep.localScale = Vector3.one * Mathf.Lerp(1.2f, 4.2f, open);
        }

        /// <summary>A lit thread runs through every strand, and light goes out along it from the eye: it is what shows the limbs against the dark.</summary>
        void PoseVeins()
        {
            Vector3 cam = Signals.Eye;
            float power = (State == St.Intro ? 0.5f : 1f) * Mathf.Lerp(0.3f, 0.5f, Mathf.Max(unwound, undone));
            for (int s = 0; s < Strands; s++)
            {
                Strand q = strands[s];
                float worn = form == 1 && q.Loop != null && !q.Loop.Alive ? 0.35f : 1f;
                Vector3 at = CentrePos;
                for (int k = 0; k <= Links; k++)
                {
                    bool there = k < q.Left || (k == q.Left && k > 0);
                    if (there) at = k < q.Left ? q.Link[k].position : EndOf(q, k - 1);
                    float u = k / (float)Links, pulse = Mathf.Repeat(u * 1.4f - Time.time * 0.55f + s * 0.37f, 1f), size = q.Limb ? q.Size : 1f;
                    pulse = pulse > 0.7f ? Mathf.Sin((pulse - 0.7f) / 0.3f * Mathf.PI) : 0f;
                    veins.Set(s, k, at + (cam - at).normalized * (Mathf.Lerp(0.95f, 0.5f, u) * size), Mathf.Lerp(0.42f, 0.2f, u) * size, Hue, there ? power * worn * (0.4f + 0.9f * pulse) : 0f);
                }
            }
            veins.Lay();
        }

        void PoseLights()
        {
            float near = Mathf.Clamp01(1f - (CurrentZ - Z) / 28f);
            for (int i = 0; i < 3; i++)
            {
                float full = lights[i].localScale.z, k = near * (i == 0 ? 1f - unwound : i == 1 ? unwound * (1f - undone) : undone);
                lights[i].localScale = P(full * k, full * k, full);
            }
        }

        /// <summary>Loose threads work free all over it, drift out, and are wound back in quickly.</summary>
        void PoseFrays()
        {
            float t = Time.time, amount = Mathf.Clamp01(0.55f + 0.2f * lost + 0.25f * undone) * (State == St.Intro ? 0.4f : 1f);
            for (int i = 0; i < Frays; i++)
            {
                Fray f = frays[i];
                Strand q = strands[f.Strand];
                int link = Mathf.Min(f.Link, q.Left - 1);
                Vector3 root = link >= 0 ? q.Link[link].position : CentrePos;
                float k = Mathf.Repeat(t * f.Rate + f.Phase, 1f), reach = k < 0.7f ? Tunnel.EaseInOut(k / 0.7f) : 1f - Tunnel.EaseInOut((k - 0.7f) / 0.3f);
                Vector3 outward = ((Vector3)(Vector2)(root - CentrePos)).normalized * 0.9f + f.Out * 0.7f + Vector3.back * 0.25f;
                float far = f.Long * reach * (1f + 0.35f * lost + 0.4f * unwound + 0.8f * undone);
                for (int j = 0; j < FrayPoints; j++)
                {
                    float u = j / (FrayPoints - 1f);
                    Vector3 at = root + outward * (far * u) + f.Side * (0.45f * far * u * u * Mathf.Sin(u * 4.5f + f.Phase * 9f - t * 1.4f));
                    loose.Set(i, j, at, 0.1f * (1f - 0.7f * u), Hue, amount * reach * (1f - u) * 0.8f);
                }
            }
            loose.Lay();
        }

        void PoseSky(float dt)
        {
            float ease = 1f - Mathf.Exp(-dt * (dying ? 7f : 2.6f));
            // With no pattern left, no sky it puts back is the right one, and none of them stays.
            int air = mood >= 0 ? mood : undone >= 1f && !dying ? (int)(Time.time / 2.6f) * 5 % Strands : -1;
            if (air >= 0)
            {
                Realms.Air a = Realms.Skies[air];
                sky = weight <= 0.01f ? a.Sky : Color.Lerp(sky, a.Sky, ease);
                haze = Vector2.Lerp(haze, new Vector2(a.From, a.To), ease);
            }
            weight = Mathf.MoveTowards(weight, mood >= 0 ? 0.85f : air >= 0 ? 0.6f : 0f, dt * (air >= 0 ? 1.1f : 0.8f));
            Railscape rail = Railscape.I;
            if (rail == null) return;
            rail.OverrideColor = sky; rail.OverrideStart = haze.x; rail.OverrideEnd = haze.y; rail.OverrideWeight = weight;
        }

        void OnDestroy()
        {
            if (Railscape.I != null) Railscape.I.OverrideWeight = 0f;
            if (country != null) Destroy(country.gameObject);
            loose?.Drop(); pulled?.Drop(); veins?.Drop(); reeled?.Drop();
        }

        protected override void OnHurt(float share) { if (CoreOpen) sway.Kick(P(0f, 0f, 0.5f), Vector3.zero); }

        /// <summary>A knot gives: its strand goes slack and the end of it comes away, piece by piece. A loop gives: the limb snatches itself
        /// back. A seam gives: that length of the wreath swings loose.</summary>
        protected override void OnPartDestroyed(Part p)
        {
            for (int s = 0; s < Strands; s++)
            {
                Strand q = strands[s];
                if (q.Knot == null) continue;
                if (q.Loop == p)
                {
                    if (q.Limb) for (int i = 3; i <= Links; i++) q.At[i].Kick(Forge.Polar(q.Slot, 5f + i, 7f));
                    if (!Alive(q.Strike)) q.Plant = 0f;
                    Effects.I.Debris(q.Seat.position, Realms.Skies[s].Dust, 10, 1.6f);
                    sway.Kick(P(0f, 0f, 2f), P(6f, 0f, q.Way * 10f));
                }
                if (q.Knot != p) continue;
                PullOff(q, 6); PullOff(q, KnotAt + 1);
                q.Chain.Crack(P(-160f, q.Way * 90f, 0f));
                q.Chain.Limp = true;
                foreach (Skeleton.Hinge j in q.Jaws) j.Kick(240f);
                sway.Kick(P(0f, 0f, 1.6f), P(8f, 0f, q.Way * 14f));
                Effects.I.Debris(q.Seat.position, Realms.Skies[s].Dust, 10, 1.3f);
            }
            int seam = seams.IndexOf(p);
            if (seam >= 0) { inner[seam].Limp = true; inner[seam].Droop = 62f; inner[seam].Kick(120f); }
            Bones.Jolt(0.9f);
            while (lost < 2 && !strands[lost].Knot.Alive && !strands[lost + 3].Knot.Alive) Untied();
            if (CoreOpen || lost < 2 || Runs != null || SeamsLeft) return;
            CoreOpen = true;
            settled = 0.6f; shut = 0f;
            Effects.I.Shock(CentrePos, Hue, 18f, 0.6f);
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.6f);
            Juice.I.Shake(0.5f);
        }

        void PullOff(Strand q, int from)
        {
            if (from >= q.Left) return;
            Vector3 at = q.Link[from].position, away = ((Vector3)(Vector2)(at - CentrePos)).normalized;
            q.Left = from;
            Bones.Shed(q.Link[from], away * Random.Range(4f, 7f) + P(0f, 2f, Random.Range(5f, 10f)), 3.2f);
        }

        /// <summary>Both knots of a pair are undone: what stands in the lane lets go, and it comes nearer. After the second it changes.</summary>
        void Untied()
        {
            lost++;
            settled = 1.2f; shut = 0.8f;
            LetGoAll();
            mood = -1;
            Effects.I.Shock(CentrePos, Thread, 12f, 0.5f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.45f);
            Juice.I.Shake(0.7f); Juice.I.Clench(1f);
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>It winds one strand in, flings it out, and the place that strand was made of comes with it: fragments, then the whole.</summary>
        IEnumerator Pull(int realm, StolenReality.Cut how, float hold, int strays)
        {
            shut = 1.1f;
            strands[realm].Throw.Go();
            if (form == 1) { lifted = true; sway.Kick(P(0f, 0f, 2.4f), Vector3.zero); }        // it takes its feet up out of the way of what it throws
            mood = realm;
            country.Call(realm);
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.4f);
            yield return Wait(0.62f);
            Juice.I.Clench(0.7f); Juice.I.Kick(3f); Juice.I.Shake(0.2f);
            var made = reality = StolenReality.Create(G.HazardRoot, realm, how, Me, hold, strays, Behind);
            G.AddHazard(made);
            for (float t = 0f; t < StolenReality.Due + 0.5f && !made.Going; t += Time.deltaTime) yield return null;
            if (!made.Dead && !made.Going) yield return Stitches(3, 0.6f);
            while (made != null && !made.Dead && !made.Going) yield return null;
            if (reality == made) mood = -1;
            yield return Until(made);
            if (form == 1 && !turning) lifted = false;
        }

        /// <summary>Pieces of everywhere, one after another, with no whole to follow: it is looking for the thread.</summary>
        IEnumerator Smattering(int count)
        {
            shut = 0.7f; tug = 1f;
            var made = reality = StolenReality.Create(G.HazardRoot, -1, StolenReality.Cut.None, Me, 0f, count, Behind);
            G.AddHazard(made);
            int next = Random.Range(0, Strands);
            while (made != null && !made.Dead)
            {
                mood = next++ % Strands;
                country.Call(mood);
                yield return Wait(0.8f);
            }
            if (reality == made) mood = -1;
        }

        /// <summary>The signature: the iris opens all the way, and what it looks at comes undone a moment after.</summary>
        IEnumerator Gaze(int looks, float rate)
        {
            Warn();
            float way = Either(1f);
            var made = gaze = UnpickingGaze.Create(G.HazardRoot, Me - way * 0.25f, way * rate, looks == 1 ? 4.3f : 1.75f, looks, () => seat.position, Hue, Rent);
            G.AddHazard(made);
            yield return Until(made);
        }

        /// <summary>Cut ends flicked at you from the tips of the strands, walking round the lane after you.</summary>
        IEnumerator Flicks(int shots, float step, float every)
        {
            float way = Either(1f), a = Me + way * 1.8f;
            int was = form, then = lost;
            tug = 1f;
            yield return Wait(0.6f);
            for (int i = 0; i < shots && On(was, then); i++, a += step * way)
            {
                Shoot(i, a, 15f);
                if (i % 3 == 0) AudioHub.I.Play(Sfx.Flick, 0.4f, 0.6f);
                yield return Wait(every);
            }
        }

        IEnumerator Stitches(int shots, float every)
        {
            int was = form, then = lost;
            for (int i = 0; i < shots && On(was, then); i++)
            {
                if (PlayerReady) Shoot(i, G.Player.Angle, 15f);
                yield return Wait(every);
            }
        }

        void Shoot(int i, float angle, float speed)
        {
            Strand q = strands[i % Strands];
            Vector3 from = q.Limb ? q.Link[Mathf.Min(2, Mathf.Max(0, q.Left - 1))].position : q.Left < Links ? q.Link[Mathf.Max(0, q.Left - 1)].position : q.Tip.position;
            q.Chain.Crack(P(-26f, 0f, 0f));
            Effects.I.Muzzle(from, Hue, 0.6f);
            G.Shots.FireEnemy(from, angle, speed, 1f);
        }

        /// <summary>It draws the whole weave in and lets it go: a ring of force with two gaps, each time further round.</summary>
        IEnumerator Tugs(int count, float every, float step)
        {
            float way = Either(1f), a = Me;
            int was = form, then = lost;
            for (int i = 0; i < count && On(was, then); i++, a += way * step)
            {
                tug = 1f;
                Wave(Hue, 0.85f, 0.75f, 0.42f, a, a + Mathf.PI);
                yield return Wait(every);
            }
        }

        // ---- the Loose Thread's

        /// <summary>Two limbs from opposite sides are laid across the lane and drag along it together; the next two are taken up meanwhile.</summary>
        IEnumerator Rakes(int count)
        {
            int pair = Random.Range(0, 3);
            void Feet(int which, bool down) { strands[Rights[which]].Foot = down; strands[Lefts[which]].Foot = down; }
            Feet(pair, false);
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.5f);
            yield return Wait(0.85f);
            for (int i = 0; i < count && On(1, 2); i++)
            {
                Warn();
                float way = Either(1f), a = Me - way * 0.15f;
                Strand x = strands[Rights[pair]], y = strands[Lefts[pair]];
                if (Mathf.Abs(Tunnel.Delta(x.Slot, a)) > Mathf.PI * 0.5f) (x, y) = (y, x);
                LimbStrike one = LimbStrike.Create(G.HazardRoot, a, way * 0.85f, 1.25f, 1.55f), two = LimbStrike.Create(G.HazardRoot, a + Mathf.PI, way * 0.85f, 1.25f, 1.55f);
                G.AddHazard(one); G.AddHazard(two);
                x.Strike = one; y.Strike = two;
                int next = (pair + 1) % 3;
                yield return Wait(1.6f);
                if (i < count - 1 && On(1, 2)) Feet(next, false);
                yield return Until(one);
                if (!turning) Feet(pair, true);
                pair = next;
            }
            if (!turning) foreach (Strand q in strands) q.Foot = true;
        }
        static readonly int[] Rights = { 0, 1, 5 }, Lefts = { 3, 4, 2 };

        /// <summary>Three threads drawn tight across the lane between its feet, and turned.</summary>
        IEnumerator Weaving()
        {
            Warn();
            loom = ThreadLoom.Create(G.HazardRoot, Either(1f), i => { Strand q = strands[Holder[i]]; return EndOf(q, Mathf.Max(0, q.Left - 1)); }, Hue, Rent);
            G.AddHazard(loom);
            yield return Until(loom);
        }

        /// <summary>It shuts itself over the side of the lane you are on, and looks at you.</summary>
        IEnumerator Close()
        {
            lifted = true;
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.4f);
            yield return Wait(0.8f);
            if (!On(1, 2)) yield break;
            Warn();
            closing = ClosingEye.Create(G.HazardRoot, Me, 1.7f, 1.25f);
            G.AddHazard(closing);
            yield return Until(closing);
            if (turning) yield break;
            lifted = false;
            roamIn = 0f;
        }

        // ---- the Undoing's

        IEnumerator Folding(int rings)
        {
            tug = 1f;
            country.Hurried = 1f;
            fold = FoldedPlaces.Create(G.HazardRoot, rings, Me + Either(0.5f), Behind, Hue);
            G.AddHazard(fold);
            yield return Until(fold);
        }

        IEnumerator Undone(int times)
        {
            float a = Me + Either(0.75f);
            for (int i = 0; i < times && On(2, 2); i++, a += Either(0.9f))
            {
                Warn();
                undoneLane = LaneUndone.Create(G.HazardRoot, a, i == 0 ? 1.6f : 1.35f, Hue, Rent);
                G.AddHazard(undoneLane);
                yield return Until(undoneLane);
            }
        }

        /// <summary>Is it still the same body, with as much of it left?</summary>
        bool On(int body, int untied) => form == body && lost == untied && !turning && State == St.Fight;

        protected override IEnumerator Round()
        {
            while (turning) yield return null;
            int body = form, at = lost;
            if (body == 0 && at == 0)
            {
                yield return Pull(0, StolenReality.Cut.Pillars, 3.4f, 4);
                if (On(body, at)) yield return Gaze(1, 1.35f);
                if (On(body, at)) yield return Pull(3, StolenReality.Cut.Chords, 3.2f, 4);
                if (On(body, at)) yield return Flicks(18, 0.32f, 0.09f);
            }
            else if (body == 0 && at == 1)
            {
                yield return Pull(4, StolenReality.Cut.Arcs, 3.6f, 5);
                if (On(body, at)) yield return Tugs(2, 1.5f, 1f);
                if (On(body, at)) yield return Pull(1, StolenReality.Cut.Pillars, 3.6f, 5);
                if (On(body, at)) yield return Gaze(1, 1.6f);
            }
            else if (body == 1)
            {
                yield return Rakes(2);
                if (On(body, at)) yield return Weaving();
                if (On(body, at)) yield return Close();
                if (On(body, at)) yield return Flicks(16, 0.34f, 0.09f);
                if (On(body, at)) yield return Pull(3, StolenReality.Cut.Chords, 2.8f, 3);
                if (On(body, at)) StepOne();
            }
            else if (body == 2)
            {
                yield return Folding(3);
                if (On(body, at)) yield return Undone(2);
                if (On(body, at)) yield return Smattering(9);
                if (On(body, at)) yield return Gaze(2, 1.1f);
                if (On(body, at)) yield return Pull(2, StolenReality.Cut.Pillars, 3f, 4);
                if (On(body, at)) yield return Tugs(3, 1.45f, 0.9f);
                if (On(body, at)) yield return Pull(5, StolenReality.Cut.Arcs, 3f, 4);
            }
            if (!turning) yield return Wait(0.5f);
        }

        protected override void OnHalved()
        {
            Bones.Jolt(1.4f);
            // Two leaves of the middle iris crack at the pin and hang.
            for (int k = 0; k < 2; k++) { Skeleton.Hinge h = iris[1][k * 3]; h.Limp = true; h.Droop = 24f + 8f * k; h.Kick(180f); }
        }

        /// <summary>
        /// One thread is drawn out of the eye and goes on being drawn. The strands run out from their tips inward and the places in them spill away;
        /// the irises follow leaf by leaf; and when only the knot in the middle is left, that slips too.
        /// </summary>
        protected override IEnumerator Die()
        {
            LetGoAll();
            quiet = true;
            AudioHub.I.Play(Sfx.Ping, 0.8f, 0.4f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f) { Pulled(Tunnel.EaseInOut(t), 1f); yield return null; }
            quiet = false;
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.35f);

            int whole = 0, off = 0, called = -1;
            foreach (Strand q in strands) whole += q.Left;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 3.1f)
            {
                cut = t;
                int due = Mathf.CeilToInt(whole * Mathf.Pow(Mathf.Clamp01(t), 1.5f)), realm = Mathf.Min(Strands - 1, (int)(t * Strands));
                if (realm != called) { called = mood = realm; country.Call(realm); Juice.I.Clench(0.9f); AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.5f + 0.08f * realm); }
                while (off < due) { off++; ShedNext(off); }
                Pulled(1f, 1f);
                Juice.I.Shake(0.03f + 0.07f * t);
                yield return null;
            }
            while (off < whole) { off++; ShedNext(off); }
            for (int i = 0; i < Arcs * 2; i++)
            {
                Transform length = (i % 2 == 0 ? outer : inner)[i / 2].T;
                Bones.Shed(length, (length.position - CentrePos).normalized * 6f + P(0f, 1.5f, 6f), 3f);
                AudioHub.I.Play(Sfx.WallPass, 0.5f, 0.6f + 0.05f * i);
                Pulled(1f, 1f);
                yield return Wait(0.07f);
            }
            for (int i = 0; i < iris.Length; i++)
                foreach (Skeleton.Hinge leaf in iris[i].ToArray())
                {
                    Vector3 away = (leaf.T.position - CentrePos).normalized;
                    Bones.Shed(leaf.T, away * 5f + P(0f, 1.5f, 5f), 3f);
                    AudioHub.I.Play(Sfx.Flick, 0.4f, 0.5f + 0.2f * i);
                    Pulled(1f, 1f);
                    yield return Wait(0.035f);
                }

            // The last knot. It holds for a breath, and then it was never tied.
            quiet = true;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { Pulled(1f, 1f); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
            {
                float left = 1f - Tunnel.EaseInOut(t);
                Core.T.localScale = Vector3.one * (Scale * (1f + undone) * Mathf.Max(0.02f, left));
                Pulled(1f, left);
                yield return null;
            }
            country.LetGo();
            for (int i = 0; i < Strands; i++) country.Call(i);
            country.Hurry = 2.6f;
            mood = -1;
            Juice.I.Flash(new Color(0.94f, 0.9f, 1f), 0.9f);
            Juice.I.Shake(0.9f); Juice.I.Clench(1f); Juice.I.HitStop(0.12f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.4f);
            for (int k = 0; k < 4; k++) Effects.I.Shock(CentrePos, k % 2 == 0 ? Hue : Color.white, 14f + 8f * k, 0.5f + 0.15f * k);
            Breakup.I.Wreck(transform, CentrePos, P(0f, 0f, 4f), 1.6f, 2.1f, 0f, 90, 0f);       // cold: there was never any fire in it
            HideAll();
        }

        /// <summary>The next link in from the tips, of the strand with most left.</summary>
        void ShedNext(int n)
        {
            Strand most = null;
            foreach (Strand q in strands) if (q.Left > 0 && (most == null || q.Left > most.Left)) most = q;
            if (most == null) return;
            Vector3 at = most.Link[most.Left - 1].position;
            PullOff(most, most.Left - 1);
            if (n % 3 != 0) return;
            Effects.I.Sparkle(at, Hue, 5, 1f);
            AudioHub.I.Play(Sfx.Flick, 0.35f, Random.Range(0.4f, 0.8f));
        }

        /// <summary>The thread that undoes it, from the pupil out past you and up; out01 is how far it has come.</summary>
        void Pulled(float out01, float bright)
        {
            Vector3 from = seat.position, to = Vector3.Lerp(from, P(17f, 15f, -9f), out01);
            float t = Time.time;
            for (int s = 0; s < 2; s++)
            {
                for (int k = 0; k < PulledPoints; k++)
                {
                    float u = k / (PulledPoints - 1f), slack = Mathf.Sin(u * Mathf.PI) * (0.25f + 1.6f * (1f - out01));
                    Vector3 at = Vector3.Lerp(from, to, u) + P(Mathf.Sin(u * 23f - t * 19f), Mathf.Cos(u * 19f - t * 17f), 0f) * (0.16f * slack) + Vector3.down * slack;
                    pulled.Set(s, k, at, s == 0 ? 0.42f : 0.12f, s == 0 ? Hue : Color.white, bright * (s == 0 ? 0.45f : 1f) * Mathf.Clamp01((1f - u) * 6f));
                }
            }
            pulled.Lay();
        }
    }

    // ================================================================ thread

    /// <summary>
    /// Many threads of soft light drawn as one mesh (RSG-T296): so many strands of so many points, each point with its own place, width and
    /// colour. They are laid in the world and turned to the camera, with no garbage. They only draw. Drop it with whatever owns it.
    /// </summary>
    sealed class Skein
    {
        readonly int strands, points;
        readonly Vector3[] at, v;
        readonly float[] wide;
        readonly Color[] tint;
        readonly Mesh mesh;
        readonly MeshRenderer r;

        public Skein(Transform on, string name, int strands, int points)
        {
            this.strands = strands; this.points = points;
            int n = strands * points;
            at = new Vector3[n]; wide = new float[n]; v = new Vector3[n * 2]; tint = new Color[n * 2];
            var uv = new Vector2[n * 2];
            var t = new int[strands * (points - 1) * 6];
            for (int i = 0; i < n; i++) { uv[i * 2] = new Vector2(0f, 0.5f); uv[i * 2 + 1] = new Vector2(1f, 0.5f); }
            for (int s = 0, f = 0; s < strands; s++)
                for (int k = 0; k < points - 1; k++, f += 6)
                {
                    int q = (s * points + k) * 2;
                    t[f] = q; t[f + 1] = q + 1; t[f + 2] = q + 2; t[f + 3] = q + 1; t[f + 4] = q + 3; t[f + 5] = q + 2;
                }
            mesh = new Mesh { name = "skein" };
            mesh.MarkDynamic();
            mesh.vertices = v; mesh.uv = uv; mesh.colors = tint; mesh.triangles = t;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            r = MeshKit.Child(on, name, mesh, Signals.Soft, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
        }

        public void Set(int strand, int point, Vector3 where, float width, Color c, float alpha)
        {
            int i = strand * points + point;
            at[i] = where; wide[i] = width;
            c.a = Mathf.Clamp01(alpha);
            tint[i * 2] = tint[i * 2 + 1] = c;
        }

        public void Hide(int strand) { for (int k = 0; k < points; k++) { int i = (strand * points + k) * 2; tint[i].a = tint[i + 1].a = 0f; } }

        public void Lay(float bright = 2f)
        {
            if (r == null) return;
            r.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Vector3 eye = Signals.Eye;
            for (int s = 0; s < strands; s++)
                for (int k = 0; k < points; k++)
                {
                    int i = s * points + k;
                    if (tint[i * 2].a <= 0.002f) { v[i * 2] = v[i * 2 + 1] = at[i]; continue; }
                    Vector3 along = at[k < points - 1 ? i + 1 : i] - at[k > 0 ? i - 1 : i], side = Vector3.Cross(along, at[i] - eye).normalized * (wide[i] * 0.5f);
                    v[i * 2] = at[i] - side; v[i * 2 + 1] = at[i] + side;
                }
            mesh.SetVertices(v);
            mesh.SetColors(tint);
            Signals.Tint(r, Color.white * bright);
        }

        public void Drop() => UnityEngine.Object.Destroy(mesh);
    }

    // ================================================================ the places it has taken

    /// <summary>
    /// What The Unraveling has pulled out of the places of the game (RSG-T296): six stuffs, each a few shapes of piece, and the air each place had.
    /// A piece lies along z, 2.4 long and 1.4 across. Every mesh and material is shared, so nobody who uses one may release it.
    /// </summary>
    static class Realms
    {
        public const int Count = 6;     // ice, reef, lava, city, gears, station: a strand each, and opposite strands go together

        public struct Air { public Color Sky, Dust; public float From, To; }
        public static readonly Air[] Skies =
        {
            new Air { Sky = new Color(0.15f, 0.24f, 0.34f), Dust = new Color(0.6f, 0.8f, 0.95f), From = 36f, To = 170f },
            new Air { Sky = new Color(0.02f, 0.13f, 0.15f), Dust = new Color(0.7f, 0.62f, 0.5f), From = 34f, To = 150f },
            new Air { Sky = new Color(0.22f, 0.05f, 0.02f), Dust = new Color(0.9f, 0.4f, 0.15f), From = 38f, To = 170f },
            new Air { Sky = new Color(0.14f, 0.06f, 0.13f), Dust = new Color(0.6f, 0.52f, 0.48f), From = 40f, To = 190f },
            new Air { Sky = new Color(0.18f, 0.11f, 0.04f), Dust = new Color(0.8f, 0.58f, 0.3f), From = 40f, To = 180f },
            new Air { Sky = new Color(0.07f, 0.09f, 0.12f), Dust = new Color(0.6f, 0.65f, 0.72f), From = 44f, To = 200f }
        };

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 V(float along, float outward) => new Vector2(along, outward);
        static Matrix4x4 M(Vector3 at, Vector3 turn, float scale = 1f) => Matrix4x4.TRS(at, Quaternion.Euler(turn), Vector3.one * scale);
        static Matrix4x4 M(Vector3 at, Vector3 turn, Vector3 scale) => Matrix4x4.TRS(at, Quaternion.Euler(turn), scale);

        /// <summary>One piece of that place; pick chooses among its shapes.</summary>
        public static Transform Chunk(Transform on, int realm, int pick, float scale)
        {
            Transform t = Smith.Node(on, "Piece");
            t.localScale = Vector3.one * scale;
            pick = (pick % 3 + 3) % 3;
            switch (realm)
            {
                case 0: Ice(t, pick); break;
                case 1: Reef(t, pick); break;
                case 2: Lava(t, pick); break;
                case 3: City(t, pick); break;
                case 4: Gears(t, pick); break;
                default: Station(t, pick); break;
            }
            return t;
        }

        static void Ice(Transform t, int pick)
        {
            Mesh shard = Foundry.Hull("realm shard", Smith.Rib(-1.15f, 0.3f, 0.26f, 0.08f), Smith.Rib(-0.55f, 0.98f, 0.84f, 0.26f), Smith.Rib(0.3f, 0.82f, 0.72f, 0.22f), Smith.Rib(1.18f, 0.1f, 0.1f, 0.03f));
            Smith.Bit(t, "Ice", Foundry.Merge("realm ice " + pick, (shard, M(default, P(0f, pick * 180f, pick * 40f))), (shard, M(P(0.32f, 0.18f, -0.2f), P(8f, -14f, 50f + pick * 70f), P(0.56f, 0.56f, 0.8f))),
                (shard, M(P(-0.34f, -0.1f, 0.15f), P(-6f, 166f, 20f), P(0.5f, 0.5f, 0.74f)))), Skins.Of(Surface.Ice, new Color(0.3f, 0.42f, 0.52f), 1.9f, 0.08f));
            Smith.Bit(t, "Old ice", Foundry.Merge("realm old ice " + pick, (shard, M(P(0.05f, -0.36f, 0.1f), P(14f, 8f, pick * 33f), P(0.5f, 0.5f, 0.68f))), (shard, M(P(-0.2f, 0.36f, -0.3f), P(-18f, 20f, 10f), P(0.38f, 0.38f, 0.5f)))),
                Skins.Of(Surface.Ice, new Color(0.13f, 0.25f, 0.42f), 1.4f, 0.22f));
        }

        static void Reef(Transform t, int pick)
        {
            Mesh joint = Foundry.Lathe("realm vertebra", 10, V(-1.18f, 0f), V(-1.18f, 0.48f), V(-0.98f, 0.62f), V(-0.4f, 0.38f), V(0.3f, 0.36f), V(0.96f, 0.6f), V(1.18f, 0.46f), V(1.18f, 0f));
            Mesh spine = Foundry.Rod("realm spine", 5, 0.17f, 0.02f, P(0f, 0.26f, 0.3f), P(0f, 0.5f, 0.12f), P(0f, 0.66f, -0.3f), P(0f, 0.7f, -0.8f));
            Smith.Bit(t, "Bone", Foundry.Merge("realm bone " + pick, (joint, M(default, default)), (spine, M(default, P(0f, 0f, pick * 25f))), (spine, M(default, P(0f, 0f, 120f + pick * 11f))), (spine, M(default, P(0f, 0f, 236f)))),
                Skins.Of(Surface.Hide, new Color(0.42f, 0.38f, 0.31f), 1.5f, 0.05f));
            Mesh branch = Foundry.Rod("realm coral", 5, 0.1f, 0.035f, P(0f, 0.3f, 0f), P(0.07f, 0.46f, 0.1f), P(-0.03f, 0.58f, 0.24f), P(0.08f, 0.7f, 0.3f));
            var many = new (Mesh, Matrix4x4)[7];
            for (int i = 0; i < many.Length; i++) many[i] = (branch, M(P(0f, 0f, -0.75f + i * 0.24f), P(0f, i * 40f, 70f + pick * 60f + i * 21f)));
            Smith.Bit(t, "Coral", Foundry.Merge("realm coral " + pick, many), Skins.Of(Surface.Sand, new Color(0.44f, 0.14f, 0.13f), 0.8f, 0.08f));
        }

        static void Lava(Transform t, int pick)
        {
            Mesh column = Foundry.Lathe("realm column", 6, V(-1f, 0f), V(-1f, 0.26f), V(1f, 0.26f), V(1f, 0f));
            var many = new (Mesh, Matrix4x4)[7];
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI / 3f, high = 0.98f + 0.16f * Mathf.Sin(i * 2.3f + pick * 1.7f);
                many[i] = (column, M(i == 6 ? P(0f, 0f, 0.1f) : P(Mathf.Cos(a) * 0.47f, Mathf.Sin(a) * 0.47f, 0.12f * Mathf.Sin(i * 3.1f + pick)), default, P(1f, 1f, high)));
            }
            Smith.Bit(t, "Basalt", Foundry.Merge("realm basalt " + pick, many), Skins.Of(Surface.Rock, new Color(0.13f, 0.105f, 0.1f), 1.6f, 0.05f));
            Smith.Bit(t, "Melt", Foundry.Lathe("realm melt", 6, V(-0.8f, 0f), V(-0.8f, 0.5f), V(0.8f, 0.5f), V(0.8f, 0f)), Skins.Of(Surface.Molten, new Color(0.7f, 0.25f, 0.06f), 1.2f, 0.8f, new Color(1f, 0.55f, 0.18f) * 1.5f));
        }

        static void City(Transform t, int pick)
        {
            float step = 0.1f + 0.35f * pick;
            Mesh low = Foundry.Hull("realm tower " + pick, Smith.Rib(-1.15f, 1.28f, 1.14f, 0.05f), Smith.Rib(step, 1.28f, 1.14f, 0.05f)), high = Foundry.Hull("realm tower top " + pick, Smith.Rib(step, 0.92f, 0.82f, 0.05f), Smith.Rib(1.12f, 0.92f, 0.82f, 0.05f));
            Smith.Bit(t, "Tower", Foundry.Merge("realm towers " + pick, (low, Matrix4x4.identity), (high, Matrix4x4.identity)), Skins.Of(Surface.Windows, new Color(0.15f, 0.14f, 0.19f), 2.1f, 0.06f, new Color(1f, 0.72f, 0.42f) * 0.9f));
            Mesh ledge = Foundry.Hull("realm ledge", Smith.Rib(-0.07f, 1.4f, 1.25f, 0.06f), Smith.Rib(0.07f, 1.4f, 1.25f, 0.06f)), bar = Foundry.Rod("realm bar", 4, 0.035f, 0.02f, P(0f, 0f, -0.2f), P(0.03f, 0f, 0.05f), P(0.1f, 0.05f, 0.24f)), pier = MeshKit.Box(P(0.12f, 1.2f, 1.1f));
            Smith.Bit(t, "Masonry", Foundry.Merge("realm masonry " + pick, (ledge, M(P(0f, 0f, -1.1f), default)), (ledge, M(P(0f, 0f, step), default)), (ledge, M(P(0f, 0f, 1.08f), default, P(0.7f, 0.7f, 1f))), (pier, M(P(0.6f, 0f, (step - 1.1f) * 0.5f), default, P(1f, 1f, 0.5f + 0.3f * pick))),
                (bar, M(P(0.3f, 0.2f, 1.1f), default)), (bar, M(P(-0.2f, 0.25f, 1.1f), P(0f, 0f, 90f))), (bar, M(P(-0.28f, -0.2f, 1.1f), P(0f, 0f, 200f)))), Skins.Of(Surface.Stone, new Color(0.3f, 0.265f, 0.25f), 1.8f, 0.04f));
        }

        static void Gears(Transform t, int pick)
        {
            Mesh wheel = MeshKit.Keep("realm wheel", () =>
            {
                Mesh disc = Foundry.Lathe("realm disc", 24, V(-0.2f, 0f), V(-0.2f, 0.26f), V(-0.1f, 0.3f), V(-0.1f, 0.46f), V(-0.18f, 0.5f), V(-0.18f, 0.6f), V(0.18f, 0.6f), V(0.18f, 0.5f), V(0.1f, 0.46f), V(0.1f, 0.3f), V(0.2f, 0.26f), V(0.2f, 0f));
                Mesh tooth = Foundry.Hull("realm tooth", Smith.Rib(-0.17f, 0.13f, 0.16f, 0.03f), Smith.Rib(0.17f, 0.13f, 0.16f, 0.03f));
                var many = new (Mesh, Matrix4x4)[13];
                many[0] = (disc, Matrix4x4.identity);
                for (int i = 0; i < 12; i++) many[i + 1] = (tooth, Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, i * 30f)) * Foundry.At(0f, 0.64f, 0f));
                return Foundry.Merge("realm wheel whole", many);
            });
            Smith.Bit(t, "Wheels", Foundry.Merge("realm wheels " + pick, (wheel, M(P(0f, 0f, -0.72f + 0.1f * pick), P(0f, 0f, pick * 9f))), (wheel, M(P(0f, 0f, 0.02f), P(0f, 0f, 15f), P(0.74f, 0.74f, 1f))), (wheel, M(P(0f, 0f, 0.72f - 0.08f * pick), P(0f, 0f, 7f), P(0.96f, 0.96f, 1.1f)))),
                Skins.Of(Surface.Plate, new Color(0.38f, 0.25f, 0.115f), 1.3f, 0.05f));
            Smith.Bit(t, "Shaft", Foundry.Lathe("realm shaft", 10, V(-1.2f, 0f), V(-1.2f, 0.2f), V(-1.1f, 0.26f), V(-0.95f, 0.26f), V(-0.95f, 0.18f), V(0.95f, 0.18f), V(0.95f, 0.26f), V(1.1f, 0.26f), V(1.2f, 0.2f), V(1.2f, 0f)), Skins.Of(Surface.Plate, new Color(0.13f, 0.125f, 0.14f), 1f, 0.03f));
        }

        static void Station(Transform t, int pick)
        {
            Mesh box = Foundry.Hull("realm bulkhead", Smith.Rib(-1.18f, 1f, 0.8f, 0.18f), Smith.Rib(1.18f, 1f, 0.8f, 0.18f)), frame = Foundry.Hull("realm frame", Smith.Rib(-0.09f, 1.32f, 1.1f, 0.24f), Smith.Rib(0.09f, 1.32f, 1.1f, 0.24f));
            Smith.Bit(t, "Bulkhead", Foundry.Merge("realm bulkheads", (box, Matrix4x4.identity), (frame, Foundry.At(0f, 0f, -1.05f)), (frame, Foundry.At(0f, 0f, 0f)), (frame, Foundry.At(0f, 0f, 1.05f))), Skins.Of(Surface.Plate, new Color(0.27f, 0.285f, 0.32f), 1.9f, 0.04f));
            Mesh strip = MeshKit.Box(P(1.06f, 0.05f, 0.3f));
            Smith.Bit(t, "Stripe", Foundry.Merge("realm stripes", (strip, Foundry.At(0f, 0.41f, 0.72f)), (strip, Foundry.At(0f, -0.41f, 0.72f))), Skins.Of(Surface.Hazard, new Color(0.5f, 0.34f, 0.08f), 0.8f, 0.08f));
            Material pale = Skins.Of(Surface.Plate, new Color(0.4f, 0.41f, 0.44f), 1.2f, 0.04f);
            if (pick == 0) Kitbash.Of("SpaceExcalibur_Armor_02").Coat(pale).Fill(0.2f, 0.72f, 0.84f).Put(t, P(0.52f, 0f, -0.52f));
            else if (pick == 1) Kitbash.Of("HyperFalcon_Vents").Coat(pale).Fill(0.72f, 0.16f, 0.8f).Put(t, P(0f, 0.42f, -0.52f));
            else Kitbash.Of("VoidWhale_Parts_Pipe").Coat(pale).Fill(0.24f, 2.2f, 0.24f).Put(t, P(-0.52f, 0.1f, 0f), P(90f, 0f, 0f));
        }
    }

    /// <summary>
    /// The country round the last fight (RSG-T296): when The Unraveling pulls a place out, great pieces of it come out of the haze and stream by
    /// outside the lane, and stop coming when it lets the place go. They are always in the distance first and are never nearer than 13. For its
    /// last body they are caught: each place becomes a hoop of six pieces standing round the lane, threaded together, and every hoop turns
    /// through its own middle, so that the whole is forever folding in at the front and out at the back.
    /// </summary>
    sealed class Country : MonoBehaviour
    {
        const int Each = 6, Points = 37;
        const float Round = 26f, Across = 9.5f, Deep = 13f, Middle = 38f;
        sealed class Piece { public Transform T; public Vector3 At, Axis, Speed; public float Turn, Rate; }
        readonly Piece[,] all = new Piece[Realms.Count, Each];
        Skein web;
        bool caught, shown;
        float held, folded, turned;
        /// <summary>Over 1, everything is let go and rushes by.</summary>
        public float Hurry = 1f;
        /// <summary>Set to 1 for a moment's quicker folding.</summary>
        public float Hurried;

        public static Country Create(Transform parent)
        {
            var c = new GameObject("Country").AddComponent<Country>();
            c.transform.SetParent(parent, false);
            for (int r = 0; r < Realms.Count; r++)
                for (int i = 0; i < Each; i++)
                {
                    var p = c.all[r, i] = new Piece { T = Realms.Chunk(c.transform, r, i, 3.2f + 0.45f * (i * 5 % Each)), Axis = Random.onUnitSphere, Turn = Random.value * 360f, Rate = Random.Range(4f, 14f) };
                    p.T.gameObject.SetActive(false);
                }
            c.web = new Skein(c.transform, "Hoops", Realms.Count, Points);
            return c;
        }

        /// <summary>A train of that place's pieces sets out from beyond the haze; any still on their way are left alone.</summary>
        public void Call(int realm)
        {
            if (caught) return;
            float first = Random.value * Tunnel.TwoPi;
            for (int i = 0; i < Each; i++)
            {
                Piece p = all[realm, i];
                if (p.T.gameObject.activeSelf) continue;
                p.At = Forge.Polar(first + i * 2.4f, Random.Range(21f, 32f), 150f + i * 26f);
                p.T.gameObject.SetActive(true);
                p.T.localPosition = p.At;
            }
        }

        /// <summary>Every piece there is comes, and is caught on its way.</summary>
        public void Gather()
        {
            for (int r = 0; r < Realms.Count; r++) Call(r);
            foreach (Piece p in all) p.Speed = Vector3.back * 60f;
            caught = true;
        }

        /// <summary>They are let go, and go on down the lane outside it.</summary>
        public void LetGo() => caught = false;

        /// <summary>A place on a hoop: round is how far round its own middle.</summary>
        Vector3 On(int realm, float round)
        {
            float a = realm * Tunnel.TwoPi / Realms.Count + turned + 0.34f * Mathf.Sin(round), wave = 1f + 0.08f * Mathf.Sin(folded * 0.7f + realm * 2f);
            return Forge.Polar(a, (Round + Across * Mathf.Cos(round)) * wave, Middle + Deep * Mathf.Sin(round));
        }

        public void Tick(float dt)
        {
            Railscape rail = Railscape.I;
            float by = (rail != null ? rail.Speed : 40f) * Hurry * dt;
            held = Mathf.MoveTowards(held, caught ? 1f : 0f, dt * (caught ? 0.3f : 1.5f));
            Hurried = Mathf.MoveTowards(Hurried, 0f, dt * 0.4f);
            folded += dt * held * (0.42f + 0.5f * Hurried);
            turned += dt * held * 0.07f;
            for (int r = 0; r < Realms.Count; r++)
                for (int i = 0; i < Each; i++)
                {
                    Piece p = all[r, i];
                    if (!p.T.gameObject.activeSelf) continue;
                    p.Turn += p.Rate * dt;
                    if (caught && dt > 0f)
                    {
                        float round = i * Tunnel.TwoPi / Each + folded + r * 0.5f;
                        // One already past the hoops comes back to them outside the lane.
                        p.At = Vector3.SmoothDamp(p.At, On(r, round), ref p.Speed, 0.65f, 150f, dt);
                        p.T.localPosition = p.At;
                        Vector3 next = On(r, round + 0.15f) - On(r, round);
                        p.T.localRotation = Quaternion.Slerp(p.T.localRotation, Quaternion.LookRotation(next, Forge.Polar(Tunnel.AngleOf(p.At), 1f)) * Quaternion.Euler(0f, 0f, p.Turn), 1f - Mathf.Exp(-3f * dt));
                        continue;
                    }
                    p.At.z -= by;
                    if (p.At.z < Tunnel.CameraZ - 12f) { p.T.gameObject.SetActive(false); continue; }
                    Vector2 across = p.At;
                    if (across.magnitude < 22f) { across = across.normalized * Mathf.MoveTowards(across.magnitude, 22f, dt * 34f); p.At.x = across.x; p.At.y = across.y; }
                    p.T.localPosition = p.At + (rail != null ? rail.Bend(p.At.z) : Vector3.zero);
                    p.T.localRotation = Quaternion.AngleAxis(p.Turn, p.Axis);
                }
            if (held <= 0f)
            {
                if (!shown) return;
                shown = false;
                for (int r = 0; r < Realms.Count; r++) web.Hide(r);
                web.Lay();
                return;
            }
            shown = true;
            for (int r = 0; r < Realms.Count; r++)
            {
                Color hue = Color.Lerp(Realms.Skies[r].Dust, Color.white, 0.2f);
                for (int k = 0; k < Points; k++)
                {
                    float round = k * Tunnel.TwoPi / (Points - 1);
                    web.Set(r, k, On(r, round), 0.42f, hue, held * (0.3f + 0.25f * Mathf.Sin(round * 3f - folded * 5f)));
                }
            }
            web.Lay(1.6f);
        }

        void OnDestroy() => web?.Drop();
    }

    /// <summary>
    /// A place thrown across the lane (RSG-T296). Fragments of it are drawn out on threads from behind the boss and hang scattered while a few
    /// come loose and fly down the lane; then they gather into the whole, which comes down onto the ring, stands and turns; then it is unpicked and
    /// drawn back in piece by piece. Every piece is solid the whole time, and is only ever near the ring when it is said to be.
    /// </summary>
    public sealed class StolenReality : Hazard
    {
        public enum Cut { None, Pillars, Chords, Arcs }

        /// <summary>How long after it is thrown the whole stands on the ring.</summary>
        public const float Due = 2.8f;
        const float Gather = 11f, Slide = 0.75f, Early = 0.25f, Late = 0.75f, StrayPace = 18f, StrayFrom = 18f, StrayReach = 1.15f;
        const int Points = 9;

        sealed class Stand { public float From, Rate, Swing, Lo, Hi, Side, Half; public bool Arc; }      // a box from Lo to Hi and Side either way of its line, or an arc of half-angle Half from Lo to Hi out
        sealed class Bit { public Transform T; public Stand On; public Vector3 Rest, Hang, Axis, Left; public Quaternion Lie; public float Delay, Size; public bool Gone, Away; }
        sealed class Stray { public Transform T; public Vector3 Axis; public float Angle, Arrives, Delay; public int Hp = 3, Realm; }

        readonly List<Stand> stands = new List<Stand>();
        readonly List<Bit> bits = new List<Bit>();
        readonly List<Stray> strays = new List<Stray>();
        readonly List<MeshRenderer> marks = new List<MeshRenderer>();
        Transform markNode;
        Skein threads;
        Func<Vector3> home;
        Color hue;
        float age, end, over;
        bool struck, cleared;

        /// <summary>It has begun to be taken back.</summary>
        public bool Going => age >= end;

        /// <summary>realm -1 is a piece of each in turn, for strays only. home is where its threads run to, behind the boss.</summary>
        public static StolenReality Create(Transform parent, int realm, Cut cut, float at, float hold, int strayCount, Func<Vector3> home)
        {
            var go = new GameObject("Stolen Reality");
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<StolenReality>();
            h.home = home;
            h.hue = realm < 0 ? new Color(0.72f, 0.66f, 1f) : Color.Lerp(Realms.Skies[realm].Dust, Color.white, 0.25f);
            h.markNode = Smith.Node(go.transform, "Marks");
            h.end = cut == Cut.None ? 0f : Due + hold;
            float way = Random.value < 0.5f ? 1f : -1f;
            switch (cut)
            {
                case Cut.Pillars: h.Pillars(realm, realm == 2 ? 5 : realm == 1 ? 3 : 4, at, way); break;
                case Cut.Chords: h.Chords(realm, at, way); break;
                case Cut.Arcs: h.Arcs(realm, realm == 5 ? 1.15f : 1f, at, way * (realm == 5 ? 0.45f : 0.75f)); break;
            }
            for (int i = 0; i < strayCount; i++)
            {
                int of = realm < 0 ? i % Realms.Count : realm;
                var s = new Stray { Realm = of, T = Realms.Chunk(go.transform, of, i, 0.8f), Axis = Random.onUnitSphere, Angle = Tunnel.Wrap(at + i * 2.4f), Arrives = 1.45f + i * (cut == Cut.None ? 0.42f : 0.18f), Delay = 0.06f * i };
                h.strays.Add(s);
                h.over = Mathf.Max(h.over, s.Arrives + 1f);
            }
            h.over = Mathf.Max(h.over, h.end + 1.5f);
            h.threads = new Skein(go.transform, "Threads", h.bits.Count + h.strays.Count, Points);
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.9f);
            h.Draw(0f);
            return h;
        }

        // ---------------------------------------------------------------- what it is made of

        void Add(int realm, Stand on, Vector3 rest, Quaternion lie, float size)
        {
            float a = Tunnel.AngleOf(Quaternion.Euler(0f, 0f, on.From * Mathf.Rad2Deg) * rest) + Random.Range(-0.35f, 0.35f);
            bits.Add(new Bit
            {
                T = Realms.Chunk(transform, realm, bits.Count, size), On = on, Rest = rest, Lie = lie * Quaternion.Euler(0f, 0f, Random.Range(0, 4) * 90f), Size = size,
                Hang = Forge.Polar(a, Random.Range(12.5f, 18f), Random.Range(12f, 26f)), Axis = Random.onUnitSphere, Delay = Random.Range(0f, 0.6f)
            });
        }

        void Marked(float angle, float half)
            => marks.Add(MeshKit.Child(markNode, "Mark", MeshKit.Arc(0.95f, 1.05f, -half, half * 2f, Mathf.Max(2, Mathf.CeilToInt(half * 8f)), 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, angle * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>());

        /// <summary>Pillars from outside the lane in toward its middle: ice and basalt go round, ribs of bone swing to and fro.</summary>
        void Pillars(int realm, int count, float at, float way)
        {
            const float size = 1.3f, step = 2.85f;
            for (int i = 0; i < count; i++)
            {
                var s = new Stand { From = Tunnel.Wrap(at + (i + 0.5f) * Tunnel.TwoPi / count), Rate = realm == 1 ? 0f : way * (realm == 2 ? 0.35f : 0.5f), Swing = realm == 1 ? way * 0.75f : 0f, Lo = 3.6f, Hi = 15.4f, Side = 0.7f * size };
                stands.Add(s);
                for (int k = 0; k < 4; k++) Add(realm, s, new Vector3(5.15f + k * step, 0f, 0f), Quaternion.LookRotation(Vector3.right, Vector3.back), size);
                Marked(s.From, 0.14f);
            }
        }

        /// <summary>Two fallen towers laid across the lane side by side; there is room between them and outside either.</summary>
        void Chords(int realm, float at, float way)
        {
            const float size = 1.35f, off = 4.2f, step = 3.05f;
            float first = at + Mathf.PI * 0.5f, end = Mathf.Acos(off / Tunnel.RingRadius);
            for (int i = 0; i < 2; i++)
            {
                var s = new Stand { From = Tunnel.Wrap(first + i * Mathf.PI), Rate = way * 0.22f, Lo = off - 0.7f * size, Hi = off + 0.7f * size, Side = 4f * step };
                stands.Add(s);
                for (int k = 0; k < 8; k++) Add(realm, s, new Vector3(off, (k - 3.5f) * step, 0f), Quaternion.LookRotation(Vector3.up, Vector3.back), size);
                Marked(s.From + end, 0.15f); Marked(s.From - end, 0.15f);
            }
        }

        /// <summary>Two curved walls, a train of gears or a pair of bulkheads, with an opening at either end that goes round with them.</summary>
        void Arcs(int realm, float half, float at, float rate)
        {
            for (int i = 0; i < 2; i++)
            {
                var s = new Stand { Arc = true, From = Tunnel.Wrap(at + Mathf.PI * (0.5f + i)), Rate = rate, Lo = 7.1f, Hi = 10.8f, Half = half };
                stands.Add(s);
                for (int row = 0; row < 2; row++)
                {
                    float r = row == 0 ? 8.05f : 9.8f, size = r * 2f * half / 6f / 2.4f;
                    for (int k = 0; k < 6; k++)
                    {
                        float a = ((k + 0.5f) / 6f * 2f - 1f) * half;
                        Add(realm, s, Forge.Polar(a, r), Quaternion.LookRotation(Forge.Polar(a + Mathf.PI * 0.5f, 1f), Vector3.back), size);
                    }
                }
                Marked(s.From, half);
            }
        }

        // ---------------------------------------------------------------- where it is

        float AngleAt(Stand s, float at)
        {
            float t = Mathf.Clamp(at, Due, Mathf.Max(Due, end)) - Due;
            if (s.Swing != 0f) return s.From + s.Swing * Mathf.Sin(t * 1.15f) * Mathf.Clamp01(t);
            return s.From + s.Rate * (t < 1f ? t * t * 0.5f : t - 0.5f);
        }

        /// <summary>Is a hull this wide, here (both in ring radii), in it at that moment of its life?</summary>
        bool Hits(Vector2 p, float hull, float at)
        {
            p *= Tunnel.RingRadius; hull *= Tunnel.RingRadius;
            if (at > Due - Early && at < end + Late)
                foreach (Stand s in stands)
                {
                    float a = AngleAt(s, at);
                    if (s.Arc)
                    {
                        float r = p.magnitude;
                        if (r > s.Lo - hull && r < s.Hi + hull && Mathf.Abs(Tunnel.Delta(a, Mathf.Atan2(p.y, p.x))) < s.Half + hull / Mathf.Max(1f, r)) return true;
                        continue;
                    }
                    float c = Mathf.Cos(a), n = Mathf.Sin(a), x = p.x * c + p.y * n, y = p.y * c - p.x * n;
                    if (x > s.Lo - hull && x < s.Hi + hull && Mathf.Abs(y) < s.Side + hull) return true;
                }
            foreach (Stray s in strays)
                if (s.Hp > 0 && Mathf.Abs(s.Arrives - at) * StrayPace < 2.6f && ((Vector2)Tunnel.Ring(s.Angle) - p).magnitude < StrayReach + hull) return true;
            return false;
        }

        /// <summary>Take it back now, whatever it was doing.</summary>
        public void LetGo()
        {
            if (Going) return;
            end = age;
            over = Mathf.Max(age + 1.5f, 0f);
            foreach (Stray s in strays) if (s.Hp > 0) over = Mathf.Max(over, s.Arrives + 1f);
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            if (!struck && stands.Count > 0 && age >= Due && age < end) { struck = true; AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.7f); Juice.I.Shake(0.35f); }
            if (!cleared && struck && Going) { cleared = true; AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.7f); if (game.Player.Alive) game.AddScore(300, game.Player.Position); }
            Draw(dt);
            PlayerShip ship = game.Player;
            // The skin of every piece is solid by itself; this is for a hull that would slip between two.
            if (ship.Alive && struck && !Going && Hits((Vector2)ship.Position / Tunnel.RingRadius, 0.02f, age)) game.PlayerCrash();
            if (age >= over) Remove();
        }

        void Draw(float dt)
        {
            Vector3 from = home();
            bool blink = Mathf.Repeat(age * Mathf.Lerp(4f, 12f, age / Due), 1f) < 0.55f;
            foreach (MeshRenderer m in marks) m.enabled = age > 0.9f && age < Due && !Going && blink;
            float u = Mathf.Clamp01((age - (Due - Slide)) / Slide), z = Gather * (1f - u * u);
            for (int i = 0; i < bits.Count; i++)
            {
                Bit b = bits[i];
                if (b.Gone) continue;
                float out01 = Tunnel.EaseOut((age - b.Delay) / 0.85f), join = Tunnel.EaseInOut((age - 1.2f - b.Delay) / 0.75f), taut;
                Vector3 at;
                if (age < end + b.Delay * 0.6f)
                {
                    Quaternion stand = Quaternion.Euler(0f, 0f, AngleAt(b.On, age) * Mathf.Rad2Deg);
                    Vector3 hang = b.Hang + b.Axis * (0.5f * Mathf.Sin(age * 1.7f + i));
                    at = Vector3.Lerp(Vector3.Lerp(from, hang, out01), stand * b.Rest + Vector3.forward * z, join);
                    b.T.SetPositionAndRotation(at, Quaternion.Slerp(Quaternion.AngleAxis(age * 75f + i * 40f, b.Axis), stand * b.Lie, join));
                    b.T.localScale = Vector3.one * (b.Size * Mathf.Lerp(0.3f, 1f, out01));
                    taut = Mathf.Lerp(0.75f, 0.28f, u);
                }
                else
                {
                    if (!b.Away) { b.Away = true; b.Left = b.T.position; }
                    // It is plucked off the ring and drawn straight back down its thread.
                    float k = Mathf.Clamp01((age - end - b.Delay * 0.6f) / 0.85f), e = k * k;
                    if (k >= 1f) { b.Gone = true; b.T.gameObject.SetActive(false); threads.Hide(i); continue; }
                    at = Vector3.Lerp(b.Left, from, e);
                    b.T.position = at;
                    b.T.Rotate(b.Axis, 220f * k * dt, Space.World);
                    b.T.localScale = Vector3.one * (b.Size * Mathf.Lerp(1f, 0.3f, e));
                    taut = 0.9f;
                }
                Tether(i, from, at, taut * out01, 1f - 0.8f * join);
            }
            for (int i = 0; i < strays.Count; i++)
            {
                Stray s = strays[i];
                int line = bits.Count + i;
                float ahead = (s.Arrives - age) * StrayPace;
                if (s.Hp <= 0 || ahead < -15f) { if (s.T.gameObject.activeSelf) { s.T.gameObject.SetActive(false); threads.Hide(line); } continue; }
                float out01 = Tunnel.EaseOut((age - s.Delay) / 0.4f);
                Vector3 at = ahead > StrayFrom ? Vector3.Lerp(from, Tunnel.Point(s.Angle, StrayFrom, 1f), out01) : Tunnel.Point(s.Angle, Mathf.Max(0f, ahead)) + Vector3.forward * Mathf.Min(0f, ahead);
                s.T.SetPositionAndRotation(at, Quaternion.AngleAxis(age * 190f + i * 70f, s.Axis));
                s.T.localScale = Vector3.one * (0.8f * Mathf.Lerp(0.3f, 1f, out01));
                Tether(line, from, at, 0.6f * Mathf.Clamp01((ahead + 6f) / 12f), 0.6f);
            }
            threads.Lay();
        }

        void Tether(int line, Vector3 from, Vector3 to, float bright, float slack)
        {
            for (int k = 0; k < Points; k++)
            {
                float u = k / (Points - 1f), bow = Mathf.Sin(u * Mathf.PI) * slack;
                Vector3 at = Vector3.Lerp(from, to, u) + new Vector3(Mathf.Sin(age * 2.3f + line * 1.7f + u * 5f), Mathf.Cos(age * 1.9f + line * 2.9f + u * 4f), 0f) * (0.7f * bow);
                threads.Set(line, k, at, 0.09f, hue, bright * Mathf.Clamp01(u * 4f) * 0.8f);
            }
        }

        // ---------------------------------------------------------------- what the autopilot is told

        public override bool Threatens(float angle, float within)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            int steps = Mathf.Clamp(Mathf.CeilToInt(within / 0.09f), 1, 24);
            for (int i = 0; i <= steps; i++) if (Hits(p, HullHalf / Tunnel.RingRadius + 0.03f, age + within * i / steps)) return true;
            return false;
        }

        /// <summary>Once the strays have gone by: the middle of the opening it is in, if it is near one of the sides.</summary>
        public override float LaneAt(float angle)
        {
            if (stands.Count == 0 || age < Due - 0.6f || Going) return float.NaN;
            const float step = 0.08f;
            float at = Mathf.Max(Due, age + 0.12f), lo = 0f, hi = 0f;
            bool Shut(float a) => Hits(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 0.12f, at);
            if (Shut(angle))
            {
                for (float off = step; off < Mathf.PI; off += step)
                {
                    if (!Shut(angle + off)) return Tunnel.Wrap(angle + off + 0.2f);
                    if (!Shut(angle - off)) return Tunnel.Wrap(angle - off - 0.2f);
                }
                return float.NaN;
            }
            while (hi < 0.6f && !Shut(angle + hi + step)) hi += step;
            while (lo < 0.6f && !Shut(angle - lo - step)) lo += step;
            return Mathf.Min(lo, hi) > 0.2f ? float.NaN : Tunnel.Wrap(angle + (hi - lo) * 0.5f);
        }

        /// <summary>A stray can be shot to pieces; the whole can't.</summary>
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (Stray s in strays)
            {
                float ahead = (s.Arrives - age) * StrayPace;
                if (s.Hp <= 0 || ahead < 1f || ahead > StrayFrom || prevZ > ahead + 1f || z < ahead - 1f || Mathf.Abs(Tunnel.Delta(s.Angle, angle)) > 0.17f) continue;
                s.Hp -= damage;
                Effects.I.Sparks(s.T.position, hue, 3);
                AudioHub.I.Play(Sfx.Hit, 0.4f, 1.2f);
                if (s.Hp > 0) return true;
                Effects.I.Debris(s.T.position, Realms.Skies[s.Realm].Dust, 8, 1.1f);
                AudioHub.I.Play(Sfx.Boom, 0.5f, 1.3f);
                game.AddScore(100, s.T.position);
                return true;
            }
            return false;
        }

        // The pieces share their meshes with everything else made of them: only the marks and the threads are its own.
        void OnDestroy() { if (markNode != null) MeshKit.ReleaseOwned(markNode.gameObject); threads?.Drop(); }
    }

    /// <summary>
    /// The Unraveling's gaze (RSG-T296). Its look goes round part of the ring, one way, or two looks from opposite sides. The look itself does no
    /// harm: what it has passed over lifts off the lane in threads, and a moment later that stretch comes open and is deadly until it has
    /// closed again. So go on ahead of it out of its path, or stand where it never looked, or roll across once it is by. It is not solid.
    /// </summary>
    public sealed class UnpickingGaze : Standing
    {
        const float Half = 0.2f, Wind = 1f, Fuse = 0.85f, Open = 1.3f, Heal = 0.35f;
        const int Sight = 16, SightPoints = 7, FibrePoints = 7, SeamPoints = 36;

        float start, way, rate, sweep, stopped = float.MaxValue;
        int fibres;
        Func<Vector3> pupil;
        Color thread, rent;
        Skein sight, lifted, seams;
        public int Looks { get; private set; }

        /// <summary>rate is signed; sweep is how far each look goes, and what is left between them is never touched.</summary>
        public static UnpickingGaze Create(Transform parent, float start, float rate, float sweep, int looks, Func<Vector3> pupil, Color thread, Color rent)
        {
            float pace = Mathf.Max(0.3f, Mathf.Abs(rate));
            UnpickingGaze g = New<UnpickingGaze>(parent, "Gaze", Wind + Fuse, sweep / pace + Open, false);
            g.start = start; g.way = Mathf.Sign(rate); g.rate = pace; g.sweep = sweep; g.Looks = looks; g.pupil = pupil; g.thread = thread; g.rent = rent;
            g.fibres = Mathf.CeilToInt((sweep + 2f * Half) * 26f);
            g.sight = new Skein(g.transform, "Sight", Sight * looks, SightPoints);
            g.lifted = new Skein(g.transform, "Lifted threads", g.fibres * looks, FibrePoints);
            g.seams = new Skein(g.transform, "Seam", looks * 2, SeamPoints);
            g.Draw(0f);
            return g;
        }

        /// <summary>Where the first look rests now.</summary>
        public float At => Tunnel.Wrap(start + way * Gone(Age));
        float Gone(float at) => Mathf.Clamp((at - Wind) * rate, 0f, sweep);
        /// <summary>When a place this far along the sweep is looked at.</summary>
        float SeenAt(float along) => Wind + Mathf.Clamp(along, 0f, sweep) / rate;

        /// <summary>It is called off: what is open closes, and nothing more opens.</summary>
        public void LetGo() { if (stopped < float.MaxValue || Age >= LiveTo) return; stopped = Age; WarnTime = Mathf.Min(WarnTime, Age); Hold = Age - WarnTime; }

        /// <summary>How far along a look's sweep this angle is, from -Half to sweep + Half if it is on it at all.</summary>
        bool Along(float angle, int look, out float x)
        {
            x = Mathf.Repeat(way * (angle - start - look * Tunnel.TwoPi / Looks) + Half, Tunnel.TwoPi) - Half;
            return x < sweep + Half;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            if (r < 0.72f || r > 1.35f) return false;
            float a = Mathf.Atan2(p.y, p.x);
            for (int i = 0; i < Looks; i++)
                for (int e = -1; e <= 1; e++)
                {
                    if (!Along(a + e * hull / r, i, out float x)) continue;
                    float since = at - SeenAt(x) - Fuse;
                    if (since >= 0f && since < Open) return true;
                }
            return false;
        }

        /// <summary>On a stretch it is about to open: back out where the look began, if that is near, or on ahead and out past where it ends.</summary>
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            for (int i = 0; i < Looks; i++)
            {
                if (!Along(angle, i, out float x)) continue;
                float left = SeenAt(x) + Fuse - Age;
                if (left < 0f || left > 1.6f) continue;
                if (x < 0.6f && left > 0.5f) return Tunnel.Wrap(angle - way * (x + Half + 0.3f));      // only just inside: back out of it
                return Tunnel.Wrap(angle + way * Mathf.Min(1.2f, sweep + Half + 0.3f - x));
            }
            return float.NaN;
        }

        /// <summary>One thread standing out of the lane: rise as it lifts, open as the lane does, shut as it lies down again.</summary>
        internal static void Fibre(Skein on, int line, int f, float a, float rise, float open, float shut, float fade, Color thread, Color rent, float t)
        {
            float odd = Mathf.Repeat(f * 0.618f, 1f), side = f % 2 == 0 ? 1f : -1f;
            float tall = (0.5f + 1.1f * odd) * (0.5f * rise + 0.9f * open) * (1f - shut), bright = Mathf.Lerp(0.18f + 0.4f * rise, 1f, open) * (1f - shut) * fade;
            Color c = Color.Lerp(thread, rent, open);
            Vector3 root = Forge.Polar(a, Tunnel.RingRadius, (odd - 0.4f) * 2.5f);
            for (int k = 0; k < FibrePoints; k++)
            {
                float u = k / (FibrePoints - 1f), curl = Mathf.Sin(u * 3.4f + f + t * (2f + 9f * open)) * 0.35f * u * tall;
                Vector3 at = root + Forge.Polar(a, side * 1.7f * tall * u) + Forge.Polar(a + Mathf.PI * 0.5f, curl) + Vector3.forward * (2.4f * tall * u * u);
                on.Set(line, k, at, Mathf.Lerp(0.1f, 0.24f, open) * (1f - 0.8f * u), c, bright * (1f - 0.8f * u));
            }
        }

        protected override void Draw(float dt)
        {
            bool off = stopped < float.MaxValue;
            float now = off ? stopped : Age, fade = 1f - Left01, wind = Tunnel.EaseInOut(Age / Wind), t = Age;
            Vector3 from = pupil();
            bool looking = !off && now < Wind + sweep / rate + 0.25f;
            for (int i = 0; i < Looks; i++)
            {
                float turned = start + i * Tunnel.TwoPi / Looks, mid = Gone(now);
                // The look: fine threads from the pupil to the lane, never a cone of light.
                for (int s = 0; s < Sight; s++)
                {
                    int line = i * Sight + s;
                    if (!looking) { sight.Hide(line); continue; }
                    float across = ((s + 0.5f) / Sight * 2f - 1f) * Half, a = turned + way * (mid + across), lit = (0.22f + 0.3f * Mathf.PerlinNoise(t * 5f, s * 3.7f)) * wind;
                    Vector3 to = Forge.Polar(a, Tunnel.RingRadius * (0.94f + 0.13f * Mathf.Repeat(s * 0.618f, 1f)));
                    for (int k = 0; k < SightPoints; k++)
                    {
                        float u = k / (SightPoints - 1f);
                        Vector3 at = Vector3.Lerp(from, Vector3.Lerp(from, to, wind), u) + new Vector3(Mathf.Sin(t * 3f + s + u * 6f), Mathf.Cos(t * 2.6f + s * 2f + u * 5f), 0f) * (0.12f * Mathf.Sin(u * Mathf.PI));
                        sight.Set(line, k, at, 0.07f + 0.05f * u, thread, lit * (0.4f + 0.6f * u));
                    }
                }
                // What it has looked at: threads standing out of the lane, pale while they lift, then the colour of the rent.
                for (int f = 0; f < fibres; f++)
                {
                    int line = i * fibres + f;
                    float x = (f + 0.5f) / fibres * (sweep + 2f * Half) - Half, since = now - SeenAt(x);
                    if (since <= 0f || since > Fuse + Open + Heal) { lifted.Hide(line); continue; }
                    Fibre(lifted, line, f, turned + way * x, Mathf.Clamp01(since / Fuse), Mathf.Clamp01((since - Fuse) / 0.1f), Mathf.Clamp01((since - Fuse - Open) / Heal), fade, thread, rent, t);
                }
                // The rent itself: a torn bright seam along exactly the stretch that kills.
                float head = Mathf.Min(sweep + Half, (now - Wind - Fuse) * rate), tail = (now - Wind - Fuse - Open) * rate;
                if (now >= Wind + Fuse + sweep / rate) head = sweep + Half;
                if (tail < 0f) tail = -Half;
                bool rents = !off && now >= Wind + Fuse && tail < sweep && head > tail;
                for (int e = 0; e < 2; e++)
                {
                    int line = i * 2 + e;
                    if (!rents) { seams.Hide(line); continue; }
                    for (int k = 0; k < SeamPoints; k++)
                    {
                        float u = k / (SeamPoints - 1f), x = Mathf.Lerp(tail, head, u), tear = Mathf.PerlinNoise(x * 9f + e * 20f, t * 4f) - 0.5f;
                        seams.Set(line, k, Forge.Polar(turned + way * x, Tunnel.RingRadius + tear * 1.1f), e == 0 ? 0.95f : 0.22f, e == 0 ? rent : Color.white, (e == 0 ? 0.6f : 0.95f) * Mathf.Clamp01(Mathf.Min(u, 1f - u) * 14f));
                    }
                }
                if (rents && dt > 0f && Random.value < dt * 16f) Effects.I.Sparks(Tunnel.Ring(turned + way * Mathf.Lerp(tail, head, Random.value)), rent, 2);
            }
            sight.Lay(1.6f); lifted.Lay(2.2f); seams.Lay(2.4f);
            if (!off && Age > Wind * 0.5f && Age < LiveTo) Juice.I.Clench(0.35f);
        }

        protected override void OnStrike() { if (Hold <= 0f) return; AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.4f); Juice.I.Shake(0.2f); }
        protected override void OnDestroy() { sight?.Drop(); lifted?.Drop(); seams?.Drop(); }
    }
}
