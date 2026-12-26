using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The Resonator's second form (RSG-T313): the note breaks her fork at its roots. She drops her nose at you, the two prongs swing over
    /// and down to stand as long jointed legs, and out of the yoke between them comes the bell they were made to ring: twelve staves round the
    /// core. While it sounds, a swell runs round the ring with two calm places in it: read the way it turns off the bell's own lip and ride one.
    /// The core is bare as long as it sounds. Then it plays back where you have been, and reaches for you with both legs; when they
    /// have closed, the strained knuckles they hang on can be shot off.
    /// </summary>
    public sealed partial class Resonator
    {
        const int Staves = 12;
        const float Reached = 1.13f;        // how far the lengths of a prong slide apart, from Long
        readonly Skeleton.Hinge[] staves = new Skeleton.Hinge[Staves];
        readonly List<MeshRenderer> strings = new List<MeshRenderer>();
        readonly Part[] knuckles = new Part[2];
        readonly Striker[] legs = new Striker[2];
        readonly bool[] legGone = new bool[2];
        Transform bell;
        Swell swell;
        float open, strain, stride, flare, stood;     // how far the bell stands open; how long the knuckles stay bare; how far it is on its legs
        bool struckSecond;

        public override bool HasSecond => true;
        protected override int SecondCore => 100;
        protected override float SecondUptime => 0.42f;

        void BuildSecond()
        {
            bell = Smith.Node(ship, "Bell", new Vector3(0f, 0.55f, 2.1f));
            Smith.Bit(bell, "Throat", Foundry.Lathe("bell throat", 24, new Vector2(-0.6f, 1.2f), new Vector2(-0.2f, 1.62f), new Vector2(0.25f, 1.7f), new Vector2(0.4f, 1.52f), new Vector2(0.1f, 1.36f), new Vector2(-0.6f, 1.1f)), dark);
            Mesh plate = Foundry.Sheet("bell stave", 4, 8, (u, v) => new Vector3((u - 0.5f) * Mathf.Lerp(0.98f, 2.15f, v), 0.95f * Mathf.Pow(v, 2.4f) - 0.5f * (u - 0.5f) * (u - 0.5f) * Mathf.Lerp(0.7f, 1.5f, v), 3.9f * v), (u, v) => Mathf.Lerp(0.2f, 0.07f, v));
            Mesh rib = Foundry.Rod("bell rib", 6, 0.14f, 0.05f, new Vector3(0f, 0.12f, 0f), new Vector3(0f, 0.2f, 1.4f), new Vector3(0f, 0.55f, 2.8f), new Vector3(0f, 1.08f, 3.9f), new Vector3(0f, 1.6f, 4.5f));
            Mesh cord = Foundry.Rod("bell string", 5, 0.05f, 0.05f, new Vector3(0f, -0.13f, 0.4f), new Vector3(0f, -0.08f, 1.5f), new Vector3(0f, 0.22f, 2.8f), new Vector3(0f, 0.75f, 3.75f));
            for (int i = 0; i < Staves; i++)
            {
                float a = i * 360f / Staves;
                Transform t = Smith.Node(bell, "Stave", Quaternion.Euler(0f, 0f, a) * new Vector3(0f, i % 2 == 0 ? 1.5f : 1.36f, 0.1f));
                t.localRotation = Quaternion.Euler(0f, 0f, a);
                Smith.Bit(t, "Plate", plate, i % 2 == 0 ? steel : dark);
                Smith.Bit(t, "Rib", rib, bone);
                Smith.Bit(t, "Pin", MeshKit.Ico(0.24f, 1), dark);
                Transform s = Smith.Bit(t, "String", cord, Look.Glow(Ice, 1.1f));
                strings.Add(s.GetComponent<MeshRenderer>());
                Kitbash.Join(t, s);
                staves[i] = Bones.Bend(t, Vector3.left, -16f, 48f, 3f, 0.45f);
            }
            for (int s = 0; s < 2; s++)
            {
                float outward = s * 2 - 1;
                var chain = new Transform[Links];
                for (int k = 0; k < Links; k++) chain[k] = links[s, k];
                legs[s] = new Striker(chain, 1.9f) { TipIn = 6.5f, Elbow = 11.8f, Deep = 6f };
                // The knuckle a leg hangs on, under a cage of three claws.
                Part p = knuckles[s] = WeakPoint("Knuckle", s == 0 ? Mathf.PI : 0f, 0.5f, 34, Red, 0.5f, -2f, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                Lamp(p.T, MeshKit.Ico(0.62f, 1), Vector3.zero);
                Smith.Bit(p.T, "Collar", Foundry.Lathe("bell knuckle", 14, new Vector2(-0.35f, 0.62f), new Vector2(-0.1f, 0.9f), new Vector2(0.35f, 0.98f), new Vector2(0.45f, 0.6f)), bone, Vector3.zero, new Vector3(0f, 180f, 0f));
                for (int k = 0; k < 3; k++) Smith.Bit(p.T, "Claw", Foundry.Rod("bell knuckle claw", 6, 0.14f, 0.02f, new Vector3(0.85f, 0f, 0.2f), new Vector3(0.9f, 0f, -0.45f), new Vector3(0.42f, 0f, -0.85f)), dark, Vector3.zero, new Vector3(0f, 0f, 30f + 120f * k));
                Transform seat = Smith.Node(prongs[s], "Knuckle Seat", new Vector3(0f, -0.95f, 0.1f));      // to the front, once the leg hangs
                seat.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
                Ride(p, seat);
                Guard(new When(q => strain > 0f), p);
                p.T.localScale = Vector3.one * 1.15f;
            }
        }

        static Quaternion Stand(float climb) { Vector3 nose = Quaternion.Euler(climb, 0f, 0f) * Vector3.back; return Quaternion.LookRotation(nose, Vector3.Cross(nose, Vector3.right)); }

        protected override IEnumerator Metamorphosis()
        {
            struckSecond = true;
            Guard(new When(p => CoreOpen), Core);
            Heat(Red, 0.5f);
            var go = new Rehang();
            // The fork gives at the root: the guns go first, then she falls forward off her tail.
            for (int s = 0; s < 2; s++)
            {
                int n = s;
                float outward = s * 2 - 1;
                go.At(0.15f + 0.3f * s, () =>
                {
                    Transform seat = guns[n].T.parent;
                    Vfx.I.Fireball(seat.position, 1.5f, Red);
                    Rehang.Clang(seat.position, White, 0.8f);
                    Bones.Shed(seat, new Vector3(outward * 7f, 3f, -1f));
                    frame.Kick(new Vector3(-outward * 2f, 0f, 1f), new Vector3(-20f, 0f, outward * 30f));
                });
                go.At(0.6f + 0.25f * s, () => { Vfx.I.Fireball(prongs[n].position, 1.7f, White); fork[n].Crack(new Vector3(0f, outward * 160f, 0f)); Rehang.Clang(prongs[n].position, White, 0.9f); });
                Quaternion hung = Quaternion.LookRotation(new Vector3(outward, 0.12f, 0.3f), Vector3.back);
                go.Take(prongs[s], ship, new Vector3(2.45f * outward, -0.25f, 0.75f), hung, 0.75f + 0.25f * s, 1.7f, new Vector3(outward * 1.6f, -0.6f, 0.6f), 1f, () => Rehang.Clang(prongs[n].position, White, 0.9f));
            }
            go.Take(frame, new Vector3(0f, 1f, 2.6f), Stand(7f), 0.9f, 1.8f, new Vector3(0f, 1.2f, 0f));
            for (int i = 0; i < 4; i++)
            {
                // The vanes come forward and stand up behind the bell.
                float a = (-54f + 36f * i) * Mathf.Deg2Rad;
                int from = new[] { 2, 0, 1, 3 }[i];
                var along = new Vector3(Mathf.Sin(a), -Mathf.Cos(a), -0.12f);
                go.Take(vanes[from], ship, along * 2.7f + new Vector3(0f, 0.4f, -0.2f), Quaternion.LookRotation(Vector3.back, along), 1.5f + 0.12f * i, 1.3f, along * 1.5f);
            }
            go.At(2.15f, () =>
            {
                bell.localPosition = new Vector3(0f, 0.55f, -1.4f);
                bell.localScale = Vector3.one * 0.4f;
                bell.gameObject.SetActive(true);
                AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.5f);
            });
            go.Take(bell, ship, new Vector3(0f, 0.55f, 2.1f), Quaternion.identity, 2.16f, 1.05f, default, 1f, () => Rehang.Clang(bell.position, White, 1f));
            for (int s = 0; s < 2; s++) { knuckles[s].T.gameObject.SetActive(false); }
            go.At(2.7f, () => { for (int s = 0; s < 2; s++) knuckles[s].T.gameObject.SetActive(true); });
            go.At(3.45f, () =>
            {
                // Its first toll.
                open = 1f; flare = 1f;
                Heat(Ice, 1.5f);
                Vfx.I.Warp(Core.T.position, Ice, 3f);
                Effects.I.Shock(Core.T.position, Ice, 3f, 0.6f);
                AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.4f);
                Juice.I.Shake(0.7f); Juice.I.Flash(Ice, 0.25f); Juice.I.Clench(0.7f);
                frame.Kick(new Vector3(0f, 0f, 3f), new Vector3(-25f, 0f, 0f));
            });
            yield return go.Run(t =>
            {
                if (t < 0.8f && Random.value < 0.35f) { Vfx.I.Burn(links[Random.Range(0, 2), Random.Range(0, 3)].position, 1.4f, 0.3f); ring = 1f; }
                stood = Tunnel.EaseInOut((t - 0.9f) / 1.7f);
                float slide = Mathf.Lerp(Long, Reached, Tunnel.EaseInOut((t - 1.9f) / 1.1f)), size = Mathf.Lerp(0.05f, 1.15f, Tunnel.EaseInOut((t - 2.7f) / 0.5f));
                for (int s = 0; s < 2; s++)
                {
                    for (int k = 1; k < Links; k++) links[s, k].localPosition = new Vector3(0f, 0f, slide);
                    knuckles[s].T.localScale = Vector3.one * size;
                }
            });
            for (int s = 0; s < 2; s++) knuckles[s].Targetable = true;
            open = 0f;
            yield return Wait(0.7f);
        }

        protected override IEnumerator SecondRound()
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            yield return Ride(way);
            yield return Wait(0.5f);
            yield return Echo(Halved ? 9 : 7);
            yield return Wait(0.6f);
            if (legGone[0] && legGone[1]) yield break;
            yield return Pincers();
        }

        /// <summary>It sounds: the swell goes out one way and comes back, and the core is bare all through.</summary>
        IEnumerator Ride(float way)
        {
            Warn();
            swell = Swell.Create(G.HazardRoot, G.Player.Angle + way * 0.8f, way, 1.6f, Halved ? 7f : 5.6f, Halved, Ice);
            Put(swell);
            yield return Wait(0.5f);
            open = 1f;
            yield return Wait(0.6f);
            CoreOpen = true;
            AudioHub.I.Play(Sfx.PowerUp, 0.4f, 0.5f);
            while (!swell.Dead) { ring = 1f; yield return null; }
            CoreOpen = false;
            open = 0f;
        }

        /// <summary>What it has heard it gives back: a slice where you were, again and again. Go on, and do not go back.</summary>
        IEnumerator Echo(int count)
        {
            Warn();
            for (int i = 0; i < count; i++)
            {
                float a = G.Player.Angle;
                flare = 1f;
                AudioHub.I.Play(Sfx.Ping, 0.6f, 0.45f + 0.03f * i);
                if (Halved && i % 2 == 1) Slices(0.2f, Ice, 1f, 0.45f, a, a + Mathf.PI); else Slices(0.2f, Ice, 0.8f, 0.45f, a);
                yield return Wait(Halved ? 0.42f : 0.5f);
            }
            yield return Wait(0.9f);
        }

        /// <summary>Both legs come over the ring on the far side of you and shut on where you stood.</summary>
        IEnumerator Pincers()
        {
            Warn();
            StartCoroutine(Glide(1.1f, BodyAngle, 0f, 7f));
            float at = G.Player.Angle;
            for (int s = 0; s < 2; s++)
            {
                if (legGone[s]) continue;
                // Each leg takes the way round that begins on its own side.
                float turn = Mathf.Cos(at + 2.4f) > Mathf.Cos(at - 2.4f) == (s == 1) ? 1f : -1f;
                legs[s].Blow = Blow(at + turn * 2.4f, -turn * 2.32f, 0.7f, 1.45f, 2f, 5.9f, 12f, 0.3f);
            }
            yield return Wait(3.3f);
            strain = Halved ? 2.6f : 3.2f;
            AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.7f);
            yield return Home(1f);
            yield return Wait(Halved ? 1.4f : 2f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            for (int s = 0; s < 2; s++)
            {
                if (p != knuckles[s]) continue;
                legGone[s] = true;
                legs[s].Blow?.LetGo();
                Vfx.I.Fireball(prongs[s].position, 2.2f, Red);
                Bones.Shed(prongs[s], new Vector3((s * 2 - 1) * 5f, 2f, 3f), 3f);
                frame.Kick(new Vector3((1 - s * 2) * 3f, -1f, 1f), new Vector3(0f, 0f, (s * 2 - 1) * 60f));
            }
        }

        protected override void OnSecondHalved() { Heat(Red, 1.6f); foreach (MeshRenderer m in strings) m.sharedMaterial = Look.Glow(Red, 1.8f); }

        protected override void PoseSecond(float dt)
        {
            if (!struckSecond)
            {
                Show(bell, false);
                for (int s = 0; s < 2; s++) Show(knuckles[s].T, false);
                return;
            }
            bool dying = State == St.Dying;
            strain -= dt;
            flare = Mathf.MoveTowards(flare, 0f, dt * 2.2f);
            stride += dt * (swell != null && !swell.Dead ? 2.4f : 1.1f);
            if (!dying) { ring = Mathf.MoveTowards(ring, 0f, dt * 1.6f); Spin = Mathf.Lerp(Spin, 0f, dt * 3f); }
            bool sounding = swell != null && !swell.Dead;
            for (int i = 0; i < Staves; i++)
            {
                // The lip shows the swell, and shows it early: where it dips, the ring will be calm.
                float a = i * Tunnel.TwoPi / Staves + Mathf.PI * 0.5f, lip = sounding ? 26f * swell.Height(Mathf.PI - a, 0.45f) - 13f : 2.5f * Mathf.Sin(Time.time * 1.3f - i * 1.05f);
                staves[i].Aim = Mathf.Lerp(-11f, 25f, open) + lip * (0.35f + 0.65f * open) + 14f * flare + (dying ? 14f : 0f) + ring * 1.6f * Mathf.Sin(Time.time * 60f + i * Mathf.PI);
            }
            for (int s = 0; s < 2; s++)
            {
                if (legGone[s]) continue;
                float outward = s * 2 - 1;
                fork[s].Bend = new Vector3(6f * Mathf.Sin(stride + s * Mathf.PI), -outward * stood * (56f + 7f * Mathf.Sin(stride * 0.8f + s * 2f) - 12f * flare), 0f);
                if (!dying && !Turning) legs[s].Tick(dt, Vector3.forward);
            }
            for (int i = 0; i < 4; i++) vanes[i].Aim = 5f * Mathf.Sin(stride * 0.7f + i) + 12f * flare * (i - 1.5f);
            if (!dying && !Turning)
            {
                frame.Lean = new Vector3(5f * Mathf.Sin(stride * 0.5f) - 10f * flare, PlayerReady ? -9f * Mathf.Cos(G.Player.Angle) : 0f, 0f);
                frame.Shift = new Vector3(0f, 0.25f * Mathf.Sin(stride), -0.6f * open + 0.5f * flare);
            }
        }
    }

    /// <summary>
    /// The bell's note on the ring (RSG-T313): a swell of blades all round it with two calm places opposite each other, that runs out one way,
    /// slows, and comes back. The calm places are drawn, with a bright bead ahead of each to say which way it is about to go. Solid.
    /// </summary>
    public sealed class Swell : Standing
    {
        const int Bars = 88, Points = 9;
        const float Calm = 0.52f, FromZ = 14f, Wing = 0.125f;
        readonly Transform[] bars = new Transform[Bars];
        readonly MeshRenderer[] skins = new MeshRenderer[Bars];
        float at, way;
        bool loud, thrice;
        Color color;
        Skein calm;

        public static Swell Create(Transform parent, float at, float way, float warn, float hold, bool thrice, Color color)
        {
            Swell h = New<Swell>(parent, "Swell", warn, hold, true);
            h.at = at; h.way = way; h.thrice = thrice; h.color = color;
            Material steel = Smith.Plate(new Color(0.42f, 0.45f, 0.54f), 2f);
            for (int i = 0; i < Bars; i++)
            {
                h.bars[i] = MeshKit.Child(h.transform, "Blade", Hum.Blade, steel, Vector3.zero, new Vector3(0f, 0f, i * 360f / Bars)).transform;
                h.skins[i] = Smith.Bit(h.bars[i], "Edge", Hum.Edge, Look.Glow(color, 1.5f)).GetComponent<MeshRenderer>();
            }
            h.calm = new Skein(h.transform, "Calm", 4, Points);
            h.Draw(0f);
            return h;
        }

        /// <summary>Where one calm place is; the other is opposite. Never faster than two radians a second.</summary>
        float Place(float t)
        {
            float u = (t - WarnTime) / Hold;
            if (!thrice) return at + way * (2.5f * Tunnel.EaseInOut(u / 0.42f) - 2.9f * Tunnel.EaseInOut((u - 0.5f) / 0.46f));
            return at + way * (2.3f * Tunnel.EaseInOut(u / 0.3f) - 3f * Tunnel.EaseInOut((u - 0.34f) / 0.32f) + 2f * Tunnel.EaseInOut((u - 0.7f) / 0.27f));
        }

        /// <summary>0 calm to 1 at its worst, this long from now.</summary>
        public float Height(float angle, float ahead = 0f) => Mathf.Abs(Mathf.Sin(angle - Place(Age + ahead)));

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            float a = Mathf.Atan2(p.y, p.x), c = Place(t), d = Mathf.Abs(Tunnel.Delta(c, a));
            return p.magnitude > 0.72f && Mathf.Min(d, Mathf.PI - d) > Mathf.Asin(Calm) - hull - Wing;
        }

        protected override float LiveFrom => WarnTime - 0.06f;

        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo + Leave * 0.5f) return float.NaN;
            float c = Place(Age + 0.12f);
            return Mathf.Abs(Tunnel.Delta(c, angle)) < Mathf.PI * 0.5f ? Tunnel.Wrap(c) : Tunnel.Wrap(c + Mathf.PI);
        }

        protected override void Draw(float dt)
        {
            if (Live && !loud) { loud = true; foreach (MeshRenderer m in skins) m.sharedMaterial = Look.Glow(new Color(1f, 0.16f, 0.1f), 2.4f); }
            float k4 = Mathf.Pow(Warned01, 4f), z = Left01 > 0f ? -14f * Left01 * Left01 : FromZ * (1f - k4), wide = Tunnel.ConeRadius(Mathf.Max(0f, z)) / Tunnel.RingRadius;
            for (int i = 0; i < Bars; i++)
            {
                float a = i * Tunnel.TwoPi / Bars, k = Mathf.Clamp01((Height(a) - Calm) / (1f - Calm));
                bool on = k > 0.02f;
                if (bars[i].gameObject.activeSelf != on) bars[i].gameObject.SetActive(on);
                if (!on) continue;
                bars[i].localPosition = Tunnel.Ring(a) * (wide * (1f + 0.06f * Mathf.Sin(Age * 70f + (i % 2) * Mathf.PI) * k)) + new Vector3(0f, 0f, z);
                bars[i].localScale = new Vector3(0.25f + 2.1f * k, 1.2f, 1f) * wide;
            }
            float here = Place(Age), next = here + Mathf.Clamp(Tunnel.Delta(here, Place(Age + 0.6f)), -1f, 1f), bright = Mathf.Clamp01(Age * 3f) * (1f - Left01);
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < Points; i++)
                {
                    float u = i / (Points - 1f), end = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 8f);
                    calm.Set(s, i, Forge.Polar(here + s * Mathf.PI + (u * 2f - 1f) * 0.34f, Tunnel.RingRadius * 1.1f), 0.3f, color, bright * end * 0.8f);
                    calm.Set(s + 2, i, Forge.Polar(Mathf.Lerp(here, next, u) + s * Mathf.PI, Tunnel.RingRadius * 1.16f), 0.1f + 0.4f * u, Color.white, bright * u * 0.8f);
                }
            calm.Lay(2f);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.45f, 0.45f); Juice.I.Shake(0.4f); }
        protected override void OnDestroy() => calm?.Drop();
    }
}
