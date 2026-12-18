using DeckRogue.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>Scale from the pointer window, not the monitor behind it.</summary>
    public class WindowCanvasScaler : CanvasScaler
    {
        protected override void HandleScaleWithScreenSize()
        {
            if (Screen.width < 1 || Screen.height < 1)
            {
                base.HandleScaleWithScreenSize();
                return;
            }

            float ui = GameSettings.UiScale;
            if (ui < 0.75f)
                ui = 0.75f;
            if (ui > 1.5f)
                ui = 1.5f;

            float scale = DisplayFit.OverlayScale(
                Screen.width,
                Screen.height,
                referenceResolution.x,
                referenceResolution.y,
                matchWidthOrHeight,
                ui);
            SetScaleFactor(scale);
            SetReferencePixelsPerUnit(referencePixelsPerUnit);
        }
    }
}
