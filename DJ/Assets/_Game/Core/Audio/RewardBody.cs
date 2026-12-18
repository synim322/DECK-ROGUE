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
            EmptyCoat = 7,
            LampRope = 8,
            TeslaCoil = 9,
            Metronome = 10,
            Crucible = 11,
            KeyholeDoor = 12,
            PivotMirror = 13,
            Dish = 14,
            UprightPiano = 15,
            HiHat = 16,
            SubCabinet = 17,
            PaddleWheel = 18,
            Speedboat = 19,
            PipeOrgan = 20,
            Till = 21,
            VentFan = 22,
            Retort = 23,
            TapeEcho = 24,
            PrintingPress = 25,
            CableCar = 26,
            Coronation = 27,
            ParadeFloat = 28
        }

        /// <summary>
        /// Body for the audible deck that is already winning the fader.
        /// Siren is the giraffe, glass rain a sheet, void static a smoke column,
        /// amber bloom a chair, velvet hush a welding mask with no flash,
        /// hardline a courier with ice, salt chrome an empty coat at the cloakroom,
        /// prism choir a rope of warm lamps.
        /// Ordinary rewards and boss drops also have a scene. Other records clear the aisle.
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
            if (dominantTrackId == TrackAura.PrismChoirId)
                return Kind.LampRope;
            switch (dominantTrackId)
            {
                case "track_voltage_alley": return Kind.TeslaCoil;
                case "track_mutabor_pulse": return Kind.Metronome;
                case "track_foundry_drop": return Kind.Crucible;
                case "track_afterglow_key": return Kind.KeyholeDoor;
                case "track_mirror_shunt": return Kind.PivotMirror;
                case "track_signal_carrier": return Kind.Dish;
                case "track_lounge_key": return Kind.UprightPiano;
                case "track_district_hat": return Kind.HiHat;
                case "track_siren_sub": return Kind.SubCabinet;
                case "track_pier_roll": return Kind.PaddleWheel;
                case "track_chrome_wake": return Kind.Speedboat;
                case "track_nave_pad": return Kind.PipeOrgan;
                case "track_market_click": return Kind.Till;
                case "track_roof_hum": return Kind.VentFan;
                case "track_exchange_acid": return Kind.Retort;
                case "track_relay_dub": return Kind.TapeEcho;
                case "track_night_ledger": return Kind.PrintingPress;
                case "track_skywire": return Kind.CableCar;
                case "track_static_crown": return Kind.Coronation;
                case "track_festival_anthem": return Kind.ParadeFloat;
                default: return Kind.None;
            }
        }
    }
}
