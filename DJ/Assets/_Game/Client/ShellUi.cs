using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>Shared uGUI builders for Boot / MainMenu / Settings (runtime overlays).</summary>
    public static class ShellUi
    {
        private static Font _font;
        private static Font _smallFont;
        private const int SmallTextMaxSize = 24;
        public const string BakedFaceResource = "Fader";

        /// <summary>Bundled display face for large titles and controls.</summary>
        public static Font ResolveFont()
        {
            if (_font == null)
                _font = LoadBakedFace(BakedFaceResource) ?? BuiltinFace();
            return _font;
        }

        public static Font ResolveFont(int fontSize)
        {
            if (fontSize > SmallTextMaxSize)
                return ResolveFont();

            if (_smallFont == null)
                _smallFont = LoadBakedFace("UiFace") ?? ResolveFont();
            return _smallFont;
        }

        public static void SetFontSize(Text label, int size)
        {
            if (label == null)
                return;

            label.font = ResolveFont(size);
            label.fontSize = size;
            UseWeight(label, label.fontStyle);
        }

        /// <summary>
        /// A baked face has one weight. Bold/italic lookups miss every glyph and the label draws blank.
        /// The baked file is already bold, so Normal still reads heavy.
        /// </summary>
        public static FontStyle FaceStyle(Font font, FontStyle wanted)
        {
            if (font != null && !font.dynamic)
                return FontStyle.Normal;
            return wanted;
        }

        public static void UseWeight(Text label, FontStyle wanted)
        {
            if (label == null)
                return;
            label.fontStyle = FaceStyle(label.font, wanted);
        }

        /// <summary>
        /// Dynamic atlases only. On WebGL a request that cannot be packed throws the whole texture away.
        /// </summary>
        public static void RequestGlyphs(Font font, string value, int size, FontStyle style)
        {
            if (font == null || string.IsNullOrEmpty(value) || !font.dynamic)
                return;
            // A dynamic atlas rebuild on WebGL keeps only glyphs it can pack and drops the rest.
#if UNITY_WEBGL
            return;
#else
            if (Application.platform == RuntimePlatform.WebGLPlayer)
                return;
            font.RequestCharactersInTexture(value, size, style);
#endif
        }

        /// <summary>
        /// Width in the same units as a uGUI rect. Baked advances are at <see cref="Font.fontSize"/> and get scaled.
        /// </summary>
        public static float MeasureWidth(Font font, int size, FontStyle style, string value)
        {
            if (font == null || string.IsNullOrEmpty(value))
                return 0f;

            FontStyle lookup = FaceStyle(font, style);
            RequestGlyphs(font, value, size, lookup);
            float scale = 1f;
            if (!font.dynamic && font.fontSize > 0 && size > 0)
                scale = (float)size / font.fontSize;

            float width = 0f;
            for (int i = 0; i < value.Length; i++)
            {
                CharacterInfo info;
                if (GlyphInfo(font, value[i], size, lookup, out info))
                    width += info.advance * scale;
                else
                    width += size > 0 ? size : font.fontSize;
            }

            return width;
        }

        private static Font LoadBakedFace(string resource)
        {
            Font baked = Resources.Load<Font>(resource);
            if (baked == null || baked.dynamic)
                return null;
            if (!baked.HasCharacter('A') || !baked.HasCharacter('Я'))
                return null;
            return baked;
        }

        private static Font BuiltinFace()
        {
            Font builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtin == null)
                builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return builtin;
        }

        private static bool GlyphInfo(Font font, char glyph, int size, FontStyle style, out CharacterInfo info)
        {
            if (font.GetCharacterInfo(glyph, out info, size, style))
                return true;
            if (!font.dynamic && size != 0)
                return font.GetCharacterInfo(glyph, out info, 0, FontStyle.Normal);
            return false;
        }

        /// <summary>
        /// A dynamic font rebuilds one shared texture. Existing labels keep stale UVs and draw nothing
        /// until their mesh is asked for the same glyphs again.
        /// </summary>
        public static void RepaintTexts()
        {
            Text[] texts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include);
            for (int i = 0; i < texts.Length; i++)
            {
                Text text = texts[i];
                if (text == null)
                    continue;
                Font font = ResolveFont(text.fontSize);
                if (font == null)
                    continue;
                if (text.font != font)
                    text.font = font;
                FontStyle style = FaceStyle(font, text.fontStyle);
                if (text.fontStyle != style)
                    text.fontStyle = style;
                RequestGlyphs(font, text.text, text.fontSize, text.fontStyle);
                text.FontTextureChanged();
            }
        }

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var canvasObject = new GameObject(name);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvasObject.AddComponent<WindowCanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            EventSystem current = EventSystem.current;
            if (current == null)
            {
                var eventObject = new GameObject("EventSystem");
                current = eventObject.AddComponent<EventSystem>();
            }

            InputSystemUIInputModule module = current.GetComponent<InputSystemUIInputModule>();
            if (module == null)
            {
                StandaloneInputModule legacy = current.GetComponent<StandaloneInputModule>();
                if (legacy != null)
                    Object.Destroy(legacy);
                module = current.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            module.pointerBehavior = UIPointerBehavior.SingleMouseOrPenButMultiTouchAndTrack;
        }

        public static RawImage Scenery(Transform parent, string resource, Color tint)
        {
            var go = new GameObject(resource, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var view = go.GetComponent<RawImage>();
            view.texture = Resources.Load<Texture2D>(resource);
            view.color = tint;
            view.raycastTarget = false;
            RectTransform rect = view.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return view;
        }

        private static Sprite _switchFace;

        public static void StyleSwitch(Image image)
        {
            if (_switchFace == null)
            {
                var cap = Resources.Load<Texture2D>("SwitchFace");
                _switchFace = Sprite.Create(cap, new Rect(0, 0, cap.width, cap.height),
                    Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * 6f);
            }

            image.sprite = _switchFace;
            image.type = Image.Type.Sliced;
        }

        public static Image FullBleed(Transform parent, string name, Color color)
        {
            // Blocks raycasts (Settings dim / Boot backdrop) — keep default true.
            return Panel(parent, name, color, Vector2.zero, Vector2.one, raycastTarget: true);
        }

        /// <summary>Stretched panel (solid color) in anchor space. Décor defaults to non-blocking.</summary>
        public static Image Panel(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            bool raycastTarget = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        /// <summary>
        /// Vertical gradient via a tiny procedural Texture2D (2–4 px) stretched full-bleed.
        /// y=0 = bottom color, y=max = top color.
        /// </summary>
        public static Image VerticalGradient(
            Transform parent,
            string name,
            Color top,
            Color bottom,
            int heightPx = 4)
        {
            if (heightPx < 2)
                heightPx = 2;
            if (heightPx > 8)
                heightPx = 8;

            var tex = new Texture2D(1, heightPx, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            for (int y = 0; y < heightPx; y++)
            {
                float t = (float)y / (heightPx - 1);
                tex.SetPixel(0, y, Color.Lerp(bottom, top, t));
            }

            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, 1f, heightPx),
                new Vector2(0.5f, 0.5f),
                1f);
            sprite.hideFlags = HideFlags.DontSave;

            Image image = Panel(parent, name, Color.white, Vector2.zero, Vector2.one, raycastTarget: false);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            return image;
        }

        /// <summary>Soft radial vignette (dark edges). Procedural, no sprite assets.</summary>
        public static Image Vignette(
            Transform parent,
            string name,
            Color edge,
            float strength = 0.72f,
            int size = 48)
        {
            if (size < 16)
                size = 16;
            if (size > 128)
                size = 128;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxDist = center.magnitude;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / maxDist;
                    float a = Mathf.Clamp01((dist - 0.35f) / 0.65f);
                    a = a * a * strength;
                    tex.SetPixel(x, y, new Color(edge.r, edge.g, edge.b, a));
                }
            }

            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            sprite.hideFlags = HideFlags.DontSave;

            Image image = Panel(parent, name, Color.white, Vector2.zero, Vector2.one, raycastTarget: false);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            return image;
        }

        public static Text Label(
            Transform parent,
            string name,
            string text,
            int fontSize,
            TextAnchor align,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var label = go.AddComponent<Text>();
            SetFontSize(label, fontSize);
            label.alignment = align;
            label.color = color;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.supportRichText = false;
            label.raycastTarget = false;
            string shown = text ?? "";
            RequestGlyphs(label.font, shown, fontSize, label.fontStyle);
            label.text = shown;
            return label;
        }

        public static Button Button(
            Transform parent,
            string name,
            string caption,
            int fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color face,
            Color ink,
            UnityEngine.Events.UnityAction onClick)
        {
            Color hover = Color.Lerp(face, Color.white, 0.18f);
            Color press = Color.Lerp(face, Color.black, 0.22f);
            return Button(parent, name, caption, fontSize, anchorMin, anchorMax, face, hover, press, ink, onClick);
        }

        public static Button Button(
            Transform parent,
            string name,
            string caption,
            int fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color face,
            Color hover,
            Color press,
            Color ink,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = go.AddComponent<Image>();
            image.color = Color.white;
            StyleSwitch(image);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = face;
            colors.highlightedColor = hover;
            colors.pressedColor = press;
            colors.selectedColor = hover;
            colors.disabledColor = new Color(face.r, face.g, face.b, 0.4f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            Text label = Label(
                go.transform,
                "Label",
                caption,
                fontSize,
                TextAnchor.MiddleCenter,
                ink,
                Vector2.zero,
                Vector2.one);
            label.rectTransform.offsetMin = new Vector2(4f, 0f);
            label.rectTransform.offsetMax = new Vector2(-4f, 0f);

            return button;
        }

        public static Slider VolumeSlider(
            Transform parent,
            string name,
            float value,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var bg = go.AddComponent<Image>();
            bg.color = new Color(0.12f, 0.14f, 0.2f, 1f);

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0.02f, 0.25f);
            fillAreaRect.anchorMax = new Vector2(0.98f, 0.75f);
            fillAreaRect.offsetMin = Vector2.zero;
            fillAreaRect.offsetMax = Vector2.zero;

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fillRect = fill.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            var fillImage = fill.AddComponent<Image>();
            fillImage.color = new Color(0.35f, 0.78f, 0.72f, 1f);

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            var handleAreaRect = handleArea.AddComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(10f, 0f);
            handleAreaRect.offsetMax = new Vector2(-10f, 0f);

            var handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            var handleRect = handle.AddComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(28f, 28f);
            var handleImage = handle.AddComponent<Image>();
            handleImage.color = new Color(0.9f, 0.95f, 1f, 1f);

            var slider = go.AddComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = value;
            return slider;
        }
    }
}
