using UnityEngine;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>
    /// SetResolution lands after the current frame. Until each overlay is built again,
    /// its hit rects stay on the previous window and clicks miss the widgets.
    /// </summary>
    public sealed class DisplayRealign : MonoBehaviour
    {
        private int _frames;

        public static void Request()
        {
            DisplayRealign host = Object.FindAnyObjectByType<DisplayRealign>();
            if (host == null)
            {
                var go = new GameObject("DisplayRealign");
                go.hideFlags = HideFlags.HideAndDontSave;
                Object.DontDestroyOnLoad(go);
                host = go.AddComponent<DisplayRealign>();
            }

            host._frames = 3;
        }

        private void LateUpdate()
        {
            if (_frames <= 0)
                return;

            _frames--;
            Canvas.ForceUpdateCanvases();
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas == null || !canvas.isRootCanvas)
                    continue;
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    continue;

                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler == null || !scaler.isActiveAndEnabled)
                    continue;

                scaler.enabled = false;
                scaler.enabled = true;
            }
        }
    }
}
