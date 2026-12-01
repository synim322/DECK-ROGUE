using UnityEngine;

namespace DeckRogue.Client
{
    /// <summary>
    /// Daylight twin of the club booth. Same hues, lifted for the hub and the dog walk.
    /// Flat color fields only.
    /// </summary>
    public static class DayLightPalette
    {
        public static readonly Color Sky = Hex("E4D5C0");
        public static readonly Color Paper = Hex("F7F4EA");
        public static readonly Color Ink = Hex("2C2622");
        public static readonly Color Concrete = Hex("C4B5A4");
        public static readonly Color Shadow = Hex("6E655C");
        public static readonly Color Copper = Hex("C46A3A");
        public static readonly Color Lane = Hex("F4EBDD");
        public static readonly Color LaneLine = Hex("A89888");
        public static readonly Color Dj = Hex("3D7EBE");
        public static readonly Color Dog = Hex("2C2622");
        public static readonly Color HazardDj = Hex("3D7EBE");
        public static readonly Color HazardDog = Hex("C46A3A");
        public static readonly Color Mint = Hex("2F8F78");
        public static readonly Color Plate = Hex("3E3A4A");

        public static readonly Color SkyTop = Hex("F6E7CF");
        public static readonly Color SkyLow = Hex("C5D3E4");
        public static readonly Color Sun = Hex("F6E27A");
        public static readonly Color SunCore = Hex("FFF6C8");
        public static readonly Color Cloud = Hex("FBF7EE");
        public static readonly Color Brick = Hex("C46A3A");
        public static readonly Color BrickShade = Hex("8C4630");
        public static readonly Color BrickLight = Hex("E39A6A");
        public static readonly Color Wood = Hex("8A5A3A");
        public static readonly Color WoodDark = Hex("5C3A28");
        public static readonly Color Glass = Hex("D5E6F2");
        public static readonly Color GlassShine = Hex("F7FBFF");
        public static readonly Color Leaf = Hex("3E8F6A");
        public static readonly Color LeafDark = Hex("2A6650");
        public static readonly Color Cobble = Hex("E7D9C6");
        public static readonly Color CobbleGap = Hex("B7A898");
        public static readonly Color Awning = Hex("C4473A");
        public static readonly Color AwningStripe = Hex("F7F4EA");
        public static readonly Color BoothGlow = Hex("7CF0FF");
        public static readonly Color AlleyDark = Hex("4A453F");
        public static readonly Color AlleyDeep = Hex("2C2622");
        public static readonly Color Coin = Hex("E2B15A");
        public static readonly Color Skin = Hex("E6B089");
        public static readonly Color Hair = Hex("2C2622");
        public static readonly Color Jacket = Hex("243044");
        public static readonly Color JacketTrim = Hex("C46A3A");
        public static readonly Color Shoe = Hex("F7F4EA");
        public static readonly Color Muzzle = Hex("F7F4EA");
        public static readonly Color Puddle = Hex("8FB4C9");

        // Samoyed coat. Dog stays ink-dark so nothing else recolors.
        public static readonly Color Samoyed = Hex("FFFBF5");
        public static readonly Color SamoyedBiscuit = Hex("E8CFA8");
        public static readonly Color SamoyedShade = Hex("CDB48A");
        public static readonly Color SamoyedRim = Hex("8A7058");
        public static readonly Color SamoyedInnerEar = Hex("F0B7A8");
        public static readonly Color SamoyedNose = Hex("1C1614");

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString("#" + hex, out Color color))
                return color;
            return Color.magenta;
        }
    }
}
