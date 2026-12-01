namespace DeckRogue.Core.Scoring
{
    /// <summary>
    /// Ordinary-floor headcount. Five rungs, and a step moves exactly one.
    /// Current playtest table: 1, 3, 6, 15, 21. Rung is 0..4.
    /// </summary>
    public static class CrowdArcDensity
    {
        public static readonly int[] HeadsByRung = { 1, 3, 6, 15, 21 };

        public const int RungCount = 5;

        public static int HeadsForRung(int rung)
        {
            return HeadsByRung[ClampRung(rung)];
        }

        /// <summary>
        /// Positive motion climbs one rung, negative drops one, zero holds.
        /// The rung is clamped to 0..4 before and after the step, so the floor never jumps.
        /// </summary>
        public static int Step(int rung, int motion)
        {
            int current = ClampRung(rung);
            if (motion > 0)
                return ClampRung(current + 1);
            if (motion < 0)
                return ClampRung(current - 1);
            return current;
        }

        private static int ClampRung(int rung)
        {
            if (rung < 0)
                return 0;
            if (rung >= RungCount)
                return RungCount - 1;
            return rung;
        }
    }
}
