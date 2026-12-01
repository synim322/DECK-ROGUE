using DeckRogue.Core.Meta;
using DeckRogue.Core.Run;
using DeckRogue.Core.Save;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class CampaignIntroSeenTests
    {
        [Test]
        public void CreateDefault_CampaignIntroSeen_IsFalse()
        {
            SaveGameDocument doc = SaveGameDocument.CreateDefault();

            Assert.IsFalse(doc.Settings.CampaignIntroSeen);
            Assert.AreEqual(7, doc.SchemaVersion);
        }

        [Test]
        public void Migrate_Schema6_Fresh_StaysUnseen()
        {
            SaveGameDocument loaded = SaveGameDocument.CreateDefault();
            loaded.SchemaVersion = 6;

            SaveGameDocument doc = SaveGameDocument.Migrate(loaded);

            Assert.AreEqual(7, doc.SchemaVersion);
            Assert.IsFalse(doc.Settings.CampaignIntroSeen);
            Assert.AreEqual(0, doc.MetaCoins);
            Assert.IsFalse(doc.HasResumableCheckpoint);
        }

        [Test]
        public void Migrate_Schema6_HubUnlocked_MarksIntroSeen_KeepsCoinsAndCheckpoint()
        {
            SaveGameDocument loaded = SaveGameDocument.CreateDefault();
            loaded.SchemaVersion = 6;
            loaded.HubUnlocked = true;
            loaded.MetaCoins = 42;
            loaded.OwnedDeckIds.Add(DeckCatalog.FilterId);
            loaded.UnlockedTrackIds.Add(TrackRewardRoll.BossCarrierId);

            RunCheckpoint checkpoint = RunCheckpoint.CreateEmpty();
            checkpoint.Active = true;
            checkpoint.Phase = RunPhase.Performing;
            checkpoint.Seed = 7;
            checkpoint.ClubIndex = 1;
            checkpoint.Hype = 40d;
            loaded.Checkpoint = checkpoint;

            SaveGameDocument doc = SaveGameDocument.Migrate(loaded);

            Assert.AreEqual(7, doc.SchemaVersion);
            Assert.IsTrue(doc.Settings.CampaignIntroSeen);
            Assert.IsTrue(doc.HubUnlocked);
            Assert.AreEqual(42, doc.MetaCoins);
            Assert.IsTrue(doc.HasResumableCheckpoint);
            Assert.AreEqual(7, doc.Checkpoint.Seed);
            Assert.AreEqual(1, doc.Checkpoint.ClubIndex);
            Assert.AreEqual(40d, doc.Checkpoint.Hype, 1e-9d);
            CollectionAssert.Contains(doc.OwnedDeckIds, DeckCatalog.StarterId);
            CollectionAssert.Contains(doc.OwnedDeckIds, DeckCatalog.FilterId);
            CollectionAssert.AreEqual(
                new[] { TrackRewardRoll.BossCarrierId },
                doc.UnlockedTrackIds);
        }

        [Test]
        public void Clone_CopiesCampaignIntroSeen()
        {
            SettingsData source = SettingsData.CreateDefault();
            source.CampaignIntroSeen = true;

            SettingsData copy = source.Clone();

            Assert.IsTrue(copy.CampaignIntroSeen);
            copy.CampaignIntroSeen = false;
            Assert.IsTrue(source.CampaignIntroSeen);
        }
    }
}
