using DeckRogue.Audio;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    /// <summary>
    /// Filter endpoints only. Resonance stays with the audio backend; do not call it from here.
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
    }
}
