using UnityEditor;
using UnityEngine;

namespace Okey.Editor
{
    // Uzun müzik parçaları belleğe açılmaz, çalarken diskten akar.
    internal sealed class MusicImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Sounds/Caz/")) return;
            var importer = (AudioImporter)assetImporter;
            var s = importer.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = .55f;
            importer.defaultSampleSettings = s;
        }
    }
}
