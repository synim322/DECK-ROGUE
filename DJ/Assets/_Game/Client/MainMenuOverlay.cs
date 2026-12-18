using DeckRogue.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>
    /// DJ-117 MainMenu: full-bleed pixel night room, wordmark and chips on the left third.
    /// Built at runtime. <see cref="Mount"/> is the single idempotent entry (router + first load).
    /// </summary>
    public static class MainMenuOverlay
    {
        private const string CanvasName = "MainMenuCanvas";

        /// <summary>Night-room menu. Swatches from the menu frame, not the booth teal.</summary>
        private static class Palette
        {
            public static readonly Color Night = Hex("241433");
            public static readonly Color Brick = Hex("3A2158");
            public static readonly Color Ink = Hex("F3E6D0");
            public static readonly Color Cyan = Hex("FFC78F");
            public static readonly Color CyanHover = Hex("FFDFBB");
            public static readonly Color CyanPress = Hex("CF906D");
            // Dark glyph on the cyan face. Cream fails contrast on #3CE0F0.
            public static readonly Color Glyph = Hex("241433");
            public static readonly Color Orange = Hex("F07820");
            public static readonly Color Chip = Hex("2A2140");
            public static readonly Color ChipHover = Hex("3A3154");
            public static readonly Color ChipPress = Hex("161022");
            public static readonly Color ChipEdge = Hex("545871");

            private static Color Hex(string hex)
            {
                if (ColorUtility.TryParseHtmlString("#" + hex, out Color c))
                    return c;
                return Color.magenta;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AfterFirstScene()
        {
            Mount();
        }

        /// <summary>Idempotent MainMenu overlay (ShellSceneRouter + first-scene belt).</summary>
        public static void Mount()
        {
            MountForScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>
        /// Router passes the loaded scene name — do not rely only on GetActiveScene in players.
        /// </summary>
        public static void MountForScene(string sceneName)
        {
            if (!string.Equals(sceneName, ShellScenes.MainMenu, System.StringComparison.Ordinal))
                return;
            if (GameObject.Find(CanvasName) != null)
                return;

            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Palette.Night;
            }

            GameSaveService.Ensure();
            ShellUi.EnsureEventSystem();

            Canvas canvas = ShellUi.CreateCanvas(CanvasName, 50);
            Transform root = canvas.transform;

            ShellUi.Scenery(root, "NightStudio", Color.white);

            GameSaveService save = GameSaveService.Ensure();
            bool canLoad = save.HasResumableCheckpoint;
            bool hub = save.Document != null && save.Document.HubUnlocked;
            BuildColumn(root, save, canLoad, hub);

            // Campaign intro reads on launch (once per session) before the player starts a night.
            StoryIntroPanel.TryShow(root, null);

            if (DayHubOverlay.EnterOnNextMenu)
            {
                DayHubOverlay.EnterOnNextMenu = false;
                DayHubOverlay.ReopenAtCenter();
            }

            ShellUi.RepaintTexts();
        }

        /// <summary>
        /// Left third, group centered. The room painting keeps the right two-thirds, including the turntable.
        /// </summary>
        private static void BuildColumn(Transform root, GameSaveService save, bool canLoad, bool hub)
        {
            var columnGo = new GameObject("MenuColumn");
            columnGo.transform.SetParent(root, false);
            RectTransform column = columnGo.AddComponent<RectTransform>();
            column.anchorMin = new Vector2(0.04f, 0.14f);
            column.anchorMax = new Vector2(0.34f, 0.86f);
            column.offsetMin = Vector2.zero;
            column.offsetMax = Vector2.zero;

            int buttons = 1 + (canLoad ? 1 : 0) + 2 + (hub ? 1 : 0);
            const float mark = 0.16f;
            const float gap = 0.018f;
            const float buttonH = 0.10f;
            float stack = mark + gap + buttons * buttonH + (buttons - 1) * gap;
            float cursor = 0.5f + stack * 0.5f;

            Wordmark(column, cursor - mark, cursor);
            cursor = cursor - mark - gap;

            string primary;
            int primarySize;
            UnityEngine.Events.UnityAction primaryClick;
            if (canLoad)
            {
                string place = save.Document != null && save.Document.Checkpoint != null
                    ? save.Document.Checkpoint.PlaceLine()
                    : "";
                primary = string.IsNullOrEmpty(place)
                    ? Locale.Pick("CONTINUE", "ПРОДОЛЖИТЬ")
                    : Locale.Pick("CONTINUE", "ПРОДОЛЖИТЬ") + "\n" + place;
                primarySize = string.IsNullOrEmpty(place) ? 28 : 20;
                primaryClick = LoadRun;
            }
            else
            {
                primary = Locale.Pick("START RUN", "НАЧАТЬ НОЧЬ");
                primarySize = 28;
                primaryClick = StartRun;
            }

            PrimaryChip(
                column,
                canLoad ? "LoadRun" : "StartRun",
                primary,
                primarySize,
                cursor - buttonH,
                cursor,
                primaryClick);
            cursor = cursor - buttonH - gap;

            if (canLoad)
            {
                DarkChip(
                    column,
                    "StartRun",
                    Locale.Pick("NEW NIGHT", "НОВАЯ НОЧЬ"),
                    24,
                    cursor - buttonH,
                    cursor,
                    StartRun);
                cursor = cursor - buttonH - gap;
            }

            DarkChip(
                column,
                "Settings",
                Locale.Pick("Settings", "Настройки"),
                24,
                cursor - buttonH,
                cursor,
                () => OpenSettings(root));
            cursor = cursor - buttonH - gap;

            DarkChip(
                column,
                "Quit",
                Locale.Pick("Quit", "Выход"),
                24,
                cursor - buttonH,
                cursor,
                Quit);
            cursor = cursor - buttonH - gap;

            if (hub)
            {
                DarkChip(
                    column,
                    "Basement",
                    Locale.Pick("Basement", "Подвал"),
                    22,
                    cursor - buttonH,
                    cursor,
                    () => DayHubOverlay.Mount());
            }
        }

        private static void Wordmark(Transform column, float yMin, float yMax)
        {
            Text label = ShellUi.Label(
                column,
                "Wordmark",
                "DECK<color=#F07820>//</color>ROGUE",
                52,
                TextAnchor.MiddleLeft,
                Palette.Ink,
                new Vector2(0f, yMin),
                new Vector2(1f, yMax));
            label.supportRichText = true;
            ShellUi.UseWeight(label, FontStyle.Bold);
        }

        private static void PrimaryChip(
            Transform column,
            string name,
            string caption,
            int fontSize,
            float yMin,
            float yMax,
            UnityEngine.Events.UnityAction onClick)
        {
            Button button = ShellUi.Button(
                column,
                name,
                Upper(caption),
                fontSize,
                new Vector2(0f, yMin),
                new Vector2(0.92f, yMax),
                Palette.Cyan,
                Palette.CyanHover,
                Palette.CyanPress,
                Palette.Glyph,
                onClick);
            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                RectTransform textRect = label.rectTransform;
                textRect.offsetMin = new Vector2(36f, 0f);
                textRect.offsetMax = new Vector2(-8f, 0f);
            }

            PlayMark(button.transform);
        }

        private static void DarkChip(
            Transform column,
            string name,
            string caption,
            int fontSize,
            float yMin,
            float yMax,
            UnityEngine.Events.UnityAction onClick)
        {
            var min = new Vector2(0f, yMin);
            var max = new Vector2(0.92f, yMax);
            Image edge = ShellUi.Panel(column, name + "Edge", Palette.ChipEdge, min, max);
            RectTransform edgeRect = edge.rectTransform;
            edgeRect.offsetMin = new Vector2(-2f, -2f);
            edgeRect.offsetMax = new Vector2(2f, 2f);
            ShellUi.Button(
                column,
                name,
                Upper(caption),
                fontSize,
                min,
                max,
                Palette.Chip,
                Palette.ChipHover,
                Palette.ChipPress,
                Palette.Ink,
                onClick);
        }

        private static void PlayMark(Transform button)
        {
            const int n = 7;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[n * n];
            var clear = new Color32(0, 0, 0, 0);
            var ink = new Color32(0x24, 0x14, 0x33, 255);
            for (int i = 0; i < px.Length; i++)
                px[i] = clear;
            for (int y = 0; y < n; y++)
            {
                int dy = y <= 3 ? y : 6 - y;
                int span = 1 + dy * 2;
                int start = n - span;
                for (int x = start; x < n; x++)
                    px[y * n + x] = ink;
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);

            var go = new GameObject("Play");
            go.transform.SetParent(button, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(12f, 0f);
            rect.sizeDelta = new Vector2(20f, 20f);
            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            Stamp(image, tex);
        }

        private static void Stamp(Image image, Texture2D tex)
        {
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                1f);
            sprite.hideFlags = HideFlags.DontSave;
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = image.preserveAspect;
            OwnedPixels owned = image.gameObject.AddComponent<OwnedPixels>();
            owned.Tex = tex;
            owned.Sprite = sprite;
        }

        private static Color32 Rgb(byte r, byte g, byte b)
        {
            return new Color32(r, g, b, 255);
        }

        private static string Upper(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";
            return value.ToUpperInvariant();
        }

        private static void StartRun()
        {
            GameSaveService save = GameSaveService.Ensure();
            save.PendingResume = false;
            save.ClearRunCheckpoint();
            // First visit is taught on the booth (spotlight + what each control does), not a text wall.
            EnterAudioSpike();
        }

        private static void EnterAudioSpike()
        {
            SceneManager.LoadScene(ShellScenes.AudioSpike);
        }

        private static void LoadRun()
        {
            GameSaveService save = GameSaveService.Ensure();
            if (!save.HasResumableCheckpoint)
                return;
            save.PendingResume = true;
            SceneManager.LoadScene(ShellScenes.AudioSpike);
        }

        private static void OpenSettings(Transform root)
        {
            if (root.Find("SettingsPanel") != null)
                return;
            GameSaveService save = GameSaveService.Ensure();
            new SettingsPanel(root, save.Document.Settings, RemountAfterSettings);
        }

        private static void RemountAfterSettings()
        {
            bool hubOpen = GameObject.Find(DayHubOverlay.CanvasName) != null;
            GameObject canvas = GameObject.Find(CanvasName);
            if (canvas != null)
            {
                canvas.name = CanvasName + "_old";
                Object.Destroy(canvas);
            }

            GameObject hub = GameObject.Find(DayHubOverlay.CanvasName);
            if (hub != null)
            {
                hub.name = DayHubOverlay.CanvasName + "_old";
                Object.Destroy(hub);
            }

            Mount();
            if (hubOpen)
                DayHubOverlay.Mount();
            ShellUi.RepaintTexts();
        }

        private static void Quit()
        {
            Application.Quit();
        }

        /// <summary>Releases the procedural texture with the Image that shows it.</summary>
        private sealed class OwnedPixels : MonoBehaviour
        {
            public Texture2D Tex;
            public Sprite Sprite;

            private void OnDestroy()
            {
                if (Sprite != null)
                    Destroy(Sprite);
                if (Tex != null)
                    Destroy(Tex);
            }
        }
    }
}
