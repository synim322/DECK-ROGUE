namespace DeckRogue.Core.Meta
{
    /// <summary>
    /// Knobs on the booth. <see cref="For"/> is one deck's own layer.
    /// Starter, the leash, and any unknown id add nothing.
    /// Bought layers stack: <see cref="Stacked"/> ORs every owned id, and a later deck keeps the earlier knobs.
    /// </summary>
    public readonly struct DeckKit
    {
        private DeckKit(bool filter, bool stems, bool loop, bool cue, bool hardCut)
        {
            Filter = filter;
            Stems = stems;
            Loop = loop;
            Cue = cue;
            HardCut = hardCut;
        }

        public bool Filter { get; }

        public bool Stems { get; }

        public bool Loop { get; }

        public bool Cue { get; }

        public bool HardCut { get; }

        public static DeckKit For(string deckId)
        {
            if (deckId == DeckCatalog.FilterId)
                return new DeckKit(true, false, false, false, false);
            if (deckId == DeckCatalog.StemsId)
                return new DeckKit(false, true, false, false, false);
            if (deckId == DeckCatalog.LoopId)
                return new DeckKit(false, false, true, false, false);
            if (deckId == DeckCatalog.CueId)
                return new DeckKit(false, false, false, true, false);
            if (deckId == DeckCatalog.HardCutId)
                return new DeckKit(false, false, false, false, true);
            return new DeckKit(false, false, false, false, false);
        }

        /// <summary>
        /// Combines owned layers. A final console includes every layer, including in older saves.
        /// Starter, the leash, and unknown ids add no knobs.
        /// </summary>
        public static DeckKit Stacked(System.Collections.Generic.IEnumerable<string> ownedDeckIds)
        {
            DeckKit kit = new DeckKit(false, false, false, false, false);
            if (ownedDeckIds == null)
                return kit;

            foreach (string id in ownedDeckIds)
                kit = Union(kit, For(id));

            // Earlier saves could buy the final console before its prerequisite layers.
            return kit.HardCut ? new DeckKit(true, true, true, true, true) : kit;
        }

        /// <summary>OR of the five knobs. A flag set on either kit stays set.</summary>
        public static DeckKit Union(DeckKit a, DeckKit b)
        {
            return new DeckKit(
                a.Filter || b.Filter,
                a.Stems || b.Stems,
                a.Loop || b.Loop,
                a.Cue || b.Cue,
                a.HardCut || b.HardCut);
        }
    }
}
