using DeckRogue.Core;
using DeckRogue.Core.Save;
using UnityEngine;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>uGUI Settings: audio, UI, display (fullscreen + resolution), flashing, language.</summary>
    public sealed class SettingsPanel
    {
        private readonly GameObject _root;
        private readonly Slider _music;
        private readonly Slider _sfx;
        private readonly Slider _uiScale;
        private readonly Text _flashLabel;
        private readonly Text _langLabel;
        private readonly Text _fullscreenLabel;
        private readonly Text _resolutionLabel;
        private readonly SettingsData _draft;
        private readonly System.Action _onApplied;
        private readonly Resolution[] _resolutions;
        private int _resolutionIndex;

        private static readonly Color Void = Hex("12101C");
        private static readonly Color Panel = Hex("161222");
        private static readonly Color DeckEdge = Hex("3EC4FF");
        private static readonly Color Ink = Hex("F4F1EA");
        private static readonly Color Chip = Hex("221E36");
        private static readonly Color ChipHover = Hex("2E2948");
        private static readonly Color ChipPress = Hex("100E18");
        private static readonly Color ChipEdge = Hex("C8C5D4");
        private static readonly Color Confirm = Hex("1F8A5B");
        private static readonly Color ConfirmHover = Hex("2A9D68");
        private static readonly Color ConfirmPress = Hex("146844");
        private static readonly Color SliderFill = Hex("3EC4FF");

        public SettingsPanel(Transform parent, SettingsData source, System.Action onApplied)
        {
            _onApplied = onApplied;
            _draft = (source ?? SettingsData.CreateDefault()).Clone();
            _draft.Normalize();
            _resolutions = GameSettings.ListUniqueResolutions();
            _resolutionIndex = FindResolutionIndex(_draft.ScreenWidth, _draft.ScreenHeight);

            _root = new GameObject("SettingsPanel");
            _root.transform.SetParent(parent, false);
            RectTransform rootRect = _root.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            ShellUi.FullBleed(_root.transform, "Dim", Void);
            ShellUi.Scenery(_root.transform, "NightStudio", new Color(0.46f, 0.46f, 0.58f));
            Deck(_root.transform, "Deck", new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.99f));

            ShellUi.Label(
                _root.transform,
                "Title",
                Locale.Pick("Settings", "Настройки"),
                48,
                TextAnchor.MiddleCenter,
                Ink,
                new Vector2(0.1f, 0.90f),
                new Vector2(0.9f, 0.98f));

            ShellUi.Label(
                _root.transform,
                "MusicLabel",
                Locale.Pick("Music", "Музыка"),
                24,
                TextAnchor.MiddleLeft,
                Ink,
                new Vector2(0.10f, 0.80f),
                new Vector2(0.30f, 0.87f));
            _music = ShellUi.VolumeSlider(
                _root.transform,
                "MusicVolume",
                _draft.MusicVolume,
                new Vector2(0.32f, 0.81f),
                new Vector2(0.90f, 0.86f));
            _music.onValueChanged.AddListener(v => _draft.MusicVolume = v);
            TintSlider(_music);

            ShellUi.Label(
                _root.transform,
                "SfxLabel",
                Locale.Pick("SFX", "Эффекты"),
                24,
                TextAnchor.MiddleLeft,
                Ink,
                new Vector2(0.10f, 0.72f),
                new Vector2(0.30f, 0.79f));
            _sfx = ShellUi.VolumeSlider(
                _root.transform,
                "SfxVolume",
                _draft.SfxVolume,
                new Vector2(0.32f, 0.73f),
                new Vector2(0.90f, 0.78f));
            _sfx.onValueChanged.AddListener(v => _draft.SfxVolume = v);
            TintSlider(_sfx);

            ShellUi.Label(
                _root.transform,
                "ScaleLabel",
                Locale.Pick("UI Scale", "Масштаб"),
                24,
                TextAnchor.MiddleLeft,
                Ink,
                new Vector2(0.10f, 0.64f),
                new Vector2(0.30f, 0.71f));
            float scaleNorm = (_draft.UiScale - 0.75f) / 0.75f;
            _uiScale = ShellUi.VolumeSlider(
                _root.transform,
                "UiScale",
                Mathf.Clamp01(scaleNorm),
                new Vector2(0.32f, 0.65f),
                new Vector2(0.90f, 0.70f));
            _uiScale.onValueChanged.AddListener(v => _draft.UiScale = 0.75f + v * 0.75f);
            TintSlider(_uiScale);

            _fullscreenLabel = ShellUi.Label(
                _root.transform,
                "FullscreenLabel",
                FullscreenCaption(_draft.Fullscreen),
                24,
                TextAnchor.MiddleLeft,
                Ink,
                new Vector2(0.10f, 0.54f),
                new Vector2(0.52f, 0.62f));
            DrawChipEdge(_root.transform, "FullscreenEdge", new Vector2(0.56f, 0.55f), new Vector2(0.90f, 0.61f));
            ShellUi.Button(
                _root.transform,
                "FullscreenToggle",
                Locale.Pick("Toggle", "Сменить"),
                24,
                new Vector2(0.56f, 0.55f),
                new Vector2(0.90f, 0.61f),
                Chip,
                Ink,
                () =>
                {
                    _draft.Fullscreen = !_draft.Fullscreen;
                    _fullscreenLabel.text = FullscreenCaption(_draft.Fullscreen);
                });

            _resolutionLabel = ShellUi.Label(
                _root.transform,
                "ResolutionLabel",
                ResolutionCaption(),
                24,
                TextAnchor.MiddleLeft,
                Ink,
                new Vector2(0.10f, 0.44f),
                new Vector2(0.52f, 0.52f));
            DrawChipEdge(_root.transform, "ResolutionEdge", new Vector2(0.56f, 0.45f), new Vector2(0.90f, 0.51f));
            bool desktopHost = GameSettings.CurrentHost() == DisplayHost.Desktop;
            Button resolutionCycle = ShellUi.Button(
                _root.transform,
                "ResolutionCycle",
                desktopHost ? Locale.Pick("Change", "Другое") : "—",
                24,
                new Vector2(0.56f, 0.45f),
                new Vector2(0.90f, 0.51f),
                Chip,
                Ink,
                CycleResolution);
            if (!desktopHost)
                resolutionCycle.interactable = false;

            _flashLabel = ShellUi.Label(
                _root.transform,
                "FlashLabel",
                FlashCaption(_draft.ReducedFlashing),
                22,
                TextAnchor.MiddleLeft,
                Ink,
                new Vector2(0.10f, 0.34f),
                new Vector2(0.52f, 0.42f));
            DrawChipEdge(_root.transform, "FlashEdge", new Vector2(0.56f, 0.35f), new Vector2(0.90f, 0.41f));
            ShellUi.Button(
                _root.transform,
                "FlashToggle",
                Locale.Pick("Toggle", "Сменить"),
                24,
                new Vector2(0.56f, 0.35f),
                new Vector2(0.90f, 0.41f),
                Chip,
                Ink,
                () =>
                {
                    _draft.ReducedFlashing = !_draft.ReducedFlashing;
                    _flashLabel.text = FlashCaption(_draft.ReducedFlashing);
                });

            _langLabel = ShellUi.Label(
                _root.transform,
                "LangLabel",
                LangCaption(_draft.Language),
                22,
                TextAnchor.MiddleLeft,
                Ink,
                new Vector2(0.10f, 0.24f),
                new Vector2(0.52f, 0.32f));
            DrawChipEdge(_root.transform, "LangEdge", new Vector2(0.56f, 0.25f), new Vector2(0.90f, 0.31f));
            ShellUi.Button(
                _root.transform,
                "LangToggle",
                Locale.IsRussian ? "English" : "Русский",
                24,
                new Vector2(0.56f, 0.25f),
                new Vector2(0.90f, 0.31f),
                Chip,
                Ink,
                () =>
                {
                    SettingsData next = _draft.Clone();
                    next.Language = string.Equals(next.Language, "en", System.StringComparison.OrdinalIgnoreCase)
                        ? "ru"
                        : "en";
                    Locale.Set(next.Language);
                    Transform host = _root.transform.parent;
                    System.Action applied = _onApplied;
                    new SettingsPanel(host, next, applied);
                    Destroy();
                });

            ShellUi.Button(
                _root.transform,
                "Apply",
                Locale.Pick("Apply", "Применить"),
                30,
                new Vector2(0.18f, 0.08f),
                new Vector2(0.48f, 0.18f),
                Confirm,
                ConfirmHover,
                ConfirmPress,
                Ink,
                ApplyAndClose);

            DrawChipEdge(_root.transform, "BackEdge", new Vector2(0.52f, 0.08f), new Vector2(0.82f, 0.18f));
            ShellUi.Button(
                _root.transform,
                "Back",
                Locale.Pick("Back", "Назад"),
                28,
                new Vector2(0.52f, 0.08f),
                new Vector2(0.82f, 0.18f),
                Chip,
                Ink,
                DestroyOnly);

            ShellUi.RepaintTexts();
        }

        public void Destroy()
        {
            if (_root != null)
                Object.Destroy(_root);
        }

        private static void Deck(Transform parent, string name, Vector2 min, Vector2 max)
        {
            ShellUi.Panel(parent, name + "Edge", new Color(0.59f, 0.55f, 0.69f, 0.18f), min, max);
            Image face = ShellUi.Panel(parent, name, new Color(Panel.r, Panel.g, Panel.b, 0.92f), min, max);
            face.rectTransform.offsetMin = new Vector2(2f, 2f);
            face.rectTransform.offsetMax = new Vector2(-2f, -2f);
        }

        private static void DrawChipEdge(Transform parent, string name, Vector2 min, Vector2 max)
        {
            Image edge = ShellUi.Panel(parent, name, ChipEdge, min, max);
            RectTransform rect = edge.rectTransform;
            rect.offsetMin = new Vector2(-2f, -2f);
            rect.offsetMax = new Vector2(2f, 2f);
        }

        /// <summary>
        /// ShellUi slider ships a teal fill. Retint it to the booth cyan without replacing the widget.
        /// </summary>
        private static void TintSlider(Slider slider)
        {
            if (slider == null)
                return;
            Image track = slider.GetComponent<Image>();
            if (track != null)
                track.color = Panel;
            if (slider.fillRect != null)
            {
                Image fill = slider.fillRect.GetComponent<Image>();
                if (fill != null)
                    fill.color = SliderFill;
            }

            Image handle = slider.targetGraphic as Image;
            if (handle != null)
                handle.color = Ink;
        }

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString("#" + hex, out Color c))
                return c;
            return Color.magenta;
        }

        private void CycleResolution()
        {
            if (GameSettings.CurrentHost() != DisplayHost.Desktop)
                return;

            if (_resolutions == null || _resolutions.Length == 0)
                return;

            _resolutionIndex = (_resolutionIndex + 1) % _resolutions.Length;
            Resolution pick = _resolutions[_resolutionIndex];
            _draft.ScreenWidth = pick.width;
            _draft.ScreenHeight = pick.height;
            _resolutionLabel.text = ResolutionCaption();
        }

        private void ApplyAndClose()
        {
            _draft.Normalize();
            GameSaveService save = GameSaveService.Ensure();
            save.ApplySettings(_draft);
            if (_onApplied != null)
                _onApplied();
            Destroy();
        }

        private void DestroyOnly()
        {
            Locale.Set(GameSettings.Language);
            Destroy();
        }

        private int FindResolutionIndex(int width, int height)
        {
            if (_resolutions == null || _resolutions.Length == 0)
                return 0;

            if (width <= 0 || height <= 0)
            {
                int w = 0;
                int h = 0;
                GameSettings.ResolveSize(ref w, ref h);
                width = w;
                height = h;
            }

            for (int i = 0; i < _resolutions.Length; i++)
            {
                if (_resolutions[i].width == width && _resolutions[i].height == height)
                    return i;
            }

            // Nearest by area.
            long bestDelta = long.MaxValue;
            int best = _resolutions.Length - 1;
            long target = (long)width * height;
            for (int i = 0; i < _resolutions.Length; i++)
            {
                long area = (long)_resolutions[i].width * _resolutions[i].height;
                long delta = area > target ? area - target : target - area;
                if (delta < bestDelta)
                {
                    bestDelta = delta;
                    best = i;
                }
            }

            if (GameSettings.CurrentHost() == DisplayHost.Desktop)
            {
                _draft.ScreenWidth = _resolutions[best].width;
                _draft.ScreenHeight = _resolutions[best].height;
            }

            return best;
        }

        private string ResolutionCaption()
        {
            DisplayHost host = GameSettings.CurrentHost();
            if (host == DisplayHost.Browser)
                return Locale.Pick("Resolution: browser window", "Разрешение: окно браузера");
            if (host == DisplayHost.Mobile)
                return Locale.Pick("Resolution: device", "Разрешение: экран устройства");

            if (_resolutions == null || _resolutions.Length == 0)
                return Locale.Pick("Resolution: native", "Разрешение: как у экрана");

            if (_resolutionIndex < 0 || _resolutionIndex >= _resolutions.Length)
                _resolutionIndex = 0;

            Resolution r = _resolutions[_resolutionIndex];
            return Locale.Pick("Resolution: ", "Разрешение: ") + r.width + "×" + r.height;
        }

        private static string FullscreenCaption(bool on)
        {
            return on
                ? Locale.Pick("Display: Fullscreen", "Экран: полный")
                : Locale.Pick("Display: Windowed", "Экран: окно");
        }

        private static string FlashCaption(bool on)
        {
            return on
                ? Locale.Pick("Reduced flashing: ON", "Меньше вспышек: ВКЛ")
                : Locale.Pick("Reduced flashing: OFF", "Меньше вспышек: ВЫКЛ");
        }

        private static string LangCaption(string lang)
        {
            bool russian = string.Equals(lang, "ru", System.StringComparison.OrdinalIgnoreCase);
            return russian
                ? "Язык: Русский"
                : "Language: English";
        }
    }
}
