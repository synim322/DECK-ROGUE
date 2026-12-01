namespace DeckRogue.Core.Audio
{
    public static class RewardBody
    {
        public enum Kind
        {
            None = 0,
            Giraffe = 1,
            GlassSheet = 2,
            SmokeColumn = 3,
            Chair = 4,
            WeldingMask = 5,
            IceCourier = 6,
            EmptyCoat = 7
        }

        /// <summary>
        /// Body for the audible deck that is already winning the fader.
        /// Siren is the giraffe, glass rain a sheet, void static a smoke column,
        /// amber bloom a chair, velvet hush a welding mask with no flash,
        /// hardline a courier with ice, salt chrome an empty coat at the cloakroom.
        /// Empty, silent, later specials, and any other id are None.
        /// </summary>
        public static Kind ForTrack(string dominantTrackId)
        {
            if (dominantTrackId == TrackAura.RedlineSirenId)
                return Kind.Giraffe;
            if (dominantTrackId == TrackAura.GlassRainId)
                return Kind.GlassSheet;
            if (dominantTrackId == TrackAura.VoidStaticId)
                return Kind.SmokeColumn;
            if (dominantTrackId == TrackAura.AmberBloomId)
                return Kind.Chair;
            if (dominantTrackId == TrackAura.VelvetHushId)
                return Kind.WeldingMask;
            if (dominantTrackId == TrackAura.HardlineYellowId)
                return Kind.IceCourier;
            if (dominantTrackId == TrackAura.SaltChromeId)
                return Kind.EmptyCoat;
            return Kind.None;
        }
    }
}
