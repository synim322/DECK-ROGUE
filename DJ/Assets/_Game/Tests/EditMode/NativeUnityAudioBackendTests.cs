using System.Reflection;
using DeckRogue.Core.Audio;
using DeckRogue.Core.Meta;
using UnityEngine;
using DeckRogue.Audio;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    /// <summary>
    /// Unity adapter smoke, not a Unity WebGL player build.
    /// Unity EditMode: this file is excluded from the dotnet Core test project.
    /// </summary>
    public sealed class NativeUnityAudioBackendTests
    {
        [Test]
        public void CutoffHz_ZeroIsOpen_OneIsClosed()
        {
            Assert.AreEqual(22000f, NativeUnityAudioBackend.CutoffHz(0f), 1f);
            Assert.AreEqual(180f, NativeUnityAudioBackend.CutoffHz(1f), 0.01f);
            Assert.AreEqual(NativeUnityAudioBackend.FilterCutoffOpenHz, NativeUnityAudioBackend.CutoffHz(0f), 1f);
            Assert.AreEqual(NativeUnityAudioBackend.FilterCutoffClosedHz, NativeUnityAudioBackend.CutoffHz(1f), 0.01f);
        }
        // A real Unity adapter contract: a shared Program frame reaches each AudioSource
        // and the double-buffered loop shadow. Audio output smoke belongs in Player.
        [Test]
        public void ProgramFrameReachesLiveAndLoopSources_AndFilterIsPerDeck()
        {
            var backend = new NativeUnityAudioBackend();
            var root = GameObject.Find("NativeUnityAudio");
            Assert.IsNotNull(root);
            try
            {
                var mixer = new DeckMixer { Circuit = ConsoleVoice.For(DeckCatalog.FilterId) };
                mixer.TryApply(MixerCommand.Crossfader(1, 0.5d));
                mixer.TryApply(MixerCommand.PercGain(2, DeckId.A, 0.30d));
                mixer.TryApply(MixerCommand.BassKill(3, DeckId.B, true));
                var program = mixer.DescribeProgram(true, true, 0d);
                backend.SetProgram(DeckId.A, program.A);
                backend.SetProgram(DeckId.B, program.B);

                typeof(NativeUnityAudioBackend).GetMethod("AdvanceTo", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(backend, new object[] { AudioSettings.dspTime + 1d });

                AudioSource drums = root.transform.Find("A_Perc").GetComponent<AudioSource>();
                AudioSource shadow = root.transform.Find("A_Perc_Loop").GetComponent<AudioSource>();
                AudioSource low = root.transform.Find("B_Low").GetComponent<AudioSource>();
                Assert.AreEqual(program.A.Gain * program.A.Perc, drums.volume, 0.0001d);
                Assert.AreEqual(drums.volume, shadow.volume, 0.0001d);
                Assert.AreEqual(0f, low.volume);
                Assert.AreEqual(NativeUnityAudioBackend.CutoffHz((float)program.A.Filter),
                    drums.GetComponent<AudioLowPassFilter>().cutoffFrequency, 1f);
                Assert.AreEqual(drums.GetComponent<AudioLowPassFilter>().cutoffFrequency,
                    shadow.GetComponent<AudioLowPassFilter>().cutoffFrequency, 1f);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
