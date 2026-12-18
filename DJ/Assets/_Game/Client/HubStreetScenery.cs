using UnityEngine;

namespace DeckRogue.Client
{
    /// <summary>
    /// Afternoon hub street after the club. Flat panels only, back to front.
    /// Brick, awning, and lamps match the hub frame. The door holes stay put.
    /// </summary>
    public static class HubStreetScenery
    {
        private const float HoleX0 = 0.40f;
        private const float HoleY0 = 0.62f;
        private const float HoleX1 = 0.60f;
        private const float HoleY1 = 0.86f;

        public static void Paint(Transform root)
        {
            PaintStreet(root);
            var facade = ShellUi.Scenery(root, "DayStreet", Color.white);
            facade.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            Box(root, "ShopSignBoard", DayLightPalette.Plate, 0.04f, 0.79f, 0.28f, 0.87f);
            Box(root, "AlleySignBoard", DayLightPalette.Plate, 0.78f, 0.78f, 0.96f, 0.86f);
            PaintChoices(root);
        }

        private static void PaintSky(Transform root)
        {
            // Two flat bands. Blue above, a lighter blue at the roofs. No wash.
            Box(root, "ScenerySky", DayLightPalette.SkyTop, 0f, 0.62f, 1f, 1f);
            Box(root, "SceneryHorizon", DayLightPalette.SkyLow, 0f, 0.62f, 1f, 0.74f);
        }

        private static void PaintSun(Transform root)
        {
            // Afternoon sun in the sky notch above the booth door. Round on 1920×1080.
            const float cx = 0.548f;
            const float cy = 0.880f;
            float arm = 15f / 1920f;
            float thick = 2.4f / 1080f;
            float rx = 20f / 1920f;
            Box(root, "ScenerySunRayL", DayLightPalette.Sun, cx - rx - arm, cy - thick, cx - rx + 0.002f, cy + thick);
            Box(root, "ScenerySunRayR", DayLightPalette.Sun, cx + rx - 0.002f, cy - thick, cx + rx + arm, cy + thick);
            Disc(root, "ScenerySun", DayLightPalette.Sun, cx, cy, 20f);
            Disc(root, "ScenerySunCore", DayLightPalette.SunCore, cx, cy, 10f);
        }

        private static void PaintClouds(Transform root)
        {
            Cloud(root, "SceneryCloudA", 0.60f, 0.752f, 0.16f, 0.09f);
            Cloud(root, "SceneryCloudB", 0.655f, 0.828f, 0.10f, 0.064f);
            Cloud(root, "SceneryCloudC", 0.64f, 0.700f, 0.15f, 0.07f);
        }

        private static void Cloud(Transform parent, string name, float x, float y, float w, float h)
        {
            Box(parent, name + "Belly", DayLightPalette.Cloud, x + w * 0.14f, y, x + w * 0.82f, y + h * 0.48f);
            Box(parent, name + "Body", DayLightPalette.Cloud, x + w * 0.06f, y + h * 0.26f, x + w * 0.94f, y + h * 0.68f);
            Box(parent, name + "PuffL", DayLightPalette.Cloud, x, y + h * 0.40f, x + w * 0.46f, y + h * 0.86f);
            Box(parent, name + "PuffR", DayLightPalette.Cloud, x + w * 0.38f, y + h * 0.46f, x + w, y + h);
        }

        private static void PaintRoofs(Transform root)
        {
            float[] x0 = { 0.00f, 0.10f, 0.19f, 0.29f, 0.38f, 0.48f, 0.57f, 0.66f, 0.75f, 0.84f, 0.93f };
            float[] x1 = { 0.11f, 0.20f, 0.30f, 0.39f, 0.49f, 0.58f, 0.67f, 0.76f, 0.85f, 0.94f, 1.00f };
            float[] top = { 0.71f, 0.74f, 0.675f, 0.725f, 0.70f, 0.74f, 0.665f, 0.735f, 0.69f, 0.72f, 0.68f };
            for (int i = 0; i < x0.Length; i++)
            {
                Color color = (i % 2 == 0) ? DayLightPalette.Brick : DayLightPalette.BrickShade;
                Box(root, "SceneryRoof" + i, color, x0[i], 0.66f, x1[i], top[i]);
                if (i % 3 == 0)
                {
                    float cap = top[i] + 0.022f;
                    if (cap > 0.758f)
                        cap = 0.758f;
                    Box(root, "SceneryChimney" + i, DayLightPalette.Ink, x0[i] + 0.018f, top[i] - 0.004f, x0[i] + 0.034f, cap);
                }
            }

            // Stepped gable in the gap between booth and alley.
            Box(root, "SceneryGable0", DayLightPalette.Brick, 0.675f, 0.66f, 0.735f, 0.70f);
            Box(root, "SceneryGable1", DayLightPalette.BrickShade, 0.688f, 0.70f, 0.722f, 0.728f);
            Box(root, "SceneryGable2", DayLightPalette.Brick, 0.698f, 0.728f, 0.712f, 0.748f);
            Box(root, "SceneryAntenna", DayLightPalette.Ink, 0.704f, 0.748f, 0.708f, 0.772f);
            Box(root, "SceneryAntennaArm", DayLightPalette.Ink, 0.696f, 0.766f, 0.716f, 0.770f);
        }

        private static void PaintTree(Transform root)
        {
            // Left canopy. Stays off the shop sign letters.
            Box(root, "SceneryTrunk", DayLightPalette.WoodDark, 0.006f, 0.66f, 0.020f, 0.78f);
            Box(root, "SceneryCanopyA", DayLightPalette.LeafDark, 0.000f, 0.72f, 0.040f, 0.80f);
            Box(root, "SceneryCanopyB", DayLightPalette.Leaf, 0.000f, 0.76f, 0.048f, 0.86f);
            Box(root, "SceneryCanopyC", DayLightPalette.LeafDark, 0.008f, 0.82f, 0.042f, 0.90f);
        }

        private static void PaintStreet(Transform root)
        {
            Box(root, "SceneryCobble", DayLightPalette.Cobble, 0f, 0.16f, 1f, 0.68f);
            for (int i = 0; i < 8; i++)
            {
                float y = 0.20f + i * 0.06f;
                Box(root, "SceneryCobbleCourse" + i, DayLightPalette.CobbleGap, 0f, y, 1f, y + 0.0065f);
                float bottom = y - 0.054f;
                if (bottom < 0.16f)
                    bottom = 0.16f;
                float x = 0.015f + (i % 2) * 0.046f;
                int n = 0;
                while (x < 0.99f)
                {
                    Box(root, "SceneryCobbleJoint" + i + "x" + n, DayLightPalette.CobbleGap, x, bottom, x + 0.0055f, y);
                    x += (n % 3 == 1) ? 0.108f : 0.076f;
                    n++;
                }
            }

            Box(root, "SceneryCurb", DayLightPalette.Shadow, 0f, 0.634f, 1f, 0.65f);
        }

        private static void PaintShop(Transform root)
        {
            Box(root, "SceneryShopShadow", DayLightPalette.Shadow, 0.012f, 0.436f, 0.328f, 0.462f);
            PaintBricks(root);
            Box(root, "SceneryShopPlinth", DayLightPalette.BrickShade, 0.02f, 0.46f, 0.32f, 0.482f);
            Box(root, "SceneryShopEdge", DayLightPalette.Shadow, 0.308f, 0.46f, 0.32f, 0.736f);
            Box(root, "SceneryDownspout", DayLightPalette.Copper, 0.312f, 0.482f, 0.324f, 0.73f);
            Box(root, "SceneryDownspoutBand", DayLightPalette.WoodDark, 0.308f, 0.548f, 0.328f, 0.56f);

            Box(root, "SceneryAwningShade", DayLightPalette.Shadow, 0.02f, 0.708f, 0.32f, 0.728f);
            PaintWindow(root, "SceneryShopWinL", 0.042f, 0.648f, 0.116f, 0.712f, false);
            PaintWindow(root, "SceneryShopWinR", 0.224f, 0.648f, 0.308f, 0.712f, true);
            PaintPlanter(root, "SceneryPlanterL", 0.038f, 0.600f, 0.118f);
            PaintPlanter(root, "SceneryPlanterR", 0.220f, 0.600f, 0.310f);
            PaintShopDoor(root);
            Box(root, "SceneryShopStep", DayLightPalette.Concrete, 0.098f, 0.448f, 0.242f, 0.492f);
            Box(root, "SceneryShopStepLip", DayLightPalette.Shadow, 0.098f, 0.448f, 0.242f, 0.46f);
            PaintAwning(root);
        }

        private static void PaintBricks(Transform root)
        {
            Box(root, "SceneryShopMortar", DayLightPalette.BrickShade, 0.02f, 0.46f, 0.32f, 0.74f);
            bool offset = false;
            int row = 0;
            for (float y = 0.484f; y < 0.728f; y += 0.031f)
            {
                Color course = offset ? DayLightPalette.BrickLight : DayLightPalette.Brick;
                float x = offset ? 0.048f : 0.026f;
                int col = 0;
                while (x < 0.308f)
                {
                    float x1 = x + 0.042f;
                    if (x1 > 0.308f)
                        x1 = 0.308f;
                    Box(root, "SceneryShopBrick" + row + "x" + col, course, x, y, x1, y + 0.023f);
                    x += 0.050f;
                    col++;
                }

                offset = !offset;
                row++;
            }
        }

        private static void PaintAwning(Transform root)
        {
            const float x0 = 0.008f;
            const float x1 = 0.324f;
            const float y0 = 0.732f;
            const int bands = 6;
            float band = (0.90f - y0) / bands;
            for (int i = 0; i < bands; i++)
            {
                Color color = (i % 2 == 0) ? DayLightPalette.Awning : DayLightPalette.AwningStripe;
                Box(root, "SceneryAwning" + i, color, x0, y0 + band * i, x1, y0 + band * (i + 1));
            }

            for (int i = 0; i < 9; i++)
            {
                float x = 0.012f + i * 0.034f;
                Color color = (i % 2 == 0) ? DayLightPalette.Awning : DayLightPalette.AwningStripe;
                Box(root, "SceneryAwningTab" + i, color, x, 0.708f, x + 0.022f, 0.742f);
            }

            // Dark sign band. The locale word is drawn later, in white.
            Box(root, "SceneryShopSignFrame", DayLightPalette.Ink, 0.032f, 0.772f, 0.288f, 0.888f);
            Box(root, "SceneryShopSign", DayLightPalette.Plate, 0.04f, 0.78f, 0.28f, 0.88f);
            Box(root, "SceneryShopPhoneBand", DayLightPalette.Paper, 0.050f, 0.842f, 0.078f, 0.856f);
            Box(root, "SceneryShopPhoneL", DayLightPalette.Paper, 0.048f, 0.808f, 0.062f, 0.848f);
            Box(root, "SceneryShopPhoneR", DayLightPalette.Paper, 0.068f, 0.808f, 0.082f, 0.848f);
        }

        private static void PaintWindow(Transform root, string name, float x0, float y0, float x1, float y1, bool deck)
        {
            Box(root, name + "Sill", DayLightPalette.Wood, x0 - 0.004f, y0 - 0.01f, x1 + 0.004f, y0 + 0.004f);
            Box(root, name + "Frame", DayLightPalette.Wood, x0, y0, x1, y1);
            float ix0 = x0 + 0.006f;
            float iy0 = y0 + 0.01f;
            float ix1 = x1 - 0.006f;
            float iy1 = y1 - 0.008f;
            Box(root, name + "Glass", DayLightPalette.Glass, ix0, iy0, ix1, iy1);
            float mid = (ix0 + ix1) * 0.5f;
            Box(root, name + "Mullion", DayLightPalette.WoodDark, mid - 0.0022f, iy0, mid + 0.0022f, iy1);
            Box(root, name + "Rail", DayLightPalette.WoodDark, ix0, iy1 - 0.008f, ix1, iy1);
            if (deck)
            {
                PaintShine(root, name + "Shine", mid, iy0, ix1, iy1);
                PaintDeck(root, name + "Deck", ix0, iy0, mid, iy1);
            }
            else
            {
                PaintShine(root, name + "Shine", ix0, iy0, mid, iy1);
                float cx = (ix0 + mid) * 0.5f;
                float cy = (iy0 + iy1) * 0.55f;
                Disc(root, name + "Record", DayLightPalette.Ink, cx, cy, 16f);
                Disc(root, name + "Label", DayLightPalette.Sun, cx, cy, 6f);
            }
        }

        private static void PaintShine(Transform root, string name, float x0, float y0, float x1, float y1)
        {
            float w = (x1 - x0) * 0.18f;
            float h = (y1 - y0) * 0.14f;
            for (int i = 0; i < 4; i++)
            {
                float x = x0 + (x1 - x0) * (0.10f + i * 0.16f);
                float y = y1 - (y1 - y0) * (0.14f + i * 0.16f);
                Box(root, name + i, DayLightPalette.GlassShine, x, y - h, x + w, y);
            }
        }

        private static void PaintDeck(Transform root, string name, float x0, float y0, float x1, float y1)
        {
            float midY = (y0 + y1) * 0.5f;
            Box(root, name + "L", DayLightPalette.Ink, x0 + 0.003f, midY - 0.012f, x0 + 0.014f, midY + 0.012f);
            Box(root, name + "R", DayLightPalette.Ink, x1 - 0.014f, midY - 0.012f, x1 - 0.003f, midY + 0.012f);
            float cx = (x0 + x1) * 0.5f;
            Box(root, name + "Fader", DayLightPalette.Mint, cx - 0.0018f, y0 + 0.006f, cx + 0.0018f, y1 - 0.006f);
        }

        private static void PaintPlanter(Transform root, string name, float x0, float y0, float x1)
        {
            float y1 = y0 + 0.04f;
            Box(root, name + "Box", DayLightPalette.Wood, x0, y0, x1, y1);
            Box(root, name + "Soil", DayLightPalette.WoodDark, x0 + 0.004f, y0 + 0.026f, x1 - 0.004f, y0 + 0.04f);
            float span = x1 - x0;
            Box(root, name + "LeafA", DayLightPalette.LeafDark, x0 + span * 0.12f, y0 + 0.03f, x0 + span * 0.32f, y0 + 0.058f);
            Box(root, name + "LeafB", DayLightPalette.Leaf, x0 + span * 0.28f, y0 + 0.032f, x0 + span * 0.48f, y0 + 0.07f);
            Box(root, name + "LeafC", DayLightPalette.LeafDark, x0 + span * 0.46f, y0 + 0.03f, x0 + span * 0.66f, y0 + 0.062f);
            Box(root, name + "LeafD", DayLightPalette.Leaf, x0 + span * 0.62f, y0 + 0.034f, x0 + span * 0.86f, y0 + 0.066f);
        }

        private static void PaintShopDoor(Transform root)
        {
            Box(root, "SceneryShopDoorFrame", DayLightPalette.Wood, 0.12f, 0.48f, 0.22f, 0.62f);
            Box(root, "SceneryShopDoor", DayLightPalette.WoodDark, 0.132f, 0.492f, 0.208f, 0.608f);
            Box(root, "SceneryShopDoorRail", DayLightPalette.Wood, 0.132f, 0.542f, 0.208f, 0.554f);
            Box(root, "SceneryShopKnob", DayLightPalette.Copper, 0.186f, 0.524f, 0.202f, 0.546f);
        }

        private static void PaintBooth(Transform root)
        {
            Box(root, "SceneryBoothShadow", DayLightPalette.Shadow, 0.31f, 0.538f, 0.69f, 0.562f);

            // Facade around the door hole. The hole stays empty so the real button can cover it.
            Box(root, "SceneryBoothLeft", DayLightPalette.Concrete, 0.32f, 0.56f, HoleX0, 0.90f);
            Box(root, "SceneryBoothRight", DayLightPalette.Concrete, HoleX1, 0.56f, 0.68f, 0.90f);
            Box(root, "SceneryBoothSill", DayLightPalette.Concrete, HoleX0, 0.56f, HoleX1, HoleY0);
            Box(root, "SceneryBoothLintelL", DayLightPalette.Concrete, HoleX0, HoleY1, 0.512f, 0.90f);
            Box(root, "SceneryBoothLintelR", DayLightPalette.Concrete, 0.584f, HoleY1, HoleX1, 0.90f);

            Box(root, "SceneryBoothColL", DayLightPalette.Plate, 0.32f, 0.56f, 0.354f, 0.90f);
            Box(root, "SceneryBoothColR", DayLightPalette.Plate, 0.646f, 0.56f, 0.68f, 0.90f);
            Box(root, "SceneryBoothColShadeL", DayLightPalette.Shadow, 0.348f, 0.56f, 0.354f, 0.90f);
            Box(root, "SceneryBoothColShadeR", DayLightPalette.Shadow, 0.646f, 0.56f, 0.652f, 0.90f);

            for (int i = 0; i < 3; i++)
            {
                float y = 0.60f + i * 0.09f;
                Box(root, "SceneryBoothGrooveL" + i, DayLightPalette.Shadow, 0.358f, y, HoleX0 - 0.006f, y + 0.005f);
                Box(root, "SceneryBoothGrooveR" + i, DayLightPalette.Shadow, HoleX1 + 0.006f, y, 0.642f, y + 0.005f);
            }

            Box(root, "SceneryBoothCapL", DayLightPalette.Copper, 0.32f, 0.888f, 0.512f, 0.90f);
            Box(root, "SceneryBoothCapR", DayLightPalette.Copper, 0.584f, 0.888f, 0.68f, 0.90f);

            PaintStack(root, "ScenerySpkL", 0.356f, 0.575f, 0.394f, 0.782f);
            PaintStack(root, "ScenerySpkR", 0.606f, 0.575f, 0.644f, 0.782f);
            PaintPoster(root);

            // Warm slit in the dark door, the lamp from the hub frame.
            Box(root, "SceneryBoothLeak", DayLightPalette.Sun, 0.44f, 0.578f, 0.56f, 0.608f);
            Box(root, "SceneryBoothSlit", DayLightPalette.SunCore, 0.46f, 0.586f, 0.54f, 0.602f);
            PaintLamp(root, "SceneryLampL", 0.372f, 0.78f);
            PaintLamp(root, "SceneryLampR", 0.628f, 0.78f);
            PaintEqualizer(root);

            Box(root, "SceneryBoothFrameL", DayLightPalette.Wood, 0.386f, 0.608f, HoleX0, 0.866f);
            Box(root, "SceneryBoothFrameR", DayLightPalette.Wood, HoleX1, 0.608f, 0.614f, 0.866f);
            Box(root, "SceneryBoothFrameT", DayLightPalette.Wood, 0.386f, HoleY1, 0.614f, 0.866f);
            Box(root, "SceneryBoothFrameB", DayLightPalette.Wood, 0.386f, 0.608f, 0.614f, HoleY0);
        }

        private static void PaintLamp(Transform root, string name, float x, float y)
        {
            Box(root, name + "Arm", DayLightPalette.Ink, x - 0.003f, y + 0.012f, x + 0.003f, y + 0.046f);
            Disc(root, name, DayLightPalette.Sun, x, y, 12f);
            Disc(root, name + "Core", DayLightPalette.SunCore, x, y, 5f);
        }

        private static void PaintEqualizer(Transform root)
        {
            float[] height = { 0.018f, 0.030f, 0.014f, 0.026f };
            for (int i = 0; i < height.Length; i++)
            {
                float x = 0.358f + i * 0.010f;
                Box(root, "SceneryEq" + i, DayLightPalette.BoothGlow, x, 0.830f, x + 0.006f, 0.830f + height[i]);
            }
        }

        private static void PaintStack(Transform root, string name, float x0, float y0, float x1, float y1)
        {
            float mid = (y0 + y1) * 0.5f;
            PaintCab(root, name + "Low", x0, y0, x1, mid - 0.005f);
            PaintCab(root, name + "High", x0, mid + 0.005f, x1, y1);
            Box(root, name + "Led", DayLightPalette.Mint, x1 - 0.009f, y1 - 0.018f, x1 - 0.004f, y1 - 0.010f);
        }

        private static void PaintCab(Transform root, string name, float x0, float y0, float x1, float y1)
        {
            Box(root, name, DayLightPalette.Ink, x0, y0, x1, y1);
            Box(root, name + "Rim", DayLightPalette.Plate, x0 + 0.003f, y0 + 0.006f, x1 - 0.003f, y1 - 0.006f);
            float cx = (x0 + x1) * 0.5f;
            float cy = (y0 + y1) * 0.5f;
            Disc(root, name + "Cone", DayLightPalette.Shadow, cx, cy, 11f);
            Disc(root, name + "Cap", DayLightPalette.Ink, cx, cy, 4f);
        }

        private static void PaintPoster(Transform root)
        {
            Box(root, "SceneryPosterFrame", DayLightPalette.Ink, 0.352f, 0.792f, 0.386f, 0.856f);
            Box(root, "SceneryPoster", DayLightPalette.Paper, 0.357f, 0.800f, 0.381f, 0.848f);
            Box(root, "SceneryPosterBand", DayLightPalette.Copper, 0.357f, 0.832f, 0.381f, 0.844f);
            Box(root, "SceneryPosterMark", DayLightPalette.Ink, 0.363f, 0.806f, 0.375f, 0.824f);
        }

        private static void PaintAlley(Transform root)
        {
            Box(root, "SceneryAlleyShadow", DayLightPalette.Shadow, 0.73f, 0.342f, 0.99f, 0.364f);
            Box(root, "SceneryAlleyNear", DayLightPalette.AlleyDark, 0.74f, 0.36f, 0.98f, 0.90f);
            Box(root, "SceneryAlleyRecess", DayLightPalette.AlleyDeep, 0.802f, 0.64f, 0.97f, 0.778f);
            Box(root, "SceneryAlleyCap", DayLightPalette.AlleyDeep, 0.74f, 0.872f, 0.98f, 0.90f);

            Box(root, "SceneryAlleyWall", DayLightPalette.AlleyDark, 0.74f, 0.36f, 0.792f, 0.90f);
            Box(root, "SceneryAlleyJamb", DayLightPalette.BrickShade, 0.74f, 0.36f, 0.754f, 0.90f);
            Box(root, "SceneryAlleyInner", DayLightPalette.AlleyDeep, 0.776f, 0.36f, 0.792f, 0.778f);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.44f + i * 0.10f;
                Box(root, "SceneryAlleyCourse" + i, DayLightPalette.Shadow, 0.754f, y, 0.776f, y + 0.006f);
            }

            Box(root, "SceneryPipe", DayLightPalette.Copper, 0.756f, 0.52f, 0.772f, 0.748f);
            Box(root, "SceneryPipeRun", DayLightPalette.Copper, 0.756f, 0.728f, 0.90f, 0.744f);
            Box(root, "SceneryPipeBracket", DayLightPalette.Shadow, 0.748f, 0.64f, 0.78f, 0.652f);
            Box(root, "SceneryPipeBracketB", DayLightPalette.Shadow, 0.84f, 0.72f, 0.856f, 0.752f);

            PaintCrate(root);
            Box(root, "SceneryPuddle", DayLightPalette.Puddle, 0.828f, 0.364f, 0.93f, 0.392f);
            Box(root, "SceneryPuddleCore", DayLightPalette.Puddle, 0.85f, 0.378f, 0.91f, 0.398f);
            Box(root, "SceneryPuddleShine", DayLightPalette.GlassShine, 0.862f, 0.382f, 0.90f, 0.39f);

            Box(root, "SceneryAlleySignFrame", DayLightPalette.Copper, 0.768f, 0.768f, 0.972f, 0.872f);
            Box(root, "SceneryAlleySign", DayLightPalette.Plate, 0.78f, 0.78f, 0.96f, 0.86f);
            // Laundry line above the alley sign.
            Box(root, "SceneryLaundryLine", DayLightPalette.Ink, 0.80f, 0.892f, 0.96f, 0.898f);
            Box(root, "SceneryLaundryA", DayLightPalette.Awning, 0.82f, 0.876f, 0.85f, 0.898f);
            Box(root, "SceneryLaundryB", DayLightPalette.Paper, 0.86f, 0.878f, 0.89f, 0.898f);
            Box(root, "SceneryLaundryC", DayLightPalette.BoothGlow, 0.90f, 0.874f, 0.93f, 0.898f);
        }

        private static void PaintCrate(Transform root)
        {
            Box(root, "SceneryCrateShadow", DayLightPalette.AlleyDeep, 0.748f, 0.362f, 0.796f, 0.378f);
            Box(root, "SceneryCrate", DayLightPalette.Wood, 0.75f, 0.376f, 0.792f, 0.486f);
            Box(root, "SceneryCratePlank", DayLightPalette.WoodDark, 0.75f, 0.418f, 0.792f, 0.428f);
            Box(root, "SceneryCrateLid", DayLightPalette.WoodDark, 0.746f, 0.47f, 0.796f, 0.498f);
            Box(root, "SceneryCrateNailL", DayLightPalette.Copper, 0.756f, 0.476f, 0.763f, 0.488f);
            Box(root, "SceneryCrateNailR", DayLightPalette.Copper, 0.778f, 0.476f, 0.785f, 0.488f);
        }

        private static void PaintChoices(Transform root)
        {
            // Three walks split at the spawn. Each one ends inside its trigger.
            Box(root, "SceneryChoiceShop", DayLightPalette.Lane, 0.06f, 0.34f, 0.46f, 0.48f);
            Box(root, "SceneryChoiceShopEdge", DayLightPalette.Awning, 0.06f, 0.472f, 0.46f, 0.48f);
            Box(root, "SceneryChoiceShopCurb", DayLightPalette.Copper, 0.06f, 0.34f, 0.46f, 0.348f);

            // Runner stops on the hole line. The door rectangle above stays empty.
            Box(root, "SceneryChoiceBooth", DayLightPalette.Concrete, 0.42f, 0.48f, 0.58f, HoleY0);
            Box(root, "SceneryStep0", DayLightPalette.BrickShade, 0.42f, 0.50f, 0.58f, 0.508f);
            Box(root, "SceneryStep1", DayLightPalette.BrickShade, 0.42f, 0.54f, 0.58f, 0.548f);
            Box(root, "SceneryStep2", DayLightPalette.BrickShade, 0.42f, 0.58f, 0.58f, 0.588f);
            Box(root, "SceneryChoiceBoothEdgeL", DayLightPalette.Copper, 0.42f, 0.48f, 0.428f, HoleY0);
            Box(root, "SceneryChoiceBoothEdgeR", DayLightPalette.Copper, 0.572f, 0.48f, 0.58f, HoleY0);

            Box(root, "SceneryChoiceAlley", DayLightPalette.Lane, 0.54f, 0.34f, 0.88f, 0.48f);
            Box(root, "SceneryChoiceAlleyEdge", DayLightPalette.Copper, 0.54f, 0.472f, 0.88f, 0.48f);
            Box(root, "SceneryChoiceAlleyCurb", DayLightPalette.Copper, 0.54f, 0.34f, 0.88f, 0.348f);

            // Meeting stone. Short on purpose so it cannot reach the booth door hole.
            Box(root, "SceneryChoicePlaza", DayLightPalette.Lane, 0.42f, 0.34f, 0.58f, 0.50f);
            Box(root, "SceneryChoicePlazaRimT", DayLightPalette.CobbleGap, 0.42f, 0.490f, 0.58f, 0.50f);
            Box(root, "SceneryChoicePlazaRimB", DayLightPalette.CobbleGap, 0.42f, 0.34f, 0.58f, 0.350f);
            Box(root, "SceneryChoicePlazaRimL", DayLightPalette.CobbleGap, 0.42f, 0.34f, 0.429f, 0.50f);
            Box(root, "SceneryChoicePlazaRimR", DayLightPalette.CobbleGap, 0.571f, 0.34f, 0.58f, 0.50f);

            // Mat at the shop door feet. The door graphic above this line stays visible.
            Box(root, "SceneryChoiceShopMat", DayLightPalette.Wood, 0.108f, 0.444f, 0.232f, 0.50f);
            Box(root, "SceneryChoiceShopMatLip", DayLightPalette.Copper, 0.108f, 0.444f, 0.232f, 0.456f);
            Box(root, "SceneryChoiceShopCornerL", DayLightPalette.Copper, 0.108f, 0.484f, 0.124f, 0.50f);
            Box(root, "SceneryChoiceShopCornerR", DayLightPalette.Copper, 0.216f, 0.484f, 0.232f, 0.50f);

            Box(root, "SceneryChoiceBoothSill", DayLightPalette.BoothGlow, 0.436f, 0.602f, 0.564f, HoleY0);
            Box(root, "SceneryChoiceBoothCornerL", DayLightPalette.Copper, 0.42f, 0.598f, 0.436f, HoleY0);
            Box(root, "SceneryChoiceBoothCornerR", DayLightPalette.Copper, 0.564f, 0.598f, 0.58f, HoleY0);

            ChevronLeft(root, "SceneryChoiceShopMark0", 0.14f, 0.40f);
            ChevronLeft(root, "SceneryChoiceShopMark1", 0.24f, 0.40f);
            ChevronLeft(root, "SceneryChoiceShopMark2", 0.34f, 0.40f);
            ChevronUp(root, "SceneryChoiceBoothMark0", 0.50f, 0.518f);
            ChevronUp(root, "SceneryChoiceBoothMark1", 0.50f, 0.548f);
            ChevronUp(root, "SceneryChoiceBoothMark2", 0.50f, 0.578f);
            ChevronRight(root, "SceneryChoiceAlleyMark0", 0.66f, 0.385f);
            ChevronRight(root, "SceneryChoiceAlleyMark1", 0.75f, 0.385f);
            ChevronRight(root, "SceneryChoiceAlleyMark2", 0.84f, 0.385f);

            // Paw at the alley mouth. Dog sprite is drawn later and stays the hero.
            Box(root, "SceneryChoicePaw", DayLightPalette.SamoyedShade, 0.796f, 0.418f, 0.826f, 0.444f);
            Toe(root, "SceneryChoiceToe0", 0.786f, 0.446f);
            Toe(root, "SceneryChoiceToe1", 0.804f, 0.454f);
            Toe(root, "SceneryChoiceToe2", 0.822f, 0.446f);
            PaintCrate(root);
        }

        private static void ChevronLeft(Transform root, string name, float x, float y)
        {
            const float w = 0.022f;
            const float h = 0.036f;
            Box(root, name + "A", DayLightPalette.BoothGlow, x, y - h * 0.45f, x + w * 1.15f, y + h * 0.45f);
            Box(root, name + "B", DayLightPalette.BoothGlow, x + w, y + h * 0.05f, x + w * 2.5f, y + h * 0.95f);
            Box(root, name + "C", DayLightPalette.BoothGlow, x + w, y - h * 0.95f, x + w * 2.5f, y - h * 0.05f);
        }

        private static void ChevronUp(Transform root, string name, float x, float y)
        {
            const float w = 0.022f;
            const float h = 0.028f;
            Box(root, name + "A", DayLightPalette.BoothGlow, x - w * 0.5f, y, x + w * 0.5f, y + h);
            Box(root, name + "B", DayLightPalette.BoothGlow, x - w * 1.65f, y - h, x - w * 0.2f, y);
            Box(root, name + "C", DayLightPalette.BoothGlow, x + w * 0.2f, y - h, x + w * 1.65f, y);
        }

        private static void ChevronRight(Transform root, string name, float x, float y)
        {
            const float w = 0.022f;
            const float h = 0.036f;
            Box(root, name + "A", DayLightPalette.BoothGlow, x - w * 1.15f, y - h * 0.45f, x, y + h * 0.45f);
            Box(root, name + "B", DayLightPalette.BoothGlow, x - w * 2.5f, y + h * 0.05f, x - w, y + h * 0.95f);
            Box(root, name + "C", DayLightPalette.BoothGlow, x - w * 2.5f, y - h * 0.95f, x - w, y - h * 0.05f);
        }

        private static void Toe(Transform root, string name, float x, float y)
        {
            const float w = 0.014f;
            const float h = 0.018f;
            Box(root, name + "Rim", DayLightPalette.SamoyedRim, x, y, x + w, y + h);
            Box(root, name, DayLightPalette.Samoyed, x + 0.003f, y + 0.004f, x + w - 0.003f, y + h - 0.003f);
        }

        private static void Disc(Transform parent, string name, Color color, float cx, float cy, float radiusPx)
        {
            float rx = radiusPx / 1920f;
            float ry = radiusPx / 1080f;
            float[] span = { 0.42f, 0.72f, 0.92f, 1f, 0.92f, 0.72f, 0.42f };
            int rows = span.Length;
            for (int i = 0; i < rows; i++)
            {
                float y0 = cy - ry + (2f * ry) * i / rows;
                float y1 = cy - ry + (2f * ry) * (i + 1) / rows + 0.0006f;
                float rowRx = rx * span[i];
                Box(parent, name + i, color, cx - rowRx, y0, cx + rowRx, y1);
            }
        }

        private static void Box(Transform parent, string name, Color color, float x0, float y0, float x1, float y1)
        {
            ShellUi.Panel(parent, name, color, new Vector2(x0, y0), new Vector2(x1, y1));
        }
    }
}
