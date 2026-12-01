using DeckRogue.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>In-run pause overlay: continue, save, return to main menu.</summary>
    public sealed class PauseMenuPanel
    {
        private readonly GameObject _root;
        private readonly Text _status;
        private readonly System.Action _onContinue;
        private readonly System.Action _onSave;
        private readonly System.Action _onMainMenu;
        private GameObject _choices;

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

            ShellUi.FullBleed(_root.transform, "Dim", new Color(0.02f, 0.03f, 0.05f, 0.88f));

            Color ink = new Color(0.97f, 0.96f, 0.92f, 1f);
            Color muted = new Color(0.60f, 0.66f, 0.70f, 1f);
            Color cta = new Color(0.10f, 0.36f, 0.35f, 1f);
            Color face = new Color(0.12f, 0.16f, 0.22f, 1f);

            ShellUi.Label(
                _root.transform,
                "Title",
                Locale.Pick("PAUSED", "ПАУЗА"),
                56,
                TextAnchor.MiddleCenter,
                ink,
                new Vector2(0.15f, 0.78f),
                new Vector2(0.85f, 0.92f));

            _status = ShellUi.Label(
                _root.transform,
                "Status",
                "",
                22,
                TextAnchor.MiddleCenter,
                muted,
                new Vector2(0.18f, 0.78f),
                new Vector2(0.82f, 0.86f));

            ShellUi.Button(
                _root.transform,
                "Continue",
                Locale.Pick("CONTINUE", "ПРОДОЛЖИТЬ"),
                32,
                new Vector2(0.28f, 0.52f),
                new Vector2(0.72f, 0.64f),
                cta,
                ink,
                () =>
                {
                    if (_onContinue != null)
                        _onContinue();
                });

            ShellUi.Button(
                _root.transform,
                "Save",
                Locale.Pick("SAVE", "СОХРАНИТЬ"),
                28,
                new Vector2(0.28f, 0.38f),
                new Vector2(0.72f, 0.49f),
                face,
                ink,
                () =>
                {
                    if (_onSave != null)
                        _onSave();
                });

            ShellUi.Button(
                _root.transform,
                "MainMenu",
                Locale.Pick("MAIN MENU", "В МЕНЮ"),
                26,
                new Vector2(0.28f, 0.22f),
                new Vector2(0.72f, 0.34f),
                face,
                muted,
                () =>
                {
                    if (_onMainMenu != null)
                        _onMainMenu();
                });
        }

        public void SetStatus(string text)
        {
            if (_status != null)
                _status.text = text ?? "";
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
            _choices.transform.SetParent(_root.transform, false);
            var row = _choices.AddComponent<RectTransform>();
            row.anchorMin = new Vector2(0.08f, 0.645f);
            row.anchorMax = new Vector2(0.92f, 0.76f);
            row.offsetMin = Vector2.zero;
            row.offsetMax = Vector2.zero;

            Color ink = new Color(0.97f, 0.96f, 0.92f, 1f);
            Color muted = new Color(0.60f, 0.66f, 0.70f, 1f);
            Color cta = new Color(0.10f, 0.36f, 0.35f, 1f);
            Color face = new Color(0.12f, 0.16f, 0.22f, 1f);

            if (ids == null || ids.Length == 0)
            {
                ShellUi.Label(
                    _choices.transform,
                    "Hint",
                    Locale.Pick("Press the console, not a deck.", "Нажми пульт, не деку."),
                    22,
                    TextAnchor.MiddleCenter,
                    muted,
                    Vector2.zero,
                    Vector2.one);
                return;
            }

            int count = ids.Length;
            if (titles == null || titles.Length < count)
                count = titles == null ? 0 : titles.Length;
            if (count < 1)
                return;

            float gap = 0.012f;
            float width = (1f - gap * (count - 1)) / count;
            for (int i = 0; i < count; i++)
            {
                string id = ids[i];
                bool worn = string.Equals(id, wornId, System.StringComparison.Ordinal);
                float x = i * (width + gap);
                ShellUi.Button(
                    _choices.transform,
                    "Wear" + i,
                    titles[i] ?? "",
                    count > 4 ? 16 : 20,
                    new Vector2(x, 0.08f),
                    new Vector2(x + width, 0.92f),
                    worn ? cta : face,
                    worn ? ink : muted,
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
    }
}
