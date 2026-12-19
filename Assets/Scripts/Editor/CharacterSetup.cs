using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Okey.EditorTools
{
    internal static class CharacterSetup
    {
        const string Source = "Assets/ThirdParty/Characters";
        const string Materials = "Assets/Art/Materials/Characters";
        const string Prefabs = "Assets/Art/Prefabs/Characters";
        // Sıra oyuncunun avatar numarasıdır (Avatars.Names ile aynı sıra); sona ekleyin, araya sokmayın.
        static readonly string[] Styles = { "Amca", "Emekli", "Genc", "Abi", "Hoca", "Bakkal", "Muhtar", "Delikanli" };

        internal static GameObject[] Generate(Shader lit)
        {
            foreach (var dir in new[] { Materials, Prefabs })
                if (!AssetDatabase.IsValidFolder(dir))
                    AssetDatabase.CreateFolder(dir.Substring(0, dir.LastIndexOf('/')), "Characters");
            // Never compact missing entries. The slot is the player's synced style.
            return Styles.Select(name => GenerateOne(name, lit)).ToArray();
        }

        internal static GameObject GenerateNpc(string name, Shader lit)
        {
            foreach (var dir in new[] { Materials, Prefabs })
                if (!AssetDatabase.IsValidFolder(dir))
                    AssetDatabase.CreateFolder(dir.Substring(0, dir.LastIndexOf('/')), "Characters");

            string prefix = $"{Source}/{name}/{name}";
            string file = prefix + ".fbx";
            if (!(AssetImporter.GetAtPath(file) is ModelImporter importer))
            {
                Debug.LogWarning($"NPC karakter bulunamadı: {file}");
                return null;
            }
            importer.optimizeGameObjects = false;
            importer.addCollider = false;
            importer.importCameras = importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.animationType = ModelImporterAnimationType.None;
            if (AssetDatabase.WriteImportSettingsIfDirty(file))
                AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceSynchronousImport);

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            if (!source) throw new IOException($"NPC açılamadı: {file}");
            var wrapper = new GameObject(name);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(source, wrapper.transform);
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
                    r.sharedMaterials = r.sharedMaterials.Select(m => NpcSurface(m, lit)).ToArray();
                var saved = PrefabUtility.SaveAsPrefabAsset(wrapper, $"{Prefabs}/{name}.prefab");
                if (!saved) throw new IOException($"NPC kaydedilemedi: {name}");
                return saved;
            }
            finally { Object.DestroyImmediate(wrapper); }
        }

        static Material NpcSurface(Material source, Shader lit)
        {
            string key = source ? source.name : "Cemal_Default";
            string path = $"{Materials}/{key}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(lit);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = lit;

            Color tint = source && source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") :
                source && source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
            float metallic = source && source.HasProperty("_Metallic") ? source.GetFloat("_Metallic") : 0f;
            float smoothness = source && source.HasProperty("_Smoothness") ? source.GetFloat("_Smoothness") : .32f;

            bool transparent = key == "Mat_Tea_Glass" || key == "Mat_Tea_Liquid" || key == "Mat_Eye_Cornea";
            if (key == "Mat_Tea_Glass") { tint = new Color(.90f, .96f, 1f, .24f); smoothness = .94f; }
            else if (key == "Mat_Tea_Liquid") { tint = new Color(.48f, .07f, .012f, .88f); smoothness = .92f; }
            else if (key == "Mat_Eye_Cornea") { tint = new Color(1f, 1f, 1f, .10f); smoothness = .96f; }
            else if (key == "Mat_Brass_Antique") { metallic = .88f; smoothness = .66f; }
            else if (key == "Mat_Silver_Spoon") { metallic = .92f; smoothness = .76f; }
            else if (key == "Mat_Porcelain_Saucer") { smoothness = .84f; }
            else if (key == "Mat_Skin_Cemal") { smoothness = .36f; }

            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (transparent)
            {
                material.SetFloat("_Surface", 1);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", key == "Mat_Tea_Liquid" ? 1 : 0);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetShaderPassEnabled("ShadowCaster", false);
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                material.SetFloat("_Surface", 0);
                material.SetFloat("_ZWrite", 1);
                material.SetOverrideTag("RenderType", "Opaque");
                material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetShaderPassEnabled("ShadowCaster", true);
                material.renderQueue = (int)RenderQueue.Geometry;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject GenerateOne(string name, Shader lit)
        {
            string prefix = $"{Source}/{name}/{name}";
            string file = prefix + ".fbx";
            if (!(AssetImporter.GetAtPath(file) is ModelImporter importer))
            {
                Debug.LogWarning($"Karakter bulunamadı, basit model kullanılacak. {file}");
                return null;
            }
            importer.optimizeGameObjects = false;
            importer.addCollider = false;
            importer.importCameras = importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            if (AssetDatabase.WriteImportSettingsIfDirty(file))
                AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceSynchronousImport);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(file).OfType<Avatar>().FirstOrDefault();
            if (!avatar || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogWarning($"{name} için Humanoid eşleşmedi. Kemik adları kullanılacak.");
                importer = (ModelImporter)AssetImporter.GetAtPath(file);
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.SaveAndReimport();
            }

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            if (!source) throw new IOException($"Karakter açılamadı. {file}");
            var wrapper = new GameObject(name);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(source, wrapper.transform);
                // Keep the original mesh and bind poses. Store component/material overrides on the wrapper.
                foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                    animator.enabled = false;
                var parts = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (parts.Length == 0) throw new IOException($"İskeletli ağ bulunamadı. {file}");
                foreach (var part in parts)
                {
                    part.sharedMaterials = part.sharedMaterials.Select(m => Surface(m, prefix, lit)).ToArray();
                    // The authored standing bounds don't cover the seated legs and reaching arms.
                    part.updateWhenOffscreen = true;
                }
                var saved = PrefabUtility.SaveAsPrefabAsset(wrapper, $"{Prefabs}/{name}.prefab");
                if (!saved) throw new IOException($"Karakter kaydedilemedi. {name}");
                return saved;
            }
            finally { Object.DestroyImmediate(wrapper); }
        }

        static Material Surface(Material source, string prefix, Shader lit)
        {
            if (!source) throw new IOException($"Eksik karakter malzemesi. {prefix}");
            string key = source.name;
            string path = $"{Materials}/{key}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(lit);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = lit;
            var diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>($"{prefix}.fbm/{key}.png");
            if (!diffuse && source.HasProperty("_BaseMap")) diffuse = source.GetTexture("_BaseMap") as Texture2D;
            if (!diffuse && source.HasProperty("_MainTex")) diffuse = source.GetTexture("_MainTex") as Texture2D;
            var tint = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") :
                source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
            material.SetTexture("_BaseMap", diffuse);
            material.SetColor("_BaseColor", diffuse ? Color.white : tint);
            material.SetFloat("_Smoothness", key == "Abi_Jacket" ? .59f :
                key.EndsWith("_Shoes", StringComparison.Ordinal) ? .52f : .27f);
            bool cutout = diffuse && (key.EndsWith("_Eyes", StringComparison.Ordinal) ||
                key.EndsWith("_Brows", StringComparison.Ordinal) || key.EndsWith("_Lashes", StringComparison.Ordinal));
            material.SetFloat("_AlphaClip", cutout ? 1 : 0);
            material.SetFloat("_Cutoff", .35f);
            material.SetFloat("_Cull", cutout ? (float)CullMode.Off : (float)CullMode.Back);
            if (cutout) material.EnableKeyword("_ALPHATEST_ON");
            else material.DisableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", cutout ? "TransparentCutout" : "Opaque");
            material.renderQueue = (int)(cutout ? RenderQueue.AlphaTest : RenderQueue.Geometry);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
