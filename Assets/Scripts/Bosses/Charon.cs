using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 57, THE CATACOMBS: CHARON (RSG-T135), a tall gilded funeral warship with a domed bow and twelve gun casemates round it, the crews that
    /// served them still standing at their stations, and eight long sweeps down her sides that keep the stroke. At every stroke another casemate opens and
    /// its gun does not stop. When three slices are left the first of them runs dry, straight across the ring from where you have been driven, and
    /// through it the vault is bare.
    /// </summary>
    public sealed partial class Charon : KitBoss
    {
        const int Ports = 12, Sweeps = 4;
        const float Slice = Tunnel.TwoPi / Ports;
        static readonly Color Fire = new Color(1f, 0.6f, 0.24f), Lamplight = new Color(1f, 0.72f, 0.4f);

        sealed class Casemate { public Transform In, Gun, Muzzle; public Skeleton.Hinge Door; public MeshRenderer Light; public Skeleton.Spring Out; public float Angle, Lit; public bool Open, Fires, Dry, Dark; }
        sealed class Sweep { public Skeleton.Hinge Swing, Dip, Blade; public float Side; public int N; }

        /// <summary>The vault is seen only down the casemate that has run dry, so only from its own slice of the ring.</summary>
        sealed class Through : Lock
        {
            internal float At;
            internal bool Bare;
            public override bool Open(Part p) => Bare;
            public override float StandAt(Part p, KitBoss boss, ref bool roll)
            {
                if (!Bare) return float.NaN;
                PlayerShip ship = ((Charon)boss).G.Player;
                float off = Mathf.Abs(Tunnel.Delta(ship.Angle, At));
                roll = off > 2.4f && !ship.Rolling && ship.RollReady01 >= 1f;
                return off > 1.4f && !ship.Rolling ? ship.Angle : At;       // a roll across, never round through the guns
            }
        }

        readonly Casemate[] ports = new Casemate[Ports];
        readonly List<Sweep> sweeps = new List<Sweep>();
        readonly Transform[] drives = new Transform[4];
        readonly Through vault = new Through();
        Skeleton.Float keel;
        Transform rig, bow, ship, seat, canopy, front, rear;
        readonly Transform[] lanterns = new Transform[4];
        readonly Skeleton.Hinge[] petals = new Skeleton.Hinge[6];
        PortFire guns;
        float stroke, strokeTo;

        protected override float Uptime => 0.24f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 3f;
            Material gilt = Skins.Of(Surface.Plate, new Color(0.5f, 0.34f, 0.1f), 3f, 0.09f), old = Skins.Of(Surface.Plate, new Color(0.3f, 0.19f, 0.07f), 2.4f, 0.06f), black = Skins.Of(Surface.Plate, new Color(0.055f, 0.045f, 0.04f), 2.4f, 0.04f), steel = Skins.Of(Surface.Plate, new Color(0.2f, 0.19f, 0.18f), 1.8f, 0.05f);
            rig = NewNode("Rig");
            // She lies nose on to you; the dome is built facing you, so its angles are the ring's.
            ship = Joint(rig, "Ship", P(0f, 0f, 5.4f), P(0f, 180f, 0f));
            Refit.Ship(ship, "GalacticLeopard", 5, 16f, 2f, new Color(1f, 0.76f, 0.4f), t =>
            {
                Of("GalacticLeopard_Main_Storage", gilt).Fill(5f, 5.4f, 8f).Put(t, P(0f, 0f, 1.5f));
                Of("GalacticLeopard_Main_Engine", old).Fill(5.4f, 5f, 6f).Put(t, P(0f, 0f, -5f));
            });
            BuildCanopy(gilt, old, black);
            BuildDome(gilt, old, black);
            for (int i = 0; i < Ports; i++) BuildPort(i, gilt, old, black, steel);
            for (int e = -1; e <= 1; e += 2) for (int n = 0; n < Sweeps; n++) BuildSweep(e, n, gilt, old, black);
            for (int k = 0; k < 4; k++) drives[k] = Exhaust.Make(ship, 0.55f, 3.4f, new Color(1f, 0.66f, 0.34f), P(k % 2 * 2f - 1f, k / 2 * 1.6f - 0.8f, -7.9f), Quaternion.identity);
            keel = Bones.Hang(rig, 0.6f, 0.85f);
            keel.Breath = 0.16f;
            keel.Roll = 0.5f;
            Heart("Vault", 100, new Color(1f, 0.86f, 0.55f), 0.1f);
            seat = Joint(bow, "Seat", P(0f, 0f, 0.6f));
            Bit(Core.T, "Lamp", Turned("charon reactor", 16, -0.5f, 0f, -0.46f, 0.3f, -0.2f, 0.42f, 0.3f, 0.42f, 0.4f, 0f), Look.Lit(Color.black));
            for (int k = 0; k < 4; k++) Bit(Core.T, "Cage", Turned("charon cage", 14, -0.05f, 0.4f, -0.05f, 0.5f, 0.05f, 0.5f, 0.05f, 0.4f), steel, P(0f, 0f, -0.36f + 0.2f * k));
            Ride(Core, seat);
            Guard(vault, Core);
            CoreOpen = true;
            BuildSecond();
        }

        /// <summary>What marks her for a hearse: a tall pointed canopy on ribs over the hull, a black pall drawn over it, and a lantern at each corner.</summary>
        void BuildCanopy(Material gilt, Material old, Material black)
        {
            Transform c = canopy = Joint(rig, "Canopy", P(0f, 1.6f, 5f));
            for (int k = 0; k < 5; k++)
            {
                float z = -4f + 2.1f * k, high = 3.6f + 0.5f * k, next = high + 0.5f;
                Bit(c, "Finial", Turned("charon finial", 8, 0f, 0.2f, 0.3f, 0.3f, 0.5f, 0.12f, 1.5f, 0f), old, P(0f, high * 1.12f, z), P(-90f, 0f, 0f));
                for (int e = -1; e <= 1; e += 2)
                {
                    int s = e;
                    Bit(c, "Rib", Foundry.Rod("charon rib" + k + e, 7, 0.24f, 0.2f, P(2.5f * e, 0f, z), P(2.7f * e, high * 0.45f, z), P(1.5f * e, high * 0.85f, z), P(0f, high * 1.12f, z)), gilt);
                    if (k == 4) continue;
                    Bit(c, "Pall", Foundry.Sheet("charon pall" + k + e, 6, 4, (u, v) => { float h = Mathf.Lerp(high, next, v), sag = 0.22f * Mathf.Sin(v * Mathf.PI); return P(s * (2.6f * Mathf.Cos(u * Mathf.PI * 0.5f) - sag * 0.4f), h * (0.34f + 0.76f * Mathf.Sin(u * Mathf.PI * 0.5f)) - sag, z + 2.1f * v); }, (u, v) => 0.08f), black);
                }
            }
            Bit(c, "Ridge", Foundry.Rod("charon ridge", 6, 0.16f, 0.16f, P(0f, 4f, -4f), P(0f, 6.25f, 4.4f)), gilt);
            Kitbash.Join(c);
            for (int k = 0; k < 4; k++)
            {
                Transform t = lanterns[k] = Joint(rig, "Lantern", P(k % 2 == 0 ? -2.9f : 2.9f, 2.9f + k / 2 * 1.4f, k / 2 == 0 ? 0.7f : 9.4f));
                Bit(t, "Frame", Turned("charon lantern", 6, -0.6f, 0f, -0.5f, 0.4f, -0.4f, 0.4f, -0.4f, 0.12f, 0.4f, 0.12f, 0.4f, 0.44f, 0.6f, 0.34f, 1f, 0f), old, default, P(-90f, 0f, 0f));
                Signals.Tint(Signals.Light(t, "Flame", Look.HaloCard, P(0f, 0f, -0.45f), 1.9f), Lamplight * 0.8f);
            }
        }

        /// <summary>The dome of her bow: a stepped drum behind the casemates, ribs between them and a shut iron flower in the middle.</summary>
        void BuildDome(Material gilt, Material old, Material black)
        {
            bow = Joint(rig, "Bow", P(0f, 0f, -2.6f));
            // The rim with its ribs is one wheel and the drum behind it another: it is there that she comes apart (RSG-T313).
            Transform d = rear = Joint(bow, "Dome", Vector3.zero), f = front = Joint(bow, "Rim", Vector3.zero);
            Bit(d, "Drum", Turned("charon drum", 36, -3.4f, 2.4f, -3f, 3.9f, -1.6f, 4.15f, -1.3f, 4.15f, -1.2f, 3.9f, -0.7f, 3.8f, -0.6f, 0f), old, default, P(0f, 180f, 0f));
            Bit(f, "Shell", Turned("charon shell", 36, -0.7f, 3.55f, -0.8f, 3.95f, 0.4f, 3.9f, 0.4f, 3.4f, -0.7f, 3.55f), gilt);
            Bit(d, "Crown", Turned("charon crown", 24, -0.4f, 1.62f, 1.1f, 1.5f, 1.5f, 1.05f, 1.9f, 0.55f, 2.05f, 0f), gilt, P(0f, 0f, -0.5f), P(0f, 180f, 0f));
            for (int k = 0; k < 3; k++) Bit(f, "Moulding", Turned("charon moulding" + k, 36, -0.1f, 3.9f, -0.1f, 4.35f - 0.1f * k, 0.1f, 4.35f - 0.1f * k, 0.1f, 3.9f), gilt, P(0f, 0f, -0.2f + 0.7f * k));
            for (int k = 0; k < Ports; k++)
            {
                float a = (k + 0.5f) * Slice;
                Bit(f, "Rib", Foundry.Rod("charon dome rib", 6, 0.17f, 0.12f, P(3.95f, 0f, 0.5f), P(3.7f, 0f, -0.9f), P(2.7f, 0f, -1.75f), P(1.5f, 0f, -2f)), gilt, default, Refit.Spoke(a));
                Bit(f, "Stud", Turned("charon stud", 8, -0.1f, 0f, 0f, 0.2f, 0.3f, 0.14f, 0.4f, 0f), old, Forge.Polar(a, 3.75f, -1f), P(0f, 180f, 0f));
            }
            Kitbash.Join(d);
            Kitbash.Join(f);
            Vector3 pin = P(1.5f, 0f, -1.9f);
            for (int k = 0; k < 6; k++)
            {
                Transform q = Joint(Joint(d, "Petal seat", default, P(0f, 0f, k * 60f)), "Petal", pin);
                Bit(q, "Petal", Foundry.Sheet("charon petal", 4, 4, (u, v) => { float b = (u - 0.5f) * 1.02f * (1f - 0.6f * v), r = Mathf.Lerp(1.5f, 0.2f, v); return P(r * Mathf.Cos(b), r * Mathf.Sin(b), -1.9f - 0.8f * Mathf.Sin(v * 1.5f)) - pin; }, (u, v) => 0.09f), k % 2 == 0 ? black : old);
                petals[k] = Bones.Bend(q, Vector3.down, -1f, 128f, 3.2f, 0.6f);
            }
        }

        /// <summary>One casemate: a box open at the front with two of its crew standing in it, the gun on a slide between them, a lamp, and a heavy door
        /// hung from its outer edge.</summary>
        void BuildPort(int i, Material gilt, Material old, Material black, Material steel)
        {
            float a = i * Slice;
            Transform frame = Joint(Joint(bow, "Casemate", Forge.Polar(a, 2.75f, -1.25f), Refit.Spoke(a)), "Frame", Vector3.zero, P(0f, -26f, 0f));
            var p = ports[i] = new Casemate { Angle = a, In = frame };
            Transform box = Joint(frame, "Box", Vector3.zero);
            Bit(box, "Case", MeshKit.Keep("charon case", () => new Sculpt().Box(P(0.86f, 0f, 0.35f), P(0.14f, 1.36f, 1.1f)).Box(P(-0.86f, 0f, 0.35f), P(0.14f, 1.1f, 1.1f)).Box(P(0f, 0.6f, 0.35f), P(1.7f, 0.12f, 1.1f)).Box(P(0f, -0.6f, 0.35f), P(1.7f, 0.12f, 1.1f)).Box(P(0f, 0f, 0.92f), P(1.8f, 1.3f, 0.1f)).Done("case")), old);
            Bit(box, "Sill", Foundry.Rod("charon sill", 6, 0.09f, 0.09f, P(0.86f, 0.62f, -0.2f), P(-0.86f, 0.52f, -0.2f), P(-0.86f, -0.52f, -0.2f), P(0.86f, -0.62f, -0.2f), P(0.86f, 0.62f, -0.2f)), gilt);
            Material cloth = Look.Lit(new Color(0.045f, 0.06f, 0.11f), 0.12f), skin = Look.Lit(new Color(0.34f, 0.31f, 0.28f), 0.15f), trim = Look.Lit(new Color(0.5f, 0.4f, 0.2f), 0.2f);
            for (int e = -1; e <= 1; e += 2)
            {
                // Feet to the middle of the ship, facing out over the gun: a long coat, a cap, arms at the sides.
                Transform m = Joint(box, "Crew", P(-0.62f, 0.4f * e, 0.42f), P(0f, 0f, -90f));
                Bit(m, "Coat", Turned("charon coat", 9, 0f, 0.17f, 0.42f, 0.13f, 0.72f, 0.17f, 0.8f, 0.08f, 0.8f, 0f), cloth, default, P(-90f, 0f, 0f));
                Bit(m, "Head", MeshKit.Ico(0.085f, 1), skin, P(0f, 0.9f, 0f));
                Bit(m, "Cap", Turned("charon cap", 9, 0f, 0.09f, 0.05f, 0.12f, 0.08f, 0f), cloth, P(0f, 0.94f, 0f), P(-90f, 0f, 0f));
                Bit(m, "Belt", Turned("charon belt", 9, -0.02f, 0.14f, -0.02f, 0.155f, 0.02f, 0.155f, 0.02f, 0.14f), trim, P(0f, 0.42f, 0f), P(-90f, 0f, 0f));
                for (int k = -1; k <= 1; k += 2) Bit(m, "Arm", Foundry.Rod("charon arm" + k, 5, 0.045f, 0.035f, P(0.17f * k, 0.7f, 0f), P(0.2f * k, 0.5f, -0.02f), P(0.16f * k, 0.32f, -0.05f)), cloth);
            }
            Kitbash.Join(box);
            p.Light = Signals.Light(frame, "Light", Look.HaloCard, P(0.1f, 0f, -0.05f), 1.5f);
            p.Gun = Joint(frame, "Gun", P(0f, 0f, 0.7f));
            Bit(p.Gun, "Breech", Foundry.Hull("charon breech", Rib(-0.5f, 0.42f, 0.42f, 0.1f), Rib(0.1f, 0.5f, 0.5f, 0.12f)), steel);
            Bit(p.Gun, "Barrel", Turned("charon barrel", 12, 0f, 0.2f, 0.9f, 0.16f, 0.95f, 0.24f, 1.25f, 0.24f, 1.25f, 0.13f, 0.9f, 0.1f, 0.9f, 0f), black, P(0f, 0f, -0.35f), P(0f, 180f, 0f));
            Kitbash.Join(p.Gun);
            p.Muzzle = Joint(p.Gun, "Muzzle", P(0f, 0f, -1.65f));
            // The door swings up off the sill about its outer edge.
            Transform door = Joint(frame, "Door", P(0.92f, 0f, -0.28f));
            Bit(door, "Leaf", Foundry.Hull("charon door", Rib(-0.09f, 1.8f, 1.2f, 0.2f), Rib(0.05f, 1.86f, 1.26f, 0.2f)), gilt, P(-0.94f, 0f, 0f));
            Bit(door, "Boss", Turned("charon door boss", 12, -0.02f, 0f, 0f, 0.42f, 0.1f, 0.36f, 0.16f, 0.16f, 0.22f, 0f), old, P(-0.94f, 0f, -0.08f), P(0f, 180f, 0f));
            for (int e = -1; e <= 1; e += 2) Bit(door, "Strap", MeshKit.Box(P(1.7f, 0.12f, 0.07f)), old, P(-0.9f, 0.36f * e, -0.12f));
            Knuckle(door, 0.5f, 0.12f, steel);
            Kitbash.Join(door);
            p.Door = Bones.Bend(door, Vector3.up, -132f, 2f, 2.2f, 0.62f);
        }

        /// <summary>One of the sweeps she is rowed by: a loom out of the hull, a long shaft from its elbow and a broad thin blade.</summary>
        void BuildSweep(int e, int n, Material gilt, Material old, Material black)
        {
            Transform root = Joint(rig, "Sweep root", P(2.3f * e, -0.6f - 0.25f * n, 1.6f + 1.9f * n), P(0f, e > 0 ? 0f : 180f, 0f)), a = Joint(root, "Loom", Vector3.zero), dip = Joint(a, "Dip", Vector3.zero), b = Joint(dip, "Blade", P(3.9f, 0f, 0f));
            Knuckle(a, 0.6f, 0.36f, old);
            Transform one = Joint(dip, "Works", Vector3.zero), two = Joint(b, "Works", Vector3.zero);
            Bit(one, "Shaft", Foundry.Rod("charon loom", 8, 0.2f, 0.13f, Vector3.zero, P(1.5f, 0.12f, 0f), P(3.9f, 0f, 0f)), black);
            for (int k = 0; k < 4; k++) Bit(one, "Ferrule", Turned("charon ferrule", 10, -0.09f, 0.1f, -0.09f, 0.25f, 0.09f, 0.25f, 0.09f, 0.1f), gilt, P(0.7f + 0.95f * k, 0.09f, 0f), P(0f, 90f, 0f));
            Knuckle(two, 0.24f, 0.2f, old);
            Bit(two, "Neck", Foundry.Rod("charon neck", 7, 0.12f, 0.08f, Vector3.zero, P(2.7f, 0f, 0f)), black);
            Bit(two, "Leaf", Foundry.Sheet("charon leaf", 7, 4, (u, v) => { float w = 0.2f + 0.95f * Mathf.Sin((0.12f + 0.8f * u) * Mathf.PI); return P(0.6f + 3f * u, 0.12f * Mathf.Sin(v * Mathf.PI), (v - 0.5f) * w * 1.5f); }, (u, v) => 0.07f), gilt);
            Kitbash.Join(one); Kitbash.Join(two);
            sweeps.Add(new Sweep { Side = e, N = n, Swing = Bones.Bend(a, Vector3.up, -46f, 46f, 1.3f, 0.8f), Dip = Bones.Bend(dip, Vector3.forward, -50f, 34f, 1.4f, 0.8f), Blade = Bones.Bend(b, Vector3.forward, -48f, 30f, 1.2f, 0.72f) });
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            if (guns == null || guns.Dead) G.AddHazard(guns = PortFire.Create(G.HazardRoot, Ports, Fire, i => ports[i].Muzzle.position, () => State == St.Fight && Form == 1));
            float beat = Halved ? 0.74f : 0.9f;
            // The three slices that will be left, and the order: the one straight across first, then in from both sides of it.
            int first = UnityEngine.Random.Range(0, Ports), lean = UnityEngine.Random.value < 0.5f ? 1 : -1;
            var order = new List<int> { first };
            for (int k = 1; k <= 4; k++) { order.Add((first + lean * k + Ports) % Ports); order.Add((first - lean * k + Ports) % Ports); }
            for (int n = 0; n < order.Count; n++)
            {
                strokeTo += 1f;
                AudioHub.I.Play(Sfx.Boom, 0.55f, 0.38f);
                StartCoroutine(Run(order[n], Mathf.Max(0.95f, beat)));
                if (n % 3 == 1) StartCoroutine(AimedBurst(() => bow.TransformPoint(P(0f, 0f, -2.8f)), Halved ? 3 : 2, 0.18f, 13.5f, () => State != St.Fight));
                yield return Wait(beat);
            }
            yield return Wait(0.55f);

            // The first runs dry. Its gun drops back, and there is nothing between you and the vault.
            RunDry(first);
            Transform mount = ports[first].In.parent;
            vault.At = ports[first].Angle;
            seat.localPosition = mount.localPosition + P(0f, 0f, 1.6f);
            vault.Bare = true;
            AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.5f);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                seat.localPosition = mount.localPosition + P(0f, 0f, Mathf.Lerp(1.6f, 0.4f, Tunnel.EaseOut(t / 0.4f)));
                yield return null;
            }
            yield return Wait(Halved ? 2.2f : 2.6f);
            // Then the rest, in the order they were opened.
            for (int n = 1; n < order.Count; n++) { RunDry(order[n]); yield return Wait(0.3f); }
            yield return Wait(0.3f);
            vault.Bare = false;
            foreach (Casemate p in ports) p.Open = p.Fires = p.Dry = false;
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.35f);
            yield return Wait(1f);
        }

        /// <summary>A door goes up, the gun runs out, and once the warning is over it does not stop.</summary>
        IEnumerator Run(int i, float warn)
        {
            ports[i].Open = true;
            guns.Warn(i, warn);
            yield return Wait(warn);
            ports[i].Fires = Form == 1 && !ports[i].Dry;
        }

        void RunDry(int i)
        {
            Casemate p = ports[i];
            p.Fires = false; p.Dry = true;
            guns.Stop(i);
            p.Door.Kick(-160f);
            Effects.I.Burst(p.Muzzle.position, new Color(0.2f, 0.18f, 0.16f), 0.7f, 6, false);
            AudioHub.I.Play(Sfx.Hit, 0.5f, 0.55f);
        }

        protected override void OnHalved()
        {
            keel.Kick(P(0f, 0.6f, 3f), P(10f, 0f, 12f));
            foreach (Sweep s in sweeps) if (s.N == 1 && s.Side > 0f) { s.Dip.Limp = s.Blade.Limp = true; s.Dip.Droop = -44f; s.Blade.Droop = -30f; }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.7f);
            Juice.I.Shake(0.4f);
        }

        // ---------------------------------------------------------------- how she moves

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying;
            if (State == St.Fight) stroke = Mathf.MoveTowards(stroke, strokeTo, dt * 1.35f);
            else if (!dying) strokeTo = stroke += dt * 0.7f;        // she rows in
            float turn = stroke * Tunnel.TwoPi;
            keel.Lean = P(2f * Mathf.Sin(turn), 3f * Mathf.Sin(FightTime * 0.3f), 2f * Mathf.Sin(FightTime * 0.41f));
            keel.Shift = P(0f, 0.12f * Mathf.Sin(turn), -0.35f * Mathf.Sin(turn - 0.6f));
            if (Form == 1 || dying) foreach (Sweep s in sweeps)
            {
                // Forward high, down, a long pull, and out, each a little after the one ahead of it.
                float at = turn - s.N * 0.35f;
                s.Swing.Aim = dying ? 0f : s.Side * 26f * Mathf.Cos(at);
                s.Dip.Aim = dying ? -12f : -8f - 17f * Mathf.Sin(at);
                s.Blade.Aim = dying ? 4f : -8f - 14f * Mathf.Sin(at - 0.6f);
            }
            foreach (Casemate p in ports)
            {
                p.Door.Aim = p.Open ? -122f : 0f;
                float shake = p.Fires && !dying ? 0.2f * Mathf.Abs(Mathf.Sin(Time.time * 26f + p.Angle * 7f)) : 0f;
                p.Out.Tick(p.Dry || !p.Open || dying ? 0f : 1f, 2.4f, 0.6f, dt);
                p.Gun.localPosition = P(p.Dry ? -0.18f * (1f - p.Out.At) : 0f, 0f, 0.62f - 0.8f * p.Out.At + shake);
                p.Gun.localRotation = Quaternion.Euler(0f, p.Dry ? 16f * (1f - p.Out.At) : 0f, 0f);
                p.Lit = Mathf.MoveTowards(p.Lit, p.Open && !p.Dark ? 1f : 0f, dt * 2.6f);
                p.Light.enabled = p.Lit > 0.01f;
                Signals.Tint(p.Light, (p.Dry && !dying ? Color.white : Lamplight) * (p.Lit * (dying ? 0.7f : p.Dry ? 0.9f : 0.55f)));
            }
            foreach (Transform d in drives) d.localScale = Vector3.one * (dying ? 0.25f : 0.85f + 0.12f * Mathf.Sin(turn));
        }

        protected override IEnumerator Die()
        {
            // The guns stop. All the doors go up at once on the crews in their rows; then a lamp at a time goes out.
            vault.Bare = false;
            foreach (Casemate p in ports) { p.Fires = p.Open = p.Dark = false; p.Dry = true; }
            Vfx.I.Fireball(bow.position, 1.8f, Fire);
            yield return Wait(0.9f);
            foreach (Casemate p in ports) { p.Open = true; p.Door.Kick(-120f); }
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.4f);
            AudioHub.I.DuckMusic(true);
            yield return Wait(2f);
            for (int n = 0; n < Ports; n++)
            {
                ports[(n * 5 + 3) % Ports].Dark = true;
                AudioHub.I.Play(Sfx.Flick, 0.4f, 0.5f - 0.02f * n);
                yield return Wait(0.17f);
            }
            AudioHub.I.DuckMusic(false);
            foreach (Sweep s in sweeps) { s.Swing.Limp = s.Dip.Limp = s.Blade.Limp = true; s.Dip.Droop = -46f; s.Blade.Droop = -34f; }
            yield return GoDark(1.4f);
            yield return FallAway(2.4f);
            HideAll();
            yield return Wait(0.3f);
        }
    }

    /// <summary>
    /// Guns that don't stop (RSG-T135): each fills its own slice of the ring for as long as it is served. A slice is marked before its gun speaks, and a
    /// roll goes through any of them, so being driven into the last clear ones is never the end of it.
    /// </summary>
    public sealed class PortFire : Hazard
    {
        const int Tracers = 9;
        sealed class Gun { public float Angle, Warning = -1f, Power, Ends; public bool Fires; public MeshRenderer Mark, Flash; public readonly MeshRenderer[] Beam = new MeshRenderer[3], Shot = new MeshRenderer[Tracers]; }

        Gun[] guns;
        Func<int, Vector3> from;
        Func<bool> on;
        Color color;
        float age, half;

        public static PortFire Create(Transform parent, int count, Color color, Func<int, Vector3> from, Func<bool> on)
        {
            var b = new GameObject("PortFire").AddComponent<PortFire>();
            b.transform.SetParent(parent, false);
            b.color = color; b.from = from; b.on = on; b.half = Mathf.PI / count;
            b.guns = new Gun[count];
            for (int i = 0; i < count; i++)
            {
                var g = b.guns[i] = new Gun { Angle = i * Tunnel.TwoPi / count };
                g.Mark = MeshKit.Child(b.transform, "Mark", MeshKit.Arc(0.95f, 1.05f, -b.half, b.half * 2f, 4, 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, g.Angle * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>();
                for (int k = 0; k < 3; k++) g.Beam[k] = Signals.Light(b.transform, "Fire", Signals.Flare);
                for (int k = 0; k < Tracers; k++) g.Shot[k] = Signals.Light(b.transform, "Tracer", Signals.Bead);
                g.Flash = Signals.Light(b.transform, "Flash", Look.HaloCard);
            }
            b.Draw();
            return b;
        }

        internal void Warn(int i, float seconds) { guns[i].Warning = 0f; guns[i].Ends = seconds; AudioHub.I.Play(Sfx.Warning, 0.3f, 1.3f); }
        internal void Stop(int i) { guns[i].Fires = false; guns[i].Warning = -1f; }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            bool live = on(), any = false;
            foreach (Gun g in guns)
            {
                if (!live) { g.Fires = false; g.Warning = -1f; }
                if (g.Warning >= 0f && (g.Warning += dt) >= g.Ends) { g.Warning = -1f; g.Fires = true; AudioHub.I.Play(Sfx.Boom, 0.5f, 0.9f); }
                g.Power = Mathf.MoveTowards(g.Power, g.Fires ? 1f : 0f, dt * (g.Fires ? 9f : 4f));
                any |= g.Power > 0f;
            }
            Draw();
            Vector2 p = game.Player.Position;
            if (game.Player.Alive && p.magnitude > Tunnel.RingRadius * 0.45f)
                foreach (Gun g in guns) if (g.Fires && Mathf.Abs(Tunnel.Delta(g.Angle, Mathf.Atan2(p.y, p.x))) < half + 0.01f) { game.PlayerHit(); break; }
            if (!live && !any) Remove();
        }

        /// <summary>Lays a strip of light from a along to, its face turned to the camera.</summary>
        static void Lay(MeshRenderer r, Vector3 a, Vector3 to, float wide, float length)
        {
            r.transform.localPosition = a;
            r.transform.localRotation = Quaternion.LookRotation(to, Vector3.Cross(Vector3.Cross(a - Signals.Eye, to), to));
            r.transform.localScale = new Vector3(wide, 1f, length);
        }

        void Draw()
        {
            for (int i = 0; i < guns.Length; i++)
            {
                Gun g = guns[i];
                g.Mark.enabled = g.Warning >= 0f && Mathf.Repeat(g.Warning * Mathf.Lerp(4f, 11f, g.Warning / g.Ends), 1f) < 0.55f;
                bool show = g.Power > 0.01f;
                g.Flash.enabled = show;
                foreach (MeshRenderer r in g.Beam) r.enabled = show;
                foreach (MeshRenderer r in g.Shot) r.enabled = show;
                if (!show) continue;
                Vector3 a = from(i);
                for (int k = 0; k < 3; k++)
                {
                    // Three streams side by side, as wide together as the slice is where it crosses the ring.
                    Vector3 way = (Tunnel.Ring(g.Angle + (k - 1) * half * 0.62f) - a) * 1.45f;
                    Lay(g.Beam[k], a, way.normalized, 3.4f, way.magnitude);
                    Signals.Tint(g.Beam[k], color * (0.42f * g.Power * (0.8f + 0.2f * Mathf.Sin(age * 47f + i * 3f + k * 2f))));
                }
                for (int k = 0; k < Tracers; k++)
                {
                    float u = Mathf.Repeat(age * 2.7f + k / (float)Tracers + i * 0.13f, 1f);
                    Vector3 way = (Tunnel.Ring(g.Angle + ((k * 5 + i) % Tracers / (Tracers - 1f) * 2f - 1f) * half * 0.86f) - a) * 1.45f;
                    Lay(g.Shot[k], a + way * u, way.normalized, 0.42f, 2.6f);
                    Signals.Tint(g.Shot[k], Color.Lerp(color, Color.white, 0.55f) * (2.2f * g.Power * Mathf.Clamp01((1f - u) * 5f)));
                }
                g.Flash.transform.localPosition = a;
                g.Flash.transform.localScale = Vector3.one * (1.3f + 0.7f * Mathf.Abs(Mathf.Sin(age * 26f + i)));
                Signals.Tint(g.Flash, color * (1.3f * g.Power));
            }
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;

        public override bool Threatens(float angle, float within)
        {
            foreach (Gun g in guns) if ((g.Fires || g.Warning >= 0f && g.Ends - g.Warning < within) && Mathf.Abs(Tunnel.Delta(g.Angle, angle)) < half + 0.05f) return true;
            return false;
        }

        void OnDestroy() => Brine.Release(gameObject);
    }
}
