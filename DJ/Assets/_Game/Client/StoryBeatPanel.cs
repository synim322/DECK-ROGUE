using DeckRogue.Core;
using DeckRogue.Core.Run;
using UnityEngine;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>
    /// Full-bleed story beat with typewriter body. Used for launch intro pages and in-run PreClub.
    /// </summary>
    public sealed class StoryBeatPanel
    {
        private readonly GameObject _root;
        private readonly Text _eyebrow;
        private readonly Text _title;
        private readonly Text _speaker;
        private readonly Text _body;
        private readonly Text _nextLabel;
        private readonly System.Action _onFinished;
        private readonly StoryBeat[] _pages;
        private readonly TypewriterDrive _drive;
        private int _page;
        private string _fullBody = "";

        private static readonly Color Void = Hex("12101C");
        private static readonly Color Room = Hex("1C1733");
        private static readonly Color Panel = Hex("161222");
        private static readonly Color Floor = Hex("0E0C16");
        private static readonly Color Trim = Hex("4A2A78");
        private static readonly Color Tube = Hex("9B4DFF");
        private static readonly Color TubeHot = Hex("C45CFF");
        private static readonly Color Warm = Hex("FF9A4A");
        private static readonly Color Emphasis = Hex("F2C14E");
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

        public StoryBeatPanel(Transform parent, StoryBeat[] pages, System.Action onFinished, string eyebrow = null)
        {
            _onFinished = onFinished;
            _pages = pages ?? System.Array.Empty<StoryBeat>();
            _page = 0;

            _root = new GameObject("StoryBeatPanel");
            _root.transform.SetParent(parent, false);
            RectTransform rootRect = _root.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            ShellUi.FullBleed(_root.transform, "Dim", Void);
            BuildPlate(_root.transform);

            _eyebrow = ShellUi.Label(
                _root.transform,
                "Eyebrow",
                eyebrow ?? Locale.Pick("STORY", "ИСТОРИЯ"),
                22,
                TextAnchor.MiddleCenter,
                Ink,
                new Vector2(0.32f, 0.84f),
                new Vector2(0.68f, 0.94f));

            _title = ShellUi.Label(
                _root.transform,
                "Title",
                "",
                40,
                TextAnchor.MiddleCenter,
                Ink,
                new Vector2(0.08f, 0.69f),
                new Vector2(0.92f, 0.81f));
            ShellUi.UseWeight(_title, FontStyle.Bold);

            _speaker = ShellUi.Label(
                _root.transform,
                "Speaker",
                "",
                24,
                TextAnchor.MiddleCenter,
                Muted,
                new Vector2(0.12f, 0.61f),
                new Vector2(0.88f, 0.68f));

            _body = ShellUi.Label(
                _root.transform,
                "Body",
                "",
                24,
                TextAnchor.UpperCenter,
                Muted,
                new Vector2(0.10f, 0.25f),
                new Vector2(0.90f, 0.60f));

            var nextButton = ShellUi.Button(
                _root.transform,
                "Next",
                Locale.Pick("NEXT", "ДАЛЕЕ"),
                30,
                new Vector2(0.30f, 0.12f),
                new Vector2(0.70f, 0.23f),
                Primary,
                PrimaryHover,
                PrimaryPress,
                PrimaryInk,
                OnNext);
            _nextLabel = nextButton.GetComponentInChildren<Text>();

            DrawChipEdge(_root.transform, "SkipEdge", new Vector2(0.35f, 0.04f), new Vector2(0.65f, 0.11f));
            ShellUi.Button(
                _root.transform,
                "Skip",
                Locale.Pick("Skip", "Пропустить"),
                22,
                new Vector2(0.35f, 0.04f),
                new Vector2(0.65f, 0.11f),
                Chip,
                ChipHover,
                ChipPress,
                Muted,
                Finish);

            var driveGo = new GameObject("Typewriter");
            driveGo.transform.SetParent(_root.transform, false);
            _drive = driveGo.AddComponent<TypewriterDrive>();
            _drive.Bind(this);

            ShowPage(0);
        }

        public bool IsOpen => _root != null;

        private void OnNext()
        {
            if (_drive != null && _drive.IsTyping)
            {
                _drive.Complete();
                return;
            }

            if (_page >= _pages.Length - 1)
            {
                Finish();
                return;
            }

            ShowPage(_page + 1);
        }

        private void ShowPage(int index)
        {
            if (_pages.Length == 0)
            {
                Finish();
                return;
            }

            if (index < 0)
                index = 0;
            if (index >= _pages.Length)
                index = _pages.Length - 1;

            _page = index;
            StoryBeat beat = _pages[_page];
            if (_title != null)
                _title.text = beat.Title;
            if (_speaker != null)
                _speaker.text = beat.SpeakerBadge;
            _fullBody = beat.Body ?? "";
            if (_body != null)
                _body.text = "";
            if (_nextLabel != null)
                _nextLabel.text = _page >= _pages.Length - 1
                    ? Locale.Pick("CONTINUE", "ДАЛЬШЕ")
                    : Locale.Pick("NEXT", "ДАЛЕЕ");
            if (_drive != null)
                _drive.StartTyping(_fullBody);
        }

        internal void SetVisibleBody(string text)
        {
            if (_body != null)
                _body.text = text ?? "";
        }

        internal string FullBody => _fullBody;

        /// <summary>
        /// Same neon plate as the main menu: dark room, purple tubes, sign band, one warm lamp.
        /// The eyebrow sits in the sign. Rectangles only.
        /// </summary>
        private static void BuildPlate(Transform root)
        {
            ShellUi.Scenery(root, "NightStudio", new Color(0.34f, 0.32f, 0.44f));
            ShellUi.Panel(root, "ReadingPanel", new Color(0.04f, 0.04f, 0.10f, 0.90f),
                new Vector2(0.065f, 0.17f), new Vector2(0.935f, 0.83f));
            ShellUi.Panel(root, "TopEdge", Warm, new Vector2(0.065f, 0.828f), new Vector2(0.935f, 0.831f));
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

        private void Finish()
        {
            if (_drive != null)
                _drive.StopTyping();
            if (_root != null)
                Object.Destroy(_root);
            if (_onFinished != null)
                _onFinished();
        }

        /// <summary>Reveal body text over time; click Next while typing completes the line.</summary>
        private sealed class TypewriterDrive : MonoBehaviour
        {
            private StoryBeatPanel _panel;
            private string _target = "";
            private int _index;
            private float _accum;
            private bool _typing;
            private const float CharsPerSecond = 48f;

            public bool IsTyping => _typing;

            public void Bind(StoryBeatPanel panel)
            {
                _panel = panel;
            }

            public void StartTyping(string text)
            {
                _target = text ?? "";
                _index = 0;
                _accum = 0f;
                _typing = _target.Length > 0;
                if (_panel != null)
                    _panel.SetVisibleBody(_typing ? "" : _target);
            }

            public void Complete()
            {
                _typing = false;
                _index = _target.Length;
                if (_panel != null)
                    _panel.SetVisibleBody(_target);
            }

            public void StopTyping()
            {
                _typing = false;
            }

            private void Update()
            {
                if (!_typing || _panel == null)
                    return;

                _accum += Time.unscaledDeltaTime * CharsPerSecond;
                int advance = (int)_accum;
                if (advance <= 0)
                    return;

                _accum -= advance;
                _index += advance;
                if (_index >= _target.Length)
                {
                    Complete();
                    return;
                }

                _panel.SetVisibleBody(_target.Substring(0, _index));
            }
        }
    }
}
