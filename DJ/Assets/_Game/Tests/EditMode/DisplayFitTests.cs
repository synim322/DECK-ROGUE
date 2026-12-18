using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class DisplayFitTests
    {
        const float Tolerance = 1e-4f;
        const float ReferenceWidth = 1920f;
        const float ReferenceHeight = 1080f;

        [Test]
        public void Host_And_Surface_ValuesStayStable()
        {
            Assert.AreEqual(0, (int)DisplayHost.Desktop);
            Assert.AreEqual(1, (int)DisplayHost.Browser);
            Assert.AreEqual(2, (int)DisplayHost.Mobile);
            Assert.AreEqual(0, (int)DisplaySurface.Window);
            Assert.AreEqual(1, (int)DisplaySurface.Viewport);
        }

        [Test]
        public void Browser_WindowedResolution_StaysOnTheViewport()
        {
            DisplayCommand command = DisplayFit.Command(DisplayHost.Browser, false, 1280, 720);

            Assert.AreEqual(DisplaySurface.Viewport, command.Surface);
            Assert.AreEqual(false, command.Fullscreen);
            Assert.AreEqual(0, command.Width);
            Assert.AreEqual(0, command.Height);
        }

        [Test]
        public void Browser_Fullscreen_DoesNotResize()
        {
            DisplayCommand command = DisplayFit.Command(DisplayHost.Browser, true, 1920, 1080);

            Assert.AreEqual(DisplaySurface.Viewport, command.Surface);
            Assert.AreEqual(true, command.Fullscreen);
            Assert.AreEqual(0, command.Width);
            Assert.AreEqual(0, command.Height);
        }

        [Test]
        public void Mobile_Windowed_StaysFullscreenViewport()
        {
            DisplayCommand command = DisplayFit.Command(DisplayHost.Mobile, false, 2560, 1440);

            Assert.AreEqual(DisplaySurface.Viewport, command.Surface);
            Assert.AreEqual(true, command.Fullscreen);
            Assert.AreEqual(0, command.Width);
            Assert.AreEqual(0, command.Height);
        }

        [Test]
        public void Desktop_Windowed_KeepsTheWindowSize()
        {
            DisplayCommand command = DisplayFit.Command(DisplayHost.Desktop, false, 1280, 720);

            Assert.AreEqual(DisplaySurface.Window, command.Surface);
            Assert.AreEqual(false, command.Fullscreen);
            Assert.AreEqual(1280, command.Width);
            Assert.AreEqual(720, command.Height);
        }

        [Test]
        public void Desktop_FullscreenNative_KeepsZero()
        {
            DisplayCommand command = DisplayFit.Command(DisplayHost.Desktop, true, 0, 0);

            Assert.AreEqual(DisplaySurface.Window, command.Surface);
            Assert.AreEqual(true, command.Fullscreen);
            Assert.AreEqual(0, command.Width);
            Assert.AreEqual(0, command.Height);
        }

        [Test]
        public void Desktop_OneAxis_BecomesNative()
        {
            DisplayCommand widthOnly = DisplayFit.Command(DisplayHost.Desktop, false, 1280, 0);
            Assert.AreEqual(DisplaySurface.Window, widthOnly.Surface);
            Assert.AreEqual(false, widthOnly.Fullscreen);
            Assert.AreEqual(0, widthOnly.Width);
            Assert.AreEqual(0, widthOnly.Height);

            DisplayCommand heightOnly = DisplayFit.Command(DisplayHost.Desktop, false, 0, 720);
            Assert.AreEqual(DisplaySurface.Window, heightOnly.Surface);
            Assert.AreEqual(false, heightOnly.Fullscreen);
            Assert.AreEqual(0, heightOnly.Width);
            Assert.AreEqual(0, heightOnly.Height);
        }

        [Test]
        public void Desktop_Negative_BecomesNative()
        {
            DisplayCommand command = DisplayFit.Command(DisplayHost.Desktop, true, -1, 1080);

            Assert.AreEqual(DisplaySurface.Window, command.Surface);
            Assert.AreEqual(true, command.Fullscreen);
            Assert.AreEqual(0, command.Width);
            Assert.AreEqual(0, command.Height);
        }

        [Test]
        public void Overlay_SameSize_MatchHalf_UiOne_IsOne()
        {
            float scale = DisplayFit.OverlayScale(1920f, 1080f, ReferenceWidth, ReferenceHeight, 0.5f, 1f);

            Assert.AreEqual(1f, scale, Tolerance);
        }

        [Test]
        public void Overlay_Windowed1280_MatchHalf_UsesTheWindow()
        {
            float scale = DisplayFit.OverlayScale(1280f, 720f, ReferenceWidth, ReferenceHeight, 0.5f, 1f);

            Assert.AreEqual(1280f / 1920f, scale, Tolerance);
        }

        [Test]
        public void Overlay_SameSize_UiScalesTheFit()
        {
            float up = DisplayFit.OverlayScale(1920f, 1080f, ReferenceWidth, ReferenceHeight, 0.5f, 1.5f);
            float down = DisplayFit.OverlayScale(1920f, 1080f, ReferenceWidth, ReferenceHeight, 0.5f, 0.75f);

            Assert.AreEqual(1.5f, up, Tolerance);
            Assert.AreEqual(0.75f, down, Tolerance);
        }

        [Test]
        public void Overlay_MatchWidth_UsesWidthRatio()
        {
            float scale = DisplayFit.OverlayScale(1280f, 720f, ReferenceWidth, ReferenceHeight, 0f, 1f);

            Assert.AreEqual(1280f / 1920f, scale, Tolerance);
        }

        [Test]
        public void Overlay_MatchHeight_UsesHeightRatio()
        {
            float scale = DisplayFit.OverlayScale(1280f, 720f, ReferenceWidth, ReferenceHeight, 1f, 1f);

            Assert.AreEqual(720f / 1080f, scale, Tolerance);
        }

        [Test]
        public void Overlay_InvalidSurface_FallsBackToUiScale()
        {
            float zeroWidth = DisplayFit.OverlayScale(0f, 720f, ReferenceWidth, ReferenceHeight, 0.5f, 1f);
            float negative = DisplayFit.OverlayScale(-1280f, 720f, ReferenceWidth, ReferenceHeight, 0.5f, 1f);
            float negativeHeight = DisplayFit.OverlayScale(1280f, -720f, ReferenceWidth, ReferenceHeight, 0.5f, 1f);
            float zeroWidthWithUi = DisplayFit.OverlayScale(0f, 720f, ReferenceWidth, ReferenceHeight, 0.5f, 1.5f);
            float zeroWidthNonPositiveUi = DisplayFit.OverlayScale(0f, 720f, ReferenceWidth, ReferenceHeight, 0.5f, 0f);

            Assert.AreEqual(1f, zeroWidth, Tolerance);
            Assert.AreEqual(1f, negative, Tolerance);
            Assert.AreEqual(1f, negativeHeight, Tolerance);
            Assert.AreEqual(1.5f, zeroWidthWithUi, Tolerance);
            Assert.AreEqual(1f, zeroWidthNonPositiveUi, Tolerance);
        }

        [Test]
        public void Overlay_NonPositiveUi_BecomesOne()
        {
            float zero = DisplayFit.OverlayScale(1920f, 1080f, ReferenceWidth, ReferenceHeight, 0.5f, 0f);
            float negative = DisplayFit.OverlayScale(1920f, 1080f, ReferenceWidth, ReferenceHeight, 0.5f, -1f);
            float windowed = DisplayFit.OverlayScale(1280f, 720f, ReferenceWidth, ReferenceHeight, 0.5f, 0f);

            Assert.AreEqual(1f, zero, Tolerance);
            Assert.AreEqual(1f, negative, Tolerance);
            Assert.AreEqual(1280f / 1920f, windowed, Tolerance);
        }

        [Test]
        public void Overlay_NanUi_TreatedAsOne()
        {
            float scale = DisplayFit.OverlayScale(1920f, 1080f, ReferenceWidth, ReferenceHeight, 0.5f, float.NaN);

            Assert.AreEqual(1f, scale, Tolerance);
        }
    }
}
