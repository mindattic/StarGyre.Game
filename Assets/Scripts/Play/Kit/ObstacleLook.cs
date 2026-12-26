using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What a kit obstacle is made of (RSG-T121).</summary>
    public enum Skin { Girder, Slab, Stone, Crystal }

    /// <summary>
    /// The colours and substance of a stage's obstacles (RSG-T121): start from <see cref="Of"/> and change what the stage
    /// wants different. Edge is the promise that a thing kills, so keep it hot and unlike anything harmless nearby.
    /// </summary>
    public sealed class ObstacleLook
    {
        public Skin Skin = Skin.Girder;
        public Color Body = new Color(0.3f, 0.32f, 0.4f);
        public Color Trim = new Color(0.75f, 0.55f, 0.12f);
        public Color Edge = new Color(1f, 0.2f, 0.14f);
        /// <summary>The lamp while there is nothing to fear yet, and once it is about to move or arrive.</summary>
        public Color Calm = new Color(0.3f, 1f, 0.5f), Alarm = new Color(1f, 0.3f, 0.08f);

        /// <summary>A stage's own rock and accent colours from the script, in this skin.</summary>
        public static ObstacleLook Of(int stage, Skin skin = Skin.Girder)
        {
            var look = new ObstacleLook { Skin = skin };
            Campaign.Stage s = Campaign.StageAt(stage);
            if (s == null) return look;
            // A script rock can be nearly black: lifted until the shape reads against the sky.
            Color rock = s.palette.Rock;
            look.Body = Color.Lerp(rock, Color.white, Mathf.Clamp01(0.45f - rock.maxColorComponent) + 0.06f);
            look.Trim = s.palette.Accent;
            return look;
        }

        public ObstacleLook In(Skin skin) { var l = (ObstacleLook)MemberwiseClone(); l.Skin = skin; return l; }
        public ObstacleLook Lit(Color edge) { var l = (ObstacleLook)MemberwiseClone(); l.Edge = edge; return l; }
    }

    /// <summary>Draws an <see cref="Obstacle"/>'s parts: a flat-shaded plate in the look's skin, hot edges and lamps.</summary>
    static class ObstacleArt
    {
        static Material halo;

        /// <summary>A box len by half * 2, centred on its transform and lying along its x.</summary>
        public static void Bar(Transform on, ObstacleLook look, float len, float half, float depth, List<Mesh> made, List<MeshRenderer> edges, bool body = true)
        {
            bool rough = look.Skin == Skin.Stone || look.Skin == Skin.Crystal;
            int nu = rough ? Mathf.Clamp(Mathf.RoundToInt(len / 0.13f), 2, 24) : 1, nv = rough ? Mathf.Clamp(Mathf.RoundToInt(half * 2f / 0.13f), 2, 10) : 1;
            if (body) Plate(on, look, nu, nv, depth, (u, v) => new Vector2((u - 0.5f) * len, (v - 0.5f) * half * 2f), made);
            Mesh box = MeshKit.Box(Vector3.one);
            float front = -depth * 0.5f;
            if (!rough && body)
            {
                int n = Mathf.Clamp(Mathf.RoundToInt(len / Mathf.Max(0.24f, half)), 1, 14);
                for (int i = 0; i < n; i++)
                {
                    float x = ((i + 0.5f) / n - 0.5f) * len;
                    bool girder = look.Skin == Skin.Girder;
                    Lay(on, "Brace", box, Look.Lit(look.Trim, 0.3f), new Vector3(x, 0f, front - 0.012f), girder ? 45f : 90f, new Vector3(Mathf.Min(half * 1.9f, len / n * 1.3f), girder ? 0.035f : 0.02f, 0.024f));
                }
            }
            Material hot = Look.Glow(look.Edge, 2.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                edges.Add(Lay(on, "Edge", box, hot, new Vector3(0f, half * s, front), 0f, new Vector3(len, 0.01f, body ? 0.05f : 0.012f)));
                edges.Add(Lay(on, "End", box, hot, new Vector3(len * 0.5f * s, 0f, front), 90f, new Vector3(half * 2f, 0.01f, body ? 0.05f : 0.012f)));
            }
        }

        /// <summary>A slice of a ring about its transform, half radians either side of its x.</summary>
        public static void Slice(Transform on, ObstacleLook look, float inner, float outer, float half, float depth, List<Mesh> made, List<MeshRenderer> edges, bool body = true)
        {
            bool rough = look.Skin == Skin.Stone || look.Skin == Skin.Crystal;
            int nu = Mathf.Max(2, Mathf.RoundToInt(half * 2f * 8f)), nv = rough ? Mathf.Clamp(Mathf.RoundToInt((outer - inner) / 0.15f), 2, 8) : 1;
            if (body) Plate(on, look, nu, nv, depth, (u, v) =>
            {
                float a = (u - 0.5f) * 2f * half, r = Mathf.Lerp(inner, outer, v);
                return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }, made);
            Mesh box = MeshKit.Box(Vector3.one);
            float front = -depth * 0.5f, mid = (inner + outer) * 0.5f, reach = outer - inner;
            if (!rough && body)
                for (int i = 1, n = Mathf.RoundToInt(half * 2f / 0.4f); i < n; i++)
                {
                    float a = ((float)i / n - 0.5f) * 2f * half;
                    Lay(on, "Seam", box, Look.Lit(look.Trim, 0.3f), Polar(a, mid, front - 0.012f), a * Mathf.Rad2Deg + (look.Skin == Skin.Girder ? 20f : 0f), new Vector3(reach * 0.94f, 0.025f, 0.024f));
                }
            if (half > Mathf.PI - 0.01f) return;
            for (int s = -1; s <= 1; s += 2)
                edges.Add(Lay(on, "Edge", box, Look.Glow(look.Edge, 2.8f), Polar(half * s, mid, front), half * s * Mathf.Rad2Deg, new Vector3(reach, 0.012f, body ? 0.06f : 0.014f)));
        }

        /// <summary>A round body: a ball with a hot rim.</summary>
        public static void Ball(Transform on, ObstacleLook look, float radius, List<Mesh> made, List<MeshRenderer> edges)
        {
            bool rough = look.Skin == Skin.Stone || look.Skin == Skin.Crystal;
            MeshKit.Child(on, "Ball", rough ? Stones.Mesh(radius, 1, 0.18f, Random.Range(0, 6)) : MeshKit.Ico(radius, 2, 0f, Random.Range(0, 6)), Cover(look), Vector3.zero, new Vector3(0f, 0f, Random.value * 360f));
            if (!rough) MeshKit.Child(on, "Band", MeshKit.Prism(20, radius * 1.03f, radius * 0.22f), Look.Lit(look.Trim, 0.3f), Vector3.zero, new Vector3(68f, 24f, 0f));
            Mesh rim = MeshKit.Arc(radius * 0.97f, radius * 0.97f + 0.022f, 0f, Tunnel.TwoPi, 28, 0.03f);
            made.Add(rim);
            edges.Add(MeshKit.Child(on, "Rim", rim, Look.Glow(look.Edge, 2.8f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>());
        }

        /// <summary>A signal lamp with a soft glow round it; the obstacle colours both.</summary>
        public static void Lamp(Transform on, ObstacleLook look, Vector2 at, float depth, List<MeshRenderer> lamps, List<MeshRenderer> halos)
        {
            if (halo == null) halo = Look.Halo(Color.white, 1f);
            Vector3 p = new Vector3(at.x, at.y, -depth * 0.5f - 0.04f - Relief(look) * 1.2f);     // proud of the lumps and spikes
            lamps.Add(MeshKit.Child(on, "Lamp", MeshKit.Octa(0.032f, 0.032f, 0.03f), Look.Glow(Color.white, 2f), p, Vector3.zero).GetComponent<MeshRenderer>());
            halos.Add(MeshKit.Child(on, "Lamp Glow", Look.HaloCard, halo, p + Vector3.back * 0.03f, Vector3.zero, 0.3f).GetComponent<MeshRenderer>());
        }

        /// <summary>How far a skin's surface stands out toward the camera.</summary>
        static float Relief(ObstacleLook look) => look.Skin == Skin.Stone ? 0.07f : look.Skin == Skin.Crystal ? 0.17f : 0f;

        /// <summary>The body's surface: cratered stone, cracked crystal or riveted plate, sized to an obstacle that grows as it nears.</summary>
        static Material Cover(ObstacleLook look) => look.Skin == Skin.Stone ? Skins.Grown(Surface.Rock, look.Body, 1.1f, 0.15f)
            : look.Skin == Skin.Crystal ? Skins.Grown(Surface.Ice, look.Body, 1f, 0.35f, look.Trim * 0.7f)
            : Skins.Grown(Surface.Plate, look.Body, look.Skin == Skin.Slab ? 1.2f : 0.8f, 0.15f, look.Trim * 1.1f);

        static Vector3 Polar(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        static MeshRenderer Lay(Transform on, string name, Mesh mesh, Material mat, Vector3 at, float deg, Vector3 scale)
        {
            GameObject go = MeshKit.Child(on, name, mesh, mat, at, new Vector3(0f, 0f, deg));
            go.transform.localScale = scale;
            return go.GetComponent<MeshRenderer>();
        }

        /// <summary>A plate over a grid of places: face toward the camera, sides, no back. Stone is lumpy, crystal spiked.</summary>
        static void Plate(Transform on, ObstacleLook look, int nu, int nv, float depth, System.Func<float, float, Vector2> place, List<Mesh> made)
        {
            var verts = new List<Vector3>();
            float h = depth * 0.5f, relief = Relief(look);
            var grid = new Vector3[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float u = i, v = j;
                    bool rim = i == 0 || j == 0 || i == nu || j == nv;
                    // Inside points wander; the outline stays put, so what you see is what you hit.
                    if (relief > 0f && !rim) { u += Random.Range(-0.3f, 0.3f); v += Random.Range(-0.3f, 0.3f); }
                    Vector2 p = place(u / nu, v / nv);
                    float up = relief == 0f || rim ? 0f : look.Skin == Skin.Crystal ? ((i + j) % 2 == 0 ? relief : 0.02f) * Random.Range(0.6f, 1.2f) : Random.Range(-0.3f, 1f) * relief;
                    grid[i, j] = new Vector3(p.x, p.y, -h - up);
                }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    Tri(verts, grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], Vector3.back);
                    Tri(verts, grid[i, j], grid[i + 1, j + 1], grid[i, j + 1], Vector3.back);
                }
            for (int i = 0; i < nu; i++) { Side(verts, grid[i, 0], grid[i + 1, 0], grid[i, 1], h); Side(verts, grid[i, nv], grid[i + 1, nv], grid[i, nv - 1], h); }
            for (int j = 0; j < nv; j++) { Side(verts, grid[0, j], grid[0, j + 1], grid[1, j], h); Side(verts, grid[nu, j], grid[nu, j + 1], grid[nu - 1, j], h); }
            var tris = new int[verts.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            var m = new Mesh { name = "obstacle" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            made.Add(m);
            MeshKit.Make("Body", m, Cover(look), on);
        }

        static void Side(List<Vector3> verts, Vector3 a, Vector3 b, Vector3 inside, float h)
        {
            Vector3 c = new Vector3(b.x, b.y, h), d = new Vector3(a.x, a.y, h), away = a - inside;
            away.z = 0f;
            Tri(verts, a, b, c, away);
            Tri(verts, a, c, d, away);
        }

        static void Tri(List<Vector3> verts, Vector3 a, Vector3 b, Vector3 c, Vector3 facing)
        {
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f;
            verts.Add(a);
            verts.Add(flip ? c : b);
            verts.Add(flip ? b : c);
        }
    }
}
