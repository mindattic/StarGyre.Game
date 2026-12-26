using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 10 (RSG-T21, rebuilt in RSG-T204): a battle station that seals the way back, a four-towered dreadnought moored in a turning
    /// ring of twelve interlocking armour segments, with one great gimballed cannon growing out of her reactor. Three shield ships fly
    /// round her with their emitters on the reactor. The segments that stay shut show the gap in a volley. When the ships are gone the
    /// collar round the breech folds back, and the cannon winds up and carries one beam right round the ring.
    /// </summary>
    public sealed class GateEngine : KitBoss
    {
        static readonly Color Hot = new Color(1f, 0.42f, 0.08f), Reactor = new Color(1f, 0.82f, 0.35f), Shield = new Color(0.25f, 0.62f, 1f);
        const int Segments = 12, Ships = 3, Leaves = 8;
        const float Inner = 4.35f;

        sealed class Escort
        {
            public Part Part;
            public Transform Seat, Emitter, Muzzle, Beam;
            public Skeleton.Hinge Boom;
            public Skeleton.Spring In, Nose, Bank;
            public float Firing, Lit;
            public bool Gone;
        }

        readonly Escort[] ships = new Escort[Ships];
        readonly Skeleton.Hinge[] segments = new Skeleton.Hinge[Segments], leaves = new Skeleton.Hinge[Leaves];
        readonly float[] lift = new float[Segments];
        readonly Skeleton.Beat wind = new Skeleton.Beat(1f, 0.14f, 0.3f, 0.8f);
        Skeleton.Float frame;
        Skeleton.Turret cannon;
        Transform body, ring, muzzle, bubble, backlight, charge;
        SweptBeam beam;
        Material hull, trim, steel, dark, fire, field, link, glare;
        float shield, flash, ringAt, ringSpeed = 0.2f, carousel = 0.5f;
        bool dying, locked;        // locked: the ring stands still while its armour shows the gap

        public override float Z => 18f;
        protected override float Uptime => 1f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.9f;
            hull = Skins.Of(Surface.Plate, new Color(0.34f, 0.3f, 0.28f), 2f, 0.04f);
            trim = Skins.Of(Surface.Plate, new Color(0.42f, 0.17f, 0.08f), 1.6f, 0.04f);
            steel = Skins.Of(Surface.Plate, new Color(0.46f, 0.43f, 0.4f), 0.9f, 0.04f);
            dark = Skins.Of(Surface.Plate, new Color(0.13f, 0.12f, 0.12f), 1.2f, 0.03f);
            fire = Look.Glow(Hot, 1.6f);
            field = Look.Halo(Shield, 0.8f); link = Look.Halo(Shield, 1.5f); glare = Look.Halo(Reactor, 1.4f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.95f, 0.45f, 0.18f), 0.42f, R * 4.6f);

            body = NewNode("Gate");
            Transform ship = Slipway.Warship(body, "VoidWhale", 2, 13.1f, new Vector3(9f, 5.8f, 13.1f), new Color(3.9f, 3.5f, 3.2f), hull, dark);
            ship.localPosition = new Vector3(0f, 0.35f, 6.6f);
            BuildTrack();
            frame = Bones.Hang(body, 0.4f, 0.6f);
            frame.Breath = 0.12f; frame.Roll = 0.45f;
            for (int i = 0; i < Segments; i++) BuildSegment(i);
            BuildCannon();
            for (int i = 0; i < Leaves; i++) leaves[i] = Bones.Bend(Slipway.Leaf(body, "gate", Leaves, (i + 0.5f) * Tunnel.TwoPi / Leaves, 2.2f, 1.45f, 0.3f, -0.85f, hull, trim, steel), Vector3.right, -2f, 108f, 1.6f, 0.6f);
            BuildShield();
            for (int i = 0; i < Ships; i++) BuildEscort(i);
            SpinSpeed = carousel;
        }

        /// <summary>What holds the ring: a fixed track on four braced arms off her hull, with rollers.</summary>
        void BuildTrack()
        {
            Transform t = Slipway.Joint(body, "Track");
            Slipway.Bit(t, "Rail", Slipway.Turned("gate rail", 48, 1f, Inner - 0.42f, 0.1f, Inner - 0.42f, 0f, Inner - 0.3f, 0f, Inner - 0.08f, 0.14f, Inner, 1f, Inner), dark);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.5f;
                Transform m = Slipway.Joint(t, "Mooring", Vector3.zero, new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
                Slipway.Works("Hangars_Beam", 0.5f).Fill(0.6f, 2.6f, 0.8f).Put(m, new Vector3(0f, 3f, 0.9f));
                Slipway.Of("GalacticLeopard_Parts_Fender", trim).Fill(1.3f, 0.7f, 2.4f).Put(m, new Vector3(0f, 3f, 0.4f), new Vector3(-90f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Slipway.Works("VoidWhale_Parts_Pipe", 0.5f).Fill(0.2f, 2.8f, 0.2f).Put(m, new Vector3(s * 0.62f, 3f, 0.7f), new Vector3(0f, 0f, s * 9f));
                    Slipway.Bit(m, "Roller", Slipway.Turned("gate roller", 12, -0.24f, 0f, -0.24f, 0.26f, 0.24f, 0.26f, 0.24f, 0f), steel, new Vector3(s * 0.55f, Inner - 0.22f, -0.12f), new Vector3(0f, 90f, 0f));
                }
            }
            for (int i = 0; i < 32; i++) if (i % 8 != 4) Slipway.Bit(t, "Tie", MeshKit.Box(new Vector3(0.14f, 0.4f, 0.12f)), steel, Slipway.Polar(i * Tunnel.TwoPi / 32f, Inner - 0.2f, -0.03f), new Vector3(0f, 0f, i * 360f / 32f - 90f));
            Kitbash.Join(t);
            ring = Slipway.Joint(body, "Segment ring");
        }

        /// <summary>One segment: a wedge of armour hinged at its inner edge, with a tongue that laps the next one and a furnace vent under it.</summary>
        void BuildSegment(int i)
        {
            float a = i * Tunnel.TwoPi / Segments;
            Transform t = Slipway.Joint(ring, "Segment", Slipway.Polar(a, Inner, 0.2f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
            bool odd = i % 2 == 1;
            var lie = new Vector3(-90f, 0f, 0f);       // a hull's length runs outward, its top toward you
            Slipway.Bit(t, "Wedge", Foundry.Hull("gate wedge", Slipway.Rib(0.05f, 2.2f, 0.7f, 0.16f), Slipway.Rib(0.5f, 2.42f, 1.15f, 0.26f, 0.1f), Slipway.Rib(1.3f, 2.86f, 1.25f, 0.3f, 0.12f), Slipway.Rib(1.85f, 3.02f, 0.8f, 0.24f, 0f), Slipway.Rib(2.05f, 2.7f, 0.4f, 0.12f, -0.1f)), odd ? hull : dark, Vector3.zero, lie);
            Slipway.Bit(t, "Face", Foundry.Hull("gate face", Slipway.Rib(0.45f, 1.5f, 0.24f, 0.08f), Slipway.Rib(1.05f, 1.9f, 0.34f, 0.1f), Slipway.Rib(1.62f, 2f, 0.2f, 0.07f)), odd ? trim : hull, new Vector3(0f, 0f, -0.78f), lie);
            Slipway.Bit(t, "Tongue", Foundry.Hull("gate tongue", Slipway.Rib(-0.5f, 0.42f, 0.24f, 0.06f), Slipway.Rib(0.1f, 0.62f, 0.34f, 0.08f), Slipway.Rib(0.5f, 0.5f, 0.26f, 0.08f)), steel, new Vector3(1.4f, 1.1f, -0.66f), new Vector3(0f, 90f, 90f));
            for (int s = -1; s <= 1; s += 2)
            {
                Slipway.Of("SpaceExcalibur_Armor_01", odd ? hull : trim).Fill(0.22f, 0.6f, 1.5f).Mirror(s < 0).Put(t, new Vector3(s * 1.02f, 1.1f, -0.7f), new Vector3(-90f, 0f, s * 6f));
                Slipway.Bit(t, "Hinge", Slipway.Turned("gate hinge", 10, -0.3f, 0f, -0.3f, 0.22f, 0.3f, 0.22f, 0.3f, 0f), steel, new Vector3(s * 0.7f, 0f, -0.2f), new Vector3(0f, 90f, 0f));
                Slipway.Works("StriderOx_Cover", 0.5f).Fill(0.2f, 0.2f, 0.9f).Put(t, new Vector3(s * 0.4f, 1.1f, -0.98f), new Vector3(-90f, 0f, 0f));
            }
            Kitbash.Join(t);
            // The furnace shows when the segment lifts, and in three slots even when it is down.
            for (int k = -1; k <= 1; k++) Slipway.Bit(t, "Slot", MeshKit.Box(new Vector3(0.12f, 0.5f, 0.06f)), fire, new Vector3(k * 0.32f, 0.36f, -0.62f), new Vector3(16f, 0f, 0f));
            Transform bed = Slipway.Joint(ring, "Bed", t.localPosition, t.localEulerAngles);
            Slipway.Bit(bed, "Furnace", MeshKit.Box(new Vector3(1.7f, 1.2f, 0.08f)), fire, new Vector3(0f, 0.95f, 0.75f));
            for (int k = -2; k <= 2; k++) Slipway.Bit(bed, "Grate", MeshKit.Box(new Vector3(0.12f, 1.5f, 0.16f)), dark, new Vector3(k * 0.42f, 0.95f, 0.62f));
            Kitbash.Join(bed);
            segments[i] = Bones.Bend(t, Vector3.left, -2f, 70f, 1.7f, 0.6f);
        }

        /// <summary>The cannon: a yoke on her bow, a breech wound with coils, and four metres of ribbed barrel between two recoil rams.</summary>
        void BuildCannon()
        {
            Transform seat = Slipway.Joint(body, "Gun seat", new Vector3(0f, 0f, -0.5f), Fitter.Back);
            Slipway.Bit(seat, "Socket", Slipway.Turned("gate socket", 28, -0.9f, 2.7f, -0.1f, 2.62f, 0.32f, 2.3f, 0.2f, 1.95f, -0.3f, 1.5f, -0.5f, 0f), dark);
            for (int i = 0; i < 12; i++) Slipway.Bit(seat, "Stud", Slipway.Turned("gate stud", 6, 0f, 0f, 0f, 0.13f, 0.16f, 0.1f, 0.16f, 0f), steel, Slipway.Polar(i * Tunnel.TwoPi / 12f, 2.46f, 0.14f));
            Kitbash.Join(seat);
            Transform mount = Slipway.Joint(seat, "Yoke"), gun = Slipway.Joint(mount, "Cannon");
            for (int s = -1; s <= 1; s += 2) Slipway.Bit(mount, "Yoke arm", Foundry.Hull("gate yoke", Slipway.Rib(-0.6f, 0.3f, 1.4f, 0.1f), Slipway.Rib(0.3f, 0.34f, 1.1f, 0.12f), Slipway.Rib(0.75f, 0.24f, 0.6f, 0.1f)), trim, new Vector3(s * 0.88f, 0f, 0f));
            Kitbash.Join(mount, gun);
            Slipway.Bit(gun, "Breech", Slipway.Turned("gate breech", 20, -0.5f, 0f, -0.5f, 0.6f, -0.2f, 0.8f, 0.5f, 0.8f, 0.8f, 0.6f, 1f, 0.58f), dark);
            Slipway.Bit(gun, "Tube", Slipway.Turned("gate tube", 20, 0.9f, 0.62f, 2.2f, 0.52f, 2.25f, 0.42f, 3.5f, 0.38f, 3.55f, 0.66f, 3.85f, 0.72f, 4.3f, 0.66f, 4.35f, 0.5f, 4.3f, 0.34f, 3.2f, 0.28f, 3.2f, 0f), steel);
            for (int k = 0; k < 5; k++) Slipway.Bit(gun, "Rib", Slipway.Turned("gate rib", 16, -0.08f, 0.44f, -0.05f, 0.62f, 0.05f, 0.62f, 0.08f, 0.44f), k % 2 == 0 ? trim : dark, new Vector3(0f, 0f, 2.42f + k * 0.24f));
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f;
                Slipway.Of("SpaceExcalibur_Armor_01", hull).Fill(0.2f, 0.7f, 1.7f).Put(gun, Slipway.Polar(a, 0.72f, 1.5f), new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                Slipway.Works("VoidWhale_Parts_Lazer", 0.5f).Fill(0.16f, 2.2f, 0.16f).Put(gun, Slipway.Polar(a + 0.785f, 0.6f, 2f), new Vector3(90f, 0f, 0f));
            }
            Kitbash.Join(gun);
            muzzle = Slipway.Joint(gun, "Muzzle", new Vector3(0f, 0f, 4.4f));
            charge = MeshKit.Child(muzzle, "Charge", Look.HaloCard, glare, new Vector3(0f, 0f, 0.1f), Vector3.zero, 0.01f).transform;
            cannon = Bones.Gun(mount, gun, 60f, 55f, 55f, 260f);
            Heart("Reactor", 72, Reactor, 0.3f);
            Ride(Core, Slipway.Joint(body, "Reactor seat", new Vector3(0f, 0f, -0.72f)));
            for (int k = 0; k < 3; k++) Lamp(Core.T, Slipway.Turned("gate reactor ring" + k, 28, -0.08f, 1.46f + k * 0.2f, 0f, 1.55f + k * 0.2f, 0.08f, 1.46f + k * 0.2f, 0f, 1.41f + k * 0.2f), new Vector3(0f, 0f, -0.06f - k * 0.05f));
        }

        /// <summary>The shield: a bubble over her bow that the three emitters hold up.</summary>
        void BuildShield()
        {
            bubble = Slipway.Joint(body, "Shield", new Vector3(0f, 0f, -0.2f), new Vector3(-90f, 0f, 0f));
            var line = new Vector2[9];
            for (int i = 0; i < 9; i++) { float a = i / 8f * Mathf.PI * 0.5f; line[i] = new Vector2(3.5f * Mathf.Cos(a), 5.4f * Mathf.Sin(a)); }
            Slipway.Bit(bubble, "Skin", MeshKit.Keep("gate shield", () => Smith.Membrane(line, 36, 1f, 9, 0.02f)), field);
            for (int k = 0; k < 9; k++)
            {
                var path = new Vector3[8];
                for (int i = 0; i < 8; i++) { float a = i / 7f * 1.45f, b = k * Tunnel.TwoPi / 9f + i * 0.09f; path[i] = new Vector3(Mathf.Cos(b) * 3.52f * Mathf.Cos(a), 5.42f * Mathf.Sin(a), Mathf.Sin(b) * 3.52f * Mathf.Cos(a)); }
                Slipway.Bit(bubble, "Vein", Foundry.Rod("gate vein" + k, 4, 0.025f, 0.01f, path), Look.Glow(Shield, 0.9f));
            }
            Kitbash.Join(bubble);
            bubble.localScale = Vector3.zero;
        }

        /// <summary>A shield ship: an escort with an emitter dish on a hinged boom under it, kept on the reactor.</summary>
        void BuildEscort(int i)
        {
            Escort e = ships[i] = new Escort();
            float a = i * Tunnel.TwoPi / Ships + Mathf.PI / 2f;
            e.Seat = NewNode("Shield ship seat");
            e.In.At = 1f;
            e.Part = WeakPoint("Shield ship " + (i + 1), a, 0.4f, 20, Shield, 0.95f, -2.6f, 1.4f);
            Ride(e.Part, e.Seat);
            Transform t = e.Part.T, hold = Slipway.Joint(t, "Escort");
            Transform s = Slipway.Warship(hold, "StriderOx", 0, 3.7f, new Vector3(2.4f, 1.3f, 3.7f), new Color(3f, 3.5f, 4.2f), steel, dark);
            s.localRotation = Quaternion.identity;      // its seat already says which way it flies
            for (int k = -1; k <= 1; k += 2)
            {
                Slipway.Works("Bridge_TurretGun", 0.5f).Fill(0.24f, 0.3f, 1.5f).Put(hold, new Vector3(k * 0.95f, -0.25f, 0.8f));
                Lamp(t, Slipway.Turned("escort emitter lamp", 10, -0.6f, 0f, -0.6f, 0.17f, 0.6f, 0.17f, 0.6f, 0f), new Vector3(k * 0.72f, 0.42f, -0.4f));
            }
            e.Muzzle = Slipway.Joint(hold, "Muzzle", new Vector3(0f, -0.2f, 1.9f));
            Transform boom = Slipway.Joint(t, "Emitter boom", new Vector3(0f, 0.4f, -0.2f));
            Slipway.Works("Bridge_TurretNeck", 0.5f).Fill(0.4f, 0.8f, 0.4f).Put(boom, new Vector3(0f, 0.3f, 0f));
            Slipway.Works("VoidWhale_Parts_Dish", 0.6f).Fill(1.2f, 1.2f, 0.4f).Put(boom, new Vector3(0f, 0.82f, 0f), new Vector3(-90f, 0f, 0f));
            Kitbash.Join(boom);
            Lamp(t, MeshKit.Octa(0.24f, 0.3f, 0.24f), new Vector3(0f, 1.5f, -0.2f));
            e.Boom = Bones.Bend(boom, Vector3.right, -30f, 30f, 2f, 0.7f);
            e.Emitter = Slipway.Joint(t, "Emitter", new Vector3(0f, 1.5f, -0.2f));
            e.Beam = Slipway.Bit(NewNode("Shield link"), "Link", Slipway.Sleeve, link);
            e.Beam.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- the fight

        protected override void OnPartDestroyed(Part p)
        {
            foreach (Escort e in ships) if (e.Part == p) { e.Gone = true; e.Beam.gameObject.SetActive(false); }
            carousel *= 1.15f;
            flash = 1f;
            frame.Kick(new Vector3(0f, 0f, 2f), new Vector3(0f, 0f, 14f));
            if (AnyPartAlive) return;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.9f);
            Juice.I.Shake(0.6f);
            Juice.I.Flash(Shield, 0.35f);
        }

        float SegmentAngle(int i) => i * Tunnel.TwoPi / Segments + ringAt;

        /// <summary>Every segment lifts off its furnace but those over the gap, and a shot comes out from under each.</summary>
        IEnumerator Volley(int count, float gapDegrees, float speed)
        {
            float safe = Random.value * Tunnel.TwoPi, gap = gapDegrees * Mathf.Deg2Rad * 0.5f;
            locked = true;
            AudioHub.I.Play(Sfx.Back, 0.7f, 0.5f);
            yield return Wait(0.25f);
            for (int i = 0; i < Segments; i++) if (Mathf.Abs(Tunnel.Delta(safe, SegmentAngle(i))) > gap) lift[i] = 1.1f;
            yield return Wait(0.75f);
            for (int i = 0; i < count; i++)
            {
                float a = safe + gap + (Tunnel.TwoPi - gap * 2f) * (i + 0.5f) / count;
                G.Shots.FireEnemy(BodyPos + Slipway.Polar(a, 5.3f, -1f), a, speed, 1.2f);
                if (i % 2 == 0) Effects.I.Muzzle(BodyPos + Slipway.Polar(a, 5.3f, -0.8f), Hot, 1f);
            }
            frame.Kick(new Vector3(0f, 0f, 2.4f), Vector3.zero);
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.45f);
            yield return Wait(0.2f);
            locked = false;
        }

        /// <summary>One shield ship breaks formation, turns its nose on you and fires, then swings back into line.</summary>
        IEnumerator Strafe(int count, float every, float speed)
        {
            Part p = RandomLivePart();
            Escort e = p == null ? null : Array.Find(ships, s => s.Part == p);
            if (e == null) yield break;
            e.Firing = 0.5f + count * every + 0.15f;
            yield return Wait(0.5f);
            for (int i = 0; i < count && !e.Gone; i++)
            {
                if (PlayerReady) G.Shots.FireEnemy(e.Muzzle.position, G.Player.Angle, speed, 1.1f);
                Effects.I.Muzzle(e.Muzzle.position, Shield, 0.8f);
                AudioHub.I.Play(Sfx.Hit, 0.3f, 1.4f);
                yield return Wait(every);
            }
        }

        /// <summary>A corkscrew out of the cannon, which turns to throw each shot.</summary>
        IEnumerator Corkscrew(int shots, float step, float every, float speed)
        {
            float a = PlayerReady ? G.Player.Angle + Mathf.PI * 0.6f : 0f, dir = Random.value < 0.5f ? 1f : -1f;
            aim = a;
            yield return Wait(0.35f);
            for (int i = 0; i < shots; i++, a += step * dir)
            {
                aim = a;
                G.Shots.FireEnemy(muzzle.position, a, speed, 1f);
                if (i % 3 == 0) { cannon.Fire(0.15f); Effects.I.Muzzle(muzzle.position, Hot, 1f); }
                yield return Wait(every);
            }
            aim = float.NaN;
        }

        float aim = float.NaN;      // where the cannon points, when it isn't following you

        /// <summary>The cannon winds up, looks down the line it will take, and carries one beam once right round the ring.</summary>
        IEnumerator GreatBeam()
        {
            float start = PlayerReady ? G.Player.Angle + Mathf.PI * 0.75f : 0f, dir = Random.value < 0.5f ? 1f : -1f, rate = Halved ? 1.3f : 1.15f;
            aim = start;
            wind.Go();
            for (int i = 0; i < Segments; i++) lift[i] = 0.25f + 0.07f * i;
            beam = SweptBeam.Create(G.HazardRoot, () => muzzle.position, start, rate * dir, 1.15f, Tunnel.TwoPi / rate, 0.15f, Reactor);
            G.AddHazard(beam);
            while (beam != null && !beam.Dead && beam.Lit)
            {
                aim = beam.Angle;
                yield return null;
            }
            aim = float.NaN;
        }

        protected override IEnumerator Round()
        {
            if (AnyPartAlive)
            {
                yield return Volley(12, 65f, 13f);
                yield return Wait(0.5f);
                yield return Strafe(4, 0.17f, 18f);
                yield return Wait(0.4f);
                yield return Corkscrew(12, 0.5f, 0.09f, 14f);
                yield return Wait(0.7f);
                yield break;
            }
            yield return GreatBeam();
            yield return Wait(0.5f);
            yield return Corkscrew(24, 0.27f, 0.06f, 15f);
            yield return Wait(0.4f);
            yield return Volley(16, 55f, 14f);
            yield return Wait(0.6f);
            yield return AimedBurst(() => muzzle.position, 6, 0.12f, 21f);
            yield return Wait(0.6f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            wind.Tick(dt);
            bool shut = AnyPartAlive, fight = State == St.Fight, burning = beam != null && !beam.Dead && beam.Burning;
            if (!dying) SpinSpeed = Mathf.MoveTowards(SpinSpeed, carousel, 0.4f * dt);
            // The ring works round a segment at a time: it turns, locks, and waits.
            float step = Mathf.Repeat(FightTime, 3.2f);
            ringSpeed = Mathf.MoveTowards(ringSpeed, dying || burning || locked ? 0f : step < 1.1f ? Mathf.Sin(step / 1.1f * Mathf.PI) * 0.75f : 0f, 3f * dt);
            ringAt = Tunnel.Wrap(ringAt - ringSpeed * dt);
            ring.localRotation = Quaternion.Euler(0f, 0f, ringAt * Mathf.Rad2Deg);
            for (int i = 0; i < Segments; i++)
            {
                lift[i] -= dt;
                float up = lift[i] > 0f ? 40f : 0f;
                // The armour ducks out of the beam's way as it comes by.
                if (burning) up = Mathf.Max(up, 62f * Mathf.Clamp01(1.35f - Mathf.Abs(Tunnel.Delta(SegmentAngle(i), beam.Angle)) * 2f));
                if (!dying) segments[i].Aim = Mathf.Max(up, wind.Mix(0f, 34f, 0f));
            }
            for (int i = 0; i < Leaves; i++) leaves[i].Aim = shut ? 0f : 100f;
            CoreOpen = !shut && fight && leaves[0].Angle > 60f;
            frame.Shift = wind.Mix(Vector3.zero, new Vector3(0f, 0f, 0.9f), new Vector3(0f, 0f, -0.3f)) + (burning ? new Vector3(0f, 0f, 0.5f) : Vector3.zero);
            if (!dying) frame.Lean = burning ? new Vector3(-Mathf.Sin(beam.Angle), Mathf.Cos(beam.Angle), 0f) * 3f : Vector3.zero;

            if (float.IsNaN(aim)) { if (PlayerReady && fight) cannon.Track(G.Player.Position); else cannon.Rest(); }
            else cannon.Track(Tunnel.Ring(aim));
            float glow = burning ? 2.6f + 0.4f * Mathf.Sin(FightTime * 40f) : 2.8f * wind.Draw;
            charge.localScale = Vector3.one * Mathf.Max(0.01f, glow);
            charge.rotation = Quaternion.identity;

            flash = Mathf.MoveTowards(flash, 0f, dt * 2.5f);
            shield = Mathf.MoveTowards(shield, shut && fight ? 1f : 0f, dt * (shut ? 1f : 2.4f));
            bubble.localScale = Vector3.one * (shield > 0.01f ? Tunnel.EaseOut(shield) : 0f);
            bubble.Rotate(0f, 14f * dt, 0f, Space.Self);
            field.SetColor("_BaseColor", Shield * (0.75f * shield + 1.6f * flash));
            for (int i = 0; i < Ships; i++) PoseEscort(ships[i], dt, fight);
        }

        /// <summary>It holds its place in the circle, belly out, nose along its path; to fire it dips inward and turns its nose on you.</summary>
        void PoseEscort(Escort e, float dt, bool fight)
        {
            if (e.Gone) return;
            e.Firing -= dt;
            bool on = e.Firing > 0f;
            e.In.Tick(on ? 0.84f : 0.98f, 1.1f, 0.8f, dt);
            e.Nose.Tick(on ? 1f : 0.3f, 1.3f, 0.8f, dt);
            e.Bank.Tick(on ? 0f : SpinSpeed * 26f, 1f, 0.8f, dt);
            float a = e.Part.Angle + Spin;
            Vector3 inward = -Slipway.Polar(a, 1f), along = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
            e.Seat.localPosition = Slipway.Polar(a, R * e.In.At, -2.6f - 0.9f * e.Nose.At);
            Quaternion fly = Quaternion.LookRotation(along, inward) * Quaternion.Euler(0f, 0f, e.Bank.At);
            Vector3 at = PlayerReady ? G.Player.Position - e.Seat.position : Vector3.back;
            e.Seat.rotation = Quaternion.Slerp(fly, Quaternion.LookRotation(at, inward), Mathf.Clamp01(e.Nose.At));
            e.Boom.Aim = on ? 14f : 0f;
            e.Lit = Mathf.MoveTowards(e.Lit, fight ? 1f : 0f, dt * 1.4f);
            bool show = e.Lit > 0.02f && State != St.Dying;
            if (e.Beam.gameObject.activeSelf != show) e.Beam.gameObject.SetActive(show);
            if (!show) return;
            Vector3 from = e.Emitter.position, to = body.TransformPoint(new Vector3(0f, 0f, -3.6f));
            to += (from - to).normalized * 1.7f;
            Slipway.Span(e.Beam, from, Vector3.Lerp(from, to, e.Lit), 0.1f + 0.035f * Mathf.PerlinNoise(FightTime * 9f, a));
        }

        /// <summary>The blasts run once round the ring, slamming each segment shut as they go, and only then does she go up behind the closed gate.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            if (beam != null) beam.Remove();
            SpinSpeed = 0f;
            aim = float.NaN;
            for (int i = 0; i < Segments; i++) segments[i].Aim = 48f;
            Bones.Jolt(2f);
            frame.Lean = new Vector3(5f, 0f, 3f);
            yield return Wait(0.5f);
            for (int n = 0; n < Segments * 2; n++)
            {
                int i = n % Segments;
                Vector3 at = segments[i].T.TransformPoint(new Vector3(0f, 1.2f, -0.6f));
                Vfx.I.Fireball(at, n < Segments ? 1.3f : 1.9f, Hot);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 0.7f + 0.02f * n);
                Juice.I.Shake(0.2f);
                if (n >= Segments) { segments[i].Aim = 0f; segments[i].Kick(-420f); }
                yield return Wait(Mathf.Lerp(0.15f, 0.06f, n / (Segments * 2f)));
            }
            yield return Wait(0.35f);
            Blast(7f);
        }

        void OnDestroy() { Destroy(field); Destroy(link); Destroy(glare); }
    }

    /// <summary>
    /// One heavy beam from a gun, carried round the ring at a steady rate (RSG-T204). First a thread shows where it will start; then it is
    /// a stream of fire that runs from the muzzle through the ring. A roll through it is safe.
    /// </summary>
    public sealed class SweptBeam : Standing
    {
        Func<Vector3> from;
        float start, rate, half;
        Transform core, burn;
        Material heat;

        public static SweptBeam Create(Transform parent, Func<Vector3> from, float start, float rate, float warn, float seconds, float half, Color hue)
        {
            SweptBeam b = New<SweptBeam>(parent, "Swept beam", warn, seconds, false);
            b.from = from; b.start = start; b.rate = rate; b.half = half;
            b.heat = Look.Halo(hue, 1.5f);
            b.core = Blaze.Beam(b.transform, "Core", hue);
            b.burn = MeshKit.Child(b.transform, "Burn", Look.HaloCard, b.heat, Vector3.zero, Vector3.zero, 0.01f).transform;
            b.Draw(0f);
            return b;
        }

        float AngleAt(float at) => start + rate * Mathf.Clamp(at - WarnTime, 0f, Hold);
        public float Angle => Tunnel.Wrap(AngleAt(Age));
        /// <summary>Warned or burning: the gun should stay on it.</summary>
        public bool Lit => Age < LiveTo;
        public bool Burning => Live;

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.72f && Mathf.Abs(Tunnel.Delta(Mathf.Atan2(p.y, p.x), AngleAt(at))) < half + hull;

        protected override void Draw(float dt)
        {
            Vector3 a = from(), ship = Tunnel.Ring(AngleAt(Age)), b = a + (ship - a) * 1.3f;
            float grow = Live ? Mathf.Clamp01((Age - WarnTime) * 9f) : 0f, fade = 1f - Left01;
            float thick = Live || Left01 > 0f ? Mathf.Lerp(0.05f, 0.34f, Live ? grow : 1f) * fade : 0.03f + 0.02f * Warned01;
            core.SetPositionAndRotation(a, Quaternion.LookRotation(b - a));
            core.localScale = new Vector3(thick, thick, (b - a).magnitude);
            burn.position = ship;
            burn.localScale = Vector3.one * Mathf.Max(0.01f, 3.4f * grow * fade);
            if (Live && Random.value < 0.4f) Effects.I.Sparks(ship * 1.02f, new Color(1f, 0.6f, 0.3f), 1);
            if (Live) Juice.I.Shake(0.02f);
        }

        protected override void OnStrike()
        {
            Effects.I.Muzzle(from(), Color.white, 3f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.6f);
            Juice.I.Shake(0.5f);
        }

        protected override void OnDestroy() { Destroy(heat); base.OnDestroy(); }
    }
}
