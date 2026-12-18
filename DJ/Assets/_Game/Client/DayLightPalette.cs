using UnityEngine;

namespace DeckRogue.Client
{
    /// <summary>
    /// Afternoon hub and the dog walk. World colors follow the daylight frames.
    /// Plate, Paper, and BoothGlow are the dark-well chrome on top of that world.
    /// Field names stay. Sky and Sun are the afternoon sky and the warm lamp.
    /// </summary>
    public static class DayLightPalette
    {
        // Afternoon sky. Not the club void, and not a cream paper wash.
        public static readonly Color Sky = Hex("8CDBFC");
        // White ink on dark wells.
        public static readonly Color Paper = Hex("F6F1E6");
        // Dark structure and the text on a cyan button.
        public static readonly Color Ink = Hex("1C1428");
        // Peach facade, the walk building and the booth mass.
        public static readonly Color Concrete = Hex("E8A878");
        public static readonly Color Shadow = Hex("8A6A60");
        // Warm trim. Coins use Coin, not this.
        public static readonly Color Copper = Hex("E08A58");
        // Tan pavement.
        public static readonly Color Lane = Hex("E4C0A8");
        public static readonly Color LaneLine = Hex("C9A090");
        // Navy jacket. The walker is not a black silhouette.
        public static readonly Color Dj = Hex("2C3C78");
        // Tan dog body. The coat fields below do the drawing.
        public static readonly Color Dog = Hex("E8A86A");
        public static readonly Color HazardDj = Hex("3AE4EE");
        public static readonly Color HazardDog = Hex("E8A86A");
        public static readonly Color Mint = Hex("5ED3A8");
        // Dark purple well.
        public static readonly Color Plate = Hex("2C2044");

        public static readonly Color SkyTop = Hex("7ED0F8");
        public static readonly Color SkyLow = Hex("C5ECFD");
        // Warm lamp and the afternoon sun.
        public static readonly Color Sun = Hex("FCB56E");
        public static readonly Color SunCore = Hex("FFE6B4");
        public static readonly Color Cloud = Hex("F5FBFF");
        public static readonly Color Brick = Hex("E08058");
        public static readonly Color BrickShade = Hex("C45A48");
        public static readonly Color BrickLight = Hex("F0B070");
        public static readonly Color Wood = Hex("C4845A");
        public static readonly Color WoodDark = Hex("7A4E32");
        public static readonly Color Glass = Hex("C5E8F8");
        public static readonly Color GlassShine = Hex("F7FBFF");
        public static readonly Color Leaf = Hex("8FBF5A");
        public static readonly Color LeafDark = Hex("6E8A72");
        public static readonly Color Cobble = Hex("E7C6B0");
        public static readonly Color CobbleGap = Hex("C9A090");
        // Striped awning. Red band and cream band.
        public static readonly Color Awning = Hex("E86A78");
        public static readonly Color AwningStripe = Hex("F8E6C4");
        // Cyan primary. Shop buy, arrows, progress, door rim.
        public static readonly Color BoothGlow = Hex("3AE4EE");
        public static readonly Color AlleyDark = Hex("6A4038");
        public static readonly Color AlleyDeep = Hex("3E2824");
        // Yellow coin.
        public static readonly Color Coin = Hex("F5C04A");
        public static readonly Color Skin = Hex("F2C0A4");
        // Cyan hair.
        public static readonly Color Hair = Hex("3EC8E4");
        public static readonly Color Jacket = Hex("2C3C78");
        // Light shirt under the navy jacket.
        public static readonly Color JacketTrim = Hex("F3E2CC");
        public static readonly Color Shoe = Hex("F7F4EA");
        public static readonly Color Muzzle = Hex("F2C48A");
        public static readonly Color Puddle = Hex("A9D8E4");

        // Tan coat from the walk frame. Same draw calls. Not a white samoyed.
        public static readonly Color Samoyed = Hex("F2C48A");
        public static readonly Color SamoyedBiscuit = Hex("E8A86A");
        public static readonly Color SamoyedShade = Hex("C4844A");
        public static readonly Color SamoyedRim = Hex("8A5A32");
        public static readonly Color SamoyedInnerEar = Hex("F0B0A0");
        public static readonly Color SamoyedNose = Hex("2C221C");

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString("#" + hex, out Color color))
                return color;
            return Color.magenta;
        }
    }
}
