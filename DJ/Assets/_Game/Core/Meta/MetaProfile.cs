using System;
using System.Collections.Generic;
using System.Globalization;
using DeckRogue.Core.Run;
using DeckRogue.Core.Save;

namespace DeckRogue.Core.Meta
{
    /// <summary>
    /// Hub wallet, shop, and dog walk on the caller's <see cref="SaveGameDocument"/>.
    /// Mutates that instance. Does not copy it and does not read or write Hype.
    /// </summary>
    public sealed class MetaProfile
    {
        /// <summary>Level-1 alley purse. Later levels pay <see cref="WalkPayout.Coins"/>.</summary>
        public const int WalkCoins = 4;

        private readonly SaveGameDocument _document;

        public MetaProfile(SaveGameDocument document)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));
            _document = document;
            EnsureLists();
        }

        public bool WalkAvailable
        {
            get { return !_document.WalkUsedThisDay; }
        }

        /// <summary>Stored alley length. A value below 1 reads as 1.</summary>
        public int WalkLevel
        {
            get { return _document.WalkLevel < 1 ? 1 : _document.WalkLevel; }
        }

        public DeckKit EquippedKit
        {
            get
            {
                return DeckKit.Stacked(_document.OwnedDeckIds);
            }
        }

        public string NextBoothLayer()
        {
            // A suggested path, not a forced grind; specialists may take another layer first.
            if (!Owns(DeckCatalog.FilterId)) return DeckCatalog.FilterId;
            if (!Owns(DeckCatalog.StemsId)) return DeckCatalog.StemsId;
            if (!Owns(DeckCatalog.LoopId)) return DeckCatalog.LoopId;
            if (!Owns(DeckCatalog.CueId)) return DeckCatalog.CueId;
            return Owns(DeckCatalog.HardCutId) ? "" : DeckCatalog.HardCutId;
        }

        public bool HasPurchasePrerequisites(string id)
        {
            return id != DeckCatalog.HardCutId || (Owns(DeckCatalog.FilterId)
                && Owns(DeckCatalog.StemsId) && Owns(DeckCatalog.LoopId) && Owns(DeckCatalog.CueId));
        }

        public bool Owns(string id)
        {
            if (id == DeckCatalog.StarterId) return true;
            if (DeckCatalog.IsDeck(id))
                return Contains(_document.OwnedDeckIds, id) || Contains(_document.OwnedDeckIds, DeckCatalog.HardCutId);
            return DeckCatalog.IsItem(id) && Contains(_document.OwnedItemIds, id);
        }

        /// <summary>
        /// Pays a finished set once. Key is <c>gig:{runId}:{setIndex}</c>.
        /// Empty run id, in-progress, and a repeated key add nothing.
        /// </summary>
        public bool TryClaimGig(string runId, int setIndex, SetOutcome outcome, int hype, out int coins)
        {
            coins = 0;
            if (string.IsNullOrEmpty(runId))
                return false;
            if (outcome != SetOutcome.Win && outcome != SetOutcome.Lose)
                return false;

            EnsureLists();
            string key = "gig:" + runId + ":" + setIndex.ToString(CultureInfo.InvariantCulture);
            if (Contains(_document.ClaimedGigKeys, key))
                return false;

            int payout = GigPayout.Coins(outcome, hype);
            _document.MetaCoins += payout;
            _document.ClaimedGigKeys.Add(key);
            coins = payout;
            return true;
        }

        /// <summary>
        /// Charges the catalog price once and appends the id.
        /// Duplicate, unknown, or short wallet leaves the document alone.
        /// </summary>
        public bool TryPurchase(string id)
        {
            int price;
            if (!DeckCatalog.TryGetPrice(id, out price))
                return false;
            if (Owns(id) || !HasPurchasePrerequisites(id))
                return false;
            if (_document.MetaCoins < price)
                return false;

            EnsureLists();
            _document.MetaCoins -= price;
            if (DeckCatalog.IsDeck(id))
                _document.OwnedDeckIds.Add(id);
            else
                _document.OwnedItemIds.Add(id);
            return true;
        }

        /// <summary>Wears a deck the save already owns. Items and unknown ids stay off the platter.</summary>
        public bool TryEquip(string deckId)
        {
            if (!DeckCatalog.IsDeck(deckId))
                return false;
            if (!Owns(deckId))
                return false;

            _document.EquippedDeckId = deckId;
            return true;
        }

        /// <summary>
        /// One paid walk per hub day. Pays <see cref="WalkPayout.Coins"/> for the current level,
        /// spends the day, then raises the level by one up to 30. A second call pays 0.
        /// </summary>
        public bool TryCompleteWalk(out int coins)
        {
            coins = 0;
            if (!WalkAvailable)
                return false;

            int level = WalkLevel;
            int payout = WalkPayout.Coins(level);
            _document.MetaCoins += payout;
            _document.WalkUsedThisDay = true;
            _document.WalkLevel = level < 30 ? level + 1 : 30;
            coins = payout;
            return true;
        }

        /// <summary>
        /// The walk was lost. Spends the day, pays nothing, and leaves the level where it is.
        /// A day already spent returns false.
        /// </summary>
        public bool TryFailWalk()
        {
            if (!WalkAvailable)
                return false;

            _document.WalkUsedThisDay = true;
            return true;
        }

        /// <summary>Player quit the walk early. Day, wallet, and level stay as they were.</summary>
        public void AbandonWalk()
        {
        }

        /// <summary>
        /// Once per finished night. Same run id or an empty id does nothing.
        /// Otherwise the hub day advances and the walk is free again.
        /// </summary>
        public bool SettleNight(string runId)
        {
            if (string.IsNullOrEmpty(runId))
                return false;
            if (string.Equals(_document.SettledRunId, runId, StringComparison.Ordinal))
                return false;

            _document.HubDay += 1;
            _document.WalkUsedThisDay = false;
            _document.SettledRunId = runId;
            return true;
        }

        /// <summary>
        /// One hub day after a finished club. The same run and club do not open a second day.
        /// The next club, and a later <see cref="SettleNight"/> for the whole run, do.
        /// </summary>
        public bool BeginClubDay(string runId, int clubIndex)
        {
            if (string.IsNullOrEmpty(runId) || clubIndex < 0)
                return false;

            string key = "day:" + runId + ":" + clubIndex.ToString(CultureInfo.InvariantCulture);
            return SettleNight(key);
        }

        /// <summary>
        /// Opens the basement after the first finished club.
        /// Returns true only when the flag flips from locked to open.
        /// </summary>
        public bool TryUnlockHub()
        {
            if (_document.HubUnlocked)
                return false;

            _document.HubUnlocked = true;
            return true;
        }

        private void EnsureLists()
        {
            if (_document.OwnedDeckIds == null)
                _document.OwnedDeckIds = new List<string>();
            if (_document.OwnedItemIds == null)
                _document.OwnedItemIds = new List<string>();
            if (_document.ClaimedGigKeys == null)
                _document.ClaimedGigKeys = new List<string>();
        }

        private static bool Contains(List<string> ids, string id)
        {
            if (ids == null || string.IsNullOrEmpty(id))
                return false;
            for (int i = 0; i < ids.Count; i++)
            {
                if (string.Equals(ids[i], id, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }
    }
}
