using System;
using UnityEditor;
using UnityEngine;

namespace DeckRogue.EditorTools
{
    public sealed class TestLoopAudioPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (assetPath.IndexOf("/TestLoops/", StringComparison.Ordinal) < 0)
                return;

            TestLoopImportEnforcer.EnsureTimingSettings((AudioImporter)assetImporter);
        }
    }

    [InitializeOnLoad]
    public static class TestLoopImportEnforcer
    {
        static TestLoopImportEnforcer()
        {
            EditorApplication.delayCall += EnsurePcm;
        }

        // Configure the timing/playback contract only. The .meta import policy decides whether to
        // downmix or normalize; the new stereo MUSIC beds and their deliberately matched gains rely on it.
        internal static bool EnsureTimingSettings(AudioImporter importer)
        {
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.compressionFormat == AudioCompressionFormat.PCM
                && settings.loadType == AudioClipLoadType.DecompressOnLoad
                && settings.preloadAudioData
                && settings.sampleRateSetting == AudioSampleRateSetting.PreserveSampleRate
                && !importer.loadInBackground
                && !importer.ambisonic)
                return false;

            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.preloadAudioData = true;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = false;
            importer.ambisonic = false;
            return true;
        }

        private static void EnsurePcm()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Game/Audio/Resources/TestLoops" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer != null && EnsureTimingSettings(importer))
                    importer.SaveAndReimport();
            }
        }
    }
}
