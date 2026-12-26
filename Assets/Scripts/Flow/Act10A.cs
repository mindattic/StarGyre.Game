using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 91 to 95, the first half of act 10, THE SLOW (RSG-T142, RSG-T171). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Stage 93 is hand-made, in Levels. The obstacles and
    /// sights only these stages have are below: slabs of slow time, remembered shelves, calls, and a bridge that comes and goes.
    /// </summary>
    public static class Act10A
    {
        const float Pi = Mathf.PI;
        static float Me(Game g) => g.Player.Angle;

        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 91: return AmberMile();
                case 92: return YesterdaysCanyon();
                // 93  PRISM HALLS, boss THE HEXARCH (hand-made already, in Levels; a case here would replace it)
                case 94: return ElevenYearsOfCalls();
                case 95: return BridgeThatWasnt();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Preserved>(91, "bubbles of slow time that hold every shot, then let them all go at once");
            BossCatalog.Add<KestrelEarlier>(92, "flies and fires exactly what you did ten seconds ago");
            BossCatalog.Add<Hexarch>(93, "squares its six wings to a hexagon, then does everything six times round, and swaps the gaps for the fire");
            BossCatalog.Add<Backlash>(94, "plays an attack, stops, swings end for end and plays it back in reverse");
            BossCatalog.Add<Gatekeeper>(95, "winds the distance in and out, so what was far is suddenly near");
        }

        // ---------------------------------------------------------------- 91

        /// <summary>
        /// Stage 91: slabs of slow time cross the ring. Their skirts are only slow; their cores have set hard, with ships in them,
        /// and creep round after you while you crawl. Halfway, a warship hangs alongside in the middle of blowing up.
        /// </summary>
        static LevelDef AmberMile()
        {
            Color amber = new Color(1f, 0.62f, 0.14f);
            LevelDef l = StageKit.Open(91);
            SlowSlab Slab(Game g, float at, float rate, float hold, int count = 1, float core = 17f, float skirt = 48f)
                => SlowSlab.Create(g.HazardRoot, amber, at, count, core, skirt, rate, hold);

            // Insectoids, slowed like everything else here.
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJJJBJJJJBJJJJBJ", Streams = 2, SpinTurns = 0.8f, EnterTime = 3.8f, FormationSpin = 0.12f, DiveEvery = 2.6f, DiveTime = 2.7f, FireEvery = 3.2f, ShotSpeed = 11f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Slow at the edges. Solid at the core.", 1.9f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Slab(g, Me(g) + 1.25f, 0f, 2.2f))
                .Add(3.4f, g => Slab(g, Me(g) - 0.75f, 0.45f, 3f))
                .Add(4.2f, g => Slab(g, Me(g) + Pi * 0.5f, -0.5f, 3.4f, 2)));
            // Then with company: the slabs herd you, the enemies don't.
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1.4f, g => Slab(g, Me(g) + 1f, -0.7f, 4.4f))
                    .Add(5.6f, g => Slab(g, Me(g) - 1f, 0.7f, 4.4f)),
                new WaveStep(new WaveSpec { Pattern = "JJWJBJWJJWJBJWJJW", Also = "NetCaster", Streams = 3, SpinTurns = -1.3f, FormationSpin = -0.3f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 14f, TimeLimit = 17f })));
            // The moment.
            l.Add(new BannerStep("", "Warship to starboard. Still exploding.", 2.2f));
            l.Add(new HazardStep()
                .Add(0f, g => StoppedShip.Hang(g.HazardRoot))
                .Add(1.6f, g => FrozenBlast(g, 0.4f))
                .Add(4.7f, g => FrozenBlast(g, 1.5f)));
            StageKit.Breather(l, "Salvage held in the amber", 1.2f);
            l.Add(new BannerStep("", "The slabs are moving faster", 1.5f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Slab(g, Me(g) + Pi * 0.5f, 0.85f, 4f, 2, 15f, 42f))
                .Add(5.2f, g => Slab(g, Me(g) + Pi / 3f, -0.75f, 4.2f, 3, 12f, 30f))
                .Add(5.4f, g => Slab(g, Me(g) + Pi, 1.15f, 4f, 1, 38f, 60f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJBJJWJJBJJWJJBJJWJJ", Also = "PackLeader RepairTender", Streams = 4, SpinTurns = 1.5f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 1.6f, FireEvery = 2.1f, ShotSpeed = 17f, FireWhileEntering = true, TimeLimit = 22f }));
            StageKit.BossFight(l, 91, "Old warship ahead, held in stopped time");
            return l;
        }

        /// <summary>The plates blown off the ship, stopped dead across the lane: solid, with one wide way between them.</summary>
        static Obstacle FrozenBlast(Game g, float turn)
        {
            var look = new ObstacleLook { Skin = Skin.Slab, Body = new Color(0.24f, 0.24f, 0.29f), Trim = new Color(0.5f, 0.16f, 0.06f) };
            Obstacle o = Obstacle.Create(g.HazardRoot, "Frozen Blast", look, 34f, 0.14f, 350);
            Obstacle.Motion creep = t => new Obstacle.Pose { Turn = -0.05f * t, Warn = Mathf.Clamp01(1.4f - t) };
            for (int i = 0; i < 6; i++)
            {
                float a = Me(g) + turn + 0.62f + i * 0.78f, r = 0.86f + 0.2f * (i % 2);
                Vector2 at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                float lean = a + (i % 3 - 1) * 0.6f;
                Vector2 d = new Vector2(Mathf.Cos(lean), Mathf.Sin(lean)) * (0.3f + 0.08f * (i % 3));
                o.Bar(at - d, at + d, 0.11f + 0.03f * (i % 2), creep);
            }
            // Hull plate, not planks: torn ends, and the frames it was riveted to bent up behind.
            Material torn = Skins.Grown(Surface.Plate, new Color(0.2f, 0.19f, 0.22f), 0.7f, 0.12f), burnt = Skins.Grown(Surface.Rock, new Color(0.24f, 0.12f, 0.07f), 0.6f, 0.15f);
            o.Dress((on, i) =>
            {
                float half = 0.3f + 0.08f * (i % 3), wide = 0.11f + 0.03f * (i % 2);
                Sculpt tongues = new Sculpt(), frames = new Sculpt();
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < 4; k++)
                    {
                        float y = (k - 1.5f) * wide * 0.5f, len = 0.02f + 0.05f * Forms.Hash(i * 4 + k, s + 2);
                        tongues.Sheet(new Vector3(s * (half - 0.04f), y - wide * 0.24f, -0.085f), new Vector3(s * (half - 0.04f), y + wide * 0.24f, -0.085f), new Vector3(s * (half + len), y + 0.02f, -0.12f - 0.05f * (k % 2)), new Vector3(s * (half + len), y + 0.02f, -0.12f - 0.05f * (k % 2)));
                    }
                for (int k = 0; k < 4; k++)
                {
                    float x = (k - 1.5f) * half * 0.5f, up = wide * (0.95f + 0.15f * Forms.Hash(i, k + 7));
                    frames.Tube(new[] { new Vector3(x, -wide * 1.1f, -0.06f), new Vector3(x, 0f, -0.13f), new Vector3(x + 0.03f, up, -0.05f) }, new[] { 0.016f, 0.022f, 0f }, 4);
                }
                Forms.Put(on, "Torn", tongues, burnt);
                Forms.Put(on, "Frames", frames, torn);
            });
            return o.Stay(1.6f);
        }

        // ---------------------------------------------------------------- 92

        /// <summary>
        /// Stage 92: the first canyon as it is remembered. Each shelf is in two places, swapping; the one with edges is the
        /// one that's there, and the last swap comes just over a second before it reaches you.
        /// </summary>
        static LevelDef YesterdaysCanyon()
        {
            LevelDef l = StageKit.Open(92);
            ObstacleLook rock = ObstacleLook.Of(92, Skin.Stone);
            rock.Body *= 0.5f;
            Hazard Shelf(Game g, float speed, float away, params float[] angleHalf) => Remembered.Shelf(g, rock, speed, away, angleHalf);

            l.Add(new WaveStep(new WaveSpec { Pattern = "DDDGDDDGDDDGDDDG", Also = "Ambusher Ambusher Sniper", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.4f, FormationSpin = 0.4f, DiveEvery = 1.9f, FireEvery = 3f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Solid rock has hard edges", 1.9f));
            // Left, then right, then breathe in.
            l.Add(new HazardStep()
                .Add(0.2f, g => Shelf(g, 34f, Pi, Pi, 78f))
                .Add(3f, g => Shelf(g, 34f, Pi, 0f, 78f))
                .Add(3f, g => Shelf(g, 34f, Pi * 0.5f, Pi, 58f, 0f, 58f)));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1.5f, g => Shelf(g, 36f, Pi, Me(g), 70f))
                    .Add(3.2f, g => Shelf(g, 36f, 1.7f, Me(g) + 1.2f, 60f))
                    .Add(3.2f, g => Shelf(g, 36f, -1.7f, Me(g) - 1.2f, 60f))
                    .Add(3.2f, g => Shelf(g, 36f, Pi * 0.5f, Me(g), 52f, Me(g) + Pi, 52f)),
                new WaveStep(new WaveSpec { Pattern = "DWGDWDWGDWDWGDWD", Also = "Charger Lancer", Streams = 3, SpinTurns = -1.7f, FormationSpin = -0.45f, DiveEvery = 1.7f, FireEvery = 2.3f, ShotSpeed = 16f, TimeLimit = 18f })));
            // The moment: nothing else in the sky.
            l.Add(new WaitStep(0.6f));
            l.Add(new HazardStep().Add(0.2f, g => Oncoming.Fly(g.HazardRoot)));
            StageKit.Breather(l, "Clear stretch", -1.9f);
            l.Add(new BannerStep("", "Closing faster. Watch the edges.", 1.5f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Shelf(g, 40f, Pi, Pi * 0.5f, 78f))
                .Add(2.1f, g => Shelf(g, 40f, Pi, -Pi * 0.5f, 78f))
                .Add(2.1f, g => Shelf(g, 40f, Pi / 3f, 0f, 36f, Pi * 2f / 3f, 36f, -Pi * 2f / 3f, 36f))
                .Add(2.3f, g => Shelf(g, 40f, Pi, Me(g), 88f))
                .Add(2.6f, g => Shelf(g, 42f, Pi * 0.5f, Pi * 0.25f, 60f, -Pi * 0.75f, 60f))
                .Add(2.2f, g => Shelf(g, 42f, Pi, Me(g) + 0.6f, 82f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GWWBGWWGWWBGWWGWWBG", Also = "Carrier ShieldBearer Lancer", Streams = 3, SpinTurns = 1.9f, TwoRings = true, FormationSpin = 0.5f, DiveEvery = 1.4f, FireEvery = 1.8f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 22f }));
            StageKit.BossFight(l, 92, "Contact ahead. It flies like you.");
            return l;
        }

        // ---------------------------------------------------------------- 94

        // The calls that kill are broad red bands across the ring itself; the scenery's are thin, far outside it, and are
        // turned down here so the two can't be taken for each other.
        static readonly Color CallRed = new Color(1f, 0.1f, 0.2f);

        /// <summary>
        /// Stage 94: calls strung nose to tail, each a solid red band with a break where she drew breath. The breaks wander
        /// from call to call and the string is a tunnel you thread; the last string is the whole eleven years.
        /// </summary>
        static LevelDef ElevenYearsOfCalls()
        {
            LevelDef l = StageKit.Open(94);
            l.Theme.Accent = new Color(0.2f, 0.5f, 0.5f);
            l.Theme.Rock = new Color(0.38f, 0.36f, 0.4f);
            var look = new ObstacleLook { Skin = Skin.Slab, Body = new Color(0.2f, 0.026f, 0.045f), Trim = new Color(1f, 0.32f, 0.26f), Edge = CallRed, Calm = new Color(1f, 0.85f, 0.8f), Alarm = new Color(1f, 0.3f, 0.08f) };

            l.Add(new WaveStep(new WaveSpec { Pattern = "5585558555855585", Also = "Splitter", Streams = 3, SpinTurns = 1f, FormationSpin = 0.25f, DiveEvery = 2.3f, FireEvery = 2.6f, ShotSpeed = 15f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Each ring has a break. Go through it.", 1.9f));
            l.Add(Strings(new HazardStep(), look, 5, 0.9f, 32f, 38f, 0.45f, 0.5f, 0f));
            l.Add(Strings(new HazardStep(), look, 11, 0.52f, 32f, 36f, 0.9f, 0.55f, 0.25f));
            // Two strings at once: the second follows on with its breaks going the other way.
            l.Add(new TogetherStep(
                Strings(Strings(new HazardStep(), look, 7, 0.55f, 32f, 38f, 0.9f, 0.6f, 0.2f), look, 7, 0.55f, 32f, 38f, -0.9f, 0.6f, 0.2f, 2.6f),
                new WaveStep(new WaveSpec { Pattern = "559855985598559", Also = "Spinner", Streams = 2, SpinTurns = -1.4f, FormationSpin = -0.35f, DiveEvery = 2.4f, FireEvery = 2.7f, ShotSpeed = 15f, TimeLimit = 18f })));
            StageKit.Breather(l, "Carrier clear", 1.5f, 14);
            // The moment: thirty-one of her calls, from the first year to the eleventh.
            l.Add(new BannerStep("", "Eleven years of calls, in order", 2f));
            l.Add(Years(look));
            l.Add(new WaveStep(new WaveSpec { Pattern = "5985598559855985598", Also = "Phalanx RepairTender", Streams = 3, SpinTurns = 1.8f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.5f, FireEvery = 1.9f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 22f }));
            StageKit.BossFight(l, 94, "Double-ended warship ahead. It repeats every attack in reverse.");
            return l;
        }

        /// <summary>A string of calls every so many seconds; from call to call the break wanders by up to sway either way,
        /// step along its path at a time, and each one's break still drifts by drift as it comes.</summary>
        static HazardStep Strings(HazardStep h, ObstacleLook look, int count, float every, float speed, float halfDeg, float sway, float step, float drift, float after = 0.2f)
        {
            float from = 0f;
            for (int i = 0; i < count; i++)
            {
                int k = i;
                h.Add(k == 0 ? after : every, g =>
                {
                    if (k == 0) from = Me(g);
                    return Call(g, look, speed, from + sway * Mathf.Sin(k * step), halfDeg, k % 2 == 0 ? drift : -drift, k, 1f);
                });
            }
            return h;
        }

        /// <summary>One call: a broad solid band of light with a break in it, and her voice standing up all round its rim.</summary>
        static Obstacle Call(Game g, ObstacleLook look, float speed, float breakAt, float halfDeg, float drift, int seed, float strength)
        {
            Material voice = Look.Glow(Color.Lerp(look.Edge, look.Body, 0.4f), 1.3f);
            float half = Pi - halfDeg * Mathf.Deg2Rad;
            return Obstacle.Create(g.HazardRoot, "Call", look, speed, 0.12f, 120)
                .Slice(breakAt + Pi, half, t => new Obstacle.Pose { Turn = -drift * Mathf.Sin(Mathf.Max(0f, t) * 1.8f), Warn = Mathf.Clamp01(1.2f - t) }, 0.8f, 1.2f)
                .Dress((on, _) =>
                {
                    const int n = 26;
                    for (int i = 0; i < n; i++)
                    {
                        float a = Mathf.Lerp(-half, half, (i + 0.5f) / n);
                        float loud = strength * Mathf.Abs(Mathf.Sin(i * 0.9f + seed * 1.7f) * Mathf.Sin(i * 0.37f + seed));
                        MeshKit.Child(on, "Voice", MeshKit.Pyramid(4, 0.5f, 1f), voice, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 1.2f, new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f)).transform.localScale = new Vector3(0.06f, 0.04f + 0.26f * loud, 0.06f);
                    }
                });
        }

        /// <summary>Thirty-one calls out of eleven years: they begin quick, loud and bright, and get slower, deeper in colour and
        /// fainter of voice, until the last is hardly more than a breath.</summary>
        static HazardStep Years(ObstacleLook young)
        {
            const int calls = 31;
            var h = new HazardStep();
            float at = 0f;
            for (int i = 0; i < calls; i++)
            {
                int n = i;
                float age = i / (calls - 1f);
                ObstacleLook look = young.Lit(Color.Lerp(new Color(1f, 0.2f, 0.42f), new Color(0.72f, 0.05f, 0.1f), age));
                look.Body = Color.Lerp(new Color(0.3f, 0.035f, 0.065f), new Color(0.13f, 0.06f, 0.075f), age);
                look.Trim = Color.Lerp(new Color(1f, 0.5f, 0.35f), new Color(0.4f, 0.4f, 0.46f), age);     // it goes grey
                h.Add(i == 0 ? 0.2f : Mathf.Lerp(0.36f, 0.62f, age), g =>
                {
                    if (n == 0) at = Me(g);
                    if (n == 14) g.ShowBanner("", "Year five", 1.8f);
                    if (n == 28) g.ShowBanner("", "Year eleven", 2.2f);
                    return Call(g, look, 32f, at + 1.5f * Mathf.Sin(n * Mathf.Lerp(0.34f, 0.24f, age)), Mathf.Lerp(38f, 44f, age), 0f, n, Mathf.Lerp(1.5f, 0.15f, age));
                });
            }
            return h;
        }

        // ---------------------------------------------------------------- 95

        /// <summary>
        /// Stage 95: decks of light that exist one beat in two, neighbours in turn, their outlines glowing before they are
        /// there. Halfway over are two empty watch posts, facing the machine.
        /// </summary>
        static LevelDef BridgeThatWasnt()
        {
            LevelDef l = StageKit.Open(95);
            ObstacleLook light = ObstacleLook.Of(95, Skin.Slab);
            light.Body = new Color(0.24f, 0.29f, 0.42f);
            light.Trim = new Color(0.5f, 0.56f, 0.7f);
            light.Edge = new Color(1f, 0.36f, 0.06f);

            l.Add(new WaveStep(new WaveSpec { Pattern = "00000000000000", Streams = 2, SpinTurns = 1.2f, FormationSpin = 0.3f, DiveEvery = 2.1f, FireEvery = 2.6f, ShotSpeed = 16f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Spans come and go. Clear out before they glow.", 2f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Decks(g, light, 30f, Me(g) + Pi * 0.5f, 0f, true, 2))
                .Add(2.4f, g => Decks(g, light, 30f, Me(g) + Pi * 0.5f, 0f, false, 2))
                .Add(2.4f, g => Decks(g, light, 32f, Me(g), 0f, true, 3))
                .Add(2.4f, g => Decks(g, light, 32f, Me(g) + Pi * 0.5f, 0.3f, false, 3)));
            // Quarters that stand in the ring and take it in turns: step across on the beat.
            l.Add(new HazardStep()
                .Add(0.2f, g => Quarters(g, light, Me(g) + Pi / 4f, 4, 3.2f, 6.4f)));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1.6f, g => Decks(g, light, 34f, Me(g), 0.4f, false, 3))
                    .Add(2.2f, g => Decks(g, light, 34f, Me(g) + 1f, -0.4f, true, 3))
                    .Add(2.2f, g => Decks(g, light, 34f, Me(g), 0f, true, 4))
                    .Add(2.2f, g => Decks(g, light, 34f, Me(g) + Pi * 0.5f, 0.4f, false, 4)),
                new WaveStep(new WaveSpec { Pattern = "0D0G0D0G0D0G0D0G", Also = "Mortar Splitter", Streams = 3, SpinTurns = -1.5f, FormationSpin = -0.4f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 18f })));
            // The moment: nothing to dodge, nothing to shoot.
            l.Add(new WaitStep(0.8f));
            l.Add(new HazardStep().Add(0.2f, g => WatchPosts.Stand(g.HazardRoot)));
            StageKit.Breather(l, "Bridge lights ahead", 1.6f);
            l.Add(new BannerStep("", "Faster now. Both sides.", 1.5f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Decks(g, light, 38f, Me(g) + Pi * 0.5f, 0.5f, true, 4))
                .Add(1.9f, g => Decks(g, light, 38f, Me(g), -0.5f, false, 4))
                .Add(1.9f, g => Decks(g, light, 38f, Me(g) + 1f, 0.6f, true, 3))
                .Add(2.6f, g => Quarters(g, light, Me(g) + Pi / 6f, 6, 3f, 6f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "0G00G00G00G00G0", Also = "Tether ShieldBearer Homer", Streams = 4, SpinTurns = 1.6f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.4f, FireEvery = 1.8f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 22f }));
            StageKit.BossFight(l, 95, "One of the builders is still on watch");
            return l;
        }

        /// <summary>There or not, one beat in two; ghosts brighten just before they are back.</summary>
        static Obstacle.Pose PartTime(float t, float period, float phase, float share, float turn = 0f)
        {
            float u = Mathf.Repeat(phase - t / period, 1f);      // solid while u is under share
            bool there = u < share;
            return new Obstacle.Pose { Turn = turn, Ghost = !there, Warn = there ? 0.6f : Mathf.Clamp01(1f - (1f - u) * period / 0.6f) };
        }

        /// <summary>Parallel decks across the tunnel, every other one real as they arrive: the outer ones, or the inner.</summary>
        static Obstacle Decks(Game g, ObstacleLook look, float speed, float angle, float spin, bool firstIsReal, int count)
        {
            const float period = 1.5f;
            Obstacle o = Obstacle.Create(g.HazardRoot, "Part-time Decks", look, speed, 0.16f, 350);
            Vector2 d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), n = new Vector2(-d.y, d.x);
            float width = 2.3f / count;
            for (int i = 0; i < count; i++)
            {
                float off = (i - (count - 1) * 0.5f) * width, len = Mathf.Sqrt(Mathf.Max(0.2f, 1.9f - off * off)), phase = (i % 2 == 0) == firstIsReal ? 0.25f : 0.75f;
                o.Bar(n * off - d * len, n * off + d * len, width * 0.5f - 0.05f, t => PartTime(t, period, phase, 0.5f, -spin * t));
            }
            return o;
        }

        /// <summary>The ring cut in slices that stand there for some seconds, odd ones and even ones existing in turn.</summary>
        static Obstacle Quarters(Game g, ObstacleLook look, float first, int count, float period, float stay)
        {
            Obstacle o = Obstacle.Create(g.HazardRoot, "Part-time Quarters", look, 34f, 0.16f, 500);
            float slot = Tunnel.TwoPi / count;
            for (int i = 0; i < count; i++)
            {
                float phase = i % 2 == 0 ? 0.62f : 0.12f;
                o.Slice(first + i * slot, slot * 0.5f - 0.06f, t => PartTime(t, period, phase, 0.38f), 0.5f, 1.3f);
            }
            return o.Stay(stay);
        }
    }

    // -------------------------------------------------------------------- what only these stages have

    /// <summary>Something to look at on its way past, harmless and never on the ring (RSG-T142).</summary>
    public abstract class SlowSight : Hazard
    {
        protected float Age, Life;

        protected static T New<T>(Transform parent, string name, float life) where T : SlowSight
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            T s = go.AddComponent<T>();
            s.Life = life;
            s.Build();
            s.Show(0f);
            return s;
        }

        protected abstract void Build();
        protected abstract void Show(float dt);

        public override void Tick(float dt, Game game)
        {
            Age += dt;
            if (Age >= Life) { Remove(); return; }
            Show(dt);
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        void OnDestroy() => Hulks.Release(gameObject);

        protected static Transform Node(Transform on, Vector3 at, Vector3 euler = default)
        {
            Transform t = new GameObject("Node").transform;
            t.SetParent(on, false);
            t.localPosition = at;
            t.localEulerAngles = euler;
            return t;
        }

        protected static Transform Put(Transform on, Mesh mesh, Material mat, Vector3 at, Vector3 size, Vector3 euler = default)
        {
            Transform t = MeshKit.Child(on, "Bit", mesh, mat, at, euler).transform;
            t.localScale = size;
            return t;
        }

        /// <summary>From behind the veil to a place, a long look at it, and on past the camera.</summary>
        protected static float Visit(float age, float inTime, float hold, float at, float creep)
        {
            if (age < inTime) return Mathf.Lerp(150f, at, Tunnel.EaseOut(age / inTime));
            float z = at - creep * (age - inTime);
            float gone = age - inTime - hold;
            return gone > 0f ? z - 26f * gone * gone : z;
        }
    }

    /// <summary>
    /// Stage 91's slab of slow time: it settles on the ring and creeps round it. In its skirts, flat and soft, the ship crawls;
    /// its core has set hard, dark, with red edges and a ship sunk in it, and kills. The slow part never does.
    /// </summary>
    public sealed class SlowSlab : Standing
    {
        const float Share = 0.42f;
        float first, core, skirt, rate, was;
        int count;
        bool known;
        Transform model;

        public static SlowSlab Create(Transform parent, Color amber, float at, int count, float coreDeg, float skirtDeg, float rate, float hold)
        {
            SlowSlab h = New<SlowSlab>(parent, "Slow Slab", 2.6f, hold, true);
            h.first = at; h.count = count; h.rate = rate;
            h.core = coreDeg * Mathf.Deg2Rad; h.skirt = skirtDeg * Mathf.Deg2Rad;
            h.model = new GameObject("Model").transform;
            h.model.SetParent(h.transform, false);
            for (int i = 0; i < count; i++) h.Pour(i * Tunnel.TwoPi / count, amber, i);
            h.Draw(0f);
            return h;
        }

        void Pour(float at, Color amber, int seed)
        {
            Transform on = new GameObject("Slab").transform;
            on.SetParent(model, false);
            on.localRotation = Quaternion.Euler(0f, 0f, at * Mathf.Rad2Deg);
            float whole = core + skirt;
            // The skirt: three flat layers, thickest by the core and running out thin, with grit hung in it, drawn out sideways.
            for (int k = 2; k >= 0; k--)
            {
                float reach = core + skirt * (0.42f + 0.29f * k), lip = 0.06f * k;
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(on, "Haze", Haze(0.72f + lip, 1.29f - lip, s * core * 0.96f, s * reach), Soft(amber), new Vector3(0f, 0f, 0.08f + 0.03f * k), Vector3.zero);
            }
            var tails = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 5; k++)
                {
                    float from = s * (core + skirt * 0.96f), to = s * (core + skirt * (1.04f + 0.2f * Forms.Hash(k, seed + s + 3))), r = 0.92f + 0.045f * k;
                    Vector3 P(float a, float q) => new Vector3(Mathf.Cos(a) * q, Mathf.Sin(a) * q, 0.12f);
                    tails.Sheet(P(from, r - 0.023f), P(from, r + 0.023f), P(to, r), P(to, r));
                }
            Forms.Put(on, "Tails", tails, Look.Glow(amber, 0.3f));
            var grit = new Sculpt();
            for (int i = 0; i < 26; i++)
            {
                float a = (core + skirt * (0.05f + 0.85f * Forms.Hash(i, seed))) * (i % 2 == 0 ? 1f : -1f), r = 0.82f + 0.38f * Forms.Hash(i, seed + 5), len = 0.03f + 0.06f * Forms.Hash(i, 9);
                Vector3 c = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.02f), d = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f) * len;
                grit.Tube(new[] { c - d, c, c + d }, new[] { 0f, 0.009f, 0f }, 4);
            }
            Forms.Put(on, "Grit", grit, Look.Glow(Color.Lerp(amber, Color.white, 0.35f), 1f));
            // The core: deep, dark, hard, broken at its face, with a fighter still in it.
            SlowArt.HotSlice(on, 0.6f, 1.36f, core, 0.36f, Skins.Grown(Surface.Ice, new Color(0.3f, 0.12f, 0.03f), 0.8f, 0.3f, amber * 0.45f), new Color(1f, 0.14f, 0.06f));
            var shards = new Sculpt();
            for (int i = 0, n = Mathf.Max(6, Mathf.RoundToInt(core * 22f)); i < n; i++)
            {
                float a = core * 1.8f * ((i + 0.5f) / n - 0.5f), r = 0.66f + 0.62f * Forms.Hash(i, seed + 11);
                shards.Lump(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.18f), new Vector3(0.05f + 0.05f * Forms.Hash(i, 2), 0.05f, 0.05f), Quaternion.Euler(i * 40f, i * 70f, i * 110f), 0.25f, 5, 3);
            }
            Forms.Put(on, "Shards", shards, Skins.Grown(Surface.Ice, amber * 0.4f, 0.5f, 0.35f, amber * 0.6f));
            int ships = core > 0.5f ? 3 : 1;
            for (int i = 0; i < ships; i++)
            {
                float a = ships == 1 ? 0f : core * 0.62f * (i - 1);
                Transform hold = new GameObject("Caught").transform;
                hold.SetParent(on, false);
                hold.localPosition = new Vector3(Mathf.Cos(a) * 0.98f, Mathf.Sin(a) * 0.98f, -0.21f);
                hold.localRotation = Quaternion.Euler(-62f + 25f * i, 35f + 70f * (seed + i), 20f);
                if (Fleet.Make(hold, (seed + i) % 2 == 0 ? "GalaxyRaptor" : "LightFox", seed * 3 + i, Livery.Grey, 0.42f, 0f) == null)
                    MeshKit.Child(hold, "Fighter", MeshKit.Ship(), Skins.Grown(Surface.Plate, new Color(0.26f, 0.25f, 0.28f), 0.4f, 0.1f), Vector3.zero, new Vector3(90f, 0f, 0f), 0.13f);
            }
        }

        static Material soft;

        /// <summary>The slow part is haze you can see through; only what has set hard is solid.</summary>
        static Material Soft(Color amber)
        {
            if (soft != null) return soft;
            soft = Look.Particle(1f);
            soft.SetFloat("_Blend", 0f);
            soft.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            soft.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            Color c = amber * 0.75f; c.a = 0.42f;
            soft.SetColor("_BaseColor", c);
            return soft;
        }

        /// <summary>A flat slice of haze: thick at the first angle, nothing at the second or at its inner and outer edges.</summary>
        static Mesh Haze(float inner, float outer, float from, float to)
        {
            const int Segs = 16, Rows = 3;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            for (int i = 0; i <= Segs; i++)
                for (int j = 0; j <= Rows; j++)
                {
                    float k = i / (float)Segs, a = Mathf.Lerp(from, to, k), r = Mathf.Lerp(inner, outer, j / (float)Rows);
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
                    uv.Add(new Vector2(0.5f, 0.5f));
                    c.Add(new Color(1f, 1f, 1f, j == 0 || j == Rows ? 0f : 1f - k * k));
                    if (i == Segs || j == Rows) continue;
                    int n = i * (Rows + 1) + j, m = n + Rows + 1;
                    t.AddRange(new[] { n, m, m + 1, n, m + 1, n + 1, n, m + 1, m, n, n + 1, m + 1 });
                }
            var mesh = new Mesh { name = "slow haze" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            return mesh;
        }

        protected override void OnDestroy() => Hulks.Release(gameObject);

        float AngleAt(float at) => first + rate * Mathf.Clamp(at - WarnTime, 0f, Hold);

        float Off(float angle, float at)
        {
            float best = Mathf.PI;
            for (int i = 0; i < count; i++) best = Mathf.Min(best, Mathf.Abs(Tunnel.Delta(AngleAt(at) + i * Tunnel.TwoPi / count, angle)));
            return best;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            return r > 0.6f - hull && r < 1.36f + hull && Off(Mathf.Atan2(p.y, p.x), at) < core + Mathf.Atan(hull / Mathf.Max(0.1f, r));
        }

        public override void Tick(float dt, Game game)
        {
            base.Tick(dt, game);
            PlayerShip ship = game.Player;
            if (dt <= 0f) return;
            if (!ship.Alive || ship.Rolling) { known = false; return; }
            if (known && Live && Off(ship.Angle, Age) < core + skirt) ship.Drift(-(1f - Share) * Tunnel.Delta(was, ship.Angle) / dt, dt);
            was = ship.Angle;
            known = true;
        }

        protected override void Draw(float dt)
        {
            float k = 1f - Warned01, z = Left01 > 0f ? -14f * Left01 * Left01 : SpawnZ * k * k;
            model.localPosition = new Vector3(0f, 0f, z);
            model.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            model.localRotation = Quaternion.Euler(0f, 0f, AngleAt(Age) * Mathf.Rad2Deg);
        }
    }

    static class SlowArt
    {
        /// <summary>A slice of the ring about +X, with the hot edges that mean it kills.</summary>
        public static void HotSlice(Transform on, float inner, float outer, float half, float depth, Material body, Color edge)
        {
            int segs = Mathf.Max(2, Mathf.CeilToInt(half * 14f));
            float front = -depth * 0.5f;
            Material hot = Look.Glow(edge, 2.4f);
            MeshKit.Child(on, "Slice", MeshKit.Arc(inner, outer, -half, half * 2f, segs, depth), body, Vector3.zero, Vector3.zero);
            foreach (float r in new[] { inner, outer })
                MeshKit.Child(on, "Rim", MeshKit.Arc(r - 0.014f, r + 0.014f, -half, half * 2f, segs, 0.05f), hot, new Vector3(0f, 0f, front), Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = half * s, mid = (inner + outer) * 0.5f;
                MeshKit.Child(on, "Edge", MeshKit.Box(Vector3.one), hot, new Vector3(Mathf.Cos(a) * mid, Mathf.Sin(a) * mid, front), new Vector3(0f, 0f, a * Mathf.Rad2Deg)).transform.localScale = new Vector3(outer - inner, 0.03f, 0.06f);
            }
        }
    }

    /// <summary>
    /// Ships stopped halfway through blowing up (RSG-T171), for stage 91's moment and the amber's own wrecks: a hull broken in
    /// two with its decks and ribs showing, and the fire that did it standing in the gap. Bows are toward +z, the break at 0.
    /// </summary>
    static class Hulks
    {
        static readonly Color Steel = new Color(0.27f, 0.29f, 0.35f), Armour = new Color(0.36f, 0.36f, 0.4f), Dark = new Color(0.07f, 0.065f, 0.07f), Ports = new Color(1f, 0.74f, 0.42f);
        static Material orange, gold, smoke;

        /// <summary>Lets go of a sight's own meshes, but not of what everyone draws with: the fleet's hulls, and the light and cloud cards.</summary>
        public static void Release(GameObject root)
        {
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null && (!f.sharedMesh.isReadable || f.sharedMesh.name == "halo" || f.sharedMesh.name.StartsWith("cloud "))) f.sharedMesh = null;
            MeshKit.ReleaseOwned(root);
        }

        static Vector3[] Ring(float w, float top, float keel, float z) => new[]
        {
            new Vector3(w * 0.5f, top, z), new Vector3(w, top * 0.35f, z), new Vector3(w, -keel * 0.25f, z), new Vector3(w * 0.4f, -keel, z),
            new Vector3(-w * 0.4f, -keel, z), new Vector3(-w, -keel * 0.25f, z), new Vector3(-w, top * 0.35f, z), new Vector3(-w * 0.5f, top, z)
        };

        /// <summary>Both halves of a warship or a freighter. one paints everything alike, for a shape seen against the light.</summary>
        public static void Halves(Transform fore, Transform aft, bool freighter, float length, float beam, int seed, Material one = null)
        {
            Sculpt[] hull = { new Sculpt(), new Sculpt() }, armour = { new Sculpt(), new Sculpt() }, dark = { new Sculpt(), new Sculpt() }, ports = { new Sculpt(), new Sculpt() };
            Sculpt drive = new Sculpt();
            float L = length, b = beam;
            float[] fu = { 0.035f, 0.15f, 0.29f, 0.42f, 0.5f }, fw = { 1f, 0.94f, 0.7f, 0.36f, 0.07f }, au = { 0.035f, 0.17f, 0.33f, 0.45f, 0.5f }, aw = { 1f, 1.03f, 1f, 0.88f, 0.66f };
            var rings = new List<Vector3[]>();
            if (freighter)
            {
                // A blunt command block ahead; behind it a truss with its containers, some of them shaken loose.
                for (int i = 0; i < 4; i++) rings.Add(Ring(b * (i == 3 ? 0.55f : 0.86f), b * (i == 3 ? 0.35f : 0.72f), b * (i == 3 ? 0.5f : 0.8f), L * (0.1f + 0.1f * i)));
                Forms.Loft(hull[0], rings);
                armour[0].Box(new Vector3(0f, b * 0.92f, L * 0.22f), new Vector3(b * 1.1f, b * 0.42f, L * 0.11f));
                ports[0].Box(new Vector3(0f, b * 0.95f, L * 0.2765f), new Vector3(b * 0.96f, b * 0.09f, 0.08f));
                for (int half = 0; half < 2; half++)
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sy = -1; sy <= 1; sy += 2)
                        {
                            float z0 = half == 0 ? L * 0.02f : -L * 0.03f, z1 = half == 0 ? L * 0.12f : -L * 0.4f;
                            hull[half].Beam(new Vector3(sx * b * 0.26f, sy * b * 0.26f, z0), new Vector3(sx * b * 0.26f, sy * b * 0.26f, z1), b * 0.1f);
                            for (int k = 0; half == 1 && k < 6; k++) hull[1].Beam(new Vector3(sx * b * 0.26f, sy * b * 0.26f, Mathf.Lerp(z0, z1, k / 6f)), new Vector3(sx * b * 0.26f * (k % 2 * 2 - 1), sy * b * 0.26f * (1 - k % 2 * 2), Mathf.Lerp(z0, z1, (k + 1) / 6f)), b * 0.05f);
                        }
                for (int k = 0; k < 4; k++)
                    for (int q = 0; q < 4; q++)
                    {
                        float a = (q + 0.5f) * Mathf.PI * 0.5f, h = Forms.Hash(seed + k, q), slip = k == 0 ? 0.45f * h : h > 0.85f ? 0.3f : 0f;
                        if (h < 0.12f) continue;
                        (q % 3 == k % 3 ? hull[1] : armour[1]).Box(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * b * (0.72f + slip) + new Vector3(0f, 0f, -L * (0.09f + 0.09f * k)), new Vector3(b * 0.62f, b * 0.62f, L * 0.082f), Quaternion.Euler(slip * 40f, slip * 60f, slip * 50f));
                    }
                rings = new List<Vector3[]> { Ring(b * 0.8f, b * 0.7f, b * 0.7f, -L * 0.4f), Ring(b, b * 0.85f, b * 0.85f, -L * 0.44f), Ring(b * 0.95f, b * 0.8f, b * 0.8f, -L * 0.5f) };
                Forms.Loft(hull[1], rings);
            }
            else
            {
                for (int i = 0; i < 5; i++) rings.Add(Ring(fw[i] * b, (0.16f + 0.42f * fw[i]) * b, (0.12f + 0.5f * fw[i]) * b, fu[i] * L));
                Forms.Loft(hull[0], rings);
                rings = new List<Vector3[]>();
                for (int i = 0; i < 5; i++) rings.Add(Ring(aw[i] * b, 0.58f * aw[i] * b, 0.62f * aw[i] * b, -au[i] * L));
                Forms.Loft(hull[1], rings);
                // Bridge, turrets and armour belts forward; a second tower, nacelles and fins aft.
                armour[0].Box(new Vector3(0f, b * 0.72f, L * 0.1f), new Vector3(b * 0.72f, b * 0.36f, L * 0.13f)).Box(new Vector3(0f, b * 0.98f, L * 0.085f), new Vector3(b * 0.5f, b * 0.26f, L * 0.07f));
                hull[0].Beam(new Vector3(0f, b, L * 0.07f), new Vector3(0f, b * 1.75f, L * 0.05f), b * 0.07f).Beam(new Vector3(-b * 0.3f, b * 1.4f, L * 0.06f), new Vector3(b * 0.3f, b * 1.4f, L * 0.06f), b * 0.04f);
                ports[0].Box(new Vector3(0f, b * 1f, L * 0.1215f), new Vector3(b * 0.44f, b * 0.07f, 0.08f));
                foreach (float z in new[] { 0.22f, 0.32f })
                {
                    float y = b * (0.95f - z * 1.7f);
                    armour[0].Box(new Vector3(0f, y, L * z), new Vector3(b * 0.4f, b * 0.24f, b * 0.5f));
                    for (int s = -1; s <= 1; s += 2) hull[0].Beam(new Vector3(s * b * 0.1f, y + 0.05f, L * z), new Vector3(s * b * 0.1f, y + b * 0.1f, L * z + b * 0.85f), b * 0.06f);
                }
                armour[1].Box(new Vector3(0f, b * 0.72f, -L * 0.24f), new Vector3(b * 0.6f, b * 0.4f, L * 0.16f));
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        armour[0].Box(new Vector3(s * b * (0.98f - 0.2f * k), 0f, L * (0.09f + 0.13f * k)), new Vector3(b * 0.1f, b * 0.34f, L * 0.11f), Quaternion.Euler(0f, s * -9f * (k + 0.4f), 0f));
                        armour[1].Box(new Vector3(s * b * 1.02f, 0f, -L * (0.1f + 0.13f * k)), new Vector3(b * 0.1f, b * 0.34f, L * 0.11f));
                    }
                    hull[1].Box(new Vector3(s * b * 1.12f, -b * 0.1f, -L * 0.39f), new Vector3(b * 0.55f, b * 0.5f, L * 0.2f));
                    hull[1].Sheet(new Vector3(s * b * 0.4f, b * 0.5f, -L * 0.3f), new Vector3(s * b * 0.9f, b * 1.35f, -L * 0.44f), new Vector3(s * b * 0.9f, b * 1.25f, -L * 0.52f), new Vector3(s * b * 0.4f, b * 0.4f, -L * 0.48f));
                    drive.Box(new Vector3(s * b * 1.12f, -b * 0.1f, -L * 0.492f), new Vector3(b * 0.4f, b * 0.34f, 0.12f));
                }
            }
            for (int s = -1; s <= 1; s += 2) drive.Box(new Vector3(s * b * 0.32f, 0f, -L * 0.502f), new Vector3(b * 0.42f, b * 0.5f, 0.12f));
            for (int half = 0; half < 2; half++)
            {
                float way = half == 0 ? 1f : -1f, w = freighter && half == 0 ? 0.86f : freighter ? 0.45f : 1f, at = freighter && half == 0 ? L * 0.1f : L * 0.035f;
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < 9; k++)
                    {
                        if (Forms.Hash(seed * 5 + k, s * 3 + half) < 0.3f || (freighter && half == 1)) continue;
                        ports[half].Box(new Vector3(s * b * Mathf.Lerp(1.03f, half == 0 ? 0.8f : 1.04f, k / 9f) * w, -b * 0.13f, way * L * (0.06f + 0.024f * k)), new Vector3(0.09f, 0.12f, L * 0.012f));
                    }
                // The break: black inside, decks torn off at different lengths, and ribs bent outward to points.
                for (int k = 0; k < 4; k++) dark[half].Box(new Vector3((Forms.Hash(k, seed) - 0.5f) * b * 0.3f, b * w * (0.4f - 0.28f * k), way * (at - L * 0.02f * Forms.Hash(k + 4, seed + half))), new Vector3(b * w * (1.5f - 0.5f * Mathf.Abs(k - 1.5f) * 0.5f), b * 0.05f, L * 0.075f));
                dark[half].Box(new Vector3(0f, 0f, way * (at + 0.02f)), new Vector3(b * w * 1.25f, b * w * 0.85f, 0.16f));
                for (int k = 0; k < 11; k++)
                {
                    float a = (k + 0.5f * Forms.Hash(k, seed)) * Tunnel.TwoPi / 11f, len = L * (0.035f + 0.05f * Forms.Hash(k + 20, seed + half));
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.62f, 0f) * b * w * 0.94f;
                    (k % 3 == 0 ? dark[half] : hull[half]).Tube(new[] { d + Vector3.forward * way * (at + L * 0.02f), d * 1.04f + Vector3.forward * way * (at - len * 0.5f), d * (1.2f + 0.25f * Forms.Hash(k, half)) + Vector3.forward * way * (at - len) }, new[] { b * 0.075f, b * 0.055f, 0f }, 4);
                }
            }
            Material steel = one ?? Skins.Of(Surface.Plate, Steel, L * 0.22f, 0.07f), plate = one ?? Skins.Of(Surface.Plate, Armour, L * 0.16f, 0.07f), black = one ?? Look.Lit(Dark), lit = one ?? Look.Glow(Ports, 1.5f);
            for (int half = 0; half < 2; half++)
            {
                Transform on = half == 0 ? fore : aft;
                Forms.Put(on, "Hull", hull[half], steel);
                Forms.Put(on, "Armour", armour[half], plate);
                Forms.Put(on, "Decks", dark[half], black);
                if (one == null && !(freighter && half == 1)) Forms.Put(on, "Ports", ports[half], lit);
            }
            if (one == null) Forms.Put(aft, "Drive", drive, Look.Glow(new Color(0.45f, 0.65f, 1f), 1.1f));
        }

        /// <summary>An explosion that has stopped: billows of fire crusted over with soot, solid enough to touch, flattened across the
        /// break it came out of, with splinters of burning metal hung on their way outward, each drawn to a point.</summary>
        public static void Fire(Transform on, float size, int seed)
        {
            Sculpt hot = new Sculpt(), soot = new Sculpt(), sparks = new Sculpt();
            hot.Lump(Vector3.zero, new Vector3(0.95f, 0.8f, 0.6f) * size, Quaternion.identity, 0.16f, 10, 6);
            const int n = 15;
            for (int i = 0; i < n; i++)
            {
                float y = 1f - (i + 0.5f) * 2f / n, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f, h = Forms.Hash(i, seed);
                Vector3 d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * 0.5f).normalized;
                float s = size * (0.3f + 0.28f * h);
                hot.Lump(d * size * (0.7f + 0.35f * h), Vector3.one * s, Quaternion.Euler(a * 50f, a * 90f, 0f), 0.14f, 8, 5);
                if (i % 2 == 0) soot.Lump(d * size * (1.05f + 0.4f * h) + Vector3.forward * 0.1f, Vector3.one * s * 0.85f, Quaternion.Euler(a * 20f, a * 60f, 0f), 0.19f, 7, 5);
                Vector3 f = (d + new Vector3(0.3f * (h - 0.5f), 0f, 0f)).normalized;
                sparks.Tube(new[] { f * size * (1.2f + 0.5f * h), f * size * (1.45f + 0.7f * h), f * size * (1.9f + 0.9f * h) }, new[] { 0f, size * 0.022f, 0f }, 4);
            }
            Forms.Put(on, "Fire", hot, Skins.Of(Surface.Molten, new Color(0.55f, 0.2f, 0.07f), size * 1.5f, 0.55f, new Color(1f, 0.5f, 0.12f) * 1.7f));
            Forms.Put(on, "Soot", soot, Skins.Of(Surface.Rock, new Color(0.13f, 0.1f, 0.1f), size * 1.8f, 0f));
            Forms.Put(on, "Splinters", sparks, Look.Glow(new Color(1f, 0.6f, 0.2f), 1.6f));
        }

        /// <summary>The soft part of the same fire, on a node kept square to the camera. It adds light, so nothing hides it far off:
        /// grow it from nothing as it comes near.</summary>
        public static void Glare(Transform on, float size)
        {
            if (orange == null)
            {
                orange = Look.Cloud(new Color(1f, 0.36f, 0.08f, 0.5f), true);
                gold = Look.Cloud(new Color(1f, 0.7f, 0.3f, 0.5f), true);
                smoke = Look.Cloud(new Color(0.12f, 0.09f, 0.08f, 0.55f), false);
            }
            MeshKit.Child(on, "Smoke", Look.CloudCard(1), smoke, new Vector3(size * 0.6f, size * 0.7f, size), new Vector3(0f, 0f, 40f), size * 2.1f);
            MeshKit.Child(on, "Glare", Look.CloudCard(0), orange, new Vector3(0f, 0f, -size * 0.4f), Vector3.zero, size * 2f);
            MeshKit.Child(on, "Glare", Look.CloudCard(2), orange, new Vector3(-size * 0.4f, size * 0.3f, -size * 0.6f), new Vector3(0f, 0f, 130f), size * 1.5f);
            MeshKit.Child(on, "Heart", Look.CloudCard(3), gold, new Vector3(0f, 0f, -size * 0.9f), new Vector3(0f, 0f, 70f), size * 1.1f);
        }

        /// <summary>Plates blown off her, hung on their way out: each one torn to its own shape.</summary>
        public static void Plates(Transform on, float near, float far, int count, int seed)
        {
            Sculpt steel = new Sculpt(), burnt = new Sculpt();
            for (int i = 0; i < count; i++)
            {
                float y = 1f - (i + 0.5f) * 2f / count, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f, h = Forms.Hash(i, seed), s = 0.35f + 0.65f * Forms.Hash(i, seed + 1);
                Vector3 at = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * 0.6f) * Mathf.Lerp(near, far, h);
                Quaternion q = Quaternion.Euler(h * 360f, a * 97f, h * 800f);
                Vector3 P(float x, float z, float k) => at + q * new Vector3(x * s, k * s, z * s);
                Sculpt on2 = i % 3 == 0 ? burnt : steel;
                on2.Sheet(P(-0.7f, -0.4f, 0f), P(0.55f, -0.5f, 0.12f), P(0.8f, 0.35f, 0f), P(-0.35f, 0.55f, 0.1f)).Sheet(P(0.55f, -0.5f, 0.12f), P(1.05f, -0.1f, 0.3f), P(0.8f, 0.35f, 0f), P(0.8f, 0.35f, 0f));
                if (i % 2 == 0) on2.Beam(P(-0.6f, 0f, -0.06f), P(0.95f, -0.05f, 0f), 0.1f * s).Beam(P(0f, -0.45f, -0.06f), P(0.1f, 0.65f, -0.02f), 0.08f * s);
            }
            Forms.Put(on, "Plates", steel, Skins.Of(Surface.Plate, Steel, 1.6f, 0.07f));
            Forms.Put(on, "Burnt", burnt, Skins.Of(Surface.Rock, new Color(0.2f, 0.12f, 0.09f), 1.4f, 0.05f));
        }
    }

    /// <summary>Stage 91's moment: a warship alongside, broken in two with the fire standing between the halves, and in her lit
    /// bridge a man reaching for a switch. It all moves about as much as a clock hand, with two of her fighters hung in the same
    /// blast, until it is behind you and time lets go of it.</summary>
    public sealed class StoppedShip : SlowSight
    {
        const float In = 2.4f, Hang_ = 6.4f;
        Transform nose, tail, fire, glare, bits, arm;
        bool gone;

        public static StoppedShip Hang(Transform parent) => New<StoppedShip>(parent, "Stopped Ship", In + Hang_ + 1.5f);

        protected override void Build()
        {
            // Built bow to +z like every ship here, then turned to come at you.
            Transform all = Node(transform, Vector3.zero, new Vector3(0f, 180f, 0f));
            nose = Node(all, Vector3.zero);
            tail = Node(all, Vector3.zero);
            fire = Node(all, Vector3.zero);
            bits = Node(all, Vector3.zero);
            Hulks.Halves(nose, tail, false, 17f, 1.9f, 5);
            Hulks.Fire(fire, 2f, 3);
            Hulks.Plates(bits, 3f, 5.6f, 30, 8);
            // The bridge, glazed on three sides: consoles lit behind him, his back to none of it yet.
            Material frame = Skins.Of(Surface.Plate, new Color(0.24f, 0.25f, 0.3f), 1.2f, 0.06f), man = Look.Lit(new Color(0.05f, 0.05f, 0.07f));
            Transform room = Node(nose, new Vector3(0f, 2.05f, 2.9f));
            var walls = new Sculpt().Box(new Vector3(0f, 0f, 0f), new Vector3(2.3f, 0.22f, 2f)).Box(new Vector3(0f, 1.6f, -0.1f), new Vector3(2.4f, 0.2f, 2.1f)).Box(new Vector3(0f, 0.8f, -1f), new Vector3(2.3f, 1.6f, 0.2f)).Box(new Vector3(0f, 0.32f, 0.85f), new Vector3(1.9f, 0.5f, 0.35f));
            for (int s = -1; s <= 1; s += 2) walls.Beam(new Vector3(1.1f * s, 0.05f, 0.95f), new Vector3(1.1f * s, 1.55f, 0.75f), 0.11f).Beam(new Vector3(0.4f * s, 0.05f, 1f), new Vector3(0.4f * s, 1.55f, 0.8f), 0.06f);
            Forms.Put(room, "Bridge", walls, frame);
            var panel = new Sculpt().Box(new Vector3(0f, 0.85f, -0.86f), new Vector3(2.1f, 1.2f, 0.05f)).Box(new Vector3(0f, 0.6f, 0.86f), new Vector3(1.6f, 0.05f, 0.25f));
            Forms.Put(room, "Consoles", panel, Look.Glow(new Color(0.95f, 0.62f, 0.26f), 0.75f));
            Forms.Put(room, "Alarm", new Sculpt().Box(new Vector3(-0.62f, 1.36f, -0.8f), new Vector3(0.24f, 0.14f, 0.06f)).Box(new Vector3(0.78f, 0.67f, 0.8f), new Vector3(0.13f, 0.08f, 0.13f)), Look.Glow(new Color(1f, 0.1f, 0.06f), 2.4f));
            Forms.Put(room, "Man", new Sculpt().Lump(new Vector3(0f, 0.62f, 0.05f), new Vector3(0.3f, 0.42f, 0.2f), Quaternion.identity, 0.05f, 8, 5).Lump(new Vector3(0f, 1.17f, 0.08f), new Vector3(0.17f, 0.2f, 0.18f), Quaternion.identity, 0.03f, 8, 5).Tube(new[] { new Vector3(-0.27f, 0.88f, 0.05f), new Vector3(-0.42f, 0.6f, 0.2f), new Vector3(-0.3f, 0.5f, 0.55f) }, new[] { 0.1f, 0.08f, 0.05f }, 5), man);
            arm = Node(room, new Vector3(0.27f, 0.9f, 0.05f));
            Forms.Put(arm, "Arm", new Sculpt().Tube(new[] { Vector3.zero, new Vector3(0.22f, -0.05f, 0.24f), new Vector3(0.42f, 0f, 0.55f) }, new[] { 0.1f, 0.08f, 0.045f }, 5), man);
            // Two of her fighters, caught going past.
            for (int i = 0; i < 2; i++)
            {
                Transform f = Node(all, i == 0 ? new Vector3(-5f, 4.6f, 2.5f) : new Vector3(3.5f, -4.4f, -3f), i == 0 ? new Vector3(12f, 28f, -34f) : new Vector3(-16f, -22f, 58f));
                if (Fleet.Make(f, i == 0 ? "StarSparrow" : "HyperFalcon", 2 + i, Livery.Blue, 4.2f) == null)
                    MeshKit.Child(f, "Fighter", MeshKit.Ship(), Skins.Of(Surface.Plate, new Color(0.3f, 0.34f, 0.45f), 0.9f, 0.08f), Vector3.zero, new Vector3(90f, 0f, 0f), 1.2f);
            }
            glare = Node(transform, Vector3.zero);
            Hulks.Glare(glare, 2.1f);
            transform.localRotation = Quaternion.Euler(-4f, 52f, -6f);
        }

        protected override void Show(float dt)
        {
            float z = Visit(Age, In, Hang_, 9f, 0.35f), t = Mathf.Clamp01((Age - In) / Hang_);
            Vector3 bend = Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, z)) : Vector3.zero;
            transform.localPosition = new Vector3(18.5f + bend.x, 1.5f + bend.y, z);
            arm.localRotation = Quaternion.Euler(Mathf.Lerp(-34f, 14f, t), Mathf.Lerp(-30f, 6f, t), 0f);        // eight seconds from his side to the switch
            float boom = Mathf.Max(0f, Age - In - Hang_ - 0.1f);
            glare.rotation = Quaternion.identity;
            glare.localScale = Vector3.one * (Mathf.Clamp01((110f - z) / 45f) * (0.9f + 0.1f * t));
            fire.localScale = Vector3.one * (0.9f + 0.12f * t);
            bits.localScale = Vector3.one * (0.96f + 0.1f * t);
            nose.localPosition = new Vector3(0f, 0f, 1.5f + 0.25f * t);
            tail.localPosition = new Vector3(0f, 0f, -1.5f - 0.25f * t);
            nose.localRotation = Quaternion.Euler(-3f - 2f * t, 0f, 0f);
            tail.localRotation = Quaternion.Euler(6f + 2f * t, 0f, 5f);
            if (boom <= 0f || gone) return;
            gone = true;
            glare.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.8f);
            for (int i = 0; i < 3; i++) Vfx.I.Fireball(transform.position + new Vector3(2f * i, Random.Range(-1.5f, 1.5f), 3f * i), 1.6f + 0.5f * i, new Color(1f, 0.5f, 0.1f));
            Breakup.I.Wreck(transform, transform.position, new Vector3(3f, 0f, -16f), 1.5f, 1.5f, 0.35f, 70);
            Juice.I.Shake(0.35f);
        }
    }

    /// <summary>
    /// Stage 92's shelves. The solid one is an <see cref="Obstacle"/> whose place swaps with this, its memory: the same
    /// shelf in thin blue lines with no edges, which is not there and never kills.
    /// </summary>
    public sealed class Remembered : Hazard
    {
        const float Settle = 1.2f, Swap = 0.42f;
        float left, speed, away;
        bool swapped;
        Transform model;

        /// <summary>Is the real one, with so long to go, standing in its other place?</summary>
        static bool Elsewhere(float t) => t > Settle && (Mathf.FloorToInt((t - Settle) / Swap) & 1) == 0;

        /// <summary>Shelves of rock, angle and half-width in degrees for each, that keep swapping with their memory, away radians
        /// round. Adds the memory to the game itself and hands back the solid one.</summary>
        public static Obstacle Shelf(Game g, ObstacleLook rock, float speed, float away, float[] angleHalf)
        {
            var go = new GameObject("Remembered Shelf");
            go.transform.SetParent(g.HazardRoot, false);
            Remembered m = go.AddComponent<Remembered>();
            m.speed = speed; m.away = away; m.left = SpawnZ / speed;
            m.model = new GameObject("Model").transform;
            m.model.SetParent(go.transform, false);
            Obstacle o = Obstacle.Create(g.HazardRoot, "Shelf", rock, speed, 0.24f, 350);
            for (int i = 0; i + 1 < angleHalf.Length; i += 2)
            {
                float a = angleHalf[i], half = angleHalf[i + 1] * Mathf.Deg2Rad;
                o.Slice(a, half, t => new Obstacle.Pose { Turn = Elsewhere(t) ? away : 0f, Warn = Mathf.Clamp01(Settle + 0.2f - t) });
                for (int k = 0; k < 9; k++)
                {
                    float r = 0.3f + 0.125f * k, h = half * (0.9f + 0.08f * Mathf.Sin(k * 2.1f));
                    MeshKit.Child(m.model, "Line", MeshKit.Arc(r - 0.009f, r + 0.009f, a - h, h * 2f, Mathf.Max(4, Mathf.CeilToInt(h * 9f)), 0.02f), Look.Glow(new Color(0.12f, 0.42f, 0.7f), 0.8f), Vector3.zero, Vector3.zero);
                }
            }
            g.AddHazard(m);
            m.Draw();
            return o;
        }

        void Draw()
        {
            float z = speed * left;
            bool now = Elsewhere(left);
            if (now != swapped && z < 95f) AudioHub.I.Play(Sfx.Flick, now ? 0.18f : 0.3f, now ? 1.3f : 0.9f);
            swapped = now;
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            model.localRotation = Quaternion.Euler(0f, 0f, (now ? 0f : away) * Mathf.Rad2Deg);
            bool thin = left < Settle && Mathf.Repeat(left * 9f, 1f) < 0.35f;       // it goes as you reach it
            if (model.gameObject.activeSelf == thin) model.gameObject.SetActive(!thin);
        }

        public override void Tick(float dt, Game game)
        {
            left -= dt;
            Draw();
            if (speed * left < -3f) Remove();
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        void OnDestroy() => Hulks.Release(gameObject);
    }

    /// <summary>The Kestrel in blue light, with her pilot, for stage 92's moment and its boss. Nose up +Y, canopy at -Z, as the
    /// ship's own model is; about three units long.</summary>
    static class LightKestrel
    {
        public static readonly Color Bright = new Color(0.4f, 0.85f, 1f), Pilot = new Color(1f, 0.9f, 0.62f);
        // The outlines of the fighter's plates: x, y and height above the middle, leading edge out and trailing edge back.
        static readonly Vector3[] Wing = { new Vector3(0.22f, 0.42f, 0f), new Vector3(0.62f, 0.3f, 0f), new Vector3(1.02f, 0.5f, 0.02f), new Vector3(1.34f, 0.78f, 0.05f), new Vector3(1.34f, 0.34f, 0.05f), new Vector3(1.02f, -0.06f, 0.02f), new Vector3(0.62f, -0.52f, 0f), new Vector3(0.22f, -0.78f, 0f) };
        static readonly Vector3[] Canard = { new Vector3(0.12f, 1.12f, 0f), new Vector3(0.3f, 1.02f, 0.02f), new Vector3(0.52f, 0.8f, 0.05f), new Vector3(0.52f, 0.66f, 0.05f), new Vector3(0.3f, 0.76f, 0.02f), new Vector3(0.12f, 0.8f, 0f) };
        static readonly Vector3[] Fin = { new Vector3(0.36f, -0.42f, 0.13f), new Vector3(0.5f, -0.7f, 0.39f), new Vector3(0.62f, -1f, 0.62f), new Vector3(0.62f, -1.28f, 0.62f), new Vector3(0.36f, -1.05f, 0.13f) };
        static readonly Vector3[] Back = { new Vector3(0f, 1.95f, 0.02f), new Vector3(0f, 0.95f, 0.15f), new Vector3(0f, 0.42f, 0.35f), new Vector3(0f, -0.3f, 0.29f), new Vector3(0f, -1f, 0.22f) };
        static readonly Vector3[] Side = { new Vector3(0.02f, 1.95f, 0f), new Vector3(0.09f, 1.45f, 0f), new Vector3(0.16f, 0.95f, 0f), new Vector3(0.22f, 0.42f, 0f) };

        /// <summary>Her edges only, in light: what is left where she has been.</summary>
        public static Transform Lines(Transform on, float glow, float wide)
        {
            var s = new Sculpt();
            void Run(Vector3[] p, float side, float w) { for (int i = 0; i + 1 < p.Length; i++) s.Beam(new Vector3(p[i].x * side, p[i].y, -p[i].z - 0.015f), new Vector3(p[i + 1].x * side, p[i + 1].y, -p[i + 1].z - 0.015f), w); }
            for (int k = -1; k <= 1; k += 2) { Run(Wing, k, wide); Run(Canard, k, wide * 0.8f); Run(Fin, k, wide * 0.8f); Run(Side, k, wide * 0.8f); }
            Run(Back, 1f, wide * 0.7f);
            return Forms.Put(on, "Edges", s, Look.Glow(Bright, glow));
        }

        /// <summary>Builds her on a node and hands back her pilot's arm, held down until it is turned up; tile is how many metres
        /// one repeat of the plating covers, plumes the fire from her two engines.</summary>
        public static Transform Build(Transform on, float tile, out MeshRenderer hull, out Transform[] plumes)
        {
            hull = MeshKit.Child(on, "Hull", MeshKit.Ship(), Skins.Of(Surface.Plate, new Color(0.03f, 0.09f, 0.26f), tile, 0.22f, new Color(0.25f, 0.7f, 1f) * 1.6f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            Lines(on, 1.5f, 0.018f);
            plumes = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float x = (i * 2 - 1) * 0.33f;
                plumes[i] = new GameObject("Plume").transform;
                plumes[i].SetParent(on, false);
                plumes[i].localPosition = new Vector3(x, -1.2f, -0.01f);
                Transform fire = Blaze.Rush(plumes[i], new Color(0.16f, 0.5f, 1f));
                fire.localRotation = Quaternion.Euler(90f, 0f, 0f);
                fire.localScale = new Vector3(0.17f, 0.17f, 1.15f);
                MeshKit.Child(on, "Gun", MeshKit.Octa(0.05f, 0.16f, 0.05f), Look.Glow(Bright, 1.8f), new Vector3((i * 2 - 1) * 0.62f, 1.22f, -0.05f), Vector3.zero);
            }
            // The canopy's frame, and who is in it: a helmet and shoulders in warmer light than all the rest.
            var frame = new Sculpt();
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 P(int j) { float a = j * Mathf.PI / 8f; return new Vector3(Mathf.Cos(a) * (0.19f - 0.03f * Mathf.Abs(k - 1)), 0.5f - 0.24f * k, -0.2f - Mathf.Sin(a) * (0.27f - 0.05f * Mathf.Abs(k - 1))); }
                    frame.Beam(P(i), P(i + 1), 0.014f);
                }
            Forms.Put(on, "Canopy", frame, Look.Glow(Bright, 1.1f));
            Material light = Look.Glow(Pilot, 1.2f);
            Forms.Put(on, "Pilot", new Sculpt().Lump(new Vector3(0f, 0.29f, -0.42f), new Vector3(0.058f, 0.062f, 0.058f), Quaternion.identity, 0.02f, 9, 6).Lump(new Vector3(0f, 0.17f, -0.35f), new Vector3(0.115f, 0.075f, 0.05f), Quaternion.identity, 0.03f, 9, 5), light);
            Transform arm = new GameObject("Arm").transform;
            arm.SetParent(on, false);
            arm.localPosition = new Vector3(0.1f, 0.17f, -0.38f);
            Forms.Put(arm, "Hand", new Sculpt().Tube(new[] { Vector3.zero, new Vector3(0.035f, -0.08f, -0.03f), new Vector3(0.02f, -0.17f, -0.05f) }, new[] { 0.026f, 0.022f, 0.018f }, 5).Box(new Vector3(0.02f, -0.2f, -0.055f), new Vector3(0.045f, 0.06f, 0.02f)), light);
            return arm;
        }
    }

    /// <summary>Stage 92's moment: she comes round the bend toward you, level and fast, holds off your bow long enough to be known,
    /// and goes by up the middle, on her first day out.</summary>
    public sealed class Oncoming : SlowSight
    {
        const int Steps = 13;
        Transform ship;
        Transform[] wake, plumes;

        public static Oncoming Fly(Transform parent) => New<Oncoming>(parent, "Earlier Kestrel", 9f);

        protected override void Build()
        {
            ship = Node(transform, Vector3.zero);
            ship.localScale = Vector3.one * 2.6f;
            LightKestrel.Build(ship, 0.9f, out _, out plumes);
            wake = new Transform[Steps * 2];
            for (int i = 0; i < wake.Length; i++) wake[i] = Put(transform, MeshKit.Octa(1f, 1f, 1f), Look.Glow(LightKestrel.Bright, 1.1f), Vector3.zero, Vector3.zero);
        }

        static float Depth(float t) => t < 3.4f ? Mathf.Lerp(165f, 12f, Tunnel.EaseOut(t / 3.4f)) : t < 6.4f ? 12f - (t - 3.4f) * 1.1f : 8.7f - 30f * (t - 6.4f) * (t - 6.4f);

        static Vector3 At(float t)
        {
            float z = Depth(t), far = Mathf.Clamp01((z - 9f) / 90f);
            Vector3 bend = Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, z)) : Vector3.zero;
            // Wide round the bend, then on to the middle and steady.
            return new Vector3(bend.x + 34f * far * (1f - far) * 4f * 0.6f + Mathf.Sin(t * 0.9f) * 0.7f, bend.y + 9f * far + Mathf.Sin(t * 1.1f) * 0.4f, z);
        }

        protected override void Show(float dt)
        {
            Vector3 at = At(Age), ahead = At(Age + 0.12f) - at;
            transform.localPosition = Vector3.zero;
            ship.localPosition = at;
            float bank = Mathf.Clamp(-ahead.x * 26f, -62f, 62f);
            // Nose toward you, canopy up.
            ship.localRotation = Quaternion.Euler(0f, 0f, bank) * Quaternion.LookRotation(Vector3.down, Vector3.back) * Quaternion.Euler(24f * Mathf.Clamp01((Age - 2.6f) * 1.2f), 0f, 0f);
            for (int i = 0; i < 2; i++) plumes[i].localScale = new Vector3(1f, 0.8f + 0.4f * Mathf.PerlinNoise(Age * 9f, i), 1f);
            // Two threads off the wing tips, thinning to nothing.
            for (int i = 0; i < wake.Length; i++)
            {
                int k = i / 2;
                Vector3 off = Quaternion.Euler(0f, 0f, bank) * new Vector3((i % 2 * 2 - 1) * 3.4f, 0f, 0f);
                Vector3 p = At(Age - k * 0.05f) + off + Vector3.forward * k * 0.9f, q = At(Age - (k + 1) * 0.05f) + off + Vector3.forward * (k + 1) * 0.9f, d = q - p;
                float thin = 0.055f * (1f - (k + 0.5f) / Steps);
                wake[i].localPosition = (p + q) * 0.5f;
                if (d.sqrMagnitude > 0.0001f) wake[i].localRotation = Quaternion.LookRotation(d);
                wake[i].localScale = new Vector3(thin, thin, d.magnitude * 0.62f);
            }
        }
    }

    /// <summary>Stage 95's moment: a length of the bridge that is really there, and on it two watch posts, facing the machine:
    /// observation rigs with the harness hanging open and the standby lamps still lit. Nobody ever came to relieve them. It goes by below.</summary>
    public sealed class WatchPosts : SlowSight
    {
        const float In = 3f, Hold = 6f;
        Transform star, hole;
        Material[] glow;

        public static WatchPosts Stand(Transform parent) => New<WatchPosts>(parent, "Watch Posts", In + Hold + 1.6f);

        protected override void Build()
        {
            Material plate = Skins.Of(Surface.Plate, new Color(0.13f, 0.14f, 0.19f), 2.4f, 0.06f, new Color(0.5f, 0.7f, 1f) * 0.6f), pale = Skins.Of(Surface.Plate, new Color(0.17f, 0.18f, 0.23f), 1.6f, 0.06f), dark = Look.Lit(new Color(0.06f, 0.065f, 0.09f));
            Transform deck = Node(transform, new Vector3(0f, 0.4f, 0f), new Vector3(-15f, 0f, 0f));
            // Heavy deck, a parapet either side with a gap shot out of one, lamps along it, and torn structure hanging under.
            Sculpt floor = new Sculpt(), wall = new Sculpt(), under = new Sculpt(), lamps = new Sculpt();
            for (int i = 0; i < 5; i++) floor.Box(new Vector3(0f, -2.75f, -5f + i * 2.5f), new Vector3(12f, 0.55f, 2.36f));
            floor.Box(new Vector3(0f, -2.42f, 0f), new Vector3(1.1f, 0.14f, 12f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (s < 0 && i == 1) continue;
                    wall.Box(new Vector3(5.75f * s, -1.85f, -5.2f + i * 2.08f), new Vector3(0.5f, 1.3f, 1.9f)).Box(new Vector3(5.6f * s, -1.1f, -5.2f + i * 2.08f), new Vector3(0.9f, 0.22f, 1.5f));
                    if (i % 2 == 0) lamps.Box(new Vector3(5.46f * s, -2.1f, -5.2f + i * 2.08f), new Vector3(0.06f, 0.12f, 1.2f));
                }
                under.Beam(new Vector3(4.6f * s, -3.2f, -5.6f), new Vector3(4.6f * s, -3.2f, 5.8f), 0.7f);
                for (int i = 0; i < 5; i++) under.Beam(new Vector3(4.6f * s, -3.2f, -5f + i * 2.4f), new Vector3(0f, -5.2f, -3.8f + i * 2.4f), 0.28f);
            }
            under.Beam(new Vector3(0f, -5.2f, -5.4f), new Vector3(0f, -5.2f, 6f), 0.5f);
            for (int i = 0; i < 9; i++)
            {
                float x = (i - 4) * 1.25f, len = 1.5f + 2.6f * Forms.Hash(i, 2);
                under.Tube(new[] { new Vector3(x, -3f, -5.9f), new Vector3(x + 0.2f, -3f - len * 0.5f, -6.1f), new Vector3(x + 0.5f * (Forms.Hash(i, 3) - 0.5f), -3f - len, -5.8f) }, new[] { 0.1f, 0.08f, 0f }, 5);
            }
            Forms.Put(deck, "Deck", floor, plate);
            Forms.Put(deck, "Parapet", wall, pale);
            Forms.Put(deck, "Under", under, plate);
            Forms.Put(deck, "Lamps", lamps, Look.Glow(new Color(0.7f, 0.82f, 1f), 1.2f));
            for (int s = -1; s <= 1; s += 2) Post(deck, new Vector3(2.3f * s, -2.45f, 0.6f), -9f * s, plate, pale, dark);
            // What they watched: a hole in the light, and the light behind it. It comes up out of the deep with the bridge.
            hole = Put(transform, MeshKit.Ico(1f, 3), Look.Lit(Color.black), Vector3.zero, Vector3.one * 5.2f);
            star = Node(transform, Vector3.zero);
            glow = new[] { Look.Halo(new Color(1f, 0.93f, 0.7f), 0f), Look.Halo(new Color(1f, 0.6f, 0.24f), 0f), Look.Halo(new Color(0.5f, 0.6f, 1f), 0f) };
            float[] size = { 21f, 38f, 78f };
            for (int i = 0; i < 3; i++) MeshKit.Child(star, "Light", Look.HaloCard, glow[i], new Vector3(0f, 0f, i), Vector3.zero, size[i]);
        }

        /// <summary>One post: a turntable, a tall split shell at the watcher's back, two long glasses still trained ahead, and between
        /// them an empty harness.</summary>
        static void Post(Transform deck, Vector3 at, float turn, Material plate, Material pale, Material dark)
        {
            Transform c = Node(deck, at, new Vector3(0f, turn, 0f));
            c.localScale = Vector3.one * 1.3f;
            Sculpt ring = new Sculpt(), shell = new Sculpt(), rig = new Sculpt(), glass = new Sculpt(), lamp = new Sculpt(), lens = new Sculpt();
            ring.Lathe(new[] { new Vector2(0f, 0.42f), new Vector2(1.25f, 0.4f), new Vector2(1.5f, 0.12f), new Vector2(1.65f, 0f) }, 12, Vector3.zero, Quaternion.identity);
            for (int s = -1; s <= 1; s += 2)
            {
                // The shell stands open down the middle: you can see right through, and there is no one there.
                for (int k = 0; k < 3; k++)
                {
                    float y = 0.7f + 1.25f * k, w = 1.35f - 0.18f * k, lean = 0.1f * k * k;
                    shell.Sheet(new Vector3(s * 0.62f, y - 0.6f, -1.1f + lean), new Vector3(s * w, y - 0.6f, -0.35f + lean), new Vector3(s * (w - 0.12f), y + 0.62f, -0.3f + lean + 0.14f), new Vector3(s * 0.58f, y + 0.62f, -1f + lean + 0.14f));
                    shell.Beam(new Vector3(s * 0.62f, y - 0.6f, -1.1f + lean), new Vector3(s * 0.58f, y + 0.62f, -0.96f + lean), 0.14f);
                }
                shell.Tube(new[] { new Vector3(s * 0.6f, 3.7f, -0.6f), new Vector3(s * 0.75f, 4.4f, -0.35f), new Vector3(s * 0.55f, 5.1f, 0.2f) }, new[] { 0.16f, 0.11f, 0f }, 5);
                glass.Tube(new[] { new Vector3(s * 0.85f, 2.5f, -0.2f), new Vector3(s * 0.85f, 2.56f, 0.5f), new Vector3(s * 0.8f, 2.72f, 2.6f), new Vector3(s * 0.8f, 2.76f, 3.1f) }, new[] { 0.2f, 0.26f, 0.17f, 0.27f }, 8);
                glass.Beam(new Vector3(s * 0.95f, 0.4f, 0.3f), new Vector3(s * 0.85f, 2.4f, 0.5f), 0.2f);
                // The harness: two clamps swung open and the straps hanging straight down.
                rig.Tube(new[] { new Vector3(s * 0.2f, 2.35f, -0.75f), new Vector3(s * 0.62f, 2.2f, -0.5f), new Vector3(s * 0.7f, 2.05f, 0f), new Vector3(s * 0.5f, 1.95f, 0.25f) }, new[] { 0.09f, 0.1f, 0.08f, 0.03f }, 5);
                rig.Tube(new[] { new Vector3(s * 0.3f, 1.95f, -0.6f), new Vector3(s * 0.34f, 1.3f, -0.5f), new Vector3(s * 0.31f, 0.75f, -0.52f) }, new[] { 0.05f, 0.05f, 0.03f }, 4);
                lamp.Box(new Vector3(s * 0.62f, 3.4f, -1f), new Vector3(0.2f, 0.2f, 0.16f)).Box(new Vector3(s * 0.45f, 0.5f, -1f), new Vector3(0.7f, 0.09f, 0.12f)).Box(new Vector3(s * 0.75f, 1.75f, -0.92f), new Vector3(0.06f, 1.5f, 0.06f), Quaternion.Euler(0f, 0f, s * 4f));
                lens.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.2f, 0f) }, 8, new Vector3(s * 0.85f, 2.5f, -0.22f), Quaternion.Euler(90f, 0f, 0f));
            }
            rig.Beam(new Vector3(0f, 0.4f, -0.75f), new Vector3(0f, 2.9f, -0.75f), 0.16f).Lump(new Vector3(0f, 2.75f, -0.6f), new Vector3(0.26f, 0.2f, 0.12f), Quaternion.identity, 0.05f, 7, 4);
            Forms.Put(c, "Turntable", ring, plate);
            Forms.Put(c, "Shell", shell, pale);
            Forms.Put(c, "Glasses", glass, plate);
            Forms.Put(c, "Harness", rig, dark);
            Forms.Put(c, "Standby", lamp, Look.Glow(new Color(1f, 0.55f, 0.14f), 2f));
            Forms.Put(c, "Lens", lens, Look.Glow(new Color(0.6f, 0.8f, 1f), 0.8f));
        }

        protected override void Show(float dt)
        {
            float z = Visit(Age, In, Hold, 7f, 0.5f), leaving = Mathf.Max(0f, Age - In - Hold);
            Vector3 bend = Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, z)) : Vector3.zero;
            transform.localPosition = new Vector3(bend.x, bend.y - 0.6f - 22f * leaving * leaving, z);
            float up = Tunnel.EaseInOut((Age - 1.2f) / 2.4f) * (1f - Tunnel.EaseInOut(leaving / 1.3f)), breath = 1f + 0.05f * Mathf.Sin(Age * 1.3f);
            float far = Mathf.Lerp(170f, 62f, Tunnel.EaseOut(Age / 2.8f)) + 110f * Tunnel.EaseInOut(leaving / 1.5f);
            hole.position = new Vector3(bend.x, 3.4f, far);
            star.position = new Vector3(bend.x, 3.4f, far + 7f);
            glow[0].SetColor("_BaseColor", new Color(1f, 0.93f, 0.7f, 1f) * (2.2f * up));
            glow[1].SetColor("_BaseColor", new Color(1f, 0.6f, 0.24f, 1f) * (0.8f * up * breath));
            glow[2].SetColor("_BaseColor", new Color(0.4f, 0.5f, 1f, 1f) * (0.35f * up));
        }
    }
}
