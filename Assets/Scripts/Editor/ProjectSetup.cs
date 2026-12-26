using System.IO;
using System.IO.Compression;
using System.Linq;
using Okey.Game;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Build;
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
            urp.FindProperty("m_SupportsLightLayers").boolValue = true;
            urp.ApplyModifiedPropertiesWithoutUndo();
            LightLayers();
            FogVariants();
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
            PlayerSettings.companyName = PlayerSettings.productName = "Kıraathane";
            PlayerSettings.bundleVersion = "1.32.0";
            PlayerSettings.runInBackground = true;
            AssignApplicationIcon();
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
            // Forward+: nesne başına lamba sınırı yok. Forward'da sekizden çok lambalı odada zemin parçaları farklı aydınlanıyordu.
            data.renderingMode = RenderingMode.ForwardPlus;
            data.SetDirty();
            EditorUtility.SetDirty(data);
            return data;
        }

        /// <summary>
        /// Sahne sissiz kaydedildiği için derleme sis kodunu ayıklıyordu; kariyerin doğrusal sisi elle tutulur. Üstel sis tutulmaz:
        /// kahvehane masaları sissiz ayarlandı.
        /// </summary>
        internal static void FogVariants()
        {
            var graphics = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            graphics.FindProperty("m_FogStripping").intValue = 1;
            graphics.FindProperty("m_FogKeepLinear").boolValue = true;
            graphics.FindProperty("m_FogKeepExp").boolValue = graphics.FindProperty("m_FogKeepExp2").boolValue = false;
            graphics.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Lambaların kime çalışacağını ayıran çizim katmanları; sırası LightMask ile aynıdır.</summary>
        static void LightLayers()
        {
            string[] names = { "Default", "Vitrin", "Dışarısı", "Merdiven", "Daire kapısı", "Stüdyo" };
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var list = tags.FindProperty("m_RenderingLayers");
            list.arraySize = Mathf.Max(list.arraySize, names.Length);
            for (int i = 0; i < names.Length; i++) list.GetArrayElementAtIndex(i).stringValue = names[i];
            tags.ApplyModifiedPropertiesWithoutUndo();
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

        // Generates a crisp 256x256 kahvehane Okey tile application icon and assigns it as the Windows/Default icon.
        static void AssignApplicationIcon()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Icons")) AssetDatabase.CreateFolder("Assets/Art", "Icons");
            const string iconPath = "Assets/Art/Icons/OkeyIcon.png";
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];

            float RoundBox(float x, float y, float bx, float by, float r)
            {
                float qx = Mathf.Abs(x) - (bx - r);
                float qy = Mathf.Abs(y) - (by - r);
                return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                    + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
            }
            float Seg(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 pa = p - a, ba = b - a;
                float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
                return (pa - ba * h).magnitude;
            }
            float Arc(Vector2 p, Vector2 c, float rx, float ry, float a0, float a1)
            {
                float best = 1e6f;
                Vector2 prev = c + new Vector2(Mathf.Cos(a0 * Mathf.Deg2Rad) * rx, Mathf.Sin(a0 * Mathf.Deg2Rad) * ry);
                for (int i = 1; i <= 14; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / 14f) * Mathf.Deg2Rad;
                    Vector2 cur = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                    best = Mathf.Min(best, Seg(p, prev, cur));
                    prev = cur;
                }
                return best;
            }

            float half = size * 0.5f;
            float cosT = Mathf.Cos(8f * Mathf.Deg2Rad), sinT = Mathf.Sin(8f * Mathf.Deg2Rad);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = x + 0.5f - half;
                    float cy = y + 0.5f - half;
                    float dOuter = RoundBox(cx, cy, half - 6f, half - 6f, 44f);
                    float alpha = Mathf.Clamp01(0.5f - dOuter);
                    if (alpha <= 0.001f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                    // Rich emerald felt gradient with warm top-center spotlight.
                    float rad = Mathf.Clamp01(new Vector2(cx, cy - 20f).magnitude / (half * 1.15f));
                    Color col = Color.Lerp(new Color(0.11f, 0.42f, 0.31f), new Color(0.05f, 0.19f, 0.14f), rad);

                    // Warm antique gold rim.
                    float rimBand = Mathf.Clamp01(1f - Mathf.Abs(dOuter + 8f) / 4.2f);
                    col = Color.Lerp(col, new Color(0.92f, 0.74f, 0.42f), rimBand * 0.92f);

                    // Soft drop shadow behind the tilted ivory Okey tile.
                    float sx = (cx - 6f) * cosT - (cy + 8f) * sinT;
                    float sy = (cx - 6f) * sinT + (cy + 8f) * cosT;
                    float dShadow = RoundBox(sx, sy, 66f, 88f, 14f);
                    float shadow = Mathf.Clamp01(1f - Mathf.Clamp01((dShadow + 4f) / 18f));
                    col = Color.Lerp(col, new Color(0.02f, 0.06f, 0.04f), shadow * 0.55f);

                    // Tilted ivory Okey tile body.
                    float tx = cx * cosT - cy * sinT;
                    float ty = cx * sinT + cy * cosT;
                    float dTile = RoundBox(tx, ty, 66f, 88f, 14f);
                    if (dTile < 1.5f)
                    {
                        float tMask = Mathf.Clamp01(0.5f - dTile);
                        float shade = Mathf.Clamp01((ty + 88f) / 176f);
                        Color ivory = Color.Lerp(new Color(0.89f, 0.85f, 0.75f), new Color(0.98f, 0.95f, 0.88f), shade);
                        float tileRim = Mathf.Clamp01(1f - Mathf.Abs(dTile + 2.5f) / 2.2f);
                        ivory = Color.Lerp(ivory, new Color(0.76f, 0.68f, 0.54f), tileRim * 0.65f);

                        // Crimson "13" + classic recessed dot.
                        Color crimson = new Color(0.74f, 0.10f, 0.10f);
                        Vector2 tp = new Vector2(tx, ty);
                        float dInk = (tp - new Vector2(0f, -50f)).magnitude - 10.5f; // bottom dot
                        // Digit '1' on the left
                        dInk = Mathf.Min(dInk, Seg(tp, new Vector2(-24f, -12f), new Vector2(-24f, 52f)) - 7.5f);
                        dInk = Mathf.Min(dInk, Seg(tp, new Vector2(-42f, 36f), new Vector2(-24f, 52f)) - 6.8f);
                        dInk = Mathf.Min(dInk, Seg(tp, new Vector2(-40f, -12f), new Vector2(-8f, -12f)) - 6.8f);
                        // Digit '3' on the right
                        dInk = Mathf.Min(dInk, Arc(tp, new Vector2(18f, 36f), 20f, 16f, 152f, -90f) - 7.2f);
                        dInk = Mathf.Min(dInk, Arc(tp, new Vector2(18f, 4f), 22f, 17f, 90f, -155f) - 7.2f);

                        float inkMask = Mathf.Clamp01(0.5f - dInk * 0.7f);
                        ivory = Color.Lerp(ivory, crimson, inkMask);
                        col = Color.Lerp(col, ivory, tMask);
                    }

                    col.a = alpha;
                    px[y * size + x] = (Color32)col;
                }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            File.WriteAllBytes(iconPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceSynchronousImport);

            if (AssetImporter.GetAtPath(iconPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            var iconAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
            if (iconAsset)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconAsset }, IconKind.Any);
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new[] { iconAsset }, IconKind.Application);
            }
        }
    }

    public static class BuildTools
    {
        static string OutputDir => System.Environment.GetEnvironmentVariable("OKEY_BUILD_DIR") is { Length: > 0 } dir ? dir : "Builds/Windows";

        [MenuItem("Okey/Windows Derle")]
        public static void BuildWindows()
        {
            PlayerSettings.companyName = PlayerSettings.productName = "Kıraathane";
            PlayerSettings.bundleVersion = "1.32.0";
            ProjectSetup.FogVariants();
            AssetDatabase.SaveAssets();
            // Oyun açıkken de derlenebilsin: OKEY_BUILD_DIR verilirse çıktı oraya yazılır.
            string dir = OutputDir;
            Directory.CreateDirectory(dir);
            var report = BuildPipeline.BuildPlayer(new[] { ProjectSetup.Main }, Path.Combine(dir, "Kiraathane.exe"),
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log($"OKEY Windows {report.summary.result} errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Derleme başarısız");
        }

        [MenuItem("Okey/Windows Sürüm Paketi (.zip)")]
        public static string PackageWindowsRelease()
        {
            string buildDir = OutputDir;
            if (!File.Exists(Path.Combine(buildDir, "Kiraathane.exe"))) BuildWindows();

            string version = string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion) ? "1.0.0" : PlayerSettings.bundleVersion.Trim();
            Directory.CreateDirectory("Builds/Releases");
            string zipPath = Path.GetFullPath($"Builds/Releases/Kiraathane-v{version}-win64.zip");
            string stageDir = Path.GetFullPath($"Builds/Stage_v{version}");

            if (Directory.Exists(stageDir)) Directory.Delete(stageDir, true);
            Directory.CreateDirectory(stageDir);
            try
            {
                foreach (string entry in Directory.GetFileSystemEntries(buildDir))
                {
                    string name = Path.GetFileName(entry);
                    if (name.IndexOf("BackUpThisFolder", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    // Oyunun eski adıyla derlenmiş dosyalar aynı klasörde kalmış olabilir.
                    if (name.StartsWith("Okey101", System.StringComparison.OrdinalIgnoreCase)) continue;
                    string dest = Path.Combine(stageDir, name);
                    if (name == "RadioMusic")
                    {
                        // Klasörde bu bilgisayarın sahibinin kendi şarkıları durur: pakete yalnız açıklama dosyası girer.
                        Directory.CreateDirectory(dest);
                        foreach (string note in Directory.GetFiles(entry, "*.txt")) File.Copy(note, Path.Combine(dest, Path.GetFileName(note)), true);
                    }
                    else if (Directory.Exists(entry)) CopyDirectory(entry, dest);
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
