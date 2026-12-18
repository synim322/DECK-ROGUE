using DeckRogue.Client;
using DeckRogue.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeckRogue.Boot
{
    /// <summary>
    /// DJ-001 + DJ-117 Boot shell: version readout → AudioUnlock gesture → MainMenu.
    /// Only the scene named Boot mounts this overlay.
    /// </summary>
    public static class BootVersionOverlay
    {
        private const string CanvasName = "BootVersionCanvas";
        private const float AutoAdvanceSeconds = 1.6f;

        private static readonly Color Void = Hex("12101C");
        private static readonly Color Ink = Hex("F4F1EA");
        private static readonly Color Muted = Hex("8E97A6");
        private static readonly Color Primary = Hex("3EC4FF");
        private static readonly Color PrimaryHover = Hex("74D6FF");
        private static readonly Color PrimaryPress = Hex("1788B8");
        private static readonly Color PrimaryInk = Hex("12101C");
        private static readonly Color Chip = Hex("221E36");
        private static readonly Color ChipHover = Hex("2E2948");
        private static readonly Color ChipPress = Hex("100E18");
        private static readonly Color ChipEdge = Hex("C8C5D4");

        private enum Phase
        {
            Boot,
            AudioUnlock
        }

        private static Phase _phase;
        private static float _bootShownAt;
        private static bool _advanced;
        private static GameObject _bootPanel;
        private static GameObject _unlockPanel;
        private static GameObject _ticker;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterShell()
        {
            BootShell.Mount = Mount;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AfterFirstScene()
        {
            Mount();
        }

        /// <summary>Idempotent Boot overlay mount (first scene + ShellSceneRouter).</summary>
        public static void Mount()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != ShellScenes.Boot)
                return;
            if (GameObject.Find(CanvasName) != null)
                return;

            GameSaveService.Ensure();
            ShellUi.EnsureEventSystem();

            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Void;
            }

            _phase = Phase.Boot;
            _advanced = false;
            _bootShownAt = Time.realtimeSinceStartup;

            Canvas canvas = ShellUi.CreateCanvas(CanvasName, 100);
            Transform root = canvas.transform;

            ShellUi.FullBleed(root, "Backdrop", Void);
            ShellUi.Scenery(root, "NightStudio", new Color(0.35f, 0.37f, 0.5f));

            _bootPanel = new GameObject("BootPanel");
            _bootPanel.transform.SetParent(root, false);
            RectTransform bootRect = _bootPanel.AddComponent<RectTransform>();
            bootRect.anchorMin = Vector2.zero;
            bootRect.anchorMax = Vector2.one;
            bootRect.offsetMin = Vector2.zero;
            bootRect.offsetMax = Vector2.zero;

            ShellUi.Label(_bootPanel.transform, "Title", "DECK//ROGUE", 74,
                TextAnchor.MiddleCenter, Ink, new Vector2(0.08f, 0.48f), new Vector2(0.92f, 0.65f));
            ShellUi.Label(_bootPanel.transform, "VersionLabel",
                Locale.Pick("Version ", "Версия ") + Application.version, 22,
                TextAnchor.MiddleCenter, Ink, new Vector2(0.1f, 0.40f), new Vector2(0.9f, 0.48f));

            ShellUi.Button(
                _bootPanel.transform,
                "Continue",
                Locale.Pick("Continue", "Дальше"),
                32,
                new Vector2(0.32f, 0.12f),
                new Vector2(0.68f, 0.22f),
                Primary,
                PrimaryHover,
                PrimaryPress,
                PrimaryInk,
                AdvanceToUnlock);

            _unlockPanel = new GameObject("AudioUnlockPanel");
            _unlockPanel.transform.SetParent(root, false);
            RectTransform unlockRect = _unlockPanel.AddComponent<RectTransform>();
            unlockRect.anchorMin = Vector2.zero;
            unlockRect.anchorMax = Vector2.one;
            unlockRect.offsetMin = Vector2.zero;
            unlockRect.offsetMax = Vector2.zero;
            _unlockPanel.SetActive(false);

            ShellUi.Label(
                _unlockPanel.transform,
                "UnlockCopy",
                Locale.Pick(
                    "Enable audio\n(gesture required on Web)",
                    "Включить звук\n(на вебе нужно нажатие)"),
                42,
                TextAnchor.MiddleCenter,
                Ink,
                new Vector2(0.1f, 0.35f),
                new Vector2(0.9f, 0.7f));

            ShellUi.Button(
                _unlockPanel.transform,
                "EnableAudio",
                Locale.Pick("Enable audio", "Включить звук"),
                34,
                new Vector2(0.28f, 0.14f),
                new Vector2(0.72f, 0.26f),
                Primary,
                PrimaryHover,
                PrimaryPress,
                PrimaryInk,
                UnlockAndEnterMenu);

            // Also offer a plain Continue label path for desktop.
            DrawChipEdge(_unlockPanel.transform, "ContinueDesktopEdge", new Vector2(0.35f, 0.05f), new Vector2(0.65f, 0.12f));
            ShellUi.Button(
                _unlockPanel.transform,
                "ContinueDesktop",
                Locale.Pick("Continue", "Дальше"),
                26,
                new Vector2(0.35f, 0.05f),
                new Vector2(0.65f, 0.12f),
                Chip,
                ChipHover,
                ChipPress,
                Ink,
                UnlockAndEnterMenu);

            _ticker = new GameObject("BootFlowTicker");
            _ticker.transform.SetParent(root, false);
            _ticker.AddComponent<BootFlowTicker>();
            GamelyPlatform.Ready();
        }

        private static void DrawChipEdge(Transform parent, string name, Vector2 min, Vector2 max)
        {
            Image edge = ShellUi.Panel(parent, name, ChipEdge, min, max);
            RectTransform rect = edge.rectTransform;
            rect.offsetMin = new Vector2(-2f, -2f);
            rect.offsetMax = new Vector2(2f, 2f);
        }

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString("#" + hex, out Color c))
                return c;
            return Color.magenta;
        }

        private static void AdvanceToUnlock()
        {
            if (_advanced && _phase == Phase.AudioUnlock)
                return;
            _advanced = true;
            _phase = Phase.AudioUnlock;
            if (_bootPanel != null)
                _bootPanel.SetActive(false);
            if (_unlockPanel != null)
                _unlockPanel.SetActive(true);
        }

        private static void UnlockAndEnterMenu()
        {
            // Gesture / click unlocks the audio context for Web; desktop proceeds the same path.
            AudioListener.pause = false;
            GameSaveService.Ensure().ApplyRuntimeSettings();
            SceneManager.LoadScene(ShellScenes.MainMenu);
        }

        /// <summary>Auto-advance Boot → AudioUnlock after a short delay if the player does not tap.</summary>
        private sealed class BootFlowTicker : MonoBehaviour
        {
            private void Update()
            {
                if (_phase != Phase.Boot || _advanced)
                    return;
                if (Time.realtimeSinceStartup - _bootShownAt < AutoAdvanceSeconds)
                    return;
                AdvanceToUnlock();
            }
        }
    }
}
