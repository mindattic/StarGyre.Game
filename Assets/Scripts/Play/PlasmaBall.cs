using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A ball of plasma made of nothing but particles (RSG-T247): a flickering white heart, blue gas churning round it, a wide soft
    /// glow and threads of light spat off its surface. There is no solid shape in it anywhere. What it leaves behind on its way is
    /// <see cref="Vfx.PlasmaWake"/>.
    /// </summary>
    public sealed class PlasmaBall : MonoBehaviour
    {
        static Material gas, light, glow;
        ParticleSystem[] all;

        public static PlasmaBall Create(Transform parent)
        {
            var go = new GameObject("Plasma");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<PlasmaBall>();
            if (gas == null)
            {
                gas = Look.Puffs(new Color(0.8f, 1.15f, 1.7f, 1f));
                gas.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 1;
                light = Look.Particle(1.9f);
                glow = Look.Particle(1f);
            }
            Color white = new Color(0.86f, 0.96f, 1f), sky = new Color(0.3f, 0.66f, 1f), blue = new Color(0.1f, 0.3f, 1f), deep = new Color(0.16f, 0.1f, 0.8f);
            b.all = new[]
            {
                b.Part("Glow", glow, 18f, 0.34f, 3f, 4.1f, 0.05f, 0f, blue, blue, deep, 0.5f, 0),
                b.Part("Gas", gas, 60f, 0.28f, 1.1f, 1.9f, 0.24f, 1.6f, sky, blue, deep, 0.9f, 1),
                b.Part("Heart", light, 40f, 0.12f, 0.35f, 0.65f, 0.09f, 0.4f, Color.white, white, sky, 0.8f, 2),
                b.Part("Threads", light, 34f, 0.13f, 0.06f, 0.12f, 0.3f, 7f, Color.white, sky, blue, 1f, 3),
            };
            return b;
        }

        ParticleSystem Part(string name, Material mat, float rate, float life, float small, float big, float within, float speed, Color hot, Color mid, Color cool, float alpha, int kind)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main;
            m.loop = m.prewarm = m.playOnAwake = true;
            m.duration = 1f;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;       // it is carried along with the ball
            m.maxParticles = 48;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life * 1.3f);
            m.startSize = new ParticleSystem.MinMaxCurve(small, big);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = rate;
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = true;
            s.shapeType = ParticleSystemShapeType.Sphere;
            s.radius = within;
            ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
            c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(hot, 0f), new GradientColorKey(mid, 0.4f), new GradientColorKey(cool, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.22f), new GradientAlphaKey(alpha * 0.7f, 0.55f), new GradientAlphaKey(0f, 1f) });
            c.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = -kind;
            if (kind == 1)
            {
                // Ragged clouds, each turning its own way.
                ParticleSystem.TextureSheetAnimationModule sheet = ps.textureSheetAnimation;
                sheet.enabled = true;
                sheet.numTilesX = sheet.numTilesY = 2;
                sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                ParticleSystem.RotationOverLifetimeModule turn = ps.rotationOverLifetime;
                turn.enabled = true;
                turn.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
            }
            if (kind == 3)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.09f;
                r.lengthScale = 1.5f;
            }
            return ps;
        }

        /// <summary>Begin again, already burning.</summary>
        public void Light()
        {
            gameObject.SetActive(true);
            foreach (ParticleSystem p in all) { p.Clear(); p.Play(); }
        }
    }
}
