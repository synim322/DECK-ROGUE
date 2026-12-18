using System;
using DeckRogue.Core.Audio;
using DeckRogue.Core.Meta;
using DeckRogue.Core.Run;
using DeckRogue.Core.Save;
using DeckRogue.Core.Scoring;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    [TestFixture]
    public sealed class ConsoleExperienceTests
    {
        private const double Epsilon = 1e-8d;

        private static DeckMixer At(string id, double pos = 0.5d)
        {
            var mixer = new DeckMixer { Circuit = ConsoleVoice.For(id) };
            Assert.IsTrue(mixer.TryApply(MixerCommand.Crossfader(1, pos)));
            return mixer;
        }

        [Test]
        public void AllVoicesHaveSeparateHeardShapes_AndEarCannotHideAJammedLow()
        {
            var dry = At(DeckCatalog.StarterId).DescribeProgram(true, true, 0d);
            Assert.AreEqual(Math.Sqrt(0.5d), dry.A.Gain, Epsilon);
            Assert.AreEqual(0d, dry.A.Filter);

            var cut = At(DeckCatalog.FilterId).DescribeProgram(true, true, 0d);
            Assert.Greater(cut.A.Filter, 0.4d);
            Assert.Less(cut.Perc, 0.58d);
            Assert.Less(cut.A.Perc, 0.73d);
            Assert.Less(cut.B.Music, 0.74d);
            Assert.AreEqual(dry.A.AudibleLow, cut.A.AudibleLow, Epsilon);

            var strips = At(DeckCatalog.StemsId).DescribeProgram(true, true, 0d);
            Assert.Greater(strips.A.Perc - strips.A.Music, 0.5d);
            Assert.Greater(strips.B.Music - strips.B.Perc, 0.5d);
            Assert.AreEqual(dry.B.AudibleLow, strips.B.AudibleLow, Epsilon);

            var latch = At(DeckCatalog.LoopId);
            Assert.AreEqual(1d, latch.DescribeProgram(true, true, 5d, false, false, 0.6d).A.Perc);
            Assert.AreEqual(1d, latch.DescribeProgram(true, true, 5d, true, false, 0.1d).A.Perc);
            var pulse = latch.DescribeProgram(true, true, 5d, true, false, 0.6d);
            Assert.Less(pulse.A.Music, 0.3d);
            Assert.AreEqual(1d, pulse.B.Music);
            Assert.AreEqual(dry.A.AudibleLow, pulse.A.AudibleLow, Epsilon);

            var ear = At(DeckCatalog.CueId).DescribeProgram(true, true, 0d);
            Assert.Less(ear.Level, dry.Level - 0.25d);
            Assert.Greater(ear.A.AudibleLow, BassConflictDetector.Threshold);
            Assert.Greater(ear.B.AudibleLow, BassConflictDetector.Threshold);

            var ordinaryThrow = At(DeckCatalog.StarterId, 0.35d).DescribeProgram(true, true, 0d);
            var sharp = At(DeckCatalog.HardCutId, 0.35d).DescribeProgram(true, true, 0d);
            Assert.Greater(sharp.A.Gain, ordinaryThrow.A.Gain);
            Assert.Less(sharp.B.Gain, ordinaryThrow.B.Gain - 0.15d);
        }

        [TestCase(DeckCatalog.FilterId)]
        [TestCase(DeckCatalog.StemsId)]
        [TestCase(DeckCatalog.LoopId)]
        [TestCase(DeckCatalog.CueId)]
        [TestCase(DeckCatalog.HardCutId)]
        public void MissingOrMutedSecondBusIsExactDryAndNeverChangesManualTrims(string id)
        {
            var mixer = At(id, 0.35d);
            var dry = At(DeckCatalog.StarterId, 0.35d);
            mixer.TryApply(MixerCommand.Filter(2, DeckId.A, 0.15d));
            dry.TryApply(MixerCommand.Filter(2, DeckId.A, 0.15d));
            mixer.TryApply(MixerCommand.PercGain(3, DeckId.A, 0.53d));
            dry.TryApply(MixerCommand.PercGain(3, DeckId.A, 0.53d));

            var only = mixer.DescribeProgram(true, false, 5d, true, true, 0.6d);
            var flat = dry.DescribeProgram(true, false, 5d, true, true, 0.6d);
            Assert.AreEqual(flat.A.Gain, only.A.Gain, Epsilon);
            Assert.AreEqual(flat.Bass, only.Bass, Epsilon);
            Assert.AreEqual(flat.Perc, only.Perc, Epsilon);
            Assert.AreEqual(flat.Music, only.Music, Epsilon);
            Assert.AreEqual(0d, only.CircuitAmount);

            mixer.TryApply(MixerCommand.BassKill(4, DeckId.B, true));
            mixer.TryApply(MixerCommand.PercGain(5, DeckId.B, 0d));
            mixer.TryApply(MixerCommand.MusicGain(6, DeckId.B, 0d));
            var muted = mixer.DescribeProgram(true, true, 5d, true, true, 0.6d);
            Assert.AreEqual(0d, muted.B.Weight);
            Assert.AreEqual(flat.Perc, muted.Perc, Epsilon);
            mixer.Circuit = ConsoleCircuit.Dry;
            Assert.AreEqual(0.15d, mixer.FilterAmount(DeckId.A), Epsilon);
            Assert.AreEqual(0.53d, mixer.PercTrim(DeckId.A), Epsilon);
        }

        [Test]
        public void SwappingWornSoundNeverGivesOrRemovesInstalledHands()
        {
            var d = SaveGameDocument.CreateDefault();
            var wallet = new MetaProfile(d);
            d.MetaCoins = DeckCatalog.FilterPrice + DeckCatalog.StemsPrice;
            Assert.IsTrue(wallet.TryPurchase(DeckCatalog.FilterId));
            Assert.IsTrue(wallet.TryPurchase(DeckCatalog.StemsId));
            Assert.IsTrue(wallet.TryEquip(DeckCatalog.FilterId));
            var cut = RunDeckLock.ForVisit(d, DeckCatalog.StarterId);
            Assert.IsTrue(wallet.TryEquip(DeckCatalog.StarterId));
            var dry = RunDeckLock.ForVisit(d, DeckCatalog.FilterId);
            Assert.AreEqual(ConsoleCircuit.Cut, ConsoleVoice.For(cut.DeckId));
            Assert.AreEqual(ConsoleCircuit.Dry, ConsoleVoice.For(dry.DeckId));
            Assert.IsTrue(dry.Kit.Filter);
            Assert.IsTrue(dry.Kit.Stems);
            Assert.IsFalse(dry.Kit.Loop);
            Assert.IsFalse(dry.Kit.Cue);
            Assert.IsFalse(dry.Kit.HardCut);
        }

        [Test]
        public void APlayedNightMakesUsefulToolsReachable_NotAnEarlyKnifeOrAPurchaseGate()
        {
            int[] reachedAfter = new int[5];
            var d = SaveGameDocument.CreateDefault();
            var wallet = new MetaProfile(d);
            int next = 0;
            for (int gig = 0; gig < Act1Route.ClubCount; gig++)
            {
                Assert.IsTrue(wallet.TryClaimGig("test-night", gig, SetOutcome.Win, 78, out _));
                string ask = wallet.NextBoothLayer();
                if (ask != "" && wallet.TryPurchase(ask)) reachedAfter[next++] = gig + 1;
            }
            CollectionAssert.AreEqual(new[] { 2, 4, 6, 8, 12 }, reachedAfter);
            Assert.IsTrue(wallet.EquippedKit.HardCut);
        }

        [Test]
        public void RawGestureAndHeardProgramAreSeparate_AnInstalledShapeIsNotAPlayerGesture()
        {
            var mixer = At(DeckCatalog.StemsId);
            var shape = mixer.DescribeProgram(true, true, 0d);
            var mix = new MixSnapshot(0d, false, true, true, shape.A.Gain, shape.B.Gain,
                shape.A.AudibleLow, shape.B.AudibleLow, "A", "B", true, 0d, 0d, 1d, 1d, 1d, 1d,
                8, 8, false, false, 1d, 1d, false, false, shape.A, shape.B);
            Assert.AreEqual(1d, mix.MusicA);
            Assert.Less(mix.OutputA.Music, 0.5d);
            Assert.AreEqual(shape.B.Weight, mix.HeardB);
            Assert.AreEqual("B", FloorResponse.OnAir(mix, out _));
        }
    }
}
