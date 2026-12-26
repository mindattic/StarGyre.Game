using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 78, THE ESCAPEMENT: two crescent-winged attack ships at either end of one armoured boom, which rocks on the beat of the place
    /// (RSG-T139). Whatever the blue one starts, the red one finishes from the opposite side of the ring exactly a beat later: a cut, a burst,
    /// or the ship itself let off its clamp and flown through the ring. The one that has just struck lies open for nearly two beats.
    /// </summary>
    public sealed partial class Duellists : KitBoss
    {
        const float Reach = 6.1f, Big = 1.5f;
        static readonly Color Blue = new Color(0.22f, 0.55f, 1f), Red = new Color(1f, 0.16f, 0.1f), Pivot = new Color(1f, 0.8f, 0.45f);

        sealed class Ship
        {
            public Transform Clamp, T, Seat, MuzzleL, MuzzleR, Plume;
            public Skeleton.Hinge Swivel;
            public readonly Skeleton.Hinge[] Wings = new Skeleton.Hinge[2], Doors = new Skeleton.Hinge[2];
            public Skeleton.Spring3 Kick;
            public Part Part;
            public Color Color;
            public float Side, Thrown;
            public Lunge Flight;
            public Quaternion Aim = Quaternion.identity;
        }

        /// <summary>Each is open for a while from its own blow, or from when it is back on its clamp.</summary>
        sealed class Turn : Lock
        {
            readonly Dictionary<Part, float> left = new Dictionary<Part, float>();
            public void Give(Part p, float seconds) => left[p] = seconds;
            public override void Tick(float dt, KitBoss boss) { foreach (Part p in Parts) if (left.TryGetValue(p, out float t)) left[p] = t - dt; }
            public override bool Open(Part p) => left.TryGetValue(p, out float t) && t > 0f;
        }

        enum Blow { Cut, Burst, Lunge }

        readonly Ship[] ships = new Ship[2];
        readonly Turn turn = new Turn();
        readonly Timed gate = new Timed(1f);
        Skeleton.Float keel;
        Skeleton.Hinge boom, pendulum;
        Transform frame, wheel, heartSeat;
        readonly Transform[] caps = new Transform[2];
        Material hull, plate, steel, iron, brass;
        float around, wantAround, beatWas, capAt;
        bool dying, stopped;

        protected override float Uptime => 0.23f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 1.6f;
            hull = Skins.Of(Surface.Plate, new Color(0.115f, 0.125f, 0.15f), 2.4f, 0.07f);
            plate = Skins.Of(Surface.Plate, new Color(0.18f, 0.195f, 0.22f), 1.8f, 0.08f);
            steel = Skins.Of(Surface.Plate, new Color(0.28f, 0.295f, 0.32f), 1.4f, 0.08f);
            iron = Skins.Of(Surface.Plate, new Color(0.085f, 0.09f, 0.105f), 1.8f, 0.04f);
            brass = Skins.Of(Surface.Plate, new Color(0.3f, 0.21f, 0.09f), 1.5f, 0.09f);
            frame = NewNode("Boom frame");
            frame.localRotation = Quaternion.Euler(6f, 180f, 0f);
            BuildPivot();
            BuildBoom();
            for (int i = 0; i < 2; i++) BuildShip(i);
            keel = Bones.Hang(frame, 0.6f, 0.5f);
            keel.Breath = 0.1f; keel.Roll = 0.3f;
            BuildVictor();
            Guard(turn, ships[0].Part, ships[1].Part);
            Guard(gate, Core);
        }

        /// <summary>What they both hang on: a slim spindle in an open yoke with thrusters of its own, an escape wheel on it, a pendulum under it that keeps their time, and the drive in its middle behind two caps.</summary>
        void BuildPivot()
        {
            Transform t = Node(frame, "Yoke", P(0f, 0f, -1.2f));
            Bit(t, "Spindle", Turned("duel spindle", 20, -2.6f, 0f, -2.6f, 0.34f, -2.3f, 0.56f, -1.4f, 0.56f, -1.3f, 0.4f, 0.1f, 0.4f, 0.2f, 0.62f, 0.6f, 0.62f, 0.6f, 0f), hull);
            Works("Cylinderical_CoreShort", 0.2f).Fill(1.4f, 1.4f, 0.9f).Put(t, P(0f, 0f, -1.8f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(t, "Yoke arm", Foundry.Rod("duel yoke" + s, 7, 0.17f, 0.12f, P(s * 0.4f, 0.2f, -1.8f), P(s * 1.15f, 0.75f, -1.5f), P(s * 1.2f, 0.9f, -0.4f), P(s * 0.5f, 0.35f, 0.3f)), steel);
                Works("VoidWhale_Parts_Thruster", 0.2f).Fill(0.62f, 0.62f, 1.7f).Put(t, P(s * 1.2f, 0.85f, -2.1f));
                Exhaust.Make(frame, 0.26f, 1.9f, new Color(1f, 0.75f, 0.45f), P(s * 1.2f, 0.85f, -4.2f), Quaternion.identity);
                Bit(t, "Stay", Foundry.Rod("duel stay" + s, 6, 0.1f, 0.1f, P(s * 0.4f, -0.3f, -0.4f), P(s * 1.2f, -2.2f, 0.4f), P(0f, -2.6f, 0f)), steel);
                Of("Cylinderical_Joint", steel).Fill(0.34f, 0.34f, 0.34f).Put(t, P(s * 1.2f, -2.25f, 0.45f));
            }
            Kitbash.Join(t);

            // The escape wheel: a thin rim on spokes, its hooked teeth let past one at a time.
            wheel = Node(frame, "Escape wheel", P(0f, 0f, -0.95f));
            Bit(wheel, "Rim", Turned("duel wheel rim", 40, -0.07f, 1.3f, -0.07f, 1.46f, 0.07f, 1.46f, 0.07f, 1.3f, -0.07f, 1.3f), brass);
            for (int k = 0; k < 15; k++)
            {
                float a = k * Tunnel.TwoPi / 15f;
                Bit(wheel, "Tooth", Foundry.Rod("duel tooth" + k, 4, 0.08f, 0.025f, Forge.Polar(a, 1.44f, 0f), Forge.Polar(a + 0.09f, 1.64f, 0f), Forge.Polar(a + 0.24f, 1.74f, 0f)), brass);
                if (k % 3 == 0) Bit(wheel, "Spoke", Foundry.Rod("duel spoke" + k, 5, 0.09f, 0.06f, Forge.Polar(a, 0.4f, 0f), Forge.Polar(a + 0.12f, 0.9f, 0f), Forge.Polar(a, 1.34f, 0f)), steel);
            }
            Kitbash.Join(wheel);

            Transform p = Node(frame, "Pendulum", P(0f, -2.6f, -1.2f));
            Bit(p, "Rod", Foundry.Rod("duel pendulum rod", 8, 0.09f, 0.07f, Vector3.zero, P(0f, -1.6f, 0f), P(0f, -3.1f, 0f)), brass);
            Bit(p, "Bob", Turned("duel bob", 26, -0.22f, 0f, -0.22f, 0.42f, -0.1f, 0.62f, 0.1f, 0.62f, 0.22f, 0.42f, 0.22f, 0f), brass, P(0f, -3.4f, 0f));
            Bit(p, "Bezel", Turned("duel bezel", 26, 0.2f, 0.28f, 0.2f, 0.42f, 0.28f, 0.38f, 0.28f, 0.28f), steel, P(0f, -3.4f, 0f));
            Bit(p, "Nut", Turned("duel nut", 6, -0.2f, 0f, -0.2f, 0.26f, 0.2f, 0.26f, 0.2f, 0f), iron, P(0f, -4.1f, 0f), P(90f, 0f, 0f));
            Kitbash.Join(p);
            pendulum = Bones.Bend(p, Vector3.forward, -40f, 40f, 1.6f, 0.5f);

            Transform drive = Node(frame, "Drive", P(0f, 0f, 0.8f));
            heartSeat = Node(drive, "Heart Seat");
            Heart("Pivot drive", 30, Pivot, 0.3f);
            Ride(Core, heartSeat);
            for (int k = 0; k < 3; k++) Lamp(Core.T, Turned("duel drive" + k, 18, -0.05f, 0.2f + 0.13f * k, 0.03f, 0.27f + 0.13f * k, 0.08f, 0.2f + 0.13f * k), P(0f, 0f, -0.1f * k));
        }

        /// <summary>The boom itself, an open lattice girder, narrow at the pivot, with a ram either side and a clamp at each end.</summary>
        void BuildBoom()
        {
            Transform t = Node(frame, "Boom");
            Transform b = Node(t, "Girder");
            Bit(b, "Boss", Turned("duel boss", 26, -0.6f, 0f, -0.6f, 0.8f, 0.5f, 0.86f, 0.72f, 0.78f, 0.72f, 0.58f, 0.4f, 0.54f, 0.4f, 0f), steel);
            for (int k = 0; k < 8; k++) Bit(b, "Bolt", Turned("duel bolt", 6, 0f, 0.07f, 0.1f, 0.06f, 0.1f, 0f), iron, Forge.Polar(k * Mathf.PI / 4f, 0.68f, 0.7f));
            const float far = Reach - 0.9f;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int e = -1; e <= 1; e += 2)
                    for (int d = -1; d <= 1; d += 2)
                    {
                        Bit(b, "Chord", Foundry.Rod($"duel chord{s}{e}{d}", 5, 0.11f, 0.09f, P(s * 0.6f, e * 0.34f, d * 0.28f), P(s * 2.4f, e * 0.5f, d * 0.34f), P(s * far, e * 0.3f, d * 0.26f)), d > 0 ? plate : hull);
                        for (int k = 0; k < 6; k++)
                        {
                            float x = 0.9f + 0.7f * k;
                            Bit(b, "Web", Foundry.Rod($"duel web{s}{d}{e}{k}", 4, 0.05f, 0.05f, P(s * x, e * 0.4f, d * 0.3f), P(s * (x + 0.7f), e * -0.4f, d * 0.3f)), iron);
                        }
                    }
                for (int k = 0; k < 2; k++) Of("SpaceExcalibur_Armor_02", hull).Fill(0.16f, 0.72f, 1.2f).Mirror(s < 0).Put(b, P(s * (1.7f + k * 1.6f), 0f, 0.42f), P(0f, s * 86f, 0f));
                Works("SpaceSphinx_PipeSec", 0.2f).Fill(0.13f, 0.13f, far - 1f).Put(b, P(s * (far * 0.5f + 0.4f), 0.12f, -0.1f), P(0f, 90f, 0f));
                Of("Bridge_TurretLock", steel).Fill(0.7f, 1.1f, 0.9f).Mirror(s < 0).Put(b, P(s * far, 0f, 0f));
            }
            Kitbash.Join(b);
            boom = Bones.Bend(t, Vector3.forward, -1e6f, 1e6f, 2.4f, 0.42f);
            for (int s = -1; s <= 1; s += 2) Ram(Bones, frame, P(s * 1.2f, -2.25f, -0.75f), t, P(s * 2.4f, -0.45f, -0.3f), 2f, 0.1f, plate, steel);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                caps[i] = Node(t, "Cap", P(s * 0.6f, 0f, 0.92f));
                Of("SpaceSphinx_ShieldPlate", plate).Fill(0.62f, 1.16f, 0.18f).Mirror(s < 0f).Put(caps[i], P(s * -0.3f, 0f, 0.02f));
                Kitbash.Join(caps[i]);
            }
        }

        void BuildShip(int i)
        {
            Ship s = ships[i] = new Ship { Color = i == 0 ? Blue : Red, Side = i * 2 - 1 };
            Material wing = Skins.Of(Surface.Plate, i == 0 ? new Color(0.1f, 0.17f, 0.34f) : new Color(0.34f, 0.09f, 0.075f), 1.9f, 0.08f), glow = Look.Glow(s.Color, 2.2f);
            // On your left the blue, on your right the red: the frame is turned about, so its +x is your left.
            s.Clamp = Node(boom.T, "Clamp " + i, P(s.Side * -Reach, 0f, 1.1f));
            Of("Cylinderical_Joint", steel).Fill(0.9f, 0.9f, 0.9f).Put(s.Clamp, P(s.Side * 0.9f, 0f, -1f));
            for (int k = -1; k <= 1; k += 2) Bit(s.Clamp, "Jaw", Foundry.Rod($"duel jaw{k}{i}", 7, 0.2f, 0.1f, P(s.Side * 0.9f, k * 0.3f, -1.1f), P(s.Side * 0.6f, k * 1.25f, -1.1f), P(s.Side * -0.1f, k * 1.3f, -0.7f), P(s.Side * -0.4f, k * 0.85f, -0.35f)), steel);
            Kitbash.Join(s.Clamp);
            s.Swivel = Bones.Bend(s.Clamp, Vector3.forward, -90f, 90f, 2.6f, 0.4f);

            Transform t = s.T = NewNode(i == 0 ? "Blue ship" : "Red ship");
            t.localScale = Vector3.one * Big;
            Transform body = Node(t, "Body");
            if (!Kitbash.Real || !(Fleet.Make(body, "GalaxyRaptor", 4, i == 0 ? Livery.Blue : Livery.Red, 4.6f, 1.6f) is Transform stock))
            {
                Bit(body, "Hull", Foundry.Hull("duel hull", Rib(-1.9f, 0.8f, 0.7f, 0.2f), Rib(-0.8f, 1.15f, 0.85f, 0.26f), Rib(0.9f, 0.8f, 0.6f, 0.2f), Rib(2.4f, 0.16f, 0.16f, 0.04f)), wing);
                Of("GalaxyRaptor_Cockpit", iron).Fill(0.5f, 0.4f, 1.2f).Put(body, P(0f, 0.36f, 0.6f));
            }
            else stock.localPosition = Vector3.zero;
            // What was bolted on to make a duellist of her: a keel gun, twin engines, a raked fin and a sensor boom.
            Transform fit = Node(t, "Fittings");
            Bit(fit, "Keel gun", Turned("duel keel gun", 14, -1.5f, 0f, -1.5f, 0.2f, -0.2f, 0.22f, 0f, 0.13f, 1.9f, 0.1f, 1.9f, 0.16f, 2.3f, 0.16f, 2.3f, 0.09f, 2.1f, 0f), steel, P(0f, -0.42f, 0.6f));
            Works("SpaceSphinx_Cannon", 0.18f).Fill(0.5f, 0.36f, 1.3f).Put(fit, P(0f, -0.36f, -0.3f));
            Bit(fit, "Fin", Foundry.Hull("duel fin", Rib(-0.9f, 0.05f, 0.5f, 0.02f, 0.5f), Rib(-0.2f, 0.1f, 0.7f, 0.03f, 0.2f), Rib(0.7f, 0.05f, 0.1f, 0.02f)), wing, P(0f, 0.5f, -1.6f));
            for (int e = -1; e <= 1; e += 2)
            {
                Works("VoidWhale_Parts_Thruster", 0.24f).Fill(0.52f, 0.52f, 1.5f).Put(fit, P(e * 0.72f, 0.02f, -1.75f));
                Bit(fit, "Cowl", Foundry.Hull("duel cowl", Rib(-0.7f, 0.5f, 0.14f, 0.04f), Rib(0.5f, 0.42f, 0.18f, 0.05f), Rib(0.9f, 0.14f, 0.06f, 0.02f)), wing, P(e * 0.72f, 0.3f, -1.6f));
                Exhaust.Make(t, 0.2f, 1.5f, s.Color, P(e * 0.72f, 0.02f, -2.5f), Quaternion.identity);
                for (int k = 0; k < 3; k++) Bit(fit, "Missile", Turned("duel missile", 8, -0.45f, 0f, -0.45f, 0.07f, 0.3f, 0.07f, 0.5f, 0f), k == 1 ? iron : steel, P(e * (0.36f + 0.17f * k), -0.3f - 0.03f * k, 0.1f - 0.16f * k));
            }
            Kitbash.Join(fit);
            for (int k = 0; k < 2; k++)
            {
                // The crescent: from the ship's back, out and round forward to a point ahead of its bow.
                float e = k * 2 - 1;
                Transform w = Node(t, "Wing", P(e * 0.45f, 0f, -0.7f));
                Vector3 Arc(float u, float r) { float a = Mathf.PI * (1f - 0.72f * u); return P(e * (Mathf.Sin(a) * r - 0.45f), 0.3f * u * u, 1.35f + Mathf.Cos(a) * r); }
                Bit(w, "Blade", Foundry.Sheet("duel crescent" + k, 12, 3, (u, v) => Arc(u, Mathf.Lerp(Mathf.Lerp(1.15f, 2.32f, u), 2.4f, v)), (u, v) => Mathf.Lerp(0.26f, 0.05f, u)), wing);
                Vector3[] Edge(float from, float to, float lift) => Array.ConvertAll(new[] { 0f, 0.14f, 0.28f, 0.42f, 0.56f, 0.7f, 0.84f, 1f }, u => Arc(Mathf.Lerp(from, to, u), 2.42f) + P(0f, lift, 0f));
                Bit(w, "Edge", Foundry.Rod("duel edge" + k, 5, 0.09f, 0.04f, Edge(0f, 1f, 0f)), steel);
                Bit(w, "Light", Foundry.Rod("duel light" + k, 5, 0.045f, 0.02f, Edge(0.12f, 0.96f, 0.1f)), glow);
                Bit(w, "Light below", Foundry.Rod("duel light" + k, 5, 0.045f, 0.02f, Edge(0.12f, 0.96f, 0.1f)), glow, P(0f, -0.2f, 0f));
                // Lapped armour over the root, ribs out along the blade, a hardened point.
                for (int l = 0; l < 3; l++) Bit(w, "Lap", Foundry.Sheet($"duel lap{k}{l}", 5, 2, (u, v) => Arc(0.05f + 0.17f * l + 0.15f * u, Mathf.Lerp(1.5f + 0.2f * l, 2.3f, v)) + P(0f, 0.17f - 0.02f * l, 0f), (u, v) => 0.07f), l % 2 == 0 ? hull : plate);
                for (int l = 0; l < 5; l++) { float u = 0.3f + 0.13f * l; Bit(w, "Rib", Foundry.Rod($"duel wing rib{k}{l}", 4, 0.05f, 0.035f, Arc(u, Mathf.Lerp(1.3f, 2.3f, u)) + P(0f, 0.12f, 0f), Arc(u, 2.4f) + P(0f, 0.08f, 0f)), steel); }
                Bit(w, "Point", Foundry.Rod("duel point" + k, 5, 0.1f, 0.015f, Arc(0.92f, 2.38f), Arc(1f, 2.4f), Arc(1.08f, 2.42f)), steel);
                Of("Cylinderical_Joint", steel).Fill(0.5f, 0.55f, 0.6f).Put(w);
                Works("CosmicShark_Weapon", 0.42f).Fill(0.3f, 0.34f, 1.7f).Mirror(e < 0f).Put(w, P(e * 1.45f, -0.18f, 1f));
                Kitbash.Join(w);
                Transform m = Node(w, "Muzzle", P(e * 1.45f, -0.18f, 2f));
                if (k == 0) s.MuzzleL = m; else s.MuzzleR = m;
                s.Wings[k] = Bones.Bend(w, Vector3.forward, -40f, 40f, 2.2f, 0.4f);
            }
            // Its reactor, on its back behind the bow, under two doors that a blow throws open.
            Transform bay = Node(t, "Bay", P(0f, 0.42f, -0.35f));
            Bit(bay, "Well", Turned("duel well", 16, 0.16f, 0.5f, -0.1f, 0.44f, -0.1f, 0f), iron, Vector3.zero, P(-90f, 0f, 0f));
            Bit(bay, "Collar", Turned("duel collar", 16, -0.1f, 0.5f, -0.1f, 0.66f, 0.1f, 0.62f, 0.16f, 0.5f), steel, Vector3.zero, P(-90f, 0f, 0f));
            Kitbash.Join(bay);
            s.Seat = Node(bay, "Seat", P(0f, 0.02f, 0f), P(-90f, 0f, 0f));
            s.Part = WeakPoint(i == 0 ? "Blue reactor" : "Red reactor", 0f, 0.42f, 35, s.Color, 0.8f, 0f, 1f);
            Ride(s.Part, s.Seat);
            for (int k = 0; k < 3; k++) Lamp(s.Part.T, Turned("duel reactor" + k, 14, -0.04f, 0.27f + 0.15f * k, 0.03f, 0.37f + 0.15f * k, 0.07f, 0.27f + 0.15f * k), P(0f, 0f, 0.15f - 0.06f * k));
            for (int k = 0; k < 2; k++)
            {
                float e = k * 2 - 1;
                Transform d = Node(t, "Door", P(e * 0.6f, 0.56f, -0.35f));
                Bit(d, "Plate", Foundry.Hull("duel door", Rib(-0.62f, 0.5f, 0.08f, 0.03f), Rib(0.4f, 0.58f, 0.1f, 0.03f), Rib(0.68f, 0.4f, 0.08f, 0.03f)), wing, P(e * -0.28f, 0.04f, 0f));
                Kitbash.Join(d);
                s.Doors[k] = Bones.Bend(d, Vector3.forward, -130f, 130f, 3f, 0.45f);
            }
            s.Plume = Exhaust.Make(t, 0.34f, 2.6f, s.Color, P(0f, 0.05f, -2.3f), Quaternion.identity);
        }

        // ---------------------------------------------------------------- how it moves

        static float Beat => EscapeClock.Now;
        static float Whole => Mathf.Floor(Beat);
        /// <summary>Seconds from now to the first beat that is at least so many seconds off.</summary>
        static float ToBeat(float atLeast) => (Mathf.Ceil(Beat + atLeast / EscapeClock.Beat) - Beat) * EscapeClock.Beat;

        protected override void Pose(float dt)
        {
            if (freed) { PoseVictor(dt); return; }
            float whole = Whole;
            if (whole != beatWas && !stopped)
            {
                beatWas = whole;
                // Over it goes, once a beat, and home hard against its stop; every fourth time the whole boom steps round.
                boom.Kick(whole % 2f == 0f ? 120f : -120f);
                keel.Kick(Vector3.zero, P(0f, 0f, whole % 2f == 0f ? -5f : 5f));
                if (whole % 4f == 0f) wantAround += 30f;
                AudioHub.I.Play(Sfx.Hit, 0.22f, whole % 2f == 0f ? 1.5f : 1.2f);
            }
            around = Mathf.MoveTowards(around, wantAround, dt * 170f);
            float rock = whole % 2f == 0f ? 1f : -1f;
            if (!dying) { boom.Aim = around + rock * 13f; pendulum.Aim = rock * -24f; }
            capAt = Mathf.MoveTowards(capAt, CoreOpen && gate.Open(Core) ? 1f : 0f, dt * 5f);
            for (int i = 0; i < 2; i++) if (caps[i] != null) caps[i].localRotation = Quaternion.Euler(0f, (i * 2 - 1) * 112f * Tunnel.EaseInOut(capAt), 0f);
            heartSeat.localRotation = Quaternion.Euler(0f, 0f, FightTime * 120f);
            if (!stopped) wheel.localRotation = Quaternion.Slerp(wheel.localRotation, Quaternion.Euler(0f, 0f, whole % 30f * 12f), 1f - Mathf.Exp(-dt * 22f));
            foreach (Ship s in ships) PoseShip(s, dt);
        }

        void PoseShip(Ship s, float dt)
        {
            Vector3 mark = PlayerReady ? G.Player.Position : Vector3.zero;
            s.Kick.Tick(Vector3.zero, 2.4f, 0.45f, dt);
            bool away = s.Flight != null && !s.Flight.Dead && !dying;
            if (away) { s.T.position = s.Flight.Now; s.Aim = s.Flight.Facing; }
            else if (!dying || s.T.parent == transform)
            {
                s.Flight = null;
                // Bow on you, back turned out from the boom so that its reactor can be seen, whichever way up the boom is.
                Vector3 outward = (s.Clamp.position - CentrePos).normalized, up = (outward * 0.55f + Vector3.back * 0.6f + Vector3.up * 0.3f).normalized;
                s.T.position = s.Clamp.position + s.Clamp.rotation * s.Kick.At;
                Quaternion want = Quaternion.LookRotation(mark - s.T.position, up);
                s.Aim = Quaternion.Slerp(s.Aim, want, 1f - Mathf.Exp(-dt * 7f));
            }
            s.T.rotation = s.Aim;
            s.Thrown = Mathf.MoveTowards(s.Thrown, turn.Open(s.Part) && s.Part.Alive ? 1f : 0f, dt * 6f);
            for (int k = 0; k < 2; k++)
            {
                float e = k * 2 - 1;
                s.Wings[k].Aim = e * (away ? -14f : 6f * (Whole % 2f == 0f ? s.Side : -s.Side));
                s.Doors[k].Aim = e * -118f * s.Thrown;
            }
            s.Plume.localScale = new Vector3(1f, 1f, away ? 1.7f : 0.45f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            if (p.Form == 2) { EngineGone(p); return; }
            Ship s = ships[0].Part == p ? ships[0] : ships[1];
            foreach (Skeleton.Hinge d in s.Doors) Bones.Shed(d.T, (s.T.position - CentrePos).normalized * 3f + P(0f, 0f, -4f));
            s.Doors[0].Limp = s.Doors[1].Limp = true;
            s.Kick.Kick(P(0f, 0f, -9f));
            boom.Kick(s.Side * 260f);
            Bones.Jolt(0.9f);
            if (AnyPartAlive) return;
            CoreOpen = true;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.9f);
        }

        protected override void OnHurt(float share)
        {
            foreach (Ship s in ships) if (turn.Open(s.Part)) s.Kick.Kick(P(0f, 0f, -0.35f));
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>One ship's blow, landing on a beat; the wait until then is its warning.</summary>
        Hazard Strike(Ship s, Blow blow, float at, float way, float lands)
        {
            Hazard h = null;
            switch (blow)
            {
                case Blow.Cut:
                    // Across a third of the ring, through the place it was aimed at in the middle of the beat.
                    h = DuelCut.Create(G.HazardRoot, way > 0f ? s.MuzzleL : s.MuzzleR, at - way * 1.05f, way * 2.6f, lands, 0.8f, s.Color, s.Side < 0f ? 1f : 0.8f);
                    break;
                case Blow.Lunge:
                    Ship me = s;
                    h = s.Flight = Lunge.Fly(G.HazardRoot, s.T.position, s.Aim, () => me.Clamp.position, at, lands, s.Color);
                    break;
                default:
                    StartCoroutine(Volley(s, at, lands));
                    break;
            }
            if (h != null) G.AddHazard(h);
            StartCoroutine(Landed(s, lands, blow == Blow.Lunge ? Lunge.Away : 0f));
            return h;
        }

        IEnumerator Landed(Ship s, float lands, float away)
        {
            yield return Wait(lands);
            StartCoroutine(Opened(s, away));
            s.Kick.Kick(P(0f, 0f, -5f));
            Bones.Jolt(0.25f);
            AudioHub.I.Play(Sfx.Boom, 0.5f, s == ships[0] ? 1.1f : 0.8f);
        }

        /// <summary>It lies open once it is on its clamp. With its reactor gone the recoil goes through the boom, and it is the other that is thrown open.</summary>
        IEnumerator Opened(Ship s, float away)
        {
            yield return Wait(away);
            Ship bare = s.Part.Alive ? s : s == ships[0] ? ships[1] : ships[0];
            if (bare.Part.Alive) turn.Give(bare.Part, 1.7f * EscapeClock.Beat);
            else if (CoreOpen) gate.Show(1.5f);
        }

        /// <summary>Seven at once, close together, so timed that they are at the ring on the beat.</summary>
        IEnumerator Volley(Ship s, float at, float lands)
        {
            const float speed = 21f;
            float away = lands - (CentrePos.z - 2f) / speed;
            AudioHub.I.Play(Sfx.Warning, 0.4f, s == ships[0] ? 1.5f : 1.2f);
            for (float t = 0f; t < away; t += Time.deltaTime)
            {
                if (Random.value < 0.5f) Effects.I.Sparks(Random.value < 0.5f ? s.MuzzleL.position : s.MuzzleR.position, s.Color, 1);
                yield return null;
            }
            for (int k = -3; k <= 3; k++) G.Shots.FireEnemy(k % 2 == 0 ? s.MuzzleL.position : s.MuzzleR.position, at + k * 0.17f, speed, 1.1f);
            s.Kick.Kick(P(0f, 0f, -4f));
            AudioHub.I.Play(Sfx.Shot, 0.7f, 0.6f);
        }

        /// <summary>Blue starts it, where you are; red finishes it from the far side one beat after.</summary>
        IEnumerator Exchange(Blow blow)
        {
            Warn();
            float at = PlayerReady ? G.Player.Angle : 0f, way = Random.value < 0.5f ? 1f : -1f, lead = blow == Blow.Lunge ? 1.6f : 1.15f, first = ToBeat(blow == Blow.Lunge ? 1.6f : 1.05f);
            Hazard a = Strike(ships[0], blow, at, way, first);
            yield return Wait(Mathf.Max(0.05f, first + EscapeClock.Beat - lead));
            Hazard b = Strike(ships[1], blow, Tunnel.Wrap(at + Mathf.PI), way, ToBeatAfter(lead));
            yield return Until(a);
            yield return Until(b);
            yield return Wait(ToBeat(0.6f));
        }

        /// <summary>To the beat nearest so many seconds from now.</summary>
        static float ToBeatAfter(float seconds) => Mathf.Max(0.6f, (Mathf.Round(Beat + seconds / EscapeClock.Beat) - Beat) * EscapeClock.Beat);

        protected override IEnumerator Round()
        {
            yield return Exchange(Blow.Cut);
            yield return Exchange(Blow.Burst);
            yield return Exchange(Blow.Lunge);
            if (!Halved) yield break;
            yield return Exchange(Blow.Cut);
            yield return RingVolley(22, 72f, 13f);
            yield return Wait(ToBeat(0.5f));
        }

        /// <summary>Blow for blow, one a beat for six beats, stepping round the ring by the same angle, each from across the last.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.Warning, 0.9f, 0.6f);
            float at = PlayerReady ? G.Player.Angle : 0f;
            yield return Wait(ToBeat(0.4f));
            Hazard last = null;
            for (int k = 0; k < 6; k++)
            {
                last = Strike(ships[k % 2], Blow.Cut, Tunnel.Wrap(at + k * (Mathf.PI + 0.5f)), k % 4 < 2 ? 1f : -1f, 2f * EscapeClock.Beat - 0.02f);
                yield return Wait(ToBeat(0.5f));
            }
            yield return Until(last);
            yield return Wait(ToBeat(1f));
        }

        /// <summary>The blue one's beat runs fast and the red one's slow; the boom shakes itself off its pivot, and they swing in on each other and meet.</summary>
        protected override IEnumerator Die()
        {
            dying = stopped = true;
            if (Form == 2) { yield return DieVictor(); yield break; }
            foreach (Ship s in ships) { if (s.Flight != null && !s.Flight.Dead) s.Flight.Remove(); s.Flight = null; }
            Vector3[] from = { ships[0].T.position, ships[1].T.position };
            float a = 0f, b = 0f;
            for (float t = 0f; t < 2.1f; t += Time.deltaTime)
            {
                // Two ticks that were one, drawing apart.
                float fast = Mathf.Lerp(1f, 0.36f, t / 2.1f), slow = Mathf.Lerp(1f, 0.62f, t / 2.1f);
                a += Time.deltaTime / fast; b += Time.deltaTime / slow;
                if (a > 1f) { a -= 1f; boom.Kick(210f); ships[0].Kick.Kick(P(0f, 5f, -4f)); AudioHub.I.Play(Sfx.Hit, 0.6f, 1.4f); Effects.I.Sparks(ships[0].Clamp.position, Blue, 6); }
                if (b > 1f) { b -= 1f; boom.Kick(-170f); ships[1].Kick.Kick(P(0f, -5f, -4f)); AudioHub.I.Play(Sfx.Hit, 0.6f, 0.9f); Effects.I.Sparks(ships[1].Clamp.position, Red, 6); }
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.1f);
            Bones.Jolt(1.6f);
            for (int i = 0; i < 2; i++) { from[i] = ships[i].T.position; Effects.I.Burst(ships[i].Clamp.position, ships[i].Color, 1.3f, 12, false); }
            // Off their clamps, out, round and in: each still turning to finish the other's stroke.
            Transform[] loose = { Node(transform, "Blue adrift"), Node(transform, "Red adrift") };
            Quaternion[] was = { ships[0].T.rotation, ships[1].T.rotation };
            for (int i = 0; i < 2; i++) ships[i].T.SetParent(loose[i], true);
            Vector3 meet = CentrePos + P(0f, 0.4f, -3f);
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / 0.95f;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 side = (from[i] - CentrePos).normalized, out1 = from[i] + side * 3.5f + Vector3.Cross(Vector3.back, side) * 5f + Vector3.back * 3f;
                    Vector3 At(float u) => Vector3.Lerp(Vector3.Lerp(from[i], out1, u), Vector3.Lerp(out1, meet, u), u);
                    float e = Mathf.Clamp01(t * t * 0.55f + t * 0.45f);
                    ships[i].T.position = At(e);
                    ships[i].Aim = Quaternion.Slerp(was[i], Quaternion.LookRotation(At(Mathf.Min(1f, e + 0.02f)) - At(e - 0.02f), Vector3.back), Mathf.Clamp01(t * 2.4f));
                }
                yield return null;
            }
            Vfx.I.Fireball(meet, 4.4f, Color.white);
            Effects.I.Burst(meet, Blue, 2.8f, 22, false);
            Effects.I.Burst(meet, Red, 2.8f, 22);
            Breakup.I.Wreck(loose[0], meet, P(-5f, 3f, -2f), 1.6f, 1.9f, 0.5f, 40);
            Breakup.I.Wreck(loose[1], meet, P(5f, -3f, -2f), 1.6f, 1.9f, 0.5f, 40);
            foreach (Transform l in loose) l.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.8f);
            Juice.I.Shake(0.9f);
            Juice.I.Flash(Color.white, 0.5f);
            Juice.I.HitStop(0.1f);
            keel.Limp = pendulum.Limp = true;
            yield return Wait(1.1f);
            Blast(4.5f);
        }
    }

    /// <summary>One ship's cut (RSG-T139): a beam from the gun in its wing that lands on the beat and is drawn round the ring, the same way for both ships. Light: a roll goes through.</summary>
    public sealed class DuelCut : Standing
    {
        const float Half = 0.13f;
        Transform muzzle;
        float from, rate, pitch;
        SoftBeam beam;
        MeshRenderer mark;
        Color color;

        public static DuelCut Create(Transform parent, Transform muzzle, float from, float rate, float warn, float hold, Color color, float pitch)
        {
            DuelCut c = New<DuelCut>(parent, "Duel Cut", warn, hold, false);
            c.muzzle = muzzle; c.from = from; c.rate = rate; c.color = color; c.pitch = pitch;
            c.beam = new SoftBeam(c.transform, color, 5);
            // The whole stretch it is going to be drawn along.
            float half = Mathf.Abs(rate) * hold * 0.5f + Half;
            c.mark = Mark(c.transform, from + rate * hold * 0.5f, half);
            c.Draw(0f);
            return c;
        }

        float AngleAt(float at) => from + rate * Mathf.Clamp(at - WarnTime, 0f, Hold);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            return r > 0.8f && r < 1.2f && Mathf.Abs(Tunnel.Delta(AngleAt(at), a)) < Half + wide;
        }

        public override float LaneAt(float angle) => Age >= LiveTo ? float.NaN : Tunnel.Wrap(from + rate * Hold * 0.5f + Mathf.PI * 0.5f * Mathf.Sign(Tunnel.Delta(from + rate * Hold * 0.5f, angle)));

        protected override void Draw(float dt)
        {
            mark.enabled = Age < WarnTime && Blink;
            Vector3 a = muzzle != null ? muzzle.position : new Vector3(0f, 0f, Tunnel.FarZ * 0.2f), at = Tunnel.Ring(AngleAt(Age));
            float power = Live ? 1f : Age < WarnTime ? 0f : 1f - Left01;
            beam.Show(a, a + (at - a) * 1.25f, at, Half * Tunnel.RingRadius * 0.8f, power, Age < WarnTime ? Warned01 : power, 1f);
            if (Live && Random.value < dt * 40f) Effects.I.Sparks(at, color, 2);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.5f * pitch); Juice.I.Shake(0.25f); }
    }

    /// <summary>
    /// A Duellist off its clamp (RSG-T139): out, onto the line, and through the ring on the beat with its wings lying along it; then round behind
    /// you, wide of the lane, and home. Solid, and as wide as its wings.
    /// </summary>
    public sealed class Lunge : Standing
    {
        /// <summary>From its blow until it is back on its clamp.</summary>
        public const float Away = Through + Home;
        const float Through = 0.4f, Home = 1.15f, WingHalf = 3.5f, Tall = 1.1f, Hang = 0.38f;
        Vector3 start, bend, hit, down;
        Quaternion began;
        Func<Vector3> dock;
        float angle;
        MeshRenderer mark;

        public static Lunge Fly(Transform parent, Vector3 from, Quaternion facing, Func<Vector3> dock, float angle, float lands, Color color)
        {
            Lunge l = New<Lunge>(parent, "Lunge", lands, Through + Home, true);
            l.start = from; l.began = facing; l.dock = dock; l.angle = angle;
            l.hit = Tunnel.Ring(angle);
            l.bend = l.hit * 1.05f + Vector3.forward * 15f;
            l.down = (l.hit - l.bend) * (2f / (lands * 0.62f));
            l.mark = Mark(l.transform, angle, WingHalf / Tunnel.RingRadius);
            l.Draw(0f);
            return l;
        }

        protected override float LiveFrom => 0f;

        public Vector3 Now => At(Age);

        Vector3 At(float t)
        {
            // It hangs back a moment first, drawn away from you on its clamp.
            float wait = WarnTime * Hang, u = Mathf.Clamp01((t - wait) / (WarnTime - wait));
            if (t < wait) return Vector3.Lerp(dock(), dock() + Vector3.forward * 1.6f, Tunnel.EaseOut(t / wait));
            if (t <= WarnTime) { Vector3 a = start + Vector3.forward * 1.6f; return Vector3.Lerp(Vector3.Lerp(a, bend, u), Vector3.Lerp(bend, hit, u), u); }
            if (t <= WarnTime + Through) return hit + down * (t - WarnTime);
            float v = Tunnel.EaseInOut(Mathf.Clamp01((t - WarnTime - Through) / Home));
            Vector3 wide = Tunnel.Ring(angle) * 2.9f, b = wide + Vector3.back * 6f, c = wide * 0.9f + Vector3.forward * 16f, d = dock();
            return Vector3.Lerp(Vector3.Lerp(b, c, v), Vector3.Lerp(c, d, v), v);
        }

        public Quaternion Facing
        {
            get
            {
                Vector3 way = At(Age + 0.03f) - At(Age - 0.03f);
                float u = Mathf.Clamp01((Age / WarnTime - Hang) * 3f), back = Mathf.Clamp01((Age - WarnTime - Through - Home * 0.7f) / (Home * 0.3f));
                if (way.sqrMagnitude < 0.000001f) way = Vector3.back;
                // Belly to the middle: its wings lie round the ring as it goes through.
                Quaternion fly = Quaternion.LookRotation(way, Tunnel.Ring(angle));
                return back > 0f ? Quaternion.Slerp(fly, began, back) : Quaternion.Slerp(began, fly, u);
            }
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            Vector3 c = At(at);
            float h = hull * Tunnel.RingRadius;
            if (Mathf.Abs(c.z) > 2.4f) return false;
            Vector2 d = p * Tunnel.RingRadius - (Vector2)c, outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            return Mathf.Abs(Vector2.Dot(d, outward)) < Tall + h && Mathf.Abs(d.x * outward.y - d.y * outward.x) < WingHalf + h;
        }

        protected override void Draw(float dt)
        {
            if (Age < WarnTime * Hang) start = dock();      // the boom rocks on until it lets go
            mark.enabled = Age < WarnTime && Blink;
        }
        protected override void OnStrike() { AudioHub.I.Play(Sfx.WallPass, 1f, 0.8f); Juice.I.Shake(0.3f); }
    }
}
