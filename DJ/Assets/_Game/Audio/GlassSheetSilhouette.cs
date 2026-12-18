using UnityEngine;

namespace DeckRogue.Audio
{
    /// <summary>
    /// track_glass_rain. One wet sheet hung on two cables, centered on originX.
    /// Half occupancy keeps it high: the cables stay long and the sheet starts high.
    /// Full occupancy shortens the cables and drops the sheet toward the floor.
    /// One bass: a stream steps down the center fold on the beat.
    /// Bass off: the film is dry, a few static specks, no stream.
    /// Two basses: the stream sits a few pixels off the fold and does not ride the beat.
    /// Reduced flashing holds whichever of those poses is current. No strobe.
    /// </summary>
    public static class GlassSheetSilhouette
    {
        private const int SheetW = 16;
        private const int SheetH = 34;
        private const int StreamW = 2;
        private const int StreamH = 14;
        private const int StreamStep = 6;
        private const int HighHang = 76;
        private const int LowHang = 8;
        private const int CableLong = 26;
        private const int CableShort = 6;
        private const int ClashShift = 4;

        private static readonly Color32 SheetDry = new Color32(186, 214, 220, 255);
        private static readonly Color32 SheetWet = new Color32(96, 164, 186, 255);
        private static readonly Color32 Hem = new Color32(52, 84, 102, 255);
        private static readonly Color32 Cable = new Color32(28, 32, 44, 255);
        private static readonly Color32 Stream = new Color32(72, 210, 228, 255);
        private static readonly Color32 Speck = new Color32(236, 240, 234, 255);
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

            // Ease-in: occupancy 0.5 is still near the ceiling. 1 sits just over the floor.
            float drop = aisleOccupancy * aisleOccupancy;
            int sheetY = footY + HighHang + Mathf.RoundToInt((LowHang - HighHang) * drop);
            int cableLen = CableLong + Mathf.RoundToInt((CableShort - CableLong) * drop);

            DrawCables(pixels, width, height, originX, sheetY + SheetH, cableLen);
            bool wet = bassOn || bassClash;
            Fill(pixels, width, height, originX - (SheetW / 2), sheetY, SheetW, SheetH, wet ? SheetWet : SheetDry);
            Fill(pixels, width, height, originX - (SheetW / 2), sheetY, 1, SheetH, Hem);
            Fill(pixels, width, height, originX + (SheetW / 2) - 1, sheetY, 1, SheetH, Hem);
            for (int stripe = 0; stripe < 3; stripe++)
            {
                for (int step = 0; step < 5; step++)
                    Fill(pixels, width, height, originX - 6 + step, sheetY + 5 + stripe * 8 + step,
                        3, 1, new Color32(159, 222, 231, 255));
            }
            // Center fold. The live stream covers it. Clash misses it.
            Fill(pixels, width, height, originX, sheetY, 1, SheetH, Hem);
            Fill(pixels, width, height, originX - (SheetW / 2) - 1, sheetY + SheetH, SheetW + 2, 2, Cable);

            if (!wet)
            {
                DrawSpecks(pixels, width, height, originX, sheetY);
                return;
            }

            // Clash is off the beat: held still and shifted. Reduced flashing holds the top of the run.
            int phase = 0;
            int shift = bassClash ? ClashShift : 0;
            if (bassOn && !bassClash && !reducedFlashing)
                phase = beat & 3;

            // y grows upward, so later beats sit closer to the floor.
            int streamX = originX - 1 + shift;
            int streamTop = SheetH - StreamH - 2;
            int streamY = sheetY + streamTop - phase * StreamStep;
            Fill(pixels, width, height, streamX, streamY, StreamW, StreamH, Stream);
        }

        private static void DrawCables(Color32[] pixels, int width, int height, int ox, int sheetTop, int cableLen)
        {
            int left = ox - 7;
            int right = ox + 6;
            Fill(pixels, width, height, left, sheetTop, 1, cableLen, Cable);
            Fill(pixels, width, height, right, sheetTop, 1, cableLen, Cable);
            int hook = sheetTop + cableLen - 2;
            Fill(pixels, width, height, left - 1, hook, 3, 2, Cable);
            Fill(pixels, width, height, right - 1, hook, 3, 2, Cable);
        }

        private static void DrawSpecks(Color32[] pixels, int width, int height, int ox, int sheetY)
        {
            Fill(pixels, width, height, ox - 5, sheetY + 7, 1, 1, Speck);
            Fill(pixels, width, height, ox + 3, sheetY + 12, 1, 1, Speck);
            Fill(pixels, width, height, ox - 2, sheetY + 19, 1, 1, Speck);
            Fill(pixels, width, height, ox + 4, sheetY + 25, 1, 1, Speck);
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
