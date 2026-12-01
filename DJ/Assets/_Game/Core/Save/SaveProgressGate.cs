using System;
using System.Collections.Generic;
using DeckRogue.Core.Meta;

namespace DeckRogue.Core.Save
{
    /// <summary>
    /// Player builds drop an unsaved night on boot: checkpoint, settled run, claimed gigs,
    /// and the hub-day counters. Settings, coins, purchased decks, the equipped deck,
    /// and boss track unlocks already on the document stay.
    /// A deck list with nothing real normalizes to <see cref="DeckCatalog.StarterId"/>.
    /// The editor passes <c>playerBuild: false</c> and keeps the playtest.
    /// </summary>
    public static class SaveProgressGate
    {
        public static void ApplyBoot(SaveGameDocument document, bool playerBuild)
        {
            if (document == null || !playerBuild || document.PlayerSaved)
                return;

            document.ClearCheckpoint();
            document.BestReputation = 0;

            if (document.UnlockedTrackIds == null)
                document.UnlockedTrackIds = new List<string>();

            KeepDecks(document);

            if (document.OwnedItemIds == null)
                document.OwnedItemIds = new List<string>();
            else
                document.OwnedItemIds.Clear();

            document.HubDay = 0;
            document.HubUnlocked = false;
            document.WalkUsedThisDay = false;
            document.WalkLevel = 1;
            document.SettledRunId = "";

            if (document.ClaimedGigKeys == null)
                document.ClaimedGigKeys = new List<string>();
            else
                document.ClaimedGigKeys.Clear();

            document.PlayerSaved = false;
        }

        /// <summary>
        /// Purchased deck ids and the equipped deck stay. Unknown ids drop.
        /// Starter is always owned. An equipped deck missing from the list is put back.
        /// </summary>
        private static void KeepDecks(SaveGameDocument document)
        {
            var kept = new List<string>();
            List<string> source = document.OwnedDeckIds;
            if (source != null)
            {
                for (int i = 0; i < source.Count; i++)
                {
                    string id = source[i];
                    if (!DeckCatalog.IsDeck(id) || Contains(kept, id))
                        continue;
                    kept.Add(id);
                }
            }

            if (!Contains(kept, DeckCatalog.StarterId))
                kept.Insert(0, DeckCatalog.StarterId);

            string equipped = document.EquippedDeckId;
            if (DeckCatalog.IsDeck(equipped) && !Contains(kept, equipped))
                kept.Add(equipped);

            document.OwnedDeckIds = kept;
            document.EquippedDeckId = DeckCatalog.IsDeck(equipped)
                ? equipped
                : DeckCatalog.StarterId;
        }

        private static bool Contains(List<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (string.Equals(ids[i], id, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }
    }
}
