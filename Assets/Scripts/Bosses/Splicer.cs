using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 72, CABLE CANYON: a cable layer turned gunship (RSG-T138). Two bows of one stock warship back to back, a great spool of blue line
    /// between them behind armoured shutters, and at either end a pair of jointed forearms with cutting hooks. It throws a loop on two
    /// far slices of the ring and hauls the line between them tight, and while it is tight the two are one place: ship and shots go in at
    /// one loop and come out of the other. It can only point its guns at one of them.
    /// </summary>
    public sealed class Splicer : KitBoss
    {
        static readonly Color Line = new Color(0.22f, 0.62f, 1f), Hot = new Color(1f, 0.42f, 0.12f);
        const float Stand = 0.5f;           // how far out it works from
        const float Long = 5f;

        sealed class Arm { public Skeleton.Limb Limb; public Transform Hook; public float End, Side; }

        readonly Arm[] arms = new Arm[4];
        readonly Skeleton.Hinge[] halves = new Skeleton.Hinge[2], shutters = new Skeleton.Hinge[2];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        readonly Transform[] bows = new Transform[2], muzzles = new Transform[2], leads = new Transform[2];
        readonly SoftBeam[] lines = new SoftBeam[2];
        Transform ship, drum;
        Material hull, plate, steel, iron, wound;
        LineKnots knots;
        SiegeBeam beam;
        float wasAngle, bank, spin, way = 1f, haul, folded;
        bool dying, fired, placed;

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.3f;
        protected override bool HullTurns => false;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe("splicer " + key, sides, line);
        }

        // ---------------------------------------------------------------- the body

        /// <summary>The ship lies along its own z, a bow at each end, its deck along +y and the spool's open side along +x.</summary>
        protected override void Build()
        {
            hull = Skins.Of(Surface.Plate, new Color(0.2f, 0.25f, 0.32f), 2.8f, 0.07f);
            plate = Skins.Of(Surface.Plate, new Color(0.34f, 0.4f, 0.48f), 2.2f, 0.08f);
            steel = Skins.Of(Surface.Plate, new Color(0.5f, 0.53f, 0.57f), 1.6f, 0.08f);
            iron = Skins.Of(Surface.Plate, new Color(0.08f, 0.09f, 0.11f), 1.8f, 0.05f);
            wound = Look.Glow(Line, 0.55f);
            Body.Radius = 1.5f;
            BodyOut = Stand; BodyAngle = wasAngle = -Mathf.PI * 0.5f;
            ship = NewNode("Splicer");
            BuildSpool();
            for (int e = 0; e < 2; e++) BuildHalf(e);
            for (int e = 0; e < 2; e++) lines[e] = new SoftBeam(NewNode("Line " + e), Line, 5);
            MeshKit.Child(ship, "Halo", Look.HaloCard, Look.Halo(new Color(0.35f, 0.5f, 0.7f), 0.3f), P(-3f, 0f, 0f), P(0f, 90f, 0f), 17f);
        }

        /// <summary>It stands right over its own far loop, which swallows whatever is fired from there: the way to hurt it is in at the near one.</summary>
        sealed class Through : Lock
        {
            readonly Splicer of;
            public Through(Splicer of) { this.of = of; }
            public override bool Open(Part p) => of.CoreOpen;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => of.CoreOpen && of.Tied ? of.knots.Beside(of.G.Player.Angle) : float.NaN;
        }

        void BuildSpool()
        {
            Transform f = Joint(ship, "Frame", default);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(f, "Flange", Turned("flange", 28, -0.14f, 0f, -0.14f, 1.5f, -0.05f, 1.62f, 0.08f, 1.62f, 0.16f, 1.46f, 0.16f, 0f), steel, P(0f, 0f, s * 0.92f));
                for (int k = 0; k < 9; k++)
                {
                    float a = k * 40f;
                    Bit(f, "Rib", Foundry.Hull("splicer flange rib", Rib(0.4f, 0.24f, 0.14f, 0.04f), Rib(1.44f, 0.12f, 0.1f, 0.03f)), plate, P(0f, 0f, s * 1.12f), Quaternion.LookRotation(Quaternion.Euler(0f, 0f, a) * Vector3.up, Vector3.forward).eulerAngles);
                    Bit(f, "Bolt", Turned("spool bolt", 6, -0.05f, 0.09f, 0.05f, 0.08f, 0.05f, 0f), iron, Quaternion.Euler(0f, 0f, a + 20f) * Vector3.up * 1.36f + P(0f, 0f, s * 1.1f), P(0f, s < 0 ? 180f : 0f, 0f));
                }
            }
            // The back of it is boxed in for good.
            Bit(f, "Casing", MeshKit.Arc(1.3f, 1.5f, Mathf.PI * 0.56f, Mathf.PI * 0.88f, 14, 1.7f), hull);
            Of("SpaceSphinx_ShieldPlate", plate).Fill(1.2f, 0.4f, 1.6f).Put(f, P(-0.9f, 1.95f, 0f));
            Of("VoidWhale_Parts_Buffer", hull).Fill(1f, 0.6f, 2.4f).Put(f, P(-1f, -1.95f, 0f));
            for (int s = -1; s <= 1; s += 2) Of("VoidWhale_Parts_Pipe", steel).Fill(0.16f, 2.6f, 0.16f).Put(f, P(-1.7f, s * 1.1f, 0f), P(90f, 0f, 0f));
            Kitbash.Join(f);

            drum = Joint(ship, "Drum", default);
            Bit(drum, "Barrel", Turned("drum", 20, -0.84f, 0f, -0.84f, 0.62f, 0.84f, 0.62f, 0.84f, 0f), iron);
            for (int k = 0; k < 6; k++) Bit(drum, "Lug", Foundry.Hull("splicer lug", Rib(-0.8f, 0.16f, 0.2f, 0.04f), Rib(0.8f, 0.16f, 0.2f, 0.04f)), steel, Quaternion.Euler(0f, 0f, k * 60f) * Vector3.up * 0.66f, P(0f, 0f, k * 60f));
            Kitbash.Join(drum);
            Heart("Spool", 220, Line, 0.2f);
            Ride(Core, Joint(ship, "Spool Seat", default));
            Guard(new Through(this), Core);
            for (int k = 0; k < 9; k++) Lamp(Core.T, Turned("winding" + k % 2, 22, -0.1f, 0.8f, -0.05f, k % 2 == 0 ? 1.18f : 1.08f, 0.05f, k % 2 == 0 ? 1.18f : 1.08f, 0.1f, 0.8f), P(0f, 0f, (k - 4f) * 0.185f));
            // Two quarter shells over the open side, hung on the spool's own axle, that roll back round it.
            for (int k = 0; k < 2; k++)
            {
                float s = k * 2f - 1f;
                Transform d = Joint(ship, "Shutter", default);
                Bit(d, "Shell", MeshKit.Arc(1.54f, 1.72f, s < 0f ? -Mathf.PI * 0.46f : 0.012f, Mathf.PI * 0.46f - 0.012f, 9, 1.64f), hull);
                for (int j = 0; j < 3; j++) Bit(d, "Lath", MeshKit.Arc(1.72f, 1.84f, s < 0f ? -Mathf.PI * 0.43f : Mathf.PI * 0.03f, Mathf.PI * 0.4f, 8, 0.2f), j == 1 ? steel : plate, P(0f, 0f, (j - 1f) * 0.6f));
                Of("Bridge_TurretLock", steel).Fill(0.4f, 0.3f, 0.7f).Put(d, P(1.78f, s * 0.24f, 0f), P(0f, 90f, 0f));
                Kitbash.Join(d);
                shutters[k] = Bones.Bend(d, P(0f, 0f, s), 0f, 96f, 2.6f, 0.8f);
            }
        }

        /// <summary>One end: the bow of a stock gunship and its shoulders, a gun on its deck, a fairlead for the line, two forearms.</summary>
        void BuildHalf(int e)
        {
            Transform h = bows[e] = Joint(ship, "Bow " + e, P(0f, 0f, e == 0 ? 0.9f : -0.9f), P(0f, e * 180f, 0f));
            float open = e == 0 ? 1f : -1f;         // which way the spool's open side is, seen from this end
            if (Kitbash.Real && Fleet.Make(h, "GalacticLeopard", 11, Livery.Blue, Long, 0.8f) is Transform stock) stock.localPosition = P(0f, 0f, 1.95f);
            else
            {
                Bit(h, "Hull", Foundry.Hull("splicer hull", Rib(-0.4f, 1.9f, 1.5f, 0.4f), Rib(1.4f, 1.6f, 1.2f, 0.35f), Rib(3f, 1f, 0.8f, 0.2f)), hull);
                for (int s = -1; s <= 1; s += 2) Bit(h, "Prong", Foundry.Hull("splicer prong", Rib(0f, 0.6f, 0.7f, 0.15f), Rib(2f, 0.4f, 0.5f, 0.1f), Rib(3.4f, 0.1f, 0.2f, 0.03f)), plate, P(s * 0.6f, -0.1f, 1f));
            }
            Transform w = Joint(h, "Works", default);
            Bit(w, "Shoulder", Foundry.Hull("splicer shoulder", Rib(0.2f, 2f, 1.9f, 0.5f), Rib(0.5f, 2.2f, 1.8f, 0.5f), Rib(1f, 1.9f, 1.3f, 0.4f), Rib(1.5f, 1.3f, 0.9f, 0.3f)), hull);
            for (int s = -1; s <= 1; s += 2)
            {
                Of("SpaceExcalibur_Armor_02", plate).Fill(0.3f, 1.3f, 1.7f).Mirror(s < 0).Put(w, P(s * 1.08f, 0.1f, 1f));
                Of("VoidWhale_Parts_Pipe", steel).Fill(0.13f, 2f, 0.13f).Put(w, P(s * 0.5f, -0.78f, 1.2f), P(90f, 0f, 0f));
            }
            Of("Bridge_Truss", steel).Fill(0.34f, 2.6f, 0.34f).Put(w, P(open * 0.95f, 0.7f, 1.6f), P(90f, 0f, 0f));
            Kitbash.Join(w);
            // Where the line comes off: a jib with a sheave, on the open side.
            Transform j = Joint(h, "Fairlead", P(open * 1.2f, 0f, 1.7f));
            Bit(j, "Jib", Foundry.Hull("splicer jib", Rib(-0.8f, 0.4f, 0.5f, 0.1f), Rib(0.6f, 0.2f, 0.3f, 0.06f)), plate);
            Bit(j, "Sheave", Turned("sheave", 18, -0.1f, 0f, -0.1f, 0.4f, -0.03f, 0.3f, 0.03f, 0.3f, 0.1f, 0.4f, 0.1f, 0f), steel, P(0f, 0f, 0.8f), P(0f, 90f, 0f));
            Kitbash.Join(j);
            leads[e] = Joint(j, "Lead", P(0f, 0f, 1f));
            Transform mount = Joint(h, "Deck gun", P(0f, 0.92f, 1.2f), P(0f, open * 90f, 0f)), barrel = Joint(mount, "Barrels", P(0f, 0.3f, 0f));
            Of("Bridge_TurretBase", steel).Fill(0.8f, 0.3f, 0.8f).Put(mount);
            Kitbash.Join(mount, barrel);
            Of("GalacticLeopard_Parts_Turret", plate).Fill(0.8f, 0.5f, 0.9f).Put(barrel);
            Bit(barrel, "Tube", Turned("tube", 12, 0f, 0f, 0f, 0.2f, 0.9f, 0.17f, 0.95f, 0.11f, 1.9f, 0.1f, 1.95f, 0.18f, 2.2f, 0.18f, 2.25f, 0.1f, 2.1f, 0.08f, 2.1f, 0f), steel, P(0f, 0f, 0.3f));
            Kitbash.Join(barrel);
            muzzles[e] = Joint(barrel, "Muzzle", P(0f, 0f, 2.6f));
            guns[e] = Bones.Gun(mount, barrel, 85f, 70f, 70f, 210f);
            for (int s = -1; s <= 1; s += 2) BuildArm(e * 2 + (s + 1) / 2, h, e, s);
            halves[e] = Bones.Bend(h, P(0f, e == 0 ? 1f : -1f, 0f), -10f, 46f, 1.2f, 0.55f);
        }

        void BuildArm(int i, Transform h, int e, float s)
        {
            Transform upper = Joint(h, "Forearm " + i, P(s * 0.95f, -0.45f, 1.5f)), lower = Joint(upper, "Lower", P(0f, 0f, 1.7f)), hand = Joint(lower, "Hook", P(0f, 0f, 1.6f));
            Of("Cylinderical_Joint", steel).Fill(0.6f, 0.8f, 0.6f).Put(upper);
            Bit(upper, "Bone", Foundry.Hull("splicer upper", Rib(0f, 0.36f, 0.4f, 0.1f), Rib(0.5f, 0.5f, 0.56f, 0.14f), Rib(1.3f, 0.36f, 0.4f, 0.1f), Rib(1.7f, 0.26f, 0.3f, 0.08f)), hull);
            Of("SpaceExcalibur_Armor_01", plate).Fill(0.14f, 0.5f, 1.4f).Put(upper, P(s * 0.28f, 0.05f, 0.8f));
            Kitbash.Join(upper, lower);
            Of("Cylinderical_Joint", steel).Fill(0.46f, 0.6f, 0.46f).Put(lower);
            Bit(lower, "Bone", Foundry.Hull("splicer lower", Rib(0f, 0.28f, 0.3f, 0.08f), Rib(0.4f, 0.4f, 0.46f, 0.1f), Rib(1.6f, 0.2f, 0.24f, 0.06f)), plate);
            Bit(lower, "Ram", Turned("arm ram", 8, 0f, 0f, 0f, 0.09f, 0.7f, 0.09f, 0.7f, 0.05f, 1.3f, 0.05f, 1.3f, 0f), steel, P(0f, 0.3f, 0.1f));
            Kitbash.Join(lower, hand);
            // The hook: a heavy knuckle and one long blade curling in, with a bright inside edge.
            Of("Bridge_TurretLock", steel).Fill(0.4f, 0.34f, 0.4f).Put(hand);
            Bit(hand, "Blade", Foundry.Rod("splicer hook" + s, 5, 0.17f, 0.02f, P(0f, 0f, 0.1f), P(s * 0.28f, 0f, 0.6f), P(s * 0.3f, 0f, 1.1f), P(s * 0.05f, 0f, 1.55f), P(s * -0.35f, 0f, 1.7f), P(s * -0.68f, 0f, 1.5f)), steel);
            Bit(hand, "Edge", Foundry.Rod("splicer edge" + s, 4, 0.035f, 0.012f, P(s * 0.12f, 0f, 0.6f), P(s * 0.15f, 0f, 1.05f), P(s * -0.02f, 0f, 1.42f), P(s * -0.35f, 0f, 1.55f)), wound);
            Kitbash.Join(hand);
            arms[i] = new Arm { Limb = Bones.Arm(upper, lower, hand, 1.8f, 0.72f), Hook = hand, End = e, Side = s };
            arms[i].Limb.Elbow = P(s, 0.35f, 0f);
        }

        // ---------------------------------------------------------------- how it moves

        bool Tied => knots != null && !knots.Dead && !dying;
        static bool Running(Standing s) => s != null && !s.Dead;

        protected override void Pose(float dt)
        {
            float moved = Tunnel.Delta(wasAngle, BodyAngle) / Mathf.Max(0.001f, dt);
            wasAngle = BodyAngle;
            bank = Mathf.Lerp(bank, dying ? 0f : Mathf.Clamp(moved * 14f, -26f, 26f), 1f - Mathf.Exp(-dt * 3.5f));
            haul = Mathf.MoveTowards(haul, Tied && knots.Tight ? 1f : 0f, dt / 0.4f);
            float step = haul * Mathf.Sin(FightTime * 2.6f);
            // Along the ring, its open side always back up the tunnel to you. To point its bow the other way it goes about.
            Vector3 along = P(-Mathf.Sin(BodyAngle), Mathf.Cos(BodyAngle), 0f) * way;
            Quaternion want = Quaternion.LookRotation(along, Vector3.Cross(along, Vector3.back)) * Quaternion.Euler(bank * 0.35f * way, step * 2.5f, 12f + bank * 0.4f);
            ship.rotation = placed ? Quaternion.Slerp(ship.rotation, want, 1f - Mathf.Exp(-dt * 6f)) : want;
            placed = true;
            ship.localPosition = P(0f, 0f, 0.35f * step);

            bool open = Tied && knots.Tight && State == St.Fight;
            CoreOpen = open;
            foreach (Skeleton.Hinge s in shutters) s.Aim = open ? 92f : 0f;
            spin = Mathf.MoveTowards(spin, Tied ? (knots.Tight ? -90f : 520f) : 0f, dt * 900f);
            drum.Rotate(0f, 0f, spin * dt, Space.Self);
            for (int e = 0; e < 2; e++) halves[e].Aim = dying ? 44f * folded : haul * (3f + 2.5f * step * (e == 0 ? 1f : -1f));

            Vector3 mark = PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 17f;
            bool laying = Running(beam) && !dying;
            foreach (Skeleton.Turret g in guns) if (!g.Limp) g.Track(laying ? beam.Target : mark);
            if (laying && beam.Firing && !fired) { fired = true; foreach (Skeleton.Turret g in guns) g.Fire(0.6f); Bones.Jolt(0.3f); }

            foreach (Arm a in arms) PoseArm(a);
            PoseLines();
        }

        void PoseArm(Arm a)
        {
            if (a.Limb.Limp) return;
            float s = a.Side;
            Vector3 to = P(s * 1.5f, -0.6f + 0.12f * Mathf.Sin(FightTime * 1.1f + s + a.End * 2f), 3.5f);
            // Drawn right back, and then thrown.
            if (Tied && !knots.Tight && haul <= 0f) to = Vector3.Lerp(P(s * 2f, 0.6f, 0.9f), P(s * 0.8f, -0.1f, 4.5f), Tunnel.EaseInOut((knots.Now - 0.45f) / 0.25f));
            else if (haul > 0f)
            {
                // Hand over hand along the line.
                float k = Mathf.PingPong(FightTime * 1.7f + (s > 0f ? 1f : 0f), 1f);
                to = Vector3.Lerp(to, P(s * 0.7f, -0.1f + 0.35f * Mathf.Sin(k * Mathf.PI), Mathf.Lerp(2.5f, 4.4f, Tunnel.EaseInOut(k))), haul);
            }
            if (dying) to = P(s * 0.7f, 0f, 2.6f);
            a.Limb.Reach = to;
        }

        /// <summary>A line from each bow to its own loop; at the end, from one bow to the other.</summary>
        void PoseLines()
        {
            for (int e = 0; e < 2; e++)
            {
                Vector3 from = leads[e].position, to = dying ? leads[1 - e].position : Tied ? knots.Where(e) : from + Vector3.back * 0.05f;
                float power = dying ? 0.9f : !Tied ? 0f : knots.Tight ? 0.75f + 0.2f * Mathf.Sin(FightTime * 9f) : 0.4f;
                lines[e].Show(from, to, to, dying || Tied ? 0.06f : 0.001f, power, dying || Tied ? 0.35f : 0f, 1f);
            }
        }

        /// <summary>Half gone: a hook is torn off, and the arm that held it hangs.</summary>
        protected override void OnHalved()
        {
            Arm a = arms[1];
            Effects.I.Burst(a.Hook.position, Hot, 1.5f, 14, false);
            Bones.Shed(a.Hook, new Vector3(Random.Range(-3f, 3f), 3f, -4f));
            a.Limb.Limp = true;
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
            Bones.Jolt(1.2f);
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>Its line, live, laid round the ring in two lengths, and two gaps between them.</summary>
        IEnumerator Stitch()
        {
            float at = Random.Range(-Mathf.PI, Mathf.PI);
            const float run = 2.3f;
            Wire(at, at + run, true, Line, 1.1f, 0.5f);
            yield return Until(Wire(at + Mathf.PI, at + Mathf.PI + run, true, Line, 1.1f, 0.5f));
        }

        /// <summary>A heavy bolt from the deck guns at wherever you are; with a rate, from well to one side and round after you.</summary>
        IEnumerator Fire(float rate)
        {
            float at = PlayerReady ? G.Player.Angle : 0f;
            fired = false;
            Transform from = muzzles[Vector3.Distance(muzzles[0].position, Tunnel.Ring(at)) < Vector3.Distance(muzzles[1].position, Tunnel.Ring(at)) ? 0 : 1];
            G.AddHazard(beam = rate == 0f ? SiegeBeam.Create(G.HazardRoot, from, at, 0f, 0.95f, 0.45f, Hot) : SiegeBeam.Create(G.HazardRoot, from, at - 1.9f * Mathf.Sign(rate), rate, 1f, 2.6f, Hot));
            yield return Until(beam);
        }

        /// <summary>One loop beside you, the other far round the ring with the ship standing over it; and the line between them hauled tight.</summary>
        IEnumerator Tie(float seconds, bool chase)
        {
            Warn();
            float side = Random.value < 0.5f ? 1f : -1f, near = Tunnel.Wrap((PlayerReady ? G.Player.Angle : 0f) + side * 0.75f), far = Tunnel.Wrap(near + side * 2.45f);
            way = -side;        // its bow toward the near loop, by the short way round
            yield return Glide(1.1f, far, Stand, Z);
            G.AddHazard(knots = LineKnots.Create(G.HazardRoot, near, far, () => leads[0].position, () => leads[1].position, seconds, Line));
            yield return Wait(LineKnots.Throw + 0.7f);
            yield return Fire(0f);
            yield return Wait(0.25f);
            yield return Fire(chase ? (Random.value < 0.5f ? 1.2f : -1.2f) : 0f);
            if (!chase) { yield return Wait(0.25f); yield return Fire(0f); }
            yield return Until(knots);
        }

        protected override IEnumerator Round()
        {
            int n = 0;
            StartCoroutine(Glide(1.5f, Tunnel.Wrap(BodyAngle + (Random.value < 0.5f ? 1.6f : -1.6f)), Stand, Z));
            yield return Wait(0.3f);
            yield return AimedBurst(() => { int e = n++ % 2; guns[e].Fire(0.25f); return muzzles[e].position; }, Halved ? 7 : 5, 0.2f, 18.5f);
            yield return Wait(0.7f);
            yield return Stitch();
            yield return Wait(0.3f);
            yield return Tie(6.6f, Halved);
            yield return Wait(0.5f);
        }

        /// <summary>It lays its line and ties again at once, and from here its guns come round the ring after you.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.7f);
            yield return Stitch();
            yield return Tie(6.6f, true);
        }

        /// <summary>The last loop goes round itself: both bows are hauled in toward each other until the line can go no tighter, and it stops, still taut.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            if (knots != null && !knots.Dead) knots.Remove();
            if (Running(beam)) beam.Remove();
            foreach (Skeleton.Turret g in guns) g.Limp = true;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.5f);
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                // In three hauls, each with a stop.
                float u = t / 1.6f * 3f, k = Mathf.Floor(u);
                folded = Mathf.Min(1f, (k + Tunnel.EaseInOut((u - k) * 1.6f)) / 3f);
                if (Random.value < Time.deltaTime * 18f) Effects.I.Sparks(bows[Random.Range(0, 2)].position, Line, 5);
                yield return null;
            }
            folded = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.5f);
            Juice.I.Shake(0.35f);
            yield return Wait(1f);
            Blast(5.5f);
        }
    }

    /// <summary>
    /// The Splicer's two loops of line on the ring (RSG-T138). Until they are drawn tight they are only thrown; tight, whatever goes into one
    /// comes out of the other: the ship, going the same way round, and its shots. They hurt nobody.
    /// </summary>
    public sealed class LineKnots : Hazard
    {
        public const float Throw = 1.1f;
        const float Mouth = 0.1f, Clear = 0.26f, Reach = 0.32f, Depth = 2.6f, Loosen = 0.5f;
        readonly float[] angle = new float[2];
        readonly Transform[] loops = new Transform[2], glows = new Transform[2];
        readonly List<(float at, int damage)> carried = new List<(float, int)>();
        readonly List<(float at, float until)> through = new List<(float, float)>();
        Func<Vector3> bow, stern;
        Color color;
        float age, seconds, was = float.NaN, rest;

        public override bool Thrown => true;
        public float Now => age;
        public bool Tight => age > Throw && age < seconds;
        /// <summary>Where to fire into the near loop from: on whichever side of its mouth you are, and not so close as to go in.</summary>
        public float Beside(float from) => Tunnel.Wrap(angle[0] + (Tunnel.Delta(angle[0], from) < 0f ? -1f : 1f) * (Mouth + Reach) * 0.5f);

        public static LineKnots Create(Transform parent, float near, float far, Func<Vector3> bow, Func<Vector3> stern, float seconds, Color color)
        {
            var go = new GameObject("Line Knots");
            go.transform.SetParent(parent, false);
            var k = go.AddComponent<LineKnots>();
            k.angle[0] = near; k.angle[1] = far; k.bow = bow; k.stern = stern; k.seconds = seconds; k.color = color;
            // A trefoil: one line, over and under itself three times.
            var p = new Vector3[73];
            for (int i = 0; i < p.Length; i++)
            {
                float a = i * Tunnel.TwoPi / (p.Length - 1);
                p[i] = new Vector3(Mathf.Sin(a) + 2f * Mathf.Sin(2f * a), Mathf.Cos(a) - 2f * Mathf.Cos(2f * a), -0.8f * Mathf.Sin(3f * a)) / 3f;
            }
            Mesh loop = Foundry.Rod("line knot", 6, 0.035f, 0.035f, p);
            for (int i = 0; i < 2; i++)
            {
                k.glows[i] = MeshKit.Child(go.transform, "Glow", Look.HaloCard, Look.Halo(color, 0.55f), Vector3.zero, Vector3.zero).transform;
                k.loops[i] = MeshKit.Child(go.transform, "Loop", loop, Look.Glow(color, 2.2f), Vector3.zero, Vector3.zero).transform;
            }
            k.Draw();
            return k;
        }

        /// <summary>Where a loop is now: on its way out from the ship, or on the ring.</summary>
        public Vector3 Where(int i)
        {
            Vector3 from = i == 0 ? bow() : stern(), to = Tunnel.Ring(angle[i]) * 1.02f + Vector3.forward * 0.6f;
            return Vector3.Lerp(from, to, Tunnel.EaseOut((age - 0.5f) / (Throw - 0.5f)) * (1f - Tunnel.EaseInOut((age - seconds) / Loosen)));
        }

        public override void Tick(float dt, Game game)
        {
            bool tight = Tight;
            age += dt; rest -= dt;
            if (!tight && Tight)
            {
                AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.7f);
                for (int i = 0; i < 2; i++) Effects.I.Burst(Tunnel.Ring(angle[i]), color, 1.4f, 10, false);
            }
            Draw();
            Carry(game);
            for (int i = through.Count - 1; i >= 0; i--) if (through[i].until < age) through.RemoveAt(i);
            bool plasma = game.Player.WeaponName.IndexOf("plasma", StringComparison.OrdinalIgnoreCase) >= 0;
            foreach ((float at, int damage) in carried)
            {
                through.Add((at, age + 0.5f));
                if (plasma) game.Shots.FirePlasma(at, damage); else game.Shots.FirePlayer(at, damage);
            }
            carried.Clear();
            if (age > seconds + Loosen) Remove();
        }

        /// <summary>The ship, once its middle is in a loop's mouth: out past the other loop, still going the way it was.</summary>
        void Carry(Game game)
        {
            PlayerShip ship = game.Player;
            float last = was;
            was = ship.Alive && !ship.Rolling ? ship.Angle : float.NaN;
            if (!Tight || rest > 0f || float.IsNaN(was) || float.IsNaN(last)) return;
            float moved = Tunnel.Delta(last, was);
            if (Mathf.Abs(moved) < 1e-5f || Mathf.Abs(moved) > 0.6f) return;
            for (int i = 0; i < 2; i++)
            {
                float before = Tunnel.Delta(angle[i], last), now = Tunnel.Delta(angle[i], was);
                bool into = Mathf.Abs(before) >= Mouth && Mathf.Abs(before) < 1f && (Mathf.Abs(now) < Mouth || before * now < 0f);
                if (!into) continue;
                float to = Tunnel.Wrap(angle[1 - i] + Mathf.Sign(moved) * Clear);
                Effects.I.Burst(ship.Position, color, 0.9f, 9, false);
                ship.Drift(Tunnel.Delta(ship.Angle, to), 1f);
                was = ship.Angle;
                rest = 0.3f;
                Effects.I.Burst(Tunnel.Ring(to), color, 0.9f, 9, false);
                AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.5f);
                Juice.I.Clench(0.4f);
                return;
            }
        }

        public override bool ShotHits(float at, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Tight || prevZ >= Depth || z < Depth) return false;
            foreach ((float gone, float _) in through) if (Mathf.Abs(Tunnel.Delta(gone, at)) < 1e-4f) return false;     // it has just come from there
            for (int i = 0; i < 2; i++)
            {
                float d = Tunnel.Delta(angle[i], at);
                if (Mathf.Abs(d) > Reach) continue;
                carried.Add((Tunnel.Wrap(angle[1 - i] + d), damage));
                return true;
            }
            return false;
        }

        void Draw()
        {
            float drawn = Tunnel.EaseInOut((age - Throw + 0.25f) / 0.3f), shut = Tunnel.EaseInOut((age - seconds) / Loosen);
            // It flickers for its last moments, so that nobody is caught halfway.
            bool show = age > 0.5f && (age < seconds - 0.9f || Mathf.Repeat(age * 9f, 1f) < 0.6f);
            for (int i = 0; i < 2; i++)
            {
                Vector3 at = Where(i);
                float size = Mathf.Max(0.01f, Mathf.Lerp(2.7f, 1.75f, drawn) * (1f - shut) * Mathf.Clamp01((age - 0.45f) * 4f));
                loops[i].gameObject.SetActive(show);
                glows[i].gameObject.SetActive(show);
                loops[i].localPosition = at;
                loops[i].localRotation = Quaternion.Euler(0f, 0f, age * (i == 0 ? 70f : -70f));
                loops[i].localScale = Vector3.one * size;
                glows[i].localPosition = at + Vector3.forward * 0.4f;
                glows[i].localScale = Vector3.one * (size * 2.6f);
            }
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }
}
