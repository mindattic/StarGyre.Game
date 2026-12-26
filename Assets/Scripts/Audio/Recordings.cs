using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The recorded sounds (RSG-T356), cut by tools/sounds.py out of libraries that may be used in a game but not handed on, so they are not in
    /// the repo: where they are missing the hub plays what it synthesises. An effect has up to three sets of recordings, for calls pitched low,
    /// plain and high, because a big thing breaking is not a small one slowed down.
    /// </summary>
    static class Recordings
    {
        sealed class Set { public readonly List<AudioClip> Takes = new List<AudioClip>(); public int Last = -1; }
        const float Low = 0.75f, High = 1.35f;
        static readonly Dictionary<Sfx, Set[]> all = new Dictionary<Sfx, Set[]>();

        internal static void Load()
        {
            all.Clear();
            foreach (Sfx s in System.Enum.GetValues(typeof(Sfx)))
            {
                var sets = new Set[3];
                for (int b = 0; b < 3; b++)
                    for (int i = 0; i < 6; i++)
                    {
                        var c = Resources.Load<AudioClip>("Sounds/" + s + "-" + "lmh"[b] + i);
                        if (c == null) break;
                        (sets[b] = sets[b] ?? new Set()).Takes.Add(c);
                    }
                if (sets[0] != null || sets[1] != null || sets[2] != null) all[s] = sets;
            }
            Debug.Log("[StarGyre] recorded sounds: " + all.Count + " of " + System.Enum.GetValues(typeof(Sfx)).Length);
        }

        /// <summary>A recording for this call, never the same one twice running if there is another, and the pitch to play it at.</summary>
        internal static bool Of(Sfx s, float asked, out AudioClip clip, out float pitch)
        {
            clip = null; pitch = asked;
            if (!all.TryGetValue(s, out Set[] sets)) return false;
            int band = asked < Low ? 0 : asked > High ? 2 : 1;
            Set set = sets[band];
            if (set != null) pitch = Mathf.Clamp(asked / (band == 0 ? 0.55f : band == 1 ? 1f : 1.6f), 0.75f, 1.3f);
            else
            {
                set = sets[1] ?? sets[0] ?? sets[2];
                pitch = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0.05f, asked)), 0.7f, 1.35f);
            }
            int n = set.Takes.Count, i = Random.Range(0, n);
            if (n > 1 && i == set.Last) i = (i + 1) % n;
            set.Last = i;
            clip = set.Takes[i];
            return true;
        }
    }

    /// <summary>What a place sounds like, under everything else, and the ship's own drive: two recordings going round, passing into the next place's as it comes.</summary>
    public sealed class Air : MonoBehaviour
    {
        const float Loud = 0.55f, Drive = 0.16f, Over = 3.5f;
        static readonly Dictionary<string, string> kinds = new Dictionary<string, string>
        {
            { "Signal", "Space" }, { "Moon", "Space" }, { "Wreck", "Wreck" }, { "Yard", "Wreck" }, { "Mine", "Cave" }, { "Cave", "Cave" }, { "Crystal", "Cave" }, { "Fungus", "Cave" },
            { "Desert", "Desert" }, { "Foundry", "Fire" }, { "Basalt", "Fire" }, { "Trench", "Works" }, { "Dock", "Works" }, { "Works", "Works" }, { "Clock", "Clock" }, { "Lab", "Lab" },
            { "Drowned", "Deep" }, { "Reef", "Deep" }, { "Rig", "Sea" }, { "Gut", "Gut" }, { "Ice", "Ice" }, { "Jungle", "Jungle" }, { "City", "City" }, { "Under", "Under" },
            { "Sump", "Under" }, { "Ruin", "Crypt" }, { "Crypt", "Crypt" }, { "Bones", "Crypt" },
        };

        static string Of(int stage, District here)
        {
            switch (stage)
            {
                case 50: case 88: return "Storm";
                case 26: return "Sea";
                case 52: return "Desert";
                case 91: case 97: case 98: case 99: case 100: return "Dread";
            }
            PropsKind k = here != null ? PropsKind.Of(stage, here) : PropsKind.Of(stage, out _);
            return k != null && kinds.TryGetValue(k.Name, out string air) ? air : "Dream";
        }

        sealed class Deck { public AudioSource A; public string Name = ""; public float Level, To; }
        readonly Deck[] decks = { new Deck(), new Deck() };
        AudioSource drive;
        ResourceRequest coming;
        string wanted = "", loading = "";
        int on;
        float push, lift;

        void Awake()
        {
            foreach (Deck d in decks) d.A = Source();
            drive = Source();
            drive.clip = Resources.Load<AudioClip>("Sounds/Air-Drive");
        }

        AudioSource Source()
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false; a.loop = true; a.priority = 32; a.volume = 0f;
            return a;
        }

        /// <summary>The place it is now; asked every frame. A stage of 0 is nowhere: it dies away.</summary>
        internal void In(int stage, District here) => wanted = stage <= 0 ? "" : Of(stage, here);
        /// <summary>How hard the ship is burning, 0 to 1; below 0, it is not there.</summary>
        internal void Burn(float throttle) => push = throttle;

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f), all = Tuning.D.soundEffects * (Time.timeScale <= 0f ? 0f : 1f);
            if (coming != null && coming.isDone)
            {
                if (loading == wanted && coming.asset is AudioClip c)
                {
                    on = 1 - on;
                    Deck d = decks[on];
                    d.A.clip = c; d.Name = loading; d.Level = 0f;
                    d.A.time = Random.value * c.length * 0.9f;
                    d.A.Play();
                }
                coming = null;
            }
            if (coming == null && wanted != "" && decks[on].Name != wanted && loading != wanted) { loading = wanted; coming = Resources.LoadAsync<AudioClip>("Sounds/Air-" + wanted); }
            if (wanted == "" || decks[on].Name == wanted) { if (coming == null) loading = decks[on].Name; }
            for (int i = 0; i < 2; i++)
            {
                Deck d = decks[i];
                if (d.A.clip == null) continue;
                d.To = i == on && d.Name == wanted ? 1f : 0f;
                d.Level = Mathf.MoveTowards(d.Level, d.To, dt / Over);
                d.A.volume = Loud * all * Mathf.Sin(d.Level * Mathf.PI * 0.5f);
                if (d.Level <= 0f && d.To <= 0f && i != on) { d.A.Stop(); d.A.clip = null; d.Name = ""; }
            }
            if (drive.clip == null) return;
            if (!drive.isPlaying) drive.Play();
            lift = Mathf.Lerp(lift, Mathf.Max(0f, push), 1f - Mathf.Exp(-6f * dt));
            drive.pitch = 0.85f + 0.4f * lift;
            drive.volume = Mathf.MoveTowards(drive.volume, push < 0f ? 0f : Drive * all * (0.6f + 0.7f * lift), dt * 0.6f);
            push = -1f;         // it must be said every frame
        }
    }
}
