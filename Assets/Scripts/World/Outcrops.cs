using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>Where a place has something for a growth to be rooted in. Open: nowhere, so each brings a drifting mass of its own.</summary>
    internal enum OutcropSky { Open, Round, Walls, Ground }

    /// <summary>
    /// Which growths stand in which stage, and when they come (RSG-T186). Every stage gets two to four, while its plain waves are fought:
    /// <see cref="Between"/> is called once where a stage's steps are put together. None come in a boss fight or while something else
    /// holds the ring.
    /// </summary>
    public static class Outcrops
    {
        // Title | what there is to be rooted in | kinds, the first the commonest. By title: stages have changed places before.
        // o open space, r all round, w walls and floor with the sky above, g the ground or the sea bed only.
        // Where a stage's set piece is already one of these ideas, it has the others.
        static readonly string[] Table =
        {
            "OUTER RELAY|o|Wreckage Derelict Girder Cables",                 // 1
            "BREACH CANYON|w|Rock Derelict Columns",
            "SHARD DRIFT|o|Crystal Derelict Wreckage",
            "THE BROKEN SPANS|g|Masonry Girder Cables",
            "TETHER FIELD|o|Cables Derelict Rock",
            "DEAD AIR|o|Girder Derelict Cables Wreckage",
            "WRECKERS' GAP|o|Wreckage Derelict Rock Pipes",
            "SERPENT CUT|w|Rock Derelict Fulgurite",
            "LAST BEACON|o|Rock Girder",
            "FURNACE GATE|o|Pipes Girder Wreckage",                 // 10
            "NO MAN'S CANYON|w|Wreckage Derelict Girder Masonry",
            "GLASS FRONT|o|Crystal Derelict Fulgurite",
            "BROKEN ARCH|g|Masonry Derelict Girder",
            "FLAK CORRIDOR|o|Wreckage Derelict Girder",
            "THE PRISON HULKS|o|Wreckage Derelict Frozen Cables",
            "SHATTERED MOON|o|Rock Derelict Crystal",
            "SUPPLY LINE|g|Girder Pipes",
            "CRYSTAL NARROWS|r|Salt Dripstone Rock",                // its spurs of crystal are the set piece
            "CEASEFIRE|o|Wreckage Derelict Cables",
            "THE ARMISTICE|o|Wreckage Derelict Girder Pipes",                // 20
            "THE SPILL|g|Pipes Derelict Wreckage",
            "REEF RUN|g|Kelp Bone",                                 // coral fists
            "SUNKEN CAUSEWAY|g|Masonry Derelict Kelp",
            "THE KELP SHAFT|r|Coral Bone Rock",                     // kelp curtains
            "WHALEFALL|g|Coral Kelp",                               // ribs
            "THE NARROW SEA|w|Columns Derelict Rock",
            "TIDEFALL|g|Coral Derelict Kelp Wreckage",
            "LONG GUT|r|Sinew Bone",
            "RIG FIELD|g|Pipes Girder Cables",
            "SHIP GRAVEYARD|o|Girder Derelict Cables Frozen",                // 30: jams of wrecks
            "THE PALE SHALLOWS|o|Fungus Coral",
            "THE WATCHING STONES|o|Crystal Fungus",                 // standing stones
            "DREAMING NEBULA|o|Coral Crystal",
            "THE SWARM|o|Sinew Derelict Fungus",
            "SPORE DARK|r|Fungus Dripstone Roots",
            "RESONANCE CUT|w|Crystal Columns",
            "LUMEN FALLS|r|Dripstone Fungus",
            "DEEP HOLLOW|r|Crystal Dripstone",
            "THE PIPES|r|Rock Dripstone",                           // basalt columns
            "THE LULL|o|Crystal Coral",                             // 40
            "FROSTFALL|g|Ice Derelict Frozen Rock",
            "THE CREVASSE|w|Frozen Derelict Rock",                           // ice bridges
            "AVALANCHE|w|Ice Derelict Rock",
            "RIVER OF STONE|w|Columns Derelict Rock",
            "THE GLASS DESERT|g|Fulgurite Derelict Rock Bone",
            "CALDERA|g|Lava Columns",
            "THE OBSIDIAN SHAFT|r|Columns Lava Fulgurite",
            "VERDANCE|g|Fungus Bone Rock",                          // walls of thorn
            "THE CANOPY|r|Roots Fungus",
            "STORM MAST|g|Girder Derelict Cables Columns",                   // 50
            "RADIO SILENCE|w|Fulgurite Derelict Salt",                       // pillars that topple
            "THE ARRAY|g|Girder Derelict Cables Racks",
            "BLACK LAB|r|Racks Pipes Cables",
            "COLD STORAGE|r|Frozen Pipes Racks",
            "THE LONG ASCENT|r|Masonry Dripstone",
            "THE BELL SHAFT|r|Masonry Girder Cables",
            "THE CATACOMBS|r|Masonry Dripstone Roots",              // gates of bone
            "STAINED VOID|o|Crystal Fulgurite",
            "CONFESSION|r|Racks Masonry Cables",
            "THE CHOIR|r|Masonry Racks",                            // 60
            "CHECKPOINT|w|Girder Derelict Racks",
            "IMPOUND|w|Wreckage Derelict Girder",
            "HOLDING PATTERN|o|Wreckage Derelict Rock",
            "MAST FOREST|g|Girder Derelict Cables",
            "THE UNDERPASS|r|Pipes Masonry Cables",
            "SCRAP CANYON|w|Girder Derelict Cables Pipes",                   // jams of wrecks
            "THE SMELTER|r|Lava Pipes Girder",
            "KILL ZONE|w|Masonry Derelict Wreckage",
            "NO STOPPING|w|Wreckage Derelict Pipes",
            "IRON CITADEL|r|Racks Pipes Girder",                    // 70
            "THE COIL|r|Cables Clockwork",
            "CABLE CANYON|w|Girder Derelict Pipes",                          // whipping cables
            "THE GOVERNOR|r|Clockwork Girder",
            "THE SUMPS|r|Pipes Fungus",
            "THE BEARING RACE|r|Clockwork Pipes",
            "THE PATTERN HALL|r|Racks Clockwork",
            "FLYWHEEL|r|Clockwork Girder",
            "THE ESCAPEMENT|r|Girder Pipes",                        // the wheels
            "ASSEMBLY LINE|r|Racks Girder Cables",
            "THE COGWORKS|r|Clockwork Pipes",                       // 80
            "ARRIVALS|g|Girder Cables Racks",
            "NEON MILE|g|Racks Cables",
            "THE UNDERCITY|r|Pipes Masonry Cables",
            "THE FALLEN SECTOR|g|Masonry Derelict Girder",
            "THE HIGH WIRES|g|Girder Derelict Racks",                        // the wires
            "THE LONG LAP|o|Rock Derelict Wreckage",
            "THE DROWNED QUARTER|g|Masonry Derelict Kelp Coral",
            "STORMWALL|o|Wreckage Derelict Girder",
            "THE EYE|g|Columns Derelict Wreckage",
            "RELAY FALLING|o|Girder Derelict Cables Racks",                  // 90
            "THE AMBER MILE|r|Crystal Roots",
            "YESTERDAY'S CANYON|o|Rock Derelict Crystal",
            "PRISM HALLS|o|Crystal Fulgurite",
            "ELEVEN YEARS OF CALLS|r|Crystal Cables Racks",
            "THE BRIDGE THAT WASN'T|g|Girder Derelict Masonry",
            "FIRST TO FALL|g|Wreckage Derelict Rock",                        // gates of bone
            "THE THROAT|r|Sinew Dripstone",
            "THE LAST RING|o|Wreckage Derelict Rock Frozen",
            "THE RECALL|o|Girder Derelict Racks Cables",
            "EVENT HORIZON|o|Wreckage Derelict Crystal Frozen",              // 100
        };

        static Growth Make(string name)
        {
            switch (name)
            {
                case "Crystal": return new CrystalGrowth();
                case "Ice": return new IceGrowth();
                case "Columns": return new ColumnGrowth();
                case "Dripstone": return new DripGrowth();
                case "Lava": return new LavaGrowth();
                case "Fulgurite": return new GlassGrowth();
                case "Rock": return new RockGrowth();
                case "Salt": return new SaltGrowth();
                case "Coral": return new CoralGrowth();
                case "Roots": return new RootGrowth();
                case "Bone": return new BoneGrowth();
                case "Kelp": return new KelpGrowth();
                case "Sinew": return new SinewGrowth();
                case "Fungus": return new ShelfGrowth();
                case "Pipes": return new PipeGrowth();
                case "Girder": return new GirderGrowth();
                case "Cables": return new CableGrowth();
                case "Masonry": return new MasonryGrowth();
                case "Wreckage": return new WreckGrowth();
                case "Frozen": return new FrozenGrowth();
                case "Clockwork": return new ClockGrowth();
                case "Racks": return new RackGrowth();
                case "Derelict": return new DerelictGrowth();
                default: Debug.LogError("[StarGyre] no outcrop is called " + name); return null;
            }
        }

        /// <summary>What grows in this stage.</summary>
        internal static bool Of(int stage, out OutcropSky sky, out string[] kinds)
        {
            sky = OutcropSky.Open;
            kinds = null;
            string title = Campaign.StageAt(stage)?.title;
            if (title == null) return false;
            foreach (string row in Table)
            {
                if (!row.StartsWith(title + "|", System.StringComparison.Ordinal)) continue;
                string[] p = row.Split('|');
                sky = p[1] == "r" ? OutcropSky.Round : p[1] == "w" ? OutcropSky.Walls : p[1] == "g" ? OutcropSky.Ground : OutcropSky.Open;
                kinds = p[2].Split(' ');
                return true;
            }
            Debug.LogWarning($"[StarGyre] stage {stage}, {title}, has no outcrops in the table");
            return false;
        }

        static int madeFor;
        static readonly Dictionary<string, Growth> made = new Dictionary<string, Growth>();
        /// <summary>One growth of each kind for the stage being flown: its coats are in that stage's colours.</summary>
        internal static Growth Kind(int stage, string name)
        {
            if (madeFor != stage) { made.Clear(); madeFor = stage; }
            Growth.ForStage(stage);
            if (!made.TryGetValue(name, out Growth g)) made[name] = g = Make(name);
            return g;
        }

        /// <summary>How much of the ring they take: more, the further into the campaign.</summary>
        static float Cover(int stage) => Mathf.Lerp(0.33f, 0.58f, stage / 100f);

        /// <summary>
        /// Put a stage's outcrops into its plain waves. They are the place itself reaching into the lane, so they keep coming for as long as a
        /// wave is fought (RSG-T353): two in each to begin with, up to four later on. A wave that comes with a hazard of its own, gold, and all
        /// from the boss on are let be.
        /// </summary>
        internal static void Between(LevelDef l, int stage)
        {
            if (!Of(stage, out _, out _)) return;
            var waves = new List<int>();
            for (int i = 0; i < l.Steps.Count && !(l.Steps[i] is BossStep); i++)
                if (l.Steps[i] is WaveStep w && w.Spec.Pattern.Trim('*').Length > 0 && !w.Spec.Bonus) waves.Add(i);
            if (waves.Count == 0) return;
            int n = 0;
            for (int k = 0; k < waves.Count; k++)
            {
                int many = Mathf.Clamp(Mathf.RoundToInt(Spec(l, waves[k]).TimeLimit / Mathf.Lerp(10f, 6.5f, stage / 60f)), 2, stage < 10 ? 2 : stage < 40 ? 3 : 4);
                l.Steps[waves[k]] = new OvergrownStep((WaveStep)l.Steps[waves[k]], stage, n, many, 11f / waves.Count);
                n += many;
            }
        }
        static WaveSpec Spec(LevelDef l, int i) => ((WaveStep)l.Steps[i]).Spec;

        /// <summary>The nth outcrop of a stage, its shapes ready.</summary>
        internal static Outcrop Send(Game g, int stage, int n, int shift = 0)
        {
            if (!Of(stage, out OutcropSky sky, out string[] kinds)) return null;
            Growth kind = Kind(stage, kinds[(n + shift) % kinds.Length]);
            int way = (n + stage) % 3;
            Outcrop.Lie lie = way == 0 ? Outcrop.Lie.Bank : way == 1 ? Outcrop.Lie.Gap : Outcrop.Lie.Pincer;
            // Over where the ship is, near enough: it has to be answered.
            return Outcrop.Launch(g, kind, lie, sky, g.Player.Angle + Random.Range(-0.35f, 0.35f), Cover(stage) + Random.Range(-0.04f, 0.04f));
        }

        /// <summary>-outcrops N: only these, in stage N's place.</summary>
        internal static bool Viewing;
    }

    /// <summary>A wave with outcrops standing in its way (RSG-T186).</summary>
    internal sealed class OvergrownStep : Step
    {
        readonly WaveStep wave;
        readonly int stage, first, many;
        readonly float most;        // seconds it may hold up what comes next
        public OvergrownStep(WaveStep wave, int stage, int first, int many, float most) { this.wave = wave; this.stage = stage; this.first = first; this.many = many; this.most = most; }
        public override bool HasWalls => true;

        public override IEnumerator Run(Game g)
        {
            OutcropSeed seed = OutcropSeed.Sow(g, stage, first, many);
            if (SelfTest.WallsOnly)
            {
                for (float t = 0f; t < 40f && seed != null && !seed.Dead && !g.ConsumeSkip(); t += Time.deltaTime) yield return null;
                yield break;
            }
            yield return wave.Run(g);
            if (seed != null) seed.Over = true;         // nothing more is sent; what is on its way comes
            for (float t = 0f; t < most && seed != null && !seed.Dead && !seed.Near && !g.ConsumeSkip(); t += Time.deltaTime) yield return null;
        }
    }

    /// <summary>
    /// Sends a wave's outcrops (RSG-T186): makes their shapes a little each frame, waits until nothing else holds the ring, lets one go, and
    /// after it the next. Nothing of it is seen or met.
    /// </summary>
    internal sealed class OutcropSeed : Hazard
    {
        const double Slice = 1.5;           // milliseconds a frame
        const float First = 1.2f, Gap = 2.5f;

        int stage, next, left;
        string[] kinds;
        float wait = First;
        IEnumerator<bool> work;
        Outcrop sent;
        readonly Stopwatch watch = new Stopwatch();
        internal bool Over;
        internal int Shift;                 // which kind goes with which number
        internal Outcrop Sent => sent;
        bool Coming => sent != null && !sent.Dead;
        /// <summary>What it sent is as good as by: the next thing in the stage takes longer than that to come.</summary>
        internal bool Near => !Coming || sent.Away < 45f;

        internal static OutcropSeed Sow(Game g, int stage, int first, int many)
        {
            var s = new GameObject("Outcrop Seed").AddComponent<OutcropSeed>();
            s.transform.SetParent(g.HazardRoot, false);
            s.stage = stage; s.next = first; s.left = many;
            Outcrops.Of(stage, out _, out s.kinds);
            g.AddHazard(s);
            return s;
        }

        public override bool Thrown => true;        // the radio's line is not about this
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;

        public override void Tick(float dt, Game game)
        {
            if (Coming) return;
            if (left <= 0 || Over || kinds == null) { Remove(); return; }
            wait -= dt;
            Growth kind = Outcrops.Kind(stage, kinds[(next + Shift) % kinds.Length]);
            if (kind == null) { Remove(); return; }
            if (!kind.Made)
            {
                work ??= kind.Ready();
                watch.Restart();
                while (watch.Elapsed.TotalMilliseconds < Slice)
                    if (!work.MoveNext()) { work = null; break; }
                return;
            }
            work = null;
            if (wait > 0f || !Free(game)) return;
            sent = Outcrops.Send(game, stage, next, Shift);
            next++;
            left--;
            wait = Gap;
        }

        /// <summary>Is the ring free, and the flight as usual?</summary>
        static bool Free(Game g)
        {
            Railscape rail = Railscape.I;
            if (rail == null || rail.Between || Mathf.Abs(rail.SpeedScale - 1f) > 0.15f) return false;
            if (g.Boss != null || g.InBonus || !g.Player.Alive || !g.Player.Controllable || RingClaim.Held) return false;
            for (int i = 0; i < g.HazardsView.Count; i++)
            {
                Hazard h = g.HazardsView[i];
                if (h == null || h.Dead || h.Thrown) continue;
                if (h is Outcrop || h is LifeRing || h is Dig) return false;
                for (int k = 0; k < 8; k++) if (h.Threatens(k * Tunnel.TwoPi / 8f, 9f)) return false;
            }
            return true;
        }
    }

    /// <summary>
    /// A stage's outcrops and nothing else (RSG-T186):
    ///   -outcrops 41      fly stage 41 with each of its kinds in every way they lie, one after another, then back to the title
    ///   -outcropTurns N   that many times over (default 1)
    ///   -outcropFly       the ship is flown for you, through the ways that are left; it shoots nothing
    /// With -shots DIR and -god as in any other run.
    /// </summary>
    public sealed class OutcropViewer : MonoBehaviour
    {
        int stage, turns = 1;
        bool fly;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-outcrops"), n = System.Array.IndexOf(args, "-outcropTurns");
            if (at < 0 || at + 1 >= args.Length || !int.TryParse(args[at + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int stage)) return;
            var v = new GameObject("Outcrop Viewer").AddComponent<OutcropViewer>();
            v.stage = Mathf.Clamp(stage, 1, Levels.Count);
            v.fly = System.Array.IndexOf(args, "-outcropFly") >= 0;
            if (n >= 0 && n + 1 < args.Length && int.TryParse(args[n + 1], out int t)) v.turns = Mathf.Max(1, t);
            Outcrops.Viewing = true;
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            LevelDef l = Levels.Get(stage - 1);
            if (l == null || !Outcrops.Of(stage, out _, out string[] kinds)) { Debug.LogWarning("[StarGyre] outcrops: there are none in stage " + stage); yield break; }
            Game g = Game.I;
            g.StartPlace(new LevelDef { Name = l.Name, Subtitle = l.Subtitle, Theme = l.Theme }, stage - 1);
            yield return new WaitForSeconds(1f);
            // The numbers run so that every kind lies every way.
            bool three = kinds.Length % 3 == 0;
            int all = (three ? 9 : kinds.Length * 3) * turns;
            for (int i = 0; i < all && g.State == Game.Mode.Playing; i++)
            {
                // With three kinds and three ways to lie the two would keep step, so the kind is asked for by itself.
                OutcropSeed s = OutcropSeed.Sow(g, stage, i, 1);
                if (three) s.Shift = i / 3;
                string met = null;
                float left = 40f;
                while (s != null && !s.Dead && left > 0f && g.State == Game.Mode.Playing)
                {
                    yield return null;
                    if (g.Paused) continue;
                    left -= Time.deltaTime;
                    if (Solid.Touched != null) met = Solid.Touched;
                    if (fly) Steer(g);
                }
                Debug.Log($"[StarGyre] outcrop {i + 1} of {all}: {(met == null ? "ship clear" : "touches " + met)}{(left <= 0f ? ", never came" : "")}");
            }
            if (g.State == Game.Mode.Playing) g.ToTitle();
            Outcrops.Viewing = false;
        }

        static void Steer(Game g)
        {
            if (g.Player == null || !g.Player.Alive) return;
            foreach (Hazard h in g.HazardsView)
            {
                if (!(h is Outcrop) || h.Dead) continue;
                float lane = h.LaneAt(g.Player.Angle);
                if (float.IsNaN(lane)) continue;
                g.Player.Drift(Mathf.Clamp(Tunnel.Delta(g.Player.Angle, lane) * 6f, -4f, 4f), Time.deltaTime);
            }
        }
    }
}
