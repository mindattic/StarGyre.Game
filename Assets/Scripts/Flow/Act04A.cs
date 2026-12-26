using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 31 to 35, the first half of act 4, THE DREAMING (RSG-T120, RSG-T130, RSG-T169). Each is built round one
    /// obstacle of its own, below, and one scene nobody else has: a fleet at anchor in the dust, stones that turn to face you,
    /// a flake that draws your ship on the canopy, and spores that stream upward. Stage 33 is hand-made already, in Levels.
    /// </summary>
    public static class Act04A
    {
        const float Up = Mathf.PI * 0.5f, Down = -Mathf.PI * 0.5f;
        static readonly Color Ember = new Color(1f, 0.24f, 0.08f);

        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 31: return PaleShallows();
                case 32: return WatchingStones();
                // 33  DREAMING NEBULA, boss THE ENDLESS WORM (hand-made already, in Levels; a case here would replace it)
                case 34: return Swarm();
                case 35: return SporeDark();
                default: return null;
            }
        }

        static float Me(Game g) => g.Player.Alive ? g.Player.Angle : Down;

        /// <summary>Shapes in the fog, each rock or cloud, and nothing to tell them apart until the last moment. In the middle, a fleet at anchor.</summary>
        static LevelDef PaleShallows()
        {
            LevelDef l = StageKit.Open(31);
            l.Theme.Background = new Color(0.16f, 0.07f, 0.13f);
            l.Theme.Fog = Haze.Rose;
            l.Steps.Insert(0, new SceneStep(g => Haze.Over(g, Haze.Rose, 18f, 128f, Biomes.Owned(31) ? 0f : 0.8f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "5555555555", Streams = 2, SpinTurns = 1.3f, EnterTime = 3.5f, DiveEvery = 2.8f, FireEvery = 99f, TimeLimit = 19f }));
            l.Add(new BannerStep("", "Shapes in the dust - if the edges light, it is rock", 2.6f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Loom.Create(g, "C", Me(g), 28f))                       // a cloud, right on you
                .Add(2.0f, g => Loom.Create(g, "R", Me(g), 28f))                       // and this one isn't
                .Add(2.0f, g => Loom.Create(g, "C.R.", Me(g), 28f))
                .Add(2.2f, g => Loom.Create(g, "RC.RC.", Me(g), 28f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "9559559559", Also = "Swarm", Streams = 2, SpinTurns = -1.6f, EnterTime = 3.2f, DiveEvery = 2.3f, FireEvery = 2.7f, ShotSpeed = 14f, TimeLimit = 20f }));
            l.Add(new SceneStep(g => AnchoredFleet.Reveal(g), 1.6f));
            l.Add(new HazardStep()                                                         // their mooring cables, right across the lane
                .Add(0.4f, g => MooringCable(g, 0.12f, -0.5f)).Add(1.9f, g => MooringCable(g, -0.16f, 0.42f)));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.6f, g => Loom.Create(g, "CRC.C.", Me(g), 29f)).Add(2.4f, g => Loom.Create(g, "RCCRC.", Me(g), 29f)).Add(2.4f, g => Loom.Create(g, "CCRCRC", Me(g) + 0.5f, 29f, 0.3f)),
                new WaveStep(new WaveSpec { Pattern = "99559955", Also = "Sniper", Streams = 2, SpinTurns = 1.4f, HoldZ = 13f, EnterTime = 3.2f, DiveEvery = 3.2f, FireEvery = 99f, TimeLimit = 13f })));
            StageKit.Breather(l, "Dust thinning - free points", 1.3f);
            l.Add(new BannerStep("", "Closing in - find the one that is only cloud", 2f));
            l.Add(new HazardStep()                                                         // a wall of them, and one is only cloud
                .Add(0.2f, g => Loom.Create(g, "RRCRRC", Me(g), 30f))
                .Add(2.6f, g => Loom.Create(g, "RRRCRR", Me(g) + 0.5f, 30f))
                .Add(2.7f, g => Loom.Create(g, "CRCRCR", Me(g), 31f, 0.45f))
                .Add(2.7f, g => Loom.Create(g, "RRCRRR", Me(g), 31f, -0.4f)));
            StageKit.BossFight(l, 31, "Large contact - it is tracking engine heat");
            return l;
        }

        /// <summary>A mooring cable strung across the lane from hull to hull: wound strands, clamps, and a warning light at each.</summary>
        static Hazard MooringCable(Game g, float lean, float offset)
        {
            ObstacleLook line = ObstacleLook.Of(31).Lit(Ember);
            line.Body = new Color(0.3f, 0.28f, 0.34f);
            return Obstacles.Span(g.HazardRoot, line, 40f, lean, offset, 0.05f).Dress((t, i) =>
            {
                Sculpt strand = new Sculpt(), clamp = new Sculpt(), lamp = new Sculpt();
                for (int k = 0; k < 2; k++)
                {
                    var p = new Vector3[29]; var r = new float[29];
                    for (int j = 0; j < 29; j++) { float x = (j / 28f - 0.5f) * 2.5f, a = x * 11f + k * Mathf.PI; p[j] = new Vector3(x, Mathf.Cos(a) * 0.03f, -0.05f + Mathf.Sin(a) * 0.045f); r[j] = 0.026f; }
                    strand.Tube(p, r, 5);
                }
                for (int k = -2; k <= 2; k++)
                {
                    clamp.Box(new Vector3(k * 0.5f, 0f, -0.05f), new Vector3(0.09f, 0.14f, 0.2f)).Box(new Vector3(k * 0.5f, 0f, -0.14f), new Vector3(0.16f, 0.07f, 0.05f));
                    lamp.Box(new Vector3(k * 0.5f, 0f, -0.175f), new Vector3(0.045f, 0.045f, 0.03f));
                }
                Forms.Put(t, "Strands", strand, Look.Lit(new Color(0.5f, 0.47f, 0.54f), 0.05f));
                Forms.Put(t, "Clamps", clamp, Look.Lit(new Color(0.24f, 0.22f, 0.28f)));
                Forms.Put(t, "Lamps", lamp, Look.Glow(new Color(1f, 0.6f, 0.25f), 2.4f));
            });
        }

        /// <summary>Pairs of standing stones, each turning on its own axis. Halfway, every one of them stops dead and opens on you.</summary>
        static LevelDef WatchingStones()
        {
            LevelDef l = StageKit.Open(32);
            l.Theme.Background = new Color(0.075f, 0.045f, 0.12f);
            l.Theme.Fog = new Color(0.2f, 0.13f, 0.29f);
            l.Theme.Rock = new Color(0.52f, 0.45f, 0.58f);
            l.Steps.Insert(0, new SceneStep(g => { TurningStones.Reset(); StoneField.Raise(g); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "SSSSSSSSSSSS", Also = "Ambusher Ambusher", Streams = 3, SpinTurns = 1.5f, DiveEvery = 2.1f, FireEvery = 99f, TimeLimit = 19f }));
            l.Add(new BannerStep("", "Stones turning - pass where one is edge-on", 2.6f));
            l.Add(new HazardStep()
                .Add(0.2f, g => TurningStones.Create(g, Up, true, false, 30f))
                .Add(2.8f, g => TurningStones.Create(g, Up, false, true, 30f))
                .Add(2.7f, g => TurningStones.Create(g, 0f, true, false, 31f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "6SS6SS6SS6SS", Also = "Phalanx", Streams = 2, SpinTurns = -1.4f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.3f, ShotSpeed = 16f, TimeLimit = 22f }));
            l.Add(new SceneStep(g => TurningStones.Notice(g, 5.4f, 4.2f)));                   // the moment: they all stop
            l.Add(new HazardStep()
                .Add(0.1f, g => TurningStones.Create(g, Up, false, true, 32f))
                .Add(2.1f, g => TurningStones.Create(g, 0.4f, true, false, 32f))              // these two arrive while everything is still
                .Add(2.2f, g => TurningStones.Create(g, 2.2f, false, true, 32f))
                .Add(2.6f, g => TurningStones.Create(g, Up, true, false, 32f)));
            StageKit.Breather(l, "Stones at rest - free points", -1.8f);
            l.Add(new BannerStep("", "The stones are turning faster", 1.6f));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.4f, g => TurningStones.Create(g, Up, true, false, 34f))
                    .Add(2.4f, g => TurningStones.Create(g, 0.8f, false, true, 34f))
                    .Add(2.4f, g => TurningStones.Create(g, -0.6f, true, false, 35f))
                    .Add(2.4f, g => TurningStones.Create(g, 0f, false, true, 35f)),
                new WaveStep(new WaveSpec { Pattern = "SSSSSSSS", Streams = 2, SpinTurns = 1.6f, HoldZ = 13f, DiveEvery = 3.4f, FireEvery = 99f, TimeLimit = 15f })));
            StageKit.BossFight(l, 32, "Buried mass ahead - and it is moving");
            return l;
        }

        /// <summary>Flocks of machined flakes: armour where they bunch, nothing where they thin. One of them has a look at you.</summary>
        static LevelDef Swarm()
        {
            LevelDef l = StageKit.Open(34);
            l.Theme.Background = Haze.Ink;
            l.Theme.Fog = Haze.Ink;
            l.Steps.Insert(0, new SceneStep(g => { Haze.Over(g, Haze.Ink, 24f, 150f, Biomes.Owned(34) ? 0f : 0.85f); FlakeDrift.Loose(g); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJJJJJJJJJJJ", Also = "NetCaster", Streams = 3, SpinTurns = 1.9f, EnterTime = 2.3f, DiveEvery = 1.8f, FireEvery = 99f, TimeLimit = 18f }));
            l.Add(new BannerStep("", "Metal flakes - solid where they bunch", 2.4f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Flock(g, 36f, 2.6f).Bunch(Me(g), 0.5f, 0f, 0f, 2.2f))
                .Add(3.6f, g => Flock(g, 36f, 4.2f).Bunch(Me(g) + 2f, 0.55f, 1.1f, 0f, 3.9f)));     // it wheels
            l.Add(new WaveStep(new WaveSpec { Pattern = "8JJ8JJ8JJ8JJ", Also = "PackLeader", Streams = 4, SpinTurns = -1.7f, TwoRings = true, EnterTime = 2.4f, DiveEvery = 1.7f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 21f }));
            l.Add(new SceneStep(g => CanopyFlake.Settle(g), 3.6f));                          // the moment
            l.Add(new HazardStep()                                                         // and all the rest come after it
                .Add(0f, g => Flock(g, 38f, 6.4f)
                    .Bunch(Me(g) + 0.9f, 0.42f, 1.15f, 0f, 2.6f).Bunch(Me(g) + 0.9f + Mathf.PI, 0.42f, 1.15f, 0f, 2.6f)
                    .Bunch(Me(g), 0.5f, -1.2f, 3.8f, 6.1f).Bunch(Me(g) + Mathf.PI, 0.5f, -1.2f, 3.8f, 6.1f)));
            StageKit.Breather(l, "Swarm thinning - free points", 2.1f, 14);
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.3f, g => Flock(g, 38f, 5.4f).Bunch(Me(g), 0.62f, 1.3f, 0f, 2.3f).Bunch(Me(g) + 2.6f, 0.62f, -1.3f, 3.2f, 5.2f))
                    .Add(6.4f, g => Flock(g, 40f, 3.4f).Bunch(Me(g), 0.4f, 0.9f, 0f, 3.2f).Bunch(Me(g) + 2.09f, 0.4f, 0.9f, 0f, 3.2f).Bunch(Me(g) + 4.19f, 0.4f, 0.9f, 0f, 3.2f)),
                new WaveStep(new WaveSpec { Pattern = "JJJJJJJJ", Streams = 2, SpinTurns = 1.6f, HoldZ = 13f, DiveEvery = 3.6f, FireEvery = 99f, TimeLimit = 16f })));
            StageKit.BossFight(l, 34, "The swarm is taking a shape");
            return l;
        }

        static FlakeFlock Flock(Game g, float speed, float stay) => FlakeFlock.Create(g.HazardRoot, speed, stay);

        /// <summary>Fungal hoods that swell shut across the way and sag open, out of step - until, once, they all burst together.</summary>
        static LevelDef SporeDark()
        {
            LevelDef l = StageKit.Open(35);
            l.Theme.Background = new Color(0.03f, 0.045f, 0.06f);
            l.Theme.Fog = new Color(0.08f, 0.15f, 0.14f);
            l.Theme.Rock = new Color(0.24f, 0.24f, 0.29f);
            l.Steps.Insert(0, new SceneStep(g => { FungalHoods.Reset(); FungalTowers.Grow(g); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "EEEEEEEEEEEEEE", Also = "Splitter", Streams = 2, SpinTurns = 1.2f, FormationSpin = 0.4f, DiveEvery = 1.9f, FireEvery = 99f, TimeLimit = 19f }));
            l.Add(new BannerStep("", "Fungal hoods - pass where one sags open", 2.6f));
            l.Add(new HazardStep()
                .Add(0.2f, g => FungalHoods.Create(g, Me(g), 30f, "oOoOO"))
                .Add(2.5f, g => FungalHoods.Create(g, Me(g), 30f, "OoOOo"))
                .Add(2.5f, g => FungalHoods.Create(g, Me(g) + 0.6f, 30f, "OOoOO")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "OEEEOEEEOEEE", Also = "Spinner", Streams = 3, SpinTurns = -1.3f, TwoRings = true, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 15f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "The opening moves - stay with it", 1.8f));
            l.Add(new HazardStep().Add(0.1f, g => FungalHoods.Create(g, Me(g), 30f, "oOOOO").Stay(6.5f, 5.2f)));      // the breath goes round, and you with it
            l.Add(new SceneStep(g => FungalHoods.PuffAll(g, 3.4f)));                             // the moment
            l.Add(new HazardStep()
                .Add(0.1f, g => FungalHoods.Create(g, Me(g), 30f, "OoOoO")).Add(0.8f, g => FungalHoods.Create(g, Me(g) + 0.4f, 30f, "OOoOo")).Add(4.6f, g => null));
            StageKit.Breather(l, "Open chamber - free points", 1.5f);
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.4f, g => FungalHoods.Create(g, Me(g) + 0.4f, 32f, "OoOOO"))
                    .Add(2.4f, g => FallenTrunk(g, 0.5f, -0.35f))
                    .Add(2.2f, g => FungalHoods.Create(g, Me(g), 32f, "OOoOo"))
                    .Add(2.4f, g => FallenTrunk(g, -0.7f, 0.3f))
                    .Add(2.2f, g => FungalHoods.Create(g, Me(g) + 0.9f, 33f, "OOOoO")),
                new WaveStep(new WaveSpec { Pattern = "EEEEEEEE", Streams = 2, SpinTurns = 1.5f, HoldZ = 13f, DiveEvery = 3.4f, FireEvery = 99f, TimeLimit = 16f })));
            StageKit.BossFight(l, 35, "Hive ahead - stay inside the gap");
            return l;
        }

        /// <summary>A dead fungal trunk, fallen right across the way, with shelves of new growth on it.</summary>
        static Hazard FallenTrunk(Game g, float angle, float offset)
        {
            ObstacleLook pale = ObstacleLook.Of(35, Skin.Stone).Lit(Ember);
            pale.Body = new Color(0.25f, 0.23f, 0.22f);
            return Obstacles.Span(g.HazardRoot, pale, 32f, angle, offset, 0.13f, 0.25f).Dress((t, i) =>
            {
                var root = new Sculpt();
                for (int k = 0; k < 5; k++)          // roots wound along it
                {
                    var p = new Vector3[15]; var r = new float[15];
                    for (int j = 0; j < 15; j++) { float u = j / 14f, x = (u - 0.5f) * 2.5f, a = 2f + k * 0.55f + 0.5f * Mathf.Sin(x * 3f + k); p[j] = new Vector3(x, Mathf.Cos(a) * 0.1f, -0.09f - 0.07f * Mathf.Sin(a)); r[j] = 0.032f * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI))); }
                    root.Tube(p, r, 5);
                }
                Forms.Put(t, "Roots", root, Look.Lit(new Color(0.46f, 0.4f, 0.42f), 0.04f));
                for (int k = 0; k < 5; k++)
                {
                    float size = 0.1f + 0.03f * (k * 2 % 3);
                    var at = new Vector3((k - 2) * 0.47f, 0.05f * (k % 2 * 2 - 1), -0.17f);
                    MeshKit.Child(t, "Shelf", Forms.Hood(k, 6), Look.Lit(new Color(0.62f, 0.5f, 0.52f), 0.08f), at, new Vector3(18f, 0f, k * 40f), size);
                    MeshKit.Child(t, "Shelf Veins", Forms.Veins(k, 6), Look.Glow(new Color(0.49f, 1f, 0.6f), 0.9f), at, new Vector3(18f, 0f, k * 40f), size);
                }
            });
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Emberwing>(31, "sheds dust along the path you fly, and the path burns after you");
            BossCatalog.Add<Sleeper>(32, "turns over and rolls the whole tunnel, and its boulders, to a new down");
            BossCatalog.Add<Shoal>(34, "reforms from raptor to dart to blade, each with its own attack");
            BossCatalog.Add<SporeHive>(35, "a curtain of spore pods all round the ring with one bare patch walking through it");
        }
    }

    // ==================================================================== steps and scenes

    /// <summary>Starts something that runs beside the stage, and waits a moment if asked.</summary>
    sealed class SceneStep : Step
    {
        readonly Action<Game> begin; readonly float wait;
        public SceneStep(Action<Game> begin, float wait = 0f) { this.begin = begin; this.wait = wait; }
        public override IEnumerator Run(Game g)
        {
            begin(g);
            for (float t = 0f; t < wait && !g.ConsumeSkip(); t += Time.deltaTime) yield return null;
        }
    }

    /// <summary>Scenery that belongs to one act 4 stage (RSG-T130): it lives beside the hazards, touches nothing, and goes when the stage does.</summary>
    public abstract class StageScene : MonoBehaviour
    {
        protected Game G;
        protected float Age;
        int level;

        protected static T Begin<T>(Game g, string name) where T : StageScene
        {
            var go = new GameObject(name);
            go.transform.SetParent(g.HazardRoot, false);
            T s = go.AddComponent<T>();
            s.G = g; s.level = g.LevelIndex;
            return s;
        }

        /// <summary>Its boss is up: stop sending more, and let what is here fly by.</summary>
        protected bool Ending => G.Boss != null;
        protected static float Rail => Railscape.I != null ? Railscape.I.CurrentTheme.RailSpeed * Railscape.I.SpeedScale : 30f;
        protected static Vector3 Bend(float z) => Railscape.I != null ? Railscape.I.Bend(Mathf.Min(z, 200f)) : Vector3.zero;
        protected abstract void Step(float dt);

        void Update()
        {
            if (G == null || G.State != Game.Mode.Playing || G.LevelIndex != level) { Destroy(gameObject); return; }
            Age += Time.deltaTime;
            Step(Time.deltaTime);
        }

        protected virtual void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>A stage's own fog, laid over the nebula's changing colours for as long as the stage and its boss last.</summary>
    public sealed class Haze : StageScene
    {
        public static readonly Color Rose = new Color(0.4f, 0.22f, 0.31f), Ink = new Color(0.045f, 0.075f, 0.2f);
        static Haze live;
        public static bool On => live != null;
        Color own, now, want;
        Vector3 look, ownLook, wantLook;       // start, end, weight
        float until, ease = 1f;

        public static void Over(Game g, Color color, float start, float end, float weight)
        {
            if (live != null) Destroy(live.gameObject);
            live = Begin<Haze>(g, "Haze");
            live.own = live.now = live.want = color;
            live.ownLook = live.look = live.wantLook = new Vector3(start, end, weight);
        }

        /// <summary>For a while the fog is something else.</summary>
        public static void Shift(Color color, float start, float end, float weight, float seconds, float ease = 2f)
        {
            if (live == null) return;
            live.want = color; live.wantLook = new Vector3(start, end, weight); live.until = live.Age + seconds; live.ease = ease;
        }

        protected override void Step(float dt)
        {
            if (Age > until) { want = own; wantLook = ownLook; }
            float k = 1f - Mathf.Exp(-dt * ease);
            now = Color.Lerp(now, want, k);
            look = Vector3.Lerp(look, wantLook, k);
            Railscape rail = Railscape.I;
            if (rail == null) return;
            rail.OverrideColor = now; rail.OverrideStart = look.x; rail.OverrideEnd = look.y; rail.OverrideWeight = look.z;
        }

        protected override void OnDestroy() { if (live == this) { live = null; if (Railscape.I != null) Railscape.I.OverrideWeight = 0f; } base.OnDestroy(); }
    }

    /// <summary>Shapes act 4 needs that <see cref="Sculpt"/> hasn't: lofted hulls, and fungus.</summary>
    static class Forms
    {
        /// <summary>A repeatable number from 0 to 1.</summary>
        public static float Hash(int a, int b = 0) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f + 1.7f) * 43758.545f, 1f);

        /// <summary>A skin over rings of the same number of points, closed at both ends.</summary>
        public static Sculpt Loft(Sculpt s, IList<Vector3[]> rings)
        {
            Vector3 Mid(Vector3[] r) { Vector3 c = Vector3.zero; foreach (Vector3 p in r) c += p; return c / r.Length; }
            for (int i = 0; i + 1 < rings.Count; i++)
            {
                Vector3[] a = rings[i], b = rings[i + 1];
                Vector3 inside = (Mid(a) + Mid(b)) * 0.5f;
                for (int k = 0; k < a.Length; k++)
                {
                    int m = (k + 1) % a.Length;
                    s.Face(a[k], a[m], b[m], b[k], (a[k] + a[m] + b[m] + b[k]) * 0.25f - inside);
                }
            }
            for (int e = 0; e < 2; e++)
            {
                Vector3[] r = rings[e == 0 ? 0 : rings.Count - 1];
                Vector3 c = Mid(r), n = c - Mid(rings[e == 0 ? 1 : rings.Count - 2]);
                for (int k = 0; k + 1 < r.Length; k += 2) s.Face(c, r[k], r[k + 1], r[(k + 2) % r.Length], n);
            }
            return s;
        }

        public static Transform Put(Transform on, string name, Sculpt s, Material m) => MeshKit.Child(on, name, s.Done(name), m, Vector3.zero, Vector3.zero).transform;

        // ---- fungus: a hood lies in XY with its crown toward the camera and is one unit across its half.

        /// <summary>How far the hood's ragged edge stands out this way: never past 1.</summary>
        public static float Edge(float a, int seed, int lobes) => 0.91f + 0.055f * Mathf.Sin(lobes * a + seed) + 0.035f * Mathf.Sin((lobes * 2 + 1) * a + seed * 2.3f);

        static Vector3 OnHood(float a, float rho, int seed, int lobes, float high)
        {
            float r = rho * Mathf.Lerp(1f, Edge(a, seed, lobes), rho), dip = rho < 0.3f ? 0.34f * (1f - rho / 0.3f) : 0f;
            float z = high * (Mathf.Sqrt(Mathf.Max(0f, 1f - rho * rho)) * (1f - dip) + 0.2f * rho * Mathf.Cos(lobes * a + seed) + 0.05f * (Hash(seed * 31 + Mathf.RoundToInt(a * 9f), Mathf.RoundToInt(rho * 20f)) - 0.5f));
            return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -z);
        }

        /// <summary>A lobed, creased hood, sunk in the middle, its lip hanging down behind.</summary>
        public static Mesh Hood(int seed, int lobes, float high = 0.7f, float lip = 0.16f)
        {
            var s = new Sculpt();
            float[] rho = { 0.09f, 0.3f, 0.52f, 0.72f, 0.88f, 1f };
            int n = lobes * 4;
            for (int k = 0; k < n; k++)
            {
                float a = k * Tunnel.TwoPi / n, b = (k + 1) % n * Tunnel.TwoPi / n;
                for (int i = 0; i + 1 < rho.Length; i++)
                    s.Face(OnHood(a, rho[i], seed, lobes, high), OnHood(b, rho[i], seed, lobes, high), OnHood(b, rho[i + 1], seed, lobes, high), OnHood(a, rho[i + 1], seed, lobes, high), new Vector3(Mathf.Cos(a) * rho[i], Mathf.Sin(a) * rho[i], -0.6f));
                Vector3 p = OnHood(a, 1f, seed, lobes, high), q = OnHood(b, 1f, seed, lobes, high);
                s.Sheet(p, q, q * 0.93f + Vector3.forward * lip * (1f + 0.7f * Hash(seed, (k + 1) % n)), p * 0.93f + Vector3.forward * lip * (1f + 0.7f * Hash(seed, k)));
            }
            return s.Done("hood");
        }

        /// <summary>The light under its skin: a thin seam down each crease, dying out toward the lip, and the throat it breathes by.</summary>
        public static Mesh Veins(int seed, int lobes, float high = 0.7f)
        {
            var s = new Sculpt();
            void Run(float a, float to, float from, float end, float wide)
            {
                const int n = 5;
                for (int i = 0; i < n; i++)
                {
                    float u = i / (float)n, v = (i + 1f) / n, p = Mathf.Lerp(from, end, u), q = Mathf.Lerp(from, end, v), w = wide * (1f - u) / p, x = wide * (1f - v) / q;
                    float at = Mathf.Lerp(a, to, u) + 0.05f * Mathf.Sin(u * 9f + a * 5f), next = Mathf.Lerp(a, to, v) + 0.05f * Mathf.Sin(v * 9f + a * 5f);
                    Vector3 up = Vector3.back * 0.04f;
                    s.Face(OnHood(at - w, p, seed, lobes, high) + up, OnHood(at + w, p, seed, lobes, high) + up, OnHood(next + x, q, seed, lobes, high) + up, OnHood(next - x, q, seed, lobes, high) + up, Vector3.back);
                }
            }
            for (int k = 0; k < lobes; k++)          // each crease forks, and forks again, unevenly
            {
                float a = (k * Tunnel.TwoPi + Mathf.PI - seed) / lobes, h = Hash(seed, k);
                Run(a, a, 0.12f, 0.7f + 0.25f * h, 0.018f);
                Run(a, a + 0.3f, 0.36f + 0.12f * h, 0.94f, 0.012f);
                Run(a, a - 0.26f, 0.52f - 0.12f * h, 0.9f, 0.011f);
            }
            for (int k = 0; k < 7; k++)
            {
                float a = k * Tunnel.TwoPi / 7f, b = (k + 1) * Tunnel.TwoPi / 7f;
                Vector3 c = new Vector3(0f, 0f, -high * 0.6f);
                s.Face(c, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.1f, c + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f) * 0.1f, c, Vector3.back);
            }
            return s.Done("hood veins");
        }

        /// <summary>A strip along the hood's own ragged edge.</summary>
        public static Mesh Lip(int seed, int lobes, float wide)
        {
            var s = new Sculpt();
            int n = lobes * 6;
            for (int k = 0; k < n; k++)
            {
                float a = k * Tunnel.TwoPi / n, b = (k + 1) * Tunnel.TwoPi / n;
                Vector3 A = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (Edge(a, seed, lobes) + 0.01f), B = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f) * (Edge(b, seed, lobes) + 0.01f), up = Vector3.back * 0.13f;
                s.Face(A * (1f - wide) + up, B * (1f - wide) + up, B + up, A + up, Vector3.back);
                s.Face(A + up, B + up, B, A, A);
            }
            return s.Done("hood lip");
        }

        /// <summary>Gills under a hood standing up along y: thin blades from the stem out to the lip.</summary>
        public static Mesh Gills(int count, float inner)
        {
            var s = new Sculpt();
            for (int k = 0; k < count; k++)
            {
                float a = k * Tunnel.TwoPi / count;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                s.Sheet(d * inner, d * 0.9f + Vector3.down * 0.05f, d * 0.55f + Vector3.down * 0.24f, d * inner + Vector3.down * 0.4f);
            }
            return s.Done("gills");
        }
    }

    /// <summary>
    /// Stage 31's moment: the dust thins, and the lane runs through a fleet at anchor. Warships lie close on both sides with
    /// their ports lit; at the far end the flagship comes on bow first, and then there is only dust.
    /// </summary>
    public sealed class AnchoredFleet : StageScene
    {
        const float Speed = 40f, First = 150f, Length = 191f;
        static readonly Color Plate = new Color(0.27f, 0.25f, 0.33f), Armour = new Color(0.4f, 0.37f, 0.45f), Ports = new Color(1f, 0.74f, 0.42f);
        sealed class Hull { public Transform T; public Vector3 At; public float Half; }
        readonly List<Hull> hulls = new List<Hull>();
        Hull flagship;
        bool gone;

        public static void Reveal(Game g)
        {
            AnchoredFleet s = Begin<AnchoredFleet>(g, "Anchored Fleet");
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)          // the near line, close enough to see the ports
                    s.Moor(42f, 5.2f, i * 2 + (side > 0 ? 1 : 0), new Vector3(side * 17.5f, (i + (side > 0 ? 1 : 0)) % 2 == 0 ? -5.5f : 1.5f, First + 22f + i * 46f));
                for (int i = 0; i < 3; i++)          // heavier ships, higher and farther out
                    s.Moor(62f, 8.5f, 10 + i * 2 + side, new Vector3(side * 41f, 17f - 5f * i, First + 42f + i * 58f));
            }
            for (int i = 0; i < 3; i++) s.Moor(38f, 4.6f, 20 + i, new Vector3((i - 1) * 9f, -20f, First + 32f + i * 54f));
            s.flagship = s.Moor(96f, 13f, 7, new Vector3(0f, -1.5f, First + Length + 48f));
            Haze.Shift(new Color(0.42f, 0.29f, 0.3f), 60f, 230f, 0.95f, (First + Length - 40f) / Speed, 1.2f);
            AudioHub.I.Play(Sfx.Ping, 0.5f, 0.4f);
            s.Step(0f);
        }

        Hull Moor(float length, float beam, int seed, Vector3 at)
        {
            var h = new Hull { T = Warship(transform, length, beam, seed), At = at, Half = length * 0.5f };
            hulls.Add(h);
            return h;
        }

        /// <summary>A warship lying along z, bow toward the camera: armoured hull, stepped bridge, turrets, lit ports and running lights.</summary>
        public static Transform Warship(Transform on, float length, float beam, int seed)
        {
            Transform t = new GameObject("Warship").transform;
            t.SetParent(on, false);
            float[] u = { 0f, 0.07f, 0.2f, 0.42f, 0.7f, 0.93f, 1f }, wide = { 0.05f, 0.24f, 0.52f, 0.84f, 1f, 0.92f, 0.66f }, top = { 0.1f, 0.2f, 0.34f, 0.44f, 0.5f, 0.5f, 0.34f }, keel = { 0.16f, 0.42f, 0.56f, 0.6f, 0.56f, 0.44f, 0.26f };
            float At(float[] of, float x) { int i = 0; while (i < u.Length - 2 && u[i + 1] < x) i++; return Mathf.Lerp(of[i], of[i + 1], (x - u[i]) / (u[i + 1] - u[i])) * beam; }
            float Z(float x) => (x - 0.5f) * length;

            Sculpt hull = new Sculpt(), armour = new Sculpt(), ports = new Sculpt(), red = new Sculpt(), green = new Sculpt(), drive = new Sculpt();
            var rings = new List<Vector3[]>();
            for (int i = 0; i < u.Length; i++)
            {
                float w = wide[i] * beam, a = top[i] * beam, k = keel[i] * beam, z = Z(u[i]);
                rings.Add(new[] { new Vector3(w * 0.5f, a, z), new Vector3(w, a * 0.35f, z), new Vector3(w, -k * 0.25f, z), new Vector3(w * 0.35f, -k, z - (i == 0 ? 0f : beam * 0.1f)), new Vector3(-w * 0.35f, -k, z - (i == 0 ? 0f : beam * 0.1f)), new Vector3(-w, -k * 0.25f, z), new Vector3(-w, a * 0.35f, z), new Vector3(-w * 0.5f, a, z) });
            }
            Forms.Loft(hull, rings);
            // The bridge: three steps, a mast and its yards.
            float deck = At(top, 0.64f), bz = Z(0.64f);
            hull.Box(new Vector3(0f, deck + beam * 0.13f, bz), new Vector3(beam * 0.8f, beam * 0.32f, length * 0.24f));
            armour.Box(new Vector3(0f, deck + beam * 0.42f, bz + length * 0.015f), new Vector3(beam * 0.52f, beam * 0.3f, length * 0.14f));
            hull.Box(new Vector3(0f, deck + beam * 0.68f, bz + length * 0.03f), new Vector3(beam * 0.62f, beam * 0.24f, length * 0.06f));
            hull.Beam(new Vector3(0f, deck + beam * 0.7f, bz + length * 0.05f), new Vector3(0f, deck + beam * 1.5f, bz + length * 0.07f), beam * 0.06f);
            for (int k = 0; k < 2; k++) hull.Beam(new Vector3(-beam * (0.3f - 0.1f * k), deck + beam * (1.05f + 0.22f * k), bz + length * 0.06f), new Vector3(beam * (0.3f - 0.1f * k), deck + beam * (1.05f + 0.22f * k), bz + length * 0.06f), beam * 0.035f);
            ports.Box(new Vector3(0f, deck + beam * 0.71f, bz - length * 0.001f), new Vector3(beam * 0.54f, beam * 0.05f, 0.12f));
            // Turrets fore and aft, guns trained ahead.
            foreach (float x in new[] { 0.27f, 0.4f, 0.86f })
            {
                float y = At(top, x) + beam * 0.05f, z = Z(x), w = beam * (x < 0.3f ? 0.3f : 0.38f);
                armour.Box(new Vector3(0f, y + w * 0.2f, z), new Vector3(w, w * 0.5f, w * 1.3f));
                for (int s = -1; s <= 1; s += 2) hull.Beam(new Vector3(s * w * 0.24f, y + w * 0.25f, z - w * 0.6f), new Vector3(s * w * 0.24f, y + w * 0.36f, z - w * 2.2f), w * 0.12f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 4; k++)          // belts of armour, and the gaps between them
                {
                    float x = 0.36f + k * 0.15f, w = At(wide, x);
                    armour.Box(new Vector3(s * (w - beam * 0.01f), -beam * 0.03f, Z(x)), new Vector3(beam * 0.09f, beam * 0.3f, length * 0.13f), Quaternion.Euler(0f, k == 0 ? -s * 7f : 0f, 0f));
                }
                for (int row = 0; row < 2; row++)
                    for (int k = 0, n = Mathf.RoundToInt(length * 0.55f / 1.25f); k < n; k++)
                    {
                        if (Forms.Hash(seed * 7 + row, k * s) < 0.38f) continue;
                        float x = 0.33f + 0.58f * k / n;
                        ports.Box(new Vector3(s * (At(wide, x) * (row == 0 ? 0.86f : 1f) + 0.04f), row == 0 ? At(top, x) * 0.58f : -At(keel, x) * 0.36f, Z(x)), new Vector3(0.14f, 0.2f, 0.55f));
                    }
                hull.Box(new Vector3(s * beam * 0.72f, -beam * 0.12f, Z(0.93f)), new Vector3(beam * 0.5f, beam * 0.42f, length * 0.2f));       // drive nacelles
                drive.Box(new Vector3(s * beam * 0.72f, -beam * 0.12f, Z(1.03f) + 0.1f), new Vector3(beam * 0.36f, beam * 0.26f, 0.2f));
                (s < 0 ? red : green).Box(new Vector3(s * At(wide, 0.22f), 0f, Z(0.22f)), Vector3.one * beam * 0.09f).Box(new Vector3(s * beam * 1.0f, beam * 0.12f, Z(0.98f)), Vector3.one * beam * 0.09f);
            }
            Forms.Put(t, "Hull", hull, Skins.Of(Surface.Plate, Plate * 0.85f, 7f));
            Forms.Put(t, "Armour", armour, Skins.Of(Surface.Plate, Armour * 0.8f, 5f));
            Forms.Put(t, "Ports", ports, Look.Glow(Ports, 1.5f));
            Forms.Put(t, "Port Light", red, Look.Glow(new Color(1f, 0.12f, 0.08f), 2.2f));
            Forms.Put(t, "Starboard Light", green, Look.Glow(new Color(0.15f, 1f, 0.4f), 2f));
            Forms.Put(t, "Drive", drive, Look.Glow(new Color(0.4f, 0.6f, 1f), 0.8f));
            return t;
        }

        protected override void Step(float dt)
        {
            foreach (Hull h in hulls)
            {
                if (h.T == null) continue;
                float z = h.At.z -= Speed * dt;
                if (z + h.Half < -22f) { Destroy(h.T.gameObject); h.T = null; continue; }
                h.T.localPosition = Bend(z) + h.At;
                h.T.localRotation = Quaternion.LookRotation(Bend(z + 12f) - Bend(z - 12f) + Vector3.forward * 24f);
            }
            float left = flagship.At.z - flagship.Half;          // her bow
            if (left < 46f && !gone)
            {
                gone = true;
                Haze.Shift(new Color(0.62f, 0.4f, 0.5f), 6f, 30f, 1f, 0.55f, 9f);      // the dust shuts
                AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.4f);
                for (int i = 0; i < 14; i++) Effects.I.Sparkle(new Vector3(Random.Range(-16f, 16f), Random.Range(-9f, 12f), left - 8f), new Color(0.8f, 0.6f, 0.7f), 6, 2f);
            }
            if (left < 26f) Destroy(gameObject);        // and it was never there
        }

    }

    // ==================================================================== what flies at you

    /// <summary>A stage's own solid thing on its way through the ring: a subclass answers one question, does it touch a hull there, then (RSG-T130).</summary>
    public abstract class Passer : Hazard
    {
        protected const float Hull = HullHalf / Tunnel.RingRadius;
        /// <summary>Seconds until it is in the ring; below 0 it has been.</summary>
        protected float Left;
        protected float Speed, StayFor;
        /// <summary>Half its depth along the tunnel, in world units.</summary>
        protected virtual float HalfDepth => 1.2f;
        /// <summary>p in cone radii; depth is how far the hull is past its middle, likewise.</summary>
        protected abstract bool Hits(Vector2 p, float hull, float depth, float t);
        protected abstract void Draw(float dt);

        protected static T New<T>(Game g, string name, float speed) where T : Passer
        {
            var go = new GameObject(name);
            go.transform.SetParent(g.HazardRoot, false);
            go.transform.position = new Vector3(0f, 0f, SpawnZ);
            T p = go.AddComponent<T>();
            p.Speed = speed; p.Left = SpawnZ / speed;
            return p;
        }

        protected float ZAt(float t)
        {
            if (StayFor <= 0f) return Speed * t;
            if (t > 0f) return Speed * t * t / (t + 0.5f);          // eases to a halt in the ring
            float past = -t - StayFor;
            return past <= 0f ? 0f : -Speed * past * past / (past + 0.5f);
        }

        static float Scale(float z) => Tunnel.ConeRadius(Mathf.Max(0f, z));

        public override void Tick(float dt, Game game)
        {
            Left -= dt;
            float z = ZAt(Left);
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = Vector3.one * Scale(z);
            Draw(dt);
            shipZ = game.Player.Position.z;
            bool standing = StayFor > 0f && Left < 0f && Left > -StayFor;
            if (Cross(game, z, standing ? Mathf.Max(3.4f, HalfDepth) : HalfDepth) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.95f);
                game.AddScore(350, game.Player.Position);
                Juice.I.Shake(0.1f);
            }
            if (z < -14f) Remove();
        }

        float shipZ;
        protected override bool Touches(Vector2 p, float hull)
        {
            float z = ZAt(Left);
            return Hits(p, hull, StayFor > 0f ? 0f : (shipZ - z) / Scale(z), Left);
        }

        public override bool Threatens(float angle, float within)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (float w = 0f; w <= within; w += 0.05f)
            {
                float t = Left - w, z = ZAt(t);
                if (Mathf.Abs(z) < HalfDepth && Hits(p, Hull + 0.02f, StayFor > 0f ? 0f : -z / Scale(z), t)) return true;
            }
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            float z = ZAt(Left);
            if (!(prevZ <= z && zz >= z) || !Hits(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.01f, 0f, Left)) return false;
            Effects.I.Sparks(Tunnel.Point(angle, z), Color.white, 2);
            return true;
        }

        protected virtual void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>
    /// Stage 31's obstacle: shapes loom out of the dust round the ring, all alike. A second and a half out the rocks light at
    /// their edges and the clouds come to bits. The pattern has a letter a slot: R rock, C cloud, a dot for nothing.
    /// </summary>
    public sealed class Loom : Passer
    {
        const float Tell = 1.5f, Turned = 0.3f, Inner = 0.34f, Outer = 1.3f;
        sealed class Shape { public float At, Half; public bool Rock; public Transform T, Slab; public Transform[] Lumps; public Vector3[] Rest; public Quaternion[] Lie; }
        readonly List<Shape> shapes = new List<Shape>();
        float spin;
        bool told;

        public static Loom Create(Game g, string pattern, float angle, float speed, float spin = 0f)
        {
            Loom o = New<Loom>(g, "Loom", speed);
            o.spin = spin;
            Color mist = new Color(0.56f, 0.37f, 0.46f);
            ObstacleLook stone = ObstacleLook.Of(31, Skin.Stone).Lit(new Color(1f, 0.22f, 0.06f));
            var made = new List<Mesh>();
            for (int i = 0; i < pattern.Length; i++)
            {
                if (pattern[i] == '.') continue;
                var s = new Shape { At = angle + i * Tunnel.TwoPi / pattern.Length, Half = pattern.Length >= 6 ? 0.42f : 0.5f, Rock = pattern[i] == 'R' };
                s.T = new GameObject(s.Rock ? "Rock" : "Cloud").transform;
                s.T.SetParent(o.transform, false);
                s.Slab = new GameObject("Slab").transform;
                s.Slab.SetParent(s.T, false);
                if (s.Rock)
                {
                    var edges = new List<MeshRenderer>();
                    ObstacleArt.Slice(s.Slab, stone, Inner, Outer, s.Half, 0.3f, made, edges);
                    // The rim and the cracks light too: its whole outline.
                    foreach (float r in new[] { Inner, Outer }) MeshKit.Child(s.Slab, "Rim", MeshKit.Arc(r - 0.013f, r + 0.013f, -s.Half, s.Half * 2f, 8, 0.06f), Look.Glow(stone.Edge, 2.8f), new Vector3(0f, 0f, -0.16f), Vector3.zero);
                    for (int k = 0; k < 5; k++)
                    {
                        float a = (k - 2) * s.Half * 0.36f, r = 0.62f + 0.24f * (k * 2 % 3);
                        MeshKit.Child(s.Slab, "Crack", MeshKit.Octa(0.17f, 0.02f, 0.03f), Look.Glow(stone.Edge, 2.2f), new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.27f), new Vector3(0f, 0f, a * Mathf.Rad2Deg + 35f * (k % 2 * 2 - 1)));
                    }
                }
                s.Slab.gameObject.SetActive(false);
                s.Lumps = new Transform[8]; s.Rest = new Vector3[8]; s.Lie = new Quaternion[8];
                for (int k = 0; k < 8; k++)
                {
                    float r = k < 2 ? 0.52f : k < 5 ? 0.82f : 1.1f, a = k < 2 ? (k - 0.5f) * s.Half : ((k - 2) % 3 - 1) * s.Half * 0.66f;
                    s.Rest[k] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Random.Range(-0.05f, 0.05f));
                    s.Lie[k] = Random.rotation;
                    s.Lumps[k] = MeshKit.Child(s.T, "Lump", MeshKit.Ico(k < 2 ? 0.25f : 0.35f, 2, 0.2f, (i + k) % 6), Look.Lit(Color.Lerp(mist, Color.white, 0.05f * (k % 3)), 0.2f), s.Rest[k], Vector3.zero).transform;
                }
                o.shapes.Add(s);
            }
            o.Draw(0f);
            return o;
        }

        protected override void Draw(float dt)
        {
            float r = Tunnel.EaseInOut((Tell - Left) / Turned);
            if (r > 0f && !told)
            {
                told = true;
                bool rock = shapes.Exists(s => s.Rock);
                AudioHub.I.Play(rock ? Sfx.Warning : Sfx.WallPass, rock ? 0.55f : 0.4f, rock ? 0.7f : 1.6f);
            }
            foreach (Shape s in shapes)
            {
                s.T.localRotation = Quaternion.Euler(0f, 0f, (s.At - spin * Left) * Mathf.Rad2Deg);
                if (s.Rock)
                {
                    if (r > 0f && !s.Slab.gameObject.activeSelf) s.Slab.gameObject.SetActive(true);
                    s.Slab.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, r);
                }
                else if (r > 0f && Random.value < 0.25f) Effects.I.Sparkle(s.T.TransformPoint(s.Rest[Random.Range(0, 8)]), new Color(1f, 0.82f, 0.94f), 1, 1.2f);
                float gone = s.Rock ? 0f : Mathf.Clamp01((Tell - Left) / 0.9f);
                for (int k = 0; k < 8; k++)
                {
                    Vector3 drift = s.Rest[k] - new Vector3(0.82f, 0f, 0f);
                    s.Lumps[k].localPosition = s.Rest[k] + drift * (0.7f * gone) + new Vector3(0f, 0f, 0.1f * r);
                    s.Lumps[k].localRotation = s.Lie[k] * Quaternion.Euler(Left * 14f, 0f, 0f);
                    s.Lumps[k].localScale = Vector3.one * (s.Rock ? Mathf.Lerp(1f, 0.55f, r) : (1f + 0.35f * gone) * Mathf.Sqrt(1f - gone));
                }
            }
        }

        protected override bool Hits(Vector2 p, float hull, float depth, float t)
        {
            float r = p.magnitude;
            if (r < Inner - hull || r > Outer + hull) return false;
            float a = Mathf.Atan2(p.y, p.x);
            foreach (Shape s in shapes)
                if (s.Rock && Mathf.Abs(Tunnel.Delta(s.At - spin * t, a)) < s.Half + Mathf.Atan(hull / Mathf.Max(0.1f, r))) return true;
            return false;
        }
    }

    /// <summary>
    /// Stage 32's obstacle: two standing stones side by side, each turning on its own long axis. As they
    /// reach the ring one is edge-on, and that side is the way through; the other is broad, and isn't. All of them turn by
    /// one clock, so all of them can stop at once.
    /// </summary>
    public sealed class TurningStones : Passer
    {
        const float Broad = 0.6f, Thick = 0.1f, Pivot = 0.69f, Rate = 1.75f;
        const float Edge = Mathf.PI * 0.5f;
        static float clock, stillFrom = float.MaxValue, stillFor;

        readonly Transform[] stones = new Transform[2];
        readonly float[] arrive = new float[2];
        readonly List<Transform> slits = new List<Transform>();
        float lean, made;
        static readonly Color Light = new Color(0.4f, 1f, 0.78f);

        /// <summary>Every stone alive turns by this.</summary>
        static float TurnAt(float when) => Rate * (when - Mathf.Clamp(when - stillFrom, 0f, stillFor));
        /// <summary>1 while they have noticed.</summary>
        public static float Noticed => Mathf.Clamp01((clock - stillFrom) / 0.5f) * Mathf.Clamp01((stillFrom + stillFor - clock) / 0.3f);
        public static float TurnNow => TurnAt(clock);
        public static void Reset() { clock = 0f; stillFrom = float.MaxValue; stillFor = 0f; }

        /// <summary>In so many seconds they will all stop dead, for this long, and open.</summary>
        public static void Notice(Game g, float after, float seconds) { stillFrom = clock + after; stillFor = seconds; }

        /// <summary>Called by the stone field, which is there all stage.</summary>
        public static void Clock(float dt)
        {
            float was = clock;
            clock += dt;
            if (was < stillFrom && clock >= stillFrom) { AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.35f); Juice.I.Shake(0.35f); }
            if (was < stillFrom + stillFor && clock >= stillFrom + stillFor) AudioHub.I.Play(Sfx.Boom, 0.6f, 0.4f);
        }

        /// <summary>lean: which way the stones stand, as an angle. nearOpen, farOpen: which stone is edge-on as they arrive (near is on the lean's right).</summary>
        public static TurningStones Create(Game g, float lean, bool nearOpen, bool farOpen, float speed)
        {
            TurningStones o = New<TurningStones>(g, "Turning Stones", speed);
            o.lean = lean;
            o.made = clock + o.Left;
            o.arrive[0] = nearOpen ? Edge : 0f; o.arrive[1] = farOpen ? Edge : 0f;
            for (int i = 0; i < 2; i++)
            {
                var hang = new GameObject("Hang").transform;
                hang.SetParent(o.transform, false);
                hang.localRotation = Quaternion.Euler(0f, 0f, lean * Mathf.Rad2Deg);
                o.stones[i] = Menhir(hang, 1.36f, Broad, Thick, o.slits, i);
                o.stones[i].localPosition = new Vector3(0f, i == 0 ? -Pivot : Pivot, 0f);
            }
            o.Draw(0f);
            return o;
        }

        /// <summary>One cut stone lying along its x: rough, scored with channels, and on each face one carved aperture, shut to a slit.</summary>
        public static Transform Menhir(Transform on, float half, float broad, float thick, List<Transform> slits, int seed, bool kills = true)
        {
            Transform t = new GameObject("Stone").transform;
            t.SetParent(on, false);
            ObstacleLook look = ObstacleLook.Of(32, Skin.Stone).Lit(new Color(1f, 0.26f, 0.06f));
            look.Body = kills ? new Color(0.31f, 0.285f, 0.33f) : new Color(0.2f, 0.18f, 0.24f);
            if (!kills) look.Edge = new Color(0.03f, 0.09f, 0.07f);          // scenery: it never lights like something that kills
            Material hot = Look.Glow(look.Edge, 1.7f), cut = Look.Lit(new Color(0.07f, 0.06f, 0.1f));
            var meshes = new List<Mesh>();
            float eye = half * 0.24f, front = -thick - 0.075f;
            for (int f = 0; f < 2; f++)
            {
                Transform face = new GameObject("Face").transform;
                face.SetParent(t, false);
                face.localRotation = Quaternion.Euler(f * 180f, 0f, 0f);
                var edges = new List<MeshRenderer>();
                ObstacleArt.Bar(face, look, half * 2f, broad, thick * 2f, meshes, edges);
                foreach (MeshRenderer e in edges)          // a fine hot line, so the carving is what you see
                {
                    e.sharedMaterial = hot;
                    e.transform.localScale = Vector3.Scale(e.transform.localScale, new Vector3(1f, 0.5f, 0.5f));
                }
                // The aperture: a stepped socket cut into the stone, with a bright slit at the bottom of it.
                MeshKit.Child(face, "Collar", MeshKit.Prism(12, 0.4f, 0.03f), Look.Lit(look.Body * 1.3f), new Vector3(eye, 0f, front), Vector3.zero);
                MeshKit.Child(face, "Socket", MeshKit.Prism(12, 0.32f, 0.03f), cut, new Vector3(eye, 0f, front - 0.012f), Vector3.zero);
                Transform slit = new GameObject("Slit").transform;
                slit.SetParent(face, false);
                slit.localPosition = new Vector3(eye, 0f, front - 0.04f);
                slits.Add(slit);
                MeshKit.Child(slit, "Light", MeshKit.Octa(0.3f, 0.24f, 0.05f), Look.Glow(Light, 2.2f), Vector3.zero, Vector3.zero);
                MeshKit.Child(slit, "Pupil", MeshKit.Octa(0.24f, 0.075f, 0.05f), cut, new Vector3(0f, 0f, -0.035f), Vector3.zero);
                // Channels running from it the length of the stone, and broken rings about it.
                Sculpt score = new Sculpt(), deep = new Sculpt();
                for (int k = -2; k <= 2; k++)
                {
                    float y = k * broad * 0.36f, to = -half * (0.94f - 0.12f * Mathf.Abs(k)), from = eye - Mathf.Sqrt(Mathf.Max(0.02f, 0.21f - y * y));
                    deep.Box(new Vector3((from + to) * 0.5f, y, front + 0.012f), new Vector3(from - to, 0.05f, 0.03f));
                    float lit = 0.35f + 0.5f * Forms.Hash(seed + k, f);
                    score.Box(new Vector3(from - (from - to) * lit * 0.5f, y, front - 0.008f), new Vector3((from - to) * lit, 0.014f, 0.02f));
                }
                Forms.Put(face, "Channel", deep, cut);
                Forms.Put(face, "Score", score, Look.Glow(Light, 0.55f));
                for (int k = 0; k < 3; k++)
                    MeshKit.Child(face, "Ring", MeshKit.Arc(0.46f, 0.485f, -0.75f + k * 0.55f, 0.4f, 4, 0.03f), Look.Glow(Light, 0.55f), new Vector3(eye, 0f, front), Vector3.zero);
            }
            for (int s = -1; s <= 1 && kills; s += 2)      // a hot line down each of its corners
                for (int f = -1; f <= 1; f += 2) MeshKit.Child(t, "Edge", MeshKit.Box(new Vector3(half * 2f, 0.012f, 0.012f)), hot, new Vector3(0f, broad * s, thick * f), Vector3.zero);
            for (int k = 0; k < 6; k++)                    // pale growth over the top of it, thinning down the sides
                MeshKit.Child(t, "Moss", MeshKit.Ico(broad * 0.2f, 1, 0.3f, (seed + k) % 6), Look.Lit(new Color(0.52f, 0.6f, 0.5f), 0.04f), new Vector3(half * (0.99f - 0.09f * (k % 2)), (k - 2.5f) * broad * 0.36f, 0f), Vector3.zero).transform.localScale = new Vector3(0.5f + 0.3f * (k % 3), 1.1f, thick * 9f);
            return t;
        }

        float AngleOf(int i, float t) => arrive[i] + (i == 0 ? 1f : -1f) * (TurnAt(made - t) - TurnAt(made));

        protected override float HalfDepth => (Broad + 0.1f) * Tunnel.RingRadius;

        protected override void Draw(float dt)
        {
            for (int i = 0; i < 2; i++) stones[i].localRotation = Quaternion.AngleAxis(AngleOf(i, Left) * Mathf.Rad2Deg, Vector3.right);
            Open(slits, Noticed);
        }

        public static void Open(List<Transform> slits, float wide) { foreach (Transform e in slits) e.localScale = new Vector3(Mathf.Lerp(0.8f, 1f, wide), Mathf.Lerp(0.07f, 1f, wide), 1f); }

        protected override bool Hits(Vector2 p, float hull, float depth, float t)
        {
            float off = -Mathf.Sin(lean) * p.x + Mathf.Cos(lean) * p.y;
            for (int i = 0; i < 2; i++)
            {
                float a = AngleOf(i, t), c = Mathf.Cos(a), s = Mathf.Sin(a), y = off - (i == 0 ? -Pivot : Pivot);
                float u = Mathf.Max(0f, Mathf.Abs(y * c + depth * s) - Broad), v = Mathf.Max(0f, Mathf.Abs(depth * c - y * s) - Thick);
                if (u * u + v * v < hull * hull) return true;
            }
            return false;
        }
    }

    /// <summary>Stage 32's place: standing stones the size of hills, in pairs either side of the lane, turning and stopping with the rest.</summary>
    public sealed class StoneField : StageScene
    {
        const int Count = 12;
        const float Space = 38f;
        readonly Transform[] hills = new Transform[Count];
        readonly Vector3[] at = new Vector3[Count];
        readonly List<Transform> slits = new List<Transform>();

        public static void Raise(Game g)
        {
            StoneField h = Begin<StoneField>(g, "Stone Field");
            for (int i = 0; i < Count; i++)
            {
                h.hills[i] = new GameObject("Hill").transform;
                h.hills[i].SetParent(h.transform, false);
                TurningStones.Menhir(h.hills[i], 1.36f, 0.6f, 0.16f, h.slits, i, false);
                h.hills[i].localScale = Vector3.one * Random.Range(12f, 17f);
                h.Set(i, 160f + i / 2 * Space);
            }
        }

        void Set(int i, float z) => at[i] = new Vector3((i % 2 == 0 ? -1f : 1f) * Random.Range(27f, 38f), Random.Range(-7f, 9f), z);

        protected override void Step(float dt)
        {
            TurningStones.Clock(dt);
            Railscape rail = Railscape.I;
            if (rail != null && !Ending) rail.SpeedScale = Mathf.Lerp(1f, 0.35f, TurningStones.Noticed);     // and the lane itself slows
            for (int i = 0; i < Count; i++)
            {
                at[i].z -= Rail * dt;
                if (at[i].z < -44f) { if (Ending) { hills[i].gameObject.SetActive(false); continue; } Set(i, at[i].z + Space * Count / 2); }
                hills[i].localPosition = at[i] + Bend(at[i].z);
                float turn = TurningStones.TurnNow * 0.4f * (i % 2 == 0 ? 1f : -1f) + i;
                // Noticing, they have all come round to face you.
                hills[i].localRotation = Quaternion.Euler(0f, 0f, 90f + (i * 37 % 5 - 2) * 5f) * Quaternion.AngleAxis(Mathf.LerpAngle(turn * Mathf.Rad2Deg, at[i].x > 0f ? 30f : -30f, TurningStones.Noticed), Vector3.right);
            }
            TurningStones.Open(slits, TurningStones.Noticed);
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; base.OnDestroy(); }
    }

    /// <summary>One machined metal flake: shared by stage 34's flocks, its moment and its boss.</summary>
    static class Flake
    {
        public static readonly Color Steel = new Color(0.56f, 0.62f, 0.76f), Slate = new Color(0.2f, 0.23f, 0.33f), Hot = new Color(1f, 0.2f, 0.06f), Node = new Color(1f, 0.05f, 0.05f), Seam = new Color(1f, 0.93f, 0.72f);
        static Mesh plate, trim;

        /// <summary>A flake one unit wide, foil thin, its corners cut: its body, and the seams that light.</summary>
        public static (Transform t, MeshRenderer body, MeshRenderer trim) Make(Transform on)
        {
            Transform t = new GameObject("Flake").transform;
            t.SetParent(on, false);
            if (plate == null)
            {
                plate = MeshKit.Extrude("flake", new[] { new Vector2(-0.5f, -0.1f), new Vector2(-0.3f, -0.32f), new Vector2(0.42f, -0.32f), new Vector2(0.5f, -0.22f), new Vector2(0.5f, 0.1f), new Vector2(0.3f, 0.32f), new Vector2(-0.42f, 0.32f), new Vector2(-0.5f, 0.22f) }, 0.05f, 1.6f);
                var s = new Sculpt();
                s.Box(new Vector3(0.06f, -0.3f, 0f), new Vector3(0.7f, 0.035f, 0.075f)).Box(new Vector3(-0.06f, 0.3f, 0f), new Vector3(0.7f, 0.035f, 0.075f));
                s.Box(new Vector3(-0.4f, -0.21f, 0f), new Vector3(0.29f, 0.03f, 0.075f), Quaternion.Euler(0f, 0f, -47.7f)).Box(new Vector3(0.4f, 0.21f, 0f), new Vector3(0.29f, 0.03f, 0.075f), Quaternion.Euler(0f, 0f, -47.7f));
                trim = s.Done("flake seams");
                plate.hideFlags = trim.hideFlags = HideFlags.HideAndDontSave;
            }
            var body = MeshKit.Child(t, "Plate", UnityEngine.Object.Instantiate(plate), Look.Lit(Steel, 0.1f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            var seams = MeshKit.Child(t, "Seams", UnityEngine.Object.Instantiate(trim), Look.Glow(Seam, 0.9f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            return (t, body, seams);
        }

        public static void Harden(MeshRenderer body, MeshRenderer trim, bool hard)
        {
            body.sharedMaterial = hard ? Look.Lit(Slate, 0.1f) : Look.Lit(Steel, 0.1f);
            trim.sharedMaterial = hard ? Look.Glow(Hot, 2f) : Look.Glow(Seam, 0.9f);
        }

        /// <summary>Whatever was driving it has stopped.</summary>
        public static void GoCold(MeshRenderer body, MeshRenderer trim) { body.sharedMaterial = Look.Lit(new Color(0.24f, 0.25f, 0.3f)); trim.sharedMaterial = Look.Lit(new Color(0.12f, 0.12f, 0.15f)); }
    }

    /// <summary>
    /// Stage 34's obstacle: a flock of metal flakes that comes up out of the dust and wheels round the ring. Where it bunches
    /// they lock edge to edge like scale armour, go dark and light at the seams, and nothing gets through; the rest only
    /// flutter, inside the ring and out, never on it.
    /// </summary>
    public sealed class FlakeFlock : Standing
    {
        const float Gather = 1.1f, Inner = 0.7f, Outer = 1.3f;
        const int Each = 27;
        sealed class Clump { public float At, Half, Rate, On, Off; public Transform Bars; public bool Hard; }
        sealed class Leaf { public Transform T; public MeshRenderer Body, Trim; public Clump In; public float SlotA, SlotR, A, R, Drift, Tumble, Phase, Late; }

        readonly List<Clump> clumps = new List<Clump>();
        readonly List<Leaf> leaves = new List<Leaf>();
        Transform model;
        float fromZ;

        public static FlakeFlock Create(Transform parent, float speed, float stay)
        {
            FlakeFlock f = New<FlakeFlock>(parent, "Flake Flock", SpawnZ / speed, stay, true);
            f.fromZ = SpawnZ;
            f.model = new GameObject("Model").transform;
            f.model.SetParent(f.transform, false);
            for (int i = 0; i < 26; i++) f.Leaf_(null, 0f, 0f);
            f.Carry(f.model, SpawnZ);
            return f;
        }

        /// <summary>A solid clump about this angle from on to off (seconds after the flock lands), wheeling at rate. It gathers for a second first.</summary>
        public FlakeFlock Bunch(float at, float half, float rate, float on, float off)
        {
            var c = new Clump { At = at, Half = half, Rate = rate, On = on, Off = off };
            c.Bars = new GameObject("Edges").transform;
            c.Bars.SetParent(model, false);
            for (int s = -1; s <= 1; s += 2)
                MeshKit.Child(c.Bars, "Edge", MeshKit.Box(new Vector3(Outer - Inner, 0.03f, 0.12f)), Look.Glow(Flake.Hot, 2.8f), new Vector3(Mathf.Cos(half * s), Mathf.Sin(half * s), 0f) * (Inner + Outer) * 0.5f + Vector3.back * 0.06f, new Vector3(0f, 0f, half * s * Mathf.Rad2Deg));
            c.Bars.gameObject.SetActive(false);
            clumps.Add(c);
            for (int i = 0; i < Each; i++) Leaf_(c, ((i / 3 + 0.5f) / (Each / 3) * 2f - 1f) * half * 0.94f, Mathf.Lerp(Inner + 0.09f, Outer - 0.09f, i % 3 / 2f));
            return this;
        }

        void Leaf_(Clump c, float a, float r)
        {
            var (t, body, trim) = Flake.Make(model);
            bool outside = Random.value < 0.6f;
            leaves.Add(new Leaf { T = t, Body = body, Trim = trim, In = c, SlotA = a, SlotR = r, A = Random.value * Tunnel.TwoPi, R = outside ? Random.Range(1.5f, 2.1f) : Random.Range(0.15f, 0.55f),
                Drift = Random.Range(0.5f, 1.1f), Tumble = Random.Range(60f, 170f), Phase = Random.value * 9f, Late = Random.Range(0f, 0.35f) });
        }

        float AngleOf(Clump c, float at) => c.At + c.Rate * Mathf.Clamp(at - WarnTime - c.On, 0f, c.Off - c.On);

        // Three or more leave only the gaps between them: go round in one.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, clumps.Count > 2 ? Mathf.Min(within, 0.6f) : within);
        public override float LaneAt(float angle)
        {
            if (clumps.Count != 3 || clumps[0].On != clumps[2].On || Age > WarnTime + clumps[0].Off || Age < WarnTime + clumps[0].On - Gather) return float.NaN;
            float best = float.NaN;
            foreach (Clump c in clumps)
            {
                float gap = AngleOf(c, Age + 0.15f) + Mathf.PI / 3f;
                if (float.IsNaN(best) || Mathf.Abs(Tunnel.Delta(angle, gap)) < Mathf.Abs(Tunnel.Delta(angle, best))) best = gap;
            }
            return best;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, t = at - WarnTime;
            if (r < Inner - hull || r > Outer + hull) return false;
            foreach (Clump c in clumps)
                if (t >= c.On && t < c.Off && Mathf.Abs(Tunnel.Delta(AngleOf(c, at), Mathf.Atan2(p.y, p.x))) < c.Half + Mathf.Atan(hull / Mathf.Max(0.1f, r))) return true;
            return false;
        }

        // It flies up at full speed and stops, rather than hanging far off for most of its time.
        public override void Tick(float dt, Game game)
        {
            base.Tick(dt, game);
            if (Dead) return;
            float z = Left01 > 0f ? -16f * Left01 * Left01 : fromZ * Mathf.Clamp01(1f - Warned01);
            model.localPosition = new Vector3(0f, 0f, z);
            model.localScale = Vector3.one * Tunnel.ConeRadius(Mathf.Max(0f, z));
        }

        protected override void Draw(float dt)
        {
            float t = Age - WarnTime;
            foreach (Clump c in clumps)
            {
                bool hard = t >= c.On && t < c.Off;
                if (hard != c.Hard)
                {
                    c.Hard = hard;
                    AudioHub.I.Play(hard ? Sfx.Hit : Sfx.WallPass, 0.7f, hard ? 0.5f : 1.3f);
                    foreach (Leaf l in leaves) if (l.In == c) Flake.Harden(l.Body, l.Trim, hard);
                }
                bool warn = t > c.On - Gather && t < c.On && Mathf.Repeat(Age * 9f, 1f) < 0.55f;
                if (c.Bars.gameObject.activeSelf != (hard || warn)) c.Bars.gameObject.SetActive(hard || warn);
                c.Bars.localRotation = Quaternion.Euler(0f, 0f, AngleOf(c, Age) * Mathf.Rad2Deg);
            }
            foreach (Leaf l in leaves)
            {
                l.A += l.Drift * dt;
                float a = l.A, r = l.R + 0.06f * Mathf.Sin(Age * 2f + l.Phase), g = 0f, lie = l.Tumble * Age + l.Phase * 40f;
                Quaternion loose = Quaternion.Euler(lie * 0.7f, lie, lie * 0.4f);
                if (l.In != null)
                {
                    float on = l.In.On;
                    g = t < on ? Tunnel.EaseInOut((t - on + Gather - l.Late * 0.5f) / (Gather - l.Late * 0.5f - 0.05f)) : 1f - Tunnel.EaseInOut((t - l.In.Off - l.Late * 0.4f) / 0.6f);
                    float slot = AngleOf(l.In, Age) + l.SlotA;
                    a += Tunnel.Delta(a, slot) * g; r = Mathf.Lerp(r, l.SlotR, g);
                    if (t > l.In.Off && l.R < 1f && g > 0f) r = Mathf.Lerp(l.R, l.SlotR, g);
                }
                l.T.localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, l.In != null && l.In.Hard ? 0f : 0.12f * Mathf.Sin(l.Phase));
                l.T.localRotation = Quaternion.Slerp(loose, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f), g);
                float wide = l.In != null ? Mathf.Lerp(0.17f, l.In.Half * 2.15f * l.SlotR / (Each / 3), g) : 0.17f;
                l.T.localScale = new Vector3(wide, Mathf.Lerp(0.17f, 0.33f, g), 0.17f);
            }
        }
    }

    /// <summary>Stage 34's place: flakes adrift either side of the lane, in slow, faintly lit drifts.</summary>
    public sealed class FlakeDrift : StageScene
    {
        const int Count = 130;
        readonly Transform[] flakes = new Transform[Count];
        readonly Vector3[] at = new Vector3[Count];

        public static void Loose(Game g)
        {
            FlakeDrift d = Begin<FlakeDrift>(g, "Flake Drift");
            for (int i = 0; i < Count; i++) { d.flakes[i] = Flake.Make(d.transform).t; d.flakes[i].localScale = Vector3.one * Random.Range(1f, 2.4f); d.Set(i, Random.Range(145f, 330f)); }
        }

        void Set(int i, float z)
        {
            int drift = i % 9;           // in drifts: nine of them, each a band wound round the lane
            float a = drift * 0.7f + Random.Range(-0.35f, 0.35f), r = 16f + drift % 3 * 7f + Random.Range(-2.5f, 2.5f);
            at[i] = new Vector3(a, r, z);
        }

        protected override void Step(float dt)
        {
            for (int i = 0; i < Count; i++)
            {
                at[i].z -= Rail * (0.75f + 0.05f * (i % 9)) * dt;
                if (at[i].z < -20f) { if (Ending) { flakes[i].gameObject.SetActive(false); continue; } Set(i, at[i].z + 190f); }
                float z = at[i].z, a = at[i].x + z * 0.018f + Age * 0.05f;
                flakes[i].localPosition = Bend(z) + new Vector3(Mathf.Cos(a) * at[i].y, Mathf.Sin(a) * at[i].y + Mathf.Sin(Age + i) * 0.6f, z);
                flakes[i].localRotation = Quaternion.Euler(Age * 40f + i * 50f, Age * (30f + i % 7 * 9f), i * 23f);
            }
        }
    }

    /// <summary>
    /// Stage 34's moment: one great flake comes tumbling out of the rest and settles flat against the canopy. It holds there
    /// two seconds while light runs over it and draws the KESTREL, line by line. Then it lets go.
    /// </summary>
    public sealed class CanopyFlake : StageScene
    {
        const float Flight = 1.5f, Held = 1.9f, Off = 0.7f, Drawn = 1.15f, Face = -0.2f;
        static readonly Color Scan = new Color(0.45f, 1f, 0.92f);
        struct Line { public Transform T; public Vector2 A, B; public float From, To; }
        readonly List<Line> lines = new List<Line>();
        Transform flake, beam;
        bool landed, left;

        public static void Settle(Game g)
        {
            CanopyFlake e = Begin<CanopyFlake>(g, "Canopy Flake");
            Transform p = e.flake = new GameObject("Flake").transform;
            p.SetParent(e.transform, false);
            Vector2[] rim = { new Vector2(-4.3f, -1.1f), new Vector2(-2.8f, -2.7f), new Vector2(3.6f, -2.7f), new Vector2(4.3f, -2f), new Vector2(4.3f, 1.1f), new Vector2(2.8f, 2.7f), new Vector2(-3.6f, 2.7f), new Vector2(-4.3f, 2f) };
            MeshKit.Child(p, "Plate", MeshKit.Extrude("canopy flake", rim, 0.14f, 0.7f), Skins.Of(Surface.Plate, new Color(0.18f, 0.21f, 0.29f), 5f, 0.1f), Vector3.zero, Vector3.zero);
            Sculpt seams = new Sculpt(), cuts = new Sculpt(), claws = new Sculpt();
            for (int i = 0; i < rim.Length; i++)
            {
                Vector2 a = rim[i], b = rim[(i + 1) % rim.Length];
                seams.Beam(new Vector3(a.x, a.y, -0.04f) * 0.985f, new Vector3(b.x, b.y, -0.04f) * 0.985f, 0.07f);
                cuts.Beam(new Vector3(a.x * 0.88f, a.y * 0.88f, -0.1f), new Vector3(b.x * 0.88f, b.y * 0.88f, -0.1f), 0.05f);      // a machined step inside the edge
                if (i % 2 == 1) continue;                 // and it holds on by four claws
                Vector3 c = new Vector3(a.x, a.y, 0f) * 0.97f, d = c.normalized;
                claws.Tube(new[] { c, c + d * 0.5f + Vector3.back * 0.1f, c + d * 0.75f + Vector3.back * 0.6f }, new[] { 0.16f, 0.11f, 0f }, 5);
            }
            for (int k = 0; k < 7; k++) cuts.Box(new Vector3(-3.3f + k * 0.34f, 2.0f - 0.04f * (k % 2), -0.12f), new Vector3(0.12f, 0.42f - 0.08f * (k % 3), 0.05f));
            Forms.Put(p, "Seams", seams, Look.Glow(Flake.Seam, 0.9f));
            Forms.Put(p, "Cuts", cuts, Look.Lit(new Color(0.08f, 0.1f, 0.16f)));
            Forms.Put(p, "Claws", claws, Look.Lit(Flake.Steel, 0.05f));

            // The KESTREL as MeshKit.Ship has her: round her edge, then her ridges.
            Vector2 nose = new Vector2(0f, 1.05f), right = new Vector2(0.95f, -0.45f), rightTail = new Vector2(0.35f, -0.55f), tail = new Vector2(0f, -0.4f), leftTail = new Vector2(-0.35f, -0.55f), wing = new Vector2(-0.95f, -0.45f), ridge = new Vector2(0f, -0.15f);
            Vector2[] path = { nose, right, right, rightTail, rightTail, tail, tail, leftTail, leftTail, wing, wing, nose, nose, ridge, ridge, right, ridge, wing, ridge, tail };
            Material ink = Look.Glow(Scan, 2f);
            float whole = 0f, run = 0f;
            for (int i = 0; i < path.Length; i += 2) whole += Vector2.Distance(path[i], path[i + 1]);
            for (int i = 0; i < path.Length; i += 2)
            {
                var l = new Line { A = path[i] * 2.05f + Vector2.down * 0.45f, B = path[i + 1] * 2.05f + Vector2.down * 0.45f, From = run / whole * Drawn };
                run += Vector2.Distance(path[i], path[i + 1]);
                l.To = run / whole * Drawn;
                l.T = MeshKit.Child(p, "Line", MeshKit.Box(Vector3.one), ink, Vector3.zero, new Vector3(0f, 0f, Mathf.Atan2(l.B.y - l.A.y, l.B.x - l.A.x) * Mathf.Rad2Deg)).transform;
                l.T.gameObject.SetActive(false);
                e.lines.Add(l);
            }
            e.beam = MeshKit.Child(p, "Scan", MeshKit.Box(new Vector3(5f, 0.05f, 0.05f)), Look.Glow(Scan, 1.2f), Vector3.zero, Vector3.zero).transform;
            e.beam.gameObject.SetActive(false);
            e.Step(0f);
        }

        /// <summary>The drawing as far as it has got; t from when the flake settles, negative for none.</summary>
        void Trace(float t)
        {
            foreach (Line l in lines)
            {
                float u = Mathf.Clamp01((t - l.From) / Mathf.Max(0.01f, l.To - l.From));
                l.T.gameObject.SetActive(u > 0f);
                Vector2 end = Vector2.Lerp(l.A, l.B, u), mid = (l.A + end) * 0.5f;
                l.T.localPosition = new Vector3(mid.x, mid.y, Face);
                l.T.localScale = new Vector3(Vector2.Distance(l.A, end) + 0.06f, 0.075f, 0.05f);
            }
            beam.gameObject.SetActive(t > 0f && t < Drawn);
            beam.localPosition = new Vector3(0f, Mathf.Lerp(1.9f, -1.9f, t / Drawn), Face - 0.02f);
        }

        protected override void Step(float dt)
        {
            Vector3 rest = new Vector3(0.4f, 1.9f, -6.2f);
            float t = Age;
            if (t < Flight)
            {
                float u = t / Flight;
                flake.localPosition = Vector3.Lerp(new Vector3(22f, 14f, 170f), rest, Mathf.Pow(u, 0.75f)) + new Vector3(Mathf.Sin(u * 9f), Mathf.Cos(u * 7f), 0f) * 6f * (1f - u);
                flake.localRotation = Quaternion.Euler(720f * (1f - u), 360f * (1f - u), -7f + 200f * (1f - u));
                return;
            }
            if (!landed) { landed = true; AudioHub.I.Play(Sfx.Hit, 0.9f, 0.45f); AudioHub.I.Play(Sfx.Ping, 0.6f, 0.6f); Juice.I.Shake(0.4f); }
            t -= Flight;
            if (t < Held)
            {
                float strain = 0.3f + 0.5f * t / Held;          // the slipstream is getting under it
                flake.localPosition = rest + new Vector3(0f, -0.12f * t, 0f);
                flake.localRotation = Quaternion.Euler(Mathf.Sin(t * 47f) * 1.4f * strain, Mathf.Sin(t * 39f) * 1.6f * strain, -7f + Mathf.Sin(t * 5f) * 0.6f);
                Trace(t - 0.15f);
                return;
            }
            if (!left) { left = true; Trace(-1f); AudioHub.I.Play(Sfx.WallPass, 0.9f, 1.1f); }      // the light goes out, and it with it
            float o = (t - Held) / Off;
            flake.localPosition = rest + new Vector3(15f * o * o, 9f * o * o, -3f * o);
            flake.localRotation = Quaternion.Euler(0f, 190f * o, -7f - 60f * o);
            if (o > 1.2f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Stage 35's obstacle: five fungal growths out of the wall, their hoods swelling until they jam shut and sagging open
    /// again, each on its own breath. The pattern says how each will be as it reaches the ring: O swollen, o sagged.
    /// </summary>
    public sealed class FungalHoods : Passer
    {
        const float Stand = 1.3f, Small = 0.17f, Big = 0.8f, Emptied = 3.2f;
        static readonly Color Spore = new Color(0.49f, 1f, 0.6f);
        static float puffAt = float.MinValue;

        sealed class Growing { public float At, Phase, Period; public Transform T, Dome; }
        readonly List<Growing> caps = new List<Growing>();
        float round;        // above 0, one sag goes round the five of them in this long
        bool puffed;

        public static void Reset() => puffAt = float.MinValue;
        /// <summary>In so many seconds every hood there is bursts at once.</summary>
        public static void PuffAll(Game g, float after) => puffAt = Time.time + after;
        public static float PuffedFor => puffAt == float.MinValue ? -1f : Time.time - puffAt;

        public static FungalHoods Create(Game g, float angle, float speed, string pattern)
        {
            FungalHoods o = New<FungalHoods>(g, "Fungal Hoods", speed);
            int n = pattern.Length;
            for (int i = 0; i < n; i++)
            {
                // The first in the pattern is on you.
                var c = new Growing { At = angle + i * Tunnel.TwoPi / n, Phase = pattern[i] == 'o' ? 0f : 0.5f, Period = 2.1f + 0.35f * (i * 2 % n) };
                c.T = Growth(o.transform, i, out c.Dome);
                c.T.localRotation = Quaternion.Euler(0f, 0f, c.At * Mathf.Rad2Deg);
                o.caps.Add(c);
            }
            o.Draw(0f);
            return o;
        }

        /// <summary>It halts in the ring for this long, and the sag goes round once every so many seconds: go with it.</summary>
        public FungalHoods Stay(float seconds, float roundIn) { StayFor = seconds; round = roundIn; Left += 0.4f; return this; }

        /// <summary>A stem growing in along -x from far out on +x, and its hood, which is one unit across its half.</summary>
        static Transform Growth(Transform on, int seed, out Transform dome)
        {
            Transform t = new GameObject("Growth").transform;
            t.SetParent(on, false);
            dome = new GameObject("Hood").transform;
            dome.SetParent(t, false);
            dome.localPosition = new Vector3(Stand, 0f, 0f);
            int lobes = 6 + seed % 3;
            Color flesh = seed % 2 == 0 ? new Color(0.74f, 0.64f, 0.6f) : new Color(0.66f, 0.6f, 0.64f), pale = new Color(0.6f, 0.56f, 0.52f);
            var stem = new Sculpt();
            for (int k = 0; k < 4; k++)          // strands wound together, thickening toward the wall
            {
                var p = new Vector3[7]; var r = new float[7];
                for (int i = 0; i < 7; i++)
                {
                    float u = i / 6f, a = k * 1.571f + u * 3.4f + seed, w = 0.05f + 0.05f * u;
                    p[i] = new Vector3(Stand + u * 1.05f, Mathf.Cos(a) * w, 0.07f + Mathf.Sin(a) * w);
                    r[i] = 0.055f + 0.05f * u;
                }
                stem.Tube(p, r, 6);
            }
            Forms.Put(t, "Stem", stem, Skins.Grown(Surface.Hide, pale * 0.42f, 0.4f));
            MeshKit.Child(dome, "Flesh", Forms.Hood(seed + 1, lobes), Skins.Grown(Surface.Hide, flesh * 0.44f, 0.7f, 0.08f), Vector3.zero, Vector3.zero);
            MeshKit.Child(dome, "Veins", Forms.Veins(seed + 1, lobes), Look.Glow(Spore, 0.65f), Vector3.zero, Vector3.zero);
            MeshKit.Child(dome, "Lip", Forms.Lip(seed + 1, lobes, 0.045f), Look.Glow(new Color(1f, 0.24f, 0.06f), 2.2f), Vector3.zero, Vector3.zero);
            return t;
        }

        /// <summary>How swollen, 0 to 1, with t seconds to go.</summary>
        float Swell(Growing c, float t)
        {
            float u = round > 0f ? Tunnel.Delta(0f, (c.At - caps[0].At) + Tunnel.TwoPi * Mathf.Min(0f, t) / round) / Tunnel.TwoPi : 0f;
            float s = round > 0f ? Tunnel.EaseInOut((Mathf.Abs(u) - 0.13f) / 0.1f)
                                 : Tunnel.EaseInOut(0.5f - 1.15f * Mathf.Cos((c.Phase - t / c.Period) * Tunnel.TwoPi));
            float puff = Time.time + (Left - t) - puffAt;
            return puffAt == float.MinValue || puff < 0f || puff > Emptied ? s : s * (1f - Mathf.Clamp01(puff / 0.15f) * Mathf.Clamp01((Emptied - puff) / 0.6f));
        }

        float SizeOf(Growing c, float t) => Mathf.Lerp(Small, Big, Swell(c, t));

        protected override void Draw(float dt)
        {
            foreach (Growing c in caps)
            {
                float s = SizeOf(c, Left), wobble = 1f + 0.05f * Mathf.Sin(Left * 17f + c.At);
                c.Dome.localScale = new Vector3(s, s, Mathf.Min(s, 0.45f) * wobble);
            }
            if (puffed || PuffedFor < 0f || PuffedFor > 0.5f) return;
            puffed = true;
            foreach (Growing c in caps) { Effects.I.Burst(c.Dome.position, Spore, 2.2f, 16, false); Effects.I.Sparkle(c.Dome.position, Spore, 10, 1.6f); }
        }

        protected override bool Hits(Vector2 p, float hull, float depth, float t)
        {
            foreach (Growing c in caps)
                if (Vector2.Distance(p, new Vector2(Mathf.Cos(c.At), Mathf.Sin(c.At)) * Stand) < SizeOf(c, t) + hull) return true;
            return false;
        }

        public override float LaneAt(float angle)
        {
            if (round <= 0f || Left > 1f || Left < -StayFor) return float.NaN;
            return caps[0].At - Tunnel.TwoPi * Mathf.Min(0f, Left - 0.15f) / round;
        }
    }

    /// <summary>
    /// Stage 35's place and its moment: pale fungus as tall as towers, lit from beneath, both sides of the lane. When the
    /// hoods all burst together these do too, and for a few seconds green spores stream upward past you.
    /// </summary>
    public sealed class FungalTowers : StageScene
    {
        const int Count = 18;
        const float Space = 22f;
        static readonly Color Green = new Color(0.3f, 1f, 0.45f);
        readonly Transform[] grown = new Transform[Count], domes = new Transform[Count];
        readonly Vector3[] at = new Vector3[Count];
        readonly float[] tall = new float[Count];
        ParticleSystem spores;
        float due;
        bool puffed;

        public static void Grow(Game g)
        {
            FungalTowers s = Begin<FungalTowers>(g, "Fungal Towers");
            for (int i = 0; i < Count; i++)
            {
                Transform t = s.grown[i] = new GameObject("Tower").transform;
                t.SetParent(s.transform, false);
                float h = s.tall[i] = Random.Range(17f, 31f), w = h * 0.28f, lean = Random.Range(-1f, 1f);
                Color pale = new Color(0.76f, 0.72f, 0.66f), flesh = i % 3 == 0 ? new Color(0.72f, 0.62f, 0.6f) : new Color(0.7f, 0.67f, 0.68f);
                Vector3 Spine(float u) => new Vector3(lean * w * 0.35f * Mathf.Sin(u * 3.1f), h * u, 0.2f * w * Mathf.Sin(u * 5f + i));
                var trunk = new Sculpt();
                for (int k = 0; k < 3; k++)
                {
                    var p = new Vector3[8]; var r = new float[8];
                    for (int j = 0; j < 8; j++)
                    {
                        float u = j / 7f, a = k * 2.094f + u * 4f + i, out_ = w * (0.07f + 0.16f * Mathf.Pow(1f - u, 3f));
                        p[j] = Spine(u) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * out_;
                        r[j] = w * (0.085f + 0.12f * Mathf.Pow(1f - u, 3f));
                    }
                    trunk.Tube(p, r, 7);
                }
                Forms.Put(t, "Trunk", trunk, Skins.Of(Surface.Hide, pale * 0.42f, 7f));
                MeshKit.Child(t, "Root Light", MeshKit.Ico(w * 0.3f, 1, 0.3f, i % 6), Look.Glow(Green, 0.22f), Vector3.up * -w * 0.1f, Vector3.zero).transform.localScale = new Vector3(1.7f, 0.5f, 1.7f);
                for (int k = 0; k < 3; k++)          // the great hood at the top, and lesser ones down one side
                {
                    float u = k == 0 ? 1f : 0.76f - 0.2f * k + 0.05f * (i % 3), size = w * (k == 0 ? 1f : 0.5f - 0.1f * k), a = i * 1.7f + k * 2.4f;
                    Transform dome = new GameObject("Hood").transform;
                    dome.SetParent(t, false);
                    dome.localPosition = Spine(u) + (k == 0 ? Vector3.zero : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * size * 0.75f);
                    if (k == 0) s.domes[i] = dome;
                    int lobes = 6 + (i + k) % 3;
                    MeshKit.Child(dome, "Flesh", Forms.Hood(i + k, lobes, 0.62f), Skins.Of(Surface.Hide, flesh * 0.44f, 7f), Vector3.zero, new Vector3(90f, 0f, 0f), size);
                    MeshKit.Child(dome, "Gills", Forms.Gills(k == 0 ? 26 : 16, 0.14f), Look.Glow(Green, 0.14f), Vector3.zero, Vector3.zero, size);
                    if (k == 0) MeshKit.Child(dome, "Veins", Forms.Veins(i, lobes, 0.62f), Look.Glow(Green, 0.6f), Vector3.zero, new Vector3(90f, 0f, 0f), size);
                }
                s.Set(i, 150f + i / 2 * Space);
            }
            s.spores = Spores(s.transform);
        }

        static ParticleSystem Spores(Transform on)
        {
            var go = new GameObject("Spores");
            go.transform.SetParent(on, false);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true; main.playOnAwake = false; main.maxParticles = 2600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = ps.emission; emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape; shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true; noise.strength = 1.4f; noise.frequency = 0.25f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = Look.Particle(1.5f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        void Set(int i, float z) => at[i] = new Vector3((i % 2 == 0 ? -1f : 1f) * (15f + tall[i] * 0.28f + Random.Range(0f, 13f)), -15f - Random.Range(0f, 5f), z);

        void Spore(Vector3 p, float rise)
        {
            var e = new ParticleSystem.EmitParams { position = p, velocity = new Vector3(Random.Range(-0.8f, 0.8f), rise, -Rail * 0.25f), startColor = Color.Lerp(Green, new Color(0.8f, 1f, 0.7f), Random.value * 0.6f), startSize = Random.Range(0.35f, 0.95f), startLifetime = Random.Range(3f, 4.6f) };
            spores.Emit(e, 1);
        }

        protected override void Step(float dt)
        {
            float puff = FungalHoods.PuffedFor;
            for (int i = 0; i < Count; i++)
            {
                at[i].z -= Rail * dt;
                if (at[i].z < -32f) { if (Ending) { grown[i].gameObject.SetActive(false); continue; } Set(i, at[i].z + Space * Count / 2); }
                grown[i].localPosition = at[i] + Bend(at[i].z);
                float breath = puff > -0.7f && puff < 0f ? 1f + 0.35f * (puff + 0.7f) : puff >= 0f && puff < 1.2f ? Mathf.Lerp(0.62f, 1f, Tunnel.EaseOut(puff / 1.2f)) : 1f + 0.05f * Mathf.Sin(Age * 1.7f + i * 1.3f);
                domes[i].localScale = new Vector3(2f - breath, breath, 2f - breath);
            }
            if (puff < 0f || puff > 5f) return;
            if (!puffed)
            {
                puffed = true;
                AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.5f); AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.4f);
                Juice.I.Shake(0.3f); Juice.I.Flash(new Color(0.4f, 1f, 0.55f), 0.22f);
                for (int i = 0; i < Count; i++) for (int k = 0; k < 40 && at[i].z < 110f; k++) Spore(domes[i].position + Random.insideUnitSphere * tall[i] * 0.25f, Random.Range(3f, 13f));
            }
            for (due += dt * 380f * Mathf.Clamp01((4.2f - puff) * 2f); due > 1f; due--) Spore(new Vector3(Random.Range(-34f, 34f), Random.Range(-20f, 6f), Random.Range(-6f, 75f)), Random.Range(4f, 9f));
        }
    }
}
