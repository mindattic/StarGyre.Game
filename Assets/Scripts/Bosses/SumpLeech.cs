using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 74, THE SUMPS: a reclaiming ship that never stopped (RSG-T138). A stock twin-hulled tanker stands bow up in the pool, and from its bow
    /// a ringed suction trunk reaches up to a cutter head: nine rasping plates on hinges round an intake. Halfway along the trunk hangs its
    /// pressure sac, which swells through its cage every time it pumps. It pumps coolant over the ring round you before it does anything
    /// else, and then brings its sluices down on all of the ring but two slices, so that you have to stop on one of them while you slide.
    /// </summary>
    public sealed class SumpLeech : KitBoss
    {
        static readonly Color Coolant = new Color(0.62f, 1f, 0.26f);
        const int Rings = 15, SacAt = 8, Plates = 9;
        const float Slice = Mathf.PI / 4f;

        readonly Transform[] ring = new Transform[Rings], ribs = new Transform[6];
        readonly Skeleton.Hinge[] plates = new Skeleton.Hinge[Plates];
        Transform hull, head, cutter, mouth, sac, skin;
        Material pale, plate, steel, iron;
        MeshRenderer throat;
        Piece snout;
        Skeleton.Spring3 headAt, bendAt;
        Skeleton.Spring swell;
        Vector3 cell;
        float lean = 1f, pump, pumpFor, gape, sink, rasp, bite;
        bool dying, burst, placed;

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.45f;
        protected override bool HullTurns => false;
        /// <summary>What there is to hit is the sac, and that goes where the trunk carries it.</summary>
        protected override Vector3 BodyPos => placed ? cell : base.BodyPos;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe("sump leech " + key, sides, line);
        }

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            pale = Skins.Of(Surface.Hide, new Color(0.4f, 0.4f, 0.31f), 1.6f, 0.07f);
            plate = Skins.Of(Surface.Plate, new Color(0.36f, 0.36f, 0.28f), 2f, 0.07f);
            steel = Skins.Of(Surface.Plate, new Color(0.46f, 0.47f, 0.43f), 1.6f, 0.07f);
            iron = Skins.Of(Surface.Plate, new Color(0.1f, 0.1f, 0.08f), 1.8f, 0.05f);
            foreach (Material m in new[] { pale, plate, iron }) m.SetFloat("_Gloss", 0.8f);       // it is wet all over
            Body.Radius = 1.45f;
            BodyOut = 0.5f;
            BuildHull();
            Transform shop = NewNode("Pattern"), one = Joint(shop, "Ring", default);
            BuildRing(one);
            for (int i = 0; i < Rings; i++)
            {
                ring[i] = Smith.Node(NewNode("Trunk " + i), "Ring");
                Instantiate(one, ring[i], false);
            }
            shop.gameObject.SetActive(false);
            BuildSac();
            BuildHead();
            snout = AddPiece("Head", 0f, 0f, 1.5f);
            Ride(snout, head);
        }

        void BuildHull()
        {
            hull = NewNode("Tanker");
            if (Kitbash.Real && Fleet.Make(hull, "VoidWhale", 3, Livery.Grey, 13f, 0.35f) is Transform stock) stock.localPosition = P(0f, 0f, -6.2f);
            else
            {
                for (int s = -1; s <= 1; s += 2) Bit(hull, "Tank", Foundry.Hull("sump tank", Rib(-12f, 3f, 2f, 0.7f), Rib(-10f, 4.6f, 3f, 1f), Rib(-1.5f, 4.6f, 3f, 1f), Rib(0f, 3f, 1.8f, 0.6f)), plate, P(s * 3.6f, 0f, 0f), P(0f, 0f, s * -18f));
                Bit(hull, "Bridge", Foundry.Hull("sump bridge", Rib(-11f, 2.6f, 2.4f, 0.5f), Rib(-4f, 2.6f, 2.8f, 0.6f), Rib(-3f, 1.6f, 1.6f, 0.4f)), iron, P(0f, 0.8f, 0f));
            }
            Transform w = Joint(hull, "Trunk seat", default);
            Bit(w, "Collar", Turned("collar", 20, -4.6f, 0f, -4.6f, 1.2f, -3.4f, 1.7f, -1.4f, 1.8f, -1.2f, 2.1f, -0.7f, 2.1f, -0.5f, 1.7f, 0.3f, 1.35f, 0.3f, 0f), iron);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                Bit(w, "Clamp", Foundry.Hull("sump clamp", Rib(-1.6f, 0.5f, 0.5f, 0.12f), Rib(0f, 0.6f, 0.7f, 0.14f), Rib(0.4f, 0.3f, 0.4f, 0.08f)), k % 2 == 0 ? steel : plate, P(Mathf.Cos(a) * 1.95f, Mathf.Sin(a) * 1.95f, -0.7f), P(0f, 0f, k * 45f - 90f));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(w, "Feed", Foundry.Rod("sump feed" + s, 10, 0.5f, 0.42f, P(s * 4.4f, 0.9f, -7f), P(s * 4f, 1.9f, -4f), P(s * 2.6f, 1.8f, -2f), P(s * 1.3f, 0.8f, -1.2f)), pale);
                Of("Bridge_Truss", steel).Fill(0.6f, 5f, 0.6f).Put(w, P(s * 2.6f, -0.6f, -2.4f), P(90f, s * 24f, 0f));
            }
            Kitbash.Join(w);
        }

        /// <summary>One ring of the trunk, along z: a lapped cuff of hide between two steel hoops, with a hose clipped down either side.</summary>
        void BuildRing(Transform t)
        {
            Bit(t, "Cuff", Turned("cuff", 18, -0.72f, 0f, -0.72f, 0.66f, -0.5f, 0.86f, -0.1f, 1f, 0.3f, 0.92f, 0.55f, 0.72f, 0.72f, 0.66f, 0.72f, 0f), pale);
            Bit(t, "Hoop", Turned("hoop", 18, -0.17f, 0.9f, -0.13f, 1.08f, 0.05f, 1.08f, 0.09f, 0.9f), steel);
            for (int k = 0; k < 3; k++)
            {
                float a = 90f + k * 120f;
                Vector3 off = Quaternion.Euler(0f, 0f, a) * Vector3.right;
                Of("Bridge_TurretLock", iron).Fill(0.34f, 0.24f, 0.4f).Put(t, off * 1.06f, P(0f, 0f, a - 90f));
                Bit(t, "Hose", Foundry.Rod("sump hose", 6, 0.09f, 0.09f, P(1.02f, 0f, -0.75f), P(1.18f, 0f, 0f), P(1.02f, 0f, 0.75f)), iron, default, P(0f, 0f, a + 60f));
            }
            Kitbash.Join(t);
        }

        /// <summary>The sac: lobes of pressed coolant round the trunk, a wet skin over them, and six sprung ribs it pushes out as it fills.</summary>
        void BuildSac()
        {
            sac = NewNode("Sac");
            Heart("Pressure sac", 220, Coolant, 0.3f);
            Ride(Core, sac);
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI / 3f;
                Lamp(Core.T, Turned("lobe", 10, -0.95f, 0f, -0.75f, 0.3f, -0.2f, 0.46f, 0.35f, 0.42f, 0.8f, 0.2f, 0.92f, 0f), P(Mathf.Cos(a) * 0.72f, Mathf.Sin(a) * 0.72f, 0f));
            }
            Mesh over = Instantiate(Turned("skin", 22, -1.5f, 0.7f, -1.2f, 1.05f, -0.6f, 1.34f, 0f, 1.42f, 0.6f, 1.34f, 1.2f, 1.05f, 1.5f, 0.7f));
            over.name = "sac skin";
            var uv = new Vector2[over.vertexCount];
            var hue = new Color[over.vertexCount];
            for (int i = 0; i < uv.Length; i++) { uv[i] = new Vector2(0.5f, 0.5f); hue[i] = Color.white * 0.3f; }
            over.uv = uv; over.colors = hue;
            skin = Signals.Light(sac, "Skin", over).transform;
            for (int k = 0; k < ribs.Length; k++)
            {
                Transform t = ribs[k] = Joint(sac, "Rib", default, P(0f, 0f, k * 60f + 30f));
                Bit(t, "Bow", Foundry.Rod("sump rib", 6, 0.1f, 0.1f, P(0f, 0.8f, -1.6f), P(0f, 1.3f, -1f), P(0f, 1.56f, 0f), P(0f, 1.3f, 1f), P(0f, 0.8f, 1.6f)), k % 2 == 0 ? steel : iron);
                Of("Bridge_TurretLock", plate).Fill(0.34f, 0.24f, 0.5f).Put(t, P(0f, 1.62f, 0f));
                Kitbash.Join(t);
            }
        }

        /// <summary>The cutter head, facing +z: a drum, a turning ring of teeth, and nine plates hinged round the intake that open and rasp shut.</summary>
        void BuildHead()
        {
            head = NewNode("Head");
            Transform d = Joint(head, "Drum", default);
            Bit(d, "Drum", Turned("drum", 20, -1.5f, 0f, -1.5f, 0.75f, -1f, 1.1f, 0.1f, 1.3f, 0.5f, 1.36f, 0.72f, 1.2f, 0.72f, 0.72f, -0.4f, 0.6f, -0.4f, 0f), iron);
            Bit(d, "Band", Turned("drum band", 20, -0.5f, 1.15f, -0.42f, 1.36f, -0.06f, 1.42f, 0.02f, 1.25f), steel);
            for (int k = 0; k < 3; k++)
            {
                float a = 30f + k * 120f;
                Quaternion q = Quaternion.Euler(0f, 0f, a);
                Of("VoidWhale_Parts_Buffer", plate).Fill(0.8f, 0.6f, 1.6f).Put(d, q * P(0f, 1.36f, -0.5f), P(0f, 0f, a));
                Bit(d, "Ram", Turned("head ram", 8, 0f, 0f, 0f, 0.12f, 0.9f, 0.12f, 0.9f, 0.07f, 1.5f, 0.07f, 1.5f, 0f), steel, q * P(0.5f, 1.3f, -0.9f), P(0f, 0f, a));
            }
            Kitbash.Join(d);
            throat = Bit(head, "Throat", Turned("throat", 14, -0.3f, 0f, -0.3f, 0.6f, -0.24f, 0.6f, -0.24f, 0f), Look.Glow(Coolant, 0.5f)).GetComponent<MeshRenderer>();
            cutter = Joint(head, "Cutter", P(0f, 0f, 0.5f));
            Bit(cutter, "Race", Turned("race", 20, -0.12f, 0.7f, -0.12f, 1.16f, 0.12f, 1.16f, 0.2f, 1f, 0.2f, 0.7f), steel);
            for (int k = 0; k < 14; k++) Bit(cutter, "Tooth", Foundry.Hull("sump tooth", Rib(0f, 0.2f, 0.34f, 0.04f), Rib(0.5f, 0.05f, 0.1f, 0.01f, -0.16f)), plate, Quaternion.Euler(0f, 0f, k * 360f / 14f) * P(0f, 0.86f, 0.12f), P(0f, 0f, k * 360f / 14f));
            Kitbash.Join(cutter);
            for (int k = 0; k < Plates; k++)
            {
                Transform arm = Joint(head, "Socket", default, P(0f, 0f, k * 40f)), t = Joint(arm, "Plate", P(0f, 1.28f, 0.62f));
                Bit(t, "Blade", Foundry.Hull("sump blade", Rib(-0.1f, 0.76f, 0.3f, 0.08f), Rib(0.4f, 0.86f, 0.24f, 0.07f, -0.05f), Rib(1.1f, 0.6f, 0.16f, 0.05f, -0.32f), Rib(1.62f, 0.08f, 0.06f, 0.02f, -0.72f)), k % 3 == 0 ? steel : plate);
                for (int j = 0; j < 4; j++) Bit(t, "Rasp", Foundry.Hull("sump rasp", Rib(0f, 0.5f - 0.1f * j, 0.12f, 0.03f), Rib(0.16f, 0.4f - 0.08f * j, 0.03f, 0.01f, -0.12f)), iron, P(0f, -0.16f - 0.13f * j, 0.2f + 0.3f * j));
                Bit(t, "Pin", Turned("plate pin", 7, -0.4f, 0f, -0.4f, 0.09f, 0.4f, 0.09f, 0.4f, 0f), steel, default, P(0f, 90f, 0f));
                Kitbash.Join(t);
                plates[k] = Bones.Bend(t, Vector3.left, -6f, 62f, 3f - 0.1f * (k % 3), 0.75f);
            }
            mouth = Joint(head, "Mouth", P(0f, 0f, 1.4f));
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            float z = CurrentZ;
            pumpFor -= dt;
            pump = Mathf.MoveTowards(pump, pumpFor > 0f ? 1f : 0f, dt / 0.45f);
            // It fills in strokes, and slackens between them.
            float stroke = pump * (0.72f + 0.28f * Mathf.Sin(FightTime * 7.5f));
            swell.Tick(burst ? -0.45f : stroke, 2.6f, 0.45f, dt);
            CoreOpen = !dying && State == St.Fight && pumpFor > 0f && pump > 0.3f;
            sink = dying && burst ? sink + dt : 0f;
            Vector3 down = P(0f, -5.4f * sink * sink, 1.5f * sink);

            Vector3 want = P(-lean * 2.7f + 0.35f * Mathf.Sin(FightTime * 0.7f), 1.7f + 0.3f * Mathf.Sin(FightTime * 0.9f + 1f), z - 3.6f);
            want += P(0f, 0.5f, 2.4f) * bite;          // it draws back before it spits
            if (dying) want += P(0f, -1.4f, 1f);
            Vector3 bend = P(lean * 5.6f, -2.8f, z + 3f);
            if (!placed) { headAt.Set(want); bendAt.Set(bend); }
            headAt.Tick(want, 1.5f, 0.78f, dt);
            bendAt.Tick(bend, 0.8f, 0.85f, dt);
            Vector3 root = P(0f, -9.2f, z + 9f) + down;
            hull.SetPositionAndRotation(root, Quaternion.LookRotation(P(lean * 0.14f, 0.86f, -0.5f), P(0f, 0.5f, 0.86f)) * Quaternion.Euler(1.2f * Mathf.Sin(FightTime * 0.6f), 0f, 2f * Mathf.Sin(FightTime * 0.45f)));

            Vector3 mark = PlayerReady && !dying ? G.Player.Position : headAt.At + P(0f, dying ? -4f : 0f, -10f);
            Vector3 at = headAt.At + down, look = mark - at;
            Quaternion face = Quaternion.LookRotation(look, Vector3.up);
            head.SetPositionAndRotation(at, placed ? Quaternion.Slerp(head.rotation, face, 1f - Mathf.Exp(-dt * 6f)) : face);
            Lay(root + hull.forward * 0.4f, hull.forward * 5.5f, bendAt.At + down, at - head.forward * 1.5f, -head.forward * 4f);
            placed = true;
            cell = sac.position;

            bite = Mathf.MoveTowards(bite, 0f, dt / 0.35f);
            gape = Mathf.MoveTowards(gape, rasp > 0f ? 1f : 0f, dt / 0.3f);
            rasp -= dt;
            for (int k = 0; k < Plates; k++) plates[k].Aim = dying ? 40f : Mathf.Lerp(10f + 5f * Mathf.Sin(FightTime * 2.2f - k * 0.7f), 56f, gape);
            cutter.Rotate(0f, 0f, (dying ? 20f : 90f + 420f * gape) * dt, Space.Self);
            Color glow = Coolant * (dying ? 0.05f : 0.3f + 1.4f * gape);
            Signals.Tint(throat, glow);
            float s = swell.At;
            sac.localScale = Vector3.one * (1f + 0.3f * s);
            Signals.Tint(skin.GetComponent<MeshRenderer>(), Coolant * Mathf.Max(0f, burst ? 0f : 0.25f + 0.85f * s));
            skin.localScale = Vector3.one * (1f + 0.07f * s);
            foreach (Transform r in ribs) r.localScale = P(1f, 1f + 0.12f * s, 1f);
            snout.Solid = !dying;
        }

        /// <summary>The trunk runs in one easy curve from the tanker's bow, out to the side by way of the sac, and back to the head. A swallow runs down it while it pumps.</summary>
        void Lay(Vector3 a, Vector3 leave, Vector3 via, Vector3 b, Vector3 arrive)
        {
            // Two arcs that meet at the sac going the same way.
            Vector3 through = (b - a) * 0.42f + P(0f, 2f, 0f);
            float split = (SacAt + 0.5f) / Rings;
            Vector3 On(float u)
            {
                bool low = u < split;
                float t = low ? u / split : (u - split) / (1f - split), i = 1f - t;
                Vector3 p0 = low ? a : via, p1 = low ? a + leave : via + through * 0.5f, p2 = low ? via - through * 0.5f : b + arrive, p3 = low ? via : b;
                return p0 * (i * i * i) + p1 * (3f * i * i * t) + p2 * (3f * i * t * t) + p3 * (t * t * t);
            }
            for (int k = 0; k < Rings; k++)
            {
                float u = (k + 0.5f) / Rings;
                Vector3 p = On(u), along = On(Mathf.Min(1f, u + 0.03f)) - On(Mathf.Max(0f, u - 0.03f)), step = On((k + 1f) / Rings) - On(k / (float)Rings);
                float wave = Mathf.Max(0f, Mathf.Sin(FightTime * 7.5f + k * 0.8f)), wide = Mathf.Lerp(1.12f, 0.8f, u) * (1f + 0.13f * pump * wave * wave);
                Quaternion q = Quaternion.LookRotation(along, Vector3.back);
                ring[k].SetPositionAndRotation(p, q);
                ring[k].localScale = P(wide, wide, Mathf.Clamp(step.magnitude / 1.22f, 0.7f, 1.9f));
                if (k == SacAt) { sac.SetPositionAndRotation(p, q); ring[k].localScale = P(0.7f, 0.7f, 1.6f); }
            }
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>It fills its sac, spits, and the ring is running with coolant all round where you are.</summary>
        IEnumerator Flood(float half, float seconds)
        {
            Warn();
            pumpFor = seconds;
            yield return Wait(0.6f);
            rasp = 1f; bite = 1f;
            yield return Wait(0.35f);
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.6f);
            Slick.On(G).Lay(PlayerReady ? G.Player.Angle : 0f, half, seconds + 1.5f, mouth.position);
            yield return Wait(0.55f);
        }

        /// <summary>Its sluices, down on every slice but two, and you are never on one of those: go early, and let the slide carry you.</summary>
        IEnumerator Sluices(float warn, int first, int second)
        {
            float from = PlayerReady ? G.Player.Angle : 0f;
            rasp = warn + 0.4f;
            Hazard last = null;
            for (int k = 0; k < 8; k++)
                if (k != first && k != second) last = Column(Tunnel.Wrap(from + k * Slice), Slice * 0.5f, Coolant, warn, 0.45f);
            yield return Until(last);
        }

        protected override IEnumerator Round()
        {
            lean = -lean;
            yield return Wait(0.9f);
            rasp = 1.3f; bite = 1f;
            yield return SpiralStream(Halved ? 14 : 10, 0.42f, 0.11f, 16.5f, () => mouth.position);
            yield return Wait(0.8f);
            yield return Flood(1.5f, 4.4f);
            yield return Sluices(1.35f, 2, 5);
            yield return Wait(0.7f);
            yield return Flood(Mathf.PI, 5f);
            // It draws the whole ring round toward its intake, and one sluice stands in the way of that.
            float way = Random.value < 0.5f ? 1f : -1f;
            if (Halved)
            {
                yield return Sluices(1.3f, 1, 6);
                yield return Wait(0.25f);
                yield return Sluices(1.2f, 2, 5);
            }
            else
            {
                rasp = 2.4f;
                Drag(way * 1.5f, 2.4f, Coolant);
                Column(Tunnel.Wrap((PlayerReady ? G.Player.Angle : 0f) + way * 1.5f), 0.5f, Coolant, 1f, 1.5f);
                yield return Wait(2.7f);
            }
            yield return Wait(0.8f);
        }

        /// <summary>Half gone, it floods the whole ring and brings the sluices down three times over, two other slices each time.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.6f);
            yield return Flood(Mathf.PI, 7f);
            yield return Sluices(1.35f, 2, 6);
            yield return Wait(0.3f);
            yield return Sluices(1.25f, 1, 5);
            yield return Wait(0.3f);
            yield return Sluices(1.25f, 3, 6);
        }

        protected override void OnHalved()
        {
            Bones.Shed(ribs[0], P(lean * 3f, 3f, -4f));
            Bones.Shed(ribs[3], P(lean * 2f, -3f, -4f));
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.7f);
            Bones.Jolt(1f);
        }

        /// <summary>The sac goes, everything in it goes back into the pool, and the ship slides under after it.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            pumpFor = 0f;
            yield return Wait(0.35f);
            burst = true;
            Core.T.gameObject.SetActive(false);
            Effects.I.Burst(sac.position, Coolant, 3.4f, 30, false);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.6f);
            Juice.I.Shake(0.5f);
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                if (Random.value < Time.deltaTime * 22f) Effects.I.Sparks(sac.position + Random.insideUnitSphere, Coolant, 4);
                if (Random.value < Time.deltaTime * 6f) Effects.I.Burst(new Vector3(Random.Range(-6f, 6f), -13f, Z + Random.Range(2f, 10f)), Coolant * 0.6f, 1.6f, 8, false);
                yield return null;
            }
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.4f);
            HideAll();
        }
    }

    /// <summary>
    /// Coolant on the ring (RSG-T138). It hurts nobody. On it the ship gets away as quickly as ever, but does not stop: let go and it slides on,
    /// a little less every moment. One of these holds every patch there is, so that a slide carries from one on to the next.
    /// </summary>
    public sealed class Slick : Hazard
    {
        const float Grip = 6.2f;        // how fast a slide dies away, by the second
        const float Fly = 0.45f;
        sealed class Patch { public float Angle, Half, Left, Age; public Vector3 From; public MeshRenderer Film, Shine; public readonly Transform[] Gouts = new Transform[7]; }
        static readonly Color Coolant = new Color(0.62f, 1f, 0.26f);
        static Slick live;
        readonly List<Patch> patches = new List<Patch>();
        Hazard keeper;
        float last = float.NaN, slide, pushed;

        /// <summary>The one there is, or a new one. Call it from a step or a boss, not from another hazard's Tick.</summary>
        public static Slick On(Game g, Hazard keeper = null)
        {
            if (live == null || live.Dead)
            {
                var go = new GameObject("Slick");
                go.transform.SetParent(g.HazardRoot, false);
                live = go.AddComponent<Slick>();
                g.AddHazard(live);
            }
            if (keeper != null) live.keeper = keeper;
            return live;
        }

        /// <summary>Wet the ring this far to either side of an angle. It flies there from wherever it is thrown.</summary>
        public void Lay(float angle, float half, float seconds, Vector3 from)
        {
            var p = new Patch { Angle = angle, Half = Mathf.Min(half, Mathf.PI), Left = seconds, From = from };
            Mesh film = Film(p.Half, angle * 7f);
            p.Film = Signals.Light(transform, "Film", film);
            p.Shine = Signals.Light(transform, "Shine", film);
            foreach (MeshRenderer r in new[] { p.Film, p.Shine })
            {
                r.transform.localPosition = Vector3.forward * 0.35f;
                r.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
                r.enabled = false;
            }
            for (int i = 0; i < p.Gouts.Length; i++) p.Gouts[i] = Blaze.Shot(transform, "Gout", Coolant, 0.5f, 3f);
            patches.Add(p);
        }

        /// <summary>A film along the ring: thick in the middle, uneven at its edges, running out thin at both ends.</summary>
        static Mesh Film(float half, float seed)
        {
            int n = Mathf.Max(6, Mathf.CeilToInt(half * 24f));
            var v = new Vector3[(n + 1) * 5]; var c = new Color[v.Length]; var uv = new Vector2[v.Length]; var t = new int[n * 24];
            float[] bright = { 0f, 0.5f, 0.22f, 0.62f, 0f };
            bool whole = half > Mathf.PI - 0.01f;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, a = Mathf.Lerp(-half, half, u), ends = whole ? 1f : Mathf.Clamp01(Mathf.Min(u, 1f - u) * half * 5f), at = seed + (whole ? Mathf.Cos(a) * 3f : a * 5f), by = whole ? Mathf.Sin(a) * 3f : 0f;
                float inner = 0.085f + 0.06f * Mathf.PerlinNoise(at + 20f, by + 3f), outer = 0.085f + 0.06f * Mathf.PerlinNoise(at + 50f, by + 9f);
                float[] r = { 1f - inner, 1f - inner * 0.7f, 1f, 1f + outer * 0.7f, 1f + outer };
                for (int k = 0; k < 5; k++)
                {
                    int m = i * 5 + k;
                    v[m] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (r[k] * Tunnel.RingRadius);
                    c[m] = Color.white * (bright[k] * ends); uv[m] = new Vector2(0.5f, 0.5f);
                    if (i == n || k == 4) continue;
                    int q = (i * 4 + k) * 6;
                    t[q] = m; t[q + 1] = m + 5; t[q + 2] = m + 1; t[q + 3] = m + 1; t[q + 4] = m + 5; t[q + 5] = m + 6;
                }
            }
            var mesh = new Mesh { name = "slick film", vertices = v, colors = c, uv = uv, triangles = t };
            mesh.RecalculateBounds();
            return mesh;
        }

        public override void Tick(float dt, Game game)
        {
            for (int i = patches.Count - 1; i >= 0; i--)
            {
                Patch p = patches[i];
                p.Age += dt;
                Draw(p, dt);
                if (p.Age < p.Left + Fly) continue;
                Destroy(p.Film.GetComponent<MeshFilter>().sharedMesh);
                Destroy(p.Film.gameObject); Destroy(p.Shine.gameObject);
                foreach (Transform g in p.Gouts) Destroy(g.gameObject);
                patches.RemoveAt(i);
            }
            Slide(dt, game.Player);
            if (patches.Count == 0 && (keeper == null || keeper.Dead)) Remove();
        }

        /// <summary>What the pilot did is how far the ship has gone since last time, less what this pushed it. When that falls short of the slide, the slide makes it up.</summary>
        void Slide(float dt, PlayerShip ship)
        {
            if (dt <= 0f) return;
            if (!ship.Alive || ship.Rolling) { last = float.NaN; slide = 0f; pushed = 0f; return; }
            float flown = float.IsNaN(last) ? 0f : Tunnel.Delta(last, ship.Angle);
            last = ship.Angle;
            if (Mathf.Abs(flown) > 0.5f) flown = 0f;        // carried, not flown
            float own = flown / dt;
            if (!Wet(ship.Angle)) { slide = own; return; }
            slide = own * slide >= 0f && Mathf.Abs(own) >= Mathf.Abs(slide) ? own : Mathf.Lerp(own, slide, Mathf.Exp(-dt * Grip));
            pushed = Mathf.Clamp((slide - own) * dt, -0.12f, 0.12f);
            if (Mathf.Abs(pushed) < 1e-5f) return;
            ship.Drift(pushed, 1f);
            last = ship.Angle;
            if (Random.value < dt * 30f * Mathf.Abs(slide)) Effects.I.Sparks(ship.Position, Coolant, 1);
        }

        public bool Wet(float angle)
        {
            foreach (Patch p in patches) if (p.Age > Fly && p.Age < p.Left && Mathf.Abs(Tunnel.Delta(p.Angle, angle)) <= p.Half) return true;
            return false;
        }

        void Draw(Patch p, float dt)
        {
            for (int i = 0; i < p.Gouts.Length; i++)
            {
                float late = i * 0.02f, u = Mathf.Clamp01((p.Age - late) / (Fly - 0.12f));
                bool on = u < 1f && p.Age > late;
                p.Gouts[i].gameObject.SetActive(on);
                if (!on) continue;
                float a = p.Angle + Mathf.Min(p.Half, 1.6f) * (i / (p.Gouts.Length - 1f) * 2f - 1f) * 0.8f;
                Vector3 to = Tunnel.Ring(a), at = Vector3.Lerp(p.From, to, u) + Vector3.up * (2.2f * u * (1f - u) * 4f * 0.5f);
                p.Gouts[i].SetPositionAndRotation(at, Quaternion.LookRotation(to - p.From + Vector3.up * (4.4f * (1f - 2f * u))));
                if (u > 0.94f) Effects.I.Sparks(to, Coolant, 2);
            }
            float seen = Mathf.Clamp01((p.Age - Fly + 0.1f) / 0.25f) * Mathf.Clamp01((p.Left - p.Age) / 0.5f + 0.02f);
            p.Film.enabled = p.Shine.enabled = seen > 0.01f && p.Age < p.Left;
            Signals.Tint(p.Film, Coolant * (0.42f * seen));
            Signals.Tint(p.Shine, Color.white * (0.12f * seen * (0.6f + 0.4f * Mathf.Sin(p.Age * 5f))));
            p.Shine.transform.localRotation = Quaternion.Euler(0f, 0f, p.Angle * Mathf.Rad2Deg + 1.6f * Mathf.Sin(p.Age * 1.3f));
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }
}
