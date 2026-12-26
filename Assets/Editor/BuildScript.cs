using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StarGyre.EditorTools
{
    /// <summary>
    /// Project setup and batch builds (RSG-T4, RSG-T5, RSG-T32, RSG-T33). Unity 7 has no built-in pipeline, so this
    /// makes the URP asset (HDR on for bloom), the two base materials the game clones at runtime (kept in Resources
    /// so their shaders ship), the one empty scene the game boots into, and the player settings: landscape only,
    /// Input System, an Android ARM64 IL2CPP build.
    /// </summary>
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string PipelinePath = "Assets/Settings/StarGyreURP.asset";
        const string RendererPath = "Assets/Settings/StarGyreURP_Renderer.asset";
        const string MaterialDir = "Assets/Resources/Materials";

        [MenuItem("StarGyre/Setup Project")]
        public static void Setup()
        {
            EnsurePipeline();
            EnsureMaterials();
            EnsureScene();
            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[StarGyre] project set up");
        }

        public static void SetupAndExit()
        {
            Setup();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        [MenuItem("StarGyre/Build Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Build/Windows/StarGyre.exe");

        [MenuItem("StarGyre/Build Android APK")]
        public static void BuildAndroid()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, "Build/Android/StarGyre.apk");
        }

        static void Build(BuildTarget target, string outPath)
        {
            Setup();
            // STARGYRE_DEV=1: a build that can name what each frame spends its time on (Dev/FrameProfile.cs), in Build/Dev.
            bool timed = System.Environment.GetEnvironmentVariable("STARGYRE_DEV") == "1";
            if (timed) outPath = outPath.Replace("Build/Windows/", "Build/Dev/");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outPath,
                target = target,
                options = timed ? BuildOptions.Development : BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[StarGyre] build " + report.summary.result + " -> " + outPath + " (" + report.summary.totalSize + " bytes)");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static void EnsurePipeline()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (asset == null)
            {
                Directory.CreateDirectory("Assets/Settings");
                var data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, RendererPath);
                asset = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(asset, PipelinePath);
            }
            asset.supportsHDR = true;
            asset.msaaSampleCount = 1;
            asset.supportsCameraDepthTexture = true;   // the distance veil reads it (RSG-T144)
            // Soft shadows (RSG-T323): only the asset can say that plain lit materials keep the variant for them.
            var saved = new SerializedObject(asset);
            foreach (string name in new[] { "m_MainLightShadowsSupported", "m_SoftShadowsSupported" })
            {
                SerializedProperty on = saved.FindProperty(name);
                if (on != null) on.boolValue = true; else Debug.LogError("[StarGyre] the pipeline has no " + name + ": shadows may be hard or missing");
            }
            saved.ApplyModifiedPropertiesWithoutUndo();
            EnsurePostProcessData(asset);
            EditorUtility.SetDirty(asset);
            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        /// <summary>
        /// Post-processing (bloom) needs the renderer's PostProcessData; a renderer made with CreateInstance may not
        /// have it, so point it at URP's own default when it's missing. Found by reflection to stay version-tolerant.
        /// </summary>
        static void EnsurePostProcessData(UniversalRenderPipelineAsset asset)
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (data == null) return;
            data.copyDepthMode = CopyDepthMode.AfterOpaques;   // in time for the distance veil, which draws before transparents (RSG-T144)
            EditorUtility.SetDirty(data);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = typeof(UniversalRendererData).GetField("postProcessData", flags)
                              ?? typeof(UniversalRendererData).GetField("m_PostProcessData", flags);
            if (field == null) { Debug.Log("[StarGyre] no postProcessData field; assuming URP handles it"); return; }
            if (field.GetValue(data) as Object != null) return;
            string[] guids = AssetDatabase.FindAssets("t:PostProcessData", new[] { "Packages/com.unity.render-pipelines.universal" });
            foreach (string g in guids)
            {
                var ppd = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(g));
                if (ppd != null && field.FieldType.IsInstanceOfType(ppd))
                {
                    field.SetValue(data, ppd);
                    EditorUtility.SetDirty(data);
                    Debug.Log("[StarGyre] post-process data: " + AssetDatabase.GUIDToAssetPath(g));
                    return;
                }
            }
            Debug.LogWarning("[StarGyre] PostProcessData asset not found; bloom may not render");
        }

        static void EnsureMaterials()
        {
            Directory.CreateDirectory(MaterialDir);
            MakeMaterial("flat-lit-00", "Universal Render Pipeline/Lit", m =>
            {
                m.SetFloat("_Smoothness", 0.38f);
                m.SetFloat("_Metallic", 0.15f);
            });
            MakeMaterial("flat-lit-glow-00", "Universal Render Pipeline/Lit", m =>
            {
                m.SetFloat("_Smoothness", 0.38f);
                m.SetFloat("_Metallic", 0.15f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.5f, 0.5f, 0.5f));
                // Not None: URP's importer takes that to mean "no emission" and clears the keyword (RSG-T158).
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });
            KeepEmission("flat-lit-glow-00");
            MakeMaterial("glow-unlit-00", "Universal Render Pipeline/Unlit", m => { });
            // The enemy sprites (RSG-T90): alpha blended, seen from both sides, still fogged by distance.
            MakeMaterial("sprite-unlit-00", "Universal Render Pipeline/Unlit", m =>
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
            });
            // The thrusters' flames (RSG-T95): additive, so overlapping particles burn brighter. Its camera fade is run backwards,
            // full close by and nothing in the distance, so that lights go into the haze just where solid things do (RSG-T287).
            MakeMaterial("particle-add-00", "Universal Render Pipeline/Particles/Unlit", m =>
            {
                m.SetFloat("_CameraFadingEnabled", 1f);
                m.SetVector("_CameraFadeParams", new Vector4(136f, -1f / 58f, 0f, 0f));      // SkyDome.VeilEnd and VeilStart
                m.EnableKeyword("_FADING_ON");
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 2f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.One);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
            });
            // The sky dome's vertex-coloured gradient (RSG-T77): URP's particle unlit shader multiplies in vertex colour.
            MakeMaterial("sky-vertex-00", "Universal Render Pipeline/Particles/Unlit", m =>
            {
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);
                m.renderQueue = (int)RenderQueue.Background;
            });
        }

        /// <summary>Without the keyword in the saved material the emission shader variant is stripped from the build, and nothing lit glows.</summary>
        static void KeepEmission(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/" + name + ".mat");
            if (m == null) return;
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            if (!m.IsKeywordEnabled("_EMISSION")) Debug.LogError("[StarGyre] " + name + " lost its emission keyword: lit things won't glow");
        }

        static void MakeMaterial(string name, string shaderName, System.Action<Material> setup)
        {
            string path = MaterialDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogError("[StarGyre] shader missing: " + shaderName); return; }
            m = new Material(shader);
            setup(m);
            AssetDatabase.CreateAsset(m, path);
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // Fog on in the scene so the linear-fog shader variants survive build stripping.
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogStartDistance = 40f;
                RenderSettings.fogEndDistance = 135f;
                Directory.CreateDirectory("Assets/Scenes");
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "MindAttic";
            PlayerSettings.productName = "Star Gyre";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.enableFrameTimingStats = true;      // the governor asks what the graphics card takes (Core/Quality.cs)

            // The icon of every platform without its own; the Windows program gets its sizes one by one (ExeIcon.cs, RSG-T343).
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/icon-1024.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.mindattic.stargyre");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.bundleVersion = "0.1.0";
        }
    }
}
