using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    // What was built here and has gone to ruin (RSG-T186). See Growth for how a limb is drawn.

    /// <summary>Pipes torn out of the wall. Cut one and it blows: the end left on the wall whips about, and its steam pushes the ship aside.</summary>
    internal sealed class PipeGrowth : Growth
    {
        public override string Name => "Pipes";
        protected override float Crease => 0.5f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Lift(Place.Tint(Kin.Plate), 0.26f);
            Chip = new Color(0.5f, 0.34f, 0.22f);
            return new[] { Skins.Of(Surface.Plate, Color.Lerp(c, new Color(0.42f, 0.25f, 0.15f), 0.35f), 2.6f, 0.06f), Skins.Of(Surface.Plate, c * 0.7f, 2f, 0.05f), Skins.Of(Surface.Plate, c, 4f, 0.05f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 2, v, true);
            for (int i = 0; i < 3; i++)
            {
                Vector3 o = Off(v, i);
                c.On(0).Limb(new[] { V(19f, o.y * 3f, 3f * S(v, i)), V(15f, o.y * 2.6f, 2.2f * S(v, i)), V(12.8f, o.y * 1.3f, o.z), V(10.3f, o.y, o.z) }, new[] { Wide(i), Wide(i), Wide(i), Wide(i) }, 10, 5);
                Flange(c.On(1), V(11.2f, o.y, o.z), Wide(i));
                Flange(c.On(1), V(14.4f, o.y * 2.3f, 2f * S(v, i)), Wide(i));
            }
            // The end that whips. It keeps clear of the ring however far it swings.
            c.Part("Loose End", root, 99, false, true, V(12.7f, 0f, -0.9f));
            c.On(0).Limb(new[] { V(1f, 0f, 0.6f), V(0f, 0f), V(-1.1f, 0.12f), V(-2.2f, 0f) }, new[] { 0.3f, 0.28f, 0.27f, 0.3f }, 9, 4);
            Flange(c.On(1), V(-1.9f, 0.02f), 0.28f);
            int neck = c.Part("Run", root, 4, true);
            for (int i = 0; i < 3; i++)
            {
                Vector3 o = Off(v, i);
                float end = 5.6f + 1.4f * H(v, i + 5);
                c.On(0).Rod(V(10.6f, o.y, o.z), V(end, o.y, o.z), Wide(i), 10);
                Flange(c.On(1), V(8.6f + 0.5f * S(v, i + 8), o.y, o.z), Wide(i));
                Flange(c.On(1), V(end + 0.12f, o.y, o.z), Wide(i));
            }
            for (int i = 0; i < 2; i++) c.On(1).Box(V(7.2f + 2.3f * i, 0f, 0.1f), new Vector3(0.24f, 2f, 0.7f));
            c.On(1).Hoop(V(9.3f, Off(v, 0).y, -0.95f), Vector3.right, Vector3.up, 0.42f, 0.06f, 14, 5).Rod(V(9.3f, Off(v, 0).y, -0.95f), V(9.3f, Off(v, 0).y, 0f), 0.08f);
            c.Part("Elbow", neck, 2);
            {
                Vector3 o = Off(v, 0);
                float end = 5.6f + 1.4f * H(v, 5), k = o.y > 0f ? -1f : 1f;
                c.On(0).Limb(new[] { V(end + 0.1f, o.y, o.z), V(end - 0.9f, o.y, o.z), V(end - 1.4f, o.y + 0.35f * k, o.z), V(end - 1.6f, o.y + 1.1f * k, o.z) }, new[] { Wide(0), Wide(0), Wide(0), Wide(0) * 0.9f }, 10, 5);
                Flange(c.On(1), V(end - 0.7f, o.y, o.z), Wide(0));
            }
        }

        static float Wide(int i) => i == 0 ? 0.42f : i == 1 ? 0.3f : 0.24f;
        static Vector3 Off(int v, int i) => V(0f, ((i + v) % 3 - 1) * 0.72f, 0.25f * S(v, i + 20));
        static void Flange(Sculpt s, Vector3 at, float r) => s.Rod(at + V(-0.09f, 0f), at + V(0.09f, 0f), r * 1.4f, 10);

        public override void Chips(Outcrop o, Vector3 at, int n) => Metal(o, at, n);
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Shatter(q, 1.2f, q.Shape.Neck ? 9 : 4);
            DigDust.Puff(at, new Color(0.75f, 0.78f, 0.8f), 2f, 4, o.Speed);
            Effects.I.Sparks(at, new Color(1f, 0.72f, 0.36f), 5);
            Crack(p, 1f, 0.12f);
            if (!l.Cut) return;
            o.Vents(l.Parts[1].T, V(-2.2f, 0f), Vector3.left);
            AudioHub.I.Play(Sfx.WallPass, 0.35f, 1.7f);
        }
        public override void Live(Outcrop o, Outcrop.Limb l, float dt, Game g)
        {
            if (!l.Cut) return;
            float a = l.CutAge * 9f + l.Phase;
            l.Parts[1].T.localRotation = Quaternion.Euler(0f, 16f * Mathf.Sin(a * 0.7f), 24f * Mathf.Sin(a));
        }
    }

    /// <summary>A length of lattice girder with the scaffold still on it. It lets go on one side first, swings on the bolts of the other, and tears off.</summary>
    internal sealed class GirderGrowth : Growth
    {
        public override string Name => "Girder";
        protected override float Crease => 2f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Lift(Place.Tint(Kin.Truss), 0.26f);
            Chip = c;
            return new[] { Skins.Of(Surface.Plate, Color.Lerp(c, new Color(0.45f, 0.24f, 0.14f), 0.25f), 2.4f, 0.06f), Skins.Of(Surface.Plate, c * 0.75f, 3f, 0.05f), Ground(out _) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 2, v, true);
            c.On(0).Truss(V(10.7f, 0f), V(20f, 0.8f * S(v)), 0f, 1.7f, 1.5f, 0.24f, 6);
            for (int k = -1; k <= 1; k += 2) c.On(1).Beam(V(12.6f, 0.8f * k, 0.6f), V(18f, 2.6f * k, 2f), 0.28f);
            for (int i = 0; i < 4; i++) c.On(1).Box(V(11f + 2.2f * i, (i % 2 == 0 ? 0.85f : -0.85f), -0.78f), new Vector3(0.8f, 0.6f, 0.1f), Forge.Turn(20f * S(v, i)));
            int neck = c.Part("Bay", root, 5, true);
            c.On(0).Truss(V(10.8f, 0f), V(6f, 0.15f * S(v, 9)), 0f, 1.6f, 1.4f, 0.22f, 4);
            for (int i = 0; i < 4; i++)
                for (int k = -1; k <= 1; k += 2)
                {
                    c.On(0).Beam(V(6.4f + 1.25f * i, -0.8f, 0.7f * k), V(6.4f + 1.25f * i, 0.8f, 0.7f * k), 0.13f);
                    c.On(0).Beam(V(6.4f + 1.25f * i, 0.8f * k, -0.7f), V(6.4f + 1.25f * i, 0.8f * k, 0.7f), 0.13f);
                }
            c.On(1).Box(V(9f, 0f, 0.15f), new Vector3(2.6f, 1.45f, 0.09f), Quaternion.Euler(4f * S(v, 10), 0f, 0f));      // a stage of planking
            for (int i = 0; i < 3; i++) c.On(1).Box(V(6.6f + 1.8f * i, (i % 2 == 0 ? -0.8f : 0.8f), -0.76f), new Vector3(0.7f, 0.55f, 0.1f), Forge.Turn(15f * S(v, i + 12)));
            for (int i = 0; i < 2; i++)
            {
                // Rails bent where it was torn off.
                c.Part("Torn Rail", neck, 2);
                float k = i == 0 ? 1f : -1f;
                Vector3 a = V(6.1f, 0.78f * k, -0.7f * k), b = a + V(-1.1f, 0.1f * k, 0.2f * S(v, i + 16)), d = b + V(-1f, -0.5f * k, 0.7f * S(v, i + 18));
                c.On(0).Beam(a, b, 0.22f).Beam(b, d, 0.19f).Beam(V(6.1f, 0.78f * k, 0.7f * k), b, 0.13f);
                c.On(1).Box(d, new Vector3(0.6f, 0.4f, 0.08f), Forge.Turn(50f * S(v, i + 20)));
            }
        }

        public override void Chips(Outcrop o, Vector3 at, int n) => Metal(o, at, n);
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            Effects.I.Sparks(at, new Color(1f, 0.72f, 0.36f), 8);
            Crack(p, 0.9f, 0.14f);
            if (!p.Shape.Neck) { o.Shatter(p, 1f, 3); return; }
            int side = o.AwayFromWay(l);
            foreach (var q in all) o.Tumble(q, Vector3.zero, Vector3.forward, -side * 95f, V(10.8f, (l.Flip ? -side : side) * 0.8f), 0.8f);
            AudioHub.I.Play(Sfx.Warning, 0.12f, 0.5f);
        }
    }

    /// <summary>Loose cables, still live, hanging in a bundle. Each is cut by itself with one shot, and lashes back.</summary>
    internal sealed class CableGrowth : Growth
    {
        public override string Name => "Cables";
        public override float Sway => 1.1f;
        public override float Beat => 1.6f;
        static readonly Color Arc = new Color(0.55f, 0.8f, 1f);
        protected override Material[] Dress(Theme t)
        {
            Color c = Lift(Place.Tint(Kin.Plate), 0.24f);
            Chip = c * 0.8f;
            return new[] { Skins.Of(Surface.Hide, new Color(0.13f, 0.13f, 0.145f), 1.6f, 0.05f), Skins.Of(Surface.Hide, Color.Lerp(new Color(0.34f, 0.14f, 0.09f), c, 0.3f), 1.6f, 0.05f), Skins.Of(Surface.Plate, c, 3f, 0.06f), Look.Glow(Arc, 1.8f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 2, v, true);
            c.On(2).Rod(V(14.6f, 0f), V(11.6f, 0f), 1.1f, 10, 0.85f).Rod(V(11.9f, 0f), V(11.4f, 0f), 1.2f, 10);
            for (int i = 0; i < 5; i++) Strand(c, v, i, 12f, 10.2f, false);
            for (int i = 0; i < 5; i++)
            {
                c.Part("Cable", root, 1, true);
                Strand(c, v, i, 10.4f, 3.2f + 2.6f * H(v, i), true);
            }
        }

        static void Strand(Cut c, int v, int i, float x0, float x1, bool end)
        {
            Vector2 off = new Vector2((i - 2) * 0.42f, 0.55f * S(v, i + 9));
            float r = 0.15f + 0.08f * H(v, i + 15);
            Run(c.On(i % 2), v + i * 2, x0, x1, r, r, 8, 9, off, 0.05f * S(v, i), 0f, 1f, 0.28f);
            Vector3 At(float x) => Line(v + i * 2, x, 0.28f) + V(0f, off.x * Mathf.Cos(0.05f * S(v, i) * x) - off.y * Mathf.Sin(0.05f * S(v, i) * x), off.x * Mathf.Sin(0.05f * S(v, i) * x) + off.y * Mathf.Cos(0.05f * S(v, i) * x));
            if (!end) return;
            c.On(2).Rod(At(8.6f - 0.3f * i) + V(0.16f, 0f), At(8.6f - 0.3f * i) - V(0.16f, 0f), r * 1.5f, 8);
            Vector3 tip = At(x1);
            for (int k = 0; k < 4; k++) c.On(2).Rod(tip, tip + V(-0.4f, 0.2f * S(i, k), 0.2f * S(i, k + 5)), 0.035f, 4, 0.01f);
            c.On(3).Lump(tip + V(-0.08f, 0f), Vector3.one * 0.07f, Quaternion.identity, 0f, 5, 4);
        }

        public override void Chips(Outcrop o, Vector3 at, int n) { Effects.I.Sparks(at, Arc, Mathf.Min(n, 5)); AudioHub.I.Play(Sfx.Hit, 0.2f, 1.5f); }
        public override void Live(Outcrop o, Outcrop.Limb l, float dt, Game g)
        {
            if (l.Cut || o.Away > 100f || o.Away < 2f || Random.value > dt * 2.2f) return;
            Outcrop.Part p = l.Parts[1 + (int)(Random.value * 4.99f)];
            if (!p.Gone) Effects.I.Sparks(p.T.TransformPoint(V(p.Shape.Bits[0].M.bounds.min.x, p.Shape.Middle.y, p.Shape.Middle.z)), Arc, 3);
        }
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Tumble(q, Out(l) * 5f + Round(l, l.Flip ? 1 : -1) * S(q.I) * 3f, new Vector3(0.2f, 0.4f, 1f).normalized, 260f * S(q.I, l.I), V(10.4f, 0f), 0.35f);
            Effects.I.Sparks(at, Arc, 7);
            AudioHub.I.Play(Sfx.Boom, 0.2f, 1.9f);
        }
    }

    /// <summary>What is left of a pier, course upon course of dressed stone. Knock out a course and all that stood on it comes down, stone by stone.</summary>
    internal sealed class MasonryGrowth : Growth
    {
        public override string Name => "Masonry";
        public override bool Upright => true;
        protected override float Crease => 2f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Lift(Place.Tint(Kin.Stone), 0.28f);
            Chip = c * 1.25f;
            return new[] { Skins.Of(Surface.Stone, c, 3.4f, 0.05f), Skins.Of(Surface.Stone, c * 0.85f, 3f, 0.04f), Skins.Of(Surface.Plate, new Color(0.3f, 0.2f, 0.15f), 2f, 0.04f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int last = c.Root();
            for (int i = 0; i < 8; i++) Course(c, v, 10.8f + 1.65f * i, 1.65f, 1.05f + 0.16f * i, i);
            for (int k = -1; k <= 1; k += 2) c.On(1).Box(V(17f, 2.1f * k, 0.2f), new Vector3(6f, 1f, 2.2f), Forge.Turn(14f * k));        // buttresses
            for (int i = 0; i < 3; i++)
            {
                last = c.Part("Course", last, 2, true);
                Course(c, v, 9.25f - 1.55f * i, 1.55f, 1f, i + 20);
            }
            // The broken head, with the iron that held it.
            c.Part("Head", last, 1);
            c.On(0).Box(V(5.5f, 0.35f, 0f), new Vector3(1.3f, 0.75f, 1.4f), Forge.Turn(7f * S(v, 40)));
            c.On(1).Box(V(5.15f, -0.42f, 0.25f), new Vector3(1.9f, 0.7f, 1f), Forge.Turn(9f * S(v, 41)));
            for (int i = 0; i < 4; i++) c.On(2).Rod(V(5.4f, 0.6f * S(v, i + 42), 0.5f * S(v, i + 46)), V(3.7f + 0.7f * H(v, i + 50), 0.7f * S(v, i + 54), 0.6f * S(v, i + 58)), 0.05f, 5);
        }

        // Four stones and their bond, no two quite in line, one here and there out altogether.
        static void Course(Cut c, int v, float x, float high, float half, int seed)
        {
            bool turned = seed % 2 == 0;
            float mid = x + high * 0.5f;
            for (int k = 0; k < 4; k++)
            {
                if (k == 3 && H(v, seed + 3) > 0.7f) continue;
                float y = (k % 2 == 0 ? -0.5f : 0.5f) * half, z = (k < 2 ? -0.5f : 0.5f) * half;
                float w = half * (turned ? 1.12f : 0.94f), d = half * (turned ? 0.94f : 1.12f);
                c.On(H(v, seed * 4 + k + 30) > 0.68f ? 1 : 0).Box(V(mid + 0.03f * S(v, seed + k), y + 0.05f * S(v, seed + k + 5), z + 0.06f * S(v, seed + k + 9)), new Vector3(high * 0.95f, w, d), Quaternion.Euler(2.5f * S(v, seed + k + 12), 1.5f * S(v, seed + k + 15), 1.5f * S(v, seed + k + 18)));
            }
            c.On(1).Box(V(mid, 0f, 0f), new Vector3(high, half * 1.3f, half * 1.3f));
        }

        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            int side = o.AwayFromWay(l);
            foreach (var q in all) o.Tumble(q, Round(l, side) * (0.6f + 0.8f * q.I) - Out(l) * 0.6f, new Vector3(S(q.I, 3), 0f, 1f).normalized, -side * (25f + 20f * q.I), q.Shape.Middle, 0.45f + 0.12f * q.I);
            DigDust.Puff(at, Chip, 1.7f, 12, o.Speed);
            Crack(p, 0.7f, 0.12f);
        }
    }

    /// <summary>The torn side of a ship, frames and plating with cable grown through. What is left in it goes off, and takes a piece of the next with it.</summary>
    internal sealed class WreckGrowth : Growth
    {
        public override string Name => "Wreckage";
        public override bool Faced => true;
        public override float Heat => 1f;
        protected override float Crease => 2f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Lift(Place.Tint(Kin.Hull), 0.27f);
            Chip = c;
            return new[] { Skins.Of(Surface.Plate, c, 4f, 0.06f), Skins.Of(Surface.Plate, c * 0.6f, 2.4f, 0.05f), Skins.Of(Surface.Hide, new Color(0.12f, 0.12f, 0.13f), 1.6f, 0.04f), Look.Glow(new Color(1f, 0.5f, 0.16f), 1.6f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 0, v, true);
            Hull(c, v, 10.6f, 17f, 1.2f, 2.3f, 4, 0);
            int neck = c.Part("Frames", root, 5, true);
            Hull(c, v, 6f, 10.9f, 0.85f, 1.2f, 4, 20);
            Run(c.On(2), v, 11f, 5f, 0.13f, 0.1f, 6, 9, new Vector2(0.9f, 0.3f), 0.9f, 0f, 1f, 0.3f);
            Run(c.On(2), v + 1, 11f, 5.6f, 0.1f, 0.1f, 6, 9, new Vector2(-0.8f, 0.4f), 1.2f, 0f, 1f, 0.3f);
            for (int i = 0; i < 3; i++) c.On(3).Box(V(7f + 1.5f * i, 0.2f * S(v, i + 50), 0.1f), new Vector3(0.3f, 0.14f, 0.14f));
            for (int i = 0; i < 2; i++)
            {
                c.Part("Plate", neck, 2);
                float k = i == 0 ? 1f : -1f;
                Vector3 a = V(6.6f, 0.55f * k, -0.5f), b = V(4f + 1.2f * H(v, i + 54), 0.5f * k + 0.5f * S(v, i + 56), -0.9f * H(v, i + 58));
                c.On(0).Wedge(a, b, 0.6f, 0.22f, 0.12f, 0.06f);
                c.On(1).Beam(a + V(0.3f, 0f, 0.3f), Vector3.Lerp(a, b, 0.8f) + V(0f, 0f, 0.4f), 0.16f);
            }
        }

        // Bent ribs with the plating between them, some of it gone.
        static void Hull(Cut c, int v, float x0, float x1, float r0, float r1, int ribs, int seed)
        {
            const int n = 7;
            Vector3 At(float x, int k, float r) { float a = Mathf.Lerp(-2.2f, 2.2f, k / (n - 1f)); return V(x + 0.12f * S(v, seed + k), Mathf.Sin(a) * r, -Mathf.Cos(a) * r * 0.85f + 0.3f); }
            for (int i = 0; i < ribs; i++)
            {
                float xa = Mathf.Lerp(x0, x1, i / (float)(ribs - 1)), ra = Mathf.Lerp(r0, r1, i / (float)(ribs - 1)) * 0.94f;
                for (int k = 0; k + 1 < n; k++) c.On(1).Beam(At(xa, k, ra), At(xa, k + 1, ra), 0.2f);
                if (i + 1 == ribs) break;
                float xb = Mathf.Lerp(x0, x1, (i + 1f) / (ribs - 1)), rb = Mathf.Lerp(r0, r1, (i + 1f) / (ribs - 1));
                ra /= 0.94f;
                for (int k = 0; k + 1 < n; k++)
                {
                    if (H(v, seed + i * 7 + k) > 0.72f) continue;
                    c.On(0).Sheet(At(xa - 0.1f, k, ra), At(xb, k, rb), At(xb, k + 1, rb), At(xa - 0.2f * H(v, k), k + 1, ra));
                }
                c.On(1).Beam(At(xa, 1, ra * 0.9f), At(xb, 1, rb * 0.9f), 0.16f).Beam(At(xa, 5, ra * 0.9f), At(xb, 5, rb * 0.9f), 0.16f);
            }
        }

        public override void Chips(Outcrop o, Vector3 at, int n) => Metal(o, at, n);
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all) o.Shatter(q, 1.5f, q.Shape.Neck ? 9 : 3, 1f, 0.3f);
            if (!p.Shape.Neck) { AudioHub.I.Play(Sfx.Boom, 0.25f, 1.2f); return; }
            Vfx.I.Fireball(Mid(p), 1.1f, new Color(1f, 0.55f, 0.2f));
            Crack(p, 0.85f, 0.18f);
            o.Onward(l, 0.3f, 3, 2);
        }
    }

    /// <summary>Metal frozen through, in a shell of ice. The shell comes off in slabs; then the iron itself goes like glass.</summary>
    internal sealed class FrozenGrowth : Growth
    {
        public override string Name => "Frozen Iron";
        protected override float Crease => 0.6f;
        static readonly Color Rime = new Color(0.78f, 0.88f, 0.98f);
        protected override Material[] Dress(Theme t)
        {
            Chip = Rime;
            Color c = Color.Lerp(Lift(Place.Tint(Kin.Plate), 0.28f), new Color(0.42f, 0.5f, 0.6f), 0.4f);
            return new[] { Skins.Of(Surface.Plate, c, 2.8f, 0.06f), Skins.Of(Surface.Ice, new Color(0.55f, 0.68f, 0.82f), 3f, 0.1f), Skins.Of(Surface.Plate, c * 0.7f, 3f, 0.05f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 2, v, true);
            Iron(c, v, 10.4f, 16f);
            for (int i = 0; i < 6; i++) c.On(1).Lump(V(11.8f + 0.9f * i, 1.1f * S(v, i), 0.9f * S(v, i + 6)), new Vector3(1.2f, 0.9f, 0.9f), Quaternion.Euler(0f, 0f, 30f * S(v, i + 12)), 0.18f, 8, 6);
            c.Part("Iron", root, 2, true);
            Iron(c, v, 5.4f, 10.7f);
            c.Part("Shell", 1, 3, true);
            for (int i = 0; i < 9; i++)
            {
                float x = 6.2f + 0.55f * i;
                c.On(1).Lump(V(x, 0.45f * S(v, i + 20), 0.35f * S(v, i + 30)), new Vector3(0.75f, 0.78f + 0.2f * H(v, i + 40), 0.7f), Quaternion.Euler(30f * S(v, i + 50), 0f, 30f * S(v, i + 60)), 0.2f, 8, 6);
            }
            c.Part("Icicles", 2, 1);
            for (int i = 0; i < 5; i++) { float y = (i - 2) * 0.36f, z = 0.4f * S(v, i + 70); c.On(1).Tube(new[] { V(6.5f, y, z), V(5.2f, y * 1.05f, z), V(3.4f + 1.3f * H(v, i + 75), y * 1.1f, z) }, new[] { 0.26f, 0.15f, 0f }, 7); }
        }

        static void Iron(Cut c, int v, float x0, float x1)
        {
            c.On(0).Rod(V(x0, -0.4f, 0f), V(x1, -0.4f, 0f), 0.24f, 9).Rod(V(x0 + 0.5f, 0.42f, 0.2f), V(x1, 0.42f, 0.2f), 0.17f, 9);
            for (float x = x0 + 0.6f; x < x1; x += 1.35f) c.On(2).Box(V(x, 0f, 0.05f), new Vector3(0.16f, 1.3f, 0.62f), Quaternion.Euler(0f, 0f, 5f * S(v, (int)(x * 3f))));
        }

        public override void Chips(Outcrop o, Vector3 at, int n) { DigDust.Puff(at, Rime, 0.5f, n, o.Speed); Ring(0.1f, 1.4f); }
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            bool iron = p.Shape.Name == "Iron";
            foreach (var q in all) o.Shatter(q, iron ? 1.6f : 0.9f, q.Shape.Neck ? 9 : 4);
            DigDust.Puff(at, Rime, 1.6f, 14, o.Speed);
            Ring(iron ? 0.5f : 0.25f, iron ? 0.55f : 1.2f);
            Crack(p, iron ? 1.25f : 1.5f, 0.1f);
        }
    }

    /// <summary>A train of three wheels in mesh, turning in its frame. Break the frame and they are loose, and spin off on their own (RSG-T344).</summary>
    internal sealed class ClockGrowth : Growth
    {
        public override string Name => "Clockwork";
        protected override float Crease => 0.5f;
        protected override Material[] Dress(Theme t)
        {
            Color c = Color.Lerp(new Color(0.46f, 0.33f, 0.15f), Lift(Place.Tint(Kin.Plate), 0.35f), 0.3f);
            Chip = c * 1.3f;
            return new[] { Skins.Of(Surface.Plate, c, 2.4f, 0.08f), Skins.Of(Surface.Plate, c * 0.6f, 3f, 0.05f), Skins.Of(Surface.Plate, Color.Lerp(c, new Color(0.7f, 0.7f, 0.72f), 0.5f), 2f, 0.08f), Ground(out _) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 3, v, true);
            float k = v % 2 == 0 ? 1f : -1f;
            Bridge(c, V(17f, 0f), V(10.8f, 0f), 0.75f);
            int neck = c.Part("Frame", root, 5, true);
            Bridge(c, V(11f, 0f), V(5.4f, 0.5f * k), 0.4f);
            // Teeth of one size, each pair as far apart as their two radii.
            Gear(c, neck, 3, V(8.55f, 0.05f * k), 1.26f, 14, 0);
            Gear(c, neck, 2, V(6.33f, 0.4f * k), 0.9f, 10, 0);
            Gear(c, root, 99, V(11.7f, -0.4f * k), 1.8f, 20, 0);      // out of the ship's reach; it turns on
            c.All[c.All.Count - 1].part.Holds = true;
        }

        // Two side plates, and pillars between them where no wheel turns.
        static void Bridge(Cut c, Vector3 a, Vector3 b, float half)
        {
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 z = V(0f, 0f, 0.62f * k);
                c.On(1).Wedge(a + z, b + z, half, half * 0.6f, 0.08f, 0.08f);
            }
            for (int i = 0; i < 5; i++) { Vector3 p = Vector3.Lerp(a, b, (i + 0.4f) / 5f) + V(0f, half * 0.5f * (i % 2 == 0 ? 1f : -1f)); if (p.x < 14f) continue; c.On(2).Rod(p + V(0f, 0f, -0.78f), p + V(0f, 0f, 0.78f), 0.11f, 8); }
        }

        static void Gear(Cut c, int on, int hp, Vector3 at, float r, int teeth, int seed)
        {
            c.Part("Wheel", on, hp, false, false, at);
            c.On(0).Cog(r, teeth, 0.28f);
            for (int i = 0; i < 5; i++) { float a = i * Tunnel.TwoPi / 5f + seed; c.On(0).Beam(Vector3.zero, Forge.Polar(a, r * 0.86f), 0.16f); }
            c.On(2).Rod(V(0f, 0f, -0.74f), V(0f, 0f, 0.74f), r * 0.16f, 10).Rod(V(0f, 0f, -0.2f), V(0f, 0f, 0.2f), r * 0.3f, 10);
        }

        public override void Chips(Outcrop o, Vector3 at, int n) => Metal(o, at, n);
        public override void Live(Outcrop o, Outcrop.Limb l, float dt, Game g)
        {
            // Once the frame is gone the wheel on the wall runs free.
            float big = 24f * (Time.time + l.Phase) + (l.Cut ? l.CutAge * 420f : 0f), k = 0f;
            for (int i = 2; i < l.Parts.Length; i++)
                if (l.Parts[i].Shape.Pivot.x > 11f) { k = l.Parts[i].Shape.Pivot.y < 0f ? 1f : -1f; break; }
            float to = Mathf.Atan2(0.45f * k, -3.15f) * Mathf.Rad2Deg, on = Mathf.Atan2(0.35f * k, -2.22f) * Mathf.Rad2Deg;
            float middle = Wheelwork.Meshed(big, 20, 14, to), small = Wheelwork.Meshed(middle, 14, 10, on);
            for (int i = 2; i < l.Parts.Length; i++)
            {
                Outcrop.Part p = l.Parts[i];
                if (p.Gone) continue;
                float x = p.Shape.Pivot.x;
                p.T.localRotation = Forge.Turn(x > 11f ? big : x > 7.5f ? middle : small);
            }
        }
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            int side = o.AwayFromWay(l);
            foreach (var q in all)
                if (q.Shape.Name == "Wheel") o.Tumble(q, Round(l, side) * (5f + 2f * q.I) - Out(l) * 2f, Vector3.forward, 520f * side, q.Shape.Pivot, 0.7f);
                else o.Shatter(q, 1.2f, 7);
            Effects.I.Sparks(at, new Color(1f, 0.8f, 0.4f), 7);
            Ring(0.3f, 0.7f);
            Crack(p, 1.1f, 0.1f);
        }
    }

    /// <summary>A bank of machines hanging out of its wall by the wiring. Break it, and the units spill out while the lamps behind them go dark.</summary>
    internal sealed class RackGrowth : Growth
    {
        public override string Name => "Racks";
        public override bool Faced => true;
        protected override float Crease => 2f;
        Color lamp;
        protected override Material[] Dress(Theme t)
        {
            Color c = Lift(Place.Tint(Kin.Plate), 0.26f);
            lamp = Color.Lerp(new Color(0.45f, 0.85f, 1f), t.Accent, 0.5f);
            if (lamp.r > 0.8f && lamp.g < 0.45f) lamp = new Color(0.45f, 0.85f, 1f);     // red is for danger alone
            Chip = c;
            return new[] { Skins.Of(Surface.Plate, c, 2.2f, 0.06f), Skins.Of(Surface.Plate, c * 0.5f, 2f, 0.05f), Look.Glow(lamp, 1.5f), Skins.Of(Surface.Hide, new Color(0.11f, 0.11f, 0.13f), 1.4f, 0.04f) };
        }

        protected override void Shape(Cut c, int v)
        {
            int root = c.Root();
            Bed(c, 0, v, true);
            Bank(c, V(12.7f, 0f, 0.2f), 3.8f, 1.9f, 8, v);
            int neck = c.Part("Cabinet", root, 5, true);
            Bank(c, V(8.4f, 0f), 4.9f, 1.7f, 11, v + 9);
            for (int i = 0; i < 3; i++) Run(c.On(3), v + i, 11.4f, 6f, 0.09f, 0.09f, 6, 8, new Vector2((i - 1) * 0.6f, 0.95f), 0.1f, 0f, 1f, 0.3f);
            for (int i = 0; i < 3; i++)
            {
                c.Part("Unit", neck, 1);
                float y = (i - 1) * 0.5f, x = 5.2f - 0.7f * H(v, i + 20);
                c.On(0).Box(V(x, y, 0.3f * S(v, i + 23)), new Vector3(1.2f, 0.42f, 1.1f), Quaternion.Euler(8f * S(v, i + 26), 8f * S(v, i + 29), 12f * S(v, i + 32)));
                c.On(3).Rod(V(x + 0.4f, y, 0f), V(6.3f, y * 0.8f, 0.3f), 0.06f, 5);
                c.On(2).Box(V(x, y, 0.3f * S(v, i + 23) - 0.6f), new Vector3(0.5f, 0.06f, 0.05f));
            }
        }

        // A frame with its units in it, each drawn out a different way.
        static void Bank(Cut c, Vector3 at, float len, float wide, int units, int v)
        {
            for (int k = -1; k <= 1; k += 2)
                for (int j = -1; j <= 1; j += 2) c.On(1).Beam(at + V(-len * 0.5f, wide * 0.5f * k, 0.72f * j), at + V(len * 0.5f, wide * 0.5f * k, 0.72f * j), 0.14f);
            for (int i = 0; i < units; i++)
            {
                float x = at.x - len * 0.5f + len * (i + 0.5f) / units, z = at.z - 0.35f * H(v, i) * (i % 3 == 0 ? 1.6f : 0.5f);
                if (H(v, i + 30) > 0.86f) continue;
                c.On(i % 4 == 0 ? 1 : 0).Box(V(x, at.y, z), new Vector3(len / units * 0.84f, wide * 0.92f, 1.36f));
                for (int j = 0; j < 3; j++) if (H(v, i * 3 + j + 40) > 0.35f) c.On(2).Box(V(x, at.y + wide * (0.36f - 0.12f * j), z - 0.69f), new Vector3(0.09f, 0.12f, 0.03f));
            }
        }

        public override void Chips(Outcrop o, Vector3 at, int n) => Metal(o, at, n);
        public override void Broke(Outcrop o, Outcrop.Limb l, Outcrop.Part p, List<Outcrop.Part> all, Vector3 at)
        {
            foreach (var q in all)
                if (q.Shape.Neck) o.Shatter(q, 1f, 10);
                else o.Tumble(q, new Vector3(2f * S(q.I, l.I), -1f, 0f), new Vector3(S(q.I), 0.3f, 1f).normalized, 130f, q.Shape.Middle, 0.6f);
            Effects.I.Sparks(at, lamp, 7);
            Crack(p, 1.2f, 0.1f);
            if (!l.Cut) return;
            var bits = l.Parts[0].Shape.Bits;
            for (int i = 0; i < bits.Count; i++) if (bits[i].Coat == 2) l.Parts[0].R[i].enabled = false;
        }
    }
}
