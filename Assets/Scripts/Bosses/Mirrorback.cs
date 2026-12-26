using System.Collections;
using UnityEngine;
using static StarGyre.Machining;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 75, THE BEARING RACE: a war machine that has left its race (RSG-T139). A gunship hull hangs inside forty steel lunes on one axle.
    /// Shut, they are a perfect mirror ball, and it comes down three hoops of track from wall to wall, always round by the same angle. After
    /// each bounce the seam gapes towards you; at rest the lunes stack back over one another and its two gun arms come out.
    /// </summary>
    public sealed partial class Mirrorback : KitBoss
    {
        internal const float Size = 3.5f, Track = 1.075f;
        /// <summary>How far down the lane the three hoops of track stand.</summary>
        internal static readonly float[] HoopAt = { 24f, 12f, 0f };
        const int Side = 20;
        const float Wide = 13f, Lat = 84f, Shut = 0.6f, Gape = 34f, Open = 103f;
        static readonly Color Heat = new Color(1f, 0.42f, 0.08f), Ember = new Color(1f, 0.2f, 0.04f);

        sealed class Lune { public Transform T; public Skeleton.Spring Turn; public float Sign, Back; public bool Gone; }
        sealed class Arm { public Skeleton.Limb Limb; public Skeleton.Turret Gun; public Transform Gimbal, Muzzle; public float Sign; }

        readonly Lune[] lunes = new Lune[Side * 2];
        readonly Arm[] arms = new Arm[2];
        readonly Timed seam = new Timed(1f);
        Transform ball, works, heartSeat;
        Transform[] rotor;
        MirrorTrack track;
        Carom carom;
        Material mirror, lit, inside, plate, steel, iron, hull, brass;
        Quaternion rest, face;
        Vector3 was;
        float gape = Shut, armsOut, hurry = 1f, spun;
        bool dying;

        protected override float Uptime => 0.42f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        /// <summary>Its mirror steel, or plain plate where the shader cannot run.</summary>
        internal static Material Mirror(float wear, float bright)
        {
            Material m = StarGyre.Finish.Polished();
            if (m == null) return Skins.Of(Surface.Plate, new Color(0.42f, 0.46f, 0.52f), 3f, 0.08f);
            m.SetFloat("_Wear", wear); m.SetFloat("_Tracks", 0.16f); m.SetFloat("_Rim", 0.55f); m.SetFloat("_Haze", 0.4f); m.SetFloat("_LampWide", 0.15f);
            m.SetVector("_Scratch", new Vector4(80f, 4f, 4f, 0f));
            m.SetColor("_BaseColor", new Color(0.68f, 0.73f, 0.8f) * bright);
            m.SetColor("_High", new Color(0.3f, 0.37f, 0.48f));
            m.SetColor("_Low", new Color(0.055f, 0.065f, 0.085f));
            m.SetColor("_Line", new Color(1.5f, 1.75f, 2.1f));
            m.SetColor("_Lamp", new Color(2.2f, 2.4f, 2.7f));
            m.SetColor("_Ahead", new Color(0.3f, 0.15f, 0.06f));
            return m;
        }

        protected override void Build()
        {
            Body.Radius = Size;
            mirror = Mirror(0.16f, 1f);
            ShipMirror.For(this);
            lit = Skins.Of(Surface.Plate, new Color(0.6f, 0.67f, 0.76f), 1.4f, 0.06f, new Color(0.12f, 0.15f, 0.2f));
            hull = Skins.Of(Surface.Plate, new Color(0.24f, 0.28f, 0.35f), 2.4f, 0.08f);
            plate = Skins.Of(Surface.Plate, new Color(0.4f, 0.44f, 0.5f), 1.8f, 0.08f);
            steel = Skins.Of(Surface.Plate, new Color(0.56f, 0.6f, 0.66f), 1.4f, 0.08f);
            iron = Skins.Of(Surface.Plate, new Color(0.09f, 0.095f, 0.11f), 1.6f, 0.04f);
            inside = Skins.Of(Surface.Plate, new Color(0.2f, 0.11f, 0.07f), 1.6f, 0.1f, Heat * 0.5f);
            brass = Skins.Of(Surface.Plate, new Color(0.46f, 0.3f, 0.13f), 1.4f, 0.08f);

            ball = NewNode("Ball");
            face = rest = Quaternion.Euler(9f, 180f, 0f);
            ball.localRotation = rest;
            BuildShip();
            BuildAxle();
            for (int s = 0; s < 2; s++) for (int k = 0; k < Side; k++) BuildLune(s * 2 - 1, k);
            for (int s = 0; s < 2; s++) BuildArm(s);
            BuildSpider();
            track = MirrorTrack.Lay(G.HazardRoot);
            was = CentrePos;
        }

        /// <summary>The gunship inside, bow toward the seam, on a cradle between the axle ends; under its bow the reactor that drives it all.</summary>
        void BuildShip()
        {
            works = Node(ball, "Works");
            Transform c = Node(works, "Cradle");
            if (!Kitbash.Real || !(Fleet.Make(c, "CraizanStar", 2, Livery.Grey, 4.5f, 0.6f) is Transform stock))
            {
                Bit(c, "Hull", Foundry.Hull("mirrorback hull", Rib(-2.2f, 1.3f, 1f, 0.3f), Rib(-1f, 2f, 1.5f, 0.4f), Rib(0.7f, 1.6f, 1.2f, 0.4f), Rib(2.2f, 0.5f, 0.5f, 0.2f)), hull, P(0f, 0.5f, -0.3f));
                for (int s = -1; s <= 1; s += 2) Bit(c, "Nacelle", Turned("mirrorback nacelle", 12, -1.4f, 0f, -1.4f, 0.4f, 0.8f, 0.5f, 1.2f, 0.36f, 1.2f, 0f), plate, P(s * 1.5f, 0.3f, -0.6f));
            }
            else stock.localPosition = P(0f, 0.55f, -0.4f);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(c, "Stay", Foundry.Rod("mirrorback stay" + s, 8, 0.15f, 0.2f, P(s * 0.5f, 0.2f, -1f), P(s * 1.6f, 0.5f, -1.4f), P(s * 2.9f, 0f, -0.5f)), steel);
                Bit(c, "Low stay", Foundry.Rod("mirrorback low stay" + s, 8, 0.13f, 0.17f, P(s * 0.5f, -0.9f, -0.4f), P(s * 1.7f, -0.9f, -0.7f), P(s * 2.9f, -0.1f, -0.2f)), plate);
                Works("SpaceSphinx_MiniEngine", 0.4f).Fill(0.7f, 0.7f, 1.4f).Put(c, P(s * 1.15f, -0.95f, -1.2f));
                Works("VoidWhale_Parts_Pipe", 0.4f).Fill(0.16f, 1.8f, 0.16f).Put(c, P(s * 0.75f, -0.2f, 0.5f), P(0f, 0f, s * 38f));
            }
            Kitbash.Join(c);

            // The drive: a drum in a cage under the bow, its windings the only thing in there that burns.
            Transform d = Node(works, "Drive", P(0f, -0.62f, 1.15f));
            Transform cage = Node(d, "Cage");
            for (int k = 0; k < 8; k++)
            {
                float a = (k + 0.5f) * Mathf.PI / 4f;
                Bit(cage, "Rib", Foundry.Rod("mirrorback cage" + k, 6, 0.1f, 0.06f, Forge.Polar(a, 0.95f, -0.7f), Forge.Polar(a, 0.98f, 0f), Forge.Polar(a, 0.8f, 0.5f), Forge.Polar(a, 0.5f, 0.72f)), k % 2 == 0 ? steel : brass);
            }
            Bit(cage, "Collar", Turned("mirrorback collar", 20, -0.9f, 0.7f, -0.9f, 1.12f, -0.55f, 1.12f, -0.45f, 0.95f, -0.45f, 0.7f), steel);
            Bit(cage, "Muzzle ring", Turned("mirrorback nose ring", 16, 0.58f, 0.36f, 0.58f, 0.56f, 0.8f, 0.5f, 0.8f, 0.36f, 0.58f, 0.36f), steel);
            Bit(cage, "Back", Turned("mirrorback drive back", 16, -1.1f, 0f, -1.1f, 0.6f, -0.8f, 0.78f, -0.7f, 0f), iron);
            Kitbash.Join(cage);
            rotor = new Transform[1];
            heartSeat = rotor[0] = Node(d, "Rotor");
            Heart("Drive", 100, Heat, 0.34f);
            Ride(Core, heartSeat);
            for (int k = 0; k < 5; k++) Lamp(Core.T, Turned("mirrorback winding" + k, 14, -0.08f, 0.46f, -0.05f, 0.7f - Mathf.Abs(k - 1.5f) * 0.06f, 0.05f, 0.7f - Mathf.Abs(k - 1.5f) * 0.06f, 0.08f, 0.46f), P(0f, 0f, -0.44f + k * 0.23f));
            CoreOpen = true;
            Guard(seam, Core);
        }

        /// <summary>The axle the lunes turn on: at each end a journal, a bolted cap and a drive wheel.</summary>
        void BuildAxle()
        {
            Transform t = Node(ball, "Axle");
            for (int s = -1; s <= 1; s += 2)
            {
                Transform e = Node(t, "End", P(s * (Size - 0.32f), 0f, 0f), P(0f, s * 90f, 0f));
                Bit(e, "Journal", Turned("mirrorback journal", 20, -0.5f, 0.3f, -0.5f, 0.66f, -0.1f, 0.74f, 0.22f, 0.74f, 0.32f, 0.62f, 0.32f, 0.4f, 0.24f, 0.36f, 0.24f, 0f), steel);
                Bit(e, "Seal", Turned("mirrorback seal", 20, 0.33f, 0.42f, 0.33f, 0.52f, 0.37f, 0.52f, 0.37f, 0.42f), Look.Glow(Ember, 1.4f));
                for (int k = 0; k < 8; k++) Bit(e, "Bolt", Turned("mirrorback bolt", 6, 0.22f, 0.07f, 0.34f, 0.065f, 0.34f, 0f), iron, Forge.Polar(k * Mathf.PI / 4f, 0.66f, 0f));
                Works("Cylinderical_Joint", 0.4f).Fill(0.7f, 0.7f, 0.7f).Put(e, P(0f, 0f, -0.5f));
            }
            Kitbash.Join(t);
        }

        static Vector3 Dir(float lat, float turn) => new Vector3(Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(turn), Mathf.Cos(lat) * Mathf.Cos(turn));

        /// <summary>One lune's skin, pole to pole, lit as part of a ball and not as a flat strip: outside, or its lining with the edges closed.</summary>
        static Mesh Shell(float r, bool lining) => MeshKit.Keep($"mirrorback lune {r} {lining}", () =>
        {
            const int up = 26, across = 4;
            const float thick = 0.09f;
            var v = new System.Collections.Generic.List<Vector3>();
            var n = new System.Collections.Generic.List<Vector3>();
            var t = new System.Collections.Generic.List<int>();
            float A(int i) => Mathf.Deg2Rad * Mathf.Lerp(-Lat, Lat, i / (float)up);
            float B(int k) => Mathf.Deg2Rad * Mathf.Lerp(-Wide, Wide, k / (float)across) * 0.5f;
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
            {
                int at = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d); n.Add(na); n.Add(nb); n.Add(nc); n.Add(nd);
                bool turn = Vector3.Dot(Vector3.Cross(b - a, c - a), na) < 0f;
                t.AddRange(turn ? new[] { at, at + 2, at + 1, at, at + 3, at + 2 } : new[] { at, at + 1, at + 2, at, at + 2, at + 3 });
            }
            for (int i = 0; i < up; i++)
            {
                for (int k = 0; k < across; k++)
                {
                    Vector3 a = Dir(A(i), B(k)), b = Dir(A(i), B(k + 1)), c = Dir(A(i + 1), B(k + 1)), d = Dir(A(i + 1), B(k));
                    if (lining) Face(a * (r - thick), b * (r - thick), c * (r - thick), d * (r - thick), -a, -b, -c, -d);
                    else Face(a * r, b * r, c * r, d * r, a, b, c, d);
                }
                if (!lining) continue;
                for (int e = 0; e <= across; e += across)
                {
                    Vector3 a = Dir(A(i), B(e)), b = Dir(A(i + 1), B(e)), way = Vector3.Cross(b - a, a).normalized;
                    if (Vector3.Dot(way, Dir((A(i) + A(i + 1)) * 0.5f, B(e == 0 ? across : 0)) - a) > 0f) way = -way;
                    Face(a * r, b * r, b * (r - thick), a * (r - thick), way, way, way, way);
                }
            }
            var m = new Mesh { name = "lune" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        });

        /// <summary>A raised lip along one edge of a lune.</summary>
        static Mesh Lip(string key, float r, float edge, float thick) => Foundry.Rod("mirrorback lip " + key, 5, thick, thick, System.Array.ConvertAll(new[] { -80f, -66f, -52f, -38f, -24f, -8f, 8f, 24f, 38f, 52f, 66f, 80f }, a => Dir(a * Mathf.Deg2Rad, edge * Mathf.Deg2Rad) * r));

        /// <summary>k counts from the seam: each lies a hair under the one before it, so that they can stack.</summary>
        void BuildLune(int sign, int k)
        {
            float r = Size - 0.013f * k;
            Transform t = Node(ball, "Lune");
            Bit(t, "Shell", Shell(r, false), mirror);
            Bit(t, "Lining", Shell(r, true), inside);
            // Its front edge has a rolled lip, polished by the one that slides over it; on the first of each side that lip is the seam, and hot.
            Bit(t, "Lip", Lip(k + "a" + sign, r - 0.02f, sign * Wide * 0.5f, k % 4 == 0 ? 0.045f : 0.026f), k == 0 ? brass : lit);
            if (k == 0) Bit(t, "Seam", Lip("hot" + sign, r - 0.07f, sign * (Wide * 0.5f + 0.7f), 0.045f), Look.Glow(Heat, 2.2f));
            for (int e = -1; e <= 1; e += 2)
                Bit(t, "Knuckle", MeshKit.Box(P(0.12f, 0.34f, 0.34f)), k % 2 == 0 ? steel : iron, P(e * (Size - 0.42f), 0f, 0.62f));
            lunes[(sign + 1) / 2 * Side + k] = new Lune { T = t, Sign = sign, Back = k, Turn = new Skeleton.Spring { At = Rest(k, Shut) } };
        }

        /// <summary>How far round from the seam's line the middle of the k-th lune stands, with the gap so many degrees each way.</summary>
        static float Rest(float k, float gap) => gap + (180f - gap) * (k + 0.5f) / Side;

        void BuildArm(int i)
        {
            float s = i * 2 - 1;
            Arm a = arms[i] = new Arm { Sign = s };
            const float L = 1.95f;
            Transform upper = Node(ball, "Upper arm", P(s * 1.05f, -0.3f, 0.95f)), lower = Node(upper, "Forearm", P(0f, 0f, L)), hand = Node(lower, "Hand", P(0f, 0f, L));
            Of("Cylinderical_Joint", steel).Fill(0.7f, 0.7f, 0.7f).Put(upper);
            Of("ProtonLegacy_Arm", plate).Fill(0.6f, 0.66f, L).Mirror(s < 0f).Put(upper, P(0f, 0f, L * 0.5f));
            Of("SpaceExcalibur_Armor_02", hull).Fill(0.16f, 0.62f, 1.3f).Mirror(s < 0f).Put(upper, P(s * 0.36f, 0.05f, L * 0.5f));
            Of("Cylinderical_Joint", steel).Fill(0.6f, 0.7f, 0.6f).Put(lower);
            Of("StriderOx_Arm", hull).Fill(0.52f, 0.56f, L).Mirror(s < 0f).Put(lower, P(0f, 0f, L * 0.5f));
            for (int k = -1; k <= 1; k += 2) Works("VoidWhale_Parts_Pipe", 0.4f).Fill(0.1f, L * 0.8f, 0.1f).Put(lower, P(k * 0.2f, -0.3f, L * 0.5f), P(90f, 0f, 0f));
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            a.Limb = Bones.Arm(upper, lower, hand, 1.5f, 0.75f);
            a.Limb.Elbow = P(s * 0.4f, 0.6f, 0.4f);
            Ram(Bones, upper, P(0f, 0.42f, 0.5f), lower, P(0f, 0.36f, 0.7f), 1.3f, 0.09f, plate, steel);

            a.Gimbal = Node(hand, "Gimbal");
            Transform mount = Node(a.Gimbal, "Mount"), barrel = Node(mount, "Guns", P(0f, 0f, 0.1f));
            Works("Bridge_TurretRotator", 0.4f).Fill(0.8f, 0.8f, 0.8f).Put(mount);
            Kitbash.Join(mount, barrel);
            Of("GalacticLeopard_Parts_Turret", plate).Fill(0.85f, 0.6f, 1f).Put(barrel);
            Of("SpaceExcalibur_Armor_01", hull).Fill(0.16f, 0.8f, 1.2f).Mirror(s < 0f).Put(barrel, P(s * 0.52f, 0f, 0.1f));
            for (int k = -1; k <= 1; k += 2)
            {
                Bit(barrel, "Barrel", Turned("mirrorback gun", 10, 0f, 0f, 0f, 0.15f, 0.7f, 0.15f, 0.75f, 0.1f, 1.45f, 0.1f, 1.47f, 0.16f, 1.8f, 0.16f, 1.82f, 0.12f, 1.82f, 0.07f, 1.5f, 0.06f, 1.5f, 0f), steel, P(k * 0.2f, 0f, 0.3f));
                Bit(barrel, "Jacket", Turned("mirrorback jacket", 8, 0.85f, 0.11f, 0.88f, 0.17f, 1.3f, 0.17f, 1.33f, 0.11f), brass, P(k * 0.2f, 0f, 0.3f));
            }
            Kitbash.Join(barrel);
            a.Muzzle = Node(barrel, "Muzzle", P(0f, 0f, 2.15f));
            a.Gun = Bones.Gun(mount, barrel, 80f, 60f, 60f, 200f);
        }

        // ---------------------------------------------------------------- how it moves

        bool Rolling => carom != null && !carom.Dead && !dying;

        protected override void Pose(float dt)
        {
            if (Rolling) Follow(dt);
            else if (Form == 1 || !dying)
            {
                // Laid back a little, and it nods to where you are, no more than that.
                Vector3 look = PlayerReady ? Tunnel.Ring(G.Player.Angle) : Vector3.zero;
                face = rest * Quaternion.Euler(look.y * 0.8f, look.x * -0.8f, 0f);
                if (Form == 2) face = Quaternion.Euler(0f, 0f, heading * Mathf.Rad2Deg) * face;
                ball.localRotation = Quaternion.Slerp(ball.localRotation, face, 1f - Mathf.Exp(-dt * 4.5f));
                gapeNow = gape;
            }
            was = CentrePos;
            foreach (Lune l in lunes)
            {
                if (l.Gone) continue;
                // The ones at the seam go first, and those they push up behind them after.
                l.Turn.Tick(Rest(l.Back, gapeNow), Mathf.Lerp(3.4f, 1.9f, l.Back / Side) * hurry, 0.82f, dt);
                l.T.localRotation = Quaternion.AngleAxis(l.Sign * l.Turn.At, Vector3.right);
            }
            spun = Mathf.Repeat(spun + dt * (gapeNow > 5f ? 260f : 700f), 360f);
            rotor[0].localRotation = Quaternion.Euler(0f, 0f, spun);
            if (Form == 2) { PoseSpider(dt); return; }
            foreach (Arm a in arms)
            {
                Vector3 folded = P(a.Sign * 0.75f, -1.1f, 1.35f), spread = P(a.Sign * 4.35f, -0.35f + 0.16f * Mathf.Sin(FightTime * 0.9f + a.Sign), 1.85f);
                float mid = 4f * armsOut * (1f - armsOut);
                a.Limb.Reach = Vector3.Lerp(folded, spread, armsOut) + P(0f, 0f, 1.1f * mid);     // out through the front, then to the side
                a.Gimbal.rotation = ball.rotation;
                if (!a.Gun.Limp) a.Gun.Track(PlayerReady && armsOut > 0.8f ? G.Player.Position : a.Gimbal.position + ball.forward * 9f);
            }
        }
        float gapeNow = Shut;

        /// <summary>It is where the carom says it is: turning as a ball that size would, and square on to you for as long as it rests on the wall.</summary>
        void Follow(float dt)
        {
            Vector3 at = carom.Now, go = at - was;
            float flat = new Vector2(at.x, at.y).magnitude;
            CurrentZ = at.z;
            BodyOut = flat / Mathf.Max(0.5f, Tunnel.ConeRadius(at.z));
            if (flat > 0.05f) BodyAngle = Mathf.Atan2(at.y, at.x);
            track.Light(carom.Next, carom.NextAngle, carom.Soon01);
            bool rests = carom.Resting;
            gapeNow = rests ? Gape : Shut;
            hurry = rests ? 3.2f : 2.4f;
            if (rests)
            {
                Vector3 to = (PlayerReady ? G.Player.Position : Vector3.zero) + Vector3.back * 6f - at;
                ball.rotation = Quaternion.Slerp(ball.rotation, Quaternion.LookRotation(to, Vector3.up), 1f - Mathf.Exp(-dt * 16f));
            }
            else if (go.sqrMagnitude > 0.00001f)
            {
                Vector3 axle = Vector3.Cross(go, Vector3.forward);
                if (axle.sqrMagnitude < 0.0001f) axle = Vector3.right;
                ball.rotation = Quaternion.AngleAxis(go.magnitude / Size * Mathf.Rad2Deg, -axle.normalized) * ball.rotation;
            }
        }

        /// <summary>It strikes the track: every lune rings, and the seam springs.</summary>
        void OnContact(Vector3 at, float hoop)
        {
            track.Struck(hoop);
            foreach (Lune l in lunes) l.Turn.Speed += Random.Range(40f, 130f) * (1f - l.Back / Side);
            seam.Show(carom.Dwell + 0.25f);
            Effects.I.Sparks(at, Heat, 12);
            Effects.I.Burst(at, Heat, 0.9f, 8, false);
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.4f);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.55f);
            Juice.I.Shake(0.3f);
        }

        protected override void OnHalved()
        {
            // The gun on one side is shot off its wrist; the other fires quicker for it.
            Arm a = arms[1];
            Effects.I.Burst(a.Gimbal.position, Heat, 1.4f, 14, false);
            if (armsOut > 0.5f) Bones.Shed(a.Gimbal, P(-3f, 2f, -4f)); else a.Gimbal.gameObject.SetActive(false);
            a.Gun.Limp = true;
            lostGun = true;
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.8f);
            Bones.Jolt(1.2f);
        }
        bool lostGun;

        // ---------------------------------------------------------------- what it does

        IEnumerator Shape(float gap, float reach, float seconds)
        {
            float from = armsOut, was = gape;
            hurry = 1f;
            // The arms wait for the shell on the way out, and the shell for the arms on the way in.
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / seconds;
                bool opening = gap > was;
                gape = opening || t > 0.55f ? gap : was;
                armsOut = Mathf.Lerp(from, reach, Tunnel.EaseInOut(Mathf.Clamp01(opening ? t * 1.8f - 0.8f : t * 1.7f)));
                yield return null;
            }
            armsOut = reach;
            gape = gap;
        }

        /// <summary>Shut, it goes from wall to wall: down the three hoops to yours, as often as asked there, and back up. The first two places tell the angle.</summary>
        IEnumerator Bounce(int atRing)
        {
            Warn();
            yield return Shape(Shut, 0f, 0.7f);
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.4f);
            float step = Random.Range(1.85f, 2.5f) * (Random.value < 0.5f ? 1f : -1f);
            // Aimed so that it would land on you third, where you are now.
            float first = (PlayerReady ? G.Player.Angle : 0f) - 2f * step;
            G.AddHazard(carom = Carom.Throw(G.HazardRoot, CentrePos, first, step, atRing, Halved ? 0.62f : 0.72f, Halved ? 0.36f : 0.44f, Heat, OnContact));
            yield return Until(carom);
            carom = null;
            track.Light(-1f, 0f, 0f);
            BodyOut = 0f;
            CurrentZ = Z;
        }

        IEnumerator Guns()
        {
            yield return Shape(Open, 1f, 1.1f);
            seam.Show(Halved ? 4.4f : 5.2f);
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.6f);
            for (int i = 0; i < (Halved ? 3 : 4); i++)
            {
                Arm a = lostGun ? arms[0] : arms[i % 2];
                yield return AimedBurst(() => { a.Gun.Fire(0.22f); a.Limb.Kick(P(0f, 0.6f, -2.4f)); return a.Muzzle.position; }, Halved ? 5 : 4, 0.13f, 20f);
                yield return Wait(0.42f);
                if (i % 2 == 1) yield return RingVolley(Halved ? 20 : 16, 74f, 13f);
            }
            yield return Wait(0.5f);
        }

        /// <summary>The seam opens a hand's breadth and what is inside comes out of it, swinging round after you.</summary>
        IEnumerator Vent()
        {
            yield return Shape(Gape, 0f, 0.6f);
            seam.Show(3.4f);
            float way = Random.value < 0.5f ? 1f : -1f, at = PlayerReady ? G.Player.Angle : 0f;
            yield return Until(Cone(at - way * 1.6f, 0.3f, way * (Halved ? 1.35f : 1.1f), 2.4f, Heat, 1f));
        }

        protected override IEnumerator Round()
        {
            yield return Guns();
            yield return Bounce(Halved ? 2 : 1);
            yield return Wait(0.3f);
            yield return Vent();
            yield return Bounce(Halved ? 3 : 2);
            yield return Wait(0.4f);
        }

        /// <summary>It stays out at the ring for five, round by the same angle every time.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.7f);
            yield return Bounce(5);
            yield return Wait(0.5f);
        }

        /// <summary>It shuts once more, and can't hold it: the seam runs right round, the lunes fall away from it two by two, and there is only heat inside.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            if (Form == 2) { yield return DieBare(); yield break; }
            if (carom != null) carom.Remove();
            track.Leave();
            float z = CurrentZ, o = BodyOut;
            gape = Shut;
            hurry = 1.4f;
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / 1f;
                armsOut = Mathf.Max(0f, armsOut - Time.deltaTime * 1.8f);
                CurrentZ = Mathf.Lerp(z, Z, Tunnel.EaseInOut(t));
                BodyOut = Mathf.Lerp(o, 0f, Tunnel.EaseInOut(t));
                yield return null;
            }
            Transform crack = Node(ball, "Crack");
            for (int s = -1; s <= 1; s += 2) Bit(crack, "Heat", Lip("hot" + s, Size + 0.02f, s * (Wide * 0.5f + 0.7f), 0.09f), Look.Glow(Heat, 3f), Vector3.zero, P(s * 6f, 0f, 0f));
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.3f);
            for (int k = 0; k < 4; k++) { gape = k % 2 == 0 ? 9f : Shut; Effects.I.Sparks(CentrePos + Random.onUnitSphere * Size, Heat, 8); Juice.I.Shake(0.15f); yield return Wait(0.18f); }
            Destroy(crack.gameObject);
            for (int k = 0; k < Side; k++)
            {
                for (int s = 0; s < 2; s++)
                {
                    Lune l = lunes[s * Side + k];
                    l.Gone = true;
                    Vector3 way = l.T.forward;
                    Bones.Shed(l.T, way * Random.Range(2.5f, 4.5f) + P(0f, -1.5f, -1f), 3f);
                }
                if (k % 3 == 0) { AudioHub.I.Play(Sfx.Hit, 0.5f, 0.5f + 0.03f * k); Effects.I.Sparks(CentrePos + Random.onUnitSphere * Size, Heat, 5); }
                yield return Wait(Mathf.Lerp(0.13f, 0.035f, k / (float)Side));
            }
            foreach (Arm a in arms) a.Limb.Limp = a.Gun.Limp = true;
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                // Bare in the open, running faster and faster with nothing to hold it.
                spun += Time.deltaTime * 1500f * t;
                heartSeat.localScale = Vector3.one * (1f + 0.35f * t);
                if (Random.value < 0.4f) Effects.I.Sparks(heartSeat.position, Heat, 3);
                yield return null;
            }
            Blast(5.5f);
        }
    }

    /// <summary>
    /// Mirrorback's run from wall to wall (RSG-T139). A ball in a round lane leaves each bounce at the angle it struck, so every place it
    /// touches is the same step round from the last. The hazard owns the path and the boss follows it: what kills is the ball you see.
    /// </summary>
    public sealed class Carom : Standing
    {
        struct Touch { public Vector3 At; public float Angle, In, Out, Hoop; }

        Touch[] touch;
        MeshRenderer[] marks;
        Vector3 home;
        Color color;
        float end;
        int done;
        System.Action<Vector3, float> land;
        public float Dwell { get; private set; }

        /// <summary>The first place it touches, the step round to each next, and how many of them are level with the ship.</summary>
        public static Carom Throw(Transform parent, Vector3 home, float first, float step, int atRing, float fly, float dwell, Color color, System.Action<Vector3, float> land)
        {
            const float back = 1.2f;
            float run = 0.95f;
            var t = new Touch[atRing + 3];
            for (int i = 0; i < t.Length; i++)
            {
                float hoop = i == 0 ? Mirrorback.HoopAt[0] : i == 1 || i == t.Length - 1 ? Mirrorback.HoopAt[1] : Mirrorback.HoopAt[2], a = Tunnel.Wrap(first + step * i);
                t[i] = new Touch { Angle = a, At = Tunnel.Point(a, hoop, Mirrorback.Track), Hoop = hoop, In = run, Out = run + dwell };
                run += dwell + fly;
            }
            float over = t[t.Length - 1].Out + back;
            Carom c = New<Carom>(parent, "Carom", t[0].In, over - t[0].In, true);
            c.touch = t; c.home = home; c.color = color; c.Dwell = dwell; c.end = over; c.land = land;
            c.marks = new MeshRenderer[t.Length];
            for (int i = 0; i < t.Length; i++) if (t[i].Hoop == 0f) c.marks[i] = Mark(c.transform, t[i].Angle, 0.46f);
            c.Draw(0f);
            return c;
        }

        protected override float LiveFrom => 0f;

        Vector3 At(float t)
        {
            if (t <= touch[0].In) return Vector3.Lerp(home, touch[0].At, Mathf.Pow(Mathf.Clamp01(t / touch[0].In), 1.7f));
            for (int i = 0; i < touch.Length; i++)
            {
                if (t <= touch[i].Out) return touch[i].At;
                if (i + 1 < touch.Length && t < touch[i + 1].In) return Vector3.Lerp(touch[i].At, touch[i + 1].At, (t - touch[i].Out) / (touch[i + 1].In - touch[i].Out));
            }
            float last = touch[touch.Length - 1].Out;
            return Vector3.Lerp(touch[touch.Length - 1].At, home, Tunnel.EaseInOut(Mathf.Clamp01((t - last) / (end - last))));
        }

        int Coming { get { for (int i = 0; i < touch.Length; i++) if (Age < touch[i].In) return i; return -1; } }
        public Vector3 Now => At(Age);
        public bool Resting { get { foreach (Touch t in touch) if (Age >= t.In && Age < t.Out) return true; return false; } }
        /// <summary>Which hoop it is making for, by its depth, or -1.</summary>
        public float Next => Coming < 0 ? -1f : touch[Coming].Hoop;
        public float NextAngle => Coming < 0 ? 0f : touch[Coming].Angle;
        public float Soon01 { get { int i = Coming; if (i < 0) return 0f; float from = i == 0 ? 0f : touch[i - 1].In; return Mathf.Clamp01((Age - from) / (touch[i].In - from)); } }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            Vector3 c = At(at);
            Vector2 d = p * Tunnel.RingRadius - (Vector2)c;
            float reach = Mirrorback.Size + hull * Tunnel.RingRadius;
            return d.sqrMagnitude + c.z * c.z < reach * reach;
        }

        protected override void Draw(float dt)
        {
            while (done < touch.Length && Age >= touch[done].In)
            {
                Vector3 at = touch[done].At, wall = at + (Vector3)Tunnel.Ring(touch[done].Angle).normalized * Mirrorback.Size;
                land?.Invoke(wall, touch[done].Hoop);
                done++;
            }
            for (int i = 0; i < marks.Length; i++)
            {
                if (marks[i] == null) continue;
                float from = i == 0 ? 0f : touch[i - 1].In, u = (Age - from) / (touch[i].In - from);
                marks[i].enabled = u > 0f && u < 1f && Mathf.Repeat(Age * Mathf.Lerp(4f, 11f, u), 1f) < 0.6f;
            }
        }
    }

    /// <summary>
    /// The three hoops of race Mirrorback brings with it, flying in line down the lane on their own thrusters: what it bounces off. They stand
    /// outside anywhere the ship can be, and a row of lamps round each shows where it will strike next.
    /// </summary>
    public sealed class MirrorTrack : MonoBehaviour
    {
        const int Lamps = 20;
        sealed class Hoop { public Transform T; public MeshRenderer[] Lamp = new MeshRenderer[Lamps]; public float Z; public Skeleton.Spring Ring; }
        readonly Hoop[] hoops = new Hoop[3];
        Material dark, near, far;
        float age, left = -1f, blink, next = -1f, at, soon;

        public static MirrorTrack Lay(Transform parent)
        {
            var t = new GameObject("Mirrorback's track").AddComponent<MirrorTrack>();
            t.transform.SetParent(parent, false);
            t.Build();
            return t;
        }

        void Build()
        {
            Material steel = Skins.Of(Surface.Plate, new Color(0.36f, 0.4f, 0.46f), 3f, 0.07f), brass = Skins.Of(Surface.Plate, new Color(0.42f, 0.27f, 0.12f), 2f, 0.07f), iron = Skins.Of(Surface.Plate, new Color(0.1f, 0.105f, 0.12f), 2f, 0.04f);
            dark = Look.Lit(new Color(0.06f, 0.04f, 0.03f)); near = Look.Glow(new Color(1f, 0.42f, 0.08f), 2.8f); far = Look.Glow(new Color(1f, 0.42f, 0.08f), 0.8f);
            for (int i = 0; i < 3; i++)
            {
                Hoop h = hoops[i] = new Hoop { Z = Mirrorback.HoopAt[i], T = Node(transform, "Hoop") };
                float r = Tunnel.ConeRadius(h.Z) * Mirrorback.Track + Mirrorback.Size + 0.12f;
                Transform b = Node(h.T, "Race");
                Bit(b, "Channel", Turned("mirror hoop" + i, 56, -0.75f, r + 0.4f, -0.75f, r + 1.15f, 0.75f, r + 1.15f, 0.75f, r + 0.4f, 0.4f, r, -0.4f, r, -0.75f, r + 0.4f), steel);
                Bit(b, "Band", Turned("mirror hoop band" + i, 56, -0.3f, r + 1.1f, -0.3f, r + 1.4f, 0.3f, r + 1.4f, 0.3f, r + 1.1f), brass);
                for (int k = 0; k < 10; k++)
                {
                    float a = (k + 0.5f) * Tunnel.TwoPi / 10f;
                    Transform j = Node(b, "Joint", Forge.Polar(a, r + 0.75f, 0f), P(0f, 0f, a * Mathf.Rad2Deg - 90f));
                    Of("VoidWhale_Parts_Buffer", iron).Fill(1.5f, 1.3f, 1.8f).Put(j, P(0f, 0.2f, 0f));
                    if (k % 5 != 1) continue;
                    Works("SpaceSphinx_MiniEngine", 0.42f).Fill(1.1f, 1.1f, 2.6f).Put(j, P(0f, 1.3f, 0.3f), P(0f, 180f, 0f));
                    Exhaust.Make(h.T, 0.4f, 3f, new Color(0.45f, 0.7f, 1f), Forge.Polar(a, r + 2.05f, -1f), Quaternion.identity);
                }
                Kitbash.Join(b);
                for (int k = 0; k < Lamps; k++)
                {
                    float a = k * Tunnel.TwoPi / Lamps;
                    h.Lamp[k] = Bit(h.T, "Lamp", MeshKit.Box(P(1.1f, 0.12f, 0.12f)), dark, Forge.Polar(a, r + 0.62f, -0.82f), P(0f, 0f, a * Mathf.Rad2Deg - 90f)).GetComponent<MeshRenderer>();
                }
                h.T.localPosition = Vector3.forward * 170f;
            }
        }

        /// <summary>Where it will strike: the hoop by its depth, the angle, and how soon, 0 to 1. A depth below 0 is nowhere.</summary>
        public void Light(float hoop, float angle, float soon01) { next = hoop; at = angle; soon = soon01; }
        public void Struck(float hoop) { foreach (Hoop h in hoops) if (h.Z == hoop) h.Ring.Speed += 26f; }
        public void Leave() { if (left < 0f) left = 0f; next = -1f; }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (left >= 0f) left += dt;
            blink += dt * Mathf.Lerp(4f, 11f, soon);
            for (int i = 0; i < 3; i++)
            {
                Hoop h = hoops[i];
                // In from ahead one after another; at the end they fall behind you.
                float u = Mathf.Clamp01((age - 0.5f * (2 - i)) / 2.6f), gone = Mathf.Max(0f, left - 0.25f * (2 - i));
                h.Ring.Tick(0f, 5f, 0.18f, dt);
                h.T.localPosition = new Vector3(0f, h.Ring.At * 0.12f, Mathf.Lerp(170f, h.Z, Tunnel.EaseOut(u)) - 13f * gone * gone);
                for (int k = 0; k < Lamps; k++)
                {
                    float d = Mathf.Abs(Tunnel.Delta(k * Tunnel.TwoPi / Lamps, at));
                    h.Lamp[k].sharedMaterial = h.Z != next || d > 0.5f ? dark : Mathf.Repeat(blink, 1f) < 0.6f ? near : far;
                }
            }
            if (left > 4f) Destroy(gameObject);
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }
}
