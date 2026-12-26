using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // What The Unraveling does with its second and third bodies (RSG-T296). The limbs and the body are the boss's own; each of these says
    // where they are to be and when, so what is marked, what the autopilot is told and what is drawn are always the same thing.

    /// <summary>Something of The Unraveling's that can be called off at once, when it changes.</summary>
    public abstract class Woven : Standing
    {
        protected bool Off { get; private set; }
        public void LetGo()
        {
            if (Off || Age >= LiveTo) return;
            Off = true;
            WarnTime = Mathf.Min(WarnTime, Age);
            Hold = Age - WarnTime;
        }
    }

    /// <summary>
    /// The Loose Thread's rake: one of its limbs hangs over a stretch of the lane, comes down across it from outside the ring to near the
    /// middle, and drags along the marked stretch. The boss lays the limb where this says.
    /// </summary>
    public sealed class LimbStrike : Woven
    {
        const float Fall = 0.42f, Pause = 0.25f, Side = 0.6f, Inner = 4.2f, Outer = 13.5f;
        float from, sweep;
        MeshRenderer mark;

        public static LimbStrike Create(Transform parent, float from, float sweep, float warn, float hold)
        {
            LimbStrike h = New<LimbStrike>(parent, "Limb", warn, hold, true);
            h.from = from; h.sweep = sweep;
            h.mark = Mark(h.transform, from + sweep * 0.5f, Mathf.Abs(sweep) * 0.5f + 0.16f);
            return h;
        }

        float AngleAt(float at) => from + sweep * Tunnel.EaseInOut((at - WarnTime - Pause) / Mathf.Max(0.1f, Hold - Pause - 0.1f));
        /// <summary>Where the limb should be now, a little ahead for the time it takes to follow.</summary>
        public float At => AngleAt(Age + 0.1f);
        /// <summary>It is on its way down, or down.</summary>
        public bool Down => !Off && Age > WarnTime - Fall && Age < LiveTo;
        public bool Over => Off || Age >= LiveTo;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            p *= Tunnel.RingRadius; hull *= Tunnel.RingRadius;
            float a = AngleAt(at), c = Mathf.Cos(a), n = Mathf.Sin(a), x = p.x * c + p.y * n, y = p.y * c - p.x * n;
            return x > Inner - hull && x < Outer && Mathf.Abs(y) < Side + hull;
        }

        protected override void Draw(float dt) => mark.enabled = !Off && Age < WarnTime && Blink;
        protected override void OnStrike() { if (Off) return; AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.75f); Juice.I.Shake(0.3f); }
    }

    /// <summary>
    /// The Loose Thread's loom: with its feet planted round the ring it holds three threads across the lane, side by side, and turns them all
    /// one way and then the other. Pale and slack they are harmless; drawn tight they glow red and kill. They are light: a roll goes through.
    /// </summary>
    public sealed class ThreadLoom : Woven
    {
        const int Lines = 3, Points = 15;
        const float Off1 = 6.4f, Reach = 12.4f, Swing = 0.62f, Half = 0.28f;
        public const float Warning = 1.6f, Held = 4.6f;
        float way;
        Skein threads;
        Func<int, Vector3> tip;
        Color thread, rent;

        /// <summary>tip gives the end of a thread: 0, 1 the right and left of the upper one, then the middle, then the lower.</summary>
        public static ThreadLoom Create(Transform parent, float way, Func<int, Vector3> tip, Color thread, Color rent)
        {
            ThreadLoom h = New<ThreadLoom>(parent, "Loom", Warning, Held, false);
            h.way = way; h.tip = tip; h.thread = thread; h.rent = rent;
            h.threads = new Skein(h.transform, "Threads", Lines * 2, Points);
            h.Draw(0f);
            return h;
        }

        static float Offset(int line) => Off1 * (1 - line);

        /// <summary>How far round the whole loom has been turned: out one way, held, right across to the other, held, and back.</summary>
        float Turned(float at)
        {
            float t = at - Warning;
            if (t < 0.3f) return 0f;
            if (t < 2f) return way * Swing * Tunnel.EaseInOut((t - 0.3f) / 1.2f);
            return way * Swing * (1f - 2f * Tunnel.EaseInOut((t - 2f) / 2f));
        }

        /// <summary>The angle at which a limb should be holding its thread, by its number as for tip.</summary>
        public float HeldAt(int end)
        {
            float a = Mathf.Asin(Offset(end / 2) / Reach);
            return Turned(Mathf.Max(Warning, Age + 0.12f)) + (end % 2 == 0 ? a : Mathf.PI - a);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            if (r < 0.72f || r > 1.45f) return false;
            float t = Turned(at), y = (p.y * Mathf.Cos(t) - p.x * Mathf.Sin(t)) * Tunnel.RingRadius;
            for (int i = 0; i < Lines; i++) if (Mathf.Abs(y - Offset(i)) < Half + hull * Tunnel.RingRadius) return true;
            return false;
        }

        /// <summary>The middle of the space between two threads that it is in.</summary>
        public override float LaneAt(float angle)
        {
            if (Off || Age < Warning - 0.9f || Age >= LiveTo) return float.NaN;
            float t = Turned(Mathf.Max(Warning, Age + 0.2f)), end = Mathf.Asin(Off1 / Tunnel.RingRadius), a = Tunnel.Wrap(angle - t);
            // Six crossings: 0, the upper one's two, pi, and the lower one's two.
            float side = Mathf.Abs(a) < Mathf.PI * 0.5f ? Mathf.Abs(a) : Mathf.PI - Mathf.Abs(a), up = Mathf.Sign(a);
            bool left = Mathf.Abs(a) > Mathf.PI * 0.5f;
            float mid = side < end ? end * 0.5f : Mathf.PI * 0.5f;
            if (Mathf.Abs(side - mid) < 0.12f) return float.NaN;
            return Tunnel.Wrap(t + up * (left ? Mathf.PI - mid : mid));
        }

        protected override void Draw(float dt)
        {
            float live = Mathf.Clamp01((Age - WarnTime) / 0.12f), taut = Tunnel.EaseInOut((Age - 0.5f) / (Warning - 0.5f)), fade = 1f - Left01, t = Turned(Age);
            if (Off) live = 0f;
            float blink = Age < WarnTime && !Blink ? 0.35f : 1f;
            Vector3 along = Forge.Polar(t, 1f), up = Forge.Polar(t + Mathf.PI * 0.5f, 1f);
            for (int i = 0; i < Lines; i++)
            {
                float half = Mathf.Sqrt(Reach * Reach - Offset(i) * Offset(i));
                Vector3 mid = up * Offset(i), a = tip(i * 2), b = tip(i * 2 + 1);
                for (int k = 0; k < Points; k++)
                {
                    // The ends are in the limbs' tips, wherever those are; what lies over the lane is exactly what kills.
                    float u = k / (Points - 1f);
                    Vector3 at = k == 0 ? a : k == Points - 1 ? b : mid + along * (half * (1f - 2f * u));
                    if (taut < 1f) at = Vector3.Lerp(Vector3.Lerp(a, b, u), at, taut) + Vector3.forward * (3.5f * Mathf.Sin(u * Mathf.PI) * (1f - taut));
                    at += up * (0.06f * live * Mathf.Sin(u * 40f + Age * 47f + i));
                    Color c = Color.Lerp(thread, rent, live);
                    float bright = fade * Mathf.Clamp01(Age * 2.5f);
                    threads.Set(i * 2, k, at, Mathf.Lerp(0.3f, 0.95f, live), c, bright * blink * Mathf.Lerp(0.35f, 0.6f, live));
                    threads.Set(i * 2 + 1, k, at, Mathf.Lerp(0.1f, 0.22f, live), Color.Lerp(c, Color.white, 0.6f), bright * blink * Mathf.Lerp(0.5f, 1f, live));
                }
            }
            threads.Lay(2.4f);
        }

        protected override void OnStrike() { if (Off) return; AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.5f); Juice.I.Shake(0.18f); }
        protected override void OnDestroy() => threads?.Drop();
    }

    /// <summary>The Loose Thread's closing: it draws back, folds its wreath shut and puts its whole body over one side of the lane, eye first.</summary>
    public sealed class ClosingEye : Woven
    {
        const float Lunge = 0.5f, Leaving = 0.3f, Out = 8.5f, Wide = 6.6f;
        public float Angle { get; private set; }
        MeshRenderer mark;

        public static ClosingEye Create(Transform parent, float angle, float warn, float hold)
        {
            ClosingEye h = New<ClosingEye>(parent, "Closing", warn, hold, true);
            h.Angle = Tunnel.Wrap(angle);
            h.mark = Mark(h.transform, angle, 0.95f);
            return h;
        }

        public bool In => !Off && Age > WarnTime - Lunge && Age < LiveTo - Leaving;
        public Vector3 Place => In ? Forge.Polar(Angle, Out, 1.2f) : Forge.Polar(Angle, 3.6f, 14.5f);
        protected override bool Covers(Vector2 p, float hull, float at) => (p * Tunnel.RingRadius - (Vector2)Forge.Polar(Angle, Out)).magnitude < Wide + hull * Tunnel.RingRadius;
        protected override void Draw(float dt) => mark.enabled = !Off && Age < WarnTime && Blink;
        protected override void OnStrike() { if (Off) return; AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.5f); Juice.I.Shake(0.5f); Juice.I.Clench(0.8f); }
    }

    /// <summary>
    /// The Undoing's fold: its body turns itself inside out through the lane. Rings of pieces, each of one place, are drawn out of the dark,
    /// close onto the ring and go through it, every one with two openings, each further round than the last. Solid from first to last.
    /// </summary>
    public sealed class FoldedPlaces : Hazard
    {
        const int Side = 4;             // pieces in each of a ring's two halves
        const float Pace = 16f, From = 26f, First = 3.1f, Every = 1.7f, Size = 1.9f, HalfWall = 1.07f, Lo = 6.3f, Hi = 9.7f, Thick = 3.3f;

        sealed class Row { public readonly Transform[] T = new Transform[Side * 2]; public MeshRenderer[] Marks; public float Turn, Rate, Arrives; public bool Gone; }
        Row[] rows;
        Skein threads;
        Func<Vector3> home;
        Color hue;
        float age, recalled = float.MaxValue;
        const int Points = 7;

        public static FoldedPlaces Create(Transform parent, int count, float open, Func<Vector3> home, Color hue)
        {
            var h = new GameObject("Fold").AddComponent<FoldedPlaces>();
            h.transform.SetParent(parent, false);
            h.home = home; h.hue = hue;
            h.rows = new Row[count];
            int realm = Random.Range(0, Realms.Count);
            float way = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < count; i++)
            {
                var r = h.rows[i] = new Row { Turn = Tunnel.Wrap(open), Rate = way * 0.16f, Arrives = First + i * Every };
                for (int k = 0; k < r.T.Length; k++) r.T[k] = Realms.Chunk(h.transform, (realm + i * 5) % Realms.Count, k, 0.1f);
                r.Marks = new[] { h.Marked(), h.Marked() };
                open += way * Random.Range(0.75f, 1.05f);
            }
            h.threads = new Skein(h.transform, "Threads", count * Side * 2, Points);
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.8f);
            h.Draw();
            return h;
        }

        MeshRenderer Marked() => MeshKit.Child(transform, "Mark", MeshKit.Arc(0.95f, 1.05f, -HalfWall, HalfWall * 2f, 9, 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.4f), Vector3.zero, Tunnel.RingRadius).GetComponent<MeshRenderer>();

        /// <summary>The middle of one of a ring's openings; the other is opposite.</summary>
        static float Opening(Row r, float at) => r.Turn + r.Rate * Mathf.Min(0f, at - r.Arrives);

        /// <summary>What has not yet started down the lane is drawn back; what has goes on through.</summary>
        public void LetGo() => recalled = Mathf.Min(recalled, age);
        bool Back(Row r) => (r.Arrives - recalled) * Pace > 20f;

        bool Hits(float angle, float r, float hull, float at)
        {
            if (r < Lo - hull || r > Hi + hull) return false;
            foreach (Row w in rows)
            {
                if (w.Gone || Back(w) || Mathf.Abs(w.Arrives - at) * Pace > Thick) continue;
                float off = Mathf.Abs(Tunnel.Delta(Opening(w, at), angle));
                if (off > Mathf.PI * 0.5f) off = Mathf.PI - off;
                if (off > Mathf.PI * 0.5f - HalfWall - hull / Mathf.Max(1f, r)) return true;
            }
            return false;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            Draw();
            PlayerShip ship = game.Player;
            // The pieces are solid as drawn; this is for a hull that would slip between two.
            if (ship.Alive && Hits(ship.Angle, ((Vector2)ship.Position).magnitude, 0.02f, age)) game.PlayerCrash();
            bool left = false;
            foreach (Row r in rows) left |= !r.Gone;
            if (!left) Remove();
        }

        void Draw()
        {
            Vector3 from = home();
            for (int i = 0; i < rows.Length; i++)
            {
                Row r = rows[i];
                if (r.Gone) continue;
                bool back = Back(r);
                float ahead = (r.Arrives - age) * Pace, born = age - (r.Arrives - First), out01 = Tunnel.EaseOut(born / 1.35f);
                if (back) out01 = Mathf.Min(out01, 1f - Tunnel.EaseInOut((age - recalled) / 0.9f));
                // Wide while it gathers behind the ring, closed onto it well before it gets there, and opening again once it is by.
                float z = Mathf.Min(From, ahead), wide = ahead > 0f ? Mathf.Lerp(8f, 15.5f, Tunnel.EaseInOut((ahead - 9f) / 17f)) : Mathf.Lerp(8f, 15f, Mathf.Clamp01((-ahead - 4f) / 14f)), open = Opening(r, age);
                bool gone = ahead < -24f || (back && age - recalled > 0.9f), blink = Mathf.Repeat(age * 9f, 1f) < 0.55f;
                for (int s = 0; s < 2; s++)
                {
                    r.Marks[s].enabled = !back && ahead < Pace * 1.1f && ahead > 2f && blink && Nearest(i);
                    r.Marks[s].transform.localRotation = Quaternion.Euler(0f, 0f, (r.Turn + Mathf.PI * (0.5f + s)) * Mathf.Rad2Deg);
                }
                for (int k = 0; k < r.T.Length; k++)
                {
                    int line = i * r.T.Length + k;
                    if (r.T[k].gameObject.activeSelf != (born > 0f && !gone)) r.T[k].gameObject.SetActive(born > 0f && !gone);
                    if (gone || born <= 0f) { threads.Hide(line); continue; }
                    float a = open + Mathf.PI * (0.5f + k / Side) + ((k % Side + 0.5f) / Side * 2f - 1f) * HalfWall;
                    Vector3 rest = Forge.Polar(a, wide, z), at = Vector3.Lerp(from, rest, out01);
                    // It turns over about its own length as it folds through.
                    r.T[k].SetPositionAndRotation(at, Quaternion.LookRotation(Forge.Polar(a + Mathf.PI * 0.5f, 1f), Vector3.back) * Quaternion.Euler(0f, 0f, k * 90f + Mathf.Max(0f, ahead - 6f) * 9f));
                    r.T[k].localScale = Vector3.one * (Size * Mathf.Lerp(0.15f, 1f, out01));
                    float bright = 0.6f * out01 * Mathf.Clamp01((ahead + 4f) / 12f);
                    for (int p = 0; p < Points; p++)
                    {
                        float u = p / (Points - 1f);
                        threads.Set(line, p, Vector3.Lerp(from, at, u) + Forge.Polar(a + age * 1.3f + u * 4f, 0.7f * Mathf.Sin(u * Mathf.PI)), 0.1f, hue, bright * Mathf.Clamp01(u * 4f));
                    }
                }
                r.Gone = gone;
            }
            threads.Lay();
        }

        bool Nearest(int i) { for (int k = 0; k < i; k++) if (!rows[k].Gone && rows[k].Arrives > age) return false; return true; }

        public override bool Threatens(float angle, float within)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(within / 0.09f), 1, 24);
            for (int i = 0; i <= steps; i++) if (Hits(angle, Tunnel.RingRadius, HullHalf + 0.2f, age + within * i / steps)) return true;
            return false;
        }

        /// <summary>The middle of the nearer opening of the next ring to come.</summary>
        public override float LaneAt(float angle)
        {
            foreach (Row r in rows)
            {
                float left = r.Arrives - age;
                if (r.Gone || Back(r) || left < -Thick / Pace || left > 1.6f) continue;
                float a = Opening(r, r.Arrives);
                if (Mathf.Abs(Tunnel.Delta(a, angle)) > Mathf.PI * 0.5f) a += Mathf.PI;
                return Mathf.Abs(Tunnel.Delta(a, angle)) < 0.1f ? float.NaN : Tunnel.Wrap(a);
            }
            return float.NaN;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        // The pieces share their meshes; the marks are its own.
        void OnDestroy() { if (rows != null) foreach (Row r in rows) foreach (MeshRenderer m in r.Marks) if (m != null) MeshKit.ReleaseOwned(m.gameObject); threads?.Drop(); }
    }

    /// <summary>
    /// The Undoing's last word: the whole lane comes undone but for two patches it has missed, which stay whole and shine. Everything else lifts
    /// off in threads, and then opens. It is the lane itself and not a thing on it: a roll timed to it goes through.
    /// </summary>
    public sealed class LaneUndone : Woven
    {
        const float Patch = 0.46f, Open = 0.95f;
        const int Fibres = 132, FibrePoints = 7, SeamPoints = 30, RimPoints = 14;
        float at;
        Skein lifted, seams, whole;
        Color thread, rent;

        /// <summary>at is the middle of one patch; the other is opposite.</summary>
        public static LaneUndone Create(Transform parent, float at, float warn, Color thread, Color rent)
        {
            LaneUndone h = New<LaneUndone>(parent, "Undone", warn, Open, false);
            h.at = Tunnel.Wrap(at); h.thread = thread; h.rent = rent;
            h.lifted = new Skein(h.transform, "Lifted threads", Fibres, FibrePoints);
            h.seams = new Skein(h.transform, "Seam", 4, SeamPoints);
            h.whole = new Skein(h.transform, "Whole", 2, RimPoints);
            h.Draw(0f);
            return h;
        }

        /// <summary>How far this is from the middle of the nearer patch.</summary>
        float FromPatch(float angle) { float d = Mathf.Abs(Tunnel.Delta(at, angle)); return Mathf.Min(d, Mathf.PI - d); }

        protected override bool Covers(Vector2 p, float hull, float when)
        {
            float r = p.magnitude;
            return r > 0.72f && r < 1.35f && FromPatch(Mathf.Atan2(p.y, p.x)) > Patch - hull / r;
        }

        public override float LaneAt(float angle)
        {
            if (Off || Age >= LiveTo || FromPatch(angle) < 0.15f) return float.NaN;
            return Mathf.Abs(Tunnel.Delta(at, angle)) < Mathf.PI * 0.5f ? at : Tunnel.Wrap(at + Mathf.PI);
        }

        protected override void Draw(float dt)
        {
            float rise = Off ? 0f : Warned01, open = Off ? 0f : Mathf.Clamp01((Age - WarnTime) / 0.1f), shut = Left01, half = Mathf.PI * 0.5f - Patch;
            for (int f = 0; f < Fibres; f++)
            {
                float side = f % 2 == 0 ? 0f : Mathf.PI, a = at + Mathf.PI * 0.5f + side + ((f / 2 + 0.5f) / (Fibres / 2) * 2f - 1f) * half;
                UnpickingGaze.Fibre(lifted, f, f, a, rise, open, shut, Off ? 0f : 1f, thread, rent, Age);
            }
            lifted.Lay(2.2f);
            bool torn = !Off && Live;
            for (int i = 0; i < 4; i++)
            {
                if (!torn) { seams.Hide(i); continue; }
                float mid = at + Mathf.PI * (0.5f + i / 2);
                for (int k = 0; k < SeamPoints; k++)
                {
                    float u = k / (SeamPoints - 1f), x = (u * 2f - 1f) * half, tear = Mathf.PerlinNoise(x * 9f + i * 20f, Age * 4f) - 0.5f;
                    seams.Set(i, k, Forge.Polar(mid + x, Tunnel.RingRadius + tear * 1.1f), i % 2 == 0 ? 0.95f : 0.22f, i % 2 == 0 ? rent : Color.white, (i % 2 == 0 ? 0.6f : 0.95f) * Mathf.Clamp01(Mathf.Min(u, 1f - u) * 14f));
                }
            }
            seams.Lay(2.4f);
            // What stays whole is drawn as one unbroken thread, so there is always a place shown to go to.
            for (int i = 0; i < 2; i++)
                for (int k = 0; k < RimPoints; k++)
                {
                    float u = k / (RimPoints - 1f);
                    whole.Set(i, k, Forge.Polar(at + i * Mathf.PI + (u * 2f - 1f) * (Patch - 0.06f), Tunnel.RingRadius * 1.04f), 0.3f, thread, (Off ? 0f : 0.8f) * Mathf.Clamp01(Age * 3f) * (1f - shut) * Mathf.Clamp01(Mathf.Min(u, 1f - u) * 10f + 0.2f));
                }
            whole.Lay(2f);
            if (!Off && Age > WarnTime * 0.5f && Age < LiveTo) Juice.I.Clench(0.45f);
        }

        protected override void OnStrike() { if (Off) return; AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.3f); Juice.I.Shake(0.3f); }
        protected override void OnDestroy() { lifted?.Drop(); seams?.Drop(); whole?.Drop(); }
    }
}
