using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    // The growths that live, or did (RSG-T186). See Growth for how a limb is drawn.

    /// <summary>Forked arms of coral that lean with the swell. Each arm snaps off by itself; the stem takes them all.</summary>
    internal sealed class CoralGrowth : Growth
    {
        static readonly int[] Arms = { 0, 2, 3, 6, 7 };     // of the generated coral: two antlers, a fan, two of tubes
        public override string Name => "Coral";
        public override float Sway => 0.8f;
        public override float Weight => 0.3f;
        Color glow;
        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(new Color(0.56f, 0.2f, 0.24f), Lift(t.Accent, 0.5f) * 0.7f, 0.3f);
            Chip = c * 1.2f;
            glow = Color.Lerp(new Color(1f, 0.75f, 0.35f), t.Accent, 0.3f);
            return new[] { Skins.Of(Surface.Hide, c, 3f, 0.1f), Skins.Of(Surface.Rock, Color.Lerp(c, Lift(t.Rock, 0.25f), 0.65f), 4.5f, 0.05f), Look.Glow(glow, 1.4f), Skins.Of(Surface.Hide, Color.Lerp(c, new Color(0.85f, 0.7f, 0.6f), 0.4f), 2.4f, 0.12f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 1, v);
            for (int i = 0; i < 4; i++) c.On(0).Limb(new[] { V(14.8f, 1.4f * S(v, i), S(v, i + 4)), V(12.6f, 1.9f * S(v, i + 8), 1.5f * S(v, i + 12)), V(11f + 0.8f * H(v, i + 16), 2.1f * S(v, i + 20), 2f * S(v, i + 24)) }, new[] { 0.7f, 0.4f, 0.2f }, 8, 4);
            Run(c.On(0), v, 15.5f, 10.5f, 1.25f, 0.85f, 9, 5, rough: 0.1f, wind: 0.4f);
            int neck = c.Part("Stem", root, 4, true);
            Run(c.On(0), v, 10.9f, 7.9f, 0.85f, 0.62f, 9, 5, rough: 0.12f, wind: 0.4f);
            for (int i = 0; i < 6; i++) c.On(1).Lump(Line(v, 8.2f + 0.45f * i, 0.4f) + V(0f, 0.6f * S(v, i + 30), -0.45f), Vector3.one * (0.24f + 0.14f * H(v, i + 36)), Quaternion.identity, 0.19f, 7, 5);
            c.On(0).Reach("coral", Arms[v % 5], 0, V(10.8f, 0f), V(4.6f + 1.2f * H(v, 40), 0.7f * S(v, 41), 0.8f * S(v, 42)), 0.8f, 360f * H(v, 43));
            for (int k = -1; k <= 1; k += 2)
            {
                c.Part("Arm", neck, 2);
                Vector3 from = V(11.6f, 0.7f * k, 0.4f * S(v, 45 + k)), tip = V(6.3f + 1.4f * H(v, 48 + k), (1.6f + 0.6f * H(v, 51 + k)) * k, 1.4f * S(v, 54 + k));
                c.On(3).Reach("coral", Arms[(v + 3 + k) % 5], 1, from, tip, 0.8f, 200f * H(v, 57 + k));
                for (int j = 0; j < 4; j++) c.On(2).Lump(Vector3.Lerp(from, tip, 0.4f + 0.15f * j) + V(0f, 0.2f * S(v, j + k + 60), -0.4f), Vector3.one * 0.07f, Quaternion.identity, 0f, 5, 4);
            }
        }

        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all)
                if (q.Shape.Neck) o.Shatter(q, 0.9f, 8);
                else o.Tumble(q, -Out(l) * 1.5f + new Vector3(S(q.I), 1f, 0f), new Vector3(S(q.I, 3), S(q.I, 4), 1f).normalized, 80f, q.Shape.Middle, 0.7f);
            Effects.I.Sparkle(at, glow, 5, 0.7f);
            DigDust.Puff(at, Chip, 1f, 8, o.Speed);
            Crack(p, 1.1f, 0.08f);
        }
    }

    /// <summary>Roots plaited together, with thorns. They feel their way in as you come; cut one and the rest of it draws back into the wall.</summary>
    internal sealed class RootGrowth : Growth
    {
        static readonly int[] Boughs = { 6, 8, 9, 2 };
        public override string Name => "Roots";
        public override float Sway => 0.5f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(new Color(0.3f, 0.21f, 0.13f), Lift(t.Rock, 0.3f), 0.35f);
            Chip = new Color(0.42f, 0.34f, 0.2f);
            return new[] { Skins.Of(Surface.Hide, c, 2.6f, 0.05f), Skins.Of(Surface.Hide, c * 0.7f, 2.2f, 0.04f), Skins.Of(Surface.Hide, Color.Lerp(c, new Color(0.7f, 0.62f, 0.42f), 0.55f), 1.6f, 0.08f), Ground() };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 3, v);
            for (int i = 0; i < 5; i++) c.On(i % 2).Limb(new[] { V(20f, 3f * S(v, i), 2.4f * S(v, i + 5)), V(15.5f, 2.4f * S(v, i + 10), 1.6f * S(v, i + 15)), V(12.5f, 0.7f * S(v, i + 20), 0.6f * S(v, i + 25)), V(10.4f, 0.4f * S(v, i + 30), 0f) }, new[] { 0.8f, 0.62f, 0.52f, 0.42f }, 8, 4);
            int neck = c.Part("Plait", root, 4, true);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f;
                Run(c.On(i % 2), v, 11.2f, 6f, 0.44f, 0.3f, 8, 10, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.42f, 0.95f, 0.1f);
            }
            for (int i = 0; i < 2; i++) c.On(i).Reach("roots", Boughs[(v + i * 2) % 4], i, V(14.5f, 0.6f * (i * 2 - 1), 0.4f * S(v, i + 60)), V(4.6f + 2f * H(v, i + 62), 0.5f * S(v, i + 64) + 1.2f * i, 1.2f * S(v, i + 66)), 0.9f, 360f * H(v, i + 68));
            for (int i = 0; i < 5; i++) Thorns(c.On(2), v, 6.4f + 0.9f * i, i, 0.95f);
            for (int i = 0; i < 2; i++)
            {
                c.Part("Tendril", neck, 2);
                float k = i == 0 ? 1f : -1f;
                Vector3 from = Line(v, 6.3f) + V(0f, 0.25f * k);
                c.On(i).Limb(new[] { from, from + V(-1.2f, 0.45f * k, 0.5f * S(v, i + 50)), from + V(-2.3f, 0.25f * k, 0.9f * S(v, i + 50)), from + V(-3f, -0.25f * k, 0.6f * S(v, i + 54)) }, new[] { 0.3f, 0.22f, 0.13f, 0.03f }, 7, 5);
                for (int j = 0; j < 3; j++) c.On(2).Thorn(from + V(-0.5f - 0.6f * j, 0.38f * k), V(-0.1f, 0.42f * k, -0.2f), V(-0.3f, 0f), 0.08f);
            }
        }

        static void Thorns(Sculpt s, int v, float x, int i, float len)
        {
            float a = i * 2.4f + v;
            Vector3 o = V(0f, Mathf.Cos(a), Mathf.Sin(a));
            s.Thorn(Line(v, x) + o * 0.62f, o * len * 0.6f, V(-len * 0.5f, 0f), 0.13f);
        }

        public override void Risen(Outcrop o, Outcrop.Limb l) => l.Draw = l.DrawTo = 1.7f;
        public override void Live(Outcrop o, Outcrop.Limb l, float dt, Game g) { if (!l.Cut) l.DrawTo = o.Away < 85f ? 0f : 1.7f; }
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Tumble(q, -Out(l) * 2f, new Vector3(S(q.I), 0.4f, 1f).normalized, 120f, q.Shape.Middle, 0.6f);
            DigDust.Puff(at, Chip, 0.9f, 9, o.Speed);
            AudioHub.I.Play(Sfx.Boom, 0.22f, 1.5f);
            if (l.Cut) { l.DrawTo = 3f; Juice.I.Shake(0.07f); }
        }
    }

    /// <summary>A great rib or tusk, bent over the lane. It bears a good deal and shows it, then snaps clean and goes spinning.</summary>
    internal sealed class BoneGrowth : Growth
    {
        public override string Name => "Bone";
        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(new Color(0.62f, 0.56f, 0.45f), Lift(t.Rock, 0.55f), 0.3f);
            Chip = c * 1.15f;
            return new[] { Skins.Of(Surface.Stone, c, 5f, 0.07f), Skins.Of(Surface.Stone, c * 0.55f, 3f, 0.04f), Ground() };
        }

        static readonly int[] Spine = { 0, 3, 7, 5 };

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 2, v);
            // The backbone it hangs from, and ribs of what died here.
            for (int i = 0; i < 3; i++) c.On(0).Piece("bones", Spine[(v + i) % 4], 1, Matrix4x4.TRS(V(13.4f + 2.2f * i, 0.4f * S(v, i), 1.2f - 0.3f * i), Quaternion.Euler(20f * S(v, i + 3), 60f * S(v, i + 5), 90f + 15f * S(v, i + 7)), Vector3.one * (4.6f + 0.6f * i)));
            c.On(0).Reach("bones", v % 2 == 0 ? 9 : 6, 1, V(16f, 1.4f, 0.8f), V(9.9f, 2.4f, 1.4f), 1.2f, 90f * v);
            int neck = c.Part("Rib", root, 6, true);
            c.On(0).Reach("bones", v % 2 == 0 ? 6 : 9, 0, V(14.6f, 0f), V(4.2f + 1.2f * H(v, 20), 0.6f * S(v, 21), 0.6f * S(v, 22)), 1.15f, 360f * H(v, 23));
            c.Part("Tip", neck, 3);
            c.On(1).Reach("bones", v < 2 ? 8 : 9, 1, V(12.4f, -0.6f, 0.5f), V(6.8f + H(v, 25), -1.7f, 1f * S(v, 26)), 1.1f, 360f * H(v, 27));
        }

        public override void Hurt(Outcrop o, Outcrop.Part p, Vector3 at) { if (p.Hp == 2) { AudioHub.I.Play(Sfx.Boom, 0.16f, 1.8f); DigDust.Puff(at, Chip, 0.8f, 6, o.Speed); } }
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            Vector3 pivot = p.Shape.Middle;
            int side = o.AwayFromWay(l);
            foreach (var q in all) o.Tumble(q, Round(l, side) * 2.5f - Out(l) * 2f, new Vector3(0.3f, 0.2f, 1f).normalized, 150f * side, pivot, 0.75f);
            DigDust.Puff(at, Chip, 1f, 10, o.Speed);
            Crack(p, 1.45f, 0.12f);
        }
    }

    /// <summary>Kelp, standing up from the bed and swinging wide on the swell. A shot or two cuts a stand of it, and what is cut floats up and away.</summary>
    internal sealed class KelpGrowth : Growth
    {
        public override string Name => "Kelp";
        public override bool Upright => true;
        public override float Sway => 1.7f;
        public override float Beat => 0.9f;
        public override float Weight => -0.16f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(new Color(0.24f, 0.33f, 0.11f), Lift(t.Rock, 0.35f), 0.3f);
            Chip = c * 1.3f;
            return new[] { Skins.Of(Surface.Hide, c, 2.4f, 0.07f), Skins.Of(Surface.Hide, c * 1.35f, 3f, 0.1f), Skins.Of(Surface.Hide, new Color(0.55f, 0.46f, 0.18f), 1.2f, 0.12f), Ground() };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 3, v);
            for (int i = 0; i < 9; i++) c.On(0).Limb(new[] { V(15.4f, 2f * S(v, i), 1.6f * S(v, i + 9)), V(14f, 1.2f * S(v, i + 18), S(v, i + 27)), V(13f, 0.3f * S(v, i + 36), 0f) }, new[] { 0.14f, 0.2f, 0.16f }, 6, 3);
            for (int i = 0; i < 3; i++) Stalk(c, v, i, 13.6f, 10.4f, 0);
            int neck = c.Part("Stalks", root, 3, true);
            for (int i = 0; i < 3; i++) Stalk(c, v, i, 10.7f, 6f, 4);
            for (int i = 0; i < 3; i++) { c.Part("Head", neck, 1); Stalk(c, v, i, 6.3f, 2.8f + 1.4f * H(v, i), 4); }
        }

        static void Stalk(Cut c, int v, int i, float x0, float x1, int blades)
        {
            Vector2 off = new Vector2((i - 1) * 0.62f, 0.5f * S(v, i + 70));
            Run(c.On(0), v + i, x0, x1, 0.17f, 0.13f, 7, 6, off, 0.12f);
            for (int b = 0; b < blades; b++)
            {
                float x = Mathf.Lerp(x0, x1, (b + 0.6f) / blades), k = b % 2 == 0 ? 1f : -1f;
                Vector3 at = Line(v + i, x) + V(0f, off.x, off.y);
                c.On(2).Lump(at + V(-0.05f, 0.18f * k, 0f), new Vector3(0.24f, 0.14f, 0.14f), Quaternion.identity, 0.05f, 7, 5);
                c.On(1).Limb(new[] { at, at + V(-0.7f, 0.42f * k, -0.2f), at + V(-1.5f, 0.55f * k, 0.25f * S(b, i)), at + V(-2.3f, 0.35f * k, 0.5f * S(b, i)) }, new[] { 0.02f, 0.055f, 0.05f, 0.005f }, 5, 3, 6f);
            }
        }

        public override void Chips(Outcrop o, Vector3 at, int n) { DigDust.Puff(at, Chip, 0.4f, n, o.Speed); AudioHub.I.Play(Sfx.Hit, 0.14f, 0.45f); }
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Tumble(q, new Vector3(1.2f * S(q.I, l.I), 1.8f, 0f), new Vector3(0.4f, 1f, 0.5f).normalized, 40f, q.Shape.Middle, 1.1f);
            DigDust.Puff(at, Chip, 0.8f, 8, o.Speed);
            AudioHub.I.Play(Sfx.Boom, 0.16f, 1.6f);
        }
    }

    /// <summary>Strings of live flesh stretched off the wall. They reach further in as you come. A cut one snaps back and bleeds.</summary>
    internal sealed class SinewGrowth : Growth
    {
        public override string Name => "Sinew";
        public override float Sway => 0.9f;
        public override float Beat => 2f;
        Color blood;
        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(new Color(0.56f, 0.25f, 0.2f), Lift(t.Rock, 0.45f), 0.4f);
            Chip = c;
            blood = Color.Lerp(new Color(0.5f, 0.12f, 0.08f), t.Accent, 0.2f);
            return new[] { Skins.Of(Surface.Hide, c, 2.6f, 0.1f), Skins.Of(Surface.Hide, c * 1.35f, 1.8f, 0.14f), Skins.Of(Surface.Hide, Color.Lerp(c, new Color(0.8f, 0.72f, 0.5f), 0.5f), 1.4f, 0.12f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            for (int i = 0; i < 5; i++) c.On(0).Lump(V(14f + 1.9f * i, S(v, i), 0.8f * S(v, i + 5)), new Vector3(1.9f, 1.7f + 0.4f * i, 1.9f + 0.4f * i), Quaternion.identity, 0.09f, 10, 7);
            for (int i = 0; i < 4; i++) c.On(1).Limb(new[] { V(15f, 2f * S(v, i + 10), S(v, i + 14)), V(12.4f, 0.9f * S(v, i + 18), 0.6f * S(v, i + 22)), V(10.4f, 0.45f * S(v, i + 26), 0f) }, new[] { 0.9f, 0.42f, 0.34f }, 9, 5);
            int neck = c.Part("Strings", root, 3, true);
            for (int i = 0; i < 4; i++) Run(c.On(i % 2), v + i, 11f, 5.6f, 0.34f, 0.24f, 8, 9, new Vector2((i - 1.5f) * 0.42f, 0.4f * S(v, i + 30)), 0.2f, 0.18f, 1f, 0.4f);
            for (int i = 0; i < 3; i++) c.On(0).Lump(Line(v, 7f + 1.4f * i, 0.4f), new Vector3(0.5f, 0.75f, 0.12f), Quaternion.Euler(0f, 0f, 20f * S(v, i)), 0.1f, 9, 5);
            for (int i = 0; i < 2; i++)
            {
                c.Part("Feeler", neck, 1);
                float k = i == 0 ? 1f : -1f;
                Vector3 at = Line(v, 5.9f, 0.4f) + V(0f, 0.35f * k);
                c.On(1).Limb(new[] { at + V(0.4f, 0f), at + V(-1f, 0.3f * k, 0.4f * S(v, i)), at + V(-1.9f, 0.05f * k, 0.6f * S(v, i)) }, new[] { 0.26f, 0.18f, 0.1f }, 8, 5);
                c.On(2).Lump(at + V(-2.05f, 0.05f * k, 0.6f * S(v, i)), new Vector3(0.36f, 0.26f, 0.26f), Quaternion.identity, 0.05f, 9, 6);
            }
        }

        public override void Risen(Outcrop o, Outcrop.Limb l) => l.Draw = l.DrawTo = 1.4f;
        public override void Live(Outcrop o, Outcrop.Limb l, float dt, Game g) { if (!l.Cut) l.DrawTo = o.Away < 80f ? 0f : 1.4f; }
        public override void Chips(Outcrop o, Vector3 at, int n) { DigDust.Puff(at, blood, 0.5f, n, o.Speed); AudioHub.I.Play(Sfx.Hit, 0.2f, 0.4f); }
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Shatter(q, 0.8f, q.Shape.Neck ? 7 : 3);
            DigDust.Puff(at, blood, 1.5f, 12, o.Speed);
            AudioHub.I.Play(Sfx.Boom, 0.3f, 0.5f);
            if (l.Cut) l.DrawTo = 3.2f;
        }
    }

    /// <summary>Shelves of fungus, one above another on a stem. A burst cap throws up spores, and the spores set the next one off.</summary>
    internal sealed class ShelfGrowth : Growth
    {
        static readonly int[] Hoods = { 2, 5, 3, 7 }, Small = { 6, 0, 9, 8, 4 };
        public override string Name => "Fungus";
        public override bool Faced => true;
        public override float Sway => 0.35f;
        Color spore;
        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(new Color(0.42f, 0.3f, 0.38f), Lift(t.Rock, 0.4f), 0.35f);
            Chip = c * 1.2f;
            spore = Color.Lerp(new Color(0.75f, 0.7f, 0.45f), t.Accent, 0.45f);
            return new[] { Skins.Of(Surface.Hide, c, 3f, 0.08f), Skins.Of(Surface.Hide, Color.Lerp(c, new Color(0.8f, 0.72f, 0.62f), 0.45f), 2f, 0.12f), Look.Glow(spore, 1.2f), Ground() };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 3, v);
            Run(c.On(1), v, 16f, 10.5f, 1.2f, 0.7f, 9, 5, rough: 0.1f, wind: 0.5f);
            for (int i = 0; i < 4; i++) Cap(c, V(12f + 1.1f * i, 1.5f * S(v, i), 1.2f * S(v, i + 5)), 1f + 0.4f * H(v, i + 10), v * 5 + i);
            int neck = c.Part("Stem", root, 3, true);
            Run(c.On(1), v, 10.9f, 5.8f, 0.6f, 0.36f, 9, 7, rough: 0.1f, wind: 0.5f);
            c.On(0).Reach("fungus", Hoods[v % 4], 0, V(13.6f, 0f), V(4.6f + 1.2f * H(v, 40), 0.8f * S(v, 41), 0.6f * S(v, 42)), 0.75f, 360f * H(v, 43));
            for (int i = 0; i < 3; i++)
            {
                c.Part("Cap", neck, 2);
                float k = i % 2 == 0 ? 1f : -1f;
                float x = 11.8f - 0.7f * i;
                c.On(i % 2).Reach("fungus", Small[(v + i) % 5], 1, V(x, 0.4f * k, 0.3f), V(x - 4.2f - H(v, i + 20), (1.2f + 0.6f * H(v, i + 24)) * k, 1.3f * S(v, i + 28)), 0.8f, 120f * i);
            }
        }

        // A hood: domed above, hollowed under, its rim uneven, its gills alight.
        static void Cap(Cut c, Vector3 at, float r, int seed)
        {
            const int n = 14;
            var rings = new List<Vector3[]>();
            float[] rad = { 0.16f, 0.62f, 0.95f, 1f, 0.55f, 0.2f }, high = { -0.52f, -0.42f, -0.12f, 0.04f, 0.02f, 0.2f };
            Quaternion q = Quaternion.Euler(12f * S(seed), -56f + 14f * S(seed, 1), 0f);       // its crown to whoever comes
            for (int i = 0; i < rad.Length; i++)
            {
                var ring = new Vector3[n];
                for (int k = 0; k < n; k++)
                {
                    float a = k * Tunnel.TwoPi / n, edge = Mathf.Lerp(1f, Forms.Edge(a, seed, 3), rad[i]);
                    ring[k] = at + q * V(high[i] * r, Mathf.Cos(a) * rad[i] * r * edge, Mathf.Sin(a) * rad[i] * r * edge);
                }
                rings.Add(ring);
            }
            Forms.Loft(c.On(0), rings);
            for (int k = 0; k < 7; k++) { float a = k * Tunnel.TwoPi / 7f; c.On(2).Beam(at + q * V(0.16f * r, Mathf.Cos(a) * 0.3f * r, Mathf.Sin(a) * 0.3f * r), at + q * V(0.07f * r, Mathf.Cos(a) * 0.8f * r, Mathf.Sin(a) * 0.8f * r), 0.05f); }
        }

        public override void Chips(Outcrop o, Vector3 at, int n) { DigDust.Puff(at, spore, 0.6f, n, o.Speed); AudioHub.I.Play(Sfx.Hit, 0.18f, 0.5f); }
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Shatter(q, 0.7f, q.Shape.Neck ? 7 : 4);
            DigDust.Puff(at, spore, 2f, 16, o.Speed);
            AudioHub.I.Play(Sfx.Boom, 0.24f, 0.8f);
            o.Onward(l, 0.45f, 1, 3);
        }
    }
}
