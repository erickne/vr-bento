using UnityEditor;
using UnityEngine;

namespace VrBento.EditorTools
{
    /// <summary>Músicas de fundo tocam direto do arquivo, sem ocupar a memória inteira do aparelho.</summary>
    public sealed class MusicImport : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Bento/Resources/Music/")) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.5f;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = true;
        }
    }
}
