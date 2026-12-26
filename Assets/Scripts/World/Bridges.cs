using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A world of bridges (RSG-T122): you fly through the arches of one great viaduct after another, decks stacked
    /// above and below them, while an ore line winds once round the lane from horizon to horizon with an armoured convoy on it.
    /// Lamps swing under every span. Far ahead a hanging bridge crosses the whole sky, warning lights on its towers.
    /// </summary>
    public sealed class Bridges : Wayside
    {
        const int Decks = 32, Cars = 11;
        const float LineRadius = 21f, CarLength = 7.4f;
        readonly List<Item> swing = new List<Item>();
        readonly Item[] cars = new Item[Cars];
        float run;
        Transform span;

        protected override void Raise()
        {
            Railway();
            // Viaducts right across the way: you go through the middle arch.
            Mesh stone = Viaduct(out Mesh trim, out Mesh lamps, false), broken = Viaduct(out Mesh brokenTrim, out Mesh brokenLamps, true);
            for (int i = 0; i < 5; i++)
            {
                bool gone = i == 2;
                Transform v = Node("Viaduct", Vector3.zero);
                Part(v, "Stone", gone ? broken : stone, Masonry[1 + i % 3], Vector3.zero, Vector3.zero, Vector3.one);
                Part(v, "Trim", gone ? brokenTrim : trim, Girder, Vector3.zero, Vector3.zero, Vector3.one);
                Part(v, "Lamps", gone ? brokenLamps : lamps, Lamp, Vector3.zero, Vector3.zero, Vector3.one);
                Lay(v, new Vector3(0f, i % 2 == 0 ? 0f : -2.5f, Back + (i + 0.5f) * Span / 5f), Quaternion.Euler(0f, i * 17f % 24f - 12f, i % 2 == 0 ? 2.5f : -3f));
            }
            // The rest of the stack: long steel decks high overhead and deep below, crossing at every angle.
            Mesh truss = Truss(out Mesh dots);
            for (int i = 0; i < 16; i++)
            {
                Transform d = Node("High Road", Vector3.zero);
                Part(d, "Steel", truss, i % 3 == 0 ? Masonry[0] : Girder, Vector3.zero, Vector3.zero, Vector3.one);
                Part(d, "Lamps", dots, Lamp, Vector3.zero, Vector3.zero, Vector3.one);
                float far = 27f + (i / 2 % 4) * 9f;
                Stream(d, new Vector3(0f, i % 2 == 0 ? far : -far, Back + (i + 0.3f) * Span / 16f));
                d.localRotation = Quaternion.Euler(0f, (i * 47f) % 80f - 40f, 0f);
            }
            // The rock both ends stand on.
            for (int i = 0; i < 18; i++)
            {
                int s = i % 2 == 0 ? -1 : 1;
                float w = Random.Range(14f, 20f);
                Stream("Abutment", Stones.Mesh(1f, 2, 0.2f, i % 7), Stone[i % 2], new Vector3(s * (52f + Random.Range(0f, 14f)), Random.Range(-34f, -6f), Back + (i + 0.5f) * Span / 18f), new Vector3(0f, Random.Range(0f, 360f), 0f), new Vector3(w, Random.Range(26f, 44f), w));
            }
            // Lamps on long wires, let down from the arches.
            Mesh wire = new Sculpt().Beam(Vector3.zero, new Vector3(0f, -4.5f, 0f), 0.08f).Lump(new Vector3(0f, -4.2f, 0f), new Vector3(0.55f, 0.18f, 0.55f), Quaternion.identity, 0f).Done("wire");
            for (int i = 0; i < 20; i++)
            {
                Transform l = Node("Hanging Lamp", Vector3.zero);
                Part(l, "Wire", wire, Girder, Vector3.zero, Vector3.zero, Vector3.one);
                Part(l, "Bulb", MeshKit.Octa(0.3f, 0.5f, 0.3f), Lamp, new Vector3(0f, -4.8f, 0f), Vector3.zero, Vector3.one);
                float x = (i % 2 == 0 ? -1f : 1f) * Random.Range(4f, 12f);
                swing.Add(Stream(l, new Vector3(x, 22f - Mathf.Abs(x) * 0.3f, Back + (i + 0.5f) * Span / 20f)));
            }

            span = Node("Hanging Bridge", Vector3.zero);
            HangingBridge();
        }

        /// <summary>A masonry viaduct across x: five tall round arches, the deck on top. Its middle arch is the way through.</summary>
        internal static Mesh Viaduct(out Mesh trim, out Mesh lamps, bool broken)
        {
            const float bay = 39f, open = 16.5f, top = 22f, foot = -62f, deep = 3.4f;
            const int steps = 14;
            var s = new Sculpt();
            var g = new Sculpt();
            var l = new Sculpt();
            for (int b = -2; b <= 2; b++)
            {
                float cx = b * bay;
                for (int k = -1; k <= 1; k += 2)
                {
                    // Half a pier, narrowing as it climbs, with a stepped footing and a buttress.
                    float px = cx + k * bay * 0.5f;
                    s.Box(new Vector3(px - k * 1.5f, (foot + 3f) * 0.5f, 0f), new Vector3(3f, 3f - foot, deep * 2f));
                    s.Box(new Vector3(px, -14f, 0f), new Vector3(7.6f, 1.6f, deep * 2f + 1.6f));
                    s.Box(new Vector3(px, -38f, 0f), new Vector3(8.6f, 30f, deep * 2f + 2.6f));
                    s.Box(new Vector3(px, 6f, 0f), new Vector3(2.6f, 30f, deep * 2f + 1.8f));
                }
                for (int i = 0; i < steps; i++)
                {
                    if (broken && b == 0 && i >= 5 && i <= 9) continue;    // shot away at the crown
                    float a = Mathf.PI * i / steps, c = Mathf.PI * (i + 1) / steps;
                    Vector3 p = new Vector3(cx + Mathf.Cos(a) * open, Mathf.Sin(a) * open, 0f), q = new Vector3(cx + Mathf.Cos(c) * open, Mathf.Sin(c) * open, 0f);
                    Vector3 z = Vector3.forward * deep, pt = new Vector3(p.x, top, 0f), qt = new Vector3(q.x, top, 0f);
                    s.Face(p - z, q - z, qt - z, pt - z, Vector3.back);
                    s.Face(p + z, q + z, qt + z, pt + z, Vector3.forward);
                    s.Face(p - z, q - z, q + z, p + z, new Vector3(cx, 0f, 0f) - p);
                    if (broken && b == 0) { s.Face(p - z, p + z, pt + z, pt - z, Vector3.left); s.Face(q - z, q + z, qt + z, qt - z, Vector3.right); }
                    // The arch stones stand proud of the wall, every other one more so.
                    float m = (a + c) * 0.5f, thick = i % 2 == 0 ? 1.5f : 1.15f;
                    s.Box(new Vector3(cx + Mathf.Cos(m) * (open + 1.1f), Mathf.Sin(m) * (open + 1.1f), 0f), new Vector3(1.8f, open * Mathf.PI / steps * 0.93f, deep * 2f + thick), Quaternion.Euler(0f, 0f, m * Mathf.Rad2Deg));
                }
                if (broken && b == 0)
                {
                    // Rails and bars left hanging over the gap.
                    for (int i = 0; i < 6; i++)
                    {
                        float x = i % 2 == 0 ? -7f - i * 0.4f : 7f + i * 0.4f;
                        g.Tube(new[] { new Vector3(x, top, i - 2.5f), new Vector3(x * 0.8f, top - 0.6f, i - 2.5f), new Vector3(x * 0.62f, top - 3.4f - i * 0.3f, i - 2.2f) }, new[] { 0.22f, 0.2f, 0f }, 4);
                    }
                    for (int k = -1; k <= 1; k += 2) Kerb(s, l, cx + k * 14f, 11f, top, deep);
                }
                else Kerb(s, l, cx, bay, top, deep);
                l.Box(new Vector3(cx + (broken && b == 0 ? 12f : 0f), broken && b == 0 ? 13.6f : open + 0.6f, -deep - 0.95f), new Vector3(1.2f, 0.5f, 0.3f));
            }
            g.Beam(new Vector3(-bay * 2.5f, top - 2.2f, -deep - 0.7f), new Vector3(broken ? -9f : bay * 2.5f, top - 2.2f, -deep - 0.7f), 0.45f);     // a water main
            if (broken) g.Beam(new Vector3(9f, top - 2.2f, -deep - 0.7f), new Vector3(bay * 2.5f, top - 2.2f, -deep - 0.7f), 0.45f);
            trim = g.Done("viaduct-trim");
            lamps = l.Done("viaduct-lamps");
            return s.Done("viaduct");
        }

        static void Kerb(Sculpt s, Sculpt l, float x, float width, float top, float deep)
        {
            s.Box(new Vector3(x, top + 0.5f, 0f), new Vector3(width, 1f, deep * 2f + 2.4f));
            s.Box(new Vector3(x, top + 1.9f, -deep - 0.8f), new Vector3(width, 0.35f, 0.4f));
            int posts = Mathf.Max(2, Mathf.RoundToInt(width / 5.5f));
            for (int i = 0; i < posts; i++)
            {
                float at = x - width * 0.5f + (i + 0.5f) * width / posts;
                s.Box(new Vector3(at, top + 1.4f, -deep - 0.8f), new Vector3(0.5f, 1.4f, 0.5f));
                if (i % 2 == 1) continue;
                s.Box(new Vector3(at, top + 3.6f, -deep - 0.8f), new Vector3(0.22f, 3.8f, 0.22f));
                if (i % 4 == 0) l.Box(new Vector3(at, top + 5.4f, -deep - 1.2f), new Vector3(1.5f, 0.35f, 0.7f), Quaternion.Euler(-24f, 0f, 0f));      // a work light
            }
        }

        internal static Mesh Truss(out Mesh lamps)
        {
            var s = new Sculpt();
            var l = new Sculpt();
            const float half = 88f;
            const int bays = 22;
            for (int k = -1; k <= 1; k += 2)
            {
                float z = k * 2.8f;
                s.Beam(new Vector3(-half, 0f, z), new Vector3(half, 0f, z), 0.9f);
                s.Beam(new Vector3(-half, 5f, z), new Vector3(half, 5f, z), 0.6f);
                for (int i = 0; i < bays; i++)
                {
                    float x0 = Mathf.Lerp(-half, half, i / (float)bays), x1 = Mathf.Lerp(-half, half, (i + 1f) / bays);
                    s.Beam(new Vector3(x0, i % 2 == 0 ? 0f : 5f, z), new Vector3(x1, i % 2 == 0 ? 5f : 0f, z), 0.4f);
                    if (k < 0 && i % 2 == 0) l.Box(new Vector3(x0, -0.7f, z - 0.4f), new Vector3(1.3f, 0.35f, 0.3f));
                }
            }
            s.Box(new Vector3(0f, 0.2f, 0f), new Vector3(half * 2f, 0.4f, 5.6f));
            lamps = l.Done("truss-lamps");
            return s.Done("truss");
        }

        // ---------------------------------------------------------------- the railway

        /// <summary>Where the winding line lies at depth z: once round the lane in a Span, scrolling with the rest.</summary>
        Vector3 Line(float z)
        {
            float a = (z + run - Back) / Span * Tunnel.TwoPi - 2.2f;
            return new Vector3(Mathf.Cos(a) * LineRadius * 1.12f, Mathf.Sin(a) * LineRadius, z);
        }

        void Railway()
        {
            var s = new Sculpt();
            const float len = Span / Decks * 1.12f;
            s.Box(new Vector3(0f, -0.5f, 0f), new Vector3(5.2f, 0.7f, len));
            for (int k = -1; k <= 1; k += 2)
            {
                s.Box(new Vector3(k * 2.4f, -1.4f, 0f), new Vector3(0.5f, 1.8f, len));
                s.Box(new Vector3(k * 0.9f, 0f, 0f), new Vector3(0.2f, 0.3f, len));
                s.Beam(new Vector3(k * 2.4f, -2.2f, -len * 0.5f), new Vector3(0f, -4.2f, 0f), 0.35f).Beam(new Vector3(k * 2.4f, -2.2f, len * 0.5f), new Vector3(0f, -4.2f, 0f), 0.35f);
            }
            for (int i = 0; i < 4; i++) s.Box(new Vector3(0f, -0.1f, (i - 1.5f) * len / 4f), new Vector3(3.4f, 0.2f, 0.7f));
            s.Beam(new Vector3(-2.6f, -0.2f, 0f), new Vector3(-2.6f, 5f, 0f), 0.28f).Beam(new Vector3(-2.6f, 5f, 0f), new Vector3(0.4f, 5.4f, 0f), 0.22f);
            Mesh deck = s.Done("line"), lamp = new Sculpt().Box(new Vector3(0.2f, 5.15f, 0f), new Vector3(0.9f, 0.25f, 0.5f)).Done("line-lamp");
            // Its piers go down where the line stands to one side; where it crosses over or under, it flies.
            var p = new Sculpt();
            for (int k = -1; k <= 1; k += 2) p.Beam(new Vector3(k * 2f, -2f, 0f), new Vector3(k * 4.4f, -52f, 0f), 0.9f);
            for (int i = 0; i < 6; i++)
            {
                float y0 = -4f - i * 8f, y1 = y0 - 8f, w0 = 2f - (y0 + 2f) * 0.048f, w1 = 2f - (y1 + 2f) * 0.048f;
                p.Beam(new Vector3(-w0, y0, 0f), new Vector3(w1, y1, 0f), 0.4f).Beam(new Vector3(w0, y0, 0f), new Vector3(-w1, y1, 0f), 0.4f).Beam(new Vector3(-w0, y0, 0f), new Vector3(w0, y0, 0f), 0.5f);
            }
            Mesh pier = p.Done("line-pier");
            for (int i = 0; i < Decks; i++)
            {
                float z = Back + (i + 0.5f) * Span / Decks;
                Transform d = Node("Railway", Vector3.zero);
                Part(d, "Deck", deck, Girder, Vector3.zero, Vector3.zero, Vector3.one);
                if (i % 2 == 0) Part(d, "Lamp", lamp, Lamp, Vector3.zero, Vector3.zero, Vector3.one);
                Vector3 at = Line(z);
                if (i % 2 == 0 && (Mathf.Abs(at.x) > 18f || at.y < -12f)) Part(d, "Pier", pier, Masonry[2], Vector3.zero, Vector3.zero, Vector3.one);
                Lay(d, at, Lean(z));
            }
            var c = new Sculpt();
            c.Box(new Vector3(0f, 1.6f, 0f), new Vector3(2.9f, 2.2f, CarLength * 0.94f)).Box(new Vector3(0f, 2.95f, 0f), new Vector3(2.2f, 0.5f, CarLength * 0.9f));
            c.Box(new Vector3(0f, 0.4f, 0f), new Vector3(2.2f, 0.5f, CarLength));
            var w = new Sculpt();
            for (int i = -1; i <= 1; i += 2) w.Box(new Vector3(0f, 1.2f, i * CarLength * 0.3f), new Vector3(3f, 0.16f, CarLength * 0.12f));
            // Sloped side armour in plates, and on some a twin turret.
            for (int k = -1; k <= 1; k += 2)
                for (int i = 0; i < 3; i++) c.Box(new Vector3(k * 1.5f, 1.5f, (i - 1f) * CarLength * 0.31f), new Vector3(0.3f, 2.3f, CarLength * 0.27f), Quaternion.Euler(0f, 0f, k * 12f));
            var turret = new Sculpt().Box(new Vector3(0f, 3.5f, 0f), new Vector3(1.9f, 0.9f, 2.4f)).Beam(new Vector3(-0.45f, 3.6f, 1f), new Vector3(-0.45f, 4.1f, 4f), 0.28f).Beam(new Vector3(0.45f, 3.6f, 1f), new Vector3(0.45f, 4.1f, 4f), 0.28f);
            Mesh guns = turret.Done("convoy-guns");
            Mesh body = c.Done("carriage"), windows = w.Done("windows"), nose = new Sculpt().Box(new Vector3(0f, 1.3f, 0.6f), new Vector3(2.7f, 1.6f, 3.4f), Quaternion.Euler(24f, 0f, 0f)).Box(new Vector3(0f, 0.6f, 1.6f), new Vector3(3.2f, 0.9f, 2.6f)).Done("nose");
            for (int i = 0; i < Cars; i++)
            {
                Transform t = Node("Convoy", Vector3.zero);
                Part(t, "Carriage", body, Stone[3], Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Slits", windows, Lamp, Vector3.zero, Vector3.zero, Vector3.one);
                if (i % 3 == 1) Part(t, "Guns", guns, Girder, Vector3.zero, Vector3.zero, Vector3.one);
                if (i == Cars - 1) Part(t, "Engine", nose, Stone[3], new Vector3(0f, 0f, CarLength * 0.5f), Vector3.zero, Vector3.one);
                cars[i] = Lay(t, new Vector3(0f, 0f, Back + i * CarLength), Quaternion.identity, 0f);
            }
        }

        Quaternion Lean(float z)
        {
            Vector3 d = Line(z + 3f) - Line(z - 3f);
            return Quaternion.LookRotation(d);
        }

        protected override void Live(float dt, float speed)
        {
            run = Mathf.Repeat(run + speed * dt, Span);
            // The convoy goes the same way as you and a little faster: it comes by, hull after hull, and draws off ahead.
            foreach (Item c in cars)
            {
                c.Pos.z += 13f * dt;
                if (c.Pos.z > Front) c.Pos.z -= Span;
                float z = c.Pos.z;
                c.Pos = Line(z);
                Rest(c, Lean(z));
            }
            for (int i = 0; i < swing.Count; i++)
                swing[i].T.localRotation = Quaternion.Euler(Mathf.Sin(Clock * 1.3f + i) * 9f, 0f, Mathf.Sin(Clock * 1.7f + i * 2.1f) * 14f);
            Horizon(span, 118f);
            span.localPosition += new Vector3(0f, 6f, 0f);
        }

        void HangingBridge()
        {
            var s = new Sculpt();
            var l = new Sculpt();
            const float tower = 44f, high = 44f, road = -4f;
            for (int k = -1; k <= 1; k += 2)
            {
                for (int m = -1; m <= 1; m += 2) s.Beam(new Vector3(k * tower + m * 5f, -70f, 0f), new Vector3(k * tower + m * 2.6f, high, 0f), 2f);
                for (int i = 0; i < 6; i++) s.Box(new Vector3(k * tower, -34f + i * 15f, 0f), new Vector3(9f - i * 0.7f, 1.4f, 1.6f));
                l.Lump(new Vector3(k * tower, high + 2f, 0f), new Vector3(1.4f, 2.4f, 1.4f), Quaternion.identity, 0f);
            }
            s.Box(new Vector3(0f, road, 0f), new Vector3(300f, 1.6f, 3f));
            const int n = 60;
            Vector3 last = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(-tower * 3f, tower * 3f, i / (float)n), u = Mathf.Abs(x) < tower ? x / tower : (Mathf.Abs(x) - tower * 2f) / tower;
                Vector3 p = new Vector3(x, Mathf.Lerp(road + 5f, high, u * u), 0f);
                if (i > 0) s.Beam(last, p, 0.6f);
                s.Beam(p, new Vector3(x, road, 0f), 0.16f);
                if (i % 10 == 5) l.Box(new Vector3(x, road + 1.3f, -2f), new Vector3(2.2f, 0.5f, 0.5f));
                last = p;
            }
            Part(span, "Towers", s.Done("hanging-bridge"), SkyDome.Keep(Paint(t => Color.Lerp(t.Fog, t.Rock, 0.5f), 0.25f)), Vector3.zero, Vector3.zero, Vector3.one);
            Part(span, "Lights", l.Done("hanging-lights"), SkyDome.Keep(Shine(t => t.Accent * 2.4f)), Vector3.zero, Vector3.zero, Vector3.one);
        }
    }
}
