using DeckRogue.Core.Meta;
using DeckRogue.Core.Music;
using DeckRogue.Core.Run;
using DeckRogue.Core.Save;
using DeckRogue.Core.Scoring;
using DeckRogue.Core.Time;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    /// <summary>
    /// A won club parks a night the day can return to. Leaving the alley does not clear it.
    /// A mix_broken loss cannot resume. Coins, the bought deck, and track_signal_carrier stay,
    /// and the next night starts at the first club with that trophy hydrated from the save.
    /// </summary>
    public sealed class DayReturnCheckpointTests
    {
        [Test]
        public void WinAtClubIndex1_BeginClubDayAndAbandonWalk_KeepTheNight()
        {
            const int seed = 7;
            var director = new Act1RunDirector(seed);
            SaveGameDocument doc = SaveGameDocument.CreateDefault();
            var profile = new MetaProfile(doc);
            doc.MetaCoins = DeckCatalog.FilterPrice + 12;
            Assert.IsTrue(profile.TryPurchase(DeckCatalog.FilterId));
            Assert.IsTrue(profile.TryEquip(DeckCatalog.FilterId));
            doc.UnlockedTrackIds.Add("track_signal_carrier");
            director.HydrateFrom(doc);
            Assert.IsTrue(director.Crate.TryAdd("track_signal_carrier"));

            LiveMixReplay.Set(director, director.CurrentClub.DurationBars * 2d);
            Assert.AreEqual(0, director.Readout.ClubIndex);
            director.Continue();
            Assert.IsTrue(director.ChooseTrack(director.Readout.OfferedTrack0));
            Assert.IsTrue(director.AdvanceFromReward());

            Assert.AreEqual(1, director.Readout.ClubIndex);
            LiveMixReplay.Set(director, director.CurrentClub.DurationBars * 2d);
            Assert.AreEqual(SetOutcome.Win, director.Readout.Outcome, director.Readout.ReasonId);
            Assert.AreEqual(RunPhase.Result, director.Readout.Phase);
            Assert.AreEqual(1, director.Readout.ClubIndex);

            director.Continue();
            Assert.AreEqual(1, director.Readout.ClubIndex);
            Assert.AreEqual(RunPhase.Reward, director.Readout.Phase);

            RunCheckpoint checkpoint = director.CaptureCheckpoint(DeckCatalog.FilterId);
            Assert.IsTrue(checkpoint.CanResume);
            Assert.AreEqual(seed, checkpoint.Seed);
            Assert.AreEqual(1, checkpoint.ClubIndex);
            doc.SetCheckpoint(checkpoint);
            doc.PlayerSaved = true;

            int coins = doc.MetaCoins;
            string[] owned = doc.OwnedDeckIds.ToArray();
            string[] unlocked = doc.UnlockedTrackIds.ToArray();
            string[] crate = director.Crate.ToArray();

            Assert.IsTrue(profile.BeginClubDay("night-1", 1));
            Assert.IsTrue(doc.Checkpoint.CanResume);
            Assert.IsTrue(doc.PlayerSaved);
            Assert.AreEqual(1, doc.Checkpoint.ClubIndex);

            profile.AbandonWalk();

            Assert.AreEqual(1, director.Readout.ClubIndex);
            Assert.AreEqual(RunPhase.Reward, director.Readout.Phase);
            CollectionAssert.AreEqual(Act1Route.Build(seed), director.Route);
            CollectionAssert.AreEqual(crate, director.Crate.ToArray());

            Assert.IsTrue(doc.HasResumableCheckpoint);
            Assert.IsTrue(doc.Checkpoint.CanResume);
            Assert.IsTrue(doc.PlayerSaved);
            Assert.AreEqual(seed, doc.Checkpoint.Seed);
            Assert.AreEqual(1, doc.Checkpoint.ClubIndex);
            Assert.AreEqual(DeckCatalog.FilterId, doc.Checkpoint.DeckId);
            CollectionAssert.AreEqual(crate, doc.Checkpoint.CrateTrackIds);
            CollectionAssert.Contains(crate, "track_signal_carrier");

            Assert.AreEqual(coins, doc.MetaCoins);
            CollectionAssert.AreEqual(owned, doc.OwnedDeckIds);
            Assert.AreEqual(DeckCatalog.FilterId, doc.EquippedDeckId);
            Assert.IsTrue(profile.Owns(DeckCatalog.FilterId));
            CollectionAssert.AreEqual(unlocked, doc.UnlockedTrackIds);
            CollectionAssert.Contains(doc.UnlockedTrackIds, "track_signal_carrier");
            Assert.IsTrue(director.Meta.Contains("track_signal_carrier"));
        }

        [Test]
        public void MixBroken_ClearCheckpoint_KeepsCoinsDeckAndTrophy_NewRunStartsAtClubZero()
        {
            const int seed = 7;
            var director = new Act1RunDirector(seed);
            SaveGameDocument doc = SaveGameDocument.CreateDefault();
            var profile = new MetaProfile(doc);
            doc.MetaCoins = DeckCatalog.FilterPrice + 20;
            Assert.IsTrue(profile.TryPurchase(DeckCatalog.FilterId));
            Assert.IsTrue(profile.TryEquip(DeckCatalog.FilterId));
            int coins = doc.MetaCoins;
            doc.UnlockedTrackIds.Add("track_signal_carrier");
            director.HydrateFrom(doc);

            LiveMixReplay.Set(director, director.CurrentClub.DurationBars * 2d);
            director.Continue();
            Assert.IsTrue(director.ChooseTrack(director.Readout.OfferedTrack0));
            Assert.IsTrue(director.AdvanceFromReward());
            Assert.AreEqual(1, director.Readout.ClubIndex);

            RunCheckpoint openNight = director.CaptureCheckpoint(DeckCatalog.FilterId);
            Assert.IsTrue(openNight.CanResume);
            doc.SetCheckpoint(openNight);
            Assert.IsTrue(doc.HasResumableCheckpoint);

            BreakTheMix(director);
            Assert.AreEqual(SetOutcome.Lose, director.Readout.Outcome);
            Assert.AreEqual("mix_broken", Act1RunDirector.ReasonMixBroken);
            Assert.AreEqual(Act1RunDirector.ReasonMixBroken, director.Readout.ReasonId);
            Assert.AreEqual(RunPhase.FinalResult, director.Readout.Phase);
            Assert.Greater(director.Readout.RemainingSeconds, 0d);

            RunCheckpoint captured = director.CaptureCheckpoint();
            Assert.IsFalse(captured.CanResume);
            Assert.IsFalse(new Act1RunDirector(seed).TryRestore(captured));

            doc.ClearCheckpoint();

            Assert.AreEqual(coins, doc.MetaCoins);
            Assert.IsTrue(profile.Owns(DeckCatalog.FilterId));
            Assert.AreEqual(DeckCatalog.FilterId, doc.EquippedDeckId);
            CollectionAssert.Contains(doc.OwnedDeckIds, DeckCatalog.FilterId);
            CollectionAssert.Contains(doc.UnlockedTrackIds, "track_signal_carrier");
            Assert.IsTrue(director.Meta.Contains("track_signal_carrier"));
            Assert.IsFalse(doc.HasResumableCheckpoint);

            var next = new Act1RunDirector(seed);
            Assert.AreEqual(0, next.Readout.ClubIndex);
            Assert.AreEqual(RunPhase.PreClub, next.Readout.Phase);
            Assert.IsFalse(next.Readout.MetaHasCarrier);

            next.HydrateFrom(doc);
            Assert.IsFalse(next.TryRestore(captured));
            Assert.IsFalse(next.TryRestore(doc.Checkpoint));
            Assert.AreEqual(0, next.Readout.ClubIndex);
            Assert.AreEqual(RunPhase.PreClub, next.Readout.Phase);
            Assert.IsTrue(next.Meta.Contains("track_signal_carrier"));
            Assert.IsTrue(next.Readout.MetaHasCarrier);
        }

        private static void WinOrdinary(Act1RunDirector director)
        {
            double end = director.Readout.RemainingSeconds;
            if (director.Readout.Phase == RunPhase.PreClub)
                director.BeginClub();
            if (director.Readout.ClubId == Act1ClubIds.WarehousePulse)
                director.NotifyCleanPrepTransition();

            director.Tick(FullA(0d));
            director.Tick(FullA(0.5d));
            bool onA = true;
            for (double boundary = 16d; boundary < end - 1e-9d; boundary += 16d)
            {
                onA = !onA;
                director.Tick(onA ? FullA(boundary) : FullB(boundary));
                director.Tick(onA ? FullA(boundary + 0.5d) : FullB(boundary + 0.5d));
            }

            director.Tick(onA ? FullA(end) : FullB(end));
        }

        private static void BreakTheMix(Act1RunDirector director)
        {
            if (director.Readout.Phase == RunPhase.PreClub)
                director.BeginClub();

            double phrase = new MusicClock(new ManualTimeProvider(), MusicClock.ReferenceBpm).PhraseDuration;
            director.Tick(Silent(0d));
            director.Tick(Silent(phrase));
        }

        private static MixSnapshot FullA(double time)
        {
            return At(time, true, false, 1d, 0d, 1d, 0d);
        }

        private static MixSnapshot Silent(double time)
        {
            return At(time, false, false, 0d, 0d, 0d, 0d);
        }

        private static MixSnapshot FullB(double time)
        {
            return At(time, false, true, 0d, 1d, 0d, 1d);
        }

        private static MixSnapshot At(
            double time,
            bool deckA,
            bool deckB,
            double gainA,
            double gainB,
            double lowA,
            double lowB)
        {
            return new MixSnapshot(
                time,
                false,
                deckA,
                deckB,
                gainA,
                gainB,
                lowA,
                lowB,
                "track_neon_pulse",
                "track_afterhours",
                true);
        }
    }
}
