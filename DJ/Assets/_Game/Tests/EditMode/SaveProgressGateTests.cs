using DeckRogue.Core.Meta;
using DeckRogue.Core.Run;
using DeckRogue.Core.Save;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class SaveProgressGateTests
    {
        [Test]
        public void ApplyBoot_PlayerBuild_ResetsProgressAndKeepsSettings()
        {
            SaveGameDocument doc = SaveGameDocument.CreateDefault();
            doc.MetaCoins = 40;
            doc.BestReputation = 12;
            doc.UnlockedTrackIds.Add("track_signal_carrier");
            doc.OwnedDeckIds.Add(DeckCatalog.FilterId);
            doc.EquippedDeckId = DeckCatalog.FilterId;
            doc.OwnedItemIds.Add(DeckCatalog.SpareLeashId);
            doc.HubDay = 3;
            doc.HubUnlocked = true;
            doc.WalkUsedThisDay = true;
            doc.WalkLevel = 8;
            doc.SettledRunId = "run-9";
            doc.ClaimedGigKeys.Add("gig:run-9:0");
            doc.PlayerSaved = false;
            doc.Settings.Language = "ru";
            doc.Settings.MusicVolume = 0.3f;
            doc.Settings.BoothCoachCompleted = true;
            doc.Settings.FilterCoachCompleted = true;
            doc.Settings.HubCoachCompleted = true;
            doc.SetCheckpoint(LiveCheckpoint(7, 1));

            SaveProgressGate.ApplyBoot(doc, true);

            Assert.IsFalse(doc.HasResumableCheckpoint);
            Assert.AreEqual(40, doc.MetaCoins);
            Assert.AreEqual(0, doc.BestReputation);
            CollectionAssert.AreEqual(new[] { "track_signal_carrier" }, doc.UnlockedTrackIds);
            CollectionAssert.AreEqual(
                new[] { DeckCatalog.StarterId, DeckCatalog.FilterId },
                doc.OwnedDeckIds);
            Assert.AreEqual(DeckCatalog.FilterId, doc.EquippedDeckId);
            Assert.AreEqual(0, doc.OwnedItemIds.Count);
            Assert.AreEqual(0, doc.HubDay);
            Assert.IsFalse(doc.HubUnlocked);
            Assert.IsFalse(doc.WalkUsedThisDay);
            Assert.AreEqual(1, doc.WalkLevel);
            Assert.AreEqual("", doc.SettledRunId);
            Assert.AreEqual(0, doc.ClaimedGigKeys.Count);
            Assert.IsFalse(doc.PlayerSaved);
            Assert.AreEqual("ru", doc.Settings.Language);
            Assert.AreEqual(0.3f, doc.Settings.MusicVolume, 1e-6f);
            Assert.IsTrue(doc.Settings.BoothCoachCompleted);
            Assert.IsTrue(doc.Settings.FilterCoachCompleted);
            Assert.IsTrue(doc.Settings.HubCoachCompleted);
        }

        [Test]
        public void ApplyBoot_PlayerBuild_EmptyProgress_BootsOnStarter()
        {
            SaveGameDocument doc = SaveGameDocument.CreateDefault();
            doc.PlayerSaved = false;
            doc.Settings.Language = "ru";
            doc.SetCheckpoint(LiveCheckpoint(2, 0));

            SaveProgressGate.ApplyBoot(doc, true);

            CollectionAssert.AreEqual(new[] { DeckCatalog.StarterId }, doc.OwnedDeckIds);
            Assert.AreEqual(DeckCatalog.StarterId, doc.EquippedDeckId);
            Assert.AreEqual(0, doc.MetaCoins);
            Assert.AreEqual(0, doc.UnlockedTrackIds.Count);
            Assert.IsFalse(doc.HasResumableCheckpoint);
            Assert.AreEqual("", doc.SettledRunId);
            Assert.AreEqual("ru", doc.Settings.Language);
            Assert.IsFalse(doc.PlayerSaved);
        }

        [Test]
        public void ApplyBoot_PlayerBuild_BlankDeckList_NormalizesToStarter()
        {
            SaveGameDocument doc = SaveGameDocument.CreateDefault();
            doc.OwnedDeckIds = null;
            doc.EquippedDeckId = null;
            doc.MetaCoins = 0;
            doc.UnlockedTrackIds = null;
            doc.PlayerSaved = false;
            doc.SettledRunId = "run-1";
            doc.ClaimedGigKeys = null;

            SaveProgressGate.ApplyBoot(doc, true);

            CollectionAssert.AreEqual(new[] { DeckCatalog.StarterId }, doc.OwnedDeckIds);
            Assert.AreEqual(DeckCatalog.StarterId, doc.EquippedDeckId);
            Assert.AreEqual(0, doc.MetaCoins);
            Assert.IsNotNull(doc.UnlockedTrackIds);
            Assert.AreEqual(0, doc.UnlockedTrackIds.Count);
            Assert.AreEqual("", doc.SettledRunId);
            Assert.IsNotNull(doc.ClaimedGigKeys);
            Assert.AreEqual(0, doc.ClaimedGigKeys.Count);
        }

        [Test]
        public void ApplyBoot_PlayerBuild_KeepsCoinsWhenOnlyStarterIsOwned()
        {
            SaveGameDocument doc = SaveGameDocument.CreateDefault();
            doc.MetaCoins = 15;
            doc.PlayerSaved = false;
            doc.SetCheckpoint(LiveCheckpoint(1, 0));

            SaveProgressGate.ApplyBoot(doc, true);

            Assert.AreEqual(15, doc.MetaCoins);
            CollectionAssert.AreEqual(new[] { DeckCatalog.StarterId }, doc.OwnedDeckIds);
            Assert.AreEqual(DeckCatalog.StarterId, doc.EquippedDeckId);
            Assert.IsFalse(doc.HasResumableCheckpoint);
        }

        [Test]
        public void ApplyBoot_Editor_KeepsCoins()
        {
            SaveGameDocument doc = SaveGameDocument.CreateDefault();
            doc.MetaCoins = 40;
            doc.PlayerSaved = false;
            doc.WalkLevel = 4;
            doc.SetCheckpoint(LiveCheckpoint(4, 0));

            SaveProgressGate.ApplyBoot(doc, false);

            Assert.AreEqual(40, doc.MetaCoins);
            Assert.AreEqual(4, doc.WalkLevel);
            Assert.IsTrue(doc.HasResumableCheckpoint);
        }

        [Test]
        public void ApplyBoot_PlayerSaved_KeepsCoinsAndCheckpoint()
        {
            SaveGameDocument doc = SaveGameDocument.CreateDefault();
            doc.MetaCoins = 40;
            doc.PlayerSaved = true;
            doc.SetCheckpoint(LiveCheckpoint(3, 2));

            SaveProgressGate.ApplyBoot(doc, true);

            Assert.AreEqual(40, doc.MetaCoins);
            Assert.IsTrue(doc.HasResumableCheckpoint);
            Assert.AreEqual(3, doc.Checkpoint.Seed);
            Assert.AreEqual(2, doc.Checkpoint.ClubIndex);
        }

        [Test]
        public void ApplyBoot_NullDocument_DoesNothing()
        {
            SaveProgressGate.ApplyBoot(null, true);
        }

        [Test]
        public void Migrate_V5_CopiesPlayerSaved()
        {
            SaveGameDocument loaded = SaveGameDocument.CreateDefault();
            loaded.PlayerSaved = true;
            loaded.MetaCoins = 9;
            loaded.Settings.FilterCoachCompleted = true;
            loaded.Settings.StemsCoachCompleted = true;
            loaded.Settings.LoopCoachCompleted = true;
            loaded.Settings.CueCoachCompleted = true;
            loaded.Settings.HardCutCoachCompleted = true;
            loaded.WalkLevel = 4;

            SaveGameDocument doc = SaveGameDocument.Migrate(loaded);

            Assert.IsTrue(doc.PlayerSaved);
            Assert.AreEqual(9, doc.MetaCoins);
            Assert.IsTrue(doc.Settings.FilterCoachCompleted);
            Assert.IsTrue(doc.Settings.StemsCoachCompleted);
            Assert.IsTrue(doc.Settings.LoopCoachCompleted);
            Assert.IsTrue(doc.Settings.CueCoachCompleted);
            Assert.IsTrue(doc.Settings.HardCutCoachCompleted);
            Assert.AreEqual(4, doc.WalkLevel);
            Assert.AreEqual(7, doc.SchemaVersion);
        }

        [Test]
        public void Migrate_V5_ReopensBoothCoachAndKeepsCoins()
        {
            SaveGameDocument loaded = SaveGameDocument.CreateDefault();
            loaded.SchemaVersion = 5;
            loaded.MetaCoins = 105;
            loaded.PlayerSaved = false;
            loaded.Settings.BoothCoachCompleted = true;
            loaded.Settings.TutorialCompleted = true;

            SaveGameDocument doc = SaveGameDocument.Migrate(loaded);

            Assert.AreEqual(7, doc.SchemaVersion);
            Assert.IsFalse(doc.Settings.BoothCoachCompleted);
            Assert.IsTrue(doc.Settings.TutorialCompleted);
            Assert.AreEqual(105, doc.MetaCoins);
        }

        private static RunCheckpoint LiveCheckpoint(int seed, int clubIndex)
        {
            RunCheckpoint checkpoint = RunCheckpoint.CreateEmpty();
            checkpoint.Active = true;
            checkpoint.Phase = RunPhase.Performing;
            checkpoint.Seed = seed;
            checkpoint.ClubIndex = clubIndex;
            return checkpoint;
        }
    }
}
