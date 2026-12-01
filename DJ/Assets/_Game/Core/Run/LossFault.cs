using DeckRogue.Core;

namespace DeckRogue.Core.Run
{
    /// <summary>
    /// Names the one audible fault a loss already earned. Four sentences.
    /// This type does not decide who wins and does not remove a boss pass list.
    /// ReasonSignalSurge is the unbuilt floor.
    /// </summary>
    public static class LossFault
    {
        public enum Kind { None = 0, MissedTaste = 1, DoubleBass = 2, Silence = 3, FloorUnbuilt = 4 }

        public static Kind Of(string reasonId)
        {
            if (reasonId == Act1RunDirector.ReasonRoomUnanswered
                || reasonId == Act1RunDirector.ReasonCathedralEcho
                || reasonId == Act1RunDirector.ReasonFestivalSurge)
                return Kind.MissedTaste;

            if (reasonId == Act1RunDirector.ReasonPierBass
                || reasonId == Act1RunDirector.ReasonBassRule)
                return Kind.DoubleBass;

            if (reasonId == Act1RunDirector.ReasonHypeFloor)
                return Kind.Silence;

            if (reasonId == Act1RunDirector.ReasonMixBroken
                || reasonId == Act1RunDirector.ReasonTimeout
                || reasonId == Act1RunDirector.ReasonSignalLock
                || reasonId == Act1RunDirector.ReasonThroneLock
                || reasonId == Act1RunDirector.ReasonFestivalLock
                || reasonId == Act1RunDirector.ReasonDreamStale
                || reasonId == Act1RunDirector.ReasonWarehouseRule
                || reasonId == Act1RunDirector.ReasonSignalSurge
                || reasonId == Act1RunDirector.ReasonThroneSurge
                || reasonId == Act1RunDirector.ReasonRaveDrop
                || reasonId == Act1RunDirector.ReasonExchangeUnpaid
                || reasonId == Act1RunDirector.ReasonRelayLine)
                return Kind.FloorUnbuilt;

            return Kind.None;
        }

        /// <summary>
        /// One audible sentence fragment. No leading capital, no trailing period.
        /// Empty string when Of returns None.
        /// </summary>
        public static string Line(string reasonId)
        {
            switch (Of(reasonId))
            {
                case Kind.MissedTaste:
                    return Locale.Pick(
                        "the room did not hear its taste",
                        "зал не услышал свой вкус");
                case Kind.DoubleBass:
                    return Locale.Pick(
                        "two basses at once",
                        "два баса сразу");
                case Kind.Silence:
                    return Locale.Pick(
                        "the floor heard silence",
                        "пол услышал тишину");
                case Kind.FloorUnbuilt:
                    return Locale.Pick(
                        "the floor never filled",
                        "зал так и не собрался");
                default:
                    return "";
            }
        }
    }
}
