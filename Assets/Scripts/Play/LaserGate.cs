using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A security laser gate in the research facility (RSG-T73): a few emitter pylons round the ring, each throwing a
    /// radial laser across the orbit. The lasers blink on and off in a steady rhythm - dim and thin while off, so you
    /// can always see where they will be - and the whole gate may turn slowly. It kills a ship whose angle is under
    /// a lit laser as the gate passes Z = 0; an unlit one is safe. Shots go straight through. The emitters ride a
    /// ring let into the facility's own frame (RSG-T184).
    /// </summary>
    public sealed class LaserGate : Fixture
    {
        const float Inner = 0.3f, Outer = 1.35f;   // in units of the cone's radius, like ArcWall's slab
        static readonly Color BeamColor = new Color(1f, 0.15f, 0.2f);
        static readonly Color LampColor = new Color(1f, 0.5f, 0.1f);

        float spin, turn, period, duty, phase, halfWidth;
        float[] angles;
        Transform pivot;
        Transform[] beams;
        MeshRenderer[] lampR;

        /// <summary>
        /// count: lasers (1-6), spread evenly from start (radians); speed: how fast it comes; turn: how fast the gate
        /// turns (radians/s); period: seconds per on/off cycle; duty: fraction of it the lasers are lit;
        /// halfWidthDeg: how far either side of a laser kills.
        /// </summary>
        public static LaserGate Create(Transform parent, float start, int count, float speed, float turn = 0f, float period = 1.6f, float duty = 0.5f, float halfWidthDeg = 9f)
        {
            var go = new GameObject("Laser Gate");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<LaserGate>();
            count = Mathf.Clamp(count, 1, 6);
            g.spin = start;
            g.turn = turn;
            g.period = Mathf.Max(0.4f, period);
            g.duty = Mathf.Clamp(duty, 0.15f, 0.85f);
            g.phase = Random.value * g.period;
            g.halfWidth = halfWidthDeg * Mathf.Deg2Rad;
            g.angles = new float[count];
            for (int i = 0; i < count; i++) g.angles[i] = i * Tunnel.TwoPi / count;
            g.pivot = new GameObject("Pivot").transform;
            g.pivot.SetParent(go.transform, false);
            g.Build();
            g.Join(speed);
            g.Apply(0f);
            return g;
        }

        void Build()
        {
            int n = angles.Length;
            beams = new Transform[n];
            var rig = new Works(Place.Stuff(Kin.Truss));
            rig.Wedge(Works.Dark, 0f, Tunnel.TwoPi, Outer + 0.03f, Outer + 0.13f, -0.16f, -0.02f);
            lampR = new MeshRenderer[n];
            float mid = (Inner + Outer) * 0.5f, len = Outer - Inner;
            for (int i = 0; i < n; i++)
            {
                float a = angles[i];
                // An emitter on the ring: its carriage, a barrel pointing in, and a coil round it.
                Vector3 way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                float deg = a * Mathf.Rad2Deg;
                rig.Box(Works.Body, way * (Outer + 0.1f), deg, new Vector3(0.2f, 0.3f, 0.42f)).Box(Works.Dark, way * (Outer + 0.24f), deg, new Vector3(0.14f, 0.2f, 0.5f));
                rig.Box(Works.Body, way * (Outer - 0.02f), deg, new Vector3(0.12f, 0.13f, 0.2f)).Box(Works.Trim, way * (Outer + 0.03f), deg, new Vector3(0.03f, 0.18f, 0.26f));
                GameObject lamp = MeshKit.Make("Lamp", MeshKit.Box(new Vector3(0.08f, 0.06f, 0.08f)), Look.Glow(LampColor, 3f), pivot);
                lamp.transform.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (Outer + 0.1f) + new Vector3(0f, 0f, -0.25f);
                lampR[i] = lamp.GetComponent<MeshRenderer>();
                beams[i] = Blaze.Beam(pivot, "Laser", BeamColor);
                beams[i].localPosition = way * (mid - len * 0.5f);
                beams[i].localRotation = Quaternion.LookRotation(way, Vector3.forward);
                beams[i].localScale = new Vector3(0.01f, 0.01f, len * 1.15f);
            }
            rig.Done("Emitters", pivot);
            new Works(Place.Stuff(Kin.Plate)).Frame(Place.Reach, Place.Open).Done("Frame", transform);
        }

        /// <summary>Lit now? Each cycle starts lit, then rests.</summary>
        public bool Lit => Mathf.Repeat(Time.time + phase, period) < period * duty;

        /// <summary>Is a lit laser over this angle right now?</summary>
        public bool Covers(float angle)
        {
            return Lit && CoversAny(angle);
        }

        bool CoversAny(float angle)
        {
            for (int i = 0; i < angles.Length; i++)
                if (Mathf.Abs(Tunnel.Delta(Tunnel.Wrap(angles[i] + spin), angle)) < halfWidth) return true;
            return false;
        }

        void Apply(float dt)
        {
            float f = PassDim(Depth);
            bool lit = Lit;
            // About to light: the lamps flicker as a warning in the last fifth of the rest.
            float t = Mathf.Repeat(Time.time + phase, period);
            bool warn = !lit && t > period - period * (1f - duty) * 0.35f;
            for (int i = 0; i < beams.Length; i++)
            {
                float w = lit ? 0.055f : 0.004f;
                beams[i].localScale = new Vector3(w, w, beams[i].localScale.z);
                float lamp = warn ? (Mathf.Repeat(Time.time * 14f, 1f) < 0.5f ? 1f : 0.15f) : (lit ? 1f : 0.3f);
                Look.Fade(lampR[i], LampColor * 3f, Color.black, Mathf.Min(0.999f, f * lamp));
            }
        }

        public override void Tick(float dt, Game game)
        {
            Fly(dt);
            spin = Tunnel.Wrap(spin + turn * dt);
            pivot.localRotation = Quaternion.Euler(0f, 0f, spin * Mathf.Rad2Deg);
            Apply(dt);

            if (Cross(game, Depth, 0.7f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.2f);
                game.AddScore(200, game.Player.Position);
            }
            if (Past) Remove();
        }

        protected override float SolidInner => Inner;
        protected override float SolidOuter => Outer;
        protected override bool Solid(float angle) => Covers(angle);
        public override bool Threatens(float angle, float within)
            => Depth > -1.5f && Depth < Rush * within && CoversAny(angle - turn * Mathf.Max(0f, Depth) / Rush);   // lit or not: it may light

        // Light passes through light: shots fly on.
        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
