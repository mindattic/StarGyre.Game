using System;
using System.Collections;
using UnityEngine;
using static StarGyre.Machining;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 77, FLYWHEEL: a pinwheel dreadnought (RSG-T139). A heavy hull with a wheel on its bow, six swept blades of plate, each with a
    /// warhead as big as a frigate clamped to its tip to balance the one across from it. It throws them. With one gone the wheel is out of
    /// true: the whole ring swings to its heavy side, and the reactor glares out where the weight was, until it settles.
    /// </summary>
    public sealed class Maelstrom : KitBoss
    {
        const int Blades = 6;
        const float Tip = 6.7f, Kill = 1.05f;
        static readonly Color White = new Color(1f, 0.86f, 0.6f), Fuse = new Color(1f, 0.3f, 0.08f), Burn = new Color(1f, 0.6f, 0.25f);

        sealed class Blade
        {
            public Skeleton.Hinge Root, Mid;
            public Transform Node, Seat, Shutter, Gun;
            public GameObject Warhead;
            public Skeleton.Hinge[] Claws = new Skeleton.Hinge[2];
            public bool Armed = true;
            /// <summary>0 at the hub end of its rail, 1 home in the claws.</summary>
            public float Out = 1f, Door;
            public float A;
        }

        /// <summary>The hub can be hurt only from the side that has lost its weight, and only until the wheel is true again.</summary>
        sealed class Glare : Lock
        {
            public const float Half = 0.75f;
            public Func<float> At;
            public float Left;
            public override void Tick(float dt, KitBoss boss) => Left -= dt;
            public override bool Open(Part p) => Left > 0f && At != null;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Open(p) ? At() : float.NaN;
        }

        readonly Blade[] blades = new Blade[Blades];
        readonly Glare glare = new Glare();
        Skeleton.Float keel;
        Transform frame, rotor, heartSeat;
        Material hull, plate, steel, iron, hazard, dark;
        Tilt lean;
        float spin, speed = 34f, want = 34f, offAt, wobble;
        bool dying;

        protected override float Uptime => 0.4f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 3f;
            hull = Skins.Of(Surface.Plate, new Color(0.17f, 0.2f, 0.26f), 2.8f, 0.07f);
            plate = Skins.Of(Surface.Plate, new Color(0.31f, 0.35f, 0.42f), 2f, 0.08f);
            steel = Skins.Of(Surface.Plate, new Color(0.52f, 0.55f, 0.6f), 1.5f, 0.08f);
            iron = Skins.Of(Surface.Plate, new Color(0.08f, 0.09f, 0.11f), 2f, 0.04f);
            hazard = Skins.Of(Surface.Hazard, new Color(0.55f, 0.5f, 0.4f), 0.9f, 0.05f);
            dark = Look.Lit(new Color(0.03f, 0.022f, 0.018f));

            frame = NewNode("Dreadnought");
            frame.localRotation = Quaternion.Euler(10f, 180f, 0f);
            BuildShip();
            rotor = Node(frame, "Wheel", P(0f, 0f, 0.4f));
            BuildHub();
            for (int i = 0; i < Blades; i++) BuildBlade(i);
            keel = Bones.Hang(frame, 0.5f, 0.35f);
            keel.Breath = 0.16f; keel.Roll = 0.8f;
            Guard(glare, Core);
        }

        /// <summary>The hull behind, bow on, and what holds the wheel on its bow: a thrust collar and four braced rams.</summary>
        void BuildShip()
        {
            if (!Kitbash.Real || !(Fleet.Make(frame, "VoidWhale", 7, Livery.Blue, 17f, 0.6f) is Transform stock))
            {
                Transform h = Node(frame, "Hull", P(0f, 0.8f, -10.2f));
                Bit(h, "Body", Foundry.Hull("maelstrom hull", Rib(-8f, 3.4f, 3f, 0.7f), Rib(-5f, 5f, 4f, 0.9f), Rib(3f, 4f, 3.6f, 0.9f), Rib(8f, 2.4f, 2.4f, 0.6f)), hull);
                for (int s = -1; s <= 1; s += 2)
                {
                    Of("VoidWhale_Main_Wing", plate).Fill(3.4f, 0.8f, 5f).Mirror(s < 0).Put(h, P(s * 3.8f, 0f, -3f));
                    Works("VoidWhale_Parts_Thruster").Fill(1.8f, 1.8f, 3.6f).Put(h, P(s * 5.4f, 0f, -4.4f));
                }
                Kitbash.Join(h);
            }
            else stock.localPosition = P(0f, 0.8f, -10.2f);
            Transform c = Node(frame, "Bearing", P(0f, 0f, -1.4f));
            Bit(c, "Collar", Turned("maelstrom collar", 28, -1.4f, 0f, -1.4f, 1.5f, -0.6f, 2.3f, 0.5f, 2.5f, 0.8f, 2.2f, 0.8f, 0f), hull);
            Works("Cylinderical_WarpRing", 0.42f).Fill(5.6f, 5.6f, 0.8f).Put(c, P(0f, 0f, 0.2f));
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f;
                Bit(c, "Brace", Foundry.Rod("maelstrom brace" + k, 8, 0.24f, 0.3f, Forge.Polar(a, 2.5f, 0f), Forge.Polar(a, 2.9f, -1.6f), Forge.Polar(a, 2f, -4.4f)), k % 2 == 0 ? steel : plate);
                Works("Cylinderical_Joint").Fill(0.8f, 0.8f, 0.8f).Put(c, Forge.Polar(a, 2.55f, 0f));
            }
            Kitbash.Join(c);
        }

        /// <summary>The reactor in a cage at the wheel's middle; over it six shutters, one to a blade.</summary>
        void BuildHub()
        {
            Transform h = Node(rotor, "Hub");
            Bit(h, "Drum", Turned("maelstrom drum", 30, -0.8f, 0f, -0.8f, 1.9f, -0.5f, 2.2f, 0.5f, 2.2f, 0.9f, 1.95f, 0.9f, 1.62f, 0.2f, 1.5f, 0.2f, 0f), plate);
            Bit(h, "Rim", Turned("maelstrom hub rim", 30, 0.9f, 1.62f, 0.9f, 1.86f, 1.06f, 1.8f, 1.06f, 1.62f), steel);
            for (int k = 0; k < 12; k++) Bit(h, "Bolt", Turned("maelstrom bolt", 6, 0f, 0.13f, 0.16f, 0.11f, 0.16f, 0f), iron, Forge.Polar(k * Mathf.PI / 6f, 2.02f, 0.72f));
            for (int k = 0; k < 6; k++)
                Bit(h, "Cage", Foundry.Rod("maelstrom cage" + k, 6, 0.12f, 0.07f, Forge.Polar((k + 0.5f) * Mathf.PI / 3f, 1.56f, 0.8f), Forge.Polar((k + 0.5f) * Mathf.PI / 3f, 1.3f, 1.35f), Forge.Polar((k + 0.5f) * Mathf.PI / 3f, 0.62f, 1.7f), Forge.Polar((k + 0.5f) * Mathf.PI / 3f, 0.3f, 1.74f)), k % 2 == 0 ? steel : iron);
            Bit(h, "Boss", Turned("maelstrom hub boss", 14, 1.58f, 0f, 1.58f, 0.42f, 1.8f, 0.4f, 1.92f, 0.26f, 1.92f, 0f), steel);
            Kitbash.Join(h);
            heartSeat = Node(rotor, "Heart Seat", P(0f, 0f, 0.75f));
            Heart("Reactor", 100, White, 0.62f);
            Ride(Core, heartSeat);
            for (int k = 0; k < 4; k++) Lamp(Core.T, Turned("maelstrom ring" + k, 24, -0.05f, 0.8f + 0.18f * k, 0.03f, 0.9f + 0.18f * k, 0.09f, 0.8f + 0.18f * k), P(0f, 0f, 0.42f - 0.2f * k));
            CoreOpen = true;
        }

        void BuildBlade(int i)
        {
            float a = i * Tunnel.TwoPi / Blades;
            Blade b = blades[i] = new Blade { A = a };
            Transform t = b.Node = Node(rotor, "Blade", On(a, 2.05f, 0f), Outward(a)), mid = Node(t, "Outer blade", P(0f, 2.25f, 0f));
            // Hull sections lapped over each other, swept back the way it turns away from.
            Of("Cylinderical_Joint", steel).Fill(1.1f, 1.1f, 1.3f).Put(t);
            Bit(t, "Spar", Foundry.Hull("maelstrom spar", Rib(-0.2f, 1.5f, 0.8f, 0.2f), Rib(1.1f, 1.75f, 0.72f, 0.24f), Rib(2.4f, 1.45f, 0.55f, 0.18f)), hull, Vector3.zero, P(-90f, 0f, 0f));
            Of("VoidWhale_Main_Ridge", plate).Fill(0.8f, 0.4f, 2f).Put(t, P(-0.1f, 1.1f, 0.42f), P(-90f, 0f, 0f));
            Bit(t, "Edge", Foundry.Hull("maelstrom edge", Rib(-0.1f, 0.3f, 0.24f, 0.06f), Rib(2.4f, 0.24f, 0.18f, 0.05f)), steel, P(0.86f, 0f, 0f), P(-90f, 0f, 0f));
            for (int k = 0; k < 3; k++) Of("SpaceExcalibur_Armor_02", k % 2 == 0 ? plate : hull).Fill(0.2f, 1.1f, 0.95f).Put(t, P(-0.55f, 0.35f + k * 0.8f, 0.34f), P(0f, -64f, 0f));
            Bit(t, "Rail", MeshKit.Box(P(0.22f, 2.2f, 0.14f)), iron, P(0.36f, 1.15f, 0.44f));
            Kitbash.Join(t, mid);

            Of("Cylinderical_Joint", steel).Fill(0.8f, 0.8f, 0.95f).Put(mid);
            Bit(mid, "Spar", Foundry.Hull("maelstrom outer spar", Rib(-0.1f, 1.3f, 0.5f, 0.16f), Rib(1.1f, 1.1f, 0.44f, 0.16f), Rib(2.1f, 0.6f, 0.34f, 0.1f)), plate, Vector3.zero, P(-90f, 0f, 0f));
            Of("SpaceExcalibur_Wing_01", hull).Fill(1.2f, 0.3f, 1.9f).Put(mid, P(-0.6f, 0.9f, 0f), P(-90f, 0f, 0f));
            Bit(mid, "Stripe", MeshKit.Box(P(0.5f, 0.3f, 0.06f)), hazard, P(0f, 1.45f, 0.26f));
            Kitbash.Join(mid);
            b.Seat = Node(mid, "Seat", P(0f, 2.55f, 0.1f), P(0f, 0f, -52f));
            b.Warhead = new GameObject("Warhead");
            b.Warhead.transform.SetParent(b.Seat, false);
            b.Warhead.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Dress(b.Warhead.transform);
            for (int s = 0; s < 2; s++)
            {
                Transform c = Node(b.Seat, "Claw", P(0f, (s * 2 - 1) * -0.55f - 0.2f, -0.2f));
                Bit(c, "Finger", Foundry.Rod("maelstrom claw" + s, 7, 0.17f, 0.1f, Vector3.zero, P(1.05f, 0f, 0.35f), P(1.25f, 0f, 1.05f), P(0.9f, 0f, 1.5f)), steel);
                Bit(c, "Finger b", Foundry.Rod("maelstrom claw b" + s, 7, 0.17f, 0.1f, Vector3.zero, P(-1.05f, 0f, 0.35f), P(-1.25f, 0f, 1.05f), P(-0.9f, 0f, 1.5f)), plate);
                b.Claws[s] = Bones.Bend(c, Vector3.right, -60f, 60f, 3f, 0.6f);
            }
            Transform gun = Node(mid, "Tip gun", P(-0.55f, 1.7f, 0.3f));
            Works("Bridge_TurretGun", 0.4f).Fill(0.36f, 0.36f, 1.3f).Put(gun, P(0f, 0f, 0.4f));
            b.Gun = Node(gun, "Muzzle", P(0f, 0f, 1.2f));

            b.Shutter = Node(rotor, "Shutter", On(a, 1.62f, 1.02f), Outward(a));
            Bit(b.Shutter, "Plate", Foundry.Sheet("maelstrom shutter", 5, 4, (u, v) =>
            {
                float turn = Mathf.Lerp(-0.53f, 0.53f, u), r = Mathf.Lerp(0.42f, 1.6f, v);
                return P(Mathf.Sin(turn) * r, Mathf.Cos(turn) * r - 1.62f, 0.85f - 0.3f * r * r);
            }, (u, v) => 0.12f), i % 2 == 0 ? hull : plate);
            Bit(b.Shutter, "Rib", Foundry.Rod("maelstrom shutter rib", 6, 0.1f, 0.05f, P(0f, 0f, 0.15f), P(0f, -0.6f, 0.6f), P(0f, -1.15f, 0.86f)), steel);
            Bit(b.Shutter, "Knuckle", Turned("maelstrom knuckle", 8, -0.4f, 0f, -0.4f, 0.13f, 0.4f, 0.13f, 0.4f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            Kitbash.Join(b.Shutter);
            b.Root = Bones.Bend(t, Vector3.forward, -40f, 40f, 1.5f, 0.5f);
            b.Mid = Bones.Bend(mid, Vector3.forward, -50f, 30f, 1.9f, 0.45f);
            b.Root.Snap(-10f); b.Mid.Snap(-26f);
        }

        /// <summary>A warhead, nose along +z, about three and a half long: a teardrop case in bands, fins, a fuse ring, and its motor.</summary>
        internal static void Dress(Transform on)
        {
            Material shell = Skins.Of(Surface.Plate, new Color(0.42f, 0.4f, 0.36f), 1.6f, 0.08f), iron = Skins.Of(Surface.Plate, new Color(0.09f, 0.09f, 0.1f), 1.6f, 0.05f), hazard = Skins.Of(Surface.Hazard, new Color(0.6f, 0.5f, 0.35f), 0.9f, 0.05f);
            Transform t = Node(on, "Case");
            Bit(t, "Shell", Turned("warhead shell", 22, -1.9f, 0f, -1.9f, 0.3f, -1.2f, 0.5f, -0.2f, 0.86f, 0.5f, 0.98f, 1f, 0.9f, 1.4f, 0.62f, 1.62f, 0.26f, 1.66f, 0f), shell);
            Bit(t, "Band", Turned("warhead band", 22, 0.28f, 0.9f, 0.3f, 1.03f, 0.62f, 1.03f, 0.64f, 0.9f), iron);
            Bit(t, "Stripe", Turned("warhead stripe", 22, -0.62f, 0.66f, -0.6f, 0.76f, -0.32f, 0.86f, -0.3f, 0.8f), hazard);
            for (int k = 0; k < 4; k++)
            {
                Transform f = Node(t, "Fin", Vector3.zero, P(0f, 0f, 45f + k * 90f));
                Bit(f, "Fin", Foundry.Hull("warhead fin", Rib(-0.9f, 0.1f, 0.5f, 0.03f), Rib(0f, 0.1f, 0.8f, 0.03f), Rib(0.5f, 0.06f, 0.3f, 0.02f)), iron, P(0f, 0.62f, -1.5f));
            }
            Bit(t, "Nozzle", Turned("warhead nozzle", 14, -2.3f, 0.3f, -2.3f, 0.42f, -1.7f, 0.3f), iron);
            Kitbash.Join(t);
            Bit(on, "Fuse", Turned("warhead fuse", 22, 1.02f, 0.9f, 1.04f, 0.94f, 1.12f, 0.88f, 1.12f, 0.8f), Look.Glow(Fuse, 2.2f));
        }

        // ---------------------------------------------------------------- how it moves

        float AngleOf(Blade b) => Tunnel.AngleOf(b.Seat.position - rotor.position);

        protected override void Pose(float dt)
        {
            speed = Mathf.MoveTowards(speed, want, dt * (want > speed ? 260f : 120f));
            spin = Mathf.Repeat(spin + speed * dt, 360f);
            wobble = Mathf.MoveTowards(wobble, glare.Left > 0f && !dying ? Mathf.Clamp01(glare.Left / 1.6f) : dying ? wobble : 0f, dt * 1.6f);
            // Out of true, its axle draws a cone, and the drawn side is the heavy one, across from the empty clamp.
            offAt += speed * dt;
            Vector3 lift = Quaternion.Euler(0f, 0f, offAt) * Vector3.up * wobble;
            rotor.localRotation = Quaternion.Euler(lift.y * 9f, lift.x * 9f, 0f) * Quaternion.Euler(0f, 0f, spin);
            rotor.localPosition = P(lift.x * 0.55f, lift.y * 0.55f, 0.4f);
            keel.Shift = P(-lift.x * 0.4f, -lift.y * 0.4f, 0f);
            if (!dying) keel.Lean = P(lift.y * -5f, lift.x * 5f, (speed - 34f) * -0.03f);
            float drag = Mathf.Clamp(speed / 160f, -0.4f, 1.6f);
            for (int i = 0; i < Blades; i++)
            {
                Blade b = blades[i];
                if (b.Node == null) continue;
                if (!b.Root.Limp) { b.Root.Aim = -8f - 9f * drag; b.Mid.Aim = -22f - 12f * drag; }
                bool gapes = glare.Left > 0f && glared == b;
                b.Door = Mathf.MoveTowards(b.Door, gapes || dying ? 1f : 0f, dt * 3.6f);
                if (b.Shutter != null) b.Shutter.localRotation = Quaternion.Euler(Outward(b.A)) * Quaternion.Euler(-112f * Tunnel.EaseInOut(b.Door), 0f, 0f);
                b.Warhead.SetActive(b.Armed || b.Out > 0.02f && b.Out < 1f);
                // A fresh one runs out along the rail from the hub and drops into the claws.
                float home = Tunnel.EaseInOut(b.Out);
                b.Warhead.transform.position = Vector3.Lerp(b.Node.TransformPoint(P(0f, -0.4f, -0.9f)), b.Seat.TransformPoint(P(0f, 0f, 0.7f)), home);
                b.Warhead.transform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, home);
                for (int s = 0; s < 2; s++) b.Claws[s].Aim = b.Armed && b.Out >= 1f ? 0f : (s * 2 - 1) * 26f;
            }
            if (lean != null && !lean.Dead && glared != null) lean.Low = Mathf.LerpAngle(lean.Low * Mathf.Rad2Deg, (AngleOf(glared) + Mathf.PI) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 2.2f)) * Mathf.Deg2Rad;
            heartSeat.localRotation = Quaternion.Euler(0f, 0f, FightTime * -90f);
        }
        Blade glared;

        protected override void OnHalved()
        {
            Bones.Jolt(1.6f);
            keel.Roll = 1.8f;
            Effects.I.Burst(rotor.position, White, 1.8f, 16, false);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.7f);
        }

        // ---------------------------------------------------------------- what it does

        Blade Nearest(float angle)
        {
            Blade best = null;
            foreach (Blade b in blades) if (b.Armed && b.Out >= 1f && (best == null || Mathf.Abs(Tunnel.Delta(AngleOf(b), angle)) < Mathf.Abs(Tunnel.Delta(AngleOf(best), angle)))) best = b;
            return best;
        }

        Slung Let(Blade b, float at, float fly)
        {
            b.Armed = false;
            b.Out = 0f;
            b.Root.Kick(260f); b.Mid.Kick(420f);
            Vector3 from = b.Seat.TransformPoint(P(0f, 0f, 0.7f)), swing = Vector3.Cross(Vector3.back, from - rotor.position).normalized;
            Effects.I.Burst(b.Seat.position, Burn, 1.1f, 10, false);
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.5f);
            Juice.I.Shake(0.3f);
            keel.Kick(P(-(from.x - rotor.position.x) * 0.3f, -(from.y - rotor.position.y) * 0.3f, 1f), P(0f, 0f, 14f));
            Slung s = Slung.Throw(G.HazardRoot, from, swing, at, fly, Kill, Burn);
            G.AddHazard(s);
            return s;
        }

        /// <summary>It runs up, the blade cocks back, and lets go at you; then it can't run true. Drag and glare together, until it settles.</summary>
        IEnumerator Heave(float settle)
        {
            want = 118f;
            Warn();
            yield return Wait(0.75f);
            float at = PlayerReady ? G.Player.Angle : 0f;
            // From the blade on the far side, so that it comes across the whole wheel and is long in the air.
            Blade b = Nearest(at + Mathf.PI * 0.7f);
            if (b == null) yield break;
            Slung s = Let(b, at, 1.15f);
            want = 26f;
            glared = b;
            glare.At = () => AngleOf(b);
            offAt = spin;
            wobble = 1f;
            glare.Left = settle;
            lean = Lean(AngleOf(b) + Mathf.PI, Halved ? 1.35f : 1.05f, settle, White);
            Juice.I.Kick(3f);
            yield return Until(s);
            // While it staggers, the guns on the blades go on firing as they come round.
            for (int k = 0; k < Mathf.FloorToInt((settle - 1.6f) / 0.32f); k++)
            {
                Blade g = blades[(k * 5 + 1) % Blades];
                if (PlayerReady) G.Shots.FireEnemy(g.Gun.position, G.Player.Angle + (k % 3 - 1) * 0.35f, 17f, 1.1f);
                AudioHub.I.Play(Sfx.Shot, 0.4f, 0.7f);
                yield return Wait(0.32f);
            }
            while (glare.Left > 0f) yield return null;
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.45f);
            want = 34f;
        }

        IEnumerator Rearm()
        {
            want = 34f;
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.6f);
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / 1.1f;
                foreach (Blade b in blades) if (!b.Armed) b.Out = Mathf.Clamp(t, 0.03f, 0.999f);
                yield return null;
            }
            foreach (Blade b in blades) { if (!b.Armed) b.Root.Kick(-60f); b.Armed = true; b.Out = 1f; }
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.5f);
        }

        protected override IEnumerator Round()
        {
            int throws = Halved ? 3 : 2;
            for (int k = 0; k < throws; k++) { yield return Heave(Halved ? 3.4f : 3.9f); yield return Wait(0.25f); }
            StartCoroutine(Rearm());
            yield return SpiralStream(Halved ? 26 : 18, 0.42f, 0.085f, 14f, () => blades[Random.Range(0, Blades)].Gun.position);
            yield return Wait(0.7f);
        }

        /// <summary>All six, one after another round the wheel, each to where its own blade points. Between any two there is room.</summary>
        protected override IEnumerator HalfTime()
        {
            yield return Rearm();
            AudioHub.I.Play(Sfx.Warning, 0.9f, 0.6f);
            want = 150f;
            yield return Wait(0.8f);
            float first = PlayerReady ? G.Player.Angle + 0.5f : 0f;
            Slung last = null;
            for (int k = 0; k < Blades; k++)
            {
                float at = first + k * Tunnel.TwoPi / Blades;
                Blade b = Nearest(at);
                if (b == null) break;
                last = Let(b, at, 1.25f);
                yield return Wait(0.3f);
            }
            // Bare all round and hardly turning: the longest look at the reactor there is.
            want = 14f;
            glared = blades[0];
            glare.At = () => PlayerReady ? G.Player.Angle : 0f;
            glare.Left = 4.2f;
            foreach (Blade b in blades) b.Door = 1f;
            yield return Until(last);
            while (glare.Left > 0f) { foreach (Blade b in blades) b.Door = 1f; yield return null; }
            yield return Rearm();
        }

        /// <summary>It runs up out of true, further out with every turn, tears off its own hub and goes tumbling into the dark with a piece of the hall; the bare reactor is left, and goes.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            glare.Left = 0f;
            glared = null;
            if (lean != null) lean.Remove();
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                want = speed = Mathf.Lerp(60f, 420f, t / 1.9f);
                wobble = Mathf.Lerp(0.4f, 2.1f, t / 1.9f);
                Juice.I.Shake(0.05f);
                if (Random.value < 0.3f) Effects.I.Sparks(rotor.position + (Vector3)Random.insideUnitCircle * 2.4f, White, 4);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.6f);
            Juice.I.Shake(0.8f);
            Transform wheel = Node(transform, "Loose wheel");
            wheel.position = rotor.position;
            foreach (Blade b in blades)
            {
                b.Root.Limp = b.Mid.Limp = true;
                b.Node.SetParent(wheel, true);
                b.Warhead.SetActive(b.Armed);
                Transform shutter = b.Shutter;
                b.Shutter = null;
                Bones.Shed(shutter, (Vector3)Random.insideUnitCircle * 5f + P(0f, 0f, -4f));
            }
            Vector3 go = P(Random.value < 0.5f ? -17f : 17f, 5f, 24f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                wheel.position += go * Time.deltaTime;
                wheel.Rotate(P(40f, 95f, 330f) * Time.deltaTime, Space.World);
                if (Random.value < 0.35f) Vfx.I.Fireball(wheel.position + Random.insideUnitSphere * 3f, 1.1f, Burn);
                yield return null;
            }
            // It meets the wall of the hall.
            Vfx.I.Fireball(wheel.position, 6f, Burn);
            Effects.I.Debris(wheel.position, new Color(0.4f, 0.34f, 0.3f), 24, 2.6f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.4f);
            Juice.I.Shake(0.6f);
            wheel.gameObject.SetActive(false);
            yield return Wait(0.7f);
            Blast(5f);
        }
    }

    /// <summary>A warhead let go from a turning wheel (RSG-T139): out along the way it was swinging, round in a curve, and down on one place on the ring and through it. Solid.</summary>
    public sealed class Slung : Standing
    {
        Vector3 from, bend, to, past;
        float radius, fly;
        Transform body;
        MeshRenderer mark;

        public static Slung Throw(Transform parent, Vector3 from, Vector3 swing, float angle, float fly, float radius, Color burn)
        {
            const float by = 0.5f;
            Slung s = New<Slung>(parent, "Slung Warhead", fly, by, true);
            s.from = from; s.to = Tunnel.Ring(angle); s.bend = from + swing * 9f + Vector3.back * 3f; s.fly = fly; s.radius = radius;
            s.past = (s.to - s.bend) * (2f / fly);
            s.body = Node(s.transform, "Body");
            Maelstrom.Dress(s.body);
            Exhaust.Make(s.body, 0.36f, 3.4f, burn, P(0f, 0f, -2.3f), Quaternion.identity);
            s.mark = Mark(s.transform, angle, radius / Tunnel.RingRadius + 0.08f);
            s.Draw(0f);
            return s;
        }

        protected override float LiveFrom => 0f;
        Vector3 At(float t)
        {
            float u = Mathf.Clamp01(t / fly);
            return Vector3.Lerp(Vector3.Lerp(from, bend, u), Vector3.Lerp(bend, to, u), u) + past * Mathf.Max(0f, t - fly);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            Vector3 c = At(at);
            float reach = radius + hull * Tunnel.RingRadius;
            // As long as it is, not only as wide.
            return (p * Tunnel.RingRadius - (Vector2)c).sqrMagnitude < reach * reach && Mathf.Abs(c.z) < 1.8f;
        }

        protected override void Draw(float dt)
        {
            Vector3 at = At(Age), way = At(Age + 0.02f) - At(Age - 0.02f);
            body.localPosition = at;
            if (way.sqrMagnitude > 0.000001f) body.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, Age * 200f);
            mark.enabled = Age < fly && Blink;
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.7f); Juice.I.Shake(0.25f); }
    }
}
