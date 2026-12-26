using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The ship graveyard (RSG-T63): what the Glass Front battle left behind, met again on the way back out to
    /// space. The hulks are both empires' ships broken - crimson wedges and azure darts torn in half, long capital
    /// hulls with their spines snapped, most ports dead and a few still flickering, fires and sparks at the
    /// broken ends. Debris tumbles everywhere; now and then two big plates drift into each other and throw
    /// sparks; automated turrets left on the wrecks still swivel and trade bolts. All scenery: nothing collides,
    /// nothing can be shot, and it keeps out of the middle of the view. Positions are kept straight and drawn
    /// through the rail's bend; the rail may run backwards, so everything recycles at whichever end it leaves.
    /// While shown it owns the fog and the camera background (dark space with a faint nebula tint).
    /// </summary>
    public sealed class Graveyard : MonoBehaviour
    {
        const int CapitalCount = 6;
        const int FighterCount = 9;
        const int DebrisCount = 64;
        const int PairCount = 3;
        const int TurretCount = 6;
        const int BoltCount = 24;
        const float ClearRadius = 16f;
        const float FarMin = 145f, FarMax = 185f, NearMin = -12f, NearMax = 4f;
        const float BackLimit = Tunnel.CameraZ - 14f, FrontLimit = 195f;

        static readonly Color Crimson = new Color(1f, 0.28f, 0.22f);
        static readonly Color Azure = new Color(0.3f, 0.8f, 1f);
        static readonly Color CrimsonHull = new Color(0.36f, 0.17f, 0.17f);
        static readonly Color AzureHull = new Color(0.2f, 0.28f, 0.4f);
        static readonly Color Metal = new Color(0.32f, 0.31f, 0.34f);
        static readonly Color FireColor = new Color(1f, 0.5f, 0.15f);
        static readonly Color SparkColor = new Color(1f, 0.8f, 0.45f);
        static readonly Color FogColor = new Color(0.045f, 0.03f, 0.07f);
        static readonly Color Background = new Color(0.016f, 0.01f, 0.03f);

        sealed class Hulk
        {
            public Transform T;
            public Vector3 Pos, Vel, Spin;
            public bool Capital;
            public Transform Fire;
            public MeshRenderer[] Ports;
            public Vector3 BrokenEnd;       // local: where it sparks
            public float SparkIn, Phase;
        }

        sealed class Chunk
        {
            public Transform T;
            public Vector3 Pos, Vel, Spin;
        }

        /// <summary>Two big plates drifting into each other; after the hit they tumble apart.</summary>
        sealed class Pair
        {
            public Transform A, B;
            public Vector3 Centre, Axis, VelA, VelB, SpinA, SpinB;
            public float Gap, Closing;
            public bool Hit;
        }

        sealed class Turret
        {
            public Transform T, Head;
            public Vector3 Pos;
            public float FireIn;
        }

        sealed class Bolt
        {
            public Transform T;
            public Vector3 Pos, Dir;
            public float Left;
            public bool Live;
        }

        Railscape rail;
        Hulk[] hulks;
        Chunk[] debris;
        Pair[] pairs;
        Turret[] turrets;
        Bolt[] bolts;
        float clock, sign = 1f;

        public void Init(Railscape rail)
        {
            this.rail = rail;
            hulks = new Hulk[CapitalCount + FighterCount];
            for (int i = 0; i < hulks.Length; i++)
            {
                bool capital = i < CapitalCount;
                hulks[i] = capital ? BuildCapital(i) : BuildFighter(i);
                PlaceHulk(hulks[i], Random.Range(5f, FarMax));
            }

            Mesh box = MeshKit.Box(Vector3.one);
            debris = new Chunk[DebrisCount];
            for (int i = 0; i < DebrisCount; i++)
            {
                int k = i % 4;
                Color c = k == 0 ? CrimsonHull : k == 1 ? AzureHull : Metal;
                GameObject go = MeshKit.Make("Debris", box, Skins.Of(Surface.Plate, Shade(c), 2.5f), transform);
                // Plates, girders and lumps of hull.
                go.transform.localScale = k == 3 ? new Vector3(0.12f, Random.Range(1.5f, 3.5f), 0.12f)
                    : new Vector3(Random.Range(0.4f, 2.2f), Random.Range(0.3f, 1.4f), Random.Range(0.05f, 0.25f));
                debris[i] = new Chunk { T = go.transform };
                PlaceChunk(debris[i], Random.Range(5f, FarMax));
            }

            pairs = new Pair[PairCount];
            for (int i = 0; i < PairCount; i++)
            {
                var p = new Pair
                {
                    A = MeshKit.Make("Collider A", box, Skins.Of(Surface.Plate, i % 2 == 0 ? CrimsonHull : Metal, 5f), transform).transform,
                    B = MeshKit.Make("Collider B", box, Skins.Of(Surface.Plate, i % 2 == 0 ? Metal : AzureHull, 5f), transform).transform
                };
                p.A.localScale = new Vector3(3.2f, 1.6f, 0.3f);
                p.B.localScale = new Vector3(2.6f, 2f, 0.35f);
                pairs[i] = p;
                PlacePair(p, Random.Range(40f, FarMax));
            }

            turrets = new Turret[TurretCount];
            for (int i = 0; i < TurretCount; i++)
            {
                var root = new GameObject("Turret").transform;
                root.SetParent(transform, false);
                MeshKit.Child(root, "Base", MeshKit.Box(new Vector3(2.2f, 0.5f, 2.2f)), Look.Lit(Metal), Vector3.zero, Vector3.zero);
                Transform head = new GameObject("Head").transform;
                head.SetParent(root, false);
                head.localPosition = new Vector3(0f, 0.6f, 0f);
                MeshKit.Child(head, "Dome", MeshKit.Ico(0.7f, 0, 0.1f, i % 6), Look.Lit(i % 2 == 0 ? CrimsonHull : AzureHull, 0.2f), Vector3.zero, Vector3.zero);
                MeshKit.Child(head, "Barrel", MeshKit.Box(new Vector3(0.18f, 0.18f, 1.8f)), Look.Lit(Metal), new Vector3(0f, 0.1f, 1f), Vector3.zero);
                MeshKit.Child(head, "Eye", MeshKit.Octa(0.15f, 0.15f, 0.1f), Look.Glow(Look.Danger, 3f), new Vector3(0f, 0.35f, 0.5f), Vector3.zero);
                turrets[i] = new Turret { T = root, Head = head, FireIn = Random.Range(0.5f, 2f) };
                PlaceTurret(i, Random.Range(10f, FarMax), true);
            }

            bolts = new Bolt[BoltCount];
            for (int i = 0; i < BoltCount; i++)
            {
                GameObject go = Blaze.Shot(transform, "Bolt", i % 2 == 0 ? Crimson : Azure, 0.12f, 7f, 0f).gameObject;
                go.SetActive(false);
                bolts[i] = new Bolt { T = go.transform };
            }
            Show(false);
        }

        // ---------------------------------------------------------------- building

        Hulk BuildCapital(int i)
        {
            bool crimson = i % 2 == 0;
            Color hull = crimson ? CrimsonHull : AzureHull, trim = crimson ? Crimson : Azure;
            var root = new GameObject("Capital Wreck").transform;
            root.SetParent(transform, false);
            float len = Random.Range(20f, 34f);
            // A real warship, dead (RSG-T175): its paint burnt, adrift on its side, a fire still going where it broke.
            len *= 1.7f;
            Transform wreck = Fleet.Make(root, i % 3 == 2 ? "CraizanStar" : crimson ? "VoidWhale" : "GalacticLeopard", i * 5 + 1, crimson ? Livery.Red : Livery.Blue, len, 0f);
            if (wreck != null)
            {
                wreck.localRotation = Quaternion.Euler(Random.Range(-14f, 14f), Random.Range(-20f, 20f), Random.Range(-70f, 70f));
                var lit = new MeshRenderer[2];
                for (int k = 0; k < 2; k++) lit[k] = MeshKit.Child(root, "Port", MeshKit.Box(new Vector3(2.4f, 0.25f, 0.25f)), Look.Glow(trim, 1.6f), new Vector3(0f, 1.6f, len * (0.12f - 0.3f * k)), Vector3.zero).GetComponent<MeshRenderer>();
                Vector3 hole = new Vector3(0f, 1.5f, len * 0.06f);
                Transform blaze = MeshKit.Child(root, "Fire", MeshKit.Octa(0.9f, 0.9f, 1.4f), Look.Glow(FireColor, 2.4f), hole, Vector3.zero).transform;
                return new Hulk { T = root, Capital = true, Ports = lit, BrokenEnd = hole, Fire = blaze, Phase = Random.value * 10f };
            }
            len /= 1.7f;
            // The hull snapped near the middle: two sections knocked out of line, a bare spine between them.
            float cut = len * Random.Range(0.35f, 0.55f);
            MeshKit.Child(root, "Fore", MeshKit.Box(new Vector3(5f, 3.2f, cut)), Look.Lit(hull), new Vector3(0f, 0f, len * 0.5f - cut * 0.5f), new Vector3(0f, 6f, 4f));
            MeshKit.Child(root, "Aft", MeshKit.Box(new Vector3(5f, 3.2f, len - cut - 3f)), Look.Lit(hull), new Vector3(0.8f, -0.6f, -len * 0.5f + (len - cut - 3f) * 0.5f), new Vector3(3f, -9f, -7f));
            MeshKit.Child(root, "Spine", MeshKit.Box(new Vector3(0.5f, 0.5f, 5f)), Look.Lit(Metal), new Vector3(0.4f, -0.2f, len * 0.5f - cut - 1.2f), new Vector3(10f, 12f, 0f));
            MeshKit.Child(root, "Prow", MeshKit.Pyramid(4, 3.4f, 7f), Look.Lit(hull), new Vector3(0f, 0f, len * 0.5f), new Vector3(90f, 45f, 0f));
            MeshKit.Child(root, "Tower", MeshKit.Box(new Vector3(2f, 3f, 3.5f)), Look.Lit(hull * 1.2f), new Vector3(0.8f, 2.6f, -len * 0.25f), new Vector3(0f, 0f, -22f));
            // Ports: most dark, a few still lit and flickering.
            var ports = new MeshRenderer[4];
            for (int k = 0; k < ports.Length; k++)
            {
                bool forward = k < 2;
                float zz = forward ? len * 0.5f - cut * (0.25f + k * 0.4f) : -len * 0.5f + (k - 1.5f) * 3.2f;
                ports[k] = MeshKit.Child(root, "Port", MeshKit.Box(new Vector3(5.2f, 0.3f, 1f)), Look.Glow(trim, 1.6f), new Vector3(forward ? 0f : 0.8f, 0.2f, zz), Vector3.zero).GetComponent<MeshRenderer>();
            }
            Vector3 end = new Vector3(0.4f, -0.2f, len * 0.5f - cut - 0.5f);
            Transform fire = MeshKit.Child(root, "Fire", MeshKit.Octa(0.9f, 0.9f, 1.4f), Look.Glow(FireColor, 2.4f), end + new Vector3(0f, 1.2f, 0f), Vector3.zero).transform;
            return new Hulk { T = root, Capital = true, Ports = ports, BrokenEnd = end, Fire = fire, Phase = Random.value * 10f };
        }

        Hulk BuildFighter(int i)
        {
            bool crimson = i % 2 == 0;
            Color hull = crimson ? CrimsonHull : AzureHull, trim = crimson ? Crimson : Azure;
            var root = new GameObject("Fighter Wreck").transform;
            root.SetParent(transform, false);
            float s = Random.Range(1.4f, 2.2f);
            Transform dead = Fleet.Make(root, crimson ? (i % 4 == 0 ? "NightAye" : "GalaxyRaptor") : (i % 4 == 1 ? "StarSparrow" : "HyperFalcon"), i * 3, crimson ? Livery.Red : Livery.Blue, s * 3f, 0f);
            if (dead != null) dead.localRotation = Random.rotation;
            else
            if (crimson)
            {
                // Half a wedge: one fin gone, the other bent.
                MeshKit.Child(root, "Hull", MeshKit.Pyramid(3, 0.9f * s, 2.2f * s), Look.Lit(hull), Vector3.zero, new Vector3(90f, 0f, 20f));
                MeshKit.Child(root, "Fin", MeshKit.Box(new Vector3(1.3f * s, 0.08f * s, 0.7f * s)), Look.Lit(hull), new Vector3(0.7f * s, 0f, -0.6f * s), new Vector3(0f, 15f, -30f));
            }
            else
            {
                // A dart snapped short, its vanes torn.
                MeshKit.Child(root, "Hull", MeshKit.Octa(0.45f * s, 0.45f * s, 1.1f * s), Look.Lit(hull), Vector3.zero, new Vector3(0f, 0f, 30f));
                MeshKit.Child(root, "Vane", MeshKit.Box(new Vector3(1.1f * s, 0.1f * s, 0.12f * s)), Look.Lit(hull), new Vector3(0f, 0f, -0.8f * s), new Vector3(0f, 0f, 40f));
            }
            var ports = new MeshRenderer[1];
            ports[0] = MeshKit.Child(root, "Engine", MeshKit.Box(new Vector3(0.35f * s, 0.35f * s, 0.3f * s)), Look.Glow(trim, 2f), new Vector3(0f, 0f, -1.3f * s), Vector3.zero).GetComponent<MeshRenderer>();
            Vector3 end = new Vector3(0f, 0f, 1f * s);
            Transform fire = MeshKit.Child(root, "Fire", MeshKit.Octa(0.35f * s, 0.35f * s, 0.6f * s), Look.Glow(FireColor, 2.2f), end, Vector3.zero).transform;
            return new Hulk { T = root, Capital = false, Ports = ports, BrokenEnd = end, Fire = fire, Phase = Random.value * 10f };
        }

        static Color Shade(Color c)
        {
            float k = Random.Range(0.75f, 1.25f);
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k));
        }

        // ---------------------------------------------------------------- placing

        /// <summary>A depth to (re)enter at: far ahead when the rail runs forward, just behind the view when it runs back.</summary>
        float EntryZ() => sign >= 0f ? Random.Range(FarMin, FarMax) : Random.Range(NearMin, NearMax);

        static Vector2 Around(float minR, float maxR)
        {
            float a = Random.value * Tunnel.TwoPi, r = Random.Range(minR, maxR);
            return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }

        void PlaceHulk(Hulk h, float z)
        {
            Vector2 xy = h.Capital ? Around(34f, 70f) : Around(ClearRadius + 3f, 45f);
            h.Pos = new Vector3(xy.x, xy.y, z);
            h.Vel = Random.insideUnitSphere * (h.Capital ? 0.6f : 1.8f);
            h.Spin = Random.insideUnitSphere * (h.Capital ? 2.5f : 14f);
            h.T.localRotation = Random.rotation;
            h.SparkIn = Random.Range(0.3f, 2f);
            for (int k = 0; k < h.Ports.Length; k++) h.Ports[k].enabled = Random.value < 0.5f;
        }

        void PlaceChunk(Chunk c, float z)
        {
            Vector2 xy = Around(ClearRadius - 1f, 55f);
            c.Pos = new Vector3(xy.x, xy.y, z);
            c.Vel = Random.insideUnitSphere * 2.5f;
            c.Spin = Random.insideUnitSphere * 70f;
            c.T.localRotation = Random.rotation;
        }

        void PlacePair(Pair p, float z)
        {
            Vector2 xy = Around(24f, 45f);
            p.Centre = new Vector3(xy.x, xy.y, z);
            p.Axis = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-0.4f, 0.4f)).normalized;
            p.Gap = Random.Range(8f, 16f);
            p.Closing = Random.Range(1.5f, 3f);
            p.Hit = false;
            p.SpinA = Random.insideUnitSphere * 6f;
            p.SpinB = Random.insideUnitSphere * 6f;
            p.A.localRotation = Random.rotation;
            p.B.localRotation = Random.rotation;
        }

        void PlaceTurret(int i, float z, bool init = false)
        {
            // Partners (0-1, 2-3, 4-5) sit on the same side of the view, so their fire never crosses the middle.
            Turret t = turrets[i];
            Turret partner = turrets[i ^ 1];
            Vector2 xy;
            if (partner != null && partner.T != null && partner.Pos.sqrMagnitude > 1f)
            {
                float a = Mathf.Atan2(partner.Pos.y, partner.Pos.x) + Random.Range(-0.5f, 0.5f);
                float r = Random.Range(ClearRadius + 4f, 42f);
                xy = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                // RSG-T75: only the first layout takes the partner's depth; a recycled turret took it from a partner near
                // the camera and popped in just ahead of the view, so it keeps its entry depth and borrows only the angle.
                if (init) z = Mathf.Clamp(partner.Pos.z + Random.Range(-20f, 20f), NearMin, FarMax);
            }
            else xy = Around(ClearRadius + 4f, 42f);
            t.Pos = new Vector3(xy.x, xy.y, z);
            // Mounted "upright" away from the axis, as if on the outside of a hulk.
            t.T.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(xy.x, xy.y, 0f).normalized);
        }

        // ---------------------------------------------------------------- running

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (on) clock = 0f;
        }

        bool OutOfRange(float z) => z < BackLimit || z > FrontLimit;

        Vector3 Drawn(Vector3 p) => p + rail.Bend(Mathf.Min(p.z, 200f));

        /// <summary>Push a point out radially to at least minR from the axis (RSG-T75: the debris's keep-out, shared).</summary>
        static void KeepOut(ref Vector3 p, float minR)
        {
            float r = Mathf.Sqrt(p.x * p.x + p.y * p.y);
            if (r < minR && r > 0.01f) { float k = minR / r; p.x *= k; p.y *= k; }
        }

        public void Tick(float dt, float railSpeed)
        {
            clock += dt;
            if (railSpeed != 0f) sign = Mathf.Sign(railSpeed);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 175f;
            if (Juice.I != null) Juice.I.Cam.backgroundColor = Background;

            for (int i = 0; i < hulks.Length; i++)
            {
                Hulk h = hulks[i];
                h.Pos += h.Vel * dt;
                h.Pos.z -= railSpeed * (h.Capital ? 0.6f : 0.9f) * dt;
                if (OutOfRange(h.Pos.z)) { PlaceHulk(h, EntryZ()); }
                // RSG-T75: hulks drift; keep them out of the middle of the view like the debris.
                KeepOut(ref h.Pos, h.Capital ? 34f : ClearRadius + 3f);
                h.T.localPosition = Drawn(h.Pos);
                h.T.Rotate(h.Spin * dt, Space.Self);
                // Fires breathe; a lit port now and then stutters.
                float flick = 0.7f + 0.3f * Mathf.PerlinNoise(clock * 6f, h.Phase);
                h.Fire.localScale = Vector3.one * flick;
                if (Random.value < 0.6f * dt)
                {
                    MeshRenderer port = h.Ports[Random.Range(0, h.Ports.Length)];
                    port.enabled = !port.enabled;
                }
                h.SparkIn -= dt;
                if (h.SparkIn <= 0f)
                {
                    h.SparkIn = Random.Range(0.4f, 2.2f);
                    if (h.Pos.z > 5f && h.Pos.z < 120f) Effects.I.Sparks(h.T.TransformPoint(h.BrokenEnd), SparkColor, 3);
                }
            }

            for (int i = 0; i < debris.Length; i++)
            {
                Chunk c = debris[i];
                c.Pos += c.Vel * dt;
                c.Pos.z -= railSpeed * dt;
                if (OutOfRange(c.Pos.z)) PlaceChunk(c, EntryZ());
                // Keep out of the middle of the view.
                float r = Mathf.Sqrt(c.Pos.x * c.Pos.x + c.Pos.y * c.Pos.y);
                if (r < ClearRadius - 1f && r > 0.01f) { float k = (ClearRadius - 1f) / r; c.Pos.x *= k; c.Pos.y *= k; }
                c.T.localPosition = Drawn(c.Pos);
                c.T.Rotate(c.Spin * dt, Space.Self);
            }

            for (int i = 0; i < pairs.Length; i++) TickPair(pairs[i], dt, railSpeed);

            for (int i = 0; i < turrets.Length; i++)
            {
                Turret t = turrets[i];
                t.Pos.z -= railSpeed * 0.9f * dt;
                if (OutOfRange(t.Pos.z)) PlaceTurret(i, EntryZ());
                t.T.localPosition = Drawn(t.Pos);
                // Each turret tracks its partner (0-1, 2-3, 4-5) and fires at it.
                Turret other = turrets[i ^ 1];
                Vector3 to = Drawn(other.Pos) - t.T.localPosition;
                if (to.sqrMagnitude > 1f)
                {
                    Quaternion want = Quaternion.LookRotation(to.normalized, t.T.up);
                    t.Head.rotation = Quaternion.Slerp(t.Head.rotation, transform.rotation * want, 1f - Mathf.Exp(-dt * 2f));
                }
                t.FireIn -= dt;
                if (t.FireIn <= 0f)
                {
                    t.FireIn = Random.Range(0.4f, 1.4f);
                    if (t.Pos.z > 0f && t.Pos.z < 130f) Fire(t.Pos, other.Pos);
                }
            }

            for (int i = 0; i < bolts.Length; i++)
            {
                Bolt b = bolts[i];
                if (!b.Live) continue;
                b.Pos += b.Dir * 70f * dt;
                b.Pos.z -= railSpeed * 0.9f * dt;
                b.Left -= dt;
                if (b.Left <= 0f)
                {
                    b.Live = false;
                    b.T.gameObject.SetActive(false);
                    Effects.I.Sparks(Drawn(b.Pos), SparkColor, 2);
                    continue;
                }
                b.T.localPosition = Drawn(b.Pos);
                b.T.localRotation = Quaternion.LookRotation(b.Dir);
            }
        }

        void TickPair(Pair p, float dt, float railSpeed)
        {
            p.Centre.z -= railSpeed * 0.8f * dt;
            if (OutOfRange(p.Centre.z)) { PlacePair(p, EntryZ()); }
            Vector3 a, b;
            if (!p.Hit)
            {
                p.Gap -= p.Closing * dt;
                if (p.Gap <= 2.6f)
                {
                    // Contact: a shower of sparks and the two pieces tumble apart.
                    p.Hit = true;
                    p.VelA = (-p.Axis + Random.insideUnitSphere * 0.4f) * Random.Range(1f, 2.2f);
                    p.VelB = (p.Axis + Random.insideUnitSphere * 0.4f) * Random.Range(1f, 2.2f);
                    p.SpinA = Random.insideUnitSphere * 50f;
                    p.SpinB = Random.insideUnitSphere * 50f;
                    p.Gap = 0f;
                    if (p.Centre.z > 5f && p.Centre.z < 125f)
                    {
                        Effects.I.Burst(Drawn(p.Centre), SparkColor, 2.5f, 12, false);
                        AudioHub.I.Play(Sfx.Hit, 0.12f, 0.5f);
                    }
                }
                a = p.Centre - p.Axis * (p.Gap * 0.5f + 1.3f);
                b = p.Centre + p.Axis * (p.Gap * 0.5f + 1.3f);
            }
            else
            {
                // Drift apart; once well clear, the pair is set up to collide again later.
                p.Gap += dt;
                a = p.Centre - p.Axis * 1.3f + p.VelA * p.Gap;
                b = p.Centre + p.Axis * 1.3f + p.VelB * p.Gap;
                if (p.Gap > 9f) PlacePair(p, p.Centre.z);
            }
            // RSG-T75: a tumbling pair (or a wide one closing) could reach into the play area; held out like the debris.
            KeepOut(ref a, ClearRadius - 1f);
            KeepOut(ref b, ClearRadius - 1f);
            p.A.localPosition = Drawn(a);
            p.B.localPosition = Drawn(b);
            p.A.Rotate(p.SpinA * dt, Space.Self);
            p.B.Rotate(p.SpinB * dt, Space.Self);
        }

        void Fire(Vector3 from, Vector3 to)
        {
            Bolt b = null;
            for (int i = 0; i < bolts.Length; i++) if (!bolts[i].Live) { b = bolts[i]; break; }
            if (b == null) return;
            Vector3 d = to - from;
            float dist = d.magnitude;
            if (dist < 3f || dist > 120f) return;
            b.Live = true;
            b.Pos = from;
            b.Dir = d / dist;
            b.Left = dist / 70f;
            b.T.gameObject.SetActive(true);
        }
    }
}
