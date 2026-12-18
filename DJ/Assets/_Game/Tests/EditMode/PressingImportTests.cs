#if UNITY_EDITOR
using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DeckRogue.Core.Tests
{
    /// <summary>Exercises the Unity-imported Resources, not the WAV headers on disk.</summary>
    public sealed class PressingImportTests
    {
        private const string TestLoops = "Assets/_Game/Audio/Resources/TestLoops";

        [TestCase("neon_pulse")]
        [TestCase("bass_reactor")]
        [TestCase("warehouse_line")]
        [TestCase("signal_carrier")]
        public void PlayableStemsKeepTheirChannelsAndTheirClock(string id)
        {
            AssertStem(id + "_low", 1);
            AssertStem(id + "_perc", 1);
            AssertStem(id + "_music", 2);
        }

        [Test]
        public void ExplicitFreshImportKeepsTheStereoMusicBed()
        {
            // Isolate the explicit fresh import from the checked-in assets and an existing Library cache.
            const string assetRoot = "Assets";
            string folder = "DeckRogueAudioImportTest_" + Guid.NewGuid().ToString("N");
            string root = assetRoot + "/" + folder;
            Assert.IsNotEmpty(AssetDatabase.CreateFolder(assetRoot, folder));
            try
            {
                Assert.IsNotEmpty(AssetDatabase.CreateFolder(root, "TestLoops"));
                string copy = root + "/TestLoops/neon_pulse_music.wav";
                Assert.IsTrue(AssetDatabase.CopyAsset(TestLoops + "/neon_pulse_music.wav", copy));
                AssetDatabase.ImportAsset(copy, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                AssertStem(AssetDatabase.LoadAssetAtPath<AudioClip>(copy), copy, 2);
            }
            finally
            {
                AssetDatabase.DeleteAsset(root);
            }
        }

        private static void AssertStem(string clipId, int channels)
        {
            string path = TestLoops + "/" + clipId + ".wav";
            AudioClip clip = Resources.Load<AudioClip>("TestLoops/" + clipId);
            AssertStem(clip, path, channels);
        }

        private static void AssertStem(AudioClip clip, string path, int channels)
        {
            Assert.IsNotNull(clip, path);
            Assert.AreEqual(channels, clip.channels, path);
            Assert.AreEqual(48000, clip.frequency, path);
            Assert.AreEqual(768000, clip.samples, path);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            Assert.IsNotNull(importer, path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            Assert.AreEqual(AudioCompressionFormat.PCM, settings.compressionFormat, path);
            Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, settings.loadType, path);
            Assert.AreEqual(AudioSampleRateSetting.PreserveSampleRate, settings.sampleRateSetting, path);
            Assert.IsTrue(settings.preloadAudioData, path);
            Assert.IsFalse(importer.forceToMono, path);
        }
    }
}
#endif
