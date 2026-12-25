using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Okey.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Okey.EditorTools
{
    internal static class ArtSetup
    {
        const string Source = "Assets/ThirdParty/PolyHaven/";
        const string Art = "Assets/Art/";
        const string Walnut = Source + "Textures/walnut_veneer/walnut_veneer_Diffuse_1k.jpg";

        public static RoomArt Generate(Shader lit)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
            foreach (string folder in new[] { "Materials", "Prefabs" })
                if (!AssetDatabase.IsValidFolder(Art + folder)) AssetDatabase.CreateFolder("Assets/Art", folder);
            if (Directory.Exists(Source))
                foreach (string file in Directory.GetFiles(Source, "*.jpg", SearchOption.AllDirectories))
                    ImportTexture(file.Replace('\\', '/'));

            const string path = Art + "RoomArt.asset";
            var art = AssetDatabase.LoadAssetAtPath<RoomArt>(path);
            if (!art)
            {
                art = ScriptableObject.CreateInstance<RoomArt>();
                AssetDatabase.CreateAsset(art, path);
            }
            Material Surface(string name, float u, float v, float gloss, Color? tint = null)
            {
                string prefix = Source + $"Textures/{name}/{name}";
                var diffuse = Texture(prefix + "_Diffuse_1k.jpg");
                if (!diffuse) return null;
                var m = Lit(lit, name, diffuse, Texture(prefix + "_nor_gl_1k.jpg"), gloss);
                m.SetTextureScale("_BaseMap", new Vector2(u, v));
                m.SetColor("_BaseColor", tint ?? Color.white);
                var ao = Texture(prefix + "_AO_1k.jpg");
                m.SetTexture("_OcclusionMap", ao);
                if (ao) m.EnableKeyword("_OCCLUSIONMAP");
                m.SetFloat("_OcclusionStrength", .55f);
                return m;
            }

            art.floor = Surface("terracotta_floor_tiles", 6, 6, .29f);
            art.plaster = Surface("yellow_plaster", 4, 1.35f, .12f);
            art.panels = Surface("wood_plank_wall", 6, .7f, .28f);
            art.walnut = Surface("walnut_veneer", 2, 1, .4f);
            art.felt = Surface("velour_velvet", 3, 3, .11f, new Color(.11f, .63f, .46f));
            art.rack = Surface("wood_table_worn", 1.5f, .35f, .34f);
            var models = new List<GameObject>();
            void Model(string name, float height, float width = 0, float depth = 0)
            {
                string prefix = Source + $"Models/{name}/{name}";
                string file = prefix + ".fbx";
                if (!(AssetImporter.GetAtPath(file) is ModelImporter importer)) return;
                Remap(importer, prefix, lit);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(file);
                if (!model) return;
                var wrapper = new GameObject(name);
                try
                {
                    var fit = new GameObject("Ölçek").transform;
                    fit.SetParent(wrapper.transform, false);
                    PrefabUtility.InstantiatePrefab(model, fit);
                    var parts = fit.GetComponentsInChildren<MeshRenderer>();
                    if (parts.Length == 0) return;
                    var bounds = parts[0].bounds;
                    foreach (var part in parts) bounds.Encapsulate(part.bounds);
                    if (bounds.size.x < .0001f || bounds.size.y < .0001f || bounds.size.z < .0001f) return;
                    // Keep the FBX root conversion intact. Fit a separate parent in room metres.
                    var scale = Vector3.one * (height / bounds.size.y);
                    if (width > 0) scale.x = width / bounds.size.x;
                    if (depth > 0) scale.z = depth / bounds.size.z;
                    fit.localScale = scale;
                    fit.localPosition = -Vector3.Scale(scale, new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
                    if (Reverse(name, parts))
                    {
                        fit.localRotation = Quaternion.Euler(0, 180, 0);
                        fit.localPosition = fit.localRotation * fit.localPosition;
                    }
                    var prefab = PrefabUtility.SaveAsPrefabAsset(wrapper, Art + $"Prefabs/{name}.prefab");
                    if (!prefab) throw new IOException($"Prefab kaydedilemedi: {name}");
                    models.Add(prefab);
                }
                finally { Object.DestroyImmediate(wrapper); }
            }

            // The painted chair's seat is 58 cm up a 126.4 cm back. Target the figure's 47 cm thigh base.
            Model("painted_wooden_chair_02", 1.03f, .61f, .68f);
            Model("round_wooden_table_01", .79f, 1.36f, 1.36f);
            Model("small_wooden_table_01", .7835f, .74f, .48f);
            Model("side_table_01", .7835f, .61f, .51f);
            Model("wall_clock", .76f);
            Model("hanging_industrial_lamp", 1.39f);
            Model("ceiling_fan", .64f);
            Model("fancy_picture_frame_01", .91f);
            Model("potted_plant_02", 1.29f);
            Model("vintage_cabinet_01", 2.39f);
            Model("brass_pot_01", .36f);
            Model("cigarette_pack", .102f);
            Model("wooden_stool_02", .43f);
            art.models = models.ToArray();
            art.characters = CharacterSetup.Generate(lit);
            art.cemalDayi = CharacterSetup.One("CemalDayi", lit);
            art.lady = CharacterSetup.One("Hanim", lit);
            EditorUtility.SetDirty(art);
            return art;
        }

        // Chairs face +Z, ornaments on the far wall face -Z. Use geometry, not FBX pivot conventions.
        static bool Reverse(string name, MeshRenderer[] parts)
        {
            if (name == "painted_wooden_chair_02")
            {
                var chair = parts[0];
                var vertices = chair.GetComponent<MeshFilter>().sharedMesh.vertices;
                return vertices.Select(v => chair.transform.TransformPoint(v))
                    .Where(v => v.y > .7f).Select(v => v.z).DefaultIfEmpty().Average() > 0;
            }
            if (name == "wall_clock" || name == "vintage_cabinet_01")
                return parts.Any(p => (p.name.Contains("_hand") || p.name.Contains("_door")) && p.bounds.center.z > 0);
            if (name == "fancy_picture_frame_01")
                return parts.Any(p => p.name.Contains("canvas") && p.bounds.center.z < 0);
            return false;
        }

        static void ImportTexture(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
            if (path.Contains("_nor_gl_")) importer.textureType = TextureImporterType.NormalMap;
            else if (path.Contains("_AO_") || path.Contains("_Rough_") || path.Contains("_arm_"))
                importer.sRGBTexture = false;
            else if (path.EndsWith("velour_velvet_Diffuse_1k.jpg", StringComparison.Ordinal))
            {
                // The source is burgundy. Keep the weave from its brightest channel before tinting it green.
                importer.swizzleG = importer.swizzleB = TextureImporterSwizzle.R;
            }
            else return;
            if (AssetDatabase.WriteImportSettingsIfDirty(path)) AssetDatabase.ImportAsset(path);
        }

        static Texture2D Texture(string path) =>
            File.Exists(path) ? AssetDatabase.LoadAssetAtPath<Texture2D>(path) : null;

        static Material Lit(Shader shader, string name, Texture2D diffuse, Texture2D normal, float gloss)
        {
            string path = Art + $"Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetTexture("_BaseMap", diffuse);
            m.SetTexture("_BumpMap", normal);
            if (normal) m.EnableKeyword("_NORMALMAP");
            else m.DisableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", .75f);
            m.SetFloat("_Smoothness", gloss);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Remap(ModelImporter importer, string prefix, Shader lit)
        {
            var map = importer.GetExternalObjectMap();
            var keys = map.Keys.Where(k => k.type == typeof(Material))
                .Concat(AssetDatabase.LoadAllAssetsAtPath(importer.assetPath).OfType<Material>()
                    .Select(m => new AssetImporter.SourceAssetIdentifier(m))).Distinct().ToArray();
            bool dirty = importer.addCollider;
            if (dirty) importer.addCollider = false;
            foreach (var key in keys)
            {
                string name = key.name;
                string path = prefix + ".fbm/" + name;
                bool glass = name.EndsWith("_glass", StringComparison.Ordinal);
                bool lamp = name.StartsWith("hanging_industrial_lamp", StringComparison.Ordinal);
                var diffuse = Texture(path + "_diff_1k.jpg");
                if (!diffuse && !glass && name.StartsWith("vintage_cabinet", StringComparison.Ordinal))
                    diffuse = Texture(Walnut);
                var m = Lit(lit, name, diffuse, Texture(path + "_nor_gl_1k.jpg"), glass ? .82f : .33f);
                if (name == "brass_pot_01") m.SetFloat("_Metallic", .65f);
                if (name.EndsWith("_leaves", StringComparison.Ordinal)) m.SetFloat("_Cull", (float)CullMode.Off);
                if (glass && !lamp)
                {
                    m.SetColor("_BaseColor", new Color(.77f, .91f, 1, .13f));
                    m.SetFloat("_Surface", 1);
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0);
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.SetShaderPassEnabled("ShadowCaster", false);
                    m.renderQueue = (int)RenderQueue.Transparent;
                }
                var emission = Texture(path + "_emissive_1k.jpg");
                if (emission || (glass && lamp))
                {
                    m.SetTexture("_EmissionMap", emission);
                    m.SetColor("_EmissionColor", new Color(3.6f, 2.45f, 1.15f));
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                if (map.TryGetValue(key, out var existing) && existing == m) continue;
                importer.AddRemap(key, m);
                dirty = true;
            }
            if (dirty) importer.SaveAndReimport();
        }
    }
}
