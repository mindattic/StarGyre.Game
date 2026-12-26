using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The ship's ribbon effects (RSG-T78): the ribbons the barrel roll winds off its wing tips,
    /// and its thrusters, which are particles (RSG-T95). Every ribbon is one camera-facing mesh rebuilt in place from preallocated arrays,
    /// so nothing here allocates after start-up. Everything is opaque
    /// glow (the URP unlit base material), so "fading" means narrowing, shrinking and dimming together.
    /// </summary>
    public sealed class Vfx : MonoBehaviour
    {
        public static Vfx I { get; private set; }

        /// <summary>A camera-facing strip through Points[0..Count), each point Widths[i] wide.</summary>
        sealed class Ribbon
        {
            public readonly Vector3[] Points;
            public readonly float[] Widths;
            public int Count;
            const int Fine = 5;         // steps of a smooth curve from each point to the next
            readonly Vector3[] verts;
            readonly Mesh mesh;
            readonly MeshRenderer r;
            readonly Color hdr;

            public Ribbon(string name, int max, Color color, float intensity, Transform parent)
            {
                Points = new Vector3[max];
                Widths = new float[max];
                int all = (max - 1) * Fine + 1;
                verts = new Vector3[all * 2];
                var tris = new int[(all - 1) * 12];
                for (int i = 0, t = 0; i < all - 1; i++)
                {
                    int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                    // Both windings, so the strip shows whichever way the path turns it.
                    tris[t++] = a; tris[t++] = b; tris[t++] = c;
                    tris[t++] = b; tris[t++] = d; tris[t++] = c;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
                mesh = new Mesh { name = name };
                mesh.MarkDynamic();
                mesh.vertices = verts;
                mesh.triangles = tris;
                hdr = color * intensity;
                hdr.a = 1f;
                GameObject go = MeshKit.Make(name, mesh, Look.Glow(color, intensity), parent);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                r = go.GetComponent<MeshRenderer>();
                r.enabled = false;
            }

            /// <summary>Rebuild the strip facing the eye; towardEye nudges it toward the camera (to layer a core on top).</summary>
            public void Rebuild(Vector3 eye, float brightness, float towardEye = 0f)
            {
                if (Count < 2) { r.enabled = false; return; }
                r.enabled = true;
                // Never thinner than a line the screen can draw: under two pixels it would break up into dashes.
                Camera cam = Juice.I != null ? Juice.I.Cam : null;
                float pixel = cam != null ? 2f * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * 0.5f) / Mathf.Max(1, cam.pixelHeight) : 0.001f;
                int n = (Count - 1) * Fine + 1;
                Vector3 before = Curve(0, 0f);
                for (int i = 0; i < n; i++)
                {
                    int k = Mathf.Min(i / Fine, Count - 2);
                    float f = (i - k * Fine) / (float)Fine;
                    Vector3 p = Curve(k, f), next = i < n - 1 ? Curve(Mathf.Min((i + 1) / Fine, Count - 2), (i + 1 - Mathf.Min((i + 1) / Fine, Count - 2) * Fine) / (float)Fine) : p;
                    Vector3 toEye = eye - p, side = Vector3.Cross(next - before, toEye);
                    before = p;
                    float m = side.magnitude, wide = Mathf.Lerp(Widths[k], Widths[k + 1], f);
                    if (wide > 0f) wide = Mathf.Max(wide, toEye.magnitude * pixel * 2.2f);
                    side = m > 1e-5f ? side * (wide * 0.5f / m) : Vector3.zero;
                    if (towardEye != 0f) p += toEye.normalized * towardEye;
                    verts[i * 2] = p - side;
                    verts[i * 2 + 1] = p + side;
                }
                Vector3 last = verts[n * 2 - 1];
                for (int i = n * 2; i < verts.Length; i++) verts[i] = last;   // the unused tail collapses to nothing
                mesh.vertices = verts;
                mesh.RecalculateBounds();
                Look.Fade(r, hdr, Color.black, brightness);
            }

            /// <summary>Between point k and the one after it, on a curve through them all.</summary>
            Vector3 Curve(int k, float t)
            {
                Vector3 a = Points[Mathf.Max(0, k - 1)], b = Points[k], c = Points[k + 1], d = Points[Mathf.Min(Count - 1, k + 2)];
                return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
            }

            public void Hide() { Count = 0; r.enabled = false; }
        }

        // ---------------------------------------------------------------- roll ribbons

        // One thin ribbon off each wing tip (RSG-T87), in its wing light's colour. The ship turns as it crosses, so
        // they wind round each other into a corkscrew: the shape of the roll, close behind the wings.
        const int RollPoints = 56;
        const float RollFade = 0.2f, RollWidth = 0.13f, RollTail = 3.4f;      // the tail in units along its way, whatever the frame rate
        Ribbon tipL, tipR;
        bool rollOn;
        float rollLast, landT = -1f;

        // ---------------------------------------------------------------- engine exhaust

        // Two real particle systems (RSG-T95): soft additive flame, white-hot at the nozzle and cooling to red, and a
        // few sparks thrown out of it. Particles stay where they were let go, so the plume bends as the ship turns.
        const float FlameRate = 110f, SparkRate = 22f;      // particles a second, each engine
        ParticleSystem flame, sparks;
        ParticleSystem hitGlow, hitSparks;       // a shot landing (RSG-T100)
        ParticleSystem wake;                     // what a plasma ball leaves behind it (RSG-T247)
        ParticleSystem fire, smoke;              // things blowing up and burning (RSG-T177)
        float flameDue, sparkDue;
        bool fed, feeding;
        Vector3 feedL, feedR, feedBack, lastL, lastR;
        float throttle;

        void Awake()
        {
            I = this;
            tipL = new Ribbon("Roll Ribbon L", RollPoints, new Color(1f, 0.25f, 0.3f), 2.4f, transform);
            tipR = new Ribbon("Roll Ribbon R", RollPoints, new Color(0.3f, 1f, 0.6f), 2.2f, transform);
            flame = MakeParticles("Thruster Flame", 400, new Color(1f, 0.95f, 0.8f), new Color(1f, 0.6f, 0.15f), new Color(0.9f, 0.12f, 0.03f), 0.5f, 1.2f);
            sparks = MakeParticles("Thruster Sparks", 120, Color.white, new Color(1f, 0.75f, 0.3f), new Color(1f, 0.3f, 0.05f), 1f, 2.4f);
            hitGlow = MakeParticles("Hit Glow", 900, Color.white, Color.white, Color.white, 0.9f, 1.5f);
            wake = MakeParticles("Plasma Wake", 900, new Color(0.7f, 0.9f, 1f), new Color(0.2f, 0.5f, 1f), new Color(0.12f, 0.08f, 0.7f), 0.5f, 1.3f);
            hitSparks = MakeParticles("Hit Sparks", 1600, Color.white, Color.white, Color.white, 1f, 2.6f);
            fire = MakeParticles("Fire", 1400, new Color(1f, 0.95f, 0.75f), new Color(1f, 0.5f, 0.1f), new Color(0.5f, 0.05f, 0.01f), 0.85f, 1.5f);
            smoke = MakeParticles("Smoke", 700, new Color(0.3f, 0.2f, 0.15f), new Color(0.1f, 0.095f, 0.1f), new Color(0.06f, 0.06f, 0.07f), 0.55f, 1f);
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = Look.Smoke();
            Billow(fire, 0.55f, 1f, 0.35f);
            Billow(smoke, 0.4f, 1f, 1.7f);
            ParticleSystem.TextureSheetAnimationModule sheet = smoke.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = sheet.numTilesY = 2;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            // Sparks are drawn out along their flight into needles.
            var sr = hitSparks.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch;
            sr.velocityScale = 0.07f;
            sr.lengthScale = 1.4f;
            ParticleSystem.LimitVelocityOverLifetimeModule drag = hitSparks.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 1000f;
            drag.drag = 3.5f;
        }

        ParticleSystem MakeParticles(string name, int max, Color hot, Color mid, Color cool, float alpha, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;                               // fed by hand, from the engines
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(hot, 0f), new GradientColorKey(mid, 0.3f), new GradientColorKey(cool, 1f) },
                      new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha * 0.7f, 0.4f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = g;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = Look.Particle(intensity);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>How big its particles are at the start, middle and end of their lives, and that they turn as they go.</summary>
        static void Billow(ParticleSystem ps, float a, float b, float c)
        {
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, a), new Keyframe(0.35f, b), new Keyframe(1f, c)));
            ParticleSystem.RotationOverLifetimeModule turn = ps.rotationOverLifetime;
            turn.enabled = true;
            turn.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
        }

        /// <summary>
        /// An explosion with a body (RSG-T177): a white flash, fire rolling outward and dying red, sparks thrown clear, and
        /// smoke left hanging. size 1 is an enemy, 4 a boss; tint leans the flash to the colour of what blew.
        /// </summary>
        public void Fireball(Vector3 at, float size, Color tint)
        {
            Dig.Blast(at, size);            // it takes sand and rock with it (RSG-T309)
            Water.Disturb(at, 1.4f + 1.6f * Mathf.Sqrt(size), 0.9f * Mathf.Sqrt(size));       // the blast on any water under it (RSG-T303)
            Lighting.Blast(at, size, tint);         // it lights what stands round it (RSG-T323)
            float root = Mathf.Sqrt(size);
            Color warm = Color.Lerp(Color.white, tint, 0.45f);
            var e = new ParticleSystem.EmitParams { position = at + Vector3.back * 0.4f, velocity = Vector3.zero, startColor = Color.white, startSize = 2.3f * size, startLifetime = 0.06f + 0.02f * size };
            hitGlow.Emit(e, 1);
            e.startColor = warm * new Color(0.75f, 0.42f, 0.2f, 0.6f);
            e.startSize = 6f * size;
            e.startLifetime = 0.24f + 0.06f * size;
            hitGlow.Emit(e, 1);
            int n = Mathf.RoundToInt(9f + 6f * size);
            for (int i = 0; i < n; i++)
            {
                Vector3 d = Random.insideUnitSphere;
                e.position = at + d * 0.5f * size;
                e.velocity = d * Random.Range(3.5f, 8f) * root;
                e.startColor = i % 3 == 0 ? warm : Color.white;
                e.startSize = Random.Range(1f, 2.1f) * size;
                e.startLifetime = Random.Range(0.28f, 0.62f) * (0.75f + 0.25f * root);
                e.rotation = Random.value * 360f;
                fire.Emit(e, 1);
            }
            for (int i = 0, k = Mathf.RoundToInt(4f + 4f * size); i < k; i++)
            {
                Vector3 d = Random.insideUnitSphere;
                e.position = at + d * 0.8f * size + Vector3.forward * 0.5f;
                e.velocity = d * Random.Range(1.5f, 3.5f) * root;
                e.startColor = Color.white;
                e.startSize = Random.Range(1.6f, 2.8f) * size;
                e.startLifetime = Random.Range(0.7f, 1.3f) * (0.7f + 0.3f * root);
                e.rotation = Random.value * 360f;
                smoke.Emit(e, 1);
            }
            e.rotation = 0f;
            for (int i = 0, k = Mathf.RoundToInt(10f + 8f * size); i < k; i++)
            {
                e.position = at;
                e.velocity = Random.onUnitSphere * Random.Range(9f, 24f) * root;
                e.startColor = i % 3 == 0 ? Color.white : new Color(1f, 0.68f, 0.25f);
                e.startSize = Random.Range(0.12f, 0.22f) * root;
                e.startLifetime = Random.Range(0.25f, 0.6f);
                hitSparks.Emit(e, 1);
            }
        }

        /// <summary>One puff off something burning: flame at first, more and more smoke as it goes out (spent 0..1).</summary>
        public void Burn(Vector3 at, float size, float spent)
        {
            var e = new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * size * 0.25f, velocity = Random.insideUnitSphere * 0.7f, startColor = Color.white, rotation = Random.value * 360f };
            if (Random.value > spent * 1.3f)
            {
                e.startSize = size * Random.Range(0.8f, 1.4f);
                e.startLifetime = Random.Range(0.16f, 0.32f);
                fire.Emit(e, 1);
            }
            if (Random.value > 0.45f) return;
            e.startSize = size * Random.Range(1.2f, 1.9f);
            e.startLifetime = Random.Range(0.45f, 0.85f);
            smoke.Emit(e, 1);
        }

        /// <summary>Something drops out of a jump (RSG-T177): a flare, and light dragged in along the way it came.</summary>
        public void Warp(Vector3 at, Color color, float size)
        {
            var e = new ParticleSystem.EmitParams { position = at, velocity = Vector3.zero, startColor = Color.white, startSize = 3.4f * size, startLifetime = 0.14f };
            hitGlow.Emit(e, 1);
            e.startColor = color;
            e.startSize = 6.5f * size;
            e.startLifetime = 0.34f;
            hitGlow.Emit(e, 1);
            for (int i = 0; i < 12; i++)
            {
                // Falling inward to the place it appears, so the eye is led there.
                Vector2 d = Random.insideUnitCircle.normalized * Random.Range(1.4f, 3f) * size;
                float life = Random.Range(0.16f, 0.3f);
                e.position = at + (Vector3)d + Vector3.forward * Random.Range(0f, 3f) * size;
                e.velocity = (at - e.position) / life;
                e.startColor = i % 3 == 0 ? Color.white : color;
                e.startSize = 0.2f * size;
                e.startLifetime = life;
                hitSparks.Emit(e, 1);
            }
        }

        /// <summary>A mote of light left behind by something flying in; a row of them shrinks to a point.</summary>
        public void Wake(Vector3 at, Color color, float size)
            => hitGlow.Emit(new ParticleSystem.EmitParams { position = at, velocity = Vector3.zero, startColor = color, startSize = size, startLifetime = 0.34f }, 1);

        static readonly Color LaserHit = new Color(0.4f, 1f, 0.95f), PlasmaHit = new Color(0.2f, 0.5f, 1f), PlasmaHot = new Color(0.7f, 0.88f, 1f);

        /// <summary>
        /// A shot lands (RSG-T100): a white flash, and sparks splashed back off the surface toward the ship. Plasma
        /// bursts: a bigger flash, a cloud of its own blue fire rolling outward and three times the sparks.
        /// </summary>
        public void Impact(Vector3 at, bool plasma)
        {
            at.z -= 0.5f;                                           // in front of what it hit, not inside it
            var e = new ParticleSystem.EmitParams { position = at, velocity = Vector3.zero, startColor = Color.white, startSize = plasma ? 2.6f : 1.1f, startLifetime = plasma ? 0.1f : 0.07f };
            hitGlow.Emit(e, 1);
            e.startColor = plasma ? PlasmaHit : LaserHit;
            e.startSize = plasma ? 4.6f : 1.9f;
            e.startLifetime = plasma ? 0.22f : 0.13f;
            hitGlow.Emit(e, 1);
            for (int i = 0; plasma && i < 9; i++)
            {
                Vector2 d = Random.insideUnitCircle.normalized;
                e.position = at + (Vector3)d * 0.3f;
                e.velocity = new Vector3(d.x, d.y, Random.Range(-0.6f, 0.1f)) * Random.Range(3f, 6.5f);
                e.startColor = i % 3 == 0 ? PlasmaHot : PlasmaHit;
                e.startSize = Random.Range(0.7f, 1.3f);
                e.startLifetime = Random.Range(0.2f, 0.38f);
                hitGlow.Emit(e, 1);
            }
            int n = plasma ? 20 : 7;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Random.insideUnitCircle;
                e.position = at;
                e.velocity = new Vector3(d.x, d.y, -Random.Range(0.15f, 0.7f)).normalized * Random.Range(7f, plasma ? 20f : 14f);
                e.startColor = i % 3 == 0 ? Color.white : plasma ? PlasmaHot : LaserHit;
                e.startSize = Random.Range(0.1f, 0.18f) * (plasma ? 1.4f : 1f);
                e.startLifetime = Random.Range(0.16f, plasma ? 0.45f : 0.3f);
                hitSparks.Emit(e, 1);
            }
        }

        /// <summary>The streamer of light a plasma ball draws out over this stretch of its way: thick and bright at the ball, gone in a moment.</summary>
        public void PlasmaWake(Vector3 from, Vector3 to)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt((to - from).magnitude / 0.55f), 1, 12);
            var e = new ParticleSystem.EmitParams { startColor = Color.white };
            for (int i = 0; i < n; i++)
            {
                e.position = Vector3.Lerp(from, to, (i + Random.value) / n) + Random.insideUnitSphere * 0.1f;
                e.velocity = Random.insideUnitSphere * 0.7f;
                e.startSize = Random.Range(0.6f, 1f);
                e.startLifetime = Random.Range(0.045f, 0.085f);
                wake.Emit(e, 1);
            }
        }

        /// <summary>A mote of energy crackling off a plasma ball in flight (RSG-T100).</summary>
        public void PlasmaMote(Vector3 at)
        {
            hitGlow.Emit(new ParticleSystem.EmitParams
            {
                position = at + Random.insideUnitSphere * 0.4f, velocity = Random.insideUnitSphere * 1.6f,
                startColor = Random.value < 0.3f ? PlasmaHot : PlasmaHit, startSize = Random.Range(0.25f, 0.5f), startLifetime = Random.Range(0.12f, 0.24f),
            }, 1);
        }

        public void RollBegin()
        {
            rollOn = true;
            landT = -1f;
            rollLast = -1f;
            tipL.Count = tipR.Count = 0;
        }

        /// <summary>How far through the roll the ship is (0..1) and where its wing tips are.</summary>
        public void RollProgress(float e, Vector3 left, Vector3 right)
        {
            if (!rollOn) return;
            // A new point every so often; between them the newest one rides the wing tip.
            if ((tipL.Count == 0 || e - rollLast >= 1f / (RollPoints - 4)) && tipL.Count < RollPoints) { tipL.Count++; tipR.Count++; rollLast = e; }
            tipL.Points[tipL.Count - 1] = left;
            tipR.Points[tipR.Count - 1] = right;
        }

        /// <summary>The ship has landed: the ribbons fade over RollFade seconds.</summary>
        public void RollLand() { if (rollOn) landT = 0f; }

        /// <summary>Feed this frame's engine positions, the ship's backward direction and how hard it burns (0 idling, 1 flat out).</summary>
        public void Exhaust(Vector3 left, Vector3 right, Vector3 back, float power)
        {
            fed = true;
            feedL = left;
            feedR = right;
            feedBack = back;
            throttle = Mathf.Clamp01(power);
        }

        public void Clear()
        {
            rollOn = false;
            tipL.Hide();
            tipR.Hide();
            flame.Clear();
            sparks.Clear();
            hitGlow.Clear();
            wake.Clear();
            hitSparks.Clear();
            fire.Clear();
            smoke.Clear();
            fed = feeding = false;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 eye = Juice.I != null && Juice.I.Cam != null ? Juice.I.Cam.transform.position : new Vector3(0f, 0f, Tunnel.CameraZ);

            TickRoll(dt, eye);
            TickThrusters(dt);
        }

        void TickRoll(float dt, Vector3 eye)
        {
            if (!rollOn) return;
            float fade = 1f;
            if (landT >= 0f)
            {
                landT += dt;
                fade = 1f - landT / RollFade;
                if (fade <= 0f) { rollOn = false; tipL.Hide(); tipR.Hide(); return; }
            }
            int n = tipL.Count;
            // To a point at the tail (RSG-T99), which is never far behind: the whole way across would be scribbled over the ring.
            float back = 0f, tail = RollTail * fade;
            for (int i = n - 1; i >= 0; i--)
            {
                if (i < n - 1) back += (tipL.Points[i + 1] - tipL.Points[i]).magnitude;
                tipL.Widths[i] = tipR.Widths[i] = RollWidth * Mathf.Clamp01(1f - back / Mathf.Max(0.01f, tail)) * fade;
            }
            tipL.Rebuild(eye, 0.25f + 0.6f * fade);
            tipR.Rebuild(eye, 0.25f + 0.6f * fade);
        }

        void TickThrusters(float dt)
        {
            if (!fed || dt <= 0f) { if (dt > 0f) feeding = false; fed = false; return; }
            fed = false;
            if (!feeding || (feedL - lastL).sqrMagnitude > 9f) { lastL = feedL; lastR = feedR; feeding = true; }   // a new ship: no streak from the old one
            flameDue += FlameRate * (1f + 0.7f * throttle) * dt;
            sparkDue += SparkRate * (0.6f + 2.4f * throttle) * dt;
            int n = Mathf.Min((int)flameDue, 40), s = Mathf.Min((int)sparkDue, 12);
            flameDue -= (int)flameDue;
            sparkDue -= (int)sparkDue;
            var e = new ParticleSystem.EmitParams();
            for (int i = 0; i < n * 2; i++)
            {
                // Spread along the way each engine moved this frame, so a fast turn leaves a flame and not a row of dots.
                float k = Random.value;
                e.position = (i % 2 == 0 ? Vector3.Lerp(lastL, feedL, k) : Vector3.Lerp(lastR, feedR, k)) + Random.insideUnitSphere * 0.05f;
                e.velocity = feedBack * Random.Range(6f, 10f) * (1f + 0.6f * throttle) + Random.insideUnitSphere * 0.9f;
                e.startLifetime = Random.Range(0.1f, 0.2f) * (1f + 0.7f * throttle);
                e.startSize = Random.Range(0.3f, 0.46f) * (1f + 0.35f * throttle);
                e.startColor = Color.white;
                flame.Emit(e, 1);
            }
            for (int i = 0; i < s * 2; i++)
            {
                e.position = i % 2 == 0 ? feedL : feedR;
                e.velocity = feedBack * Random.Range(5f, 12f) + Random.insideUnitSphere * 3f;
                e.startLifetime = Random.Range(0.25f, 0.55f);
                e.startSize = Random.Range(0.1f, 0.2f);
                e.startColor = Color.white;
                sparks.Emit(e, 1);
            }
            lastL = feedL;
            lastR = feedR;
        }
    }
}
