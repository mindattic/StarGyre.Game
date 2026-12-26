using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Every number that shapes the feel, kept out of code so it can be dialled live on a phone through the
    /// tuner overlay (RSG-T10) and saved between runs. Defaults are the starting point for the feel check.
    /// </summary>
    [Serializable]
    public sealed class TuningData
    {
        // Orbit (RSG-T7, RSG-T8)
        public float orbitSpeed = 4.6f;          // rad/s at full key/stick input
        public float orbitAccel = 38f;           // rad/s^2 - how fast the ship reaches orbitSpeed
        public float slideSensitivity = 7.0f;    // radians per full screen width of finger slide
        // Fire (RSG-T11)
        public float fireInterval = 0.11f;       // seconds between shots while fire is held
        public float shotSpeed = 95f;
        // Barrel roll (RSG-T9)
        public float rollDuration = 0.6f;        // long enough to see the ship roll (RSG-T87)
        public float rollCooldown = 2.2f;        // the recharge bar's time from empty to full
        public float rollGrace = 0.15f;          // after landing, shots still miss for this long
        // Phone flick (RSG-T10)
        public float flickThreshold = 1.15f;     // g of sudden acceleration (gravity removed)
        public float flickCooldown = 0.45f;
        public int flickAxis = 0;                // 0 any direction, 1 screen plane (x/y), 2 depth (z)
        public float flickGravityTime = 0.22f;   // seconds the gravity estimate takes to settle
        public bool flickEnabled = true;
        // Juice (RSG-T12)
        public float shakeScale = 1f;
        public bool hitStop = true;
        // Options (RSG-T182)
        public float loudness = 1f, soundEffects = 1f, songs = 1f, speech = 1f;      // 0 to 1 (RSG-T328): new names, so that everybody starts at full
        public int language = Words.Auto;        // or English, Spanish, French, Korean (RSG-T318)
        public string controls = "";             // what the player has moved to another key or button (RSG-T339); empty is as it comes
        public bool vsync = true;                // frames wait for the screen, so nothing tears (RSG-T176)
        // Graphics (RSG-T292), 0 to 1 where nothing else is said
        public int frameRate = 0;                // frames a second to hold; 0 is the screen's own
        public bool autoQuality = true;          // draw less while frames come late
        public bool showFps = false;             // frames a second, in the corner
        public int profile = -1;                 // -1 found by itself, 0 to 3 low to ultra, 4 the player's own
        public float shadows = 0.75f, depth = 0.8f, lights = 1f, motionBlur = 0f, textures = 0.8f, smoothEdges = 0.5f;
        /// <summary>Things show their age: rust, cracks, moss (RSG-T299).</summary>
        public bool weathering = true;
        public float props = 0.7f, air = 1f, rays = 1f, clouds = 1f, water = 1f, bloom = 1f, renderScale = 1f, viewDistance = 1f;
        public bool orbitRing = false;           // the full line of the orbit; off, the afterburn suggests it (RSG-T93)
    }

    public static class Tuning
    {
        const string Key = "stargyre.tuning.v2";
        static TuningData data;

        public static TuningData D
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            data = new TuningData();
            string json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { JsonUtility.FromJsonOverwrite(json, data); }
                catch (Exception e) { Debug.LogWarning("[StarGyre] tuning reset: " + e.Message); data = new TuningData(); }
            }
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }

        public static void ResetDefaults()
        {
            data = new TuningData { language = D.language, controls = D.controls };     // not everybody could read, or steer, their way back
            Save();
            ApplyVSync();
        }

        /// <summary>Full screen at the desktop's own size, or a window two thirds of it (RSG-T182). Phones have no choice.</summary>
        public static void FullScreen(bool full)
        {
            if (Application.isMobilePlatform || Application.isEditor) return;
            Resolution r = Screen.currentResolution;
            if (full) Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(r.width * 2 / 3, r.height * 2 / 3, FullScreenMode.Windowed);
        }

        /// <summary>With vsync the screen sets the pace; without it (and on phones, which ignore the setting) 60 a second.</summary>
        public static void ApplyVSync()
        {
            float screen = Mathf.Max(30f, (float)Screen.currentResolution.refreshRateRatio.value);
            // A lower rate than the screen's is every second, third or fourth of its beats, so nothing judders (RSG-T292).
            QualitySettings.vSyncCount = !D.vsync ? 0 : D.frameRate > 0 ? Mathf.Clamp(Mathf.RoundToInt(screen / D.frameRate), 1, 4) : 1;
            Application.targetFrameRate = D.frameRate > 0 ? D.frameRate : 60;
        }
    }
}
