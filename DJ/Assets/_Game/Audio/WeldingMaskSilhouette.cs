using UnityEngine;

namespace DeckRogue.Audio
{
    /// <summary>
    /// track_velvet_hush. One welder centered on originX.
    /// The fader only widens the aisle. The body does not step.
    /// Bass on: the visor is down, and the head nods two pixels on even beats.
    /// Bass off: the visor is up and the face shows. A thin entrance, not a fault. No red mark.
    /// Two basses: the body stays, and the helmet slides toward the booth. No nod, no spark.
    /// Reduced flashing is one still pose. Clash keeps that glance. Bass on keeps the visor down.
    /// Otherwise the visor stays up.
    /// </summary>
    public static class WeldingMaskSilhouette
    {
        private const int Nod = 2;
        private const int BoothGlance = -4;

        private static readonly Color32 Visor = new Color32(16, 22, 30, 255);
        private static readonly Color32 Skin = new Color32(214, 156, 118, 255);
        private static readonly Color32 Cloth = new Color32(54, 62, 108, 255);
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

            bool visorDown;
            bool nod;
            int glance;
            if (reducedFlashing)
            {
                // One still pose. The beat never reaches a pixel.
                nod = false;
                if (bassClash)
                {
                    visorDown = true;
                    glance = BoothGlance;
                }
                else if (bassOn)
                {
                    visorDown = true;
                    glance = 0;
                }
                else
                {
                    visorDown = false;
                    glance = 0;
                }
            }
            else if (bassClash)
            {
                visorDown = true;
                nod = false;
                glance = BoothGlance;
            }
            else if (bassOn)
            {
                visorDown = true;
                nod = beat % 2 == 0;
                glance = 0;
            }
            else
            {
                visorDown = false;
                nod = false;
                glance = 0;
            }

            DrawBody(pixels, width, height, originX, footY);
            int headY = footY + 29;
            if (nod)
                headY -= Nod;
            DrawHead(pixels, width, height, originX + glance, headY, visorDown);
            Color32 brass = new Color32(184, 135, 84, 255);
            Fill(pixels, width, height, originX - 3, footY + 8, 7, 13, new Color32(83, 55, 59, 255));
            Fill(pixels, width, height, originX - 3, footY + 19, 7, 1, brass);
            Fill(pixels, width, height, originX + glance - 3, headY + 3, 1, 2, brass);
        }

        private static void DrawBody(Color32[] pixels, int width, int height, int ox, int foot)
        {
            Fill(pixels, width, height, ox - 4, foot, 4, 3, Cloth);
            Fill(pixels, width, height, ox + 1, foot, 4, 3, Cloth);
            Fill(pixels, width, height, ox - 3, foot + 3, 3, 13, Cloth);
            Fill(pixels, width, height, ox + 1, foot + 3, 3, 13, Cloth);
            Fill(pixels, width, height, ox - 4, foot + 15, 9, 12, Cloth);
            Fill(pixels, width, height, ox - 8, foot + 16, 3, 10, Cloth);
            Fill(pixels, width, height, ox + 6, foot + 16, 3, 10, Cloth);
            Fill(pixels, width, height, ox - 8, foot + 24, 17, 5, Cloth);
        }

        private static void DrawHead(Color32[] pixels, int width, int height, int headX, int headY, bool visorDown)
        {
            Fill(pixels, width, height, headX - 2, headY, 4, 3, Skin);

            if (visorDown)
            {
                // Helmet and a wider plate. Both are the same dark glass. No window, no spark.
                Fill(pixels, width, height, headX - 6, headY + 2, 13, 11, Visor);
                Fill(pixels, width, height, headX - 7, headY + 5, 15, 5, Visor);
                return;
            }

            Fill(pixels, width, height, headX - 3, headY + 2, 7, 8, Skin);
            Fill(pixels, width, height, headX - 2, headY + 6, 2, 2, Visor);
            Fill(pixels, width, height, headX + 1, headY + 6, 2, 2, Visor);
            Fill(pixels, width, height, headX - 5, headY + 8, 2, 2, Visor);
            Fill(pixels, width, height, headX + 4, headY + 8, 2, 2, Visor);
            Fill(pixels, width, height, headX - 6, headY + 9, 13, 6, Visor);
            Fill(pixels, width, height, headX - 7, headY + 12, 15, 3, Visor);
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
