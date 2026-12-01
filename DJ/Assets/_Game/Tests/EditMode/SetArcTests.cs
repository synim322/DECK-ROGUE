using DeckRogue.Core.Music;
using DeckRogue.Core.Scoring;
using DeckRogue.Core.Time;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    /// <summary>
    /// DJ-126. Rise, flat loop, two-beat clash, pause. 120 BPM, bar = 2s.
    /// </summary>
    public sealed class SetArcTests
    {
        private readonly ScoreChange[] _changes = new ScoreChange[8];

        [Test]
        public void RisingMix_ReachesBlowout_BeforeSixtyFourBars()
        {
            MusicClock clock = Clock();
            double bar = clock.BarDuration;
            double end = bar * 64d;
            SetArc arc = new SetArc(clock);

            FeedRise(arc, 0d, bar, bar * 2d);
            Assert.AreEqual(SetArcPhase.Gather, arc.Phase);
            FeedRise(arc, bar * 3d, bar * 4d, bar * 5d);

            Assert.AreEqual(SetArcPhase.Blowout, arc.Phase);
            Assert.Less(bar * 5d, end);

            SetJudge judge = new SetJudge(Clock());
            FeedRise(judge, 0d, bar, bar * 2d);
            Assert.AreEqual(SetArcPhase.Gather, judge.Phase);
            FeedRise(judge, bar * 3d, bar * 4d, bar * 5d);
            Assert.AreEqual(SetArcPhase.Blowout, judge.Phase);
            Assert.Less(bar * 5d, end);
        }

        [Test]
        public void FlatFullLoop_BothLowsHot_StaysShortOfBlowout()
        {
            MusicClock clock = Clock();
            double bar = clock.BarDuration;
            SetArc arc = new SetArc(clock);

            for (int i = 0; i <= 64; i++)
                arc.Advance(Flat(i * bar));

            Assert.IsTrue(arc.Phase == SetArcPhase.Start || arc.Phase == SetArcPhase.Gather);
        }

        [Test]
        public void BassConflict_TwoBeats_RollsTheArcBack()
        {
            MusicClock clock = Clock();
            double bar = clock.BarDuration;
            SetArc arc = new SetArc(clock);
            FeedRise(arc, 0d, bar, bar * 2d);
            FeedRise(arc, bar * 3d, bar * 4d, bar * 5d);
            Assert.AreEqual(SetArcPhase.Blowout, arc.Phase);

            double at = bar * 6d;
            arc.Advance(Center(at));
            Assert.AreEqual(SetArcPhase.Blowout, arc.Phase);

            arc.Advance(Center(at + clock.BeatDuration * 2d));
            Assert.AreEqual(SetArcPhase.Gather, arc.Phase);
        }

        [Test]
        public void Pause_DoesNotMoveThePhase()
        {
            MusicClock clock = Clock();
            AssertPauseHolds(new SetArc(clock), clock);

            SetJudge judge = new SetJudge(Clock());
            AssertPauseHolds(judge, clock);
        }

        private void AssertPauseHolds(SetArc arc, MusicClock clock)
        {
            double bar = clock.BarDuration;
            FeedRise(arc, 0d, bar, bar * 2d);
            FeedRiseArm(arc, bar * 3d, bar * 4d);
            Assert.AreEqual(SetArcPhase.Gather, arc.Phase);

            arc.Advance(Silent(bar * 5d, true));
            arc.Advance(Silent(bar * 6d, true));
            Assert.AreEqual(SetArcPhase.Gather, arc.Phase);

            arc.Advance(EndA(bar * 8d, 1d, false));
            Assert.AreEqual(SetArcPhase.Gather, arc.Phase);
        }

        private void AssertPauseHolds(SetJudge judge, MusicClock clock)
        {
            double bar = clock.BarDuration;
            FeedRise(judge, 0d, bar, bar * 2d);
            FeedRiseArm(judge, bar * 3d, bar * 4d);
            Assert.AreEqual(SetArcPhase.Gather, judge.Phase);

            judge.Observe(Silent(bar * 5d, true), _changes);
            judge.Observe(Silent(bar * 6d, true), _changes);
            Assert.AreEqual(SetArcPhase.Gather, judge.Phase);

            judge.Observe(EndA(bar * 8d, 1d, false), _changes);
            Assert.AreEqual(SetArcPhase.Gather, judge.Phase);
        }

        [Test]
        public void Rise_SetsArcMotion_StillOneAtBlowout_FlatSampleIsZero()
        {
            MusicClock clock = Clock();
            double bar = clock.BarDuration;
            SetJudge judge = new SetJudge(clock);

            FeedRise(judge, 0d, bar, bar * 2d);
            Assert.AreEqual(1, judge.ArcMotion);
            Assert.AreEqual(SetArcPhase.Gather, judge.Phase);

            FeedRise(judge, bar * 3d, bar * 4d, bar * 5d);
            Assert.AreEqual(SetArcPhase.Blowout, judge.Phase);

            FeedRise(judge, bar * 6d, bar * 7d, bar * 8d);
            Assert.AreEqual(SetArcPhase.Blowout, judge.Phase);
            Assert.AreEqual(1, judge.ArcMotion);

            judge.Observe(Flat(bar * 9d), _changes);
            Assert.AreEqual(0, judge.ArcMotion);
            Assert.AreEqual(SetArcPhase.Blowout, judge.Phase);
        }

        private static void FeedRise(SetArc arc, double killAt, double stillKilledAt, double releaseAt)
        {
            arc.Advance(EndA(killAt, 0d, false));
            arc.Advance(EndA(stillKilledAt, 0d, false));
            arc.Advance(EndA(releaseAt, 1d, false));
        }

        private void FeedRise(SetJudge judge, double killAt, double stillKilledAt, double releaseAt)
        {
            judge.Observe(EndA(killAt, 0d, false), _changes);
            judge.Observe(EndA(stillKilledAt, 0d, false), _changes);
            judge.Observe(EndA(releaseAt, 1d, false), _changes);
        }

        private static void FeedRiseArm(SetArc arc, double killAt, double stillKilledAt)
        {
            arc.Advance(EndA(killAt, 0d, false));
            arc.Advance(EndA(stillKilledAt, 0d, false));
        }

        private void FeedRiseArm(SetJudge judge, double killAt, double stillKilledAt)
        {
            judge.Observe(EndA(killAt, 0d, false), _changes);
            judge.Observe(EndA(stillKilledAt, 0d, false), _changes);
        }

        private static MusicClock Clock()
        {
            return new MusicClock(new ManualTimeProvider(), 120d, 0d, 0d);
        }

        /// <summary>Fader on A, other gain at 0. Bass kill is low 0 with the gain left up.</summary>
        private static MixSnapshot EndA(double time, double low, bool paused)
        {
            return new MixSnapshot(
                time,
                paused,
                true,
                false,
                1d,
                0d,
                low,
                0d,
                "track_neon_pulse",
                "track_afterhours",
                true);
        }

        /// <summary>One full loop, fader parked on A. Both low stems are hot; B is not up.</summary>
        private static MixSnapshot Flat(double time)
        {
            return new MixSnapshot(
                time,
                false,
                true,
                false,
                1d,
                0d,
                1d,
                1d,
                "track_neon_pulse",
                "track_afterhours",
                true);
        }

        /// <summary>Crossfader center. Both decks up, both lows around 0.71.</summary>
        private static MixSnapshot Center(double time)
        {
            return new MixSnapshot(
                time,
                false,
                true,
                true,
                0.71d,
                0.71d,
                0.71d,
                0.71d,
                "track_neon_pulse",
                "track_afterhours",
                true);
        }

        private static MixSnapshot Silent(double time, bool paused)
        {
            return new MixSnapshot(
                time,
                paused,
                false,
                false,
                0d,
                0d,
                0d,
                0d,
                "track_neon_pulse",
                "track_afterhours",
                true);
        }
    }
}
