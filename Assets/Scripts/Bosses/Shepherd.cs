using System;
using System.Collections;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 59, CONFESSION: THE SHEPHERD (RSG-T135), the leader's own warship, built round a sounding horn on a gimbal, with one small lit bridge over it
    /// and one figure at the glass. Twelve plates stand round the horn's mouth, and before each broadcast they take the shape the sound will have:
    /// where they fold in, the wall that comes will be open. Between broadcasts he turns the horn on one side of the ring to draw breath, and from
    /// there, and only from there, you can see right down it to the core. What he does with the breath comes the same way.
    /// </summary>
    public sealed class Shepherd : KitBoss
    {
        const int Plates = 12, Rings = 4;
        static readonly Color Voice = new Color(1f, 0.86f, 0.62f), Heat = new Color(1f, 0.7f, 0.36f);

        /// <summary>The core is at the bottom of the horn: seen only by whoever the horn is turned on.</summary>
        sealed class DownTheBarrel : Lock
        {
            internal float Facing;
            internal bool Drawing;
            public override bool Open(Part p) => Drawing;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Drawing ? Facing : float.NaN;
        }

        readonly Skeleton.Hinge[] plates = new Skeleton.Hinge[Plates];
        readonly Transform[] rings = new Transform[Rings], drives = new Transform[3];
        readonly MeshRenderer[] throat = new MeshRenderer[5];
        readonly MeshRenderer[] streaks = new MeshRenderer[14];
        readonly DownTheBarrel barrel = new DownTheBarrel();
        readonly Skeleton.Beat blow = new Skeleton.Beat(0.3f, 0.09f, 0.12f, 0.5f);
        Skeleton.Float keel;
        Skeleton.Spring3 aim;
        Transform rig, ship, horn, mouth, seat, figure;
        MeshRenderer window;
        Vector3 aimAt;
        int nodes;
        float phase, shape, draw, folded, hush;

        protected override float Uptime => 0.22f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 3f;
            Material plate = Skins.Of(Surface.Plate, new Color(0.24f, 0.19f, 0.24f), 3f, 0.05f), dark = Skins.Of(Surface.Plate, new Color(0.085f, 0.075f, 0.095f), 2.4f, 0.04f), brass = Skins.Of(Surface.Plate, new Color(0.46f, 0.3f, 0.13f), 2.4f, 0.08f), pale = Skins.Of(Surface.Plate, new Color(0.38f, 0.33f, 0.3f), 2f, 0.06f);
            rig = NewNode("Rig");
            ship = Joint(rig, "Ship", P(0f, 0.7f, 4.6f), P(0f, 180f, 0f));
            Refit.Ship(ship, "VoidWhale", 13, 17f, 1.8f, new Color(0.7f, 0.6f, 0.74f), t =>
            {
                Of("VoidWhale_Main_Body", plate).Fill(6f, 1.9f, 10f).Put(t, P(0f, 2f, 0f));
                Of("VoidWhale_Main_Body", plate).Fill(6f, 1.9f, 10f).Put(t, P(0f, -2.6f, 0f));
                Of("VoidWhale_Main_End", dark).Fill(5f, 5f, 4f).Put(t, P(0f, -0.3f, -6f));
            });
            BuildYoke(plate, dark, brass);
            BuildHorn(dark, brass, pale);
            BuildBridge(plate, dark, brass);
            for (int k = 0; k < 3; k++) drives[k] = Exhaust.Make(ship, 0.6f, 3.8f, new Color(0.84f, 0.72f, 1f), P((k - 1f) * 1.9f, 0f, -8.3f), Quaternion.identity);
            keel = Bones.Hang(rig, 0.7f, 0.85f);
            keel.Breath = 0.15f;
            keel.Roll = 0.6f;
            Heart("Core", 100, Heat, 0.1f);
            Bit(Core.T, "Lamp", Turned("shepherd core", 18, -0.5f, 0f, -0.44f, 0.4f, -0.1f, 0.62f, 0.3f, 0.5f, 0.42f, 0f), Look.Lit(Color.black));
            for (int k = 0; k < 6; k++) Bit(Core.T, "Coil", Foundry.Rod("shepherd coil", 5, 0.09f, 0.09f, P(0.62f, 0f, -0.45f), P(0.78f, 0f, 0f), P(0.6f, 0f, 0.5f)), brass, default, P(0f, 0f, 60f * k));
            Ride(Core, seat);
            Guard(barrel, Core);
            CoreOpen = true;
        }

        /// <summary>What the horn is slung in: a heavy ring out of the ship's two decks on four struts, with a trunnion either side.</summary>
        void BuildYoke(Material plate, Material dark, Material brass)
        {
            Transform y = Joint(rig, "Yoke", P(0f, 0f, 0.6f));
            Bit(y, "Ring", Turned("shepherd yoke", 36, -0.6f, 2.75f, -0.7f, 3.1f, -0.4f, 3.4f, 0.4f, 3.4f, 0.7f, 3.1f, 0.6f, 2.75f, -0.6f, 2.75f), plate);
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f;
                Vector3 at = Forge.Polar(a, 3.1f, 0.3f), back = Forge.Polar(a, 2.7f, 5f) + P(0f, 0.7f, 0f);
                Bit(y, "Strut", Foundry.Rod("shepherd strut" + k, 8, 0.36f, 0.5f, at, Vector3.Lerp(at, back, 0.5f) + Forge.Polar(a, 0.35f), back), dark);
                Bit(y, "Pad", Turned("shepherd pad", 14, -0.75f, 0f, -0.7f, 0.5f, -0.2f, 0.62f, 0.5f, 0.55f, 0.6f, 0f), brass, at);
            }
            for (int e = -1; e <= 1; e += 2) Bit(y, "Trunnion", Turned("shepherd trunnion", 16, -0.5f, 0f, -0.5f, 0.75f, 0.2f, 0.85f, 0.5f, 0.6f, 0.5f, 0f), brass, P(3.15f * e, 0f, 0f), P(0f, 90f, 0f));
            Kitbash.Join(y);
        }

        /// <summary>The horn: a throat and four flared lengths, each sliding inside the next, and twelve plates hinged round the mouth.</summary>
        void BuildHorn(Material dark, Material brass, Material pale)
        {
            horn = Joint(rig, "Horn", P(0f, 0f, 0.6f));
            Transform bottom = Joint(horn, "Driver", Vector3.zero);
            Bit(bottom, "Driver", Turned("shepherd driver", 24, 1.4f, 0.8f, 1.5f, 1.5f, 2f, 1.9f, 3.4f, 1.9f, 3.8f, 1.4f, 3.8f, 0f), dark);
            for (int k = 0; k < 5; k++) Bit(bottom, "Fin", Turned("shepherd driver fin", 24, -0.06f, 1.85f, -0.06f, 2.15f, 0.06f, 2.15f, 0.06f, 1.85f), brass, P(0f, 0f, 2.1f + 0.28f * k));
            Bit(bottom, "Cradle", Turned("shepherd cradle", 18, 0.95f, 0.72f, 1.5f, 0.95f, 1.7f, 0.95f, 1.7f, 0f), dark);
            Kitbash.Join(bottom);
            seat = Joint(horn, "Seat", P(0f, 0f, 1.15f));
            // Radius at either end of each length, from the throat out to the mouth.
            float[] r = { 0.95f, 1.25f, 1.7f, 2.35f, 3.2f };
            for (int k = 0; k < Rings; k++)
            {
                Transform s = rings[k] = Joint(horn, "Length", P(0f, 0f, RestOf(k)));
                float a = r[k], b = r[k + 1], m = Mathf.Lerp(a, b, 0.42f);
                Bit(s, "Wall", Turned("shepherd length" + k, 34, 0.62f, a, 0f, m, -0.68f, b, -0.62f, b + 0.12f, 0f, m + 0.14f, 0.62f, a + 0.14f, 0.62f, a), k % 2 == 0 ? pale : brass);
                Bit(s, "Band", Turned("shepherd band" + k, 34, -0.7f, b, -0.7f, b + 0.24f, -0.46f, b + 0.24f, -0.42f, b), brass);
                for (int n = 0; n < 12; n++) Bit(s, "Rib", Foundry.Rod("shepherd rib" + k, 5, 0.07f, 0.09f, P(a + 0.16f, 0f, 0.55f), P(m + 0.18f, 0f, 0f), P(b + 0.2f, 0f, -0.55f)), dark, default, P(0f, 0f, 30f * n + 15f));
                Kitbash.Join(s);
                throat[k] = Signals.Light(s, "Glow", Look.HaloCard, P(0f, 0f, 0.2f), b * 1.7f);
            }
            throat[4] = Signals.Light(seat, "Glow", Look.HaloCard, P(0f, 0f, -0.3f), 2.4f);
            mouth = Joint(rings[Rings - 1], "Mouth", P(0f, 0f, -0.66f));
            for (int k = 0; k < Plates; k++)
            {
                float a = k * Tunnel.TwoPi / Plates;
                Transform root = Joint(mouth, "Plate root", Forge.Polar(a, 3.25f), Refit.Spoke(a)), p = Joint(root, "Plate", Vector3.zero);
                Bit(p, "Leaf", Foundry.Sheet("shepherd plate", 6, 5, (u, v) => { float w = (u - 0.5f) * (1.62f - 0.5f * v * v + 0.3f * Mathf.Sin(v * Mathf.PI)); return P(0.1f * Mathf.Sin(v * 2.6f) - 0.24f * w * w, w, -0.1f - 1.9f * v); }, (u, v) => 0.1f * (1f - 0.4f * v)), pale);
                Bit(p, "Spine", Foundry.Rod("shepherd plate spine", 6, 0.13f, 0.05f, P(0.12f, 0f, 0f), P(0.24f, 0f, -0.9f), P(0.14f, 0f, -2f)), brass);
                for (int e = -1; e <= 1; e += 2) Bit(p, "Quill", Foundry.Rod("shepherd plate quill" + e, 5, 0.06f, 0.03f, P(0.1f, 0.1f * e, -0.2f), P(0.13f, 0.4f * e, -1f), P(0.06f, 0.42f * e, -1.7f)), brass);
                Knuckle(p, 0.62f, 0.14f, dark);
                Kitbash.Join(p);
                plates[k] = Bones.Bend(p, Vector3.up, -70f, 80f, 2f, 0.68f);
            }
            for (int k = 0; k < streaks.Length; k++) streaks[k] = Signals.Light(rig, "Breath", Signals.Bead);
        }

        static float RestOf(int k) => 0.5f - 1.12f * k;

        /// <summary>The bridge: a small house of glass on the upper deck, lit from inside, and one figure in it.</summary>
        void BuildBridge(Material plate, Material dark, Material brass)
        {
            Transform b = Joint(rig, "Bridge", P(0f, 4.3f, 0.4f)), works = Joint(b, "Works", Vector3.zero);
            Bit(works, "Foot", Foundry.Hull("shepherd bridge foot", Rib(-1f, 2.6f, 0.8f, 0.3f), Rib(1.4f, 3.2f, 1.2f, 0.4f, -0.1f), Rib(4.5f, 2.6f, 1.4f, 0.4f, -0.3f)), plate, P(0f, -0.4f, 0f));
            Bit(works, "Roof", Foundry.Hull("shepherd bridge roof", Rib(-1.15f, 2.3f, 0.2f, 0.08f), Rib(1.3f, 2.5f, 0.34f, 0.1f, 0.05f)), dark, P(0f, 1.62f, 0f));
            Bit(works, "Back", MeshKit.Box(P(2.1f, 1.7f, 0.14f)), dark, P(0f, 0.78f, 1f));
            for (int e = -1; e <= 1; e += 2)
            {
                Bit(works, "Post", MeshKit.Box(P(0.1f, 1.6f, 0.1f)), brass, P(1.02f * e, 0.78f, -0.95f));
                Bit(works, "Mullion", MeshKit.Box(P(0.06f, 1.6f, 0.06f)), brass, P(0.42f * e, 0.78f, -0.98f));
                Bit(works, "Aerial", Foundry.Rod("shepherd aerial" + e, 5, 0.07f, 0.02f, P(0.9f * e, 1.7f, 0.6f), P(1.1f * e, 3.1f, 0.9f), P(1.2f * e, 4.4f, 1.3f)), brass);
            }
            Kitbash.Join(works);
            window = Signals.Light(b, "Light", Look.HaloCard, P(0f, 0.85f, 0.5f));
            window.transform.localScale = P(3.4f, 2.6f, 1f);
            // He stands at the middle of the window in a long coat, his hands on the rail.
            Material coat = Look.Lit(new Color(0.05f, 0.042f, 0.055f), 0.04f), skin = Look.Lit(new Color(0.3f, 0.23f, 0.19f), 0.15f);
            figure = Joint(b, "Figure", P(0f, 0.02f, -0.45f));
            Bit(figure, "Coat", Turned("shepherd coat", 10, 0f, 0.26f, 0.6f, 0.17f, 0.95f, 0.23f, 1.06f, 0.09f, 1.06f, 0f), coat, default, P(-90f, 0f, 0f));
            Bit(figure, "Head", MeshKit.Ico(0.12f, 1), skin, P(0f, 1.19f, 0f));
            for (int e = -1; e <= 1; e += 2) Bit(figure, "Arm", Foundry.Rod("shepherd arm" + e, 5, 0.065f, 0.045f, P(0.2f * e, 0.92f, 0f), P(0.33f * e, 0.68f, -0.1f), P(0.26f * e, 0.56f, -0.3f)), coat);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            bool late = Halved;
            int count = late ? 4 : 3;
            for (int n = 0; n < count; n++)
            {
                // The plates take the shape of it, then it comes.
                nodes = late ? 2 + UnityEngine.Random.Range(0, 3) : 2 + (n + 1) % 3;
                phase = UnityEngine.Random.Range(0, Plates) * Tunnel.TwoPi / Plates;
                AudioHub.I.Play(Sfx.Warning, 0.45f, 0.7f + 0.12f * nodes);
                yield return Ease(v => shape = v, 0f, 1f, 0.45f);
                yield return Wait(late ? 0.3f : 0.45f);
                blow.Go();
                yield return Wait(0.36f);
                Say(nodes, phase);
                if (late && n == count - 1)
                {
                    // One straight after another, open where the first was shut.
                    phase += Mathf.PI / nodes;
                    yield return Wait(0.62f);
                    blow.Go();
                    yield return Wait(0.36f);
                    Say(nodes, phase);
                }
                yield return Wait(0.2f);
                yield return Ease(v => shape = v, 1f, 0f, 0.3f);
            }

            // He draws breath, turned on one side of you; and lets it go down the same side.
            float side = UnityEngine.Random.value < 0.5f ? 1f : -1f, at = Tunnel.Wrap(G.Player.Angle + side * UnityEngine.Random.Range(1.1f, 2f));
            barrel.Facing = at;
            aimAt = P(Mathf.Cos(at), Mathf.Sin(at), 0f);
            AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.4f);
            StartCoroutine(Ease(v => draw = v, 0f, 1f, 0.5f));
            yield return Wait(0.45f);
            barrel.Drawing = true;
            yield return Wait(late ? 1.5f : 1.8f);
            Column(at, 0.6f, Heat, 1.05f, 0.45f);
            yield return Wait(0.8f);
            blow.Go();
            yield return Wait(0.25f);
            barrel.Drawing = false;
            draw = 0f;
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.6f);
            yield return Wait(0.6f);
            aimAt = Vector3.zero;
            if (late) StartCoroutine(AimedBurst(() => mouth.position, 3, 0.16f, 14.5f, () => State != St.Fight));
            yield return Wait(0.5f);
        }

        void Say(int n, float at)
        {
            G.AddHazard(SpokenWall.Create(G.HazardRoot, Z - 3.5f, n, at, n == 2 ? 0.5f : n == 3 ? 0.44f : 0.38f, 14.5f, Voice));
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.42f + 0.06f * n);
            keel.Kick(P(0f, 0f, 3.4f), P(-6f, 0f, 0f));
            Juice.I.Shake(0.14f);
        }

        IEnumerator Ease(Action<float> set, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) { set(Mathf.Lerp(from, to, Tunnel.EaseInOut(t / seconds))); yield return null; }
            set(to);
        }

        protected override void OnHalved()
        {
            keel.Kick(P(0f, 1f, 3f), P(12f, 0f, 16f));
            foreach (Skeleton.Hinge p in plates) p.Kick(UnityEngine.Random.Range(-260f, 260f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.7f);
            Juice.I.Shake(0.4f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying;
            blow.Tick(dt);
            aim.Tick(aimAt, 1.3f, 0.85f, dt);
            // The horn on its gimbal, with the ship following it round a little.
            Vector3 lean = P(aim.At.x, aim.At.y, 0f) * 0.44f;
            horn.localRotation = Quaternion.FromToRotation(Vector3.back, (Vector3.back + lean).normalized);
            keel.Lean = P(aim.At.y * 5f + 1.5f * Mathf.Sin(FightTime * 0.5f), -aim.At.x * 6f + 2f * Mathf.Sin(FightTime * 0.33f), 0f);
            keel.Shift = P(aim.At.x * -0.5f, aim.At.y * -0.4f, 0f);
            for (int k = 0; k < Rings; k++)
            {
                // Each length slides on the one behind it: back for the breath, thrown forward with the sound; at the end, all the way in.
                float slide = blow.Mix(0f, 0.16f, -0.3f) * (k + 1) / Rings;
                rings[k].localPosition = P(0f, 0f, Mathf.Lerp(RestOf(k) + slide + draw * 0.05f * Mathf.Sin(Time.time * 34f + k), 1.6f, folded));
                rings[k].localScale = Vector3.one * Mathf.Lerp(1f, 0.34f - 0.05f * k, folded);
            }
            for (int k = 0; k < Plates; k++)
            {
                float a = k * Tunnel.TwoPi / Plates, swing = nodes > 0 ? Mathf.Abs(Mathf.Sin(nodes * (a - phase) * 0.5f)) : 0.5f;
                float idle = 22f + 5f * Mathf.Sin(FightTime * 1.1f - a * 2f), told = Mathf.Lerp(-46f, 58f, Mathf.Clamp01(swing * 1.25f - 0.1f)) + (blow.Busy ? blow.Mix(0f, -8f, 14f) : 2.5f * Mathf.Sin(Time.time * 23f + k * 2f));
                float want = Mathf.Lerp(Mathf.Lerp(idle, told, shape), 34f + 2f * Mathf.Sin(Time.time * 40f + k), draw);
                plates[k].Aim = -Mathf.Lerp(want, -66f, folded);
            }
            float quiet = 1f - hush, near = Mathf.Clamp01(1f - (CurrentZ - Z) / 60f);
            for (int k = 0; k < Rings; k++) Signals.Tint(throat[k], Heat * (quiet * near * (0.1f + 0.45f * draw * (0.7f + 0.3f * Mathf.Sin(Time.time * 18f - k * 1.3f)) + 0.5f * blow.Draw)));
            Signals.Tint(throat[4], Color.Lerp(Heat, Color.white, draw * 0.5f) * (quiet * near * (0.35f + 1.2f * draw)));
            Signals.Tint(window, new Color(1f, 0.8f, 0.5f) * Mathf.Lerp(0.75f + 0.08f * Mathf.Sin(FightTime * 2f), 0.95f, hush));
            // What he draws in: air and light, down into the mouth.
            for (int k = 0; k < streaks.Length; k++)
            {
                float u = Mathf.Repeat(Time.time * 1.3f + k * 0.618f, 1f), a = k * 2.4f, power = draw * quiet * Mathf.Sin(u * Mathf.PI);
                streaks[k].enabled = power > 0.02f;
                if (power <= 0.02f) continue;
                Vector3 end = seat.position, start = mouth.TransformPoint(P(Mathf.Cos(a) * 4.2f, Mathf.Sin(a) * 4.2f, -5f)), to = (end - start).normalized, p = Vector3.Lerp(start, end, u * u);
                Transform t = streaks[k].transform;
                t.position = p;
                t.rotation = Quaternion.LookRotation(to, Vector3.Cross(Vector3.Cross(p - Signals.Eye, to), to));
                t.localScale = P(0.16f, 1f, 1.1f + 1.4f * u);
                Signals.Tint(streaks[k], Voice * (1.1f * power));
            }
            foreach (Transform d in drives) d.localScale = Vector3.one * Mathf.Max(0.01f, quiet * (0.9f + 0.1f * Mathf.Sin(FightTime * 8f)));
        }

        protected override IEnumerator Die()
        {
            // It tries to speak once more, and goes in on itself instead, length after length. After that there is nothing at all.
            barrel.Drawing = false;
            aimAt = Vector3.zero; nodes = 0;
            blow.Go();
            Vfx.I.Fireball(seat.position, 1.4f, Heat);
            AudioHub.I.Play(Sfx.PowerUp, 0.8f, 0.3f);
            StartCoroutine(Ease(v => draw = v, draw, 1f, 0.6f));
            yield return Wait(0.8f);
            foreach (Skeleton.Hinge p in plates) p.Kick(UnityEngine.Random.Range(-300f, 300f));
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(0.7f);
            StartCoroutine(Ease(v => folded = v, 0f, 1f, 0.75f));
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                if (UnityEngine.Random.value < 0.3f) Effects.I.Sparks(horn.TransformPoint(P(UnityEngine.Random.Range(-2f, 2f), UnityEngine.Random.Range(-2f, 2f), -1f)), Heat, 3);
                yield return null;
            }
            AudioHub.I.DuckMusic(true);
            yield return Ease(v => { hush = v; draw = 1f - v; }, 0f, 1f, 0.5f);
            // He is still at the window. He turns his head to one side, to hear.
            yield return Wait(0.8f);
            yield return Ease(v => figure.localRotation = Quaternion.Euler(0f, 38f * v, -7f * v), 0f, 1f, 1.1f);
            StartCoroutine(Glide(3.4f, Mathf.PI * 0.5f, 0.35f, 92f));
            yield return Wait(3.4f);
            AudioHub.I.DuckMusic(false);
            HideAll();
            yield return Wait(0.2f);
        }
    }

    /// <summary>
    /// A wall of sound thrown down the tunnel (RSG-T135), as wide as it is, with a gap at each of its nodes. It is solid: a roll doesn't go through it. It
    /// widens as it comes, and is brightest round the gaps.
    /// </summary>
    public sealed class SpokenWall : Hazard
    {
        int gaps;
        float z, from, speed, first, half, age;
        Color color;
        Transform wall;
        MeshRenderer face;

        public static SpokenWall Create(Transform parent, float z, int gaps, float first, float half, float speed, Color color)
        {
            var w = new GameObject("Spoken Wall").AddComponent<SpokenWall>();
            w.transform.SetParent(parent, false);
            w.z = w.from = z; w.gaps = gaps; w.first = first; w.half = half; w.speed = speed; w.color = color;
            w.wall = Smith.Node(w.transform, "Wall");
            w.wall.localRotation = Quaternion.Euler(0f, 0f, first * Mathf.Rad2Deg);
            w.face = Signals.Light(w.wall, "Sound", SoundWall.Ripple(gaps, half, 0.12f, 1.34f, 5f, 0.07f));
            w.Draw();
            return w;
        }

        void Draw()
        {
            wall.localPosition = new Vector3(0f, 0f, z);
            wall.localScale = Vector3.one * Tunnel.ConeRadius(Mathf.Max(0f, z)) * Mathf.Lerp(0.35f, 1f, Tunnel.EaseOut(age / 0.4f));
            Signals.Tint(face, color * (1.05f * Mathf.Clamp01(age * 8f) * (z < 0f ? Mathf.Clamp01(1f + z / 11f) : 1f) * (0.88f + 0.12f * Mathf.Sin(age * 37f))));
        }

        bool Shut(float angle, float hull)
        {
            for (int i = 0; i < gaps; i++) if (Mathf.Abs(Tunnel.Delta(first + i * Tunnel.TwoPi / gaps, angle)) < half - hull) return false;
            return true;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            float was = z;
            z -= speed * dt;
            Draw();
            Vector2 p = game.Player.Position;
            if (was > -0.7f && z < 0.7f && game.Player.Alive && Shut(Mathf.Atan2(p.y, p.x), 0.03f)) game.PlayerCrash();
            if (z < -12f) Remove();
        }

        public override bool Threatens(float angle, float within) => z > -0.9f && z < speed * within + 0.9f && Shut(angle, 0.14f);

        public override float LaneAt(float angle)
        {
            if (z < -0.9f) return float.NaN;
            float best = angle, near = float.MaxValue;
            for (int i = 0; i < gaps; i++) { float a = first + i * Tunnel.TwoPi / gaps, d = Mathf.Abs(Tunnel.Delta(a, angle)); if (d < near) { near = d; best = a; } }
            return Tunnel.Wrap(best);
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game) => false;
        void OnDestroy() => Brine.Release(gameObject);
    }
}
