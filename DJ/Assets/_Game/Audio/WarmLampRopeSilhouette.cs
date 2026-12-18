using UnityEngine;

namespace DeckRogue.Audio
{
    /// <summary>
    /// track_prism_choir. One rope of warm lamps, centered on originX.
    /// The fader only widens the aisle. The rope does not walk.
    /// Not a person: no face, no body, no coat.
    /// Bass on: the hanging lamps shift two pixels on even beats. The rope and nail stay.
    /// Bass off: the lamps hang still, dim. A thin entrance, not a fault.
    /// Two basses: the whole rope sits four pixels left, toward the booth. The lamps do not sway.
    /// Reduced flashing is one still pose. Clash keeps that shift and calm bulbs.
    /// Otherwise the rope simply hangs.
    /// Dream Lounge stamps the same rope over its couches. Those bulbs stay warm when the bass
    /// is off, and they do not paint a floor aisle, so the room stays night.
    /// </summary>
    public static class WarmLampRopeSilhouette
    {
        private const int Sway = -2;
        private const int BoothShift = -4;

        private static readonly Color32 Rope = new Color32(96, 64, 40, 255);
        private static readonly Color32 Metal = new Color32(138, 144, 152, 255);
        private static readonly Color32 Warm = new Color32(232, 148, 48, 255);
        private static readonly Color32 Dim = new Color32(120, 72, 28, 255);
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
            int lampSway;
            Color32 bulb;
            if (reducedFlashing)
            {
                // One still pose. The beat never reaches a pixel.
                lampSway = 0;
                shift = bassClash ? BoothShift : 0;
                bulb = Dim;
            }
            else if (bassClash)
            {
                shift = BoothShift;
                lampSway = 0;
                bulb = Warm;
            }
            else if (bassOn)
            {
                shift = 0;
                lampSway = beat % 2 == 0 ? Sway : 0;
                bulb = Warm;
            }
            else
            {
                shift = 0;
                lampSway = 0;
                bulb = Dim;
            }

            int hx = originX + shift;
            DrawAnchor(pixels, width, height, hx, footY);
            DrawLamps(pixels, width, height, hx + lampSway, footY, bulb);
        }

        /// <summary>
        /// Lounge practicals. Same rope and bulbs, no floor aisle.
        /// Bass off stays warm and still. Reduced flashing is the dim still pose.
        /// </summary>
        public static void StampLounge(
            Color32[] pixels,
            int width,
            int height,
            int originX,
            int yokeY,
            int beat,
            bool bassOn,
            bool reducedFlashing,
            bool bassClash = false)
        {
            if (pixels == null || width < 1 || height < 1)
                return;

            int shift = 0;
            int lampSway = 0;
            Color32 bulb = Warm;
            if (reducedFlashing)
            {
                shift = bassClash ? BoothShift : 0;
                bulb = Dim;
            }
            else if (bassClash)
            {
                shift = BoothShift;
                bulb = Warm;
            }
            else if (bassOn)
            {
                lampSway = beat % 2 == 0 ? Sway : 0;
                bulb = Warm;
            }

            int foot = yokeY - 96;
            int hx = originX + shift;
            DrawAnchor(pixels, width, height, hx, foot);
            DrawLamps(pixels, width, height, hx + lampSway, foot, bulb);
        }

        private static void DrawAnchor(Color32[] pixels, int width, int height, int hx, int foot)
        {
            Fill(pixels, width, height, hx - 26, foot + 96, 52, 2, Rope);
            Fill(pixels, width, height, hx - 1, foot + 96, 2, 8, Metal);
        }

        private static void DrawLamps(Color32[] pixels, int width, int height, int hx, int foot, Color32 bulb)
        {
            DrawLamp(pixels, width, height, hx - 20, foot, 14, bulb);
            DrawLamp(pixels, width, height, hx - 10, foot, 8, bulb);
            DrawLamp(pixels, width, height, hx, foot, 12, bulb);
            DrawLamp(pixels, width, height, hx + 10, foot, 10, bulb);
            DrawLamp(pixels, width, height, hx + 20, foot, 9, bulb);
        }

        private static void DrawLamp(Color32[] pixels, int width, int height, int cx, int foot, int cord, Color32 bulb)
        {
            int yoke = foot + 96;
            Fill(pixels, width, height, cx - 1, yoke - cord, 2, cord, Rope);
            int baseY = yoke - cord - 6;
            Fill(pixels, width, height, cx - 2, baseY + 5, 4, 2, Metal);
            Fill(pixels, width, height, cx - 3, baseY + 1, 6, 4, bulb);
            Fill(pixels, width, height, cx - 2, baseY, 4, 1, bulb);
            Fill(pixels, width, height, cx - 1, baseY + 2, 2, 3, Color32.Lerp(bulb, new Color32(255, 226, 161, 255), 0.45f));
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
