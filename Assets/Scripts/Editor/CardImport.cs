using UnityEditor;
using UnityEngine;

namespace Okey.EditorTools
{
    // Kart modeli ve yüz dokuları için içe aktarma ayarları (Assets/Resources/Cards).
    internal sealed class CardImport : AssetPostprocessor
    {
        const string Folder = "Assets/Resources/Cards/";

        void OnPreprocessTexture()
        {
            var t = (TextureImporter)assetImporter;
            if (assetPath.StartsWith("Assets/Resources/Katalog/") || assetPath.StartsWith("Assets/Resources/Hikaye/"))
            {
                // Katalog ve hikâye resimleri arayüzde kendi oranında, bulanıklaşmadan durur.
                t.npotScale = TextureImporterNPOTScale.None;
                t.wrapMode = TextureWrapMode.Clamp;
                t.mipmapEnabled = true;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (assetPath.StartsWith("Assets/Resources/Mobil/"))
            {
                // Telefon ve mobil oyun görselleri: kare olmayanlar bozulmadan, küçülünce titremeden durur.
                t.npotScale = TextureImporterNPOTScale.None;
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Trilinear;
                t.mipmapEnabled = true;
                t.alphaIsTransparency = assetPath.EndsWith(".png");
                t.maxTextureSize = 2048;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (!assetPath.StartsWith(Folder)) return;
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = true;
            t.mipmapEnabled = true;
            t.alphaSource = TextureImporterAlphaSource.None;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 16;
            t.maxTextureSize = 512;
            // Yazılar keskin kalsın: yüksek kaliteli sıkıştırma (BC7).
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.npotScale = TextureImporterNPOTScale.None;
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var m = (ModelImporter)assetImporter;
            m.globalScale = 1f;
            m.useFileScale = true;
            m.bakeAxisConversion = false;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.importAnimation = false;
            m.animationType = ModelImporterAnimationType.None;
            m.importCameras = false;
            m.importLights = false;
            m.addCollider = false;
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.isReadable = false;
            m.importNormals = ModelImporterNormals.Import;
        }
    }
}
