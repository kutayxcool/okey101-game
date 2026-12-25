using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Okey.EditorTools
{
    // Tools/Blender/cizgi'nin ürettiği kişileri içe alır: iskeletli ağ, yüz şekilleri, iki doku takımı (Bas, Govde).
    // Malzemelerin rengi ve parlaklığı modelin yanındaki <Ad>.json'dan gelir; dokular kıyafette nötrdür ki rengi değişebilsin.
    internal static class CharacterSetup
    {
        const string Source = "Assets/ThirdParty/Characters";
        const string Materials = "Assets/Art/Materials/Characters";
        const string Prefabs = "Assets/Art/Prefabs/Characters";
        // Sıra oyuncunun avatar numarasıdır (Avatars.Names ile aynı sıra); sona ekleyin, araya sokmayın.
        static readonly string[] Styles = { "Amca", "Emekli", "Genc", "Abi", "Hoca", "Bakkal", "Muhtar", "Delikanli" };

        [Serializable] sealed class Listing { public Surface[] materials; }
        [Serializable] sealed class Surface { public string name, atlas, color; public float smooth, metal; }

        internal static GameObject[] Generate(Shader lit) => Styles.Select(name => One(name, lit)).ToArray(); // boş yer kapatılmaz: sıra oyuncunun numarasıdır

        internal static GameObject One(string name, Shader lit)
        {
            foreach (var dir in new[] { Materials, Prefabs })
                if (!AssetDatabase.IsValidFolder(dir))
                    AssetDatabase.CreateFolder(dir.Substring(0, dir.LastIndexOf('/')), "Characters");
            string folder = $"{Source}/{name}", file = $"{folder}/{name}.fbx", list = $"{folder}/{name}.json";
            if (AssetImporter.GetAtPath(file) is not ModelImporter importer || !File.Exists(list))
            {
                Debug.LogWarning($"Karakter bulunamadı, basit model kullanılacak. {file}");
                return null;
            }
            importer.optimizeGameObjects = false;
            importer.isReadable = true; // kolye ve işçi kıyafeti gövdenin noktalarından biçilir
            importer.addCollider = false;
            importer.importCameras = importer.importLights = importer.importAnimation = false;
            importer.importBlendShapes = true;
            importer.importBlendShapeNormals = ModelImporterNormals.None; // hesaplanan normaller doku dikişlerinde ince çizgi bırakıyordu
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.animationType = ModelImporterAnimationType.Generic; // duruşları oyun kodu verir
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            if (AssetDatabase.WriteImportSettingsIfDirty(file))
                AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceSynchronousImport);

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            if (!source) throw new IOException($"Karakter açılamadı. {file}");
            var made = JsonUtility.FromJson<Listing>(File.ReadAllText(list)).materials
                .ToDictionary(s => s.name, s => Material(s, $"{folder}/{name}.fbm/{name}_{s.atlas}", lit));
            var wrapper = new GameObject(name);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(source, wrapper.transform);
                foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                var parts = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (parts.Length == 0) throw new IOException($"İskeletli ağ bulunamadı. {file}");
                foreach (var part in parts)
                {
                    part.sharedMaterials = part.sharedMaterials.Select(m =>
                        m && made.TryGetValue(m.name, out var to) ? to : throw new IOException($"Eksik karakter malzemesi. {file} / {(m ? m.name : "?")}")).ToArray();
                    // Ayakta duran modelin kutusu oturan bacakları ve uzanan kolları kapsamaz.
                    part.updateWhenOffscreen = true;
                }
                var saved = PrefabUtility.SaveAsPrefabAsset(wrapper, $"{Prefabs}/{name}.prefab");
                if (!saved) throw new IOException($"Karakter kaydedilemedi. {name}");
                return saved;
            }
            finally { Object.DestroyImmediate(wrapper); }
        }

        static Material Material(Surface s, string maps, Shader lit)
        {
            string path = $"{Materials}/{s.name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(lit);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = lit;
            if (!ColorUtility.TryParseHtmlString(s.color.StartsWith("#") ? s.color : "#" + s.color, out var tint)) throw new IOException($"Renk okunamadı. {s.name}: {s.color}");
            material.SetTexture("_BaseMap", Map(maps + ".jpg", false));
            material.SetTexture("_BumpMap", Map(maps + "_N.png", true));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_BumpScale", 1);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", s.smooth);
            material.SetFloat("_Metallic", s.metal);
            material.SetFloat("_AlphaClip", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.SetFloat("_Cull", (float)CullMode.Back);
            material.SetOverrideTag("RenderType", "Opaque");
            material.renderQueue = (int)RenderQueue.Geometry;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Texture2D Map(string path, bool normal)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) throw new IOException($"Karakter dokusu yok. {path}");
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = true;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (AssetDatabase.WriteImportSettingsIfDirty(path))
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
