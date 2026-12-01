namespace DeckRogue.Core.Meta
{
    /// <summary>
    /// Clean hands for club entry. A value, not a session: the client copies it onto the booth.
    /// Crossfader and filter use the mixer scale. A new DeckMixer boots the fader at 0
    /// (full deck A). Equal-power center is 0.5 and is not that default. Filter is low-pass
    /// closedness: 0 is open, 1 is fully filtered.
    /// </summary>
    public readonly struct BoothHands
    {
        /// <summary>Mixer crossfader at construction. 0 is deck A, not the equal-power center.</summary>
        public const double DefaultCrossfader = 0d;

        /// <summary>Low-pass closedness for an open filter. Matches a new <c>DeckMixer</c>.</summary>
        public const double OpenFilter = 0d;

        public const string FilterKnob = "filter";
        public const string StemsKnob = "stems";
        public const string LoopKnob = "loop";
        public const string CueKnob = "cue";
        public const string HardCutKnob = "hardcut";

        private BoothHands(double crossfader, double filter, bool bassOn, string trackA, string trackB)
        {
            Crossfader = crossfader;
            Filter = filter;
            BassOn = bassOn;
            TrackA = trackA ?? "";
            TrackB = trackB ?? "";
        }

        /// <summary>0 is deck A, 1 is deck B. Fresh is <see cref="DefaultCrossfader"/>.</summary>
        public double Crossfader { get; }

        /// <summary>Low-pass closedness for both decks. 0 is open.</summary>
        public double Filter { get; }

        /// <summary>True when low is audible on both decks. Fresh does not kill bass.</summary>
        public bool BassOn { get; }

        public string TrackA { get; }

        public string TrackB { get; }

        /// <summary>
        /// Club entry. Fader at the mixer default, filter open, bass on, both platters empty.
        /// </summary>
        public static BoothHands Fresh()
        {
            return new BoothHands(DefaultCrossfader, OpenFilter, true, "", "");
        }

        /// <summary>
        /// True when <paramref name="knobId"/> is the one extra <see cref="DeckKit.For"/> grants
        /// that single deck. Starter, the leash, and unknown ids add none.
        /// Knob ids are <see cref="FilterKnob"/> and the other four constants, not deck ids
        /// and not score kinds.
        /// </summary>
        public static bool OwnsKnob(string equippedDeckId, string knobId)
        {
            return OwnsKnob(DeckKit.For(equippedDeckId), knobId);
        }

        /// <summary>
        /// True when <paramref name="kit"/> has the flag for <paramref name="knobId"/>.
        /// Null, empty, and unknown knob ids are false.
        /// </summary>
        public static bool OwnsKnob(DeckKit kit, string knobId)
        {
            if (string.IsNullOrEmpty(knobId))
                return false;
            if (knobId == FilterKnob)
                return kit.Filter;
            if (knobId == StemsKnob)
                return kit.Stems;
            if (knobId == LoopKnob)
                return kit.Loop;
            if (knobId == CueKnob)
                return kit.Cue;
            if (knobId == HardCutKnob)
                return kit.HardCut;
            return false;
        }
    }
}
