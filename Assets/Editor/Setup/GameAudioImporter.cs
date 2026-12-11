using UnityEditor;
using UnityEngine;

/// <summary>Short effects stay decoded; compact ambience is decompressed on load for seamless looping.</summary>
public sealed class GameAudioImporter : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Audio/"))
            return;
        var importer = (AudioImporter)assetImporter;
        importer.forceToMono = true;
        importer.loadInBackground = false;
        bool ambience = assetPath.EndsWith("FactoryAmbience.wav") || assetPath.EndsWith("CrowdMurmur.wav");
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = ambience ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
        settings.quality = .8f;
        settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        settings.preloadAudioData = true;
        importer.defaultSampleSettings = settings;
    }
}
