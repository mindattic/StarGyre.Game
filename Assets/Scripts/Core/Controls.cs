using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace StarGyre
{
    /// <summary>
    /// What each key, button and stick does (RSG-T339), all of it the player's to change: every action has two places on the keyboard and mouse
    /// and two on a controller. Flying and the menus are two sets of their own, so one key may do a thing in each; within a set a key does one
    /// thing. No action can be left with nothing on either device, so nobody can shut themselves out.
    /// </summary>
    public static class Controls
    {
        public enum Act { Left, Right, Fire, Roll, Coin, Pause, Up, Down, Less, More, Accept, Back, Prior, Next }
        public const int Slots = 4, Flying = (int)Act.Up;      // slots 0 and 1 are the keyboard's and mouse's, 2 and 3 a controller's
        static readonly int Count = Enum.GetValues(typeof(Act)).Length;

        static readonly string[] Defaults =
        {
            "a,leftArrow,leftStick/left,dpad/left", "d,rightArrow,leftStick/right,dpad/right", "enter,numpadEnter,rightTrigger,",
            "space,,leftTrigger,", "q,,buttonNorth,", "escape,,start,",
            "upArrow,w,dpad/up,leftStick/up", "downArrow,s,dpad/down,leftStick/down", "leftArrow,a,dpad/left,leftStick/left", "rightArrow,d,dpad/right,leftStick/right",
            "enter,space,buttonSouth,", "escape,backspace,buttonEast,", "pageUp,,leftShoulder,", "pageDown,,rightShoulder,"
        };

        static readonly string[] PadParts =
        {
            "buttonSouth", "buttonEast", "buttonWest", "buttonNorth", "leftShoulder", "rightShoulder", "leftTrigger", "rightTrigger", "start", "select",
            "leftStickPress", "rightStickPress", "dpad/up", "dpad/down", "dpad/left", "dpad/right", "leftStick/up", "leftStick/down", "leftStick/left",
            "leftStick/right", "rightStick/up", "rightStick/down", "rightStick/left", "rightStick/right"
        };
        static readonly string[] MouseParts = { "leftButton", "rightButton", "middleButton", "forwardButton", "backButton" };
        const string Mouse_ = "mouse/";

        static string[,] on;
        static readonly float[] value = new float[Count];
        static readonly bool[] down = new bool[Count], pressed = new bool[Count];
        /// <summary>The last thing touched was a controller: what the game calls its buttons follows it.</summary>
        public static bool PadLast { get; private set; }

        // ---------------------------------------------------------------- reading

        /// <summary>How far it is pushed, 0 to 1.</summary>
        public static float Value(Act a) => value[(int)a];
        public static bool Held(Act a) => value[(int)a] > 0.35f;
        public static bool Pressed(Act a) => pressed[(int)a];

        static readonly Dictionary<string, ButtonControl> found = new Dictionary<string, ButtonControl>();
        static InputDevice board, pad, mouse;

        /// <summary>Once a frame, before anything asks.</summary>
        internal static void Tick()
        {
            if (on == null) Load();
            if (board != Keyboard.current || pad != Gamepad.current || mouse != Mouse.current)
            {
                board = Keyboard.current; pad = Gamepad.current; mouse = Mouse.current;
                found.Clear();
            }
            if (Listening) Hear();
            for (int a = 0; a < Count; a++)
            {
                float v = 0f;
                for (int s = 0; s < Slots; s++)
                {
                    float at = Read(on[a, s], s >= 2);
                    if (at > 0.5f) PadLast = s >= 2;
                    v = Mathf.Max(v, at);
                }
                bool was = down[a];
                // Let go of well below where it was taken, so that a trigger held half way is one press.
                down[a] = v > (was ? 0.3f : 0.5f);
                pressed[a] = down[a] && !was && !Listening && !settled;
                value[a] = Listening || settled ? 0f : v;
            }
            settled = false;
        }

        static ButtonControl Find(string part, bool ofPad)
        {
            if (string.IsNullOrEmpty(part)) return null;
            string key = ofPad ? "pad/" + part : part;
            if (found.TryGetValue(key, out ButtonControl c)) return c;
            InputDevice d = ofPad ? pad : part.StartsWith(Mouse_) ? mouse : board;
            if (d == null) return null;
            return found[key] = d.TryGetChildControl<ButtonControl>(part.StartsWith(Mouse_) ? part.Substring(Mouse_.Length) : part);
        }

        static float Read(string part, bool ofPad)
        {
            ButtonControl c = Find(part, ofPad);
            if (c == null) return 0f;
            float v = c.ReadValue();
            return v < 0.18f ? 0f : v;
        }

        /// <summary>Has the player given this key or button something to do?</summary>
        internal static bool Taken(string part)
        {
            if (on == null) Load();
            foreach (string s in on) if (s == part) return true;
            return false;
        }

        // ---------------------------------------------------------------- choosing

        public static bool Listening { get; private set; }
        public static Act Asked { get; private set; }
        public static int AskedSlot { get; private set; }
        /// <summary>Seconds left to press something.</summary>
        public static float Left { get; private set; }
        /// <summary>Why the last choice wasn't taken, in English; null when it was.</summary>
        public static string Refused { get; private set; }
        static bool clear, settled;

        public static void Listen(Act a, int slot)
        {
            Asked = a; AskedSlot = slot;
            Left = 6f;
            Refused = null;
            Listening = true;
            clear = false;
        }

        static void Hear()
        {
            Left -= Time.unscaledDeltaTime;
            string got = null;
            bool any = false, stop = Left <= 0f;
            void Try(string part, bool ofPad)
            {
                if (Read(part, ofPad) <= (clear ? 0.6f : 0.3f)) return;
                any = true;
                got ??= part;
            }
            if (AskedSlot >= 2) foreach (string p in PadParts) Try(p, true);
            else
            {
                if (Keyboard.current != null) foreach (KeyControl k in Keyboard.current.allKeys) if (k != null) Try(k.name, false);
                foreach (string m in MouseParts) Try(Mouse_ + m, false);
            }
            // Asked for a controller's button, Esc is still the way out; asked for a key, Esc is a key like any other and time is.
            if (AskedSlot >= 2 && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) stop = true;
            if (!clear) { clear = !any; got = null; }      // whatever chose the row has to be let go of first
            if (got != null) { Put(Asked, AskedSlot, got); stop = true; }
            if (stop) { Listening = false; settled = true; }
        }

        /// <summary>Another action of the same set that has it takes what was here in exchange, so that nothing is lost by it.</summary>
        static void Put(Act a, int slot, string part)
        {
            int from = (int)a < Flying ? 0 : Flying, to = (int)a < Flying ? Flying : Count;
            string old = on[(int)a, slot];
            for (int b = from; b < to; b++)
                for (int s = slot / 2 * 2; s < slot / 2 * 2 + 2; s++)
                {
                    if (on[b, s] != part || b == (int)a && s == slot) continue;
                    if (b != (int)a && old == "" && on[b, s ^ 1] == "") { Refused = "It is the only one for {0}: give that another first"; RefusedFor = (Act)b; return; }
                    on[b, s] = old;
                }
            on[(int)a, slot] = part;
            Keep();
        }
        public static Act RefusedFor { get; private set; }

        public static void Restore()
        {
            Refused = null;
            Tuning.D.controls = "";
            Tuning.Save();
            Load();
        }

        static void Keep()
        {
            var rows = new string[Count];
            for (int a = 0; a < Count; a++) rows[a] = (Act)a + "=" + string.Join(",", on[a, 0], on[a, 1], on[a, 2], on[a, 3]);
            Tuning.D.controls = string.Join(";", rows);
            Tuning.Save();
        }

        static void Load()
        {
            on = new string[Count, Slots];
            void Row(int a, string row) { string[] p = row.Split(','); for (int s = 0; s < Slots; s++) on[a, s] = s < p.Length ? p[s] : ""; }
            for (int a = 0; a < Count; a++) Row(a, Defaults[a]);
            foreach (string row in (Tuning.D.controls ?? "").Split(';'))
            {
                string[] two = row.Split('=');
                if (two.Length == 2 && Enum.TryParse(two[0], out Act a)) Row((int)a, two[1]);
            }
        }

        // ---------------------------------------------------------------- what they are called

        /// <summary>What is written on it, on this keyboard or this controller.</summary>
        public static string NameOf(Act a, int slot)
        {
            if (on == null) Load();
            return Called(on[(int)a, slot], slot >= 2);
        }

        /// <summary>The one to name in a line of text: of the device last touched.</summary>
        public static string NameOf(Act a)
        {
            int s = PadLast ? 2 : 0;
            string first = NameOf(a, s);
            return first != "" ? first : NameOf(a, s + 1);
        }

        static string Called(string part, bool ofPad)
        {
            if (string.IsNullOrEmpty(part)) return "";
            switch (part)
            {
                case "enter": return Words.Of("Enter");
                case "space": return Words.Of("Space");
                case "escape": return "Esc";
                case "leftArrow": return Words.Of("Left arrow");
                case "rightArrow": return Words.Of("Right arrow");
                case "upArrow": return Words.Of("Up arrow");
                case "downArrow": return Words.Of("Down arrow");
                case Mouse_ + "leftButton": return Words.Of("Left mouse button");
                case Mouse_ + "rightButton": return Words.Of("Right mouse button");
                case Mouse_ + "middleButton": return Words.Of("Middle mouse button");
                case Mouse_ + "forwardButton": return Words.Of("Mouse forward");
                case Mouse_ + "backButton": return Words.Of("Mouse back");
            }
            int cut = part.IndexOf('/');
            if (ofPad && cut > 0)
            {
                string side = part.Substring(0, cut) == "dpad" ? "D-pad {0}" : part.StartsWith("left") ? "Left stick {0}" : "Right stick {0}", way = part.Substring(cut + 1);
                return Words.Of(side, Words.Of(way));
            }
            ButtonControl c = Find(part, ofPad);
            if (c != null && !string.IsNullOrEmpty(ofPad ? c.shortDisplayName ?? c.displayName : c.displayName)) return ofPad ? c.shortDisplayName ?? c.displayName : c.displayName;
            switch (part)
            {
                case "buttonSouth": return "A";
                case "buttonEast": return "B";
                case "buttonWest": return "X";
                case "buttonNorth": return "Y";
                case "leftShoulder": return "LB";
                case "rightShoulder": return "RB";
                case "leftTrigger": return "LT";
                case "rightTrigger": return "RT";
                case "leftStickPress": return "L3";
                case "rightStickPress": return "R3";
                default: return char.ToUpperInvariant(part[0]) + part.Substring(1);
            }
        }

        /// <summary>A line of text with {fire}, {roll} and {coin} in it, as they are bound; on a phone, as the glass takes them.</summary>
        public static string Told(string line)
        {
            if (line == null || line.IndexOf('{') < 0) return line;
            bool touch = GameInput.I != null && GameInput.I.TouchUi;
            return line.Replace("{roll}", touch ? Words.Of("Swipe across") : NameOf(Act.Roll)).Replace("{fire}", NameOf(Act.Fire)).Replace("{coin}", NameOf(Act.Coin));
        }
    }
}
