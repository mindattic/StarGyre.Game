using System.Collections;
using UnityEngine;
using static StarGyre.Shipwright;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 51, THE HUSH (RSG-T134): an alien hunter-killer. A stock gull-winged black fighter hull with a smooth sensor core slung under its nose, and two
    /// great wings hung on its shoulders: upper arm, forearm, a long blade at the wrist, and three folding plates fanned back from it. When it hunts, every
    /// sound in the game goes. The echo of your last shot hangs on the ring, a pale swelling light; one wing folds its plates away, lines its blade up with
    /// that place and goes through it. Each stroke swings that wing's half of the cowl off the core, and that is when it can be hurt.
    /// </summary>
    public sealed partial class Hush : KitBoss
    {
        static readonly Color Pale = new Color(0.62f, 0.86f, 1f), Rose = new Color(1f, 0.62f, 0.52f);
        const float Upper = 8f, Fore = 8.4f, Blade = 4.3f;
        const int Plates = 3;

        sealed class Wing
        {
            public float Side;
            public Skeleton.Limb Arm;
            public Skeleton.Hinge Cowl;
            public readonly Skeleton.Hinge[] Fan = new Skeleton.Hinge[Plates];
            public readonly Transform[] Tips = new Transform[Plates];
            public Transform Wrist;
            public readonly Skeleton.Beat Beat = new Skeleton.Beat(1.05f, 0.12f, 0.5f, 0.65f);
            public Vector3 Hint;
            public float At, Open, Flick;
        }

        readonly Wing[] wings = { new Wing { Side = -1f }, new Wing { Side = 1f } };
        Skeleton.Float body;
        Transform frame, shell, works, eye;
        Material black, plate, steel, trim;
        float echo = -Mathf.PI * 0.5f, hush, sag;
        bool dying;

        protected override float Grade => 0.45f;
        protected override float Uptime => 0.4f;
        public override float Z => 15f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            // Matt black, but never so black that it is lost on the sky: the edges carry a line of dull steel.
            black = Skins.Of(Surface.Plate, new Color(0.06f, 0.066f, 0.084f), 3f, 0.07f);
            plate = Skins.Of(Surface.Plate, new Color(0.105f, 0.115f, 0.145f), 2.2f, 0.08f);
            steel = Skins.Of(Surface.Plate, new Color(0.32f, 0.34f, 0.39f), 1.4f, 0.1f);
            trim = Look.Lit(new Color(0.38f, 0.46f, 0.56f), 0.5f);
            Body.Radius = 1.7f;
            frame = Joint(transform, "Hush", default);
            body = Bones.Hang(frame, 0.9f, 0.75f);
            body.Breath = 0.25f; body.Roll = 1.6f;
            gameObject.AddComponent<Ear>().Of = this;
            BuildHull();
            foreach (Wing w in wings) { BuildCowl(w); BuildWing(w); }
            BuildSecond();
        }

        void BuildHull()
        {
            Transform h = shell = Joint(frame, "Hull", P(0f, 0.7f, 0.4f), P(0f, 180f, 0f));
            if (Kitbash.Real && Fleet.Make(h, "NightAye", 3, Livery.Grey, 10f, 0.7f) is Transform stock) stock.localPosition = default;
            else
            {
                Bit(h, "Hull", Foundry.Hull("hush hull", Rib(-2f, 1.4f, 1.1f, 0.4f), Rib(0f, 2f, 1.5f, 0.5f), Rib(1.6f, 1f, 0.9f, 0.35f), Rib(2.3f, 0.3f, 0.3f, 0.1f)), black);
                for (int s = -1; s <= 1; s += 2) Of("CraizanStar_Wing", plate).Fill(0.3f, 1.4f, 4.6f).Mirror(s < 0).Put(h, P(s * 2.6f, 0.8f, 0f), P(0f, s * 90f, 0f));
            }
            Transform w = works = Joint(frame, "Works", default);
            // A yoke through the hull that takes the weight of the wings, and the stalk the core hangs on.
            Bit(w, "Yoke", Foundry.Hull("hush yoke", Rib(-2.9f, 0.7f, 0.8f, 0.24f), Rib(-1.4f, 1.3f, 1.1f, 0.36f), Rib(1.4f, 1.3f, 1.1f, 0.36f), Rib(2.9f, 0.7f, 0.8f, 0.24f)), plate, P(0f, 0.7f, 0.7f), P(0f, 90f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Of("Cylinderical_Joint", steel).Fill(1.2f, 1.3f, 1.2f).Put(w, P(s * 2.8f, 0.75f, 0.7f), P(0f, 0f, s * 90f));
                Bit(w, "Stay", Foundry.Rod("hush stay" + s, 7, 0.17f, 0.12f, P(s * 1.5f, 0.4f, 0.4f), P(s * 1.3f, -0.6f, -0.6f), P(s * 0.8f, -1.1f, -1.3f)), steel);
                Bit(w, "Line", Foundry.Rod("hush line" + s, 6, 0.07f, 0.07f, P(s * 0.4f, 0.5f, -0.6f), P(s * 0.6f, -0.2f, -1.2f), P(s * 0.4f, -0.7f, -1.6f)), trim);
            }
            Of("SpaceExcalibur_Something", plate).Fill(1.1f, 1f, 2.4f).Put(w, P(0f, -0.5f, -0.2f), P(0f, 180f, 0f));
            // The seat the core turns in: a collar with a ring of fine sensor slots.
            Bit(w, "Seat", Turned("hush seat", 24, -0.5f, 1.02f, -0.42f, 1.22f, 0.1f, 1.3f, 0.5f, 1.05f, 0.9f, 0.6f, 0.9f, 0f), black, P(0f, -1f, -1.5f));
            for (int k = 0; k < 12; k++) Bit(w, "Slot", MeshKit.Box(P(0.09f, 0.26f, 0.3f)), steel, P(0f, -1f, -1.9f) + Quaternion.Euler(0f, 0f, k * 30f) * P(0f, 1.2f, 0f), P(0f, 0f, k * 30f));
            Kitbash.Join(w);
            Heart("Sensor core", 220, Rose, 0.2f);
            Transform seat = eye = Joint(frame, "Core", P(0f, -1f, -1.75f));
            Ride(Core, seat);
            Lamp(Core.T, Turned("hush core", 26, -0.92f, 0f, -0.88f, 0.22f, -0.7f, 0.56f, -0.42f, 0.82f, -0.05f, 0.95f, 0.3f, 0.86f), Vector3.zero);
            // Bands across it, so that it is a thing in a housing and not a light.
            for (int k = 0; k < 3; k++) Bit(seat, "Band", MeshKit.Arc(0.9f, 1.0f, 0.3f + k * 2.094f, 1.5f, 10, 0.12f), black, P(0f, 0f, -0.18f));
            Bit(seat, "Pole", Turned("hush pole", 10, -1.02f, 0f, -1f, 0.13f, -0.86f, 0.2f), steel);
            Kitbash.Join(seat);
        }

        /// <summary>Half of the smooth shell over the core, hung on that wing's side of it.</summary>
        void BuildCowl(Wing w)
        {
            float s = w.Side;
            const float r = 1.36f;
            Transform t = Joint(frame, "Cowl", P(s * r, -1f, -1.6f));
            Bit(t, "Shell", Foundry.Sheet("hush cowl" + s, 10, 7, (u, v) =>
            {
                float a = Mathf.Lerp(0.02f, Mathf.PI - 0.02f, u), q = Mathf.Lerp(0.04f, 1.5f, v);
                return P(s * (Mathf.Sin(a) * Mathf.Sin(q) * r - r), Mathf.Cos(a) * Mathf.Sin(q) * r, -Mathf.Cos(q) * r);
            }, (u, v) => 0.1f), plate);
            for (int k = -1; k <= 1; k++)
                Bit(t, "Rib", Foundry.Rod($"hush cowl rib{s}{k}", 5, 0.06f, 0.05f, Along(s, r, k, 0.15f), Along(s, r, k, 0.55f), Along(s, r, k, 1f), Along(s, r, k, 1.45f)), k == 0 ? trim : black);
            Bit(t, "Pin", Turned("hush pin", 8, -0.7f, 0f, -0.7f, 0.15f, 0.7f, 0.15f, 0.7f, 0f), steel, P(s * 0.05f, 0f, 0.06f), P(90f, 0f, 0f));
            Kitbash.Join(t);
            w.Cowl = Bones.Bend(t, P(0f, -s, 0f), 0f, 124f, 3.4f, 0.75f);
        }

        static Vector3 Along(float s, float r, int k, float q)
        {
            float a = Mathf.PI * 0.5f + k * 0.75f, o = r + 0.05f;
            return P(s * (Mathf.Sin(a) * Mathf.Sin(q) * o - r), Mathf.Cos(a) * Mathf.Sin(q) * o, -Mathf.Cos(q) * o);
        }

        /// <summary>A wing. Each bone runs along +z; the wing's flat is its y and z, its thin way x, and its inner edge is -y.</summary>
        void BuildWing(Wing w)
        {
            string side = w.Side < 0f ? "left" : "right";
            Transform up = Joint(frame, "Upper " + side, P(w.Side * 2.8f, 0.75f, 0.7f)), low = Joint(up, "Fore", P(0f, 0f, Upper)), hand = Joint(low, "Wrist", P(0f, 0f, Fore));
            Bit(up, "Arm", Foundry.Hull("hush upper", Rib(-0.5f, 0.5f, 0.8f, 0.2f), Rib(0.6f, 0.78f, 1.15f, 0.3f), Rib(4f, 0.55f, 0.8f, 0.22f), Rib(Upper - 0.4f, 0.6f, 0.95f, 0.24f), Rib(Upper + 0.4f, 0.4f, 0.6f, 0.16f)), plate);
            Bit(up, "Sail", Sail("hush upper sail", 0.4f, Upper - 0.2f, 2.3f, 1.5f), black);
            Bit(up, "Edge", Foundry.Rod("hush upper edge", 5, 0.06f, 0.06f, P(0f, 0.6f, 0.4f), P(0f, 0.5f, 4f), P(0f, 0.52f, Upper - 0.4f)), trim);
            Of("SpaceExcalibur_Armor_01", black).Fill(0.36f, 1.2f, 5f).Put(up, P(0f, 0.3f, 3.6f));
            for (int e = -1; e <= 1; e += 2) Bit(up, "Tendon", Foundry.Rod("hush tendon" + e, 6, 0.08f, 0.08f, P(e * 0.42f, -0.2f, 0.4f), P(e * 0.48f, -0.4f, 3.6f), P(e * 0.4f, -0.2f, Upper - 0.3f)), steel);
            Knuckle(up, 0.52f, 0.56f, steel, P(0f, 0f, Upper));
            Kitbash.Join(up, low);

            Bit(low, "Arm", Foundry.Hull("hush fore", Rib(0f, 0.5f, 0.8f, 0.2f), Rib(1.4f, 0.62f, 0.95f, 0.26f), Rib(5f, 0.42f, 0.7f, 0.18f), Rib(Fore, 0.4f, 0.64f, 0.16f)), plate);
            Bit(low, "Edge", Foundry.Rod("hush edge", 5, 0.07f, 0.05f, P(0f, 0.5f, 0.4f), P(0f, 0.62f, 3f), P(0f, 0.42f, Fore)), trim);
            Of("SpaceExcalibur_Armor_02", black).Fill(0.34f, 1f, 3.6f).Put(low, P(0f, 0.2f, 2.4f));
            Knuckle(low, 0.4f, 0.42f, steel, P(0f, 0f, Fore));
            // The plates: folded they lie along the forearm; spread they are the wing.
            for (int k = 0; k < Plates; k++)
            {
                Transform f = Joint(low, "Plate " + k, P((k - 1f) * 0.17f, -0.1f, Fore - 0.2f));
                float length = 7.4f - 0.9f * k;
                Bit(f, "Vane", Sail("hush vane" + k, 0f, length, 0.35f, 2.1f - 0.2f * k), k == 1 ? plate : black);
                Bit(f, "Spar", Foundry.Rod("hush spar" + k, 6, 0.15f, 0.03f, P(0f, 0f, 0f), P(0f, 0.12f, length * 0.5f), P(0f, 0f, length + 0.5f)), steel);
                Bit(f, "Pivot", Turned("hush pivot", 9, -0.13f, 0f, -0.13f, 0.3f, 0.13f, 0.3f, 0.13f, 0f), steel, default, P(0f, 90f, 0f));
                Kitbash.Join(f);
                w.Tips[k] = Joint(f, "Tip", P(0f, 0f, length + 0.5f));
                w.Fan[k] = Bones.Bend(f, Vector3.right, 0f, 178f, 2.8f - 0.35f * k, 0.72f);
            }
            var keep = new Transform[Plates + 1];
            for (int k = 0; k < Plates; k++) keep[k] = w.Fan[k].T;
            keep[Plates] = hand;
            Kitbash.Join(low, keep);

            // The blade, ground to an edge both ways, with a black back to it.
            Bit(hand, "Blade", Foundry.Hull("hush blade", Rib(-0.2f, 0.36f, 0.8f, 0.14f), Rib(0.7f, 0.3f, 1.5f, 0.14f), Rib(2.4f, 0.2f, 1.1f, 0.09f), Rib(Blade - 0.5f, 0.1f, 0.4f, 0.045f), Rib(Blade, 0.03f, 0.06f, 0.01f)), steel);
            Bit(hand, "Back", Foundry.Hull("hush blade back", Rib(-0.3f, 0.52f, 0.6f, 0.16f), Rib(1.5f, 0.4f, 0.5f, 0.12f), Rib(3f, 0.16f, 0.16f, 0.05f)), black);
            for (int e = -1; e <= 1; e += 2) Bit(hand, "Barb", Foundry.Rod("hush barb" + e, 6, 0.16f, 0f, P(0f, e * 0.6f, 0.9f), P(0f, e * 1.05f, 0.5f), P(0f, e * 1.25f, -0.4f)), steel);
            Kitbash.Join(hand);
            w.Wrist = hand;
            w.Arm = Bones.Arm(up, low, hand, 9f, 0.95f);
            w.Hint = P(w.Side * 0.4f, 1f, 0f);
            w.Arm.Reach = Rest(w);
        }

        /// <summary>A thin plate behind a bone, from one place along it to another, cut away in a curve at its free edge.</summary>
        static Mesh Sail(string key, float from, float to, float deepA, float deepB) => MeshKit.Keep(key, () =>
        {
            const int n = 9;
            var k = new MeshKit();
            var x = P(0.05f, 0f, 0f);
            float D(float u) => -(Mathf.Lerp(deepA, deepB, Mathf.Sin(u * Mathf.PI * 0.72f)) * (1f - 0.86f * u * u * u) + 0.05f);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n, b = (i + 1f) / n;
                Vector3 p = P(0f, 0.1f, Mathf.Lerp(from, to, a)), q = P(0f, 0.1f, Mathf.Lerp(from, to, b)), r = P(0f, D(b), Mathf.Lerp(from, to, b)), s = P(0f, D(a), Mathf.Lerp(from, to, a));
                k.Quad(p + x, q + x, r + x, s + x, Vector3.right);
                k.Quad(p - x, q - x, r - x, s - x, Vector3.left);
                k.Quad(s + x, r + x, r - x, s - x, Vector3.down);
            }
            return k.Build("sail");
        });

        // ---------------------------------------------------------------- how it moves

        /// <summary>Where the wrist hangs when it is only watching: the wing arched up over its shoulder, blade down and out.</summary>
        Vector3 Rest(Wing w)
        {
            float t = FightTime * 0.9f + w.Side * 0.35f;
            return P(w.Side * (10.6f + 0.35f * Mathf.Sin(t)), 1.6f + 0.55f * Mathf.Sin(t * 1.1f + 0.6f), -0.6f);
        }

        static Vector3 On(float a, float r, float z) => P(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        protected override void Pose(float dt)
        {
            PlayerShip ship = G.Player;
            if (State == St.Fight && ship.Alive && !ship.Rolling && GameInput.I.FireHeld) echo = ship.Angle;
            if (dying) { PoseDead(dt); return; }
            if (Form == 2) return;

            float lean = 0f, dip = 0f;
            bool open = false;
            foreach (Wing w in wings)
            {
                w.Beat.Tick(dt);
                w.Open -= dt;
                bool wide = w.Open > 0f;
                open |= wide;
                w.Cowl.Aim = wide ? 118f : 0f;
                float draw = w.Beat.Draw, blow = w.Beat.Blow, on = Mathf.Clamp01(draw + blow);
                // Cocked, the blade already lies along the line it will go down.
                // Both are places in the lane and not on the body, which rolls under them.
                Vector3 rest = Rest(w), drawn = frame.InverseTransformPoint(On(w.At, 5.1f, CurrentZ - 2.6f)), struck = frame.InverseTransformPoint(On(w.At, 6.5f, 2.6f));
                w.Arm.Reach = w.Beat.Mix(rest, drawn, struck);
                var across = P(-Mathf.Sin(w.At), Mathf.Cos(w.At), 0f);
                if (across.x * w.Side + across.y * 0.3f < 0f) across = -across;
                w.Hint = Vector3.Slerp(w.Hint, on > 0.15f ? across : P(w.Side * 0.4f, 1f, 0f), 1f - Mathf.Exp(-dt * 7f));
                w.Arm.Elbow = w.Hint;
                Vector3 line = On(w.At, 8.6f, -1.4f) - w.Wrist.position;
                Quaternion along = Quaternion.Inverse(w.Wrist.parent.rotation) * Quaternion.LookRotation(line, frame.TransformDirection(w.Hint));
                w.Arm.Wrist = Quaternion.Slerp(Quaternion.Euler(9f, 0f, 0f), along, Tunnel.EaseInOut(on * 1.6f)).eulerAngles;
                w.Flick = Mathf.MoveTowards(w.Flick, 0f, dt * 2.4f);
                for (int k = 0; k < Plates; k++)
                {
                    float spread = 58f + 35f * k + 4f * Mathf.Sin(FightTime * 1.3f - k * 0.6f + w.Side);
                    w.Fan[k].Aim = Mathf.Lerp(spread, 172f, Tunnel.EaseInOut(on * 2.2f - k * 0.25f)) - 26f * w.Flick;
                }
                lean += w.Side * (7f * draw - 11f * blow);
                dip += 0.5f * draw - 1.1f * blow;
            }
            CoreOpen = open && State == St.Fight;
            body.Lean = P(-4f * hush + dip * 3f, lean * 0.8f, lean);
            body.Shift = P(-lean * 0.03f, -0.3f * hush, dip);
        }

        /// <summary>It takes the sound away for as long as it hunts. Runs while the game is paused too, so that a menu is never mute.</summary>
        sealed class Ear : MonoBehaviour
        {
            public Hush Of;
            float mute;

            void Update()
            {
                bool on = Of != null && Of.State == St.Fight && !Of.dying && Of.G.State == Game.Mode.Playing && Of.hush > 0f && Of.G.Player.Alive;
                mute = Mathf.MoveTowards(mute, on ? Of.hush : 0f, Time.unscaledDeltaTime * (on ? 2.2f : Of != null && Of.loud ? 40f : 3.5f));
                AudioHub.I.Hush = 1f - 0.93f * mute;
            }

            void OnDisable() { if (AudioHub.I != null) AudioHub.I.Hush = 1f; }
        }

        // ---------------------------------------------------------------- what it does

        Wing Nearest(float a) => Mathf.Cos(a) < 0f ? wings[0] : wings[1];

        /// <summary>One stroke at this place.</summary>
        void Stab(Wing w, float a)
        {
            w.At = a;
            w.Beat.Go();
            G.AddHazard(HushStroke.Create(G.HazardRoot, a, 1.17f, 0.5f, Pale));
            StartCoroutine(Land(w));
        }

        IEnumerator Land(Wing w)
        {
            // The cowl goes with the shoulder as the wing is thrown, and stays off until it has folded again.
            yield return Wait(1f);
            w.Open = 1.55f;
            yield return Wait(0.2f);
            Effects.I.Sparks(Tunnel.Ring(w.At), Pale, 6);
            Juice.I.Shake(0.3f);
            Bones.Jolt(0.2f);
        }

        /// <summary>It goes quiet, and strikes again and again at where the last shot came from.</summary>
        IEnumerator Hunt(int strokes, float every)
        {
            hush = 1f;
            yield return Wait(0.7f);
            for (int i = 0; i < strokes; i++)
            {
                Wing w = Nearest(echo);
                if (w.Beat.Busy) w = w == wings[0] ? wings[1] : wings[0];
                while (w.Beat.Busy) yield return null;
                Stab(w, echo);
                yield return Wait(every);
            }
            yield return Wait(0.9f);
            hush = 0f;
        }

        /// <summary>The plates of both wings flick out bolts all round, but for the place it heard you; and then the blade goes there.</summary>
        IEnumerator Fan()
        {
            float quiet = echo;
            Warn();
            foreach (Wing w in wings) w.Flick = 1f;
            yield return Wait(0.55f);
            int n = Halved ? 6 : 5;
            for (int i = 0; i < n; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = quiet + s * (0.42f + 0.42f * i);
                    Wing w = Nearest(a);
                    G.Shots.FireEnemy(w.Tips[i % 2].position, a, 16f, 1.1f);
                    w.Flick = 0.8f;
                }
                AudioHub.I.Play(Sfx.Hit, 0.45f, 0.7f);
                yield return Wait(0.13f);
            }
            yield return Wait(0.25f);
            Stab(Nearest(quiet), quiet);
            yield return Wait(1.7f);
        }

        /// <summary>A wing down either side of you, and then its bow guns between them: out by a roll, or stay in the middle and be shot.</summary>
        IEnumerator Pin()
        {
            while (PlayerReady && G.Player.RollReady01 < 1f) yield return null;
            float mid = PlayerReady ? G.Player.Angle : echo;
            hush = 0.6f;
            // Each wing takes the side of the place that is nearer its own shoulder, so that they never cross.
            float turn = Mathf.Sin(mid) >= 0f ? 1f : -1f;
            Stab(wings[0], mid + turn * 0.56f);
            Stab(wings[1], mid - turn * 0.56f);
            yield return Wait(1.3f);
            hush = 0f;
            for (int i = 0; i < (Halved ? 5 : 4); i++)
            {
                G.Shots.FireEnemy(frame.TransformPoint(P(i % 2 == 0 ? -0.7f : 0.7f, 0.4f, -1.8f)), mid + (i % 3 - 1) * 0.07f, 20f, 1f);
                body.Kick(P(0f, 0f, 1.5f), P(-8f, 0f, 0f));
                yield return Wait(0.11f);
            }
            yield return Wait(1.1f);
        }

        protected override IEnumerator Round()
        {
            yield return Hunt(Halved ? 5 : 4, Halved ? 1.25f : 1.55f);
            yield return Wait(0.5f);
            yield return Fan();
            yield return Pin();
            yield return Wait(0.6f);
        }

        protected override void OnHalved()
        {
            foreach (Wing w in wings)
            {
                Transform t = w.Fan[Plates - 1].T;
                Effects.I.Burst(t.position, Pale, 1.4f, 12, false);
                Bones.Shed(t, P(w.Side * 4f, 3f, 5f));
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
            Bones.Jolt(1f);
        }

        // ---------------------------------------------------------------- how it ends

        void PoseDead(float dt)
        {
            sag += dt;
            CoreOpen = false;
            foreach (Wing w in wings)
            {
                w.Cowl.Aim = 110f;
                // Open, wide, and then nothing holding them.
                float fall = Mathf.Clamp01((sag - (w.Side < 0f ? 1.1f : 1.6f)) / 1.2f);
                w.Arm.Reach = P(w.Side * (15.4f - 4f * fall), 5f - 11f * fall * fall, -1f - 2f * fall);
                w.Arm.Elbow = P(w.Side * 0.2f, 1f, 0f);
                w.Arm.Wrist = P(20f * fall, 0f, 0f);
                for (int k = 0; k < Plates; k++) w.Fan[k].Aim = Mathf.Lerp(40f + 34f * k, 90f, fall);
            }
            body.Lean = P(16f * Tunnel.EaseInOut((sag - 1.4f) / 2f), 0f, 9f * Tunnel.EaseInOut((sag - 1.8f) / 2f));
            float drop = Mathf.Max(0f, sag - 1.6f);
            body.Shift = P(0f, -1.6f * drop * drop, 0.6f * sag);
        }

        /// <summary>The wings fall open and every sound it was holding comes back together, and after them only breathing.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            hush = 0f;
            Effects.I.Burst(CentrePos, Pale, 3f, 26, false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            AudioHub.I.Play(Sfx.Warning, 0.9f, 1.2f);
            for (int i = 0; i < 12; i++)
            {
                AudioHub.I.Play(i % 3 == 0 ? Sfx.Boom : i % 3 == 1 ? Sfx.Ping : Sfx.Shot, 1f - 0.06f * i, 0.6f + 0.07f * i);
                Effects.I.Sparks(CentrePos + Random.insideUnitSphere * 2.5f, i % 2 == 0 ? Pale : Rose, 6);
                Juice.I.Shake(0.1f);
                yield return Wait(0.07f);
            }
            for (int i = 0; i < 2; i++)
            {
                AudioHub.I.Play(Sfx.WallPass, 1f, 0.42f);
                yield return Wait(0.62f);
                AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.3f);
                yield return Wait(0.72f);
            }
            Blast(5f);
        }
    }

    /// <summary>Where the Hush heard you: a pale light on the ring that only swells, with no blink and no sound, until the blade is in it.</summary>
    public sealed class HushStroke : Standing
    {
        const float Half = 0.17f, Told = 0.27f;         // what the blade itself takes up; and as far as a whole ship has to keep off it
        MeshRenderer mark, glow;
        float at;
        Color color;

        public static HushStroke Create(Transform parent, float angle, float warn, float hold, Color c)
        {
            var h = New<HushStroke>(parent, "Hush Stroke", warn, hold, true);
            h.at = Tunnel.Wrap(angle); h.color = c;
            h.mark = MeshKit.Child(h.transform, "Echo", MeshKit.Arc(0.93f, 1.07f, -Told, Told * 2f, 10, 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.5f), new Vector3(0f, 0f, h.at * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>();
            h.glow = Signals.Light(h.transform, "Echo light", Look.HaloCard, Tunnel.Ring(h.at) + Vector3.forward * 0.6f, 5f);
            h.Draw(0f);
            return h;
        }

        protected override bool Covers(Vector2 p, float hull, float time)
        {
            float r = p.magnitude;
            return r > 0.62f && r < 1.4f && Mathf.Abs(Tunnel.Delta(at, Mathf.Atan2(p.y, p.x))) < Half + hull / Mathf.Max(0.3f, r);
        }

        /// <summary>The pilot is told of the whole ship's width, wings and all.</summary>
        public override bool Threatens(float angle, float within) => Age + within > LiveFrom - 0.1f && Age < LiveTo + 0.25f && Mathf.Abs(Tunnel.Delta(at, angle)) < Told + 0.07f;

        protected override void Draw(float dt)
        {
            float k = Warned01, left = 1f - Left01;
            Signals.Tint(mark, color * (Mathf.Lerp(0.15f, 1.1f, k * k) * left));
            Signals.Tint(glow, color * (Mathf.Lerp(0.1f, 0.8f, k) * left));
            glow.transform.localScale = Vector3.one * Mathf.Lerp(6f, 3.4f, k);
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }
}
