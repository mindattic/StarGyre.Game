using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 92, YESTERDAY'S CANYON: your own ship as it was, forty times the size and in blue armour (RSG-T203). It is the fighter you fly, line
    /// for line, with everything on it that ought to move moving: forward-swept wings that fold in two places, canards, rudders, engines on gimbals; and two shoulder cannons that
    /// stand up on their booms to fire down the lanes you fired from, ten seconds after you did. Only from straight across the ring, just
    /// after it rolls, do the shutters between its fins stand open; and it rolls when you did. A third gone it flies with a second image,
    /// five seconds old; two thirds gone it sheds its armour, sweeps its wings back and brings a third, three seconds behind you.
    /// </summary>
    public sealed class KestrelEarlier : KitBoss
    {
        struct Moment { public float T; public Vector2 P; public bool Fire, Roll; }
        struct Place_ { public float T; public Vector3 At; public Quaternion Turn; }

        sealed class Image { public float Ago, Size; public Vector2 At; public Transform T; public Airframe Frame; }

        static readonly Color Lamp0 = new Color(1f, 0.5f, 0.06f);
        const float Out = 0.52f, Ago = 10f, Window = 2.7f;
        readonly List<Moment> log = new List<Moment>();
        readonly List<Place_> been = new List<Place_>();
        readonly List<Image> images = new List<Image>();
        readonly Queue<Image> waiting = new Queue<Image>();
        readonly Transform[] echoes = new Transform[3];
        Transform ship, backlight;
        Airframe frame;
        Blind blind;
        float clock, lastRoll, rollLeft, big, lift, bank, dive, wasAngle, armUp;
        int phase = 1, side;
        Vector2 at = new Vector2(0f, 1f);
        bool flying = true, wasRolling, told, waving;

        /// <summary>For a moment after it rolls it can't see straight across the ring.</summary>
        sealed class Blind : Lock
        {
            public float Left;
            public override void Tick(float dt, KitBoss boss) => Left -= dt;
            public override bool Open(Part p) => Left > 0f;
            static float Across(KitBoss boss) => Tunnel.Wrap(((KestrelEarlier)boss).BodyAngle + Mathf.PI);
            public override float StandAt(Part p, KitBoss boss, ref bool roll)
            {
                if (Left <= 0f) return float.NaN;
                float to = Across(boss);
                roll = Mathf.Abs(Tunnel.Delta(Game.I.Player.Angle, to)) > 2.1f && Game.I.Player.RollReady01 >= 1f;
                return to;
            }
        }

        protected override float Uptime => 0.08f;
        protected override float Grade => 0.2f;
        protected override float BodyDepth => 1.8f;

        protected override void Build()
        {
            Body.Radius = R * 0.62f;        // reaches past the middle, so it can be shot from across it
            big = R * 0.68f;
            backlight = Around.Backlight(Hull, new Color(0.12f, 0.4f, 1f), 0.3f, R * 3f);
            ship = Joint(Hull, "Kestrel", Vector3.zero);
            ship.localScale = Vector3.one * big;
            frame = new Airframe(Bones, ship, Airframe.Coat.Armour, true);
            // Where it has just been, three times over, thinner each time.
            for (int i = 0; i < echoes.Length; i++)
            {
                echoes[i] = NewNode("Echo");
                LightKestrel.Lines(echoes[i], 0.85f - 0.25f * i, 0.017f - 0.003f * i);
                echoes[i].localScale = Vector3.one * big;
            }
            // Its blind spot: three hot louvres deep in the vent between the fins, in a ring of its own.
            Transform b = NewNode("Blind spot");
            b.localScale = Vector3.one * big;
            for (int i = 0; i < 3; i++) Lamp(b, Foundry.Hull("kestrel louvre", Rib(-0.02f, 0.2f, 0.035f, 0.01f), Rib(0.02f, 0.2f, 0.05f, 0.012f)), P(0f, 0f, 0.1f * (i - 1))).localRotation = Quaternion.Euler(-38f, 0f, 0f);
            Lamp(b, Turned("kestrel vent ring", 12, -0.015f, 0.12f, 0f, 0.15f, 0.015f, 0.12f), P(0f, 0.035f, 0f)).localRotation = Quaternion.Euler(90f, 0f, 0f);
            Core = new Part { Name = "Blind spot", T = b, Hp = 100, Max = 100, Color = Lamp0, Size = 2.2f };
            Ride(Core, frame.Vent);
            Guard(blind = new Blind(), Core);
            // The two images still to come, built now so that nothing stutters when they do.
            MakeImage("Five Seconds Ago", 5f, big * 0.44f, Airframe.Coat.Violet);
            MakeImage("Three Seconds Ago", 3f, big * 0.34f, Airframe.Coat.Ember);
            G.AddHazard(EchoFire.Create(G.HazardRoot, this));
        }

        void MakeImage(string name, float ago, float size, Airframe.Coat coat)
        {
            var i = new Image { Ago = ago, Size = size, T = NewNode(name) };
            i.Frame = new Airframe(Bones, i.T, coat, false) { Burn = 0.8f };
            i.T.localScale = Vector3.one * (size * 0.02f);
            i.T.gameObject.SetActive(false);
            waiting.Enqueue(i);
        }

        // ---------------------------------------------------------------- remembering

        void Remember()
        {
            PlayerShip p = G.Player;
            Vector2 where = p.Alive ? (Vector2)p.Position / Tunnel.RingRadius : log.Count > 0 ? log[log.Count - 1].P : Vector2.down;
            log.Add(new Moment { T = clock, P = where, Fire = p.Alive && !p.Rolling && GameInput.I.FireHeld, Roll = p.Alive && p.Rolling });
            if (log.Count > 2400) log.RemoveRange(0, 600);
        }

        /// <summary>What you were doing then; false when that is before it met you.</summary>
        bool Then(float ago, out Moment m)
        {
            m = default;
            float t = clock - ago;
            if (log.Count == 0 || t < log[0].T) return false;
            int lo = 0, hi = log.Count - 1;
            while (lo < hi) { int mid = (lo + hi + 1) / 2; if (log[mid].T <= t) lo = mid; else hi = mid - 1; }
            m = log[lo];
            return true;
        }

        /// <summary>The guns ask this: did you fire so long ago, and down which lane?</summary>
        internal bool Fired(float ago, out float angle)
        {
            angle = 0f;
            if (State != St.Fight || !flying || !Then(ago, out Moment m) || !m.Fire) return false;
            angle = Mathf.Atan2(m.P.y, m.P.x);
            return true;
        }

        /// <summary>One of its images, the ship itself first: how long ago it is.</summary>
        internal int Images => 1 + images.Count;
        internal float AgoOf(int i) => i == 0 ? Ago : images[i - 1].Ago;
        /// <summary>Its next muzzle, left and right by turns; the cannon kicks.</summary>
        internal Vector3 Shoot(int i, float angle)
        {
            Airframe a = i == 0 ? frame : images[i - 1].Frame;
            side = 1 - side;
            a.Guns[side].Track(Tunnel.Ring(angle));
            a.Guns[side].Fire(i == 0 ? 0.05f : 0.03f);
            return a.Muzzles[side].position;
        }

        void Roll()
        {
            lastRoll = clock;
            rollLeft = Tuning.D.rollDuration;
            blind.Left = Window + rollLeft;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.55f);
        }

        // ---------------------------------------------------------------- the fight

        Vector3 Gun() { side = 1 - side; frame.Guns[side].Fire(0.05f); return frame.Muzzles[side].position; }

        protected override IEnumerator Round()
        {
            if (!told) { told = true; G.ShowBanner("", "It repeats your flight, ten seconds late", 2.4f); }
            int now = Health01 > 0.67f ? 1 : Health01 > 0.34f ? 2 : 3;
            while (phase < now) yield return Change();
            yield return Wait(1.6f);
            lift = 1f;
            yield return AimedBurst(Gun, 2 + phase, 0.17f, 15f);
            yield return Wait(1f);
            Shove();
            yield return Wait(2.2f);
            if (clock - lastRoll > 5f) { Roll(); yield return Wait(Window + 0.4f); }      // you haven't rolled, so it does
            lift = 1f;
            yield return AimedBurst(Gun, 3 + phase, 0.15f, 16f);
            yield return Wait(1f);
            if (clock - lastRoll > 5f) { Roll(); yield return Wait(Window + 0.4f); }
            // Down the middle, the way you do: whoever sits tight is safe.
            flying = false;
            yield return Charge(BodyAngle, 0f, 1.3f, 1f);
            flying = true;
            yield return Wait(0.6f);
        }

        /// <summary>A crown off its engines, open where you are not.</summary>
        void Shove()
        {
            float gap = G.Player.Angle + (Random.value < 0.5f ? 1.3f : -1.3f);
            Wave(LightKestrel.Bright, 0.9f, 0.9f, 0.45f, gap, gap + Mathf.PI);
        }

        /// <summary>It sheds a layer, and another of you comes out of it.</summary>
        IEnumerator Change()
        {
            phase++;
            Warn();
            G.ShowBanner("", phase == 2 ? "Second image: five seconds behind you" : "Third image: three seconds behind you", 1.8f);
            foreach (Transform t in phase == 2 ? frame.Panels : frame.Cowls)
            {
                Effects.I.Sparks(t.position, LightKestrel.Bright, 5);
                Breakup.I.Wreck(t, CentrePos, Vector3.zero, 1.3f, 1.5f, 0.3f, 10);
            }
            AudioHub.I.Play(Sfx.Boom, 0.8f, 1.2f);
            Bones.Jolt(1f);
            Image i = waiting.Dequeue();
            i.At = at;
            i.T.gameObject.SetActive(true);
            Set(i);
            images.Add(i);
            for (float t = 0f; t < 1f; t += Time.deltaTime) { i.T.localScale = Vector3.one * (i.Size * Mathf.Max(0.02f, Tunnel.EaseOut(t))); yield return null; }
            i.T.localScale = Vector3.one * i.Size;
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            Trail();
            PoseFrame(dt);
            if (State == St.Dying) return;
            clock += dt;
            Remember();
            CoreOpen = blind.Open(Core);
            rollLeft -= dt;
            Vector2 to;
            bool rolling = false;
            if (Then(Ago, out Moment m)) { to = m.P; rolling = m.Roll; }
            else to = Circle(clock * 0.8f + 1.4f);       // nothing to repeat yet: it circles
            if (State == St.Fight && flying)
            {
                if (rolling && !wasRolling) Roll();
                wasRolling = rolling;
                at = Vector2.MoveTowards(at, to, dt * 5.5f);
                Place(at);
            }
            // Nose to the middle, as yours is.
            Spin = Tunnel.Wrap(Mathf.LerpAngle(Spin * Mathf.Rad2Deg, BodyAngle * Mathf.Rad2Deg + 90f, 1f - Mathf.Exp(-dt * 12f)) * Mathf.Deg2Rad);
            float r = Mathf.Clamp01(1f - rollLeft / Mathf.Max(0.1f, Tuning.D.rollDuration));
            // Through the middle it comes nose first, with its wings swept, so that it fits inside the ring.
            dive = Mathf.MoveTowards(dive, flying ? 0f : 1f, dt * 1.3f);
            ship.localRotation = Quaternion.Euler(-86f * Tunnel.EaseInOut(dive), 0f, 0f) * Quaternion.Euler(0f, rollLeft > 0f ? 720f * Tunnel.EaseInOut(r) : bank, 0f);
            foreach (Image i in images)
            {
                if (Then(i.Ago, out Moment n)) i.At = Vector2.MoveTowards(i.At, n.P, dt * 5.5f);
                Set(i);
            }
        }

        /// <summary>Flaps, canards, rudders and nozzles all answer the way it is turning; the cannons stand up when there is a shot of yours to repeat.</summary>
        void PoseFrame(float dt)
        {
            bool dying = State != St.Fight && State != St.Intro;
            float rate = dt > 0f ? Mathf.Clamp(Tunnel.Delta(wasAngle, BodyAngle) / dt, -3f, 3f) / 3f : 0f;
            wasAngle = BodyAngle;
            bank = Mathf.Lerp(bank, -24f * rate, 1f - Mathf.Exp(-dt * 5f));
            lift = Mathf.MoveTowards(lift, 0f, dt * 0.35f);
            // It knows what is coming, having been there: the booms start up before the shot is due.
            bool soon = Fired(Ago - 0.55f, out float lane) || Fired(Ago, out lane);
            if (soon) lift = Mathf.Max(lift, 0.6f);
            Vector3 mark = soon ? Tunnel.Ring(lane) : PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 17f;
            frame.Steer = rate;
            frame.Swept = dying ? 0.4f : !flying ? 1f : phase == 3 ? 0.62f : 0f;
            frame.Raised = lift > 0f && !dying;
            frame.Open = CoreOpen || dying;
            frame.Canopy = waving;
            frame.Burn = dying ? 0.35f : !flying ? 1.9f : (phase == 3 ? 1.35f : 0.9f) + 0.5f * Mathf.Abs(rate);
            frame.Pose(FightTime, mark);
            armUp = Mathf.MoveTowards(armUp, waving ? 1f : 0f, dt / 0.8f);
            if (frame.Hand != null) frame.Hand.localRotation = Quaternion.Euler(-70f * Tunnel.EaseInOut(armUp), 0f, 0f);
            foreach (Image i in images)
            {
                bool firing = Fired(i.Ago - 0.4f, out float a) || Fired(i.Ago, out a);
                i.Frame.Raised = firing;
                i.Frame.Steer = rate;
                i.Frame.Pose(FightTime + i.Ago, firing ? Tunnel.Ring(a) : mark);
            }
        }

        void Set(Image i)
        {
            float z = Z - (i.Ago > 4f ? 4f : 6f);
            i.T.position = new Vector3(i.At.x, i.At.y, 0f) * (Tunnel.ConeRadius(z) * 0.86f) + new Vector3(0f, 0f, z);
            i.T.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(i.At.y, i.At.x) * Mathf.Rad2Deg + 90f);
        }

        /// <summary>The images behind it: where it was a moment ago, a little deeper each.</summary>
        void Trail()
        {
            float now = Time.time;
            been.Add(new Place_ { T = now, At = ship.position, Turn = ship.rotation });
            if (been.Count > 400) been.RemoveRange(0, 100);
            for (int i = 0; i < echoes.Length; i++)
            {
                float then = now - 0.13f * (i + 1);
                int k = been.Count - 1;
                while (k > 0 && been[k].T > then) k--;
                echoes[i].position = been[k].At + new Vector3(0f, 0f, 0.7f * (i + 1));
                echoes[i].rotation = been[k].Turn;
            }
        }

        static Vector2 Circle(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        void Place(Vector2 p)
        {
            float far = p.magnitude;
            if (far > 0.08f) BodyAngle = Mathf.Atan2(p.y, p.x);
            BodyOut = Out * Mathf.Min(1f, far);
        }

        /// <summary>It stops and comes level with you, the canopy lifts, and the pilot in it sees you and raises one hand. Then the great
        /// image fails: it bursts, plate by plate, and out of the middle of it the small ship flies on up the lane.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            Core.T.gameObject.SetActive(false);
            foreach (Image i in images)
            {
                Vfx.I.Fireball(i.T.position, 2f, LightKestrel.Bright);
                Breakup.I.Wreck(i.T, i.T.position, Vector3.zero, 1.5f, 1.6f, 0.5f, 40);
                AudioHub.I.Play(Sfx.Boom, 0.8f, 0.8f);
            }
            images.Clear();
            foreach (Transform e in echoes) e.gameObject.SetActive(false);
            float a0 = BodyAngle, o0 = BodyOut, z0 = CurrentZ, spin0 = Spin;
            ship.localRotation = Quaternion.identity;
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 1.1f);
                BodyOut = Mathf.Lerp(o0, 0f, e); BodyAngle = a0;
                CurrentZ = Mathf.Lerp(z0, 12f, e);
                Spin = spin0 + Tunnel.Delta(spin0, 0f) * e;
                yield return null;
            }
            waving = true;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                // Tipped back so that the cockpit, and who is in it, is toward you.
                ship.localRotation = Quaternion.Euler(28f * Tunnel.EaseInOut(t * 1.4f), 0f, 0f);
                yield return null;
            }
            for (float t = 0f, next = 0f; t < 1.3f; t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next = t + Mathf.Lerp(0.24f, 0.08f, t / 1.3f);
                    Vector3 on = ship.TransformPoint(new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1.3f), -0.15f));
                    Vfx.I.Fireball(on, Random.Range(0.8f, 1.6f), LightKestrel.Bright);
                    if (Random.value < 0.5f) Breakup.I.Scatter(ship, CentrePos, Vector3.zero, 1.3f, 1.5f, 0.6f, 6);
                    AudioHub.I.Play(Sfx.Boom, 0.7f, Random.Range(0.8f, 1.3f));
                    Juice.I.Shake(0.2f);
                }
                yield return null;
            }
            Transform small = NewNode("Kestrel, Going On");
            LightKestrel.Build(small, 0.8f, out _, out _);
            small.localScale = Vector3.one * 2.4f;
            small.localRotation = Quaternion.Euler(20f, 0f, 0f);
            Vfx.I.Fireball(CentrePos + Vector3.forward * 4f, 3.6f, LightKestrel.Bright);
            Breakup.I.Wreck(ship, CentrePos, Vector3.zero, 2.2f, 2.2f, 0.55f, 120);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.8f);
            Juice.I.Shake(0.9f);
            Juice.I.Flash(LightKestrel.Bright, 0.45f);
            Juice.I.HitStop(0.1f);
            for (float t = 0f; t < 0.9f; t += Time.deltaTime) yield return null;
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 1.3f);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                float e = t / 2f;
                // Nose down the lane, and gone.
                CurrentZ = 12f + 113f * e * e * e;
                BodyAngle = 1.2f; BodyOut = 0.8f * e;
                small.localRotation = Quaternion.Euler(Mathf.Lerp(20f, 84f, Tunnel.EaseInOut(e * 2.2f)), 0f, 0f);
                yield return null;
            }
            HideAll();
        }
    }

    /// <summary>
    /// The player's fighter built big (RSG-T203): the plan of <see cref="ShipModel"/>, plate for plate, in stock parts and bent plate, with a joint wherever a
    /// real one would have it. It fits a node in that model's own space (nose +y, top toward -z, about three units long); inside it is
    /// built nose +z and top +y like every part.
    /// </summary>
    sealed class Airframe
    {
        public enum Coat { Armour, Violet, Ember }

        // How far out, leading edge, trailing edge, height: the fighter's own plan, in two halves with the fold at 0.72.
        static readonly float[,] Wing = { { 0.2f, 0.42f, -0.78f, 0f }, { 0.62f, 0.3f, -0.52f, 0f }, { 0.72f, 0.35f, -0.405f, 0.005f }, { 1.02f, 0.5f, -0.06f, 0.02f }, { 1.34f, 0.78f, 0.34f, 0.05f } };
        const float Fold = 0.72f, NacelleX = 0.33f, GunX = 0.62f, Tail = -1.24f;

        public readonly Transform Vent, Hand;
        public readonly Skeleton.Turret[] Guns = new Skeleton.Turret[2];
        public readonly Transform[] Muzzles = new Transform[2];
        /// <summary>Armour it can lose: panels first, then the engine cowls.</summary>
        public readonly List<Transform> Panels = new List<Transform>(), Cowls = new List<Transform>();
        /// <summary>What it is doing: how hard it turns (-1 to 1), how far its wings are swept back, whether the cannons are up, the vent open, the canopy lifted.</summary>
        public float Steer, Swept, Burn = 1f;
        public bool Raised, Open, Canopy;

        readonly Skeleton bones;
        readonly Skeleton.Hinge[] roots = new Skeleton.Hinge[2], folds = new Skeleton.Hinge[2], flaps = new Skeleton.Hinge[4], canards = new Skeleton.Hinge[2], rudders = new Skeleton.Hinge[2], pitch = new Skeleton.Hinge[2], yaw = new Skeleton.Hinge[2], booms = new Skeleton.Hinge[2], shutters = new Skeleton.Hinge[2];
        readonly Skeleton.Hinge lid;
        readonly Transform[] fires = new Transform[2];
        readonly Transform on;
        readonly Material plate, trim, stripe, steel, dark;
        readonly bool whole;
        readonly string id;

        /// <summary>whole: with its armour, its cockpit and its lights; the images behind it go without.</summary>
        public Airframe(Skeleton bones, Transform ship, Coat coat, bool whole)
        {
            this.bones = bones; this.whole = whole;
            id = "kestrel ";
            Color c = coat == Coat.Armour ? new Color(0.1f, 0.18f, 0.34f) : coat == Coat.Violet ? new Color(0.15f, 0.08f, 0.32f) : new Color(0.3f, 0.12f, 0.07f);
            Color light = coat == Coat.Armour ? new Color(0.25f, 0.7f, 1f) : coat == Coat.Violet ? new Color(0.6f, 0.3f, 1f) : new Color(1f, 0.45f, 0.15f);
            plate = Skins.Of(Surface.Plate, c, 1.7f, 0.08f, light * 1.4f);
            trim = Skins.Of(Surface.Plate, Color.Lerp(c, new Color(0.34f, 0.37f, 0.42f), 0.65f), 1.3f, 0.04f, light);
            stripe = Look.Lit(light * 0.22f, 0.4f);
            steel = Skins.Of(Surface.Plate, new Color(0.2f, 0.22f, 0.26f), 0.8f, 0.03f);
            dark = Look.Lit(new Color(0.015f, 0.02f, 0.035f));
            on = Joint(ship, "Airframe", Vector3.zero);
            on.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.back);

            BuildBody(light);
            for (int i = 0; i < 2; i++) { BuildWing(i, light); BuildEngine(i, light); BuildTailplane(i); BuildCannon(i, light); }
            Vent = BuildVent();
            if (!whole) return;
            Hand = BuildCockpit(out lid);
        }

        Transform Part(Transform t, string name, Material m, float x, float y, float z, Vector3 at, Vector3 degrees = default, bool flip = false) => Of(name, m).Fill(x, y, z).Mirror(flip).Put(t, at, degrees);

        void BuildBody(Color light)
        {
            Transform b = Joint(on, "Body", Vector3.zero);
            Part(b, "GalacticLeopard_Main_Forepart", plate, 0.44f, 0.27f, 1.95f, P(0f, 0.01f, 0.98f));
            Bit(b, "Shoulders", Foundry.Hull(id + "shoulders", Rib(-1.22f, 0.26f, 0.2f, 0.05f), Rib(-0.9f, 0.5f, 0.3f, 0.08f, 0.01f), Rib(-0.1f, 0.54f, 0.33f, 0.1f, 0.03f), Rib(0.42f, 0.44f, 0.28f, 0.09f, 0.03f), Rib(1.02f, 0.2f, 0.18f, 0.05f, 0.01f)), plate);
            Part(b, "SpaceExcalibur_Something", trim, 0.2f, 0.14f, 0.52f, P(0f, 0.21f, -0.18f), P(0f, 180f, 0f));
            Part(b, "HyperFalcon_Vents", steel, 0.36f, 0.07f, 0.3f, P(0f, 0.19f, -0.1f));
            for (int s = -1; s <= 1; s += 2)
            {
                // Intakes with a dark throat, chines along the nose, a stripe down each side.
                Bit(b, "Intake", Foundry.Hull(id + "intake", Rib(-0.42f, 0.16f, 0.2f, 0.05f), Rib(0.2f, 0.19f, 0.23f, 0.05f), Rib(0.34f, 0.15f, 0.2f, 0.04f)), trim, P(s * 0.29f, 0.01f, 0.28f), P(0f, s * 3f, 0f));
                Bit(b, "Throat", Foundry.Hull(id + "throat", Rib(-0.05f, 0.1f, 0.15f, 0.03f), Rib(0.02f, 0.11f, 0.155f, 0.03f)), dark, P(s * 0.3f, 0.01f, 0.61f));
                Bit(b, "Chine", Foundry.Rod(id + "chine" + s, 6, 0.035f, 0.008f, P(s * 0.2f, 0f, 0.5f), P(s * 0.17f, 0f, 1f), P(s * 0.08f, -0.01f, 1.6f), P(s * 0.015f, -0.02f, 1.94f)), steel);
                Bit(b, "Stripe", Foundry.Rod(id + "stripe" + s, 4, 0.016f, 0.01f, P(s * 0.12f, 0.17f, 0.32f), P(s * 0.105f, 0.13f, 0.9f), P(s * 0.05f, 0.07f, 1.5f)), stripe);
            }
            Bit(b, "Probe", Turned(id + "probe", 6, 1.9f, 0.018f, 2.2f, 0.008f, 2.2f, 0f), steel);
            Kitbash.Join(b);
            if (!whole) return;
            for (int s = -1; s <= 1; s += 2)
            {
                Transform p = Joint(on, "Panel", P(s * 0.17f, 0.17f, 0.28f), P(0f, 0f, s * -30f));
                Part(p, "SpaceExcalibur_Armor_02", trim, 0.05f, 0.2f, 0.62f, Vector3.zero, P(0f, 0f, 90f), s < 0);
                Panels.Add(p);
                Transform n = Joint(on, "Nose Panel", P(s * 0.1f, 0.1f, 1.18f), P(0f, 0f, s * -34f));
                Bit(n, "Plate", Foundry.Hull(id + "nose panel", Rib(-0.3f, 0.15f, 0.03f, 0.01f), Rib(0.1f, 0.12f, 0.03f, 0.01f), Rib(0.34f, 0.05f, 0.025f, 0.008f)), trim);
                Panels.Add(n);
            }
        }

        static Vector3 At(float x, float back, float s)
        {
            int r = 0;
            while (r < Wing.GetLength(0) - 2 && x > Wing[r + 1, 0]) r++;
            float k = Mathf.InverseLerp(Wing[r, 0], Wing[r + 1, 0], x);
            float W(int c) => Mathf.Lerp(Wing[r, c], Wing[r + 1, c], k);
            return P(s * x, W(3), Mathf.Lerp(W(1), W(2), back));
        }

        void BuildWing(int i, Color light)
        {
            float s = i * 2 - 1;
            Vector3 root = P(s * 0.22f, 0f, -0.1f), fold = P(s * Fold, 0.005f, 0f);
            Transform inner = Joint(on, "Wing", root), outer = Joint(inner, "Outer Wing", fold - root);
            for (int h = 0; h < 2; h++)
            {
                Transform t = h == 0 ? inner : outer;
                Vector3 off = h == 0 ? root : fold;
                float x0 = h == 0 ? 0.2f : Fold + 0.012f, x1 = h == 0 ? Fold - 0.012f : 1.34f;
                string key = $"{id}wing {h} {s} ";
                Vector3 W(float u, float v) => At(Mathf.Lerp(x0, x1, u), v, s) - off;
                float Thick(float u, float v) => Mathf.Lerp(h == 0 ? 0.1f : 0.06f, h == 0 ? 0.065f : 0.02f, u) * (0.35f + 0.65f * Mathf.Sin(Mathf.Clamp01(v * 1.2f + 0.12f) * Mathf.PI));
                Bit(t, "Skin", Foundry.Sheet(key + "skin", 6, 6, (u, v) => W(u, v * 0.76f), Thick), plate);
                Bit(t, "Leading edge", Foundry.Rod(key + "lead", 7, h == 0 ? 0.04f : 0.03f, h == 0 ? 0.03f : 0.012f, W(0f, 0.01f), W(0.5f, 0.01f), W(1f, 0.01f)), trim);
                Bit(t, "Stripe", Foundry.Rod(key + "stripe", 4, 0.014f, 0.01f, W(0.06f, 0.2f) + P(0f, 0.045f, 0f), W(0.5f, 0.2f) + P(0f, 0.04f, 0f), W(0.94f, 0.2f) + P(0f, 0.024f, 0f)), stripe);
                Part(t, h == 0 ? "SpaceExcalibur_Wing_03" : "MeteorMantis_Shell", trim, h == 0 ? 0.26f : 0.2f, 0.05f, h == 0 ? 0.4f : 0.22f, W(0.45f, 0.42f) + P(0f, h == 0 ? 0.035f : 0.02f, 0f), P(0f, s * -18f, 0f), s < 0f);
                // The trailing flap, on its own pin, split by the wing's fold.
                Transform flap = Joint(t, "Flap", W(0.5f, 0.78f));
                Vector3 pin = W(0.5f, 0.78f);
                Bit(flap, "Flap", Foundry.Sheet(key + "flap", 4, 2, (u, v) => W(Mathf.Lerp(0.05f, 0.95f, u), Mathf.Lerp(0.79f, 1f, v)) - pin, (u, v) => Mathf.Lerp(0.04f, 0.012f, v)), trim);
                Bit(flap, "Pin", Foundry.Rod(key + "flap pin", 6, 0.02f, 0.02f, W(0.05f, 0.78f) - pin, W(0.95f, 0.78f) - pin), steel);
                Kitbash.Join(flap);
                Vector3 axis = (W(0.95f, 0.78f) - W(0.05f, 0.78f)).normalized * s;
                flaps[i * 2 + h] = bones.Bend(flap, axis, -34f, 34f, 4f, 0.6f);
            }
            Bit(inner, "Fold pin", Turned(id + "fold pin", 8, -0.3f, 0f, -0.3f, 0.032f, 0.3f, 0.032f, 0.3f, 0f), steel, fold - root + P(0f, 0.012f, -0.02f));
            // The tip rail and the pod it carries.
            Transform tip = Joint(outer, "Tip", At(1.33f, 0.45f, s) - fold);
            Part(tip, "NightAye_Missile", trim, 0.075f, 0.085f, 0.72f, P(s * 0.02f, 0f, 0.04f));
            Bit(tip, "Lamp", Turned(id + "tip lamp", 8, 0.2f, 0.02f, 0.22f, 0.047f, 0.26f, 0.047f, 0.28f, 0.02f), Look.Glow(whole ? s < 0f ? new Color(1f, 0.2f, 0.25f) : new Color(0.25f, 1f, 0.45f) : light, 1.6f), P(s * 0.02f, 0f, 0f));
            Kitbash.Join(outer, flaps[i * 2 + 1].T);
            Kitbash.Join(inner, outer, flaps[i * 2].T);
            roots[i] = bones.Bend(inner, P(0f, s, 0f), -6f, 34f, 1.7f, 0.65f);
            folds[i] = bones.Bend(outer, P(0f, 0f, s), -40f, 34f, 1.9f, 0.6f);

            Transform c = Joint(on, "Canard", P(s * 0.13f, 0.02f, 0.94f));
            Vector3 C(float u, float v) => P(s * 0.42f * u, 0.05f * u * u, Mathf.Lerp(Mathf.Lerp(0.2f, -0.12f, u), Mathf.Lerp(-0.16f, -0.28f, u), v));
            Bit(c, "Plate", Foundry.Sheet(id + "canard" + s, 5, 4, C, (u, v) => Mathf.Lerp(0.05f, 0.012f, u) * (0.4f + 0.6f * Mathf.Sin(v * Mathf.PI))), trim);
            Bit(c, "Edge", Foundry.Rod(id + "canard edge" + s, 5, 0.018f, 0.008f, C(0f, 0f), C(0.5f, 0f), C(1f, 0f)), steel);
            Bit(c, "Pivot", Turned(id + "canard pivot", 8, -0.04f, 0f, -0.04f, 0.06f, 0.05f, 0.05f, 0.05f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            Kitbash.Join(c);
            canards[i] = bones.Bend(c, Vector3.right, -32f, 32f, 4f, 0.6f);
        }

        /// <summary>A nacelle under a cowl, and its nozzle on two rings, so that it can point its fire.</summary>
        void BuildEngine(int i, Color light)
        {
            float s = i * 2 - 1;
            Transform n = Joint(on, "Nacelle", P(s * NacelleX, 0.01f, 0f));
            Part(n, "StarSparrow_Engine", trim, 0.32f, 0.33f, 1.4f, P(0f, 0f, -0.45f));
            Bit(n, "Collar", Turned(id + "collar", 14, -1.16f, 0.1f, -1.18f, 0.165f, -1.06f, 0.18f, -0.98f, 0.165f), steel);
            for (int k = 0; k < 3; k++) Bit(n, "Hoop", Turned(id + "hoop", 14, -0.02f, 0.15f, -0.015f, 0.178f, 0.015f, 0.178f, 0.02f, 0.15f), steel, P(0f, 0f, -0.28f - k * 0.26f));
            Kitbash.Join(n);
            if (whole)
            {
                Transform cowl = Joint(on, "Cowl", P(s * NacelleX, 0.12f, -0.52f));
                Part(cowl, "GalaxyRaptor_ThrustCover", plate, 0.36f, 0.16f, 0.86f, Vector3.zero, P(0f, 180f, 0f));
                Cowls.Add(cowl);
            }
            Transform a = Joint(on, "Gimbal", P(s * NacelleX, 0.01f, -1.12f)), b = Joint(a, "Nozzle", Vector3.zero);
            Bit(a, "Ring", Turned(id + "gimbal", 14, -0.03f, 0.13f, -0.03f, 0.16f, 0.03f, 0.16f, 0.03f, 0.13f), steel);
            Bit(b, "Bell", Turned(id + "bell", 14, 0.02f, 0.115f, -0.08f, 0.15f, -0.26f, 0.125f, -0.27f, 0.105f, -0.1f, 0.11f, -0.04f, 0f), steel);
            for (int k = 0; k < 7; k++) Bit(b, "Petal", Foundry.Hull(id + "petal", Rib(-0.3f, 0.07f, 0.012f, 0.004f), Rib(-0.06f, 0.1f, 0.02f, 0.006f)), dark, Forge.Polar(k * Tunnel.TwoPi / 7f, 0.136f), P(0f, 0f, k * 360f / 7f - 90f));
            Bit(b, "Heat", Turned(id + "heat", 12, -0.07f, 0f, -0.07f, 0.09f, -0.09f, 0.1f), Look.Glow(light, 1.6f));
            Kitbash.Join(b);
            // Its size is given in metres, so that a big one gets its glare and its tail.
            Transform seat = Joint(b, "Fire", P(0f, 0f, -0.25f));
            float real = whole ? 4.4f : 1f;
            seat.localScale = Vector3.one / real;
            fires[i] = Exhaust.Make(seat, 0.1f * real, 0.85f * real, light, Vector3.zero, Quaternion.identity);
            pitch[i] = bones.Bend(a, Vector3.right, -22f, 22f, 3.4f, 0.55f);
            yaw[i] = bones.Bend(b, Vector3.up, -22f, 22f, 3.4f, 0.55f);
        }

        void BuildTailplane(int i)
        {
            float s = i * 2 - 1;
            Transform t = Joint(on, "Tail", P(s * 0.36f, 0.12f, 0f), P(0f, 0f, s * -28f));
            // The fin, and behind it the rudder on its post.
            Vector3 F(float u, float v) => P(0f, 0.56f * u, Mathf.Lerp(Mathf.Lerp(-0.42f, -1f, u), Mathf.Lerp(-1.05f, -1.28f, u), v));
            Bit(t, "Fin", Foundry.Sheet(id + "fin", 5, 4, (u, v) => F(u, v * 0.66f), (u, v) => Mathf.Lerp(0.06f, 0.016f, u) * (0.4f + 0.6f * Mathf.Sin(Mathf.Clamp01(v + 0.1f) * Mathf.PI))), plate);
            Bit(t, "Edge", Foundry.Rod(id + "fin edge", 6, 0.026f, 0.01f, F(0f, 0f), F(0.5f, 0f), F(1f, 0f)), trim);
            Bit(t, "Stripe", Foundry.Rod(id + "fin stripe", 4, 0.02f, 0.016f, F(0.72f, 0.12f), F(0.78f, 0.6f)), stripe);
            Transform r = Joint(t, "Rudder", F(0.5f, 0.7f));
            Bit(r, "Plate", Foundry.Sheet(id + "rudder", 4, 2, (u, v) => F(Mathf.Lerp(0.06f, 0.95f, u), Mathf.Lerp(0.71f, 1f, v)) - F(0.5f, 0.7f), (u, v) => Mathf.Lerp(0.035f, 0.01f, v)), trim);
            Bit(r, "Post", Foundry.Rod(id + "rudder post", 6, 0.02f, 0.016f, F(0.02f, 0.7f) - F(0.5f, 0.7f), F(0.98f, 0.7f) - F(0.5f, 0.7f)), steel);
            Kitbash.Join(r);
            Kitbash.Join(t, r);
            rudders[i] = bones.Bend(r, F(0.98f, 0.7f) - F(0.02f, 0.7f), -34f, 34f, 4f, 0.6f);
            Transform b = Joint(on, "Stabiliser", P(s * 0.44f, 0.02f, 0f));
            Bit(b, "Plate", Foundry.Sheet(id + "stab" + s, 4, 3, (u, v) => P(s * 0.4f * u, 0.08f * u, Mathf.Lerp(Mathf.Lerp(-0.62f, -1.12f, u), Mathf.Lerp(-1.12f, -1.38f, u), v)), (u, v) => Mathf.Lerp(0.05f, 0.014f, u) * (0.4f + 0.6f * Mathf.Sin(v * Mathf.PI))), plate);
        }

        /// <summary>A shoulder cannon: stowed along the nose like yours, or stood up on its boom to fire down the lanes.</summary>
        void BuildCannon(int i, Color light)
        {
            float s = i * 2 - 1;
            Transform bed = Joint(on, "Gun Bed", P(s * GunX, 0.06f, -0.28f));
            Part(bed, "Bridge_TurretRotator", steel, 0.16f, 0.17f, 0.24f, Vector3.zero);
            Part(bed, "SpaceExcalibur_Something", trim, 0.18f, 0.09f, 0.6f, P(0f, -0.01f, 0.3f));
            Kitbash.Join(bed);
            Transform boom = Joint(bed, "Boom", P(0f, 0.07f, 0f));
            Bit(boom, "Knuckle", Turned(id + "boom knuckle", 10, -0.1f, 0f, -0.1f, 0.045f, -0.06f, 0.065f, 0.06f, 0.065f, 0.1f, 0.045f, 0.1f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            Part(boom, "ForceBadger_Support", trim, 0.1f, 0.1f, 0.42f, P(0f, 0f, 0.2f));
            Transform mount = Joint(boom, "Mount", P(0f, 0.03f, 0.4f)), barrel = Joint(mount, "Cannon", Vector3.zero);
            Kitbash.Join(boom, mount);
            Part(mount, "Bridge_TurretNeck", steel, 0.13f, 0.12f, 0.13f, Vector3.zero);
            Kitbash.Join(mount, barrel);
            Part(barrel, "StarSparrow_Weapon", trim, 0.11f, 0.17f, 0.8f, P(0f, 0.01f, 0.16f));
            Bit(barrel, "Barrel", Turned(id + "barrel", 9, 0.4f, 0f, 0.4f, 0.05f, 0.62f, 0.036f, 0.86f, 0.032f, 0.86f, 0.052f, 0.98f, 0.048f, 0.98f, 0.024f, 0.9f, 0f), steel);
            for (int k = 0; k < 3; k++) Bit(barrel, "Coil", Turned(id + "coil", 9, -0.015f, 0.034f, -0.008f, 0.05f, 0.008f, 0.05f, 0.015f, 0.034f), Look.Glow(light, 1.5f), P(0f, 0f, 0.62f + k * 0.07f));
            Kitbash.Join(barrel);
            Muzzles[i] = Joint(barrel, "Muzzle", P(0f, 0f, 1f));
            booms[i] = bones.Bend(boom, Vector3.right, -88f, 0f, 2.4f, 0.65f);
            Guns[i] = bones.Gun(mount, barrel, 40f, 45f, 45f, 260f);
            Piston(bones, bed, P(0f, -0.01f, 0.26f), boom, P(0f, -0.03f, 0.2f), 0.2f, 0.022f, trim, steel);
        }

        /// <summary>The vent between the fins, a deep box with a shutter either side: its blind spot.</summary>
        Transform BuildVent()
        {
            Transform v = Joint(on, "Vent", P(0f, 0.17f, -0.72f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(v, "Wall", Foundry.Hull(id + "vent wall", Rib(-0.27f, 0.05f, 0.12f, 0.015f), Rib(0.27f, 0.05f, 0.14f, 0.015f)), steel, P(s * 0.165f, 0.04f, 0f));
                Bit(v, "Lip", Foundry.Hull(id + "vent lip", Rib(-0.19f, 0.05f, 0.12f, 0.015f), Rib(0.19f, 0.05f, 0.12f, 0.015f)), trim, P(0f, 0.04f, s * 0.24f), P(0f, 90f, 0f));
            }
            Bit(v, "Floor", MeshKit.Box(P(0.32f, 0.02f, 0.5f)), dark, P(0f, -0.02f, 0f));
            Kitbash.Join(v);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                Transform t = Joint(v, "Shutter", P(s * 0.17f, 0.115f, 0f));
                Bit(t, "Plate", Foundry.Hull(id + "shutter", Rib(-0.25f, 0.165f, 0.028f, 0.008f), Rib(0.25f, 0.165f, 0.028f, 0.008f)), plate, P(-s * 0.085f, 0f, 0f));
                for (int k = 0; k < 3; k++) Bit(t, "Slat", Foundry.Hull(id + "slat", Rib(-0.06f, 0.13f, 0.02f, 0.006f), Rib(0.06f, 0.13f, 0.03f, 0.006f)), trim, P(-s * 0.085f, 0.02f, 0.16f * (k - 1)));
                Bit(t, "Pin", Turned(id + "shutter pin", 7, -0.27f, 0f, -0.27f, 0.02f, 0.27f, 0.02f, 0.27f, 0f), steel);
                Kitbash.Join(t);
                shutters[i] = bones.Bend(t, P(0f, 0f, -s), -2f, 128f, 3f, 0.55f);
            }
            return Joint(v, "Seat", P(0f, 0.045f, 0f));
        }

        /// <summary>The cockpit under its hinged glass, and who is in it, in warmer light than all the rest. Hands back the pilot's arm.</summary>
        Transform BuildCockpit(out Skeleton.Hinge glass)
        {
            Transform c = Joint(on, "Cockpit", P(0f, 0.15f, 0.38f));
            Bit(c, "Coaming", Turned(id + "coaming", 14, 0f, 0.135f, 0.04f, 0.16f, 0.07f, 0.15f, 0.05f, 0.12f), steel, P(0f, 0f, 0f), P(-90f, 0f, 0f)).localScale = P(1f, 1.9f, 1f);
            Bit(c, "Tub", MeshKit.Box(P(0.22f, 0.03f, 0.42f)), dark, P(0f, 0.02f, 0f));
            Part(c, "SpaceExcalibur_Tiny_Thrusters", steel, 0.13f, 0.12f, 0.06f, P(0f, 0.08f, -0.12f), P(-14f, 0f, 0f));
            Kitbash.Join(c);
            Material warm = Look.Glow(LightKestrel.Pilot, 1f);
            Forms.Put(c, "Pilot", new Sculpt().Lump(P(0f, 0.145f, -0.06f), P(0.046f, 0.05f, 0.05f), Quaternion.identity, 0.02f, 9, 6).Lump(P(0f, 0.07f, -0.06f), P(0.09f, 0.045f, 0.045f), Quaternion.identity, 0.03f, 9, 5), warm);
            Bit(c, "Visor", Foundry.Hull(id + "visor", Rib(-0.012f, 0.066f, 0.03f, 0.008f), Rib(0.012f, 0.05f, 0.026f, 0.008f)), dark, P(0f, 0.15f, -0.015f));
            Transform arm = Joint(c, "Arm", P(0.085f, 0.08f, -0.05f));
            arm.localRotation = Quaternion.Inverse(Quaternion.LookRotation(Vector3.up, Vector3.back));       // in the ship model's own axes
            Transform turn = Joint(arm, "Turn", Vector3.zero);
            Forms.Put(turn, "Hand", new Sculpt().Tube(new[] { Vector3.zero, P(0.035f, -0.07f, -0.03f), P(0.02f, -0.15f, -0.05f) }, new[] { 0.024f, 0.02f, 0.016f }, 6).Lump(P(0.02f, -0.175f, -0.055f), P(0.02f, 0.03f, 0.014f), Quaternion.identity, 0.05f, 7, 5), warm);

            Transform l = Joint(on, "Canopy", P(0f, 0.19f, 0.14f));
            Part(l, "LightFox_CockpitCover", plate, 0.27f, 0.15f, 0.56f, P(0f, 0.075f, 0.27f));
            for (int k = 0; k < 3; k++) Bit(l, "Frame", Foundry.Rod(id + "canopy frame" + k, 5, 0.012f, 0.012f, P(-0.13f + 0.02f * k, 0.01f, 0.1f + k * 0.16f), P(0f, 0.158f - 0.02f * k, 0.1f + k * 0.16f), P(0.13f - 0.02f * k, 0.01f, 0.1f + k * 0.16f)), stripe);
            Bit(l, "Pin", Turned(id + "canopy pin", 7, -0.11f, 0f, -0.11f, 0.02f, 0.11f, 0.02f, 0.11f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            Kitbash.Join(l);
            glass = bones.Bend(l, Vector3.right, -102f, 0f, 1.4f, 0.7f);
            return turn;
        }

        // ---------------------------------------------------------------- flying

        /// <summary>Every surface goes to where the flying needs it. mark is what the cannons look at.</summary>
        public void Pose(float clock, Vector3 mark)
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1, trimmed = Mathf.Sin(clock * 1.9f + i) * 2.5f;
                roots[i].Aim = 27f * Swept;
                folds[i].Aim = Mathf.Lerp(3f + Mathf.Sin(clock * 1.1f) * 2.5f - s * Steer * 9f, 21f, Swept);
                flaps[i * 2].Aim = s * Steer * 26f + trimmed + (Open ? 20f : 0f);
                flaps[i * 2 + 1].Aim = s * Steer * 20f - trimmed;
                canards[i].Aim = -s * Steer * 24f + Mathf.Sin(clock * 2.3f + i * 2f) * 3f - (Swept > 0.9f ? 12f : 0f);
                rudders[i].Aim = Steer * 28f + (Open ? s * 24f : 0f);
                pitch[i].Aim = Mathf.Sin(clock * 1.4f + i * 1.7f) * 3f + s * Steer * 8f;
                yaw[i].Aim = Steer * 18f;
                booms[i].Aim = Raised ? -84f : 0f;
                if (Raised) Guns[i].Track(mark); else Guns[i].Rest();
                shutters[i].Aim = Open ? 118f : 0f;
                fires[i].localScale = P(1f, 1f, Mathf.Max(0.05f, Burn));
            }
            if (lid != null) lid.Aim = Canopy ? -96f : 0f;
        }
    }

    /// <summary>What the earlier Kestrel fires: a lance of light down each lane you fired from, as long ago as each image is late.</summary>
    public sealed class EchoFire : Hazard
    {
        sealed class Lance { public float Angle, Z; public Transform T; public Vector3 From; }
        const float Speed = 19f, Every = 0.24f, Half = 0.12f;
        KestrelEarlier boss;
        readonly List<Lance> lances = new List<Lance>();
        readonly Stack<Transform> spare = new Stack<Transform>();
        readonly float[] next = new float[3];

        public static EchoFire Create(Transform parent, KestrelEarlier boss)
        {
            var go = new GameObject("Echo Fire");
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<EchoFire>();
            e.boss = boss;
            return e;
        }

        public override void Tick(float dt, Game game)
        {
            if (boss == null || boss.State == Boss.St.Dying || boss.State == Boss.St.Done) { Remove(); return; }
            for (int i = 0; i < boss.Images; i++)
            {
                next[i] -= dt;
                if (next[i] > 0f || !boss.Fired(boss.AgoOf(i), out float a)) continue;
                next[i] = Every * (1f + 0.6f * i);
                Fire(a, boss.Shoot(i, a), 1f - 0.25f * i);
            }
            PlayerShip ship = game.Player;
            for (int i = lances.Count - 1; i >= 0; i--)
            {
                Lance l = lances[i];
                float was = l.Z;
                l.Z -= Speed * dt;
                Set(l);
                if (ship.Alive && was > -0.6f && l.Z < 0.6f && Mathf.Abs(Tunnel.Delta(l.Angle, ship.Angle)) < Half) game.PlayerHit();
                if (l.Z > -14f) continue;
                l.T.gameObject.SetActive(false);
                spare.Push(l.T);
                lances.RemoveAt(i);
            }
        }

        void Fire(float angle, Vector3 from, float size)
        {
            Transform t = spare.Count > 0 ? spare.Pop() : Blaze.Shot(transform, "Lance", new Color(0.35f, 0.7f, 1f), 0.24f, 7f);
            t.gameObject.SetActive(true);
            t.localScale = Vector3.one * size;
            var l = new Lance { Angle = angle, Z = from.z, T = t, From = from };
            lances.Add(l);
            t.position = from;
            Set(l);
            AudioHub.I.Play(Sfx.Shot, 0.22f, 0.4f);
        }

        void Set(Lance l)
        {
            // Out of its guns, on to the lane by half way, then straight down it.
            Vector3 lane = l.Z >= 0f ? Tunnel.Point(l.Angle, l.Z) : new Vector3(Mathf.Cos(l.Angle), Mathf.Sin(l.Angle), 0f) * (Tunnel.RingRadius - l.Z * 0.12f) + new Vector3(0f, 0f, l.Z);
            float k = Mathf.Clamp01((l.From.z - l.Z) / (l.From.z * 0.5f));
            Vector3 p = Vector3.Lerp(new Vector3(l.From.x, l.From.y, l.Z), lane, Tunnel.EaseInOut(k)), d = p - l.T.position;
            l.T.position = p;
            l.T.rotation = Quaternion.LookRotation(k > 0.02f && d.sqrMagnitude > 0.0001f ? d : Vector3.back);
        }

        public override bool Threatens(float angle, float within)
        {
            foreach (Lance l in lances) if (l.Z > -0.6f && l.Z / Speed < within && Mathf.Abs(Tunnel.Delta(l.Angle, angle)) < Half + 0.06f) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }
}
