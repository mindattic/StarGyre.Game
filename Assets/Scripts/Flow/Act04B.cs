using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 36 to 40, the second half of act 4, THE DREAMING (RSG-T120, RSG-T131, RSG-T170). Everything about
    /// them is wired from here, bosses included, so building one edits no shared file. Each is built round one thing the
    /// nebula does with sound or light: an echo, baited threads, a repeated signal, stolen voices.
    /// </summary>
    public static class Act04B
    {
        const float Six = -Mathf.PI * 0.5f, Nine = Mathf.PI, Twelve = Mathf.PI * 0.5f, Three = 0f;

        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 36: return ResonanceCut();
                case 37: return LumenFalls();
                // 38  DEEP HOLLOW, boss THE OVERSEER (the stage is in Levels; a case here would replace it)
                case 39: return Pipes();
                case 40: return Lull();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Resonator>(36, "a hum that shakes all the ring but four still places");
            BossCatalog.Add<Weaver>(37, "a web tied knot by knot, then drawn tight through the ring");
            BossCatalog.Add<Overseer>(38, "two cracks run round the gallery from each blow, and the roof falls where they meet");
            BossCatalog.Add<Howler>(39, "twelve barrels firing solid air round the ring in sequence");
            BossCatalog.Add<Mimic>(40, "a voice that says which way to go, and sometimes lies");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);

        // ---------------------------------------------------------------- 36

        static LevelDef ResonanceCut()
        {
            LevelDef l = StageKit.Open(36);
            l.Theme.Background = new Color(0.085f, 0.04f, 0.13f);
            l.Theme.Fog = new Color(0.22f, 0.11f, 0.34f);
            l.Theme.Rock = new Color(0.31f, 0.22f, 0.37f);
            l.Theme.FogEnd = 175f;
            ObstacleLook steel = ObstacleLook.Of(36), stone = ObstacleLook.Of(36, Skin.Stone);
            steel.Body *= 0.6f; stone.Body *= 0.62f;        // textured, they come out twice as bright as flat ones
            Hazard Say(Game g, float seconds, float every, float delay) => Echo.Create(g.HazardRoot, seconds, every, delay, stone);

            l.Add(new WaveStep(new WaveSpec { Pattern = "555555555555", Also = "WallCrawler", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.3f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Echoes break the wall - rock falls where you were", 2.2f));
            l.Add(Do(0.1f, g => Say(g, 6.5f, 0.95f, 3f)));
            // The same, with something to shoot: each place you stop to aim is a place to leave.
            l.Add(new TogetherStep(
                Do(0.6f, g => Say(g, 12f, 0.8f, 3f)),
                new WaveStep(new WaveSpec { Pattern = "5W5W5W5W5W5W", Also = "BomberWing", Streams = 3, SpinTurns = -1.4f, FormationSpin = 0.35f, DiveEvery = 2.1f, FireEvery = 2.6f, ShotSpeed = 16f, TimeLimit = 16f })));
            // Gates send you back across your own trail.
            l.Add(new BannerStep("", "Don't cross your own track", 1.6f));
            l.Add(new TogetherStep(
                Do(0.1f, g => Say(g, 8f, 0.7f, 2.8f)),
                new HazardStep()
                    .Add(0.4f, g => Obstacles.Gate(g.HazardRoot, stone, 32f, g.Player.Angle + 1.9f, 46f))
                    .Add(2.6f, g => Obstacles.Gate(g.HazardRoot, stone, 32f, g.Player.Angle - 2.1f, 44f))
                    .Add(2.6f, g => Obstacles.Gate(g.HazardRoot, stone, 32f, g.Player.Angle + 2.3f, 44f, 0.3f))));
            // The moment: a call goes down the canyon, and something built into it answers.
            l.Add(new BannerStep("", "The canyon is answering", 1.8f));
            l.Add(CanyonSpeaks(steel, stone));
            // What the echoes have shaken down lies across the canyon (RSG-T309).
            l.Add(new BannerStep("", "It shook the wall down ahead - dig through", 1.8f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Digs.Fall(g, 33f, Digs.Ways(Digs.Weak(g.Player.Angle + 1.6f)), Digs.Crystals(g.Player.Angle - 0.9f)))
                .Add(3.2f, g => Digs.Fall(g, 33f, null, Digs.Capsule(g.Player.Angle + 1f), Digs.Crystals(g.Player.Angle - 1.4f))));
            StageKit.Breather(l, "Echoes fading - free points", 1.8f);
            l.Add(new BannerStep("", "The whole wall is coming down", 1.6f));
            l.Add(new TogetherStep(
                Do(0.1f, g => Say(g, 11f, 0.52f, 2.4f)),
                new HazardStep()
                    .Add(1.2f, g => Obstacles.Block(g.HazardRoot, stone, 34f, g.Player.Angle, 85f))
                    .Add(3f, g => Obstacles.Span(g.HazardRoot, steel, 34f, g.Player.Angle + Twelve, -0.72f, 0.12f))
                    .Add(2.4f, g => Obstacles.Block(g.HazardRoot, stone, 35f, g.Player.Angle + 0.4f, 85f))
                    .Add(3f, g => Obstacles.Crossed(g.HazardRoot, steel, 35f, g.Player.Angle, 0.9f, 0.06f, 0.35f))));
            l.Add(new TogetherStep(
                Do(1.5f, g => Say(g, 12f, 0.8f, 2.6f)),
                new WaveStep(new WaveSpec { Pattern = "6W556W556W556W55", Also = "Lancer Lancer ShieldBearer", Streams = 4, SpinTurns = 1.7f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 1.7f, FireEvery = 2.1f, ShotSpeed = 17.5f, TimeLimit = 20f })));
            StageKit.BossFight(l, 36, "Weapon resonance ahead - find the still points");
            return l;
        }

        /// <summary>
        /// A gate as old as the canyon comes up it, two great jaws of rock and metal working. Rings of sound come off it in the
        /// rhythm of the call, each broken a little further round; the last one's break slides upward, as a question does.
        /// Then it opens wide and you go through, at the corners.
        /// </summary>
        static HazardStep CanyonSpeaks(ObstacleLook steel, ObstacleLook stone)
        {
            const float pace = 13f;
            float asked = 0f;
            var step = new HazardStep();
            step.Add(0.2f, g => { asked = g.Player.Angle; return SoundingGate(g.HazardRoot, stone, pace); });
            float at = 0f;
            // Three words, a breath, and the answer: the same places back again, then one more.
            float[] when = { 1.5f, 2.35f, 3.2f, 4.5f, 5.3f, 6.1f }, round = { 0.9f, 1.75f, 2.6f, 1.75f, 0.9f, 0f };
            for (int i = 0; i < when.Length; i++)
            {
                float z = Hazard.SpawnZ - pace * when[i], turn = round[i];
                bool question = i == when.Length - 1, answer = i >= 3;
                step.Add(when[i] - at, g =>
                {
                    AudioHub.I.Play(Sfx.Boom, 0.6f, question ? 1.5f : 1.1f - 0.12f * turn);
                    return Obstacles.Pulse(g.HazardRoot, answer ? stone : steel, 34f, asked + turn, question ? 34f : 40f, question ? 0.7f : 0f).From(z);
                });
                at = when[i];
            }
            return step;
        }

        static Obstacle SoundingGate(Transform parent, ObstacleLook look, float speed)
        {
            // Shut between words, wide open from a second before it arrives.
            Obstacle.Motion Jaw(float side) => t =>
            {
                float word = Mathf.Abs(Mathf.Sin(t * 3.7f)) * (0.6f + 0.4f * Mathf.Sin(t * 1.3f));
                float open = t < 1.7f ? Mathf.Lerp(1f, word, Mathf.Clamp01(t - 0.7f)) : word;
                return new Obstacle.Pose { Shift = new Vector2(0f, side * -0.42f * (1f - open)), Warn = Mathf.Clamp01(2f - t) };
            };
            Obstacle o = Obstacle.Create(parent, "Sounding Gate", look, speed, 0.5f, 800);
            o.Bar(new Vector2(-1.35f, 0.98f), new Vector2(1.35f, 0.98f), 0.36f, Jaw(1f));
            o.Bar(new Vector2(-1.35f, -0.98f), new Vector2(1.35f, -0.98f), 0.36f, Jaw(-1f));
            Material rock = Skins.Grown(Surface.Rock, look.Body, 1.3f, 0.1f), iron = Skins.Grown(Surface.Plate, new Color(0.22f, 0.21f, 0.3f), 0.7f, 0.06f, look.Trim * 0.8f), steel = Skins.Grown(Surface.Plate, new Color(0.2f, 0.2f, 0.28f), 0.5f, 0.06f);
            return o.Dress((on, i) =>
            {
                float s = i == 0 ? 1f : -1f;
                // Of the plain slab's hot edges only the jaw's own is wanted.
                foreach (Transform c in on) if (c.name == "End" || (c.name == "Edge" && c.localPosition.y * s > 0f)) c.localScale = Vector3.zero;
                Sculpt crag = new Sculpt(), jaw = new Sculpt(), prongs = new Sculpt(), lit = new Sculpt();
                // The canyon it is grown into: ledges stepping back and away.
                for (int k = 0; k < 9; k++)
                {
                    float x = (k - 4) * 0.36f, h = Forms.Hash(k, 11 + i), up = 0.42f + 0.5f * h + 0.05f * Mathf.Abs(k - 4);
                    crag.Lump(new Vector3(x, s * (0.3f + up * 0.5f), 0.22f), new Vector3(0.3f, up, 0.32f), Quaternion.Euler(0f, 0f, (h - 0.5f) * 30f), 0.16f, 7, 5);
                }
                for (int k = 0; k < 6; k++)          // an armoured lip, lapped plate over plate
                {
                    float x = (k - 2.5f) * 0.46f;
                    jaw.Wedge(new Vector3(x - 0.25f, s * -0.17f, -0.2f), new Vector3(x + 0.25f, s * -0.17f, -0.2f), k % 2 == 0 ? 0.185f : 0.16f, k % 2 == 0 ? 0.185f : 0.16f, 0.16f, 0.16f);
                    lit.Box(new Vector3(x, s * -0.06f, -0.37f), new Vector3(0.3f, 0.018f, 0.02f));
                }
                for (int k = 0; k < 14; k++)         // and along it the prongs that sound, tuned long to short
                {
                    float x = (k - 6.5f) * 0.195f, top = 0.3f - 0.028f * Mathf.Abs(k - 6.5f);
                    prongs.Tube(new[] { new Vector3(x, s * 0.3f * top / 0.3f, -0.42f), new Vector3(x, 0f, -0.44f), new Vector3(x, s * -0.34f, -0.3f) }, new[] { 0f, 0.05f, 0.032f }, 5);
                }
                on.gameObject.AddComponent<OwnMeshes>();
                Forms.Put(on, "Crag", crag, rock);
                Forms.Put(on, "Jaw", jaw, iron);
                Forms.Put(on, "Prongs", prongs, steel);
                Forms.Put(on, "Conductor", lit, Look.Glow(look.Trim, 1.6f));
            });
        }

        // ---------------------------------------------------------------- 37

        static LevelDef LumenFalls()
        {
            LevelDef l = StageKit.Open(37);
            l.Theme.Background = new Color(0.02f, 0.05f, 0.08f);
            l.Theme.Fog = new Color(0.05f, 0.13f, 0.19f);
            l.Theme.Dust = new Color(0.5f, 0.95f, 1f);
            l.Theme.Rock = new Color(0.27f, 0.36f, 0.43f);
            l.Theme.FogEnd = 170f;
            ObstacleLook bone = ObstacleLook.Of(37, Skin.Slab);
            Obstacle Cords(Game g, float speed, float from, float to, Func<float, float> foot, Obstacle.Motion move = null) => WebCables(g.HazardRoot, bone, speed, from, to, foot, move);
            Hazard Loose(Game g, float speed, params float[] xs) => StickyThreads.Create(g.HazardRoot, speed, xs);
            // How far down the cables hang, across the curtain.
            Func<float, float> floor = x => -1.5f, half = x => 0.12f, arch = x => -1.35f + 1.3f * (1f - Mathf.Abs(x));

            l.Add(new WaveStep(new WaveSpec { Pattern = "OOOOOOOOOO", Also = "Mortar", Streams = 2, SpinTurns = 1.2f, EnterTime = 3.1f, DiveEvery = 2.6f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Single threads drag at you - a roll breaks them", 2.2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Loose(g, 28f, -0.75f, -0.3f, 0.1f, 0.5f))
                .Add(1.5f, g => Loose(g, 28f, -0.55f, -0.05f, 0.45f, 0.8f)));
            l.Add(new BannerStep("", "Red web is solid - go where the lights are sparse", 2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Cords(g, 28f, -1.3f, -0.12f, floor)).Add(0f, g => Loose(g, 28f, 0.35f))
                .Add(2.3f, g => Cords(g, 28f, 0.12f, 1.3f, floor)).Add(0f, g => Loose(g, 28f, -0.4f))
                .Add(2.3f, g => Cords(g, 29f, -0.5f, 0.5f, floor)).Add(0f, g => Loose(g, 29f, -0.85f))
                .Add(2.3f, g => Cords(g, 29f, -1.3f, 1.3f, half)));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1f, g => Loose(g, 27f, -0.6f, 0f, 0.6f)).Add(3f, g => Cords(g, 28f, 0.05f, 1.3f, floor)).Add(3f, g => Loose(g, 27f, -0.8f, -0.25f, 0.3f)).Add(3f, g => Cords(g, 28f, -1.3f, -0.05f, floor)),
                new WaveStep(new WaveSpec { Pattern = "OLOOLOOLOOLO", Also = "Burrower", Streams = 3, SpinTurns = -1.3f, EnterTime = 3f, FormationSpin = 0.25f, DiveEvery = 2.3f, FireEvery = 2.8f, ShotSpeed = 15f, TimeLimit = 17f })));
            // The moment: the lights along the wall go out, one after the next. Something is walking there.
            l.Add(new BannerStep("", "The lights are going out - something is walking", 1.8f));
            l.Add(Do(0.1f, g => WalkingDark.Create(g.HazardRoot, bone)));
            StageKit.Breather(l, "Nothing moving - free points", 1.3f, 14);
            // The falls: curtains that drop, part and sway.
            l.Add(new BannerStep("", "Webs dropping - watch the open side", 1.6f));
            Obstacle.Motion Drop(float land) => t => new Obstacle.Pose { Shift = new Vector2(0f, 2.4f * (1f - Tunnel.EaseOut((land + 0.5f - t) / 0.5f))), Warn = Mathf.Clamp01((land + 1.2f - t) * 3f) };
            Obstacle.Motion Sway(float by) => t => new Obstacle.Pose { Shift = new Vector2(by * Mathf.Sin(t * 1.9f), 0f), Warn = Mathf.Clamp01(1.6f - t) };
            l.Add(new HazardStep()
                .Add(0.1f, g => Cords(g, 31f, -1.3f, 0f, floor, Drop(0.9f)))
                .Add(1.7f, g => Cords(g, 31f, 0f, 1.3f, floor, Drop(0.9f)))
                .Add(1.7f, g => Cords(g, 31f, -1.2f, 1.2f, arch)).Add(0f, g => Loose(g, 31f, -0.2f, 0.2f))
                .Add(1.9f, g => Cords(g, 32f, -0.45f, 0.45f, floor, Sway(0.3f)))
                .Add(1.7f, g => Cords(g, 32f, -1.4f, 1.4f, half, Sway(0.1f))).Add(0f, g => Loose(g, 32f, 0.55f))
                .Add(1.7f, g => Cords(g, 32f, -1.3f, -0.1f, floor, Drop(0.8f)))
                .Add(1.6f, g => Cords(g, 33f, 0.1f, 1.3f, floor, Drop(0.8f))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "LOOOALOOOALOOO", Also = "RepairTender Lancer", Streams = 4, SpinTurns = 1.5f, TwoRings = true, EnterTime = 2.9f, FormationSpin = 0.3f, DiveEvery = 1.9f, FireEvery = 2.3f, ShotSpeed = 16.5f, TimeLimit = 19f }));
            StageKit.BossFight(l, 37, "Large predator ahead - it is building a web");
            return l;
        }

        /// <summary>A curtain of web: barbed cables hung side by side and tied across, too close to fly between: solid from out
        /// of sight above to wherever foot says each one ends.</summary>
        static Obstacle WebCables(Transform parent, ObstacleLook look, float speed, float from, float to, Func<float, float> foot, Obstacle.Motion move)
        {
            ObstacleLook hot = look.Lit(new Color(1f, 0.1f, 0.12f));
            Obstacle o = Obstacle.Create(parent, "Web Cables", hot, speed, 0.2f, 300);
            int n = Mathf.Max(2, Mathf.CeilToInt((to - from) / 0.19f));
            float gap = (to - from) / n;
            var feet = new List<float>();
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(from, to, (float)i / n), y = foot(x) + 0.05f * Mathf.Sin(i * 2.4f);
                o.Bar(new Vector2(x, 1.5f), new Vector2(x, y), 0.032f, move);
                feet.Add(y);
            }
            Material silk = Skins.Grown(Surface.Hide, new Color(0.27f, 0.33f, 0.4f), 0.07f, 0.12f), barb = Look.Lit(new Color(0.24f, 0.28f, 0.36f), 0.05f), red = Look.Glow(new Color(1f, 0.1f, 0.1f), 1.9f), tie = Look.Lit(new Color(0.62f, 0.74f, 0.86f), 0.3f);
            return o.Dress((on, i) =>
            {
                float len = 1.5f - feet[i], low = len * 0.5f;       // x runs down the cable
                foreach (Transform c in on)
                {
                    if (c.name == "Edge") c.localScale = new Vector3(c.localScale.x, 0.006f, 0.03f);     // a hair of red down each side
                    if (c.name == "End" || c.name.StartsWith("Lamp")) c.localScale = Vector3.zero;      // a lamp to each would be a wall of lamps
                }
                Sculpt cable = new Sculpt(), hooks = new Sculpt(), ties = new Sculpt(), lure = new Sculpt();
                cable.Tube(new[] { new Vector3(-low - 1.8f, 0f, 0f), new Vector3(-low, 0f, 0f), new Vector3(low - 0.1f, 0f, 0f), new Vector3(low + 0.06f, 0f, 0f) }, new[] { 0.034f, 0.03f, 0.024f, 0f }, 6);
                for (float x = -low + 0.12f + 0.09f * (i % 3); x < low - 0.1f; x += 0.3f)
                    for (int s = -1; s <= 1; s += 2) hooks.Thorn(new Vector3(x + 0.05f * s, s * 0.015f, -0.01f), new Vector3(0.05f, s * 0.05f, -0.02f), new Vector3(-0.05f, s * 0.012f, 0f), 0.013f);
                // Tied to its neighbour, slack, wherever both of them reach.
                if (i < n)
                    for (float x = -low + 0.1f + 0.11f * (i % 4); x < 1.5f - Mathf.Max(feet[i], feet[i + 1]) - low - 0.06f; x += 0.42f)
                        ties.Tube(new[] { new Vector3(x, 0f, 0f), new Vector3(x + 0.09f, gap * 0.5f, 0.01f), new Vector3(x + 0.05f, gap, 0f) }, new[] { 0.009f, 0.007f, 0.009f }, 3);
                lure.Lump(new Vector3(low - 0.03f, 0f, -0.03f), new Vector3(0.05f, 0.03f, 0.03f), Quaternion.identity, 0.05f, 6, 4);
                for (int k = 0; k < 3; k++) lure.Lump(new Vector3(-low + len * (0.22f + 0.24f * k) + 0.06f * (i % 3), 0f, -0.035f), new Vector3(0.026f, 0.018f, 0.018f), Quaternion.identity, 0f, 5, 3);
                on.gameObject.AddComponent<OwnMeshes>();
                Forms.Put(on, "Cable", cable, silk);
                Forms.Put(on, "Hooks", hooks, barb);
                if (i < n) Forms.Put(on, "Ties", ties, tie);
                Forms.Put(on, "Lure", lure, red);
            }, true);
        }

        // ---------------------------------------------------------------- 39

        /// <summary>The repeated signal, three long and two short: which place on the ring each column takes, and -1 for a rest.
        /// The bottom of the ring is place 2; from 5 up a column comes right across, for you.</summary>
        static readonly int[] Signal = { 2, -1, 2, -1, 5, -1, 3, 3 }, Twice = { 2, -1, 2, -1, 5, -1, 3, 3, -1, 3, -1, 3, -1, 6, -1, 4, 4 },
            Surge = { 2, -1, 2, -1, 5, -1, 3, 3, -1, 3, -1, 3, -1, 6, -1, 4, 4, -1, 2, -1, 4, -1, 6, -1, 1, 1, -1, 2, -1, 3, -1, 5, -1, 2, 2 };
        /// <summary>Low places on the left, then round by the bottom and the right to the top.</summary>
        public static float PlaceAngle(int place) => Mathf.PI + place * Mathf.PI * 0.25f;

        static LevelDef Pipes()
        {
            LevelDef l = StageKit.Open(39);
            l.Theme.Background = new Color(0.08f, 0.05f, 0.14f);
            l.Theme.Fog = new Color(0.2f, 0.13f, 0.32f);
            l.Theme.RailBend = 1.15f;
            l.Theme.Rock = new Color(0.26f, 0.23f, 0.34f);
            l.Theme.FogEnd = 180f;
            ObstacleLook basalt = ObstacleLook.Of(39, Skin.Stone);
            basalt.Body *= 0.7f;
            Hazard Drive(Game g, int[] order, float beat, float speed, bool ranks = false, int second = 0) => ColumnRow.Create(g.HazardRoot, basalt, order, beat, speed, ranks, second);

            l.Add(new WaveStep(new WaveSpec { Pattern = "1111111111111", Also = "WallCrawler Burrower", Streams = 2, SpinTurns = 1.6f, DiveEvery = 2.2f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Columns strike in sequence - three long, two short", 1.6f));
            l.Add(new HazardStep().Add(0.1f, g => Drive(g, Signal, 0.5f, 32f)).Add(4.6f, g => Drive(g, Signal, 0.45f, 33f)));
            l.Add(new BannerStep("", "Low on the left, high at the top - the last long comes across", 1.8f));
            l.Add(Do(0.1f, g => Drive(g, Twice, 0.42f, 34f)));
            l.Add(new TogetherStep(
                Do(1.2f, g => Drive(g, new[] { 2, -1, 5, -1, 2, -1, 6, -1, 2, -1, 3, -1, 1 }, 0.75f, 34f)),
                new WaveStep(new WaveSpec { Pattern = "1G11G11G11G1", Also = "Charger Homer", Streams = 3, SpinTurns = -1.5f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 2f, FireEvery = 2.3f, ShotSpeed = 16.5f, TimeLimit = 17f })));
            // The moment: round the long bend every column in the canyon is striking the same signal.
            l.Add(new BannerStep("", "Every column - the same signal", 1.5f));
            l.Add(Do(0.1f, g => Drive(g, Surge, 0.4f, 36f, true)));
            StageKit.Breather(l, "Columns at rest - free points", -1.8f, 14);
            l.Add(new BannerStep("", "Both walls striking", 1.7f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Drive(g, new[] { 2, 3, 5, 2, 1, 6, 2 }, 0.62f, 38f, false, 3))
                .Add(5.4f, g => Obstacles.Columns(g.HazardRoot, basalt, 36f, 0.16f, 0.7f, 0.5f, 0.24f, PlaceAngle(0), PlaceAngle(1), PlaceAngle(2), PlaceAngle(3), PlaceAngle(4)))
                .Add(2.3f, g => Obstacles.Columns(g.HazardRoot, basalt, 36f, 0.16f, 0.7f, 0.5f, 0.24f, PlaceAngle(7), PlaceAngle(6), PlaceAngle(5), PlaceAngle(4), PlaceAngle(3)))
                .Add(2.2f, g => Drive(g, new[] { 2, 2, 5, 3, 3, 6, 5, 4, 3, 2 }, 0.55f, 38f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "2G112G112G112G11", Also = "Tether Minelayer", Streams = 4, SpinTurns = 1.8f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 20f }));
            StageKit.BossFight(l, 39, "Pressure building ahead - it fires in sequence");
            return l;
        }

        // ---------------------------------------------------------------- 40

        static LevelDef Lull()
        {
            LevelDef l = StageKit.Open(40);
            l.Theme.Background = new Color(0.055f, 0.045f, 0.11f);
            l.Theme.Fog = new Color(0.16f, 0.12f, 0.26f);
            l.Theme.FogEnd = 165f;
            Color warm = new Color(1f, 0.8f, 0.42f);
            // S speaks and is solid, . is only light; the first is where you are, the rest go round from there.
            Hazard Say(Game g, string who, float speed, float spin = 0f) => Callers.Create(g.HazardRoot, g.Player.Angle, who, speed, spin, warm);

            l.Add(new WaveStep(new WaveSpec { Pattern = "9999999999", Streams = 2, SpinTurns = 1f, EnterTime = 3.3f, DiveEvery = 2.8f, FireEvery = 99f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "The lights that speak are solid - silent ones are only light", 2.6f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Say(g, "S  .  .  ", 24f))
                .Add(2.4f, g => Say(g, "S . . S . . ", 24f))
                .Add(2.6f, g => Say(g, "SS.SS.SS.", 24f)));
            l.Add(new TogetherStep(
                new HazardStep().Add(1.5f, g => Say(g, "SS.S.S.S", 24f)).Add(4f, g => Say(g, "S.SSS.SS", 24f, 0.25f)).Add(4f, g => Say(g, "SS.SSS.S", 25f, -0.25f)),
                new WaveStep(new WaveSpec { Pattern = "959959959959", Also = "Sniper Sniper", Streams = 3, SpinTurns = -1.1f, EnterTime = 3.2f, FormationSpin = 0.2f, DiveEvery = 2.5f, FireEvery = 2.9f, ShotSpeed = 14.5f, TimeLimit = 18f })));
            // The moment: the dust clears, and there is Outer Relay.
            l.Add(new BannerStep("", "The dust is clearing", 1.8f));
            l.Add(new TogetherStep(
                Do(0.1f, g => RelayMirage.Create(g.HazardRoot)),
                new HazardStep().Add(7f, g => Say(g, "S...S...", 22f)).Add(4.2f, g => Say(g, "SSSS.SSSS.", 24f))));
            StageKit.Breather(l, "No signals - free points", 1.2f, 14);
            l.Add(new BannerStep("", "They all know your name", 1.8f));
            l.Add(new TogetherStep(
                new HazardStep().Add(0.2f, g => Pull.Create(g.HazardRoot, 0.8f, 6.5f, warm)).Add(7f, g => Pull.Create(g.HazardRoot, -0.9f, 6.5f, warm)),
                new HazardStep()
                    .Add(0.6f, g => Say(g, "SSS.SSSS.S", 26f, 0.35f))
                    .Add(2.5f, g => Say(g, "SS.SSSS.SS", 26f, -0.35f))
                    .Add(2.5f, g => Say(g, "SSSS.SSSSS", 26f))
                    .Add(2.5f, g => Say(g, "S.SSSSS.SS", 27f, 0.45f))
                    .Add(2.4f, g => Say(g, "SSS.SSSSSS", 27f, -0.45f))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "09959995999599", Also = "Jammer Lancer", Streams = 4, SpinTurns = 1.3f, TwoRings = true, EnterTime = 3f, FormationSpin = 0.25f, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 16f, TimeLimit = 20f }));
            StageKit.BossFight(l, 40, "That is not Outer Relay");
            return l;
        }
    }

    // ================================================================ what only these stages have

    /// <summary>Resonance Cut's echo: it notes where you are, and so many seconds later a slab off the wall has come down
    /// just there. Keep moving, and not back the way you came.</summary>
    public sealed class Echo : Hazard
    {
        float seconds, every, delay, age, next = 0.1f;
        ObstacleLook look;
        int said;

        public static Echo Create(Transform parent, float seconds, float every, float delay, ObstacleLook look)
        {
            var go = new GameObject("Echo");
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<Echo>();
            e.seconds = seconds; e.every = every; e.delay = delay; e.look = look;
            return e;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            if (age > seconds + delay) { Remove(); return; }
            next -= dt;
            if (next > 0f || age > seconds || !game.Player.Alive) return;
            next += every;
            game.AddHazard(EchoRock.Create(transform.parent, game.Player.Angle, delay, look, said));
            AudioHub.I.Play(Sfx.Hit, 0.45f, Mathf.Max(0.45f, 1.1f - 0.09f * (said++ % 7)));       // a little lower each time
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>One slab the echo knocked loose: it leaves the canyon wall behind the veil and swings in onto the ring.</summary>
    public sealed class EchoRock : Hazard
    {
        const float Radius = 0.25f;
        float angle, left, speed;
        Transform model;
        MeshRenderer[] hot;
        MeshRenderer ember;
        Color edge;
        Vector3 spin;
        bool cracked;

        public static EchoRock Create(Transform parent, float angle, float delay, ObstacleLook look, int seed)
        {
            var go = new GameObject("Echo Rock");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<EchoRock>();
            r.angle = angle; r.left = delay; r.speed = 124f / delay;     // so it always sets out behind the veil
            r.edge = look.Edge; r.spin = new Vector3(50f + seed % 3 * 30f, 80f, 40f);
            r.model = new GameObject("Slab").transform;
            r.model.SetParent(go.transform, false);
            Color stone = Color.Lerp(look.Body, new Color(0.6f, 0.5f, 0.55f), 0.3f);
            var body = new Sculpt();
            body.Lump(Vector3.zero, new Vector3(2.15f, 1.6f, 1.8f), Quaternion.Euler(seed * 50f, seed * 70f, 0f), 0.24f, 9, 7);
            for (int i = 0; i < 4; i++)              // broken corners of the strata it was torn from
            {
                Vector3 way = Quaternion.Euler(seed * 40f + i * 95f, i * 137f, 0f) * Vector3.right;
                body.Box(Vector3.Scale(way, new Vector3(1.5f, 1.1f, 1.25f)), new Vector3(1.3f, 0.7f, 1.1f), Quaternion.LookRotation(way) * Quaternion.Euler(20f, 0f, i * 40f));
            }
            Forms.Put(r.model, "Rock", body, Skins.Of(Surface.Rock, stone, 4.5f, 0.12f));
            r.hot = new MeshRenderer[7];
            for (int i = 0; i < r.hot.Length; i++)
            {
                // Cracks lying in its skin, all the way round, still ringing hot.
                float up = 1f - 2f * (i + 0.5f) / r.hot.Length, round = i * 2.4f, flat = Mathf.Sqrt(1f - up * up);
                var way = new Vector3(Mathf.Cos(round) * flat, up, Mathf.Sin(round) * flat);
                var crack = new Sculpt();
                crack.Tube(new[] { new Vector3(-0.15f, -1.1f, 0f), new Vector3(0.12f, -0.4f, 0.1f), new Vector3(-0.1f, 0.25f, 0.1f), new Vector3(0.2f, 1.1f, 0f) }, new[] { 0f, 0.12f, 0.1f, 0f }, 4);
                Transform c = Forms.Put(r.model, "Crack", crack, Look.Glow(look.Edge, 2.4f));
                c.localPosition = Vector3.Scale(way, new Vector3(2f, 1.55f, 1.7f));
                c.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, i * 55f);
                r.hot[i] = c.GetComponent<MeshRenderer>();
            }
            r.ember = MeshKit.Child(go.transform, "Ember", Look.HaloCard, Look.Halo(look.Edge, 0.5f), new Vector3(0f, 0f, 1.5f), Vector3.zero, 9f).GetComponent<MeshRenderer>();
            for (int i = 0; i < 4; i++)
                MeshKit.Child(go.transform, "Chip", Stones.Mesh(0.5f, 0, 0.3f, i), Skins.Of(Surface.Rock, stone, 2f, 0.1f), new Vector3(Mathf.Cos(i * 1.7f) * 2.8f, Mathf.Sin(i * 1.7f) * 2.8f, 2f + i), new Vector3(i * 40f, i * 70f, 0f), 0.6f + 0.2f * i);
            r.Place();
            return r;
        }

        float Z => left * speed;

        void Place()
        {
            // Out on the wall while it is far off; over your old place well before it lands.
            float z = Z, wall = Tunnel.EaseInOut((z - 22f) / 60f);
            var d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            Vector3 p = d * Mathf.Lerp(Tunnel.ConeRadius(Mathf.Clamp(z, 0f, 60f)), 17f, wall);
            if (Railscape.I != null) p += Railscape.I.Bend(Mathf.Max(0f, z)) * wall;
            transform.position = new Vector3(p.x, p.y, z);
        }

        public override void Tick(float dt, Game game)
        {
            left -= dt;
            Place();
            model.Rotate(spin * dt, Space.Self);
            float dim = PassDim(Z) * (left < 0.8f ? 0.75f + 0.35f * Mathf.Sin(left * 30f) : 0.9f);
            foreach (MeshRenderer m in hot) Look.Fade(m, edge * 2.4f * dim, Color.black, 0.999f);
            Look.Fade(ember, edge * 0.55f * dim, Color.black, Mathf.Min(Mathf.Clamp01((90f - Z) / 40f), 0.999f));
            if (!cracked && left < 1.9f) { cracked = true; Effects.I.Debris(transform.position, new Color(0.6f, 0.5f, 0.7f), 5); AudioHub.I.Play(Sfx.Boom, 0.35f, 0.6f); }
            if (Cross(game, Z, 1.7f) == Pass.Cleared) game.AddScore(100, game.Player.Position);
            if (Z < -14f) Remove();
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
        protected override bool Touches(Vector2 p, float hull) => (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))).magnitude < Radius + hull;
        public override bool Threatens(float a, float within) => left < within && left > -0.1f && Mathf.Abs(Tunnel.Delta(angle, a)) < Radius + 0.12f;

        public override bool ShotHits(float a, float prevZ, float z, Vector3 p0, Vector3 p1, int damage, Game game)
        {
            if (Z > 24f || prevZ > Z || z < Z || Mathf.Abs(Tunnel.Delta(angle, a)) > Radius) return false;
            Effects.I.Sparks(transform.position, edge, 2);
            return true;
        }
    }

    /// <summary>
    /// Baited threads hung across the tunnel here and there. They don't kill: one that brushes the ship comes away with it
    /// and drags, for a second and a half or until a roll shakes it off.
    /// </summary>
    public sealed class StickyThreads : Hazard
    {
        const float Held = 1.6f, Share = 0.42f, Reach = 0.1f;
        static StickyThreads holding;       // one lot at a time
        static readonly Color Pale = new Color(0.35f, 0.9f, 1f);

        float[] xs;
        float z, speed, stuck, was, clock;
        Transform curtain, tangle;
        Transform[] cords;

        public static StickyThreads Create(Transform parent, float speed, float[] xs)
        {
            var go = new GameObject("Sticky Threads");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<StickyThreads>();
            s.xs = xs; s.speed = speed; s.z = SpawnZ;
            s.curtain = new GameObject("Curtain").transform;
            s.curtain.SetParent(go.transform, false);
            s.cords = new Transform[xs.Length];
            for (int i = 0; i < xs.Length; i++)
            {
                Transform c = s.cords[i] = new GameObject("Thread").transform;
                c.SetParent(s.curtain, false);
                c.localPosition = new Vector3(xs[i], 0f, 0f);
                Sculpt silk = new Sculpt(), lights = new Sculpt();
                silk.Tube(new[] { new Vector3(0f, 3.1f, 0f), new Vector3(0.02f, 1.2f, 0f), new Vector3(-0.015f, 0f, 0f), new Vector3(0f, -1.35f, 0f) }, new[] { 0.007f, 0.007f, 0.006f, 0f }, 4);
                for (int k = 0; k < 12; k++) lights.Lump(new Vector3(0.004f * (k % 3 - 1), -1.2f + k * 0.25f + 0.07f * Mathf.Sin(k * 5f + i), 0f), Vector3.one * (k % 3 == 0 ? 0.021f : 0.012f), Quaternion.identity, 0f, 5, 3);
                Forms.Put(c, "Silk", silk, Look.Glow(Pale, 0.7f));
                Forms.Put(c, "Lights", lights, Look.Glow(Pale, 2.3f));
                for (int k = 0; k < 12; k += 3) MeshKit.Child(c, "Gleam", Look.HaloCard, Look.Halo(Pale, 0.35f), new Vector3(0f, -1.2f + k * 0.25f + 0.07f * Mathf.Sin(k * 5f + i), 0.01f), Vector3.zero, 0.24f);
            }
            s.tangle = new GameObject("Tangle").transform;
            s.tangle.SetParent(go.transform, false);
            for (int k = 0; k < 3; k++)
            {
                Transform t = new GameObject("Strand").transform;
                t.SetParent(s.tangle, false);
                t.localRotation = Quaternion.Euler(0f, 0f, (k - 1) * 16f);
                MeshKit.Child(t, "Silk", MeshKit.Pyramid(4, 0.09f, 7f), Look.Glow(Pale, 1.4f), new Vector3((k - 1) * 0.5f, 0f, 0.2f), Vector3.zero);     // runs to a point
                for (int b = 1; b < 5; b++) MeshKit.Child(t, "Light", MeshKit.Ico(0.1f, 1), Look.Glow(Pale, 2.4f), new Vector3((k - 1) * 0.5f, b * 1.1f, 0.1f), Vector3.zero);
            }
            s.tangle.gameObject.SetActive(false);
            s.Draw();
            return s;
        }

        void Draw()
        {
            curtain.localPosition = new Vector3(0f, 0f, z);
            curtain.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            for (int i = 0; i < cords.Length; i++) cords[i].localRotation = Quaternion.Euler(0f, 0f, 1.6f * Mathf.Sin(clock * 1.4f + i));
        }

        public override void Tick(float dt, Game game)
        {
            float before = z;
            z -= speed * dt;
            clock += dt;
            Draw();
            PlayerShip ship = game.Player;
            if (before > 0f && z <= 0f && ship.Alive && !ship.Rolling)
                foreach (float x in xs)
                    if (Mathf.Abs(ship.Position.x / Tunnel.RingRadius - x) < Reach)
                    {
                        holding = this; stuck = Held; was = ship.Angle;
                        AudioHub.I.Play(Sfx.Flick, 0.8f, 0.5f);
                        Effects.I.Sparkle(ship.Position, Pale, 10);
                        break;
                    }
            if (stuck > 0f) Hold(dt, ship);
            if (z < -12f && curtain.gameObject.activeSelf) curtain.gameObject.SetActive(false);
            if (z < -12f && stuck <= 0f) Remove();
        }

        void Hold(float dt, PlayerShip ship)
        {
            stuck -= dt;
            if (holding != this || !ship.Alive || ship.Rolling)
            {
                if (ship.Rolling) { Effects.I.Sparkle(ship.Position, Pale, 14); AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.6f); }
                stuck = 0f;
            }
            else if (dt > 0f)
            {
                float turned = Tunnel.Delta(was, ship.Angle) / dt;
                ship.Drift(Mathf.Clamp(turned * (Share - 1f), -6f, 6f), dt);
                was = ship.Angle;
            }
            tangle.gameObject.SetActive(stuck > 0f);
            tangle.position = ship.Position;
            tangle.localRotation = Quaternion.Euler(0f, 0f, 9f * Mathf.Sin(clock * 9f));
            tangle.localScale = new Vector3(1f, Mathf.Clamp01(stuck * 2f), 1f);
        }

        /// <summary>Better missed, but never at the cost of hitting something.</summary>
        public override bool Threatens(float angle, float within)
        {
            if (z < 0f || z > speed * within) return false;
            foreach (Hazard h in Game.I.HazardsView) if (h is Obstacle o && !o.Dead && o.Near(within + 0.5f)) return false;
            foreach (float x in xs) if (Mathf.Abs(Mathf.Cos(angle) - x) < Reach + 0.02f) return true;
            return false;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>
    /// Lumen Falls' set piece: the cavern wall comes up covered in blue lights, and along it they go out, from far off toward
    /// you, in the path of something with long thin legs. Where the wall goes dark is where the next leg comes down.
    /// </summary>
    public sealed class WalkingDark : Hazard
    {
        const int Rows = 11, Round = 20;
        const float Gap = 13f, Speed = 28f, First = 5f, Between = 0.85f, LegSpeed = 38f;
        const int Steps = 11;
        static readonly Color Blue = new Color(0.25f, 0.8f, 1f);

        sealed class Light { public Transform T; public MeshRenderer R, Glow; public float Angle, Radius, Z, On = 1f; }
        readonly List<Light> lights = new List<Light>();
        readonly List<(float angle, float born)> legs = new List<(float, float)>();
        ObstacleLook look;
        float age;
        int steps;

        public static WalkingDark Create(Transform parent, ObstacleLook look)
        {
            var go = new GameObject("Walking Dark");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WalkingDark>();
            w.look = look;
            for (int i = 0; i < Rows; i++)
                for (int k = 0; k < Round; k++)
                {
                    var l = new Light { Angle = (k + 0.5f * (i % 2)) * Tunnel.TwoPi / Round + Random.Range(-0.05f, 0.05f), Radius = Random.Range(12.5f, 16.5f), Z = 142f + i * Gap + Random.Range(-4f, 4f) };
                    l.T = Smith.Node(go.transform, "Lure");
                    l.R = MeshKit.Child(l.T, "Light", MeshKit.Ico(0.26f, 1), Look.Glow(Blue, 2f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
                    l.Glow = MeshKit.Child(l.T, "Gleam", Look.HaloCard, Look.Halo(Blue, 1f), new Vector3(0f, 0f, 0.1f), Vector3.zero, 4.2f).GetComponent<MeshRenderer>();
                    MeshKit.Child(l.T, "Thread", MeshKit.Pyramid(4, 0.05f, 4.2f), Look.Lit(Blue * 0.45f, 0.3f), new Vector3(0f, 0.15f, 0f), Vector3.zero);
                    w.lights.Add(l);
                }
            return w;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            float last = First + Steps * Between;
            if (steps < Steps && age >= First + steps * Between)
            {
                // Left leg, right leg: one of each pair feels for you, the other goes where it means to.
                float a = steps % 2 == 0 ? game.Player.Angle : game.Player.Angle + (steps % 4 == 1 ? 1.1f : -1.1f);
                legs.Add((a, age));
                game.AddHazard(Leg(a));
                if (steps >= 6) { legs.Add((a + Mathf.PI, age)); game.AddHazard(Leg(a + Mathf.PI)); }
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.45f + 0.04f * steps);
                steps++;
            }
            bool any = false;
            foreach (Light l in lights)
            {
                l.Z -= Speed * dt;
                if (l.Z < Tunnel.CameraZ - 6f)
                {
                    if (age < last - 1.5f) l.Z += Rows * Gap + 20f;      // round again, behind the veil
                    else { if (l.T.gameObject.activeSelf) l.T.gameObject.SetActive(false); continue; }
                    l.On = 1f;
                }
                any = true;
                foreach ((float angle, float born) in legs)
                {
                    float at = SpawnZ - (age - born) * LegSpeed;
                    if (at > -30f && l.Z > at - 12f && Mathf.Abs(Tunnel.Delta(angle, l.Angle)) < 0.62f) l.On = Mathf.Min(l.On, 0.99f);
                }
                if (l.On < 1f) l.On = Mathf.Max(0f, l.On - dt * 7f);
                Vector3 p = new Vector3(Mathf.Cos(l.Angle) * l.Radius, Mathf.Sin(l.Angle) * l.Radius, l.Z);
                l.T.localPosition = p + (Railscape.I != null ? Railscape.I.Bend(l.Z) : Vector3.zero);
                float lit = l.On * (0.8f + 0.2f * Mathf.Sin(age * 3f + l.Angle * 7f));
                Look.Fade(l.R, Blue * (0.06f + 2f * lit), Color.black, 0.999f);
                Look.Fade(l.Glow, Blue * (0.5f * lit), Color.black, Mathf.Min(0.999f, Mathf.Clamp01((112f - l.Z) / 40f)));        // it adds its light, so it fades itself in
            }
            if (!any && steps >= Steps) Remove();
        }

        /// <summary>A needle leg, lifted out of the ring until just before it arrives, then stabbed down through it.</summary>
        Obstacle Leg(float a)
        {
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Obstacle o = Obstacle.Create(transform.parent, "Needle Leg", look, LegSpeed, 0.24f, 300);
            o.Bar(d * 0.45f, d * 2.7f, 0.12f, t => new Obstacle.Pose { Shift = d * (1.1f * (1f - Tunnel.EaseOut((0.95f - t) / 0.25f))), Warn = Mathf.Clamp01((1.6f - t) * 2f) });
            return o.Dress((on, i) =>
            {
                foreach (Transform c in on) { if (c.name == "End") c.localScale = Vector3.zero; else if (c.name == "Edge") c.localScale = new Vector3(c.localScale.x, 0.012f, 0.04f); }
                // The needle to the knee, then the limb it hangs from, on up out of the light.
                Sculpt needle = new Sculpt(), limb = new Sculpt();
                needle.Tube(new[] { new Vector3(-1.2f, 0f, 0f), new Vector3(-0.85f, 0f, 0f), new Vector3(-0.35f, 0f, 0f), new Vector3(0.1f, 0f, 0f) }, new[] { 0f, 0.075f, 0.13f, 0.09f }, 7);
                for (int k = 0; k < 4; k++) for (int s = -1; s <= 1; s += 2) needle.Thorn(new Vector3(-0.75f + 0.2f * k, s * (0.06f + 0.015f * k), 0f), new Vector3(0.14f, s * 0.07f, 0f), new Vector3(0.09f, 0f, 0f), 0.03f);
                limb.Lump(new Vector3(0.14f, 0f, 0f), new Vector3(0.2f, 0.17f, 0.17f), Quaternion.identity, 0.08f, 8, 5);
                limb.Tube(new[] { new Vector3(0.14f, 0f, 0f), new Vector3(0.7f, 0.05f, 0.06f), new Vector3(1.6f, 0.08f, 0.2f), new Vector3(2.8f, 0f, 0.4f) }, new[] { 0.1f, 0.16f, 0.13f, 0.1f }, 8);
                on.gameObject.AddComponent<OwnMeshes>();
                Forms.Put(on, "Needle", needle, Skins.Grown(Surface.Plate, new Color(0.4f, 0.45f, 0.53f), 0.5f, 0.1f));
                Forms.Put(on, "Limb", limb, Skins.Grown(Surface.Hide, new Color(0.17f, 0.2f, 0.28f), 0.6f, 0.08f));
            }, true);
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>
    /// The Pipes' columns: basalt thrust out of the wall in a fixed sequence, each at its own place on the ring, with a report
    /// as it goes; the high ones come right across, and for you. With ranks, pillars stand along both walls of the canyon
    /// and jump and light to the same signal.
    /// </summary>
    public sealed class ColumnRow : Hazard
    {
        const float Lands = 0.8f, Gap = 12f;
        const int Pillars = 15;
        sealed class Pillar { public Transform T; public MeshRenderer Crown; public float X, Z, Jump; public int Place; }

        readonly List<Pillar> pillars = new List<Pillar>();
        ObstacleLook look;
        int[] order;
        float beat, speed, age;
        int sent, sounded, second;

        /// <summary>second: a second row, striking this many places further on at the same time.</summary>
        public static ColumnRow Create(Transform parent, ObstacleLook look, int[] order, float beat, float speed, bool ranks, int second)
        {
            var go = new GameObject("Column Row");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<ColumnRow>();
            o.look = look; o.order = order; o.beat = beat; o.speed = speed; o.second = second;
            if (ranks)
                for (int i = 0; i < Pillars; i++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var p = new Pillar { X = s * (14.5f + 2.5f * (i % 3)), Z = 145f + i * Gap + (s > 0 ? Gap * 0.5f : 0f), Place = s < 0 ? i % 4 : 4 + i % 4 };
                        p.T = new GameObject("Pillar").transform;
                        p.T.SetParent(go.transform, false);
                        for (int k = 0; k < 4; k++)
                            MeshKit.Child(p.T, "Basalt", Hex, Skins.Of(Surface.Rock, new Color(0.27f, 0.24f, 0.36f) * (0.8f + 0.13f * k), 7f, 0.05f), new Vector3((k - 1.3f) * 3.1f, -22f - Mathf.Abs(k - 1) * 2.6f - k, (k % 2) * 2.4f), new Vector3(90f, 0f, 0f)).transform.localScale = new Vector3(2.3f, 2.3f, 44f);
                        // A collar of heat under the cap, where it grinds against the wall.
                        p.Crown = MeshKit.Child(p.T, "Heat", Hex, Look.Glow(Heat(p.Place), 1f), new Vector3(-0.93f, -1.6f, 0f), new Vector3(90f, 0f, 0f)).GetComponent<MeshRenderer>();
                        p.Crown.transform.localScale = new Vector3(2.36f, 2.36f, 0.35f);
                        o.pillars.Add(p);
                    }
            return o;
        }

        /// <summary>Low places smoulder, high ones burn white: how near the top of the sequence it is.</summary>
        static Color Heat(int place) => Color.Lerp(new Color(0.95f, 0.16f, 0.3f), new Color(1f, 0.62f, 0.72f), Mathf.Clamp01(place / 7f));

        static Mesh hex;
        /// <summary>A six-sided column along z, flat at both ends.</summary>
        static Mesh Hex => hex != null ? hex : hex = MeshKit.Arc(0.01f, 1f, 0f, Tunnel.TwoPi, 6, 1f);

        float ArrivesAfter => SpawnZ / speed;

        public override void Tick(float dt, Game game)
        {
            age += dt;
            while (sent < order.Length && age >= sent * beat)
            {
                int n = order[sent];
                if (n >= 0)
                {
                    // Low ones keep to their places. A high one comes for wherever you were when it set off, and right across.
                    game.AddHazard(n >= 5 ? Column(n, true, game.Player.Angle) : Column(n, false, Act04B.PlaceAngle(n)));
                    if (second > 0) game.AddHazard(Column((n + second) % 8, false, Act04B.PlaceAngle(n + second)));
                }
                sent++;
            }
            while (sounded < order.Length && age >= sounded * beat + ArrivesAfter - Lands)
            {
                int n = order[sounded++];
                if (n < 0) continue;
                bool quick = sounded >= 2 && order[sounded - 2] >= 0 || sounded < order.Length && order[sounded] >= 0;        // the short beats ring higher
                AudioHub.I.Play(n >= 5 ? Sfx.BigBoom : Sfx.Boom, 0.75f, quick ? 1.15f : 0.55f);
                foreach (Pillar p in pillars) if (p.Place == n) p.Jump = 1f;
            }
            float ends = order.Length * beat + ArrivesAfter;
            bool any = false;
            foreach (Pillar p in pillars)
            {
                p.Z -= speed * dt;
                if (p.Z < Tunnel.CameraZ - 8f)
                {
                    if (age < ends - 3.5f) p.Z += Pillars * Gap;
                    else { if (p.T.gameObject.activeSelf) p.T.gameObject.SetActive(false); continue; }
                }
                any = true;
                p.Jump = Mathf.MoveTowards(p.Jump, 0f, dt * 1.6f);
                float up = Tunnel.EaseInOut(p.Jump);
                Vector3 bend = Railscape.I != null ? Railscape.I.Bend(p.Z) : Vector3.zero;
                p.T.localPosition = new Vector3(p.X, -8f + p.Place % 4 * 2.6f + 6.5f * up, p.Z) + bend;
                Look.Fade(p.Crown, Heat(p.Place) * (0.75f + 2f * up), Color.black, 0.999f);
            }
            if (age > ends && !any) Remove();
        }

        Obstacle Column(int place, bool across, float a)
        {
            float tip = across ? -1.5f : 0.42f, half = across ? 0.2f : 0.25f;
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Obstacle o = Obstacle.Create(transform.parent, across ? "Crossing Column" : "Column", look, speed, 0.4f, 200);
            o.Bar(d * tip, d * 2.5f, half, t => new Obstacle.Pose
            {
                Shift = d * ((1.6f - tip) * (1f - Tunnel.EaseOut((Lands + 0.12f - t) / 0.22f))), Warn = Mathf.Clamp01((Lands + 0.7f - t) * 3f)
            });
            float len = 2.5f - tip;
            return o.Dress((on, i) =>
            {
                Color c = Heat(place);
                Material rock = Skins.Grown(Surface.Rock, look.Body, 0.9f, 0.1f), dark = Skins.Grown(Surface.Rock, look.Body * 0.6f, 0.9f, 0.08f);
                // Columns grown together, the middle one longest, each a stack of six-sided drums as basalt breaks; the drums
                // nearest the end still glow in their joints.
                Sculpt light = new Sculpt(), shade = new Sculpt(), joints = new Sculpt();
                for (int k = 0; k < 5; k++)
                {
                    float off = (k - 2) * 0.46f * half * 1.05f, thin = half * (k == 2 ? 0.5f : k % 2 == 1 ? 0.44f : 0.36f), x = -len * 0.5f + (k == 2 ? 0f : k % 2 == 1 ? 0.1f + 0.05f * k : 0.28f + 0.04f * k), z = k == 2 ? -0.1f : k % 2 == 1 ? -0.02f : 0.08f;
                    for (int j = 0; x < len * 0.5f; j++)
                    {
                        float h = Forms.Hash(place * 7 + k, j), drum = Mathf.Min(0.2f + 0.2f * h, len * 0.5f - x + 0.02f), r = thin * (0.94f + 0.12f * h);
                        ((j + k) % 3 == 0 ? shade : light).Tube(new[] { new Vector3(x, off, z), new Vector3(x + 0.02f, off, z), new Vector3(x + drum - 0.025f, off, z), new Vector3(x + drum - 0.005f, off, z) }, new[] { r * 0.86f, r, r, r * 0.86f }, 6);
                        if (j < 3) joints.Tube(new[] { new Vector3(x + drum - 0.03f, off, z), new Vector3(x + drum + 0.03f, off, z) }, new[] { r * 0.9f, r * 0.9f }, 6);
                        x += drum;
                    }
                }
                on.gameObject.AddComponent<OwnMeshes>();
                Forms.Put(on, "Basalt", light, rock);
                Forms.Put(on, "Dark Basalt", shade, dark);
                Forms.Put(on, "Joints", joints, Look.Glow(c, 1.8f));
                foreach (Transform t in on) if (t.name == "Edge") t.localScale = new Vector3(t.localScale.x, 0.014f, 0.05f);
            }, true);
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>
    /// The Lull's lights, coming in a ring: warm, soft and all alike, except that some are speaking. A speaking one is a husk
    /// of shell round a lit throat, opening as it talks, and as solid as rock; a silent one is only light, and you fly
    /// through it.
    /// </summary>
    public sealed class Callers : Hazard
    {
        const float Size = 0.23f, Joined = 26f;        // nearer than this they are on the line of fire, and stop shots
        static readonly string[] Words = { "Kestrel", "come home", "Ines", "Captain", "come in", "respond", "Outer Relay", "this way" };
        static readonly Color Red = new Color(1f, 0.2f, 0.1f);

        sealed class One { public float Angle, Beat; public bool Speaks; public Transform T, Glow; public Transform[] Shell; public MeshRenderer Throat, Halo; }
        readonly List<One> all = new List<One>();
        float left, speed, spin, age, next = 0.4f;
        int word;
        Color warm;
        Mesh plate, rim;

        public static Callers Create(Transform parent, float first, string who, float speed, float spin, Color warm)
        {
            var go = new GameObject("Callers");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<Callers>();
            v.speed = speed; v.spin = spin; v.warm = warm; v.left = SpawnZ / speed; v.word = Random.Range(0, Words.Length);
            // One plate of the husk: from its root behind, out round the side, to a hooked lip in front.
            var s = new Sculpt();
            s.Wedge(new Vector3(Size * 0.32f, 0f, 0.1f), new Vector3(Size * 0.8f, 0f, 0.02f), 0.05f, 0.105f, 0.03f, 0.05f);
            s.Wedge(new Vector3(Size * 0.72f, 0f, -0.02f), new Vector3(Size * 0.98f, 0f, -0.06f), 0.105f, 0.05f, 0.05f, 0.035f);
            s.Tube(new[] { new Vector3(Size * 0.92f, 0f, -0.05f), new Vector3(Size * 0.8f, 0f, -0.15f), new Vector3(Size * 0.5f, 0f, -0.2f), new Vector3(Size * 0.12f, 0f, -0.17f) }, new[] { 0.055f, 0.06f, 0.045f, 0f }, 5);      // folded in over the throat
            v.plate = s.Done("husk");
            v.rim = MeshKit.Arc(Size * 0.98f, Size * 1.04f, 0f, Tunnel.TwoPi, 26, 0.03f);
            for (int i = 0; i < who.Length; i++)
                if (who[i] != ' ') v.all.Add(v.Make(first + i * Tunnel.TwoPi / who.Length, who[i] == 'S', i));
            v.Draw();
            return v;
        }

        One Make(float angle, bool speaks, int i)
        {
            var o = new One { Angle = angle, Speaks = speaks, Beat = 6f + 1.3f * (i % 4) };
            o.T = Smith.Node(transform, speaks ? "Caller" : "Silent");
            o.Glow = MeshKit.Child(o.T, "Soft", Look.HaloCard, Look.Halo(warm, 1f), new Vector3(0f, 0f, speaks ? 0.12f : -0.05f), Vector3.zero, speaks ? 0.95f : 1.15f).transform;
            o.Halo = o.Glow.GetComponent<MeshRenderer>();
            if (!speaks)
            {
                MeshKit.Child(o.T, "Spark", MeshKit.Ico(0.045f, 1), Look.Glow(warm, 1.6f), Vector3.zero, Vector3.zero);
                return o;
            }
            // The red round it is what tells you it is there to be hit.
            MeshKit.Child(o.T, "Rim", rim, Look.Glow(Red, 2.2f), new Vector3(0f, 0f, 0.02f), Vector3.zero);
            Material shell = Skins.Grown(Surface.Hide, new Color(0.34f, 0.26f, 0.3f), 0.3f, 0.12f);
            o.Shell = new Transform[6];
            for (int k = 0; k < 6; k++)
            {
                o.Shell[k] = Smith.Node(o.T, "Shell");
                MeshKit.Child(o.Shell[k], "Plate", plate, shell, Vector3.zero, Vector3.zero);
            }
            o.Throat = MeshKit.Child(o.T, "Throat", MeshKit.Ico(Size * 0.42f, 2), Look.Glow(new Color(1f, 0.6f, 0.2f), 1.4f), new Vector3(0f, 0f, 0.05f), Vector3.zero).GetComponent<MeshRenderer>();
            return o;
        }

        float Z => left * speed;
        float AngleOf(One o, float at) => o.Angle - spin * at;

        void Draw()
        {
            float z = Z, scale = Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z))), near = Mathf.Clamp01((95f - z) / 40f), dim = PassDim(z);
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = Vector3.one * scale;
            foreach (One o in all)
            {
                float a = AngleOf(o, left), talk = o.Speaks ? Mathf.Abs(Mathf.Sin(age * o.Beat)) * (0.55f + 0.45f * Mathf.Sin(age * 2.3f + o.Beat)) : 0f;
                // They drift in from wide of the line of fire, and close up into their ring as they near.
                Vector3 wide = Entries.Drift(a, z) - Tunnel.Point(a, z);
                float full = Mathf.Lerp(1f, Mathf.Min(1.9f, Tunnel.RingRadius / scale * 0.75f), Mathf.Clamp01((z - Joined) / 30f));      // and no smaller for being far off than a thing that size should be
                o.T.localPosition = new Vector3(Mathf.Cos(a) + wide.x / scale, Mathf.Sin(a) + wide.y / scale + (o.Speaks ? 0.02f * talk : 0.03f * Mathf.Sin(age * 1.2f + o.Angle)), 0f);
                o.T.localScale = Vector3.one * full;
                Look.Fade(o.Halo, warm * ((o.Speaks ? 0.35f + 0.5f * talk : 0.75f) * dim), Color.black, Mathf.Min(near, 0.999f));
                if (!o.Speaks) continue;
                for (int k = 0; k < o.Shell.Length; k++) o.Shell[k].localRotation = Quaternion.Euler(0f, 0f, k * 60f + o.Beat * 40f) * Quaternion.Euler(0f, 6f - 34f * talk, 0f);
                Look.Fade(o.Throat, new Color(1f, 0.55f, 0.18f) * ((0.9f + 1.8f * talk) * dim), Color.black, 0.999f);
            }
        }

        public override void Tick(float dt, Game game)
        {
            left -= dt;
            age += dt;
            Draw();
            next -= dt;
            if (next <= 0f && Z < 75f && Z > 4f)
            {
                next = 0.38f;
                List<One> talkers = all.FindAll(o => o.Speaks);
                if (talkers.Count > 0)
                {
                    game.Popups.Add((talkers[word % talkers.Count].T.position, Words[word % Words.Length], 0.8f));
                    AudioHub.I.Play(Sfx.Flick, 0.3f, 0.4f + 0.08f * (word % 5));
                    word += 3;
                }
            }
            if (Cross(game, Z, Size * Tunnel.RingRadius * 0.8f) == Pass.Cleared) { game.AddScore(250, game.Player.Position); AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.2f); }
            if (Z < -12f) Remove();
        }

        bool Meets(Vector2 p, float hull, float at)
        {
            foreach (One o in all)
            {
                float a = AngleOf(o, at);
                if (o.Speaks && (p - new Vector2(Mathf.Cos(a), Mathf.Sin(a))).magnitude < Size + hull) return true;
            }
            return false;
        }

        protected override bool Touches(Vector2 p, float hull) => Meets(p, hull, left);
        public override bool Threatens(float angle, float within) => left < within && left > -0.12f && Meets(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), HullHalf / Tunnel.RingRadius + 0.01f, 0f);

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (Z > Joined || prevZ > Z || z < Z || !Meets(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.01f, left)) return false;
            Effects.I.Sparks(Tunnel.Point(angle, Z), Red, 2);
            return true;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>
    /// The Lull's set piece: Outer Relay out of the dust, its ring turning and its docking lights on, where it cannot be. It
    /// comes close enough to read the hull; then the lights go out section by section, and what goes by is a dark shape.
    /// </summary>
    public sealed class RelayMirage : Hazard
    {
        const float From = 172f, Seconds = 17f;
        const int Sectors = 16;
        readonly List<MeshRenderer> lights = new List<MeshRenderer>(), hull = new List<MeshRenderer>(), dock = new List<MeshRenderer>();
        static readonly Color Warm = new Color(1f, 0.72f, 0.36f), Shell = new Color(0.58f, 0.6f, 0.68f), Dull = new Color(0.32f, 0.33f, 0.41f), Trim = new Color(0.42f, 0.24f, 0.13f);
        Transform ring, dish;
        float age;
        int dark;

        public static RelayMirage Create(Transform parent)
        {
            var go = new GameObject("Outer Relay");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<RelayMirage>();
            f.Build();
            f.Place();
            return f;
        }

        void Put(Transform on, string name, Sculpt s, Color c, float tile) => hull.Add(Forms.Put(on, name, s, Skins.Of(Surface.Plate, c, tile, 0.12f)).GetComponent<MeshRenderer>());
        void Lit(Transform on, Sculpt s) => lights.Add(Forms.Put(on, "Lights", s, Look.Glow(Warm, 1.9f)).GetComponent<MeshRenderer>());

        void Build()
        {
            BuildSpine();
            // The ring the crew lives in: plated sectors with a gap of truss between, and two decks of windows.
            ring = Smith.Node(transform, "Ring");
            Sculpt sector = new Sculpt(), armour = new Sculpt(), truss = new Sculpt();
            for (int k = 0; k < Sectors; k++)
            {
                float a = k * Tunnel.TwoPi / Sectors, step = Tunnel.TwoPi / Sectors, mid = a + step * 0.5f;
                Sculpt on = k % 4 == 0 ? armour : sector;
                float w = k % 4 == 0 ? 2.1f : 1.6f;
                on.Wedge(Around.At(a + 0.03f, 17f, 3f), Around.At(mid, 17.3f, 3f), w, w, 1.9f, 2f).Wedge(Around.At(mid, 17.3f, 3f), Around.At(a + step - 0.03f, 17f, 3f), w, w, 2f, 1.9f);
                truss.Beam(Around.At(a - 0.05f, 15.8f, 2.2f), Around.At(a + 0.05f, 18.2f, 2.2f), 0.3f).Beam(Around.At(a - 0.05f, 18.2f, 2.2f), Around.At(a + 0.05f, 15.8f, 2.2f), 0.3f);
                armour.Box(Around.At(mid, 18.9f, 3f), new Vector3(0.7f, 2.6f, 1.6f), Quaternion.Euler(0f, 0f, mid * Mathf.Rad2Deg));
                var windows = new Sculpt();
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 9; i++)
                    {
                        if (Forms.Hash(k * 9 + i, row) < 0.22f) continue;
                        float t = a + step * (0.12f + 0.76f * i / 8f);
                        windows.Box(Around.At(t, 16.75f + row * 0.62f, 1.0f), new Vector3(0.24f, 0.36f, 0.24f), Quaternion.Euler(0f, 0f, t * Mathf.Rad2Deg));
                    }
                Lit(ring, windows);
            }
            for (int k = 0; k < 4; k++)              // four spokes, each a lift shaft in its bracing
            {
                float a = k * Mathf.PI * 0.5f + 0.4f;
                sector.Wedge(Around.At(a, 4.6f, 3f), Around.At(a, 15.6f, 3f), 0.75f, 0.6f, 0.75f, 0.6f);
                for (int s = -1; s <= 1; s += 2) truss.Beam(Around.At(a + s * 0.2f, 5f, 3.4f), Around.At(a + s * 0.02f, 15.4f, 3.4f), 0.24f);
                for (int i = 0; i < 6; i++) truss.Beam(Around.At(a - 0.16f + 0.02f * i, 5.6f + 1.7f * i, 3.4f), Around.At(a + 0.14f - 0.02f * i, 6.6f + 1.7f * i, 3.4f), 0.16f);
            }
            Put(ring, "Sectors", sector, Shell, 4f);
            Put(ring, "Armour", armour, Dull * 1.3f, 3f);
            Put(ring, "Truss", truss, Dull, 2f);
        }

        void BuildSpine()
        {
            Sculpt body = new Sculpt(), collar = new Sculpt(), mast = new Sculpt(), panel = new Sculpt(), windows = new Sculpt();
            // The spine lies along the lane, its docking end toward you: drums, collars, and four arms with berths.
            float[] z = { -9f, -7.6f, -7.4f, -3f, -2.8f, 0.6f, 0.8f, 6f, 6.2f, 13f }, r = { 1.7f, 2.4f, 3.3f, 3.5f, 4.6f, 4.8f, 3.6f, 3.4f, 2.4f, 1.8f };
            var p = new Vector3[z.Length];
            for (int i = 0; i < z.Length; i++) p[i] = new Vector3(0f, 0f, z[i]);
            body.Tube(p, r, 14);
            for (int k = 0; k < 14; k++) { float a = k * Tunnel.TwoPi / 14f; collar.Box(Around.At(a, 4.9f, -1.1f), new Vector3(0.5f, 1.2f, 2.6f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); if (k % 2 == 0) collar.Box(Around.At(a, 3.6f, -5.2f), new Vector3(0.4f, 0.9f, 3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            for (int k = 0; k < 26; k++) { float a = k * Tunnel.TwoPi / 26f; if (Forms.Hash(k, 77) > 0.25f) windows.Box(Around.At(a, 3.95f, -3f), new Vector3(0.42f, 0.3f, 0.3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); if (k % 2 == 0) windows.Box(Around.At(a, 2.1f, -7.55f), new Vector3(0.36f, 0.26f, 0.2f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            Lit(transform, windows);
            // The berth: a dark mouth with a lit sill.
            collar.Tube(new[] { new Vector3(0f, 0f, -9.1f), new Vector3(0f, 0f, -9.6f) }, new[] { 1.9f, 1.5f }, 10);
            MeshKit.Child(transform, "Berth", MeshKit.Prism(10, 1.15f, 0.2f), Look.Lit(new Color(0.02f, 0.02f, 0.03f)), new Vector3(0f, 0f, -9.65f), Vector3.zero);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                collar.Wedge(Around.At(a, 3.4f, -6f), Around.At(a, 9.2f, -6.8f), 0.7f, 0.45f, 0.6f, 0.4f);
                body.Box(Around.At(a, 9.6f, -7f), new Vector3(1.4f, 2.6f, 2f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                for (int i = 0; i < 4; i++)          // docking lights, port and starboard, run in along the arm
                {
                    MeshRenderer l = MeshKit.Child(transform, "Dock Light", MeshKit.Ico(0.26f, 1), Look.Glow(Mathf.Cos(a) < 0f ? new Color(1f, 0.14f, 0.1f) : new Color(0.15f, 1f, 0.4f), 2.2f), Around.At(a, 9.4f - 1.6f * i, -7.9f + 0.12f * i), Vector3.zero).GetComponent<MeshRenderer>();
                    dock.Add(l);
                }
            }
            // The mast, its yards, and the great dish; radiators off the far end.
            mast.Beam(new Vector3(0f, 3f, 3f), new Vector3(0f, 26f, 5f), 0.55f);
            for (int k = 0; k < 9; k++) mast.Beam(new Vector3(k % 2 == 0 ? -1f : 1f, 4f + 2.3f * k, 4f), new Vector3(k % 2 == 0 ? 1f : -1f, 6.3f + 2.3f * k, 4.2f), 0.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                mast.Beam(new Vector3(s * 1f, 4f, 4f), new Vector3(s * 0.7f, 24f, 5f), 0.26f).Beam(new Vector3(0f, 23f, 5f), new Vector3(s * 5.5f, 24.5f, 5f), 0.3f).Beam(new Vector3(s * 5.5f, 22f, 5f), new Vector3(s * 5.5f, 28f, 5f), 0.18f);
                for (int k = 0; k < 3; k++) panel.Box(new Vector3(s * (7.4f + 5.2f * k), -0.4f, 13.5f), new Vector3(4.7f, 7.5f, 0.3f), Quaternion.Euler(0f, s * 14f, 0f));
                mast.Beam(new Vector3(0f, -0.4f, 13f), new Vector3(s * 20f, -0.4f, 13.8f), 0.6f);
            }
            dish = Smith.Node(transform, "Dish", new Vector3(0f, 28f, 4f));
            Sculpt bowl = new Sculpt(), horn = new Sculpt();
            bowl.Lathe(new[] { new Vector2(0.3f, 1.6f), new Vector2(1.8f, 1.25f), new Vector2(3.4f, 0.5f), new Vector2(4.6f, -0.6f) }, 16, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            for (int k = 0; k < 3; k++) horn.Beam(Around.At(k * 2.09f, 3f, 0.4f), new Vector3(0f, 0f, -3.4f), 0.16f);
            horn.Lump(new Vector3(0f, 0f, -3.4f), Vector3.one * 0.5f, Quaternion.identity, 0f, 6, 4);
            Put(dish, "Bowl", bowl, Shell * 1.1f, 2.5f);
            Put(dish, "Horn", horn, Dull, 2f);
            Put(transform, "Spine", body, Shell, 4f);
            Put(transform, "Collars", collar, Dull * 1.3f, 2.4f);
            Put(transform, "Mast", mast, Dull, 2f);
            Put(transform, "Radiators", panel, Trim, 2.4f);
        }

        float K => age / Seconds;

        void Place()
        {
            // Slowly up out of the dust, a long look at it, then past on the left, well outside the ring.
            float z = Mathf.Lerp(From, 48f, Tunnel.EaseOut(K / 0.62f)) - 96f * Mathf.Pow(Mathf.Clamp01((K - 0.55f) / 0.45f), 2f);
            Vector3 bend = Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, z)) * 0.5f : Vector3.zero;
            transform.position = new Vector3(Mathf.Lerp(-7f, -39f, Tunnel.EaseInOut((K - 0.45f) / 0.5f)), 3f, z) + bend;
            transform.rotation = Quaternion.Euler(0f, Mathf.Lerp(-16f, 12f, K), 0f);      // never quite square to you, so its length shows
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            Place();
            ring.localRotation = Quaternion.Euler(0f, 0f, age * 9f);
            dish.localRotation = Quaternion.Euler(0f, 40f * Mathf.Sin(age * 0.5f), 0f);
            int off = Mathf.FloorToInt(lights.Count * Mathf.Clamp01((K - 0.5f) / 0.32f));
            while (dark < off)
            {
                lights[dark++].sharedMaterial = Look.Lit(new Color(0.03f, 0.03f, 0.05f));
                AudioHub.I.Play(Sfx.Hit, 0.35f, 0.35f);
            }
            for (int i = 0; i < dock.Count; i++)
            {
                bool on = K < 0.82f && Mathf.Repeat(age * 1.1f + (i % 4) * 0.2f, 1f) < 0.45f;      // running in, berth-ward
                if (dock[i].enabled != on) dock[i].enabled = on;
            }
            float left = 1f - 0.75f * Mathf.Clamp01((K - 0.55f) / 0.3f);
            if (left < 1f) foreach (MeshRenderer r in hull) Look.Fade(r, r.sharedMaterial.GetColor("_BaseColor"), r.sharedMaterial.GetColor("_EmissionColor"), left);
            if (K >= 1f) Remove();
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
