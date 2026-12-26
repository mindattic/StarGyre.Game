using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The radio (RSG-T105): the campaign script's lines, spoken in flight by a small panel with a portrait, a name and
    /// typed text. It watches the game for its cues (sector start, hazard, ring, mid, boss, half health, boss down, a
    /// ship lost) rather than being told, says one line at a time, and drops whatever is no longer about what is
    /// happening. It never pauses play, and sits in the corner between the ship's orbit and the lives.
    /// </summary>
    public sealed class Radio : MonoBehaviour
    {
        public static Radio I { get; private set; }

        /// <summary>Whose lines are being spoken: the stage the sector being flown is in the script.</summary>
        static Campaign.Stage StageOf(Game g) => Campaign.StageAt(g.LevelIndex + 1);

        sealed class Said
        {
            public string Cue, Text, English;
            public Campaign.Speaker Who;
            public float From, Until;       // it may start no sooner, and is stale after
            public bool Urgent;
            public AudioClip Voice;         // null where nobody has recorded it: then it is typed to blips
            /// <summary>The words keep up with the voice, and are all there a little before it ends.</summary>
            public float Pace => Voice != null ? Mathf.Max(18f, Text.Length / Mathf.Max(0.6f, Voice.length * 0.9f)) : LettersPerSecond * Words.Pace;
            public float TypeTime => Voice != null ? Mathf.Max(Voice.length, Text.Length / Pace) : Text.Length / Pace;
            public float Length => Voice != null ? TypeTime + (Urgent ? 0.35f : 0.7f) : TypeTime + (1.3f + Text.Length * 0.022f / Words.Pace) * (Urgent ? 0.6f : 1f);
        }

        const float LettersPerSecond = 44f, Gap = 0.25f, Fade = 0.15f;

        readonly List<Said> queue = new List<Said>();
        readonly HashSet<string> done = new HashSet<string>();
        Said now;
        float clock, age, length;           // clock stands still while paused, like everything else
        int typed;
        LevelDef level;
        Campaign.Stage stage;
        bool wasAlive, hurtDue;

        bool Quiet => now == null && queue.Count == 0;

        void Awake()
        {
            I = this;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            blip = MakeBlip();
            // What the speakers say goes through the ship's radio: no bottom, no top, a little hard at the edges (RSG-T324).
            var set = new GameObject("Radio Voice");
            set.transform.SetParent(transform, false);
            mouth = set.AddComponent<AudioSource>();
            mouth.playOnAwake = false;
            set.AddComponent<AudioHighPassFilter>().cutoffFrequency = 260f;
            set.AddComponent<AudioLowPassFilter>().cutoffFrequency = 5200f;
            set.AddComponent<AudioDistortionFilter>().distortionLevel = 0.12f;
        }

        /// <summary>Stop talking and forget what was coming: a death, a skip, the title.</summary>
        public void Clear()
        {
            queue.Clear();
            now = null;
            if (mouth != null) mouth.Stop();
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.State == Game.Mode.Title || g.State == Game.Mode.GameOver) { Clear(); level = null; return; }
            if (g.Paused != held) { held = g.Paused; if (held) mouth.Pause(); else mouth.UnPause(); }
            if (g.Paused) return;
            clock += Time.deltaTime;
            Watch(g);
            Speak(Time.deltaTime);
        }

        // ---------------------------------------------------------------- cues

        void Watch(Game g)
        {
            if (g.Level != level)
            {
                level = g.Level;
                stage = StageOf(g);
                done.Clear();
                hurtDue = false;
                wasAlive = g.Player.Alive;
                // Where one sector runs into the next, the last one's closing words are still worth hearing.
                queue.RemoveAll(s => s.Cue != "bossDown");
                spoken.Clear();
                if (stage != null) foreach (Campaign.Line l in stage.lines) { Portrait.Of(Campaign.SpeakerOf(l.speaker)); Fetch(l); }   // loaded now, not mid-fight
                Cue("start", 1.2f, 16f);
            }
            if (stage == null) return;

            bool alive = g.Player.Alive;
            if (wasAlive && !alive) { Clear(); hurtDue = g.Lives > 0 && g.Lives <= 2 && !done.Contains("hurt"); }
            wasAlive = alive;
            if (!alive) return;
            if (hurtDue) { hurtDue = false; Cue("hurt", 0.3f, 4f); }

            Boss b = g.Boss;
            if (b != null)
            {
                if (b.State == Boss.St.Dying) { if (!done.Contains("bossDown")) { Supersede(); Cue("bossDown", 1f, 12f); } }
                else if (!done.Contains("boss")) { Supersede(); Cue("boss", 0.9f, 7f); }
                else if (b.State == Boss.St.Fight && b.Health01 < 0.5f && !done.Contains("bossHalf")) { Supersede(); Cue("bossHalf", 0f, 6f); }
                return;
            }
            if (g.InBonus || done.Contains("boss")) return;

            // A named hazard is what its line is about; loose rocks only stand in for one once the sector is under way.
            bool ring = false, hazard = false;
            foreach (Hazard h in g.HazardsView)
            {
                if (h == null || h.Dead || h is PowerUp || h is Outcrop || h.Thrown) continue;
                if (h is LifeRing) ring = true;
                else if (!(h is Asteroid || h is Crystal) || g.Progress01 > 0.3f) hazard = true;
            }
            if (ring && !done.Contains("ring") && Has("ring"))
            {
                Supersede();
                Cue("ring", 0f, 3f, true);
            }
            if (!Quiet) return;     // these two can wait for a lull
            if (hazard && !done.Contains("hazard")) Cue("hazard", 0f, 4f);
            else if (g.Progress01 > 0.45f && !done.Contains("mid")) Cue("mid", 0.5f, 6f);
        }

        /// <summary>Say what this stage has for a cue the radio can't see coming (RSG-T193).</summary>
        public void Say(string cue) { Supersede(); Cue(cue, 0.2f, 8f); }
        public bool Speaking => !Quiet;

        bool Has(string cue) => System.Array.Exists(stage.lines, l => l.cue == cue);

        /// <summary>The moment has moved on: nothing still waiting is said, and the line being said doesn't linger.</summary>
        void Supersede()
        {
            queue.Clear();
            if (now != null) length = Mathf.Min(length, Mathf.Max(age, now.TypeTime) + 0.5f);
        }

        /// <summary>Queue every line the stage has for this cue, once a sector, to start within the given seconds.</summary>
        void Cue(string cue, float delay, float life, bool urgent = false)
        {
            done.Add(cue);
            if (stage == null) return;
            float at = clock + delay;
            foreach (Campaign.Line l in stage.lines)
            {
                if (l.cue != cue || string.IsNullOrEmpty(l.text) || !Route.Holds(l.when)) continue;
                Campaign.Speaker who = Campaign.SpeakerOf(l.speaker);
                if (who == null) continue;
                var s = new Said { Cue = cue, Text = Words.Line(l.text), English = l.text, Who = who, Voice = VoiceOf(l), From = clock + delay, Until = at + life, Urgent = urgent };
                at += s.Length + Gap;       // the later lines of an exchange wait their turn before they are stale
                queue.Add(s);
            }
        }

        void Speak(float dt)
        {
            if (now != null)
            {
                age += dt;
                int was = typed;
                typed = Mathf.Min(now.Text.Length, Mathf.FloorToInt(age * now.Pace));
                // A blip about every third letter, none on spaces.
                if (now.Voice == null && typed / 3 != was / 3 && typed > 0 && char.IsLetterOrDigit(now.Text[typed - 1])) Blip(now.Who.id);
                mouth.volume = Mathf.Clamp01((length - age) / 0.2f) * Tuning.D.speech;       // cut off when the moment moves on, but never with a click
                AudioHub.I.Under = Mathf.MoveTowards(Mathf.Clamp01(age * 4f), 0f, Mathf.Clamp01(1f - (length - age) * 2f)) * (now.Voice != null ? Mathf.Clamp01(Tuning.D.speech * 2f) : 0f);
                if (age < length + Gap) return;
                now = null;
                mouth.Stop();
            }
            AudioHub.I.Under = 0f;
            queue.RemoveAll(s => clock > s.Until);
            if (queue.Count == 0 || clock < queue[0].From) return;
            now = queue[0];
            queue.RemoveAt(0);
            age = 0f;
            typed = 0;
            length = now.Length;
            if (now.Voice != null) { mouth.clip = now.Voice; mouth.volume = Tuning.D.speech; mouth.Play(); }
            height = 0f;
            Atmosphere.Swell(now.Cue);      // RSG-T291
            if (SelfTest.Active) Debug.Log($"[StarGyre] radio {now.Cue}: {now.Who.name}: {now.English}");
        }

        // ---------------------------------------------------------------- voices

        AudioSource voice, mouth;
        AudioClip blip;
        bool held;

        // The recorded lines (RSG-T324): Resources/Voices, each named for who says it and what (tools/voices.py makes them).
        readonly Dictionary<Campaign.Line, ResourceRequest> spoken = new Dictionary<Campaign.Line, ResourceRequest>();
        static System.Security.Cryptography.MD5 md5;

        void Fetch(Campaign.Line l)
        {
            if (string.IsNullOrEmpty(l.text)) return;
            md5 ??= System.Security.Cryptography.MD5.Create();
            byte[] h = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(l.speaker + "|" + l.text));
            spoken[l] = Resources.LoadAsync<AudioClip>("Voices/" + System.BitConverter.ToString(h, 0, 6).Replace("-", "").ToLowerInvariant());
        }

        AudioClip VoiceOf(Campaign.Line l) => spoken.TryGetValue(l, out ResourceRequest r) ? r.asset as AudioClip : null;

        static float PitchOf(string id)
        {
            switch (id)
            {
                case "tolly": return 1.12f;
                case "wick": return 1.3f;
                case "ide": return 1.08f;
                case "lullaby": return 1f;
                case "bight": return 0.92f;
                case "lull": return 0.82f;
                case "roon": return 0.76f;
                case "voice": return 0.7f;
                case "jory": return 0.68f;
                case "krill": return 0.6f;
                case "osk": return 0.52f;
                case "works": return 0.4f;
                default: return 1f;
            }
        }

        void Blip(string id)
        {
            // Machines speak on one note; people waver.
            voice.pitch = PitchOf(id) * (id == "works" ? 1f : Random.Range(0.94f, 1.07f));
            voice.PlayOneShot(blip, 0.3f * Tuning.D.speech);
        }

        static AudioClip MakeBlip()
        {
            const int rate = 22050;
            var d = new float[(int)(rate * 0.05f)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)d.Length, ph = i * 520f / rate * Tunnel.TwoPi;
                d[i] = (Mathf.Sin(ph) + 0.25f * Mathf.Sin(ph * 2f)) * Mathf.Sin(Mathf.PI * Mathf.Sqrt(t)) * 0.45f;   // eased both ends: no click
            }
            AudioClip c = AudioClip.Create("radio", d.Length, 1, rate, false);
            c.SetData(d, 0);
            return c;
        }

        // ---------------------------------------------------------------- the panel

        const float Top = 84f, Face = 84f, Pad = 10f, Right = 32f;
        const int TextSize = 15;
        float height, heightAt;
        int size;
        string laid;                        // the words with their lines turned, as many letters as there were (RSG-T318)

        void OnGUI()
        {
            if (now == null || Event.current.type != EventType.Repaint || Game.I.Docked) return;
            float alpha = Mathf.Clamp01(Mathf.Min(age, length - age) / Fade);
            if (alpha <= 0f) return;
            Ui.Begin(1);        // behind the HUD, its banners and the pause screen

            // As wide as there is room for between the ship's orbit and the edge, at the panel's lowest line.
            float w = Ui.Width, orbit = 350f * Ui.Whole.height / Ui.RefHeight, low = Mathf.Min(orbit, Ui.Height * 0.5f - (Top + 124f));
            float clear = w * 0.5f + Mathf.Sqrt(Mathf.Max(0f, orbit * orbit - low * low));
            float pw = Mathf.Clamp(w - Right - clear, Mathf.Min(260f, w - Right * 2f), 420f);
            float tw = pw - Face - Pad * 3f;
            if (height <= 0f || heightAt != tw)
            {
                heightAt = tw;
                // Six lines or so at most: a longer translation in a narrow panel is set smaller.
                for (size = TextSize; ; size--)
                {
                    laid = Ui.Folded(now.Text, size, tw);
                    height = Ui.TextHeight(laid, size, tw);
                    if (height <= 118f || size <= 11) break;
                }
            }
            float ph = Mathf.Max(Face, 21f + height) + Pad * 2f;
            var panel = new Rect(w - Right - pw, Top, pw, ph);
            Color tint = now.Who.Color;
            Color A(Color c, float a) => new Color(c.r, c.g, c.b, a * alpha);

            Ui.Fill(panel, A(new Color(0.015f, 0.022f, 0.035f), 0.74f));

            var face = new Rect(panel.x + Pad, panel.y + Pad, Face, Face);
            Portrait.Draw(face, now.Who, alpha);
            Ui.Fill(new Rect(face.x, face.yMax - 2f, Face, 2f), A(tint, 0.9f));
            // Their voice, as a few bars in the corner of the picture while they speak.
            if (typed < now.Text.Length)
                for (int i = 0; i < 4; i++)
                {
                    float bar = 3f + 11f * Mathf.PerlinNoise(age * 9f, i * 3.7f);
                    Ui.Fill(new Rect(face.x + 6f + i * 4f, face.yMax - 7f - bar, 2f, bar), A(tint, 0.95f));
                }
            // The picture tears for a moment as the signal comes in.
            if (age < 0.3f)
                for (int i = 0; i < 4; i++)
                    Ui.Fill(new Rect(face.x, face.y + Mathf.Repeat(i * 0.29f + age * 3f, 1f) * (Face - 5f), Face, 5f), A(tint, 0.6f));
            GUI.color = Color.white;

            float x = face.xMax + Pad;
            Ui.Text(new Rect(x, panel.y + Pad - 5f, tw, 24f), Words.Of(now.Who.name), 13, A(tint, 1f), TextAnchor.UpperLeft);
            // The words still to come are laid out unseen, so none jumps to the next line as it is typed.
            string text = typed >= laid.Length ? laid : laid.Substring(0, typed) + "<color=#00000000>" + laid.Substring(typed) + "</color>";
            Ui.Text(new Rect(x, panel.y + Pad + 16f, tw, height + 6f), text, size, A(Color.white, 0.95f), TextAnchor.UpperLeft, FontStyle.Normal);
        }

        // ---------------------------------------------------------------- portraits

        /// <summary>Every speaker's picture (RSG-T183), Resources/Portraits/{id}; a plain tile in their colour without one.</summary>
        public static class Portrait
        {
            static readonly Dictionary<string, Texture2D> loaded = new Dictionary<string, Texture2D>();

            public static Texture2D Of(Campaign.Speaker who)
            {
                if (who == null) return null;
                if (!loaded.TryGetValue(who.id, out Texture2D t)) loaded[who.id] = t = Resources.Load<Texture2D>("Portraits/" + who.id);
                return t;
            }

            public static void Draw(Rect r, Campaign.Speaker who, float alpha)
            {
                Texture2D t = Of(who);
                Color old = GUI.color;
                if (t == null) Ui.Fill(r, new Color(who.Color.r * 0.3f, who.Color.g * 0.3f, who.Color.b * 0.3f, alpha));
                else { GUI.color = new Color(1f, 1f, 1f, alpha); GUI.DrawTexture(r, t, ScaleMode.ScaleAndCrop); }
                GUI.color = old;
            }
        }
    }
}
