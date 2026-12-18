using UnityEngine;

namespace DeckRogue.Audio
{
    /// <summary>
    /// track_hardline_yellow. One courier centered on originX.
    /// The fader only widens the aisle. The body does not step.
    /// Bass on: the ice block clicks two pixels up on even beats. The body stays.
    /// Bass off: the ice rests in the hands. A thin entrance, not a fault. No red mark.
    /// Two basses: the body stays, and the head slides four pixels left toward the booth. The ice does not click.
    /// Reduced flashing is one still pose. Clash keeps that glance and a calm block.
    /// Otherwise the ice simply rests in the hands.
    /// </summary>
    public static class IceCourierSilhouette
    {
        private const int Click = 2;
        private const int BoothGlance = -4;

        private static readonly Color32 Cloth = new Color32(44, 40, 64, 255);
        private static readonly Color32 Skin = new Color32(212, 160, 122, 255);
        private static readonly Color32 Ice = new Color32(78, 156, 172, 255);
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

            int glance;
            int iceLift;
            if (reducedFlashing)
            {
                // One still pose. The beat never reaches a pixel.
                iceLift = 0;
                glance = bassClash ? BoothGlance : 0;
            }
            else if (bassClash)
            {
                glance = BoothGlance;
                iceLift = 0;
            }
            else if (bassOn)
            {
                glance = 0;
                iceLift = beat % 2 == 0 ? Click : 0;
            }
            else
            {
                glance = 0;
                iceLift = 0;
            }

            DrawBody(pixels, width, height, originX, footY);
            DrawIce(pixels, width, height, originX, footY + 18 + iceLift);
            DrawHead(pixels, width, height, originX + glance, footY + 29);
        }

        private static void DrawBody(Color32[] pixels, int width, int height, int ox, int foot)
        {
            Fill(pixels, width, height, ox - 4, foot, 4, 3, Cloth);
            Fill(pixels, width, height, ox + 1, foot, 4, 3, Cloth);
            Fill(pixels, width, height, ox - 3, foot + 3, 3, 13, Cloth);
            Fill(pixels, width, height, ox + 1, foot + 3, 3, 13, Cloth);
            Fill(pixels, width, height, ox - 4, foot + 15, 9, 12, Cloth);
            Fill(pixels, width, height, ox - 8, foot + 18, 3, 8, Cloth);
            Fill(pixels, width, height, ox + 6, foot + 18, 3, 8, Cloth);
            Fill(pixels, width, height, ox - 8, foot + 24, 17, 5, Cloth);
            Fill(pixels, width, height, ox - 7, foot + 17, 3, 3, Skin);
            Fill(pixels, width, height, ox + 4, foot + 17, 3, 3, Skin);
        }

        private static void DrawIce(Color32[] pixels, int width, int height, int ox, int iceY)
        {
            Fill(pixels, width, height, ox - 6, iceY, 12, 6, new Color32(42, 94, 146, 255));
            Fill(pixels, width, height, ox - 5, iceY + 2, 10, 4, Ice);
            Fill(pixels, width, height, ox - 4, iceY + 5, 4, 3, new Color32(208, 253, 255, 255));
            Fill(pixels, width, height, ox + 1, iceY + 4, 3, 3, new Color32(143, 203, 250, 255));
        }

        private static void DrawHead(Color32[] pixels, int width, int height, int headX, int headY)
        {
            Fill(pixels, width, height, headX - 2, headY, 4, 3, Skin);
            Fill(pixels, width, height, headX - 3, headY + 2, 7, 6, Skin);
            Fill(pixels, width, height, headX - 2, headY + 4, 2, 2, Cloth);
            Fill(pixels, width, height, headX + 1, headY + 4, 2, 2, Cloth);
            Fill(pixels, width, height, headX - 6, headY + 7, 13, 2, Cloth);
            Fill(pixels, width, height, headX - 4, headY + 8, 9, 4, Cloth);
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
