using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The player's ship (RSG-T7, RSG-T9, RSG-T11). It lives on the ring at Z = 0 as a single angle, always
    /// facing the tunnel centre, with eased orbit speed and a bank into turns. The barrel roll throws it straight
    /// across the diameter (3 o'clock lands at 9): the ship flies nose first through the middle, rolling about its long
    /// axis, and pulls over to face the centre again as it lands (RSG-T87). Shots miss it on the way; anything solid
    /// doesn't (RSG-T88). Nothing marks where it will land. The roll then recharges from empty. RSG-T78 dresses the move: ribbons off
    /// the wing tips, a landing sparkle, a clench of the edges and a small zoom kick; plus muzzle flashes and engine exhaust.
    /// </summary>
    public sealed class PlayerShip : MonoBehaviour
    {
        public float Angle { get; private set; } = -Mathf.PI * 0.5f;
        public bool Alive { get; private set; }
        public bool Rolling { get; private set; }
        public int Power { get; private set; } = 1;      // 1 single laser, 2 twin laser, 3 plasma (RSG-T68)

        /// <summary>The gun's name, for the banner when a new one is fitted.</summary>
        public string WeaponName => Power >= 3 ? "PLASMA" : Power == 2 ? "TWIN LASER" : "LASER";
        public float RollReady01 => Mathf.Clamp01(1f - rollCooldownLeft / Mathf.Max(0.01f, Tuning.D.rollCooldown * Loadout.RollCharge));
        /// <summary>Shots, beams and blasts miss: rolling, just landed, or shielded.</summary>
        public bool Invulnerable => !Alive || Rolling || graceLeft > 0f || shieldLeft > 0f;
        /// <summary>The roll is a weapon (RSG-T327): whatever flies into it is what breaks. Scenery and hulls are not impressed.</summary>
        public bool Ramming => Alive && (Rolling || graceLeft > 0f);
        /// <summary>Nothing at all can hurt it: the few seconds after a respawn (RSG-T88).</summary>
        public bool Shielded => !Alive || shieldLeft > 0f;
        /// <summary>1 just after a roll was asked for before it had recharged, fading to 0.</summary>
        public float RollDenied01 => Mathf.Clamp01(deniedLeft / DeniedTime);
        /// <summary>1 as the recharge completes, fading to 0.</summary>
        public float RollReadyFlash01 => Mathf.Clamp01(readyFlash);
        public bool Controllable { get; set; } = true;
        public Vector3 Position => transform.position;
        public ShipModel Fighter => body;
        public int RollCount { get; private set; }

        Transform model;
        Transform shieldRing;
        ShipModel body;
        RollGlow glow;
        static readonly Color PlasmaFlash = new Color(0.55f, 0.8f, 1f);
        float velocity;
        float fireTimer;
        // How far off the nose each gun's line of fire is. Whatever is fitted, the guns fire in turn, left and right (RSG-T178).
        const float LaserLine = 0.09f, PlasmaLine = 0.1f;
        int gun = 1;
        const float DeniedTime = 0.35f;
        // How far the nose tips into the tunnel (RSG-T178). A shot runs in at 85 degrees; the ship points along it, held a
        // touch higher so its top still shows.
        const float NoseTip = 88f;
        const float RollTurns = 900f;              // two and a half turns: with the half turn of the far side, it lands right side up
        float rollT, rollFrom, rollDir = 1f, rollCooldownLeft, graceLeft, shieldLeft, deniedLeft, readyFlash;
        float bank, lead;
        Vector3 rollStart, rollEnd;

        public static PlayerShip Create(Transform parent)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<PlayerShip>();
            p.BuildModel();
            p.gameObject.SetActive(false);
            return p;
        }

        void BuildModel()
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            Rig(0);
            shieldRing = MeshKit.Make("Shield", MeshKit.Circle(1.4f, 32), Look.Glow(Look.ShipTrim, 1.6f), transform).transform;
        }

        int rigged = -1;
        void Rig(int kind)
        {
            rigged = kind;
            body = ShipModel.Create(model, kind);
            glow = RollGlow.Create(model, body);
            ShipMirror.Create(this, body);
        }

        /// <summary>The ship chosen at the rendezvous in place of the one flown (RSG-T193).</summary>
        internal void Refit()
        {
            if (rigged == Loadout.Current) return;
            if (TryGetComponent(out ShipMirror mirror)) DestroyImmediate(mirror);
            // Gone before the new one is looked over for its parts.
            Destroy(glow.gameObject);
            Destroy(body.gameObject);
            Rig(Loadout.Current);
        }

        /// <summary>How far the ship is in the hands of whoever is docking it, 0 to 1, and where they hold it (RSG-T193).</summary>
        internal float Held { get; set; }
        internal Vector3 HeldAt { get; set; }

        /// <summary>A current pushing the ship round the ring (the Giant Mouth's undertow, RSG-T58); not mid-roll.</summary>
        public void Drift(float radiansPerSec, float dt)
        {
            if (Alive && !Rolling) Angle = Tunnel.Wrap(Angle + radiansPerSec * dt);
        }

        public void Spawn(bool fresh, float angle = -Mathf.PI * 0.5f)
        {
            Alive = true;
            Rolling = false;
            velocity = bank = lead = 0f;
            deniedLeft = readyFlash = 0f;
            Angle = Tunnel.Wrap(angle);
            model.localScale = Vector3.one;
            rollCooldownLeft = 0f;
            graceLeft = 0f;
            shieldLeft = fresh ? 0.5f : 2.2f;
            if (fresh) { Power = 1; Held = 0f; }
            Refit();
            Power = Mathf.Max(Power, Loadout.LeastGun);      // RSG-T193
            gameObject.SetActive(true);
            Place(Tunnel.Ring(Angle), Angle, 0f);
        }

        public void Hide() { Alive = false; gameObject.SetActive(false); }

        public void PowerUp() => Power = Mathf.Min(3, Power + 1);

        public void Kill()
        {
            if (!Alive) return;
            Alive = false;
            glow.Out();
            if (!Loadout.KeepsGun) Power = Mathf.Max(1, Power - 1);
            Vfx.I.Fireball(transform.position, 1.6f, Look.ShipTrim);
            Breakup.I.Scatter(body.transform, transform.position, Vector3.zero, 1.3f, 1.7f, 0.45f, 26);
            Effects.I.Burst(transform.position, Look.ShipTrim, 1.8f, 16, false);
            AudioHub.I.Play(Sfx.PlayerDie, 0.9f);
            Juice.I.Shake(0.85f);
            Juice.I.Flash(Look.Danger, 0.45f);
            Juice.I.Clench(1f);
            Juice.I.HitStop(0.12f);
            gameObject.SetActive(false);
        }

        public void Tick(float dt, Game game)
        {
            if (!Alive) return;
            TuningData t = Tuning.D;
            GameInput input = GameInput.I;
            bool charging = rollCooldownLeft > 0f;
            rollCooldownLeft -= dt;
            graceLeft -= dt;
            shieldLeft -= dt;
            deniedLeft -= dt;
            readyFlash -= dt * 2.2f;
            if (charging && rollCooldownLeft <= 0f)
            {
                readyFlash = 1f;
                AudioHub.I.Play(Sfx.PowerUp, 0.22f, 1.7f);
            }

            if (Rolling)
            {
                rollT += dt / Mathf.Max(0.05f, t.rollDuration);
                float e = Mathf.Clamp01(rollT);
                Vector3 p = RollPoint(e);
                transform.position = p;
                PoseRoll(e);
                Vfx.I.RollProgress(e, body.WingTip(0), body.WingTip(1));
                if (rollT >= 1f)
                {
                    Rolling = false;
                    Angle = Tunnel.Wrap(rollFrom + Mathf.PI);
                    graceLeft = t.rollGrace;
                    rollCooldownLeft = t.rollCooldown * Loadout.RollCharge;
                    velocity *= 0.3f;
                    bank = lead = 0f;
                    model.localScale = Vector3.one;
                    Place(Tunnel.Ring(Angle), Angle, 0f);
                    // Landing (RSG-T78): the ribbons start to fade and a twinkle of glints marks the spot. No ring.
                    Vfx.I.RollLand();
                    Effects.I.Sparkle(transform.position, Look.ShipTrim, 9);
                }
            }
            else
            {
                float axis = Controllable ? input.RotateAxis : 0f;
                float target = axis * t.orbitSpeed * Loadout.Turn;
                velocity = Mathf.MoveTowards(velocity, target, t.orbitAccel * Loadout.Turn * dt);
                float slide = Controllable ? input.SlideRadians * Loadout.Turn : 0f;
                Angle = Tunnel.Wrap(Angle + velocity * dt + slide);
                float turn = velocity + (dt > 0f ? slide / dt : 0f) * 0.25f;
                // The nose leads: into the way it is steered, and into the way the course bends ahead. The bank follows the nose.
                float bend = Railscape.I != null ? Vector3.Dot(Railscape.I.Bend(34f) - Railscape.I.Bend(0f), Tunnel.FaceCentre(Angle) * Vector3.right) / 34f * Mathf.Rad2Deg : 0f;
                lead = Mathf.Lerp(lead, Mathf.Clamp(-turn * 6f - Mathf.Clamp(bend, -14f, 14f), -30f, 30f), 1f - Mathf.Exp(-dt * 8f));
                bank = Mathf.Lerp(bank, Mathf.Clamp(lead * 2.1f, -58f, 58f), 1f - Mathf.Exp(-dt * 12f));
                Place(Tunnel.Ring(Angle), Angle, bank);
                if (Held > 0f) Hold();
                if (Controllable && input.RollPressed)
                {
                    if (rollCooldownLeft <= 0f) StartRoll();
                    else if (deniedLeft <= 0f) { deniedLeft = DeniedTime; AudioHub.I.Play(Sfx.Back, 0.5f, 0.7f); }
                }
            }

            // What is left over of the beat carries on into the next shot, so the two guns keep an even left, right, left (RSG-T247).
            fireTimer = Mathf.Max(fireTimer - dt, -dt);
            if (Controllable && !Rolling && input.FireHeld && fireTimer <= 0f)
            {
                gun = 1 - gun;
                float late = Mathf.Max(0f, -fireTimer);
                float side = gun == 0 ? -1f : 1f;
                body.Recoil(gun, Power >= 3 ? 1f : 0.45f);
                if (Power >= 3)
                {
                    // Plasma (RSG-T68, RSG-T96): big balls, one line then the other. Each hits for three, so it does over one
                    // and a half times the twin's damage.
                    fireTimer += t.fireInterval * 0.9f * Loadout.Beat;
                    game.Shots.FirePlasma(Angle + side * PlasmaLine, 3, late);
                    Vfx.I.Wake(body.Muzzle(gun), PlasmaFlash, 1.9f);
                    AudioHub.I.Play(Sfx.Shot, 0.4f, gun == 1 ? 0.74f : 0.66f);
                }
                else
                {
                    // The twin laser is both guns running at once: staggered evenly, at well over the single laser's rate.
                    fireTimer += (Power == 1 ? t.fireInterval : t.fireInterval * 0.6f) * Loadout.Beat;
                    game.Shots.FirePlayer(Angle + side * LaserLine, 1, late);
                    Effects.I.Muzzle(body.Muzzle(gun), Look.PlayerShot, 0.55f);
                    AudioHub.I.Play(Sfx.Shot, Power == 1 ? 0.35f : 0.26f, gun == 1 ? 1.03f : 0.97f);
                }
            }

            bool shieldOn = shieldLeft > 0f;
            shieldRing.gameObject.SetActive(shieldOn || graceLeft > 0f);
            if (shieldOn) model.gameObject.SetActive(Mathf.Repeat(Time.time * 12f, 1f) > 0.3f);
            else model.gameObject.SetActive(true);

            // Thrusters (RSG-T95): the flames stream out of the ship's tail and bend round behind it as it orbits,
            // burning harder the faster it goes, and flat out through a roll.
            float throttle = Rolling ? 1f : 0.45f * Mathf.Clamp01(Mathf.Abs(velocity) / Mathf.Max(0.1f, t.orbitSpeed));
            body.Tick(dt, Power, throttle);
            AudioHub.I.Place.Burn(throttle);
            glow.Tick(dt, RollReady01, Rolling, RollReadyFlash01, RollDenied01);
            if (model.gameObject.activeSelf) Vfx.I.Exhaust(body.Nozzle(0), body.Nozzle(1), -model.up, throttle);
        }

        /// <summary>The roll's route, e from 0 to 1: straight across the diameter, lifting toward the camera.</summary>
        Vector3 RollPoint(float e)
        {
            // A quick push off, then steady: most of the crossing is at full speed, so the roll is seen in flight.
            float along = Mathf.Lerp(e, Tunnel.EaseInOut(e), 0.6f);
            Vector3 p = Vector3.Lerp(rollStart, rollEnd, along);
            p.z = -Mathf.Sin(along * Mathf.PI) * 3.2f;
            return p;
        }

        /// <summary>
        /// The ship's attitude through the roll (RSG-T87, RSG-T178): its nose comes up level and leads straight across the
        /// middle while it turns about its long axis, then drops into the tunnel again as it lands. Two and a half turns
        /// come out exactly as the pose it keeps on the far side.
        /// </summary>
        void PoseRoll(float e)
        {
            float pitch = e < 0.3f ? NoseTip * (1f - Tunnel.EaseInOut(e / 0.3f)) : (180f - NoseTip) * Tunnel.EaseInOut((e - 0.6f) / 0.4f);
            transform.rotation = Tunnel.FaceCentre(rollFrom);
            model.localRotation = Quaternion.AngleAxis(pitch, Vector3.right) * Quaternion.AngleAxis(e * RollTurns * rollDir, Vector3.up);
            model.localScale = Vector3.one * (1f + 0.45f * Mathf.Sin(e * Mathf.PI));      // nearer the camera: the turn reads
        }

        void StartRoll()
        {
            Rolling = true;
            RollCount++;
            rollT = 0f;
            rollDir = velocity < 0f ? -1f : 1f;      // rolls the way it was turning
            deniedLeft = 0f;
            rollFrom = Angle;
            rollStart = Tunnel.Ring(Angle);
            rollEnd = Tunnel.Ring(Angle + Mathf.PI);
            AudioHub.I.Play(Sfx.Roll, 0.8f);
            // RSG-T78: ribbons off the wing tips, a high whoosh over the roll sound, a clench of the edges and a zoom kick.
            Vfx.I.RollBegin();
            AudioHub.I.Play(Sfx.WallPass, 0.4f, 1.8f);
            Juice.I.Clench(0.45f);
            Juice.I.Kick(5f);
            if (GameInput.I.LastRollSource == "Flick") AudioHub.I.Play(Sfx.Flick, 0.5f);
            Juice.I.Shake(0.18f);
        }

        /// <summary>Between the ring and the cradle: level and right way up as it comes in.</summary>
        void Hold()
        {
            transform.position = Vector3.Lerp(transform.position, HeldAt, Held);
            transform.rotation = Quaternion.Slerp(transform.rotation, Tunnel.FaceCentre(-Mathf.PI * 0.5f), Held);
        }

        void Place(Vector3 pos, float angle, float bankDeg)
        {
            transform.position = pos;
            transform.rotation = Tunnel.FaceCentre(angle);
            // Nose down the tunnel along the line of fire, swung toward where it is going and banked into the turn.
            model.localRotation = Quaternion.AngleAxis(NoseTip, Vector3.right) * Quaternion.AngleAxis(lead, Vector3.forward) * Quaternion.AngleAxis(bankDeg, Vector3.up);
        }
    }
}
