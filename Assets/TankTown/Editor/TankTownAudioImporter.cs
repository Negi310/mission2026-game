using UnityEditor;
using UnityEngine;

namespace TankTown.Editor
{
    public sealed class TankTownAudioImporter : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (assetPath.StartsWith("Assets/TankTown/Resources/Music/", System.StringComparison.Ordinal))
            {
                // 曲は長いので、ステレオのまま圧縮し、再生しながら読み込む。
                var music = (AudioImporter)assetImporter;
                music.forceToMono = false;
                music.loadInBackground = true;
                var streamed = music.defaultSampleSettings;
                streamed.loadType = AudioClipLoadType.Streaming;
                streamed.compressionFormat = AudioCompressionFormat.Vorbis;
                streamed.quality = .7f;
                streamed.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                streamed.preloadAudioData = false;
                music.defaultSampleSettings = streamed;
                return;
            }
            if (!assetPath.StartsWith("Assets/TankTown/Resources/Audio/", System.StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = true;
            importer.loadInBackground = false;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
        }
    }
}
