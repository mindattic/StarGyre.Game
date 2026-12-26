using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>One beat of a level: a wave, a hazard run, the boss... (RSG-T15). Steps run in order.</summary>
    public abstract class Step
    {
        public abstract IEnumerator Run(Game g);
        /// <summary>Does it send things to dodge? The self-test's -walls flies only these.</summary>
        public virtual bool HasWalls => false;
    }

    public sealed class LevelDef
    {
        public string Name, Subtitle;
        public Theme Theme;
        /// <summary>Runs straight into the next sector: no clear banner, no bonus run (RSG-T58..T60).</summary>
        public bool FlowsOn;
        public readonly List<Step> Steps = new List<Step>();
        public LevelDef Add(Step s) { Steps.Add(s); return this; }
    }

    // ---------------------------------------------------------------- steps

    public sealed class BannerStep : Step
    {
        readonly string title, sub; readonly float seconds;
        public BannerStep(string title, string sub, float seconds = 2.2f) { this.title = title; this.sub = sub; this.seconds = seconds; }
        public override IEnumerator Run(Game g)
        {
            g.ShowBanner(title, sub, seconds);
            yield return g.Wait(seconds * 0.8f);
        }
    }

    public sealed class WaitStep : Step
    {
        readonly float seconds;
        public WaitStep(float s) { seconds = s; }
        public override IEnumerator Run(Game g) { yield return g.Wait(seconds); }
    }

    public sealed class WaveStep : Step
    {
        readonly WaveSpec spec;
        public WaveSpec Spec => spec;
        public WaveStep(WaveSpec spec) { this.spec = spec; Squads.Note(spec); }
        public override IEnumerator Run(Game g) { yield return g.RunWave(spec); }
    }

    /// <summary>The satellite trio (RSG-T16): shoot the glowing centre one for a gun upgrade.</summary>
    public sealed class SatelliteStep : Step
    {
        public override IEnumerator Run(Game g)
        {
            float a = g.Player.Alive ? g.Player.Angle + UnityEngine.Random.Range(-0.6f, 0.6f) : UnityEngine.Random.value * Tunnel.TwoPi;
            g.ShowBanner("", "Shoot the centre satellite to upgrade", 2f);
            g.SpawnSatellite(EnemyKind.Satellite, a - 0.32f, 9f);
            g.SpawnSatellite(EnemyKind.SatelliteCore, a, 9.5f);
            g.SpawnSatellite(EnemyKind.Satellite, a + 0.32f, 9f);
            yield return g.Wait(1.2f);
            float t = 0f;
            while (t < 8f && g.SatellitesAlive > 0 && !g.ConsumeSkip()) { t += Time.deltaTime; yield return null; }
        }
    }

    /// <summary>An asteroid run (RSG-T24).</summary>
    public sealed class AsteroidStep : Step
    {
        readonly float seconds, every, bigChance, speed; readonly bool aimAtPlayer;
        public AsteroidStep(float seconds, float every, float bigChance, float speed, bool aimAtPlayer = true)
        { this.seconds = seconds; this.every = every; this.bigChance = bigChance; this.speed = speed; this.aimAtPlayer = aimAtPlayer; }
        public override IEnumerator Run(Game g)
        {
            float t = 0f, next = 0f;
            while (t < seconds)
            {
                if (g.ConsumeSkip()) yield break;
                t += Time.deltaTime;
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = every * UnityEngine.Random.Range(0.6f, 1.4f);
                    float a = aimAtPlayer && g.Player.Alive && UnityEngine.Random.value < 0.45f
                        ? g.Player.Angle + UnityEngine.Random.Range(-0.3f, 0.3f)
                        : UnityEngine.Random.value * Tunnel.TwoPi;
                    g.SpawnAsteroid(a, UnityEngine.Random.value < bigChance, speed * UnityEngine.Random.Range(0.85f, 1.2f));
                }
                yield return null;
            }
            yield return g.Wait(1.5f);
        }
    }

    /// <summary>
    /// Rock clusters (RSG-T52): a spread of big rocks loosed together across part of the orbit, the rail sectors'
    /// stand-in for a ring-shaped wall. Roll clear to the open side, or shoot a hole through one rock.
    /// </summary>
    public sealed class ClusterStep : Step
    {
        sealed class Cluster { public float Delay, Centre, SpreadDeg, Speed; public int Rocks; public bool AtPlayer; }

        readonly List<Cluster> clusters = new List<Cluster>();

        /// <summary>A cluster centred on the player as it is loosed.</summary>
        public ClusterStep AtPlayer(float delay, float spreadDeg, int rocks, float speed = 30f)
        {
            clusters.Add(new Cluster { Delay = delay, AtPlayer = true, SpreadDeg = spreadDeg, Rocks = rocks, Speed = speed });
            return this;
        }

        /// <summary>A cluster at a fixed clock position: a cavern's roof or floor coming down.</summary>
        public ClusterStep At(float delay, float centre, float spreadDeg, int rocks, float speed = 30f)
        {
            clusters.Add(new Cluster { Delay = delay, Centre = centre, SpreadDeg = spreadDeg, Rocks = rocks, Speed = speed });
            return this;
        }

        public override IEnumerator Run(Game g)
        {
            foreach (Cluster c in clusters)
            {
                yield return g.Wait(c.Delay);
                if (g.ConsumeSkip()) yield break;
                float centre = c.AtPlayer && g.Player.Alive ? g.Player.Angle : c.Centre;
                float spread = c.SpreadDeg * Mathf.Deg2Rad;
                for (int i = 0; i < c.Rocks; i++)
                {
                    float t = c.Rocks == 1 ? 0.5f : i / (c.Rocks - 1f);
                    float a = centre + (t - 0.5f) * spread + UnityEngine.Random.Range(-0.04f, 0.04f);
                    g.SpawnAsteroid(a, true, c.Speed * UnityEngine.Random.Range(0.97f, 1.03f));
                }
            }
            yield return g.Wait(3f);
        }
    }

    /// <summary>A run of crystal asteroids that break apart as they come (RSG-T56).</summary>
    public sealed class CrystalStep : Step
    {
        readonly float seconds, every, bigChance, speed; readonly Color color;
        public CrystalStep(float seconds, float every, float bigChance, float speed, Color color)
        { this.seconds = seconds; this.every = every; this.bigChance = bigChance; this.speed = speed; this.color = color; }
        public override IEnumerator Run(Game g)
        {
            float t = 0f, next = 0f;
            while (t < seconds)
            {
                if (g.ConsumeSkip()) yield break;
                t += Time.deltaTime;
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = every * UnityEngine.Random.Range(0.6f, 1.4f);
                    // Big ones come at you, so their pieces fan out around where you are.
                    float a = g.Player.Alive && UnityEngine.Random.value < 0.55f
                        ? g.Player.Angle + UnityEngine.Random.Range(-0.35f, 0.35f)
                        : UnityEngine.Random.value * Tunnel.TwoPi;
                    int tier = UnityEngine.Random.value < bigChance ? 2 : 1;
                    g.SpawnCrystal(a, Hazard.SpawnZ, tier, speed * UnityEngine.Random.Range(0.9f, 1.15f), 0f, color);
                }
                yield return null;
            }
            yield return g.Wait(2.5f);
        }
    }

    /// <summary>Moves the ocean sector's ride on to its next stage (RSG-T57), then waits a moment.</summary>
    public sealed class OceanCueStep : Step
    {
        readonly OceanPhase phase; readonly float wait;
        public OceanCueStep(OceanPhase phase, float wait = 0f) { this.phase = phase; this.wait = wait; }
        public override IEnumerator Run(Game g)
        {
            if (Railscape.I != null) Railscape.I.SetOceanPhase(phase);
            if (wait > 0f) yield return g.Wait(wait);
        }
    }

    /// <summary>A run of fatty blockages (RSG-T59): the ring filled with fat but for one or two openings to reach.</summary>
    public sealed class BlockageStep : Step
    {
        public override bool HasWalls => true;
        readonly List<(float delay, int gaps, float drift)> items = new List<(float, int, float)>();
        readonly float speed;
        public BlockageStep(float speed = 28f) { this.speed = speed; }

        /// <summary>One blockage after delay seconds, with gaps openings, creeping round at drift radians/s.</summary>
        public BlockageStep Add(float delay, int gaps, float drift) { items.Add((delay, gaps, drift)); return this; }

        public override IEnumerator Run(Game g)
        {
            foreach (var it in items)
            {
                yield return g.Wait(it.delay);
                if (g.ConsumeSkip()) yield break;
                float centre = UnityEngine.Random.value * Tunnel.TwoPi;
                g.AddHazard(Blockage.Create(g.HazardRoot, centre, Mathf.PI, it.gaps, speed, it.drift));
            }
            // Wait for the last one to pass.
            while (true)
            {
                bool any = false;
                foreach (Hazard h in g.HazardsView) if (h is Blockage && h != null && !h.Dead) { any = true; break; }
                if (!any) break;
                yield return null;
            }
            yield return g.Wait(0.6f);
        }
    }

    /// <summary>
    /// The expulsion (RSG-T60): the parasite dead, the eel throws you out. The gut rushes past backwards as you
    /// tumble, then the deep sea, then you burst up through the surface, spin round to face forward and fly on.
    /// The ship is out of your hands (and can't be hurt) until you're back over the water.
    /// </summary>
    public sealed class ExpelStep : Step
    {
        readonly Theme sea;
        public ExpelStep(Theme sea) { this.sea = sea; }

        public override IEnumerator Run(Game g)
        {
            Railscape rail = Railscape.I;
            if (rail == null) yield break;
            g.Shots.ClearEnemyShots();
            g.Player.Controllable = false;
            g.ShowBanner("", "Expelled - open water ahead", 2.2f);
            Juice.I.Shake(0.6f);
            Juice.I.Flash(new Color(1f, 0.85f, 0.7f), 0.6f);
            AudioHub.I.Play(Sfx.Boom, 0.9f, 0.6f);

            // Backwards through the gut, tumbling.
            float t = 0f;
            while (t < 2.6f)
            {
                t += Time.deltaTime;
                rail.SpeedScale = Mathf.Lerp(1f, -4f, Tunnel.EaseOut(t / 0.6f));
                rail.SpinDeg = 360f * Tunnel.EaseInOut(t / 2.6f);
                yield return null;
            }

            // Out through the mouth into the deep (a flash covers the cut), still going backwards.
            Juice.I.Flash(Color.white, 0.9f);
            g.SwitchTheme(sea);   // resets SpeedScale and the spin
            rail.SetOceanPhase(OceanPhase.Under);
            t = 0f;
            while (t < 2f)
            {
                t += Time.deltaTime;
                rail.SpeedScale = -3f;
                rail.SpinDeg = 360f * Tunnel.EaseInOut(t / 2f);
                yield return null;
            }
            Juice.I.ShiftRoll(rail.SpinDeg);
            rail.SpinDeg = 0f;

            // Up through the surface, coming about to face forward again.
            rail.SetOceanPhase(OceanPhase.Surface);
            Juice.I.Shake(0.4f);
            t = 0f;
            while (t < 2.8f)
            {
                t += Time.deltaTime;
                float u = Tunnel.EaseInOut(t / 2.8f);
                rail.SpeedScale = Mathf.Lerp(-3f, 1f, u);
                rail.SpinDeg = 180f * Mathf.Sin(u * Mathf.PI);   // a half roll out and back as you level off
                yield return null;
            }
            rail.SpinDeg = 0f;
            rail.SpeedScale = 1f;
            g.Player.Controllable = true;
            yield return g.Wait(0.5f);
        }
    }

    /// <summary>
    /// The ascent (RSG-T62): the tanker sunk, you rocket up through its black smoke, the sea falling away below,
    /// the air thinning from soot to blue to black, and out into space over the graveyard of the Glass Front war.
    /// The ship is out of your hands (and can't be hurt) for the climb.
    /// </summary>
    public sealed class AscentStep : Step
    {
        readonly Theme space;
        public AscentStep(Theme space) { this.space = space; }

        public override IEnumerator Run(Game g)
        {
            Railscape rail = Railscape.I;
            if (rail == null) yield break;
            g.Shots.ClearEnemyShots();
            g.Player.Controllable = false;
            g.ShowBanner("", "Climb through the smoke", 2.2f);
            AudioHub.I.Play(Sfx.Roll, 1f, 0.5f);
            Color soot = new Color(0.02f, 0.018f, 0.016f);
            rail.OverrideColor = soot;
            rail.OverrideStart = 1f;
            rail.OverrideEnd = 22f;

            // Into the smoke: the sea drops away below as you climb, soot closing in.
            float t = 0f, puff = 0f;
            while (t < 2.2f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 2.2f);
                rail.OverrideWeight = Tunnel.EaseInOut(u);
                rail.Lift = 60f * u * u;
                rail.SpeedScale = Mathf.Lerp(1f, 2.6f, u);
                Juice.I.Shake(0.06f);
                puff -= Time.deltaTime;
                if (puff <= 0f)
                {
                    puff = 0.05f;
                    float a = UnityEngine.Random.value * Tunnel.TwoPi;
                    Effects.I.Burst(new Vector3(Mathf.Cos(a) * UnityEngine.Random.Range(9f, 16f), Mathf.Sin(a) * UnityEngine.Random.Range(9f, 16f), UnityEngine.Random.Range(2f, 30f)),
                                    new Color(0.12f, 0.11f, 0.1f), UnityEngine.Random.Range(2f, 4f), 6, false);
                }
                yield return null;
            }

            // Hidden in the soot, the world below gives way to space.
            g.SwitchTheme(space);
            rail.SpeedScale = 2.6f;
            Color sky = new Color(0.12f, 0.28f, 0.6f);
            t = 0f;
            while (t < 3.4f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 3.4f);
                // Soot thins to high blue sky, then to black.
                rail.OverrideColor = u < 0.45f ? Color.Lerp(soot, sky, u / 0.45f) : Color.Lerp(sky, space.Background, (u - 0.45f) / 0.55f);
                rail.OverrideEnd = Mathf.Lerp(22f, 160f, u);
                rail.OverrideWeight = 1f - Tunnel.EaseInOut(Mathf.Clamp01((u - 0.55f) / 0.45f));
                rail.SpeedScale = Mathf.Lerp(2.6f, 1f, u);
                yield return null;
            }
            rail.OverrideWeight = 0f;
            rail.SpeedScale = 1f;
            g.Player.Controllable = true;
            g.ShowBanner("", "The graveyard of the Glass Front", 2.4f);
            yield return g.Wait(1f);
        }
    }

    /// <summary>The endless worm's dives (RSG-T65): runs until its time is up and its last dive has passed.</summary>
    public sealed class WormStep : Step
    {
        readonly float seconds; readonly int difficulty;
        public WormStep(float seconds, int difficulty) { this.seconds = seconds; this.difficulty = difficulty; }

        public override IEnumerator Run(Game g)
        {
            g.AddHazard(SpaceWorm.Create(g.HazardRoot, seconds, difficulty));
            yield return null;
            while (true)
            {
                if (g.ConsumeSkip()) { foreach (Hazard h in g.HazardsView) if (h is SpaceWorm && h != null && !h.Dead) h.Remove(); break; }
                bool any = false;
                foreach (Hazard h in g.HazardsView) if (h is SpaceWorm && h != null && !h.Dead) { any = true; break; }
                if (!any) break;
                yield return null;
            }
            yield return g.Wait(0.8f);
        }
    }

    /// <summary>
    /// Any hazard on a schedule (RSG-T70..T74): each entry waits its delay, then makes its hazard; the step ends
    /// once every hazard it made has passed. The planet and station sectors build their own obstacles with it.
    /// </summary>
    public sealed class HazardStep : Step
    {
        public override bool HasWalls => true;
        readonly List<(float delay, Func<Game, Hazard> make)> items = new List<(float, Func<Game, Hazard>)>();
        readonly List<Hazard> made = new List<Hazard>();

        public HazardStep Add(float delay, Func<Game, Hazard> make) { items.Add((delay, make)); return this; }

        public override IEnumerator Run(Game g)
        {
            made.Clear();
            foreach (var it in items)
            {
                yield return g.Wait(it.delay);
                if (g.ConsumeSkip()) yield break;
                Hazard h = it.make(g);
                if (h == null) continue;
                g.AddHazard(h);
                made.Add(h);
            }
            while (true)
            {
                bool any = false;
                foreach (Hazard h in made) if (h != null && !h.Dead) { any = true; break; }
                if (!any || g.ConsumeSkip()) break;
                yield return null;
            }
            yield return g.Wait(0.6f);
        }
    }

    /// <summary>Wreckage jams with one narrow way through (RSG-T63).</summary>
    public sealed class WreckageStep : Step
    {
        public override bool HasWalls => true;
        readonly List<(float delay, float gapDeg, float drift, bool scissor)> items = new List<(float, float, float, bool)>();
        readonly float speed;
        public WreckageStep(float speed = 26f) { this.speed = speed; }

        public WreckageStep Add(float delay, float gapHalfDeg, float drift = 0f, bool scissor = false)
        { items.Add((delay, gapHalfDeg, drift, scissor)); return this; }

        public override IEnumerator Run(Game g)
        {
            foreach (var it in items)
            {
                yield return g.Wait(it.delay);
                if (g.ConsumeSkip()) yield break;
                // The way through is somewhere you have to travel to, never right where you sit.
                float from = g.Player.Alive ? g.Player.Angle : 0f;
                float gap = from + (UnityEngine.Random.value < 0.5f ? -1f : 1f) * UnityEngine.Random.Range(0.9f, 2.4f);
                g.AddHazard(Wreckage.Create(g.HazardRoot, gap, it.gapDeg, speed, it.drift, it.scissor));
            }
            while (true)
            {
                bool any = false;
                foreach (Hazard h in g.HazardsView) if (h is Wreckage && h != null && !h.Dead) { any = true; break; }
                if (!any) break;
                yield return null;
            }
            yield return g.Wait(0.6f);
        }
    }

    /// <summary>A sequence of walls (RSG-T24 half-ring barriers, RSG-T25 bulkheads).</summary>
    public sealed class WallStep : Step
    {
        public override bool HasWalls => true;
        public sealed class Wall
        {
            public float Delay;
            public float Centre;            // solid-part centre (radians), unless AtPlayer
            public bool AtPlayer;           // centre the solid part on the player when it spawns
            public float HalfStart, HalfEnd;
            public float Speed = 34f;
            public float Rot;
        }

        readonly List<Wall> walls = new List<Wall>();
        readonly Color color;
        public WallStep(Color color) { this.color = color; }

        /// <summary>A 180-degree barrier centred on the player: roll across to the open half.</summary>
        public WallStep Barrier(float delay, float speed = 34f, float rot = 0f)
        {
            walls.Add(new Wall { Delay = delay, AtPlayer = true, HalfStart = Mathf.PI * 0.5f, HalfEnd = Mathf.PI * 0.5f, Speed = speed, Rot = rot });
            return this;
        }

        /// <summary>A bulkhead with a window at clock position windowAngle that closes from windowStart to windowEnd (half-widths, degrees).</summary>
        public WallStep Bulkhead(float delay, float windowAngle, float windowStartDeg, float windowEndDeg, float speed = 30f, float rot = 0f)
        {
            float ws = windowStartDeg * Mathf.Deg2Rad, we = windowEndDeg * Mathf.Deg2Rad;
            walls.Add(new Wall { Delay = delay, Centre = windowAngle + Mathf.PI, HalfStart = Mathf.PI - ws, HalfEnd = Mathf.PI - we, Speed = speed, Rot = rot });
            return this;
        }

        public override IEnumerator Run(Game g)
        {
            // The first barrier comes at you; each one after it closes the side the last left open (RSG-T88). Aimed at
            // you every time, two or three in flight together all shared one gap, and one move cleared the lot.
            float last = float.NaN;
            foreach (Wall w in walls)
            {
                yield return g.Wait(w.Delay);
                if (g.ConsumeSkip()) yield break;
                float centre = w.Centre;
                if (w.AtPlayer)
                {
                    centre = float.IsNaN(last) ? (g.Player.Alive ? g.Player.Angle : 0f) : Tunnel.Wrap(last + Mathf.PI + UnityEngine.Random.Range(-0.6f, 0.6f));
                    last = centre;
                }
                g.SpawnWall(centre, w.HalfStart, w.HalfEnd, w.Speed, w.Rot, color);
            }
            while (g.WallsAlive > 0) yield return null;
            yield return g.Wait(0.8f);
        }
    }

    /// <summary>
    /// Several steps at once (RSG-T79): a hazard run with a wave flying through it, so a sector can teach its hazard
    /// alone and then mix it with enemies. Ends once every one of them has. The steps are driven here, a frame at a
    /// time, like Unity runs nested coroutines - not started as coroutines of their own - so stopping the campaign
    /// stops them too.
    /// </summary>
    public sealed class TogetherStep : Step
    {
        readonly Step[] steps;
        public TogetherStep(params Step[] steps) { this.steps = steps; }
        public override bool HasWalls => Array.Exists(steps, s => s.HasWalls);

        public override IEnumerator Run(Game g)
        {
            var running = new List<Stack<IEnumerator>>();
            foreach (Step s in steps)
            {
                var stack = new Stack<IEnumerator>();
                stack.Push(s.Run(g));
                running.Add(stack);
            }
            while (true)
            {
                bool any = false;
                foreach (Stack<IEnumerator> stack in running) if (Advance(stack)) any = true;
                if (!any) yield break;
                yield return null;
            }
        }

        /// <summary>One frame of a step: a yielded IEnumerator runs nested, starting at once. False once it is done.</summary>
        static bool Advance(Stack<IEnumerator> stack)
        {
            while (stack.Count > 0)
            {
                IEnumerator top = stack.Peek();
                if (!top.MoveNext()) { stack.Pop(); continue; }
                if (top.Current is IEnumerator inner) { stack.Push(inner); continue; }
                return true;
            }
            return false;
        }
    }

    public sealed class BossStep : Step
    {
        readonly Func<Boss> make;
        public BossStep(Func<Boss> make) { this.make = make; }
        public Func<Boss> Make => make;
        public override IEnumerator Run(Game g) { yield return g.RunBoss(make); }
    }

    // ---------------------------------------------------------------- the three levels (RSG-T23, RSG-T24, RSG-T25)

    public static partial class Levels
    {
        /// <summary>Every stage of the campaign script; index i is stage i + 1, built or not (RSG-T120).</summary>
        public const int Count = 100;

        // Clock positions on the ring, in radians.
        const float Three = 0f, Twelve = Mathf.PI * 0.5f, Nine = Mathf.PI, Six = -Mathf.PI * 0.5f;

        // Five stages to a file, in order.
        static readonly Func<int, LevelDef>[] Acts =
        {
            Act01A.Stage, Act01B.Stage, Act02A.Stage, Act02B.Stage, Act03A.Stage,
            Act03B.Stage, Act04A.Stage, Act04B.Stage, Act05A.Stage, Act05B.Stage,
            Act06A.Stage, Act06B.Stage, Act07A.Stage, Act07B.Stage, Act08A.Stage,
            Act08B.Stage, Act09A.Stage, Act09B.Stage, Act10A.Stage, Act10B.Stage
        };
        static readonly bool?[] built = new bool?[Count];

        /// <summary>
        /// The stage at an index (its campaign number less one), or null while it isn't built: from its act's file, or else
        /// the hand-made sector it was before the campaign, with the boss now registered for it if there is a new one.
        /// </summary>
        public static LevelDef Get(int index)
        {
            if (index < 0 || index >= Count) return null;
            int number = index + 1;
            Squads.Begin();
            LevelDef l = Acts[index / 5](number);
            if (l != null) { Squads.Fit(number); Biomes.Settle(l.Theme, number); Outcrops.Between(l, number); return l; }
            l = Sector(Campaign.StageAt(number)?.existing ?? 0);
            if (l == null) return null;
            Squads.Fit(number);
            for (int i = 0; i < l.Steps.Count; i++)
                if (l.Steps[i] is BossStep) l.Steps[i] = new BossStep(BossCatalog.For(number));
            Biomes.Settle(l.Theme, number);
            Outcrops.Between(l, number);       // (RSG-T186)
            return l;
        }

        public static bool Built(int index) => index >= 0 && index < Count && (built[index] ??= Get(index) != null);

        /// <summary>The first built stage at or after an index, or -1 past the last.</summary>
        public static int Next(int index)
        {
            for (int i = Mathf.Max(0, index); i < Count; i++) if (Built(i)) return i;
            return -1;
        }

        /// <summary>The stage flown after this one, or -1 after the last. The one place that knows the order (RSG-T295).</summary>
        public static int After(int index) => Next(index + 1);

        public static int BuiltCount
        {
            get { int n = 0; for (int i = 0; i < Count; i++) if (Built(i)) n++; return n; }
        }

        /// <summary>One of the twenty sectors made before the campaign, by its old number (the script's "existing"), or null.</summary>
        public static LevelDef Sector(int sector)
        {
            switch (sector)
            {
                case 1: return OuterRelay();
                case 2: return ShardDrift();
                case 3: return FurnaceGate();
                case 4: return GlassFront();
                case 5: return Tidefall();
                case 6: return LongGut();
                case 7: return RigField();
                case 8: return Graveyard();
                case 9: return Nebula();
                case 10: return DeepHollow();
                case 11: return Frostfall();
                case 12: return Caldera();
                case 13: return Verdance();
                case 14: return BlackLab();
                case 15: return IronCitadel();
                case 16: return Cogworks();
                case 17: return NeonMile();
                case 18: return Stormwall();
                case 19: return PrismHalls();
                case 20: return EventHorizon();
                default: return null;
            }
        }

        /// <summary>Stage 1: open space. Teaches orbiting, shooting and the roll; ends at the Relay Warden.</summary>
        static LevelDef OuterRelay()
        {
            var l = new LevelDef
            {
                Name = "OUTER RELAY",
                Subtitle = "Stage 1",
                Theme = new Theme
                {
                    Background = new Color(0.01f, 0.015f, 0.04f), Fog = new Color(0.02f, 0.03f, 0.08f),
                    Tunnel = new Color(0.2f, 0.45f, 1f), Stars = new Color(0.7f, 0.85f, 1f), Accent = new Color(0.3f, 1f, 0.95f),
                    StarSpeed = 55f, TunnelSpeed = 20f, Music = 0,
                    Scenery = Scenery.Asteroids, Rock = new Color(0.34f, 0.37f, 0.5f), RailSpeed = 28f, RailBend = 0.8f, FogStart = 45f, FogEnd = 175f   // RSG-T103
                }
            };
            l.Add(new BannerStep("STAGE 1", "OUTER RELAY", 2.6f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DDDDDDDDDDDD", Streams = 2, SpinTurns = 1.0f, DiveEvery = 3.4f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DDWWDDWWDDWWDDWW", Streams = 2, SpinTurns = 1.3f, DiveEvery = 2.8f, TimeLimit = 24f }));
            l.Add(new SatelliteStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "GDDGDDGDDGDDGDDG", Streams = 2, SpinTurns = -1.2f, DiveEvery = 2.5f, FireEvery = 3.0f, TimeLimit = 24f }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "WWGWWGWWGWWGWWGWWG", Streams = 3, SpinTurns = 1.5f, TwoRings = true, DiveEvery = 2.1f, FireEvery = 2.7f, TimeLimit = 26f }));
            l.Add(new BannerStep("", "Barrel roll: {roll} - across the tunnel", 2.6f));
            l.Add(new WallStep(new Color(0.35f, 0.45f, 0.65f)).Barrier(0.5f, 30f).Barrier(2.6f, 32f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BDDDBDDDBDDDBDDD", Streams = 4, SpinTurns = -1.1f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.6f, TimeLimit = 26f }));
            l.Add(new BossStep(() => new GameObject("Relay Warden").AddComponent<RelayWarden>()));
            return l;
        }

        /// <summary>Stage 3: an asteroid drift with half-ring barriers you must roll across; ends at the Hollow Maw.</summary>
        static LevelDef ShardDrift()
        {
            Color rock = new Color(0.45f, 0.38f, 0.34f);
            var l = new LevelDef
            {
                Name = "SHARD DRIFT",
                Subtitle = "Stage 3",
                Theme = new Theme
                {
                    Background = new Color(0.025f, 0.02f, 0.02f), Fog = new Color(0.06f, 0.045f, 0.035f),
                    Tunnel = new Color(0.55f, 0.35f, 0.2f), Stars = new Color(1f, 0.85f, 0.65f), Accent = new Color(0.5f, 1f, 0.45f),
                    StarSpeed = 48f, TunnelSpeed = 18f, Music = 1,
                    Scenery = Scenery.AsteroidCanyon, Rock = new Color(0.5f, 0.37f, 0.28f), RailSpeed = 30f, RailBend = 0.85f, RailSwoop = 0.3f, FogStart = 35f, FogEnd = 150f   // RSG-T103
                }
            };
            l.Add(new BannerStep("STAGE 3", "SHARD DRIFT", 2.6f));
            l.Add(new AsteroidStep(9f, 0.55f, 0.15f, 30f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DWDWDWDWDWDWDWDW", Streams = 2, SpinTurns = 1.4f, DiveEvery = 2.4f, FireEvery = 2.8f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "The drift closes - roll to the open side", 2.2f));
            l.Add(new WallStep(rock).Barrier(0.4f, 32f).Barrier(2.4f, 32f).Barrier(2.2f, 33f).Barrier(2f, 34f));
            l.Add(new SatelliteStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "GGWWGGWWGGWWGGWW", Streams = 2, SpinTurns = -1.5f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.4f, TimeLimit = 26f }));
            l.Add(new AsteroidStep(10f, 0.42f, 0.3f, 34f));
            l.Add(new WallStep(rock).Barrier(0.2f, 36f).Barrier(1.8f, 36f, 0.25f).Barrier(1.7f, 37f, -0.25f).Barrier(1.6f, 38f).Barrier(1.6f, 38f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BWWBWWBWWBWWBWWBWW", Streams = 3, SpinTurns = 1.2f, TwoRings = true, DiveEvery = 1.8f, FireEvery = 2.3f, FireWhileEntering = true, TimeLimit = 28f }));
            l.Add(new BossStep(() => new GameObject("Hollow Maw").AddComponent<HollowMaw>()));
            return l;
        }

        /// <summary>Stage 10: closing bulkheads with moving windows (3 o'clock, then 9, then 12); ends at the Gate Engine.</summary>
        static LevelDef FurnaceGate()
        {
            Color metal = new Color(0.55f, 0.3f, 0.15f);
            var l = new LevelDef
            {
                Name = "FURNACE GATE",
                Subtitle = "Stage 10",
                Theme = new Theme
                {
                    Background = new Color(0.04f, 0.012f, 0.008f), Fog = new Color(0.1f, 0.035f, 0.015f),
                    Tunnel = new Color(1f, 0.4f, 0.12f), Stars = new Color(1f, 0.7f, 0.4f), Accent = new Color(1f, 0.75f, 0.3f),
                    StarSpeed = 70f, TunnelSpeed = 28f, Music = 2,
                    Scenery = Scenery.Canyon, Rock = new Color(0.5f, 0.24f, 0.15f), RailSpeed = 36f, RailBend = 0.75f, RailSwoop = 0.3f, FogStart = 30f, FogEnd = 150f   // RSG-T103
                }
            };
            l.Add(new BannerStep("STAGE 10", "FURNACE GATE", 2.6f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GWGWGWGWGWGWGWGW", Streams = 2, SpinTurns = 1.6f, DiveEvery = 2.2f, FireEvery = 2.3f, ShotSpeed = 17f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "Bulkheads - make the window", 2f));
            l.Add(new WallStep(metal).Bulkhead(0.4f, Three, 70f, 32f, 28f).Bulkhead(2.4f, Nine, 70f, 32f, 30f).Bulkhead(2.4f, Twelve, 70f, 30f, 30f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BDDBDDBDDBDDBDDB", Streams = 4, SpinTurns = -1.3f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.2f, ShotSpeed = 17f, FireWhileEntering = true, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new WallStep(metal).Bulkhead(0.4f, Six, 65f, 28f, 32f, 0.5f).Bulkhead(2.2f, Three, 65f, 28f, 32f, -0.6f)
                                     .Bulkhead(1.8f, Nine, 60f, 26f, 34f, 0.8f).Bulkhead(1.8f, Twelve, 60f, 26f, 34f, -0.8f));
            l.Add(new BannerStep("", "Blast doors - time the gap", 2f));
            l.Add(new HazardStep()
                .Add(0.3f, g => BarGate.Door(g.HazardRoot, 2, 26f, 0.4f, new Color(1f, 0.6f, 0.2f)))
                .Add(2.6f, g => BarGate.Door(g.HazardRoot, 2, 27f, -0.6f, new Color(1f, 0.6f, 0.2f)))
                .Add(2.5f, g => BarGate.Door(g.HazardRoot, 3, 27f, 0.5f, new Color(1f, 0.6f, 0.2f))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "WWWWGGGGBBBBWWWWGGGG", Streams = 4, SpinTurns = 1.8f, TwoRings = true, DiveEvery = 1.7f, FireEvery = 2.0f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new BossStep(BossCatalog.For(10)));
            return l;
        }

        // ---------------------------------------------------------------- the rail sectors (RSG-T52)
        // No rings and no ring-shaped walls: each flies a bending rail through dust and rock (Railscape), and its
        // obstacles are rocks - single ones, runs, and clusters you roll clear of.
        //
        // RSG-T79: each rail sector has its own character - one signature mechanic it teaches alone, then flies
        // enemies through (TogetherStep), then pushes to a climax - on one arc: a calm opener, the hazard taught
        // alone, the hazard with enemies, a breather (satellites and a gold run), the climax, WARNING, the boss.
        // Each sector's climax wave is a touch harder than the last: dives from 1.9s down to 1.45s, fire from
        // 2.3s down to 1.8s, shots from 16 up to 19.5. Waves flown through a hazard don't shoot and dive slowly,
        // so there is always a readable way through.

        static float Rnd => UnityEngine.Random.value * Tunnel.TwoPi;
        static float Away(Game g, float min, float max)
            => (g.Player.Alive ? g.Player.Angle : 0f) + (UnityEngine.Random.value < 0.5f ? -1f : 1f) * UnityEngine.Random.Range(min, max);

        /// <summary>
        /// The breather (RSG-T79): a harmless string of gold stars spiralling past, like the bonus run's - they never
        /// dive or shoot, just fly their path and leave. Free points between the hazard and the climax.
        /// </summary>
        public static void GoldRun(LevelDef l, string line, float spin, int count = 12)
        {
            l.Add(new BannerStep("", line, 1.8f));
            l.Add(new WaveStep(new WaveSpec
            {
                Pattern = new string('*', count), Streams = 2, SpinTurns = spin, EnterTime = 3.4f, SwoopZ = 3.5f,
                DiveEvery = 99f, FireEvery = 99f, TimeLimit = 7f
            }));
        }

        /// <summary>
        /// Stage 11 (RSG-T56): a roller-coaster rail through a field of crystal asteroids that break apart as they
        /// come, while two rival empires fight a battle all around you; ends at the Relay Warden.
        /// RSG-T79 - the crystal coaster: the widest, swoopiest ride, sparse crystals taught alone, then weavers
        /// through them, then a shard storm.
        /// </summary>
        static LevelDef GlassFront()
        {
            Color glass = new Color(0.7f, 0.5f, 1f);
            var l = new LevelDef
            {
                Name = "GLASS FRONT",
                Subtitle = "Stage 11",
                Theme = new Theme
                {
                    Background = new Color(0.015f, 0.01f, 0.04f), Fog = new Color(0.04f, 0.025f, 0.08f),
                    Tunnel = new Color(0.6f, 0.45f, 1f), Stars = new Color(0.8f, 0.75f, 1f), Accent = new Color(0.4f, 0.9f, 1f),
                    StarSpeed = 40f, TunnelSpeed = 0f, Music = 0,
                    Scenery = Scenery.Battle, OrbitGuide = false,
                    Rock = new Color(0.65f, 0.45f, 0.95f), Dust = new Color(0.75f, 0.7f, 0.95f),
                    RailSpeed = 34f, RailBend = 1.1f, RailSwoop = 1f, FogStart = 50f, FogEnd = 170f
                }
            };
            l.Add(new BannerStep("STAGE 11", "GLASS FRONT", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new BannerStep("", "Two fleets exchanging fire - fly through", 2.4f));
            // Calm opener: drones and weavers, nobody shooting yet.
            l.Add(new WaveStep(new WaveSpec { Pattern = "DDDDWWWWDDDDWWWW", Streams = 2, SpinTurns = 1.2f, DiveEvery = 2.8f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "The crystals break apart - steer through the pieces", 2.2f));
            l.Add(new CrystalStep(10f, 1.0f, 0.5f, 26f, glass));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DGDWDGDWDGDWDGDW", Streams = 2, SpinTurns = -1.4f, DiveEvery = 2.4f, FireEvery = 2.6f, TimeLimit = 24f }));
            // Weavers swooping through a thin crystal run.
            l.Add(new TogetherStep(
                new CrystalStep(12f, 1.2f, 0.4f, 27f, glass),
                new WaveStep(new WaveSpec { Pattern = "WWWWWWWWWWWW", Streams = 3, SpinTurns = 1.6f, DiveEvery = 2.6f, FireEvery = 99f, TimeLimit = 22f })));
            // The solid part of the battle (RSG-T163): what the fleets have lost comes down the lane, and none of it breaks.
            ObstacleLook hull = ObstacleLook.Of(11), plate = ObstacleLook.Of(11, Skin.Slab);
            l.Add(new BannerStep("", "Wreckage ahead - solid hull, go round it", 2.2f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Obstacles.Span(g.HazardRoot, hull, 32f, g.Player.Angle + Mathf.PI * 0.5f, 0.85f, 0.14f))
                .Add(2.2f, g => Obstacles.Block(g.HazardRoot, plate, 32f, g.Player.Angle, 62f))
                .Add(2.2f, g => Obstacles.Crossed(g.HazardRoot, hull, 33f, g.Player.Angle, 0.8f, 0.07f, 0.35f))
                .Add(2.4f, g => Obstacles.Block(g.HazardRoot, plate, 34f, g.Player.Angle, 90f, 0.25f))
                .Add(2.6f, g => Obstacles.Wheel(g.HazardRoot, hull, 33f, 6, g.Player.Angle, 0.4f, 2, 3)));
            l.Add(new SatelliteStep());
            GoldRun(l, "Gold drifting through the battle - free points", 1.4f);
            l.Add(new BannerStep("", "Shard storm - keep moving", 1.6f));
            l.Add(new CrystalStep(14f, 0.6f, 0.8f, 31f, glass));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BDDDBDDDBDDDBDDDBDDD", Streams = 4, SpinTurns = 1.2f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.3f, ShotSpeed = 16f, FireWhileEntering = true, TimeLimit = 28f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Hask flagship ahead - mirror armour", 2.4f));
            l.Add(new BossStep(BossCatalog.For(11)));
            return l;
        }

        /// <summary>
        /// Stage 27 (RSG-T57): down to an ocean planet - the descent, skimming the sea, a plunge into a tube, then
        /// on under the water fighting alien whales and angler fish; ends at the Giant Mouth, which swallows you
        /// (RSG-T58) and runs straight into sector 6.
        /// RSG-T79 - three movements, sky, sea and deep, each with its own foes; under water the anglers' lantern
        /// shots come slow but thick, among coral shards.
        /// </summary>
        static LevelDef Tidefall()
        {
            Color coral = new Color(1f, 0.45f, 0.6f);
            var l = new LevelDef { Name = "TIDEFALL", Subtitle = "Stage 27", Theme = TidefallTheme(), FlowsOn = true };
            l.Add(new OceanCueStep(OceanPhase.Descent));
            l.Add(new BannerStep("STAGE 27", "TIDEFALL", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            // The sky: weavers only, then gunners join.
            l.Add(new WaveStep(new WaveSpec { Pattern = "WWWWWWWWWWWWWWWW", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.6f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "WGWGWGWGWGWG", Streams = 2, SpinTurns = -1.6f, DiveEvery = 2.2f, FireEvery = 2.4f, ShotSpeed = 16f, TimeLimit = 22f }));
            // The sea: low and fast, strafing gunners.
            l.Add(new OceanCueStep(OceanPhase.Skim));
            l.Add(new BannerStep("", "Descending to the sea", 2f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DDGGDDGGDDGGDDGG", Streams = 3, SpinTurns = -1.4f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.3f, ShotSpeed = 16f, TimeLimit = 26f }));
            // Sea stacks and arches (RSG-T163): solid rock, standing in the way.
            ObstacleLook stack = ObstacleLook.Of(27, Skin.Stone);
            l.Add(new BannerStep("", "Sea stacks - solid rock, thread the arches", 2.2f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Obstacles.Block(g.HazardRoot, stack, 33f, g.Player.Angle, 48f))
                .Add(2.0f, g => Obstacles.Gate(g.HazardRoot, stack, 33f, g.Player.Angle + 1.3f, 42f))
                .Add(2.6f, g => Obstacles.Columns(g.HazardRoot, stack, 34f, 0.2f, 0.7f, 0.5f, 0.24f, g.Player.Angle - 0.7f, g.Player.Angle, g.Player.Angle + 0.7f))
                .Add(2.4f, g => Obstacles.Gate(g.HazardRoot, stack, 34f, g.Player.Angle - 1.6f, 40f)));
            l.Add(new SatelliteStep());
            GoldRun(l, "Clear water - free points", -1.5f);
            l.Add(new BannerStep("", "Powered ring - line up with its lights, ROLL on the fourth", 2.6f));
            l.Add(new HazardStep().Add(0f, g => LifeRing.Create(g, 1)));   // an extra ship (RSG-T97)
            l.Add(new WaveStep(new WaveSpec { Pattern = "BWWBWWBWWBWWBWWB", Streams = 3, SpinTurns = 1.3f, TwoRings = true, DiveEvery = 1.95f, FireEvery = 2.2f, ShotSpeed = 16f, TimeLimit = 26f }));
            // The deep.
            l.Add(new BannerStep("", "Diving", 1.6f));
            l.Add(new OceanCueStep(OceanPhase.Plunge, 3.5f));
            l.Add(new BannerStep("", "Coral shards - break them or slip between", 2f));
            l.Add(new CrystalStep(8f, 0.9f, 0.5f, 24f, coral));
            l.Add(new WaveStep(new WaveSpec { Pattern = "AAHAAHAAHAAH", Streams = 3, SpinTurns = -1.4f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.0f, ShotSpeed = 13f, TimeLimit = 26f }));
            l.Add(new TogetherStep(
                new CrystalStep(10f, 0.9f, 0.5f, 25f, coral),
                new WaveStep(new WaveSpec { Pattern = "AAAAAAAA", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.8f, FireEvery = 2.6f, ShotSpeed = 12f, TimeLimit = 20f })));
            l.Add(new WaveStep(new WaveSpec { Pattern = "HHAAAAHHAAAAHHAAAA", Streams = 4, SpinTurns = 1.6f, TwoRings = true, DiveEvery = 1.85f, FireEvery = 1.9f, ShotSpeed = 14f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Large contact rising from the deep", 2.4f));
            l.Add(new BossStep(() => new GameObject("Giant Mouth").AddComponent<GiantMouth>()));
            return l;
        }

        static Theme TidefallTheme() => new Theme
        {
            Background = new Color(0.01f, 0.015f, 0.04f), Fog = new Color(0.03f, 0.05f, 0.1f),
            Tunnel = new Color(0.3f, 0.7f, 1f), Stars = new Color(0.8f, 0.9f, 1f), Accent = new Color(0.35f, 1f, 0.85f),
            StarSpeed = 45f, TunnelSpeed = 0f, Music = 1,
            Scenery = Scenery.Ocean, OrbitGuide = false,
            Rock = new Color(0.3f, 0.35f, 0.4f), Dust = new Color(0.85f, 0.95f, 1f),
            RailSpeed = 32f, RailBend = 0.6f, RailSwoop = 0.45f, FogStart = 60f, FogEnd = 300f   // RSG-T79: a little more swell
        };

        /// <summary>
        /// Stage 28 (RSG-T59, RSG-T60): inside the sea eel that swallowed you - germs, bugs and leeches, fatty
        /// blockages to steer through, and at the back the leg parasite. Beating it gets you thrown out backwards,
        /// all the way up out of the sea.
        /// RSG-T79 - the squeeze: a slow, heaving ride where the fat starts still with two ways through, then creeps,
        /// then germs swarm through it, and at the end the gut clenches - one-gap blockages creeping both ways.
        /// </summary>
        static LevelDef LongGut()
        {
            Theme gut = new Theme
            {
                Background = new Color(0.05f, 0.01f, 0.012f), Fog = new Color(0.12f, 0.025f, 0.03f),
                Tunnel = new Color(1f, 0.4f, 0.45f), Stars = new Color(1f, 0.7f, 0.7f), Accent = new Color(1f, 0.95f, 0.5f),
                StarSpeed = 0f, TunnelSpeed = 0f, Music = 2,
                Scenery = Scenery.Gut, OrbitGuide = false,
                Rock = new Color(0.6f, 0.25f, 0.28f), Dust = new Color(1f, 0.85f, 0.7f),
                RailSpeed = 24f, RailBend = 0.45f, RailSwoop = 0.3f, FogStart = 18f, FogEnd = 95f
            };
            var l = new LevelDef { Name = "LONG GUT", Subtitle = "Stage 28", Theme = gut, FlowsOn = true };
            l.Add(new BannerStep("STAGE 28", "LONG GUT", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new WaveStep(new WaveSpec { Pattern = "EEEEEEEEEEEEEEEE", Streams = 2, SpinTurns = 1.4f, DiveEvery = 2.4f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "Blockages ahead - find the gap", 2.2f));
            l.Add(new BlockageStep(26f).Add(0.3f, 2, 0f).Add(2.8f, 1, 0f).Add(2.6f, 1, 0.25f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "UEUEUEUEUEUEUEUE", Streams = 3, SpinTurns = -1.5f, TwoRings = true, DiveEvery = 2.1f, FireEvery = 2.4f, TimeLimit = 26f }));
            // Germs swarming through the fat.
            l.Add(new TogetherStep(
                new BlockageStep(26f).Add(0.5f, 2, 0.3f).Add(3.2f, 2, -0.3f).Add(3.2f, 1, 0f),
                new WaveStep(new WaveSpec { Pattern = "EEEEEEEEEEEE", Streams = 3, SpinTurns = 1.6f, DiveEvery = 2.5f, FireEvery = 99f, TimeLimit = 20f })));
            l.Add(new SatelliteStep());
            GoldRun(l, "Swallowed wreckage - free points", -1.3f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "LUULUULUULUULUUL", Streams = 4, SpinTurns = 1.6f, TwoRings = true, DiveEvery = 1.8f, FireEvery = 2.15f, ShotSpeed = 16.5f, FireWhileEntering = true, TimeLimit = 28f }));
            l.Add(new BannerStep("", "The gut clenches - keep moving", 2f));
            l.Add(new BlockageStep(28f).Add(0.2f, 1, 0.4f).Add(1.9f, 2, -0.45f).Add(1.9f, 1, 0.5f).Add(1.7f, 2, -0.5f).Add(1.7f, 1, 0.55f));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Something crawls along the walls", 2.4f));
            l.Add(new BossStep(() => new GameObject("Leg Parasite").AddComponent<LegParasite>()));
            l.Add(new ExpelStep(TidefallTheme()));
            return l;
        }

        /// <summary>
        /// Stage 29 (RSG-T61, RSG-T62): back over the sea, into a vast field of oil platforms and its construction
        /// crews; ends at the burning oil tanker, then the climb up through its smoke into space.
        /// RSG-T79 - shift work: no hazards, all formation-craft. Pincer crews rush and dive but never shoot, crane
        /// crews hang back and snipe; then they mix, the claws join, and at the end two crews work at once.
        /// </summary>
        static LevelDef RigField()
        {
            var l = new LevelDef
            {
                FlowsOn = true,
                Name = "RIG FIELD",
                Subtitle = "Stage 29",
                Theme = new Theme
                {
                    Background = new Color(0.05f, 0.04f, 0.06f), Fog = new Color(0.25f, 0.16f, 0.12f),
                    Tunnel = new Color(1f, 0.75f, 0.2f), Stars = new Color(1f, 0.85f, 0.6f), Accent = new Color(1f, 0.8f, 0.15f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 2,
                    Scenery = Scenery.Rig, OrbitGuide = false,
                    Rock = new Color(0.4f, 0.38f, 0.36f), Dust = new Color(0.9f, 0.9f, 0.85f),
                    // RSG-T79: fast and swooping between the platforms.
                    RailSpeed = 36f, RailBend = 0.55f, RailSwoop = 0.45f, FogStart = 60f, FogEnd = 260f
                }
            };
            l.Add(new BannerStep("STAGE 29", "RIG FIELD", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new WaveStep(new WaveSpec { Pattern = "PPPPPPPPPPPPPPPP", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.6f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "Loose girders - go round, never through", 2.2f));
            l.Add(new HazardStep()
                .Add(0.3f, g => BarGate.Girders(g.HazardRoot, 0f, 26f, 0f, 0f))
                .Add(2.4f, g => BarGate.Girders(g.HazardRoot, Mathf.PI * 0.5f, 27f, 0f, -0.45f, 0.45f))
                .Add(2.4f, g => BarGate.Girders(g.HazardRoot, Rnd, 28f, 0.35f, 0f))
                .Add(2.3f, g => BarGate.Girders(g.HazardRoot, Rnd, 28f, -0.35f, -0.45f, 0.45f)));
            l.Add(new BannerStep("", "Drones diving - cranes fire from range", 2.2f));
            // The rush: lots of pincers, a fast-turning formation, diving hard but never shooting.
            l.Add(new WaveStep(new WaveSpec { Pattern = "PPPPPPPPPPPPPPPPPPPP", Streams = 4, SpinTurns = -1.8f, FormationSpin = 0.5f, DiveEvery = 1.4f, FireEvery = 99f, TimeLimit = 24f }));
            // The snipers: a few cranes holding far back and firing.
            l.Add(new WaveStep(new WaveSpec { Pattern = "RRRRRRRR", Streams = 2, SpinTurns = 1.2f, HoldZ = 15f, DiveEvery = 4f, FireEvery = 1.9f, ShotSpeed = 17f, TimeLimit = 22f }));
            // The yard itself (RSG-T165): booms swinging down and a derrick to thread, all aimed at the ship.
            ObstacleLook boom = ObstacleLook.Of(29);
            l.Add(new BannerStep("", "Into the yard - booms coming down", 2.2f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Obstacles.Arm(g.HazardRoot, boom, 33f, g.Player.Angle))
                .Add(2.2f, g => Obstacles.Pendulum(g.HazardRoot, boom, 33f, g.Player.Angle, 0.5f))
                .Add(2.4f, g => Obstacles.Gate(g.HazardRoot, boom, 34f, g.Player.Angle + 1.5f, 40f))
                .Add(2.6f, g => Obstacles.Crossed(g.HazardRoot, boom, 34f, g.Player.Angle, 0.7f, 0.07f, 0.4f)));
            l.Add(new SatelliteStep());
            GoldRun(l, "Cargo adrift - free points", 1.5f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "RPRPRPRPRPRPRPRP", Streams = 3, SpinTurns = -1.5f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 26f }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "CPPCPPCPPCPPCPPC", Streams = 4, SpinTurns = 1.7f, TwoRings = true, DiveEvery = 1.85f, FireEvery = 2.2f, ShotSpeed = 17f, FireWhileEntering = true, TimeLimit = 28f }));
            // Climax: a pincer rush and a claw-and-crane crew at once, the crew holding further back.
            l.Add(new BannerStep("", "Two groups at once", 1.6f));
            l.Add(new TogetherStep(
                new WaveStep(new WaveSpec { Pattern = "PPPPPPPPPPPP", Streams = 2, SpinTurns = 1.8f, FormationSpin = 0.45f, DiveEvery = 1.75f, FireEvery = 99f, TimeLimit = 26f }),
                new WaveStep(new WaveSpec { Pattern = "CCRRCCRR", Streams = 2, SpinTurns = -1.4f, TwoRings = true, HoldZ = 13f, DiveEvery = 2.8f, FireEvery = 2.1f, ShotSpeed = 17f, FireWhileEntering = true, TimeLimit = 26f })));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "A supertanker, burning", 2.4f));
            l.Add(new BossStep(BossCatalog.For(29)));
            l.Add(new AscentStep(GraveyardTheme()));
            return l;
        }

        static Theme GraveyardTheme() => new Theme
        {
            Background = new Color(0.008f, 0.01f, 0.025f), Fog = new Color(0.02f, 0.025f, 0.05f),
            Tunnel = new Color(0.5f, 0.6f, 0.8f), Stars = new Color(0.8f, 0.85f, 1f), Accent = new Color(1f, 0.55f, 0.25f),
            StarSpeed = 30f, TunnelSpeed = 0f, Music = 0,
            Scenery = Scenery.Graveyard, OrbitGuide = false,
            Rock = new Color(0.35f, 0.33f, 0.35f), Dust = new Color(0.8f, 0.75f, 0.7f),
            RailSpeed = 24f, RailBend = 0.7f, RailSwoop = 0.2f, FogStart = 45f, FogEnd = 160f   // RSG-T79: a slow, eerie drift
        };

        /// <summary>
        /// Stage 30 (RSG-T63): back in space, through the graveyard of the Glass Front war - both empires' wrecks,
        /// automated turrets still firing, debris colliding, and jams with one narrow way through.
        /// RSG-T79 - threading the needle: wide jams first, then scissoring ones, then jams while dead turrets hang
        /// back and keep firing, then a long run of tight, turning, closing jams.
        /// </summary>
        static LevelDef Graveyard()
        {
            var l = new LevelDef { Name = "SHIP GRAVEYARD", Subtitle = "Stage 30", Theme = GraveyardTheme() };
            l.Add(new BannerStep("STAGE 30", "SHIP GRAVEYARD", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new WaveStep(new WaveSpec { Pattern = "SSSSSSSSSSSSSSSS", Streams = 2, SpinTurns = 1.4f, DiveEvery = 2.6f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "Wreckage ahead - squeeze through the gap", 2.2f));
            l.Add(new WreckageStep(24f).Add(0.3f, 24f).Add(3.0f, 22f).Add(2.8f, 20f, 0.2f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "TSSTSSTSSTSSTSST", Streams = 3, SpinTurns = -1.5f, TwoRings = true, DiveEvery = 2.1f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 26f }));
            l.Add(new BannerStep("", "Some jams close as they come", 1.8f));
            l.Add(new WreckageStep(26f).Add(0.3f, 20f, 0f, true).Add(2.8f, 18f, 0.25f, true));
            // Dead turrets hanging back, still firing, while the jams come.
            l.Add(new TogetherStep(
                new WreckageStep(24f).Add(0.6f, 22f, 0.2f).Add(3.4f, 20f, -0.25f).Add(3.2f, 20f, 0f, true),
                new WaveStep(new WaveSpec { Pattern = "TTTT", Streams = 2, SpinTurns = 1.3f, HoldZ = 14f, DiveEvery = 99f, FireEvery = 2.8f, ShotSpeed = 15f, TimeLimit = 16f })));
            l.Add(new SatelliteStep());
            GoldRun(l, "Salvage - gold in the wrecks", -1.4f);
            l.Add(new BannerStep("", "The jams thicken", 1.6f));
            l.Add(new WreckageStep(28f).Add(0.2f, 16f, 0.35f).Add(2.1f, 16f, -0.35f, true).Add(2f, 15f, 0.4f).Add(1.9f, 14f, 0f, true).Add(1.9f, 15f, -0.45f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "TTSSTTSSTTSSTTSSTT", Streams = 4, SpinTurns = 1.7f, TwoRings = true, DiveEvery = 1.75f, FireEvery = 2.1f, ShotSpeed = 17.5f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Something is salvaging the wrecks", 2.4f));
            l.Add(new BossStep(BossCatalog.For(30)));
            return l;
        }

        /// <summary>
        /// Stage 33 (RSG-T65, RSG-T66): a psychedelic nebula - lights flashing unseen in the fog, ribbons of light
        /// that come to look at you - and an endless space worm diving across your path; its mosquito-faced head is
        /// the boss.
        /// RSG-T79 - the dream: the slowest, floatiest ride, waves on long lazy spirals, and the worm growing from a
        /// slow first dive to a fast, sweeping one - once with weavers around it.
        /// </summary>
        static LevelDef Nebula()
        {
            var l = new LevelDef
            {
                Name = "DREAMING NEBULA",
                Subtitle = "Stage 33",
                Theme = new Theme
                {
                    Background = new Color(0.04f, 0.01f, 0.06f), Fog = new Color(0.2f, 0.05f, 0.25f),
                    Tunnel = new Color(1f, 0.4f, 1f), Stars = new Color(1f, 0.8f, 1f), Accent = new Color(0.5f, 1f, 0.9f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 3,
                    Scenery = Scenery.Nebula, OrbitGuide = false,
                    Rock = new Color(0.5f, 0.3f, 0.6f), Dust = new Color(1f, 0.85f, 1f),
                    RailSpeed = 22f, RailBend = 0.8f, RailSwoop = 0.35f, FogStart = 25f, FogEnd = 130f
                }
            };
            l.Add(new BannerStep("STAGE 33", "DREAMING NEBULA", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new WaitStep(4f));
            l.Add(new BannerStep("", "Something is watching", 2.2f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "WWWWWWWWWWWWWWWW", Streams = 2, SpinTurns = 2.2f, EnterTime = 3.4f, DiveEvery = 2.6f, FireEvery = 99f, TimeLimit = 24f }));
            l.Add(new BannerStep("WARNING", "It has no end - the ring shows where it crosses", 2.4f));
            l.Add(new WormStep(22f, 0));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GWWGWWGWWGWWGWWG", Streams = 3, SpinTurns = -2.0f, TwoRings = true, EnterTime = 3.2f, DiveEvery = 2.0f, FireEvery = 2.3f, ShotSpeed = 15f, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            GoldRun(l, "Lights drifting close - free points", 2.2f);
            // The worm again, faster, with weavers drifting round it.
            l.Add(new TogetherStep(
                new WormStep(26f, 1),
                new WaveStep(new WaveSpec { Pattern = "WWWWWWWW", Streams = 2, SpinTurns = 1.8f, EnterTime = 3.2f, DiveEvery = 2.8f, FireEvery = 99f, TimeLimit = 22f })));
            l.Add(new WormStep(28f, 2));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GGWWGGWWGGWWGGWWGG", Streams = 4, SpinTurns = 1.9f, TwoRings = true, EnterTime = 3.0f, DiveEvery = 1.7f, FireEvery = 2.0f, ShotSpeed = 17.5f, FireWhileEntering = true, TimeLimit = 28f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "The head has turned on you", 2.4f));
            l.Add(new BossStep(() => new GameObject("Worm Head").AddComponent<WormHead>()));
            return l;
        }

        /// <summary>
        /// Stage 38: down a winding cavern lit by crystals, its roof and floor closing in; ends at the Overseer.
        /// RSG-T79 - the cave-in: rockfalls from roof and floor taught one at a time, loose rock with weavers in it,
        /// then the cavern collapsing - falls from every side and right on top of you.
        /// </summary>
        static LevelDef DeepHollow()
        {
            var l = new LevelDef
            {
                Name = "DEEP HOLLOW",
                Subtitle = "Stage 38",
                Theme = new Theme
                {
                    Background = new Color(0.012f, 0.008f, 0.01f), Fog = new Color(0.03f, 0.02f, 0.025f),
                    Tunnel = new Color(0.6f, 0.3f, 0.8f), Stars = new Color(0.9f, 0.7f, 1f), Accent = new Color(0.35f, 1f, 0.7f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 2,
                    Scenery = Scenery.Cavern, OrbitGuide = false,
                    Rock = new Color(0.36f, 0.3f, 0.32f), Dust = new Color(0.85f, 0.75f, 0.65f),
                    RailSpeed = 32f, RailBend = 0.5f, FogStart = 22f, FogEnd = 105f
                }
            };
            l.Add(new BannerStep("STAGE 38", "DEEP HOLLOW", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new WaveStep(new WaveSpec { Pattern = "DDDDDDDDDDDDDDDD", Streams = 2, SpinTurns = -1.5f, DiveEvery = 2.6f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "The roof is coming down - roll clear", 2f));
            l.Add(new ClusterStep().At(0.3f, Twelve, 140f, 6, 28f).At(3.0f, Six, 140f, 6, 28f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GDDGDDGDDGDDGDDG", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.1f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 24f }));
            l.Add(new ClusterStep().At(0.3f, Twelve, 150f, 7, 30f).At(2.4f, Six, 150f, 7, 30f).At(2.2f, Twelve, 160f, 8, 32f));
            // The old workings (RSG-T165): stone jaws and props, still moving in the dark.
            ObstacleLook mine = ObstacleLook.Of(38, Skin.Stone), prop = ObstacleLook.Of(38);
            l.Add(new BannerStep("", "The old workings - the walls still move", 2.2f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Obstacles.Block(g.HazardRoot, mine, 31f, g.Player.Angle, 70f))
                .Add(2.4f, g => Obstacles.Jaws(g.HazardRoot, mine, 31f, g.Player.Angle, 0.55f))
                .Add(2.8f, g => Obstacles.Crossed(g.HazardRoot, prop, 32f, g.Player.Angle, 0.7f))
                .Add(2.4f, g => Obstacles.Gate(g.HazardRoot, mine, 32f, g.Player.Angle + 2f, 42f)));
            // Galleries whose roofs came down long ago, and what the miners left in them (RSG-T309).
            l.Add(new BannerStep("", "Collapsed galleries - dig, and mind the ore", 2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Digs.CaveIn(g, 31f, Digs.Ways(Digs.Weak(g.Player.Angle + 1.3f)), Digs.Crystals(g.Player.Angle - 0.7f)))
                .Add(3.4f, g => Digs.CaveIn(g, 31f, null, Digs.Crystals(g.Player.Angle + 0.8f), Digs.Crystals(g.Player.Angle - 1.9f)))
                .Add(3.4f, g => Digs.CaveIn(g, 31f, Digs.Ways(Digs.Weak(g.Player.Angle + 3.1f), Digs.Weak(g.Player.Angle - 1.4f)), Digs.Capsule(g.Player.Angle + 1.3f))));
            l.Add(new SatelliteStep());
            GoldRun(l, "Crystal glints - free points", -1.6f);
            // Loose rock with weavers in it.
            l.Add(new TogetherStep(
                new AsteroidStep(14f, 0.6f, 0.25f, 32f),
                new WaveStep(new WaveSpec { Pattern = "WWWWWWWWWWWW", Streams = 3, SpinTurns = 1.5f, TwoRings = true, DiveEvery = 2.4f, FireEvery = 99f, TimeLimit = 22f })));
            l.Add(new BannerStep("", "The cavern is collapsing", 1.8f));
            l.Add(new ClusterStep().At(0.2f, Three, 150f, 7, 32f).At(1.9f, Nine, 150f, 7, 34f).AtPlayer(1.9f, 140f, 7, 34f).At(1.8f, Twelve, 160f, 8, 36f).AtPlayer(1.8f, 150f, 7, 36f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "WWWWGGGGBBBBWWWWGGGG", Streams = 4, SpinTurns = -1.8f, TwoRings = true, DiveEvery = 1.65f, FireEvery = 1.95f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Something stirs at the bottom", 2.4f));
            l.Add(new BossStep(BossCatalog.For(38)));
            return l;
        }

        // ---------------------------------------------------------------- planets and stations (RSG-T70..T74)

        /// <summary>
        /// Stage 41 (RSG-T70): low over an ice planet - frozen sea, spires, blizzard, aurora; ends at Rimeclaw.
        /// RSG-T79 - the gathering blizzard: a slow glide where the shard fields grow from a scatter to a storm and
        /// the frost flies in tight, fast-turning flocks that never shoot - the glaciers' spreads do the shooting.
        /// </summary>
        static LevelDef Frostfall()
        {
            Color ice = new Color(0.72f, 0.84f, 0.95f);
            var l = new LevelDef
            {
                Name = "FROSTFALL", Subtitle = "Stage 41",
                Theme = new Theme
                {
                    Background = new Color(0.14f, 0.2f, 0.33f), Fog = new Color(0.3f, 0.4f, 0.54f),
                    Tunnel = ice, Stars = Color.white, Accent = new Color(0.35f, 0.95f, 1f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 3,
                    Scenery = Scenery.Ice, OrbitGuide = false,
                    RailSpeed = 26f, RailBend = 0.6f, RailSwoop = 0.25f, FogStart = 30f, FogEnd = 170f
                }
            };
            l.Add(new BannerStep("STAGE 41", "FROSTFALL", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "FFFFFFFFFFFFFFFF", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.4f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "Ice shards - break them or slip between", 2f));
            l.Add(new CrystalStep(9f, 1.0f, 0.5f, 26f, ice));
            l.Add(new BannerStep("", "Hostiles in tight formation", 1.8f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "FFFFFFFFFFFFFFFFFFFFFFFF", Streams = 4, SpinTurns = -1.6f, TwoRings = true, HoldZ = 9f, FormationSpin = 0.55f, DiveEvery = 1.9f, FireEvery = 99f, TimeLimit = 26f }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "FFIFFIFFIFFIFFIF", Streams = 3, SpinTurns = 1.6f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 26f }));
            // A flock through the shards.
            l.Add(new TogetherStep(
                new CrystalStep(12f, 0.8f, 0.6f, 28f, ice),
                new WaveStep(new WaveSpec { Pattern = "FFFFFFFFFFFF", Streams = 2, SpinTurns = 1.4f, FormationSpin = 0.45f, DiveEvery = 2.4f, FireEvery = 99f, TimeLimit = 20f })));
            // The glacier (RSG-T163): solid ice, closing.
            ObstacleLook wall = ObstacleLook.Of(41, Skin.Crystal);
            l.Add(new BannerStep("", "Into the glacier - this ice does not break", 2.2f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Obstacles.Block(g.HazardRoot, wall, 30f, g.Player.Angle, 60f))
                .Add(2.4f, g => Obstacles.Jaws(g.HazardRoot, wall, 30f, g.Player.Angle, 0.55f))
                .Add(2.8f, g => Obstacles.Columns(g.HazardRoot, wall, 32f, 0.2f, 0.7f, 0.5f, 0.24f, g.Player.Angle + 0.8f, g.Player.Angle, g.Player.Angle - 0.8f))
                .Add(2.4f, g => Obstacles.Gate(g.HazardRoot, wall, 31f, g.Player.Angle + 1.7f, 40f, 0.2f)));
            l.Add(new SatelliteStep());
            GoldRun(l, "Aurora - free points", -1.5f);
            l.Add(new BannerStep("", "Second ring - this one turns", 2.6f));
            l.Add(new HazardStep().Add(0f, g => LifeRing.Create(g, 2)));   // an extra ship (RSG-T97)
            l.Add(new BannerStep("", "Blizzard - keep moving", 1.6f));
            l.Add(new CrystalStep(12f, 0.42f, 0.8f, 33f, ice));
            l.Add(new WaveStep(new WaveSpec { Pattern = "IIFFFFIIFFFFIIFFFF", Streams = 4, SpinTurns = 1.7f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.6f, FireEvery = 1.95f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Something wakes under the ice", 2.4f));
            l.Add(new BossStep(BossCatalog.For(41)));
            return l;
        }

        // The volcanoes' three vents (RSG-T71), where lobbed bombs come from.
        static readonly Vector3 VentL = new Vector3(-30f, 25f, 60f), VentR = new Vector3(30f, 25f, 60f), VentTop = new Vector3(0f, 35f, 70f);

        /// <summary>
        /// Stage 46 (RSG-T71): over a lava sea under erupting volcanoes that rain bombs; ends at Pyroclast.
        /// RSG-T79 - the eruption: the fastest, swoopiest ride. Single bombs taught one at a time, then bombs
        /// falling among embers, then the volcanoes erupt - a barrage that builds to volleys of three.
        /// </summary>
        static LevelDef Caldera()
        {
            var l = new LevelDef
            {
                Name = "CALDERA", Subtitle = "Stage 46",
                Theme = new Theme
                {
                    Background = new Color(0.08f, 0.02f, 0.01f), Fog = new Color(0.28f, 0.07f, 0.03f),
                    Tunnel = new Color(1f, 0.45f, 0.1f), Stars = new Color(1f, 0.7f, 0.4f), Accent = new Color(1f, 0.6f, 0.15f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 2,
                    Scenery = Scenery.Lava, OrbitGuide = false,
                    RailSpeed = 36f, RailBend = 0.7f, RailSwoop = 0.75f, FogStart = 25f, FogEnd = 150f
                }
            };
            l.Add(new BannerStep("STAGE 46", "CALDERA", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "MMMMMMMMMMMMMMMM", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.6f, FireEvery = 3.0f, ShotSpeed = 15f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "Lava bombs - get off the slice where the mark blinks", 2.4f));
            l.Add(new HazardStep()
                .Add(0.4f, g => LavaBomb.Create(g.HazardRoot, Away(g, 0.5f, 1.2f), 26f))
                .Add(1.8f, g => LavaBomb.Create(g.HazardRoot, g.Player.Angle, 26f, true))
                .Add(1.8f, g => LavaBomb.Lob(g.HazardRoot, VentL, g.Player.Angle, 2.4f))
                .Add(1.8f, g => LavaBomb.Lob(g.HazardRoot, VentR, g.Player.Angle, 2.4f, true)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "MMVMMVMMVMMVMMVM", Streams = 3, SpinTurns = -1.6f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.3f, ShotSpeed = 17f, TimeLimit = 26f }));
            // Bombs falling among a few embers.
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1.0f, g => LavaBomb.Create(g.HazardRoot, g.Player.Angle, 28f))
                    .Add(2.2f, g => LavaBomb.Lob(g.HazardRoot, VentL, g.Player.Angle, 2.2f))
                    .Add(2.2f, g => LavaBomb.Create(g.HazardRoot, Away(g, 0.4f, 0.9f), 28f, true))
                    .Add(2.0f, g => LavaBomb.Lob(g.HazardRoot, VentR, g.Player.Angle, 2.2f))
                    .Add(2.0f, g => LavaBomb.Lob(g.HazardRoot, VentTop, g.Player.Angle, 2.2f, true))
                    .Add(2.0f, g => LavaBomb.Create(g.HazardRoot, g.Player.Angle, 30f)),
                new WaveStep(new WaveSpec { Pattern = "MMMMMMMM", Streams = 2, SpinTurns = 1.4f, DiveEvery = 2.8f, FireEvery = 3.0f, ShotSpeed = 15f, TimeLimit = 20f })));
            // Basalt (RSG-T165): cooled lava, solid, thrust up in the way.
            ObstacleLook basalt = ObstacleLook.Of(46, Skin.Stone).Lit(new Color(1f, 0.85f, 0.35f));   // red would be lost over lava
            l.Add(new BannerStep("", "Basalt - solid rock, thread the pillars", 2.2f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Obstacles.Columns(g.HazardRoot, basalt, 34f, 0.2f, 0.7f, 0.5f, 0.24f, g.Player.Angle - 0.7f, g.Player.Angle, g.Player.Angle + 0.7f))
                .Add(2.4f, g => Obstacles.Block(g.HazardRoot, basalt, 34f, g.Player.Angle, 75f))
                .Add(2.4f, g => Obstacles.Gate(g.HazardRoot, basalt, 35f, g.Player.Angle - 1.7f, 40f))
                .Add(2.6f, g => Obstacles.Block(g.HazardRoot, basalt, 35f, g.Player.Angle, 90f, 0.3f)));
            l.Add(new SatelliteStep());
            GoldRun(l, "Embers on the updraft - free points", 1.6f);
            l.Add(new BannerStep("", "All vents erupting", 1.6f));
            // The barrage: quickening single bombs, then volleys of three with room between and beyond them.
            l.Add(new HazardStep()
                .Add(0.3f, g => LavaBomb.Lob(g.HazardRoot, VentL, g.Player.Angle, 2.0f, true))
                .Add(1.2f, g => LavaBomb.Lob(g.HazardRoot, VentR, g.Player.Angle, 2.0f))
                .Add(1.0f, g => LavaBomb.Create(g.HazardRoot, g.Player.Angle, 32f))
                .Add(0.9f, g => LavaBomb.Lob(g.HazardRoot, VentTop, g.Player.Angle + 0.6f, 1.9f))
                .Add(0.8f, g => LavaBomb.Lob(g.HazardRoot, VentL, g.Player.Angle, 1.8f, true))
                .Add(0.15f, g => LavaBomb.Lob(g.HazardRoot, VentR, g.Player.Angle + 0.75f, 1.8f))
                .Add(0.15f, g => LavaBomb.Lob(g.HazardRoot, VentTop, g.Player.Angle - 0.75f, 1.8f))
                .Add(1.2f, g => LavaBomb.Create(g.HazardRoot, Away(g, 0.3f, 0.8f), 34f, true))
                .Add(0.7f, g => LavaBomb.Lob(g.HazardRoot, VentR, g.Player.Angle, 1.7f))
                .Add(0.6f, g => LavaBomb.Lob(g.HazardRoot, VentL, g.Player.Angle, 1.7f))
                .Add(0.6f, g => LavaBomb.Create(g.HazardRoot, g.Player.Angle, 34f))
                .Add(0.9f, g => LavaBomb.Lob(g.HazardRoot, VentTop, g.Player.Angle, 1.7f, true))
                .Add(0.15f, g => LavaBomb.Lob(g.HazardRoot, VentL, g.Player.Angle + 0.8f, 1.7f))
                .Add(0.15f, g => LavaBomb.Lob(g.HazardRoot, VentR, g.Player.Angle - 0.8f, 1.7f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "VVMMMMVVMMMMVVMMMM", Streams = 4, SpinTurns = 1.7f, TwoRings = true, DiveEvery = 1.6f, FireEvery = 1.9f, ShotSpeed = 18.5f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "The mountain wakes", 2.4f));
            l.Add(new BossStep(BossCatalog.For(46)));
            return l;
        }

        /// <summary>
        /// Stage 48 (RSG-T72): down a river gorge through an alien jungle; ends at its monstrous bloom.
        /// RSG-T79 - the swarm: a winding gorge where wasps pour in from six sides at once and thorn walls tighten
        /// from two wide openings to one narrow, turning one; spore pods burst into seed rings when popped.
        /// </summary>
        static LevelDef Verdance()
        {
            var l = new LevelDef
            {
                Name = "VERDANCE", Subtitle = "Stage 48",
                Theme = new Theme
                {
                    Background = new Color(0.02f, 0.06f, 0.05f), Fog = new Color(0.08f, 0.2f, 0.15f),
                    Tunnel = new Color(0.4f, 1f, 0.5f), Stars = new Color(0.8f, 1f, 0.7f), Accent = new Color(1f, 0.4f, 0.9f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 1,
                    Scenery = Scenery.Jungle, OrbitGuide = false,
                    RailSpeed = 27f, RailBend = 0.85f, RailSwoop = 0.4f, FogStart = 20f, FogEnd = 130f
                }
            };
            l.Add(new BannerStep("STAGE 48", "VERDANCE", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJJJJJJJJJJJ", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.4f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "Thorn walls - fly the gap", 2f));
            l.Add(new HazardStep()
                .Add(0.3f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 2, 24f, 0f, 24f))
                .Add(3.0f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 2, 24f, 0.2f, 22f))
                .Add(2.8f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 1, 25f, -0.25f, 24f)));
            // Six streams: wasps from every side at once.
            l.Add(new BannerStep("", "Swarm - from every side", 1.6f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJJJJJJJJJJJJJJJJJJJJJJJ", Streams = 6, SpinTurns = 1.8f, EnterTime = 2.3f, DiveEvery = 1.9f, FireEvery = 99f, TimeLimit = 26f }));
            l.Add(new BannerStep("", "Pods burst into seeds when shot", 1.8f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "JOJJOJJOJJOJJOJJ", Streams = 3, SpinTurns = -1.6f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.3f, ShotSpeed = 16f, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            GoldRun(l, "Clear air - free points", -1.7f);
            // Wasps through the vines: wide openings, and a half-wall to fly round.
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.6f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 2, 24f, 0.15f, 24f))
                    .Add(3.4f, g => ThornWall.Create(g.HazardRoot, g.Player.Angle, Mathf.PI * 0.5f, 0, 25f, -0.2f))
                    .Add(3.4f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 2, 25f, -0.2f, 24f)),
                new WaveStep(new WaveSpec { Pattern = "JJJJJJJJJJJJ", Streams = 4, SpinTurns = 1.6f, DiveEvery = 2.4f, FireEvery = 99f, TimeLimit = 22f })));
            l.Add(new BannerStep("", "The gorge closes in", 1.6f));
            l.Add(new HazardStep()
                .Add(0.2f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 1, 27f, 0.35f, 21f))
                .Add(2.2f, g => ThornWall.Create(g.HazardRoot, g.Player.Angle, Mathf.PI * 0.55f, 0, 28f, 0.3f))
                .Add(2.0f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 1, 28f, -0.4f, 20f))
                .Add(2.0f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 2, 29f, 0.45f, 19f))
                .Add(1.9f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 1, 29f, -0.45f, 20f)));
            // Climax: a pod-and-wasp swarm with a second, wilder swarm behind it.
            l.Add(new TogetherStep(
                new WaveStep(new WaveSpec { Pattern = "OOJJJJOOJJJJ", Streams = 4, SpinTurns = 1.7f, TwoRings = true, DiveEvery = 1.55f, FireEvery = 1.9f, ShotSpeed = 18.5f, FireWhileEntering = true, TimeLimit = 28f }),
                new WaveStep(new WaveSpec { Pattern = "JJJJJJJJ", Streams = 4, SpinTurns = -1.9f, HoldZ = 13f, DiveEvery = 2.4f, FireEvery = 99f, TimeLimit = 28f })));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Large organism in the canopy", 2.4f));
            l.Add(new BossStep(BossCatalog.For(48)));
            return l;
        }

        /// <summary>
        /// Stage 53 (RSG-T73): through a secret research facility's halls and laser gates; ends at the Warden.
        /// RSG-T79 - the timing sector: a tight, dead-steady ride. Laser gates taught slow and still, then a run of
        /// gates on a beat, then gates while sentries snipe from the back, then fast-blinking turning gates.
        /// </summary>
        static LevelDef BlackLab()
        {
            var l = new LevelDef
            {
                Name = "BLACK LAB", Subtitle = "Stage 53",
                Theme = new Theme
                {
                    Background = new Color(0.025f, 0.035f, 0.055f), Fog = new Color(0.07f, 0.1f, 0.15f),
                    Tunnel = new Color(0.62f, 0.68f, 0.76f), Stars = Color.white, Accent = new Color(0.35f, 1f, 0.4f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 4,
                    Scenery = Scenery.Facility, OrbitGuide = false,
                    RailSpeed = 28f, RailBend = 0.3f, RailSwoop = 0f, FogStart = 15f, FogEnd = 118f
                }
            };
            l.Add(new BannerStep("STAGE 53", "BLACK LAB", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "NNNNNNNNNNNN", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.6f, FireEvery = 3.0f, ShotSpeed = 15f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "Security lasers - slip between, or cross while they're dark", 2.4f));
            l.Add(new HazardStep()
                .Add(0.3f, g => LaserGate.Create(g.HazardRoot, Rnd, 2, 22f, 0f, 1.6f, 0.4f))
                .Add(3.0f, g => LaserGate.Create(g.HazardRoot, Rnd, 3, 22f, 0f, 1.6f, 0.4f))
                .Add(2.8f, g => LaserGate.Create(g.HazardRoot, Rnd, 3, 22f, 0.3f, 1.6f, 0.45f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "NNKNNKNNKNNKNNKN", Streams = 3, SpinTurns = -1.6f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.3f, ShotSpeed = 17f, TimeLimit = 26f }));
            // On the beat: a gate every period, each turning the other way.
            l.Add(new BannerStep("", "Lasers on a count - move when they drop", 1.6f));
            l.Add(new HazardStep()
                .Add(0.2f, g => LaserGate.Create(g.HazardRoot, Rnd, 4, 24f, 0.3f, 1.6f, 0.5f))
                .Add(1.6f, g => LaserGate.Create(g.HazardRoot, Rnd, 4, 24f, -0.3f, 1.6f, 0.5f))
                .Add(1.6f, g => LaserGate.Create(g.HazardRoot, Rnd, 4, 24f, 0.3f, 1.6f, 0.5f))
                .Add(1.6f, g => LaserGate.Create(g.HazardRoot, Rnd, 4, 24f, -0.3f, 1.6f, 0.5f))
                .Add(1.6f, g => LaserGate.Create(g.HazardRoot, Rnd, 5, 24f, 0f, 1.6f, 0.5f)));
            // Sentries hanging back and sniping while the gates come.
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.8f, g => LaserGate.Create(g.HazardRoot, Rnd, 3, 23f, 0.2f, 1.6f, 0.45f))
                    .Add(3.0f, g => LaserGate.Create(g.HazardRoot, Rnd, 4, 23f, -0.25f, 1.6f, 0.45f))
                    .Add(3.0f, g => LaserGate.Create(g.HazardRoot, Rnd, 4, 23f, 0.3f, 1.5f, 0.45f))
                    .Add(3.0f, g => LaserGate.Create(g.HazardRoot, Rnd, 3, 23f, -0.3f, 1.5f, 0.5f)),
                new WaveStep(new WaveSpec { Pattern = "NNNNNN", Streams = 2, SpinTurns = 1.3f, HoldZ = 13f, DiveEvery = 3.5f, FireEvery = 2.5f, ShotSpeed = 16f, TimeLimit = 20f })));
            l.Add(new SatelliteStep());
            GoldRun(l, "Loose data cores - free points", 1.5f);
            l.Add(new BannerStep("", "Lockdown - the lasers speed up", 1.8f));
            l.Add(new HazardStep()
                .Add(0.2f, g => LaserGate.Create(g.HazardRoot, Rnd, 4, 24f, 0.5f, 1.4f, 0.5f))
                .Add(2.1f, g => LaserGate.Create(g.HazardRoot, Rnd, 5, 24f, -0.5f, 1.3f, 0.55f))
                .Add(2.3f, g => BarGate.Door(g.HazardRoot, 3, 25f, 0.7f, new Color(0.4f, 0.9f, 1f)))
                .Add(2.3f, g => BarGate.Door(g.HazardRoot, 3, 26f, -0.9f, new Color(0.4f, 0.9f, 1f)))
                .Add(2.1f, g => LaserGate.Create(g.HazardRoot, Rnd, 6, 26f, 0.6f, 1.2f, 0.55f))
                .Add(2.0f, g => LaserGate.Create(g.HazardRoot, Rnd, 6, 26f, -0.7f, 1.2f, 0.6f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "KKNNNNKKNNNNKKNNNN", Streams = 4, SpinTurns = 1.7f, TwoRings = true, DiveEvery = 1.5f, FireEvery = 1.85f, ShotSpeed = 19f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Intruder alert", 2.4f));
            l.Add(new BossStep(BossCatalog.For(53)));
            return l;
        }

        /// <summary>A Citadel bulkhead with two doors (RSG-T79), the first some way from the player; one may slam.</summary>
        static MazeWall Doors(Game g, float halfDeg, float speed, float drift, bool slam, float apart = 2.6f)
        {
            float a = Away(g, 1.2f, 2.6f);
            return MazeWall.Create(g.HazardRoot, new[] { a, a + apart }, halfDeg, speed, drift, slam ? UnityEngine.Random.Range(0, 2) : -1);
        }

        /// <summary>A Citadel bulkhead with one door, well away from the player (RSG-T79).</summary>
        static MazeWall Door(Game g, float halfDeg, float speed, float drift)
            => MazeWall.Create(g.HazardRoot, new[] { Away(g, 1.4f, 2.8f) }, halfDeg, speed, drift);

        /// <summary>
        /// Stage 70 (RSG-T74): the labyrinth inside the Iron Citadel battle station; ends at its reactor core.
        /// RSG-T79 - the maze run: the fastest ride with the hardest bends. Bulkheads with wide doors, then doors that
        /// slam, then guards between the bulkheads, then the lockdown - narrower doors, faster walls, more slams.
        /// </summary>
        static LevelDef IronCitadel()
        {
            var l = new LevelDef
            {
                Name = "IRON CITADEL", Subtitle = "Stage 70",
                Theme = new Theme
                {
                    Background = new Color(0.008f, 0.008f, 0.012f), Fog = new Color(0.035f, 0.036f, 0.045f),
                    Tunnel = new Color(0.28f, 0.3f, 0.34f), Stars = Color.white, Accent = new Color(1f, 0.12f, 0.1f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 2,
                    Scenery = Scenery.Labyrinth, OrbitGuide = false,
                    RailSpeed = 34f, RailBend = 0.6f, RailSwoop = 0f, FogStart = 18f, FogEnd = 125f
                }
            };
            l.Add(new BannerStep("STAGE 70", "IRON CITADEL", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "XXXXXXXXXXXXXXXX", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.4f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "Bulkheads - find the open door", 2f));
            l.Add(new HazardStep()
                .Add(0.3f, g => Doors(g, 26f, 24f, 0f, false))
                .Add(3.0f, g => Doors(g, 24f, 24f, 0.15f, false))
                .Add(2.8f, g => Door(g, 24f, 25f, 0f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "QQXQQXQQXQQXQQXQ", Streams = 3, SpinTurns = -1.6f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.2f, ShotSpeed = 18f, TimeLimit = 26f }));
            l.Add(new BannerStep("", "Doors slam - take the one that stays open", 2.2f));
            l.Add(new HazardStep()
                .Add(0.3f, g => Doors(g, 24f, 26f, 0f, true))
                .Add(2.8f, g => Doors(g, 22f, 26f, 0.2f, true))
                .Add(2.8f, g => Doors(g, 22f, 26f, -0.2f, true)));
            l.Add(new BannerStep("", "Service corridor - the walls are solid", 2.2f));
            l.Add(new HazardStep().Add(0.2f, g => Corridor.Create(g.HazardRoot, g.Player.Angle, 28f, new Color(0.24f, 0.25f, 0.3f), Look.Danger)
                .Lane(1.4f, 0f, 45).Lane(2f, 1.6f, 36).Twin(2.2f, -0.6f, 36).DeadEnd(2.2f, 0.7f, 36).Lane(1.8f, -2f, 33).Lane(0.8f, 0f, 60)));
            // Guards hanging back between the bulkheads.
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.8f, g => Doors(g, 24f, 26f, 0f, false))
                    .Add(3.2f, g => Doors(g, 22f, 26f, 0.2f, true))
                    .Add(3.2f, g => Door(g, 22f, 26f, -0.15f)),
                new WaveStep(new WaveSpec { Pattern = "QQQQQQ", Streams = 3, SpinTurns = 1.4f, HoldZ = 13f, DiveEvery = 3.2f, FireEvery = 2.5f, ShotSpeed = 17f, TimeLimit = 20f })));
            l.Add(new SatelliteStep());
            GoldRun(l, "The vault - free points", -1.6f);
            l.Add(new BannerStep("", "Lockdown - all doors", 1.6f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Doors(g, 20f, 28f, 0.25f, true))
                .Add(2.2f, g => Door(g, 20f, 30f, -0.25f))
                .Add(2.1f, g => Doors(g, 18f, 30f, 0.3f, true, 2.4f))
                .Add(2.0f, g => Door(g, 18f, 32f, 0.3f))
                .Add(1.9f, g => Doors(g, 18f, 32f, -0.3f, true, 2.4f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "XXQQQQXXQQQQXXQQQQ", Streams = 4, SpinTurns = 1.8f, TwoRings = true, DiveEvery = 1.45f, FireEvery = 1.8f, ShotSpeed = 19.5f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "The core is waking", 2.4f));
            l.Add(new BossStep(BossCatalog.For(70)));
            return l;
        }

        public static Theme BonusTheme => new Theme
        {
            Background = new Color(0.02f, 0.01f, 0.05f), Fog = new Color(0.05f, 0.02f, 0.1f),
            Tunnel = new Color(0.9f, 0.6f, 1f), Stars = new Color(1f, 0.9f, 0.6f), Accent = Look.Gold,
            StarSpeed = 90f, TunnelSpeed = 34f, Music = 3
        };

        public static Theme TitleTheme => new Theme
        {
            Background = new Color(0.01f, 0.01f, 0.03f), Fog = new Color(0.02f, 0.02f, 0.06f),
            Tunnel = new Color(0.35f, 0.3f, 1f), Stars = new Color(0.8f, 0.85f, 1f), Accent = new Color(0.3f, 1f, 0.95f),
            StarSpeed = 40f, TunnelSpeed = 14f, Music = 4
        };
    }
}
