using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The player's fighter (RSG-T178): a long needle nose, canards, forward-swept wings, two engines side by side with
    /// canted fins over them, and a cannon on each shoulder whose barrel slams back as it fires. Built nose +Y, top toward
    /// -Z, right +X. Every part is a skin stretched over a few cross-sections, so all of it is in the tables below.
    /// </summary>
    public sealed class ShipModel : MonoBehaviour
    {
        // Body rows: y, half width, top, bottom, height of the middle line. Plate rows: x, leading y, trailing y, height, thickness.
        static readonly float[,] Hull = { { 1.95f, .015f, .02f, .02f, -.03f }, { 1.45f, .085f, .07f, .06f, -.02f }, { .95f, .15f, .14f, .1f, 0f }, { .45f, .2f, .21f, .14f, .02f }, { -.1f, .25f, .24f, .16f, .02f }, { -.7f, .22f, .19f, .14f, .02f }, { -1.2f, .1f, .09f, .07f, .02f } };
        static readonly float[,] Canopy = { { 1.08f, .02f, .02f, .02f, .125f }, { .8f, .09f, .12f, .03f, .13f }, { .42f, .115f, .165f, .03f, .17f }, { .02f, .07f, .11f, .03f, .21f }, { -.3f, .015f, .03f, .02f, .24f } };
        static readonly float[,] Spine = { { 0f, .03f, .06f, .03f, .23f }, { -.4f, .055f, .085f, .05f, .21f }, { -1f, .03f, .06f, .05f, .14f } };
        static readonly float[,] Nacelle = { { .38f, .1f, .09f, .1f, 0f }, { .2f, .14f, .14f, .14f, 0f }, { -.4f, .17f, .18f, .16f, .01f }, { -.95f, .16f, .16f, .15f, .01f }, { -1.2f, .13f, .125f, .12f, .01f } };
        static readonly float[,] Housing = { { .62f, .045f, .05f, .05f, .05f }, { .42f, .075f, .085f, .08f, .05f }, { -.05f, .085f, .095f, .08f, .05f }, { -.45f, .05f, .05f, .05f, .05f }, { -.62f, .015f, .02f, .02f, .04f } };
        static readonly float[,] Wing = { { .22f, .42f, -.78f, 0f, .11f }, { .62f, .3f, -.52f, 0f, .075f }, { 1.02f, .5f, -.06f, .02f, .045f }, { 1.34f, .78f, .34f, .05f, .015f } };
        static readonly float[,] Canard = { { .12f, 1.12f, .8f, 0f, .04f }, { .3f, 1.02f, .76f, .02f, .03f }, { .52f, .8f, .66f, .05f, .01f } };
        static readonly float[,] Stab = { { .36f, -.62f, -1.12f, -.02f, .05f }, { .62f, -.86f, -1.26f, -.06f, .03f }, { .84f, -1.12f, -1.38f, -.1f, .01f } };
        static readonly float[,] Fin = { { 0f, -.42f, -1.05f, 0f, .06f }, { .3f, -.7f, -1.16f, 0f, .035f }, { .56f, -1f, -1.28f, 0f, .012f } };
        const float NacelleX = 0.33f, GunX = 0.62f, GunH = 0.05f, FinX = 0.36f, FinH = 0.12f, FinCant = 28f, TipX = 1.34f;
        const float Scale = 0.88f, Travel = 0.36f;
        /// <summary>How broad the ship is for its length, wingtip to wingtip over nose to tail.</summary>
        internal const float Broad = 2f * TipX / 3.35f;
        const float Ahead = 0.6f;           // set forward of the ring, so the tail stays on the screen at the bottom

        static readonly Color White = new Color(0.6f, 0.64f, 0.73f), Grey = new Color(0.3f, 0.33f, 0.41f), Dark = new Color(0.17f, 0.19f, 0.26f), Blue = new Color(0.12f, 0.34f, 0.95f);
        static readonly Color Charge = new Color(0.3f, 1f, 1f), Plasma = new Color(0.3f, 0.6f, 1f);

        readonly Transform[] barrel = new Transform[2], coil = new Transform[2], nozzle = new Transform[2];
        readonly Transform[,] fit = new Transform[2, 3];     // each gun's barrel for the laser, the twin and the plasma
        readonly float[] kick = new float[2];
        float jolt;
        int shown;
        Vector3 tail = new Vector3(NacelleX, -1.38f, -0.01f);        // where the right engine's fire leaves it

        static Vector3 Side(int gun) => new Vector3(gun == 0 ? -1f : 1f, 1f, 1f);

        /// <summary>kind: which of <see cref="Loadout.Ships"/> (RSG-T193).</summary>
        public static ShipModel Create(Transform on, int kind = 0)
        {
            var go = new GameObject("Fighter");
            go.transform.SetParent(on, false);
            go.transform.localScale = Vector3.one * Scale;
            var s = go.AddComponent<ShipModel>();
            s.Build(kind);
            return s;
        }

        /// <summary>Where each engine's fire leaves it, and each wing's tip, in the world.</summary>
        public Vector3 Nozzle(int side) => transform.TransformPoint(Vector3.Scale(tail, Side(side)));
        public Vector3 WingTip(int side) => transform.TransformPoint(Vector3.Scale(new Vector3(TipX, 0.55f, -0.05f), Side(side)));
        /// <summary>The mouth of a gun: 0 left, 1 right.</summary>
        public Vector3 Muzzle(int gun) => transform.TransformPoint(Vector3.Scale(new Vector3(GunX, 1.3f, -GunH), Side(gun)));

        /// <summary>The outline of the hull in the world, a hair inside what is drawn: nose, tail, wing tips, tops of the fins.</summary>
        public void Outline(Vector3[] at)
        {
            at[0] = transform.TransformPoint(0f, 1.85f, -0.03f);
            at[1] = transform.TransformPoint(0f, -1.25f, 0f);
            at[2] = transform.TransformPoint(-1.27f, 0.55f, -0.05f);
            at[3] = transform.TransformPoint(1.27f, 0.55f, -0.05f);
            at[4] = transform.TransformPoint(-0.6f, -1.12f, -0.55f);
            at[5] = transform.TransformPoint(0.6f, -1.12f, -0.55f);
        }

        /// <summary>A gun fires: its barrel slams back and the whole ship feels it.</summary>
        public void Recoil(int gun, float weight)
        {
            kick[gun] = 1f;
            jolt = Mathf.Max(jolt, weight);
        }

        public void Tick(float dt, int power, float throttle)
        {
            if (power != shown)
            {
                shown = power;
                for (int g = 0; g < 2; g++) for (int p = 0; p < 3; p++) fit[g, p].gameObject.SetActive(p == Mathf.Clamp(power, 1, 3) - 1);
            }
            jolt *= Mathf.Exp(-dt * 16f);
            transform.localPosition = new Vector3(0f, Ahead - 0.09f * jolt, 0f);
            for (int g = 0; g < 2; g++)
            {
                kick[g] *= Mathf.Exp(-dt * 13f);        // straight back at once, then run out again on its spring
                barrel[g].localPosition = new Vector3((g == 0 ? -1f : 1f) * GunX, -Travel * kick[g], -GunH);
                coil[g].localScale = new Vector3(1f + 0.9f * kick[g], 1f, 1f + 0.9f * kick[g]);
                float burn = 0.85f + 0.5f * throttle + 0.12f * Mathf.PerlinNoise(Time.time * 17f, g * 9f);
                nozzle[g].localScale = new Vector3(burn, 1f, burn);
            }
        }

        void Build(int kind)
        {
            Loadout.Ship other = kind > 0 ? Loadout.Ships[kind] : null;
            Transform hull = other != null ? OtherHull(other) : null;
            Color White = other != null ? PaintOf(other.Livery) : ShipModel.White, Blue = other != null ? PaintOf(other.Livery) * 0.55f : ShipModel.Blue;
            Material white = Skins.Of(Surface.Plate, White, 1.3f, 0.03f, Look.ShipTrim * 0.8f), grey = Skins.Of(Surface.Plate, Grey, 1f, 0.03f, Look.ShipTrim * 0.6f);
            Material dark = Look.Lit(Dark, 0.05f), blue = Look.Lit(Blue, 0.3f), steel = Look.Lit(new Color(0.52f, 0.55f, 0.63f), 0.05f);
            if (hull != null)
            {
                // Another's hull between the same wings: the battery, the guns and what it can touch are KESTREL's (RSG-T193).
                Add("Hull", white, k => Pair(s => Plate(k, Wing, s)));
                Add("Dark Parts", dark, k => Pair(s => { Body(k, Housing, s * GunX); Tube(k, s * tail.x, 0.01f, tail.y + 0.3f, tail.y + 0.02f, 0.14f, 0.115f); }));
            }
            else
            {
            Add("Hull", white, k => { Body(k, Hull, 0f); Pair(s => Plate(k, Wing, s)); });
            Add("Engines", grey, k => Pair(s => { Body(k, Nacelle, s * NacelleX); Plate(k, Stab, s); }));
            Add("Dark Parts", dark, k => { Body(k, Spine, 0f); Pair(s => { Body(k, Housing, s * GunX); Tube(k, s * NacelleX, 0.01f, -1.16f, -1.36f, 0.14f, 0.115f); }); });
            Add("Fins", blue, k => Pair(s => { Plate(k, Canard, s); FinOn(k, s); }));
            }
            // A clear top and belly, so the roll reads (RSG-T87): glass above, heat vents below, red left light, green right.
            if (hull == null) Add("Canopy", Look.Lit(new Color(0.03f, 0.2f, 0.42f), 0.55f), k => Body(k, Canopy, 0f));
            if (hull == null) Add("Belly Vents", Look.Glow(Look.ShipEngine, 2.2f), k => Pair(s => Tube(k, s * NacelleX, -0.15f, 0.05f, -0.8f, 0.035f, 0.05f)));
            for (int g = 0; g < 2; g++)
            {
                float s = g == 0 ? -1f : 1f;
                Add("Wing Light", Look.Glow(g == 0 ? new Color(1f, 0.2f, 0.25f) : new Color(0.25f, 1f, 0.45f), 2.4f), k => Tube(k, s * TipX, 0.05f, 0.25f, 0.84f, 0.026f, 0.014f));
                nozzle[g] = Add("Nozzle", Look.Glow(Look.ShipEngine, 1.9f), k => Tube(k, 0f, 0f, -0.005f, 0.01f, 0.085f, 0.095f));
                nozzle[g].localPosition = new Vector3(s * tail.x, tail.y + 0.015f, tail.z);
                barrel[g] = new GameObject("Gun").transform;
                barrel[g].SetParent(transform, false);
                fit[g, 0] = Fit(g, 1, steel, dark);
                fit[g, 1] = Fit(g, 2, steel, dark);
                fit[g, 2] = Fit(g, 3, steel, dark);
                coil[g] = Add("Coil", Look.Glow(Charge, 2.8f), k => Tube(k, 0f, 0f, -0.05f, 0.05f, 0.055f, 0.055f));
                coil[g].SetParent(barrel[g], false);
                coil[g].localPosition = new Vector3(0f, 0.7f, 0f);
            }
            Tick(0f, 1, 0f);
        }

        static Color PaintOf(Livery l) => l == Livery.Red ? new Color(0.5f, 0.2f, 0.17f) : l == Livery.Blue ? new Color(0.24f, 0.36f, 0.6f) : new Color(0.42f, 0.44f, 0.47f);

        /// <summary>One of the fleet's hulls, no longer, wider or taller than there is room for between the wings; null without the pack.</summary>
        Transform OtherHull(Loadout.Ship ship)
        {
            const float middle = 0.28f;
            Transform t = Fleet.Make(transform, ship.Family, ship.Pick, ship.Livery, 3.2f);
            if (t == null) return null;
            t.localRotation = Quaternion.Euler(-90f, 0f, 0f);       // it is built nose +z, this ship nose +y
            Vector3 half = Vector3.zero;
            foreach (MeshFilter f in t.GetComponentsInChildren<MeshFilter>())
            {
                Matrix4x4 to = transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                Bounds b = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = to.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1)));
                    half = Vector3.Max(half, new Vector3(Mathf.Abs(c.x), Mathf.Abs(c.y), Mathf.Abs(c.z)));
                }
                var r = f.GetComponent<MeshRenderer>();
                r.sharedMaterial = DangerSlice.Front(r.sharedMaterial);
            }
            float fit = Mathf.Min(1f, Mathf.Min(1.05f / Mathf.Max(0.01f, half.x), 0.5f / Mathf.Max(0.01f, half.z)));
            // Drawn out again to its length: a broad hull is not made short by being made narrow.
            float along = Mathf.Min(1.6f / Mathf.Max(0.01f, half.y), fit * 1.35f);
            t.localScale = new Vector3(fit, fit, along);
            t.localPosition = new Vector3(0f, middle, 0f);
            tail = new Vector3(Mathf.Min(NacelleX, half.x * fit * 0.4f), middle - half.y * along, 0f);
            return t;
        }

        /// <summary>One gun's barrel: slim for the laser, over-and-under for the twin, a fat ringed bore for plasma.</summary>
        Transform Fit(int gun, int power, Material steel, Material dark)
        {
            var t = new GameObject("Barrel " + power).transform;
            t.SetParent(barrel[gun], false);
            void On(string name, Material m, System.Action<MeshKit> make) => Add(name, m, make).SetParent(t, false);
            if (power < 3)
            {
                On("Barrel", steel, k => { for (int i = 0; i < power; i++) Tube(k, 0f, (power - 1) * (i - 0.5f) * 0.085f, 0.4f, 1.2f, 0.034f, 0.029f); });
                On("Brake", dark, k => { for (int i = 0; i < power; i++) Tube(k, 0f, (power - 1) * (i - 0.5f) * 0.085f, 1.12f, 1.28f, 0.047f, 0.047f); });
            }
            else
            {
                On("Barrel", dark, k => { Tube(k, 0f, 0f, 0.4f, 1.1f, 0.06f, 0.07f); Tube(k, 0f, 0f, 1.1f, 1.26f, 0.095f, 0.08f); });
                On("Rings", Look.Glow(Plasma, 3f), k => { for (int i = 0; i < 3; i++) Tube(k, 0f, 0f, 0.82f + i * 0.11f, 0.86f + i * 0.11f, 0.09f, 0.09f); Tube(k, 0f, 0f, 1.255f, 1.27f, 0.06f, 0.06f); });
            }
            return t;
        }

        /// <summary>All of it in one mesh, for a small or far-off copy.</summary>
        public static Mesh Whole()
        {
            var k = new MeshKit();
            Body(k, Hull, 0f); Body(k, Canopy, 0f);
            Pair(s => { Plate(k, Wing, s); Plate(k, Stab, s); Plate(k, Canard, s); FinOn(k, s); Body(k, Nacelle, s * NacelleX); Body(k, Housing, s * GunX); Tube(k, s * GunX, GunH, 0.4f, 1.2f, 0.035f, 0.03f); });
            return k.Build("ship");
        }

        // ---------------------------------------------------------------- skins over sections

        Transform Add(string name, Material m, System.Action<MeshKit> make)
        {
            var k = new MeshKit();
            make(k);
            return MeshKit.Make(name, k.Build("ship " + name), DangerSlice.Front(m), transform).transform;
        }

        static void Pair(System.Action<float> each) { each(-1f); each(1f); }

        static readonly Vector2[] Round = { new Vector2(1f, 0f), new Vector2(0.6f, 0.72f), new Vector2(0.2f, 1f), new Vector2(-0.2f, 1f), new Vector2(-0.6f, 0.72f), new Vector2(-1f, 0f), new Vector2(-0.5f, -1f), new Vector2(0.5f, -1f) };

        static void Body(MeshKit k, float[,] rows, float x)
        {
            var s = new Vector3[rows.GetLength(0)][];
            for (int r = 0; r < s.Length; r++)
            {
                s[r] = new Vector3[Round.Length];
                for (int i = 0; i < Round.Length; i++)
                    s[r][i] = new Vector3(x + Round[i].x * rows[r, 1], rows[r, 0], -(rows[r, 4] + Round[i].y * (Round[i].y > 0f ? rows[r, 2] : rows[r, 3])));
            }
            Skin(k, s);
        }

        static Vector3[][] PlateRings(float[,] rows)
        {
            var s = new Vector3[rows.GetLength(0)][];
            for (int r = 0; r < s.Length; r++)
            {
                float x = rows[r, 0], lead = rows[r, 1], trail = rows[r, 2], z = -rows[r, 3], half = rows[r, 4] * 0.5f, thick = Mathf.Lerp(lead, trail, 0.35f);
                s[r] = new[] { new Vector3(x, lead, z), new Vector3(x, thick, z - half), new Vector3(x, trail, z), new Vector3(x, thick, z + half) };
            }
            return s;
        }

        static void Plate(MeshKit k, float[,] rows, float side)
        {
            Vector3[][] s = PlateRings(rows);
            foreach (Vector3[] ring in s) for (int i = 0; i < ring.Length; i++) ring[i].x *= side;
            Skin(k, s);
        }

        static void FinOn(MeshKit k, float side)
        {
            Vector3[][] s = PlateRings(Fin);
            float a = FinCant * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            foreach (Vector3[] ring in s)
                for (int i = 0; i < ring.Length; i++)
                {
                    Vector3 p = ring[i];
                    ring[i] = new Vector3(side * (FinX + p.x * sin + p.z * cos), p.y, -(FinH + p.x * cos - p.z * sin));
                }
            Skin(k, s);
        }

        static void Tube(MeshKit k, float x, float h, float from, float to, float r0, float r1)
        {
            const int n = 8;
            var s = new[] { new Vector3[n], new Vector3[n] };
            for (int i = 0; i < n; i++)
            {
                float a = i * Tunnel.TwoPi / n, c = Mathf.Cos(a), d = Mathf.Sin(a);
                s[0][i] = new Vector3(x + c * r0, from, -h + d * r0);
                s[1][i] = new Vector3(x + c * r1, to, -h + d * r1);
            }
            Skin(k, s);
        }

        static Vector3 Mid(Vector3[] ring)
        {
            Vector3 m = Vector3.zero;
            foreach (Vector3 p in ring) m += p;
            return m / ring.Length;
        }

        static void Skin(MeshKit k, Vector3[][] s)
        {
            int n = s[0].Length;
            for (int r = 0; r + 1 < s.Length; r++)
            {
                Vector3 inside = (Mid(s[r]) + Mid(s[r + 1])) * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    k.TriFrom(s[r][i], s[r][j], s[r + 1][j], inside);
                    k.TriFrom(s[r][i], s[r + 1][j], s[r + 1][i], inside);
                }
            }
            Vector3 first = Mid(s[0]), last = Mid(s[s.Length - 1]), along = last - first;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                k.Tri(first, s[0][i], s[0][j], -along);
                k.Tri(last, s[s.Length - 1][i], s[s.Length - 1][j], along);
            }
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }
}
