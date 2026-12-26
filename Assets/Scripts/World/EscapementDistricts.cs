using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 78, The Escapement (RSG-T282): inside a watch the size of a town, where nothing moves but on the beat. The Movement is
    /// brass, six arbors running the way you go with wheels meshed between them, every one of them stepping a tooth at once. The
    /// Pallets is blued steel and ruby: long racks, and rows of anchors that rock over and catch them. The Mainspring is where the power
    /// comes from, the lane running down the middle of the wound spring itself, dark and close, and that is where the Duellists wait.
    /// </summary>
    public sealed class EscapementDistricts : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<EscapementDistricts>(78);

        /// <summary>Seconds from one beat to the next.</summary>
        public const float Beat = 1f;
        const float Strike = 0.17f;

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant
            {
                Name = "The Movement", Rows = Movement, Air = MovementAir, Moves = Step, Closed = true,
                Look = t => { t.Rock = new Color(0.72f, 0.52f, 0.24f); t.Accent = new Color(1f, 0.93f, 0.78f); t.Fog = new Color(0.15f, 0.098f, 0.05f); t.Background = t.Fog * 0.92f; t.FogStart = 34f; t.FogEnd = 172f; }
            },
            new Variant
            {
                Name = "The Pallets", Rows = Pallets, Air = PalletsAir, Moves = Step, Closed = true, Gate = Bridge,
                Look = t => { t.Rock = new Color(0.45f, 0.52f, 0.68f); t.Accent = new Color(0.78f, 0.9f, 1f); t.Fog = new Color(0.055f, 0.08f, 0.135f); t.Background = t.Fog * 0.92f; t.FogStart = 32f; t.FogEnd = 168f; }
            },
            new Variant
            {
                Name = "The Mainspring", Rows = Mainspring, Air = MainspringAir, Moves = Step, Closed = true, Gate = Bridge,
                Look = t => { t.Rock = new Color(0.56f, 0.44f, 0.34f); t.Accent = new Color(1f, 0.74f, 0.42f); t.Fog = new Color(0.085f, 0.058f, 0.045f); t.Background = t.Fog * 0.92f; t.FogStart = 28f; t.FogEnd = 158f; }
            }
        };

        Material brass, pale, dark, blued, steel, ruby, lamp, spring, springDark;

        protected override void Mix()
        {
            Material Metal(System.Func<Theme, Color> mix, float glow, float shine) { Material m = Solid(mix, glow); m.SetFloat("_Smoothness", shine); return m; }
            brass = Metal(t => Color.Lerp(t.Rock, new Color(0.8f, 0.55f, 0.2f), 0.35f) * 0.5f, 0.07f, 0.74f);
            pale = Metal(t => Color.Lerp(t.Rock, new Color(0.9f, 0.78f, 0.55f), 0.4f) * 0.56f, 0.08f, 0.8f);
            dark = Metal(t => Color.Lerp(t.Rock, t.Fog, 0.6f) * 0.36f, 0.06f, 0.5f);
            blued = Metal(t => Color.Lerp(new Color(0.07f, 0.085f, 0.13f), t.Rock, 0.3f), 0.06f, 0.75f);
            steel = Metal(t => Color.Lerp(t.Rock, new Color(0.62f, 0.66f, 0.72f), 0.7f) * 0.5f, 0.07f, 0.88f);
            ruby = Metal(t => new Color(0.3f, 0.09f, 0.05f), 0.1f, 0.8f);
            lamp = Shine(t => t.Accent * 1.15f);
            // Tempered steel, straw to purple as it was let down.
            spring = Metal(t => Color.Lerp(t.Rock, new Color(0.5f, 0.42f, 0.4f), 0.5f) * 0.44f, 0.06f, 0.84f);
            springDark = Metal(t => Color.Lerp(t.Rock, new Color(0.24f, 0.16f, 0.26f), 0.65f) * 0.4f, 0.06f, 0.8f);
        }

        // ---------------------------------------------------------------- the beat

        sealed class Hand { public Transform T; public Vector3 About; public float Turn, Start; public bool Rocks; }
        readonly List<Hand> hands = new List<Hand>();
        readonly List<Length> jumps = new List<Length>();
        readonly List<float> strides = new List<float>();

        void Step(float dt, float speed)
        {
            float at = EscapeClock.Shown(Clock) / Beat, whole = Mathf.Floor(at), u = at - whole;
            // Home a little too far, and back: a wheel comes up against what stops it.
            float k = Mathf.Clamp01(u / Strike), on = Mathf.SmoothStep(0f, 1f, k) + (u < Strike ? 0f : 0.07f * Mathf.Exp(-(u - Strike) * 22f) * Mathf.Sin((u - Strike) * 60f));
            foreach (Hand h in hands)
            {
                if (!h.T.gameObject.activeInHierarchy) continue;
                float turn = h.Rocks ? h.Turn * ((int)whole % 2 == 0 ? 2f * on - 1f : 1f - 2f * on) : h.Turn * Mathf.Repeat(whole + on, 720f);
                h.T.localRotation = Quaternion.AngleAxis(h.Start + turn, h.About);
            }
            // The long pieces go one stride in the time of the strike.
            float was = Mathf.Clamp01((u - dt / Beat) / Strike), go = dt > 0f && u < Strike + dt / Beat ? (k - was) / dt : 0f;
            for (int i = 0; i < jumps.Count; i++) jumps[i].Drift = strides[i] * go;
        }

        Transform Turning(Made m, Vector3 at, float z, Vector3 about, float turn, float start, bool rocks = false, Quaternion lie = default)
        {
            Item it = Stand(new Made { Name = m.Name }, new Vector3(0f, 0f, z));
            Transform set = Joint(it.T, at);
            if (lie != default) set.localRotation = lie;
            Transform t = Joint(set, Vector3.zero);
            Raised(m, t);
            hands.Add(new Hand { T = t, About = about, Turn = turn, Start = start, Rocks = rocks });
            return set;
        }

        // ---------------------------------------------------------------- the movement

        const float Out = 31f;
        static Vector3 Arbor(int k) { float a = (k * 60f + 24f) * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * Out, Mathf.Sin(a) * Out, 0f); }

        async void Movement()
        {
            // Two sizes that mesh across the side of a six-sided ring of arbors: 48 teeth on 16, 45 on 15.
            var large = new Made[3];
            var small = new Made[3];
            for (int i = 0; i < 3; i++)
            {
                await Slices.Breath;
                Cast a = new Cast(), b = new Cast();
                Wheelwork.Wheel(a[i == 1 ? pale : brass], a[blued], 16.35f, 48, 1.5f, 4 + i, 0.95f);
                Wheelwork.Wheel(b[i == 2 ? pale : brass], b[blued], 15.35f, 45, 1.3f, 5 - i % 2, 0.95f);
                if (i == 0) Wheelwork.Wheel(a[steel], a[steel], 5.4f, 14, 4.6f, 0, 0.9f, 0f, 0.8f);
                if (i == 1) Wheelwork.Wheel(b[steel], b[steel], 4.6f, 12, 4.6f, 0, 0.9f, 0f, 0.8f);
                large[i] = a.Done("wheel");
                small[i] = b.Done("wheel");
            }
            const int stations = 26;
            for (int i = 0; i < stations; i++)
            {
                await Slices.Breath;
                // Round the ring by twos, never the same pair twice running.
                int k = i * 5 % 6, even = k % 2 == 0 ? k : (k + 1) % 6, odd = k % 2 == 0 ? k + 1 : k;
                float z = (i + 0.5f) * Span / stations;
                Vector3 to = Arbor(odd) - Arbor(even);
                float way = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
                Turning(large[i % 3], Arbor(even), z, Vector3.forward, 7.5f, way - 3.75f + 7.5f);
                Turning(small[(i + 1) % 3], Arbor(odd), z, Vector3.forward, -8f, way + 180f);
            }
            // The arbors, and every so often a bridge that holds all six in jewels.
            const float period = Span / 6f;
            Transform run = Node("Arbors", Vector3.zero);
            var c = new Cast();
            for (int k = 0; k < 6; k++)
            {
                await Slices.Breath;
                Vector3 at = Arbor(k);
                Wheelwork.Drum(c[steel], new[] { new Vector2(0.9f, period), new Vector2(0.9f, period * 0.62f), new Vector2(1.5f, period * 0.6f), new Vector2(1.5f, period * 0.3f), new Vector2(0.9f, period * 0.28f), new Vector2(0.9f, 0f) }, 12, at);
            }
            await Slices.Breath;
            Raised(c.Done("arbors", steel), run);
            await Slices.Breath;
            Strew(run, period);
            var g = new Cast();
            for (int k = 0; k < 6; k++)
            {
                await Slices.Breath;
                Vector3 a = Arbor(k), b = Arbor(k + 1), o = a.normalized;
                if (k != 1 && k != 4) Bar(g[brass], a, b, 4.4f, 1.6f);
                Wheelwork.Turned(g[brass], 28, a, 4.2f, 1.1f, 0.2f);
                for (int s = -1; s <= 1; s += 2) Wheelwork.Jewel(g[pale], g[ruby], g[blued], a + Vector3.forward * s * 1.1f, 1.7f, s);
                Bar(g[brass], a, o * 47f, 5.4f, 1.6f);
                for (int j = 0; j < 2; j++) Wheelwork.Screw(g[blued], o * (38f + 5f * j) + Vector3.back * 1f, 1f, -1f, k + j);
            }
            await Slices.Breath;
            Made bridge = g.Done("bridge");
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Stand(bridge, new Vector3(0f, 0f, (i + 0.96f) * period));
            Case(brass, dark, 47f);
        }

        /// <summary>A flat bar of plate from a to b, wide across the way and deep along it, with its edges turned.</summary>
        static void Bar(Sculpt s, Vector3 a, Vector3 b, float wide, float deep)
        {
            Vector3 d = b - a;
            Quaternion q = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            s.Box((a + b) * 0.5f, new Vector3(d.magnitude, wide, deep * 0.7f), q).Box((a + b) * 0.5f, new Vector3(d.magnitude, wide * 0.86f, deep), q);
        }

        /// <summary>What it is all shut in: the round case, ribbed along, its plate dressed in long stripes.</summary>
        void Case(Material plate, Material groove, float r)
        {
            Loft("Case", Span / 8f, 4, row =>
            {
                var p = new Vector2[61];
                for (int i = 0; i <= 60; i++) { float a = i * Tunnel.TwoPi / 60f, f = r + (i % 5 == 0 ? -1.1f : 0f) + (row == 0 ? -1.6f : 0f); p[i] = new Vector2(Mathf.Cos(a) * f, Mathf.Sin(a) * f); }
                return p;
            }, new[] { plate, groove }, (row, e) => row == 0 || row == 3 ? 0 : 1, 1f);
        }

        void MovementAir()
        {
            for (int i = 0; i < 22; i++)
                Wisp(true, i, Around(i * 2.4f, 23f, i * Span / 22f), new Vector3(0f, 0f, i * 137f), new Vector2(30f, 5f + 5f * Hash(i, 1)), 0.13f, t => t.Accent);
        }

        // ---------------------------------------------------------------- the pallets

        const float Pitch = 8f;

        /// <summary>An anchor over its rack, about its own pivot, rocking on x: two curved arms with a ruby in the end of each, and the lever.</summary>
        Made Anchor()
        {
            var c = new Cast();
            for (int s = -1; s <= 1; s += 2)
            {
                var arm = new Vector3[7];
                var w = new float[7];
                for (int i = 0; i < 7; i++) { float u = i / 6f, a = u * 1.35f; arm[i] = new Vector3(0f, 1.2f - 9.6f * (1f - Mathf.Cos(a)) * 1.02f, s * (0.6f + 8.4f * Mathf.Sin(a))); w[i] = 1.75f - 0.75f * u; }
                c[steel].Tube(arm, w, 8, 0.8f);
                Vector3 tip = arm[6];
                Quaternion q = Quaternion.Euler(s * -16f, 0f, 0f);
                c[steel].Box(tip + new Vector3(0f, -0.4f, 0f), new Vector3(2.9f, 2.2f, 2.3f), q);
                c[ruby].Box(tip + new Vector3(0f, -2f, 0f), new Vector3(2.2f, 3f, 1.4f), q);
            }
            // The lever, waisted, with its fork and guard pin at the head.
            c[steel].Tube(new[] { new Vector3(0f, 1f, 0f), new Vector3(0f, 5f, 0f), new Vector3(0f, 9f, 0f), new Vector3(0f, 11.6f, 0f) }, new[] { 1.8f, 1.05f, 0.95f, 1.6f }, 8, 0.7f);
            for (int s = -1; s <= 1; s += 2) c[steel].Beam(new Vector3(0f, 11.2f, s * 0.8f), new Vector3(0f, 14f, s * 1.7f), 1f);
            c[blued].Box(new Vector3(0f, 12.4f, 0f), new Vector3(0.6f, 2.6f, 0.6f));
            var turned = new Sculpt();
            Wheelwork.Turned(turned, 22, Vector3.zero, 2.9f, 1.9f, 0.3f);
            Made m = c.Done("anchor", steel);
            m.Parts.Add(new KeyValuePair<Material, Mesh>(blued, Sideways(turned.Done("anchor staff"))));
            return m;
        }

        /// <summary>A shape made about z, laid about x.</summary>
        static Mesh Sideways(Mesh m)
        {
            Vector3[] v = m.vertices, n = m.normals;
            for (int i = 0; i < v.Length; i++) { v[i] = new Vector3(v[i].z, v[i].y, -v[i].x); n[i] = new Vector3(n[i].z, n[i].y, -n[i].x); }
            m.vertices = v; m.normals = n;
            m.RecalculateBounds();
            return m;
        }

        async void Pallets()
        {
            // Four racks run the length of it, low and high on either hand, their teeth raked the way they go.
            for (int s = -1; s <= 1; s += 2)
                for (int up = -1; up <= 1; up += 2)
                {
                    var rack = new Sculpt();
                    int n = Mathf.CeilToInt((Span + Pitch) / Pitch);
                    float x = s * 20.5f, y = up * 18.6f;
                    for (int i = 0; i < n; i++)
                    {
                        float z = Back + i * Pitch;
                        Vector3 P(float side, float high, float along) => new Vector3(x + side * 1.7f, y - up * high, z + along);
                        rack.Box(new Vector3(x, y + up * 1.1f, z + Pitch * 0.5f), new Vector3(4.6f, 2.2f, Pitch)).Box(new Vector3(x, y + up * 2.6f, z + Pitch * 0.5f), new Vector3(3.4f, 1.2f, Pitch));
                        for (int e = -1; e <= 1; e += 2) rack.Face(P(e, 0f, 0.6f), P(e, 0f, 5f), P(e, 3.4f, 6.6f), P(e, 3.4f, 5.6f), Vector3.right * e);
                        rack.Face(P(-1f, 0f, 0.6f), P(1f, 0f, 0.6f), P(1f, 3.4f, 5.6f), P(-1f, 3.4f, 5.6f), new Vector3(0f, -up, -1f)).Face(P(-1f, 0f, 5f), P(1f, 0f, 5f), P(1f, 3.4f, 6.6f), P(-1f, 3.4f, 6.6f), Vector3.forward).Face(P(-1f, 3.4f, 5.6f), P(1f, 3.4f, 5.6f), P(1f, 3.4f, 6.6f), P(-1f, 3.4f, 6.6f), new Vector3(0f, -up, 0f));
                    }
                    Length l = Lay("Rack", rack.Done("rack"), brass, Pitch);
                    jumps.Add(l);
                    strides.Add(-Pitch * s * up);
                }
            Made anchor = Anchor();
            var seat = new Cast();
            // Its cock: a finger of plate from the wall, the jewel the staff turns in looking at you.
            seat[dark].Box(new Vector3(28.4f, 0f, 0f), new Vector3(11f, 5f, 5f)).Box(new Vector3(24.4f, 0f, 0f), new Vector3(2.4f, 7.6f, 7.6f)).Box(new Vector3(33.4f, 0f, 0f), new Vector3(2f, 13f, 12f));
            await Slices.Breath;
            for (int k = 0; k < 4; k++) seat[blued].Lump(new Vector3(32.2f, (k % 2 * 2 - 1) * 4.8f, (k / 2 * 2 - 1) * 4.2f), new Vector3(0.6f, 1.1f, 1.1f), Quaternion.identity, 0f, 10, 6);
            var gem = new Cast();
            Wheelwork.Jewel(gem[pale], gem[ruby], gem[blued], Vector3.zero, 1.4f, 1f);
            await Slices.Breath;
            Made held = gem.Done("staff jewel");
            await Slices.Breath;
            foreach (var part in held.Parts) { Mesh m = Sideways(part.Value); Vector3[] v = m.vertices; Vector3[] nn = m.normals; for (int i = 0; i < v.Length; i++) { v[i] = new Vector3(18.7f - v[i].x, v[i].y, -v[i].z); nn[i] = new Vector3(-nn[i].x, nn[i].y, -nn[i].z); } m.vertices = v; m.normals = nn; m.RecalculateBounds(); }
            await Slices.Breath;
            Made cock = seat.Done("anchor cock");
            const int bays = 9;
            await Slices.Breath;
            for (int i = 0; i < bays; i++)
                for (int k = 0; k < 4; k++)
                {
                    float z = (i + k * 0.25f + 0.1f) * Span / bays;
                    Quaternion lie = Quaternion.Euler(0f, k % 2 * 180f, 0f) * Quaternion.Euler(0f, 0f, k / 2 * 180f);
                    // Low ones hang over the low racks, high ones are the same thing upside down.
                    var at = new Vector3((k % 2 == 0 ? 1f : -1f) * (k / 2 == 0 ? 1f : -1f) * 20.6f, k / 2 == 0 ? -4.6f : 4.6f, 0f);
                    Turning(anchor, at, z, Vector3.right, 7.5f * (k % 2 == 0 ? 1f : -1f), 0f, true, lie);
                    Item it = Stand(new Made { Name = "Cock" }, new Vector3(0f, 0f, z));
                    Transform t = Joint(it.T, new Vector3(0f, at.y, 0f));
                    t.localRotation = at.x > 0f ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                    Raised(cock, t);
                    Raised(held, t);
                }
            // The walls: tall plates, their stripes running up and down, seams between, and dim slots of light.
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                Loft("Wall", Span / 10f, 4, r => { float d = r == 0 ? 1.2f : 0f; return new[] { new Vector2(s * (34f - d), -30f), new Vector2(s * (34f - d), -9f), new Vector2(s * (35.4f - d), -7.6f), new Vector2(s * (35.4f - d), 7.6f), new Vector2(s * (34f - d), 9f), new Vector2(s * (34f - d), 30f) }; }, new[] { dark, blued }, (r, e) => e == 2 ? 1 : 0, s);
            await Slices.Breath;
            for (int up = -1; up <= 1; up += 2)
                Loft("Plate", Span / 10f, 4, r => { float d = r == 0 ? 1.4f : 0f; return new[] { new Vector2(-35f, up * (30f - d)), new Vector2(-9f, up * (30f - d)), new Vector2(-7.6f, up * (32f - d)), new Vector2(7.6f, up * (32f - d)), new Vector2(9f, up * (30f - d)), new Vector2(35f, up * (30f - d)) }; }, new[] { dark, steel }, (r, e) => e == 1 || e == 3 ? 1 : 0, -up);
            var slot = new Cast();
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 3; k++) slot[lamp].Box(new Vector3(s * 35.1f, -4f + 4f * k, 0f), new Vector3(0.2f, 0.4f, 5.4f));
            await Slices.Breath;
            Made slots = slot.Done("slots");
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Stand(slots, new Vector3(0f, 0f, (i + 0.55f) * Span / 10f));
        }

        async void PalletsAir()
        {
            for (int i = 0; i < 20; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 30f, 0f, (i / 2 + 0.55f) * Span / 10f), default, new Vector2(26f, 20f), 0.2f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 10; i++)
                Wisp(true, i, new Vector3(0f, -24f, i * Span / 10f), default, new Vector2(40f, 9f), 0.1f, t => t.Accent);
        }

        // ---------------------------------------------------------------- the mainspring

        async void Mainspring()
        {
            // The spring itself, wound round the lane: a broad blade on edge, and outside it the next turn of it wound the other way.
            const float near = Span / 14f, far = Span / 9f;
            await Slices.Breath;
            Length a = Lay("Spring", Coil(new[] { new Vector2(18.4f, -2.9f), new Vector2(18.4f, 2.9f), new Vector2(17f, 2.9f), new Vector2(16.4f, 2.2f), new Vector2(16.4f, -2.2f), new Vector2(17f, -2.9f) }, near, 1f, 44, Span + near), spring, near);
            await Slices.Breath;
            Length b = Lay("Outer Spring", Coil(new[] { new Vector2(28.4f, -5f), new Vector2(28.4f, 5f), new Vector2(26.6f, 5f), new Vector2(26f, 4f), new Vector2(26f, -4f), new Vector2(26.6f, -5f) }, far, -1f, 40, Span + far), springDark, far);
            // It tightens by a tenth of a turn at every beat.
            jumps.Add(a); strides.Add(near * 0.1f);
            jumps.Add(b); strides.Add(-far * 0.1f);
            Case(dark, dark, 38f);
            // Six stays hold the turns apart, and lamps for whoever once came to oil it.
            const float period = Span / 12f;
            Transform run = Node("Stays", Vector3.zero);
            var c = new Cast();
            for (int k = 0; k < 6; k++)
            {
                await Slices.Breath;
                float t = (k + 0.5f) * Tunnel.TwoPi / 6f;
                Quaternion q = Quaternion.Euler(0f, 0f, t * Mathf.Rad2Deg);
                Vector3 o = q * Vector3.right;
                c[brass].Box(o * 22.4f + Vector3.forward * period * 0.5f, new Vector3(1.1f, 2.2f, period), q).Box(o * 21.4f + Vector3.forward * period * 0.5f, new Vector3(1f, 1.2f, period), q);
                c[blued].Lump(o * 21f + Vector3.forward * period * 0.25f, new Vector3(0.9f, 0.9f, 0.9f), Quaternion.identity, 0f, 10, 6);
                if (k % 2 == 0) c[lamp].Box(o * 23.4f + new Vector3(0f, 0f, period * 0.5f) + q * Vector3.up * 1.6f, new Vector3(0.5f, 0.3f, 2.6f), q);
            }
            await Slices.Breath;
            Raised(c.Done("stays"), run);
            await Slices.Breath;
            Strew(run, period);
        }

        void MainspringAir()
        {
            for (int i = 0; i < 24; i++)
                Wisp(true, i, Around((i % 3 * 2 + 0.5f) * Tunnel.TwoPi / 6f, 23f, (i + 0.5f) * Span / 24f), default, new Vector2(16f, 12f), 0.24f, t => t.Accent);
        }

        // ---------------------------------------------------------------- the way between

        /// <summary>The plate between two parts of the works, pierced once right through, with the jewels of a dozen arbors set round the hole.</summary>
        async void Bridge()
        {
            Transform g = Node("Plate", Vector3.zero);
            var mats = new[] { brass, dark, pale };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.9f + 0.7f * Mathf.Abs(u * 2f - 1f), a => 95f, -3f, 3f, 72, 0f, mats.Length, (a, r, face) => face == 0 || r < 16.6f ? 2 : r > 30f && r < 34f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Plate", made[i], mats[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                for (int k = 0; k < 12; k++)
                {
                    float a = (k + 0.5f) * Tunnel.TwoPi / 12f, r = k % 2 == 0 ? 21.6f : 25.4f;
                    Wheelwork.Jewel(c[pale], c[ruby], c[blued], new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, s * 3.1f), k % 2 == 0 ? 1.9f : 1.2f, s);
                }
                for (int k = 0; k < 8; k++) { float a = k * Tunnel.TwoPi / 8f; Wheelwork.Screw(c[blued], new Vector3(Mathf.Cos(a) * 32f, Mathf.Sin(a) * 32f, s * 3.6f), 1.7f, s, a * 2f); }
                // Dressed in long curved stripes, each a hair proud of the next.
                for (int k = -5; k <= 5; k++) if (Mathf.Abs(k) > 3) c[pale].Box(new Vector3(k * 8.6f, 0f, s * 3.12f), new Vector3(3.6f, 150f, 0.2f));
            }
            await Slices.Breath;
            Raised(c.Done("jewelled plate"), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
