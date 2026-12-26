using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    // The growths of rock, ice and glass (RSG-T186). See Growth for how a limb is drawn.

    /// <summary>A spray of long crystals out of dark rock. It rings when it is hit, and one that shatters sets off the next.</summary>
    internal sealed class CrystalGrowth : Growth
    {
        protected override Sfx Voice => Sfx.Glass;
        public override string Name => "Crystal";
        protected override float Crease => 0.8f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Lift(Color.Lerp(t.Accent, new Color(0.45f, 0.42f, 0.7f), 0.35f), 0.62f) * 0.85f;
            Chip = c;
            return new[] { Skins.Of(Surface.Ice, c, 3.2f, 0.22f, t.Accent * 0.5f), Ground(), Skins.Of(Surface.Ice, c * 0.62f, 2.4f, 0.12f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 1, v);
            for (int i = 0; i < 4; i++) c.On(i % 2 * 2).Reach("crystal_cluster", v * 3 + i, 1, V(16.2f, 1.5f * S(v, i), 1.3f * S(v, i + 9)), V(10f + 1.4f * H(v, i + 18), 2.9f * S(v, i + 27), 2.4f * S(v, i + 36)), 0.9f, 90f * i);
            int neck = c.Part("Shaft", root, 4, true);
            c.On(0).Reach("crystal_cluster", v * 2 + 5, 0, V(15.6f, 0.4f * S(v, 63), 0f), V(4.4f + 1.4f * H(v, 60), 0.7f * S(v, 61), 0.8f * S(v, 62)), 0.72f, 360f * H(v, 64));
            for (int k = -1; k <= 1; k += 2)
            {
                c.Part("Blade", neck, 2);
                float x = 6.2f + 1.5f * H(v, 73 + k);
                c.On(k < 0 ? 0 : 2).Reach("crystal_cluster", v + 4 + k * 3, 1, V(13.4f, 0.5f * k, 0.5f * S(v, 70 + k)), V(x, k * (1.5f + 0.6f * H(v, 76 + k)), 1.5f * S(v, 79 + k)), 0.6f, 200f * H(v, 82 + k));
            }
        }

        public override void Chips(Outcrop o, Vector3 at, int n)
        {
            Effects.I.Sparkle(at, Chip, 2, 0.6f);
            DigDust.Puff(at, Chip, 0.3f, n, o.Speed);
            Ring(0.16f, 1.5f + 0.5f * Random.value);
        }
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Shatter(q, 1.35f, q.Shape.Neck ? 9 : 4);
            Effects.I.Sparkle(at, Chip, p.Shape.Neck ? 12 : 5, 1.2f);
            DigDust.Puff(Mid(p), Chip, 1.1f, 12, o.Speed);
            Ring(0.5f, 1.05f + 0.16f * l.Hops);
            Crack(p, 1.7f);
            if (p.Shape.Neck) o.Onward(l, 0.17f, 3, 3);
        }
    }

    /// <summary>A hanging sheet of icicles. A crack runs on through it, and it drops as a curtain does, one length after another.</summary>
    internal sealed class IceGrowth : Growth
    {
        protected override Sfx Voice => Sfx.Ice;
        public override string Name => "Ice";
        public override bool Upright => true;
        protected override float Crease => 0.6f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(new Color(0.5f, 0.68f, 0.86f), Lift(t.Rock, 0.7f), 0.25f);
            Chip = new Color(0.8f, 0.9f, 1f);
            return new[] { Skins.Of(Surface.Ice, c, 3.4f, 0.12f), Ground(), Skins.Of(Surface.Ice, c * 0.72f, 5f, 0.06f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 1, v);
            for (int i = 0; i < 4; i++) c.On(2).Reach("dripstone", v * 2 + i, 1, V(17f, 1.4f * (i - 1.5f), 0.9f * S(v, i + 50)), V(9.9f + 1.7f * H(v, i + 55), 1.6f * (i - 1.5f), 1.2f * S(v, i + 60)), 1.05f, 80f * i);
            int neck = c.Part("Sheet", root, 4, true);
            c.On(0).Reach("cliff", v + 1, 0, V(13.8f, 0f), V(6.4f + H(v, 5), 0.4f * S(v, 6), 0.3f * S(v, 7)), 0.72f, 360f * H(v, 8));
            for (int i = 0; i < 3; i++)
            {
                c.Part("Icicle", neck, 1);
                float y = (i - 1f) * 0.85f, z = 0.5f * S(v, i);
                c.On(0).Reach("dripstone", v + i * 2, 1, V(12.2f, y * 0.8f, z), V(3.8f + 2.6f * H(v, i + 20), y, z), 0.62f, 120f * i);
            }
        }

        public override void Chips(Outcrop o, Vector3 at, int n) { DigDust.Puff(at, Chip, 0.4f, n + 2, o.Speed); Ring(0.1f, 2f); }
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            DigDust.Puff(at, Chip, 0.9f, 12, o.Speed);
            if (!p.Shape.Neck) { o.Shatter(p, 1f, 3); Ring(0.25f, 1.8f); return; }
            foreach (var q in all) o.Tumble(q, new Vector3(0f, -1.5f, 0f), Vector3.right, 14f, p.Shape.Middle, 0.7f);
            Crack(p, 1.35f);
            Ring(0.35f, 0.8f);
            o.Onward(l, 0.13f, 3, 4);
        }
    }

    /// <summary>A sheaf of six-sided columns. The one you break topples against the next, and that against the next again, away from the
    /// way that is free.</summary>
    internal sealed class ColumnGrowth : Growth
    {
        public override string Name => "Columns";
        public override bool Upright => true;
        protected override float Crease => 2f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Lift(Place.Tint(Kin.Rock), 0.2f);
            Chip = c * 1.3f;
            return new[] { Skins.Of(Surface.Rock, c, 4.2f, 0.05f), Skins.Of(Surface.Rock, c * 0.84f, 4.2f, 0.04f) };
        }

        static readonly Vector2[] Set = { new Vector2(0f, 0f), new Vector2(0.78f, 0.1f), new Vector2(-0.76f, -0.08f), new Vector2(0.4f, 0.72f), new Vector2(-0.38f, 0.7f), new Vector2(0.4f, -0.7f), new Vector2(-0.4f, -0.72f) };

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            for (int i = 0; i < Set.Length; i++)
                for (int k = 0; k < 2; k++)
                {
                    float x = 10.3f + 1.1f * H(v, i) + 2.6f * k, wide = 1f + 0.95f * k;
                    Column(c.On(i % 2), x, 25f, Set[i] * wide + new Vector2(0.2f * S(v, i + 9), 0f), 0.44f + 0.36f * k);
                }
            int neck = c.Part("Columns", root, 5, true);
            for (int i = 0; i < Set.Length; i++) Column(c.On(i % 2), i < 3 ? 6.4f + 1.1f * H(v, i + 20) : 7.2f + 1.9f * H(v, i + 20), 11f, Set[i], 0.44f);
            for (int i = 0; i < 2; i++)
            {
                c.Part("Head", neck, 2);
                Column(c.On(i), 3.8f + 1.8f * H(v, i + 30), 7.6f, Set[i], 0.4f);
            }
        }

        // Jointed across, as cooled lava is: every drum of it a hair out of line with the last.
        static void Column(Sculpt s, float x0, float x1, Vector2 at, float r)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt((x1 - x0) / 1.7f));
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(x0, x1, i / (float)n), b = Mathf.Lerp(x0, x1, (i + 1f) / n), w = r * (1f + 0.07f * S(i, Mathf.RoundToInt(at.x * 10f + at.y * 37f)));
                s.Tube(new[] { V(a, at.x, at.y), V(a + 0.06f, at.x, at.y), V(b, at.x, at.y) }, new[] { w * 0.9f, w, w }, 6);
            }
        }

        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            DigDust.Puff(at, Chip, 1.4f, 8, o.Speed);
            Crack(p, 0.75f, 0.14f);
            if (!p.Shape.Neck) { o.Shatter(p, 0.9f, 4); return; }
            int side = o.AwayFromWay(l);
            foreach (var q in all) o.Tumble(q, Round(l, side) * 2f, Vector3.forward, -side * 75f, V(10.8f, 0f), 0.85f);
            o.Onward(l, 0.38f, 99, 3, side);
        }
    }

    /// <summary>Stone that has dripped for an age. Each point hangs by its own neck and drops straight, and the shock of it loosens the next.</summary>
    internal sealed class DripGrowth : Growth
    {
        public override string Name => "Dripstone";
        public override bool Upright => true;
        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(Lift(Place.Tint(Kin.Rock), 0.3f), new Color(0.44f, 0.36f, 0.27f), 0.3f);
            Chip = c * 1.2f;
            return new[] { Skins.Of(Surface.Stone, c, 3.6f, 0.06f), Ground() };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 1, v);
            for (int i = 0; i < 5; i++) c.On(0).Reach("dripstone", v * 3 + i, 1, V(16.6f, 1.9f * S(v, i + 57), 1.7f * S(v, i + 64)), V(10f + 1.8f * H(v, i + 50), 2.1f * S(v, i + 57), 1.8f * S(v, i + 64)), 1f, 70f * i);
            for (int i = 0; i < 3; i++)
            {
                bool big = i == v % 3;
                float y = (i - 1) * 1.05f + 0.15f * S(v, i), z = 1.1f * S(v, i + 9);
                c.Part("Point", root, big ? 4 : 2, true);
                c.On(0).Reach("dripstone", big ? v + 3 : 7 + (v + i) % 3, big ? 0 : 1, V(big ? 16f : 14.6f, y, z), V((big ? 3.8f : 5.4f) + 1.6f * H(v, i + 5), y + 0.2f * S(v, i + 12), z), big ? 0.75f : 0.9f, 120f * H(v, i + 15));
            }
        }

        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            DigDust.Puff(p.T.TransformPoint(V(11f, p.Shape.Middle.y, p.Shape.Middle.z)), Chip, 1.1f, 8, o.Speed);
            foreach (var q in all) o.Tumble(q, new Vector3(0f, -4f, 0f), Vector3.forward, 0f, q.Shape.Middle, 0.8f);
            Crack(p, 0.95f);
            o.Onward(l, 0.4f, 2, 2);
        }
    }

    /// <summary>A crust of cooled lava over a vein that is not. The crust comes off in plates; the vein glows through, and must be cut as well.</summary>
    internal sealed class LavaGrowth : Growth
    {
        protected override Sfx Voice => Sfx.Fire;
        public override string Name => "Lava Crust";
        public override float Heat => 1f;
        static readonly Color Fire = new Color(1f, 0.42f, 0.1f);
        protected override float Crease => 0.75f;
        protected override Material[] Dress(Theme t)
        {
            Chip = new Color(0.2f, 0.14f, 0.12f);
            return new[] { Skins.Of(Surface.Rock, new Color(0.19f, 0.14f, 0.125f), 4f, 0.05f), Skins.Of(Surface.Molten, new Color(0.4f, 0.17f, 0.09f), 3f, 0.4f, Fire * 1.5f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 0, v);
            Run(c.On(1), v, 15f, 10.4f, 1.2f, 0.75f, 9, 5, rough: 0.12f);
            Plates(c.On(0), v, 10.9f, 15f, 1.5f, 12, 0);
            c.Part("Vein", root, 2, true);
            Run(c.On(1), v, 11.2f, 6.3f, 0.66f, 0.42f, 9, 7, rough: 0.16f);
            c.Part("Crust", 1, 4, true);
            Plates(c.On(0), v, 6.7f, 11f, 1f, 17, 30);
            c.Part("Spatter", 2, 2);
            Run(c.On(1), v, 6.8f, 3.6f, 0.4f, 0.08f, 7, 5, rough: 0.2f);
            Plates(c.On(0), v, 4.4f, 6.7f, 0.55f, 7, 60);
        }

        // Plates round the vein with gaps between them, so that it shows.
        static void Plates(Sculpt s, int v, float x0, float x1, float r, int n, int seed)
        {
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(x0, x1, (i + 0.5f) / n), a = i * 2.4f + v;
                Vector3 o = V(0f, Mathf.Cos(a), Mathf.Sin(a)), at = Line(v, x) + o * r * 0.62f;
                s.Lump(at, new Vector3(0.75f + 0.3f * H(v, i + seed), r * 0.62f, 0.26f + 0.12f * H(v, i + seed + 9)), Quaternion.LookRotation(o, Vector3.right) * Quaternion.Euler(14f * S(v, i + seed + 3), 14f * S(v, i + seed + 5), 90f + 25f * S(v, i + seed + 7)), 0.2f, 7, 4);
            }
        }

        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            bool vein = p.Shape.Name == "Vein";
            foreach (var q in all) o.Shatter(q, 1.1f, q.Shape.Neck ? 9 : 4, 1f);
            DigDust.Puff(at, vein ? Fire * 1.4f : Chip, 1.2f, 14, o.Speed);
            Effects.I.Debris(at, vein ? Fire : Chip, 4, 0.8f);
            Crack(p, vein ? 0.6f : 0.85f, 0.14f);
        }
        public override void Live(Outcrop o, Outcrop.Limb l, float dt, Game g)
        {
            // Laid bare, it drips.
            if (!l.Parts[2].Gone || l.Parts[1].Gone || o.Away > 90f || o.Away < 0f || Random.value > dt * 14f) return;
            DigDust.Run(l.T.TransformPoint(Line(0, 6.3f + 4f * Random.value)), Fire * 1.5f, 2, o.Speed);
        }
    }

    /// <summary>What lightning left in the sand: branching tubes of glass. The most brittle of them all; one crack runs through every limb.</summary>
    internal sealed class GlassGrowth : Growth
    {
        protected override Sfx Voice => Sfx.Glass;
        public override string Name => "Fulgurite";
        protected override float Crease => 0.5f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(new Color(0.62f, 0.56f, 0.44f), Lift(t.Rock, 0.6f), 0.3f);
            Chip = c * 1.2f;
            return new[] { Skins.Of(Surface.Ice, c, 2.2f, 0.14f), Ground(), Skins.Of(Surface.Sand, c * 0.7f, 3f, 0.05f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 1, v);
            Bolt(c.On(2), v, V(17f, 0f), V(10.4f, 0f), 0.85f, 0.6f, 6, 0);
            for (int i = 0; i < 3; i++) Bolt(c.On(2), v, V(15f, 0.6f * S(v, i), 0f), V(11.6f + H(v, i), 2.2f * S(v, i + 3), 2f * S(v, i + 6)), 0.4f, 0.1f, 4, 9 + i);
            int neck = c.Part("Trunk", root, 2, true);
            Vector3 fork = V(7.2f, 0.3f * S(v, 20), 0f);
            Bolt(c.On(0), v, V(10.9f, 0f), fork, 0.56f, 0.4f, 5, 20);
            for (int i = 0; i < 4; i++)
            {
                c.Part("Branch", neck, 1);
                Vector3 from = i < 2 ? fork + V(0.2f, 0f) : V(9.6f - 0.9f * (i - 2), 0f), to = V((i < 2 ? 3.6f : 6.4f) + H(v, i + 24), (i % 2 == 0 ? 1f : -1f) * (0.7f + 0.6f * H(v, i + 28)), 1.6f * S(v, i + 32));
                Bolt(c.On(0), v, from, to, 0.3f, 0.09f, 5, 40 + i * 6);
                Vector3 mid = Vector3.Lerp(from, to, 0.55f);
                Bolt(c.On(0), v, mid, mid + V(-1.1f, 0.35f * S(v, i + 36), 0.9f * S(v, i + 40)), 0.16f, 0.04f, 3, 70 + i * 4);
            }
        }

        // It goes as the lightning went: straight, and then at once another way.
        static void Bolt(Sculpt s, int v, Vector3 a, Vector3 b, float r0, float r1, int n, int seed)
        {
            var at = new Vector3[n + 1]; var r = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, k = i == 0 || i == n ? 0f : 0.34f;
                at[i] = Vector3.Lerp(a, b, u) + V(0f, k * S(v * 9 + seed, i), k * S(v * 9 + seed, i + 12));
                r[i] = Mathf.Lerp(r0, r1, u) * (1f + 0.25f * S(v * 9 + seed, i + 24));
            }
            s.Tube(at, r, 7);
        }

        public override void Chips(Outcrop o, Vector3 at, int n) { DigDust.Puff(at, Chip, 0.35f, n, o.Speed); Ring(0.12f, 2.3f); }
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Shatter(q, 1.5f, q.Shape.Neck ? 8 : 4);
            Effects.I.Sparkle(at, Chip, 6);
            DigDust.Puff(at, Chip, 0.8f, 10, o.Speed);
            Ring(0.4f, 1.7f + 0.12f * l.Hops);
            if (!p.Shape.Neck) return;
            Crack(p, 1.9f, 0.06f);
            o.Onward(l, 0.09f, 2, 5);
        }
    }

    /// <summary>A spur of the bare rock, with boulders wedged on it. Slow to break, and it comes down in great pieces.</summary>
    internal sealed class RockGrowth : Growth
    {
        public override string Name => "Rock";
        protected override float Crease => 0.8f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Lift(Place.Tint(Kin.Rock), 0.22f);
            Chip = c * 1.25f;
            return new[] { Skins.Of(Surface.Rock, c, 5f, 0.05f), Skins.Of(Surface.Rock, c * 0.72f, 4f, 0.04f), Ground() };
        }

        protected override void Shape(Cut c, int v)
        {
            // Spires of the place's own rock, each a different one, leaning out of the same foot (RSG-T353).
            int root = c.Root();
            Bed(c, 2, v);
            c.On(0).Reach("cliff", v, 0, V(22f, 0.5f * S(v, 1), 0.6f), V(9.8f, 0.9f * S(v, 2), 0.8f), 1.5f, 360f * H(v, 3));
            for (int i = 0; i < 2; i++) c.On(1).Reach("cliff", v * 2 + i + 3, 1, V(20f, 2f * (i * 2 - 1), 1.2f), V(10.2f + 1.6f * H(v, i + 5), (2f + H(v, i + 7)) * (i * 2 - 1), 1.6f * S(v, i + 9)), 1.3f, 90f * i);
            int neck = c.Part("Spur", root, 5, true);
            c.On(0).Reach("cliff", v + 5, 0, V(15.5f, 0.3f * S(v, 11), 0f), V(4.4f + 1.5f * H(v, 12), 0.9f * S(v, 13), 0.9f * S(v, 14)), 0.85f, 360f * H(v, 15));
            for (int k = -1; k <= 1; k += 2)
            {
                if (H(v, 20 + k) < 0.25f) continue;
                c.Part("Point", neck, 3);
                c.On(1).Reach("cliff", v * 3 + k + 1, 1, V(12.6f, 0.4f * k, -0.3f), V(6.4f + 1.6f * H(v, 24 + k), (1.2f + 0.6f * H(v, 27 + k)) * k, 1.3f * S(v, 30 + k)), 0.8f, 180f * H(v, 33 + k));
            }
        }

        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Tumble(q, new Vector3(0f, -1f, 0f) - Out(l) * 1.2f, new Vector3(S(l.I), S(l.I, 2), 1f).normalized, 46f, q.Shape.Middle, 0.35f + 0.25f * H(q.I));
            DigDust.Puff(at, Chip, 1.8f, 14, o.Speed);
            Crack(p, 0.65f, 0.16f);
        }
    }

    /// <summary>Salt in cubes, grown through one another. It cleaves flat: one layer, then the layer behind that.</summary>
    internal sealed class SaltGrowth : Growth
    {
        public override string Name => "Salt";
        protected override float Crease => 2f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(new Color(0.8f, 0.76f, 0.74f), Lift(t.Rock, 0.75f), 0.35f);
            Chip = c;
            return new[] { Skins.Of(Surface.Ice, c * 0.85f, 4f, 0.08f), Skins.Of(Surface.Stone, c * 0.62f, 4f, 0.05f), Ground() };
        }

        protected override void Shape(Cut c, int v)
        {
            int last = c.Root();
            Bed(c, 2, v);
            Cubes(c.On(1), v, 11.4f, 16.4f, 1.9f, 11, 0);
            for (int i = 0; i < 3; i++)
            {
                last = c.Part("Layer", last, 2, true);
                Cubes(c.On(0), v, 9.3f - 1.55f * i, 11.4f - 1.55f * i, 1.1f - 0.14f * i, 6, 20 + i * 10);
                Cubes(c.On(1), v, 9.4f - 1.55f * i, 10.7f - 1.55f * i, 0.8f, 2, 24 + i * 10);
            }
            c.Part("Cube", last, 1);
            Cubes(c.On(0), v, 4.2f, 6.2f, 0.62f, 4, 60);
        }

        static void Cubes(Sculpt s, int v, float x0, float x1, float r, int n, int seed)
        {
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, side = r * (0.75f + 0.65f * H(v, i + seed));
                s.Box(Line(v, Mathf.Lerp(x0, x1, u), 0.4f) + V(0f, 0.55f * r * S(v, i + seed + 5), 0.6f * r * S(v, i + seed + 8)), new Vector3(side * 1.15f, side, side), Quaternion.Euler(20f * S(v, i + seed + 2), 24f * S(v, i + seed + 3), 38f * S(v, i + seed + 4)));
            }
        }

        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Shatter(q, 1f, 6);
            DigDust.Puff(at, Chip, 1.2f, 10, o.Speed);
            Ring(0.2f, 1.3f);
            Crack(p, 1.3f, 0.07f);
        }
    }
}
