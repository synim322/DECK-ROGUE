using System;

namespace DeckRogue.Core
{
    public enum DisplayHost
    {
        Desktop = 0,
        Browser = 1,
        Mobile = 2
    }

    public enum DisplaySurface
    {
        Window = 0,
        Viewport = 1
    }

    public readonly struct DisplayCommand
    {
        public DisplaySurface Surface { get; }
        public bool Fullscreen { get; }
        public int Width { get; }
        public int Height { get; }

        public DisplayCommand(DisplaySurface surface, bool fullscreen, int width, int height)
        {
            Surface = surface;
            Fullscreen = fullscreen;
            Width = width;
            Height = height;
        }
    }

    /// <summary>
    /// Chooses the surface a set is drawn on, and the booth overlay scale for the
    /// window the pointer is in. Browser and mobile must not resize.
    /// Screen.SetResolution on WebGL resizes the canvas bitmap and leaves the page
    /// box and the pointer on the old grid, so every control slides off the cursor.
    /// The browser viewport is the surface. SetResolution on Android separates the
    /// touch surface from the buffer, so the device surface stays fullscreen.
    /// OverlayScale's screen size is that pointer surface, never the monitor
    /// behind a smaller window.
    /// </summary>
    public static class DisplayFit
    {
        public static DisplayCommand Command(DisplayHost host, bool fullscreen, int width, int height)
        {
            if (host == DisplayHost.Browser)
                return new DisplayCommand(DisplaySurface.Viewport, fullscreen, 0, 0);

            if (host == DisplayHost.Mobile)
                return new DisplayCommand(DisplaySurface.Viewport, true, 0, 0);

            int safeWidth = width < 0 ? 0 : width;
            int safeHeight = height < 0 ? 0 : height;
            if ((safeWidth == 0) != (safeHeight == 0))
            {
                safeWidth = 0;
                safeHeight = 0;
            }

            return new DisplayCommand(DisplaySurface.Window, fullscreen, safeWidth, safeHeight);
        }

        public static float OverlayScale(float screenWidth, float screenHeight, float referenceWidth, float referenceHeight, float match, float uiScale)
        {
            if (screenWidth < 1f || screenHeight < 1f || referenceWidth < 1f || referenceHeight < 1f)
                return PositiveUi(uiScale);

            double weight = match;
            if (double.IsNaN(weight) || double.IsInfinity(weight))
                weight = 0.5d;
            else if (weight < 0d)
                weight = 0d;
            else if (weight > 1d)
                weight = 1d;

            double logWidth = Math.Log(screenWidth / (double)referenceWidth, 2d);
            double logHeight = Math.Log(screenHeight / (double)referenceHeight, 2d);
            double blended = logWidth + (logHeight - logWidth) * weight;
            double scale = Math.Pow(2d, blended) * PositiveUi(uiScale);
            if (double.IsNaN(scale) || double.IsInfinity(scale) || scale < 0.01d)
                return 0.01f;

            float result = (float)scale;
            if (float.IsNaN(result) || float.IsInfinity(result) || result < 0.01f)
                return 0.01f;

            return result;
        }

        /// <summary>NaN, infinity, or a non-positive UI scale becomes 1. Other values pass through.</summary>
        private static float PositiveUi(float uiScale)
        {
            if (float.IsNaN(uiScale) || float.IsInfinity(uiScale) || uiScale <= 0f)
                return 1f;
            return uiScale;
        }
    }
}
