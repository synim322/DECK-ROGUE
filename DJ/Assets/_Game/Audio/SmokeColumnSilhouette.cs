using UnityEngine;

namespace DeckRogue.Audio
{
    /// <summary>
    /// track_void_static. One smoke column from the floor upward, centered on originX.
    /// Column width follows the fader: narrow at 0, wide at 1. The core stays lit.
    /// Three tiny dancers stand inside. One bass bobs them on even beats.
    /// Bass off or two basses plant their feet. The column does not go dark.
    /// Two watchers stand outside and never dance.
    /// Reduced flashing holds the dancers up when the bass is on, planted otherwise. No strobe.
    /// </summary>
    public static class SmokeColumnSilhouette
    {
        private const int ColumnNarrow = 14;
        private const int ColumnSpread = 34;
        private const int Bob = 3;

        private static readonly Color32 Smoke = new Color32(44, 46, 62, 255);
        private static readonly Color32 SmokeLit = new Color32(176, 186, 206, 255);
        private static readonly Color32 SmokeRim = new Color32(24, 26, 36, 255);
        private static readonly Color32 Dancer = new Color32(16, 14, 22, 255);
        private static readonly Color32 DancerHead = new Color32(232, 196, 150, 255);
        private static readonly Color32 Watcher = new Color32(120, 150, 170, 255);
        private static readonly Color32 Aisle = new Color32(72, 52, 32, 255);

        public static void Stamp(
            Color32[] pixels,
            int width,
            int height,
            int originX,
            int footY,
            int beat,
            bool bassOn,
            bool reducedFlashing,
            float aisleOccupancy = 1f,
            bool bassClash = false)
        {
            if (pixels == null || width < 1 || height < 1)
                return;

            aisleOccupancy = ClampOccupancy(aisleOccupancy);
            DrawPartedAisle(pixels, width, height, originX, footY, aisleOccupancy);

            int colW = ColumnNarrow + Mathf.RoundToInt(aisleOccupancy * ColumnSpread);
            int colLeft = originX - (colW / 2);
            DrawColumn(pixels, width, height, originX, colLeft, footY, colW, height);

            int bob = 0;
            if (bassOn && !bassClash && (reducedFlashing || (beat & 1) == 0))
                bob = Bob;

            DrawDancerRow(pixels, width, height, originX, footY, colW, bob);
            DrawWatcher(pixels, width, height, colLeft - 6, footY);
            DrawWatcher(pixels, width, height, colLeft + colW + 3, footY);
        }

        private static void DrawColumn(
            Color32[] pixels,
            int width,
            int height,
            int originX,
            int colLeft,
            int footY,
            int colW,
            int bitmapH)
        {
            Fill(pixels, width, height, colLeft, footY, colW, bitmapH, Smoke);
            Fill(pixels, width, height, colLeft, footY, 1, bitmapH, SmokeRim);
            Fill(pixels, width, height, colLeft + colW - 1, footY, 1, bitmapH, SmokeRim);

            // Static shoulders. They do not pulse with the beat.
            Fill(pixels, width, height, colLeft - 2, footY + 24, 3, 12, Smoke);
            Fill(pixels, width, height, colLeft + colW - 1, footY + 24, 3, 12, Smoke);
            Fill(pixels, width, height, colLeft - 1, footY + 56, 2, 10, Smoke);
            Fill(pixels, width, height, colLeft + colW - 1, footY + 56, 2, 10, Smoke);

            int coreW = colW - 2;
            if (coreW < 1)
                coreW = colW;
            Fill(pixels, width, height, originX - (coreW / 2), footY, coreW, bitmapH, SmokeLit);
        }

        private static void DrawDancerRow(
            Color32[] pixels,
            int width,
            int height,
            int originX,
            int footY,
            int colW,
            int bob)
        {
            int inner = colW - 4;
            int gap = (inner - 9) / 2;
            if (gap < 1)
                gap = 1;
            int row = 9 + gap * 2;
            int rowLeft = originX - (row / 2);
            int step = 3 + gap;
            for (int i = 0; i < 3; i++)
            {
                int cx = rowLeft + i * step + 1;
                DrawDancer(pixels, width, height, cx, footY, bob);
            }
        }

        private static void DrawDancer(Color32[] pixels, int width, int height, int cx, int foot, int bob)
        {
            int y = foot + bob;
            Fill(pixels, width, height, cx - 1, y, 1, 3, Dancer);
            Fill(pixels, width, height, cx + 1, y, 1, 3, Dancer);
            Fill(pixels, width, height, cx - 1, y + 3, 3, 3, Dancer);
            Fill(pixels, width, height, cx - 1, y + 6, 3, 2, DancerHead);
        }

        private static void DrawWatcher(Color32[] pixels, int width, int height, int x, int foot)
        {
            Fill(pixels, width, height, x, foot, 3, 2, Dancer);
            Fill(pixels, width, height, x, foot + 2, 3, 4, Watcher);
            Fill(pixels, width, height, x, foot + 6, 3, 2, Watcher);
        }

        private static float ClampOccupancy(float aisleOccupancy)
        {
            if (float.IsNaN(aisleOccupancy) || float.IsInfinity(aisleOccupancy))
                aisleOccupancy = 1f;
            if (aisleOccupancy < 0f)
                aisleOccupancy = 0f;
            else if (aisleOccupancy > 1f)
                aisleOccupancy = 1f;
            return aisleOccupancy;
        }

        private static void DrawPartedAisle(
            Color32[] pixels,
            int width,
            int height,
            int originX,
            int footY,
            float aisleOccupancy)
        {
            aisleOccupancy = ClampOccupancy(aisleOccupancy);

            int band = 16 + Mathf.RoundToInt(aisleOccupancy * 72f);
            int left = originX - (band / 2);
            int right = left + band;
            if (left < 0)
                left = 0;
            if (right > width)
                right = width;
            if (right <= left)
                return;

            Fill(pixels, width, height, left, footY, right - left, 6, Aisle);
        }

        private static void Fill(Color32[] pixels, int width, int height, int x, int y, int w, int h, Color32 color)
        {
            if (w < 1 || h < 1)
                return;

            int x0 = x < 0 ? 0 : x;
            int y0 = y < 0 ? 0 : y;
            int x1 = x + w;
            int y1 = y + h;
            if (x1 > width)
                x1 = width;
            if (y1 > height)
                y1 = height;
            if (x0 >= x1 || y0 >= y1)
                return;

            int length = pixels.Length;
            for (int py = y0; py < y1; py++)
            {
                int row = py * width;
                for (int px = x0; px < x1; px++)
                {
                    int i = row + px;
                    if ((uint)i < (uint)length)
                        pixels[i] = color;
                }
            }
        }
    }
}
