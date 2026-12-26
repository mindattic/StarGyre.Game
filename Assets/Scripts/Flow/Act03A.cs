using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 21 to 25, the first half of act 3, HIGH WATER (RSG-T120, RSG-T128): a stolen ocean, and what lives in it.
    /// Everything about them is wired from here, bosses included, so building one edits no shared file. Until a stage has a case
    /// below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act03A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 21: return TheSpill();
                case 22: return ReefRun();
                case 24: return TheKelpShaft();
                case 23: case 25: return Act03B.Stage(number);
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Fathom>(21, "a drowned submarine whose every sonar pulse floods the ring higher, until you have only the top of it");
            BossCatalog.Add<Spineback>(22, "swells until its spines fill the ring, and draws them in one slice at a time");
            BossCatalog.Add<Mantle>(24, "closes its web right round the ring and leaves one long slit of light that wanders");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);
        static SceneStep Show(Action<Game> begin, float wait = 0f) => new SceneStep(begin, wait);

        // ---------------------------------------------------------------- 21

        static LevelDef TheSpill()
        {
            LevelDef l = StageKit.Open(21);
            l.Theme.Scenery = Scenery.Reef;         // the place is the stage's own: World/SpillStretches.cs
            l.Theme.Tunnel = Color.black;
            l.Theme.Background = new Color(0.02f, 0.07f, 0.1f);
            l.Theme.Fog = new Color(0.06f, 0.25f, 0.32f);
            l.Theme.Rock = new Color(0.2f, 0.42f, 0.46f);
            l.Theme.FogEnd = 175f;
            // Each wave: where its hollow starts and has wound to by its end, round from where you are now; which way it breaks; how long.
            Hazard Waves(Game g, params (float from, float to, int way, int rows)[] waves) => CurlingWave.Create(g, waves);
            const float Far = Mathf.PI;

            l.Add(new WaveStep(new WaveSpec { Pattern = "WWAWWAWWAWWA", Also = "Strafer", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.7f, DiveEvery = 2.5f, FireEvery = 3.4f, ShotSpeed = 15f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Wave breaking - ride under the curl", 2.2f));
            l.Add(Do(0.1f, g => Waves(g, (0f, 0.3f, 1, 24))));
            l.Add(new BannerStep("", "It closes the rest of the ring - get across before it does", 2f));
            l.Add(Do(0.1f, g => Waves(g, (0.9f, 1.7f, 1, 26), (1.7f + Far, 1.1f + Far, -1, 26))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "ACWWACWWACWW", Also = "Homer", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.7f, FormationSpin = 0.28f, DiveEvery = 2.3f, FireEvery = 2.9f, ShotSpeed = 15f, TimeLimit = 16f }));
            // The moment: everyone who got off Merrow, hanging over your head.
            l.Add(new BannerStep("", "Lights on the far wall", 1.6f));
            l.Add(Show(g => Flotilla.Create(g), 14f));
            StageKit.Breather(l, "Slack water - free points", 1.7f);
            l.Add(new BannerStep("", "A whole set coming through", 1.6f));
            l.Add(Do(0.1f, g => Waves(g, (0.5f, 1.3f, 1, 24), (1.3f + Far, 0.5f + Far, -1, 24), (0.5f, 1.5f, 1, 26), (2.6f, 3.6f, 1, 26))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BAWCBAWCBAWCBA", Also = "PackLeader", Streams = 4, SpinTurns = 1.6f, TwoRings = true, EnterTime = 2.6f, FormationSpin = 0.33f, DiveEvery = 2.1f, FireEvery = 2.5f, ShotSpeed = 16f, TimeLimit = 18f }));
            StageKit.BossFight(l, 21, "Pressure hull ahead - its sonar is still live");
            return l;
        }

        // ---------------------------------------------------------------- 22

        static LevelDef ReefRun()
        {
            LevelDef l = StageKit.Open(22);
            l.Theme.Background = new Color(0.03f, 0.1f, 0.14f);
            l.Theme.Fog = new Color(0.08f, 0.27f, 0.33f);
            l.Theme.FogStart = 12f; l.Theme.FogEnd = 115f;
            l.Theme.Rock = new Color(0.5f, 0.27f, 0.32f);        // the walls stand back, so that what opens and shuts stands out
            l.Theme.Accent = new Color(0.72f, 0.6f, 0.36f);
            // Four coral heads to a row, from yours round: o has opened for you as you arrive, x has shut, - is not there.
            Hazard Heads(Game g, float every, params string[] rows) => CoralFists.Create(g, every, rows);

            l.Add(Show(g => Drift.Create(g, Drift.Kind.Reef)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "PPLPPLPPLPPL", Also = "Sniper", Streams = 3, SpinTurns = -1.4f, EnterTime = 2.7f, DiveEvery = 2.4f, FireEvery = 3.3f, ShotSpeed = 15f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "The coral is opening and shutting - pass where it has just opened", 2.5f));
            l.Add(Do(0.1f, g => Heads(g, 2f, "-x-o", "x-ox", "oxx-")));
            l.Add(new BannerStep("", "Shoot a shut one and it breaks", 1.8f));
            l.Add(new TogetherStep(
                Do(0.6f, g => Heads(g, 1.8f, "xoxx", "xxox", "oxxo", "xxxo", "xoxx", "xxox")),
                new WaveStep(new WaveSpec { Pattern = "LPPLPPLPP", Also = "Swarm", Streams = 3, SpinTurns = 1.4f, EnterTime = 2.8f, FormationSpin = 0.26f, DiveEvery = 2.6f, FireEvery = 3.2f, ShotSpeed = 15f, TimeLimit = 14f })));
            // The moment: the reef spawns, and every spark of it is alive.
            l.Add(new BannerStep("", "Lights in the water - thousands", 1.8f));
            l.Add(Show(g => Spawning.Create(g), 14f));
            StageKit.Breather(l, "Through the spawn - free points", -1.6f, 14);
            l.Add(new BannerStep("", "The narrows of the reef", 1.6f));
            l.Add(Do(0.1f, g => Heads(g, 1.45f, "xxox", "oxxx", "xxox", "xoxx", "xxxo", "xoxx", "oxxx", "xxxo", "xxox")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "CPLPCPLPCPLPCP", Also = "Charger", Streams = 4, SpinTurns = -1.7f, TwoRings = true, EnterTime = 2.6f, FormationSpin = 0.35f, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 16f, TimeLimit = 18f }));
            StageKit.BossFight(l, 22, "Something armoured in the reef, guarding the spawn");
            return l;
        }

        // ---------------------------------------------------------------- 23

        static LevelDef TheKelpShaft()
        {
            LevelDef l = StageKit.Open(24);
            l.Theme.Scenery = Scenery.Reef;         // the place is the stage's own: World/KelpStretches.cs
            l.Theme.Tunnel = Color.black;
            l.Theme.Background = new Color(0.02f, 0.085f, 0.06f);
            l.Theme.Fog = new Color(0.07f, 0.25f, 0.16f);
            l.Theme.Rock = new Color(0.2f, 0.4f, 0.24f);
            l.Theme.StarSpeed = 0f;
            l.Theme.Stars = Color.black;
            l.Theme.FogStart = 26f; l.Theme.FogEnd = 160f;
            // Curtains in time with one another: how far apart, how far the swell carries the opening, how fast, and where each hangs.
            Hazard Curtains(Game g, float every, float reach, float beat, params float[] at) => KelpCurtains.Create(g, every, reach, beat, at);

            l.Add(Show(g => Drift.Create(g, Drift.Kind.Kelp)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "LLLLLLLLLL", Streams = 2, SpinTurns = 1.2f, EnterTime = 3f, DiveEvery = 2.6f, FireEvery = 3.6f, ShotSpeed = 14f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "The kelp moves as one - follow the opening round", 2.4f));
            l.Add(Do(0.1f, g => Curtains(g, 0.95f, 0.55f, 5.2f, 0f, 0f, 0.1f, 0.2f, 0.3f)));
            l.Add(new TogetherStep(
                Do(0.8f, g => Curtains(g, 0.85f, 0.8f, 4.6f, 0f, 0.3f, 0.6f, 0.9f, 1.2f, 1.5f, 1.8f, 2.1f)),
                new WaveStep(new WaveSpec { Pattern = "LALLALLAL", Also = "NetCaster", Streams = 3, SpinTurns = -1.2f, EnterTime = 3f, FormationSpin = 0.22f, DiveEvery = 2.7f, FireEvery = 3.2f, ShotSpeed = 14.5f, TimeLimit = 15f })));
            // The moment: something goes over, and for five seconds there is no light.
            l.Add(Show(g => Passing.Create(g), 13f));
            StageKit.Breather(l, "Light again - free points", 1.4f);
            l.Add(new BannerStep("", "The swell is getting up", 1.6f));
            l.Add(Do(0.1f, g => Curtains(g, 0.62f, 1f, 3.9f, 0f, 0.3f, 0.6f, 0.9f, 1.2f, 1.1f, 0.8f, 0.5f, 0.2f, -0.1f, -0.4f, -0.7f, -1f, -1.3f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "ALWLALWLALWLA", Also = "Minelayer", Streams = 3, SpinTurns = 1.5f, TwoRings = true, EnterTime = 2.8f, FormationSpin = 0.3f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 15.5f, TimeLimit = 18f }));
            StageKit.BossFight(l, 24, "Nothing on sensors - but the wall just moved");
            return l;
        }
    }

    // ================================================================ shared

    /// <summary>What the three stages build with.</summary>
    static class Brine
    {
        public static readonly Color Foam = new Color(0.66f, 0.86f, 0.88f), Deep = new Color(0.035f, 0.17f, 0.23f), Mid = new Color(0.06f, 0.29f, 0.35f), Bright = new Color(0.12f, 0.52f, 0.55f), Warm = new Color(1f, 0.72f, 0.36f);

        public static Vector3 At(float a, float r, float z = 0f) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
        public static float Rail => Railscape.I != null ? Railscape.I.CurrentTheme.RailSpeed * Railscape.I.SpeedScale : 30f;
        public static Vector3 Bend(float z) => Railscape.I != null ? Railscape.I.Bend(Mathf.Clamp(z, 0f, 200f)) : Vector3.zero;

        /// <summary>Puts a length of something on the rail at this depth, lying along it. Level with the ring it is dead true, so
        /// that what is judged there is what is seen.</summary>
        public static void OnRail(Transform t, float z, float length)
        {
            float k = Tunnel.EaseInOut(z / 24f), k2 = Tunnel.EaseInOut((z + length) / 24f);
            Vector3 a = Bend(z) * k, b = Bend(z + length) * k2;
            t.localPosition = a + new Vector3(0f, 0f, z);
            t.localRotation = Quaternion.LookRotation(b - a + Vector3.forward * length);
        }

        /// <summary>Lets go of the meshes made for one thing; the soft-light card belongs to everyone.</summary>
        public static void Release(GameObject root)
        {
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh == Look.HaloCard) f.sharedMesh = null;
            MeshKit.ReleaseOwned(root);
        }

        /// <summary>A plain see-through colour for a flat sheet.</summary>
        public static Material Veil(Color c)
        {
            Material m = Look.Smoke();
            m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            m.SetColor("_BaseColor", c);
            return m;
        }
    }

    /// <summary>A surface drawn afresh every frame: water, leaves, skin.</summary>
    public sealed class Weave
    {
        readonly Mesh mesh;
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<int> t = new List<int>();
        public readonly MeshRenderer R;

        public Weave(Transform on, string name, Material m)
        {
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            R = MeshKit.Child(on, name, mesh, m, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
        }

        public void Clear() => v.Clear();
        /// <summary>Seen from the side from which a, b, c, d run clockwise.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { v.Add(a); v.Add(b); v.Add(c); v.Add(a); v.Add(c); v.Add(d); }
        /// <summary>Seen from the side away from this point.</summary>
        public void From(Vector3 inside, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { if (Vector3.Dot(Vector3.Cross(c - a, d - b), (a + c) * 0.5f - inside) < 0f) Quad(a, d, c, b); else Quad(a, b, c, d); }
        public void Both(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Quad(a, b, c, d); Quad(a, d, c, b); }
        public void Tri(Vector3 a, Vector3 b, Vector3 c) { v.Add(a); v.Add(b); v.Add(c); }

        /// <summary>
        /// Finishes the pieces of one body of water: smooth across all of them, foam fading into what lies round it. of: for each piece
        /// how much of it is foam, and how high in the wave it stands (0 trough, 1 crest).
        /// </summary>
        public static void Wet(Weave[] pieces, Vector2[] of)
        {
            shared.Clear();
            for (int k = 0; k < pieces.Length; k++)
            {
                List<Vector3> p = pieces[k].v;
                for (int i = 0; i + 2 < p.Count; i += 3)
                {
                    Vector3 n = Vector3.Cross(p[i + 1] - p[i], p[i + 2] - p[i]);
                    for (int j = 0; j < 3; j++)
                    {
                        shared.TryGetValue(p[i + j], out (Vector3 n, Vector3 of) at);
                        shared[p[i + j]] = (at.n + n, at.of + new Vector3(of[k].x, of[k].y, 1f));
                    }
                }
            }
            foreach (Weave w in pieces)
            {
                w.normals.Clear(); w.kind.Clear();
                foreach (Vector3 p in w.v) { (Vector3 n, Vector3 share) = shared[p]; w.normals.Add(n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up); w.kind.Add(new Vector2(share.x, share.y) / share.z); }
                w.Done(true);
            }
        }
        static readonly Dictionary<Vector3, (Vector3 n, Vector3 of)> shared = new Dictionary<Vector3, (Vector3 n, Vector3 of)>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> kind = new List<Vector2>();

        /// <summary>The same for meshes that are made once: water that streams past or breaks. of is as for Wet.</summary>
        public static void Wet(Mesh[] pieces, Vector2[] of)
        {
            Winding.Smooth(-2f, pieces);
            var share = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Place(Vector3 p) => Vector3Int.RoundToInt(p * 40f);
            var at = new Vector3[pieces.Length][];
            for (int k = 0; k < pieces.Length; k++)
                foreach (Vector3 p in at[k] = pieces[k].vertices) { share.TryGetValue(Place(p), out Vector3 was); share[Place(p)] = was + new Vector3(of[k].x, of[k].y, 1f); }
            for (int k = 0; k < pieces.Length; k++)
            {
                var uv = new Vector2[at[k].Length];
                for (int i = 0; i < uv.Length; i++) { Vector3 w = share[Place(at[k][i])]; uv[i] = new Vector2(w.x, w.y) / w.z; }
                pieces[k].uv = uv;
            }
        }

        static Material skin;
        /// <summary>What such water is drawn with: its colour deep down, where light comes through, and its foam.</summary>
        public static Material Water(Color deep, Color thin, Color foam)
        {
            if (skin == null) { Shader s = Resources.Load<Shader>("Shaders/WaterSkin"); if (s == null || !s.isSupported) return Look.Lit(thin, 0.3f); skin = new Material(s); }
            string name = "water skin " + ColorUtility.ToHtmlStringRGB(deep) + ColorUtility.ToHtmlStringRGB(thin);
            if (skins.TryGetValue(name, out Material m) && m != null) return m;
            m = new Material(skin) { name = name };
            m.SetColor("_Deep", deep); m.SetColor("_Thin", thin); m.SetColor("_Foam", foam);
            return skins[name] = m;
        }
        static readonly Dictionary<string, Material> skins = new Dictionary<string, Material>();

        public void Done() => Done(false);
        void Done(bool wet)
        {
            bool more = t.Count != v.Count;
            if (more) { if (t.Count > v.Count) t.RemoveRange(v.Count, t.Count - v.Count); while (t.Count < v.Count) t.Add(t.Count); mesh.Clear(); }
            mesh.SetVertices(v);
            if (more) mesh.SetTriangles(t, 0);
            if (wet) { mesh.SetNormals(normals); mesh.SetUVs(0, kind); } else mesh.RecalculateNormals();
            mesh.bounds = new Bounds(new Vector3(0f, 0f, 60f), new Vector3(300f, 300f, 400f));
        }
    }

    /// <summary>
    /// Something flown through for seconds at a time, row after row, riding the rail at the scenery's own pace and along its bends.
    /// Each kind says what of a row is solid, here and at a moment to come.
    /// </summary>
    public abstract class Stretch : Hazard
    {
        protected sealed class Row { public float S, Gap, Shut, Rise; public int N, Leg, Way; public bool Built, Done, Passed; public Transform T; public object Own; }
        protected const float First = 150f;
        protected readonly List<Row> Rows = new List<Row>();
        protected float Flown, Clock;
        protected virtual float Deep => 1.6f;
        protected virtual float Long => 4f;
        float hurt;

        protected static T Begin<T>(Game g, string name) where T : Stretch
        {
            var go = new GameObject(name);
            go.transform.SetParent(g.HazardRoot, false);
            return go.AddComponent<T>();
        }

        protected abstract void Build(Row r);
        /// <summary>z: how far off the row is; t: in how many seconds it is level with the ring.</summary>
        protected virtual void Pose(Row r, float z, float t, float dt) { }
        /// <summary>Does it touch a hull this wide at p, so many seconds from now?</summary>
        protected abstract bool Hits(Row r, Vector2 p, float hull, float later);
        protected virtual float Lane(Row r, float t, float from) => float.NaN;
        protected virtual float Early => 0.36f;
        protected virtual bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game) => Hits(r, p, 0.05f, 0f);

        public override void Tick(float dt, Game game)
        {
            float speed = Mathf.Max(1f, Brine.Rail);
            Flown += speed * dt; Clock += dt; hurt -= dt;
            PlayerShip ship = game.Player;
            bool any = false;
            foreach (Row r in Rows)
            {
                if (r.Done) continue;
                any = true;
                float z = r.S - Flown;
                if (z > First) break;
                if (!r.Built)
                {
                    r.Built = true;
                    r.T = Smith.Node(transform, "Row");
                    Build(r);
                }
                Brine.OnRail(r.T, z, Long);
                Pose(r, z, z / speed, dt);
                if (z < -16f - Long) { r.Done = true; Free(r.T.gameObject); continue; }
                if (!r.Passed && z < -2f) { r.Passed = true; if (ship.Alive) game.AddScore(50, ship.Position); }
                if (hurt <= 0f && ship.Alive && Mathf.Abs(z + Middle - ship.Position.z) < Deep && Hits(r, ship.Position, HullHalf, 0f)) { hurt = 0.6f; game.PlayerCrash(); }
            }
            if (!any) Remove();
        }

        protected virtual float Middle => 0f;
        protected virtual void Free(GameObject row) => Destroy(row);

        public override bool Threatens(float angle, float within)
        {
            var p = Brine.At(angle, Tunnel.RingRadius);
            float speed = Mathf.Max(1f, Brine.Rail);
            int leg = 0;
            foreach (Row r in Rows)
            {
                float z = r.S - Flown + Middle;
                if (r.Done || z < -Deep) continue;
                if (leg == 0) leg = r.Leg;
                if (z > speed * within + Deep || r.Leg != leg) return false;
                if (Hits(r, p, HullHalf + 0.1f, Mathf.Max(0f, z / speed))) return true;
            }
            return false;
        }

        public override float LaneAt(float angle)
        {
            float speed = Mathf.Max(1f, Brine.Rail);
            foreach (Row r in Rows)
            {
                float t = (r.S - Flown + Middle) / speed;
                if (r.Done || t < -0.5f * Deep / speed) continue;      // not on to the next until this one is behind it
                return t < Early ? Lane(r, Mathf.Max(0f, t), angle) : float.NaN;
            }
            return float.NaN;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (Row r in Rows)
            {
                float z = r.S - Flown + Middle;
                if (r.Done || !r.Built || z < 2f || z < prevZ) continue;
                if (z > zz) return false;
                if (Shot(r, b, new Vector3(b.x, b.y, z), z / Mathf.Max(1f, Brine.Rail), damage, game)) { Effects.I.Sparks(b, Brine.Foam, 2); return true; }
            }
            return false;
        }
    }

    /// <summary>
    /// What hangs in the water and streams by: soft specks, each with its own drift and beat. Spray in the pipe, plankton on the
    /// reef, snow and bubbles in the kelp.
    /// </summary>
    public sealed class Drift : StageScene
    {
        public enum Kind { Reef, Kelp }
        Specks specks;

        public static void Create(Game g, Kind kind)
        {
            var d = Begin<Drift>(g, "Drift");
            Color[] hues = kind == Kind.Reef ? new[] { new Color(1f, 0.8f, 0.45f), new Color(0.4f, 0.8f, 0.85f) } : new[] { new Color(0.6f, 0.95f, 0.6f), new Color(0.3f, 0.7f, 0.5f) };
            d.specks = new Specks(d.transform, 150, hues, 10f, 24f, 0.09f, 0.2f, 0.5f);
        }

        protected override void Step(float dt) => specks.Tick(dt, Rail, Age, 1f, null);
        protected override void OnDestroy() => Brine.Release(gameObject);
    }

    /// <summary>A cloud of soft lights in one mesh.</summary>
    public sealed class Specks
    {
        const float Near = -14f, Far = 128f;
        readonly Vector3[] at, off, verts;
        readonly float[] size, beat;
        readonly Color[] hue, colors;
        readonly Mesh mesh;
        readonly float inner, outer, bright;

        public Specks(Transform on, int n, Color[] hues, float inner, float outer, float small, float big, float bright)
        {
            this.inner = inner; this.outer = outer; this.bright = bright;
            at = new Vector3[n]; off = new Vector3[n]; size = new float[n]; beat = new float[n]; hue = new Color[n];
            verts = new Vector3[n * 4]; colors = new Color[n * 4];
            var uv = new Vector2[n * 4]; var tris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                Place(i, Random.Range(Near, Far));
                size[i] = Mathf.Lerp(small, big, Random.value * Random.value); beat[i] = Random.Range(0f, 6.28f); hue[i] = hues[i % hues.Length];
                uv[i * 4] = Vector2.zero; uv[i * 4 + 1] = Vector2.right; uv[i * 4 + 2] = Vector2.one; uv[i * 4 + 3] = Vector2.up;
                int[] q = { 0, 2, 1, 0, 3, 2 };
                for (int k = 0; k < 6; k++) tris[i * 6 + k] = i * 4 + q[k];
            }
            mesh = new Mesh { name = "specks" };
            mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uv; mesh.triangles = tris;
            mesh.bounds = new Bounds(new Vector3(0f, 0f, 60f), Vector3.one * 500f);
            MeshKit.Child(on, "Specks", mesh, Look.Particle(1f), Vector3.zero, Vector3.zero);
        }

        void Place(int i, float z)
        {
            float a = Random.Range(0f, Tunnel.TwoPi), r = Mathf.Sqrt(Random.Range(inner * inner, outer * outer));
            at[i] = Brine.At(a, r, z); off[i] = Vector3.zero;
        }

        /// <summary>away: what they shy from, if anything does come among them.</summary>
        public void Tick(float dt, float speed, float age, float show, IList<Vector3> away)
        {
            for (int i = 0; i < at.Length; i++)
            {
                at[i].z -= speed * dt;
                if (at[i].z < Near) Place(i, at[i].z + Far - Near);
                float z = at[i].z, b = beat[i];
                Vector3 p = at[i] + new Vector3(Mathf.Sin(age * 0.7f + b), Mathf.Sin(age * 0.9f + b * 2f), 0f) * 0.7f;
                if (away != null)
                    foreach (Vector3 w in away)
                    {
                        Vector3 d = p + off[i] - w;
                        float m = d.sqrMagnitude;
                        if (m < 16f) off[i] += d.normalized * (dt * 9f * (4f - Mathf.Sqrt(m)));
                    }
                off[i] *= 1f - 0.8f * dt;
                p += off[i] + Brine.Bend(z);
                float pulse = 0.55f + 0.45f * Mathf.Sin(age * 2.6f + b * 3f), k = show * bright * pulse * Mathf.Clamp01((Far - 8f - z) / 45f) * Mathf.Clamp01((z - Near) / 9f), s = size[i] * (0.8f + 0.4f * pulse);
                Color c = hue[i] * k; c.a = 1f;
                for (int e = 0; e < 4; e++) { verts[i * 4 + e] = p + new Vector3(e == 0 || e == 3 ? -s : s, e < 2 ? -s : s, 0f); colors[i * 4 + e] = c; }
            }
            mesh.vertices = verts; mesh.colors = colors;
        }
    }

    // ================================================================ 21

    /// <summary>Boats, bow along +z, keel in the water at y 0.</summary>
    static class Vessel
    {
        public static void Hull(Sculpt s, float length, float beam, float high)
        {
            Vector3[] Rib(float t, float w, float lift) { float z = length * (t - 0.5f); return new[] { new Vector3(-beam * w * 0.5f, high * (0.45f + lift), z), new Vector3(-beam * w * 0.42f, -high * 0.2f + high * lift * 0.4f, z), new Vector3(0f, -high * 0.5f + high * lift, z), new Vector3(beam * w * 0.42f, -high * 0.2f + high * lift * 0.4f, z), new Vector3(beam * w * 0.5f, high * (0.45f + lift), z) }; }
            Forms.Loft(s, new[] { Rib(0f, 0.8f, 0.08f), Rib(0.2f, 1f, 0f), Rib(0.65f, 1f, 0.02f), Rib(0.88f, 0.55f, 0.16f), Rib(1.03f, 0.06f, 0.36f) });
        }

        public static void Make(Transform on, int kind, int n, out MeshRenderer lamp)
        {
            Sculpt hull = new Sculpt(), up = new Sculpt(), lit = new Sculpt(), red = new Sculpt(), green = new Sculpt();
            float len, beam, high, mast;
            Color[] paint = { new Color(0.34f, 0.1f, 0.08f), new Color(0.09f, 0.17f, 0.28f), new Color(0.2f, 0.22f, 0.21f), new Color(0.32f, 0.27f, 0.12f) };
            if (kind == 0)          // ferry: decks of windows, everybody aboard
            {
                len = 17f; beam = 4f; high = 2.4f; mast = 7f;
                up.Box(new Vector3(0f, 1.9f, -1f), new Vector3(3.5f, 1.6f, 12f)).Box(new Vector3(0f, 3.4f, -1.4f), new Vector3(3f, 1.4f, 9.5f)).Box(new Vector3(0f, 4.6f, 1.8f), new Vector3(2.4f, 1.1f, 2.4f)).Tube(new[] { new Vector3(0f, 4f, -4f), new Vector3(0f, 6f, -4.4f) }, new[] { 0.75f, 0.65f }, 8);
                for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 9; i++) lit.Box(new Vector3(e * 1.78f, 2f, -6f + i * 1.25f), new Vector3(0.1f, 0.5f, 0.75f)).Box(new Vector3(e * 1.53f, 3.6f, -5.4f + i * 1f), new Vector3(0.1f, 0.45f, 0.6f));
            }
            else if (kind == 1)     // trawler
            {
                len = 9f; beam = 2.8f; high = 2f; mast = 6f;
                up.Box(new Vector3(0f, 1.9f, 0.9f), new Vector3(1.9f, 2f, 2.2f)).Beam(new Vector3(0f, 1f, -1.6f), new Vector3(0f, 5.2f, -1.6f), 0.2f).Beam(new Vector3(0f, 4.8f, -1.6f), new Vector3(0f, 3f, -4.6f), 0.16f).Beam(new Vector3(-1.2f, 3f, -3.7f), new Vector3(1.2f, 3f, -3.7f), 0.14f).Beam(new Vector3(0f, 5.2f, -1.6f), new Vector3(0f, 1.5f, 4.3f), 0.05f);
                lit.Box(new Vector3(0f, 2.3f, 2.03f), new Vector3(1.5f, 0.45f, 0.1f)).Box(new Vector3(0.98f, 2.3f, 0.9f), new Vector3(0.1f, 0.45f, 1.4f)).Box(new Vector3(-0.98f, 2.3f, 0.9f), new Vector3(0.1f, 0.45f, 1.4f));
            }
            else                    // coaster: boxes on deck with lights strung between them, people living in them
            {
                len = 14f; beam = 3.6f; high = 2.4f; mast = 6.4f;
                for (int i = 0; i < 6; i++) up.Box(new Vector3(i % 2 == 0 ? -0.85f : 0.85f, 1.7f + (i % 3 == 0 ? 1.1f : 0f), 4f - i * 1.2f), new Vector3(1.6f, 1.1f + (i % 3 == 0 ? 1.1f : 0f), 2.3f));
                up.Box(new Vector3(0f, 2.8f, -5f), new Vector3(3f, 3.4f, 2.4f));
                lit.Box(new Vector3(0f, 4f, -3.76f), new Vector3(2.4f, 0.4f, 0.1f));
                for (int i = 0; i < 8; i++) lit.Box(new Vector3(1.7f * Mathf.Sin(i * 1.7f), 3.1f + 0.3f * Mathf.Cos(i), 5f - i * 1.1f), Vector3.one * 0.2f);
            }
            Hull(hull, len, beam, high);
            up.Beam(new Vector3(0f, 2f, -len * 0.1f), new Vector3(0f, mast, -len * 0.1f), 0.14f);
            red.Box(new Vector3(-beam * 0.52f, high * 0.55f, len * 0.2f), Vector3.one * 0.34f);
            green.Box(new Vector3(beam * 0.52f, high * 0.55f, len * 0.2f), Vector3.one * 0.34f);
            Forms.Put(on, "Hull", hull, Skins.Of(Surface.Plate, paint[n % 4] * 1.15f, 4f));
            Forms.Put(on, "House", up, Skins.Of(Surface.Plate, new Color(0.42f, 0.43f, 0.4f), 4f, 0.08f));
            Forms.Put(on, "Windows", lit, Look.Glow(Brine.Warm, 1.7f));
            Forms.Put(on, "Port", red, Look.Glow(new Color(1f, 0.12f, 0.08f), 2f));
            Forms.Put(on, "Starboard", green, Look.Glow(new Color(0.08f, 1f, 0.3f), 1.8f));
            lamp = MeshKit.Child(on, "Signal", Look.HaloCard, Look.Halo(new Color(0.95f, 0.95f, 0.8f), 1f), new Vector3(0f, mast, -len * 0.1f), Vector3.zero, 1f).GetComponent<MeshRenderer>();
        }
    }

    /// <summary>
    /// The stage's set piece. Everyone who got off the coasts of Merrow, in anything that floats, keeping station on the water over
    /// your head: hulls up, masts down at you, running lights on. As you come under them the signal lamps begin, one boat and then
    /// the next, the same short message down the whole line.
    /// </summary>
    public sealed class Flotilla : StageScene
    {
        const int Count = 13;
        const float Lasts = 13.5f;
        sealed class Boat { public Transform T; public float Z, A, Beat; public MeshRenderer Lamp; public bool Heard; }
        readonly List<Boat> boats = new List<Boat>();
        static readonly string Message = "101010001110111011100010101000000";

        public static void Create(Game g)
        {
            var f = Begin<Flotilla>(g, "Flotilla");
            for (int i = 0; i < Count; i++)
            {
                var b = new Boat { T = Smith.Node(f.transform, "Boat"), Z = 142f + i * 12.5f, A = Mathf.PI * 0.5f + (i % 3 - 1) * 0.5f + 0.1f * (Forms.Hash(i) - 0.5f), Beat = i * 0.37f };
                Vessel.Make(b.T, i % 3 == 0 ? 0 : i % 3 == 1 ? 1 : 2, i, out b.Lamp);
                f.boats.Add(b);
            }
            f.Step(0f);
        }

        protected override void Step(float dt)
        {
            foreach (Boat b in boats)
            {
                b.Z -= Rail * 0.72f * dt;       // they are under way too
                bool on = b.Z > -30f;
                if (b.T.gameObject.activeSelf != on) b.T.gameObject.SetActive(on);
                if (!on) continue;
                float roll = 5f * Mathf.Sin(Age * 1.1f + b.Beat * 5f);
                b.T.localPosition = Bend(Mathf.Max(0f, b.Z)) + Brine.At(b.A, 20.5f, b.Z);
                b.T.localRotation = Tunnel.FaceCentre(b.A) * Quaternion.Euler(3f * Mathf.Sin(Age * 0.8f + b.Beat * 3f), 0f, roll);
                bool send = b.Z < 88f && Message[(int)((Age * 6.5f + b.Beat * 6f) % Message.Length)] == '1';
                float near = Mathf.Clamp01((118f - b.Z) / 30f);
                b.Lamp.enabled = near > 0f;
                b.Lamp.transform.rotation = Quaternion.identity;
                b.Lamp.transform.localScale = Vector3.one * (send ? 5.6f : 1.5f);
                Look.Fade(b.Lamp, new Color(0.95f, 0.95f, 0.78f) * ((send ? 0.95f : 0.3f) * near), Color.black, 0.999f);
                if (!b.Heard && b.Z < 46f) { b.Heard = true; AudioHub.I.Play(Sfx.Ping, 0.45f, 1.5f); AudioHub.I.Play(Sfx.Ping, 0.3f, 0.75f); }
            }
            if (Age > Lasts + 7f) Destroy(gameObject);
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }

    /// <summary>
    /// A wave that stands up out of the wall of water and breaks round the inside of the pipe. Its face is on one side of the hollow
    /// and the falling lip on the other; the lip lands further and further round until it has closed the whole ring except the
    /// hollow under the curl, which winds on ahead of you. Sizes are world units; the water is solid from Inner outward.
    /// </summary>
    public sealed class CurlingWave : Stretch
    {
        const float Pitch = 3.2f, Wall = 21.5f, Half = 0.4f, Trunk = 0.8f, Rest = 1.25f;
        static readonly Color Hollow = new Color(0.16f, 0.72f, 0.7f);
        protected override float Long => Pitch;
        protected override float Middle => Pitch * 0.5f;
        protected override float Deep => Pitch * 0.5f + 0.4f;
        static float Inner(Row r) => Mathf.Lerp(Wall - 1f, 4.7f, r.Rise);
        float heard;

        public static CurlingWave Create(Game g, (float from, float to, int way, int rows)[] waves)
        {
            var b = Begin<CurlingWave>(g, "CurlingWave");
            float s = First, you = g.Player.Angle;
            int n = 0, leg = 0;
            foreach ((float from, float to, int way, int rows) in waves)
            {
                leg++;
                for (int i = 0; i <= rows; i++, s += Pitch)
                {
                    float k = i / (float)rows;
                    b.Rows.Add(new Row
                    {
                        S = s, N = n++, Leg = leg, Way = way, Gap = you + Mathf.Lerp(from, to, Tunnel.EaseInOut(k)),
                        Rise = Tunnel.EaseOut(i / 6f) * Tunnel.EaseInOut((rows - i) / 2f), Shut = Mathf.Lerp(0.55f, Tunnel.TwoPi - 2f * Half - Trunk + 0.1f, Tunnel.EaseInOut((k - 0.12f) / 0.62f))
                    });
                }
                s += Brine.Rail * Rest;
            }
            return b;
        }

        static float A(Row r, float off) => r.Gap + r.Way * off;
        static Vector3[] Face(Row r, float z)
        {
            float i = Inner(r), k = r.Rise, m = Mathf.Lerp(Wall, 8f, k), j = 0.6f * (Forms.Hash(r.N) - 0.5f);
            Vector3 P(float off, float rad) => Brine.At(A(r, off), rad, z);
            return new[]
            {
                P(-Half - Trunk - 0.35f, Wall + 1f), P(-Half - Trunk - 0.08f, Mathf.Lerp(Wall, 12f, k)), P(-Half - Trunk + 0.1f, m + j * 0.5f), P(-Half - 0.42f, i + 0.9f + j), P(-Half - 0.1f, i), P(-Half + 0.24f * k, i - 0.5f * k),
                P(-Half + 0.03f, i + 0.8f), P(-Half - 0.03f, m - 0.4f), P(-Half, Mathf.Lerp(Wall, 11f, k)), P(-Half - 0.06f, Mathf.Lerp(Wall, 15f, k)), P(-Half - 0.2f, Wall + 1f)
            };
        }

        const int Falls = 24;
        static Vector3[] Lip(Row r, float z)
        {
            float i = Inner(r), k = r.Rise;
            var p = new Vector3[Falls + 5];
            p[0] = Brine.At(A(r, Half + 0.02f), Wall + 1f, z); p[1] = Brine.At(A(r, Half), Mathf.Lerp(Wall, 10f, k), z);
            for (int n = 0; n <= Falls; n++)
            {
                float t = n / (float)Falls, end = Mathf.Clamp01((1f - t) * 4f);
                p[n + 2] = Brine.At(A(r, Half + 0.02f + t * r.Shut), Mathf.Lerp(i + 1.7f, i + 0.5f + 0.24f * Mathf.Sin(n * 0.8f + r.N * 0.5f) + 0.14f * Mathf.Sin(n * 1.9f - r.N * 0.8f), n == 0 ? 0.35f : end), z);
            }
            p[Falls + 3] = Brine.At(A(r, Half + r.Shut + 0.04f), Mathf.Lerp(Wall, 11f, k), z); p[Falls + 4] = Brine.At(A(r, Half + r.Shut + 0.1f), Wall + 1f, z);
            return p;
        }

        protected override void Build(Row r)
        {
            Row next = r.N + 1 < Rows.Count && Rows[r.N + 1].Leg == r.Leg ? Rows[r.N + 1] : null;
            if (next == null) return;
            Sculpt body = new Sculpt(), falls = new Sculpt(), foam = new Sculpt(), lit = new Sculpt();
            Vector3[] a = Face(r, 0f), b = Face(next, Pitch), c = Lip(r, 0f), d = Lip(next, Pitch);
            // Each length runs on a little into the next, so that no slit opens between them where the way bends.
            for (int k = 0; k < a.Length; k++) b[k] += (b[k] - a[k]) * 0.14f;
            for (int k = 0; k < c.Length; k++) d[k] += (d[k] - c[k]) * 0.14f;
            // Open at both ends: the next length of it carries straight on from this one.
            for (int k = 0; k + 1 < a.Length; k++) { Vector3 m = (a[k] + a[k + 1] + b[k] + b[k + 1]) * 0.25f, o = m - Brine.At(A(r, -Half - 0.55f), Mathf.Max(12f, Inner(r) + 2f)); o.z = 0f; (k >= 3 && k <= 5 && r.Rise > 0.3f ? foam : body).Face(a[k], b[k], b[k + 1], a[k + 1], k == 5 ? -m + Vector3.forward * m.z : o); }
            for (int k = 0; k + 1 < c.Length; k++)
                if (k < 2 || k > Falls + 1) (k < 2 || r.Rise <= 0.3f ? falls : foam).Sheet(c[k], d[k], d[k + 1], c[k + 1]);
                else { Vector3 m = -(c[k] + c[k + 1]); m.z = 0f; (k > Falls - 1 && r.Rise > 0.3f ? foam : falls).Face(c[k], d[k], d[k + 1], c[k + 1], m); }
            // The light comes through where the water is thin: both sides of the hollow.
            Vector3 mid = Brine.At(r.Gap, 9f, Pitch * 0.5f);
            void Glass(Vector3 p, Vector3 q, Vector3 s, Vector3 t) { Vector3 o = (mid - (p + q + s + t) * 0.25f).normalized; lit.Face(p + o * 0.05f, q + o * 0.05f, s + o * 0.05f, t + o * 0.05f, o); }
            for (int k = 6; k < 9; k++) Glass(a[k], b[k], b[k + 1], a[k + 1]);
            for (int k = 0; k < 2; k++) Glass(c[k], d[k], d[k + 1], c[k + 1]);
            // White water lies in the skin itself: torn along the tip of the curl and at the edge that is still running round (RSG-T303).
            Material wet = Weave.Water(Brine.Deep, Brine.Mid * 1.4f, Brine.Foam * 0.8f);
            var made = new List<Mesh>(); var kinds = new List<Vector2>();
            void Put(string name, Sculpt of, float torn, float high)
            {
                Mesh m = of.Done(name);
                if (m.vertexCount == 0) { UnityEngine.Object.Destroy(m); return; }
                MeshKit.Child(r.T, name, m, wet, Vector3.zero, Vector3.zero); made.Add(m); kinds.Add(new Vector2(torn, high));
            }
            Put("Water", body, 0.22f, 0.7f); Put("Falling Water", falls, 0.42f, 0.6f); Put("Foam", foam, 0.75f, 1f);
            Weave.Wet(made.ToArray(), kinds.ToArray());
            Forms.Put(r.T, "Thin Water", lit, Look.Lit(Hollow * 0.75f, 0.35f));
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            if (z < 0f) Part(r, z);
            heard -= dt;
            if (heard > 0f || Mathf.Abs(z - 24f) > 3f || r.Rise < 0.5f) return;
            heard = 0.42f;
            AudioHub.I.Play(Sfx.Boom, 0.32f, Random.Range(0.28f, 0.4f));
            Juice.I.Shake(0.05f);
            Effects.I.Sparkle(r.T.TransformPoint(Brine.At(A(r, Half + r.Shut), 8f)), Brine.Foam, 6, 1.3f);
        }

        /// <summary>Once by you it falls away outward, each point by how far past it is, so that it stays whole and never hides you.</summary>
        static void Part(Row r, float z)
        {
            var own = (List<(Mesh mesh, Vector3[] rest, Vector3[] now)>)r.Own;
            if (own == null)
            {
                r.Own = own = new List<(Mesh, Vector3[], Vector3[])>();
                foreach (MeshFilter f in r.T.GetComponentsInChildren<MeshFilter>()) own.Add((f.sharedMesh, f.sharedMesh.vertices, f.sharedMesh.vertices));
            }
            foreach ((Mesh mesh, Vector3[] rest, Vector3[] now) in own)
            {
                for (int i = 0; i < rest.Length; i++)
                {
                    float by = Mathf.Max(0f, -1.2f - z - rest[i].z), out1 = 1f + 0.2f * by + 0.05f * by * by;
                    now[i] = new Vector3(rest[i].x * out1, rest[i].y * out1, rest[i].z);
                }
                mesh.vertices = now;
                mesh.RecalculateBounds();
            }
        }

        protected override void Free(GameObject row) { Brine.Release(row); Destroy(row); }
        void OnDestroy() => Brine.Release(gameObject);

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            float d = p.magnitude;
            if (d < Inner(r) - hull || r.Rise < 0.12f) return false;
            float off = Tunnel.Delta(r.Gap, Mathf.Atan2(p.y, p.x)) * r.Way, w = hull / Mathf.Max(1f, d);
            if (Mathf.Abs(off) < Half - w) return false;
            float past = off > 0f ? off : off + Tunnel.TwoPi;       // from the hollow round the way it breaks
            return past < Half + r.Shut + w || past > Tunnel.TwoPi - Half - Trunk - w;
        }

        protected override float Lane(Row r, float t, float from) => Tunnel.Wrap(from + Mathf.Clamp(Tunnel.Delta(from, r.Gap), -1.3f, 1.3f));
        protected override float Early => 1.1f;
    }

    // ================================================================ 22

    /// <summary>
    /// Coral heads as big as houses, grown in from the canyon walls until they meet across the way. Each is a fist of thick arms
    /// that opens to feed and shuts again, on a beat of its own: about two seconds open. The one that stands open far off will have
    /// shut by the time you get there. Fire enough into a shut one and it breaks off.
    /// </summary>
    public sealed class CoralFists : Stretch
    {
        const float Half = Mathf.PI / 4f, Inner = 4.4f, Root = 12.6f, Period = 4.2f, Stiff = 0.42f;
        const int Arms = 5, Toughness = 14;
        sealed class Head { public float At, Off, Open; public bool Broken, Lit; public int Hp = Toughness; public Transform T; public readonly Transform[] Arm = new Transform[Arms]; public MeshRenderer Eyes; public float Flinch; }
        static readonly Color[] Hues = { new Color(0.52f, 0.17f, 0.23f), new Color(0.5f, 0.27f, 0.13f), new Color(0.36f, 0.16f, 0.36f), new Color(0.2f, 0.33f, 0.35f) };
        static Material glad, angry;
        protected override float Deep => 2f;
        protected override float Early => 0.95f;

        public static CoralFists Create(Game g, float every, string[] rows)
        {
            var c = Begin<CoralFists>(g, "Coral Fists");
            glad = Look.Glow(new Color(1f, 0.8f, 0.3f), 1.5f); angry = Look.Glow(new Color(1f, 0.16f, 0.12f), 1.7f);
            float s = First, turn = g.Player.Angle;
            for (int n = 0; n < rows.Length; n++, s += every * Brine.Rail)
            {
                var heads = new List<Head>();
                for (int i = 0; i < 4; i++)
                {
                    char w = rows[n][i];
                    if (w == '-') continue;
                    // o opens a second and a half before you are there; x is then just shut, and has a second and a half to go.
                    heads.Add(new Head { At = turn + i * Half * 2f, Off = w == 'o' ? 1.5f : 1.5f + Period * 0.5f });
                }
                c.Rows.Add(new Row { S = s, N = n, Leg = n + 1, Own = heads });
                turn += 0.28f * (n % 2 == 0 ? 1f : -1f);
            }
            return c;
        }

        /// <summary>How open it stands, so many seconds before it is level with you.</summary>
        static float Openness(Head h, float t)
        {
            if (h.Broken) return 1f;
            float c = Mathf.Repeat(h.Off - t, Period);      // since it last began to open
            return Tunnel.EaseInOut(c < Period * 0.5f ? c / Stiff : 1f - (c - Period * 0.5f) / Stiff);
        }

        protected override void Build(Row r)
        {
            foreach (Head h in (List<Head>)r.Own)
            {
                int seed = r.N * 7 + Mathf.RoundToInt(Tunnel.Wrap(h.At) * 5f);
                float H(int i) => Forms.Hash(seed, i);
                Transform t = h.T = Smith.Node(r.T, "Head", new Vector3(0f, 0f, 1.4f * (H(1) - 0.5f)));
                t.localRotation = Forge.Turn(h.At * Mathf.Rad2Deg);
                Color hue = Hues[(int)(H(2) * 3.99f)];
                Material flesh = Skins.Of(Surface.Hide, hue * 0.95f, 3.4f, 0.1f), dark = Skins.Of(Surface.Rock, Color.Lerp(hue, new Color(0.16f, 0.2f, 0.22f), 0.6f), 5f, 0.05f);
                // x runs out from the middle. The stalk stands on the canyon wall; the palm is a ridge that all the arms grow from.
                var stalk = new Sculpt();
                for (int i = 0; i < 5; i++) { float a = (i / 4f - 0.5f) * 1.5f; stalk.Lump(Brine.At(a, Root + 1.5f + 0.6f * H(i + 3)), new Vector3(2f, 2.3f, 2.2f), Quaternion.Euler(40f * H(i), 30f * i, 0f), 0.16f, 8, 6); }
                stalk.Tube(new[] { new Vector3(Root + 1f, 0f, 0f), new Vector3(Root + 6f, 1f * (H(8) - 0.5f), 1.5f), new Vector3(Root + 15f, 5f * (H(9) - 0.5f), 4f) }, new[] { 3.4f, 2.4f, 4.6f }, 9);
                for (int i = 0; i < 4; i++) stalk.Lump(new Vector3(Root + 4f + 3f * i, 2.6f * (H(i + 12) - 0.5f), 1f + i), Vector3.one * (1.6f + H(i + 16)), Quaternion.identity, 0.19f, 7, 5);
                Forms.Put(t, "Stalk", stalk, dark);
                Sculpt eyes = new Sculpt();
                for (int i = 0; i < 9; i++) { float a = (i / 8f - 0.5f) * 1.45f; eyes.Lump(Brine.At(a, Root - 0.35f + 0.5f * H(i + 20), -1.5f - 0.5f * H(i + 30)), Vector3.one * 0.24f, Quaternion.identity, 0f, 6, 4); }
                h.Eyes = Forms.Put(t, "Polyps", eyes, glad).GetComponent<MeshRenderer>();
                for (int i = 0; i < Arms; i++)
                {
                    float a = ((i + 0.5f) / Arms - 0.5f) * 2f * (Half - 0.02f), len = Root - Inner - 0.5f * H(i + 40) - (i == 2 ? 0f : 0.35f);
                    Transform joint = h.Arm[i] = Smith.Node(t, "Joint", Brine.At(a, Root, 0.5f * (i % 2 == 0 ? 1f : -1f)));
                    joint.localRotation = Forge.Turn(a * Mathf.Rad2Deg);
                    Sculpt arm = new Sculpt(), tips = new Sculpt();
                    // Built reaching in, down -x: thick as a mast where the ring runs, knuckled, forked at the end.
                    arm.Tube(new[] { new Vector3(0.6f, 0f, 0f), new Vector3(-len * 0.3f, 0.25f * (H(i + 50) - 0.5f), -0.25f), new Vector3(-len * 0.62f, 0f, -0.1f), new Vector3(-len * 0.86f, 0.15f, 0.3f), new Vector3(-len, 0f, 0.6f) }, new[] { 1.75f, 1.5f, 1.28f, 0.85f, 0.4f }, 8);
                    for (int k = 0; k < 6; k++)
                    {
                        float x = -len * (0.14f + 0.13f * k), q = k * 2.4f + i, w = Mathf.Lerp(1.45f, 0.8f, k / 5f);
                        Vector3 out1 = new Vector3(0f, Mathf.Cos(q), Mathf.Sin(q) - 0.25f).normalized;
                        arm.Tube(new[] { new Vector3(x, 0f, 0f) + out1 * w * 0.6f, new Vector3(x - 0.35f, 0f, 0f) + out1 * (w + 0.3f), new Vector3(x - 0.7f, 0f, 0f) + out1 * (w + 0.75f) }, new[] { 0.5f, 0.4f, 0.2f }, 5);
                        tips.Lump(new Vector3(x - 0.74f, 0f, 0f) + out1 * (w + 0.8f), Vector3.one * 0.17f, Quaternion.identity, 0f, 5, 4);
                    }
                    Forms.Put(joint, "Arm", arm, flesh);
                    Forms.Put(joint, "Tips", tips, Look.Lit(new Color(0.9f, 0.72f, 0.5f), 0.35f));
                }
            }
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            foreach (Head h in (List<Head>)r.Own)
            {
                float was = h.Open;
                h.Open = Openness(h, t);
                h.Flinch = Mathf.MoveTowards(h.Flinch, 0f, dt * 5f);
                if (h.Broken) continue;
                for (int i = 0; i < Arms; i++)
                {
                    // It folds back up the lane and out of the way, the outer arms spreading as they go; shut, it breathes.
                    float a = i - (Arms - 1) * 0.5f, o = h.Open, wave = 2.5f * Mathf.Sin(Clock * 2f + i + r.N) + 3f * h.Flinch * Mathf.Sin(Clock * 50f + i);
                    h.Arm[i].localRotation = Forge.Turn(((i + 0.5f) / Arms - 0.5f) * 2f * (Half - 0.02f) * Mathf.Rad2Deg + a * 6f * o) * Quaternion.Euler(0f, 118f * o + wave, 0f);
                }
                bool closing = Openness(h, t - 0.3f) < 0.8f;
                if (h.Lit == closing) { h.Lit = !closing; h.Eyes.sharedMaterial = closing ? angry : glad; }
                if (z < 70f && z > 0f && (was < 0.5f) != (h.Open < 0.5f)) AudioHub.I.Play(Sfx.Hit, 0.3f, h.Open < 0.5f ? 0.45f : 0.7f);
            }
            float by = Mathf.Max(0f, -z - 2f);
            r.T.localScale = new Vector3(1f + 0.12f * by, 1f + 0.12f * by, 1f);
        }

        static bool In(Head h, float a, float w) => Mathf.Abs(Tunnel.Delta(h.At, a)) < Half + w;

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            float d = p.magnitude;
            if (d < Inner - hull) return false;
            float a = Mathf.Atan2(p.y, p.x), t = (r.S - Flown) / Mathf.Max(1f, Brine.Rail) - later;
            foreach (Head h in (List<Head>)r.Own) if (!h.Broken && In(h, a, hull / Mathf.Max(1f, d) * 0.7f) && Openness(h, t) < 0.6f) return true;
            return false;
        }

        protected override float Lane(Row r, float t, float from)
        {
            float best = float.NaN, d = 99f;
            bool here = false;
            foreach (Head h in (List<Head>)r.Own)
            {
                bool clear = h.Broken || Openness(h, 0f) > 0.7f;
                float off = Mathf.Abs(Tunnel.Delta(h.At, from));
                here |= off < Half;
                if (clear && off < d) { d = off; best = Tunnel.Wrap(h.At); }
            }
            return here ? best : float.NaN;
        }

        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game)
        {
            float d = p.magnitude, a = Mathf.Atan2(p.y, p.x);
            if (d < Inner) return false;
            foreach (Head h in (List<Head>)r.Own)
            {
                if (h.Broken || h.Open > 0.5f || !In(h, a, 0f)) continue;
                h.Flinch = 1f;
                h.Hp -= damage;
                if (h.Hp > 0) return true;
                h.Broken = true;
                h.Eyes.gameObject.SetActive(false);
                foreach (Transform arm in h.Arm) { Breakup.I.Wreck(arm, arm.position, new Vector3(0f, 0f, -6f), 1.5f, 1.5f, 0f, 8, 0f); arm.gameObject.SetActive(false); }
                Effects.I.Sparkle(at, new Color(1f, 0.75f, 0.45f), 14, 1.6f);
                Effects.I.Debris(at, Hues[r.N % 4] * 1.6f, 10, 1.5f);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 0.8f);
                Juice.I.Shake(0.25f);
                game.AddScore(250, at);
                return true;
            }
            return false;
        }

        protected override void Free(GameObject row) { Brine.Release(row); Destroy(row); }
        void OnDestroy() => Brine.Release(gameObject);
    }

    /// <summary>
    /// The stage's set piece: the reef spawns. The lamps of the canyon go down, and from every head of coral at once the spawn
    /// lifts off and fills the way: hundreds of living sparks, beating together, that shy from the ship and close again behind it.
    /// </summary>
    public sealed class Spawning : StageScene
    {
        const float Lasts = 14f;
        Specks gold, rose;
        readonly MeshRenderer[] bloom = new MeshRenderer[6];
        readonly List<Vector3> ship = new List<Vector3>();
        float note;
        int tone;

        public static void Create(Game g)
        {
            var s = Begin<Spawning>(g, "Spawning");
            s.gold = new Specks(s.transform, 520, new[] { new Color(1f, 0.72f, 0.28f), new Color(1f, 0.5f, 0.3f) }, 2.4f, 17f, 0.13f, 0.42f, 1.15f);
            s.rose = new Specks(s.transform, 380, new[] { new Color(1f, 0.36f, 0.55f), new Color(0.45f, 0.95f, 0.9f) }, 3f, 21f, 0.1f, 0.34f, 1.1f);
            for (int i = 0; i < s.bloom.Length; i++) s.bloom[i] = MeshKit.Child(s.transform, "Cloud Of Spawn", Look.HaloCard, Look.Halo(Color.white, 1f), Vector3.zero, Vector3.zero, 1f).GetComponent<MeshRenderer>();
            Haze.Over(g, new Color(0.05f, 0.15f, 0.2f), 30f, 170f, 0f);
            Haze.Shift(new Color(0.045f, 0.1f, 0.17f), 14f, 120f, 0.8f, Lasts - 2f, 0.8f);
            AudioHub.I.Play(Sfx.PowerUp, 0.4f, 0.5f);
            s.Step(0f);
        }

        protected override void Step(float dt)
        {
            float show = Tunnel.EaseInOut(Age / 2.6f) * Tunnel.EaseInOut((Lasts + 1.5f - Age) / 3f);
            ship.Clear();
            if (G.Player.Alive) { ship.Add(G.Player.Position); ship.Add(G.Player.Position * 0.8f + Vector3.forward * 7f); }
            gold.Tick(dt, Rail * 0.62f, Age, show, ship);
            rose.Tick(dt, Rail * 0.5f, Age + 1.7f, show, ship);
            for (int i = 0; i < bloom.Length; i++)
            {
                float z = 30f + Mathf.Repeat(i * 17f - Age * Rail * 0.5f, 90f), a = i * 2.4f, k = show * 0.12f * Mathf.Clamp01((z - 30f) / 20f) * Mathf.Clamp01((120f - z) / 25f);
                bloom[i].transform.localPosition = Bend(z) + Brine.At(a, 13f, z);
                bloom[i].transform.localScale = Vector3.one * (26f + 6f * Mathf.Sin(Age + i));
                Look.Fade(bloom[i], (i % 2 == 0 ? new Color(1f, 0.55f, 0.25f) : new Color(1f, 0.3f, 0.5f)) * k, Color.black, 0.999f);
            }
            note -= dt;
            if (note <= 0f && Age < Lasts) { note = 0.85f; AudioHub.I.Play(Sfx.Ping, 0.22f, new[] { 0.5f, 0.75f, 0.67f, 1f, 0.89f }[tone++ % 5]); }
            if (Age > Lasts + 2f) Destroy(gameObject);
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }

    // ================================================================ 24

    /// <summary>
    /// A well a mile deep, hung with giant kelp, and you climb it: the stalks run up it beside you, turning slowly round the way,
    /// their blades streaming, with the rock behind them and the last of the daylight a green disc at the top.
    /// </summary>
    public sealed class KelpShaft : StageScene
    {
        const int Count = 8, Stalks = 20;
        const float Long = 25f, Back = -40f, Turn = 0.011f;     // radians of turn to a metre
        readonly Transform[] parts = new Transform[Count];
        readonly Transform[] rays = new Transform[9];
        Transform light, heart;
        static KelpShaft live;
        float flown, dim, wantDim;

        public static void Create(Game g) { live = Begin<KelpShaft>(g, "Kelp Shaft"); live.Raise(); }
        /// <summary>0 as it always is; 1 with something between you and the light.</summary>
        public static void Shade(float k) { KelpStretches.Dim = k; if (live != null) live.wantDim = k; }

        void Raise()
        {
            Material rock = Skins.Of(Surface.Rock, new Color(0.1f, 0.17f, 0.13f), 11f), stem = Skins.Of(Surface.Hide, new Color(0.23f, 0.25f, 0.1f), 3f, 0.08f), leaf = Skins.Of(Surface.Hide, new Color(0.17f, 0.36f, 0.14f), 1.1f, 0.12f), young = Skins.Of(Surface.Hide, new Color(0.38f, 0.5f, 0.16f), 3.4f, 0.14f);
            var made = new Mesh[2][];
            for (int k = 0; k < 2; k++) made[k] = Section(k);
            for (int i = 0; i < Count; i++)
            {
                parts[i] = Smith.Node(transform, "Section");
                Mesh[] m = made[i % 2];
                MeshKit.Child(parts[i], "Rock", m[0], rock, Vector3.zero, Vector3.zero);
                MeshKit.Child(parts[i], "Stems", m[1], stem, Vector3.zero, Vector3.zero);
                MeshKit.Child(parts[i], "Leaves", m[2], leaf, Vector3.zero, Vector3.zero);
                MeshKit.Child(parts[i], "Young Leaves", m[3], young, Vector3.zero, Vector3.zero);
            }
            light = MeshKit.Child(transform, "Daylight", Look.HaloCard, Look.Halo(new Color(0.5f, 0.95f, 0.55f), 1f), Vector3.zero, Vector3.zero, 1f).transform;
            heart = MeshKit.Child(transform, "Surface", Look.HaloCard, Look.Halo(new Color(0.8f, 1f, 0.75f), 1f), Vector3.zero, Vector3.zero, 1f).transform;
            for (int i = 0; i < rays.Length; i++) rays[i] = MeshKit.Child(transform, "Ray", Look.HaloCard, Look.Halo(new Color(0.55f, 1f, 0.6f), 1f), Vector3.zero, Vector3.zero, 1f).transform;
            Step(0f);
        }

        static float StalkAt(int i) => (i + 0.35f * (Forms.Hash(i, 5) - 0.5f)) * Tunnel.TwoPi / Stalks;
        static float StalkOut(int i) => 14.6f + (i % 3) * 3.4f + 1.4f * Forms.Hash(i, 6);

        static Mesh[] Section(int kind)
        {
            Sculpt rock = new Sculpt(), stem = new Sculpt(), leaf = new Sculpt(), young = new Sculpt();
            // The wall: the same ring at both ends of every section, broken differently between.
            const int round = 18;
            Vector3 Wall(int row, int i) { i %= round; int k = row % 4 == 0 ? 9 : row + kind * 7; float a = i * Tunnel.TwoPi / round, r = 30f + 7f * Forms.Hash(i, k); return Brine.At(a + Turn * Long * row / 4f, r, Long * row / 4f + (row % 4 == 0 ? 0f : 3f * (Forms.Hash(i + 40, k) - 0.5f))); }
            for (int row = 0; row < 4; row++) for (int i = 0; i < round; i++) { Vector3 a = Wall(row, i), b = Wall(row, i + 1), c = Wall(row + 1, i + 1), d = Wall(row + 1, i), o = -(a + c); o.z = 0f; rock.Face(a, b, c, d, o); }
            for (int i = 0; i < Stalks; i++)
            {
                float H(int k) => Forms.Hash(i * 3 + kind * 71, k);
                float a = StalkAt(i), r = StalkOut(i);
                Vector3 On(float t) { float b = Mathf.Sin(t * Mathf.PI); return Brine.At(a + Turn * Long * t + 0.1f * b * (H(1) - 0.5f), r + 1.6f * b * (H(2) - 0.5f), Long * t); }
                stem.Tube(new[] { On(0f), On(0.25f), On(0.5f), On(0.75f), On(1f) }, new[] { 0.36f, 0.36f, 0.36f, 0.36f, 0.36f }, 6);
                for (int n = 0; n < 9; n++)
                {
                    float t = (n + 0.5f * H(n + 10)) / 9f, side = n % 2 == 0 ? 1f : -1f, len = 4.6f + 2.6f * H(n + 20);
                    Vector3 p = On(t), across = Brine.At(a + 1.57f, 1f);
                    Vector3 dir = (across * (side * (0.4f + 0.35f * H(n + 30))) + Vector3.forward * 0.85f + Brine.At(a, 0.3f * (H(n + 50) - 0.3f))).normalized;
                    Blade(i % 3 == 0 && n % 3 != 0 ? young : leaf, p, dir, Brine.At(a, 1f), len, 0.75f + 0.35f * H(n + 40));
                    if (n % 2 == 0) stem.Lump(p + dir * 0.7f, new Vector3(0.3f, 0.3f, 0.55f), Quaternion.LookRotation(dir), 0f, 6, 4);     // the float at its root
                }
            }
            return new[] { rock.Done("shaft rock"), stem.Done("shaft stems"), leaf.Done("shaft leaves"), young.Done("shaft young") };
        }

        /// <summary>One long ragged leaf, folded along its rib.</summary>
        static void Blade(Sculpt s, Vector3 root, Vector3 dir, Vector3 up, float len, float wide)
        {
            Vector3 side = Vector3.Cross(dir, up).normalized;
            Vector3 Rib(float t) => root + dir * (len * t) - up * (len * 0.16f * t * t);
            float[] w = { 0.15f, 0.8f, 1f, 0.72f, 0f };
            for (int i = 0; i < 4; i++)
                for (int e = -1; e <= 1; e += 2)
                {
                    float t = i / 4f, u = (i + 1) / 4f;
                    Vector3 Edge(float k, float q, int n) => Rib(k) + side * (e * wide * w[n] * q) + up * (0.28f * wide * w[n]);
                    s.Sheet(Rib(t), Rib(u), Edge(u, 1f, i + 1), Edge(t, 0.86f, i));
                }
        }

        protected override void Step(float dt)
        {
            flown += Rail * dt;
            dim = Mathf.MoveTowards(dim, wantDim, dt * 0.55f);
            for (int i = 0; i < Count; i++)
            {
                float z = Mathf.Repeat(i * Long - flown - Back, Count * Long) + Back, s = z + flown;
                Vector3 a = Bend(Mathf.Max(0f, z)), b = Bend(Mathf.Max(0f, z + Long));
                parts[i].localPosition = new Vector3(a.x, a.y, z);
                parts[i].localRotation = Quaternion.LookRotation(b - a + Vector3.forward * Long) * Forge.Turn(s * Turn * Mathf.Rad2Deg);
            }
            float lit = 1f - 0.93f * dim, breath = 0.92f + 0.08f * Mathf.Sin(Age * 0.8f);
            light.localPosition = heart.localPosition = Bend(118f) * 0.8f + new Vector3(0f, 0f, 118f);
            light.localScale = Vector3.one * 74f; heart.localScale = Vector3.one * (27f + 2f * Mathf.Sin(Age * 1.3f));
            Look.Fade(light.GetComponent<MeshRenderer>(), new Color(0.24f, 0.62f, 0.3f) * (0.6f * lit * breath), Color.black, 0.999f);
            Look.Fade(heart.GetComponent<MeshRenderer>(), new Color(0.55f, 0.95f, 0.55f) * (0.5f * lit * breath), Color.black, 0.999f);
            for (int i = 0; i < rays.Length; i++)
            {
                // Daylight down the well in long bars, each turning a little on its own.
                float a = i * 0.7f + 0.12f * Mathf.Sin(Age * 0.3f + i * 1.9f), r = 10.5f + 2.5f * Forms.Hash(i, 3), k = 0.5f + 0.5f * Mathf.Sin(Age * 0.5f + i * 2.3f);
                rays[i].localPosition = Bend(66f) * 0.7f + Brine.At(a, r, 62f);
                rays[i].localRotation = Quaternion.LookRotation(Brine.At(a, 1f), Vector3.Cross(Brine.At(a, 1f), Vector3.forward));
                rays[i].localScale = new Vector3(88f, 3.4f, 1f);
                Look.Fade(rays[i].GetComponent<MeshRenderer>(), new Color(0.4f, 0.8f, 0.42f) * (0.26f * k * lit), Color.black, 0.999f);
            }
        }

        protected override void OnDestroy() { if (live == this) live = null; Brine.Release(gameObject); }
    }

    /// <summary>
    /// Curtains of kelp grown right across the well from stalks on its wall, one behind another. The swell leans them all the same
    /// way at once, so the opening they leave goes round and back, and every curtain further on is a little further round. A frond
    /// that takes a few shots parts at the root.
    /// </summary>
    public sealed class KelpCurtains : Stretch
    {
        const int Fronds = 16, Joints = 6;
        const float Half = 0.52f, Inner = 4.4f, Root = 17f, Falls = 4f;
        sealed class Sheet { public Weave Dark, Light, Edge; public readonly float[] At = new float[Fronds], Wide = new float[Fronds], Cut = new float[Fronds]; public readonly int[] Hp = new int[Fronds]; public bool Told; }
        float reach, beat;
        protected override float Early => 0.8f;
        protected override float Deep => 1.5f;

        public static KelpCurtains Create(Game g, float every, float reach, float beat, float[] at)
        {
            var c = Begin<KelpCurtains>(g, "Kelp Curtains");
            c.reach = reach; c.beat = beat;
            float you = g.Player.Angle;
            for (int i = 0; i < at.Length; i++) c.Rows.Add(new Row { S = First + i * every * Brine.Rail, N = i, Leg = i + 1, Gap = you + at[i], Own = new Sheet() });
            return c;
        }

        float Swell(float when) => reach * Mathf.Sin(when * Tunnel.TwoPi / beat);

        protected override void Build(Row r)
        {
            var s = (Sheet)r.Own;
            s.Dark = new Weave(r.T, "Fronds", Skins.Of(Surface.Hide, new Color(0.15f, 0.34f, 0.12f), 1.2f, 0.14f));
            s.Light = new Weave(r.T, "Young Fronds", Skins.Of(Surface.Hide, new Color(0.32f, 0.45f, 0.13f), 1.2f, 0.16f));
            s.Edge = new Weave(r.T, "Lit Edges", Look.Glow(new Color(0.62f, 1f, 0.3f), 1.25f));
            for (int i = 0; i < Fronds; i++) s.Hp[i] = 7;
        }

        /// <summary>Where a frond hangs at the ring and how much of it it fills: pushed off the opening to either side.</summary>
        static void Hang(int i, float off, out float at, out float wide)
        {
            // Half the fronds are rooted either side; each side is squeezed or stretched between the opening and the far wall.
            bool right = i < Fronds / 2;
            float k = ((right ? i : i - Fronds / 2) + 0.5f) / (Fronds / 2), room = Mathf.PI - Half - (right ? off : -off);
            at = right ? off + Half + k * room : off - Half - k * room;
            wide = room / (Fronds / 2);
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            var s = (Sheet)r.Own;
            float off = Swell(Clock), lead = Swell(Clock - 0.35f), by = Mathf.Max(0f, -z - 1.5f), open = 1f + 0.16f * by;
            s.Dark.Clear(); s.Light.Clear(); s.Edge.Clear();
            for (int i = 0; i < Fronds; i++)
            {
                Hang(i, off, out float at, out float wide);
                s.At[i] = at; s.Wide[i] = wide;
                bool right = i < Fronds / 2;
                float home = ((right ? i : i - Fronds / 2) + 0.75f) / (Fronds / 2) * Mathf.PI * (right ? 1f : -1f), h = Forms.Hash(i, r.N), gone = s.Hp[i] > 0 ? 0f : Mathf.Clamp01((Clock - s.Cut[i]) * Falls);
                if (gone >= 1f) continue;
                Hang(i, lead, out float late, out _);
                Weave w = (i + r.N) % 3 == 0 ? s.Light : s.Dark;
                Vector3 a0 = default, b0 = default, c0 = default;
                for (int j = 0; j <= Joints; j++)
                {
                    float k = j / (float)Joints, rad = Mathf.Lerp(Root, Inner + 0.7f * h, k) * open + 9f * gone * k, lean = Mathf.Lerp(home, Mathf.Lerp(at, late, Mathf.Clamp01((k - 0.75f) * 1.6f)), Tunnel.EaseOut(k * 1.5f));
                    float a = r.Gap + lean, full = j == Joints ? 0f : (j % 2 == 0 ? 0.9f : 1.12f) * Mathf.Min(1f, 0.32f + k * 1.5f), half = Mathf.Min(wide * 0.62f * rad, 2.3f) * full;
                    float deep = (i % 2 == 0 ? 0.5f : -0.5f) + 0.8f * Mathf.Sin(Clock * 1.7f + i * 0.8f + k * 3f) * k + 1.2f * k - 7f * gone * k;
                    Vector3 rib = Brine.At(a, rad, deep), side = Brine.At(a + Mathf.PI * 0.5f, half), up = new Vector3(0f, 0f, 0.35f * full);
                    // The two beside the opening stop where it begins: what looks open is open.
                    Vector3 trim = side * Mathf.Min(1f, wide * 0.46f * rad / Mathf.Max(0.01f, half));
                    Vector3 b = rib - (i == 0 ? trim : side) + up, c = rib + (i == Fronds / 2 ? trim : side) + up;
                    if (j > 0)
                    {
                        w.Both(a0, b0, b, rib); w.Both(a0, rib, c, c0);
                        // The two either side of the opening are lit along the edge that faces it.
                        if ((i == 0 || i == Fronds / 2) && k > 0.34f && j < Joints)
                        {
                            Vector3 p = i == 0 ? b0 : c0, q = i == 0 ? b : c, n = side.normalized * (i == 0 ? 0.16f : -0.16f), f = Vector3.back * 0.12f;
                            s.Edge.Both(p + f, q + f, q + n + f, p + n + f);
                        }
                    }
                    a0 = rib; b0 = b; c0 = c;
                }
            }
            s.Dark.Done(); s.Light.Done(); s.Edge.Done();
            if (s.Told || z > 26f) return;
            s.Told = true;
            AudioHub.I.Play(Sfx.WallPass, 0.35f, 0.5f);
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            float d = p.magnitude;
            if (d < Inner + 0.4f - hull) return false;
            var s = (Sheet)r.Own;
            float a = Tunnel.Delta(r.Gap, Mathf.Atan2(p.y, p.x)), off = Swell(Clock + later), w = hull / Mathf.Max(1f, d) * 0.75f;
            if (Mathf.Abs(Tunnel.Wrap(a - off)) < Half - w) return false;
            for (int i = 0; i < Fronds; i++)
            {
                if (r.Built && s.Hp[i] <= 0 && (Clock + later - s.Cut[i]) * Falls >= 1f) continue;   // still in the way while it falls
                Hang(i, off, out float at, out float wide);
                if (Mathf.Abs(Tunnel.Delta(at, a)) < wide * 0.68f + w) return true;    // as wide as it is drawn
            }
            return false;
        }

        protected override float Lane(Row r, float t, float from) => Tunnel.Wrap(r.Gap + Swell(Clock + t));

        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game)
        {
            if (p.magnitude < Inner + 0.4f) return false;
            var s = (Sheet)r.Own;
            float a = Tunnel.Delta(r.Gap, Mathf.Atan2(p.y, p.x));
            for (int i = 0; i < Fronds; i++)
            {
                if (s.Hp[i] <= 0 || Mathf.Abs(Tunnel.Delta(s.At[i], a)) > s.Wide[i] * 0.5f) continue;
                s.Hp[i] -= damage;
                if (s.Hp[i] > 0) return true;
                s.Cut[i] = Clock;
                Effects.I.Debris(at, new Color(0.3f, 0.6f, 0.2f), 7, 1.1f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.6f);
                game.AddScore(60, at);
                return true;
            }
            return false;
        }

        protected override void Free(GameObject row) { Brine.Release(row); Destroy(row); }
        void OnDestroy() => Brine.Release(gameObject);
    }

    /// <summary>
    /// The stage's set piece. The light at the top of the well goes, from one edge to the other, and something that has no end comes
    /// down the well over your head: belly, webbing, and arm after arm trailing behind it, points of blue running along its side.
    /// For about five seconds you are in its shadow. It takes no notice of you.
    /// </summary>
    public sealed class Passing : StageScene
    {
        const int Ribs = 15, Round = 12, Arms = 6;
        const float Body = 74f, Trail = 56f, Lasts = 14f;
        Weave skin, belly, web;
        readonly List<MeshRenderer> lights = new List<MeshRenderer>();
        float z = 158f, rumble;

        public static void Create(Game g)
        {
            var p = Begin<Passing>(g, "Passing");
            p.skin = new Weave(p.transform, "Back", Skins.Of(Surface.Hide, new Color(0.05f, 0.1f, 0.09f), 7f, 0.05f));
            p.belly = new Weave(p.transform, "Belly", Skins.Of(Surface.Hide, new Color(0.13f, 0.19f, 0.17f), 6f, 0.06f));
            p.web = new Weave(p.transform, "Arms", Skins.Of(Surface.Hide, new Color(0.08f, 0.14f, 0.13f), 4f, 0.05f));
            for (int i = 0; i < 26; i++) p.lights.Add(MeshKit.Child(p.transform, "Light", Look.HaloCard, Look.Halo(new Color(0.25f, 0.6f, 1f), 1f), Vector3.zero, Vector3.zero, 1.6f).GetComponent<MeshRenderer>());
            Haze.Over(g, new Color(0.03f, 0.1f, 0.075f), 20f, 150f, 0f);
            p.Step(0f);
        }

        // x across it, y down toward you, s from its brow back.
        Vector3 On(float s, float a)
        {
            float t = Mathf.Clamp01(s / Body), full = Mathf.Sqrt(Mathf.Sin(Mathf.PI * Mathf.Clamp01(0.03f + 0.94f * Mathf.Pow(t, 0.8f)))), swim = Mathf.Sin(Age * 1.1f - s * 0.05f);
            float w = 12.5f * full * (1f + 0.05f * swim), h = 5f * full, c = Mathf.Cos(a), e = Mathf.Sin(a), flap = Mathf.Pow(Mathf.Abs(c), 5f) * 4.5f * full;
            return Place(s) + new Vector3(c * w + Mathf.Sign(c) * flap, -e * h + flap * 0.5f * Mathf.Sin(Age * 1.8f - s * 0.13f), 0f);
        }
        Vector3 Place(float s) { float at = z + s; return Bend(Mathf.Max(0f, at)) + new Vector3(1.6f * Mathf.Sin(Age * 0.5f - s * 0.03f), 17.2f + 0.8f * Mathf.Sin(Age * 0.8f - s * 0.04f), at); }

        protected override void Step(float dt)
        {
            z -= Rail * 0.92f * dt;
            KelpShaft.Shade(z < 128f && z > -Body - 6f ? 1f : 0f);
            if (z < 120f && z > -Body) Haze.Shift(new Color(0.015f, 0.055f, 0.05f), 8f, 105f, 0.85f, 0.5f, 0.9f);
            skin.Clear(); belly.Clear(); web.Clear();
            for (int j = 0; j < Ribs; j++)
                for (int i = 0; i < Round; i++)
                {
                    float s = j * Body / Ribs, u = (j + 1) * Body / Ribs, a = i * Tunnel.TwoPi / Round, b = (i + 1) * Tunnel.TwoPi / Round;
                    (i < Round / 2 ? belly : skin).Both(On(s, a), On(u, a), On(u, b), On(s, b));
                }
            for (int k = 0; k < Arms; k++)
            {
                float x = (k - (Arms - 1) * 0.5f) * 2.5f;
                Vector3 last = default; float lastW = 0f;
                for (int j = 0; j <= 12; j++)
                {
                    float t = j / 12f, s = Body - 10f + t * Trail * (0.8f + 0.2f * Forms.Hash(k, 2));
                    Vector3 p = Place(s) + new Vector3(x * (1f + 0.5f * t) + 2.4f * t * Mathf.Sin(Age * 1.2f - s * 0.09f + k), -1.4f + 1.8f * t * Mathf.Sin(Age * 0.9f - s * 0.08f + k * 1.7f), 0f);
                    float w = 1.5f * Mathf.Pow(1f - t, 0.75f);
                    if (j > 0) for (int q = 0; q < 6; q++)
                    {
                        Vector3 u = Brine.At(q * Mathf.PI / 3f, 1f), v = Brine.At((q + 1) * Mathf.PI / 3f, 1f);
                        web.Both(last + u * lastW, p + u * w, p + v * w, last + v * lastW);
                    }
                    last = p; lastW = w;
                }
            }
            skin.Done(); belly.Done(); web.Done();
            for (int i = 0; i < lights.Count; i++)
            {
                float s = 3f + (i / 2) * 5.6f, side = i % 2 == 0 ? 0.22f : Mathf.PI - 0.22f;
                Vector3 p = On(Mathf.Min(s, Body - 3f), side) + Vector3.down * 0.4f;
                float near = Mathf.Clamp01((112f - p.z) / 35f) * Mathf.Clamp01((p.z + 12f) / 8f), wave = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Age * 3.2f + s * 0.16f), 3f);
                lights[i].enabled = near > 0f;
                lights[i].transform.localPosition = p;
                lights[i].transform.localScale = Vector3.one * (1.1f + 1.3f * wave);
                Look.Fade(lights[i], new Color(0.2f, 0.55f, 1f) * (near * (0.25f + 0.85f * wave)), Color.black, 0.999f);
            }
            rumble -= dt;
            if (rumble <= 0f && z < 110f && z > -Body - 20f) { rumble = 1.5f; AudioHub.I.Play(Sfx.BigBoom, 0.35f, 0.22f); Juice.I.Shake(0.09f); }
            if (Age > Lasts && z < -Body - Trail - 25f) Destroy(gameObject);
        }

        protected override void OnDestroy() { KelpShaft.Shade(0f); Brine.Release(gameObject); }
    }
}
