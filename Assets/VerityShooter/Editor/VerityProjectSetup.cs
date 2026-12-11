using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace VerityShooter.EditorTools
{
    /// <summary>
    /// One-click project configuration: creates the URP pipeline asset, an empty boot
    /// scene, registers it in the build settings, applies player settings and can build
    /// the Windows player. Everything the game needs is generated at runtime, so the
    /// boot scene is intentionally empty.
    /// </summary>
    public static class VerityProjectSetup // VERITY_BUILD_FLOW_FIX_20261209
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        public const string SettingsFolder = "Assets/Settings";
        public const string RendererPath = SettingsFolder + "/VerityUniversalRenderer.asset";
        public const string PipelinePath = SettingsFolder + "/VerityURPAsset.asset";
        public const string BuildFolder = "Build/Windows";
        public const string BuildPath = BuildFolder + "/VerityShooter.exe";

        [MenuItem("Verity Shooter/Setup Project (URP, Scene, Player)", priority = 1)]
        public static void SetupFromMenu()
        {
            Setup();
            EditorUtility.DisplayDialog("Verity Shooter",
                "Project configured.\n\nURP asset: " + PipelinePath +
                "\nScene: " + ScenePath + "\n\nPress Play in Main.unity.", "OK");
        }

        [MenuItem("Verity Shooter/Build Windows Player", priority = 2)]
        public static void BuildFromMenu()
        {
            string result = BuildWindows();
            EditorUtility.DisplayDialog("Verity Shooter", result, "OK");
        }

        public static void SetupFromCommandLine()
        {
            Setup();
            Debug.Log("[VeritySetup] Project setup complete.");
        }

        public static void BuildWindowsFromCommandLine()
        {
            string result = BuildWindows();
            Debug.Log("[VerityBuild] " + result);
        }

        public static void Setup()
        {
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Settings");

            UniversalRenderPipelineAsset pipeline = EnsurePipeline();
            EnsureBootScene();
            ConfigurePlayer();
            ApplyPipelineEverywhere();
            EnsureAlwaysIncludedShaders();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VeritySetup] URP asset: " + PipelinePath);
            Debug.Log("[VeritySetup] Boot scene: " + ScenePath);
            if (pipeline == null) Debug.LogWarning("[VeritySetup] Pipeline reference was reloaded during setup.");
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static UniversalRenderPipelineAsset EnsurePipeline()
        {
            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline != null) return pipeline;

            UniversalRendererData renderer =
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.name = "Verity Universal Renderer";
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.name = "Verity URP Asset";
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[VeritySetup] Created URP pipeline at " + PipelinePath);
            return pipeline;
        }

        private static void EnsureBootScene()
        {
            SceneAsset existing = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (existing == null)
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("[VeritySetup] Created empty boot scene.");
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Verity Shooter Fan Remake";
            PlayerSettings.productName = "Verity Shooter";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Standalone, ApiCompatibilityLevel.NET_Standard);

            // Use the new Input System (both backends so the legacy fallback keeps working).
            Object[] settingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settingsAssets != null && settingsAssets.Length > 0)
            {
                SerializedObject serialized = new SerializedObject(settingsAssets[0]);
                SerializedProperty handler = serialized.FindProperty("activeInputHandler");
                if (handler != null)
                {
                    handler.intValue = 2;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void ApplyPipelineEverywhere()
        {
            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                Debug.LogError("[VeritySetup] URP asset missing at " + PipelinePath);
                return;
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;

            // Persist the graphics assignment (defaultRenderPipeline is a runtime property).
            Object[] graphicsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsAssets != null && graphicsAssets.Length > 0)
            {
                SerializedObject serialized = new SerializedObject(graphicsAssets[0]);
                SerializedProperty custom = serialized.FindProperty("m_CustomRenderPipeline");
                if (custom != null)
                {
                    custom.objectReferenceValue = pipeline;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (pipeline != null) EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
            Debug.Log("[VeritySetup] URP assigned as the default render pipeline.");
        }

        private static readonly string[] RequiredShaders =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "Skybox/Procedural",
            "Standard",
            "Unlit/Color",
            "Unlit/Transparent",
            "Unlit/Texture"
        };

        /// <summary>
        /// The game builds every material at runtime with Shader.Find, so those shaders
        /// must survive build-time shader stripping. Add them to Always Included Shaders.
        /// </summary>
        private static void EnsureAlwaysIncludedShaders()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0) return;

            SerializedObject serialized = new SerializedObject(assets[0]);
            SerializedProperty list = serialized.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;

            for (int s = 0; s < RequiredShaders.Length; s++)
            {
                Shader shader = Shader.Find(RequiredShaders[s]);
                if (shader == null)
                {
                    Debug.LogWarning("[VeritySetup] Shader not found: " + RequiredShaders[s]);
                    continue;
                }

                bool present = false;
                for (int i = 0; i < list.arraySize; i++)
                {
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    {
                        present = true;
                        break;
                    }
                }
                if (present) continue;

                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                Debug.Log("[VeritySetup] Always include shader: " + RequiredShaders[s]);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static string BuildWindows()
        {
            Setup();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            }

            Directory.CreateDirectory(BuildFolder);
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.GetFullPath(BuildPath),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
            UnityEditor.Build.Reporting.BuildSummary summary = report.summary;
            string message = "Build " + summary.result + ": " + summary.outputPath +
                             " (" + (summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB, " +
                             summary.totalErrors + " errors, " + summary.totalWarnings + " warnings)";

            if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new BuildFailedException(message);
            }
            return message;
        }
    }
}
