using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A lava bomb (RSG-T71): a glowing, crusted ball of molten rock thrown out by the lava world's volcanoes.
    /// It comes one of two ways. <see cref="Create"/> sends it rolling down the tunnel along an angle, out of the
    /// dark like every hazard, trailing embers. <see cref="Lob"/> throws it from a point (the boss's vents) in a
    /// high arc onto the ring. Either way a blinking mark on the ring shows where it will come down. When it lands
    /// it splashes: it hits a ship on that slice, then leaves a short-lived pool of burning lava that holds the
    /// slice. A shot cracks its crust; enough shots and it bursts harmlessly in the air.
    /// </summary>
    public sealed class LavaBomb : Hazard
    {
        const float SplashHalf = 0.2f;      // radians of ring the landing hits
        const float PoolHalf = 0.24f;       // radians of ring the burning pool holds
        const float PoolTime = 1.7f;
        const float MarkFromZ = 45f;        // rolling: the mark shows once it is this close

        static readonly Color Crust = new Color(0.16f, 0.09f, 0.07f);
        static readonly Color Molten = new Color(1f, 0.42f, 0.08f);
        static readonly Color WhiteHot = new Color(1f, 0.85f, 0.45f);

        bool lobbed, landed;
        float angle, z, speed, radius;
        Vector3 from, to;
        float flight, t, arc, poolLeft, emberIn;
        int hp;
        Transform model, marker;
        MeshRenderer crustR, coreR, markerR;
        Transform[] flames;
        Vector3 spin;
        float shownFade = -1f;

        /// <summary>A bomb rolling down the tunnel along angle (radians), big or small, at speed (units/s).</summary>
        public static LavaBomb Create(Transform parent, float angle, float speed, bool big = false)
        {
            LavaBomb b = Make(parent, big);
            b.angle = Tunnel.Wrap(angle);
            b.z = SpawnZ;
            b.speed = speed;
            b.transform.position = Entries.Drift(b.angle, b.z);
            b.ShowMarker(false);
            b.ShowFade();
            return b;
        }

        /// <summary>A bomb thrown from a point in a high arc onto the ring at angle, landing after flight seconds.</summary>
        public static LavaBomb Lob(Transform parent, Vector3 from, float angle, float flight, bool big = false)
        {
            LavaBomb b = Make(parent, big);
            b.lobbed = true;
            b.angle = Tunnel.Wrap(angle);
            b.from = from;
            b.to = Tunnel.Ring(b.angle);
            b.to.z = -0.3f;
            b.flight = Mathf.Max(0.4f, flight);
            b.arc = big ? 7f : 5.5f;
            b.transform.position = from;
            b.ShowMarker(true);
            return b;
        }

        static LavaBomb Make(Transform parent, bool big)
        {
            var go = new GameObject(big ? "Big Lava Bomb" : "Lava Bomb");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<LavaBomb>();
            b.radius = big ? 0.95f : 0.65f;
            b.hp = big ? 5 : 3;
            b.spin = Random.insideUnitSphere * 160f;
            b.Build(big);
            return b;
        }

        void Build(bool big)
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            // A molten core showing through a cracked, lumpy crust: the crust is a jittered ball a little smaller
            // than the glowing one in places, so the glow shows through its gaps.
            coreR = MeshKit.Child(model, "Core", MeshKit.Ico(radius * 0.92f, 1, 0f), Look.Glow(Molten, 2.6f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            crustR = MeshKit.Child(model, "Crust", MeshKit.Ico(radius, 1, 0.38f, Random.Range(0, 6)), Look.Lit(Crust, 0.15f), Vector3.zero, Random.rotation.eulerAngles).GetComponent<MeshRenderer>();
            Blaze.Shot(transform, "Fire", Molten, radius * 0.6f, 5f, 1.6f);
            if (big)
                MeshKit.Child(model, "Plate", MeshKit.Ico(radius * 0.55f, 0, 0.3f, 2), Look.Lit(Crust), new Vector3(radius * 0.6f, 0.2f, 0f), Vector3.zero);

            marker = MeshKit.Make("Mark", MeshKit.Octa(0.34f, 0.34f, 0.08f), Look.Glow(Look.Danger, 2.5f), transform.parent).transform;
            marker.position = Tunnel.Ring(angle) + new Vector3(0f, 0f, -0.2f);
            marker.rotation = Tunnel.FaceCentre(angle);
            markerR = marker.GetComponent<MeshRenderer>();
            markerR.enabled = false;
        }

        void ShowMarker(bool on)
        {
            if (marker == null) return;
            marker.position = Tunnel.Ring(angle) + new Vector3(0f, 0f, -0.2f);
            marker.rotation = Tunnel.FaceCentre(angle);
            markerR.enabled = on;
        }

        public override void Tick(float dt, Game game)
        {
            if (landed) { TickPool(dt, game); return; }

            model.Rotate(spin * dt, Space.Self);
            float closeness;
            if (lobbed)
            {
                t += dt;
                float u = Mathf.Clamp01(t / flight);
                transform.position = Vector3.Lerp(from, to, u) + Vector3.up * arc * 4f * u * (1f - u);
                closeness = u;
                if (u >= 1f) { Land(game); return; }
            }
            else
            {
                z -= speed * dt;
                transform.position = Entries.Drift(angle, z);
                ShowFade();
                closeness = Mathf.Clamp01(1f - z / MarkFromZ);
                if (z <= 0.2f) { Land(game); return; }
            }

            // The mark blinks faster as it comes down.
            if (closeness > 0f)
                markerR.enabled = Mathf.Repeat(Time.time * Mathf.Lerp(4f, 14f, closeness), 1f) < 0.55f;

            // A trail of embers.
            emberIn -= dt;
            if (emberIn <= 0f && (lobbed || z < Tunnel.FarZ))
            {
                emberIn = 0.07f;
                Effects.I.Sparks(transform.position, Random.value < 0.5f ? Molten : WhiteHot, 1);
            }
        }

        void ShowFade()
        {
            float f = FadeAt(z);
            if (Mathf.Abs(f - shownFade) < 0.01f && f < 1f) return;
            if (f >= 1f && shownFade >= 1f) return;
            shownFade = f;
            Look.Fade(crustR, Crust, Crust * 0.15f, f);
            Look.Fade(coreR, Molten * 2.6f, Color.black, f);
        }

        void Land(Game game)
        {
            landed = true;
            if (markerR != null) markerR.enabled = false;
            model.gameObject.SetActive(false);
            Vector3 at = Tunnel.Ring(angle);
            PlayerShip ship = game.Player;
            if (ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(angle, ship.Angle)) < SplashHalf) game.PlayerHit();
            Effects.I.Burst(at, Molten, 1.5f, 14, false);
            Effects.I.Sparks(at, WhiteHot, 6);
            AudioHub.I.Play(Sfx.Boom, 0.5f, 0.85f);
            Juice.I.Shake(0.12f);

            // The pool: tongues of fire licking in from the ring along its slice.
            poolLeft = PoolTime;
            transform.position = Vector3.zero;
            flames = new Transform[5];
            Material hot = Look.Glow(Molten, 3f), white = Look.Glow(WhiteHot, 3f);
            for (int i = 0; i < flames.Length; i++)
            {
                float a = angle + (i / (flames.Length - 1f) * 2f - 1f) * PoolHalf * 0.85f;
                Transform pivot = new GameObject("Flame").transform;
                pivot.SetParent(transform, false);
                pivot.position = Tunnel.Ring(a) * 1.02f + new Vector3(0f, 0f, -0.1f);
                pivot.rotation = Tunnel.FaceCentre(a);
                MeshKit.Child(pivot, "Lava", MeshKit.Pyramid(4, 0.3f, 1.1f), i % 2 == 0 ? hot : white, Vector3.zero, Vector3.zero);
                flames[i] = pivot;
            }
        }

        void TickPool(float dt, Game game)
        {
            poolLeft -= dt;
            for (int i = 0; i < flames.Length; i++)
            {
                float f = 0.7f + 0.4f * Mathf.PerlinNoise(Time.time * 5f, i * 1.9f);
                flames[i].localScale = new Vector3(1f, f * Mathf.Clamp01(poolLeft * 2f), 1f);
            }
            PlayerShip ship = game.Player;
            if (poolLeft > 0.25f && ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(angle, ship.Angle)) < PoolHalf)
                game.PlayerHit();
            if (poolLeft <= 0f) Remove();
        }

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p0, Vector3 p1, int damage, Game game)
        {
            if (landed) return false;
            if (!lobbed && z > Tunnel.FarZ) return false;   // still in the dark
            if (Tunnel.SegmentDistance(p0, p1, transform.position) > radius + 0.2f) return false;
            hp -= damage;
            if (hp > 0)
            {
                Effects.I.Sparks(Vector3.Lerp(p0, p1, 0.5f), WhiteHot, 3);
                AudioHub.I.Play(Sfx.Hit, 0.3f, 0.6f);
                return true;
            }
            Effects.I.Burst(transform.position, Molten, radius * 1.8f, 16, false);
            AudioHub.I.Play(Sfx.Boom, 0.45f, 1.2f);
            game.AddScore(radius > 0.8f ? 500 : 250, transform.position);
            Remove();
            return true;
        }

        void OnDestroy()
        {
            if (marker != null) Destroy(marker.gameObject);
        }
    }
}
