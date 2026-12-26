using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StarGyre
{
    /// <summary>
    /// Every screen that isn't flying (RSG-T182): the start menu, new and loaded saves, campaigns, level select, options,
    /// controls, credits, pause and the end of a run. One column of plain words down the left, what they are about on
    /// the right, the live tunnel behind. Keys, a pad, a mouse and a finger all drive the same list.
    /// </summary>
    public sealed partial class Menu : MonoBehaviour
    {
        public static Menu I { get; private set; }

        enum Page { Main, NewGame, Load, Campaigns, Levels, Options, Display, Graphics, Controls, MenuKeys, Credits, MusicCredits, Confirm, Pause, End, Dock, Fit, Strip, Ships, Route }

        sealed class Item
        {
            public string Label, Value;     // in English: the row looks them up as it is drawn (RSG-T318)
            public string Title;            // shown for the label: a name out of the script
            public bool Own;                // the value is shown as it stands
            public Action Go;               // chosen; null and not Off means it only shows
            public Action<int> Nudge;       // left and right
            public Action<float> Set;       // a click along its slider
            public float Fill = -1f;        // a slider, 0 to 1
            public bool Off, Done;
            public float Gap;               // space above it
            public int Act = -1;            // one of the Controls, with its keys and buttons beside it (RSG-T339)
        }

        readonly List<Item> items = new List<Item>();
        readonly Stack<(Page page, int sel)> back = new Stack<(Page, int)>();
        Page page = Page.Main;
        int sel, act = 1, target;
        float opened;
        Action queued;                      // clicks come in while drawing; what they do waits for the next frame
        Vector2 lastMouse;
        Rect[] rows = new Rect[0];

        bool Showing => Game.I != null && (Game.I.State != Game.Mode.Playing || Game.I.Paused || Game.I.Docked);
        static int backFrame = -1;
        /// <summary>Back belongs to a menu page over the pause screen, so it must not also unpause.</summary>
        public static bool TakesBack => I != null && I.Showing && (I.page != Page.Pause || backFrame == Time.frameCount);

        /// <summary>The page and the line highlighted, for the self-test's log.</summary>
        public string Where => Showing ? page + ":" + (sel < items.Count ? items[sel].Label : "") : "none";

        void Awake() => I = this;

        // ---------------------------------------------------------------- moving between pages

        void Home(Page p) { back.Clear(); Turn(p, 0); }
        void Open(Page p, int at = 0) { back.Push((page, sel)); Turn(p, at); }

        void Turn(Page p, int at)
        {
            page = p;
            opened = Time.unscaledTime;
            Fill();
            sel = at;
            if (sel >= items.Count || items[Mathf.Max(0, sel)].Off) { sel = 0; Step(1, false, true); }
        }

        void Back()
        {
            if (back.Count == 0) return;
            backFrame = Time.frameCount;
            if (page == Page.Options || page == Page.Display || page == Page.Graphics) Tuning.Save();
            var (p, s) = back.Pop();
            Turn(p, s);
            AudioHub.I.Play(Sfx.Back, 0.35f);
        }

        static readonly Page[] toured = { Page.Main, Page.NewGame, Page.Load, Page.Campaigns, Page.Levels, Page.Options, Page.Controls, Page.Credits, Page.MusicCredits, Page.Display, Page.Graphics, Page.MenuKeys };
        internal static int TourPages => toured.Length;

        /// <summary>The card of one campaign, for the long tour (RSG-T194).</summary>
        internal void TourAct(int which)
        {
            if (Game.I.State != Game.Mode.Title) return;
            Home(Page.Main);
            Open(Page.Campaigns, Mathf.Max(0, which - 1));
        }

        /// <summary>The self-test's look at every page in turn.</summary>
        public void Tour(int n)
        {
            if (Game.I.State != Game.Mode.Title) return;
            Home(Page.Main);
            act = Save.Sectors[Save.Furthest].Act;
            if (n > 0) Open(toured[n % toured.Length], n % toured.Length == 3 ? 2 : 0);
            opened -= 1f;       // no fade: the picture is taken at once
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null) return;
            // Which screen the game is on decides where the menu starts from.
            Page root = g.State == Game.Mode.Title ? Page.Main : g.State == Game.Mode.Playing ? g.Docked ? Page.Dock : Page.Pause : Page.End;
            if (!Showing) { shown = false; queued = null; return; }
            if (!shown || root != from) { shown = true; from = root; Home(root); return; }   // not the press that brought it up
            if (TunerOverlay.Visible || page == Page.Dock && back.Count == 0 && Time.unscaledTime - opened < 0.45f) return;      // the trigger was still being pressed

            Fill();
            sel = Mathf.Clamp(sel, 0, Mathf.Max(0, items.Count - 1));
            if (queued != null) { Action q = queued; queued = null; q(); return; }

            int dy = 0, dx = 0, turn = 0;
            bool go = false, esc = false;
            if (Controls.Listening) return;
            if (Controls.Pressed(Controls.Act.Up)) dy--;
            if (Controls.Pressed(Controls.Act.Down)) dy++;
            if (Controls.Pressed(Controls.Act.Less)) dx--;
            if (Controls.Pressed(Controls.Act.More)) dx++;
            if (Controls.Pressed(Controls.Act.Prior)) turn--;
            if (Controls.Pressed(Controls.Act.Next)) turn++;
            esc = Controls.Pressed(Controls.Act.Back);
            bool pauses = Controls.Pressed(Controls.Act.Pause);
            go = Controls.Pressed(Controls.Act.Accept) && !(pauses && page == Page.Main);      // or it would also pause the new run (RSG-T75)
            // What pauses also takes the pause off again, and Game sees to that.
            if (esc && !pauses && page == Page.Pause && back.Count == 0) { g.SetPaused(false); return; }
            if (esc && back.Count > 0) { Back(); return; }
            if (dy != 0) Step(dy, true);
            if (page == Page.Route && turn != 0) { TurnAct(turn); return; }
            if (page == Page.Levels && (dx != 0 || turn != 0)) { TurnAct(dx != 0 ? dx : turn); return; }
            if (items.Count == 0) return;
            Item it = items[sel];
            if (dx != 0 && it.Act >= 0) { column = (column + dx + Controls.Slots) % Controls.Slots; AudioHub.I.Play(Sfx.MenuMove, 0.35f); }
            else if (dx != 0 && it.Nudge != null) { it.Nudge(dx); AudioHub.I.Play(Sfx.MenuMove, 0.35f); }
            else if (go) Choose(it);
        }

        bool shown;
        Page from;

        void Choose(Item it)
        {
            if (it.Off) return;
            if (it.Go != null) { AudioHub.I.Play(Sfx.Select, 0.4f); it.Go(); }
            else if (it.Nudge != null) { it.Nudge(1); AudioHub.I.Play(Sfx.MenuMove, 0.35f); }
        }

        void Step(int by, bool sound, bool stay = false)
        {
            int n = items.Count;
            if (n == 0) return;
            int s = stay ? sel - by : sel;
            for (int i = 0; i < n; i++)
            {
                s = (s + by + n) % n;
                if (!items[s].Off) break;
            }
            if (items[s].Off) return;
            if (s != sel && sound) AudioHub.I.Play(Sfx.MenuMove, 0.3f);
            sel = s;
        }

        void TurnAct(int by)
        {
            int at = Save.Pages.FindIndex(p => p.Act == act), to = Mathf.Clamp(at + by, 0, Save.Pages.Count - 1);
            if (to == at) return;
            act = Save.Pages[to].Act;
            AudioHub.I.Play(Sfx.MenuMove, 0.35f);
            Turn(page, 0);
        }

        // ---------------------------------------------------------------- what each page offers

        Item Add(string label, Action go, string value = null, bool off = false)
        {
            var it = new Item { Label = label, Go = go, Value = value, Off = off };
            items.Add(it);
            return it;
        }

        void Slider(string label, Func<float> get, Action<float> set, float max = 1f)
        {
            void Put(float v) { set(Mathf.Clamp(Mathf.Round(v * 20f) / 20f, 0f, 1f) * max); AudioHub.I.SetVolumes(); }
            float now = get() / max;
            items.Add(new Item { Label = label, Fill = now, Value = Mathf.RoundToInt(now * 100f).ToString(), Nudge = d => Put(get() / max + d * 0.05f), Set = Put });
        }

        void Switch(string label, bool on, Action<bool> set) => items.Add(new Item { Label = label, Value = on ? "On" : "Off", Nudge = _ => set(!on) });

        void Fill()
        {
            items.Clear();
            Game g = Game.I;
            switch (page)
            {
                case Page.Main:
                    if (Save.CanContinue) Add("Continue", () => g.StartCampaign(Save.Furthest));
                    Add("New game", () => Open(Page.NewGame, FirstEmpty()));
                    Add("Load", () => Open(Page.Load, Save.Slot), null, !AnySave());
                    Add("Campaigns", () => Open(Page.Campaigns, Mathf.Max(0, Save.Pages.FindIndex(p => p.Act == Save.Sectors[Save.Furthest].Act))));
                    Add("Level select", () => OpenLevels(Save.Sectors[Save.Furthest].Act));
                    Add("Route", () => OpenRoute(Save.Sectors[Save.Furthest].Act));
                    Add("Options", () => Open(Page.Options)).Gap = 14f;
                    Add("Credits", () => Open(Page.Credits));
                    if (!Application.isMobilePlatform) Add("Quit", Application.Quit);
                    break;

                case Page.NewGame:
                case Page.Load:
                    for (int i = 0; i < Save.Slots; i++)
                    {
                        int n = i;
                        Save.Summary s = Save.Peek(i);
                        if (page == Page.Load) Add("Save " + (i + 1), () => { Save.Use(n); g.StartCampaign(Save.Furthest); }, s == null ? "Empty" : "Stage " + (s.Reached + 1), s == null);
                        else Add("Save " + (i + 1), () => { if (Save.Peek(n) == null) StartNew(n); else { target = n; Open(Page.Confirm, 1); } }, s == null ? "Empty" : "Stage " + (s.Reached + 1));
                    }
                    break;

                case Page.Confirm:
                    Add("Start again", () => StartNew(target));
                    Add("Keep it", Back);
                    break;

                case Page.Campaigns:
                    foreach (Save.Page p in Save.Pages)
                    {
                        int to = p.Act;
                        bool any = p.Sectors.Exists(s => Levels.Built(s.Index)), all = p.Sectors.TrueForAll(s => Save.Cleared(s.Index));
                        Item it = Add(Tidy(p.Title), () => OpenLevels(to), Roman(p.Act), !any);
                        it.Title = Titled(p.Title);
                        it.Own = true;
                        it.Done = all;
                    }
                    break;

                case Page.Levels:
                    foreach (Save.Sector s in PageOf(act).Sectors)
                    {
                        int at = s.Index;
                        Item it = Add(Tidy(s.Name), () => g.StartCampaign(at), (at + 1).ToString(), !Levels.Built(at));
                        it.Title = Titled(s.Name);
                        it.Done = Save.Cleared(at);
                    }
                    break;

                case Page.Options:
                    TuningData d = Tuning.D;
                    Slider("Master", () => d.loudness, v => d.loudness = v);
                    Slider("Sound effects", () => d.soundEffects, v => d.soundEffects = v);
                    Slider("Music", () => d.songs, v => d.songs = v);
                    Slider("Voice", () => d.speech, v => d.speech = v);
                    Slider("Screen shake", () => d.shakeScale, v => d.shakeScale = v, 2f);
                    items[items.Count - 1].Gap = 14f;
                    Add("Display", () => Open(Page.Display)).Gap = 14f;
                    Add("Graphics", () => Open(Page.Graphics));
                    Add("Controls", () => Open(Page.Controls));
                    items.Add(new Item { Label = "Language", Value = Words.Choice, Own = true, Nudge = Words.Nudge });
                    Add("Restore defaults", () => { Tuning.ResetDefaults(); Quality.Settle(); AudioHub.I.SetVolumes(); });
                    Add("Back", Back);
                    break;

                case Page.Display:
                    TuningData v0 = Tuning.D;
                    if (!Application.isMobilePlatform)
                    {
                        items.Add(new Item { Label = "Resolution", Value = Screen.width + " x " + Screen.height, Nudge = Quality.NudgeSize });
                        Switch("Full screen", Screen.fullScreen, Tuning.FullScreen);
                        Switch("VSync", v0.vsync, v => { v0.vsync = v; Tuning.ApplyVSync(); });
                    }
                    items.Add(new Item { Label = "Frame rate", Value = v0.frameRate > 0 ? v0.frameRate.ToString() : "Frame rate|Screen", Nudge = Quality.NudgeRate });
                    Switch("Hold frame rate", v0.autoQuality, v => v0.autoQuality = v);
                    Switch("Show FPS", v0.showFps, v => v0.showFps = v);
                    Add("Back", Back).Gap = 14f;
                    break;

                case Page.Graphics:
                    TuningData q = Tuning.D;
                    items.Add(new Item { Label = "Quality", Value = Quality.ProfileName, Nudge = Quality.NudgeProfile });
                    // Any one of them moved by hand makes the profile the player's own.
                    void Part(string label, Func<float> get, Action<float> set) => Slider(label, get, v => { q.profile = Quality.Custom; set(v); });
                    // The left column, then the right.
                    Part("Sharpness", () => q.renderScale, v => q.renderScale = Mathf.Max(0.5f, v));
                    Part("Smooth edges", () => q.smoothEdges, v => q.smoothEdges = v);
                    Part("Texture detail", () => q.textures, v => q.textures = v);
                    Part("View distance", () => q.viewDistance, v => q.viewDistance = v);
                    Part("Props", () => q.props, v => q.props = v);
                    Part("Water", () => q.water, v => q.water = v);
                    Part("Clouds", () => q.clouds, v => q.clouds = v);
                    Part("Shadows", () => q.shadows, v => q.shadows = v);
                    Part("Shaded corners", () => q.depth, v => q.depth = v);
                    Part("Moving lights", () => q.lights, v => q.lights = v);
                    Part("Light shafts", () => q.rays, v => q.rays = v);
                    Part("Dust and mist", () => q.air, v => q.air = v);
                    Part("Glow", () => q.bloom, v => q.bloom = v);
                    Part("Motion blur", () => q.motionBlur, v => q.motionBlur = v);
                    Switch("Weathering", q.weathering, v => { q.profile = Quality.Custom; q.weathering = v; });
                    Add("Back", Back).Gap = 10f;
                    break;

                case Page.Credits:
                    if (Songbook.Songs.Any()) Add("Music", () => Open(Page.MusicCredits));
                    Add("Back", Back);
                    break;

                case Page.Controls:
                case Page.MenuKeys:
                    FillControls();
                    break;

                case Page.MusicCredits:
                    Add("Back", Back);
                    break;

                case Page.Pause:
                    Add("Resume", () => g.SetPaused(false));
                    Add("Restart stage", () => g.StartCampaign(g.LevelIndex));
                    Add("Route", () => OpenRoute(Save.Sectors[g.LevelIndex].Act));
                    Add("Options", () => Open(Page.Options));
                    Add("Quit to menu", g.ToTitle);
                    break;

                case Page.End:
                    if (g.State == Game.Mode.GameOver) Add("Try again", () => g.StartCampaign(g.LevelIndex));
                    Add("Main menu", g.ToTitle);
                    break;

                default: FillVoyage(g); break;
            }
        }

        static Save.Page PageOf(int act) => Save.Pages.Find(p => p.Act == act) ?? Save.Pages[0];
        static bool AnySave() { for (int i = 0; i < Save.Slots; i++) if (Save.Peek(i) != null) return true; return false; }
        static int FirstEmpty() { for (int i = 0; i < Save.Slots; i++) if (Save.Peek(i) == null) return i; return 0; }

        void StartNew(int slot) { Save.Begin(slot); Game.I.StartCampaign(0); }

        void OpenLevels(int to)
        {
            act = to;
            int at = PageOf(to).Sectors.FindIndex(s => s.Index == Save.Furthest);
            Open(Page.Levels, Mathf.Max(0, at));
        }

        static string Roman(int n) => new[] { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" }[Mathf.Clamp(n, 0, 10)];

        static readonly Dictionary<string, string> tidied = new Dictionary<string, string>();
        /// <summary>A name out of the script, in the player's language and out of its capitals.</summary>
        static string Titled(string s) => Words.Title(s) ?? Tidy(s);

        /// <summary>The script's capitals as a title: THE GLASS FRONT, The Glass Front.</summary>
        static string Tidy(string s)
        {
            if (tidied.TryGetValue(s, out string t)) return t;
            char[] c = s.ToLowerInvariant().ToCharArray();
            for (int i = 0; i < c.Length; i++) if (i == 0 || c[i - 1] == ' ' || c[i - 1] == '-') c[i] = char.ToUpperInvariant(c[i]);
            return tidied[s] = new string(c);
        }

        // ---------------------------------------------------------------- drawing

        void OnGUI()
        {
            if (!Showing || !shown) return;
            Ui.Begin(-5);
            Game g = Game.I;
            GUI.enabled = !TunerOverlay.Visible;
            float w = Ui.Width, h = Ui.Height, m = Mathf.Clamp(w * 0.075f, 28f, 104f);
            float t = Mathf.Clamp01((Time.unscaledTime - opened) * 6f);
            bool title = g.State == Game.Mode.Title;

            // The tunnel goes on behind; dark gathers where the words are.
            Rect all = Ui.Whole;
            Ui.Fill(all, new Color(0.008f, 0.012f, 0.022f, title ? (page == Page.Main ? 0.12f : 0.55f) : g.Docked && page != Page.Route ? 0.04f : 0.6f));
            Ui.Shade(new Rect(all.x, all.y, w * 0.72f - all.x, all.height), new Color(0.008f, 0.012f, 0.022f, 0.9f));

            float listW = Mathf.Min(page == Page.Options || page == Page.Display || page == Page.Graphics ? 460f : page == Page.Campaigns || page == Page.Levels || page == Page.Fit || page == Page.Strip || page == Page.Ships ? 400f : 340f, w - m * 2f);
            float top;
            if (page == Page.Main)
            {
                Ui.Spaced(m - 3f, 104f, "STAR GYRE", 66, Ui.White, 13f);
                Ui.Fill(new Rect(m, 206f, 44f, 2f), Ui.Accent);
                top = 262f;
            }
            else
            {
                Ui.Spaced(m, 84f, Words.Of(Heading(g)), 34, Ui.White, 5f, 0f, w - m * 2f);
                string sub = Sub(g);
                if (sub != null) Ui.Text(new Rect(m, 134f, w - m * 2f, 26f), sub, 16, Ui.Dim, TextAnchor.UpperLeft, FontStyle.Normal);
                Ui.Fill(new Rect(m, 172f, 44f, 2f), Ui.Accent);
                top = page == Page.Credits && items.Count > 1 ? h - 160f : page == Page.Credits || page == Page.MusicCredits ? h - 118f : Keyed ? 244f : 208f;
            }

            float gaps = 0f;
            foreach (Item it in items) gaps += it.Gap;
            float rowH = Mathf.Min(items.Count > 9 ? 40f : 42f, (h - 70f - top - gaps) / Mathf.Max(1, items.Count)), y = top;
            if (rows.Length != items.Count) rows = new Rect[items.Count];
            Event e = Event.current;
            bool moved = e.type == EventType.Repaint && (e.mousePosition - lastMouse).sqrMagnitude > 0.5f;
            // The Graphics page in two columns, between the profile above and the way back below.
            bool two = page == Page.Graphics;
            int half = (items.Count - 1) / 2;
            float colW = Mathf.Min(460f, (w - m * 2f - 48f) * 0.5f);
            if (Keyed) { listW = Mathf.Min(1040f, w - m * 2f); ControlsHead(m, 206f, listW); }
            if (two) rowH = Mathf.Min(42f, (h - 70f - top - 28f) / (half + 2));
            for (int i = 0; i < items.Count; i++)
            {
                y += items[i].Gap;
                rows[i] = new Rect(m, y, listW, rowH);
                if (two && i > 0)
                {
                    bool back = i == items.Count - 1;
                    int k = back ? half : (i - 1) % half;
                    rows[i] = new Rect(!back && i > half ? m + colW + 48f : m, top + rowH + 14f + k * rowH + (back ? 14f : 0f), colW, rowH);
                }
                if (items[i].Act >= 0) ControlRow(items[i], rows[i], i == sel, t);
                else Row(items[i], rows[i], i == sel, t);
                y += rowH;
                if (items[i].Off || TunerOverlay.Visible) continue;
                if (moved && rows[i].Contains(e.mousePosition) && sel != i) sel = i;
                if (e.type == EventType.MouseDown && e.button == 0 && rows[i].Contains(e.mousePosition)) { Press(i, e.mousePosition); e.Use(); }
                else if (e.type == EventType.MouseDrag && i == sel && items[i].Set != null && rows[i].Contains(e.mousePosition)) { items[i].Set(Along(rows[i], e.mousePosition.x)); e.Use(); }
            }
            if (e.type == EventType.Repaint) lastMouse = e.mousePosition;

            float dx = m + listW + Mathf.Max(48f, w * 0.06f);
            var right = new Rect(dx, 208f, Mathf.Min(500f, w - dx - m), h - 300f);
            if (g.Docked && page != Page.Route) right.width = Mathf.Min(right.width, 340f);      // she lies there to be looked at
            if (!two && right.width > 200f && !Keyed || page == Page.Credits || page == Page.MusicCredits) Detail(g, right, m, w, h);
            Foot(m, w, h);
            GUI.enabled = true;
        }

        void Press(int i, Vector2 at)
        {
            Item it = items[i];
            sel = i;
            if (Controls.Listening) return;
            if (it.Act >= 0) column = ColumnAt(rows[i], at.x);
            if (it.Set != null) { it.Set(Along(rows[i], at.x)); return; }
            queued = () => { if (sel < items.Count) Choose(items[sel]); };
        }

        const float Track = 170f;
        static float Along(Rect r, float x) => (x - (r.xMax - Track - 44f)) / Track;

        static void Row(Item it, Rect r, bool on, float t)
        {
            Color c = it.Off ? Ui.Faint : on ? Ui.White : Ui.Dim;
            c.a *= t;
            float inset = on ? 16f : 0f;
            if (on) Ui.Fill(new Rect(r.x, r.y + 11f, 3f, r.height - 22f), new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, t));
            // The label has what the value, or the slider, leaves it.
            string value = it.Value == null || it.Own ? it.Value : Words.Of(it.Value);
            float taken = it.Fill >= 0f ? Track + 58f : value != null ? Mathf.Min(220f, Ui.WidthOf(value, 16)) + (it.Done ? 62f : 14f) : 0f;
            Ui.Text(new Rect(r.x + inset, r.y, r.width - inset - taken, r.height), it.Title ?? Words.Of(it.Label), 21, c, TextAnchor.MiddleLeft, on ? FontStyle.Bold : FontStyle.Normal);
            Color v = on && !it.Off ? Ui.Accent : it.Off ? Ui.Faint : Ui.Dim;
            v.a *= t;
            if (it.Fill >= 0f)
            {
                Ui.Bar(new Rect(r.xMax - Track - 44f, r.center.y - 1f, Track, 3f), it.Fill, v);
                Ui.Fill(new Rect(r.xMax - Track - 44f + Track * Mathf.Clamp01(it.Fill) - 2f, r.center.y - 7f, 4f, 15f), v);
            }
            if (value != null) Ui.Text(new Rect(r.xMax - 220f, r.y, 220f, r.height), value, 16, v, TextAnchor.MiddleRight, FontStyle.Normal);
            // Cleared: a small lit mark before the number.
            if (it.Done) Ui.Circle(new Vector2(r.xMax - 48f, r.center.y), 3.5f, new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, t));
        }

        string Heading(Game g)
        {
            switch (page)
            {
                case Page.NewGame: return "NEW GAME";
                case Page.Load: return "LOAD";
                case Page.Confirm: return "SAVE " + (target + 1);
                case Page.Campaigns: return "CAMPAIGNS";
                case Page.Levels: return PageOf(act).Title;
                case Page.Options: return "OPTIONS";
                case Page.Display: return "DISPLAY";
                case Page.Graphics: return "GRAPHICS";
                case Page.Controls: return "CONTROLS";
                case Page.MenuKeys: return "MENU CONTROLS";
                case Page.Credits: return "CREDITS";
                case Page.MusicCredits: return "MUSIC";
                case Page.Pause: return "PAUSED";
                case Page.End: return g.State == Game.Mode.Victory ? "THE THREAD IS TIED" : "SHIP LOST";
                case Page.Dock: return "ISOBEL";
                case Page.Fit: return "FIT";
                case Page.Strip: return "STRIP";
                case Page.Ships: return "SHIPS";
                case Page.Route: return "ROUTE";
                default: return "";
            }
        }

        string Sub(Game g)
        {
            switch (page)
            {
                case Page.NewGame: return Words.Of("Choose where to keep it.");
                case Page.Load: return Words.Of("Go on from the furthest stage reached.");
                case Page.Confirm: return Words.Of("Starting again erases the progress in this save.");
                case Page.Levels: return Words.Of("Campaign {0}", Roman(act)) + "   " + Words.Of(PageOf(act).Region);
                case Page.Pause: return g.Level != null ? Words.Of("Stage {0}", g.LevelIndex + 1) + "   " + Titled(g.Level.Name) : null;
                case Page.End: return Words.Of("Score {0}", Hud.Num(g.Score)) + "     " + Words.Of("Best {0}", Hud.Num(g.HiScore));
                default: return SubVoyage(g);
            }
        }

        void Detail(Game g, Rect r, float m, float w, float h)
        {
            switch (page)
            {
                case Page.Main:
                    if (sel < items.Count && items[sel].Label == "Continue")
                    {
                        int to = Save.Furthest;
                        Ui.Text(new Rect(m, h - 96f, 500f, 24f), Words.Of("Stage {0}", to + 1) + "   " + Titled(Save.Sectors[to].Name), 15, Ui.Dim, TextAnchor.UpperLeft, FontStyle.Normal);
                    }
                    break;

                case Page.NewGame:
                case Page.Load:
                {
                    Save.Summary s = sel < Save.Slots ? Save.Peek(sel) : null;
                    if (s == null) break;
                    float y = r.y + 4f;
                    Head(r, ref y, Titled(Save.Sectors[s.Reached].Name));
                    Fact(r, ref y, "Next stage", (s.Reached + 1).ToString());
                    Fact(r, ref y, "Stages cleared", s.Cleared.ToString());
                    Fact(r, ref y, "Total score", Hud.Num(s.Score));
                    if (s.Played != null) Fact(r, ref y, "Last played", Words.Date(s.Played.Value));
                    break;
                }

                case Page.Campaigns:
                {
                    if (sel >= Save.Pages.Count) break;
                    Save.Page p = Save.Pages[sel];
                    Campaign.Act a = Campaign.ActOf(p.Act);
                    int done = 0, built = 0;
                    foreach (Save.Sector s in p.Sectors) { if (Save.Cleared(s.Index)) done++; if (Levels.Built(s.Index)) built++; }
                    float y = r.y + 4f;
                    Head(r, ref y, Words.Of(p.Region));
                    if (a != null) Para(r, ref y, Words.Line(a.summary));
                    y += 10f;
                    Ui.Bar(new Rect(r.x, y, r.width, 3f), built > 0 ? done / (float)built : 0f, Ui.Accent);
                    y += 16f;
                    Ui.Text(new Rect(r.x, y, r.width, 22f), Words.Of("{0} of {1} stages cleared", done, built), 14, Ui.Dim, TextAnchor.UpperLeft, FontStyle.Normal);
                    break;
                }

                case Page.Levels:
                {
                    var on = PageOf(act).Sectors;
                    if (sel >= on.Count) break;
                    Save.Sector s = on[sel];
                    Campaign.Stage st = Campaign.StageAt(s.Stage);
                    float y = r.y + 4f;
                    Head(r, ref y, Words.Of("Stage {0}", s.Index + 1));
                    if (st != null)
                    {
                        Para(r, ref y, Words.Line(st.place));
                        y += 10f;
                        if (st.boss != null) Fact(r, ref y, "Boss", Titled(st.boss.name));
                    }
                    int best = Save.Best(s.Index);
                    Fact(r, ref y, "Best score", best > 0 ? Hud.Num(best) : Words.Of("None yet"));
                    break;
                }

                case Page.MusicCredits:
                {
                    // Every piece with its maker and licence, as the licences ask; one that plays in several places is named once.
                    var all = Songbook.Songs.GroupBy(s => s.title + s.artist).Select(s => s.First()).OrderBy(s => s.artist).ThenBy(s => s.title).ToList();
                    int columns = w > 1000f ? 2 : 1, rows = Mathf.CeilToInt(all.Count / (float)columns);
                    float line = Mathf.Min(24f, (h - 340f) / Mathf.Max(1, rows)), across = (w - m * 2f) / columns;
                    Ui.Text(new Rect(m, 178f, w - m * 2f, 28f), Words.Of("Shortened and levelled for the game") + "     CC-BY: creativecommons.org/licenses/by/4.0,  /by/3.0     CC0: creativecommons.org/publicdomain/zero/1.0", 14, Ui.Dim, TextAnchor.MiddleLeft);
                    for (int i = 0; i < all.Count; i++)
                        Ui.Text(new Rect(m + i / rows * across, 214f + i % rows * line, across - 14f, line), all[i].title + "  -  " + all[i].artist + "  -  " + all[i].licence, Mathf.Clamp((int)(line * 0.62f), 9, 15), Ui.White, TextAnchor.MiddleLeft);
                    break;
                }

                case Page.Credits:
                {
                    // Everything in the build that somebody made, and what it was made with (RSG-T341).
                    string[,] c = {
                        { "Design and direction", "MindAttic" },
                        { "Story, code and translations", "MindAttic, with Claude by Anthropic" },
                        { "Ships, ship parts and insects", "Ultimate Spaceships Creator by Ebal Studios" },
                        { "Space station parts", "Space Stations Creator by Ebal Studios" },
                        { "Worlds, creatures and effects", "Made for this game, in code" },
                        { "Rocks, wreckage and props", "Generated for this game with Meshy, finished in Blender" },
                        { "Enemy sprites and surfaces", "Drawn for this game with Python, NumPy and Pillow" },
                        { "Character portraits", "Made with Midjourney" },
                        { "Sound effects", "Recordings by forty-one makers, from the Sonniss GDC Game Audio Bundles" },
                        { "Music", "Eleven composers, each named under Music" },
                        { "Voices", "Made with ElevenLabs" },
                        { "Ocean waves", "FFT-Ocean by Ivan Pensionerov, MIT licence" },
                        { "Fluid", "StableFluids by Keijiro Takahashi, Unlicense" },
                        { "Typeface", "Rajdhani by Indian Type Foundry, SIL Open Font License" },
                        { "Korean typeface", "IBM Plex Sans KR by IBM, SIL Open Font License" },
                        { "Engine", "Unity, with its Universal Render Pipeline" },
                        { "Input and fast code", "Unity Input System, Burst and Collections" },
                        { "Audio tools", "FFmpeg" },
                        { "Development tools", "Claude Code, Python, .NET and Git" } };
                    int n = c.GetLength(0), columns = w > 1000f ? 2 : 1, high = Mathf.CeilToInt(n / (float)columns);
                    float across = (w - m * 2f) / columns, step = Mathf.Min(38f, (h - 176f - 200f) / high), name = Mathf.Min(214f, across * 0.4f);      // clear of the buttons below
                    int size = Mathf.Clamp((int)(step * 0.45f), 10, 14);
                    for (int i = 0; i < n; i++)
                    {
                        float x = m + i / high * across, y = 200f + i % high * step;
                        Ui.Text(new Rect(x, y, name, step), Words.Of(c[i, 0]), size - 1, Ui.Dim, TextAnchor.MiddleLeft, FontStyle.Normal);
                        Ui.Text(new Rect(x + name + 10f, y, across - name - 28f, step), Words.Of(c[i, 1]), size, Ui.White, TextAnchor.MiddleLeft);
                    }
                    break;
                }

                default: DetailVoyage(g, r, m, w, h); break;
            }
        }

        static void Head(Rect r, ref float y, string text)
        {
            Ui.Text(new Rect(r.x, y, r.width, 40f), text, 28, Ui.White, TextAnchor.UpperLeft, FontStyle.Normal);
            y += 50f;
        }

        static void Para(Rect r, ref float y, string text)
        {
            float tall = Ui.TextHeight(text, 17, r.width);
            Ui.Text(new Rect(r.x, y, r.width, tall + 8f), text, 17, Ui.Dim, TextAnchor.UpperLeft, FontStyle.Normal);
            y += tall + 14f;
        }

        static void Fact(Rect r, ref float y, string name, string value)
        {
            name = Words.Of(name);
            float left = Mathf.Min(Ui.WidthOf(name, 16) + 2f, r.width * 0.5f);
            Ui.Text(new Rect(r.x, y, left, 34f), name, 16, Ui.Dim, TextAnchor.MiddleLeft, FontStyle.Normal);
            Ui.Text(new Rect(r.x + left + 12f, y, r.width - left - 12f, 34f), value, 16, Ui.White, TextAnchor.MiddleRight);
            y += 36f;
            Ui.Fill(new Rect(r.x, y - 1f, r.width, 1f), Ui.Line);
        }

        void Foot(float m, float w, float h)
        {
            var at = new Rect(m, h - 56f, w - m * 2f, 22f);
            if (GameInput.I.TouchUi)
            {
                // No Esc on a phone: the way back is on the screen.
                if (back.Count > 0 && page != Page.Options && page != Page.Display && page != Page.Graphics && !Keyed && page != Page.Credits && page != Page.MusicCredits && page != Page.Confirm && Ui.Button(new Rect(w - m - 120f, h - 74f, 120f, 46f), Words.Of("Back"), 18)) queued = Back;
                return;
            }
            const string gap = "      ";
            string Key(Controls.Act a) => Controls.NameOf(a);
            string updown = Key(Controls.Act.Up) + " / " + Key(Controls.Act.Down) + "  ", sides = Key(Controls.Act.Less) + " / " + Key(Controls.Act.More) + "  ";
            string hint = updown + Words.Of("choose");
            if (page == Page.Options || page == Page.Display || page == Page.Graphics) hint += gap + sides + Words.Of("change");
            else
            {
                hint += gap + Key(Controls.Act.Accept) + "  " + Words.Of(Keyed ? "change" : "select");
                if (page == Page.Levels) hint += gap + sides + Words.Of("campaign");
            }
            if (back.Count > 0 || page == Page.Pause) hint += gap + Key(Controls.Act.Back) + "  " + Words.Of("back");
            Ui.Text(page == Page.Main ? new Rect(at.x, at.y, at.width - 200f, at.height) : at, hint, 13, Ui.Faint, TextAnchor.UpperLeft, FontStyle.Normal);
            if (page == Page.Main) Ui.Text(at, Words.Of("Best {0}", Hud.Num(Game.I.HiScore)), 13, Ui.Faint, TextAnchor.UpperRight, FontStyle.Normal);
        }
    }
}
