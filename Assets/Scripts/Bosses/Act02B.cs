using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of campaign stages 16 to 20 (RSG-T127). They are put in the catalogue by Flow/Act02B.cs.

    // ================================================================ 16

    /// <summary>
    /// THE REDOUBT. A war moon broken in two: armoured hemispheres face to face, four spiral trenches sunk in each with guns down
    /// them, held together by a stack of reactors on four rams. The halves shut, their forward battery comes down round your ring
    /// from above and below, and its bastions drive in everywhere but at the trenches. When they part the reactors are bare.
    /// </summary>
    public sealed class Redoubt : KitBoss
    {
        static readonly Color Pale = new Color(0.46f, 0.47f, 0.52f), Mid = new Color(0.32f, 0.33f, 0.38f), Deep = new Color(0.1f, 0.1f, 0.12f), Reactor = new Color(1f, 0.5f, 0.08f), Heat = new Color(1f, 0.26f, 0.05f), Steel = new Color(0.62f, 0.63f, 0.68f);
        const float Big = 1.4f, Rad = 5.7f, Twist = 1.15f, Floor = 0.8f, Shut = 0.32f, Parted = 2.9f;
        const int Trenches = 4, Cells = 5, Rams = 4;
        static readonly float[] Course = { 0.05f, 0.22f, 0.4f, 0.57f, 0.73f, 0.87f };

        sealed class Gun { public Transform Mount, Barrel; public Skeleton.Turret Joint; public float Next; }

        readonly Transform[] half = new Transform[2], dome = new Transform[2], cells = new Transform[Cells];
        readonly SoftJet[] jets = new SoftJet[4];
        readonly List<Gun> guns = new List<Gun>();
        readonly List<MeshRenderer> heat = new List<MeshRenderer>();
        Skeleton.Spring gap = new Skeleton.Spring { At = Parted }, tip;
        Transform wedge, fuse, backlight;
        Timed open;
        float want = Parted, quick = 0.8f, turning = 0.3f, turn, burn;
        bool sheared;

        protected override float Grade => 0.45f;
        protected override float Uptime => 0.34f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        /// <summary>A place on the dome: u once round, e from the rim (0) to the pole (1), r out from the middle. The trenches wind with it.</summary>
        static Vector3 On(float u, float e, float r)
        {
            float az = u * Tunnel.TwoPi + Twist * e, el = e * Mathf.PI * 0.5f;
            return new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az)) * r;
        }

        /// <summary>One slab of the armour, its edges cut back.</summary>
        static void Plate(Sculpt s, float u0, float u1, float e0, float e1, float low, float high)
        {
            float cu = Mathf.Min(0.006f, (u1 - u0) * 0.16f), ce = 0.018f, m = Mathf.Lerp(low, high, 0.72f);
            Vector3[] a = { On(u0, e0, low), On(u1, e0, low), On(u1, e1, low), On(u0, e1, low) }, b = { On(u0, e0, m), On(u1, e0, m), On(u1, e1, m), On(u0, e1, m) };
            Vector3[] c = { On(u0 + cu, e0 + ce, high), On(u1 - cu, e0 + ce, high), On(u1 - cu, e1 - ce, high), On(u0 + cu, e1 - ce, high) };
            Vector3 mid = (b[0] + b[1] + b[2] + b[3]) * 0.25f, up = mid.normalized;
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Vector3 o = (b[i] + b[j]) * 0.5f - mid;
                s.Face(a[i], a[j], b[j], b[i], o).Face(b[i], b[j], c[j], c[i], o + up);
            }
            s.Face(c[0], c[1], c[2], c[3], up);
        }

        static Transform Stand(Transform on, string name, Vector3 at, Vector3 forward, Vector3 up)
        {
            Transform t = Smith.Node(on, name, at);
            t.localRotation = Quaternion.LookRotation(forward, up);
            return t;
        }

        static Kitbash.Job Of(string part, float tone) => Kitbash.Of(part).Paint(Livery.Grey, Steel * tone, 0f);

        protected override void Build()
        {
            Body.Radius = R * 0.86f;
            backlight = Around.Backlight(Hull, new Color(0.9f, 0.6f, 0.34f), 0.55f, R * 4f);
            Hull.localScale = Vector3.one * Big;
            Rim.Light(Hull, new Color(0.62f, 0.72f, 1f), new Vector3(-9f, 10f, 6f), 3.2f);
            Rim.Light(Hull, new Color(1f, 0.6f, 0.3f), new Vector3(10f, -7f, 5f), 2.6f);
            for (int h = 0; h < 2; h++)
            {
                half[h] = Smith.Node(Hull, h == 0 ? "Upper Half" : "Lower Half");
                dome[h] = Smith.Node(half[h], "Dome");
                Dome(dome[h], h);
                Works(half[h], h);
            }
            Spine();
            // Four rams between the hubs: they are what drives the halves. The lower half is the upper one turned over, so its x runs the other way.
            for (int k = 0; k < Rams; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f, x = Mathf.Cos(a) * 1.95f, z = Mathf.Sin(a) * 1.95f;
                Transform barrel = Smith.Node(half[1], "Ram", new Vector3(-x, 0.3f, z)), rod = Smith.Node(half[0], "Ram Rod", new Vector3(x, 0.3f, z));
                MeshKit.Child(barrel, "Tube", Foundry.Lathe("redoubt tube", 12, new Vector2(-0.3f, 0f), new Vector2(-0.3f, 0.42f), new Vector2(0.1f, 0.42f), new Vector2(0.1f, 0.3f), new Vector2(2.9f, 0.3f), new Vector2(2.9f, 0.38f), new Vector2(3.2f, 0.38f), new Vector2(3.2f, 0f)), Yard.Armour(Mid * 0.8f, 1f), Vector3.zero, Vector3.zero);
                MeshKit.Child(rod, "Rod", Foundry.Lathe("redoubt rod", 12, new Vector2(-0.3f, 0f), new Vector2(-0.3f, 0.36f), new Vector2(0.15f, 0.36f), new Vector2(0.15f, 0.19f), new Vector2(5.2f, 0.19f), new Vector2(5.2f, 0f)), Look.Lit(new Color(0.6f, 0.62f, 0.68f), 0.35f), Vector3.zero, Vector3.zero);
                Bones.Push(barrel, rod);
            }
            Guard(open = new Timed(3.4f), Core);
            Pose(0f);
        }

        void Dome(Transform t, int h)
        {
            var tone = new[] { new Sculpt(), new Sculpt(), new Sculpt() };
            var torn = new[] { new Sculpt(), new Sculpt(), new Sculpt() };
            Sculpt under = new Sculpt(), lit = new Sculpt(), iron = new Sculpt();
            // What lies under the armour, and shows down the trenches.
            for (int i = 0; i < 48; i++)
                for (int k = 0; k < 7; k++)
                {
                    float u0 = i / 48f, u1 = (i + 1) / 48f, e0 = k / 7f, e1 = (k + 1) / 7f;
                    under.Face(On(u0, e0, Rad * Floor), On(u1, e0, Rad * Floor), On(u1, e1, Rad * Floor), On(u0, e1, Rad * Floor), On((u0 + u1) * 0.5f, (e0 + e1) * 0.5f, 1f));
                }
            const float quarter = 1f / Trenches, wide = 0.082f;
            for (int q = 0; q < Trenches; q++)
            {
                float from = q * quarter + wide * 0.5f, room = quarter - wide;
                for (int c = 0; c + 1 < Course.Length; c++)
                {
                    int n = c < 1 ? 5 : c < 2 ? 4 : c < 3 ? 3 : 2;
                    for (int i = 0; i < n; i++)
                    {
                        float roll = Forms.Hash(i + c * 7 + q * 31, h + 3), lift = 0.05f * roll + (i == 0 || i == n - 1 ? 0.035f : 0f);
                        float u0 = from + room * i / n, u1 = from + room * (i + 1) / n, g = 0.0022f;
                        Sculpt on = (h == 0 && q == 3 && c < 3 ? torn : tone)[roll > 0.72f ? 2 : (i + c) % 2];
                        Plate(on, u0 + g, u1 - g, Course[c] + 0.006f, Course[c + 1] - 0.006f, Rad * (Floor - 0.01f), Rad * (0.97f + lift));
                        // A second, smaller plate or a row of vents on most of them.
                        float um = (u0 + u1) * 0.5f, em = (Course[c] + Course[c + 1]) * 0.5f, du = (u1 - u0) * 0.27f;
                        if (roll < 0.5f) Plate(on, um - du, um + du, em - 0.045f, em + 0.03f, Rad * 0.95f, Rad * (1.006f + lift));
                        else if (roll < 0.8f) for (int k = -1; k <= 1; k++) iron.Beam(On(um - du, em + k * 0.026f, Rad * (0.976f + lift)), On(um + du, em + k * 0.026f, Rad * (0.976f + lift)), 0.09f);
                        if (c < 3 && roll > 0.35f && roll < 0.6f) for (int k = 0; k < 4; k++) lit.Box(On(u0 + (u1 - u0) * (0.25f + 0.13f * k), Course[c] + 0.045f, Rad * (0.973f + lift)), Vector3.one * 0.085f);
                    }
                }
                // Down each trench: conduits, frames across the floor, and the fire that runs in it.
                for (int k = 0; k < 9; k++)
                {
                    float e = 0.07f + k * 0.09f, u = q * quarter;
                    iron.Beam(On(u - wide * 0.46f, e, Rad * 0.835f), On(u + wide * 0.46f, e, Rad * 0.835f), 0.2f);
                    for (int s = -1; s <= 1; s += 2) iron.Beam(On(u + s * wide * 0.36f, e, Rad * 0.84f), On(u + s * wide * 0.36f, e + 0.09f, Rad * 0.84f), 0.15f);
                    lit.Beam(On(u, e + 0.012f, Rad * 0.82f), On(u, e + 0.074f, Rad * 0.82f), 0.34f);
                }
                // The guns: a hexagonal bed, a house that trains and barrels that lift.
                for (int k = 0; k < 2; k++)
                {
                    float e = k == 0 ? 0.24f : 0.56f, u = q * quarter;
                    Vector3 at = On(u, e, Rad * 0.86f), up = at.normalized;
                    Transform bed = Stand(t, "Gun Bed", at, Vector3.ProjectOnPlane(On(u, e - 0.1f, Rad) - at, up), up);
                    Of("Bridge_TurretHexagonal", 0.45f).Fill(1.75f, 0.5f, 1.75f).Put(bed);
                    Transform mount = Smith.Node(bed, "Gun", new Vector3(0f, 0.25f, 0f)), barrel = Smith.Node(mount, "Barrels", new Vector3(0f, 0.45f, 0.35f));
                    Of("GalacticLeopard_Parts_Turret", 1.1f).Fill(1.35f, 0.85f, 1.6f).Pivot(0f, -1f, 0f).Put(mount);
                    for (int s = -1; s <= 1; s += 2) Of("CraizanStar_TurretBarrel", 0.7f).Fill(0.24f, 0.28f, 2.1f).Pivot(0f, 0f, -0.8f).Put(barrel, new Vector3(s * 0.28f, 0f, 0f));
                    Kitbash.Join(barrel);
                    guns.Add(new Gun { Mount = mount, Barrel = barrel, Joint = Bones.Gun(mount, barrel, 170f, 75f, 5f, 200f) });
                }
            }
            // The rim: gate towers all round it, and hull blocks between them.
            Transform rim = Smith.Node(t, "Rim");
            for (int i = 0; i < 24; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 24f;
                Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Transform b = Stand(rim, "Tower", o * (Rad * 0.985f) + Vector3.up * 0.2f, o, Vector3.up);
                if (i % 3 == 0) { Of("VoidWhale_Main_Corner", 0.95f).Fill(1.55f, 0.95f, 1.3f).Put(b, new Vector3(0f, 0.1f, 0.12f)); lit.Box(o * (Rad * 1.075f) + Vector3.up * 0.06f, new Vector3(0.1f, 0.1f, 0.5f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)); }
                else Of("VoidWhale_Parts_Cover", i % 3 == 1 ? 0.62f : 0.5f).Fill(1.4f, 0.62f, 0.7f).Put(b);
            }
            Kitbash.Join(rim);
            // Its broken face: decks in rings, girders, and the reactor's own light between them.
            const float d = -0.02f;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Tunnel.TwoPi / 16f;
                Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                iron.Beam(o * 2.2f + Vector3.up * d, o * (Rad * 0.95f) + Vector3.up * d, i % 2 == 0 ? 0.34f : 0.2f);
                Quaternion q = Quaternion.Euler(0f, -a * Mathf.Rad2Deg - 11.25f, 0f);
                for (int k = 0; k < 3; k++)
                {
                    float r = 2.75f + k * 0.95f, w = r * 0.32f;
                    (Forms.Hash(i, k + h) > 0.45f ? tone[k % 2] : iron).Box(q * new Vector3(r, 0.12f + 0.16f * Forms.Hash(k, i), 0f), new Vector3(0.62f, 0.4f, w), q);
                    if (Forms.Hash(i + 9, k + h) > 0.55f) lit.Box(q * new Vector3(r + 0.47f, 0.05f, 0f), new Vector3(0.1f, 0.12f, w * 0.8f), q);
                }
            }
            under.Lathe(new[] { new Vector2(2f, 0.42f), new Vector2(Rad * 0.93f, 0.42f) }, 32, Vector3.zero, Quaternion.identity);
            Color[] paint = { Pale, Mid * 1.15f, Mid * 0.7f };
            if (h == 0) wedge = Smith.Node(t, "Broken Quarter");
            for (int i = 0; i < 3; i++)
            {
                Forms.Put(t, "Armour", tone[i], Yard.Armour(paint[i], 1.2f));
                if (h == 0) Forms.Put(wedge, "Armour", torn[i], Yard.Armour(paint[i], 1.2f));
            }
            Forms.Put(t, "Underworks", under, Yard.Armour(Deep, 1.2f));
            Forms.Put(t, "Ironwork", iron, Yard.Armour(Deep * 1.7f, 1f));
            heat.Add(Forms.Put(t, "Trench Fire", lit, Look.Glow(Heat, 1.7f)).GetComponent<MeshRenderer>());
            if (h == 1) return;
            // Behind the quarter that will go: bare frames and fire.
            Sculpt ribs = new Sculpt(), fire = new Sculpt();
            for (int k = 0; k < 7; k++)
            {
                float u = 0.785f + k * 0.03f, top = 0.5f - 0.05f * (k % 3);
                for (int e = 0; e < 4; e++) ribs.Beam(On(u, top * e / 4f, Rad * 0.92f), On(u, top * (e + 1) / 4f, Rad * 0.92f), 0.17f);
                if (k < 6) for (int e = 1; e < 4; e++) { if ((k + e) % 3 > 0) ribs.Beam(On(u, 0.13f * e, Rad * 0.92f), On(u + 0.03f, 0.13f * e, Rad * 0.92f), 0.12f); else fire.Box(On(u + 0.015f, 0.13f * e - 0.05f, Rad * 0.835f), new Vector3(0.5f, 0.42f, 0.5f), Quaternion.Euler(k * 40f, e * 30f, 0f)); }
            }
            Forms.Put(t, "Bare Frames", ribs, Yard.Armour(Deep * 1.4f, 0.8f));
            Forms.Put(t, "Fire Inside", fire, Look.Glow(Heat, 1.6f));
        }

        /// <summary>What does not turn with the dome: the hub at its face, and at the pole a bridge above and the lift engines below.</summary>
        void Works(Transform t, int h)
        {
            Transform on = Smith.Node(t, "Works");
            Forms.Put(on, "Hub", new Sculpt().Lathe(new[] { new Vector2(1.05f, 1.6f), new Vector2(1.05f, 0.05f), new Vector2(1.3f, -0.16f), new Vector2(2.1f, -0.16f), new Vector2(2.45f, 0.08f), new Vector2(2.45f, 0.5f) }, 24, Vector3.zero, Quaternion.identity), Yard.Armour(Mid, 1f));
            for (int k = 0; k < 12; k++) { float a = k * Tunnel.TwoPi / 12f; Of("SpaceExcalibur_Hatch", k % 3 == 0 ? 0.4f : 0.8f).Fill(0.5f, 0.2f, 0.5f).Put(on, new Vector3(Mathf.Cos(a) * 1.62f, -0.2f, Mathf.Sin(a) * 1.62f), new Vector3(180f, 0f, 0f)); }
            if (h == 0)
            {
                Of("VoidWhale_Parts_Bridge", 1.05f).Fill(3.6f, 1.25f, 2.9f).Put(on, new Vector3(0f, Rad * 0.99f, 0f), new Vector3(0f, 180f, 0f));
                Of("GalacticLeopard_Parts_ControlRoom", 0.8f).Fill(2f, 0.8f, 1.6f).Put(on, new Vector3(0.2f, Rad * 0.99f + 0.95f, 0.1f), new Vector3(0f, 180f, 0f));
                Of("Bridge_Antenna", 0.8f).Tall(2.6f).Put(on, new Vector3(-0.75f, Rad + 2.1f, 0.3f));
                Of("Bridge_Dish", 0.8f).Wide(1.15f).Put(on, new Vector3(0.9f, Rad + 1.65f, 0.2f), new Vector3(-20f, 160f, 0f));
                heat.Add(Forms.Put(t, "Bridge Slit", new Sculpt().Box(new Vector3(0f, Rad * 0.99f + 0.24f, -1.47f), new Vector3(2.1f, 0.09f, 0.08f)), Look.Glow(new Color(1f, 0.6f, 0.2f), 1.7f)).GetComponent<MeshRenderer>());
            }
            else
            {
                Of("Cylinderical_CoreWide", 0.7f).Fill(3.9f, 3.9f, 0.9f).Put(on, new Vector3(0f, Rad * 0.98f, 0f), new Vector3(90f, 0f, 0f));
                for (int k = 0; k < 4; k++)
                {
                    float a = (k + 0.5f) * Mathf.PI * 0.5f;
                    Vector3 at = new Vector3(Mathf.Cos(a) * 1.15f, Rad + 0.75f, Mathf.Sin(a) * 1.15f);
                    Of("Cylinderical_Thruster", 0.8f).Fill(1.5f, 1.5f, 1.5f).Put(on, at, new Vector3(90f, 0f, 0f));
                    jets[k] = new SoftJet(t, at + Vector3.up * 0.55f, Vector3.up, 1.3f, 1.7f, new Color(1f, 0.42f, 0.12f));
                }
            }
            Kitbash.Join(on);
        }

        /// <summary>Five reactors on one shaft. They stand apart when the halves do, and close up into the hubs with them.</summary>
        void Spine()
        {
            Transform t = NewNode("Reactor Spine");
            fuse = Lamp(t, Foundry.Rod("redoubt fuse", 8, 0.26f, 0.26f, new Vector3(0f, -1f, 0f), new Vector3(0f, 1f, 0f)), Vector3.zero);
            for (int i = 0; i < Cells; i++)
            {
                Transform c = cells[i] = Smith.Node(t, "Reactor");
                Lamp(c, Foundry.Lathe("redoubt cell", 14, new Vector2(-0.36f, 0f), new Vector2(-0.36f, 0.5f), new Vector2(-0.22f, 0.74f), new Vector2(0.22f, 0.74f), new Vector2(0.36f, 0.5f), new Vector2(0.36f, 0f)), Vector3.zero).localRotation = Quaternion.Euler(90f, 0f, 0f);
                var cage = new Sculpt();
                for (int e = -1; e <= 1; e += 2) cage.Lathe(new[] { new Vector2(0.5f, e * 0.34f), new Vector2(0.98f, e * 0.34f), new Vector2(1.02f, e * 0.46f), new Vector2(0.5f, e * 0.5f) }, 14, Vector3.zero, Quaternion.identity);
                for (int k = 0; k < 7; k++) { float a = k * Tunnel.TwoPi / 7f; cage.Beam(new Vector3(Mathf.Cos(a) * 0.93f, -0.4f, Mathf.Sin(a) * 0.93f), new Vector3(Mathf.Cos(a) * 0.93f, 0.4f, Mathf.Sin(a) * 0.93f), 0.12f); }
                Forms.Put(c, "Cage", cage, Yard.Armour(Mid * 1.2f, 0.8f));
            }
            Core = new Part { Name = "Reactor Spine", T = t, Hp = 100, Max = 100, Color = Reactor, Size = 2.4f };
        }

        // ---------------------------------------------------------------- the fight

        BastionRing Close(float[] trench, float rate, float warn, float turnFor)
        {
            want = Shut; quick = 1.15f; turning = rate * 1.5f;
            BastionRing f = BastionRing.Create(G.HazardRoot, trench, rate, warn, turnFor, Z);
            G.AddHazard(f);
            return f;
        }

        /// <summary>The trench guns that face you, one after another, each from its own barrels.</summary>
        IEnumerator Battery(int shots, float every, float spread)
        {
            for (int i = 0; i < shots; i++)
            {
                Gun best = null;
                foreach (Gun g in guns) if (g.Next < FightTime && g.Mount.position.z < CentrePos.z - 1.2f && (best == null || g.Joint.OnMark + 0.3f * Random.value > best.Joint.OnMark)) best = g;
                if (best != null && PlayerReady)
                {
                    best.Next = FightTime + 0.5f;
                    best.Joint.Fire(0.35f);
                    Vector3 at = best.Barrel.TransformPoint(new Vector3(i % 2 == 0 ? 0.28f : -0.28f, 0f, 2f));
                    G.Shots.FireEnemy(at, G.Player.Angle + spread * ((i % 3) - 1), 15f, 1.2f);
                    Vfx.I.Wake(at, Reactor, 1.8f);
                    AudioHub.I.Play(Sfx.Hit, 0.5f, 0.5f);
                }
                yield return Wait(every);
            }
        }

        protected override IEnumerator Round()
        {
            float way = Random.value < 0.5f ? -1f : 1f, at = G.Player.Angle;
            // They draw wide first, so you see it coming.
            want = Parted + 1f; quick = 0.8f; tip.Speed += 30f;
            Warn();
            yield return Battery(3, 0.22f, 0f);
            if (!Halved)
            {
                float g = at + way * Random.Range(0.35f, 0.8f);
                yield return Until(Close(new[] { g, g + Mathf.PI }, way * 0.6f, 1.75f, 2.5f));
            }
            else
            {
                // One trench, and then the only trench is across the ring.
                float g = at + way * 0.4f;
                yield return Until(Close(new[] { g }, way * 0.5f, 1.6f, 1.7f));
                yield return Until(Close(new[] { g + way * 0.5f * 1.7f + Mathf.PI }, -way * 0.65f, 1.6f, 1.9f));
            }
            want = Parted; quick = 0.75f; turning = 0.3f * way;
            yield return Wait(0.4f);
            open.Show(4.1f);
            AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.5f);
            for (int i = 0; i < 3; i++)
            {
                yield return Battery(Halved ? 5 : 3, 0.16f, Halved ? 0.45f : 0.5f);
                yield return Wait(Halved ? 0.5f : 0.75f);
            }
            yield return Wait(0.5f);
        }

        protected override void OnLit(Part p, bool lit) { if (lit) Juice.I.Shake(0.15f); else AudioHub.I.Play(Sfx.Hit, 0.5f, 0.4f); }

        protected override void OnHalved()
        {
            // A quarter of the upper half's armour goes, and from now on that half hangs crooked.
            Vector3 at = wedge.TransformPoint(On(0.875f, 0.25f, Rad));
            Vfx.I.Fireball(at, 3f, Reactor);
            Breakup.I.Wreck(wedge, at, (at - CentrePos).normalized * 4f + Vector3.up * 2f, 1.5f, 2.2f, 0.5f, 34);
            wedge.gameObject.SetActive(false);
            foreach (MeshRenderer h in heat) h.sharedMaterial = Look.Glow(Heat, 2.2f);
            Bones.Jolt(2f);
            tip.Speed += 90f;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.6f);
            Juice.I.Shake(0.7f);
        }

        protected override void OnHurt(float share) => tip.Speed += share * 160f;

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            Vector3 you = G.Player.Position;
            foreach (Gun g in guns) if (State != St.Dying && g.Mount.position.z < CentrePos.z + 1f) g.Joint.Track(you); else g.Joint.Rest();
            foreach (SoftJet j in jets) j.Tick(sheared ? 0f : 1f, FightTime, CurrentZ - Z);
            if (Halved && State == St.Fight && (burn -= dt) <= 0f)
            {
                burn = 0.08f;
                Vfx.I.Burn(dome[0].TransformPoint(On(Random.Range(0.8f, 0.95f), Random.Range(0.05f, 0.45f), Rad * 0.92f)), 2f, Random.Range(0.1f, 0.7f));
            }
            if (sheared) return;
            CoreOpen = State == St.Fight && open.Open(Core);
            float was = gap.At;
            gap.Tick(want, quick, want < 1f ? 0.75f : 0.5f, dt);
            if (gap.At < 0.16f) { gap.At = 0.16f; gap.Speed = Mathf.Abs(gap.Speed) * 0.2f; }
            if (was > 0.6f && gap.At <= 0.6f && State == St.Fight)
            {
                AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.45f);
                Juice.I.Shake(0.4f);
                tip.Speed += 40f;
                for (int i = 0; i < 9; i++) { float a = i * 0.7f; Effects.I.Sparks(CentrePos + new Vector3(Mathf.Cos(a), 0f, -Mathf.Abs(Mathf.Sin(a))) * (Rad * Big), Reactor, 3); }
            }
            tip.Tick(0f, 0.7f, 0.3f, dt);
            turn += turning * Mathf.Rad2Deg * dt;
            float apart = Mathf.InverseLerp(Shut, Parted, gap.At);
            Hull.localPosition = new Vector3(0.25f * Mathf.Sin(FightTime * 0.5f), 0.2f * Mathf.Sin(FightTime * 0.8f), 0f);
            Hull.localRotation = Quaternion.Euler(1.5f * Mathf.Sin(FightTime * 0.6f), 0f, 4f + 2.5f * Mathf.Sin(FightTime * 0.43f) + 0.4f * tip.At);
            for (int h = 0; h < 2; h++)
            {
                float up = h == 0 ? 1f : -1f, late = Mathf.Sin(FightTime * 0.9f + h * 1.3f), crook = Halved && h == 0 ? 6f : 0f;
                half[h].localPosition = new Vector3(0f, up * gap.At, 0f);
                half[h].localRotation = Quaternion.Euler(-up * (Mathf.Lerp(2f, 17f, apart) + late + tip.At * 0.3f), 0f, (h == 0 ? 0f : 180f) + crook * apart + late * 1.2f * apart);
                dome[h].localRotation = Quaternion.Euler(0f, turn * (h == 0 ? 1f : 0.8f), 0f);
            }
            Core.T.localPosition = Hull.localPosition;
            Core.T.localScale = Vector3.one * Big;
            Core.T.localRotation = Hull.localRotation * Quaternion.Euler(0f, FightTime * (CoreOpen ? 160f : 40f), 0f);
            for (int i = 0; i < Cells; i++) cells[i].localPosition = new Vector3(0f, (i - (Cells - 1) * 0.5f) * Mathf.Max(0.34f, gap.At * 0.42f), 0f);
            fuse.localScale = new Vector3(1f, Mathf.Max(0.3f, gap.At + 0.6f), 1f);
        }

        protected override IEnumerator Die()
        {
            // The reactors go one after another from the bottom; then nothing holds the halves, and they drift apart, burning.
            open.Hide();
            want = Parted + 0.6f;
            foreach (Gun g in guns) g.Joint.Limp = true;
            for (int i = 0; i < Cells; i++)
            {
                Vector3 at = cells[i].position;
                Vfx.I.Fireball(at, 1.5f + 0.35f * i, Reactor);
                Breakup.I.Wreck(cells[i], at, new Vector3(Random.Range(-3f, 3f), 0f, -5f), 1.3f, 1.4f, 0.4f, 10);
                cells[i].gameObject.SetActive(false);
                AudioHub.I.Play(Sfx.Boom, 0.8f, 0.7f + 0.12f * i);
                Juice.I.Shake(0.3f + 0.1f * i);
                Bones.Jolt(0.8f);
                yield return Wait(0.2f);
            }
            sheared = true;
            Core.T.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Vfx.I.Fireball(CentrePos + Vector3.back * 2f, 4.6f, Reactor);
            Juice.I.Flash(new Color(1f, 0.8f, 0.5f), 0.4f);
            Juice.I.Shake(0.9f);
            foreach (MeshRenderer h in heat) h.sharedMaterial = Look.Glow(Heat * 0.6f, 0.9f);
            foreach (SoftJet j in jets) j.Tick(0f, 0f, 0f);
            float next = 0.2f;
            const float last = 4.2f;
            for (float t = 0f; t < last; t += Time.deltaTime)
            {
                float dt = Time.deltaTime, e = Tunnel.EaseInOut(t / 1.6f);
                for (int h = 0; h < 2; h++)
                {
                    float up = h == 0 ? 1f : -1f;
                    half[h].localPosition += new Vector3(up * 0.55f, up * 1.45f, 0.9f) * (dt * e);
                    half[h].Rotate(new Vector3(-9f * up, 2f, 8f) * (dt * e), Space.World);
                    dome[h].Rotate(0f, 26f * (1f - t / last) * dt, 0f, Space.Self);
                }
                next -= dt;
                if (next <= 0f)
                {
                    next = 0.17f;
                    Vector3 at = dome[Random.Range(0, 2)].TransformPoint(On(Random.value, Random.Range(0f, 0.6f), Rad * 0.95f));
                    if (Random.value < 0.5f) { Vfx.I.Fireball(at, Random.Range(0.8f, 1.8f), Reactor); AudioHub.I.Play(Sfx.Boom, 0.4f, Random.Range(0.4f, 0.6f)); }
                    else Vfx.I.Burn(at, 3.4f, Random.Range(0.1f, 0.8f));
                }
                yield return null;
            }
        }
    }

    /// <summary>
    /// The Redoubt's forward battery: a ring of hull in two halves on long booms, brought down round your ring from above and
    /// below. Once it is shut its bastions drive in on their rams, everywhere but at the trenches, and the whole ring turns.
    /// </summary>
    public sealed class BastionRing : Standing
    {
        const int Count = 24;
        const float Step = Tunnel.TwoPi / Count, Inner = 0.62f, Half = Step * 1.5f, Out = 5.2f, Away = 27f, Drive = 0.42f, Clear = 0.35f, Gone = 0.95f;
        static readonly Color Steel = new Color(0.62f, 0.63f, 0.68f);
        float[] trench;
        float rate, turnFor;
        readonly Transform[] halves = new Transform[2], blocks = new Transform[Count];
        readonly bool[] stays = new bool[Count];
        bool shut, freed;

        public static BastionRing Create(Transform parent, float[] trench, float rate, float warn, float turnFor, float back)
        {
            BastionRing f = New<BastionRing>(parent, "Bastion Ring", warn, turnFor + Gone, true);
            f.trench = Array.ConvertAll(trench, Tunnel.Wrap); f.rate = rate; f.turnFor = turnFor;
            for (int h = 0; h < 2; h++)
            {
                Transform t = f.halves[h] = Smith.Node(f.transform, h == 0 ? "Upper Battery" : "Lower Battery");
                Transform hull = Smith.Node(t, "Hull");
                float up = h == 0 ? 1f : -1f;
                for (int i = 0; i < 6; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI / 6f * up;
                    Transform b = Smith.Node(hull, "Section", Yard.At(a, 12.4f, 0.4f));
                    b.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f), -Yard.At(a, 1f));
                    Kitbash.Of("VoidWhale_Main_Side").Paint(Livery.Grey, Steel * (i % 2 == 0 ? 0.9f : 0.62f), 0f).Fill(3f, 1.9f, 6.8f).Put(b);
                    Kitbash.Of("VoidWhale_Parts_Cover").Paint(Livery.Grey, Steel * 0.5f, 0f).Fill(2.4f, 2.1f, 0.9f).Put(b, new Vector3(0f, -0.1f, 3.2f));
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    // The booms that carry it, back to the station.
                    Vector3 from = new Vector3(e * 6.4f, up * 11.4f, 1f), to = new Vector3(e * 3f, up * 8.6f, back + 1f);
                    Transform b = Smith.Node(hull, "Boom", from);
                    b.localRotation = Quaternion.LookRotation(to - from, Vector3.up * up);
                    Kitbash.Of("VoidWhale_Parts_Arm").Paint(Livery.Grey, Steel * 0.7f, 0f).Fill(1.5f, 2f, (to - from).magnitude).Pivot(0f, 0f, -1f).Put(b);
                }
                Kitbash.Join(hull);
            }
            for (int i = 0; i < Count; i++)
            {
                f.stays[i] = f.InTrench(f.trench[0] + i * Step, 0.02f);
                Transform t = f.blocks[i] = Smith.Node(f.transform, "Bastion");
                int kind = i % 2;
                Act01A.Weld(t, "bastion-" + kind, Yard.Armour(kind == 0 ? new Color(0.31f, 0.315f, 0.34f) : new Color(0.22f, 0.225f, 0.25f), 1.2f), s =>
                {
                    Vector3[] Ring(float x, float k, float deep) { float w = x * Mathf.Tan(Step * 0.5f) * 0.97f * k; return new[] { new Vector3(x, w, deep), new Vector3(x, w, -deep * 0.6f), new Vector3(x, w * 0.6f, -deep), new Vector3(x, -w * 0.6f, -deep), new Vector3(x, -w, -deep * 0.6f), new Vector3(x, -w, deep) }; }
                    Forms.Loft(s, new[] { Ring(4.98f, 0.7f, 0.75f), Ring(5.35f, 1f, 1f), Ring(7.4f, 1f, 1.1f), Ring(7.55f, 0.9f, 0.95f), Ring(7.8f, 0.9f, 0.95f), Ring(7.95f, 1f, 1.15f), Ring(10.6f, 1f, 1.2f) });
                    s.Box(new Vector3(6.4f, 0f, -1.1f), new Vector3(1.3f, 0.7f, 0.2f)).Box(new Vector3(9.2f, 0f, -1.2f), new Vector3(1.9f, 1.2f, 0.25f));
                });
                Act01A.Weld(t, "bastion-ram", Look.Lit(new Color(0.5f, 0.52f, 0.58f), 0.3f), s => { for (int e = -1; e <= 1; e += 2) s.Rod(new Vector3(10.3f, e * 0.55f, 0f), new Vector3(15.5f, e * 0.55f, 0f), 0.24f, 8); });
                Act01A.Weld(t, "bastion-lamp", Look.Glow(f.stays[i] ? Yard.Gold : Yard.Hot, 1.7f), s => { for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(5.6f, e * 0.4f, -1.02f), new Vector3(0.5f, 0.1f, 0.1f)).Box(new Vector3(8.7f, e * 0.85f, -1.2f), new Vector3(1.2f, 0.09f, 0.1f)); });
            }
            f.Draw(0f);
            return f;
        }

        protected override float LiveFrom => WarnTime - 0.3f;       // the bastions cross your ring before they are home
        float Turned(float at) => rate * Mathf.Clamp(at - WarnTime - 0.15f, 0f, turnFor - 0.15f);
        bool InTrench(float a, float hull) { foreach (float g in trench) if (Mathf.Abs(Tunnel.Delta(g, a)) < Half - hull) return true; return false; }
        /// <summary>The bastions' own meshes are shared with the next ring, which may be closing already.</summary>
        protected override void OnDestroy() { foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == "joined") Destroy(f.sharedMesh); }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (at > WarnTime + turnFor + Clear * 0.8f) return false;
            float d = p.magnitude;
            return d > Inner - hull && !(d < 1.24f && InTrench(Mathf.Atan2(p.y, p.x) - Turned(at), hull / Mathf.Max(0.3f, d)));
        }

        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - 1.4f || Age > WarnTime + turnFor + Clear) return float.NaN;
            float best = float.NaN, d = 99f;
            foreach (float g in trench) { float a = Tunnel.Wrap(g + Turned(Age + 0.1f)), k = Mathf.Abs(Tunnel.Delta(a, angle)); if (k < d) { d = k; best = a; } }
            return best;
        }

        protected override void Draw(float dt)
        {
            float home = WarnTime - Drive, end = WarnTime + turnFor;
            float down = Mathf.Clamp01(Age / (home - 0.12f)), off = Age < end ? Away * (1f - Tunnel.EaseOut(down)) : Away * Mathf.Pow(Mathf.Clamp01((Age - end - Clear) / (Gone + Leave - Clear)), 2f);
            for (int h = 0; h < 2; h++) halves[h].localPosition = new Vector3(0f, (h == 0 ? 1f : -1f) * off, 0f);
            for (int i = 0; i < Count; i++)
            {
                // Each a little after the one before it, so the wall is seen to come.
                float late = 0.012f * (i % 6), u = Mathf.Clamp01((Age - home - late) / (Drive - 0.07f)), back = Mathf.Clamp01((Age - end) / Clear);
                float push = stays[i] ? 0f : u * u * (1.6f - 0.6f * u) * (1f - back * back);
                float a = trench[0] + i * Step + Turned(Age);
                blocks[i].localRotation = Forge.Turn(a * Mathf.Rad2Deg);
                blocks[i].localPosition = Yard.At(a, Out * (1f - push)) + new Vector3(0f, (Mathf.Sin(a) >= 0f ? 1f : -1f) * off, 0f);
            }
            if (!shut && Age > home - 0.12f) { shut = true; AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.7f); Juice.I.Shake(0.35f); for (int e = -1; e <= 1; e += 2) Effects.I.Sparks(new Vector3(e * 11f, 0f, -0.5f), Yard.Gold, 8); }
            if (!freed && Age > end) { freed = true; AudioHub.I.Play(Sfx.Hit, 0.7f, 0.4f); }
            if (Live && Age < end && Random.value < dt * 20f) { float a = Random.value * Tunnel.TwoPi; Effects.I.Sparks(Yard.At(a, 10.6f, -1f), Yard.Gold, 1); }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.45f); Juice.I.Shake(0.6f); }
    }

    /// <summary>The fire behind an engine: soft glows down a line, white at the bell and red at the end of it, that burn unevenly.</summary>
    public sealed class SoftJet
    {
        const int Puffs = 7;
        static readonly Dictionary<Color, Material[]> paint = new Dictionary<Color, Material[]>();
        readonly Transform[] puff = new Transform[Puffs];
        readonly Vector3 at;
        readonly float width, length, seed;
        readonly bool steady;
        public Vector3 Way;

        public SoftJet(Transform on, Vector3 at, Vector3 way, float width, float length, Color c, float bright = 1f, bool steady = false)
        {
            this.at = at; Way = way.normalized; this.steady = steady; this.width = width; this.length = length;
            seed = at.x * 3.1f + at.z * 7.7f;
            if (!paint.TryGetValue(c, out Material[] mats) || mats[0] == null)
            {
                mats = new Material[Puffs];
                for (int i = 0; i < Puffs; i++)
                {
                    float k = i / (Puffs - 1f);
                    mats[i] = Look.Halo(k < 0.3f ? Color.Lerp(new Color(1f, 0.92f, 0.75f), c, k / 0.3f) : Color.Lerp(c, new Color(c.r * 0.6f, c.g * 0.25f, c.b * 0.4f), (k - 0.3f) / 0.7f), Mathf.Lerp(2f, 0.45f, k) * bright);
                }
                paint[c] = mats;
            }
            for (int i = 0; i < Puffs; i++) puff[i] = MeshKit.Child(on, "Jet", Look.HaloCard, mats[i], at, Vector3.zero, 0.001f).transform;
        }

        /// <summary>Beyond is how far the ship still has to come: a glow is seen through the fog, so it opens out as the hull arrives.</summary>
        public void Tick(float power, float time, float beyond)
        {
            power *= Mathf.Clamp01(1f - beyond / 28f);
            for (int i = 0; i < Puffs; i++)
            {
                float k = i / (Puffs - 1f), wild = steady ? 0.5f : Mathf.PerlinNoise(time * 11f - k * 2.5f, seed);
                puff[i].localPosition = at + Way * (length * k * (0.7f + 0.5f * wild) * power);
                puff[i].rotation = Quaternion.identity;
                puff[i].localScale = Vector3.one * Mathf.Max(0.001f, width * Mathf.Lerp(1.9f, 0.75f, k) * (0.8f + 0.4f * wild) * power);
            }
        }
    }

    /// <summary>Lamps behind a hull that light its edges and nothing else near you.</summary>
    static class Rim
    {
        public static void Light(Transform on, Color c, Vector3 at, float strength)
        {
            Light l = Smith.Node(on, "Rim Light", at).gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            float far = at.magnitude * on.lossyScale.x;
            l.range = far * 1.7f;
            l.intensity = strength * far * far * 0.12f;
            l.shadows = LightShadows.None;
        }
    }

    // ================================================================ 17

    /// <summary>
    /// THE IRONCLAD. A black armoured warship with seven more coupled behind it, a gun on every one, coiled in the lane like a
    /// snake. It runs to a timetable: a lap up there with its guns bearing, then down on to the rail that goes right round your
    /// ring for another, and you live between the hulls. The fuel hull opens its hatch once a lap, always at the top.
    /// </summary>
    public sealed class Ironclad : KitBoss
    {
        static readonly Color Black = new Color(0.44f, 0.44f, 0.52f), Grey = new Color(0.78f, 0.78f, 0.86f), Rust = new Color(0.8f, 0.46f, 0.28f), Dark = new Color(0.32f, 0.32f, 0.38f), Fuel = new Color(1f, 0.6f, 0.1f), Red = new Color(1f, 0.14f, 0.06f);
        public const int Count = 8, FuelHull = 3, Lost = 5, OnRing = 5;
        const float Keel = -2.25f;
        /// <summary>How far each hull is behind the first, in radians, and how far out: coiled up in the lane, and down on the ring.</summary>
        static readonly float[] CoilBack = { 0f, 1.5f, 2.66f, 3.62f, 4.44f, 5.18f, 5.88f, 6.55f }, CoilOut = { 2.75f, 3.7f, 4.55f, 5.3f, 5.95f, 6.35f, 6.65f, 6.85f }, RingBack = { 0f, 1.31f, 2.5f, 3.68f, 4.88f, 5.95f, 6.75f, 7.5f }, RingDeep = { 0f, 0f, 0f, 0f, 0f, 7f, 12f, 16f };

        sealed class Gun { public Transform Barrel; public Skeleton.Turret Joint; public int Hull; public float Next; }

        readonly Transform[] hulls = new Transform[Count], ships = new Transform[Count];
        readonly Skeleton.Float[] ride = new Skeleton.Float[Count];
        readonly Transform[] tows = new Transform[Count];
        readonly List<Gun> guns = new List<Gun>();
        readonly List<SoftJet> jets = new List<SoftJet>();
        readonly float[] depth = new float[Count], reach = new float[Count];
        Skeleton.Hinge hatch;
        Transform well, track, backlight, lamp;
        SoftJet beam;
        Part tank;
        Lap lap;
        float head = 2.2f, rate = 1.15f, wanted = 1.15f, dive = -1f, rise = -1f, spark, burn;
        bool leaving;

        /// <summary>Open only at the top of the lap.</summary>
        sealed class Lap : Lock
        {
            public bool Now;
            public override bool Open(Part p) => Now;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Now ? ((Ironclad)boss).AimAt(p) : float.NaN;
        }

        protected override float Grade => 0.4f;
        protected override float Uptime => 0.2f;
        public override float Z => 13f;
        protected override bool HullTurns => false;

        /// <summary>From the middle of a hull to its bow and to its stern.</summary>
        static float Bow(int i) => i == 0 ? 3.75f : 2.25f;
        static float Stern(int i) => i == 0 ? 3.05f : 2.25f;

        // ---------------------------------------------------------------- the body: a ship runs along +z with its deck, +y, to the middle of the lane and its flank, +x, to you

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Kitbash.Job Of(string part, Color c, float lights = 0f) => Kitbash.Of(part).Paint(Livery.Grey, c, lights);

        protected override void Build()
        {
            _ = Body;
            Body.Solid = false;
            backlight = Around.Backlight(Hull, new Color(0.7f, 0.42f, 0.25f), 0.42f, 32f);
            Rim.Light(Hull, new Color(0.65f, 0.78f, 1f), V(-8f, 9f, 5f), 3f);
            Rim.Light(Hull, new Color(1f, 0.62f, 0.34f), V(8f, -8f, 4f), 2.6f);
            for (int i = 0; i < Count; i++)
            {
                hulls[i] = Smith.Node(Hull, i == 0 ? "Lead Warship" : "Hull " + i);
                Transform s = ships[i] = Smith.Node(hulls[i], "Ship");
                s.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.left);
                if (i == 0) Lead(s); else if (i == FuelHull) Tanker(s); else Escort(s, i);
                Bogies(s, i);
                ride[i] = Bones.Hang(s, 1.1f, 0.35f); ride[i].Breath = 0.1f; ride[i].Roll = 1.6f;
                Piece p = AddPiece("Hull " + i, 0f, 0f, i == 0 ? 1.7f : 1.35f);
                Ride(p, hulls[i]);
            }
            for (int i = 0; i + 1 < Count; i++) Couple(i);
            Rail();
            tank = WeakPoint("Fuel Hatch", 0f, 0.34f, 100, Fuel, 1f, 0f, 1.9f);
            Lamp(tank.T, new Sculpt().Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.56f, 0f), new Vector2(0.46f, 0.2f), new Vector2(0f, 0.26f) }, 12, Vector3.zero, Quaternion.Euler(0f, 0f, -90f)).Done("fuel mouth"), Vector3.zero);
            for (int k = 0; k < 6; k++) Lamp(tank.T, MeshKit.Box(V(0.1f, 0.12f, 0.3f)), Quaternion.Euler(k * 60f, 0f, 0f) * V(0.06f, 0.78f, 0f)).localRotation = Quaternion.Euler(k * 60f, 0f, 0f);
            Ride(tank, well);
            Guard(lap = new Lap(), tank);
            Core = new Part { Name = "Convoy", T = NewNode("Convoy"), Hp = 1, Max = 1, Color = Fuel, Size = 0.6f };
            Pose(0f);
        }

        void Turret(Transform s, int hull, Vector3 at, float size)
        {
            Transform bed = Smith.Node(s, "Turret", at);
            Of("Cylinderical_CoreShort", Dark * 1.3f).Fill(0.95f * size, 0.95f * size, 1.1f).Put(bed, V(0f, -0.5f, 0f), V(90f, 0f, 0f));       // its barbette, down into the hull
            Of("Bridge_TurretHexagonal", Dark).Fill(1.25f * size, 0.3f, 1.25f * size).Put(bed);
            Transform mount = Smith.Node(bed, "House", V(0f, 0.12f, 0f)), barrel = Smith.Node(mount, "Barrels", V(0f, 0.34f * size, 0.25f * size));
            Of("SpaceSphinx_Cannon", Grey * 1.1f).Fill(1f * size, 0.66f * size, 1.1f * size).Pivot(0f, -1f, 0f).Put(mount);
            for (int e = -1; e <= 1; e += 2) Of("CraizanStar_TurretBarrel", Dark * 1.5f).Fill(0.17f * size, 0.2f * size, 1.35f * size).Pivot(0f, 0f, -0.8f).Put(barrel, V(e * 0.2f * size, 0f, 0f));
            Kitbash.Join(barrel);
            guns.Add(new Gun { Barrel = barrel, Hull = hull, Joint = Bones.Gun(mount, barrel, 175f, 70f, 6f, 190f) });
        }

        void Glint(Transform on, string name, Color c, Sculpt s) => Forms.Put(on, name, s, Look.Glow(c, 1.7f));

        void Lead(Transform t)
        {
            // A heavy cruiser; without the ship models its hull is pieced together, a ram bow on it and a tall bridge.
            Transform b = Smith.Node(t, "Hull");
            bool whole = Warship(b, "GalacticLeopard", 0, 6.6f, new Color(1.75f, 1.75f, 1.95f), 1.25f);
            if (!whole)
            {
            Of("GalacticLeopard_Main_Core", Black).Fill(3f, 2.3f, 4.4f).Put(b, V(0f, -0.35f, -0.2f));
            Of("GalacticLeopard_Main_Forepart", Black * 1.15f).Fill(2.3f, 1.3f, 2.9f).Put(b, V(0f, -0.25f, 1.75f));
            Of("CraizanStar_Armor1", Grey).Fill(2.5f, 0.6f, 1.7f).Put(b, V(0f, 0.35f, 2.2f), V(8f, 0f, 0f));
            Of("VoidWhale_Parts_Buffer", Rust).Fill(1f, 1.2f, 1.7f).Put(b, V(0f, -1.1f, 2.35f));
            Of("VoidWhale_Parts_Engine", Black * 1.2f).Fill(2.1f, 1.7f, 2.2f).Put(b, V(0f, 0.7f, -1.05f));
            Of("GalacticLeopard_Parts_ControlRoom", Grey * 0.9f).Fill(1.9f, 0.6f, 1.15f).Put(b, V(0f, 1.6f, -0.85f));
            Of("GalacticLeopard_Main_Wing", Black * 1.3f).Fill(0.3f, 1.5f, 1.7f).Put(b, V(0f, 2.3f, -1.5f));
            Of("Bridge_Antenna", Grey).Tall(1.7f).Put(b, V(0.5f, 2.5f, -0.7f), V(-14f, 0f, 0f));
            }
            for (int e = -1; e <= 1; e += 2)
            {
                if (!whole) Of("SpaceExcalibur_Armor_01", Grey).Fill(0.35f, 1.3f, 3f).Mirror(e < 0).Put(b, V(e * 1.45f, -0.5f, 0.55f), V(0f, 0f, e * 10f));
                if (!whole) Of("VoidWhale_Main_Side", Rust * 0.8f).Fill(0.8f, 0.8f, 4.2f).Put(b, V(e * 1.35f, -1.35f, -0.1f), V(0f, 0f, e * -30f));
                Of("Cylinderical_Thruster", Dark * 1.4f).Fill(1.1f, 1.1f, 1.3f).Put(b, V(e * 1.15f, 0.5f, -1.8f));
                jets.Add(new SoftJet(t, V(e * 1.15f, 0.5f, -2.35f), Vector3.back, 1.05f, 1.9f, new Color(1f, 0.36f, 0.08f)));
            }
            if (!whole) Kitbash.Join(b);
            lamp = Smith.Node(t, "Searchlight", V(0.95f, 0.55f, 1.7f));
            Of("Bridge_Dish", Dark).Wide(0.7f).Put(lamp, Vector3.zero, V(90f, 0f, 0f));
            Of("Cylinderical_CoreShort", Grey).Fill(0.4f, 0.4f, 0.3f).Put(lamp, V(0f, 0f, -0.1f));
            beam = new SoftJet(t, V(0.95f, 0.55f, 1.8f), Vector3.forward, 0.55f, 5.5f, new Color(0.75f, 0.85f, 1f), 0.3f, true);
            var slit = new Sculpt().Box(V(0f, 1.62f, -0.26f), V(1.5f, 0.09f, 0.06f)).Box(V(0.98f, 1.62f, -0.85f), V(0.06f, 0.08f, 0.8f));
            for (int k = 0; k < 6; k++) slit.Box(V(1.5f, -0.1f, -1.5f + 0.42f * k), V(0.06f, 0.09f, 0.22f));
            Glint(t, "Slits", Red, slit);
            Glint(t, "Bow Lamp", new Color(1f, 0.85f, 0.6f), new Sculpt().Box(V(0.62f, -0.2f, 3.02f), V(0.24f, 0.12f, 0.1f)).Box(V(-0.62f, -0.2f, 3.02f), V(0.24f, 0.12f, 0.1f)));
            Turret(t, 0, V(0f, 0.75f, 1.35f), 1.35f);
            Turret(t, 0, V(0f, 0.75f, -0.75f), 1.05f);
            Turret(t, 0, V(1.5f, 0.2f, -0.35f), 0.8f);
        }

        void Escort(Transform t, int n)
        {
            // Four kinds of ship, all cut down to the length of the line.
            int kind = n % 4;
            Color paint = n % 3 == 0 ? Grey : n % 3 == 1 ? Black * 1.25f : Rust * 0.85f;
            Transform b = Smith.Node(t, "Hull");
            bool whole = n == 1 ? Warship(b, "VoidWhale", 1, 4.4f, new Color(1.6f, 1.45f, 1.45f)) : n == 4 ? Warship(b, "CraizanStar", 0, 4.4f, new Color(1.5f, 1.55f, 1.75f)) : n == 6 ? Warship(b, "GalacticLeopard", 2, 4.4f, new Color(1.55f, 1.55f, 1.75f)) : n == 7 && Warship(b, "VoidWhale", 3, 4.4f, new Color(1.6f, 1.45f, 1.45f));
            if (!whole)
            {
            string main = kind == 0 ? "GalacticLeopard_Main_Arch" : kind == 1 ? "VoidWhale_Main_Body" : kind == 2 ? "GalacticLeopard_Main_Storage" : "VoidWhale_Main_End";
            Of(main, paint, 0.8f).Fill(2.3f, 1.7f, 4.4f).Put(b, V(0f, -0.35f, 0f));
            Of("VoidWhale_Main_Side", Black).Fill(0.7f, 0.7f, 4.3f).Put(b, V(1.25f, -1.25f, 0f), V(0f, 0f, -28f));
            Of("VoidWhale_Main_Side", Black).Fill(0.7f, 0.7f, 4.3f).Put(b, V(-1.25f, -1.25f, 0f), V(0f, 0f, 28f));
            for (int k = 0; k < 2; k++) Of("SpaceExcalibur_Armor_02", k == 0 ? Grey : paint * 1.2f).Fill(0.3f, 0.95f, 1.7f).Put(b, V(1.24f, -0.25f, -0.98f + 1.95f * k), V(0f, 0f, 7f));
            Of("GalacticLeopard_Main_Forepart", paint * 1.15f).Fill(1.7f, 1.1f, 1.5f).Put(b, V(0f, -0.3f, 1.55f));
            if (kind == 1) { Of("VoidWhale_Parts_Bridge", Grey).Fill(1.7f, 0.65f, 1.1f).Put(b, V(0f, 0.85f, -0.95f)); Of("VoidWhale_Parts_Fin", paint).Fill(0.24f, 0.95f, 1f).Put(b, V(0f, 1.45f, -1.1f), V(0f, 180f, 0f)); }
            if (kind == 2) for (int k = -1; k <= 1; k += 2) Of("CraizanStar_MissileLauncher", Rust).Fill(1f, 0.6f, 1.2f).Put(b, V(k * 0.6f, 0.75f, -0.9f), V(-20f, 0f, 0f));
            if (kind == 3) for (int k = -1; k <= 1; k++) Of("Storage_Capsule", k == 0 ? Rust : Grey).Fill(0.6f, 0.6f, 1.4f).Put(b, V(k * 0.7f, 0.85f, -0.85f));
            if (kind == 0) { Of("SpaceExcalibur_Tiny_Thrusters", Dark * 1.3f).Fill(1.5f, 0.6f, 0.9f).Put(b, V(0f, 0.85f, -1f)); Of("Bridge_Dish", Grey).Wide(0.95f).Put(b, V(0.2f, 1.45f, -0.95f), V(-50f, 20f, 0f)); }
            }
            if (n == Count - 1)
                for (int e = -1; e <= 1; e += 2)
                {
                    Of("Cylinderical_Thruster", Dark * 1.4f).Fill(1f, 1f, 1f).Put(b, V(e * 0.62f, -0.35f, -2.15f));
                    jets.Add(new SoftJet(t, V(e * 0.62f, -0.35f, -2.6f), Vector3.back, 0.85f, 1.3f, new Color(1f, 0.36f, 0.08f)));
                }
            if (!whole) Kitbash.Join(b);
            var lit = new Sculpt();
            for (int k = 0; k < 8; k++) if (Forms.Hash(n, k) > 0.2f) lit.Box(V(1.42f, -0.72f, -1.75f + 0.5f * k), V(0.07f, 0.11f, 0.26f));
            lit.Box(V(0.9f, 0.66f, -0.95f), V(0.07f, 0.1f, 0.8f)).Box(V(1.02f, -0.3f, 2.1f), V(0.08f, 0.1f, 0.22f));
            Glint(t, "Slits", n == Count - 1 ? Red : new Color(1f, 0.62f, 0.22f), lit);
            Turret(t, n, V(0f, 0.55f, 0.55f), n % 2 == 1 ? 1.1f : 0.95f);
        }

        static readonly Dictionary<(Material, Color), Material> black = new Dictionary<(Material, Color), Material>();

        /// <summary>A whole warship for a hull: brought to the length of its place in the line, blacked over, its own ports and engines still lit.</summary>
        static bool Warship(Transform on, string family, int pick, float length, Color paint, float bulk = 1f)
        {
            Transform s = Fleet.Make(on, family, pick, Livery.Grey, length, 2f);
            if (s == null) return false;
            Bounds all = default;
            bool first = true;
            foreach (MeshFilter f in s.GetComponentsInChildren<MeshFilter>())
            {
                Bounds b = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = on.InverseTransformPoint(f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, V((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))));
                    if (first) { all = new Bounds(c, Vector3.zero); first = false; } else all.Encapsulate(c);
                }
                var r = f.GetComponent<MeshRenderer>();
                Material was = r.sharedMaterial;
                if (!black.TryGetValue((was, paint), out Material m) || m == null) { m = new Material(was); m.SetColor("_BaseColor", paint); black[(was, paint)] = m; }
                r.sharedMaterial = m;
            }
            // Broad ones are drawn in to the width of the line; the flank keeps its height.
            s.localScale = V(Mathf.Min(1f, 2.9f * bulk / all.size.x), Mathf.Min(1.25f, 2.7f * bulk / all.size.y), 1f);
            s.localPosition = V(0f, -0.3f, 0f);
            return true;
        }

        /// <summary>The fuel hull: three tanks in a cradle, and the hatch in its flank.</summary>
        void Tanker(Transform t)
        {
            Transform b = Smith.Node(t, "Hull");
            Of("VoidWhale_Main_Link", Black).Fill(2.3f, 1.5f, 1.4f).Put(b, V(0f, -0.45f, 1.5f));
            Of("VoidWhale_Main_Link", Black).Fill(2.3f, 1.5f, 1.4f).Put(b, V(0f, -0.45f, -1.5f));
            for (int k = -1; k <= 1; k++) Of("Storage_Tank", k == 0 ? Rust * 1.3f : Grey).Fill(1.2f, 1.2f, 4.3f).Put(b, V(k * 0.72f, k == 0 ? 0.45f : -0.15f, 0f));
            for (int k = -1; k <= 1; k++) Of("ProtonLegacy_Ring", Dark * 1.3f).Fill(2.7f, 0.3f, 2f).Put(b, V(0f, 0.05f, k * 1.6f), V(-90f, 0f, 0f));
            Of("VoidWhale_Main_Side", Rust).Fill(0.75f, 0.75f, 4.3f).Put(b, V(1.2f, -1.25f, 0f), V(0f, 0f, -28f));
            Of("VoidWhale_Main_Side", Rust).Fill(0.75f, 0.75f, 4.3f).Put(b, V(-1.2f, -1.25f, 0f), V(0f, 0f, 28f));
            Of("StarSparrow_Thruster", Dark).Fill(1.75f, 1.75f, 0.6f).Put(b, V(1.35f, -0.2f, 0f), V(0f, 90f, 0f));       // the hatch's coaming
            Of("VoidWhale_Parts_Pipe", Grey).Tall(2.6f).Put(b, V(1.15f, 0.72f, 0f), V(90f, 0f, 0f));
            Kitbash.Join(b);
            Forms.Put(t, "Warning Stripes", new Sculpt().Box(V(1.32f, 0.86f, 0f), V(0.2f, 0.16f, 3.8f)).Box(V(1.5f, -1.0f, 0f), V(0.16f, 0.16f, 3.8f)), Skins.Of(Surface.Hazard, new Color(0.5f, 0.36f, 0.1f), 1f, 0.12f));
            well = Smith.Node(t, "Hatch Well", V(1.62f, -0.2f, 0f));
            Transform lid = Smith.Node(t, "Hatch", V(1.72f, 0.72f, 0f));
            Of("SpaceExcalibur_Hatch", Rust * 1.4f).Fill(1.75f, 0.42f, 1.75f).Put(lid, V(0.04f, -0.9f, 0f), V(0f, 0f, -90f));
            var brace = new Sculpt().Beam(V(0.2f, -0.05f, 0f), V(0.24f, -1.6f, 0f), 0.16f).Beam(V(0.2f, -0.9f, -0.7f), V(0.2f, -0.9f, 0.7f), 0.14f).Rod(V(0f, 0f, -0.45f), V(0f, 0f, 0.45f), 0.14f, 8);
            Forms.Put(lid, "Lid Braces", brace, Yard.Armour(Yard.Dark * 1.5f, 0.8f));
            hatch = Bones.Bend(lid, Vector3.forward, -4f, 158f, 1.9f, 0.4f);
            Turret(t, FuelHull, V(0f, 1f, 1.4f), 0.75f);
        }

        /// <summary>The clamps under every hull that run on the rail, and the jaw of the coupling at each end.</summary>
        void Bogies(Transform s, int i)
        {
            Transform b = Smith.Node(s, "Running Gear");
            for (int e = -1; e <= 1; e += 2)
            {
                float z = (e > 0 ? Bow(i) : Stern(i)) * 0.55f * e;
                Of("VoidWhale_Parts_Cover", Dark).Fill(1.9f, 0.9f, 1f).Put(b, V(0f, -1.75f, z));
                for (int k = -1; k <= 1; k += 2) Of("Cylinderical_CoreShort", Dark * 1.5f).Fill(0.62f, 0.62f, 0.4f).Put(b, V(k * 0.75f, Keel + 0.05f, z), V(0f, 90f, 0f));
            }
            Of("StriderOx_Support", Dark * 1.2f).Fill(1.1f, 0.5f, (Bow(i) + Stern(i)) * 0.9f).Put(b, V(0f, -1.95f, (Bow(i) - Stern(i)) * 0.45f));
            Kitbash.Join(b);
        }

        /// <summary>The coupling from this hull to the next: a drawbar that slides in its tube and turns at both ends, low down by the rail.</summary>
        void Couple(int i)
        {
            Transform tube = tows[i] = Smith.Node(ships[i], "Coupling", V(0f, Keel, -Stern(i) * 0.86f)), bar = Smith.Node(ships[i + 1], "Drawbar", V(0f, Keel, Bow(i + 1) * 0.8f));
            MeshKit.Child(tube, "Tube", Foundry.Lathe("clad tube", 9, new Vector2(-0.3f, 0f), new Vector2(-0.3f, 0.34f), new Vector2(0.2f, 0.34f), new Vector2(0.2f, 0.2f), new Vector2(3.4f, 0.2f), new Vector2(3.4f, 0.28f), new Vector2(3.7f, 0.28f), new Vector2(3.7f, 0f)), Yard.Armour(Yard.Dark * 1.7f, 0.8f), Vector3.zero, Vector3.zero);
            MeshKit.Child(bar, "Bar", Foundry.Lathe("clad bar", 9, new Vector2(-0.3f, 0f), new Vector2(-0.3f, 0.32f), new Vector2(0.2f, 0.32f), new Vector2(0.2f, 0.12f), new Vector2(5f, 0.12f), new Vector2(5f, 0f)), Look.Lit(new Color(0.5f, 0.5f, 0.56f), 0.3f), Vector3.zero, Vector3.zero);
            Bones.Push(tube, bar);
        }

        /// <summary>The rail it comes down to: right round the ring, broken in places, held by long girders from the line it left.</summary>
        void Rail()
        {
            track = Smith.Node(Hull, "Rail");
            Sculpt steel = new Sculpt(), lamps = new Sculpt();
            const int n = 48;
            Vector3 P(float a, float r, float z) => Yard.At(a, r, z);
            for (int i = 0; i < n; i++)
            {
                float a = i * Tunnel.TwoPi / n, b = (i + 1) * Tunnel.TwoPi / n;
                if (i % 16 < 14)
                {
                    for (int e = -1; e <= 1; e += 2) steel.Beam(P(a, 10.75f, -Z + e * 0.75f), P(b, 10.75f, -Z + e * 0.75f), 0.3f).Beam(P(a, 11.7f, -Z + e * 0.5f), P(b, 11.7f, -Z + e * 0.5f), 0.22f);
                    steel.Beam(P(a, 10.75f, -Z - 0.75f), P(a, 10.75f, -Z + 0.75f), 0.24f).Beam(P(a, 10.75f, -Z - 0.7f), P(b, 11.7f, -Z - 0.5f), 0.14f);
                }
                if (i % 6 == 2) lamps.Box(P(a, 10.7f, -Z - 0.95f), Vector3.one * 0.24f);
                if (i % 12 == 5)
                {
                    // The girders back, lattice between two rails.
                    for (int e = -1; e <= 1; e += 2) steel.Beam(P(a + e * 0.05f, 11.2f, -Z), P(a + e * 0.05f, 9.6f, 14f), 0.24f);
                    for (int k = 0; k < 12; k++) steel.Beam(P(a + (k % 2 == 0 ? -0.05f : 0.05f), Mathf.Lerp(11.2f, 9.6f, k / 12f), Mathf.Lerp(-Z, 14f, k / 12f)), P(a + (k % 2 == 0 ? 0.05f : -0.05f), Mathf.Lerp(11.2f, 9.6f, (k + 1) / 12f), Mathf.Lerp(-Z, 14f, (k + 1) / 12f)), 0.15f);
                }
                // The line it came by winds away behind, narrowing into the dark.
                float u = i / (float)n, v = (i + 1f) / n;
                if (i % 13 > 9) continue;
                Vector3 W(float k, float r) => Yard.At(-k * 11f, (8.2f + r) * Mathf.Lerp(1f, 0.35f, k), 4f + 44f * k);
                steel.Beam(W(u, 0f), W(v, 0f), 0.24f).Beam(W(u, 1f), W(v, 1f), 0.2f).Beam(W(u, 0f), W(v, 1f), 0.12f).Beam(W(u, 0f), W(u, 1f), 0.14f);
                if (i % 5 == 0) lamps.Box(W(u, -0.3f), Vector3.one * 0.22f);
            }
            Forms.Put(track, "Girders", steel, Yard.Armour(new Color(0.24f, 0.21f, 0.28f), 1.4f));
            Forms.Put(track, "Rail Lamps", lamps, Look.Glow(new Color(1f, 0.55f, 0.2f), 1.4f));
        }

        // ---------------------------------------------------------------- where it is

        public bool Down => dive >= 0f;
        public bool Here(int i) => !(Halved && i == Lost);
        /// <summary>0 coiled up in the lane, 1 down on the rail: each hull a little after the one before it, down and up again.</summary>
        float Landed(int i, float ahead)
        {
            if (dive < 0f) return 0f;
            return Tunnel.EaseInOut((dive + ahead - i * 0.12f) / 1.8f) * (1f - (rise < 0f ? 0f : Tunnel.EaseInOut((rise + ahead - i * 0.08f) / 1.4f)));
        }
        public float AngleOf(int i, float ahead = 0f) => Tunnel.Wrap(head + rate * ahead - Mathf.Lerp(CoilBack[i], RingBack[i], Landed(i, ahead)));
        public float DepthOf(int i, float ahead = 0f) => Mathf.Lerp(Z - 1.6f + 0.42f * i, RingDeep[i], Landed(i, ahead));
        public float OutOf(int i, float ahead = 0f) { float k = Landed(i, ahead); return Mathf.Lerp(CoilOut[i], Tunnel.ConeRadius(DepthOf(i, ahead)), k); }

        void Place(int i, float a, float r, float z)
        {
            Transform t = hulls[i];
            t.localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z - CurrentZ);
            t.localScale = Vector3.one * (Tunnel.ConeRadius(Mathf.Clamp(z, 0f, 22f)) / Tunnel.RingRadius);
            t.localRotation = Forge.Turn(a * Mathf.Rad2Deg);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            foreach (SoftJet j in jets) j.Tick(1f, FightTime, CurrentZ - Z);
            // The searchlight on its bow swings to and fro over the track ahead, and is out while the line is on your ring.
            Quaternion look = Quaternion.Euler(8f * Mathf.Sin(FightTime * 0.9f), 34f * Mathf.Sin(FightTime * 0.65f), 0f);
            lamp.localRotation = look;
            beam.Way = look * Vector3.forward;
            beam.Tick(depth[0] > 5f && !leaving ? 1f : 0f, FightTime, CurrentZ - Z);
            if (leaving) return;
            if (State == St.Intro) { dive = rise = -1f; }
            if (State != St.Dying) { rate = Mathf.MoveTowards(rate, wanted, dt * 2.4f); head = Tunnel.Wrap(head + rate * dt); }
            if (dive >= 0f) dive += dt;
            if (rise >= 0f) rise += dt;
            spark -= dt;
            bool grind = spark <= 0f && State == St.Fight && Down;
            if (grind) spark = 0.05f;
            int one = Random.Range(0, OnRing);
            for (int i = 0; i < Count; i++)
            {
                float a = AngleOf(i);
                depth[i] = State == St.Fight ? DepthOf(i) : CurrentZ - 1.6f + 0.42f * i;
                reach[i] = State == St.Fight ? OutOf(i) : CoilOut[i];
                Place(i, a, reach[i], depth[i]);
                // The coil is not flat: a slow wave runs down the line, and every hull leans into its turn.
                float loose = 1f - Landed(i, 0f);
                ride[i].Shift = new Vector3(0.5f * Mathf.Sin(FightTime * 1.3f - i * 0.8f), 0.22f * Mathf.Sin(FightTime * 1.7f - i * 0.9f), 0f) * loose;
                ride[i].Lean = new Vector3(4f * Mathf.Sin(FightTime * 1.5f - i * 0.8f), 5f * Mathf.Sin(FightTime * 1.3f - i * 0.8f + 1f), 9f + 5f * Mathf.Sin(FightTime - i * 0.7f)) * loose;
                if (grind && i == one && Here(i) && loose < 0.1f) Effects.I.Sparks(Tunnel.Point(a, depth[i], 1.32f), Fuel, 2);
            }
            float top = Tunnel.Delta(Mathf.PI * 0.5f, AngleOf(FuelHull));
            lap.Now = State == St.Fight && tank.Alive && Mathf.Abs(top) < 1.12f;
            hatch.Aim = lap.Now ? 150f : 0f;
            tank.T.localScale = hulls[FuelHull].localScale;
            Vector3 you = G.Player.Position;
            foreach (Gun g in guns) if (depth[g.Hull] > 5f && State != St.Dying) g.Joint.Track(you); else g.Joint.Rest();
            if (Halved && State == St.Fight && (burn -= dt) <= 0f)
            {
                burn = 0.08f;
                int i = Random.value < 0.5f ? Lost - 1 : 1;
                Vfx.I.Burn(ships[i].TransformPoint(new Vector3(0.6f, 0.6f, i == 1 ? 0f : -1.4f)), 2f, Random.Range(0.2f, 0.9f));
            }
        }

        // ---------------------------------------------------------------- the fight

        /// <summary>A pair from whichever gun is truest on you.</summary>
        IEnumerator Salvo(int shots)
        {
            Gun best = null;
            foreach (Gun g in guns) if (Here(g.Hull) && g.Next < FightTime && (best == null || g.Joint.OnMark - 0.15f * g.Hull * Random.value > best.Joint.OnMark)) best = g;
            if (best == null) yield break;
            best.Next = FightTime + 1.2f;
            for (int i = 0; i < shots; i++)
            {
                Vector3 at = best.Barrel.TransformPoint(new Vector3(i % 2 == 0 ? 0.2f : -0.2f, 0f, 1.35f));
                best.Joint.Fire(0.3f);
                ride[best.Hull].Kick(new Vector3(0f, -0.8f, -0.8f), Vector3.zero);
                if (PlayerReady) G.Shots.FireEnemy(at, G.Player.Angle, 15f, 1.1f);
                Vfx.I.Wake(at, Fuel, 1.8f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.6f);
                yield return Wait(0.2f);
            }
        }

        /// <summary>A jerk that runs down the line from the first hull, taking up the slack.</summary>
        IEnumerator Jerk(float power)
        {
            for (int i = 0; i < Count; i++) { ride[i].Kick(new Vector3(0f, 0.6f, 3.4f) * power, new Vector3(30f, 0f, 14f) * power); if (i % 2 == 0) AudioHub.I.Play(Sfx.Hit, 0.35f, 0.4f); yield return Wait(0.06f); }
        }

        protected override IEnumerator Round()
        {
            // A lap coiled up in the lane, guns bearing; then down on to the ring for another.
            float lapTime = Tunnel.TwoPi / Mathf.Abs(wanted);
            for (float t = 0f; t < lapTime * 0.95f;)
            {
                yield return Salvo(Halved ? 4 : 3);
                yield return Wait(0.6f);
                t += (Halved ? 0.8f : 0.6f) + 0.6f;
            }
            Warn();
            AudioHub.I.Play(Sfx.Warning, 0.9f, 0.5f);
            StartCoroutine(Jerk(1f));
            dive = 0f; rise = -1f;
            G.AddHazard(TrainOnRing.Create(G.HazardRoot, this));
            yield return Wait(1.9f + (Halved ? 4.6f : 4.1f));
            StartCoroutine(Jerk(0.8f));
            rise = 0f;
            yield return Wait(2.1f);
            dive = rise = -1f;
        }

        protected override void OnLit(Part p, bool lit)
        {
            if (p == tank) AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.45f, lit ? 0.6f : 0.4f);
        }

        protected override void OnHalved()
        {
            // One hull goes out of the middle of it, and the whole line is thrown into reverse.
            Vector3 at = hulls[Lost].position;
            Vfx.I.Fireball(at, 3.2f, Fuel);
            Breakup.I.Wreck(hulls[Lost], at, new Vector3(at.x, at.y, 0f).normalized * 5f, 1.5f, 2f, 0.6f, 34);
            hulls[Lost].gameObject.SetActive(false);
            tows[Lost - 1].gameObject.SetActive(false);
            Bones.Jolt(2f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.8f);
        }

        protected override IEnumerator HalfTime()
        {
            // It brakes, screaming, and backs round the other way, the last hull leading.
            AudioHub.I.Play(Sfx.Warning, 0.9f, 0.4f);
            float old = wanted;
            wanted = 0f;
            StartCoroutine(Jerk(-1.6f));
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { Effects.I.Sparks(ships[Random.Range(0, Count)].TransformPoint(new Vector3(0.6f, Keel, 0f)), Fuel, 2); yield return null; }
            wanted = -Mathf.Sign(old) * 1.35f;
            yield return Wait(0.5f);
        }

        protected override void OnPartDestroyed(Part p) { if (p == tank) Strike(Core, 1f); }

        protected override IEnumerator Die()
        {
            // It takes the last bend too fast and leaves the line, one hull after another, straight on into the dark.
            leaving = true;
            float way = rate < 0f ? -1f : 1f, q = 0f, v = Mathf.Abs(rate), exit = AngleOf(way > 0f ? 0 : Count - 1) + way * 0.5f;
            AudioHub.I.Play(Sfx.Warning, 1f, 0.45f);
            foreach (Gun g in guns) g.Joint.Limp = true;
            for (int i = 0; i < Count; i++) { ride[i].Shift = ride[i].Lean = Vector3.zero; }
            hatch.Aim = 150f;
            var burst = new bool[Count];
            float[] from = (float[])depth.Clone(), was = (float[])reach.Clone(), at0 = new float[Count];
            for (int i = 0; i < Count; i++) at0[i] = Mathf.Lerp(CoilBack[i], RingBack[i], Landed(i, 0f));
            Vector3 bend = Yard.At(exit, 1f), dir = (new Vector3(-bend.y, bend.x, 0f) * (way * 0.5f) + bend * 0.12f + Vector3.forward * 0.9f).normalized;
            for (float t = 0f; t < 4.6f; t += Time.deltaTime)
            {
                v += Time.deltaTime * 2.2f;
                q += v * Time.deltaTime;
                float even = Tunnel.EaseInOut(t * 1.2f);
                for (int i = 0; i < Count; i++)
                {
                    if (!hulls[i].gameObject.activeSelf) continue;
                    float line = Mathf.Lerp(at0[i], RingBack[i], even), ends = Mathf.Lerp(at0[Count - 1], RingBack[Count - 1], even);
                    float on = q - (way > 0f ? line : ends - line) - 0.5f;       // how far past the bend, in radians of track
                    if (on < 0f) { Place(i, exit + way * on, Mathf.Lerp(was[i], R, even), Mathf.Lerp(from[i], CurrentZ, even)); continue; }
                    Vector3 p = Yard.At(exit, Mathf.Lerp(was[i], R, even)) + dir * (on * R);
                    hulls[i].localScale = Vector3.one * (R / Tunnel.RingRadius);
                    hulls[i].localRotation = Quaternion.LookRotation(Quaternion.AngleAxis(Mathf.Min(70f, on * 14f), dir) * Vector3.Cross(bend, dir * way), dir * way);
                    hulls[i].localPosition = p;
                    if (on > 0.4f && !burst[i])
                    {
                        burst[i] = true;
                        Vfx.I.Fireball(CentrePos + p, i == FuelHull ? 4f : 1.9f, Fuel);
                        AudioHub.I.Play(i == FuelHull ? Sfx.BigBoom : Sfx.Boom, 0.8f, 0.7f + 0.05f * i);
                        Bones.Jolt(1f);
                        Juice.I.Shake(0.4f);
                    }
                    if (on > 0.5f && Random.value < 0.35f) Vfx.I.Burn(CentrePos + p, 4f, Random.Range(0.1f, 0.8f));
                }
                yield return null;
            }
        }

        /// <summary>The convoy as something to run into, while it is down on the ring.</summary>
        sealed class TrainOnRing : Hazard
        {
            Ironclad train;
            float hurt;
            public static TrainOnRing Create(Transform parent, Ironclad train)
            {
                var go = new GameObject("Convoy on the Ring");
                go.transform.SetParent(parent, false);
                var h = go.AddComponent<TrainOnRing>();
                h.train = train;
                return h;
            }

            bool Hit(Vector2 p, float z, float hull, float ahead)
            {
                float d = p.magnitude, a = Mathf.Atan2(p.y, p.x);
                for (int i = 0; i < Count; i++)
                {
                    if (!train.Here(i) || Mathf.Abs(train.DepthOf(i, ahead) - z) > 1.5f + hull * 0.8f) continue;
                    float r = train.OutOf(i, ahead), along = Tunnel.Delta(train.AngleOf(i, ahead), a) * Mathf.Max(d, 1f);
                    if (d > r - 1.7f - hull && along < Bow(i) + hull && along > -Stern(i) - hull) return true;
                }
                return false;
            }

            public override void Tick(float dt, Game game)
            {
                if (train == null || !train.Down || train.State != St.Fight) { Remove(); return; }
                hurt -= dt;
                PlayerShip ship = game.Player;
                if (ship.Alive && hurt <= 0f && Hit(ship.Position, ship.Position.z, HullHalf, 0f)) { hurt = 0.6f; game.PlayerCrash(); }
                Juice.I.Shake(0.012f);
            }

            public override bool Threatens(float angle, float within)
            {
                if (train == null || !train.Down) return false;
                var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Tunnel.RingRadius;
                // You go round with it, so what matters is where you are among the hulls when it is down.
                for (float t = 0f; t <= Mathf.Min(within, 0.2f); t += 0.1f) if (Hit(p, 0f, HullHalf + 0.1f, t)) return true;
                return false;
            }

            /// <summary>The middle of the nearest gap between two hulls.</summary>
            public override float LaneAt(float angle)
            {
                if (train == null || !train.Down || train.dive < 0.2f || train.rise > 1.3f) return float.NaN;
                float best = float.NaN, d = 99f, ahead = train.head + train.rate * 0.17f;
                for (int i = 0; i < OnRing; i++)
                {
                    float stern = ahead - RingBack[i] - Stern(i) / Tunnel.RingRadius, bow = ahead - (i + 1 < OnRing ? RingBack[i + 1] : Tunnel.TwoPi) + Bow((i + 1) % OnRing) / Tunnel.RingRadius;
                    float a = Tunnel.Wrap(bow + Mathf.Repeat(stern - bow, Tunnel.TwoPi) * 0.5f);
                    float k = Mathf.Abs(Tunnel.Delta(a, angle));
                    if (k < d) { d = k; best = a; }
                }
                return best;
            }

            public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        }
    }

    // ================================================================ 18

    /// <summary>
    /// GLASSHEART. A living crystal beast. Folded, its eight armoured arms lie shut over it like grey rock; it sounds a note, opens
    /// on a blazing violet body with a dark seed in its jaws, and drives every arm out to your ring in solid crystal, so that you
    /// are shut in a cell, and the cell fills. Shoot out a wall: only down the line of a broken arm can the seed be hit. It grows back.
    /// Broken, it sows itself in the dark round it: Glassheart.Second.cs (RSG-T313).
    /// </summary>
    public sealed partial class Glassheart : KitBoss
    {
        static readonly Color Husk = new Color(0.3f, 0.295f, 0.33f), Seed = new Color(1f, 0.22f, 0.62f), Glow = new Color(0.55f, 0.16f, 1f), Flesh = new Color(0.36f, 0.16f, 0.7f);
        const int Arms = 8, Links = 3;
        const float Root = 1.85f, Eighth = Mathf.PI / 4f;
        static readonly float[] Long = { 2.5f, 2.35f, 2.2f }, Broad = { 0.86f, 1.1f, 0.86f, 0.42f };

        readonly Skeleton.Hinge[,] joint = new Skeleton.Hinge[Arms, Links];
        readonly Skeleton.Hinge[] jaws = new Skeleton.Hinge[4];
        readonly Transform[] arm = new Transform[Arms], claw = new Transform[Arms];
        readonly List<Transform>[] husk = new List<Transform>[Arms];
        readonly MeshRenderer[] vein = new MeshRenderer[Arms * Links];
        readonly bool[] stripped = new bool[Arms], dead = new bool[Arms];
        readonly float[] whip = new float[Arms];
        readonly List<MeshRenderer> hearts = new List<MeshRenderer>();
        readonly Skeleton.Beat drive = new Skeleton.Beat(0.86f, 0.13f, 0.5f, 0.9f);
        Skeleton.Float body;
        Skeleton.Spring turn;
        Transform beast, mane, seed, backlight, blaze;
        CrystalArms walls;
        Breach breach;
        float open, want, sing, turnTo;
        bool still;

        /// <summary>The seed feels only what comes down the line of a broken arm.</summary>
        sealed class Breach : Lock
        {
            public CrystalArms Of;
            float Line(float from) => Of == null || Of.Dead ? float.NaN : Of.Broken(from);
            public override bool Open(Part p) => !float.IsNaN(Line(0f));
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Line(((Glassheart)boss).G.Player.Angle);
        }

        protected override float Grade => 0.45f;
        protected override float Uptime => 0.42f;
        protected override bool HullTurns => false;
        protected override Surface Made => Surface.Rock;

        static Material Rock(float tone) => Skins.Of(Surface.Rock, Husk * tone, 2.2f, 0.07f);
        static Material Crystal(Color c, float shine = 0.3f) => Skins.Of(Surface.Ice, c, 1.8f, shine);

        // ---------------------------------------------------------------- the body: x of an arm runs out, its back is at +z and its crystal side at -z

        protected override void Build()
        {
            Body.Radius = R * 0.84f;
            backlight = Around.Backlight(Hull, new Color(0.45f, 0.2f, 0.95f), 0.36f, R * 4.4f);
            beast = Smith.Node(Hull, "Beast");
            Transform trunk = Smith.Node(beast, "Trunk");
            body = Bones.Hang(trunk, 0.8f, 0.4f); body.Breath = 0.22f; body.Roll = 2f;
            Trunk(trunk);
            for (int i = 0; i < Arms; i++) Arm(trunk, i);
            Mouth(trunk);
            Guard(breach = new Breach(), Core);
            BuildGrove();
        }

        void Trunk(Transform t)
        {
            // Behind: a ribbed back in lapping rings, and a mane of long crystal standing out between the arms.
            Sculpt rock = new Sculpt(), dark = new Sculpt(), lit = new Sculpt(), hot = new Sculpt();
            for (int k = 0; k < 5; k++)
            {
                float z = 0.4f + k * 0.75f, r = 2.7f - 0.16f * k * k * 0.8f;
                for (int i = 0; i < 12; i++)
                {
                    float a = (i + 0.5f * (k % 2)) * Tunnel.TwoPi / 12f, j = Forms.Hash(i, k);
                    rock.Lump(Yard.At(a, r, z), new Vector3(0.78f + 0.14f * j, 0.8f, 0.62f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg) * Quaternion.Euler(0f, 24f, 0f), 0.16f, 7, 5);
                }
            }
            mane = Smith.Node(t, "Mane", new Vector3(0f, 0f, 1.6f));
            for (int i = 0; i < 40; i++)
            {
                float h = Forms.Hash(i, 3), a = i * 2.399f, len = 2.6f + 2.6f * h * h + (i % 5 == 0 ? 1.3f : 0f);
                Vector3 from = Yard.At(a, 1.6f, 0.6f), to = Yard.At(a + 0.14f * (Forms.Hash(i, 6) - 0.5f), 1.6f + len, 1.4f - 1.6f * h);
                (i % 3 == 0 ? dark : i % 7 == 4 ? hot : lit).Spar(from, to, 0.24f + 0.2f * Forms.Hash(i, 9), i);
            }
            Forms.Put(t, "Back", rock, Rock(0.8f));
            Forms.Put(mane, "Crystals", lit, Crystal(Flesh));
            Forms.Put(mane, "Dark Crystals", dark, Crystal(Shards.Deep * 1.3f, 0.14f));
            hearts.Add(Forms.Put(mane, "Lit Crystals", hot, Look.Glow(Glow, 1.4f)).GetComponent<MeshRenderer>());
            // The body itself: lobes of crystal round the throat, split by light.
            Sculpt lobes = new Sculpt(), seams = new Sculpt(), bed = new Sculpt();
            for (int i = 0; i < Arms; i++)
            {
                float a = (i + 0.5f) * Eighth;
                lobes.Spar(Yard.At(a, 0.7f, 1f), Yard.At(a, 2.5f, -1.15f), 0.66f, i).Spar(Yard.At(a, 1.2f, 0.9f), Yard.At(a + 0.1f, 1.95f, -1.7f), 0.36f, i + 9);
                for (int s = -1; s <= 1; s += 2) bed.Spar(Yard.At(a + s * 0.2f, 1.5f, 0.5f), Yard.At(a + s * 0.24f, 2.7f, -0.7f - 0.4f * Forms.Hash(i, s + 4)), 0.24f, i * 2 + s);
                seams.Tube(new[] { Yard.At(a - Eighth * 0.5f, 0.75f, -0.35f), Yard.At(a - Eighth * 0.5f, 1.5f, -0.55f), Yard.At(a - Eighth * 0.5f, 2.35f, 0f) }, new[] { 0.1f, 0.14f, 0f }, 5);
            }
            Forms.Put(t, "Lobes", lobes, Crystal(Flesh * 1.15f, 0.36f));
            Forms.Put(t, "Lobe Edges", bed, Crystal(new Color(0.5f, 0.3f, 0.85f), 0.3f));
            hearts.Add(Forms.Put(t, "Seams", seams, Look.Glow(Glow, 1.6f)).GetComponent<MeshRenderer>());
            blaze = MeshKit.Child(t, "Blaze", Look.HaloCard, Look.Halo(new Color(0.6f, 0.2f, 1f), 0.8f), new Vector3(0f, 0f, 0.4f), Vector3.zero, 9f).transform;
        }

        /// <summary>One lapping plate of an arm's shell, from x0 to x1: high in the back, flat beneath, flared where it overlaps the next.</summary>
        static void Shell(Sculpt s, float x0, float x1, float w0, float w1, float deep, int seed)
        {
            Vector3[] Ring(float x, float w, float d, int n)
            {
                float J(int k) => 1f + 0.12f * (Forms.Hash(seed * 5 + n, k) - 0.5f);
                return new[] { new Vector3(x, w, 0f), new Vector3(x, w * 0.94f * J(1), d * 0.42f), new Vector3(x, w * 0.55f * J(2), d * 0.86f * J(3)), new Vector3(x, 0f, d * J(4)), new Vector3(x, -w * 0.55f * J(5), d * 0.86f * J(6)), new Vector3(x, -w * 0.94f * J(7), d * 0.42f), new Vector3(x, -w, 0f), new Vector3(x, 0f, 0.06f) };
            }
            Forms.Loft(s, new[] { Ring(x0, w0 * 0.86f, deep * 0.82f, 0), Ring(x0 + 0.12f, w0, deep, 1), Ring(Mathf.Lerp(x0, x1, 0.6f), Mathf.Lerp(w0, w1, 0.6f) * 1.02f, deep * 1.02f, 2), Ring(x1, w1 * 1.13f, deep * 1.16f, 3) });
        }

        void Arm(Transform on, int i)
        {
            husk[i] = new List<Transform>();
            Transform t = arm[i] = Smith.Node(on, "Arm", Yard.At(i * Eighth, Root, i % 2 == 0 ? 0.1f : 0.45f));
            t.localRotation = Forge.Turn(i * Eighth * Mathf.Rad2Deg);
            Transform link = t;
            for (int k = 0; k < Links; k++)
            {
                if (k > 0) link = Smith.Node(link, "Link", new Vector3(Long[k - 1], 0f, 0f));
                float len = Long[k], w0 = Broad[k], w1 = Broad[k + 1], deep = 0.62f - 0.1f * k;
                Sculpt rock = new Sculpt(), spine = new Sculpt(), flesh = new Sculpt(), lit = new Sculpt(), knuckle = new Sculpt();
                // The limb inside: one long crystal, with rows of blades beneath it that catch the light.
                flesh.Spar(new Vector3(-0.15f, 0f, -0.02f), new Vector3(len * 1.04f, 0f, -0.02f), (w0 + w1) * 0.31f, i + k * 3);
                for (int n = 0; n < 5; n++)
                {
                    float u = (n + 0.5f) / 5f, w = Mathf.Lerp(w0, w1, u);
                    for (int s = -1; s <= 1; s += 2) (n % 2 == 0 ? flesh : lit).Spar(new Vector3(u * len, s * w * 0.4f, 0f), new Vector3(u * len + 0.28f, s * w * (0.62f + 0.2f * Forms.Hash(n, k)), -0.5f - 0.25f * Forms.Hash(n, k + i)), 0.13f, n + k * 7);
                }
                lit.Tube(new[] { new Vector3(0.05f, 0f, -0.34f), new Vector3(len * 0.5f, 0f, -0.42f), new Vector3(len * 0.98f, 0f, -0.3f) }, new[] { 0.07f, 0.11f, 0.05f }, 5);
                // The shell on its back: three plates, each lapping the one after, with a ridge of thorns.
                for (int n = 0; n < 3; n++)
                {
                    float x0 = len * (0.02f + 0.31f * n), x1 = x0 + len * 0.4f;
                    Shell(rock, x0, x1, Mathf.Lerp(w0, w1, x0 / len), Mathf.Lerp(w0, w1, Mathf.Min(1f, x1 / len)), deep * (1f - 0.08f * n), i * 9 + k * 3 + n);
                    spine.Thorn(new Vector3(x1 - 0.28f, 0f, deep * 0.9f), new Vector3(0.62f, 0f, 0.4f), new Vector3(0.24f, 0f, -0.12f), 0.17f - 0.03f * k);
                    for (int s = -1; s <= 1; s += 2) spine.Thorn(new Vector3(x1 - 0.2f, s * Mathf.Lerp(w0, w1, 0.3f * n + 0.3f) * 0.92f, 0.16f), new Vector3(0.42f, s * 0.28f, 0f), new Vector3(0.2f, 0f, -0.1f), 0.12f);
                }
                knuckle.Lump(Vector3.zero, new Vector3(0.55f, w0 * 0.82f, 0.5f), Quaternion.identity, 0.08f, 9, 6);
                for (int s = -1; s <= 1; s += 2) knuckle.Lump(new Vector3(0f, s * w0 * 0.84f, 0f), new Vector3(0.36f, 0.24f, 0.36f), Quaternion.identity, 0.05f, 8, 5);
                Transform shell = Smith.Node(link, "Shell");
                Forms.Put(shell, "Plates", rock, Rock(i % 2 == 0 ? 1f : 0.84f));
                Forms.Put(shell, "Thorns", spine, Rock(0.62f));
                husk[i].Add(shell);
                Forms.Put(link, "Knuckle", knuckle, Rock(0.55f));
                Forms.Put(link, "Limb", flesh, Crystal(Flesh));
                vein[i * Links + k] = Forms.Put(link, "Vein", lit, Look.Glow(Glow, 1.5f)).GetComponent<MeshRenderer>();
                joint[i, k] = Bones.Bend(link, Vector3.up, -30f, k == 0 ? 95f : 88f, 2.1f - 0.3f * k, 0.42f);
            }
            // The claw: a hooked spike of clear crystal between two short ones.
            claw[i] = Smith.Node(link, "Claw", new Vector3(Long[Links - 1], 0f, 0f));
            var tip = new Sculpt().Tube(new[] { new Vector3(-0.25f, 0f, 0.05f), new Vector3(0.35f, 0f, 0.12f), new Vector3(1f, 0f, -0.04f), new Vector3(1.55f, 0f, -0.42f) }, new[] { 0.4f, 0.34f, 0.19f, 0f }, 6);
            for (int s = -1; s <= 1; s += 2) tip.Tube(new[] { new Vector3(-0.1f, s * 0.3f, 0f), new Vector3(0.4f, s * 0.46f, 0f), new Vector3(0.85f, s * 0.38f, -0.25f) }, new[] { 0.18f, 0.14f, 0f }, 5);
            Forms.Put(claw[i], "Spike", tip, Crystal(new Color(0.55f, 0.42f, 0.85f), 0.4f));
        }

        void Mouth(Transform on)
        {
            Transform well = Smith.Node(on, "Mouth", new Vector3(0f, 0f, -1.2f));
            seed = NewNode("Seed");
            Forms.Put(seed, "Seed Husk", new Sculpt().Spar(new Vector3(0f, -1.25f, 0f), new Vector3(0f, 1.35f, 0f), 0.8f, 3), Skins.Of(Surface.Ice, new Color(0.07f, 0.055f, 0.1f), 1f, 0.05f));
            var slits = new Sculpt();
            for (int k = 0; k < 5; k++) { float a = k * 1.256f; Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.78f; slits.Tube(new[] { o * 0.8f + Vector3.down * 0.95f, o, o * 0.86f + Vector3.up * 0.86f }, new[] { 0f, 0.17f, 0f }, 4); }
            Lamp(seed, slits.Done("seed slits"), Vector3.zero);
            Core = new Part { Name = "Seed", T = seed, Hp = 100, Max = 100, Color = Seed, Size = 2.2f };
            Ride(Core, well);
            // Four jaws that hold it, each a hooked blade on its own hinge.
            for (int k = 0; k < jaws.Length; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f;
                Transform j = Smith.Node(on, "Jaw", Yard.At(a, 1.35f, -0.75f));
                j.localRotation = Forge.Turn(a * Mathf.Rad2Deg);
                var b = new Sculpt().Tube(new[] { new Vector3(-0.1f, 0f, 0.3f), new Vector3(0.42f, 0f, -0.55f), new Vector3(0.12f, 0f, -1.35f), new Vector3(-0.72f, 0f, -1.75f) }, new[] { 0.36f, 0.34f, 0.24f, 0f }, 6, 0.7f);
                for (int s = 0; s < 3; s++) b.Thorn(new Vector3(0.2f - 0.12f * s, 0f, -0.7f - 0.35f * s), new Vector3(-0.42f, 0f, -0.06f), new Vector3(0f, 0f, -0.14f), 0.1f);
                Forms.Put(j, "Blade", b, Rock(0.7f));
                jaws[k] = Bones.Bend(j, Vector3.up, -46f, 16f, 3.2f, 0.4f);
            }
        }

        // ---------------------------------------------------------------- the fight

        void Note(float pitch, float loud = 0.8f) { AudioHub.I.Play(Sfx.Ping, loud, pitch); AudioHub.I.Play(Sfx.Ping, loud * 0.6f, pitch * 0.5f); sing = 1f; }

        /// <summary>One arm cracks like a whip and lets splinters go off its claw.</summary>
        IEnumerator Fling(int i, int shots)
        {
            if (dead[i]) yield break;
            whip[i] = 1f;
            yield return Wait(0.26f);
            for (int k = 0; k < Links; k++) joint[i, k].Kick(-420f);
            for (int s = 0; s < shots; s++)
            {
                if (PlayerReady) G.Shots.FireEnemy(claw[i].TransformPoint(new Vector3(1.4f, 0f, -0.3f)), G.Player.Angle + (s - (shots - 1) * 0.5f) * 0.42f, 13.5f, 1.1f);
                Effects.I.Sparkle(claw[i].position, Glow, 4, 1f);
            }
            AudioHub.I.Play(Sfx.Flick, 0.6f, 0.8f);
        }

        /// <summary>The arm nearest this angle.</summary>
        int Nearest(float angle) => (Mathf.RoundToInt(Tunnel.Wrap(angle - turn.At) / Eighth) % Arms + Arms) % Arms;

        protected override IEnumerator Round()
        {
            // The note, and it opens on it.
            Note(0.55f);
            want = 1f;
            Warn();
            yield return Wait(0.75f);
            Note(0.82f, 0.6f);
            walls = CrystalArms.Create(G.HazardRoot, Z - 2.4f, G.Player.Angle, Halved ? 0.16f * (Random.value < 0.5f ? -1f : 1f) : 0f, Halved ? 6.6f : 7.2f, Halved ? 2.5f : 2.9f, 11);
            breach.Of = walls;
            G.AddHazard(walls);
            drive.Go();
            turnTo = turn.At + Tunnel.Delta(0f, walls.First - turn.At - Eighth * Mathf.Round(Tunnel.Delta(0f, walls.First - turn.At) / Eighth));
            int t = 0;
            for (float s = 0f; s < (Halved ? 7.8f : 8.4f) && walls != null && !walls.Dead; s += 1.1f)
            {
                yield return Wait(1.1f);
                Note(t++ % 2 == 0 ? 0.55f : 0.66f, 0.35f);
                if (s > 2.4f && t % (Halved ? 1 : 2) == 0) StartCoroutine(Fling(Nearest(G.Player.Angle + (t % 4 < 2 ? 1f : -1f)), 1));
            }
            // It claps shut, and everything loose on it flies.
            want = 0f;
            yield return Wait(0.45f);
            Bones.Jolt(0.9f);
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.3f);
            yield return RingVolley(Halved ? 22 : 16, 62f, 13f);
            yield return Wait(0.5f);
            for (int k = 0; k < (Halved ? 4 : 2); k++) { StartCoroutine(Fling(Nearest(G.Player.Angle + (k % 2 == 0 ? 0.6f : -0.6f)), 2)); yield return Wait(0.38f); }
            yield return Wait(0.4f);
        }

        protected override void OnLit(Part p, bool lit)
        {
            if (lit) { Note(1.1f, 0.7f); Bones.Jolt(1.4f); } else AudioHub.I.Play(Sfx.Hit, 0.4f, 0.5f);
        }

        protected override void OnHalved()
        {
            // Three arms lose their shells, and what is under them burns brighter.
            foreach (int i in new[] { 1, 3, 6 })
            {
                stripped[i] = true;
                foreach (Transform s in husk[i]) { Breakup.I.Wreck(s, s.position, (s.position - CentrePos).normalized * 3f + Vector3.back * 3f, 1.4f, 1.8f, 0f, 9, 0f); s.gameObject.SetActive(false); }
                Vfx.I.Fireball(arm[i].position, 1.6f, Glow);
            }
            Effects.I.Debris(CentrePos + Vector3.back * 3f, Husk * 1.8f, 14, 1.8f);
            foreach (MeshRenderer h in hearts) h.sharedMaterial = Look.Glow(Seed, 1.8f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 1.2f);
            Juice.I.Shake(0.6f);
        }

        protected override void Pose(float dt)
        {
            if (still) return;
            Around.Fade(backlight, CurrentZ - Z);
            if (Form == 2) { PoseSown(dt); return; }
            if (State == St.Intro) want = 0.25f + 0.25f * Mathf.Sin(FightTime * 2f);
            open = Mathf.MoveTowards(open, want, dt * (want > open ? 1.6f : 2.9f));
            drive.Tick(dt);
            sing = Mathf.MoveTowards(sing, 0f, dt * 1.3f);
            float o = Tunnel.EaseInOut(open), now = FightTime;
            if (walls != null && !walls.Dead) turnTo += walls.Rate * dt;
            turn.Tick(turnTo, 0.9f, 0.6f, dt);
            beast.localRotation = Forge.Turn(turn.At * Mathf.Rad2Deg);
            body.Shift = new Vector3(0f, 0f, drive.Mix(0f, 1.1f, -1.3f));
            blaze.localScale = Vector3.one * (Mathf.Clamp01(1f - (CurrentZ - Z) / 28f) * (0.25f + 0.75f * o) * (8.5f + 0.8f * Mathf.Sin(now * 3f) + 3f * sing));
            mane.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(now * 1.4f) + 0.05f * sing * Mathf.Sin(now * 40f));
            for (int i = 0; i < Arms; i++)
            {
                whip[i] = Mathf.MoveTowards(whip[i], 0f, dt * 2.2f);
                bool cut = walls != null && !walls.Dead && o > 0.5f && walls.Down(i * Eighth + turn.At);
                float odd = i % 2 == 0 ? 0f : 1f;
                for (int k = 0; k < Links; k++)
                {
                    // Shut: up and over, each arm lapping the next. Open: out and a little toward you, a wave running down every arm.
                    float shut = k == 0 ? 66f + 5f * odd : k == 1 ? 52f - 4f * odd : 50f + 6f * odd, wide = k == 0 ? 20f : k == 1 ? 12f : 9f;
                    float idle = Mathf.Sin(now * 1.5f - i * 0.8f - k * 0.75f) * (1.4f + 3.6f * o) * (k + 1) * 0.6f;
                    float to = Mathf.Lerp(shut, wide, o) + idle + drive.Mix(0f, 24f, -9f) * (k == 0 ? 0.6f : 1f) + 34f * whip[i] * (k == 0 ? 0.4f : 1f);
                    if (cut) to = (k == 0 ? 48f : 62f) + 9f * Mathf.Sin(now * 13f + k * 1.3f + i);      // hurt, it draws the stump in and shakes
                    joint[i, k].Aim = to;
                    MeshRenderer v = vein[i * Links + k];
                    bool on = !cut && !dead[i];
                    if (v.enabled != on) v.enabled = on;
                }
            }
            for (int k = 0; k < jaws.Length; k++) jaws[k].Aim = Mathf.Lerp(8f, CoreOpen ? -44f : -14f, o) + 5f * Mathf.Sin(now * 3.1f + k * 1.6f) + 10f * sing;
            if (State == St.Dying) return;
            CoreOpen = o > 0.6f && breach.Open(Core);
        }

        protected override IEnumerator Die()
        {
            if (Form == 2) { yield return DieSown(); yield break; }
            // The note climbs, and one arm after another cannot hold it.
            want = 1f;
            float pitch = 0.5f, wait = 0f;
            int gone = 0;
            const float last = 3.4f;
            for (float t = 0f; t < last; t += Time.deltaTime)
            {
                wait -= Time.deltaTime;
                if (wait <= 0f)
                {
                    wait = Mathf.Lerp(0.24f, 0.06f, t / last);
                    pitch *= 1.06f;
                    Note(pitch, 0.7f);
                    Bones.Jolt(0.3f + 0.25f * t);
                    Effects.I.Sparkle(CentrePos + Random.insideUnitSphere * 4f + Vector3.back * 2f, t > 1.7f ? Shards.Cyan : Glow, 5, 1.4f);
                    Juice.I.Shake(0.05f + 0.05f * t);
                }
                if (gone < Arms && t > 0.5f + gone * 0.33f)
                {
                    int i = gone++ * 3 % Arms;
                    dead[i] = true;
                    Vector3 at = joint[i, 1].T.position;
                    Vfx.I.Fireball(at, 1.5f, Glow);
                    Breakup.I.Wreck(arm[i], at, (at - CentrePos).normalized * 5f + Vector3.back * 3f, 1.6f, 2f, 0f, 24, 0f);
                    arm[i].gameObject.SetActive(false);
                    Effects.I.Sparkle(at, Shards.Cyan, 14, 1.8f);
                    AudioHub.I.Play(Sfx.Boom, 0.8f, 1.1f + 0.08f * gone);
                    Juice.I.Shake(0.35f);
                }
                yield return null;
            }
            // Then everything in the canyon that is made of the same stuff.
            for (int k = 0; k < 14; k++)
            {
                float a = k * 2.4f;
                Vector3 at = Yard.At(a, 10f + 5f * Forms.Hash(k), 4f + k * 3.4f);
                Effects.I.Sparkle(at, k % 2 == 0 ? Shards.Cyan : Glow, 12, 2.4f);
                Effects.I.Debris(at, Flesh * 1.6f, 4, 1.6f);
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.6f);
            still = true;
            backlight.gameObject.SetActive(false);
            blaze.gameObject.SetActive(false);
            yield return Shatter(0.7f);
        }
    }

    /// <summary>
    /// Glassheart's eight arms, grown in solid crystal from its claws out to the ring, one cell between each two of them. The cell
    /// you are in when they come fills with needles a little later, half from each wall. A wall that takes enough shots goes, its
    /// needles with it, and grows again after a while; what stood on its line is clear until then.
    /// </summary>
    public sealed class CrystalArms : Standing
    {
        const int Count = 8;
        const float Half = 0.075f, Regrow = 4.6f, Cell = Mathf.PI / 8f, From = 7.2f;
        readonly Transform[] wall = new Transform[Count], needles = new Transform[2], motes = new Transform[2];
        readonly float[] gone = new float[Count], hp = new float[Count];
        float fill, deep;
        int hits;
        bool filled;
        public float First { get; private set; }
        public float Rate { get; private set; }

        public static CrystalArms Create(Transform parent, float fromZ, float you, float rate, float hold, float fill, int hits)
        {
            CrystalArms s = New<CrystalArms>(parent, "Crystal Arms", 1.05f, hold, true);
            s.First = you + Cell; s.Rate = rate; s.fill = s.WarnTime + fill; s.hits = hits; s.deep = fromZ;
            for (int i = 0; i < Count; i++)
            {
                s.hp[i] = hits; s.gone[i] = -1f;
                Transform t = s.wall[i] = Smith.Node(s.transform, "Arm");
                int kind = i % 3;
                // In its own frame it lies in the plane of x (out) and z (toward you), its root at the claw it grew from.
                Vector3 end = new Vector3(9.5f - From, 0f, -fromZ - 1.6f);
                Act01A.Weld(t, "glass-arm-" + kind, Skins.Of(Surface.Ice, new Color(0.34f, 0.18f, 0.64f), 2.2f, 0.22f), w =>
                {
                    // Three long crystals, each grown out of the last, with blades standing off them.
                    for (int k = 0; k < 3; k++) w.Spar(Vector3.Lerp(Vector3.zero, end, 0.31f * k), Vector3.Lerp(Vector3.zero, end, 0.31f * k + 0.4f), 0.4f + 0.05f * k, kind + 5 + k);
                    for (int k = 0; k < 9; k++) { Vector3 at = Vector3.Lerp(Vector3.zero, end, 0.08f + 0.095f * k); float e = k % 2 == 0 ? 1f : -1f; w.Spar(at, at + new Vector3(0.5f + 0.4f * Forms.Hash(k, 2), e * (0.26f + 0.12f * Forms.Hash(k, kind)), -1.4f), 0.15f, k + kind * 7); }
                    w.Spar(new Vector3(8.6f - From, 0f, -fromZ + 0.4f), new Vector3(11.8f - From, 0.1f, -fromZ - 1.4f), 0.46f, kind + 31);
                    w.Spar(new Vector3(8.4f - From, 0f, -fromZ + 1.6f), new Vector3(7f - From, 0f, -fromZ - 0.6f), 0.3f, kind + 17);
                });
                Act01A.Weld(t, "glass-husk-" + kind, Skins.Of(Surface.Rock, new Color(0.26f, 0.255f, 0.29f), 2f, 0.07f), w =>
                {
                    // Cuffs of the beast's own shell at the joints.
                    for (int k = 0; k < 3; k++) { Vector3 at = Vector3.Lerp(Vector3.zero, end, 0.02f + 0.31f * k); for (int n = 0; n < 5; n++) { float a = n * Tunnel.TwoPi / 5f + kind; w.Lump(at + new Vector3(Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.3f, 0f), new Vector3(0.26f, 0.24f, 0.5f), Quaternion.Euler(0f, 0f, a * 57f), 0.16f, 6, 4); } }
                });
                Act01A.Weld(t, "glass-light-" + kind, Look.Glow(new Color(0.6f, 0.22f, 1f), 1.7f), w => w.Spar(Vector3.Lerp(Vector3.zero, end, 0.1f) + new Vector3(-0.42f, 0f, -0.1f), Vector3.Lerp(Vector3.zero, end, 0.98f) + new Vector3(-0.42f, 0f, 0f), 0.09f, kind));
            }
            for (int e = 0; e < 2; e++)
            {
                // From the wall into the middle of the cell: side 0 grows from the one before, side 1 from the one after.
                float side = e == 0 ? -1f : 1f;
                s.needles[e] = Smith.Node(s.transform, "Needles");
                Sculpt n = new Sculpt(), glow = new Sculpt(), m = new Sculpt();
                for (int k = 0; k < 12; k++)
                {
                    float r = 5.4f + 5f * Forms.Hash(k, 3 + e), z = 1.2f - 2.4f * Forms.Hash(k, 5);
                    Vector3 root = Yard.At(side * (Cell - 0.04f), r, z), tip = Yard.At(side * (0.05f + 0.1f * Forms.Hash(k, e)), r + 0.6f * (Forms.Hash(k) - 0.5f), z * 0.3f - 0.4f);
                    n.Spar(root, tip, 0.24f, k + e * 13);
                    if (k % 2 == 0) glow.Beam(root + new Vector3(0f, 0f, -0.25f), Vector3.Lerp(root, tip, 0.8f) + new Vector3(0f, 0f, -0.17f), 0.05f);       // the light that runs up it
                }
                for (int k = 0; k < 7; k++) m.Spar(Yard.At(side * (Cell - 0.07f), 6.2f + 0.55f * k, -0.3f), Yard.At(side * (Cell - 0.17f), 6.3f + 0.55f * k, -0.3f), 0.09f, k);
                Forms.Put(s.needles[e], "Needle Crystal", n, Skins.Of(Surface.Ice, new Color(0.42f, 0.22f, 0.76f), 1.4f, 0.3f));
                Forms.Put(s.needles[e], "Needle Light", glow, Look.Glow(new Color(1f, 0.3f, 0.75f), 1.7f));
                s.motes[e] = Forms.Put(s.transform, "Motes", m, Look.Glow(new Color(1f, 0.3f, 0.5f), 1.8f));
                s.needles[e].gameObject.SetActive(false);
                s.motes[e].gameObject.SetActive(false);
            }
            s.Draw(0f);
            return s;
        }

        float Turned(float at) => Rate * Mathf.Max(0f, at - WarnTime);
        float Line(int i, float at) => First + i * Mathf.PI / 4f + Turned(at);
        bool Stands(int i, float at) => gone[i] < 0f || at > gone[i] + Regrow;
        /// <summary>The wall each half of the filling cell grows from.</summary>
        static int WallOf(int e) => e == 0 ? Count - 1 : 0;

        /// <summary>Is the arm on this line broken off now?</summary>
        public bool Down(float angle)
        {
            for (int i = 0; i < Count; i++) if (gone[i] >= 0f && Age < gone[i] + Regrow - 0.9f && Mathf.Abs(Tunnel.Delta(Line(i, Age), angle)) < 0.35f) return true;
            return false;
        }

        /// <summary>The line of the broken wall nearest this angle, until it starts to grow back; NaN while they all stand.</summary>
        public float Broken(float from)
        {
            float best = float.NaN, d = 99f;
            for (int i = 0; i < Count; i++) if (gone[i] >= 0f && Age < gone[i] + Regrow - 1.1f && Age < LiveTo) { float a = Tunnel.Wrap(Line(i, Age)), k = Mathf.Abs(Tunnel.Delta(a, from)); if (k < d) { d = k; best = a; } }
            return best;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float d = p.magnitude;
            if (d < 0.3f) return false;
            float a = Mathf.Atan2(p.y, p.x), w = hull / Mathf.Max(0.3f, d);
            for (int i = 0; i < Count; i++) if (Stands(i, at) && Mathf.Abs(Tunnel.Delta(Line(i, at), a)) < Half + w) return true;
            if (at < fill || d < 0.6f) return false;
            float off = Tunnel.Delta(First - Cell + Turned(at), a);
            for (int e = 0; e < 2; e++) { float side = e == 0 ? -1f : 1f; if (Stands(WallOf(e), at) && off * side > -w && off * side < Cell) return true; }
            return false;
        }

        public override bool Threatens(float angle, float within) => Age > WarnTime - 0.5f && base.Threatens(angle, Mathf.Min(within, 0.6f));

        /// <summary>By the nearer wall, close enough to shoot it and clear of touching it.</summary>
        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - 0.6f || Age > LiveTo - 0.8f || !float.IsNaN(Broken(angle))) return float.NaN;
            float best = float.NaN, d = 99f;
            for (int i = 0; i < Count; i++) { float off = Tunnel.Delta(Line(i, Age), angle); if (Mathf.Abs(off) < d) { d = Mathf.Abs(off); best = Tunnel.Wrap(Line(i, Age) + (off < 0f ? -1f : 1f) * 0.29f); } }
            return best;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Live || prevZ > 2.5f) return false;       // from close beside it, at the wall in front of you
            for (int i = 0; i < Count; i++)
            {
                if (!Stands(i, Age) || Mathf.Abs(Tunnel.Delta(Line(i, Age), angle)) > 0.34f) continue;
                Vector3 at = Tunnel.Point(Line(i, Age), 1.5f);
                Effects.I.Sparks(at, Shards.Cyan, 3);
                hp[i] -= damage;
                if (hp[i] > 0f) { AudioHub.I.Play(Sfx.Ping, 0.3f, 1.2f); return true; }
                gone[i] = Age; hp[i] = hits;
                Breakup.I.Wreck(wall[i], at, Vector3.back * 2f, 1.5f, 1.4f, 0f, 16, 0f);
                Effects.I.Sparkle(at, Shards.Cyan, 12, 1.5f);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 1.6f);
                Juice.I.Shake(0.25f);
                game.AddScore(250, at);
                return true;
            }
            return false;
        }

        protected override void Draw(float dt)
        {
            for (int i = 0; i < Count; i++)
            {
                float g = Age < WarnTime ? Mathf.Pow(Warned01, 2.4f) : 1f - Left01, back = gone[i] < 0f ? 1f : Mathf.Clamp01((Age - gone[i] - Regrow + 0.9f) / 0.9f);
                if (gone[i] >= 0f && Age > gone[i] + Regrow) gone[i] = -1f;
                g *= back * back;
                if (wall[i].gameObject.activeSelf != g > 0.01f) wall[i].gameObject.SetActive(g > 0.01f);
                float thick = Mathf.Lerp(0.4f, 1f, g), line = Line(i, Age);
                wall[i].localPosition = Yard.At(line, From, deep);
                wall[i].localRotation = Forge.Turn(line * Mathf.Rad2Deg);
                wall[i].localScale = new Vector3(g, thick, g);
            }
            float mid = (First - Cell + Turned(Age)) * Mathf.Rad2Deg, k = Mathf.Clamp01((Age - fill + 0.3f) / 0.3f) * (1f - Left01);
            for (int e = 0; e < 2; e++)
            {
                bool has = Stands(WallOf(e), Age), warn = has && Age > fill - 1.5f && Age < fill && Mathf.Repeat(Age * 7f, 1f) < 0.6f, on = has && k > 0f;
                if (motes[e].gameObject.activeSelf != warn) motes[e].gameObject.SetActive(warn);
                if (needles[e].gameObject.activeSelf != on) needles[e].gameObject.SetActive(on);
                motes[e].localRotation = needles[e].localRotation = Forge.Turn(mid);
                needles[e].localScale = new Vector3(1f, 1f, Mathf.Max(0.05f, k)) * Mathf.Lerp(0.86f, 1f, k);
            }
            if (filled || Age < fill) return;
            filled = true;
            AudioHub.I.Play(Sfx.Boom, 0.7f, 1.4f);
            Juice.I.Shake(0.3f);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 0.9f, 1.5f); Juice.I.Shake(0.3f); }
        protected override void OnDestroy() { foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>(true)) if (f.name.StartsWith("Needle") || f.name == "Motes") Destroy(f.sharedMesh); }
    }

    // ================================================================ 19

    /// <summary>
    /// THE HOLDOUT. A heavy assault mech braced on the deck of its own dead ship, a blank armoured head sunk between its shoulders,
    /// a reactor behind shutters in its chest and a piston hammer on each arm. Nobody told it the war was over. It beats the deck in
    /// strict time and each blow sends a ring of broken plate out through yours: only a roll on the beat passes. While both hammers
    /// are up the shutters stand open. Between times it throws a hammer at you on its chain.
    /// </summary>
    public sealed class Holdout : KitBoss
    {
        static readonly Color Steel = new Color(0.5f, 0.51f, 0.57f), Worn = new Color(0.62f, 0.44f, 0.3f), Bone = new Color(1.05f, 1.02f, 0.96f), Dark = new Color(0.3f, 0.3f, 0.34f), Reactor = new Color(1f, 0.36f, 0.1f);
        /// <summary>One blow to the next: long enough for the roll to come back.</summary>
        const float Beat = 3.25f, Big = 1.6f, Deck = -5.9f, Ankle = 0.95f, Thigh = 2.3f, Shin = 2.35f, Upper = 2.5f, Fore = 2.35f;

        readonly Skeleton.Limb[] legs = new Skeleton.Limb[2], arms = new Skeleton.Limb[2];
        readonly Skeleton.Hinge[] pads = new Skeleton.Hinge[2], slats = new Skeleton.Hinge[6];
        readonly Transform[] ram = new Transform[2], feet = new Transform[2];
        readonly float[] lift = new float[2], want = new float[2], quick = { 4f, 4f }, aim = new float[2], drive = new float[2];
        readonly bool[] away = new bool[2];
        readonly Vector3[] stand = new Vector3[2];
        readonly List<MeshRenderer> lights = new List<MeshRenderer>();
        Skeleton.Float slab, hips, chest, head;
        Transform root, pack, backlight;
        Timed face;
        float slump, burn;
        int beats;

        protected override float Grade => 0.45f;
        protected override float Uptime => 0.47f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body: built facing +z, then turned to face you

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Kitbash.Job Of(string part, Color c) => Kitbash.Of(part).Paint(Livery.Grey, c, 0f);
        void Glint(Transform on, string name, Sculpt s) => lights.Add(Forms.Put(on, name, s, Look.Glow(Reactor, 1.6f)).GetComponent<MeshRenderer>());

        void Push(Transform a, Vector3 from, Transform b, Vector3 to, float thick)
        {
            Transform barrel = Smith.Node(a, "Ram", from), rod = Smith.Node(b, "Ram End", to);
            float l = (rod.position - barrel.position).magnitude / Big;
            string key = $"holdout ram {thick} {l:F2}";
            MeshKit.Child(barrel, "Tube", Foundry.Lathe(key, 9, new Vector2(-0.14f, 0f), new Vector2(-0.14f, thick * 1.4f), new Vector2(0.14f, thick * 1.4f), new Vector2(0.14f, thick), new Vector2(l * 0.6f, thick), new Vector2(l * 0.6f, thick * 1.2f), new Vector2(l * 0.66f, thick * 1.2f), new Vector2(l * 0.66f, 0f)), Yard.Armour(new Color(0.13f, 0.13f, 0.155f), 0.8f), Vector3.zero, Vector3.zero);
            MeshKit.Child(rod, "Rod", Foundry.Lathe(key + " rod", 9, new Vector2(-0.12f, 0f), new Vector2(-0.12f, thick * 1.2f), new Vector2(0.12f, thick * 1.2f), new Vector2(0.12f, thick * 0.55f), new Vector2(l * 0.8f, thick * 0.55f), new Vector2(l * 0.8f, 0f)), Look.Lit(new Color(0.62f, 0.64f, 0.7f), 0.35f), Vector3.zero, Vector3.zero);
            Bones.Push(barrel, rod);
        }

        protected override void Build()
        {
            Body.Radius = R * 0.8f;
            backlight = Around.Backlight(Hull, new Color(0.62f, 0.66f, 0.95f), 0.55f, R * 5f);
            Rim.Light(Hull, new Color(0.62f, 0.75f, 1f), V(-11f, 11f, 7f), 3.4f);
            Rim.Light(Hull, new Color(1f, 0.66f, 0.4f), V(12f, 3f, 6f), 2.8f);
            root = Smith.Node(Hull, "Mech", V(0f, 0.7f, 0.8f));
            root.localRotation = Quaternion.Euler(0f, 180f, 0f);
            root.localScale = Vector3.one * Big;
            Transform deck = Smith.Node(root, "Deck");
            BuildDeck(deck);
            slab = Bones.Hang(deck, 0.5f, 0.45f); slab.Breath = 0.24f; slab.Roll = 0.8f;

            Transform h = Smith.Node(deck, "Hips", V(0f, -1.9f, 0f));
            Of("SpaceExcalibur_Body_03", Steel).Fill(2.5f, 1.35f, 2.2f).Put(h);
            Of("StriderOx_Support", Dark).Fill(3.3f, 0.75f, 1.3f).Put(h, V(0f, -0.35f, 0f));
            for (int k = -1; k <= 1; k += 2)
            {
                Of("Cylinderical_Joint", Dark).Fill(1.3f, 1.3f, 1.4f).Put(h, V(k * 1.45f, -0.35f, 0f), V(0f, 0f, 90f));
                Of("SpaceExcalibur_Armor_02", Worn).Fill(0.4f, 1.5f, 1.7f).Mirror(k < 0).Put(h, V(k * 0.75f, -0.75f, 1.15f), V(0f, k * 78f, 0f));
            }
            Of("VoidWhale_Parts_Buffer", Bone).Fill(1.1f, 1.5f, 1.4f).Put(h, V(0f, -0.35f, 0.9f), V(28f, 0f, 0f));
            Kitbash.Join(h);
            hips = Bones.Hang(h, 1.3f, 0.5f); hips.Breath = 0.08f; hips.Roll = 0.8f;
            for (int i = 0; i < 2; i++) Leg(i, h, i == 0 ? -1f : 1f);

            Transform waist = Smith.Node(h, "Waist", V(0f, 0.6f, 0f));
            for (int k = 0; k < 3; k++) Of("VoidWhale_Parts_TurretLink", k == 1 ? Worn : Dark).Fill(2.3f + 0.25f * k, 0.42f, 2f).Put(waist, V(0f, 0.15f + 0.36f * k, 0f), V(0f, k * 30f, 0f));
            Kitbash.Join(waist);
            Transform c = Smith.Node(waist, "Chest", V(0f, 1.05f, 0f));
            BuildChest(c);
            chest = Bones.Hang(c, 1.4f, 0.42f); chest.Breath = 0.07f; chest.Roll = 1f;
            for (int i = 0; i < 2; i++) Arm(i, c, i == 0 ? -1f : 1f);
            for (int k = -1; k <= 1; k += 2) { Push(h, V(k * 0.95f, 0.3f, 0.85f), c, V(k * 1.5f, 0.5f, 1.05f), 0.17f); Push(h, V(k * 0.9f, 0.3f, -0.9f), c, V(k * 1.4f, 0.6f, -1.2f), 0.2f); }
            Guard(face = new Timed(1.9f), Core);
        }

        /// <summary>What it stands on: a slab of warship, broken off all round, its plates dished where the hammers fall.</summary>
        void BuildDeck(Transform t)
        {
            Of("VoidWhale_Main_Body", Steel * 0.75f).Fill(13.4f, 2.6f, 7.4f).Put(t, V(0f, Deck - 1.35f, 0f));
            for (int k = -1; k <= 1; k += 2)
            {
                Of("VoidWhale_Main_Corner", Worn * 0.8f).Fill(3f, 1.7f, 4f).Mirror(k < 0).Put(t, V(k * 6.6f, Deck - 1.5f, -0.6f), V(0f, k * 74f, k * 6f));
                Of("Hangars_Beam", Dark).Tall(4.4f).Put(t, V(k * 5.3f, Deck - 2.6f, 2.2f), V(18f, 0f, k * 58f));
                Of("Bridge_Truss", Dark).Tall(5f).Put(t, V(k * 2.6f, Deck - 3.4f, -0.6f), V(-14f, 20f, k * 24f));
                Of("Cylinderical_CoreWide", Dark * 0.8f).Fill(2.9f, 2.9f, 0.3f).Put(t, V(k * 3.9f, Deck + 0.03f, 2.3f), V(90f, 0f, 0f));       // the anvils it has beaten out of it
            }
            Of("VoidWhale_Parts_Pipe", Worn).Tall(3f).Put(t, V(-1.1f, Deck - 3.2f, 2.9f), V(8f, 0f, 12f));
            var torn = new Sculpt();
            for (int k = 0; k < 15; k++) torn.Thorn(V((k - 7f) * 0.88f, Deck - 1.1f - 1.1f * Forms.Hash(k), 3.5f), V(0.5f * (Forms.Hash(k, 3) - 0.5f), -0.5f - 0.9f * Forms.Hash(k, 1), 0.7f), V(0f, -0.3f, 0.2f), 0.2f);
            Kitbash.Join(t);
            Forms.Put(t, "Torn Plate", torn, Yard.Armour(Yard.Dark * 1.3f, 0.8f));
        }

        void Leg(int i, Transform on, float s)
        {
            Transform top = Smith.Node(on, "Thigh", V(s * 1.55f, -0.4f, 0f)), low = Smith.Node(top, "Shin", V(0f, 0f, Thigh)), foot = feet[i] = Smith.Node(low, "Foot", V(0f, 0f, Shin));
            Of("StriderOx_Engine", Steel).Fill(1.25f, 1.55f, Thigh + 0.7f).Put(top, V(0f, 0f, Thigh * 0.5f));
            Of("SpaceExcalibur_Armor_01", Bone).Fill(0.36f, 1.2f, Thigh).Mirror(s < 0f).Put(top, V(s * 0.68f, 0.1f, Thigh * 0.55f), V(0f, 0f, s * 6f));
            Of("Cylinderical_Joint", Dark).Fill(1.25f, 1.3f, 1.25f).Put(top, V(0f, 0f, Thigh), V(0f, 0f, 90f));
            Kitbash.Join(top, low);
            Of("StriderOx_Thruster", Steel).Fill(1.45f, 1.7f, Shin + 0.5f).Put(low, V(0f, 0.05f, Shin * 0.55f), V(0f, 180f, 0f));
            Of("VoidWhale_Parts_Cover", Worn).Fill(1.35f, 1.25f, 0.5f).Put(low, V(0f, 0.75f, 0.15f), V(-78f, 0f, 0f));       // the knee
            for (int e = -1; e <= 1; e += 2) Of("StriderOx_Cover", Bone).Fill(0.35f, 0.4f, 1.5f).Put(low, V(e * 0.62f, 0.45f, Shin * 0.55f));
            Kitbash.Join(low, foot);
            // The foot stands level whatever the shin does; Pose sees to it.
            Of("Cylinderical_Joint", Dark).Fill(1.1f, 1.2f, 1.1f).Put(foot, V(0f, 0.05f, 0f), V(0f, 0f, 90f));
            Of("VoidWhale_Main_Corner", Steel).Fill(2.1f, 0.95f, 2.3f).Put(foot, V(0f, -0.45f, 0.4f));
            for (int e = -1; e <= 1; e++) Of("StriderOx_Cover", Dark).Fill(0.5f, 0.42f, 1.1f).Put(foot, V(e * 0.66f, -0.72f, 1.7f), V(8f, e * 12f, 0f));       // toes, dug in
            Of("VoidWhale_Parts_Fin", Worn).Fill(0.4f, 0.9f, 1.6f).Put(foot, V(0f, -0.35f, -1.25f), V(-30f, 180f, 0f));
            Kitbash.Join(foot);
            legs[i] = Bones.Arm(top, low, foot, 3f, 0.7f);
            legs[i].Elbow = V(s * 0.35f, 0.15f, 1f);
            stand[i] = V(s * 2.75f, Deck + Ankle, i == 0 ? 0.55f : -0.35f);
            Push(on, V(s * 1.1f, 0.25f, 0.95f), top, V(0f, 0.72f, Thigh * 0.62f), 0.17f);
        }

        void BuildChest(Transform t)
        {
            Of("VoidWhale_Main_End", Steel).Fill(5f, 3.1f, 3.1f).Put(t, V(0f, 1.6f, 0f));
            Of("VoidWhale_Parts_Bridge", Worn).Fill(4.3f, 1.15f, 2.5f).Put(t, V(0f, 3.05f, -0.35f));
            Of("GalacticLeopard_Parts_Fender", Bone).Fill(1.5f, 1.5f, 2.6f).Put(t, V(-1.75f, 2.75f, 0.75f), V(24f, 8f, 14f));
            Of("GalacticLeopard_Parts_Fender", Bone).Fill(1.5f, 1.5f, 2.6f).Mirror().Put(t, V(1.75f, 2.75f, 0.75f), V(24f, -8f, -14f));
            for (int k = -1; k <= 1; k += 2)
            {
                Of("HyperFalcon_Tracks", Dark).Fill(0.8f, 1.9f, 2.4f).Mirror(k < 0).Put(t, V(k * 2.35f, 0.75f, 0.1f), V(0f, 0f, k * -10f));
                Of("Cylinderical_Joint", Dark).Fill(1.6f, 1.6f, 1.6f).Put(t, V(k * 2.95f, 2.2f, 0f), V(0f, 0f, 90f));
                Of("SpaceExcalibur_Armor_01", Steel * 1.15f).Fill(0.5f, 1.4f, 2.2f).Mirror(k < 0).Put(t, V(k * 1.35f, 0.15f, 1.35f), V(0f, k * 62f, 0f));
            }
            // The well of the reactor: a collar, a hood over it and a sill.
            Of("StarSparrow_Thruster", Dark).Fill(2.9f, 2.9f, 0.9f).Put(t, V(0f, 1.45f, 1.45f));
            Of("VoidWhale_Parts_Cover", Worn).Fill(2.7f, 0.55f, 0.7f).Put(t, V(0f, 2.95f, 1.6f), V(20f, 0f, 0f));
            Of("VoidWhale_Parts_Cover", Dark).Fill(2.5f, 0.45f, 0.6f).Put(t, V(0f, 0f, 1.6f), V(-20f, 0f, 0f));
            Kitbash.Join(t);
            var marks = new Sculpt();
            for (int k = 0; k < 2; k++) marks.Box(V(1.95f, 3.35f - 0.16f * k, 1.35f + 0.22f * k), V(0.8f, 0.05f, 0.12f), Quaternion.Euler(24f, -8f, -14f));
            Forms.Put(t, "Unit Bars", marks, Look.Lit(new Color(0.75f, 0.74f, 0.7f), 0.12f));
            var slit = new Sculpt();
            for (int k = -1; k <= 1; k += 2) for (int n = 0; n < 3; n++) slit.Box(V(k * (2.05f + 0.16f * n), 1.05f + 0.3f * n, 1.42f - 0.05f * n), V(0.42f, 0.08f, 0.1f), Quaternion.Euler(0f, 0f, k * 24f));
            Glint(t, "Vents", slit);

            pack = Smith.Node(t, "Magazine", V(0f, 2.4f, -1.7f));
            Of("VoidWhale_Parts_Engine", Steel * 0.8f).Fill(3f, 2.8f, 2.4f).Put(pack, V(0f, 0.2f, 0f), V(0f, 180f, 0f));
            for (int k = -1; k <= 1; k += 2)
            {
                Of("CraizanStar_MissileLauncher", Worn).Fill(1.7f, 0.9f, 1.9f).Put(pack, V(k * 1.75f, 1.35f, 0.2f), V(-14f, k * 6f, 0f));
                Of("VoidWhale_Parts_Pipe", Dark).Tall(2.6f).Put(pack, V(k * 0.7f, 1.9f, -0.5f), V(-16f, 0f, k * -6f));
            }
            Of("Bridge_Antenna", Dark).Tall(3f).Put(pack, V(1.5f, 2.6f, -0.3f), V(-8f, 0f, -7f));
            Kitbash.Join(pack);

            // The shutters: six slats across the well, each on its own pin.
            for (int k = 0; k < slats.Length; k++)
            {
                float y = 0.62f + 0.333f * k, w = Mathf.Sqrt(Mathf.Max(0.1f, 1.18f * 1.18f - (y - 1.45f) * (y - 1.45f))) * 2f;
                Transform s = Smith.Node(t, "Shutter", V(0f, y, 1.98f));
                MeshKit.Child(s, "Slat", Foundry.Hull($"holdout slat {w:F2}", new Foundry.Rib(-0.07f, w, 0.37f, 0.03f), new Foundry.Rib(0.03f, w, 0.35f, 0.03f), new Foundry.Rib(0.1f, w * 0.92f, 0.14f, 0.03f)), Yard.Armour(new Color(0.34f, 0.335f, 0.33f), 0.9f), Vector3.zero, Vector3.zero);
                slats[k] = Bones.Bend(s, Vector3.right, -92f, 8f, 5f, 0.4f);
            }
            Transform well = Smith.Node(t, "Reactor", V(0f, 1.45f, 1.5f));
            Transform heart = NewNode("Reactor");
            heart.localScale = Vector3.one * Big;
            Lamp(heart, Foundry.Lathe("holdout eye", 14, new Vector2(-0.1f, 0.62f), new Vector2(0.12f, 0.58f), new Vector2(0.34f, 0.32f), new Vector2(0.38f, 0f)), Vector3.zero);
            for (int k = 0; k < 8; k++) Lamp(heart, MeshKit.Box(V(0.13f, 0.36f, 0.14f)), Quaternion.Euler(0f, 0f, k * 45f) * V(0f, 0.92f, 0.05f)).localRotation = Quaternion.Euler(0f, 0f, k * 45f);
            var grate = new Sculpt();
            for (int k = 0; k < 4; k++) grate.Tube(new[] { Quaternion.Euler(0f, 0f, k * 90f + 45f) * V(1.12f, 0f, 0f), Quaternion.Euler(0f, 0f, k * 90f + 45f) * V(0.7f, 0f, 0.28f), Quaternion.Euler(0f, 0f, k * 90f + 45f) * V(0.3f, 0f, 0.42f) }, new[] { 0.09f, 0.08f, 0.06f }, 5);
            Forms.Put(heart, "Grate", grate, Yard.Armour(Yard.Dark * 1.4f, 0.8f));
            Core = new Part { Name = "Reactor", T = heart, Hp = 100, Max = 100, Color = Reactor, Size = 2.4f };
            Ride(Core, well);

            // The head: a blank wedge of plate, low between the shoulders. Nothing on it looks at you.
            Transform h = Smith.Node(t, "Head", V(0f, 3.5f, 0.55f));
            MeshKit.Child(h, "Skull", Foundry.Hull("holdout skull", new Foundry.Rib(-0.75f, 1.05f, 0.8f, 0.2f, 0.05f), new Foundry.Rib(-0.1f, 1.45f, 1.12f, 0.28f, 0.1f), new Foundry.Rib(0.55f, 1.3f, 1f, 0.3f, 0.02f), new Foundry.Rib(0.95f, 0.8f, 0.62f, 0.22f, -0.1f)), Yard.Armour(new Color(0.36f, 0.355f, 0.35f), 1f), Vector3.zero, Vector3.zero);
            Of("SpaceExcalibur_Something", Worn).Fill(0.42f, 0.42f, 1.7f).Put(h, V(0f, 0.7f, 0.05f), V(8f, 0f, 0f));
            for (int k = -1; k <= 1; k += 2) { Of("SpaceExcalibur_Hatch", Dark).Fill(0.6f, 0.2f, 0.6f).Put(h, V(k * 0.74f, 0.1f, -0.05f), V(0f, 0f, k * -90f)); Of("StriderOx_Cover", Steel).Fill(0.24f, 0.5f, 1.1f).Put(h, V(k * 0.5f, -0.35f, 0.55f), V(12f, k * -14f, 0f)); }
            Of("VoidWhale_Parts_TurretLink", Dark).Fill(1.15f, 0.5f, 1.15f).Put(h, V(0f, -0.55f, -0.1f));
            Kitbash.Join(h);
            head = Bones.Hang(h, 1.8f, 0.4f); head.Breath = 0.03f; head.Roll = 2.2f;
        }

        void Arm(int i, Transform on, float s)
        {
            Transform top = Smith.Node(on, "Upper Arm", V(s * 3.35f, 2.2f, 0f)), low = Smith.Node(top, "Forearm", V(0f, 0f, Upper)), hand = Smith.Node(low, "Hammer", V(0f, 0f, Fore));
            Of("StriderOx_Engine", Dark * 1.3f).Fill(1.05f, 1.2f, Upper).Put(top, V(0f, 0f, Upper * 0.52f));
            Of("SpaceExcalibur_Armor_02", Bone).Fill(0.34f, 1f, Upper * 0.7f).Mirror(s < 0f).Put(top, V(s * 0.6f, 0f, Upper * 0.55f));
            Of("Cylinderical_Joint", Dark).Fill(1.2f, 1.35f, 1.2f).Put(top, V(0f, 0f, Upper), V(0f, 0f, 90f));
            Kitbash.Join(top, low);
            Of("StriderOx_Thruster", Steel).Fill(1.4f, 1.55f, Fore).Put(low, V(0f, 0f, Fore * 0.5f), V(0f, 180f, 0f));
            Of("VoidWhale_Parts_Cylinder", Worn).Fill(1.5f, 0.5f, 1.5f).Put(low, V(0f, 0f, Fore * 0.86f), V(90f, 0f, 0f));
            Kitbash.Join(low, hand);
            // The pistons slide in the forearm; the head is on the end of them.
            ram[i] = Smith.Node(hand, "Piston");
            HammerHead(ram[i], lights);
            arms[i] = Bones.Arm(top, low, hand, 3f, 0.55f);
            Transform pad = Smith.Node(on, "Pauldron", V(s * 2.7f, 3f, 0f));
            Of("VoidWhale_Main_Corner", Worn).Fill(2.7f, 1.6f, 2.5f).Put(pad, V(s * 1.05f, 0.25f, 0f), V(0f, s * 90f, 0f));
            Of("SpaceSphinx_ShieldPlate", Bone).Fill(2.3f, 0.45f, 1.4f).Put(pad, V(s * 1.75f, 0.3f, 0f), V(0f, s * 90f, s * -30f));
            Kitbash.Join(pad);
            pads[i] = Bones.Bend(pad, Vector3.forward, -32f, 40f, 2f, 0.4f);
            Push(on, V(s * 2.5f, 1f, -0.4f), top, V(0f, -0.5f, Upper * 0.55f), 0.16f);
        }

        /// <summary>A hammer head, striking face at +z: a block of forged steel in bands, on three pistons. What it throws is the same thing.</summary>
        public static void HammerHead(Transform on, List<MeshRenderer> glow)
        {
            MeshKit.Child(on, "Head", Foundry.Hull("holdout hammer", new Foundry.Rib(0.15f, 1.5f, 1.5f, 0.4f), new Foundry.Rib(0.35f, 2.3f, 2.3f, 0.6f), new Foundry.Rib(0.95f, 2.4f, 2.4f, 0.62f), new Foundry.Rib(1.02f, 2.05f, 2.05f, 0.55f), new Foundry.Rib(1.3f, 2.05f, 2.05f, 0.55f), new Foundry.Rib(1.37f, 2.55f, 2.55f, 0.66f), new Foundry.Rib(2.05f, 2.55f, 2.55f, 0.66f), new Foundry.Rib(2.25f, 2.2f, 2.2f, 0.6f)), Yard.Armour(new Color(0.24f, 0.24f, 0.27f), 1.1f), Vector3.zero, Vector3.zero);
            var band = new Sculpt(); var hot = new Sculpt(); var rods = new Sculpt();
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, k * 90f);
                band.Box(q * V(0f, 1.24f, 1.7f), q * V(0.9f, 0.14f, 0.5f)).Box(q * V(0f, 1.17f, 0.65f), q * V(1f, 0.14f, 0.34f));
                hot.Box(q * V(0f, 1.045f, 1.16f), q * V(1.2f, 0.07f, 0.16f));
                rods.Rod(q * V(0.42f, 0.42f, -2f), q * V(0.42f, 0.42f, 0.3f), 0.17f, 8);
            }
            Forms.Put(on, "Bands", band, Yard.Armour(new Color(0.3f, 0.2f, 0.13f), 0.9f));
            Forms.Put(on, "Pistons", rods, Look.Lit(new Color(0.6f, 0.62f, 0.68f), 0.35f));
            MeshRenderer lit = Forms.Put(on, "Charge", hot, Look.Glow(Reactor, 1.7f)).GetComponent<MeshRenderer>();
            glow?.Add(lit);
        }

        // ---------------------------------------------------------------- the fight

        Vector3 Face(int i) => ram[i].TransformPoint(V(0f, 0f, 2.2f));

        void Land(int i, float power)
        {
            Vector3 at = Face(i);
            drive[i] = 1f;
            slab.Kick(V(0f, -5f * power, 0f), V(i == 0 ? 12f : -12f, 0f, (i == 0 ? 20f : -20f) * power));
            chest.Kick(V(0f, -3f * power, 0f), V(40f * power, 0f, 0f));
            Effects.I.Debris(at, Steel * 0.8f, 7, 1.4f);
            Vfx.I.Wake(at, Reactor, 4.5f);
            Effects.I.Sparks(at, Yard.Gold, 6);
            AudioHub.I.Play(Sfx.BigBoom, 0.75f * power, 0.55f);
            Juice.I.Shake(0.5f * power);
        }

        /// <summary>Both up, the shutters open between them, and down together on the beat.</summary>
        IEnumerator Strike()
        {
            beats++;
            want[0] = want[1] = 1f; quick[0] = quick[1] = 3f;
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.5f);
            yield return Wait(0.3f);
            face.Show(1.75f);
            for (int k = 0; k < 3; k++) { yield return Wait(0.5f); AudioHub.I.Play(Sfx.Ping, 0.55f, k == 2 ? 0.9f : 0.6f); }     // the count
            // The last of the draw, then down.
            want[0] = want[1] = 1.18f;
            yield return Wait(0.14f);
            want[0] = want[1] = 0f; quick[0] = quick[1] = 13f;
            yield return Wait(0.17f);
            Land(0, 1f); Land(1, 1f);
            G.AddHazard(BeatRing.Create(G.HazardRoot, Z - 1f, 0.78f));
        }

        /// <summary>One hammer drawn back across the body and thrown at you, on its chain. It comes back the same way.</summary>
        IEnumerator Throw(int i, float angle)
        {
            aim[i] = 1f; want[i] = 0f; quick[i] = 5f;
            AudioHub.I.Play(Sfx.Flick, 0.6f, 0.7f);
            HammerThrow h = HammerThrow.Create(G.HazardRoot, angle, () => ram[i] != null ? ram[i].position : CentrePos, () => ram[i] != null ? ram[i].rotation : Quaternion.identity, Big, 1f, 0.32f);
            G.AddHazard(h);
            yield return Wait(1f - HammerThrow.Flight);
            aim[i] = -1f;
            away[i] = true;
            chest.Kick(V(0f, 0f, 4f), V(30f, i == 0 ? 60f : -60f, 0f));
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.6f);
            yield return Until(h);
            away[i] = false;
            drive[i] = -0.6f;
            chest.Kick(V(0f, 0f, -3f), V(-24f, 0f, 0f));
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f);
            aim[i] = 0f;
        }

        protected override IEnumerator Round()
        {
            for (int n = 0; n < 3; n++)
            {
                float from = FightTime;
                yield return Strike();
                if (Halved)
                {
                    // No rest after the ring: one hammer comes for where you landed.
                    yield return Wait(0.62f + 0.3f);
                    StartCoroutine(Throw(n % 2, G.Player.Angle));
                }
                while (FightTime - from < Beat + (Halved ? 0.35f : 0f)) yield return null;
            }
            yield return Wait(0.2f);
            for (int n = 0; n < (Halved ? 4 : 3); n++)
            {
                StartCoroutine(Throw(n % 2, G.Player.Angle + (n % 2 == 0 ? 0f : 0.14f)));
                yield return Wait(Halved ? 0.95f : 1.05f);
            }
            face.Show(1.4f);
            yield return Wait(1.3f);
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.5f, 0.45f);

        protected override void OnHalved()
        {
            // The magazine on its back blows; it stands lower after that, and its head hangs.
            Vector3 at = pack.position;
            Vfx.I.Fireball(at, 2.8f, Reactor);
            Breakup.I.Wreck(pack, at, V(0f, 5f, 0f), 1.5f, 2f, 0.5f, 26);
            pack.gameObject.SetActive(false);
            foreach (MeshRenderer e in lights) e.sharedMaterial = Look.Glow(new Color(1f, 0.16f, 0.06f), 2.1f);
            Bones.Jolt(2.4f);
            slats[4].Limp = true; slats[4].Droop = -60f;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.8f);
            Juice.I.Shake(0.7f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (State != St.Dying) CoreOpen = face.Open(Core);
            float raise = Mathf.Clamp01((lift[0] + lift[1]) * 0.5f), hurt = Halved ? 1f : 0f, t = FightTime;
            hips.Shift = V(0.1f * Mathf.Sin(t * 1.1f), 0.3f * raise - 0.45f * (1f - raise) - 0.25f * hurt - 1.75f * slump, 0.1f - 0.5f * slump);
            hips.Lean = V(-4f * raise + 6f * (1f - raise) + 10f * slump, 0f, 3f * hurt);
            float twist = 0f;
            for (int i = 0; i < 2; i++) twist += (i == 0 ? 1f : -1f) * aim[i];
            chest.Lean = V(-9f * raise + 11f * (1f - raise) * Mathf.Clamp01(beats) + 26f * slump, 24f * twist, -3f * hurt + (lift[1] - lift[0]) * 5f);
            head.Lean = V(-chest.Lean.x * 0.5f + 16f * hurt + 30f * slump, Mathf.Clamp(-14f * Mathf.Cos(G.Player.Angle), -14f, 14f) - 18f * twist, 5f * hurt);
            for (int k = 0; k < slats.Length; k++) slats[k].Aim = State == St.Dying || CoreOpen ? -86f + 5f * Mathf.Sin(t * 21f + k) : 0f;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                lift[i] = Mathf.MoveTowards(lift[i], want[i], dt * quick[i]);
                float u = lift[i];
                // Down on the anvils, up over the shoulders, back beside the hip to throw, or flung out straight at you.
                Vector3 down = V(s * 3.9f, Deck + 2.75f, 2.1f), up = V(s * 4.7f, 4.4f, -0.4f), to = Vector3.LerpUnclamped(down, up, u) + V(s * 1.1f, 0f, 1.8f) * Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
                Vector3 back = V(s * 4.9f, 1.7f, -1.9f), flung = V(s * 2.9f, 1.7f, 4.6f);
                if (aim[i] > 0f) to = back; else if (aim[i] < 0f) to = flung;
                to += V(0.1f * Mathf.Sin(t * 1.3f + i), 0.12f * Mathf.Sin(t * 1.7f + i * 2f), 0f);
                arms[i].Reach = chest.T.InverseTransformPoint(slab.T.TransformPoint(to));
                arms[i].Elbow = aim[i] < 0f ? V(s, 0.4f, 0f) : V(s, Mathf.Lerp(0.9f, -0.25f, u), -0.5f);
                drive[i] = Mathf.MoveTowards(drive[i], 0f, dt * 2.6f);
                ram[i].localPosition = V(0f, 0f, 0.15f + 0.75f * drive[i] - 0.35f * Mathf.Clamp01(u));
                if (ram[i].gameObject.activeSelf == away[i]) ram[i].gameObject.SetActive(!away[i]);
                pads[i].Aim = s * Mathf.Lerp(-10f, 30f, Mathf.Clamp01(u));
                legs[i].Reach = hips.T.InverseTransformPoint(slab.T.TransformPoint(stand[i]));
                feet[i].rotation = slab.T.rotation * Quaternion.Euler(0f, s * 14f, 0f);
                legs[i].Wrist = (Quaternion.Inverse(feet[i].parent.rotation) * feet[i].rotation).eulerAngles;
            }
            if (Halved && State != St.Done && (burn -= dt) <= 0f) { burn = 0.09f; Vfx.I.Burn(chest.T.TransformPoint(V(Random.Range(-1f, 1f), 3.1f, -1.6f)), 1.9f, Random.Range(0.2f, 0.9f)); }
        }

        protected override IEnumerator Die()
        {
            face.Hide();
            aim[0] = aim[1] = 0f; away[0] = away[1] = false;
            Vector3 at = Core.T.position;
            Vfx.I.Fireball(at, 3f, Reactor);
            foreach (Skeleton.Hinge s in slats) { Breakup.I.Wreck(s.T, at, V(Random.Range(-4f, 4f), Random.Range(-1f, 4f), -5f), 1.4f, 1.8f, 0f, 3); s.T.gameObject.SetActive(false); }
            Core.T.gameObject.SetActive(false);
            Bones.Jolt(3f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Flash(Color.white, 0.4f);
            // Four more blows, each slower than the last. Nothing comes out of them.
            for (int n = 0; n < 4; n++)
            {
                float slow = 1f + 0.55f * n;
                want[0] = want[1] = 1f - 0.2f * n; quick[0] = quick[1] = 3.2f / slow;
                yield return Wait(0.42f * slow);
                want[0] = want[1] = 0f; quick[0] = quick[1] = 8f / slow;
                yield return Wait(0.17f * slow);
                Land(0, 0.9f - 0.2f * n); Land(1, 0.9f - 0.2f * n);
                Vfx.I.Fireball(chest.T.TransformPoint(V(Random.Range(-2f, 2f), Random.Range(0f, 3f), 1.6f)), 1.1f, Reactor);
                foreach (MeshRenderer e in lights) e.sharedMaterial = Look.Glow(new Color(1f, 0.16f, 0.06f), Mathf.Max(0.15f, 1.5f - 0.45f * n));
                slump = 0.12f * (n + 1);
                yield return Wait(0.1f * slow);
            }
            foreach (MeshRenderer e in lights) e.sharedMaterial = Look.Lit(new Color(0.05f, 0.04f, 0.04f));
            float was = slump;
            for (float t = 0f; t < 1.3f; t += Time.deltaTime) { slump = Mathf.Lerp(was, 1f, Tunnel.EaseInOut(t / 1.3f)); yield return null; }
            arms[0].Limp = arms[1].Limp = head.Limp = true;
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.4f);
            Juice.I.Shake(0.3f);
            yield return Wait(0.7f);
        }
    }

    /// <summary>What the hammers knock out of the deck: a ring of broken plate with fire behind it, out through yours. There is
    /// nowhere on the ring to stand. A roll in the air as it passes goes over it.</summary>
    public sealed class BeatRing : Standing
    {
        const float Thick = 0.1f;
        const int Count = 40;
        static Material[] heat;
        readonly Transform[] bits = new Transform[Count], glow = new Transform[Count];
        float fromZ, travel;

        public static BeatRing Create(Transform parent, float fromZ, float travel)
        {
            BeatRing b = New<BeatRing>(parent, "Beat Ring", travel - Thick, Thick * 2f, false);
            b.fromZ = fromZ; b.travel = travel;
            for (int i = 0; i < Count; i++)
            {
                Transform t = b.bits[i] = Smith.Node(b.transform, "Broken Plate");
                int k = i % 5;
                Act01A.Weld(t, "beat-plate-" + k, Yard.Armour(new Color(0.3f, 0.28f, 0.29f), 1.2f), s => s.Box(new Vector3(0.3f * (k % 2), 0f, 0f), new Vector3(1.1f + 0.4f * Forms.Hash(k), 0.9f + 0.3f * Forms.Hash(k, 2), 0.18f), Quaternion.Euler(24f * (k - 2), 31f * (k - 2), 17f * k)).Box(new Vector3(-0.5f, 0.3f, 0.2f), new Vector3(0.5f, 0.4f, 0.12f), Quaternion.Euler(50f * k, 20f, 0f)));
                // Its torn edge is white hot, and heat and dust boil off behind it.
                Act01A.Weld(t, "beat-edge-" + k, Look.Glow(new Color(1f, 0.4f, 0.1f), 1.8f), s => s.Beam(new Vector3(-0.6f, -0.4f, -0.12f), new Vector3(0.5f, -0.5f, -0.12f), 0.09f).Box(new Vector3(-0.9f, 0.5f, 0.3f), new Vector3(0.2f, 0.16f, 0.14f)).Box(new Vector3(-1.5f, -0.3f, 0.8f), new Vector3(0.14f, 0.12f, 0.1f)).Box(new Vector3(-1.9f, 0.2f, 1.3f), new Vector3(0.1f, 0.1f, 0.1f)));
                Act01A.Weld(t, "beat-chips-" + k, Yard.Armour(new Color(0.3f, 0.28f, 0.29f), 1.2f), s => { for (int c = 0; c < 6; c++) s.Box(new Vector3(-0.5f - 0.8f * Forms.Hash(c, k), 1.4f * Forms.Hash(c, k + 9) - 0.7f, 0.5f * Forms.Hash(c, k + 5)), Vector3.one * (0.12f + 0.2f * Forms.Hash(c, k + 2)), Quaternion.Euler(70f * c, 40f * k, 0f)); });
                if (heat == null || heat[0] == null) heat = new[] { Look.Halo(new Color(1f, 0.42f, 0.12f), 0.42f), Look.Halo(new Color(1f, 0.3f, 0.1f), 0.2f) };
                b.glow[i] = MeshKit.Child(b.transform, "Heat", Look.HaloCard, heat[i % 2], Vector3.zero, Vector3.zero, i % 2 == 0 ? 3f : 5.5f).transform;
            }
            b.Draw(0f);
            return b;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.5f;

        public override bool Threatens(float angle, float within)
        {
            float left = travel - Age;
            return left > -Thick && left < 0.35f && Mathf.Abs(Tunnel.Delta(Game.I.Player.Angle, angle)) < 1.7f;
        }

        protected override void Draw(float dt)
        {
            float k = Age / travel, z = k < 1f ? fromZ * (1f - k) : -(k - 1f) * 11f, r = Mathf.Lerp(2f, 8f, Mathf.Clamp01(k)) + Mathf.Max(0f, k - 1f) * 9f, size = Mathf.Lerp(0.4f, 1f, k) * (1f - Left01);
            for (int i = 0; i < Count; i++)
            {
                float a = i * Tunnel.TwoPi / Count + 0.05f * Forms.Hash(i), j = Forms.Hash(i, 3) - 0.5f;
                bits[i].localPosition = Yard.At(a, r + 0.7f * j, z + 1.2f * j);
                bits[i].localRotation = Forge.Turn(a * Mathf.Rad2Deg) * Quaternion.Euler(Age * 200f * j, 0f, 0f);
                bits[i].localScale = Vector3.one * Mathf.Max(0.01f, size);
                glow[i].localPosition = Yard.At(a, r - 0.7f, z + 0.6f);
                glow[i].localScale = Vector3.one * Mathf.Max(0.01f, size * (i % 2 == 0 ? 3f : 5.5f) * (0.8f + 0.4f * Forms.Hash(i, 6)));
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.WallPass, 1f, 0.7f); Juice.I.Shake(0.35f); }
        protected override void OnDestroy() { }
    }

    /// <summary>One of the Holdout's hammers, thrown at where you were on the end of its chain. Two sighting beams from the arm
    /// close on the place first; then it comes, holds a moment, and is hauled home.</summary>
    public sealed class HammerThrow : Standing
    {
        public const float Flight = 0.3f;
        const float Half = 0.21f, Links = 22f, Landed = 1.16f;
        float angle, big;
        Func<Vector3> hand;
        Func<Quaternion> held;
        Transform head, chain;
        readonly Transform[] sight = new Transform[2];
        Vector3 from;
        bool flown;

        public static HammerThrow Create(Transform parent, float angle, Func<Vector3> hand, Func<Quaternion> held, float big, float warn, float hold)
        {
            HammerThrow h = New<HammerThrow>(parent, "Hammer Throw", warn, hold, true);
            h.angle = Tunnel.Wrap(angle); h.hand = hand; h.held = held; h.big = big;
            h.head = Smith.Node(h.transform, "Hammer");
            Holdout.HammerHead(h.head, null);
            h.chain = Smith.Node(h.transform, "Chain");
            Act01A.Weld(h.chain, "holdout-chain", Yard.Armour(Yard.Dark * 1.6f, 0.8f), s =>
            {
                // One unit long, link by link; it is drawn out to whatever length it has to be.
                for (int k = 0; k < Links; k++) s.Box(new Vector3(0f, 0f, (k + 0.5f) / Links), new Vector3(k % 2 == 0 ? 0.42f : 0.16f, k % 2 == 0 ? 0.16f : 0.42f, 1.25f / Links));
            });
            for (int e = 0; e < 2; e++)
            {
                h.sight[e] = Smith.Node(h.transform, "Sight");
                Act01A.Weld(h.sight[e], "holdout-sight", Look.Glow(new Color(1f, 0.12f, 0.05f), 1.7f), s => s.Beam(Vector3.zero, Vector3.forward, 0.09f));
            }
            h.Draw(0f);
            return h;
        }

        protected override float LiveFrom => WarnTime - 0.08f;
        protected override bool Covers(Vector2 p, float hull, float at) => at < LiveTo + 0.1f && (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))).magnitude < Half + hull * 1.15f;

        static void Stretch(Transform t, Vector3 a, Vector3 b, float thick)
        {
            Vector3 d = b - a;
            t.localPosition = a;
            if (d.sqrMagnitude > 0.01f) t.localRotation = Quaternion.LookRotation(d);
            t.localScale = new Vector3(thick, thick, Mathf.Max(0.05f, d.magnitude));
        }

        protected override void Draw(float dt)
        {
            Vector3 home = hand(), mark = Yard.At(angle, Tunnel.RingRadius, 0.6f);
            bool sighting = Age < WarnTime - Flight;
            for (int e = 0; e < 2; e++)
            {
                if (sight[e].gameObject.activeSelf != sighting) sight[e].gameObject.SetActive(sighting);
                float open = Mathf.Lerp(0.75f, Half * 0.9f, Mathf.Clamp01(Age / (WarnTime - Flight) * 1.2f));
                if (sighting) Stretch(sight[e], home, Yard.At(angle + (e == 0 ? -1f : 1f) * open, Tunnel.RingRadius, 0f), 1f);
            }
            float k = Mathf.Clamp01((Age - WarnTime + Flight) / Flight), back = Tunnel.EaseInOut(Left01 * 1.15f);
            bool gone = !sighting;
            if (head.gameObject.activeSelf != gone) { head.gameObject.SetActive(gone); chain.gameObject.SetActive(gone); }
            if (!gone) return;
            if (!flown) { flown = true; from = home; }
            Vector3 at = Vector3.Lerp(Vector3.Lerp(from, mark, k * k * (1.5f - 0.5f * k)), home, back), line = mark - home;
            float size = Mathf.Lerp(big, Landed, k * (1f - back));
            head.localPosition = at - line.normalized * 2.2f * size * k * (1f - back);       // its face is what lands on the mark
            head.localRotation = Quaternion.Slerp(Quaternion.LookRotation(line) * Quaternion.Euler(0f, 0f, Age * 140f), held(), Mathf.Max(1f - k * 3f, back * 1.2f - 0.2f));
            head.localScale = Vector3.one * size * Mathf.Lerp(1f, 1.12f, k * (1f - back));
            Stretch(chain, home, head.localPosition - head.localRotation * Vector3.forward * 1.8f * size, 1f);
        }

        /// <summary>The chain and the sights are shared: the other hammer may be out on them.</summary>
        protected override void OnDestroy() => MeshKit.ReleaseOwned(head.gameObject);

        protected override void OnStrike()
        {
            Vector3 at = Yard.At(angle, 7.6f, 0f);
            Effects.I.Sparks(at, Yard.Gold, 10);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.7f);
            Juice.I.Shake(0.45f);
        }
    }

    // ================================================================ 20

    /// <summary>
    /// TWIN DREADNOUGHTS. The two flagships of the war, one in violet crystal and one in grey iron, driven through each other at
    /// the bow and burning there in a broken cross. Neither has stopped firing. Their broadsides cross your ring at whatever
    /// height you hold, and land on the other ship: so each can only be holed by its enemy. Hole both, and the magazine they now share lies open.
    /// </summary>
    public sealed class TwinDreadnoughts : KitBoss
    {
        static readonly Color Violet = new Color(0.32f, 0.2f, 0.54f), Iron = new Color(0.34f, 0.35f, 0.39f), Rust = new Color(0.29f, 0.17f, 0.11f), Magazine = new Color(1f, 0.44f, 0.08f), Rim = new Color(0.6f, 0.3f, 1f);
        static readonly float[] Angles = { -21f, 25f };
        const float Stern = 9.6f, Bow = -3.4f;
        readonly Transform[] ship = new Transform[2], jaw = new Transform[4];
        readonly Transform[,] armour = new Transform[2, 3], holes = new Transform[2, 3], guns = new Transform[2, 3];
        readonly float[] shudder = new float[2], recoil = new float[2];
        readonly int[] holed = new int[2];
        readonly List<SoftJet> jets = new List<SoftJet>();
        Transform backlight, magazine;
        Timed open;
        float gape, burn;

        protected override float Grade => 0.8f;
        protected override float Uptime => 0.46f;

        protected override void Build()
        {
            Body.Radius = R * 0.84f;
            backlight = Around.Backlight(Hull, new Color(0.66f, 0.42f, 0.85f), 0.5f, R * 5f);
            global::StarGyre.Rim.Light(Hull, new Color(0.7f, 0.6f, 1f), new Vector3(-10f, 11f, 6f), 3f);
            global::StarGyre.Rim.Light(Hull, new Color(0.6f, 0.8f, 1f), new Vector3(12f, 9f, 6f), 3f);
            for (int i = 0; i < 2; i++)
            {
                ship[i] = Smith.Node(Hull, i == 0 ? "Crystal Dreadnought" : "Iron Dreadnought", new Vector3(0f, 0f, i == 0 ? 0.9f : -0.5f));
                ship[i].localScale = Vector3.one * 1.42f;
                if (i == 0) CrystalShip(ship[0]); else IronShip(ship[1]);
                for (int k = 0; k < 3; k++) Section(i, k);
            }
            Crush();
            magazine = NewNode("Magazine");
            magazine.localPosition = new Vector3(0f, 0f, -2.4f);
            // Racks of charges, burning from the inside.
            var racks = new Sculpt();
            for (int k = 0; k < 7; k++) { float a = k == 6 ? 0f : k * Mathf.PI / 3f, r = k == 6 ? 0f : 0.72f; racks.Lathe(new[] { new Vector2(0f, 0.4f), new Vector2(0.24f, 0.2f), new Vector2(0.31f, -0.3f), new Vector2(0f, -0.4f) }, 7, Yard.At(a, r), Quaternion.Euler(-90f, 0f, 0f)); }
            Lamp(magazine, racks.Done("charges"), Vector3.zero);
            Core = new Part { Name = "Shared Magazine", T = magazine, Hp = 100, Max = 100, Color = Magazine, Size = 3f };
            Guard(open = new Timed(5f), Core);
        }

        static float S(int i) => i == 0 ? -1f : 1f;

        /// <summary>One frame of a hull that lies along x: half as tall above its waterline as h, below as k, d deep.</summary>
        static Vector3[] Frame(float x, float h, float k, float d, float y = 0f) => new[] { new Vector3(x, y + h, d * 0.55f), new Vector3(x, y + h, -d * 0.55f), new Vector3(x, y + h * 0.35f, -d), new Vector3(x, y - k * 0.3f, -d * 0.94f), new Vector3(x, y - k, -d * 0.3f), new Vector3(x, y - k, d * 0.3f), new Vector3(x, y - k * 0.3f, d * 0.94f), new Vector3(x, y + h * 0.35f, d) };

        void CrystalShip(Transform t)
        {
            Sculpt hull = new Sculpt(), dark = new Sculpt(), crystal = new Sculpt(), lit = new Sculpt(), city = new Sculpt();
            // Long, high-shouldered, its stern swept up like a horn.
            Forms.Loft(hull, new[] { Frame(3.2f, 0.2f, 0.12f, 0.2f, -0.3f), Frame(1.4f, 0.8f, 0.7f, 0.9f), Frame(-1.6f, 1.15f, 1.05f, 1.35f), Frame(-5.4f, 1.25f, 1.1f, 1.5f), Frame(-8f, 1.15f, 0.8f, 1.2f, 0.35f), Frame(-Stern, 0.7f, 0.35f, 0.7f, 1.05f) });
            for (int k = 0; k < 13; k++)
            {
                // Crystal armour: grown along the back like a mane, the tallest amidships.
                float x = -0.6f - k * 0.7f, h = Mathf.Sin(Mathf.InverseLerp(-0.6f, -9f, x) * Mathf.PI) * 1.5f + 0.5f, j = Forms.Hash(k, 2);
                crystal.Spar(new Vector3(x, 0.9f, -0.2f + 0.6f * (j - 0.5f)), new Vector3(x - 0.7f - 0.6f * j, 1.2f + h * (0.8f + 0.5f * j), 0.3f * (j - 0.5f)), 0.24f + 0.12f * j, k);
                if (k % 2 == 0) crystal.Spar(new Vector3(x, -0.8f, -0.4f), new Vector3(x - 0.9f, -1.5f - 0.7f * j, -0.6f), 0.24f, k + 30);
            }
            for (int k = 0; k < 4; k++) dark.Tube(new[] { new Vector3(-7.4f + 0.2f * k, 0.6f - 0.4f * k, 0.3f), new Vector3(-9.3f, 1.2f - 0.6f * k, 0.6f), new Vector3(-10.9f + 0.4f * k, 2.4f - 1.05f * k, 0.9f) }, new[] { 0.4f, 0.28f, 0f }, 6);
            city.Box(new Vector3(-6.3f, 1.9f, 0.1f), new Vector3(1.8f, 1.6f, 1f), Quaternion.Euler(0f, 0f, 8f)).Box(new Vector3(-6.7f, 3f, 0.1f), new Vector3(0.9f, 1.4f, 0.7f), Quaternion.Euler(0f, 0f, 8f)).Box(new Vector3(-4.7f, 1.6f, 0.1f), new Vector3(1f, 1f, 0.9f));
            dark.Beam(new Vector3(-6.8f, 3.4f, 0.1f), new Vector3(-7.2f, 5.1f, 0.2f), 0.13f).Beam(new Vector3(-7.7f, 4.1f, 0.1f), new Vector3(-6.3f, 4.4f, 0.1f), 0.08f);
            for (int k = 0; k < 3; k++) jets.Add(new SoftJet(t, new Vector3(-Stern - 0.05f, 1.3f - 0.42f * k, 0.1f), Vector3.left, 0.55f, 1.5f - 0.2f * k, Rim));
            for (int k = 0; k < 7; k++) lit.Box(new Vector3(-1.4f - 1.05f * k, -0.05f, -1.42f), new Vector3(0.46f, 0.07f, 0.1f));
            Forms.Put(t, "Hull", hull, Yard.Armour(Violet, 2.1f, new Color(0.6f, 0.35f, 1f) * 0.8f));
            Forms.Put(t, "Crystal Armour", crystal, Skins.Of(Surface.Ice, new Color(0.4f, 0.22f, 0.74f), 1.5f, 0.24f));
            Forms.Put(t, "Spines", dark, Yard.Armour(Violet * 0.55f, 1.4f));
            Forms.Put(t, "Citadel", city, Skins.Of(Surface.Windows, new Color(0.16f, 0.11f, 0.26f), 1.9f, 0.06f, new Color(0.75f, 0.5f, 1f) * 0.8f));
            Forms.Put(t, "Lights", lit, Look.Glow(Rim, 1.6f));
            for (int k = 0; k < 3; k++) guns[0, k] = Turret(t, new Vector3(-2.3f - 1.6f * k, 1.25f, -1.05f), Yard.Armour(Violet * 1.2f, 1f), 0.8f, 2);
        }

        void IronShip(Transform t)
        {
            Sculpt hull = new Sculpt(), belt = new Sculpt(), dark = new Sculpt(), lit = new Sculpt(), city = new Sculpt(), rust = new Sculpt();
            // A slab: ram bow, stepped belts, a tower like a cliff, funnels.
            Forms.Loft(hull, new[] { Frame(-3.4f, 0.3f, 0.9f, 0.15f, -0.2f), Frame(-1.6f, 0.95f, 1.2f, 0.95f), Frame(1.2f, 1.1f, 1.3f, 1.5f), Frame(8.2f, 1.1f, 1.25f, 1.55f), Frame(Stern, 0.85f, 0.8f, 1.1f) });
            for (int k = 0; k < 9; k++) (k % 4 == 2 ? rust : belt).Box(new Vector3(0.6f + 1.02f * k, -0.55f - 0.04f * (k % 3), -1.6f), new Vector3(0.96f, 0.9f, 0.2f), Quaternion.Euler(k % 3 == 0 ? 6f : 0f, 0f, 0f));
            belt.Box(new Vector3(4.6f, 1.15f, 0f), new Vector3(8.4f, 0.24f, 2.3f));
            city.Box(new Vector3(5.4f, 2f, 0.1f), new Vector3(2.4f, 1.7f, 1.4f)).Box(new Vector3(5.2f, 3.3f, 0.1f), new Vector3(1.5f, 1.2f, 1.1f)).Box(new Vector3(5.1f, 4.3f, 0.1f), new Vector3(0.9f, 0.9f, 0.8f)).Box(new Vector3(7.6f, 1.7f, 0.1f), new Vector3(1.2f, 1f, 1.2f));
            belt.Box(new Vector3(5.1f, 3.95f, 0.1f), new Vector3(2f, 0.2f, 1.4f)).Box(new Vector3(5.1f, 4.85f, 0.1f), new Vector3(1.4f, 0.2f, 1.1f));
            for (int k = 0; k < 2; k++) { dark.Lathe(new[] { new Vector2(0.42f, 0f), new Vector2(0.36f, 1.7f - 0.3f * k), new Vector2(0.46f, 1.85f - 0.3f * k), new Vector2(0.2f, 1.8f - 0.3f * k) }, 9, new Vector3(6.9f + 0.95f * k, 1.6f, 0.2f), Quaternion.Euler(0f, 0f, -12f)); }
            dark.Beam(new Vector3(5.1f, 4.9f, 0.1f), new Vector3(5.2f, 7f, 0.1f), 0.12f).Beam(new Vector3(4.4f, 5.9f, 0.1f), new Vector3(5.9f, 5.9f, 0.1f), 0.09f).Beam(new Vector3(4.6f, 6.4f, 0.1f), new Vector3(5.7f, 6.4f, 0.1f), 0.07f);
            for (int k = -1; k <= 1; k++) dark.Lathe(new[] { new Vector2(0.24f, 0f), new Vector2(0.4f, 0.6f), new Vector2(0.3f, 0.6f), new Vector2(0.18f, 0.2f) }, 9, new Vector3(Stern - 0.05f, k * 0.52f, 0f), Quaternion.Euler(0f, 0f, -90f));
            for (int k = -1; k <= 1; k++) jets.Add(new SoftJet(t, new Vector3(Stern + 0.3f, k * 0.52f, 0f), Vector3.right, 0.6f, 1.2f, new Color(0.45f, 0.78f, 1f)));
            for (int k = 0; k < 8; k++) if (k != 3) lit.Box(new Vector3(0.9f + 0.98f * k, 0.32f, -1.42f), new Vector3(0.34f, 0.1f, 0.1f));
            for (int k = 0; k < 6; k++) { float a = 3.5f + k * 0.26f; dark.Wedge(new Vector3(-2.6f - 0.1f * k, -0.7f + 0.22f * k, 0f), new Vector3(-3.6f - 0.3f * Mathf.Sin(a), -0.9f + 0.26f * k, -0.2f), 0.2f, 0.05f, 0.3f, 0.08f); }     // the ram, splayed
            Forms.Put(t, "Hull", hull, Yard.Armour(Iron, 2.3f, new Color(0.45f, 0.7f, 1f) * 0.7f));
            Forms.Put(t, "Belt", belt, Yard.Armour(Iron * 0.72f, 1.6f));
            Forms.Put(t, "Rusted Belt", rust, Yard.Armour(Rust, 1.4f));
            Forms.Put(t, "Tower", city, Skins.Of(Surface.Windows, new Color(0.17f, 0.18f, 0.2f), 1.9f, 0.05f, new Color(1f, 0.8f, 0.5f) * 0.9f));
            Forms.Put(t, "Ironwork", dark, Yard.Armour(Yard.Dark * 1.4f, 1.3f));
            Forms.Put(t, "Lights", lit, Look.Glow(new Color(0.45f, 0.78f, 1f), 1.7f));
            for (int k = 0; k < 3; k++) guns[1, k] = Turret(t, new Vector3(k == 2 ? 8.9f : 1.5f + 1.5f * k, k == 1 ? 1.75f : 1.35f, -0.4f), Yard.Armour(Iron * 1.2f, 1f), 1f, 3);
        }

        static Transform Turret(Transform on, Vector3 at, Material m, float size, int barrels)
        {
            Transform t = Smith.Node(on, "Turret", at);
            var s = new Sculpt().Lathe(new[] { new Vector2(0.62f, -0.4f), new Vector2(0.58f, 0f), new Vector2(0f, 0.05f) }, 10, Vector3.zero, Quaternion.identity);
            // Barrels along its own -x: across toward the enemy, whichever side it is on.
            Forms.Loft(s, new[] { new[] { new Vector3(0.6f, 0f, 0.55f), new Vector3(0.6f, 0f, -0.55f), new Vector3(0.6f, 0.55f, -0.5f), new Vector3(0.6f, 0.55f, 0.5f) }, new[] { new Vector3(-0.45f, 0f, 0.6f), new Vector3(-0.45f, 0f, -0.6f), new Vector3(-0.3f, 0.5f, -0.5f), new Vector3(-0.3f, 0.5f, 0.5f) }, new[] { new Vector3(-0.75f, 0.05f, 0.4f), new Vector3(-0.75f, 0.05f, -0.4f), new Vector3(-0.7f, 0.25f, -0.35f), new Vector3(-0.7f, 0.25f, 0.35f) } });
            for (int k = 0; k < barrels; k++) { float z = (k - (barrels - 1) * 0.5f) * 0.3f; s.Rod(new Vector3(-0.6f, 0.22f, z), new Vector3(-2f, 0.3f, z), 0.075f, 6).Rod(new Vector3(-1.86f, 0.29f, z), new Vector3(-2.08f, 0.3f, z), 0.11f, 6); }
            Forms.Put(t, "Gunhouse", s, m);
            t.localScale = Vector3.one * size;
            return t;
        }

        /// <summary>A stretch of side armour that the enemy's shells can take off, and what is behind it.</summary>
        void Section(int i, int k)
        {
            float s = S(i), x = s * (3f + 2.15f * k);
            Transform a = armour[i, k] = Smith.Node(ship[i], "Side Armour", new Vector3(x, 0f, -1.5f)), h = holes[i, k] = Smith.Node(ship[i], "Hole", new Vector3(x, 0f, -1.5f));
            var plate = new Sculpt();
            if (i == 0) for (int n = 0; n < 5; n++) plate.Spar(new Vector3(-0.85f + 0.4f * n, -0.75f, 0f), new Vector3(-0.7f + 0.36f * n, 0.75f - 0.12f * (n % 2), -0.3f), 0.27f, n + k * 6);
            else { for (int n = 0; n < 2; n++) plate.Box(new Vector3(-0.5f + n, 0.05f, -0.12f - 0.05f * n), new Vector3(0.96f, 1.5f, 0.24f)); plate.Box(new Vector3(0f, 0.55f, -0.3f), new Vector3(1.7f, 0.14f, 0.14f)).Box(new Vector3(0f, -0.4f, -0.3f), new Vector3(1.7f, 0.14f, 0.14f)); }
            Forms.Put(a, "Plate", plate, i == 0 ? Skins.Of(Surface.Ice, new Color(0.34f, 0.18f, 0.64f), 1.2f, 0.2f) : Yard.Armour(Iron * 1.25f, 1.4f));
            Sculpt ribs = new Sculpt(), fire = new Sculpt(), black = new Sculpt();
            black.Lump(Vector3.zero, new Vector3(1.05f, 0.8f, 0.2f), Quaternion.identity, 0.24f, 9, 5);
            for (int n = 0; n < 9; n++) { float q = n * 0.7f; ribs.Thorn(Yard.At(q, 0.95f), Yard.At(q + 0.2f, -0.3f - 0.3f * Forms.Hash(n, k)), new Vector3(0f, 0f, -0.35f), 0.12f); }
            for (int n = 0; n < 3; n++) ribs.Beam(new Vector3(-0.6f + 0.6f * n, -0.7f, -0.12f), new Vector3(-0.5f + 0.55f * n, 0.7f, -0.12f), 0.09f);
            for (int n = 0; n < 5; n++) fire.Box(new Vector3(-0.6f + 0.3f * n, 0.4f * Mathf.Sin(n * 2.4f), -0.2f), new Vector3(0.3f, 0.12f, 0.08f), Forge.Turn(n * 47f));
            Forms.Put(h, "Dark", black, Look.Lit(new Color(0.02f, 0.018f, 0.025f)));
            Forms.Put(h, "Frames", ribs, Yard.Armour(Yard.Dark * 1.3f, 0.9f));
            Forms.Put(h, "Fire", fire, Look.Glow(new Color(1f, 0.38f, 0.08f), 1.9f));
            h.gameObject.SetActive(false);
        }

        /// <summary>Where they went through each other: plate folded back like petals, and four great slabs of it lying over the magazine.</summary>
        void Crush()
        {
            Sculpt violet = new Sculpt(), iron = new Sculpt(), hot = new Sculpt();
            for (int k = 0; k < 16; k++)
            {
                float a = k * Tunnel.TwoPi / 16f + 0.2f, j = Forms.Hash(k, 8);
                (k % 2 == 0 ? violet : iron).Wedge(Yard.At(a, 1.25f, -1.3f), Yard.At(a + 0.3f * (j - 0.5f), 2.3f + 1.3f * j, -2.2f - 1.1f * Forms.Hash(k, 9)), 0.5f, 0.12f, 0.2f, 0.06f);
                if (k % 3 == 0) hot.Beam(Yard.At(a + 0.2f, 1.5f, -1.9f), Yard.At(a + 0.3f, 2.4f, -2.2f), 0.09f);
            }
            iron.Lathe(new[] { new Vector2(1.3f, 0f), new Vector2(1.75f, 0f), new Vector2(1.6f, 0.9f), new Vector2(1.35f, 0.9f) }, 11, new Vector3(0f, 0f, -1.3f), Quaternion.Euler(-90f, 0f, 0f));
            Forms.Put(Hull, "Crushed Crystal Plate", violet, Yard.Armour(Violet * 1.1f, 1.2f));
            Forms.Put(Hull, "Crushed Iron Plate", iron, Yard.Armour(Iron * 0.85f, 1.2f));
            Forms.Put(Hull, "Hot Edges", hot, Look.Glow(Yard.Hot, 1.7f));
            for (int k = 0; k < 4; k++)
            {
                Transform t = jaw[k] = Smith.Node(Hull, "Slab");
                t.localRotation = Forge.Turn(k * 90f + 40f);
                Forms.Put(t, "Plate", new Sculpt().Wedge(new Vector3(-0.1f, 0f, -2.85f), new Vector3(1.75f, 0f, -2.6f), 0.35f, 1.35f, 0.16f, 0.24f).Box(new Vector3(0.9f, 0f, -2.95f), new Vector3(1f, 0.2f, 0.16f)), k % 2 == 0 ? Yard.Armour(Violet * 1.15f, 1.3f) : Yard.Armour(Iron, 1.3f));
            }
        }

        // ---------------------------------------------------------------- the fight

        /// <summary>The way a side's shells fly, across the view, with the cross as it lies now.</summary>
        float Way(int from) => Spin + (from == 0 ? 0f : Mathf.PI) + 0.03f;

        /// <summary>A broadside from one ship, at the height you hold now.</summary>
        ShellRow Broadside(int from, float extra = 0f, float warn = 1.2f)
        {
            float way = Way(from);
            Vector2 n = new Vector2(-Mathf.Sin(way), Mathf.Cos(way));
            float off = Mathf.Clamp(Vector2.Dot(G.Player.Position, n) / Tunnel.RingRadius, -0.74f, 0.74f) + extra;
            int to = 1 - from, k = holed[to] % 3;
            recoil[from] = -1f;
            ShellRow row = ShellRow.Create(G.HazardRoot, from, way, off, warn, () => ship[from].TransformPoint(new Vector3(S(from) * 3.6f, 1.4f, -1.4f)), () => ship[to].TransformPoint(new Vector3(S(to) * (3f + 2.15f * k), 0f, -1.6f)), () => Holed(to), () => { recoil[from] = 1f; for (int g = 0; g < 3; g++) Vfx.I.Wake(guns[from, g].TransformPoint(new Vector3(-2.2f, 0.3f, 0f)), from == 0 ? Rim : new Color(0.45f, 0.75f, 1f), 3.4f); });
            G.AddHazard(row);
            return row;
        }

        void Holed(int i)
        {
            if (State != St.Fight) return;
            int k = holed[i]++ % 3;
            Vector3 at = ship[i].TransformPoint(new Vector3(S(i) * (3f + 2.15f * k), 0f, -1.8f));
            shudder[i] = 1f;
            Vfx.I.Fireball(at, 2.5f, Magazine);
            if (armour[i, k].gameObject.activeSelf)
            {
                Breakup.I.Wreck(armour[i, k], at, new Vector3(S(i) * 2f, 1f, -5f), 1.4f, 1.7f, 0.4f, 12);
                armour[i, k].gameObject.SetActive(false);
                holes[i, k].gameObject.SetActive(true);
            }
            else Effects.I.Debris(at, i == 0 ? Violet * 2f : Iron * 2f, 8, 1.2f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.75f);
            Juice.I.Shake(0.5f);
        }

        protected override IEnumerator Round()
        {
            if (!Halved)
            {
                int first = Random.Range(0, 2);
                Broadside(first);
                yield return Wait(1.55f);
                ShellRow last = Broadside(1 - first);
                yield return Until(last);
            }
            else
            {
                // Both at once now, one row where you are and one beside it; then again, across the first.
                float beside = Vector2.Dot(G.Player.Position, new Vector2(-Mathf.Sin(Way(0)), Mathf.Cos(Way(0)))) > 0f ? -0.8f : 0.8f;
                Broadside(0, 0f, 1.25f);
                ShellRow row = Broadside(1, -beside, 1.25f);
                yield return Wait(1.7f);
                row = Broadside(Random.Range(0, 2), 0f, 1.1f);
                yield return Until(row);
            }
            open.Show(Halved ? 4.6f : 5f);
            yield return Wait(0.5f);
            for (float t = 0f; t < (Halved ? 3.7f : 4.1f);)
            {
                // The small guns of both ships, at whatever is in front of them.
                int i = Random.Range(0, 2), k = Random.Range(0, 3);
                for (int n = 0; n < (Halved ? 3 : 2); n++)
                {
                    Vector3 at = ship[i].TransformPoint(new Vector3(S(i) * (2.4f + 2f * k), 0.4f, -1.8f));
                    if (PlayerReady) G.Shots.FireEnemy(at, G.Player.Angle + (n - 0.5f) * 0.3f, 14.5f, 1.1f);
                    Vfx.I.Wake(at, i == 0 ? Rim : new Color(0.45f, 0.75f, 1f), 1.8f);
                    yield return Wait(0.16f);
                }
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.6f);
                yield return Wait(0.6f);
                t += Halved ? 1.08f : 0.92f;
            }
            yield return Wait(0.3f);
        }

        protected override void OnLit(Part p, bool lit)
        {
            AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.6f, 0.42f);
            if (lit) Juice.I.Shake(0.2f);
        }

        protected override void OnHalved()
        {
            // Their backs break a little further, and the whole wreck begins to turn.
            for (int i = 0; i < 2; i++) { shudder[i] = 1.6f; Vfx.I.Fireball(ship[i].TransformPoint(new Vector3(S(i) * 1.6f, 0.6f, -1.6f)), 2.6f, Magazine); }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(0.9f);
            SpinSpeed = 0.13f;
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            foreach (SoftJet j in jets) j.Tick(State == St.Dying ? 0f : 1f, FightTime, CurrentZ - Z);
            if (State == St.Intro || (State == St.Fight && !Halved)) SpinSpeed = 0f;
            if (State != St.Dying) CoreOpen = open.Open(Core);
            gape = Mathf.MoveTowards(gape, CoreOpen || State == St.Dying ? 1f : 0f, dt * 2.6f);
            for (int k = 0; k < 4; k++) { float a = k * 90f + 40f; jaw[k].localRotation = Forge.Turn(a + 14f * gape); jaw[k].localPosition = Yard.At(a * Mathf.Deg2Rad, 1.55f * Tunnel.EaseOut(gape), 0.25f * gape); }
            burn -= dt;
            bool now = burn <= 0f && CurrentZ < 60f;
            if (now) burn = 0.05f;
            for (int i = 0; i < 2; i++)
            {
                shudder[i] = Mathf.MoveTowards(shudder[i], 0f, dt * 2.2f);
                recoil[i] = Mathf.MoveTowards(recoil[i], 0f, dt * 2f);
                float s = S(i), sway = Mathf.Sin(FightTime * 0.8f + i * 2f), bent = Halved ? 5f : 0f;
                if (State != St.Dying)
                {
                    ship[i].localRotation = Quaternion.Euler(-9f + 2f * sway, s * -7f, Angles[i] + s * bent + 1.3f * sway + shudder[i] * 2.4f * Mathf.Sin(FightTime * 46f));
                    ship[i].localPosition = new Vector3(s * (-0.25f * Mathf.Max(0f, recoil[i]) * -1f), 0f, i == 0 ? 0.9f : -0.5f);
                }
                for (int k = 0; k < 3; k++)
                {
                    // Every gun points across at the enemy; they lift as they lay.
                    guns[i, k].localRotation = Quaternion.Euler(0f, i == 0 ? 180f : 0f, 0f) * Quaternion.Euler(0f, 0f, -6f - 8f * Mathf.Max(0f, -recoil[i]) + 2f * Mathf.Sin(FightTime + k));
                    if (now && holes[i, k].gameObject.activeSelf && Random.value < 0.5f) Vfx.I.Burn(holes[i, k].position + Vector3.back * 0.4f, 3f, Random.Range(0.1f, 0.8f));
                }
            }
            if (now && Random.value < 0.6f) Vfx.I.Burn(CentrePos + (Vector3)(Random.insideUnitCircle * 1.9f) + Vector3.back * 2.4f, 2.6f, Random.Range(0.1f, 0.8f));
        }

        protected override IEnumerator Die()
        {
            SpinSpeed = 0.05f;
            // The fire runs along both hulls and back to the magazine.
            AudioHub.I.Play(Sfx.Warning, 1f, 0.4f);
            for (int n = 0; n < 9; n++)
            {
                for (int i = 0; i < 2; i++) Vfx.I.Fireball(ship[i].TransformPoint(new Vector3(S(i) * (8.6f - n), 0.2f, -1.6f)), 1.2f + 0.12f * n, i == 0 ? Rim : Magazine);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f + 0.06f * n);
                Juice.I.Shake(0.2f);
                yield return Wait(0.13f);
            }
            Lifeboats.Create(G, CentrePos);
            Vfx.I.Fireball(CentrePos + Vector3.back * 2f, 6f, Magazine);
            Vfx.I.Warp(CentrePos, Magazine, 8f);
            Effects.I.Burst(CentrePos, Magazine, 4f, 30, false);
            magazine.gameObject.SetActive(false);
            foreach (string part in new[] { "Crushed Crystal Plate", "Crushed Iron Plate", "Hot Edges" }) { Transform t = Hull.Find(part); if (t != null) { Breakup.I.Wreck(t, CentrePos, Vector3.back * 5f, 1.9f, 2f, 0.5f, 18); t.gameObject.SetActive(false); } }
            foreach (Transform j in jaw) { Breakup.I.Wreck(j, CentrePos, Vector3.back * 4f, 1.8f, 1.8f, 0.4f, 6); j.gameObject.SetActive(false); }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.45f);
            Juice.I.Flash(new Color(1f, 0.85f, 0.6f), 0.6f);
            Juice.I.Shake(1f);
            Juice.I.HitStop(0.1f);
            // And they come apart: forty years, and each goes its own way in the end.
            float next = 0f;
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                float dt = Time.deltaTime, e = Mathf.Min(1f, t * 0.8f);
                for (int i = 0; i < 2; i++)
                {
                    float s = S(i);
                    ship[i].localPosition += new Vector3(s * 2.3f, i == 0 ? 0.9f : -0.8f, 2f) * (dt * e);
                    ship[i].Rotate(new Vector3(5f, 3f * s, -s * 11f) * (dt * e), Space.World);
                }
                next -= dt;
                if (next <= 0f)
                {
                    next = 0.17f;
                    int i = Random.Range(0, 2);
                    Vfx.I.Fireball(ship[i].TransformPoint(new Vector3(S(i) * Random.Range(0f, 8.5f), Random.Range(-0.8f, 1.6f), -1.5f)), Random.Range(0.9f, 1.9f), Magazine);
                    AudioHub.I.Play(Sfx.Boom, 0.45f, Random.Range(0.5f, 0.9f));
                }
                yield return null;
            }
        }
    }

    /// <summary>A line of heavy shells from one ship's side to the other's, level with the ring as it crosses: lit first along the
    /// line it will take, then solid from end to end. It goes on and strikes the other ship.</summary>
    public sealed class ShellRow : Standing
    {
        const float Half = 0.155f, Pace = 4.7f, Edge = 1.35f, Apart = 0.56f, Fly = 0.24f;
        const int Count = 4;
        readonly Transform[] shells = new Transform[Count];
        readonly SoftJet[] tails = new SoftJet[Count];
        Transform line;
        Func<Vector3> gun, target;
        Action hit, fired;
        Vector2 d, n;
        float off;
        bool shot, landed;

        public static ShellRow Create(Transform parent, int side, float way, float off, float warn, Func<Vector3> gun, Func<Vector3> target, Action hit, Action fired)
        {
            ShellRow r = New<ShellRow>(parent, "Shell Row", warn, (Edge * 2f + Apart * (Count - 1)) / Pace, true);
            r.d = new Vector2(Mathf.Cos(way), Mathf.Sin(way)); r.n = new Vector2(-r.d.y, r.d.x); r.off = off;
            r.gun = gun; r.target = target; r.hit = hit; r.fired = fired;
            for (int i = 0; i < Count; i++) { r.shells[i] = Broadsides.Shell(r.transform, side); r.shells[i].localScale = Vector3.one * (Tunnel.RingRadius * 1.08f); r.shells[i].gameObject.SetActive(false); foreach (MeshRenderer m in r.shells[i].GetComponentsInChildren<MeshRenderer>(true)) if (m.name.Contains("shell-tail")) m.enabled = false; r.tails[i] = new SoftJet(r.shells[i], new Vector3(0f, 0f, 0.28f), Vector3.forward, 0.13f, 0.7f, side == 0 ? new Color(0.7f, 0.35f, 1f) : new Color(1f, 0.42f, 0.12f)); }
            r.line = Smith.Node(r.transform, "Line of Fire");
            r.line.localRotation = Forge.Turn(way * Mathf.Rad2Deg);
            // Dashes down both sides of the lane it will take, pointed the way it will come.
            Act01A.Weld(r.line, "row-dashes", Look.Glow(Look.Danger, 1.9f), s =>
            {
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 9; k++) { float x = (k - 4) * 2.3f; s.Beam(new Vector3(x - 0.5f, e * Half * 8f, 0f), new Vector3(x + 0.5f, e * Half * 8f, 0f), 0.13f).Beam(new Vector3(x + 0.5f, e * Half * 8f, 0f), new Vector3(x + 0.1f, e * (Half * 8f - 0.32f), 0f), 0.11f); }
            });
            r.line.localPosition = (Vector3)(r.n * (off * Tunnel.RingRadius));
            return r;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float x = Vector2.Dot(p, d), y = Vector2.Dot(p, n), front = -Edge + Pace * (at - WarnTime);
            return x < front + 0.3f + hull && x > front - Apart * (Count - 1) - 0.25f - hull && Mathf.Abs(y - off) < Half + hull;
        }

        protected override void Draw(float dt)
        {
            line.gameObject.SetActive(Age < WarnTime - 0.05f && Blink);
            if (!shot && Age > WarnTime - Fly) { shot = true; fired?.Invoke(); AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1f); Juice.I.Shake(0.3f); }
            Vector3 from = (Vector3)((d * -Edge + n * off) * Tunnel.RingRadius), to = (Vector3)((d * Edge + n * off) * Tunnel.RingRadius);
            float across = Edge * 2f / Pace;
            for (int i = 0; i < Count; i++)
            {
                float t = Age - WarnTime - i * Apart / Pace;
                bool on = t > -Fly && t < across + Fly;
                if (shells[i].gameObject.activeSelf != on) shells[i].gameObject.SetActive(on);
                if (!on) { if (t >= across + Fly && !landed) { landed = true; hit?.Invoke(); } continue; }
                Vector3 a = gun(), b = target(), was = shells[i].position;
                Vector3 p = t < 0f ? Vector3.Lerp(a, from, 1f + t / Fly) : t < across ? Vector3.Lerp(from, to, t / across) : Vector3.Lerp(to, b, (t - across) / Fly);
                Vector3 v = t < 0f ? from - a : t < across ? to - from : b - to;
                shells[i].position = p;
                shells[i].rotation = Quaternion.LookRotation(-v);
                _ = was;
                tails[i].Tick(1f, Age, 0f);
            }
        }

        protected override void OnStrike() => AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.6f);
        protected override void OnDestroy() { }
    }

    /// <summary>The end of the war: the lifeboats of both fleets, red and blue two by two, pulling clear of it together. They come
    /// past you and are gone; nothing shoots at them.</summary>
    public sealed class Lifeboats : StageScene
    {
        sealed class Boat { public Transform T; public Vector3 From, To; public float Late; }
        readonly List<Boat> boats = new List<Boat>();

        public static void Create(Game g, Vector3 at)
        {
            var l = Begin<Lifeboats>(g, "Lifeboats");
            for (int i = 0; i < 12; i++)
            {
                int pair = i / 2, side = i % 2;
                float a = (pair < 3 ? 0.55f + pair * 0.5f : Mathf.PI + 0.55f + (pair - 3) * 0.5f) + 0.18f, late = pair * 0.38f;
                Transform t = Smith.Node(l.transform, side == 0 ? "Hask Lifeboat" : "Concord Lifeboat");
                Sculpt hull = new Sculpt(), trim = new Sculpt(), lit = new Sculpt(), flame = new Sculpt();
                Vector3[] F(float z, float w, float h) => new[] { new Vector3(w, -h * 0.4f, z), new Vector3(w * 0.7f, h, z), new Vector3(-w * 0.7f, h, z), new Vector3(-w, -h * 0.4f, z), new Vector3(-w * 0.5f, -h, z), new Vector3(w * 0.5f, -h, z) };
                Forms.Loft(hull, new[] { F(-1.5f, 0.5f, 0.42f), F(-1f, 0.7f, 0.55f), F(0.7f, 0.66f, 0.52f), F(1.6f, 0.2f, 0.18f) });
                for (int e = -1; e <= 1; e += 2) { trim.Box(new Vector3(e * 0.78f, 0f, -0.6f), new Vector3(0.24f, 0.36f, 1.5f)); for (int k = 0; k < 3; k++) lit.Box(new Vector3(e * 0.6f, 0.26f, -0.6f + 0.5f * k), new Vector3(0.16f, 0.14f, 0.24f)); }
                trim.Box(new Vector3(0f, 0.6f, -0.3f), new Vector3(0.5f, 0.12f, 1.2f));
                flame.Tube(new[] { new Vector3(0f, 0f, -1.5f), new Vector3(0f, 0f, -2.1f), new Vector3(0f, 0f, -4.6f) }, new[] { 0.26f, 0.22f, 0f }, 6);
                Forms.Put(t, "Boat", hull, Yard.Plate(side == 0 ? Yard.RedPaint * 1.25f : Yard.BluePaint * 1.25f, 1.3f));
                Forms.Put(t, "Pods", trim, Yard.Plate(new Color(0.34f, 0.33f, 0.34f), 1f));
                Forms.Put(t, "Windows", lit, Look.Glow(new Color(1f, 0.88f, 0.6f), 1.7f));
                Forms.Put(t, "Drive", flame, Look.Glow(new Color(0.5f, 0.8f, 1f), 1.7f));
                t.gameObject.SetActive(false);
                l.boats.Add(new Boat { T = t, Late = late + side * 0.07f, From = at + Yard.At(a, 2.5f), To = Yard.At(a + (side == 0 ? 0.09f : -0.09f), 15f, -12f) });
            }
            l.Step(0f);
        }

        protected override void Step(float dt)
        {
            bool any = false;
            foreach (Boat b in boats)
            {
                float t = (Age - b.Late) / 3.4f;
                bool on = t > 0f && t < 1f;
                if (t < 1f) any = true;
                if (b.T.gameObject.activeSelf != on) b.T.gameObject.SetActive(on);
                if (!on) continue;
                Vector3 mid = new Vector3(b.To.x * 0.8f, b.To.y * 0.8f, b.From.z * 0.75f);
                Vector3 P(float u) => Vector3.Lerp(Vector3.Lerp(b.From, mid, u), Vector3.Lerp(mid, b.To, u), u);
                float e = t * t * 0.55f + t * 0.45f;
                b.T.position = P(e);
                b.T.rotation = Quaternion.LookRotation(P(e + 0.02f) - P(e), Vector3.up);
                b.T.localScale = Vector3.one * Mathf.Clamp01(t * 6f);
            }
            if (!any) Destroy(gameObject);
        }

        protected override void OnDestroy() => Wrecks.Release(gameObject);
    }
}
