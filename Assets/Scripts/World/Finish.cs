using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Finishes made in code for the skins (RSG-T225, T229, T230): cast concrete, road asphalt, dressed stone, ground steel and wood panelling.
    /// Each is a pattern and its bumps, put on a skinned material in place of the image it came with. Polished is the one
    /// that shows what stands round it.
    /// </summary>
    public static class Finish
    {
        public enum Kind { Concrete, Asphalt, Ashlar, Steel, Wood }

        const int Size = 512;
        static readonly Texture2D[][] made = new Texture2D[5][];

        /// <summary>Give a skinned material of one's own another finish. A flat one, where there are no skins, stays as it is.</summary>
        public static Material On(Material m, Kind kind, float gloss, float relief = 1f)
        {
            if (!m.HasProperty("_Pattern")) return m;
            Texture2D[] two = made[(int)kind];
            if (two == null || two[0] == null) made[(int)kind] = two = Make(kind);
            m.SetTexture("_Pattern", two[0]);
            m.SetTexture("_Bumps", two[1]);
            m.SetFloat("_Gloss", gloss);
            m.SetFloat("_Relief", relief);
            return m;
        }

        /// <summary>Metal that mirrors a room of lamps, or null where the shader cannot run. It counts as no obstacle: put something solid inside.</summary>
        public static Material Polished()
        {
            Shader s = Resources.Load<Shader>("Shaders/Polished");
            return s != null && s.isSupported ? new Material(s) { name = "polished" } : null;
        }

        // ---------------------------------------------------------------- patterns, each repeating at its edges

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        /// <summary>Smooth noise with so many cells across and up the tile.</summary>
        static float Noise(float u, float v, int across, int up, int seed)
        {
            float x = u * across, y = v * up;
            int i = (int)x, j = (int)y;
            float f = x - i, g = y - j;
            f = f * f * (3f - 2f * f); g = g * g * (3f - 2f * g);
            int i1 = (i + 1) % across, j1 = (j + 1) % up;
            i %= across; j %= up;
            float a = Hash(i, j, seed), b = Hash(i1, j, seed), c = Hash(i, j1, seed), d = Hash(i1, j1, seed);
            return a + (b - a) * f + (c - a + (a - b - c + d) * f) * g;
        }

        static float Clouds(float u, float v, int cells, int seed) => 0.55f * Noise(u, v, cells, cells, seed) + 0.29f * Noise(u, v, cells * 2, cells * 2, seed + 1) + 0.16f * Noise(u, v, cells * 4, cells * 4, seed + 2);
        static float Ease(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        /// <summary>How far, in tiles, from the nearest of so many evenly spaced lines.</summary>
        static float Line(float u, int count) { float x = u * count; return Mathf.Abs(x - Mathf.Round(x)) / count; }

        /// <summary>Its tone about a half, and its height in the same measure as the tile.</summary>
        static void At(Kind kind, float u, float v, out float tone, out float height)
        {
            float grit = Hash((int)(u * Size), (int)(v * Size), 5) - 0.5f;
            if (kind == Kind.Concrete)
            {
                // Two panels across and three lifts up, each cast a little different; tie holes, and rain drawn down from the joints.
                int px = (int)(u * 2f), py = (int)(v * 3f);
                float joint = Mathf.Min(Line(u, 2), Line(v, 3)), inX = u * 2f - px, inY = v * 3f - py;
                float hx = (Mathf.Abs(inX - 0.5f) - 0.3f) * 0.5f, hy = (Mathf.Abs(inY - 0.5f) - 0.28f) / 3f, hole = Mathf.Sqrt(hx * hx + hy * hy);
                float stain = Ease(0.52f, 0.85f, Noise(u, v, 26, 2, 11)) * Ease(0f, 0.9f, inY);
                float open = Ease(0.0032f, 0.0012f, joint), pit = Ease(0.0075f, 0.0055f, hole);
                tone = 0.5f + 0.05f * (Hash(px, py, 12) - 0.5f) + 0.16f * (Clouds(u, v, 5, 13) - 0.5f) + 0.05f * grit - 0.1f * stain - 0.2f * open - 0.2f * pit;
                height = 0.0016f * (Clouds(u, v, 9, 14) - 0.5f) - 0.003f * open - 0.004f * pit;
            }
            else if (kind == Kind.Asphalt)
            {
                // Small stones in tar, worn unevenly, and a few cracks run over with fresh tar.
                float stones = Noise(u, v, 128, 128, 21), crack = Mathf.Abs(Clouds(u, v, 3, 22) - 0.5f), broken = Ease(0.5f, 0.62f, Noise(u, v, 4, 4, 23));
                float tar = Ease(0.007f, 0.003f, crack) * broken;
                tone = 0.5f + 0.13f * (stones - 0.5f) + 0.08f * grit + 0.14f * (Clouds(u, v, 4, 24) - 0.5f) - 0.22f * tar;
                height = 0.0012f * stones * (1f - tar);
            }
            else if (kind == Kind.Ashlar)
            {
                // Big blocks in three courses, sawn flat, their joints a hair wide and their edges just eased.
                int row = (int)(v * 3f);
                float along = u * 2f + 0.5f * (row % 2) + (row == 2 ? 0.25f : 0f), x = Mathf.Abs(along - Mathf.Round(along)) * 0.5f, joint = Mathf.Min(x, Line(v, 3));
                int block = (int)along % 2;
                float edge = Ease(0.009f, 0.002f, joint), open = Ease(0.0026f, 0.001f, joint);
                tone = 0.5f + 0.09f * (Hash(block, row, 31) - 0.5f) + 0.14f * (Clouds(u, v, 6, 32) - 0.5f) + 0.05f * (Noise(u, v, 90, 12, 33) - 0.5f) + 0.03f * grit + 0.05f * edge * (1f - open) - 0.2f * open;
                height = -0.003f * edge - 0.002f * open + 0.0006f * Noise(u, v, 40, 40, 34);
            }
            else if (kind == Kind.Wood)
            {
                // Panelling: tall boards of old timber, two lengths of them, the grain drawn up each and a lap where they meet.
                int board = (int)(u * 7f), length = (int)(v * 2f + 0.5f * (board % 2)) % 2;
                float seed = Hash(board, length, 51), lap = Line(u, 7), end = Mathf.Abs(Mathf.Repeat(v * 2f + 0.5f * (board % 2) + 0.5f, 1f) - 0.5f) * 0.5f;
                float grain = Noise(u, v, 210, 5, 52), figure = Mathf.Abs(Mathf.Sin((Noise(u, v, 28, 3, 53) * 5f + seed * 3f) * Mathf.PI));
                float open = Mathf.Max(Ease(0.004f, 0.0015f, lap), Ease(0.003f, 0.001f, end));
                tone = 0.5f + 0.16f * (seed - 0.5f) + 0.13f * (grain - 0.5f) + 0.07f * (figure - 0.5f) + 0.02f * grit - 0.26f * open;
                height = 0.0007f * grain - 0.004f * open - 0.002f * Ease(0.012f, 0.002f, lap);
            }
            else
            {
                // Ground along the tile's height: fine lines, some deeper, over a slow unevenness.
                float fine = Noise(u, v, 256, 6, 41), deep = Ease(0.8f, 0.95f, Noise(u, v, 170, 3, 42)) * Ease(0.35f, 0.7f, Noise(u, v, 6, 5, 43));
                tone = 0.5f + 0.09f * (fine - 0.5f) + 0.13f * (Clouds(u, v, 3, 44) - 0.5f) + 0.02f * grit + 0.1f * deep;
                height = 0.0003f * fine - 0.0007f * deep;
            }
        }

        static readonly System.Threading.Tasks.Task<(Color32[] tones, Color32[] bumps)>[] ahead = new System.Threading.Tasks.Task<(Color32[] tones, Color32[] bumps)>[System.Enum.GetValues(typeof(Kind)).Length];
        /// <summary>Have them all painted by another thread before a place asks for one: a tenth of a second each (RSG-T295).</summary>
        internal static void Ahead()
        {
            for (int i = 0; i < ahead.Length; i++) { Kind kind = (Kind)i; ahead[i] ??= System.Threading.Tasks.Task.Run(() => Painted(kind)); }
        }

        static (Color32[] tones, Color32[] bumps) Painted(Kind kind)
        {
            var high = new float[Size * Size];
            var tones = new Color32[Size * Size];
            var bumps = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    At(kind, (x + 0.5f) / Size, (y + 0.5f) / Size, out float tone, out high[y * Size + x]);
                    byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(tone) * 255f);
                    tones[y * Size + x] = new Color32(b, b, b, 0);       // nothing on it is lit
                }
            byte Code(float n) => (byte)Mathf.RoundToInt((n * 0.5f + 0.5f) * 255f);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = high[y * Size + (x + 1) % Size] - high[y * Size + (x + Size - 1) % Size], dy = high[(y + 1) % Size * Size + x] - high[(y + Size - 1) % Size * Size + x];
                    Vector3 n = new Vector3(-dx * Size * 0.5f, -dy * Size * 0.5f, 1f).normalized;
                    bumps[y * Size + x] = new Color32(Code(n.x), Code(n.y), Code(n.z), 255);
                }
            return (tones, bumps);
        }

        static Texture2D[] Make(Kind kind)
        {
            Ahead();
            (Color32[] tones, Color32[] bumps) = ahead[(int)kind].GetAwaiter().GetResult();
            Texture2D Image(string what, Color32[] px)
            {
                var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true) { name = kind + what, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
                t.SetPixels32(px);
                t.Apply(true, true);
                return t;
            }
            return new[] { Image(" pattern", tones), Image(" bumps", bumps) };
        }
    }
}
