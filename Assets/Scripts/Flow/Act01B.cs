using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 6 to 10, the second half of act 1, THE RIM (RSG-T120, RSG-T125). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Each is built round one thing you can read before it
    /// kills: a sheet of ice that tips, dust that falls before the rock, a light that shows the mines for a moment.
    /// </summary>
    public static class Act01B
    {
        const float Twelve = Mathf.PI * 0.5f;

        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 6: return Act01A.Stage(6);      // built with the first half (RSG-T124)
                case 7: return WreckersGap();
                case 8: return SerpentCut();
                case 9: return LastBeacon();
                // 10  FURNACE GATE, boss GATE ENGINE (hand-made already, in Levels; a case here would replace it)
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<GateEngine>(10, "one great cannon that winds up and carries a single beam once right round the ring");
            BossCatalog.Add<Cormorant>(7, "a net of cable and scrap thrown through the ring, then hauled back through it");
            BossCatalog.Add<Plough>(8, "comes through as a blade filling the ring but for one notch");
            BossCatalog.Add<Stalker>(9, "a turning cone of light that wakes the mines lying in it");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);

        /// <summary>Something done at once, that nothing waits for.</summary>
        sealed class Now : Step
        {
            readonly Action<Game> what;
            public Now(Action<Game> what) { this.what = what; }
            public override IEnumerator Run(Game g) { what(g); yield break; }
        }

        /// <summary>A stage begun: its look from the script, its title and a capsule.</summary>
        static LevelDef Begin(int number)
        {
            Campaign.Stage s = Campaign.StageAt(number);
            var l = new LevelDef { Name = s.title, Subtitle = "Stage " + number, Theme = StageKit.ThemeOf(s) };
            l.Add(new BannerStep("STAGE " + number, s.title, 2.6f));
            l.Add(new PowerUpStep());
            return l;
        }

        // ---------------------------------------------------------------- 7

        static LevelDef WreckersGap()
        {
            LevelDef l = Begin(7);
            l.Theme.Background = new Color(0.05f, 0.07f, 0.15f);
            l.Theme.Fog = new Color(0.12f, 0.17f, 0.31f);
            l.Theme.Rock = new Color(0.17f, 0.17f, 0.18f);      // old dirty ice: what is in the lane has to stand out from it
            l.Theme.RailBend = 0.75f;
            ObstacleLook steel = ObstacleLook.Of(7, Skin.Slab);
            steel.Edge = new Color(0.5f, 0.12f, 0.07f);
            // Flat: level but for a lean. Tip: comes in level, then its far end swings up over the half you are on. Wheel: a long one that turns.
            Hazard Flat(Game g, float lean, float off, float speed) => IceTable.Create(g.HazardRoot, Twelve + lean, off, 24f, 0f, 0f, speed);
            Hazard Tip(Game g, float lean, float speed) => IceTable.Create(g.HazardRoot, g.Player.Angle + lean, -0.4f, 28f, 1.75f, 0f, speed);
            Hazard Wheel(Game g, float spin, float length, float speed) => IceTable.Create(g.HazardRoot, g.Player.Angle, -0.22f, length, 0f, spin, speed);
            // A stripped hull on a tow line, across the lane.
            Hazard Tow(Game g, float tilt, float off, float speed, float turn = 0f) => Carcass(g.HazardRoot, steel, tilt, off, turn, speed);

            l.Add(new Now(g => Roadside.Create(g.HazardRoot, 7, 8, 30f, Wrecks.Cradle)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "SSSSSSSSSSSS", Streams = 3, SpinTurns = 1.9f, EnterTime = 2.1f, SpawnGap = 0.11f, DiveEvery = 2.1f, DiveTime = 1.5f, FireEvery = 99f, TimeLimit = 13f }));
            l.Add(new BannerStep("", "Loose ring ice - go over or under", 2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Flat(g, 0f, 0.2f, 32f))
                .Add(2f, g => Flat(g, 0.9f, -0.2f, 33f)));
            l.Add(new BannerStep("", "Sheets tipping - roll before they cross you", 2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Tip(g, 0f, 31f))
                .Add(3.4f, g => Tip(g, 0.25f, 33f))
                .Add(3.1f, g => Tip(g, -0.25f, 34f)));
            l.Add(new BannerStep("", "This one is turning - hold your half", 1.8f));
            l.Add(new TogetherStep(
                new HazardStep().Add(1.2f, g => Wheel(g, 0.75f, 62f, 32f)).Add(4.8f, g => Wheel(g, -0.85f, 62f, 32f)),
                new WaveStep(new WaveSpec { Pattern = "S2SS2SS2SS2S", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.3f, FormationSpin = 0.4f, DiveEvery = 2.2f, FireEvery = 2.8f, ShotSpeed = 15f, TimeLimit = 15f })));
            // The moment: the ice below thins to nothing, and the planet is right there.
            l.Add(new BannerStep("", "Ice thinning - planet surface directly below", 1.8f));
            l.Add(new TogetherStep(
                Do(0f, g => WeatherBelow.Create(g.HazardRoot, 16f)),
                new HazardStep().Add(5.6f, g => Tow(g, 0.25f, 0.42f, 27f)).Add(2.4f, g => Flat(g, 0.5f, 0.2f, 30f)).Add(3f, g => Tip(g, 0f, 31f))));
            StageKit.Breather(l, "Clear lane - free points", 2f, 14);
            l.Add(new BannerStep("", "Towed wreckage - keep clear of the hulls", 1.8f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Tow(g, -0.5f, -0.45f, 31f))
                .Add(1.7f, g => Tow(g, 1.1f, 0.1f, 32f, 0.5f))
                .Add(1.9f, g => Tow(g, 0.2f, 0.45f, 32f)));
            l.Add(new BannerStep("", "The whole ring plane is tilting", 1.6f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Tip(g, 0f, 35f))
                .Add(1.8f, g => Flat(g, 1.3f, 0.2f, 36f))
                .Add(1.5f, g => Tip(g, 0.3f, 36f))
                .Add(2f, g => Wheel(g, 1f, 48f, 35f))
                .Add(2.7f, g => Tip(g, -0.2f, 37f))
                .Add(1.8f, g => Flat(g, -0.8f, -0.2f, 38f))
                .Add(1.5f, g => Tip(g, 0f, 38f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GS2SGS2SGS2SGS2S", Streams = 4, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.4f, FormationSpin = 0.45f, DiveEvery = 1.9f, DiveTime = 1.6f, FireEvery = 2.4f, ShotSpeed = 16f, TimeLimit = 18f }));
            StageKit.BossFight(l, 7, "Armed salvage ship closing");
            return l;
        }

        /// <summary>What the wreckers leave of a warship, on its way out of the lane: keel, frames, and the plates not worth
        /// taking. A bar right across the ring; its cut edges are what shows red.</summary>
        static Obstacle Carcass(Transform parent, ObstacleLook look, float tilt, float off, float turn, float speed)
        {
            const float Half = 0.23f;
            var along = new Vector2(Mathf.Cos(tilt), Mathf.Sin(tilt));
            Vector2 mid = new Vector2(-along.y, along.x) * off;
            Obstacle o = Obstacle.Create(parent, "Stripped Hull", look, speed, 0.42f, 350);
            o.Bar(mid - along * 2.3f, mid + along * 2.3f, Half, t => new Obstacle.Pose { Turn = -turn * Mathf.Clamp(t, 0f, 4f), Warn = Mathf.Clamp01(1.5f - t) });
            return o.Dress((on, k) =>
            {
                Act01A.Weld(on, "gap-frames", Skins.Grown(Surface.Plate, new Color(0.3f, 0.21f, 0.17f), 0.5f, 0.12f), s =>
                {
                    s.Box(new Vector3(0f, 0f, 0.04f), new Vector3(4.6f, 0.1f, 0.16f));
                    for (int i = 0; i < 4; i++) { Vector2 c = new Vector2(i % 2 * 2 - 1, i / 2 * 2 - 1) * 0.165f; s.Beam(new Vector3(-2.3f, c.x, c.y * 0.9f), new Vector3(2.3f, c.x, c.y * 0.9f), 0.045f); }
                    for (int i = 0; i < 19; i++)
                    {
                        float x = (i - 9) * 0.25f;
                        for (int e = 0; e < 8; e++)
                        {
                            float a = (e + 0.5f) * Tunnel.TwoPi / 8f, b = (e + 1.5f) * Tunnel.TwoPi / 8f;
                            if (i % 3 != 0 && e % 4 == i % 4) continue;       // frames cut away
                            s.Beam(new Vector3(x, Mathf.Cos(a) * Half, Mathf.Sin(a) * 0.21f), new Vector3(x, Mathf.Cos(b) * Half, Mathf.Sin(b) * 0.21f), 0.036f);
                        }
                    }
                });
                Act01A.Weld(on, "gap-plates", Skins.Grown(Surface.Plate, new Color(0.24f, 0.28f, 0.36f), 0.42f, 0.12f), s =>
                {
                    for (int i = 0; i < 26; i++)
                    {
                        int e = i * 5 % 8;
                        float a = (e + 1f) * Tunnel.TwoPi / 8f, x = (i - 12.5f) * 0.178f, n = i * 7 % 5;
                        if (n == 0f) continue;
                        s.Box(new Vector3(x, Mathf.Cos(a) * 0.212f, Mathf.Sin(a) * 0.2f), new Vector3(0.24f + 0.05f * n, 0.165f, 0.022f), Quaternion.Euler(90f - a * Mathf.Rad2Deg, 0f, 0f));
                    }
                });
                Act01A.Weld(on, "gap-guts", Skins.Grown(Surface.Plate, new Color(0.12f, 0.12f, 0.14f), 0.3f, 0.05f), s =>
                {
                    for (int i = 0; i < 9; i++) s.Tube(new[] { new Vector3((i - 4) * 0.5f - 0.2f, 0.06f * (i % 3 - 1), 0f), new Vector3((i - 4) * 0.5f, 0.05f, -0.05f), new Vector3((i - 4) * 0.5f + 0.24f, 0.04f * (i % 2), 0f) }, new[] { 0.07f, 0.1f, 0.06f }, 7);
                });
                for (int i = -1; i <= 1; i += 2) WreckFire.On(on, new Vector3(i * (0.55f + 0.3f * off), 0.05f, -0.16f), 1.1f);
            }, true);
        }

        // ---------------------------------------------------------------- 8

        static LevelDef SerpentCut()
        {
            LevelDef l = Begin(8);
            l.Theme.Background = new Color(0.12f, 0.065f, 0.06f);
            l.Theme.Fog = new Color(0.32f, 0.18f, 0.13f);
            l.Theme.Rock = new Color(0.8f, 0.45f, 0.32f);
            l.Theme.FogEnd = 170f;
            ObstacleLook rock = ObstacleLook.Of(8, Skin.Stone);
            // Where it falls: across the ring from -1, the left, to 1.
            Hazard Fall(Game g, float x, float warn = 2.7f) => Rockfall.Create(g.HazardRoot, x, warn);
            Hazard OnYou(Game g, float warn = 2.7f) => Rockfall.Create(g.HazardRoot, Mathf.Clamp(Mathf.Cos(g.Player.Angle), -0.92f, 0.92f), warn);

            l.Add(new Now(g => Roadside.Create(g.HazardRoot, 8, 8, 30f, Wrecks.Cliffworks)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "PPPPPPPPPP", Streams = 2, SpinTurns = 1.4f, DiveEvery = 2.4f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Dust falls first - move off that line", 2f));
            l.Add(new HazardStep().Add(0.1f, g => OnYou(g, 3.1f)).Add(1.8f, g => OnYou(g, 2.9f)).Add(1.6f, g => OnYou(g)).Add(1.4f, g => OnYou(g)));
            l.Add(new BannerStep("", "Two falls - stay between them", 1.8f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Fall(g, -0.72f)).Add(0f, g => Fall(g, 0.72f))
                .Add(1.7f, g => Fall(g, 0f))
                .Add(1.5f, g => Fall(g, -0.72f)).Add(0f, g => Fall(g, 0.72f)));
            l.Add(new TogetherStep(
                new HazardStep().Add(1.5f, g => OnYou(g)).Add(2.6f, g => OnYou(g)).Add(2.4f, g => Fall(g, 0f)).Add(2.4f, g => OnYou(g)).Add(2.2f, g => OnYou(g)),
                new WaveStep(new WaveSpec { Pattern = "PWPPWPPWPPWP", Streams = 3, SpinTurns = -1.5f, FormationSpin = 0.3f, DiveEvery = 2.3f, FireEvery = 2.8f, ShotSpeed = 15f, TimeLimit = 16f })));
            // The gorge is choked (RSG-T309): the first has a way round, the second only what you dig.
            l.Add(new BannerStep("", "The gorge is choked - shoot your way through", 2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Digs.Fall(g, 32f, Digs.Ways(Digs.Open(g.Player.Angle + 1.5f), Digs.Weak(g.Player.Angle - 1.2f)), Digs.Crystals(g.Player.Angle)))
                .Add(3.4f, g => Digs.Fall(g, 32f, Digs.Ways(Digs.Weak(g.Player.Angle + 1.1f)), Digs.Capsule(g.Player.Angle - 0.8f))));
            // The moment: five bends in five seconds, the last with a freighter jammed in it.
            l.Add(new BannerStep("", "Five blind bends - follow the survey marks", 1.9f));
            l.Add(FiveBends(rock));
            StageKit.Breather(l, "Through - free points", -1.6f);
            l.Add(new BannerStep("", "The wall is coming down", 1.6f));
            l.Add(new HazardStep()
                // Along the ring from left to right, and back.
                .Add(0.1f, g => Fall(g, -0.9f)).Add(0.55f, g => Fall(g, -0.45f)).Add(0.55f, g => Fall(g, 0f)).Add(0.55f, g => Fall(g, 0.45f)).Add(0.55f, g => Fall(g, 0.9f))
                .Add(1.5f, g => Fall(g, 0.9f)).Add(0.5f, g => Fall(g, 0.45f)).Add(0.5f, g => Fall(g, 0f)).Add(0.5f, g => Fall(g, -0.45f)).Add(0.5f, g => Fall(g, -0.9f))
                .Add(1.5f, g => Fall(g, -0.72f)).Add(0f, g => Fall(g, 0.72f)).Add(1.15f, g => Fall(g, 0f)).Add(1.15f, g => Fall(g, -0.72f)).Add(0f, g => Fall(g, 0.72f)).Add(1.15f, g => Fall(g, 0f))
                .Add(1.2f, g => OnYou(g, 2.4f)).Add(0.9f, g => OnYou(g, 2.4f)).Add(0.9f, g => OnYou(g, 2.4f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BPPWPPBPPWPP", Streams = 4, SpinTurns = 1.6f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 1.9f, FireEvery = 2.3f, ShotSpeed = 16f, TimeLimit = 20f }));
            StageKit.BossFight(l, 8, "Something is clearing the lane");
            return l;
        }

        /// <summary>
        /// Five spurs of rock from alternate walls, a second apart, each taking more than half the ring, with the lost pilot's
        /// survey mark burnt into it. The last bend is choked by a freighter that didn't make it.
        /// </summary>
        static HazardStep FiveBends(ObstacleLook rock)
        {
            var step = new HazardStep();
            step.Add(0f, g => { if (Railscape.I != null) Railscape.I.SpeedScale = 1.35f; return null; });
            for (int i = 0; i < 4; i++)
            {
                int n = i;
                step.Add(i == 0 ? 0.1f : 1f, g => Spur(g.HazardRoot, rock, n % 2 == 0 ? 1f : -1f, 0.4f, n));
            }
            step.Add(1.35f, g => CrashedFreighter(g.HazardRoot, rock));
            step.Add(3.3f, g => { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; return null; });
            return step;
        }

        static Material Cliff(Color c, float dark) => Skins.Grown(Surface.Rock, Color.Lerp(c, new Color(1f, 0.6f, 0.42f), 0.2f) * dark, 0.95f, 0.1f);

        /// <summary>A buttress out of the right wall (side 1) or the left. It reaches this far past the middle.</summary>
        static Obstacle Spur(Transform parent, ObstacleLook look, float side, float past, int seed)
        {
            const float Wide = 1.9f;
            float mid = side * (Wide * 0.5f - past);
            // Built upward, so its own +y is to the left: the way through past a spur on the right.
            Obstacle o = Obstacle.Create(parent, "Bend", look, 36f, 0.42f, 300);
            o.Bar(new Vector2(mid, -1.7f), new Vector2(mid, 1.7f), Wide * 0.5f);
            return o.Dress((on, k) =>
            {
                foreach (Transform c in on) if (c.name == "End" || (c.name == "Edge" && c.localPosition.y * side < 0f)) c.localScale = Vector3.zero;
                // Strata of the gorge, each a broken slab: x runs up the wall, y across it. The nearer courses stand proud.
                for (int i = 0; i < 11; i++)
                {
                    float x = (i - 5) * 0.33f, jag = 0.05f * Mathf.Sin(i * 2.6f + seed);
                    Transform s = MeshKit.Child(on, "Stratum", Stones.Mesh(0.5f, 2, 0.16f, i % 5 + seed), Cliff(look.Body, i % 3 == 0 ? 0.62f : i % 3 == 1 ? 0.46f : 0.34f), new Vector3(x, side * (jag - 0.06f), 0.05f * (i % 2)), new Vector3(0f, 0f, 4f * Mathf.Sin(i * 1.7f + seed))).transform;
                    s.localScale = new Vector3(0.5f, Wide * 1.02f, 0.66f);
                }
                for (int i = 0; i < 7; i++)
                {
                    Transform s = MeshKit.Child(on, "Buttress", Stones.Mesh(0.5f, 1, 0.24f, i + seed * 3), Cliff(look.Body, i % 2 == 0 ? 0.52f : 0.38f), new Vector3((i - 3) * 0.52f, -side * (0.3f + 0.16f * (i % 3)), -0.2f), new Vector3(i * 40f, 0f, i * 25f)).transform;
                    s.localScale = Vector3.one * (0.5f + 0.12f * (i % 3));
                }
                // The survey mark: an arrow to the clear side. +y is the way past a spur on the right.
                Act01A.Weld(on, "bend-mark-" + side, Look.Glow(new Color(0.2f, 0.75f, 1f), 1.3f), s =>
                {
                    float w = side;
                    Vector3 P(float x, float y) => new Vector3(x, w * y + w * 0.22f, -0.52f);
                    for (int i = 0; i < 3; i++) for (int e = -1; e <= 1; e += 2) s.Beam(P(e * 0.17f, 0.2f * i), P(0f, 0.2f * i + 0.17f), 0.035f);
                    s.Beam(P(0f, -0.4f), P(0f, 0.12f), 0.03f);
                });
            }, true);
        }

        /// <summary>A freighter driven into the last bend and wedged from wall to wall, still burning: over it or under it.</summary>
        static Obstacle CrashedFreighter(Transform parent, ObstacleLook look)
        {
            const float Lean = 0.16f, Half = 0.27f;
            var along = new Vector2(Mathf.Cos(Lean), Mathf.Sin(Lean));
            Obstacle o = Obstacle.Create(parent, "Crashed Freighter", look, 30f, 0.5f, 900);
            // It grinds where it hangs.
            o.Bar(-along * 1.35f, along * 1.35f, Half, t => new Obstacle.Pose { Swing = 0.02f * Mathf.Sin(t * 5f), Warn = Mathf.Clamp01(1.6f - t) });
            // The two walls it is stuck between.
            o.Bar(new Vector2(-1.55f, -1.4f), new Vector2(-1.55f, 1.4f), 0.4f).Bar(new Vector2(1.55f, -1.4f), new Vector2(1.55f, 1.4f), 0.4f);
            return o.Dress((on, k) =>
            {
                if (k > 0)
                {
                    // Only the inner side of each wall can be met.
                    foreach (Transform c in on) if (c.name == "End" || (c.name == "Edge" && c.localPosition.y * (k == 1 ? -1f : 1f) < 0f)) c.localScale = Vector3.zero;
                    for (int i = 0; i < 8; i++)
                        MeshKit.Child(on, "Wall", Stones.Mesh(0.5f, 2, 0.2f, i % 5 + k * 3), Cliff(look.Body, i % 2 == 0 ? 0.56f : 0.38f), new Vector3((i - 3.5f) * 0.4f, 0f, 0.05f), new Vector3(0f, 0f, i * 9f - 30f)).transform.localScale = new Vector3(0.62f, 0.95f, 0.8f);
                    return;
                }
                // x runs from the tail to the nose, y up. The hull is broken aft of the bridge: bare frames there, and fire.
                Act01A.Weld(on, "freighter-hull", Skins.Grown(Surface.Plate, new Color(0.27f, 0.3f, 0.33f), 0.55f, 0.12f), s =>
                {
                    s.Tube(new[] { new Vector3(-0.12f, -0.02f, 0f), new Vector3(-0.2f, -0.02f, 0f), new Vector3(-1.1f, -0.03f, 0f), new Vector3(-1.32f, -0.03f, 0f) }, new[] { 0.19f, 0.225f, 0.235f, 0.17f }, 8);
                    s.Tube(new[] { new Vector3(0.22f, -0.04f, 0f), new Vector3(0.3f, -0.03f, 0f), new Vector3(0.85f, -0.02f, 0f), new Vector3(1.2f, -0.06f, 0f), new Vector3(1.38f, -0.1f, 0f) }, new[] { 0.18f, 0.225f, 0.235f, 0.15f, 0.05f }, 8);
                    for (int i = 0; i < 5; i++) s.Box(new Vector3(-1.02f + i * 0.2f, 0.0f, -0.215f), new Vector3(0.17f, 0.3f, 0.05f), Quaternion.Euler(0f, 0f, i % 2 * 3f));
                    for (int i = 0; i < 3; i++) s.Box(new Vector3(0.42f + i * 0.19f, -0.05f, -0.215f), new Vector3(0.16f, 0.24f, 0.05f), Quaternion.Euler(0f, 0f, -2f * i));
                    s.Box(new Vector3(0.62f, 0.2f, 0f), new Vector3(0.36f, 0.12f, 0.26f)).Box(new Vector3(0.56f, 0.245f, 0f), new Vector3(0.2f, 0.05f, 0.34f));
                });
                Act01A.Weld(on, "freighter-cargo", Skins.Grown(Surface.Plate, new Color(0.42f, 0.17f, 0.1f), 0.4f, 0.12f), s =>
                {
                    for (int i = 0; i < 4; i++) s.Box(new Vector3(-1.02f + i * 0.215f, 0.185f, -0.04f), new Vector3(0.19f, 0.15f, 0.3f), Quaternion.Euler(0f, 0f, i == 3 ? -16f : i));
                    s.Box(new Vector3(-0.6f, -0.225f, 0f), new Vector3(1.1f, 0.06f, 0.24f));
                });
                Act01A.Weld(on, "freighter-frames", Skins.Grown(Surface.Plate, new Color(0.15f, 0.14f, 0.14f), 0.4f, 0.05f), s =>
                {
                    for (int i = 0; i < 4; i++)
                        for (int e = 0; e < 8; e++)
                        {
                            float a = (e + 0.5f) * Tunnel.TwoPi / 8f, b = (e + 1.5f) * Tunnel.TwoPi / 8f, x = -0.1f + i * 0.1f;
                            if ((e + i) % 4 != 0) s.Beam(new Vector3(x, Mathf.Cos(a) * 0.215f, Mathf.Sin(a) * 0.2f), new Vector3(x, Mathf.Cos(b) * 0.215f, Mathf.Sin(b) * 0.2f), 0.024f);
                        }
                    for (int i = 0; i < 5; i++) s.Beam(new Vector3(-0.22f, 0.17f - i * 0.085f, -0.08f * (i % 2)), new Vector3(0.3f, 0.12f - i * 0.07f, -0.06f * (i % 3)), 0.02f);
                    s.Lathe(new[] { new Vector2(0.09f, 0f), new Vector2(0.16f, 0.16f) }, 9, new Vector3(-1.3f, -0.02f, 0f), Quaternion.Euler(0f, 0f, 90f));
                });
                Act01A.Weld(on, "freighter-lights", Look.Glow(new Color(1f, 0.62f, 0.22f), 1.5f), s =>
                {
                    for (int i = 0; i < 6; i++) if (i != 2) s.Box(new Vector3(0.48f + i * 0.055f, 0.2f, -0.135f), new Vector3(0.036f, 0.022f, 0.01f));
                    for (int i = 0; i < 7; i++) if (i % 3 != 1) s.Box(new Vector3(-1.05f + i * 0.11f, -0.13f, -0.243f), new Vector3(0.03f, 0.022f, 0.01f));
                });
                for (int i = 0; i < 3; i++) WreckFire.On(on, new Vector3(-0.08f + 0.14f * i, 0.06f - 0.07f * i, -0.18f), 1.7f);
            }, true);
        }

        // ---------------------------------------------------------------- 9

        static LevelDef LastBeacon()
        {
            LevelDef l = Begin(9);
            l.Theme.Background = new Color(0.022f, 0.032f, 0.06f);
            l.Theme.Fog = new Color(0.05f, 0.078f, 0.14f);
            l.Theme.Rock = new Color(0.46f, 0.52f, 0.6f);
            // Ten places round the ring, the first where you are: M a mine, . a way through.
            Hazard Drift(Game g, string who, float speed = 26f, float spin = 0f, float turn = 0f) => DarkMines.Create(g.HazardRoot, g.Player.Angle + turn, who, speed, spin);

            l.Add(new Now(g => { Beacon.Create(g.HazardRoot); Roadside.Create(g.HazardRoot, 9, 7, 36f, Wrecks.Drifter); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "NNNNNNNNNN", Streams = 2, SpinTurns = 1.2f, EnterTime = 3f, DiveEvery = 2.6f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Mines - they only show in the beam", 2.2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Drift(g, "M...M.....", 23f))
                .Add(2.4f, g => Drift(g, "MM...MM...", 23f))
                .Add(2.4f, g => Drift(g, "MMM..MMM..", 24f)));
            l.Add(new BannerStep("", "Remember where they were when the light moves on", 2f));
            l.Add(new TogetherStep(
                new HazardStep().Add(1f, g => Drift(g, "MM.MM.MM..")).Add(3f, g => Drift(g, "MMM.MMM.M.")).Add(3f, g => Drift(g, "M.MMM.MMM.")).Add(3f, g => Drift(g, "MMMM.MMMM.")),
                new WaveStep(new WaveSpec { Pattern = "NXNNXNNXNNXN", Streams = 3, SpinTurns = -1.2f, EnterTime = 3f, FormationSpin = 0.22f, DiveEvery = 2.5f, FireEvery = 2.9f, ShotSpeed = 14.5f, TimeLimit = 17f })));
            // The moment: everyone who ever steered for it.
            l.Add(new BannerStep("", "Wrecks ahead - every bow points at the beacon", 2f));
            l.Add(Do(0f, g => GraveShips.Create(g.HazardRoot)));
            StageKit.Breather(l, "Clear lane - free points", 1.4f, 14);
            l.Add(new BannerStep("", "The whole lane is mined", 1.7f));
            l.Add(new HazardStep()
                // A way through that winds round, then one that jumps across.
                .Add(0.1f, g => Drift(g, "MM.MMMMMMM", 28f)).Add(0.8f, g => Drift(g, ".MMMMMMMMM", 28f, 0f, 0.25f)).Add(0.8f, g => Drift(g, "MM.MMMMMMM", 28f)).Add(0.8f, g => Drift(g, ".MMMMMMMMM", 28f, 0f, -0.25f))
                .Add(2.2f, g => Drift(g, "MMMM..MMMM", 29f)).Add(2.4f, g => Drift(g, "MMMMMM.MM.", 29f, 0.3f)).Add(2.3f, g => Drift(g, "MM.MMMM.MM", 30f, -0.35f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "XNNXNNXNNXNNXN", Streams = 4, SpinTurns = 1.4f, TwoRings = true, EnterTime = 2.9f, FormationSpin = 0.28f, DiveEvery = 2.1f, FireEvery = 2.4f, ShotSpeed = 16f, TimeLimit = 19f }));
            StageKit.BossFight(l, 9, "The beacon is moving");
            return l;
        }
    }

    // ================================================================ what stands beside the lane

    /// <summary>
    /// Places outside the course, one after another down both sides, riding the rail at the scenery's own pace and along its
    /// bends. They all start behind the veil and go round again from there. Nothing here is near enough to touch.
    /// </summary>
    public sealed class Roadside : MonoBehaviour
    {
        /// <summary>Builds the n-th place on its node and says where across the way it stands.</summary>
        public delegate Vector2 Builder(Transform on, int n, float side);

        sealed class Stop { public Transform T; public Vector2 At; public float Z; }
        const float First = 146f, Gone = -34f;
        static readonly int Ride = Shader.PropertyToID("_RailRide");
        readonly List<Stop> stops = new List<Stop>();
        float flown, span;
        int level;

        public static void Create(Transform parent, int seed, int count, float apart, Builder build)
        {
            var go = new GameObject("Roadside");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<Roadside>();
            r.level = Game.I.LevelIndex;
            r.span = Mathf.Max(count * apart, First - Gone);
            r.flown = Shader.GetGlobalVector(Ride).x;
            for (int i = 0; i < count; i++)
            {
                var s = new Stop { T = new GameObject("Place").transform, Z = First + i * apart };
                s.T.SetParent(go.transform, false);
                s.At = build(s.T, i + seed, i % 2 == 0 ? 1f : -1f);
                r.stops.Add(s);
            }
            r.LateUpdate();
        }

        void OnDestroy() => Wrecks.Release(gameObject);

        void LateUpdate()
        {
            if (Game.I == null || Game.I.State == Game.Mode.Title || Game.I.LevelIndex != level) { Destroy(gameObject); return; }
            float now = Shader.GetGlobalVector(Ride).x, step = Mathf.Clamp(now - flown, 0f, 6f);
            flown = now;
            foreach (Stop s in stops)
            {
                s.Z -= step;
                if (s.Z < Gone) s.Z += span;
                Vector3 bend = Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, s.Z)) : Vector3.zero;
                s.T.position = new Vector3(s.At.x, s.At.y, s.Z) + bend;
            }
        }
    }

    /// <summary>A place on something wrecked that burns as it comes by.</summary>
    public sealed class WreckFire : MonoBehaviour
    {
        float size, wait;

        public static void On(Transform on, Vector3 at, float size)
        {
            var t = new GameObject("Fire").transform;
            t.SetParent(on, false);
            t.localPosition = at;
            t.gameObject.AddComponent<WreckFire>().size = size;
        }

        void Update()
        {
            wait -= Time.deltaTime;
            Vector3 p = transform.position;
            if (wait > 0f || p.z > 95f || p.z < -6f) return;
            wait = 0.05f;
            Vfx.I.Burn(p, size * Mathf.Clamp(transform.lossyScale.x / Tunnel.RingRadius, 0.3f, 1f), Random.Range(0.1f, 0.85f));
        }
    }

    /// <summary>A cutting torch at work: it stops and starts, throwing sparks.</summary>
    public sealed class CuttingTorch : MonoBehaviour
    {
        float wait;
        MeshRenderer glow;

        public static void On(Transform on, Vector3 at)
        {
            MeshRenderer r = MeshKit.Child(on, "Torch", Look.HaloCard, Halo, at, Vector3.zero, 5f).GetComponent<MeshRenderer>();
            r.gameObject.AddComponent<CuttingTorch>().glow = r;
        }

        static Material halo;
        static Material Halo => halo != null ? halo : halo = Look.Halo(new Color(0.55f, 0.8f, 1f), 1f);

        void Update()
        {
            Vector3 p = transform.position;
            bool on = Mathf.PerlinNoise(Time.time * 1.3f, transform.localPosition.x) > 0.42f;
            float near = Mathf.Clamp01((105f - p.z) / 30f);
            glow.enabled = on && near > 0f;
            if (!glow.enabled) return;
            Look.Fade(glow, new Color(0.55f, 0.8f, 1f) * (near * Random.Range(0.4f, 0.9f)), Color.black, 0.999f);
            wait -= Time.deltaTime;
            if (wait > 0f || p.z > 80f || p.z < -4f) return;
            wait = 0.09f;
            Effects.I.Sparks(p, new Color(1f, 0.75f, 0.4f), 2);
        }
    }

    /// <summary>Dead ships and the places built round them, for all three stages.</summary>
    static class Wrecks
    {
        static readonly string[] Warships = { "GalacticLeopard", "VoidWhale", "ForceBadger", "CraizanStar", "StriderOx" };
        static readonly Color[] Paint = { new Color(0.27f, 0.29f, 0.33f), new Color(0.33f, 0.19f, 0.15f), new Color(0.2f, 0.27f, 0.31f), new Color(0.35f, 0.32f, 0.26f) };
        static readonly Color Dark = new Color(0.12f, 0.12f, 0.14f);

        /// <summary>Give back the meshes made for this alone. A fleet hull's are the pack's own, and stay.</summary>
        public static void Release(GameObject root)
        {
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<MeshRenderer>();
                if (f.sharedMesh == null || f.sharedMesh.name != f.name || (r != null && r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("fleet-"))) continue;
                UnityEngine.Object.Destroy(f.sharedMesh);
            }
        }

        /// <summary>A dead warship, bow along +z: a painted hull where the pack is here, or one of polygons.</summary>
        public static Transform Hull(Transform on, int seed, float length)
        {
            Transform t = Fleet.Make(on, Warships[(seed % 5 + 5) % 5], seed * 3 + 1, seed % 3 == 0 ? Livery.Red : seed % 3 == 1 ? Livery.Grey : Livery.Blue, length, 0f);
            return t != null ? t : Hulk(on, seed, length * 0.11f, length);
        }

        /// <summary>A dead ship of polygons, bow along +z, broad across its beam and this long: plated hull, sprung armour, a
        /// hole amidships with the frames showing, a broken bridge, and burnt-out drives.</summary>
        public static Transform Hulk(Transform on, int seed, float broad, float length, bool bare = false)
        {
            Transform t = new GameObject("Hulk").transform;
            t.SetParent(on, false);
            float w = broad, h = length * 0.5f;
            Color paint = Paint[(seed % 4 + 4) % 4];
            Sculpt hull = new Sculpt(), dark = new Sculpt(), armour = new Sculpt();
            int kind = seed % 3, sides = kind == 1 ? 8 : 6;
            // Two halves of the hull with the frames between them.
            float cut = h * (kind == 0 ? 0.1f : -0.12f), gap = h * 0.13f;
            hull.Tube(new[] { new Vector3(0f, 0f, -h * 0.84f), new Vector3(0f, 0f, -h * 0.6f), new Vector3(0f, 0f, cut - gap) }, new[] { w * 0.7f, w, w * 0.94f }, sides);
            hull.Tube(new[] { new Vector3(0f, 0f, cut + gap), new Vector3(0f, 0f, h * 0.45f), new Vector3(0f, -w * 0.1f, h * 0.8f), new Vector3(0f, -w * 0.2f, h) }, new[] { w * 0.9f, w * 0.86f, w * 0.46f, 0f }, sides);
            for (int i = 0; i < 3; i++)
                for (int e = 0; e < 8; e++)
                {
                    if ((e + i * 3 + seed) % 5 == 0) continue;
                    float a = e * Tunnel.TwoPi / 8f, b = (e + 1) * Tunnel.TwoPi / 8f, z = cut + (i - 1) * gap * 0.62f, r = w * 0.86f;
                    dark.Beam(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z), new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, z), w * 0.1f);
                }
            for (int i = 0; i < 4; i++) { float a = i * 1.7f + seed; dark.Beam(new Vector3(Mathf.Cos(a) * w * 0.6f, Mathf.Sin(a) * w * 0.6f, cut - gap * 1.4f), new Vector3(Mathf.Cos(a + 0.4f) * w * 0.55f, Mathf.Sin(a + 0.4f) * w * 0.55f, cut + gap * 1.3f), w * 0.12f); }
            // Armour in courses, a few plates sprung.
            for (int i = 0; i < 14; i++)
            {
                float a = (i * 5 % 8 + 0.5f) * Tunnel.TwoPi / 8f, z = Mathf.Lerp(-h * 0.7f, h * 0.5f, i / 13f);
                if (Mathf.Abs(z - cut) < gap * 1.4f) continue;
                float lift = i % 4 == 0 ? 1.06f : 0.95f;
                armour.Box(new Vector3(Mathf.Cos(a) * w * lift, Mathf.Sin(a) * w * lift, z), new Vector3(w * 0.12f, w * 0.72f, h * 0.17f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg) * Quaternion.Euler(0f, i % 4 == 0 ? 9f : 0f, 0f));
            }
            // Bridge, and a stub of mast; bare hulls have lost theirs.
            if (!bare) armour.Box(new Vector3(0f, w * 1.12f, -h * 0.34f), new Vector3(w * 0.7f, w * 0.5f, h * 0.2f)).Box(new Vector3(0f, w * 1.42f, -h * 0.38f), new Vector3(w * 1.1f, w * 0.2f, h * 0.08f));
            if (!bare) dark.Beam(new Vector3(0f, w * 1.4f, -h * 0.42f), new Vector3(w * 0.25f, w * 2.1f, -h * 0.5f), w * 0.07f);
            for (int i = 0; i < (kind == 1 ? 4 : 3); i++)
            {
                float a = i * Tunnel.TwoPi / (kind == 1 ? 4f : 3f) + 0.5f;
                dark.Lathe(new[] { new Vector2(w * 0.24f, 0f), new Vector2(w * 0.34f, h * 0.16f) }, 9, new Vector3(Mathf.Cos(a) * w * 0.42f, Mathf.Sin(a) * w * 0.42f, -h * 0.82f), Quaternion.Euler(-90f, 0f, 0f));
            }
            if (kind == 2 && !bare) for (int s = -1; s <= 1; s += 2) armour.Box(new Vector3(s * w * 1.25f, 0f, -h * 0.3f), new Vector3(w * 1f, w * 0.12f, h * 0.36f), Quaternion.Euler(0f, s * -18f, s * 8f));
            Forms.Put(t, "Hull", hull, Skins.Of(Surface.Plate, paint, 3f, 0.05f));
            Forms.Put(t, "Armour", armour, Skins.Of(Surface.Plate, paint * 0.72f, 2.2f, 0.05f));
            Forms.Put(t, "Frames", dark, Skins.Of(Surface.Plate, Dark, 1.6f, 0.03f));
            return t;
        }

        /// <summary>The wreckers' yard: a warship held in a breaking frame between the sheets of ice, work lights on it and torches going.</summary>
        public static Vector2 Cradle(Transform on, int n, float side)
        {
            float len = 26f + 7f * (n % 3), w = len * 0.2f;
            Transform ship = Hull(on, n, len);
            ship.localRotation = Quaternion.Euler(4f * (n % 3 - 1), n % 2 == 0 ? 168f : 12f, side * 12f);
            Sculpt frame = new Sculpt(), lights = new Sculpt();
            for (int i = 0; i < 3; i++)
            {
                float z = (i - 1) * len * 0.34f, x = -side * w * 1.15f;
                // Open arches round the hull, their feet toward the ice.
                frame.Beam(new Vector3(x, -w * 1.2f, z), new Vector3(x, w * 1.05f, z), 0.7f).Beam(new Vector3(-x, -w * 1.2f, z), new Vector3(-x, w * 1.05f, z), 0.7f);
                frame.Beam(new Vector3(x * 1.15f, w * 1.05f, z), new Vector3(-x * 1.15f, w * 1.05f, z), 0.8f);
                frame.Beam(new Vector3(x, w * 0.5f, z), new Vector3(x * 0.4f, w * 1.05f, z), 0.35f).Beam(new Vector3(-x, w * 0.5f, z), new Vector3(-x * 0.4f, w * 1.05f, z), 0.35f);
                lights.Box(new Vector3(x * 1.02f, w * 0.86f, z - 0.5f), new Vector3(1.1f, 0.35f, 0.3f)).Box(new Vector3(-x * 0.3f, w * 0.96f, z - 0.5f), new Vector3(1.1f, 0.3f, 0.3f));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                frame.Beam(new Vector3(s * w * 1.15f, w * 1.05f, -len * 0.5f), new Vector3(s * w * 1.15f, w * 1.05f, len * 0.5f), 0.5f);
                frame.Beam(new Vector3(s * w * 1.15f, -w * 1.1f, -len * 0.44f), new Vector3(s * w * 1.15f, -w * 1.1f, len * 0.44f), 0.5f);
            }
            // A crane rail along the top with its hook down on the job.
            frame.Box(new Vector3(0f, w * 1.2f, len * 0.1f), new Vector3(w * 1.1f, 1.1f, 2f)).Beam(new Vector3(0f, w * 1.1f, len * 0.1f), new Vector3(0f, w * 0.4f, len * 0.1f), 0.16f);
            Forms.Put(on, "Breaking Frame", frame, Skins.Of(Surface.Hazard, new Color(0.3f, 0.24f, 0.12f), 3f, 0.08f));
            Forms.Put(on, "Work Lights", lights, Look.Glow(new Color(1f, 0.85f, 0.55f), 1.7f));
            CuttingTorch.On(on, new Vector3(-side * w * 0.6f, w * 0.25f, -len * 0.2f));
            CuttingTorch.On(on, new Vector3(-side * w * 0.5f, -w * 0.4f, len * 0.16f));
            return new Vector2(side * (30f + 4f * (n % 3)), (n % 2 == 0 ? 1f : -1f) * 2.5f);
        }

        /// <summary>Serpent Cut: an old survey rig on the gorge wall, landing over landing on rusted braces with a hoist, or a ship that hit the wall.</summary>
        public static Vector2 Cliffworks(Transform on, int n, float side)
        {
            if (n % 3 == 2)
            {
                // Nose down in the river bed, its back broken.
                Transform ship = Hull(on, n, 30f);
                ship.localRotation = Quaternion.Euler(28f, side * 40f, side * 24f);
                WreckFire.On(on, new Vector3(-side * 2f, 3.5f, -2f), 14f);
                return new Vector2(side * 11f, -20.5f);
            }
            Sculpt rust = new Sculpt(), lights = new Sculpt();
            for (int i = 0; i < 6; i++)
            {
                float y = (i - 2.5f) * 4.1f, z = (i * 5 % 3 - 1) * 4f, deep = 13f + 2.5f * (i * 7 % 3);
                rust.Box(new Vector3(side * (deep * 0.5f - 2.4f - (i % 2)), y + 2f, z), new Vector3(deep + 0.6f, 0.4f, 10f + 2f * (i % 3)));
                rust.Beam(new Vector3(-side * (1.6f + i % 2), y - 1.8f, z - 4f), new Vector3(side * 5f, y - 5f, z - 4f), 0.5f);
                lights.Box(new Vector3(-side * (2.3f + i % 2), y + 2.4f, z - 5f), new Vector3(0.4f, 0.4f, 0.4f));
            }
            // The hoist: a mast up the face, its cage hanging over the drop.
            rust.Beam(new Vector3(-side * 2.6f, -20f, 7f), new Vector3(-side * 2.6f, 15f, 7f), 0.9f).Beam(new Vector3(side * 6f, 15f, 7f), new Vector3(-side * 5f, 15f, 7f), 0.9f).Beam(new Vector3(-side * 2.6f, 9f, 7f), new Vector3(-side * 5f, 15f, 7f), 0.4f);
            rust.Beam(new Vector3(-side * 4.6f, 15f, 7f), new Vector3(-side * 4.6f, -6f, 7f), 0.14f).Box(new Vector3(-side * 4.6f, -7f, 7f), new Vector3(1.8f, 2.4f, 1.8f));
            for (int i = 0; i < 5; i++) rust.Tube(new[] { new Vector3(-side * 1.6f, -18f + i * 0.2f, -7f - i), new Vector3(-side * 1.8f, 0f, -7.3f - i), new Vector3(-side * 1.2f, 12f, -7f - i) }, new[] { 0.35f, 0.35f, 0.35f }, 6);
            lights.Box(new Vector3(-side * 4.6f, -5.6f, 6f), new Vector3(1.2f, 0.25f, 0.2f)).Box(new Vector3(-side * 5f, 15.6f, 7f), new Vector3(0.6f, 0.6f, 0.6f));
            Forms.Put(on, "Steelwork", rust, Skins.Of(Surface.Plate, new Color(0.3f, 0.15f, 0.1f), 2.5f, 0.05f));
            Forms.Put(on, "Lamps", lights, Look.Glow(new Color(1f, 0.55f, 0.18f), 2f));
            return new Vector2(side * 18.5f, 1f + 3f * (n % 2));
        }

        /// <summary>Last Beacon: a ship adrift in the dark, its bow already round toward the light.</summary>
        public static Vector2 Drifter(Transform on, int n, float side)
        {
            Transform ship = Hull(on, n, 20f + 6f * (n % 3));
            ship.localRotation = Quaternion.Euler(3f * (n % 3 - 1), -side * 13f, n * 47f);
            if (n % 2 == 0) MeshKit.Child(on, "Last Lamp", MeshKit.Octa(0.3f, 0.3f, 0.3f), Look.Glow(new Color(1f, 0.2f, 0.1f), 2.2f), new Vector3(-side * 2.6f, 1.6f, -4f), Vector3.zero);
            float a = n * 2.4f;
            return new Vector2(side * (22f + 6f * (n % 3)), 11f * Mathf.Sin(a));
        }
    }

    // ================================================================ what only these stages have

    /// <summary>
    /// Wreckers' Gap: a sheet of ring ice through the tunnel, wall to wall, that takes a while to pass. It may lie still, turn
    /// slowly as it goes by, or come in level and then tip, its far end swinging up through the whole of one half.
    /// </summary>
    public sealed class IceTable : Hazard
    {
        const float Thick = 0.085f, Wide = 15f, From = 128f, TipFor = 0.95f;
        static readonly Color Hot = new Color(1f, 0.17f, 0.12f), Pale = new Color(0.9f, 0.96f, 1f), Sand = new Color(0.72f, 0.7f, 0.64f), Shade = new Color(0.6f, 0.68f, 0.82f);
        float normal, off, length, ramp, spin, speed, front;
        bool told, passed;
        Transform slab;
        MeshRenderer[] glow;

        /// <summary>normal: the way its face looks, at the moment it arrives. off: how far that way its front edge stands from the
        /// middle, the ring being 1; ramp: how much further its far end does, once it has tipped.</summary>
        public static IceTable Create(Transform parent, float normal, float off, float length, float ramp, float spin, float speed)
        {
            var go = new GameObject("Ice Table");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<IceTable>();
            t.normal = normal; t.off = off; t.length = length; t.ramp = ramp; t.spin = spin; t.speed = speed; t.front = From;
            t.Build();
            t.Place();
            return t;
        }

        void Build()
        {
            slab = new GameObject("Slab").transform;
            slab.SetParent(transform, false);
            var kits = new[] { new MeshKit(), new MeshKit(), new MeshKit() };
            int nx = 11, nz = Mathf.Max(5, Mathf.RoundToInt(length / 2.9f));
            float dx = Wide * 2f / nx, dz = length / nz, h = Thick * Tunnel.RingRadius;
            // Floes frozen together: they share corners knocked well out of square, and no two stand the same height.
            var corner = new Vector3[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int k = 0; k <= nz; k++)
                {
                    bool side = i == 0 || i == nx, end = k == 0 || k == nz;
                    corner[i, k] = new Vector3(i * dx - Wide + (side ? 0f : dx * Random.Range(-0.38f, 0.38f)), 0f, k * dz + (end ? 0f : dz * Random.Range(-0.38f, 0.38f)));
                }
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    Vector3[] at = { corner[i, k], corner[i + 1, k], corner[i + 1, k + 1], corner[i, k + 1] };
                    Vector3 c = (at[0] + at[1] + at[2] + at[3]) * 0.25f;
                    float up = h * Random.Range(0.65f, 1.7f);
                    Vector3 lean = new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f));
                    var rim = new Vector3[4]; var top = new Vector3[4]; var low = new Vector3[4];
                    for (int n = 0; n < 4; n++)
                    {
                        rim[n] = c + (at[n] - c) * 0.975f;
                        Vector3 to = c + (at[n] - c) * Random.Range(0.6f, 0.9f) + lean;
                        float own = up * Random.Range(0.8f, 1.15f);
                        top[n] = to + Vector3.up * own; low[n] = to + Vector3.down * own;
                    }
                    MeshKit m = kits[(i * 5 + k * 3 + (i * k) % 2) % 7 < 3 ? 0 : (i * 3 + k * 5) % 9 == 0 ? 2 : 1];
                    m.Quad(top[0], top[1], top[2], top[3], Vector3.up);
                    m.Quad(low[0], low[1], low[2], low[3], Vector3.down);
                    for (int j = 0; j < 4; j++)
                    {
                        int n = (j + 1) % 4;
                        Vector3 outward = (rim[j] + rim[n]) * 0.5f - c;
                        m.Quad(rim[j], rim[n], top[n], top[j], outward + Vector3.up);
                        m.Quad(rim[j], rim[n], low[n], low[j], outward + Vector3.down);
                    }
                }
            Color[] tone = { Pale, Shade, Sand };
            for (int i = 0; i < 3; i++) MeshKit.Make("Floes", kits[i].Build("floes"), Skins.Of(Surface.Ice, tone[i] * 0.52f, 5f, 0.2f), slab);
            // The cracks between them, and the broken front edge, glow: all of it cuts.
            var hot = new List<MeshRenderer>();
            hot.Add(MeshKit.Child(slab, "Cracks", MeshKit.Box(new Vector3(Wide * 1.97f, 0.12f, length * 0.985f)), Look.Glow(Hot, 1.3f), new Vector3(0f, 0f, length * 0.5f), Vector3.zero).GetComponent<MeshRenderer>());
            for (int i = 0; i < 17; i++)
                hot.Add(MeshKit.Child(slab, "Tooth", MeshKit.Pyramid(4, 0.42f, 1.5f + 0.7f * (i * 7 % 3)), Look.Glow(Hot, 2.4f), new Vector3((i - 8) * Wide / 8.3f, 0f, 0.5f), new Vector3(-90f, 0f, 0f)).GetComponent<MeshRenderer>());
            hot.Add(MeshKit.Child(slab, "Lip", MeshKit.Box(new Vector3(Wide * 2f, 0.16f, 0.2f)), Look.Glow(Hot, 2.4f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>());
            glow = hot.ToArray();
        }

        // Everything about where it is, this long from now.
        float Front(float later) => front - speed * later;
        float Normal(float later) => normal - spin * Front(later) / speed;
        float Tipped(float later) => ramp * Tunnel.EaseInOut(1f - (Front(later) / speed - 0.75f) / TipFor);
        float OffAt(float z, float later) => off + Tipped(later) * Mathf.Clamp01((z - Front(later)) / length);

        bool Hits(Vector2 p, float hull, float later)
        {
            float f = Front(later);
            if (f > 0.7f || f + length < -0.7f) return false;
            float a = Normal(later), rise = Tipped(later) * Tunnel.RingRadius / length;
            return Mathf.Abs(p.x * Mathf.Cos(a) + p.y * Mathf.Sin(a) - OffAt(0f, later)) < Thick * Mathf.Sqrt(1f + rise * rise) + hull;
        }

        void Place()
        {
            float a = Normal(0f);
            var n = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            slab.position = n * (off * Tunnel.RingRadius) + new Vector3(0f, 0f, front);
            slab.rotation = Quaternion.LookRotation(n * (Tipped(0f) * Tunnel.RingRadius) + Vector3.forward * length, n);
        }

        public override void Tick(float dt, Game game)
        {
            front -= speed * dt;
            Place();
            if (!told && ramp != 0f && front / speed < 0.75f + TipFor)
            {
                told = true;
                AudioHub.I.Play(Sfx.Boom, 0.8f, 0.55f);
                AudioHub.I.Play(Sfx.Warning, 0.5f, 1.2f);
                Effects.I.Debris(slab.position, Pale, 8, 1.4f);
                Juice.I.Shake(0.15f);
            }
            float beat = told ? 0.8f + 0.5f * Mathf.Sin(front * 0.9f) : 0.75f, dim = front < 2f ? 0.55f : 1f;
            foreach (MeshRenderer r in glow) Look.Fade(r, Hot * (r.name == "Cracks" ? 1.3f : 2.5f) * beat * dim, Color.black, 0.999f);
            PlayerShip ship = game.Player;
            if (front < 0.7f && front + length > -0.7f)
            {
                if (Random.value < dt * 14f) Effects.I.Sparks(Tunnel.Ring(Random.value * Tunnel.TwoPi) * 1.5f, Pale, 2);
                if (ship.Alive && Hits((Vector2)ship.Position / Tunnel.RingRadius, HullHalf / Tunnel.RingRadius, 0f)) { passed = true; game.PlayerCrash(); }
            }
            else if (!passed && front + length < 0f)
            {
                passed = true;
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.8f);
                if (ship.Alive) game.AddScore(300, ship.Position);
            }
            if (front + length < -22f) Remove();
        }

        public override bool Threatens(float angle, float within)
        {
            if (Front(within) > 0.7f || front + length < -0.7f) return false;
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (float t = 0f; t <= within; t += 0.05f) if (Hits(p, HullHalf / Tunnel.RingRadius + 0.03f, t)) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (z < front || prevZ > front + length) return false;
            float turn = Normal(0f);
            var n = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
            float Side(Vector3 p) => Vector2.Dot(p, n) - OffAt(p.z, 0f) * Tunnel.RingRadius;
            float was = Side(a), now = Side(b), half = Thick * Tunnel.RingRadius;
            if (was * now > 0f && Mathf.Abs(now) > half) return false;
            Effects.I.Sparks(b, Pale, 2);
            return true;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>
    /// Wreckers' Gap's set piece: the lower sheet of ice thins away and the planet comes up under the lane, its whole lit face
    /// sliding by, near enough to watch the storms flash. It borrows the scenery's own planet and ice and puts them back.
    /// </summary>
    public sealed class WeatherBelow : Hazard
    {
        static readonly Vector3 Up = new Vector3(-10f, 15f, -56f);
        readonly List<MeshRenderer> ice = new List<MeshRenderer>();
        readonly List<Transform> face = new List<Transform>();
        readonly List<MeshRenderer> flashes = new List<MeshRenderer>();
        float seconds, age, bolt;
        Transform planet;

        public static WeatherBelow Create(Transform parent, float seconds)
        {
            var go = new GameObject("Weather Below");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WeatherBelow>();
            w.seconds = seconds;
            if (Railscape.I != null)
                foreach (Transform t in Railscape.I.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "Planet") { w.planet = t; foreach (Transform c in t) w.face.Add(c); }
                    else if (t.name == "Floe" && t.localPosition.y < 0f && Mathf.Abs(t.localPosition.x) < 60f) { var r = t.GetComponent<MeshRenderer>(); if (r != null) w.ice.Add(r); }
                    else if (t.name == "Berg") { var r = t.GetComponent<MeshRenderer>(); if (r != null) w.ice.Add(r); }
                }
            Material flash = Look.Halo(new Color(0.75f, 0.85f, 1f), 1f);
            for (int i = 0; i < 9; i++)
                w.flashes.Add(MeshKit.Child(go.transform, "Lightning", Look.HaloCard, flash, Vector3.zero, Vector3.zero, 1f).GetComponent<MeshRenderer>());
            foreach (MeshRenderer r in w.flashes) r.enabled = false;
            return w;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            if (age > seconds + 4f || planet == null) { Remove(); return; }
            bool open = age < seconds - 2f;
            // Only ice still hidden behind the veil comes or goes; what is in sight flies on by.
            foreach (MeshRenderer r in ice)
                if (r != null && r.enabled == open && r.transform.position.z > 124f) r.enabled = !open;
            float k = Tunnel.EaseInOut(age / 5f) * (1f - Tunnel.EaseInOut((age - seconds + 1f) / 4.5f));
            Vector3 slide = new Vector3(0f, 0f, -14f * Tunnel.EaseInOut((age - 4f) / 8f));
            foreach (Transform t in face) if (t != null) t.localPosition = (Up + slide) * k;
            if (Railscape.I != null) Railscape.I.SpeedScale = 1f + 0.7f * k;
            bolt -= dt;
            for (int i = 0; i < flashes.Count; i++)
            {
                MeshRenderer f = flashes[i];
                if (bolt <= 0f && !f.enabled && k > 0.5f)
                {
                    // Somewhere on the near face: down and ahead from the camera until it meets the cloud.
                    bolt = Random.Range(0.12f, 0.6f);
                    Vector3 eye = new Vector3(0f, 0f, Tunnel.CameraZ), way = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(-0.75f, -0.3f), 1f).normalized, centre = planet.position + face[0].localPosition, d = eye - centre;
                    float b = Vector3.Dot(d, way), q = b * b - d.sqrMagnitude + 150.5f * 150.5f;
                    if (q <= 0f) break;
                    f.transform.position = eye + way * (-b - Mathf.Sqrt(q) - 1f);
                    f.transform.localScale = new Vector3(Random.Range(9f, 22f), Random.Range(4f, 9f), 1f);
                    f.enabled = true;
                    f.transform.localEulerAngles = new Vector3(0f, 0f, Random.Range(-20f, 20f));
                    break;
                }
                if (!f.enabled) continue;
                if (Random.value < dt * 5f) { f.enabled = false; continue; }
                Look.Fade(f, new Color(0.7f, 0.8f, 1f) * (Mathf.PerlinNoise(age * 22f, i * 3.7f) * 1.1f * k), Color.black, 0.999f);
            }
        }

        void OnDestroy()
        {
            foreach (MeshRenderer r in ice) if (r != null) r.enabled = true;
            foreach (Transform t in face) if (t != null) t.localPosition = Vector3.zero;
            if (Railscape.I != null) Railscape.I.SpeedScale = 1f;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>
    /// Serpent Cut: a slice of cliff lets go. Dust streams straight down through the ring first; then the boulders come down the
    /// same line, through the top of the ring and the bottom. Stand to one side of it.
    /// </summary>
    public sealed class Rockfall : Hazard
    {
        const float Half = 0.27f, Pace = 22f, Drop = 34f, Deep = 2.2f;
        const int Rocks = 8, Puffs = 16, Grit = 16;
        static readonly Color Dust = new Color(1f, 0.74f, 0.42f), Stone = new Color(0.95f, 0.66f, 0.46f), Hot = new Color(1f, 0.24f, 0.06f);
        static Material puff;       // one for all of them; each is tinted by itself
        float x, left;
        bool creaked, landed;
        readonly Transform[] rocks = new Transform[Rocks], grit = new Transform[Grit], puffs = new Transform[Puffs];
        readonly MeshRenderer[] puffR = new MeshRenderer[Puffs];
        readonly float[] at = new float[Rocks];

        public static Rockfall Create(Transform parent, float x, float warn)
        {
            var go = new GameObject("Rockfall");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<Rockfall>();
            r.x = x; r.left = warn;
            for (int i = 0; i < Rocks; i++)
            {
                r.at[i] = (i - 3.2f) * 3.6f;
                float size = Random.Range(1.45f, 2.05f);
                r.rocks[i] = MeshKit.Child(go.transform, "Boulder", Stones.Mesh(1f, 2, 0.26f, i), Skins.Grown(Surface.Rock, i % 3 == 0 ? Stone * 0.42f : Stone * 0.58f, 0.9f, 0.12f), Vector3.zero, Random.insideUnitSphere * 180f, size).transform;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 way = Random.onUnitSphere;
                    Transform c = MeshKit.Child(r.rocks[i], "Crack", MeshKit.Octa(0.05f, 0.55f, 0.16f), Look.Glow(Hot, 1.9f), way * 0.95f, Vector3.zero).transform;
                    c.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, k * 50f);
                }
                r.rocks[i].gameObject.SetActive(false);
            }
            if (puff == null) puff = Look.Cloud(Dust, false);
            for (int i = 0; i < Puffs; i++) { r.puffs[i] = MeshKit.Child(go.transform, "Dust", Look.CloudCard(i), puff, Vector3.zero, Vector3.zero, 1f).transform; r.puffR[i] = r.puffs[i].GetComponent<MeshRenderer>(); }
            for (int i = 0; i < Grit; i++) r.grit[i] = MeshKit.Child(go.transform, "Grit", MeshKit.Pyramid(4, 0.11f, 1.5f), Look.Lit(Dust * 0.8f, 0.3f), Vector3.zero, Vector3.zero).transform;
            r.Draw();
            return r;
        }

        float Z => left * Pace;

        void Draw()
        {
            float z = Z, scale = Mathf.Lerp(1f, Tunnel.ConeRadius(Mathf.Clamp(z, 0f, 90f)) / Tunnel.RingRadius, 0.6f), show = Mathf.Clamp01((70f - z) / 25f) * Mathf.Clamp01(1.4f + left * 2f);
            float mid = x * Tunnel.RingRadius, tall = 34f;
            for (int i = 0; i < Puffs; i++)
            {
                float h = i * 0.618f % 1f, y = 17f - Mathf.Repeat(-left * (13f + 5f * h) + i * 7.3f, tall);
                puffs[i].localPosition = new Vector3((mid + (h - 0.5f) * 2.8f + 0.4f * Mathf.Sin(left * 3f + i)) * scale, y * scale, z);
                puffs[i].localScale = new Vector3(1.9f + 1.1f * h, 3.6f + 1.8f * h, 1f) * scale;
                Look.Fade(puffR[i], new Color(Dust.r * 0.8f, Dust.g * 0.74f, Dust.b * 0.72f, 0.7f * show * Mathf.Clamp01((17f - Mathf.Abs(y)) / 6f)), Color.black, 0.999f);
            }
            for (int i = 0; i < Grit; i++)
            {
                float h = i * 0.414f % 1f, y = 17f - Mathf.Repeat(-left * (24f + 9f * h) + i * 5.1f, tall);
                grit[i].localPosition = new Vector3((mid + (h - 0.5f) * 3f) * scale, y * scale, z + (h - 0.5f));
                grit[i].localScale = Vector3.one * (scale * show * (0.7f + 0.6f * h));
            }
            for (int i = 0; i < Rocks; i++)
            {
                float y = at[i] + left * Drop;
                bool on = left < 1.15f && y > -30f;
                if (rocks[i].gameObject.activeSelf != on) rocks[i].gameObject.SetActive(on);
                if (!on) continue;
                rocks[i].localPosition = new Vector3((mid + 0.55f * Mathf.Sin(i * 2.1f)) * scale, y * scale, z);
            }
        }

        public override void Tick(float dt, Game game)
        {
            left -= dt;
            Draw();
            for (int i = 0; i < Rocks; i++) rocks[i].Rotate(dt * (90f + 20f * i), dt * 60f, 0f, Space.Self);
            if (!creaked && left < 1.6f) { creaked = true; AudioHub.I.Play(Sfx.Boom, 0.35f, 0.5f); }
            if (!landed && left < 0.12f)
            {
                landed = true;
                AudioHub.I.Play(Sfx.BigBoom, 0.45f, 0.8f);
                Juice.I.Shake(0.22f);
                for (int s = -1; s <= 1; s += 2) Effects.I.Debris(new Vector3(x * 8f, s * 8f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x)), 0f), Stone, 5, 1.2f);
            }
            if (Cross(game, Z, Deep) == Pass.Cleared) game.AddScore(150, game.Player.Position);
            if (left < -0.75f) Remove();
        }

        protected override bool Touches(Vector2 p, float hull) => Mathf.Abs(p.x - x) < Half + hull;
        public override bool Threatens(float a, float within) => left < within + 0.1f && left > -0.12f && Mathf.Abs(Mathf.Cos(a) - x) < Half + HullHalf / Tunnel.RingRadius + 0.02f;

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (prevZ > Z || z < Z || left > 1f) return false;
            foreach (Transform r in rocks)
                if (r.gameObject.activeSelf && ((Vector2)(r.position - b)).magnitude < r.localScale.x) { Effects.I.Sparks(b, Dust, 2); return true; }
            return false;
        }
    }

    /// <summary>
    /// The last beacon, dead ahead for the whole of its stage: a black tower nobody built on a tumbling rock, its lens at the vanishing
    /// point and one broad beam going round the tunnel like the hand of a clock. When the fight comes, the rock is empty.
    /// </summary>
    public sealed class Beacon : MonoBehaviour
    {
        public const float Half = 0.42f;        // of the beam, radians
        const float Far = 230f, Near = 86f, Turns = 1.9f;
        static readonly Color Light = new Color(1f, 0.9f, 0.62f);
        public static Beacon I { get; private set; }
        /// <summary>Where the beam points round the ring.</summary>
        public float Angle { get; private set; } = 2f;
        /// <summary>How fast it turns, radians a second; a set piece may slow it.</summary>
        public float Rate { get; set; } = Turns;

        Transform rock, tower, beam, head;
        MeshRenderer glass;
        MeshRenderer[] shafts;
        MeshRenderer flare;
        Material shaft;
        float age, gone;
        int level;

        public static void Create(Transform parent)
        {
            if (I != null) Destroy(I.gameObject);
            var go = new GameObject("Last Beacon");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<Beacon>();
            I.level = Game.I.LevelIndex;
            I.Build();
            I.Update();
        }

        /// <summary>1 with the beam full on this angle, fading to 0 at its edges.</summary>
        public static float On(float angle)
        {
            if (I == null || I.gone > 0f) return 0f;
            return Tunnel.EaseInOut((Half * 1.15f - Mathf.Abs(Tunnel.Delta(I.Angle, angle))) / 0.2f);
        }

        void Build()
        {
            rock = new GameObject("Rock").transform;
            rock.SetParent(transform, false);
            Color stone = new Color(0.2f, 0.24f, 0.3f);
            Material grey = Skins.Of(Surface.Rock, stone, 9f, 0.08f), dark = Skins.Of(Surface.Rock, stone * 0.65f, 7f, 0.06f);
            MeshKit.Child(rock, "Isle", Stones.Mesh(9f, 3, 0.16f, 4), grey, new Vector3(0f, -27f, 3f), Vector3.zero).transform.localScale = new Vector3(1.7f, 1.05f, 1.1f);
            for (int i = 0; i < 9; i++)
            {
                // Crags round the foot of the tower, all leaning in to it.
                float a = Mathf.PI * (0.06f + 0.11f * i), r = 10.5f + 2.5f * (i * 5 % 3);
                Transform c = MeshKit.Child(rock, "Crag", MeshKit.Pyramid(5, 2f + i % 3, 7f + 4f * (i * 7 % 3)), i % 2 == 0 ? grey : dark, new Vector3(Mathf.Cos(a) * r * 1.25f, -27f + Mathf.Sin(a) * 8.4f, 1f - 3f * (i % 2)), new Vector3(0f, i * 50f, (Mathf.Cos(a) > 0f ? 1f : -1f) * 12f)).transform;
                c.localScale = new Vector3(1f, 1f, 0.8f);
            }
            // Ships that came too close.
            for (int i = 0; i < 3; i++)
            {
                Transform w = new GameObject("Stranded").transform;
                w.SetParent(rock, false);
                w.localPosition = new Vector3((i - 1) * 9.5f + 2f, -17.6f - 1.6f * Mathf.Abs(i - 1), -7f);
                w.localRotation = Quaternion.Euler(-34f, (1 - i) * 42f, i * 60f);
                Wrecks.Hulk(w, i + 2, 1.05f, 9.5f);
            }
            tower = new GameObject("Tower").transform;
            tower.SetParent(transform, false);
            // The same thing you will fight, its legs folded down its sides.
            Stalker.Trunk(tower, 7.4f);
            Stalker.Folded(tower, 7.4f);
            head = new GameObject("Head").transform;
            head.SetParent(tower, false);
            Stalker.Lens(head, 7.4f, out glass, out _);
            SkyDome.Landmark(transform);
            flare = MeshKit.Child(transform, "Flare", Look.HaloCard, Look.Halo(Light, 0.6f), new Vector3(0f, 0f, -4f), Vector3.zero, 26f).GetComponent<MeshRenderer>();
            beam = new GameObject("Beam").transform;
            beam.SetParent(transform.parent, false);
            shaft = Look.Particle(1f);
            shaft.SetFloat("_Cull", 0f);
            shafts = new[] { Shaft(Half, 0.34f), Shaft(Half * 0.55f, 0.3f), Shaft(Half * 0.2f, 0.22f) };
        }

        /// <summary>A flat fan of light from the lamp (z = 1) out through the ring and past the camera, brightest along its middle.</summary>
        MeshRenderer Shaft(float half, float bright)
        {
            MeshRenderer r = MeshKit.Make("Shaft", Stalker.Fan(half, bright), shaft, beam).GetComponent<MeshRenderer>();
            return r;
        }

        void Update()
        {
            if (Game.I == null || Game.I.State == Game.Mode.Title || Game.I.LevelIndex != level) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            age += dt;
            if (Game.I.Boss != null) gone += dt;
            Angle = Tunnel.Wrap(Angle + Rate * dt);
            float z = Mathf.Lerp(Far, Near, Tunnel.EaseOut(age / 30f)) + gone * 14f;
            transform.position = new Vector3(0f, 0f, z);
            rock.localRotation = Quaternion.Euler(4f * Mathf.Sin(age * 0.3f), age * 1.5f, 5f * Mathf.Sin(age * 0.23f));
            tower.localRotation = Quaternion.Euler(0f, 0f, 1.5f * Mathf.Sin(age * 0.23f));
            head.localRotation = Quaternion.Euler(0f, 0f, Angle * Mathf.Rad2Deg);
            Look.Fade(glass, Light * 1.1f, Light * 0.9f, 0.999f);
            if (tower.gameObject.activeSelf == gone > 0f) tower.gameObject.SetActive(gone <= 0f);
            float on = Mathf.Clamp01(age / 3f) * Mathf.Clamp01(1f - gone * 3f);
            beam.gameObject.SetActive(on > 0f);
            flare.enabled = on > 0f;
            // The lamp flares as the beam comes round over you.
            float you = Game.I.Player != null && Game.I.Player.Alive ? On(Game.I.Player.Angle) : 0f;
            Look.Fade(flare, Light * ((0.45f + 0.75f * you) * on), Color.black, 0.999f);
            flare.transform.localScale = Vector3.one * (16f + 14f * you);
            beam.position = new Vector3(0f, 0f, 0f);
            beam.localScale = new Vector3(Tunnel.RingRadius, Tunnel.RingRadius, z);
            beam.localRotation = Quaternion.Euler(0f, 0f, Angle * Mathf.Rad2Deg);
            foreach (MeshRenderer s in shafts) Look.Fade(s, Light * (on * (0.9f + 0.1f * Mathf.Sin(age * 31f))), Color.black, 0.999f);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            if (beam != null) { MeshKit.ReleaseOwned(beam.gameObject); Destroy(beam.gameObject); }
            if (shaft != null) Destroy(shaft);
        }
    }

    /// <summary>
    /// Last Beacon's mines, adrift in the dark: they show as the beam goes over them and for a moment after; then there is
    /// only a dull red spark. Shots don't break them, but a hit lights one up.
    /// </summary>
    public sealed class DarkMines : Hazard
    {
        const float Radius = 0.165f;
        static readonly Color Shell = new Color(0.62f, 0.68f, 0.78f), Horn = new Color(0.62f, 0.3f, 0.2f), Eye = new Color(1f, 0.12f, 0.06f);
        sealed class Mine { public float Angle, Lit; public Transform T; public MeshRenderer Ball, Halo; public MeshRenderer[] Horns, Eyes; }
        static Material halo;
        readonly List<Mine> mines = new List<Mine>();
        float z = SpawnZ, speed, spin, turned, age;

        public static DarkMines Create(Transform parent, float first, string who, float speed, float spin)
        {
            var go = new GameObject("Dark Mines");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<DarkMines>();
            d.speed = speed; d.spin = spin;
            for (int i = 0; i < who.Length; i++)
            {
                if (who[i] != 'M') continue;
                var m = new Mine { Angle = first + i * Tunnel.TwoPi / who.Length, T = new GameObject("Mine").transform };
                m.T.SetParent(go.transform, false);
                Build(m.T, 1.18f, out m.Ball, out m.Horns, out m.Eyes, i);
                if (halo == null) halo = Look.Halo(Eye, 1f);
                m.Halo = MeshKit.Child(m.T, "Halo", Look.HaloCard, halo, new Vector3(0f, 0f, -0.6f), Vector3.zero, 3.4f).GetComponent<MeshRenderer>();
                d.mines.Add(m);
            }
            d.Draw();
            return d;
        }

        /// <summary>A round iron mine with its horns and one eye; the Stalker lays the same sort.</summary>
        public static void Build(Transform on, float r, out MeshRenderer ball, out MeshRenderer[] horns, out MeshRenderer[] eyes, int seed)
        {
            ball = MeshKit.Child(on, "Ball", MeshKit.Ico(1f, 1), Skins.Of(Surface.Plate, Shell * 0.6f, 1.1f, 0.1f), Vector3.zero, new Vector3(seed * 40f, seed * 25f, 0f), r).GetComponent<MeshRenderer>();
            var all = new List<MeshRenderer>();
            for (int i = 0; i < 9; i++)
            {
                float a = i * Tunnel.TwoPi / 8f;
                Vector3 way = i == 8 ? Vector3.forward : new Vector3(Mathf.Cos(a), Mathf.Sin(a), i % 2 == 0 ? -0.35f : 0.35f).normalized;
                Transform h = MeshKit.Child(on, "Horn", MeshKit.Pyramid(5, 0.17f, 0.6f), Look.Lit(Horn, 0.2f), way * r * 0.92f, Vector3.zero).transform;
                h.localRotation = Quaternion.FromToRotation(Vector3.up, way);
                all.Add(h.GetComponent<MeshRenderer>());
            }
            horns = all.ToArray();
            // It is split into three by the seams it will burst along; they are what glows.
            var seams = new Sculpt();
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 4; k++)
                {
                    Vector3 On(float down) => Quaternion.Euler(0f, 0f, i * 120f + 20f) * new Vector3(Mathf.Sin(down), 0f, -Mathf.Cos(down)) * (r * 1.0f);
                    seams.Beam(On(0.12f + 0.3f * k), On(0.42f + 0.3f * k), 0.085f * r);
                }
            eyes = new[] { Forms.Put(on, "Seams", seams, Look.Glow(Eye, 2f)).GetComponent<MeshRenderer>() };
        }

        void Draw()
        {
            float near = Mathf.Clamp01((22f - z) / 14f), in0 = Mathf.Clamp01((88f - z) / 30f);
            foreach (Mine m in mines)
            {
                float a = m.Angle + turned;
                Vector3 at = z > 0f ? Entries.Drift(a, Mathf.Min(z, 99f)) : Tunnel.Ring(a);      // they drift in from wide, onto the line of fire only once near
                m.T.localPosition = new Vector3(at.x, at.y, z);
                m.T.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)) / Tunnel.RingRadius);
                m.T.localRotation = Quaternion.Euler(0f, 0f, age * 25f + m.Angle * 90f);
                float lit = 0.1f + 0.05f * near + 0.95f * m.Lit;
                Look.Fade(m.Ball, Shell * (0.62f * lit), Shell * 0.2f * m.Lit, 0.999f);
                foreach (MeshRenderer h in m.Horns) Look.Fade(h, Horn * lit, Horn * 0.6f * m.Lit, 0.999f);
                float spark = 0.25f + 0.35f * Mathf.Max(0f, Mathf.Sin(age * 5f + m.Angle * 3f)) + 0.9f * near + 1.6f * m.Lit;
                foreach (MeshRenderer e in m.Eyes) Look.Fade(e, Eye * spark, Color.black, 0.999f);
                Look.Fade(m.Halo, Color.Lerp(Eye, new Color(1f, 0.85f, 0.5f), m.Lit) * (in0 * (0.05f + 0.16f * near + 0.4f * m.Lit)), Color.black, 0.999f);
            }
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            z -= speed * dt;
            turned += spin * dt;
            foreach (Mine m in mines) m.Lit = Mathf.Max(m.Lit * Mathf.Exp(-0.85f * dt), Beacon.I == null ? 0.6f : Beacon.On(m.Angle + turned));
            Draw();
            if (Cross(game, z, 1f) == Pass.Cleared) { game.AddScore(250, game.Player.Position); AudioHub.I.Play(Sfx.WallPass, 0.5f, 1.2f); }
            if (z < -14f) Remove();
        }

        bool Meets(Vector2 p, float hull, float later)
        {
            foreach (Mine m in mines)
            {
                float a = m.Angle + turned + spin * later;
                if ((p - new Vector2(Mathf.Cos(a), Mathf.Sin(a))).magnitude < Radius + hull) return true;
            }
            return false;
        }

        protected override bool Touches(Vector2 p, float hull) => Meets(p, hull, 0f);
        public override bool Threatens(float angle, float within)
        {
            float t = z / speed;
            return t < within && t > -0.08f && Meets(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), HullHalf / Tunnel.RingRadius + 0.02f, Mathf.Max(0f, t));
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (prevZ > z || zz < z || z > 34f) return false;
            foreach (Mine m in mines)
            {
                if (Mathf.Abs(Tunnel.Delta(m.Angle + turned, angle)) > Radius) continue;
                // Too thick to break, but a hit rings it, and it shows for a moment: feel your way with the guns.
                if (m.Lit < 0.5f) AudioHub.I.Play(Sfx.Ping, 0.25f, 0.6f);
                m.Lit = Mathf.Max(m.Lit, 0.85f);
                Effects.I.Sparks(m.T.position, Horn, 2);
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Last Beacon's set piece: a graveyard of ships, dozens deep on every side, dark until the beam goes over them. Every
    /// one of them is pointing at the lamp. Four lie across the lane itself.
    /// </summary>
    public sealed class GraveShips : Hazard
    {
        const float Speed = 17f, Deep = 13f, Radius = 0.3f;
        static readonly Color Hot = new Color(1f, 0.2f, 0.1f);
        sealed class Hulk { public Transform T; public Vector2 At; public float Z, Lit, Roll; public bool InLane, Past, Painted; public MeshRenderer[] R; public Color[] C; public float Long; }
        readonly List<Hulk> hulks = new List<Hulk>();
        float age;

        public static GraveShips Create(Transform parent)
        {
            var go = new GameObject("Grave Ships");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<GraveShips>();
            for (int i = 0; i < 40; i++)
            {
                float a = i * 2.39996f, r = 16.5f + (i * 7 % 11) * 1.9f;
                g.Add(i, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, 143f + i * 3.7f, false, 1f + (i % 4) * 0.28f);
            }
            // The ones in the way, each a good step round from the last.
            float first = Game.I.Player != null ? Game.I.Player.Angle : 0f;
            float[] round = { 0f, 1.1f, 2.6f, 3.9f, 5.2f, 6.1f };
            for (int i = 0; i < round.Length; i++)
                g.Add(40 + i, new Vector2(Mathf.Cos(first + round[i]), Mathf.Sin(first + round[i])) * Tunnel.RingRadius, 150f + i * 24f, true, 1f);
            if (Beacon.I != null) Beacon.I.Rate = 1.5f;
            g.Place();
            return g;
        }

        void Add(int seed, Vector2 at, float z, bool lane, float size)
        {
            var h = new Hulk { At = at, Z = z, InLane = lane, Long = Deep * size, Roll = seed * 57f, T = new GameObject("Hulk").transform };
            h.T.SetParent(transform, false);
            // Those in the lane are polygon hulls as broad as the place they kill; the rest are whatever navy they came from.
            Transform body = lane ? Wrecks.Hulk(h.T, seed, 1.75f, Deep, true) : Wrecks.Hull(h.T, seed, 14f + 2f * (seed % 4));
            if (lane)
            {
                var torn = new Sculpt();
                for (int i = 0; i < 8; i++) { float a = i * Tunnel.TwoPi / 8f; torn.Tube(new[] { new Vector3(Mathf.Cos(a) * 1.25f, Mathf.Sin(a) * 1.25f, -5.5f), new Vector3(Mathf.Cos(a) * 1.75f, Mathf.Sin(a) * 1.75f, -5.7f), new Vector3(Mathf.Cos(a + 0.2f) * 1.95f, Mathf.Sin(a + 0.2f) * 1.95f, -6.4f) }, new[] { 0.1f, 0.13f, 0f }, 4); }
                Forms.Put(h.T, "Torn", torn, Look.Glow(Hot, 2.2f));
            }
            h.T.localScale = Vector3.one * size;
            h.Painted = body.name != "Hulk";
            h.R = h.T.GetComponentsInChildren<MeshRenderer>();
            h.C = Array.ConvertAll(h.R, r => r.name == "Torn" ? Hot * 2.2f : r.sharedMaterial.GetColor("_BaseColor") * (h.Painted ? 0.9f : 1.5f));
            hulks.Add(h);
        }

        void Place()
        {
            foreach (Hulk h in hulks)
            {
                Vector3 bend = !h.InLane && Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, h.Z)) * 0.7f : Vector3.zero;
                h.T.position = new Vector3(h.At.x, h.At.y, h.Z) + bend;
                // Nose to the lamp: each leans in a little, all to one point.
                h.T.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, h.Z + (h.InLane ? 400f : 70f)) - new Vector3(h.At.x, h.At.y, h.Z)) * Quaternion.Euler(0f, 0f, h.Roll + age * 3f);
            }
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            bool any = false;
            PlayerShip ship = game.Player;
            foreach (Hulk h in hulks)
            {
                h.Z -= Speed * dt;
                if (h.Z < -26f) { if (h.T.gameObject.activeSelf) h.T.gameObject.SetActive(false); continue; }
                any = true;
                h.Lit = Mathf.Max(h.Lit * Mathf.Exp(-0.8f * dt), Beacon.I == null ? 0.6f : Beacon.On(Mathf.Atan2(h.At.y, h.At.x)));
                float lit = (h.InLane ? 0.36f : 0.17f) + 0.95f * h.Lit;
                for (int i = 0; i < h.R.Length; i++) { Color c = h.C[i]; Look.Fade(h.R[i], h.R[i].name == "Torn" ? c * (0.5f + 0.5f * h.Lit) : c * lit, h.Painted || h.R[i].name == "Torn" ? Color.black : c * 0.25f * h.Lit, 0.999f); }
                if (!h.InLane || !ship.Alive) continue;
                if (Mathf.Abs(h.Z) < h.Long * 0.5f && ((Vector2)ship.Position - h.At).magnitude < Radius * Tunnel.RingRadius * 0.8f + HullHalf) game.PlayerCrash();
                if (!h.Past && h.Z < -h.Long * 0.5f) { h.Past = true; game.AddScore(200, ship.Position); AudioHub.I.Play(Sfx.WallPass, 0.5f, 0.6f); }
            }
            Place();
            if (!any) Remove();
        }

        public override bool Threatens(float angle, float within)
        {
            foreach (Hulk h in hulks)
                if (h.InLane && h.Z - Speed * within < h.Long * 0.5f + 0.5f && h.Z > -h.Long * 0.5f
                    && (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Tunnel.RingRadius - h.At).magnitude < Radius * Tunnel.RingRadius * 0.8f + HullHalf + 0.2f) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (Hulk h in hulks)
                if (h.InLane && z > h.Z - h.Long * 0.5f && prevZ < h.Z + h.Long * 0.5f && ((Vector2)b - h.At).magnitude < Radius * Tunnel.RingRadius) { Effects.I.Sparks(b, h.C[0], 2); h.Lit = Mathf.Max(h.Lit, 0.4f); return true; }
            return false;
        }

        void OnDestroy() { if (Beacon.I != null) Beacon.I.Rate = 1.9f; Wrecks.Release(gameObject); }
    }
}
