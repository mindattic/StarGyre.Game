using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Whatever is shot, thrown or beamed (RSG-T332), drawn with particles alone: no shape in it anywhere. Something moves a transform about;
    /// this makes it burn. A shot is a white-hot heart in churning fire of its colour, a glow round it, and gas and sparks left hanging in
    /// the air behind. A beam is a stream of the same, rushing from its transform forward for as long as that is scaled along z, as wide as
    /// that is scaled across. A few particle systems draw them all together, however many there are.
    /// </summary>
    [DefaultExecutionOrder(900)]        // when all has moved
    public sealed class Blaze : MonoBehaviour
    {
        static readonly List<Blaze> all = new List<Blaze>();

        Color color;
        float radius, length, spit;
        bool beam, seen, glares = true;
        Vector3 was, way, moves;
        float gasDue, sparkDue, turn;
        uint seed;
        MeshRenderer[] light;
        static uint seeds = 1;

        /// <summary>A burning shot. radius: of its bright body, times how large the transform is; length: how far its fire streams out behind,
        /// in radii; spit: how much gas and sparks it leaves.</summary>
        public static Transform Shot(Transform on, string name, Color c, float radius, float length = 4f, float spit = 1f)
        {
            Blaze b = Make(on, name, c);
            b.radius = radius; b.length = length; b.spit = spit;
            return b.transform;
        }

        /// <summary>A beam from the transform forward: scale it (radius, radius, length).</summary>
        public static Transform Beam(Transform on, string name, Color c)
        {
            Blaze b = Make(on, name, c);
            b.beam = true;
            b.radius = b.spit = 1f;
            b.light = new[] { Signals.Light(b.transform, "Air", Signals.Ribbon), Signals.Light(b.transform, "Light", Signals.Ribbon), Signals.Light(b.transform, "Heart", Signals.Ribbon) };
            return b.transform;
        }

        /// <summary>Only the fire, gas and sparks of a beam, for one whose light is drawn already.</summary>
        internal static Transform Rush(Transform on, Color c, bool glare = true)
        {
            Blaze b = Make(on, "Rush", c);
            b.beam = true;
            b.radius = b.spit = 1f;
            b.light = new MeshRenderer[0];
            b.glares = glare;
            return b.transform;
        }

        static Blaze Make(Transform on, string name, Color c)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(on, false);
            var b = go.AddComponent<Blaze>();
            b.Colour = c;
            b.seed = seeds++;
            go.SetActive(true);
            return b;
        }

        public Color Colour { set { color = value / Mathf.Max(0.01f, value.maxColorComponent); color.a = 1f; } }
        public static void Recolour(Transform t, Color c) { if (t != null && t.TryGetComponent(out Blaze b)) b.Colour = c; }

        void OnEnable() { seen = false; all.Add(this); Fire.Ready(); }
        void OnDisable() => all.Remove(this);

        // ---------------------------------------------------------------- all of them, drawn

        sealed class Fire : MonoBehaviour
        {
            static Fire me;
            const int Most = 4000;
            readonly ParticleSystem.Particle[] hearts = new ParticleSystem.Particle[Most], fires = new ParticleSystem.Particle[Most];
            int heartCount, fireCount;
            ParticleSystem heart, body, gas, spark;

            internal static void Ready()
            {
                if (me != null) return;
                me = new GameObject("Fire").AddComponent<Fire>();
                DontDestroyOnLoad(me.gameObject);
                Material rough = Look.Puffs(new Color(2.1f, 2.1f, 2.1f, 1f));
                rough.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 4;
                Material soft = Look.Particle(1.8f), hot = Look.Particle(2.4f);
                soft.renderQueue = rough.renderQueue + 1;
                hot.renderQueue = rough.renderQueue + 2;
                me.gas = me.System("Gas", rough, 5000, true, true);
                me.body = me.System("Fire", rough, Most, true, false);
                me.spark = me.System("Sparks", soft, 2500, false, true);
                me.heart = me.System("Hearts", hot, Most, false, false);
                var r = me.spark.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.05f;
                r.lengthScale = 1.6f;
            }

            ParticleSystem System(string name, Material mat, int most, bool ragged, bool dies)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule m = ps.main;
                m.loop = true;
                m.playOnAwake = false;
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.maxParticles = most;
                ParticleSystem.EmissionModule e = ps.emission; e.enabled = false;
                ParticleSystem.ShapeModule s = ps.shape; s.enabled = false;
                if (dies)
                {
                    var g = new Gradient();
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.75f, 0.75f, 0.75f), 0.35f), new GradientColorKey(new Color(0.2f, 0.16f, 0.2f), 1f) },
                              new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.55f, 0.4f), new GradientAlphaKey(0f, 1f) });
                    ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
                    c.enabled = true;
                    c.color = g;
                    ParticleSystem.SizeOverLifetimeModule z = ps.sizeOverLifetime;
                    z.enabled = true;
                    z.size = new ParticleSystem.MinMaxCurve(1f, ragged ? new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.4f, 1f), new Keyframe(1f, 0.55f)) : AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
                }
                if (ragged)
                {
                    ParticleSystem.TextureSheetAnimationModule sheet = ps.textureSheetAnimation;
                    sheet.enabled = true;
                    sheet.numTilesX = sheet.numTilesY = 2;
                    sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
                    sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                    if (dies)
                    {
                        ParticleSystem.RotationOverLifetimeModule t = ps.rotationOverLifetime;
                        t.enabled = true;
                        t.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
                    }
                }
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.maxParticleSize = 3f;
                ps.Play();
                return ps;
            }

            static void Put(ParticleSystem.Particle[] on, ref int n, Vector3 at, float size, Color c, float turn, uint seed)
            {
                if (n >= Most) return;
                on[n].position = at;
                on[n].startSize = size;
                on[n].startColor = c;
                on[n].rotation = turn;
                on[n].randomSeed = seed;
                on[n].velocity = Vector3.zero;
                on[n].startLifetime = 10f;
                on[n].remainingLifetime = 9f;
                n++;
            }

            void LateUpdate()
            {
                float dt = Time.deltaTime;
                heartCount = fireCount = 0;
                foreach (Blaze b in all) if (b.beam) Stream(b, dt); else Shot(b, dt);
                heart.SetParticles(hearts, heartCount);
                body.SetParticles(fires, fireCount);
            }

            void Shot(Blaze b, float dt)
            {
                Transform t = b.transform;
                Vector3 p = t.position, s = t.lossyScale;
                float r = Mathf.Abs(s.x) * b.radius;
                if (r < 0.004f) return;
                if (!b.seen) { b.seen = true; b.was = p; b.way = t.forward; b.moves = Vector3.zero; }
                if (dt > 0f)
                {
                    Vector3 d = p - b.was;
                    if (d.sqrMagnitude > 1e-7f && d.sqrMagnitude < 400f) { b.way = d.normalized; b.moves = d / dt; } else b.moves = Vector3.zero;
                    b.turn += dt * 7f;
                }
                Color c = b.color, pale = Color.Lerp(c, Color.white, 0.75f);
                float flick = 0.9f + 0.2f * Mathf.PerlinNoise(Time.time * 23f, b.seed * 0.37f), back = r * b.length * Mathf.Max(1f, s.z == 0f || s.x == 0f ? 1f : Mathf.Abs(s.z / s.x) * 0.5f);
                // The heart, and the fire streaming out behind it in ever smaller licks.
                int beads = Mathf.Clamp(Mathf.CeilToInt(back / Mathf.Max(0.02f, r * 0.8f)), 2, 9);
                Put(hearts, ref heartCount, p, r * 6.4f * flick, With(c, 0.3f), 0f, b.seed);
                for (int i = beads - 1; i >= 0; i--)
                {
                    float u = i / (float)(beads - 1), lick = Mathf.PerlinNoise(Time.time * 17f + i * 3.1f, b.seed * 0.71f) - 0.5f;
                    Vector3 at = p - b.way * (back * u), side = new Vector3(-b.way.y, b.way.x, 0f);
                    at += side * (lick * r * 0.9f * u);
                    float k = 1f - 0.72f * u;
                    Put(fires, ref fireCount, at, r * 3.6f * k * flick, With(c, 0.95f - 0.5f * u), b.turn * (i % 2 == 0 ? 1f : -1.3f) + i * 1.9f, b.seed * 7919u + (uint)i * 104729u);
                    if (u < 0.75f) Put(hearts, ref heartCount, at, r * 2.1f * k * k * flick, With(Color.Lerp(pale, c, u), 1f - 0.7f * u), 0f, b.seed);
                }
                Put(hearts, ref heartCount, p, r * 1.5f * flick, Color.white, 0f, b.seed);
                if (dt > 0f && b.spit > 0f)
                {
                    b.gasDue += 34f * b.spit * dt;
                    b.sparkDue += 16f * b.spit * dt;
                    for (; b.gasDue >= 1f; b.gasDue -= 1f)
                        Throw(gas, Vector3.Lerp(b.was, p, Random.value) - b.way * (r * Random.Range(0.4f, 1.4f)) + Random.insideUnitSphere * (r * 0.5f), b.moves * 0.16f + Random.insideUnitSphere * (r * 2.4f), r * Random.Range(1.5f, 2.8f), Random.Range(0.18f, 0.42f), With(c, 0.6f));
                    for (; b.sparkDue >= 1f; b.sparkDue -= 1f)
                        Throw(spark, Vector3.Lerp(b.was, p, Random.value), b.moves * 0.3f + Random.insideUnitSphere * (2f + r * 7f), Mathf.Clamp(r * 0.3f, 0.05f, 0.16f), Random.Range(0.15f, 0.4f), With(pale, 1f));
                }
                b.was = p;
            }

            void Stream(Blaze b, float dt)
            {
                Transform t = b.transform;
                Vector3 s = t.lossyScale, a = t.position, way = t.forward;
                float r = Mathf.Abs(s.x), far = Mathf.Abs(s.z), full = Mathf.Clamp01((r - 0.07f) / 0.12f);
                // Its light, soft from edge to middle, turned to the camera.
                Vector3 eye = t.InverseTransformPoint(Signals.Eye);
                eye.y *= s.y; eye.x *= s.x;
                Quaternion face = Quaternion.Euler(0f, 0f, Mathf.Atan2(eye.y, eye.x) * Mathf.Rad2Deg - 90f);
                float flick = 0.86f + 0.28f * Mathf.PerlinNoise(Time.time * 19f, b.seed * 0.53f);
                for (int i = 0; i < b.light.Length; i++)
                {
                    Transform l = b.light[i].transform;
                    l.localRotation = face;
                    l.localScale = new Vector3((i == 0 ? 6.4f : i == 1 ? 3f : 1.25f) * (0.94f + 0.12f * Mathf.PerlinNoise(Time.time * 15f, i * 7f + b.seed)), 1f, 1f);
                    Signals.Tint(b.light[i], i == 0 ? b.color * (0.34f * flick) : i == 1 ? b.color * (1.25f * flick) : Color.Lerp(b.color, Color.white, 0.82f) * (1.9f * flick));
                }
                if (full <= 0f || far < 0.2f) return;
                // Knots of fire along it, and a glare where it comes out.
                int knots = Mathf.Clamp(Mathf.CeilToInt(far / Mathf.Max(0.35f, r * 1.1f)), 4, 26);
                for (int i = 0; i < knots; i++)
                {
                    float u = Mathf.Repeat((i + Mathf.Repeat(Time.time * 2.6f, 1f) * 3f) / knots, 1f), n = Mathf.PerlinNoise(i * 5.3f + b.seed, Time.time * 9f);
                    Put(fires, ref fireCount, a + way * (u * far), r * (2f + 1.5f * n) * full, With(b.color, 0.75f * Mathf.Clamp01(u * 12f) * Mathf.Clamp01((1f - u) * 8f)), Time.time * (i % 2 == 0 ? 8f : -6f) + i, b.seed * 31u + (uint)i * 7919u);
                }
                if (b.glares)
                {
                    Put(hearts, ref heartCount, a, r * 5.5f * flick, With(b.color, 0.8f * full), 0f, b.seed);
                    Put(hearts, ref heartCount, a, r * 2.4f * flick, With(Color.white, full), 0f, b.seed);
                }
                if (dt <= 0f) return;
                float share = Mathf.Min(2f, far / 12f) * full;
                b.gasDue += 95f * share * dt;
                b.sparkDue += 70f * share * dt;
                for (; b.gasDue >= 1f; b.gasDue -= 1f)
                    Throw(gas, a + way * (Random.value * far * 0.85f) + Random.insideUnitSphere * (r * 0.7f), way * (far * Random.Range(0.8f, 1.6f)) + Random.insideUnitSphere * (r * 3f), r * Random.Range(1.3f, 2.8f), Random.Range(0.14f, 0.34f), With(b.color, 0.6f));
                for (; b.sparkDue >= 1f; b.sparkDue -= 1f)
                    Throw(spark, a + way * (Random.value * far * 0.9f), way * (far * Random.Range(0.4f, 1.3f)) + Random.insideUnitSphere * 9f, Mathf.Clamp(r * 0.2f, 0.05f, 0.13f), Random.Range(0.16f, 0.4f), With(Color.Lerp(b.color, Color.white, 0.6f), 1f));
            }

            static Color With(Color c, float a) { c.a = a; return c; }

            static void Throw(ParticleSystem on, Vector3 at, Vector3 speed, float size, float life, Color c)
            {
                var e = new ParticleSystem.EmitParams { position = at, velocity = speed, startSize = size, startLifetime = life, startColor = c, rotation = Random.value * 360f };
                on.Emit(e, 1);
            }
        }
    }
}
