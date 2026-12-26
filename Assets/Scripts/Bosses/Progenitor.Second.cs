using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The Progenitor with the bones she was made of (RSG-T313). She lays her spine down the lane overhead, with her skull hung below the start of it, and
    /// out of the dark behind her come ribs of her first body, big enough to fly inside, and hook themselves on to it: you are in her chest. She breathes,
    /// and at each breath a pair of ribs shuts on the ring, but for what is broken off them. The same pair shuts further up the lane, and jams there, with
    /// the marrow alight in its broken ends. Between breaths the light behind her eyes comes out and goes round looking for you, and leaves them bare.
    /// </summary>
    public sealed partial class Progenitor
    {
        const int Pairs = 8, Close = 3, Lit = 3;        // the first three stand by the ring, the next three have lights
        static readonly float[] Stands = { -2.2f, 0f, 2.2f, 6.5f, 10.5f, 21f, 28f, 35f };
        const float Rest = 11.3f, Off = 14f, Stuck = 1.9f;

        sealed class Pair
        {
            public int Kind;
            public readonly Transform[] Side = new Transform[2];
            public readonly Transform[][] Bone = new Transform[2][];
            public readonly Transform[] Tip = new Transform[2];
            public readonly int[] Left = new int[2];        // how many lengths of it are still there
            public float Z, Rho = Off, Roll, Jam;
            public RibShut Shut;
            public bool Gone;
        }

        readonly Pair[] pairs = new Pair[Pairs];
        readonly Part[] marrow = new Part[Lit * 2];
        GazeLight look;
        float bareFor;

        public override bool HasSecond => true;
        protected override int SecondCore => 64;
        protected override float SecondUptime => 0.36f;

        void BuildSecond(Material bone, Material old)
        {
            _ = Bones;      // it carries the lights
            Transform cage = NewNode("Cage");
            Material red = Look.Lit(new Color(0.16f, 0.12f, 0.13f), 0.1f);
            var made = new System.Collections.Generic.Dictionary<string, Mesh>();
            for (int i = 0; i < Pairs; i++)
            {
                Pair p = pairs[i] = new Pair { Kind = i < 6 ? i % 3 : 0, Z = Stands[i] };
                for (int s = 0; s < 2; s++)
                {
                    int k = s == 0 ? 1 : -1;
                    float[] lengths = RibShut.Lengths[p.Kind][s];
                    p.Side[s] = Hinge(cage, "Rib", Vector3.zero);
                    p.Bone[s] = new Transform[lengths.Length];
                    p.Left[s] = lengths.Length;
                    for (int n = 0; n < lengths.Length; n++)
                    {
                        bool last = n == lengths.Length - 1, broken = last && lengths.Length < 3;
                        string key = $"progenitor great rib {k} {lengths[n]} {n} {last}";
                        if (!made.TryGetValue(key, out Mesh m)) made[key] = m = Length(k, n, lengths[n], last, broken).Done(key);
                        p.Bone[s][n] = MeshKit.Child(p.Side[s], "Length", m, (i + n) % 4 == 1 ? old : bone, Vector3.zero, Vector3.zero).transform;
                        if (n > 0) MeshKit.Child(p.Bone[s][n], "Gristle", MeshKit.Ico(0.5f, 1), red, Vector3.zero, Vector3.zero);
                    }
                    p.Tip[s] = Hinge(p.Bone[s][lengths.Length - 1], "Tip", V(lengths[lengths.Length - 1], 0f, 0f));
                    if (i < Close || i >= Close + Lit) continue;
                    int at = (i - Close) * 2 + s;
                    Part light = marrow[at] = WeakPoint("Marrow " + (at + 1), 0f, 0.38f, 6, Cold, 1f, 0f, 1.3f);
                    light.Form = 2;
                    light.Targetable = false;
                    Ride(light, p.Tip[s]);
                    // The marrow in the open end of the bone, and the splinters round it.
                    Lamp(light.T, MeshKit.Ico(0.42f, 1), V(0.1f, 0f, 0f));
                    var splinters = new Sculpt();
                    for (int e = 0; e < 5; e++)
                    {
                        float a = e * Tunnel.TwoPi / 5f + i;
                        splinters.Tube(new[] { V(-0.5f, Mathf.Cos(a) * 0.36f, Mathf.Sin(a) * 0.36f), V(0.05f, Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f), V(0.45f + 0.3f * Forms.Hash(e, at), Mathf.Cos(a) * 0.4f, Mathf.Sin(a) * 0.4f) }, new[] { 0.16f, 0.14f, 0f }, 5);
                    }
                    Forms.Put(light.T, "Splinters", splinters, old);
                }
            }
        }

        static Transform Hinge(Transform on, string name, Vector3 at)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            return t;
        }

        /// <summary>One length of a great rib, from its joint along +x, bowed outward: a head at each joint, flattened between, and ragged or drawn to a point at the end.</summary>
        static Sculpt Length(int side, int n, float far, bool last, bool broken)
        {
            const int steps = 9;
            var p = new Vector3[steps + 1]; var r = new float[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                p[i] = V(u * far, side * RibShut.Bow(far, u), 0.1f * Mathf.Sin(u * 9f + n));
                r[i] = Mathf.Lerp(0.5f, last && !broken ? 0.14f : 0.42f, last ? u * u : u) * (1f + 0.12f * Mathf.Cos(u * Tunnel.TwoPi)) * (0.96f + 0.08f * Forms.Hash(i, n));
            }
            var s = new Sculpt();
            s.Tube(p, r, 9, 1.35f);
            s.Lump(Vector3.zero, V(0.62f, 0.56f, 0.66f), Quaternion.identity, 0.08f, 10, 7);
            if (n == 0) s.Tube(new[] { V(0.7f, side * 0.4f, 0f), V(0.3f, side * 1.1f, 0.3f), V(0.1f, side * 1.5f, 0.9f) }, new[] { 0.34f, 0.24f, 0f }, 6);
            return s;
        }

        /// <summary>Where her spine lies: down from the skull, up, and back over the ring toward you and past.</summary>
        Vector3 CageAt(float s)
        {
            const float neck = 0.2f;
            float from = CurrentZ + 3.4f, sway = Mathf.Sin(clock * 1.4f - s * 13f);
            if (s < neck) return Bezier(V(0f, 6.6f, from), V(0f, 6f, from + 6f), V(0f, RibShut.High + 0.4f, from + 11f), V(0f, RibShut.High, from + 5f), s / neck);
            return V(0.35f * sway, RibShut.High + 0.25f * Mathf.Cos(clock * 1.4f - s * 11f), Mathf.Lerp(from + 5f, -24f, (s - neck) / (1f - neck)));
        }

        readonly Vector3[] lay = new Vector3[Count + 1];
        readonly float[] layFold = new float[Count + 1];

        /// <summary>From wherever she lay when it began, in the ring or half way to it: up the lane first, then over, then back down along the top, so that nothing of her crosses the ring.</summary>
        Vector3 IntoCage(float s, out float fold)
        {
            float t = (clock - changed - 0.8f * s) / 1.3f, n = Mathf.Clamp01(s) * Count;
            int i = Mathf.Min((int)n, Count - 1);
            fold = Mathf.Lerp(Mathf.Lerp(layFold[i], layFold[i + 1], n - i), 1f, Tunnel.EaseInOut(t));
            Vector3 to = CageAt(s);
            if (t >= 1f) return to;
            Vector3 from = Vector3.Lerp(lay[i], lay[i + 1], n - i);
            float over = Tunnel.EaseInOut((t - 0.22f) / 0.4f);
            return V(Mathf.Lerp(from.x, to.x, over), Mathf.Lerp(from.y, to.y, over), Mathf.Lerp(from.z + 18f * Tunnel.EaseInOut(t / 0.35f), to.z, Tunnel.EaseInOut((t - 0.5f) / 0.5f)));
        }

        // ---------------------------------------------------------------- the change

        /// <summary>She goes slack, draws herself up the lane and lies down along the top of it; the ribs come after, pair by pair, and hook on; and she takes a breath.</summary>
        protected override IEnumerator Metamorphosis()
        {
            search = 0f; blind = 0f; bareFor = 0f; look = null;
            // Her gaze guards her no more: she is open whenever CoreOpen says so.
            Guard(new When(p => CoreOpen), Core);
            Guard(new When(p => { int i = Array.IndexOf(marrow, p); return i >= 0 && pairs[Close + i / 2].Jam > 0f; }), marrow);
            Body.Radius = 4.4f;
            Jaw(34f);
            hurtSpeed += 6f;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.35f);
            for (int i = 0; i <= Count; i++) lay[i] = Lies(i / (float)Count, out layFold[i]);
            Go(Way.Cage);
            StartCoroutine(Glide(1.8f, Mathf.PI * 0.5f, 0.95f, Z));
            yield return Wait(1f);
            Jaw(4f);
            for (int i = 0; i < Pairs; i++) { StartCoroutine(Join(pairs[i], 0.95f + 0.02f * i)); yield return Wait(0.17f); }
            yield return Wait(1.45f);
            // The first breath, that runs down all of them; those by the ring stay well clear of it.
            Jaw(36f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.3f);
            Vfx.I.Warp(Mouth, Cold, 3f);
            Juice.I.Shake(0.5f);
            for (float t = 0f; t < 0.75f; t += Time.deltaTime)
            {
                for (int i = Close; i < Pairs; i++) pairs[i].Rho = Rest - 2.4f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.03f * (Pairs - i)) / 0.6f));
                yield return null;
            }
            Jaw(6f);
            foreach (Part p in marrow) p.Targetable = true;
            yield return Wait(0.2f);
        }

        /// <summary>A pair of ribs comes up the lane out of the dark, well outside it, and is caught on the spine.</summary>
        IEnumerator Join(Pair p, float seconds)
        {
            int i = Array.IndexOf(pairs, p);
            float turned = i % 2 == 0 ? 50f : -50f;
            for (int s = 0; s < 2; s++) p.Side[s].gameObject.SetActive(true);
            yield return Become.Over(seconds, t =>
            {
                float e = Tunnel.EaseOut(t);
                p.Z = Mathf.Lerp(108f, Stands[i], e);
                p.Roll = turned * (1f - Tunnel.EaseInOut(t));
                p.Rho = Off;
            });
            // The knock runs down it, and it swings in to where it hangs.
            Vector3 at = V(0f, RibShut.High, Stands[i]);
            Effects.I.Debris(at, new Color(0.7f, 0.68f, 0.62f), 5, 1.2f);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.42f + 0.05f * i);
            Juice.I.Shake(0.16f);
            hurtSpeed += 1.2f;
            yield return Become.Over(0.5f, t => p.Rho = Mathf.LerpUnclamped(Off, Rest, Become.Heavy(t, 0f, 1f)));
        }

        // ---------------------------------------------------------------- how she moves

        protected override void PoseSecond(float dt)
        {
            if (Form == 1)
            {
                foreach (Pair p in pairs) { Show(p.Side[0], false); Show(p.Side[1], false); }
                foreach (Part p in marrow) Show(p.T, false);
                return;
            }
            bool fights = State == St.Fight;
            for (int i = 0; i < Pairs; i++)
            {
                Pair p = pairs[i];
                if (p.Gone) continue;
                p.Jam = Mathf.Max(0f, p.Jam - dt);
                float z = p.Z, breath = Rest + 0.22f * Mathf.Sin(clock * 1.9f - i * 0.6f), shake = 0f;
                bool shutting = p.Shut != null && !p.Shut.Dead && fights;
                if (!Turning && fights)
                {
                    if (shutting && (i < Close || !p.Shut.Landed)) p.Rho = p.Shut.Rho;
                    else if (p.Jam > 0f)
                    {
                        // Jammed shut: it strains at itself, and then springs open.
                        p.Rho = Mathf.MoveTowards(p.Rho, RibShut.In, 20f * dt);
                        shake = 0.1f * Mathf.Sin(clock * 43f + i);
                    }
                    else p.Rho = Mathf.Lerp(p.Rho, breath, 1f - Mathf.Exp(-5f * dt));
                    if (shutting && i < Close) z = Mathf.Lerp(p.Z, 0f, p.Shut.Near01);
                }
                else if (!fights) p.Rho = Mathf.Lerp(p.Rho, Rest, 1f - Mathf.Exp(-3f * dt));
                LayPair(p, z, p.Rho + shake);
                if (i >= Close && i < Close + Lit)
                    for (int s = 0; s < 2; s++) Show(marrow[(i - Close) * 2 + s].T, marrow[(i - Close) * 2 + s].Alive && p.Side[s].gameObject.activeSelf);
            }
        }

        readonly Vector2[] ends = new Vector2[4];

        void LayPair(Pair p, float z, float rho)
        {
            Quaternion roll = Forge.Turn(p.Roll);
            for (int s = 0; s < 2; s++)
            {
                if (!p.Side[s].gameObject.activeSelf) continue;
                float[] lengths = RibShut.Lengths[p.Kind][s];
                RibShut.Joints(lengths, rho, s == 0 ? 1f : -1f, ends);
                for (int n = 0; n < lengths.Length; n++)
                {
                    Vector2 way = ends[n + 1] - ends[n];
                    p.Bone[s][n].SetPositionAndRotation(roll * V(ends[n].x, ends[n].y, 0f) + V(0f, 0f, z), roll * Forge.Turn(Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg));
                }
            }
        }

        /// <summary>She looks where you are, a little late; or where her light is.</summary>
        void LookDown(float dt)
        {
            if (look != null && !look.Dead) gaze = look.Angle;
            else
            {
                float off = Tunnel.Delta(gaze, G.Player.Angle);
                gaze = Tunnel.Wrap(gaze + Mathf.Clamp(off * 3f, -1.6f, 1.6f) * dt);
            }
            bareFor -= dt;
            CoreOpen = State == St.Fight && !Turning && bareFor > 0f;
        }

        // ---------------------------------------------------------------- what she does

        int breaths;

        protected override IEnumerator SecondRound()
        {
            bool late = Halved;
            yield return Wait(0.4f);
            int count = late ? 4 : 3;
            for (int n = 0; n < count; n++) { ShutPair(breaths++ % 3, n % 2 == 1); yield return Wait(late ? 1.75f : 2f); }
            yield return Wait(0.6f);
            yield return Gaze(late ? 4f : 3.4f, late ? 1.75f : 1.45f);
            yield return Spit(late ? 5 : 4);
            yield return Wait(0.5f);
        }

        /// <summary>One pair shuts on the ring, and the one like it up the lane with it. With both of its ribs whole there is a way out above and one below; on the odd breath
        /// what she breathes out comes down the one above.</summary>
        void ShutPair(int kind, bool breathes)
        {
            Pair near = pairs[kind], far = pairs[Close + kind];
            RibShut h = RibShut.Create(G.HazardRoot, this, kind, near.Left[0], near.Left[1], 1.35f, Halved ? 0.8f : 0.95f);
            near.Shut = far.Shut = h;
            G.AddHazard(h);
            h.Shuts = () => far.Jam = Stuck;
            Jaw(20f);
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.3f);
            if (breathes) Column(Mathf.PI * 0.5f, 0.4f, Cold, 1.35f, 0.5f);
        }

        /// <summary>The light leaves her skull by the eyes and goes round the ring from the far side of it. She is bare until it is back.</summary>
        IEnumerator Gaze(float hold, float rate)
        {
            Jaw(30f);
            AudioHub.I.Play(Sfx.PowerUp, 0.8f, 0.4f);
            look = GazeLight.Create(G.HazardRoot, this, G.Player.Angle + Mathf.PI, Random.value < 0.5f ? rate : -rate, 1.2f, hold, Cold,
                k => skull.TransformPoint(V(k * 2f, 1f, -0.9f)));
            G.AddHazard(look);
            yield return Wait(0.6f);
            bareFor = 0.6f + hold + 1.7f;
            yield return Wait(0.6f + hold);
            // It comes back to her, and she gasps.
            Jaw(16f);
            yield return Wait(1.5f);
            Jaw(6f);
        }

        /// <summary>A light goes, and the end of the rib with it; and off the same rib by the ring.</summary>
        void MarrowGone(Part part)
        {
            int i = Array.IndexOf(marrow, part);
            if (i < 0) return;
            int s = i % 2;
            Pair far = pairs[Close + i / 2], near = pairs[i / 2];
            foreach (Pair p in new[] { far, near })
            {
                int last = p.Left[s] - 1;
                if (last < 1) continue;       // the root of it stays
                p.Left[s] = last;
                Transform b = p.Bone[s][last];
                Breakup.I.Wreck(b, b.position, V(0f, -3f, 4f), 1.2f, 1.8f, 0f, 9, 0f);
                b.gameObject.SetActive(false);
            }
            hurtSpeed += 5f;
            Become.Give(PartPos(part), Cold, 1.4f);
        }

        protected override void OnPartDestroyed(Part p) { if (Form == 2) MarrowGone(p); }

        protected override void OnSecondHalved()
        {
            hurtSpeed += 7f;
            Effects.I.Debris(headAt, new Color(0.7f, 0.68f, 0.62f), 14, 2.5f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.4f);
            Juice.I.Shake(0.5f);
        }

        // ---------------------------------------------------------------- the end

        /// <summary>What was only lent to her goes first: the ribs let go of her spine two by two, from the deep end, and fall outward.</summary>
        IEnumerator FallIn()
        {
            Jaw(36f);
            for (int i = Pairs - 1; i >= 0; i--)
            {
                Pair p = pairs[i];
                p.Gone = true;
                for (int s = 0; s < 2; s++) if (p.Side[s].gameObject.activeSelf) Bones.Shed(p.Side[s], V((s == 0 ? 1f : -1f) * 5f, -2f, 6f), 3f);
                if (i >= Close && i < Close + Lit) for (int s = 0; s < 2; s++) Show(marrow[(i - Close) * 2 + s].T, false);
                AudioHub.I.Play(Sfx.Boom, 0.5f, 0.4f + 0.05f * i);
                Juice.I.Shake(0.14f);
                yield return Wait(0.13f);
            }
        }
    }

    /// <summary>
    /// A pair of the Progenitor's great ribs shutting on the ring (RSG-T313). Each is lengths of bone jointed end to end from the spine down one side: they
    /// swing out, and then the joints fold them in on to the ring. She lays the bones where this says. Solid; the marks show where bone will be.
    /// </summary>
    public sealed class RibShut : Standing
    {
        /// <summary>How high her spine lies over the lane, how near the ribs' joints come when shut, and how far off they swing first.</summary>
        internal const float High = 12.2f, In = 8f, Out = 12.2f, From = 11.3f, Thick = 0.42f, Snap = 0.3f;
        /// <summary>By kind, right side and left: the straight length of each bone. The short ones are broken off.</summary>
        internal static readonly float[][][] Lengths =
        {
            new[] { new[] { 8.4f, 7f, 6f }, new[] { 8.4f, 7f, 6f } },
            new[] { new[] { 8.4f, 7f, 9f }, new[] { 8.4f, 3.5f } },
            new[] { new[] { 8.4f, 3.5f }, new[] { 8.4f, 7f, 9f } },
        };
        const int Steps = 12;
        Boss boss;
        int kind, form, count;
        readonly int[] left = new int[2];
        readonly Vector2[] bone = new Vector2[(Steps + 1) * 6], ends = new Vector2[4];
        float worked = -1f;
        bool landed;
        MeshRenderer[] marks;
        internal Action Shuts;

        internal static RibShut Create(Transform parent, Boss boss, int kind, int right, int left, float warn, float hold)
        {
            RibShut h = New<RibShut>(parent, "Ribs", warn, hold, true);
            h.boss = boss; h.kind = kind; h.form = boss.Form;
            h.left[0] = right; h.left[1] = left;
            h.marks = new MeshRenderer[2];
            for (int s = 0; s < 2; s++)
            {
                Joints(Lengths[kind][s], In, s == 0 ? 1f : -1f, h.ends);
                // From where it comes down on to the ring to the end of it.
                float to = Tunnel.AngleOf(h.ends[h.left[s]]), from = Mathf.PI * 0.5f + (s == 0 ? -0.5f : 0.5f), wide = Mathf.Abs(Tunnel.Delta(from, to)) * 0.5f;
                h.marks[s] = Mark(h.transform, from + Tunnel.Delta(from, to) * 0.5f, wide + 0.06f);
            }
            return h;
        }

        /// <summary>How far a length of rib bows out from the straight line between its ends.</summary>
        internal static float Bow(float length, float u) => (11f - Mathf.Sqrt(121f - length * length * 0.25f)) * 4f * u * (1f - u);

        /// <summary>The joints of a rib whose lengths are laid end to end round a circle this wide, from the spine down one side.</summary>
        internal static void Joints(float[] lengths, float rho, float side, Vector2[] into)
        {
            float a = Mathf.Asin(Mathf.Clamp((High * High + rho * rho - lengths[0] * lengths[0]) / (2f * High * rho), -1f, 1f));
            into[0] = new Vector2(0f, High);
            for (int n = 1; n <= lengths.Length; n++)
            {
                if (n > 1) a -= 2f * Mathf.Asin(Mathf.Clamp(lengths[n - 1] * 0.5f / rho, -1f, 1f));
                into[n] = new Vector2(side * Mathf.Cos(a) * rho, Mathf.Sin(a) * rho);
            }
        }

        float RhoAt(float at)
        {
            float draw = WarnTime - Snap;
            if (at < draw) return Mathf.Lerp(From, Out, Tunnel.EaseInOut(at / draw));
            if (at < WarnTime) { float u = (at - draw) / Snap; return Mathf.Lerp(Out, In, u * u); }
            if (at < LiveTo) return In + 0.18f * Mathf.Exp(-(at - WarnTime) * 8f) * Mathf.Abs(Mathf.Sin((at - WarnTime) * 24f));
            return Mathf.Lerp(In, From, Tunnel.EaseOut((at - LiveTo) / Leave));
        }

        internal float Rho => RhoAt(Age);
        internal bool Landed => Age >= WarnTime;
        /// <summary>1 when the pair stands level with the ring.</summary>
        internal float Near01 => Age < WarnTime ? Tunnel.EaseInOut(Age / WarnTime) : 1f - Tunnel.EaseInOut(Left01);
        // It is bone all the way in, and the last of the way is over the ring.
        protected override float LiveFrom => WarnTime - 0.1f;

        void Work(float at)
        {
            if (at == worked) return;
            worked = at;
            count = 0;
            float rho = RhoAt(at);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? 1f : -1f;
                float[] lengths = Lengths[kind][s];
                Joints(lengths, rho, side, ends);
                for (int n = 0; n < left[s]; n++)
                {
                    Vector2 a = ends[n], way = (ends[n + 1] - a) / lengths[n], up = new Vector2(-way.y, way.x) * side;
                    for (int i = 0; i <= Steps; i++) { float u = i / (float)Steps; bone[count++] = a + way * (u * lengths[n]) + up * Bow(lengths[n], u); }
                }
            }
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            Work(at);
            p *= Tunnel.RingRadius;
            float near = Thick + hull * Tunnel.RingRadius;
            for (int i = 0; i < count; i++) if ((bone[i] - p).sqrMagnitude < near * near) return true;
            return false;
        }

        bool Clear(float a) => !Covers(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), HullHalf / Tunnel.RingRadius + 0.03f, WarnTime);

        /// <summary>The nearest place that bone will not be.</summary>
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            for (int i = 0; i <= 30; i++)
                for (int k = -1; k <= 1; k += 2)
                {
                    float a = angle + k * i * Mathf.PI / 30f;
                    if (Clear(a) && Clear(a + 0.12f) && Clear(a - 0.12f)) return i == 0 ? float.NaN : Tunnel.Wrap(a);
                }
            return float.NaN;
        }

        protected override void Draw(float dt)
        {
            if (boss == null || boss.State != Boss.St.Fight || boss.Form != form) { Remove(); return; }
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
        }

        protected override void OnStrike()
        {
            if (landed) return;
            landed = true;
            Shuts?.Invoke();
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.5f);
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.4f);
            Juice.I.Shake(0.35f);
        }
    }

    /// <summary>The light out of the Progenitor's eyes, going round the ring to look for the ship (RSG-T313). A roll goes through it.</summary>
    public sealed class GazeLight : Standing
    {
        const float Half = 0.2f, Ease = 0.7f;
        Boss boss;
        int form;
        float from, rate;
        Func<int, Vector3> eye;
        readonly SoftBeam[] beams = new SoftBeam[2];
        MeshRenderer mark, pool;
        Color color;

        internal static GazeLight Create(Transform parent, Boss boss, float from, float rate, float warn, float hold, Color color, Func<int, Vector3> eye)
        {
            GazeLight g = New<GazeLight>(parent, "Gaze", warn, hold, false);
            g.boss = boss; g.form = boss.Form; g.from = from; g.rate = rate; g.eye = eye; g.color = color;
            for (int i = 0; i < 2; i++) g.beams[i] = new SoftBeam(g.transform, color, 3);
            g.pool = Signals.Light(g.transform, "Pool", Look.HaloCard);
            g.mark = Mark(g.transform, from, Half);
            g.Draw(0f);
            return g;
        }

        float AngleAt(float at) { float run = Mathf.Clamp(at - WarnTime, 0f, Hold); return from + rate * (run < Ease ? run * run / (2f * Ease) : run - Ease * 0.5f); }
        internal float Angle => Tunnel.Wrap(AngleAt(Age));

        protected override bool Covers(Vector2 p, float hull, float at)
            => p.magnitude is > 0.8f and < 1.2f && Mathf.Abs(Tunnel.Delta(AngleAt(at), Mathf.Atan2(p.y, p.x))) < Half + hull;

        protected override void Draw(float dt)
        {
            if (boss == null || boss.State != Boss.St.Fight || boss.Form != form) { Remove(); return; }
            float power = Live ? 1f : Age < WarnTime ? 0f : 1f - Left01, a = AngleAt(Age);
            for (int i = 0; i < 2; i++)
            {
                int k = i * 2 - 1;
                Vector3 e = eye(k), to = Tunnel.Ring(a - k * 0.09f);
                beams[i].Show(e, e + (to - e) * 1.35f, to, power > 0f ? 0.6f * Mathf.Max(0.1f, power) : 0.06f, power, Age < WarnTime ? Warned01 : power, 1f);
            }
            pool.transform.localPosition = Tunnel.Ring(a);
            pool.transform.localScale = Vector3.one * (5.5f * Mathf.Max(0.25f * Warned01, power));
            Signals.Tint(pool, color * (0.6f * Mathf.Max(0.3f, power)));
            mark.enabled = Age < WarnTime && Blink;
        }

        protected override void OnStrike() => AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.2f);
    }
}
