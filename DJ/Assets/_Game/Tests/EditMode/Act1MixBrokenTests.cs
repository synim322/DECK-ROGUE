using DeckRogue.Core.Music;
using DeckRogue.Core.Run;
using DeckRogue.Core.Scoring;
using DeckRogue.Core.Time;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    /// <summary>
    /// DJ-128. A phrase of Start with time left ends the night. A mix that leaves Start plays the clock.
    /// </summary>
    public sealed class Act1MixBrokenTests
    {
        [Test]
        public void HeardFlatMix_DoesNotDieAtOnePhrase()
        {
            int seed = SeedWithFirst(Act1ClubIds.NeonBasement);
            Act1RunDirector director = new Act1RunDirector(seed);
            double phrase = PhraseSeconds();
            director.BeginClub();
            Tick(director, FullA(0d));
            Tick(director, FullA(phrase));

            Act1Readout readout = director.Readout;
            Assert.AreEqual(RunPhase.Performing, readout.Phase);
            Assert.AreEqual(SetOutcome.InProgress, readout.Outcome);
            Assert.AreEqual("", readout.ReasonId);
            Assert.Greater(readout.RemainingSeconds, 0d);
        }

        [Test]
        public void Silence_DiesAfterOnePhrase_WithTimeLeft()
        {
            int seed = SeedWithFirst(Act1ClubIds.NeonBasement);
            Act1RunDirector director = new Act1RunDirector(seed);
            Assert.AreEqual(Act1ClubIds.NeonBasement, director.Readout.ClubId);
            double duration = director.Readout.RemainingSeconds;
            Assert.AreEqual(128d, duration, 1e-6d);

            double phrase = PhraseSeconds();
            director.BeginClub();
            Tick(director, Silent(0d));
            Tick(director, Silent(phrase));

            Act1Readout readout = director.Readout;
            Assert.AreEqual("mix_broken", Act1RunDirector.ReasonMixBroken);
            Assert.AreEqual(SetOutcome.Lose, readout.Outcome);
            Assert.AreEqual(Act1RunDirector.ReasonMixBroken, readout.ReasonId);
            Assert.AreEqual(RunPhase.FinalResult, readout.Phase);
            Assert.Greater(readout.RemainingSeconds, 0d);
            double elapsed = duration - readout.RemainingSeconds;
            Assert.AreEqual(phrase, elapsed, 1e-6d);
            Assert.Less(elapsed, duration * 0.5d);
            Assert.Less(readout.Hype, readout.TargetHype);
        }

        [Test]
        public void BuildingMix_PlaysOutTheClock()
        {
            int seed = SeedWithFirst(Act1ClubIds.NeonBasement);
            Act1RunDirector director = new Act1RunDirector(seed);
            double end = director.Readout.RemainingSeconds;
            double phrase = PhraseSeconds();
            director.BeginClub();
            Tick(director, FullA(0d));
            Tick(director, QuietBass(1d));
            Tick(director, QuietBass(3d));
            Tick(director, FullA(4d));
            for (double time = phrase; time <= end + 1e-9d; time += phrase)
                Tick(director, FullA(time));

            Act1Readout readout = director.Readout;
            Assert.AreNotEqual(Act1RunDirector.ReasonMixBroken, readout.ReasonId);
            Assert.AreEqual(0d, readout.RemainingSeconds, 1e-4d);
            Assert.AreEqual(SetOutcome.Win, readout.Outcome, readout.ReasonId + " hype=" + readout.Hype);
            Assert.AreEqual(RunPhase.Result, readout.Phase);
            Assert.AreEqual(Act1RunDirector.ReasonTargetMet, readout.ReasonId);
            Assert.GreaterOrEqual(readout.Hype, readout.TargetHype);
        }

        [Test]
        public void Pause_AcrossAPhrase_DoesNotBreakTheSet()
        {
            int seed = SeedWithFirst(Act1ClubIds.NeonBasement);
            Act1RunDirector director = new Act1RunDirector(seed);
            director.BeginClub();
            double duration = director.Readout.RemainingSeconds;
            double phrase = PhraseSeconds();

            Tick(director, FullA(0d));
            Tick(director, FullA(phrase - 1d));
            Assert.AreEqual(RunPhase.Performing, director.Readout.Phase);
            Assert.AreEqual(duration - (phrase - 1d), director.Readout.RemainingSeconds, 1e-6d);

            double pausedAt = (phrase - 1d) + (phrase * 3d);
            Tick(director, Paused(pausedAt));
            Assert.AreEqual(RunPhase.Performing, director.Readout.Phase);
            Assert.AreEqual(SetOutcome.InProgress, director.Readout.Outcome);
            Assert.AreEqual(duration - (phrase - 1d), director.Readout.RemainingSeconds, 1e-6d);

            Tick(director, FullA(pausedAt + 0.5d));
            Assert.AreEqual(RunPhase.Performing, director.Readout.Phase);
            Assert.AreEqual(SetOutcome.InProgress, director.Readout.Outcome);
            Assert.AreEqual("", director.Readout.ReasonId);
            Assert.AreEqual(duration - (phrase - 1d) - 0.5d, director.Readout.RemainingSeconds, 1e-6d);
        }

        private static double PhraseSeconds()
        {
            return new MusicClock(new ManualTimeProvider(), MusicClock.ReferenceBpm).PhraseDuration;
        }

        private static int SeedWithFirst(string clubId)
        {
            for (int seed = 0; seed < 256; seed++)
            {
                if (Act1Route.Build(seed)[0] == clubId)
                    return seed;
            }

            Assert.Fail("No seed starts with " + clubId);
            return 0;
        }

        private static void Tick(Act1RunDirector director, MixSnapshot snapshot)
        {
            director.Tick(snapshot);
        }

        private static MixSnapshot FullA(double time)
        {
            return At(time, false, true, false, 1d, 0d, 1d, 0d);
        }

        private static MixSnapshot Silent(double time)
        {
            return At(time, false, false, false, 0d, 0d, 0d, 0d);
        }

        private static MixSnapshot QuietBass(double time)
        {
            return At(time, false, true, false, 1d, 0d, 0d, 0d);
        }

        private static MixSnapshot Paused(double time)
        {
            return At(time, true, true, true, 0.8d, 0.8d, 0.8d, 0.8d);
        }

        private static MixSnapshot At(
            double time,
            bool paused,
            bool deckA,
            bool deckB,
            double gainA,
            double gainB,
            double lowA,
            double lowB)
        {
            return new MixSnapshot(
                time,
                paused,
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
