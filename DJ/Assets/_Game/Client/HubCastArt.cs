using UnityEngine;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>
    /// Afternoon hub hero and the waiting dog, flat panels only.
    /// Cyan hair, navy jacket, white shoes. The dog coat is tan.
    /// The street walker repositions the DJ root by rewriting its anchors.
    /// </summary>
    public static class HubCastArt
    {
        public static RectTransform BuildPlayer(Transform parent)
        {
            Image root = ShellUi.Panel(
                parent,
                "Dj",
                new Color(0f, 0f, 0f, 0f),
                new Vector2(0.478f, 0.42f),
                new Vector2(0.522f, 0.54f),
                false);
            Transform dj = root.transform;

            Part(dj, "PantL", DayLightPalette.Ink, 0.28f, 0.10f, 0.42f, 0.40f);
            Part(dj, "PantR", DayLightPalette.Ink, 0.58f, 0.10f, 0.72f, 0.40f);

            Part(dj, "Hem", DayLightPalette.Jacket, 0.24f, 0.34f, 0.76f, 0.54f);
            Part(dj, "Chest", DayLightPalette.Jacket, 0.20f, 0.48f, 0.80f, 0.68f);
            Part(dj, "Shoulder", DayLightPalette.Jacket, 0.14f, 0.58f, 0.84f, 0.74f);
            Part(dj, "Stripe", DayLightPalette.JacketTrim, 0.46f, 0.38f, 0.54f, 0.66f);
            Part(dj, "CollarL", DayLightPalette.JacketTrim, 0.24f, 0.60f, 0.46f, 0.72f);
            Part(dj, "CollarR", DayLightPalette.JacketTrim, 0.54f, 0.60f, 0.76f, 0.72f);

            Part(dj, "ArmDown", DayLightPalette.Jacket, 0.04f, 0.30f, 0.24f, 0.66f);
            Part(dj, "CuffDown", DayLightPalette.JacketTrim, 0.04f, 0.30f, 0.24f, 0.40f);
            Part(dj, "HandDown", DayLightPalette.Skin, 0.06f, 0.18f, 0.22f, 0.32f);
            Part(dj, "ThumbDown", DayLightPalette.Skin, 0.16f, 0.22f, 0.28f, 0.32f);

            Part(dj, "WeltL", DayLightPalette.Ink, 0.17f, 0.00f, 0.46f, 0.12f);
            Part(dj, "WeltR", DayLightPalette.Ink, 0.54f, 0.00f, 0.83f, 0.12f);
            Part(dj, "ShoeL", DayLightPalette.Shoe, 0.21f, 0.045f, 0.43f, 0.12f);
            Part(dj, "ShoeR", DayLightPalette.Shoe, 0.57f, 0.045f, 0.79f, 0.12f);
            Part(dj, "SoleL", DayLightPalette.Copper, 0.17f, 0.00f, 0.46f, 0.045f);
            Part(dj, "SoleR", DayLightPalette.Copper, 0.54f, 0.00f, 0.83f, 0.045f);

            Part(dj, "Neck", DayLightPalette.Skin, 0.42f, 0.66f, 0.58f, 0.78f);
            Part(dj, "HairBack", DayLightPalette.Hair, 0.26f, 0.76f, 0.74f, 0.97f);
            Part(dj, "Face", DayLightPalette.Skin, 0.34f, 0.70f, 0.66f, 0.89f);
            Part(dj, "EyeL", DayLightPalette.Ink, 0.40f, 0.77f, 0.46f, 0.83f);
            Part(dj, "EyeR", DayLightPalette.Ink, 0.54f, 0.77f, 0.60f, 0.83f);
            Part(dj, "Smile", DayLightPalette.Ink, 0.44f, 0.725f, 0.56f, 0.750f);
            Part(dj, "LockL", DayLightPalette.Hair, 0.00f, 0.74f, 0.22f, 0.96f);
            Part(dj, "LockR", DayLightPalette.Hair, 0.66f, 0.76f, 0.82f, 0.94f);
            Part(dj, "BangL", DayLightPalette.Hair, 0.30f, 0.84f, 0.46f, 0.94f);
            Part(dj, "BangR", DayLightPalette.Hair, 0.54f, 0.86f, 0.70f, 0.94f);
            Part(dj, "Band", DayLightPalette.Ink, 0.24f, 0.90f, 0.76f, 0.965f);
            Part(dj, "BandLite", DayLightPalette.BoothGlow, 0.30f, 0.915f, 0.70f, 0.950f);
            Part(dj, "StemL", DayLightPalette.Ink, 0.16f, 0.84f, 0.28f, 0.94f);
            Part(dj, "StemR", DayLightPalette.Ink, 0.68f, 0.84f, 0.78f, 0.95f);
            Part(dj, "CupL", DayLightPalette.Ink, 0.08f, 0.70f, 0.30f, 0.88f);
            Part(dj, "CanL", DayLightPalette.BoothGlow, 0.13f, 0.75f, 0.25f, 0.84f);
            Part(dj, "CupR", DayLightPalette.Ink, 0.62f, 0.70f, 0.80f, 0.88f);
            Part(dj, "CanR", DayLightPalette.BoothGlow, 0.66f, 0.75f, 0.76f, 0.84f);
            Part(dj, "Tuft", DayLightPalette.Hair, 0.44f, 0.93f, 0.62f, 1.00f);

            Part(dj, "ArmUp", DayLightPalette.Jacket, 0.74f, 0.56f, 0.92f, 0.70f);
            Part(dj, "ForeUp", DayLightPalette.Jacket, 0.84f, 0.66f, 1.00f, 0.92f);
            Part(dj, "CuffUp", DayLightPalette.JacketTrim, 0.84f, 0.70f, 1.00f, 0.80f);
            Part(dj, "Wrist", DayLightPalette.Mint, 0.82f, 0.78f, 1.00f, 0.90f);
            Part(dj, "HandUp", DayLightPalette.Skin, 0.86f, 0.88f, 1.00f, 1.00f);
            Part(dj, "ThumbUp", DayLightPalette.Skin, 0.80f, 0.90f, 0.92f, 0.98f);

            return root.rectTransform;
        }

        public static void BuildWaitingDog(Transform parent)
        {
            Image root = ShellUi.Panel(
                parent,
                "Dog",
                new Color(0f, 0f, 0f, 0f),
                new Vector2(0.80f, 0.40f),
                new Vector2(0.97f, 0.66f),
                false);
            Transform dog = root.transform;

            // 32 by 28 cells. One ground line, level back, closed plume.
            Part(dog, "s0", DayLightPalette.SamoyedRim, 22f / 32f, 24f / 28f, 26f / 32f, 25f / 28f);
            Part(dog, "s1", DayLightPalette.SamoyedRim, 21f / 32f, 23f / 28f, 22f / 32f, 24f / 28f);
            Part(dog, "s2", DayLightPalette.SamoyedRim, 26f / 32f, 23f / 28f, 28f / 32f, 24f / 28f);
            Part(dog, "s3", DayLightPalette.SamoyedRim, 8f / 32f, 22f / 28f, 10f / 32f, 23f / 28f);
            Part(dog, "s4", DayLightPalette.SamoyedRim, 20f / 32f, 22f / 28f, 21f / 32f, 23f / 28f);
            Part(dog, "s5", DayLightPalette.SamoyedRim, 22f / 32f, 22f / 28f, 26f / 32f, 23f / 28f);
            Part(dog, "s6", DayLightPalette.SamoyedRim, 28f / 32f, 17f / 28f, 29f / 32f, 23f / 28f);
            Part(dog, "s7", DayLightPalette.SamoyedRim, 7f / 32f, 21f / 28f, 8f / 32f, 22f / 28f);
            Part(dog, "s8", DayLightPalette.SamoyedRim, 10f / 32f, 19f / 28f, 11f / 32f, 22f / 28f);
            Part(dog, "s9", DayLightPalette.SamoyedRim, 19f / 32f, 18f / 28f, 20f / 32f, 22f / 28f);
            Part(dog, "s10", DayLightPalette.SamoyedRim, 21f / 32f, 18f / 28f, 22f / 32f, 22f / 28f);
            Part(dog, "s11", DayLightPalette.SamoyedRim, 26f / 32f, 21f / 28f, 27f / 32f, 22f / 28f);
            Part(dog, "s12", DayLightPalette.SamoyedRim, 6f / 32f, 19f / 28f, 7f / 32f, 21f / 28f);
            Part(dog, "s13", DayLightPalette.SamoyedRim, 27f / 32f, 19f / 28f, 28f / 32f, 21f / 28f);
            Part(dog, "s14", DayLightPalette.SamoyedRim, 5f / 32f, 17f / 28f, 6f / 32f, 19f / 28f);
            Part(dog, "s15", DayLightPalette.SamoyedRim, 11f / 32f, 18f / 28f, 12f / 32f, 19f / 28f);
            Part(dog, "s16", DayLightPalette.SamoyedRim, 26f / 32f, 18f / 28f, 27f / 32f, 19f / 28f);
            Part(dog, "s17", DayLightPalette.SamoyedRim, 12f / 32f, 17f / 28f, 13f / 32f, 18f / 28f);
            Part(dog, "s18", DayLightPalette.SamoyedRim, 20f / 32f, 17f / 28f, 21f / 32f, 18f / 28f);
            Part(dog, "s19", DayLightPalette.SamoyedRim, 22f / 32f, 17f / 28f, 23f / 32f, 18f / 28f);
            Part(dog, "s20", DayLightPalette.SamoyedRim, 25f / 32f, 17f / 28f, 26f / 32f, 18f / 28f);
            Part(dog, "s21", DayLightPalette.SamoyedRim, 4f / 32f, 15f / 28f, 5f / 32f, 17f / 28f);
            Part(dog, "s22", DayLightPalette.SamoyedRim, 13f / 32f, 16f / 28f, 14f / 32f, 17f / 28f);
            Part(dog, "s23", DayLightPalette.SamoyedRim, 18f / 32f, 16f / 28f, 20f / 32f, 17f / 28f);
            Part(dog, "s24", DayLightPalette.SamoyedRim, 23f / 32f, 16f / 28f, 25f / 32f, 17f / 28f);
            Part(dog, "s25", DayLightPalette.SamoyedRim, 27f / 32f, 16f / 28f, 28f / 32f, 17f / 28f);
            Part(dog, "s26", DayLightPalette.SamoyedRim, 14f / 32f, 15f / 28f, 18f / 32f, 16f / 28f);
            Part(dog, "s27", DayLightPalette.SamoyedRim, 25f / 32f, 15f / 28f, 27f / 32f, 16f / 28f);
            Part(dog, "s28", DayLightPalette.SamoyedRim, 1f / 32f, 14f / 28f, 4f / 32f, 15f / 28f);
            Part(dog, "s29", DayLightPalette.SamoyedRim, 24f / 32f, 11f / 28f, 25f / 32f, 15f / 28f);
            Part(dog, "s30", DayLightPalette.SamoyedRim, 1f / 32f, 10f / 28f, 2f / 32f, 14f / 28f);
            Part(dog, "s31", DayLightPalette.SamoyedRim, 2f / 32f, 10f / 28f, 5f / 32f, 11f / 28f);
            Part(dog, "s32", DayLightPalette.SamoyedRim, 23f / 32f, 5f / 28f, 24f / 32f, 11f / 28f);
            Part(dog, "s33", DayLightPalette.SamoyedRim, 5f / 32f, 7f / 28f, 6f / 32f, 10f / 28f);
            Part(dog, "s34", DayLightPalette.SamoyedRim, 9f / 32f, 9f / 28f, 11f / 32f, 10f / 28f);
            Part(dog, "s35", DayLightPalette.SamoyedRim, 6f / 32f, 7f / 28f, 7f / 32f, 8f / 28f);
            Part(dog, "s36", DayLightPalette.SamoyedRim, 14f / 32f, 7f / 28f, 16f / 32f, 8f / 28f);
            Part(dog, "s37", DayLightPalette.SamoyedRim, 7f / 32f, 3f / 28f, 8f / 32f, 7f / 28f);
            Part(dog, "s38", DayLightPalette.SamoyedRim, 12f / 32f, 6f / 28f, 14f / 32f, 7f / 28f);
            Part(dog, "s39", DayLightPalette.SamoyedRim, 16f / 32f, 3f / 28f, 17f / 32f, 7f / 28f);
            Part(dog, "s40", DayLightPalette.SamoyedRim, 11f / 32f, 3f / 28f, 12f / 32f, 6f / 28f);
            Part(dog, "s41", DayLightPalette.SamoyedRim, 21f / 32f, 5f / 28f, 23f / 32f, 6f / 28f);
            Part(dog, "s42", DayLightPalette.SamoyedRim, 20f / 32f, 3f / 28f, 21f / 32f, 5f / 28f);
            Part(dog, "s43", DayLightPalette.SamoyedRim, 6f / 32f, 0f / 28f, 7f / 32f, 3f / 28f);
            Part(dog, "s44", DayLightPalette.SamoyedRim, 12f / 32f, 0f / 28f, 13f / 32f, 3f / 28f);
            Part(dog, "s45", DayLightPalette.SamoyedRim, 15f / 32f, 0f / 28f, 16f / 32f, 3f / 28f);
            Part(dog, "s46", DayLightPalette.SamoyedRim, 21f / 32f, 0f / 28f, 22f / 32f, 3f / 28f);
            Part(dog, "s47", DayLightPalette.SamoyedRim, 7f / 32f, 0f / 28f, 12f / 32f, 1f / 28f);
            Part(dog, "s48", DayLightPalette.SamoyedRim, 16f / 32f, 0f / 28f, 21f / 32f, 1f / 28f);
            Part(dog, "s49", DayLightPalette.Samoyed, 22f / 32f, 23f / 28f, 26f / 32f, 24f / 28f);
            Part(dog, "s50", DayLightPalette.Samoyed, 21f / 32f, 22f / 28f, 22f / 32f, 23f / 28f);
            Part(dog, "s51", DayLightPalette.Samoyed, 26f / 32f, 22f / 28f, 28f / 32f, 23f / 28f);
            Part(dog, "s52", DayLightPalette.Samoyed, 8f / 32f, 21f / 28f, 10f / 32f, 22f / 28f);
            Part(dog, "s53", DayLightPalette.Samoyed, 20f / 32f, 18f / 28f, 21f / 32f, 22f / 28f);
            Part(dog, "s54", DayLightPalette.Samoyed, 27f / 32f, 21f / 28f, 28f / 32f, 22f / 28f);
            Part(dog, "s55", DayLightPalette.Samoyed, 9f / 32f, 11f / 28f, 10f / 32f, 21f / 28f);
            Part(dog, "s56", DayLightPalette.Samoyed, 6f / 32f, 15f / 28f, 7f / 32f, 19f / 28f);
            Part(dog, "s57", DayLightPalette.Samoyed, 10f / 32f, 11f / 28f, 11f / 32f, 19f / 28f);
            Part(dog, "s58", DayLightPalette.Samoyed, 27f / 32f, 17f / 28f, 28f / 32f, 19f / 28f);
            Part(dog, "s59", DayLightPalette.Samoyed, 7f / 32f, 15f / 28f, 9f / 32f, 18f / 28f);
            Part(dog, "s60", DayLightPalette.Samoyed, 11f / 32f, 11f / 28f, 12f / 32f, 18f / 28f);
            Part(dog, "s61", DayLightPalette.Samoyed, 21f / 32f, 6f / 28f, 22f / 32f, 18f / 28f);
            Part(dog, "s62", DayLightPalette.Samoyed, 26f / 32f, 16f / 28f, 27f / 32f, 18f / 28f);
            Part(dog, "s63", DayLightPalette.Samoyed, 5f / 32f, 10f / 28f, 6f / 32f, 17f / 28f);
            Part(dog, "s64", DayLightPalette.Samoyed, 12f / 32f, 11f / 28f, 13f / 32f, 17f / 28f);
            Part(dog, "s65", DayLightPalette.Samoyed, 20f / 32f, 5f / 28f, 21f / 32f, 17f / 28f);
            Part(dog, "s66", DayLightPalette.Samoyed, 22f / 32f, 6f / 28f, 23f / 32f, 17f / 28f);
            Part(dog, "s67", DayLightPalette.Samoyed, 25f / 32f, 16f / 28f, 26f / 32f, 17f / 28f);
            Part(dog, "s68", DayLightPalette.Samoyed, 13f / 32f, 9f / 28f, 14f / 32f, 16f / 28f);
            Part(dog, "s69", DayLightPalette.Samoyed, 18f / 32f, 9f / 28f, 20f / 32f, 16f / 28f);
            Part(dog, "s70", DayLightPalette.Samoyed, 23f / 32f, 15f / 28f, 25f / 32f, 16f / 28f);
            Part(dog, "s71", DayLightPalette.Samoyed, 4f / 32f, 13f / 28f, 5f / 32f, 15f / 28f);
            Part(dog, "s72", DayLightPalette.Samoyed, 14f / 32f, 9f / 28f, 18f / 32f, 15f / 28f);
            Part(dog, "s73", DayLightPalette.Samoyed, 23f / 32f, 11f / 28f, 24f / 32f, 15f / 28f);
            Part(dog, "s74", DayLightPalette.Samoyed, 3f / 32f, 12f / 28f, 4f / 32f, 14f / 28f);
            Part(dog, "s75", DayLightPalette.Samoyed, 6f / 32f, 11f / 28f, 9f / 32f, 14f / 28f);
            Part(dog, "s76", DayLightPalette.Samoyed, 4f / 32f, 11f / 28f, 5f / 32f, 12f / 28f);
            Part(dog, "s77", DayLightPalette.Samoyed, 6f / 32f, 8f / 28f, 9f / 32f, 10f / 28f);
            Part(dog, "s78", DayLightPalette.Samoyed, 11f / 32f, 9f / 28f, 13f / 32f, 10f / 28f);
            Part(dog, "s79", DayLightPalette.Samoyed, 19f / 32f, 1f / 28f, 20f / 32f, 9f / 28f);
            Part(dog, "s80", DayLightPalette.Samoyed, 7f / 32f, 7f / 28f, 9f / 32f, 8f / 28f);
            Part(dog, "s81", DayLightPalette.Samoyed, 8f / 32f, 6f / 28f, 12f / 32f, 7f / 28f);
            Part(dog, "s82", DayLightPalette.Samoyed, 17f / 32f, 1f / 28f, 19f / 32f, 7f / 28f);
            Part(dog, "s83", DayLightPalette.Samoyed, 8f / 32f, 1f / 28f, 11f / 32f, 6f / 28f);
            Part(dog, "s84", DayLightPalette.Samoyed, 7f / 32f, 1f / 28f, 8f / 32f, 3f / 28f);
            Part(dog, "s85", DayLightPalette.Samoyed, 11f / 32f, 1f / 28f, 12f / 32f, 3f / 28f);
            Part(dog, "s86", DayLightPalette.Samoyed, 16f / 32f, 1f / 28f, 17f / 32f, 3f / 28f);
            Part(dog, "s87", DayLightPalette.Samoyed, 20f / 32f, 1f / 28f, 21f / 32f, 3f / 28f);
            Part(dog, "s88", DayLightPalette.SamoyedBiscuit, 11f / 32f, 8f / 28f, 19f / 32f, 9f / 28f);
            Part(dog, "s89", DayLightPalette.SamoyedBiscuit, 11f / 32f, 7f / 28f, 14f / 32f, 8f / 28f);
            Part(dog, "s90", DayLightPalette.SamoyedBiscuit, 16f / 32f, 7f / 28f, 19f / 32f, 8f / 28f);
            Part(dog, "s91", DayLightPalette.SamoyedInnerEar, 7f / 32f, 18f / 28f, 9f / 32f, 21f / 28f);
            Part(dog, "s92", DayLightPalette.SamoyedNose, 2f / 32f, 11f / 28f, 3f / 32f, 14f / 28f);
            Part(dog, "s93", DayLightPalette.Ink, 6f / 32f, 14f / 28f, 8f / 32f, 15f / 28f);
            Part(dog, "s94", DayLightPalette.Ink, 4f / 32f, 12f / 28f, 5f / 32f, 13f / 28f);
            Part(dog, "s95", DayLightPalette.Ink, 3f / 32f, 11f / 28f, 4f / 32f, 12f / 28f);
            Part(dog, "s96", DayLightPalette.Paper, 8f / 32f, 14f / 28f, 9f / 32f, 15f / 28f);
            Part(dog, "s97", DayLightPalette.Copper, 6f / 32f, 10f / 28f, 13f / 32f, 11f / 28f);
            Part(dog, "s98", DayLightPalette.Paper, 9f / 32f, 7f / 28f, 11f / 32f, 9f / 28f);
        }

        private static void Part(Transform parent, string name, Color color, float x0, float y0, float x1, float y1)
        {
            ShellUi.Panel(parent, name, color, new Vector2(x0, y0), new Vector2(x1, y1), false);
        }
    }
}
