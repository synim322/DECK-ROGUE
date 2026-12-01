namespace DeckRogue.Core.Meta
{
    /// <summary>
    /// Coins for one finished alley walk. Level 1 pays 4. Each level adds 2, and the purse stops at 20.
    /// </summary>
    public static class WalkPayout
    {
        public static int Coins(int level)
        {
            if (level < 1)
                level = 1;
            if (level > 9)
                return 20;
            return 4 + (level - 1) * 2;
        }
    }
}
