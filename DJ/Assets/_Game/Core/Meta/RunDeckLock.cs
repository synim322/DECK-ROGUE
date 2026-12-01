using System;
using DeckRogue.Core.Save;

namespace DeckRogue.Core.Meta
{
    /// <summary>
    /// Deck worn at the moment a run starts. Later edits to the save do not move this copy.
    /// An unknown equipped id resolves as <see cref="DeckCatalog.StarterId"/>.
    /// The kit keeps every owned layer, plus the layer of the deck worn.
    /// </summary>
    public sealed class RunDeckLock
    {
        public RunDeckLock(SaveGameDocument document)
        {
            string worn = Resolve(document);
            DeckId = worn;
            Kit = DeckKit.Union(DeckKit.Stacked(document.OwnedDeckIds), DeckKit.For(worn));
        }

        /// <summary>
        /// Lock one known deck id. Unknown ids resolve as <see cref="DeckCatalog.StarterId"/>.
        /// This is that deck's own layer. The owned list is not stacked here.
        /// </summary>
        public static RunDeckLock FromId(string deckId)
        {
            string worn = DeckCatalog.IsDeck(deckId) ? deckId : DeckCatalog.StarterId;
            return new RunDeckLock(worn, DeckKit.For(worn));
        }

        /// <summary>
        /// Console for this club visit. The deck worn in the shop wins, including a purchase
        /// made while the night was parked. The checkpoint id is only a fallback when the hub
        /// has no real deck. Owned layers stay on the kit with the worn deck.
        /// </summary>
        public static RunDeckLock ForVisit(SaveGameDocument document, string checkpointDeckId)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            string worn;
            if (DeckCatalog.IsDeck(document.EquippedDeckId))
                worn = document.EquippedDeckId;
            else if (DeckCatalog.IsDeck(checkpointDeckId))
                worn = checkpointDeckId;
            else
                worn = DeckCatalog.StarterId;

            DeckKit kit = DeckKit.Union(DeckKit.Stacked(document.OwnedDeckIds), DeckKit.For(worn));
            return new RunDeckLock(worn, kit);
        }

        private RunDeckLock(string deckId, DeckKit kit)
        {
            DeckId = deckId;
            Kit = kit;
        }

        private static string Resolve(SaveGameDocument document)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            string equipped = document.EquippedDeckId;
            return DeckCatalog.IsDeck(equipped) ? equipped : DeckCatalog.StarterId;
        }

        public string DeckId { get; }

        public DeckKit Kit { get; }
    }
}
