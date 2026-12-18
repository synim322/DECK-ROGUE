using UnityEngine;

namespace DeckRogue.Audio
{
    /// <summary>
    /// track_salt_chrome. One empty coat on a hook, centered on originX.
    /// The fader only widens the aisle. The coat does not step.
    /// Nobody is inside: no face, no skin, no hands, no head.
    /// Bass on: the sleeves shift two pixels on even beats. The hook and shoulders stay.
    /// Bass off: the coat hangs still. A thin entrance, not a fault. No red mark.
    /// Two basses: the whole coat sits four pixels left, toward the booth. The sleeves do not swing.
    /// Reduced flashing is one still pose. Clash keeps that shift and calm sleeves.
    /// Otherwise the coat simply hangs.
    /// </summary>
    public static class EmptyCoatSilhouette
    {
        private const int Swing = -2;
        private const int BoothShift = -4;

        private static readonly Color32 Cloth = new Color32(84, 96, 114, 255);
        private static readonly Color32 Metal = new Color32(138, 144, 152, 255);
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

            DrawPartedAisle(pixels, width, height, originX, footY, aisleOccupancy);

            int shift;
            int sleeveSwing;
            if (reducedFlashing)
            {
                // One still pose. The beat never reaches a pixel.
                sleeveSwing = 0;
                shift = bassClash ? BoothShift : 0;
            }
            else if (bassClash)
            {
                shift = BoothShift;
                sleeveSwing = 0;
            }
            else if (bassOn)
            {
                shift = 0;
                sleeveSwing = beat % 2 == 0 ? Swing : 0;
            }
            else
            {
                shift = 0;
                sleeveSwing = 0;
            }

            int hx = originX + shift;
            DrawCoat(pixels, width, height, hx, footY);
            DrawSleeves(pixels, width, height, hx + sleeveSwing, footY);
            DrawHook(pixels, width, height, hx, footY);
            Color32 seam = new Color32(101, 155, 151, 255);
            for (int i = 0; i < 5; i++)
            {
                Fill(pixels, width, height, hx - 5 + i, footY + 30 - i, 2, 1, seam);
                Fill(pixels, width, height, hx + 4 - i, footY + 30 - i, 2, 1, seam);
            }
            Fill(pixels, width, height, hx - 4, footY + 15, 9, 2, seam);
            Fill(pixels, width, height, hx - 1, footY + 15, 3, 2, Metal);
        }

        private static void DrawCoat(Color32[] pixels, int width, int height, int hx, int foot)
        {
            Fill(pixels, width, height, hx - 6, foot + 1, 13, 7, Cloth);
            Fill(pixels, width, height, hx - 4, foot + 7, 9, 10, Cloth);
            Fill(pixels, width, height, hx - 6, foot + 16, 13, 11, Cloth);
            Fill(pixels, width, height, hx - 9, foot + 26, 19, 5, Cloth);
            Fill(pixels, width, height, hx - 6, foot + 30, 5, 4, Cloth);
            Fill(pixels, width, height, hx + 2, foot + 30, 5, 4, Cloth);
        }

        private static void DrawSleeves(Color32[] pixels, int width, int height, int sx, int foot)
        {
            Fill(pixels, width, height, sx - 11, foot + 8, 2, 20, Cloth);
            Fill(pixels, width, height, sx - 8, foot + 8, 2, 20, Cloth);
            Fill(pixels, width, height, sx - 11, foot + 24, 5, 4, Cloth);
            Fill(pixels, width, height, sx + 7, foot + 8, 2, 20, Cloth);
            Fill(pixels, width, height, sx + 10, foot + 8, 2, 20, Cloth);
            Fill(pixels, width, height, sx + 7, foot + 24, 5, 4, Cloth);
        }

        private static void DrawHook(Color32[] pixels, int width, int height, int hx, int foot)
        {
            Fill(pixels, width, height, hx - 1, foot + 31, 2, 8, Metal);
            Fill(pixels, width, height, hx - 4, foot + 36, 2, 2, Metal);
            Fill(pixels, width, height, hx - 4, foot + 38, 5, 2, Metal);
            Fill(pixels, width, height, hx - 1, foot + 40, 2, 4, Metal);
        }

        private static void DrawPartedAisle(
            Color32[] pixels,
            int width,
            int height,
            int originX,
            int footY,
            float aisleOccupancy)
        {
            if (float.IsNaN(aisleOccupancy) || float.IsInfinity(aisleOccupancy))
                aisleOccupancy = 1f;
            if (aisleOccupancy < 0f)
                aisleOccupancy = 0f;
            else if (aisleOccupancy > 1f)
                aisleOccupancy = 1f;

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
