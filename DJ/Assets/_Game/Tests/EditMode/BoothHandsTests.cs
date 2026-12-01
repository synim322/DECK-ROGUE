using DeckRogue.Core.Audio;
using DeckRogue.Core.Meta;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class BoothHandsTests
    {
        [Test]
        public void Fresh_MatchesMixerDefaults_WithOpenFilter_BassOn_EmptyDecks()
        {
            BoothHands hands = BoothHands.Fresh();
            var mixer = new DeckMixer();

            Assert.AreEqual(mixer.Crossfader, hands.Crossfader, 1e-9d);
            Assert.AreEqual(BoothHands.DefaultCrossfader, hands.Crossfader, 1e-9d);
            Assert.AreEqual(0d, hands.Crossfader, 1e-9d);
            Assert.AreEqual(mixer.FilterAmount(DeckId.A), hands.Filter, 1e-9d);
            Assert.AreEqual(mixer.FilterAmount(DeckId.B), hands.Filter, 1e-9d);
            Assert.AreEqual(BoothHands.OpenFilter, hands.Filter, 1e-9d);
            Assert.AreEqual(0d, hands.Filter, 1e-9d);
            Assert.IsFalse(mixer.IsBassKilled(DeckId.A));
            Assert.IsFalse(mixer.IsBassKilled(DeckId.B));
            Assert.IsTrue(hands.BassOn);
            Assert.AreEqual("", hands.TrackA);
            Assert.AreEqual("", hands.TrackB);
        }

        [Test]
        public void OwnsKnob_FilterDeck_AllowsOnlyFilter()
        {
            Assert.IsTrue(BoothHands.OwnsKnob(DeckCatalog.FilterId, BoothHands.FilterKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.FilterId, BoothHands.StemsKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.FilterId, BoothHands.LoopKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.FilterId, BoothHands.CueKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.FilterId, BoothHands.HardCutKnob));
        }

        [Test]
        public void OwnsKnob_EachDeckAddsItsOwnExtra()
        {
            Assert.IsTrue(BoothHands.OwnsKnob(DeckCatalog.StemsId, BoothHands.StemsKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.StemsId, BoothHands.FilterKnob));
            Assert.IsTrue(BoothHands.OwnsKnob(DeckCatalog.LoopId, BoothHands.LoopKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.LoopId, BoothHands.CueKnob));
            Assert.IsTrue(BoothHands.OwnsKnob(DeckCatalog.CueId, BoothHands.CueKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.CueId, BoothHands.HardCutKnob));
            Assert.IsTrue(BoothHands.OwnsKnob(DeckCatalog.HardCutId, BoothHands.HardCutKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.HardCutId, BoothHands.FilterKnob));
        }

        [Test]
        public void OwnsKnob_StarterAndUnknown_AllowNothing()
        {
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.StarterId, BoothHands.FilterKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.StarterId, BoothHands.HardCutKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.SpareLeashId, BoothHands.FilterKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(null, BoothHands.FilterKnob));
            Assert.IsFalse(BoothHands.OwnsKnob("", BoothHands.StemsKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.FilterId, null));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.FilterId, ""));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.FilterId, DeckCatalog.FilterId));
            Assert.IsFalse(BoothHands.OwnsKnob(DeckCatalog.FilterId, "FilterPhrase"));
        }

        [Test]
        public void OwnsKnob_StackedKit_AllowsOwnedLayersOnly()
        {
            string[] filterAndStems = new string[] { DeckCatalog.FilterId, DeckCatalog.StemsId };
            DeckKit both = DeckKit.Stacked(filterAndStems);
            Assert.IsTrue(BoothHands.OwnsKnob(both, BoothHands.FilterKnob));
            Assert.IsTrue(BoothHands.OwnsKnob(both, BoothHands.StemsKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(both, BoothHands.LoopKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(both, BoothHands.CueKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(both, BoothHands.HardCutKnob));

            string[] hardOnly = new string[] { DeckCatalog.HardCutId };
            DeckKit hard = DeckKit.Stacked(hardOnly);
            Assert.IsTrue(BoothHands.OwnsKnob(hard, BoothHands.HardCutKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(hard, BoothHands.FilterKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(hard, BoothHands.StemsKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(hard, BoothHands.LoopKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(hard, BoothHands.CueKnob));

            DeckKit empty = default(DeckKit);
            Assert.IsFalse(BoothHands.OwnsKnob(empty, BoothHands.FilterKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(empty, BoothHands.StemsKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(empty, BoothHands.LoopKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(empty, BoothHands.CueKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(empty, BoothHands.HardCutKnob));
            Assert.IsFalse(BoothHands.OwnsKnob(both, null));
            Assert.IsFalse(BoothHands.OwnsKnob(both, ""));
            Assert.IsFalse(BoothHands.OwnsKnob(both, DeckCatalog.FilterId));
            Assert.IsFalse(BoothHands.OwnsKnob(hard, DeckCatalog.HardCutId));
        }
    }
}
