using System.IO;
using System.IO.Compression;
using System.Linq;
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

            PlayerSettings.colorSpace = ColorSpace.Linear;
            var renderer = Renderer("KahveRenderer");
            var simple = Renderer("KahveSimple");
            AddOcclusion(renderer);
            const string path = "Assets/Settings/KahveURP.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (!pipeline)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, path);
            }
            var urp = new SerializedObject(pipeline);
            var list = urp.FindProperty("m_RendererDataList");
            list.arraySize = 2;
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            list.GetArrayElementAtIndex(1).objectReferenceValue = simple;
            urp.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            urp.FindProperty("m_SoftShadowsSupported").boolValue = true;
            urp.ApplyModifiedPropertiesWithoutUndo();
            pipeline.maxAdditionalLightsCount = 8;
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 12;
            pipeline.additionalLightsShadowmapResolution = 1024;
            pipeline.supportsHDR = true;
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
            PlayerSettings.companyName = PlayerSettings.productName = "Okey 101 Kahvehane";
            PlayerSettings.bundleVersion = "1.11.0";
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
            app.art = ArtSetup.Generate(app.lit);
            var volume = root.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = Profile();
            if (!EditorSceneManager.SaveScene(scene, Main)) throw new IOException(Main);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Main, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"OKEY kurulum tamamlandı. {app.art.models.Length} model, {app.art.characters.Count(c => c)} karakter.");
        }

        static UniversalRendererData Renderer(string name)
        {
            string path = $"Assets/Settings/{name}.asset";
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (!data)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, path);
            }
            data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (!data.postProcessData) throw new IOException("URP efekt verisi bulunamadı.");
            data.SetDirty();
            EditorUtility.SetDirty(data);
            return data;
        }

        static void AddOcclusion(UniversalRendererData data)
        {
            var ao = data.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
            if (!ao)
            {
                ao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ao.name = "SSAO";
                AssetDatabase.AddObjectToAsset(ao, data);
                data.rendererFeatures.Add(ao);
                var renderer = new SerializedObject(data);
                var ids = renderer.FindProperty("m_RendererFeatureMap");
                ids.arraySize = data.rendererFeatures.Count;
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ao, out _, out long id);
                ids.GetArrayElementAtIndex(ids.arraySize - 1).longValue = id;
                renderer.ApplyModifiedPropertiesWithoutUndo();
            }
            var feature = new SerializedObject(ao);
            var settings = feature.FindProperty("m_Settings");
            settings.FindPropertyRelative("Downsample").boolValue = true;
            settings.FindPropertyRelative("Intensity").floatValue = 1.55f;
            settings.FindPropertyRelative("Radius").floatValue = .12f;
            settings.FindPropertyRelative("Falloff").floatValue = 9;
            settings.FindPropertyRelative("DirectLightingStrength").floatValue = .33f;
            feature.ApplyModifiedPropertiesWithoutUndo();
            ao.SetActive(true);
            EditorUtility.SetDirty(ao);
            EditorUtility.SetDirty(data);
        }

        static VolumeProfile Profile()
        {
            const string path = "Assets/Settings/KahveVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            T Effect<T>() where T : VolumeComponent
            {
                if (!profile.TryGet<T>(out var effect))
                {
                    effect = profile.Add<T>();
                    AssetDatabase.AddObjectToAsset(effect, profile);
                }
                EditorUtility.SetDirty(effect);
                return effect;
            }
            Effect<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = Effect<Bloom>();
            bloom.threshold.Override(1.15f);
            bloom.intensity.Override(.18f);
            bloom.scatter.Override(.54f);
            var color = Effect<ColorAdjustments>();
            color.postExposure.Override(.12f);
            color.colorFilter.Override(new Color(1, .97f, .92f));
            color.contrast.Override(8);
            Effect<Vignette>().intensity.Override(.28f);
            EditorUtility.SetDirty(profile);
            return profile;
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

        [MenuItem("Okey/Windows Sürüm Paketi (.zip)")]
        public static string PackageWindowsRelease()
        {
            const string buildDir = "Builds/Windows";
            if (!File.Exists(Path.Combine(buildDir, "Okey101.exe"))) BuildWindows();

            string version = string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion) ? "1.0.0" : PlayerSettings.bundleVersion.Trim();
            Directory.CreateDirectory("Builds/Releases");
            string zipPath = Path.GetFullPath($"Builds/Releases/Okey101-v{version}-win64.zip");
            string stageDir = Path.GetFullPath($"Builds/Stage_v{version}");

            if (Directory.Exists(stageDir)) Directory.Delete(stageDir, true);
            Directory.CreateDirectory(stageDir);
            try
            {
                foreach (string entry in Directory.GetFileSystemEntries(buildDir))
                {
                    string name = Path.GetFileName(entry);
                    if (name.IndexOf("BackUpThisFolder", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    string dest = Path.Combine(stageDir, name);
                    if (Directory.Exists(entry)) CopyDirectory(entry, dest);
                    else File.Copy(entry, dest, true);
                }

                if (File.Exists(zipPath)) File.Delete(zipPath);
                ZipFile.CreateFromDirectory(stageDir, zipPath, System.IO.Compression.CompressionLevel.Optimal, false);
                Debug.Log($"OKEY sürüm paketi hazır: {zipPath}");
                return zipPath;
            }
            finally
            {
                if (Directory.Exists(stageDir)) Directory.Delete(stageDir, true);
            }
        }

        static void CopyDirectory(string sourceDir, string destinationDir)
        {
            Directory.CreateDirectory(destinationDir);
            foreach (string file in Directory.GetFiles(sourceDir))
                File.Copy(file, Path.Combine(destinationDir, Path.GetFileName(file)), true);
            foreach (string dir in Directory.GetDirectories(sourceDir))
                CopyDirectory(dir, Path.Combine(destinationDir, Path.GetFileName(dir)));
        }
    }
}
