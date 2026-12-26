using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of stages 36, 37, 39 and 40, the second half of act 4 (RSG-T131, RSG-T170, rebuilt in RSG-T202), built on the kit.

    /// <summary>Shapes and surfaces the bosses and stages of this half act share.</summary>
    static class Smith
    {
        public static Transform Node(Transform on, string name, Vector3 at = default)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            return t;
        }

        // A boss of parts is put together with these: a rib of a hull, a mesh on a node, a kit part in one of its own coats.
        public static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        public static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        public static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);

        public static Material Plate(Color c, float tile = 2.6f, Color? light = null) => Skins.Of(Surface.Plate, c, tile, 0.05f, light);
        public static Material Hide(Color c, float tile = 2.2f) => Skins.Of(Surface.Hide, c, tile, 0.06f);

        static readonly Dictionary<string, Material> lifted = new Dictionary<string, Material>();
        /// <summary>A whole ship of the fleet, its paint lifted light times so that it stands out of a dark tunnel. False without the pack.</summary>
        public static bool Ship(Transform on, string family, int pick, Livery livery, float length, float glow, float light)
        {
            Transform made = Fleet.Make(on, family, pick, livery, length, glow);
            if (made == null) return false;
            foreach (MeshRenderer r in made.GetComponentsInChildren<MeshRenderer>())
            {
                string key = r.sharedMaterial.name + light;
                if (!lifted.TryGetValue(key, out Material m) || m == null)
                {
                    m = new Material(r.sharedMaterial) { name = key };
                    Color c = m.GetColor("_BaseColor") * light;
                    c.a = 1f;
                    m.SetColor("_BaseColor", c);
                    lifted[key] = m;
                }
                r.sharedMaterial = m;
            }
            return true;
        }

        /// <summary>A six-sided length of armour from a to b, ridged toward the camera; w is half its width and d half its depth at each end.</summary>
        public static Sculpt Wedge(this Sculpt s, Vector3 a, Vector3 b, float wa, float wb, float da, float db)
        {
            Vector3 side = Vector3.Cross((b - a).normalized, Vector3.forward).normalized;
            Vector3[] Ring(Vector3 c, float w, float d) => new[]
            {
                c + side * w, c + side * w * 0.45f + Vector3.back * d, c - side * w * 0.45f + Vector3.back * d,
                c - side * w, c - side * w * 0.45f + Vector3.forward * d * 0.7f, c + side * w * 0.45f + Vector3.forward * d * 0.7f
            };
            return Forms.Loft(s, new[] { Ring(a, wa, da), Ring(b, wb, db) });
        }

        /// <summary>A curved point: from root, leaning over toward bend, to nothing.</summary>
        public static Sculpt Thorn(this Sculpt s, Vector3 root, Vector3 along, Vector3 bend, float thick)
            => s.Tube(new[] { root, root + along * 0.45f + bend * 0.12f, root + along * 0.8f + bend * 0.5f, root + along + bend }, new[] { thick, thick * 0.78f, thick * 0.42f, 0f }, 5);

        /// <summary>A skin you can see into: it adds its light, most of it along its outline. The mesh is a surface of turning
        /// about y, rings of (radius, height), squashed along z.</summary>
        public static Mesh Membrane(Vector2[] line, int sides, float squash, int lobes, float lobe)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < line.Length; i++)
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * Tunnel.TwoPi / sides, down = (float)i / (line.Length - 1), r = line[i].x * (1f + lobe * down * Mathf.Sin(a * lobes));
                    v.Add(new Vector3(Mathf.Cos(a) * r, line[i].y, Mathf.Sin(a) * r * squash));
                    Vector2 on = line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)];
                    var n = new Vector3(-on.y * Mathf.Cos(a), on.x, -on.y * Mathf.Sin(a) / squash).normalized;
                    float rim = Mathf.Pow(1f - Mathf.Abs(n.z), 1.7f), fold = 0.75f + 0.25f * Mathf.Sin(a * lobes);
                    c.Add(Color.white * ((0.26f + 0.74f * rim) * fold));
                    u.Add(new Vector2(0.5f, 0.5f));
                }
            for (int i = 0; i + 1 < line.Length; i++)
                for (int k = 0; k < sides; k++)
                {
                    int p = i * (sides + 1) + k, q = p + sides + 1;
                    t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 });
                }
            var m = new Mesh { name = "membrane" };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>On something dressed with meshes made for it alone: they go when it does.</summary>
    sealed class OwnMeshes : MonoBehaviour { void OnDestroy() => MeshKit.ReleaseOwned(gameObject); }

    /// <summary>
    /// Stage 36: an alien sonic warship seen from above her bow. She is forked from the bridge forward into two long prongs of lapped armour
    /// that flex and close like a tuning fork, with a red core clawed between their roots. Each note draws the prongs apart and
    /// claps them to, and the whole ring shakes but for four still places. Halved, her notes slide while they sound.
    /// </summary>
    public sealed partial class Resonator : KitBoss
    {
        static readonly Color Ice = new Color(0.3f, 0.85f, 1f), Red = new Color(1f, 0.1f, 0.06f), White = new Color(1f, 0.72f, 0.55f);
        static readonly Vector3[] Nozzles = { new Vector3(0f, -0.15f, -10f), new Vector3(3.4f, -1.35f, -7.2f), new Vector3(-3.4f, -1.35f, -7.2f) };
        const int Links = 10;
        const float Long = 0.86f, Climb = 50f;      // how steeply she stands on her tail to show you the fork, degrees
        readonly Transform[] prongs = new Transform[2], burns = new Transform[3], arcs = new Transform[9], muzzles = new Transform[2];
        readonly Transform[,] links = new Transform[2, Links];
        readonly Skeleton.Chain[] fork = new Skeleton.Chain[2];
        readonly Skeleton.Hinge[] claws = new Skeleton.Hinge[4], vanes = new Skeleton.Hinge[4];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        readonly Skeleton.Beat note = new Skeleton.Beat(0.86f, 0.12f, 0.75f, 0.6f);
        readonly List<MeshRenderer> veins = new List<MeshRenderer>();
        Skeleton.Float frame;
        Timed core;
        Transform ship, halo, backlight;
        Material steel, dark, bone;
        float ring, turn, turnTo;       // how hard the prongs are shaking; which way she leans
        int fired;

        protected override float Uptime => 0.46f;

        protected override void Build()
        {
            Body.Radius = R * 0.7f;
            steel = Smith.Plate(new Color(0.36f, 0.4f, 0.5f), 3f);
            dark = Smith.Plate(new Color(0.17f, 0.17f, 0.25f), 2.6f);
            bone = Smith.Plate(new Color(0.46f, 0.47f, 0.52f), 2f);
            backlight = Around.Backlight(Hull, new Color(0.3f, 0.55f, 1f), 0.6f, R * 3.8f);
            ship = Smith.Node(Hull, "Warship", new Vector3(0f, -0.9f, 0.9f));
            ship.localScale = Vector3.one * 1.3f;
            // Her nose is this node's +z and her deck its +y: nose up and at you, deck to the camera.
            Vector3 nose = Quaternion.Euler(Climb, 0f, 0f) * Vector3.back;
            ship.localRotation = Quaternion.LookRotation(nose, Vector3.Cross(nose, Vector3.right));
            BuildShip();
            BuildYoke();
            for (int s = 0; s < 2; s++) { BuildProng(s); BuildGun(s); }
            for (int i = 0; i < 4; i++) BuildVane(i);
            for (int i = 0; i < arcs.Length; i++) arcs[i] = Blaze.Beam(transform, "Arc", Ice);
            frame = Bones.Hang(ship, 0.7f, 0.6f);
            frame.Breath = 0.18f; frame.Roll = 1.3f;
            Guard(core = new Timed(1.4f), Core);
            BuildSecond();
        }

        void BuildShip()
        {
            // A heavy fork-bowed cruiser, her own split bow standing between the roots of the prongs.
            Transform hull = Smith.Node(ship, "Hull", new Vector3(0f, -0.6f, -3.3f));
            for (int i = 0; i < burns.Length; i++) burns[i] = Exhaust.Make(ship, i == 0 ? 0.6f : 0.42f, i == 0 ? 3.4f : 2.4f, Ice, Nozzles[i], Quaternion.identity);
            if (Smith.Ship(hull, "GalacticLeopard", 0, Livery.Grey, 14f, 1.8f, 1.5f)) return;
            Smith.Of("GalacticLeopard_Main_Core", steel).Fill(4.6f, 2.4f, 10f).Put(hull);
            for (int s = -1; s <= 1; s += 2) Smith.Of("GalacticLeopard_Parts_Thruster", bone).Fill(1.6f, 1.6f, 4f).Put(hull, new Vector3(s * 3f, -0.6f, -1.8f));
            Kitbash.Join(hull);
        }

        /// <summary>What the prongs are rooted in: a cross-yoke bolted over her bow, two shoulder housings, and the cradle of the core.</summary>
        void BuildYoke()
        {
            Transform y = Smith.Node(ship, "Yoke", new Vector3(0f, 0.1f, 1.3f));
            Smith.Bit(y, "Beam", Foundry.Hull("fork beam", Smith.Rib(-0.9f, 3f, 0.8f, 0.24f), Smith.Rib(-0.3f, 4.3f, 1.2f, 0.36f), Smith.Rib(0.5f, 4.1f, 1.15f, 0.34f), Smith.Rib(1f, 2.6f, 0.7f, 0.2f)), dark);
            Smith.Bit(y, "Cradle", Foundry.Lathe("fork cradle", 16, new Vector2(0.5f, 1.45f), new Vector2(1.1f, 1.32f), new Vector2(1.25f, 1.1f), new Vector2(0.9f, 0.95f), new Vector2(0.4f, 0.5f), new Vector2(0.3f, 0f)), steel, new Vector3(0f, 0.35f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Smith.Of("CraizanStar_Armor2", steel).Fill(2.4f, 0.8f, 2.6f).Mirror(s < 0).Put(y, new Vector3(s * 1.95f, 0.75f, -0.15f), new Vector3(8f, 0f, s * -16f));
                Smith.Of("VoidWhale_Parts_TurretLink", bone).Fill(1.7f, 1.35f, 1.7f).Put(y, new Vector3(s * 1.85f, 0f, 0.65f));
                Smith.Of("StriderOx_Engine", dark).Fill(0.8f, 0.9f, 2.6f).Mirror(s < 0).Put(y, new Vector3(s * 1.05f, 0.75f, -1.3f));
                Smith.Of("SpaceSphinx_PipeSec", bone).Fill(0.3f, 0.7f, 1.6f).Put(y, new Vector3(s * 1.2f, 0.75f, 0.35f), new Vector3(0f, s * 24f, 0f));
                for (int k = 0; k < 3; k++) Smith.Bit(y, "Thorn", Foundry.Rod("fork thorn", 6, 0.2f, 0f, Vector3.zero, new Vector3(0f, 0.32f, -0.45f), new Vector3(0f, 0.4f, -1.25f)), bone, new Vector3(s * (2.4f + 0.42f * k), 0.75f - 0.3f * k, -0.3f - 0.25f * k), new Vector3(0f, 0f, s * (-30f - 18f * k)));
            }
            Kitbash.Join(y);
            Heart("Core", 100, Red, 0.94f, -1.5f);
            Transform seat = Smith.Node(ship, "Core Seat", new Vector3(0f, 0.55f, 2.75f));
            Ride(Core, seat);
            halo = MeshKit.Child(Hull, "Flare", Look.HaloCard, Look.Halo(Red, 0.7f), Vector3.zero, Vector3.zero, 1f).transform;     // on the hull: a hit would flash it with the core
            for (int k = 0; k < 4; k++)
            {
                Transform hub = Smith.Node(seat, "Claw Mount");
                hub.localRotation = Quaternion.Euler(0f, 0f, 45f + 90f * k);
                Transform c = Smith.Node(hub, "Claw", new Vector3(1.05f, 0f, -0.55f));
                Smith.Bit(c, "Talon", Foundry.Rod("fork claw", 7, 0.24f, 0f, new Vector3(0f, 0f, -0.2f), new Vector3(0.12f, 0f, 0.45f), new Vector3(-0.16f, 0f, 1.05f), new Vector3(-0.72f, 0f, 1.4f)), bone);
                Smith.Bit(c, "Knuckle", MeshKit.Ico(0.3f, 1), dark);
                Kitbash.Join(c);
                claws[k] = Bones.Bend(c, Vector3.up, -4f, 60f, 2.6f, 0.6f);
            }
        }

        /// <summary>One prong: ten lapped lengths of armour on a chain of joints, splayed at the root and hooked in at the tip, a conductor
        /// down its inner face and a barb off the outside of every other length.</summary>
        void BuildProng(int s)
        {
            float outward = s * 2 - 1;
            prongs[s] = Smith.Node(ship, "Prong", new Vector3(1.85f * outward, 0.1f, 1.95f));
            var chain = new Transform[Links];
            Transform on = prongs[s];
            for (int k = 0; k < Links; k++)
            {
                Transform l = chain[k] = links[s, k] = Smith.Node(on, "Length", k == 0 ? Vector3.zero : new Vector3(0f, 0f, Long));
                l.localRotation = Quaternion.Euler(0f, outward * (k == 0 ? 36f : k < 3 ? -2f : -9.5f), 0f);
                float u = k / (Links - 1f), w = Mathf.Lerp(1.25f, 0.42f, u), v = Mathf.Lerp(1.25f, 0.42f, u + 0.1f);
                bool tip = k == Links - 1;
                Smith.Bit(l, "Knuckle", MeshKit.Ico(w * 0.42f, 1), dark);
                if (!tip) Smith.Bit(l, "Armour", Foundry.Hull("fork length" + k, Smith.Rib(0.02f, w * 0.78f, w * 0.72f, w * 0.2f), Smith.Rib(0.3f, w * 1.02f, w * 0.98f, w * 0.28f), Smith.Rib(Long * 0.9f, v * 1.12f, v * 1.08f, v * 0.3f), Smith.Rib(Long * 1.08f, v * 0.9f, v * 0.86f, v * 0.25f)), k % 2 == 0 ? steel : dark);
                else Smith.Bit(l, "Hook", Foundry.Rod("fork hook" + s, 7, 0.26f, 0f, Vector3.zero, new Vector3(0f, 0f, 0.7f), new Vector3(-outward * 0.35f, 0f, 1.35f), new Vector3(-outward * 1.05f, 0f, 1.75f)), bone);
                // A scale over the outside and another along the back, lapped toward the tip.
                Smith.Of("MeteorMantis_Shell", k % 2 == 0 ? bone : steel).Fill(w * 1.05f, w * 0.34f, 1.15f).Put(l, new Vector3(outward * w * 0.52f, 0f, 0.42f), new Vector3(0f, outward * 7f, outward * -90f));
                Smith.Of("MeteorMantis_Shell", k % 2 == 0 ? steel : bone).Fill(w * 0.8f, w * 0.3f, 1.05f).Put(l, new Vector3(0f, w * 0.5f, 0.42f), new Vector3(-8f, 0f, 0f));
                if (k % 2 == 1 && !tip) Smith.Bit(l, "Barb", Foundry.Rod("fork barb" + s + k, 6, 0.26f - 0.13f * u, 0f, new Vector3(outward * w * 0.4f, 0f, 0.35f), new Vector3(outward * (w * 0.5f + 0.75f), 0.05f, 0.6f), new Vector3(outward * (w * 0.5f + 1.25f - 0.4f * u), 0.12f, 1.45f)), bone);
                Transform vein = Smith.Bit(l, "Conductor", Foundry.Hull("fork conductor" + k, Smith.Rib(0.14f, 0.1f, w * 0.34f, 0.03f), Smith.Rib(Long * 0.86f, 0.1f, v * 0.36f, 0.03f)), Look.Glow(Ice, 1.2f), new Vector3(-outward * w * 0.54f, w * 0.12f, 0f));
                veins.Add(vein.GetComponent<MeshRenderer>());
                Kitbash.Join(l, vein);
                on = l;
            }
            fork[s] = Bones.String(chain, 2.6f, 0.75f, 0.05f);
            fork[s].Swim = new Vector3(0.8f, 0.7f, 0f); fork[s].Beats = 0.2f; fork[s].Waves = 0.5f;
        }

        /// <summary>A sonic cannon on a yoke, one to a shoulder: what the bursts between notes come out of.</summary>
        void BuildGun(int s)
        {
            float outward = s * 2 - 1;
            Transform seat = Smith.Node(ship, "Gun Seat", new Vector3(outward * 2.35f, 0.95f, -0.9f));
            Smith.Of("Bridge_TurretHexagonal", dark).Fill(1.5f, 0.45f, 1.5f).Put(seat);
            Transform mount = Smith.Node(seat, "Mount", new Vector3(0f, 0.25f, 0f)), barrel = Smith.Node(mount, "Barrel", new Vector3(0f, 0.45f, 0.1f));
            Smith.Of("CraizanStar_TurretBase", steel).Fill(1.15f, 0.95f, 1.15f).Put(mount, new Vector3(0f, 0.3f, 0f));
            Smith.Of("SpaceExcalibur_Machinegun", dark).Fill(0.5f, 0.5f, 2.5f).Put(barrel, new Vector3(0f, 0f, 0.9f));
            Smith.Bit(barrel, "Bell", Foundry.Lathe("fork gun bell", 12, new Vector2(1.8f, 0.2f), new Vector2(2.1f, 0.26f), new Vector2(2.5f, 0.5f), new Vector2(2.5f, 0.42f), new Vector2(2.1f, 0.12f)), bone);
            Kitbash.Join(barrel);
            muzzles[s] = Smith.Node(barrel, "Muzzle", new Vector3(0f, 0f, 2.6f));
            guns[s] = Bones.Gun(mount, barrel, 80f, 75f, 25f, 150f);
        }

        /// <summary>The four hooked vanes at her stern, that spread as a note builds and slam shut on it.</summary>
        void BuildVane(int i)
        {
            float side = i % 2 * 2 - 1; bool aft = i > 1;
            Transform v = Smith.Node(ship, "Vane", new Vector3(side * (aft ? 1.9f : 3f), 0.3f, aft ? -7.6f : -4.4f));
            v.localRotation = Quaternion.Euler(0f, side * (aft ? 34f : 14f), side * (aft ? -58f : -78f));
            Smith.Of("CraizanStar_Wing2", aft ? dark : steel).Fill(0.4f, aft ? 2.8f : 3.4f, 3f).Pivot(0f, -1f, 0f).Put(v);
            Smith.Bit(v, "Root", Foundry.Hull("fork vane root", Smith.Rib(-0.9f, 0.5f, 0.6f, 0.15f, 0.1f), Smith.Rib(0.6f, 0.75f, 0.9f, 0.22f, 0.15f), Smith.Rib(1.2f, 0.4f, 0.5f, 0.12f, 0.05f)), bone);
            Kitbash.Join(v);
            vanes[i] = Bones.Bend(v, Vector3.forward, -38f, 38f, 1.8f, 0.6f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            int notes = Halved ? 5 : 4;
            float way = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < notes; i++)
            {
                // Each note puts the worst of the shaking where you are; the nearest still place is an eighth of a turn off.
                float still = G.Player.Angle + Mathf.PI * 0.25f, warn = Halved ? 1f : 1.2f, hold = Halved ? 1.25f : 0.9f;
                turnTo = way * (i % 2 == 0 ? 0.3f : -0.3f);
                core.Show(1.35f);
                AudioHub.I.Play(Sfx.Warning, 0.55f, 0.4f + 0.06f * i);
                yield return Until(Put(Hum.Create(G.HazardRoot, still, warn, hold, Halved ? way * 0.7f : 0f, Ice)), warn + hold + 0.24f, warn);
                way = -way;
            }
            turnTo = 0f;
            // The discharge goes out as a crown with two ways through, and her shoulder guns after it.
            Warn();
            note.Go();
            Wave(Ice, 0.8f, 0.98f, 0.5f, G.Player.Angle + 0.9f, G.Player.Angle + 0.9f + Mathf.PI);
            core.Show(2.2f);
            yield return Wait(0.98f);
            ring = 1f;
            yield return Wait(0.5f);
            yield return AimedBurst(Muzzle, Halved ? 5 : 3, 0.16f, 15f);
            yield return Wait(0.9f);
        }

        Vector3 Muzzle()
        {
            int s = Halved ? 0 : fired++ % 2;
            guns[s].Fire(0.35f);
            Effects.I.Muzzle(muzzles[s].position, Ice, 0.9f);
            return muzzles[s].position;
        }

        Hazard Put(Hazard h) { G.AddHazard(h); return h; }

        /// <summary>Wait out a note: the prongs draw apart, and clap to at the moment it sounds.</summary>
        IEnumerator Until(Hazard sound, float seconds, float warn)
        {
            bool drawn = false;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (!drawn && t >= warn - 0.98f) { drawn = true; note.Go(); }
                ring = t < warn ? Mathf.MoveTowards(ring, 0f, Time.deltaTime * 3f) : 1f;
                yield return null;
            }
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.PowerUp, 0.4f, 0.6f); }

        /// <summary>Half gone: her conductors run red, one gun hangs dead and one vane trails.</summary>
        protected override void OnHalved()
        {
            Heat(Red, 1.5f);
            vanes[2].Limp = true; vanes[2].Droop = -30f;
            guns[1].Limp = true;
            Vfx.I.Fireball(guns[1].T.position, 1.2f, White);
            Vfx.I.Fireball(vanes[2].T.position, 1.4f, White);
        }

        void Heat(Color c, float glow)
        {
            foreach (MeshRenderer v in veins) if (v != null) v.sharedMaterial = Look.Glow(c, glow);
            foreach (Transform a in arcs) Blaze.Recolour(a, c);
        }

        protected override IEnumerator HalfTime()
        {
            Warn();
            note.Go();
            yield return Wait(0.98f);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { ring = 1.4f; Juice.I.Shake(0.03f); yield return null; }
        }

        protected override void Pose(float dt)
        {
            note.Tick(dt);
            bool dying = State == St.Dying, first = Form == 1;
            if (!dying && first)
            {
                CoreOpen = core.Open(Core);
                ring = Mathf.MoveTowards(ring, 0f, dt * 1.6f);
                turn = Mathf.Lerp(turn, turnTo, 1f - Mathf.Exp(-dt * 3.5f));
                Spin = turn;
                // She rears as the fork opens and is thrown back when it claps.
                frame.Lean = new Vector3(note.Mix(0f, 5f, -4f), 0f, 0f);
                frame.Shift = new Vector3(0f, note.Mix(0f, -0.35f, 0.25f), note.Mix(0f, 0.5f, -0.4f));
            }
            Around.Fade(backlight, CurrentZ - Z);
            for (int s = 0; s < 2; s++)
            {
                float outward = s * 2 - 1;
                if (first) fork[s].Bend = new Vector3(0f, outward * note.Mix(0f, 26f, -24f), 0f);
                // The shiver is only while she sounds: both prongs against each other, as a struck fork's are.
                if (first) prongs[s].localRotation = Quaternion.Euler(0f, outward * 1.5f * ring * Mathf.Sin(Time.time * 55f), 0f);
                if (PlayerReady) guns[s].Track(G.Player.Position);
            }
            if (first) for (int i = 0; i < 4; i++) vanes[i].Aim = (i % 2 * 2 - 1) * (note.Mix(-4f, -26f, 20f) + 2f * Mathf.Sin(FightTime * 1.2f - i * 0.6f));
            for (int k = 0; k < 4; k++) claws[k].Aim = CoreOpen || dying ? 44f : 2f;
            float size = R * (CoreOpen ? 0.95f + 0.1f * Mathf.Sin(Time.time * 9f) : 0.4f);
            halo.localScale = Vector3.Lerp(halo.localScale, Vector3.one * size, 1f - Mathf.Exp(-dt * 12f));
            halo.position = Core.T.position + Vector3.forward * 0.5f;
            // Her engines hold her against each blow.
            for (int i = 0; i < burns.Length; i++) burns[i].localScale = new Vector3(1f, 1f, dying ? 0.3f : note.Mix(0.75f, 0.5f, 1.5f) * (Halved && i == 2 ? 0.35f + 0.5f * Mathf.PerlinNoise(FightTime * 7f, 1f) : 1f));
            Discharge();
        }

        /// <summary>While it sounds, current jumps between the prongs, running up the gap.</summary>
        void Discharge()
        {
            bool on = Form == 1 && State != St.Intro && ring > 0.45f && Mathf.PerlinNoise(Time.time * 17f, 2f) > 0.34f;
            int k = 1 + Mathf.FloorToInt((Links - 2) * Mathf.Repeat(Time.time * 1.3f, 1f));
            Vector3 from = links[0, k].position, to = links[1, k].position, was = from;
            for (int i = 0; i < arcs.Length; i++)
            {
                if (arcs[i].gameObject.activeSelf != on) arcs[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 next = Vector3.Lerp(from, to, (i + 1f) / arcs.Length);
                if (i < arcs.Length - 1) next += new Vector3(0f, Random.Range(-0.8f, 0.8f), Random.Range(-0.4f, 0.4f));
                arcs[i].position = was;
                arcs[i].rotation = Quaternion.LookRotation(next - was);
                arcs[i].localScale = new Vector3(0.06f, 0.06f, (next - was).magnitude * 1.2f);
                was = next;
            }
        }

        /// <summary>It climbs to a note its hull cannot survive: she stands level, burns white, and both prongs shake to pieces from the tips down.</summary>
        protected override IEnumerator Die()
        {
            float lean = Spin;
            MeshRenderer lamp = Core.T.GetComponentInChildren<MeshRenderer>();
            Heat(White, 1.9f);
            lamp.sharedMaterial = Look.Glow(White, 2.4f);
            for (float t = 0f, next = 0f; t < 2f; t += Time.deltaTime)
            {
                Spin = Mathf.Lerp(lean, 0f, Tunnel.EaseInOut(Mathf.Clamp01(t)));
                ring = 0.4f + t * 0.9f;
                frame.Lean = new Vector3(6f * t, 0f, 0f);
                Juice.I.Shake(0.02f + 0.03f * t);
                if (t >= next)
                {
                    next += 0.22f;
                    AudioHub.I.Play(Sfx.Warning, 0.6f, 0.5f + 0.5f * t);
                    Vfx.I.Fireball(links[Random.Range(0, 2), Random.Range(0, Links)].position, 0.7f, Red);
                }
                yield return null;
            }
            for (int k = Links - 1; k >= 0; k--)
            {
                for (int s = 0; s < 2; s++)
                {
                    Vector3 at = links[s, k].position;
                    if (k % 2 == s) Vfx.I.Fireball(at, 1.1f + 0.06f * (Links - k), k % 3 == 0 ? Red : White);
                    Breakup.I.Wreck(links[s, k], at + new Vector3(s == 0 ? 0.6f : -0.6f, -0.5f, 0f), new Vector3(0f, 2f, 0f), 1f, 1.9f, 0.35f, 7, 0.8f);
                }
                frame.Kick(new Vector3(0f, -1.5f, 1f), new Vector3(Random.Range(-20f, 20f), 0f, Random.Range(-40f, 40f)));
                AudioHub.I.Play(k % 3 == 0 ? Sfx.BigBoom : Sfx.Boom, 0.6f, 1.25f - 0.05f * k);
                Juice.I.Shake(0.2f);
                yield return Wait(0.13f);
            }
            for (int i = 0; i < 4; i++) { vanes[i].Limp = true; vanes[i].Droop = 30f; }
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { frame.Lean = new Vector3(12f - 70f * t, 0f, 24f * t); yield return null; }
            halo.gameObject.SetActive(false);
            backlight.gameObject.SetActive(false);
            Blast(6.5f);
        }
    }

    /// <summary>
    /// The Resonator's note on the ring: a standing wave. It shakes hardest half way between its four still places and not at
    /// all in them; what shakes is solid. It is only marked on the ring until its blades come up out of the deep, on the beat.
    /// With a slide, the still places move while it sounds.
    /// </summary>
    public sealed class Hum : Standing
    {
        const int Bars = 88;
        const float Calm = 0.72f, Quarter = Mathf.PI * 0.5f, FromZ = 14f;     // still enough to fly in below this; how deep the blades wait
        const float Wing = 0.125f;       // how far the drawn ship and half a blade reach past the hull, in radians of the ring
        readonly MeshRenderer[] marks = new MeshRenderer[4];
        readonly Transform[] bars = new Transform[Bars];
        readonly MeshRenderer[] skins = new MeshRenderer[Bars];
        float at, slide;
        bool loud;
        Color color;

        public static Hum Create(Transform parent, float still, float warn, float hold, float slide, Color color)
        {
            Hum h = New<Hum>(parent, "Hum", warn, hold, true);
            h.at = still; h.slide = slide; h.color = color;
            Material steel = Smith.Plate(new Color(0.42f, 0.45f, 0.54f), 2f);
            for (int i = 0; i < Bars; i++)
            {
                h.bars[i] = MeshKit.Child(h.transform, "Blade", Blade, steel, Vector3.zero, new Vector3(0f, 0f, i * 360f / Bars)).transform;
                h.skins[i] = Smith.Bit(h.bars[i], "Edge", Edge, Look.Glow(color, 1.5f)).GetComponent<MeshRenderer>();
            }
            for (int i = 0; i < 4; i++) h.marks[i] = Mark(h.transform, still + (i + 0.5f) * Quarter, Quarter * 0.5f - Mathf.Asin(Calm) * 0.5f);
            h.Draw(0f);
            return h;
        }

        /// <summary>A double-ended sonic blade lying along x, ridged toward you, barbed either side of its middle.</summary>
        internal static Mesh Blade => Foundry.Merge("hum blade",
            (Foundry.Hull("hum blade body", Smith.Rib(-1f, 0.04f, 0.02f, 0.004f), Smith.Rib(-0.62f, 0.3f, 0.13f, 0.05f), Smith.Rib(-0.12f, 0.5f, 0.24f, 0.09f), Smith.Rib(0.12f, 0.5f, 0.24f, 0.09f), Smith.Rib(0.62f, 0.3f, 0.13f, 0.05f), Smith.Rib(1f, 0.04f, 0.02f, 0.004f)), Foundry.At(0f, 0f, 0f, 0f, 90f)),
            (Foundry.Hull("hum blade collar", Smith.Rib(-0.07f, 0.6f, 0.3f, 0.08f), Smith.Rib(0.07f, 0.6f, 0.3f, 0.08f)), Foundry.At(0f, 0f, 0f, 0f, 90f)));
        internal static Mesh Edge => Foundry.Rod("hum edge", 4, 0.03f, 0.03f, new Vector3(-0.94f, 0f, -0.05f), new Vector3(-0.62f, 0f, -0.17f), new Vector3(-0.1f, 0f, -0.32f), new Vector3(0.1f, 0f, -0.32f), new Vector3(0.62f, 0f, -0.17f), new Vector3(0.94f, 0f, -0.05f));

        float Still(float t) => at + slide * Mathf.Max(0f, t - WarnTime);
        float Shake(float angle, float t) => Mathf.Abs(Mathf.Sin(2f * (angle - Still(t))));

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            float a = Mathf.Atan2(p.y, p.x);
            return p.magnitude > 0.72f && (Shake(a - hull - Wing, t) > Calm || Shake(a + hull + Wing, t) > Calm);
        }

        protected override float LiveFrom => WarnTime - 0.06f;      // when the blades reach the ship's nose

        public override float LaneAt(float angle) => Age >= LiveTo + Leave * 0.5f ? float.NaN : Still(Age + 0.1f) + Mathf.Round(Tunnel.Delta(Still(Age + 0.1f), angle) / Quarter) * Quarter;

        protected override void Draw(float dt)
        {
            if (Live && !loud) { loud = true; foreach (MeshRenderer m in skins) m.sharedMaterial = Look.Glow(new Color(1f, 0.16f, 0.1f), 2.4f); }
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime;
            // Nothing solid is on the ring until it can kill: they hang in the deep, rush up on the beat, and fly on past.
            float k4 = Mathf.Pow(Warned01, 4f), z = Left01 > 0f ? -14f * Left01 * Left01 : FromZ * (1f - k4), wide = Tunnel.ConeRadius(Mathf.Max(0f, z)) / Tunnel.RingRadius;
            for (int i = 0; i < Bars; i++)
            {
                float a = i * Tunnel.TwoPi / Bars, k = Mathf.Clamp01((Shake(a, Age) - Calm) / (1f - Calm));
                bool on = k > 0.02f;
                if (bars[i].gameObject.activeSelf != on) bars[i].gameObject.SetActive(on);
                if (!on) continue;
                float jump = Mathf.Sin(Age * 70f + (i % 2) * Mathf.PI) * k;
                bars[i].localPosition = Tunnel.Ring(a) * (wide * (1f + 0.07f * jump)) + new Vector3(0f, 0f, z);
                bars[i].localScale = new Vector3(0.25f + 2.1f * k, 1.2f, 1f) * wide;
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.45f, 0.5f); Juice.I.Shake(0.4f); }
    }


    /// <summary>
    /// Stage 37: a slender armoured predator with eight needle legs, hung head down on one thread, its long body banded with blue light. It
    /// ties a web across the tunnel, knot by knot, stabbing at you with a leg as it goes; shoot a knot and that corner comes loose. Then it
    /// draws what is left tight, through the ring, and hangs from its thread to rest, and the plates over its gland stand open.
    /// </summary>
    public sealed class Weaver : KitBoss
    {
        static readonly Color Blue = new Color(0.12f, 0.55f, 1f), Gold = new Color(1f, 0.6f, 0.1f), Sight = new Color(0.45f, 0.8f, 1f), Rage = new Color(0.75f, 0.12f, 1f);
        const float Down = -Mathf.PI * 0.5f, Femur = 3f, Shank = 3.1f, StepTime = 0.24f;
        const int Belly = 6;

        /// <summary>A leg: its foot stays where it was put until the body has gone too far from it, and then it steps.</summary>
        sealed class Leg
        {
            public Skeleton.Limb Arm; public Transform Thigh, Needle;
            public Vector3 Home, Foot, From, To; public float T = 1f; public bool Set, Lost;
        }

        static readonly Vector3[] Homes = { new Vector3(2.9f, -5f, -1.7f), new Vector3(5f, -2.9f, -1f), new Vector3(5.4f, 0.9f, -0.5f), new Vector3(3.5f, 3.5f, 0.2f) };
        static readonly Vector3[] Hips = { new Vector3(0.8f, -0.1f, 1.05f), new Vector3(1.1f, 0f, 0.4f), new Vector3(1.1f, 0f, -0.3f), new Vector3(0.8f, 0.05f, -0.95f) };
        static readonly float[] Girth = { 0.95f, 1.75f, 2.35f, 2.3f, 1.75f, 1f };

        readonly Leg[] legs = new Leg[8];
        readonly Skeleton.Hinge[] covers = new Skeleton.Hinge[4], cutters = new Skeleton.Hinge[2], palps = new Skeleton.Hinge[2];
        readonly List<MeshRenderer> windings = new List<MeshRenderer>();
        readonly Skeleton.Beat jab = new Skeleton.Beat(0.45f, 0.1f, 0.15f, 0.4f);
        Skeleton.Float frame;
        Skeleton.Chain belly;
        Transform creature, spine, head, spinner, thread, backlight;
        Material hide, shell, dark, needle;
        MeshRenderer threadR;
        Timed resting;
        Quaternion gaze = Quaternion.identity;
        float busy, jabAt;
        bool gazing;
        int jabber;
        KillWeb web;

        protected override Surface Made => Surface.Hide;
        protected override float Uptime => 0.24f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.48f;
            backlight = Around.Backlight(Hull, new Color(0.15f, 0.5f, 0.9f), 0.5f, R * 3.6f);
            hide = Skins.Of(Surface.Hide, new Color(0.095f, 0.12f, 0.17f), 2.8f, 0.35f, new Color(0.03f, 0.14f, 0.3f));
            shell = Skins.Of(Surface.Plate, new Color(0.23f, 0.265f, 0.32f), 3.4f, 0.04f);
            dark = Skins.Of(Surface.Hide, new Color(0.055f, 0.065f, 0.09f), 2.2f, 0.03f);
            needle = Skins.Of(Surface.Plate, new Color(0.32f, 0.36f, 0.42f), 4f, 0.05f);
            creature = Smith.Node(Hull, "Creature");
            // Along the body: +z is where the head is, down and toward you; +y is its back, which is what you see of it.
            spine = Smith.Node(creature, "Thorax", new Vector3(0f, -1.3f, -0.2f));
            Vector3 way = new Vector3(0f, -0.86f, -0.5f).normalized;
            spine.localRotation = Quaternion.LookRotation(way, new Vector3(0f, 0.5f, -0.86f));
            BuildThorax();
            BuildHead();
            BuildBelly();
            for (int i = 0; i < 8; i++) BuildLeg(i);
            threadR = MeshKit.Child(Hull, "Thread", MeshKit.Box(new Vector3(0.1f, 1f, 0.1f)), Look.Glow(Blue, 1.2f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            thread = threadR.transform;
            frame = Bones.Hang(creature, 0.8f, 0.7f);
            frame.Breath = 0.14f; frame.Roll = 0.9f;
            Guard(resting = new Timed(3.6f), Core);
        }

        void BuildThorax()
        {
            Smith.Bit(spine, "Chest", Foundry.Hull("weaver chest", Smith.Rib(-1.3f, 0.8f, 0.7f, 0.22f), Smith.Rib(-0.8f, 1.8f, 1.3f, 0.42f), Smith.Rib(0.2f, 2.3f, 1.6f, 0.52f), Smith.Rib(1f, 1.7f, 1.3f, 0.42f), Smith.Rib(1.5f, 0.9f, 0.8f, 0.26f)), hide);
            for (int k = 0; k < 4; k++)      // the carapace: four shells lapped back from the neck, keeled down the middle
                Smith.Of("MeteorMantis_Shell", k % 2 == 0 ? shell : dark).Fill(2.1f - 0.2f * Mathf.Abs(k - 1.2f), 0.7f, 1.2f).Put(spine, new Vector3(0f, 0.72f + 0.1f * Mathf.Sin(k * 0.9f), 1f - 0.62f * k), new Vector3(-12f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Smith.Of("CraizanStar_Armor1", shell).Fill(1.5f, 0.45f, 1.9f).Mirror(s < 0).Put(spine, new Vector3(s * 0.95f, 0.45f, 0f), new Vector3(0f, 0f, s * -48f));
                for (int k = 0; k < 3; k++) Smith.Bit(spine, "Spine", Foundry.Rod("weaver spine", 6, 0.15f, 0f, Vector3.zero, new Vector3(0f, 0.45f, -0.2f), new Vector3(0f, 0.75f, -0.85f)), needle, new Vector3(s * 0.55f, 0.95f, 0.75f - 0.65f * k), new Vector3(0f, 0f, s * -24f));
            }
            Kitbash.Join(spine);
        }

        /// <summary>A narrow armoured head that keeps its instruments on you: a tall lens block on one side, three small lenses on the other, a
        /// wire cutter out on each cheek and a feeler either side.</summary>
        void BuildHead()
        {
            head = Smith.Node(spine, "Head", new Vector3(0f, 0.1f, 1.55f));
            Transform k = Smith.Node(head, "Skull");
            Smith.Bit(k, "Neck", Foundry.Hull("weaver neck", Smith.Rib(-0.5f, 0.6f, 0.55f, 0.18f), Smith.Rib(0.3f, 0.8f, 0.7f, 0.22f)), dark);
            Smith.Bit(k, "Cranium", Foundry.Hull("weaver skull", Smith.Rib(0f, 0.9f, 0.7f, 0.24f), Smith.Rib(0.5f, 1.6f, 1.05f, 0.36f, 0.05f), Smith.Rib(1.1f, 1.35f, 0.95f, 0.32f), Smith.Rib(1.7f, 0.85f, 0.6f, 0.2f, -0.08f), Smith.Rib(2f, 0.5f, 0.35f, 0.12f, -0.12f)), hide);
            Smith.Of("MeteorMantis_Shell", shell).Fill(1.45f, 0.5f, 1.3f).Put(k, new Vector3(0f, 0.5f, 0.55f), new Vector3(4f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
                Smith.Bit(k, "Crest", Foundry.Rod("weaver crest" + s, 6, 0.2f, 0f, new Vector3(s * 0.5f, 0.45f, 0.3f), new Vector3(s * 0.8f, 0.95f, -0.2f), new Vector3(s * 1f, 1.1f, -1f)), needle);
            // One long lens block up its left side, a stack of three small ones low on the other, and a sounding horn off the crown.
            Smith.Bit(k, "Lens Block", Foundry.Hull("weaver lens block", Smith.Rib(-0.7f, 0.42f, 0.5f, 0.1f), Smith.Rib(0.5f, 0.62f, 0.72f, 0.16f), Smith.Rib(0.72f, 0.5f, 0.6f, 0.12f)), needle, new Vector3(-0.52f, 0.36f, 1.05f), new Vector3(0f, -6f, 0f));
            Smith.Bit(k, "Slot", MeshKit.Box(new Vector3(0.12f, 0.46f, 0.06f)), Look.Glow(Sight, 1.5f), new Vector3(-0.6f, 0.38f, 1.79f), new Vector3(0f, -6f, 0f));
            for (int e = 0; e < 3; e++)
            {
                float r = 0.13f - 0.025f * e;
                var at = new Vector3(0.42f + 0.17f * e, -0.05f + 0.13f * e, 1.62f - 0.24f * e);
                Smith.Bit(k, "Lens", MeshKit.Ico(r, 1), Look.Glow(Sight, 1.1f), at);
                Smith.Bit(k, "Barrel", Foundry.Lathe("weaver lens" + e, 9, new Vector2(-0.3f, r * 1.6f), new Vector2(r * 0.7f, r * 1.4f), new Vector2(r * 0.6f, r * 0.95f)), dark, at, new Vector3(0f, 6f * e, 0f));
            }
            Smith.Bit(k, "Horn", Foundry.Rod("weaver horn", 6, 0.1f, 0.03f, new Vector3(0.3f, 0.5f, 0.7f), new Vector3(0.42f, 0.85f, 1.2f), new Vector3(0.46f, 0.95f, 2.1f)), shell);
            Kitbash.Join(k);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                Transform f = Smith.Node(head, "Cutter", new Vector3(s * 0.95f, -0.2f, 0.55f));
                f.localRotation = Quaternion.Euler(-8f, s * 24f, s * 62f);
                Smith.Bit(f, "Base", Foundry.Hull("weaver cutter base", Smith.Rib(-0.35f, 0.4f, 0.45f, 0.13f), Smith.Rib(0.3f, 0.52f, 0.55f, 0.17f), Smith.Rib(0.75f, 0.34f, 0.36f, 0.11f)), shell, Vector3.zero, new Vector3(28f, s * 14f, 0f));
                Smith.Bit(f, "Blade", Foundry.Rod("weaver cutter" + s, 7, 0.2f, 0f, new Vector3(s * 0.14f, -0.3f, 0.55f), new Vector3(s * 0.34f, -0.75f, 0.85f), new Vector3(s * 0.22f, -1.3f, 0.8f), new Vector3(-s * 0.12f, -1.7f, 0.5f)), needle);
                Kitbash.Join(f);
                cutters[i] = Bones.Bend(f, Vector3.up, -34f, 34f, 3f, 0.6f);
                Transform p = Smith.Node(head, "Feeler", new Vector3(s * 0.7f, -0.2f, 1.1f));
                Smith.Bit(p, "Upper", Foundry.Rod("weaver feeler" + s, 6, 0.13f, 0.1f, Vector3.zero, new Vector3(s * 0.55f, 0.1f, 0.6f), new Vector3(s * 0.7f, -0.3f, 1.3f)), hide);
                Smith.Bit(p, "Tip", Foundry.Rod("weaver feeler tip" + s, 6, 0.12f, 0f, new Vector3(s * 0.7f, -0.3f, 1.3f), new Vector3(s * 0.55f, -0.9f, 1.6f), new Vector3(s * 0.3f, -1.4f, 1.5f)), needle);
                Kitbash.Join(p);
                palps[i] = Bones.Bend(p, Vector3.right, -25f, 25f, 2f, 0.6f);
            }
        }

        /// <summary>The abdomen, six segments on a chain from the waist up to the spinnerets, plated on the back and banded with light.</summary>
        void BuildBelly()
        {
            var chain = new Transform[Belly];
            Transform on = spine;
            for (int k = 0; k < Belly; k++)
            {
                Transform l = chain[k] = Smith.Node(on, "Belly", k == 0 ? new Vector3(0f, 0f, -1.2f) : new Vector3(0f, 0f, 0.92f));
                l.localRotation = k == 0 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.Euler(-5f, 0f, 0f);
                float w = Girth[k], n = k + 1 < Belly ? Girth[k + 1] : 0.5f, m = (w + n) * 0.5f;
                Smith.Bit(l, "Flesh", Foundry.Hull("weaver belly" + k, Smith.Rib(-0.1f, w * 0.8f, w * 0.68f, w * 0.26f), Smith.Rib(0.2f, w, w * 0.86f, w * 0.3f), Smith.Rib(0.7f, m * 1.02f, m * 0.88f, m * 0.3f), Smith.Rib(1f, n * 0.84f, n * 0.72f, n * 0.26f)), hide);
                var fine = new List<Transform>();
                // Its light: a band in the groove between two segments, open at the back where the plates lie.
                Transform band = Smith.Bit(l, "Band", Foundry.Lathe("weaver band" + k, 12, new Vector2(0.84f, m * 0.46f), new Vector2(0.88f, m * 0.53f), new Vector2(0.96f, m * 0.53f), new Vector2(1f, m * 0.46f)), Look.Glow(k % 2 == 0 ? Blue : new Color(0.3f, 0.75f, 1f), 1.4f));
                band.localScale = new Vector3(1f, 0.88f, 1f);
                windings.Add(band.GetComponent<MeshRenderer>());
                fine.Add(band);
                if (k != 2) Smith.Of("MeteorMantis_Shell", k % 2 == 0 ? shell : dark).Fill(w * 0.95f, w * 0.34f, 1.25f).Put(l, new Vector3(0f, w * 0.4f, 0.42f), new Vector3(-7f, 180f, 0f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Smith.Of("SpaceExcalibur_Armor_02", shell).Fill(0.3f, w * 0.55f, 1f).Mirror(s < 0).Put(l, new Vector3(s * w * 0.5f, 0.05f, 0.4f), new Vector3(0f, 0f, s * -10f));
                    if (k > 0) Smith.Bit(l, "Thorn", Foundry.Rod("weaver thorn" + s, 6, 0.13f, 0f, Vector3.zero, new Vector3(s * 0.4f, 0.08f, 0.2f), new Vector3(s * 0.65f, 0.2f, 0.8f)), needle, new Vector3(s * w * 0.5f, 0.1f, 0.55f));
                }
                if (k == 2) BuildGland(l, w, fine);
                if (k == Belly - 1)
                {
                    for (int j = 0; j < 4; j++) Smith.Bit(l, "Spinneret", Foundry.Rod("weaver spinneret" + j, 6, 0.17f, 0.03f, Around.At(j * 1.571f + 0.78f, 0.2f, 0.8f), Around.At(j * 1.571f + 0.78f, 0.26f, 1.2f), Around.At(j * 1.571f + 0.78f, 0.06f, 1.75f)), needle);
                    spinner = Smith.Node(l, "Spinner", new Vector3(0f, 0f, 1.75f));
                }
                Kitbash.Join(l, fine.ToArray());
                on = l;
            }
            belly = Bones.String(chain, 2.2f, 0.85f, 0.06f);
            belly.Swim = new Vector3(1.1f, 0.6f, 0f); belly.Beats = 0.24f; belly.Waves = 0.5f;
        }

        /// <summary>The gland, set in the back of the third segment under four plates that lift to breathe while it rests.</summary>
        void BuildGland(Transform on, float w, List<Transform> fine)
        {
            Heart("Gland", 100, Gold, 0.72f, -1.7f);
            Transform seat = Smith.Node(on, "Gland Seat", new Vector3(0f, w * 0.44f, 0.4f));
            fine.Add(seat);
            Ride(Core, seat);
            Smith.Bit(on, "Rim", Foundry.Lathe("weaver gland rim", 14, new Vector2(-0.2f, 1.02f), new Vector2(0.12f, 0.98f), new Vector2(0.2f, 0.84f), new Vector2(-0.1f, 0.74f)), dark, new Vector3(0f, w * 0.42f, 0.4f), new Vector3(-90f, 0f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 * 2 - 1, z = i > 1 ? 0.86f : -0.06f;
                Transform c = Smith.Node(on, "Cover", new Vector3(s * 1.05f, w * 0.44f, z));
                Smith.Bit(c, "Plate", Foundry.Hull("weaver cover", Smith.Rib(-0.48f, 0.9f, 0.1f, 0.04f, 0.3f), Smith.Rib(-0.2f, 1.12f, 0.2f, 0.07f, 0.4f), Smith.Rib(0.3f, 1.12f, 0.2f, 0.07f, 0.4f), Smith.Rib(0.5f, 0.9f, 0.1f, 0.04f, 0.3f)), i % 2 == 0 ? shell : needle, new Vector3(-s * 0.52f, 0.12f, 0f), new Vector3(0f, 0f, s * -14f));
                Smith.Bit(c, "Hinge", Foundry.Rod("weaver cover hinge", 6, 0.12f, 0.12f, new Vector3(0f, 0.1f, -0.45f), new Vector3(0f, 0.1f, 0.45f)), dark);
                Kitbash.Join(c);
                covers[i] = Bones.Bend(c, new Vector3(0f, 0f, -s), -3f, 112f, 1.7f, 0.65f);
                fine.Add(c);
            }
        }

        void BuildLeg(int i)
        {
            float side = i < 4 ? 1f : -1f; int row = i % 4;
            Vector3 hip = Hips[row], home = Homes[row];
            hip.x *= side; home.x *= side;
            var g = legs[i] = new Leg { Home = home };
            Transform upper = g.Thigh = Smith.Node(creature, "Thigh", creature.InverseTransformPoint(spine.TransformPoint(hip)));
            Transform lower = Smith.Node(upper, "Shin", new Vector3(0f, 0f, Femur)), foot = g.Needle = Smith.Node(lower, "Needle", new Vector3(0f, 0f, Shank));
            Smith.Bit(upper, "Coxa", MeshKit.Ico(0.72f, 1), dark);
            Smith.Bit(upper, "Muscle", Foundry.Hull("weaver thigh", Smith.Rib(0f, 0.8f, 0.85f, 0.26f), Smith.Rib(0.8f, 1.05f, 1.3f, 0.36f), Smith.Rib(1.9f, 0.74f, 0.9f, 0.25f), Smith.Rib(Femur, 0.52f, 0.58f, 0.16f)), hide);
            Smith.Of("StriderOx_Arm", shell).Fill(0.86f, 0.8f, 2.5f).Put(upper, new Vector3(0f, 0.5f, 1.3f), new Vector3(3f, 0f, 0f));
            for (int k = 0; k < 3; k++) Smith.Bit(upper, "Barb", Foundry.Rod("weaver leg barb", 5, 0.16f, 0f, Vector3.zero, new Vector3(0f, 0.36f, 0.15f), new Vector3(0f, 0.58f, 0.6f)), needle, new Vector3(0f, 0.82f - 0.09f * k, 0.8f + 0.65f * k));
            Smith.Of("Cylinderical_Joint", dark).Fill(0.98f, 0.98f, 0.98f).Put(lower);
            Smith.Bit(lower, "Shank", Foundry.Hull("weaver shank", Smith.Rib(0f, 0.6f, 0.66f, 0.2f), Smith.Rib(0.6f, 0.74f, 0.88f, 0.25f), Smith.Rib(Shank, 0.36f, 0.4f, 0.11f)), hide);
            Smith.Of("SpaceExcalibur_Armor_02", shell).Fill(0.56f, 0.64f, 2.3f).Put(lower, new Vector3(0f, 0.38f, 1.35f), new Vector3(2f, 0f, 0f));
            Transform light = Smith.Bit(lower, "Light", Foundry.Rod("weaver leg light", 4, 0.06f, 0.03f, new Vector3(0.36f * side, 0f, 0.6f), new Vector3(0.29f * side, 0.02f, 1.7f), new Vector3(0.18f * side, 0f, 2.9f)), Look.Glow(Blue, 1.5f));
            windings.Add(light.GetComponent<MeshRenderer>());
            Smith.Bit(foot, "Ankle", MeshKit.Ico(0.34f, 1), dark);
            Smith.Bit(foot, "Blade", Foundry.Rod("weaver needle", 7, 0.29f, 0f, Vector3.zero, new Vector3(0f, 0.12f, 0.7f), new Vector3(0f, 0.06f, 1.5f), new Vector3(0f, -0.2f, 2.5f)), needle);
            for (int k = 0; k < 2; k++) Smith.Bit(foot, "Spur", Foundry.Rod("weaver spur", 5, 0.11f, 0f, Vector3.zero, new Vector3(0f, 0.24f, 0.2f), new Vector3(0f, 0.22f, 0.5f)), needle, new Vector3(0f, 0.12f, 0.35f + 0.5f * k));
            Kitbash.Join(foot);
            Kitbash.Join(lower, foot, light);
            Kitbash.Join(upper, lower);
            g.Arm = Bones.Arm(upper, lower, foot, 2.6f, 0.8f);
            g.Arm.Elbow = new Vector3(side * 0.35f, 1f, -0.55f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            int knots = Halved ? 7 : 6;
            float every = Halved ? 0.5f : 0.62f, first = G.Player.Angle;
            web = KillWeb.Create(G.HazardRoot, knots, first, Halved ? 0.3f : 0f, every, 1.5f, Blue);
            G.AddHazard(web);
            // From corner to corner, tying each one off; every other knot it stabs at you as well.
            for (int i = 0; i < knots; i++)
            {
                busy = 1f;
                StartCoroutine(Glide(every * 0.9f, first + KillWeb.Place(i, knots) * Tunnel.TwoPi / knots, 0.4f, Z));
                if (i % 2 == 0) Stab();
                yield return Wait(every);
            }
            yield return Glide(0.7f, Down, 0.02f, Z);
            yield return Until(web);
            web = null;
            // Tied off. It lets itself down on the thread and hangs there.
            yield return Glide(0.6f, Down, 0.55f, Z - 1f);
            resting.Show(3.9f);
            float from = FightTime;
            for (float t = 0f; t < 3.9f; t += Time.deltaTime)
            {
                float swung = 0.75f * Mathf.Sin((FightTime - from) * (Halved ? 2.1f : 1.6f)) * Mathf.Clamp01(t * 2f) * Mathf.Clamp01((3.9f - t) * 2f);
                BodyAngle = Down + swung;
                if (Mathf.FloorToInt(t / 1.15f) != Mathf.FloorToInt((t - Time.deltaTime) / 1.15f) && t > 0.5f)
                    StartCoroutine(AimedBurst(() => head.position + head.forward * 2f, Halved ? 4 : 3, 0.13f, 14f));
                yield return null;
            }
            yield return Home(0.6f);
        }

        /// <summary>The foreleg on your side is drawn up and put through you, and its needle comes in from outside the ring.</summary>
        void Stab()
        {
            jabAt = G.Player.Angle;
            jabber = Mathf.Cos(jabAt) >= 0f ? 0 : 4;
            if (legs[jabber].Lost) jabber = 4 - jabber;
            G.AddHazard(NeedleStab.Create(G.HazardRoot, jabAt, 1f, 0.4f));
            StartCoroutine(Strike());
        }

        IEnumerator Strike() { yield return Wait(0.45f); jab.Go(); }

        protected override void OnLit(Part p, bool open)
        {
            threadR.sharedMaterial = Look.Glow(open ? Gold : Blue, open ? 2.4f : 1.2f);
            if (open) AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.6f);
        }

        /// <summary>Half gone: its light turns, and one hind leg is shot away.</summary>
        protected override void OnHalved()
        {
            foreach (MeshRenderer r in windings) if (r != null) r.sharedMaterial = Look.Glow(Rage, 1.6f);
            Vfx.I.Fireball(legs[7].Thigh.position, 1.4f, Blue);
            legs[7].Lost = true;
            Bones.Shed(legs[7].Thigh, new Vector3(-3f, 2f, -1f));
        }

        protected override void Pose(float dt)
        {
            jab.Tick(dt);
            Around.Fade(backlight, CurrentZ - Z);
            bool dying = State == St.Dying;
            if (!dying)
            {
                CoreOpen = resting.Open(Core);
                busy = Mathf.MoveTowards(busy, 0f, dt * 1.2f);
                // It always hangs along its thread, however far it has swung out from under it.
                Vector3 at = CentrePos;
                frame.Lean = new Vector3(jab.Mix(0f, -7f, 9f), 0f, Mathf.Atan2(at.x, 16f - at.y) * Mathf.Rad2Deg);
                Hang(spinner.position, 16f);
            }
            belly.Bend = new Vector3(CoreOpen ? 10f : -8f * busy, 0f, 0f);
            for (int i = 0; i < 4; i++) covers[i].Aim = CoreOpen || dying ? 92f + 6f * Mathf.Sin(FightTime * 3f + i) : 1f;
            Core.T.localScale = Vector3.one * (1f + (CoreOpen ? 0.08f : 0.02f) * Mathf.Sin(FightTime * 6f));
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                cutters[i].Aim = s * (jab.Mix(4f, 24f, -10f) + (Mathf.Repeat(FightTime, 2.7f) < 0.3f ? 14f : 0f));
                palps[i].Aim = 9f * Mathf.Sin(FightTime * 2.3f + i * 1.9f);
            }
            Gaze();
            Walk(dt, dying);

            void Gaze()
            {
                Quaternion held = head.parent.rotation;
                if (!gazing) { gaze = held; gazing = true; }
                Vector3 mark = PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 17f;
                Quaternion to = dying ? held : Quaternion.RotateTowards(held, Quaternion.LookRotation(mark - head.position, spine.up), 52f);
                gaze = Quaternion.RotateTowards(held, Quaternion.Slerp(gaze, to, 1f - Mathf.Exp(-7f * dt)), 60f);
                head.rotation = gaze;
            }
        }

        /// <summary>Two sets of four, never both off the wall at once: a foot too far from where it belongs is picked up and set down ahead.</summary>
        void Walk(float dt, bool dying)
        {
            bool Up(int set) { for (int i = 0; i < 8; i++) if (!legs[i].Lost && legs[i].T < 1f && (i + i / 4) % 2 == set) return true; return false; }
            for (int i = 0; i < 8; i++)
            {
                Leg g = legs[i];
                if (g.Lost) continue;
                if (dying) { g.Arm.Limp = true; continue; }
                Vector3 home = Hull.TransformPoint(g.Home);
                if (!g.Set || State == St.Intro) { g.Foot = g.To = home; g.Set = true; g.T = 1f; }
                Vector3 off = home - g.Foot;
                if (g.T >= 1f && off.magnitude > 0.75f && !Up(1 - (i + i / 4) % 2)) { g.T = 0f; g.From = g.Foot; }
                if (g.T < 1f)
                {
                    g.T = Mathf.Min(1f, g.T + dt / StepTime);
                    g.To = home + off * 0.25f;       // a little past, for where the body will be
                    g.Foot = Vector3.Lerp(g.From, g.To, Tunnel.EaseInOut(g.T)) + (Vector3.back * 0.9f + (g.From - CentrePos).normalized * 0.5f) * Mathf.Sin(g.T * Mathf.PI);
                }
                // Swept along by a fast glide it must not be left behind out of reach.
                if (off.magnitude > 3.2f) g.Foot = home - off.normalized * 3.2f;
                Vector3 to = creature.parent.InverseTransformPoint(g.Foot);
                if (i == jabber && jab.Busy)
                {
                    var aim = new Vector3(Mathf.Cos(jabAt), Mathf.Sin(jabAt), 0f);
                    to = jab.Mix(to, aim * 2.6f + new Vector3(0f, 0.6f, -0.4f), aim * 5.2f + Vector3.back * 3.2f);
                }
                g.Arm.Reach = Quaternion.Inverse(creature.localRotation) * (to - creature.localPosition);
            }
        }

        void Hang(Vector3 from, float top)
        {
            // The thread runs up to a place above the middle of the tunnel, so it leans as the body swings.
            Vector3 to = new Vector3(0f, top, from.z), way = to - from;
            thread.position = (from + to) * 0.5f;
            thread.rotation = Quaternion.LookRotation(Vector3.forward, way);
            thread.localScale = new Vector3(1f, way.magnitude, 1f);
        }

        /// <summary>It drops the length of its thread and is caught, its legs blown off one by one; the thread parts, it falls and
        /// bursts, and the whole web comes down after it.</summary>
        protected override IEnumerator Die()
        {
            Vector3 start = CentrePos;
            float top = 16f, y = 0f;
            int lost = 0;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                y = t < 0.45f ? 5f * t * t / 0.2f : 5f + 1.3f * Mathf.Exp(-(t - 0.45f) * 3f) * Mathf.Sin((t - 0.45f) * 14f);
                Put(start, y);
                Hang(spinner.position, top);
                if (lost < 5 && t > 0.35f + 0.28f * lost)
                {
                    Leg g = legs[lost * 3 % 8];
                    if (!g.Lost)
                    {
                        g.Lost = true;
                        Vfx.I.Fireball(g.Needle.position, 1.2f, Blue);
                        Vfx.I.Fireball(g.Thigh.position, 0.8f, Gold);
                        Breakup.I.Wreck(g.Thigh, CentrePos, Vector3.down * 2f, 1.1f, 1.7f, 0.5f, 10, 0.7f);
                    }
                    frame.Kick(Vector3.zero, new Vector3(0f, 0f, lost % 2 == 0 ? 70f : -70f));
                    AudioHub.I.Play(Sfx.Boom, 0.7f, 0.7f + 0.1f * lost);
                    Juice.I.Shake(0.25f);
                    lost++;
                }
                yield return null;
            }
            AudioHub.I.Play(Sfx.Flick, 1f, 0.7f);
            Effects.I.Sparks(spinner.position, Color.white, 14);
            thread.gameObject.SetActive(false);
            float fell = 0f;
            for (float t = 0f; t < 0.62f; t += Time.deltaTime)
            {
                fell += (4f + 20f * t) * Time.deltaTime;
                Put(start, y + fell);
                frame.Lean = new Vector3(0f, 0f, 110f * t);
                yield return null;
            }
            Vector3 burst = CentrePos;
            for (int i = 0; i < 5; i++) Vfx.I.Fireball(burst + (Vector3)(Random.insideUnitCircle * R * 0.6f), i == 0 ? 3.6f : 1.8f, i % 2 == 0 ? Gold : Blue);
            Effects.I.Burst(burst, Blue, 3.6f, 22, false);
            backlight.gameObject.SetActive(false);
            Core.T.gameObject.SetActive(false);
            Breakup.I.Wreck(Hull, burst, Vector3.zero, 1.7f, 2.1f, 0.5f, 90, 0.8f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(0.9f);
            Juice.I.Flash(new Color(0.5f, 0.75f, 1f), 0.4f);
            Juice.I.HitStop(0.1f);
            yield return Fall(start.z + 1f);
        }

        /// <summary>The web it hung there comes down: torn strands from side to side, each running out to a point.</summary>
        IEnumerator Fall(float z)
        {
            var torn = new List<Transform>();
            for (int i = 0; i < 30; i++)
            {
                Transform s = NewNode("Torn Strand");
                float h = 11f + 10f * Forms.Hash(i, 4), side = Forms.Hash(i, 5) - 0.5f;
                var rope = new Sculpt();
                rope.Tube(new[] { Vector3.zero, new Vector3(side, -h * 0.35f, 0f), new Vector3(side * 0.4f, -h * 0.7f, 0f), new Vector3(side * 1.6f, -h, 0f) }, new[] { 0f, 0.055f, 0.045f, 0f }, 4);
                for (int k = 1; k < 4; k++) rope.Tube(new[] { new Vector3(side * 0.8f, -h * 0.2f * k, 0f), new Vector3(side + (k % 2 * 2 - 1) * 1.5f, -h * 0.2f * k - 1.1f, 0f) }, new[] { 0.035f, 0f }, 3);
                Forms.Put(s, "Silk", rope, Look.Glow(i % 3 == 0 ? Blue : new Color(0.55f, 0.7f, 0.85f), 0.9f));
                s.position = new Vector3(0f, 60f, z);
                torn.Add(s);
            }
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                for (int i = 0; i < torn.Count; i++)
                {
                    float u = (i - 14.5f) / 14.5f, drop = Mathf.Max(0f, t - 0.35f * Forms.Hash(i, 9));
                    torn[i].position = new Vector3(u * 16f * (1f - 0.12f * drop) + 0.5f * Mathf.Sin(t * 2.4f + i), 32f - 9f * drop - 4.5f * drop * drop, z + 2f * Forms.Hash(i, 2));
                    torn[i].rotation = Quaternion.Euler(0f, 0f, u * 14f + 5f * Mathf.Sin(t * 2f + i * 0.5f));
                }
                yield return null;
            }
            foreach (Transform s in torn) s.gameObject.SetActive(false);        // all of it is below the screen by now
        }

        void Put(Vector3 start, float down)
        {
            Vector3 at = start + Vector3.down * down;
            BodyAngle = Tunnel.AngleOf(at);
            BodyOut = new Vector2(at.x, at.y).magnitude / Tunnel.ConeRadius(CurrentZ);
        }
    }

    /// <summary>One stab: a needle leg as long as the ship's half of the tunnel, held back outside the ring while it takes aim,
    /// then put straight through.</summary>
    public sealed class NeedleStab : Standing
    {
        const float Half = 0.17f;
        float angle;
        Transform needle;
        MeshRenderer mark;

        public static NeedleStab Create(Transform parent, float angle, float warn, float hold)
        {
            NeedleStab s = New<NeedleStab>(parent, "Needle Stab", warn, hold, true);
            s.angle = Tunnel.Wrap(angle);
            s.needle = Smith.Node(s.transform, "Needle");
            s.needle.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            // Its point is at the node, its knee away outside, and the limb it is driven by runs off beyond.
            Sculpt shaft = new Sculpt(), limb = new Sculpt(), hot = new Sculpt();
            shaft.Tube(new[] { Vector3.zero, new Vector3(3.5f, 0f, 0f), new Vector3(8f, 0f, 0f), new Vector3(11.5f, 0f, 0f), new Vector3(13.4f, 0f, 0f) }, new[] { 0f, 0.36f, 0.72f, 0.95f, 0.7f }, 7);
            for (int k = 0; k < 4; k++) for (int e = -1; e <= 1; e += 2) shaft.Thorn(new Vector3(6.2f + 1.7f * k, e * (0.45f + 0.09f * k), 0f), new Vector3(1.1f, e * 0.55f, 0f), new Vector3(0.7f, 0f, 0f), 0.2f);
            limb.Lump(new Vector3(13.7f, 0f, 0f), new Vector3(1.3f, 1.2f, 1.2f), Quaternion.identity, 0.08f, 8, 5);
            limb.Tube(new[] { new Vector3(13.7f, 0f, 0f), new Vector3(18f, 0.6f, 1f), new Vector3(27f, 1.2f, 3f), new Vector3(40f, 0f, 6f) }, new[] { 0.7f, 1.1f, 0.9f, 0.6f }, 7);
            for (int e = -1; e <= 1; e += 2) hot.Tube(new[] { new Vector3(0.6f, e * 0.08f, -0.2f), new Vector3(7f, e * 0.62f, -0.4f), new Vector3(12.6f, e * 0.92f, -0.45f) }, new[] { 0.03f, 0.08f, 0f }, 4);
            Forms.Put(s.needle, "Shaft", shaft, Smith.Plate(new Color(0.46f, 0.5f, 0.57f), 2.2f));
            Forms.Put(s.needle, "Limb", limb, Smith.Hide(new Color(0.2f, 0.23f, 0.32f)));
            Forms.Put(s.needle, "Edge", hot, Look.Glow(new Color(1f, 0.14f, 0.14f), 2.4f));
            s.mark = Mark(s.transform, angle, Half);
            s.Draw(0f);
            return s;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
            => p.magnitude > 0.45f && (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Max(0.45f, p.magnitude)).magnitude < Half + hull;

        protected override void Draw(float dt)
        {
            // Point: just outside the ring while it waits, drawn back a little, then through to near the middle.
            float r = Age < WarnTime ? Mathf.Lerp(16f, 9.6f, Tunnel.EaseOut(Warned01 * 1.6f)) + 1.1f * Mathf.Clamp01((Warned01 - 0.75f) * 4f)
                : Live ? Mathf.Lerp(10f, 3.6f, (Age - WarnTime) / 0.05f) : Mathf.Lerp(3.6f, 20f, Left01);
            needle.localPosition = Tunnel.Ring(angle) / Tunnel.RingRadius * r + new Vector3(0f, 0f, -0.3f);
            mark.enabled = Age < WarnTime && Blink;
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 0.9f, 1.5f); Juice.I.Shake(0.15f); }
    }

    /// <summary>
    /// The Weaver's web. Its knots are tied one after another, ahead of the ring; opposite an uncut knot the ship is caught
    /// up and flies slow. When it is done it reddens and is drawn tight, back through the ring: an uncut knot, and every
    /// strand between two of them, kills. Shoot a knot and it is gone.
    /// </summary>
    public sealed class KillWeb : Hazard
    {
        const float Ahead = 6.5f, Pull = 30f, Share = 0.45f;
        sealed class Knot { public float Angle, Born; public int Hp = 12; public Transform T; public MeshRenderer R; public bool Up => Hp > 0; }
        /// <summary>From knot A's bearing to knot B's, each end so far out from the middle, in ring radii.</summary>
        sealed class Strand { public Knot A, B; public float Ra, Rb; public Transform T; public MeshRenderer R; }

        readonly List<Knot> knots = new List<Knot>();
        readonly List<Strand> strands = new List<Strand>();
        float age, done, half, turn, z = Ahead, was;
        bool known, tight, snapped;
        Color color;

        public static KillWeb Create(Transform parent, int count, float first, float turn, float every, float wait, Color color)
        {
            var go = new GameObject("Kill Web");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<KillWeb>();
            w.turn = turn; w.color = color; w.done = count * every + wait; w.half = count > 6 ? 0.25f : 0.28f;
            Mesh grapnel = Grapnel();
            for (int i = 0; i < count; i++)
            {
                var n = new Knot { Angle = first + Place(i, count) * Tunnel.TwoPi / count, Born = i * every + 0.2f };
                n.T = Smith.Node(go.transform, "Knot");
                n.R = MeshKit.Child(n.T, "Knot", MeshKit.Ico(0.24f, 1), Look.Glow(color, 1.7f), new Vector3(0f, 0f, -0.2f), Vector3.zero).GetComponent<MeshRenderer>();
                MeshKit.Child(n.T, "Grapnel", grapnel, Smith.Plate(new Color(0.34f, 0.38f, 0.46f), 1.4f), Vector3.zero, Vector3.zero);
                w.knots.Add(n);
            }
            // A spoke from each knot to the hub, and one line spun outward across them, twice round. A cut knot takes its spoke and the
            // spiral either side of it. All of it is well inside the ring: on the ring only the knots themselves are in your way.
            var round = new Knot[count];
            for (int i = 0; i < count; i++) round[Place(i, count)] = w.knots[i];
            foreach (Knot n in round) w.strands.Add(w.Tie(n, n, 1f, 0.1f));
            for (int j = 0; j < count * 2; j++)
                w.strands.Add(w.Tie(round[j % count], round[(j + 1) % count], Mathf.Lerp(0.12f, 0.6f, j / (count * 2f)), Mathf.Lerp(0.12f, 0.6f, (j + 1) / (count * 2f))));
            w.Draw();
            return w;
        }

        /// <summary>Which corner is tied i-th: it works to and fro across the tunnel, never to the one next door.</summary>
        public static int Place(int i, int count) => count == 6 ? i / 2 + i % 2 * 3 : i * 3 % count;

        /// <summary>What a knot is hung on: a clamp: a heavy collar on four jointed legs, each ending in a spike.</summary>
        static Mesh Grapnel()
        {
            var s = new Sculpt();
            for (int k = 0; k < 6; k++) s.Beam(Around.At(k * Mathf.PI / 3f, 0.52f), Around.At((k + 1) * Mathf.PI / 3f, 0.52f), 0.28f);
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f;
                Vector3 knee = Around.At(a, 0.8f, -0.3f);
                s.Beam(Around.At(a, 0.5f), knee, 0.2f);
                s.Tube(new[] { knee, Around.At(a, 0.98f, 0.05f), Around.At(a, 1.08f, 0.6f) }, new[] { 0.15f, 0.11f, 0f }, 5);
            }
            return s.Done("grapnel");
        }

        Strand Tie(Knot a, Knot b, float ra, float rb)
        {
            var s = new Strand { A = a, B = b, Ra = ra, Rb = rb };
            s.R = MeshKit.Child(transform, "Strand", MeshKit.Box(a == b ? new Vector3(1f, 0.11f, 0.11f) : new Vector3(1f, 0.07f, 0.07f)), Look.Glow(color, 1.7f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            s.T = s.R.transform;
            return s;
        }

        void Draw()
        {
            float r = Tunnel.ConeRadius(Mathf.Max(0f, z));
            Vector3 At(Knot n, float so) => Tunnel.Ring(n.Angle) / Tunnel.RingRadius * (r * so) + new Vector3(0f, 0f, z);
            foreach (Knot n in knots)
            {
                float k = Mathf.Clamp01((age - n.Born) / 0.25f);
                n.T.localPosition = Tunnel.Ring(n.Angle) / Tunnel.RingRadius * r + new Vector3(0f, 0f, z);
                n.T.localRotation = Quaternion.Euler(0f, 0f, n.Angle * Mathf.Rad2Deg);
                n.T.localScale = Vector3.one * (n.Up ? k * (knots.Count > 6 ? 0.75f : 0.92f) : 0f);
            }
            foreach (Strand s in strands)
            {
                // Paid out from one knot to the next as the spider goes; from a cut knot it hangs loose and is gone.
                float from = Mathf.Max(s.A.Born, s.B.Born) - 0.35f, k = s.A.Up && s.B.Up ? Mathf.Clamp01((age - from) / 0.35f) : 0f;
                s.T.localScale = new Vector3(0f, 1f, 1f);
                if (k <= 0f) continue;
                bool first = s.A.Born <= s.B.Born;
                Vector3 a = first ? At(s.A, s.Ra) : At(s.B, s.Rb), b = first ? At(s.B, s.Rb) : At(s.A, s.Ra), to = Vector3.Lerp(a, b, k);
                s.T.localPosition = (a + to) * 0.5f;
                s.T.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                s.T.localScale = new Vector3((to - a).magnitude, tight ? 1.7f + 0.5f * Mathf.Sin(age * 40f) : 1f, 1f);
            }
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            foreach (Knot n in knots) n.Angle += (tight ? 0f : turn) * dt;
            if (!tight && age > done - 1.1f)
            {
                tight = true;       // a second's notice, and it stops turning
                foreach (Strand s in strands) s.R.sharedMaterial = Look.Glow(new Color(1f, 0.12f, 0.12f), 2.4f);
                foreach (Knot n in knots) n.R.sharedMaterial = Look.Glow(new Color(1f, 0.12f, 0.12f), 2.2f);
                AudioHub.I.Play(Sfx.Warning, 0.6f, 1.1f);
            }
            if (age > done)
            {
                if (!snapped) { snapped = true; AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.8f); Juice.I.Shake(0.3f); }
                z -= Pull * dt;
                if (Cross(game, z, 0.7f) == Pass.Cleared) game.AddScore(400, game.Player.Position);
            }
            else Catch(dt, game.Player);
            Draw();
            if (z < -14f) Remove();
        }

        void Catch(float dt, PlayerShip ship)
        {
            if (!ship.Alive || ship.Rolling || dt <= 0f) { known = false; return; }
            bool caught = false;
            foreach (Knot n in knots) caught |= n.Up && age > n.Born + 0.25f && Mathf.Abs(Tunnel.Delta(n.Angle, ship.Angle)) < half;
            if (caught && known)
            {
                ship.Drift(Mathf.Clamp(Tunnel.Delta(was, ship.Angle) / dt * (Share - 1f), -6f, 6f), dt);
                if (Random.value < 0.25f) Effects.I.Sparkle(ship.Position, color, 1);
            }
            was = ship.Angle;
            known = true;
        }

        protected override bool Touches(Vector2 p, float hull)
        {
            foreach (Knot n in knots) if (n.Up && p.magnitude > 0.75f && Mathf.Abs(Tunnel.Delta(n.Angle, Mathf.Atan2(p.y, p.x))) < half + hull * 0.5f) return true;
            if (p.magnitude > 0.8f) return false;
            foreach (Strand s in strands)       // rolling through it
            {
                if (!s.A.Up || !s.B.Up) continue;
                Vector2 a = new Vector2(Mathf.Cos(s.A.Angle), Mathf.Sin(s.A.Angle)) * s.Ra, b = new Vector2(Mathf.Cos(s.B.Angle), Mathf.Sin(s.B.Angle)) * s.Rb, d = b - a;
                if ((p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude < hull) return true;
            }
            return false;
        }

        public override bool Threatens(float angle, float within)
        {
            float lands = done + (Ahead - 0.7f) / Pull - age;
            return lands < within && lands > -0.2f && Touches(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), HullHalf / Tunnel.RingRadius + 0.02f);
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (prevZ > z || zz < z || age > done) return false;
            foreach (Knot n in knots)
            {
                if (!n.Up || age < n.Born || Mathf.Abs(Tunnel.Delta(n.Angle, angle)) > 0.17f) continue;
                n.Hp -= damage;
                Effects.I.Sparks(n.T.position, Color.white, 2);
                AudioHub.I.Play(Sfx.Hit, 0.35f, 1.5f);
                if (n.Up) return true;
                Vfx.I.Fireball(n.T.position, 0.8f, color);
                AudioHub.I.Play(Sfx.Flick, 0.9f, 1.4f);
                game.AddScore(200, n.T.position);
                return true;
            }
            return false;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>
    /// Stage 39: an alien siege gunship seen from her bow. Twelve long cannon ride a great toothed ring that turns on a bearing round her nose;
    /// behind it a circle of intake vanes breathes the wind in, and a banded pressure chamber hangs under her keel. She fires in sequence
    /// round the ring, low to high, each barrel a solid column of air; at the top the ring jams between two notches and the chamber gapes.
    /// Once that has burst she fires from both sides at once, and the bearing is what is open while she is stuck.
    /// </summary>
    public sealed class Howler : KitBoss
    {
        static readonly Color Air = new Color(0.74f, 0.7f, 0.9f), Seam = new Color(1f, 0.55f, 0.08f);
        const float Beneath = -Mathf.PI * 0.5f, Step = Tunnel.TwoPi / 12f, Rim = 2.9f, Warned = 1.05f;
        const int Vanes = 16;

        /// <summary>A cannon: a sleeve fixed to the ring, and a barrel that runs back in it.</summary>
        sealed class Gun { public Transform Mount, Slide, Muzzle; public MeshRenderer Glow; public Skeleton.Spring Kick; public float Charge, Fired; public bool Gone; }

        readonly Gun[] guns = new Gun[12];
        readonly Skeleton.Hinge[] vanes = new Skeleton.Hinge[Vanes], doors = new Skeleton.Hinge[2], brakes = new Skeleton.Hinge[4];
        readonly Transform[] bands = new Transform[5];
        Skeleton.Float frame, tank;
        Skeleton.Spring drum;
        Transform ship, wheel, turbine, backlight, hoses;
        Material iron, dark, red, bronze;
        Part chamber;
        Timed stuck;
        float turnTo, spun, swell, breath, tip;
        int notch, rounds;
        bool jammed;

        protected override float Uptime => 0.27f;
        protected override bool HullTurns => false;

        /// <summary>The twelve places on the ring, the lowest note at the left, then over the top. Which gun stands at each changes as she turns.</summary>
        static float PlaceAngle(int i) => Mathf.PI - i * Step;
        Gun At(int place) => guns[((place - notch) % 12 + 12) % 12];

        protected override void Build()
        {
            Body.Radius = R * 0.72f;
            iron = Smith.Plate(new Color(0.27f, 0.27f, 0.31f), 2.8f);
            dark = Smith.Plate(new Color(0.12f, 0.115f, 0.135f), 2.4f);
            red = Smith.Plate(new Color(0.3f, 0.085f, 0.06f), 3f);
            bronze = Smith.Plate(new Color(0.32f, 0.22f, 0.14f), 2f);
            backlight = Around.Backlight(Hull, new Color(1f, 0.45f, 0.5f), 0.42f, R * 3.8f);
            ship = Smith.Node(Hull, "Gunship", new Vector3(0f, 1.2f, 0f));
            ship.localRotation = Quaternion.Euler(-6f, 9f, 0f);
            BuildShip();
            wheel = Smith.Node(ship, "Gun Ring", new Vector3(0f, 0f, -1.2f));
            BuildWheel();
            for (int i = 0; i < 12; i++) BuildGun(i);
            BuildVanes();
            BuildChamber();
            frame = Bones.Hang(ship, 0.55f, 0.6f);
            frame.Breath = 0.16f; frame.Roll = 0.9f;
            Heart("Hub", 60, Seam, 0.8f, -2.1f);
            Ride(Core, Smith.Node(ship, "Hub Seat", new Vector3(0f, 0f, -2.35f)));
            Guard(stuck = new Timed(4f), chamber, Core);
        }

        /// <summary>The warship she was: a long broad hull behind the ring, with a dorsal bridge, and brake flaps on her flanks that bite when she fires.</summary>
        void BuildShip()
        {
            Transform h = Smith.Node(ship, "Hull", new Vector3(0f, 1.1f, 6.2f));
            h.localRotation = Quaternion.Euler(0f, 180f, 0f);
            if (Fleet.Make(h, "VoidWhale", 2, Livery.Red, 15f, 1.6f) == null)
            {
                Smith.Of("VoidWhale_Main_Body", red).Fill(8f, 3.6f, 9f).Put(h);
                Smith.Of("VoidWhale_Main_End", dark).Fill(7f, 3.2f, 4f).Put(h, new Vector3(0f, 0f, 5.4f));
                Smith.Of("VoidWhale_Parts_Bridge", iron).Fill(4f, 1.7f, 3.4f).Put(h, new Vector3(0f, 2.3f, 1f));
                for (int s = -1; s <= 1; s += 2) Smith.Of("VoidWhale_Parts_Thruster", dark).Fill(2.2f, 2.2f, 5f).Put(h, new Vector3(s * 3.4f, 0f, -5f));
                Kitbash.Join(h);
            }
            Transform b = Smith.Node(ship, "Bearing");
            Smith.Bit(b, "Trunnion", Foundry.Lathe("howler trunnion", 20, new Vector2(3f, 1.5f), new Vector2(1.6f, 1.95f), new Vector2(0.4f, 1.9f), new Vector2(0.2f, 1.6f), new Vector2(-1.4f, 1.45f), new Vector2(-1.5f, 1.2f), new Vector2(-1.9f, 1.15f), new Vector2(-2.1f, 0.95f), new Vector2(-1.7f, 0.8f), new Vector2(-1.5f, 0f)), dark);
            for (int k = 0; k < 8; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.25f;
                Smith.Of("SpaceExcalibur_Tiny_Thrusters", iron).Fill(0.8f, 0.5f, 1.5f).Put(b, Around.At(a, 1.95f, 1.1f), new Vector3(0f, 180f, a * Mathf.Rad2Deg - 90f));
            }
            Kitbash.Join(b);
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 * 2 - 1, y = i < 2 ? 1.6f : -0.7f;
                Transform f = Smith.Node(ship, "Brake", new Vector3(s * 3.3f, y, 3.4f));
                f.localRotation = Quaternion.Euler(0f, 0f, s * (i < 2 ? -62f : -112f));
                Smith.Of("VoidWhale_Parts_Fin", i < 2 ? red : dark).Fill(0.45f, 3.6f, 3f).Pivot(0f, -1f, 0f).Put(f, Vector3.zero, new Vector3(0f, 180f, 0f));
                Smith.Of("StriderOx_Support", iron).Fill(1.1f, 0.6f, 2f).Put(f, new Vector3(0f, 0.1f, 0f));
                Kitbash.Join(f);
                brakes[i] = Bones.Bend(f, Vector3.right, -34f, 34f, 1.6f, 0.6f);
            }
        }

        void BuildWheel()
        {
            Transform w = Smith.Node(wheel, "Frame");
            Mesh rim = Foundry.Hull("howler rim", Smith.Rib(-0.95f, 0.7f, 1f, 0.2f), Smith.Rib(-0.7f, 0.95f, 1.35f, 0.28f), Smith.Rib(0.7f, 0.95f, 1.35f, 0.28f), Smith.Rib(0.95f, 0.7f, 1f, 0.2f));
            for (int k = 0; k < 12; k++)
            {
                float a = (k + 0.5f) * Step;
                // Each length of the ring lies along it: the hull's z is round the rim, its y outward.
                Vector3 round = Around.At(a + Mathf.PI * 0.5f, 1f), outward = Around.At(a, 1f);
                Smith.Bit(w, "Rim", rim, k % 2 == 0 ? iron : dark, Around.At(a, Rim), Quaternion.LookRotation(round, outward).eulerAngles);
                Smith.Of("SpaceSphinx_ShieldPlate", k % 2 == 0 ? red : iron).Fill(1.1f, 0.4f, 1.3f).Put(w, Around.At(a, Rim + 0.1f, -0.6f), Quaternion.LookRotation(round, Vector3.back).eulerAngles);
                for (int e = 0; e < 2; e++)          // the teeth the drive turns it by, raked like a saw's
                {
                    float at = a + (e - 0.5f) * Step * 0.5f;
                    Smith.Bit(w, "Tooth", Foundry.Hull("howler tooth", Smith.Rib(0f, 0.4f, 0.55f, 0.08f), Smith.Rib(0.55f, 0.28f, 0.34f, 0.06f, 0.12f), Smith.Rib(0.8f, 0.16f, 0.12f, 0.03f, 0.2f)), bronze, Around.At(at, Rim + 0.55f, 0.35f), Quaternion.LookRotation(Around.At(at, 1f), Vector3.forward).eulerAngles);
                }
            }
            for (int k = 0; k < 6; k++)              // six forked spokes from the bearing
            {
                float a = k * Mathf.PI / 3f;
                Quaternion lie = Quaternion.LookRotation(Around.At(a, 1f), Vector3.back);
                Smith.Of("StriderOx_Arm", k % 2 == 0 ? iron : dark).Fill(0.5f, 0.9f, 2f).Put(w, Around.At(a, 2.15f, -0.1f), lie.eulerAngles);
                for (int s = -1; s <= 1; s += 2) Smith.Bit(w, "Brace", Foundry.Rod("howler brace" + k + s, 6, 0.11f, 0.11f, Around.At(a, 1.6f, -0.3f), Around.At(a + s * 0.26f, 2.6f, -0.2f)), bronze);
            }
            Smith.Bit(w, "Race", Foundry.Lathe("howler race", 24, new Vector2(0.5f, 1.5f), new Vector2(0.5f, 1.85f), new Vector2(-0.35f, 1.85f), new Vector2(-0.5f, 1.65f), new Vector2(-0.35f, 1.46f)), bronze);
            Kitbash.Join(w);
            // What the wind turns: eleven curved blades round the hub, inside the race.
            turbine = Smith.Node(ship, "Turbine", new Vector3(0f, 0f, -1.75f));
            for (int k = 0; k < 11; k++)
            {
                Transform b = Smith.Node(turbine, "Blade");
                b.localRotation = Quaternion.Euler(0f, 0f, k * 360f / 11f);
                Smith.Bit(b, "Foil", Foundry.Sheet("howler foil", 5, 2, (u, v) => new Vector3(0.85f + 0.75f * u, (v - 0.5f) * 0.42f + 0.22f * u * u, (0.5f - v) * (0.5f - 0.25f * u)), (u, v) => 0.05f), iron);
            }
            Kitbash.Join(turbine);
        }

        /// <summary>The lower its note, the longer the gun: breech block, sleeve and recoil rods on the ring, the hooped barrel sliding in them.</summary>
        void BuildGun(int i)
        {
            float a = PlaceAngle(i), len = 5.3f - 0.17f * i;
            var g = guns[i] = new Gun();
            Transform m = g.Mount = Smith.Node(wheel, "Gun", Around.At(a, Rim + 0.05f, -0.4f));
            m.localRotation = Quaternion.LookRotation(Vector3.back + Around.At(a, 0.37f), Around.At(a, 1f));       // down the tunnel at you, splayed
            Smith.Of("SpaceExcalibur_Body_03", i % 2 == 0 ? red : iron).Fill(1.25f, 1.2f, 1.7f).Put(m, new Vector3(0f, 0f, 0.1f));
            Smith.Bit(m, "Sleeve", Foundry.Lathe("howler sleeve", 14, new Vector2(0.7f, 0.64f), new Vector2(1f, 0.72f), new Vector2(1.9f, 0.66f), new Vector2(2.1f, 0.74f), new Vector2(2.3f, 0.74f), new Vector2(2.35f, 0.52f), new Vector2(1.9f, 0.48f)), dark);
            for (int s = -1; s <= 1; s += 2)
            {
                Smith.Bit(m, "Recoil Rod", Foundry.Rod("howler recoil", 6, 0.1f, 0.1f, new Vector3(0f, 0f, 0.3f), new Vector3(0f, 0f, 2.5f)), bronze, new Vector3(s * 0.62f, 0.4f, 0f));
                Smith.Of("SpaceExcalibur_Something", dark).Fill(0.35f, 0.4f, 1.3f).Mirror(s < 0).Put(m, new Vector3(s * 0.72f, -0.1f, 0.9f));
            }
            Smith.Of("SpaceSphinx_PipeSec", bronze).Fill(0.22f, 0.6f, 1.2f).Put(m, new Vector3(0f, 0.72f, 0.6f));
            Transform t = g.Slide = Smith.Node(m, "Barrel", new Vector3(0f, 0f, 1.6f));
            float l = len - 1.6f;
            Smith.Bit(t, "Tube", Foundry.Lathe("howler tube" + i, 14, new Vector2(0f, 0.44f), new Vector2(l - 1.1f, 0.38f), new Vector2(l - 1f, 0.5f), new Vector2(l - 0.75f, 0.52f), new Vector2(l - 0.6f, 0.42f), new Vector2(l - 0.35f, 0.46f), new Vector2(l, 0.68f), new Vector2(l, 0.56f), new Vector2(l - 0.4f, 0.34f), new Vector2(l - 1.3f, 0.3f), new Vector2(l - 1.3f, 0f)), iron);
            for (int k = 0; k < 3; k++) Smith.Bit(t, "Hoop", Foundry.Lathe("howler hoop", 14, new Vector2(-0.12f, 0.4f), new Vector2(-0.08f, 0.54f), new Vector2(0.08f, 0.54f), new Vector2(0.12f, 0.4f)), bronze, new Vector3(0f, 0f, 0.95f + k * (l - 2.3f) * 0.5f));
            for (int k = 0; k < 4; k++) Smith.Bit(t, "Claw", Foundry.Rod("howler claw", 6, 0.12f, 0f, new Vector3(0f, 0.55f, -0.5f), new Vector3(0f, 0.82f, 0f), new Vector3(0f, 0.72f, 0.55f)), dark, new Vector3(0f, 0f, l), new Vector3(0f, 0f, 45f + 90f * k));
            g.Glow = Smith.Bit(t, "Charge", MeshKit.Prism(14, 0.3f, 0.05f), Look.Glow(Air, 0.3f), new Vector3(0f, 0f, l - 1.24f)).GetComponent<MeshRenderer>();
            g.Muzzle = Smith.Node(t, "Muzzle", new Vector3(0f, 0f, l + 0.2f));
            Kitbash.Join(t, g.Glow.transform);
            Kitbash.Join(m, t);
        }

        /// <summary>The intake behind the guns: sixteen shutters that stand open to draw breath and close as the pressure comes up.</summary>
        void BuildVanes()
        {
            Transform intake = Smith.Node(ship, "Intake", new Vector3(0f, 0f, 1.15f));
            Transform ring = Smith.Node(intake, "Duct");
            Smith.Bit(ring, "Lip", Foundry.Lathe("howler duct", 24, new Vector2(1.6f, 3.4f), new Vector2(0f, 4.15f), new Vector2(-0.35f, 4.1f), new Vector2(-0.3f, 3.85f), new Vector2(1.2f, 3.1f)), red);
            for (int k = 0; k < 8; k++) Smith.Of("VoidWhale_Main_Corner", k % 2 == 0 ? iron : dark).Fill(1.3f, 0.7f, 1.6f).Put(ring, Around.At((k + 0.5f) * Mathf.PI * 0.25f, 4.05f, 0.5f), new Vector3(0f, 180f, (k + 0.5f) * 45f - 90f));
            Kitbash.Join(ring);
            for (int k = 0; k < Vanes; k++)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / Vanes;
                Transform v = Smith.Node(intake, "Vane", Around.At(a, 1.95f, 0.1f));
                v.localRotation = Quaternion.LookRotation(Around.At(a, 1f), Vector3.back);
                Smith.Bit(v, "Shutter", Foundry.Hull("howler shutter", Smith.Rib(0f, 0.72f, 0.1f, 0.03f), Smith.Rib(0.9f, 1.05f, 0.14f, 0.05f), Smith.Rib(1.9f, 1.4f, 0.1f, 0.03f)), k % 2 == 0 ? iron : bronze);
                vanes[k] = Bones.Bend(v, Vector3.forward, 0f, 82f, 2.2f, 0.7f);
            }
        }

        /// <summary>The pressure chamber: a banded vessel on struts beneath her, hoses up to the bearing, and in its nose a seam between two thick doors.</summary>
        void BuildChamber()
        {
            Transform on = Smith.Node(ship, "Chamber", new Vector3(0f, -5.9f, -3.6f));      // low and well forward, where no muzzle can hide it
            on.localScale = Vector3.one * 0.88f;
            Transform t = Smith.Node(on, "Vessel");
            Smith.Bit(t, "Shell", Foundry.Lathe("howler vessel", 16, new Vector2(0.4f, 1.1f), new Vector2(-0.3f, 1.28f), new Vector2(-0.35f, 1.6f), new Vector2(0.2f, 1.78f), new Vector2(3.6f, 1.78f), new Vector2(4.6f, 1.2f), new Vector2(5f, 0f)), dark);
            for (int s = -1; s <= 1; s += 2)
            {
                Smith.Of("StriderOx_Thruster", red).Fill(0.9f, 1.4f, 3f).Mirror(s < 0).Put(t, new Vector3(s * 1.85f, 0.1f, 1.8f), new Vector3(0f, 180f, s * 12f));
                Smith.Of("VoidWhale_Parts_Fin", iron).Fill(0.3f, 1.7f, 2.2f).Pivot(0f, -1f, 0f).Put(t, new Vector3(s * 0.9f, -1.3f, 2.6f), new Vector3(0f, 180f, s * -150f));
            }
            Kitbash.Join(t);
            for (int k = 0; k < bands.Length; k++)
                bands[k] = Smith.Bit(on, "Band", Foundry.Lathe("howler band", 16, new Vector2(-0.24f, 1.7f), new Vector2(-0.18f, 1.98f), new Vector2(0.18f, 1.98f), new Vector2(0.24f, 1.7f)), k % 2 == 0 ? bronze : iron, new Vector3(0f, 0f, 0.35f + 0.78f * k));
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                Transform d = Smith.Node(on, "Door", new Vector3(s * 1.35f, 0f, -0.4f));
                Smith.Bit(d, "Leaf", Foundry.Sheet("howler door" + s, 6, 6, (u, v) =>
                {
                    float h = Mathf.Lerp(0.55f, 1.25f, Mathf.Sin(u * Mathf.PI * 0.5f));
                    return new Vector3(-s * 1.32f * u, (v - 0.5f) * 2f * h, -0.62f * Mathf.Sin(u * 1.5f) * (1f - 0.35f * (v - 0.5f) * (v - 0.5f) * 4f));
                }, (u, v) => 0.2f), red);
                for (int k = -1; k <= 1; k++) Smith.Bit(d, "Rib", Foundry.Rod("howler door rib" + s, 6, 0.13f, 0.09f, Vector3.zero, new Vector3(-s * 0.6f, 0f, -0.46f), new Vector3(-s * 1.24f, 0f, -0.7f)), bronze, new Vector3(0f, k * 0.62f, 0f));
                Kitbash.Join(d);
                doors[i] = Bones.Bend(d, new Vector3(0f, -s, 0f), -2f, 118f, 1.5f, 0.55f);
            }
            chamber = WeakPoint("Pressure Chamber", Beneath, 0.6f, 48, Seam, 0.78f, -1.6f);
            Ride(chamber, Smith.Node(on, "Seam", new Vector3(0f, 0f, -0.15f)));
            Lamp(chamber.T, Foundry.Lathe("howler seam", 16, new Vector2(-0.42f, 0f), new Vector2(-0.3f, 0.5f), new Vector2(0f, 0.95f), new Vector2(0.3f, 1.08f), new Vector2(0.4f, 0f)), Vector3.zero);
            for (int k = 0; k < 3; k++) Smith.Bit(on, "Baffle", Foundry.Rod("howler baffle", 6, 0.08f, 0.08f, new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, -0.44f), new Vector3(1f, 0f, 0f)), dark, new Vector3(0f, (k - 1) * 0.5f, -0.2f));
            tank = Bones.Hang(on, 1.1f, 0.6f);
            tank.Breath = 0.05f; tank.Roll = 0.6f;
            // Struts and hoses, on the ship: the vessel works against them as it fills.
            hoses = Smith.Node(ship, "Struts");
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 high = new Vector3(s * 1.3f, -1.5f, 3f), low = new Vector3(s * 0.9f, -4.8f, -0.9f);
                Smith.Of("VoidWhale_Parts_Arm", iron).Fill(0.8f, 1f, 5.4f).Put(hoses, (high + low) * 0.5f, Quaternion.LookRotation(low - high, Vector3.forward).eulerAngles);
                for (int k = 0; k < 2; k++) Smith.Bit(hoses, "Hose", Foundry.Rod("howler hose" + s + k, 9, 0.32f - 0.1f * k, 0.28f - 0.1f * k, new Vector3(s * (1f + 0.35f * k), -4.9f, -1.6f + 0.6f * k), new Vector3(s * (2.7f + 0.5f * k), -4.4f, 0f), new Vector3(s * (3f + 0.5f * k), -2.4f, 1f), new Vector3(s * 1.5f, -0.6f, 1f)), k == 0 ? dark : bronze);
            }
            Kitbash.Join(hoses);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            bool both = Halved && rounds++ % 2 == 0;
            Warn();
            yield return Load();
            if (both)
            {
                // Both sides from the left, over and under, meeting on the right: wait there, and roll back to where they began.
                for (int i = 0; i < 6; i++) { Blow(i); Blow(11 - i); yield return Wait(0.5f); }
            }
            else
            {
                float beat = Halved ? 0.32f : 0.38f;
                for (int i = 0; i < 12; i++) { Blow(i); yield return Wait(beat); }
            }
            yield return Wait(Warned - 0.3f);
            // Jammed: she tries to turn, the ring catches between two notches, and the seam (or the hub, once that has gone) lies open.
            jammed = true;
            turnTo -= 11f;
            AudioHub.I.Play(Sfx.Hit, 1f, 0.4f);
            Juice.I.Shake(0.25f);
            frame.Kick(Vector3.zero, new Vector3(0f, 0f, -30f));
            stuck.Show(3.7f);
            yield return Wait(1f);
            for (int i = 0; i < (Halved ? 3 : 2); i++)
            {
                Gun g = At(Facing());
                AudioHub.I.Play(Sfx.Flick, 0.7f, 0.8f);
                g.Charge = 0.3f;
                yield return Wait(0.5f);
                g.Charge = 0f;
                yield return AimedBurst(() => { g.Kick.Speed -= 5f; g.Fired = 1f; return g.Muzzle.position; }, 2, 0.16f, 14f);
                yield return Wait(0.35f);
            }
            yield return Wait(0.3f);
            // She breaks free with three barrels at once, one of them yours.
            jammed = false;
            turnTo += 11f;
            AudioHub.I.Play(Sfx.Hit, 1f, 0.7f);
            yield return Wait(0.35f);
            int yours = Facing();
            for (int i = 0; i < 3; i++) Blow((yours + i * 4) % 12);
            yield return Wait(1.9f);
        }

        /// <summary>The place on the ring nearest the ship.</summary>
        int Facing() => Mathf.RoundToInt(Mathf.Repeat(Mathf.PI - G.Player.Angle, Tunnel.TwoPi) / Step) % 12;

        /// <summary>A breath in, and the ring goes round three notches: back a little against its drive, then over.</summary>
        IEnumerator Load()
        {
            breath = 1f;
            for (int k = 0; k < 3; k++)
            {
                turnTo += 5f;
                yield return Wait(0.16f);
                turnTo -= 35f;
                notch = (notch + 1) % 12;
                AudioHub.I.Play(Sfx.Flick, 0.8f, 0.5f + 0.08f * k);
                yield return Wait(0.2f);
            }
            yield return Wait(0.25f);
            breath = 0f;
        }

        void Blow(int place)
        {
            Gun g = At(place);
            G.AddHazard(AirColumn.Create(G.HazardRoot, () => g.Muzzle.position, PlaceAngle(place), Warned, 0.42f, Air));
            StartCoroutine(Fire(g, place));
        }

        IEnumerator Fire(Gun g, int place)
        {
            g.Charge = 0.01f;
            yield return Wait(Warned);
            g.Charge = 0f; g.Fired = 1f;
            g.Kick.Speed -= 20f;
            tip = 1f;
            Vector3 push = Around.At(PlaceAngle(place), 1f);
            frame.Kick(new Vector3(-push.x * 0.5f, -push.y * 0.5f, 1.6f), new Vector3(push.y * 9f, push.x * 9f, 0f));
            Effects.I.Muzzle(g.Muzzle.position, Air, 1.2f);
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.45f * Mathf.Pow(2f, place / 12f * 1.5f));
        }

        protected override void OnPartDestroyed(Part p)
        {
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.4f);
            foreach (Skeleton.Hinge d in doors) { d.Limp = true; d.Droop = 100f; d.Kick(500f); }
            tank.Limp = true; tank.Lean = new Vector3(9f, 0f, -13f);
            tank.Kick(new Vector3(0f, -4f, 0f), new Vector3(60f, 0f, -90f));
            Vfx.I.Fireball(PartPos(p), 2.2f, Seam);
            Juice.I.Shake(0.6f);
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.6f); }

        /// <summary>Half gone: every barrel glows at the hoops, and two shutters and a brake hang loose.</summary>
        protected override void OnHalved()
        {
            Material hot = Skins.Of(Surface.Plate, new Color(0.34f, 0.09f, 0.05f), 2f, 0.9f, new Color(0.8f, 0.14f, 0.03f));
            foreach (Gun g in guns)
                foreach (MeshRenderer r in g.Slide.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial == bronze) r.sharedMaterial = hot;
            for (int k = 0; k < 2; k++) { vanes[3 + k * 6].Limp = true; vanes[3 + k * 6].Droop = 64f; }
            brakes[2].Limp = true; brakes[2].Droop = 26f;
        }

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying, open = stuck.Open(Core) && !dying;
            Around.Fade(backlight, CurrentZ - Z);
            if (!dying) CoreOpen = !chamber.Alive && open;
            drum.Tick(turnTo + (jammed ? 1.4f * Mathf.Sin(FightTime * 47f) * Mathf.PerlinNoise(FightTime * 3f, 1f) : 0f), 3.4f, 0.55f, dt);
            wheel.localRotation = Quaternion.Euler(0f, 0f, drum.At);
            tip = Mathf.MoveTowards(tip, 0f, dt * 1.6f);
            spun += dt * (jammed ? 60f : 210f + 260f * breath);
            turbine.localRotation = Quaternion.Euler(0f, 0f, -spun);
            if (!dying) frame.Lean = new Vector3(-3f * breath + 2.5f * tip, 0f, 0f);
            // The chamber fills through the sequence, strains while she is stuck, and sags when it is spent.
            swell = Mathf.MoveTowards(swell, open ? 1f : jammed ? 0.8f : breath > 0f ? 0.6f : 0.15f, dt * (open ? 2.5f : 0.7f));
            for (int k = 0; k < bands.Length; k++)
                bands[k].localScale = Vector3.one * (1f + 0.05f * swell + (open ? 0.018f * Mathf.Sin(FightTime * 21f - k) : 0f)) + Vector3.forward * 0.12f * swell;
            foreach (Skeleton.Hinge d in doors) d.Aim = open ? 96f : 5f * swell;
            for (int k = 0; k < Vanes; k++) vanes[k].Aim = breath > 0f ? 68f : 8f + 12f * tip + 3f * Mathf.Sin(FightTime * 1.4f - k * 0.4f);
            for (int i = 0; i < 4; i++) brakes[i].Aim = (i < 2 ? -1f : 1f) * (4f + 20f * tip + 12f * breath);
            foreach (Gun g in guns)
            {
                g.Fired = Mathf.MoveTowards(g.Fired, 0f, dt * 2.4f);
                if (g.Charge > 0f) g.Charge = Mathf.Min(1f, g.Charge + dt / Warned);
                g.Kick.Tick(-0.35f * g.Charge * g.Charge, 2.6f, 0.75f, dt);
                g.Slide.localPosition = new Vector3(0f, 0f, 1.6f + Mathf.Clamp(g.Kick.At, -1.2f, 0.15f));
                if (State != St.Intro) Look.Fade(g.Glow, Color.Lerp(Air * (0.25f + 0.9f * g.Charge), Seam * 2f, g.Fired), Color.black, 0.999f);
            }
        }

        /// <summary>The pressure goes out of her in one long falling note: gun after gun is torn off the ring, it grinds to a stop, the
        /// chamber drops away, and the hull goes down by the bow and folds behind it.</summary>
        protected override IEnumerator Die()
        {
            jammed = false;
            foreach (Gun g in guns) g.Charge = 0f;
            for (int k = 0; k < 12; k++)
            {
                float spent = k / 11f;
                turnTo -= Mathf.Lerp(40f, 6f, spent);
                AudioHub.I.Play(Sfx.WallPass, 0.9f, Mathf.Lerp(1f, 0.3f, spent));
                AudioHub.I.Play(Sfx.Boom, 0.7f, Mathf.Lerp(1.1f, 0.5f, spent));
                Tear(guns[k * 5 % 12]);
                if (k == 5) { Vfx.I.Fireball(tank.T.position, 2.4f, Seam); Bones.Shed(tank.T, new Vector3(0.6f, -2f, -1f), 3f); }
                if (k % 3 == 2) { int v = k / 3; brakes[v].Limp = true; brakes[v].Droop = v < 2 ? -34f : 34f; }
                Juice.I.Shake(0.2f);
                yield return Wait(Mathf.Lerp(0.26f, 0.12f, spent));
            }
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.22f);
            backlight.gameObject.SetActive(false);
            foreach (Skeleton.Hinge v in vanes) { v.Limp = true; v.Droop = 70f; }
            for (float t = 0f, next = 0f; t < 1.3f; t += Time.deltaTime)
            {
                transform.rotation = Quaternion.Euler(24f * t * t, 0f, -9f * t);
                BodyAngle = Beneath; BodyOut = 0.55f * t * t;
                if (t >= next) { next += 0.25f; Vfx.I.Fireball(CentrePos + new Vector3(Random.Range(-3f, 3f), Random.Range(-0.5f, 2.5f), 2f), 1.5f, Seam); AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f); }
                yield return null;
            }
            Blast(6.5f);
        }

        /// <summary>A gun torn off its mounting, tumbling away.</summary>
        void Tear(Gun g)
        {
            if (g.Gone) return;
            g.Gone = true;
            Vfx.I.Fireball(g.Mount.position, 1.3f, Seam);
            Bones.Shed(g.Mount, g.Mount.forward * 5f + (g.Mount.position - CentrePos).normalized * 3f + Vector3.up);
        }
    }

    /// <summary>
    /// One barrel's blast: a hard column of torn air from its muzzle to its place on the ring, twisting as it comes, with broken rock carried
    /// in it. A thread of light and the mark on the ring say where it will be. It kills as far out as a wing tip could reach the rock in it,
    /// so a ship that is clear of the column is clear of all that is drawn.
    /// </summary>
    public sealed class AirColumn : Standing
    {
        const float Wide = 1.2f, Wing = 1.35f, Chip = 0.3f;       // half the column, half the ship, and the largest of the rock, metres
        static Mesh gust;
        System.Func<Vector3> muzzle;
        float angle;
        Transform line, outer, inner, thread;
        MeshRenderer mark;
        readonly Transform[] chips = new Transform[16];

        public static AirColumn Create(Transform parent, System.Func<Vector3> muzzle, float angle, float warn, float hold, Color color)
        {
            AirColumn c = New<AirColumn>(parent, "Air Column", warn, hold, true);
            c.angle = Tunnel.Wrap(angle); c.muzzle = muzzle;
            if (gust == null) gust = Gust();
            c.line = Smith.Node(c.transform, "Line");
            c.outer = MeshKit.Child(c.line, "Gust", gust, Look.Halo(color, 1.5f), Vector3.zero, Vector3.zero).transform;
            c.inner = MeshKit.Child(c.line, "Gust", gust, Look.Halo(Color.white, 1.3f), Vector3.zero, Vector3.zero).transform;
            c.thread = Blaze.Beam(c.line, "Thread", color);
            Material rock = Skins.Of(Surface.Rock, new Color(0.3f, 0.26f, 0.36f), 1f, 0.1f);
            for (int i = 0; i < c.chips.Length; i++) c.chips[i] = MeshKit.Child(c.transform, "Rock", MeshKit.Octa(0.13f, 0.2f, 0.1f), rock, Vector3.zero, Vector3.zero).transform;
            c.mark = Mark(c.transform, angle, Wide / Tunnel.RingRadius);
            c.Draw(0f);
            return c;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
            => (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))).magnitude < (Wide + Wing - HullHalf) / Tunnel.RingRadius + hull;

        // The gust meshes are every column's; only the mark is this one's own.
        protected override void OnDestroy() => MeshKit.ReleaseOwned(mark.gameObject);

        protected override void Draw(float dt)
        {
            Vector3 from = muzzle(), way = Tunnel.Ring(angle) + new Vector3(0f, 0f, -1f) - from;
            line.localPosition = from;
            line.localRotation = Quaternion.LookRotation(way);
            line.localScale = new Vector3(1f, 1f, way.magnitude);
            bool warning = Age < WarnTime;
            thread.gameObject.SetActive(warning);
            mark.enabled = warning && Blink;
            float seen = 0.02f + 0.07f * Warned01 * Warned01;
            thread.localScale = new Vector3(seen, seen, 1f);
            float w = warning ? 0f : Live ? Mathf.Lerp(0.4f, 1f, (Age - WarnTime) / 0.06f) : 1f - Left01;
            outer.gameObject.SetActive(w > 0f);
            inner.gameObject.SetActive(w > 0f);
            outer.localRotation = Quaternion.Euler(0f, 0f, Age * 420f);
            inner.localRotation = Quaternion.Euler(0f, 0f, Age * 700f + 90f);
            outer.localScale = new Vector3(Wide * w, Wide * w, 1f);
            inner.localScale = new Vector3(Wide * 0.6f * w, Wide * 0.6f * w, 1f);
            for (int i = 0; i < chips.Length; i++)
            {
                chips[i].gameObject.SetActive(Live);
                if (!Live) continue;
                float k = Mathf.Repeat(Age * (1.5f + Forms.Hash(i, 3)) + Forms.Hash(i, 1), 1f), a = i * 2.4f + Age * 9f, r = (Wide - Chip) * Mathf.Lerp(0.35f, 1f, k) * Mathf.Sqrt(Forms.Hash(i, 2));
                chips[i].localPosition = from + way * k + line.localRotation * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                chips[i].localRotation = Quaternion.Euler(Age * 300f + i * 40f, Age * 220f, i * 70f);
                chips[i].localScale = Vector3.one * (0.8f + 0.7f * Forms.Hash(i, 4));
            }
        }

        /// <summary>The kit's column shape, open-ended and drawn only as streaks winding down it, gone to nothing at both ends.</summary>
        static Mesh Gust()
        {
            const int N = 48, L = 14;
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j <= L; j++)
                for (int i = 0; i <= N; i++)
                {
                    float k = j / (float)L, a = i * Tunnel.TwoPi / N, turn = a + k * 3.5f, r = Mathf.Lerp(0.25f, 1f, k) * (1f + 0.05f * Mathf.Sin(a * 5f + k * 9f));
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, k));
                    float streak = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(turn * 7f), 2f) * 0.6f + Mathf.Pow(0.5f + 0.5f * Mathf.Sin(turn * 11f + 1f), 3f) * 0.5f;
                    c.Add(Color.white * ((0.22f + streak) * Mathf.Clamp01(k * 8f) * Mathf.Clamp01((1f - k) * 3.5f)));
                    u.Add(new Vector2(0.5f, 0.5f));
                }
            for (int j = 0; j < L; j++)
                for (int i = 0; i < N; i++) { int p = j * (N + 1) + i, q = p + N + 1; t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 }); }
            var m = new Mesh { name = "gust" };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>
    /// Stage 40: a deep survey ship, long lost, that has been listening since you left. She lies broadside to you under an armoured listening
    /// dome of hoops and hinged panes, four heavy cable booms with jointed grabs slung from her keel, and her core in a bay on her flank
    /// behind upright shutters. She tells you which way to go in Holt's voice, and swings her two leading booms that way. When she means it
    /// the shutters stand open on gold, and the gold can be broken; when the lamps along the hoops flicker blue she is lying, so go the
    /// other way.
    /// </summary>
    public sealed class Mimic : KitBoss
    {
        static readonly Color Pale = new Color(0.75f, 0.72f, 1f), Gold = new Color(1f, 0.62f, 0.1f), Blue = new Color(0.08f, 0.3f, 1f), Drive = new Color(0.45f, 0.5f, 1f);
        const int Hoops = 6, Across = 7, Booms = 4, Links = 9, Louvres = 7;
        const float Left = Mathf.PI, Right = 0f, Up = Mathf.PI * 0.5f, Down = -Mathf.PI * 0.5f, Cable = 0.92f, Size = 1.2f;

        /// <summary>A plate of the dome, hinged on the hoop ahead of it.</summary>
        sealed class Pane { public Skeleton.Hinge Lift; public int Bay, Row; public bool Gone; }

        readonly List<Pane> panes = new List<Pane>();
        readonly MeshRenderer[] lamps = new MeshRenderer[Hoops];
        readonly Transform[] hoops = new Transform[Hoops], drives = new Transform[2];
        readonly Skeleton.Chain[] booms = new Skeleton.Chain[Booms];
        readonly Skeleton.Hinge[] shutters = new Skeleton.Hinge[Louvres], claws = new Skeleton.Hinge[Booms * 3];
        readonly Skeleton.Turret[] dishes = new Skeleton.Turret[2];
        Skeleton.Float frame;
        Transform ship, bay, backlight;
        Material pale, steel, dark, brass, calm, truth, lieLight, unlit;
        Timed bared;
        bool lying, telling;
        float said, point, spoke, surge;
        int told, lit = -1;

        protected override float Uptime => 0.33f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the ship

        protected override void Build()
        {
            Body.Radius = R * 0.7f;
            pale = Smith.Plate(new Color(0.4f, 0.41f, 0.47f), 3f);
            steel = Smith.Plate(new Color(0.24f, 0.255f, 0.34f), 2.6f);
            dark = Smith.Plate(new Color(0.115f, 0.115f, 0.16f), 2.2f);
            brass = Smith.Plate(new Color(0.36f, 0.27f, 0.15f), 1.8f);
            calm = Look.Glow(Pale, 0.8f); truth = Look.Glow(Gold, 1.6f); lieLight = Look.Glow(Blue, 2.6f); unlit = Look.Lit(new Color(0.03f, 0.03f, 0.045f));
            backlight = Around.Backlight(Hull, new Color(0.5f, 0.45f, 0.95f), 0.5f, R * 4f);
            ship = Smith.Node(Hull, "Survey Ship", new Vector3(0f, 0.7f, 1f));
            // Her nose is this node's +z: she lies across you, bow to the left and a little nearer, her deck tipped to show the dome.
            Vector3 nose = new Vector3(-0.8f, -0.09f, -0.6f).normalized;
            ship.localRotation = Quaternion.LookRotation(nose, new Vector3(0f, 1f, -0.22f));
            ship.localScale = Vector3.one * Size;
            BuildHull();
            BuildDome();
            BuildBay();
            for (int i = 0; i < Booms; i++) BuildBoom(i);
            for (int i = 0; i < 2; i++) BuildDish(i);
            frame = Bones.Hang(ship, 0.45f, 0.7f);
            frame.Breath = 0.16f; frame.Roll = 0.9f;
            Guard(bared = new Timed(3f), Core);
        }

        void BuildHull()
        {
            Transform h = Smith.Node(ship, "Hull");
            if (!Smith.Ship(h, "VoidWhale", 7, Livery.Grey, 18f, 1.6f, 1.7f))
            {
                Smith.Of("VoidWhale_Main_Body", steel).Fill(4.6f, 2.6f, 13f).Put(h);
                Smith.Of("VoidWhale_Main_End", pale).Fill(4.2f, 2.4f, 4f).Put(h, new Vector3(0f, 0f, 7.4f));
                Smith.Of("VoidWhale_Parts_Bridge", dark).Fill(3f, 1.3f, 2.4f).Put(h, new Vector3(0f, 1.8f, 5f));
                Kitbash.Join(h);
            }
            // The keel the booms hang from, and two drives strapped to her quarters to carry it all.
            Transform k = Smith.Node(ship, "Keel");
            Smith.Bit(k, "Beam", Foundry.Hull("mimic keel beam", Smith.Rib(-6f, 0.6f, 0.4f, 0.12f), Smith.Rib(-5.2f, 1.3f, 0.9f, 0.28f), Smith.Rib(5.4f, 1.3f, 0.9f, 0.28f), Smith.Rib(6.6f, 0.6f, 0.4f, 0.12f)), dark, new Vector3(0f, -1.55f, 0f));
            for (int i = 0; i < 7; i++) Smith.Of("StriderOx_Support", i % 2 == 0 ? steel : brass).Fill(2.2f, 0.7f, 0.8f).Put(k, new Vector3(0f, -1.3f, -4.8f + 1.6f * i));
            for (int s = -1; s <= 1; s += 2)
            {
                Smith.Of("GalacticLeopard_Parts_Thruster", steel).Fill(1.9f, 1.9f, 4.6f).Put(k, new Vector3(s * 3.3f, 0.5f, -6.4f));
                Smith.Of("GalacticLeopard_Parts_Fender", pale).Fill(1.5f, 0.9f, 3.4f).Mirror(s < 0).Put(k, new Vector3(s * 3.4f, 1.35f, -6f));
                Smith.Of("VoidWhale_Parts_Arm", dark).Fill(0.8f, 0.7f, 3.2f).Put(k, new Vector3(s * 2.1f, 0.2f, -5f), new Vector3(0f, s * 58f, 0f));
                for (int e = 0; e < 3; e++) Smith.Bit(k, "Conduit", Foundry.Rod("mimic conduit" + s + e, 7, 0.13f, 0.13f, new Vector3(s * (0.7f + 0.25f * e), -1.3f, 5f - e), new Vector3(s * (1.5f + 0.25f * e), -1f, 3f - e), new Vector3(s * (1.5f + 0.25f * e), -1f, -3f - e * 0.5f), new Vector3(s * 0.8f, -1.3f, -5f)), e == 1 ? brass : dark);
            }
            Kitbash.Join(k);
            for (int i = 0; i < 2; i++) drives[i] = Exhaust.Make(ship, 0.62f, 4.2f, Drive, new Vector3((i * 2 - 1) * 3.3f, 0.5f, -8.7f), Quaternion.identity);
        }

        /// <summary>A place on the dome, over her from side to side; round is 0 at her right gunwale and PI at her left.</summary>
        static Vector3 On(float round, float z, float grow = 0f)
        {
            float u = (z - 0.2f) / 7.4f, big = Mathf.Sqrt(Mathf.Max(0.08f, 1f - u * u));
            return new Vector3(Mathf.Cos(round) * (4.1f * big + grow), 0.2f + Mathf.Sin(round) * (4.3f * big + grow), z);
        }
        static float HoopAt(int h) => 5.6f - 2.15f * h;
        static float RowAt(float row) => Mathf.Lerp(0.1f, Mathf.PI - 0.1f, row / Across);

        /// <summary>The listening dome: six hoops standing on her gunwales, a strip of lamps along each, and between them plates that lift
        /// on hinges, a bay after a bay. Some are long gone, and she can be seen through the gaps.</summary>
        void BuildDome()
        {
            for (int h = 0; h < Hoops; h++)
            {
                float z = HoopAt(h);
                Transform t = hoops[h] = Smith.Node(ship, "Hoop");
                var path = new Vector3[13]; var strip = new Vector3[13];
                for (int k = 0; k < 13; k++) { float a = k * Mathf.PI / 12f; path[k] = On(a, z); strip[k] = On(a, z + 0.02f, 0.27f); }
                Smith.Bit(t, "Bow", Foundry.Rod("mimic hoop" + h, 8, 0.24f, 0.24f, path), pale);
                for (int k = 0; k <= Across; k++)
                {
                    Vector3 at = On(RowAt(k), z), outward = (On(RowAt(k), z, 1f) - at).normalized;
                    Smith.Of("StriderOx_Cover", k % 2 == 0 ? brass : dark).Fill(0.62f, 0.4f, 0.9f).Put(t, at + outward * 0.14f, Quaternion.LookRotation(Vector3.forward, outward).eulerAngles);
                }
                for (int s = -1; s <= 1; s += 2) Smith.Of("CraizanStar_TurretBase", steel).Fill(0.95f, 1f, 1.2f).Put(t, On(s > 0 ? 0f : Mathf.PI, z) + new Vector3(0f, -0.25f, 0f));
                Transform lamp = Smith.Bit(t, "Lamps", Foundry.Rod("mimic lamps" + h, 5, 0.07f, 0.07f, strip), calm);
                lamps[h] = lamp.GetComponent<MeshRenderer>();
                Kitbash.Join(t, lamp);
            }
            for (int b = 0; b < Hoops - 1; b++)
                for (int r = 0; r < Across; r++)
                {
                    if ((b * 5 + r * 3) % 9 == 4 || r >= Across - 2 && b < 2) continue;        // lost: her own side shows through
                    int bay0 = b, row = r;
                    float z0 = HoopAt(b) - 0.22f, z1 = HoopAt(b + 1) + 0.3f, mid = RowAt(r + 0.5f);
                    Vector3 hinge = On(mid, z0, 0.12f), outward = (On(mid, z0, 1f) - On(mid, z0)).normalized;
                    Transform p = Smith.Node(ship, "Pane", hinge);
                    p.localRotation = Quaternion.LookRotation(Vector3.back, outward);       // hung from its forward edge, its back outward
                    Quaternion inv = Quaternion.Inverse(p.localRotation);
                    Vector3 At(float u, float v) => inv * (On(RowAt(row + 0.07f + 0.86f * v), Mathf.Lerp(z0, z1, u), 0.12f) - hinge);
                    Smith.Bit(p, "Plate", Slab($"mimic pane{b} {r}", 3, 3, At, 0.1f), (b + r) % 3 == 0 ? pale : steel);
                    // Ribbed and framed, as a radome's plates are.
                    Vector3 lift = Vector3.up * 0.09f;
                    Smith.Bit(p, "Frame", Foundry.Merge($"mimic pane frame{b} {r}",
                        (Foundry.Rod($"mimic pf a{bay0}{r}", 4, 0.07f, 0.07f, At(0.04f, 0.03f) + lift, At(0.96f, 0.03f) + lift), Matrix4x4.identity),
                        (Foundry.Rod($"mimic pf b{bay0}{r}", 4, 0.07f, 0.07f, At(0.04f, 0.97f) + lift, At(0.96f, 0.97f) + lift), Matrix4x4.identity),
                        (Foundry.Rod($"mimic pf c{bay0}{r}", 4, 0.06f, 0.06f, At(0.05f, 0.05f) + lift, At(0.95f, 0.95f) + lift), Matrix4x4.identity),
                        (Foundry.Rod($"mimic pf d{bay0}{r}", 4, 0.09f, 0.09f, At(0.97f, 0.03f) + lift, At(0.97f, 0.97f) + lift), Matrix4x4.identity)), dark);
                    Kitbash.Join(p);
                    panes.Add(new Pane { Bay = b, Row = r, Lift = Bones.Bend(p, Vector3.left, -3f, 75f, 1.7f, 0.65f) });
                }
        }

        /// <summary>A bent plate with a thickness, outward along +y.</summary>
        static Mesh Slab(string key, int nu, int nv, System.Func<float, float, Vector3> at, float thick) => MeshKit.Keep("slab " + key, () =>
        {
            var k = new MeshKit();
            Vector3 d = Vector3.up * thick;
            Vector3 P(int i, int j) => at(i / (float)nu, j / (float)nv);
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    k.Quad(P(i, j) + d, P(i + 1, j) + d, P(i + 1, j + 1) + d, P(i, j + 1) + d, Vector3.up);
                    k.Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), Vector3.down);
                }
            for (int i = 0; i < nu; i++) { k.Quad(P(i, 0), P(i + 1, 0), P(i + 1, 0) + d, P(i, 0) + d, P(i, 0) - P(i, 1)); k.Quad(P(i, nv), P(i + 1, nv), P(i + 1, nv) + d, P(i, nv) + d, P(i, nv) - P(i, nv - 1)); }
            for (int j = 0; j < nv; j++) { k.Quad(P(0, j), P(0, j + 1), P(0, j + 1) + d, P(0, j) + d, P(0, j) - P(1, j)); k.Quad(P(nu, j), P(nu, j + 1), P(nu, j + 1) + d, P(nu, j) + d, P(nu, j) - P(nu - 1, j)); }
            return k.Build("slab");
        });

        /// <summary>The core bay, a long armoured housing on the flank she shows you: three upright cells behind seven steel louvres.</summary>
        void BuildBay()
        {
            bay = Smith.Node(ship, "Core Bay");
            bay.localRotation = Quaternion.Inverse(ship.localRotation) * Quaternion.Euler(6f, 14f, 0f);      // squared up to you, near enough
            bay.localPosition = Quaternion.Inverse(ship.localRotation) * new Vector3(0.4f, -2.1f, -4.5f);
            Transform t = Smith.Node(bay, "Housing");
            Smith.Bit(t, "Back", Foundry.Hull("mimic bay back", Smith.Rib(0.55f, 5.4f, 2f, 0.5f), Smith.Rib(1.2f, 5.8f, 2.4f, 0.6f), Smith.Rib(3f, 4.4f, 1.8f, 0.5f)), steel);
            for (int s = -1; s <= 1; s += 2)
            {
                Smith.Bit(t, "Sill", Foundry.Hull("mimic bay sill", Smith.Rib(-0.55f, 5f, 0.34f, 0.12f), Smith.Rib(-0.2f, 5.9f, 0.62f, 0.2f), Smith.Rib(0.9f, 5.7f, 0.6f, 0.2f)), pale, new Vector3(0f, s * 1.18f, 0f));
                Smith.Bit(t, "Jamb", Foundry.Hull("mimic bay jamb", Smith.Rib(-0.45f, 0.5f, 1.9f, 0.16f), Smith.Rib(0f, 0.85f, 2.4f, 0.26f), Smith.Rib(1f, 0.8f, 2.3f, 0.24f)), dark, new Vector3(s * 2.75f, 0f, 0f));
                Smith.Of("SpaceExcalibur_Armor_01", steel).Fill(0.5f, 1.8f, 2.6f).Mirror(s < 0).Put(t, new Vector3(s * 3.15f, 0f, 1.2f), new Vector3(0f, 180f, 0f));
                for (int k = 0; k < 6; k++) Smith.Bit(t, "Bolt", MeshKit.Ico(0.09f, 0), brass, new Vector3((k - 2.5f) * 0.95f, s * 1.18f, -0.5f));
            }
            Smith.Bit(t, "Well", MeshKit.Box(new Vector3(5f, 1.8f, 0.1f)), unlit, new Vector3(0f, 0f, 0.58f));
            Kitbash.Join(t);
            Heart("Core", 100, Gold, 0.3f, -2f);
            Ride(Core, Smith.Node(bay, "Core Seat", new Vector3(0f, 0f, 0.2f)));
            for (int c = -1; c <= 1; c++)
            {
                Lamp(Core.T, Foundry.Rod("mimic cell", 10, 0.44f * Size, 0.44f * Size, new Vector3(0f, -0.72f * Size, 0f), new Vector3(0f, 0.72f * Size, 0f)), new Vector3(c * 1.55f * Size, 0f, 0f));
                for (int e = -1; e <= 1; e++) Smith.Bit(bay, "Cage", Foundry.Rod("mimic cage", 6, 0.07f, 0.07f, new Vector3(-0.5f, 0f, 0.1f), new Vector3(0f, 0f, -0.36f), new Vector3(0.5f, 0f, 0.1f)), brass, new Vector3(c * 1.55f, e * 0.42f, 0.1f));
            }
            for (int i = 0; i < Louvres; i++)
            {
                Transform l = Smith.Node(bay, "Louvre", new Vector3((i - (Louvres - 1) * 0.5f) * 0.71f, 0f, -0.46f));
                Smith.Bit(l, "Blade", Foundry.Hull("mimic louvre", Smith.Rib(-0.09f, 0.6f, 1.62f, 0.08f), Smith.Rib(0.02f, 0.76f, 1.74f, 0.1f), Smith.Rib(0.09f, 0.6f, 1.62f, 0.08f)), i % 2 == 0 ? pale : steel);
                Smith.Bit(l, "Spine", Foundry.Rod("mimic louvre spine", 6, 0.08f, 0.08f, new Vector3(0f, -0.86f, 0f), new Vector3(0f, 0.86f, 0f)), dark);
                Kitbash.Join(l);
                shutters[i] = Bones.Bend(l, Vector3.up, -4f, 88f, 2.4f, 0.7f);
            }
        }

        /// <summary>A cable boom from a turntable on her keel: nine lengths of armoured cable, collared at each joint, and a three-fingered
        /// grab. The first two are the heaviest, and are what she points with.</summary>
        void BuildBoom(int i)
        {
            bool lead = i < 2;
            float z = lead ? 4.4f - 8.4f * i : 1.8f - 3.4f * (i - 2), big = lead ? 1f : 0.74f;
            Transform root = Smith.Node(ship, "Boom", new Vector3(0f, -1.95f, z));
            root.rotation = Quaternion.LookRotation(new Vector3(0.28f, -1f, -0.25f), Vector3.back);
            Smith.Of("VoidWhale_Parts_TurretLink", brass).Fill(1.7f * big, 0.8f, 1.7f * big).Put(root, Vector3.zero, new Vector3(90f, 0f, 0f));
            var l = new Transform[Links];
            for (int k = 0; k < Links; k++) l[k] = Smith.Node(k == 0 ? root : l[k - 1], "Length", k == 0 ? Vector3.zero : new Vector3(0f, 0f, Cable * big));
            for (int k = Links - 1; k >= 0; k--)
            {
                float w = (0.86f - 0.045f * k) * big, len = Cable * big;
                Smith.Bit(l[k], "Cable", Foundry.Rod("mimic cable" + k + big, 8, w * 0.27f, w * 0.26f, new Vector3(0f, 0f, -0.1f), new Vector3(0f, 0f, len + 0.1f)), dark);
                Smith.Of("VoidWhale_Parts_Cylinder", k % 2 == 0 ? steel : pale).Fill(w * 0.86f, len * 0.62f, w * 0.86f).Put(l[k], new Vector3(0f, 0f, len * 0.5f), new Vector3(90f, 0f, 0f));
                Smith.Bit(l[k], "Collar", Foundry.Lathe("mimic collar" + k + big, 10, new Vector2(-0.12f, w * 0.34f), new Vector2(-0.07f, w * 0.52f), new Vector2(0.07f, w * 0.52f), new Vector2(0.12f, w * 0.34f)), brass);
                for (int s = -1; s <= 1; s += 2) Smith.Bit(l[k], "Hose", Foundry.Rod("mimic boom hose" + s + k + big, 5, 0.06f, 0.06f, new Vector3(s * w * 0.42f, 0f, 0f), new Vector3(s * w * 0.62f, 0f, len * 0.5f), new Vector3(s * w * 0.4f, 0f, len)), dark);
                if (k < Links - 1) { Kitbash.Join(l[k], l[k + 1]); continue; }
                // The grab: a wrist block and three fingers of two bones, padded inside.
                Transform grab = Smith.Node(l[k], "Grab", new Vector3(0f, 0f, len));
                grab.localScale = Vector3.one * big;
                Transform palm = Smith.Node(grab, "Palm");
                Smith.Bit(palm, "Block", Foundry.Hull("mimic palm", Smith.Rib(-0.3f, 0.6f, 0.6f, 0.18f), Smith.Rib(0.05f, 1.15f, 1.15f, 0.36f), Smith.Rib(0.45f, 0.95f, 0.95f, 0.3f)), steel);
                Kitbash.Join(palm);
                for (int f = 0; f < 3; f++)
                {
                    Transform hub = Smith.Node(grab, "Knuckle");
                    hub.localRotation = Quaternion.Euler(0f, 0f, 90f + 120f * f);
                    Transform c = Smith.Node(hub, "Finger", new Vector3(0.42f, 0f, 0.35f));
                    Smith.Of("StriderOx_Arm", pale).Fill(0.36f, 0.4f, 1.1f).Put(c, new Vector3(0.24f, 0f, 0.42f), new Vector3(0f, 28f, 90f));
                    Smith.Bit(c, "Tip", Foundry.Hull("mimic finger", Smith.Rib(0f, 0.34f, 0.44f, 0.1f), Smith.Rib(0.6f, 0.26f, 0.36f, 0.08f), Smith.Rib(1.2f, 0.08f, 0.14f, 0.02f)), dark, new Vector3(0.5f, 0f, 0.85f), new Vector3(0f, -24f, 0f));
                    Kitbash.Join(c);
                    claws[i * 3 + f] = Bones.Bend(c, Vector3.up, -22f, 46f, 2.2f, 0.65f);
                }
                Kitbash.Join(l[k], grab);
            }
            booms[i] = Bones.String(l, lead ? 1.7f : 1.3f, 0.85f, 0.06f);
            booms[i].Swim = new Vector3(1.2f, 0.9f, 0f); booms[i].Beats = 0.14f; booms[i].Waves = 0.5f;
        }

        /// <summary>A listening dish on a mount, that turns to keep you in it: one at her bow, one on her stern.</summary>
        void BuildDish(int i)
        {
            Transform seat = Smith.Node(ship, "Dish Seat", i == 0 ? new Vector3(-0.6f, 1.1f, 7.4f) : new Vector3(-0.6f, 1.5f, -7.2f));
            seat.rotation = Quaternion.LookRotation(Vector3.back);
            Smith.Of("CraizanStar_TurretBase", dark).Fill(0.8f, 0.8f, 0.8f).Put(seat, new Vector3(0f, -0.3f, 0f));
            Transform mount = Smith.Node(seat, "Mount", new Vector3(0f, 0.2f, 0f)), dish = Smith.Node(mount, "Dish", new Vector3(0f, 0.7f, 0f));
            Smith.Of("Bridge_TurretNeck", brass).Fill(0.5f, 0.8f, 0.5f).Put(mount, new Vector3(0f, 0.3f, 0f));
            Smith.Bit(dish, "Bowl", Foundry.Lathe("mimic dish", 16, new Vector2(-0.25f, 0f), new Vector2(-0.12f, 0.5f), new Vector2(0.28f, 1.25f), new Vector2(0.34f, 1.25f), new Vector2(-0.02f, 0.5f), new Vector2(-0.12f, 0f)), pale);
            Smith.Bit(dish, "Horn", Foundry.Rod("mimic dish horn", 6, 0.05f, 0.12f, new Vector3(0f, 0f, -0.1f), new Vector3(0f, 0f, 0.8f)), dark);
            for (int k = 0; k < 3; k++) Smith.Bit(dish, "Stay", Foundry.Rod("mimic dish stay" + k, 4, 0.03f, 0.03f, Around.At(k * 2.09f + 0.5f, 1.1f, 0.24f), new Vector3(0f, 0f, 0.8f)), dark);
            Kitbash.Join(dish);
            dishes[i] = Bones.Gun(mount, dish, 75f, 60f, 60f, 70f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            // One lie and one truth, in either order; halved, a second lie. The first thing it ever says is true.
            int count = Halved ? 3 : 2, truth = told == 0 ? 0 : Random.Range(0, count);
            for (int i = 0; i < count; i++) yield return Tell(i != truth);
            // Between times her grabs let go of a few lights, that come and look for you.
            int n = Halved ? 3 : 2;
            for (int i = 0; i < n; i++) { Seek(Down + (i - (n - 1) * 0.5f) * 0.7f, Pale, 10f, 1.7f, 3); yield return Wait(0.5f); }
            yield return AimedBurst(() => CentrePos + new Vector3(0f, -R * 0.6f, -1f), Halved ? 4 : 3, 0.2f, 14f);
            yield return Wait(1.1f);
        }

        IEnumerator Tell(bool lieToo)
        {
            // A lie is more often to stay where you are, a truth to go; not so often that you can stop listening.
            float[] ways = Halved ? new[] { Left, Right, Up, Down } : new[] { Left, Right };
            float best = float.MinValue;
            foreach (float w in ways)
            {
                float near = Mathf.Cos(Tunnel.Delta(w, G.Player.Angle)) * (lieToo ? 1f : -1f) + Random.Range(0f, 1.7f);
                if (near > best) { best = near; said = w; }
            }
            bool twisted = Halved && told % 3 == 1;     // "Not left": listen to all of it
            told++;
            lying = lieToo; telling = true;
            G.ShowBanner("", Words(said, twisted), 1.9f);
            AudioHub.I.Play(Sfx.Ping, 0.7f, lieToo ? 0.5f : 0.62f);
            const float warn = 2.05f, hold = 0.55f;
            if (!lieToo) bared.Show(warn + hold + (Halved ? 1.1f : 1.6f)); else bared.Hide();
            float deadly = lieToo ? said : said + Mathf.PI;
            var b = PlateWall.Create(G.HazardRoot, deadly, Z - 1f, warn, hold);
            G.AddHazard(b);
            // Halved, the ring itself leans the way it wants you.
            if (Halved) Lean(said, 1.3f, warn, Pale);
            yield return Wait(warn + hold);
            telling = false;
            yield return Wait(lieToo ? 0.7f : Halved ? 1.1f : 1.6f);
            lying = false;
        }

        static string Words(float way, bool twisted)
        {
            if (way == Left) return twisted ? "Not right, Ines. Left." : "Break left, Ines. The left side is safe.";
            if (way == Right) return twisted ? "Not left, Ines. Right." : "Break right, Ines. The right side is safe.";
            if (way == Up) return twisted ? "Not low, Ines. Climb." : "Climb, Ines. It is clear above you.";
            return twisted ? "Not up, Ines. Stay low." : "Stay low, Ines. It is clear below you.";
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.PowerUp, 0.35f, 0.5f); }

        /// <summary>Half gone: her drives burn unevenly, a run of plates is stripped off the dome, and one trailing boom hangs dead.</summary>
        protected override void OnHalved()
        {
            booms[3].Limp = true;
            int n = 0;
            foreach (Pane p in panes) if (!p.Gone && p.Bay == 2 && n < 4) { n++; Strip(p); }
            Vfx.I.Fireball(hoops[2].TransformPoint(On(2f, HoopAt(2))), 2f, Gold);
            calm = Look.Glow(new Color(0.95f, 0.3f, 0.55f), 0.9f);
            lit = -1;
        }

        void Strip(Pane p)
        {
            p.Gone = true;
            Vector3 way = p.Lift.T.up;
            Vfx.I.Fireball(p.Lift.T.position, 0.8f, Gold);
            Bones.Shed(p.Lift.T, way * 4f + new Vector3(0f, 1f, -1f), 2.2f);
        }

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying;
            if (!dying) CoreOpen = bared.Open(Core);
            Around.Fade(backlight, CurrentZ - Z);
            spoke = telling ? spoke + dt : 0f;
            point = Mathf.MoveTowards(point, telling && !dying ? 1f : 0f, dt * 1.6f);
            float ease = Tunnel.EaseInOut(point), sx = Mathf.Cos(said), sy = Mathf.Sin(said);
            if (!dying)
            {
                frame.Lean = Quaternion.Inverse(ship.localRotation) * new Vector3(-4f * sy * ease, 0f, -6f * sx * ease);
                frame.Shift = new Vector3(sx * 0.4f * ease, sy * 0.3f * ease, 0f);
            }
            PoseLamps(dying);
            for (int i = 0; i < Louvres; i++) shutters[i].Aim = CoreOpen || dying ? 86f : 0f;
            foreach (Pane p in panes)
            {
                if (p.Gone) continue;
                // The plates lift in a run from bow to stern as she speaks, stand a little open while she listens, and close.
                float run = telling ? Mathf.Clamp01(1f - Mathf.Abs(spoke - 0.12f - p.Bay * 0.13f - Mathf.Abs(p.Row - 3f) * 0.03f) / 0.3f) : 0f;
                p.Lift.Aim = 2f + 3f * Mathf.Max(0f, Mathf.Sin(FightTime * 0.7f - p.Bay * 0.5f)) + 34f * run + (CoreOpen ? 12f : 0f) + (dying ? 22f : 0f);
            }
            surge = Mathf.MoveTowards(surge, telling ? 1f : 0.55f, dt * 1.5f);
            for (int i = 0; i < 2; i++)
            {
                if (PlayerReady) dishes[i].Track(G.Player.Position);
                float miss = Halved && i == 0 ? Mathf.PerlinNoise(FightTime * 6f, 3f) : 1f;
                drives[i].localScale = new Vector3(1f, 1f, dying ? 0.15f : surge * miss);
            }
            for (int i = 0; i < Booms; i++)
            {
                bool lead = i < 2;
                float s = i == 0 ? 1f : -1f;
                // At rest all four trail toward her stern, as cables do from a ship under way, their grabs half shut.
                booms[i].Bend = lead ? new Vector3(-18f, Mathf.Lerp(i == 0 ? -22f : -46f, 0f, ease), 0f) : new Vector3(-14f + 4f * Mathf.Sin(FightTime * 0.5f + i), (i == 2 ? -30f : -38f) - 16f * sx * ease, 0f);
                if (lead && point > 0f && !booms[i].Limp)
                {
                    var side = new Vector3(-sy, sx, 0f) * (s * 1.1f);
                    booms[i].Reach(CentrePos + new Vector3(sx, sy, 0f) * R * 1.45f + side + Vector3.back * 3f, 0.8f * ease);
                }
                for (int f = 0; f < 3; f++) claws[i * 3 + f].Aim = lead ? Mathf.Lerp(-8f, -20f, ease) + (dying ? 40f : 0f) : 14f + 5f * Mathf.Sin(FightTime * 0.8f + i);
            }
        }

        /// <summary>The lamps on the hoops: calm between times, gold with the truth, and with a lie a hard uneven flicker of blue.</summary>
        void PoseLamps(bool dying)
        {
            float t = Time.time;
            bool flicker = Mathf.Sin(t * 23f) + 0.6f * Mathf.Sin(t * 37f) > -0.5f;
            int now = dying ? 3 : lying ? flicker ? 2 : 3 : CoreOpen ? 1 : 0;
            if (now == lit) return;
            lit = now;
            Material m = now == 0 ? calm : now == 1 ? truth : now == 2 ? lieLight : unlit;
            foreach (MeshRenderer r in lamps) if (r != null) r.sharedMaterial = m;
        }

        static readonly string[] Learned = { "\"Kestrel.\"", "\"Captain Varga.\"", "\"Holt.\"", "\"Ines...\"" };

        /// <summary>The core gutters. The voice runs through the names it has learned, slower each time, while the plates of the dome are
        /// thrown off and the booms go dead one after another; it stops, she goes down by the bow, and the rest goes.</summary>
        protected override IEnumerator Die()
        {
            telling = lying = false;
            MeshRenderer[] cells = Core.T.GetComponentsInChildren<MeshRenderer>();
            float[] pause = { 0.55f, 0.75f, 0.95f, 1.2f };
            int burst = 0;
            for (int n = 0; n < Learned.Length; n++)
            {
                G.ShowBanner("", Learned[n], pause[n] + 0.1f);
                AudioHub.I.Play(Sfx.Ping, 0.8f, 0.6f - 0.09f * n);
                booms[n].Limp = true;
                float next = 0.05f;
                for (float t = 0f; t < pause[n]; t += Time.deltaTime)
                {
                    float gone = (n + t / pause[n]) / Learned.Length;
                    foreach (MeshRenderer c in cells) if (c != null) Look.Fade(c, Gold * (2.2f * Mathf.Clamp01(1f - gone * 1.25f)) + new Color(0.03f, 0.03f, 0.06f), Color.black, 0.999f);
                    frame.Lean = new Vector3(13f * gone * gone, 0f, 9f * gone);
                    frame.Shift = new Vector3(0f, -1.6f * gone * gone, 0f);
                    if (t > next)
                    {
                        next += 0.17f;
                        for (int k = 0; k < panes.Count; k++) { Pane p = panes[(burst * 7 + k) % panes.Count]; if (!p.Gone) { Strip(p); break; } }
                        if (burst % 4 == 3 && burst / 4 < Hoops)
                        {
                            Transform h = hoops[burst / 4];
                            Vector3 at = h.TransformPoint(On(1.6f, HoopAt(burst / 4)));
                            Vfx.I.Fireball(at, 1.8f, Gold);
                            Breakup.I.Wreck(h, CentrePos, Vector3.up, 1f, 1.8f, 0.5f, 10, 0.6f);
                        }
                        AudioHub.I.Play(Sfx.Boom, 0.6f, 0.9f - 0.025f * burst);
                        Juice.I.Shake(0.18f);
                        burst++;
                    }
                    yield return null;
                }
            }
            for (float t = 0f; t < 0.8f; t += Time.deltaTime) { frame.Lean = new Vector3(13f + 16f * t, 0f, 9f + 10f * t); yield return null; }       // silence
            backlight.gameObject.SetActive(false);
            Blast(6.5f);
            Vfx.I.Fireball(CentrePos + new Vector3(-R * 0.7f, 0f, -1f), 3f, Gold);
            Vfx.I.Fireball(CentrePos + new Vector3(R * 0.7f, R * 0.1f, 1f), 2.8f, Drive);
        }
    }

    /// <summary>
    /// What comes down on the wrong half of the ring when the Mimic has spoken: a run of her dome's armoured plates, sent out edge to edge
    /// across it. It isn't seen until its last half second, because by then you have been told.
    /// </summary>
    public sealed class PlateWall : Standing
    {
        const float Half = 1.62f, Seen = 0.75f;
        const int Plates = 11;
        const float Turn = (Half - 0.12f) / Plates * Mathf.Rad2Deg;
        float angle, fromZ;
        Transform model;
        readonly Transform[] plates = new Transform[Plates];

        public static PlateWall Create(Transform parent, float angle, float fromZ, float warn, float hold)
        {
            PlateWall b = New<PlateWall>(parent, "Plate Wall", warn, hold, true);
            b.angle = Tunnel.Wrap(angle); b.fromZ = fromZ;
            b.model = Smith.Node(b.transform, "Model");
            b.model.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            Material pale = Smith.Plate(new Color(0.44f, 0.45f, 0.54f), 3f), steel = Smith.Plate(new Color(0.27f, 0.29f, 0.38f), 2.6f), dark = Smith.Plate(new Color(0.14f, 0.14f, 0.2f), 2.2f);
            Material hot = Look.Glow(new Color(1f, 0.14f, 0.12f), 2.2f);
            // Each is a bent slab, a slice of the ring wide, with a frame, a spine and a lit leading edge: sized in ring radii.
            const float w = (Half - 0.12f) / Plates;
            Vector3 P(float side, float r, float z) => new Vector3(Mathf.Cos(side * w) * r, Mathf.Sin(side * w) * r, z);
            Mesh slab = Foundry.Sheet("plate wall slab", 4, 4, (u, v) => P(Mathf.Lerp(-0.93f, 0.93f, u), Mathf.Lerp(0.66f, 1.36f, v), 0.05f * Mathf.Abs(u * 2f - 1f) + 0.06f * (v - 0.4f)), (u, v) => 0.035f);
            Mesh frame = Foundry.Merge("plate wall frame",
                (Foundry.Rod("plate wall side a", 5, 0.018f, 0.018f, P(-0.9f, 0.67f, 0.02f), P(-0.9f, 1.36f, 0.06f)), Matrix4x4.identity),
                (Foundry.Rod("plate wall side b", 5, 0.018f, 0.018f, P(0.9f, 0.67f, 0.02f), P(0.9f, 1.36f, 0.06f)), Matrix4x4.identity),
                (Foundry.Rod("plate wall spine", 6, 0.028f, 0.02f, P(0f, 0.64f, -0.05f), P(0f, 1f, -0.03f), P(0f, 1.4f, 0.02f)), Matrix4x4.identity),
                (Foundry.Rod("plate wall brace a", 5, 0.014f, 0.014f, P(-0.88f, 0.98f, 0.03f), P(0f, 0.8f, -0.02f), P(0.88f, 0.98f, 0.03f)), Matrix4x4.identity),
                (Foundry.Rod("plate wall brace b", 5, 0.014f, 0.014f, P(-0.88f, 1.24f, 0.05f), P(0f, 1.1f, 0f), P(0.88f, 1.24f, 0.05f)), Matrix4x4.identity));
            Mesh edge = Foundry.Rod("plate wall edge", 4, 0.011f, 0.011f, P(-0.9f, 0.665f, 0.015f), P(0f, 0.655f, -0.03f), P(0.9f, 0.665f, 0.015f));
            for (int i = 0; i < Plates; i++)
            {
                Transform t = b.plates[i] = Smith.Node(b.model, "Plate");
                t.localRotation = Quaternion.Euler(0f, 0f, (i * 2 + 1 - Plates) * Turn);
                Smith.Bit(t, "Slab", slab, i % 3 == 1 ? pale : steel);
                Smith.Bit(t, "Frame", frame, dark);
                Smith.Bit(t, "Edge", edge, hot);
            }
            b.Draw(0f);
            return b;
        }

        protected override float LiveFrom => WarnTime - 0.06f;      // when the plates reach the ship's nose

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.6f && Mathf.Abs(Tunnel.Delta(angle, Mathf.Atan2(p.y, p.x))) < Half + hull;

        protected override void Draw(float dt)
        {
            float k = Mathf.Clamp01((Age - WarnTime + Seen) / Seen);
            model.gameObject.SetActive(k > 0f);
            float z = Left01 > 0f ? -14f * Left01 * Left01 : fromZ * (1f - k * k);
            model.localPosition = new Vector3(0f, 0f, z);
            model.localScale = Vector3.one * Tunnel.ConeRadius(Mathf.Max(0f, z)) * Mathf.Clamp01(k * 3f);
            // They come out tumbling together and lock flat, the middle ones first.
            for (int i = 0; i < Plates; i++)
            {
                float late = Mathf.Abs(i - (Plates - 1) * 0.5f) * 0.03f, open = 1f - Tunnel.EaseOut(Mathf.Clamp01((k - late) * 1.25f));
                plates[i].localPosition = new Vector3(0f, 0f, 0.5f * open * (i % 2));
                plates[i].localRotation = Quaternion.Euler(0f, 0f, (i * 2 + 1 - Plates) * Turn) * Quaternion.Euler(70f * open, 0f, 0f);
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.6f); Juice.I.Shake(0.3f); }
    }
}
