using UnityEngine;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>
    /// Afternoon gear shop behind the deck cards.
    /// Green wall, a daylight window, a lamp, and a vendor in the header gap.
    /// The cards stay on top.
    /// </summary>
    public static class HubShopDressing
    {
        public static void Paint(Transform root)
        {
            if (root == null)
                return;

            // Sage wall. Cards cover the middle; the green shows in the gaps.
            Image wall = Panel(root, "ShopWall", DayLightPalette.LeafDark, 0f, 0f, 1f, 1f);
            wall.transform.SetAsFirstSibling();

            BrickJamb(root);
            Dado(root);
            PegRail(root);
            Shelf(root, "ShopShelfHigh", 0.86f, 0.90f);
            Shelf(root, "ShopShelfLow", 0.62f, 0.66f);
            Window(root);
            Plant(root);
            CoinDish(root);
            Poster(root, "ShopPosterLeft", 0.132f, 0.046f, 0.208f, 0.152f);
            Poster(root, "ShopPosterRight", 0.848f, 0.108f, 0.962f, 0.188f);
            WoodSign(root);
            Vendor(root);
            HangingLamp(root);
        }

        private static void BrickJamb(Transform root)
        {
            const float bottom = 0.20f;
            const float top = 0.86f;
            const float course = 0.05f;
            int index = 0;
            for (float y = bottom; y < top; y += course)
            {
                float y1 = y + course - 0.008f;
                if (y1 > top)
                    y1 = top;
                if (y1 <= y)
                    break;

                bool warm = (index % 2) == 0;
                Panel(
                    root,
                    "ShopBrick" + index,
                    warm ? DayLightPalette.Wood : DayLightPalette.WoodDark,
                    warm ? 0.974f : 0.980f,
                    y,
                    0.998f,
                    y1);
                index++;
            }
        }

        private static void Dado(Transform root)
        {
            Panel(root, "ShopDado", DayLightPalette.Wood, 0f, 0.164f, 1f, 0.190f);
            Panel(root, "ShopDadoShade", DayLightPalette.WoodDark, 0f, 0.190f, 1f, 0.198f);
        }

        private static void PegRail(Transform root)
        {
            Panel(root, "ShopPegRail", DayLightPalette.Wood, 0.005f, 0.20f, 0.022f, 0.86f);
            Panel(root, "ShopPegRailEdge", DayLightPalette.WoodDark, 0.020f, 0.20f, 0.030f, 0.86f);
            Hook(root, "ShopHook0", 0.28f);
            Hook(root, "ShopHook1", 0.50f);
            Hook(root, "ShopHook2", 0.74f);
        }

        private static void Hook(Transform root, string name, float y)
        {
            Panel(root, name + "Plate", DayLightPalette.Plate, 0.007f, y - 0.004f, 0.020f, y + 0.016f);
            Panel(root, name + "Arm", DayLightPalette.Copper, 0.008f, y, 0.028f, y + 0.010f);
            Panel(root, name + "Drop", DayLightPalette.Copper, 0.020f, y - 0.016f, 0.028f, y + 0.004f);
        }

        private static void Shelf(Transform root, string name, float y0, float y1)
        {
            Image shelf = Panel(root, name, DayLightPalette.Wood, 0f, y0, 1f, y1);
            Panel(shelf.transform, name + "Edge", DayLightPalette.WoodDark, 0f, 0.50f, 1f, 0.72f);
        }

        private static void Window(Transform root)
        {
            // Bottom-left pocket, left of the street button. Daylight, not a night pane.
            Image window = Panel(root, "ShopWindow", DayLightPalette.Wood, 0.008f, 0.012f, 0.20f, 0.175f);

            Image pane = Panel(window.transform, "ShopWindowPane", DayLightPalette.Sky, 0.06f, 0.05f, 0.94f, 0.90f);
            Panel(pane.transform, "ShopWindowSky", DayLightPalette.SkyTop, 0f, 0.35f, 1f, 1f);
            Panel(pane.transform, "ShopFarBrick", DayLightPalette.Brick, 0.52f, 0.18f, 0.94f, 0.48f);
            Panel(pane.transform, "ShopFarLeaf", DayLightPalette.Leaf, 0.06f, 0.28f, 0.42f, 0.62f);

            Panel(window.transform, "ShopMullionV", DayLightPalette.WoodDark, 0.47f, 0.05f, 0.53f, 0.90f);
            Panel(window.transform, "ShopMullionH", DayLightPalette.WoodDark, 0.06f, 0.46f, 0.94f, 0.54f);

            Panel(window.transform, "ShopShine0", DayLightPalette.GlassShine, 0.08f, 0.12f, 0.20f, 0.28f);
            Panel(window.transform, "ShopShine1", DayLightPalette.GlassShine, 0.22f, 0.30f, 0.34f, 0.46f);
            Panel(window.transform, "ShopShine2", DayLightPalette.GlassShine, 0.36f, 0.48f, 0.48f, 0.64f);
            Panel(window.transform, "ShopShine3", DayLightPalette.GlassShine, 0.50f, 0.66f, 0.64f, 0.82f);
            Panel(window.transform, "ShopShine4", DayLightPalette.GlassShine, 0.66f, 0.82f, 0.78f, 0.90f);

            Panel(window.transform, "ShopSun", DayLightPalette.Sun, 0.72f, 0.62f, 0.88f, 0.88f);
            Panel(window.transform, "ShopGlow", DayLightPalette.SunCore, 0.76f, 0.70f, 0.84f, 0.82f);

            const int stripes = 10;
            for (int i = 0; i < stripes; i++)
            {
                float x0 = i / (float)stripes;
                float x1 = (i + 1) / (float)stripes;
                Color color = (i % 2) == 0 ? DayLightPalette.Awning : DayLightPalette.AwningStripe;
                Panel(window.transform, "ShopAwning" + i, color, x0, 0.90f, x1, 1f);
            }
        }

        private static void WoodSign(Transform root)
        {
            // Counter rail in the gap above the cards. The locale title stays on the chip.
            Panel(root, "ShopWoodSign", DayLightPalette.Wood, 0.36f, 0.888f, 0.70f, 0.932f);
            Panel(root, "ShopWoodSignEdge", DayLightPalette.WoodDark, 0.36f, 0.888f, 0.70f, 0.900f);
        }

        private static void Vendor(Transform root)
        {
            // Beanie and apron in the open header gap. Cards do not reach this band.
            Panel(root, "ShopVendorApron", DayLightPalette.Wood, 0.44f, 0.900f, 0.58f, 0.955f);
            Panel(root, "ShopVendorShirt", DayLightPalette.JacketTrim, 0.455f, 0.940f, 0.565f, 0.972f);
            Panel(root, "ShopVendorFace", DayLightPalette.Skin, 0.468f, 0.958f, 0.552f, 0.986f);
            Panel(root, "ShopVendorBeanie", DayLightPalette.Ink, 0.462f, 0.978f, 0.558f, 1.000f);
            Panel(root, "ShopVendorBeard", DayLightPalette.Ink, 0.478f, 0.952f, 0.542f, 0.966f);
        }

        private static void HangingLamp(Transform root)
        {
            Panel(root, "ShopLampCord", DayLightPalette.Ink, 0.496f, 0.972f, 0.504f, 1.000f);
            Panel(root, "ShopLamp", DayLightPalette.Sun, 0.474f, 0.952f, 0.526f, 0.978f);
            Panel(root, "ShopLampCore", DayLightPalette.SunCore, 0.488f, 0.960f, 0.512f, 0.972f);
        }

        private static void Plant(Transform root)
        {
            Image plant = Panel(
                root,
                "ShopPlant",
                new Color(0f, 0f, 0f, 0f),
                0.012f,
                0.018f,
                0.07f,
                0.07f);
            Panel(plant.transform, "ShopPlantShadow", DayLightPalette.Shadow, 0.12f, 0.00f, 0.88f, 0.10f);
            Panel(plant.transform, "ShopPot", DayLightPalette.Wood, 0.18f, 0.04f, 0.82f, 0.34f);
            Panel(plant.transform, "ShopPotRim", DayLightPalette.WoodDark, 0.08f, 0.28f, 0.92f, 0.42f);
            Panel(plant.transform, "ShopStem", DayLightPalette.WoodDark, 0.44f, 0.36f, 0.56f, 0.62f);
            Panel(plant.transform, "ShopLeafBack", DayLightPalette.LeafDark, 0.04f, 0.48f, 0.50f, 0.78f);
            Panel(plant.transform, "ShopLeafSide", DayLightPalette.Leaf, 0.42f, 0.52f, 0.98f, 0.82f);
            Panel(plant.transform, "ShopLeafTop", DayLightPalette.Leaf, 0.22f, 0.68f, 0.80f, 0.96f);
            Panel(plant.transform, "ShopLeafTip", DayLightPalette.LeafDark, 0.32f, 0.82f, 0.68f, 1.00f);
        }

        private static void CoinDish(Transform root)
        {
            Image dish = Panel(root, "ShopCoinDish", DayLightPalette.WoodDark, 0.84f, 0.02f, 0.96f, 0.10f);
            Panel(dish.transform, "ShopCoinHollow", DayLightPalette.Shadow, 0.08f, 0.18f, 0.92f, 0.82f);
            Panel(dish.transform, "ShopCoin", DayLightPalette.Coin, 0.40f, 0.22f, 0.60f, 0.78f);
        }

        private static void Poster(Transform root, string name, float x0, float y0, float x1, float y1)
        {
            Image frame = Panel(root, name, DayLightPalette.Ink, x0, y0, x1, y1);
            Panel(frame.transform, name + "Paper", DayLightPalette.Paper, 0.12f, 0.10f, 0.88f, 0.90f);
            Panel(frame.transform, name + "Ink", DayLightPalette.Ink, 0.24f, 0.56f, 0.76f, 0.70f);
            Panel(frame.transform, name + "Rule", DayLightPalette.Ink, 0.24f, 0.38f, 0.62f, 0.46f);
        }

        private static Image Panel(Transform parent, string name, Color color, float x0, float y0, float x1, float y1)
        {
            return ShellUi.Panel(parent, name, color, new Vector2(x0, y0), new Vector2(x1, y1), false);
        }
    }
}
