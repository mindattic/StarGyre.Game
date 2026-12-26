using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 31, The Pale Shallows (RSG-T284): the edge of the Dreaming, charted once, by somebody. The Bar is pale dust lying in
    /// ridges like sand at low water, the old channel marks still standing in it and nearly all dark, the lightship herself aground. The Banks close over the lane, dull
    /// rose, heaped and pillared. The Roads is where ships lay before: their chains and anchors are there yet, and the lane goes up through
    /// the berths, with nothing in them. When the fleet at anchor shows itself, whatever here is solid keeps out of its water.
    /// </summary>
    public sealed class PaleShallows : DreamPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<PaleShallows>(31);

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant
            {
                Name = "The Bar", Rows = Bar, Air = BarAir, Moves = Sway,
                Look = t => { t.Rock = new Color(0.58f, 0.43f, 0.48f); t.Accent = new Color(1f, 0.79f, 0.74f); t.Fog = new Color(0.33f, 0.205f, 0.26f); t.Background = new Color(0.155f, 0.09f, 0.14f); t.FogStart = 36f; t.FogEnd = 176f; }
            },
            new Variant
            {
                Name = "The Banks", Rows = Banked, Air = BankedAir, Moves = Sway, Gate = DustDoor,
                Look = t => { t.Rock = new Color(0.52f, 0.27f, 0.36f); t.Accent = new Color(1f, 0.62f, 0.56f); t.Fog = new Color(0.215f, 0.092f, 0.145f); t.Background = new Color(0.085f, 0.034f, 0.066f); t.FogStart = 28f; t.FogEnd = 160f; }
            },
            new Variant
            {
                Name = "The Roads", Rows = Roads, Air = RoadsAir, Moves = Sway, Gate = HawseRing,
                Look = t => { t.Rock = new Color(0.34f, 0.3f, 0.44f); t.Accent = new Color(0.78f, 0.7f, 1f); t.Fog = new Color(0.088f, 0.072f, 0.148f); t.Background = new Color(0.032f, 0.026f, 0.06f); t.FogStart = 32f; t.FogEnd = 172f; }
            }
        };

        Material shade, body, crown, ridge, iron, rust, paint, lamp, dead;
        Material[] dust;

        protected override void Mix()
        {
            shade = Vapour(t => Color.Lerp(t.Rock * 0.42f, t.Fog, 0.5f), 0.2f);
            body = Vapour(t => Color.Lerp(t.Rock * 0.64f, t.Fog, 0.3f), 0.18f);
            crown = Vapour(t => Color.Lerp(t.Rock * 0.88f, t.Accent, 0.12f) * 0.84f, 0.15f);
            dust = new[] { shade, body, crown };
            ridge = Painted(0.045f, t => Color.Lerp(t.Rock * 0.4f, t.Fog, 0.5f), t => Color.Lerp(t.Rock * 0.62f, t.Fog, 0.3f), t => t.Rock * 0.78f, t => Color.Lerp(t.Rock, t.Accent, 0.25f) * 0.9f);
            Roiled(ridge, 0.55f, 0.25f);
            iron = Solid(t => Color.Lerp(t.Rock, new Color(0.2f, 0.19f, 0.2f), 0.6f) * 0.5f, 0.07f, Surface.Plate, 9f);
            iron.SetFloat("_Relief", 0.5f);
            rust = Solid(t => Color.Lerp(t.Rock, new Color(0.34f, 0.15f, 0.09f), 0.65f) * 0.55f, 0.07f, Surface.Plate, 6f);
            rust.SetFloat("_Relief", 0.6f);
            paint = Solid(t => Color.Lerp(t.Rock, new Color(0.55f, 0.52f, 0.48f), 0.6f) * 0.55f, 0.08f);
            lamp = Shine(t => new Color(1.2f, 0.36f, 0.22f));
            dead = Solid(t => t.Rock * 0.22f, 0.05f);
        }

        // ---------------------------------------------------------------- what moves, and what gives way

        sealed class Riding { public Transform T; public float Late, Far; public Quaternion Lie; }
        readonly List<Riding> riding = new List<Riding>();
        readonly List<KeyValuePair<Item, GameObject>> solid = new List<KeyValuePair<Item, GameObject>>();

        void Sway(float dt, float speed)
        {
            foreach (Riding r in riding)
                if (r.T.gameObject.activeInHierarchy) r.T.localRotation = Quaternion.Euler(r.Far * Mathf.Sin(Clock * 0.43f + r.Late), 0f, r.Far * 1.3f * Mathf.Sin(Clock * 0.57f + r.Late * 2f)) * r.Lie;
            // The fleet's water: while it is showing nothing solid comes in out of the dust.
            bool fleet = Rail.OverrideWeight > 0.4f;
            foreach (var s in solid)
            {
                if (s.Key.Pos.z < 112f) continue;
                if (s.Value.activeSelf == fleet) s.Value.SetActive(!fleet);
            }
        }

        /// <summary>Set a solid thing beside the lane, riding on its own middle.</summary>
        Transform Solidly(Made m, Vector3 at, Quaternion lie, float far, float late)
        {
            Item it = Stand(new Made { Name = m.Name }, new Vector3(0f, 0f, at.z));
            Transform t = Joint(it.T, new Vector3(at.x, at.y, 0f));
            t.localRotation = lie;
            Raised(m, t);
            solid.Add(new KeyValuePair<Item, GameObject>(it, t.gameObject));
            if (far > 0f) riding.Add(new Riding { T = t, Late = late, Far = far, Lie = lie });
            return t;
        }

        // ---------------------------------------------------------------- the bar

        async void Bar()
        {
            // Ridges of dust running aslant the lane, steep on one side, with the hollows between them in shadow.
            // One skin, painted, so that the hollows are only a darker part of the same dust.
            const int rows = 56, across = 150;
            const float period = Span * 0.5f;
            float Out(int k) { float f = k / (float)across * 2f - 1f; return Mathf.Sign(f) * Mathf.Pow(Mathf.Abs(f), 1.1f) * 150f; }
            await Slices.Breath;
            float High(float x, float w)
            {
                float u = w * Tunnel.TwoPi, h = Mathf.Repeat(x * 0.046f + w * 2f + 0.24f * Mathf.Sin(u * 2f + x * 0.03f) + 0.1f * Mathf.Sin(u * 3f - x * 0.11f), 1f);
                return h < 0.76f ? Mathf.SmoothStep(0f, 1f, h / 0.76f) : Mathf.SmoothStep(1f, 0f, (h - 0.76f) / 0.24f);
            }
            int count = Mathf.CeilToInt((Span + period) * rows / period), wide = across + 1;
            var v = new Vector3[(count + 1) * wide];
            var heap = new float[v.Length];
            var uv = new Vector2[v.Length];
            await Slices.Breath;
            for (int r = 0; r <= count; r++)
                for (int k = 0; k <= across; k++)
                {
                    int at = r * wide + k;
                    float x = Out(k), w = r / (float)rows, h = High(x, w - Mathf.Floor(w));
                    v[at] = new Vector3(x, -24f + 4.6f * h + 0.0011f * x * x, Back + w * period);
                    heap[at] = 0.4f + 0.6f * h;
                    // Ripples, faint and close, under a pace from one to the next.
                    uv[at] = new Vector2(0f, w * 120f + x * 0.7f + 1.4f * Mathf.Sin(w * Tunnel.TwoPi * 3f + x * 0.07f));
                }
            Mesh sea = Banked("Bars", v, heap, across, false, 0.1f, 0.66f, new Vector3(0.6f, 0.72f, 0.2f).normalized);
            Vector2[] tone = sea.uv;
            await Slices.Breath;
            for (int i = 0; i < uv.Length; i++) uv[i].x = tone[i].x;
            sea.uv = uv;
            await Slices.Breath;
            Lay("Bars", sea, ridge, period);
            Made[] marks = { Mark(0), Mark(1), Mark(2), Mark(3) };
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Solidly(marks[(i / 2 + i % 2) % 4], new Vector3(s * (18.6f + 3f * Hash(i, 1)), -17.5f, (i / 2 + 0.5f) * Span / 8f + 3f * s), Quaternion.Euler(9f * (Hash(i, 2) - 0.5f), 90f * Hash(i, 3), s * -5f + 12f * (Hash(i, 4) - 0.5f)), 1.6f, i * 1.3f);
            }
            // What came in over the bar and did not go out again.
            Made[] wreck = { Aground(0), Aground(1) };
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                if (i % 3 == 2) continue;       // the Lightship's own berth, on either hand
                float s = i % 2 * -2f + 1f;
                Solidly(wreck[i % 2], new Vector3(s * (42f + 24f * Hash(i, 5)), -21f, (i + 0.4f) * Span / 6f), Quaternion.Euler(-6f + 8f * Hash(i, 6), 360f * Hash(i, 7), s * (14f + 16f * Hash(i, 8))), 0f, 0f);
            }
            Made ship = Lightship();
            for (int i = 0; i < 2; i++)
            {
                await Slices.Breath;
                float s = i % 2 * -2f + 1f;
                Solidly(ship, new Vector3(s * 45f, -17f, (i * 3 + 2.4f) * Span / 6f), Quaternion.Euler(0f, 0f, s * 27f) * Quaternion.Euler(3f, s * 24f, 0f), 0f, 0f);
            }
        }

        /// <summary>A channel mark: a drum float with its collar and rubbing bars, a lattice up to the lantern, its topmark, the chain going down.</summary>
        Made Mark(int kind)
        {
            var c = new Cast();
            Material coat = kind % 2 == 0 ? rust : paint;
            c[coat].Lathe(new[] { new Vector2(0f, -1.6f), new Vector2(1.9f, -1.3f), new Vector2(2.5f, -0.6f), new Vector2(2.6f, 0.9f), new Vector2(2.2f, 1.5f), new Vector2(0f, 1.7f) }, 20, Vector3.zero, Quaternion.identity);
            c[iron].Lathe(new[] { new Vector2(2.6f, -0.3f), new Vector2(3f, -0.2f), new Vector2(3f, 0.3f), new Vector2(2.6f, 0.4f) }, 20, Vector3.zero, Quaternion.identity);
            for (int k = 0; k < 8; k++) { float a = k * 0.7854f; c[iron].Beam(new Vector3(Mathf.Cos(a) * 2.75f, -1f, Mathf.Sin(a) * 2.75f), new Vector3(Mathf.Cos(a) * 2.4f, 1.5f, Mathf.Sin(a) * 2.4f), 0.2f); }
            float top = kind == 3 ? 8f : 11f;
            Lattice(c[coat], c[iron], new Vector3(0f, 1.6f, 0f), new Vector3(0f, top, 0f), 1.5f, 0.6f, 4, 5, 0.17f);
            c[iron].Box(new Vector3(0f, top, 0f), new Vector3(2f, 0.16f, 2f));
            for (int k = 0; k < 4; k++) { Quaternion q = Quaternion.Euler(0f, 90f * k, 0f); c[iron].Beam(new Vector3(0f, top, 0f) + q * new Vector3(0.9f, 0f, 0.9f), new Vector3(0f, top + 1.5f, 0f) + q * new Vector3(0.5f, 0f, 0.5f), 0.1f); }
            c[kind == 1 ? lamp : dead].Lathe(new[] { new Vector2(0f, top + 1.3f), new Vector2(0.4f, top + 1.2f), new Vector2(0.46f, top + 0.4f), new Vector2(0f, top + 0.2f) }, 12, Vector3.zero, Quaternion.identity);
            // Its topmark says which side to pass it: a can, a cone, two balls, or nothing now.
            if (kind == 0) c[coat].Lathe(new[] { new Vector2(0f, top + 1.6f), new Vector2(0.8f, top + 1.6f), new Vector2(0.8f, top + 3f), new Vector2(0f, top + 3f) }, 14, Vector3.zero, Quaternion.identity);
            else if (kind == 1) c[coat].Lathe(new[] { new Vector2(0f, top + 1.6f), new Vector2(0.95f, top + 1.6f), new Vector2(0f, top + 3.4f) }, 14, Vector3.zero, Quaternion.identity);
            else if (kind == 2) for (int e = 0; e < 2; e++) c[coat].Lump(new Vector3(0f, top + 2.1f + 1.3f * e, 0f), Vector3.one * 0.55f, Quaternion.identity, 0f, 12, 8);
            c[iron].Beam(new Vector3(0f, top + 1.4f, 0f), new Vector3(0f, top + (kind == 3 ? 2f : 3.8f), 0f), 0.12f);
            Links(c[rust], new Vector3(0.8f, -1.4f, 0f), new Vector3(3.6f, -9f, 1f), 0.6f, 1.2f);
            return c.Done("channel mark", coat);
        }

        /// <summary>A small freighter lying in the dust where it struck, its back broken.</summary>
        Made Aground(int kind)
        {
            var c = new Cast();
            var bow = new[] { new Vector4(-20f, 0.4f, 2f, 7.6f), new Vector4(-16f, 2.6f, 0f, 6.8f), new Vector4(-9f, 4.4f, -0.6f, 6f), new Vector4(-1f, 4.8f, -0.8f, 5.6f) };
            var stern = new[] { new Vector4(1.4f, 4.8f, -2.4f, 4f), new Vector4(10f, 4.7f, -2.6f, 4.2f), new Vector4(17f, 3.8f, -1.8f, 4.8f), new Vector4(20f, 2.8f, 0f, 5.2f) };
            Hull(c[rust], c[iron], bow);
            Hull(c[rust], c[iron], stern);
            c[paint].Box(new Vector3(0f, 6.6f, 14f), new Vector3(6f, 4.4f, 6f)).Box(new Vector3(0f, 9.6f, 13.4f), new Vector3(7.4f, 1.8f, 3.6f));
            c[dead].Box(new Vector3(0f, 9.8f, 11.5f), new Vector3(6.8f, 0.9f, 0.2f));
            for (int k = 0; k < 3; k++) c[iron].Box(new Vector3(0f, 5.8f - 1.6f * (k == 0 ? 0 : 1), -10f + 8f * k), new Vector3(5f, 0.9f, 5f));
            for (int k = 0; k < 7; k++) c[iron].Beam(new Vector3(-4.4f + 1.4f * k, -1f + 0.4f * Mathf.Abs(k - 3), -0.8f), new Vector3(-4.6f + 1.5f * k, 0.4f + 4f * Hash(k, kind + 9), 1f + 1.6f * Hash(k, kind + 10)), 0.22f);
            c[iron].Beam(new Vector3(0f, 6f, -5f), new Vector3(kind * 3f, 17f, -6f), 0.4f).Beam(new Vector3(0f, 7f, -5f), new Vector3(3f, 13f, -11f), 0.26f);
            // Dust has run up her weather side.
            c[body].Lump(new Vector3(5f, -1.6f, 2f), new Vector3(8f, 3.4f, 21f), Quaternion.Euler(0f, 6f, 0f), 0.04f, 22, 9);
            return c.Done("grounded freighter", body);
        }

        /// <summary>The Lightship, put here to mark the bar and since gone on to it: over on her side, her lantern tower leaning out toward the lane, not lit.</summary>
        Made Lightship()
        {
            var c = new Cast();
            Hull(c[rust], c[iron], new[] { new Vector4(-34f, 0.6f, 1f, 13f), new Vector4(-29f, 4.4f, -2.4f, 11.6f), new Vector4(-18f, 7.6f, -4f, 10f), new Vector4(2f, 8.4f, -4.4f, 9f), new Vector4(20f, 7.8f, -4f, 9.6f), new Vector4(29f, 5.2f, -1f, 11f), new Vector4(32f, 3.4f, 2.4f, 11.6f) });
            c[paint].Box(new Vector3(0f, 12.4f, 15f), new Vector3(10f, 6f, 13f)).Box(new Vector3(0f, 16.6f, 12.6f), new Vector3(12f, 3f, 7f)).Box(new Vector3(0f, 11.6f, -14f), new Vector3(8f, 4f, 9f));
            c[rust].Lathe(new[] { new Vector2(2f, 15f), new Vector2(2f, 23f), new Vector2(2.5f, 23.4f), new Vector2(2.5f, 24.4f), new Vector2(0f, 24.4f) }, 16, new Vector3(0f, 0f, 21f), Quaternion.identity);
            c[dead].Box(new Vector3(0f, 16.8f, 9f), new Vector3(11f, 1.3f, 0.2f));
            for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 5; k++) c[dead].Box(new Vector3(e * 5.05f, 12.8f, 10f + 2.4f * k), new Vector3(0.1f, 1.1f, 1.1f));
            Lattice(c[paint], c[iron], new Vector3(0f, 10f, -2f), new Vector3(0f, 40f, -2f), 7f, 2.6f, 4, 9, 0.5f);
            c[iron].Box(new Vector3(0f, 40f, -2f), new Vector3(6.4f, 0.7f, 6.4f)).Lathe(new[] { new Vector2(3f, 45.2f), new Vector2(1.2f, 47.4f), new Vector2(0f, 48f) }, 14, new Vector3(0f, 0f, -2f), Quaternion.identity);
            c[dead].Lathe(new[] { new Vector2(2f, 40.4f), new Vector2(2f, 45.2f) }, 14, new Vector3(0f, 0f, -2f), Quaternion.identity);
            for (int k = 0; k < 8; k++) { float a = k * 0.7854f; c[paint].Beam(new Vector3(Mathf.Cos(a) * 2.3f, 40.4f, -2f + Mathf.Sin(a) * 2.3f), new Vector3(Mathf.Cos(a) * 2.3f, 45.2f, -2f + Mathf.Sin(a) * 2.3f), 0.26f); }
            for (int e = -1; e <= 1; e += 2) c[iron].Beam(new Vector3(0f, 39f, -2f), new Vector3(0f, 12f, e * 27f), 0.18f).Beam(new Vector3(0f, 28f, -2f), new Vector3(e * 7f, 10f, -2f), 0.18f);
            return c.Done("lightship");
        }

        async void BarAir()
        {
            for (int i = 0; i < 18; i++)
                // Dust smoking off the ridges.
                Wisp(false, i, new Vector3(-52f + 104f * Hash(i, 11), -18.6f, i * Span / 18f), new Vector3(0f, 0f, 4f), new Vector2(44f, 6f), 0.36f, t => Color.Lerp(t.Fog, t.Accent, 0.22f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, Around(0.5f + 2.2f * Hash(i, 12), 34f + 12f * Hash(i, 13), (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, 30f * (Hash(i, 14) - 0.5f)), new Vector2(66f, 19f), 0.26f, t => Color.Lerp(t.Fog, t.Rock, 0.4f));
        }

        // ---------------------------------------------------------------- the banks

        async void Banked()
        {
            Billows("Rose Banks", Span * 0.5f, 36, 62, 13, 7, 7.4f, 20, (u, v) => Trough(u, 74f + 7f * Mathf.Sin(v * Tunnel.TwoPi), -31f, 82f, 2.6f), dust, 0.6f, 0.98f);
            Made[] pillar = { Pillar(1, 62f, 7f, new Vector2(-7f, 4f), shade, body, crown), Pillar(2, 50f, 5.4f, new Vector2(5f, -6f), shade, body, crown), Pillar(3, 72f, 8f, new Vector2(-4f, 0f), shade, body, crown) };
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = 30f + 13f * Hash(i, 21);
                Item it = Stand(pillar[(i + i / 3) % 3], new Vector3(s * x, -31f, (i + 0.5f) * Span / 12f), s > 0f ? 0f : 180f);
                it.T.localScale = new Vector3(1f, 0.85f + 0.4f * Hash(i, 22), 1f);
            }
        }

        async void BankedAir()
        {
            for (int i = 0; i < 24; i++)
                Wisp(false, i, new Vector3((i % 2 * 2 - 1) * (19f + 16f * Hash(i, 23)), -18f + 40f * Hash(i, 24), i * Span / 24f), new Vector3(0f, 0f, 50f * (Hash(i, 25) - 0.5f)), new Vector2(30f, 15f), 0.32f, t => Color.Lerp(t.Fog, t.Rock, 0.4f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 26f, 10f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, 24f), new Vector2(18f, 60f), 0.14f, t => t.Accent);
        }

        // ---------------------------------------------------------------- the roads

        async void Roads()
        {
            Billows("Low Dust", Span * 0.5f, 26, 54, 13, 6, 4.4f, 50, (u, v) => Trough(u, 130f, -29f, 26f, 3f), dust, 0.62f, 1.05f);
            // Chains let down out of the dark overhead to anchors in the dust, and some to nothing.
            const float each = Span * 0.5f;
            bool Berthed(float z) => Mathf.Abs(Mathf.Repeat(z, each) - each * 0.5f) < 25f;
            Made cradle = Cradle();
            await Slices.Breath;
            for (int i = 0; i < 2; i++) Solidly(cradle, new Vector3(0f, 0f, (i + 0.5f) * each), Quaternion.identity, 0f, 0f);
            Made[] moor = { Mooring(0), Mooring(1), Mooring(2) };
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                if (Berthed((i + 0.5f) * Span / 14f)) continue;
                float s = i % 2 * 2f - 1f;
                Solidly(moor[(i + i / 3) % 3], new Vector3(s * (21f + 15f * Hash(i, 51)), -26f, (i + 0.5f) * Span / 14f), Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f) * Quaternion.Euler(0f, 40f * (Hash(i, 52) - 0.5f), 0f), 0f, 0f);
            }
            Made dolphin = Dolphin();
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                if (Berthed((i + 0.2f) * Span / 8f)) continue;
                float s = i % 2 * -2f + 1f;
                Solidly(dolphin, new Vector3(s * (19.5f + 4f * Hash(i, 53)), -26f, (i + 0.2f) * Span / 8f), Quaternion.Euler(4f * (Hash(i, 54) - 0.5f), 70f * i, 6f * (Hash(i, 55) - 0.5f)), 0f, 0f);
            }
        }

        /// <summary>An empty berth: the cradle a flagship lay in, its arms bowed out to the side of a hull that is not there. The lane goes up the middle of it.</summary>
        Made Cradle()
        {
            var c = new Cast();
            for (int d = 0; d < 4; d++)
            {
                float z = -16.5f + 11f * d;
                for (int e = -1; e <= 1; e += 2)
                {
                    // An arm: up from the bed, a padded jaw at its head and a stay behind.
                    var p = new Vector3[12];
                    var w = new float[12];
                    for (int i = 0; i < 12; i++) { float u = i / 11f, a = -1.5f + 2.1f * u; p[i] = new Vector3(e * (5f + 26f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a)), 0.8f) * (0.4f + 0.6f * u) + 5f * u), -24f + 46f * u, z); w[i] = 2.1f - 0.9f * u; }
                    bool gone = d == 2 && e > 0;
                    Vector3 knee = p[6], stay = new Vector3(e * 46f, -24f, z + 2f);
                    if (gone) { System.Array.Resize(ref p, 7); System.Array.Resize(ref w, 7); }
                    c[iron].Tube(p, w, 10, 0.6f);
                    Vector3 head = p[p.Length - 1];
                    if (gone) for (int k = 0; k < 4; k++) c[rust].Beam(head, head + new Vector3(e * (0.4f + k * 0.5f), 2f + 1.6f * Hash(k, 59), 1.4f * (k - 1.5f)), 0.22f);
                    else
                    {
                        Quaternion q = Quaternion.Euler(0f, 0f, e * -18f);
                        c[rust].Box(head, new Vector3(2.4f, 7f, 5f), q);
                        c[dead].Box(head + q * new Vector3(-e * 1.5f, 0f, 0f), new Vector3(0.8f, 6.2f, 4.4f), q);
                        c[rust].Beam(head, stay, 0.5f);
                        c[lamp].Box(head + Vector3.up * 3.8f, new Vector3(0.4f, 0.4f, 0.4f), q);
                    }
                    c[rust].Beam(knee, stay, 0.5f);
                    c[iron].Box(new Vector3(e * 46f, -22f, z), new Vector3(8f, 6f, 6f));
                    for (int k = 1; k < 5; k++) c[rust].Lathe(new[] { new Vector2(2.3f, -0.4f), new Vector2(2.5f, 0f), new Vector2(2.3f, 0.4f) }, 10, p[k], Quaternion.FromToRotation(Vector3.up, p[k + 1] - p[k - 1]));
                    if (d < 3) c[iron].Beam(new Vector3(e * 44f, -19f, z), new Vector3(e * 44f, -19f, z + 11f), 0.5f).Beam(stay, new Vector3(e * 44f, -19f, z + 11f), 0.3f);
                }
                c[iron].Box(new Vector3(0f, -25.4f, z), new Vector3(96f, 2f, 3.4f));
            }
            return c.Done("empty berth");
        }

        /// <summary>One berth's ground tackle: an anchor bedded in the dust, or hung clear, on chain with links as long as a man.</summary>
        Made Mooring(int kind)
        {
            var c = new Cast();
            if (kind < 2)
            {
                Quaternion q = kind == 0 ? Quaternion.Euler(0f, 0f, 62f) : Quaternion.Euler(0f, 30f, 0f);
                Vector3 at = kind == 0 ? new Vector3(6f, 2.6f, 0f) : new Vector3(4f, 15f, 0f);
                Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z);
                c[rust].Tube(new[] { P(0f, -6f, 0f), P(0f, -2f, 0f), P(0f, 6f, 0f) }, new[] { 1.1f, 0.85f, 0.7f }, 10).Beam(P(0f, 5f, -4.6f), P(0f, 5f, 4.6f), 0.9f);
                var arm = new Vector3[9];
                var w = new float[9];
                for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(-1.15f, 1.15f, i / 8f); arm[i] = P(Mathf.Sin(a) * 6.4f, -6f + 6.4f * (1f - Mathf.Cos(a)), 0f); w[i] = 1f - 0.45f * Mathf.Abs(i - 4) / 4f; }
                c[rust].Tube(arm, w, 10);
                for (int e = -1; e <= 1; e += 2)
                {
                    // Flukes: broad, coming to a bill.
                    Vector3 a = P(e * 5.9f, -3.4f, 0f), tip = P(e * 6.4f, 0.4f, 0f);
                    c[iron].Sheet(a + q * new Vector3(0f, 0f, -2f), tip, tip, a + q * new Vector3(0f, 0f, 2f)).Tube(new[] { a, tip, P(e * 6.3f, 1.4f, 0f) }, new[] { 0.6f, 0.4f, 0f }, 7);
                    c[iron].Lump(P(0f, 5f, e * 4.7f), Vector3.one * 0.8f, Quaternion.identity, 0f, 10, 7);
                }
                c[iron].Lathe(new[] { new Vector2(0.8f, -0.22f), new Vector2(1.25f, -0.22f), new Vector2(1.25f, 0.22f), new Vector2(0.8f, 0.22f), new Vector2(0.8f, -0.22f) }, 14, P(0f, 7f, 0f), q * Quaternion.Euler(90f, 0f, 0f));
                Links(c[rust], P(0f, 7.6f, 0f), new Vector3(kind == 0 ? 2f : 4f, 78f, kind == 0 ? 9f : 0f), kind == 0 ? 3f : 0f, 3.4f);
                if (kind == 0) c[body].Lump(new Vector3(6f, -0.4f, 0f), new Vector3(8.4f, 2.6f, 6f), Quaternion.identity, 0.06f, 16, 8);
            }
            else
            {
                Links(c[rust], new Vector3(3f, 9f, 0f), new Vector3(3f, 78f, 0f), 0f, 3f);
                Links(c[rust], new Vector3(8f, 0f, 3f), new Vector3(9f, 78f, 0f), 2f, 3f);
                // Its last link opened out like a hook.
                c[rust].Tube(new[] { new Vector3(3f, 9.4f, 0f), new Vector3(4f, 8.2f, 0f), new Vector3(3.8f, 6.6f, 0.3f), new Vector3(2.2f, 6.2f, 0.6f) }, new[] { 0.34f, 0.34f, 0.3f, 0.18f }, 7);
            }
            return c.Done("ground tackle", rust, body);
        }

        /// <summary>A berthing dolphin: five piles raked together under a cap, its bollard and a dead lamp on it.</summary>
        Made Dolphin()
        {
            var c = new Cast();
            for (int k = 0; k < 5; k++) { float a = k * Tunnel.TwoPi / 5f; c[k == 2 ? rust : iron].Tube(new[] { new Vector3(Mathf.Cos(a) * 3.4f, -4f, Mathf.Sin(a) * 3.4f), new Vector3(Mathf.Cos(a) * 1.5f, 10.5f, Mathf.Sin(a) * 1.5f) }, new[] { 0.62f, 0.56f }, 9); }
            foreach (float y in new[] { 2.6f, 6.4f }) for (int k = 0; k < 5; k++) { float a = k * Tunnel.TwoPi / 5f, b = a + Tunnel.TwoPi / 5f, r = 3.4f - 1.9f * (y + 4f) / 14.5f; c[iron].Beam(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector3(Mathf.Cos(b) * r, y, Mathf.Sin(b) * r), 0.4f); }
            c[paint].Lathe(new[] { new Vector2(0f, 10f), new Vector2(2.6f, 10f), new Vector2(2.7f, 10.4f), new Vector2(2.7f, 11.4f), new Vector2(0f, 11.7f) }, 18, Vector3.zero, Quaternion.identity);
            c[rust].Lathe(new[] { new Vector2(0.7f, 11.6f), new Vector2(0.6f, 12.8f), new Vector2(1.1f, 13.2f), new Vector2(1f, 13.6f), new Vector2(0f, 13.7f) }, 14, Vector3.zero, Quaternion.identity);
            c[iron].Beam(new Vector3(-1.6f, 11.4f, 0f), new Vector3(-1.6f, 15.4f, 0f), 0.16f);
            c[dead].Lump(new Vector3(-1.6f, 15.6f, 0f), new Vector3(0.3f, 0.4f, 0.3f), Quaternion.identity, 0f, 8, 6);
            Links(c[rust], new Vector3(0.9f, 12.2f, 0f), new Vector3(5.4f, 1f, 2f), 1f, 1.3f);
            return c.Done("berthing dolphin", rust);
        }

        async void RoadsAir()
        {
            for (int i = 0; i < 16; i++)
                Wisp(false, i, new Vector3(-54f + 108f * Hash(i, 56), -21f, i * Span / 16f), default, new Vector2(48f, 8f), 0.36f, t => Color.Lerp(t.Fog, t.Rock, 0.35f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(true, i, Around(0.4f + 2.4f * Hash(i, 57), 36f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, 60f * Hash(i, 58)), new Vector2(54f, 26f), 0.09f, t => t.Accent);
        }

        // ---------------------------------------------------------------- the ways between

        async void DustDoor()
        {
            Transform g = Node("Dust Door", Vector3.zero);
            Mouthed(g, 14.8f, 60, shade, body, crown);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>The Hawse: an iron mooring ring sunk in the last bank, bitts round it, its eight chains leading off into the dust.</summary>
        async void HawseRing()
        {
            Transform g = Node("Mooring Ring", Vector3.zero);
            var c = new Cast();
            Mouthed(g, 18.6f, 70, shade, body, crown);
            var mats = new[] { rust, iron };
            await Slices.Breath;
            Mesh[] ring = Bore((a, u) => 14.6f + 1.1f * Mathf.Abs(u * 2f - 1f) * Mathf.Abs(u * 2f - 1f), a => 19.4f, -4.6f, 4.6f, 60, 0f, 2, (a, r, face) => face == 0 || r < 16.2f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < ring.Length; i++) if (ring[i] != null) MeshKit.Child(g, "Ring", ring[i], mats[i], Vector3.zero, Vector3.zero);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 8; k++)
                {
                    float a = (k + 0.5f) * Tunnel.TwoPi / 8f;
                    Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), n = new Vector3(-o.y, o.x, 0f);
                    Vector3 f = Vector3.forward * s;
                    // An eye standing on the ring, and the chain made fast to it.
                    var eye = new Vector3[9];
                    var w = new float[9];
                    for (int i = 0; i < 9; i++) { float t = i * Tunnel.TwoPi / 8f; eye[i] = o * (18f + 1.5f * Mathf.Cos(t)) + f * (5.4f + 1.2f * Mathf.Sin(t)); w[i] = 0.42f; }
                    c[iron].Tube(eye, w, 7);
                    Links(c[rust], o * 19f + f * 5.6f, o * 52f + n * 9f + f * 11f, 1.5f, 3.6f);
                    for (int e = -1; e <= 1; e += 2) c[paint].Box(o * 17f + n * e * 3.4f + f * 4.7f, new Vector3(2.2f, 1f, 0.5f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                }
            await Slices.Breath;
            Raised(c.Done("mooring ring", body, crown), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
