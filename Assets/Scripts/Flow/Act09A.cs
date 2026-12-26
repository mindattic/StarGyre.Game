using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 81 to 85, the first half of act 9, LASTLIGHT (RSG-T120, RSG-T140): the city on the lip of the hole. Everything
    /// about them is wired from here, bosses included, so building one edits no shared file. Until a stage has a case below, the
    /// campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act09A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 81: return Arrivals();
                // 82  NEON MILE, boss LAWBRINGER (hand-made already, in Levels; a case here would replace it)
                case 83: return TheUndercity();
                case 84: return TheFallenSector();
                case 85: return TheHighWires();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Lawbringer>(82, "crosses the beams of its two long guns round the ring like scissors, open on one side that walks");
            BossCatalog.Add<HarbourGuard>(81, "shoves a whole ship broadside down the tunnel, with only its open hatch to go through");
            BossCatalog.Add<Basilisk>(83, "lights the batteries on its eight faces in the shape of the next volley, one beat ahead");
            BossCatalog.Add<Scavenger>(84, "strikes three times, and the third hits every slice but the one under its targeting lamp");
            BossCatalog.Add<Mirage>(85, "marks a safe place with a double of itself in light, and only the opposite one is safe");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);
        static SceneStep Show(Action<Game> begin, float wait = 0f) => new SceneStep(begin, wait);

        // ---------------------------------------------------------------- 81

        static LevelDef Arrivals()
        {
            LevelDef l = StageKit.Open(81);
            l.Theme.FogStart = 38f; l.Theme.FogEnd = 165f;
            // Each berth: which side its pier is on, what the arm is doing (r swings in, g swings away), what it carries.
            Hazard Arms(Game g, float every, params string[] rows) => DockArms.Create(g, every, rows);

            l.Add(Show(g => { CityAir.Create(g, CityAir.Kind.Harbour); Quays.Create(g); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "QQ3QQ3QQ3QQ3", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.6f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Docking arms - green is leaving, red is coming in", 2.3f));
            l.Add(Do(0.1f, g => Arms(g, 2.7f, "Lr1", "Rr1", "Lg1 Rr0")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "3Q33Q33Q33Q3", Also = "Decoy", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = 0.34f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Both berths are working - and that cargo breaks", 2f));
            l.Add(new TogetherStep(
                Do(0.4f, g => Arms(g, 2.35f, "Lr1 Rg1", "Lg2 Rr2", "Lr0 Rr0", "Rr1 Lg1", "Lr2 Rr0", "Lg1 Rr1")),
                new WaveStep(new WaveSpec { Pattern = "QQ4QQ4QQ", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.6f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 15f })));
            // The moment: a departures board a mile wide.
            l.Add(Show(g => DeparturesBoard.Create(g), 14f));
            StageKit.Breather(l, "The outer berths are empty - free points", 1.7f);
            l.Add(new BannerStep("", "Everything is coming in at once", 1.8f));
            l.Add(Do(0.1f, g => Arms(g, 2.2f, "Lr1 Rg1", "Rr1 Lg2", "Lr1 Rg0", "Lr2 Rr2", "Rr1 Lg1", "Lr0 Rr0", "Lr1 Rg1", "Rr1 Lg1")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "4Q3Q4Q3Q4Q3Q4Q3Q", Also = "RepairTender Charger", Streams = 4, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.4f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 81, "Harbour guns are tracking you");
            return l;
        }

        // ---------------------------------------------------------------- 83

        static LevelDef TheUndercity()
        {
            LevelDef l = StageKit.Open(83);
            l.Theme.Fog = new Color(0.1f, 0.15f, 0.25f);
            l.Theme.FogStart = 28f; l.Theme.FogEnd = 150f;
            // Each crossing: how high its deck is, and which side the train is on, over the deck, under it or both.
            Hazard Lines(Game g, float every, params string[] rows) => TransitDecks.Create(g, every, rows);

            l.Add(Show(g => CityAir.Create(g, CityAir.Kind.Rain)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "SNSNSNSNSNSN", Streams = 2, SpinTurns = -1.5f, EnterTime = 2.6f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Trains crossing - take the empty half", 2.2f));
            l.Add(Do(0.1f, g => Lines(g, 2.6f, "0Lx", "0Rx", "-5Lx")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "UUNUUNUUNUUN", Streams = 3, SpinTurns = 1.6f, EnterTime = 2.5f, FormationSpin = 0.34f, DiveEvery = 1.9f, FireEvery = 2.5f, ShotSpeed = 17.5f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Shop signs hang between the lines - shoot them down", 2f));
            l.Add(new TogetherStep(
                Do(0.4f, g => Lines(g, 2.3f, "s1", "3Lx", "-3Ru", "s4", "0Rx", "5Lu -5Ro")),
                new WaveStep(new WaveSpec { Pattern = "SSNSSNSS", Streams = 2, SpinTurns = -1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.6f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 15f })));
            // The moment: a lit window, and a third place laid.
            l.Add(Show(g => LitWindow.Create(g), 12f));
            StageKit.Breather(l, "Between timetables - free points", -1.7f);
            l.Add(new BannerStep("", "Rush hour, a hundred bridges deep", 1.8f));
            l.Add(Do(0.1f, g => Lines(g, 2.15f, "0Lx", "0Rx", "5Ru -5Lo", "s2", "-3Lx", "3Rx", "5Lu -5Ro", "0Lx", "0Rx")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "NUSUNUSUNUSUNUSU", Also = "Jammer Flanker", Streams = 4, SpinTurns = -1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.42f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 83, "Heavy contact - it is coming out from between the towers");
            return l;
        }

        // ---------------------------------------------------------------- 84

        static LevelDef TheFallenSector()
        {
            LevelDef l = StageKit.Open(84);
            l.Theme.Fog = new Color(0.2f, 0.1f, 0.14f);
            l.Theme.FogStart = 24f; l.Theme.FogEnd = 145f;
            // What is down across the way: G a girder, W power lines, at so far off the middle and so many degrees; B a salvage barge from L or R.
            Hazard Fallen(Game g, float every, params string[] rows) => FallenSpans.Create(g, every, rows);

            l.Add(Show(g => LinerRibs.Create(g)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "6SS6SS6SS", Streams = 3, SpinTurns = 1.4f, EnterTime = 2.6f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Girders and live wires down across the way", 2.2f));
            l.Add(Do(0.1f, g => Fallen(g, 2.4f, "G,4,0", "G,-4,20", "W,0,-35 W,5,-35", "G,-4,90")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "SS6SS6SS6SS6", Also = "Phalanx", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = 0.34f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Salvage barges in the gaps - they can be shot down", 2f));
            l.Add(new TogetherStep(
                Do(0.4f, g => Fallen(g, 2.3f, "G,5,15 B,L,-2", "W,-3,60 W,3,60", "G,-5,-15 B,R,3", "B,L,3 B,R,-4", "G,0,70", "G,5,-20 W,-4,-20")),
                new WaveStep(new WaveSpec { Pattern = "SSSSSSSSS", Streams = 3, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.6f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 15f })));
            // The moment: a man on a broken roof with a hand lamp.
            l.Add(Show(g => SignalRoof.Create(g), 12f));
            l.Add(new BannerStep("", "It won't stand much longer - watch the posts", 1.6f));
            l.Add(new GiveWayStep("LBRB", 2.5f));      // RSG-T301
            StageKit.Breather(l, "Slack water in the wreck - free points", 1.7f);
            l.Add(new BannerStep("", "The rest of it is still coming down", 1.8f));
            l.Add(Do(0.1f, g => Fallen(g, 2.1f, "G,5,10 G,-5,10", "B,R,2 W,-5,0", "G,0,-60", "W,-4,30 W,4,30", "G,-5,0 B,L,3", "G,5,80 G,-5,80", "B,L,-3 B,R,4", "G,0,35")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "6S6S6S6S6S6S6S", Also = "Spinner", Streams = 4, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.4f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 84, "Something black is stripping the wreck");
            return l;
        }

        // ---------------------------------------------------------------- 85

        static LevelDef TheHighWires()
        {
            LevelDef l = StageKit.Open(85);
            Theme open = StageKit.ThemeOf(Campaign.StageAt(85));
            open.Scenery = Biomes.Owned(85) ? Scenery.Antennas : Scenery.None; open.StarSpeed = 34f; open.FogStart = 60f; open.FogEnd = 300f;
            open.Background = new Color(0.02f, 0.03f, 0.085f); open.Fog = new Color(0.05f, 0.08f, 0.19f);
            // A bar to a row: T a tower, leaning in from L or R to so far short of the middle and so many degrees; C a cable car, on the fourth count.
            Hazard Wires(Game g, float every, params string[] rows) => LeaningTowers.Create(g, every, rows);

            l.Add(new WaveStep(new WaveSpec { Pattern = "3J3J3J3J3J3J", Streams = 2, SpinTurns = 1.6f, EnterTime = 2.4f, DiveEvery = 2f, FireEvery = 2.6f, ShotSpeed = 18f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Towers leaning in - and a cable car on every fourth count", 2.3f));
            l.Add(Do(0.1f, g => Wires(g, 1.55f, "T,L,2,16", "T,R,2,-14", "T,L,1,-18", "C,R,1", "T,R,1,20", "T,L,2,12", "T,R,2,16", "C,L,-1")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJ3JJ3JJ3JJ3", Streams = 3, SpinTurns = -1.7f, EnterTime = 2.4f, FormationSpin = 0.36f, DiveEvery = 1.8f, FireEvery = 2.4f, ShotSpeed = 18f, TimeLimit = 16f }));
            // The moment: the road runs out over open air.
            l.Add(new BannerStep("", "The road goes on into a gallery", 1.5f));
            l.Add(Show(g => RoadsEnd.Create(g, open), 17f));
            StageKit.Breather(l, "Nothing under you but light - free points", -1.8f, 14);
            l.Add(new BannerStep("", "The high towers - one, two, three, and the car", 1.9f));
            l.Add(new TogetherStep(
                Do(0.2f, g => Wires(g, 1.45f, "T,L,3,14 T,R,3,14", "T,R,1,-18", "T,L,1,18", "C,L,2", "T,R,3,-16 T,L,3,-16", "T,L,1,10", "T,R,1,-10", "C,R,-2", "T,L,2,22", "T,R,2,-22", "T,L,3,8 T,R,3,8", "C,L,1")),
                new WaveStep(new WaveSpec { Pattern = "3J3J3J", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.8f, FireEvery = 3f, ShotSpeed = 17.5f, TimeLimit = 15f })));
            l.Add(new WaveStep(new WaveSpec { Pattern = "J3J4J3J4J3J4J3J4", Also = "PackLeader Homer", Streams = 4, SpinTurns = 1.9f, TwoRings = true, EnterTime = 2.4f, FormationSpin = 0.44f, DiveEvery = 1.6f, FireEvery = 1.9f, ShotSpeed = 18.5f, TimeLimit = 20f }));
            StageKit.BossFight(l, 85, "Contact, no silhouette - do not trust what you see");
            return l;
        }
    }

    // ================================================================ shared

    /// <summary>What the stages of Lastlight and its machines are lettered and lit with.</summary>
    static class Lastlight
    {
        /// <summary>The city is behind you: what dressed it goes too.</summary>
        public static bool Behind => Railscape.I != null && Railscape.I.CurrentTheme.Scenery == Scenery.None;

        public static readonly Color Red = new Color(1f, 0.1f, 0.06f), Green = new Color(0.08f, 1f, 0.3f), Amber = new Color(1f, 0.58f, 0.14f), Teal = new Color(0.16f, 0.9f, 0.72f);

        // Five by seven dots to a letter, each row five bits, top row first.
        static readonly Dictionary<char, int[]> font = new Dictionary<char, int[]>
        {
            ['A'] = new[] { 14, 17, 17, 31, 17, 17, 17 }, ['B'] = new[] { 30, 17, 17, 30, 17, 17, 30 }, ['C'] = new[] { 14, 17, 16, 16, 16, 17, 14 }, ['D'] = new[] { 30, 17, 17, 17, 17, 17, 30 },
            ['E'] = new[] { 31, 16, 16, 30, 16, 16, 31 }, ['F'] = new[] { 31, 16, 16, 30, 16, 16, 16 }, ['G'] = new[] { 14, 17, 16, 23, 17, 17, 14 }, ['H'] = new[] { 17, 17, 17, 31, 17, 17, 17 },
            ['I'] = new[] { 14, 4, 4, 4, 4, 4, 14 }, ['K'] = new[] { 17, 18, 20, 24, 20, 18, 17 }, ['L'] = new[] { 16, 16, 16, 16, 16, 16, 31 }, ['M'] = new[] { 17, 27, 21, 21, 17, 17, 17 },
            ['N'] = new[] { 17, 25, 21, 19, 17, 17, 17 }, ['O'] = new[] { 14, 17, 17, 17, 17, 17, 14 }, ['P'] = new[] { 30, 17, 17, 30, 16, 16, 16 }, ['R'] = new[] { 30, 17, 17, 30, 20, 18, 17 },
            ['S'] = new[] { 15, 16, 16, 14, 1, 1, 30 }, ['T'] = new[] { 31, 4, 4, 4, 4, 4, 4 }, ['U'] = new[] { 17, 17, 17, 17, 17, 17, 14 }, ['V'] = new[] { 17, 17, 17, 17, 17, 10, 4 },
            ['W'] = new[] { 17, 17, 17, 21, 21, 27, 17 }, ['X'] = new[] { 17, 10, 4, 4, 4, 10, 17 }, ['Y'] = new[] { 17, 17, 10, 4, 4, 4, 4 },
            ['0'] = new[] { 14, 17, 19, 21, 25, 17, 14 }, ['1'] = new[] { 4, 12, 4, 4, 4, 4, 14 }, ['2'] = new[] { 14, 17, 1, 6, 8, 16, 31 }, ['3'] = new[] { 30, 1, 1, 14, 1, 1, 30 }, ['4'] = new[] { 2, 6, 10, 18, 31, 2, 2 },
            ['5'] = new[] { 31, 16, 30, 1, 1, 17, 14 }, ['6'] = new[] { 14, 16, 16, 30, 17, 17, 14 }, ['7'] = new[] { 31, 1, 2, 4, 4, 8, 8 }, ['8'] = new[] { 14, 17, 17, 14, 17, 17, 14 }, ['9'] = new[] { 14, 17, 17, 15, 1, 1, 14 }
        };

        /// <summary>A line of lamps spelling something, facing you, its left end at the origin and centred in height; pitch is from lamp to lamp.
        /// Down sets the letters one under another, as a shop sign has them.</summary>
        public static Mesh Words(string text, float pitch, bool down = false) => MeshKit.Keep($"words {text} {pitch} {down}", () =>
        {
            var k = new MeshKit();
            float h = pitch * 0.4f;
            for (int i = 0; i < text.Length; i++)
            {
                if (!font.TryGetValue(text[i], out int[] rows)) continue;
                for (int y = 0; y < 7; y++)
                    for (int x = 0; x < 5; x++)
                    {
                        if ((rows[y] >> (4 - x) & 1) == 0) continue;
                        var c = new Vector3((down ? x : i * 6 + x) * pitch, (3 - y - (down ? i * 8 : 0)) * pitch, 0f);
                        k.Quad(c + new Vector3(-h, -h), c + new Vector3(-h, h), c + new Vector3(h, h), c + new Vector3(h, -h), Vector3.back);
                    }
            }
            return k.Build("words");
        });

        /// <summary>A lattice boom along x from 0 to length: four chords, laced on every face.</summary>
        public static Mesh Lattice(float length, float wide, float thick, int bays) => MeshKit.Keep($"lattice {length} {wide} {thick} {bays}", () =>
        {
            var s = new Sculpt();
            float w = wide * 0.5f, step = length / bays;
            for (int i = 0; i < 4; i++) { float y = (i & 1) == 0 ? -w : w, z = (i & 2) == 0 ? -w : w; s.Beam(new Vector3(0f, y, z), new Vector3(length, y, z), thick); }
            for (int b = 0; b < bays; b++)
            {
                float x = b * step, n = x + step, f = b % 2 == 0 ? 1f : -1f;
                s.Beam(new Vector3(x, -w * f, -w), new Vector3(n, w * f, -w), thick * 0.6f);
                s.Beam(new Vector3(x, -w * f, w), new Vector3(n, w * f, w), thick * 0.6f);
                s.Beam(new Vector3(x, w, -w * f), new Vector3(n, w, w * f), thick * 0.6f);
                s.Beam(new Vector3(x, -w, -w * f), new Vector3(n, -w, w * f), thick * 0.6f);
                s.Beam(new Vector3(x, -w, -w), new Vector3(x, w, -w), thick * 0.7f);
            }
            return s.Done("lattice");
        });

        public static Transform Glow(Transform on, Vector3 at, Color c, float size, float strength) => MeshKit.Child(on, "Halo", Look.HaloCard, Look.Halo(c, strength), at, Vector3.zero, size).transform;

        public static bool InBox(Vector2 p, float x0, float x1, float y0, float y1, float hull) => p.x > x0 - hull && p.x < x1 + hull && p.y > y0 - hull && p.y < y1 + hull;
        public static Vector2 Turned(Vector2 p, float a) { float c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c); }
    }

    /// <summary>Rows made of the same few heavy things: each is welded once, before the first row, and copied after that.</summary>
    public abstract class Works9 : Stretch
    {
        readonly Dictionary<string, Transform> made = new Dictionary<string, Transform>();
        Transform shop;

        /// <summary>The whole ship as it is drawn, half across. The pilot is told of anything that comes within this; what kills is what is touched.</summary>
        protected static float Clear(float hull) => hull > HullHalf + 0.05f ? 1.35f : hull;

        protected Transform Copy(string key, Transform on, Action<Transform> build)
        {
            if (!made.TryGetValue(key, out Transform t))
            {
                if (shop == null) { shop = Smith.Node(transform, "Shop"); shop.gameObject.SetActive(false); }
                made[key] = t = Smith.Node(shop, key);
                build(t);
                Kitbash.Join(t);
            }
            Transform c = Instantiate(t, on, false);
            c.name = key;
            return c;
        }

        protected void Lay(float every, int n, Func<int, object> own)
        {
            float speed = Mathf.Max(1f, Brine.Rail);
            for (int i = 0; i < n; i++) Rows.Add(new Row { S = First + 6f + i * every * speed, N = i, Leg = i, Own = own(i) });
        }

        protected void OnDestroy() => Brine.Release(gameObject);
    }

    /// <summary>The air of the city: in the harbour, searchlights swinging through the haze; in the undercity, rain, and light from below.</summary>
    public sealed class CityAir : StageScene
    {
        public enum Kind { Harbour, Rain }
        const int Drops = 190, Shafts = 7;
        Kind kind;
        Mesh rain;
        readonly Vector3[] drop = new Vector3[Drops], verts = new Vector3[Drops * 4];
        readonly Transform[] shafts = new Transform[Shafts];
        readonly float[] shaftZ = new float[Shafts];

        public static void Create(Game g, Kind kind)
        {
            var a = Begin<CityAir>(g, "City Air");
            a.kind = kind;
            Color c = kind == Kind.Harbour ? new Color(0.75f, 0.82f, 1f) : Lastlight.Teal;
            for (int i = 0; i < Shafts; i++)
            {
                Color hue = kind == Kind.Rain && i % 3 == 1 ? Lastlight.Amber : c;
                a.shafts[i] = MeshKit.Child(a.transform, "Shaft", Beam(kind == Kind.Harbour ? 62f : 46f, kind == Kind.Harbour ? 5f : 11f), Look.Halo(hue, kind == Kind.Harbour ? 0.3f : 0.24f), Vector3.zero, Vector3.zero).transform;
                a.shaftZ[i] = Random.Range(10f, 130f);
            }
            if (kind != Kind.Rain) return;
            a.rain = new Mesh { name = "rain" };
            a.rain.MarkDynamic();
            var uv = new Vector2[Drops * 4]; var hues = new Color[Drops * 4]; var tris = new int[Drops * 6];
            for (int i = 0; i < Drops; i++)
            {
                a.drop[i] = new Vector3(Random.Range(-26f, 26f), Random.Range(-20f, 24f), Random.Range(-10f, 70f));
                for (int k = 0; k < 4; k++) { uv[i * 4 + k] = new Vector2(0.5f, 0.5f); hues[i * 4 + k] = k < 2 ? new Color(0.62f, 0.76f, 0.9f) : Color.black; }
                int[] q = { 0, 2, 1, 0, 3, 2 };
                for (int k = 0; k < 6; k++) tris[i * 6 + k] = i * 4 + q[k];
            }
            a.rain.vertices = a.verts; a.rain.uv = uv; a.rain.colors = hues; a.rain.triangles = tris;
            a.rain.bounds = new Bounds(new Vector3(0f, 0f, 40f), Vector3.one * 300f);
            MeshKit.Child(a.transform, "Rain", a.rain, Look.Particle(1f), Vector3.zero, Vector3.zero);
        }

        /// <summary>A long soft beam up y, bright at its foot, gone at its top and at both sides.</summary>
        static Mesh Beam(float length, float wide) => MeshKit.Keep($"city beam {length} {wide}", () =>
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j <= 6; j++)
                for (int i = 0; i <= 4; i++)
                {
                    float up = j / 6f, x = i / 2f - 1f;
                    v.Add(new Vector3(x * Mathf.Lerp(0.5f, wide, up), up * length, 0f));
                    c.Add(Color.white * ((1f - x * x) * (1f - up) * (1f - up)));
                    u.Add(new Vector2(0.5f, 0.5f));
                    if (i < 4 && j < 6) { int p = j * 5 + i; t.AddRange(new[] { p, p + 5, p + 1, p + 1, p + 5, p + 6 }); }
                }
            var m = new Mesh { name = "beam" };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        });

        protected override void Step(float dt)
        {
            if (Lastlight.Behind) { Destroy(gameObject); return; }
            for (int i = 0; i < Shafts; i++)
            {
                shaftZ[i] -= Rail * dt;
                if (shaftZ[i] < -10f) shaftZ[i] += 140f;
                float z = shaftZ[i], s = i % 2 == 0 ? -1f : 1f, seen = Mathf.Clamp01((130f - z) / 40f) * Mathf.Clamp01((z + 10f) / 24f);
                shafts[i].localPosition = Bend(z) + new Vector3(s * (15f + i % 3 * 5f), -22f, z);
                shafts[i].localRotation = Quaternion.Euler(0f, 0f, kind == Kind.Harbour ? Mathf.Sin(Age * 0.35f + i * 1.7f) * 32f - s * 8f : -s * 6f + 3f * Mathf.Sin(Age * 0.4f + i));
                shafts[i].localScale = new Vector3(seen, 1f, 1f);
            }
            if (rain == null) return;
            var fall = new Vector3(3f, -46f, 0f);
            Vector3 streak = (fall - Vector3.forward * Rail * 0.35f).normalized * 1.5f;
            for (int i = 0; i < Drops; i++)
            {
                Vector3 p = drop[i] + (fall - Vector3.forward * Rail) * dt;
                if (p.y < -20f) p.y += 44f;
                if (p.z < -12f) { p.z += 82f; p.x = Random.Range(-26f, 26f); }
                if (p.x > 26f) p.x -= 52f;
                drop[i] = p;
                const float w = 0.034f;
                verts[i * 4] = p - Vector3.right * w; verts[i * 4 + 1] = p + Vector3.right * w;
                verts[i * 4 + 2] = p - streak + Vector3.right * w * 0.4f; verts[i * 4 + 3] = p - streak - Vector3.right * w * 0.4f;
            }
            rain.vertices = verts;
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }

    // ================================================================ 81: the docks

    /// <summary>
    /// The outer berths: long booms on piers that stand in the city's edge. One coming in carries its ship right across its half of the lane
    /// and shows red; one going out shows green and is clear by the time you are there. Some carry cargo, box on box, which shoots away.
    /// </summary>
    public sealed class DockArms : Works9
    {
        sealed class Berth
        {
            public float Side, Tilt; public bool Red; public int Load; public Transform Boom;
            public readonly int[] Hp = { 5, 5, 5, 5, 5, 5 }; public readonly Transform[] Box = new Transform[6];
        }

        const float Pier = 21f, Away = 80f, Bare = 31f;        // where the booms turn; how far they swing off, in degrees; how long one without a load is
        static readonly Color Hull = new Color(1.35f, 1.2f, 1.05f);
        protected override float Deep => 5f;
        protected override float Early => 0.8f;

        public static DockArms Create(Game g, float every, string[] rows)
        {
            var d = Begin<DockArms>(g, "Docking Arms");
            d.Lay(every, rows.Length, i => Array.ConvertAll(rows[i].Split(' '), s => new Berth { Side = s[0] == 'L' ? -1f : 1f, Red = s[1] == 'r', Load = s[2] - '0', Tilt = Random.Range(-0.24f, 0.24f) }));
            foreach (string s in new[] { "ship", "cargo", "boom", "pier" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        // ---- shapes; the boom runs along -x from its pivot, and left-hand berths are the same turned over

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Kitbash.Job Grey(string part) => Kitbash.Of(part).Paint(Livery.Grey, new Color(0.6f, 0.62f, 0.72f), 0.4f);
            Material steel = Skins.Of(Surface.Plate, new Color(0.24f, 0.25f, 0.33f), 2.4f, 0.04f), iron = Skins.Of(Surface.Plate, new Color(0.12f, 0.12f, 0.17f), 1.6f, 0.04f), hazard = Skins.Of(Surface.Hazard, new Color(0.55f, 0.4f, 0.1f), 2f, 0.08f);
            void Along(string part, Vector3 size, Vector3 at) => Grey(part).Fill(size.x, size.y, size.z).Put(t, at, new Vector3(0f, -90f, 0f));
            if (key == "boom" || key == "ship" || key == "cargo")
            {
                float length = key == "boom" ? Bare - 1.4f : 11f;
                MeshKit.Child(t, "Lattice", Lastlight.Lattice(length, 1.7f, 0.26f, key == "boom" ? 13 : 5), steel, new Vector3(-length, 0f, 0f), Vector3.zero);
                MeshKit.Child(t, "Drum", Foundry.Lathe("dock drum", 16, new Vector2(-2f, 0f), new Vector2(-2f, 1.5f), new Vector2(-1.7f, 1.9f), new Vector2(1.7f, 1.9f), new Vector2(2f, 1.5f), new Vector2(2f, 0f)), iron, Vector3.zero, Vector3.zero);
                Along("StriderOx_Support", new Vector3(3f, 2.6f, 3f), new Vector3(3f, 0f, 0f));       // the counterweight
                Along("HyperFalcon_Engine", new Vector3(1.5f, 1.7f, 3.4f), new Vector3(-2.8f, 1.3f, 0f));
                for (int i = 0; i < 4; i++) Along("Bridge_TurretLock", new Vector3(1.2f, 0.8f, 0.7f), new Vector3(-length * (0.25f + i * 0.2f), -1.2f, 0f));
                MeshKit.Child(t, "Hose", Foundry.Rod("dock hose" + key, 6, 0.16f, 0.16f, new Vector3(-1f, 1f, -1.1f), new Vector3(-length * 0.3f, -0.3f, -1.4f), new Vector3(-length * 0.6f, 0.5f, -1.2f), new Vector3(-length, -0.2f, -1.1f)), iron, Vector3.zero, Vector3.zero);
            }
            if (key == "boom")
            {
                // The clamp at its end, open and empty.
                Along("Storage_Clamp", new Vector3(3.6f, 2f, 3.4f), new Vector3(-Bare + 0.9f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(t, "Jaw", Foundry.Rod("dock jaw" + s, 6, 0.42f, 0.1f, new Vector3(0f, s * 0.8f, 0f), new Vector3(-0.9f, s * 1.5f, 0f), new Vector3(-1.9f, s * 1.3f, 0f), new Vector3(-2.4f, s * 0.7f, 0f)), hazard, new Vector3(-Bare + 0.6f, 0f, 0f), Vector3.zero);
            }
            if (key == "ship")
            {
                // A freighter, bow on, upright in the cradle: two decks of hull, a bridge across the top, holds along the flanks.
                var at = new Vector3(-15.6f, 0f, 0f);
                var bow = new Vector3(0f, 180f, 0f);
                Kitbash.Job Skin(string part) => Kitbash.Of(part).Paint(Livery.Grey, Hull, 1.5f);
                Skin("GalacticLeopard_Main_Engine").Fill(8.6f, 13.6f, 9f).Put(t, at + new Vector3(0f, -0.6f, 1f), bow);
                Skin("VoidWhale_Main_End").Fill(10f, 6f, 9.4f).Put(t, at + new Vector3(0f, -4.4f, 0.4f), bow);
                Skin("VoidWhale_Main_End").Fill(9.6f, 5f, 8f).Put(t, at + new Vector3(0f, 1.5f, 0f), bow);
                Kitbash.Of("VoidWhale_Parts_Bridge").Paint(Livery.Grey, Hull, 2.4f).Fill(8.2f, 3.2f, 6f).Put(t, at + new Vector3(0f, 5.9f, 0.2f), bow);
                for (int s = -1; s <= 1; s += 2)
                {
                    Skin("GalacticLeopard_Parts_Fender").Fill(2.2f, 3f, 8.6f).Mirror(s < 0).Put(t, at + new Vector3(s * 4.2f, -1.6f, 0f), bow);
                    Skin("Storage_Tank").Fill(1.5f, 1.5f, 4f).Put(t, at + new Vector3(s * 3.1f, 4.1f, -1.6f), bow);
                }
                Skin("Storage_AntennaShort").Tall(2.6f).Put(t, at + new Vector3(1.6f, 8.4f, 1f), Vector3.zero);
                // The cradle: two hooped arms that go right round it.
                for (int s = -1; s <= 1; s += 2)
                {
                    MeshKit.Child(t, "Cradle", Foundry.Rod("dock cradle" + s, 6, 0.55f, 0.4f, new Vector3(-9.4f, 0f, 0f), new Vector3(-10f, s * 4.5f, -1f), new Vector3(-11.5f, s * 7.6f, -1.4f), new Vector3(-15.4f, s * 8.2f, -1.4f), new Vector3(-19f, s * 7.7f, -1.4f)), hazard, Vector3.zero, Vector3.zero);
                    Along("Bridge_TurretLock", new Vector3(2f, 1.4f, 1.6f), new Vector3(-15.4f, s * 7.8f, -1.3f));
                }
            }
            if (key == "cargo")
            {
                for (int s = -1; s <= 1; s++) MeshKit.Child(t, "Rail", Foundry.Hull("dock pallet", new Foundry.Rib(-1.4f, 9.6f, 0.4f, 0.1f), new Foundry.Rib(1.4f, 9.6f, 0.4f, 0.1f)), iron, new Vector3(-15.4f, s * 4.4f - 2.1f, 0.5f), Vector3.zero);
                MeshKit.Child(t, "Mast", MeshKit.Box(new Vector3(0.6f, 14.4f, 0.6f)), steel, new Vector3(-10.7f, 0f, 0.6f), Vector3.zero);
                MeshKit.Child(t, "Tie", MeshKit.Box(new Vector3(0.35f, 14f, 0.35f)), steel, new Vector3(-15.4f, 0f, 1.6f), Vector3.zero);
            }
            if (key == "pier")
            {
                // It stands in the city: a tower of stacked modules, a control cabin, gantries running back into the buildings.
                Grey("Bridge_Pillar").Fill(6f, 7f, 6f).Put(t, new Vector3(3.8f, 0f, 1f));
                Grey("Storage_Bridge").Fill(5f, 4f, 5f).Put(t, new Vector3(4.4f, 5.2f, 0f), new Vector3(0f, 180f, 0f));
                for (int i = 0; i < 4; i++) Grey("Cylinderical_CoreTall").Fill(4.4f, 4.4f, 9f).Put(t, new Vector3(4.6f, -7.6f - i * 8.6f, 1.6f), new Vector3(90f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2) Grey("Hangars_Beam").Fill(1.4f, 40f, 1.6f).Put(t, new Vector3(2.4f + s * 0.4f, -20f, 1.6f + s * 2.6f));
                for (int i = 0; i < 2; i++) MeshKit.Child(t, "Gantry", Lastlight.Lattice(24f, 2f, 0.3f, 8), steel, new Vector3(5f, -4f + i * 7f, 3f), Vector3.zero);
                MeshKit.Child(t, "Stripe", MeshKit.Box(new Vector3(0.4f, 5f, 4.6f)), hazard, new Vector3(0.7f, 0f, 2.4f), Vector3.zero);
            }
        });

        protected override void Build(Row r)
        {
            foreach (Berth b in (Berth[])r.Own)
            {
                Transform side = Smith.Node(r.T, "Berth");
                side.localRotation = Quaternion.Euler(0f, 0f, b.Tilt * Mathf.Rad2Deg);
                side.localScale = new Vector3(b.Side, 1f, 1f);
                Transform foot = Smith.Node(side, "Foot", new Vector3(Pier, 0f, 0f));
                foot.localRotation = Quaternion.Euler(0f, 0f, -b.Side * b.Tilt * Mathf.Rad2Deg);
                Part("pier", foot);
                b.Boom = Smith.Node(side, "Boom", new Vector3(Pier, 0f, 0f));
                Part(b.Load == 0 ? "boom" : b.Load == 1 ? "ship" : "cargo", b.Boom);
                if (b.Load == 2)
                    for (int i = 0; i < 6; i++)
                    {
                        var hue = new[] { new Color(0.85f, 0.42f, 0.32f), new Color(0.45f, 0.62f, 0.85f), new Color(0.8f, 0.68f, 0.4f), new Color(0.5f, 0.75f, 0.66f) }[(i * 3 + r.N) % 4];
                        b.Box[i] = Kitbash.Of(i % 2 == 0 ? "GalacticLeopard_Parts_Cargo" : "Storage_Passage").Fill(4.5f, 4f, 5f).Paint(Livery.Grey, hue, 0.2f).Put(b.Boom, BoxAt(i), new Vector3(0f, 180f, 0f));
                    }
                Color c = b.Red ? Lastlight.Red : Lastlight.Green;
                for (int i = 0; i < 5; i++) MeshKit.Child(b.Boom, "Lamp", MeshKit.Octa(0.34f, 0.34f, 0.34f), Look.Glow(c, 2.4f), new Vector3(-2f - i * (b.Load == 0 ? 6.6f : 2.1f), 0f, -1.2f), Vector3.zero);
                Lastlight.Glow(b.Boom, new Vector3(-6f, 0f, -1.8f), c, 9f, 0.5f);
                // The signal over the control cabin.
                MeshKit.Child(foot, "Signal", MeshKit.Prism(12, 1.1f, 0.4f), Look.Glow(c, 2f), new Vector3(1.6f, 4.8f, -2.6f), Vector3.zero);
                MeshKit.Child(foot, "Hood", Foundry.Lathe("dock hood", 12, new Vector2(0.4f, 1.6f), new Vector2(-0.7f, 1.5f), new Vector2(-0.7f, 1.3f), new Vector2(0.4f, 1.3f)), Look.Lit(new Color(0.06f, 0.06f, 0.08f)), new Vector3(1.6f, 4.8f, -2.6f), Vector3.zero);
                Lastlight.Glow(foot, new Vector3(1.6f, 4.8f, -3.1f), c, 8f, 0.7f);
            }
        }

        static Vector3 BoxAt(int i) => new Vector3(-13.2f - i % 2 * 4.6f, (i / 2 - 1) * 4.4f, -0.4f);

        /// <summary>How far it is swung, in degrees, this long before you are level with it.</summary>
        static float Swing(Berth b, float t) => b.Red ? Away * (1f - Tunnel.EaseInOut(Mathf.InverseLerp(3.1f, 1.1f, t))) : -Away * Tunnel.EaseInOut(Mathf.InverseLerp(2.7f, 0.7f, t));

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            foreach (Berth b in (Berth[])r.Own)
            {
                float sway = Mathf.Sin(Clock * 1.7f + b.Side) * 0.25f;
                b.Boom.localRotation = Quaternion.Euler(0f, 0f, Swing(b, t) + sway);
            }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            foreach (Berth b in (Berth[])r.Own)
            {
                Vector2 u = In(b, p, r.Rise - later);
                if (b.Load == 0) { if (Lastlight.InBox(u, -Bare - 1.6f, 0f, -0.95f, 0.95f, hull) || Lastlight.InBox(u, -Bare - 1.4f, -Bare + 2f, -1.4f, 1.4f, hull)) return true; continue; }
                if (Lastlight.InBox(u, -11f, 0f, -0.95f, 0.95f, hull)) return true;
                if (b.Load == 1 && Lastlight.InBox(u, -20.2f, -10.8f, -7f, 7.2f, hull)) return true;
                if (b.Load == 2) for (int i = 0; i < 6; i++) if (b.Hp[i] > 0 && OnBox(u, i, hull)) return true;
            }
            return false;
        }

        static bool OnBox(Vector2 u, int i, float hull) { Vector3 c = BoxAt(i); return Lastlight.InBox(u, c.x - 2.2f, c.x + 2.2f, c.y - 1.95f, c.y + 1.95f, hull); }

        /// <summary>The place as the boom sees it: along -x from its pivot.</summary>
        static Vector2 In(Berth b, Vector2 p, float t)
        {
            Vector2 q = Lastlight.Turned(p, -b.Tilt);
            q.x = q.x * b.Side - Pier;
            return Lastlight.Turned(q, -Swing(b, t) * Mathf.Deg2Rad);
        }

        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game)
        {
            foreach (Berth b in (Berth[])r.Own)
                for (int i = 0; b.Load == 2 && i < 6; i++)
                {
                    if (b.Hp[i] <= 0 || !OnBox(In(b, p, t), i, 0.1f)) continue;
                    if ((b.Hp[i] -= damage) > 0) { Vfx.I.Impact(at, false); return true; }
                    b.Box[i].gameObject.SetActive(false);
                    Vfx.I.Fireball(at, 1.6f, Lastlight.Amber);
                    Effects.I.Debris(at, new Color(0.5f, 0.4f, 0.32f), 9, 1.7f);
                    AudioHub.I.Play(Sfx.Boom, 0.6f, 0.8f);
                    game.AddScore(100, at);
                    return true;
                }
            return Hits(r, p, 0.05f, 0f);
        }
    }

    /// <summary>What lies along the lane at the outer berths: freighters moored either side under portal cranes, and tugs going about.</summary>
    public sealed class Quays : StageScene
    {
        const int Berths = 10, Cranes = 3;
        const float Span = 250f;
        readonly Transform[] ships = new Transform[Berths], cranes = new Transform[Cranes], tugs = new Transform[5];
        readonly float[] at = new float[Berths + Cranes + 5];

        public static void Create(Game g)
        {
            var q = Begin<Quays>(g, "Quays");
            Material steel = Skins.Of(Surface.Plate, new Color(0.24f, 0.25f, 0.33f), 2.4f, 0.04f), hazard = Skins.Of(Surface.Hazard, new Color(0.5f, 0.37f, 0.1f), 2f, 0.06f);
            for (int i = 0; i < Berths; i++)
            {
                Transform t = q.ships[i] = Smith.Node(q.transform, "Moored");
                Color hue = new[] { new Color(1.1f, 1f, 0.95f), new Color(0.8f, 0.95f, 1.2f), new Color(1.15f, 0.72f, 0.6f) }[i % 3];
                Kitbash.Job Of(string part, float lights = 1.4f) => Kitbash.Of(part).Paint(Livery.Grey, hue, lights);
                Vector3 nose = i % 4 < 2 ? new Vector3(0f, 180f, 0f) : Vector3.zero;
                Transform h = Smith.Node(t, "Hull");
                h.localRotation = Quaternion.Euler(nose);
                Of("VoidWhale_Main_Body").Fill(5.4f, 4.4f, 17f).Put(h, new Vector3(0f, 0f, 3f));
                Of("GalacticLeopard_Main_Forepart").Fill(4.8f, 3.4f, 9f).Put(h, new Vector3(0f, -0.2f, 14.5f));
                Of("GalacticLeopard_Parts_ControlRoom", 2.2f).Fill(4.6f, 3f, 5f).Put(h, new Vector3(0f, 3.2f, i % 2 == 0 ? -1f : 6f));
                for (int k = 0; k < 2; k++) Of("GalacticLeopard_Parts_Cargo").Fill(4.4f, 2f, 3.6f).Put(h, new Vector3(0f, 2.8f, (i % 2 == 0 ? 6f : -4f) + k * 4.2f));
                for (int e = -1; e <= 1; e += 2) Of("Cylinderical_Thruster").Fill(2.6f, 2.6f, 3.4f).Put(h, new Vector3(e * 1.4f, 0f, -6.6f));
                Kitbash.Join(t);
                q.at[i] = -20f + i * Span / Berths;
            }
            for (int i = 0; i < Cranes; i++)
            {
                // A portal crane astride the lane: two braced legs, a double girder over your head, a trolley with nothing on it.
                Transform t = q.cranes[i] = Smith.Node(q.transform, "Portal crane");
                for (int z = -1; z <= 1; z += 2) MeshKit.Child(t, "Girder", Lastlight.Lattice(46f, 2f, 0.28f, 16), steel, new Vector3(-23f, 17.5f, z * 2.2f), Vector3.zero);
                for (int s = -1; s <= 1; s += 2)
                    for (int z = -1; z <= 1; z += 2) MeshKit.Child(t, "Leg", Lastlight.Lattice(42f, 1.7f, 0.28f, 14), steel, new Vector3(s * 17.6f, 17f, z * 2.6f), new Vector3(0f, 0f, -90f + s * 3f));
                Kitbash.Of("Bridge_Pillar").Fill(4.4f, 2.6f, 5.4f).Paint(Livery.Grey, new Color(0.8f, 0.84f, 1f), 1.4f).Put(t, new Vector3(i * 6f - 7f, 19.6f, 0f));
                MeshKit.Child(t, "Beam", MeshKit.Box(new Vector3(30f, 0.5f, 0.3f)), hazard, new Vector3(0f, 16.2f, -3.4f), Vector3.zero);
                Kitbash.Join(t);
                for (int k = -2; k <= 2; k++) { MeshKit.Child(t, "Lamp", MeshKit.Prism(10, 0.42f, 0.3f), Look.Glow(new Color(0.8f, 0.9f, 1f), 1.7f), new Vector3(k * 6.4f, 15.8f, -3.4f), new Vector3(60f, 0f, 0f)); Lastlight.Glow(t, new Vector3(k * 6.4f, 15.7f, -3.8f), new Color(0.6f, 0.75f, 1f), 5f, 0.4f); }
                q.at[Berths + i] = 60f + i * Span / Cranes;
            }
            for (int i = 0; i < 5; i++)
            {
                Transform t = q.tugs[i] = Smith.Node(q.transform, "Tug");
                Kitbash.Of("StriderOx_Core").Fill(1.7f, 1.8f, 4.4f).Paint(Livery.Grey, new Color(1f, 0.75f, 0.45f), 1.4f).Put(t);
                Kitbash.Of("StriderOx_Cockpit").Fill(1.3f, 1.4f, 2f).Paint(Livery.Grey, new Color(0.9f, 0.9f, 1f), 2f).Put(t, new Vector3(0f, 1f, 1.2f));
                for (int e = -1; e <= 1; e += 2) MeshKit.Child(t, "Drive", MeshKit.Prism(10, 0.4f, 0.2f), Look.Glow(new Color(0.4f, 0.75f, 1f), 2f), new Vector3(e * 0.6f, 0f, -2.25f), Vector3.zero);
                q.at[Berths + Cranes + i] = i * Span / 5f;
            }
        }

        protected override void Step(float dt)
        {
            if (Lastlight.Behind) { Destroy(gameObject); return; }
            for (int i = 0; i < at.Length; i++)
            {
                bool tug = i >= Berths + Cranes;
                at[i] -= Rail * dt * (tug ? (i % 2 == 0 ? 1.5f : 0.55f) : 1f);
                if (at[i] < -32f) at[i] += Span;
                float z = at[i];
                Transform t = i < Berths ? ships[i] : tug ? tugs[i - Berths - Cranes] : cranes[i - Berths];
                Vector3 to = Bend(z + 3f) - Bend(z);
                float s = i % 2 == 0 ? -1f : 1f;
                Vector3 off = i < Berths ? new Vector3(s * 14.6f, -9.5f + i % 3 * 7.5f + Mathf.Sin(Age * 0.6f + i) * 0.35f, 0f) : tug ? new Vector3(s * 12.5f, 12f + i % 3, 0f) : Vector3.zero;
                t.localPosition = Bend(z) + off + new Vector3(0f, 0f, z);
                t.localRotation = Quaternion.LookRotation(new Vector3(to.x, to.y, 3f)) * Quaternion.Euler(0f, tug && i % 2 == 0 ? 180f : 0f, i < Berths ? Mathf.Sin(Age * 0.5f + i * 2f) * 1.5f : 0f);
            }
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }

    /// <summary>
    /// The moment of stage 81: a departures board from one side of the city to the other. The lane slows under it. As you come up to it every
    /// line turns over, one after another, and says the same thing.
    /// </summary>
    public sealed class DeparturesBoard : StageScene
    {
        static readonly string[,] Lines = { { "0540", "MERROW" }, { "0615", "THE RIM" }, { "0655", "HIGH WATER" }, { "0730", "THE WORKS" }, { "0900", "ALL OTHERS" } };
        const float Pitch = 0.44f, Row = 3.75f;
        readonly Transform[] was = new Transform[5], now = new Transform[5];
        readonly float[] turn = new float[5];
        float z = 175f;

        public static void Create(Game g)
        {
            var b = Begin<DeparturesBoard>(g, "Departures");
            Transform t = b.transform;
            Material iron = Skins.Of(Surface.Plate, new Color(0.1f, 0.1f, 0.16f), 4f, 0.04f), steel = Skins.Of(Surface.Plate, new Color(0.24f, 0.24f, 0.34f), 3f, 0.04f);
            Transform frame = Smith.Node(t, "Frame");
            void Bar(Vector3 at, Vector3 size, Material m) => MeshKit.Child(frame, "Bar", MeshKit.Box(size), m, at, Vector3.zero);
            Bar(new Vector3(0f, 21.6f, 1.2f), new Vector3(76f, 23.6f, 1.2f), iron);
            for (int i = 0; i <= 6; i++) Bar(new Vector3(0f, 10.2f + i * Row, 0.2f), new Vector3(77f, i == 0 || i == 6 ? 0.9f : 0.24f, 0.9f), steel);
            for (int i = 0; i <= 4; i++) MeshKit.Child(frame, "Brace", Lastlight.Lattice(24f, 2f, 0.3f, 7), steel, new Vector3(-37f + i * 18.5f, 9.5f, 3f), new Vector3(0f, 0f, 90f));
            for (int s = -1; s <= 1; s += 2)
            {
                // It stands on two towers of its own, in among the others.
                for (int k = 0; k < 4; k++) Kitbash.Of("Bridge_ModuleShort").Fill(9f, 10f, 17f).Paint(Livery.Grey, new Color(0.45f, 0.47f, 0.62f), 1f).Put(frame, new Vector3(s * 34f, -30f + k * 13f, 3f), new Vector3(90f, 0f, 0f));
                for (int k = 0; k < 5; k++) Kitbash.Of("StarSparrow_Thruster").Fill(1.6f, 1.6f, 1.4f).Paint(Livery.Grey, new Color(0.4f, 0.4f, 0.5f), 0f).Put(frame, new Vector3(s * (5f + k * 7.6f), 34.2f, -1.2f), new Vector3(50f, 180f, 0f));
            }
            Kitbash.Join(frame);
            Material amber = Look.Glow(Lastlight.Amber, 2.1f), red = Look.Glow(Lastlight.Red, 3f), white = Look.Glow(new Color(0.75f, 0.85f, 1f), 1.3f);
            MeshKit.Child(t, "Title", Lastlight.Words("DEPARTURES", 0.44f), white, new Vector3(-35f, 30.9f, -0.6f), Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                float y = 27.1f - i * Row;
                MeshKit.Child(t, "Time", Lastlight.Words(Lines[i, 0], Pitch), amber, new Vector3(-35f, y, -0.6f), Vector3.zero);
                MeshKit.Child(t, "Place", Lastlight.Words(Lines[i, 1], Pitch), amber, new Vector3(-21f, y, -0.6f), Vector3.zero);
                b.was[i] = MeshKit.Child(t, "Was", Lastlight.Words(i == 4 ? "HELD" : "ON TIME", Pitch), amber, new Vector3(10.5f, y, -0.6f), Vector3.zero).transform;
                b.now[i] = MeshKit.Child(t, "Now", Lastlight.Words("CANCELLED", Pitch), red, new Vector3(10.5f, y, -0.6f), Vector3.zero).transform;
            }
            b.Step(0f);
        }

        protected override void Step(float dt)
        {
            z -= Rail * dt;
            float slow = Mathf.Clamp01((165f - z) / 20f) * Mathf.Clamp01((z - 38f) / 25f);
            if (Railscape.I != null) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.3f, slow);
            transform.localPosition = Bend(z) + new Vector3(0f, 0f, z);
            for (int i = 0; i < 5; i++)
            {
                float t = Mathf.Clamp01((132f - i * 10f - z) / 6f);
                if (t > 0f && turn[i] <= 0f) AudioHub.I.Play(Sfx.Flick, 0.7f, 0.55f + i * 0.04f);
                turn[i] = t;
                was[i].localScale = new Vector3(1f, Mathf.Max(0.001f, 1f - t * 2f), 1f);
                now[i].localScale = new Vector3(1f, Mathf.Max(0.001f, t * 2f - 1f), 1f);
            }
            if (z < -30f) Destroy(gameObject);
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; Brine.Release(gameObject); }
    }

    // ================================================================ 83: the undercity

    /// <summary>
    /// Transit lines crossing at every height, each with its train: over the deck, slung under it, or both, always on one half. The deck itself
    /// is iron from wall to wall. Between them hang shop signs, which shots bring down.
    /// </summary>
    public sealed class TransitDecks : Works9
    {
        sealed class Deck { public float Y, Side; public bool Over, Under; public Transform Top, Low; }
        sealed class Line { public readonly List<Deck> Decks = new List<Deck>(); public int Signs = -1; public float Tilt; public readonly int[] Hp = { 9, 9, 9, 9 }; public readonly Transform[] Sign = new Transform[4]; }

        const float Tall = 6.9f, TrainLong = 19f, Near = 1.3f, Pace = 15f;       // of a train: height, length, how near the middle its end is when you are level, speed
        static readonly string[] Names = { "ROOMS", "HOT FOOD", "PAWN", "DAY CREW" };
        static readonly Color[] Neon = { new Color(1f, 0.2f, 0.42f), new Color(1f, 0.62f, 0.14f), new Color(0.12f, 0.85f, 1f), new Color(0.35f, 1f, 0.5f) };
        protected override float Deep => 1.9f;

        public static TransitDecks Create(Game g, float every, string[] rows)
        {
            var d = Begin<TransitDecks>(g, "Transit Lines");
            d.Lay(every, rows.Length, i => Read(rows[i], i));
            foreach (string s in new[] { "deck", "tram", "slung", "wires" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        static Line Read(string s, int i)
        {
            var l = new Line { Tilt = Random.Range(-0.16f, 0.16f) };
            if (s[0] == 's') { l.Signs = s[1] - '0'; return l; }
            foreach (string one in s.Split(' '))
            {
                char how = one[one.Length - 1];
                l.Decks.Add(new Deck { Y = int.Parse(one.Substring(0, one.Length - 2)), Side = one[one.Length - 2] == 'L' ? -1f : 1f, Over = how != 'u', Under = how != 'o' });
            }
            if (l.Decks.Count > 1) l.Tilt *= 0.4f;
            return l;
        }

        // ---- shapes, lying along x with the middle of the ring at 0

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material iron = Skins.Of(Surface.Plate, new Color(0.13f, 0.15f, 0.2f), 2.2f, 0.04f), rust = Skins.Of(Surface.Plate, new Color(0.3f, 0.19f, 0.14f), 2.8f, 0.04f), stone = Skins.Of(Surface.Stone, new Color(0.3f, 0.33f, 0.4f), 6f, 0.04f);
            Material warm = Look.Glow(new Color(1f, 0.74f, 0.4f), 1.1f), cool = Look.Glow(Lastlight.Teal, 1.2f);
            if (key == "deck")
            {
                // A plate girder bridge: two deep webs with stiffeners, sleepers, rails, cables, and stone towers either side with an arch to them.
                var s = new Sculpt();
                for (int z = -1; z <= 1; z += 2)
                {
                    s.Box(new Vector3(0f, 0f, z * 1.7f), new Vector3(104f, 0.86f, 0.2f)).Box(new Vector3(0f, 0.45f, z * 1.7f), new Vector3(104f, 0.14f, 0.6f)).Box(new Vector3(0f, -0.45f, z * 1.7f), new Vector3(104f, 0.14f, 0.6f));
                    s.Box(new Vector3(0f, 0.5f, z * 0.75f), new Vector3(104f, 0.2f, 0.16f));
                    for (int i = -25; i <= 25; i++) s.Box(new Vector3(i * 2f, 0f, z * 1.84f), new Vector3(0.16f, 0.8f, 0.16f));
                }
                for (int i = -40; i <= 40; i++) s.Box(new Vector3(i * 1.25f, 0.3f, 0f), new Vector3(0.4f, 0.16f, 3.2f));
                MeshKit.Child(t, "Girders", s.Done("transit deck"), rust, Vector3.zero, Vector3.zero);
                for (int e = -1; e <= 1; e += 2)
                {
                    MeshKit.Child(t, "Tower", Foundry.Hull("transit tower", new Foundry.Rib(-52f, 9f, 8f, 1.6f), new Foundry.Rib(-3f, 6.4f, 6f, 1.2f), new Foundry.Rib(-1.6f, 7.8f, 7.4f, 1.2f), new Foundry.Rib(-0.6f, 7.8f, 7.4f, 1.2f)), stone, new Vector3(e * 22f, 0f, 0f), new Vector3(-90f, 0f, 0f));
                    MeshKit.Child(t, "Knee", Foundry.Rod("transit knee" + e, 6, 0.5f, 0.4f, new Vector3(e * 19f, -8f, 0f), new Vector3(e * 17.6f, -4.4f, 0f), new Vector3(e * 14.4f, -1.6f, 0f), new Vector3(e * 11.4f, -0.5f, 0f)), iron, Vector3.zero, Vector3.zero);
                    Kitbash.Of("Bridge_AntennaBase").Fill(2.6f, 8f, 3f).Paint(Livery.Grey, new Color(0.5f, 0.56f, 0.7f), 0.6f).Put(t, new Vector3(e * 21f, 4.2f, 0f));
                    for (int k = 0; k < 3; k++) MeshKit.Child(t, "Pipe", Foundry.Rod("transit pipe" + e + k, 6, 0.18f, 0.18f, new Vector3(e * 46f, -1f - k * 0.5f, -2f), new Vector3(e * 26f, -1f - k * 0.5f, -2.2f), new Vector3(e * 18.6f, -2f - k * 0.6f, -3.4f), new Vector3(e * 18.6f, -40f, -3.8f)), iron, Vector3.zero, Vector3.zero);
                }
                for (int i = -5; i <= 5; i++) MeshKit.Child(t, "Lamp", MeshKit.Octa(0.16f, 0.24f, 0.16f), cool, new Vector3(i * 4.4f, -0.72f, -1.7f), Vector3.zero);
            }
            if (key == "tram" || key == "slung")
            {
                // Two double-deck cars end to end, coupled by a bellows; the slung ones hang from their bogies.
                bool slung = key == "slung";
                float foot = slung ? -Tall - 0.4f : 0.5f;
                Material body = Skins.Of(Surface.Plate, slung ? new Color(0.22f, 0.3f, 0.36f) : new Color(0.42f, 0.36f, 0.26f), 3f, 0.05f), dark = Skins.Of(Surface.Plate, new Color(0.07f, 0.08f, 0.1f), 2f, 0.03f);
                for (int c = 0; c < 2; c++)
                {
                    float x = (c - 0.5f) * 9.6f;
                    Transform car = Smith.Node(t, "Car", new Vector3(x, foot, 0f));
                    MeshKit.Child(car, "Body", Foundry.Hull("tram body", new Foundry.Rib(-4.6f, 2.5f, 5f, 0.7f, 3.4f), new Foundry.Rib(-4.1f, 3.1f, 5.6f, 0.6f, 3.4f), new Foundry.Rib(4.1f, 3.1f, 5.6f, 0.6f, 3.4f), new Foundry.Rib(4.6f, 2.5f, 5f, 0.7f, 3.4f)), body, Vector3.zero, new Vector3(0f, 90f, 0f));
                    for (int d = 0; d < 2; d++)
                    {
                        MeshKit.Child(car, "Sill", MeshKit.Box(new Vector3(8.6f, 0.16f, 0.2f)), dark, new Vector3(0f, 1.6f + d * 2.5f, -1.6f), Vector3.zero);
                        for (int w = 0; w < 6; w++)
                        {
                            MeshKit.Child(car, "Frame", MeshKit.Box(new Vector3(1.22f, 1.5f, 0.14f)), dark, new Vector3((w - 2.5f) * 1.4f, 2.5f + d * 2.5f, -1.57f), Vector3.zero);
                            if ((w * 5 + d * 3 + c) % 7 != 0) MeshKit.Child(car, "Pane", MeshKit.Box(new Vector3(0.96f, 1.2f, 0.1f)), warm, new Vector3((w - 2.5f) * 1.4f, 2.5f + d * 2.5f, -1.62f), Vector3.zero);
                        }
                    }
                    for (int w = -1; w <= 1; w += 2)
                    {
                        Kitbash.Of("StriderOx_Support").Fill(2.4f, 0.9f, 2.9f).Paint(Livery.Grey, new Color(0.4f, 0.4f, 0.46f), 0f).Put(car, new Vector3(w * 2.8f, slung ? 6.5f : 0.35f, 0f));
                        Kitbash.Of("HyperFalcon_Vents").Fill(2.2f, 0.5f, 1.8f).Paint(Livery.Grey, new Color(0.4f, 0.4f, 0.46f), 0f).Put(car, new Vector3(w * 2.2f, slung ? 0.5f : 6.4f, 0f));
                    }
                }
                MeshKit.Child(t, "Bellows", Foundry.Hull("tram bellows", new Foundry.Rib(-0.4f, 2.2f, 4.4f, 0.5f), new Foundry.Rib(0f, 1.8f, 4f, 0.5f), new Foundry.Rib(0.4f, 2.2f, 4.4f, 0.5f)), dark, new Vector3(0f, foot + 3.4f, 0f), new Vector3(0f, 90f, 0f));
                for (int e = -1; e <= 1; e += 2) for (int d = -1; d <= 1; d += 2) MeshKit.Child(t, "Headlamp", MeshKit.Ico(0.22f, 1), Look.Glow(e < 0 ? new Color(0.9f, 0.95f, 1f) : Lastlight.Red, 2f), new Vector3(e * 9.45f, foot + 1.5f, d * 0.8f), Vector3.zero);
            }
            if (key == "wires")
            {
                for (int k = 0; k < 2; k++) MeshKit.Child(t, "Rope", Foundry.Rod("sign rope" + k, 5, 0.13f, 0.13f, new Vector3(-30f, 20f, k * 0.6f), new Vector3(-12f, 12.6f - k, k * 0.6f), new Vector3(0f, 11.4f - k, k * 0.6f), new Vector3(12f, 12.6f - k, k * 0.6f), new Vector3(30f, 20f, k * 0.6f)), iron, Vector3.zero, Vector3.zero);
                for (int e = -1; e <= 1; e += 2) MeshKit.Child(t, "Wall", Foundry.Hull("sign wall", new Foundry.Rib(-46f, 13f, 9f, 1f), new Foundry.Rib(22f, 12f, 8f, 1f), new Foundry.Rib(23f, 13f, 9f, 1f), new Foundry.Rib(24f, 13f, 9f, 1f)), Skins.Of(Surface.Windows, new Color(0.13f, 0.14f, 0.2f), 11f, 0.05f, new Color(1.2f, 0.85f, 0.5f)), new Vector3(e * 25f, 0f, 1f), new Vector3(-90f, 0f, 0f));
            }
        });

        protected override void Build(Row r)
        {
            var l = (Line)r.Own;
            r.T.gameObject.name = "Crossing";
            Transform t = Smith.Node(r.T, "Tilt");
            t.localRotation = Quaternion.Euler(0f, 0f, l.Tilt * Mathf.Rad2Deg);
            foreach (Deck d in l.Decks)
            {
                Transform at = Smith.Node(t, "Deck", new Vector3(0f, d.Y, 0f));
                Part("deck", at);
                if (d.Over) d.Top = Part("tram", at);
                if (d.Under) d.Low = Part("slung", at);
            }
            if (l.Signs < 0) return;
            Part("wires", t);
            for (int i = 0; i < 4; i++)
            {
                if (i == l.Signs % 4 && l.Signs < 4) continue;
                Vector2 at = SignAt(i);
                Transform s = l.Sign[i] = Smith.Node(t, "Sign", new Vector3(at.x, at.y + 2.4f, 0f));
                string word = Names[(i + r.N) % 4];
                Color c = Neon[(i * 3 + r.N) % 4];
                float wide = word.Length * 6 - 1;
                Material dark = Skins.Of(Surface.Plate, new Color(0.08f, 0.08f, 0.12f), 2f, 0.03f), steel = Skins.Of(Surface.Plate, new Color(0.25f, 0.26f, 0.33f), 2f, 0.04f);
                MeshKit.Child(s, "Case", Foundry.Hull("sign case", new Foundry.Rib(-0.7f, 6f, 4.3f, 0.5f, -2.4f), new Foundry.Rib(-0.5f, 6.4f, 4.7f, 0.5f, -2.4f), new Foundry.Rib(0.7f, 6.4f, 4.7f, 0.5f, -2.4f)), dark, Vector3.zero, Vector3.zero);
                for (int k = -1; k <= 1; k += 2)
                {
                    MeshKit.Child(s, "Tube", MeshKit.Box(new Vector3(5.6f, 0.13f, 0.13f)), Look.Glow(c, 1.7f), new Vector3(0f, -2.4f + k * 1.8f, -0.8f), Vector3.zero);
                    MeshKit.Child(s, "Hanger", MeshKit.Box(new Vector3(0.14f, 13.6f - at.y - 2.4f, 0.14f)), steel, new Vector3(k * 2.6f, (13.6f - at.y - 2.4f) * 0.5f, 0.1f), Vector3.zero);
                    MeshKit.Child(s, "Bracket", MeshKit.Box(new Vector3(0.5f, 5.1f, 1.7f)), steel, new Vector3(k * 3.2f, -2.4f, 0f), Vector3.zero);
                }
                float pitch = 5.2f / wide;
                MeshKit.Child(s, "Word", Lastlight.Words(word, pitch), Look.Glow(c, 2f), new Vector3(-(wide - 1f) * 0.5f * pitch, -2.4f, -0.82f), Vector3.zero);
                Lastlight.Glow(s, new Vector3(0f, -2.4f, -1.2f), c, 9f, 0.35f);
            }
        }

        static Vector2 SignAt(int i) { float a = i * Mathf.PI * 0.5f; return new Vector2(Mathf.Cos(a) * 7.6f, Mathf.Sin(a) * 7.2f); }

        /// <summary>Where the train's middle is, this long before you are level with it.</summary>
        static float TrainAt(Deck d, float t) => d.Side * (Near + TrainLong * 0.5f + Pace * Mathf.Max(-1.2f, t));

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            var l = (Line)r.Own;
            foreach (Deck d in l.Decks)
            {
                var at = new Vector3(TrainAt(d, t), Mathf.Sin(Clock * 13f) * 0.02f, 0f);
                if (d.Top != null) d.Top.localPosition = at;
                if (d.Low != null) { d.Low.localPosition = at; d.Low.localRotation = Quaternion.Euler(Mathf.Sin(Clock * 1.8f + r.N) * 2f, 0f, 0f); }
            }
            for (int i = 0; i < 4; i++) if (l.Sign[i] != null) l.Sign[i].localRotation = Quaternion.Euler(Mathf.Sin(Clock * 1.5f + i * 2f) * 4f, 0f, 0f);
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            var l = (Line)r.Own;
            Vector2 q = Lastlight.Turned(p, -l.Tilt);
            foreach (Deck d in l.Decks)
            {
                if (Lastlight.InBox(q, -60f, 60f, d.Y - 0.5f, d.Y + 0.55f, hull)) return true;
                float x = TrainAt(d, r.Rise - later);
                if (d.Over && Lastlight.InBox(q, x - TrainLong * 0.5f, x + TrainLong * 0.5f, d.Y, d.Y + Tall, hull)) return true;
                if (d.Under && Lastlight.InBox(q, x - TrainLong * 0.5f, x + TrainLong * 0.5f, d.Y - Tall, d.Y, hull)) return true;
            }
            for (int i = 0; l.Signs >= 0 && i < 4; i++) if (l.Hp[i] > 0 && l.Sign[i] != null && OnSign(q, i, hull)) return true;
            return false;
        }

        static bool OnSign(Vector2 q, int i, float hull) { Vector2 c = SignAt(i); return Lastlight.InBox(q, c.x - 3.3f, c.x + 3.3f, c.y - 2.4f, c.y + 2.4f, hull); }

        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game)
        {
            var l = (Line)r.Own;
            for (int i = 0; l.Signs >= 0 && i < 4; i++)
            {
                if (l.Hp[i] <= 0 || l.Sign[i] == null || !OnSign(Lastlight.Turned(p, -l.Tilt), i, 0.1f)) continue;
                if ((l.Hp[i] -= damage) > 0) { Vfx.I.Impact(at, false); return true; }
                l.Sign[i].gameObject.SetActive(false);
                Vfx.I.Fireball(at, 1.3f, Neon[(i * 3 + r.N) % 4]);
                Effects.I.Debris(at, new Color(0.3f, 0.3f, 0.36f), 9, 1.5f);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 1.1f);
                game.AddScore(100, at);
                return true;
            }
            return Hits(r, p, 0.05f, 0f);
        }
    }

    /// <summary>
    /// The moment of stage 83: one lit window in a dark wall, close by. A man and a woman at a table, and a third place laid between them. The lane
    /// slows for it.
    /// </summary>
    public sealed class LitWindow : StageScene
    {
        float z = 165f;
        Transform lamp, left, right;

        public static void Create(Game g)
        {
            var w = Begin<LitWindow>(g, "Lit Window");
            Transform wall = Smith.Node(w.transform, "Wall", new Vector3(-21.5f, 2.4f, 0f));
            wall.localRotation = Quaternion.Euler(0f, -14f, 0f);
            wall.localScale = new Vector3(-1.45f, 1.45f, 1.45f);         // turned over, so that its long side runs away from the lane
            w.z = Clearing();
            Material stone = Skins.Of(Surface.Stone, new Color(0.2f, 0.22f, 0.29f), 5f, 0.04f), iron = Skins.Of(Surface.Plate, new Color(0.11f, 0.12f, 0.16f), 2f, 0.04f), dead = Look.Lit(new Color(0.05f, 0.065f, 0.1f), 0.2f);
            Transform shell = Smith.Node(wall, "Shell");
            void Slab(float x0, float x1, float y0, float y1, float z0, float z1, Material m) => MeshKit.Child(shell, "Slab", MeshKit.Box(new Vector3(x1 - x0, y1 - y0, z1 - z0)), m, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), Vector3.zero);
            const float W = 5.8f, H = 3.5f;
            Slab(-9.5f, -W, -46f, 40f, 0f, 9f, stone); Slab(W, 30f, -46f, 40f, 0f, 9f, stone); Slab(-W, W, H, 40f, 0f, 9f, stone); Slab(-W, W, -46f, -H, 0f, 9f, stone);
            for (int f = -4; f <= 4; f++)
            {
                Slab(-9.8f, 30f, f * 8.6f - 4.5f, f * 8.6f - 4.1f, -0.5f, 0.2f, iron);
                for (int c = 0; c < 4; c++)
                {
                    if (f == 0 && c == 0) continue;
                    float x = c * 8.2f, y = f * 8.6f;
                    if (c > 0 || f != 0) { Slab(x - 2.4f, x + 2.4f, y - 2.6f, y + 2.6f, -0.16f, 0.1f, dead); Slab(x - 0.1f, x + 0.1f, y - 2.6f, y + 2.6f, -0.3f, 0f, iron); Slab(x - 2.7f, x + 2.7f, y - 2.9f, y - 2.6f, -0.7f, 0f, iron); }
                }
                Kitbash.Of("Bridge_TurretLock").Fill(2f, 1.6f, 1.2f).Paint(Livery.Grey, new Color(0.5f, 0.54f, 0.65f), 0f).Put(shell, new Vector3(4.2f + (f & 1) * 8f, f * 8.6f - 2f + 5.4f, -0.6f), new Vector3(0f, 180f, 0f));
            }
            for (int k = 0; k < 3; k++) MeshKit.Child(shell, "Pipe", Foundry.Rod("window pipe" + k, 6, 0.2f, 0.2f, new Vector3(-8.4f + k * 0.5f, -46f, -0.4f), new Vector3(-8.4f + k * 0.5f, 6f + k, -0.4f), new Vector3(-8.4f + k * 0.5f, 40f, -0.4f)), iron, Vector3.zero, Vector3.zero);
            // The frame, with one mullion so far to the side that nobody is behind it.
            Slab(-W - 0.3f, W + 0.3f, H - 0.15f, H + 0.35f, -0.4f, 0.4f, iron); Slab(-W - 0.5f, W + 0.5f, -H - 0.5f, -H + 0.05f, -0.9f, 0.4f, iron);
            Slab(-W - 0.3f, -W + 0.12f, -H, H, -0.4f, 0.4f, iron); Slab(W - 0.12f, W + 0.3f, -H, H, -0.4f, 0.4f, iron); Slab(-0.09f, 0.09f, 1.9f, H, -0.2f, 0.1f, iron); Slab(-W, W, 1.82f, 1.98f, -0.2f, 0.1f, iron);

            // The room.
            Material paper = Look.Lit(new Color(0.62f, 0.36f, 0.18f), 0.75f), boards = Look.Lit(new Color(0.3f, 0.17f, 0.1f), 0.5f), wood = Look.Lit(new Color(0.24f, 0.12f, 0.07f), 0.35f), cloth = Look.Lit(new Color(0.8f, 0.72f, 0.58f), 0.6f), china = Look.Lit(new Color(0.9f, 0.9f, 0.86f), 0.7f), skin = Look.Lit(new Color(0.42f, 0.25f, 0.17f), 0.3f);
            Slab(-W, W, -H, H, 6.8f, 7f, paper); Slab(-W, W, -H - 0.1f, -H + 0.1f, 0.2f, 7f, boards); Slab(-W, W, H - 0.1f, H, 0.2f, 7f, paper); Slab(-W - 0.1f, -W + 0.02f, -H, H, 0.2f, 7f, paper); Slab(W - 0.02f, W + 0.1f, -H, H, 0.2f, 7f, paper);
            Slab(-5f, -3.2f, -H, 1.4f, 6f, 6.8f, wood);                                      // a dresser with plates on it
            for (int i = 0; i < 6; i++) MeshKit.Child(shell, "Plate", MeshKit.Prism(12, 0.26f, 0.05f), china, new Vector3(-4.65f + i % 3 * 0.55f, -1f + i / 3 * 1.1f, 5.9f), Vector3.zero);
            Slab(3.3f, 4.9f, 0f, 1.9f, 6.65f, 6.8f, wood); Slab(3.45f, 4.75f, 0.15f, 1.75f, 6.6f, 6.68f, dead);          // a picture
            // The table, its cloth, and three places.
            Slab(-2.5f, 2.5f, -1.42f, -1.22f, 2.2f, 4.4f, cloth); Slab(-2.6f, 2.6f, -1.9f, -1.36f, 2.1f, 2.2f, cloth);
            foreach (float x in new[] { -2.2f, 2.2f }) Slab(x - 0.1f, x + 0.1f, -H, -1.4f, 2.4f, 2.6f, wood);
            foreach (float x in new[] { -1.6f, 0f, 1.6f })
            {
                float zz = x == 0f ? 2.9f : 3.3f;
                MeshKit.Child(shell, "Dish", MeshKit.Prism(14, 0.42f, 0.07f), china, new Vector3(x, -1.17f, zz), new Vector3(90f, 0f, 0f));
                MeshKit.Child(shell, "Cup", MeshKit.Prism(8, 0.14f, 0.34f), china, new Vector3(x + 0.6f, -1.05f, zz), new Vector3(90f, 0f, 0f));
                Slab(x - 0.62f, x - 0.56f, -1.21f, -1.17f, zz - 0.35f, zz + 0.35f, china);
            }
            // The empty chair stands on the far side, facing the window; theirs are at the two ends.
            void Chair(Vector3 at, float turn)
            {
                Transform c = Smith.Node(shell, "Chair", at);
                c.localRotation = Quaternion.Euler(0f, turn, 0f);
                MeshKit.Child(c, "Wood", MeshKit.Keep("window chair", () =>
                {
                    var s = new Sculpt().Box(new Vector3(0f, 0f, 0f), new Vector3(1.2f, 0.14f, 1.2f)).Box(new Vector3(0f, 1.7f, 0.56f), new Vector3(1.2f, 0.26f, 0.12f)).Box(new Vector3(0f, 1f, 0.56f), new Vector3(1.2f, 0.18f, 0.1f));
                    for (int i = 0; i < 4; i++) s.Box(new Vector3((i % 2 - 0.5f) * 1.08f, i < 2 ? -0.75f : 0.1f, (i / 2 - 0.5f) * 1.08f), new Vector3(0.12f, i < 2 ? 1.5f : 3.4f, 0.12f));
                    return s.Done("chair");
                }), wood, Vector3.zero, Vector3.zero);
            }
            Chair(new Vector3(0f, -1.95f, 5.1f), 0f); Chair(new Vector3(-3.3f, -1.95f, 3.3f), -90f); Chair(new Vector3(3.3f, -1.95f, 3.3f), 90f);
            Kitbash.Join(shell);

            w.left = Sitter(wall, new Vector3(-3.1f, -1.85f, 3.3f), 1f, Look.Lit(new Color(0.16f, 0.24f, 0.3f), 0.35f), skin, Look.Lit(new Color(0.16f, 0.15f, 0.15f), 0.2f), false);
            w.right = Sitter(wall, new Vector3(3.1f, -1.85f, 3.3f), -1f, Look.Lit(new Color(0.42f, 0.15f, 0.13f), 0.35f), skin, Look.Lit(new Color(0.34f, 0.31f, 0.3f), 0.3f), true);
            w.lamp = Smith.Node(wall, "Lamp", new Vector3(0f, H, 3.3f));
            MeshKit.Child(w.lamp, "Cord", MeshKit.Box(new Vector3(0.05f, 1.9f, 0.05f)), wood, new Vector3(0f, -0.95f, 0f), Vector3.zero);
            MeshKit.Child(w.lamp, "Shade", Foundry.Lathe("window shade", 14, new Vector2(0f, 0.12f), new Vector2(-0.55f, 0.85f), new Vector2(-0.5f, 0.8f), new Vector2(0f, 0.08f)), Look.Lit(new Color(0.5f, 0.2f, 0.12f), 0.6f), new Vector3(0f, -1.7f, 0f), new Vector3(-90f, 0f, 0f));
            MeshKit.Child(w.lamp, "Bulb", MeshKit.Ico(0.22f, 1), Look.Glow(new Color(1f, 0.75f, 0.4f), 2.6f), new Vector3(0f, -2.2f, 0f), Vector3.zero);
            Lastlight.Glow(w.lamp, new Vector3(0f, -2.2f, -0.4f), new Color(1f, 0.6f, 0.25f), 6f, 0.55f);
            Lastlight.Glow(wall, new Vector3(0f, 0f, -1.2f), new Color(1f, 0.55f, 0.22f), 26f, 0.16f);
            w.Step(0f);
        }

        /// <summary>A place to start from that is halfway between two of the viaducts, so that nothing stands in front of it.</summary>
        static float Clearing()
        {
            float first = float.MaxValue, second = float.MaxValue;
            if (Railscape.I != null)
                foreach (Transform t in Railscape.I.GetComponentsInChildren<Transform>())
                {
                    if (t.name != "Viaduct" || t.position.z < 115f) continue;
                    if (t.position.z < first) { second = first; first = t.position.z; } else if (t.position.z < second) second = t.position.z;
                }
            return second < 400f ? (first + second) * 0.5f - 6f : 165f;
        }

        /// <summary>Somebody sitting, seen from the side: way is the way they face along x.</summary>
        static Transform Sitter(Transform on, Vector3 seat, float way, Material coat, Material skin, Material hair, bool bun)
        {
            Transform s = Smith.Node(on, "Sitter", seat);
            s.localScale = new Vector3(way, 1f, 1f);
            Mesh Of(string key, Func<Sculpt, Sculpt> make) => MeshKit.Keep("window " + key, () => make(new Sculpt()).Done(key));
            Quaternion lean = Quaternion.Euler(0f, 0f, -8f);
            MeshKit.Child(s, "Coat", Of("coat", k => k.Lump(new Vector3(0.05f, 0.95f, 0f), new Vector3(0.44f, 0.95f, 0.6f), lean, 0.03f, 10, 8).Lump(new Vector3(0.15f, 1.5f, 0f), new Vector3(0.36f, 0.32f, 0.74f), lean, 0.02f, 10, 6)
                .Tube(new[] { new Vector3(0f, 0.15f, 0.25f), new Vector3(0.75f, 0.2f, 0.27f), new Vector3(1.05f, 0f, 0.27f), new Vector3(1.05f, -1.4f, 0.27f) }, new[] { 0.34f, 0.27f, 0.23f, 0.16f }, 8)
                .Tube(new[] { new Vector3(0f, 0.15f, -0.25f), new Vector3(0.75f, 0.2f, -0.27f), new Vector3(1.05f, 0f, -0.27f), new Vector3(1.05f, -1.4f, -0.27f) }, new[] { 0.34f, 0.27f, 0.23f, 0.16f }, 8)
                .Tube(new[] { new Vector3(0.15f, 1.5f, -0.62f), new Vector3(0.4f, 0.95f, -0.72f), new Vector3(1f, 0.78f, -0.45f) }, new[] { 0.2f, 0.17f, 0.13f }, 8)
                .Tube(new[] { new Vector3(0.15f, 1.5f, 0.62f), new Vector3(0.4f, 0.95f, 0.72f), new Vector3(1f, 0.78f, 0.45f) }, new[] { 0.2f, 0.17f, 0.13f }, 8)), coat, Vector3.zero, Vector3.zero);
            Transform head = Smith.Node(s, "Head", new Vector3(0.22f, 1.75f, 0f));
            MeshKit.Child(head, "Face", Of("face", k => k.Lump(new Vector3(0.08f, 0.42f, 0f), new Vector3(0.27f, 0.36f, 0.25f), Quaternion.identity, 0f, 10, 8).Tube(new[] { new Vector3(-0.02f, -0.15f, 0f), new Vector3(0.03f, 0.2f, 0f) }, new[] { 0.14f, 0.13f }, 8)
                .Lump(new Vector3(0.35f, 0.38f, 0f), new Vector3(0.07f, 0.07f, 0.05f), Quaternion.identity, 0f, 6, 4)), skin, Vector3.zero, Vector3.zero);
            MeshKit.Child(s, "Hands", Of("hands", k => k.Lump(new Vector3(1.12f, 0.78f, -0.4f), new Vector3(0.15f, 0.09f, 0.12f), Quaternion.identity, 0f, 6, 4).Lump(new Vector3(1.12f, 0.78f, 0.4f), new Vector3(0.15f, 0.09f, 0.12f), Quaternion.identity, 0f, 6, 4)), skin, Vector3.zero, Vector3.zero);
            MeshKit.Child(head, "Hair", Of("hair" + bun, k => { k.Lump(new Vector3(-0.03f, 0.55f, 0f), new Vector3(0.31f, 0.29f, 0.29f), Quaternion.Euler(0f, 0f, 24f), 0.04f, 10, 6); return bun ? k.Lump(new Vector3(-0.36f, 0.5f, 0f), new Vector3(0.16f, 0.16f, 0.16f), Quaternion.identity, 0.04f, 8, 5) : k; }), hair, Vector3.zero, Vector3.zero);
            return head;
        }

        protected override void Step(float dt)
        {
            z -= Rail * dt;
            float slow = Mathf.Clamp01((80f - z) / 30f) * Mathf.Clamp01((z + 2f) / 12f);
            if (Railscape.I != null) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.27f, slow);
            transform.localPosition = Bend(z) + new Vector3(0f, 0f, z);
            lamp.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Age * 1.4f) * 2.5f);
            // One looks at the empty place; then the other does.
            left.localRotation = Quaternion.Euler(0f, 0f, -10f + 6f * Mathf.Sin(Age * 0.8f));
            right.localRotation = Quaternion.Euler(0f, Mathf.Clamp(Mathf.Sin(Age * 0.55f) * 60f, 0f, 40f), -14f);
            if (z < -40f) Destroy(gameObject);
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; Brine.Release(gameObject); }
    }

    // ================================================================ 84: the fallen sector

    /// <summary>
    /// What came down with the district: girders with the floors still hanging on them, and power lines still live, straight across the lane at
    /// every height; and the barges that are carrying it off, which take whatever gap is left.
    /// </summary>
    public sealed class FallenSpans : Works9
    {
        sealed class Span { public char Kind; public float At, Turn, Side; public int Hp = 22; public Transform T; }
        const float Drive = 11f;        // a barge's way on
        static readonly Color Spark = new Color(0.5f, 0.8f, 1f);
        protected override float Deep => 1.8f;

        public static FallenSpans Create(Game g, float every, string[] rows)
        {
            var d = Begin<FallenSpans>(g, "Fallen Spans");
            d.Lay(every, rows.Length, i => Array.ConvertAll(rows[i].Split(' '), one =>
            {
                string[] w = one.Split(',');
                return w[0] == "B" ? new Span { Kind = 'B', Side = w[1] == "L" ? -1f : 1f, At = int.Parse(w[2]) } : new Span { Kind = w[0][0], At = int.Parse(w[1]), Turn = int.Parse(w[2]) * Mathf.Deg2Rad };
            }));
            foreach (string s in new[] { "G0", "G1", "W", "B" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material rust = Skins.Of(Surface.Plate, new Color(0.34f, 0.2f, 0.17f), 2.6f, 0.04f), iron = Skins.Of(Surface.Plate, new Color(0.15f, 0.12f, 0.14f), 2f, 0.04f), slab = Skins.Of(Surface.Stone, new Color(0.36f, 0.28f, 0.3f), 4f, 0.04f);
            Material rooms = Skins.Of(Surface.Windows, new Color(0.2f, 0.13f, 0.14f), 9f, 0.05f, new Color(1.3f, 0.85f, 0.4f));
            if (key[0] == 'G')
            {
                int v = key[1] - '0';
                // A box girder, its web torn open along the middle, floors broken off along it, ends sunk in what fell with it.
                var s = new Sculpt();
                for (int z = -1; z <= 1; z += 2)
                    for (int y = -1; y <= 1; y += 2) s.Box(new Vector3(0f, y * 0.95f, z * 0.95f), new Vector3(64f, 0.34f, 0.5f));
                for (int i = -16; i < 16; i++) { float f = i % 2 == 0 ? 1f : -1f; foreach (float z in new[] { -0.95f, 0.95f }) { s.Beam(new Vector3(i * 2f, -0.9f * f, z), new Vector3(i * 2f + 2f, 0.9f * f, z), 0.24f); s.Beam(new Vector3(i * 2f, -0.9f, z), new Vector3(i * 2f, 0.9f, z), 0.2f); } }
                MeshKit.Child(t, "Girder", s.Done("fallen girder"), rust, Vector3.zero, Vector3.zero);
                var plates = new Sculpt();
                foreach (float x in new[] { -13f, -8.6f, -3f, 1.4f, 6.8f, 12f }) if (((int)(x * 3f) + v) % 3 != 0) plates.Box(new Vector3(x, 0f, -1.12f), new Vector3(3.4f, 1.7f, 0.12f), Quaternion.Euler(0f, 0f, x * 0.4f));
                MeshKit.Child(t, "Plates", plates.Done("fallen plates"), iron, Vector3.zero, Vector3.zero);
                for (int e = -1; e <= 1; e += 2)
                {
                    // Outside the ring: whole storeys, tipped, with rubble round the girder's foot.
                    MeshKit.Child(t, "Storeys", Foundry.Hull("fallen storeys", new Foundry.Rib(-9f, 11f, 6f, 0.5f), new Foundry.Rib(4f, 11f, 6f, 0.5f), new Foundry.Rib(4.4f, 12f, 7f, 0.4f), new Foundry.Rib(5f, 12f, 7f, 0.4f)), rooms, new Vector3(e * 20f, 1f + v * 2f, 1.4f), new Vector3(-90f, 0f, e * (14f + v * 9f)));
                    for (int k = 0; k < 7; k++)
                    {
                        float a = k * 2.4f + v;
                        MeshKit.Child(t, "Rubble", Stones.Mesh(1f, 1, 0.3f, k), slab, new Vector3(e * (14.6f + k % 3 * 2.3f), Mathf.Sin(a) * 2.6f, Mathf.Cos(a) * 1.6f), new Vector3(k * 50f, k * 77f, 0f), 1.3f + k % 3 * 0.7f);
                        MeshKit.Child(t, "Slab", MeshKit.Box(new Vector3(4f, 0.4f, 3f)), slab, new Vector3(e * (15f + k * 1.1f), -3f + k * 0.9f, Mathf.Sin(a) * 2f), new Vector3(k * 23f, k * 41f, e * k * 17f));
                    }
                    MeshKit.Child(t, "Bar", Foundry.Rod("fallen bar" + e, 5, 0.12f, 0.05f, new Vector3(e * 11.6f, 0.9f, 0f), new Vector3(e * 11f, 2.2f, -0.3f), new Vector3(e * 11.8f, 3.4f, -0.2f)), iron, Vector3.zero, Vector3.zero);
                }
            }
            if (key == "W")
            {
                for (int k = 0; k < 3; k++)
                {
                    MeshKit.Child(t, "Line", Foundry.Rod("live line" + k, 5, 0.11f, 0.11f, new Vector3(-24f, 2.4f - k * 0.5f, k * 0.5f), new Vector3(-12f, 0.45f - k * 0.3f, k * 0.5f), new Vector3(0f, 0.1f - k * 0.2f, k * 0.5f), new Vector3(12f, 0.45f - k * 0.3f, k * 0.5f), new Vector3(24f, 2.4f - k * 0.5f, k * 0.5f)), iron, Vector3.zero, Vector3.zero);
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    MeshKit.Child(t, "Pylon", Lastlight.Lattice(46f, 2.2f, 0.26f, 14), rust, new Vector3(e * 21f, 9f, 0.4f), new Vector3(0f, 0f, -90f + e * 9f));
                    MeshKit.Child(t, "Arm", Lastlight.Lattice(9f, 1f, 0.18f, 6), rust, new Vector3(e * 21f - 4.5f, 2.2f, 0.4f), new Vector3(0f, 0f, 0f));
                    for (int k = 0; k < 3; k++) MeshKit.Child(t, "Insulator", Foundry.Lathe("insulator", 10, new Vector2(-0.8f, 0f), new Vector2(-0.8f, 0.3f), new Vector2(-0.5f, 0.16f), new Vector2(-0.3f, 0.36f), new Vector2(0f, 0.16f), new Vector2(0.2f, 0.36f), new Vector2(0.5f, 0.16f), new Vector2(0.8f, 0.2f), new Vector2(0.8f, 0f)), slab, new Vector3(e * 17.4f, 1.5f - k * 0.5f, k * 0.5f), new Vector3(0f, 90f, 0f));
                }
            }
            if (key == "B")
            {
                // A salvage barge, seen side on: blunt hull, open hold heaped with scrap, wheelhouse aft, a derrick, engines.
                Kitbash.Job Of(string part, float lights = 0.8f) => Kitbash.Of(part).Paint(Livery.Grey, new Color(1.5f, 1.15f, 0.8f), lights);
                Of("VoidWhale_Main_Body").Fill(3.4f, 2.4f, 9.4f).Put(t, new Vector3(0f, -1.1f, 0f), new Vector3(0f, 90f, 0f));
                Of("GalacticLeopard_Parts_Fender").Fill(1.2f, 1.5f, 9.6f).Put(t, new Vector3(0f, -1.2f, -1.6f), new Vector3(0f, 90f, 0f));
                Of("Storage_Bridge", 2f).Fill(2.6f, 2.3f, 2.4f).Put(t, new Vector3(-3.1f, 1.1f, 0f), new Vector3(0f, 90f, 0f));
                for (int k = 0; k < 6; k++) Of(k % 2 == 0 ? "Hangars_Corner" : "GalacticLeopard_Parts_Bend", 0f).Fit(2.6f).Put(t, new Vector3(-0.8f + k * 0.8f, 0.5f + k % 2 * 0.5f, -0.7f + k % 3 * 0.7f), new Vector3(k * 40f, k * 70f, k * 25f));
                MeshKit.Child(t, "Derrick", Lastlight.Lattice(4.4f, 0.5f, 0.1f, 6), rust, new Vector3(-1.4f, 0.4f, 0f), new Vector3(0f, 0f, 32f));
                for (int k = -1; k <= 1; k += 2) Of("Cylinderical_Thruster").Fill(1.6f, 1.6f, 1.5f).Put(t, new Vector3(-5f, -1f, k * 0.9f), new Vector3(0f, 90f, 0f));
            }
        });

        protected override void Build(Row r)
        {
            foreach (Span s in (Span[])r.Own)
            {
                Transform hub = Smith.Node(r.T, "Span");
                hub.localRotation = Quaternion.Euler(0f, 0f, s.Turn * Mathf.Rad2Deg);
                s.T = Smith.Node(hub, "At", new Vector3(0f, s.At, 0f));
                Transform body = Part(s.Kind == 'G' ? "G" + r.N % 2 : s.Kind.ToString(), s.T);
                if (s.Kind == 'G') for (int k = 0; k < 3; k++) MeshKit.Child(s.T, "Ember", MeshKit.Ico(0.16f, 1), Look.Glow(Lastlight.Amber, 1.6f), new Vector3((k - 1) * 9f, 1.2f, -1f), Vector3.zero);
                if (s.Kind == 'W') for (int k = 0; k < 4; k++) Lastlight.Glow(s.T, new Vector3((k - 1.5f) * 6f, 0f, -0.3f), Spark, 2.6f, 0.9f);
                if (s.Kind != 'B') continue;
                body.localScale = new Vector3(-s.Side, 1f, 1f);
                for (int k = -1; k <= 1; k += 2) Lastlight.Glow(s.T, new Vector3(s.Side * 5.9f, -1f, k * 0.9f), new Color(1f, 0.6f, 0.2f), 2.8f, 1.2f);
                MeshKit.Child(s.T, "Beacon", MeshKit.Ico(0.22f, 1), Look.Glow(Lastlight.Amber, 2.4f), new Vector3(s.Side * 3.1f, 2.6f, 0f), Vector3.zero);
            }
        }

        /// <summary>A barge is making for the middle of its side, and will be there when you are.</summary>
        static float BargeAt(Span s, float t) => s.Side * (4.6f + Drive * Mathf.Max(-1f, t));

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            foreach (Span s in (Span[])r.Own)
            {
                if (s.Kind == 'B') { s.T.localPosition = new Vector3(BargeAt(s, t), s.At, 0f); s.T.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Clock * 1.4f + r.N) * 1.5f); if (z > 2f && z < 90f && Random.value < dt * 9f) Vfx.I.Burn(s.T.TransformPoint(new Vector3(s.Side * 6.4f, -1f, 0f)), 0.8f, 0.5f); }
                if (s.Kind == 'W' && z > 2f && z < 100f && Random.value < dt * 16f) Effects.I.Sparks(s.T.TransformPoint(new Vector3(Random.Range(-11f, 11f), 0f, 0f)), Spark, 3);
            }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            foreach (Span s in (Span[])r.Own)
                if (s.Kind == 'B' ? s.Hp > 0 && OnBarge(s, p, r.Rise - later, hull) : Mathf.Abs(Lastlight.Turned(p, -s.Turn).y - s.At) < (s.Kind == 'G' ? 1.15f : 0.4f) + hull) return true;
            return false;
        }

        static bool OnBarge(Span s, Vector2 p, float t, float hull) { float x = BargeAt(s, t); return Lastlight.InBox(p, x - 5.2f, x + 5.2f, s.At - 2.4f, s.At + 2.8f, hull); }

        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game)
        {
            foreach (Span s in (Span[])r.Own)
            {
                if (s.Kind != 'B' || s.Hp <= 0 || !OnBarge(s, p, t, 0.1f)) continue;
                if ((s.Hp -= damage) > 0) { Vfx.I.Impact(at, false); return true; }
                s.T.gameObject.SetActive(false);
                Vfx.I.Fireball(s.T.position, 2.6f, Lastlight.Amber);
                Effects.I.Debris(s.T.position, new Color(0.5f, 0.36f, 0.26f), 14, 2f);
                AudioHub.I.Play(Sfx.Boom, 0.8f, 0.7f);
                game.AddScore(250, at);
                return true;
            }
            return Hits(r, p, 0.05f, 0f);
        }
    }

    /// <summary>The liner the district fell across: you fly down the inside of what is left of her, rib after rib, with lanterns strung between.</summary>
    public sealed class LinerRibs : StageScene
    {
        const int Count = 14;
        const float Bay = 17f;
        readonly Transform[] ribs = new Transform[Count];
        readonly float[] at = new float[Count];

        public static void Create(Game g)
        {
            var l = Begin<LinerRibs>(g, "Liner Ribs");
            Material bone = Skins.Of(Surface.Plate, new Color(0.3f, 0.2f, 0.2f), 2.6f, 0.04f), plate = Skins.Of(Surface.Plate, new Color(0.2f, 0.13f, 0.15f), 3.4f, 0.04f);
            for (int i = 0; i < Count; i++)
            {
                Transform t = l.ribs[i] = Smith.Node(l.transform, "Rib");
                int v = i % 5;
                // Each is broken off at its own height, on its own side.
                float from = -0.9f, to = new[] { 4.04f, 2.5f, 4.04f, 1.2f, 3.3f }[v];
                Vector3 On(float a, float r, float z = 0f) => new Vector3(Mathf.Cos(a) * r * 1.02f, Mathf.Sin(a) * r * 0.96f, z);
                var path = new Vector3[15];
                for (int k = 0; k < 15; k++) path[k] = On(Mathf.Lerp(from, to, k / 14f), 15.4f);
                MeshKit.Child(t, "Rib", Foundry.Rod("liner rib" + v, 6, 0.62f, to > 4f ? 0.62f : 0.16f, path), bone, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 15; k++) path[k] = On(Mathf.Lerp(from, to, k / 14f), 16.5f);
                MeshKit.Child(t, "Flange", Foundry.Rod("liner flange" + v, 4, 0.34f, 0.2f, path), bone, new Vector3(0f, 0f, 0.4f), Vector3.zero);
                if (v == 3) MeshKit.Child(t, "Rib", Foundry.Rod("liner stub", 6, 0.62f, 0.16f, On(4.04f, 15.4f), On(3.7f, 15.4f), On(3.3f, 15.5f), On(3f, 15.8f)), bone, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 7; k++)
                {
                    float a = Mathf.Lerp(from, 4.04f, k / 6f);
                    if (a > to + 0.05f) continue;
                    MeshKit.Child(t, "Stringer", MeshKit.Box(new Vector3(0.34f, 0.34f, Bay)), bone, On(a, 16.1f, Bay * 0.5f), Vector3.zero);
                    if ((i * 3 + k) % 4 == 0) MeshKit.Child(t, "Plating", MeshKit.Box(new Vector3(0.3f, 9.6f, Bay * 0.96f)), plate, On(a + 0.32f, 16.9f, Bay * 0.5f), new Vector3(0f, 0f, (a + 0.32f) * Mathf.Rad2Deg));
                }
                Kitbash.Join(t);
                if (to < 3f) continue;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 p = On(Mathf.Lerp(0.5f, 2.64f, k / 3f), 14.2f, 3f);
                    MeshKit.Child(t, "Lantern", MeshKit.Octa(0.28f, 0.4f, 0.28f), Look.Glow(new Color(1f, 0.7f, 0.3f), 1.9f), p, Vector3.zero);
                    Lastlight.Glow(t, p + Vector3.back * 0.4f, new Color(1f, 0.6f, 0.25f), 3.4f, 0.45f);
                }
            }
            for (int i = 0; i < Count; i++) l.at[i] = i * Bay - 20f;
            CityAir.Create(g, CityAir.Kind.Harbour);
        }

        protected override void Step(float dt)
        {
            if (Lastlight.Behind) { Destroy(gameObject); return; }
            for (int i = 0; i < Count; i++)
            {
                at[i] -= Rail * dt;
                if (at[i] < -Bay - 18f) at[i] += Count * Bay;
                Vector3 here = Bend(at[i]), next = Bend(at[i] + Bay);
                ribs[i].localPosition = here + new Vector3(0f, 0f, at[i]);
                ribs[i].localRotation = Quaternion.LookRotation(next - here + Vector3.forward * Bay);
            }
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }

    /// <summary>The moment of stage 84: a man on what is left of a roof, sending two words with a hand lamp, over and over. It is real Morse.</summary>
    public sealed class SignalRoof : StageScene
    {
        const string Sent = "- ..- .-. -.  .. -    ";
        const float Dot = 0.15f;
        readonly List<(float from, float to)> flashes = new List<(float, float)>();
        float z = 160f, whole;
        Transform lamp, arm;

        public static void Create(Game g)
        {
            var s = Begin<SignalRoof>(g, "Signal Roof");
            float t = 0f;
            foreach (char c in Sent) { if (c == ' ') { t += Dot * 2f; continue; } float d = c == '-' ? Dot * 3f : Dot; s.flashes.Add((t, t + d)); t += d + Dot; }
            s.whole = t;
            Material slab = Skins.Of(Surface.Stone, new Color(0.34f, 0.26f, 0.29f), 4f, 0.05f), rooms = Skins.Of(Surface.Windows, new Color(0.18f, 0.12f, 0.14f), 9f, 0.05f, new Color(1.2f, 0.8f, 0.4f)), iron = Skins.Of(Surface.Plate, new Color(0.17f, 0.13f, 0.15f), 2f, 0.04f);
            Transform roof = Smith.Node(s.transform, "Roof", new Vector3(-17.2f, -2.6f, 0f));
            roof.localRotation = Quaternion.Euler(0f, 0f, -6f);
            MeshKit.Child(roof, "Block", Foundry.Hull("signal block", new Foundry.Rib(-34f, 12f, 12f, 0.6f), new Foundry.Rib(-1f, 12f, 12f, 0.6f), new Foundry.Rib(-0.7f, 12.8f, 12.8f, 0.4f), new Foundry.Rib(0f, 12.8f, 12.8f, 0.4f)), rooms, Vector3.zero, new Vector3(-90f, 0f, 0f));
            MeshKit.Child(roof, "Deck", Foundry.Hull("signal deck", new Foundry.Rib(0f, 12.4f, 12.4f, 0.3f), new Foundry.Rib(0.25f, 12.4f, 12.4f, 0.3f)), slab, Vector3.zero, new Vector3(-90f, 0f, 0f));
            for (int i = 0; i < 6; i++) MeshKit.Child(roof, "Belt", Foundry.Hull("signal belt", new Foundry.Rib(-0.25f, 12.7f, 12.7f, 0.6f), new Foundry.Rib(0.25f, 12.7f, 12.7f, 0.6f)), slab, new Vector3(0f, -4.6f - i * 3.8f, 0f), new Vector3(-90f, 0f, 0f));
            for (int i = 0; i < 5; i++) MeshKit.Child(roof, "Pier", MeshKit.Box(new Vector3(0.5f, 32f, 0.6f)), slab, new Vector3(-5.4f + i * 2.7f, -17.5f, -6.1f), Vector3.zero);
            for (int i = 0; i < 20; i++) if (i * 7 % 5 < 3) MeshKit.Child(roof, "Pane", MeshKit.Box(new Vector3(1.5f, 1.5f, 0.12f)), i % 3 == 0 ? iron : Look.Glow(new Color(1f, 0.68f, 0.32f), 0.5f + i % 4 * 0.15f), new Vector3(-4.05f + i % 4 * 2.7f, -2.7f - i / 4 * 3.8f, -6.05f), Vector3.zero);
            for (int i = 0; i < 9; i++) MeshKit.Child(roof, "Broken wall", MeshKit.Box(new Vector3(1.5f, 0.7f + i * 7 % 4 * 0.55f, 0.5f)), slab, new Vector3(-6f + i * 1.45f, 0.6f, 5.6f), new Vector3(0f, 0f, i % 3 * 3f));
            for (int i = 0; i < 5; i++) MeshKit.Child(roof, "Bar", Foundry.Rod("signal bar" + i, 5, 0.09f, 0.05f, new Vector3(5.6f, -0.6f, -4f + i * 2f), new Vector3(6.6f, -0.2f + i * 0.1f, -4f + i * 2f), new Vector3(7f + i % 2 * 0.6f, 0.7f, -4f + i * 2f)), iron, Vector3.zero, Vector3.zero);
            Kitbash.Of("StriderOx_Support").Fill(2.4f, 1.3f, 1.6f).Paint(Livery.Grey, new Color(0.8f, 0.65f, 0.65f), 0f).Put(roof, new Vector3(-3.6f, 0.8f, 1.6f));
            Kitbash.Of("Storage_AntennaShort").Tall(5.4f).Pivot(0f, -1f, 0f).Paint(Livery.Grey, new Color(0.7f, 0.6f, 0.6f), 0f).Put(roof, new Vector3(-4.8f, 0.2f, 3f), new Vector3(0f, 0f, 9f));
            Kitbash.Join(roof);

            // Him: a long coat, a cap, one hand on the rail, the lamp held up at the end of his arm. Half as large again as life.
            Transform man = Smith.Node(roof, "Man", new Vector3(3.6f, 0.25f, -3.4f));
            man.localScale = Vector3.one * 1.9f;
            man.localRotation = Quaternion.Euler(0f, 0f, 6f);
            Material coat = Look.Lit(new Color(0.2f, 0.17f, 0.2f), 0.3f), skin = Look.Lit(new Color(0.5f, 0.32f, 0.24f), 0.3f), cloth = Look.Lit(new Color(0.45f, 0.14f, 0.1f), 0.3f);
            Mesh Of(string key, Func<Sculpt, Sculpt> make) => MeshKit.Keep("signal " + key, () => make(new Sculpt()).Done(key));
            MeshKit.Child(man, "Coat", Of("coat", k => k.Lathe(new[] { new Vector2(0.34f, 0.42f), new Vector2(0.27f, 0.95f), new Vector2(0.24f, 1.15f), new Vector2(0.31f, 1.45f), new Vector2(0.24f, 1.62f), new Vector2(0.08f, 1.68f) }, 10, Vector3.zero, Quaternion.identity)
                .Tube(new[] { new Vector3(-0.12f, 0.5f, 0f), new Vector3(-0.14f, 0f, 0f) }, new[] { 0.11f, 0.09f }, 7).Tube(new[] { new Vector3(0.12f, 0.5f, 0f), new Vector3(0.15f, 0f, -0.05f) }, new[] { 0.11f, 0.09f }, 7)
                .Tube(new[] { new Vector3(-0.28f, 1.5f, 0f), new Vector3(-0.42f, 1.15f, 0f), new Vector3(-0.36f, 0.88f, -0.14f) }, new[] { 0.1f, 0.085f, 0.07f }, 7)), coat, Vector3.zero, Vector3.zero);
            MeshKit.Child(man, "Head", Of("head", k => k.Lump(new Vector3(0f, 1.86f, 0f), new Vector3(0.125f, 0.17f, 0.14f), Quaternion.identity, 0f, 9, 7)), skin, Vector3.zero, Vector3.zero);
            MeshKit.Child(man, "Cap", Of("cap", k => k.Lump(new Vector3(0f, 1.97f, 0.01f), new Vector3(0.145f, 0.09f, 0.16f), Quaternion.identity, 0f, 9, 5).Tube(new[] { new Vector3(-0.16f, 1.62f, -0.06f), new Vector3(0f, 1.58f, -0.16f), new Vector3(0.16f, 1.62f, -0.06f) }, new[] { 0.07f, 0.08f, 0.07f }, 6)), cloth, Vector3.zero, Vector3.zero);
            s.arm = Smith.Node(man, "Arm", new Vector3(0.28f, 1.52f, 0f));
            MeshKit.Child(s.arm, "Sleeve", Of("sleeve", k => k.Tube(new[] { Vector3.zero, new Vector3(0.24f, 0.2f, -0.06f), new Vector3(0.34f, 0.52f, -0.16f) }, new[] { 0.1f, 0.085f, 0.065f }, 7)), coat, Vector3.zero, Vector3.zero);
            MeshKit.Child(s.arm, "Lamp", Foundry.Lathe("signal lamp", 10, new Vector2(0.12f, 0f), new Vector2(0.12f, 0.1f), new Vector2(-0.12f, 0.15f), new Vector2(-0.14f, 0.12f), new Vector2(0f, 0.08f)), iron, new Vector3(0.35f, 0.64f, -0.18f), Vector3.zero);
            s.lamp = Smith.Node(s.arm, "Light", new Vector3(0.35f, 0.64f, -0.34f));
            MeshKit.Child(s.lamp, "Lens", MeshKit.Prism(10, 0.12f, 0.03f), Look.Glow(new Color(1f, 0.92f, 0.7f), 2.4f), Vector3.zero, Vector3.zero);
            Lastlight.Glow(s.lamp, new Vector3(0f, 0f, -0.05f), new Color(1f, 0.85f, 0.55f), 3f, 0.55f);
            Lastlight.Glow(s.lamp, new Vector3(0f, 0f, -0.1f), new Color(1f, 0.85f, 0.55f), 0.9f, 1.2f);
            s.Step(0f);
        }

        protected override void Step(float dt)
        {
            z -= Rail * dt;
            float slow = Mathf.Clamp01((95f - z) / 30f) * Mathf.Clamp01((z + 4f) / 14f);
            if (Railscape.I != null) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.27f, slow);
            transform.localPosition = Bend(z) + new Vector3(0f, 0f, z);
            float t = Mathf.Repeat(Age, whole);
            bool on = false;
            foreach ((float from, float to) in flashes) on |= t >= from && t < to;
            if (lamp.gameObject.activeSelf != on) lamp.gameObject.SetActive(on);
            arm.localRotation = Quaternion.Euler(0f, 0f, 8f * Mathf.Sin(Age * 1.3f) + (on ? 3f : 0f));
            if (z < -40f) Destroy(gameObject);
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; Brine.Release(gameObject); }
    }

    // ================================================================ 85: the high wires

    /// <summary>
    /// The tops of the towers, out of true and leaning in from both sides; and on every fourth count a cable car swings across between them.
    /// Its cable is there to be hit as well.
    /// </summary>
    public sealed class LeaningTowers : Works9
    {
        sealed class Bar { public bool Car; public float Side, At, Lean; public Transform T, Cabin; }
        const float Run = 21f;      // a car's speed
        protected override float Deep => 3.6f;

        public static LeaningTowers Create(Game g, float every, string[] rows)
        {
            var d = Begin<LeaningTowers>(g, "Leaning Towers");
            d.Lay(every, rows.Length, i => Array.ConvertAll(rows[i].Split(' '), one =>
            {
                string[] w = one.Split(',');
                return new Bar { Car = w[0] == "C", Side = w[1] == "L" ? -1f : 1f, At = int.Parse(w[2]), Lean = w.Length > 3 ? int.Parse(w[3]) * Mathf.Deg2Rad : 0f };
            }));
            foreach (string s in new[] { "T0", "T1", "T2", "wire", "car" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        /// <summary>A tower's near face is at x = 0 and it runs out along +x; it stands on y, far up and far down.</summary>
        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material steel = Skins.Of(Surface.Plate, new Color(0.22f, 0.26f, 0.42f), 2.6f, 0.04f), iron = Skins.Of(Surface.Plate, new Color(0.11f, 0.13f, 0.21f), 2f, 0.04f), hazard = Skins.Of(Surface.Hazard, new Color(0.5f, 0.42f, 0.12f), 1.6f, 0.07f);
            if (key[0] == 'T')
            {
                int v = key[1] - '0';
                Color light = new[] { new Color(1.4f, 1.05f, 0.5f), new Color(0.6f, 1.1f, 1.5f), new Color(1.3f, 1.2f, 0.8f) }[v];
                Material glass = Skins.Of(Surface.Windows, new Color(0.1f, 0.13f, 0.23f), 8f, 0.05f, light);
                MeshKit.Child(t, "Shaft", Foundry.Hull("lean shaft", new Foundry.Rib(-70f, 14f, 7f, 1.2f), new Foundry.Rib(14f, 14f, 7f, 1.2f)), glass, new Vector3(7.2f, 0f, 0f), new Vector3(-90f, 0f, 0f));
                MeshKit.Child(t, "Set back", Foundry.Hull("lean top", new Foundry.Rib(14f, 11f, 5.4f, 1f), new Foundry.Rib(24f, 10f, 5f, 1f), new Foundry.Rib(24.4f, 7f, 3.4f, 0.8f), new Foundry.Rib(30f, 6f, 3f, 0.8f)), glass, new Vector3(7.8f, 0f, 0f), new Vector3(-90f, 0f, 0f));
                for (int k = 0; k < 9; k++) MeshKit.Child(t, "Belt", Foundry.Hull("lean belt", new Foundry.Rib(-0.3f, 14.3f, 7.3f, 1.2f), new Foundry.Rib(0.3f, 14.3f, 7.3f, 1.2f)), steel, new Vector3(7.2f, 13.6f - k * 7.3f, 0f), new Vector3(-90f, 0f, 0f));
                for (int k = 0; k < 4; k++) MeshKit.Child(t, "Fin", MeshKit.Box(new Vector3(0.3f, 82f, 0.5f)), steel, new Vector3(1.6f + k * 3.7f, -27f, -3.6f), Vector3.zero);
                for (int k = 0; k < 3; k++) Kitbash.Of("Bridge_TurretLock").Fill(1.5f, 1.2f, 0.9f).Paint(Livery.Grey, new Color(0.7f, 0.8f, 1.1f), 0f).Put(t, new Vector3(2.4f + k * 3.8f, -8.6f + k * 5f, -3.9f), new Vector3(0f, 180f, 0f));
                MeshKit.Child(t, "Mast", Lastlight.Lattice(12f, 1f, 0.16f, 8), steel, new Vector3(8f, 29f, 0f), new Vector3(0f, 0f, 90f));
                // What it is braced with now that it leans.
                for (int k = 0; k < 2; k++) MeshKit.Child(t, "Brace", Lastlight.Lattice(26f, 1.4f, 0.2f, 12), iron, new Vector3(13.6f, -4f - k * 14f, 0f), new Vector3(0f, 0f, -34f));
            }
            if (key == "wire")
            {
                for (int z = -1; z <= 1; z += 2) MeshKit.Child(t, "Cable", Foundry.Rod("tram cable" + z, 6, 0.13f, 0.13f, new Vector3(-60f, 1.6f, z * 0.5f), new Vector3(-20f, 0.12f, z * 0.5f), new Vector3(0f, -0.05f, z * 0.5f), new Vector3(20f, 0.12f, z * 0.5f), new Vector3(60f, 1.6f, z * 0.5f)), iron, Vector3.zero, Vector3.zero);
                for (int e = -1; e <= 1; e += 2)
                {
                    // The stations it runs between: a pylon with sheaves, a landing, lamps.
                    MeshKit.Child(t, "Pylon", Lastlight.Lattice(66f, 3f, 0.34f, 18), steel, new Vector3(e * 24f, 3f, 0f), new Vector3(0f, 0f, -90f));
                    for (int k = -1; k <= 1; k += 2) MeshKit.Child(t, "Sheave", Foundry.Lathe("tram sheave", 16, new Vector2(-0.3f, 0f), new Vector2(-0.3f, 1.2f), new Vector2(-0.1f, 0.95f), new Vector2(0.1f, 0.95f), new Vector2(0.3f, 1.2f), new Vector2(0.3f, 0f)), iron, new Vector3(e * 21.6f, 0.4f + k * 0.4f, k * 0.5f), Vector3.zero);
                    Kitbash.Of("Storage_Bridge").Fill(8f, 5f, 7f).Paint(Livery.Grey, new Color(0.7f, 0.8f, 1.15f), 1.6f).Put(t, new Vector3(e * 26f, -3.4f, 0f), new Vector3(0f, 180f, 0f));
                }
            }
            if (key == "car")
            {
                // A cabin on a hanger: bogie with four wheels, a jointed arm, raked glass all round, skirts, a door each side, lamps under.
                MeshKit.Child(t, "Bogie", Foundry.Hull("car bogie", new Foundry.Rib(-1.8f, 0.8f, 0.5f, 0.12f), new Foundry.Rib(-1.3f, 1.2f, 0.8f, 0.2f), new Foundry.Rib(1.3f, 1.2f, 0.8f, 0.2f), new Foundry.Rib(1.8f, 0.8f, 0.5f, 0.12f)), hazard, new Vector3(0f, 0.35f, 0f), new Vector3(0f, 90f, 0f));
                for (int k = 0; k < 4; k++) MeshKit.Child(t, "Wheel", MeshKit.Prism(12, 0.42f, 0.24f), iron, new Vector3((k - 1.5f) * 0.95f, 0.3f, -0.72f), Vector3.zero);
                MeshKit.Child(t, "Hanger", Foundry.Rod("car hanger", 6, 0.24f, 0.2f, new Vector3(0f, 0.2f, -0.8f), new Vector3(0f, -0.8f, -1f), new Vector3(0f, -1.6f, -0.4f), new Vector3(0f, -2f, 0f)), steel, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Cabin", Foundry.Hull("car cabin", new Foundry.Rib(-3.9f, 2.9f, 2.6f, 0.6f, -4.3f), new Foundry.Rib(-3.3f, 3.7f, 4f, 0.7f, -4.1f), new Foundry.Rib(3.3f, 3.7f, 4f, 0.7f, -4.1f), new Foundry.Rib(3.9f, 2.9f, 2.6f, 0.6f, -4.3f)), Skins.Of(Surface.Plate, new Color(0.46f, 0.36f, 0.1f), 2.6f, 0.05f), Vector3.zero, new Vector3(0f, 90f, 0f));
                MeshKit.Child(t, "Roof", Foundry.Hull("car roof", new Foundry.Rib(-3.2f, 2.6f, 0.4f, 0.14f), new Foundry.Rib(3.2f, 2.6f, 0.4f, 0.14f)), iron, new Vector3(0f, -2f, 0f), new Vector3(0f, 90f, 0f));
                Material pane = Look.Glow(new Color(1f, 0.85f, 0.5f), 1f);
                for (int k = 0; k < 5; k++)
                {
                    MeshKit.Child(t, "Frame", MeshKit.Box(new Vector3(1.24f, 1.8f, 0.16f)), iron, new Vector3((k - 2f) * 1.3f, -3.7f, -1.84f), Vector3.zero);
                    MeshKit.Child(t, "Pane", MeshKit.Box(new Vector3(1f, 1.56f, 0.1f)), pane, new Vector3((k - 2f) * 1.3f, -3.7f, -1.9f), Vector3.zero);
                }
                MeshKit.Child(t, "Sill", MeshKit.Box(new Vector3(6.8f, 0.3f, 0.3f)), hazard, new Vector3(0f, -4.95f, -1.8f), Vector3.zero);
                Kitbash.Of("StriderOx_Support").Fill(3.4f, 0.8f, 2.2f).Paint(Livery.Grey, new Color(0.6f, 0.65f, 0.8f), 0f).Put(t, new Vector3(0f, -6.2f, 0f));
            }
        });

        protected override void Build(Row r)
        {
            foreach (Bar b in (Bar[])r.Own)
            {
                if (b.Car)
                {
                    b.T = Smith.Node(r.T, "Line", new Vector3(0f, b.At + 4.1f, 0f));
                    Part("wire", b.T);
                    b.Cabin = Part("car", b.T);
                    for (int k = -1; k <= 1; k += 2) MeshKit.Child(b.Cabin, "Lamp", MeshKit.Ico(0.24f, 1), Look.Glow(k * b.Side > 0f ? Lastlight.Red : Color.white, 2.2f), new Vector3(k * 3.7f, -5.3f, -0.9f), Vector3.zero);
                    continue;
                }
                b.T = Smith.Node(r.T, "Tower");
                b.T.localRotation = Quaternion.Euler(0f, 0f, b.Lean * Mathf.Rad2Deg);
                Transform t = Part("T" + (r.N + (b.Side > 0f ? 1 : 0)) % 3, b.T);
                t.localPosition = new Vector3(b.Side * b.At, 0f, 0f);
                t.localScale = new Vector3(b.Side, 1f, 1f);
                // Warning lamps down the corner you have to clear.
                for (int k = 0; k < 7; k++) MeshKit.Child(b.T, "Lamp", MeshKit.Ico(0.26f, 1), Look.Glow(Lastlight.Red, 2f), new Vector3(b.Side * (b.At + 0.6f), 10f - k * 3.6f, -3.6f), Vector3.zero);
            }
        }

        static float CarAt(Bar b, float t) => b.Side * (3.6f + Run * Mathf.Max(-1f, t));

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            foreach (Bar b in (Bar[])r.Own)
            {
                if (!b.Car) { b.T.localRotation = Quaternion.Euler(0f, 0f, b.Lean * Mathf.Rad2Deg + Mathf.Sin(Clock * 0.7f + r.N) * 0.3f); continue; }
                b.Cabin.localPosition = new Vector3(CarAt(b, t), 0f, 0f);
                // The wind has it.
                b.Cabin.localRotation = Quaternion.Euler(Mathf.Sin(Clock * 1.6f + r.N) * 3f, 0f, Mathf.Sin(Clock * 1.1f + r.N) * 2.5f);
            }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            foreach (Bar b in (Bar[])r.Own)
            {
                if (!b.Car) { if (Lastlight.Turned(p, -b.Lean).x * b.Side > b.At - hull) return true; continue; }
                float x = CarAt(b, r.Rise - later);
                if (Mathf.Abs(p.y - b.At - 4.1f) < 0.3f + hull && Mathf.Abs(p.x) < 40f || Lastlight.InBox(p, x - 3.8f, x + 3.8f, b.At - 2.4f, b.At + 4.4f, hull)) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// The moment of stage 85: the road goes into a gallery between the towers, and at the far end there is no more of it: open air, the whole
    /// lit city spread out far below, and past its edge the dark. The rest of the stage is flown up here.
    /// </summary>
    public sealed class RoadsEnd : StageScene
    {
        const float Long = 130f, Deep = 60f;
        const int Lights = 9000;
        Theme open;
        float z = 150f;
        bool out_;
        Transform gallery, city;
        Material glare;
        float drift;

        public static void Create(Game g, Theme open)
        {
            var r = Begin<RoadsEnd>(g, "Roads End");
            r.open = open;
            Material wall = Skins.Of(Surface.Plate, new Color(0.17f, 0.19f, 0.3f), 4f, 0.04f), rib = Skins.Of(Surface.Plate, new Color(0.28f, 0.32f, 0.48f), 2.4f, 0.04f), road = Skins.Of(Surface.Stone, new Color(0.13f, 0.14f, 0.2f), 5f, 0.03f);
            r.gallery = Smith.Node(r.transform, "Gallery");
            const int Bays = 13;
            for (int i = 0; i < Bays; i++)
            {
                Transform b = Smith.Node(r.gallery, "Bay", new Vector3(0f, 0f, i * 10f));
                // The last ones have lost their walls, then their road.
                bool last = i == Bays - 1, near = i >= Bays - 3;
                for (int s = -1; s <= 1; s += 2)
                {
                    MeshKit.Child(b, "Post", MeshKit.Box(new Vector3(1.2f, 27f, 1.4f)), rib, new Vector3(s * 14.6f, 0.6f, 0f), new Vector3(0f, 0f, s * 3f));
                    MeshKit.Child(b, "Knee", MeshKit.Box(new Vector3(1f, 9f, 1.2f)), rib, new Vector3(s * 11.6f, 11f, 0f), new Vector3(0f, 0f, s * 48f));
                    if (!near) MeshKit.Child(b, "Wall", MeshKit.Box(new Vector3(0.6f, 27f, 9.8f)), wall, new Vector3(s * 15.4f, 0.6f, 5f), new Vector3(0f, 0f, s * 3f));
                    MeshKit.Child(b, "Rail", MeshKit.Box(new Vector3(0.5f, 1.4f, last ? 4f : 10f)), rib, new Vector3(s * 12.6f, -11.2f, last ? 2f : 5f), Vector3.zero);
                }
                MeshKit.Child(b, "Lintel", MeshKit.Box(new Vector3(30f, 1.4f, 1.4f)), rib, new Vector3(0f, 14f, 0f), Vector3.zero);
                if (!near) MeshKit.Child(b, "Roof", MeshKit.Box(new Vector3(30f, 0.5f, 9.8f)), wall, new Vector3(0f, 14.9f, 5f), Vector3.zero);
                if (!last) MeshKit.Child(b, "Road", MeshKit.Box(new Vector3(29f, 1f, 10.02f)), road, new Vector3(0f, -12.4f, 5f), Vector3.zero);
                else for (int k = 0; k < 8; k++) MeshKit.Child(b, "Broken edge", MeshKit.Box(new Vector3(3.7f, 1f, 3f + k * 5 % 4 * 1.9f)), road, new Vector3(-12.8f + k * 3.66f, -12.4f - k % 3 * 0.12f, 1.5f + k * 5 % 4 * 0.95f), new Vector3(k % 3 * 3f, 0f, k % 2 * 2f));
            }
            Kitbash.Join(r.gallery);
            Material strip = Look.Glow(new Color(1f, 0.86f, 0.55f), 1.5f), line = Look.Glow(new Color(0.8f, 0.85f, 1f), 0.8f);
            for (int i = 0; i < Bays - 1; i++)
            {
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(r.gallery, "Strip", MeshKit.Box(new Vector3(0.3f, 0.3f, 6f)), strip, new Vector3(s * 9f, 13.1f, i * 10f + 5f), Vector3.zero);
                MeshKit.Child(r.gallery, "Lane line", MeshKit.Box(new Vector3(0.4f, 0.05f, 4.4f)), line, new Vector3(0f, -11.86f, i * 10f + 5f), Vector3.zero);
            }
            r.glare = Look.Halo(new Color(0.45f, 0.6f, 1f), 1.6f);
            MeshKit.Child(r.gallery, "Glare", Look.HaloCard, r.glare, new Vector3(0f, 0f, Long - 8f), Vector3.zero, 62f);

            // The city from above: streets of light round a few bright squares, thinning to the edge, and nothing after it.
            r.city = Smith.Node(r.transform, "City below");
            var k2 = new MeshKit[3];
            for (int i = 0; i < 3; i++) k2[i] = new MeshKit();
            var rnd = new System.Random(85);
            float R(float a, float b2) => a + (float)rnd.NextDouble() * (b2 - a);
            for (int i = 0; i < Lights; i++)
            {
                float x = R(-190f, 190f), y = R(-60f, 330f);
                // Most lights lie along the streets, which run two ways and bend round the squares.
                if (i % 5 != 0) { if (i % 2 == 0) x = Mathf.Round(x / 19f) * 19f + 5f * Mathf.Sin(y * 0.03f) + R(-0.7f, 0.7f); else y = Mathf.Round(y / 23f) * 23f + 6f * Mathf.Sin(x * 0.027f) + R(-0.7f, 0.7f); }
                float edge = 250f + 40f * Mathf.Sin(x * 0.021f);
                if (y > edge || R(0f, 1f) < Mathf.InverseLerp(120f, 330f, y)) continue;
                float h = R(0f, 1f) < 0.3f ? R(0f, 13f) : 0f, w = R(0.2f, 0.46f) * (1f + Mathf.Max(0f, y) * 0.004f);
                var c = new Vector3(x, h, y);
                k2[i % 7 == 0 ? 1 : i % 11 == 0 ? 2 : 0].Quad(c + new Vector3(-w, -w), c + new Vector3(-w, w), c + new Vector3(w, w), c + new Vector3(w, -w), Vector3.back);
            }
            Material[] hue = { Look.Glow(new Color(1f, 0.76f, 0.4f), 2.2f), Look.Glow(new Color(0.55f, 0.85f, 1f), 2.2f), Look.Glow(new Color(1f, 0.35f, 0.45f), 2.2f) };
            for (int i = 0; i < 3; i++) SkyDome.Landmark(MeshKit.Child(r.city, "Lights", k2[i].Build("city lights"), hue[i], Vector3.zero, Vector3.zero).transform);
            for (int i = 0; i < 7; i++) Lastlight.Glow(r.city, new Vector3(R(-120f, 120f), 2f, R(40f, 210f)), i % 2 == 0 ? new Color(1f, 0.6f, 0.28f) : new Color(0.3f, 0.5f, 1f), R(70f, 120f), 0.3f);
            // Blocks standing up out of it, near enough to see how far down it is.
            Material glass = Skins.Of(Surface.Windows, new Color(0.08f, 0.1f, 0.19f), 8f, 0.05f, new Color(1.2f, 0.95f, 0.55f));
            for (int i = 0; i < 46; i++)
            {
                float x = R(16f, 120f) * (i % 2 == 0 ? 1f : -1f), w = 8f + i % 3 * 2f, d = 8f + i % 2 * 3f, h = 14f + i % 4 * 6f;
                MeshKit.Child(r.city, "Block", Foundry.Hull("below block" + i % 12, new Foundry.Rib(0f, w, d, 0.6f), new Foundry.Rib(h, w, d, 0.6f), new Foundry.Rib(h + 0.1f, w * 0.6f, d * 0.6f, 0.4f), new Foundry.Rib(h + 3f, w * 0.5f, d * 0.5f, 0.4f)), glass, new Vector3(x, 0f, R(-40f, 240f)), new Vector3(-90f, 0f, 0f));
            }
            r.city.localPosition = new Vector3(0f, -Deep, 0f);
            r.city.gameObject.SetActive(false);
            r.Step(0f);
        }

        protected override void Step(float dt)
        {
            z -= Rail * dt;
            float slow = out_ ? Mathf.Clamp01((14f - Age + left) / 3f) : 0f;
            if (Railscape.I != null) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.6f, slow);
            if (gallery != null)
            {
                Vector3 a = Bend(z), b = Bend(z + Long);
                gallery.localPosition = a * Mathf.Clamp01(z / 40f) + new Vector3(0f, 0f, z);
                gallery.localRotation = Quaternion.LookRotation(b - a * Mathf.Clamp01(z / 40f) + Vector3.forward * Long);
                glare.SetColor("_BaseColor", new Color(0.45f, 0.6f, 1f) * (1.6f * Mathf.Clamp01((z + Long - 14f) / 55f)));
                if (!out_ && z < -28f)
                {
                    // Inside, with nothing to be seen but the light at the end: outside it is another place now.
                    out_ = true; left = Age;
                    if (Biomes.Owned(85)) G.Level.Theme = open;
                    G.SwitchTheme(open);
                    city.gameObject.SetActive(true);
                }
                if (z < -Long - 20f) { Destroy(gallery.gameObject); gallery = null; }
            }
            if (!out_) return;
            // So far down that it hardly moves; it goes by on a loop longer than anyone will look at it.
            drift += Rail * 0.22f * dt;
            city.localPosition = new Vector3(Bend(120f).x * -0.3f, -Deep - Bend(120f).y * 0.3f, -Mathf.PingPong(drift, 46f));
        }

        float left;
        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; Brine.Release(gameObject); }
    }
}
