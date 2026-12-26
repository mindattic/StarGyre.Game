using UnityEngine;

namespace StarGyre
{
    /// <summary>Wheels, screws and jewels for the places of the machine that keep time (RSG-T282). All are made about the z axis, their faces across it.</summary>
    static class Wheelwork
    {
        static Vector3 On(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        /// <summary>
        /// How far a wheel of n2 teeth must be turned for them to stand in the gaps of one of n1 teeth that is turned by first, with its
        /// middle that way from the other's: in degrees, counted the same way round (RSG-T344). It then runs at -n1 / n2 of the first one's rate.
        /// </summary>
        public static float Meshed(float first, int n1, int n2, float way) => way + 180f - 360f / n2 * (0.5f + (first - way) * n1 / 360f);

        /// <summary>
        /// A cut wheel: teeth tapering to a rounded point, a stepped rim, arms that narrow outward from the hub, and the hub's collar.
        /// raked teeth lean over, as an escape wheel's do. A ring has neither arms nor hub.
        /// </summary>
        public static void Wheel(Sculpt rim, Sculpt works, float r, int teeth, float deep, int arms, float tall, float raked = 0f, float band = 0.17f, bool ring = false)
        {
            float root = r - tall, inner = root * (1f - band), h = deep * 0.5f, w = Mathf.PI * 2f / teeth;
            for (int i = 0; i < teeth; i++)
            {
                float a = i * w, b = a + w, mid = (inner + root) * 0.5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    var o = new Vector3(0f, 0f, s);
                    rim.Face(On(a, inner, s * h), On(b, inner, s * h), On(b, mid, s * h), On(a, mid, s * h), o);
                    rim.Face(On(a, mid, s * h), On(b, mid, s * h), On(b, mid + 0.1f * tall, s * h * 0.72f), On(a, mid + 0.1f * tall, s * h * 0.72f), o);
                    rim.Face(On(a, mid + 0.1f * tall, s * h * 0.72f), On(b, mid + 0.1f * tall, s * h * 0.72f), On(b, root, s * h * 0.72f), On(a, root, s * h * 0.72f), o);
                }
                Vector3 up = On(a + w * 0.5f, 1f, 0f);
                rim.Face(On(a, inner, -h), On(b, inner, -h), On(b, inner, h), On(a, inner, h), -up);
                rim.Face(On(a, root, -h * 0.72f), On(b, root, -h * 0.72f), On(b, root, h * 0.72f), On(a, root, h * 0.72f), up);
                // The tooth: foot, shoulder and point.
                float c = a + w * 0.5f, lean = raked * w;
                float[] at = { root - 0.02f, root + tall * 0.62f, r }, half = { 0.3f * w, 0.22f * w, 0.08f * w }, over = { 0f, lean * 0.55f, lean };
                float z = h * 0.7f;
                for (int k = 0; k < 2; k++)
                {
                    float a0 = c + over[k] - half[k], b0 = c + over[k] + half[k], a1 = c + over[k + 1] - half[k + 1], b1 = c + over[k + 1] + half[k + 1];
                    for (int s = -1; s <= 1; s += 2) rim.Face(On(a0, at[k], s * z), On(b0, at[k], s * z), On(b1, at[k + 1], s * z), On(a1, at[k + 1], s * z), new Vector3(0f, 0f, s));
                    var side = new Vector3(-up.y, up.x, 0f);
                    rim.Face(On(a0, at[k], -z), On(a0, at[k], z), On(a1, at[k + 1], z), On(a1, at[k + 1], -z), -side).Face(On(b0, at[k], -z), On(b0, at[k], z), On(b1, at[k + 1], z), On(b1, at[k + 1], -z), side);
                }
                rim.Face(On(c + lean - half[2], r, -z), On(c + lean + half[2], r, -z), On(c + lean + half[2], r, z), On(c + lean - half[2], r, z), up);
            }
            if (ring) return;
            float hub = r * 0.17f;
            for (int i = 0; i < arms; i++)
            {
                float a = i * Mathf.PI * 2f / arms;
                Vector3 o = On(a, 1f, 0f), n = new Vector3(-o.y, o.x, 0f);
                float foot = r * 0.075f, tip = r * 0.042f, z = h * 0.6f;
                Vector3 P(float at, float half, int s, int f) => o * at + n * (half * s) + Vector3.forward * (z * f);
                for (int s = -1; s <= 1; s += 2)
                {
                    rim.Face(P(hub * 0.8f, foot, -1, s), P(hub * 0.8f, foot, 1, s), P(inner + 0.1f, tip, 1, s), P(inner + 0.1f, tip, -1, s), new Vector3(0f, 0f, s));
                    rim.Face(P(hub * 0.8f, foot, s, -1), P(hub * 0.8f, foot, s, 1), P(inner + 0.1f, tip, s, 1), P(inner + 0.1f, tip, s, -1), n * s);
                    // Where an arm runs into the rim it spreads.
                    rim.Face(P(inner - r * 0.09f, tip * 1.1f, s, 1), P(inner + 0.1f, tip * 1.1f, s, 1), P(inner + 0.1f, tip * 3.2f, s, 1), P(inner - r * 0.09f, tip * 1.1f, s, 1), Vector3.forward);
                    rim.Face(P(inner - r * 0.09f, tip * 1.1f, s, -1), P(inner + 0.1f, tip * 1.1f, s, -1), P(inner + 0.1f, tip * 3.2f, s, -1), P(inner - r * 0.09f, tip * 1.1f, s, -1), Vector3.back);
                }
            }
            Turned(rim, 24, Vector3.zero, hub, h, 0.3f);
            Turned(works, 18, Vector3.zero, hub * 0.55f, h * 1.6f, 0.4f);
        }

        /// <summary>A short solid drum with its edges turned off, both ends shut.</summary>
        public static void Turned(Sculpt s, int around, Vector3 at, float r, float half, float edge)
        {
            float e = Mathf.Min(r, half) * edge;
            var line = new[] { new Vector2(0f, half), new Vector2(r - e, half), new Vector2(r, half - e), new Vector2(r, e - half), new Vector2(r - e, -half), new Vector2(0f, -half) };
            Drum(s, line, around, at);
        }

        /// <summary>A turned shape seen from outside only; line runs from its near end (+z) to its far one, out from the axis.</summary>
        public static void Drum(Sculpt s, Vector2[] line, int around, Vector3 at)
        {
            for (int i = 0; i + 1 < line.Length; i++)
                for (int k = 0; k < around; k++)
                {
                    float a = k * Mathf.PI * 2f / around, b = (k + 1) * Mathf.PI * 2f / around;
                    Vector2 p = line[i], q = line[i + 1];
                    Vector3 n = On((a + b) * 0.5f, p.y - q.y, 0f) + Vector3.forward * (q.x - p.x);
                    s.Face(at + On(a, p.x, p.y), at + On(b, p.x, p.y), at + On(b, q.x, q.y), at + On(a, q.x, q.y), n);
                }
        }

        /// <summary>A jewel in its setting, looking along side (1 or -1 of z): the gold ring, the stone with its cup, three screws round them.</summary>
        public static void Jewel(Sculpt gold, Sculpt stone, Sculpt screw, Vector3 at, float r, float side)
        {
            Vector3 P(float a, float f, float z) => at + On(a, f * r, z * side * r);
            const int n = 20;
            for (int k = 0; k < n; k++)
            {
                float a = k * Mathf.PI * 2f / n, b = (k + 1) * Mathf.PI * 2f / n;
                Vector3 way = Vector3.forward * side, o = On((a + b) * 0.5f, 1f, 0f);
                gold.Face(P(a, 1.3f, 0f), P(b, 1.3f, 0f), P(b, 1.24f, 0.2f), P(a, 1.24f, 0.2f), o + way * 0.3f).Face(P(a, 1.24f, 0.2f), P(b, 1.24f, 0.2f), P(b, 1f, 0.2f), P(a, 1f, 0.2f), way).Face(P(a, 1f, 0.2f), P(b, 1f, 0.2f), P(b, 0.94f, 0.06f), P(a, 0.94f, 0.06f), way - o);
                stone.Face(P(a, 0.94f, 0.06f), P(b, 0.94f, 0.06f), P(b, 0.6f, 0.16f), P(a, 0.6f, 0.16f), way + o * 0.3f).Face(P(a, 0.6f, 0.16f), P(b, 0.6f, 0.16f), P(b, 0.14f, 0.02f), P(a, 0.14f, 0.02f), way - o * 0.3f);
            }
            for (int k = 0; k < 3; k++) Screw(screw, P(0.6f + k * Mathf.PI * 2f / 3f, 1.62f, 0f), 0.24f * r, side, k * 1.3f);
        }

        /// <summary>A screw's head with its slot.</summary>
        public static void Screw(Sculpt s, Vector3 at, float r, float side, float turn)
        {
            Quaternion q = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg);
            Turned(s, 14, at, r, r * 0.42f, 0.4f);
            for (int e = -1; e <= 1; e += 2) s.Box(at + q * new Vector3(0f, e * r * 0.44f, side * r * 0.45f), new Vector3(r * 1.5f, r * 0.6f, r * 0.2f), q);
        }
    }
}
