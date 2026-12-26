using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 58, STAINED VOID: SUNLANCE (RSG-T135), a slender black cruiser with twelve long jointed wings fanned out round her, a projector at the tip
    /// of each, in four colours by turns. The lens at her bow looks through one coloured glass after another; the colour it settles on is the colour whose
    /// three slices of the ring are about to fill with light as hard as stone. Between two colours there is nothing over the lens.
    /// </summary>
    public sealed class Sunlance : KitBoss
    {
        const int Wings = 12, Colours = 4;
        const float Slice = Tunnel.TwoPi / Wings;
        static readonly Color[] Hue = { new Color(1f, 0.16f, 0.24f), new Color(0.2f, 0.42f, 1f), new Color(1f, 0.66f, 0.1f), new Color(0.12f, 0.9f, 0.5f) };

        sealed class Wing { public Skeleton.Hinge Root, Knee, Wrist; public Transform Tip; public MeshRenderer Lamp, Halo; public readonly MeshRenderer[] Lines = new MeshRenderer[2]; public float Glow; public bool Shorn; }

        readonly Wing[] wings = new Wing[Wings];
        readonly Transform[] drives = new Transform[2];
        readonly bool[] called = new bool[Colours];
        Skeleton.Float keel;
        readonly MeshRenderer[,] glass = new MeshRenderer[Colours, 3];
        readonly float[] lit = new float[Colours];
        Transform rig, ship, collar, turret, seat;
        Timed bare;
        Skeleton.Spring sight, turn;
        float sightAt = 45f, turnAt, spread, sweep;
        int colour = -1;

        protected override float Uptime => 0.3f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body: bow along her own +z, turned to face you

        protected override void Build()
        {
            Body.Radius = 2.4f;
            Material black = Skins.Of(Surface.Plate, new Color(0.035f, 0.034f, 0.045f), 2.6f, 0.04f), graphite = Skins.Of(Surface.Plate, new Color(0.085f, 0.085f, 0.1f), 2f, 0.05f), steel = Skins.Of(Surface.Plate, new Color(0.2f, 0.2f, 0.23f), 1.8f, 0.05f);
            rig = NewNode("Rig");
            ship = Joint(rig, "Ship", Vector3.zero, P(6f, 180f, 0f));
            Refit.Ship(ship, "CosmicShark", 4, 14.5f, 1.5f, new Color(0.2f, 0.19f, 0.25f), t =>
            {
                Of("CraizanStar_Base2", black).Fill(1.9f, 1.4f, 8f).Put(t, P(0f, 0f, 2.6f));
                Of("CraizanStar_Base3", black).Fill(2.4f, 1.7f, 6f).Put(t, P(0f, 0f, -3.8f));
                Of("CraizanStar_Thruster", graphite).Fill(1.4f, 1.2f, 2.6f).Put(t, P(0f, 0f, -6.2f));
            });
            BuildCollar(graphite, steel);
            for (int i = 0; i < Wings; i++) BuildWing(i, black, graphite, steel);
            BuildSight(graphite, steel);
            for (int k = 0; k < 2; k++) drives[k] = Exhaust.Make(ship, 0.4f, 3.6f, new Color(0.7f, 0.62f, 1f), P(k * 1.1f - 0.55f, 0f, -7.1f), Quaternion.identity);
            keel = Bones.Hang(rig, 0.8f, 0.8f);
            keel.Breath = 0.14f;
            keel.Roll = 0.7f;
            Heart("Lens", 100, Color.white, 0.1f);
            Bit(Core.T, "Lamp", Turned("sunlance lens", 20, -0.34f, 0f, -0.3f, 0.5f, 0f, 0.62f, 0.2f, 0.5f, 0.34f, 0.26f, 0.38f, 0f), Look.Lit(Color.black));
            Ride(Core, seat);
            bare = Guard(new Timed(0.9f), Core);
            CoreOpen = true;
            sight.At = sightAt;
        }

        /// <summary>The ring the wings are hung from, amidships: it turns about her on its own bearings.</summary>
        void BuildCollar(Material graphite, Material steel)
        {
            Transform c = Joint(ship, "Bearing", P(0f, 0f, 0.6f));
            Bit(c, "Race", Turned("sunlance race", 28, -0.7f, 0.9f, -0.7f, 1.42f, 0.7f, 1.42f, 0.7f, 0.9f), graphite);
            collar = Joint(c, "Collar", Vector3.zero);
            Transform works = Joint(collar, "Works", Vector3.zero);
            Bit(works, "Ring", Turned("sunlance ring", 36, -0.45f, 1.4f, -0.5f, 1.75f, -0.2f, 1.95f, 0.2f, 1.95f, 0.5f, 1.75f, 0.45f, 1.4f), steel);
            for (int k = 0; k < Wings; k++) Bit(works, "Cleat", Foundry.Hull("sunlance cleat", Rib(-0.4f, 0.4f, 0.5f, 0.1f), Rib(0.4f, 0.4f, 0.5f, 0.1f)), graphite, Forge.Polar((k + 0.5f) * Slice, 1.9f, 0f), Refit.Spoke((k + 0.5f) * Slice));
            Kitbash.Join(works);
        }

        /// <summary>A wing in three lengths, broad and thin at the root and narrow at the tip, with a hooded projector looking forward out of its end.</summary>
        void BuildWing(int i, Material black, Material graphite, Material steel)
        {
            Color c = Hue[i % Colours];
            Transform root = Joint(collar, "Wing root", Forge.Polar(i * Slice, 1.95f), Refit.Spoke(i * Slice)), a = Joint(root, "Wing", Vector3.zero), b = Joint(a, "Mid", P(2.1f, 0f, 0f)), tip = Joint(b, "Tip", P(2.1f, 0f, 0f));
            Material enamel = Skins.Of(Surface.Plate, c * 0.3f, 2f, 0.12f);
            Transform one = Joint(a, "Works", Vector3.zero), two = Joint(b, "Works", Vector3.zero), three = Joint(tip, "Works", Vector3.zero);
            Knuckle(one, 0.3f, 0.24f, steel);
            Bit(one, "Blade", Foundry.Sheet("sunlance blade", 6, 3, (u, v) => P(0.1f + 2f * u, 0.05f * Mathf.Sin(v * Mathf.PI), 0.35f - v * (0.7f + 1.5f * Mathf.Sin((0.18f + 0.62f * u) * Mathf.PI))), (u, v) => 0.12f * (1f - 0.7f * v)), black);
            Bit(one, "Spar", Foundry.Rod("sunlance spar", 6, 0.16f, 0.12f, Vector3.zero, P(1f, 0f, 0.36f), P(2.1f, 0f, 0f)), graphite);
            Bit(one, "Rib", Foundry.Rod("sunlance rib", 5, 0.05f, 0.03f, P(0.6f, 0.1f, 0.2f), P(0.8f, 0.09f, -1.2f)), steel);
            Bit(one, "Rib", Foundry.Rod("sunlance rib2", 5, 0.05f, 0.03f, P(1.4f, 0.1f, 0.2f), P(1.7f, 0.09f, -1.4f)), steel);
            Knuckle(two, 0.24f, 0.19f, steel);
            Bit(two, "Blade", Foundry.Sheet("sunlance mid", 6, 3, (u, v) => P(0.1f + 2f * u, 0.04f * Mathf.Sin(v * Mathf.PI), 0.28f - v * (1.75f - 1.15f * u)), (u, v) => 0.1f * (1f - 0.7f * v)), black);
            Bit(two, "Stripe", Foundry.Sheet("sunlance stripe", 5, 1, (u, v) => P(0.35f + 1.5f * u, 0.075f, 0.16f - 0.2f * v), (u, v) => 0.03f), enamel);
            Bit(two, "Spar", Foundry.Rod("sunlance spar2", 6, 0.12f, 0.1f, Vector3.zero, P(1f, 0f, 0.29f), P(2.1f, 0f, 0f)), graphite);
            // The projector: a hood round a coloured glass, on a wrist of its own.
            Knuckle(three, 0.2f, 0.2f, steel);
            Bit(three, "Hood", Turned("sunlance hood", 14, -0.6f, 0f, -0.55f, 0.24f, -0.1f, 0.34f, 0.5f, 0.42f, 0.95f, 0.36f, 0.5f, 0.3f, 0.3f, 0f), graphite, P(0.36f, 0f, 0f));
            Bit(three, "Band", Turned("sunlance band", 14, 0.42f, 0.38f, 0.42f, 0.46f, 0.6f, 0.46f, 0.6f, 0.36f), enamel, P(0.36f, 0f, 0f));
            Bit(three, "Fin", Foundry.Sheet("sunlance fin", 3, 2, (u, v) => P(0.6f + 0.9f * u, 0f, 0.3f - v * (0.8f - 0.7f * u)), (u, v) => 0.06f), black);
            Kitbash.Join(one); Kitbash.Join(two); Kitbash.Join(three);
            Bit(tip, "Crystal", Turned("sunlance tip crystal", 6, 0.2f, 0f, 0.32f, 0.25f, 0.85f, 0.2f, 1.75f, 0f), Skins.Of(Surface.Ice, c * 0.5f, 1.8f, 0.45f), P(0.36f, 0f, 0f));
            var w = wings[i] = new Wing { Tip = Joint(tip, "Mouth", P(0.36f, 0f, 1f)) };
            w.Lamp = Signals.Light(tip, "Glass", MeshKit.Ico(0.27f, 1), P(0.36f, 0f, 0.5f));
            w.Halo = Signals.Light(w.Tip, "Halo", Look.HaloCard);
            // A line of its colour down each leading edge: she is black, and this is what draws her against the dark.
            for (int k = 0; k < 2; k++)
            {
                w.Lines[k] = Signals.Light(k == 0 ? a : b, "Line", Signals.Ribbon, P(0f, 0.1f, 0.4f));
                w.Lines[k].transform.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
                w.Lines[k].transform.localScale = P(0.3f, 1f, 2.3f);
            }
            w.Root = Bones.Bend(a, Vector3.up, -40f, 84f, 1.5f, 0.8f);
            w.Knee = Bones.Bend(b, Vector3.up, -44f, 60f, 1.8f, 0.78f);
            w.Wrist = Bones.Bend(tip, Vector3.up, -70f, 70f, 2.4f, 0.75f);
        }

        /// <summary>The sight in her bow: the lens in a barrel, and in front of it four blades of coloured crystal in a crown about a pin of its own.</summary>
        void BuildSight(Material graphite, Material steel)
        {
            Transform s = Joint(ship, "Sight", P(0f, 0f, 6.6f)), works = Joint(s, "Works", Vector3.zero);
            Bit(works, "Barrel", Turned("sunlance sight", 22, -1.6f, 0.4f, -1f, 0.95f, 0.5f, 0.98f, 0.62f, 0.84f, 0.5f, 0.68f, 0f, 0.66f, -0.3f, 0f), graphite);
            for (int k = 0; k < 3; k++) Bit(works, "Cooling", Turned("sunlance cooling", 22, -0.05f, 0.9f, -0.05f, 1.08f, 0.05f, 1.08f, 0.05f, 0.9f), steel, P(0f, 0f, -0.75f + 0.28f * k));
            Bit(works, "Pin", Foundry.Rod("sunlance pin", 8, 0.17f, 0.17f, P(0f, 1.3f, -0.6f), P(0f, 1.3f, 1.05f)), steel);
            Bit(works, "Bracket", Foundry.Hull("sunlance bracket", Rib(-0.7f, 0.6f, 0.9f, 0.1f), Rib(0.35f, 0.5f, 0.7f, 0.1f)), graphite, P(0f, 1.05f, 0f));
            Kitbash.Join(works);
            seat = Joint(s, "Seat", P(0f, 0f, 0.32f));
            turret = Joint(s, "Turret", P(0f, 1.3f, 0.82f));
            Transform frame = Joint(turret, "Frame", Vector3.zero);
            Bit(frame, "Hub", Turned("sunlance turret hub", 12, -0.12f, 0f, -0.12f, 0.36f, 0.12f, 0.36f, 0.12f, 0f), steel);
            for (int k = 0; k < Colours; k++)
            {
                float a = -Mathf.PI * 0.5f + k * Mathf.PI * 0.5f;
                // A blade of cut crystal, long as the lens is broad twice over, held at its root between two claws.
                Vector3 way = Forge.Polar(a, 1f), side = Forge.Polar(a + Mathf.PI * 0.5f, 1f);
                for (int e = -1; e <= 1; e += 2)
                    Bit(frame, "Claw", Foundry.Rod("sunlance claw" + k + e, 6, 0.13f, 0.04f, way * 0.28f, way * 0.62f + side * (0.42f * e), way * 1.05f + side * (0.7f * e) + P(0f, 0f, 0.1f), way * 1.5f + side * (0.58f * e) + P(0f, 0f, 0.24f)), graphite);
                Bit(frame, "Clasp", Foundry.Hull("sunlance clasp", Rib(-0.16f, 0.5f, 0.42f, 0.1f), Rib(0.16f, 0.4f, 0.32f, 0.1f)), steel, way * 0.52f, P(0f, 0f, a * Mathf.Rad2Deg));
                Material cut = Skins.Of(Surface.Ice, Hue[k] * 0.42f, 1.8f, 0.1f);
                Transform blade = Joint(frame, "Blade", way * 1.3f);
                blade.localRotation = Quaternion.LookRotation(way, Vector3.forward);
                for (int n = 0; n < 3; n++)
                {
                    Transform one = Bit(blade, "Crystal", Turned("sunlance crystal", 6, -0.9f, 0f, -0.72f, 0.3f, -0.1f, 0.5f, 0.45f, 0.44f, 1.35f, 0f), cut, n == 0 ? Vector3.zero : P(n == 1 ? 0.4f : -0.42f, 0f, n == 1 ? -0.42f : -0.3f), P(0f, n == 0 ? 0f : n == 1 ? 24f : -19f, 30f * n));
                    one.localScale = n == 0 ? P(1.3f, 0.5f, 1f) : P(0.46f, 0.34f, n == 1 ? 0.62f : 0.78f);
                    glass[k, n] = one.GetComponent<MeshRenderer>();
                }
            }
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            bool late = Halved;
            int from = UnityEngine.Random.Range(0, Colours), way = UnityEngine.Random.value < 0.5f ? 1 : -1;
            for (int n = 0; n < 4; n++)
            {
                // Between colours: the turret goes over, and so does the whole fan.
                int next = (from + way * n + Colours) % Colours;
                yield return Between(next, n % 2 == 0 ? way : -way, late ? 0.95f : 1.1f);
                colour = next;
                called[next] = true;
                if (late) called[(next + 1) % Colours] = true;
                Warn();
                float warn = late ? 1.05f : 1.2f, hold = late ? 0.85f : 0.75f;
                Throw(next, warn, hold);
                if (late) Throw((next + 1) % Colours, warn, hold);
                yield return Wait(0.35f);
                // The others don't stand idle while it gathers.
                int busy = (next + 2) % Colours + Colours * UnityEngine.Random.Range(0, 3);
                StartCoroutine(AimedBurst(() => wings[busy].Tip.position, late ? 3 : 2, 0.16f, 15f, () => State != St.Fight));
                yield return Wait(warn - 0.35f);
                AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.7f);
                keel.Kick(P(0f, 0f, 2.6f), P(-5f, 0f, 0f));
                yield return Wait(hold);
                for (int k = 0; k < Colours; k++) called[k] = false;
                yield return Wait(0.12f);
            }
            // All twelve swing in and out once with a ring of shot off their tips.
            sightAt = 45f + Mathf.Round((sight.At - 45f) / 90f) * 90f;
            bare.Show(1.5f);
            sweep = 1f;
            yield return Wait(0.6f);
            yield return RingVolley(late ? 20 : 16, 62f, 11.5f, Tunnel.Wrap(G.Player.Angle + UnityEngine.Random.Range(-0.8f, 0.8f)));
            AudioHub.I.Play(Sfx.Shot, 0.7f, 0.6f);
            sweep = 0f;
            yield return Wait(0.9f);
        }

        /// <summary>The glass goes away from over the lens, hangs clear of it while the fan turns a place round, and the next one drops in.</summary>
        IEnumerator Between(int next, int way, float seconds)
        {
            // The turret stands on a multiple of ninety when a glass is over the lens, and halfway between when it is bare.
            float to = -next * 90f;
            while (to < sight.At - 180f) to += 360f;
            while (to > sight.At + 180f) to -= 360f;
            sightAt = Mathf.Abs(to - sight.At) < 60f ? to + 45f * way : (to + sight.At) * 0.5f;
            sightAt = Mathf.Round((sightAt - 45f) / 90f) * 90f + 45f;
            colour = -1;
            bare.Show(seconds);
            AudioHub.I.Play(Sfx.Flick, 0.6f, 0.8f);
            turnAt += way * Slice * Mathf.Rad2Deg;
            yield return Wait(seconds);
            sightAt = to;
            yield return Wait(0.22f);
        }

        void Throw(int c, float warn, float hold)
        {
            var at = new List<float>();
            // Seen from the front she is turned about, so what goes round her one way goes round the ring the other.
            for (int i = c; i < Wings; i += Colours) if (!wings[i].Shorn) at.Add(Tunnel.Wrap(Mathf.PI - i * Slice - turnAt * Mathf.Deg2Rad));
            G.AddHazard(LightSlabs.Create(G.HazardRoot, at.ToArray(), Slice * 0.5f, Z - 3f, warn, hold, Hue[c]));
        }

        protected override void OnHalved()
        {
            keel.Kick(P(0f, 1f, 3f), P(14f, 0f, 18f));
            foreach (Wing w in wings) w.Knee.Kick(UnityEngine.Random.Range(-220f, 220f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.9f);
            Juice.I.Shake(0.4f);
        }

        // ---------------------------------------------------------------- how she moves

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying;
            // She comes in with her wings laid back along her, and opens them as she takes her place.
            spread = Mathf.MoveTowards(spread, CurrentZ < Z + 12f ? 1f : 0f, dt * 0.9f);
            sight.Tick(sightAt, 2.6f, 0.72f, dt);
            turn.Tick(turnAt, 0.9f, 0.85f, dt);
            for (int k = 0; k < Colours; k++)
            {
                // Dark until its colour is called, and then alight from inside.
                lit[k] = Mathf.MoveTowards(lit[k], !dying && (colour == k || called[k]) ? 1f : 0f, dt * 3f);
                for (int n = 0; n < 3; n++) if (glass[k, n] != null) Look.Fade(glass[k, n], Hue[k] * Mathf.Lerp(0.16f, 0.42f, lit[k]), Hue[k] * (0.02f + 1.6f * lit[k]), 0.999f);
            }
            turret.localRotation = Quaternion.Euler(0f, 0f, sight.At);
            collar.localRotation = Quaternion.Euler(0f, 0f, turn.At);
            if (!dying) keel.Lean = P(2.5f * Mathf.Sin(FightTime * 0.5f), 3.5f * Mathf.Sin(FightTime * 0.37f), -turn.Speed * 0.05f);
            for (int i = 0; i < Wings; i++)
            {
                Wing w = wings[i];
                bool on = called[i % Colours] && !dying;
                w.Glow = Mathf.MoveTowards(w.Glow, on ? 1f : 0f, dt * (on ? 1.6f : 3f));
                float open = Tunnel.EaseInOut(Mathf.Clamp01(spread * 1.6f - 0.05f * i)), lag = 3f * Mathf.Sin(FightTime * 1.3f - i * Slice * 2f);
                // Called on, a wing draws itself up, reaches forward and bends its wrist to look down its slice.
                if (!w.Shorn)
                {
                    w.Root.Aim = Mathf.Lerp(80f, Mathf.Lerp(12f, -14f, w.Glow) - 30f * sweep, open) + lag;
                    w.Knee.Aim = Mathf.Lerp(-6f, Mathf.Lerp(-16f, -26f, w.Glow) + 40f * sweep, open) - lag;
                    w.Wrist.Aim = Mathf.Lerp(0f, 8f + 14f * w.Glow, open);
                }
                float beat = w.Shorn ? 0f : (0.5f + 1.6f * w.Glow) * (dying ? 0.6f : 1f) * Mathf.Clamp01(1f - (CurrentZ - Z) / 60f);
                Signals.Tint(w.Lamp, Color.Lerp(Hue[i % Colours], Color.white, 0.25f * w.Glow) * (0.7f + beat));
                foreach (MeshRenderer l in w.Lines) Signals.Tint(l, Color.Lerp(Hue[i % Colours], Color.white, 0.2f) * (0.8f * beat));
                w.Lamp.enabled = w.Halo.enabled = beat > 0.01f;
                w.Halo.transform.rotation = Quaternion.identity;
                w.Halo.transform.localScale = Vector3.one * (1.5f + 2.2f * w.Glow);
                Signals.Tint(w.Halo, Hue[i % Colours] * (0.55f * beat));
            }
            foreach (Transform d in drives) d.localScale = Vector3.one * (dying ? 0.3f : 0.9f + 0.1f * Mathf.Sin(FightTime * 9f));
        }

        protected override IEnumerator Die()
        {
            // The lens goes; the light has nowhere to go but out along the wings, and takes them off one after another.
            sweep = 0f; sightAt = sight.At + 135f;
            Vfx.I.Fireball(seat.position, 1.2f, Color.white);
            yield return Wait(0.5f);
            for (int n = 0; n < Wings; n++)
            {
                int i = n * 5 % Wings;
                Wing w = wings[i];
                Color c = Hue[i % Colours];
                w.Shorn = true;
                Vector3 at = w.Root.T.position, way = (w.Tip.position - at).normalized;
                Effects.I.Burst(at, c, 1.1f, 12, false);
                Vfx.I.Fireball(at, 0.7f, c);
                AudioHub.I.Play(Sfx.Boom, 0.55f, 1.7f - 0.09f * n);
                Bones.Shed(w.Root.T, way * 5f + P(0f, -5f - 0.4f * n, -2f), 3f);
                Shards.Fall(transform.parent, w.Tip.position, c, way);
                keel.Kick(-way * 1.4f, P(UnityEngine.Random.Range(-14f, 14f), 0f, UnityEngine.Random.Range(-24f, 24f)));
                yield return Wait(Mathf.Lerp(0.34f, 0.13f, n / 11f));
            }
            Juice.I.Shake(0.4f);
            yield return Wait(0.5f);
            yield return GoDark(1.6f);
            HideAll();
            yield return Wait(0.5f);
        }

        /// <summary>What comes off a wing as it goes: splinters of coloured light, falling.</summary>
        sealed class Shards : MonoBehaviour
        {
            const int Count = 26;
            readonly MeshRenderer[] bits = new MeshRenderer[Count];
            readonly Vector3[] go = new Vector3[Count];
            Color color;
            float age;

            public static void Fall(Transform on, Vector3 at, Color c, Vector3 way)
            {
                var s = new GameObject("Falling Light").AddComponent<Shards>();
                s.transform.SetParent(on, false);
                s.color = c;
                for (int i = 0; i < Count; i++)
                {
                    s.bits[i] = Signals.Light(s.transform, "Shard", Signals.Bead);
                    s.bits[i].transform.position = at - way * (4f * i / Count);
                    s.go[i] = UnityEngine.Random.insideUnitSphere * 3.4f + way * 2f;
                }
            }

            void Update()
            {
                float dt = Time.deltaTime;
                age += dt;
                if (age > 2.2f) { Destroy(gameObject); return; }
                for (int i = 0; i < Count; i++)
                {
                    go[i] += P(0f, -7f, 0f) * dt;
                    Transform t = bits[i].transform;
                    t.position += go[i] * dt;
                    Vector3 to = go[i].normalized;
                    t.rotation = Quaternion.LookRotation(to, Vector3.Cross(Vector3.Cross(t.position - Signals.Eye, to), to));
                    t.localScale = P(0.2f, 1f, 0.5f + 0.09f * go[i].magnitude);
                    Signals.Tint(bits[i], Color.Lerp(color, Color.white, 0.2f) * ((1f - age / 2.2f) * (1.4f + 0.8f * Mathf.Sin(age * 30f + i * 2f))));
                }
            }
        }
    }

    /// <summary>
    /// Coloured light that has set hard (RSG-T135): slices of the tunnel from a projector to the ring and past it. While it gathers only its edges
    /// show and a haze between them; then it is there, and a hull that meets it breaks, rolling or not.
    /// </summary>
    public sealed class LightSlabs : Standing
    {
        float[] angles;
        float half;
        Color color;
        readonly List<MeshRenderer> faces = new List<MeshRenderer>(), edges = new List<MeshRenderer>(), marks = new List<MeshRenderer>();

        public static LightSlabs Create(Transform parent, float[] angles, float half, float apexZ, float warn, float hold, Color color)
        {
            LightSlabs s = New<LightSlabs>(parent, "Slabs", warn, hold, true);
            s.angles = angles; s.half = half; s.color = color;
            float shown = half - 0.012f;
            foreach (float a in angles)
            {
                Transform t = new GameObject("Slab").transform;
                t.SetParent(s.transform, false);
                t.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                s.marks.Add(Mark(s.transform, a, shown));
                // Its two sides, and across it at three depths, so it has a body from wherever it is seen.
                for (int k = 0; k < 3; k++) s.faces.Add(Signals.Light(t, "Across", Across(shown), new Vector3(0f, 0f, k * 4f)));
                for (int e = -1; e <= 1; e += 2)
                {
                    s.faces.Add(Signals.Light(t, "Side", Side(apexZ)));
                    s.faces[s.faces.Count - 1].transform.localRotation = Quaternion.Euler(0f, 0f, shown * e * Mathf.Rad2Deg);
                    for (int k = 0; k < 2; k++)
                    {
                        // Down the outer edge from the projector, and along the ring's own plane.
                        Vector3 from = k == 0 ? Tunnel.Ring(shown * e) * 0.72f + Vector3.forward * apexZ : Tunnel.Ring(shown * e) * 0.1f, to = k == 0 ? Tunnel.Ring(shown * e) * 1.18f - Vector3.forward * 5f : Tunnel.Ring(shown * e) * 1.24f;
                        MeshRenderer r = Signals.Light(t, "Edge", Signals.Ribbon, from);
                        r.transform.localRotation = Quaternion.LookRotation(to - from, Vector3.back);
                        r.transform.localScale = new Vector3(0.34f, 1f, (to - from).magnitude);
                        s.edges.Add(r);
                    }
                }
            }
            s.Draw(0f);
            return s;
        }

        static Mesh Across(float half) => MeshKit.Keep("slab across" + half, () =>
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var c = new List<Color>();
            for (int i = 0; i <= 8; i++)
            {
                float a = Mathf.Lerp(-half, half, i / 8f);
                v.Add(Tunnel.Ring(a) * 0.08f); v.Add(Tunnel.Ring(a) * 1.22f);
                uv.Add(new Vector2(0.5f, 0.5f)); uv.Add(new Vector2(0.5f, 0.5f)); c.Add(Color.white * 0.5f); c.Add(Color.white);
                if (i < 8) { int n = i * 2; t.AddRange(new[] { n, n + 1, n + 3, n, n + 3, n + 1, n, n + 3, n + 2, n, n + 2, n + 3 }); }
            }
            return Made(v, uv, c, t);
        });

        static Mesh Side(float apexZ) => MeshKit.Keep("slab side" + apexZ, () =>
        {
            float r = Tunnel.RingRadius;
            var v = new List<Vector3> { new Vector3(r * 0.08f, 0f, apexZ), new Vector3(r * 0.74f, 0f, apexZ), new Vector3(r * 0.08f, 0f, -5f), new Vector3(r * 1.22f, 0f, -5f) };
            var m = new Vector2(0.5f, 0.5f);
            return Made(v, new List<Vector2> { m, m, m, m }, new List<Color> { Color.white * 0.25f, Color.white, Color.white * 0.25f, Color.white }, new List<int> { 0, 1, 3, 0, 3, 2, 0, 3, 1, 0, 2, 3 });
        });

        static Mesh Made(List<Vector3> v, List<Vector2> uv, List<Color> c, List<int> t)
        {
            var m = new Mesh { name = "slab" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, p.magnitude));
            foreach (float x in angles) if (Mathf.Abs(Tunnel.Delta(x, a)) < half + wide) return true;
            return false;
        }

        protected override void OnStrike() => Juice.I.Shake(0.16f);

        protected override void Draw(float dt)
        {
            bool set = Age >= WarnTime;
            float left = 1f - Left01, since = Mathf.Clamp01((Age - WarnTime) / 0.16f), full = set ? (0.62f + 0.5f * (1f - since)) * left : 0.05f + 0.1f * Warned01 * Warned01;
            foreach (MeshRenderer f in faces) Signals.Tint(f, color * full);
            foreach (MeshRenderer e in edges) Signals.Tint(e, Color.Lerp(color, Color.white, set ? 0.55f : 0.2f) * (set ? 2.1f * left : Blink ? 1.1f : 0.5f));
            foreach (MeshRenderer m in marks) m.enabled = !set && Blink;
        }
    }
}
