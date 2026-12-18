using UnityEngine;

namespace DeckRogue.Audio
{
    /// <summary>
    /// track_amber_bloom. One chair centered on originX.
    /// One bass: a small sitter, head nodding on beats 0 and 2.
    /// Bass off: the chair is empty. That is a thin entrance, not a fault. No red mark.
    /// Two basses: the sitter stays seated and the head is late, nodding on beats 1 and 3.
    /// Reduced flashing: chair plus a still sitter only when bass is on and there is no clash.
    /// Bass off under reduced flashing is the empty chair.
    /// </summary>
    public static class ChairSilhouette
    {
        private const int Nod = 2;

        private static readonly Color32 Wood = new Color32(150, 86, 40, 255);
        private static readonly Color32 WoodDark = new Color32(78, 44, 24, 255);
        private static readonly Color32 Cushion = new Color32(214, 150, 48, 255);
        private static readonly Color32 Cloth = new Color32(62, 40, 78, 255);
        private static readonly Color32 Skin = new Color32(224, 176, 132, 255);
        private static readonly Color32 Hair = new Color32(36, 24, 28, 255);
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
            DrawChair(pixels, width, height, originX, footY);

            bool sitter;
            bool nod;
            if (reducedFlashing)
            {
                // One still pose. A late nod would be motion, so clash keeps the chair empty.
                sitter = bassOn && !bassClash;
                nod = false;
            }
            else if (bassClash)
            {
                sitter = true;
                nod = (beat & 1) == 1;
            }
            else if (bassOn)
            {
                sitter = true;
                nod = (beat & 1) == 0;
            }
            else
            {
                sitter = false;
                nod = false;
            }

            if (sitter)
                DrawSitter(pixels, width, height, originX, footY, nod);
        }

        private static void DrawChair(Color32[] pixels, int width, int height, int ox, int foot)
        {
            Fill(pixels, width, height, ox - 8, foot, 2, 24, WoodDark);
            Fill(pixels, width, height, ox + 6, foot, 2, 24, WoodDark);
            Fill(pixels, width, height, ox - 5, foot, 2, 9, Wood);
            Fill(pixels, width, height, ox + 3, foot, 2, 9, Wood);
            Fill(pixels, width, height, ox - 8, foot + 9, 16, 3, Wood);
            Fill(pixels, width, height, ox - 6, foot + 10, 12, 1, Cushion);
            Fill(pixels, width, height, ox - 6, foot + 14, 12, 9, Cushion);
            Fill(pixels, width, height, ox - 4, foot + 22, 8, 3, Wood);
            Fill(pixels, width, height, ox - 2, foot + 24, 4, 2, Cushion);
            for (int x = -4; x <= 4; x += 4)
                Fill(pixels, width, height, ox + x, foot + 18, 1, 2, Wood);
            Fill(pixels, width, height, ox - 10, foot + 11, 4, 2, Wood);
            Fill(pixels, width, height, ox + 6, foot + 11, 4, 2, Wood);
            Fill(pixels, width, height, ox - 6, foot + 22, 12, 2, WoodDark);
        }

        private static void DrawSitter(Color32[] pixels, int width, int height, int ox, int foot, bool nod)
        {
            Fill(pixels, width, height, ox - 4, foot + 11, 8, 3, Cloth);
            Fill(pixels, width, height, ox - 3, foot + 14, 6, 5, Cloth);
            Fill(pixels, width, height, ox - 5, foot + 14, 2, 2, Skin);
            Fill(pixels, width, height, ox + 3, foot + 14, 2, 2, Skin);
            int headY = foot + 19;
            if (nod)
                headY -= Nod;
            Fill(pixels, width, height, ox - 2, headY, 5, 4, Skin);
            Fill(pixels, width, height, ox - 2, headY + 3, 5, 2, Hair);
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
