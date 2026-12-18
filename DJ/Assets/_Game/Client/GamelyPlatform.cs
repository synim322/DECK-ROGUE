using UnityEngine;
#if UNITY_WEBGL && PLAYGAMELY && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine.EventSystems;
#endif

namespace DeckRogue.Client
{
    public static class GamelyPlatform
    {
        public static bool Blocked { get; private set; }

#if UNITY_WEBGL && PLAYGAMELY && !UNITY_EDITOR
        private delegate void PauseCallback(int paused);
        private static readonly PauseCallback Callback = SetPaused;
        private static bool initialized;
        private static float previousScale;
        private static bool previousAudioPause;
        private static EventSystem disabledInput;

        [DllImport("__Internal")] private static extern void DRGamelyReady(PauseCallback callback);
        [DllImport("__Internal")] private static extern void DRGamelyPlaying(int playing);
        [DllImport("__Internal")] private static extern void DRGamelyAfterSet();

        [AOT.MonoPInvokeCallback(typeof(PauseCallback))]
        private static void SetPaused(int value)
        {
            bool paused = value != 0;
            if (Blocked == paused) return;
            Blocked = paused;
            if (paused)
            {
                previousScale = Time.timeScale;
                previousAudioPause = AudioListener.pause;
                Time.timeScale = 0;
                AudioListener.pause = true;
                disabledInput = EventSystem.current;
                if (disabledInput != null) disabledInput.enabled = false;
            }
            else
            {
                Time.timeScale = previousScale;
                AudioListener.pause = previousAudioPause;
                if (disabledInput != null) disabledInput.enabled = true;
                disabledInput = null;
            }
        }
#endif
        public static void Ready()
        {
#if UNITY_WEBGL && PLAYGAMELY && !UNITY_EDITOR
            if (initialized) return;
            initialized = true;
            DRGamelyReady(Callback);
#endif
        }

        public static void Playing(bool playing)
        {
#if UNITY_WEBGL && PLAYGAMELY && !UNITY_EDITOR
            DRGamelyPlaying(playing ? 1 : 0);
#endif
        }

        public static void AfterSet()
        {
#if UNITY_WEBGL && PLAYGAMELY && !UNITY_EDITOR
            DRGamelyAfterSet();
#endif
        }
    }
}
