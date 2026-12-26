using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The Hydra with every neck cut away (RSG-T313). The hull splits down the middle and opens like a shell, and what it was built to hold in is loose: five new
    /// necks, of plasma this time, each let out through its own injector. There is no head on them to break. They bite down on the ring and drag round
    /// it, and while that much of the reactor is out on the lane the armour over it can't shut; or one of them lies down round the whole ring and
    /// chases its own tail. An injector is open for as long as its neck is out: break it, and that one doesn't grow again.
    /// </summary>
    public sealed partial class Hydra
    {
        const int Beads = 18, LoopBeads = 46;

        sealed class Neck2
        {
            public Part Injector;
            public Transform Seat;
            public float Angle, Grown, Bright;
            public SoftLine Line;
            public readonly SoftLine[] Jaw = new SoftLine[2];
            public MeshRenderer Flare, Heart;
            public Vector3 Tip, Way;
            /// <summary>Which bite of the present attack is its, or -1.</summary>
            public int Bite = -1;
            public bool Gone;
        }

        readonly Neck2[] plasma = new Neck2[Necks];
        readonly Skeleton.Hinge[] shells = new Skeleton.Hinge[2];
        readonly Vector3[] walk = new Vector3[LoopBeads], jawline = new Vector3[5];
        Transform vessel;
        MeshRenderer glare;
        PlasmaBites bites;
        PlasmaLoop loop;
        Neck2 looper;
        float split, petals, petalsTo, tremor;
        bool cloven, bare;

        public override bool HasSecond => true;
        protected override int SecondCore => 70;
        protected override float SecondUptime => 0.34f;

        bool Fed => System.Array.Exists(plasma, n => !n.Gone);

        // ---------------------------------------------------------------- what the hull was built round

        void BuildVessel()
        {
            Foundry.Rib B(float z, float w, float h, float c, float y = 0f) => new Foundry.Rib(z, w, h, c, y);
            vessel = Joint(hull, "Vessel", Vector3.zero);
            MeshKit.Child(vessel, "Chamber", Foundry.Lathe("hydra chamber", 20, new Vector2(0.5f, 1.2f), new Vector2(0.3f, 2.2f), new Vector2(0.7f, 2.6f), new Vector2(1.8f, 2.75f), new Vector2(3f, 2.3f), new Vector2(3.8f, 1.3f), new Vector2(4.4f, 1.2f), new Vector2(4.6f, 0f)), dark, Vector3.zero, Vector3.zero);
            for (int k = 0; k < 4; k++) MeshKit.Child(vessel, "Coil", Foundry.Lathe("hydra vessel coil" + k, 24, new Vector2(-0.16f, 2.3f), new Vector2(-0.16f, 2.86f), new Vector2(0.16f, 2.86f), new Vector2(0.16f, 2.3f), new Vector2(-0.16f, 2.3f)), k % 2 == 0 ? worn : pale, new Vector3(0f, 0f, 0.8f + k * 0.62f), Vector3.zero);
            for (int k = 0; k < 10; k++)
            {
                // Staves over the coils, and the feeds that ran up into the old necks, torn off short.
                float a = (k + 0.5f) * Tunnel.TwoPi / 10f;
                MeshKit.Child(vessel, "Stave", Foundry.Rod("hydra stave" + k, 5, 0.15f, 0.15f, Forge.Polar(a, 2.5f, 0.3f), Forge.Polar(a, 3.02f, 1f), Forge.Polar(a, 3.02f, 2.6f), Forge.Polar(a, 1.7f, 3.7f)), steel, Vector3.zero, Vector3.zero);
                if (k % 2 == 0) MeshKit.Child(vessel, "Torn feed", Foundry.Rod("hydra torn feed" + k, 6, 0.24f, 0.2f, Forge.Polar(a, 2.4f, 2.8f), Forge.Polar(a + 0.1f, 3.5f, 3.1f), Forge.Polar(a + 0.24f, 4.1f + 0.3f * (k % 3), 2.6f)), dark, Vector3.zero, Vector3.zero);
            }
            Of("VoidWhale_Parts_Thruster", Dull).Fill(2.2f, 2.2f, 2.6f).Put(vessel, new Vector3(0f, 0f, 5.2f), new Vector3(0f, 180f, 0f));
            Kitbash.Join(vessel);

            for (int i = 0; i < 2; i++)
            {
                // Half of the hull each, hinged aft.
                float s = i == 0 ? -1f : 1f;
                var hinge = new Vector3(s * 1.1f, 0f, 3.9f);
                Transform h = Joint(hull, "Half Hull", hinge);
                Vector3 On(float u, float v, float grow)
                {
                    float phi = Mathf.Lerp(-1.5f, 1.5f, u), z = Mathf.Lerp(3.9f, -1.7f, v), r = 1.5f + 2.95f * Mathf.Sin(Mathf.Min(1f, v * 1.35f) * Mathf.PI * 0.5f) - 1.3f * Mathf.Pow(v, 5f) + grow;
                    // Cut in flats, as the rest of her is.
                    float flat = Mathf.Repeat(phi + 1.5f, 0.75f) - 0.375f;
                    r *= Mathf.Cos(0.375f) / Mathf.Cos(flat);
                    return new Vector3(s * Mathf.Cos(phi) * r * 1.08f, Mathf.Sin(phi) * r * 0.95f, z) - hinge;
                }
                MeshKit.Child(h, "Shell", Foundry.Sheet("hydra half" + i, 16, 10, (u, v) => On(u, v, 0f), (u, v) => 0.3f), steel, Vector3.zero, Vector3.zero);
                MeshKit.Child(h, "Lining", Foundry.Sheet("hydra lining" + i, 16, 8, (u, v) => On(u, 0.05f + v * 0.9f, -0.35f), (u, v) => 0.08f), dark, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 4; k++)
                {
                    int bay = k;
                    MeshKit.Child(h, "Strake", Foundry.Sheet($"hydra half strake{i}{k}", 4, 6, (u, v) => On((bay + 0.12f + 0.76f * u) / 4f, 0.22f + 0.6f * v, 0.34f - 0.2f * v), (u, v) => 0.16f), k % 2 == 0 ? pale : worn, Vector3.zero, Vector3.zero);
                    var frameLine = new Vector3[7];
                    for (int n = 0; n < 7; n++) frameLine[n] = On((k + 0.5f) / 4f, 0.06f + 0.9f * n / 6f, -0.5f);
                    MeshKit.Child(h, "Frame", Foundry.Rod($"hydra half frame{i}{k}", 5, 0.17f, 0.13f, frameLine), worn, Vector3.zero, Vector3.zero);
                }
                var seam = new Vector3[2][];
                for (int e = 0; e < 2; e++)
                {
                    seam[e] = new Vector3[8];
                    for (int n = 0; n < 8; n++) seam[e][n] = On(e, n / 7f, 0f);
                    MeshKit.Child(h, "Seam", Foundry.Rod($"hydra seam{i}{e}", 5, 0.2f, 0.16f, seam[e]), warn, Vector3.zero, Vector3.zero);
                }
                Kitbash.Join(h);
                shells[i] = Bones.Bend(h, Vector3.up * -s, -3f, 96f, 1.1f, 0.34f);
            }
            for (int i = 0; i < Necks; i++)
            {
                float a = Mathf.PI * 0.5f + Fan(i);
                Vector3 o = Forge.Polar(a, 1f);
                Neck2 n = plasma[i] = new Neck2 { Angle = Tunnel.Wrap(a) };
                n.Seat = Joint(hull, "Injector seat", Forge.Polar(a, 2.95f, 0f), Quaternion.LookRotation((Vector3.forward * 0.8f - o * 0.6f).normalized, o));
                Part p = n.Injector = WeakPoint("Injector " + (i + 1), n.Angle, 0.34f, 8, Ion, 0.7f, -0.5f, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                MeshKit.Child(p.T, "Cup", Foundry.Lathe("hydra injector", 14, new Vector2(1.2f, 0f), new Vector2(1.2f, 0.42f), new Vector2(0.5f, 0.52f), new Vector2(0f, 0.72f), new Vector2(-0.4f, 0.8f), new Vector2(-0.44f, 0.66f), new Vector2(0f, 0.5f), new Vector2(0.1f, 0f)), worn, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 4; k++) MeshKit.Child(p.T, "Clasp", Foundry.Hull("hydra injector clasp", B(-0.55f, 0.16f, 0.16f, 0.04f), B(0.2f, 0.3f, 0.26f, 0.06f), B(1f, 0.2f, 0.2f, 0.05f)), k % 2 == 0 ? steel : pale, Forge.Polar(k * Mathf.PI * 0.5f, 0.76f), new Vector3(0f, 0f, k * 90f));
                for (int k = 0; k < 2; k++) Lamp(p.T, Foundry.Lathe("hydra injector lamp" + k, 14, new Vector2(0f, 0.2f + 0.22f * k), new Vector2(-0.1f, 0.26f + 0.22f * k), new Vector2(-0.1f, 0.34f + 0.22f * k), new Vector2(0f, 0.4f + 0.22f * k)), new Vector3(0f, 0f, -0.1f - 0.12f * k));
                Ride(p, n.Seat);
                Neck2 mine = n;
                Guard(new When(_ => Out(mine)), p);
                n.Line = new SoftLine(transform, "Plasma neck", Ion, LoopBeads, false);
                for (int k = 0; k < 2; k++) n.Jaw[k] = new SoftLine(transform, "Plasma jaw", Ion, jawline.Length, false);
                n.Flare = Signals.Light(transform, "Plasma head", Look.HaloCard);
                n.Heart = Signals.Light(transform, "Plasma eye", Look.HaloCard);
            }
            glare = Signals.Light(transform, "Loose reactor", Look.HaloCard);
        }

        /// <summary>On the lane, and so drawing on its injector.</summary>
        bool Out(Neck2 n) => !n.Gone && !Turning && State == St.Fight && (n.Bite >= 0 && bites != null && !bites.Dead || n == looper && loop != null && !loop.Dead);

        protected override void PoseSecond(float dt)
        {
            bool on = Form == 2 && cloven;
            Show(vessel, on);
            foreach (Skeleton.Hinge h in shells) if (h.T.IsChildOf(hull)) Show(h.T, on);
            foreach (Neck2 n in plasma) Show(n.Injector.T, on && !n.Gone && n.Injector.Alive);
            if (on) return;
            glare.enabled = false;
            foreach (Neck2 n in plasma) Dim(n);
        }

        void Dim(Neck2 n)
        {
            n.Line.Lay(walk, 0, 0f, 0f, false, 0f);
            foreach (SoftLine j in n.Jaw) j.Lay(jawline, 0, 0f, 0f, false, 0f);
            n.Flare.enabled = n.Heart.enabled = false;
        }

        // ---------------------------------------------------------------- how it moves

        void PoseLoose(float dt)
        {
            bool dying = State == St.Dying;
            float t = FightTime;
            CoreOpen = bare && !Turning && State == St.Fight;
            petals = Mathf.MoveTowards(petals, petalsTo, dt * 3.2f);
            tremor = Mathf.MoveTowards(tremor, 0f, dt * 1.3f);
            if (!cloven)
            {
                if (Random.value < dt * 22f) { deck[Random.Range(0, Plates)].Kick(Random.Range(60f, 130f)); keel.Kick(Random.insideUnitSphere, Random.insideUnitSphere * 16f); }
                return;
            }
            for (int i = 0; i < Plates; i++) deck[i].Aim = Mathf.Lerp(3f + 3f * Mathf.Sin(t * 2f + i), 108f, petals);
            for (int i = 0; i < 2; i++)
            {
                shells[i].Aim = split * (56f + 4f * Mathf.Sin(t * 0.8f + i * 0.4f) + 12f * petals);
                if (!guns[i].Limp) guns[i].Track(PlayerReady ? G.Player.Position : Vector3.zero);
                if (!planes[i].Limp) planes[i].Aim = 12f * Mathf.Sin(t * 0.9f + i);
            }
            if (!dying)
            {
                keel.Shift = new Vector3(0.5f * Mathf.Sin(t * 0.5f), 0.4f * Mathf.Sin(t * 0.9f), 0f) + Random.insideUnitSphere * (0.12f * tremor);
                keel.Lean = new Vector3(4f * Mathf.Sin(t * 0.7f) - 5f * petals, 6f * Mathf.Sin(t * 0.43f), 3f * Mathf.Sin(t * 0.6f));
            }
            float beat = 0.8f + 0.3f * Mathf.PerlinNoise(Time.time * 7f, 2f);
            glare.enabled = split > 0f;
            glare.transform.position = Core.T.position + Vector3.forward * 0.8f;
            glare.transform.rotation = Juice.I.Cam.transform.rotation;
            glare.transform.localScale = Vector3.one * (9f + 5f * petals) * beat;
            Signals.Tint(glare, Ion * (split * (0.35f + 0.55f * petals) * beat));
            for (int i = 0; i < Necks; i++) PosePlasma(plasma[i], i, dt, t);
        }

        void PosePlasma(Neck2 n, int i, float dt, float t)
        {
            bool gone = n.Gone || n.Grown <= 0f;
            n.Bright = Mathf.MoveTowards(n.Bright, gone ? 0f : 1f, dt * 2.5f);
            if (n.Bright <= 0f) { Dim(n); return; }
            Vector3 root = n.Seat.position - n.Seat.forward * 0.5f, o = Forge.Polar(n.Angle, 1f), mark = PlayerReady ? G.Player.Position : Vector3.zero;
            float out01 = Tunnel.EaseInOut(n.Grown);
            // At rest they weave out wide of the hull, and watch.
            Vector3 idle = CentrePos + o * (6.2f + 0.8f * Mathf.Sin(t * 1.1f + i * 1.9f)) + Vector3.Cross(Vector3.forward, o) * (1.3f * Mathf.Sin(t * 0.8f + i * 2.3f)) + Vector3.back * (7.5f + 1.1f * Mathf.Sin(t * 0.9f + i));
            Vector3 to = Vector3.Lerp(root, idle, out01), b, c;
            float rate = 4.5f, wide = 1f;
            int count = Beads;
            if (n == looper && loop != null && !loop.Dead && loop.Laid > 0f)
            {
                LayLoop(n, root, t);
                return;
            }
            if (n.Bite >= 0 && bites != null && !bites.Dead && !bites.Over)
            {
                float a = bites.Angle(n.Bite), left = bites.Until(n.Bite), up = Tunnel.EaseInOut(1f - left / 0.8f), down = Mathf.Clamp01(1f - left / 0.24f);
                Vector3 over = Forge.Polar(a, 10.6f, 5f), on = Forge.Polar(a, 7.7f, -0.6f);
                to = Vector3.Lerp(Vector3.Lerp(idle, over, up), on, down * down);
                rate = down > 0f ? 60f : 9f;
                wide = 1f + 0.7f * down;
                b = root + o * 3f + Vector3.back * 1.5f;
                c = Forge.Polar(a, 11.5f, Mathf.Lerp(8f, 4.5f, down));
            }
            else
            {
                b = root + o * (3.4f * out01) + Vector3.back;
                c = Vector3.Lerp(root, to, 0.7f) + o * (1.8f * out01) - (mark - to).normalized * 2.4f * out01;
            }
            n.Tip = n.Tip == Vector3.zero ? root : Vector3.Lerp(n.Tip, to, 1f - Mathf.Exp(-dt * rate));
            for (int k = 0; k < count; k++)
            {
                float u = k / (count - 1f), v = 1f - u;
                Vector3 p = root * (v * v * v) + b * (3f * v * v * u) + c * (3f * v * u * u) + n.Tip * (u * u * u);
                // Waves run up it from the injector, and it is never quite in one place.
                float swing = Mathf.Sin(Mathf.PI * u) * out01;
                walk[k] = p + new Vector3(Mathf.Sin(t * 5.3f - u * 9f + i * 2f), Mathf.Cos(t * 4.6f - u * 8f + i), 0f) * (0.42f * swing) + new Vector3(Mathf.PerlinNoise(t * 9f, k * 0.7f + i * 5f) - 0.5f, Mathf.PerlinNoise(k * 0.7f, t * 9f + i * 5f) - 0.5f, 0f) * (0.5f * swing);
            }
            float flick = 0.85f + 0.3f * Mathf.PerlinNoise(t * 15f, i * 4f);
            n.Line.Lay(walk, count, 2.3f * wide * flick, 0.62f * wide, false, 1.5f * n.Bright);
            Head(n, walk[count - 1], walk[count - 1] - walk[count - 3], mark, wide, flick, t, i);
        }

        /// <summary>Round the ring from its tail to its head; the head is always just short of the tail.</summary>
        void LayLoop(Neck2 n, Vector3 root, float t)
        {
            const int lead = 9;
            float tail = loop.Tail, far = loop.Far * loop.Laid;
            Vector3 lands = Tunnel.Ring(tail), b = root + Forge.Polar(n.Angle, 4f, -1.5f), c = Forge.Polar(tail, 12f, 5f);
            for (int k = 0; k < LoopBeads; k++)
            {
                if (k < lead)
                {
                    float u = k / (float)lead, v = 1f - u;
                    walk[k] = root * (v * v * v) + b * (3f * v * v * u) + c * (3f * v * u * u) + lands * (u * u * u);
                    continue;
                }
                float at = (k - lead) / (LoopBeads - 1f - lead), a = tail + far * at;
                walk[k] = Forge.Polar(a, Tunnel.RingRadius + 0.22f * Mathf.Sin(at * 40f - t * 13f), 0.22f * Mathf.Cos(at * 31f - t * 11f));
            }
            n.Tip = walk[LoopBeads - 1];
            float flick = 0.88f + 0.24f * Mathf.PerlinNoise(t * 15f, 3f);
            n.Line.Lay(walk, LoopBeads, 3f * flick, 0.85f, false, 1.6f * n.Bright);
            Head(n, n.Tip, walk[LoopBeads - 1] - walk[LoopBeads - 3], Tunnel.Ring(tail), 1.7f, flick, t, 0);
        }

        /// <summary>A head of light: a hot middle, and two jaws of it that open and shut.</summary>
        void Head(Neck2 n, Vector3 at, Vector3 along, Vector3 mark, float wide, float flick, float t, int i)
        {
            if (along.sqrMagnitude > 1e-5f) n.Way = Vector3.Slerp(n.Way.sqrMagnitude < 0.1f ? Vector3.back : n.Way, along.normalized, 0.3f);
            Quaternion face = Juice.I.Cam.transform.rotation;
            n.Flare.enabled = n.Heart.enabled = true;
            n.Flare.transform.SetPositionAndRotation(at, face); n.Heart.transform.SetPositionAndRotation(at, face);
            n.Flare.transform.localScale = Vector3.one * (3.6f * wide * flick); n.Heart.transform.localScale = Vector3.one * (1.3f * wide);
            Signals.Tint(n.Flare, Ion * (0.9f * n.Bright)); Signals.Tint(n.Heart, Pale * (1.2f * n.Bright));
            Vector3 side = Vector3.Cross(n.Way, Signals.Eye - at).normalized;
            float gape = 0.55f + 0.3f * Mathf.Sin(t * 4f + i * 2f);
            for (int s = 0; s < 2; s++)
            {
                float hand = s * 2 - 1;
                for (int k = 0; k < jawline.Length; k++)
                {
                    float u = k / (jawline.Length - 1f);
                    jawline[k] = at + n.Way * (1.9f * wide * u) + side * (hand * wide * gape * Mathf.Sin(Mathf.PI * (0.15f + 0.8f * u)));
                }
                n.Jaw[s].Lay(jawline, jawline.Length, 0.9f * wide, 0.26f * wide, true, 1.4f * n.Bright);
            }
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen), Core);
            open = false; rattle = 0f;
            foreach (Skeleton.Hinge p in deck) p.Aim = 0f;
            // The last of the necks goes, and the stumps of the others with it.
            for (int i = 0; i < Necks; i++)
            {
                Neck n = necks[(i * 2) % Necks];
                n.Broken = true;
                Vector3 at = n.Link[0].position, way = (at - CentrePos).normalized;
                n.Chain.Crack(new Vector3(-300f, Random.Range(-200f, 200f), 0f));
                yield return Wait(0.1f);
                Become.Give(at, Yard.Hot, 1.5f);
                Bones.Shed(n.Link[0], new Vector3(way.x * 7f, way.y * 6f + 2f, 8f), 2.6f);
                yield return Wait(0.09f);
            }
            AudioHub.I.Play(Sfx.Warning, 0.9f, 0.5f);
            tremor = 1f;
            yield return Wait(0.35f);
            // Then the hull, down the middle.
            Transform old = hull.Find("Pressure Hull");
            foreach (Transform t in hull) if (t.name == "Ram foot") t.gameObject.SetActive(false);
            foreach (Skeleton.Hinge p in deck) { Transform lug = p.T.Find("Ram lug"); if (lug != null) lug.gameObject.SetActive(false); }
            foreach (Skeleton.Hinge v in vents) Bones.Shed(v.T, new Vector3(Random.Range(-7f, 7f), Random.Range(0f, 6f), 7f));
            Bones.Shed(radar, new Vector3(3f, 6f, 8f));
            if (old != null)
            {
                Breakup.I.Wreck(old, CentrePos + Vector3.forward * 4f, new Vector3(0f, -3f, 9f), 1.8f, 2.3f, 0.3f, 60);
                old.gameObject.SetActive(false);
            }
            for (int k = -2; k <= 2; k++) Vfx.I.Fireball(CentrePos + new Vector3(0f, k * 1.6f, 0f), 2.2f, Ion);
            cloven = true;
            Body.Radius = 3.4f;
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(0.9f); Juice.I.Flash(Ion, 0.3f); Juice.I.HitStop(0.09f);
            keel.Kick(new Vector3(0f, 0f, 5f), new Vector3(-20f, 0f, 0f));

            var work = new Rehang();
            for (int i = 0; i < Plates; i++)
            {
                // The deck armour closes up again over the reactor, in a ring this time.
                float a = i * Tunnel.TwoPi / Plates, reach = (i % 3 == 1 ? 2.55f : 2.1f) * 0.98f;
                Vector3 o = Forge.Polar(a, 1f), deep = i < 3 ? Vector3.back : Vector3.forward;
                // The two sides were built facing opposite ways; both must open toward you.
                if (i >= 3) deck[i].Axis = Vector3.down;
                Skeleton.Hinge plate = deck[i];
                work.Take(plate, hull, Forge.Polar(a, reach, -1.45f - 0.12f * (i % 2)), Quaternion.LookRotation(deep, Vector3.Cross(deep, o)), 0.15f + 0.07f * i, 0.85f, Forge.Polar(a, 2.5f, -1f), () => Rehang.Clang(plate.T.position, Ion, 0.3f));
            }
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Transform shell = shells[i].T;
                work.Take(guns[i].T, shell, new Vector3(s * 2.1f, 2.9f, -3.6f), Quaternion.Euler(0f, 180f, s * -40f), 0.35f, 0.9f, new Vector3(s * 3f, 1f, 1f));
                if (!planes[i].Limp) work.Take(planes[i], shell, new Vector3(s * 3.2f, -0.6f, -2.6f), planes[i].Rest, 0.45f, 0.9f, new Vector3(s * 3f, -1f, 1f));
                else Bones.Shed(planes[i].T, new Vector3(s * 5f, -2f, 6f));
            }
            for (int i = 0; i < Necks; i++)
            {
                Neck2 n = plasma[i];
                work.At(1.05f + 0.17f * i, () =>
                {
                    Vfx.I.Fireball(n.Seat.position, 1.6f, Ion);
                    AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.5f + 0.1f * i);
                    Juice.I.Shake(0.2f);
                });
            }
            work.At(2.55f, () => { });
            yield return work.Run(t =>
            {
                split = Become.Heavy(t, 0.05f, 1.2f);
                for (int i = 0; i < Necks; i++) plasma[i].Grown = Mathf.Clamp01((t - 1.05f - 0.17f * i) / 0.8f);
                if (t > 1f) tremor = 0.8f;
            });
            split = 1f;
            foreach (Neck2 n in plasma) { n.Grown = 1f; n.Injector.Targetable = true; }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.2f);
            Vfx.I.Warp(CentrePos, Ion, 4f);
            Juice.I.Shake(0.5f); Juice.I.Aberrate(0.5f);
            yield return Wait(0.4f);
        }

        // ---------------------------------------------------------------- what it does

        void Uncover(bool on)
        {
            bare = on;
            petalsTo = on ? 1f : 0f;
            AudioHub.I.Play(on ? Sfx.Back : Sfx.Hit, 0.6f, on ? 0.7f : 0.5f);
        }

        protected override IEnumerator SecondRound()
        {
            if (!Fed) { yield return Boil(); yield break; }
            yield return BiteDown();
            yield return Wait(0.5f);
            if (!Fed) yield break;
            yield return Swallow();
            yield return Wait(0.3f);
            for (int k = 0; k < (Halved ? 3 : 2) && Fed; k++)
            {
                Neck2 n = null;
                foreach (Neck2 x in plasma) if (!x.Gone && (n == null || Random.value < 0.4f)) n = x;
                yield return AimedBurst(() => n.Tip, 3, 0.15f, 17f, () => n.Gone);
                foreach (Skeleton.Turret g in guns) if (!g.Limp) g.Fire();
                yield return Wait(0.45f);
            }
        }

        /// <summary>All the necks it has come down on the ring one after another, and then drag round it together: go with them, between two.</summary>
        IEnumerator BiteDown()
        {
            Warn();
            int n = 0;
            foreach (Neck2 x in plasma) x.Bite = x.Gone ? -1 : n++;
            float here = PlayerReady ? G.Player.Angle : 0f, way = Random.value < 0.5f ? 1f : -1f;
            // Each to the place nearest its own root, so that they don't cross; and one of those is where you are.
            var at = new float[n];
            var taken = new bool[n];
            foreach (Neck2 x in plasma)
            {
                if (x.Bite < 0) continue;
                int best = -1;
                for (int k = 0; k < n; k++)
                    if (!taken[k] && (best < 0 || Mathf.Abs(Tunnel.Delta(x.Angle, here + k * Tunnel.TwoPi / n)) < Mathf.Abs(Tunnel.Delta(x.Angle, here + best * Tunnel.TwoPi / n)))) best = k;
                taken[best] = true;
                at[x.Bite] = here + best * Tunnel.TwoPi / n;
            }
            G.AddHazard(bites = PlasmaBites.Create(G.HazardRoot, at, way * (Halved ? 2.6f : 2.1f), Halved, 0.24f, 1.1f, Halved ? 3.2f : 2.5f, k => System.Array.Exists(plasma, x => x.Bite == k && !x.Gone), Ion));
            PlasmaBites mine = bites;
            yield return Wait(1.1f + 0.24f * (n - 1));
            tremor = 1f;
            Uncover(true);
            while (!mine.Dead && !mine.Over) yield return null;
            // It takes a moment to draw them in.
            yield return Wait(Halved ? 0.9f : 1.2f);
            Uncover(false);
            foreach (Neck2 x in plasma) x.Bite = -1;
        }

        /// <summary>One neck round the whole of the ring, after its own tail: stay in the space between.</summary>
        IEnumerator Swallow()
        {
            Warn();
            looper = null;
            float here = PlayerReady ? G.Player.Angle : 0f;
            foreach (Neck2 x in plasma) if (!x.Gone && (looper == null || Mathf.Abs(Tunnel.Delta(x.Angle, here)) < Mathf.Abs(Tunnel.Delta(looper.Angle, here)))) looper = x;
            Neck2 mine = looper;
            G.AddHazard(loop = PlasmaLoop.Create(G.HazardRoot, here, (Random.value < 0.5f ? 1f : -1f) * (Halved ? 1.75f : 1.45f), Halved, 1.25f, Halved ? 4.2f : 3.4f, () => mine != null && !mine.Gone, Ion));
            yield return Until(loop);
            looper = null; loop = null;
        }

        /// <summary>Nothing left to let it out by. It stands open and boils.</summary>
        IEnumerator Boil()
        {
            Uncover(true);
            tremor = 1f;
            float way = Random.value < 0.5f ? 1f : -1f, at = PlayerReady ? G.Player.Angle : 0f;
            yield return Until(Cone(at - way * 1.6f, 0.3f, way * (Halved ? 1.5f : 1.2f), 2.8f, Ion, 1f));
            yield return AimedBurst(() => Core.T.position + Vector3.back, 5, 0.17f, 16f);
            yield return Wait(0.8f);
        }

        /// <summary>A neck without its injector goes out like a lamp, from the root.</summary>
        void InjectorGone(Part p)
        {
            Neck2 n = System.Array.Find(plasma, x => x.Injector == p);
            if (n == null) return;
            n.Gone = true;
            Vfx.I.Fireball(n.Seat.position, 2f, Ion);
            for (int k = 0; k < 4; k++) Vfx.I.Wake(Vector3.Lerp(n.Seat.position, n.Tip, k / 3f), Ion * 0.6f, 2.4f);
            Effects.I.Burst(n.Tip, Ion, 2f, 14, false);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.3f);
            tremor = 1f;
            Bones.Jolt(0.8f);
        }

        /// <summary>One half of the hull tears off its hinge.</summary>
        protected override void OnSecondHalved()
        {
            Become.Give(shells[0].T.position, Ion, 2.2f);
            guns[0].Limp = true;
            Bones.Shed(shells[0].T, new Vector3(-7f, 1f, 7f), 2.8f);
            Bones.Jolt(1.4f);
            tremor = 1f;
        }

        /// <summary>It draws them all in at once, and there is nowhere left to put it: the petals blow off, the necks burst out on every side, and it goes.</summary>
        IEnumerator DieLoose()
        {
            bare = false;
            if (bites != null && !bites.Dead) bites.Remove();
            if (loop != null && !loop.Dead) loop.Remove();
            bites = null; loop = null; looper = null;
            LowQuarter.Drain();
            petalsTo = 0f;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                foreach (Neck2 n in plasma) { n.Bite = -1; n.Grown = Mathf.Min(n.Grown, 1f - 0.85f * t / 1.2f); }
                tremor = 1f;
                keel.Shift = Random.insideUnitSphere * (0.5f * t);
                Core.T.localScale *= 1f + 0.35f * Time.deltaTime;
                if (Random.value < 0.3f) Effects.I.Sparks(Core.T.position + Random.insideUnitSphere * 3f, Pale, 4);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.8f);
            Juice.I.Shake(0.8f); Juice.I.Flash(Ion, 0.3f);
            for (int i = 0; i < Plates; i++) Bones.Shed(deck[i].T, Forge.Polar(i * Tunnel.TwoPi / Plates, 9f, 5f), 2.4f);
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                petalsTo = petals = 1f;
                foreach (Neck2 n in plasma)
                {
                    n.Gone = false;
                    n.Grown = 1f + 1.2f * t;
                    n.Tip = CentrePos + Forge.Polar(n.Angle + t * 1.5f, 5f + 11f * t) + Vector3.back * 3f;
                }
                if (Random.value < 0.4f) Vfx.I.Fireball(CentrePos + Random.insideUnitSphere * 3f, 1.8f, Ion);
                yield return null;
            }
            foreach (Neck2 n in plasma) { n.Gone = true; n.Bright = 0f; }
            Vfx.I.Fireball(CentrePos, 6f, Ion);
            Vfx.I.Warp(CentrePos, Ion, 6f);
            Blast(6f);
        }

        void OnDestroy()
        {
            foreach (Neck2 n in plasma)
            {
                if (n == null) continue;
                n.Line?.Drop();
                foreach (SoftLine j in n.Jaw) j?.Drop();
            }
        }
    }

    /// <summary>
    /// The Hydra's plasma necks on the ring (RSG-T313): one comes down after another at places evenly round it, and when all are down they are drawn along together, and home
    /// again if they are angry. Plasma: a roll goes through one. The boss lays each neck where this says.
    /// </summary>
    public sealed class PlasmaBites : Standing
    {
        const float Half = 0.17f, Rest = 0.4f;
        float[] from;
        float sweep, gap;
        bool back;
        System.Func<int, bool> there;
        MeshRenderer[] marks;
        Color color;
        int down;

        public static PlasmaBites Create(Transform parent, float[] from, float sweep, bool back, float gap, float warn, float drag, System.Func<int, bool> there, Color color)
        {
            PlasmaBites b = New<PlasmaBites>(parent, "Plasma Bites", warn, gap * (from.Length - 1) + Rest + drag, false);
            b.from = (float[])from.Clone(); b.sweep = sweep; b.back = back; b.gap = gap; b.there = there; b.color = color;
            b.marks = new MeshRenderer[from.Length];
            for (int i = 0; i < from.Length; i++) b.marks[i] = Mark(b.transform, from[i], Half);
            b.Draw(0f);
            return b;
        }

        public bool Over => Dead || Age >= LiveTo;
        /// <summary>Seconds until that one lands.</summary>
        public float Until(int i) => WarnTime + i * gap - Age;
        public float Angle(int i) => AngleAt(i, Age + 0.01f);

        float AngleAt(int i, float at)
        {
            float start = WarnTime + gap * (from.Length - 1) + Rest, u = Mathf.Clamp01((at - start) / Mathf.Max(0.1f, LiveTo - start));
            return from[i] + sweep * (back ? Mathf.Sin(u * Mathf.PI) : Tunnel.EaseInOut(u));
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (r < 0.78f) return false;
            for (int i = 0; i < from.Length; i++)
                if (at >= WarnTime + i * gap && there(i) && Mathf.Abs(Tunnel.Delta(AngleAt(i, at), a)) < Half + wide) return true;
            return false;
        }

        /// <summary>The middle of the space it is in, as that moves.</summary>
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float best = float.NaN, off = float.MaxValue;
            for (int i = 0; i < from.Length; i++)
            {
                float lane = AngleAt(i, Age + 0.12f) + Mathf.PI / from.Length, d = Mathf.Abs(Tunnel.Delta(angle, lane));
                if (d < off) { off = d; best = Tunnel.Wrap(lane); }
            }
            return best;
        }

        protected override void Draw(float dt)
        {
            for (int i = 0; i < from.Length; i++)
            {
                bool on = there(i);
                float left = Until(i);
                marks[i].enabled = on && left > 0f && Mathf.Repeat(left * (left < 0.4f ? 10f : 5f), 1f) < 0.6f;
                if (on && left <= 0f && Age < LiveTo && Random.value < dt * 14f) Effects.I.Sparks(Tunnel.Ring(AngleAt(i, Age)), color, 2);
            }
            while (down < from.Length && Until(down) <= 0f)
            {
                if (there(down))
                {
                    Effects.I.Burst(Tunnel.Ring(from[down]), color, 1.6f, 10, false);
                    AudioHub.I.Play(Sfx.Boom, 0.6f, 0.9f + 0.08f * down);
                    Juice.I.Shake(0.16f);
                }
                down++;
            }
        }
    }

    /// <summary>
    /// One plasma neck lying round the whole ring after its own tail (RSG-T313): all of it kills but the space between head and tail, and that goes round. The space begins
    /// where you are. A roll goes through it, but only to come out in it again.
    /// </summary>
    public sealed class PlasmaLoop : Standing
    {
        const float Gap = 0.66f, Lie = 0.55f;
        float from, rate;
        bool turns;
        System.Func<bool> there;
        MeshRenderer mark;
        Color color;

        public static PlasmaLoop Create(Transform parent, float from, float rate, bool turns, float warn, float hold, System.Func<bool> there, Color color)
        {
            PlasmaLoop l = New<PlasmaLoop>(parent, "Plasma Loop", warn, hold, false);
            l.from = from; l.rate = rate; l.turns = turns; l.there = there; l.color = color;
            l.mark = Mark(l.transform, from + Mathf.PI, Mathf.PI - Gap);
            return l;
        }

        /// <summary>The middle of the space, at a time: it gets under way gently, and half way through may turn back.</summary>
        float Centre(float at)
        {
            float t = Mathf.Clamp(at - WarnTime, 0f, Hold), half = Hold * 0.5f;
            if (turns && t > half) t = 2f * half - t;
            // Eased in over the first part, so that nothing starts with a jerk.
            const float ease = 0.5f;
            return from + rate * (t < ease ? t * t / (2f * ease) : t - ease * 0.5f);
        }

        /// <summary>Where the neck comes down on the ring, how far round it goes from there and which way, and how much of that it has laid.</summary>
        public float Tail => Centre(Age) - Mathf.Sign(rate) * Gap;
        public float Far => -Mathf.Sign(rate) * (Tunnel.TwoPi - Gap * 2f);
        public float Laid => Age >= LiveTo ? 1f - Left01 : Mathf.Clamp01((Age - WarnTime + Lie) / Lie);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            if (r < 0.84f || r > 1.2f || !there()) return false;
            return Mathf.Abs(Tunnel.Delta(Centre(at), Mathf.Atan2(p.y, p.x))) > Gap - 0.04f - hull / r;
        }

        public override float LaneAt(float angle) => Age >= LiveTo || !there() ? float.NaN : Tunnel.Wrap(Centre(Age + 0.12f));

        public override void Tick(float dt, Game game)
        {
            // With its injector broken there is nothing to feed it.
            if (!there()) { Remove(); return; }
            base.Tick(dt, game);
        }

        protected override void Draw(float dt)
        {
            mark.enabled = Age < WarnTime && Blink;
            if (Live && Random.value < dt * 18f) Effects.I.Sparks(Tunnel.Ring(Centre(Age) + Random.Range(Gap, Tunnel.TwoPi - Gap)), color, 2);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.1f); Juice.I.Shake(0.35f); Juice.I.Flash(color, 0.12f); }
    }
}
