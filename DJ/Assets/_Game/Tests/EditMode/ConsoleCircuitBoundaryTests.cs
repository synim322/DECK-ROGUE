using System;
using DeckRogue.Core.Audio;
using DeckRogue.Core.Meta;
using DeckRogue.Core.Music;
using DeckRogue.Core.Scoring;
using DeckRogue.Core.Time;
using DeckRogue.Core.Save;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    // Independent black-box guards for the same program descriptors handed to the native backs.
    public sealed class ConsoleCircuitBoundaryTests
    {
        [TestCase(ConsoleCircuit.Cut)]
        [TestCase(ConsoleCircuit.Strips)]
        [TestCase(ConsoleCircuit.Latch)]
        [TestCase(ConsoleCircuit.Ear)]
        [TestCase(ConsoleCircuit.Knife)]
        public void ARunningButSilentSideDoesNotColorTheOnlyAudibleRecord(ConsoleCircuit circuit)
        {
            var mixer = At(.46);
            mixer.TryApply(MixerCommand.LineGain(2, DeckId.A, .71));
            mixer.TryApply(MixerCommand.Filter(3, DeckId.A, .27));
            mixer.TryApply(MixerCommand.PercGain(4, DeckId.A, .7));
            mixer.TryApply(MixerCommand.MusicGain(5, DeckId.A, .48));
            mixer.TryApply(MixerCommand.BassKill(6, DeckId.B, true));
            mixer.TryApply(MixerCommand.PercGain(7, DeckId.B, 0));
            mixer.TryApply(MixerCommand.MusicGain(8, DeckId.B, 0));
            var dry = mixer.DescribeProgram(true, true, 9.02, shortLoopA: true, beatPhase: .58);
            mixer.Circuit = circuit;
            var wet = mixer.DescribeProgram(true, true, 9.02, shortLoopA: true, beatPhase: .58);
            Assert.AreEqual(0d, wet.B.Weight, 1e-9, "Muted platter stays muted");
            Assert.AreEqual(0, wet.CircuitAmount, 1e-10);
            Same(dry.A, wet.A);
            var withTravel = mixer.DescribeProgram(true, false, 9.02, shortLoopA: true, beatPhase: .58);
            Same(dry.A, withTravel.A);
        }

        [Test]
        public void ComparedToRoughEveryCircuitChangesTheCorrectPartOfAnAudibleMix()
        {
            var m = At(.39d);
            var dry = m.DescribeProgram(true, true, 8d, shortLoopA: true, beatPhase: .60d);
            m.Circuit = ConsoleCircuit.Cut;
            var cut = m.DescribeProgram(true, true, 8d);
            Assert.Greater(cut.B.Filter, cut.A.Filter);
            Assert.Greater(cut.A.Filter, dry.A.Filter + .20d);
            Assert.AreEqual(dry.A.Gain, cut.A.Gain, 1e-9);
            Assert.AreEqual(dry.B.Low, cut.B.Low, 1e-9);

            m.Circuit = ConsoleCircuit.Strips;
            var strips = m.DescribeProgram(true, true, 8d);
            Assert.Less(strips.A.Music, .60d * dry.A.Music);
            Assert.Less(strips.B.Perc, .60d * dry.B.Perc);
            Assert.AreEqual(dry.A.Perc, strips.A.Perc, 1e-9);
            Assert.AreEqual(dry.B.Music, strips.B.Music, 1e-9);
            Assert.AreEqual(dry.A.Low, strips.A.Low, 1e-9);

            m.Circuit = ConsoleCircuit.Latch;
            var pending = m.DescribeProgram(true, true, 8d, beatPhase: .60d);
            Same(dry.A, pending.A);
            var latchHold = m.DescribeProgram(true, true, 8d, shortLoopA: true, beatPhase: .60d);
            Assert.Less(latchHold.A.Music, dry.A.Music * .55d);
            Assert.AreEqual(dry.A.Low, latchHold.A.Low, 1e-9);
            Same(dry.B, latchHold.B);
            Same(dry.A, m.DescribeProgram(true, true, 8d, shortLoopA: true, beatPhase: .20d).A);

            m.Circuit = ConsoleCircuit.Ear;
            var ear = m.DescribeProgram(true, true, 8d);
            Assert.Less(ear.A.Gain, dry.A.Gain * .80d);
            Assert.AreEqual(ear.A.Gain / dry.A.Gain, ear.B.Gain / dry.B.Gain, 1e-9);
            Assert.AreEqual(dry.B.Filter, ear.B.Filter, 1e-9);

            m.Circuit = ConsoleCircuit.Knife;
            var knife = m.DescribeProgram(true, true, 8d);
            Assert.Greater(knife.A.Gain, dry.A.Gain);
            Assert.Less(knife.B.Gain, dry.B.Gain);
            Assert.AreEqual(1d, knife.A.Gain * knife.A.Gain + knife.B.Gain * knife.B.Gain, 1e-9);
            Assert.AreEqual(.39d, m.Crossfader, 1e-9, "Circuit must not overwrite player intent");
        }

        [Test]
        public void UnownedKnownIdInSaveOrCheckpointDoesNotWearKnifeOrActivateItsLayer()
        {
            var doc = SaveGameDocument.CreateDefault();
            doc.EquippedDeckId = DeckCatalog.HardCutId;
            var run = RunDeckLock.ForVisit(doc, DeckCatalog.HardCutId);
            Assert.AreEqual(DeckCatalog.StarterId, run.DeckId, "A known id is not evidence of ownership");
            Assert.IsFalse(run.Kit.HardCut);
            Assert.IsFalse(new MetaProfile(doc).EquippedKit.HardCut);
        }

        [Test]
        public void OlderOwnedConsoleCanBeRewornWithoutChargingAndKeepsAllEarnedKnobs()
        {
            var original = SaveGameDocument.CreateDefault();
            original.SchemaVersion = 5;
            original.OwnedDeckIds.Add(DeckCatalog.FilterId);
            original.OwnedDeckIds.Add(DeckCatalog.StemsId);
            original.EquippedDeckId = DeckCatalog.StemsId;
            var doc = SaveGameDocument.Migrate(original);
            var save = new MetaProfile(doc);
            int wallet = doc.MetaCoins;
            Assert.AreEqual(DeckCatalog.StemsId, RunDeckLock.ForVisit(doc, "").DeckId);
            Assert.IsTrue(save.TryEquip(DeckCatalog.FilterId));
            var visit = RunDeckLock.ForVisit(doc, DeckCatalog.HardCutId);
            Assert.AreEqual(ConsoleCircuit.Cut, ConsoleVoice.For(visit.DeckId));
            Assert.IsTrue(visit.Kit.Filter);
            Assert.IsTrue(visit.Kit.Stems);
            Assert.IsFalse(visit.Kit.HardCut);
            Assert.AreEqual(wallet, doc.MetaCoins);
        }

        [Test]
        public void ActualV1WithoutShopFieldsStartsOnRoughAndDoesNotGrantControls()
        {
            var doc = SaveGameDocument.Migrate(new SaveGameDocument { SchemaVersion = 1 });
            var run = RunDeckLock.ForVisit(doc, DeckCatalog.HardCutId);
            Assert.AreEqual(ConsoleCircuit.Dry, ConsoleVoice.For(run.DeckId));
            Assert.IsFalse(run.Kit.Filter || run.Kit.Stems || run.Kit.Loop || run.Kit.Cue || run.Kit.HardCut);
        }

        [TestCase(ConsoleCircuit.Dry)]
        [TestCase(ConsoleCircuit.Cut)]
        [TestCase(ConsoleCircuit.Strips)]
        [TestCase(ConsoleCircuit.Latch)]
        [TestCase(ConsoleCircuit.Ear)]
        [TestCase(ConsoleCircuit.Knife)]
        public void NormalHeldArrowCanLandACleanSmoothPassWhenTimedToTheBar(ConsoleCircuit circuit)
        {
            // Same rate that TwoDeckSession.PollKeys uses, not a bespoke test sweep.
            var mixer = At(0d);
            mixer.Circuit = circuit;
            var clock = new MusicClock(new ManualTimeProvider(), 120d, 0d, 0d);
            var judge = new TransitionEvaluator();
            double rate = ConsoleVoice.KeyboardFaderRate(circuit, false);
            Assert.Greater(rate, 0d);
            Assert.Less(ConsoleVoice.KeyboardFaderRate(circuit, true), rate);
            // Find the actual post-circuit threshold. All six must support a held-arrow
            // movement that can be timed by the player; a confident shift-free pass
            // at the correct bar should not be mathematically impossible.
            double lo = .5d, hi = 1d;
            int id = 100;
            for (int n = 0; n < 25; n++)
            {
                double f = (lo + hi) / 2d;
                mixer.TryApply(MixerCommand.Crossfader(id++, f));
                var m = mixer.DescribeProgram(true, true, 0d);
                if (m.A.Gain <= TransitionEvaluator.QuietGain && m.B.Gain >= TransitionEvaluator.DominantGain)
                    hi = f;
                else lo = f;
            }
            double commandStart = 16.08d - hi / rate;
            bool clean = false;
            for (int n = 10*60; n < 19*60; n++)
            {
                double t = n/60d;
                double f = Math.Max(0d, Math.Min(1d, (t-commandStart)*rate));
                mixer.TryApply(MixerCommand.Crossfader(id++, f));
                mixer.TryApply(MixerCommand.BassKill(id++, DeckId.A, f >= .5d));
                mixer.TryApply(MixerCommand.BassKill(id++, DeckId.B, f < .5d));
                var m = mixer.DescribeProgram(true, true, t);
                var heard = new MixSnapshot(t, false, true, true, m.A.Gain, m.B.Gain, m.A.AudibleLow, m.B.AudibleLow,
                    "track_neon_pulse", "track_city_static", true);
                if (judge.TryRead(heard, clock.GetPosition(t), clock.BeatDuration, clock.BarDuration, out ScoreEvent result)
                    && result.Kind == ScoreKind.CleanTransition && !result.HardCut) clean = true;
            }
            Assert.IsTrue(clean, $"Continuous arrow at {rate:0.000}/sec couldn't score a smooth transition on {circuit}");
        }

        private static DeckMixer At(double fader)
        {
            var m = new DeckMixer();
            Assert.IsTrue(m.TryApply(MixerCommand.Crossfader(1, fader)));
            return m;
        }

        private static void Same(DeckMixer.DeckProgram expected, DeckMixer.DeckProgram actual)
        {
            Assert.AreEqual(expected.Gain, actual.Gain, 1e-9);
            Assert.AreEqual(expected.Low, actual.Low, 1e-9);
            Assert.AreEqual(expected.Perc, actual.Perc, 1e-9);
            Assert.AreEqual(expected.Music, actual.Music, 1e-9);
            Assert.AreEqual(expected.Filter, actual.Filter, 1e-9);
        }
    }
}
