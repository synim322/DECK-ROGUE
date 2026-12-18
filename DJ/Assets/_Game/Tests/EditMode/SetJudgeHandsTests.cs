using DeckRogue.Core.Meta;
using DeckRogue.Core.Music;
using DeckRogue.Core.Scoring;
using DeckRogue.Core.Time;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class SetJudgeHandsTests
    {
        [Test]
        public void UnboundJudge_FilterPhrase_Pays()
        {
            SetJudge judge = Judge();
            Assert.IsTrue(judge.ApplyEvent(ScoreEvent.FilterPhrase(2), out ScoreChange change));
            Assert.AreEqual(4d, change.HypeDelta, 1e-9d);
            Assert.AreEqual(HypeSystem.StartingHype + 4d, judge.Hype, 1e-9d);
        }

        [Test]
        public void StarterKit_RefusesKnobGestures_AndKeepsStartingHype()
        {
            SetJudge judge = Bound(DeckKit.For(DeckCatalog.StarterId));
            AssertRefused(judge, ScoreEvent.FilterPhrase(2));
            AssertRefused(judge, ScoreEvent.StemPunch(5));
            AssertRefused(judge, ScoreEvent.LineLift(2, 0));
            AssertRefused(judge, ScoreEvent.LoopSnap(6, 4));
            AssertRefused(judge, ScoreEvent.CueHonor(1));
            AssertRefused(judge, ScoreEvent.PrepBonus("transition-0-0-1"));
            AssertRefused(judge, ScoreEvent.Clean(1, 0, 1, true));
            Assert.AreEqual(HypeSystem.StartingHype, judge.Hype, 1e-9d);
            Assert.AreEqual(0d, judge.Reputation, 1e-9d);
            Assert.AreEqual(1, judge.Combo);
            Assert.AreEqual(0, judge.CheerIntensity);
        }

        [Test]
        public void StarterKit_SmoothClean_PaysEight()
        {
            SetJudge judge = Bound(DeckKit.For(DeckCatalog.StarterId));
            Assert.IsTrue(judge.ApplyEvent(ScoreEvent.Clean(0, 0, 1, false), out ScoreChange change));
            Assert.AreEqual(8d, change.HypeDelta, 1e-9d);
            Assert.AreEqual(HypeSystem.StartingHype + 8d, judge.Hype, 1e-9d);
        }

        [Test]
        public void StarterKit_PaysGesturesThatNeedNoKnob()
        {
            SetJudge judge = Bound(DeckKit.For(DeckCatalog.StarterId));
            AssertPays(judge, ScoreEvent.Clean(0, 0, 1, false), 8d);
            AssertPays(judge, ScoreEvent.Drop(4), 12d);
            AssertPays(judge, ScoreEvent.Bass(0), -6d);
            AssertPays(judge, ScoreEvent.BassHandoff(1), 3d);
            AssertPays(judge, ScoreEvent.PhraseStart(1, 0), 2d);
            AssertPays(judge, ScoreEvent.Miss(2), 0d);
            AssertPays(judge, ScoreEvent.Fuss(2), -4d);
            AssertPays(judge, ScoreEvent.Decay(3), -2d);
            AssertPays(judge, ScoreEvent.Stale(6), -4d);
            AssertPays(judge, ScoreEvent.DeadAir(4), -5d);
            AssertPays(judge, ScoreEvent.Late(1), -3d);
            AssertPays(judge, ScoreEvent.HotSwap(5), -4d);
        }

        [Test]
        public void FilterKit_PaysFilterPhrase_RefusesStemPunch()
        {
            SetJudge judge = Bound(DeckKit.For(DeckCatalog.FilterId));
            AssertPays(judge, ScoreEvent.FilterPhrase(2), 4d);
            AssertRefused(judge, ScoreEvent.StemPunch(5));
        }

        [Test]
        public void FilterAndStems_PayBoth_LoopSnapDoesNot()
        {
            DeckKit kit = DeckKit.Union(
                DeckKit.For(DeckCatalog.FilterId),
                DeckKit.For(DeckCatalog.StemsId));
            SetJudge judge = Bound(kit);
            AssertPays(judge, ScoreEvent.FilterPhrase(2), 4d);
            AssertPays(judge, ScoreEvent.StemPunch(5), 3d);
            AssertRefused(judge, ScoreEvent.LoopSnap(6, 4));
        }

        [Test]
        public void HardCutKit_PaysHardCut_RefusesFilterPhrase()
        {
            SetJudge judge = Bound(DeckKit.For(DeckCatalog.HardCutId));
            AssertPays(judge, ScoreEvent.Clean(0, 0, 1, true), 8d);
            AssertRefused(judge, ScoreEvent.FilterPhrase(2));
        }

        [Test]
        public void RefusedFilterPhrase_StaysSpent_AfterFilterKit()
        {
            SetJudge judge = Bound(DeckKit.For(DeckCatalog.StarterId));
            ScoreEvent spent = ScoreEvent.FilterPhrase(2);
            AssertRefused(judge, spent);
            Assert.AreEqual(HypeSystem.StartingHype, judge.Hype, 1e-9d);

            judge.BindHands(DeckKit.For(DeckCatalog.FilterId));
            AssertRefused(judge, spent);
            Assert.AreEqual(HypeSystem.StartingHype, judge.Hype, 1e-9d);

            AssertPays(judge, ScoreEvent.FilterPhrase(3), 4d);
        }

        private static void AssertPays(SetJudge judge, ScoreEvent scoreEvent, double hypeDelta)
        {
            double before = judge.Hype;
            Assert.IsTrue(judge.ApplyEvent(scoreEvent, out ScoreChange change));
            Assert.AreEqual(hypeDelta, change.HypeDelta, 1e-9d);
            Assert.AreEqual(before + hypeDelta, judge.Hype, 1e-9d);
        }

        private static void AssertRefused(SetJudge judge, ScoreEvent scoreEvent)
        {
            double before = judge.Hype;
            Assert.IsFalse(judge.ApplyEvent(scoreEvent, out ScoreChange change));
            Assert.AreEqual(default(ScoreChange), change);
            Assert.AreEqual(before, judge.Hype, 1e-9d);
        }

        private static SetJudge Bound(DeckKit kit)
        {
            SetJudge judge = Judge();
            judge.BindHands(kit);
            return judge;
        }

        private static SetJudge Judge()
        {
            var time = new ManualTimeProvider();
            var clock = new MusicClock(time, 120d, 0d, 0d);
            return new SetJudge(clock);
        }
    }
}
