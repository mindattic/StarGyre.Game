using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A war you ride through (RSG-T56): two rival empires, neither of them yours, fighting all around the rail.
    /// Crimson wedge fighters and azure darts cross the sky in both directions trading bolts, ships blow apart,
    /// and capital ships far out pound each other with beams. It is all scenery: nothing here can hit you or be
    /// shot, and it never crosses the middle of the view, where the real fight comes from. Positions are kept
    /// straight and drawn through the rail's bend, like the rest of the Railscape.
    /// </summary>
    public sealed class Battle : MonoBehaviour
    {
        const int FighterCount = 34;
        const int CapitalCount = 4;
        const int BoltCount = 90;
        const float ClearRadius = 18f;    // fighters keep outside this, so the play field stays readable

        static readonly Color Crimson = new Color(1f, 0.28f, 0.22f);
        static readonly Color Azure = new Color(0.3f, 0.8f, 1f);

        sealed class Ship
        {
            public Transform T;
            public Vector3 Pos, Vel;
            public int Side;            // 0 crimson, 1 azure
            public float FireIn;
            public bool Capital;
            public bool Upper;          // capitals: which half of the sky their line holds
        }

        sealed class Bolt
        {
            public Transform T;
           
            public Vector3 Pos, Dir;
            public float Left;
            public Ship Target;
            public bool Live;
        }

        Railscape rail;
        Ship[] ships;
        Bolt[] bolts;
        Transform[] beams;
        float beamFlicker, distantBoomIn;

        public void Init(Railscape rail)
        {
            this.rail = rail;
            ships = new Ship[FighterCount + CapitalCount];
            for (int i = 0; i < ships.Length; i++)
            {
                bool capital = i >= FighterCount;
                int side = i % 2;
                var s = new Ship { Side = side, Capital = capital, Upper = i < FighterCount + 2, T = BuildShip(side, capital).transform };
                ships[i] = s;
                Respawn(s, Random.Range(10f, 180f));
            }
            bolts = new Bolt[BoltCount];
            for (int i = 0; i < BoltCount; i++)
            {
                GameObject go = Blaze.Shot(transform, "Bolt", Crimson, 0.13f, 8f, 0f).gameObject;
                go.SetActive(false);
                bolts[i] = new Bolt { T = go.transform };
            }
            beams = new Transform[2];
            for (int i = 0; i < beams.Length; i++)
            {
                beams[i] = Blaze.Beam(transform, "Beam", i == 0 ? Crimson : Azure);
                beams[i].gameObject.SetActive(false);
            }
        }

        GameObject BuildShip(int side, bool capital)
        {
            var root = new GameObject(capital ? "Capital" : "Fighter");
            root.transform.SetParent(transform, false);
            if (Painted(root.transform, side, capital)) return root;
            Color hull = side == 0 ? new Color(0.45f, 0.2f, 0.2f) : new Color(0.25f, 0.35f, 0.5f);
            Color trim = side == 0 ? Crimson : Azure;
            if (!capital)
            {
                if (side == 0)
                {
                    // Crimson: a flat wedge with swept fins.
                    MeshKit.Child(root.transform, "Hull", MeshKit.Pyramid(3, 0.9f, 2.6f), Look.Lit(hull), Vector3.zero, new Vector3(90f, 0f, 0f));
                    MeshKit.Child(root.transform, "Fin", MeshKit.Box(new Vector3(2.6f, 0.08f, 0.7f)), Look.Lit(hull), new Vector3(0f, 0f, -0.6f), Vector3.zero);
                }
                else
                {
                    // Azure: a slim dart with a ring of vanes.
                    MeshKit.Child(root.transform, "Hull", MeshKit.Octa(0.45f, 0.45f, 1.6f), Look.Lit(hull), Vector3.zero, Vector3.zero);
                    MeshKit.Child(root.transform, "Vanes", MeshKit.Prism(4, 1.1f, 0.12f, 0.78f), Look.Lit(hull), new Vector3(0f, 0f, -0.8f), Vector3.zero);
                }
                MeshKit.Child(root.transform, "Engine", MeshKit.Box(new Vector3(0.35f, 0.35f, 0.3f)), Look.Glow(trim, 3f), new Vector3(0f, 0f, -1.35f), Vector3.zero);
            }
            else
            {
                // A long hull with a bridge tower and a row of glowing ports.
                float len = Random.Range(26f, 42f);
                MeshKit.Child(root.transform, "Hull", MeshKit.Box(new Vector3(5f, 3.2f, len)), Look.Lit(hull), Vector3.zero, Vector3.zero);
                MeshKit.Child(root.transform, "Prow", MeshKit.Pyramid(4, 3.4f, 8f), Look.Lit(hull), new Vector3(0f, 0f, len * 0.5f), new Vector3(90f, 45f, 0f));
                MeshKit.Child(root.transform, "Tower", MeshKit.Box(new Vector3(2.2f, 3.5f, 4f)), Look.Lit(hull * 1.2f), new Vector3(0f, 3f, -len * 0.25f), Vector3.zero);
                for (int k = 0; k < 6; k++)
                    MeshKit.Child(root.transform, "Port", MeshKit.Box(new Vector3(5.2f, 0.35f, 1.2f)), Look.Glow(trim, 2.2f), new Vector3(0f, 0.2f, -len * 0.4f + k * len * 0.15f), Vector3.zero);
                MeshKit.Child(root.transform, "Drive", MeshKit.Box(new Vector3(4f, 2.6f, 0.6f)), Look.Glow(trim, 3f), new Vector3(0f, 0f, -len * 0.5f), Vector3.zero);
            }
            return root;
        }

        // Each empire flies hulls of its own (RSG-T175), so the two sides differ in shape as well as in colour.
        static readonly string[][] Fighters =
        {
            new[] { "NightAye", "GalaxyRaptor", "MeteorMantis", "ProtonLegacy", "CosmicShark" },
            new[] { "StarSparrow", "HyperFalcon", "LightFox", "AstroEagle", "SpaceExcalibur" }
        };
        static readonly string[] Capitals = { "VoidWhale", "GalacticLeopard" };
        int built;

        /// <summary>A painted warship from the fleet, engines lit; false when this machine has no fleet.</summary>
        bool Painted(Transform root, int side, bool capital)
        {
            int n = built++;
            string family = capital ? Capitals[side] : Fighters[side][n / 2 % Fighters[side].Length];
            float length = capital ? Random.Range(80f, 115f) : n % 6 == 5 ? Random.Range(16f, 22f) : Random.Range(7f, 11f);
            Transform ship = Fleet.Make(root, family, n * 3 + side, side == 0 ? Livery.Red : Livery.Blue, length, capital ? 2.4f : 1.8f);
            if (ship == null) return false;
            Material burn = Look.Halo(Color.Lerp(side == 0 ? Crimson : Azure, Color.white, 0.25f), 1.6f);
            for (int k = -1; k <= 1; k += 2)
                MeshKit.Child(root, "Burn", Look.HaloCard, burn, new Vector3(k * length * (capital ? 0.06f : 0.07f), 0f, -length * 0.5f), Vector3.zero, length * (capital ? 0.16f : 0.3f));
            return true;
        }

        void Respawn(Ship s, float z)
        {
            if (s.Capital)
            {
                // Each empire's line holds its own side of the sky, far out.
                float x = (s.Side == 0 ? -1f : 1f) * Random.Range(46f, 70f);
                s.Pos = new Vector3(x, (s.Upper ? 1f : -1f) * Random.Range(26f, 38f), z);
                s.Vel = new Vector3(0f, 0f, Random.Range(-4f, 6f));
                s.T.localRotation = Quaternion.Euler(0f, s.Side == 0 ? 12f : -12f, 0f);
                s.FireIn = Random.Range(0.5f, 2f);
                return;
            }
            // Fighters cross the sky above or below the play field, each empire heading the other way.
            float y = (Random.value < 0.5f ? -1f : 1f) * Random.Range(ClearRadius, 42f);
            float dir = s.Side == 0 ? 1f : -1f;
            s.Pos = new Vector3(-dir * Random.Range(20f, 70f), y, z);
            s.Vel = new Vector3(dir * Random.Range(14f, 26f), Random.Range(-2f, 2f), Random.Range(-8f, 8f));
            s.FireIn = Random.Range(0.3f, 1.6f);
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
        }

        public void Tick(float dt, float railSpeed)
        {
            for (int i = 0; i < ships.Length; i++)
            {
                Ship s = ships[i];
                float drift = s.Capital ? railSpeed * 0.35f : railSpeed;
                s.Pos += s.Vel * dt;
                s.Pos.z -= drift * dt;
                // Never into the middle of the view.
                Vector2 radial = new Vector2(s.Pos.x, s.Pos.y);
                if (!s.Capital && radial.magnitude < ClearRadius) { radial = radial.normalized * ClearRadius; s.Pos.x = radial.x; s.Pos.y = radial.y; }
                bool gone = s.Pos.z < Tunnel.CameraZ - 10f || Mathf.Abs(s.Pos.x) > 110f;
                if (gone) { Respawn(s, Random.Range(140f, 180f)); continue; }
                s.T.localPosition = s.Pos + rail.Bend(s.Pos.z);
                if (!s.Capital)
                {
                    Vector3 heading = s.Vel - new Vector3(0f, 0f, drift);
                    s.T.localRotation = Quaternion.LookRotation(heading.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2f + i) * 25f);
                }
                s.FireIn -= dt;
                if (s.FireIn <= 0f)
                {
                    s.FireIn = s.Capital ? Random.Range(0.25f, 0.7f) : Random.Range(0.6f, 1.8f);
                    Ship target = PickEnemy(s);
                    if (target != null) Fire(s, target);
                }
            }

            for (int i = 0; i < bolts.Length; i++)
            {
                Bolt b = bolts[i];
                if (!b.Live) continue;
                b.Pos += b.Dir * 110f * dt;
                b.Pos.z -= railSpeed * dt;
                b.Left -= dt;
                if (b.Left <= 0f)
                {
                    b.Live = false;
                    b.T.gameObject.SetActive(false);
                    // Some bolts find their mark: the fighter goes up and another takes its place.
                    if (b.Target != null && !b.Target.Capital && Random.value < 0.3f)
                    {
                        Vector3 at = b.Target.Pos + rail.Bend(b.Target.Pos.z);
                        Vfx.I.Fireball(at, 2.4f, b.Target.Side == 0 ? Crimson : Azure);
                        Breakup.I.Scatter(b.Target.T, at, new Vector3(b.Target.Vel.x, b.Target.Vel.y, -railSpeed) * 0.7f, 1.5f, 1.6f, 0.4f, 8);
                        Respawn(b.Target, Random.Range(140f, 180f));
                    }
                    else if (b.Target != null && b.Target.Capital)
                        Effects.I.Burst(b.Pos + rail.Bend(b.Pos.z), Color.Lerp(Color.white, Look.ShipEngine, 0.5f), 2f, 6, false);
                    continue;
                }
                b.T.localPosition = b.Pos + rail.Bend(b.Pos.z);
                b.T.localRotation = Quaternion.LookRotation(b.Dir - new Vector3(0f, 0f, railSpeed / 110f));
            }

            // Capital ships trade beams across the whole sky now and then.
            beamFlicker -= dt;
            if (beamFlicker <= 0f)
            {
                beamFlicker = Random.Range(0.8f, 2.4f);
                for (int i = 0; i < beams.Length; i++) beams[i].gameObject.SetActive(Random.value < 0.35f);
            }
            for (int i = 0; i < beams.Length; i++)
            {
                if (!beams[i].gameObject.activeSelf) continue;
                // One beam across the upper sky, one across the lower: neither passes the middle.
                Ship from = ships[FighterCount + i * 2], to = ships[FighterCount + i * 2 + 1];
                Vector3 a = from.T.localPosition, c = to.T.localPosition;
                Vector3 d = c - a;
                if (d.sqrMagnitude < 1f) { beams[i].gameObject.SetActive(false); continue; }
                beams[i].localPosition = a;
                beams[i].localRotation = Quaternion.LookRotation(d.normalized);
                float w = 0.3f + Mathf.PerlinNoise(Time.time * 9f, i) * 0.4f;
                beams[i].localScale = new Vector3(w * 0.25f, w * 0.25f, d.magnitude);
            }

            // Far-off ships dying, and the rumble of it.
            distantBoomIn -= dt;
            if (distantBoomIn <= 0f)
            {
                distantBoomIn = Random.Range(0.7f, 2.2f);
                float a = Random.value * Tunnel.TwoPi;
                Vector3 p = new Vector3(Mathf.Cos(a) * Random.Range(35f, 80f), Mathf.Sin(a) * Random.Range(25f, 50f), Random.Range(50f, 120f));
                Vfx.I.Fireball(p + rail.Bend(p.z), Random.Range(2f, 4f), Random.value < 0.5f ? Crimson : Azure);
                AudioHub.I.Play(Sfx.Boom, 0.12f, Random.Range(0.45f, 0.65f));
            }
        }

        Ship PickEnemy(Ship s)
        {
            int start = Random.Range(0, ships.Length);
            for (int k = 0; k < ships.Length; k++)
            {
                Ship t = ships[(start + k) % ships.Length];
                if (t.Side == s.Side) continue;
                if (Mathf.Sign(t.Pos.y) != Mathf.Sign(s.Pos.y)) continue;      // fire stays above or below the middle
                if (s.Capital != t.Capital && Random.value < 0.7f) continue;   // mostly like fights like
                return t;
            }
            return null;
        }

        void Fire(Ship s, Ship target)
        {
            Bolt b = null;
            for (int i = 0; i < bolts.Length; i++) if (!bolts[i].Live) { b = bolts[i]; break; }
            if (b == null) return;
            Vector3 d = target.Pos - s.Pos;
            float dist = d.magnitude;
            if (dist < 2f || dist > 160f) return;
            b.Live = true;
            b.Pos = s.Pos;
            b.Dir = d / dist;
            b.Left = dist / 110f;
            b.Target = target;
            Blaze.Recolour(b.T, s.Side == 0 ? Crimson : Azure);
            b.T.gameObject.SetActive(true);
        }
    }
}
