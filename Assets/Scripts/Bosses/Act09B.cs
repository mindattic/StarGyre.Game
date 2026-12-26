using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    // The bosses of stages 86 and 87, in the second half of act 9 (RSG-T141), built from the parts library and the skeleton.

    // ================================================================ 86

    /// <summary>
    /// The wall the Pursuer leaves: light standing where it flew, from the moment its slipstream reaches the ring until it has burnt
    /// out. Between its tail and the head of the wall there is always the same room, and it moves round as fast as it does.
    /// </summary>
    public sealed class Slipstream : Standing
    {
        const float Inner = 0.8f, Outer = 1.24f, Step = 0.07f;
        readonly List<Vector2> flown = new List<Vector2>();     // (when, how far round)
        float start, way, rate, lag, life, from;
        Weave sheet, lines, lip;

        /// <summary>lag: seconds from its passing until the wall stands there; life: until the wall is gone again.</summary>
        public static Slipstream Create(Transform parent, float start, float way, float lag, float life, float seconds, float from, Color color)
        {
            Slipstream s = New<Slipstream>(parent, "Slipstream", 0.1f, seconds + 1f, true);
            s.start = start; s.way = way; s.lag = lag; s.life = life; s.from = from;
            Color c = color; c.a = 0.4f;
            s.sheet = new Weave(s.transform, "Sheet", Brine.Veil(c));
            s.lines = new Weave(s.transform, "Lines", Look.Glow(color, 1.5f));
            s.lip = new Weave(s.transform, "Lip", Look.Glow(Color.Lerp(color, Color.white, 0.25f), 1.9f));
            s.flown.Add(Vector2.zero);
            return s;
        }

        /// <summary>It has come this far round since it began, and is going this fast.</summary>
        public void Feed(float round, float now) { flown.Add(new Vector2(Age, round)); rate = now; }
        public void Break() { if (Age < LiveTo) Hold = Mathf.Max(0.05f, Age - WarnTime); }

        float Round(float t)
        {
            if (t <= 0f) return 0f;
            Vector2 last = flown[flown.Count - 1];
            if (t >= last.x) return last.y + rate * (t - last.x);
            int i = flown.Count - 1;
            while (i > 0 && flown[i].x > t) i--;
            Vector2 a = flown[i], b = flown[i + 1];
            return Mathf.Lerp(a.y, b.y, (t - a.x) / Mathf.Max(0.0001f, b.x - a.x));
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            if (at < lag || r < Inner - hull || r > Outer + hull) return false;
            float lo = Round(at - life), hi = Round(at - lag), w = hull / Mathf.Max(0.3f, r), x = Mathf.Repeat(way * (Mathf.Atan2(p.y, p.x) - start), Tunnel.TwoPi);
            for (float y = x - Tunnel.TwoPi; y < hi + w; y += Tunnel.TwoPi) if (y > lo - w) return true;
            return false;
        }

        public override float LaneAt(float angle) => Live ? Tunnel.Wrap(start + way * (Round(Age) + 0.12f)) : float.NaN;

        protected override void Draw(float dt)
        {
            sheet.Clear(); lines.Clear(); lip.Clear();
            float gone = Left01;
            int n = Mathf.CeilToInt(life / Step);
            for (int i = 0; i < n && gone < 1f; i++)
            {
                float t0 = i * Step, t1 = Mathf.Min(life, t0 + Step), left = Age - t0;
                if (left <= 0f) break;
                float a0 = start + way * Round(Age - t0), a1 = start + way * Round(Age - t1);
                // It runs back down the lane at you, and once it has passed you the far end closes up after it.
                float Near(float t) => Mathf.Lerp(from, -7f, Mathf.Clamp01(t / lag * from / (from + 7f)));
                float Far(float t) => Mathf.Lerp(from, 6f, Mathf.Clamp01(t / (lag * 1.6f))) - gone * 12f;
                float old = Mathf.Clamp01((life - t1) / 0.5f);      // the end of it burns down to a line
                float far0 = Mathf.Lerp(Near(t0), Far(t0), Mathf.Clamp01((life - t0) / 0.5f)), far1 = Mathf.Lerp(Near(t1), Far(t1), old);
                if (far0 < Near(t0) + 0.05f) continue;
                float w0 = 0.1f * Tunnel.EaseOut(t0 / 0.35f), w1 = 0.1f * Tunnel.EaseOut(t1 / 0.35f);      // drawn out from its engines to its full width
                for (int e = -1; e <= 1; e += 2)
                    sheet.Both(Tunnel.Point(a0, Near(t0), 1f + e * w0), Tunnel.Point(a1, Near(t1), 1f + e * w1), Tunnel.Point(a1, far1, 1f + e * w1), Tunnel.Point(a0, far0, 1f + e * w0));
                // Bright threads along it, and a hard bright lip where it is cut off nearest you.
                if (i % 2 == 0 && t0 > 0.3f)
                    for (int k = 0; k < 3; k++)
                    {
                        float r = k == 0 ? 0.88f : k == 1 ? 1f : 1.12f, a = a0 + way * 0.004f, b = a0 - way * 0.011f, cut = Mathf.Lerp(Near(t0), far0, 0.55f + 0.45f * Forms.Hash(Mathf.RoundToInt(Round(Age - t0) * 40f), k));
                        lines.Both(Tunnel.Point(a, Near(t0), r), Tunnel.Point(b, Near(t0), r), Tunnel.Point(b, cut, r), Tunnel.Point(a, cut, r));
                    }
                float zn0 = Near(t0), zn1 = Near(t1);
                for (int e = -1; e <= 1; e += 2) lip.Both(Tunnel.Point(a0, zn0, 1f + e * w0 * 1.2f), Tunnel.Point(a1, zn1, 1f + e * w1 * 1.2f), Tunnel.Point(a1, zn1, 1f + e * w1 * 1.42f), Tunnel.Point(a0, zn0, 1f + e * w0 * 1.42f));
                sheet.Both(Tunnel.Point(a0, zn0, 1f - w0 * 1.2f), Tunnel.Point(a1, zn1, 1f - w1 * 1.2f), Tunnel.Point(a1, zn1, 1f + w1 * 1.2f), Tunnel.Point(a0, zn0, 1f + w0 * 1.2f));
                // The head of the wall, where it is worst to be.
                if (t0 < lag && t1 >= lag) for (int k = 0; k < 3; k++) lip.Both(Tunnel.Point(a1, 0f, 0.8f + k * 0.15f), Tunnel.Point(a1, 7f, 0.8f + k * 0.15f), Tunnel.Point(a1, 7f, 0.83f + k * 0.15f), Tunnel.Point(a1, 0f, 0.83f + k * 0.15f));
            }
            sheet.Done(); lines.Done(); lip.Done();
        }
    }

    /// <summary>
    /// Stage 86, THE LONG LAP: the gate pilot's interceptor, seen from where its pursuers have always seen it, behind. A needle hull
    /// between two engines, swept wings, twin fins that steer, and a main nozzle whose petals open only when something is close on its tail.
    /// It banks into a lap of the ring and leaves its slipstream standing as a wall. When it is beaten its engine burns out, and
    /// its pilot stands up in the cockpit.
    /// </summary>
    public sealed class Pursuer : KitBoss
    {
        static readonly Color Crimson = new Color(1f, 0.5f, 0.46f), Dark = new Color(0.42f, 0.43f, 0.47f), Fire = new Color(1f, 0.36f, 0.07f), Wall = new Color(1f, 0.3f, 0.12f);
        const float Back = -5.3f;           // where the main nozzle's petals are hinged

        /// <summary>The nozzle opens for whoever is right behind it.</summary>
        sealed class OnTail : Lock
        {
            public bool Hot;
            public override bool Open(Part p) => Hot;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => boss is Pursuer q ? Tunnel.Wrap(q.BodyAngle + q.going * 0.17f) : float.NaN;
        }

        sealed class Nozzle { public Transform T; public Skeleton.Hinge[] Petals; public Transform[] Flames; public float Heat; }

        readonly Nozzle[] nozzles = new Nozzle[3];          // the main one, then left and right
        readonly Skeleton.Hinge[] fins = new Skeleton.Hinge[2], tips = new Skeleton.Hinge[2], flaps = new Skeleton.Hinge[2], brakes = new Skeleton.Hinge[4], canards = new Skeleton.Hinge[2], doors = new Skeleton.Hinge[2];
        readonly Skeleton.Beat bank = new Skeleton.Beat(0.75f, 0.2f, 0.3f, 0.6f), drop = new Skeleton.Beat(0.4f, 0.12f, 0.3f, 0.5f);
        Skeleton.Float frame, pilot;
        Skeleton.Limb salute, left;
        Skeleton.Hinge canopy, nod;
        Skeleton.Turret gun;
        Skeleton.Spring facing, yaw;
        Transform gimbal, ship, hatch, crew, muzzle;
        OnTail tail;
        Slipstream wake;
        Material steel, red, glass, trim;
        float going, side = 1f, throttle = 0.5f, tailed, smoke;
        bool racing, hot, stand;

        protected override float Uptime => 0.3f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        static Transform Joint(Transform on, string name, Vector3 at, Quaternion q = default)
        {
            Transform t = Smith.Node(on, name, at);
            if (q != default) t.localRotation = q;
            return t;
        }

        protected override void Build()
        {
            Body.Radius = 2.7f;
            steel = Skins.Of(Surface.Plate, new Color(0.17f, 0.17f, 0.19f), 1.6f, 0.03f);
            trim = Skins.Of(Surface.Plate, new Color(0.22f, 0.22f, 0.245f), 1.6f, 0.03f);
            red = Skins.Of(Surface.Plate, new Color(0.3f, 0.028f, 0.036f), 5f, 0.05f);
            glass = Look.Lit(new Color(0.05f, 0.12f, 0.16f), 0.35f);
            gimbal = NewNode("Gimbal");
            ship = Joint(gimbal, "Ship", Vector3.zero);
            BuildHull();
            for (int i = 0; i < 2; i++) BuildSide(i, i == 0 ? -1f : 1f);
            nozzles[0] = BuildNozzle(ship, new Vector3(0f, 0.1f, Back), 1.12f, 12, 0);
            for (int i = 0; i < 2; i++) nozzles[i + 1] = BuildNozzle(ship, new Vector3(i == 0 ? -1.85f : 1.85f, -0.1f, Back + 0.55f), 0.66f, 8, i + 1);
            BuildCanopy();
            BuildGun();
            frame = Bones.Hang(ship, 1.5f, 0.42f);
            frame.Breath = 0.3f; frame.Roll = 2.4f;

            Heart("Main Engine", 100, Fire, 0.62f, 0f);
            Lamp(Core.T, Foundry.Lathe("pursuer hot ring", 14, new Vector2(-0.1f, 0.62f), new Vector2(-0.1f, 0.86f), new Vector2(0.15f, 0.86f), new Vector2(0.15f, 0.62f)), Vector3.zero);
            Ride(Core, nozzles[0].T);
            Guard(tail = new OnTail(), Core);
        }

        void BuildHull()
        {
            Transform hull = Joint(ship, "Hull", Vector3.zero);
            Kitbash.Job Red(string part) => Kitbash.Of(part).Paint(Livery.Red, Crimson, 0f);
            Kitbash.Job Grey(string part) => Kitbash.Of(part).Paint(Livery.Grey, Dark, 0f);
            Red("StarSparrow_Core").Fill(2.3f, 1.75f, 11.6f).Put(hull, new Vector3(0f, 0.1f, 2f));
            Red("StriderOx_Core").Fill(1.9f, 1.9f, 5.2f).Put(hull, new Vector3(0f, 0.15f, -2.3f));
            // The needle: a probe drawn out past the nose, with its collar.
            MeshKit.Child(hull, "Needle", Foundry.Lathe("pursuer needle", 10, new Vector2(0f, 0.34f), new Vector2(0.3f, 0.36f), new Vector2(0.45f, 0.24f), new Vector2(2.4f, 0.1f), new Vector2(3.6f, 0f)), trim, new Vector3(0f, -0.02f, 7.1f), Vector3.zero);
            // A raised spine from the canopy back between the fins, with its cooling louvres.
            MeshKit.Child(hull, "Spine", Foundry.Hull("pursuer spine", new Foundry.Rib(-5f, 0.5f, 0.5f, 0.12f, 1f), new Foundry.Rib(-3.6f, 0.95f, 0.8f, 0.2f, 1.1f), new Foundry.Rib(-0.8f, 0.9f, 0.9f, 0.22f, 1.05f), new Foundry.Rib(0.9f, 0.7f, 0.6f, 0.16f, 0.85f)), red, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 7; i++) MeshKit.Child(hull, "Louvre", Foundry.Hull("pursuer louvre", new Foundry.Rib(-0.12f, 0.72f, 0.05f, 0.02f), new Foundry.Rib(0.12f, 0.72f, 0.12f, 0.03f)), steel, new Vector3(0f, 1.52f, -3.6f + i * 0.34f), new Vector3(-24f, 0f, 0f));
            Grey("HyperFalcon_Vents").Fill(1.5f, 0.3f, 1.4f).Put(hull, new Vector3(0f, -0.95f, -3.4f), new Vector3(0f, 0f, 180f));
            Grey("StriderOx_Thruster").Fill(1.5f, 1.4f, 2.6f).Put(hull, new Vector3(0f, -0.2f, -4.1f));
            MeshKit.Child(hull, "Stripe", Foundry.Hull("pursuer stripe", new Foundry.Rib(-0.35f, 2.34f, 1.5f, 0.5f), new Foundry.Rib(0.35f, 2.2f, 1.44f, 0.5f)), trim, new Vector3(0f, 0.1f, 4.3f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                // Intakes either side of the cockpit, their ducts running back into the engines.
                Red("HyperFalcon_Engine").Fill(1.15f, 1.5f, 4.2f).Mirror(s < 0).Put(hull, new Vector3(s * 1.45f, 0.05f, 1f));
                Red("StarSparrow_Engine").Fill(1.5f, 1.5f, 5.6f).Put(hull, new Vector3(s * 1.85f, -0.1f, -2.4f));
                Grey("StarSparrow_Thruster").Fill(1.62f, 1.62f, 0.9f).Put(hull, new Vector3(s * 1.85f, -0.1f, -4.6f));
                Grey("GalaxyRaptor_Barrel").Fit(2.4f).Put(hull, new Vector3(s * 0.62f, -0.55f, 5.4f));
                Red("LightFox_Wing_4").Fill(0.16f, 1f, 2.4f).Pivot(0f, -1f, 0f).Put(hull, new Vector3(s * 1.7f, -0.7f, -3f), new Vector3(0f, 0f, 180f - s * 22f));
                MeshKit.Child(hull, "Pipe", Foundry.Rod("pursuer pipe" + s, 6, 0.09f, 0.09f, new Vector3(s * 0.7f, 1f, 0.4f), new Vector3(s * 1.1f, 1.02f, -0.6f), new Vector3(s * 1.2f, 0.95f, -2.4f), new Vector3(s * 0.8f, 0.8f, -4f)), steel, Vector3.zero, Vector3.zero);
            }
            Grey("StarSparrow_Thruster").Fill(2.5f, 2.5f, 1.1f).Put(hull, new Vector3(0f, 0.1f, Back + 0.45f));
            Kitbash.Join(hull);
        }

        /// <summary>One wing and what moves on it: a folding tip, a flap, a cannon and its bomb door, and the fin and air brakes of that side.</summary>
        void BuildSide(int i, float s)
        {
            Kitbash.Job Red(string part) => Kitbash.Of(part).Paint(Livery.Red, Crimson, 0f);
            Kitbash.Job Grey(string part) => Kitbash.Of(part).Paint(Livery.Grey, Dark, 0f);
            Transform wing = Joint(ship, "Wing", new Vector3(s * 2.2f, -0.05f, -1.4f), Quaternion.Euler(0f, 0f, s * -5f));
            // Swept plate: u out along the span, v from the trailing edge to the leading one.
            Vector3 Plan(float u, float v, float lift) => new Vector3(s * 3.3f * u, lift, Mathf.Lerp(Mathf.Lerp(-1.75f, -2.3f, u), Mathf.Lerp(3.1f, -0.2f, u), v));
            Mesh Panel(string name, float u0, float u1, float v0, float v1, float lift, float thick) => Foundry.Sheet("pursuer " + name + i, 5, 5, (u, v) => { u = Mathf.Lerp(u0, u1, u); v = Mathf.Lerp(v0, v1, v); return Plan(u, v, lift + thick * (0.5f + 0.5f * Mathf.Sin(v * Mathf.PI)) * (1f - 0.55f * u)); }, (u, v) => 0.02f);
            // Two skins over a spar, so the wing has a real section; panels, a leading edge and a root fairing on top.
            foreach (float face in new[] { 1f, -1f }) MeshKit.Child(wing, "Skin", Panel("skin" + face, 0f, 1f, 0f, 1f, 0f, 0.26f * face), red, Vector3.zero, Vector3.zero);
            MeshKit.Child(wing, "Edge", Foundry.Rod("pursuer wing edge" + i, 6, 0.13f, 0.07f, Plan(0f, 1f, 0f), Plan(0.5f, 1f, 0f), Plan(1f, 1f, 0f)), trim, Vector3.zero, Vector3.zero);
            MeshKit.Child(wing, "Spar", Foundry.Rod("pursuer wing spar" + i, 6, 0.2f, 0.1f, Plan(0f, 0f, 0f), Plan(0.5f, 0f, 0f), Plan(1f, 0f, 0f)), steel, Vector3.zero, Vector3.zero);
            MeshKit.Child(wing, "Panel", Panel("panel", 0.12f, 0.52f, 0.2f, 0.68f, 0.05f, 0.26f), steel, Vector3.zero, Vector3.zero);
            MeshKit.Child(wing, "Panel", Panel("flash", 0.62f, 0.72f, 0.03f, 0.95f, 0.05f, 0.26f), trim, Vector3.zero, Vector3.zero);
            Red("StriderOx_Core").Fill(0.7f, 0.6f, 4.4f).Put(wing, new Vector3(s * 0.1f, 0f, 0.4f));
            Grey("StarSparrow_Weapon").Fill(0.42f, 0.7f, 4.6f).Put(wing, new Vector3(s * 2f, -0.42f, 0.4f));
            Red("SpaceExcalibur_Something").Fill(0.6f, 0.5f, 2.6f).Put(wing, new Vector3(s * 2f, -0.26f, -0.9f));
            Kitbash.Join(wing);
            // The tip folds up on a hinge; it carries a running light.
            Transform tip = Joint(wing, "Tip", new Vector3(s * 3.3f, 0f, 0f));
            MeshKit.Child(tip, "Panel", Foundry.Sheet("pursuer tip" + i, 4, 3, (u, v) => new Vector3(s * 1.7f * u, 0.07f * (1f - u), Mathf.Lerp(Mathf.Lerp(-2.3f, -2.7f, u), Mathf.Lerp(-0.2f, -1.9f, u), v)), (u, v) => 0.12f), red, Vector3.zero, Vector3.zero);
            MeshKit.Child(tip, "Hinge", Foundry.Rod("pursuer tip hinge", 7, 0.13f, 0.13f, new Vector3(0f, 0f, -2.2f), new Vector3(0f, 0f, -1.2f), new Vector3(0f, 0f, -0.25f)), steel, Vector3.zero, Vector3.zero);
            MeshKit.Child(tip, "Rail", Foundry.Lathe("pursuer tip rail", 8, new Vector2(-1.1f, 0f), new Vector2(-1f, 0.1f), new Vector2(0.7f, 0.1f), new Vector2(1.5f, 0f)), trim, new Vector3(s * 1.7f, 0f, -2.2f), Vector3.zero);
            MeshKit.Child(tip, "Light", MeshKit.Octa(0.1f, 0.1f, 0.3f), Look.Glow(i == 0 ? new Color(1f, 0.08f, 0.04f) : new Color(0.05f, 1f, 0.25f), 1.8f), new Vector3(s * 1.82f, 0f, -2.6f), Vector3.zero);
            tips[i] = Bones.Bend(tip, new Vector3(0f, 0f, s), -40f, 55f, 2.2f, 0.35f);
            // The flap along its trailing edge.
            Transform flap = Joint(wing, "Flap", new Vector3(s * 1.65f, 0f, -2.04f), Quaternion.Euler(0f, s * 9.5f, 0f));
            MeshKit.Child(flap, "Blade", Foundry.Hull("pursuer flap", new Foundry.Rib(-0.8f, 2.4f, 0.05f, 0.02f), new Foundry.Rib(0f, 2.7f, 0.22f, 0.09f)), red, Vector3.zero, Vector3.zero);
            MeshKit.Child(flap, "Edge", Foundry.Hull("pursuer flap edge", new Foundry.Rib(-0.95f, 2.3f, 0.05f, 0.02f), new Foundry.Rib(-0.72f, 2.4f, 0.09f, 0.03f)), steel, Vector3.zero, Vector3.zero);
            for (int e = -1; e <= 1; e += 2) MeshKit.Child(flap, "Horn", MeshKit.Box(new Vector3(0.1f, 0.3f, 0.6f)), steel, new Vector3(e * 0.7f, -0.14f, -0.1f), Vector3.zero);
            flaps[i] = Bones.Bend(flap, Vector3.right, -34f, 34f, 3f, 0.4f);
            // The charge rack under it, behind a door.
            Transform door = Joint(wing, "Rack door", new Vector3(s * 0.65f, -0.24f, 0.7f));
            MeshKit.Child(door, "Door", Foundry.Hull("pursuer door", new Foundry.Rib(-1.4f, 0.9f, 0.08f, 0.03f), new Foundry.Rib(-0.1f, 1f, 0.1f, 0.03f)), red, Vector3.zero, Vector3.zero);
            doors[i] = Bones.Bend(door, Vector3.right, -2f, 78f, 3.2f, 0.3f);
            // The fin turns whole on its root.
            Transform fin = Joint(ship, "Fin", new Vector3(s * 1.35f, 0.75f, -3.5f), Quaternion.Euler(0f, 0f, s * -20f));
            Red("StarSparrow_Tail").Fill(0.28f, 3.3f, 3.2f).Pivot(0f, -1f, 0f).Put(fin);
            Grey("Cylinderical_Joint").Fill(0.5f, 0.45f, 0.8f).Put(fin);
            Kitbash.Join(fin);
            fins[i] = Bones.Bend(fin, Vector3.up, -26f, 26f, 2.6f, 0.4f);
            Transform canard = Joint(ship, "Canard", new Vector3(s * 0.85f, 0.1f, 4.3f));
            MeshKit.Child(canard, "Plate", Foundry.Sheet("pursuer canard" + i, 3, 3, (u, v) => new Vector3(s * 1.5f * u, 0.05f * (1f - u), Mathf.Lerp(Mathf.Lerp(-0.6f, -0.95f, u), Mathf.Lerp(0.7f, -0.5f, u), v)), (u, v) => 0.09f), red, Vector3.zero, Vector3.zero);
            MeshKit.Child(canard, "Root", MeshKit.Ico(0.2f, 1), steel, Vector3.zero, Vector3.zero);
            canards[i] = Bones.Bend(canard, Vector3.right, -30f, 30f, 3.4f, 0.35f);
            // Air brakes, one above and one below, each pushed open by its own ram.
            for (int k = 0; k < 2; k++)
            {
                float up = k == 0 ? 1f : -1f;
                Transform brake = Joint(ship, "Brake", new Vector3(s * 1.75f, up * 0.68f - 0.1f, -0.9f));
                MeshKit.Child(brake, "Plate", Foundry.Hull("pursuer brake", new Foundry.Rib(-1.7f, 0.85f, 0.07f, 0.03f), new Foundry.Rib(0f, 1f, 0.14f, 0.05f)), k == 0 ? red : steel, Vector3.zero, Vector3.zero);
                for (int e = -1; e <= 1; e += 2) MeshKit.Child(brake, "Rib", MeshKit.Box(new Vector3(0.07f, 0.12f, 1.4f)), trim, new Vector3(e * 0.28f, -up * 0.08f, -0.8f), Vector3.zero);
                brakes[i * 2 + k] = Bones.Bend(brake, Vector3.right * up, 0f, 62f, 2.6f, 0.32f);
                Transform tube = Joint(ship, "Ram", new Vector3(s * 1.75f, up * 0.3f - 0.1f, -1.6f)), rod = Joint(brake, "Rod", new Vector3(0f, -up * 0.05f, -1f));
                MeshKit.Child(tube, "Tube", Foundry.Lathe("pursuer ram", 7, new Vector2(0f, 0f), new Vector2(0f, 0.1f), new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0f)), steel, Vector3.zero, Vector3.zero);
                MeshKit.Child(rod, "Rod", Foundry.Lathe("pursuer rod", 7, new Vector2(0f, 0f), new Vector2(0f, 0.05f), new Vector2(0.9f, 0.05f), new Vector2(0.9f, 0f)), trim, Vector3.zero, Vector3.zero);
                Bones.Push(tube, rod);
            }
        }

        /// <summary>A ring of petals hinged at the engine's mouth, the throat behind them, and the flame.</summary>
        Nozzle BuildNozzle(Transform on, Vector3 at, float r, int petals, int n)
        {
            var z = new Nozzle { T = Joint(on, "Nozzle", at), Petals = new Skeleton.Hinge[petals], Flames = new Transform[2] };
            MeshKit.Child(z.T, "Throat", Foundry.Lathe("pursuer throat" + r, 16, new Vector2(0.7f, 0f), new Vector2(0.5f, r * 0.5f), new Vector2(0f, r * 0.86f), new Vector2(-0.12f, r * 0.98f), new Vector2(-0.12f, r * 1.1f), new Vector2(0.4f, r * 1.12f)), steel, Vector3.zero, Vector3.zero);
            for (int k = 0; k < petals; k++)
            {
                float a = k * Tunnel.TwoPi / petals, half = r * Mathf.Tan(Mathf.PI / petals) * 1.05f;
                Transform p = Joint(z.T, "Petal", Forge.Polar(a, r), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f));
                MeshKit.Child(p, "Leaf", Foundry.Hull("pursuer petal" + r, new Foundry.Rib(-r * 1.35f, half * 1.25f, 0.06f, 0.02f), new Foundry.Rib(-r * 0.6f, half * 1.8f, 0.12f, 0.04f, 0.03f), new Foundry.Rib(0.06f, half * 2f, 0.14f, 0.04f)), k % 2 == 0 ? steel : trim, Vector3.zero, Vector3.zero);
                MeshKit.Child(p, "Link", MeshKit.Box(new Vector3(half * 0.4f, 0.12f, r * 0.8f)), trim, new Vector3(0f, 0.1f, -r * 0.4f), Vector3.zero);
                z.Petals[k] = Bones.Bend(p, Vector3.right, -34f, 30f, 3f, 0.42f);     // positive opens it out
            }
            for (int k = 0; k < 2; k++)
            {
                Mesh plume = MeshKit.Keep("pursuer plume" + r + k, () => Smith.Membrane(new[] { new Vector2(r * 0.55f, 0f), new Vector2(r * (0.74f - k * 0.26f), 0.7f), new Vector2(r * (0.5f - k * 0.2f), 2.2f), new Vector2(0f, 4.6f - k * 1.6f) }, 14, 1f, 1, 0f));
                z.Flames[k] = MeshKit.Child(z.T, "Flame", plume, Look.Halo(k == 0 ? Fire : new Color(1f, 0.75f, 0.45f), k == 0 ? 1.1f : 1.5f), new Vector3(0f, 0f, 0.2f), new Vector3(-90f, 0f, 0f)).transform;
            }
            return z;
        }

        void BuildCanopy()
        {
            Transform sill = Joint(ship, "Sill", new Vector3(0f, 0.72f, 0.7f));
            MeshKit.Child(sill, "Coaming", Foundry.Hull("pursuer sill", new Foundry.Rib(-0.2f, 1.15f, 0.3f, 0.08f), new Foundry.Rib(2f, 1.2f, 0.3f, 0.08f), new Foundry.Rib(3.4f, 0.6f, 0.2f, 0.05f)), steel, Vector3.zero, Vector3.zero);
            hatch = Joint(sill, "Canopy", new Vector3(0f, 0.16f, -0.1f));
            MeshKit.Child(hatch, "Glass", Foundry.Hull("pursuer glass", new Foundry.Rib(0f, 0.85f, 0.7f, 0.28f, 0.32f), new Foundry.Rib(0.75f, 1.02f, 1.3f, 0.42f, 0.62f), new Foundry.Rib(1.7f, 1f, 1.2f, 0.42f, 0.57f), new Foundry.Rib(3.2f, 0.42f, 0.2f, 0.08f, 0.08f)), glass, Vector3.zero, Vector3.zero);
            (float z, float w, float h, float y)[] hoops = { (0f, 0.92f, 0.78f, 0.33f), (0.75f, 1.1f, 1.38f, 0.63f), (1.7f, 1.08f, 1.28f, 0.58f) };
            foreach ((float z, float w, float h, float y) in hoops) MeshKit.Child(hatch, "Hoop", Foundry.Hull("pursuer hoop" + z, new Foundry.Rib(-0.07f, w, h, 0.44f, y), new Foundry.Rib(0.07f, w, h, 0.44f, y)), red, new Vector3(0f, 0f, z), Vector3.zero);
            for (int s = -1; s <= 1; s += 2) MeshKit.Child(hatch, "Rail", Foundry.Rod("pursuer rail" + s, 5, 0.06f, 0.05f, new Vector3(s * 0.46f, 0.3f, 0f), new Vector3(s * 0.55f, 0.6f, 0.75f), new Vector3(s * 0.54f, 0.55f, 1.7f), new Vector3(s * 0.2f, 0.12f, 3.2f)), red, Vector3.zero, Vector3.zero);
            canopy = Bones.Bend(hatch, Vector3.left, -2f, 74f, 1.1f, 0.4f);

            // The pilot, in the seat until the end: a suit with a neck, two arms and a visor.
            crew = Joint(sill, "Pilot", new Vector3(0f, -0.95f, 1.1f), Quaternion.Euler(0f, 180f, 0f));
            Material suit = Skins.Of(Surface.Hide, new Color(0.3f, 0.31f, 0.33f), 0.9f, 0.05f), strap = Look.Lit(new Color(0.5f, 0.06f, 0.05f), 0.1f), visor = Look.Lit(new Color(0.1f, 0.2f, 0.26f), 0.5f);
            Quaternion Up = Quaternion.Euler(-90f, 0f, 0f);
            void Bit(Transform t, string name, Mesh m, Material k, Vector3 at, Quaternion q) { Transform b = MeshKit.Child(t, name, m, k, at, Vector3.zero).transform; b.localRotation = q; }
            Bit(crew, "Trunk", Foundry.Hull("pilot trunk", new Foundry.Rib(0f, 0.36f, 0.24f, 0.08f), new Foundry.Rib(0.35f, 0.34f, 0.24f, 0.08f), new Foundry.Rib(0.72f, 0.52f, 0.32f, 0.1f), new Foundry.Rib(0.86f, 0.3f, 0.2f, 0.08f)), suit, new Vector3(0f, 0.8f, 0f), Up);
            Bit(crew, "Belt", Foundry.Hull("pilot belt", new Foundry.Rib(-0.05f, 0.4f, 0.28f, 0.09f), new Foundry.Rib(0.05f, 0.4f, 0.28f, 0.09f)), strap, new Vector3(0f, 0.86f, 0f), Up);
            Bit(crew, "Pack", MeshKit.Box(new Vector3(0.36f, 0.5f, 0.18f)), strap, new Vector3(0f, 1.35f, -0.22f), Quaternion.identity);
            for (int s = -1; s <= 1; s += 2) Bit(crew, "Leg", Foundry.Hull("pilot leg", new Foundry.Rib(0f, 0.15f, 0.2f, 0.05f), new Foundry.Rib(0.45f, 0.17f, 0.19f, 0.05f), new Foundry.Rib(0.86f, 0.18f, 0.2f, 0.05f)), suit, new Vector3(s * 0.1f, 0f, 0f), Up);
            Transform head = Joint(crew, "Head", new Vector3(0f, 1.66f, 0f));
            Bit(head, "Helmet", Foundry.Hull("pilot helmet", new Foundry.Rib(0f, 0.22f, 0.22f, 0.08f), new Foundry.Rib(0.1f, 0.36f, 0.38f, 0.12f), new Foundry.Rib(0.28f, 0.36f, 0.4f, 0.13f), new Foundry.Rib(0.4f, 0.2f, 0.22f, 0.08f)), suit, Vector3.zero, Up);
            Bit(head, "Visor", Foundry.Hull("pilot visor", new Foundry.Rib(-0.05f, 0.26f, 0.13f, 0.05f), new Foundry.Rib(0.06f, 0.3f, 0.17f, 0.05f)), visor, new Vector3(0f, 0.2f, 0.17f), Quaternion.identity);
            nod = Bones.Bend(head, Vector3.right, -30f, 30f, 1.6f, 0.5f);
            Skeleton.Limb Arm(float s)
            {
                Transform upper = Joint(crew, "Arm", new Vector3(s * 0.3f, 1.5f, 0f)), lower = Joint(upper, "Forearm", new Vector3(0f, 0f, 0.36f)), hand = Joint(lower, "Hand", new Vector3(0f, 0f, 0.34f));
                Bit(upper, "Sleeve", Foundry.Hull("pilot sleeve", new Foundry.Rib(-0.06f, 0.17f, 0.17f, 0.05f), new Foundry.Rib(0.36f, 0.13f, 0.13f, 0.04f)), suit, Vector3.zero, Quaternion.identity);
                Bit(lower, "Sleeve", Foundry.Hull("pilot cuff", new Foundry.Rib(-0.03f, 0.13f, 0.13f, 0.04f), new Foundry.Rib(0.3f, 0.11f, 0.11f, 0.03f)), suit, Vector3.zero, Quaternion.identity);
                Bit(hand, "Glove", Foundry.Hull("pilot glove", new Foundry.Rib(-0.04f, 0.1f, 0.1f, 0.03f), new Foundry.Rib(0.1f, 0.14f, 0.05f, 0.02f), new Foundry.Rib(0.24f, 0.1f, 0.03f, 0.01f)), strap, Vector3.zero, Quaternion.identity);
                return Bones.Arm(upper, lower, hand, 1.3f, 0.6f);
            }
            salute = Arm(1f); left = Arm(-1f);
            salute.Elbow = new Vector3(1f, 0.1f, 0f); left.Elbow = new Vector3(-0.4f, 0f, -1f);
            pilot = Bones.Hang(crew, 0.9f, 0.7f);
            pilot.Breath = 0.02f; pilot.Roll = 0.8f;
            crew.gameObject.SetActive(false);
        }

        void BuildGun()
        {
            Transform mount = Joint(ship, "Tail gun", new Vector3(0f, 1.6f, -1.05f), Quaternion.Euler(0f, 180f, 0f)), swivel = Joint(mount, "Swivel", Vector3.zero), barrel = Joint(swivel, "Barrel", new Vector3(0f, 0.36f, 0.1f));
            Kitbash.Of("Bridge_TurretHexagonal").Fill(1f, 0.26f, 1f).Paint(Livery.Grey, Dark, 0f).Put(mount);
            Kitbash.Of("Bridge_TurretRotator").Fill(0.62f, 0.7f, 0.62f).Paint(Livery.Red, Crimson, 0f).Put(swivel, new Vector3(0f, 0.3f, 0f));
            for (int s = -1; s <= 1; s += 2) Kitbash.Of("SpaceExcalibur_Machinegun").Fill(0.26f, 0.26f, 1.5f).Pivot(0f, 0f, -0.7f).Paint(Livery.Grey, Dark, 0f).Put(barrel, new Vector3(s * 0.3f, 0f, 0f));
            muzzle = Joint(barrel, "Muzzle", new Vector3(0f, 0f, 1.3f));
            gun = Bones.Gun(swivel, barrel, 80f, 55f, 25f, 200f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            yield return Harry(Halved ? 7 : 5);
            yield return Lap(false);
            yield return LayCharges();
            yield return Lap(true);
        }

        /// <summary>It sits off ahead, drifting across your line, and its tail gun works.</summary>
        IEnumerator Harry(int shots)
        {
            StartCoroutine(OrbitRim(side * 0.5f, 0.5f + shots * 0.22f, 0.55f));
            yield return Wait(0.4f);
            for (int i = 0; i < shots; i++)
            {
                gun.Fire(0.35f);
                Effects.I.Muzzle(muzzle.position, Fire, 0.7f);
                G.Shots.FireEnemy(muzzle.position, G.Player.Angle + side * (i % 2) * 0.25f, 16f);
                AudioHub.I.Play(Sfx.Flick, 0.35f, 1.3f);
                yield return Wait(0.22f);
            }
            yield return Wait(0.3f);
        }

        /// <summary>The rack doors drop one after the other and it strings charges along the way you will have to go.</summary>
        IEnumerator LayCharges()
        {
            float at = G.Player.Angle;
            yield return Glide(0.7f, Tunnel.Wrap(at + side * 0.4f), 0.7f, Z);
            drop.Go();
            while (!drop.Landed) yield return null;
            int n = Halved ? 5 : 4;
            var places = new float[n];
            for (int i = 0; i < n; i++) places[i] = Tunnel.Wrap(at + side * (i * 0.62f - 0.3f));
            PlantCharges(0.24f, Fire, 1.25f, 0.24f, places);
            frame.Kick(new Vector3(0f, 1.2f, 0f), new Vector3(-20f, 0f, 0f));
            yield return OrbitRim(side * 1.1f, 1.5f, 0.75f);
        }

        /// <summary>Round the ring at full power. The first of each pair is a cold one: its nozzle stays shut whoever follows.</summary>
        IEnumerator Lap(bool open)
        {
            side = Random.value < 0.5f ? -1f : 1f;
            Warn();
            bank.Go();
            throttle = 0.15f;       // it chops its power, brakes out, and drops onto the line just ahead of you
            yield return Glide(0.75f, Tunnel.Wrap(G.Player.Angle + side * 0.35f), 1f, Z);
            throttle = 1.6f;
            Vfx.I.Wake(nozzles[0].T.position, Fire, 3f);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 1.5f);
            float rate = open ? (Halved ? 1.95f : 1.6f) : (Halved ? 2.35f : 2.05f), seconds = open ? 5.6f : 2.9f, round = 0f;
            // Its wall never reaches quite all the way round to its own nose.
            float lag = Halved ? 0.66f : 0.8f, life = lag + (Halved ? 3.5f : 3.1f) / rate;
            racing = true; hot = open;
            G.AddHazard(wake = Slipstream.Create(G.HazardRoot, BodyAngle, side, lag, life, seconds, Z - 5.5f, Wall));
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float surge = Halved ? 1f + 0.22f * Mathf.Sin(t * 2.1f) : 1f, now = rate * surge * Tunnel.EaseInOut(t / 0.5f);
                round += now * Time.deltaTime;
                BodyAngle = Tunnel.Wrap(BodyAngle + side * now * Time.deltaTime);
                going = side * now;
                if (wake != null) wake.Feed(round, now);
                yield return null;
            }
            wake?.Break();
            racing = hot = false;
            throttle = 0.4f;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                going = side * rate * (1f - t / 0.7f);
                BodyAngle = Tunnel.Wrap(BodyAngle + going * Time.deltaTime);
                BodyOut = Mathf.Lerp(1f, 0.55f, Tunnel.EaseInOut(t / 0.7f));
                yield return null;
            }
            going = 0f;
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying;
            float t = FightTime;
            bank.Tick(dt); drop.Tick(dt);
            bool behind = Mathf.Abs(Tunnel.Delta(BodyAngle, G.Player.Angle)) < 0.62f;
            tailed = Mathf.MoveTowards(tailed, behind && hot ? 1f : 0f, dt * 5f);
            tail.Hot = tailed > 0.5f && State == St.Fight;
            CoreOpen = hot && State == St.Fight;

            // It flies with its back to the middle of the ring, as you do; when it holds the middle it is level.
            float level = BodyOut > 0.25f && !dying ? BodyAngle * Mathf.Rad2Deg + 90f : 0f;
            facing.Tick(facing.At + Mathf.DeltaAngle(facing.At, level), 1.3f, 0.7f, dt);
            gimbal.localRotation = Quaternion.Euler(0f, 0f, facing.At);
            yaw.Tick(going, 1.8f, 0.5f, dt);
            float g = yaw.At, lean = bank.Mix(0f, -side * 26f, side * 16f);
            if (!dying)
            {
                frame.Lean = new Vector3(-15f + bank.Mix(0f, -14f, 6f) - drop.Draw * 8f, g * 13f + lean * 0.5f, -g * 21f - lean + (Halved ? 5f * Mathf.Sin(t * 0.9f) : 0f));
                frame.Shift = new Vector3(0f, 0f, bank.Mix(0f, -1.6f, 1.8f));
                frame.Roll = racing ? 1.2f : 3f;
            }
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, trail = Mathf.Sin(t * 2.3f - 1.1f - i * 0.4f);
                fins[i].Aim = dying ? 0f : -g * 11f - lean * 0.6f + 2f * Mathf.Sin(t * 2.3f + i);
                flaps[i].Aim = dying ? 14f : s * (g * 13f + lean * 0.8f) + 3f * trail;
                tips[i].Aim = dying ? -20f : (racing ? 26f : 4f) + 4f * trail + s * g * 6f;
                canards[i].Aim = dying ? 10f : bank.Mix(0f, 24f, -14f) + 4f * Mathf.Sin(t * 3.1f + i * 0.8f) - drop.Draw * 12f;
                doors[i].Aim = drop.Mix(0f, 30f, 76f);
                float slow = Mathf.Clamp01(bank.Draw * 1.2f + (racing ? 0f : 0.05f + 0.05f * trail));
                for (int k = 0; k < 2; k++) if (!brakes[i * 2 + k].Limp) brakes[i * 2 + k].Aim = slow * 60f;
            }
            if (dying || State == St.Intro) gun.Rest(); else gun.Track(Tunnel.Ring(G.Player.Angle));
            for (int n = 0; n < 3; n++) PoseNozzle(nozzles[n], n, dt, dying);
            canopy.Aim = stand ? 72f : 0f;
            if (stand) PosePilot();

            if (racing && Random.value < dt * 40f) Effects.I.Sparks(tips[Random.Range(0, 2)].T.position, Wall, 1);
            if ((Halved || dying) && (smoke -= dt) <= 0f) { smoke = dying ? 0.05f : 0.12f; Vfx.I.Burn(nozzles[1].T.position, dying ? 1.5f : 0.9f, Random.value); }
        }

        /// <summary>Petals follow the throttle one after another, never all together; the main ones open wide when something is behind them.</summary>
        void PoseNozzle(Nozzle z, int n, float dt, bool dying)
        {
            bool dead = n == 1 && Halved;
            float want = dying || dead ? 0f : throttle * (n == 0 && hot ? 0.7f + 0.5f * tailed : 1f);
            z.Heat = Mathf.MoveTowards(z.Heat, want, dt * 2.6f);
            float open = n == 0 ? (racing ? Mathf.Lerp(hot ? -4f : -20f, 27f, tailed) : -18f + 10f * throttle) : -22f + 20f * Mathf.Min(1.2f, z.Heat);
            for (int k = 0; k < z.Petals.Length; k++) if (!z.Petals[k].Limp) z.Petals[k].Aim = open + 3f * Mathf.Sin(FightTime * 5f - k * 0.8f);
            for (int k = 0; k < 2; k++)
            {
                float beat = 1f + 0.12f * Mathf.Sin(FightTime * 47f + k * 2f + n) + 0.08f * Mathf.Sin(FightTime * 31f + n * 3f);
                z.Flames[k].localScale = z.Heat < 0.02f ? Vector3.zero : new Vector3(Mathf.Clamp(0.6f + z.Heat * 0.35f, 0f, 1.1f), z.Heat * beat * 0.8f, Mathf.Clamp(0.6f + z.Heat * 0.35f, 0f, 1.1f));
            }
        }

        void PosePilot()
        {
            pilot.Shift = new Vector3(0f, 1.02f, 0f);
            float up = Mathf.Clamp01((standFor - 1f) / 0.5f), down = Mathf.Clamp01((standFor - 3.1f) / 0.4f);
            salute.Reach = Vector3.Lerp(new Vector3(0.36f, 0.9f, 0.1f), new Vector3(0.16f, 1.95f, 0.22f), Tunnel.EaseInOut(up - down));
            left.Reach = new Vector3(-0.36f, 0.88f, 0.05f);
            salute.Wrist = new Vector3(0f, 0f, 70f);
            nod.Aim = -8f + 14f * Mathf.Clamp01(up - down);
            standFor += Time.deltaTime;
        }
        float standFor;

        // ---------------------------------------------------------------- hurt, and the end

        /// <summary>The left engine is shot out: dead petals, smoke, a brake plate hanging, and from now on it surges instead of running smooth.</summary>
        protected override void OnHalved()
        {
            Vfx.I.Fireball(nozzles[1].T.position, 1.8f, Fire);
            for (int k = 0; k < nozzles[1].Petals.Length; k += 2) { nozzles[1].Petals[k].Limp = true; nozzles[1].Petals[k].Droop = k % 4 == 0 ? 28f : -30f; }
            brakes[0].Limp = true; brakes[0].Droop = 40f;
            Bones.Shed(tips[0].T, new Vector3(-6f, 4f, -3f));
            Bones.Jolt(1.4f);
        }

        /// <summary>The engine burns out. It levels off, the canopy opens, and the pilot stands and salutes as it falls behind you.</summary>
        protected override IEnumerator Die()
        {
            racing = hot = false; going = 0f;
            wake?.Break();
            frame.Lean = new Vector3(-10f, 0f, 22f);
            Bones.Jolt(2f);
            // Flame-outs: each a cough of fire and a shake, each weaker than the last.
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = nozzles[i % 3].T.position;
                Vfx.I.Fireball(at, 1.7f - i * 0.3f, Fire);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 1.1f - i * 0.15f);
                nozzles[0].Heat = 1.3f - i * 0.3f;
                for (int k = i; k < 12; k += 4) { nozzles[0].Petals[k].Limp = true; nozzles[0].Petals[k].Droop = i % 2 == 0 ? 24f : -26f; nozzles[0].Petals[k].Kick(120f); }
                frame.Kick(new Vector3(0f, 0f, -2f), new Vector3(Random.Range(-30f, 30f), Random.Range(-30f, 30f), Random.Range(-40f, 40f)));
                yield return Wait(0.34f);
            }
            float to = Mathf.Cos(G.Player.Angle) > 0f ? Mathf.PI : 0f;
            frame.Lean = new Vector3(-4f, to > 1f ? 24f : -24f, 0f);
            frame.Breath = 0.35f;
            StartCoroutine(Glide(1.5f, to, 0.95f, 11f));
            yield return Wait(0.7f);
            crew.gameObject.SetActive(true);
            stand = true;
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.4f);
            yield return Wait(2.6f);
            float z0 = CurrentZ, o0 = BodyOut;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.3f)
            {
                BodyAngle = to;
                CurrentZ = Mathf.Lerp(z0, -26f, t * t);
                BodyOut = Mathf.Lerp(o0, 2.1f, t * 1.6f);      // well wide of the ring by the time it is level with you
                yield return null;
            }
            HideAll();
        }
    }

    // ================================================================ 87

    /// <summary>
    /// One of the Hydra's beams, from a moving muzzle to a slice of the ring: a thread while it warns, then a hard bright core in a sheath of
    /// charge as wide as what it kills, with arcs winding along it.
    /// </summary>
    public sealed class HydraBeam : Standing
    {
        const int Rings = 14, Sides = 8;
        System.Func<Vector3> from;
        float angle, half, wide, spray;
        Weave core, sheath, arcs;
        MeshRenderer mark;

        public static HydraBeam Create(Transform parent, System.Func<Vector3> from, float angle, float half, float warn, float hold, Color color)
        {
            HydraBeam j = New<HydraBeam>(parent, "Hydra Beam", warn, hold, false);
            j.from = from; j.angle = Tunnel.Wrap(angle); j.half = half; j.wide = Mathf.Sin(half) * Tunnel.RingRadius;
            Color veil = color; veil.a = 0.34f;
            j.sheath = new Weave(j.transform, "Sheath", Brine.Veil(veil));
            j.core = new Weave(j.transform, "Core", Look.Glow(Color.Lerp(color, Color.white, 0.45f), 1.6f));
            j.arcs = new Weave(j.transform, "Arcs", Look.Glow(Color.Lerp(color, Color.white, 0.2f), 1.7f));
            j.mark = Mark(j.transform, angle, half);
            return j;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))).magnitude < Mathf.Sin(half) + hull;

        protected override void Draw(float dt)
        {
            if (mark != null) mark.enabled = Age < WarnTime && Blink;
            core.Clear(); sheath.Clear(); arcs.Clear();
            float w = Age < WarnTime ? 0f : Live ? Mathf.Lerp(0.3f, 1f, (Age - WarnTime) / 0.07f) * (1f + 0.06f * Mathf.Sin(Age * 90f)) : 1f - Left01, thread = 0.03f + 0.05f * Warned01;
            Vector3 a = from(), b = Tunnel.Ring(angle), way = (b - a).normalized, end = b + way * 12f, side = Vector3.Cross(way, Vector3.up).normalized, up = Vector3.Cross(side, way).normalized;
            float level = (b - a).magnitude / (end - a).magnitude;
            Vector3 P(float u, float turn, float r) => Vector3.Lerp(a, end, u) + (side * Mathf.Cos(turn) + up * Mathf.Sin(turn)) * r;
            float Width(float u) => wide * w * Mathf.Lerp(0.2f, 1f, Mathf.Min(1f, u / level));
            for (int i = 0; i < Rings; i++)
            {
                float u0 = i / (float)Rings, u1 = (i + 1f) / Rings;
                Vector3 mid = Vector3.Lerp(a, end, (u0 + u1) * 0.5f);
                for (int k = 0; k < Sides; k++)
                {
                    float c0 = k * Tunnel.TwoPi / Sides, c1 = (k + 1) * Tunnel.TwoPi / Sides;
                    float r0 = Mathf.Max(thread, Width(u0) * 0.2f), r1 = Mathf.Max(thread, Width(u1) * 0.2f);
                    core.From(mid, P(u0, c0, r0), P(u0, c1, r0), P(u1, c1, r1), P(u1, c0, r1));
                    if (w > 0f) sheath.From(mid, P(u0, c0, Width(u0)), P(u0, c1, Width(u0)), P(u1, c1, Width(u1)), P(u1, c0, Width(u1)));
                }
            }
            if (w > 0f)
                for (int s = 0; s < 3; s++)
                    for (int i = 0; i < Rings * 2; i++)
                    {
                        float u0 = i / (Rings * 2f), u1 = (i + 1f) / (Rings * 2f), c0 = s * 2.1f + u0 * 15f - Age * 34f, c1 = s * 2.1f + u1 * 15f - Age * 34f;
                        float n0 = 0.86f + 0.3f * (Forms.Hash(i, s + (int)(Age * 24f)) - 0.5f), n1 = 0.86f + 0.3f * (Forms.Hash(i + 1, s + (int)(Age * 24f)) - 0.5f), thick = 0.06f * wide * w;
                        arcs.Both(P(u0, c0, Width(u0) * n0), P(u1, c1, Width(u1) * n1), P(u1, c1, Width(u1) * n1 + thick), P(u0, c0, Width(u0) * n0 + thick));
                    }
            core.Done(); sheath.Done(); arcs.Done();
            if (Live && (spray -= dt) <= 0f)
            {
                spray = 0.05f;
                Vfx.I.Wake(a, new Color(0.3f, 0.6f, 0.9f), 1.2f + wide);
                Effects.I.Sparks(b + (Vector3)Random.insideUnitCircle * wide, new Color(0.5f, 0.85f, 1f), 1);
            }
        }
    }

    /// <summary>
    /// Stage 87, THE DROWNED QUARTER: an armoured submersible warship, surfaced across the street, with five segmented necks and a cannon in
    /// each head between hinged jaws. Break one and its share of the reactor goes to the rest. With a single neck left there is more than
    /// it can carry, and the armour over the reactor deck has to lift.
    /// </summary>
    public sealed partial class Hydra : KitBoss
    {
        static readonly Color Lit = new Color(1f, 0.2f, 0.03f), Ion = new Color(0.16f, 0.62f, 1f), Pale = new Color(0.85f, 1f, 1.05f), Dull = new Color(0.5f, 0.56f, 0.6f);
        const int Necks = 5, Links = 7, Jaws = 4, Plates = 6;
        const float Long = 0.95f, Root = 4.25f;

        /// <summary>Every head locks down for a moment when one is lost, while its power goes round the others; the last can't be broken at all.</summary>
        sealed class Settling : Lock
        {
            public float Left;
            public bool Last;
            public override void Tick(float dt, KitBoss boss) => Left -= dt;
            public override bool Open(Part p) => Left <= 0f && !Last;
        }

        sealed class Neck
        {
            public Part Part;
            public float Angle, Load, Heat;
            public Transform Head, Barrel, Muzzle;
            public MeshRenderer Glow;
            public readonly Transform[] Link = new Transform[Links];
            public readonly Skeleton.Hinge[] Jaw = new Skeleton.Hinge[Jaws];
            public Skeleton.Chain Chain;
            public Skeleton.Hinge Nod;
            public readonly Skeleton.Beat Shot = new Skeleton.Beat(0.62f, 0.12f, 0.75f, 0.7f);
            public bool Broken;
        }

        readonly Neck[] necks = new Neck[Necks];
        readonly Skeleton.Hinge[] deck = new Skeleton.Hinge[Plates], planes = new Skeleton.Hinge[2], vents = new Skeleton.Hinge[6];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        Skeleton.Float keel;
        Settling heads;
        Transform hull, radar;
        Material steel, pale, dark, worn, warn;
        float rattle, surge, smoke;
        bool open;
        int broken, last;

        protected override float Uptime => 0.55f;
        protected override bool HullTurns => false;
        protected override float BodyDepth => 2f;

        static Transform Joint(Transform on, string name, Vector3 at) => Smith.Node(on, name, at);
        static Transform Joint(Transform on, string name, Vector3 at, Quaternion q) { Transform t = Smith.Node(on, name, at); t.localRotation = q; return t; }
        static Kitbash.Job Of(string name, Color tint) => Kitbash.Of(name).Paint(Livery.Grey, tint, 0f);
        static readonly Vector3 Fore = new Vector3(0f, 180f, 0f);

        /// <summary>How far round from the top a head is held, radians. The necks leave the hull closer together than that and arch out.</summary>
        static float Fan(int i) => (i - (i > 2 ? Necks : 0)) * Tunnel.TwoPi / Necks;
        static float RootOf(int i) => Mathf.PI * 0.5f + Fan(i) * 0.68f;

        // ---------------------------------------------------------------- the hull

        protected override void Build()
        {
            Body.Radius = 4.6f;
            steel = Skins.Of(Surface.Plate, new Color(0.1f, 0.14f, 0.165f), 3f, 0.04f);
            pale = Skins.Of(Surface.Plate, new Color(0.2f, 0.235f, 0.25f), 2.6f, 0.04f);
            dark = Skins.Of(Surface.Plate, new Color(0.055f, 0.062f, 0.072f), 1.4f, 0.02f);
            worn = Skins.Of(Surface.Plate, new Color(0.27f, 0.285f, 0.3f), 1.4f, 0.03f);
            warn = Skins.Of(Surface.Hazard, new Color(0.42f, 0.27f, 0.05f), 1.1f, 0.06f);
            hull = NewNode("Hull");
            hull.localScale = Vector3.one * 0.9f;
            hull.localPosition = new Vector3(0f, -0.5f, 0f);
            BuildHull();
            BuildDeck();
            heads = new Settling();
            for (int i = 0; i < Necks; i++) BuildNeck(i, Fan(i));
            keel = Bones.Hang(hull, 0.6f, 0.35f);
            keel.Breath = 0.16f; keel.Roll = 1.8f;

            Heart("Reactor", 48, Ion, 0.7f, -0.5f);
            Ride(Core, Joint(hull, "Reactor", new Vector3(0f, 0f, -0.55f)));
            for (int i = 0; i < 3; i++) Lamp(Core.T, Foundry.Lathe("hydra ring" + i, 8, new Vector2(0f, 0.8f + i * 0.5f), new Vector2(-0.14f, 0.94f + i * 0.5f), new Vector2(0f, 1.08f + i * 0.5f)), new Vector3(0f, 0f, 0.15f + i * 0.14f));
            BuildVessel();
            for (int k = 0; k < 4; k++) MeshKit.Child(Core.T, "Rod", Foundry.Hull("hydra rod", new Foundry.Rib(0.2f, 0.26f, 0.26f, 0.08f), new Foundry.Rib(1.9f, 0.2f, 0.2f, 0.06f)), worn, Vector3.zero, Vector3.zero).transform.localRotation = Quaternion.LookRotation(Forge.Polar((k + 0.5f) * Mathf.PI * 0.5f, 1f, 0.12f), Vector3.back);
        }

        void BuildHull()
        {
            Transform body = Joint(hull, "Pressure Hull", Vector3.zero);
            // The main hull, bow on, wide and low; its forebody is cut off square round the reactor deck.
            Of("VoidWhale_Main_Body", Dull).Fill(8.4f, 5.2f, 10f).Put(body, new Vector3(0f, -0.3f, 7.2f), Fore);
            Of("VoidWhale_Main_Link", Dull).Fill(8.9f, 5.8f, 2.6f).Put(body, new Vector3(0f, -0.2f, 2.3f), Fore);
            MeshKit.Child(body, "Forebody", Foundry.Lathe("hydra forebody", 8, new Vector2(0.9f, 2.5f), new Vector2(-0.85f, 2.66f), new Vector2(-1.05f, 2.95f), new Vector2(-0.85f, 3.35f), new Vector2(0.5f, 4.35f), new Vector2(3.4f, 4.5f)), steel, Vector3.zero, new Vector3(0f, 0f, 22.5f)).transform.localScale = new Vector3(1.1f, 0.92f, 1f);
            MeshKit.Child(body, "Well", Foundry.Lathe("hydra well", 8, new Vector2(1.1f, 0f), new Vector2(0.95f, 2.5f), new Vector2(-0.85f, 2.64f)), dark, Vector3.zero, new Vector3(0f, 0f, 22.5f)).transform.localScale = new Vector3(1.1f, 0.92f, 1f);
            // Laid armour on each of the eight faces round it: a plate, a smaller one lapped on that, their bolts.
            for (int i = 0; i < 8; i++)
            {
                Transform face = Joint(body, "Face", Vector3.zero, Quaternion.Euler(0f, 0f, i * 45f));
                float r = i % 4 == 0 ? 3.85f * 1.05f : i % 2 == 0 ? 3.85f * 0.9f : 3.85f * 0.98f;
                MeshKit.Child(face, "Plate", Foundry.Hull("hydra plate", new Foundry.Rib(-0.72f, 2.2f, 0.16f, 0.1f), new Foundry.Rib(-0.5f, 2.5f, 0.24f, 0.1f), new Foundry.Rib(0.6f, 2.9f, 0.24f, 0.1f)), i % 2 == 0 ? pale : steel, new Vector3(r, 0f, -0.3f), Vector3.zero).transform.localRotation = Quaternion.LookRotation(new Vector3(0.62f, 0f, 0.78f), new Vector3(0.78f, 0f, -0.62f));
                MeshKit.Child(face, "Lap", Foundry.Hull("hydra lap", new Foundry.Rib(-0.42f, 1.1f, 0.14f, 0.05f), new Foundry.Rib(0.3f, 1.4f, 0.14f, 0.05f)), i % 2 == 0 ? steel : worn, new Vector3(r + 0.06f, 0f, -0.5f), Vector3.zero).transform.localRotation = Quaternion.LookRotation(new Vector3(0.62f, 0f, 0.78f), new Vector3(0.78f, 0f, -0.62f));
                for (int e = -1; e <= 1; e += 2) MeshKit.Child(face, "Bolt", MeshKit.Prism(6, 0.09f, 0.14f), worn, new Vector3(r - 0.36f, e * 0.85f, -0.95f), Vector3.zero);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // Outer hulls with ram bows, on heavy pylons, and what they carry.
                Of("VoidWhale_Main_Side", Dull).Fill(2.7f, 2.8f, 10f).Mirror(s < 0).Put(body, new Vector3(s * 5.7f, -3f, 5.2f), Fore);
                MeshKit.Child(body, "Ram", Foundry.Hull("hydra ram", new Foundry.Rib(-4.4f, 0.16f, 0.5f, 0.05f, -0.75f), new Foundry.Rib(-3.2f, 0.9f, 1.35f, 0.25f, -0.4f), new Foundry.Rib(-1.4f, 1.9f, 2.2f, 0.5f, -0.1f), new Foundry.Rib(0.4f, 2.5f, 2.6f, 0.6f)), steel, new Vector3(s * 5.7f, -3f, 0f), Vector3.zero);
                MeshKit.Child(body, "Ram edge", Foundry.Hull("hydra ram edge", new Foundry.Rib(-4.75f, 0.06f, 0.2f, 0.02f, -0.85f), new Foundry.Rib(-3.1f, 0.5f, 0.3f, 0.08f, -1f), new Foundry.Rib(-0.6f, 0.7f, 0.34f, 0.1f, -1.25f)), worn, new Vector3(s * 5.7f, -3f, 0f), Vector3.zero);
                MeshKit.Child(body, "Chevron", MeshKit.Box(new Vector3(0.06f, 0.75f, 1.5f)), warn, new Vector3(s * 6.88f, -2.75f, -0.35f), new Vector3(0f, s * 7f, 0f));
                Of("VoidWhale_Main_Corner", Dull).Fill(3.4f, 1.7f, 4f).Mirror(s < 0).Put(body, new Vector3(s * 3.9f, -2.3f, 2.4f), new Vector3(0f, 180f, s * 18f));
                Of("Storage_Tank", Dull).Fill(1.3f, 1.3f, 5f).Put(body, new Vector3(s * 3.5f, -3.9f, 3.2f), Fore);
                Of("GalacticLeopard_Main_Wing", Dull).Fill(0.6f, 3.4f, 4.2f).Pivot(0f, -1f, 0f).Put(body, new Vector3(s * 5.9f, -1.8f, 7f), new Vector3(0f, 180f, s * -12f));
                Of("HyperFalcon_Vents", Dull).Fit(1.6f).Mirror(s < 0).Put(body, new Vector3(s * 4.2f, 1.4f, 3.4f), new Vector3(0f, 180f, s * -50f));
            }
            // The sail stands behind the necks: a bridge with armoured slits, periscope and mast.
            Of("VoidWhale_Main_Ridge", Dull).Fill(4.4f, 2.2f, 7f).Put(body, new Vector3(0f, 3f, 7f), Fore);
            Of("VoidWhale_Parts_Bridge", Dull).Fill(4f, 2.6f, 4.6f).Put(body, new Vector3(0f, 5f, 6.6f), Fore);
            MeshKit.Child(body, "Brow", Foundry.Hull("hydra brow", new Foundry.Rib(-0.7f, 3.5f, 0.2f, 0.08f), new Foundry.Rib(0.5f, 4.2f, 0.5f, 0.14f)), steel, new Vector3(0f, 5.75f, 4.35f), new Vector3(14f, 0f, 0f));
            MeshKit.Child(body, "Slit", MeshKit.Box(new Vector3(2.9f, 0.1f, 0.08f)), Look.Glow(Lit, 1.1f), new Vector3(0f, 5.42f, 4.12f), Vector3.zero);
            Of("Bridge_Antenna", Dull).Fill(0.24f, 5f, 0.24f).Pivot(0f, -1f, 0f).Put(body, new Vector3(1.2f, 6f, 7.2f));
            Of("Bridge_AntennaBase", Dull).Fill(0.7f, 2.4f, 0.8f).Pivot(0f, -1f, 0f).Put(body, new Vector3(-1.1f, 6f, 6.8f));
            // The five turntables the necks stand on, each braced into the hull.
            for (int i = 0; i < Necks; i++)
            {
                float a = RootOf(i);
                Transform seat = Joint(body, "Seat", Forge.Polar(a, Root - 0.35f, 1f), Quaternion.LookRotation(Forge.Polar(a, 1f), Vector3.back));
                Of("Bridge_TurretBase", Dull).Fill(2.9f, 0.8f, 2.9f).Put(seat, Vector3.zero, new Vector3(90f, 0f, 0f));
                Of("Bridge_TurretHexagonal", Dull).Fill(2.2f, 0.6f, 2.2f).Put(seat, new Vector3(0f, 0f, 0.35f), new Vector3(90f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2) Of("VoidWhale_Parts_Buffer", Dull).Fill(0.6f, 0.8f, 2f).Put(seat, new Vector3(s * 1.25f, 0.2f, -0.5f), new Vector3(0f, s * -14f, 0f));
            }
            Kitbash.Join(body);

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                // Dive planes, on their shafts.
                Transform plane = Joint(hull, "Dive Plane", new Vector3(s * 7f, -3f, 2.4f));
                Of("GalacticLeopard_Main_Wing", Pale).Fill(0.36f, 2.7f, 2.6f).Pivot(0f, -1f, 0f).Put(plane, Vector3.zero, new Vector3(0f, 180f, s * -98f));
                Of("Cylinderical_Joint", Dull).Fill(0.8f, 0.8f, 0.9f).Put(plane, Vector3.zero, new Vector3(0f, 90f, 0f));
                Kitbash.Join(plane);
                planes[i] = Bones.Bend(plane, Vector3.right, -35f, 35f, 0.9f, 0.6f);
                // A twin mount on each outer hull that follows you.
                Transform mount = Joint(hull, "Mount", new Vector3(s * 5.7f, -1.35f, -0.4f), Quaternion.Euler(0f, 180f, 0f));
                Of("Bridge_TurretRotator", Dull).Fill(1.1f, 0.9f, 1.4f).Put(mount);
                Transform barrel = Joint(mount, "Guns", new Vector3(0f, 0.2f, 0.4f));
                for (int e = -1; e <= 1; e += 2) Of("Bridge_TurretGun", Dull).Fill(0.3f, 0.36f, 2.2f).Put(barrel, new Vector3(e * 0.3f, 0f, 0.8f));
                Kitbash.Join(barrel); Kitbash.Join(mount, barrel);
                guns[i] = Bones.Gun(mount, barrel, 70f, 60f, 25f, 90f);
            }
            for (int i = 0; i < vents.Length; i++)
            {
                // Ballast vents down the shoulders, that lift one after another.
                float s = i % 2 == 0 ? -1f : 1f;
                Transform v = Joint(hull, "Ballast Vent", new Vector3(s * 5.1f, -1.5f, 2f + (i / 2) * 1.5f), Quaternion.Euler(0f, 0f, s * -10f));
                MeshKit.Child(v, "Louvre", Foundry.Hull("hydra vent", new Foundry.Rib(0f, 1.5f, 0.12f, 0.04f), new Foundry.Rib(1.2f, 1.4f, 0.1f, 0.04f)), pale, Vector3.zero, Vector3.zero);
                vents[i] = Bones.Bend(v, Vector3.right, -65f, 2f, 1.6f, 0.4f);
            }
            radar = Joint(hull, "Radar", new Vector3(-1.1f, 8.6f, 6.8f));
            Of("Bridge_Dish", Dull).Fill(1.8f, 1f, 0.5f).Put(radar, new Vector3(0f, 0.3f, -0.2f), Fore);
        }

        /// <summary>The armour over the reactor: three plates a side, each hinged on the coaming and thrown back on a ram.</summary>
        void BuildDeck()
        {
            for (int i = 0; i < Plates; i++)
            {
                float s = i < 3 ? -1f : 1f; int row = i % 3 - 1;
                float reach = row == 0 ? 2.55f : 2.1f;
                Transform p = Joint(hull, "Deck Armour", new Vector3(s * reach, row * 1.56f, -1.12f), Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f));
                float w = 1.5f;
                // Laid out from its hinge toward the middle (-x here); the two sides meet in a stepped seam.
                MeshKit.Child(p, "Slab", Foundry.Hull("hydra slab" + reach, new Foundry.Rib(0f, w, 0.26f, 0.05f), new Foundry.Rib(reach * 0.55f, w, 0.42f, 0.09f), new Foundry.Rib(reach - 0.04f, w - 0.1f, 0.3f, 0.06f)), row == 0 ? steel : pale, Vector3.zero, Vector3.zero).transform.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.back * (s > 0f ? 1f : -1f));
                Transform top = Joint(p, "Face", new Vector3(0f, 0f, s > 0f ? 0f : 0f), Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f));      // back to looking the hull's way
                MeshKit.Child(top, "Rib", MeshKit.Box(new Vector3(reach * 0.8f, 0.2f, 0.16f)), dark, new Vector3(-s * reach * 0.5f, 0.32f, -0.24f), Vector3.zero);
                MeshKit.Child(top, "Rib", MeshKit.Box(new Vector3(reach * 0.8f, 0.2f, 0.16f)), dark, new Vector3(-s * reach * 0.5f, -0.32f, -0.24f), Vector3.zero);
                MeshKit.Child(top, "Edge", MeshKit.Box(new Vector3(0.24f, w - 0.2f, 0.2f)), warn, new Vector3(-s * (reach - 0.26f), 0f, -0.14f), Vector3.zero);
                for (int e = -1; e <= 1; e += 2)
                {
                    MeshKit.Child(top, "Knuckle", MeshKit.Prism(8, 0.2f, 0.34f), worn, new Vector3(0f, e * 0.5f, 0f), new Vector3(90f, 0f, 0f));
                    for (int b = 0; b < 3; b++) MeshKit.Child(top, "Bolt", MeshKit.Prism(6, 0.07f, 0.12f), worn, new Vector3(-s * reach * (0.2f + 0.28f * b), e * 0.6f, -0.2f), Vector3.zero);
                }
                Kitbash.Join(p);
                deck[i] = Bones.Bend(p, Vector3.up, -4f, 118f, 1.5f, 0.32f);
                Transform foot = Joint(hull, "Ram foot", new Vector3(s * (reach + 0.5f), row * 1.56f + 0.05f, 0.3f)), lug = Joint(p, "Ram lug", new Vector3(-0.7f, 0f, 0.1f));
                MeshKit.Child(foot, "Cylinder", Foundry.Lathe("hydra ram foot", 8, new Vector2(-0.1f, 0f), new Vector2(-0.1f, 0.13f), new Vector2(0.7f, 0.12f), new Vector2(0.7f, 0f)), worn, Vector3.zero, Vector3.zero);
                MeshKit.Child(lug, "Rod", Foundry.Lathe("hydra ram rod", 8, new Vector2(-0.1f, 0f), new Vector2(-0.1f, 0.08f), new Vector2(0.9f, 0.07f), new Vector2(0.9f, 0f)), pale, Vector3.zero, Vector3.zero);
                Bones.Push(foot, lug);
            }
        }

        // ---------------------------------------------------------------- the necks

        /// <summary>Seven armoured segments on ball joints, out from the hull and round until the head looks at you.</summary>
        void BuildNeck(int i, float fan)
        {
            float a = RootOf(i), over = fan * Mathf.Rad2Deg * 0.52f / (Links - 1);
            var n = necks[i] = new Neck { Angle = Tunnel.Wrap(Mathf.PI * 0.5f + fan), Load = 0.35f };
            Transform on = hull;
            for (int k = 0; k < Links; k++)
            {
                Transform l = n.Link[k] = Joint(on, "Segment", k == 0 ? Forge.Polar(a, Root, 1f) : new Vector3(0f, 0f, Long), k == 0 ? Quaternion.LookRotation(Forge.Polar(a, 1f, 0.15f), Vector3.back) : Quaternion.Euler(-14.5f, -over, 0f));
                float w = 0.82f - 0.035f * k;
                MeshKit.Child(l, "Ball", MeshKit.Ico(w * 0.78f, 2), dark, Vector3.zero, Vector3.zero);
                // An eight-sided shell, flared over the ball of the one before, and lapped plates on its back and flanks.
                MeshKit.Child(l, "Shell", Foundry.Lathe("hydra shell" + k, 8, new Vector2(0.02f, w * 0.8f), new Vector2(0.06f, w * 1.06f), new Vector2(0.3f, w * 1.1f), new Vector2(0.62f, w * 0.86f), new Vector2(0.86f, w * 0.78f), new Vector2(0.88f, w * 0.5f)), k % 2 == 0 ? steel : pale, Vector3.zero, new Vector3(0f, 0f, 22.5f));
                MeshKit.Child(l, "Band", Foundry.Lathe("hydra band" + k, 8, new Vector2(0.1f, w * 1.04f), new Vector2(0.12f, w * 1.16f), new Vector2(0.24f, w * 1.16f), new Vector2(0.26f, w * 1.04f)), worn, Vector3.zero, new Vector3(0f, 0f, 22.5f));
                // Its back is the side away from the hull (+y looks at you at the root), ridged down its length.
                MeshKit.Child(l, "Scute", Foundry.Hull("hydra scute" + k, new Foundry.Rib(-0.22f, 0.12f, 0.5f, 0.03f, 0.3f), new Foundry.Rib(0.1f, w * 0.75f, 0.42f, 0.08f, 0.06f), new Foundry.Rib(0.8f, w * 0.6f, 0.16f, 0.05f)), k % 2 == 0 ? pale : steel, new Vector3(0f, w * 1.02f, 0f), Vector3.zero);
                for (int s = -1; s <= 1; s += 2)
                {
                    MeshKit.Child(l, "Flank", Foundry.Hull("hydra flank" + k, new Foundry.Rib(-0.1f, 0.12f, w * 0.7f, 0.03f), new Foundry.Rib(0.55f, 0.16f, w * 0.8f, 0.05f)), k % 2 == 0 ? steel : dark, new Vector3(s * w * 1.05f, -0.1f, 0.1f), Vector3.zero);
                    MeshKit.Child(l, "Cable", Foundry.Rod("hydra cable" + k + s, 6, 0.085f, 0.085f, new Vector3(s * w * 0.6f, -w * 0.72f, -0.25f), new Vector3(s * w * 0.72f, -w * 0.98f, 0.2f), new Vector3(s * w * 0.55f, -w * 0.66f, 0.8f)), dark, Vector3.zero, Vector3.zero);
                }
                Kitbash.Join(l);
                on = l;
            }
            BuildHead(n, on);
            n.Chain = Bones.String(n.Link, 2f, 0.78f, 0.08f);

            n.Part = WeakPoint("Cannon Head", n.Angle, 0.33f, 10, Lit, 1.05f, -3f, 1f);
            Lamp(n.Part.T, Foundry.Lathe("hydra lamp", 8, new Vector2(0.72f, 1f), new Vector2(0.78f, 1.13f), new Vector2(0.94f, 1.13f), new Vector2(1f, 1f)), Vector3.zero);
            for (int s = -1; s <= 1; s += 2) Lamp(n.Part.T, Foundry.Hull("hydra tell", new Foundry.Rib(-0.45f, 0.07f, 0.12f, 0.02f), new Foundry.Rib(0.45f, 0.07f, 0.12f, 0.02f)), new Vector3(s * 0.93f, 0.52f, 0.2f));
            Ride(n.Part, n.Head);
            Guard(heads, n.Part);
        }

        /// <summary>A gun house on the end of the neck; the barrel slides in it, and four armoured jaws shut over the muzzle.</summary>
        void BuildHead(Neck n, Transform on)
        {
            Transform head = n.Head = Joint(on, "Head", new Vector3(0f, 0f, Long));
            head.localScale = Vector3.one * 1.15f;
            MeshKit.Child(head, "Ball", MeshKit.Ico(0.55f, 2), dark, Vector3.zero, Vector3.zero);
            Of("SpaceExcalibur_Body_02", Dull).Fill(1.7f, 1.6f, 1.9f).Put(head, new Vector3(0f, 0f, 0.45f));
            MeshKit.Child(head, "Mantlet", Foundry.Lathe("hydra mantlet", 8, new Vector2(0.6f, 0.9f), new Vector2(1.1f, 0.98f), new Vector2(1.35f, 0.82f), new Vector2(1.4f, 0.52f), new Vector2(0.7f, 0.48f)), steel, Vector3.zero, new Vector3(0f, 0f, 22.5f));
            MeshKit.Child(head, "Crest", Foundry.Hull("hydra crest", new Foundry.Rib(-0.95f, 0.1f, 0.16f, 0.03f, 0.5f), new Foundry.Rib(-0.2f, 0.62f, 0.4f, 0.1f, 0.16f), new Foundry.Rib(1.1f, 0.8f, 0.22f, 0.08f)), pale, new Vector3(0f, 0.86f, 0.15f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Of("Bridge_TurretLock", Dull).Fill(0.5f, 0.7f, 1f).Mirror(s < 0).Put(head, new Vector3(s * 0.95f, -0.1f, 0.35f));
                MeshKit.Child(head, "Horn", Foundry.Hull("hydra horn" + s, new Foundry.Rib(-1.35f, 0.05f, 0.08f, 0.02f, 0.4f), new Foundry.Rib(-0.3f, 0.24f, 0.34f, 0.07f, 0.1f), new Foundry.Rib(0.5f, 0.3f, 0.3f, 0.08f)), steel, new Vector3(s * 0.72f, 0.66f, 0.1f), new Vector3(0f, s * -16f, 0f));
            }
            Kitbash.Join(head);
            n.Barrel = Joint(head, "Barrel", new Vector3(0f, 0f, 0.9f));
            MeshKit.Child(n.Barrel, "Tube", Foundry.Lathe("hydra barrel", 12, new Vector2(-0.6f, 0.4f), new Vector2(0.5f, 0.38f), new Vector2(0.55f, 0.46f), new Vector2(0.75f, 0.46f), new Vector2(0.8f, 0.34f), new Vector2(1.45f, 0.32f), new Vector2(1.5f, 0.44f), new Vector2(1.95f, 0.44f), new Vector2(1.98f, 0.27f), new Vector2(1.2f, 0.22f), new Vector2(1.2f, 0f)), worn, Vector3.zero, Vector3.zero);
            for (int k = 0; k < 4; k++) MeshKit.Child(n.Barrel, "Rail", MeshKit.Box(new Vector3(0.12f, 0.12f, 1.1f)), dark, Forge.Polar(k * Mathf.PI * 0.5f + 0.785f, 0.42f, 1.05f), Vector3.zero);
            Kitbash.Join(n.Barrel);
            n.Glow = MeshKit.Child(n.Barrel, "Charge", Foundry.Lathe("hydra charge", 12, new Vector2(1.96f, 0.26f), new Vector2(1.5f, 0.2f), new Vector2(1.5f, 0f)), Look.Glow(Ion, 1.8f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            n.Muzzle = Joint(n.Barrel, "Muzzle", new Vector3(0f, 0f, 2f));
            for (int k = 0; k < Jaws; k++)
            {
                float b = k * Tunnel.TwoPi / Jaws + Mathf.PI * 0.5f;
                bool big = k % 2 == 0;      // over and under; the ones at the sides are narrower
                Transform jaw = Joint(head, "Jaw", Forge.Polar(b, 0.74f, 1.05f), Quaternion.Euler(0f, 0f, b * Mathf.Rad2Deg - 90f));
                float w = big ? 1.15f : 0.8f;
                MeshKit.Child(jaw, "Plate", Foundry.Hull("hydra jaw" + big, new Foundry.Rib(-0.15f, w * 0.8f, 0.24f, 0.07f), new Foundry.Rib(0.45f, w, 0.32f, 0.1f, 0.06f), new Foundry.Rib(1.3f, w * 0.72f, 0.24f, 0.07f, -0.04f), new Foundry.Rib(1.95f, w * 0.22f, 0.12f, 0.03f, -0.22f)), big ? steel : pale, Vector3.zero, Vector3.zero);
                MeshKit.Child(jaw, "Lap", Foundry.Hull("hydra jaw lap" + big, new Foundry.Rib(0.1f, w * 0.5f, 0.12f, 0.04f), new Foundry.Rib(1.1f, w * 0.4f, 0.1f, 0.03f, -0.03f)), big ? pale : steel, new Vector3(0f, 0.2f, 0f), Vector3.zero);
                MeshKit.Child(jaw, "Hinge", MeshKit.Prism(8, 0.15f, w * 0.95f), worn, Vector3.zero, new Vector3(0f, 90f, 0f));
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(jaw, "Claw", Foundry.Hull("hydra claw", new Foundry.Rib(0f, 0.14f, 0.2f, 0.03f), new Foundry.Rib(0.5f, 0.03f, 0.05f, 0.01f, -0.2f)), worn, new Vector3(s * w * 0.3f, -0.1f, 1.35f), Vector3.zero);
                Kitbash.Join(jaw);
                n.Jaw[k] = Bones.Bend(jaw, Vector3.right, -75f, 30f, 3.6f, 0.34f);       // positive shuts it in on the middle
            }
            n.Nod = Bones.Bend(head, Vector3.right, -40f, 40f, 1.8f, 0.4f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            if (broken < Necks - 1) yield return Volley();
            else yield return Overcharge();
        }

        /// <summary>Each head that is left takes its turn to rear back and fire where you are. The fewer there are, the more each carries; for a few
        /// seconds after one is lost they fire faster too, so two broken together cost more than two with a pause between.</summary>
        IEnumerator Volley()
        {
            int left = Necks - broken;
            for (int k = 0; k < left + 1 && broken < Necks - 1; k++)
            {
                Neck n = Next();
                if (n == null) { yield return Wait(0.3f); continue; }
                StartCoroutine(Fire(n, 0.17f + 0.045f * broken + (surge > 0f ? 0.03f : 0f), 0.55f + 0.08f * broken));
                if (k % 2 == 1) for (int g = 0; g < 2; g++) guns[g].Fire();
                yield return Wait(Mathf.Lerp(1.15f, 0.85f, broken / 4f) * (surge > 0f ? 0.75f : 1f));
            }
            yield return Wait(1.3f);
        }

        Neck Next()
        {
            for (int k = 1; k <= Necks; k++)
            {
                Neck n = necks[(last + k * 2) % Necks];
                if (n.Broken || n.Shot.Busy) continue;
                last = System.Array.IndexOf(necks, n);
                return n;
            }
            return null;
        }

        IEnumerator Fire(Neck n, float half, float hold)
        {
            n.Shot.Go();
            AudioHub.I.Play(Sfx.Warning, 0.3f, 0.7f + 0.1f * broken);
            yield return Wait(0.2f);
            if (n.Broken) yield break;
            G.AddHazard(HydraBeam.Create(G.HazardRoot, () => n.Muzzle.position, G.Player.Angle, half, 0.62f, hold, Color.Lerp(Ion, new Color(0.75f, 0.4f, 1f), broken / 4f)));
            while (!n.Shot.Landed && !n.Broken) yield return null;
            if (n.Broken) yield break;
            n.Heat = 1f;
            n.Chain.Crack(new Vector3(-90f, Random.Range(-60f, 60f), 0f));
            keel.Kick(new Vector3(0f, 0f, 1.2f), new Vector3(-10f, 0f, 0f));
            Juice.I.Shake(0.12f + 0.05f * broken);
            AudioHub.I.Play(Sfx.Boom, 0.5f, 0.8f);
        }

        /// <summary>All of it goes to one neck. The hull drums while it charges, the plates of the reactor deck are thrown back one after
        /// another, and for as long as that head fires they stand open.</summary>
        IEnumerator Overcharge()
        {
            Neck n = System.Array.Find(necks, x => !x.Broken);      // none, if a bomb took the last two together
            rattle = 1f;
            Warn();
            yield return Wait(0.9f);
            foreach (int k in new[] { 1, 4, 0, 5, 2, 3 })
            {
                deck[k].Aim = 108f; deck[k].Kick(240f);
                AudioHub.I.Play(Sfx.Ping, 0.4f, 0.6f);
                yield return Wait(0.07f);
            }
            rattle = 0f; open = true;
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.4f);
            Juice.I.Shake(0.3f);
            for (int k = 0; k < (Health01 < 0.25f ? 4 : 3); k++)
            {
                if (n != null) StartCoroutine(Fire(n, 0.38f, 0.7f));
                yield return Wait(1.75f);
            }
            open = false;
            yield return Wait(0.3f);
            foreach (Skeleton.Hinge p in deck) p.Aim = 0f;
            Juice.I.Shake(0.15f);
            yield return Wait(0.5f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            if (Form == 2) { PoseLoose(dt); return; }
            bool dying = State == St.Dying;
            float t = FightTime;
            CoreOpen = open && State == St.Fight;
            surge -= dt;
            radar.localRotation = Quaternion.Euler(0f, dying ? radar.localEulerAngles.y + 8f * dt : t * 75f, 0f);
            if (!dying)
            {
                keel.Lean = new Vector3(open ? -6f : 2f * Mathf.Sin(t * 0.7f), 0f, (Halved ? 5f : 0f) + 2f * Mathf.Sin(t * 0.5f));
                if (rattle > 0f && Random.value < dt * 18f) { deck[Random.Range(0, Plates)].Kick(Random.Range(60f, 130f)); keel.Kick(Random.insideUnitSphere, Random.insideUnitSphere * 14f); }
                for (int i = 0; i < 2; i++) { if (!planes[i].Limp) planes[i].Aim = 14f * Mathf.Sin(t * 0.7f + i * 0.5f); guns[i].Track(G.Player.Position); }
                for (int i = 0; i < vents.Length; i++) vents[i].Aim = rattle > 0f || open ? -58f : -30f * Mathf.Max(0f, Mathf.Sin(t * 0.9f - i / 2 * 0.7f) - 0.4f);
            }
            for (int i = 0; i < Necks; i++) PoseNeck(necks[i], i, dt, t, dying);
            if ((smoke -= dt) <= 0f)
            {
                smoke = 0.09f;
                foreach (Neck n in necks) if (n.Broken) { Vfx.I.Wake(n.Link[Links - 1].position, new Color(0.16f, 0.1f, 0.06f), 1.3f); if (Random.value < 0.4f) Effects.I.Sparks(n.Link[Links - 1].position, Yard.Hot, 2); }
            }
        }

        void PoseNeck(Neck n, int i, float dt, float t, bool dying)
        {
            n.Shot.Tick(dt);
            n.Heat = Mathf.MoveTowards(n.Heat, 0f, dt * 1.6f);
            n.Load = Mathf.MoveTowards(n.Load, n.Broken ? 0f : Mathf.Clamp01(0.25f + 0.15f * broken + 0.6f * n.Shot.Draw), dt * 2f);
            n.Barrel.localPosition = new Vector3(0f, 0f, 0.9f - 0.55f * n.Heat * n.Heat);      // recoil, run out again slowly
            n.Glow.transform.localScale = new Vector3(1f, 1f, n.Load > 0.05f ? 1f : 0.01f);
            if (n.Broken || dying) return;
            // They weave one after another like a nest of snakes; to fire, one curls back on itself, opens and whips out at you.
            float shut = heads.Left > 0f ? 1f : 0f, toYou = Tunnel.Delta(n.Angle, G.Player.Angle), strike = n.Shot.Mix(0f, 1f, -1f), over = heads.Last ? 1f : 0f;
            n.Chain.Bend = new Vector3(10f * Mathf.Sin(t * 0.8f + i * 1.3f) + 62f * Mathf.Max(0f, strike) - 34f * Mathf.Max(0f, -strike) + shut * 22f + over * 6f * Mathf.Sin(t * 21f), Mathf.Clamp(toYou, -1f, 1f) * 26f * (0.4f + n.Shot.Draw), 0f);
            n.Chain.Swim = new Vector3(1.6f, 2.2f, 0f) * (1f - 0.8f * n.Shot.Draw);
            n.Chain.Beats = 0.2f + 0.03f * broken; n.Chain.Waves = 0.5f;
            n.Nod.Aim = -24f * n.Shot.Draw + 14f * n.Shot.Blow + 5f * Mathf.Sin(t * 1.3f + i * 2f);
            for (int k = 0; k < Jaws; k++) n.Jaw[k].Aim = n.Shot.Mix(9f + 4f * Mathf.Sin(t * 2.1f + i) - over * 14f, -30f, -58f) + shut * 8f;
        }

        // ---------------------------------------------------------------- hurt, and the end

        /// <summary>The head tears off and the neck drops, sparking; every head that is left jerks as its share arrives.</summary>
        protected override void OnPartDestroyed(Part p)
        {
            if (p.Form == 2) { InjectorGone(p); return; }
            Neck n = System.Array.Find(necks, x => x.Part == p);
            n.Broken = true;
            broken++;
            Vector3 way = n.Head.position - CentrePos;
            Bones.Shed(n.Head, new Vector3(way.x * 0.9f, way.y * 0.9f + 5f, -4f));
            n.Chain.Limp = true;
            n.Chain.Crack(new Vector3(260f, Random.Range(-140f, 140f), 0f));
            keel.Kick(Vector3.zero, new Vector3(-20f, 0f, way.x > 0f ? 24f : -24f));
            Vfx.I.Fireball(n.Link[Links - 1].position, 1.6f, Yard.Hot);
            heads.Left = 2f;
            heads.Last = broken >= Necks - 1;
            surge = Mathf.Max(0f, surge) + 4f;
            foreach (Neck o in necks) if (!o.Broken) { o.Load = 1f; o.Chain.Crack(new Vector3(-120f, 0f, 0f)); Vfx.I.Wake(o.Muzzle.position, Ion * 0.6f, 3f); }
        }

        protected override void OnHalved()
        {
            for (int k = 0; k < 3; k++) Vfx.I.Fireball(CentrePos + (Vector3)(Random.insideUnitCircle * 4f), 1.2f, Lit);
            planes[0].Limp = true; planes[0].Droop = 30f;
            Bones.Jolt(1.2f);
        }

        /// <summary>The necks thrash and fall one by one, the reactor deck blows off, and the hull rolls under. The sea in the streets starts to go down.</summary>
        protected override IEnumerator Die()
        {
            if (Form == 2) { yield return DieLoose(); yield break; }
            open = true; rattle = 0f;
            for (int i = 0; i < Necks; i++)
            {
                Neck n = necks[(i * 2 + 1) % Necks];
                n.Chain.Limp = false;
                for (int k = 0; k < 3; k++) { n.Chain.Crack(new Vector3(Random.Range(200f, 420f) * (k % 2 == 0 ? 1f : -1f), Random.Range(-260f, 260f), 0f)); yield return Wait(0.09f); }
                Vfx.I.Fireball(n.Link[2].position, 1.5f, Yard.Hot);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 0.8f + 0.06f * i);
                n.Broken = true; n.Chain.Limp = true;
                Bones.Jolt(0.3f);
            }
            yield return Wait(0.3f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.8f);
            Juice.I.Flash(Ion, 0.25f);
            Vfx.I.Fireball(CentrePos + Vector3.back * 1.5f, 4.5f, Yard.Hot);
            for (int i = 0; i < Plates; i++) Bones.Shed(deck[i].T, new Vector3((i < 3 ? -1f : 1f) * Random.Range(6f, 11f), (i % 3 - 1) * 6f + 3f, -Random.Range(8f, 14f)), 3f);
            keel.Kick(new Vector3(0f, 0f, 8f), new Vector3(-40f, 0f, 0f));
            LowQuarter.Drain();
            Core.T.gameObject.SetActive(false);
            for (float t = 0f; t < 2.8f; t += Time.deltaTime)
            {
                float roll = Tunnel.EaseInOut((t - 0.3f) / 2.3f);
                keel.Lean = new Vector3(16f * roll, 0f, 105f * roll);
                keel.Shift = new Vector3(1.5f * roll, -9f * roll * roll, 2f * roll);
                if (Random.value < Time.deltaTime * 9f) { Vfx.I.Fireball(CentrePos + (Vector3)(Random.insideUnitCircle * 4f), Random.Range(0.8f, 1.8f), Yard.Hot); Bones.Jolt(0.2f); }
                // The sea closes over it.
                if (roll > 0.4f) for (int k = 0; k < 2; k++) Vfx.I.Wake(new Vector3(CentrePos.x + Random.Range(-7f, 7f), Quarter.Water + Random.Range(0f, 3f), CentrePos.z + Random.Range(-4f, 2f)), new Color(0.2f, 0.27f, 0.3f), Random.Range(2f, 4f));
                yield return null;
            }
            Blast(5f);
        }
    }
}
