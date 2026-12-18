using System.IO;
using Okey.Game;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Okey.EditorTools
{
    public static class ProjectSetup
    {
        public const string Main = "Assets/Scenes/Main.unity";

        [MenuItem("Okey/Kurulum")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (var folder in new[] { "Scenes", "Settings" })
                if (!AssetDatabase.IsValidFolder("Assets/" + folder)) AssetDatabase.CreateFolder("Assets", folder);

            const string rendererPath = "Assets/Settings/KahveRenderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (!renderer)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }
            const string path = "Assets/Settings/KahveURP.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (!pipeline)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.maxAdditionalLightsCount = 4;
                AssetDatabase.CreateAsset(pipeline, path);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
            PlayerSettings.companyName = PlayerSettings.productName = "Okey 101 Kahvehane";
            PlayerSettings.runInBackground = true;
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("activeInputHandler").intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            const string prefabPath = "Assets/Settings/Session.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!prefab)
            {
                var obj = new GameObject("Session", typeof(NetworkObject), typeof(Session));
                prefab = PrefabUtility.SaveAsPrefabAsset(obj, prefabPath);
                Object.DestroyImmediate(obj);
            }
            var root = new GameObject("Bootstrap");
            var manager = root.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = root.AddComponent<UnityTransport>(), EnableSceneManagement = false
            };
            var app = root.AddComponent<Bootstrap>();
            app.sessionPrefab = prefab;
            app.lit = Shader.Find("Universal Render Pipeline/Lit");
            app.unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (!app.lit || !app.unlit || !prefab) throw new System.Exception("Eksik sahne bağımlılığı");
            app.PreparePropMaterials();
            if (!EditorSceneManager.SaveScene(scene, Main)) throw new IOException(Main);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Main, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("OKEY setup OK: Main + URP + Input System");
        }
    }

    public static class BuildTools
    {
        [MenuItem("Okey/Windows Derle")]
        public static void BuildWindows()
        {
            Directory.CreateDirectory("Builds/Windows");
            var report = BuildPipeline.BuildPlayer(new[] { ProjectSetup.Main }, "Builds/Windows/Okey101.exe",
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log($"OKEY Windows {report.summary.result} errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Derleme başarısız");
        }
    }
}
