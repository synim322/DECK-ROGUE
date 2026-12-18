using UnityEngine;

namespace DeckRogue.Audio
{
    /// <summary>
    /// One giraffe in a rented suit, stamped in the aisle after the crowd ladder.
    /// The body stays on originX. aisleOccupancy parts the floor under him.
    /// Kick stretches the neck. Off-quarters lift a knee. The backbeat is a stride.
    /// Bass off holds the neck and scuffs both feet.
    /// Two basses plant both feet, hold the neck, and drop the eyes toward the booth.
    /// Reduced flashing is one planted pose. The aisle band still draws.
    /// </summary>
    public static class GiraffeSilhouette
    {
        private const int NeckRest = 36;
        private const int NeckKick = 52;
        private const int NeckBase = 22;

        private static readonly Color32 Hide = new Color32(214, 168, 72, 255);
        private static readonly Color32 HideDeep = new Color32(140, 88, 36, 255);
        private static readonly Color32 Spot = new Color32(88, 46, 22, 255);
        private static readonly Color32 JacketColor = new Color32(32, 28, 46, 255);
        private static readonly Color32 Sleeve = new Color32(18, 16, 30, 255);
        private static readonly Color32 Trouser = new Color32(46, 42, 64, 255);
        private static readonly Color32 Shoe = new Color32(14, 12, 20, 255);
        private static readonly Color32 Shirt = new Color32(232, 226, 208, 255);
        private static readonly Color32 Bow = new Color32(164, 36, 48, 255);
        private static readonly Color32 Eye = new Color32(20, 12, 16, 255);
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

            int neckH = NeckRest;
            int leftX = -5;
            int rightX = 2;
            bool liftLeft = false;
            bool liftRight = false;

            // Clash plants him and looks down. Reduced flashing is the same body, eyes level.
            // Live bass: neck on 0, knees on 1 and 3, stride on 2. Bass off scuffs.
            if (!bassClash && !reducedFlashing)
            {
                if (bassOn)
                {
                    if (beat == 0)
                        neckH = NeckKick;
                    else if (beat == 1)
                        liftLeft = true;
                    else if (beat == 2)
                    {
                        leftX = -7;
                        rightX = 4;
                    }
                    else if (beat == 3)
                        liftRight = true;
                }
                else if ((beat & 1) == 0)
                {
                    leftX = -7;
                    rightX = 0;
                }
                else
                {
                    leftX = -3;
                    rightX = 4;
                }
            }

            if (liftLeft)
                DrawLiftedKnee(pixels, width, height, originX, footY, true);
            else
                DrawPlantedLeg(pixels, width, height, originX + leftX, footY);

            if (liftRight)
                DrawLiftedKnee(pixels, width, height, originX, footY, false);
            else
                DrawPlantedLeg(pixels, width, height, originX + rightX, footY);

            DrawSuit(pixels, width, height, originX, footY);
            DrawNeckAndHead(pixels, width, height, originX, footY + NeckBase, neckH, bassClash);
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

        private static void DrawPlantedLeg(Color32[] pixels, int width, int height, int x, int y)
        {
            Fill(pixels, width, height, x, y + 2, 3, 12, Trouser);
            Fill(pixels, width, height, x, y, 3, 2, Shoe);
        }

        private static void DrawLiftedKnee(Color32[] pixels, int width, int height, int ox, int oy, bool left)
        {
            if (left)
            {
                Fill(pixels, width, height, ox - 6, oy + 8, 5, 5, Trouser);
                Fill(pixels, width, height, ox - 6, oy + 5, 3, 5, Trouser);
                Fill(pixels, width, height, ox - 6, oy + 5, 4, 2, Shoe);
                return;
            }

            Fill(pixels, width, height, ox + 2, oy + 8, 5, 5, Trouser);
            Fill(pixels, width, height, ox + 4, oy + 5, 3, 5, Trouser);
            Fill(pixels, width, height, ox + 3, oy + 5, 4, 2, Shoe);
        }

        private static void DrawSuit(Color32[] pixels, int width, int height, int ox, int oy)
        {
            Fill(pixels, width, height, ox - 6, oy + 12, 13, 12, JacketColor);
            Fill(pixels, width, height, ox - 6, oy + 14, 2, 8, Sleeve);
            Fill(pixels, width, height, ox + 5, oy + 14, 2, 8, Sleeve);
            Fill(pixels, width, height, ox - 1, oy + 14, 2, 8, Shirt);
        }

        private static void DrawNeckAndHead(
            Color32[] pixels,
            int width,
            int height,
            int ox,
            int neckY,
            int neckH,
            bool lookDown)
        {
            Fill(pixels, width, height, ox - 2, neckY, 4, neckH, Hide);
            Fill(pixels, width, height, ox - 2, neckY, 1, neckH, HideDeep);

            for (int s = 6; s + 2 <= neckH; s += 10)
            {
                int spotX = ((s / 10) & 1) == 0 ? ox - 2 : ox;
                Fill(pixels, width, height, spotX, neckY + s, 2, 2, Spot);
            }

            Fill(pixels, width, height, ox - 3, neckY, 7, 2, Bow);

            int headY = neckY + neckH - 2;
            Fill(pixels, width, height, ox - 3, headY, 7, 6, Hide);
            Fill(pixels, width, height, ox - 2, headY, 4, 2, HideDeep);
            Fill(pixels, width, height, ox - 5, headY + 3, 2, 2, Hide);
            Fill(pixels, width, height, ox + 4, headY + 3, 2, 2, Hide);
            Fill(pixels, width, height, ox - 1, headY + 6, 1, 3, Hide);
            Fill(pixels, width, height, ox + 1, headY + 6, 1, 3, Hide);
            Fill(pixels, width, height, ox - 1, headY + 8, 1, 1, Spot);
            Fill(pixels, width, height, ox + 1, headY + 8, 1, 1, Spot);
            Fill(pixels, width, height, ox + 2, headY, 7, 3, Hide);
            Fill(pixels, width, height, ox + 7, headY + 2, 2, 1, Spot);
            Fill(pixels, width, height, ox - 3, neckY + 3, 1, neckH - 5, Spot);
            int eyeRow = headY + 3;
            if (lookDown)
                eyeRow -= 1;
            Fill(pixels, width, height, ox - 2, eyeRow, 1, 1, Eye);
            Fill(pixels, width, height, ox + 2, eyeRow, 1, 1, Eye);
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
