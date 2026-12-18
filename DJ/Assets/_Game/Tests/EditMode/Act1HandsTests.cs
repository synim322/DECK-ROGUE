using DeckRogue.Core.Meta;
using DeckRogue.Core.Run;
using DeckRogue.Core.Scoring;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class Act1HandsTests
    {
        [Test]
        public void Unbound_CueHonor_StillApplies()
        {
            Act1RunDirector director = new Act1RunDirector(4);
            Assert.AreEqual(
                Act1RunDirector.OpeningHype(director.CurrentClub, 0),
                director.Readout.Hype,
                1e-9d);

            director.BeginClub();
            double hypeBefore = director.Readout.Hype;
            int applied = director.ApplyDeckReactions(FullA(0d), CueHonor());
            Assert.Greater(applied, 0);
            Assert.Greater(director.Readout.Hype, hypeBefore);
        }

        [Test]
        public void StarterKit_CueHonor_DoesNotApply()
        {
            Act1RunDirector director = new Act1RunDirector(4);
            director.BeginClub();
            director.BindHands(DeckKit.For(DeckCatalog.StarterId));

            double hypeBefore = director.Readout.Hype;
            Assert.AreEqual(0, director.ApplyDeckReactions(FullA(0d), CueHonor()));
            Assert.AreEqual(hypeBefore, director.Readout.Hype, 1e-9d);
        }

        [Test]
        public void CueKit_CueHonor_Applies()
        {
            Act1RunDirector director = new Act1RunDirector(9);
            director.BindHands(DeckKit.For(DeckCatalog.CueId));
            director.BeginClub();

            double hypeBefore = director.Readout.Hype;
            int applied = director.ApplyDeckReactions(FullA(0d), CueHonor());
            Assert.Greater(applied, 0);
            Assert.Greater(director.Readout.Hype, hypeBefore);
        }

        [Test]
        public void StarterKit_SurvivesReset()
        {
            Act1RunDirector director = new Act1RunDirector(4);
            director.BindHands(DeckKit.For(DeckCatalog.StarterId));
            director.Reset(11);
            director.BeginClub();

            double hypeBefore = director.Readout.Hype;
            Assert.AreEqual(0, director.ApplyDeckReactions(FullA(0d), CueHonor()));
            Assert.AreEqual(hypeBefore, director.Readout.Hype, 1e-9d);
        }

        [Test]
        public void CueFeedback_OnlyForNewlyAwardedEvents()
        {
            var director = new Act1RunDirector(9);
            director.BindHands(DeckKit.For(DeckCatalog.CueId));
            director.BeginClub();
            Assert.AreEqual(1, director.ApplyDeckReactions(FullA(0d), CueHonor(), out bool honored, out bool prepped));
            Assert.IsTrue(honored);
            Assert.IsFalse(prepped);
            Assert.AreEqual(0, director.ApplyDeckReactions(FullA(0d), CueHonor(), out honored, out prepped));
            Assert.IsFalse(honored);
            Assert.IsFalse(prepped);
        }

        [Test]
        public void LockedCue_CannotTriggerCrowdFeedback()
        {
            var director = new Act1RunDirector(9);
            director.BindHands(DeckKit.For(DeckCatalog.StarterId));
            director.BeginClub();
            Assert.AreEqual(0, director.ApplyDeckReactions(FullA(0d), CueHonor(), out bool honored, out bool prepped));
            Assert.IsFalse(honored);
            Assert.IsFalse(prepped);
        }

        private static DeckReactionCues CueHonor()
        {
            return new DeckReactionCues(
                0,
                11,
                isCueReadyB: true,
                requestActive: true,
                requestSatisfied: true,
                deadAir: false,
                hotSwapFumble: false,
                cleanPrepEligible: false,
                transitionEventId: "");
        }

        private static MixSnapshot FullA(double time)
        {
            return new MixSnapshot(
                time,
                false,
                true,
                false,
                1d,
                0d,
                1d,
                0d,
                "track_neon_pulse",
                "track_afterhours",
                true);
        }
    }
}
