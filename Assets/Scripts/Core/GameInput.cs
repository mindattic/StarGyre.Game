using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using ITouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace StarGyre
{
    /// <summary>
    /// One input layer for every medium (RSG-T8). Each frame it folds phone, controller and keyboard into the
    /// same few signals the game reads:
    ///   rotate  - hold the left or right half of the phone screen, or what Controls has for it (RSG-T339)
    ///   fire    - on a phone it is automatic whenever something to shoot is on screen
    ///   roll    - on a phone, a swipe toward the far side of the ring
    ///   coin    - insert a quarter for an extra ship (RSG-T82)
    /// "Right" means counter-clockwise everywhere, which is screen-right while the ship sits at the bottom.
    /// The phone scheme (RSG-T53, the owner's call) replaced the slide, fire button, roll button and flick.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameInput : MonoBehaviour
    {
        public static GameInput I { get; private set; }

        public float RotateAxis { get; private set; }     // -1..1 from keys and sticks
        public float SlideRadians { get; private set; }   // direct angle change from a finger this frame
        public bool FireHeld { get; private set; }
        public bool RollPressed { get; private set; }
        /// <summary>A touch began or the mouse clicked anywhere (menus use their own buttons for these).</summary>
        public bool TapPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool TunerTogglePressed { get; private set; }
        public bool DevSkipPressed { get; private set; }
        public bool CoinPressed { get; private set; }
        public bool TouchUi { get; private set; }
        public bool FlickedThisFrame { get; private set; }
        public string LastRollSource { get; private set; } = "";

        public readonly FlickDetector Flick = new FlickDetector();

        /// <summary>Screen-space (IMGUI, top-left origin) centre and radius of the on-screen buttons.</summary>
        public Vector2 FireCentre { get; private set; }
        public Vector2 RollCentre { get; private set; }
        public float ButtonRadius { get; private set; }
        public bool FireTouched { get; private set; }

        /// <summary>When true (menus, overlays) touches don't drive the ship.</summary>
        public bool UiCapturesTouch { get; set; }

        // One finger on the glass (RSG-T53): it holds a half of the screen until it moves far and fast enough
        // to be a swipe, and a swipe is spent once it has asked for its roll.
        sealed class Finger { public Vector2 Start, Now; public float Began; public bool Swiped; }
        readonly System.Collections.Generic.Dictionary<int, Finger> fingers = new System.Collections.Generic.Dictionary<int, Finger>();
        readonly System.Collections.Generic.List<int> gone = new System.Collections.Generic.List<int>();
        const float SwipeWindow = 0.35f;    // seconds a swipe may take
        const float SwipeDistance = 0.07f;  // of the screen's short side
        const float SwipeAim = 0.35f;       // cosine: how squarely it must point across the ring
        int lastTouchCount;

        void Awake()
        {
            I = this;
            TouchUi = Application.isMobilePlatform;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            LayoutButtons();

            float axis = 0f;
            bool fire = false, roll = false, pause = false, tuner = false, skip = false, coin = false;
            string rollSource = "";

            Controls.Tick();
            axis = Controls.Value(Controls.Act.Right) - Controls.Value(Controls.Act.Left);
            fire = Controls.Held(Controls.Act.Fire);
            if (Controls.Pressed(Controls.Act.Roll)) { roll = true; rollSource = "Button"; }
            pause = Controls.Pressed(Controls.Act.Pause);
            coin = Controls.Pressed(Controls.Act.Coin);
            // The tester's own, unless the player has given them something to do.
            Keyboard kb = Keyboard.current;
            if (kb != null && !Controls.Listening)
            {
                tuner = kb.f1Key.wasPressedThisFrame && !Controls.Taken("f1");
                skip = kb.f2Key.wasPressedThisFrame && !Controls.Taken("f2");
            }
            Gamepad pad = Gamepad.current;
            if (pad != null && !Controls.Listening && pad.selectButton.wasPressedThisFrame && !Controls.Taken("select")) tuner = true;

            bool tap = false;
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) tap = true;

            float slide = 0f;
            bool fireTouch = false;
            Touchscreen ts = Touchscreen.current;
            int activeTouches = 0;
            if (ts != null)
            {
                float shortSide = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height));
                float holdAxis = 0f;
                gone.Clear();
                foreach (int id in fingers.Keys) gone.Add(id);
                foreach (TouchControl t in ts.touches)
                {
                    ITouchPhase phase = t.phase.ReadValue();
                    if (phase == ITouchPhase.None) continue;
                    bool ended = phase == ITouchPhase.Ended || phase == ITouchPhase.Canceled;
                    int id = t.touchId.ReadValue();
                    Vector2 p = t.position.ReadValue();
                    if (!ended) activeTouches++;
                    if (phase == ITouchPhase.Began)
                    {
                        TouchUi = true;
                        tap = true;
                        fingers[id] = new Finger { Start = p, Now = p, Began = Time.unscaledTime };
                    }
                    if (!fingers.TryGetValue(id, out Finger f)) continue;
                    if (ended) continue;   // left in gone, so it is dropped below
                    gone.Remove(id);
                    f.Now = p;
                    if (UiCapturesTouch) continue;

                    Vector2 moved = f.Now - f.Start;
                    float age = Time.unscaledTime - f.Began;
                    if (!f.Swiped && age <= SwipeWindow && moved.magnitude >= SwipeDistance * shortSide)
                    {
                        // A swipe rolls only if it heads across the ring: away from where the ship sits.
                        f.Swiped = true;
                        Game g = Game.I;
                        float shipAngle = g != null && g.Player != null ? g.Player.Angle : -Mathf.PI * 0.5f;
                        Vector2 across = -new Vector2(Mathf.Cos(shipAngle), Mathf.Sin(shipAngle));
                        if (Vector2.Dot(moved.normalized, across) >= SwipeAim) { roll = true; rollSource = "Swipe"; }
                    }
                    // A finger that may still become a swipe (moving fast, early) or already was one doesn't steer.
                    bool steering = !f.Swiped && (age > SwipeWindow || moved.magnitude < SwipeDistance * shortSide * 0.5f);
                    if (steering) holdAxis += p.x < Screen.width * 0.5f ? -1f : 1f;
                }
                foreach (int id in gone) fingers.Remove(id);
                axis += Mathf.Clamp(holdAxis, -1f, 1f);
                if (activeTouches >= 3 && lastTouchCount < 3) tuner = true;

                // On a phone the gun is automatic: it fires whenever there is something on screen to shoot.
                if (TouchUi && !UiCapturesTouch && TargetOnScreen()) fireTouch = true;
            }
            lastTouchCount = activeTouches;
            if (UiCapturesTouch) fingers.Clear();

            // The flick is still measured for the tuner's graph, but it no longer rolls (RSG-T53).
            FlickedThisFrame = Flick.Tick(dt);

            if (SelfTest.Active && Game.I != null && Game.I.State == Game.Mode.Playing)
            {
                SelfTest.Drive(out float autoAxis, out bool autoFire, out bool autoRoll);
                axis = autoAxis;
                fire |= autoFire;
                if (autoRoll) { roll = true; rollSource = "Autopilot"; }
                if (SelfTest.TourSkip()) skip = true;
            }

            RotateAxis = Mathf.Clamp(axis, -1f, 1f);
            SlideRadians = slide;
            FireTouched = fireTouch;
            FireHeld = fire || fireTouch;
            RollPressed = roll;
            if (roll) LastRollSource = rollSource;
            TapPressed = tap;
            PausePressed = pause && (!SelfTest.Active || SelfTest.Keyed);      // a key meant for another window doesn't stop a test
            TunerTogglePressed = tuner;
            DevSkipPressed = skip;
            CoinPressed = coin;
        }

        /// <summary>Is any enemy, live boss part or rock in view? What the phone's automatic fire waits for.</summary>
        static bool TargetOnScreen()
        {
            Game g = Game.I;
            if (g == null || g.State != Game.Mode.Playing || g.Paused || Juice.I == null) return false;
            Camera cam = Juice.I.Cam;
            foreach (Enemy e in g.EnemiesView)
                if (e != null && !e.Dead && InView(cam, e.Pos)) return true;
            if (g.Boss != null && g.Boss.State == Boss.St.Fight) return true;
            foreach (Hazard h in g.HazardsView)
                if ((h is Asteroid || h is Crystal || h is PowerUp) && h != null && !h.Dead && InView(cam, h.transform.position)) return true;
            return false;
        }

        static bool InView(Camera cam, Vector3 world)
        {
            Vector3 v = cam.WorldToViewportPoint(world);
            return v.z > 0f && v.x > -0.02f && v.x < 1.02f && v.y > -0.02f && v.y < 1.02f;
        }

        void LayoutButtons()
        {
            float s = Mathf.Min(Screen.width, Screen.height);
            ButtonRadius = s * 0.11f;
            FireCentre = new Vector2(Screen.width - ButtonRadius * 1.45f, Screen.height - ButtonRadius * 1.45f);
            RollCentre = new Vector2(FireCentre.x - ButtonRadius * 1.25f, FireCentre.y - ButtonRadius * 2.05f);
        }
    }
}
