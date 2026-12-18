using System.Collections.Generic;
using NUnit.Framework;
using DeckRogue.Core.Audio;
using DeckRogue.Core.Meta;
using DeckRogue.Core.Run;
using DeckRogue.Core.Scoring;
using DeckRogue.Core.Save;

namespace DeckRogue.Core.Tests
{
    [TestFixture]
    public sealed class LiveFloorTests
    {
        private static MixSnapshot Record(string id, double filter = 0d, bool fit = true,
            double gain = 1d, double low = 1d, double perc = 1d, double music = 1d)
        {
            return new MixSnapshot(0d, false, true, false, gain, 0d, low, 0d, id, "", fit,
                filter, 0d, perc, 1d, music, 1d);
        }

        [Test]
        public void All28RewardRecordsHaveShownConditionalPerks_StartersAreUnchanged()
        {
            var kinds = new HashSet<FloorResponse.Perk>();
            int count = 0;
            foreach (TrackDefinition t in TrackLibrary.CreateAct1Playable().Tracks)
            {
                if (RewardBody.ForTrack(t.Id) == RewardBody.Kind.None) continue;
                Assert.AreNotEqual(FloorResponse.Perk.None, FloorResponse.Pressing(t.Id), t.Id);
                Assert.IsNotEmpty(FloorResponse.CardLine(t.Id), t.Id);
                kinds.Add(FloorResponse.Pressing(t.Id));
                count++;
            }
            Assert.AreEqual(28, count);
            Assert.AreEqual(7, kinds.Count);
            Assert.IsEmpty(FloorResponse.CardLine("track_afterhours"));
        }

        [Test]
        public void PressingChangesAChoice_NotTheWholeCrate_NotTheSilentDeck()
        {
            var f = new FloorResponse();
            var drop = ScoreEvent.Drop(1);
            Assert.AreEqual(12d, f.Hear(drop, Record("track_foundry_drop", gain: 0d), 0, 0, out _).HypeDelta);
            Assert.AreEqual(12d, f.Hear(drop, Record("track_afterhours"), 0, 0, out _).HypeDelta);
            Assert.AreEqual(15d, f.Hear(drop, Record("track_foundry_drop"), 0, 0, out var first).HypeDelta);
            Assert.AreEqual(FloorResponse.Voice.Pressing, first);
            // Swapping to another bass record cannot recharge the same phrase.
            Assert.AreEqual(12d, f.Hear(ScoreEvent.Drop(2), Record("track_siren_sub"), 0, 0, out _).HypeDelta);
            Assert.AreEqual(15d, f.Hear(ScoreEvent.Drop(9), Record("track_siren_sub"), 1, 0, out _).HypeDelta);
        }

        [Test]
        public void RepeatedSameRecordAndTimbreWearsOut_NewSoundAndMatchingTasteAreHeard()
        {
            var f = new FloorResponse();
            var beat = ScoreEvent.Drop(1);
            var usual = Record("track_afterhours");
            Assert.AreEqual(12d, f.Hear(beat, usual, 0, 5, out _).HypeDelta);
            Assert.AreEqual(3d, f.Hear(beat, usual, 1, 5, out var familiar).HypeDelta);
            Assert.AreEqual(FloorResponse.Voice.Familiar, familiar);
            Assert.AreEqual(0d, f.Hear(beat, usual, 2, 5, out var worn).HypeDelta);
            Assert.AreEqual(FloorResponse.Voice.Worn, worn);
            Assert.AreEqual(14d, f.Hear(beat, Record("track_afterhours", filter: 0.9d), 3, 5, out _).HypeDelta);
            Assert.AreEqual(12d, f.Hear(beat, Record("track_afterhours", fit: false), 7, 5, out _).HypeDelta);
        }

        [Test]
        public void MidSetResumeRemembersRecentGesturesAndPhraseCharge_WithNewAudioClock()
        {
            var f = new FloorResponse();
            f.Hear(ScoreEvent.Drop(1), Record("track_foundry_drop"), 96, 7, out _);
            f.Hear(ScoreEvent.Drop(2), Record("track_foundry_drop"), 96, 7, out _);
            var copy = new FloorResponse();
            copy.Restore(f.Capture(96));
            Assert.AreEqual(0d, copy.Hear(ScoreEvent.Drop(3), Record("track_foundry_drop"), 0, 7, out _).HypeDelta);
            Assert.AreEqual(12d, copy.Hear(ScoreEvent.Drop(4), Record("track_siren_sub"), 0, 7, out _).HypeDelta);
            Assert.AreEqual(15d, copy.Hear(ScoreEvent.Drop(5), Record("track_foundry_drop"), 4, 7, out _).HypeDelta);
        }

        [Test]
        public void ShopRecommendsNextAudibleLayerButLetsYouSpecialize_AndGrandfathersTheOldFinalDeck()
        {
            var doc = SaveGameDocument.CreateDefault();
            var profile = new MetaProfile(doc);
            doc.MetaCoins = 2000;
            Assert.AreEqual(DeckCatalog.FilterId, profile.NextBoothLayer());
            Assert.IsFalse(profile.TryPurchase(DeckCatalog.HardCutId)); // not a day-one shortcut
            Assert.IsTrue(profile.TryPurchase(DeckCatalog.LoopId));    // specialization is allowed
            Assert.AreEqual(DeckCatalog.FilterId, profile.NextBoothLayer());
            Assert.IsTrue(profile.EquippedKit.Loop);
            Assert.IsTrue(profile.TryPurchase(DeckCatalog.FilterId));
            Assert.AreEqual(DeckCatalog.StemsId, profile.NextBoothLayer());
            Assert.IsTrue(profile.TryPurchase(DeckCatalog.StemsId));
            Assert.AreEqual(DeckCatalog.CueId, profile.NextBoothLayer());
            Assert.IsTrue(profile.TryPurchase(DeckCatalog.CueId));
            Assert.AreEqual(DeckCatalog.HardCutId, profile.NextBoothLayer());
            Assert.IsTrue(profile.TryPurchase(DeckCatalog.HardCutId));
            Assert.IsEmpty(profile.NextBoothLayer());
            var legacy = SaveGameDocument.CreateDefault();
            legacy.OwnedDeckIds.Add(DeckCatalog.HardCutId);
            Assert.IsEmpty(new MetaProfile(legacy).NextBoothLayer());
        }

        [Test]
        public void OneFrameFilterFlickCannotResetFloorMemory()
        {
            var f = new FloorResponse();
            MixSnapshot S(double t, double filter) => new MixSnapshot(t,false,true,false,1,0,1,0,
                "track_afterhours","",true,filter,0,1,1,1,1);
            var e = ScoreEvent.Drop(1);
            f.Listen(S(0,0),0.5d);
            f.Hear(e,S(0,0),0,5,out _);
            f.Hear(e,S(1,0),1,5,out _);
            f.Listen(S(2,0.9d),0.5d);
            Assert.AreEqual(0d, f.Hear(e,S(2,0.9d),2,5,out _).HypeDelta);
            f.Listen(S(2.3d,0.9d),0.5d);
            Assert.AreEqual(14d, f.Hear(e,S(2.3d,0.9d),2,5,out _).HypeDelta);
        }

        [Test]
        public void KnifeActuallyChopsOnlyIncomingTopsWithDrySub_DoesNotMutateTrimOrRetrigger()
        {
            var mixer = new DeckMixer();
            mixer.TryApply(MixerCommand.MusicGain(1, DeckId.B, 0.6d));
            mixer.TriggerCut(DeckId.B, 5d, 0.5d);
            Assert.AreEqual(0.6d, mixer.ProgramTrim(DeckId.B, StemId.Music, 5d), 1e-8);
            Assert.AreEqual(0.072d, mixer.ProgramTrim(DeckId.B, StemId.Music, 5.15d), 1e-8);
            Assert.AreEqual(1d, mixer.ProgramTrim(DeckId.B, StemId.Low, 5.15d));
            Assert.AreEqual(1d, mixer.ProgramTrim(DeckId.A, StemId.Perc, 5.15d));
            Assert.AreEqual(0.6d, mixer.ProgramTrim(DeckId.B, StemId.Music, 5.30d), 1e-8);
            mixer.TriggerCut(DeckId.B, 5.34d, 0.5d);
            Assert.AreEqual(0.21d, mixer.ProgramTrim(DeckId.B, StemId.Music, 5.42d), 1e-8);
            Assert.AreEqual(0.6d, mixer.ProgramTrim(DeckId.B, StemId.Music, 5.51d), 1e-8);
            Assert.AreEqual(0.6d, mixer.MusicTrim(DeckId.B), 1e-8);
        }

        [Test]
        public void UnscoredMixerMovesBendTheHeardProgram_NotTheIdlePlatter()
        {
            var mixer = new DeckMixer();
            var initial = mixer.DescribeProgram(true, true, 0);
            Assert.AreEqual(-1d, initial.Balance, 1e-5d);
            mixer.TryApply(MixerCommand.Filter(1, DeckId.B, 1d));
            Assert.AreEqual(initial.Perc, mixer.DescribeProgram(true, true, 1d).Perc);
            mixer.TryApply(MixerCommand.Filter(2, DeckId.A, 1d));
            var swept = mixer.DescribeProgram(true, true, 1d);
            Assert.Less(swept.Perc, 0.11d);
            Assert.Greater(swept.Bass, 0.8d);
            Assert.AreEqual(0d, mixer.DescribeProgram(false, false, 1d).Level);
        }

        private static Act1RunDirector AtStop(int stop, int seed = 0)
        {
            var run = new Act1RunDirector(seed);
            RunCheckpoint cp = run.CaptureCheckpoint();
            cp.ClubIndex = stop;
            cp.Hype = Act1ClubDefinition.Require(run.Route[stop]).InitialHype;
            Assert.IsTrue(run.TryRestore(cp));
            run.BindHands(DeckKit.Stacked(new[] { DeckCatalog.StarterId }));
            return run;
        }

        [TestCase(0)]
        [TestCase(17)]
        public void ShuffleStillRaisesEveryTarget_AndStarterCanClearAllThreeBosses(int seed)
        {
            double previous = 0d;
            for (int i = 0; i < 12; i++)
            {
                var run = AtStop(i, seed);
                Assert.Greater(run.CurrentClub.TargetHype, previous);
                previous = run.CurrentClub.TargetHype;
                if (!run.CurrentClub.IsBoss) continue;
                // Throne is bass discipline, not another required drop.
                LiveMixReplay.Set(run, run.CurrentClub.DurationBars * 2d, i != 7);
                Assert.AreEqual(SetOutcome.Win, run.Readout.Outcome,
                    run.CurrentClub.Id + " · " + run.Readout.ReasonId + " · " + run.Readout.Hype);
            }
        }

        [Test]
        public void EarlyPeakIsNotTheFinale_NoLateDropFailsDespiteGoodHypeAndTaste()
        {
            var run = AtStop(11);
            LiveMixReplay.Set(run, run.CurrentClub.DurationBars * 2d, lateDrop: false);
            Assert.GreaterOrEqual(run.Readout.Hype, run.CurrentClub.TargetHype);
            Assert.Greater(run.TasteMoves, 0);
            Assert.AreEqual(Act1RunDirector.ReasonFestivalSurge, run.Readout.ReasonId);
        }

        [Test]
        public void IdenticalABHardCutsAloneCannotCarryAnActThreeVenue()
        {
            var run = AtStop(10);
            run.BindHands(DeckKit.Stacked(new[] { DeckCatalog.HardCutId }));
            run.BeginClub();
            for (int tick = 0; tick <= run.CurrentClub.DurationBars * 8; tick++)
            {
                double time = tick * 0.25d;
                bool b = ((int)(time / 16d) & 1) != 0;
                run.Tick(new MixSnapshot(time, false, !b, b, b ? 0d : 1d, b ? 1d : 0d,
                    b ? 0d : 1d, b ? 1d : 0d, "track_neon_pulse", "track_afterhours", false));
            }
            Assert.AreEqual(SetOutcome.Lose, run.Readout.Outcome);
            Assert.Less(run.Readout.Hype, run.CurrentClub.TargetHype);
        }
    }
}
