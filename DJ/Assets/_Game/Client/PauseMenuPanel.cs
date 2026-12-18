using DeckRogue.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>In-run pause overlay: continue, save, return to main menu.</summary>
    public sealed class PauseMenuPanel
    {
        private readonly GameObject _root;
        private readonly Transform _plaque;
        private readonly Text _status;
        private readonly Text _handsHelp;
        private readonly System.Action _onContinue;
        private readonly System.Action _onSave;
        private readonly System.Action _onMainMenu;
        private GameObject _choices;

        private static readonly Color Ink = Hex("F3E6D0");
        private static readonly Color Cyan = Hex("3CE0F0");
        private static readonly Color CyanHover = Hex("74E7F4");
        private static readonly Color CyanPress = Hex("1498A8");
        private static readonly Color Glyph = Hex("241433");
        private static readonly Color Chip = Hex("2A2140");
        private static readonly Color ChipHover = Hex("3A3154");
        private static readonly Color ChipPress = Hex("161022");
        private static readonly Color ChipEdge = Hex("E6D5C4");

        public PauseMenuPanel(
            Transform parent,
            System.Action onContinue,
            System.Action onSave,
            System.Action onMainMenu)
        {
            _onContinue = onContinue;
            _onSave = onSave;
            _onMainMenu = onMainMenu;

            _root = new GameObject("PauseMenuPanel");
            _root.transform.SetParent(parent, false);
            RectTransform rootRect = _root.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Light veil. The club plate and both decks stay visible around the plaque.
            ShellUi.FullBleed(_root.transform, "Dim", new Color(0.05f, 0.02f, 0.08f, 0.25f));

            var plaqueGo = new GameObject("Plaque");
            plaqueGo.transform.SetParent(_root.transform, false);
            RectTransform plaqueRect = plaqueGo.AddComponent<RectTransform>();
            plaqueRect.anchorMin = new Vector2(0.32f, 0.16f);
            plaqueRect.anchorMax = new Vector2(0.68f, 0.82f);
            plaqueRect.offsetMin = Vector2.zero;
            plaqueRect.offsetMax = Vector2.zero;
            _plaque = plaqueGo.transform;
            PaintPlaque(_plaque);

            Text title = ShellUi.Label(
                _plaque,
                "Title",
                Upper(Locale.Pick("PAUSED", "ПАУЗА")),
                42,
                TextAnchor.MiddleCenter,
                Ink,
                new Vector2(0.12f, 0.70f),
                new Vector2(0.88f, 0.82f));
            ShellUi.UseWeight(title, FontStyle.Bold);

            _status = ShellUi.Label(
                _plaque,
                "Status",
                "",
                16,
                TextAnchor.MiddleCenter,
                Ink,
                new Vector2(0.10f, 0.63f),
                new Vector2(0.90f, 0.70f));

            _handsHelp = ShellUi.Label(_plaque, "HandsHelp", "", 15, TextAnchor.MiddleCenter, Ink,
                new Vector2(0.06f, 0.83f), new Vector2(0.94f, 0.99f));
            _handsHelp.horizontalOverflow = HorizontalWrapMode.Wrap;
            _handsHelp.resizeTextForBestFit = true;
            _handsHelp.resizeTextMinSize = 10;
            _handsHelp.resizeTextMaxSize = 15;

            Button continueButton = ShellUi.Button(
                _plaque,
                "Continue",
                Upper(Locale.Pick("CONTINUE", "ПРОДОЛЖИТЬ")),
                26,
                new Vector2(0.12f, 0.50f),
                new Vector2(0.88f, 0.61f),
                Cyan,
                CyanHover,
                CyanPress,
                Glyph,
                () =>
                {
                    if (_onContinue != null)
                        _onContinue();
                });
            Text continueLabel = continueButton.GetComponentInChildren<Text>();
            if (continueLabel != null)
            {
                RectTransform textRect = continueLabel.rectTransform;
                textRect.offsetMin = new Vector2(32f, 0f);
                textRect.offsetMax = new Vector2(-8f, 0f);
            }

            PlayMark(continueButton.transform);

            DarkChip(
                "Save",
                Upper(Locale.Pick("SAVE", "СОХРАНИТЬ")),
                24,
                0.37f,
                0.48f,
                () =>
                {
                    if (_onSave != null)
                        _onSave();
                });
            DarkChip(
                "MainMenu",
                Upper(Locale.Pick("MAIN MENU", "В МЕНЮ")),
                24,
                0.24f,
                0.35f,
                () =>
                {
                    if (_onMainMenu != null)
                        _onMainMenu();
                });
        }

        public void SetHandsHelp(string text)
        {
            _handsHelp.text = text ?? "";
        }

        public void SetStatus(string text)
        {
            if (_status != null)
                _status.text = Upper(text);
        }

        /// <summary>
        /// Owned consoles. The worn one is marked. An empty list asks for a console click.
        /// </summary>
        public void SetConsoles(
            string[] ids,
            string[] titles,
            string wornId,
            System.Action<string> onEquip)
        {
            if (_choices != null)
            {
                _choices.SetActive(false);
                Object.Destroy(_choices);
                _choices = null;
            }

            _choices = new GameObject("ConsoleChoices");
            _choices.transform.SetParent(_plaque, false);
            var row = _choices.AddComponent<RectTransform>();
            row.anchorMin = new Vector2(0.08f, 0.04f);
            row.anchorMax = new Vector2(0.92f, 0.21f);
            row.offsetMin = Vector2.zero;
            row.offsetMax = Vector2.zero;

            if (ids == null || ids.Length == 0)
            {
                ShellUi.Label(
                    _choices.transform,
                    "Hint",
                    Upper(Locale.Pick("Press the console, not a deck.", "Нажми пульт, не деку.")),
                    15,
                    TextAnchor.MiddleCenter,
                    Ink,
                    Vector2.zero,
                    Vector2.one);
                return;
            }

            int count = ids.Length;
            if (titles == null || titles.Length < count)
                count = titles == null ? 0 : titles.Length;
            if (count < 1)
                return;

            const float columnGap = 0.016f;
            const float rowGap = 0.08f;
            int columns = Mathf.Min(3, count);
            int rows = (count + columns - 1) / columns;
            float width = (1f - columnGap * (columns - 1)) / columns;
            float height = (1f - rowGap * (rows - 1)) / rows;
            for (int i = 0; i < count; i++)
            {
                string id = ids[i];
                bool worn = string.Equals(id, wornId, System.StringComparison.Ordinal);
                float x = (i % columns) * (width + columnGap);
                float top = 1f - (i / columns) * (height + rowGap);
                Vector2 min = new Vector2(x, top - height);
                Vector2 max = new Vector2(x + width, top);
                if (!worn)
                    DrawChipEdge(_choices.transform, "WearEdge" + i, min, max);
                ShellUi.Button(
                    _choices.transform,
                    "Wear" + i,
                    Upper(titles[i] ?? ""),
                    18,
                    min,
                    max,
                    worn ? Cyan : Chip,
                    worn ? CyanHover : ChipHover,
                    worn ? CyanPress : ChipPress,
                    worn ? Glyph : Ink,
                    () =>
                    {
                        if (onEquip != null)
                            onEquip(id);
                    });
            }
        }

        public void Destroy()
        {
            if (_root != null)
                Object.Destroy(_root);
        }

        private void DarkChip(
            string name,
            string caption,
            int fontSize,
            float yMin,
            float yMax,
            UnityEngine.Events.UnityAction onClick)
        {
            var min = new Vector2(0.12f, yMin);
            var max = new Vector2(0.88f, yMax);
            DrawChipEdge(_plaque, name + "Edge", min, max);
            ShellUi.Button(
                _plaque,
                name,
                caption,
                fontSize,
                min,
                max,
                Chip,
                ChipHover,
                ChipPress,
                Ink,
                onClick);
        }

        /// <summary>
        /// Notched double frame, orange ticks, and a pause mark. Buttons sit on top of this well.
        /// </summary>
        private static void PaintPlaque(Transform plaque)
        {
            const int w = 128;
            const int h = 160;
            const int notch = 7;
            var px = new Color32[w * h];
            var clear = new Color32(0, 0, 0, 0);
            Color32 frame = Rgb(0xC4, 0xB0, 0xDC);
            Color32 frameIn = Rgb(0x8E, 0x74, 0xB4);
            Color32 gap = Rgb(0x14, 0x0C, 0x22);
            Color32 well = Rgb(0x1A, 0x10, 0x28);
            Color32 cream = Rgb(0xF3, 0xE6, 0xD0);
            Color32 orange = Rgb(0xF0, 0x78, 0x20);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!Shape(x, y))
                    {
                        px[y * w + x] = clear;
                        continue;
                    }

                    int depth = Depth(x, y);
                    Color32 c = well;
                    if (depth <= 1)
                        c = frame;
                    else if (depth == 2)
                        c = gap;
                    else if (depth == 3)
                        c = frameIn;
                    px[y * w + x] = c;
                }
            }

            int cx = w / 2;
            Fill(px, w, cx - 16, h - 18, 8, 3, orange);
            Fill(px, w, cx + 8, h - 18, 8, 3, orange);
            Fill(px, w, cx - 5, h - 24, 3, 12, cream);
            Fill(px, w, cx + 2, h - 24, 3, 12, cream);

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            tex.SetPixels32(px);
            tex.Apply(false, false);

            Image image = ShellUi.Panel(plaque, "Frame", Color.white, Vector2.zero, Vector2.one, true);
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 1f);
            sprite.hideFlags = HideFlags.DontSave;
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            OwnedPixels owned = image.gameObject.AddComponent<OwnedPixels>();
            owned.Tex = tex;
            owned.Sprite = sprite;

            bool Shape(int x, int y)
            {
                if (x < 0 || y < 0 || x >= w || y >= h)
                    return false;
                if (x + y < notch)
                    return false;
                if ((w - 1 - x) + y < notch)
                    return false;
                if (x + (h - 1 - y) < notch)
                    return false;
                if ((w - 1 - x) + (h - 1 - y) < notch)
                    return false;
                return true;
            }

            int Depth(int x, int y)
            {
                for (int i = 1; i <= 6; i++)
                {
                    for (int dy = -i; dy <= i; dy++)
                    {
                        for (int dx = -i; dx <= i; dx++)
                        {
                            if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != i)
                                continue;
                            if (!Shape(x + dx, y + dy))
                                return i - 1;
                        }
                    }
                }

                return 6;
            }
        }

        private static void Fill(Color32[] px, int w, int x, int y, int rw, int rh, Color32 c)
        {
            for (int yy = 0; yy < rh; yy++)
            {
                for (int xx = 0; xx < rw; xx++)
                {
                    int sx = x + xx;
                    int sy = y + yy;
                    if ((uint)sx >= (uint)w || (uint)sy >= (uint)(px.Length / w))
                        continue;
                    px[sy * w + sx] = c;
                }
            }
        }

        private static void DrawChipEdge(Transform parent, string name, Vector2 min, Vector2 max)
        {
            Image edge = ShellUi.Panel(parent, name, ChipEdge, min, max);
            RectTransform rect = edge.rectTransform;
            rect.offsetMin = new Vector2(-2f, -2f);
            rect.offsetMax = new Vector2(2f, 2f);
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
            rect.sizeDelta = new Vector2(18f, 18f);
            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 1f);
            sprite.hideFlags = HideFlags.DontSave;
            image.sprite = sprite;
            OwnedPixels owned = image.gameObject.AddComponent<OwnedPixels>();
            owned.Tex = tex;
            owned.Sprite = sprite;
        }

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString("#" + hex, out Color c))
                return c;
            return Color.magenta;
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
