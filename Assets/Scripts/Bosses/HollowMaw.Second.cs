using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Hollow Maw turned inside out (RSG-T313). Its jaws tear loose at one corner each and hang, and the lining of its throat comes out
    /// through the mouth: nine toothed plates that swing right over and shut to a point, a drill as wide as its neck, which it drives through
    /// one side of the ring and drags along it. Three glands at the roots of the plates hold them on. Shoot one out and its three
    /// plates go, and the throat can be hit through the hole as it turns past your gun; it also has to open them all to draw breath.
    /// </summary>
    public sealed partial class HollowMaw
    {
        const int Plates = 9, Roots = 3;
        const float Shut = 145f, Wide = 236f;

        Transform crown;
        readonly Transform[] cheeks = new Transform[2], torn = new Transform[2], seats = new Transform[Roots];
        readonly Skeleton.Hinge[] leaves = new Skeleton.Hinge[Plates], swings = new Skeleton.Hinge[2];
        readonly Part[] roots = new Part[Roots];
        readonly bool[] missing = new bool[Plates];
        readonly float[] turned = new float[Plates];
        LimbFall bore;
        Vector2 off, offSpeed;
        float out01, bloom, drive, drivenAt, turnRate, planeWas, gapeTo;
        bool changing, raging;

        /// <summary>True while it changes: nothing can hurt it, and it hurts nobody.</summary>
        public bool Turning => changing;

        protected override Vector3 BodyPos => base.BodyPos + (Vector3)off;
        float Plane => CurrentZ - 3f;

        // ---------------------------------------------------------------- what was in its throat

        /// <summary>The plates lie along the throat, teeth inward, each hinged at the lip; turned right over they stand out in front, teeth outward.</summary>
        void BuildBore(float R)
        {
            crown = Node(head, "Crown", new Vector3(0f, 0f, 3.4f));
            float at = R * 0.47f;
            MeshKit.Child(crown, "Everted lip", Foundry.Lathe("hollowmaw everted lip", 22, new Vector2(1.1f, at * 0.84f), new Vector2(0.2f, at * 0.8f), new Vector2(-0.35f, at * 0.9f), new Vector2(-0.45f, at * 1.05f), new Vector2(-0.1f, at * 1.17f), new Vector2(0.9f, at * 1.12f)), gum, Vector3.zero, Vector3.zero);
            Mesh lining = Foundry.Sheet("hollowmaw throat plate", 4, 7, (u, v) =>
            {
                float wide = at * 0.69f * (1f - 0.72f * v * v), x = (u - 0.5f) * wide;
                return new Vector3(x, 0.55f * (x * x) / at + 0.45f * Mathf.Sin(v * Mathf.PI) + 0.1f * Mathf.Sin(v * 19f), v * R * 0.7f);
            }, (u, v) => 0.24f);
            Mesh tooth = Foundry.Rod("hollowmaw grinder", 5, 0.2f, 0f, new Vector3(0f, 0.15f, 0f), new Vector3(0f, -0.5f, -0.3f), new Vector3(0f, -1.05f, -0.3f));
            Mesh point = Foundry.Rod("hollowmaw bore point", 6, 0.36f, 0f, new Vector3(0f, 0.1f, -0.9f), new Vector3(0f, 0f, 0.1f), new Vector3(0f, -0.1f, 1.1f), new Vector3(0f, 0.15f, 1.9f));
            for (int i = 0; i < Plates; i++)
            {
                Transform leaf = Node(Spoke(crown, "Root" + i, i * 360f / Plates), "Throat plate", new Vector3(0f, at, 0f));
                MeshKit.Child(leaf, "Lining", lining, i % 3 == 1 ? shell : gum, Vector3.zero, Vector3.zero);
                MeshKit.Child(leaf, "Rib", Foundry.Rod("hollowmaw throat rib", 6, 0.26f, 0.1f, new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0.75f, R * 0.25f), new Vector3(0f, 0.55f, R * 0.5f), new Vector3(0f, 0.2f, R * 0.7f)), horn, Vector3.zero, Vector3.zero);
                MeshKit.Child(leaf, "Point", point, bone, new Vector3(0f, 0.12f, R * 0.68f), Vector3.zero);
                // Each plate's teeth stand a little further round than the last row's, so that together they make a screw.
                for (int k = 0; k < 7; k++)
                {
                    float v = (k + 0.6f) / 7.6f, lean = (k % 3 - 1) * 0.27f;
                    MeshKit.Child(leaf, "Tooth", tooth, bone, new Vector3(lean * at * 0.7f * (1f - 0.7f * v * v), 0.42f * Mathf.Sin(v * Mathf.PI) + 0.05f, v * R * 0.7f), new Vector3(0f, 0f, lean * 40f)).transform.localScale = Vector3.one * (1.15f - 0.45f * v);
                }
                Kitbash.Join(leaf);
                leaves[i] = bones.Bend(leaf, Vector3.right, -8f, 262f, 2.1f, 0.6f);
            }
            for (int i = 0; i < Roots; i++)
            {
                seats[i] = Node(Spoke(crown, "Seat" + i, (i * 3 + 1) * 360f / Plates), "Gland seat", new Vector3(0f, at * 1.16f, -0.35f));
                Transform t = NewNode("Gland" + i);
                MeshKit.Child(t, "Gland", Foundry.Lathe("hollowmaw root gland", 9, new Vector2(-0.75f, 0.02f), new Vector2(-0.6f, 0.42f), new Vector2(0f, 0.66f), new Vector2(0.6f, 0.56f)), Look.Glow(venom, 1.2f), Vector3.zero, Vector3.zero);
                for (int k = 0; k < 5; k++)
                    MeshKit.Child(t, "Claw", Foundry.Rod("hollowmaw gland claw", 5, 0.17f, 0f, new Vector3(0f, 0.85f, 0.4f), new Vector3(0f, 0.8f, -0.3f), new Vector3(0f, 0.35f, -0.85f)), horn, Vector3.zero, new Vector3(0f, 0f, k * 72f));
                roots[i] = AddPart("Gland" + i, t, 0f, 0.36f, 24, venom, 1.2f);
                roots[i].Form = 2;
                roots[i].Targetable = false;
                t.gameObject.SetActive(false);
            }
            // Each jaw hangs on a corner of the mouth when it goes: until then the pivot does nothing.
            for (int j = 0; j < 2; j++)
            {
                float side = j == 0 ? 1f : -1f;
                torn[j] = Node(head, "Torn corner", new Vector3(side * R * 0.62f, 0f, 0f));
                swings[j] = bones.Bend(torn[j], Vector3.forward, -230f, 60f, 0.9f, 0.3f);
            }
            crown.gameObject.SetActive(false);
        }

        Vector3 RootPos(Part p)
        {
            int i = System.Array.IndexOf(roots, p);
            return i < 0 || !crown.gameObject.activeSelf ? CentrePos : seats[i].position;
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
            CoreOpen = spewing = false;
            foreach (Part p in Parts) if (p.Form != 2) { p.Alive = p.Targetable = p.Burns = false; }
            Vfx.I.Fireball(CentrePos, 3.2f, glow);
            Effects.I.Burst(CentrePos, glow, 3.4f, 20, false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.8f); Juice.I.Flash(glow, 0.35f); Juice.I.HitStop(0.12f);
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
            StartCoroutine(Become.Over(3f, t => { if (changing) Core.Hp = Mathf.Max(1, Mathf.RoundToInt(Core.Max * Tunnel.EaseOut(t))); }));
            yield return Evert();
            Core.Hp = Core.Max;
            changing = false;
            foreach (Part p in roots) p.Targetable = true;
            while (true) { yield return Round2(); yield return null; }
        }

        /// <summary>It gags, both jaws go, and its throat comes up.</summary>
        IEnumerator Evert()
        {
            Become.Clear(G);
            float spin = Spin;
            SpinSpeed = 0f;
            skull.Kick(new Vector3(0f, 0f, 5f), new Vector3(-80f, 30f, 40f));
            body.Crack(new Vector3(60f, -160f, 0f));
            StartCoroutine(Become.Over(2.6f, t => Spin = Mathf.Lerp(Tunnel.Wrap(spin), 0f, Tunnel.EaseInOut(t))));
            for (int i = 0; i < Mandibles; i++)
            {
                if (Parts[i].T.gameObject.activeSelf)
                {
                    Vector3 away = (Vector3)(Vector2)(arms[i].T.position - CentrePos);
                    Become.Give(blades[i].T.position, venom, 0.9f);
                    bones.Shed(arms[i].T, away.normalized * 7f + new Vector3(0f, 2f, 9f));
                }
                yield return Wait(0.07f);
            }
            for (int j = 0; j < 2; j++) { TearJaw(j); yield return Wait(0.42f); }

            crown.gameObject.SetActive(true);
            for (int i = 0; i < Roots; i++) roots[i].T.gameObject.SetActive(true);
            foreach (Skeleton.Hinge h in leaves) h.Snap(0f);
            AudioHub.I.Play(Sfx.Roll, 1f, 0.32f);
            float next = 0f;
            yield return Become.Over(2f, t =>
            {
                out01 = Become.Part(t, 0f, 0.55f);
                // One plate after another heaves over the lip, each pushed by the next.
                for (int i = 0; i < Plates; i++) turned[i] = Become.Heavy(t, 0.12f + 0.055f * i, 0.56f + 0.055f * i);
                for (int i = 0; i < Roots; i++) roots[i].T.localScale = Vector3.one * Mathf.Max(0.02f, Become.Heavy(t, 0.6f + 0.1f * i, 0.95f));
                if (t < next) return;
                next = t + 0.12f;
                Vfx.I.Burn(crown.position + (Vector3)Random.insideUnitCircle * 3f, 1.4f, 0.4f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.45f + 0.3f * t);
                Juice.I.Shake(0.1f);
            });
            yield return Wait(0.25f);
            // It opens wide once, holds it, and shuts to a point.
            gapeTo = 1f;
            turnRate = 40f;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.45f);
            Effects.I.Shock(Mouth, glow, 16f, 0.6f);
            Juice.I.Shake(0.5f); Juice.I.Kick(4f);
            yield return Wait(0.75f);
            gapeTo = 0f;
            yield return Wait(0.3f);
        }

        /// <summary>One corner of a jaw gives: the skin rips and it swings from the other.</summary>
        void TearJaw(int j)
        {
            Transform jaw = jaws[j].T;
            Become.Give(torn[1 - j].position, glow, 1.3f);
            Breakup.I.Wreck(cheeks[j], CentrePos, new Vector3(0f, 0f, 5f), 0.8f, 1.2f, 0f, 12, 0f);
            jaw.SetParent(torn[j], true);
            jaws[j].Rest = Quaternion.identity;
            jaws[j].Max = 150f;
            swings[j].Limp = true;
            swings[j].Droop = j == 0 ? -186f : -52f;        // the upper one goes right over the side of the head and hangs beside the lower
            swings[j].Kick(j == 0 ? -220f : -160f);
            jaws[j].Kick(180f);
            skull.Kick(new Vector3(j == 0 ? -2f : 2f, 0f, 1f), new Vector3(0f, 0f, j == 0 ? 50f : -50f));
        }

        // ---------------------------------------------------------------- how it moves

        void PoseBore(float dt)
        {
            float t = Time.time;
            reach = Mathf.MoveTowards(reach, 0f, dt * 14f);
            crown.localPosition = new Vector3(0f, 0f, Mathf.Lerp(3.4f, -0.5f, out01));
            bloom = Mathf.MoveTowards(bloom, gapeTo, dt * (gapeTo > bloom ? 3.4f : 2.2f));
            // Once plates are gone its throat shows through the holes, and shots go in by them.
            if (State == St.Fight) CoreOpen = !changing && (bloom > 0.45f || System.Array.IndexOf(missing, true) >= 0);
            float open = Mathf.Lerp(Shut, Wide, Tunnel.EaseInOut(bloom)), breath = bloom * 6f * Mathf.Sin(t * 5f);
            for (int i = 0; i < Plates; i++) leaves[i].Aim = turned[i] * (open + breath * (i % 2 == 0 ? 1f : -1f));
            float rate = changing ? turnRate : bore != null && !bore.Over ? 620f * drive : Mathf.Lerp(raging ? 150f : 105f, 26f, bloom);
            turnRate = Mathf.MoveTowards(turnRate, rate, dt * 420f);
            crown.Rotate(0f, 0f, turnRate * dt, Space.Self);
            for (int i = 0; i < Roots; i++) roots[i].Angle = Tunnel.Wrap(Tunnel.AngleOf(seats[i].position) - Spin);

            jaws[0].Aim = 124f + 5f * Mathf.Sin(t * 1.3f);
            jaws[1].Aim = 132f + 5f * Mathf.Sin(t * 1.1f + 1f);
            for (int i = 0; i < Folds; i++) folds[i].Aim = 40f + 30f * bloom + 9f * Mathf.Sin(t * 4.5f - i * 0.5f);
            Drive(dt);
            body.Bend = new Vector3(16f * Mathf.Sin(t * 0.5f), 24f + 18f * Mathf.Sin(t * 0.37f), 0f) * (1f - 0.6f * drive);
            body.Swim = new Vector3(2f, 6f + 6f * drive, 0f);
        }

        /// <summary>Where the head is: weaving at the far end, or drawn back in line with a place on the ring and driven down onto it.</summary>
        void Drive(float dt)
        {
            float t = Time.time;
            Vector2 to = changing ? Vector2.zero : new Vector2(Mathf.Sin(t * 0.9f) * 1.5f, Mathf.Sin(t * 1.3f + 1f) * 1.1f);
            float z = Z, quick = 0.5f;
            drive = 0f;
            if (bore != null && !bore.Over)
            {
                float left = bore.Until, k = Mathf.Clamp01(1f - left / 0.5f);       // drawn back, and then all at once
                drive = k * k;
                drivenAt = bore.At(0.05f);
                to = Forge.Polar(drivenAt, Mathf.Lerp(4.5f, 9.3f, drive));
                z = Mathf.Lerp(Z + 4f, 3f, drive);
                quick = k > 0f ? 0.07f : 0.3f;
                if (left < 0f && Random.value < 0.7f) Effects.I.Sparks(Tunnel.Ring(drivenAt + Random.Range(-0.3f, 0.3f)), new Color(1f, 0.7f, 0.35f), 2);
            }
            off = Vector2.SmoothDamp(off, to, ref offSpeed, quick, 90f, Mathf.Max(dt, 0.0001f));
            CurrentZ = drive > 0f ? Mathf.Lerp(CurrentZ, z, 1f - Mathf.Exp(-16f * dt)) : Mathf.MoveTowards(CurrentZ, z, dt * 15f);
            skull.Shift = Vector3.zero;
            skull.Lean = Vector3.ClampMagnitude(new Vector3(offSpeed.y, -offSpeed.x, -offSpeed.x), 14f) * (1f - drive);
        }

        // ---------------------------------------------------------------- what hits it

        bool SweepBore(float angle, float prevZ, float z, int damage)
        {
            if (prevZ >= Mathf.Max(planeWas, Plane) || z < Plane) return false;
            // Well off to one side it leaves the rest of the lane clear.
            if (!CoreOpen && off.magnitude > 3f && Mathf.Abs(Tunnel.Delta(Tunnel.AngleOf(off), angle)) > 0.75f) return false;
            return TakeShot(angle, damage, Tunnel.Point(angle, Plane));
        }

        /// <summary>A gland bursts and lets go of its plates. The last one's stay on, but it can no longer shut them.</summary>
        void RootGone(Part p)
        {
            int r = System.Array.IndexOf(roots, p);
            if (r < 0) return;
            skull.Kick(new Vector3(0f, 0f, 4f), new Vector3(-50f, 0f, 60f));
            for (int k = 0; k < 3; k++)
            {
                int i = r * 3 + k;
                if (!AnyPartAlive) continue;
                missing[i] = true;
                Vector3 away = (Vector3)(Vector2)(leaves[i].T.position - CentrePos);
                Vfx.I.Fireball(leaves[i].T.position, 0.9f, venom);
                bones.Shed(leaves[i].T, away.normalized * 7f + new Vector3(0f, 1f, 8f + 2f * k));
            }
            if (!AnyPartAlive) gapeTo = 1f;
        }

        // ---------------------------------------------------------------- the fight

        IEnumerator Round2()
        {
            raging = Health01 < 0.5f;
            yield return Grist(raging ? 4.6f : 3.6f);
            yield return Wait(0.5f);
            for (int i = 0; i < (raging ? 2 : 1); i++) yield return Bore();
            yield return Breath(raging ? 3 : 2);
            yield return Wait(0.4f);
        }

        /// <summary>The drill stands and grinds, and what it breaks off flies from the tips in three arms: go round with them.</summary>
        IEnumerator Grist(float seconds)
        {
            float way = Random.value < 0.5f ? 1f : -1f, a = (PlayerReady ? G.Player.Angle : 0f) + Mathf.PI / 3f, due = 0f;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.6f);
            yield return Wait(0.5f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                a += way * (raging ? 1.15f : 0.9f) * Time.deltaTime;
                due -= Time.deltaTime;
                if (due <= 0f)
                {
                    due = 0.13f;
                    for (int k = 0; k < 3; k++) G.Shots.FireEnemy(Mouth + (Vector3)Forge.Polar(a + k * Tunnel.TwoPi / 3f, 1.6f, -4f), a + k * Tunnel.TwoPi / 3f, 13f, 1f);
                }
                yield return null;
            }
        }

        /// <summary>It draws back in line with you, drives the drill through that side of the ring and drags it along.</summary>
        IEnumerator Bore()
        {
            float way = Random.value < 0.5f ? 1f : -1f, from = (PlayerReady ? G.Player.Angle : 0f) - way * 0.15f;
            gapeTo = AnyPartAlive ? 0f : 1f;
            AudioHub.I.Play(Sfx.Warning, 0.6f, 0.8f);
            const float hold = 1.7f;
            bore = LimbFall.Create(G.HazardRoot, 1.35f, hold, 6.4f, 13f, 2.6f, t => from + way * 1.15f * Tunnel.EaseInOut(t / hold));
            G.AddHazard(bore);
            while (!bore.Over) yield return null;
            Juice.I.Shake(0.2f);
            yield return Wait(1.1f);
        }

        /// <summary>Everything opens for air, and it heaves up what it has swallowed: rings of it, each with two ways through. Its throat is bare.</summary>
        IEnumerator Breath(int heaves)
        {
            gapeTo = 1f;
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.35f);
            yield return Wait(0.7f);
            float a = PlayerReady ? G.Player.Angle : 0f, way = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < heaves; i++, a += way * 0.85f)
            {
                skull.Kick(new Vector3(0f, 0f, -3f), new Vector3(24f, 0f, 0f));
                G.AddHazard(Shockwave.Create(G.HazardRoot, CurrentZ - 3f, 0.65f, 0.85f, new[] { a, a + Mathf.PI }, 0.44f, venom));
                yield return Wait(1.35f);
            }
            yield return Wait(0.8f);
            if (AnyPartAlive) gapeTo = 0f;
        }

        // ---------------------------------------------------------------- the end

        /// <summary>The drill runs down, its plates fall open one by one and the whole head sinks.</summary>
        void SlackenBore(float dt)
        {
            if (bore != null && !bore.Dead) bore.LetGo();
            turnRate = Mathf.MoveTowards(turnRate, 0f, dt * 260f);
            crown.Rotate(0f, 0f, turnRate * dt, Space.Self);
            for (int i = 0; i < Plates; i++)
                if (!leaves[i].Limp && !missing[i] && dying > 0.25f + i * 0.13f) { leaves[i].Droop = Wide + 8f * Mathf.Sin(i * 2.3f); leaves[i].Limp = true; }
            CurrentZ = Mathf.MoveTowards(CurrentZ, Z, dt * 9f);
            off = Vector2.SmoothDamp(off, Vector2.zero, ref offSpeed, 0.6f, 40f, Mathf.Max(dt, 0.0001f));
            skull.Lean = new Vector3(12f * dying, 0f, -12f * dying);
            skull.Shift = new Vector3(0f, -0.6f * dying, 0.8f * dying);
            if (dying > 0.5f) body.Limp = true;
        }
    }
}
