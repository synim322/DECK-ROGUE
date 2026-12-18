using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeckRogue.Audio
{
    /// <summary>Local input acknowledgement; never changes the control's hit area or value.</summary>
    public sealed class BoothControlFeedback : MonoBehaviour, IPointerDownHandler,
        IPointerUpHandler, IPointerExitHandler, ISubmitHandler
    {
        private Selectable _control;
        private Image _edge;
        private RectTransform _caption;
        private bool _pressed;
        private float _pulse;
        private Vector2 _captionOffset;

        private void Awake()
        {
            _control = GetComponent<Selectable>();
            Text caption = GetComponentInChildren<Text>();
            if (_control is Button && caption != null) _caption = caption.rectTransform;
            var marker = new GameObject("InputFeedback", typeof(RectTransform), typeof(Image));
            marker.transform.SetParent(transform, false);
            _edge = marker.GetComponent<Image>();
            _edge.raycastTarget = false;
            _edge.color = Color.clear;
            RectTransform rect = _edge.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(0f, 2f);
            Slider slider = _control as Slider;
            if (slider != null) slider.onValueChanged.AddListener(OnValueChanged);
            Button button = _control as Button;
            if (button != null) button.onClick.AddListener(Pulse);
        }

        private void OnValueChanged(float value) { Pulse(); }
        public void Pulse()
        {
            if (_control != null && _control.IsInteractable() && isActiveAndEnabled)
                _pulse = 0.22f;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || !_control.IsInteractable()) return;
            _pressed = true;
            Pulse();
        }
        public void OnPointerUp(PointerEventData e) { _pressed = false; }
        public void OnPointerExit(PointerEventData e) { _pressed = false; }
        public void OnSubmit(BaseEventData e) { Pulse(); }

        private void LateUpdate()
        {
            bool active = _control.IsInteractable();
            if (!active) _pressed = false;
            _pulse = Mathf.Max(0f, _pulse - Time.unscaledDeltaTime);
            float amount = active ? (_pressed ? 1f : _pulse / 0.22f) : 0f;
            Slider slider = _control as Slider;
            if (slider != null)
            {
                _edge.rectTransform.anchorMax = new Vector2(slider.normalizedValue, 0f);
                if (active) amount = Mathf.Max(0.18f, amount);
            }
            _edge.color = new Color(0.7f, 0.9f, 1f, amount * 0.8f);
            if (_caption != null)
            {
                // Remove only our offset, preserving responsive layout changes.
                Vector2 next = _pressed ? new Vector2(0f, -2f) : Vector2.zero;
                _caption.anchoredPosition += next - _captionOffset;
                _captionOffset = next;
            }
        }

        private void OnDisable()
        {
            _pressed = false;
            _pulse = 0f;
            if (_edge != null) _edge.color = Color.clear;
            if (_caption != null) _caption.anchoredPosition -= _captionOffset;
            _captionOffset = Vector2.zero;
        }

        private void OnDestroy()
        {
            Slider slider = _control as Slider;
            if (slider != null) slider.onValueChanged.RemoveListener(OnValueChanged);
            Button button = _control as Button;
            if (button != null) button.onClick.RemoveListener(Pulse);
        }
    }
}
