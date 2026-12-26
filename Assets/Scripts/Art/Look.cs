using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Materials for the flat-shaded neon look (RSG-T29). Two base materials ship in Resources (made by the
    /// editor build script so their URP shaders are included in players): a lit one for hulls and an unlit
    /// one for glowing trim, shots and effects. HDR colours on the unlit one are what the bloom picks up.
    /// </summary>
    public static class Look
    {
        static Material paintBase, litBase, litEmissiveBase, glowBase;
        static readonly Dictionary<long, Material> cache = new Dictionary<long, Material>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), CameraFade = Shader.PropertyToID("_CameraFadeParams");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor"), Dim = Shader.PropertyToID("_Dim");

        static void Ensure()
        {
            if (litBase != null) return;
            litBase = Resources.Load<Material>("Materials/flat-lit-00");
            litEmissiveBase = Resources.Load<Material>("Materials/flat-lit-glow-00");
            glowBase = Resources.Load<Material>("Materials/glow-unlit-00");
            if (litBase == null) litBase = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (litEmissiveBase == null) litEmissiveBase = litBase;
            paintBase = litEmissiveBase;     // kept: the worn shader has no place for a painted map
            // A plain colour is never dead flat: it has the faint wear of a used thing, and the light the skins have (RSG-T290).
            Shader worn = Resources.Load<Shader>("Shaders/Skin");
            Texture2D wear = Resources.Load<Texture2D>("Surfaces/wear");
            if (worn != null && worn.isSupported && wear != null)
            {
                litBase = litEmissiveBase = new Material(worn) { name = "flat-worn" };
                litBase.SetTexture("_Pattern", wear);
                litBase.SetTexture("_Bumps", Resources.Load<Texture2D>("Surfaces/wear-n"));
                litBase.SetFloat("_Tile", 7f);
                litBase.SetFloat("_Relief", 0.8f);
                litBase.SetFloat("_Smoothness", 0.34f);
                litBase.SetFloat("_Same", 1f);
                litBase.SetFloat("_Calm", 1f);
            }
            if (glowBase == null) glowBase = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        }

        static long KeyOf(Color c, float glow, int kind)
        {
            int r = Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255), g = Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255), b = Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255);
            int a = Mathf.RoundToInt(Mathf.Clamp01(c.a) * 255);
            int gl = Mathf.RoundToInt(Mathf.Clamp(glow, 0f, 60f) * 10f);
            return ((long)kind << 50) | ((long)gl << 32) | ((long)r << 24) | ((long)g << 16) | ((long)b << 8) | (long)a;
        }

        /// <summary>A lit hull colour, with an optional self-glow (emission) of the same hue.</summary>
        public static Material Lit(Color c, float emission = 0f)
        {
            Ensure();
            long k = KeyOf(c, emission, 1);
            if (cache.TryGetValue(k, out Material m) && m != null) return m;
            m = new Material(emission > 0f ? litEmissiveBase : litBase) { name = "lit-" + k };
            m.SetColor(BaseColor, c);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor(EmissionColor, c * emission);
            }
            else m.SetColor(EmissionColor, Color.black);
            cache[k] = m;
            return m;
        }

        /// <summary>A new material for a hull with its own painted map and map of lights (_BaseMap, _EmissionMap): the plain colours' shader has neither.</summary>
        public static Material Painted(string name)
        {
            Ensure();
            var m = new Material(paintBase) { name = name };
            m.EnableKeyword("_EMISSION");
            return m;
        }

        /// <summary>An unlit glowing colour; intensity above 1 blooms.</summary>
        public static Material Glow(Color c, float intensity = 2f)
        {
            Ensure();
            long k = KeyOf(c, intensity, 2);
            if (cache.TryGetValue(k, out Material m) && m != null) return m;
            m = new Material(glowBase) { name = "glow-" + k };
            Color hdr = c * intensity;
            hdr.a = c.a;
            m.SetColor(BaseColor, hdr);
            cache[k] = m;
            return m;
        }

        static Texture2D softDot;

        /// <summary>Additive, soft-edged particles (RSG-T95), coloured by each particle; intensity above 1 blooms.</summary>
        public static Material Particle(float intensity)
        {
            var source = Resources.Load<Material>("Materials/particle-add-00");
            Material m = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            if (softDot == null)
            {
                const int n = 64;
                softDot = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "soft dot", wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int i = 0; i < px.Length; i++)
                {
                    float x = (i % n + 0.5f) / n * 2f - 1f, y = (i / n + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                    px[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * a * (3f - 2f * a) * 255f));
                }
                softDot.SetPixels32(px);
                softDot.Apply(false, true);
            }
            m.SetTexture("_BaseMap", softDot);
            SkyDome.Hazed(m, x => x.SetVector(CameraFade, new Vector4(SkyDome.VeilEnd, 1f / (SkyDome.VeilStart - SkyDome.VeilEnd), 0f, 0f)));      // it goes into the haze where solid things do
            m.SetColor(BaseColor, new Color(intensity, intensity, intensity, 1f));
            return m;
        }

        /// <summary>Smoke: soft clouds that darken what is behind them, coloured by each particle (RSG-T177).</summary>
        public static Material Smoke()
        {
            Material m = Particle(1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 5;      // the fire burns in front of it
            var clouds = Resources.Load<Texture2D>("Surfaces/mist");
            if (clouds != null) m.SetTexture("_BaseMap", clouds);
            return m;
        }

        static readonly Mesh[] cloudCards = new Mesh[16];

        /// <summary>One of four soft clouds as a flat 2x2 card (radius 1) facing the camera, for <see cref="Cloud"/> (RSG-T174); each of
        /// the sixteen cards turns over in its own way (RSG-T289).</summary>
        public static Mesh CloudCard(int i)
        {
            int one = (i % 16 + 16) % 16;
            return cloudCards[one] != null ? cloudCards[one] : cloudCards[one] = KeptCard(one);
        }
        static Mesh KeptCard(int one) => MeshKit.Keep("cloud " + one, () => MakeCard(one));

        static Mesh MakeCard(int one)
        {
            int i = one % 4;
            float u = i % 2 * 0.5f, v = i / 2 * 0.5f, seed = one * 1.37f + 0.5f;
            var m = new Mesh
            {
                name = "cloud " + one,
                vertices = new[] { new Vector3(-1f, -1f), new Vector3(1f, -1f), new Vector3(1f, 1f), new Vector3(-1f, 1f) },
                uv = new[] { new Vector2(u, v), new Vector2(u + 0.5f, v), new Vector2(u + 0.5f, v + 0.5f), new Vector2(u, v + 0.5f) },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
            };
            // What Roil reads: the place on the card, which card it is, and that it is one.
            m.SetUVs(1, new[] { new Vector4(-1f, -1f, seed, 1f), new Vector4(1f, -1f, seed, 1f), new Vector4(1f, 1f, seed, 1f), new Vector4(-1f, 1f, seed, 1f) });
            return m;
        }

        /// <summary>Soft cloud in one colour: glowing gas adds its light; otherwise it hides what is behind it, by its alpha. It roils (RSG-T289).</summary>
        public static Material Cloud(Color c, bool glowing) => Roil(c, glowing, glowing ? 0.12f : 0.2f);

        static Shader roil;
        static bool roilTried;

        /// <summary>
        /// Cloud that turns over, billow rising through billow, lit on one side (RSG-T289), for <see cref="CloudCard"/>. mix is how far its
        /// colour wanders to the stage's other hues, pulse how strongly a slow light comes and goes within, speed how fast it turns.
        /// </summary>
        public static Material Roil(Color c, bool glowing, float mix, float pulse = 0f, float speed = 1f)
        {
            if (!roilTried) { roilTried = true; roil = Churn.Of("Roil"); }
            if (roil == null) return StillCloud(c, glowing);
            var m = new Material(roil) { name = "roil", renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 30 };
            m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Surfaces/mist"));
            float past = (float)(glowing ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_DstBlend", past);
            m.SetFloat("_DstBlendAlpha", past);
            SkyDome.Hazed(m, x => x.SetVector(CameraFade, new Vector4(SkyDome.VeilEnd, 1f / (SkyDome.VeilStart - SkyDome.VeilEnd), 0f, 0f)));
            m.SetFloat("_Mix", mix);
            m.SetFloat("_Pulse", pulse);
            m.SetFloat("_Speed", speed);
            m.SetColor(BaseColor, c);
            return m;
        }

        /// <summary>For particles that each show one of the four small clouds of the sheet (RSG-T332). <see cref="Cloud"/> is for cards only: on a particle it fills the whole square.</summary>
        public static Material Puffs(Color c) => StillCloud(c, true);

        static Material StillCloud(Color c, bool glowing)
        {
            Material m = Smoke();
            if (glowing)
            {
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            }
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 30;
            m.SetColor(BaseColor, c);
            return m;
        }

        static Mesh halo;

        /// <summary>A flat 1x1 card for <see cref="Particle"/> materials: a soft round glow on a solid thing (RSG-T100).</summary>
        public static Mesh HaloCard => halo != null ? halo : halo = MeshKit.Keep("halo", () => new Mesh       // kept, so that no one thing's end takes it from all the rest
        {
            name = "halo",
            vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
            uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
            colors = new[] { Color.white, Color.white, Color.white, Color.white },
            triangles = new[] { 0, 2, 1, 0, 3, 2 },
        });

        /// <summary>A <see cref="Particle"/> material in one colour, for <see cref="HaloCard"/>.</summary>
        public static Material Halo(Color c, float intensity)
        {
            Material m = Particle(1f);
            Color hdr = c * intensity;
            hdr.a = 1f;
            m.SetColor(BaseColor, hdr);
            return m;
        }

        static MaterialPropertyBlock tintBlock;

        /// <summary>
        /// Override one renderer's colours without a new material (RSG-T54): base is the lit or unlit colour, emission
        /// the lit glow. Pass fade 1 to clear the override and show the material as it is.
        /// </summary>
        public static void Fade(Renderer r, Color baseColor, Color emission, float fade)
        {
            if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
            if (fade >= 1f) { r.SetPropertyBlock(null); return; }
            Color b = baseColor * fade; b.a = baseColor.a;
            tintBlock.Clear();
            tintBlock.SetColor(BaseColor, b);
            tintBlock.SetColor(EmissionColor, emission * fade);
            tintBlock.SetFloat(Dim, fade);     // a skin's windows and veins (RSG-T173)
            r.SetPropertyBlock(tintBlock);
        }

        /// <summary>The bright white used for hit flashes.</summary>
        public static Material Flash => Glow(Color.white, 3f);

        // The palette: original, neon on deep space.
        public static readonly Color Ship = new Color(0.82f, 0.86f, 0.95f);
        public static readonly Color ShipTrim = new Color(0.25f, 0.95f, 1f);
        public static readonly Color ShipEngine = new Color(1f, 0.55f, 0.15f);
        public static readonly Color PlayerShot = new Color(0.4f, 1f, 0.95f);
        public static readonly Color EnemyShot = new Color(1f, 0.25f, 0.55f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        public static readonly Color Danger = new Color(1f, 0.18f, 0.2f);
    }
}
