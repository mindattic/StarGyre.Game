using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The worm out of its skin (RSG-T313). The armour splits down its back and it comes out through the split: half as thick, blind, nothing but
    /// muscle, and with its own ribs opened out into two rows of wings. It is quick. It stoops through the ring at you, the whole length of
    /// it, goes round behind you and comes back over your head. When it hangs in front of you to breathe its mouth is open and can be hit;
    /// then it beats up a wind that pushes you round the ring, and the pieces of its old skin come down on that wind. A gland at the root of
    /// each bank of wings feeds them: shoot it out and that bank hangs.
    /// </summary>
    public sealed partial class WormHead
    {
        const int Thin = 24, Winged = 10, Husks = 9, Trail = 210, Glands = 4;
        const float Step = 0.3f, BareHead = 1.25f, Quick = 42f, HuskSize = 0.8f, HuskHalf = 5.2f;

        /// <summary>Two rings of the old skin, hanging in the way or coming down it.</summary>
        sealed class Husk
        {
            public Vector3 At, Way, From;
            public Quaternion Turn, Rolls;
            public LimbFall Run;
            public float Angle, Clock;
            public bool Coming, Gone;
        }

        readonly Transform[] thin = new Transform[Thin], wings = new Transform[Winged * 2];
        readonly float[] thinAt = new float[Thin];
        readonly Skeleton.Hinge[] beats = new Skeleton.Hinge[Winged * 2];
        readonly Part[] glands = new Part[Glands];
        readonly Vector3[] trail = new Vector3[Trail];
        readonly Husk[] husks = new Husk[Husks];
        Transform bareSkull, huskSkull;
        Vector3 heading = Vector3.back, upWas = Vector3.up;
        float unfurl, folded, wantFold, beating, tempo = 1f, thinness, windy;
        bool changing, loose, onRails, adriftNow, breathing;

        /// <summary>True while it changes: nothing can hurt it, and it hurts nobody.</summary>
        public bool Turning => changing;

        // ---------------------------------------------------------------- what was in the skin

        void BuildMoult()
        {
            Material veil = Skins.Of(Surface.Hide, new Color(0.4f, 0.14f, 0.22f), 0.7f, 0.2f), wet = Skins.Of(Surface.Hide, new Color(0.45f, 0.17f, 0.2f), 0.8f, 0.12f);
            float along = 0.9f;
            for (int i = 0; i < Thin; i++)
            {
                float u = i / (Thin - 1f), girth = i < 5 ? Mathf.Lerp(0.86f, 1.08f, i / 5f) : Mathf.Lerp(1.08f, 0.3f, Mathf.Pow((i - 5f) / (Thin - 6f), 1.3f));
                Transform t = thin[i] = NewNode("Bare" + i);
                t.localScale = Vector3.one * girth;
                Bit(t, "Flesh", Foundry.Lathe("endless bare", 12, L(-1.35f, 0.5f), L(-1.05f, 0.78f), L(-0.6f, 0.7f), L(0f, 0.84f), L(0.6f, 0.7f), L(1.05f, 0.76f), L(1.35f, 0.5f)), i % 2 == 0 ? wet : flesh).localScale = P(1f, 0.88f, 1f);
                Bit(t, "Spine", Rod("bare spine", 6, 0.16f, 0f, P(0f, 0.6f, 0.5f), P(0f, 0.95f, 0f), P(0f, 1.15f, -0.7f), P(0f, 1.05f, -1.4f)), horn);
                for (int s = -1; s <= 1; s += 2)
                {
                    Bit(t, "Muscle", Rod("bare muscle" + s, 6, 0.1f, 0.16f, P(s * 0.45f, 0.6f, 0.95f), P(s * 0.72f, 0.42f, 0.1f), P(s * 0.6f, 0.1f, -0.9f)), dark);
                    Bit(t, "Hook", Rod("bare hook" + s, 5, 0.09f, 0f, P(s * 0.5f, -0.5f, 0.1f), P(s * 0.75f, -0.85f, 0f), P(s * 0.5f, -1.15f, -0.4f)), claw);
                }
                Kitbash.Join(t);
                if (i > 0 && i <= Winged) for (int s = 0; s < 2; s++) Wing(t, (i - 1) * 2 + s, s == 0 ? -1f : 1f, 0.62f + 0.46f * Mathf.Sin(Mathf.PI * (i + 0.6f) / (Winged + 1.2f)), veil);
                thinAt[i] = along + 1.05f * girth;
                along += 2.1f * girth;
                t.gameObject.SetActive(false);
            }

            // Its real head: a slim one, all throat, with dark pits where the eyes were set in the armour over it.
            bareSkull = Node(head, "Bare Skull", Vector3.zero);
            Bit(bareSkull, "Case", Foundry.Lathe("endless bare skull", 16, L(-2.1f, 0.42f), L(-1.7f, 0.6f), L(-0.9f, 0.84f), L(0f, 1.02f), L(0.8f, 1.06f), L(1.35f, 1.02f), L(1.5f, 0.92f), L(1.2f, 0.82f)), wet).localScale = P(1.1f, 0.9f, 1f);
            for (int k = -2; k <= 2; k++)
                Bit(bareSkull, "Crest", Rod("bare crest", 6, 0.17f, 0f, P(0f, 0.86f, 1f), P(0f, 1.12f, 0f), P(0f, 1.3f, -1.3f), P(0f, 1.75f, -2.9f)), horn, Vector3.zero, P(0f, 0f, k * 31f)).localScale = P(1f, 1f - 0.09f * Mathf.Abs(k), 1f - 0.12f * Mathf.Abs(k));
            for (int i = 0; i < 4; i++)
            {
                Transform pit = Node(bareSkull, "Pit", EyeAt[i] * 0.76f);
                pit.localRotation = Quaternion.LookRotation(EyeFacing[i], Vector3.up);
                pit.localScale = Vector3.one * (EyeSize[i] * 0.62f);
                Bit(pit, "Rim", Foundry.Lathe("endless socket", 14, L(-0.6f, 0.78f), L(-0.1f, 0.94f), L(0.12f, 0.9f), L(0.1f, 0.78f), L(-0.4f, 0.72f)), horn);
                Bit(pit, "Skin", MeshKit.Ico(0.74f, 1), dark, P(0f, 0f, -0.3f));
            }
            Kitbash.Join(bareSkull);
            bareSkull.gameObject.SetActive(false);

            for (int i = 0; i < Glands; i++)
            {
                Transform g = NewNode("Wing Gland" + i);
                Bit(g, "Sac", Foundry.Lathe("endless wing gland", 9, L(-0.62f, 0.02f), L(-0.45f, 0.34f), L(0f, 0.52f), L(0.45f, 0.36f), L(0.62f, 0.02f)), Look.Glow(Ichor, 1.4f));
                for (int k = 0; k < 4; k++) Bit(g, "Band", Rod("gland band", 5, 0.09f, 0.03f, P(0f, 0.35f, 0.55f), P(0f, 0.62f, 0f), P(0f, 0.3f, -0.65f)), horn, Vector3.zero, P(0f, 0f, k * 90f + 45f));
                Part p = glands[i] = AddPart("Wing gland", g, 0f, 0.3f, 20, Ichor, 1.2f);
                p.Form = 2;
                p.Targetable = false;
                g.gameObject.SetActive(false);
            }
            for (int k = 0; k < Husks; k++) husks[k] = new Husk();
        }

        /// <summary>A rib opened out sideways, and the skin that hangs from it to the next.</summary>
        void Wing(Transform on, int i, float d, float size, Material veil)
        {
            Transform w = wings[i] = Node(on, "Wing", P(d * 0.62f, 0.32f, 0.1f));
            w.localScale = Vector3.one * size;
            Vector3 Along(float u) => P(d * (0.1f + 4.3f * u), 1.25f * Mathf.Sin(u * 2.3f) - 0.5f * u * u, 0.35f - 2.2f * u * u);
            Bit(w, "Rib", Rod("wing rib" + d, 7, 0.2f, 0.02f, Along(0f), Along(0.2f), Along(0.42f), Along(0.65f), Along(0.85f), Along(1.05f)), horn);
            Bit(w, "Strut", Rod("wing strut" + d, 5, 0.09f, 0.02f, Along(0.18f), Along(0.36f) + P(0f, -0.25f, -0.8f), Along(0.5f) + P(0f, -0.3f, -1.9f)), horn);
            Bit(w, "Skin", Foundry.Sheet("endless wing" + d, 9, 5, (u, v) =>
            {
                // Its hind edge is drawn in between the tips, and ragged.
                float deep = 2.5f * (1f - 0.55f * u) - 0.35f * Mathf.Abs(Mathf.Sin(u * 9f));
                return Along(0.04f + 0.96f * u) + P(0f, -0.28f * Mathf.Sin(v * 2.2f), -deep * v);
            }, (u, v) => 0.035f), veil);
            Kitbash.Join(w);
            beats[i] = bones.Bend(w, P(0f, 0f, d), -75f, 88f, 4.2f, 0.5f);
        }

        Vector3 GlandPos(Part p)
        {
            int i = System.Array.IndexOf(glands, p);
            return i < 0 || !thin[0].gameObject.activeSelf ? CentrePos : thin[i < 2 ? 1 : 6].TransformPoint(P(i % 2 == 0 ? -0.72f : 0.72f, 0.3f, 0.75f));
        }

        // ---------------------------------------------------------------- the change

        internal override bool Becoming => changing;
        private protected override bool Rises()
        {
            if (Form == 2) return false;
            if (SelfTest.Active) Debug.Log($"[StarGyre] boss changes: {Title} in {FightTime:0.0}s, gun {G.Player.WeaponName}");
            Hush();
            G.Shots.ClearEnemyShots();
            for (int i = 0; i < Core.R.Length; i++) if (Core.R[i] != null) Core.R[i].sharedMaterial = Core.M[i];
            Core.Flash = 0f;
            CoreOpen = eyesOpen = laneShown = false;
            foreach (Part p in Parts) if (p.Form != 2) { p.Alive = p.Targetable = p.Burns = false; p.T.gameObject.SetActive(false); }
            Vfx.I.Fireball(head.position, 3.2f, Ichor);
            Effects.I.Burst(head.position, Ichor, 3.4f, 20, false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.8f); Juice.I.Flash(Ichor, 0.35f); Juice.I.HitStop(0.12f);
            G.AddScore(5000, CentrePos);
            Form = 2;
            healthWas = 1f;
            changing = true;
            // The first of its health already allows for the gun.
            Core.Max = Mathf.RoundToInt(Core.Max * 0.95f);
            Core.Hp = 1;
            Core.Alive = true;
            StartCoroutine(Second());
            return true;
        }

        IEnumerator Second()
        {
            StartCoroutine(Become.Over(3.4f, t => { if (changing) Core.Hp = Mathf.Max(1, Mathf.RoundToInt(Core.Max * Tunnel.EaseOut(t))); }));
            yield return Moult();
            Core.Hp = Core.Max;
            changing = false;
            foreach (Part p in glands) p.Targetable = true;
            while (true) { yield return Round2(); yield return null; }
        }

        /// <summary>It goes rigid; the shield over its neck lifts, and the light of it comes up through a split that runs back along the armour.</summary>
        IEnumerator Moult()
        {
            Become.Clear(G);
            mode = Mode.Away;
            headTarget = P(0f, 0f, CurrentZ + 1f);
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.3f);
            for (int i = 0; i < 11; i++)
            {
                Transform r = rings[Mathf.Min(i, Rings - 1)];
                Vector3 at = r.position + r.up * r.localScale.x * 1.1f;
                Vfx.I.Fireball(at, 0.9f, Ichor);
                Effects.I.Sparkle(at, Ichor, 7, 1.5f);
                bones.Jolt(0.6f + 0.12f * i);
                headAt.Kick(P(i % 2 == 0 ? 3f : -3f, 1.5f, 0f));
                AudioHub.I.Play(Sfx.Hit, 0.8f, 0.4f + 0.05f * i);
                Juice.I.Shake(0.06f + 0.02f * i);
                yield return Wait(0.115f);
            }
            ComeOut();
            // Forward out of its own face, over, and round to look at you, with the length of it still coming.
            Vector3 from = headAt.At;
            StartCoroutine(Become.Over(1.2f, t => thinness = Tunnel.EaseInOut(t)));
            yield return Fly(2.1f, from, from + P(0.6f, 0.4f, -3f), P(4.4f, 2.6f, 8.4f), P(1.5f, 5.2f, 9.5f), P(-4.6f, 2.4f, 12f), P(-2.4f, -2.6f, 14.5f), P(0f, 0f, 14.5f));
            // The wings are wet and shut. They fill from the front.
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.5f);
            StartCoroutine(Become.Over(1f, t => unfurl = t));
            yield return Wait(0.6f);
            adriftNow = true;
            tempo = 2.4f;
            yield return Wait(0.45f);
            tempo = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.2f);
            Effects.I.Shock(headAt.At, Ichor, 9f, 0.5f);
            Juice.I.Shake(0.4f);
            yield return Wait(0.45f);
        }

        void ComeOut()
        {
            // What it leaves is only a skin: dull, and it holds the shape it had.
            Material dead = Skins.Of(Surface.Sand, new Color(0.25f, 0.22f, 0.21f), 0.9f, 0.05f), edge = Skins.Of(Surface.Rock, new Color(0.15f, 0.13f, 0.13f), 3f, 0.03f);
            huskSkull = Object.Instantiate(skull, transform);
            huskSkull.SetPositionAndRotation(skull.position, skull.rotation);
            huskSkull.localScale = head.localScale;
            lance.SetParent(huskSkull, true);
            skull.gameObject.SetActive(false);
            foreach (Transform s in seats) s.gameObject.SetActive(false);
            bareSkull.gameObject.SetActive(true);
            foreach (Transform t in rings) Deaden(t, dead, edge);
            Deaden(huskSkull, dead, edge);
            foreach (Skeleton.Hinge l in legs) { l.Limp = true; l.Droop = 34f; }
            for (int k = 0; k < Trail; k++) trail[k] = At(k * Step);
            for (int i = 0; i < Thin; i++) thin[i].gameObject.SetActive(true);
            for (int i = 0; i < Glands; i++) glands[i].T.gameObject.SetActive(true);
            for (int s = 0; s < 2; s++) feelers[s].Limp = false;
            for (int k = 0; k < Husks; k++)
            {
                Transform a = rings[k * 2], b = rings[k * 2 + 1];
                husks[k].At = (a.position + b.position) * 0.5f;
                husks[k].Turn = Quaternion.Slerp(a.rotation, b.rotation, 0.5f);
                husks[k].Rolls = Quaternion.identity;
                husks[k].Way = P(0f, 0f, 2f);
            }
            loose = true;
            Vector3 at = head.position;
            Vfx.I.Fireball(at, 4f, Ichor);
            Effects.I.Shock(at, Ichor, 12f, 0.6f);
            for (int k = 0; k < 4; k++) Effects.I.Debris(at + Random.insideUnitSphere * 2f, new Color(0.3f, 0.26f, 0.25f), 6, 1.8f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(0.8f); Juice.I.Flash(Ichor, 0.25f);
        }

        void Deaden(Transform t, Material dead, Material edge)
        {
            foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = r.sharedMaterial == horn || r.sharedMaterial == claw ? horn : r.sharedMaterial == flesh ? edge : dead;
        }

        // ---------------------------------------------------------------- how it flies

        /// <summary>Its head along a curve through these places, at an even pace, the nose where it is going.</summary>
        IEnumerator Fly(float seconds, params Vector3[] way)
        {
            float whole = 0f;
            for (int i = 1; i < way.Length; i++) whole += Vector3.Distance(way[i - 1], way[i]);
            onRails = true;
            for (float t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / seconds);
                float gone = t * whole;
                int k = 1;
                while (k < way.Length - 1 && gone > Vector3.Distance(way[k - 1], way[k])) { gone -= Vector3.Distance(way[k - 1], way[k]); k++; }
                float u = Mathf.Clamp01(gone / Mathf.Max(0.01f, Vector3.Distance(way[k - 1], way[k])));
                Vector3 a = way[Mathf.Max(0, k - 2)], b = way[k - 1], c = way[k], d = way[Mathf.Min(way.Length - 1, k + 1)];
                headTarget = 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * (u * u) + (3f * b - a - 3f * c + d) * (u * u * u));
                yield return null;
            }
            onRails = false;
        }

        void AnimateBare(float dt)
        {
            strike.Tick(dt);
            spit = Mathf.MoveTowards(spit, 0f, dt * 4.5f);
            bones.Harm = Hurt;
            if (healthWas - Health01 > 0.0001f) { bones.Jolt(0.16f); if (!onRails) headAt.Kick(P(0f, 0f, 2.5f)); }
            healthWas = Health01;
            if (!loose)
            {
                PoseHead(dt);
                PoseMouth(dt);
                bones.Tick(dt);
                PlaceBody(dt);
                PlaceLance(dt);
                if (laneMark.gameObject.activeSelf) laneMark.gameObject.SetActive(false);
                return;
            }
            // Beating, it bobs by as much as the wings push down; its mouth hangs open only when it has to breathe.
            mode = breathing ? Mode.Blind : Mode.Away;
            if (State == St.Fight) CoreOpen = breathing && !changing;
            beating += dt * tempo * (onRails ? 1.5f : 1f);
            folded = Mathf.MoveTowards(folded, wantFold, dt * 4f);
            FlyHead(dt);
            PoseMouth(dt);
            for (int i = 0; i < beats.Length; i++)
            {
                if (beats[i].Limp) continue;
                int row = i / 2;
                float wave = Mathf.Sin(beating * 6.2f - row * 0.42f), wide = Mathf.Lerp(26f, 48f, windy);
                beats[i].Aim = Mathf.Lerp(8f + wide * wave, 80f, folded);
                float k = Become.Heavy(unfurl, 0.055f * row, 0.45f + 0.055f * row);
                wings[i].localScale = Vector3.one * (Mathf.Max(0.04f, k) * Mathf.Lerp(1f, 0.55f, folded) * (0.62f + 0.46f * Mathf.Sin(Mathf.PI * (row + 1.6f) / (Winged + 1.2f))));
            }
            bones.Tick(dt);
            PlaceBare(dt);
            for (int k = 0; k < Husks; k++) PlaceHusk(k, dt);
            foreach (Part p in glands)
            {
                if (!p.Alive) continue;
                Vector3 at = GlandPos(p);
                p.T.position = at;
                p.T.rotation = thin[1].rotation;
                p.Targetable = !changing && State == St.Fight && at.z > 4f && at.z < 34f;
                p.Angle = Tunnel.Wrap(Mathf.Atan2(at.y, at.x) - Spin);
                p.Half = Mathf.Clamp(1.1f / Mathf.Max(1f, new Vector2(at.x, at.y).magnitude), 0.2f, 0.5f);
            }
        }

        void FlyHead(float dt)
        {
            float t = bones.Clock;
            Vector3 to = headTarget;
            if (!onRails) to += P(0.9f * Mathf.Sin(t * 0.9f), 0.55f * Mathf.Sin(t * 1.4f) - 0.45f * Mathf.Sin(beating * 6.2f + 0.6f), 0.6f * Mathf.Sin(t * 0.7f));
            Vector3 before = headAt.At;
            if (onRails) headAt.Set(to); else headAt.Tick(to, 1.5f, 0.8f, dt);
            Vector3 at = headAt.At, went = (at - before) / Mathf.Max(dt, 0.004f);
            if (went.sqrMagnitude > 9f) heading = Vector3.Slerp(heading, went.normalized, 1f - Mathf.Exp(-14f * dt)).normalized;
            Vector3 look = onRails ? heading : ((PlayerReady ? G.Player.Position : P(0f, 0f, -4f)) - at).normalized;
            if (State == St.Dying) look = heading;
            // Back uppermost, but on its way through the ring its back is to the outside.
            Vector3 up = wantFold > 0.5f && at.z < 24f ? P(at.x, at.y, 0f).normalized : Vector3.up;
            if (up == Vector3.zero || Mathf.Abs(Vector3.Dot(up, look)) > 0.97f) up = upWas;
            upWas = Vector3.Slerp(upWas, up, 1f - Mathf.Exp(-7f * dt)).normalized;
            Quaternion want = Quaternion.LookRotation(look, upWas) * Quaternion.Euler(2f * Mathf.Sin(t * 1.7f) + (breathing ? -5f : 0f), 0f, 4f * Mathf.Sin(t * 1.1f));
            gaze = Quaternion.Slerp(gaze, want, 1f - Mathf.Exp(-(onRails ? 18f : 7f) * dt));
            head.SetPositionAndRotation(at, gaze);
            head.localScale = Vector3.one * Mathf.Lerp(HeadSize, BareHead, thinness);
        }

        /// <summary>It goes where its head has been. The wind of the way draws what hangs behind it out down the tunnel.</summary>
        void PlaceBare(float dt)
        {
            Vector3 nape = head.TransformPoint(Nape * 0.86f);
            float drift = (onRails ? 6f : 13f) * dt;
            for (int k = 0; k < Trail; k++) trail[k].z += drift;
            float gap = Vector3.Distance(nape, trail[0]);
            if (gap > Step)
            {
                int n = Mathf.Min(Trail - 1, Mathf.FloorToInt(gap / Step));
                Vector3 last = trail[0], way = (nape - last) / gap;
                System.Array.Copy(trail, 0, trail, n, Trail - n);
                for (int k = 0; k < n; k++) trail[n - 1 - k] = last + way * (Step * (k + 1));
                gap -= n * Step;
            }
            Vector3 Back(float s)
            {
                if (s <= gap) return Vector3.Lerp(nape, trail[0], s / Mathf.Max(0.001f, gap));
                float f = Mathf.Min((s - gap) / Step, Trail - 1.001f);
                int k = (int)f;
                return Vector3.Lerp(trail[k], trail[k + 1], f - k);
            }
            Vector3 up = head.up;
            for (int i = 0; i < Thin; i++)
            {
                float g = thin[i].localScale.x, s = thinAt[i];
                Vector3 front = Back(Mathf.Max(0f, s - g)), back = Back(s + g), along = front - back;
                if (along.sqrMagnitude < 0.0001f) along = head.forward;
                up = Vector3.ProjectOnPlane(up, along);
                up = up.sqrMagnitude < 0.0001f ? head.right : up.normalized;
                thin[i].SetPositionAndRotation((front + back) * 0.5f + up * (0.16f * Mathf.Sin(beating * 6.2f - i * 0.42f - 0.8f) * (1f - folded)), Quaternion.LookRotation(along, up));
            }
        }

        /// <summary>The skin, in lengths of two rings: turning over a long way off, or on its way down one lane.</summary>
        void PlaceHusk(int i, float dt)
        {
            Husk h = husks[i];
            Transform a = rings[i * 2], b = rings[i * 2 + 1];
            if (i == 0)
            {
                // The empty head goes off back into the fog, with whatever of the skin there is no use for.
                huskSkull.position += P(1.4f, -1f, adriftNow ? 13f : 2f) * dt;
                huskSkull.Rotate(14f * dt, 9f * dt, 0f, Space.World);
                if (huskSkull.position.z > 95f) huskSkull.gameObject.SetActive(false);
                for (int k = Husks * 2; k < Rings; k++)
                {
                    rings[k].position += P(0f, 0f, adriftNow ? 13f : 2f) * dt;
                    if (rings[k].position.z > 120f) rings[k].gameObject.SetActive(false);
                }
            }
            if (h.Gone) return;
            h.Clock += dt;
            if (h.Coming)
            {
                float left = h.Run != null ? h.Run.Until : 0f;
                Vector3 to = Forge.Polar(h.Angle, Tunnel.RingRadius, HuskHalf + 15f * left);
                h.At = h.Clock < 0.6f ? Vector3.Lerp(h.From, to, Tunnel.EaseInOut(h.Clock / 0.6f)) : to;
                h.Turn = Quaternion.Slerp(h.Turn, Quaternion.LookRotation(Vector3.back, P(Mathf.Cos(h.Angle), Mathf.Sin(h.Angle), 0f)), 1f - Mathf.Exp(-5f * dt));
                h.Rolls *= Quaternion.Euler(0f, 0f, 40f * dt);
                if (h.At.z < -24f)
                {
                    // Round again, from out of the fog.
                    h.Coming = false; h.Run = null; h.Clock = 0f;
                    h.At = Forge.Polar(h.Angle + 2f, 15f, 88f);
                }
            }
            else if (adriftNow)
            {
                float t = bones.Clock * 0.11f + i * Tunnel.TwoPi / Husks;
                Vector3 rest = P(Mathf.Cos(t) * 14f, Mathf.Sin(t) * 12f, 33f + 5f * (i % 3));
                h.Way = Vector3.Lerp(h.Way, Vector3.ClampMagnitude(rest - h.At, 16f), 1f - Mathf.Exp(-1.2f * dt));
                h.At += h.Way * dt;
                h.Turn = Quaternion.Euler(9f * dt * (i % 2 == 0 ? 1f : -1f), 7f * dt, 5f * dt) * h.Turn;
            }
            else h.At += h.Way * dt;
            Quaternion q = h.Turn * h.Rolls;
            if (!adriftNow) return;      // still whole, and still where it left it
            float small = Mathf.MoveTowards(a.localScale.x, HuskSize * 2f, dt * 0.8f);
            a.localScale = b.localScale = Vector3.one * small;
            float off = RingLong * small * 0.47f;
            // Taken over from the shape it hung in, not snatched.
            float take = 1f - Mathf.Exp(-(h.Coming ? 20f : 5f) * dt);
            a.SetPositionAndRotation(Vector3.Lerp(a.position, h.At + q * P(0f, 0.2f, off), take), Quaternion.Slerp(a.rotation, q * Quaternion.Euler(-9f, 0f, 0f), take));
            b.SetPositionAndRotation(Vector3.Lerp(b.position, h.At + q * P(0f, 0.2f, -off), take), Quaternion.Slerp(b.rotation, q * Quaternion.Euler(9f, 0f, 0f), take));
        }

        // ---------------------------------------------------------------- what stops a shot

        /// <summary>It is long and it moves: each thing on it is hit where it is, and the skin takes what it is in the way of.</summary>
        public override bool SweepShot(float angle, float prevZ, float z, int damage)
        {
            if (Form != 2) return base.SweepShot(angle, prevZ, z, damage);
            if (State != St.Fight || changing) return false;
            bool Past(float plane) => prevZ < plane && z >= plane;
            foreach (Husk h in husks)
                if (h.Coming && Past(Mathf.Max(0.5f, h.At.z - HuskHalf)) && Mathf.Abs(Tunnel.Delta(h.Angle, angle)) < 0.4f)
                {
                    Effects.I.Sparks(Tunnel.Point(angle, Mathf.Max(0.5f, h.At.z - HuskHalf)), horn.color, 2);
                    return true;
                }
            foreach (Part p in glands)
            {
                if (!p.Alive || !p.Targetable || !Past(GlandPos(p).z) || Mathf.Abs(Tunnel.Delta(p.WorldAngle(Spin), angle)) > p.Half) continue;
                Damage(p, damage, GlandPos(p));
                return true;
            }
            Vector3 at = head.position;
            if (!CoreOpen || !Core.Alive || !Past(at.z - 1.5f)) return false;
            Damage(Core, damage, MouthPos);
            return true;
        }

        private protected override bool Lure(float angle, float from, out Vector3 at, out float plane, out Part to)
        {
            if (Form != 2) return base.Lure(angle, from, out at, out plane, out to);
            at = Vector3.zero; plane = float.MaxValue; to = null;
            if (State != St.Fight || changing) return false;
            foreach (Part p in glands)
            {
                Vector3 g = GlandPos(p);
                if (!Open(p) || g.z <= from || g.z >= plane || Mathf.Abs(Tunnel.Delta(p.WorldAngle(Spin), angle)) > p.Half) continue;
                to = p; at = g; plane = g.z;
            }
            float mouth = head.position.z - 1.5f;
            if (Open(Core) && mouth > from && mouth < plane) { to = Core; at = MouthPos; plane = mouth; }
            return to != null;
        }

        // ---------------------------------------------------------------- what it does

        bool Bank(int i) => glands[i].Alive;
        int Flying { get { int n = 0; foreach (Part p in glands) if (p.Alive) n++; return n; } }

        IEnumerator Round2()
        {
            int stoops = Hurt > 0.5f ? 3 : 2;
            for (int n = 0; n < stoops; n++) yield return Stoop(n < stoops - 1);
            yield return Hang();
            yield return Gust();
            yield return Beat();
        }

        /// <summary>It draws back along the lane it has chosen, shuts its wings, and comes down it and through the ring from end to end; then
        /// round behind you, and home over your head.</summary>
        IEnumerator Stoop(bool again)
        {
            float a = PlayerReady ? G.Player.Angle : -Mathf.PI * 0.5f;
            Vector3 O(float r, float z) => Forge.Polar(a, r, z);
            // Short of wings it is slower to get up to it.
            float warn = Flying > 1 ? 1.2f : 1.45f, dive = 0.52f;
            float length = thinAt[Thin - 1] + 2f, passing = length / Quick;
            LimbFall lane = LimbFall.Create(G.HazardRoot, warn, passing + 0.12f, 6f, 10.5f, 1.55f, _ => a);
            G.AddHazard(lane);
            AudioHub.I.Play(Sfx.Warning, 0.6f, 0.7f);
            wantFold = 1f;
            Vector3 from = headAt.At, top = O(5f, 24f);
            yield return Fly(Mathf.Max(0.3f, lane.Until - dive), from, Vector3.Lerp(from, top, 0.5f) + P(0f, 0f, 2.5f), top);
            // The last of the way is timed from the mark, so that it is there when it says.
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.45f);
            yield return Fly(Mathf.Max(0.2f, lane.Until), top, O(8.3f, 13f), O(Tunnel.RingRadius, 0f));
            Juice.I.Shake(0.5f); Juice.I.Kick(2.5f);
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.8f);
            Vector3 hang = P(0f, 0f, 14.5f);
            float side = Random.value < 0.5f ? 0.5f : -0.5f;
            Vector3 S(float turn, float r, float z) => Forge.Polar(a + turn * side, r, z);
            Vector3[] round = { O(Tunnel.RingRadius, 0f), O(8.1f, -13f), S(0.4f, 12.5f, -24f), S(1f, 18.5f, -20f), S(1.5f, 19f, -4f), S(2f, 17f, 10f), S(2.5f, 10f, 21f), again ? P(0f, 0f, 19f) : hang };
            float far = 0f;
            for (int i = 1; i < round.Length; i++) far += Vector3.Distance(round[i - 1], round[i]);
            StartCoroutine(OpenAfter(passing + 0.4f));
            yield return Fly(far / Quick, round);
            headTarget = round[round.Length - 1];
        }

        IEnumerator OpenAfter(float seconds) { yield return Wait(seconds); wantFold = 0f; }

        IEnumerator Hang()
        {
            wantFold = 0f;
            headTarget = P(0f, 0f, 14.5f);
            for (int i = 0; i < 3; i++) { if (PlayerReady) Spit(G.Player.Angle); yield return Wait(0.2f); }
        }

        /// <summary>It hangs there gasping and beats up a wind. The wind takes you round the ring, never as fast as you can fly, and brings the
        /// old skin down on it, a length at a time, always where it is taking you.</summary>
        IEnumerator Gust()
        {
            float way = Random.value < 0.5f ? 1f : -1f, seconds = Hurt > 0.5f ? 6f : 5f;
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.3f);
            tempo = 1.8f;
            StartCoroutine(Become.Over(0.6f, t => windy = t));
            breathing = true;
            yield return Wait(0.5f);
            G.AddHazard(Pull.Create(G.HazardRoot, way * (Flying > 2 ? 1.9f : 1.2f), seconds - 1.2f, Ichor));
            float every = Hurt > 0.5f ? 0.85f : 1.1f, next = 0f;
            for (float t = 0f; t < seconds - 0.5f; t += Time.deltaTime)
            {
                if ((next -= Time.deltaTime) <= 0f && t < seconds - 2f)
                {
                    next = every;
                    Send((PlayerReady ? G.Player.Angle : 0f) + way * 0.75f);
                }
                yield return null;
            }
            breathing = false;
            tempo = 1f;
            StartCoroutine(Become.Over(0.5f, t => windy = 1f - t));
            yield return Wait(0.4f);
        }

        void Send(float angle)
        {
            Husk best = null;
            foreach (Husk h in husks) if (!h.Coming && !h.Gone && h.At.z > 20f && h.At.z < 60f && (best == null || Mathf.Abs(Tunnel.Delta(Tunnel.AngleOf(h.At), angle)) < Mathf.Abs(Tunnel.Delta(Tunnel.AngleOf(best.At), angle)))) best = h;
            if (best == null) return;
            best.Coming = true; best.Clock = 0f; best.From = best.At; best.Angle = Tunnel.Wrap(angle);
            // Its near end is at the ring as the mark ends, and it stands across it until its far end has gone by.
            best.Run = LimbFall.Create(G.HazardRoot, 1.35f, 2f * HuskHalf / 15f + 0.1f, 5f, 11.5f, 2.3f, _ => angle);
            G.AddHazard(best.Run);
        }

        /// <summary>Slow full beats, and each throws a ring of air and grit off its wings.</summary>
        IEnumerator Beat()
        {
            int many = Mathf.Min(Hurt > 0.5f ? 3 : 2, Mathf.Max(1, Flying));
            StartCoroutine(Become.Over(0.4f, t => windy = t));
            tempo = 0.7f;
            float you = PlayerReady ? G.Player.Angle : 0f;
            for (int n = 0; n < many; n++)
            {
                float gap = you + (n % 2 == 0 ? 0.9f : -0.9f);
                G.AddHazard(Shockwave.Create(G.HazardRoot, headAt.At.z, 0.7f, 0.85f, new[] { Tunnel.Wrap(gap), Tunnel.Wrap(gap + Mathf.PI) }, 0.46f, Ichor));
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.5f);
                yield return Wait(1.25f);
                you = gap;
            }
            StartCoroutine(Become.Over(0.4f, t => windy = 1f - t));
            tempo = 1f;
            yield return Wait(0.5f);
        }

        void GlandGone(Part p)
        {
            int i = System.Array.IndexOf(glands, p);
            // The five wings it fed on that side go slack and hang.
            for (int row = 0; row < Winged; row++)
            {
                if (row / 5 != i / 2) continue;
                Skeleton.Hinge w = beats[row * 2 + i % 2];
                w.Limp = true; w.Droop = -58f;
            }
            bones.Jolt(1.5f);
            if (!onRails) headAt.Kick(P(i % 2 == 0 ? 9f : -9f, -4f, 5f));
            Effects.I.Burst(GlandPos(p), Ichor, 2f, 16, false);
        }

        // ---------------------------------------------------------------- the end

        /// <summary>The wings go first. It climbs once more, coils on itself, and bursts from the tail up; and its skin, a long way off, goes to dust.</summary>
        IEnumerator DieBare()
        {
            breathing = false; CoreOpen = false; wantFold = 0f;
            G.Shots.ClearEnemyShots();
            for (int i = 0; i < beats.Length; i++) { beats[i].Limp = true; beats[i].Droop = -40f - 3f * (i / 2); }
            foreach (Skeleton.Hinge h in jaws) { h.Limp = true; h.Droop = 34f; }
            foreach (Skeleton.Chain c in feelers) c.Limp = true;
            bones.Jolt(3f);
            foreach (Husk h in husks) { h.Coming = false; h.Run = null; }
            // Wherever it was hit, its way from there stays off the ring.
            Vector3 at = headAt.At;
            if (at.z < 9f) { float a = Tunnel.AngleOf(at); at = Forge.Polar(a, 18f, 6f); headAt.Set(at); }
            StartCoroutine(Fly(2.2f, at, P(4f, 5f, 17f), P(-3.5f, 4f, 19f), P(-3f, -3.5f, 20f), P(3.2f, -3f, 21f), P(1.5f, 1.5f, 20f), P(0f, 0f, 19f)));
            yield return new WaitForSeconds(0.6f);
            for (int i = Thin - 1; i >= 0; i--)
            {
                Vector3 p = thin[i].position;
                Vfx.I.Fireball(p, 1.1f + 0.7f * thin[i].localScale.x, Ichor);
                if (i % 2 == 0) Effects.I.Burst(p, Ichor, 1.8f, 8, false);
                Breakup.I.Wreck(thin[i], p, P(0f, -2f, 3f), 1.3f, 1.6f, 0.2f, 8);
                thin[i].gameObject.SetActive(false);
                foreach (Part g in glands) if (g.Alive && i <= 1) g.T.gameObject.SetActive(false);
                if (i % 5 == 0)
                {
                    int k = i / 5;
                    if (k < Husks) { Breakup.I.Wreck(rings[k * 2], husks[k].At, Vector3.zero, 0.8f, 1.8f, 0f, 8, 0f); Breakup.I.Wreck(rings[k * 2 + 1], husks[k].At, Vector3.zero, 0.8f, 1.8f, 0f, 8, 0f); rings[k * 2].gameObject.SetActive(false); rings[k * 2 + 1].gameObject.SetActive(false); husks[k].Gone = true; }
                }
                AudioHub.I.Play(Sfx.Boom, 0.5f, Mathf.Lerp(1.1f, 0.5f, i / (float)Thin));
                Juice.I.Shake(0.14f);
                yield return new WaitForSeconds(Mathf.Lerp(0.04f, 0.1f, i / (float)Thin));
            }
            yield return new WaitForSeconds(0.35f);
            Vfx.I.Fireball(head.position, 4f, Ichor);
            Effects.I.Shock(head.position, Ichor, 13f, 0.7f);
            Effects.I.Burst(head.position, Ichor, 5f, 30, false);
            Breakup.I.Wreck(transform, head.position, Vector3.zero, 1.7f, 1.9f, 0.4f, 70);
            foreach (Transform c in transform) c.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.55f);
            Juice.I.Flash(Ichor, 0.5f);
            Juice.I.Shake(0.8f);
            yield return new WaitForSeconds(1.6f);
            Finish();
        }
    }
}
