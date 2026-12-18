using System;
using DeckRogue.Core.Save;

namespace DeckRogue.Core.Meta
{
    /// <summary>
    /// Deck worn at the moment a run starts. Later edits to the save do not move this copy.
    /// An unknown equipped id resolves as <see cref="DeckCatalog.StarterId"/>.
    /// The kit keeps every owned layer. A worn/checkpoint id is not an entitlement.
    /// </summary>
    public sealed class RunDeckLock
    {
        public RunDeckLock(SaveGameDocument document)
        {
            string worn = Resolve(document);
            DeckId = worn;
            Kit = DeckKit.Stacked(document.OwnedDeckIds);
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
        /// has no valid owned deck. The checkpoint must also be owned.
        /// </summary>
        public static RunDeckLock ForVisit(SaveGameDocument document, string checkpointDeckId)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            var wallet = new MetaProfile(document);
            string worn = CanWear(wallet, document.EquippedDeckId) ? document.EquippedDeckId
                : CanWear(wallet, checkpointDeckId) ? checkpointDeckId : DeckCatalog.StarterId;
            DeckKit kit = DeckKit.Stacked(document.OwnedDeckIds);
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
            return CanWear(new MetaProfile(document), equipped) ? equipped : DeckCatalog.StarterId;
        }

        private static bool CanWear(MetaProfile profile, string id) => DeckCatalog.IsDeck(id) && profile.Owns(id);

        public string DeckId { get; }

        public DeckKit Kit { get; }
    }
}
