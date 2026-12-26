using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StarGyre
{
    /// <summary>
    /// Camera and feedback (RSG-T12): a perspective camera looking down the tunnel, trauma-based screen shake,
    /// hit-stop, a full-screen flash, and URP bloom, and a clench of dark at the edges when the player is hit.
    /// </summary>
    public sealed class Juice : MonoBehaviour
    {
        public static Juice I { get; private set; }
        public Camera Cam { get; private set; }

        float trauma;
        float hitStopLeft;
        float flashAlpha;
        Color flashColor = Color.white;
        float clench;
        Volume volume;
        Bloom bloom;
        Vignette vignette;
        Vector3 basePos = new Vector3(0f, 0f, Tunnel.CameraZ);
        float roll;

        const float FullBloom = 1.35f;
        static float bloomStrength = 1f;
        /// <summary>How strongly bright things glow, 0 (none) to 1 (as designed), up to 2. It may change at any time (RSG-T291).</summary>
        public static float BloomStrength
        {
            get => bloomStrength;
            set
            {
                bloomStrength = Mathf.Clamp(value, 0f, 2f);
                if (I == null || I.bloom == null) return;
                I.bloom.active = bloomStrength > 0.001f;
                I.bloom.intensity.Override(FullBloom * bloomStrength);
            }
        }

        void Awake()
        {
            I = this;
            var camGo = new GameObject("Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(transform, false);
            Cam = camGo.AddComponent<Camera>();
            Cam.fieldOfView = 60f;
            Cam.nearClipPlane = 0.3f;
            Cam.farClipPlane = 400f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.01f, 0.01f, 0.03f);
            Cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();
            var extra = camGo.AddComponent<UniversalAdditionalCameraData>();
            extra.renderPostProcessing = true;
            extra.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camGo.transform.position = basePos;

            var volGo = new GameObject("PostFX");
            volGo.transform.SetParent(transform, false);
            volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(FullBloom * bloomStrength);
            bloom.threshold.Override(0.85f);
            bloom.scatter.Override(0.65f);
            vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(Edges);
            vignette.smoothness.Override(0.5f);
            volume.sharedProfile = profile;

            var lightGo = new GameObject("Key Light");
            lightGo.transform.SetParent(transform, false);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            light.color = new Color(0.95f, 0.92f, 1f);
            Lighting.Key = light;           // turned and coloured to each place from here on (RSG-T323)
            lightGo.transform.rotation = Quaternion.Euler(35f, 20f, 0f);
            var fillGo = new GameObject("Fill Light");
            fillGo.transform.SetParent(transform, false);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.45f;
            fill.color = new Color(0.45f, 0.55f, 1f);
            Lighting.Fill = fill;
            fillGo.transform.rotation = Quaternion.Euler(-30f, -150f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.36f, 0.44f);
        }

        public void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount * Tuning.D.shakeScale);

        public void HitStop(float seconds)
        {
            if (!Tuning.D.hitStop) return;
            hitStopLeft = Mathf.Max(hitStopLeft, seconds);
        }

        public void Flash(Color c, float alpha)
        {
            flashColor = c;
            flashAlpha = Mathf.Max(flashAlpha, alpha);
        }

        const float Edges = 0.32f;
        /// <summary>The edges of the picture darken for a moment. Nothing is split or blurred by it: the picture stays sharp (RSG-T345).</summary>
        public void Clench(float amount) => clench = Mathf.Max(clench, Mathf.Clamp01(amount));

        /// <summary>A quick field-of-view punch in degrees (positive widens), easing in and settling back (RSG-T78). It
        /// is applied as a change on top of whatever the camera's FOV already is.</summary>
        public void Kick(float degrees) { if (Mathf.Abs(degrees) > Mathf.Abs(fovTarget)) fovTarget = degrees; }
        float fovTarget, fovKick, fovApplied;

        /// <summary>A slow camera bank, e.g. during warps.</summary>
        public float Bank { get; set; }

        /// <summary>Take whole turns off the camera's roll and its target together, so a spin of full turns ends without
        /// unwinding (RSG-T60).</summary>
        public void ShiftRoll(float deg) { roll -= deg; }

        /// <summary>A slow camera offset: the rail car heaving through a coaster's turns and drops (RSG-T56).</summary>
        public Vector3 Sway { get; set; }
        Vector3 sway;

        /// <summary>The sector look last set; the sky dome reads it to tell open space from scenery (RSG-T77).</summary>
        public Theme Theme { get; private set; }

        public void SetTheme(Theme t)
        {
            Theme = t;
            Cam.backgroundColor = t.Background;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = t.Fog;
            RenderSettings.fogStartDistance = t.FogStart;   // 40 / 135 unless a rail sector closes it in (RSG-T52)
            RenderSettings.fogEndDistance = t.FogEnd;
        }

        // The whole ring stays in view on a screen narrower than it is high, or nearly (RSG-T311): the view opens up as it narrows.
        const float BaseFov = 60f, RingHalf = 0.68f;
        float shapeFov = BaseFov;

        void FitShape()
        {
            float half = Mathf.Max(Mathf.Tan(BaseFov * 0.5f * Mathf.Deg2Rad), RingHalf / Mathf.Max(0.2f, Cam.aspect));
            float want = 2f * Mathf.Atan(half) * Mathf.Rad2Deg;
            if (Mathf.Abs(want - shapeFov) < 0.01f) return;
            Cam.fieldOfView += want - shapeFov;
            shapeFov = want;
        }

        void Update()
        {
            FitShape();
            float dt = Time.unscaledDeltaTime;
            if (Game.I != null && Game.I.Paused) hitStopLeft = 0f;
            else if (hitStopLeft > 0f)
            {
                hitStopLeft -= dt;
                Time.timeScale = hitStopLeft > 0f ? 0.06f : 1f;
            }
            trauma = Mathf.Max(0f, trauma - dt * 1.4f);
            float s = trauma * trauma;
            float tt = Time.unscaledTime * 31f;
            Vector3 off = new Vector3(Mathf.PerlinNoise(tt, 0.1f) - 0.5f, Mathf.PerlinNoise(0.7f, tt) - 0.5f, 0f) * 1.6f * s;
            roll = Mathf.Lerp(roll, Bank, 1f - Mathf.Exp(-dt * 3f));
            float twist = (Mathf.PerlinNoise(tt * 0.5f, 5f) - 0.5f) * 6f * s + roll;
            sway = Vector3.Lerp(sway, Sway, 1f - Mathf.Exp(-dt * 2.5f));
            Cam.transform.position = basePos + off + sway;
            Cam.transform.rotation = Quaternion.Euler(0f, 0f, twist);

            clench = Mathf.Max(0f, clench - dt * 2.2f);
            vignette.intensity.Override(Edges + 0.14f * clench);
            // FOV kick (RSG-T78): the target decays, the kick chases it fast, and only the change is applied.
            fovTarget *= Mathf.Exp(-dt * 7f);
            if (Mathf.Abs(fovTarget) < 0.01f) fovTarget = 0f;
            fovKick = Mathf.Lerp(fovKick, fovTarget, 1f - Mathf.Exp(-dt * 28f));
            if (fovTarget == 0f && Mathf.Abs(fovKick) < 0.01f) fovKick = 0f;
            if (fovKick != fovApplied) { Cam.fieldOfView += fovKick - fovApplied; fovApplied = fovKick; }
            flashAlpha = Mathf.Max(0f, flashAlpha - dt * 3.5f);
        }

        void OnGUI()
        {
            if (flashAlpha <= 0.001f) return;
            GUI.depth = -50;
            Color c = flashColor;
            c.a = flashAlpha;
            GUI.color = c;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
