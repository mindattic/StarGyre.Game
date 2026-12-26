using System.Collections;
using UnityEngine;
using static StarGyre.Machining;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Mirrorback with its shell broken (RSG-T313). Half the lunes are blown off; the other half come away in four curved mirrors that hang round the
    /// lane. What was folded up inside is a machine on eight long legs, and it stands in the middle hoop of its own track like a spider in a web. Its
    /// guns no longer shoot at you but at the mirrors, and the light comes round from them; then the mirrors show you your own ship from the
    /// wrong side, and to meet it is to be shot by it. A mirror can be broken while it is still hot from the light it has carried; the drive is bare
    /// whenever its two arms are needed elsewhere: when it stamps on the ring, and while it holds up the image.
    /// </summary>
    public sealed partial class Mirrorback
    {
        const int Legs = 8, Mirrors = 4, PerMirror = 5;
        const float Stand = 14.5f, Low = 9.2f, Rim = 11.05f, Thigh = 5.6f, Shin = 6.5f, Glassy = 0.62f, GlassOut = 9.6f, GlassZ = 5.2f;
        static readonly float[] Splay = { -66f, -23f, 23f, 66f };
        static readonly Color Cold = new Color(0.55f, 0.78f, 1f);

        sealed class Leg
        {
            public Skeleton.Limb Limb;
            public Transform Root;
            public LimbFall Fall;
            /// <summary>Where on the hoop it belongs when the body is square, where it stands, and the step it is taking.</summary>
            public float Base, At, From, To, Step, Grown;
            public bool Lost;
        }

        sealed class Glass
        {
            public Transform T, Shard, Hub;
            public Part Part;
            public readonly Lune[] Lunes = new Lune[PerMirror];
            public readonly float[] Turned = new float[PerMirror];
            public Vector3 From;
            public Quaternion Was;
            public float Angle, Seat, Hot;
            public bool Gone;
        }

        readonly Leg[] legs = new Leg[Legs];
        readonly Glass[] glasses = new Glass[Mirrors];
        Heliograph helio;
        float heading, stride, strideTo, laying, bareTo, crouch, tilt;
        bool broken;

        public override bool HasSecond => true;
        protected override int SecondCore => 72;
        protected override float SecondUptime => 0.42f;

        // ---------------------------------------------------------------- what was folded up inside

        void BuildSpider()
        {
            for (int i = 0; i < Legs; i++)
            {
                float s = i < Legs / 2 ? -1f : 1f, up = Splay[i < Legs / 2 ? i : Legs - 1 - i] * Mathf.Deg2Rad;     // they are numbered round the hoop
                Transform root = Node(ball, "Hip", P(s * (2.2f + 0.25f * Mathf.Cos(up)), 0.95f * Mathf.Sin(up), 0.15f)), shin = Node(root, "Shin", P(0f, 0f, Thigh)), foot = Node(shin, "Foot", P(0f, 0f, Shin));
                Of("Cylinderical_Joint", steel).Fill(0.95f, 0.95f, 0.95f).Put(root);
                Of("ProtonLegacy_Arm", plate).Fill(0.6f, 0.84f, Thigh * 0.95f).Mirror(s < 0f).Put(root, P(0f, 0f, Thigh * 0.5f));
                for (int e = -1; e <= 1; e += 2) Of("SpaceExcalibur_Armor_02", hull).Fill(0.18f, 0.86f, Thigh * 0.56f).Mirror(e < 0).Put(root, P(e * 0.38f, 0.08f, Thigh * 0.42f));
                Bit(root, "Band", Turned("mirrorback leg band", 12, -0.14f, 0.42f, -0.14f, 0.56f, 0.14f, 0.56f, 0.14f, 0.42f), brass, P(0f, 0f, Thigh * 0.8f));
                Works("VoidWhale_Parts_Pipe", 0.4f).Fill(0.13f, Thigh * 0.8f, 0.13f).Put(root, P(0f, -0.46f, Thigh * 0.5f), P(90f, 0f, 0f));
                Of("Cylinderical_Joint", steel).Fill(0.82f, 0.95f, 0.82f).Put(shin);
                Of("StriderOx_Arm", plate).Fill(0.46f, 0.7f, Shin * 0.66f).Mirror(s < 0f).Put(shin, P(0f, 0f, Shin * 0.34f));
                Bit(shin, "Collar", Turned("mirrorback shin collar", 12, -0.2f, 0.2f, -0.2f, 0.4f, 0.1f, 0.44f, 0.3f, 0.3f, 0.3f, 0.2f), brass, P(0f, 0f, Shin * 0.62f));
                // It ends in one long hook, with two shorter to close on the rail.
                Bit(shin, "Hook", Foundry.Rod("mirrorback hook", 7, 0.27f, 0.02f, P(0f, 0f, Shin * 0.6f), P(0f, 0.12f, Shin * 0.76f), P(0f, 0.1f, Shin * 0.9f), P(0f, -0.06f, Shin + 0.12f)), steel);
                for (int e = -1; e <= 1; e += 2) Bit(shin, "Claw", Foundry.Rod("mirrorback claw" + e, 5, 0.13f, 0.02f, P(e * 0.12f, -0.1f, Shin * 0.76f), P(e * 0.42f, -0.2f, Shin * 0.88f), P(e * 0.3f, -0.42f, Shin)), iron);
                Kitbash.Join(shin, foot);
                Kitbash.Join(root, shin);
                Leg l = legs[i] = new Leg { Root = root, Base = s > 0f ? Mathf.PI - up : up };
                l.Limb = Bones.Arm(root, shin, foot, 3f, 0.8f);
                Ram(Bones, root, P(0f, 0.5f, Thigh * 0.45f), shin, P(0f, 0.42f, 1.5f), 2.6f, 0.11f, plate, steel);
            }
            for (int n = 0; n < Mirrors; n++)
            {
                Glass g = glasses[n] = new Glass { T = NewNode("Mirror") };
                g.Shard = Node(g.T, "Shard");
                g.Hub = Node(g.T, "Hub", P(0f, 0f, 0.12f));
                for (int e = -1; e <= 1; e += 2) Works("SpaceSphinx_MiniEngine", 0.4f).Fill(0.5f, 0.5f, 1.1f).Put(g.T, P(e * 0.95f, 0f, -0.75f));
                Bit(g.T, "Bar", Foundry.Rod("mirrorback glass bar", 6, 0.1f, 0.1f, P(-1.5f, 0f, -0.5f), P(0f, 0f, -0.42f), P(1.5f, 0f, -0.5f)), steel);
                Kitbash.Join(g.T, g.Shard, g.Hub);
                Part p = g.Part = WeakPoint("Mirror " + (n + 1), 0f, 0.36f, 7, Heat, 1.2f, 0f, 1.2f);
                p.Form = 2;
                p.Targetable = false;
                Bit(p.T, "Clamp", Turned("mirrorback glass clamp", 16, -0.5f, 0.3f, -0.5f, 0.62f, 0f, 0.74f, 0.2f, 0.68f, 0.2f, 0.52f, -0.05f, 0.48f, -0.05f, 0f), brass);
                for (int k = 0; k < 4; k++) Bit(p.T, "Grip", MeshKit.Box(P(0.22f, 0.5f, 0.2f)), steel, Forge.Polar(k * Mathf.PI * 0.5f, 0.78f, 0.02f), P(0f, 0f, k * 90f - 90f));
                for (int k = 0; k < 3; k++) Lamp(p.T, Turned("mirrorback glass lamp" + k, 14, 0f, 0.08f + 0.14f * k, 0.12f, 0.1f + 0.14f * k, 0.12f, 0.17f + 0.14f * k, 0f, 0.19f + 0.14f * k), Vector3.zero);
                Ride(p, g.Hub);
                int m = n;
                Guard(new When(_ => glasses[m].Hot > 0f && !glasses[m].Gone), p);
            }
        }

        // ---------------------------------------------------------------- how it moves

        /// <summary>Called from Pose, before the joints have their turn: where every foot and hand ought to be.</summary>
        void PoseSpider(float dt)
        {
            if (dying) return;
            bareTo = Mathf.MoveTowards(bareTo, bare && !Turning ? 1f : 0f, dt * 2.6f);
            CoreOpen = bare && !Turning;
            float open = Tunnel.EaseInOut(bareTo);
            foreach (Arm a in arms)
            {
                // Shut, its hands are crossed in front of the drive; at the mirrors, held out before it; otherwise up over its head.
                float s = a.Sign;
                Vector3 shut = broken ? P(s * 0.42f, -0.55f, 2.5f) : P(s * 0.75f, -1.1f, 1.35f), aim = P(s * 2.1f, 0.35f, 3.1f), wide = P(s * 3.5f, 1.9f + 0.15f * Mathf.Sin(FightTime * 1.1f + s), 2.3f);
                a.Limb.Reach = Vector3.Lerp(Vector3.Lerp(shut, aim, laying), wide, open);
                a.Gimbal.rotation = ball.rotation;
                if (a.Gun.Limp) continue;
                Glass g = helio != null && !helio.Dead ? glasses[s < 0f ? 0 : 2] : null;
                a.Gun.Track(g != null && !g.Gone ? g.T.position : a.Gimbal.position + ball.forward * 9f);
            }
            if (!broken) return;

            stride = Mathf.MoveTowards(stride, strideTo, dt * 0.9f);
            heading = Tunnel.Wrap(heading + stride * dt);
            tilt = Mathf.MoveTowards(tilt, 0f, dt * 1.4f);
            ball.localPosition = P(0.3f * Mathf.Sin(FightTime * 0.7f), 0.25f * Mathf.Sin(FightTime * 1.3f) + 0.5f * tilt * Mathf.Sin(FightTime * 23f), 1.3f * crouch);
            for (int i = 0; i < Legs; i++)
            {
                Leg l = legs[i];
                if (l.Lost || l.Limb.Limp) continue;
                float want = heading + l.Base + 0.05f * Mathf.Sin(FightTime * 0.6f + i);
                Vector3 to, knee;
                if (l.Fall != null && !l.Fall.Over)
                {
                    // Lifted off the hoop, over your head, and down.
                    float left = l.Fall.Until, a = l.Fall.At(0.03f), up = Tunnel.EaseInOut(l.Fall.Coming01 * 2.2f), down = Mathf.Clamp01(1f - left / 0.26f);
                    Vector3 stood = Forge.Polar(l.At, Rim, HoopAt[1]), over = Forge.Polar(a, 10.4f, 5.4f), on = Forge.Polar(a, 7.7f, -0.3f);
                    to = Vector3.Lerp(Vector3.Lerp(stood, over, up), on, down * down);
                    knee = Forge.Polar(a, 1f, -0.35f);
                    l.Limb.Hz = down > 0f ? 9f : 4f;
                }
                else
                {
                    l.Fall = null;
                    if (l.Step <= 0f && Mathf.Abs(Tunnel.Delta(l.At, want + stride * 0.2f)) > 0.17f && legs[(i + 1) % Legs].Step <= 0f && legs[(i + Legs - 1) % Legs].Step <= 0f)
                    {
                        l.From = l.At; l.To = want + stride * 0.34f; l.Step = 1f;
                    }
                    float lift = 0f;
                    if (l.Step > 0f)
                    {
                        l.Step -= dt / 0.27f;
                        float u = Mathf.Clamp01(1f - l.Step);
                        l.At = Tunnel.Wrap(l.From + Tunnel.Delta(l.From, l.To) * Tunnel.EaseInOut(u));
                        lift = Mathf.Sin(u * Mathf.PI);
                        if (l.Step <= 0f) { AudioHub.I.Play(Sfx.Hit, 0.16f, 0.55f + 0.05f * i); Effects.I.Sparks(Forge.Polar(l.At, Rim, HoopAt[1]), Heat, 2); }
                    }
                    to = Forge.Polar(l.At, Rim - 1.7f * lift, HoopAt[1] - 1.3f * lift);
                    knee = Forge.Polar(l.At, 0.4f, -1f);
                    l.Limb.Hz = 6f;
                }
                float grown = Tunnel.EaseInOut(l.Grown);
                // Out of the shell bent double, and then to its place.
                to = Vector3.Lerp(l.Root.position + Vector3.back * 1.2f + (Vector3)Forge.Polar(l.Base + heading, 1.5f), to, grown);
                l.Limb.Reach = ball.InverseTransformPoint(to);
                l.Limb.Elbow = ball.InverseTransformDirection(knee);
            }
        }
        bool bare;

        protected override void PoseSecond(float dt)
        {
            if (Form == 1 || !broken)
            {
                foreach (Leg l in legs) Show(l.Root, false);
                foreach (Glass g in glasses) { Show(g.T, false); Show(g.Part.T, false); }
                return;
            }
            foreach (Leg l in legs)
            {
                if (l.Lost) continue;
                Show(l.Root, l.Grown > 0f);
                l.Root.localScale = Vector3.one * Mathf.Lerp(0.24f, 1f, Tunnel.EaseInOut(l.Grown * 1.4f));
            }
            for (int n = 0; n < Mirrors; n++) PlaceGlass(n, dt);
        }

        /// <summary>A mirror stands so that it throws the light it is given where the light is to go; idle, it looks at you.</summary>
        void PlaceGlass(int n, float dt)
        {
            Glass g = glasses[n];
            if (g.Gone) return;
            if (!Turning && !dying) { g.Hot -= dt; g.Angle = Tunnel.Wrap(g.Angle + 0.11f * dt); }
            // Cold, it is no target at all, or it would stop the shots meant for the drive.
            g.Part.Targetable = g.Hot > 0f && !Turning && !dying;
            if (g.Hot > 0f && Random.value < dt * 8f) Vfx.I.Burn(g.Hub.position + Random.insideUnitSphere * 0.5f, 0.7f, Random.value);
            float e = Tunnel.EaseInOut(g.Seat), hover = Mathf.Sin(FightTime * 1.2f + n * 1.7f);
            Vector3 at = Forge.Polar(g.Angle, GlassOut + 0.18f * hover, GlassZ), outward = Forge.Polar(g.Angle, 1f);
            Vector3 mark = helio != null && !helio.Dead && helio.Lit(n) ? helio.Spot(n) : PlayerReady ? G.Player.Position : Vector3.zero;
            Vector3 from = helio != null && !helio.Dead ? heartSeat.position : Signals.Eye, look = (from - at).normalized + (mark - at).normalized;
            if (look.sqrMagnitude < 0.01f) look = Vector3.back;
            Quaternion turned = Quaternion.LookRotation(look, outward) * Quaternion.Euler(3f * hover, 0f, 4f * Mathf.Sin(FightTime * 0.8f + n));
            // Out wide of the hull before it comes forward, turning over once as it goes.
            Vector3 swing = Forge.Polar(g.Angle, 3.2f, 1.5f) * Mathf.Sin(Mathf.PI * e);
            g.T.SetPositionAndRotation(Vector3.Lerp(g.From, at, e) + swing, g.Seat >= 1f ? Quaternion.Slerp(g.T.rotation, turned, 1f - Mathf.Exp(-dt * 9f)) : Quaternion.Slerp(g.Was, turned, e) * Quaternion.Euler(360f * e, 0f, 0f));
            g.Shard.localScale = Vector3.one * Mathf.Lerp(1f, Glassy, e);
            for (int k = 0; k < PerMirror; k++)
            {
                // The lunes stand a little apart now: it is a broken thing, and shows a broken picture.
                Transform t = g.Lunes[k].T;
                t.localRotation = Quaternion.AngleAxis(g.Turned[k] * Mathf.Lerp(1f, 1.34f, e), Vector3.right);
                t.localPosition = Vector3.back * Size + Vector3.right * (0.24f * e * Mathf.Sin(k * 2.3f + n)) + Vector3.forward * (0.12f * e * (k % 2));
            }
        }

        // ---------------------------------------------------------------- the change

        /// <summary>The seam runs right round it; it shuts, and cannot; it goes. Four pieces stop and turn to look, and the legs come out.</summary>
        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen), Core);
            seam.Hide();
            carom = null; bare = false; laying = 0f; armsOut = 0f;
            track.Light(-1f, 0f, 0f);
            gape = Shut; hurry = 1.8f;
            StartCoroutine(Glide(0.95f, BodyAngle, 0f, Z));
            Transform crack = Node(ball, "Crack");
            for (int s = -1; s <= 1; s += 2) Bit(crack, "Heat", Lip("hot" + s, Size + 0.02f, s * (Wide * 0.5f + 0.7f), 0.09f), Look.Glow(Heat, 3f), Vector3.zero, P(s * 6f, 0f, 0f));
            for (int k = 0; k < 6; k++)
            {
                gape = k % 2 == 0 ? 7f + 4f * k : Shut;
                Effects.I.Sparks(CentrePos + Random.onUnitSphere * Size, Heat, 7);
                AudioHub.I.Play(Sfx.Hit, 0.5f + 0.07f * k, 0.5f - 0.03f * k);
                Juice.I.Shake(0.1f + 0.04f * k);
                yield return Wait(k % 2 == 0 ? 0.2f : 0.13f);
            }
            Destroy(crack.gameObject);
            Shatter2();
            broken = true;
            Body.Radius = 2.2f;
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            AudioHub.I.Play(Sfx.Ping, 0.8f, 1.7f);
            Vfx.I.Warp(CentrePos, Heat, 4f);
            Juice.I.Shake(0.7f); Juice.I.Flash(Color.Lerp(Heat, Color.white, 0.5f), 0.35f); Juice.I.HitStop(0.08f);
            StartCoroutine(Glide(1.7f, BodyAngle, 0f, Stand));
            // In pairs, from the middle outward, each foot home hard on the rail.
            int[] order = { 1, 6, 2, 5, 0, 7, 3, 4 };
            bool[] home = new bool[Legs];
            foreach (Leg l in legs) l.At = l.Base + heading;
            for (float t = 0f; t < 2.35f; t += Time.deltaTime)
            {
                for (int n = 0; n < Mirrors; n++) glasses[n].Seat = Mathf.Clamp01((t - 0.09f * n) / 1.55f);
                for (int k = 0; k < Legs; k++)
                {
                    Leg l = legs[order[k]];
                    l.Grown = Mathf.Clamp01((t - 0.45f - 0.2f * (k / 2) - 0.05f * (k % 2)) / 0.7f);
                    if (l.Grown < 1f || home[k]) continue;
                    home[k] = true;
                    Rehang.Clang(Forge.Polar(l.At, Rim, HoopAt[1]), Heat, 0.55f);
                    track.Struck(HoopAt[1]);
                }
                yield return null;
            }
            foreach (Glass g in glasses) g.Seat = 1f;
            foreach (Leg l in legs) l.Grown = 1f;
            // It settles on them, and all the mirrors catch the drive at once.
            tilt = 0.6f;
            yield return Over(0.22f, e => crouch = e);
            yield return Over(0.3f, e => crouch = 1f - e);
            foreach (Glass g in glasses) { Effects.I.Sparkle(g.Hub.position, Cold, 10, 1.6f); }
            AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.5f);
            yield return Wait(0.3f);
        }

        /// <summary>The front lunes go in fives to the mirrors; the ones behind are thrown off, away from you.</summary>
        void Shatter2()
        {
            for (int n = 0; n < Mirrors; n++)
            {
                Glass g = glasses[n];
                int half = n / 2, first = half * Side + n % 2 * PerMirror;
                float mean = 0f;
                for (int k = 0; k < PerMirror; k++) mean += lunes[first + k].Sign * lunes[first + k].Turn.At / PerMirror;
                Quaternion turn = ball.rotation * Quaternion.AngleAxis(mean, Vector3.right);
                g.From = ball.position + turn * (Vector3.forward * Size);
                g.Was = turn;
                g.T.SetPositionAndRotation(g.From, turn);
                g.Shard.localPosition = Vector3.zero; g.Shard.localRotation = Quaternion.identity; g.Shard.localScale = Vector3.one;
                g.T.gameObject.SetActive(true);
                g.Part.T.gameObject.SetActive(true);
                // Two above and two below, each to the side it is nearer.
                g.Angle = (half == 0 ? new[] { Mathf.PI * 0.25f, Mathf.PI * 0.75f } : new[] { Mathf.PI * 1.25f, Mathf.PI * 1.75f })[n % 2];
                for (int k = 0; k < PerMirror; k++)
                {
                    Lune l = g.Lunes[k] = lunes[first + k];
                    l.Gone = true;
                    g.Turned[k] = l.Sign * l.Turn.At - mean;
                    l.T.SetParent(g.Shard, true);
                }
            }
            for (int i = 0; i < lunes.Length; i++)
            {
                Lune l = lunes[i];
                if (l.Gone) continue;
                l.Gone = true;
                Vector3 way = l.T.forward;
                way.z = Mathf.Abs(way.z) + 0.6f;
                Bones.Shed(l.T, way * Random.Range(5f, 9f), 2.6f);
            }
            for (int k = 0; k < 8; k++) Effects.I.Debris(CentrePos + Random.onUnitSphere * Size, Cold, 4, 1.3f);
        }

        // ---------------------------------------------------------------- what it does

        bool AnyGlass => System.Array.Exists(glasses, g => !g.Gone);

        protected override IEnumerator SecondRound()
        {
            strideTo = (Random.value < 0.5f ? 1f : -1f) * (Halved ? 0.5f : 0.35f);
            if (AnyGlass) yield return Relay(Halved ? 3.8f : 3.4f); else yield return Glare();
            strideTo = 0f;
            yield return Stamp(Halved ? 5 : 4);
            if (AnyGlass) yield return Image(Halved ? 6f : 5.2f);
            yield return Wait(0.4f);
        }

        /// <summary>Its guns fire into the mirrors, and from each the light comes down on the ring and is drawn along it: keep between two of them.</summary>
        IEnumerator Relay(float hold)
        {
            Warn();
            yield return Over(0.3f, e => laying = e);
            float start = (PlayerReady ? G.Player.Angle : 0f) + Mathf.PI * 0.25f, way = Random.value < 0.5f ? 1f : -1f;
            var spots = new float[Mirrors];
            for (int n = 0; n < Mirrors; n++) spots[n] = start + Mathf.Round(Tunnel.Delta(start, glasses[n].Angle) / (Mathf.PI * 0.5f)) * Mathf.PI * 0.5f;
            helio = Heliograph.Create(G.HazardRoot, n => !glasses[n].Gone, n => glasses[n].Hub.position, MuzzleFor, spots, way * (Halved ? 2.3f : 3.3f), Halved, 1.15f, hold, Heat);
            G.AddHazard(helio);
            yield return Wait(1.15f);
            tilt = 0.4f;
            foreach (Arm a in arms) if (!a.Gun.Limp) a.Gun.Fire(0.4f);
            yield return Wait(hold);
            foreach (Glass g in glasses) if (!g.Gone) { g.Hot = 3.6f; Effects.I.Sparks(g.Hub.position, Heat, 6); }
            AudioHub.I.Play(Sfx.Hit, 0.6f, 1.6f);
            yield return Over(0.35f, e => laying = 1f - e);
        }

        Vector3 MuzzleFor(int n)
        {
            Arm a = arms[n / 2];
            if (a.Gun.Limp) a = arms[1 - n / 2];
            return a.Gun.Limp ? heartSeat.position + Vector3.back : a.Muzzle.position;
        }

        /// <summary>With no mirror left it can only turn the drive on you itself.</summary>
        IEnumerator Glare()
        {
            bare = true;
            float way = Random.value < 0.5f ? 1f : -1f, at = PlayerReady ? G.Player.Angle : 0f;
            yield return Until(Cone(at - way * 1.6f, 0.3f, way * (Halved ? 1.4f : 1.15f), 2.8f, Heat, 1f));
        }

        /// <summary>It lets itself down toward you and strikes with one leg after another, bracing with its arms, so that the drive is bare.</summary>
        IEnumerator Stamp(int count)
        {
            yield return Glide(0.7f, BodyAngle, 0f, Low);
            bare = true;
            for (int k = 0; k < count; k++)
            {
                float at = PlayerReady ? G.Player.Angle : 0f;
                Leg near = null;
                foreach (Leg l in legs)
                    if (!l.Lost && l.Fall == null && (near == null || Mathf.Abs(Tunnel.Delta(l.At, at)) < Mathf.Abs(Tunnel.Delta(near.At, at)))) near = l;
                if (near == null) { yield return Wait(0.3f); continue; }
                near.Fall = LimbFall.Create(G.HazardRoot, 1f, 0.3f, 6.9f, 11.5f, 1f, _ => at);
                G.AddHazard(near.Fall);
                StartCoroutine(Struck(near.Fall, at));
                yield return Wait(Halved ? 0.7f : 0.88f);
            }
            yield return Wait(1.1f);
            bare = false;
            yield return Glide(0.8f, BodyAngle, 0f, Stand);
        }

        IEnumerator Struck(LimbFall blow, float at)
        {
            while (!blow.Over && blow.Until > 0f) yield return null;
            Rehang.Clang(Tunnel.Ring(at), Heat, 0.6f);
            tilt = Mathf.Max(tilt, 0.35f);
        }

        /// <summary>The mirrors show your ship where it is not: the other side of a line across the ring that turns slowly. The two of you meet on the line.</summary>
        IEnumerator Image(float seconds)
        {
            bare = true;
            var hubs = new Transform[Mirrors];
            for (int n = 0; n < Mirrors; n++) hubs[n] = glasses[n].Hub;
            float at = (PlayerReady ? G.Player.Angle : 0f) + Mathf.PI * 0.5f, way = Random.value < 0.5f ? 1f : -1f;
            G.AddHazard(Likeness.Create(G.HazardRoot, G.Player, hubs, at, way * (Halved ? 0.62f : 0.42f), 1.2f, seconds, Cold));
            strideTo = -way * 0.4f;
            yield return Wait(1.6f);
            float left = seconds - 0.8f;
            for (int k = 0; left > 0f; k++)
            {
                Arm a = arms[k % 2];
                if (a.Gun.Limp) a = arms[1 - k % 2];
                Arm from = a;
                yield return AimedBurst(() => { if (!from.Gun.Limp) from.Gun.Fire(0.2f); return from.Gun.Limp ? heartSeat.position : from.Muzzle.position; }, Halved ? 3 : 2, 0.16f, 15f);
                float gap = Halved ? 0.75f : 1f;
                yield return Wait(gap);
                left -= gap + 0.16f * (Halved ? 3 : 2);
            }
            strideTo = 0f;
            yield return Wait(0.5f);
            bare = false;
        }

        protected override void OnPartDestroyed(Part p)
        {
            Glass g = System.Array.Find(glasses, x => x.Part == p);
            if (g == null) return;
            g.Gone = true;
            Break(g);
            tilt = 1f;
        }

        void Break(Glass g)
        {
            Vector3 at = g.T.position;
            Breakup.I.Wreck(g.T, at, P(0f, -1f, 6f), 1.5f, 1.8f, 0.1f, 16, 0.2f);
            Effects.I.Debris(at, Cold, 10, 1.6f);
            Effects.I.Sparkle(at, Cold, 14, 2f);
            g.T.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.Ping, 0.8f, 1.9f);
        }

        /// <summary>A leg goes on each side of it, and it stands on six.</summary>
        protected override void OnSecondHalved()
        {
            foreach (int i in new[] { 1, 5 })
            {
                Leg l = legs[i];
                if (l.Lost) continue;
                l.Lost = true;
                l.Fall?.LetGo();
                Become.Give(l.Root.position, Heat, 1.6f);
                Bones.Shed(l.Root, Forge.Polar(l.At, 4f, 7f), 2.8f);
            }
            tilt = 1f;
            Bones.Jolt(1f);
        }

        /// <summary>The mirrors go one by one as the light in the drive outruns them; its feet lose the rail, and it hangs from the last two until it bursts.</summary>
        IEnumerator DieBare()
        {
            bare = false;
            foreach (Leg l in legs) l.Fall?.LetGo();
            foreach (Glass g in glasses)
            {
                if (g.Gone) continue;
                g.Gone = true;
                g.Part.T.gameObject.SetActive(false);
                Break(g);
                yield return Wait(0.13f);
            }
            float z = CurrentZ;
            int fallen = 0;
            Vector3 from = ball.localPosition;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                float e = t / 2f;
                CurrentZ = Mathf.Lerp(z, Stand, Tunnel.EaseInOut(e));
                ball.localPosition = from + P(0.12f * Mathf.Sin(t * 47f), -2.2f * e * e, 0f);
                ball.localRotation *= Quaternion.Euler(14f * Time.deltaTime, 0f, 26f * e * Time.deltaTime);
                spun += Time.deltaTime * 1800f * e;
                heartSeat.localScale = Vector3.one * (1f + 0.4f * e);
                if (fallen < Legs - 2 && e > (fallen + 1) * 0.12f)
                {
                    Leg l = legs[(fallen++ * 3) % Legs];
                    if (l.Lost) continue;
                    Effects.I.Sparks(Forge.Polar(l.At, Rim, HoopAt[1]), Heat, 9);
                    AudioHub.I.Play(Sfx.Hit, 0.8f, 0.4f + 0.05f * fallen);
                    Juice.I.Shake(0.15f);
                    l.Limb.Limp = true;
                }
                if (Random.value < 0.3f) Effects.I.Sparks(heartSeat.position, Heat, 3);
                yield return null;
            }
            foreach (Arm a in arms) a.Limb.Limp = a.Gun.Limp = true;
            track.Leave();
            Blast(6f);
        }
    }

    /// <summary>
    /// Mirrorback's light, sent round by its mirrors (RSG-T313): from its guns to each mirror, and from there to a place on the ring that is drawn along it, all
    /// of them the same way and keeping their distance. Threads show it before it burns. Light: a roll goes through.
    /// </summary>
    public sealed class Heliograph : Standing
    {
        const float Half = 0.17f;
        System.Func<int, bool> there;
        System.Func<int, Vector3> mirror, gun;
        float[] from;
        float sweep;
        bool back;
        SoftBeam[] to, down;
        MeshRenderer[] marks;
        Color color;

        /// <summary>sweep: how far along they are drawn; back: and home again by the same way.</summary>
        public static Heliograph Create(Transform parent, System.Func<int, bool> there, System.Func<int, Vector3> mirror, System.Func<int, Vector3> gun, float[] spots, float sweep, bool back, float warn, float hold, Color color)
        {
            Heliograph h = New<Heliograph>(parent, "Heliograph", warn, hold, false);
            h.there = there; h.mirror = mirror; h.gun = gun; h.from = (float[])spots.Clone(); h.sweep = sweep; h.back = back; h.color = color;
            int n = spots.Length;
            h.to = new SoftBeam[n]; h.down = new SoftBeam[n]; h.marks = new MeshRenderer[n];
            for (int i = 0; i < n; i++)
            {
                h.to[i] = new SoftBeam(h.transform, color, 1);
                h.down[i] = new SoftBeam(h.transform, color, 2);
                h.marks[i] = Mark(h.transform, spots[i], Half);
            }
            h.Draw(0f);
            return h;
        }

        public bool Lit(int n) => there(n);
        public Vector3 Spot(int n) => Tunnel.Ring(AngleAt(n, Age));

        float AngleAt(int n, float at)
        {
            float u = Mathf.Clamp01((at - WarnTime) / Hold);
            return from[n] + sweep * (back ? Mathf.Sin(u * Mathf.PI) : Mathf.Lerp(u, Tunnel.EaseInOut(u), 0.6f));
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (r < 0.75f || r > 1.25f) return false;
            for (int i = 0; i < from.Length; i++) if (there(i) && Mathf.Abs(Tunnel.Delta(AngleAt(i, at), a)) < Half + wide) return true;
            return false;
        }

        /// <summary>The middle of the space it is in, and that moves.</summary>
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
            float power = Live ? 1f : Age < WarnTime ? 0f : 1f - Left01, charge = Age < WarnTime ? Warned01 : power;
            for (int i = 0; i < from.Length; i++)
            {
                bool on = there(i);
                float a = AngleAt(i, Age);
                marks[i].enabled = on && Age < WarnTime && Blink;
                Vector3 g = gun(i), m = on ? mirror(i) : g, at = Tunnel.Ring(a);
                float p = on ? power : 0f;
                to[i].Show(g, on ? m : g + Vector3.back * 0.01f, m, 0.34f, p, on ? charge : 0f, 1f);
                down[i].Show(m, on ? m + (at - m) * 1.3f : m + Vector3.back * 0.01f, at, Half * Tunnel.RingRadius * 0.72f, p, on ? charge * 0.8f : 0f, 1f);
                if (on && Live && Random.value < dt * 16f) Effects.I.Sparks(at, color, 1);
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.4f); Juice.I.Shake(0.25f); Juice.I.Flash(color, 0.1f); }
    }

    /// <summary>
    /// The ship as Mirrorback's mirrors show it (RSG-T313): the wrong way round, across a line through the middle of the ring that turns slowly. It does all you do,
    /// so it can only be met on the line, and there it kills. A roll goes through it.
    /// </summary>
    public sealed class Likeness : Standing
    {
        const float Meets = 0.62f;       // half of how near the two may come, in metres
        PlayerShip ship;
        Transform[] mirrors;
        Transform image;
        MeshRenderer body, halo, line;
        readonly MeshRenderer[] marks = new MeshRenderer[2];
        MeshRenderer[] rays;
        float from, rate;
        Color color;

        public static Likeness Create(Transform parent, PlayerShip ship, Transform[] mirrors, float from, float rate, float warn, float hold, Color color)
        {
            Likeness l = New<Likeness>(parent, "Likeness", warn, hold, false);
            l.ship = ship; l.mirrors = mirrors; l.from = from; l.rate = rate; l.color = color;
            l.image = MeshKit.Child(l.transform, "Image", MeshKit.Ship(), Signals.Ghost(Look.Lit(Color.Lerp(color, Color.white, 0.35f), 0.7f)), Vector3.zero, Vector3.zero).transform;
            l.body = l.image.GetComponent<MeshRenderer>();
            l.halo = Signals.Light(l.transform, "Halo", Look.HaloCard);
            l.line = Signals.Light(l.transform, "Line", Signals.Ribbon);
            for (int s = 0; s < 2; s++) l.marks[s] = Mark(l.transform, from + s * Mathf.PI, 0.13f);
            l.rays = new MeshRenderer[mirrors.Length];
            for (int i = 0; i < mirrors.Length; i++) l.rays[i] = Signals.Light(l.transform, "Ray", Signals.Ribbon);
            l.Draw(0f);
            return l;
        }

        float AxisAt(float at) => from + rate * Mathf.Clamp(at - WarnTime * 0.5f, 0f, Hold + WarnTime * 0.5f);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float a = AxisAt(at);
            return p.magnitude > 0.6f && Mathf.Abs(p.y * Mathf.Cos(a) - p.x * Mathf.Sin(a)) < Meets / Tunnel.RingRadius + hull;
        }

        /// <summary>Half way between the two ends of the line, on the side it is on.</summary>
        public override float LaneAt(float angle)
        {
            if (Age > LiveTo) return float.NaN;
            float lane = AxisAt(Age + 0.1f) + Mathf.PI * 0.5f;
            return Tunnel.Wrap(Mathf.Abs(Tunnel.Delta(angle, lane)) < Mathf.PI * 0.5f ? lane : lane + Mathf.PI);
        }

        protected override void Draw(float dt)
        {
            float a = AxisAt(Age), shown = Age < WarnTime ? Warned01 * (Blink ? 1f : 0.55f) : 1f - Left01;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Vector3 Across(Vector3 v) { Vector3 flat = new Vector3(v.x, v.y, 0f); return 2f * Vector3.Dot(flat, d) * d - flat + Vector3.forward * v.z; }
            Transform real = ship.Fighter != null ? ship.Fighter.transform : ship.transform;
            Vector3 at = Across(real.position);
            image.SetPositionAndRotation(at, Quaternion.LookRotation(Across(real.forward), Across(real.up)));
            image.localScale = real.lossyScale * Mathf.Lerp(0.3f, 1f, shown);
            float near = Mathf.Clamp01(1f - (at - real.position).magnitude / 7f), beat = 0.85f + 0.3f * Mathf.PerlinNoise(Age * 13f, 4f);
            body.enabled = ship.Alive && shown > 0.05f;
            halo.enabled = body.enabled;
            halo.transform.position = at + Vector3.forward * 0.4f;
            halo.transform.rotation = Juice.I.Cam.transform.rotation;
            halo.transform.localScale = Vector3.one * (4.2f + 1.5f * near);
            Signals.Tint(halo, Color.Lerp(color, Look.Danger, near) * ((0.6f + 0.9f * near) * shown * beat));
            // The line itself, seen end on: a seam in the air right across the lane.
            line.transform.position = -d * 11f + Vector3.forward * 0.3f;
            line.transform.rotation = Quaternion.LookRotation(d, Vector3.back);
            line.transform.localScale = new Vector3(0.5f + 0.3f * near, 1f, 22f);
            Signals.Tint(line, color * ((0.35f + 0.5f * near) * shown * beat));
            for (int s = 0; s < 2; s++)
            {
                marks[s].transform.localRotation = Quaternion.Euler(0f, 0f, (a + s * Mathf.PI) * Mathf.Rad2Deg);
                marks[s].enabled = shown > 0.3f;
            }
            for (int i = 0; i < rays.Length; i++)
            {
                rays[i].enabled = body.enabled && mirrors[i] != null && mirrors[i].gameObject.activeInHierarchy;
                if (!rays[i].enabled) continue;
                Vector3 m = mirrors[i].position, way = at - m;
                rays[i].transform.position = m;
                rays[i].transform.rotation = Quaternion.LookRotation(way, Signals.Eye - m);
                rays[i].transform.localScale = new Vector3(0.55f, 1f, way.magnitude);
                Signals.Tint(rays[i], color * (0.3f * shown * beat));
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.6f); Juice.I.Aberrate(0.4f); }
    }
}
