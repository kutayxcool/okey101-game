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
            string glbFile = prefix + ".glb";
            if (File.Exists(glbFile))
            {
                AssetDatabase.ImportAsset(glbFile, ImportAssetOptions.ForceSynchronousImport);
                var glbSource = AssetDatabase.LoadAssetAtPath<GameObject>(glbFile);
                if (!glbSource) throw new IOException($"GLB NPC açılamadı (glTFast gerekli): {glbFile}");
                var glbWrapper = new GameObject(name);
                try
                {
                    var bodyPivot = new GameObject("BodyPivot").transform;
                    bodyPivot.SetParent(glbWrapper.transform, false);

                    var fit = new GameObject("Model").transform;
                    fit.SetParent(bodyPivot, false);
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(glbSource, fit);
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = Quaternion.identity;
                    model.transform.localScale = Vector3.one;

                    var renderers = fit.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length > 0)
                    {
                        var bounds = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                        if (bounds.size.y > 0.001f)
                        {
                            // Standart kahvehane boyu (~1.75m); CemalDayiNpc ScaleFactor (1.12) ile masa ölçeğine uyar.
                            float scale = 1.75f / bounds.size.y;
                            fit.localScale = Vector3.one * scale;
                            fit.localPosition = new Vector3(-bounds.center.x * scale, -bounds.min.y * scale, -bounds.center.z * scale);
                        }
                        foreach (var r in renderers)
                        {
                            var mats = r.sharedMaterials;
                            bool changed = false;
                            for (int m = 0; m < mats.Length; m++)
                            {
                                if (mats[m] && mats[m].shader && mats[m].shader.name != "Hidden/InternalErrorShader") continue;
                                mats[m] = NpcSurface(mats[m], lit);
                                changed = true;
                            }
                            if (changed) r.sharedMaterials = mats;
                        }
                    }

                    // Çay servisi ve yön kontrolü için önde (+Z) TeaProp referans noktası.
                    var teaAnchor = new GameObject("TeaProp").transform;
                    teaAnchor.SetParent(bodyPivot, false);
                    teaAnchor.localPosition = new Vector3(0.16f, 1.12f, 0.34f);

                    // Statik GLB ağını prosedürel 8 kemikli (kalça, gövde, 2 bacak, 2 diz, 2 kol) SkinnedMeshRenderer'a dönüştür.
                    BuildProceduralWalkRig(bodyPivot, fit, name);

                    var savedGlb = PrefabUtility.SaveAsPrefabAsset(glbWrapper, $"{Prefabs}/{name}.prefab");
                    if (!savedGlb) throw new IOException($"GLB NPC kaydedilemedi: {name}");
                    return savedGlb;
                }
                finally { Object.DestroyImmediate(glbWrapper); }
            }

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

        static float SmoothStep01(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        static void BuildProceduralWalkRig(Transform bodyPivot, Transform modelRoot, string npcName)
        {
            var meshFilters = modelRoot.GetComponentsInChildren<MeshFilter>(true);
            if (meshFilters.Length == 0) return;

            Transform MakeBone(Transform parent, string boneName, Vector3 localPos)
            {
                var t = new GameObject(boneName).transform;
                t.SetParent(parent, false);
                t.localPosition = localPos;
                t.localRotation = Quaternion.identity;
                t.localScale = Vector3.one;
                return t;
            }

            // 8 kemik: 0=Hips, 1=UpperBody, 2=LeftLegPivot, 3=LeftShinPivot, 4=RightLegPivot, 5=RightShinPivot, 6=LeftArmPivot, 7=RightArmPivot
            var hips = MakeBone(bodyPivot, "Hips", new Vector3(0f, 0.84f, 0f));
            var upper = MakeBone(hips, "UpperBody", new Vector3(0f, 0.04f, 0f));
            var leftLeg = MakeBone(hips, "LeftLegPivot", new Vector3(-0.13f, 0f, 0f));
            var leftShin = MakeBone(leftLeg, "LeftShinPivot", new Vector3(0f, -0.41f, 0f));
            var rightLeg = MakeBone(hips, "RightLegPivot", new Vector3(0.13f, 0f, 0f));
            var rightShin = MakeBone(rightLeg, "RightShinPivot", new Vector3(0f, -0.41f, 0f));
            var leftArm = MakeBone(upper, "LeftArmPivot", new Vector3(-0.24f, 0.48f, 0f));
            var rightArm = MakeBone(upper, "RightArmPivot", new Vector3(0.24f, 0.48f, 0f));
            var bones = new[] { hips, upper, leftLeg, leftShin, rightLeg, rightShin, leftArm, rightArm };

            int meshIdx = 0;
            foreach (var mf in meshFilters)
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (!mr || !mf.sharedMesh) continue;
                var src = mf.sharedMesh;
                var verts = src.vertices;
                if (verts == null || verts.Length == 0) continue;

                var cloned = Object.Instantiate(src);
                cloned.name = $"{npcName}_Skinned_{meshIdx}";

                var weights = new BoneWeight[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 vp = bodyPivot.InverseTransformPoint(mf.transform.TransformPoint(verts[i]));
                    float h = vp.y / 1.75f;
                    float x = vp.x;

                    float wHips = 0f, wUpper = 0f, wLLeg = 0f, wLShin = 0f, wRLeg = 0f, wRShin = 0f, wLArm = 0f, wRArm = 0f;
                    if (h < 0.52f)
                    {
                        float legBlend = SmoothStep01(0.52f, 0.42f, h);
                        float sideBlend = SmoothStep01(0.0f, 0.055f, Mathf.Abs(x));
                        float wLeg = legBlend * sideBlend;
                        float shinBlend = SmoothStep01(0.28f, 0.20f, h);
                        if (x < 0f)
                        {
                            wLShin = wLeg * shinBlend;
                            wLLeg = wLeg * (1f - shinBlend);
                        }
                        else
                        {
                            wRShin = wLeg * shinBlend;
                            wRLeg = wLeg * (1f - shinBlend);
                        }
                        wHips = 1f - wLeg;
                    }
                    else
                    {
                        float armBlend = SmoothStep01(0.19f, 0.27f, Mathf.Abs(x))
                            * SmoothStep01(0.84f, 0.77f, h)
                            * SmoothStep01(0.48f, 0.56f, h);
                        if (armBlend > 0.001f)
                        {
                            if (x < 0f) wLArm = armBlend;
                            else wRArm = armBlend;
                            wUpper = 1f - armBlend;
                        }
                        else
                        {
                            float upperBlend = SmoothStep01(0.48f, 0.56f, h);
                            wUpper = upperBlend;
                            wHips = 1f - upperBlend;
                        }
                    }

                    // En yüksek ağırlıklı kemikleri BoneWeight'e yerleştir.
                    var pairs = new (int idx, float w)[]
                    {
                        (0, wHips), (1, wUpper), (2, wLLeg), (3, wLShin),
                        (4, wRLeg), (5, wRShin), (6, wLArm), (7, wRArm)
                    };
                    Array.Sort(pairs, (a, b) => b.w.CompareTo(a.w));
                    float sum = pairs[0].w + pairs[1].w + pairs[2].w + pairs[3].w;
                    if (sum < 1e-5f) { pairs[0] = (0, 1f); sum = 1f; }
                    weights[i] = new BoneWeight
                    {
                        boneIndex0 = pairs[0].idx, weight0 = pairs[0].w / sum,
                        boneIndex1 = pairs[1].idx, weight1 = pairs[1].w / sum,
                        boneIndex2 = pairs[2].idx, weight2 = pairs[2].w / sum,
                        boneIndex3 = pairs[3].idx, weight3 = pairs[3].w / sum
                    };
                }

                cloned.boneWeights = weights;
                var bindposes = new Matrix4x4[bones.Length];
                for (int b = 0; b < bones.Length; b++)
                    bindposes[b] = bones[b].worldToLocalMatrix * mf.transform.localToWorldMatrix;
                cloned.bindposes = bindposes;

                string meshAssetPath = $"{Prefabs}/{npcName}_Skinned_{meshIdx}.asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath))
                    AssetDatabase.DeleteAsset(meshAssetPath);
                AssetDatabase.CreateAsset(cloned, meshAssetPath);

                var mats = mr.sharedMaterials;
                var go = mf.gameObject;
                Object.DestroyImmediate(mr);
                Object.DestroyImmediate(mf);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = cloned;
                smr.sharedMaterials = mats;
                smr.bones = bones;
                smr.rootBone = hips;
                smr.updateWhenOffscreen = true;
                meshIdx++;
            }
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
            importer.isReadable = true; // FaceRig göz kapağı ve çene şekillerini açılışta ekler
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
