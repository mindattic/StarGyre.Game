using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A Winding place that also has pieces lying along the rail with a turn of their own, as a Wayside has, and soft cards of
    /// cloud and light (RSG-T253). It serves several stages, each flying its own run of districts: one built for one stage only
    /// is made the first time that stage is shown, and none of it is there in the others.
    /// </summary>
    public abstract class Planted : Winding
    {
        sealed class Coat { public Material M; public Func<Theme, Color> Mix; public float Glow; public District Home; }
        sealed class Soft { public Item It; public MeshRenderer R; public Func<Theme, Color> Mix; public float Strength; public bool Adds; }

        readonly List<Coat> coats = new List<Coat>();
        readonly List<Item> laid = new List<Item>();
        readonly List<Quaternion> rest = new List<Quaternion>();
        readonly List<Soft> softs = new List<Soft>();
        readonly List<District> known = new List<District>();
        Material cloud, ray;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        protected sealed override void Raise() { }

        // ---------------------------------------------------------------- districts

        /// <summary>Build districts; their materials and pieces are theirs alone.</summary>
        protected District[] Found(params District[] all) { Settle(all); known.AddRange(all); return all; }

        /// <summary>The districts of the stage about to be shown. Whatever the last stage left standing goes.</summary>
        protected void Fly(Theme t, params District[] run)
        {
            foreach (District d in known)
            {
                if (d.Far != null) d.Far.gameObject.SetActive(false);
                foreach (var kv in d.Door) kv.Key.gameObject.SetActive(false);
            }
            Take(run, t);
        }

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            foreach (Coat p in coats)
            {
                Color c = p.Mix(p.Home?.Seen ?? t);
                Set(p.M, c);
                if (p.Glow >= 0f) p.M.SetColor(EmissionColor, c * p.Glow);
            }
        }

        protected internal override void Mine(List<UnityEngine.Object> all) { base.Mine(all); foreach (Coat p in coats) all.Add(p.M); }

        // ---------------------------------------------------------------- pieces along the rail

        /// <summary>A streaming piece that lies along the rail. Its place is measured from the rail's middle.</summary>
        protected Item Lay(Transform t, Vector3 pos, Quaternion turn, float mul = 1f)
        {
            Item it = Stream(t, pos, default, mul);
            laid.Add(it);
            rest.Add(turn);
            return it;
        }

        /// <summary>Turn a laid piece about its own place, on top of how it lies.</summary>
        protected void Rest(Item it, Quaternion turn) { int i = laid.IndexOf(it); if (i >= 0) rest[i] = turn; }

        internal sealed override bool Laid(Item it, out Quaternion turn)
        {
            int i = laid.IndexOf(it);
            turn = i >= 0 ? rest[i] : Quaternion.identity;
            return i >= 0;
        }

        /// <summary>How a laid piece lies at depth z.</summary>
        protected Quaternion Lie(float z)
        {
            z = Mathf.Min(z, 190f);
            Vector3 d = Rail.Bend(z + 5f) - Rail.Bend(z - 5f);
            d.z = 10f;
            return Quaternion.LookRotation(d);
        }

        protected sealed override void Live(float dt, float speed)
        {
            Move(dt, speed);
            for (int i = 0; i < laid.Count; i++) laid[i].T.localRotation = Lie(laid[i].Pos.z) * rest[i];
            foreach (Soft s in softs)
            {
                if (!s.It.T.gameObject.activeSelf || s.It.Home?.Seen == null) continue;
                float a = s.Strength * Ease(112f, 68f, s.It.Pos.z) * Ease(-12f, 10f, s.It.Pos.z);
                Color c = s.Mix(s.It.Home.Seen);
                if (s.Adds) c *= a;
                c.a = s.Adds ? 1f : a;
                Look.Fade(s.R, c, Color.black, 0.999f);
            }
        }

        /// <summary>What moves here besides the scrolling. Runs each frame before the laid pieces are turned.</summary>
        protected virtual void Move(float dt, float speed) { }

        /// <summary>A soft card beside the lane: cloud that hides, or light that adds. It comes up out of nothing and thins away near you.</summary>
        protected Item Wisp(bool adds, int card, Vector3 at, Vector3 euler, Vector2 size, float strength, Func<Theme, Color> mix, float mul = 1f)
        {
            if (cloud == null) { cloud = Look.Cloud(Color.white, false); ray = Look.Halo(Color.white, 1f); }
            Transform t = Part(transform, "Wisp", adds ? Look.HaloCard : Look.CloudCard(card), adds ? ray : cloud, Vector3.zero, euler, new Vector3(size.x, size.y, 1f));
            Item it = Stream(t, new Vector3(at.x, at.y, Back + Mathf.Repeat(at.z, Span)), default, mul);
            softs.Add(new Soft { It = it, R = t.GetComponent<MeshRenderer>(), Mix = mix, Strength = strength, Adds = adds });
            return it;
        }

        /// <summary>A soft light hung on a landmark; Fade it by Sight.</summary>
        protected MeshRenderer Flare(Transform on, Vector3 at, Vector3 size, float turn = 0f)
        {
            if (ray == null) { cloud = Look.Cloud(Color.white, false); ray = Look.Halo(Color.white, 1f); }
            return Part(on, "Flare", Look.HaloCard, ray, at, new Vector3(0f, 0f, turn), size).GetComponent<MeshRenderer>();
        }
        protected static void Light(MeshRenderer flare, Color c, float strength) { c *= strength; c.a = 1f; Look.Fade(flare, c, Color.black, 0.999f); }

        /// <summary>Stand a modelled thing along the lane, square to the rail; z is measured from the start of a Span.</summary>
        protected Item Stand(Vector3 at, Quaternion turn, params (Mesh mesh, Material mat)[] parts)
        {
            Transform t = Node(parts[0].mesh.name, Vector3.zero);
            foreach (var p in parts) Part(t, p.mesh.name, p.mesh, p.mat, Vector3.zero, Vector3.zero, Vector3.one);
            return Lay(t, new Vector3(at.x, at.y, Back + Mathf.Repeat(at.z, Span)), turn);
        }

        /// <summary>A gate through a solid mass (see Bore), one tone or another by chance, darker in the hole.</summary>
        protected Transform Through(string name, Material[] tones, Func<float, float, float> inner, Func<float, float> outer, float half, int around, float rough)
        {
            Transform g = Node(name, Vector3.zero);
            Mesh[] made = Bore(inner, outer, -half, half, around, rough, tones.Length,
                (a, r, face) => (int)(tones.Length * Mathf.Clamp(0.55f * Hash((int)(a * 7.6f), (int)(r * 0.3f) + face * 9) + (face == 0 ? 0f : 0.25f + 0.2f * Mathf.Sin(a)), 0f, 0.99f)));
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, name, made[i], tones[i], Vector3.zero, Vector3.zero);
            return g;
        }

        // ---------------------------------------------------------------- colour

        /// <summary>A lit material, mixed from the palette of the district it was made for.</summary>
        protected Material Paint(Func<Theme, Color> mix, float glow = 0.1f, Surface? surface = null, float tile = 9f)
        {
            var m = new Material(surface.HasValue ? Skins.Of(surface.Value, Color.gray, tile, 0.08f) : Look.Lit(new Color(0.4f, 0.4f, 0.4f), 0.08f)) { name = "wayside" };
            ShipMirror.In(this, surface, m);
            coats.Add(new Coat { M = m, Mix = mix, Glow = glow, Home = Making });
            return m;
        }

        /// <summary>A run of landmark tones, darkest first.</summary>
        protected Material[] Tones(int n, Func<Theme, float, Color> mix)
        {
            var m = new Material[n];
            for (int i = 0; i < n; i++) { float u = i / (n - 1f); m[i] = Distant(t => mix(t, u)); }
            return m;
        }

        protected static void Set(Material m, Color c) { c.a = 1f; m.SetColor(BaseColor, c); }

        /// <summary>The colour turned round the wheel and made richer or paler: one palette, several kinds of thing.</summary>
        protected static Color Shift(Color c, float hue, float sat = 1f, float value = 1f)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            return Color.HSVToRGB(Mathf.Repeat(h + hue, 1f), Mathf.Clamp01(s * sat), Mathf.Clamp01(v * value));
        }

        /// <summary>A sine that goes round a whole number of times in one Span, so the pattern joins up when pieces wrap.</summary>
        protected static float Wave(float z, int turns, float phase = 0f) => Mathf.Sin((z - Back) / Span * Tunnel.TwoPi * turns + phase);

        /// <summary>A line hung between two points, sagging.</summary>
        protected static void Slung(Sculpt s, Vector3 a, Vector3 b, float sag, float thick, int parts = 6, int sides = 4)
        {
            var p = new Vector3[parts + 1];
            var r = new float[parts + 1];
            for (int i = 0; i <= parts; i++) { float u = i / (float)parts; p[i] = Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4f * u * (1f - u)); r[i] = thick; }
            s.Tube(p, r, sides);
        }

        /// <summary>A lattice girder between two points: four chords, laced bay by bay.</summary>
        protected static void Truss(Sculpt s, Vector3 a, Vector3 b, float wide, float wideEnd, int bays, float thick)
        {
            Quaternion q = Quaternion.LookRotation(b - a, Mathf.Abs((b - a).normalized.y) > 0.9f ? Vector3.forward : Vector3.up);
            Vector3 At(int leg, int bay)
            {
                float u = bay / (float)bays, w = Mathf.Lerp(wide, wideEnd, u) * 0.5f;
                return Vector3.Lerp(a, b, u) + q * new Vector3(leg == 0 || leg == 3 ? -w : w, leg < 2 ? -w : w, 0f);
            }
            for (int i = 0; i < bays; i++)
                for (int k = 0; k < 4; k++)
                {
                    int m = (k + 1) % 4;
                    s.Beam(At(k, i), At(k, i + 1), thick).Beam(At(k, i + 1), At(m, i + 1), thick * 0.6f);
                    s.Beam(At(i % 2 == 0 ? k : m, i), At(i % 2 == 0 ? m : k, i + 1), thick * 0.5f);
                }
        }

        /// <summary>One link of a chain lying along z, stood up or laid flat.</summary>
        protected static void Link(Sculpt s, Vector3 at, float length, float wide, float thick, bool up)
        {
            const int n = 10;
            var p = new Vector3[n + 1];
            var r = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = i * Tunnel.TwoPi / n, x = Mathf.Cos(a) * wide * 0.5f, z = Mathf.Sin(a) * length * 0.5f;
                p[i] = at + (up ? new Vector3(0f, x, z) : new Vector3(x, 0f, z));
                r[i] = thick;
            }
            s.Tube(p, r, 6);
        }
    }
}
