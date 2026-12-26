using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Shared IMGUI helpers: a 720-high virtual canvas and one quiet style (RSG-T182): a single family in four weights,
    /// white on dark, one accent, hairlines instead of boxes.
    /// </summary>
    public static class Ui
    {
        public const float RefHeight = 720f;
        // Every size and shape of screen (RSG-T311). The canvas is at least this wide, so on a tall screen it is drawn smaller; and at
        // most this wide and high, in the middle, so on a very wide one nothing is out at the edges where the eye never goes.
        const float Narrowest = 960f, Widest = 1440f, Tallest = 900f;
        static Rect Safe { get { Rect r = Screen.safeArea; return r.width < 1f || r.height < 1f ? new Rect(0f, 0f, Screen.width, Screen.height) : r; } }
        public static float Scale { get { Rect r = Safe; return Mathf.Max(0.01f, Mathf.Min(r.height / RefHeight, r.width / Narrowest)); } }
        public static float Width => Mathf.Min(Widest, Safe.width / Scale);
        public static float Height => Mathf.Min(Tallest, Safe.height / Scale);
        /// <summary>The canvas's top left corner, in screen pixels from the top left.</summary>
        public static Vector2 Corner { get { Rect r = Safe; float s = Scale; return new Vector2(r.x + (r.width - Width * s) * 0.5f, Screen.height - r.yMax + (r.height - Height * s) * 0.5f); } }
        /// <summary>The whole of the screen, in the canvas's units: what a backdrop fills.</summary>
        public static Rect Whole { get { Vector2 c = Corner; float s = Scale; return new Rect(-c.x / s, -c.y / s, Screen.width / s, Screen.height / s); } }
        /// <summary>A place on the canvas for a point given in screen pixels from the bottom left, as a camera gives it.</summary>
        public static Vector2 FromScreen(Vector3 p) { Vector2 c = Corner; float s = Scale; return new Vector2((p.x - c.x) / s, (Screen.height - p.y - c.y) / s); }

        public static readonly Color Accent = new Color(0.45f, 0.93f, 1f), White = new Color(0.96f, 0.98f, 1f);
        public static readonly Color Dim = new Color(0.8f, 0.87f, 0.95f, 0.72f), Faint = new Color(0.8f, 0.87f, 0.95f, 0.36f), Line = new Color(0.8f, 0.9f, 1f, 0.16f);

        static Texture2D disc, ring, fade, dart;
        static GUIStyle label, button;
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        const int TitleSize = 40;        // text this big or bigger is set in the light weight

        // Open licensed (SIL OFL); the licence ships beside it in Resources/Fonts.
        // Rajdhani has no Korean: whatever has Hangul in it is set in the other face, which comes in two weights (RSG-T318).
        static Font Face(string weight, bool hangul = false)
        {
            string name = !hangul ? weight : weight == "SemiBold" ? "Hangul-SemiBold" : "Hangul-Regular";
            if (!fonts.TryGetValue(name, out Font f) || f == null) fonts[name] = f = Resources.Load<Font>("Fonts/" + (hangul ? "Gyre" : "Rajdhani-") + name);
            return f;
        }

        static bool Hangul(string s)
        {
            if (s != null) foreach (char c in s) if (c >= '\uac00' && c <= '\ud7a3' || c >= '\u3131' && c <= '\u318e') return true;
            return false;
        }

        // ---------------------------------------------------------------- text that is longer than its place (RSG-T318)

        static readonly Dictionary<(string, int, int, int, Font), (string text, int size)> fits = new Dictionary<(string, int, int, int, Font), (string, int)>();

        /// <summary>The size, and for Korean the lines, at which text goes into w by h: its own when it fits, or down to six tenths of it.</summary>
        static string Fit(string text, GUIStyle st, float w, float h, bool hangul)
        {
            // Most of it plainly fits on one line. What is being typed out (RSG-T105) was laid out before.
            if (string.IsNullOrEmpty(text) || text.Length * st.fontSize * (hangul ? 1f : 0.75f) < w || text.IndexOf('<') >= 0) return text;
            var key = (text, st.fontSize, Mathf.RoundToInt(w), Mathf.RoundToInt(h), st.font);
            if (!fits.TryGetValue(key, out var fit))
            {
                int full = st.fontSize, least = Mathf.Max(9, Mathf.RoundToInt(full * 0.6f));
                for (int s = full; ; s--)
                {
                    st.fontSize = s;
                    fit = (hangul ? Fold(text, st, w) : text, s);
                    measure.text = "A";
                    float line = st.CalcHeight(measure, w);
                    measure.text = fit.text;
                    if (s <= least || st.CalcHeight(measure, w) <= Mathf.Max(h, line) + 1f) break;
                }
                if (fits.Count > 800) fits.Clear();
                fits[key] = fit;
            }
            st.fontSize = fit.size;
            return fit.text;
        }

        /// <summary>Korean turns the line between words, which the engine doesn't know: the space there becomes the end of the line.</summary>
        static string Fold(string text, GUIStyle st, float w)
        {
            st.wordWrap = false;
            char[] c = text.ToCharArray();
            int line = 0, last = -1;
            for (int i = 0; i <= c.Length; i++)
            {
                if (i < c.Length && c[i] != ' ' && c[i] != '\n') continue;
                measure.text = new string(c, line, i - line);
                if (last > line && st.CalcSize(measure).x > w - 1f) { c[last] = '\n'; line = last + 1; }
                last = i;
                if (i < c.Length && c[i] == '\n') line = i + 1;
            }
            st.wordWrap = true;
            return new string(c);
        }

        /// <summary>The text with its lines turned for this width, letter for letter as long as it was.</summary>
        public static string Folded(string text, int size, float width, FontStyle style = FontStyle.Normal)
            => Hangul(text) ? Fold(text, Label(size, TextAnchor.UpperLeft, style, true), width) : text;

        /// <summary>How wide the text is on one line.</summary>
        public static float WidthOf(string text, int size, FontStyle style = FontStyle.Normal)
        {
            GUIStyle st = Label(size, TextAnchor.UpperLeft, style, Hangul(text));
            st.wordWrap = false;
            measure.text = text;
            float w = st.CalcSize(measure).x;
            st.wordWrap = true;
            return w;
        }

        public static void Begin(int depth)
        {
            GUI.depth = depth;
            float s = Scale;
            GUI.matrix = Matrix4x4.TRS(Corner, Quaternion.identity, new Vector3(s, s, 1f));
        }

        public static Texture2D Disc => disc != null ? disc : (disc = MakeCircle(128, 0f));
        public static Texture2D Ring => ring != null ? ring : (ring = MakeCircle(128, 0.84f));

        static Texture2D MakeCircle(int size, float innerFrac)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float r = size * 0.5f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01((1f - d) * size * 0.5f);
                if (innerFrac > 0f) a *= Mathf.Clamp01((d - innerFrac) * size * 0.5f);
                px[y * size + x] = new Color(1, 1, 1, a);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>Darkness from the left edge of a rect, easing to nothing at its right (or the other way about).</summary>
        public static void Shade(Rect r, Color color, bool fromRight = false)
        {
            if (fade == null)
            {
                fade = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int i = 0; i < 128; i++) fade.SetPixel(i, 0, new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, i / 127f)));
                fade.Apply();
            }
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(r, fade, fromRight ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f));
            GUI.color = old;
        }

        public static GUIStyle Label(int size, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold, bool hangul = false)
        {
            if (label == null) label = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true, padding = new RectOffset(), margin = new RectOffset() };
            label.font = Face(size >= TitleSize ? "Light" : style == FontStyle.Normal ? "Medium" : "SemiBold", hangul);
            label.fontSize = Mathf.RoundToInt(size * (hangul ? 0.98f : 1.18f));   // Rajdhani runs small
            label.alignment = anchor;
            label.fontStyle = FontStyle.Normal;      // the faces carry their own weight
            label.normal.textColor = Color.white;
            return label;
        }

        /// <summary>Text with a soft dark shadow so it reads over the bright tunnel.</summary>
        public static void Text(Rect r, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            bool hangul = Hangul(text);
            GUIStyle st = Label(size, anchor, style, hangul);
            text = Fit(text, st, r.width, r.height, hangul);
            Color old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f * color.a);
            GUI.Label(new Rect(r.x + 1f, r.y + 1.5f, r.width, r.height), text, st);
            GUI.color = color;
            GUI.Label(r, text, st);
            GUI.color = old;
        }

        /// <summary>Text set letter by letter with air between, for headings; returns its width. align 0 left, 0.5 centred, 1 right;
        /// wider than fit, it is set smaller.</summary>
        public static float Spaced(float x, float y, string text, int size, Color color, float gap, float align = 0f, float fit = 0f)
        {
            bool hangul = Hangul(text);
            GUIStyle st = Label(size, TextAnchor.UpperLeft, FontStyle.Normal, hangul);
            st.wordWrap = false;
            if (hangul) gap *= 0.6f;        // its letters have air of their own
            float width = -gap;
            foreach (char c in text) width += Advance(st, c) + gap;
            if (fit > 0f && width > fit)
            {
                float k = Mathf.Max(0.5f, fit / width);
                y += st.fontSize * (1f - k) * 0.6f;
                st.fontSize = Mathf.Max(8, Mathf.FloorToInt(st.fontSize * k));
                gap *= k;
                width = -gap;
                foreach (char c in text) width += Advance(st, c) + gap;
            }
            x -= width * align;
            Color old = GUI.color;
            foreach (char c in text)
            {
                string s = One(c);
                float w = Advance(st, c);
                var at = new Rect(x, y, w + 20f, size * 1.6f);
                GUI.color = new Color(0f, 0f, 0f, 0.5f * color.a);
                GUI.Label(new Rect(at.x + 1f, at.y + 1.5f, at.width, at.height), s, st);
                GUI.color = color;
                GUI.Label(at, s, st);
                x += w + gap;
            }
            GUI.color = old;
            st.wordWrap = true;
            return width;
        }

        static readonly string[] ones = new string[256];
        static readonly Dictionary<char, string> others = new Dictionary<char, string>();
        static string One(char c)
        {
            if (c < 256) return ones[c] ??= c.ToString();
            if (!others.TryGetValue(c, out string s)) others[c] = s = c.ToString();
            return s;
        }
        static readonly GUIContent measure = new GUIContent();
        static float Advance(GUIStyle st, char c)
        {
            if (c == ' ') return st.fontSize * 0.3f;
            measure.text = One(c);
            return st.CalcSize(measure).x;
        }

        public static float TextHeight(string text, int size, float width, FontStyle style = FontStyle.Normal)
        {
            bool hangul = Hangul(text);
            GUIStyle st = Label(size, TextAnchor.UpperLeft, style, hangul);
            measure.text = hangul && text.IndexOf('\n') < 0 ? Fold(text, st, width) : text;
            return st.CalcHeight(measure, width);
        }

        public static bool Button(Rect r, string text, int size = 26, bool highlight = false)
        {
            if (button == null)
            {
                button = new GUIStyle(GUI.skin.button);
                var bg = new Texture2D(1, 1); bg.SetPixel(0, 0, new Color(0.05f, 0.08f, 0.12f, 0.8f)); bg.Apply();
                var hv = new Texture2D(1, 1); hv.SetPixel(0, 0, new Color(0.12f, 0.2f, 0.28f, 0.95f)); hv.Apply();
                button.normal.background = bg;
                button.hover.background = hv;
                button.active.background = hv;
                button.normal.textColor = button.hover.textColor = button.active.textColor = Color.white;
            }
            bool hangul = Hangul(text);
            button.font = Face("SemiBold", hangul);
            button.fontStyle = FontStyle.Normal;
            button.fontSize = Mathf.RoundToInt(size * (hangul ? 0.92f : 1.1f));
            measure.text = text;
            while (button.fontSize > 9 && button.CalcSize(measure).x > r.width) button.fontSize--;
            Color old = GUI.color;
            if (highlight) GUI.color = new Color(0.7f, 0.95f, 1f);
            bool hit = GUI.Button(r, text, button);
            GUI.color = old;
            if (hit) AudioHub.I.Play(Sfx.Select, 0.5f);
            return hit;
        }

        /// <summary>A hairline track with its filled part drawn over it.</summary>
        public static void Bar(Rect r, float fill, Color color)
        {
            Fill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(0f, 0f, 0f, 0.4f));
            Fill(r, new Color(1f, 1f, 1f, 0.14f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), color);
        }

        public static void Fill(Rect r, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>An isosceles triangle, point up, about its middle. It is drawn at its own size on the screen, to whole pixels, so both its edges are
        /// clean and the same (RSG-T352).</summary>
        public static void Triangle(Vector2 centre, Vector2 size, Color color)
        {
            float s = Scale;
            Vector2 corner = Corner;
            int w = Mathf.Max(3, Mathf.RoundToInt(size.x * s)), h = Mathf.Max(3, Mathf.RoundToInt(size.y * s));
            if (dart == null || dart.width != w || dart.height != h)
            {
                if (dart != null) Object.Destroy(dart);
                dart = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
                var px = new Color[w * h];
                float half = w * 0.5f, lean = Mathf.Sqrt(half * half + h * (float)h);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        // How far inside the slanted side the middle of this pixel is.
                        float inside = (half * (h - y - 0.5f) - h * Mathf.Abs(x + 0.5f - half)) / lean;
                        px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(inside + 0.5f));
                    }
                dart.SetPixels(px);
                dart.Apply();
            }
            var at = new Vector2(Mathf.Round(corner.x + centre.x * s - w * 0.5f), Mathf.Round(corner.y + centre.y * s - h * 0.5f));
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect((at.x - corner.x) / s, (at.y - corner.y) / s, w / s, h / s), dart);
            GUI.color = old;
        }

        public static void Circle(Vector2 centre, float radius, Color color, bool filled = true)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(centre.x - radius, centre.y - radius, radius * 2, radius * 2), filled ? Disc : Ring);
            GUI.color = old;
        }
    }
}
