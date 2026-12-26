using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    public enum Sfx { Shot, Hit, Boom, BigBoom, Roll, Ping, PowerUp, Warning, PlayerDie, ExtraLife, WallPass, Flick, Select, Coin, MenuMove, Back, Pause, GameOver, Victory,
        // What things are made of, breaking or let loose (RSG-T356); without the recordings each sounds as the nearest of the others.
        Ice, Glass, Rock, Metal, Zap, Steam, Fire, Splash, Thunder }

    /// <summary>
    /// Recorded sounds (<see cref="Recordings"/>) and music (<see cref="Songbook"/>) where there are any. The rest is
    /// generated at start-up (RSG-T30): short effects from oscillators and noise, and one
    /// original synth loop per level from a tiny step sequencer (bass, arpeggio, drums) over its own chords.
    /// </summary>
    public sealed class AudioHub : MonoBehaviour
    {
        public static AudioHub I { get; private set; }
        const int Rate = 22050;

        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        readonly Dictionary<int, AudioClip> music = new Dictionary<int, AudioClip>();
        AudioSource[] voices;
        AudioSource musicSource;
        int next;
        readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();

        void Awake()
        {
            I = this;
            voices = new AudioSource[28];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            score = gameObject.AddComponent<Songbook>();
            Place = gameObject.AddComponent<Air>();
            SetVolumes();
            BuildEffects();
            Recordings.Load();
        }

        /// <summary>The sound of the place itself.</summary>
        internal Air Place { get; private set; }

        public void Play(Sfx s, float volume = 1f, float pitch = 1f)
        {
            if (!clips.TryGetValue(s, out AudioClip c)) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(s, out float t) && now - t < 0.03f) return;   // no stacking within a frame or two
            lastPlayed[s] = now;
            if (Recordings.Of(s, pitch, out AudioClip take, out float at)) { c = take; pitch = at; }
            for (int i = 0; i < voices.Length && voices[next].isPlaying; i++) next = (next + 1) % voices.Length;       // recordings ring on: cut one off only when all are busy
            AudioSource v = voices[next];
            next = (next + 1) % voices.Length;
            v.clip = c;
            v.volume = volume * Tuning.D.soundEffects;
            v.pitch = pitch * Random.Range(0.96f, 1.04f);
            v.Play();
        }

        /// <summary>0..2 level loops, 3 bonus, 4 title. Built on first use.</summary>
        public void PlayMusic(int track)
        {
            if (!music.TryGetValue(track, out AudioClip c))
            {
                Ready(track);
                c = Take(track);
            }
            if (musicSource.clip == c && musicSource.isPlaying) return;
            musicSource.clip = c;
            musicSource.Play();
        }

        public void StopMusic() { musicSource.Stop(); score.Quiet(0.6f); }

        Songbook score;
        /// <summary>The recorded song for this place, or, where there is none, the synthesised one (RSG-T325).</summary>
        public void PlayMusic(string slot, int track, float over = 1.6f)
        {
            if (score.Play(slot, over)) musicSource.Stop();
            else { score.Quiet(over); if (track >= 0) PlayMusic(track); }
        }
        /// <summary>The recorded music dies away; a synthesised song plays on, as it always has.</summary>
        internal void Quiet(float over) => score.Quiet(over);
        /// <summary>Gets a place's music ready; true once it can be played without a wait.</summary>
        internal bool Has(string slot, int track) => score.Ready(slot) || Has(track);
        internal void Ready(string slot, int track) { if (!score.Ready(slot)) Ready(track); }

        // Songs worked out on another thread, ahead of time (RSG-T295): a million samples are a long frame.
        readonly Dictionary<int, System.Threading.Tasks.Task<float[]>> coming = new Dictionary<int, System.Threading.Tasks.Task<float[]>>();

        internal void Ready(int track)
        {
            if (!music.ContainsKey(track) && !coming.ContainsKey(track)) coming[track] = System.Threading.Tasks.Task.Run(() => BuildSong(track));
        }

        internal bool Has(int track)
        {
            if (music.ContainsKey(track)) return true;
            Ready(track);
            if (!coming[track].IsCompleted) return false;
            Take(track);
            return true;
        }

        AudioClip Take(int track)
        {
            AudioClip c = music[track] = Clip("song" + track, coming[track].Result);
            coming.Remove(track);
            return c;
        }

        /// <summary>0 to 1 on top of the options' level: the music sinks between two worlds (RSG-T295).</summary>
        internal float Fade { get => fade; set { if (fade == value) return; fade = value; SetVolumes(); } }
        float fade = 1f;

        public void DuckMusic(bool duck) { ducked = duck; SetVolumes(); }
        bool ducked;

        /// <summary>The music's level from the options (RSG-T182); call it when they change.</summary>
        public void SetVolumes()
        {
            AudioListener.volume = Tuning.D.loudness * hush;
            float v = Tuning.D.songs * fade * (1f - 0.45f * under);
            musicSource.volume = (ducked ? 0.18f : 0.52f) * v;
            score.Volume = (ducked ? 0.26f : 0.8f) * v;
        }

        float hush = 1f;
        /// <summary>All sound on top of the options' level, 0 to 1: a boss can take it away.</summary>
        public float Hush { set { if (hush == value) return; hush = value; AudioListener.volume = Tuning.D.loudness * hush; } }

        float under;
        /// <summary>How far the music makes way for someone speaking, 0 to 1 (RSG-T324).</summary>
        public float Under { set { if (Mathf.Abs(under - value) < 0.004f) return; under = value; SetVolumes(); } }

        // ---------------------------------------------------------------- effects

        static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        static AudioClip Clip(string name, float[] data)
        {
            AudioClip c = AudioClip.Create(name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static float Square(float phase) => (phase % 1f) < 0.5f ? 1f : -1f;
        static float Saw(float phase) => 2f * (phase % 1f) - 1f;
        static float Tri(float phase) { float p = phase % 1f; return 4f * Mathf.Abs(p - 0.5f) - 1f; }

        void BuildEffects()
        {
            var rng = new System.Random(7);
            float Noise() => (float)rng.NextDouble() * 2f - 1f;

            // Shot: a quick falling square chirp.
            float[] b = Buffer(0.09f); float ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                ph += Mathf.Lerp(1500f, 420f, t) / Rate;
                b[i] = Square(ph) * (1f - t) * 0.22f;
            }
            clips[Sfx.Shot] = Clip("shot", b);

            // Hit: a tight metallic tick.
            b = Buffer(0.06f); ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                ph += 2100f / Rate;
                b[i] = (Mathf.Sin(ph * Tunnel.TwoPi) * 0.6f + Noise() * 0.4f) * (1f - t) * (1f - t) * 0.35f;
            }
            clips[Sfx.Hit] = Clip("hit", b);

            // Ping: armour deflect.
            b = Buffer(0.12f); ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                ph += 3200f / Rate;
                b[i] = Tri(ph) * Mathf.Exp(-t * 6f) * 0.18f;
            }
            clips[Sfx.Ping] = Clip("ping", b);

            clips[Sfx.Boom] = Clip("boom", Explosion(0.45f, 110f, rng, 0.55f));
            clips[Sfx.BigBoom] = Clip("bigboom", Explosion(1.4f, 70f, rng, 0.8f));
            clips[Sfx.PlayerDie] = Clip("die", Explosion(1.0f, 180f, rng, 0.7f));

            // Roll: a filtered-noise whoosh that sweeps up then down.
            b = Buffer(0.38f); float lp = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                float cut = Mathf.Lerp(0.04f, 0.5f, Mathf.Sin(t * Mathf.PI));
                lp += (Noise() - lp) * cut;
                b[i] = lp * Mathf.Sin(t * Mathf.PI) * 0.6f;
            }
            clips[Sfx.Roll] = Clip("roll", b);

            // Wall pass: a lower, longer whoosh.
            b = Buffer(0.6f); lp = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                lp += (Noise() - lp) * Mathf.Lerp(0.02f, 0.2f, Mathf.Sin(t * Mathf.PI));
                b[i] = lp * Mathf.Sin(t * Mathf.PI) * 0.7f;
            }
            clips[Sfx.WallPass] = Clip("wallpass", b);

            // Power-up / extra life / select: rising arpeggios.
            clips[Sfx.PowerUp] = Clip("powerup", Arp(new[] { 0, 4, 7, 12, 16, 19, 24 }, 0.055f, 523.25f));
            clips[Sfx.ExtraLife] = Clip("life", Arp(new[] { 0, 7, 12, 7, 12, 19, 24, 24 }, 0.08f, 392f));
            clips[Sfx.Select] = Clip("select", Arp(new[] { 0, 12 }, 0.05f, 660f));
            clips[Sfx.Flick] = Clip("flick", Arp(new[] { 0, 5, 10 }, 0.03f, 880f));
            clips[Sfx.Coin] = Clip("coin", Arp(new[] { 0, 5, 5 }, 0.07f, 987.77f));   // the arcade coin chime (RSG-T82)
            clips[Sfx.MenuMove] = Clip("menumove", Arp(new[] { 0 }, 0.03f, 1320f));
            clips[Sfx.Back] = Clip("back", Arp(new[] { 12, 0 }, 0.05f, 440f));
            clips[Sfx.Pause] = Clip("pause", Arp(new[] { 7, 0, 7, 0 }, 0.05f, 523.25f));
            clips[Sfx.GameOver] = Clip("gameover", Arp(new[] { 12, 7, 3, 0, -5, -12 }, 0.16f, 330f));
            clips[Sfx.Victory] = Clip("victory", Arp(new[] { 0, 4, 7, 12, 7, 12, 16, 19, 24, 24, 24 }, 0.11f, 392f));

            // Warning: two-tone alarm.
            b = Buffer(1.8f); ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float f = ((int)(t / 0.225f) % 2 == 0) ? 440f : 330f;
                ph += f / Rate;
                float env = Mathf.Min(1f, (1.8f - t) * 4f);
                b[i] = Square(ph) * 0.13f * env;
            }
            clips[Sfx.Warning] = Clip("warning", b);

            clips[Sfx.Rock] = clips[Sfx.Metal] = clips[Sfx.Ice] = clips[Sfx.Glass] = clips[Sfx.Fire] = clips[Sfx.Boom];
            clips[Sfx.Thunder] = clips[Sfx.BigBoom];
            clips[Sfx.Splash] = clips[Sfx.Steam] = clips[Sfx.WallPass];
            clips[Sfx.Zap] = clips[Sfx.Hit];
        }

        static float[] Explosion(float seconds, float thump, System.Random rng, float vol)
        {
            float[] b = Buffer(seconds);
            float lp = 0, ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                lp += ((float)rng.NextDouble() * 2f - 1f - lp) * Mathf.Lerp(0.6f, 0.05f, t);
                ph += thump * (1f - t * 0.7f) / Rate;
                float env = Mathf.Exp(-t * 4.5f);
                b[i] = (lp * 0.8f + Mathf.Sin(ph * Tunnel.TwoPi) * 0.6f * Mathf.Exp(-t * 8f)) * env * vol;
            }
            return b;
        }

        static float[] Arp(int[] semis, float step, float root)
        {
            float[] b = Buffer(step * semis.Length + 0.1f);
            float ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                int n = Mathf.Min(semis.Length - 1, (int)(t / step));
                float f = root * Mathf.Pow(2f, semis[n] / 12f);
                ph += f / Rate;
                float local = (t - n * step) / step;
                float env = (1f - Mathf.Clamp01(local) * 0.5f) * Mathf.Clamp01((b.Length / (float)Rate - t) * 10f);
                b[i] = Square(ph) * 0.12f * env;
            }
            return b;
        }

        // ---------------------------------------------------------------- music

        static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

        /// <summary>
        /// One original loop per track: 8 bars of 16th steps. Each chord is a root MIDI note plus a minor or major
        /// triad; the bass pulses the root in 8ths, the arpeggio climbs the chord in 16ths, drums keep a four-on-the-floor.
        /// </summary>
        static float[] BuildSong(int track)
        {
            int[] roots; bool[] minor; float bpm; int arpOct; float arpVol; bool halfTimeDrums = false;
            switch (track)
            {
                case 0: roots = new[] { 45, 41, 48, 43, 45, 41, 43, 44 }; minor = new[] { true, false, false, false, true, false, false, false }; bpm = 126; arpOct = 24; arpVol = 0.10f; break;
                case 1: roots = new[] { 50, 46, 41, 45, 50, 43, 46, 45 }; minor = new[] { true, false, false, false, true, true, false, false }; bpm = 120; arpOct = 19; arpVol = 0.09f; break;
                case 2: roots = new[] { 40, 38, 36, 35, 40, 38, 43, 35 }; minor = new[] { true, false, false, false, true, false, false, false }; bpm = 138; arpOct = 24; arpVol = 0.11f; break;
                case 3: roots = new[] { 48, 43, 45, 41, 48, 43, 41, 43 }; minor = new[] { false, false, true, false, false, false, false, false }; bpm = 132; arpOct = 24; arpVol = 0.09f; break;
                // The frontier's (RSG-T91): a ticking waltz of a loop, a night drive, and the fall.
                case 5: roots = new[] { 43, 43, 39, 41, 43, 46, 41, 38 }; minor = new[] { true, true, false, false, true, false, false, false }; bpm = 112; arpOct = 24; arpVol = 0.11f; break;
                case 6: roots = new[] { 42, 42, 38, 40, 45, 42, 38, 37 }; minor = new[] { true, true, false, false, false, true, false, false }; bpm = 146; arpOct = 12; arpVol = 0.10f; break;
                case 7: roots = new[] { 38, 38, 34, 36, 41, 39, 34, 33 }; minor = new[] { true, true, false, false, false, false, false, false }; bpm = 142; arpOct = 24; arpVol = 0.10f; break;
                default: roots = new[] { 45, 45, 41, 41, 48, 48, 43, 44 }; minor = new[] { true, true, false, false, false, false, false, false }; bpm = 96; arpOct = 24; arpVol = 0.07f; halfTimeDrums = true; break;
            }
            float stepSec = 60f / bpm / 4f;
            int steps = roots.Length * 16;
            int stepLen = Mathf.RoundToInt(stepSec * Rate);
            float[] b = new float[steps * stepLen];
            var rng = new System.Random(100 + track);
            float bassPh = 0, arpPh = 0, bassLp = 0;
            int[] arpShape = { 0, 1, 2, 3, 2, 1, 2, 3 };

            for (int s = 0; s < steps; s++)
            {
                int bar = s / 16, st = s % 16;
                int root = roots[bar];
                int third = minor[bar] ? 3 : 4;
                int[] chord = { 0, third, 7, 12 };
                float bassF = Midi(root - 12);
                int arpNote = root + arpOct - 12 + chord[arpShape[(st + bar) % arpShape.Length]];
                float arpF = Midi(arpNote);
                bool kick = halfTimeDrums ? st % 8 == 0 : st % 4 == 0;
                bool snare = halfTimeDrums ? st == 8 : (st == 4 || st == 12);
                bool hat = st % 2 == 1;
                bool bassOn = st % 2 == 0 || st == 7 || st == 15;

                for (int i = 0; i < stepLen; i++)
                {
                    int idx = s * stepLen + i;
                    float lt = i / (float)Rate;          // seconds since the step began
                    float u = i / (float)stepLen;        // 0..1 through the step
                    float v = 0f;

                    if (bassOn)
                    {
                        bassPh += bassF / Rate;
                        float raw = Saw(bassPh) * 0.7f + Square(bassPh * 0.5f) * 0.3f;
                        bassLp += (raw - bassLp) * 0.18f;
                        v += bassLp * 0.22f * (1f - u * 0.6f);
                    }

                    arpPh += arpF / Rate;
                    v += Square(arpPh) * arpVol * Mathf.Exp(-u * 3f);

                    if (kick)
                    {
                        float kf = Mathf.Lerp(150f, 45f, Mathf.Clamp01(lt / 0.08f));
                        v += Mathf.Sin(lt * kf * Tunnel.TwoPi) * 0.5f * Mathf.Exp(-lt * 18f);
                    }
                    if (snare) v += ((float)rng.NextDouble() * 2f - 1f) * 0.22f * Mathf.Exp(-lt * 22f);
                    if (hat) v += ((float)rng.NextDouble() * 2f - 1f) * 0.06f * Mathf.Exp(-lt * 70f);

                    b[idx] = Mathf.Clamp(v, -1f, 1f);
                }
            }
            return b;
        }
    }
}
